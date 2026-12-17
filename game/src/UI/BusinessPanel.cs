using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The realm's business (sim/Systems/Business.cs), in the right-hand dock: the items waiting for an answer, most urgent
/// first; an item's page (who asks, what, their reasons, the council's view, each answer with what its commands would do,
/// what silence brings, who handles it); the history of answered, lapsed and withdrawn business; and the delegation of
/// each kind to an officer with a standing instruction, with the pause rules for business and alerts.
/// </summary>
public partial class BusinessPanel : PanelContainer
{
    public enum Tab { Inbox, History, Delegation }

    // Wide enough for two named opinions side by side (Widgets.Opinions): a council's members on one question.
    internal const int Width = 500;
    const int TextWidth = 452;

    Tab tab;
    int item = -1;
    VBoxContainer body = null!;
    ScrollContainer scroll = null!;
    readonly Dictionary<Tab, Button> tabs = new();
    (int Version, int Day, Tab Tab, int Item, int Player, int Delegations) builtFor;
    double timer;
    bool othersWereVisible;

    public override void _Ready()
    {
        AnchorLeft = 1; AnchorRight = 1; AnchorTop = 0; AnchorBottom = 1;
        OffsetLeft = -8 - Width; OffsetRight = -8; OffsetTop = 56; OffsetBottom = -56;
        GrowHorizontal = GrowDirection.Begin;
        MouseFilter = MouseFilterEnum.Stop;

        var head = Ui.Row(6, Ui.Header("The realm's business"), Ui.Spacer());
        foreach (var (t, label, tip) in new[]
                 {
                     (Tab.Inbox, "Waiting", "Business waiting for your answer, most urgent first"),
                     (Tab.History, "History", "Business answered, lapsed or withdrawn"),
                     (Tab.Delegation, "Delegation", "Leave kinds of business to your officers; when to pause"),
                 })
        {
            var b = Ui.Btn(label, () => { tab = t; item = -1; RebuildLater(); }, tip);
            b.ToggleMode = true;
            b.AddThemeFontSizeOverride("font_size", 13);
            tabs[t] = b;
            head.AddChild(b);
        }
        head.AddChild(Ui.Btn(" x ", Close, "Close (B or Esc)"));

        body = Ui.Column(4);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        margin.AddThemeConstantOverride("margin_right", 12);
        margin.AddChild(body);
        scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        scroll.AddChild(margin);
        AddChild(Ui.Column(6, head, new HSeparator(), scroll));
        Visible = false;
    }

    public void Open(Tab t = Tab.Inbox)
    {
        tab = t;
        item = -1;
        Show();
    }

    public void ShowItem(int id)
    {
        tab = Tab.Inbox;
        item = id;
        Show();
    }

    new void Show()
    {
        // One occupant of the right-hand dock: the newer one wins.
        foreach (var p in OtherRightPanels())
            if (p.IsOpen?.Invoke() == true) p.Close?.Invoke();
        othersWereVisible = false;
        Visible = true;
        Rebuild();
    }

    public void Close() => Visible = false;

    /// <summary>Scrolls the page down by that many pixels once it is laid out (automation: --business-scroll).</summary>
    public void ScrollLater(int px) => Callable.From(() => Callable.From(() => scroll.ScrollVertical = px).CallDeferred()).CallDeferred();

    static IEnumerable<PanelSpec> OtherRightPanels() => UiRegistry.I.Panels.Where(p => p.Dock == Dock.Right && p.Id != "business");

    static bool OthersVisible() => OtherRightPanels().Any(p => p.IsOpen?.Invoke() == true);

    public override void _Process(double delta)
    {
        var main = Main.I;
        bool others = main.Sim != null && OthersVisible();
        if (Visible && others && !othersWereVisible) Visible = false;
        othersWereVisible = others;
        if (!Visible || main.Sim == null) return;
        if (main.InMenu || main.Player < 0) { Visible = false; return; }
        timer -= delta;
        if (timer > 0) return;
        timer = 0.25;
        var sim = main.Sim;
        var key = (sim.BusinessVersion, sim.State.Day, tab, item, main.Player, sim.State.Business?.Delegations.Count ?? 0);
        if (key != builtFor) Rebuild();
    }

