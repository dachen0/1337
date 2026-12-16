using System.Text;
using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>Root of the in-game interface. Panels refresh at most a few times per second.</summary>
public partial class Hud : Control
{
    TopBar top = null!;
    public ProvincePanel Province = null!;
    ArmyPanel army = null!;
    public CharacterPanel Characters = null!;
    public DiplomacyPanel Diplomacy = null!;
    public RealmPanel Realm = null!;
    public TechniquePanel Knowledge = null!;
    PracticePicker practicePicker = null!;
    MapModeBar modes = null!;
    MessageLog log = null!;
    MainMenuPanel menu = null!;
    PanelContainer toastBox = null!;
    Label toastLabel = null!;
    double toastTime;
    readonly List<Control> modals = new();
    double refreshTimer;
    bool dirty = true;

    public bool HasModal => modals.Count > 0;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Theme = Ui.BuildTheme();

        top = new TopBar();
        AddChild(top);
        Province = new ProvincePanel();
        AddChild(Province);
        army = new ArmyPanel();
        AddChild(army);
        Characters = new CharacterPanel();
        AddChild(Characters);
        Diplomacy = new DiplomacyPanel();
        AddChild(Diplomacy);
        Realm = new RealmPanel();
        AddChild(Realm);
        modes = new MapModeBar();
        AddChild(modes);
        Knowledge = new TechniquePanel();
        AddChild(Knowledge);
        practicePicker = new PracticePicker();
        AddChild(practicePicker);
        log = new MessageLog();
        AddChild(log);
        AddChild(new TradeBar()); // markets: the good the Trade map mode shows
        menu = new MainMenuPanel();
        AddChild(menu);

        toastLabel = Ui.Text("", 15);
        toastBox = new PanelContainer { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        toastBox.AddChild(toastLabel);
        AddChild(toastBox);
    }

    public void MarkDirty() => dirty = true;

    public void ShowMode(bool inMenu)
    {
        menu.Visible = inMenu;
        top.Visible = !inMenu;
        log.Visible = !inMenu;
        MarkDirty();
    }

    public override void _Process(double delta)
    {
        refreshTimer -= delta;
        if (dirty && refreshTimer <= 0)
        {
            dirty = false;
            refreshTimer = 0.15;
            if (Main.I.Sim == null) return;
            long perf = Perf.Start();
            top.Refresh();
            Province.Refresh();
            army.Refresh();
            Characters.Refresh();
            Diplomacy.Refresh();
            Realm.Refresh();
            log.Refresh();
            menu.Refresh();
            modes.Refresh();
            Knowledge.Refresh();
            practicePicker.Refresh();
            Perf.End("hud.refresh", perf);
        }
        if (toastBox.Visible)
        {
            toastTime -= delta;
            toastBox.Modulate = new Color(1, 1, 1, (float)Math.Clamp(toastTime, 0, 1));
            if (toastTime <= 0) toastBox.Visible = false;
        }
    }

    public void Toast(string text, bool bad = false)
    {
        toastLabel.Text = text;
        toastLabel.AddThemeColorOverride("font_color", bad ? Ui.Bad : Ui.TextColor);
        toastBox.Visible = true;
        toastTime = 3.5;
        toastBox.ResetSize();
        toastBox.Position = new Vector2((GetViewportRect().Size.X - toastBox.Size.X) / 2, 58);
    }

    /// <summary>Shows content centred over a dimmed screen. The game pauses while any modal is open.</summary>
    public void OpenModal(Control content)
    {
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        center.MouseFilter = MouseFilterEnum.Ignore;
        center.AddChild(content);
        dim.AddChild(center);
        AddChild(dim);
        modals.Add(dim);
        Main.I.ModalCount = modals.Count;
    }

    public void CloseModal()
    {
        if (modals.Count == 0) return;
        var m = modals[^1];
        modals.RemoveAt(modals.Count - 1);
        m.QueueFree();
        Main.I.ModalCount = modals.Count;
        Main.I.Map.SetHighlight(Array.Empty<int>());
        MarkDirty();
    }

    public void CloseAllModals()
    {
        while (modals.Count > 0) CloseModal();
    }
}

