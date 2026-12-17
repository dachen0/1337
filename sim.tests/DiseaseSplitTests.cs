using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>A province's people in two parts for an outbreak, town and country (DiseaseSplit.cs): orderings and rates, not years.</summary>
[Collection("world")]
public class DiseaseSplitTests
{
    readonly WorldFixture w;
    public DiseaseSplitTests(WorldFixture fixture) { w = fixture; }

    const string Plague = "great_plague";
    static void Run(Simulation sim, int days) { for (int i = 0; i < days; i++) sim.Tick(); }

    Simulation SummerGame(ulong seed, GameData? data = null)
    {
        var sim = Simulation.NewGame(data ?? w.Data, seed);
        Run(sim, 155);
        return sim;
    }

    static int Town(Simulation sim) =>
        Enumerable.Range(0, sim.Map.Count)
            .Where(p => !sim.Map.Provinces[p].Sea && sim.TownPeople(p) > 1 && sim.TotalPop(p) > 5)
            .OrderByDescending(p => sim.TotalPop(p)).ThenBy(p => p).First();

    GameData Off => GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"disease_town_country_enabled\": false }"));

    [Fact]
    public void TheSwitchTurnsTheSplitOff()
    {
        Assert.False(Off.DiseaseDefines.TownCountry);
        Assert.True(w.Data.DiseaseDefines.TownCountry);
        var sim = SummerGame(4, Off);
        int p = Town(sim);
        var o = sim.StartOutbreak(Plague, p)!;
        Assert.Null(o.Split);
        Assert.Null(sim.DiseaseStateOf(0).TownImmune);
        Run(sim, 60);
        Assert.DoesNotContain("TownSick", SaveGame.Serialize(sim));
    }

    [Fact]
    public void AnOutbreakHasTwoPartsAndTheWholeIsTheirSum()
    {
        var sim = SummerGame(4);
        int p = Town(sim);
        var o = sim.StartOutbreak(Plague, p)!;
        Assert.NotNull(o.Split);
        Assert.True(o.Split!.TownSick > 0 && o.Split.CountrySick == 0, "a traveller arrives in the town");
        for (int i = 0; i < 90; i++)
        {
            sim.Tick();
            if (sim.OutbreakAt(0, p) == null) break;
            double whole = (o.Split.TownSick + o.Split.CountrySick) / sim.TotalPop(p); // people move a little between steps
            Assert.True(Math.Abs(o.Infected - whole) <= 0.02 * o.Infected + 1e-6, $"{o.Infected} against {whole}");
            Assert.True(sim.DiseaseStateOf(0).TownImmune![p] <= sim.DiseaseStateOf(0).Immune[p] + 1e-9);
        }
        Assert.True(o.Split.CountryCases > 0, "the country catches it from the town at market");
        Assert.True(o.Split.TownCases > 0);
    }

    [Fact]
    public void TheTownIsCrowdedAndThinCountryIsNot()
    {
        var sim = SummerGame(4);
        var def = sim.Data.Diseases[0];
        int thin = 0, towns = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea || sim.TownPeople(p) <= 0.05) continue;
            var (fT, fC) = sim.PartFactors(def, p, sim.TotalPop(p) - sim.TownPeople(p));
            towns++;
            Assert.True(fT >= fC - 1e-9, $"{sim.ProvinceName(p)}: town {fT:F2} country {fC:F2}");
            if (fC < fT * 0.8) thin++;
        }
        Assert.True(towns > 0 && thin > 0, $"{thin} of {towns} provinces have country thinner than their town");
    }

    [Fact]
    public void AnArrivalAtATownTakesHoldWhereAThinCountryRefuses()
    {
        // The same plague started by an arrival (forced) and one that has to pass the gate: with the split the gate is the
        // town's, which is crowded by what a town is, so it is met more often than the whole province's.
        var sim = SummerGame(4);
        var def = sim.Data.Diseases[0];
        int mett = 0, refused = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea || sim.TownPeople(p) <= 0.05) continue;
            var (fT, fC) = sim.PartFactors(def, p, sim.TotalPop(p) - sim.TownPeople(p));
            if (fT * def.Transmission * def.DaysInfectious * 0.9 >= 0.5 && fC * def.Transmission * def.DaysInfectious * 0.9 < 0.5) mett++;
            else if (fT * def.Transmission * def.DaysInfectious * 0.9 < 0.5) refused++;
        }
        Assert.True(mett > 0, $"{mett} provinces whose town takes it and whose country alone would refuse; {refused} refuse even at the town");
    }

    [Fact]
    public void SaveAndLoadMidOutbreakWithTwoPartsContinuesIdentically()
    {
        var a = SummerGame(9);
        int p = Town(a);
        Assert.NotNull(a.StartOutbreak(Plague, p));
        Run(a, 70);
        Assert.NotNull(a.OutbreakAt(0, p)?.Split);
        var b = SaveGame.Load(w.Data, SaveGame.Serialize(a), out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Assert.Equal(a.OutbreakAt(0, p)!.Split!.CountrySick, b.OutbreakAt(0, p)!.Split!.CountrySick, 12);
        Run(a, 400);
        Run(b, 400);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
    }

    [Fact]
    public void TheTownIsStruckHarderThanTheCountry()
    {
        double townDead = 0, townPop = 0, countryDead = 0, countryPop = 0;
        foreach (ulong seed in new ulong[] { 3, 4, 5 })
        {
            var sim = SummerGame(seed);
            int p = Town(sim);
            var o = sim.StartOutbreak(Plague, p)!;
            Run(sim, 365);
            var s = o.Split!;
            townDead += s.TownDeaths; townPop += s.TownPop0; countryDead += s.CountryDeaths; countryPop += s.CountryPop0;
        }
        Assert.True(townDead / townPop > countryDead / countryPop, $"town {townDead / townPop:P1}, country {countryDead / countryPop:P1}");
    }

    static GameData? fictional;
    /// <summary>The default fictional world (data/), which has geography: the test world has none and hides what a rebuilt network does.</summary>
    static GameData Fictional => fictional ??= GameData.Load(new LayeredDataSource(Path.Combine(WorldFixture.FindRoot(), "data"), null, null));

    /// <summary>A save at many points of an outbreak with two parts, run on in lockstep with the game that was not saved (review wave 3's lesson).</summary>
    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    public void SavesAtManyPointsOfAnOutbreakContinueIdenticallyOnAWorldWithGeography(ulong seed)
    {
        var a = Simulation.NewGame(Fictional, seed);
        Run(a, 150);
        int p = Town(a);
        Assert.NotNull(a.StartOutbreak(Plague, p, 200));
        var savePoints = new HashSet<int> { 1, 20, 45, 90, 200 };
        var copies = new List<(int Until, Simulation Sim)>();
        for (int d = 1; d <= 200 + 60; d++)
        {
            a.Tick();
            foreach (var (_, s) in copies) s.Tick();
            foreach (var (until, s) in copies.Where(x => x.Until == a.State.Day).ToList())
            {
                Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(s.State));
                copies.RemoveAll(x => x.Sim == s);
            }
            if (!savePoints.Contains(d)) continue;
            var b = SaveGame.Load(Fictional, SaveGame.Serialize(a), out _);
            Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
            copies.Add((a.State.Day + 60, b));
        }
        Assert.Empty(copies);
        Assert.True(a.State.Epidemics.Active.Any(o => o.Split != null) || a.DiseaseStateOf(0).TownImmune != null);
    }
}
