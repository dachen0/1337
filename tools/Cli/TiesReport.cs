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
        if (ts == null) return "Ties: off (ties_enabled false).";
        var c = ts.Counts;
        o.AppendLine($"Ties between rulers since the start: made {c.Made} (peace {c.MadeByPeace}, rebels settling as tributaries {c.MadeByRebels}, on peoples {c.MadeOnPeoples}), " +
                     $"ended {c.Ended} (lapsed {c.Lapsed}, absorbed {c.Absorbed}, broken by war between the two {c.BrokenByWar}); opened at a death {c.Opened}, renewed {c.Renewed}, renewed lower {c.RenewedLower}; " +
                     $"refused {c.Refused}, punished by war {c.Punished}.");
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
        // The standing ties with the largest dues.
        o.AppendLine($"  The {Math.Min(top, list.Count)} largest dues (gold a year), with the subject's sum (refuse: fear + shelter + name + return; pay: due + service):");
        foreach (var t in list.OrderByDescending(t => sim.TieDueNow(t)).ThenBy(t => t.Id).Take(top))
        {
            var s = sim.TieSubjectSum(t);
            o.AppendLine($"    {sim.TieSubjectName(t),-34} → {sim.CountryName(t.Overlord),-24} {Simulation.GradeName(t.Grade),-8} {Simulation.TiePaymentName(t),-6} " +
                         $"due {sim.TieDueNow(t),7:F1} ({t.Share:P1}) every {t.EveryMonths,2}m  {(double.IsFinite(t.Days) ? $"{t.Days,5:F0}d" : "  far")}  pull {s.Pull:F2}  refuse {s.Sum,7:F1} vs pay {s.Cost,7:F1}" +
                         $"  last by {Simulation.TiePaidByName(t.LastPaidBy)}{(t.Open ? "  OPEN" : "")}{(t.Arrears > 0 ? $"  arrears {t.Arrears:F1}" : "")}  [{t.Origin}{(t.Record != null ? " " + t.Record : "")}, since {new Date(t.Since).Year}]");
        }
        return o.ToString();
    }

    static double Median(List<double> x)
    {
        var s = x.OrderBy(v => v).ToList();
        return s.Count == 0 ? double.NaN : s.Count % 2 == 1 ? s[s.Count / 2] : (s[s.Count / 2 - 1] + s[s.Count / 2]) / 2;
    }
}