    /// <summary>Rebuilds after the input that asked for it is handled (freeing the pressed button at once lets the click through to the map).</summary>
    void RebuildLater() => Callable.From(() => { if (GodotObject.IsInstanceValid(this) && Visible) Rebuild(); }).CallDeferred();

    void Rebuild()
    {
        var main = Main.I;
        var sim = main.Sim;
        int pc = main.Player;
        builtFor = (sim.BusinessVersion, sim.State.Day, tab, item, pc, sim.State.Business?.Delegations.Count ?? 0);
        foreach (var (t, b) in tabs) b.SetPressedNoSignal(t == tab);
        var open = sim.OpenBusiness(pc);
        tabs[Tab.Inbox].Text = open.Count > 0 ? $"Waiting {open.Count}" : "Waiting";
        Ui.Clear(body);
        if (pc < 0) return;
        switch (tab)
        {
            case Tab.Inbox:
                var it = item >= 0 ? sim.FindBusiness(item) : null;
                if (it != null) BuildItem(sim, pc, it);
                else BuildInbox(sim, pc, open);
                break;
            case Tab.History: BuildHistory(sim, pc); break;
            case Tab.Delegation: BuildDelegation(sim, pc); break;
        }
    }

    // ------------------------------------------------------------------ the inbox

    void BuildInbox(Simulation sim, int pc, List<BusinessItem> open)
    {
        if (open.Count == 0)
        {
            body.AddChild(Ui.Text("Nothing waits for your answer.", 14, Ui.Dim));
            body.AddChild(Ui.Text("Peace offers, calls to arms and loans that a lender will not renew come here, with the asker's reasons and what each answer would do.", 13, Ui.Dim, width: TextWidth));
        }
        foreach (var it in open)
        {
            var kind = sim.KindOf(it);
            int left = it.Lapses - sim.State.Day;
            var sev = kind.Severity(sim, it);
            var d = sim.DelegationOf(pc, it.Kind);
            int ac = sim.ActorCountry(it.From);
            int id = it.Id;
            var inner = Ui.Column(1,
                Ui.Row(6, Ui.Swatch(ac >= 0 ? Ui.Rgb(sim.C(ac).Color) : Ui.Dim, 12), Ui.Text(sim.ActorName(it.From), 12, Ui.Dim), Ui.Spacer(),
                    Ui.Text(BusinessUi.DaysLeft(left) + " left", 12, left <= 7 ? Ui.Bad : Ui.Dim)),
                Ui.Text(it.Title, 14, BusinessUi.SeverityColor(sev), width: TextWidth - 24));
            if (d != null)
                inner.AddChild(Ui.Text(it.DecideOn >= 0 ? $"Left to {sim.DelegateName(pc, d)}: decides {new Date(it.DecideOn).ToShort()}" : $"Left to {sim.DelegateName(pc, d)}", 12, Ui.Dim));
            body.AddChild(Clickable(inner, "Open the page: their reasons and what each answer would do", () => { item = id; RebuildLater(); }));
        }
        int transit = sim.BusinessInTransit(pc);
        if (transit > 0) body.AddChild(Ui.Text($"{transit} more on the road to our court.", 12, Ui.Dim));
    }

    // ------------------------------------------------------------------ an item's page

