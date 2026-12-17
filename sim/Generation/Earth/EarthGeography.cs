using System.Text.Json;
using Sim.Data;
using Sim.Map;

namespace Sim.Generation.Earth;

/// <summary>
/// The earth world's map/geography.json: the same generator as the fictional world's (GeographyGenerator), run on
/// the real heightmap and coastline with true latitude per pixel, and with rain held to the real land cover (Natural
/// Earth I, through map/earth_provinces.json). Rivers come from flow over the real terrain (ETOPO 2022).
/// </summary>
public static class EarthGeography
{
    /// <summary>Typical yearly rain (mm) under each land cover class (water, ice, tundra, boreal, forest, open,
    /// grassland, shrub, desert); open land (fields, pasture) says little about rain and keeps the model's figure.</summary>
    static readonly double[] CoverRain = { 0, 250, 350, 550, 750, double.NaN, 420, 280, 70 };

    /// <summary>
    /// Rain as a geometric blend of the model's figure and what the land cover of the province and its land
    /// neighbours implies (each class weighted by its share; open land counts for the model): rain^open × fixed.
    /// Irrigated valleys in a desert take the desert's rain from their neighbours. Applied to every heightmap cell
    /// too, so desert rivers dry up and only rivers fed from wetter land cross the deserts.
    /// </summary>
    static (double Open, double Fixed) LandCover(int p, List<EarthProvinceInfo> infos, MapData map, Func<int, double>? warmth = null)
    {
        if (p >= infos.Count || map.Provinces[p].Sea) return (-1, 1);
        var share = new double[EarthBase.BiomeCount];
        void Add(int q, double w)
        {
            if (map.Provinces[q].Sea) return;
            var b = infos[q].Biome;
            double land = 1 - b[EarthBase.Water];
            if (land <= 0) return;
            for (int k = 1; k < share.Length; k++) share[k] += w * b[k] / land;
        }
        Add(p, 2);
        foreach (int q in map.Provinces[p].Neighbors) Add(q, 1);
        double tot = share.Sum();
        if (tot <= 0) return (-1, 1);
        double open = 0, log = 0, warm = warmth?.Invoke(p) ?? 1;
        for (int k = 1; k < share.Length; k++)
        {
            if (double.IsNaN(CoverRain[k])) open += share[k] / tot;
            else
            {
                // The land cover's dark green is the taiga's in the north and the rainforest's in the tropics: warm
                // "boreal" land is forest.
                double r = k == EarthBase.Boreal && warm > 1 ? Math.Max(CoverRain[k], CoverRain[EarthBase.Forest] * warm)
                         : CoverRain[k] * (k is EarthBase.Forest or EarthBase.Grassland ? warm : 1);
                log += share[k] / tot * Math.Log(r);
            }
        }
        return (open, Math.Exp(log));
    }

