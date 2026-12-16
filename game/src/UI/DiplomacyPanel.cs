using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Diplomacy of one country: opinions with every reason, alliances, guarantees, homage, tribute, truces, wars, claims
/// and fears; for a foreign country the player's actions, for the player's own country the calls to arms and offers
/// awaiting an answer (a plain list: accept or refuse), and subjects it may absorb.
/// </summary>
public partial class DiplomacyPanel : PanelContainer, IHudPanel
{
    VBoxContainer body = null!;
    int shown = -1;
    (int Country, int Version, int Month, int Player, long Sections) builtFor = (-2, -1, -1, -2, 0);

    public bool Showing => Visible && shown >= 0;

    [UiModule]
    static void Register(UiRegistry r) => r.Panel(new PanelSpec
    {
        Id = "diplomacy", Title = "Diplomacy", Dock = Dock.Right, Order = 40, EscCloses = false,
        Create = () => new DiplomacyPanel(),
        // "--panel=diplomacy[:<tag or id>]": a country, the player's own by default.
        Open = arg => Main.I.Hud.Diplomacy.Show(UiArgs.Country(arg)),
        IsOpen = () => Main.I.Hud.Diplomacy.Showing,
        Close = () => Main.I.Hud.Diplomacy.Close(),
        Toggle = () => Main.I.Hud.Diplomacy.Show(Main.I.Player, toggle: true),
        Button = TopBarSlot.Left, ButtonText = "Diplomacy",
        ButtonLabel = (sim, pc) => Calls(sim, pc) is var n && n > 0 ? $"Diplomacy ({n} call{(n > 1 ? "s" : "")} to arms)" : "Diplomacy",
        ButtonTip = (sim, pc) => Calls(sim, pc) > 0 ? "Allies call us to war: answer in the diplomacy panel." : "Our alliances, truces, claims and the opinions of other courts.",
    });

    /// <summary>Calls to arms waiting for the player's answer (shown by whatever lists alerts).</summary>
    [UiModule]
    static void RegisterAlerts(UiRegistry r) => r.Alerts(new AlertSource
    {
        Id = "calls", Label = "Calls to arms",
        Collect = (sim, pc) => sim.State.Diplomacy.Calls.Where(c => c.Called == pc).Select(c => new Alert(
            $"{sim.CountryName(c.Caller)} calls us to the {sim.FindWar(c.WarId)?.Name ?? "war"}", Severity.Urgent)
        {
            Key = $"call:{c.WarId}", PauseByDefault = true, Jump = UiTarget.OpenPanel("diplomacy"),
            Tip = $"{Math.Max(0, sim.D.CallAnswerDays - (sim.State.Day - c.Day))} days to answer in the diplomacy panel.",
        }),
    });

    static int Calls(Simulation sim, int pc) => sim.State.Diplomacy.Calls.Count(x => x.Called == pc);

    public override void _Ready()
    {
        AnchorLeft = 1; AnchorRight = 1; AnchorTop = 0; AnchorBottom = 1;
        OffsetLeft = -8 - 430; OffsetRight = -8; OffsetTop = 56; OffsetBottom = -56;
        GrowHorizontal = GrowDirection.Begin;
        body = Ui.Column(4);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        margin.AddThemeConstantOverride("margin_right", 12);
        margin.AddChild(body);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(margin);
        AddChild(scroll);
        Visible = false;
    }

    /// <summary>Shows a country, or closes the panel if it already shows it and toggle is set.</summary>
    public void Show(int country, bool toggle = false)
    {
        if (toggle && Visible && shown == country) { Close(); return; }
        shown = country;
        Visible = country >= 0;
        builtFor = (-2, -1, -1, -2, 0);
        Main.I.Hud.Characters.Close();
        charactersWereVisible = false;
        Main.I.Hud.MarkDirty();
    }

    public void Close()
    {
        Visible = false;
        shown = -1;
    }

    bool charactersWereVisible;

    public void Refresh()
    {
        var main = Main.I;
        if (main.InMenu) { Visible = false; return; }
        // The character panel opens in the same place: the newer one wins.
        bool chars = main.Hud.Characters.Visible;
        if (chars && !charactersWereVisible && Visible) Close();
        charactersWereVisible = chars;
        if (!Visible) return;
        var sim = main.Sim;
        if (shown < 0 || shown >= sim.State.Countries.Count) { Close(); return; }
        var key = (shown, sim.DiplomacyVersion, sim.State.Day / 30, main.Player, CountrySignature(sim, shown, main.Player));
        if (key == builtFor) return;
        builtFor = key;
        Ui.Clear(body);
        Build(sim, shown, main.Player);
    }

