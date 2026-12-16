using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The Diplomacy tab of the country panel (CountryPanel.cs): standing and opinions, alliances, guarantees, homage,
/// tribute and truces, claims, fears and past wars; for a foreign country the player's actions, for the player's own
/// the calls to arms awaiting an answer. The country's wars are in its Military tab (CountrySections.cs).
/// </summary>
public static class DiplomacyPanel
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        // The top-bar button opens the country panel on this tab.
        r.Panel(new PanelSpec
        {
            Id = "diplomacy", Title = "Diplomacy", Dock = Dock.Right, Order = 40,
            // "--panel=diplomacy[:<tag or id>]": a country, the player's own by default.
            Open = arg => CountryPanel.I.Show(UiArgs.Country(arg)),
            Toggle = () => CountryPanel.I.Show(Main.I.Player, toggle: true),
            Button = TopBarSlot.Left, ButtonText = "Diplomacy",
            ButtonLabel = (sim, pc) => Calls(sim, pc) is var n && n > 0 ? $"Diplomacy ({n} call{(n > 1 ? "s" : "")} to arms)" : "Diplomacy",
            ButtonTip = (sim, pc) => Calls(sim, pc) > 0 ? "Allies call us to war: answer in the diplomacy tab." : "Our alliances, truces, claims and the opinions of other courts.",
        });
        static SectionSpec S(string id, int order, Action<VBoxContainer, SectionContext> build, Func<SectionContext, bool>? visible = null) => new()
        {
            Id = id, Host = SectionHost.Country, Tab = Tabs.Diplomacy, Order = order, Build = build,
            Visible = x => x.Sim.C(x.Id).Alive && (visible?.Invoke(x) ?? true),
        };
        var standing = S("standing", 100, Standing);
        standing.Separator = false;
        r.Section(standing);
        r.Section(S("calls", 150, (b, x) => Calls(b, x.Sim, x.Id), x => x.Player == x.Id));
        r.Section(S("relations", 200, (b, x) => AddRelations(b, x.Sim, x.Id)));
        r.Section(S("claims", 300, (b, x) => AddClaims(b, x.Sim, x.Id, x.Player)));
        r.Section(S("fears", 400, (b, x) => AddFears(b, x.Sim, x.Id)));
        r.Section(S("actions", 500, (b, x) => AddActions(b, x.Sim, x.Id, x.Player), x => x.Player >= 0 && x.Player != x.Id));
        r.Section(S("homage", 550, (b, x) => Homage(b, x.Sim, x.Id), x => x.Player == x.Id));
        r.Section(S("past-wars", 600, (b, x) => AddHistory(b, x.Sim, x.Id)));
    }

    /// <summary>Calls to arms waiting for the player's answer (shown by whatever lists alerts).</summary>
    [UiModule]
    static void RegisterAlerts(UiRegistry r) => r.Alerts(new AlertSource
    {
        Id = "calls", Label = "Calls to arms",
        Collect = (sim, pc) => sim.State.Diplomacy.Calls.Where(c => c.Called == pc).Select(c => new Alert(
            $"{sim.CountryName(c.Caller)} calls us to the {sim.FindWar(c.WarId)?.Name ?? "war"}", Severity.Urgent)
        {
            Key = $"call:{c.WarId}", PauseByDefault = true, Jump = UiTarget.OpenPanel("diplomacy"),
            Tip = $"{Math.Max(0, sim.D.CallAnswerDays - (sim.State.Day - c.Day))} days to answer in the diplomacy tab.",
        }),
    });

    static int Calls(Simulation sim, int pc) => sim.State.Diplomacy.Calls.Count(x => x.Called == pc);

    static Control Line(Simulation sim, int c, string text, Color? color = null, string? tip = null) =>
        Ui.Row(5, Ui.Swatch(Ui.Rgb(sim.C(c).Color), 12), Ui.Text(text, 13, color, tip));

    static Label Section(string text) => Ui.Text(text, 14, Ui.Gold);

    /// <summary>Trust, standing and strength; the opinions both ways, from the player's point of view.</summary>
    static void Standing(VBoxContainer body, SectionContext x)
    {
        var sim = x.Sim;
        int id = x.Id, player = x.Player;
        var c = sim.C(id);
        double trust = sim.Trust(id), standing = sim.Standing(id);
        body.AddChild(Ui.Row(12,
            Ui.Text($"Trust {Ui.F(trust, 0)}", 13, trust >= sim.D.TrustBase ? Ui.Good : Ui.Bad,
                $"How far other courts rely on this ruler's word (base {Ui.F(sim.D.TrustBase, 0)}).\n" +
                $"Breaking a truce costs {Ui.F(sim.D.TruceBreakTrust, 0)}, refusing a defensive call {Ui.F(sim.D.RefuseDefensiveCallTrust, 0)}, " +
                $"breaking an alliance {Ui.F(sim.D.BreakAllianceTrust, 0)}; answering a call earns {Ui.F(sim.D.AnswerCallTrust, 0)}.\n" +
                $"Recovers {Ui.F(sim.D.TrustRecoveryYearly, 0)} a year towards the base. Allies follow a trusted ruler more readily."),
            Ui.Text($"Standing {Ui.Signed(standing, 0)}", 13, standing >= 0 ? Ui.Good : Ui.Bad,
                $"Reputation among princes: won wars and humbled enemies raise it; unjust wars ({Ui.F(-sim.D.UnjustWarStanding, 0)}) " +
                $"and broken truces ({Ui.F(-sim.D.TruceBreakStanding, 0)}) lower it. Fades by {Ui.Pct(sim.D.StandingDecayYearly)} a year."),
            Ui.Text($"Strength {Ui.K(sim.Strength(id))}", 13, null, "Men under arms and the levies the realm could raise: what other courts weigh.")));
        if (player < 0 || player == id) return;
        var theirs = new Breakdown();
        double them = sim.Opinion(id, player, theirs);
        var ours = new Breakdown();
        double us = sim.Opinion(player, id, ours);
        body.AddChild(Ui.Row(12,
            Ui.Text($"Their opinion of us {Ui.Signed(them, 0)}", 13, them >= 0 ? Ui.Good : Ui.Bad, theirs.Format($"{c.Name}'s opinion of us", them, 0)),
            Ui.Text($"Ours of them {Ui.Signed(us, 0)}", 13, us >= 0 ? Ui.Good : Ui.Bad, ours.Format($"Our opinion of {c.Name}", us, 0))));
    }

    static void AddRelations(VBoxContainer body, Simulation sim, int id)
    {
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

    static void AddClaims(VBoxContainer body, Simulation sim, int id, int player)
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
        body.AddChild(Section("Claims"));
        if (ours.Count > 0)
            body.AddChild(Ui.Text("We claim: " + string.Join(", ", ours.Select(p => $"{sim.ProvinceName(p)} ({WarDialogs.ClaimText(sim.ClaimOn(player, p)!.Value)})")), 13, Ui.Good, null, 480));
        if (onUs.Count > 0)
            body.AddChild(Ui.Text("They claim our " + string.Join(", ", onUs.Select(sim.ProvinceName)), 13, Ui.Bad, null, 480));
        var others = theirs.Where(x => !onUs.Contains(x.P)).Take(8).ToList();
        if (others.Count > 0)
            body.AddChild(Ui.Text("Claims: " + string.Join(", ", others.Select(x => $"{sim.ProvinceName(x.P)} of {sim.CountryName(sim.State.Provinces[x.P].Owner)} ({WarDialogs.ClaimText(x.K)})")),
                13, null, "Land lost in the last " + sim.D.LostClaimYears + " years, and border land whose people share this country's culture. A war for claimed land is just.", 480));
        if (dynastic.Count > 0)
            body.AddChild(Ui.Text("Dynastic claims on " + string.Join(", ", dynastic.Select(sim.CountryName)), 13, null,
                "The ruler descends from that realm's house: a just cause for war on its border land.", 480));
    }

    static void AddFears(VBoxContainer body, Simulation sim, int id)
    {
        var fears = sim.Threats(id).OrderByDescending(t => t.Threat).Take(4).ToList();
        if (fears.Count == 0) return;
        body.AddChild(Section("Fears"));
        foreach (var (x, t) in fears)
        {
            var b = new Breakdown();
            double now = sim.Threat(id, x, b);
            body.AddChild(Line(sim, x, $"{sim.CountryName(x)}: threat {Ui.F(t, 0)}", t >= 15 ? Ui.Bad : Ui.TextColor,
                b.Format($"Threat from {sim.CountryName(x)} (now)", now, 0) + "\n\nNeighbours who fear the same power draw together: the seed of coalitions."));
        }
    }

    static void AddActions(VBoxContainer body, Simulation sim, int id, int player)
    {
        var main = Main.I;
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
        var war = sim.WarBetween(player, id);
        if (war == null)
        {
            var why = sim.CannotDeclareWar(player, id);
            body.AddChild(Ui.Btn("Declare war...", () => WarDialogs.DeclareWar(id), why ?? "Choose a war aim; see who is likely to join each side.", why != null));
        }
    }

    static void Calls(VBoxContainer body, Simulation sim, int id)
    {
        var main = Main.I;
        var calls = sim.State.Diplomacy.Calls.Where(x => x.Called == id).ToList();
        if (calls.Count > 0)
        {
            body.AddChild(Section("Calls to arms"));
            foreach (var call in calls)
            {
                var w = sim.FindWar(call.WarId);
                if (w == null) continue;
                var enemies = Simulation.SideList(w, !call.Attackers);
                int days = Math.Max(0, sim.D.CallAnswerDays - (sim.State.Day - call.Day));
                double cost = call.Kind == CallKind.Offensive ? sim.D.RefuseOffensiveCallTrust : sim.D.RefuseDefensiveCallTrust;
                body.AddChild(Line(sim, call.Caller, $"{sim.CountryName(call.Caller)} calls us to the {w.Name}", Ui.Gold,
                    $"Against {string.Join(", ", enemies.Select(sim.CountryName))}. {sim.CountryName(w.Attacker)} fights {sim.AimText(w)}." +
                    (w.Justified ? "" : " An unjust war.")));
                int warId = call.WarId;
                body.AddChild(Ui.Row(6,
                    Ui.Btn("Join the war", () => main.Do(new AnswerCallCmd(id, warId, true)), $"Earns {Ui.F(sim.D.AnswerCallTrust, 0)} trust and their gratitude."),
                    Ui.Btn("Refuse", () => main.Do(new AnswerCallCmd(id, warId, false)),
                        $"Costs {Ui.F(cost, 0)} trust; they will remember it, and the bond that called us ends."),
                    Ui.Text($"{days} days to answer", 12, Ui.Dim)));
            }
        }
    }

    static void Homage(VBoxContainer body, Simulation sim, int id)
    {
        var main = Main.I;
        int lord = sim.OverlordOf(id);
        if (lord >= 0)
            body.AddChild(Ui.Btn($"Renounce homage to {sim.CountryName(lord)}", () => main.Do(new RenounceHomageCmd(id)),
                $"Costs {Ui.F(sim.D.RenounceHomageTrust, 0)} trust and gives {sim.CountryName(lord)} a just cause for war.", sim.AtWarAny(id)));
    }

    static void AddHistory(VBoxContainer body, Simulation sim, int id)
    {
        var past = sim.State.Diplomacy.History.Where(r => r.Attacker == id || r.Defender == id).TakeLast(5).Reverse().ToList();
        if (past.Count == 0) return;
        body.AddChild(Section("Past wars"));
        foreach (var r in past)
        {
            string outcome = r.Outcome switch
            {
                WarResult.WhitePeace => "white peace",
                WarResult.AttackersWon => r.Attacker == id ? "won" : "lost",
                WarResult.DefendersWon => r.Defender == id ? "won" : "lost",
                _ => "ended",
            };
            body.AddChild(Ui.Text($"{new Date(r.Start).Year}–{new Date(r.End).Year} {r.Name}: {outcome}" + (r.ProvincesCeded > 0 ? $", {r.ProvincesCeded} provinces ceded" : ""), 12, Ui.Dim, null, 480));
        }
    }
}
