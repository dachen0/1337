using System.Text;
using System.Text.Json;
using Sim.Data;
using Sim.Generation;
using Sim.Map;

namespace Sim.Tests;

/// <summary>Geography layers: geogen, map/geography.json loading and validation, and the define-gated hooks.</summary>
[Collection("world")]
public class GeographyTests
{
    readonly WorldFixture w;

    public GeographyTests(WorldFixture w) { this.w = w; }

    // The test world is small (1024x512), so rivers are counted from smaller flows than on the real map.
    static GeoGenOptions SmallWorld() => new() { Seed = 3, MinorFlow = 8, NavigableFlow = 25, GreatFlow = 150 };

    GeoGenResult Generate(GeoGenOptions? o = null)
    {
        var bytes = w.Source.ReadBytes("map/heightmap.png");
        return GeographyGenerator.Generate(w.Data.Map, Png.Decode(bytes), bytes, o ?? SmallWorld());
    }

    static MemoryDataSource With(IDataSource src, byte[]? geography, string? defines = null)
    {
        var m = new MemoryDataSource(src);
        if (geography != null) m.Put(GeographyLoader.FilePath, geography);
        if (defines != null) m.Put("common/defines/99_test.json", defines);
        return m;
    }

    [Fact]
    public void WithoutFileEverythingIsNeutral()
    {
        Assert.Null(w.Data.Map.Geography);
        var sim = Simulation.NewGame(w.Data, 1);
        int p = Enumerable.Range(0, sim.Map.Count).First(i => !sim.Map.Provinces[i].Sea && sim.Map.Provinces[i].Neighbors.Length > 0);
        int q = sim.Map.Provinces[p].Neighbors[0];
        Assert.Null(sim.Geo(p));
        Assert.Equal(-1, sim.RiverLink(p));
        Assert.Equal(0, sim.HarbourQuality(p));
        // Near the equator the map-row rule adds no swing.
        int eq = Enumerable.Range(0, sim.Map.Count).Where(i => !sim.Map.Provinces[i].Sea).OrderBy(i => Math.Abs(sim.Latitude(i))).First();
        Assert.Equal(1, sim.HarvestSensitivity(eq));
        Assert.Equal(sim.D.HarvestMonth, sim.HarvestMonth(p));
        Assert.Equal(sim.Map.CenterDistance(p, q) * sim.D.CampaignKmPerPixel, sim.CarriageCost(p, q), 9);
    }

    [Fact]
    public void GeogenIsDeterministicAndLoads()
    {
        var a = Generate();
        var b = Generate();
        Assert.Equal(a.Json, b.Json);
        Assert.NotEqual(a.Json, Generate(new GeoGenOptions { Seed = 4, MinorFlow = 8, NavigableFlow = 25, GreatFlow = 150 }).Json);

        var data = GameData.Load(With(w.Source, a.Json));
        var geo = data.Map.Geography;
        Assert.NotNull(geo);
        Assert.Null(data.Map.GeographyNote);
        for (int p = 0; p < data.Map.Count; p++)
        {
            var g = geo!.Of(p);
            Assert.NotNull(g);
            Assert.True(geo.ClimateIndex[p] >= 0);
            if (data.Map.Provinces[p].Sea) Assert.Equal("sea", g!.Climate);
            else Assert.NotEqual("sea", g!.Climate);
        }
        Assert.NotEmpty(geo!.Rivers);
        Assert.Contains(geo.Provinces, g => g != null && g.River >= 2);
        Assert.Contains(geo.Provinces, g => g != null && g.Harbour > 0);
    }