    static long CountrySignature(Simulation sim, int id, int player)
    {
        long h = 0;
        var x = new SectionContext(sim, id, player);
        foreach (var s in UiRegistry.I.SectionsOf(SectionHost.Country))
            if (s.Signature != null) h = h * 31 + s.Signature(x);
        return h;
    }

    static Control Line(Simulation sim, int c, string text, Color? color = null, string? tip = null) =>
        Ui.Row(5, Ui.Swatch(Ui.Rgb(sim.C(c).Color), 12), Ui.Text(text, 13, color, tip));

    static Label Section(string text) => Ui.Text(text, 14, Ui.Gold);

    void Build(Simulation sim, int id, int player)
    {
        var c = sim.C(id);
        var main = Main.I;
        body.AddChild(Ui.Row(8, Ui.Swatch(Ui.Rgb(c.Color), 18), Ui.Text(c.Name, 18, Ui.Gold), Ui.Spacer(), Ui.Btn(" x ", Close, "Close")));
        if (!c.Alive) { body.AddChild(Ui.Text("This country no longer exists.", 13, Ui.Dim)); return; }
        var ruler = sim.RulerOf(id);
        double trust = sim.Trust(id), standing = sim.Standing(id);
        body.AddChild(Ui.Text((ruler != null ? $"{sim.NameOf(ruler)}, {sim.AgeOf(ruler)}" + (c.Minority ? " (regency)" : "") + " · " : "") +
                              $"{sim.ProvincesOf(id).Count} provinces · strength {Ui.K(sim.Strength(id))}", 13, Ui.Dim));
        body.AddChild(Ui.Row(12,
            Ui.Text($"Trust {Ui.F(trust, 0)}", 13, trust >= sim.D.TrustBase ? Ui.Good : Ui.Bad,
                $"How far other courts rely on this ruler's word (base {Ui.F(sim.D.TrustBase, 0)}).\n" +
                $"Breaking a truce costs {Ui.F(sim.D.TruceBreakTrust, 0)}, refusing a defensive call {Ui.F(sim.D.RefuseDefensiveCallTrust, 0)}, " +
                $"breaking an alliance {Ui.F(sim.D.BreakAllianceTrust, 0)}; answering a call earns {Ui.F(sim.D.AnswerCallTrust, 0)}.\n" +
                $"Recovers {Ui.F(sim.D.TrustRecoveryYearly, 0)} a year towards the base. Allies follow a trusted ruler more readily."),
            Ui.Text($"Standing {Ui.Signed(standing, 0)}", 13, standing >= 0 ? Ui.Good : Ui.Bad,
                $"Reputation among princes: won wars and humbled enemies raise it; unjust wars ({Ui.F(-sim.D.UnjustWarStanding, 0)}) " +
                $"and broken truces ({Ui.F(-sim.D.TruceBreakStanding, 0)}) lower it. Fades by {Ui.Pct(sim.D.StandingDecayYearly)} a year.")));

        // Opinions, both ways, from the player's point of view.
        if (player >= 0 && player != id)
        {
            var theirs = new Breakdown();
            double them = sim.Opinion(id, player, theirs);
            var ours = new Breakdown();
            double us = sim.Opinion(player, id, ours);
            body.AddChild(Ui.Row(12,
                Ui.Text($"Their opinion of us {Ui.Signed(them, 0)}", 13, them >= 0 ? Ui.Good : Ui.Bad, theirs.Format($"{c.Name}'s opinion of us", them, 0)),
                Ui.Text($"Ours of them {Ui.Signed(us, 0)}", 13, us >= 0 ? Ui.Good : Ui.Bad, ours.Format($"Our opinion of {c.Name}", us, 0))));
        }

        AddRelations(sim, id);
        AddWars(sim, id, player);
        AddClaims(sim, id, player);
        AddFears(sim, id);
        if (player >= 0 && player != id) AddActions(sim, id, player);
        if (player == id) AddOwnActions(sim, id);
        AddHistory(sim, id);
        // Registered country sections, until the country panel shows them in its tabs.
        var x = new SectionContext(sim, id, player);
        foreach (var s in UiRegistry.I.SectionsOf(SectionHost.Country))
        {
            if (SectionBuilder.Build(s, x) is not { } col) continue;
            if (s.Separator) body.AddChild(new HSeparator());
            body.AddChild(col);
        }
    }

