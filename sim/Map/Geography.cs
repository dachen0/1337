using System.Text.Json;
using System.Text.Json.Serialization;
using Sim.Data;

namespace Sim.Map;

// Geography layers (docs/design/geography.md): climate, rivers, harbours, relief, passes and town sites, read from the
// optional map/geography.json and laid over the provinces. Nothing here changes the province map. When the file is
// absent MapData.Geography is null and every helper returns a neutral value.

/// <summary>The whole map/geography.json file. Written by the <c>geogen</c> command; mods may replace it.</summary>
public sealed class GeographyFile
{
    public int Version = 1;
    /// <summary>What the file was generated from. When <c>provinces</c> is set and does not match the loaded
    /// provinces.png the file is ignored (a mod that redraws the map without new geography gets none).</summary>
    public GeoSource? Source;
    /// <summary>By province id (as a string key). Provinces may be left out; they then have no geography.</summary>
    public Dictionary<string, ProvinceGeo> Provinces = new();
    /// <summary>Borders between two neighbouring provinces that a river or a mountain range runs along or across.</summary>
    public List<BorderGeo> Borders = new();
    /// <summary>River lines for drawing, in map pixels.</summary>
    public List<RiverLine> Rivers = new();
}

public sealed class GeoSource
{
    public int Seed;
    /// <summary>Hash of map/provinces.png the file was made for: MapData.Hash (its content), or in older files
    /// MapData.FileHash (the file's bytes).</summary>
    public string Provinces = "";
    /// <summary>Hash of map/heightmap.png.</summary>
    public string Heightmap = "";
}

/// <summary>Geography of one province. Fields left out of the file keep the defaults below.</summary>
public sealed class ProvinceGeo
{
    // --- climate (at the province's settled height: the lower part of its land, where the fields are) ---
    /// <summary>Degrees north (negative: south), from the map row as in the campaign season tables.</summary>
    public double Lat;
    /// <summary>Annual mean temperature, °C.</summary>
    public double Temp;
    /// <summary>Warmest minus coldest monthly mean, °C (large inland and far from the equator).</summary>
    public double TempRange;
    /// <summary>Rainfall, mm a year.</summary>
    public double Rain;
    /// <summary>Share of the year's rain that falls in the warm half of the year (0.2: dry summers, 0.8: monsoon).</summary>
    public double SummerRain = 0.5;
    /// <summary>Growing season: days a year with a mean temperature above 5 °C.</summary>
    public int Season;
    /// <summary>Climate class id, one of <see cref="Climates.Ids"/>.</summary>
    public string Climate = "";

    // --- relief (metres; roughness is the mean slope in metres per km) ---
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Elev;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ElevMax;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public double Rough;

    // --- rivers ---
    /// <summary>Largest river in the province: 0 none, 1 minor (fordable), 2 navigable, 3 great river.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int River;
    /// <summary>Mean flow of that river where it leaves the province, m³/s.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public double RiverFlow;
    /// <summary>Province the largest river flows into next: a land neighbour, or the sea zone at its mouth.</summary>
    public int? RiverDown;
    /// <summary>A navigable river reaches the sea here (not always the largest river, which may flow on).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Mouth;
    /// <summary>Two navigable rivers meet here.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Confluence;

    // --- coast ---
    /// <summary>Harbour quality 0..1 of the best anchorage on the coast (sheltered bays and river mouths score high).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public double Harbour;
    /// <summary>Sea zone the best harbour opens on.</summary>
    public int? HarbourSea;
    /// <summary>Map pixel [x, y] of the best harbour.</summary>
    public int[]? HarbourAt;
    /// <summary>Adjacent sea zones.</summary>
    public int[]? Seas;

    // --- town sites ---
    /// <summary>How well the province suits a town, 0..1 (river mouths, confluences, crossings, harbours, fertile lowland).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public double Town;
    /// <summary>Map pixel [x, y] of the best town site.</summary>
    public int[]? TownAt;
    /// <summary>Why: any of mouth, harbour, confluence, river, crossing, pass, fertile.</summary>
    public string[]? TownWhy;
}

