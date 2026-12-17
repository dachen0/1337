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
/// What the realm's business shares in the front end (sim/Systems/Business.cs). It joins the HUD through the registry
/// (one <see cref="Register"/> method): the Business panel with its top-bar button (count and time left, key B, Esc,
/// <c>--business[=n|history|delegation]</c>), the alerts bar under the top bar, and one alert source per checker of the
/// simulation (sim/Systems/Alerts.cs, the source of truth). It owns pausing for what needs an answer: the pause rules
/// by kind and severity for business and for every registered alert source, checked every frame by the alerts bar
/// (<see cref="Watch"/>); <see cref="Serial"/> is for Main's worker, to end a batch when business arrives.
/// </summary>
public static class BusinessUi
{
    static BusinessPanel? fallback;

    public static BusinessPanel Panel
    {
        get
        {
            if (UiRegistry.I.FindPanel("business")?.Node is BusinessPanel p && GodotObject.IsInstanceValid(p)) return p;
            if (fallback == null || !GodotObject.IsInstanceValid(fallback)) Main.I.Hud.AddChild(fallback = new BusinessPanel());
            return fallback;
        }
    }

    public static bool PanelOpen => Panel.Visible;

    [UiModule]
    static void Register(UiRegistry r)
    {
        r.Panel(new PanelSpec
        {
            Id = "business", Title = "The realm's business", Dock = Dock.Right, Order = 45,
            Create = () => new BusinessPanel(),
            // "--business[=n|history|delegation]" or "--panel=business:n": the inbox, its n-th item, or a tab.
            Open = OpenArg, IsOpen = () => PanelOpen, Close = () => Panel.Close(),
            Key = Key.B, Flag = "business", Button = TopBarSlot.Left, ButtonText = "Business",
            Tip = "The realm's business: what is put to you, with its reasons and what each answer would do (B).",
            ButtonLabel = ButtonLabel, ButtonTip = ButtonTip,
        });
        // The alerts bar under the top bar (a node the HUD hosts; it has no button).
        r.Panel(new PanelSpec { Id = "alerts", Title = "Alerts", Dock = Dock.Free, Order = 5, Create = () => new AlertsBar(), EscCloses = false });
        foreach (var c in AlertCheckers.All)
        {
            string id = c.Id;
            r.Alerts(new AlertSource { Id = id, Label = c.Label, Collect = (sim, pc) => sim.Alerts(pc).Where(a => a.Kind == id).Select(ToUi) });
        }
    }

    static void OpenArg(string arg)
    {
        RunDemoOnce();
        var main = Main.I;
        if (arg == "history") Panel.Open(BusinessPanel.Tab.History);
        else if (arg == "delegation") Panel.Open(BusinessPanel.Tab.Delegation);
        else if (int.TryParse(arg, out int n) && n >= 1 && main.Sim.OpenBusiness(main.Player) is { } list && n <= list.Count) Panel.ShowItem(list[n - 1].Id);
        else Panel.Open();
        if (ScrollArg() is int px and > 0) Panel.ScrollLater(px);
    }

    static string ButtonLabel(Simulation sim, int pc)
    {
        var items = sim.OpenBusiness(pc);
        if (items.Count == 0) return "Business";
        int left = items[0].Lapses - sim.State.Day;
        return $"Business {items.Count} · {(left <= 0 ? "today" : left + "d")}";
    }

    static string ButtonTip(Simulation sim, int pc)
    {
        var items = sim.OpenBusiness(pc);
        if (items.Count == 0) return "Nothing waits for an answer. The realm's business: what is put to you, with its reasons and what each answer would do (B).";
        return "Waiting for your answer (B):\n" + string.Join("\n", items.Take(12).Select(i =>
            $"  {i.Title}: {DaysLeft(i.Lapses - sim.State.Day)} left" +
            (sim.DelegationOf(pc, i.Kind) is { } d ? $" (left to {sim.DelegateName(pc, d)})" : "")));
    }

    // ------------------------------------------------------------------ colours and words

    public static Color SeverityColor(BSeverity s) => s switch
    {
        BSeverity.Urgent => Ui.Bad,
        BSeverity.Important => new Color(0.98f, 0.66f, 0.45f),
        BSeverity.Notice => Ui.Gold,
        _ => new Color(0.62f, 0.78f, 0.90f),
    };

    public static Color SeverityColor(Severity s) => s switch
    {
        Severity.Urgent => Ui.Bad,
        Severity.Warning => new Color(0.98f, 0.66f, 0.45f),
        _ => new Color(0.62f, 0.78f, 0.90f),
    };

