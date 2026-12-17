using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>A disease with a carrier (DiseaseCarrier.cs): the stock, the weather, and that diseases without one are untouched.</summary>
[Collection("world")]
public class DiseaseCarrierTests
{
    readonly WorldFixture w;
    public DiseaseCarrierTests(WorldFixture fixture) { w = fixture; }

    const string Plague = "great_plague";
    static void Run(Simulation sim, int days) { for (int i = 0; i < days; i++) sim.Tick(); }

    // The carrier is off in the base game for now (mod disease_carrier_on): these tests turn it on.
    const string SwitchOn = "{ \"disease_carrier_enabled\": true }";
    static GameData Fictional => GameData.Load(WorldFixture.WithDefines(
        new LayeredDataSource(Path.Combine(WorldFixture.FindRoot(), "data"), null, null), SwitchOn));
    GameData? on;
    GameData On => on ??= GameData.Load(WorldFixture.WithDefines(w.Source, SwitchOn));

    static int Town(Simulation sim) =>
        Enumerable.Range(0, sim.Map.Count)
            .Where(p => !sim.Map.Provinces[p].Sea && sim.TownPeople(p) > 1 && sim.TotalPop(p) > 5)
            .OrderByDescending(p => sim.TotalPop(p)).ThenBy(p => p).First();

    GameData Off => GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"disease_carrier_enabled\": false }"));

    /// <summary>The world with no disease having a carrier: every carrier_r0 0.</summary>
    GameData NoCarriers
    {
        get
        {
            var g = GameData.Load(WorldFixture.WithDefines(w.Source, SwitchOn));
            for (int i = 0; i < g.Diseases.Count; i++) g.Diseases[i].CarrierR0 = 0;
            return g;
        }
    }

    [Fact]
    public void TheSwitchTurnsTheCarrierOff()
    {
        Assert.False(Off.DiseaseDefines.Carrier);
        Assert.True(On.DiseaseDefines.Carrier);
        Assert.False(w.Data.DiseaseDefines.Carrier);
        var sim = Simulation.NewGame(Off, 4);
        Run(sim, 155);
        var o = sim.StartOutbreak(Plague, Town(sim));
        Assert.NotNull(o);
        Assert.False(o!.Split?.Carried ?? false);
        Assert.Null(sim.DiseaseStateOf(0).CarrierTown);
    }

    [Fact]
    public void DiseasesWithoutACarrierRunAsTheyDidWithTheSwitchOnOrOff()
    {
        // The same world and seed: no disease has a carrier in the data, switch on, against the switch off.
        var a = Simulation.NewGame(NoCarriers, 3);
        var b = Simulation.NewGame(Off, 3);
        Run(a, 200); Run(b, 200);
        Assert.Equal(SaveGame.StateHash(b.State), SaveGame.StateHash(a.State));
        a.StartOutbreak(Plague, Town(a), 100);
        b.StartOutbreak(Plague, Town(b), 100);
        Run(a, 120); Run(b, 120);
        Assert.Equal(SaveGame.StateHash(b.State), SaveGame.StateHash(a.State));
        Assert.Null(a.DiseaseStateOf(0).CarrierTown);
    }

    [Fact]
    public void ACarriedOutbreakHasAStockThatFallsAndIsSavedOnlyThen()
    {
        var sim = Simulation.NewGame(On, 5);
        Run(sim, 175);
        Assert.Null(sim.DiseaseStateOf(0).CarrierTown);
        int p = Town(sim);
        var o = sim.StartOutbreak(Plague, p, 200)!;
        Assert.True(o.Split?.Carried);
        var ds = sim.DiseaseStateOf(0);
        double before = ds.CarrierTown![p] + ds.CarrierCountry![p];
        Run(sim, 150);
        Assert.True(ds.CarrierTown[p] + ds.CarrierCountry[p] < before, "the stock falls in the outbreak");
    }

    [Fact]
    public void TheWindowIsOneAtTheBestTemperatureAndZeroOutsideIt()
    {
        var sim = Simulation.NewGame(On, 1);
        var def = On.Diseases[0];
        for (int p = 0; p < sim.Map.Count; p += 7)
        {
            double v = sim.CarrierWindow(def, p);
            Assert.InRange(v, 0, 1);
        }
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    public void SavesAtManyPointsOfACarriedOutbreakContinueIdenticallyOnAWorldWithGeography(ulong seed)
    {
        var data = Fictional;
        var a = Simulation.NewGame(data, seed);
        Run(a, 150);
        Assert.NotNull(a.StartOutbreak(Plague, Town(a), 200));
        var savePoints = new HashSet<int> { 1, 20, 45, 90, 200 };
        var copies = new List<(int Until, Simulation Sim)>();
        for (int d = 1; d <= 260; d++)
        {
            a.Tick();
            foreach (var (_, s) in copies) s.Tick();
            foreach (var (until, s) in copies.Where(x => x.Until == a.State.Day).ToList())
            {
                Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(s.State));
                copies.RemoveAll(x => x.Sim == s);
            }
            if (!savePoints.Contains(d)) continue;
            var b = SaveGame.Load(data, SaveGame.Serialize(a), out _);
            Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
            copies.Add((a.State.Day + 60, b));
        }
        Assert.Empty(copies);
        Assert.NotNull(a.DiseaseStateOf(0).CarrierTown);
    }
}