/// <summary>A border between two neighbouring provinces with a river or a mountain range on it.</summary>
public sealed class BorderGeo
{
    public int A, B;
    /// <summary>Largest river on this border: 0 none, 1..3 as <see cref="ProvinceGeo.River"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int River;
    /// <summary>The river runs along the border, so going from one province to the other means crossing it.
    /// False when the river only flows from one into the other.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Crossing;
    /// <summary>Metres to climb above the higher of the two valley floors to cross (a ridge between highlands).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Climb;
    /// <summary>Height of the lowest point of the border (the col), metres.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Col;
    /// <summary>This border is the low saddle across a range: the way over.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Pass;
    /// <summary>Map pixel [x, y] of the col (passes).</summary>
    public int[]? At;
}

/// <summary>A stretch of river between two junctions, for drawing.</summary>
public sealed class RiverLine
{
    /// <summary>1 minor, 2 navigable, 3 great river.</summary>
    public int Class;
    /// <summary>Mean flow at the upstream and downstream end, m³/s.</summary>
    public double Flow, FlowEnd;
    /// <summary>Sea zone the line ends in, if it reaches the sea.</summary>
    public int? Mouth;
    /// <summary>x0, y0, x1, y1, ... in map pixels, from upstream to downstream.</summary>
    public double[] Points = Array.Empty<double>();
}

/// <summary>Climate classes (a simplified Köppen scheme; docs/research/geography.md).</summary>
public static class Climates
{
    public static readonly string[] Ids =
        { "tropical", "savanna", "desert", "steppe", "mediterranean", "subtropical", "oceanic", "continental", "subarctic", "tundra", "sea" };

    public static readonly string[] Names =
        { "Tropical rainforest", "Savanna", "Desert", "Steppe", "Mediterranean", "Humid subtropical", "Oceanic", "Continental", "Subarctic", "Tundra", "Sea" };

    public static readonly uint[] Colors =
        { 0x1f7a3d, 0x9fbf4a, 0xe8cf8a, 0xcdb56a, 0xd9a24a, 0x6db35a, 0x5fa88f, 0x6f8fbf, 0x5d6aa8, 0xb9c6cf, 0x5b7f99 };

    public static int IndexOf(string id) => Array.IndexOf(Ids, id);
}

/// <summary>Geography at run time, indexed by province.</summary>
public sealed class GeographyData
{
    public readonly GeographyFile File;
    /// <summary>Per province id; null where the file has no entry.</summary>
    public readonly ProvinceGeo?[] Provinces;
    /// <summary>Climate class index per province (-1 unknown).</summary>
    public readonly int[] ClimateIndex;
    readonly Dictionary<long, BorderGeo> borders = new();

    public GeographyData(GeographyFile file, int count)
    {
        File = file;
        Provinces = new ProvinceGeo?[count];
        ClimateIndex = new int[count];
        Array.Fill(ClimateIndex, -1);
    }

    internal void SetBorder(BorderGeo b) => borders[Key(b.A, b.B)] = b;

    public static long Key(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;

    public ProvinceGeo? Of(int p) => p >= 0 && p < Provinces.Length ? Provinces[p] : null;

    /// <summary>River or range data of the border between two provinces, or null.</summary>
    public BorderGeo? Border(int a, int b) => borders.TryGetValue(Key(a, b), out var g) ? g : null;

    public IEnumerable<BorderGeo> Borders => File.Borders;
    public IReadOnlyList<RiverLine> Rivers => File.Rivers;
}

/// <summary>Reads and checks map/geography.json. Called by <see cref="MapLoader"/> once the province map is loaded.</summary>
public static class GeographyLoader
{
    public const string FilePath = "map/geography.json";