/// <summary>Country summary, date and speed controls along the top of the screen.</summary>
public partial class TopBar : PanelContainer
{
    ColorRect swatch = null!;
    Label name = null!, manpower = null!, armyLabel = null!, wars = null!, date = null!, speed = null!;
    Button pause = null!, ruler = null!, gold = null!, realm = null!, diplomacy = null!;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        swatch = Ui.Swatch(Colors.White, 18);
        name = Ui.Text("", 17, Ui.Gold);
        gold = Ui.Btn("", FinanceDialog.Open);
        manpower = Ui.Text("", 0, null, " ");
        armyLabel = Ui.Text("", 0, null, " ");
        wars = Ui.Text("", 0, null, " ");
        date = Ui.Text("", 16, Ui.Gold);
        speed = Ui.Text("", 0, Ui.Dim, "Speed: 1-5 keys or +/-.  Pause: Space.");
        pause = Ui.Btn("Pause", () => { Main.I.TogglePause(); Main.I.Hud.MarkDirty(); });
        pause.CustomMinimumSize = new Vector2(70, 0);
        ruler = Ui.Btn("", () => Main.I.Hud.Characters.ShowRuler(Main.I.Player, toggle: true));
        realm = Ui.Btn("Realm", () => Main.I.Hud.Realm.Toggle(Main.I.Player), "Your lords: their loyalty, dues and men, and the crown's commands (R).");
        diplomacy = Ui.Btn("Diplomacy", () => Main.I.Hud.Diplomacy.Show(Main.I.Player, toggle: true));
        AddChild(Ui.Row(18,
            Ui.Row(8, swatch, name), ruler, realm, gold, manpower, armyLabel, wars, diplomacy,
            Ui.Btn("Know-how", () => Main.I.Hud.Knowledge.Show(Main.I.Player, toggle: true), "Your realm's practices, advances and what the crown can do about them."), Ui.Spacer(), date,
            Ui.Row(4, pause, Ui.Btn(" - ", () => Main.I.ChangeSpeed(-1)), speed, Ui.Btn(" + ", () => Main.I.ChangeSpeed(1))),
            ChronicleUi.TopBarButtons(),
            Ui.Btn("Menu", () => Dialogs.OpenPauseMenu(), "Save, load or quit (Esc)")));
    }

    public void Refresh()
    {
        var main = Main.I;
        var sim = main.Sim;
        date.Text = sim.Date.ToString();
        speed.Text = $"Speed {main.Speed}";
        pause.Text = main.Paused ? "Play" : "Pause";
        int pc = main.Player;
        if (pc < 0)
        {
            swatch.Color = Ui.Dim;
            name.Text = "Observer";
            ruler.Visible = false;
            diplomacy.Visible = false;
            realm.Visible = false;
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
        realm.Visible = true;
        var lords = sim.LordsOf(pc);
        int restive = lords.Count(id => sim.State.Realm.Lords[id].Loyalty < 0);
        realm.Text = restive > 0 ? $"Realm ({lords.Count} lords, {restive} restive)" : $"Realm ({lords.Count} lords)";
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
        int calls = sim.State.Diplomacy.Calls.Count(x => x.Called == pc);
        diplomacy.Visible = true;
        diplomacy.Text = calls > 0 ? $"Diplomacy ({calls} call{(calls > 1 ? "s" : "")} to arms)" : "Diplomacy";
        diplomacy.TooltipText = calls > 0 ? "Allies call us to war: answer in the diplomacy panel." : "Our alliances, truces, claims and the opinions of other courts.";
        var myWars = sim.WarsOf(pc);
        wars.Text = myWars.Count == 0 ? "At peace" : $"Wars: {myWars.Count}";
        wars.AddThemeColorOverride("font_color", myWars.Count == 0 ? Ui.Good : Ui.Bad);
        wars.TooltipText = myWars.Count == 0 ? "Not at war. Select a foreign province to declare war." : WarList(sim, myWars, pc);
    }

    static string WarList(Simulation sim, List<War> list, int pov)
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

public partial class MapModeBar : PanelContainer
{
    readonly List<Button> buttons = new();

    static readonly (MapMode Mode, string Label, string Tip)[] Modes =
    {
        (MapMode.Political, "Political", "Who owns what (F1). Stripes show occupation."),
        (MapMode.Terrain, "Terrain", "Terrain types (F2)."),
        (MapMode.Population, "Population", "Population size (F3)."),
        (MapMode.Culture, "Culture", "Largest culture in each province (F4)."),
        (MapMode.Religion, "Religion", "Largest religion in each province (F5)."),
        (MapMode.Goods, "Goods", "Trade goods produced (F6)."),
        (MapMode.Economy, "Economy", "Monthly income each province gives its owner (F7)."),
        (MapMode.Diplomacy, "Diplomacy", "Relations of your (or the selected) country (F8): green own and subjects, blue allies, light blue guarantees, " +
                                         "purple overlord, teal fighting beside us, red at war, orange truce, pink land we claim; others shaded by their opinion of us."),
        (MapMode.Supply, "Supply", "Food for armies. With an army selected: how well each province would feed it (red: hungry, green: fed). Otherwise: men each province's land feeds a month."),
        (MapMode.Devastation, "Devastation", "Land stripped by foraging, raids, sieges and battles; it recovers over years."),
        (MapMode.Disease, "Disease", "Epidemics: red where an outbreak is running, darker the more people are sick; blue where survivors of past waves are immune."),
        (MapMode.Harvest, "Harvest", "This year's harvest against a normal year: red poor, yellow normal, green good. Dark red: famine."),
        (MapMode.Climate, "Climate", "Climate of each province: from tropical rainforest and desert to oceanic, continental and tundra (map/geography.json)."),
        (MapMode.Rainfall, "Rainfall", "Rain a year: ochre is parched (under 200 mm), green moist, blue very wet (over 2000 mm)."),
        (MapMode.Trade, "Trade", "Markets and their hinterlands, and last month's trade between them (thicker lines for more value). Pick a good above to see its price against the world."),
        (MapMode.Grip, "Grip", "How firmly each province's holder runs it (F9): green firm, red loose. It falls with messenger days from the holder's seats."),
        (MapMode.Holders, "Holders", "Who holds the land (F10): the crown's domain in its country's colour, each lord's lands in a shade of it."),
        (MapMode.Technique, "Know-how", "Depth of a practice (choose which above): pale where it is little known, dark near the frontier."),
    };

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.KeepSize, 8);
        GrowHorizontal = GrowDirection.Begin;
        GrowVertical = GrowDirection.Begin;
        var row = Ui.Row(4);
        foreach (var (mode, label, tip) in Modes)
        {
            var b = Ui.Btn(label, () => Main.I.SetMapMode(mode), tip);
            b.ToggleMode = true;
            b.AddThemeFontSizeOverride("font_size", 13); // fifteen modes fit beside the message log
            buttons.Add(b);
            row.AddChild(b);
        }
        AddChild(row);
    }

    public void Refresh()
    {
        for (int i = 0; i < Modes.Length; i++) buttons[i].SetPressedNoSignal(Main.I.Map.Mode == Modes[i].Mode);
    }
}

