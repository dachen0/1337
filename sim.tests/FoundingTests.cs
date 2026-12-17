using System.Linq;
using System.Text.Json;
using Sim.Data;
using Sim.State;
using Xunit;
using Xunit.Abstractions;

namespace Sim.Tests;

/// <summary>
/// Frontiers stage 1, claims and ownerless land (docs/design/frontiers.md §12 item 1; Founding.cs): claims on unheld
/// land acquire nothing, unheld land with people stays unheld when nobody founds, and a post founded there makes
/// possession and a claim of possession, at a cost booked in the money account; off, the state is as before.
/// </summary>
public class FoundingTests : IClassFixture<WorldFixture>
{
    readonly WorldFixture w;
    readonly ITestOutputHelper output;

    public FoundingTests(WorldFixture w, ITestOutputHelper output)
    {
        this.w = w;
        this.output = output;
    }

    /// <summary>The first land province in id order that is no capital and no lord's seat or holding, has people and no
    /// army, and whose realm keeps at least three provinces.</summary>
    static int Pick(Simulation sim)
    {
        for (int p = 0; p < sim.Map.Count; p++)
        {
            var pd = sim.Map.Provinces[p];
            var ps = sim.State.Provinces[p];
            if (pd.Sea || pd.Impassable || ps.Owner < 0 || ps.Holder >= 0 || sim.TotalPop(p) <= 0) continue;
            var c = sim.State.Countries[ps.Owner];
            if (c.Capital == p || sim.ProvincesOf(c.Id).Count < 3 || sim.ArmiesAt(p).Count > 0) continue;
            if (sim.State.Realm.Lords.Any(l => l.Alive && l.Seat == p)) continue;
            return p;
        }
        throw new InvalidOperationException("no province to leave unheld");
    }

    /// <summary>Makes <see cref="Pick"/>'s province unheld in a running game (as the pin of the off test was taken).</summary>
    internal static int MakeUnheld(Simulation sim)
    {
        int p = Pick(sim);
        sim.SetOwner(p, -1);
        return p;
    }

    /// <summary>
    /// The fixture world with <see cref="Pick"/>'s province left out of its realm in history/setup.json, so that it is
    /// unheld with its people from the start (as the whole-Earth assembler leaves thin peoples), with more defines and a
    /// history/diplomacy.json if given. Returns the province and the realm that would have held it.
    /// </summary>
    (GameData Data, int P, int Owner) UnheldWorld(string defines = "", Func<int, string>? diplomacy = null)
    {
        var probe = Simulation.NewGame(w.Data, 1);
        int p = Pick(probe);
        int owner = probe.State.Provinces[p].Owner;
        var sc = JsonSerializer.Deserialize<ScenarioDef>(w.Source.ReadBytes("history/setup.json"), Json.Data)!;
        Assert.True(sc.Countries.Single(c => c.Tag == probe.State.Countries[owner].Tag).Provinces.Remove(p));
        var src = new MemoryDataSource(w.Source);
        src.Put("history/setup.json", JsonSerializer.SerializeToUtf8Bytes(sc, Json.DataWrite));
        if (defines.Length > 0) src.Put("common/defines/99_test_defines.json", "{ " + defines + " }");
        if (diplomacy != null) src.Put(HistorySetupData.DiplomacyPath, diplomacy(p));
        return (GameData.Load(src), p, owner);
    }

    /// <summary>This system alone off.</summary>
    const string FrontiersOff = "\"frontiers_enabled\": false";

    /// <summary>No court looks to the future, so none founds (the player still may).</summary>
    const string NobodyFounds = "\"founding_horizon_years\": 0";

    // ------------------------------------------------------------------ off, and on with nothing to do

