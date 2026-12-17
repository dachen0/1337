using System.Text.Json;
using Sim.Data;
using Sim.Generation;
using Sim.Map;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Climate over time (sim/Systems/Climate.cs, docs/design/climate_change.md): the switch, determinism and saves, the
/// processes' statistics, eruptions, cold decades on marginal land, no dates, and the invariants.
/// </summary>
[Collection("world")]
public class ClimateChangeTests
{
    readonly WorldFixture w;

    public ClimateChangeTests(WorldFixture w) { this.w = w; }

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    GameData Load(string defines, byte[]? geography = null, bool assembliesOff = false)
    {
        var m = new MemoryDataSource(w.Source);
        if (geography != null) m.Put(GeographyLoader.FilePath, geography);
        m.Put("common/defines/99_test_climate.json", System.Text.Encoding.UTF8.GetBytes(defines));
        if (assembliesOff) m.Put("common/assemblies/99_test_off.json", System.Text.Encoding.UTF8.GetBytes(WorldFixture.AssembliesOff));
        return GameData.Load(m);
    }

    GameData? off, zonal, offNoPersons;
    // Wages, assemblies and armies by source (which came later) are off too, so this is the world the golden hashes were taken from.
    GameData Off => off ??= Load("""{ "climate_enabled": false, "wages_enabled": false, "armies_enabled": false, "money_enabled": false }""", assembliesOff: true);
    /// <summary>Climate, wages and assemblies off, and persons off too (a shadow: PersonsTests): the world the pins were taken from.</summary>
    GameData OffNoPersons => offNoPersons ??= GameData.Load(PersonsTests.WithPersons(WorldFixture.WithFile(WorldFixture.WithDefines(w.Source,
        "{ \"climate_enabled\": false, \"wages_enabled\": false, " + WorldFixture.LaterOff + " }"), "common/assemblies/99_test_off.json", WorldFixture.AssembliesOff), PersonsTests.Off));

    /// <summary>
    /// The test world with a geography in which every province has the zonal climate of its latitude (sea level, 700 mm
    /// of rain), so seasons shorten towards the poles: the marginal land of the cold decades.
    /// </summary>
    GameData Zonal => zonal ??= Load("{}", ZonalGeography());

    byte[] ZonalGeography()
    {
        var map = w.Data.Map;
        var plain = Simulation.NewGame(Off, 1);
        var file = new GeographyFile();
        for (int p = 0; p < map.Count; p++)
        {
            double lat = Math.Round(plain.Latitude(p), 1);
            double temp = GeographyGenerator.SeaLevelTemp(lat, 0.5), range = GeographyGenerator.TempRange(lat, 0.5);
            file.Provinces[p.ToString()] = new ProvinceGeo
            {
                Lat = lat, Temp = Math.Round(temp, 1), TempRange = Math.Round(range, 1), Rain = 700, SummerRain = 0.45,
                Season = (int)Math.Round(GeographyGenerator.DaysAbove(temp, range, 5)), Climate = map.Provinces[p].Sea ? "sea" : "oceanic",
            };
        }
        return JsonSerializer.SerializeToUtf8Bytes(file, Json.DataWrite);
    }

    // ------------------------------------------------------------------ the switch