    void BuildItem(Simulation sim, int pc, BusinessItem it)
    {
        var kind = sim.KindOf(it);
        var main = Main.I;
        body.AddChild(Ui.Row(6, Ui.Btn("< All business", () => { item = -1; RebuildLater(); }), Ui.Spacer()));
        body.AddChild(Ui.Text(it.Status == BusinessStatus.Open ? sim.Say(kind.Title(sim, it)) : it.Title, 17, Ui.Gold, width: TextWidth));
        int ac = sim.ActorCountry(it.From);
        body.AddChild(Ui.Row(6, Ui.Swatch(ac >= 0 ? Ui.Rgb(sim.C(ac).Color) : Ui.Dim, 12),
            Ui.Text($"From {sim.ActorName(it.From)}, {new Date(it.Arrives).ToShort()}", 13, Ui.Dim)));
        if (it.Status != BusinessStatus.Open)
        {
            body.AddChild(Ui.Text(Closed(sim, it), 14, Ui.TextColor, width: TextWidth));
            Lines(it.Why.Select(l => new Breakdown.Line(l.Label, l.Value, l.Note ? Breakdown.Kind.Note : Breakdown.Kind.Add)));
            return;
        }
        int left = it.Lapses - sim.State.Day;
        body.AddChild(Ui.Text($"Answer by {new Date(it.Lapses).ToShort()}: {BusinessUi.DaysLeft(left)} left", 13, left <= 7 ? Ui.Bad : Ui.TextColor));
        body.AddChild(Ui.Text(sim.Say(kind.Body(sim, it)), 14, Ui.TextColor, width: TextWidth));
        var links = Ui.Row(6);
        int war = kind.War(sim, it);
        if (war >= 0 && sim.FindDispute(war) is { } w)
            links.AddChild(Ui.Btn("The war", () => Dialogs.OpenPeace(w.Id), $"The {w.Name}: war score, sides and our own peace terms"));
        int prov = kind.Province(sim, it);
        if (prov >= 0) links.AddChild(Ui.Btn("Show on map", () => ChronicleUi.JumpToProvince(prov)));
        if (ac >= 0 && ac != pc) links.AddChild(Ui.Btn(sim.CountryName(ac), () => main.Hud.Country.Show(ac), "Their court: opinions, alliances, truces"));
        if (links.GetChildCount() > 0) body.AddChild(links);

        Section("Their reasons");
        Lines(sim.BusinessReasons(it).Lines);

        Section("Our council's view");
        var view = new Breakdown();
        double interest = sim.BusinessInterest(it, view);
        string yes = sim.OptionLabel(it, kind.Yes);
        // One opinion now; councillors' separate opinions go side by side in the same widget (one Opinion each).
        body.AddChild(Widgets.Opinions(new[]
        {
            new Widgets.Opinion("", interest >= 0 ? $"On balance: {LowerFirst(yes)} ({Ui.Signed(interest, 0)})" : $"On balance: against ({Ui.Signed(interest, 0)})",
                interest >= 0 ? Ui.Good : Ui.Bad, view.Lines, "The terms the realm's own judgement weighs: what an AI ruler of this realm would decide by"),
        }, TextWidth));
        CounselUi.AddTo(body, sim, it, TextWidth); // a peace offer: the treasurer's and the chancellor's opinions (shadow advice)

        Section("Answers");
        for (int i = 0; i < kind.Options.Count; i++) BuildOption(sim, pc, it, i);

        Section("If no answer comes");
        var (lapse, silence) = sim.BusinessLapse(it);
        body.AddChild(Ui.Text($"On {new Date(it.Lapses).ToShort()} it lapses: {LowerFirst(sim.OptionLabel(it, lapse))}.", 13, Ui.TextColor, width: TextWidth));
        Lines(silence.Lines);

        Section("Who handles it");
        var d = sim.DelegationOf(pc, it.Kind);
        if (d == null) body.AddChild(Ui.Text("You decide. You may leave this kind of business to an officer under Delegation.", 13, Ui.Dim, width: TextWidth));
        else
        {
            var officer = sim.OfficerFor(pc, d, out var why);
            if (officer == null) body.AddChild(Ui.Text($"Left to {sim.DelegateName(pc, d)}, but {LowerFirst(why ?? "no one can act")}: it waits for you.", 13, Ui.Bad, width: TextWidth));
            else
            {
                var lean = new Breakdown();
                int choice = sim.OfficerChoice(it, kind, d, officer, lean);
                string when = it.DecideOn >= 0 ? $"decides on {new Date(it.DecideOn).ToShort()}" : "decides soon";
                body.AddChild(Ui.Text($"Left to {sim.DelegateName(pc, d)}, who {when}. As things stand: {LowerFirst(sim.OptionLabel(it, choice))}.", 13, Ui.TextColor, width: TextWidth));
                Lines(lean.Lines.Where(l => l.Kind == Breakdown.Kind.Note || l.Label.StartsWith(sim.NameOf(officer))));
            }
            body.AddChild(Ui.Btn("Change", () => { tab = Tab.Delegation; item = -1; RebuildLater(); }));
        }
    }

