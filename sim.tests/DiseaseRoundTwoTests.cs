using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Disease round two (docs/design/disease.md "Round two"). Each stage has a switch in
/// <c>common/disease_defines</c>, a test that turning it off leaves the state hash exactly as it was before the
/// stage existed, and a paired test for the cause it claims (PLAN.md §9: change one thing, see what changes and
/// why).
/// </summary>
[Collection("world")]
public class DiseaseRoundTwoTests
{
    readonly WorldFixture w;

    public DiseaseRoundTwoTests(WorldFixture fixture) { w = fixture; }

    const string Plague = "great_plague";

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    /// <summary>The fixture's source with one more disease_defines file merged last.</summary>
    static MemoryDataSource WithDiseaseDefines(IDataSource src, string json)
    {
        var m = new MemoryDataSource(src);
        m.Put("common/disease_defines/99_test.json", System.Text.Encoding.UTF8.GetBytes(json));
        return m;
    }

    /// <summary>Everything round two adds, switched off: the build should then behave exactly as realism did.</summary>
    const string RoundTwoOff = "{ \"cohort_immunity\": false, \"present_numbers\": false }";

    static int BusyProvince(Simulation sim) =>
        Enumerable.Range(0, sim.Map.Count)
            .Where(p => !sim.Map.Provinces[p].Sea && sim.Map.Provinces[p].Neighbors.Count(n => !sim.Map.Provinces[n].Sea) >= 3)
            .OrderByDescending(p => sim.TotalPop(p)).ThenBy(p => p).First();

    // ------------------------------------------------------------------ the switch

    /// <summary>
    /// With round two off the state hash is realism's, to the character: the same two golden hashes that
    /// <see cref="MarketsTests.HashUnchangedWithMarketsOff"/> pinned before this branch existed (same world, same
    /// seed 3, same pinned format version), so no new hash was taken to prove this.
    /// </summary>
    [Fact]
    public void HashUnchangedWithRoundTwoOff()
    {
        var data = GameData.Load(WithDiseaseDefines(
            WorldFixture.WithDefines(w.Source, "{ \"markets_enabled\": false, \"sea_enabled\": false, \"climate_enabled\": false }"),
            RoundTwoOff));
        Assert.False(data.DiseaseDefines.CohortImmunity);
        var sim = Simulation.NewGame(data, 3);
        sim.State.Version = 5;
        Assert.Equal("58D8BE64CD490D7B", SaveGame.StateHash(sim.State));
        Run(sim, 400);
        Assert.Equal("31ACCD28D6E64F4A", SaveGame.StateHash(sim.State));
        // Four hundred days is before the pandemic arrives, so nobody is immune yet and the two rules cannot part
        // company here — which is why those golden hashes did not have to be retaken for this stage at all. The
        // switch is pinned over a whole game by a 400-year run with it off, whose state hash must equal the one the
        // branch point printed (reported in docs/design/disease.md "Round two"; see also the stage's own tests
        // below, which do reach an outbreak).
        Assert.All(sim.Data.Diseases.All.Select((_, d) => sim.DiseaseStateOf(d)), ds => Assert.All(ds.Immune, v => Assert.Equal(0, v)));
    }

    /// <summary>With the switch off, immunity still halves on the clock in the data (round one's rule).</summary>
    [Fact]
    public void ClockReturnsWithTheSwitchOff()
    {
        var data = GameData.Load(WithDiseaseDefines(w.Source, RoundTwoOff));
        var sim = Simulation.NewGame(data, 11);
        int p = BusyProvince(sim);
        int d = data.Diseases.IndexOf(Plague);
        double half = data.Diseases[d].ImmunityHalfLifeYears;
        var ds = sim.DiseaseStateOf(d);
        ds.Immune[p] = sim.TotalPop(p) * 0.5;
        double before = ds.Immune[p];
        Run(sim, (int)(365 * half));
        // Only the clock acts on the stock: within a few per cent of a halving.
        Assert.InRange(ds.Immune[p] / before, 0.45, 0.55);
    }

    // ------------------------------------------------------------------ stage 1: the pool at risk

