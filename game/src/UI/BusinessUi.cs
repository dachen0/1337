using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using Sim;
using Sim.State;
using BSeverity = Sim.State.Severity;
using SimAlert = Sim.Alert;

namespace Game;

/// <summary>When the game pauses for an item of business or an alert of a kind: always, only when it is urgent, or never.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PauseRule { Never = 0, IfUrgent = 1, Always = 2 }

/// <summary>
/// What the realm's business shares in the front end (sim/Systems/Business.cs): the top-bar button (key B, Escape, the
/// automation flags), the panel and the alerts bar (built on first use), the pause rules by kind and severity, which
/// decide when time stops for something that needs an answer, and the jumps from an alert to what it is about.
/// The only things the HUD needs to know are <see cref="TopBarButton"/>, <see cref="CheckPause"/> and <see cref="Serial"/>.
/// </summary>
public static class BusinessUi
{
    static BusinessPanel? panel;

    public static bool PanelOpen => panel != null && GodotObject.IsInstanceValid(panel) && panel.Visible;

    public static BusinessPanel Panel
    {
        get
        {
            if (panel == null || !GodotObject.IsInstanceValid(panel)) Main.I.Hud.AddChild(panel = new BusinessPanel());
            return panel;
        }
    }

    /// <summary>The top bar's "Business" button; it also puts the alerts bar under the top bar.</summary>
    public static Control TopBarButton() => new BusinessButton();

    public static void Toggle()
    {
        if (PanelOpen) Panel.Close();
        else Panel.Open();
    }

    // ------------------------------------------------------------------ colours and words

    public static Color SeverityColor(BSeverity s) => s switch
    {
        BSeverity.Urgent => Ui.Bad,
        BSeverity.Important => new Color(0.98f, 0.66f, 0.45f),
        BSeverity.Notice => Ui.Gold,
        _ => new Color(0.62f, 0.78f, 0.90f),
    };

    public static string DaysLeft(int days) => days <= 0 ? "today" : days == 1 ? "1 day" : $"{days} days";

    // ------------------------------------------------------------------ settings: pause rules

    /// <summary>The player's pause rules, by kind of business ("peace_offer") and by alert ("alert.siege"). Saved apart from the game.</summary>
    public sealed class Settings
    {
        public Dictionary<string, PauseRule> Pause { get; set; } = new();
    }

    static Settings? settings;
    static string SettingsFile => ProjectSettings.GlobalizePath("user://business.json");

    /// <summary>Defaults: what needs an answer soon stops time; standing conditions only when they are urgent or a war begins.</summary>
    static readonly Dictionary<string, PauseRule> defaults = new()
    {
        [PeaceOfferKind.Key] = PauseRule.Always,
        [CallToArmsKind.Key] = PauseRule.Always,
        [LoanDueKind.Key] = PauseRule.IfUrgent,
        ["alert.war_on_us"] = PauseRule.Always,
        ["alert.siege"] = PauseRule.IfUrgent,
        ["alert.occupied"] = PauseRule.IfUrgent,
        ["alert.army_unpaid"] = PauseRule.Never,
    };

