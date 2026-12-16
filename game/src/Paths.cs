using System.Text.Json;
using Godot;

namespace Game;

/// <summary>
/// Where content, mods and saves live. Content is plain files next to the game (not packed),
/// so players can mod it: data/ and mods/ beside the executable in an exported build,
/// or the repository root when running from the editor.
/// </summary>
public static class Paths
{
    public static string Root = "";
    public static string DataDir => System.IO.Path.Combine(Root, "data");
    public static string ModsDir => System.IO.Path.Combine(Root, "mods");
    /// <summary>Other worlds (worlds/&lt;id&gt;/, e.g. earth), chosen with --world=&lt;id&gt;.</summary>
    public static string WorldsDir => System.IO.Path.Combine(Root, "worlds");
    public static string SavesDir => ProjectSettings.GlobalizePath("user://saves");
    static string SettingsFile => ProjectSettings.GlobalizePath("user://settings.json");

    public static void Init(Dictionary<string, string> args)
    {
        if (args.TryGetValue("root", out var r)) { Root = System.IO.Path.GetFullPath(r); return; }
        var exeDir = System.IO.Path.GetDirectoryName(OS.GetExecutablePath()) ?? "";
        if (!OS.HasFeature("editor") && Directory.Exists(System.IO.Path.Combine(exeDir, "data"))) { Root = exeDir; return; }
        Root = System.IO.Path.GetFullPath(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"), ".."));
    }

    public sealed class SettingsData
    {
        public List<string> Mods { get; set; } = new();
    }

    public static SettingsData LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsFile))
                return JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(SettingsFile)) ?? new SettingsData();
        }
        catch (Exception e) { GD.PushWarning($"Ignoring unreadable settings: {e.Message}"); }
        return new SettingsData();
    }

    public static void SaveSettings(SettingsData s)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SettingsFile)!);
        File.WriteAllText(SettingsFile, JsonSerializer.Serialize(s));
    }
}
