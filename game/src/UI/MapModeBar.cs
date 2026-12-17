using Godot;

namespace Game;

/// <summary>
/// The map-mode bar, bottom right: one row of groups (<see cref="MapGroups"/>: Political, Land, People, Economy, War,
/// Realm, then any group a mode names). A click on a group shows its last mode; hovering a group opens its flyout,
/// a column of its modes, each with its tip. F1 to F6 pick a group, and pressing it again cycles through its modes.
/// A mode's picker (the trade good) is made by the HUD and shows itself while its mode is on.
/// </summary>
public partial class MapModeBar : PanelContainer
{
    readonly List<string> groups = new();
    readonly Dictionary<string, List<MapModeSpec>> modesOf = new();
    readonly Dictionary<string, MapModeSpec> lastOf = new();
    readonly Dictionary<string, Button> groupButtons = new();
    PanelContainer flyout = null!;
    VBoxContainer flyoutList = null!;
    string flyoutGroup = "";
    double flyoutIdle;
    MapModeSpec? shown;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.KeepSize, 8);
        GrowHorizontal = GrowDirection.Begin;
        GrowVertical = GrowDirection.Begin;
        foreach (var m in UiRegistry.I.MapModes)
        {
            if (!modesOf.TryGetValue(m.Group, out var list)) modesOf[m.Group] = list = new List<MapModeSpec>();
            list.Add(m);
        }
        groups.AddRange(MapGroups.Order.Where(modesOf.ContainsKey));
        groups.AddRange(modesOf.Keys.Where(g => !MapGroups.Order.Contains(g)).OrderBy(g => modesOf[g][0].Order));
        var row = Ui.Row(4, Ui.Text("Map", 13, Ui.Dim));
        for (int i = 0; i < groups.Count; i++)
        {
            string g = groups[i];
            lastOf[g] = modesOf[g][0];
            var b = Ui.Btn(g, () => Pick(g), "");
            b.ToggleMode = true;
            b.AddThemeFontSizeOverride("font_size", 13);
            b.MouseEntered += () => OpenFlyout(g);
            groupButtons[g] = b;
            row.AddChild(b);
        }
        AddChild(row);

        flyout = new PanelContainer { Visible = false, TopLevel = true };
        flyoutList = Ui.Column(2);
        flyout.AddChild(flyoutList);
        AddChild(flyout);

        foreach (var a in OS.GetCmdlineUserArgs())
            if (a.StartsWith("--flyout=")) pendingFlyout = a["--flyout=".Length..];
    }

    string? pendingFlyout;

    /// <summary>The group's modes, in order.</summary>
    public IReadOnlyList<MapModeSpec> ModesOf(string group) => modesOf.TryGetValue(group, out var l) ? l : Array.Empty<MapModeSpec>();

    /// <summary>F1 to F6: the group's last mode, or its next mode if the group is on already. False for other keys.</summary>
    public bool HandleKey(Key k)
    {
        int i = (int)(k - Key.F1);
        if (i < 0 || i >= Math.Min(groups.Count, 12)) return false;
        string g = groups[i];
        var cur = Main.I.Map.ModeSpec;
        if (cur.Group == g)
        {
            var list = modesOf[g];
            Main.I.SetMapMode(list[(list.IndexOf(cur) + 1) % list.Count].Id);
        }
        else Main.I.SetMapMode(lastOf[g].Id);
        return true;
    }

    void Pick(string g)
    {
        Main.I.SetMapMode(lastOf[g].Id);
        OpenFlyout(g);
    }

    void OpenFlyout(string g)
    {
        flyoutIdle = 0;
        if (modesOf[g].Count < 2) { flyout.Visible = false; return; }
        if (flyout.Visible && flyoutGroup == g) return;
        flyoutGroup = g;
        Ui.Clear(flyoutList);
        foreach (var m in modesOf[g])
        {
            string id = m.Id;
            var b = Ui.Btn(m.Label, () => { Main.I.SetMapMode(id); Refresh(); }, m.Tip);
            b.ToggleMode = true;
            b.SetPressedNoSignal(Main.I.Map.ModeSpec == m);
            b.Alignment = HorizontalAlignment.Left;
            b.AddThemeFontSizeOverride("font_size", 13);
            flyoutList.AddChild(b);
        }
        flyout.Visible = true;
        flyout.ResetSize();
        Callable.From(PlaceFlyout).CallDeferred();
    }

    void PlaceFlyout()
    {
        if (!flyout.Visible || !groupButtons.TryGetValue(flyoutGroup, out var b)) return;
        var r = b.GetGlobalRect();
        var size = flyout.GetCombinedMinimumSize();
        float x = Math.Min(r.Position.X, GetViewportRect().Size.X - size.X - 8);
        flyout.Position = new Vector2(x, r.Position.Y - size.Y - 6);
    }

    public override void _Process(double delta)
    {
        if (pendingFlyout != null && Main.I.Sim != null && !Main.I.InMenu)
        {
            var g = groups.FirstOrDefault(x => x.Equals(pendingFlyout, StringComparison.OrdinalIgnoreCase));
            pendingFlyout = null;
            if (g != null) { OpenFlyout(g); flyoutIdle = -1e9; } // stays open for the screenshot
        }
        if (!flyout.Visible) return;
        // Closes a moment after the mouse leaves both the group's button and the flyout.
        var mouse = GetViewport().GetMousePosition();
        bool over = flyout.GetGlobalRect().Grow(6).HasPoint(mouse) || (groupButtons.TryGetValue(flyoutGroup, out var b) && b.GetGlobalRect().HasPoint(mouse));
        flyoutIdle = over ? Math.Min(flyoutIdle, 0) : flyoutIdle + delta;
        if (flyoutIdle > 0.35) flyout.Visible = false;
    }

    public void Refresh()
    {
        var cur = Main.I.Map.ModeSpec;
        if (cur != shown)
        {
            shown = cur;
            lastOf[cur.Group] = cur;
        }
        foreach (var (g, b) in groupButtons)
        {
            bool on = cur.Group == g;
            b.SetPressedNoSignal(on);
            var mode = lastOf[g];
            b.Text = on && cur.Label != g ? $"{g}: {cur.Label}" : g;
            b.TooltipText = $"{g} maps: {string.Join(", ", modesOf[g].Select(m => m.Label))}.\n" +
                            $"Click or F{groups.IndexOf(g) + 1} for {mode.Label}; F{groups.IndexOf(g) + 1} again for the next. Hover to choose." +
                            (mode.Tip.Length > 0 ? $"\n\n{mode.Label}: {mode.Tip}" : "");
        }
        if (flyout.Visible)
            foreach (var child in flyoutList.GetChildren())
                if (child is Button fb) fb.SetPressedNoSignal(fb.Text == cur.Label);
    }
}
