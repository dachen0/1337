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

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void ACoinlessPlacePaysInKindAndLabourWithNoCoin(ulong seed)
    {
        // A constructed case, not a measure of one history: Earth with one box declared coinless (L9). Its markets open with
        // no coin. Then one province of the box pays a known due to its crown by the dues' own call (BandsPay), first with
        // its bands' metal emptied out, then with a known stock of it. What must hold whatever the history: with no metal
        // nothing is paid in coin; the labour share is paid in days; the rest in grain up to what the bands hold, and the
        // shortfall becomes arrears, so coin + kind + labour + new arrears is the due; with metal, no more is paid by weight
        // than the bands held, and what left them is what was paid; nothing is made or lost, the account explains every
        // movement, and the game runs on with the books closed.
        var root = WorldFixture.FindRoot();
        var earth = new LayeredDataSource(Path.Combine(root, "data"), null, WorldInfo.Find(root, "earth"));
        const string coinless = """
            { "wealth_bands": true, "metal_regions": [
              { "id": "test_coinless", "name": "Test", "lat": [55, 75], "lon": [30, 80], "ratio": 11, "ratio_status": "design",
                "gold_share": 0.3, "gold_share_status": "design", "coin_use": false, "source": "test" } ] }
            """;
        var sim = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(earth, coinless)), seed);
        var acc = sim.EnsureMoneyAccount();
        NextMonth(sim);
        Assert.True(sim.WealthOn);
        var mm = sim.State.Money!;
        var dry = Enumerable.Range(0, mm.Markets.Count).Where(m => sim.MetalRegionAt(mm.Markets[m].Town).Id == "test_coinless").ToHashSet();
        Assert.NotEmpty(dry);
        var lg = mm.Ledger!;
        foreach (int m in dry) Assert.Equal(0, lg.Opening[m * 2] + lg.Opening[m * 2 + 1]); // opened with no coin

        var any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        void Move(Holder from, Holder to, Metal metal, double x) =>
            typeof(Simulation).GetMethod("MoveMetal", any)!.Invoke(sim, new object[] { from, to, MoneyCause.BullionCarried, metal, x });
        var row = (double[])typeof(Simulation).GetField("wDiv", any)!.GetValue(sim)!;
        int dl = (int)typeof(Simulation).GetField("DL", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetRawConstantValue()!;
        const int NB = WealthState.Bands;
        var ws = mm.Wealth!;
        // The box's most peopled province with a crown, and a market that uses coin to hold what is taken out.
        int p = Enumerable.Range(0, sim.Map.Count).Where(q => !sim.Map.Provinces[q].Sea && dry.Contains(sim.MarketOf(q)) && sim.State.Provinces[q].Owner >= 0)
            .OrderByDescending(q => sim.State.Provinces[q].Pops.Sum(g => g.Size)).ThenBy(q => q).First();
        int m0 = sim.MarketOf(p), c = sim.State.Provinces[p].Owner;
        int bank = Enumerable.Range(0, mm.Markets.Count).First(m => !sim.MarketCoinless(m));
        double level = sim.MarketLevel(m0);
        double BandsMetal() => Enumerable.Range(0, NB).Sum(b => sim.BandCoin(p, b));
        double Arrears() => Enumerable.Range(0, NB).Sum(b => ws.ArrearsCrown[p * NB + b]);
        void Books(string when)
        {
            double scale = 1 + sim.MoneyBalances().Sum(Math.Abs);
            foreach (double r in acc.Unexplained(sim)) Assert.True(Math.Abs(r) < 1e-9 * scale, $"unexplained {r} {when}");
        }
        for (int b = 0; b < NB; b++)
        {
            foreach (var metal in new[] { Metal.Silver, Metal.Gold })
            {
                double x = sim.Balance(Holder.Band(p, b), metal);
                if (x > 0) Move(Holder.Band(p, b), Holder.Market(bank), metal, x);
            }
            ws.ArrearsCrown[p * NB + b] = 0; // no old arrears to this payee: the due is the only call on the bands
        }
        Assert.Equal(0, BandsMetal(), 12);
        double total = sim.MoneyBalances().Sum();

        // No metal: nothing in coin, the labour share in days, the rest in grain or owed.
        const double due = 50, labourShare = 0.25;
        double a0 = Arrears();
        var (coin, kind, labour) = sim.BandsPay(p, Holder.Crown(c), MoneyCause.CrownLand, due, labourShare, true, row, p * dl);
        Assert.True(coin + kind + labour > 0, "the province's bands took nothing to pay from");
        Assert.Equal(0, coin);
        Assert.Equal(labourShare * due, labour, 9);
        Assert.Equal(due, coin + kind + labour + (Arrears() - a0), 9);
        Assert.Equal(total, sim.MoneyBalances().Sum(), 6);
        Books("after a due paid with no metal");

        // A known stock of metal by weight: no more paid than held, and what left the bands is what was paid.
        double s0 = 0.25 * sim.Balance(Holder.Market(bank), Metal.Silver);
        Assert.True(s0 > 0);
        Move(Holder.Market(bank), Holder.Band(p, 1), Metal.Silver, s0);
        double held = BandsMetal();
        a0 = Arrears();
        (coin, kind, labour) = sim.BandsPay(p, Holder.Crown(c), MoneyCause.CrownLand, due, labourShare, true, row, p * dl);
        Assert.True(coin * level <= held * (1 + 1e-12), $"paid {coin * level} by weight with {held} held");
        Assert.Equal(held - coin * level, BandsMetal(), 9);
        Assert.Equal(due, coin + kind + labour + (Arrears() - a0), 9);
        Assert.Equal(total, sim.MoneyBalances().Sum(), 6);
        Books("after a due paid with metal");

        Checked(sim, acc, 2);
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GrainTakenOutOfAPlaceNeverLeavesItsFoodBelowZero(bool repay)
    {
        // A constructed case: a province's bands hold uneven grain whose sum is one step above the province's food (the
        // two are one quantity kept twice and can differ in the last bit). The whole of it is taken to the crown's
        // capital in three uneven parts, as dues in kind (Deliver) or as a loan repaid by one band (RepayInKind). After
        // each part the province's food, the bands' sum and the reference agree, none is below zero, and the food taken
        // arrives (the world's food unchanged). Wrong before the fix: the last part took the bands' sum and left the
        // food at minus a rounding, which became a negative ration in the month before the harvest.
        var sim = Simulation.NewGame(DataWealth, 3);
        NextMonth(sim);
        var ws = sim.State.Money!.Wealth!;
        int NS = WealthState.Slots;
        int p = Enumerable.Range(0, sim.Map.Count).First(x => !sim.Map.Provinces[x].Sea && sim.State.Provinces[x].Pops.Count > 0
            && sim.State.Provinces[x].Owner >= 0 && sim.State.Countries[sim.State.Provinces[x].Owner].Capital is int c && c >= 0 && c != x);
        int crown = sim.State.Provinces[p].Owner, dest = sim.State.Countries[crown].Capital;
        double[] uneven = { 0.7, 0.05, 1.9, 0.3, 0.11, 0.6, 0.02, 0.4 };
        int band = 2;
        double sum = 0;
        for (int b = 0; b < WealthState.Bands; b++) { ws.Grain[p * NS + b] = repay ? (b == band ? 3.3 : 0) : uneven[b]; sum += ws.Grain[p * NS + b]; }
        double food = Math.BitDecrement(sum);
        sim.State.Provinces[p].Food = food;
        ws.FoodRef[p] = food;
        double world = sim.State.Provinces.Sum(x => x.Food), destBefore = sim.State.Provinces[dest].Food;
        double gv = (double)typeof(Simulation).GetMethod("GrainValue", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(sim, new object[] { p })!;
        double took = 0;
        foreach (double part in new[] { 0.23, 0.31, 0.66 })
        {
            took += repay ? sim.RepayInKind(p, band, Holder.Crown(crown), part * sum) : sim.Deliver(p, Holder.Crown(crown), MoneyCause.CrownLand, part * sum * gv) / gv;
            double f = sim.State.Provinces[p].Food, bands = Enumerable.Range(0, WealthState.Bands).Sum(b => ws.Grain[p * NS + b]);
            Assert.True(f >= 0 && ws.FoodRef[p] >= 0 && Enumerable.Range(0, WealthState.Bands).All(b => ws.Grain[p * NS + b] >= 0), $"food {f}, reference {ws.FoodRef[p]}, bands {bands}");
            Assert.True(Math.Abs(f - bands) <= 1e-12 * sum && Math.Abs(f - ws.FoodRef[p]) <= 1e-12 * sum, $"food {f}, bands {bands}, reference {ws.FoodRef[p]}");
            Assert.True(Math.Abs(sim.State.Provinces.Sum(x => x.Food) - world) <= 1e-9 * world, "the world's food changed");
        }
        Assert.Equal(0, sim.State.Provinces[p].Food);
        Assert.Equal(food, took, 12);
        Assert.Equal(destBefore + took, sim.State.Provinces[dest].Food, 9);
    }
}
