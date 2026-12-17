using System.Reflection;
using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>Lords living to their estate (sim/Systems/WealthLords.cs; docs/design/wealth.md §20), in pairs.</summary>
[Collection("world")]
public class WealthLordsTests
{
    readonly WorldFixture w;
    static GameData? dataOn, dataOff;

    public WealthLordsTests(WorldFixture fixture) { w = fixture; }

    GameData DataOn => dataOn ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"wealth_bands\": true }"));
    GameData DataOff => dataOff ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"wealth_bands\": true, \"lords_live_to_estate\": false }"));

    static void NextMonth(Simulation sim) { do sim.Tick(); while (!sim.Date.IsFirstOfMonth); }
    static Simulation Clone(Simulation sim) => SaveGame.Load(sim.Data, SaveGame.Serialize(sim), out _);

    static object? Call(Simulation sim, string name, params object[] args) =>
        typeof(Simulation).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .First(x => x.Name == name && x.GetParameters().Length == args.Length).Invoke(sim, args);

    static void Checked(Simulation sim, MoneyAccount acc, int months)
    {
        for (int i = 0; i < months; i++)
        {
            NextMonth(sim);
            var bad = sim.CheckInvariants();
            Assert.True(bad.Count == 0, $"{sim.Date}: {string.Join("; ", bad.Take(3))}");
            var u = acc.Unexplained(sim);
            double scale = 1 + sim.MoneyBalances().Sum(Math.Abs);
            foreach (double x in u) Assert.True(Math.Abs(x) < 1e-9 * scale, $"unexplained {x} on {sim.Date}");
        }
    }

    static double LordsShare(Simulation sim)
    {
        var b = sim.MoneyBalances();
        double all = b.Sum();
        return all > 0 ? b[(int)HolderKind.Lord] / all : 0;
    }

    [Fact]
    public void LivingToTheEstateSpendsWhatTheFixedShareSaved()
    {
        // Same seed, ten years: with the estate the lords hold less of the metal, the books close every month, and the
        // spending is the household, retinue, alms, show and plate; without it none of that state exists.
        var on = Simulation.NewGame(DataOn, 1);
        var off = Simulation.NewGame(DataOff, 1);
        var acc = on.EnsureMoneyAccount();
        Checked(on, acc, 120);
        for (int i = 0; i < 120; i++) NextMonth(off);
        Assert.True(LordsShare(on) < LordsShare(off), $"lords' share of the metal: {LordsShare(on):F3} living to their estate, {LordsShare(off):F3} on a fixed share");
        Assert.True(on.LordFlowTotal(LordFlow.Alms) > 0, "no alms");
        Assert.True(on.LordFlowTotal(LordFlow.Household) > 0.5 * on.LordFlowTotal(LordFlow.Income), "the household is the most of the spending");
        Assert.Null(off.State.Money!.Ledger!.Plate);
        Assert.Empty(off.State.Money!.Wealth!.LordStandard);
        Assert.Empty(off.State.Money!.Wealth!.LordFlows);
        Assert.Empty(off.State.Money!.Wealth!.LordNetLast);
    }

    [Fact]
    public void AStruckEstateRunsIntoDebtWhileTheStandardFallsSlowly()
    {
        var sim = Simulation.NewGame(DataOn, 2);
        for (int i = 0; i < 24; i++) NextMonth(sim);
        var l = sim.State.Realm.Lords.Where(x => x.Alive && sim.HoldingsOf(x.Id).Count > 0).OrderByDescending(x => x.LastIncome).ThenBy(x => x.Id).First();
        var struck = Clone(sim);
        var sl = struck.State.Realm.Lords[l.Id];
        // The lord's lands lose their people (a plague on its estates): its income falls by most.
        foreach (int p in struck.HoldingsOf(sl.Id)) foreach (var g in struck.State.Provinces[p].Pops) g.Size *= 0.2;
        for (int i = 0; i < 12; i++) { NextMonth(sim); NextMonth(struck); }
        double standard = struck.State.Money!.Wealth!.LordStandard[sl.Id];
        double allows = Math.Max(0, sl.LastIncome * (1 - struck.D.LordAlmsShare) - sl.LastRetinue - sl.LastBuilding);
        Assert.True(standard > allows, $"the household's standard {standard} already down to what the income allows ({allows})");
        double wealthStruck = struck.CoinValue(Holder.Lord(sl.Id)) + struck.CoinValue(Holder.Plate(sl.Id)) - struck.OwedBy(Holder.Lord(sl.Id));
        double wealthWhole = sim.CoinValue(Holder.Lord(l.Id)) + sim.CoinValue(Holder.Plate(l.Id)) - sim.OwedBy(Holder.Lord(l.Id));
        Assert.True(wealthStruck < wealthWhole, $"the struck lord's coin, plate less debts {wealthStruck} against {wealthWhole}");
        Assert.Empty(struck.CheckInvariants());
    }

    [Fact]
    public void PlateIsMeltedBeforeALordRunsIntoDebt()
    {
        var sim = Simulation.NewGame(DataOn, 3);
        for (int i = 0; i < 3; i++) NextMonth(sim);
        var l = sim.State.Realm.Lords.Where(x => x.Alive && sim.HoldingsOf(x.Id).Count > 0).OrderByDescending(x => sim.CoinValue(Holder.Lord(x.Id))).ThenBy(x => x.Id).First();
        var lord = Holder.Lord(l.Id);
        var market = Holder.Market(sim.MarketOf(l.Seat));
        double coin = sim.CoinValue(lord);
        Assert.True(coin > 0);
        // Half the chest made into plate, the rest spent: then a payment of a quarter of the old chest.
        Call(sim, "MoveValue", lord, Holder.Plate(l.Id), MoneyCause.PlateMade, coin / 2);
        Call(sim, "MoveValue", lord, market, MoneyCause.LordHousehold, coin);
        Call(sim, "SyncView", lord);
        Assert.Equal(0, sim.CoinValue(lord), 9);
        double plate = sim.CoinValue(Holder.Plate(l.Id));
        double level = sim.RealmSilverLevel(l.Realm);
        sim.Pay(lord, market, MoneyCause.LordHousehold, coin / 4 / level);
        Assert.Equal(0, sim.OwedBy(lord), 6);
        Assert.Equal(plate - coin / 4, sim.CoinValue(Holder.Plate(l.Id)), 6);
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void SeedIsRepaidInKindFromABandToItsCreditor()
    {
        // The seam with production's seed advances (production.md §14 P1b): a band's grain goes to a lord's barn at its
        // seat, or to another band; no more than it holds; nothing with the bands off.
        var sim = Simulation.NewGame(DataOn, 2);
        for (int i = 0; i < 13; i++) NextMonth(sim);
        var ws = sim.State.Money!.Wealth!;
        int NB = WealthState.Bands, NS = WealthState.Slots;
        var l = sim.State.Realm.Lords.Where(x => x.Alive && x.Seat >= 0).OrderBy(x => x.Id).First();
        int p = Enumerable.Range(0, sim.Map.Count).First(q => !sim.Map.Provinces[q].Sea && q != l.Seat && ws.Grain[q * NS + 2] > 1);
        double grain = ws.Grain.Sum(), food = sim.State.Provinces.Sum(x => x.Food);
        double had = ws.Grain[p * NS + 2], barn = ws.Grain[l.Seat * NS + WealthState.HolderBarn];
        double got = sim.RepayInKind(p, 2, Holder.Lord(l.Id), had / 2);
        Assert.Equal(had / 2, got, 9);
        Assert.Equal(had / 2, ws.Grain[p * NS + 2], 9);
        Assert.Equal(barn + had / 2, ws.Grain[l.Seat * NS + WealthState.HolderBarn], 9);
        Assert.Equal(had / 2, sim.RepayInKind(p, 2, Holder.Band(p, 6), had), 9); // more than it holds: what it holds
        Assert.Equal(0, ws.Grain[p * NS + 2], 9);
        Assert.Equal(grain, ws.Grain.Sum(), 6);
        Assert.Equal(food, sim.State.Provinces.Sum(x => x.Food), 6);
        var off = Simulation.NewGame(w.Data, 2);
        Assert.Equal(0, off.RepayInKind(p, 2, Holder.Lord(l.Id), 1));
    }

    [Fact]
    public void ADeadHeadLeavesHisBequestToTheChurchOfTheSeat()
    {
        var sim = Simulation.NewGame(DataOn, 1);
        for (int i = 0; i < 7; i++) NextMonth(sim); // a reckoning has seen each lord's head
        var l = sim.State.Realm.Lords.Where(x => x.Alive && sim.HoldingsOf(x.Id).Count > 0 && sim.Map.Provinces[x.Seat].Sea == false)
            .OrderByDescending(x => sim.CoinValue(Holder.Lord(x.Id))).ThenBy(x => x.Id).First();
        var died = Clone(sim);
        died.State.Money!.Wealth!.LordHead[l.Id] = l.Head + 2; // the head last seen was another (the stored value is the head + 1)
        double before = sim.BandCoin(l.Seat, 7), beforeDied = died.BandCoin(l.Seat, 7);
        for (int i = 0; i < 7; i++) { NextMonth(sim); NextMonth(died); }
        double gainDied = died.BandCoin(l.Seat, 7) - beforeDied, gain = sim.BandCoin(l.Seat, 7) - before;
        Assert.True(died.LordFlowTotal(LordFlow.Bequests) > sim.LordFlowTotal(LordFlow.Bequests), "no bequest booked");
        Assert.True(gainDied > gain, $"the clergy of the seat gained {gainDied} after the head's death, {gain} without it");
        Assert.Empty(died.CheckInvariants());
    }
}

