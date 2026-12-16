using System.Diagnostics;
using System.Globalization;
using Sim;
using Sim.Data;
using Sim.Generation;
using Sim.Map;

/// <summary>
/// <c>geogen</c>: derives map/geography.json (climate, rivers, harbours, relief, passes, town sites) from the existing
/// province map and heightmap. Never touches the map itself. <c>--preview file.png</c> also draws a small picture
/// of the result (climate colours, rivers, passes and harbours) for checking without the game.
/// </summary>
static class GeoGenCommand
{
    public static int Run(Dictionary<string, string> opts, string root, string dataDir)
    {
        var sw = Stopwatch.StartNew();
        var mods = new List<ModInfo>();
        if (opts.TryGetValue("mods", out var modList) && modList.Length > 0)
        {
            var available = ModInfo.Discover(Path.Combine(root, "mods"));
            foreach (var id in modList.Split(',', StringSplitOptions.RemoveEmptyEntries))
                mods.Add(available.FirstOrDefault(m => m.Id == id) ?? throw new DataException(new() { $"Mod '{id}' not found in {Path.Combine(root, "mods")}" }));
        }
        var world = opts.TryGetValue("world", out var wid) && wid.Length > 0 && wid != "default" ? WorldInfo.Find(root, wid) : null;
        var source = new LayeredDataSource(dataDir, mods, world);
        // Load the map and defines without any existing geography file, so a stale or broken one cannot block a rebuild.
        var data = GameData.Load(new WithoutFile(source, GeographyLoader.FilePath), mods.Select(m => m.Id));
        var d = data.Defines;
        var o = new GeoGenOptions
        {
            Seed = Int("seed", 1337),
            KmPerPixel = d.CampaignKmPerPixel,
            LatTop = d.CampaignLatTop,
            LatBottom = d.CampaignLatBottom,
            MinorFlow = Dbl("minor-flow", 20),
            NavigableFlow = Dbl("navigable-flow", 60),
            GreatFlow = Dbl("great-flow", 600),
            RangeMinClimb = Dbl("range-min-climb", 250),
            RangeMinCol = Dbl("range-min-col", 600),
        };
        if (opts.TryGetValue("route-sigma", out var rs)) GeographyGenerator.RouteSigma = double.Parse(rs, CultureInfo.InvariantCulture);
        var heightBytes = source.ReadBytes("map/heightmap.png");
        var height = Png.Decode(heightBytes);
        var result = GeographyGenerator.Generate(data.Map, height, heightBytes, o, Console.WriteLine);
        string outPath = opts.TryGetValue("out", out var op) ? Path.GetFullPath(op) : Path.Combine(world?.Path ?? dataDir, GeographyLoader.FilePath);
        Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
        File.WriteAllBytes(outPath, result.Json);
        Console.WriteLine($"  wrote {outPath} ({result.Json.Length / 1024} KiB) in {sw.Elapsed.TotalSeconds:F1}s");
        Console.WriteLine(result.Summary);

        // Check that the file loads against the map.
        var errors = new List<string>();
        var file = System.Text.Json.JsonSerializer.Deserialize<GeographyFile>(result.Json, Json.Data)!;
        GeographyLoader.Build(file, data.Map, outPath, errors);
        if (errors.Count > 0) throw new DataException(errors);
        Console.WriteLine("Validated against the map.");

        if (opts.TryGetValue("preview", out var preview))
        {
            int scale = Int("preview-scale", 4);
            Preview(data.Map, height, file, scale, preview);
            Console.WriteLine($"  preview {preview}");
        }
        return 0;

        int Int(string key, int def) => opts.TryGetValue(key, out var v) ? int.Parse(v, CultureInfo.InvariantCulture) : def;
        double Dbl(string key, double def) => opts.TryGetValue(key, out var v) ? double.Parse(v, CultureInfo.InvariantCulture) : def;
    }

