using System.Globalization;
using System.Text;
using Sim;

/// <summary>
/// The money account (<c>run --moneyaccount [file.csv]</c>; PLAN §5.14, order of work item 1): every change in a
/// balance of coin by cause, payer kind and payee kind, per year. The console gets, per decade, what was made from
/// nothing (a flow from no one into a balance), paid to no one (from a balance to no one), moved between balances,
/// struck from the ground and lost to wear or beyond the map, against the economy's output and the incomes the wages
/// division hands to holders who keep no balance (the classes, the church); then the run's totals by cause. The CSV
/// has one row per year, cause, payer and payee, plus each kind's balance and unexplained residual.
/// </summary>
sealed class MoneyAccountReport
{
    readonly Simulation sim;
    readonly string? path;
    readonly MoneyAccount acc;
    readonly StringBuilder csv = new();
    readonly int startYear;
    readonly double[] total;
    readonly double[] decade;
    // Implied flows (gold a month, summed over the months sampled): output, labour, kept by the classes, holders' take,
    // the crown's share, tithe, grants.
    readonly double[] implied = new double[7], impliedDecade = new double[7], impliedTotal = new double[7];
    double outputYear, outputDecade, outputTotal;
    int decadeStart, unexplainedMonths;
    double worstUnexplained;
    readonly double[] balanceStart;

    static readonly string[] ImpliedNames = { "output", "labour", "kept_by_classes", "holders_take", "crown_share", "tithe", "grants_from_classes" };

    public MoneyAccountReport(Simulation sim, string? path)
    {
        this.sim = sim;
        this.path = path;
        acc = sim.EnsureMoneyAccount();
        acc.Reset(sim);
        total = new double[acc.Flow.Length];
        decade = new double[acc.Flow.Length];
        balanceStart = sim.MoneyBalances();
        startYear = decadeStart = sim.Date.Year;
        csv.Append("year,row,cause,from,to,amount\n");
        Console.WriteLine($"Money account from {sim.Date}: balances " + Balances(balanceStart) + (sim.MoneyOn ? " (money on)" : " (money off)"));
    }

    static string Kind(int k) => ((HolderKind)k).ToString().ToLowerInvariant();

    static string Balances(double[] b)
    {
        var parts = new List<string>();
        for (int k = 0; k < b.Length; k++) if (b[k] != 0) parts.Add($"{Kind(k)} {b[k]:F0}");
        return string.Join(", ", parts);
    }

    // ------------------------------------------------------------------ hooks

