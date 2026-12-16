using System.Globalization;
using System.Text;
using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Along the top: the realm's name (its country panel) and key numbers (treasury and monthly balance, men, standing,
/// wars), each with a tooltip that is its breakdown; then the registered panels' buttons, as many as fit, the rest in a
/// "More" menu; at the right, always in the same place, the date, the speed and the menu. Fits 1280 pixels.
/// </summary>
public partial class TopBar : PanelContainer
{
    ColorRect swatch = null!;
    Label men = null!, standing = null!, wars = null!, date = null!, speed = null!;
    Button pause = null!, gold = null!, name = null!;
    Control slot = null!;
    HBoxContainer buttonRow = null!;
    MenuButton more = null!;
    /// <summary>Buttons of registered panels (<see cref="PanelSpec.Button"/>): left slot first, then right.</summary>
    readonly List<(PanelSpec Spec, Button Button)> panelButtons = new();
    readonly List<PanelSpec> overflow = new();
    float fittedFor = -1;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        swatch = Ui.Swatch(Colors.White, 18);
        name = Widgets.Link("", () => UiRegistry.I.FindPanel("country")!.DoToggle(), "", 17, Ui.Gold);
        name.ClipText = true;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        name.CustomMinimumSize = new Vector2(60, 0);
        gold = Ui.Btn("", () => Main.I.Hud.Country.Open(Main.I.Player, Tabs.Finance, toggle: true));
        men = Ui.Text("", 0, null, " ");
        men.MouseFilter = MouseFilterEnum.Stop;
        standing = Ui.Text("", 0, null, " ");
        standing.MouseFilter = MouseFilterEnum.Stop;
        wars = Ui.Text("", 0, null, " ");
        wars.MouseFilter = MouseFilterEnum.Stop;
        date = Ui.Text("", 16, Ui.Gold);
        speed = Ui.Text("", 0, Ui.Dim, "Speed: 1-5 keys or +/-.  Pause: Space.");
        pause = Ui.Btn("Pause", () => { Main.I.TogglePause(); Main.I.Hud.MarkDirty(); }, "Pause or run time (Space)");
        pause.CustomMinimumSize = new Vector2(62, 0);

        buttonRow = Ui.Row(4);
        foreach (var spec in UiRegistry.I.Panels.Where(p => p.Button == TopBarSlot.Left)) buttonRow.AddChild(PanelButton(spec));
        foreach (var spec in UiRegistry.I.Panels.Where(p => p.Button == TopBarSlot.Right)) buttonRow.AddChild(PanelButton(spec));
        // The buttons sit in a slot that clips them and takes the room the fixed cells leave; Fit() hides what does not fit.
        slot = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
        slot.AddChild(buttonRow);
        slot.Resized += () => fittedFor = -1;
        more = new MenuButton { Text = "More ▾", Flat = false, Visible = false, TooltipText = "Panels that do not fit in the bar", FocusMode = FocusModeEnum.None };
        more.GetPopup().IdPressed += id => { if (id >= 0 && id < overflow.Count) { overflow[(int)id].DoToggle(); Main.I.Hud.MarkDirty(); } };

