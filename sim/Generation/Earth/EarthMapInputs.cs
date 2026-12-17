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

/// <summary>
/// An island or group the globe draws although it is below the map's grain (src/map/islands.json; earthgen map with
/// island_provinces): its name, a point (and more points for a group whose islands lie apart), its true land area in
/// km² with a source, whether anyone lived there in 1337, and the population region it belongs to (by id, with or
/// without the gazetteer folder). Gazetteer places within radius_km of a point, or of the region, join it.
/// </summary>
public sealed class IslandDef
{
    public string Name = "";
    public double Lat, Lon;
    public double Km2;
    public bool Inhabited = true;
    public string? Region;
    public double RadiusKm = 60;
    /// <summary>More [lon, lat] points of the group (each drawn as a disc).</summary>
    public double[][]? Points;
    public string Source = "";
}

/// <summary>A desert road kept passable through wastelands (src/map/routes.json).</summary>
public sealed class RouteDef
{
    public string Name = "";
    public double WidthKm = 50;
    public double[][] Points = Array.Empty<double[]>();
}

/// <summary>Hand-written map inputs in worlds/earth/src/map/ (all optional).</summary>
/// <summary>
/// A zone of crops and animals for 1337 (src/map/crops.json, the whole globe): where it applies (a box in degrees,
/// optionally an elevation band), the staple and the animals kept, and the goods the terrain rules may not pick there
/// (no horses, cattle, wheat or iron in the Americas). Later zones override earlier ones where they overlap.
/// </summary>
public sealed class CropZone
{
    public string Name = "";
    /// <summary>[west, east, south, north] in degrees; west greater than east crosses the antimeridian.</summary>
    public double[] Box = Array.Empty<double>();
    public double? MinElev, MaxElev;
    public string? Staple;
    public string[] Animals = Array.Empty<string>();
    /// <summary>Goods the terrain rules may not pick in the zone (the next choice by weight is taken).</summary>
    public string[] Absent = Array.Empty<string>();
    public string Source = "";

    public bool Contains(double lon, double lat, double elev)
    {
        if (Box.Length != 4 || lat < Box[2] || lat > Box[3]) return false;
        bool inLon = Box[0] <= Box[1] ? lon >= Box[0] && lon <= Box[1] : lon >= Box[0] || lon <= Box[1];
        return inLon && (MinElev == null || elev >= MinElev) && (MaxElev == null || elev <= MaxElev);
    }
}

public sealed class EarthMapInputs
{
    public List<StraitDef> Straits = new();
    public List<PointRule> Goods = new();
    public List<PointRule> Terrain = new();
    public List<DensityAnchor> Density = new();
    public List<RouteDef> Routes = new();
    /// <summary>Crop and animal zones (whole globe; none on the stage-1 map, whose rules assume the Old World's).</summary>
    public List<CropZone> Crops = new();
    /// <summary>Islands below the grain the globe draws (src/map/islands.json).</summary>
    public List<IslandDef> Islands = new();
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
            m.Density.AddRange(one.Density); m.Routes.AddRange(one.Routes); m.Crops.AddRange(one.Crops); m.Islands.AddRange(one.Islands);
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
        m.Crops = Read<List<CropZone>>("crops.json") ?? new();
        m.Islands = Read<List<IslandDef>>("islands.json") ?? new();
        m.Names = Read<Dictionary<string, string?>>("names.json") ?? new();
        return m;
    }
}
