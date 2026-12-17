using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>Jobs v1: matching pops to jobs, output, the crown's share, and what unemployment does.</summary>
[Collection("world")]
public class JobsTests
{
    readonly WorldFixture w;

    public JobsTests(WorldFixture fixture) { w = fixture; }

    /// <summary>
    /// The real content with every terrain offering the same two land jobs and one population job, and province size
    /// not scaling them, so expected numbers can be written down by hand.
    /// </summary>
    GameData ControlledData()
    {
        var src = new MemoryDataSource(w.Source);
        var terrains = string.Join(",\n", w.Data.Terrains.All.Select(t =>
            $$"""
              "{{t.Id}}": { "movement_cost": {{t.MovementCost.ToString(System.Globalization.CultureInfo.InvariantCulture)}}, "pop_capacity": 50, "land_jobs": [
                { "name": "Poor fields", "class": "peasants", "count": 3, "output": 0.5 },
                { "name": "Good fields", "class": "peasants", "count": 2, "output": 1.0 } ] }
            """));
        src.Put("common/terrain/99_test.json", "{" + terrains + "}");
        // The sea off: its arsenal is one more building that employs burghers, which the workshop tests do not expect.
        src.Put("common/defines/99_test.json", """
            { "area_factor_min": 1, "area_factor_max": 1, "wages_enabled": false,
              "population_jobs": [ { "name": "Crafts", "class": "burghers", "per_pop": 0.01, "output": 2.0 } ], "sea_enabled": false }
            """);
        src.Put("common/buildings/99_test.json", """
            { "workshop": { "cost": 50, "jobs": [ { "name": "Workshop", "class": "burghers", "count": 1, "output": 3.0 } ] } }
            """);
        return GameData.Load(src);
    }

    static int Cls(GameData d, string id) => d.PopClasses.IndexOf(id);

    static void SetPops(Simulation sim, int p, params (string Class, double Size)[] pops)
    {
        var ps = sim.State.Provinces[p];
        ps.Pops.Clear();
        foreach (var (cls, size) in pops)
            ps.Pops.Add(new PopGroup { Class = sim.Data.PopClasses.IndexOf(cls), Culture = 0, Religion = 0, Size = size, Satisfaction = 0.5 });
    }

    static int SomeProvince(Simulation sim) => sim.ProvincesOf(0).First(p => p != sim.C(0).Capital);

    [Fact]
    public void BestPayingJobsFillFirst()
    {
        var data = ControlledData();
        var sim = Simulation.NewGame(data, 1);
        int p = SomeProvince(sim);
        SetPops(sim, p, ("peasants", 2.5));
        var j = sim.Jobs(p);
        // Crafts (2.0 per 1k, for burghers, of whom there are none here), then the good fields, then the poor ones.
        Assert.Equal(new[] { "Crafts", "Good fields", "Poor fields" }, j.Slots.Select(s => s.Source).ToArray());
        Assert.Equal(0, j.Filled[0], 9);
        Assert.Equal(2.0, j.Filled[1], 9);
        Assert.Equal(0.5, j.Filled[2], 9);
        Assert.Equal(0, j.TotalUnemployed, 9);
        Assert.Equal(0.025 + 2.5, j.Vacant, 9);
    }

    [Fact]
    public void FallbackClassTakesWhatIsLeftAfterItsOwnPops()
    {
        var data = ControlledData();
        var sim = Simulation.NewGame(data, 1);
        int p = SomeProvince(sim);
        // 5k people: 0.05k crafts jobs for burghers; 5k land jobs.
        SetPops(sim, p, ("peasants", 4), ("burghers", 1));
        var j = sim.Jobs(p);
        int peasants = Cls(data, "peasants"), burghers = Cls(data, "burghers");
        Assert.Equal("Crafts", j.Slots[0].Source);
        Assert.Equal(0.05, j.Filled[0], 9);
        Assert.Equal(4, j.Employed[peasants], 9);
        // The peasants took the good fields and 2k of the poor ones; the 0.95k burghers without crafts work
        // take what is left of the poor fields.
        Assert.Equal(2, j.Filled[1], 9);
        Assert.Equal(2.95, j.Filled[2], 9);
        Assert.Equal(0.95, j.InFallback[burghers], 9);
        Assert.Contains(j.Fills, f => f.Class == burghers && j.Slots[f.Slot].Source == "Poor fields");
        Assert.DoesNotContain(j.Fills, f => f.Class == burghers && j.Slots[f.Slot].Source == "Good fields");
        Assert.Equal(0, j.TotalUnemployed, 9);
    }