/// <summary>Metal by weight leaves places where coin is not used (sim/Systems/WealthWeight.cs; design §9.4), in pairs.</summary>
[Collection("world")]
public class MetalByWeightTests
{
    static void NextMonth(Simulation sim) { do sim.Tick(); while (!sim.Date.IsFirstOfMonth); }

    static GameData Earth(string extra)
    {
        var root = WorldFixture.FindRoot();
        var earth = new LayeredDataSource(Path.Combine(root, "data"), null, WorldInfo.Find(root, "earth"));
        return GameData.Load(WorldFixture.WithDefines(earth, $$"""
            { "wealth_bands": true, {{extra}} "metal_regions": [
              { "id": "test_coinless", "name": "Test", "lat": [55, 75], "lon": [30, 80], "ratio": 11, "ratio_status": "design",
                "gold_share": 0.3, "gold_share_status": "design", "coin_use": false, "source": "test" } ] }
            """));
    }

    static readonly BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    static double Move(Simulation sim, Holder from, Holder to, Metal metal, double x) =>
        (double)typeof(Simulation).GetMethod("MoveMetal", Any)!.Invoke(sim, new object[] { from, to, MoneyCause.BullionCarried, metal, x })!;

    static void Carry(Simulation sim) => typeof(Simulation).GetMethod("CoinlessMetalOut", Any)!.Invoke(sim, null);

