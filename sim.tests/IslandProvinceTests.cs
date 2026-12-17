using System.Text;
using System.Text.RegularExpressions;
using Sim.Data;
using Sim.Map;

namespace Sim.Tests;

/// <summary>
/// Islands below the grain (worlds/globe/README.md, "Islands below the grain"): an island's province is drawn larger
/// than the island (a footprint that can be seen and clicked) and carries its true area in provinces.json's area_km2.
/// The footprint is for the eye and the hand only: these tests hold that the true area is what the map reports, and
/// that no system reads a province's pixels as its land.
/// </summary>
public class IslandProvinceTests
{
    sealed class MemorySource : IDataSource
    {
        public readonly Dictionary<string, byte[]> Files = new();
        public bool Exists(string path) => Files.ContainsKey(path);
        public byte[] ReadBytes(string path) => Files[path];
        public IReadOnlyList<string> List(string dir, string extension) =>
            Files.Keys.Where(k => k.StartsWith(dir + "/", StringComparison.Ordinal) && k.EndsWith(extension, StringComparison.Ordinal)).OrderBy(k => k, StringComparer.Ordinal).ToList();
        public string Origin(string path) => "memory: " + path;
    }

    /// <summary>A 40 by 20 map of sea (province 0) with a 5 by 5 island (province 1) that says it is 12 km².</summary>
    static MemorySource IslandMap(bool projection, string area = "12")
    {
        const int w = 40, h = 20;
        var px = new byte[w * h * 3];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bool island = x >= 10 && x < 15 && y >= 8 && y < 13;
                int o = (y * w + x) * 3;
                px[o] = island ? (byte)200 : (byte)10; px[o + 1] = 20; px[o + 2] = island ? (byte)30 : (byte)180;
            }
        var src = new MemorySource();
        src.Files["map/provinces.png"] = Png.Encode(w, h, 3, px);
        src.Files["map/provinces.json"] = Encoding.UTF8.GetBytes(
            "[{\"id\": 0, \"name\": \"Sea\", \"color\": \"#0A14B4\", \"sea\": true}," +
            $"{{\"id\": 1, \"name\": \"Islet\", \"color\": \"#C8141E\", \"area_km2\": {area}}}]");
        if (projection)
            src.Files["map/projection.json"] = Encoding.UTF8.GetBytes(
                "{\"projection\": \"miller_cylindrical\", \"radius_km\": 6371.0, \"lon0\": 0, \"seam_lon\": -180, \"wraps\": true, " +
                "\"km_per_pixel\": 3.7, \"y_max_km\": 37.0}");
        return src;
    }

    [Fact]
    public void AnIslandsAreaIsItsTrueAreaNotItsFootprints()
    {
        var errors = new List<string>();
        var map = MapLoader.Load(IslandMap(projection: true), errors);
        Assert.Empty(errors);
        Assert.Equal(25, map.Provinces[1].Area);                        // the footprint: 25 pixels, about 340 km²
        Assert.Equal(12, map.AreaKm2(1), 9);                            // the island: 12 km²
        Assert.Equal(12 / (map.KmPerPixel * map.KmPerPixel), map.AreaUnits(1), 9);
        Assert.True(map.AreaKm2(0) > 1000);                             // the sea keeps its pixels' area
    }

    [Fact]
    public void AreaKm2NeedsAProjectionAndAPositiveValue()
    {
        var errors = new List<string>();
        MapLoader.Load(IslandMap(projection: false), errors);
        Assert.Contains(errors, e => e.Contains("needs a map with a projection"));
        errors.Clear();
        MapLoader.Load(IslandMap(projection: true, area: "0"), errors);
        Assert.Contains(errors, e => e.Contains("must be positive"));
    }

    /// <summary>
    /// Province pixels (ProvinceDef.Area, its bounding box) are read only by the map loader, the generators and the
    /// front end; a system reads AreaKm2 or AreaUnits, which are the island's true area. The allowed readers: the start's
    /// check that a province has pixels at all (GameData), and the disease system's test of sea zones at the map's edge.
    /// </summary>
    [Fact]
    public void NoSystemReadsAProvincesPixelsAsItsLand()
    {
        var root = WorldFixture.FindRoot();
        var allowed = new (string File, string Text)[]
        {
            ("sim/Data/GameData.cs", "p.Area > 0"),
            ("sim/Systems/Disease.cs", "pd.Sea && (pd.MinX <= 0"),
            // A year's sums of a farming system (hectares sown), not a province.
            ("sim/Stats/ProductionCollector.cs", "d.Area > 0"),
        };
        var pixelRead = new Regex(@"\.(Area|MinX|MaxX|MinY|MaxY)\b(?!Km2|Units)", RegexOptions.Compiled);
        var found = new List<string>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "sim"), "*.cs", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
        {
            string rel = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (rel.StartsWith("sim/Map/", StringComparison.Ordinal) || rel.StartsWith("sim/Generation/", StringComparison.Ordinal) ||
                rel.Contains("/obj/") || rel.Contains("/bin/")) continue;
            var lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.TrimStart().StartsWith("//", StringComparison.Ordinal)) continue;
                if (!pixelRead.IsMatch(line)) continue;
                // Other types' members of those names (a person's MaxYoungerHusband is no box).
                if (!Regex.IsMatch(line, @"\b(p|pd|d|def|prov|province|Provinces\[[^\]]+\])\.(Area|MinX|MaxX|MinY|MaxY)\b")) continue;
                if (allowed.Any(a => a.File == rel && line.Contains(a.Text, StringComparison.Ordinal))) continue;
                found.Add($"{rel}:{i + 1}: {line.Trim()}");
            }
        }
        Assert.True(found.Count == 0, "systems reading province pixels as land:\n" + string.Join("\n", found));
    }
}
