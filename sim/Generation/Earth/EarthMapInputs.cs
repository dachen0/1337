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
/// without the gazetteer folder). Gazetteer places within radius_km of a point, or of the region, join it. An island
/// near a shore ("near_shore": Tenochtitlan in Lake Texcoco) also takes the places that stand in the water within
/// radius_km of its points, which the shore would otherwise take, and keeps its points' own pixels even where they
/// touch the shore.
/// </summary>
public sealed class IslandDef
{
    public string Name = "";
    public double Lat, Lon;
    public double Km2;
    public bool Inhabited = true;
    public string? Region;
    public double RadiusKm = 60;
    public bool NearShore;
    /// <summary>More [lon, lat] points of the group (each drawn as a disc).</summary>
    public double[][]? Points;
    public string Source = "";
}

/// <summary>
/// The sea data of 1337 (worlds/globe/src/map/seas.json; docs/design/known_world.md §9.4): monthly winds of the
/// monsoon seas, currents where the belts' rule is wrong, sea ice by month, named basins and the oceans' seed points,
/// and the shelter of the ports. Boxes are [west, east, south, north]; the first box a zone's centre falls in wins.
/// </summary>
public sealed class SeaInputs
{
    public sealed class Monsoon { public string Name = ""; public double[] Box = Array.Empty<double>(); public double?[][] Months = Array.Empty<double?[]>(); public string Source = ""; }
    public sealed class Current { public string Name = ""; public double[] Box = Array.Empty<double>(); public double[] Jan = Array.Empty<double>(), Jul = Array.Empty<double>(); public string Source = ""; }
    public sealed class IceField { public string Name = ""; public double[] Box = Array.Empty<double>(); public double[] Months = Array.Empty<double>(); }
    public sealed class Basin { public string Name = ""; public double[] Box = Array.Empty<double>(); }
    public sealed class Ocean { public string Name = ""; public double Lat, Lon; }
    public sealed class Harbour { public string Name = ""; public double Lat, Lon; public int Quality; public string Source = ""; }
    public List<Monsoon> Monsoons = new();
    public List<Current> Currents = new();
    public List<IceField> Ice = new();
    public string IceSource = "";
    public List<Basin> Basins = new();
    public List<Ocean> Oceans = new();
    public string BasinSource = "";
    public List<Harbour> Harbours = new();

    /// <summary>Whether a point lies in a box [west, east, south, north].</summary>
    public static bool In(double[] box, double lat, double lon) => box.Length == 4 && lon >= box[0] && lon <= box[1] && lat >= box[2] && lat <= box[3];

    /// <summary>The input's mistakes: boxes of four numbers, twelve months, wind and current pairs, ports of quality 1-3.</summary>
    public List<string> Check()
    {
        var bad = new List<string>();
        foreach (var m in Monsoons)
        {
            if (m.Box.Length != 4) bad.Add($"monsoon {m.Name}: box needs [west, east, south, north]");
            if (m.Months.Length != 12 || m.Months.Any(x => x.Length != 2 || x[1] is not double s || s < 0 || s > 1)) bad.Add($"monsoon {m.Name}: months need twelve [from or null, strength 0-1]");
        }
        foreach (var c in Currents)
            if (c.Box.Length != 4 || c.Jan.Length != 2 || c.Jul.Length != 2) bad.Add($"current {c.Name}: needs a box and jan, jul [to, knots]");
        foreach (var i in Ice)
            if (i.Box.Length != 4 || i.Months.Length != 12 || i.Months.Any(v => v < 0 || v > 1)) bad.Add($"ice {i.Name}: needs a box and twelve months 0-1");
        foreach (var b in Basins) if (b.Box.Length != 4) bad.Add($"basin {b.Name}: box needs [west, east, south, north]");
        foreach (var h in Harbours) if (h.Quality is < 1 or > 3) bad.Add($"harbour {h.Name}: quality {h.Quality} (1-3)");
        return bad;
    }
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

    /// <summary>A gazetteer folder's islands_1337.json (the same records as src/map/islands.json: an island or group
    /// with its position and true area; the region may be given without the folder), or none.</summary>
    /// <summary>The sea data of src/map/seas.json (EarthSeaClimate), or null where the file is missing.</summary>
    public static SeaInputs? LoadSeas(string path)
    {
        if (!File.Exists(path)) return null;
        try { return JsonSerializer.Deserialize<SeaInputs>(File.ReadAllText(path), Opts); }
        catch (JsonException e) { throw new InvalidDataException($"{path}: {e.Message}", e); }
    }

    public static List<IslandDef> LoadIslands(string path)
    {
        if (!File.Exists(path)) return new();
        try { return JsonSerializer.Deserialize<List<IslandDef>>(File.ReadAllText(path), Opts) ?? new(); }
        catch (JsonException e) { throw new InvalidDataException($"{path}: {e.Message}", e); }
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
