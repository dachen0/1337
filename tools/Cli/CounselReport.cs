using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// <c>p1337 counsel [--world earth] [--seed 1] [--years 10] [--list 8]</c>: runs a game with the councillors' shadow
/// advice on every peace offer (Counsel.cs, CounselLog.cs; docs/design/court_experiment.md) and prints how the
/// treasurer's and the chancellor's expectations compared with what followed on the course actually taken, and the
/// offers on which their advice and the realm's answer differed. The advice decides nothing: the game is the one
/// <c>run</c> would play.
/// </summary>
static class CounselReport
{
    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        int seed = opts.TryGetValue("seed", out var s) ? int.Parse(s) : 1;
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 10;
        int list = opts.TryGetValue("list", out var l) ? int.Parse(l) : 8;
        var sim = Simulation.NewGame(data, (ulong)seed);
        var log = sim.CounselLog = new CounselLog();
        for (int i = 0; i < years * 365; i++) { sim.Tick(); log.Observe(sim); }
        var es = log.Entries;
        Console.WriteLine($"{sim.Date}: {years} years, seed {seed}. Peace offers advised: {es.Count} " +
                          $"(answered by the AI at once {es.Count(e => !e.ViaBusiness)}, through the business {es.Count(e => e.ViaBusiness)}); " +
                          $"accepted {es.Count(e => e.Accepted == true)}, refused {es.Count(e => e.Accepted == false)}, withdrawn or pending {es.Count(e => e.Accepted == null)}");
        Console.WriteLine($"  No treasurer: {es.Count(e => e.Advice.Treasurer.NoAdvice != null)}; no chancellor: {es.Count(e => e.Advice.Chancellor.NoAdvice != null)}");
        Console.WriteLine($"  Offers moving land: {es.Count(e => e.Advice.Terms.Provinces.Count > 0)}; a lord's seat among it: {es.Count(e => e.Advice.Chancellor.Land.Any(x => x.Seat))}; " +
                          $"occupied land among it: {es.Count(e => e.Advice.Chancellor.Land.Any(x => x.Controller != x.Owner))}");

