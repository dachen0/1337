using Godot;
using Sim;
using Sim.Data;
using Sim.State;

namespace Game;

/// <summary>
/// Armies by source in the HUD (docs/design/armies.md): the musters panel (the lords' contingents and what they do,
/// the questions waiting for an answer, the companies hired and free), the army panel's source section (who raised
/// it, its term, objective, pay), the declare-war dialog's preview of every lord's backing, and alerts.
/// </summary>
public static partial class MusterUi
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.Panel(new PanelSpec
        {
            Id = "musters", Title = "Musters", Dock = Dock.Right, Order = 36, EscCloses = false,
            Create = () => new MusterPanel(),
            // --panel=musters, or --panel=musters:contingent (or :company) to select the first such army of ours too.
            Open = arg =>
            {
                MusterPanel.I.Open();
                var sim = Main.I.Sim;
                var a = arg switch
                {
                    "contingent" => sim.ArmiesOf(Main.I.Player).FirstOrDefault(x => x.Source == ArmySource.Lord),
                    "company" => sim.ArmiesOf(Main.I.Player).FirstOrDefault(x => x.Source == ArmySource.Company),
                    _ => null,
                };
                if (a != null) Main.I.SelectArmy(a.Id);
            },
            IsOpen = () => MusterPanel.I.Visible,
            Close = () => MusterPanel.I.Visible = false,
            Flag = "musters", Button = TopBarSlot.Left, ButtonText = "Musters",
            Tip = "Your lords' contingents, the questions they and your companies put to you, and the free companies within reach.",
            ButtonLabel = (sim, pc) =>
            {
                if (!sim.ArmiesOn) return "Musters (off)";
                int q = sim.MusterRequests(pc).Count;
                int out1 = sim.ContingentsOf(pc).Count(k => k.ArmyId >= 0);
                return q > 0 ? $"Musters ({q}!)" : out1 > 0 ? $"Musters ({out1} out)" : "Musters";
            },
        });
        r.Section(new SectionSpec
        {
            Id = "source", Host = SectionHost.Army, Order = 50,
            Signature = x => x.Sim.MusterVersion,
            Visible = x => x.Sim.ArmiesOn,
            Build = (body, x) => ArmySection(body, x.Sim, x.Id, x.Player),
        });
        r.Section(new SectionSpec
        {
            Id = "backing", Host = SectionHost.DeclareWar, Order = 50,
            Visible = x => x.Sim.ArmiesOn && x.Player >= 0 && x.Sim.LordsOf(x.Player).Count > 0,
            Build = (body, x) => body.AddChild(new BackingPreview(x.Sim, x.Player, x.Id)),
        });
        // The lords' and companies' questions are the realm's business (sim/Systems/BusinessArmies.cs): its inbox, alerts and pause rules.
    }

    static string Why(Breakdown b, string title, double total) => b.Format(title, total, 0);

    // ------------------------------------------------------------------ the army panel

    static void ArmySection(VBoxContainer body, Simulation sim, int armyId, int player)
    {
        var a = sim.FindArmy(armyId);
        if (a == null) return;
        bool mine = a.Owner == player;
        body.AddChild(Ui.Text(sim.ArmySourceLine(a), 13, Ui.TextColor, null, 370));
        double pay = sim.ArmyPay(a);
        body.AddChild(Ui.Text(pay > 0 ? $"Pay: {Ui.F(pay)} gold a month ({Ui.F(a.PayRate, 1)} per 1,000 men)" : "Pay: none from the crown", 12, Ui.Dim, null, 370));
        if (sim.ContingentOf(a) is { } k) ContingentRows(body, sim, a, k, mine);
        else if (sim.CompanyOf(a) is { } co && mine) CompanyRows(body, sim, co);
    }

    static void ContingentRows(VBoxContainer body, Simulation sim, Army a, Contingent k, bool mine)
    {
        var l = sim.State.Realm.Lords[k.Lord];
        string stance = k.Stance switch
        {
            ContingentStance.Following => "follows the crown's objective",
            ContingentStance.GoingHome => "marches home",
            _ => "pursues its own goal",
        };
        body.AddChild(Ui.Text($"{sim.LordName(l)} {stance}: {k.Why}.", 12, Ui.Gold, null, 370));
        if (k.Objective != ObjectiveKind.None && k.ObjectiveProvince >= 0)
        {
            var b = new Breakdown();
            double score = sim.ObjectiveScore(k, a, k.Objective, k.ObjectiveProvince, k.Incentive, b);
            body.AddChild(Ui.Text($"Objective: {k.Objective} {sim.ProvinceName(k.ObjectiveProvince)}" + (k.Incentive != Incentive.None ? $" ({k.Incentive} offered)" : "") +
                                  $"; the lord's reasons weigh {Ui.Signed(score, 0)}", 12, Ui.Dim, Why(b, "The lord weighs the objective", score), 370));
        }
        if (!mine || k.Stance == ContingentStance.GoingHome) return;
        // An objective: where, what and what the crown offers.
        var targets = ObjectiveTargets(sim, a);
        var what = new OptionButton { FocusMode = Control.FocusModeEnum.None };
        what.AddItem("Besiege", (int)ObjectiveKind.Besiege);
        what.AddItem("Defend", (int)ObjectiveKind.Defend);
        what.AddItem("Raid", (int)ObjectiveKind.Raid);
        var where = new OptionButton { FocusMode = Control.FocusModeEnum.None };
        foreach (var (p, label) in targets) { where.AddItem(label); where.SetItemMetadata(where.ItemCount - 1, p); }
        var inc = new OptionButton { FocusMode = Control.FocusModeEnum.None, TooltipText = "What the crown offers to persuade the lord." };
        inc.AddItem("No incentive", (int)Incentive.None);
        inc.AddItem("Pay their wages", (int)Incentive.Pay);
        inc.AddItem("Promise the land", (int)Incentive.Land);
        inc.AddItem("All the plunder", (int)Incentive.Plunder);
        int armyId = a.Id;
        var give = Ui.Btn("Give objective", () =>
        {
            if (where.ItemCount == 0) return;
            int p = where.GetItemMetadata(where.Selected).AsInt32();
            Main.I.Do(new SetObjectiveCmd(Main.I.Player, armyId, (ObjectiveKind)what.GetItemId(what.Selected), p, (Incentive)inc.GetItemId(inc.Selected)));
        }, "The lord weighs it with its own reasons: it follows, pursues its own goal or goes home.", targets.Count == 0);
        body.AddChild(Ui.Row(4, what, where));
        body.AddChild(Ui.Row(4, inc, give, Ui.Btn("Free hand", () => Main.I.Do(new SetObjectiveCmd(Main.I.Player, armyId, ObjectiveKind.None, -1)), "Let the lord choose its own goal.")));
        var row = Ui.Row(4);
        if (!k.Rising)
            row.AddChild(Ui.Btn(k.Retain ? "Release at term's end" : "Keep for pay at term's end", () => Main.I.Do(new RetainContingentCmd(Main.I.Player, armyId, !k.Retain)),
                k.Retain ? "They go home when their term ends." : $"The crown pays them to stay when their term ends ({Ui.F(a.Men * a.PayRate / 1000)} gold a month)."));
        row.AddChild(Ui.Btn("Let them go home", () => Main.I.Do(new DisbandArmyCmd(Main.I.Player, armyId)), "Thank the lord and send its men home."));
        body.AddChild(row);
    }

    /// <summary>Provinces within reach worth an objective: enemy-held ones to besiege or raid, our own near the enemy to defend.</summary>
    static List<(int, string)> ObjectiveTargets(Simulation sim, Army a)
    {
        var list = new List<(int, string, double)>();
        var reached = sim.Search(a.Owner, a.Location, 30);
        foreach (int p in reached)
        {
            var ps = sim.State.Provinces[p];
            double d = sim.Distance(p);
            if (ps.Controller >= 0 && ps.Controller != a.Owner && sim.AtWar(a.Owner, ps.Controller))
                list.Add((p, $"{sim.ProvinceName(p)} ({sim.CountryName(ps.Controller)}, {Ui.F(d, 0)} d)", d));
            else if (ps.Owner == a.Owner && sim.HasEnemyArmy(a.Owner, p))
                list.Add((p, $"{sim.ProvinceName(p)} (ours, enemy near, {Ui.F(d, 0)} d)", d));
        }
        return list.OrderBy(x => x.Item3).Take(20).Select(x => (x.Item1, x.Item2)).ToList();
    }

    static void CompanyRows(VBoxContainer body, Simulation sim, Company co)
    {
        int id = co.Id;
        var row = Ui.Row(4);
        if (co.Arrears > 0) row.AddChild(Ui.Btn($"Pay arrears ({Ui.F(co.Arrears, 0)})", () => Main.I.Do(new PayArrearsCmd(Main.I.Player, id))));
        row.AddChild(Ui.Btn(co.Renew ? "Will renew" : "Renew at the end", () => { co.Renew = !co.Renew; Main.I.Hud.MarkDirty(); },
            "Whether the contract is renewed when it ends (answer the question in the musters panel to change it for good)."));
        row.AddChild(Ui.Btn("Release", () => Main.I.Do(new ReleaseCompanyCmd(Main.I.Player, id)), "End the contract now: the company is free again, wherever it stands."));
        body.AddChild(row);
    }

    // ------------------------------------------------------------------ the declare-war preview

    /// <summary>Every lord's backing for the war and the men it would send, with and without the crown's wages.</summary>
    sealed partial class BackingPreview : VBoxContainer
    {
        readonly Simulation sim;
        readonly int player, target;
        bool paid;

        public BackingPreview(Simulation sim, int player, int target)
        {
            this.sim = sim;
            this.player = player;
            this.target = target;
            paid = sim.MusterOf(player).PayContingents;
            AddThemeConstantOverride("separation", 2);
            Build();
        }

        void Build()
        {
            Ui.Clear(this);
            var (aim, provinces) = sim.SuggestAim(player, target);
            var view = sim.ProposedView(player, target, aim, provinces, paid);
            var answers = sim.Answers(view, explain: true);
            double owed = answers.Sum(x => x.Owed), sent = answers.Where(x => !x.Refuses && !x.Scutage).Sum(x => x.Men);
            int come = answers.Count(x => !x.Refuses && !x.Scutage && !x.Serving);
            double mean = sim.MeanBacking(answers), need = sim.ConsentNeeded(player);
            var head = Ui.Row(8, Ui.Text("The lords' backing", 14, Ui.Gold), Ui.Spacer());
            var check = new CheckBox { Text = "Offer wages", ButtonPressed = paid, FocusMode = FocusModeEnum.None,
                TooltipText = "Summon the lords with the crown's wages (paid service, a longer term) instead of their unpaid customary service." };
            check.Toggled += on =>
            {
                paid = on;
                Main.I.Do(new SetMusterPayCmd(player, on));
                CallDeferred(nameof(Rebuild));
            };
            head.AddChild(check);
            AddChild(head);
            string consent = double.IsNaN(need) ? "" : mean >= need ? $" The lords consent (mean backing {Ui.F(mean, 0)}, needed {Ui.F(need, 0)})." :
                $" Without their consent (mean backing {Ui.F(mean, 0)}, needed {Ui.F(need, 0)}) only volunteers come.";
            AddChild(Ui.Text($"For the suggested aim ({aim}{(view.Justified ? ", just" : ", unjust")}): {come} of {answers.Count} lords would send {Ui.K(sent)} of the {Ui.K(owed)} men they owe" +
                             (paid ? $", for about {Ui.F(answers.Where(x => !x.Refuses && !x.Scutage).Sum(x => x.Men) * sim.SourceRate(Compositions.Retinue) / 1000, 0)} gold a month." : ", unpaid for their customary term.") +
                             consent, 12, Ui.TextColor, null, 520));
            foreach (var x in answers.OrderByDescending(x => x.Backing))
            {
                var l = sim.State.Realm.Lords[x.Lord];
                string what = x.Serving ? "already in the field" : x.SeatLost ? "seat lost" : x.Refuses ? "refuses" : x.Scutage ? "pays scutage" : $"{Ui.F(x.Men, 0)} men in {x.Days} d";
                var color = x.Refuses ? Ui.Bad : x.Turnout >= 0.6 ? Ui.Good : Ui.TextColor;
                string tip = x.Why != null ? Why(x.Why, $"{sim.LordName(l)}: backing", x.Backing) : "";
                AddChild(Ui.Row(6, Ui.Text(sim.LordName(l), 12, Ui.TextColor, tip, 280), Ui.Text(Ui.Signed(x.Backing, 0), 12, color, tip, 40), Ui.Text(what, 12, color, tip)));
            }
        }

        void Rebuild() => Build();
    }
}

