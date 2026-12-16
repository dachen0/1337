using Godot;
using Sim;

namespace Game;

/// <summary>The selected army: strength, morale, orders.</summary>
public partial class ArmyPanel : PanelContainer, IHudPanel
{
    ColorRect swatch = null!;
    Label title = null!, men = null!, moraleText = null!, status = null!, hint = null!, supply = null!, attrition = null!;
    ProgressBar morale = null!;
    HBoxContainer actions = null!, commandRow = null!;
    VBoxContainer sections = null!;
    string sectionsFor = "";
    int builtFor = -1;
    (int Army, int Version, int Commander) commandFor = (-1, -1, -1);
    Sim.State.ArmyStance builtStance;

    [UiModule]
    static void Register(UiRegistry r) => r.Panel(new PanelSpec
    {
        Id = "army", Title = "Army", Dock = Dock.Left, Order = 20, Width = 580, FitHeight = true,
        Create = () => new ArmyPanel(),
        // "--panel=army[:<id>]": an army, the player's first by default.
        Open = arg =>
        {
            var main = Main.I;
            int id = int.TryParse(arg, out int n) ? n : main.Player >= 0 ? main.Sim.ArmiesOf(main.Player).FirstOrDefault()?.Id ?? -1 : -1;
            if (id >= 0) main.SelectArmy(id);
        },
        IsOpen = () => Main.I.SelectedArmy >= 0,
        Close = () => Main.I.SelectArmy(-1),
    });