public partial class MessageLog : PanelContainer
{
    VBoxContainer list = null!;
    int seenSerial = -1;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft, LayoutPresetMode.KeepSize, 8);
        GrowVertical = GrowDirection.Begin;
        MouseFilter = MouseFilterEnum.Pass;
        list = Ui.Column(1);
        list.CustomMinimumSize = new Vector2(440, 0);
        AddChild(list);
    }

    public void Refresh()
    {
        var sim = Main.I.Sim;
        if (sim.MessageSerial == seenSerial) return;
        seenSerial = sim.MessageSerial;
        Ui.Clear(list);
        int player = Main.I.Player;
        var shown = sim.Messages
            .Where(m => player >= 0 ? m.Countries.Contains(player) || m.Kind == MessageKind.Major : m.Kind is MessageKind.Major or MessageKind.Peace or MessageKind.War)
            .TakeLast(5).ToList();
        if (shown.Count == 0) list.AddChild(Ui.Text("No news yet.", 13, Ui.Dim));
        foreach (var m in shown)
        {
            var color = m.Kind switch
            {
                MessageKind.Good or MessageKind.Peace => Ui.Good,
                MessageKind.Bad => Ui.Bad,
                MessageKind.War => new Color(0.98f, 0.66f, 0.45f),
                MessageKind.Major => Ui.Gold,
                _ => Ui.TextColor,
            };
            var line = Ui.Text($"{new Date(m.Day).ToShort()}  {m.Text}", 12, color, m.Text);
            line.CustomMinimumSize = new Vector2(440, 0);
            line.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            list.AddChild(line);
        }
        ResetSize();
    }
}
