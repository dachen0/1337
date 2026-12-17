using System.Reflection;
using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Wealth W3 part 1 (sim/Systems/WealthMerchants.cs, WealthFirms.cs; docs/design/wealth.md §22): trade paid by weight
/// where coin is not used, the margin as the merchants', the burghers' capital, and the named firms. Constructed cases
/// and pairs; Earth (the named firms' towns are Earth's) and the generated world for the save.
/// </summary>
[Collection("world")]
public class WealthMerchantsTests
{
    static void NextMonth(Simulation sim) { do sim.Tick(); while (!sim.Date.IsFirstOfMonth); }

    static readonly BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    static object? Call(Simulation sim, string name, params object[] args) =>
        typeof(Simulation).GetMethods(Any).First(x => x.Name == name && x.GetParameters().Length == args.Length).Invoke(sim, args);

    static GameData? earthOn, earthBands, generatedOn;

    static GameData Earth(string defines)
    {
        var root = WorldFixture.FindRoot();
        return GameData.Load(WorldFixture.WithDefines(new LayeredDataSource(Path.Combine(root, "data"), null, WorldInfo.Find(root, "earth")), defines));
    }

    static GameData EarthOn => earthOn ??= Earth("{ \"wealth_bands\": true, \"wealth_merchants\": true }");
    static GameData EarthBands => earthBands ??= Earth("{ \"wealth_bands\": true }");
    static GameData GeneratedOn => generatedOn ??= GameData.Load(WorldFixture.WithDefines(
        new LayeredDataSource(Path.Combine(WorldFixture.FindRoot(), "data"), null, null), "{ \"wealth_bands\": true, \"wealth_merchants\": true }"));

    static void Books(Simulation sim, MoneyAccount acc, string when)
    {
        var bad = sim.CheckInvariants();
        Assert.True(bad.Count == 0, $"{when}: {string.Join("; ", bad.Take(3))}");
        double scale = 1 + sim.MoneyBalances().Sum(Math.Abs);
        foreach (double r in acc.Unexplained(sim)) Assert.True(Math.Abs(r) < 1e-9 * scale, $"unexplained {r} {when}");
    }

    // ------------------------------------------------------------------ off

    [Fact]
    public void OffKeepsNoneOfIt()
    {
        // With the bands on and wealth_merchants off: no firms, no firms' metal, no payment where coin is not used, and the
        // coinless markets keep no exchange by weight; with it on the Sahel and Rus' pay by weight and the firms open.
        var off = Simulation.NewGame(EarthBands, 1);
        var on = Simulation.NewGame(EarthOn, 1);
        for (int i = 0; i < 2; i++) { NextMonth(off); NextMonth(on); }
        Assert.False(off.MerchantsOn);
        Assert.Null(off.State.Money!.Wealth!.Firms);
        Assert.Null(off.State.Money.Ledger!.Firm);
        var mm = off.State.Money.Markets;
        var dry = Enumerable.Range(0, mm.Count).Where(off.MarketCoinless).ToList();
        Assert.NotEmpty(dry);
        foreach (int m in dry) Assert.Equal(0, mm[m].Mu);
        Assert.True(on.MerchantsOn);
        Assert.Equal(on.Data.Defines.Firms.Count, on.FirmCount);
        var weigh = Enumerable.Range(0, on.State.Money!.Markets.Count).Where(on.MarketWeighs).ToList();
        Assert.Contains(weigh, m => on.MetalRegionAt(on.State.Money.Markets[m].Town).Id == "west_africa");
        Assert.Contains(weigh, m => on.MetalRegionAt(on.State.Money.Markets[m].Town).Id == "rus_lithuania");
        foreach (int m in weigh) Assert.True(on.State.Money.Markets[m].Mu > 0, $"market {m} ({on.MetalRegionAt(on.State.Money.Markets[m].Town).Id}) mu {on.State.Money.Markets[m].Mu}, opened with {on.State.Money.Ledger!.Opening[m * 2] + on.State.Money.Ledger.Opening[m * 2 + 1]}, output {on.State.Money.Markets[m].Output}");
    }

    // ------------------------------------------------------------------ trade by weight