    public override void _Ready()
    {
        AnchorLeft = 0.5f; AnchorRight = 0.5f; AnchorTop = 1; AnchorBottom = 1;
        OffsetLeft = -250; OffsetRight = 250; OffsetTop = -196; OffsetBottom = -56;
        GrowVertical = GrowDirection.Begin;
        swatch = Ui.Swatch(Colors.White, 16);
        title = Ui.Text("", 16, Ui.Gold);
        men = Ui.Text("", 0, null, " ");
        morale = new ProgressBar { MinValue = 0, MaxValue = 1, ShowPercentage = false, CustomMinimumSize = new Vector2(140, 12), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        moraleText = Ui.Text("", 13, null, " ");
        status = Ui.Text("", 13, Ui.Dim, width: 470);
        supply = Ui.Text("", 13);
        attrition = Ui.Text("", 13);
        hint = Ui.Text("Right-click a province to march there.", 12, Ui.Dim);
        actions = Ui.Row(6);
        commandRow = Ui.Row(6);
        sections = Ui.Column(4);
        AddChild(Ui.Column(4,
            Ui.Row(8, swatch, title, Ui.Spacer(), Ui.Btn(" x ", () => Main.I.SelectArmy(-1), "Close (Esc)")),
            Ui.Row(12, men, Ui.Text("Morale", 13), morale, moraleText),
            commandRow,
            status,
            supply,
            attrition,
            sections,
            Ui.Row(8, actions, Ui.Spacer(), hint)));
        Visible = false;
    }

    public void Refresh()
    {
        var main = Main.I;
        var sim = main.Sim;
        var a = main.SelectedArmy >= 0 && !main.InMenu ? sim.FindArmy(main.SelectedArmy) : null;
        Visible = a != null;
        if (a == null) { builtFor = -1; return; }
        bool mine = a.Owner == main.Player;
        swatch.Color = Ui.Rgb(sim.C(a.Owner).Color);
        title.Text = $"{a.Name} of {sim.CountryName(a.Owner)}";
        men.Text = $"{a.Men:N0} / {a.Regiments * sim.D.RegimentSize:N0} men";
        men.TooltipText = $"{a.Regiments} regiments. Armies refill monthly from manpower while standing in land you control.";
        double max = sim.MaxMorale(a);
        morale.Value = Math.Clamp(a.Morale / Math.Max(0.01, max), 0, 1);
        moraleText.Text = $"{Ui.F(a.Morale, 2)} / {Ui.F(max, 2)}";
        var mb = new Breakdown().Base("Base", sim.D.BaseMorale);
        sim.CountryMod(a.Owner, Sim.Data.ModKeys.ArmyMorale, mb);
        moraleText.TooltipText = mb.Format("Maximum morale", max) + "\n\nAn army whose morale reaches zero loses the battle and retreats.";
        status.Text = Status(sim, a);
        var key = (a.Id, sim.CharacterVersion, a.Commander);
        if (key != commandFor) { commandFor = key; BuildCommand(sim, a, mine); }
        (supply.Text, supply.TooltipText, var supplyColor) = CampaignUi.Supply(sim, a);
        supply.AddThemeColorOverride("font_color", supplyColor);
        (attrition.Text, attrition.TooltipText, var attritionColor) = CampaignUi.Attrition(sim, a);
        attrition.AddThemeColorOverride("font_color", attritionColor);
        BuildSections(sim, a.Id, main.Player);
        hint.Visible = mine;
        if (builtFor != a.Id || builtStance != a.Stance || actions.GetChildCount() == 0)
        {
            builtFor = a.Id;
            builtStance = a.Stance;
            Ui.Clear(actions);
            if (mine)
            {
                int id = a.Id;
                actions.AddChild(Ui.Btn("Stop", () => main.Do(new MoveArmyCmd(main.Player, id, sim.FindArmy(id)?.Location ?? -1))));
                actions.AddChild(Ui.Btn("Merge here", () => MergeHere(id), "Merge all your other idle armies in this province into this one."));
                actions.AddChild(Ui.Btn("Disband", () => main.Do(new DisbandArmyCmd(main.Player, id)), "Send the men home. Half return to the manpower pool."));
                bool raiding = a.Stance == Sim.State.ArmyStance.Raid;
                actions.AddChild(Ui.Btn(raiding ? "Stop raiding" : "Raid",
                    () => main.Do(new SetStanceCmd(main.Player, id, raiding ? Sim.State.ArmyStance.Normal : Sim.State.ArmyStance.Raid)), CampaignUi.StanceTip(a.Stance)));
                actions.AddChild(Ui.Btn("Split", () => main.Do(new SplitArmyCmd(main.Player, id, Math.Max(1, (sim.FindArmy(id)?.Regiments ?? 2) / 2))),
                    "Split off half the regiments, to spread the men over land that can feed them.", a.Regiments < 2));
            }
        }
    }

    /// <summary>Registered army sections (SectionHost.Army), rebuilt when the army, the month or their signatures change.</summary>
    void BuildSections(Simulation sim, int army, int player)
    {
        var x = new SectionContext(sim, army, player);
        var specs = UiRegistry.I.SectionsOf(SectionHost.Army).ToList();
        string key = $"{army}|{player}|{sim.State.Day / 30}|{sim.CharacterVersion}|{sim.OwnershipVersion}";
        foreach (var s in specs) if (s.Signature != null) key += "|" + s.Signature(x);
        if (key == sectionsFor) return;
        sectionsFor = key;
        Ui.Clear(sections);
        foreach (var s in specs)
            if (SectionBuilder.Build(s, x) is { } col) sections.AddChild(col);
        sections.Visible = sections.GetChildCount() > 0;
    }

    /// <summary>The commander, with his effect on battles; for your own armies a list to choose another.</summary>
    void BuildCommand(Simulation sim, Sim.State.Army a, bool mine)
    {
        Ui.Clear(commandRow);
        commandRow.AddChild(Ui.Text("Commander:", 13));
        var c = sim.Ch(a.Commander);
        if (!mine)
        {
            if (c == null) commandRow.AddChild(Ui.Text("none", 13, Ui.Dim));
            else commandRow.AddChild(CommanderLink(sim, c));
            return;
        }
        var pick = new OptionButton { FocusMode = FocusModeEnum.None, TooltipText = "Rulers and grown men of the ruling house can lead armies." };
        pick.AddThemeFontSizeOverride("font_size", 13);
        pick.AddItem("None", 0);
        pick.SetItemMetadata(0, -1);
        int selected = 0;
        foreach (var x in sim.CommanderCandidates(a.Owner))
        {
            var other = sim.ArmyCommandedBy(x.Id);
            string text = $"{sim.NameOf(x)} (leadership {sim.SkillOf(x, Sim.State.Skill.Leadership)})" + (other != null && other.Id != a.Id ? $", leads the {other.Name}" : "");
            pick.AddItem(text);
            int index = pick.ItemCount - 1;
            pick.SetItemMetadata(index, x.Id);
            if (x.Id == a.Commander) selected = index;
        }
        pick.Selected = selected;
        int armyId = a.Id;
        pick.ItemSelected += i =>
        {
            int who = pick.GetItemMetadata((int)i).AsInt32();
            Main.I.Do(new AssignCommanderCmd(Main.I.Player, armyId, who));
        };
        commandRow.AddChild(pick);
        if (c != null) commandRow.AddChild(CommanderLink(sim, c, "Details"));
    }

    static Button CommanderLink(Simulation sim, Sim.State.Character c, string? text = null)
    {
        var combat = new Breakdown();
        double cv = sim.CommanderBonus(c, Sim.Data.ModKeys.CombatAbility, combat);
        var steady = new Breakdown();
        double sv = sim.CommanderBonus(c, Sim.Data.ModKeys.ArmyMorale, steady);
        string tip = combat.Format("Combat ability in battle", cv) + "\n\n" + steady.Format("Morale losses resisted", sv) +
                     "\n\nIn a battle the commander of the largest army on each side counts. Commanders can be wounded or killed, more often when they lose.";
        int id = c.Id;
        var b = Ui.Btn(text ?? sim.NameOf(c), () => Main.I.Hud.Characters.Show(id), tip);
        b.Flat = true;
        b.AddThemeFontSizeOverride("font_size", 13);
        return b;
    }

    static void MergeHere(int id)
    {
        var main = Main.I;
        var a = main.Sim.FindArmy(id);
        if (a == null) return;
        foreach (var o in main.Sim.ArmiesAt(a.Location).ToList())
            if (o.Id != id && o.Owner == a.Owner) main.Do(new MergeArmiesCmd(a.Owner, id, o.Id));
    }

    static string Status(Simulation sim, Sim.State.Army a)
    {
        string where = sim.ProvinceName(a.Location);
        if (sim.InBattle(a))
        {
            var b = sim.BattleAt(a.Location)!;
            return $"In battle at {where} (day {b.Days + 1}). Losses so far: attacker {Ui.K(b.LossesAttacker)}, defender {Ui.K(b.LossesDefender)}.";
        }
        if (a.Path.Count > 0)
        {
            double days = sim.Map.EdgeDays(a.Location, a.Path[0]) - a.MoveProgress;
            int prev = a.Path[0];
            for (int i = 1; i < a.Path.Count; i++) { days += sim.Map.EdgeDays(prev, a.Path[i]); prev = a.Path[i]; }
            string verb = a.Retreating ? "Retreating" : "Marching";
            double speed = (a.Retreating ? sim.D.RetreatSpeed : 1) * sim.MarchSpeed(a);
            return $"{verb} from {where} to {sim.ProvinceName(a.Path[^1])}, about {Math.Ceiling(days / Math.Max(0.1, speed)):F0} days" +
                   (a.Stance == Sim.State.ArmyStance.Raid && !a.Retreating ? ", raiding." : ".");
        }
        var ps = sim.State.Provinces[a.Location];
        if (ps.SiegeBy == a.Owner)
            return $"Besieging {where}: {Ui.F(ps.SiegeProgress, 0)} of ~{Ui.F(ps.SiegeRequired, 0)} days" +
                   (a.Men < sim.D.MinSiegeMen ? $" (needs at least {sim.D.MinSiegeMen:N0} men to progress)" : "") + ".";
        return $"Standing in {where}.";
    }
}
