using System.Text.Json;

namespace Sim.Data;

/// <summary>
/// A world: worlds/&lt;id&gt;/world.json plus its own map/, history/ and any common/ folders, loaded over the shared
/// rules in data/common. The folders listed in "replaces" hide the base game's folders of the same name (a world
/// brings its own map and history, not additions to the fictional ones); everything else layers like a mod, so a
/// world can add terrain types or override single defines (map scale, latitudes) with its own files.
/// No world (null) means the fictional world in data/.
/// </summary>
public sealed class WorldInfo
{
    public string Id = "";
    public string Name = "";
    public string Description = "";
    public string Path = "";
    public string StartDate = "";
    public List<string> Replaces = new();

    public const string FileName = "world.json";

    /// <summary>All worlds under a worlds/ folder, by folder name. Broken descriptors are skipped with a note in the description.</summary>
    public static List<WorldInfo> Discover(string worldsDir)
    {
        var list = new List<WorldInfo>();
        if (!Directory.Exists(worldsDir)) return list;
        foreach (var dir in Directory.GetDirectories(worldsDir).OrderBy(d => d, StringComparer.Ordinal))
        {
            if (!File.Exists(System.IO.Path.Combine(dir, FileName))) continue;
            try { list.Add(Load(dir)); }
            catch (DataException e) { list.Add(new WorldInfo { Id = System.IO.Path.GetFileName(dir), Name = System.IO.Path.GetFileName(dir), Path = dir, Description = e.Message }); }
        }
        return list;
    }

    public static WorldInfo Load(string dir)
    {
        var file = System.IO.Path.Combine(dir, FileName);
        var w = new WorldInfo { Id = System.IO.Path.GetFileName(System.IO.Path.TrimEndingDirectorySeparator(dir)), Path = dir };
        w.Name = w.Id;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(file), Json.Doc);
            var r = doc.RootElement;
            if (r.TryGetProperty("name", out var n)) w.Name = n.GetString() ?? w.Id;
            if (r.TryGetProperty("description", out var d)) w.Description = d.GetString() ?? "";
            if (r.TryGetProperty("start_date", out var s)) w.StartDate = s.GetString() ?? "";
            if (r.TryGetProperty("replaces", out var rep))
                foreach (var e in rep.EnumerateArray())
                {
                    var p = (e.GetString() ?? "").Trim('/');
                    if (p.Length == 0 || p.Contains("..")) throw new DataException(new() { $"{file}: bad folder '{p}' in replaces" });
                    w.Replaces.Add(p);
                }
        }
        catch (Exception e) when (e is JsonException or IOException or InvalidOperationException)
        {
            throw new DataException(new() { $"{file}: {e.Message}" });
        }
        return w;
    }

    /// <summary>The world with this id under root/worlds, or a DataException listing the worlds there are.</summary>
    public static WorldInfo Find(string root, string id)
    {
        var dir = System.IO.Path.Combine(root, "worlds", id);
        if (File.Exists(System.IO.Path.Combine(dir, FileName))) return Load(dir);
        var known = Discover(System.IO.Path.Combine(root, "worlds")).Select(x => x.Id);
        throw new DataException(new() { $"World '{id}' not found in {System.IO.Path.Combine(root, "worlds")} (known: {string.Join(", ", known)})" });
    }
}
