using System.Text;
using Sim;
using Sim.State;

/// <summary>
/// <c>run --ties</c>: ties between rulers at the end of a run (sim/Systems/Ties*.cs; docs/design/orders.md §1): what was
/// made, renewed, lowered and lapsed, what was paid in coin and in goods (goods sent against arrived), the standing ties
/// with each subject's sum, and the measures behind the plausibility rows.
/// </summary>
static class TiesReport
{
    public static string Text(Simulation sim, int top = 40)
    {
        var o = new StringBuilder();
        var ts = sim.State.Diplomacy.Ties;
        if (ts == null) return "Ties: off (realm_ties_enabled false).";
        var c = ts.Counts;
        o.AppendLine($"Ties between rulers since the start: made {c.Made} (peace {c.MadeByPeace}, rebels settling as tributaries {c.MadeByRebels}, on peoples {c.MadeOnPeoples}), " +
                     $"ended {c.Ended} (lapsed {c.Lapsed}, absorbed {c.Absorbed}, broken by war between the two {c.BrokenByWar}); opened at a death {c.Opened}, renewed {c.Renewed}, renewed lower {c.RenewedLower}; " +
                     $"refused {c.Refused}, punished by war {c.Punished}.");
        o.AppendLine($"  Openings (tie_openings_enabled {(sim.TieOpeningsOn ? "on" : "off")}): {c.OpeningWeighs} weighings opened by an opening against the overlord, {c.OpeningRefusals} of them refused; " +
                     $"{c.PunishedLater} punished when the overlord was free; {c.MadeForProtection} ties of gifts made with a rival whose cover a subject refused under.");
        o.AppendLine($"  Paid: {c.PaidCoin:F0} gold in coin, {c.PaidGoods:F0} in market goods (at the payer's prices), {c.PaidGrain:F0} in grain from the payers' bands " +
                     $"and {c.PaidLabour:F0} in labour (wealth W1 {(sim.WealthOn ? "on" : "off: no bands to pay from")}); counter-gifts {c.Returned:F0}.");
        if (c.GoodsSent.Length > 0)
        {
            var parts = new List<string>();
            for (int g = 0; g < c.GoodsSent.Length; g++)
                if (c.GoodsSent[g] > 0) parts.Add($"{sim.Data.MarketGoods[g].Id} {c.GoodsSent[g]:F1} sent / {c.GoodsArrived[g]:F1} arrived");
            if (parts.Count > 0) o.AppendLine("  Goods: " + string.Join("; ", parts) + ".");
        }
        var list = ts.List;
        int countries = list.Count(t => t.Subject >= 0), peoples = list.Count - countries;
        o.AppendLine($"  Standing now: {list.Count} ({countries} on realms, {peoples} on peoples); by grade gifts {list.Count(t => t.Grade == TieGrade.Gifts)}, " +
                     $"tribute {list.Count(t => t.Grade == TieGrade.Tribute)}, service {list.Count(t => t.Grade == TieGrade.Service)}; in kind {list.Count(t => t.Payment == TiePayment.Goods)}, in labour {list.Count(t => t.Payment == TiePayment.Labour)}; open {list.Count(t => t.Open)}.");
        var plural = list.Where(t => t.Subject >= 0).GroupBy(t => t.Subject).Count(g => g.Count() > 1);
        o.AppendLine($"  Realms with two or more overlords: {plural}.");
        // Rows.
        var shares = list.Where(t => t.Subject >= 0 && !t.Open).Select(t => t.Grade == TieGrade.Gifts ? t.Share * (1 - sim.D.TieReturnShare) : t.Share).ToList();
        if (shares.Count > 0) o.AppendLine($"  ties.due_share: mean due {shares.Average():P1} of the payer's income (median {Median(shares):P1}, {shares.Count} ties).");
        var service = list.Where(t => t.Subject >= 0).ToList();
        int far = service.Count(t => t.Days >= 50), farService = service.Count(t => t.Days >= 50 && t.Grade == TieGrade.Service);
        o.AppendLine($"  ties.far_service: {farService} of {far} ties at 50 or more courier days are service" + (far > 0 ? $" ({(double)farService / far:P0})." : "."));
        o.AppendLine($"  ties.punished: {ts.RefusalsPunished} of {ts.RefusalsCounted} refusals under a pull above 0.5 punished by war within 3 years" + (ts.RefusalsCounted > 0 ? $" ({(double)ts.RefusalsPunished / ts.RefusalsCounted:P0})." : ".") + (ts.Refusals.Count > 0 ? $" {ts.Refusals.Count} still followed." : ""));
        var done = ts.Circles.Where(x => sim.State.Day - x.Day >= 20 * 365).ToList();
        o.AppendLine($"  Rings at an overlord's death: {ts.Circles.Count} followed, {done.Count} past 20 years.");
        // The log of ended ties (TiesLog.cs) and its read-out.
        o.Append(LogText(sim, ts));
        // The standing ties with the largest dues.
        o.AppendLine($"  The {Math.Min(top, list.Count)} largest dues (gold a year), with the subject's sum (refuse: fear + shelter + name + return; pay: due + service):");
        foreach (var t in list.OrderByDescending(t => sim.TieDueNow(t)).ThenBy(t => t.Id).Take(top))
        {
            var s = sim.TieSubjectSum(t);
            o.AppendLine($"    {sim.TieSubjectName(t),-34} → {sim.CountryName(t.Overlord),-24} {Simulation.GradeName(t.Grade),-8} {Simulation.TiePaymentName(t),-6} " +
                         $"due {sim.TieDueNow(t),7:F1} ({t.Share:P1}) every {t.EveryMonths,2}m  {(sim.TieInReach(t.Days) ? $"{t.Days,5:F0}d" : "  far")}  pull {s.Pull:F2}  refuse {s.Sum,7:F1} vs pay {s.Cost,7:F1}" +
                         $"  last by {Simulation.TiePaidByName(t.LastPaidBy)}{(t.Open ? "  OPEN" : "")}{(t.Arrears > 0 ? $"  arrears {t.Arrears:F1}" : "")}  [{t.Origin}{(t.Record != null ? " " + t.Record : "")}, since {new Date(t.Since).Year}]");
        }
        return o.ToString();
    }

