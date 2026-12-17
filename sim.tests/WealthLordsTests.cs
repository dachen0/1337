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
