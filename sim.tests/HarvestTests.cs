using Sim.State;

namespace Sim.Tests;

/// <summary>Harvests, food stores, trade, prices and famine (sim/Systems/Harvest.cs).</summary>
[Collection("world")]
public class HarvestTests
{
    readonly WorldFixture w;

    public HarvestTests(WorldFixture fixture) { w = fixture; }

    Simulation NewSim(ulong seed = 1) => Simulation.NewGame(w.Data, seed);

    /// <summary>Ticks until the date is the given day (the update for that day has run).</summary>
    static void RunUntil(Simulation sim, int year, int month, int day)
    {
        for (int i = 0; i < 3 * 366; i++)
        {
            var d = sim.Date;
            if (d.Year == year && d.Month == month && d.Day == day) return;
            sim.Tick();
        }
        throw new InvalidOperationException($"never reached {day}/{month}/{year}");
    }

    /// <summary>Runs to the last day before the harvest of the given year.</summary>
    static void HarvestEve(Simulation sim, int year) => RunUntil(sim, year, sim.D.HarvestMonth - 1, 31);

    /// <summary>
    /// A populated inland province whose neighbours are all land of the same owner, the most self-sufficient one,
    /// so that its food trade only runs inside one realm.
    /// </summary>
    static int Heartland(Simulation sim)
    {
        var map = sim.Map;
        int best = -1;
        double bestRatio = 0;
        foreach (var pd in map.Provinces)
        {
            if (pd.Sea || pd.Neighbors.Length < 3) continue;
            var ps = sim.P(pd.Id);
            if (ps.Owner < 0 || sim.TotalPop(pd.Id) <= 0) continue;
            bool ok = true;
            foreach (int n in pd.Neighbors)
                if (map.Provinces[n].Sea || sim.P(n).Owner != ps.Owner || sim.TotalPop(n) <= 0) ok = false;
            if (!ok) continue;
            double ratio = sim.NormalHarvestOf(pd.Id) / sim.FoodNeed(pd.Id);
            if (ratio > bestRatio) { bestRatio = ratio; best = pd.Id; }
        }
        Assert.True(best >= 0, "no inland province with same-owner neighbours");
        return best;
    }

    static void SetWeather(Simulation sim, double z, IEnumerable<int> provinces)
    {
        foreach (int p in provinces) sim.P(p).Weather = z;
    }

    static IEnumerable<int> Land(Simulation sim) => sim.Map.Provinces.Where(p => !p.Sea).Select(p => p.Id);

    [Fact]
    public void SameSeedGivesSameHarvests()
    {
        var a = NewSim(11);
        var b = NewSim(11);
        var c = NewSim(12);
        foreach (var s in new[] { a, b, c }) RunUntil(s, 1338, 9, 1);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        var land = Land(a).ToArray();
        Assert.Equal(land.Select(p => a.HarvestFactor(p)), land.Select(p => b.HarvestFactor(p)));
        Assert.Equal(land.Select(p => a.FoodPrice(p)), land.Select(p => b.FoodPrice(p)));
        Assert.NotEqual(land.Select(p => a.HarvestFactor(p)), land.Select(p => c.HarvestFactor(p)));
        // Weather varies from place to place but averages out to about a normal year over the world.
        double mean = land.Average(p => a.HarvestFactor(p));
        Assert.InRange(mean, 0.85, 1.15);
        Assert.True(land.Max(p => a.HarvestFactor(p)) - land.Min(p => a.HarvestFactor(p)) > 0.3);
        foreach (int p in land)
        {
            Assert.InRange(a.Hunger(p), 0, 1);
            Assert.InRange(a.FoodPrice(p), a.D.FoodPriceMin, a.D.FoodPriceMax);
        }
    }