    /// <summary>The log: ended ties by reason and grade, service calls, and the read-out for every grade, distance and
    /// strength (what war motives reads).</summary>
    public static string LogText(Simulation sim, TiesState ts)
    {
        var o = new StringBuilder();
        var log = ts.Ended;
        o.AppendLine($"  The log: {log.Count} entries ({log.Count(e => e.Why == TieEndReason.RenewedLower)} grades renewed lower){(ts.LogFromStart ? "" : ", kept since a save from before the log")}.");
        foreach (var g in Enum.GetValues<TieGrade>())
        {
            var es = log.Where(e => e.Grade == g).ToList();
            if (es.Count == 0) continue;
            var why = es.GroupBy(e => e.Why).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count()}");
            double years = es.Sum(e => (e.Ended - e.Made) / 365.0), due = es.Sum(e => e.Due), paid = es.Sum(e => e.Paid);
            o.AppendLine($"    {Simulation.GradeName(g),-8} {es.Count,5} ended, mean life {years / es.Count:F1} years, paid {paid:F0} of {due:F0} due" +
                         (due > 0 ? $" ({paid / due:P0})" : "") + $": {string.Join(", ", why)}" +
                         (g == TieGrade.Service ? $"; calls answered {es.Sum(e => e.CallsAnswered)}, refused {es.Sum(e => e.CallsRefused)}, men sent {es.Sum(e => e.MenSent):F0}" : "") + ".");
        }
        o.AppendLine("  Read-out (TieOutlookFor): expected years and share of dues paid, by courier days and the payer's strength over the overlord's:");
        foreach (var g in Enum.GetValues<TieGrade>())
            for (int d = 0; d < 4; d++)
            {
                var cells = new List<string>();
                double days = d switch { 0 => 10, 1 => 30, 2 => 75, _ => 120 };
                foreach (var (sb, ratio) in new[] { (0, 0.1), (1, 0.5), (2, 2.0) })
                {
                    var x = sim.TieOutlookFor(g, days, ratio);
                    string pool = x.Pool == "all" ? "*" : x.Pool == "grade" ? "+" : "";
                    cells.Add($"{Simulation.TieStrengthBinNames[sb]}: {(double.IsFinite(x.ExpectedYears) ? x.ExpectedYears.ToString("F1") : "∞")}y " +
                              $"{(double.IsNaN(x.PaidShare) ? "-" : x.PaidShare.ToString("P0"))} ({x.Ended}/{x.Standing}{pool})");
                }
                o.AppendLine($"    {Simulation.GradeName(g),-8} {Simulation.TieDaysBinNames[d],-11} " + string.Join("   ", cells));
            }
        o.AppendLine("    (ended/standing in the pool; + widened to the grade, * to all ties: fewer than tie_outlook_min_ended ended in the cell)");
        return o.ToString();
    }

    static double Median(List<double> x)
    {
        var s = x.OrderBy(v => v).ToList();
        return s.Count == 0 ? double.NaN : s.Count % 2 == 1 ? s[s.Count / 2] : (s[s.Count / 2 - 1] + s[s.Count / 2]) / 2;
    }
}