    public static string DaysLeft(int days) => days <= 0 ? "today" : days == 1 ? "1 day" : $"{days} days";

    // ------------------------------------------------------------------ the simulation's alerts as the HUD's

    static Severity UiSeverity(BSeverity s) => s switch
    {
        BSeverity.Urgent => Severity.Urgent,
        BSeverity.Info => Severity.Info,
        _ => Severity.Warning,
    };

    static Alert ToUi(SimAlert a) => new(a.Text, UiSeverity(a.Severity))
    {
        Key = $"{a.Kind}:{a.Subject.Kind}:{a.Subject.Id}",
        Tip = a.Why is { Lines.Count: > 0 } b ? string.Join("\n", b.Lines.Take(10).Select(l => l.Kind switch
        {
            Breakdown.Kind.Note => "  " + l.Label,
            Breakdown.Kind.Base => $"  {l.Label}: {Ui.F(l.Value, 1)}",
            Breakdown.Kind.Percent => $"  {l.Label}: {Breakdown.SignedPct(l.Value)}",
            _ => $"  {l.Label}: {Ui.Signed(l.Value, 1)}",
        })) : "",
        Jump = a.Kind is "army_unpaid" or "straits" or "treasury" or "loan_due" ? UiTarget.OpenPanel("finance") : a.Subject.Kind switch
        {
            SubjectKind.Province => UiTarget.Province(a.Subject.Id),
            SubjectKind.Army => UiTarget.Army(a.Subject.Id),
            SubjectKind.Character => UiTarget.Character(a.Subject.Id),
            SubjectKind.War => UiTarget.War(a.Subject.Id),
            SubjectKind.Loan => UiTarget.OpenPanel("finance"),
            _ => UiTarget.Country(a.Subject.Id),
        },
    };

    // ------------------------------------------------------------------ settings: pause rules

    /// <summary>The player's pause rules, by kind of business ("peace_offer") and by alert source ("alert.siege"). Saved apart from the game.</summary>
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
        [ProposalOfferKind.Key] = PauseRule.Always, // as the war panel's alert for offers did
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

    /// <summary>The rule for a kind of business or an alert source ("alert.&lt;id&gt;"); another system's source pauses by default if its alerts say so.</summary>
    public static PauseRule RuleFor(string key, bool pauseByDefault = false) =>
        Current.Pause.TryGetValue(key, out var r) ? r : defaults.TryGetValue(key, out var d) ? d : pauseByDefault ? PauseRule.Always : PauseRule.Never;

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
    static bool Pauses(PauseRule r, Severity s) => r == PauseRule.Always || (r == PauseRule.IfUrgent && s >= Severity.Urgent);

    // ------------------------------------------------------------------ pausing

    static Simulation? seenSim;
    static int seenArrival, seenAlert;
    /// <summary>Keys of the other systems' alerts seen so far, by source (theirs have no serials).</summary>
    static readonly Dictionary<string, HashSet<string>> seenKeys = new();
    static HashSet<string>? ownSources;

    /// <summary>
    /// A number that changes whenever business arrives or an alert of the simulation is new (the worker reads it to end
    /// its batch early; <see cref="CheckPause"/> then decides on the main thread).
    /// </summary>
    public static int Serial(Simulation s) => s.BusinessSerial + s.AlertSerial;

    /// <summary>
    /// Announces the business that arrived and the alerts that are new since the last call, and says whether the pause
    /// rules stop time for any of them. When an item stops time, the panel opens on it (not a modal: the map stays usable).
    /// </summary>
    public static bool CheckPause(Simulation sim, int pc)
    {
        ownSources ??= AlertCheckers.All.Select(c => c.Id).ToHashSet();
        bool fresh = !ReferenceEquals(sim, seenSim) || pc < 0;
        if (fresh)
        {
            seenSim = sim;
            seenArrival = sim.BusinessSerial;
            seenAlert = sim.AlertSerial;
            seenKeys.Clear();
        }
        bool pause = false;
        int open = -1;
        if (!fresh)
        {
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
        }
        seenArrival = sim.BusinessSerial;
        seenAlert = sim.AlertSerial;
        if (pc >= 0)
        {
            // The other systems' alert sources: new keys, by each source's rule.
            foreach (var src in UiRegistry.I.AlertSources)
            {
                if (ownSources.Contains(src.Id)) continue;
                if (!seenKeys.TryGetValue(src.Id, out var seen)) seenKeys[src.Id] = seen = new HashSet<string>();
                foreach (var a in src.Collect(sim, pc))
                {
                    if (!seen.Add(a.Key) || fresh || !Pauses(RuleFor("alert." + src.Id, a.PauseByDefault), a.Severity)) continue;
                    pause = true;
                    if (open < 0) Main.I.Hud.Toast(a.Text, a.Severity >= Severity.Warning);
                }
            }
        }
        if (open >= 0) Panel.ShowItem(open);
        return pause;
    }