    [Fact]
    public void RiversRunDownhillToTheSea()
    {
        var r = Generate();
        var map = w.Data.Map;
        Assert.NotEmpty(r.RawRivers);
        foreach (var (cells, surface) in r.RawRivers)
        {
            // Every river ends in the sea, and its water surface falls all the way (the filled heightmap: across a
            // basin the river runs at the level of the lake it would form, never uphill).
            int last = cells[^1];
            int px = Math.Min(map.Width - 1, (int)((last % r.GridWidth + 0.5) * map.Width / r.GridWidth));
            int py = Math.Min(map.Height - 1, (int)((last / r.GridWidth + 0.5) * map.Height / r.GridHeight));
            Assert.True(map.Provinces[map.ProvinceAt(px, py)].Sea, "river does not end in the sea");
            for (int i = 1; i < surface.Length; i++) Assert.True(surface[i] < surface[i - 1], $"river flows uphill at step {i}");
        }
        // Drawn lines end in the sea or on another line (a confluence).
        var ends = new HashSet<(double, double)>();
        foreach (var line in r.File.Rivers)
            for (int i = 0; i + 1 < line.Points.Length; i += 2) ends.Add((line.Points[i], line.Points[i + 1]));
        foreach (var line in r.File.Rivers)
        {
            if (line.Mouth != null) continue;
            int n = line.Points.Length;
            var end = (line.Points[n - 2], line.Points[n - 1]);
            Assert.Contains(r.File.Rivers, other => other != line && Enumerable.Range(0, other.Points.Length / 2).Any(k => (other.Points[2 * k], other.Points[2 * k + 1]) == end));
        }
        // Province river links form chains that reach a sea zone.
        var data = GameData.Load(With(w.Source, r.Json));
        var sim = Simulation.NewGame(data, 1);
        int chains = 0;
        for (int p = 0; p < data.Map.Count; p++)
        {
            if (sim.RiverLink(p) < 0) continue;
            chains++;
            int cur = p, steps = 0;
            while (!data.Map.Provinces[cur].Sea && steps++ < data.Map.Count)
            {
                int next = sim.Geo(cur)!.RiverDown ?? -1;
                Assert.True(next >= 0, $"river chain from {p} stops at {cur} before the sea");
                Assert.True(data.Map.AreNeighbors(cur, next));
                Assert.True(data.Map.Provinces[next].Sea || sim.RiverClass(next) >= sim.RiverClass(cur), "rivers shrink downstream");
                cur = next;
            }
            Assert.True(data.Map.Provinces[cur].Sea);
        }
        Assert.True(chains > 0);
    }

    [Fact]
    public void HashesUnchangedWithDefinesOff()
    {
        var r = Generate();
        // River crossings, passes and the climate consumers are on in the base game since calibration, and markets (on by
        // default) use rivers and harbours whenever the map has them; switch them off explicitly here.
        // Persons are off in DataNoMarkets (a shadow: PersonsTests), so here too.
        var with = GameData.Load(PersonsTests.WithPersons(With(w.Source, r.Json, """{ "geo_river_crossings": false, "geo_mountain_passes": false, "geo_harvest_climate": false, "geo_campaign_climate": false, "markets_enabled": false, "sea_enabled": false, "climate_enabled": false }"""), PersonsTests.Off));
        Assert.NotNull(with.Map.Geography);
        var a = Simulation.NewGame(w.DataNoMarkets, 5);
        var b = Simulation.NewGame(with, 5);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        for (int p = 0; p < w.Data.Map.Count; p++)
            Assert.Equal(w.Data.Map.Provinces[p].NeighborDays, with.Map.Provinces[p].NeighborDays);
        // Past a harvest, so the harvest and the campaign seasons have run.
        for (int i = 0; i < 400; i++) { a.Tick(); b.Tick(); }
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
    }