    /// <summary>A small picture: climate colours with hill shading, rivers by size, passes (red) and good harbours (black).</summary>
    static void Preview(MapData map, PngImage height, GeographyFile file, int scale, string path)
    {
        int w = map.Width / scale, h = map.Height / scale;
        var rgb = new byte[w * h * 3];
        var colors = new uint[map.Count];
        for (int p = 0; p < map.Count; p++)
            colors[p] = file.Provinces.TryGetValue(p.ToString(CultureInfo.InvariantCulture), out var g) && Climates.IndexOf(g.Climate) is int ci and >= 0
                ? Climates.Colors[ci] : 0x808080;
        double hx = (double)height.Width / map.Width, hy = (double)height.Height / map.Height;
        int hc = height.Channels;
        double H(int x, int y) => height.Pixels[(Math.Clamp((int)(y * hy), 0, height.Height - 1) * height.Width + Math.Clamp((int)(x * hx), 0, height.Width - 1)) * hc];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int mx = x * scale, my = y * scale;
                int p = map.Pixels[my * map.Width + mx];
                uint c = colors[p];
                double shade = 1;
                if (!map.Provinces[p].Sea)
                {
                    double dzx = H(mx + scale, my) - H(mx - scale, my), dzy = H(mx, my + scale) - H(mx, my - scale);
                    shade = Math.Clamp(1 + (-dzx - dzy) * 0.02, 0.6, 1.25);
                    // province borders, faint
                    if (x + 1 < w && map.Pixels[my * map.Width + mx + scale] != p || y + 1 < h && map.Pixels[(my + scale) * map.Width + mx] != p) shade *= 0.85;
                }
                int o = (y * w + x) * 3;
                rgb[o] = (byte)Math.Clamp(((c >> 16) & 255) * shade, 0, 255);
                rgb[o + 1] = (byte)Math.Clamp(((c >> 8) & 255) * shade, 0, 255);
                rgb[o + 2] = (byte)Math.Clamp((c & 255) * shade, 0, 255);
            }
        void Dot(double fx, double fy, double r, uint col)
        {
            for (int y = (int)(fy - r); y <= (int)(fy + r); y++)
                for (int x = (int)(fx - r); x <= (int)(fx + r); x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    if ((x - fx) * (x - fx) + (y - fy) * (y - fy) > r * r) continue;
                    int o = (y * w + x) * 3;
                    rgb[o] = (byte)(col >> 16); rgb[o + 1] = (byte)(col >> 8); rgb[o + 2] = (byte)col;
                }
        }
        foreach (var r in file.Rivers.OrderBy(r => r.Class))
        {
            double rad = r.Class switch { 3 => 1.6, 2 => 1.0, _ => 0.5 } * Math.Max(1, 4.0 / scale);
            uint col = r.Class == 1 ? 0x4f7fb0u : 0x1f4f9fu;
            for (int i = 0; i + 3 < r.Points.Length; i += 2)
            {
                double x0 = r.Points[i] / scale, y0 = r.Points[i + 1] / scale, x1 = r.Points[i + 2] / scale, y1 = r.Points[i + 3] / scale;
                int steps = (int)Math.Ceiling(Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) * 2) + 1;
                for (int s = 0; s <= steps; s++)
                {
                    double t = s / (double)steps;
                    Dot(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, rad, col);
                }
            }
        }
        foreach (var b in file.Borders)
            if (b.Pass && b.At != null) Dot(b.At[0] / (double)scale, b.At[1] / (double)scale, Math.Max(1.5, 8.0 / scale), 0xd02020);
        foreach (var (_, g) in file.Provinces)
            if (g.Harbour >= 0.65 && g.HarbourAt != null) Dot(g.HarbourAt[0] / (double)scale, g.HarbourAt[1] / (double)scale, Math.Max(1.2, 6.0 / scale), 0x101010);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllBytes(path, Png.Encode(w, h, 3, rgb));
    }

    /// <summary>A data source that pretends one file does not exist.</summary>
    sealed class WithoutFile : IDataSource
    {
        readonly IDataSource inner;
        readonly string hidden;
        public WithoutFile(IDataSource inner, string hidden) { this.inner = inner; this.hidden = hidden; }
        public bool Exists(string path) => path != hidden && inner.Exists(path);
        public byte[] ReadBytes(string path) => path == hidden ? throw new FileNotFoundException(path) : inner.ReadBytes(path);
        public IReadOnlyList<string> List(string dir, string extension) => inner.List(dir, extension).Where(f => f != hidden).ToList();
        public string Origin(string path) => inner.Origin(path);
    }
}
