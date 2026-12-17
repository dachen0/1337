using System.Text.Json;
using Godot;
using Sim.Data;
using Sim.Map;

namespace Game;

/// <summary>
/// The new-game screen's side of <see cref="Main"/>: which world is played (the fictional one in data/, or one
/// under worlds/ such as earth: chosen with --world, in the menu, or by loading a save made on it) and choosing a
/// country from the menu's list.
/// </summary>
public partial class Main
{
    /// <summary>Id of the world <see cref="LoadData"/> loads; null for the fictional world.</summary>
    string? worldId;

    /// <summary>Name and description of the fictional default world, which has no world.json.</summary>
    public const string FictionalName = "Fictional";
    public const string FictionalDescription =
        "The game's own invented world: a generated continent with its own peoples, faiths and realms.";

    /// <summary>The worlds to choose from: the fictional one (null) first, then those under worlds/ in folder order.</summary>
    public static List<WorldInfo?> Worlds()
    {
        var list = new List<WorldInfo?> { null };
        list.AddRange(WorldInfo.Discover(Paths.WorldsDir));
        return list;
    }

    public static string WorldName(WorldInfo? w) => w?.Name ?? FictionalName;

    /// <summary>Loads another world and starts a new game on it, in the menu. Stays on the current world if it fails.</summary>
    public void SetWorld(string? id)
    {
        if (id == worldId) return;
        var previous = worldId;
        worldId = id;
        bool ok = LoadData();
        if (!ok)
        {
            worldId = previous;
            if (!LoadData()) return;
        }
        StartNewGame();
        if (ok) Hud.Toast($"World: {WorldName(World)}");
    }

    /// <summary>Picks a country in the new-game menu (-1: none) and, when asked, moves the map to show it.</summary>
    public void MenuChoose(int country, bool showOnMap)
    {
        MenuCountry = country;
        Map.SetHighlight(country >= 0 ? Sim.ProvincesOf(country) : Array.Empty<int>());
        Hud.MarkDirty();
        if (country >= 0 && showOnMap) ShowCountry(country);
    }

    /// <summary>Centres the map on a country's territory, zoomed to fit it, in the part of the screen the menu leaves.</summary>
    void ShowCountry(int country)
    {
        float leftInset = Camera.LeftInset;
        var provs = Sim.ProvincesOf(country);
        if (provs.Count == 0) return;
        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
        foreach (int p in provs)
        {
            var pd = Sim.Map.Provinces[p];
            x0 = Math.Min(x0, pd.MinX); y0 = Math.Min(y0, pd.MinY);
            x1 = Math.Max(x1, pd.MaxX); y1 = Math.Max(y1, pd.MaxY);
        }
        var vs = GetViewport().GetVisibleRect().Size;
        float freeW = Math.Max(200, vs.X - leftInset), freeH = vs.Y;
        // Fill under half the free view, so the neighbours show too; a small realm no closer than where province
        // names start to show.
        float z = Math.Min(freeW / (x1 - x0 + 1), freeH / (y1 - y0 + 1)) * 0.45f;
        z = Math.Clamp(z, Camera.MinZoom, 1.0f);
        var centre = new Vector2((x0 + x1) / 2f, (y0 + y1) / 2f);
        Camera.FocusOn(centre - new Vector2(leftInset / 2 / z, 0), z);
    }

    // ------------------------------------------------------------------ the world of a save

    /// <summary>
    /// The world a save belongs to: the header names it (null id: the fictional world); saves made before headers
    /// carried the world are matched by their map's hash. <paramref name="known"/> is false when the named world is
    /// not installed, or no installed world matches an older save; <paramref name="name"/> is what to show.
    /// </summary>
    public string? WorldOfSave(string path, global::Sim.SaveGame.Header header, out bool known, out string name)
    {
        if (header.World is { Length: > 0 } id)
        {
            string? wid = id == global::Sim.SaveGame.DefaultWorld ? null : id;
            var w = Worlds().FirstOrDefault(x => x?.Id == wid);
            known = wid == null || w != null;
            name = known ? WorldName(w) : $"world '{id}', not installed";
            return wid;
        }
        var found = WorldOfSave(path, header.Mods, out known);
        name = known ? WorldName(Worlds().FirstOrDefault(x => x?.Id == found)) : "unknown world";
        return found;
    }

    // Hash of map/provinces.png per world and mod list (key "world|mods"), worked out once per session.
    readonly Dictionary<string, string> worldMapHashes = new();

    /// <summary>
    /// The world a save was made on (null: the fictional one), or <paramref name="found"/> false when none matches.
    /// Saves do not name their world, and need not: the state records the hash of the province bitmap it was played
    /// on (GameState.MapHash), and each world has its own bitmap. Compared with the save's mods applied, since a mod
    /// may bring its own map. Earth saves made before the menu offered worlds are recognised the same way.
    /// </summary>
    public string? WorldOfSave(string path, IReadOnlyList<string> mods, out bool found)
    {
        found = false;
        var hash = ReadMapHash(path);
        if (string.IsNullOrEmpty(hash)) return worldId;
        var modInfos = mods.Select(id => AvailableMods.FirstOrDefault(m => m.Id == id)).OfType<ModInfo>().ToList();
        // The current world first: the common case costs one lookup.
        var candidates = Worlds().OrderBy(w => w?.Id == worldId ? 0 : 1);
        foreach (var w in candidates)
        {
            string key = $"{w?.Id}|{string.Join(",", mods)}";
            if (!worldMapHashes.TryGetValue(key, out var h))
            {
                try
                {
                    var src = new LayeredDataSource(Paths.DataDir, modInfos, w);
                    // Content hash and, for saves made before the hash was taken from the picture, the file's.
                    h = "";
                    if (src.Exists("map/provinces.png"))
                    {
                        var (content, file) = MapLoader.Hashes(src.ReadBytes("map/provinces.png"));
                        h = content + "|" + file;
                    }
                }
                catch (Exception e) { GD.PushWarning($"Cannot read the map of world {WorldName(w)}: {e.Message}"); h = ""; }
                worldMapHashes[key] = h;
            }
            if (h.Length > 0 && h.Split('|').Contains(hash)) { found = true; return w?.Id; }
        }
        return worldId;
    }

    /// <summary>
    /// GameState.MapHash of a save, read from the start of the file: the header and the first few fields of the
    /// state come before the provinces, so this reads a few kilobytes, not the whole save.
    /// </summary>
    static string? ReadMapHash(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var buffer = new byte[64 * 1024];
            int len = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
            var reader = new Utf8JsonReader(buffer.AsSpan(0, len), isFinalBlock: len < buffer.Length, default);
            bool inState = false;
            while (reader.Read())
            {
                if (reader.TokenType != JsonTokenType.PropertyName) continue;
                if (reader.CurrentDepth == 1) inState = reader.ValueTextEquals("State");
                else if (inState && reader.CurrentDepth == 2)
                {
                    if (reader.ValueTextEquals("MapHash")) return reader.Read() && reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
                    if (reader.ValueTextEquals("Provinces")) return null; // past where it is written
                }
            }
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { }
        return null;
    }
}