    /// <summary>Whether a peace offer is waiting as business (the old modal is not opened for it).</summary>
    public static bool ShowsOffer(PeaceOffer o)
    {
        var sim = Main.I.Sim;
        return sim.State.Business?.Open.Any(i => i.Kind == PeaceOfferKind.Key && i.Int(0) == o.Id) == true;
    }

    /// <summary>
    /// Every frame (from the alerts bar, which the HUD hosts): stops time when the pause rules say so. Main's own checks
    /// run first; this needs no hook in Main.
    /// </summary>
    public static void Watch()
    {
        var main = Main.I;
        if (main.Sim == null || main.InMenu) return;
        if (CheckPause(main.Sim, main.Player) && !main.Paused)
        {
            main.Paused = true;
            main.Hud.MarkDirty();
        }
    }

    // ------------------------------------------------------------------ automation

    static bool? demo;

    static bool HasArg(string flag) => OS.GetCmdlineUserArgs().Contains(flag);

    static int? ScrollArg()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
            if (a.StartsWith("--business-scroll=") && int.TryParse(a[(a.IndexOf('=') + 1)..], out int px)) return px;
        return null;
    }

    /// <summary>--business-demo, once the game runs (before the panel opens on an item).</summary>
    public static void RunDemoOnce()
    {
        demo ??= HasArg("--business-demo") || HasArg("--counsel-demo");
        if (demo != true || Main.I.Sim == null || Main.I.InMenu) return;
        demo = false;
        Demo();
    }

    /// <summary>
    /// For screenshots: a neighbour declares war on the player and offers peace for a province and tribute, a court
    /// further off proposes an alliance, and the player guarantees a realm that is then attacked, so a peace offer, a
    /// proposal and a call to arms wait in the inbox.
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
            // --counsel-demo: the enemy holds the seat of one of our lords nearest it and asks for it (court.md's first case).
            if (HasArg("--counsel-demo") && sim.ProvincesOf(pc).Where(p => sim.HolderOf(p) is { } l && l.Seat == p)
                    .OrderBy(p => sim.ProvincesOf(enemy).Min(q => sim.Map.CenterDistance(p, q))).FirstOrDefault(-1) is int seat and >= 0)
            {
                sim.SetController(seat, enemy);
                tries.Add(new OfferPeaceCmd(enemy, war.Id, enemy, new[] { seat }, 0));
            }
            if (near >= 0) tries.Add(new OfferPeaceCmd(enemy, war.Id, enemy, new[] { near }, 0, TributeYears: 3));
            tries.Add(new OfferPeaceCmd(enemy, war.Id, enemy, Array.Empty<int>(), Math.Floor(Math.Max(0, sim.C(pc).Treasury) / 2), TributeYears: 3));
            tries.Add(new OfferPeaceCmd(enemy, war.Id, enemy, Array.Empty<int>(), 0));
            foreach (var t in tries) if (sim.Execute(t).Ok) break;
        }
        // A court further off proposes an alliance (a proposal, diplomacy's record).
        foreach (int n in sim.SecondNeighbours(pc))
            if (n != enemy && !sim.IsPlayer(n) && sim.Execute(new ProposeAllianceCmd(n, pc, AllianceKind.Defensive)).Ok) break;
        foreach (int n in sim.Neighbours(pc).Concat(sim.SecondNeighbours(pc)))
        {
            if (n == enemy || sim.AtWar(n, pc) || !sim.Execute(new GuaranteeCmd(pc, n)).Ok) continue;
            int attacker = sim.NeighborCountries(n).FirstOrDefault(x => x != pc && x != enemy && !sim.IsPlayer(x) && sim.CannotDeclareWar(x, n) == null, -1);
            if (attacker >= 0 && sim.Execute(new DeclareWarCmd(attacker, n)).Ok) break;
        }
        Main.I.Hud.MarkDirty();
    }
}