    void AddRelations(Simulation sim, int id)
    {
        body.AddChild(new HSeparator());
        body.AddChild(Section("Relations"));
        int n = 0;
        foreach (int a in sim.AlliesOf(id))
        {
            var al = sim.AllianceBetween(id, a)!;
            body.AddChild(Line(sim, a, $"{sim.CountryName(a)}: {(al.Kind == AllianceKind.Full ? "alliance" : "defensive alliance")} since {new Date(al.Since).Year}", Ui.Good,
                al.Kind == AllianceKind.Full
                    ? "Each is called to the other's wars, attack or defence. Lapses when either ruler dies."
                    : "Each is called when the other is attacked. Lapses when either ruler dies."));
            n++;
        }
        foreach (int g in sim.GuarantorsOf(id)) { body.AddChild(Line(sim, g, $"{sim.CountryName(g)} guarantees its lands", Ui.Good)); n++; }
        foreach (int g in sim.GuaranteedBy(id)) { body.AddChild(Line(sim, g, $"Guarantees the lands of {sim.CountryName(g)}", Ui.TextColor)); n++; }
        int lord = sim.OverlordOf(id);
        if (lord >= 0) { body.AddChild(Line(sim, lord, $"Owes homage to {sim.CountryName(lord)}", Ui.Bad, $"Pays {Ui.Pct(sim.D.HomageShare)} of its income in dues and follows its overlord to war.")); n++; }
        foreach (int s in sim.SubjectsOf(id)) { body.AddChild(Line(sim, s, $"{sim.CountryName(s)} owes it homage", Ui.Good)); n++; }
        foreach (var t in sim.TributesOf(id))
        {
            bool pays = t.Payer == id;
            int other = pays ? t.Receiver : t.Payer;
            body.AddChild(Line(sim, other, $"{(pays ? "Pays tribute to" : "Receives tribute from")} {sim.CountryName(other)}: {Ui.F(t.Monthly, 2)}/month until {new Date(t.Until).Year}",
                pays ? Ui.Bad : Ui.Good));
            n++;
        }
        foreach (var t in sim.State.Truces.Where(t => t.A == id || t.B == id).OrderBy(t => t.Until))
        {
            int other = t.A == id ? t.B : t.A;
            body.AddChild(Line(sim, other, $"Truce with {sim.CountryName(other)} until {new Date(t.Until).ToShort()}", Ui.Gold,
                "Breaking a truce is possible, at a heavy cost in trust and standing."));
            n++;
        }
        if (n == 0) body.AddChild(Ui.Text("No alliances, truces or bonds.", 13, Ui.Dim));
    }

    void AddWars(Simulation sim, int id, int player)
    {
        var wars = sim.WarsOf(id);
        var disputes = sim.DisputesOf(id);
        if (wars.Count + disputes.Count == 0) return;
        body.AddChild(new HSeparator());
        body.AddChild(Section("Wars"));
        foreach (var w in disputes)
        {
            // A war suspended by a truce: its aims stay open.
            bool attacker = Simulation.SideOf(w, id) > 0;
            int warId = w.Id;
            body.AddChild(Ui.Row(6,
                Ui.Text($"{w.Name}: {sim.WarStatusText(w)}", 13, Ui.Gold,
                    $"{sim.CountryName(w.Attacker)} fights {sim.AimText(w)}. Declared {new Date(w.StartDay).ToShort()}; {w.Truces} truce(s), {w.Breaches} broken.", 300),
                Ui.Spacer(), Ui.Btn("War...", () => DisputeUi.Open(warId), "The war's history, its truces and what can be done.")));
            body.AddChild(Ui.Row(6, Ui.Text("Against", 12, Ui.Dim), WarDialogs.Countries(sim, Simulation.SideList(w, !attacker), 12)));
        }
        foreach (var w in wars)
        {
            var wb = new Breakdown();
            double ws = sim.WarScore(w, id, wb);
            bool attacker = Simulation.SideOf(w, id) > 0;
            body.AddChild(Ui.Text($"{w.Name}: war score {Ui.Signed(ws, 0)}%", 13, ws >= 0 ? Ui.Good : Ui.Bad,
                wb.Format("War score", ws, 0, "%") + $"\n\n{sim.CountryName(w.Attacker)} fights {sim.AimText(w)}." +
                (w.Justified ? "" : " An unjust war.") + $"\nSince {new Date(w.StartDay).ToShort()}."));
            var friends = Simulation.SideList(w, attacker).Where(x => x != id).ToList();
            if (friends.Count > 0) body.AddChild(Ui.Row(6, Ui.Text("With", 12, Ui.Dim), WarDialogs.Countries(sim, friends, 12)));
            body.AddChild(Ui.Row(6, Ui.Text("Against", 12, Ui.Dim), WarDialogs.Countries(sim, Simulation.SideList(w, !attacker), 12)));
            {
                int warId = w.Id;
                var row = Ui.Row(6, Ui.Btn("War...", () => DisputeUi.Open(warId), "The war's history and what can be done."));
                if (player >= 0 && Simulation.SideOf(w, player) != 0 && (id == player || sim.AtWar(player, id)))
                    row.AddChild(Ui.Btn("Negotiate peace...", () => WarDialogs.Peace(warId)));
                body.AddChild(row);
            }
        }
    }

