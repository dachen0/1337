using System.Text;
using System.Text.Json;

namespace Sim.Data;

/// <summary>
/// Read-only view of the game's content files, addressed by relative paths such as
/// "common/buildings/00_buildings.json".
/// </summary>
public interface IDataSource
{
    bool Exists(string path);
    byte[] ReadBytes(string path);
    string ReadText(string path) => Encoding.UTF8.GetString(ReadBytes(path));

    /// <summary>All files with the extension in a directory, merged over all layers, sorted by file name.</summary>
    IReadOnlyList<string> List(string dir, string extension);

    /// <summary>Human-readable origin of a file (for error messages), e.g. "mod example_mod: common/x.json".</summary>
    string Origin(string path);
}

/// <summary>
/// Base game data plus mods layered on top. A mod file with the same relative path as a base file
/// replaces it; new files are added. Directory listings are merged and sorted by file name, so
/// "10_mymod.json" loads after "00_base.json" and can override entries by id.
/// </summary>
public sealed class LayeredDataSource : IDataSource
{
    readonly List<(string Name, string Root, string[] Hidden)> layers = new();

    /// <param name="world">Optional world (worlds/&lt;id&gt;/) layered over the base: the base folders it replaces are
    /// hidden, everything else in it adds to or overrides the base like a mod. Mods go on top of the world.</param>
    /// <summary>Id of the world layered over the base (worlds/&lt;id&gt;/); null for the fictional default.</summary>
    public string? WorldId { get; }

    public LayeredDataSource(string baseDir, IEnumerable<ModInfo>? mods = null, WorldInfo? world = null)
    {
        WorldId = world?.Id;
        var hidden = world?.Replaces.Select(d => d.Trim('/') + "/").ToArray() ?? Array.Empty<string>();
        layers.Add(("base", baseDir, hidden));
        if (world != null) layers.Add(("world " + world.Id, world.Path, Array.Empty<string>()));
        if (mods != null)
            foreach (var m in mods) layers.Add(("mod " + m.Id, m.Path, Array.Empty<string>()));
    }

    public IReadOnlyList<string> LayerNames => layers.Select(l => l.Name).ToList();

    static bool HiddenIn(string[] hidden, string path)
    {
        foreach (var h in hidden)
            if (path.StartsWith(h, StringComparison.Ordinal) || path + "/" == h) return true;
        return false;
    }

    string? Resolve(string path)
    {
        for (int i = layers.Count - 1; i >= 0; i--)
        {
            if (HiddenIn(layers[i].Hidden, path)) continue;
            var full = Path.Combine(layers[i].Root, path);
            if (File.Exists(full)) return full;
        }
        return null;
    }

    public bool Exists(string path) => Resolve(path) != null;

    public byte[] ReadBytes(string path) =>
        File.ReadAllBytes(Resolve(path) ?? throw new FileNotFoundException($"Data file not found: {path}"));

    public IReadOnlyList<string> List(string dir, string extension)
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var (_, root, hidden) in layers)
        {
            if (HiddenIn(hidden, dir.TrimEnd('/') + "/")) continue;
            var full = Path.Combine(root, dir);
            if (!Directory.Exists(full)) continue;
            foreach (var f in Directory.GetFiles(full, "*" + extension))
                names.Add(Path.GetFileName(f));
        }
        return names.Select(n => dir.TrimEnd('/') + "/" + n).ToList();
    }

    public string Origin(string path)
    {
        for (int i = layers.Count - 1; i >= 0; i--)
            if (!HiddenIn(layers[i].Hidden, path) && File.Exists(Path.Combine(layers[i].Root, path))) return $"{layers[i].Name}: {path}";
        return path;
    }
}

/// <summary>In-memory data source, used by tests and by the world generator.</summary>
public sealed class MemoryDataSource : IDataSource
{
    public readonly Dictionary<string, byte[]> Files = new();
    readonly IDataSource? fallback;

    public MemoryDataSource(IDataSource? fallback = null) { this.fallback = fallback; }

    public void Put(string path, string text) => Files[path] = Encoding.UTF8.GetBytes(text);
    public void Put(string path, byte[] bytes) => Files[path] = bytes;

    public bool Exists(string path) => Files.ContainsKey(path) || (fallback?.Exists(path) ?? false);

    public byte[] ReadBytes(string path) =>
        Files.TryGetValue(path, out var b) ? b
        : fallback?.ReadBytes(path) ?? throw new FileNotFoundException($"Data file not found: {path}");

    public IReadOnlyList<string> List(string dir, string extension)
    {
        var prefix = dir.TrimEnd('/') + "/";
        var names = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var k in Files.Keys)
            if (k.StartsWith(prefix) && k.EndsWith(extension) && k.IndexOf('/', prefix.Length) < 0)
                names.Add(k[prefix.Length..]);
        if (fallback != null)
            foreach (var f in fallback.List(dir, extension)) names.Add(f[prefix.Length..]);
        return names.Select(n => prefix + n).ToList();
    }

    public string Origin(string path) => Files.ContainsKey(path) ? "memory: " + path : fallback?.Origin(path) ?? path;
}

/// <summary>A mod folder: mods/&lt;id&gt;/mod.json plus any content files mirroring data/.</summary>
public sealed class ModInfo
{
    public string Id = "";
    public string Name = "";
    public string Version = "";
    public string Description = "";
    public string Path = "";

    public static List<ModInfo> Discover(string modsDir)
    {
        var list = new List<ModInfo>();
        if (!Directory.Exists(modsDir)) return list;
        foreach (var dir in Directory.GetDirectories(modsDir).OrderBy(d => d, StringComparer.Ordinal))
        {
            var descriptor = System.IO.Path.Combine(dir, "mod.json");
            if (!File.Exists(descriptor)) continue;
            var info = new ModInfo { Id = System.IO.Path.GetFileName(dir), Path = dir };
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(descriptor), Json.Doc);
                var r = doc.RootElement;
                info.Name = r.TryGetProperty("name", out var n) ? n.GetString() ?? info.Id : info.Id;
                info.Version = r.TryGetProperty("version", out var v) ? v.GetString() ?? "" : "";
                info.Description = r.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "";
            }
            catch (JsonException e)
            {
                info.Name = info.Id;
                info.Description = "Broken mod.json: " + e.Message;
            }
            list.Add(info);
        }
        return list;
    }
}