    [Fact]
    public void PopsWithoutJobsAreUnemployedAndShareItProportionally()
    {
        var data = ControlledData();
        var sim = Simulation.NewGame(data, 1);
        int p = SomeProvince(sim);
        var ps = sim.State.Provinces[p];
        SetPops(sim, p, ("peasants", 6), ("peasants", 2), ("burghers", 1));
        ps.Pops[1].Culture = 1; // a second peasant group
        var j = sim.Jobs(p);
        int peasants = Cls(data, "peasants"), burghers = Cls(data, "burghers");
        Assert.Equal(3, j.Unemployed(peasants), 9);             // 8k peasants, 5k land jobs
        Assert.Equal(1 - 0.09, j.Unemployed(burghers), 9);       // only 0.09k crafts jobs, the fields are full
        Assert.Equal(3.0 / 8, j.UnemployedShare(peasants), 9);
        Assert.Equal(0, j.Vacant, 9);

        // Unemployment lowers satisfaction and growth, the same share for every group of the class.
        var full = new Breakdown();
        double target = sim.SatisfactionTarget(p, ps.Pops[0], full);
        double growth = sim.PopGrowthRate(p, ps.Pops[0]);
        Assert.Contains(full.Lines, l => l.Label.StartsWith("Unemployed"));
        SetPops(sim, p, ("peasants", 4), ("burghers", 0.05));
        ps.Pops.ForEach(g => g.Culture = sim.State.Provinces[p].Pops[0].Culture);
        Assert.Equal(0, sim.Jobs(p).TotalUnemployed, 9);
        double employedTarget = sim.SatisfactionTarget(p, ps.Pops[0]);
        Assert.Equal(employedTarget + data.Defines.SatisfactionUnemployment * 3.0 / 8, target, 9);
        Assert.True(growth < sim.PopGrowthRate(p, ps.Pops[0]));
    }

    [Fact]
    public void BuildingOnlyPaysOffWithWorkersToStaffIt()
    {
        var data = ControlledData();
        var sim = Simulation.NewGame(data, 1);
        int p = SomeProvince(sim);
        var workshop = data.Buildings.All.First(b => b.Id == "workshop");

        // Nobody free: no burghers at all, and peasants cannot take burgher jobs.
        SetPops(sim, p, ("peasants", 5));
        var none = sim.ExpectedEffect(p, workshop);
        Assert.Equal(1, none.Jobs, 9);
        Assert.Equal(0, none.Workers, 9);
        Assert.Equal(0, none.OutputChange, 9);
        Assert.Equal(0, none.RevenueChange, 9);

        // Burghers working the fields would move into the workshop.
        SetPops(sim, p, ("peasants", 4), ("burghers", 1.5));
        double before = sim.ProvinceOutput(p), revenueBefore = sim.CrownRevenue(p);
        var some = sim.ExpectedEffect(p, workshop);
        Assert.Equal(1, some.Workers, 9);
        Assert.True(some.OutputChange > 0 && some.RevenueChange > 0);

        // The prediction is what actually happens once it stands.
        sim.State.Provinces[p].Buildings.Add("workshop");
        Assert.Equal(before + some.OutputChange, sim.ProvinceOutput(p), 9);
        Assert.Equal(revenueBefore + some.RevenueChange, sim.CrownRevenue(p), 9);
    }

    [Fact]
    public void AiBuildsOnlyWhereSomeoneCanWork()
    {
        Assert.False(AiBuildsWorkshop(burghers: 0), "built a workshop nobody can staff");
        Assert.True(AiBuildsWorkshop(burghers: 1.5), "did not build a workshop that burghers would staff");
    }

