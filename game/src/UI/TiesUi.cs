using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Ties between rulers in the UI (docs/design/orders.md "UI"; sim/Systems/Ties*.cs). The "Ties" map mode: each realm in
/// its liege's colour (service), toward its tribute overlord's (tribute), lightly toward a gift overlord's; two overlords
/// blended; peoples without a state who pay in their overlord's colour, faded; overlords in their own colour. The
/// country panel's Diplomacy tab: the ties it holds (grade, due, how paid, interval, courier days, pull with its terms,
/// arrears, renewal) and the ties it owes, each with its sum side by side ("pay" against "refuse") and the overlord's
/// side; the player may renounce his own. The province panel for unheld land: who its people pay, and the player's
/// demand of a tie.
/// </summary>
public static class TiesUi
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "Ties", Label = "Ties", Group = MapGroups.Political, Order = 72,
            Tip = "Who owes whom: each realm in its liege's colour (service), toward its tribute overlord's (tribute) or lightly toward a " +
                  "gift overlord's (gifts); two overlords blended; peoples without a state who pay, faded in their overlord's colour; " +
                  "overlords in their own colour. Open ties (a ruler died, renewal pending) are paler.",
            Color = (x, p) => MapColor(x.Sim, p),
            Prepare = x => Prepare(x.Sim),
            RepaintKey = s => ((long)s.TiesVersion << 20) + s.OwnerVersion,
            RepaintEveryDays = 30,
            Legend = x => Legend(x.Sim),
        });
        r.Section(new SectionSpec
        {
            Id = "ties", Host = SectionHost.Country, Tab = Tabs.Diplomacy, Order = 40,
            Visible = x => x.Sim.RealmTiesOn,
            Signature = x => ((long)x.Sim.TiesVersion << 24) + (x.Sim.State.Day / 30),
            Build = (body, x) => CountryRows(body, x.Sim, x.Id, x.Player),
        });
        r.Section(new SectionSpec
        {
            Id = "people_ties", Tab = Tabs.Overview, Order = 155,
            Visible = x => x.Sim.RealmTiesOn && x.Sim.Unheld(x.Id),
            Signature = x => ((long)x.Sim.TiesVersion << 24) + (x.Sim.State.Day / 30),
            Build = (body, x) => PeopleRows(body, x.Sim, x.Id, x.Player),
        });
    }

    static readonly Color Paper = new(0.90f, 0.88f, 0.82f), OverlordInk = new(0.20f, 0.18f, 0.16f);

    /// <summary>Per country, the colour the mode gives it (computed once a repaint).</summary>
    static Color[] countryColour = System.Array.Empty<Color>();
    /// <summary>Per province with a people's tie, its colour (NaN alpha: none).</summary>
    static readonly Dictionary<int, Color> peopleColour = new();

    static void Prepare(Simulation s)
    {
        int n = s.State.Countries.Count;
        countryColour = new Color[n];
        var held = new bool[n];
        var owed = new List<Tie>[n];
        foreach (var t in s.RealmTies)
        {
            held[t.Overlord] = true;
            if (t.Subject >= 0) (owed[t.Subject] ??= new()).Add(t);
        }
        for (int c = 0; c < n; c++)
        {
            var own = Ui.Rgb(s.C(c).Color);
            if (owed[c] is { Count: > 0 } list)
            {
                // The liege first, then the tribute and gift overlords by due.
                var ordered = list.OrderByDescending(t => t.Grade).ThenByDescending(t => s.TieDueNow(t)).ThenBy(t => t.Id).ToList();
                Color Of(Tie t)
                {
                    var o = Ui.Rgb(s.C(t.Overlord).Color);
                    float w = t.Grade switch { TieGrade.Service => 1f, TieGrade.Tribute => 0.6f, _ => 0.3f };
                    if (t.Open) w *= 0.5f;
                    return Paper.Lerp(o, w);
                }
                var col = Of(ordered[0]);
                if (ordered.Count > 1) col = col.Lerp(Of(ordered[1]), 0.4f);
                countryColour[c] = col;
            }
            else if (held[c]) countryColour[c] = own.Lerp(OverlordInk, 0.25f);
            else countryColour[c] = Paper.Lerp(own, 0.08f);
        }
        peopleColour.Clear();
        foreach (var t in s.RealmTies)
            if (t.Subject < 0 && !peopleColour.ContainsKey(t.People)) peopleColour[t.People] = MapView.Unowned.Lerp(Ui.Rgb(s.C(t.Overlord).Color), t.Open ? 0.2f : 0.4f);
    }

    static Color MapColor(Simulation s, int p)
    {
        var ps = s.State.Provinces[p];
        if (ps.Owner < 0) return peopleColour.TryGetValue(p, out var pc) ? pc : MapView.Unowned;
        return ps.Owner < countryColour.Length ? countryColour[ps.Owner] : Paper;
    }

    static LegendSpec Legend(Simulation s)
    {
        var l = LegendSpec.Keys("Ties", (new Color(0.35f, 0.45f, 0.70f), "service: the liege's colour"),
            (Paper.Lerp(new Color(0.35f, 0.45f, 0.70f), 0.6f), "tribute: toward the overlord's"),
            (Paper.Lerp(new Color(0.35f, 0.45f, 0.70f), 0.3f), "gifts: lightly toward it"),
            (new Color(0.35f, 0.45f, 0.70f).Lerp(OverlordInk, 0.25f), "an overlord (darkened)"),
            (MapView.Unowned.Lerp(new Color(0.35f, 0.45f, 0.70f), 0.4f), "a people who pay"),
            (Paper, "no tie"));
        int n = s.RealmTies.Count, open = s.RealmTies.Count(t => t.Open);
        l.Note = $"{n} ties stand ({open} open until their renewal). Reach halves at {Ui.F(s.D.TieHalfDays, 0)} courier days; a tie holds while " +
                 "refusing would cost the subject more than paying (fear of punishment, shelter, the name an overlord gives, the counter-gift).";
        return l;
    }

    // ------------------------------------------------------------------ the country panel

    static void CountryRows(VBoxContainer body, Simulation sim, int c, int player)
    {
        var held = sim.TiesHeldBy(c);
        var owed = sim.TiesOwedBy(c);
        body.AddChild(Widgets.Header("Ties"));
        if (held.Count == 0 && owed.Count == 0)
        {
            body.AddChild(Widgets.Para($"{sim.CountryName(c)} neither owes nor is owed any tie.", 360));
            return;
        }
        foreach (var t in owed)
        {
            var s = sim.TieSubjectSum(t);
            var side = sim.TieOverlordSide(t.Overlord, s);
            string tip = sim.TieSumBreakdown(s).Format($"{sim.CountryName(c)}'s sum: refuse against pay, gold a year", s.Sum - s.Cost, 1) +
                         "\n\n" + sim.TieSideBreakdown(side, s).Format($"{sim.CountryName(t.Overlord)}'s side", side.Due - side.Return, 1);
            string state = t.Open ? $"open since {new Date(t.OpenSince).ToShort()} (a ruler died): renewal pending" :
                t.Arrears > 0 ? $"{Ui.F(t.Arrears, 1)} in arrears" : "paid up";
            body.AddChild(Ui.Text($"Owes {sim.CountryName(t.Overlord)} {Simulation.GradeName(t.Grade)}: {Ui.F(sim.TieDueNow(t), 1)} a year " +
                                  $"({Ui.F(t.Share * 100, 1)}% of income) in {Simulation.TiePaymentName(t)}, every {Every(t.EveryMonths)}; {state}; last paid by {Simulation.TiePaidByName(t.LastPaidBy)}", 13, null, tip, 360));
            body.AddChild(Ui.Text($"   Pay {Ui.F(s.Cost, 1)} a year against refuse {Ui.F(s.Sum, 1)} (fear {Ui.F(s.Fear, 1)}" +
                                  (s.Shelter > 0 ? $", shelter {Ui.F(s.Shelter, 1)}" : "") + (s.Name > 0 ? $", name {Ui.F(s.Name, 1)}" : "") +
                                  (s.Return > 0 ? $", counter-gift {Ui.F(s.Return, 1)}" : "") + $"); pull {Ui.F(s.Pull, 2)} at {Days(t.Days)}",
                13, s.Keeps ? Ui.Dim : Ui.Bad, tip, 360));
            if (c == player)
            {
                string? why = sim.CannotRenounceTie(c, t.Id);
                body.AddChild(Ui.Btn($"Renounce the {Simulation.GradeName(t.Grade)} to {sim.CountryName(t.Overlord)}", () => Main.I.Do(new RenounceTieCmd(player, t.Id)),
                    why ?? (side.Punishes ? $"{sim.CountryName(t.Overlord)} would punish a refusal: its pull and the courier days allow a campaign, and ten years of the due outweigh a year of war.\n\n" + tip
                        : $"{sim.CountryName(t.Overlord)} is too weak or too far to punish a refusal.\n\n" + tip), why != null));
            }
        }
        if (held.Count > 0)
        {
            body.AddChild(Ui.Text($"Owed to {sim.CountryName(c)} ({held.Count}):", 13, Ui.Dim));
            var grid = Widgets.Grid(3);
            foreach (var t in held.OrderByDescending(t => t.Grade).ThenByDescending(t => sim.TieDueNow(t)).ThenBy(t => t.Id))
            {
                var s = sim.TieSubjectSum(t);
                string tip = sim.TieSumBreakdown(s).Format($"{sim.TieSubjectName(t)}'s sum: refuse against pay, gold a year", s.Sum - s.Cost, 1) +
                             (t.Arrears > 0 ? $"\nArrears: {Ui.F(t.Arrears, 1)}" : "") + (t.Open ? $"\nOpen since {new Date(t.OpenSince).ToShort()}: a ruler died; renewal pending" : "") +
                             $"\nLast paid by {Simulation.TiePaidByName(t.LastPaidBy)}{(t.Payment != TiePayment.Coin && !sim.WealthOn ? " (wealth W1 off: no bands to pay from in kind)" : "")}" +
                             $"\nSince {new Date(t.Since).Year} ({t.Origin}{(t.Record != null ? ", " + t.Record : "")}){(t.Renewed >= 0 ? $"; renewed {new Date(t.Renewed).Year}" : "")}";
                grid.AddChild(Ui.Text(sim.TieSubjectName(t), 0, t.Open ? Ui.Dim : null, tip));
                grid.AddChild(Ui.Text($"{Simulation.GradeName(t.Grade)}{(t.Payment != TiePayment.Coin ? ", " + Simulation.TiePaymentName(t) : "")}", 0, Ui.Dim, tip));
                grid.AddChild(Ui.Text($"{Ui.F(sim.TieDueNow(t), 1)}/y  P {Ui.F(s.Pull, 2)}  {(sim.TieInReach(t.Days) ? Ui.F(t.Days, 0) + "d" : "far")}", 0, s.Keeps ? null : Ui.Bad, tip));
            }
            body.AddChild(grid);
        }
    }

    static string Days(double d) => d >= 0 && d < Simulation.TieBeyondDays ? $"{Ui.F(d, 0)} courier days" : "beyond a courier's reach";

    static string Every(int months) => months == 1 ? "month" : months == 12 ? "year" : months % 12 == 0 ? $"{months / 12} years" : $"{months} months";

    // ------------------------------------------------------------------ unheld land

    static void PeopleRows(VBoxContainer body, Simulation sim, int p, int player)
    {
        var ties = sim.TiesOnPeople(p);
        if (ties.Count == 0 && player < 0) return;
        body.AddChild(Widgets.Header("Ties of the people"));
        foreach (var t in ties)
        {
            var s = sim.TieSubjectSum(t);
            string tip = sim.TieSumBreakdown(s).Format($"The people of {sim.ProvinceName(p)}: refuse against pay, gold a year", s.Sum - s.Cost, 2);
            body.AddChild(Ui.Text($"They pay {sim.CountryName(t.Overlord)} {Ui.F(sim.TieDueNow(t), 2)} a year in {Simulation.TiePaymentName(t)}, last by {Simulation.TiePaidByName(t.LastPaidBy)} " +
                                  $"(pull {Ui.F(s.Pull, 2)} at {Days(t.Days)}){(t.Open ? "; open until the renewal" : "")}", 13, null, tip, 360));
        }
        if (ties.Count == 0) body.AddChild(Widgets.Para("They pay no one.", 360));
        if (player < 0) return;
        string? why = sim.CannotDemandTie(player, p, out var sum);
        string demandTip = why ?? sim.TieSumBreakdown(sum!).Format("Their sum: refuse against pay, gold a year", sum!.Sum, 2) +
                           $"\nWe would ask {Ui.F(sim.D.TieAskShare * 100, 0)}% of it: {Ui.F(sim.D.TieAskShare * sum.Sum, 2)} a year. A tie yields what a post would get from them, without the post's men.";
        body.AddChild(Ui.Btn("Demand a tie of tribute", () => Main.I.Do(new DemandTieCmd(player, p)), demandTip, why != null));
    }
}
