using Sim.Data;

namespace Sim.Tests;

/// <summary>
/// Production, part 2: the price of grain (sim/Systems/ProductionGrain.cs; docs/design/production.md §15; research
/// P§1.15). Bread and the uses beyond it; one market, one price apart by carriage; the holders' stock against the
/// expected price; and the grain kept whole through all three.
/// </summary>
[Collection("world")]
public class ProductionGrainTests
{
    readonly WorldFixture w;
    public ProductionGrainTests(WorldFixture fixture) { w = fixture; }

    GameData? on, without;
    GameData On => on ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"production_crops\": true, \"production_grain\": true }"));
    GameData Without => without ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"production_crops\": true }"));

    static List<int> Members(Simulation sim, int m) =>
        Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.MarketOf(p) == m && sim.TotalPop(p) > 1e-6).ToList();

    /// <summary>A market of three provinces or more, all under one controller (none cut off).</summary>
    static int AMarket(Simulation sim)
    {
        for (int m = 0; m < sim.State.Markets!.List.Count; m++)
        {
            var ps = Members(sim, m);
            int town = sim.State.Markets.List[m].Town;
            if (ps.Count >= 3 && ps.Contains(town) && ps.All(p => sim.State.Provinces[p].Controller == sim.State.Provinces[town].Controller)) return m;
        }
        return -1;
    }

    static double Grain(Simulation sim, List<int> ps) => ps.Sum(p => sim.State.Provinces[p].Food + sim.State.Provinces[p].Stores);

    [Fact]
    public void BreadAndTheUsesBeyondIt()
    {
        var sim = Simulation.NewGame(On, 3);
        Assert.True(sim.ProductionGrainOn);
        Assert.False(Simulation.NewGame(Without, 3).ProductionGrainOn);
        var d = sim.D;
        foreach (double o in new[] { 0.0, 0.3, 0.8 })
        {
            // At a price of 1 a head eats bread's hunger_start and the custom beyond it; the curve is the inverse's.
            Assert.Equal(d.HungerStart + o, sim.GrainRation(1, o), 9);
            foreach (double r in new[] { 0.6, 1.0, 1.3, 1.8, 2.5 })
                Assert.Equal(r, sim.GrainRation(sim.GrainPriceAt(r, o), o), 6);
            // Short of the custom, the uses beyond bread give way first: the price rises less than bread's curve alone.
            if (o > 0) Assert.True(sim.GrainPriceAt(0.8 * (d.HungerStart + o), o) < Math.Pow(0.8, -1 / d.FoodPriceElasticity));
        }
        // The market's custom: its normal crop over its people, less bread's, the same for all its provinces.
        int m = AMarket(sim);
        Assert.True(m >= 0);
        var ps = Members(sim, m);
        double crop = ps.Sum(p => sim.State.Provinces[p].NormalHarvest), heads = ps.Sum(p => sim.TotalPop(p));
        foreach (int p in ps) Assert.Equal(Math.Max(0, crop / heads - d.HungerStart), sim.GrainOther(p), 6);
    }

    [Fact]
    public void OneMarketOnePriceApartByCarriage()
    {
        var sim = Simulation.NewGame(On, 3);
        int m = AMarket(sim);
        var ps = Members(sim, m);
        int month = sim.Date.Month;
        int town = sim.State.Markets!.List[m].Town;
        if (sim.HarvestMonth(town) == month) month = month % 12 + 1; // no holders this time
        // A glut in one province and a dearth in another.
        int rich = ps[0], poor = ps[1];
        double need(int p) => sim.TotalPop(p) * sim.MonthsToHarvest(p, month) / 12.0;
        sim.State.Provinces[rich].Food = 3 * need(rich);
        sim.State.Provinces[poor].Food = 0.2 * need(poor);
        double before = Grain(sim, ps), richBefore = sim.State.Provinces[rich].Food, poorBefore = sim.State.Provinces[poor].Food;
        sim.GrainMonth(month);
        Assert.Equal(before, Grain(sim, ps), 6); // grain moved, none made or lost
        Assert.True(sim.State.Provinces[rich].Food < richBefore);
        Assert.True(sim.State.Provinces[poor].Food > poorBefore);
        double q = sim.GrainTownPrice(m);
        Assert.True(double.IsFinite(q));
        int fg = sim.FoodGood;
        foreach (int p in ps)
        {
            double a = p == town ? 0 : sim.Access(p, fg), price = sim.GrainPriceAt(sim.State.Provinces[p].Food / need(p), sim.GrainOther(p));
            if (q > sim.D.FoodPriceMin && q < sim.D.FoodPriceMax)
                Assert.InRange(price, q * (1 - a) * 0.98, q * (1 + a) * 1.02);
        }
    }

    [Fact]
    public void HoldersCarryACheapYearAndReleaseADearOne()
    {
        var sim = Simulation.NewGame(On, 3);
        int m = AMarket(sim);
        var ps = Members(sim, m);
        int town = sim.State.Markets!.List[m].Town, month = sim.HarvestMonth(town);
        double year(int p) => sim.TotalPop(p) * sim.MonthsToHarvest(p, month) / 12.0;
        // A bumper year: half again the normal crop in hand, nothing held.
        foreach (int p in ps)
        {
            var s = sim.State.Provinces[p];
            s.Food = 1.5 * Math.Max(s.NormalHarvest, year(p) * (sim.D.HungerStart + sim.GrainOther(p)));
            s.Stores = 0;
        }
        double before = Grain(sim, ps);
        sim.GrainMonth(month);
        double held = ps.Sum(p => sim.State.Provinces[p].Stores);
        Assert.True(held > 0, "nothing carried from a cheap year");
        Assert.True(held <= ps.Sum(p => sim.HoldRoom(p)) * 1.0001);
        Assert.Equal(before, Grain(sim, ps), 6);
        // A dear year: two thirds of the need in hand; what was held comes out.
        foreach (int p in ps) sim.State.Provinces[p].Food = 0.66 * year(p) * sim.D.HungerStart;
        before = Grain(sim, ps);
        sim.GrainMonth(month);
        Assert.Equal(0, ps.Sum(p => sim.State.Provinces[p].Stores), 9);
        Assert.Equal(before, Grain(sim, ps), 6);
    }

    [Fact]
    public void SavesRunOnInLockstep()
    {
        var a = Simulation.NewGame(On, 11);
        foreach (int days in new[] { 200, 500 })
        {
            for (int i = 0; i < days; i++) a.Tick();
            var json = SaveGame.Serialize(a);
            Assert.Contains("\"GrainOther\"", json);
            var b = SaveGame.Load(a.Data, json, out _);
            var c = SaveGame.Load(a.Data, json, out _);
            Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
            for (int i = 0; i < 400; i++) { b.Tick(); c.Tick(); }
            Assert.Equal(SaveGame.StateHash(b.State), SaveGame.StateHash(c.State));
        }
    }

    [Fact]
    public void TheYearRunsCleanWithTheSwitch()
    {
        var sim = Simulation.NewGame(On, 3);
        for (int i = 0; i < 400; i++) sim.Tick();
        foreach (var ps in sim.State.Provinces)
        {
            Assert.True(ps.Food >= -1e-9 && ps.Stores >= -1e-9);
            Assert.InRange(ps.FoodPrice, sim.D.FoodPriceMin, sim.D.FoodPriceMax);
        }
    }
}
