using Godot;
using Sim;
using Sim.Data;
using Sim.State;

namespace Game;

/// <summary>
/// Assemblies and consent (docs/design/assemblies.md): the assembly panel (estates with their weight, mood and reasons;
/// grievances; promises; grants being collected; past sessions; for the player, the ask with a preview of each
/// estate's likely answer and what would move it, and the petitions to answer), a line in the country panel, the
/// Assemblies map mode and an alert when petitions await an answer. Opened with G, the top bar, or
/// "--panel=assembly[:TAG]".
/// </summary>
public partial class AssemblyPanel : PanelContainer, IHudPanel
{
    public static AssemblyPanel I => (AssemblyPanel)UiRegistry.I.FindPanel("assembly")!.Node!;

    [UiModule]
    static void Register(UiRegistry r)
    {
        r.Panel(new PanelSpec
        {
            Id = "assembly", Title = "Assembly", Dock = Dock.Right, Order = 36, EscCloses = false,
            Create = () => new AssemblyPanel(),
            Open = arg => I.Open(UiArgs.Country(arg)),
            IsOpen = () => I.Visible,
            Close = () => I.Close(),
            Toggle = () => { if (Main.I.Player >= 0) I.Toggle(Main.I.Player); },
            Key = Key.G, Button = TopBarSlot.Left, ButtonText = "Assembly", Flag = "assembly",
            Tip = "Your assembly: the estates, their grievances and grants; ask for a grant and answer their petitions (G).",
            ButtonLabel = (sim, pc) =>
            {
                var a = sim.AssemblyOf(pc);
                if (a == null) return "Assembly";
                var s = sim.FindSession(a.Session);
                if (s == null) return sim.Data.Assemblies.Kinds.TryGet(a.Kind, out var k) ? k.Name : "Assembly";
                int open = s.Status == SessionStatus.Answered ? sim.PetitionsOf(s).Count(p => p.Status == PetitionStatus.Open) : 0;
                return open > 0 ? $"Assembly ({open} petitions)" : s.Status == SessionStatus.Sitting ? "Assembly (sitting)" : "Assembly (summoned)";
            },
        });
        r.Alerts(new AlertSource
        {
            Id = "assembly", Label = "Petitions of the estates",
            Collect = (sim, pc) =>
            {
                var a = sim.AssemblyOf(pc);
                var s = a != null ? sim.FindSession(a.Session) : null;
                if (s == null || s.Status != SessionStatus.Answered) return Array.Empty<Alert>();
                int open = sim.PetitionsOf(s).Count(p => p.Status == PetitionStatus.Open);
                return new[]
                {
                    new Alert($"The {sim.Data.Assemblies.Kinds.All[sim.Data.Assemblies.Kinds.IndexOf(a!.Kind)].Name} has answered: {open} petitions await yours", Severity.Warning)
                    {
                        Key = $"assembly:{s.Id}", PauseByDefault = true, Jump = UiTarget.OpenPanel("assembly"),
                        Tip = "The estates have answered the crown's ask and tied petitions to their grant. Unanswered petitions lapse, refused.",
                    },
                };
            },
        });
        r.Section(new SectionSpec
        {
            Id = "assembly", Host = SectionHost.Country, Tab = Tabs.Realm, Order = 300,
            Visible = x => x.Sim.AssemblyOf(x.Id) != null,
            Signature = x => x.Sim.RealmVersion,
            Build = (body, x) => CountryRows(body, x.Sim, x.Id),
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Assemblies", Label = "Assemblies", Group = MapGroups.Realm, Order = 170, Depends = MapDeps.None,
            Tip = "Each realm's assembly by the depth of its practice: red withered, green holding the purse; grey where the crown taxes by right.",
            RepaintKey = s => s.State.Assemblies == null ? 0 : s.Date.Year * 100000L + s.State.Assemblies.Sittings,
            Color = (x, p) => MapColor(x.Sim, p),
            Legend = x => LegendSpec.Scale("Depth of the assembly", d => Ui.Gradient(d / 0.8), "0: no longer summoned", "0.8: holds the purse",
                "Grey: no assembly. Thresholds: 0.15 summoned, 0.3 regular, 0.6 holds the purse."),
        });
    }

