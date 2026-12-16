using Sim.Stats;

namespace Sim.Tests;

/// <summary>
/// The plausibility collectors for the systems merged in wave 1 (epidemics, harvests, campaigning, the post-plague
/// chain) with a great pandemic forced at the start: they must leave the game unchanged and measure the first wave.
/// </summary>
[Collection("world")]
public class StatsPandemicTests
{
    readonly WorldFixture w;

    public StatsPandemicTests(WorldFixture fixture) { w = fixture; }

    const string Plague = "great_plague";
    const int Days = 2 * 365;

    /// <summary>Not a measuring collector: starts the plague in the busiest province, last in the list so the disease
    /// collector is already listening. The plain game does the same on the same day.</summary>
    sealed class StartPlague : StatsCollector
    {
        public override void Start(Simulation sim) => Assert.NotNull(sim.StartOutbreak(Plague, Busiest(sim)));
        public override void Finish(Simulation sim, StatsResult r) { }
    }

    static int Busiest(Simulation sim) =>
        Enumerable.Range(0, sim.Map.Count)
            .Where(p => !sim.Map.Provinces[p].Sea && sim.Map.Provinces[p].Neighbors.Count(n => !sim.Map.Provinces[n].Sea) >= 3)
            .OrderByDescending(p => sim.TotalPop(p)).ThenBy(p => p).First();

    /// <summary>A new game advanced to early June, when plague spreads well.</summary>
    Simulation Summer()
    {
        var sim = Simulation.NewGame(w.Data, 7);
        for (int i = 0; i < 155; i++) sim.Tick();
        return sim;
    }

    [Fact]
    public void CollectorsFollowAForcedPandemicWithoutChangingTheGame()
    {
        var plain = Summer();
        Assert.NotNull(plain.StartOutbreak(Plague, Busiest(plain)));
        for (int i = 0; i < Days; i++) plain.Tick();

        var observed = Summer();
        var collectors = StatsCollectors.Default().Append(new StartPlague()).ToList();
        var r = StatsObserver.Run(observed, Days, collectors);

        Assert.Equal(SaveGame.StateHash(plain.State), SaveGame.StateHash(observed.State));
        Assert.Equal(SaveGame.StateHash(plain.State), r.StateHash);
        Assert.Null(observed.OutbreakObserver);
        Assert.Null(observed.Profiler);

        // The first wave was seen: arrival at the start, a toll within reason, nobles dying less than peasants.
        Assert.Equal(1, r.Get("disease.pandemic_within_30y"));
        Assert.InRange(r.Get("disease.pandemic_arrival_years") ?? -1, 0, 0.1);
        Assert.InRange(r.Get("disease.pandemic_mortality") ?? -1, 0.01, 0.9);
        Assert.True(r.Get("disease.first_wave_toll.nobles") < r.Get("disease.first_wave_toll.peasants"));
        Assert.InRange(r.Get("disease.wave_months") ?? -1, 1, 24);
        // The population before the pandemic cannot be measured when it comes in the first year.
        Assert.True(r.Metrics.ContainsKey("pop.growth_before_pandemic"));
        Assert.Null(r.Get("pop.growth_before_pandemic"));
        // Harvests and campaigning report on any two-year run.
        Assert.InRange(r.Get("harvest.yield_cv") ?? -1, 0.01, 1);
        Assert.NotNull(r.Get("campaign.devastation_mean"));
        // The chain needs fifteen years after the arrival: no data yet, but reported.
        Assert.True(r.Metrics.ContainsKey("chain.crown_share_ratio"));
        Assert.Null(r.Get("chain.crown_share_ratio"));
    }

    [Fact]
    public void DiseaseCollectorRestoresAnExistingObserver()
    {
        var sim = Simulation.NewGame(w.Data, 3);
        int calls = 0;
        Action<State.Outbreak, OutbreakPhase> mine = (_, _) => calls++;
        sim.OutbreakObserver = mine;
        var collectors = new List<StatsCollector> { new DiseaseCollector(), new StartPlague() };
        StatsObserver.Run(sim, 60, collectors);
        Assert.Same(mine, sim.OutbreakObserver);
        Assert.True(calls > 0, "the existing observer was not called while the collector listened");
    }
}