    [Fact]
    public void HashUnchangedWithClimateOff()
    {
        // Golden hashes of the test world (seed 3, markets and the sea on) from the code before climate over time
        // (realism at cb7dca9). The state carries its format version: pin it, so a later format bump alone does not
        // change them.
        // Retaken for succession wars (agent/succession: its state and the risings' aims move every hash).
        // Know-how (on by default, agent/technique) is switched off too: that code had none, and off it leaves the state untouched.
        // Retaken once for the structures (agent/structures: no temperaments; pressures and institutions in the state; no switch).
        var sim = Simulation.NewGame(OffNoPersons, 3);
        Assert.False(sim.Climate.On);
        Assert.Null(sim.State.Climate);
        sim.State.Version = 7;
        Assert.Equal("C2B2BDCFB6DF6A85", SaveGame.StateHash(sim.State));
        Days(sim, 400);
        Assert.Equal("AB89AE25D372B010", SaveGame.StateHash(sim.State));
        Assert.Null(sim.State.Climate);
        Assert.DoesNotContain("\"Climate\"", SaveGame.Serialize(sim));
        int p = Enumerable.Range(0, sim.Map.Count).First(q => !sim.Map.Provinces[q].Sea);
        Assert.Equal(0, sim.Climate.Summer(p));
        Assert.Equal(0, sim.Climate.YieldChange(p));
        Assert.Null(sim.Climate.Cause(p));
        Assert.Equal(1, sim.Climate.Storminess(p, 1));
        Assert.Equal((0.0, 0.0), sim.Climate.SeasonAnomaly(p, 7));
    }

    [Fact]
    public void OnByDefaultAndSaved()
    {
        var sim = Simulation.NewGame(w.Data, 3);
        Assert.True(sim.Climate.On);
        Assert.NotNull(sim.State.Climate);
        Assert.Equal(1, sim.State.Climate!.Years); // drawn at the start: the first year's weather is the climate's too
        Assert.Contains("\"Climate\"", SaveGame.Serialize(sim));
    }

    // ------------------------------------------------------------------ determinism and saves