    /// <summary>
    /// With the cohort on, the immune stock falls at the ordinary death rate and no faster: the dilution of the
    /// *share* is the population rule's work, not a clock's.
    /// </summary>
    [Fact]
    public void ImmuneStockFallsAtTheOrdinaryDeathRate()
    {
        var sim = Simulation.NewGame(w.Data, 11);
        Assert.True(sim.Data.DiseaseDefines.CohortImmunity);
        int d = sim.Data.Diseases.IndexOf(Plague);
        var ds = sim.DiseaseStateOf(d);
        // Seed every land province, so the measurement can be taken over the ones the plague never reached (an
        // outbreak adds its own survivors to the stock and would confound the rate).
        var land = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 0).ToList();
        var before = new Dictionary<int, double>();
        foreach (int p in land) before[p] = ds.Immune[p] = sim.TotalPop(p) * 0.5;
        Run(sim, 365 * 20);
        var untouched = land.Where(p => sim.YearsSinceOutbreak(d, p) < 0).ToList();
        Assert.True(untouched.Count > 20, $"only {untouched.Count} provinces went unstruck");
        double ratio = untouched.Sum(p => ds.Immune[p]) / untouched.Sum(p => before[p]);
        double expected = Math.Pow(1 - sim.Data.DiseaseDefines.OrdinaryDeathRate / 12.0, 12 * 20);
        Assert.InRange(ratio, expected * 0.95, expected * 1.02);
        // Twenty years on, half-life 25 years or so: well over half the stock is still there, against the quarter
        // that round one's ten-year clock would have left.
        Assert.InRange(ratio, 0.5, 0.7);
    }

    /// <summary>
    /// The paired test for stage 1. The same province, the same immune stock, twenty years: where the people grow
    /// fast the share at risk refills fast, and where they do not it stays protected. Nothing else differs.
    /// </summary>
    [Fact]
    public void WhereThePeopleGrowThePoolRefills()
    {
        double Susceptible(string defines)
        {
            var data = GameData.Load(WorldFixture.WithDefines(w.Source, defines));
            var sim = Simulation.NewGame(data, 11);
            int p = BusyProvince(sim);
            int d = data.Diseases.IndexOf(Plague);
            sim.DiseaseStateOf(d).Immune[p] = sim.TotalPop(p) * 0.6;
            Run(sim, 365 * 20);
            return 1 - sim.ImmuneShare(d, p);
        }
        double slow = Susceptible("{ \"base_pop_growth\": 0.0 }");
        double fast = Susceptible("{ \"base_pop_growth\": 0.03 }");
        Assert.True(fast > slow + 0.1,
            $"a fast-growing province should be markedly more susceptible twenty years on: {fast:P0} against {slow:P0}");
    }

    /// <summary>Hunger takes the immune with everyone else, so a province in dearth refills its pool faster.</summary>
    [Fact]
    public void DearthRefillsThePoolFaster()
    {
        double Immune(double famineLoss)
        {
            var data = GameData.Load(WithDiseaseDefines(w.Source, $"{{ \"immune_famine_loss\": {famineLoss} }}"));
            var sim = Simulation.NewGame(data, 11);
            int p = BusyProvince(sim);
            int d = data.Diseases.IndexOf(Plague);
            sim.DiseaseStateOf(d).Immune[p] = sim.TotalPop(p) * 0.6;
            // Keep the province hungry for ten years. Hunger is set by the harvest each month, so push it back every day.
            for (int i = 0; i < 365 * 10; i++) { sim.State.Provinces[p].Hunger = 0.3; sim.Tick(); }
            return sim.DiseaseStateOf(d).Immune[p];
        }
        Assert.True(Immune(1.0) < Immune(0.0) * 0.95,
            "with immune_famine_loss on, ten years of dearth should leave a smaller immune stock");
    }

    /// <summary>Movers carry their share of the origin's immunity, and none of it is created or lost.</summary>
    [Fact]
    public void MoveImmunityCarriesTheCohort()
    {
        var sim = Simulation.NewGame(w.Data, 11);
        int from = BusyProvince(sim);
        int to = Enumerable.Range(0, sim.Map.Count).First(p => p != from && !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 0);
        int d = sim.Data.Diseases.IndexOf(Plague);
        var imm = sim.DiseaseStateOf(d).Immune;
        double n = sim.TotalPop(from);
        imm[from] = n * 0.5;
        imm[to] = 0;
        double total = imm[from] + imm[to];
        sim.MoveImmunity(from, to, n * 0.1);
        Assert.Equal(total, imm[from] + imm[to], 6);
        Assert.True(imm[to] > 0, "the movers brought their immunity");
        // A tenth of the people carried about a tenth of the stock (the share is of the people before they left).
        Assert.InRange(imm[to] / total, 0.05, 0.15);
    }

    /// <summary>Nobody is immune in 1347, so the first wave must not move at all.</summary>
    [Fact]
    public void TheFirstWaveIsUnchanged()
    {
        double Toll(IDataSource src)
        {
            var sim = Simulation.NewGame(GameData.Load(src), 5);
            Run(sim, 155);
            int p = BusyProvince(sim);
            double pop0 = sim.TotalPop(p);
            var o = sim.StartOutbreak(Plague, p, 30);
            Assert.NotNull(o);
            Run(sim, 400);
            return (pop0 - sim.TotalPop(p)) / pop0;
        }
        double on = Toll(w.Source);
        double off = Toll(WithDiseaseDefines(w.Source, RoundTwoOff));
        // Not bit-identical: the 400 days counted here run past the wave's end, and the two rules then part company
        // over what is left of the immune. The wave itself is the same to within half a per cent.
        Assert.InRange(on / off, 0.995, 1.005);
    }

    // ------------------------------------------------------------------ stage 2: the place's own numbers

    /// <summary>
    /// The paired test for stage 2. The same province, the same month, the same immunity, emptied: transmission
    /// falls with the people who are there, and far enough that the plague cannot hold at all in a province at a
    /// tenth of its capacity. With the switch off, emptying it barely matters — which was round one's fault.
    /// </summary>
    [Fact]
    public void TransmissionFollowsThePeopleThereNow()
    {
        (double full, double empty) Pair(IDataSource src)
        {
            var sim = Simulation.NewGame(GameData.Load(src), 5);
            Run(sim, 155);
            int p = BusyProvince(sim);
            int d = sim.Data.Diseases.IndexOf(Plague);
            double full = sim.Transmission(d, p);
            // Take four-fifths of the people away and ask again, with nothing else touched.
            foreach (var g in sim.State.Provinces[p].Pops) g.Size *= 0.2;
            return (full, sim.Transmission(d, p));
        }
        var on = Pair(w.Source);
        var off = Pair(WithDiseaseDefines(w.Source, RoundTwoOff));
        Assert.True(on.empty < on.full * 0.6,
            $"emptying a province should cut transmission by much more than a third: {on.empty:F4} against {on.full:F4}");
        Assert.True(off.empty > off.full * 0.75,
            $"round one hardly noticed: {off.empty:F4} against {off.full:F4}");
    }

    /// <summary>
    /// An outbreak forced on an emptied province dies out instead of sweeping it: with R at the seasonal peak below
    /// one it cannot grow, which is why a thinned region stops being a plague engine. (The take-hold check is a
    /// lower bar than R &gt; 1, so a seed may still start something — it is what happens next that matters.)
    /// </summary>
    [Fact]
    public void AnEmptyProvinceCannotSustainIt()
    {
        double Toll(double leave)
        {
            var sim = Simulation.NewGame(w.Data, 5);
            Run(sim, 155);
            int p = BusyProvince(sim);
            foreach (var g in sim.State.Provinces[p].Pops) g.Size *= leave;
            double pop0 = sim.TotalPop(p);
            sim.StartOutbreak(Plague, p, 30);
            Run(sim, 400);
            return (pop0 - sim.TotalPop(p)) / pop0;
        }
        double full = Toll(1.0), empty = Toll(0.08);
        Assert.True(full > 0.3, $"a full province should lose a third or more: {full:P1}");
        Assert.True(empty < 0.05, $"an emptied one should lose almost nobody: {empty:P1}");
    }

    /// <summary>Want raises transmission: the sources have dearth preceding and sparking waves.</summary>
    [Fact]
    public void WantRaisesTransmission()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        Run(sim, 155);
        int p = BusyProvince(sim);
        int d = sim.Data.Diseases.IndexOf(Plague);
        double fed = sim.Transmission(d, p);
        sim.State.Provinces[p].Hunger = 0.4;
        double hungry = sim.Transmission(d, p);
        Assert.True(hungry > fed * 1.1, $"{hungry:F4} against {fed:F4}");
    }

    /// <summary>Years since the last outbreak is readable, and −1 where the disease has never been.</summary>
    [Fact]
    public void YearsSinceOutbreakReads()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        Run(sim, 155);
        int p = BusyProvince(sim);
        int d = sim.Data.Diseases.IndexOf(Plague);
        Assert.Equal(-1, sim.YearsSinceOutbreak(d, p));
        Assert.NotNull(sim.StartOutbreak(Plague, p, 30));
        Run(sim, 365 * 5);
        Assert.InRange(sim.YearsSinceOutbreak(d, p), 4.9, 5.1);
    }
}