    void AddClaims(Simulation sim, int id, int player)
    {
        // Claims this country holds on others' land, and (for a foreign country) on ours.
        var theirs = new List<(int P, ClaimKind K)>();
        foreach (int n in sim.Neighbours(id).Concat(sim.SecondNeighbours(id)))
            foreach (int p in sim.ClaimableProvinces(id, n))
                if (sim.ClaimOn(id, p) is { } k && k != ClaimKind.Dynastic) theirs.Add((p, k));
        var dynastic = sim.State.Countries.Where(o => o.Alive && o.Id != id && sim.ClaimableProvinces(id, o.Id).Any(p => sim.ClaimOn(id, p) == ClaimKind.Dynastic))
            .Select(o => o.Id).Take(5).ToList();
        var onUs = player >= 0 && player != id ? sim.ProvincesOf(player).Where(p => sim.Claims(id, p)).ToList() : new List<int>();
        var ours = player >= 0 && player != id ? sim.ProvincesOf(id).Where(p => sim.Claims(player, p)).ToList() : new List<int>();
        if (theirs.Count == 0 && dynastic.Count == 0 && ours.Count == 0) return;
        body.AddChild(new HSeparator());
        body.AddChild(Section("Claims"));
        if (ours.Count > 0)
            body.AddChild(Ui.Text("We claim: " + string.Join(", ", ours.Select(p => $"{sim.ProvinceName(p)} ({WarDialogs.ClaimText(sim.ClaimOn(player, p)!.Value)})")), 13, Ui.Good, null, 400));
        if (onUs.Count > 0)
            body.AddChild(Ui.Text("They claim our " + string.Join(", ", onUs.Select(sim.ProvinceName)), 13, Ui.Bad, null, 400));
        var others = theirs.Where(x => !onUs.Contains(x.P)).Take(8).ToList();
        if (others.Count > 0)
            body.AddChild(Ui.Text("Claims: " + string.Join(", ", others.Select(x => $"{sim.ProvinceName(x.P)} of {sim.CountryName(sim.State.Provinces[x.P].Owner)} ({WarDialogs.ClaimText(x.K)})")),
                13, null, "Land lost in the last " + sim.D.LostClaimYears + " years, and border land whose people share this country's culture. A war for claimed land is just.", 400));
        if (dynastic.Count > 0)
            body.AddChild(Ui.Text("Dynastic claims on " + string.Join(", ", dynastic.Select(sim.CountryName)), 13, null,
                "The ruler descends from that realm's house: a just cause for war on its border land.", 400));
    }

    void AddFears(Simulation sim, int id)
    {
        var fears = sim.Threats(id).OrderByDescending(t => t.Threat).Take(4).ToList();
        if (fears.Count == 0) return;
        body.AddChild(new HSeparator());
        body.AddChild(Section("Fears"));
        foreach (var (x, t) in fears)
        {
            var b = new Breakdown();
            double now = sim.Threat(id, x, b);
            body.AddChild(Line(sim, x, $"{sim.CountryName(x)}: threat {Ui.F(t, 0)}", t >= 15 ? Ui.Bad : Ui.TextColor,
                b.Format($"Threat from {sim.CountryName(x)} (now)", now, 0) + "\n\nNeighbours who fear the same power draw together: the seed of coalitions."));
        }
    }