    static Color MapColor(Simulation sim, int p)
    {
        int o = sim.State.Provinces[p].Owner;
        if (o < 0) return MapView.Unowned;
        var a = sim.AssemblyOf(o);
        return a == null ? new Color(0.35f, 0.35f, 0.35f) : Ui.Gradient(a.Depth / 0.8);
    }

    static void CountryRows(VBoxContainer body, Simulation sim, int c)
    {
        var a = sim.AssemblyOf(c);
        if (a == null) return;
        var k = sim.KindOf(a);
        string last = a.LastGrant >= 0 ? $"last grant {new Date(a.LastGrant).Year}" : "no grant yet";
        body.AddChild(Ui.Row(6, Ui.Text(k.Name, 13, Ui.Dim),
            Ui.Text($"{Simulation.StageNames[a.Stage]} (depth {Ui.F(a.Depth, 2)}), {last}", 13, StageColor(a.Stage), k.Description),
            Ui.Spacer(), Ui.Btn("Open", () => I.Open(c), "The assembly: estates, grievances, grants")));
    }

    static Color StageColor(int stage) => stage switch { 0 => Ui.Bad, 1 => Ui.TextColor, 2 => Ui.Good, _ => Ui.Gold };

    // ------------------------------------------------------------------ the panel

    VBoxContainer body = null!;
    int country = -1;
    (int Country, int Version, int Day, int Ask) builtFor = (-2, -1, -1, -1);
    // The ask being built (player).
    double subsidies = 2, tenths;
    string form = "movables";
    bool perpetual;
    readonly SortedSet<string> offered = new(StringComparer.Ordinal);
    int askVersion;

    public override void _Ready()
    {
        AnchorLeft = 1; AnchorRight = 1; AnchorTop = 0; AnchorBottom = 1;
        OffsetLeft = -8 - 490; OffsetRight = -8; OffsetTop = 56; OffsetBottom = -56;
        GrowHorizontal = GrowDirection.Begin;
        body = Ui.Column(4);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        margin.AddThemeConstantOverride("margin_right", 14);
        margin.AddChild(body);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(margin);
        AddChild(scroll);
        Visible = false;
    }

    public void Open(int countryId)
    {
        if (countryId < 0) return;
        if (country != countryId) { offered.Clear(); perpetual = false; }
        country = countryId;
        Visible = true;
        builtFor = (-2, -1, -1, -1);
        Main.I.Hud.MarkDirty();
    }

    public void Toggle(int countryId)
    {
        if (Visible && country == countryId) Close();
        else Open(countryId);
    }

    public void Close() => Visible = false;

    void AskChanged()
    {
        askVersion++;
        Main.I.Hud.MarkDirty();
    }

    public void Refresh()
    {
        var main = Main.I;
        if (main.InMenu) { Visible = false; return; }
        if (!Visible) return;
        var sim = main.Sim;
        if (country < 0 || country >= sim.State.Countries.Count || !sim.C(country).Alive) { Close(); return; }
        var key = (country, sim.RealmVersion, sim.State.Day / 10, askVersion);
        if (key == builtFor) return;
        builtFor = key;
        Ui.Clear(body);
        Build(sim);
    }

