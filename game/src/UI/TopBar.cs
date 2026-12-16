using System.Text;
using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>Country summary, date and speed controls along the top of the screen.</summary>
public partial class TopBar : PanelContainer
{
    ColorRect swatch = null!;
    Label manpower = null!, armyLabel = null!, wars = null!, date = null!, speed = null!;
    Button pause = null!, ruler = null!, gold = null!, name = null!;
    /// <summary>Buttons of registered panels (<see cref="PanelSpec.Button"/>).</summary>
    readonly List<(PanelSpec Spec, Button Button)> panelButtons = new();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        swatch = Ui.Swatch(Colors.White, 18);
        name = Widgets.Link("", () => UiRegistry.I.FindPanel("country")!.DoToggle(), "Our realm: ruler, people, finances, diplomacy and armies.", 17, Ui.Gold);
        gold = Ui.Btn("", FinanceDialog.Open);
        manpower = Ui.Text("", 0, null, " ");
        armyLabel = Ui.Text("", 0, null, " ");
        wars = Ui.Text("", 0, null, " ");
        date = Ui.Text("", 16, Ui.Gold);
        speed = Ui.Text("", 0, Ui.Dim, "Speed: 1-5 keys or +/-.  Pause: Space.");
        pause = Ui.Btn("Pause", () => { Main.I.TogglePause(); Main.I.Hud.MarkDirty(); });
        pause.CustomMinimumSize = new Vector2(70, 0);
        ruler = Ui.Btn("", () => Main.I.Hud.Characters.ShowRuler(Main.I.Player, toggle: true));
        var row = Ui.Row(18, Ui.Row(8, swatch, name), ruler, gold, manpower, armyLabel, wars);
        foreach (var spec in UiRegistry.I.Panels.Where(p => p.Button == TopBarSlot.Left)) row.AddChild(PanelButton(spec));
        var right = Ui.Row(4);
        foreach (var spec in UiRegistry.I.Panels.Where(p => p.Button == TopBarSlot.Right)) right.AddChild(PanelButton(spec));
        row.AddChild(Ui.Spacer());
        row.AddChild(date);
        row.AddChild(Ui.Row(4, pause, Ui.Btn(" - ", () => Main.I.ChangeSpeed(-1)), speed, Ui.Btn(" + ", () => Main.I.ChangeSpeed(1))));
        row.AddChild(right);
        row.AddChild(Ui.Btn("Menu", () => Dialogs.OpenPauseMenu(), "Save, load or quit (Esc)"));
        AddChild(row);
    }

    Button PanelButton(PanelSpec spec)
    {
        var b = Ui.Btn(spec.ButtonText, spec.DoToggle, spec.Tip);
        panelButtons.Add((spec, b));
        return b;
    }

    void RefreshPanelButtons(Simulation sim, int pc)
    {
        foreach (var (spec, b) in panelButtons)
        {
            b.Visible = pc >= 0 || !spec.PlayerOnly;
            if (!b.Visible) continue;
            if (spec.ButtonLabel != null) b.Text = spec.ButtonLabel(sim, pc);
            if (spec.ButtonTip != null) b.TooltipText = spec.ButtonTip(sim, pc);
        }
    }

    public void Refresh()
    {
        var main = Main.I;
        var sim = main.Sim;
        date.Text = sim.Date.ToString();
        speed.Text = $"Speed {main.Speed}";
        pause.Text = main.Paused ? "Play" : "Pause";
        int pc = main.Player;
        RefreshPanelButtons(sim, pc);
        if (pc < 0)
        {
            swatch.Color = Ui.Dim;
            name.Text = "Observer";
            ruler.Visible = false;
            gold.Visible = false;
            manpower.Text = armyLabel.Text = "";
            wars.Text = $"Wars in the world: {sim.State.Wars.Count}";
            wars.TooltipText = WarList(sim, sim.State.Wars, -1);
            return;
        }
        var c = sim.C(pc);
        swatch.Color = Ui.Rgb(c.Color);
        name.Text = c.Name;
        var r = sim.RulerOf(pc);
        ruler.Visible = r != null;
        if (r != null)
        {
            ruler.Text = $"{sim.NameOf(r)}, {sim.AgeOf(r)}" + (c.Minority ? " (regency)" : "");
            ruler.TooltipText = $"{sim.FullName(r)}, ruler of {c.Name}.\n" +
                                (c.Minority ? $"Under age: a regent governs until {sim.CR.MajorityAge}.\n" : "") +
                                "Click for the ruler, the heir, succession and family.";
        }
        double net = c.LastIncome - c.LastExpenses;
        double debt = sim.TotalDebt(pc);
        gold.Visible = true;
        gold.Text = $"Gold {Ui.F(c.Treasury, 0)} ({Ui.Signed(net)})" + (debt > 0 ? $"  Debt {Ui.F(debt, 0)}" : "");
        gold.AddThemeColorOverride("font_color", net < 0 || c.Finance.Loans.Any(l => l.Lender == LenderKind.Forced || l.Arrears > 0) ? Ui.Bad : Ui.TextColor);
        gold.TooltipText = FinanceDialog.BudgetTooltip(sim, pc);
        manpower.Text = $"Manpower {Ui.K(c.Manpower)} / {Ui.K(c.MaxManpower)}";
        manpower.TooltipText = $"Men available to recruit and reinforce.\nRecovers {Ui.K(c.MaxManpower / Math.Max(1, sim.D.ManpowerRecoveryMonths))} per month.\n" +
                               $"Mostly comes from peasants; barracks and hills add more.";
        var mine = sim.ArmiesOf(pc).ToList();
        armyLabel.Text = $"Army {mine.Sum(a => a.Regiments)} reg ({Ui.K(mine.Sum(a => a.Men))})";
        armyLabel.TooltipText = $"{mine.Count} armies. Upkeep {Ui.F(sim.ArmyUpkeep(pc), 2)} gold per month.\n" +
                                $"Recruit in a province you own (select it on the map).";
        var myWars = sim.WarsOf(pc);
        wars.Text = myWars.Count == 0 ? "At peace" : $"Wars: {myWars.Count}";
        wars.AddThemeColorOverride("font_color", myWars.Count == 0 ? Ui.Good : Ui.Bad);
        wars.TooltipText = myWars.Count == 0 ? "Not at war. Select a foreign province to declare war." : WarList(sim, myWars, pc);
    }

    public static string WarList(Simulation sim, List<War> list, int pov)
    {
        if (list.Count == 0) return "No wars.";
        var sb = new StringBuilder();
        foreach (var w in list.Take(25))
        {
            int side = pov >= 0 ? pov : w.Attacker;
            static string Side(Simulation sim, List<int> l) => sim.CountryName(l[0]) + (l.Count > 1 ? $" and {l.Count - 1} all{(l.Count > 2 ? "ies" : "y")}" : "");
            sb.AppendLine($"{w.Name}: {Side(sim, w.Attackers)} vs {Side(sim, w.Defenders)}, war score {Ui.Signed(sim.WarScore(w, side), 0)}% " +
                          $"for {sim.CountryName(side)}, since {new Date(w.StartDay).ToShort()}");
        }
        if (list.Count > 25) sb.AppendLine($"... and {list.Count - 25} more");
        return sb.ToString().TrimEnd();
    }
}