    [Fact]
    public void BadHarvestRaisesPriceMoreThanProportionally()
    {
        var bad = NewSim(2);
        var control = NewSim(2);
        HarvestEve(bad, 1337);
        HarvestEve(control, 1337);
        int p = Heartland(bad);
        SetWeather(bad, -40, new[] { p });
        // The control has a good year there, whatever weather the seed would have brought (the weather is rolled from
        // State.Rng, so any change in what else draws from it can give the control a bad harvest by chance).
        SetWeather(control, 40, new[] { p });
        bad.Tick();
        control.Tick();

        var ps = bad.P(p);
        // The weather gives the floor; harvest modifiers (husbandry, Technique.cs) still scale it.
        Assert.Equal(bad.D.HarvestMin * (1 + bad.ProvinceMod(p, Sim.Data.ModKeys.Harvest)), ps.HarvestFactor, 6);
        Assert.True(ps.Harvested < 0.2 * ps.NormalHarvest);
        double shortfall = ps.Ration / bad.D.FoodNormalRation;
        Assert.True(shortfall < 0.95, $"ration {ps.Ration:F2} hardly short");
        // Demand for bread is inelastic: the price rises by more than the food falls short (King's law).
        Assert.True(ps.FoodPrice > 1 / shortfall, $"price ×{ps.FoodPrice:F2} at {shortfall:P0} of the normal ration");
        Assert.True(ps.FoodPrice > 1.5 * control.P(p).FoodPrice);
        // Farm work there is now worth more per unit brought in, if far less in all.
        Assert.True(bad.FoodValue(p) < control.FoodValue(p));
    }

    [Fact]
    public void TradeRelievesADeficitNextToSurplus()
    {
        var sim = NewSim(3);
        HarvestEve(sim, 1337);
        int p = Heartland(sim);
        var neighbours = sim.Map.Provinces[p].Neighbors;
        SetWeather(sim, -40, new[] { p });
        SetWeather(sim, 40, neighbours);
        sim.Tick();

        var ps = sim.P(p);
        double need = sim.FoodNeed(p);
        Assert.True(ps.FoodTrade > 0.1 * need, $"bought in {ps.FoodTrade:F2} of {need:F2}");
        Assert.True(neighbours.Sum(n => sim.P(n).FoodTrade) < 0, "the neighbours with the bumper harvest sold");
        // After trade the province eats better than its own harvest and stores would allow.
        Assert.True(ps.Food > ps.Harvested + 1e-9);
        // Prices converge: the dear province is still dearer than its neighbours, but less than without trade.
        // (A twelfth of the food has been eaten since the harvest; without trade it would have had Food·12/11 − trade.)
        double alone = sim.PriceAtRation((ps.Food * 12 / 11 - ps.FoodTrade) / sim.TotalPop(p));
        Assert.True(ps.FoodPrice <= alone);
        foreach (int n in neighbours) Assert.True(sim.P(n).FoodPrice <= ps.FoodPrice + 1e-9);

        // Enemies do not trade.
        var war = NewSim(3);
        HarvestEve(war, 1337);
        SetWeather(war, -40, new[] { p });
        SetWeather(war, 40, neighbours);
        // Hand every neighbour to an enemy controller: occupied by a country at war with the owner.
        int owner = war.P(p).Owner;
        int enemy = war.State.Countries.First(c => c.Alive && c.Id != owner).Id;
        Assert.True(war.Execute(new DeclareWarCmd(enemy, owner)).Ok);
        foreach (int n in neighbours) war.P(n).Controller = enemy;
        war.Tick();
        Assert.True(war.P(p).FoodTrade <= 1e-9, "food crossed the front line");
    }