    [Fact]
    public void DeterministicAndSurvivesSaveLoad()
    {
        var a = Simulation.NewGame(w.Data, 11);
        var b = Simulation.NewGame(w.Data, 11);
        Days(a, 300); Days(b, 300);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        // Saved and loaded half-way through a year: the rest of the year (its harvests and winter) and the next step
        // come out the same as without the save.
        var c = SaveGame.Load(w.Data, SaveGame.Serialize(a), out _);
        int p = Enumerable.Range(0, a.Map.Count).First(q => !a.Map.Provinces[q].Sea && a.State.Provinces[q].Pops.Count > 0);
        Assert.Equal(a.Climate.Summer(p), c.Climate.Summer(p));
        Assert.Equal(a.Climate.Cause(p), c.Climate.Cause(p));
        Days(a, 500); Days(c, 500);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(c.State));
        Assert.Equal(a.State.Climate!.Years, c.State.Climate!.Years);
        Assert.True(a.State.Climate.Years >= 2);
        // Another seed, another climate.
        var d = Simulation.NewGame(w.Data, 12);
        Assert.NotEqual(Simulation.NewGame(w.Data, 11).State.Climate!.Slow, d.State.Climate!.Slow);
    }

    // ------------------------------------------------------------------ the processes

    /// <summary>The climate alone, stepped for many years on the test world's grid.</summary>
    static (ClimateState S, ClimateGrid G) Process(Simulation sim, int years, Action<ClimateState, int>? each = null)
    {
        var g = sim.Climate.Grid!;
        var s = ClimateModel.Copy(sim.State.Climate!);
        for (int k = 0; k < years; k++)
        {
            ClimateModel.Step(s, g, sim.D);
            each?.Invoke(s, k);
        }
        return (s, g);
    }

    static double Sd(IReadOnlyList<double> x)
    {
        double m = x.Average();
        return Math.Sqrt(x.Sum(v => (v - m) * (v - m)) / (x.Count - 1));
    }

    static double Lag1(IReadOnlyList<double> x)
    {
        double m = x.Average(), c0 = 0, c1 = 0;
        for (int i = 0; i < x.Count; i++) c0 += (x[i] - m) * (x[i] - m);
        for (int i = 1; i < x.Count; i++) c1 += (x[i] - m) * (x[i - 1] - m);
        return c1 / c0;
    }

    [Fact]
    public void ProcessStatisticsOverALongRun()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        var d = sim.D;
        const int years = 4000;
        var g0 = sim.Climate.Grid!;
        // A land node at 45-60° (a HadCET-like place) and one in the tropics.
        int north = Enumerable.Range(0, g0.Count).First(n => g0.NodeLand[n] && g0.NodeLat[n] is >= 45 and <= 60);
        var summer = new List<double>();
        var tropic = new List<double>();
        int tropicNode = Enumerable.Range(0, g0.Count).FirstOrDefault(n => g0.NodeLand[n] && Math.Abs(g0.NodeLat[n]) <= 12, -1);
        var slow = new List<double>();
        int eruptions = 0, big = 0;
        var start = sim.State.Climate!.EruptionCount;
        var (s, g) = Process(sim, years, (s, k) =>
        {
            summer.Add(ClimateModel.NodeSummer(s, g0, north, d));
            if (tropicNode >= 0) tropic.Add(ClimateModel.NodeSummer(s, g0, tropicNode, d));
            slow.Add(s.Slow);
            foreach (var e in s.Eruptions)
                if (e.Year == s.Years) { eruptions++; if (ClimateModel.Cooling(e.Size, d) >= d.ClimateVeilNotable) big++; }
        });
        // HadCET-like: annual SD a little under the summers' 0.80, lag-1 small, decade means about 0.3.
        double sd = Sd(summer);
        Assert.InRange(sd, 0.5, 0.95);
        Assert.InRange(Lag1(summer), 0.05, 0.45);
        var decades = Enumerable.Range(0, years / 10).Select(i => summer.Skip(i * 10).Take(10).Average()).ToList();
        Assert.InRange(Sd(decades), 0.22, 0.45);
        // No built-in trend or offset: the mean is near zero (eruptions are centred) and the two halves agree.
        Assert.InRange(summer.Average(), -0.1, 0.1);
        Assert.InRange(summer.Take(years / 2).Average() - summer.Skip(years / 2).Average(), -0.15, 0.15);
        // The century-scale wander keeps its SD.
        Assert.InRange(Sd(slow), 0.10, 0.20);
        // Eruptions: 7 a century of 5 Tg or more, about 2.4 of them cooling 50° by 0.5 °C or more.
        Assert.InRange(eruptions * 100.0 / years, 6.0, 8.0);
        Assert.InRange(big * 100.0 / years, 1.8, 3.2);
        // The tropics swing less than the north (polar amplification).
        if (tropic.Count > 0) Assert.True(Sd(tropic) < sd * 0.8, $"tropics {Sd(tropic):F2} against north {sd:F2}");
        Assert.Empty(ProblemsAfter(sim, s));
    }

    static List<string> ProblemsAfter(Simulation sim, ClimateState s)
    {
        sim.State.Climate = s;
        sim.Climate.Changed();
        return sim.CheckInvariants().Where(x => x.Contains("climate")).ToList();
    }

    [Fact]
    public void MoistureSetsNeighboursAgainstEachOther()
    {
        // The seesaw: moisture is alike next door and unlike (or opposite) a few thousand km away (here north-south:
        // the test world is narrow).
        var sim = Simulation.NewGame(w.Data, 6);
        var g = sim.Climate.Grid!;
        double near = 0, far = 0, nn = 0, nf = 0, vv = 0;
        Process(sim, 600, (s, _) =>
        {
            for (int a = 0; a < g.Count; a++)
                for (int b = 0; b < g.Count; b++)
                {
                    double dx = Math.Abs(g.NodeKm[a] - g.NodeKm[b]), dl = Math.Abs(g.NodeLat[a] - g.NodeLat[b]);
                    if (dl < 1e-9 && Math.Abs(dx - g.StepKm) < 1e-6 && g.StepKm <= 1300) { near += s.Wet[a] * s.Wet[b]; nn++; }
                    else if (dx < 1e-6 && dl >= 12 && dl <= 25) { far += s.Wet[a] * s.Wet[b]; nf++; }
                }
            foreach (var v in s.Wet) vv += v * v;
        });
        double var1 = vv / (600.0 * g.Count);
        Assert.True(near / nn / var1 > 0.3, $"neighbours {near / nn / var1:F2}");
        Assert.True(far / nf / var1 < 0.1, $"far apart {far / nf / var1:F2}");
    }

    // ------------------------------------------------------------------ eruptions

    [Fact]
    public void EruptionCoolsTheNorthMoreThanTheSouthForThreeYears()
    {
        var d = Zonal.Defines;
        var s = new ClimateState { Years = 10 };
        s.Eruptions.Add(new Eruption { Year = 10, Size = 20, Hemisphere = 0 });
        double north0 = ClimateModel.VeilCooling(s, 60, d), tropics0 = ClimateModel.VeilCooling(s, 5, d), south0 = ClimateModel.VeilCooling(s, -55, d);
        // A tropical eruption: both hemispheres, more towards the poles; about 0.8 °C at 50-60° for a Huaynaputina.
        Assert.InRange(north0, -1.0, -0.6);
        Assert.True(north0 < tropics0 * 1.8, $"north {north0:F2}, tropics {tropics0:F2}");
        Assert.InRange(south0 / north0, 0.8, 1.2);
        // Then 60% and 25% of it, and gone in the fourth summer (against the long-run mean, so a little warm).
        s.Years = 11;
        Assert.InRange(ClimateModel.VeilCooling(s, 60, d) - ClimateModel.VeilCooling(new ClimateState(), 60, d), 0.6 * north0 - 0.05, 0.6 * north0 + 0.05);
        s.Years = 12;
        Assert.InRange(ClimateModel.VeilCooling(s, 60, d) - ClimateModel.VeilCooling(new ClimateState(), 60, d), 0.25 * north0 - 0.05, 0.25 * north0 + 0.05);
        s.Years = 13;
        Assert.Equal(ClimateModel.VeilCooling(new ClimateState(), 60, d), ClimateModel.VeilCooling(s, 60, d), 9);
        // A northern eruption cools the north and spares the south.
        var n = new ClimateState { Years = 5 };
        n.Eruptions.Add(new Eruption { Year = 5, Size = 20, Hemisphere = 1 });
        double baseline = ClimateModel.VeilCooling(new ClimateState(), -55, d);
        Assert.True(ClimateModel.VeilCooling(n, -55, d) - baseline > 0.3 * (ClimateModel.VeilCooling(n, 55, d) - baseline),
            "the south cools far less than the north after a northern eruption");
        // It weakens the monsoon.
        Assert.True(ClimateModel.Monsoon(s, d) > ClimateModel.Monsoon(new ClimateState { Years = 10, Eruptions = { new Eruption { Year = 10, Size = 20 } } }, d));

        // In a game: the provinces of the north lose more of their harvest than those of the warm south.
        var sim = Simulation.NewGame(Zonal, 4);
        var st = sim.State.Climate!;
        st.Slow = 0; st.Monsoon = 0;
        Array.Clear(st.Summer); Array.Clear(st.Wet); Array.Clear(st.Winter); Array.Clear(st.Decade);
        st.Eruptions.Clear();
        sim.Climate.Changed();
        var land = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea).ToList();
        var calm = land.ToDictionary(p => p, sim.Climate.YieldChange);
        st.Eruptions.Add(new Eruption { Year = st.Years, Size = 30, Hemisphere = 0 });
        sim.Climate.Changed();
        double Loss(Func<double, bool> band) => land.Where(p => band(Math.Abs(sim.Latitude(p)))).Average(p => sim.Climate.YieldChange(p) - calm[p]);
        double hi = Loss(l => l >= 50), lo = Loss(l => l <= 25);
        Assert.True(hi < 0 && hi < 2 * lo, $"north {hi:P1}, south {lo:P1}");
        int pn = land.Where(p => sim.Latitude(p) >= 50).OrderByDescending(p => sim.Latitude(p)).First();
        Assert.Contains("dust veil", sim.Climate.Cause(pn));
        // The veil lasts three summers.
        for (int k = 0; k < 3; k++)
        {
            Assert.True(sim.Climate.Veil(pn) < -0.2, $"summer {k + 1}: {sim.Climate.Veil(pn):F2}");
            st.Years++;
            sim.Climate.Changed();
        }
        Assert.True(sim.Climate.Veil(pn) > 0, "the fourth summer is clear (a shade warm against the long-run mean)");
    }

    // ------------------------------------------------------------------ cold decades and marginal land

    [Fact]
    public void ColdDecadeHurtsMarginalLandMore()
    {
        var sim = Simulation.NewGame(Zonal, 8);
        var st = sim.State.Climate!;
        // A cold decade (-0.6 °C everywhere at 50°), no fresh anomalies, no veils.
        st.Slow = -0.6; st.Monsoon = 0;
        Array.Clear(st.Summer); Array.Clear(st.Wet); Array.Clear(st.Winter); Array.Clear(st.Decade);
        for (int n = 0; n < st.Summer.Length; n++) st.Summer[n] = 0;
        st.Eruptions.Clear();
        sim.Climate.Changed();
        var land = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.State.Provinces[p].Pops.Count > 0).ToList();
        var marginal = land.Where(p => sim.GrowingSeasonDays(p) < 160).ToList();
        var good = land.Where(p => sim.GrowingSeasonDays(p) >= 260).ToList();
        Assert.NotEmpty(marginal);
        Assert.NotEmpty(good);
        double lossMarginal = marginal.Average(sim.Climate.YieldChange), lossGood = good.Average(sim.Climate.YieldChange);
        Assert.True(lossMarginal < -0.05, $"marginal {lossMarginal:P1}");
        Assert.True(lossMarginal < 2 * lossGood, $"marginal {lossMarginal:P1} against good {lossGood:P1}");
        // The season is shorter this year where it was short.
        int m = marginal[0];
        Assert.True(sim.Climate.GrowingSeasonThisYear(m) < sim.GrowingSeasonDays(m) - 3);
        // Warm dry land suffers from drought, not cold.
        var hotDry = Load("{}", ZonalGeographyWith(p => (26, 300)));
        var h = Simulation.NewGame(hotDry, 8);
        int q = Enumerable.Range(0, h.Map.Count).First(p => !h.Map.Provinces[p].Sea);
        var (perDegree, perWet, flood) = h.Climate.SensitivityOf(q);
        Assert.False(flood);
        Assert.InRange(perDegree, 0, 0.005);
        Assert.True(perWet >= 0.1, $"per SD of rain {perWet}");
    }

    byte[] ZonalGeographyWith(Func<int, (double Temp, double Rain)> climate)
    {
        var map = w.Data.Map;
        var plain = Simulation.NewGame(Off, 1);
        var file = new GeographyFile();
        for (int p = 0; p < map.Count; p++)
        {
            var (temp, rain) = climate(p);
            file.Provinces[p.ToString()] = new ProvinceGeo
            {
                Lat = Math.Round(plain.Latitude(p), 1), Temp = temp, TempRange = 12, Rain = rain, SummerRain = 0.3,
                Season = (int)Math.Round(GeographyGenerator.DaysAbove(temp, 12, 5)), Climate = map.Provinces[p].Sea ? "sea" : "desert",
            };
        }
        return JsonSerializer.SerializeToUtf8Bytes(file, Json.DataWrite);
    }

    // ------------------------------------------------------------------ the harvest and the winter

    [Fact]
    public void HarvestKeepsItsSwingAndGainsCorrelation()
    {
        var sim = Simulation.NewGame(Zonal, 9);
        var land = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea).ToList();
        foreach (int p in land)
        {
            double sigma = sim.YieldVariability(p), k = sim.Climate.LocalShare(p);
            double total = k * k + sim.Climate.YieldVariance(p) / (sigma * sigma);
            // The local weather gives up as much variance as the climate adds (unless capped at its minimum share).
            Assert.True(total <= 1.0001 || k <= Math.Sqrt(sim.D.ClimateWeatherMinShare) + 1e-9, $"province {p}: {total:F3}");
        }
        // The breakdown names the climate's part.
        int q = land.First(p => sim.State.Provinces[p].Pops.Count > 0);
        var b = new Breakdown();
        sim.YieldFactor(q, b);
        Assert.Contains(b.Lines, l => l.Label.StartsWith("Climate:"));
    }

    [Fact]
    public void ColdWinterLengthensTheCampaigningWinter()
    {
        var sim = Simulation.NewGame(Zonal, 10);
        var st = sim.State.Climate!;
        int p = Enumerable.Range(0, sim.Map.Count).Where(q => !sim.Map.Provinces[q].Sea && sim.Latitude(q) is > 40 and < 60).First();
        Array.Clear(st.Winter); Array.Clear(st.Summer); st.Slow = 0; st.Eruptions.Clear();
        sim.Climate.Changed();
        int normal = sim.Climate.WinterMonthsThisYear(p);
        Assert.Equal(sim.WinterMonths(p), normal);
        for (int n = 0; n < st.Winter.Length; n++) st.Winter[n] = -4;
        sim.Climate.Changed();
        Assert.True(sim.Climate.WinterTemp(p) < -3);
        Assert.True(sim.Climate.WinterMonthsThisYear(p) > normal, $"{sim.Climate.WinterMonthsThisYear(p)} against {normal}");
        var (t, _) = sim.Climate.SeasonAnomaly(p, sim.Latitude(p) > 0 ? 1 : 7);
        Assert.True(t < -3);
        Assert.True(sim.Climate.Storminess(p, 1) is >= 0.6 and <= 1.6);
    }

    // ------------------------------------------------------------------ no dates

    [Fact]
    public void NothingDependsOnTheCalendar()
    {
        // The same game begun 200 years later has the very same climate history: nothing reads the year.
        var a = Simulation.NewGame(w.Data, 13);
        var b = Simulation.NewGame(w.Data, 13);
        var start = new Date(b.State.Day);
        b.State.Day = Date.Of(start.Year + 200, start.Month, start.Day).Days;
        for (int i = 0; i < 3 * 365; i++) { a.Tick(); b.Tick(); }
        var sa = a.State.Climate!;
        var sb = b.State.Climate!;
        Assert.Equal(sa.Years, sb.Years);
        Assert.Equal(sa.Slow, sb.Slow);
        Assert.Equal(sa.Summer, sb.Summer);
        Assert.Equal(sa.Wet, sb.Wet);
        Assert.Equal(sa.Eruptions.Select(e => (e.Year, e.Size)), sb.Eruptions.Select(e => (e.Year, e.Size)));
        // And the statistics of the process alone do not know the year either: two long runs from the same seed agree.
        var ta = Process(a, 300).S;
        var tb = Process(b, 300).S;
        Assert.Equal(ta.EruptionCount, tb.EruptionCount);
        Assert.Equal(ta.Slow, tb.Slow);
    }

    // ------------------------------------------------------------------ invariants

    [Fact]
    public void InvariantsCatchBadClimate()
    {
        var sim = Simulation.NewGame(w.Data, 14);
        Days(sim, 400);
        Assert.Empty(sim.CheckInvariants());
        sim.State.Climate!.Summer[0] = double.NaN;
        Assert.Contains(sim.CheckInvariants(), x => x.Contains("climate"));
        sim.State.Climate.Summer[0] = 0;
        sim.State.Climate.Slow = 5;
        Assert.Contains(sim.CheckInvariants(), x => x.Contains("climate"));
        sim.State.Climate.Slow = 0;
        sim.State.Climate.Eruptions.Add(new Eruption { Year = sim.State.Climate.Years, Size = 1e6 });
        Assert.Contains(sim.CheckInvariants(), x => x.Contains("eruption"));
    }

    [Fact]
    public void DefinesAreChecked()
    {
        var ex = Assert.Throws<DataException>(() => Load("""{ "climate_decade_persistence": 1.2 }"""));
        Assert.Contains(ex.Errors, e => e.Contains("persistence"));
        Assert.Throws<DataException>(() => Load("""{ "climate_not_a_key": 1 }"""));
    }
}
