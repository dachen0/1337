using System.Linq;
using System.Text.Json;
using Sim.Data;
using Sim.State;
using Xunit;
using Xunit.Abstractions;

namespace Sim.Tests;

/// <summary>
/// Ties between rulers (docs/design/orders.md §1, v1 item 1; sim/Systems/Ties*.cs): off, the state is as before; on,
/// the start turns homage and tribute into ties with their grade, dues are paid in coin or in goods with nothing made or
/// lost, a ruler's death opens his ties and each is renewed, lowered or lapses, a peace-term tribute becomes a tie, a
/// subject may renounce and a court may tie a people without a state, and the record survives a save.
/// </summary>
public class TiesTests : IClassFixture<WorldFixture>
{
    readonly WorldFixture w;
    readonly ITestOutputHelper output;

    public TiesTests(WorldFixture w, ITestOutputHelper output)
    {
        this.w = w;
        this.output = output;
    }

    const string On = "\"realm_ties_enabled\": true";

    /// <summary>The largest realm and three of its neighbours (by id), as tags: A the overlord, B to do homage, C to pay
    /// tribute, D to send gifts.</summary>
    (string A, string B, string C, string D) Pick()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        var a = sim.State.Countries.Where(c => c.Alive).OrderByDescending(c => sim.ProvincesOf(c.Id).Count).ThenBy(c => c.Id).First();
        var near = new SortedSet<int>();
        foreach (int p in sim.ProvincesOf(a.Id))
            foreach (int q in sim.Map.Provinces[p].Neighbors)
                if (sim.State.Provinces[q].Owner is int o && o >= 0 && o != a.Id) near.Add(o);
        var n = near.Take(3).Select(i => sim.State.Countries[i].Tag).ToArray();
        Assert.Equal(3, n.Length);
        return (a.Tag, n[0], n[1], n[2]);
    }

    /// <summary>The fixture world with a homage (B to A), a tribute (C to A, until 1345) and, if <paramref name="withTies"/>, a
    /// gifts tie (D to A, sent in cloth) in its history; more defines if given.</summary>
    (GameData Data, string A, string B, string C, string D) TiedWorld(string defines, bool withTies = true, string sent = "cloth and horses",
        Func<string, string, string, string, string>? records = null)
    {
        var (a, b, c, d) = Pick();
        string dip = $$"""
            { "homages": [ { "overlord": "{{a}}", "subject": "{{b}}", "since": "1330.1.1" } ],
              "tributes": [ { "payer": "{{c}}", "receiver": "{{a}}", "share": 0.08, "since": "1332.1.1", "until": "1345.1.1" } ]
              {{(withTies ? $$""", "ties": [ { "id": "test:gifts", "overlord": "{{a}}", "subject": "{{d}}", "grade": "gifts", "sent": "{{sent}}", "since": "1320.1.1" } ]""" : "")}} }
            """;
        var src = new MemoryDataSource(w.Source);
        src.Put(HistorySetupData.DiplomacyPath, dip);
        if (records != null) src.Put(HistorySetupData.RecordsPath, records(a, b, c, d));
        if (defines.Length > 0) src.Put("common/defines/99_test_defines.json", "{ " + defines + " }");
        return (GameData.Load(src), a, b, c, d);
    }

    static int Id(Simulation sim, string tag) => sim.State.Countries.First(c => c.Tag == tag).Id;
    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }
    static void NextMonth(Simulation sim) { do sim.Tick(); while (!sim.Date.IsFirstOfMonth); }

    // ------------------------------------------------------------------ off

    /// <summary>Off (the default): a game with homage and tribute in its history runs exactly as before this system.</summary>
    [Fact]
    public void OffTheStateIsAsBefore()
    {
        var (data, _, _, _, _) = TiedWorld(WorldFixture.LaterOff, withTies: false);
        var sim = Simulation.NewGame(data, 7);
        Assert.False(sim.RealmTiesOn);
        Days(sim, 2 * 365);
        Assert.Empty(sim.CheckInvariants());
        Assert.Null(sim.State.Diplomacy.Ties);
        sim.State.Version = 5;
        Assert.Equal("AEA3E6D4E462FC42", SaveGame.StateHash(sim.State)); // main at a854036, before this system
    }

    // ------------------------------------------------------------------ the start

    /// <summary>
    /// The globe's history/records.json: a record that grades a homage as gifts, sent in furs every three years, makes
    /// that tie instead of the homage (which is dropped); a people's record ties the polity it became, in labour.
    /// </summary>
    [Fact]
    public void GradedRecordsShapeTheStart()
    {
        var (data, at, bt, _, dt) = TiedWorld(On, withTies: false, records: (a, b, c, d) => $$"""
            // records as earthgen writes them
            [ { "id": "test:ab", "type": "vassalage", "carried": true, "peoples": [],
                "record": { "id": "ab", "overlord": "{{a}}", "vassal": "{{b}}", "grade": "gifts", "sent": "furs and an embassy", "every": 3, "since": "c. 1300 (tradition)" } },
              { "id": "test:folk", "type": "tributary", "carried": false, "peoples": [ { "people": "Test folk", "polities": ["{{d}}"], "provinces": [] } ],
                "record": { "id": "folk", "overlord": "{{a}}", "people": "Test folk", "grade": "tribute", "sent": "labour and men for war", "since": "unknown" } },
              { "id": "test:war", "type": "war", "carried": true, "peoples": [], "record": { "id": "war" } } ]
            """);
        var sim = Simulation.NewGame(data, 3);
        int a = Id(sim, at), b = Id(sim, bt), d = Id(sim, dt);
        var ab = Assert.Single(sim.TiesOwedBy(b));
        Assert.Equal((a, TieGrade.Gifts, TiePayment.Goods, 36, "test:ab"), (ab.Overlord, ab.Grade, ab.Payment, ab.EveryMonths, ab.Record));
        Assert.Equal("luxuries", sim.Data.MarketGoods[ab.Good].Id);
        Assert.DoesNotContain(sim.State.Diplomacy.Homages, h => h.Subject == b);
        var folk = Assert.Single(sim.TiesOwedBy(d));
        Assert.Equal((a, TieGrade.Tribute, TiePayment.Labour, "test:folk"), (folk.Overlord, folk.Grade, folk.Payment, folk.Record));
        Assert.Contains(sim.StartHistoryNotes, n => n.Contains("2 records read"));
        NextMonth(sim);
        Assert.Empty(sim.CheckInvariants());
    }

    /// <summary>
    /// On: the homage becomes a service tie (and stays a homage, its view), the tribute a tribute tie that ends when the
    /// history's term does, the record with a grade a gifts tie paid in cloth; no tribute is left in the old list.
    /// </summary>
    [Fact]
    public void TheStartMakesTiesOfHomageTributeAndRecords()
    {
        var (data, at, bt, ct, dt) = TiedWorld(On);
        var sim = Simulation.NewGame(data, 1);
        int a = Id(sim, at), b = Id(sim, bt), c = Id(sim, ct), d = Id(sim, dt);
        Assert.True(sim.RealmTiesOn);
        Assert.Empty(sim.State.Diplomacy.Tributes);
        var held = sim.TiesHeldBy(a);
        var service = Assert.Single(held, t => t.Subject == b);
        Assert.Equal(TieGrade.Service, service.Grade);
        Assert.Equal(sim.D.HomageShare, service.Share);
        Assert.Contains(sim.State.Diplomacy.Homages, h => h.Overlord == a && h.Subject == b);
        var tribute = Assert.Single(held, t => t.Subject == c);
        Assert.Equal(TieGrade.Tribute, tribute.Grade);
        Assert.Equal(0.08, tribute.Share);
        Assert.Equal(Date.Of(1345, 1, 1).Days, tribute.Until);
        var gifts = Assert.Single(held, t => t.Subject == d);
        Assert.Equal(TieGrade.Gifts, gifts.Grade);
        Assert.Equal(TiePayment.Goods, gifts.Payment);
        Assert.Equal("cloth", sim.Data.MarketGoods[gifts.Good].Id);
        Assert.Equal("test:gifts", gifts.Record);
        Assert.Empty(sim.CheckInvariants());
        foreach (var t in held)
        {
            var s = sim.TieSubjectSum(t);
            output.WriteLine($"{sim.TieSubjectName(t)} → {sim.CountryName(a)} {Simulation.GradeName(t.Grade)}: due {sim.TieDueNow(t):F2}/y, {t.Days:F0} d, pull {s.Pull:F2}, refuse {s.Sum:F2} vs pay {s.Cost:F2}");
        }
    }

    // ------------------------------------------------------------------ dues

    /// <summary>
    /// Two years with the ledger on: dues are paid, the goods sent equal the goods arrived, the books close every month,
    /// and no coin is made from nothing or paid to no one.
    /// </summary>
    [Fact]
    public void DuesArePaidAndNothingComesFromNowhere()
    {
        var (data, _, _, _, _) = TiedWorld(On + ", \"ledger_enabled\": true");
        var sim = Simulation.NewGame(data, 2);
        var acc = sim.EnsureMoneyAccount();
        NextMonth(sim);
        Assert.True(sim.LedgerOn);
        for (int month = 0; month < 24; month++)
        {
            NextMonth(sim);
            Assert.Empty(sim.CheckInvariants());
            var u = acc.Unexplained(sim);
            double scale = 1 + sim.MoneyBalances().Sum(Math.Abs);
            foreach (double x in u) Assert.True(Math.Abs(x) < 1e-9 * scale, $"unexplained {x} on {sim.Date}");
        }
        var n = sim.State.Diplomacy.Ties!.Counts;
        Assert.True(n.PaidCoin > 0);
        for (int g = 0; g < n.GoodsSent.Length; g++) Assert.Equal(n.GoodsSent[g], n.GoodsArrived[g], 9);
        int k = MoneyAccount.Kinds;
        for (int i = 0; i < acc.Flow.Length; i++)
        {
            if (acc.Flow[i] == 0) continue;
            int f = i / k % k, t = i % k;
            Assert.False(f == (int)HolderKind.None || t == (int)HolderKind.None, $"{(MoneyCause)(i / (k * k))} {(HolderKind)f} -> {(HolderKind)t}: {acc.Flow[i]}");
        }
        output.WriteLine($"paid {n.PaidCoin:F1} in coin and {n.PaidGoods:F1} in goods; homage {acc.Get(MoneyCause.Homage, HolderKind.Crown, HolderKind.Crown):F1}, " +
                         $"tribute {acc.Get(MoneyCause.Tribute, HolderKind.Crown, HolderKind.Crown):F1}, goods bought {acc.Get(MoneyCause.TieGoodsBought, HolderKind.Crown, HolderKind.Market):F1}, " +
                         $"sold {acc.Get(MoneyCause.TieGoodsSold, HolderKind.Market, HolderKind.Crown):F1}");
    }

    /// <summary>
    /// A tie in kind (grain) both ways: with wealth W1 on, the grain comes from the payer's bands into the overlord's
    /// granary (Deliver) and the payment says so; off, there are no bands, and the market path and coin carry it. The
    /// books close either way.
    /// </summary>
    [Fact]
    public void KindIsPaidFromTheBandsWithWealthOnAndThroughTheMarketsOff()
    {
        foreach (bool wealth in new[] { true, false })
        {
            var (data, at, _, _, dt) = TiedWorld(On + ", \"ledger_enabled\": true" + (wealth ? ", \"wealth_bands\": true" : ""), sent: "grain and cattle");
            var sim = Simulation.NewGame(data, 2);
            var acc = sim.EnsureMoneyAccount();
            NextMonth(sim); // the bands open at the first month
            Assert.Equal(wealth, sim.WealthOn);
            int a = Id(sim, at), d = Id(sim, dt);
            var t = Assert.Single(sim.TiesOwedBy(d), x => x.Overlord == a);
            Assert.Equal(TiePayment.Goods, t.Payment);
            Assert.Equal(-1, t.Good);
            for (int month = 0; month < 14; month++)
            {
                NextMonth(sim);
                Assert.Empty(sim.CheckInvariants());
                double scale = 1 + sim.MoneyBalances().Sum(Math.Abs);
                foreach (double x in acc.Unexplained(sim)) Assert.True(Math.Abs(x) < 1e-9 * scale, $"unexplained {x} on {sim.Date}");
            }
            var n = sim.State.Diplomacy.Ties!.Counts;
            var tie = sim.TieById(t.Id);
            output.WriteLine($"wealth {(wealth ? "on" : "off")}: grain {n.PaidGrain:F2}, market goods {n.PaidGoods:F2}, coin {n.PaidCoin:F2}; the gifts tie last paid by {(tie == null ? "(ended)" : Simulation.TiePaidByName(tie.LastPaidBy))}");
            if (wealth)
            {
                Assert.True(n.PaidGrain > 0);
                if (tie != null) Assert.True((tie.LastPaidBy & TiePaidBy.BandGrain) != 0);
            }
            else
            {
                Assert.Equal(0, n.PaidGrain);
                Assert.Equal(0, n.PaidLabour);
                if (tie != null) Assert.Equal(TiePaidBy.None, tie.LastPaidBy & (TiePaidBy.BandGrain | TiePaidBy.BandLabour));
            }
        }
    }

    // ------------------------------------------------------------------ deaths

    /// <summary>
    /// The overlord's death opens every tie he held; six months on, each has been renewed (at its grade or lower) or has
    /// lapsed, and none is open.
    /// </summary>
    [Fact]
    public void ADeathOpensTiesAndEachIsRenewedOrLapses()
    {
        var (data, at, _, _, _) = TiedWorld(On);
        var sim = Simulation.NewGame(data, 3);
        int a = Id(sim, at);
        NextMonth(sim);
        var before = sim.TiesHeldBy(a).Select(t => t.Id).ToList();
        Assert.NotEmpty(before);
        int died = sim.State.Day;
        sim.Kill(sim.RulerOf(a)!, DeathCause.Natural);
        NextMonth(sim);
        foreach (int id in before)
            if (sim.TieById(id) is { } t) Assert.True(t.Open, $"tie {id} not opened at the death");
        for (int i = 0; i < 7; i++) NextMonth(sim);
        var counts = sim.State.Diplomacy.Ties!.Counts;
        Assert.True(counts.Opened >= before.Count);
        foreach (int id in before)
        {
            var t = sim.TieById(id);
            if (t == null) continue; // lapsed (or ended)
            Assert.False(t.Open);
            Assert.True(t.Renewed >= died);
            output.WriteLine($"{sim.TieSubjectName(t)}: renewed {Simulation.GradeName(t.Grade)} at {t.Share:P1}");
        }
        output.WriteLine($"opened {counts.Opened}, renewed {counts.Renewed} (lower {counts.RenewedLower}), lapsed {counts.Lapsed}");
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ peace terms

    /// <summary>Years of tribute owed under a peace become a tribute tie with an end date at the next month.</summary>
    [Fact]
    public void APeaceTributeBecomesATie()
    {
        var (data, at, _, _, dt) = TiedWorld(On);
        var sim = Simulation.NewGame(data, 4);
        int a = Id(sim, at), d = Id(sim, dt);
        int until = sim.State.Day + 5 * 365;
        sim.State.Diplomacy.Tributes.Add(new TributeDue { Payer = d, Receiver = a, Monthly = 1.0, Until = until });
        NextMonth(sim);
        Assert.Empty(sim.State.Diplomacy.Tributes);
        var t = Assert.Single(sim.TiesOwedBy(d), x => x.Overlord == a);
        Assert.Equal(TieGrade.Tribute, t.Grade); // the peace's tribute replaced the gifts tie on the same pair
        Assert.Equal(until, t.Until);
        Assert.Equal(1, sim.State.Diplomacy.Ties!.Counts.MadeByPeace);
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ commands

    /// <summary>The homage's subject renounces: the tie ends and so does the homage, its view.</summary>
    [Fact]
    public void RenouncingEndsTheTieAndItsHomage()
    {
        var (data, at, bt, _, _) = TiedWorld(On);
        var sim = Simulation.NewGame(data, 5);
        int a = Id(sim, at), b = Id(sim, bt);
        var t = Assert.Single(sim.TiesOwedBy(b));
        Assert.Null(sim.CannotRenounceTie(b, t.Id));
        Assert.NotNull(sim.CannotRenounceTie(a, t.Id));
        var r = sim.Execute(new RenounceTieCmd(b, t.Id));
        Assert.True(r.Ok, r.Text);
        Assert.Empty(sim.TiesOwedBy(b));
        Assert.DoesNotContain(sim.State.Diplomacy.Homages, h => h.Subject == b);
        Assert.Empty(sim.CheckInvariants());
    }

    /// <summary>A tie does not outlast a war between its two ends: the next month it is at an end, counted as such.</summary>
    [Fact]
    public void AWarBetweenTheTwoEndsEndsTheTie()
    {
        var (data, at, _, _, dt) = TiedWorld(On);
        var sim = Simulation.NewGame(data, 5);
        int a = Id(sim, at), d = Id(sim, dt);
        var t = Assert.Single(sim.TiesOwedBy(d), x => x.Overlord == a);
        Assert.NotEqual(TieGrade.Service, t.Grade); // gifts: not homage, so the war may be declared
        sim.StartWar(a, d, WarAimKind.Conquest, sim.ProvincesOf(d).Take(1).ToList(), callAllies: false);
        NextMonth(sim);
        Assert.Null(sim.TieById(t.Id));
        Assert.Equal(1, sim.State.Diplomacy.Ties!.Counts.BrokenByWar);
        Assert.Empty(sim.CheckInvariants());
    }

    /// <summary>
    /// A court demands a tie of the people of an unheld province next to it: they accept what is below their sum, pay it
    /// from their own market (in goods where coinless, else coin), and the province stays unheld.
    /// </summary>
    [Fact]
    public void ACourtTiesAPeopleWithoutAState()
    {
        var probe = Simulation.NewGame(w.Data, 1);
        int p = FoundingTests.MakeUnheld(probe);
        int owner = -1;
        foreach (int q in probe.Map.Provinces[p].Neighbors) if (probe.State.Provinces[q].Owner >= 0) { owner = probe.State.Provinces[q].Owner; break; }
        string tag = probe.State.Countries[owner].Tag;
        var sc = JsonSerializer.Deserialize<ScenarioDef>(w.Source.ReadBytes("history/setup.json"), Json.Data)!;
        foreach (var c in sc.Countries) c.Provinces.Remove(p);
        var src = new MemoryDataSource(w.Source);
        src.Put("history/setup.json", JsonSerializer.SerializeToUtf8Bytes(sc, Json.DataWrite));
        src.Put("common/defines/99_test_defines.json", "{ " + On + ", \"founding_horizon_years\": 0 }");
        var sim = Simulation.NewGame(GameData.Load(src), 6);
        int c0 = Id(sim, tag);
        Assert.True(sim.Unheld(p));
        string? why = sim.CannotDemandTie(c0, p, out var sum);
        output.WriteLine($"{sim.ProvinceName(p)} ({sim.TotalPop(p):F1}k): {why ?? "may demand"}; refuse {sum?.Sum:F2}, income {sum?.Income:F2}, pull {sum?.Pull:F2}");
        if (why != null) return; // too small to be worth a tie in this world: the reason is the result
        var r = sim.Execute(new DemandTieCmd(c0, p));
        Assert.True(r.Ok, r.Text);
        var t = Assert.Single(sim.TiesOnPeople(p));
        Assert.Equal(c0, t.Overlord);
        Assert.Equal(-1, t.Subject);
        for (int i = 0; i < 14; i++) NextMonth(sim);
        Assert.True(sim.Unheld(p));
        var n = sim.State.Diplomacy.Ties!.Counts;
        Assert.Equal(1, n.MadeOnPeoples);
        Assert.True(n.PaidCoin + n.PaidGoods > 0);
        for (int g = 0; g < n.GoodsSent.Length; g++) Assert.Equal(n.GoodsSent[g], n.GoodsArrived[g], 9);
        Assert.Empty(sim.CheckInvariants());

        // The court takes the land the day before a due: the due finds the people held and ends the tie (absorbed), unpaid.
        t = Assert.Single(sim.TiesOnPeople(p));
        while (sim.State.Day < t.NextDue - 1) sim.Tick();
        double paid = n.PaidCoin + n.PaidGoods;
        sim.SetOwner(p, c0);
        sim.Tick();
        Assert.Empty(sim.TiesOnPeople(p));
        Assert.Equal(1, n.Absorbed);
        Assert.Equal(paid, n.PaidCoin + n.PaidGoods);
    }

    // ------------------------------------------------------------------ saved

    /// <summary>The record is saved and loaded: the loaded game hashes as the saved one and runs on to the same state.</summary>
    [Fact]
    public void TiesSurviveASave()
    {
        var (data, _, _, _, _) = TiedWorld(On);
        var sim = Simulation.NewGame(data, 8);
        Days(sim, 400);
        Assert.NotEmpty(sim.RealmTies);
        var copy = SaveGame.Load(data, SaveGame.Serialize(sim), out _);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(copy.State));
        Assert.Equal(sim.RealmTies.Count, copy.RealmTies.Count);
        Days(sim, 400);
        Days(copy, 400);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(copy.State));
        Assert.Empty(copy.CheckInvariants());
    }

    /// <summary>The sums and the breakdowns read and never write: asking every month changes nothing.</summary>
    [Fact]
    public void TheSumsReadOnly()
    {
        var (data, _, _, _, _) = TiedWorld(On);
        var asked = Simulation.NewGame(data, 9);
        var plain = Simulation.NewGame(data, 9);
        for (int i = 0; i < 400; i++)
        {
            if (i % 30 == 0)
                foreach (var t in asked.RealmTies.ToList())
                {
                    var s = asked.TieSubjectSum(t);
                    asked.TieSumBreakdown(s);
                    asked.TieSideBreakdown(asked.TieOverlordSide(t.Overlord, s), s);
                    asked.CannotRenounceTie(t.Subject, t.Id);
                }
            asked.Tick();
            plain.Tick();
        }
        Assert.Equal(SaveGame.StateHash(plain.State), SaveGame.StateHash(asked.State));
    }
}