        // ---------------------------------------------------------------- the treasurer
        var cash = es.Where(e => e.Cash != null && e.Advice.Treasurer.NoAdvice == null).ToList();
        Console.WriteLine();
        Console.WriteLine($"Treasurer: cash when the next payment fell due (or twelve months on), forecast for the course taken against what came: {cash.Count} offers reached the horizon");
        if (cash.Count > 0)
        {
            var err = cash.Select(e => e.Cash!.Value - e.Advice.Treasurer.Cash(e.Taken)).ToList();
            var rel = cash.Select(e => Math.Abs(e.Cash!.Value - e.Advice.Treasurer.Cash(e.Taken)) / Math.Max(1, e.IncomeThen)).ToList();
            Console.WriteLine($"  error (actual - forecast): median {Median(err):F1} gold, median absolute {Median(err.Select(Math.Abs)):F1}; " +
                              $"in months of the receiver's income: median {Median(rel):F1}, within one month {rel.Count(x => x <= 1)}/{rel.Count}, within three {rel.Count(x => x <= 3)}/{rel.Count}");
            var nets = cash.Select(e => (Forecast: (e.Advice.Treasurer.Cash(e.Taken) - e.TreasuryThen) / Math.Max(1, e.Advice.Treasurer.Months),
                                         Actual: (e.Cash!.Value - e.TreasuryThen) / Math.Max(1, e.Advice.Treasurer.Months))).ToList();
            Console.WriteLine($"  change of cash a month to the horizon: forecast median {Median(nets.Select(x => x.Forecast)):F2}, actual median {Median(nets.Select(x => x.Actual)):F2}; " +
                              $"actual above forecast in {nets.Count(x => x.Actual > x.Forecast)}/{nets.Count} (on accepting {cash.Count(e => e.Taken == CounselPath.Accept && e.Cash > e.Advice.Treasurer.CashAccept)}/{cash.Count(e => e.Taken == CounselPath.Accept)}, " +
                              $"on fighting on {cash.Count(e => e.Taken == CounselPath.Continue && e.Cash > e.Advice.Treasurer.CashContinue)}/{cash.Count(e => e.Taken == CounselPath.Continue)})");
            foreach (var course in new[] { CounselPath.Accept, CounselPath.Continue })
            {
                // By course, with the court's plan for its men (an input of the forecast) and without it.
                var g = cash.Where(e => e.Taken == course).ToList();
                if (g.Count == 0) continue;
                var with = g.Select(e => (e.Cash!.Value - e.Advice.Treasurer.Cash(course)) / Math.Max(1, e.Advice.Treasurer.Months)).ToList();
                var without = g.Select(e => (e.Cash!.Value - e.Advice.Treasurer.Cash(course) + e.Advice.Treasurer.PlanSaving(course)) / Math.Max(1, e.Advice.Treasurer.Months)).ToList();
                Console.WriteLine($"  on {(course == CounselPath.Accept ? "accepting" : "fighting on")} ({g.Count}): error a month median {Median(with):F2} with the plan for the men, {Median(without):F2} without; " +
                                  $"men paid off in the plan {g.Count(e => e.Advice.Treasurer.Plan(course) is { } pl && pl.Keep < pl.Regiments)}");
            }
            var due = cash.Where(e => e.Advice.Treasurer.DueLoan >= 0).ToList();
            int tp = due.Count(e => e.Advice.Treasurer.Covers(e.Taken) == true && e.Repaid == true), fp = due.Count(e => e.Advice.Treasurer.Covers(e.Taken) == true && e.Repaid != true);
            int fn = due.Count(e => e.Advice.Treasurer.Covers(e.Taken) == false && e.Repaid == true), tn = due.Count(e => e.Advice.Treasurer.Covers(e.Taken) == false && e.Repaid != true);
            Console.WriteLine($"  a payment fell due in {due.Count}: forecast repaid and repaid {tp}, forecast repaid but not {fp}, forecast short but repaid {fn}, forecast short and not repaid {tn} " +
                              $"({due.Count(e => e.Settlement == "in arrears")} fell into arrears); borrowed meanwhile in {cash.Count(e => e.Borrowed > 0.5)}");
        }

