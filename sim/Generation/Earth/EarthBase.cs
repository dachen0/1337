using System.Text.Json;

namespace Sim.Generation.Earth;

/// <summary>A place from Natural Earth's populated places (modern towns: names and positions only, as a fallback).</summary>
public sealed class NePlace
{
    public string Name = "";
    public double Lat, Lon, X, Y;
    public long Pop;
    public int Rank;
    public string Country = "";
}

/// <summary>The layers tools/earthgen/prepare.py writes into the geodata cache (see its docstring).</summary>
public sealed class EarthBase
{
    public int W, H;
    public EarthGrid Grid = null!;
    /// <summary>The grid exactly as prepare.py wrote it (copied to map/projection.json).</summary>
    public string GridJson = "";
    public byte[] Land = Array.Empty<byte>(), River = Array.Empty<byte>(), Biome = Array.Empty<byte>();
    public short[] Elev = Array.Empty<short>();
    public ushort[] GeoReg = Array.Empty<ushort>(), Marine = Array.Empty<ushort>(), Lakes = Array.Empty<ushort>();
    public List<(string Name, string Class, int Area)> Regions = new(), Seas = new(), LakeNames = new();
    public List<NePlace> Places = new();
    public string[] Biomes = Array.Empty<string>();

    public const int Water = 0, Ice = 1, Tundra = 2, Boreal = 3, Forest = 4, Open = 5, Grassland = 6, Shrub = 7, Desert = 8, BiomeCount = 9;

    public static EarthBase Load(string dir)
    {
        var b = new EarthBase();
        using var meta = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "meta.json")));
        var r = meta.RootElement;
        b.Grid = EarthGrid.FromJson(r.GetProperty("grid"));
        b.GridJson = JsonSerializer.Serialize(r.GetProperty("grid"), new JsonSerializerOptions { WriteIndented = true });
        b.W = b.Grid.Width; b.H = b.Grid.Height;
        b.Biomes = r.GetProperty("biomes").EnumerateArray().Select(e => e.GetString()!).ToArray();
        string[] expect = { "water", "ice", "tundra", "boreal_forest", "forest", "open", "grassland", "shrub", "desert" };
        if (!b.Biomes.SequenceEqual(expect)) throw new InvalidDataException("meta.json: unexpected biome list; rerun prepare.py");
        List<(string, string, int)> Names(string key) => r.TryGetProperty(key, out var a)
            ? a.EnumerateArray().Select(e => (e.GetProperty("name").GetString() ?? "",
                e.TryGetProperty("class", out var c) ? c.GetString() ?? "" : "", e.GetProperty("area_px").GetInt32())).ToList()
            : new List<(string, string, int)>();
        b.Regions = Names("regions"); b.Seas = Names("seas"); b.LakeNames = Names("lakes");
        int n = b.W * b.H;
        b.Land = ReadBytes(dir, "land.u8", n);
        b.River = ReadBytes(dir, "river.u8", n);
        b.Biome = ReadBytes(dir, "biome.u8", n);
        b.Elev = ReadI16(dir, "elev.i16", n);
        b.GeoReg = ReadU16(dir, "georeg.u16", n);
        b.Marine = ReadU16(dir, "marine.u16", n);
        b.Lakes = File.Exists(Path.Combine(dir, "lakes.u16")) ? ReadU16(dir, "lakes.u16", n) : new ushort[n];
        using var pl = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "places.json")));
        foreach (var e in pl.RootElement.EnumerateArray())
            b.Places.Add(new NePlace
            {
                Name = e.GetProperty("name").GetString() ?? "", Lat = e.GetProperty("lat").GetDouble(), Lon = e.GetProperty("lon").GetDouble(),
                X = e.GetProperty("x").GetDouble(), Y = e.GetProperty("y").GetDouble(), Pop = e.GetProperty("pop").GetInt64(),
                Rank = e.GetProperty("rank").GetInt32(), Country = e.GetProperty("country").GetString() ?? "",
            });
        return b;
    }

    static byte[] ReadBytes(string dir, string f, int n)
    {
        var a = File.ReadAllBytes(Path.Combine(dir, f));
        if (a.Length != n) throw new InvalidDataException($"{f}: {a.Length} bytes, expected {n}");
        return a;
    }

    static short[] ReadI16(string dir, string f, int n)
    {
        var raw = ReadBytes(dir, f, n * 2);
        var a = new short[n];
        Buffer.BlockCopy(raw, 0, a, 0, raw.Length);
        if (!BitConverter.IsLittleEndian) throw new PlatformNotSupportedException();
        return a;
    }

    static ushort[] ReadU16(string dir, string f, int n)
    {
        var raw = ReadBytes(dir, f, n * 2);
        var a = new ushort[n];
        Buffer.BlockCopy(raw, 0, a, 0, raw.Length);
        return a;
    }
}