    void BuildOption(Simulation sim, int pc, BusinessItem it, int option)
    {
        var p = sim.PreviewBusiness(it, option);
        int id = it.Id;
        var answer = Ui.Btn(p.Label, () => Answer(id, option), p.Blocked != null ? $"Cannot: {p.Blocked}" : "Answer so: the commands below run now", p.Blocked != null);
        var head = Ui.Row(8, answer, Ui.Spacer());
        if (p.Cost is { } cost && cost > 0.5)
            head.AddChild(Ui.Text($"costs about {Ui.F(cost, 0)} gold", 13, Ui.Dim, p.CostBreakdown?.Format("Cost in gold", cost, 0)));
        var box = Ui.Column(2, head);
        foreach (var c in p.Commands)
        {
            box.AddChild(Ui.Text("• " + c.Text, 13, c.Blocked != null ? Ui.Bad : Ui.TextColor, width: TextWidth - 24));
            if (c.Breakdown != null) LinesInto(box, c.Breakdown.Lines, 16);
            if (c.Blocked != null) box.AddChild(Ui.Text("  " + c.Blocked, 12, Ui.Bad, width: TextWidth - 16));
        }
        if (p.Commands.Count == 0) box.AddChild(Ui.Text("• Nothing is done now.", 13, Ui.Dim));
        LinesInto(box, p.Notes.Lines, 8);
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", Ui.Box(new Color(0.18f, 0.15f, 0.12f, 0.9f), new Color(0.40f, 0.33f, 0.22f), 1, 4, 8, 6));
        frame.AddChild(box);
        body.AddChild(frame);
    }

    void Answer(int id, int option)
    {
        var main = Main.I;
        var r = main.Sim.Execute(new AnswerBusinessCmd(main.Player, id, option));
        main.Hud.Toast(r.Text, !r.Ok);
        main.Hud.MarkDirty();
        RebuildLater();
    }

    // ------------------------------------------------------------------ history

    void BuildHistory(Simulation sim, int pc)
    {
        var list = sim.BusinessHistoryOf(pc);
        if (list.Count == 0) body.AddChild(Ui.Text("Nothing has been answered yet.", 14, Ui.Dim));
        foreach (var it in list.Take(80))
        {
            string tip = it.Why.Count > 0
                ? "Why:\n" + string.Join("\n", it.Why.Select(l => l.Note ? "  " + l.Label : $"  {l.Label}: {Ui.Signed(l.Value, 0)}"))
                : "";
            var color = it.Status switch
            {
                BusinessStatus.Lapsed => Ui.Bad,
                BusinessStatus.Withdrawn => Ui.Dim,
                _ => Ui.TextColor,
            };
            int id = it.Id;
            var title = Ui.Btn(it.Title, () => { tab = Tab.Inbox; item = id; RebuildLater(); }, "Open the page");
            title.Flat = true;
            title.AddThemeFontSizeOverride("font_size", 13);
            title.Alignment = HorizontalAlignment.Left;
            title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            title.CustomMinimumSize = new Vector2(TextWidth - 70, 0);
            body.AddChild(Ui.Row(6, Ui.Text(new Date(it.Closed).ToShort(), 12, Ui.Dim), title));
            body.AddChild(Ui.Text("    " + Closed(sim, it), 12, color, tip, TextWidth - 10));
        }
    }

    static string Closed(Simulation sim, BusinessItem it)
    {
        string officer = sim.Ch(it.Officer) is { } o ? sim.NameOf(o) : "an officer";
        return it.Status switch
        {
            BusinessStatus.Withdrawn => $"Withdrawn: {LowerFirst(it.Outcome)}.",
            BusinessStatus.Lapsed => $"No answer came: {LowerFirst(it.Outcome)}.",
            _ => it.By switch
            {
                AnsweredBy.Officer => $"Decided by {officer}: {LowerFirst(it.Outcome)}.",
                AnsweredBy.Ai => $"Decided: {LowerFirst(it.Outcome)}.",
                _ => $"Answered: {LowerFirst(it.Outcome)}.",
            },
        };
    }