        // ---------------------------------------------------------------- the chancellor
        var moved = es.Where(e => e.Accepted == true && e.Land.Count > 0).ToList();
        var outcomes = moved.SelectMany(e => e.Land.Select(o => (E: e, O: o, F: e.Advice.Chancellor.Land.Concat(e.Advice.Chancellor.Separated).First(x => x.Province == o.Province)))).ToList();
        Console.WriteLine();
        Console.WriteLine($"Chancellor: accepted offers moving land {moved.Count}, provinces {outcomes.Count} (ceded {outcomes.Count(x => x.F.Recipient != x.F.Owner)}, left behind by a ceded seat {outcomes.Count(x => x.F.Recipient == x.F.Owner)})");
        if (outcomes.Count > 0)
        {
            Console.WriteLine($"  holder a day later as predicted: {outcomes.Count(x => x.O.HolderMatch)}/{outcomes.Count}" +
                              $"; lords gone over with their seats {outcomes.Count(x => x.F.HolderAfter >= 0)}, privileges as predicted {outcomes.Count(x => x.F.HolderAfter >= 0 && x.O.Privileges.SequenceEqual(x.F.PrivilegesAfter))}");
            var first = outcomes.Where(x => !double.IsNaN(x.O.ShareFirstMonth)).ToList();
            if (first.Count > 0)
            {
                var shareErr = first.Select(x => x.O.ShareFirstMonth - x.F.ShareAfter).ToList();
                var goldErr = first.Select(x => x.O.CrownFirstMonth - x.F.CrownAfter).ToList();
                Console.WriteLine($"  crown's share the first month, actual - forecast: median {Median(shareErr) * 100:F2} points, median absolute {Median(shareErr.Select(Math.Abs)) * 100:F2}; exact (within 0.01 point) {shareErr.Count(x => Math.Abs(x) < 1e-4)}/{first.Count}");
                Console.WriteLine($"  gold a month to the crown the first month, actual - forecast: median {Median(goldErr):F2}, median absolute {Median(goldErr.Select(Math.Abs)):F2} (forecast median {Median(first.Select(x => x.F.CrownAfter)):F2}); " +
                                  $"the previous owner's take from it (if unoccupied) median {Median(first.Select(x => x.F.CrownTitle)):F2}");
            }
        }
        var year = outcomes.Where(x => x.O.HolderYear != -2).ToList();
        if (year.Count > 0)
            Console.WriteLine($"  a year on ({year.Count} provinces): same owner {year.Count(x => x.O.OwnerYear == x.O.Owner)}, same holder {year.Count(x => x.O.OwnerYear == x.O.Owner && x.O.HolderYear == x.O.Holder)} " +
                              $"(domain land granted to a lord since {year.Count(x => x.O.OwnerYear == x.O.Owner && x.O.Holder < 0 && x.O.HolderYear >= 0)}); gold a month to the crown then {year.Sum(x => x.O.OwnerYear == x.O.Owner ? x.O.CrownYear : 0):F1} " +
                              $"against {year.Sum(x => x.O.CrownFirstMonth):F1} the first month and {year.Sum(x => x.F.CrownAfter):F1} forecast");
        if (year.Count > 0)
        {
            // The recipient's gold a month a year on, less the forecast (which assumed domain land stays in the domain), by cause.
            var causes = year.SelectMany(x => x.O.VarianceYear).GroupBy(v => v.Cause).OrderBy(g => g.Key)
                .Select(g => $"{g.Key} {Sg(g.Sum(v => v.Value))} ({g.Count()})");
            Console.WriteLine($"  a year on, actual less forecast to the recipient's crown, by cause (gold a month; provinces): {string.Join(", ", causes)}");
        }
        for (int i = 0; i < CounselLog.Years.Length; i++)
        {
            var reached = es.Where(e => e.ReceiptsAt[i] != null && e.Advice.Chancellor.NoAdvice == null && e.Advice.Terms.Provinces.Count > 0).ToList();
            if (reached.Count == 0) continue;
            double actual = reached.Sum(e => e.ReceiptsAt[i]!.Value), forecast = reached.Sum(e => e.ForecastReceipts * 12 * CounselLog.Years[i]);
            Console.WriteLine($"  after {CounselLog.Years[i]} years ({reached.Count} offers): the receivers' receipts from the land in the terms {actual:F0} gold against {forecast:F0} forecast for the course taken " +
                              $"(the land still held as on the day after: {reached.Count(e => e.HeldAt[i] == e.Advice.Chancellor.Land.Concat(e.Advice.Chancellor.Separated).Count(x => (e.Taken == CounselPath.Accept ? x.Recipient : x.Owner) == e.Advice.Receiver))}/{reached.Count})");
        }

        // ---------------------------------------------------------------- disagreement
        static bool Yes(CounselPath? p) => p == CounselPath.Accept;
        var answered = es.Where(e => e.Accepted != null).ToList();
        var trDis = answered.Where(e => e.Advice.Treasurer.Prefers != null && Yes(e.Advice.Treasurer.Prefers) != (e.Accepted == true)).ToList();
        var chDis = answered.Where(e => e.Advice.Chancellor.Prefers != null && Yes(e.Advice.Chancellor.Prefers) != (e.Accepted == true)).ToList();
        var both = answered.Where(e => e.Advice.Treasurer.Prefers != null && e.Advice.Chancellor.Prefers != null && Yes(e.Advice.Treasurer.Prefers) != Yes(e.Advice.Chancellor.Prefers)).ToList();
        Console.WriteLine();
        Console.WriteLine($"Advice and answer ({answered.Count} answered): the treasurer leaned {Leans(answered, e => e.Advice.Treasurer.Prefers)}; the chancellor leaned {Leans(answered, e => e.Advice.Chancellor.Prefers)}");
        Console.WriteLine($"  the answer went against the treasurer {trDis.Count} times, against the chancellor {chDis.Count}; the two councillors disagreed with each other {both.Count} times");
        foreach (var e in trDis.Concat(chDis).Distinct().OrderBy(e => e.Advice.Day).Take(list)) Console.WriteLine("  " + Line(sim, e));

