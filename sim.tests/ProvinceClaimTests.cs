using System.Text;
using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// A claim is not a transfer (docs/design/court.md, "Separate a claim from a transfer"; ProvinceClaims.cs): a world's
/// opening claims are recorded as claims with their own origin and date, justify wars as before, and are never
/// counted as an acquisition of the holder; land actually ceded in a peace still is, and still leaves the loser a claim.
/// </summary>
[Collection("world")]
public class ProvinceClaimTests
{
    readonly WorldFixture w;
    public ProvinceClaimTests(WorldFixture w) { this.w = w; }

    /// <summary>The generated world with a history/diplomacy.json holding the given claims (claimant, holder, provinces).</summary>
    (GameData Data, int H, int A, int B, int Seat, int Other) WorldWithClaims(Func<(string A, string B, string H, int Seat), string> claims)
    {
        var probe = Simulation.NewGame(w.Data, 1);
        var holder = probe.State.Countries.First(c => c.Alive && c.Capital >= 0 && probe.ProvincesOf(c.Id).Count >= 3
            && probe.NeighborCountries(c.Id).Count(x => probe.CannotDeclareWar(x, c.Id) == null) >= 2);
        var ns = probe.NeighborCountries(holder.Id).Where(x => probe.CannotDeclareWar(x, holder.Id) == null).OrderBy(x => x).Take(2).ToArray();
        int seat = holder.Capital;
        int other = probe.ProvincesOf(holder.Id).Where(p => p != seat).OrderBy(p => p).First();
        string json = "{ \"claims\": [" + claims((probe.State.Countries[ns[0]].Tag, probe.State.Countries[ns[1]].Tag, holder.Tag, seat)) + "] }";
        var src = new MemoryDataSource(w.Source);
        src.Put(HistorySetupData.DiplomacyPath, Encoding.UTF8.GetBytes(json));
        return (GameData.Load(src), holder.Id, ns[0], ns[1], seat, other);
    }

    static string Claim(string claimant, string holder, int province, string since) =>
        $"{{ \"claimant\": \"{claimant}\", \"holder\": \"{holder}\", \"provinces\": [{province}], \"since\": \"{since}\" }}";

    [Fact]
    public void TwoClaimantsToOneSeatMakeTwoClaimsAndNoAcquisition()
    {
        var (data, h, a, b, seat, _) = WorldWithClaims(t => Claim(t.A, t.H, t.Seat, "1320.1.1") + "," + Claim(t.B, t.H, t.Seat, "1330.6.1"));
        var sim = Simulation.NewGame(data, 1);

        var claims = sim.State.Diplomacy.ProvinceClaims!;
        Assert.Equal(2, claims.Count);
        Assert.All(claims, c => { Assert.Equal(seat, c.Province); Assert.Equal(h, c.Holder); Assert.Equal(ClaimOrigin.StartHistory, c.Origin); Assert.Equal(sim.State.Day, c.Day); });
        Assert.Equal(new[] { a, b }, claims.Select(c => c.Claimant).ToArray());
        Assert.Equal(new Date(Date.Parse("1320.1.1").Days).Year, new Date(claims[0].Since).Year);
        Assert.Equal(ClaimKind.Recorded, sim.ClaimOn(a, seat));
        Assert.Equal(ClaimKind.Recorded, sim.ClaimOn(b, seat));
        Assert.Null(sim.ClaimOn(h, seat)); // the holder holds it

        // Zero acquisitions: no cession, no growth in anyone's eyes.
        Assert.Empty(sim.State.Diplomacy.Cessions);
        Assert.Equal(0, sim.RecentConquests(h));
        var bd = new Breakdown();
        sim.Threat(a, h, bd);
        Assert.DoesNotContain(bd.Lines, l => l.Label.StartsWith("Took "));
        // The claimant still resents the holder for it.
        var op = new Breakdown();
        sim.Opinion(a, h, op);
        Assert.Contains(op.Lines, l => l.Label == "They hold land we claim");
    }

    [Fact]
    public void ClaimWarAimsStillFindTheirProvinces()
    {
        var (data, h, a, _, seat, _) = WorldWithClaims(t => Claim(t.A, t.H, t.Seat, "1330.1.1"));
        var sim = Simulation.NewGame(data, 1);
        Assert.Contains(seat, sim.ClaimableProvinces(a, h));
        var (aim, provs) = sim.SuggestAim(a, h);
        Assert.Equal(WarAimKind.Claim, aim);
        Assert.Contains(seat, provs);
        Assert.Null(sim.CannotDeclareWar(a, h, WarAimKind.Claim, new[] { seat }));
        Assert.True(sim.IsJustified(a, h, WarAimKind.Claim, new[] { seat }));
        Assert.True(sim.Execute(new DeclareWarCmd(a, h, WarAimKind.Claim, new[] { seat })).Ok);
        Assert.True(sim.WarBetween(a, h)!.Justified);
    }

    [Fact]
    public void ARealCessionIsAGainAndLeavesTheLoserAClaim()
    {
        var (data, h, a, b, seat, other) = WorldWithClaims(t => Claim(t.B, t.H, t.Seat, "1330.1.1"));
        var sim = Simulation.NewGame(data, 1);
        Assert.Equal(0, sim.RecentConquests(a));
        Assert.True(sim.Execute(new DeclareWarCmd(a, h)).Ok);
        var war = sim.WarBetween(a, h)!;
        sim.ApplyPeace(war, a, h, new PeaceTerms(a, new[] { other }, 0));

        Assert.Equal(a, sim.State.Provinces[other].Owner);
        var c = Assert.Single(sim.State.Diplomacy.Cessions);
        Assert.Equal((other, h, a), (c.Province, c.From, c.To));
        Assert.Equal(1, sim.RecentConquests(a));
        Assert.Equal(0, sim.RecentConquests(h));
        Assert.Equal(ClaimKind.Lost, sim.ClaimOn(h, other));
        Assert.Contains(other, sim.ClaimableProvinces(h, a));
        // The opening claim of a third realm on the seat is untouched.
        Assert.Equal(ClaimKind.Recorded, sim.ClaimOn(b, seat));
    }

