using Sim.Data;
using Sim.Stats;

namespace Sim.Tests;

/// <summary>The plausibility harness's collectors (sim/Stats) and its targets (data/plausibility).</summary>
[Collection("world")]
public class StatsTests
{
    readonly WorldFixture w;

    public StatsTests(WorldFixture fixture) { w = fixture; }

    PlausibilityTargets LoadTargets(IDataSource src)
    {
        var errors = new List<string>();
        var t = PlausibilityTargets.Load(src, errors);
        Assert.True(errors.Count == 0, string.Join("\n", errors));
        return t;
    }

    [Fact]
    public void CollectorsDoNotChangeTheStateHash()
    {
        // Long enough for every hook: sections and days, months, two first-of-Januaries, an economy sample,
        // battles and peace treaties.
        const int days = 2 * 365 + 60;
        var settings = LoadTargets(w.Source).Settings;
        // Seed 23: two wars in the window (seed 21 had none once markets capped grain carting between regions; seed 22
        // none once lords were asked before a war and the start's armies were the households the budgets carry).
        var plain = Simulation.NewGame(w.Data, 23);
        for (int i = 0; i < days; i++) plain.Tick();

        var observed = Simulation.NewGame(w.Data, 23);
        var result = StatsObserver.Run(observed, days, StatsCollectors.Default(), settings, seed: 23);

        Assert.Equal(SaveGame.StateHash(plain.State), SaveGame.StateHash(observed.State));
        Assert.Equal(SaveGame.StateHash(plain.State), result.StateHash);
        Assert.Null(observed.Profiler);
        Assert.True(plain.State.NextWarId > 1, "no war in the test period: the war collector was not exercised");
    }

    [Fact]
    public void ObserverKeepsAnExistingProfiler()
    {
        var sim = Simulation.NewGame(w.Data, 4);
        int calls = 0;
        Action<string, double> mine = (_, _) => calls++;
        sim.Profiler = mine;
        StatsObserver.Run(sim, 40, StatsCollectors.Default());
        Assert.Same(mine, sim.Profiler);
        Assert.True(calls > 40 * 5);
    }

    [Fact]
    public void TargetsFileLoadsAndIsValid()
    {
        var t = LoadTargets(w.Source);
        Assert.NotEmpty(t.Targets);
        Assert.Equal(t.Targets.Count, t.Targets.Select(x => x.Id).Distinct().Count());
        Assert.Contains("burghers", t.Settings.UrbanClasses);
        Assert.NotEmpty(t.Settings.JobSectors);
        foreach (var x in t.Targets) Assert.Contains(x.Confidence, PlausibilityTargets.Confidences);
    }

    [Fact]
    public void EveryTargetIsMeasuredOrSaysWhatItNeeds()
    {
        var t = LoadTargets(w.Source);
        var sim = Simulation.NewGame(w.Data, 2);
        var r = StatsObserver.Run(sim, 400, StatsCollectors.Default(), t.Settings);
        foreach (var target in t.Targets)
        {
            bool reported = r.Metrics.ContainsKey(target.Id);
            Assert.True(reported || target.Needs != null,
                $"target '{target.Id}' is not reported by any collector and has no \"needs\" saying what would measure it");
        }
        // Every job in the generated world has a sector.
        Assert.Equal(0, r.Get("econ.sector.unclassified"));
        Assert.InRange(r.Get("econ.output_per_head") ?? -1, 0.3, 3);
    }

    [Fact]
    public void LaterTargetFilesOverrideEarlierOnes()
    {
        var src = new MemoryDataSource(w.Source);
        src.Put("plausibility/50_test.json", """
            // A system's own targets file.
            {
              "settings": { "job_sectors": { "Test job": "industry" }, "economy_sample_months": 3 },
              "targets": [
                { "id": "econ.output_per_head", "group": "Economy", "unit": "£", "target": 2, "min": 1, "max": 3,
                  "source": "test", "confidence": "low" },
                { "id": "test.new_metric", "group": "Test", "unit": "share", "target": null, "min": null, "max": 0.5,
                  "source": "test", "confidence": "medium", "needs": "a test collector" }
              ]
            }
            """);
        var t = LoadTargets(src);
        var row = t.Targets.Single(x => x.Id == "econ.output_per_head");
        Assert.Equal(2, row.Target);
        Assert.Equal("low", row.Confidence);
        Assert.Contains(t.Targets, x => x.Id == "test.new_metric");
        Assert.Equal(3, t.Settings.EconomySampleMonths);
        Assert.Equal("industry", t.Settings.JobSectors["Test job"]);
        Assert.Equal("industry", t.Settings.JobSectors["Village crafts"]); // merged, not replaced
    }

    [Fact]
    public void BadTargetsAreReported()
    {
        var src = new MemoryDataSource(w.Source);
        src.Put("plausibility/50_bad.json", """
            { "targets": [ { "id": "x", "group": "G", "unit": "", "min": 2, "max": 1, "source": "s", "confidence": "sure" } ] }
            """);
        var errors = new List<string>();
        PlausibilityTargets.Load(src, errors);
        Assert.Contains(errors, e => e.Contains("min 2 is above max 1"));
        Assert.Contains(errors, e => e.Contains("confidence"));
    }

    [Fact]
    public void VerdictsCompareTheMeanWithTheRange()
    {
        var t = new TargetDef { Id = "x", Min = 1, Max = 2 };
        Assert.Equal(Verdict.Ok, PlausibilityTargets.Judge(t, 1.5, true, false));
        Assert.Equal(Verdict.Low, PlausibilityTargets.Judge(t, 0.5, true, false));
        Assert.Equal(Verdict.High, PlausibilityTargets.Judge(t, 3, true, false));
        Assert.Equal(Verdict.NoData, PlausibilityTargets.Judge(t, null, true, false));
        Assert.Equal(Verdict.NotMeasured, PlausibilityTargets.Judge(t, null, false, false));
        Assert.Equal(Verdict.NotMeasured, PlausibilityTargets.Judge(t, 1.5, true, true));
        Assert.Equal(Verdict.Info, PlausibilityTargets.Judge(new TargetDef(), 7, true, false));
        Assert.Equal(0.5, PlausibilityTargets.Deviation(t, 3));
        Assert.Equal(0.5, PlausibilityTargets.Deviation(t, 0.5));
    }
}