    /// <summary>Total metal by kind in the ledger (silver, gold), summed over every market holder and the rest by value.</summary>
    static double Total(Simulation sim) => sim.MoneyBalances().Sum();

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void MetalByWeightIsCarriedTowardCoin(ulong seed)
    {
        // A constructed case, not a ratio of two histories: every coinless market's own metal is emptied into a coin-using
        // market, then one coinless market next to coin is given a known stock of silver and gold, and the rule
        // (CoinlessMetalOut, called alone, nothing else of the month) runs month by month. What must hold whatever the
        // world's history: each month the stated share 1 - exp(-1/coinless_metal_out_months) of each metal leaves it, all
        // of it to linked markets nearer to coin, split by 1 / the link's days; no other market's metal moves; nothing is
        // made or lost and the account explains every movement; with the rule off (0 months) nothing moves.
        var on = Simulation.NewGame(Earth(""), seed);
        var acc = on.EnsureMoneyAccount();
        NextMonth(on);
        var mm = on.State.Money!;
        int nm = mm.Markets.Count;
        var dry = Enumerable.Range(0, nm).Where(on.MarketCoinless).ToHashSet(); // the test box (and any coinless region the world declares)
        Assert.Contains(dry, m => on.MetalRegionAt(mm.Markets[m].Town).Id == "test_coinless");
        var links = on.MarketLinks;
        int Other(int li, int m) => links[li].A == m ? links[li].B : links[li].A;
        // A coinless market with at least one link to a coin-using market not at war with it.
        int src = dry.Where(m => on.LinksOfMarket(m).Any(li => !dry.Contains(Other(li, m)) && !on.AtWar(on.MarketCountry(m), on.MarketCountry(Other(li, m))))).Min();
        var nearer = on.LinksOfMarket(src).Where(li => !dry.Contains(Other(li, src)) && !on.AtWar(on.MarketCountry(src), on.MarketCountry(Other(li, src))))
            .Select(li => (Market: Other(li, src), W: 1 / Math.Max(1.0, links[li].Days))).GroupBy(x => x.Market).ToDictionary(g => g.Key, g => g.Sum(x => x.W));
        int bank = nearer.Keys.Min();
        // Empty every coinless market's own metal into the bank, then give the source a known stock from it.
        foreach (int m in dry)
            foreach (var metal in new[] { Metal.Silver, Metal.Gold })
            {
                double b = on.Balance(Holder.Market(m), metal);
                if (b > 0) Move(on, Holder.Market(m), Holder.Market(bank), metal, b);
            }
        double s0 = 0.5 * on.Balance(Holder.Market(bank), Metal.Silver), g0 = 0.5 * on.Balance(Holder.Market(bank), Metal.Gold);
        Assert.True(s0 > 0 && g0 > 0, $"the coin market holds {2 * s0} of silver and {2 * g0} of gold");
        Move(on, Holder.Market(bank), Holder.Market(src), Metal.Silver, s0);
        Move(on, Holder.Market(bank), Holder.Market(src), Metal.Gold, g0);
        var off = SaveGame.Load(Earth("\"coinless_metal_out_months\": 0,"), SaveGame.Serialize(on), out _);
        double f = 1 - Math.Exp(-1 / on.Data.Defines.CoinlessMetalOutMonths), wsum = nearer.Values.Sum();
        double total = Total(on);
        double[] Snapshot(Simulation sim) => Enumerable.Range(0, nm).SelectMany(m => new[] { sim.Balance(Holder.Market(m), Metal.Silver), sim.Balance(Holder.Market(m), Metal.Gold) }).ToArray();
        for (int month = 1; month <= 12; month++)
        {
            var before = Snapshot(on);
            Carry(on);
            var after = Snapshot(on);
            for (int x = 0; x < 2; x++)
            {
                double held = before[src * 2 + x], left = after[src * 2 + x];
                Assert.True(Math.Abs(left - (1 - f) * held) <= 1e-12 * held, $"month {month}, metal {x}: {left} left of {held}, expected {(1 - f) * held}");
                foreach (var (o, wt) in nearer)
                {
                    double got = after[o * 2 + x] - before[o * 2 + x];
                    Assert.True(Math.Abs(got - f * held * wt / wsum) <= 1e-9 * held, $"month {month}: market {o} received {got}, expected {f * held * wt / wsum}");
                }
            }
            for (int m = 0; m < nm; m++)
                if (m != src && !nearer.ContainsKey(m))
                    for (int x = 0; x < 2; x++) Assert.Equal(before[m * 2 + x], after[m * 2 + x]);
            Assert.True(Math.Abs(Total(on) - total) <= 1e-9 * total, $"month {month}: the metal came to {Total(on)} from {total}");
            double scale = 1 + on.MoneyBalances().Sum(Math.Abs);
            foreach (double r in acc.Unexplained(on)) Assert.True(Math.Abs(r) < 1e-9 * scale, $"unexplained {r} in month {month}");
        }
        // After a year (twelve months of 1 / 12) e^-1 of the stock is left at the source.
        Assert.True(Math.Abs(on.Balance(Holder.Market(src), Metal.Silver) - s0 * Math.Pow(1 - f, 12)) <= 1e-9 * s0);
        var offBefore = Snapshot(off);
        Carry(off);
        Assert.Equal(offBefore, Snapshot(off));
    }
    [Fact]
    public void AProvinceWithNoPeopleKeepsNoDivisionAndASaveRunsOn()
    {
        // Earth has provinces with no people. The bands' division of such a province is empty, not the last province
        // divided (the buffer is not state, so a game and its save differed at the next month's tithe); a save in the
        // middle of a month runs on through the month's passes with the game that was not saved.
        var data = Earth("");
        var a = Simulation.NewGame(data, 1);
        int start = a.State.Day;
        while (a.State.Day < start + 45) a.Tick();
        var row = (double[])typeof(Simulation).GetField("wDiv", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(a)!;
        int empty = 0;
        for (int p = 0; p < a.Map.Count; p++)
        {
            if (a.Map.Provinces[p].Sea || a.State.Provinces[p].Pops.Count > 0) continue;
            empty++;
            for (int k = 0; k < 17; k++) Assert.True(row[p * 17 + k] == 0, $"province {p} with no people: row {k} is {row[p * 17 + k]}");
        }
        Assert.True(empty > 0, "no province without people to test");
        var b = SaveGame.Load(data, SaveGame.Serialize(a), out _);
        for (int d = 1; d <= 20; d++)
        {
            a.Tick(); b.Tick();
            Assert.True(SaveGame.StateHash(a.State) == SaveGame.StateHash(b.State), $"diverged {d} days after the save");
        }
    }
}
