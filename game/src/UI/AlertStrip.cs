using Godot;
using Sim;

namespace Game;

/// <summary>
/// The strip under the top bar: the player's alerts from every registered <see cref="AlertSource"/>, each a short
/// label coloured by severity, its tooltip saying why, a click opening what answers it (<see cref="Alert.Jump"/>), a
/// right-click putting it aside until it changes. Order 0 sources (the inbox) come first, then urgent before warning
/// before notice. What does not fit goes in a "more" menu. Collected when a day passes or after a command.
/// </summary>
public partial class AlertStrip : PanelContainer
{
    const int MaxShown = 7;
    HBoxContainer row = null!;
    MenuButton more = null!;
    readonly List<Alert> shown = new();
    readonly List<Alert> overflow = new();
    /// <summary>Keys put aside with a right-click, with the text they had (a changed text shows again).</summary>
    readonly Dictionary<string, string> dismissed = new();
    int collectedDay = -1, collectedPlayer = -2;
    string builtFor = "";
    bool force;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        row = Ui.Row(4);
        more = new MenuButton { Text = "more", Flat = false, FocusMode = FocusModeEnum.None, Visible = false };
        more.AddThemeFontSizeOverride("font_size", 13);
        more.GetPopup().IdPressed += id => { if (id >= 0 && id < overflow.Count) Follow(overflow[(int)id]); };
        AddChild(Ui.Row(4, row, more));
        Visible = false;
    }

    /// <summary>Collects again at the next refresh (after a command).</summary>
    public void Invalidate() => force = true;

    public void Refresh()
    {
        var main = Main.I;
        var sim = main.Sim;
        int pc = main.Player;
        if (main.InMenu || pc < 0) { Visible = false; return; }
        if (!force && sim.State.Day == collectedDay && pc == collectedPlayer) return;
        force = false;
        collectedDay = sim.State.Day;
        collectedPlayer = pc;
        var all = new List<(Alert A, AlertSource S, int I)>();
        int i = 0;
        foreach (var src in UiRegistry.I.AlertSources)
        {
            try
            {
                foreach (var a in src.Collect(sim, pc)) all.Add((a, src, i++));
            }
            catch (Exception e) { GD.PushError($"Alert source {src.Id} failed: {e.Message}"); }
        }
        var list = all
            .Where(x => !(x.A.Key.Length > 0 && dismissed.TryGetValue(x.A.Key, out var t) && t == x.A.Text))
            .GroupBy(x => x.A.Key.Length > 0 ? x.A.Key : x.A.Text).Select(g => g.First())
            .OrderBy(x => x.S.Order == 0 ? 0 : 1).ThenByDescending(x => x.A.Severity).ThenBy(x => x.S.Order).ThenBy(x => x.I)
            .Select(x => x.A).ToList();
        // Forget what was put aside once it is gone.
        foreach (var k in dismissed.Keys.Where(k => all.All(x => x.A.Key != k)).ToList()) dismissed.Remove(k);
        string key = string.Join("\n", list.Select(a => a.Key + "|" + a.Text + "|" + a.Severity + "|" + a.Tip));
        if (key == builtFor) return;
        builtFor = key;
        Build(list);
    }

    void Build(List<Alert> list)
    {
        Ui.Clear(row);
        shown.Clear();
        overflow.Clear();
        float room = GetViewportRect().Size.X - 16 - 90;
        float used = 0;
        foreach (var a in list)
        {
            if (shown.Count < MaxShown)
            {
                var b = Chip(a);
                float w = b.GetCombinedMinimumSize().X + 4;
                if (used + w <= room)
                {
                    row.AddChild(b);
                    shown.Add(a);
                    used += w;
                    continue;
                }
                b.QueueFree();
            }
            overflow.Add(a);
        }
        var popup = more.GetPopup();
        popup.Clear();
        for (int j = 0; j < overflow.Count; j++)
        {
            popup.AddItem(overflow[j].Text, j);
            popup.SetItemTooltip(j, overflow[j].Tip);
        }
        more.Text = $"{overflow.Count} more";
        more.Visible = overflow.Count > 0;
        Visible = list.Count > 0;
        ResetSize();
    }

    static readonly Color UrgentBg = new(0.42f, 0.12f, 0.09f, 0.95f), WarningBg = new(0.36f, 0.27f, 0.08f, 0.95f), InfoBg = new(0.16f, 0.14f, 0.11f, 0.94f);

    Button Chip(Alert a)
    {
        var (bg, border) = a.Severity switch
        {
            Severity.Urgent => (UrgentBg, Ui.Bad),
            Severity.Warning => (WarningBg, Ui.Gold),
            _ => (InfoBg, Ui.BorderColor),
        };
        string where = a.Jump.Kind == TargetKind.None ? "" : "\n\nClick to see to it. Right-click to put it aside.";
        var b = new Button
        {
            Text = a.Text, FocusMode = FocusModeEnum.None, TooltipText = (a.Tip.Length > 0 ? a.Text + "\n" + a.Tip : a.Text) + where,
            ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        b.AddThemeFontSizeOverride("font_size", 13);
        b.AddThemeColorOverride("font_color", Ui.TextColor);
        b.AddThemeColorOverride("font_hover_color", Colors.White);
        b.AddThemeStyleboxOverride("normal", Ui.Box(bg, border, 1, 4, 8, 2));
        b.AddThemeStyleboxOverride("hover", Ui.Box(bg.Lightened(0.12f), border, 1, 4, 8, 2));
        b.AddThemeStyleboxOverride("pressed", Ui.Box(bg.Lightened(0.2f), border, 1, 4, 8, 2));
        float w = b.GetThemeFont("font").GetStringSize(a.Text, HorizontalAlignment.Left, -1, 13).X + 20;
        b.CustomMinimumSize = new Vector2(Math.Min(w, 260), 0);
        b.Pressed += () => Follow(a);
        b.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } && a.Key.Length > 0)
            {
                dismissed[a.Key] = a.Text;
                force = true;
                Main.I.Hud.MarkDirty();
            }
        };
        return b;
    }

    static void Follow(Alert a)
    {
        if (a.Jump.Kind == TargetKind.None) return;
        a.Jump.Go();
        Main.I.Hud.MarkDirty();
    }
}
