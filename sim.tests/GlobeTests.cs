using Sim.Data;
using Sim.Generation.Earth;
using Sim.Map;

namespace Sim.Tests;

/// <summary>
/// A test that runs only when P1337_SLOW=1 is set (the whole globe's year and determinism runs, about a minute each):
/// <c>P1337_SLOW=1 dotnet test sim.tests --filter FullyQualifiedName~GlobeTests</c>.
/// </summary>
public sealed class SlowFactAttribute : FactAttribute
{
    public SlowFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("P1337_SLOW") != "1") Skip = "slow: set P1337_SLOW=1 to run";
    }
}

/// <summary>The whole globe (worlds/globe, docs/design/earth.md "Frame"): it wraps at the seam, its distances and
/// areas are true, its seasons turn by hemisphere, and the accessors keep the regional maps as they were.</summary>
public class GlobeTests
{
    static GameData? globe;
    static readonly object Gate = new();

    static GameData LoadGlobe()
    {
        lock (Gate)
        {
            if (globe != null) return globe;
            var root = WorldFixture.FindRoot();
            return globe = GameData.Load(new LayeredDataSource(Path.Combine(root, "data"), null, WorldInfo.Find(root, "globe")));
        }
    }

    static GameData LoadWorld(string id)
    {
        var root = WorldFixture.FindRoot();
        return GameData.Load(new LayeredDataSource(Path.Combine(root, "data"), null, WorldInfo.Find(root, id)));
    }

    static int Nearest(MapData map, double lat, double lon, bool sea = false, Func<ProvinceDef, bool>? where = null) =>
        map.Provinces.Where(p => p.Sea == sea && (where?.Invoke(p) ?? true)).OrderBy(p => MapData.GreatCircleKm(p.Lat!.Value, p.Lon!.Value, lat, lon)).First().Id;

    [Fact]
    public void GlobeLoadsWrapsAndHasTrueCoordinates()
    {
        var map = LoadGlobe().Map;
        Assert.True(map.WrapsX);
        Assert.True(map.HasCoordinates);
        Assert.Equal(-169.2, map.SeamLon, 6);
        Assert.NotNull(map.TrueAreaKm2);
        Assert.InRange(map.Provinces.Count(p => !p.Sea), 9000, 22000);
        // Every row's first and last columns touch: where they hold different provinces, those are neighbours.
        for (int y = 0; y < map.Height; y += 7)
        {
            int a = map.Pixels[y * map.Width], b = map.Pixels[y * map.Width + map.Width - 1];
            if (a != b) Assert.True(map.AreNeighbors(a, b), $"row {y}: {a} and {b} across the seam");
        }
    }

    [Fact]
    public void BeringStraitIsCrossedAtTheSeam()
    {
        var map = LoadGlobe().Map;
        // In the strait (65.8 N) the first column (just east of 169.2 W, the American side) and the last (just west of
        // it, the Asian side) hold two sea zones, and they are neighbours; the land either side of the seam (Chukotka
        // at the map's east edge, Alaska at its west edge) is a short great circle apart.
        var ew = map.RowKmEW!;
        double eq = ew.Max();
        int yEq = Array.IndexOf(ew, eq);
        int y = Enumerable.Range(0, yEq).OrderBy(r => Math.Abs(Math.Acos(Math.Min(1, ew[r] / eq)) * 180 / Math.PI - 65.8)).First();
        int west = map.Pixels[y * map.Width], east = map.Pixels[y * map.Width + map.Width - 1];
        Assert.True(map.Provinces[west].Sea && map.Provinces[east].Sea, $"row {y}: {map.Provinces[west].Name}, {map.Provinces[east].Name}");
        Assert.NotEqual(west, east);
        Assert.True(map.AreNeighbors(west, east));
        // Each on its own side of the seam: the Diomedes and King Island, a province of their own since the islands
        // below the grain, are the land nearest both.
        int uelen = Nearest(map, 66.16, -169.8, where: p => p.CenterX > map.Width / 2),
            wales = Nearest(map, 65.61, -168.09, where: p => p.CenterX < map.Width / 2);
        Assert.InRange(map.CenterDistance(uelen, wales) * map.KmPerPixel, 40, 400);
        Assert.True(map.Provinces[uelen].CenterX > map.Width / 2 && map.Provinces[wales].CenterX < map.Width / 2);
    }

    [Fact]
    public void GlobeDistancesAreGreatCircles()
    {
        var map = LoadGlobe().Map;
        double Km(double la1, double lo1, double la2, double lo2) => map.CenterDistance(Nearest(map, la1, lo1), Nearest(map, la2, lo2)) * map.KmPerPixel;
        // London-Beijing 8,140 km; Lima-Cusco 580 km; Anadyr-Nome across the seam 820 km (Chukotka's provinces are
        // large: the nearest provinces' points are farther apart); Quito-Singapore 19,800 km.
        Assert.InRange(Km(51.5, -0.1, 39.9, 116.4), 7900, 8400);
        Assert.InRange(Km(-12.05, -77.04, -13.53, -71.97), 450, 700);
        Assert.InRange(Km(64.73, 177.5, 64.5, -165.4), 600, 1200);
        Assert.InRange(Km(-0.2, -78.5, 1.35, 103.8), 19300, 20100);
        Assert.Equal(MapData.GreatCircleKm(0, 179.5, 0, -179.5), MapData.GreatCircleKm(0, -179.5, 0, 179.5), 9);
        Assert.InRange(MapData.GreatCircleKm(0, 179.5, 0, -179.5), 110, 112);
    }