    void AddActions(Simulation sim, int id, int player)
    {
        var main = Main.I;
        body.AddChild(new HSeparator());
        body.AddChild(Section("Actions"));
        var al = sim.AllianceBetween(player, id);
        foreach (var kind in new[] { AllianceKind.Defensive, AllianceKind.Full })
        {
            if (al != null && al.Kind == kind) continue;
            var why = sim.CannotProposeAlliance(player, id, kind);
            var b = new Breakdown();
            double v = sim.AllianceAcceptance(id, player, kind, b);
            string tip = why ?? b.Format("Their interest in the alliance", v, 0) + $"\n\nThey agree at {Ui.F(sim.D.AllianceAcceptThreshold, 0)} or more." +
                (kind == AllianceKind.Full ? "\nA full alliance also calls each to the other's wars of aggression." : "\nA defensive alliance calls each only when the other is attacked.");
            var k = kind;
            body.AddChild(Ui.Row(6,
                Ui.Btn(kind == AllianceKind.Full ? "Propose alliance" : "Propose defensive alliance",
                    () => { var r = main.Do(new ProposeAllianceCmd(player, id, k)); main.Hud.Toast(r.Text, !r.Ok); }, tip, why != null),
                Ui.Text(why == null ? (v >= sim.D.AllianceAcceptThreshold ? "they would agree" : "they would refuse") : "", 12,
                    v >= sim.D.AllianceAcceptThreshold ? Ui.Good : Ui.Dim)));
        }
        if (al != null)
            body.AddChild(Ui.Btn("Break alliance", () => main.Do(new BreakAllianceCmd(player, id)),
                $"Costs {Ui.F(sim.D.BreakAllianceTrust, 0)} trust, and they will resent it."));
        var g = sim.GuaranteeBy(player, id);
        body.AddChild(g == null
            ? Ui.Btn("Guarantee their lands", () => main.Do(new GuaranteeCmd(player, id)),
                "Promise to defend them if attacked. They will think better of us; refusing the call later costs trust.", sim.AtWar(player, id))
            : Ui.Btn("Withdraw guarantee", () => main.Do(new GuaranteeCmd(player, id, true)), $"Costs {Ui.F(sim.D.BreakAllianceTrust * 0.5, 1)} trust."));
        if (sim.GuaranteeBy(id, player) == null && !sim.AtWar(player, id))
        {
            var gb = new Breakdown();
            double gv = sim.GuaranteeAcceptance(id, player, gb);
            body.AddChild(Ui.Btn("Ask them to guarantee our lands", () => { var r = main.Do(new RequestGuaranteeCmd(player, id)); main.Hud.Toast(r.Text, !r.Ok); },
                gb.Format("Their interest in guaranteeing us", gv, 0) + $"\n\nThey agree at {Ui.F(sim.D.AllianceAcceptThreshold, 0)} or more."));
        }
        var war = sim.WarBetween(player, id);
        if (war == null)
        {
            var why = sim.CannotDeclareWar(player, id);
            body.AddChild(Ui.Btn("Declare war...", () => WarDialogs.DeclareWar(id), why ?? "Choose a war aim; see who is likely to join each side.", why != null));
        }
    }