    [Fact]
    public void ARecordedClaimLapsesAfterItsSpan()
    {
        var (data, _, a, _, seat, _) = WorldWithClaims(t => Claim(t.A, t.H, t.Seat, "1330.1.1"));
        var sim = Simulation.NewGame(data, 1);
        Assert.True(sim.RecordedClaim(a, seat));
        sim.State.Diplomacy.ProvinceClaims![0].Day = sim.State.Day - sim.D.LostClaimYears * 365; // recorded 50 years ago today
        sim.Tick(); // the next day the history is read again: the claim has lapsed
        Assert.False(sim.RecordedClaim(a, seat));
        Assert.NotEqual(ClaimKind.Recorded, sim.ClaimOn(a, seat));
        Assert.NotNull(sim.State.Diplomacy.ProvinceClaims); // forgotten at the turn of the year (YearlyDiplomacy)
    }

    /// <summary>
    /// A save from before claims had their own record holds the opening claims as cessions dated the day before the start.
    /// Loading it moves exactly those into recorded claims; the result is the state a new game makes today. Real
    /// transfers in the same save, and a start-eve cession between realms with no claim in the world's history, stay.
    /// </summary>
    [Fact]
    public void AnOldFormatSaveLoadsAndItsOpeningClaimsBecomeClaims()
    {
        var (data, h, a, b, seat, other) = WorldWithClaims(t => Claim(t.A, t.H, t.Seat, "1320.1.1") + "," + Claim(t.B, t.H, t.Seat, "1330.6.1"));
        var current = Simulation.NewGame(data, 1);
        string currentHash = SaveGame.StateHash(current.State);

        // The same game as the old code saved it: opening claims as cessions (From claimant, To holder, Day start - 1).
        var old = Simulation.NewGame(data, 1);
        int start = Date.Parse(data.Scenario.StartDate).Days;
        foreach (var c in old.State.Diplomacy.ProvinceClaims!)
            old.State.Diplomacy.Cessions.Add(new Cession { Province = c.Province, From = c.Claimant, To = c.Holder, Day = start - 1 });
        old.State.Diplomacy.ProvinceClaims = null;
        string json = SaveGame.Serialize(old);
        Assert.DoesNotContain("ProvinceClaims", json);
        Assert.Contains("Cessions", json);

        var loaded = SaveGame.Load(data, json, out var warnings);
        Assert.Empty(warnings);
        Assert.Empty(loaded.State.Diplomacy.Cessions);
        Assert.Equal(2, loaded.State.Diplomacy.ProvinceClaims!.Count);
        Assert.Equal(0, loaded.RecentConquests(h));
        Assert.Equal(ClaimKind.Recorded, loaded.ClaimOn(a, seat));
        Assert.Equal(currentHash, SaveGame.StateHash(loaded.State));

        // Real transfers stay transfers.
        old.State.Diplomacy.Cessions.Add(new Cession { Province = other, From = h, To = a, Day = start + 40 });
        old.State.Diplomacy.Cessions.Add(new Cession { Province = other, From = b, To = a, Day = start - 1 }); // no such claim in the history
        var mixed = SaveGame.Load(data, SaveGame.Serialize(old), out _);
        Assert.Equal(2, mixed.State.Diplomacy.ProvinceClaims!.Count);
        Assert.Equal(2, mixed.State.Diplomacy.Cessions.Count);
        Assert.Equal(2, mixed.RecentConquests(a));
        Assert.Contains(mixed.State.Diplomacy.Cessions, c => c.From == h && c.Day == start + 40);
        Assert.Contains(mixed.State.Diplomacy.Cessions, c => c.From == b && c.Day == start - 1);

        // Loading a current save changes nothing.
        var again = SaveGame.Load(data, SaveGame.Serialize(current), out _);
        Assert.Equal(currentHash, SaveGame.StateHash(again.State));
    }

    /// <summary>The case court.md measured: Galicia, claimed by Poland, Hungary and Lithuania at the start, has acquired nothing.</summary>
    [Fact]
    public void EarthOpeningClaimsAreClaimsNotAcquisitions()
    {
        var root = WorldFixture.FindRoot();
        var data = GameData.Load(new LayeredDataSource(Path.Combine(root, "data"), null, WorldInfo.Find(root, "earth")));
        var sim = Simulation.NewGame(data, 1);
        int Id(string tag) => sim.State.Countries.First(c => c.Tag == tag).Id;
        int gal = Id("GAL");

        Assert.Empty(sim.State.Diplomacy.Cessions);
        Assert.Equal(35, sim.State.Diplomacy.ProvinceClaims!.Count);
        foreach (var c in sim.State.Countries) Assert.Equal(0, sim.RecentConquests(c.Id));
        foreach (var tag in new[] { "POL", "HUN", "LIT" })
            Assert.Contains(sim.ProvincesOf(gal), p => sim.ClaimOn(Id(tag), p) == ClaimKind.Recorded);
        var bd = new Breakdown();
        sim.Threat(Id("AUS"), gal, bd);
        Assert.DoesNotContain(bd.Lines, l => l.Label.StartsWith("Took "));
    }
}