    /// <summary>A hand-made geography file for the hook tests, so they do not depend on what geogen finds.</summary>
    (byte[] Json, int A, int B, int C, int D, int E, int F, int Down) HandMade()
    {
        var map = w.Data.Map;
        var pairs = new List<(int, int)>();
        for (int p = 0; p < map.Count && pairs.Count < 3; p++)
        {
            if (map.Provinces[p].Sea) continue;
            foreach (int q in map.Provinces[p].Neighbors)
                if (q > p && !map.Provinces[q].Sea && !pairs.Any(x => x.Item1 == p || x.Item2 == p || x.Item1 == q || x.Item2 == q))
                {
                    pairs.Add((p, q));
                    break;
                }
        }
        var (a, b) = pairs[0];
        var (c, d) = pairs[1];
        var (e, f) = pairs[2];
        // A navigable river from province a into its neighbour b, then to a sea zone next to b if there is one.
        var file = new GeographyFile();
        for (int p = 0; p < map.Count; p++)
            file.Provinces[p.ToString()] = new ProvinceGeo { Climate = map.Provinces[p].Sea ? "sea" : "oceanic", Rain = 700, Season = 250, Temp = 10, TempRange = 14 };
        file.Provinces[a.ToString()].River = 2;
        file.Provinces[a.ToString()].RiverDown = b;
        file.Provinces[b.ToString()].River = 2;
        file.Borders.Add(new BorderGeo { A = Math.Min(a, b), B = Math.Max(a, b), River = 3, Crossing = true });
        file.Borders.Add(new BorderGeo { A = Math.Min(c, d), B = Math.Max(c, d), Climb = 400, Col = 1500, Pass = true, At = new[] { 1, 1 } });
        file.Borders.Add(new BorderGeo { A = Math.Min(e, f), B = Math.Max(e, f), Climb = 400, Col = 1800 });
        file.Provinces[e.ToString()].Rain = 200;
        file.Provinces[f.ToString()].Season = 120;
        var json = JsonSerializer.SerializeToUtf8Bytes(file, Json.DataWrite);
        return (json, a, b, c, d, e, f, b);
    }

    [Fact]
    public void RiverCrossingsAndPassesChangeTravelDays()
    {
        var (json, a, b, c, d, e, f, _) = HandMade();
        var off = GameData.Load(With(w.Source, json, """{ "geo_river_crossings": false, "geo_mountain_passes": false }"""));
        var on = GameData.Load(With(w.Source, json, """{ "geo_river_crossings": true, "geo_mountain_passes": true, "geo_river_crossing_days": [0, 0, 1, 2.5], "geo_pass_factor": 0.8, "geo_ridge_factor": 1.5 }"""));
        double Floor(GameData g, int x, int y) => Math.Max(1, g.Map.CenterDistance(x, y) / g.Defines.MovePixelsPerDay * g.Map.MinMovementCost);
        // River border: 2.5 extra days each way (a great river).
        Assert.Equal(off.Map.EdgeDays(a, b) + 2.5, on.Map.EdgeDays(a, b), 4);
        Assert.Equal(off.Map.EdgeDays(b, a) + 2.5, on.Map.EdgeDays(b, a), 4);
        // Pass: faster than before, but never below the pathfinder's bound. Ridge without a pass: half as long again.
        Assert.Equal(Math.Max(Floor(on, c, d), off.Map.EdgeDays(c, d) * 0.8), on.Map.EdgeDays(c, d), 4);
        Assert.Equal(off.Map.EdgeDays(e, f) * 1.5, on.Map.EdgeDays(e, f), 4);
        // Untouched borders stay the same.
        int g0 = Enumerable.Range(0, off.Map.Count).First(p => !off.Map.Provinces[p].Sea && p != a && p != b && p != c && p != d && p != e && p != f
                                                               && off.Map.Provinces[p].Neighbors.All(n => n != a && n != b && n != c && n != d && n != e && n != f));
        Assert.Equal(off.Map.Provinces[g0].NeighborDays, on.Map.Provinces[g0].NeighborDays);
        // Each switch alone.
        var riversOnly = GameData.Load(With(w.Source, json, """{ "geo_river_crossings": true, "geo_mountain_passes": false }"""));
        Assert.Equal(off.Map.EdgeDays(c, d), riversOnly.Map.EdgeDays(c, d), 4);
        Assert.True(riversOnly.Map.EdgeDays(a, b) > off.Map.EdgeDays(a, b));
    }

