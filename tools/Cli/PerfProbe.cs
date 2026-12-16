using Sim;

/// <summary>
/// Time and allocation by profiled section (`markets --probe perf [--years 3]`): after a year's warm-up, each
/// section's milliseconds and megabytes allocated a year (allocation since the previous section ended, so nested
/// sections report their own and the parent the rest).
/// </summary>
static class PerfProbe
{
    public static int Run(Simulation sim, Dictionary<string, string> opts)
    {
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 3;
        for (int i = 0; i < 365; i++) sim.Tick();
        var ms = new SortedDictionary<string, double>(StringComparer.Ordinal);
        var mb = new SortedDictionary<string, double>(StringComparer.Ordinal);
        var calls = new SortedDictionary<string, int>(StringComparer.Ordinal);
        long last = GC.GetAllocatedBytesForCurrentThread();
        sim.Profiler = (section, t) =>
        {
            long now = GC.GetAllocatedBytesForCurrentThread();
            ms[section] = ms.GetValueOrDefault(section) + t;
            mb[section] = mb.GetValueOrDefault(section) + (now - last) / 1e6;
            calls[section] = calls.GetValueOrDefault(section) + 1;
            last = GC.GetAllocatedBytesForCurrentThread();
        };
        long a0 = GC.GetAllocatedBytesForCurrentThread();
        int g2 = GC.CollectionCount(2);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < years * 365; i++) sim.Tick();
        sw.Stop();
        sim.Profiler = null;
        double total = (GC.GetAllocatedBytesForCurrentThread() - a0) / 1e6 / years;
        Console.WriteLine($"{years * 365 / sw.Elapsed.TotalSeconds:F0} days/s; allocated {total:F1} MB a year; gen-2 collections {(GC.CollectionCount(2) - g2) / (double)years:F2} a year");
        Console.WriteLine("section                    ms/month   MB/year   calls/year");
        foreach (var (k, v) in mb.OrderByDescending(kv => kv.Value))
            Console.WriteLine($"{k,-26} {ms[k] / (years * 12),8:F3} {v / years,9:F2} {calls[k] / (double)years,10:F0}");
        return 0;
    }
}
