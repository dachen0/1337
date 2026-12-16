using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The alerts bar under the top bar: one badge per kind of alert the realm has now (sim/Systems/Alerts.cs), coloured by
/// the worst, with every alert of that kind and its explanation in the tooltip. A click shows what the alert is about;
/// further clicks go through the others of its kind. It lies between the left and right panels, so it covers neither.
/// </summary>
public partial class AlertsBar : HFlowContainer
{
    double timer;
    (int Day, int Player, int Diplomacy, int Army, int Ownership, int Business) builtFor = (-1, -2, 0, 0, 0, 0);
    readonly Dictionary<string, int> cycle = new();

    public override void _Ready()
    {
        AnchorLeft = 0; AnchorRight = 1; AnchorTop = 0; AnchorBottom = 0;
        OffsetLeft = 8 + 390 + 8; OffsetRight = -8 - 440 - 8; OffsetTop = 46; OffsetBottom = 72;
        Alignment = AlignmentMode.Center;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("h_separation", 4);
        AddThemeConstantOverride("v_separation", 3);
    }

    public override void _Process(double delta)
    {
        timer -= delta;
        if (timer > 0) return;
        timer = 0.3;
        var main = Main.I;
        var sim = main.Sim;
        if (sim == null) return;
        int pc = main.Player;
        Visible = pc >= 0 && !main.InMenu;
        if (!Visible) return;
        var key = (sim.State.Day, pc, sim.DiplomacyVersion, sim.ArmyVersion, sim.OwnershipVersion, sim.BusinessVersion);
        if (key == builtFor) return;
        builtFor = key;
        Ui.Clear(this);
        var alerts = sim.Alerts(pc);
        foreach (var checker in AlertCheckers.All)
        {
            var mine = alerts.Where(a => a.Kind == checker.Id).ToList();
            if (mine.Count == 0) continue;
            var worst = mine.Max(a => a.Severity);
            var tip = new System.Text.StringBuilder();
            foreach (var a in mine.Take(8)) tip.AppendLine(a.Text);
            if (mine.Count > 8) tip.AppendLine($"... and {mine.Count - 8} more");
            if (mine[0].Why is { Lines.Count: > 0 } why)
            {
                tip.AppendLine();
                foreach (var l in why.Lines.Take(10))
                    tip.AppendLine(l.Kind switch
                    {
                        Breakdown.Kind.Note => "  " + l.Label,
                        Breakdown.Kind.Base => $"  {l.Label}: {Ui.F(l.Value, 1)}",
                        Breakdown.Kind.Percent => $"  {l.Label}: {Breakdown.SignedPct(l.Value)}",
                        _ => $"  {l.Label}: {Ui.Signed(l.Value, 1)}",
                    });
            }
            tip.Append(mine.Count > 1 ? "\nClick to show it; click again for the next." : "\nClick to show it.");
            string id = checker.Id;
            var b = Ui.Btn(mine.Count > 1 ? $"{checker.Label} {mine.Count}" : checker.Label, () => Click(id), tip.ToString());
            b.AddThemeFontSizeOverride("font_size", 12);
            var color = BusinessUi.SeverityColor(worst);
            b.AddThemeColorOverride("font_color", color);
            b.AddThemeStyleboxOverride("normal", Ui.Box(new Color(0.13f, 0.11f, 0.09f, 0.92f), color.Darkened(0.25f), 1, 4, 6, 1));
            AddChild(b);
        }
    }

    void Click(string kind)
    {
        var main = Main.I;
        var mine = main.Sim.Alerts(main.Player).Where(a => a.Kind == kind).ToList();
        if (mine.Count == 0) return;
        int i = cycle.GetValueOrDefault(kind) % mine.Count;
        cycle[kind] = i + 1;
        BusinessUi.Jump(mine[i]);
    }
}