    [Fact]
    public void RiverCarriageIsCheapAlongNavigableLinks()
    {
        var (json, a, b, c, d, _, _, _) = HandMade();
        var off = Simulation.NewGame(GameData.Load(With(w.Source, json)), 1);
        var on = Simulation.NewGame(GameData.Load(With(w.Source, json, """{ "geo_river_carriage": true }""")), 1);
        Assert.Equal(b, on.RiverLink(a));
        Assert.Equal(b, off.RiverLink(a));
        double km = on.Map.CenterDistance(a, b) * on.D.CampaignKmPerPixel;
        Assert.Equal(km, off.CarriageCost(a, b), 9);
        Assert.Equal(km * on.D.GeoCarriageDownstream, on.CarriageCost(a, b), 9);
        Assert.Equal(km * on.D.GeoCarriageUpstream, on.CarriageCost(b, a), 9);
        Assert.Equal(on.Map.CenterDistance(c, d) * on.D.CampaignKmPerPixel, on.CarriageCost(c, d), 9);
        // A river below the navigable class carries nothing.
        var minor = Simulation.NewGame(GameData.Load(With(w.Source, json, """{ "geo_river_carriage": true, "geo_navigable_class": 3 }""")), 1);
        Assert.Equal(-1, minor.RiverLink(a));
        Assert.Equal(km, minor.CarriageCost(a, b), 9);
    }

    [Fact]
    public void HarvestSensitivityFollowsRainAndSeason()
    {
        var (json, a, _, _, _, e, f, _) = HandMade();
        var off = Simulation.NewGame(GameData.Load(With(w.Source, json, """{ "geo_harvest_climate": false }""")), 1);
        var on = Simulation.NewGame(GameData.Load(With(w.Source, json, """{ "geo_harvest_climate": true }""")), 1);
        // Off: the map-row rule, as without a geography file.
        var none = Simulation.NewGame(w.Data, 1);
        Assert.Equal(none.HarvestSensitivity(e), off.HarvestSensitivity(e));
        Assert.Equal(none.HarvestSensitivity(f), off.HarvestSensitivity(f));
        // a: 700 mm (the reference rain), 250 days: ordinary. e: 200 mm (erratic). f: 120-day season (cold risk).
        Assert.InRange(on.HarvestSensitivity(a), 0.95, 1.1);
        Assert.True(on.HarvestSensitivity(e) > 1.3);
        Assert.True(on.HarvestSensitivity(f) > 1.3);
        Assert.Equal(200, on.Rainfall(e));
        Assert.Equal(120, on.GrowingSeasonDays(f));
        var bd = new Breakdown();
        on.HarvestSensitivity(e, bd);
        Assert.Contains(bd.Lines, l => l.Label.StartsWith("Oceanic: erratic rain"));
    }

    [Fact]
    public void BadFilesGiveClearErrors()
    {
        var map = w.Data.Map;
        int land = Enumerable.Range(0, map.Count).First(p => !map.Provinces[p].Sea);
        int far = Enumerable.Range(0, map.Count).First(p => !map.Provinces[p].Sea && p != land && !map.AreNeighbors(land, p));
        string json = $$"""
            { "version": 1, "provinces": {
                "{{land}}": { "climate": "jungle", "river": 2, "river_down": {{far}} },
                "99999": { "climate": "oceanic" } },
              "borders": [ { "a": {{land}}, "b": {{far}}, "river": 2, "crossing": true } ],
              "rivers": [ { "class": 5, "points": [1, 2] } ] }
            """;
        var e = Assert.Throws<DataException>(() => GameData.Load(With(w.Source, Encoding.UTF8.GetBytes(json))));
        string all = string.Join("\n", e.Errors);
        Assert.Contains("unknown climate 'jungle'", all);
        Assert.Contains($"river_down {far} is not a neighbour", all);
        Assert.Contains("key '99999' is not a province id", all);
        Assert.Contains($"border {land}-{far}: the provinces are not neighbours", all);
        Assert.Contains("river line 0: class must be 1..3", all);
        Assert.Contains("map/geography.json", all);

        var typo = Assert.Throws<DataException>(() => GameData.Load(With(w.Source, Encoding.UTF8.GetBytes("""{ "version": 1, "provincez": {} }"""))));
        Assert.Contains("provincez", typo.Message);
    }

    [Fact]
    public void FileForAnotherMapIsIgnored()
    {
        var file = new GeographyFile { Source = new GeoSource { Provinces = "0123456789abcdef" } };
        var data = GameData.Load(With(w.Source, JsonSerializer.SerializeToUtf8Bytes(file, Json.DataWrite)));
        Assert.Null(data.Map.Geography);
        Assert.Contains("another provinces.png", data.Map.GeographyNote);
    }
}
