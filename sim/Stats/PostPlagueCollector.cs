namespace Sim.Stats;

/// <summary>
/// The half-century after the plague, the project's integration test (PLAN.md §5.6, "the chain to watch"): output per
/// head, total output, crown revenue and the crown's share of output after the great pandemic, each against its
/// level before it took hold. Reads the yearly series of <see cref="EconomyCollector"/> (sampled on 1 December and
/// labelled with the following year) at the end, so it costs nothing while the game runs. Wages, rents and lords'
/// incomes stay "not measured" until the systems that pay them exist.
/// </summary>
public sealed class PostPlagueCollector : StatsCollector
{
    static readonly string[] Ids =
    {
        "chain.output_per_head_ratio", "chain.output_per_head_ratio_1360s", "chain.output_ratio", "chain.pop_ratio",
        "chain.crown_revenue_ratio", "chain.crown_share_ratio",
    };
    readonly PandemicClock clock = new();

    public override void Start(Simulation sim)
    {
        clock.Start(sim);
    }

    public override void Month(Simulation sim) => clock.Check(sim);

    public override void Finish(Simulation sim, StatsResult r)
    {
        var series = Ctx.Result.Series;
        if (!series.TryGetValue("econ.output_per_head", out var perHead) || !series.TryGetValue("econ.output_total", out var output)
            || !series.TryGetValue("econ.crown_revenue", out var revenue) || !series.TryGetValue("econ.pop_millions", out var pop))
        {
            foreach (var id in Ids)
                r.NotMeasured(id, "needs the economy collector's yearly series (EconomyCollector in StatsCollectors.Default)");
            return;
        }
        if (clock.Day < 0)
        {
            foreach (var id in Ids)
                r.Set(id, null, "the pandemic never took hold in this run");
            return;
        }
        int arrivalYear = new Date(clock.Day).Year;
        // Before: every sample up to the one before the pandemic took hold. After: samples labelled within a window of
        // years after the arrival.
        List<double> Before(SortedDictionary<int, double> s) => s.Where(kv => Date.Of(kv.Key, 1, 1).Days <= clock.Day).Select(kv => kv.Value).ToList();
        List<double> After(SortedDictionary<int, double> s, int from, int to) => s.Where(kv => kv.Key - arrivalYear >= from && kv.Key - arrivalYear <= to).Select(kv => kv.Value).ToList();
        string Window(int from, int to) => $"{arrivalYear + from}–{arrivalYear + to}";
        double? RatioOf(SortedDictionary<int, double> s, int from, int to, out string note)
        {
            var b = Before(s);
            var a = After(s, from, to);
            note = $"mean of {a.Count} yearly samples {Window(from, to)} against {b.Count} before {arrivalYear}";
            if (b.Count == 0 || a.Count < 3 || b.Average() <= 0) { note = $"run ends before {Window(from, to)} or no sample before the arrival"; return null; }
            return a.Average() / b.Average();
        }

        // England's figures are for 1348 against about 1400 (output) and the 1360s (crown revenue).
        r.Set("chain.output_per_head_ratio", RatioOf(perHead, 45, 55, out var n1), n1);
        r.Set("chain.output_ratio", RatioOf(output, 45, 55, out var n2), n2);
        r.Set("chain.pop_ratio", RatioOf(pop, 45, 55, out var n3), n3);
        r.Set("chain.crown_revenue_ratio", RatioOf(revenue, 15, 25, out var n4), n4);
        var share = new SortedDictionary<int, double>();
        foreach (var (y, v) in revenue) if (output.TryGetValue(y, out var o) && o > 0) share[y] = v / o;
        r.Set("chain.crown_share_ratio", RatioOf(share, 15, 25, out var n5), n5);
        r.Set("chain.output_per_head_ratio_1360s", RatioOf(perHead, 15, 25, out var n6), n6);
    }
}