    [Fact]
    public void TradeWithAPlaceOfMetalByWeightIsPaidInMetal()
    {
        // A pair on the same seed: a link between a market of metal by weight and one that uses coin is paid in metal with
        // the merchants on and in goods only without them (TradeUnitSilver); with them, metal crosses the edges of the
        // Sahel and of Rus' both ways within months, booked, and nothing is made or lost.
        var off = Simulation.NewGame(EarthBands, 1);
        var on = Simulation.NewGame(EarthOn, 1);
        var acc = on.EnsureMoneyAccount();
        NextMonth(off); NextMonth(on);
        var links = on.MarketLinks;
        var edge = links.First(l => on.MarketWeighs(l.A) != on.MarketWeighs(l.B) && !on.MarketCoinless(on.MarketWeighs(l.A) ? l.B : l.A));
        int dry = on.MarketWeighs(edge.A) ? edge.A : edge.B, wet = edge.Other(dry);
        Assert.Equal(1.0, on.TradeUnitSilver(dry, wet, 1.0));
        Assert.Equal(1.0, on.TradeUnitSilver(wet, dry, 1.0));
        Assert.Equal(0.0, off.TradeUnitSilver(dry, wet, 1.0));
        for (int i = 0; i < 6; i++) { NextMonth(on); Books(on, acc, $"month {i + 2}"); }
        foreach (var region in new[] { "west_africa", "rus_lithuania" })
        {
            Assert.True(on.WeightFlows.Any(kv => kv.Key.From == region && kv.Value.Value > 0), $"no metal left {region}");
            Assert.True(on.WeightFlows.Any(kv => kv.Key.To == region && kv.Value.Value > 0), $"no metal reached {region}");
        }
    }

    [Fact]
    public void TheRuleOfALinkAMonthNowMovesOnlyWhereMetalIsNoMeans()
    {
        // With the merchants on, W1's rule (CoinlessMetalOut) leaves a market of metal by weight alone (trade and bullion
        // carriage move its metal) and treats it as a destination: run alone, it moves nothing out of any such market.
        var on = Simulation.NewGame(EarthOn, 1);
        NextMonth(on);
        var mm = on.State.Money!.Markets;
        var weigh = Enumerable.Range(0, mm.Count).Where(on.MarketWeighs).ToList();
        var before = weigh.Select(m => (on.Balance(Holder.Market(m), Metal.Silver), on.Balance(Holder.Market(m), Metal.Gold))).ToList();
        Call(on, "CoinlessMetalOut");
        for (int i = 0; i < weigh.Count; i++)
        {
            Assert.True(on.Balance(Holder.Market(weigh[i]), Metal.Silver) >= before[i].Item1 - 1e-12);
            Assert.True(on.Balance(Holder.Market(weigh[i]), Metal.Gold) >= before[i].Item2 - 1e-12);
        }
    }

    // ------------------------------------------------------------------ the margin and the burghers' capital

    [Fact]
    public void TheMarginIsTheMerchantsAndTheStockIsHeldOnce()
    {
        // At every market town: the burgher class's income split with the margin to the merchants' band less the named
        // firms' stake (the class's made, less the firms' part, is the bands' made in all); the stock in trade held by the
        // merchants' band and the firms' stakes is the market's stock, once (the goods account: the goods stay the
        // market's, only their owners are named).
        var sim = Simulation.NewGame(EarthOn, 1);
        for (int i = 0; i < 3; i++) NextMonth(sim);
        var row = (double[])typeof(Simulation).GetField("wDiv", Any)!.GetValue(sim)!;
        int dl = (int)typeof(Simulation).GetField("DL", BindingFlags.NonPublic | BindingFlags.Static)!.GetRawConstantValue()!;
        var ms = sim.State.Markets!;
        int towns = 0;
        foreach (var mk in ms.List)
        {
            int p = mk.Town;
            double margin = (double)Call(sim, "MarketTradeOutput", p, null!)!;
            double classMade = row[p * dl + 1]; // RowMade + the burghers' slot
            if (margin <= 0 || classMade <= margin) continue;
            towns++;
            double fs = sim.FirmMarginShare(p);
            double gross = 0;
            for (int b = 3; b <= 5; b++) gross += (((double Gross, double Take, double Kept))Call(sim, "BandIncome", p, b, row, p * dl)!).Gross;
            Assert.Equal(classMade - fs * margin, gross, 6);
            var five = ((double Gross, double Take, double Kept))Call(sim, "BandIncome", p, 5, row, p * dl)!;
            Assert.True(five.Gross >= (1 - fs) * margin - 1e-9, $"the merchants of {p} make {five.Gross} with a margin of {margin}");
            double stock = sim.TownStock(p), firms = 0;
            for (int i = 0; i < sim.FirmCount; i++)
            {
                var f = sim.FirmAt(i)!;
                var t = new[] { f.Seat }.Concat(f.Branches).ToList();
                int k = t.IndexOf(p);
                if (k >= 0) firms += f.Stake[k] * stock;
            }
            Assert.Equal(stock, sim.BurgherCapital(p, 5).Stock + firms, 6);
        }
        Assert.True(towns > 50, $"{towns} market towns with a margin");
    }

