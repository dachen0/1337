using System.Diagnostics;

namespace Sim.Stats;

/// <summary>
/// Speed (days per second, time per tick by section through <see cref="Simulation.Profiler"/>), the event queue,
/// garbage collections and allocations per simulated year, and the harness's own overhead.
/// </summary>
public sealed class PerformanceCollector : StatsCollector
{
    readonly Dictionary<string, (double Total, double Max, int Calls)> sections = new(StringComparer.Ordinal);
    long queueSum;
    int queueMax, queueSamples;
    long eventsStart;

    public override bool WantsSections => true;

    public override void Start(Simulation sim)
    {
        eventsStart = sim.EventsDispatched;
        Sample(sim);
        Year(sim);
    }

    public override void Section(Simulation sim, string section, double ms)
    {
        var (t, m, n) = sections.GetValueOrDefault(section);
        sections[section] = (t + ms, Math.Max(m, ms), n + 1);
    }

    public override void Month(Simulation sim) => Sample(sim);

    public override void Year(Simulation sim) => Point("perf.event_queue", sim.Date.Year, sim.State.Events.Count);

    void Sample(Simulation sim)
    {
        int q = sim.State.Events.Count;
        queueSum += q;
        queueMax = Math.Max(queueMax, q);
        queueSamples++;
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        int days = Math.Max(1, Ctx.Days);
        double years = days / 365.0;
        double wall = Ctx.WallTicks / (double)Stopwatch.Frequency;
        double overhead = Ctx.OverheadTicks / (double)Stopwatch.Frequency;
        double simSeconds = Math.Max(1e-9, wall - overhead);
        string parallel = Ctx.Parallel ? " (seeds ran in parallel)" : "";
        r.Set("perf.days_per_second", days / simSeconds, $"simulation only, without the harness{parallel}");
        r.Set("perf.ms_per_day", simSeconds * 1000 / days, $"wall clock{parallel}");
        r.Set("perf.harness_overhead", overhead / simSeconds, $"{overhead:F2} s in collectors against {simSeconds:F1} s simulating");
        foreach (var c in Ctx.Collectors)
            r.Set($"perf.harness_overhead.{c.GetType().Name}", c.Ticks / (double)Stopwatch.Frequency / simSeconds, "this collector's share of the overhead");
        double profiled = 0;
        foreach (var (name, (t, m, n)) in sections.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            profiled += t;
            r.Set($"perf.ms_per_day.{name}", t / days, $"{n} calls, longest {m:F2} ms");
        }
        r.Set("perf.ms_per_day.unprofiled", Math.Max(0, simSeconds * 1000 - profiled) / days, "tick time outside the profiled sections");
        var top = sections.OrderByDescending(kv => kv.Value.Total).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(3).ToList();
        if (top.Count > 0 && profiled > 0)
            r.Set("perf.ms_per_day_top3", top.Sum(kv => kv.Value.Total) / days,
                string.Join(", ", top.Select(kv => $"{kv.Key} {kv.Value.Total / days:F3} ms ({kv.Value.Total / profiled:P0})")) + " of the profiled time");
        r.Set("perf.event_queue_mean", queueSamples > 0 ? (double)queueSum / queueSamples : null, "pending events, monthly samples");
        r.Set("perf.event_queue_max", queueMax);
        r.Set("perf.events_per_day", (sim.EventsDispatched - eventsStart) / (double)days);
        string gcNote = Ctx.Parallel ? "process-wide: includes the other seeds running in parallel" : "process-wide";
        for (int g = 0; g < 3; g++) r.Set($"perf.gc_gen{g}_per_year", Ctx.Collections[g] / years, gcNote);
        r.Set("perf.alloc_mb_per_year", (Ctx.AllocatedBytes - Ctx.CollectorAllocatedBytes) / years / (1024.0 * 1024.0),
            $"allocated on the simulation's thread, without the harness's own {Ctx.CollectorAllocatedBytes / (1024.0 * 1024.0):F0} MB");
    }
}
