using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Standing disputes in the HUD: the war panel (a war or suspended dispute, its whole history, and the player's
/// peace, truce, renewal and resumption) and the alerts for offers waiting, a truce running out and a dispute that
/// may be taken up again. Joins the HUD through <see cref="Register"/>.
/// </summary>
public static class DisputeUi
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        // "--panel=war:<war id>"; "--panel=war:dispute": the player's dispute, else the world's with the longest
        // history; "--panel=war:make-dispute": the player's, starting a war and a truce if it has none (screenshots).
        r.Panel(new PanelSpec { Id = "war", Title = "War", Dock = Dock.Modal, Order = 122, Open = OpenArg });
        r.Alerts(new AlertSource
        {
            Id = "offers", Label = "Offers from other courts",
            Collect = (sim, pc) => sim.State.Diplomacy.Proposals.Where(p => p.To == pc).Select(p => new Alert(
                $"{sim.CountryName(p.From)} {sim.ProposalText(p)}", Severity.Warning)
            {
                Key = $"offer:{p.Id}", PauseByDefault = true, Jump = UiTarget.OpenPanel("diplomacy"),
                Tip = $"{Math.Max(0, p.Until - sim.State.Day)} days to answer in the diplomacy panel; unanswered, it lapses as a refusal.",
            }),
        });
        r.Alerts(new AlertSource
        {
            Id = "truce-ending", Label = "Truces inside wars running out",
            Collect = (sim, pc) => sim.DisputesOf(pc).Where(w => w.TruceUntil > sim.State.Day && w.TruceUntil - sim.State.Day <= 60).Select(w => new Alert(
                $"The truce in the {w.Name} runs out on {new Date(w.TruceUntil).ToShort()}", Severity.Info)
            {
                Key = $"truce:{w.Id}:{w.TruceUntil}", Jump = UiTarget.OpenPanel("war", w.Id.ToString()),
                Tip = "Then either side may take up arms again without a new cause, renew the truce or settle by treaty.",
            }),
        });
        r.Alerts(new AlertSource
        {
            Id = "dispute-open", Label = "Disputes that may be resumed",
            Collect = (sim, pc) => sim.DisputesOf(pc).Where(w => w.TruceUntil <= sim.State.Day && sim.CannotResume(pc, w) == null).Select(w => new Alert(
                $"The truce in the {w.Name} has run out: the war may be resumed", Severity.Info)
            {
                Key = $"resume:{w.Id}:{w.TruceUntil}", Jump = UiTarget.OpenPanel("war", w.Id.ToString()),
                Tip = sim.WarStatusText(w) + ". Resume it, renew the truce or settle by treaty from the war panel.",
            }),
        });
    }

    static Hud Hud => Main.I.Hud;

    static void OpenArg(string arg)
    {
        var main = Main.I;
        var sim = main.Sim;
        int player = main.Player;
        if (int.TryParse(arg, out int id)) { Open(id); return; }
        var d = player >= 0 ? sim.DisputesOf(player).FirstOrDefault() : null;
        if (arg != "make-dispute") d ??= sim.State.Diplomacy.Suspended.OrderByDescending(x => x.Events.Count).ThenBy(x => x.Id).FirstOrDefault();
        if (d == null && arg == "make-dispute" && player >= 0)
        {
            int target = sim.NeighborCountries(player).FirstOrDefault(c => sim.CannotDeclareWar(player, c) == null, -1);
            if (target >= 0 && sim.Execute(new DeclareWarCmd(player, target)).Ok)
                // A young war is not stopped at once: offer a truce each month for up to two years.
                for (int i = 0; i < 720 && d == null; i++)
                {
                    sim.Tick();
                    var fought = sim.WarBetween(player, target);
                    if (fought == null) break;
                    if (i % 30 == 29) sim.Execute(new OfferTruceCmd(player, fought.Id, sim.D.DisputeTruceYears));
                    d = sim.DisputesOf(player).FirstOrDefault();
                }
        }
        d ??= player >= 0 ? sim.WarsOf(player).FirstOrDefault() : sim.State.Wars.FirstOrDefault();
        if (d != null) Open(d.Id);
    }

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

    /// <summary>
    /// A war or standing dispute: its sides, aim and score, where it stands (fought, under a truce, open), its whole
    /// history (declaration, allies, truces, renewals, breaches, resumptions, separate peaces), and the player's
    /// actions as a side's leader: peace, a truce, renewing it, resuming the war.
    /// </summary>
    public static void Open(int warId)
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
            actions.AddChild(Ui.Btn("Negotiate peace...", () => { Hud.CloseModal(); WarDialogs.Peace(warId); }, "Settle the quarrel by treaty: it ends for good."));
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
            actions.AddChild(Ui.Btn("Make a separate peace...", () => { Hud.CloseModal(); WarDialogs.Peace(warId); }, "Leave the war; our allies fight on."));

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
                Ui.Column(2, Ui.Text("Attackers", 12, Ui.Gold), WarDialogs.Countries(sim, war.Attackers, 12)),
                Ui.Column(2, Ui.Text("Defenders", 12, Ui.Gold), WarDialogs.Countries(sim, war.Defenders, 12))),
            new HSeparator(),
            Ui.Row(8, Ui.Text("History", 13, Ui.Gold), Ui.Spacer(), Ui.Text(counts, 12, Ui.Dim)),
            Scroll(history, 560, Math.Min(260, 20 * Math.Max(1, war.Events.Count) + 8)),
            new HSeparator(),
            actions,
            Ui.Row(8, Ui.Spacer(), Ui.Btn("Close", Hud.CloseModal))));
        main.Map.SetHighlight(war.AimProvinces);
    }
}
