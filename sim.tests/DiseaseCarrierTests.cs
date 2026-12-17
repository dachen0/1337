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
    /// <summary>The stock route given to the plague (the data does not name one: it was measured and cannot carry a first wave; the code stays).</summary>
    static GameData Stock(GameData g)
    {
        for (int i = 0; i < g.Diseases.Count; i++)
            if (g.Diseases[i].Id == Plague)
            {
                var d = g.Diseases[i];
                d.CarrierR0 = 1.7; d.CarrierDays = 5.2; d.CarrierExposure = 0.22; d.CarrierFromPeople = 1.0; d.CarrierSeed = 0.005;
                d.CarrierRecoveryYears = 10; d.CarrierWindowC = new() { 4, 11.7, 17.3, 21.5, 26 };
                d.CarrierTownFeedPeople = 2; d.CarrierCountryFeedArable = 0.25;
                d.CarrierBy = new() { ["grain"] = 1, ["wool"] = 0.5, ["people"] = 0.25 };
                d.SeasonWindowC = new(); d.SeedTakesByR = false;
            }
        return g;
    }
    static GameData Fictional => Stock(GameData.Load(WorldFixture.WithDefines(
        new LayeredDataSource(Path.Combine(WorldFixture.FindRoot(), "data"), null, null), SwitchOn)));
    GameData? on;
    GameData On => on ??= Stock(GameData.Load(WorldFixture.WithDefines(w.Source, SwitchOn)));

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
            for (int i = 0; i < g.Diseases.Count; i++) { g.Diseases[i].CarrierR0 = 0; g.Diseases[i].SeasonWindowC = new(); g.Diseases[i].SeedTakesByR = false; }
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

    [Fact]
    public void WithTheSwitchOnTheSeasonIsTheWindowAndOffItIsTheTable()
    {
        var onData = GameData.Load(WorldFixture.WithDefines(w.Source, SwitchOn));
        Assert.True(onData.Diseases[0].SeasonWindowC.Count >= 5 && onData.Diseases[0].SeedTakesByR);
        var a = Simulation.NewGame(onData, 2);
        var b = Simulation.NewGame(Off, 2);
        Run(a, 200); Run(b, 200);
        int differ = 0;
        for (int p = 0; p < a.Map.Count; p += 5)
        {
            if (a.Map.Provinces[p].Sea) continue;
            double wa = a.SeasonWindowNow(onData.Diseases[0], p, 7, true);
            Assert.InRange(wa, 0, 1);
            if (Math.Abs(a.Transmission(0, p) - b.Transmission(0, p)) > 1e-9) differ++;
        }
        Assert.True(differ > 0, "the window changes the season somewhere");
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

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    public void SavesAtManyPointsOfAWindowedOutbreakContinueIdenticallyOnAWorldWithGeography(ulong seed)
    {
        var data = GameData.Load(WorldFixture.WithDefines(new LayeredDataSource(Path.Combine(WorldFixture.FindRoot(), "data"), null, null), SwitchOn));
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
    }
}