        var nameCell = Ui.Row(8, swatch, name);
        nameCell.CustomMinimumSize = new Vector2(0, 0);
        var row = Ui.Row(14, nameCell, gold, men, standing, wars, slot, more,
            date, Ui.Row(4, pause, Ui.Btn(" - ", () => Main.I.ChangeSpeed(-1), "Slower (-)"), speed, Ui.Btn(" + ", () => Main.I.ChangeSpeed(1), "Faster (+)")),
            Ui.Btn("Menu", () => Dialogs.OpenPauseMenu(), "Save, load or quit (Esc)"));
        AddChild(row);
    }

    Button PanelButton(PanelSpec spec)
    {
        var b = Ui.Btn(spec.ButtonText, () => { spec.DoToggle(); Main.I.Hud.MarkDirty(); }, spec.Tip);
        panelButtons.Add((spec, b));
        return b;
    }

    static string N(double v) => v.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>The name at its own width, but not wider than 190 pixels (longer names end in an ellipsis).</summary>
    void SetName(string text)
    {
        if (name.Text == text) return;
        name.Text = text;
        float w = name.GetThemeFont("font").GetStringSize(text, HorizontalAlignment.Left, -1, 17).X + 6;
        name.CustomMinimumSize = new Vector2(Math.Min(190, w), 0);
    }

    /// <summary>Shows the panel buttons that fit in the slot, in order; the rest go in the More menu.</summary>
    void Fit(int pc)
    {
        float room = slot.Size.X;
        var allowed = panelButtons.Where(x => pc >= 0 || !x.Spec.PlayerOnly).ToList();
        float total = allowed.Sum(x => x.Button.GetCombinedMinimumSize().X) + 4 * Math.Max(0, allowed.Count - 1);
        float moreWidth = more.GetCombinedMinimumSize().X + 14;
        bool all = total <= room + (more.Visible ? moreWidth : 0);
        overflow.Clear();
        float used = 0;
        bool full = false; // in order: once one does not fit, the rest go in the menu too
        foreach (var (spec, b) in panelButtons)
        {
            bool ok = allowed.Any(x => x.Spec == spec);
            float w = b.GetCombinedMinimumSize().X + (used > 0 ? 4 : 0);
            if (ok && !full && (all || used + w <= room - moreWidth)) { b.Visible = true; used += w; }
            else
            {
                b.Visible = false;
                if (ok) { overflow.Add(spec); full = true; }
            }
        }
        buttonRow.Position = new Vector2(0, Math.Max(0, (slot.Size.Y - buttonRow.GetCombinedMinimumSize().Y) / 2));
        buttonRow.Size = buttonRow.GetCombinedMinimumSize();
        more.Visible = overflow.Count > 0;
        var popup = more.GetPopup();
        popup.Clear();
        for (int i = 0; i < overflow.Count; i++)
        {
            var b = panelButtons.First(x => x.Spec == overflow[i]).Button;
            popup.AddItem(b.Text, i);
            popup.SetItemTooltip(i, b.TooltipText);
        }
        slot.CustomMinimumSize = new Vector2(0, buttonRow.GetCombinedMinimumSize().Y);
    }

    void RefreshPanelButtons(Simulation sim, int pc)
    {
        bool changed = false;
        foreach (var (spec, b) in panelButtons)
        {
            if (spec.ButtonLabel != null)
            {
                var t = spec.ButtonLabel(sim, pc);
                if (t != b.Text) { b.Text = t; changed = true; }
            }
            if (spec.ButtonTip != null) b.TooltipText = spec.ButtonTip(sim, pc);
        }
        if (changed || Math.Abs(fittedFor - slot.Size.X) > 0.5f)
        {
            fittedFor = slot.Size.X;
            Fit(pc);
        }
    }

    public override void _Process(double delta)
    {
        // The slot's width is known only after layout: fit again when it changes.
        if (Visible && Main.I.Sim != null && Math.Abs(fittedFor - slot.Size.X) > 0.5f) RefreshPanelButtons(Main.I.Sim, Main.I.Player);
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
            SetName("Observer");
            name.TooltipText = "Watching the world: no realm of your own.";
            gold.Visible = men.Visible = standing.Visible = false;
            wars.Text = $"Wars in the world: {sim.State.Wars.Count}";
            wars.AddThemeColorOverride("font_color", Ui.TextColor);
            wars.TooltipText = WarList(sim, sim.State.Wars, -1);
            return;
        }
        var c = sim.C(pc);
        swatch.Color = Ui.Rgb(c.Color);
        SetName(c.Name);
        name.TooltipText = NameTip(sim, pc);

        // Treasury: gold and the monthly balance; the budget, debts, credit, coin and the crown's share in the tooltip.
        double net = c.LastIncome - c.LastExpenses;
        bool trouble = net < 0 || c.Finance.Loans.Any(l => l.Lender == LenderKind.Forced || l.Arrears > 0);
        gold.Visible = true;
        gold.Text = $"Gold {Ui.F(c.Treasury, 0)} ({Ui.Signed(net)})";
        gold.AddThemeColorOverride("font_color", trouble ? Ui.Bad : Ui.TextColor);
        gold.TooltipText = GoldTip(sim, pc);

        // Men: under arms and still to recruit.
        var mine = sim.ArmiesOf(pc).ToList();
        double armed = mine.Sum(a => a.Men);
        men.Visible = true;
        men.Text = $"Men {Ui.K(armed)} + {Ui.K(c.Manpower)}";
        men.AddThemeColorOverride("font_color", c.Manpower < 0.2 * c.MaxManpower ? Ui.Bad : Ui.TextColor);
        men.TooltipText =
            $"{Ui.K(armed)} men under arms in {CountrySections.Plural(mine.Count, "army", "armies")} ({CountrySections.Plural(mine.Sum(a => a.Regiments), "regiment", "regiments")}), " +
            $"and {Ui.K(c.Manpower)} of {Ui.K(c.MaxManpower)} more to recruit.\n" +
            $"Recruits recover by {Ui.K(c.MaxManpower / Math.Max(1, sim.D.ManpowerRecoveryMonths))} a month; mostly peasants, barracks and hills add more." +
            (c.Stragglers > 1 ? $"\n{Ui.K(c.Stragglers)} stragglers are on their way home." : "") +
            $"\nUpkeep {Ui.F(sim.ArmyUpkeep(pc), 2)} gold a month, {Ui.F(100 * sim.ArmyUpkeep(pc) / Math.Max(0.01, c.LastIncome), 0)}% of income." +
            "\nRecruit in a province you own (select it on the map, Military tab).";

        // Standing and trust among princes.
        double st = sim.Standing(pc), trust = sim.Trust(pc);
        standing.Visible = true;
        standing.Text = $"Standing {Ui.Signed(st, 0)}";
        standing.AddThemeColorOverride("font_color", st >= 0 ? Ui.TextColor : Ui.Bad);
        standing.TooltipText =
            $"Standing {Ui.Signed(st, 0)}: our reputation among princes. Won wars and humbled enemies raise it; unjust wars ({Ui.F(-sim.D.UnjustWarStanding, 0)}) " +
            $"and broken truces ({Ui.F(-sim.D.TruceBreakStanding, 0)}) lower it; it fades by {Ui.Pct(sim.D.StandingDecayYearly)} a year.\n" +
            $"Trust {Ui.F(trust, 0)} (base {Ui.F(sim.D.TrustBase, 0)}): how far other courts rely on our word. Breaking a truce costs {Ui.F(sim.D.TruceBreakTrust, 0)}, " +
            $"refusing a defensive call {Ui.F(sim.D.RefuseDefensiveCallTrust, 0)}, breaking an alliance {Ui.F(sim.D.BreakAllianceTrust, 0)}; answering a call earns {Ui.F(sim.D.AnswerCallTrust, 0)}.\n" +
            $"Strength {Ui.K(sim.Strength(pc))}: men under arms and the levies we could raise.";

        var myWars = sim.WarsOf(pc);
        wars.Text = myWars.Count == 0 ? "At peace" : CountrySections.Plural(myWars.Count, "war", "wars");
        wars.AddThemeColorOverride("font_color", myWars.Count == 0 ? Ui.Good : Ui.Bad);
        wars.TooltipText = myWars.Count == 0 ? "Not at war. To declare war, open a country (click its land, then its name)." : WarList(sim, myWars, pc);
    }

    static string NameTip(Simulation sim, int pc)
    {
        var c = sim.C(pc);
        var sb = new StringBuilder(c.Name);
        var r = sim.RulerOf(pc);
        if (r != null)
        {
            sb.Append($"\nRuler: {sim.FullName(r)}, {sim.AgeOf(r)}");
            if (c.Minority) sb.Append($" (under age: a regent governs until {sim.CR.MajorityAge})");
            var (heir, _) = sim.HeirOf(pc);
            sb.Append(heir != null ? $"\nHeir: {sim.NameOf(heir)}, {sim.AgeOf(heir)}" : "\nNo heir");
        }
        sb.Append("\n\nClick for the realm: ruler, people, finances, diplomacy and armies.");
        return sb.ToString();
    }

    static string GoldTip(Simulation sim, int pc)
    {
        var c = sim.C(pc);
        var (output, crown) = CountrySections.OutputAndCrown(sim, pc);
        double net = c.LastIncome - c.LastExpenses;
        var sb = new StringBuilder();
        sb.Append($"Crown {N(crown)} of {N(output)} ({Ui.F(100 * crown / Math.Max(0.01, output), 1)}%): of what our land produces in a month, what reaches the crown.\n");
        if (net < 0) sb.Append(c.Treasury > 0 ? $"At this balance the treasury lasts {Ui.F(c.Treasury / -net, 0)} months.\n" : "The treasury is empty: the crown lives on credit.\n");
        sb.Append('\n').Append(FinanceDialog.BudgetTooltip(sim, pc).Replace("Click for the treasury: loans, coinage, household.", "Click for the finances: the budget, debts and income by province."));
        return sb.ToString();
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