    public static Settings Current
    {
        get
        {
            if (settings != null) return settings;
            try
            {
                if (File.Exists(SettingsFile)) settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(SettingsFile));
            }
            catch (Exception e) { GD.PushWarning($"Ignoring unreadable business settings: {e.Message}"); }
            return settings ??= new Settings();
        }
    }

    public static PauseRule RuleFor(string key) =>
        Current.Pause.TryGetValue(key, out var r) ? r : defaults.GetValueOrDefault(key, PauseRule.Never);

    public static void SetRule(string key, PauseRule rule)
    {
        Current.Pause[key] = rule;
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SettingsFile)!);
            File.WriteAllText(SettingsFile, JsonSerializer.Serialize(Current));
        }
        catch (Exception e) { GD.PushWarning($"Could not save business settings: {e.Message}"); }
    }

    public static string RuleText(PauseRule r) => r switch
    {
        PauseRule.Always => "Pause",
        PauseRule.IfUrgent => "Pause if urgent",
        _ => "Do not pause",
    };

    static bool Pauses(PauseRule r, BSeverity s) => r == PauseRule.Always || (r == PauseRule.IfUrgent && s >= BSeverity.Urgent);

    // ------------------------------------------------------------------ pausing

    static Simulation? seenSim;
    static int seenArrival, seenAlert;

    /// <summary>
    /// A number that changes whenever business arrives or an alert is new (the worker reads it to end its batch early;
    /// <see cref="CheckPause"/> then decides on the main thread).
    /// </summary>
    public static int Serial(Simulation s) => s.BusinessSerial + s.AlertSerial;

    /// <summary>
    /// Announces the business that arrived and the alerts that are new since the last call, and says whether the pause
    /// rules stop time for any of them. When an item stops time, the panel opens on it (not a modal: the map stays usable).
    /// </summary>
    public static bool CheckPause(Simulation sim, int pc)
    {
        if (!ReferenceEquals(sim, seenSim) || pc < 0)
        {
            seenSim = sim;
            seenArrival = sim.BusinessSerial;
            seenAlert = sim.AlertSerial;
            return false;
        }
        bool pause = false;
        int open = -1;
        foreach (var a in sim.BusinessArrivals)
        {
            if (a.Serial <= seenArrival || a.Country != pc) continue;
            var it = sim.FindBusiness(a.Item);
            if (it == null || it.Status != BusinessStatus.Open) continue;
            Main.I.Hud.Toast($"{it.Title}: answer within {DaysLeft(it.Lapses - sim.State.Day)} (Business)", a.Severity >= BSeverity.Important);
            if (Pauses(RuleFor(it.Kind), a.Severity) && sim.DelegationOf(pc, it.Kind) == null)
            {
                pause = true;
                if (open < 0) open = it.Id;
            }
        }
        foreach (var (serial, alert) in sim.NewAlerts)
        {
            if (serial <= seenAlert || !Pauses(RuleFor("alert." + alert.Kind), alert.Severity)) continue;
            pause = true;
            if (open < 0) Main.I.Hud.Toast(alert.Text, alert.Severity >= BSeverity.Important);
        }
        seenArrival = sim.BusinessSerial;
        seenAlert = sim.AlertSerial;
        if (open >= 0) Panel.ShowItem(open);
        return pause;
    }

    // ------------------------------------------------------------------ jumps

    /// <summary>Shows what an alert is about: the province, the army, the person, the treasury, the war or the realm.</summary>
    public static void Jump(SimAlert a)
    {
        var main = Main.I;
        var sim = main.Sim;
        if (a.Kind is "army_unpaid" or "straits" or "treasury" or "loan_due") { FinanceDialog.Open(); return; }
        switch (a.Subject.Kind)
        {
            case SubjectKind.Province: ChronicleUi.JumpToProvince(a.Subject.Id); break;
            case SubjectKind.Army:
                if (sim.FindArmy(a.Subject.Id) is { } army)
                {
                    ChronicleUi.JumpToProvince(army.Location);
                    main.SelectArmy(army.Id);
                }
                break;
            case SubjectKind.Character: main.Hud.Characters.Show(a.Subject.Id); break;
            case SubjectKind.Loan: FinanceDialog.Open(); break;
            case SubjectKind.War: if (sim.FindWar(a.Subject.Id) != null) Dialogs.OpenPeace(a.Subject.Id); break;
            case SubjectKind.Country: main.Hud.Diplomacy.Show(a.Subject.Id); break;
        }
    }

    // ------------------------------------------------------------------ automation

    /// <summary>
    /// For screenshots: a neighbour declares war on the player and offers peace for a province and tribute, and the player
    /// guarantees a realm that is then attacked, so a peace offer and a call to arms wait in the inbox.
    /// </summary>
    public static void Demo()
    {
        var sim = Main.I.Sim;
        int pc = Main.I.Player;
        if (pc < 0) return;
        int enemy = sim.NeighborCountries(pc).FirstOrDefault(n => sim.CannotDeclareWar(n, pc) == null && !sim.IsPlayer(n), -1);
        if (enemy >= 0 && sim.Execute(new DeclareWarCmd(enemy, pc)).Ok && sim.WarBetween(enemy, pc) is { } war)
        {
            int near = sim.ProvincesOf(pc).Where(p => p != sim.C(pc).Capital)
                .OrderBy(p => sim.ProvincesOf(enemy).Min(q => sim.Map.CenterDistance(p, q))).FirstOrDefault(-1);
            var tries = new List<OfferPeaceCmd>();
            if (near >= 0) tries.Add(new OfferPeaceCmd(enemy, war.Id, enemy, new[] { near }, 0, TributeYears: 3));
            tries.Add(new OfferPeaceCmd(enemy, war.Id, enemy, Array.Empty<int>(), Math.Floor(Math.Max(0, sim.C(pc).Treasury) / 2), TributeYears: 3));
            tries.Add(new OfferPeaceCmd(enemy, war.Id, enemy, Array.Empty<int>(), 0));
            foreach (var t in tries) if (sim.Execute(t).Ok) break;
        }
        foreach (int n in sim.Neighbours(pc).Concat(sim.SecondNeighbours(pc)))
        {
            if (n == enemy || sim.AtWar(n, pc) || !sim.Execute(new GuaranteeCmd(pc, n)).Ok) continue;
            int attacker = sim.NeighborCountries(n).FirstOrDefault(x => x != pc && x != enemy && !sim.IsPlayer(x) && sim.CannotDeclareWar(x, n) == null, -1);
            if (attacker >= 0 && sim.Execute(new DeclareWarCmd(attacker, n)).Ok) break;
        }
        Main.I.Hud.MarkDirty();
    }
}

