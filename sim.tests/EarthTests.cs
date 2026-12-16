using Sim.Data;
using Sim.Generation.Earth;
using Sim.Map;

namespace Sim.Tests;

/// <summary>The earth world (worlds/earth): it loads and runs, its distances are real, and its generator is deterministic.</summary>
public class EarthTests
{
    static GameData LoadEarth()
    {
        var root = WorldFixture.FindRoot();
        return GameData.Load(new LayeredDataSource(Path.Combine(root, "data"), null, WorldInfo.Find(root, "earth")));
    }

    static int Nearest(MapData map, double lat, double lon) =>
        map.Provinces.Where(p => !p.Sea).OrderBy(p => EarthGrid.GreatCircleKm(p.Lon!.Value, p.Lat!.Value, lon, lat)).First().Id;

    [Fact]
    public void EarthWorldLoadsAndRunsAYear()
    {
        var data = LoadEarth();
        Assert.True(data.Map.HasCoordinates);
        Assert.Contains(data.Map.Provinces, p => p.Impassable);
        Assert.InRange(data.Map.Provinces.Count(p => !p.Sea), 4500, 5600);
        var sim = Simulation.NewGame(data, 1);
        for (int i = 0; i < 365; i++) sim.Tick();
        Assert.Equal(365, sim.State.Day - Date.Parse(data.Scenario.StartDate).Days);
        // Nobody marches into a wasteland.
        foreach (var a in sim.State.Armies) Assert.False(data.Map.Provinces[a.Location].Impassable);
    }

    [Fact]
    public void EarthDistancesAndLatitudesAreReal()
    {
        var map = LoadEarth().Map;
        int london = Nearest(map, 51.5, -0.1), paris = Nearest(map, 48.86, 2.35), cairo = Nearest(map, 30.05, 31.25);
        // London to Paris is 344 km and London to Cairo 3,510 km on the sphere; province centres are a few dozen km off.
        Assert.InRange(map.CenterDistance(london, paris) * map.KmPerPixel, 250, 450);
        Assert.InRange(map.CenterDistance(london, cairo) * map.KmPerPixel, 3350, 3700);
        Assert.InRange(map.Provinces[cairo].Lat!.Value, 29, 31.5);
    }

    [Fact]
    public void EarthMapGeneratorIsDeterministic()
    {
        var a = Generate(5);
        var b = Generate(5);
        var c = Generate(6);
        Assert.Equal(a.Files["map/provinces.png"], b.Files["map/provinces.png"]);
        Assert.Equal(a.Defs.Select(d => (d.Name, d.Terrain, d.Goods)), b.Defs.Select(d => (d.Name, d.Terrain, d.Goods)));
        Assert.NotEqual(a.Files["map/provinces.png"], c.Files["map/provinces.png"]);
        Assert.InRange(a.LandCount, 20, 80);
        Assert.Contains(a.Provinces, p => p.Sea);
    }

    /// <summary>A small synthetic continent (10 km a pixel) with a ridge, a river and a desert, and no gazetteer.</summary>
    static EarthMapResult Generate(int seed)
    {
        int w = 320, h = 200, n = w * h;
        var grid = new EarthGrid(10, 30, 50, 10, -1600, -2900, w, h, -20, 40, 10, 70);
        var b = new EarthBase
        {
            W = w, H = h, Grid = grid, GridJson = "{}",
            Land = new byte[n], River = new byte[n], Biome = new byte[n], Elev = new short[n],
            GeoReg = new ushort[n], Marine = new ushort[n], Lakes = new ushort[n],
            Biomes = new[] { "water", "ice", "tundra", "boreal_forest", "forest", "open", "grassland", "shrub", "desert" },
        };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                double dx = (x - 160) / 130.0, dy = (y - 100) / 80.0;
                bool land = dx * dx + dy * dy < 1 || (x - 40) * (x - 40) + (y - 30) * (y - 30) < 60;
                if (!land) { b.Elev[i] = -200; continue; }
                b.Land[i] = 1;
                b.Elev[i] = (short)(100 + 1800 * Math.Exp(-Math.Pow((x - 200) / 6.0, 2)) + 3 * (y % 7));
                b.Biome[i] = (byte)(x > 230 ? EarthBase.Desert : y < 60 ? EarthBase.Forest : EarthBase.Open);
                if (y == 110 && x > 60 && x < 190) b.River[i] = 3;
            }
        var o = new EarthMapOptions { Seed = seed, LandProvinces = 40, SeaZones = 12, MinProvinceKm2 = 1500, MaxProvinceKm2 = 40000, MinWasteKm2 = 30000, WasteProvinceKm2 = 60000 };
        return EarthMapGenerator.Generate(b, new Gazetteer(), new EarthMapInputs(), o);
    }
}
