using Godot;
using Sim;

namespace Game;

/// <summary>
/// The strip under the top bar: the player's alerts from every registered <see cref="AlertSource"/>, each a short
/// label coloured by severity, its tooltip saying why, a click opening what answers it (<see cref="Alert.Jump"/>), a
/// right-click putting it aside until it changes. The first slot is the inbox: the "business" panel's button with its
/// count (BusinessUi.cs) when anything waits; then Order 0 sources, then urgent before warning before notice. What does
/// not fit goes in a "more" menu. Collected when a day passes, when business arrives, or after a command. A long text
/// shows up to its first colon; the tooltip has it whole, with the reasons.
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
    (int Day, int Player, int Business) collectedFor = (-1, -2, -1);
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
        var at = (sim.State.Day, pc, sim.BusinessVersion);
        if (!force && at == collectedFor) return;
        force = false;
        collectedFor = at;
        inbox = Inbox(sim, pc);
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
        string key = inbox.Label + "|" + inbox.Tip + "\n" + string.Join("\n", list.Select(a => a.Key + "|" + a.Text + "|" + a.Severity + "|" + a.Tip));
        if (key == builtFor) return;
        builtFor = key;
        Build(list);
    }

    (PanelSpec? Spec, string Label, string Tip) inbox;

    /// <summary>The inbox's button for the first slot: the "business" panel's label when it differs from its plain name (something waits).</summary>
    static (PanelSpec?, string, string) Inbox(Simulation sim, int pc)
    {
        var spec = UiRegistry.I.FindPanel("business");
        if (spec?.ButtonLabel == null) return (null, "", "");
        try
        {
            string label = spec.ButtonLabel(sim, pc);
            if (label == spec.ButtonText) return (null, "", "");
            return (spec, label, spec.ButtonTip?.Invoke(sim, pc) ?? spec.Tip);
        }
        catch (Exception e) { GD.PushError($"Inbox button failed: {e.Message}"); return (null, "", ""); }
    }

    void Build(List<Alert> list)
    {
        Ui.Clear(row);
        shown.Clear();
        overflow.Clear();
        float room = GetViewportRect().Size.X - 16 - 90;
        float used = 0;
        if (inbox.Spec is { } spec)
        {
            var b = Chip(inbox.Label, inbox.Tip + "\n\nClick to open it.", InboxBg, Ui.Gold, null);
            b.Pressed += () => { spec.Toggle?.Invoke(); Main.I.Hud.MarkDirty(); };
            row.AddChild(b);
            used += b.GetCombinedMinimumSize().X + 4;
        }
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
        Visible = list.Count > 0 || inbox.Spec != null;
        ResetSize();
    }

    static readonly Color UrgentBg = new(0.42f, 0.12f, 0.09f, 0.95f), WarningBg = new(0.36f, 0.27f, 0.08f, 0.95f),
        InfoBg = new(0.16f, 0.14f, 0.11f, 0.94f), InboxBg = new(0.20f, 0.17f, 0.10f, 0.96f);

    /// <summary>A long text without its asides in brackets and up to its first colon ("The troops go unpaid: forced
    /// loans exceed..." shows "The troops go unpaid"); the tooltip has it whole.</summary>
    public static string Short(string text)
    {
        if (text.Length <= 34) return text;
        int colon = text.IndexOf(": ", StringComparison.Ordinal);
        if (colon >= 8) text = text[..colon];
        int open = text.IndexOf(" (", StringComparison.Ordinal);
        if (open >= 8 && text.IndexOf(')', open) is var close && close > open) text = (text[..open] + text[(close + 1)..]).TrimEnd();
        return text;
    }

    Button Chip(Alert a)
    {
        var (bg, border) = a.Severity switch
        {
            Severity.Urgent => (UrgentBg, Ui.Bad),
            Severity.Warning => (WarningBg, Ui.Gold),
            _ => (InfoBg, Ui.BorderColor),
        };
        string where = a.Jump.Kind == TargetKind.None ? "" : "\n\nClick to see to it. Right-click to put it aside.";
        var b = Chip(Short(a.Text), (a.Tip.Length > 0 ? a.Text + "\n" + a.Tip : a.Text) + where, bg, border, a);
        b.Pressed += () => Follow(a);
        return b;
    }

    Button Chip(string text, string tip, Color bg, Color border, Alert? a)
    {
        var b = new Button
        {
            Text = text, FocusMode = FocusModeEnum.None, TooltipText = tip,
            ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        b.AddThemeFontSizeOverride("font_size", 13);
        b.AddThemeColorOverride("font_color", Ui.TextColor);
        b.AddThemeColorOverride("font_hover_color", Colors.White);
        b.AddThemeStyleboxOverride("normal", Ui.Box(bg, border, 1, 4, 8, 2));
        b.AddThemeStyleboxOverride("hover", Ui.Box(bg.Lightened(0.12f), border, 1, 4, 8, 2));
        b.AddThemeStyleboxOverride("pressed", Ui.Box(bg.Lightened(0.2f), border, 1, 4, 8, 2));
        float w = b.GetThemeFont("font").GetStringSize(text, HorizontalAlignment.Left, -1, 13).X + 20;
        b.CustomMinimumSize = new Vector2(Math.Min(w, 250), 0);
        b.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } && a != null && a.Key.Length > 0)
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