    public static void Load(IDataSource src, MapData map, List<string> errors)
    {
        map.Geography = null;
        map.GeographyNote = null;
        if (!src.Exists(FilePath)) return;
        string origin = src.Origin(FilePath);
        GeographyFile? file;
        try { file = JsonSerializer.Deserialize<GeographyFile>(src.ReadText(FilePath), Json.Data); }
        catch (JsonException e) { errors.Add($"{origin}: {e.Message}"); return; }
        if (file == null) { errors.Add($"{origin}: empty file"); return; }
        if (file.Version != 1) { errors.Add($"{origin}: unsupported version {file.Version} (expected 1)"); return; }
        if (file.Source != null && file.Source.Provinces.Length > 0 && map.Hash.Length > 0 && file.Source.Provinces != map.Hash
            && file.Source.Provinces != map.FileHash)
        {
            // Made for another province map (e.g. a mod redrew provinces.png but did not ship new geography): do not use it.
            map.GeographyNote = $"{origin} was made for another provinces.png (hash {file.Source.Provinces}, loaded {map.Hash}); geography is off. Run geogen to rebuild it.";
            return;
        }
        var geo = Build(file, map, origin, errors);
        if (geo != null) map.Geography = geo;
    }

    /// <summary>Validates a parsed file against the map and builds the run-time tables; adds every problem found to errors.</summary>
    public static GeographyData? Build(GeographyFile file, MapData map, string origin, List<string> errors)
    {
        int n = map.Count, before = errors.Count;
        var geo = new GeographyData(file, n);
        void Err(string what) { if (errors.Count - before < 200) errors.Add($"{origin}: {what}"); }
        bool Finite(double v) => double.IsFinite(v);
        bool IsProv(int id) => id >= 0 && id < n;
        bool InMap(int[]? xy) => xy == null || (xy.Length == 2 && xy[0] >= 0 && xy[1] >= 0 && xy[0] < map.Width && xy[1] < map.Height);

        foreach (var (key, g) in file.Provinces)
        {
            if (!int.TryParse(key, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int p) || !IsProv(p))
            {
                Err($"provinces: key '{key}' is not a province id (0..{n - 1})");
                continue;
            }
            if (g == null) { Err($"province {p}: null entry"); continue; }
            var pd = map.Provinces[p];
            string who = $"province {p} ({pd.Name})";
            geo.Provinces[p] = g;
            int ci = Climates.IndexOf(g.Climate);
            if (ci < 0) Err($"{who}: unknown climate '{g.Climate}'. Known: {string.Join(", ", Climates.Ids)}");
            geo.ClimateIndex[p] = ci;
            if (!Finite(g.Lat) || g.Lat < -90 || g.Lat > 90) Err($"{who}: lat must be between -90 and 90");
            if (!Finite(g.Temp) || g.Temp < -60 || g.Temp > 50) Err($"{who}: temp must be between -60 and 50 °C");
            if (!Finite(g.TempRange) || g.TempRange < 0 || g.TempRange > 80) Err($"{who}: temp_range must be between 0 and 80 °C");
            if (!Finite(g.Rain) || g.Rain < 0 || g.Rain > 15000) Err($"{who}: rain must be between 0 and 15000 mm");
            if (!Finite(g.SummerRain) || g.SummerRain < 0 || g.SummerRain > 1) Err($"{who}: summer_rain must be between 0 and 1");
            if (g.Season < 0 || g.Season > 366) Err($"{who}: season must be 0..366 days");
            if (!Finite(g.Rough) || g.Rough < 0) Err($"{who}: rough must be zero or more");
            if (g.River < 0 || g.River > 3) Err($"{who}: river must be 0..3");
            if (!Finite(g.RiverFlow) || g.RiverFlow < 0) Err($"{who}: river_flow must be zero or more");
            if (!Finite(g.Harbour) || g.Harbour < 0 || g.Harbour > 1) Err($"{who}: harbour must be between 0 and 1");
            if (!Finite(g.Town) || g.Town < 0 || g.Town > 1) Err($"{who}: town must be between 0 and 1");
            if (!InMap(g.HarbourAt)) Err($"{who}: harbour_at must be [x, y] inside the map");
            if (!InMap(g.TownAt)) Err($"{who}: town_at must be [x, y] inside the map");
            if (pd.Sea && (g.River > 0 || g.Harbour > 0 || g.RiverDown != null))
                Err($"{who}: is a sea zone and cannot have a river or a harbour");
            if (g.RiverDown is int down)
            {
                if (!IsProv(down) || !map.AreNeighbors(p, down)) Err($"{who}: river_down {down} is not a neighbour");
                if (g.River == 0) Err($"{who}: river_down is set but river is 0");
            }
            if (g.Harbour > 0 && !pd.Coastal) Err($"{who}: has a harbour but is not coastal");
            if (g.HarbourSea is int hs && (!IsProv(hs) || !map.Provinces[hs].Sea || !map.AreNeighbors(p, hs)))
                Err($"{who}: harbour_sea {hs} is not an adjacent sea zone");
            if (g.Seas != null)
                foreach (int s in g.Seas)
                    if (!IsProv(s) || !map.Provinces[s].Sea || !map.AreNeighbors(p, s)) Err($"{who}: seas lists {s}, which is not an adjacent sea zone");
            if (g.TownWhy != null)
                foreach (var w in g.TownWhy)
                    if (Array.IndexOf(TownReasons, w) < 0) Err($"{who}: unknown town_why '{w}'. Known: {string.Join(", ", TownReasons)}");
        }

        foreach (var b in file.Borders)
        {
            string who = $"border {b.A}-{b.B}";
            if (!IsProv(b.A) || !IsProv(b.B) || b.A == b.B || !map.AreNeighbors(b.A, b.B)) { Err($"{who}: the provinces are not neighbours"); continue; }
            if (map.Provinces[b.A].Sea || map.Provinces[b.B].Sea) { Err($"{who}: borders must be between land provinces"); continue; }
            if (b.River < 0 || b.River > 3) Err($"{who}: river must be 0..3");
            if (b.Crossing && b.River == 0) Err($"{who}: crossing needs a river");
            if (b.Climb < 0) Err($"{who}: climb must be zero or more");
            if (!InMap(b.At)) Err($"{who}: at must be [x, y] inside the map");
            if (geo.Border(b.A, b.B) != null) Err($"{who}: listed twice");
            geo.SetBorder(b);
        }

        for (int i = 0; i < file.Rivers.Count; i++)
        {
            var r = file.Rivers[i];
            string who = $"river line {i}";
            if (r.Class < 1 || r.Class > 3) Err($"{who}: class must be 1..3");
            if (!Finite(r.Flow) || !Finite(r.FlowEnd) || r.Flow < 0 || r.FlowEnd < 0) Err($"{who}: flows must be zero or more");
            if (r.Points.Length < 4 || r.Points.Length % 2 != 0) Err($"{who}: points must hold at least two x, y pairs");
            for (int k = 0; k + 1 < r.Points.Length; k += 2)
                if (!Finite(r.Points[k]) || !Finite(r.Points[k + 1]) || r.Points[k] < 0 || r.Points[k + 1] < 0 || r.Points[k] > map.Width || r.Points[k + 1] > map.Height)
                {
                    Err($"{who}: point {k / 2} is outside the map");
                    break;
                }
            if (r.Mouth is int m && (!IsProv(m) || !map.Provinces[m].Sea)) Err($"{who}: mouth {m} is not a sea zone");
        }

        // River links must run downhill to the sea: no loops.
        var state = new byte[n];
        for (int p = 0; p < n; p++)
        {
            int cur = p, steps = 0;
            while (cur >= 0 && state[cur] == 0 && steps++ < n)
            {
                state[cur] = 1;
                cur = geo.Provinces[cur]?.RiverDown is int d && IsProv(d) && !map.Provinces[d].Sea ? d : -1;
            }
            if (cur >= 0 && state[cur] == 1) Err($"province {cur}: river_down links form a loop");
            cur = p;
            while (cur >= 0 && state[cur] == 1)
            {
                state[cur] = 2;
                cur = geo.Provinces[cur]?.RiverDown is int d && IsProv(d) && !map.Provinces[d].Sea ? d : -1;
            }
        }
        return errors.Count > before ? null : geo;
    }

    public static readonly string[] TownReasons = { "mouth", "harbour", "confluence", "river", "crossing", "pass", "fertile" };
}
