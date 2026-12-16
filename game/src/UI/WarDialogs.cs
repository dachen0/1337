using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>Declaring war (aim, provinces, justification, expected allies), the war panel (a dispute's history, truces), negotiating peace, and answering AI offers.</summary>
public static class WarDialogs
{
    static Hud Hud => Main.I.Hud;

    static PanelContainer Frame(int width, params Control[] content)
    {
        var p = new PanelContainer { CustomMinimumSize = new Vector2(width, 0) };
        p.AddChild(Ui.Column(8, content));
        return p;
    }

    static ScrollContainer Scroll(Control content, int width, int height)
    {
        var s = new ScrollContainer { CustomMinimumSize = new Vector2(width, height), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        s.AddChild(content);
        return s;
    }

    /// <summary>Country names with swatches, wrapped in a flow.</summary>
    public static Control Countries(Simulation sim, IEnumerable<int> ids, int size = 13, Func<int, string>? suffix = null)
    {
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 10);
        foreach (int c in ids)
            flow.AddChild(Ui.Row(4, Ui.Swatch(Ui.Rgb(sim.C(c).Color), 12), Ui.Text(sim.CountryName(c) + (suffix?.Invoke(c) ?? ""), size)));
        return flow;
    }

    static string CallKindText(CallKind k) => k switch
    {
        CallKind.Defensive => "defensive alliance",
        CallKind.Offensive => "alliance",
        CallKind.Guarantee => "guarantee",
        CallKind.Service => "owes homage",
        CallKind.Protection => "overlord",
        _ => k.ToString(),
    };

    // ------------------------------------------------------------------ declare war

    public static void DeclareWar(int target)
    {
        var main = Main.I;
        var sim = main.Sim;
        int player = main.Player;
        if (player < 0) return;
        var c = sim.C(target);
        var (suggested, suggestedProvinces) = sim.SuggestAim(player, target);
        var aim = suggested;
        var chosen = new List<int>(suggestedProvinces);

        var aimRow = Ui.Row(4);
        var aimButtons = new Dictionary<WarAimKind, Button>();
        var provinceList = Ui.Column(2);
        var provinceBox = Ui.Column(4, Ui.Text("Provinces to take (at most " + sim.D.MaxAimProvinces + "):", 13, Ui.Dim), Scroll(provinceList, 520, 120));
        var justLabel = Ui.Text("", 14, null, null, 520);
        var truceLabel = Ui.Text("", 13, Ui.Bad, null, 520);
        var oddsLabel = Ui.Text("", 13, null, null, 520);
        var ourAllies = Ui.Column(2);
        var theirAllies = Ui.Column(2);
        var declare = Ui.Btn("Declare war", () => { });

        bool Territorial(WarAimKind a) => a is WarAimKind.Conquest or WarAimKind.Claim;

        List<int> Choices(WarAimKind a)
        {
            if (a == WarAimKind.Claim) return sim.ClaimableProvinces(player, target).Where(p => sim.Claims(player, p)).OrderByDescending(sim.ProvinceValue).ToList();
            if (a == WarAimKind.Conquest)
                return sim.ProvincesOf(target).Where(p => sim.BordersCountry(p, player) || sim.Claims(player, p))
                    .OrderByDescending(p => sim.Claims(player, p)).ThenByDescending(sim.ProvinceValue).ToList();
            return new List<int>();
        }

        void Update()
        {
            var provs = Territorial(aim) ? chosen.ToArray() : Array.Empty<int>();
            var why = sim.CannotDeclareWar(player, target, aim, provs);
            var truce = sim.TruceBetween(player, target);
            var jb = new Breakdown();
            bool just = truce == null && sim.IsJustified(player, target, aim, provs, jb);
            string reason = string.Join("; ", jb.Lines.Select(l => l.Label));
            if (just)
            {
                justLabel.Text = $"A just war. {reason}.";
                justLabel.AddThemeColorOverride("font_color", Ui.Good);
            }
            else
            {
                justLabel.Text = (truce != null ? "An unjust war: we are bound by a truce." : "An unjust war: we have no claim and no wrong to avenge.") +
                                 $" Our standing falls by {Ui.F(sim.D.UnjustWarStanding, 0)}, {c.Name} will hate us and every neighbour will remember the aggression; " +
                                 "allies are less willing to follow.";
                justLabel.AddThemeColorOverride("font_color", Ui.Bad);
            }
            truceLabel.Visible = truce != null;
            if (truce != null)
                truceLabel.Text = $"We have a truce with {c.Name} until {new Date(truce.Until).ToShort()}. Breaking it costs {Ui.F(sim.D.TruceBreakTrust, 0)} trust " +
                                  $"and {Ui.F(sim.D.TruceBreakStanding, 0)} standing, and every court nearby will remember it for decades.";

            var (atts, defs) = sim.ExpectedAllies(player, target, just);
            FillAllies(sim, ourAllies, atts, "No one is bound to join us.");
            FillAllies(sim, theirAllies, defs, "No one is bound to defend them.");
            double ours = sim.Strength(player) + atts.Sum(x => x.Chance * sim.Strength(x.Country));
            double theirs = sim.Strength(target) + defs.Sum(x => x.Chance * sim.Strength(x.Country));
            oddsLabel.Text = $"Strength: us {Ui.K(sim.Strength(player))}, with likely allies {Ui.K(ours)}; them {Ui.K(sim.Strength(target))}, " +
                             $"with likely allies {Ui.K(theirs)}.";
            oddsLabel.TooltipText = "Men under arms (weighted by morale) plus half the manpower in reserve. Allies count by their chance of answering.";
            oddsLabel.MouseFilter = Control.MouseFilterEnum.Pass;
            oddsLabel.AddThemeColorOverride("font_color", ours >= theirs ? Ui.TextColor : Ui.Bad);
            declare.Disabled = why != null;
            declare.TooltipText = why ?? (truce != null ? "Break the truce and declare war." : $"Declare war on {c.Name}.");
            main.Map.SetHighlight(provs);
        }

        void Rebuild()
        {
            foreach (var (k, b) in aimButtons) b.SetPressedNoSignal(k == aim);
            provinceBox.Visible = Territorial(aim);
            Ui.Clear(provinceList);
            if (Territorial(aim))
            {
                var options = Choices(aim);
                chosen.RemoveAll(p => !options.Contains(p));
                if (options.Count == 0) provinceList.AddChild(Ui.Text(aim == WarAimKind.Claim ? "We have no claim on their land." : "None of their land borders ours.", 13, Ui.Dim));
                foreach (int p in options)
                {
                    var kind = sim.ClaimOn(player, p);
                    string label = $"{sim.ProvinceName(p)}  ({Ui.F(sim.TotalPop(p), 1)}k people)" + (kind != null ? $"  claim: {ClaimText(kind.Value)}" : "");
                    var cb = new CheckBox { Text = label, ButtonPressed = chosen.Contains(p), FocusMode = Control.FocusModeEnum.None };
                    int province = p;
                    cb.Toggled += on =>
                    {
                        if (on && !chosen.Contains(province)) chosen.Add(province);
                        if (!on) chosen.Remove(province);
                        Update();
                    };
                    provinceList.AddChild(cb);
                }
            }
            Update();
        }

        foreach (var a in new[] { WarAimKind.Claim, WarAimKind.Conquest, WarAimKind.Tribute, WarAimKind.Subjugation, WarAimKind.Humble })
        {
            var kind = a;
            var b = Ui.Btn(Simulation.AimName(a), () =>
            {
                aim = kind;
                if (Territorial(kind) && chosen.Count == 0)
                    chosen.AddRange(Choices(kind).Take(kind == WarAimKind.Claim ? sim.D.MaxAimProvinces : 1));
                Rebuild();
            }, AimTip(sim, a));
            b.ToggleMode = true;
            var probe = Territorial(a) ? Choices(a).Take(1).ToArray() : Array.Empty<int>();
            if (Territorial(a) && probe.Length == 0) { b.Disabled = true; b.TooltipText = a == WarAimKind.Claim ? "We have no claim on their land." : "None of their land borders ours."; }
            else if (sim.CannotDeclareWar(player, target, a, probe) is { } no && !Territorial(a)) { b.Disabled = true; b.TooltipText = no; }
            aimButtons[a] = b;
            aimRow.AddChild(b);
        }

        declare.Pressed += () =>
        {
            var provs = Territorial(aim) ? chosen.ToArray() : Array.Empty<int>();
            Hud.CloseModal();
            var r = main.Do(new DeclareWarCmd(player, target, aim, provs));
            if (!r.Ok) Hud.Toast(r.Text, true);
        };

        Hud.OpenModal(Frame(560,
            Ui.Row(8, Ui.Swatch(Ui.Rgb(c.Color), 18), Ui.Header($"War on {c.Name}")),
            Ui.Text("War aim: what we fight for. The peace will be judged by it; a war for land we do not claim is unjust.", 13, Ui.Dim, null, 540),
            aimRow,
            provinceBox,
            justLabel,
            truceLabel,
            new HSeparator(),
            Ui.Text("Who is likely to join (and why some will stay out):", 13, Ui.Dim),
            Ui.Row(16, Ui.Column(2, Ui.Text("On our side", 13, Ui.Gold), ourAllies), Ui.Column(2, Ui.Text("On their side", 13, Ui.Gold), theirAllies)),
            oddsLabel,
            Ui.Text($"After the peace there is a {sim.D.TruceYears}-year truce ({sim.D.TruceYearsWhitePeace} after a white peace).", 12, Ui.Dim),
            Ui.Row(8, Ui.Spacer(), declare, Ui.Btn("Cancel", Hud.CloseModal))));
        Rebuild();
    }

    static void FillAllies(Simulation sim, VBoxContainer box, List<Simulation.ExpectedAlly> list, string none)
    {
        Ui.Clear(box);
        box.CustomMinimumSize = new Vector2(250, 0);
        if (list.Count == 0) { box.AddChild(Ui.Text(none, 12, Ui.Dim, null, 250)); return; }
        foreach (var x in list.OrderByDescending(x => x.Chance))
        {
            string text = x.Excuse != null ? $"{sim.CountryName(x.Country)}: will stay out" : $"{sim.CountryName(x.Country)}: {Ui.Pct(x.Chance)}";
            string tip = $"{sim.CountryName(x.Country)} ({CallKindText(x.Kind)})." + (x.Excuse != null ? $"\nExcused: {x.Excuse}." : "\nThe chance they answer the call to arms.");
            box.AddChild(Ui.Row(4, Ui.Swatch(Ui.Rgb(sim.C(x.Country).Color), 12),
                Ui.Text(text, 12, x.Excuse != null ? Ui.Dim : x.Chance >= 0.5 ? Ui.TextColor : Ui.Dim, tip)));
        }
    }

    static string AimTip(Simulation sim, WarAimKind a) => a switch
    {
        WarAimKind.Claim => "Take provinces we claim: land we lost, land of our people, or a dynastic right. A just war.",
        WarAimKind.Conquest => "Take border provinces. Unjust unless we claim every one of them.",
        WarAimKind.Tribute => $"Make them pay a share of their income for up to {sim.D.MaxTributeYears} years.",
        WarAimKind.Subjugation => "Make their ruler do homage: they pay dues, follow us to war and may not fight us.",
        WarAimKind.Humble => "Make them admit defeat: our standing rises and theirs falls.",
        _ => "",
    };

    public static string ClaimText(ClaimKind k) => k switch
    {
        ClaimKind.Lost => "lost to them",
        ClaimKind.Cultural => "our people",
        ClaimKind.Dynastic => "dynastic",
        _ => k.ToString(),
    };

    // ------------------------------------------------------------------ the war panel

    /// <summary>
    /// A war or standing dispute: its sides, aim and score, where it stands (fought, under a truce, open), its whole
    /// history (declaration, allies, truces, renewals, breaches, resumptions, separate peaces), and the player's
    /// actions as a side's leader: peace, a truce, renewing it, resuming the war.
    /// </summary>
    public static void War(int warId)
    {
        var main = Main.I;
        var sim = main.Sim;
        var war = sim.FindDispute(warId);
        if (war == null) return;
        int player = main.Player;
        int pov = Simulation.SideOf(war, player) != 0 ? player : war.Attacker;
        var wsb = new Breakdown();
        double ws = sim.WarScore(war, pov, wsb);
        var status = Ui.Text(sim.WarStatusText(war), 14, war.Suspended ? Ui.Gold : Ui.Bad, null, 540);

        var history = Ui.Column(2);
        foreach (var e in war.Events)
            history.AddChild(Ui.Row(8, Ui.Text(new Date(e.Day).ToShort(), 12, Ui.Dim) , Ui.Text(sim.WarEventText(e), 12,
                e.Kind is WarEventKind.Truce or WarEventKind.Renewed ? Ui.Gold : e.Kind == WarEventKind.Broken ? Ui.Bad : Ui.TextColor, null, 420)));
        string counts = $"{war.Truces} truce{(war.Truces == 1 ? "" : "s")}, {war.Renewals} renewed, {war.Breaches} broken, {war.Resumptions} resumed when they ran out";

        var actions = Ui.Row(6);
        if (player >= 0 && Simulation.IsLeader(war, player))
        {
            int enemy = Simulation.Enemy(war, player);
            actions.AddChild(Ui.Btn("Negotiate peace...", () => { Hud.CloseModal(); Peace(warId); }, "Settle the quarrel by treaty: it ends for good."));
            if (!war.Suspended)
            {
                bool agree = sim.AcceptsTruce(enemy, war, out var why);
                actions.AddChild(Ui.Btn($"Propose a truce ({sim.D.DisputeTruceYears} years)", () => Do(new OfferTruceCmd(player, warId, sim.D.DisputeTruceYears)),
                    "The fighting stops and the armies go home; the war aims stay open and either side may take up arms when the truce runs out.\n" +
                    (sim.IsPlayer(enemy) ? "They will decide." : (agree ? "They would agree." : "They would refuse: " + why)), sim.CannotSuspend(player, war) != null));
            }
            else
            {
                bool early = sim.State.Day < war.TruceUntil;
                bool agree = sim.AcceptsTruce(enemy, war, out var why);
                actions.AddChild(Ui.Btn($"Renew the truce ({sim.D.DisputeRenewYears} years)", () => Do(new OfferTruceCmd(player, warId, sim.D.DisputeRenewYears)),
                    sim.IsPlayer(enemy) ? "They will decide." : (agree ? "They would agree." : "They would refuse: " + why), sim.CannotRenew(player, war) != null));
                var no = sim.CannotResume(player, war);
                actions.AddChild(Ui.Btn(early ? "Break the truce" : "Resume the war", () => Do(new ResumeWarCmd(player, warId)),
                    no ?? (early
                        ? $"The truce runs until {new Date(war.TruceUntil).ToShort()}. Breaking it costs {Ui.F(sim.D.TruceBreakTrust, 0)} trust and {Ui.F(sim.D.TruceBreakStanding, 0)} standing, and every court nearby will remember it."
                        : "The truce has run out: the war goes on with its old aims, at no cost to our word."), no != null));
            }
        }
        else if (player >= 0 && Simulation.SideOf(war, player) != 0)
            actions.AddChild(Ui.Btn("Make a separate peace...", () => { Hud.CloseModal(); Peace(warId); }, "Leave the war; our allies fight on."));

        void Do(Command cmd)
        {
            Hud.CloseModal();
            var r = main.Do(cmd);
            Hud.Toast(r.Text, !r.Ok);
        }

        Hud.OpenModal(Frame(580,
            Ui.Row(8, Ui.Header(war.Name), Ui.Spacer(),
                Ui.Text($"War score {Ui.Signed(ws, 0)}%" + (pov == player ? "" : $" for {sim.CountryName(pov)}"), 15, ws >= 0 ? Ui.Good : Ui.Bad, wsb.Format("War score", ws, 0, "%"))),
            status,
            Ui.Text($"{sim.CountryName(war.Attacker)} fights {sim.AimText(war)}." + (war.Justified ? "" : " An unjust war.") +
                    $" Declared {new Date(war.StartDay).ToShort()}.", 13, Ui.Dim, null, 560),
            Ui.Row(16,
                Ui.Column(2, Ui.Text("Attackers", 12, Ui.Gold), Countries(sim, war.Attackers, 12)),
                Ui.Column(2, Ui.Text("Defenders", 12, Ui.Gold), Countries(sim, war.Defenders, 12))),
            new HSeparator(),
            Ui.Row(8, Ui.Text("History", 13, Ui.Gold), Ui.Spacer(), Ui.Text(counts, 12, Ui.Dim)),
            Scroll(history, 560, Math.Min(260, 20 * Math.Max(1, war.Events.Count) + 8)),
            new HSeparator(),
            actions,
            Ui.Row(8, Ui.Spacer(), Ui.Btn("Close", Hud.CloseModal))));
        main.Map.SetHighlight(war.AimProvinces);
    }

    // ------------------------------------------------------------------ peace

    public static void Peace(int warId)
    {
        var main = Main.I;
        var sim = main.Sim;
        var war = sim.FindDispute(warId);
        int player = main.Player;
        if (war == null || player < 0 || Simulation.SideOf(war, player) == 0) return;
        bool leader = Simulation.IsLeader(war, player);
        int to = Simulation.Enemy(war, player);
        bool demand = sim.WarScore(war, player) >= 0;
        var selected = new List<int>();
        double gold = 0;
        int tribute = 0;
        bool homage = false, humble = false;

        var list = Ui.Column(2);
        var goldBox = new SpinBox { MinValue = 0, Step = 1, CustomMinimumSize = new Vector2(110, 0) };
        var tributeBox = new SpinBox { MinValue = 0, MaxValue = sim.D.MaxTributeYears, Step = 1, CustomMinimumSize = new Vector2(80, 0),
            TooltipText = $"Years of tribute: {Ui.Pct(sim.D.TributeShare)} of their income, paid monthly." };
        var homageBox = new CheckBox { Text = "Homage", FocusMode = Control.FocusModeEnum.None,
            TooltipText = "Their ruler does homage: dues each month, they follow the overlord to war and may not fight them." };
        var humbleBox = new CheckBox { Text = "Admit defeat", FocusMode = Control.FocusModeEnum.None,
            TooltipText = "The loser admits defeat: the winner's standing rises, the loser's falls." };
        var costLabel = Ui.Text("", 14);
        var verdict = Ui.Text("", 14, null, null, 520);
        var sendBtn = Ui.Btn("Send offer", () => { });
        var whiteBtn = Ui.Btn("White peace", () => { }, "End the war (or our part in it) with nothing changing hands.");
        var demandBtn = Ui.Btn("We demand", () => { }, "Ask them for provinces, gold, tribute or homage.");
        var concedeBtn = Ui.Btn("We concede", () => { }, "Offer them provinces, gold, tribute or homage to end the war.");
        demandBtn.ToggleMode = concedeBtn.ToggleMode = true;
        var wsLabel = Ui.Text("", 15);
        var counterpartRow = Ui.Row(4);

        int Beneficiary() => demand ? player : to;
        int Giver() => demand ? to : player;
        PeaceTerms Terms() => new(Beneficiary(), selected.ToArray(), gold, tribute, homage, humble);

        void Update()
        {
            var t = Terms();
            var cb = new Breakdown();
            double cost = sim.PeaceCost(war, Giver(), t, cb);
            var why = sim.CannotOfferPeace(player, war, to, t);
            bool ok = sim.EvaluatePeace(to, war, player, t, out var reason);
            costLabel.Text = $"Worth {Ui.F(cost, 0)}% of war score";
            costLabel.TooltipText = cb.Lines.Count > 0 ? cb.Format("Value of the terms", cost, 0, "%") : "Nothing changes hands.";
            costLabel.MouseFilter = Control.MouseFilterEnum.Pass;
            var wb = new Breakdown();
            double will = sim.Willingness(to, war, wb);
            if (why != null) { verdict.Text = why; verdict.AddThemeColorOverride("font_color", Ui.Bad); }
            else if (sim.IsPlayer(to)) { verdict.Text = "They will decide."; verdict.AddThemeColorOverride("font_color", Ui.TextColor); }
            else
            {
                verdict.Text = (ok ? "They will accept. " : "They will refuse. ") + reason;
                verdict.AddThemeColorOverride("font_color", ok ? Ui.Good : Ui.Bad);
            }
            verdict.TooltipText = wb.Format($"{sim.CountryName(to)}'s willingness to make peace", will, 0);
            verdict.MouseFilter = Control.MouseFilterEnum.Pass;
            sendBtn.Disabled = why != null;
            var wsb = new Breakdown();
            double ws = sim.WarScore(war, player, wsb);
            wsLabel.Text = $"War score {Ui.Signed(ws, 0)}%";
            wsLabel.TooltipText = wsb.Format("War score", ws, 0, "%");
            wsLabel.MouseFilter = Control.MouseFilterEnum.Pass;
            wsLabel.AddThemeColorOverride("font_color", ws >= 0 ? Ui.Good : Ui.Bad);
            main.Map.SetHighlight(selected);
        }

        void Rebuild()
        {
            selected.Clear();
            gold = 0; tribute = 0; homage = false; humble = false;
            demandBtn.SetPressedNoSignal(demand);
            concedeBtn.SetPressedNoSignal(!demand);
            homageBox.SetPressedNoSignal(false);
            humbleBox.SetPressedNoSignal(false);
            tributeBox.SetValueNoSignal(0);
            Ui.Clear(list);
            int giver = Giver();
            goldBox.MaxValue = Math.Max(0, Math.Floor(sim.C(giver).Treasury));
            goldBox.SetValueNoSignal(0);
            bool full = Simulation.IsFullPeace(war, player, to);
            // Only the parties to the peace give land; in a separate peace the junior gives or gets its own.
            var provinces = sim.ProvincesOf(giver)
                .OrderByDescending(p => Simulation.SideOf(war, sim.State.Provinces[p].Controller) == Simulation.SideOf(war, Beneficiary()))
                .ThenByDescending(p => war.AimProvinces.Contains(p))
                .ThenByDescending(sim.ProvinceValue).ToList();
            foreach (int p in provinces)
            {
                double single = sim.PeaceCost(war, giver, new PeaceTerms(Beneficiary(), new[] { p }));
                bool occupied = Simulation.SideOf(war, sim.State.Provinces[p].Controller) == Simulation.SideOf(war, Beneficiary());
                string tags = (occupied ? "  occupied" : "") + (war.AimProvinces.Contains(p) ? "  war aim" : "") +
                              (sim.Claims(Beneficiary(), p) ? "  claimed" : "") + (sim.C(giver).Capital == p ? "  capital" : "");
                var cb = new CheckBox { Text = $"{sim.ProvinceName(p)}  {Ui.F(single, 0)}%{tags}", FocusMode = Control.FocusModeEnum.None };
                int province = p;
                cb.Toggled += on => { if (on) selected.Add(province); else selected.Remove(province); Update(); };
                list.AddChild(cb);
            }
            homageBox.Disabled = !full && !Simulation.IsLeader(war, giver);
            Ui.Clear(counterpartRow);
            if (leader)
            {
                counterpartRow.AddChild(Ui.Text("With:", 13, Ui.Dim));
                foreach (int e in Simulation.SideList(war, Simulation.SideOf(war, player) < 0))
                {
                    int enemy = e;
                    var b = Ui.Btn(sim.CountryName(e) + (Simulation.IsLeader(war, e) ? "" : " (separate)"), () => { to = enemy; Rebuild(); },
                        Simulation.IsLeader(war, e) ? "The whole war ends." : $"Only {sim.CountryName(e)} leaves the war; it goes on with the others.");
                    b.ToggleMode = true;
                    b.SetPressedNoSignal(e == to);
                    counterpartRow.AddChild(b);
                }
            }
            else counterpartRow.AddChild(Ui.Text($"A separate peace with {sim.CountryName(to)}: we leave the war, our allies fight on.", 13, Ui.Gold, null, 520));
            Update();
        }

        demandBtn.Pressed += () => { demand = true; Rebuild(); };
        concedeBtn.Pressed += () => { demand = false; Rebuild(); };
        goldBox.ValueChanged += v => { gold = v; Update(); };
        tributeBox.ValueChanged += v => { tribute = (int)v; Update(); };
        homageBox.Toggled += on => { homage = on; Update(); };
        humbleBox.Toggled += on => { humble = on; Update(); };

        void Send(bool white)
        {
            var t = white ? PeaceTerms.White(player) : Terms();
            Hud.CloseModal();
            var r = main.Do(new OfferPeaceCmd(player, war.Id, t.Beneficiary, t.Provinces.ToArray(), t.Gold, t.TributeYears, t.Homage, t.Humble, to));
            Hud.Toast(r.Text, !r.Ok);
        }
        sendBtn.Pressed += () => Send(false);
        whiteBtn.Pressed += () => Send(true);

        Hud.OpenModal(Frame(560,
            Ui.Row(8, Ui.Header(war.Name), Ui.Spacer(), wsLabel),
            Ui.Text($"{sim.CountryName(war.Attacker)} fights {sim.AimText(war)}.", 13, Ui.Dim, null, 540),
            Ui.Row(16,
                Ui.Column(2, Ui.Text("Attackers", 12, Ui.Gold), Countries(sim, war.Attackers, 12)),
                Ui.Column(2, Ui.Text("Defenders", 12, Ui.Gold), Countries(sim, war.Defenders, 12))),
            counterpartRow,
            Ui.Row(6, demandBtn, concedeBtn),
            Ui.Text("Provinces to hand over (occupied land and the war aim are cheaper):", 13, Ui.Dim),
            Scroll(list, 540, 200),
            Ui.Row(8, Ui.Text("Gold:"), goldBox, Ui.Text("Tribute years:"), tributeBox, homageBox, humbleBox),
            Ui.Row(8, Ui.Spacer(), costLabel),
            verdict,
            Ui.Row(8, whiteBtn, Ui.Spacer(), sendBtn, Ui.Btn("Cancel", Hud.CloseModal))));
        Rebuild();
    }

    /// <summary>Plain-language terms of a peace, from the point of view of country pov.</summary>
    public static string TermsText(Simulation sim, int pov, int beneficiary, IReadOnlyList<int> provinces, double gold, int tributeYears, bool homage, bool humble)
    {
        var parts = new List<string>();
        if (provinces.Count > 0) parts.Add(string.Join(", ", provinces.Select(sim.ProvinceName)));
        if (gold > 0) parts.Add($"{Ui.F(gold, 0)} gold");
        if (tributeYears > 0) parts.Add($"tribute for {tributeYears} years");
        if (homage) parts.Add("homage");
        if (humble) parts.Add("an admission of defeat");
        if (parts.Count == 0) return "a white peace: nothing changes hands.";
        return (beneficiary == pov ? "they give us " : "we give them ") + string.Join(", ", parts) + ".";
    }

    /// <summary>An AI country proposes peace to the player.</summary>
    public static void Offer(PeaceOffer o)
    {
        var main = Main.I;
        var sim = main.Sim;
        var war = sim.FindDispute(o.WarId);
        if (war == null) return;
        int player = main.Player;
        bool weGain = o.Beneficiary == player;
        bool separate = !Simulation.IsFullPeace(war, o.From, o.To);
        string what = TermsText(sim, player, o.Beneficiary, o.Provinces, o.Gold, o.TributeYears, o.Homage, o.Humble);
        double ws = sim.WarScore(war, player);
        main.Map.SetHighlight(o.Provinces);
        Hud.OpenModal(Frame(480,
            Ui.Header($"{sim.CountryName(o.From)} proposes {(separate ? "a separate peace" : "peace")}"),
            Ui.Text(war.Name + (separate ? $": only {sim.CountryName(Simulation.IsLeader(war, o.From) ? o.To : o.From)} leaves the war." : "."), 13, Ui.Dim, null, 460),
            Ui.Text($"Terms: {what}", 14, weGain || what.StartsWith("a white") ? Ui.Good : Ui.Bad, null, 460),
            Ui.Text($"Current war score: {Ui.Signed(ws, 0)}% in our favour.", 13, Ui.Dim),
            Ui.Row(8, Ui.Spacer(),
                Ui.Btn("Accept", () => { Hud.CloseModal(); main.Do(new RespondPeaceCmd(player, o.Id, true)); }),
                Ui.Btn("Refuse", () => { Hud.CloseModal(); main.Do(new RespondPeaceCmd(player, o.Id, false)); }))));
    }
}