    /// <summary>Off: a game with an unheld province runs exactly as before this system (pinned on main before it).</summary>
    [Fact]
    public void OffTheStateIsAsBefore()
    {
        var sim = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(w.Source, "{ " + WorldFixture.OffFrom("disease_round_two") + " }")), 7);
        int p = MakeUnheld(sim);
        for (int i = 0; i < 2 * 365; i++) sim.Tick();
        Assert.Empty(sim.CheckInvariants());
        Assert.Equal(-1, sim.State.Provinces[p].Owner);
        Assert.Null(sim.State.Frontiers);
        sim.State.Version = 5;
        Assert.Equal("A3B9A0B4D5F4AD39", SaveGame.StateHash(sim.State)); // main at df2b350, before this system and disease round two (province 43)
    }

    /// <summary>On, in a world where everything is held, nothing is created and nothing changes.</summary>
    [Fact]
    public void OnWithNoUnheldLandNothingChanges()
    {
        var on = Simulation.NewGame(w.Data, 3);
        var off = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(w.Source, "{ " + FrontiersOff + " }")), 3);
        Assert.True(on.FrontiersOn);
        Assert.False(off.FrontiersOn);
        for (int i = 0; i < 400; i++) { on.Tick(); off.Tick(); }
        Assert.Null(on.State.Frontiers);
        on.State.Version = off.State.Version = 5;
        Assert.Equal(SaveGame.StateHash(off.State), SaveGame.StateHash(on.State));
    }

    // ------------------------------------------------------------------ claims

    /// <summary>
    /// Two claimants and no owner: two claims, recorded against nobody, and no acquisition. A claim on unheld land is a
    /// record, not a war aim (there is no one to take it from), and claims alone found nothing.
    /// </summary>
    [Fact]
    public void TwoClaimantsAndNoOwnerMakeTwoClaimsAndNoAcquisition()
    {
        var probe = Simulation.NewGame(w.Data, 1);
        var tags = probe.State.Countries.Where(c => c.Alive).Select(c => c.Tag).Take(2).ToArray();
        string Claim(string tag, int p, string since) => $"{{ \"claimant\": \"{tag}\", \"provinces\": [{p}], \"since\": \"{since}\" }}";
        var (data, p, _) = UnheldWorld(NobodyFounds, q => "{ \"claims\": [" + Claim(tags[0], q, "1320.1.1") + "," + Claim(tags[1], q, "1330.6.1") + "] }");
        var sim = Simulation.NewGame(data, 1);
        int a = sim.State.Countries.First(c => c.Tag == tags[0]).Id, b = sim.State.Countries.First(c => c.Tag == tags[1]).Id;
        Assert.True(sim.Unheld(p));

        void Check()
        {
            var claims = sim.State.Diplomacy.ProvinceClaims!;
            Assert.Equal(2, claims.Count);
            Assert.All(claims, c => { Assert.Equal(p, c.Province); Assert.Equal(-1, c.Holder); Assert.Equal(ClaimOrigin.StartHistory, c.Origin); });
            Assert.Equal(new[] { a, b }, claims.Select(c => c.Claimant).ToArray());
            Assert.True(sim.RecordedClaim(a, p));
            Assert.True(sim.RecordedClaim(b, p));
            Assert.Null(sim.ClaimOn(a, p)); // nobody to press it against
            Assert.True(sim.Unheld(p));
            Assert.DoesNotContain(sim.State.Diplomacy.Cessions, x => x.Province == p);
            Assert.Null(sim.State.Frontiers);
            Assert.DoesNotContain(sim.State.Wars, x => x.AimProvinces.Contains(p));
        }
        Check();
        for (int i = 0; i < 2 * 365; i++) sim.Tick();
        Check();
        Assert.Empty(sim.CheckInvariants());

        // A claim on unheld country must name its places; and with frontiers off it is not recorded.
        var bad = new MemoryDataSource(w.Source);
        bad.Put(HistorySetupData.DiplomacyPath, $"{{ \"claims\": [ {{ \"claimant\": \"{tags[0]}\" }} ] }}");
        Assert.Throws<DataException>(() => GameData.Load(bad));
        var (offData, q, _) = UnheldWorld(FrontiersOff, x => "{ \"claims\": [" + Claim(tags[0], x, "1320.1.1") + "] }");
        var off = Simulation.NewGame(offData, 1);
        Assert.True(off.Unheld(q));
        Assert.Null(off.State.Diplomacy.ProvinceClaims);
        Assert.Contains(off.StartHistoryNotes, n => n.Contains("unheld country"));
    }

    // ------------------------------------------------------------------ nobody founds

    /// <summary>
    /// An unheld province with people stays unheld for a hundred years when nobody founds anything: no war, peace,
    /// rising, succession or other rule takes it, and its people are still there.
    /// </summary>
    [Fact]
    public void AnUnheldProvinceWithPeopleStaysSoForACenturyWhenNobodyFounds()
    {
        var (data, p, _) = UnheldWorld(NobodyFounds);
        var sim = Simulation.NewGame(data, 2);
        double people = sim.TotalPop(p);
        Assert.True(people > 0);
        for (int y = 0; y < 100; y++)
        {
            for (int i = 0; i < 365; i++) sim.Tick();
            Assert.True(sim.Unheld(p), $"taken in year {y + 1} by {sim.CountryName(sim.State.Provinces[p].Owner)}");
            Assert.Equal(-1, sim.State.Provinces[p].Controller);
            if (y % 25 == 24) Assert.Empty(sim.CheckInvariants());
        }
        Assert.True(sim.TotalPop(p) > 0);
        Assert.Null(sim.State.Frontiers);
        output.WriteLine($"{sim.ProvinceName(p)}: {people:F1}k in 1337, {sim.TotalPop(p):F1}k in {sim.Date}");
    }

    /// <summary>The founding account reads and never writes: a game whose accounts are asked for every month ends as one
    /// never asked (the province panel and the CLI ask between days).</summary>
    [Fact]
    public void TheAccountReadsOnly()
    {
        var (data, p, _) = UnheldWorld(NobodyFounds);
        var asked = Simulation.NewGame(data, 5);
        var plain = Simulation.NewGame(data, 5);
        for (int i = 0; i < 400; i++)
        {
            if (i % 30 == 0)
                foreach (int n in asked.Map.Provinces[p].Neighbors)
                    if (asked.State.Provinces[n].Owner >= 0) { var a = asked.FoundingAccountFor(asked.State.Provinces[n].Owner, p); asked.FoundingBreakdown(a); }
            asked.Tick();
            plain.Tick();
        }
        asked.State.Version = plain.State.Version = 5;
        Assert.Equal(SaveGame.StateHash(plain.State), SaveGame.StateHash(asked.State));
    }

    // ------------------------------------------------------------------ the court's reason

    /// <summary>
    /// A court founds only where its founding account was positive the day before it sent the men, from land next to the
    /// province, at peace; and with the future counting for nothing (horizon 0) no court founds at all (the century test).
    /// </summary>
    [Fact]
    public void ACourtFoundsOnlyWhereItsAccountPays()
    {
        var (data, p, _) = UnheldWorld();
        var sim = Simulation.NewGame(data, 4);
        var accounts = new Dictionary<int, FoundingAccount>();
        int positive = 0;
        for (int day = 0; day < 2 * 365 && sim.Foundings.Count == 0 && sim.Unheld(p); day++)
        {
            accounts.Clear();
            foreach (int n in sim.Map.Provinces[p].Neighbors)
            {
                int o = sim.State.Provinces[n].Owner;
                if (o >= 0 && !sim.Map.Provinces[n].Sea && !accounts.ContainsKey(o)) accounts[o] = sim.FoundingAccountFor(o, p);
            }
            if (accounts.Values.Any(a => a.Net > 0 && a.Cannot == null)) positive++;
            sim.Tick();
        }
        var f = sim.Foundings.SingleOrDefault();
        output.WriteLine(f == null ? $"no founding; {positive} days with a positive account"
            : $"{sim.CountryName(f.Country)} sent {f.Men} men on {new Date(f.Started)}: {sim.FoundingBreakdown(accounts[f.Country]).Format("Founding", accounts[f.Country].Net, 1)}");
        if (f != null)
        {
            Assert.Equal(p, f.Province);
            Assert.True(accounts.TryGetValue(f.Country, out var a), "founded from land not next to the province");
            Assert.True(a!.Net > 0, $"founded with a net of {a.Net}");
            Assert.Null(a.Cannot);
            Assert.False(sim.AtWarAny(f.Country));
        }
        else Assert.Equal(0, positive);
    }

    // ------------------------------------------------------------------ founding

    /// <summary>
    /// A post founded there makes possession and a claim of possession: the men set out paid and drawn from the reserve,
    /// the province becomes the realm's when the work is done (no cession: nobody lost it), the people stay, and the post's
    /// men are paid each month. Every coin is in the money account.
    /// </summary>
    [Fact]
    public void APostFoundedThereMakesPossessionAndAClaimOfPossession()
    {
        var (data, p, owner) = UnheldWorld(NobodyFounds);
        var sim = Simulation.NewGame(data, 1);
        sim.State.PlayerCountry = owner;
        var c = sim.State.Countries[owner];
        c.Treasury = Math.Max(c.Treasury, 100);
        var acc = sim.EnsureMoneyAccount();
        double people = sim.TotalPop(p);
        var cultures = sim.State.Provinces[p].Pops.Select(g => g.Culture).Distinct().OrderBy(x => x).ToArray();

        var a = sim.FoundingAccountFor(owner, p);
        output.WriteLine(sim.FoundingBreakdown(a).Format("Founding", a.Net, 1));
        Assert.Null(a.Cannot);
        Assert.True(a.From >= 0 && sim.State.Provinces[a.From].Owner == owner);
        double treasury = c.Treasury, manpower = c.Manpower;
        var r = sim.Execute(new FoundPostCmd(owner, p));
        Assert.True(r.Ok, r.Text);
        Assert.Equal(treasury - a.OneOff, c.Treasury, 9);
        Assert.Equal(manpower - a.Men, c.Manpower, 9);
        var f = Assert.Single(sim.Foundings);
        Assert.Equal(p, f.Province);
        Assert.NotNull(sim.CannotFound(owner, p)); // one party at a time
        Assert.False(sim.Execute(new FoundPostCmd(owner, p)).Ok);

        // Until the work is done the land is nobody's.
        while (sim.State.Day < f.Done - 1) { sim.Tick(); Assert.True(sim.Unheld(p)); }
        while (sim.State.Day < f.Done + 31) sim.Tick();

        var ps = sim.State.Provinces[p];
        Assert.Equal(owner, ps.Owner);
        Assert.Equal(owner, ps.Controller);
        Assert.Empty(sim.Foundings);
        var post = Assert.Single(sim.Posts);
        Assert.Equal(p, post.Province);
        Assert.Equal(owner, post.Holder);
        Assert.Equal(a.Men, post.Men);
        var claim = Assert.Single(sim.State.Diplomacy.ProvinceClaims!);
        Assert.Equal((owner, p, -1, ClaimOrigin.Possession), (claim.Claimant, claim.Province, claim.Holder, claim.Origin));
        Assert.StartsWith("possession", sim.ClaimProvenance(claim));
        Assert.Empty(sim.State.Diplomacy.Cessions); // nobody lost it
        // The people stay: the same cultures, no fewer than natural change leaves.
        Assert.Equal(cultures, ps.Pops.Select(g => g.Culture).Distinct().OrderBy(x => x).ToArray());
        Assert.InRange(sim.TotalPop(p), 0.9 * people, 1.1 * people);
        Assert.Empty(sim.CheckInvariants());

        // Booked: the season's pay, the works and the post's monthly pay; nothing unexplained.
        Assert.True(acc.Get(MoneyCause.Construction, HolderKind.Crown, HolderKind.None) >= a.Works - 1e-9);
        Assert.True(acc.Get(MoneyCause.Garrisons, HolderKind.Crown, HolderKind.None) >= post.Men * post.PayPerMan - 1e-9);
        double scale = 1 + sim.MoneyBalances().Sum(Math.Abs);
        var u = acc.Unexplained(sim);
        for (int k = 0; k < u.Length; k++) Assert.True(Math.Abs(u[k]) < 1e-9 * scale, $"unexplained {u[k]} in {(HolderKind)k}");
    }

    [Fact]
    public void WithTheLedgerOnAFoundingPaysFromCoinThatExists()
    {
        var (data, p, owner) = UnheldWorld(NobodyFounds + ", \"ledger_enabled\": true");
        var sim = Simulation.NewGame(data, 1);
        sim.State.PlayerCountry = owner;
        while (!sim.LedgerOn) sim.Tick(); // the ledger opens with the first month's pass
        var c = sim.State.Countries[owner];
        var a = sim.FoundingAccountFor(owner, p);
        Assert.True(a.Cannot == null, a.Cannot);
        double treasury = c.Treasury;
        Assert.True(sim.Execute(new FoundPostCmd(owner, p)).Ok);
        Assert.Equal(treasury - a.OneOff, c.Treasury, 6); // the view falls by the whole sum
        var f = Assert.Single(sim.Foundings);
        while (sim.State.Day < f.Done + 61) sim.Tick();
        Assert.Equal(owner, sim.State.Provinces[p].Owner);
        Assert.Single(sim.Posts);
        Assert.Empty(sim.CheckInvariants()); // among them: no write outside the ledger, no transfer to no one
    }
}