    // ------------------------------------------------------------------ delegation and pause rules

    void BuildDelegation(Simulation sim, int pc)
    {
        body.AddChild(Ui.Text("Leave a kind of business to an officer of your council with a standing instruction. He decides after a few days " +
                              "(fewer the abler he is), from the realm's interest coloured by his own temper and kin, and tells you what and why.", 13, Ui.Dim, width: TextWidth));
        var council = sim.Council(pc);
        foreach (var kind in BusinessKinds.All)
        {
            Section(kind.Name);
            var d = sim.DelegationOf(pc, kind.Id);
            // Who: yourself, an office (whoever holds it), the heir, or a named member of the council.
            var who = new OptionButton { FocusMode = FocusModeEnum.None, FitToLongestItem = false, CustomMinimumSize = new Vector2(250, 0) };
            var choices = new List<(DelegateTo To, Office Office, int Character)> { (DelegateTo.Ruler, kind.Office, -1) };
            who.AddItem("Yourself");
            foreach (var o in new[] { Office.Chancellor, Office.Treasurer, Office.Marshal })
            {
                var holder = sim.OfficeHolder(pc, o);
                who.AddItem($"The {sim.OfficeName(o)} ({(holder != null ? sim.NameOf(holder) : "vacant")})" + (o == kind.Office ? " *" : ""));
                choices.Add((DelegateTo.Office, o, -1));
            }
            var heir = sim.HeirOf(pc).Heir;
            who.AddItem($"The heir ({(heir != null ? sim.NameOf(heir) : "none")})");
            choices.Add((DelegateTo.Heir, kind.Office, -1));
            foreach (var c in council)
            {
                who.AddItem($"{sim.NameOf(c)}, {sim.AgeOf(c)}");
                choices.Add((DelegateTo.Person, kind.Office, c.Id));
            }
            int sel = d == null ? 0 : choices.FindIndex(x => x.To == d.To && (d.To != DelegateTo.Office || x.Office == d.Office) && (d.To != DelegateTo.Person || x.Character == d.Character));
            who.Selected = Math.Max(0, sel);
            who.TooltipText = $"Who handles {kind.Name.ToLowerInvariant()}. * the fitting office. The office goes to the council member best at its work.";
            var instr = new OptionButton { FocusMode = FocusModeEnum.None, Disabled = d == null };
            instr.AddItem("As he sees fit");
            instr.AddItem("Always refuse");
            if (kind.HasCost) instr.AddItem("Accept unless it costs more than");
            instr.Selected = d == null ? 0 : Math.Min(instr.ItemCount - 1, (int)d.Instruction);
            var limit = new SpinBox { MinValue = 0, MaxValue = 100000, Step = 10, Value = d?.Limit ?? 100, Visible = d is { Instruction: Instruction.AcceptUnlessCostAbove } };
            limit.CustomMinimumSize = new Vector2(110, 0);
            var k = kind;
            void Apply()
            {
                var ch = choices[Math.Max(0, who.Selected)];
                var ins = ch.To == DelegateTo.Ruler ? Instruction.AsYouSeeFit : (Instruction)Math.Max(0, instr.Selected);
                var r = sim.Execute(new DelegateBusinessCmd(pc, k.Id, ch.To, ch.Office, ch.Character, ins, limit.Value));
                Main.I.Hud.Toast(r.Text, !r.Ok);
                RebuildLater();
            }
            who.ItemSelected += _ => Apply();
            instr.ItemSelected += _ => Apply();
            limit.ValueChanged += _ => Apply();
            body.AddChild(Ui.Row(6, Ui.Text("Handled by", 13, Ui.Dim, width: 90), who));
            body.AddChild(Ui.Row(6, Ui.Text("Instruction", 13, Ui.Dim, width: 90), instr, limit, Ui.Text(limit.Visible ? "gold" : "", 13, Ui.Dim)));
            if (d != null && sim.OfficerFor(pc, d, out var why) == null)
                body.AddChild(Ui.Text($"{why}: such business waits for you.", 12, Ui.Bad, width: TextWidth));
            body.AddChild(Ui.Row(6, Ui.Text("On arrival", 13, Ui.Dim, width: 90), PauseChoice(kind.Id, $"Whether time stops when {kind.Name.ToLowerInvariant()} arrive (not when an officer handles them)")));
        }

        Section("Alerts: when to pause");
        body.AddChild(Ui.Text("Alerts are standing conditions shown under the top bar. Time stops when one appears whose rule says so.", 13, Ui.Dim, width: TextWidth));
        foreach (var src in UiRegistry.I.AlertSources)
            body.AddChild(Ui.Row(6, Ui.Text(src.Label, 13, Ui.TextColor, width: 120), PauseChoice("alert." + src.Id, $"Whether time stops when a new '{src.Label}' alert appears")));
    }

