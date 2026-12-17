using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sim.Generation.Earth;

/// <summary>A sea crossing between two land points (worlds/earth/src/map/straits.json).</summary>
public sealed class StraitDef
{
    public string Name = "";
    public double[] A = Array.Empty<double>(), B = Array.Empty<double>();
    public double[][]? Channel;
}

/// <summary>A point rule: the province at (lat, lon), or every province whose centre is within radius_km, gets a value.</summary>
public sealed class PointRule
{
    public string Name = "";
    public double Lat, Lon;
    public double RadiusKm;
    public string? Goods;
    public string? Terrain;
}

/// <summary>A rough 1330s people-per-km² figure at a point (src/map/density.json).</summary>
public sealed class DensityAnchor
{
    public string Name = "";
    public double Lon, Lat, Density;
}

/// <summary>A desert road kept passable through wastelands (src/map/routes.json).</summary>
public sealed class RouteDef
{
    public string Name = "";
    public double WidthKm = 50;
    public double[][] Points = Array.Empty<double[]>();
}

/// <summary>Hand-written map inputs in worlds/earth/src/map/ (all optional).</summary>
public sealed class EarthMapInputs
{
    public List<StraitDef> Straits = new();
    public List<PointRule> Goods = new();
    public List<PointRule> Terrain = new();
    public List<DensityAnchor> Density = new();
    public List<RouteDef> Routes = new();
    /// <summary>Modern Natural Earth place names to their 1337 form; null drops a place founded later.</summary>
    public Dictionary<string, string?> Names = new();

    static readonly JsonSerializerOptions Opts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        IncludeFields = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    /// <summary>Several input folders layered in order: lists are appended, names later folders win.</summary>
    public static EarthMapInputs Load(IReadOnlyList<string> dirs)
    {
        if (dirs.Count == 1) return Load(dirs[0]);
        var m = new EarthMapInputs();
        foreach (var d in dirs)
        {
            var one = Load(d);
            m.Straits.AddRange(one.Straits); m.Goods.AddRange(one.Goods); m.Terrain.AddRange(one.Terrain);
            m.Density.AddRange(one.Density); m.Routes.AddRange(one.Routes);
            foreach (var (k, v) in one.Names) m.Names[k] = v;
        }
        return m;
    }

    public static EarthMapInputs Load(string mapSrcDir)
    {
        var m = new EarthMapInputs();
        T? Read<T>(string f) where T : class
        {
            var p = Path.Combine(mapSrcDir, f);
            if (!File.Exists(p)) return null;
            try { return JsonSerializer.Deserialize<T>(File.ReadAllText(p), Opts); }
            catch (JsonException e) { throw new InvalidDataException($"{p}: {e.Message}", e); }
        }
        m.Straits = Read<List<StraitDef>>("straits.json") ?? new();
        m.Goods = Read<List<PointRule>>("goods.json") ?? new();
        m.Terrain = Read<List<PointRule>>("terrain.json") ?? new();
        m.Density = Read<List<DensityAnchor>>("density.json") ?? new();
        m.Routes = Read<List<RouteDef>>("routes.json") ?? new();
        m.Names = Read<Dictionary<string, string?>>("names.json") ?? new();
        return m;
    }
}
