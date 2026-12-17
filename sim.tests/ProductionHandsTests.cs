using Sim.Data;

namespace Sim.Tests;

/// <summary>
/// Production, stage P1d: hands by what a hand returns (sim/Systems/ProductionHands.cs; docs/design/production.md §14
/// P1d). The land's hands are one pool split between the crops and the grass; the split moves a share of the gap a year
/// toward where a crop hand's and a herding hand's last addition return as much against 1337's.
/// </summary>
[Collection("world")]
public class ProductionHandsTests
{
    readonly WorldFixture w;
    public ProductionHandsTests(WorldFixture fixture) { w = fixture; }

    GameData? on, without;
    GameData On => on ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"production_crops\": true, \"production_hands\": true }"));
    GameData Without => without ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"production_crops\": true }"));

    static IEnumerable<int> Land(Simulation sim) =>
        Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 1e-6);

    static List<int> Split(Simulation sim) => Land(sim).Where(p => sim.State.Production!.HerdShare[p] > 0.02 && sim.State.Production!.HerdShare[p] < 0.98).ToList();

    [Fact]
    public void TheStartIsTheFillAsItWas()
    {
        var a = Simulation.NewGame(On, 5);
        var b = Simulation.NewGame(Without, 5);
        Assert.Empty(b.State.Production!.HerdShare);
        var split = Split(a);
        Assert.NotEmpty(split);
        foreach (int p in Land(a))
        {
            Assert.Equal(b.State.Provinces[p].NormalHarvest, a.State.Provinces[p].NormalHarvest, 9);
            Assert.Equal(b.GrassClass(p, false)?.Net ?? 0, a.GrassClass(p, false)?.Net ?? 0, 9);
        }
        var noReturn = split.Where(p => !(a.State.Production!.Return0[p * 4] > 0 && a.State.Production!.Return0[p * 4 + 1] > 0)).ToList();
        // Where 1337's grass is worked past its ceiling its last hand returns nothing: the split stays as the jobs have it.
        Assert.True(noReturn.Count <= split.Count / 5, $"{noReturn.Count} of {split.Count} without returns: " +
            string.Join("; ", noReturn.Take(5).Select(p => $"{p} share {a.State.Production!.HerdShare[p]:F3} crop {a.State.Production!.Return0[p * 4]:G3} herd {a.State.Production!.Return0[p * 4 + 1]:G3} grass u {a.GrassClass(p, false)?.U:F2}")));
        // Nothing has moved: the year's step leaves the split where 1337's returns put it.
        var before = split.Select(p => a.State.Production!.HerdShare[p]).ToArray();
        a.HandsYear();
        for (int i = 0; i < split.Count; i++) Assert.InRange(a.State.Production!.HerdShare[split[i]] - before[i], -2e-3, 2e-3);
    }

    [Fact]
    public void GrassLeftEmptyDrawsHandsBackSlowly()
    {
        // After a plague the jobs' fill emptied the grass first (pasture last): a herding hand's last addition then
        // returns far more than in 1337 against a crop hand's, and hands go back to the grass, a tenth of the gap a year.
        var sim = Simulation.NewGame(On, 5);
        var pr = sim.State.Production!;
        int p = Split(sim).OrderByDescending(x => pr.HerdShare[x]).First();
        double g0 = pr.HerdShare[p];
        pr.HerdShare[p] = 0.1 * g0;
        double grassLow = sim.GrassClass(p, false)!.Net;
        sim.HandsYear();
        double g1 = pr.HerdShare[p], step = g1 - 0.1 * g0;
        Assert.True(step > 0, $"the grass's share {0.1 * g0:F3} → {g1:F3}");
        Assert.True(step <= sim.D.ProductionHandsDrag * (1 - 0.1 * g0) + 1e-9, "at most the drag's share of the gap in a year");
        Assert.True(step >= 0.5 * sim.D.ProductionHandsDrag * (0.9 * g0), $"about a tenth of the gap ({step:F4} against {0.9 * g0:F4})");
        for (int y = 0; y < 40; y++) sim.HandsYear();
        Assert.InRange(pr.HerdShare[p], 0.85 * g0, 1.15 * g0); // back toward 1337's split, nothing else having changed
        Assert.True(sim.GrassClass(p, false)!.Net > grassLow);
    }

    [Fact]
    public void ACropHandsLastAdditionFallsAsHandsAreAdded()
    {
        var sim = Simulation.NewGame(On, 5);
        int p = Split(sim).First();
        var j = sim.Jobs(p);
        double hands = 0;
        for (int i = 0; i < j.Slots.Length; i++) if (j.Slots[i].Origin == JobOrigin.Land && j.Slots[i].Food > 0) hands += j.Filled[i];
        var (c1, g1) = sim.HandReturns(p, hands, 0.2);
        var (c2, g2) = sim.HandReturns(p, hands, 0.6);
        Assert.True(c2 > c1, "fewer crop hands: each returns more");
        Assert.True(g2 < g1, "more herding hands: each returns less");
    }

    [Fact]
    public void FoodAccountClosesWithHandsOn()
    {
        // As FoodAccountClosesWithCropsOn, the split moving after half the people are gone: hands move, food does not.
        var sim = Simulation.NewGame(On, 3);
        sim.EnsureFoodAccount();
        foreach (var ps in sim.State.Provinces) foreach (var g in ps.Pops) g.Size *= 0.5;
        double transit0 = sim.FoodInTransit();
        var before = sim.State.Production!.HerdShare.ToArray();
        for (int i = 0; i < 800; i++)
        {
            sim.Tick();
            if (sim.Date.IsFirstOfMonth) sim.SampleFoodAccount();
        }
        Assert.Contains(Enumerable.Range(0, before.Length), p => before[p] > 0 && Math.Abs(sim.State.Production!.HerdShare[p] - before[p]) > 1e-3);
        ProductionTests.AssertFoodAccountCloses(sim, transit0);
    }

    [Fact]
    public void OffNothingSplits()
    {
        var sim = Simulation.NewGame(Without, 5);
        for (int i = 0; i < 400; i++) sim.Tick();
        Assert.Empty(sim.State.Production!.HerdShare);
    }
}