/// <summary>The musters panel: contingents in the field, questions waiting, companies hired and free.</summary>
public partial class MusterPanel : PanelContainer, IHudPanel
{
    public static MusterPanel I => (MusterPanel)UiRegistry.I.FindPanel("musters")!.Node!;

    VBoxContainer body = null!;
    (int Player, int Version, int Month) builtFor = (-2, -1, -1);

    public override void _Ready()
    {
        AnchorLeft = 1; AnchorRight = 1; AnchorTop = 0; AnchorBottom = 1;
        OffsetLeft = -8 - 470; OffsetRight = -8; OffsetTop = 56; OffsetBottom = -56;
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

    public void Open()
    {
        if (Main.I.Player < 0) return;
        Visible = true;
        builtFor = (-2, -1, -1);
        Main.I.Hud.MarkDirty();
    }

    public void Refresh()
    {
        var main = Main.I;
        if (main.InMenu || main.Player < 0) { Visible = false; return; }
        if (!Visible) return;
        var sim = main.Sim;
        var key = (main.Player, sim.MusterVersion + sim.ArmyVersion, sim.State.Day / 10);
        if (key == builtFor) return;
        builtFor = key;
        Ui.Clear(body);
        if (!sim.ArmiesOn) { body.AddChild(Ui.Text("Armies by source are off (armies_enabled): the crown's regiments are its only men.", 13, Ui.Dim, null, 440)); return; }
        Build(sim, main.Player);
    }

    void Build(Simulation sim, int pc)
    {
        var c = sim.C(pc);
        body.AddChild(Ui.Row(8, Ui.Swatch(Ui.Rgb(c.Color), 16), Ui.Text($"Musters of {c.Name}", 18, Ui.Gold), Ui.Spacer(), Ui.Btn(" x ", () => Visible = false, "Close")));
        var cm = sim.MusterOf(pc);
        bool pay = cm.PayContingents;
        body.AddChild(Ui.Row(6, Ui.Text(pay ? "The lords are summoned with wages." : "The lords are summoned to unpaid customary service.", 13, Ui.TextColor),
            Ui.Btn(pay ? "Summon unpaid" : "Offer wages", () => Main.I.Do(new SetMusterPayCmd(pc, !pay)),
                $"Paid service lasts {sim.Data.Armies.PaidTermDays} days and the lords like it better; unpaid service is the realm's custom ({sim.RealmType(pc).LevyServiceDays} days).")));
        foreach (var w in sim.WarsOf(pc))
        {
            int wid = w.Id;
            body.AddChild(Ui.Btn($"Summon the lords again to the {w.Name}", () => Main.I.Do(new SummonLordsCmd(pc, wid)),
                "Lords who have done their service this year like a second summons less."));
        }

        // The household: its establishment (what the crown pays for) and what the peace budget would carry.
        var hh = sim.HouseholdOf(pc);
        int carry = sim.AiHouseholdMen(pc);
        int est = hh == null ? 0 : (int)(hh.Establishment > 0 ? hh.Establishment : hh.Men);
        var hrow = Ui.Row(6, Ui.Text(hh == null ? "No household: the crown keeps no men of its own." : $"Household: {hh.Men:N0} of {est:N0} men kept", 13, Ui.TextColor, null, 230));
        if (carry > 0 && carry != est)
        {
            string why = sim.CannotKeepHousehold(pc, carry) ?? "";
            hrow.AddChild(Ui.Btn(hh == null ? $"Re-form ({carry:N0})" : $"Keep {carry:N0}", () => Main.I.Do(new KeepHouseholdCmd(pc, carry)),
                why.Length > 0 ? why : $"What the peace budget carries at household wages; recruits cost {sim.HouseholdRecruitCost(pc, carry - est):F1} gold now.", why.Length > 0));
        }
        body.AddChild(hrow);

        var questions = sim.MusterRequests(pc);
        if (questions.Count > 0)
        {
            body.AddChild(new HSeparator());
            body.AddChild(Ui.Header($"Questions ({questions.Count})"));
            foreach (var q in questions)
            {
                var (title, accept, refuse, why) = sim.DescribeRequest(q);
                int id = q.Id;
                body.AddChild(Ui.Text(title, 13, Ui.Gold, why.Format(title, 0, 0), 440));
                body.AddChild(Ui.Row(6, Ui.Btn(accept, () => Main.I.Do(new AnswerMusterCmd(pc, id, true))), Ui.Btn(refuse, () => Main.I.Do(new AnswerMusterCmd(pc, id, false))),
                    Ui.Text($"lapses {new Date(q.Lapses).ToShort()}", 11, Ui.Dim)));
            }
        }

        body.AddChild(new HSeparator());
        var mine = sim.ContingentsOf(pc).ToList();
        body.AddChild(Ui.Header($"Lords' contingents ({mine.Count})"));
        if (mine.Count == 0) body.AddChild(Ui.Text("None in the field.", 12, Ui.Dim));
        foreach (var k in mine.OrderBy(k => k.Id))
        {
            var l = sim.State.Realm.Lords[k.Lord];
            var a = sim.FindArmy(k.ArmyId);
            string state = a == null ? $"mustering {k.Raised:N0} men, due {new Date(k.Arrives).ToShort()}"
                : $"{a.Men:N0} men at {sim.ProvinceName(a.Location)}: {k.Why}" + (k.ServiceEnds != int.MaxValue && k.Stance != ContingentStance.GoingHome ? $" ({Math.Max(0, k.ServiceEnds - sim.State.Day)} d left{(k.Paid ? ", paid" : "")})" : "");
            int armyId = k.ArmyId;
            body.AddChild(Ui.Row(4, Ui.Btn(sim.LordName(l), () => { if (armyId >= 0) UiTarget.Army(armyId).Go(); }), Ui.Text(state, 12, Ui.TextColor, null, 300)));
        }

        body.AddChild(new HSeparator());
        var cos = sim.State.Musters!.Companies;
        var ours = cos.Where(x => x.Employer == pc).ToList();
        body.AddChild(Ui.Header($"Companies in our pay ({ours.Count})"));
        foreach (var co in ours)
        {
            int armyId = co.ArmyId;
            body.AddChild(Ui.Row(4, Ui.Btn(co.Name, () => { if (armyId >= 0) UiTarget.Army(armyId).Go(); }),
                Ui.Text($"{co.Men:N0} men, {Ui.F(co.Price)} gold a month, until {new Date(co.ContractEnds).ToShort()}" + (co.MonthsUnpaid > 0 ? $"; UNPAID {co.MonthsUnpaid} months" : ""), 12,
                    co.MonthsUnpaid > 0 ? Ui.Bad : Ui.TextColor)));
        }
        var free = cos.Where(x => x.Employer < 0).OrderBy(x => x.Id).ToList();
        body.AddChild(Ui.Header($"Free companies ({free.Count})"));
        foreach (var co in free)
        {
            int id = co.Id;
            string why = sim.CannotHire(pc, co) ?? "";
            string buy = sim.CannotBuyOff(pc, co) ?? "";
            var row = Ui.Row(4, Ui.Text($"{co.Name}: {co.Men:N0} men at {sim.ProvinceName(co.Location)} ({sim.CountryName(sim.State.Provinces[co.Location].Owner)})", 12, Ui.TextColor, null, 260),
                Ui.Btn($"Hire ({Ui.F(sim.CompanyPrice(co), 0)}/m)", () => Main.I.Do(new HireCompanyCmd(pc, id)), why.Length > 0 ? why : $"A contract of {sim.Data.Armies.ContractDays} days, the first month in advance.", why.Length > 0));
            if (buy.Length == 0) row.AddChild(Ui.Btn($"Buy off ({Ui.F(sim.BuyOffPrice(co), 0)})", () => Main.I.Do(new BuyOffCompanyCmd(pc, id)), "Pay them to leave our lands alone for some years."));
            body.AddChild(row);
        }
    }
}