    [Fact]
    public void GlobeAreasAreTrueAndBordersCrossTheSeam()
    {
        var map = LoadGlobe().Map;
        double land = Enumerable.Range(0, map.Count).Where(p => !map.Provinces[p].Sea).Sum(map.AreaKm2);
        // The land between 57 S and 84 N, lakes apart: about 134 million km² (149 million less Antarctica's 14).
        Assert.InRange(land, 1.20e8, 1.42e8);
        // Pixels shrink towards the poles: a pixel at 70 N holds a fifth of one on the equator (cos 70° × cos 56°).
        // Rows from the top: the first as wide as cos 70° of the equator's row is 70 N.
        int y70 = Enumerable.Range(0, map.Height).First(y => map.RowKmEW![y] >= map.RowKmEW.Max() * Math.Cos(70 * Math.PI / 180));
        Assert.InRange(map.RowKm2![y70] / map.RowKm2.Max(), 0.15, 0.25);
        var border = map.NeighborBorderKm();
        int a = map.Pixels[1100 * map.Width], b = map.Pixels[1100 * map.Width + map.Width - 1];
        if (a != b) Assert.True(border[a][Array.IndexOf(map.Provinces[a].Neighbors, b)] > 0);
    }

    [Fact]
    public void AccessorsKeepTheRegionalMapsAsTheyWere()
    {
        foreach (var id in new[] { "earth" })
        {
            var map = LoadWorld(id).Map;
            Assert.False(map.WrapsX);
            Assert.Null(map.TrueAreaKm2);
            for (int p = 0; p < map.Count; p += 37)
            {
                Assert.Equal(map.Provinces[p].Area * (map.KmPerPixel * map.KmPerPixel), map.AreaKm2(p));
                Assert.Equal((double)map.Provinces[p].Area, map.AreaUnits(p));
                Assert.Equal((map.Provinces[p].CenterX + 0.5) * 1.6, map.EastKm(p, 1.6));
                Assert.Equal(map.ProvinceAt(map.Provinces[p].CenterX, map.Provinces[p].CenterY), map.ProvinceAtWrapped(map.Provinces[p].CenterX + 0.3, map.Provinces[p].CenterY + 0.7));
            }
            Assert.Equal(-1, map.ProvinceAtWrapped(-0.5, 10));
            Assert.Equal(-1, map.ProvinceAtWrapped(map.Width + 0.5, 10));
        }
    }

    [Fact]
    public void SeasonsTurnByHemisphere()
    {
        var data = LoadWorld("earth");
        var sim = Simulation.NewGame(data, 1);
        int day = sim.State.Day; // 1 January
        int paris = Nearest(data.Map, 48.86, 2.35), aden = Nearest(data.Map, 12.8, 45.0);
        var s = sim.SeasonAt(paris, day);
        Assert.Equal((1, false, false, false), (s.Month, s.South, s.Tropics, s.Wet));
        Assert.True(sim.SeasonAt(aden, day).Tropics);
        // The regional maps lie north of the equator: the season month is the calendar month everywhere on them.
        for (int p = 0; p < data.Map.Count; p += 11) Assert.Equal(new Date(day + 200).Month, sim.SeasonAt(p, day + 200).Month);
    }

    [SlowFact]
    public void GlobeSeasonsAndYearRunAreDeterministic()
    {
        var data = LoadGlobe();
        var a = Simulation.NewGame(data, 1337);
        var b = Simulation.NewGame(data, 1337);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        int day = a.State.Day;
        int baires = Nearest(data.Map, -34.6, -58.4), mumbai = Nearest(data.Map, 19.08, 72.88), kinshasa = Nearest(data.Map, -4.3, 15.3);
        var ba = a.SeasonAt(baires, day);
        Assert.True(ba.South);
        Assert.Equal(7, ba.Month);
        Assert.True(a.SeasonAt(kinshasa, day).Tropics);
        // Mumbai: the monsoon from June to September (harvest of the rains in October).
        Assert.True(a.SeasonAt(mumbai, Date.Of(1337, 7, 15).Days).Wet);
        Assert.False(a.SeasonAt(mumbai, Date.Of(1337, 2, 15).Days).Wet);
        for (int i = 0; i < 365; i++) { a.Tick(); b.Tick(); }
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        foreach (var army in a.State.Armies) Assert.False(data.Map.Provinces[army.Location].Impassable);
    }

    /// <summary>
    /// The globe saved in the middle of a month and loaded goes on exactly as the game it was saved from: every index and
    /// cache the simulation keeps between days (rulers and regents by country, the living by country and house, armies by
    /// owner, the sea flows by port, the borders' and wars' matrices) is rebuilt from the state alone.
    /// </summary>
    [SlowFact]
    public void GlobeSaveAndLoadContinuesIdentically()
    {
        var data = LoadGlobe();
        var a = Simulation.NewGame(data, 1337);
        for (int i = 0; i < 200; i++) a.Tick();
        var b = SaveGame.Load(data, SaveGame.Serialize(a), out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        for (int i = 0; i < 200; i++) { a.Tick(); b.Tick(); }
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
    }
}