    void Build(Simulation sim)
    {
        var main = Main.I;
        var c = sim.C(country);
        bool mine = main.Player == country;
        body.AddChild(Ui.Row(8, Ui.Swatch(Ui.Rgb(c.Color), 16),
            Ui.Text(sim.AssemblyOf(country) is { } aa ? $"The {sim.AssemblyName(aa)}" : $"{c.Name}: no assembly", 18, Ui.Gold), Ui.Spacer(), Ui.Btn(" x ", Close, "Close")));
        if (!sim.AssembliesOn) { body.AddChild(Ui.Text("Assemblies are off in this game.", 13, Ui.Dim)); return; }
        var a = sim.AssemblyOf(country);
        if (a == null)
        {
            body.AddChild(Ui.Text($"{sim.RealmType(country).Name}: the crown raises war taxes by right, without asking (the realm's war rate of dues).", 13, Ui.Dim, width: 450));
            return;
        }
        var k = sim.KindOf(a);
        body.AddChild(Ui.Text(k.Description, 13, Ui.Dim, width: 450));

        // The practice.
        var ub = new Breakdown();
        double use = sim.AssemblyUse(a, ub);
        double next = sim.NextDepth(a.Depth, use);
        string depthTip = $"Depth of the practice, 0..1: how far grants are the realm's custom, collected and accounted for by the estates.\n" +
                          $"It rises with use and withers without it: each year d += {Ui.F(sim.Data.Assemblies.Rules.DepthGain, 2)}·u·(1 − d) − {Ui.F(sim.Data.Assemblies.Rules.DepthDecay, 2)}·d·(1 − u).\n" +
                          ub.Format("Use u", use, 2) +
                          $"\n  (a grant collected by the estates' own men counts {Ui.F(sim.Data.Assemblies.Rules.UseEstates, 1)}, by royal receivers {Ui.F(sim.Data.Assemblies.Rules.UseCrown, 1)}, by the lords {Ui.F(sim.Data.Assemblies.Rules.UseLords, 1)}," +
                          $" a meeting that grants nothing {Ui.F(sim.Data.Assemblies.Rules.UseNoGrant, 1)}, a levy without consent {Ui.F(sim.Data.Assemblies.Rules.UseLevy, 0)}; a tax for ever nothing)" +
                          $"\nNext year: {Ui.F(next, 2)}.\n\nDepth raises collection (0.6 + 0.35·d), makes grievances weigh more, makes taxing without consent dearer and a tax for ever harder; " +
                          "from 0.3 the estates guarantee the crown's debts and may name treasurers of war; from 0.5 they accept a new assessment; at 0.6 they hold the purse.";
        double eff = sim.CollectionEfficiency(a, new Ask());
        var promises = a.Promises.Where(p => p.Until > sim.State.Day).Select(p =>
            $"{(sim.Data.Assemblies.Concessions.TryGet(p.Kind, out var cd) ? cd.Name : p.Kind)} until {new Date(p.Until).Year}").ToList();
        var cells = new List<Control>
        {
            Ui.Text("Practice"), Ui.Text($"{Simulation.StageNames[a.Stage]}: depth {Ui.F(a.Depth, 2)} ({(next >= a.Depth ? "rising" : "falling")})", 0, StageColor(a.Stage), depthTip),
            Ui.Text("Collected by"), Ui.Text(Simulation.CollectorName(a.Collector), 0, null,
                $"Of what taxpayers pay, {Ui.Pct(eff)} reaches the treasury now (0.6 + 0.35 × depth" + (a.Collector == Collector.Estates ? ")." : a.Collector == Collector.Crown ? ", × the crown's grip)." : ", × each lord's compliance).")),
            Ui.Text("A subsidy"), Ui.Text($"{Ui.F(a.Quota, 0)} gold", 0, null,
                $"A standard subsidy brings {Ui.F(a.Quota, 0)} gold: the quota assessed in {new Date(a.AssessedDay).Year} ({Ui.Pct(sim.Data.Assemblies.Rules.SubsidyShare)} of a year's output then). " +
                $"It stays frozen until a new assessment, which the estates accept only from depth {Ui.F(sim.Data.Assemblies.Rules.ReassessDepth, 1)}."),
            Ui.Text("Last met"), Ui.Text(a.LastMet >= 0 ? $"{new Date(a.LastMet)}" + (a.LastGrant >= 0 ? $"; last grant {new Date(a.LastGrant).Year}" : "") : "Not since the reign began"),
            Ui.Text("Record"), Ui.Text($"{a.Sittings} sittings, {a.Grants} grants, {a.Refusals} refusals, {a.Levies} levies without consent, {a.Broken} promises broken", 13),
        };
        if (promises.Count > 0) { cells.Add(Ui.Text("Promises")); cells.Add(Ui.Text(string.Join("; ", promises), 13, null, "Breaking one costs every lord's loyalty (\"The king broke his word\", −15) and becomes the estates' grievance.", 320)); }
        if (a.Perpetual >= 0 && sim.FindGrant(a.Perpetual) is { } pg) { cells.Add(Ui.Text("For ever")); cells.Add(Ui.Text($"{sim.GrantName(pg)}: {Ui.F(pg.LastNet, 1)} a month", 13, Ui.Gold)); }
        body.AddChild(Grid(2, cells.ToArray()));

        var session = sim.FindSession(a.Session);
        if (session != null) BuildSession(sim, a, session, mine);

        // The ask (the player's) and every estate's likely answer to it.
        var ask = new Ask { Subsidies = subsidies, Tenths = k.ClergyTenths ? tenths : 0, Form = form, Perpetual = perpetual, Concessions = offered.ToList() };
        var f = sim.ForecastAsk(country, ask);
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header(mine ? "Ask for a grant" : "The estates"));
        if (mine && session == null) BuildAskControls(sim, a, k);
        if (f != null) BuildForecast(sim, a, f, mine && session == null);