    /// <summary>
    /// Gives country 0 plenty of gold and every other building it can build, so the test workshop (burgher jobs) is
    /// its only option, then lets the AI play for a year.
    /// </summary>
    bool AiBuildsWorkshop(double burghers)
    {
        var data = ControlledData();
        var sim = Simulation.NewGame(data, 1);
        var c = sim.C(0);
        foreach (int p in sim.ProvincesOf(0))
        {
            SetPops(sim, p, ("peasants", 4), ("burghers", burghers));
            var ps = sim.State.Provinces[p];
            ps.Buildings.Clear();
            foreach (var b in data.Buildings.All)
                if (b.Id != "workshop" && sim.CannotBuild(0, p, b, checkMoney: false) == null) ps.Buildings.Add(b.Id);
        }
        c.Treasury = 100000;
        c.Builder = 2;
        for (int day = 0; day < 400; day++) sim.Tick();
        return sim.ProvincesOf(0).Any(p => sim.State.Provinces[p].Buildings.Contains("workshop") || sim.State.Provinces[p].Constructing == "workshop");
    }

    [Fact]
    public void OutputBreakdownAddsUpToTheValue()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        for (int i = 0; i < 400; i++) sim.Tick();
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            var b = new Breakdown();
            double v = sim.ProvinceOutput(p, b);
            double baseSum = b.Lines.Where(l => l.Kind == Breakdown.Kind.Base).Sum(l => l.Value);
            double pct = b.Lines.Where(l => l.Kind == Breakdown.Kind.Percent).Sum(l => l.Value);
            Assert.Equal(v, Math.Max(0, baseSum * (1 + pct)), 9);