    // ------------------------------------------------------------------ the firms

    [Fact]
    public void FirmsTakeTheirShareAndDepositsAreDrawnBeforePlate()
    {
        // The named firms open with their stake (none above the cap at a town), earn their share of the margin and pay
        // their partners. A constructed deposit: a lord of a firm's town deposits a known sum, then pays more than its
        // coin: the deposit is drawn first, its plate untouched, nothing owed; the books close throughout.
        var sim = Simulation.NewGame(EarthOn, 1);
        var acc = sim.EnsureMoneyAccount();
        for (int i = 0; i < 13; i++) { NextMonth(sim); Books(sim, acc, $"month {i + 1}"); }
        var bardi = Enumerable.Range(0, sim.FirmCount).First(i => sim.FirmAt(i)!.Id == "bardi");
        var f = sim.FirmAt(bardi)!;
        Assert.True(f.Capital > 0 && f.Earned > 0, $"the Bardi: capital {f.Capital}, earned {f.Earned}");
        Assert.True(f.Dividends > 0, "no dividend in January");
        for (int i = 0; i < sim.FirmCount; i++)
            Assert.True(sim.FirmDeposits(i) <= sim.Data.Defines.FirmDepositsMax * sim.FirmAt(i)!.Capital * (1 + 1e-9), $"firm {i} holds deposits above its bound");

        var towns = new[] { f.Seat }.Concat(f.Branches).Select(sim.MarketOf).ToHashSet();
        var lord = sim.State.Realm.Lords.First(l => l.Alive && towns.Contains(sim.MarketOf(l.Seat)) && sim.Balance(Holder.Lord(l.Id), Metal.Silver) > 0.5);
        var h = Holder.Lord(lord.Id);
        double coin0 = sim.CoinValue(h) / sim.MarketLevel(sim.MarketOf(lord.Seat));
        double before = sim.LordDeposits(lord.Id);
        double put = (double)Call(sim, "DepositFrom", lord, 0.5 * coin0)!;
        Assert.True(put > 0, "nothing deposited");
        Assert.Equal(before + put, sim.LordDeposits(lord.Id), 9);
        double plate = sim.CoinValue(Holder.Plate(lord.Id));
        double level = (double)Call(sim, "HolderLevel", h)!;
        double coin = sim.CoinValue(h) / level, held = sim.LordDeposits(lord.Id);
        double owedBefore = sim.OwedBy(h);
        double paid = sim.Pay(h, Holder.Market(sim.MarketOf(lord.Seat)), MoneyCause.Purchase, coin + 0.5 * put);
        Assert.True(Math.Abs(coin + 0.5 * put - paid) <= 1e-8 * paid, $"paid {paid} of {coin + 0.5 * put}");
        Assert.Equal(plate, sim.CoinValue(Holder.Plate(lord.Id)), 9);
        Assert.Equal(owedBefore, sim.OwedBy(h), 9);
        Assert.True(sim.LordDeposits(lord.Id) < held - 0.1 * put, $"the deposit stands at {sim.LordDeposits(lord.Id)} after drawing, {held} before");
        Books(sim, acc, "after the deposit and the payment");
    }

