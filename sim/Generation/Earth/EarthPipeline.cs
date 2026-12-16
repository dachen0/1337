using System.Text.Json.Nodes;
using System.Text.Json;
using Sim.Data;
using Sim.Map;

namespace Sim.Generation.Earth;

/// <summary>The earthgen section of world.json.</summary>
public sealed class EarthSettings
{
    public int Seed = 1337;
    public int LandProvinces = 5000;
    public int SeaZones = 620;

    public static EarthSettings Read(string worldDir)
    {
        var s = new EarthSettings();
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(worldDir, WorldInfo.FileName)), Json.Doc);
        if (!doc.RootElement.TryGetProperty("earthgen", out var e)) return s;
        if (e.TryGetProperty("seed", out var v)) s.Seed = v.GetInt32();
        if (e.TryGetProperty("land_provinces", out v)) s.LandProvinces = v.GetInt32();
        if (e.TryGetProperty("sea_zones", out v)) s.SeaZones = v.GetInt32();
        return s;
    }
}

/// <summary>Runs the earthgen steps and writes their files into the world folder.</summary>
public static class EarthPipeline
{
    public static void BuildMap(WorldInfo world, string root, string baseDir, EarthMapOptions o, Action<string> log)
    {
        var b = EarthBase.Load(baseDir);
        var gz = Gazetteer.Load(Path.Combine(world.Path, "src"));
        log($"Gazetteer: {gz.Regions.Count} regions, {gz.Polities.Count} polities, {gz.Places.Count} places, {gz.PopRegions.Count} population regions");
        var inputs = EarthMapInputs.Load(Path.Combine(world.Path, "src", "map"));
        var res = EarthMapGenerator.Generate(b, gz, inputs, o, log);
        // Load the new map the way the game does, to place lat/lon at the engine's own label points.
        var mem = new MemoryDataSource(new LayeredDataSource(Path.Combine(root, "data"), null, world));
        foreach (var (path, bytes) in res.Files) mem.Put(path, bytes);
        mem.Put("map/provinces.json", JsonSerializer.SerializeToUtf8Bytes(res.Defs, Json.DataWrite));
        var errors = new List<string>();
        var map = MapLoader.Load(new Without(mem, "map/geography.json"), errors);
        if (errors.Count > 0) throw new DataException(errors);
        EarthMapGenerator.Finish(res, map, b.Grid);
        foreach (var (path, bytes) in res.Files) Write(world.Path, path, bytes, log);
        // A geography file made for the old map would be ignored with a note; remove it so nothing stale is committed.
        var oldGeo = Path.Combine(world.Path, "map", "geography.json");
        if (File.Exists(oldGeo)) { File.Delete(oldGeo); log("  removed stale map/geography.json (rebuild it with the map)"); }
        foreach (var n in res.Notes.Take(40)) log("  note: " + n);
        if (res.Notes.Count > 40) log($"  ... {res.Notes.Count - 40} more notes");
    }

    public static void BuildGeography(WorldInfo world, string root, int seed, Action<string> log)
    {
        var src = new LayeredDataSource(Path.Combine(root, "data"), null, world);
        var res = EarthGeography.Build(src, seed, log);
        Write(world.Path, GeographyLoader.FilePath, res.Json, log);
        log(res.Summary);
    }

    public static void BuildHistory(WorldInfo world, string root, Action<string> log)
    {
        var gz = Gazetteer.Load(Path.Combine(world.Path, "src"));
        var src = new LayeredDataSource(Path.Combine(root, "data"), null, world);
        var patchPath = Path.Combine(world.Path, "src", "diseases.json");
        var patch = File.Exists(patchPath) ? JsonNode.Parse(File.ReadAllText(patchPath), documentOptions: Json.Doc) as JsonObject : null;
        var result = EarthHistory.Assemble(src, gz, world.StartDate.Length > 0 ? world.StartDate : "1337.1.1", log, patch);
        // Generated history replaces the old files completely.
        foreach (var dir in new[] { "history", "common/cultures", "common/religions" })
        {
            var full = Path.Combine(world.Path, dir);
            if (Directory.Exists(full))
                foreach (var f in Directory.GetFiles(full)) File.Delete(f);
        }
        foreach (var (path, bytes) in result.Files) Write(world.Path, path, bytes, log);
        log(result.Summary);
    }

    static void Write(string dir, string path, byte[] bytes, Action<string> log)
    {
        var full = Path.Combine(dir, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, bytes);
        log($"  wrote {path} ({bytes.Length / 1024} KiB)");
    }

    /// <summary>A data source with one file hidden.</summary>
    public sealed class Without : IDataSource
    {
        readonly IDataSource inner;
        readonly string hidden;
        public Without(IDataSource inner, string hidden) { this.inner = inner; this.hidden = hidden; }
        public bool Exists(string path) => path != hidden && inner.Exists(path);
        public byte[] ReadBytes(string path) => path == hidden ? throw new FileNotFoundException(path) : inner.ReadBytes(path);
        public IReadOnlyList<string> List(string dir, string extension) => inner.List(dir, extension).Where(f => f != hidden).ToList();
        public string Origin(string path) => inner.Origin(path);
    }
}
