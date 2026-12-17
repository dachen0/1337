using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>Money and bullion (sim/Systems/Money*.cs, docs/design/money.md).</summary>
[Collection("world")]
public class MoneyTests
{
    readonly WorldFixture w;
    static GameData? dataNoMoney;

    public MoneyTests(WorldFixture fixture) { w = fixture; }

    GameData DataNoMoney => dataNoMoney ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"money_enabled\": false }"));
    static GameData? dataLedger;
    GameData DataLedger => dataLedger ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"ledger_enabled\": true }"));

    Simulation NewSim(ulong seed = 1, string? scenario = null)
    {
        var sim = Simulation.NewGame(w.Data, seed);
        if (scenario != null) Assert.Null(sim.ApplyMoneyScenario(scenario));
        return sim;
    }

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    static void NextMonth(Simulation sim)
    {
        do sim.Tick(); while (!sim.Date.IsFirstOfMonth);
    }

    static void Years(Simulation sim, int n)
    {
        int target = sim.Date.Year + n;
        while (sim.Date.Year < target || !sim.Date.IsFirstOfMonth) sim.Tick();
    }

    static double WorldLevel(Simulation sim)
    {
        double y = 0, py = 0;
        foreach (var mk in sim.State.Money!.Markets) { y += mk.Output; py += mk.Output * mk.Level; }
        return py / y;
    }

    static double Need(Simulation sim) =>
        sim.State.Money!.Markets.Sum(mk => sim.Data.Defines.MoneyMonths * mk.Mu * mk.Output);

    static double Coin(Simulation sim) => sim.State.Money!.Markets.Sum(mk => mk.Coin);

    static Simulation Clone(Simulation sim) => SaveGame.Load(sim.Data, SaveGame.Serialize(sim), out _);

    // ------------------------------------------------------------------ money off

    [Fact]
    public void HashUnchangedWithMoneyOff()
    {
        // Golden hashes of the test world (seed 3) with markets on and money off, taken from the code before money
        // (main at 216bfcd: the default world there, with wages, assemblies, the climate over time, persons, know-how and armies by source on).
        // Settlement (which landed after money) is off too: OffFrom switches off money and everything later.
        // Retaken once for the structures (agent/structures: no temperaments; pressures and institutions in the state; no
        // switch): the same values as that branch's code before money (7cc5af5) gives.
        var sim = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(w.Source, "{ " + WorldFixture.OffFrom("money") + " }")), 3);
        Assert.True(sim.MarketsOn);
        Assert.False(sim.MoneyOn);
        Assert.Null(sim.State.Money);
        sim.State.Version = 5;
        Assert.Equal("907050EA9F0BC8F6", SaveGame.StateHash(sim.State));
        Days(sim, 400);
        Assert.Equal("5F62228FB2B742C6", SaveGame.StateHash(sim.State));
        Assert.Null(sim.State.Money);
        Assert.DoesNotContain("\"Money\"", SaveGame.Serialize(sim));
        int c = sim.State.Countries.First(x => x.Alive).Id;
        Assert.Equal(0, sim.MintIncome(c));
        Assert.Equal(1, sim.SilverPriceLevel(sim.State.Countries[c].Capital));
        // No mine can stand without money.
        var mine = sim.Data.Buildings.All.First(b => b.Id == sim.Data.Defines.MineBuilding);
        Assert.NotNull(sim.CannotBuild(c, sim.ProvincesOf(c).First(), mine, checkMoney: false));
        // Nor by a lord in his own lands (before this check lords built some 1,900 mines in 50 years with money off).
        foreach (var l in sim.State.Realm.Lords.Where(l => l.Alive).Take(20))
            foreach (int p in sim.HoldingsOf(l.Id))
                Assert.NotNull(sim.CannotLordBuild(l, p, mine));
    }

    // ------------------------------------------------------------------ the start

    [Fact]
    public void StartsAtLevelOneWithIncomesWithinTwoPercent()
    {
        var on = NewSim(4);
        var off = Simulation.NewGame(DataNoMoney, 4);
        NextMonth(on);
        NextMonth(off);
        Assert.True(on.State.Money!.Calibrated);
        foreach (var mk in on.State.Money.Markets) Assert.InRange(mk.Level, 0.97, 1.03);
        // Crown incomes as without money, but for the new lines: mint fees and the mining regale (1-3% of income).
        double mint = on.State.Countries.Where(c => c.Alive).Sum(c => on.MintIncome(c.Id));
        double a = on.State.Countries.Where(c => c.Alive).Sum(c => c.LastIncome);
        double b = off.State.Countries.Where(c => c.Alive).Sum(c => c.LastIncome);
        Assert.InRange((a - mint) / b, 0.98, 1.02);
        Assert.InRange(mint / a, 0.001, 0.03);
        // The coin each market holds is what its trade needs.
        Assert.InRange(Coin(on) / Need(on), 0.97, 1.03);
    }

    [Fact]
    public void ClosedWorldKeepsItsLevelForDecades()
    {
        // No mines, no bullion in or out, no wear: coin only moves between markets. The world's level then follows
        // only its trade (Y): P × need / need₀ stays at 1 over each decade, and the coin is exactly conserved. A single
        // month a little after an output shock misses by the level's lag (money_level_months): on this seed 0.83 to 1.10
        // at the decade's end with armies by source on or off (main 216bfcd), while the decade's monthly mean stays
        // within 3.5%. So the mean is checked, not one month.
        var sim = NewSim(2, "closed");
        NextMonth(sim);
        double coin0 = Coin(sim), need0 = Need(sim);
        for (int decade = 0; decade < 3; decade++)
        {
            double sum = 0;
            int n = 0;
            for (int month = 0; month < 120; month++) { NextMonth(sim); sum += WorldLevel(sim) * Need(sim) / need0; n++; }
            Assert.InRange(Coin(sim) / coin0, 0.999, 1.001);
            Assert.InRange(sum / n, 0.95, 1.05);
            Assert.Empty(sim.CheckInvariants());
        }
    }

    [Fact]
    public void DoublingCoinDoublesPricesWithinYears()
    {
        var sim = NewSim(5, "closed");
        NextMonth(sim);
        var mm = sim.State.Money!;
        foreach (var mk in mm.Markets) { mm.Created += mk.Coin; mk.Coin *= 2; }
        double need0 = Need(sim);
        Years(sim, 4);
        Assert.InRange(WorldLevel(sim) * Need(sim) / need0, 1.8, 2.2);
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void DrainWithoutMinesLowersPrices()
    {
        var sim = NewSim(6, "nomines");
        NextMonth(sim);
        double coin0 = Coin(sim), need0 = Need(sim);
        Years(sim, 20);
        Assert.True(sim.State.Money!.Drained > 0);
        Assert.True(Coin(sim) < 0.85 * coin0, $"coin {Coin(sim) / coin0:P0} of the start");
        Assert.True(WorldLevel(sim) * Need(sim) / need0 < 0.9);
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ flows

    [Fact]
    public void CoinIsConservedAndExplained()
    {
        var sim = NewSim(7);
        for (int m = 0; m < 30; m++)
        {
            NextMonth(sim);
            Assert.Empty(sim.CheckInvariants());
        }
        var mm = sim.State.Money!;
        // Trade, the purse, carriage and Gresham move coin without making any.
        foreach (var k in new[] { CoinFlow.Taxes, CoinFlow.Carried, CoinFlow.Gresham })
            if (k == CoinFlow.Taxes) Assert.InRange(mm.WorldFlows[(int)CoinFlow.Taxes] + mm.WorldFlows[(int)CoinFlow.Spending], -1e-6, 1e-6);
            else Assert.InRange(mm.WorldFlows[(int)k], -1e-6, 1e-6);
        Assert.InRange(mm.WorldFlows[(int)CoinFlow.TradeIn] + mm.WorldFlows[(int)CoinFlow.TradeOut], -1e-6, 1e-6);
        // The level's causes add up to its log.
        for (int m = 0; m < mm.Markets.Count; m++)
            Assert.InRange(sim.LevelCauses(m).Sum(c => c.Log) - Math.Log(mm.Markets[m].Level), -1e-6, 1e-6);
        int p = sim.State.Countries.First(c => c.Alive).Capital;
        Assert.StartsWith("Prices here", sim.PriceLevelSentence(p));
    }

    [Fact]
    public void MoveCoinCarriesSilverBetweenMarkets()
    {
        var sim = NewSim(8);
        NextMonth(sim);
        var mm = sim.State.Money!;
        int a = mm.Markets[0].Town, b = mm.Markets[^1].Town;
        double ca = mm.Markets[0].Coin, cb = mm.Markets[^1].Coin;
        double s = sim.MoveCoin(a, b, 1, CoinFlow.Transfers);
        Assert.True(s > 0);
        Assert.Equal(ca - s, mm.Markets[0].Coin, 9);
        Assert.Equal(cb + s, mm.Markets[^1].Coin, 9);
        NextMonth(sim);
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ mines

    [Fact]
    public void MinesRunDownAndWaitForDepth()
    {
        var sim = NewSim(9);
        var mm = sim.State.Money!;
        Assert.NotEmpty(mm.Fields);
        var f = mm.Fields.FirstOrDefault(x => x.Known);
        Assert.NotNull(f);
        Assert.Contains(sim.Data.Defines.MineBuilding, sim.State.Provinces[f!.Province].Buildings);
        Assert.Null(sim.CannotBuild(sim.State.Provinces[f.Province].Owner, f.Province, sim.Data.Buildings.All.First(b => b.Id == sim.Data.Defines.MineBuilding), checkMoney: false) is { } why && why.Contains("ore") ? why : null);
        NextMonth(sim);
        double rich0 = sim.FieldRichness(f);
        Years(sim, 10);
        Assert.True(sim.FieldRichness(f) < rich0 || sim.MineManning(f.Province) == 0);
        // Worked out to the depth the realm reaches: nothing more until deeper ore comes within reach.
        int owner = sim.State.Provinces[f.Province].Owner;
        double reach = sim.ReachableOre(f, sim.MiningDepth(owner));
        f.Extracted = reach;
        NextMonth(sim);
        Assert.Equal(0, f.Month);
        Assert.Equal(reach, f.Extracted);
        Assert.True(sim.ReachableOre(f, 0.6) > reach && sim.ReachableOre(f, 0.8) > sim.ReachableOre(f, 0.6));
        // A province without known ore cannot take a mine.
        int other = Enumerable.Range(0, sim.Map.Count).First(p => !sim.Map.Provinces[p].Sea && sim.State.Provinces[p].Owner >= 0 && sim.FieldAt(p) == null);
        var mine = sim.Data.Buildings.All.First(b => b.Id == sim.Data.Defines.MineBuilding);
        Assert.NotNull(sim.CannotBuild(sim.State.Provinces[other].Owner, other, mine, checkMoney: false));
        // A lord is held to the same rule in his own lands.
        foreach (var l in sim.State.Realm.Lords.Where(l => l.Alive))
            foreach (int p in sim.HoldingsOf(l.Id))
                if (sim.FieldAt(p) is not { Known: true }) Assert.NotNull(sim.CannotLordBuild(l, p, mine));
    }

    // ------------------------------------------------------------------ bullion beyond the map

    [Fact]
    public void WestStaysClosedUnlessTheScenarioOpensIt()
    {
        var closed = NewSim(10);
        var open = NewSim(10, "west");
        Years(closed, 6);
        Years(open, 6);
        var w0 = closed.State.Money!.Nodes.First(n => n.Model == "west");
        var w1 = open.State.Money!.Nodes.First(n => n.Model == "west");
        Assert.False(w0.Open);
        Assert.Equal(0, w0.Total);
        Assert.True(w1.Open && w1.Total > 0);
        Assert.True(open.State.Money.Landed > 0);
        Assert.True(Coin(open) > Coin(closed));
        Assert.Empty(open.CheckInvariants());
    }

    // ------------------------------------------------------------------ coinage

    [Fact]
    public void DebasementRaisesPricesAndRepeatsYieldLess()
    {
        var sim = NewSim(11);
        NextMonth(sim);
        var country = sim.State.Countries.Where(c => c.Alive).OrderByDescending(c => sim.CountryPopulation(c.Id)).First();
        int c = country.Id;
        double g1 = sim.SeigniorageNow(c);
        Assert.True(g1 > 0);
        double treasury = country.Treasury;
        Assert.True(sim.Execute(new ChangeCoinageCmd(c, true)).Ok);
        Assert.Equal(treasury + g1, country.Treasury, 6);
        // The next step within a few years yields 0.6 of a first step, on a smaller step (0.16 against 0.2).
        double g2 = sim.SeigniorageNow(c);
        Assert.InRange(g2 / g1, 0.6 * 0.8 * 0.9, 0.6 * 0.8 * 1.1);
        Assert.True(sim.State.Money!.Realms[c].GreshamPending > 0);
        // Good coin leaves for foreign neighbours.
        NextMonth(sim);
        var r = sim.State.Money.Realms[c];
        double outflow = r.Markets.Sum(m => sim.State.Money.Markets[m].Last[(int)CoinFlow.Gresham]);
        Assert.True(outflow < 0);
        // Within a year and a half the realm's prices stand at its silver level over its coin.
        for (int i = 0; i < 17; i++) NextMonth(sim);
        Assert.InRange(country.Finance.Prices / (sim.RealmSilverLevel(c) / country.Finance.Coin), 0.95, 1.05);
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ saves

    [Fact]
    public void SaveAndLoadKeepTheSameCourse()
    {
        var sim = NewSim(12);
        Days(sim, 400);
        var copy = Clone(sim);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(copy.State));
        Days(sim, 120);
        Days(copy, 120);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(copy.State));
    }

    // ------------------------------------------------------------------ the money account

    /// <summary>
    /// The money account counts and changes nothing: the same game with and without it hashes alike; and every change in
    /// a balance (treasuries, lords' chests, markets' coin, the fallen's chests) is booked, money on and off.
    /// </summary>
    [Fact]
    public void MoneyAccountChangesNothingAndExplainsEveryBalance()
    {
        foreach (var data in new[] { w.Data, DataNoMoney })
        {
            var a = Simulation.NewGame(data, 6);
            var b = Simulation.NewGame(data, 6);
            var acc = b.EnsureMoneyAccount();
            for (int i = 0; i < 2 * 365; i++)
            {
                a.Tick();
                b.Tick();
                if (!b.Date.IsFirstOfMonth) continue;
                var u = acc.Unexplained(b);
                double scale = 1 + b.MoneyBalances().Sum(Math.Abs);
                foreach (double x in u) Assert.True(Math.Abs(x) < 1e-9 * scale, $"unexplained {x} on {b.Date}");
            }
            Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
            // Something was booked both ways: income from no one, spending to no one (the present code's purse is open).
            Assert.True(acc.Get(MoneyCause.CrownLand, HolderKind.None, HolderKind.Crown) > 0);
            Assert.True(acc.Get(MoneyCause.Household, HolderKind.Crown, HolderKind.None) > 0);
        }
    }

    // ------------------------------------------------------------------ the ledger (MoneyLedger*.cs)

    [Fact]
    public void LedgerOffChangesNothing()
    {
        // Golden hashes of the default test world (money on, ledger off), from the code before the ledger: every
        // treasury write replaced by a ledger hook must do exactly what it did. Taken at main 8d2ebd1 (structures
        // landed), with everything on and with settlement off (the first pins, at 15ede0a and bb16497, held too).
        // Disease round two landed after these pins were taken, so both sets run with it off (WorldFixture.OffFrom).
        Assert.False(w.Data.Defines.LedgerEnabled);
        var asPinned = GameData.Load(WorldFixture.WithDefines(w.Source, "{ " + WorldFixture.OffFrom("disease_round_two") + " }"));
        var noSettlement = GameData.Load(WorldFixture.WithDefines(w.Source, "{ " + WorldFixture.OffFrom("settlement") + " }"));
        foreach (var (data, seed, start, end) in new[]
                 {
                     (asPinned, 3UL, "42A343F2A3ECADD7", "419FB52D08FCF2EE"), (asPinned, 7UL, "A705FD0C3D833272", "E2B92806B293E76C"),
                     (noSettlement, 3UL, "92AD6A59BA5803A0", "053FA7898E229194"), (noSettlement, 7UL, "264678A756A61215", "1AECF3E260694ACE"),
                 })
        {
            var sim = Simulation.NewGame(data, seed);
            sim.State.Version = 5;
            Assert.Equal(start, SaveGame.StateHash(sim.State));
            Days(sim, 800);
            Assert.False(sim.LedgerOn);
            Assert.Null(sim.State.Money!.Ledger);
            Assert.Equal(end, SaveGame.StateHash(sim.State));
        }
    }

    [Fact]
    public void LedgerKeepsTheBooksAndPaysNoOne()
    {
        // With the ledger on: the books close each month (the invariants), no transfer names no one, the account
        // explains every balance, and nothing is made from nothing or paid to no one after the opening.
        var sim = Simulation.NewGame(DataLedger, 2);
        var acc = sim.EnsureMoneyAccount();
        NextMonth(sim);
        Assert.True(sim.LedgerOn);
        var lg = sim.State.Money!.Ledger!;
        Assert.True(lg.Opened[0] > 0 && lg.Opened[1] > 0);
        for (int month = 0; month < 36; month++)
        {
            NextMonth(sim);
            Assert.Empty(sim.CheckInvariants());
            var u = acc.Unexplained(sim);
            double scale = 1 + sim.MoneyBalances().Sum(Math.Abs);
            foreach (double x in u) Assert.True(Math.Abs(x) < 1e-9 * scale, $"unexplained {x} on {sim.Date}");
        }
        int k = MoneyAccount.Kinds;
        for (int i = 0; i < acc.Flow.Length; i++)
        {
            if (acc.Flow[i] == 0) continue;
            int f = i / k % k, t = i % k;
            Assert.False(f == (int)HolderKind.None || t == (int)HolderKind.None, $"{(MoneyCause)(i / (k * k))} {(HolderKind)f} -> {(HolderKind)t}: {acc.Flow[i]}");
        }
        // Every crown's treasury is its metal (a view), and none is below what it owes.
        foreach (var c in sim.State.Countries.Where(c => c.Alive))
            Assert.InRange(c.Treasury, -sim.OwedBy(Holder.Crown(c.Id)) - 1e-6, double.MaxValue);
        // Taxes were paid by markets and spending reached markets.
        Assert.True(acc.Get(MoneyCause.CrownLand, HolderKind.Market, HolderKind.Crown) > 0);
        Assert.True(acc.Get(MoneyCause.Household, HolderKind.Crown, HolderKind.Market) > 0);
        Assert.True(acc.Get(MoneyCause.LordIncome, HolderKind.Market, HolderKind.Lord) > 0);
    }

    [Fact]
    public void CoinlessMarketsOpenWithNoCoinAndTradeInGoods()
    {
        // Earth with one box declared coinless (a test box, not a claim: L9's mechanism). Its markets open with no coin,
        // pay in kind (μ = 0), keep the level 1 and settle no trade in coin; the books still close.
        var root = WorldFixture.FindRoot();
        var earth = new LayeredDataSource(Path.Combine(root, "data"), null, WorldInfo.Find(root, "earth"));
        const string coinless = """
            { "ledger_enabled": true, "metal_regions": [
              { "id": "test_coinless", "name": "Test", "lat": [55, 75], "lon": [30, 80], "ratio": 11, "ratio_status": "design",
                "gold_share": 0.3, "gold_share_status": "design", "coin_use": false, "source": "test" } ] }
            """;
        var data = GameData.Load(WorldFixture.WithDefines(earth, coinless));
        var sim = Simulation.NewGame(data, 1);
        NextMonth(sim);
        Assert.True(sim.LedgerOn);
        var mm = sim.State.Money!;
        var lg = mm.Ledger!;
        var dry = Enumerable.Range(0, mm.Markets.Count).Where(m => sim.MetalRegionAt(mm.Markets[m].Town).Id == "test_coinless").ToList();
        Assert.NotEmpty(dry);
        Assert.True(dry.Count < mm.Markets.Count / 2);
        foreach (int m in dry)
        {
            Assert.Equal(0, lg.Opening[m * 2] + lg.Opening[m * 2 + 1]);
            Assert.Equal(0, mm.Markets[m].Mu);
        }
        for (int month = 0; month < 4; month++)
        {
            NextMonth(sim);
            Assert.Empty(sim.CheckInvariants());
            foreach (int m in dry)
            {
                var mk = mm.Markets[m];
                Assert.Equal(1, mk.Level);
                Assert.Equal(0, mk.Last[(int)CoinFlow.TradeIn]);
                Assert.Equal(0, mk.Last[(int)CoinFlow.TradeOut]);
            }
        }
        // The rest of the world trades in coin as before.
        Assert.Contains(Enumerable.Range(0, mm.Markets.Count).Except(dry), m => mm.Markets[m].Last[(int)CoinFlow.TradeIn] > 0);
    }

    [Fact]
    public void LedgerSurvivesASaveAndLoad()
    {
        var sim = Simulation.NewGame(DataLedger, 5);
        NextMonth(sim);
        Years(sim, 1);
        var copy = Clone(sim);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(copy.State));
        Days(sim, 200);
        Days(copy, 200);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(copy.State));
        Assert.Empty(copy.CheckInvariants());
    }
}