        Console.WriteLine();
        Console.WriteLine($"First {Math.Min(list, es.Count)} offers:");
        foreach (var e in es.Take(list)) Console.WriteLine("  " + Line(sim, e));
        return 0;
    }

    static string Leans(List<CounselEntry> es, Func<CounselEntry, CounselPath?> lean) =>
        $"accept {es.Count(e => lean(e) == CounselPath.Accept)}, fight on {es.Count(e => lean(e) == CounselPath.Continue)}, truce {es.Count(e => lean(e) == CounselPath.Truce)}, no preference {es.Count(e => lean(e) == null)}";

    static string Line(Simulation sim, CounselEntry e)
    {
        var a = e.Advice;
        var t = a.Treasurer;
        var c = a.Chancellor;
        string terms = a.Terms.IsWhite ? "white peace"
            : string.Join(", ", new[]
            {
                a.Terms.Provinces.Count > 0 ? string.Join("+", a.Terms.Provinces.Select(sim.ProvinceName)) : null,
                a.Terms.Gold > 0 ? $"{a.Terms.Gold:F0} gold" : null,
                a.Terms.TributeYears > 0 ? $"tribute {a.Terms.TributeYears}y" : null,
                a.Terms.Homage ? "homage" : null,
                a.Terms.Humble ? "humble" : null,
            }.Where(x => x != null)) + $" to {sim.State.Countries[a.Terms.Beneficiary].Tag}";
        string answer = e.Accepted == true ? "ACCEPTED" : e.Accepted == false ? "refused" : "unanswered";
        string tr = t.NoAdvice != null ? "treasurer: none" :
            $"treasurer: cash {new Date(t.Horizon).ToShort()} accept {t.CashAccept:F0} / fight on {t.CashContinue:F0}{(double.IsNaN(t.CashTruce) ? "" : $" / truce {t.CashTruce:F0}")}" +
            (t.DueLoan >= 0 ? $" vs {t.Principal:F0} due" : "") + $" -> {t.Prefers?.ToString() ?? "-"}; got {(e.Cash is double x ? x.ToString("F0") : "?")}";
        string ch = c.NoAdvice != null ? "chancellor: none" :
            $"chancellor: land and dues {c.Lasting:+0.0;-0.0}/month -> {c.Prefers?.ToString() ?? "-"}" +
            (c.Land.Count > 0 ? $" [{string.Join("; ", c.Land.Select(f => $"{sim.ProvinceName(f.Province)}{(f.Seat ? " (seat)" : "")}{(f.Controller != f.Owner ? " (occupied)" : "")}: {f.CrownTitle:F1} to {sim.State.Countries[f.Owner].Tag} -> {f.CrownAfter:F1} to {sim.State.Countries[f.Recipient].Tag}"))}" +
                                  (c.Separated.Count > 0 ? $"; {c.Separated.Count} left to domain {c.Separated.Sum(f => f.CrownAfter - f.CrownTitle):+0.0;-0.0}" : "") + "]" : "");
        return $"{new Date(a.Day).ToShort()} {sim.State.Countries[a.From].Tag}->{sim.State.Countries[a.Receiver].Tag} {a.WarName}: {terms}; {answer}. {tr}; {ch}";
    }

    static double Median(IEnumerable<double> xs)
    {
        var l = xs.Where(x => !double.IsNaN(x)).OrderBy(x => x).ToList();
        if (l.Count == 0) return double.NaN;
        return l.Count % 2 == 1 ? l[l.Count / 2] : (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2;
    }

    /// <summary>Signed to two places, without "-0.00" for a value that rounds to nothing.</summary>
    static string Sg(double v) => Math.Round(v, 2) == 0 ? "0.00" : v.ToString("+0.00;-0.00");
}