    static OptionButton PauseChoice(string key, string tip)
    {
        var b = new OptionButton { FocusMode = FocusModeEnum.None, TooltipText = tip };
        foreach (var r in new[] { PauseRule.Always, PauseRule.IfUrgent, PauseRule.Never }) b.AddItem(BusinessUi.RuleText(r), (int)r);
        b.Selected = b.GetItemIndex((int)BusinessUi.RuleFor(key));
        b.ItemSelected += i => BusinessUi.SetRule(key, (PauseRule)b.GetItemId((int)i));
        return b;
    }

    // ------------------------------------------------------------------ helpers

    static readonly StyleBoxFlat rowNormal = Ui.Box(new Color(0.19f, 0.16f, 0.12f, 0.92f), new Color(0.40f, 0.33f, 0.22f), 1, 4, 8, 5);
    static readonly StyleBoxFlat rowHover = Ui.Box(new Color(0.26f, 0.21f, 0.15f, 0.95f), Ui.Gold, 1, 4, 8, 5);

    /// <summary>A framed block that acts as a button (Godot buttons do not lay out their children).</summary>
    static PanelContainer Clickable(Control content, string tip, Action onClick)
    {
        var row = new PanelContainer { TooltipText = tip, MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        row.AddThemeStyleboxOverride("panel", rowNormal);
        row.MouseEntered += () => row.AddThemeStyleboxOverride("panel", rowHover);
        row.MouseExited += () => row.AddThemeStyleboxOverride("panel", rowNormal);
        row.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) onClick();
        };
        content.MouseFilter = MouseFilterEnum.Ignore;
        foreach (var c in content.FindChildren("*", "", true, false)) if (c is Control cc) cc.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(content);
        return row;
    }

    void Section(string title)
    {
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header(title));
    }

    void Lines(IEnumerable<Breakdown.Line> lines) => LinesInto(body, lines, 8);

    static void LinesInto(VBoxContainer box, IEnumerable<Breakdown.Line> lines, int indent)
    {
        foreach (var l in lines)
        {
            var pad = new string(' ', indent / 4);
            if (l.Kind == Breakdown.Kind.Note)
            {
                box.AddChild(Ui.Text(pad + l.Label, 12, Ui.Dim, width: TextWidth - indent));
                continue;
            }
            int dec = Math.Abs(l.Value) < 10 ? 1 : 0;
            double x = Math.Round(l.Value, dec);
            if (x == 0) x = 0; // no "-0.0"
            string v = l.Kind switch
            {
                Breakdown.Kind.Base => Ui.F(x, dec),
                Breakdown.Kind.Percent => Breakdown.SignedPct(l.Value),
                _ => Ui.Signed(x, dec),
            };
            var color = l.Kind == Breakdown.Kind.Base ? Ui.TextColor : l.Value > 0.05 ? Ui.Good : l.Value < -0.05 ? Ui.Bad : Ui.Dim;
            box.AddChild(Ui.Row(6, Ui.Text(pad + l.Label, 12, Ui.TextColor, width: TextWidth - indent - 60), Ui.Spacer(), Ui.Text(v, 12, color)));
        }
    }

    static string LowerFirst(string s) => s.Length > 1 && char.IsUpper(s[0]) && !char.IsUpper(s[1]) ? char.ToLowerInvariant(s[0]) + s[1..] : s;
}