    [Fact]
    public void AnInsolventFirmFailsAndSharesWhatItHasProRata()
    {
        // A constructed insolvency: a firm with deposits is made to owe its depositors five times what it holds (claims
        // only: no coin moves). It goes on as before for firm_fail_months - 1 months, then fails: no new deposits, no draw
        // on demand, its stock sold to its towns' merchants as they can pay, its coin shared among its depositors in the
        // same proportion to each, and when nothing is left to sell, the rest of their deposits lost. The books close.
        var sim = Simulation.NewGame(EarthOn, 1);
        var acc = sim.EnsureMoneyAccount();
        for (int i = 0; i < 13; i++) NextMonth(sim);
        int id = Enumerable.Range(0, sim.FirmCount).Where(i => sim.FirmAt(i)!.Deposits.Count >= 2).OrderByDescending(sim.FirmDeposits).First();
        var f = sim.FirmAt(id)!;
        double assets = sim.FirmCoin(id) + sim.FirmStock(id), owed = sim.FirmDeposits(id);
        foreach (var d in f.Deposits) d.Principal *= 5 * assets / owed;
        int months = sim.Data.Defines.FirmFailMonths;
        for (int k = 1; k < months; k++) { NextMonth(sim); Assert.True(f.FailedDay < 0, $"failed after {k} months"); Assert.Equal(k, f.Insolvent); }
        NextMonth(sim);
        Assert.True(f.FailedDay >= 0, $"not failed after {months} months: insolvent {f.Insolvent}");
        Books(sim, acc, "the month it failed");

        // One month of liquidation by hand: every remaining deposit is paid the same share.
        var before = f.Deposits.ToDictionary(d => d.Lord, d => d.Principal);
        Assert.True(before.Count >= 2);
        Call(sim, "Liquidate", id);
        if (f.Deposits.Count > 0)
        {
            var shares = f.Deposits.Select(d => d.Principal / before[d.Lord]).ToList();
            Assert.True(shares.Max() - shares.Min() < 1e-9, $"shares paid differ: {shares.Min()} to {shares.Max()}");
        }
        var lord = sim.State.Realm.Lords.First(l => before.ContainsKey(l.Id) && l.Alive);
        Assert.Equal(0, (double)Call(sim, "DepositFrom", lord, 10.0)!, 12);

        for (int k = 0; k < 120 && f.Stake.Sum() > 0; k++) NextMonth(sim);
        Assert.Equal(0, f.Stake.Sum(), 12);
        Assert.Empty(f.Deposits);
        Assert.True(f.WrittenOff > 0, "nothing lost by a firm owing five times what it held");
        Assert.True(sim.FirmCoin(id) < 1e-9, $"coin {sim.FirmCoin(id)} left in a failed firm");
        Books(sim, acc, "after the liquidation");
    }

    // ------------------------------------------------------------------ the books and the save

    [Fact]
    public void TheBooksCloseWithEverythingOn()
    {
        var sim = Simulation.NewGame(GeneratedOn, 3);
        var acc = sim.EnsureMoneyAccount();
        for (int i = 0; i < 24; i++) { NextMonth(sim); Books(sim, acc, $"month {i + 1}"); }
        Assert.True(sim.MerchantsOn);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void ASaveRunsOnInLockstep(ulong seed)
    {
        // The generated world with the merchants on: saves at several points run on day by day with the game that was not saved.
        // Days are counted from the start (the day counter runs on from the families' history before it).
        var a = Simulation.NewGame(GeneratedOn, seed);
        int start = a.State.Day;
        foreach (int at in new[] { 45, 400 + 17, 800 })
        {
            while (a.State.Day < start + at) a.Tick();
            Assert.True(a.MerchantsOn && a.State.Money!.Wealth != null);
            var b = SaveGame.Load(GeneratedOn, SaveGame.Serialize(a), out _);
            Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
            for (int d = 1; d <= 40; d++)
            {
                a.Tick(); b.Tick();
                Assert.True(SaveGame.StateHash(a.State) == SaveGame.StateHash(b.State), $"saved on day {at}: diverged {d} days on");
            }
        }
    }

    [SlowFact]
    public void ASaveWithTheFirmsRunsOnInLockstep()
    {
        // Earth, where the named firms are: a save after a year runs on with the game that was not saved.
        var a = Simulation.NewGame(EarthOn, 1);
        int start = a.State.Day;
        while (a.State.Day < start + 400 + 17) a.Tick();
        Assert.True(a.FirmCount > 0 && a.FirmAt(0)!.Earned > 0);
        var b = SaveGame.Load(EarthOn, SaveGame.Serialize(a), out _);
        for (int d = 1; d <= 60; d++)
        {
            a.Tick(); b.Tick();
            Assert.True(SaveGame.StateHash(a.State) == SaveGame.StateHash(b.State), $"diverged {d} days after the save");
        }
    }
}