            var sb = new Breakdown();
            double share = sim.CrownShare(p, sb);
            double shareBase = sb.Lines.Where(l => l.Kind == Breakdown.Kind.Base).Sum(l => l.Value);
            double sharePct = sb.Lines.Where(l => l.Kind == Breakdown.Kind.Percent).Sum(l => l.Value);
            Assert.Equal(share, Math.Clamp(shareBase * (1 + sharePct), 0, 1), 9);
            Assert.Equal(v * share, sim.CrownRevenue(p), 9);
        }
        foreach (var c in sim.State.Countries.Where(c => c.Alive))
            Assert.Equal(sim.ProvincesOf(c.Id).Sum(p => sim.CrownRevenue(p)) + sim.CustomsIncome(c.Id) + sim.TollIncome(c.Id) + sim.GrantIncome(c.Id) + sim.MintIncome(c.Id), sim.CountryIncome(c.Id, new Breakdown()), 6);
    }

    [Fact]
    public void MatchingRespectsOrderAndFallbackEverywhere()
    {
        var sim = Simulation.NewGame(w.Data, 4);
        for (int i = 0; i < 2 * 365; i++) sim.Tick();
        var classes = w.Data.PopClasses;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            var j = sim.Jobs(p);
            for (int s = 1; s < j.Slots.Length; s++) Assert.True(j.Slots[s - 1].Output >= j.Slots[s].Output);
            for (int c = 0; c < classes.Count; c++)
            {
                Assert.InRange(j.Employed[c], 0, j.ClassSize[c] + 1e-9);
                if (j.Unemployed(c) < 1e-9) continue;
                // Anyone left without work means every job open to them is full.
                int f = classes[c].FallbackIndex;
                for (int s = 0; s < j.Slots.Length; s++)
                    if (j.Slots[s].Class == c || j.Slots[s].Class == f) Assert.Equal(j.Slots[s].Count, j.Filled[s], 9);
            }
            // A worse slot of a class only has workers if every better slot of that class is full, except that food
            // jobs are filled first, before better-paid work, up to what it takes to feed the province (subsistence first).
            // With wages the subsistence fill counts rations, not hands: last month's land factor, a margin where land is
            // to spare, the food jobs that feed most a hand first; food beyond it comes after other work.
            bool wages = sim.WagesOn;
            double fill = sim.FillFactor(p), margin = j.FoodTarget > 0 ? j.FoodTarget : wages ? 1 + sim.D.FoodMargin * Math.Clamp((fill - 1) * 4, 0, 1) : 1; // settlement's food target
            double foodCount = 0, foodRations = 0, foodWorkers = 0, grown = 0;
            for (int s = 0; s < j.Slots.Length; s++)
                if (j.Slots[s].Food > 0)
                {
                    double per = j.Slots[s].Food * (j.Slots[s].Origin == JobOrigin.Land ? fill : 1);
                    foodCount += j.Slots[s].Count;
                    foodRations += j.Slots[s].Count * per;
                    foodWorkers += j.Filled[s];
                    grown += j.Filled[s] * per;
                }
            double farmers = foodRations > 0 ? j.ClassSize.Sum() * sim.D.FoodNormalRation * margin / (foodRations / foodCount) : 0;
            double rations = j.ClassSize.Sum() * sim.D.FoodNormalRation * margin;
            for (int s = 0; s < j.Slots.Length; s++)
                for (int t = s + 1; t < j.Slots.Length; t++)
                    if (j.Slots[s].Class == j.Slots[t].Class && j.Filled[t] > 0 && j.Slots[s].Output > j.Slots[t].Output
                        && j.Filled[s] < j.Slots[s].Count - 1e-9)
                    {
                        double Per(int x) => j.Slots[x].Food * (j.Slots[x].Origin == JobOrigin.Land ? fill : 1);
                        if (wages && j.Slots[s].Food > 0 && j.Slots[t].Food > 0 && Per(t) >= Per(s)) continue; // more bread a hand first
                        if (wages && j.Slots[s].Food > 0 && j.Slots[t].Food <= 0)
                        {
                            Assert.True(grown >= Math.Min(rations, foodRations) * (1 - 1e-9) - 1e-6, "other work before the bread");
                            continue;
                        }
                        Assert.True(j.Slots[t].Food > 0 && j.Slots[s].Food <= 0, $"{j.Slots[t].Source} filled before the better-paid {j.Slots[s].Source}");
                        if (!wages) Assert.True(foodWorkers <= farmers + 1e-9, "more farmers than subsistence needs while better work is open");
                        else Assert.True(grown <= rations * (1 + 1e-9) + 1e-6, "more grown than subsistence needs while better work is open");
                    }
            Assert.Equal(j.Employed.Sum(), j.TotalFilled, 9);
        }
    }

    [Fact]
    public void JobCacheFollowsPopsAndBuildings()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        int p = sim.C(0).Capital;
        var before = sim.Jobs(p);
        Assert.Same(before, sim.Jobs(p));
        sim.State.Provinces[p].Pops[0].Size += 1;
        var after = sim.Jobs(p);
        Assert.NotSame(before, after);
        sim.State.Provinces[p].Buildings.Add("harbor");
        Assert.NotSame(after, sim.Jobs(p));
        Assert.Contains(sim.Jobs(p).Slots, s => s.OriginId == "harbor");
    }

    [Fact]
    public void MostPeasantsHaveWorkAtTheStart()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        int peasants = w.Data.PopClasses.IndexOf("peasants");
        double size = 0, unemployed = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            var j = sim.Jobs(p);
            size += j.ClassSize[peasants];
            unemployed += j.Unemployed(peasants);
        }
        Assert.True(unemployed / size < 0.05, $"{100 * unemployed / size:F1}% of peasants start unemployed");
    }

    [Fact]
    public void BadJobReferencesAreReported()
    {
        var src = new MemoryDataSource(w.Source);
        src.Put("common/buildings/99_bad.json", """{ "mill": { "jobs": [ { "class": "millers", "count": 1, "output": 1 } ] } }""");
        src.Put("common/pop_classes/99_bad.json", """{ "serfs": { "fallback": "slaves" } }""");
        src.Put("common/defines/99_bad.json", """{ "population_jobs": [ { "name": "X", "class": "monks", "per_pop": 0.1, "output": 1, "wage": 2 } ] }""");
        var e = Assert.Throws<DataException>(() => GameData.Load(src));
        Assert.Contains(e.Errors, x => x.Contains("wage"));
        var src2 = new MemoryDataSource(w.Source);
        src2.Put("common/buildings/99_bad.json", """{ "mill": { "jobs": [ { "class": "millers", "count": 1, "output": 1 } ] } }""");
        src2.Put("common/pop_classes/99_bad.json", """{ "serfs": { "fallback": "slaves" } }""");
        src2.Put("common/defines/99_bad.json", """{ "population_jobs": [ { "name": "X", "class": "monks", "per_pop": 0.1, "output": 1 } ] }""");
        var e2 = Assert.Throws<DataException>(() => GameData.Load(src2));
        Assert.Contains(e2.Errors, x => x.Contains("millers"));
        Assert.Contains(e2.Errors, x => x.Contains("slaves"));
        Assert.Contains(e2.Errors, x => x.Contains("monks"));
    }
}