    void AddOwnActions(Simulation sim, int id)
    {
        var main = Main.I;
        var calls = sim.State.Diplomacy.Calls.Where(x => x.Called == id).ToList();
        if (calls.Count > 0)
        {
            body.AddChild(new HSeparator());
            body.AddChild(Section("Calls to arms"));
            foreach (var call in calls)
            {
                var w = sim.FindWar(call.WarId);
                if (w == null) continue;
                var enemies = Simulation.SideList(w, !call.Attackers);
                int days = Math.Max(0, sim.CallLapses(call) - sim.State.Day);
                double cost = call.Kind == CallKind.Offensive ? sim.D.RefuseOffensiveCallTrust : sim.D.RefuseDefensiveCallTrust;
                var reasons = sim.CallReasons(call);
                body.AddChild(Line(sim, call.Caller, $"{sim.CountryName(call.Caller)} calls us to the {w.Name}" + (call.Depth > 0 ? " (an ally's ally)" : ""), Ui.Gold,
                    $"Against {string.Join(", ", enemies.Select(sim.CountryName))}. {sim.CountryName(w.Attacker)} fights {sim.AimText(w)}." +
                    (w.Justified ? "" : " An unjust war.") + "\n\n" + reasons.Format("Reasons to answer", sim.CallScore(call), 0) +
                    (call.Depth > 0 ? "\n\nWe owe them nothing: refusing costs no trust." : "")));
                int warId = call.WarId;
                body.AddChild(Ui.Row(6,
                    Ui.Btn("Join the war", () => main.Do(new AnswerCallCmd(id, warId, true)), $"Earns {Ui.F(sim.D.AnswerCallTrust, 0)} trust and their gratitude."),
                    Ui.Btn("Refuse", () => main.Do(new AnswerCallCmd(id, warId, false)),
                        $"Costs {Ui.F(cost, 0)} trust; they will remember it, and the bond that called us ends."),
                    Ui.Text($"{days} days to answer", 12, Ui.Dim)));
            }
        }
        var offers = sim.State.Diplomacy.Proposals.Where(x => x.To == id).ToList();
        if (offers.Count > 0)
        {
            body.AddChild(new HSeparator());
            body.AddChild(Section("Offers"));
            foreach (var p in offers)
            {
                var reasons = sim.ProposalReasons(p);
                string invalid = sim.ProposalInvalid(p) ?? "";
                body.AddChild(Line(sim, p.From, $"{sim.CountryName(p.From)} {sim.ProposalText(p)}", Ui.Gold,
                    reasons.Format("Their reasons", reasons.Lines.Sum(l => l.Kind == Breakdown.Kind.Add ? l.Value : 0), 0) +
                    $"\n\nAn officer of ours would {(sim.AiAcceptsProposal(p) ? "accept" : "refuse")}." + (invalid != "" ? $"\nNo longer possible: {invalid}." : "")));
                int pid = p.Id;
                body.AddChild(Ui.Row(6,
                    Ui.Btn("Accept", () => { var r = main.Do(new AnswerProposalCmd(id, pid, true)); main.Hud.Toast(r.Text, !r.Ok); }, null, invalid != ""),
                    Ui.Btn("Refuse", () => main.Do(new AnswerProposalCmd(id, pid, false)), "They will think a little less of us."),
                    Ui.Text($"{Math.Max(0, p.Until - sim.State.Day)} days to answer", 12, Ui.Dim)));
            }
        }
        var absorbable = sim.SubjectsOf(id).ToList();
        if (absorbable.Count > 0)
        {
            body.AddChild(new HSeparator());
            foreach (int sub in absorbable)
            {
                int subject = sub;
                var no = sim.CannotAbsorb(id, subject);
                body.AddChild(Ui.Btn($"Absorb {sim.CountryName(subject)}", () => { var r = main.Do(new AbsorbSubjectCmd(id, subject)); main.Hud.Toast(r.Text, !r.Ok); },
                    no ?? $"Its lands become ours and the realm ends. Possible after {sim.D.HomageAbsorbYears} years of homage, for a subject under {Ui.Pct(sim.D.HomageAbsorbRatio)} of our value.",
                    no != null));
            }
        }
        int lord = sim.OverlordOf(id);
        if (lord >= 0)
        {
            body.AddChild(new HSeparator());
            body.AddChild(Ui.Btn($"Renounce homage to {sim.CountryName(lord)}", () => main.Do(new RenounceHomageCmd(id)),
                $"Costs {Ui.F(sim.D.RenounceHomageTrust, 0)} trust and gives {sim.CountryName(lord)} a just cause for war.", sim.AtWarAny(id)));
        }
    }

    void AddHistory(Simulation sim, int id)
    {
        var past = sim.State.Diplomacy.History.Where(r => r.Attacker == id || r.Defender == id).TakeLast(5).Reverse().ToList();
        if (past.Count == 0) return;
        body.AddChild(new HSeparator());
        body.AddChild(Section("Past wars"));
        foreach (var r in past)
        {
            string outcome = r.Outcome switch
            {
                WarResult.WhitePeace => "white peace",
                WarResult.AttackersWon => r.Attacker == id ? "won" : "lost",
                WarResult.DefendersWon => r.Defender == id ? "won" : "lost",
                WarResult.Lapsed => "lapsed under a truce",
                _ => "ended",
            };
            body.AddChild(Ui.Text($"{new Date(r.Start).Year}–{new Date(r.End).Year} {r.Name}: {outcome}" + (r.ProvincesCeded > 0 ? $", {r.ProvincesCeded} provinces ceded" : "") +
                                  (r.Truces > 0 ? $" ({r.Truces} truce{(r.Truces == 1 ? "" : "s")} within it)" : ""), 12, Ui.Dim,
                r.Events is { Count: > 0 } ev ? string.Join("\n", ev.Select(e => $"{new Date(e.Day).ToShort()}  {sim.WarEventText(e)}")) : null, 400));
        }
    }
}
