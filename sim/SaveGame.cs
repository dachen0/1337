using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Save files are the serialised <see cref="GameState"/> plus a small header.</summary>
public static class SaveGame
{
    public sealed class Header
    {
        public string Game = "project1337";
        public int Version = GameState.CurrentVersion;
        public string Date = "";
        public string Player = "";
        public List<string> Mods = new();
    }

    public sealed class SaveFile
    {
        public Header Header = new();
        public GameState State = new();
    }

    public static string Serialize(Simulation sim)
    {
        var file = new SaveFile
        {
            Header = new Header
            {
                Date = sim.Date.ToString(),
                Player = sim.State.PlayerCountry >= 0 ? sim.C(sim.State.PlayerCountry).Name : "Observer",
                Mods = sim.State.Mods.ToList(),
            },
            State = sim.State,
        };
        return JsonSerializer.Serialize(file, Json.Save);
    }

    public static void Save(Simulation sim, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, Serialize(sim));
        File.Move(tmp, path, overwrite: true);
    }

    public static Header ReadHeader(string path)
    {
        using var stream = File.OpenRead(path);
        using var doc = JsonDocument.Parse(stream);
        return doc.RootElement.GetProperty("Header").Deserialize<Header>(Json.Save) ?? new Header();
    }

    /// <summary>Restores a game. Warnings describe mismatches (different mods or map) that may break it.</summary>
    public static Simulation Load(GameData data, string json, out List<string> warnings)
    {
        warnings = new List<string>();
        var file = JsonSerializer.Deserialize<SaveFile>(json, Json.Save) ?? throw new InvalidDataException("Empty save file");
        var st = file.State;
        if (st.Provinces.Length != data.Map.Count)
            throw new InvalidDataException($"Save has {st.Provinces.Length} provinces but the loaded map has {data.Map.Count}; it was made with a different map.");
        if (st.MapHash != data.Map.Hash) warnings.Add("The map bitmap has changed since this game was saved.");
        if (!st.Mods.SequenceEqual(data.ModIds))
            warnings.Add($"Saved with mods [{string.Join(", ", st.Mods)}], now running [{string.Join(", ", data.ModIds)}].");
        Migrate(st);
        return new Simulation(data, st);
    }

    /// <summary>Brings an older save up to the current format.</summary>
    static void Migrate(GameState st)
    {
        if (st.Version < 2)
        {
            // Version 1: every war was between exactly two countries, with no aim and no diplomacy state.
            foreach (var w in st.Wars)
            {
                if (w.Attackers.Count == 0 && w.LegacyAttacker is int a) w.Attackers.Add(a);
                if (w.Defenders.Count == 0 && w.LegacyDefender is int d) w.Defenders.Add(d);
                w.Justified = true;
            }
        }
        foreach (var w in st.Wars) { w.LegacyAttacker = null; w.LegacyDefender = null; }
        st.Version = GameState.CurrentVersion;
    }

    /// <summary>Hash of the complete state, used by determinism tests.</summary>
    public static string StateHash(GameState state)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(state, Json.Save);
        return Convert.ToHexString(SHA256.HashData(bytes))[..16];
    }
}
