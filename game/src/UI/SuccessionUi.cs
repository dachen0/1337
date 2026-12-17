using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Contested successions, depositions and risings in the HUD (docs/design/succession_wars.md): the country panel's
/// "Crown and succession" section (the law, the heir and the candidates with their claims and the lords' backing, an
/// open contest with each lord's lean, recorded claims, risings and their aims, attainted houses; the player's
/// commands), the declare-war dialog's line on claims and risings, and alerts for an open contest and a party forming
/// around a claimant. The lords' demand at a rising is an offer (diplomacy's Proposal) and shows with the others.
/// </summary>
public static class SuccessionUi
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.Section(new SectionSpec
        {
            Id = "succession", Host = SectionHost.Country, Tab = Tabs.Realm, Order = 400,
            Visible = x => x.Sim.State.Countries[x.Id].Alive && x.Sim.State.Countries[x.Id].Ruler >= 0,
            Signature = x => x.Sim.CharacterVersion * 31L + x.Sim.State.Day / 30 + x.Sim.State.Succession.Contests.Count * 7L,
            Build = (body, x) => CountrySection(body, x.Sim, x.Id, x.Player),
        });
        // "--succession[=country id|demand]": the crown and succession of a realm (default: ours) in a dialog; "demand"
        // has a restive lord of ours put his demand through the realm's own code and opens the business (screenshots).
        r.Panel(new PanelSpec { Id = "succession", Title = "Crown and succession", Dock = Dock.Modal, Order = 124, Open = OpenArg, Flag = "succession" });
        r.Section(new SectionSpec
        {
            Id = "succession-war", Host = SectionHost.DeclareWar, Order = 400,
            Build = (body, x) => DeclareWarSection(body, x.Sim, x.Id, x.Player),
        });
        r.Alerts(new AlertSource
        {
            Id = "contest", Label = "Contested successions",
            Collect = (sim, pc) => sim.State.Succession.Contests.Where(c => c.Realm == pc).Select(c => new Alert(
                $"The succession is contested: the lords decide on {new Date(c.Decides).ToShort()}", Severity.Urgent)
            {
                Key = $"contest:{c.Id}", PauseByDefault = true, Jump = UiTarget.Country(pc),
                Tip = "Candidates: " + string.Join(", ", c.Candidates.Select(id => sim.Ch(id) is { } ch ? sim.NameOf(ch) : "?")) +
                      ". Each lord's lean is in the realm tab of our country panel. Gifts and privileges sway the waverers.",
            }),
        });
        r.Alerts(new AlertSource
        {
            Id = "claimant", Label = "A party forms around a claimant",
            Collect = (sim, pc) => PartyAlert(sim, pc),
        });
    }

    // A party's strength is worked out at most once a month (the lords' choice over the realm).
    static int partyDay = int.MinValue, partyRealm = -1;
    static Alert[] partyAlerts = Array.Empty<Alert>();

    static IEnumerable<Alert> PartyAlert(Simulation sim, int pc)
    {
        if (pc < 0 || sim.LordsOf(pc).Count == 0) return Array.Empty<Alert>();
        if (partyRealm == pc && sim.State.Day - partyDay < 30 && sim.State.Day >= partyDay) return partyAlerts;
        partyRealm = pc;
        partyDay = sim.State.Day;
        partyAlerts = Array.Empty<Alert>();
        var ruler = sim.RulerOf(pc);
        if (ruler == null) return partyAlerts;
        var (claimant, share) = sim.StrongestParty(pc);
        if (claimant == null || share < sim.Data.Succession.RiseShare * 0.6) return partyAlerts;
        bool could = share >= sim.Data.Succession.RiseShare;
        partyAlerts = new[]
        {
            new Alert(could ? $"{sim.NameOf(claimant)} could rise for the crown ({share:P0} of the lords)" : $"A party forms around {sim.NameOf(claimant)} ({share:P0} of the lords)",
                could ? Severity.Urgent : Severity.Warning)
            {
                Key = $"party:{claimant.Id}:{(could ? 1 : 0)}", Jump = UiTarget.Character(claimant.Id),
                Tip = $"Past {sim.Data.Succession.RiseShare:P0} an ambitious claimant may rise; past {sim.Data.Succession.DeposeShare:P0} the lords depose the king without a battle. " +
                      "Gifts, privileges and an heir sworn to by the lords hold them.",
            },
        };
        return partyAlerts;
    }

    static void OpenArg(string arg)
    {
        var main = Main.I;
        var sim = main.Sim;
        int player = main.Player;
        if (arg == "demand" && player >= 0)
        {
            // The least loyal lord away from the capital, with those as restive as he, puts his demand.
            var lords = sim.LordsOf(player).Select(id => sim.State.Realm.Lords[id])
                .Where(l => l.Seat != sim.C(player).Capital && sim.LordHead(l) is { } h && sim.IsAdult(h))
                .OrderBy(l => l.Loyalty).ThenBy(l => l.Id).ToList();
            if (lords.Count > 0 && sim.RiseOrDemand(lords[0], lords.Take(Math.Max(1, lords.Count / 3)).Select(l => l.Id).ToList()))
            {
                int n = sim.OpenBusiness(player).FindIndex(it => it.Kind == LordsDemandKind.Key);
                UiRegistry.I.Open("business", n >= 0 ? (n + 1).ToString() : "");
                return;
            }
        }
        int c = int.TryParse(arg, out int id) ? id : player;
        if (c < 0 || c >= sim.State.Countries.Count) return;
        var body = Ui.Column(6);
        CountrySection(body, sim, c, player);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(600, 560), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(body);
        var frame = new PanelContainer { CustomMinimumSize = new Vector2(620, 0) };
        frame.AddChild(Ui.Column(8, Ui.Row(8, Ui.Text(sim.CountryName(c), 18, Ui.Gold), Ui.Spacer(), Ui.Btn(" x ", () => main.Hud.CloseModal(), "Close")), scroll));
        main.Hud.OpenModal(frame);
    }

    static Label Line(string text, string? tip = null, Color? color = null) => Ui.Text(text, 13, color ?? Ui.TextColor, tip, 520);

    static Button CharacterBtn(Simulation sim, Character c, string text, string? tip = null) =>
        Ui.Btn(text, () => ChronicleUi.ShowCharacter(c.Id), tip);

    static void CountrySection(VBoxContainer body, Simulation sim, int c, int player)
    {
        var country = sim.State.Countries[c];
        var ruler = sim.RulerOf(c);
        if (ruler == null) return;
        var cs = sim.SuccessionOf(c);
        var x = sim.State.Succession;
        body.AddChild(Ui.Header("Crown and succession"));
        string law = country.Succession switch
        {
            SuccessionLaw.MalePreference => "Primogeniture (sons before daughters)",
            SuccessionLaw.Agnatic => "Agnatic primogeniture (men through men)",
            SuccessionLaw.Elective => "Elective (the lords choose among the royal house)",
            SuccessionLaw.Lineage => $"Lineage ({country.Lineage?.Descent.ToString().ToLowerInvariant() ?? "agnatic"}: the grown men of the royal kin, the strongest claim{(country.Lineage?.Rotation == true ? " or the branch whose turn it is" : "")})", // Lineage.cs
            _ => country.Succession.ToString(),
        };
        body.AddChild(Line($"{law}; {Simulation.FemaleRuleName(cs.FemaleRule)}." +
                           (cs.Depositions > 0 ? $" Kings deposed here: {cs.Depositions}." : "") +
                           (cs.CouncilUntil > sim.State.Day ? $" A council of the lords governs with the king until {new Date(cs.CouncilUntil).Year}." : "")));
        var vb = new Breakdown();
        double vul = sim.Vulnerability(c, ruler, vb);
        if (vul < 0) body.AddChild(Line($"The king's hold on the lords is weakened ({Ui.F(vul, 0)})", vb.Format("Weakness", vul, 0), Ui.Bad));

        // The candidates: claim, and the lords' backing now.
        var line = sim.LineFrom(c, ruler);
        var cands = sim.Candidates(c, ruler, ruler, line);
        if (cands.Count > 0 && sim.LordsOf(c).Count > 0)
        {
            var ids = cands.Select(k => k.C.Id).ToList();
            var choice = sim.Choose(c, ids, ruler.Id, line: line, vulnerable: true);
            var grid = new GridContainer { Columns = 3 };
            grid.AddThemeConstantOverride("h_separation", 12);
            for (int i = 0; i < ids.Count && i < 5; i++)
            {
                var ch = cands[i].C;
                var cb = new Breakdown();
                double claim = sim.ClaimStrength(c, ch, line, ruler, cb);
                string who = ch == ruler ? $"{sim.NameOf(ch)} (the crown)" : (line.Law.Count > 0 && line.Law[0] == ch ? $"{sim.NameOf(ch)} (heir)" : sim.NameOf(ch));
                grid.AddChild(CharacterBtn(sim, ch, who, sim.Describe(ch)));
                grid.AddChild(Ui.Text($"claim {Ui.F(claim, 0)}", 13, Ui.TextColor, cb.Format("Claim", claim, 0)));
                grid.AddChild(Ui.Text($"lords {Ui.Pct(choice.ShareOf(ch.Id))}", 13, ch == ruler ? Ui.Good : Ui.Dim,
                    "Share of the realm's strength (lords by the men they can bring, and the crown's own) that would back him now, after the bandwagon rounds."));
            }
            body.AddChild(grid);
        }

        // An open contest: each lord's lean, with its reasons.
        foreach (var ct in x.Contests.Where(k => k.Realm == c))
        {
            body.AddChild(Ui.Text($"The succession is contested: the lords decide on {new Date(ct.Decides).ToShort()}", 14, Ui.Gold));
            var alive = ct.Candidates.Where(id => sim.Ch(id) is { Alive: true }).ToList();
            if (alive.Count < 2) continue;
            var res = sim.Choose(c, alive, ct.Incumbent, keepLeans: true);
            body.AddChild(Line(string.Join(", ", alive.Select((id, i) => $"{sim.NameOf(sim.Ch(id)!)} {Ui.Pct(res.Shares[i])}"))));
            var col = Ui.Column(1);
            for (int v = 0; v < res.Leans.Count; v++)
            {
                var lean = res.Leans[v];
                if (lean.Voter.Kind == VoterKind.Crown) continue;
                string pick = lean.Waits ? "waits to see who wins" : lean.Choice >= 0 ? sim.NameOf(sim.Ch(alive[lean.Choice])!) : "-";
                string tip = "";
                for (int i = 0; i < alive.Count; i++)
                {
                    var b = sim.LeanBreakdown(res, v, i);
                    tip += (tip.Length > 0 ? "\n\n" : "") + b.Format(sim.NameOf(sim.Ch(alive[i])!), lean.Scores[i], 0);
                }
                col.AddChild(Line($"{lean.Voter.Label}: {pick}", tip, lean.Waits ? Ui.Dim : Ui.TextColor));
            }
            body.AddChild(col);
        }

        // Recorded claims on this crown.
        var claims = sim.ClaimsOn(c).Where(k => sim.Ch(k.Claimant) is { Alive: true }).ToList();
        if (claims.Count > 0)
        {
            body.AddChild(Ui.Text("Claims to the crown", 13, Ui.Gold));
            foreach (var cl in claims.Take(6))
            {
                var ch = sim.Ch(cl.Claimant)!;
                var cb = new Breakdown();
                double v = sim.ClaimStrength(c, ch, line, ruler, cb);
                string basis = cl.Basis switch
                {
                    ClaimBasis.Deposed => "a deposed line",
                    ClaimBasis.LostContest => "lost a contest",
                    ClaimBasis.SwornHeir => "sworn heir",
                    _ => "inherited",
                };
                string extra = (cl.Pressed ? ", pressed" : "") + (cl.Backer >= 0 ? $", backed by {sim.CountryName(cl.Backer)}" : "") +
                               (sim.IsCaptive(ch.Id) ? ", a captive" : "");
                body.AddChild(Ui.Row(8, CharacterBtn(sim, ch, sim.NameOf(ch), sim.Describe(ch)),
                    Ui.Text($"{basis} ({new Date(cl.Since).Year}){extra}: claim {Ui.F(v, 0)}", 13, Ui.TextColor, cb.Format("Claim", v, 0))));
            }
        }

        // Risings against this crown, and their aims.
        foreach (var rs in x.Risings.Where(k => k.Crown == c && k.Outcome == 0))
        {
            string aim = rs.Aim == RisingAim.Crown && sim.Ch(rs.Claimant) is { } cl ? $"the crown, for {sim.NameOf(cl)}" : Simulation.AimLabel(rs.Aim);
            body.AddChild(Line($"{sim.CountryName(rs.Country)} has risen for {aim} ({Ui.Pct(rs.Share)} of the realm's strength, since {new Date(rs.Day).Year})",
                "A rising states its aim when it starts: redress (terms that bind the crown, or attainder), the crown (a claimant crowned, or a council forced on the king) or independence (only a coherent edge of the realm).",
                Ui.Bad));
        }
        foreach (var d in x.Demands.Where(k => k.Realm == c))
        {
            var b = new Breakdown();
            sim.DemandReasons(d, b);
            body.AddChild(Line($"{sim.DemandTitle(d)}: answer by {new Date(d.Until).ToShort()} (offers, in the diplomacy panel)", b.Format("Their grievances", 0, 0), Ui.Gold));
        }

        // Attainted houses the crown may restore.
        var attainted = x.Attainders.Where(a => a.Realm == c && !a.Restored).ToList();
        if (attainted.Count > 0)
        {
            body.AddChild(Ui.Text("Attainted houses", 13, Ui.Gold));
            foreach (var a in attainted.TakeLast(4))
            {
                var no = sim.CannotRestore(c, a.Id);
                var row = Ui.Row(8, Ui.Text($"House {sim.HouseName(a.House)} ({new Date(a.Day).Year}): {string.Join(", ", a.Provinces.Take(3).Select(sim.ProvinceName))}", 13));
                if (player == c)
                    row.AddChild(Ui.Btn("Restore", () => Do(new RestoreCmd(c, a.Id)),
                        no ?? "Give back the lands the house lost that are still the crown's: its kin will remember it (two thirds of English attainders were reversed in time).", no != null));
                body.AddChild(row);
            }
        }

        if (player == c)
        {
            var no = sim.CannotSecure(c);
            var preview = sim.SecurePreview(c);
            body.AddChild(Ui.Btn($"Have the lords swear to the heir ({Ui.F(sim.SecureCost(c), 0)} gold)", () => Do(new SecureSuccessionCmd(c)),
                (no != null ? no + "\n\n" : "") + preview.Format("Sworn heir", sim.Data.Succession.SwornHeir, 0), no != null));
        }
    }

    /// <summary>The declare-war dialog: our claim by blood to the target's crown, and the risings it faces with their aims.</summary>
    static void DeclareWarSection(VBoxContainer body, Simulation sim, int target, int player)
    {
        if (target < 0 || player < 0) return;
        if (sim.ForeignClaim(player, target) is { } claim)
            body.AddChild(Line($"A claim to the crown of {sim.CountryName(target)}: {claim}", "Claims by blood follow the crown's own law and the other rule, and recorded claims (deposed lines, lost contests, sworn heirs). A war on a crown we claim is just.", Ui.Good));
        foreach (var rs in sim.State.Succession.Risings.Where(k => k.Outcome == 0 && (k.Crown == target || k.Country == target)))
        {
            string aim = rs.Aim == RisingAim.Crown && sim.Ch(rs.Claimant) is { } cl ? $"the crown, for {sim.NameOf(cl)}" : Simulation.AimLabel(rs.Aim);
            body.AddChild(Line(rs.Country == target
                ? $"{sim.CountryName(target)} is a rising against {sim.CountryName(rs.Crown)}, for {aim}"
                : $"{sim.CountryName(target)} faces a rising of its lords ({sim.CountryName(rs.Country)}), for {aim}",
                "A rising's war is fought for its aim: redress, the crown or independence. Its end follows that aim.", Ui.Gold));
        }
    }

    static void Do(Command cmd)
    {
        var res = Main.I.Sim.Execute(cmd);
        if (!res.Ok) Main.I.Hud.Toast(res.Text, bad: true);
    }
}