/// <summary>"Business 2 · 12 days": the count of items waiting and the time left on the most urgent; opens the panel (B).</summary>
public partial class BusinessButton : Button
{
    string? open;
    bool demo;
    int scrollBy;
    double timer;
    (int Version, int Day, int Player) shownFor = (-1, -1, -2);

    public override void _Ready()
    {
        Text = "Business";
        FocusMode = FocusModeEnum.None;
        TooltipText = "The realm's business: what is put to you, with its reasons and what each answer would do (B).";
        Pressed += BusinessUi.Toggle;
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            // --business opens the inbox; --business=<n> the n-th item waiting; --business=history|delegation a tab.
            if (arg == "--business" || arg.StartsWith("--business=")) open = arg.Contains('=') ? arg[(arg.IndexOf('=') + 1)..] : "";
            if (arg == "--business-demo") demo = true;
            if (arg.StartsWith("--business-scroll=")) scrollBy = int.Parse(arg[(arg.IndexOf('=') + 1)..]);
        }
        // The alerts bar sits under the top bar; added once the HUD has finished building.
        Callable.From(() => Main.I.Hud.AddChild(new AlertsBar())).CallDeferred();
    }

    public override void _Process(double delta)
    {
        var main = Main.I;
        if (main.Sim == null) return;
        if (demo && !main.InMenu)
        {
            demo = false;
            BusinessUi.Demo();
        }
        if (open != null && !main.InMenu)
        {
            var o = open;
            open = null;
            if (o == "history") BusinessUi.Panel.Open(BusinessPanel.Tab.History);
            else if (o == "delegation") BusinessUi.Panel.Open(BusinessPanel.Tab.Delegation);
            else if (int.TryParse(o, out int n) && n >= 1 && main.Sim.OpenBusiness(main.Player) is { } list && n <= list.Count) BusinessUi.Panel.ShowItem(list[n - 1].Id);
            else BusinessUi.Panel.Open();
            if (scrollBy > 0) BusinessUi.Panel.ScrollLater(scrollBy);
        }
        timer -= delta;
        if (timer > 0) return;
        timer = 0.25;
        var sim = main.Sim;
        int pc = main.Player;
        Visible = pc >= 0;
        var key = (sim.BusinessVersion, sim.State.Day, pc);
        if (pc < 0 || key == shownFor) return;
        shownFor = key;
        var items = sim.OpenBusiness(pc);
        if (items.Count == 0)
        {
            Text = "Business";
            RemoveThemeColorOverride("font_color");
            TooltipText = "Nothing waits for an answer. The realm's business: what is put to you, with its reasons and what each answer would do (B).";
            return;
        }
        int left = items[0].Lapses - sim.State.Day;
        Text = $"Business {items.Count} · {(left <= 0 ? "today" : left + "d")}";
        var worst = items.Max(i => sim.KindOf(i).Severity(sim, i));
        AddThemeColorOverride("font_color", left <= 7 ? Ui.Bad : BusinessUi.SeverityColor(worst));
        TooltipText = "Waiting for your answer (B):\n" + string.Join("\n", items.Take(12).Select(i =>
            $"  {i.Title}: {BusinessUi.DaysLeft(i.Lapses - sim.State.Day)} left" +
            (sim.DelegationOf(pc, i.Kind) != null ? $" (left to {sim.DelegateName(pc, sim.DelegationOf(pc, i.Kind)!)})" : "")));
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k || k.CtrlPressed || k.AltPressed || k.MetaPressed) return;
        var main = Main.I;
        if (main.Sim == null || main.InMenu || main.ModalCount > 0 || main.Player < 0) return;
        switch (k.Keycode)
        {
            case Key.B: BusinessUi.Toggle(); break;
            case Key.Escape when BusinessUi.PanelOpen: BusinessUi.Panel.Close(); break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }
}