        BuildGrievances(sim, a);
        BuildGrants(sim, a);
        BuildHistory(sim, a);
    }

    void BuildSession(Simulation sim, Assembly a, AssemblySession s, bool mine)
    {
        var main = Main.I;
        body.AddChild(new HSeparator());
        string status = s.Status switch
        {
            SessionStatus.Summoned => $"Summoned to {sim.ProvinceName(s.Place)}: opens {new Date(s.Opens)}, answers about {new Date(s.Decides)}",
            SessionStatus.Sitting => $"Sitting at {sim.ProvinceName(s.Place)} since {new Date(s.Opens)}: answers about {new Date(s.Decides)}",
            SessionStatus.Answered => $"Answered on {new Date(s.Decides)}",
            _ => "Over",
        };
        body.AddChild(Ui.Header("The session"));
        body.AddChild(Ui.Text($"{status}. The crown asked {sim.AskText(a, s.Ask)}.", 13, null, width: 450));
        if (s.Status != SessionStatus.Answered) return;
        string answer = s.Answer switch
        {
            AssemblyAnswer.Full => "They grant all the crown asked.",
            AssemblyAnswer.Part => $"They grant {Ui.Pct(s.Share)} of it.",
            AssemblyAnswer.Conditions => $"They grant {Ui.Pct(s.Share)} of it, and {Ui.Pct(Math.Min(1, s.ConditionalShare))} if their conditions are granted.",
            _ => "They refuse.",
        };
        body.AddChild(Ui.Text(answer, 14, s.Answer == AssemblyAnswer.Refused ? Ui.Bad : Ui.Gold));
        foreach (var e in s.Estates.Where(e => e.Vote > 0 || e.TenthShare >= 0))
            body.AddChild(Ui.Text($"  {e.Name}: {Ui.Pct(e.Share)}" + (e.ShareWithPetitions > e.Share + 0.005 ? $" ({Ui.Pct(e.ShareWithPetitions)} with their petitions)" : "") +
                                  (e.TenthShare >= 0 && s.Ask.Tenths > 0 ? $"; tenths {Ui.Pct(e.TenthShare)}" : ""), 13, Ui.Gradient(e.Share),
                ReasonsTip(e.Name, e.Reasons.Select(r => (r.Label, r.Value)))));
        var open = sim.PetitionsOf(s).ToList();
        if (open.Count == 0) { if (mine) body.AddChild(Ui.Btn("Dismiss the assembly", () => main.Do(new CloseSessionCmd(country)))); return; }
        body.AddChild(Ui.Text("Their petitions:", 13, Ui.Dim));
        foreach (var p in open)
        {
            string name = sim.Data.Assemblies.Concessions.TryGet(p.Concession, out var cd) ? cd.Name : p.Concession;
            string who = string.Join(", ", Enumerable.Range(0, 5).Where(e => (p.Estates & (1 << e)) != 0).Select(e => sim.EstateName(a, (Estate)e)));
            string tip = $"{who} ask: {name}.\n{cd?.Description}\nCost: {cd?.Cost}\n\n" +
                         string.Join("\n", p.Reasons.Select(r => $"{r.Label}: {Ui.Signed(r.Value, 2)}")) +
                         $"\n\nGranting it adds {Ui.Pct(p.Gain)} of the ask to the grant." + (p.Condition ? " It is a condition of their grant." : "") +
                         $"\nLeft unanswered, it lapses on {new Date(p.Lapses)} as refused (a grievance).";
            var row = Ui.Row(6, Ui.Text($"{name}{(p.Condition ? " (condition)" : "")}: +{Ui.Pct(p.Gain)}", 13, p.Status switch
            {
                PetitionStatus.Granted => Ui.Good,
                PetitionStatus.Refused or PetitionStatus.Lapsed => Ui.Bad,
                _ => Ui.TextColor,
            }, tip), Ui.Spacer());
            if (p.Status == PetitionStatus.Open && mine)
            {
                int id = p.Id;
                var why = sim.CannotAnswerPetition(new AnswerPetitionCmd(country, id, true));
                row.AddChild(Ui.Btn("Grant", () => main.Do(new AnswerPetitionCmd(country, id, true)), why ?? cd?.Cost, why != null));
                row.AddChild(Ui.Btn("Refuse", () => main.Do(new AnswerPetitionCmd(country, id, false)), "The estates will hold it against the next grant."));
            }
            else row.AddChild(Ui.Text(p.Status.ToString().ToLowerInvariant(), 12, Ui.Dim));
            body.AddChild(row);
        }
        if (mine)
            body.AddChild(Ui.Row(6, Ui.Btn("Grant all", () => main.Do(new AnswerAllPetitionsCmd(country, true)), "Grant every open petition and close the session"),
                Ui.Btn("Refuse all", () => main.Do(new AnswerAllPetitionsCmd(country, false)), "Refuse every open petition and close the session"),
                Ui.Btn("Dismiss", () => main.Do(new CloseSessionCmd(country)), "Close the session: open petitions are refused; the grant stands as the answers made it")));
    }

    void BuildAskControls(Simulation sim, Assembly a, AssemblyKindDef k)
    {
        var r = sim.Data.Assemblies.Rules;
        var subs = new SpinBox { MinValue = 0, MaxValue = r.MaxSubsidies, Step = 0.5, Value = subsidies, CustomMinimumSize = new Vector2(80, 0),
            TooltipText = $"Standard subsidies of {Ui.F(a.Quota, 0)} gold each" };
        subs.ValueChanged += v => { subsidies = v; AskChanged(); };
        var formPick = new OptionButton { FocusMode = FocusModeEnum.None };
        var forms = sim.Data.Assemblies.Forms.All.Where(x => !x.Clerical).ToList();
        for (int i = 0; i < forms.Count; i++)
        {
            formPick.AddItem(forms[i].Name, i);
            if (forms[i].Id == form) formPick.Select(i);
        }
        formPick.TooltipText = string.Join("\n", forms.Select(x => $"{x.Name}: {x.Description}"));
        formPick.ItemSelected += i => { form = forms[(int)i].Id; AskChanged(); };
        var row = Ui.Row(6, Ui.Text("Subsidies"), subs, formPick);
        if (k.ClergyTenths)
        {
            var t = new SpinBox { MinValue = 0, MaxValue = r.MaxTenths, Step = 1, Value = tenths, CustomMinimumSize = new Vector2(64, 0),
                TooltipText = "Tenths of the clergy's income, voted by the clergy themselves" };
            t.ValueChanged += v => { tenths = v; AskChanged(); };
            row.AddChild(Ui.Text("Tenths"));
            row.AddChild(t);
        }
        body.AddChild(row);
        var perp = new CheckBox { Text = "For ever", ButtonPressed = perpetual, FocusMode = FocusModeEnum.None,
            TooltipText = "A tax with no end, collected by the crown's officials: ordinary revenue from then on. The estates weigh it by how much it frees the king from them (−4 × depth)." };
        perp.Toggled += on => { perpetual = on; AskChanged(); };
        body.AddChild(perp);
        body.AddChild(Ui.Text("Offer with the ask:", 13, Ui.Dim));
        var grid = new GridContainer { Columns = 2 };
        foreach (var cd in sim.Data.Assemblies.Concessions.All)
        {
            string id = cd.Id;
            bool allowed = a.Depth >= cd.MinDepth && (cd.Effect != "privilege" || k.PrivilegeSales);
            var cb = new CheckBox { Text = cd.Name, ButtonPressed = offered.Contains(id), FocusMode = FocusModeEnum.None, Disabled = !allowed,
                TooltipText = $"{cd.Description}\nCost: {cd.Cost}" + (cd.Answers.Count > 0 ? $"\nAnswers: {string.Join(", ", cd.Answers.Select(g => sim.GrievanceDefOf(g).Name.ToLowerInvariant()))}" : "") +
                              (allowed ? "" : cd.MinDepth > a.Depth ? $"\nNeeds depth {Ui.F(cd.MinDepth, 2)}" : "\nNot offered by this crown") };
            cb.Toggled += on => { if (on) offered.Add(id); else offered.Remove(id); AskChanged(); };
            grid.AddChild(cb);
        }
        body.AddChild(grid);
    }

    void BuildForecast(Simulation sim, Assembly a, AskForecast f, bool canAsk)
    {
        var main = Main.I;
        body.AddChild(Ui.Text($"For {Simulation.PurposeText(f.Purpose)}" + (f.Enemy >= 0 ? $" against {sim.CountryName(f.Enemy)}" : "") + (f.Invaded ? " (the realm is invaded)" : "") +
                              $", {sim.AskText(a, f.Ask)}, the estates would answer:", 13, Ui.Dim, width: 450));
        foreach (var e in f.Estates.Where(e => e.Vote > 0 || e.TenthShare >= 0))
        {
            string share = f.Ask.Subsidies > 0 && e.Vote > 0 ? Ui.Pct(e.Share) + (e.ShareWithPetitions > e.Share + 0.005 ? $" ({Ui.Pct(e.ShareWithPetitions)} with petitions)" : "") : "–";
            string tenth = e.TenthShare >= 0 && f.Ask.Tenths > 0 ? $"; tenths {Ui.Pct(e.TenthShare)}" : "";
            body.AddChild(Ui.Row(6, Ui.Text($"{e.Name}", 13, null, $"Income behind it: {Ui.F(e.Weight, 1)} gold a month; {Ui.Pct(e.Vote)} of the vote ({sim.KindOf(a).Rule} rule)."),
                Ui.Text($"{Ui.Pct(e.Vote)} of the vote", 12, Ui.Dim), Ui.Spacer(),
                Ui.Text(share + tenth, 13, Ui.Gradient(e.Vote > 0 ? e.Share : e.TenthShare), ReasonsTip(e.Name, e.Reasons.Select(r => (r.Label, r.Value))))));
            if (e.Estate == Estate.Lords)
                foreach (var m in f.Members.Where(m => m.Estate == Estate.Lords).OrderByDescending(m => m.Weight).Take(6))
                {
                    var b = new Breakdown();
                    double pts = sim.EstateStance(a, m, f.Ask, false, b);
                    double s = 1 / (1 + Math.Exp(-pts / sim.Data.Assemblies.Rules.StanceScale));
                    body.AddChild(Ui.Row(6, Ui.Text($"    {m.Name}", 12, Ui.Dim), Ui.Spacer(),
                        Ui.Text(Ui.Pct(s), 12, Ui.Gradient(s), b.Format(m.Name, pts, 1) + $"\nWeight {Ui.F(m.Weight, 1)}" + (m.Days > sim.Data.Assemblies.Rules.DistantDays ? " (far from court: counts half)" : ""))));
                }
        }
        if (f.Ask.Subsidies > 0 || f.Ask.Tenths > 0)
        {
            string answer = f.Answer switch
            {
                AssemblyAnswer.Full => "granted in full",
                AssemblyAnswer.Part => $"{Ui.Pct(f.Share)} granted",
                AssemblyAnswer.Conditions => $"{Ui.Pct(f.Share)} granted, {Ui.Pct(Math.Min(1, f.ConditionalShare))} on conditions",
                _ => "refused",
            };
            body.AddChild(Ui.Text($"Likely: {answer}; about {Ui.F(f.ExpectedGold, 0)} gold reaching the treasury ({Ui.Pct(f.Efficiency)} collected).", 14,
                f.Answer == AssemblyAnswer.Refused ? Ui.Bad : Ui.Gold, "The same scores decide the session, unless the realm's situation changes before the estates sit."));
        }
        foreach (var p in f.Petitions)
        {
            string name = sim.Data.Assemblies.Concessions.TryGet(p.Concession, out var cd) ? cd.Name : p.Concession;
            body.AddChild(Ui.Text($"  They would petition: {name}{(p.Condition ? " (a condition)" : "")}, +{Ui.Pct(p.Gain)}", 13, Ui.Dim,
                string.Join("\n", p.Reasons.Select(r => $"{r.Label}: {Ui.Signed(r.Value, 2)}"))));
        }
        if (f.Movers.Count > 0)
            body.AddChild(Ui.Text("Would move them: " + string.Join(", ", f.Movers.OrderByDescending(m => m.Gain).Take(4).Select(m =>
                $"{(sim.Data.Assemblies.Concessions.TryGet(m.Concession, out var cd) ? cd.Name : m.Concession)} +{Ui.Pct(m.Gain)}")), 13, Ui.Dim, width: 450));
        if (!canAsk) return;
        var cmd = new SummonAssemblyCmd(country, subsidies, sim.KindOf(a).ClergyTenths ? tenths : 0, form, perpetual, offered.ToArray());
        var why = sim.CannotSummon(cmd);
        var broken = sim.PromisesBrokenBy(country, "summon").ToList();
        string tip = why ?? ($"Writs go out now; the estates sit after at least {sim.KindOf(a).NoticeDays} days' notice and answer within weeks." +
                             (broken.Count > 0 ? $"\nThis breaks the crown's promise: {string.Join(", ", broken)}." : ""));
        var levy = new LevyWithoutConsentCmd(country, Math.Max(0.5, subsidies), form);
        var lwhy = sim.CannotLevy(levy);
        var (loy, griev, yield) = sim.LevyPrice(country);
        string ltip = lwhy ?? $"Levy {Ui.F(levy.Subsidies, 1)} subsidies without asking: royal receivers bring in about {Ui.Pct(yield)} of the usual yield; " +
                              $"every lord remembers it ({Ui.F(loy, 0)}); the estates' grievance {Ui.F(griev, 1)}; lenders charge more for {Ui.F(sim.Data.Assemblies.Rules.LevyPremiumYears, 0)} years; " +
                              "the practice withers; the poor feel it more." +
                              (sim.PromisesBrokenBy(country, "levy").Any() ? $"\nThis breaks the crown's promise: {string.Join(", ", sim.PromisesBrokenBy(country, "levy"))}." : "");
        body.AddChild(Ui.Row(6, Ui.Btn(broken.Count > 0 ? "Summon (breaks a promise)" : "Summon the estates", () => main.Do(cmd), tip, why != null),
            Ui.Btn("Levy without consent", () => main.Do(levy), ltip, lwhy != null)));
    }

    void BuildGrievances(Simulation sim, Assembly a)
    {
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header($"Grievances ({a.Grievances.Count})"));
        if (a.Grievances.Count == 0) { body.AddChild(Ui.Text("None: the estates have nothing to hold against the crown.", 13, Ui.Dim)); return; }
        foreach (var g in a.Grievances.OrderByDescending(sim.GrievanceSize))
        {
            var gd = sim.GrievanceDefOf(g.Kind);
            var answers = sim.Data.Assemblies.Concessions.All.Where(c => c.Answers.Contains(g.Kind)).Select(c => c.Name).ToList();
            string who = string.Join(", ", Enumerable.Range(0, 5).Where(e => sim.Touches(g, (Estate)e) && sim.KindOf(a).Seats((Estate)e) + (e == (int)Estate.Clergy && sim.KindOf(a).ClergyTenths ? 1 : 0) > 0).Select(e => sim.EstateName(a, (Estate)e)));
            double size = sim.GrievanceSize(g) * (1 + sim.Data.Assemblies.Rules.GrievanceDepthFactor * a.Depth);
            body.AddChild(Ui.Row(6, Ui.Text(gd.Name, 13), Ui.Text(g.Detail, 12, Ui.Dim), Ui.Spacer(), Ui.Text(Ui.F(-size, 1), 13, Ui.Bad,
                $"{gd.Description}\nSince {new Date(g.Since).Year}; held by: {who}.\nIt weighs {Ui.F(size, 1)} points against any grant (×(1 + depth)) and halves every {Ui.F(gd.HalfLifeYears, 0)} years once its cause is gone." +
                (answers.Count > 0 ? $"\nAnswered by: {string.Join(", ", answers)}." : ""))));
        }
    }

    void BuildGrants(Simulation sim, Assembly a)
    {
        var grants = sim.GrantsBeingCollected(country).Where(g => !g.Ended).ToList();
        if (grants.Count == 0) return;
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Being collected"));
        foreach (var g in grants)
        {
            var parts = new List<string>();
            for (int i = 0; i < sim.Data.PopClasses.Count && i < g.Burden.Length; i++)
                if (g.Burden[i] > 0) parts.Add($"{sim.Data.PopClasses[i].Name.ToLowerInvariant()} {Ui.F(g.Burden[i] * 100, 1)}%");
            if (g.Burden.Length > sim.Data.PopClasses.Count && g.Burden[^1] > 0) parts.Add($"lords {Ui.F(g.Burden[^1] * 100, 1)}%");
            string when = g.Perpetual ? "for ever" : $"month {g.MonthsDone} of {g.Months}";
            body.AddChild(Ui.Row(6, Ui.Text(sim.GrantName(g), 13, g.Consent ? null : Ui.Bad), Ui.Spacer(), Ui.Text($"{Ui.F(g.LastNet, 1)} / month, {when}", 13, null,
                $"{Ui.F(g.Amount, 0)} gold {(g.Perpetual ? "a year" : "in all")}, collected by {Simulation.CollectorName(g.Collector)}" + (g.Appropriated ? ", for the war only" : "") +
                $".\nPaid so far {Ui.F(g.Paid, 0)}, reached the treasury {Ui.F(g.Collected, 0)}." +
                $"\nIt takes of a year's income: {string.Join(", ", parts)}.")));
        }
    }

    void BuildHistory(Simulation sim, Assembly a)
    {
        var past = sim.SessionsOf(a).Where(s => s.Status == SessionStatus.Closed).OrderByDescending(s => s.Id).Take(8).ToList();
        if (past.Count == 0) return;
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Past sessions"));
        foreach (var s in past)
        {
            string answer = s.Granted >= 1 ? "granted in full" : s.Granted > 0 ? $"granted {Ui.Pct(s.Granted)}" : s.Ask.Subsidies > 0 ? "refused" : s.TenthGrant >= 0 ? "tenths granted" : "tenths refused";
            var pets = sim.PetitionsOf(s).Select(p => $"{(sim.Data.Assemblies.Concessions.TryGet(p.Concession, out var cd) ? cd.Name : p.Concession)} ({p.Status.ToString().ToLowerInvariant()})").ToList();
            string tip = $"Asked {sim.AskText(a, s.Ask)} for {Simulation.PurposeText(s.Purpose)}.\n" +
                         string.Join("\n", s.Estates.Where(e => e.Vote > 0).Select(e => $"{e.Name}: {Ui.Pct(e.Share)} — " + string.Join("; ", e.Reasons.Take(3).Select(r => $"{r.Label} {Ui.Signed(r.Value, 1)}")))) +
                         (pets.Count > 0 ? "\nPetitions: " + string.Join(", ", pets) : "") + $"\n{Ui.F(s.GrantedGold, 0)} gold granted.";
            body.AddChild(Ui.Row(6, Ui.Text($"{new Date(s.Decides).Year}", 13, Ui.Dim), Ui.Text($"{Ui.F(s.Ask.Subsidies, 1)} subsidies for {Simulation.PurposeText(s.Purpose)}", 13),
                Ui.Spacer(), Ui.Text(answer, 13, s.Granted > 0 ? Ui.Good : Ui.Bad, tip)));
        }
    }

    static string ReasonsTip(string title, IEnumerable<(string Label, double Value)> reasons) =>
        title + ":\n" + string.Join("\n", reasons.Select(r => $"  {r.Label}: {Ui.Signed(r.Value, 1)}")) +
        "\n\nPoints, weighted over its members; an estate grants logistic(points / 3) of the ask.";

    static GridContainer Grid(int columns, params Control[] cells)
    {
        var g = new GridContainer { Columns = columns };
        g.AddThemeConstantOverride("h_separation", 12);
        g.AddThemeConstantOverride("v_separation", 3);
        foreach (var c in cells) g.AddChild(c);
        return g;
    }
}