    [Fact]
    public void GranaryStoresCarryOverToTheNextBadYear()
    {
        var with = NewSim(4);
        var without = NewSim(4);
        int p = Heartland(with);
        with.P(p).Buildings.Add("granary");
        Assert.True(with.StoreCapacity(p) > without.StoreCapacity(p) * 2);

        // A bumper year everywhere: the surplus goes into store, as far as there is room.
        foreach (var s in new[] { with, without })
        {
            HarvestEve(s, 1337);
            SetWeather(s, 40, Land(s));
            s.Tick();
        }
        double storedWith = with.P(p).Stores, storedWithout = without.P(p).Stores;
        Assert.True(storedWith > storedWithout + 0.05 * with.FoodNeed(p), $"{storedWith:F2} vs {storedWithout:F2}");
        Assert.True(storedWith <= with.StoreCapacity(p) * 1.002 + 1e-9); // capacity follows the people, who change in the same tick

        // The stores are untouched through the year...
        foreach (var s in new[] { with, without }) HarvestEve(s, 1338);
        Assert.DoesNotContain("granary", without.P(p).Buildings);
        Assert.Equal(storedWith, with.P(p).Stores, 9);

        // ...and come out in the failed harvest that follows, less what rotted.
        foreach (var s in new[] { with, without })
        {
            SetWeather(s, -40, Land(s));
            s.Tick();
        }
        double before(Simulation s) => s.P(p).Food - s.P(p).FoodTrade + s.P(p).Stores;
        double released = storedWith * (1 - with.StoreSpoilage(p)) - storedWithout * (1 - without.StoreSpoilage(p));
        Assert.True(with.StoreSpoilage(p) < without.StoreSpoilage(p));
        Assert.True(before(with) - before(without) > 0.8 * released, $"{before(with) - before(without):F3} vs {released:F3}");
        Assert.True(with.P(p).Hunger <= without.P(p).Hunger);
    }

    [Fact]
    public void SaveAndLoadMidFamineContinuesIdentically()
    {
        // Markets off: with them the region's market would relieve the dearth from its neighbours (MarketsTests).
        var a = Simulation.NewGame(w.DataNoMarkets, 5);
        HarvestEve(a, 1337);
        int p = Heartland(a);
        var region = a.Map.Provinces[p].Neighbors.Append(p).ToArray();
        SetWeather(a, -40, region);
        RunUntil(a, 1337, 11, 15);
        Assert.True(a.Hunger(p) >= a.D.FamineThreshold, $"hunger {a.Hunger(p):F2}");
        Assert.True(a.P(p).FamineDeaths > 0);

        var json = SaveGame.Serialize(a);
        var b = SaveGame.Load(w.DataNoMarkets, json, out _);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Assert.Equal(a.P(p).Food, b.P(p).Food);
        Assert.Equal(a.P(p).Stores, b.P(p).Stores);
        Assert.Equal(a.P(p).Weather, b.P(p).Weather);
        for (int i = 0; i < 400; i++) { a.Tick(); b.Tick(); }
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Assert.True(a.State.FamineDeaths > 0);
    }

    [Fact]
    public void FamineKillsTheVulnerableAndUnsettlesPeople()
    {
        var sim = NewSim(6);
        HarvestEve(sim, 1337);
        int p = Heartland(sim);
        var region = sim.Map.Provinces[p].Neighbors.Append(p).ToArray();
        SetWeather(sim, -40, region);
        sim.Tick();
        var ps = sim.P(p);
        Assert.True(ps.Hunger > 0);
        foreach (var g in ps.Pops)
        {
            double rate = sim.FamineDeathRate(g, ps.Hunger);
            Assert.True(rate >= 0);
            if (w.Data.PopClasses[g.Class].FamineVulnerability > 0) Assert.True(rate > 0);
        }
        var peasants = ps.Pops.First(g => w.Data.PopClasses[g.Class].Id == "peasants");
        var nobles = ps.Pops.FirstOrDefault(g => w.Data.PopClasses[g.Class].Id == "nobles");
        if (nobles != null) Assert.True(sim.FamineDeathRate(nobles, ps.Hunger) < sim.FamineDeathRate(peasants, ps.Hunger));
        Assert.True(sim.PopGrowthRate(p, peasants) < 0, "famine should outweigh natural growth");
    }
}
