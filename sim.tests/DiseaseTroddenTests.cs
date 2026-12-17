using Sim.Data;

namespace Sim.Tests;

/// <summary>Travellers on the roads carry sickness along loaded routes (DiseaseTrodden.cs): orderings and rates, not years.</summary>
[Collection("world")]
public class DiseaseTroddenTests
{
    readonly WorldFixture w;
    public DiseaseTroddenTests(WorldFixture fixture) { w = fixture; }

    const string Plague = "great_plague";
    static void Run(Simulation sim, int days) { for (int i = 0; i < days; i++) sim.Tick(); }

    [Fact]
    public void TheSwitchTurnsTheRoadsOff()
    {
        var off = GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"disease_trodden_links_enabled\": false }"));
        Assert.False(off.DiseaseDefines.TroddenLinks);
        Assert.True(w.Data.DiseaseDefines.TroddenLinks);
    }

    [Fact]
    public void LoadedRoutesLeadBeyondTheNeighbours()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        Run(sim, 400); // a year of markets: flows to read
        int beyond = 0, ports = 0;
        foreach (int p in Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 0))
        {
            var links = sim.TroddenLinks(p);
            Assert.All(links, t => { Assert.True(t.Weight > 0); Assert.NotEqual(p, t.Province); Assert.False(sim.Map.Provinces[t.Province].Sea); });
            ports++;
            if (links.Any(t => Array.IndexOf(sim.Map.Provinces[p].Neighbors, t.Province) < 0)) beyond++;
        }
        Assert.True(beyond > 0, $"{beyond} of {ports} provinces have a loaded road to a place that is not their neighbour");
    }

    /// <summary>The same infected province and the same country in front of it, with and without a road, and with more or less traffic.</summary>
    int Struck(Func<int, IEnumerable<Simulation.Trodden>>? road, bool switchOn = true, int trials = 6)
    {
        // The crowd's spread, not the carrier's (DiseaseCarrierTests): these are about what the loads carry.
        var data = GameData.Load(WorldFixture.WithDefines(w.Source, switchOn
            ? "{ \"disease_carrier_enabled\": false }" : "{ \"disease_trodden_links_enabled\": false, \"disease_carrier_enabled\": false }"));
        int d = data.Diseases.IndexOf(Plague), hits = 0;
        for (ulong seed = 1; seed <= (ulong)trials; seed++)
        {
            var sim = Simulation.NewGame(data, seed);
            Run(sim, 180); // to summer
            var ranked = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && !sim.Map.Provinces[p].Impassable && sim.TotalPop(p) > 5)
                .OrderByDescending(p => sim.TotalPop(p)).ToArray();
            int from = ranked[0];
            // The nearest big town that is not a neighbour or a neighbour's neighbour.
            var near = new HashSet<int>(sim.Map.Provinces[from].Neighbors);
            foreach (int q in sim.Map.Provinces[from].Neighbors) foreach (int r in sim.Map.Provinces[q].Neighbors) near.Add(r);
            int to = ranked.First(p => p != from && !near.Contains(p));
            sim.ExtraRoutes = road == null ? null : (p => p == from ? road(to) : Array.Empty<Simulation.Trodden>());
            Assert.NotNull(sim.StartOutbreak(Plague, from, 400));
            Run(sim, 60);
            if (sim.YearsSinceOutbreak(d, to) >= 0) hits++;
        }
        return hits;
    }

    [Fact]
    public void ARoadCarriesItAcrossCountryThatNeighbourContactDoesNot()
    {
        int none = Struck(null);
        int road = Struck(to => new[] { new Simulation.Trodden(to, 6, 2000) });
        Assert.True(road > none, $"with a road {road} of 6 reached the far town in 60 days, without {none}");
    }

    [Fact]
    public void MoreTrafficIsFaster()
    {
        int little = Struck(to => new[] { new Simulation.Trodden(to, 6, 20) });
        int much = Struck(to => new[] { new Simulation.Trodden(to, 6, 5000) });
        Assert.True(much >= little, $"more traffic {much}, less {little}");
        int off = Struck(to => new[] { new Simulation.Trodden(to, 6, 5000) }, switchOn: false);
        Assert.True(much > off, $"roads on {much}, off {off}");
    }
}