    public static GeoGenResult Build(IDataSource src, int seed, Action<string> log)
    {
        var data = GameData.Load(new EarthPipeline.Without(src, GeographyLoader.FilePath));
        using var projDoc = JsonDocument.Parse(src.ReadText("map/projection.json"), Json.Doc);
        var grid = EarthGrid.FromJson(projDoc.RootElement);
        var infos = EarthMapGenerator.ReadInfos(src.ReadText("map/earth_provinces.json"));
        var cover = Enumerable.Range(0, data.Map.Count).Select(p => LandCover(p, infos, data.Map)).ToArray();
        var d = data.Defines;
        bool globe = data.Map.WrapsX;
        var o = new GeoGenOptions
        {
            Seed = seed,
            KmPerPixel = d.CampaignKmPerPixel,
            LatTop = d.CampaignLatTop,
            LatBottom = d.CampaignLatBottom,
            MaxElevation = EarthMapGenerator.HeightmapMaxElevation,
            LatitudeAt = (x, y) => grid.ToLonLat(x, y).Lat,
            RainAdjust = (p, rain, dry) => cover[p].Open >= 0 ? Math.Pow(Math.Max(20, rain), cover[p].Open) * cover[p].Fixed : rain,
        };
        var heightBytes = src.ReadBytes("map/heightmap.png");
        var height = Png.Decode(heightBytes);
        // Land height in metres at a map pixel, as the generator reads the heightmap.
        double sx = (double)height.Width / data.Map.Width, sy = (double)height.Height / data.Map.Height;
        double HeightAt(int x, int y)
        {
            int hx = Math.Min(height.Width - 1, (int)(x * sx)), hy = Math.Min(height.Height - 1, (int)(y * sy));
            double t = (height.Pixels[(hy * height.Width + hx) * height.Channels] - o.SeaByte) / (255 - o.SeaByte);
            return t <= 0 ? 0 : o.MaxElevation * Math.Pow(Math.Min(1, t), o.ElevationExponent);
        }
        var climate = EarthClimate.Derive(data.Map, grid, infos, d.CampaignKmPerPixel, HeightAt);
        log(climate.Summary);
        if (globe)
        {
            // The cover's rain was read off the western Old World, where forest means some 750 mm at about 10 °C. A
            // forest or a grassland needs more rain where it is warmer (the evaporation it has to outlast): the
            // rainforests of the Congo and Amazon some 1,600-1,800 mm, the savanna some 800, south China's and Japan's
            // forests over 1,000. On the globe forest and grassland take the cover's figure times 1.25 × PET at the
            // province's estimated warmth over PET at 10 °C, never less.
            double Warmth(int p)
            {
                if (p >= infos.Count || data.Map.Provinces[p].Sea || double.IsNaN(climate.Continentality[p])) return 1;
                double t = GeographyGenerator.SeaLevelTemp(infos[p].Lat, climate.Continentality[p]) - o.LapseRate * Math.Max(0, infos[p].Elev) / 1000 + climate.TempAnomaly[p];
                return Math.Max(1, (1.25 * GeographyGenerator.Pet(t) - 190) / 750);
            }
            cover = Enumerable.Range(0, data.Map.Count).Select(p => LandCover(p, infos, data.Map, Warmth)).ToArray();
            // The monsoon's least rain holds over the cover too (its hills' scrub and grass were cleared, not dry),
            // except as far as the province is desert or scrub (the Thar's edge, the Ordos, the Gobi).
            var floor = new double[data.Map.Count];
            for (int p = 0; p < floor.Length && p < infos.Count; p++)
            {
                if (data.Map.Provinces[p].Sea || infos[p].Biome.Length != EarthBase.BiomeCount) continue;
                var b = infos[p].Biome;
                double arid = (b[EarthBase.Desert] + 0.5 * b[EarthBase.Shrub]) / Math.Max(1e-6, 1 - b[EarthBase.Water]);
                floor[p] = climate.RainFloor[p] * Math.Clamp(1 - arid, 0, 1);
            }
            o.RainAdjust = (p, rain, dry) => cover[p].Open >= 0
                ? Math.Max(Math.Pow(Math.Max(20, Math.Max(rain, floor[p])), cover[p].Open) * cover[p].Fixed, floor[p]) : rain;
            o.RangeAdjust = (p, range) => range + climate.RangeAnomaly[p];
        }
        o.SummerShareAdjust = (p, share) => double.IsNaN(climate.SummerShare[p]) ? share : climate.SummerShare[p];
        o.ContinentalityAdjust = (p, cont) => double.IsNaN(climate.Continentality[p]) ? cont : climate.Continentality[p];
        o.TempAdjust = (p, temp) => double.IsNaN(climate.TempAnomaly[p]) ? temp : temp + climate.TempAnomaly[p];
        var res = GeographyGenerator.Generate(data.Map, height, heightBytes, o, log);
        var errors = new List<string>();
        var file = JsonSerializer.Deserialize<GeographyFile>(res.Json, Json.Data)!;
        GeographyLoader.Build(file, data.Map, GeographyLoader.FilePath, errors);
        if (errors.Count > 0) throw new DataException(errors);
        return res;
    }
}