    public void Month()
    {
        // Who keeps nothing: what the wages division hands the classes, the holders and the church this month.
        var m = new double[7];
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea || sim.State.Provinces[p].Pops.Count == 0) continue;
            if (sim.WagesOn)
            {
                var d = sim.Division(p);
                m[0] += d.Output; m[1] += d.Labour; m[3] += d.Holder; m[4] += d.Crown; m[5] += d.Tithe; m[6] += d.Grant;
                foreach (var k in d.Kept) m[2] += k;
            }
            else m[0] += sim.ProvinceOutput(p);
        }
        for (int i = 0; i < 7; i++) implied[i] += m[i];
        outputYear += m[0];
        // Locate a missing hook: the first months in which a balance changed without a booked flow.
        var u = acc.Unexplained(sim);
        double scale = 1 + Math.Abs(sim.MoneyBalances().Sum());
        for (int k = 0; k < u.Length; k++)
            if (Math.Abs(u[k]) > 1e-7 * scale)
            {
                if (unexplainedMonths++ < 10) Console.WriteLine($"    unexplained in {Kind(k)} by {sim.Date}: {u[k]:F6} gold (since the last year's reset)");
                worstUnexplained = Math.Max(worstUnexplained, Math.Abs(u[k]));
            }
    }

    public void Year()
    {
        int year = sim.Date.Year - 1;
        var u = acc.Unexplained(sim);
        var bal = sim.MoneyBalances();
        for (int i = 0; i < acc.Flow.Length; i++)
        {
            double x = acc.Flow[i];
            if (x == 0) continue;
            int c = i / (MoneyAccount.Kinds * MoneyAccount.Kinds), f = i / MoneyAccount.Kinds % MoneyAccount.Kinds, t = i % MoneyAccount.Kinds;
            csv.Append(CultureInfo.InvariantCulture, $"{year},flow,{(MoneyCause)c},{Kind(f)},{Kind(t)},{x:F4}\n");
            decade[i] += x;
            total[i] += x;
        }
        for (int k = 0; k < bal.Length; k++)
        {
            if (bal[k] != 0) csv.Append(CultureInfo.InvariantCulture, $"{year},balance,,{Kind(k)},,{bal[k]:F4}\n");
            if (u[k] != 0) csv.Append(CultureInfo.InvariantCulture, $"{year},unexplained,,{Kind(k)},,{u[k]:F6}\n");
            worstUnexplained = Math.Max(worstUnexplained, Math.Abs(u[k]));
        }
        for (int i = 0; i < 7; i++)
        {
            csv.Append(CultureInfo.InvariantCulture, $"{year},implied,{ImpliedNames[i]},,,{implied[i]:F4}\n");
            impliedDecade[i] += implied[i];
            impliedTotal[i] += implied[i];
        }
        Array.Clear(implied);
        outputDecade += outputYear;
        outputTotal += outputYear;
        outputYear = 0;
        acc.Reset(sim);
        if ((sim.Date.Year - startYear) % 10 == 0) Decade();
    }

    // ------------------------------------------------------------------ summaries

    /// <summary>Sums of a flow table by class of flow: from nothing, to no one, between balances, sources, endpoints, opening.</summary>
    static (double Nothing, double NoOne, double Between, double Sources, double Ends, double Opening, double Gross, double Implied) Classes(double[] flow, bool ledger)
    {
        double nothing = 0, noOne = 0, between = 0, sources = 0, ends = 0, opening = 0, gross = 0, implied = 0;
        int K = MoneyAccount.Kinds;
        for (int i = 0; i < flow.Length; i++)
        {
            double x = flow[i];
            if (x == 0) continue;
            var c = (MoneyCause)(i / (K * K));
            var f = (HolderKind)(i / K % K);
            var t = (HolderKind)(i % K);
            if (c == MoneyCause.OpeningCoin) { opening += x; continue; }
            gross += Math.Abs(x);
            if (f == HolderKind.None && t == HolderKind.None) continue;
            if (f == HolderKind.None) { if (x > 0) nothing += x; else noOne -= x; }
            else if (t == HolderKind.None) { if (x > 0) noOne += x; else nothing -= x; }
            else if (f is HolderKind.Ground or HolderKind.Beyond) sources += x;
            else if (t is HolderKind.Wear or HolderKind.Beyond or HolderKind.Hoard) ends += x;
            else if (!(ledger ? MoneyAccount.LedgerKept(f) : MoneyAccount.Kept(f)) || !(ledger ? MoneyAccount.LedgerKept(t) : MoneyAccount.Kept(t))) implied += x; // to or from a holder with no balance yet (pops)
            else between += x;
        }
        return (nothing, noOne, between, sources, ends, opening, gross, implied);
    }

    void Decade()
    {
        int year = sim.Date.Year;
        if (year == decadeStart) return;
        int years = year - decadeStart;
        var s = Classes(decade, sim.LedgerOn);
        double outY = outputDecade / Math.Max(1, years); // gold a month summed over the months = gold a year
        Console.WriteLine(
            $"  {decadeStart}-{year}, gold a year: made from nothing {s.Nothing / years:F0}, paid to no one {s.NoOne / years:F0}, " +
            $"between balances {s.Between / years:F0}, to or from holders with no balance yet {s.Implied / years:F0}, struck or landed {s.Sources / years:F0}, worn, sent beyond or frozen {s.Ends / years:F0}; " +
            $"output {outY:F0} (from nothing = {s.Nothing / Math.Max(1e-9, outputDecade) * 100:F1}% of output)");
        if (impliedDecade[1] > 0)
            Console.WriteLine(
                $"      held by no one (wages division, a year): kept by the classes {impliedDecade[2] / years:F0}, tithe {impliedDecade[5] / years:F0}, " +
                $"holders' take {impliedDecade[3] / years:F0} (lords' chests get part), crown's share {impliedDecade[4] / years:F0}");
        Console.WriteLine("      top causes from nothing: " + Top(decade, years, fromNothing: true) + "; to no one: " + Top(decade, years, fromNothing: false));
        Array.Clear(decade);
        Array.Clear(impliedDecade);
        outputDecade = 0;
        decadeStart = year;
    }

    static string Top(double[] flow, int years, bool fromNothing)
    {
        int K = MoneyAccount.Kinds;
        var byCause = new double[MoneyAccount.Causes];
        for (int i = 0; i < flow.Length; i++)
        {
            double x = flow[i];
            if (x == 0) continue;
            int c = i / (K * K);
            if ((MoneyCause)c == MoneyCause.OpeningCoin) continue;
            var f = (HolderKind)(i / K % K);
            var t = (HolderKind)(i % K);
            if (fromNothing && f == HolderKind.None && t != HolderKind.None) byCause[c] += x;
            if (!fromNothing && t == HolderKind.None && f != HolderKind.None) byCause[c] += x;
        }
        return string.Join(", ", Enumerable.Range(0, byCause.Length).Where(c => Math.Abs(byCause[c]) / years >= 0.5)
            .OrderByDescending(c => Math.Abs(byCause[c])).Take(6).Select(c => $"{MoneyAccount.Describe((MoneyCause)c).Name} {byCause[c] / years:F0}"));
    }

    public void Finish()
    {
        if (sim.Date.Year != decadeStart) Decade();
        int years = Math.Max(1, sim.Date.Year - startYear);
        var s = Classes(total, sim.LedgerOn);
        var end = sim.MoneyBalances();
        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $"Money account {startYear}-{sim.Date.Year} ({(sim.MoneyOn ? "money on" : "money off")}), gold a year:\n");
        sb.Append(CultureInfo.InvariantCulture, $"  balances at the start: {Balances(balanceStart)}; at the end: {Balances(end)}\n");
        if (s.Opening != 0) sb.Append(CultureInfo.InvariantCulture, $"  markets' opening coin set at the first month: {s.Opening:F0}\n");
        sb.Append(CultureInfo.InvariantCulture, $"  made from nothing {s.Nothing / years:F0} ({s.Nothing / Math.Max(1e-9, outputTotal) * 100:F2}% of output, {s.Nothing / Math.Max(1e-9, s.Gross) * 100:F0}% of all flows); " +
                                                $"paid to no one {s.NoOne / years:F0} ({s.NoOne / Math.Max(1e-9, s.Gross) * 100:F0}%); between balances {s.Between / years:F0}; " +
                                                $"to or from holders with no balance yet (pops) {s.Implied / years:F0}; " +
                                                $"struck or landed {s.Sources / years:F0}; worn, sent beyond or frozen {s.Ends / years:F0}; output {outputTotal / years:F0}\n");
        if (impliedTotal[1] > 0)
            sb.Append(CultureInfo.InvariantCulture, $"  held by no one: kept by the classes {impliedTotal[2] / years:F0}, tithe {impliedTotal[5] / years:F0}, holders' take {impliedTotal[3] / years:F0}, " +
                                                    $"crown's share {impliedTotal[4] / years:F0}, grants from the classes {impliedTotal[6] / years:F0}\n");
        sb.Append("  by cause (payer -> payee: gold a year; who would pay or receive in a closed economy):\n");
        int K = MoneyAccount.Kinds;
        for (int c = 0; c < MoneyAccount.Causes; c++)
            for (int f = 0; f < K; f++)
                for (int t = 0; t < K; t++)
                {
                    double x = total[(c * K + f) * K + t];
                    if (Math.Abs(x) / years < 0.005) continue;
                    var (name, who) = MoneyAccount.Describe((MoneyCause)c);
                    string tag = f == 0 ? "  FROM NOTHING" : t == 0 ? "  TO NO ONE" : "";
                    sb.Append(CultureInfo.InvariantCulture, $"    {name,-52} {Kind(f),7} -> {Kind(t),-7} {x / years,10:F1}{tag}{(who.Length > 0 && (f == 0 || t == 0) ? $" ({who})" : "")}\n");
                }
        sb.Append(CultureInfo.InvariantCulture, $"  unexplained: largest residual {worstUnexplained:G3} gold in a year; months with a residual: {unexplainedMonths}\n");
        Console.Write(sb.ToString());
        if (path != null) { File.WriteAllText(path, csv.ToString()); Console.WriteLine($"Money account written to {path}"); }
    }
}
