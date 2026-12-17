using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>Wealth W1: the holding bands (sim/Systems/Wealth*.cs, docs/design/wealth.md §15 W1).</summary>
[Collection("world")]
public class WealthTests
{
    readonly WorldFixture w;
    static GameData? dataWealth;

    public WealthTests(WorldFixture fixture) { w = fixture; }

    GameData DataWealth => dataWealth ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"wealth_bands\": true }"));

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    static void NextMonth(Simulation sim)
    {
        do sim.Tick(); while (!sim.Date.IsFirstOfMonth);
    }

    static void Months(Simulation sim, int n) { for (int i = 0; i < n; i++) NextMonth(sim); }

    static Simulation Clone(Simulation sim) => SaveGame.Load(sim.Data, SaveGame.Serialize(sim), out _);

    /// <summary>Runs a month at a time, with the invariants and the money account checked each month.</summary>
    static void Checked(Simulation sim, MoneyAccount acc, int months)
    {
        for (int i = 0; i < months; i++)
        {
            NextMonth(sim);
            Assert.Empty(sim.CheckInvariants());
            var u = acc.Unexplained(sim);
            double scale = 1 + sim.MoneyBalances().Sum(Math.Abs);
            foreach (double x in u) Assert.True(Math.Abs(x) < 1e-9 * scale, $"unexplained {x} on {sim.Date}");
        }
    }

    static double PeasantCoinPerHead(Simulation sim)
    {
        var (coin, _, people) = sim.WealthTotals();
        return (coin[0] + coin[1] + coin[2]) / Math.Max(1e-9, people[0] + people[1] + people[2]);
    }

    // ------------------------------------------------------------------ off, and on with the books closed

    [Fact]
    public void WealthOffChangesNothingWithTheLedgerOn()
    {
        // wealth_bands is off in the data. With the ledger on and wealth off, the state is the ledger's as it was before
        // W1: a golden hash from main 1f4400e (frontiers, production P1 and court step 4 merged), taken by this test's run on that code.
        // Disease by road landed after the pin was taken (save format 15), so it is off here and the state carries the
        // format number the pin was taken under.
        Assert.False(w.Data.Defines.WealthBands);
        var data = GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"ledger_enabled\": true, " + WorldFixture.OffFrom("disease_trodden_links") + " }"));
        var sim = Simulation.NewGame(data, 4);
        sim.State.Version = 14;
        Days(sim, 500);
        Assert.True(sim.LedgerOn);
        Assert.False(sim.WealthOn);
        Assert.Null(sim.State.Money!.Wealth);
        Assert.Null(sim.State.Money!.Ledger!.Pops);
        Assert.Equal("1EDE63E72C650FE1", SaveGame.StateHash(sim.State));
    }

    [Fact]
    public void BooksCloseWithTheBands()
    {
        // The account closes every month with the bands holding coin, no transfer names no one, nothing is made from
        // nothing after the opening, and every band, grain slot, land share and claim is well formed.
        foreach (ulong seed in new[] { 1UL, 2UL })
        {
            var sim = Simulation.NewGame(DataWealth, seed);
            var acc = sim.EnsureMoneyAccount();
            NextMonth(sim);
            Assert.True(sim.LedgerOn);
            Assert.True(sim.WealthOn);
            Assert.NotNull(sim.State.Money!.Ledger!.Pops);
            Checked(sim, acc, 30);
            int k = MoneyAccount.Kinds;
            for (int i = 0; i < acc.Flow.Length; i++)
            {
                if (acc.Flow[i] == 0) continue;
                int f = i / k % k, t = i % k;
                Assert.False(f == (int)HolderKind.None || t == (int)HolderKind.None, $"{(MoneyCause)(i / (k * k))} {(HolderKind)f} -> {(HolderKind)t}: {acc.Flow[i]}");
            }
            // The bands sold, bought, paid dues in coin, kind and labour, and the clergy got the tithe.
            Assert.True(acc.Get(MoneyCause.Sale, HolderKind.Market, HolderKind.Pops) > 0);
            Assert.True(acc.Get(MoneyCause.Purchase, HolderKind.Pops, HolderKind.Market) > 0);
            Assert.True(sim.WealthWorld(WealthCounter.DuesCoin) > 0);
            Assert.True(sim.WealthWorld(WealthCounter.DuesKind) > 0);
            Assert.True(sim.WealthWorld(WealthCounter.DuesLabour) > 0);
            Assert.True(sim.WealthWorld(WealthCounter.LabourDays) > 0);
            Assert.True(sim.WealthWorld(WealthCounter.TitheKind) > 0);
            // No band holds less than nothing.
            var (coin, _, _) = sim.WealthTotals();
            Assert.All(coin, c => Assert.True(c >= 0));
        }
    }

    [Fact]
    public void TheLordsChestIsIncomeLessSpendingAndTheBandsReceiveIt()
    {
        // Under W1 the lords' dues come from the bands (not the markets) and their spending goes to the bands (servants'
        // wages, the retinue) and to the markets of their holdings (purchases); the lords' balances are exactly what
        // was booked in and out (the account's residual for lords is zero each month).
        var sim = Simulation.NewGame(DataWealth, 3);
        var acc = sim.EnsureMoneyAccount();
        NextMonth(sim);
        Checked(sim, acc, 14);
        Assert.True(acc.Get(MoneyCause.LordIncome, HolderKind.Pops, HolderKind.Lord) > 0);
        Assert.Equal(0, acc.Get(MoneyCause.LordIncome, HolderKind.Market, HolderKind.Lord));
        Assert.True(acc.Get(MoneyCause.Wages, HolderKind.Lord, HolderKind.Pops) > 0);
        Assert.True(acc.Get(MoneyCause.LordRetinue, HolderKind.Lord, HolderKind.Pops) > 0);
        Assert.True(acc.Get(MoneyCause.LordHousehold, HolderKind.Lord, HolderKind.Market) > 0);
        double inLord = 0, outLord = 0;
        int k = MoneyAccount.Kinds;
        for (int i = 0; i < acc.Flow.Length; i++)
        {
            int f = i / k % k, t = i % k;
            if (t == (int)HolderKind.Lord && f != t) inLord += acc.Flow[i];
            if (f == (int)HolderKind.Lord && f != t) outLord += acc.Flow[i];
        }
        var lg = sim.State.Money!.Ledger!;
        double now = lg.Lord.Sum();
        Assert.True(Math.Abs(acc.Unexplained(sim)[(int)HolderKind.Lord]) < 1e-9 * (1 + now));
        Assert.True(inLord > 0 && outLord > 0);
    }

    // ------------------------------------------------------------------ paired runs

    [Fact]
    public void ABadHarvestBringsArrearsAndBarnSales()
    {
        // The same world from the eve of the 1337 harvest: a bad harvest everywhere against a normal one. The bands have
        // less grain to pay their dues in kind, so more goes unpaid and is owed, and the barns sell more.
        var bad = Simulation.NewGame(DataWealth, 2);
        while (!(bad.Date.Month == bad.D.HarvestMonth - 1 && bad.Date.Day == 31)) bad.Tick();
        var normal = Clone(bad);
        foreach (var pd in bad.Map.Provinces)
        {
            if (pd.Sea) continue;
            bad.P(pd.Id).Weather = -3;
            normal.P(pd.Id).Weather = 0;
        }
        double kind0 = bad.WealthWorld(WealthCounter.DuesKind), arr0 = bad.WealthWorld(WealthCounter.ArrearsAdded);
        Months(bad, 12);
        Months(normal, 12);
        double kindBad = bad.WealthWorld(WealthCounter.DuesKind) - kind0, kindNormal = normal.WealthWorld(WealthCounter.DuesKind) - kind0;
        double arrBad = bad.WealthWorld(WealthCounter.ArrearsAdded) - arr0, arrNormal = normal.WealthWorld(WealthCounter.ArrearsAdded) - arr0;
        Console.WriteLine($"bad harvest: kind {kindBad:F1} against {kindNormal:F1}, arrears {arrBad:F1} against {arrNormal:F1}, " +
                          $"loans {bad.WealthWorld(WealthCounter.LoansMade):F1} against {normal.WealthWorld(WealthCounter.LoansMade):F1}, " +
                          $"barn grain sold {bad.WealthWorld(WealthCounter.KindSold):F1} against {normal.WealthWorld(WealthCounter.KindSold):F1}");
        // Grain is dearer, so the kind paid is worth about as much in gold from fewer rations; what the bands lack they
        // owe, and they eat (and pay for) more of the holders' barns.
        Assert.True(arrBad > arrNormal, $"arrears {arrBad:F1} after a bad harvest against {arrNormal:F1}");
        Assert.True(bad.WealthWorld(WealthCounter.KindSold) > normal.WealthWorld(WealthCounter.KindSold));
        Assert.Empty(bad.CheckInvariants());
    }

    [Fact]
    public void CoinPoorBandsPayLessInCoinAndOweMore()
    {
        // The same world opened with a quarter of the coin (money_months 0.75 against 3): the bands hold less coin
        // against the same dues, so less of what they pay is coin and more is owed.
        var rich = Simulation.NewGame(DataWealth, 5);
        var poor = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"wealth_bands\": true, \"money_months\": 0.75 }")), 5);
        Months(rich, 24);
        Months(poor, 24);
        double Share(Simulation s) => s.WealthWorld(WealthCounter.DuesCoin) /
            (s.WealthWorld(WealthCounter.DuesCoin) + s.WealthWorld(WealthCounter.DuesKind) + s.WealthWorld(WealthCounter.ArrearsAdded));
        Assert.True(Share(poor) < Share(rich), $"coin share of dues {Share(poor):P1} coin-poor against {Share(rich):P1}");
        Assert.True(PeasantCoinPerHead(poor) < PeasantCoinPerHead(rich));
        Assert.Empty(poor.CheckInvariants());
    }

    [Fact]
    public void RaisedRentsTakeMoreAndLeaveTheBandsPoorer()
    {
        // The same world with the holders' rent raised by half everywhere against the rent as it is: the bands pay more
        // dues and keep less coin.
        var raised = Simulation.NewGame(DataWealth, 6);
        var asIs = Simulation.NewGame(DataWealth, 6);
        NextMonth(raised);
        NextMonth(asIs);
        var ws = raised.State.Wages!;
        for (int p = 0; p < ws.RentShare.Length; p++) ws.RentShare[p] *= 1.5;
        Months(raised, 18);
        Months(asIs, 18);
        double Dues(Simulation s) => s.WealthWorld(WealthCounter.DuesCoin) + s.WealthWorld(WealthCounter.DuesKind) +
                                     s.WealthWorld(WealthCounter.DuesLabour) + s.WealthWorld(WealthCounter.ArrearsAdded);
        Assert.True(Dues(raised) > Dues(asIs), $"dues {Dues(raised):F0} with rents raised against {Dues(asIs):F0}");
        Assert.True(PeasantCoinPerHead(raised) < PeasantCoinPerHead(asIs));
        Assert.Empty(raised.CheckInvariants());
    }

    [Fact]
    public void APlagueLeavesTheSurvivorsMoreCoinEach()
    {
        // The same world with half of every pop dead at the start against none: the same coin among half the people.
        var plague = Simulation.NewGame(DataWealth, 7);
        var none = Simulation.NewGame(DataWealth, 7);
        foreach (var ps in plague.State.Provinces)
            foreach (var g in ps.Pops) g.Size *= 0.5;
        Months(plague, 18);
        Months(none, 18);
        Assert.True(PeasantCoinPerHead(plague) > PeasantCoinPerHead(none), $"{PeasantCoinPerHead(plague):F4} against {PeasantCoinPerHead(none):F4}");
        Assert.Empty(plague.CheckInvariants());
    }

    // ------------------------------------------------------------------ where coin is not used

    [Fact]
    public void ACoinlessPlacePaysInKindAndLabourWithNoCoin()
    {
        // Earth with one box declared coinless (L9; the globe's Americas are coinless in its data). With the bands on, its
        // markets and bands hold no coin, its dues are paid in grain and in labour, and the books close.
        var root = WorldFixture.FindRoot();
        var earth = new LayeredDataSource(Path.Combine(root, "data"), null, WorldInfo.Find(root, "earth"));
        const string coinless = """
            { "wealth_bands": true, "metal_regions": [
              { "id": "test_coinless", "name": "Test", "lat": [55, 75], "lon": [30, 80], "ratio": 11, "ratio_status": "design",
                "gold_share": 0.3, "gold_share_status": "design", "coin_use": false, "source": "test" } ] }
            """;
        var sim = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(earth, coinless)), 1);
        var acc = sim.EnsureMoneyAccount();
        NextMonth(sim);
        Assert.True(sim.WealthOn);
        var mm = sim.State.Money!;
        var dry = Enumerable.Range(0, mm.Markets.Count).Where(m => sim.MetalRegionAt(mm.Markets[m].Town).Id == "test_coinless").ToHashSet();
        var dryProvinces = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && dry.Contains(sim.MarketOf(p))).ToList();
        Assert.NotEmpty(dryProvinces);
        var lg = mm.Ledger!;
        foreach (int m in dry) Assert.Equal(0, lg.Opening[m * 2] + lg.Opening[m * 2 + 1]); // opened with no coin
        double kind = 0, labour = 0, coinDues = 0;
        for (int month = 0; month < 24; month++)
        {
            Checked(sim, acc, 1);
            foreach (int p in dryProvinces)
            {
                kind += sim.WealthCount(p, WealthCounter.DuesKind);
                labour += sim.WealthCount(p, WealthCounter.DuesLabour);
                coinDues += sim.WealthCount(p, WealthCounter.DuesCoin);
            }
        }
        // Coin reaches the box only by booked payments from outside it (a lord of both sides paying his servants), never
        // from no one: the account closed every month above. What reaches it goes out again by weight with the dues
        // (design §9.2; Rus' paid the Horde's tribute in silver by weight), so it does not build up there: the box holds
        // less than six months of what leaves. The globe's Americas, with no coin anywhere, keep none.
        double held = dry.Sum(m => mm.Markets[m].Coin); // the markets' transit and their bands' coin (RecountCoin)
        Assert.True(kind > 0, "no dues in kind where coin is not used");
        Assert.True(labour > 0, "no labour dues where coin is not used");
        Assert.True(coinDues < kind, $"dues in metal {coinDues} against {kind} in kind");
        Assert.True(held < 0.25 * coinDues, $"the box holds {held} of metal against {coinDues} gone out with the dues in two years");
    }

    // ------------------------------------------------------------------ saves

    [Fact]
    public void TheBandsSurviveASaveAndLoad()
    {
        var sim = Simulation.NewGame(DataWealth, 8);
        Days(sim, 400 + 17); // mid-month: the markets' coin is recounted at fixed points, never carried
        var copy = Clone(sim);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(copy.State));
        Assert.True(copy.WealthOn);
        Days(sim, 250);
        Days(copy, 250);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(copy.State));
        Assert.Empty(copy.CheckInvariants());
    }
}
