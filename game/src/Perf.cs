using System.Diagnostics;
using System.Text;

namespace Game;

/// <summary>Accumulates timings of named sections; printed by automated runs.</summary>
public static class Perf
{
    static readonly Dictionary<string, (double Total, double Max, int Count)> sections = new();

    public static long Start() => Stopwatch.GetTimestamp();

    public static void End(string name, long start)
    {
        double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        var (t, m, n) = sections.GetValueOrDefault(name);
        sections[name] = (t + ms, Math.Max(m, ms), n + 1);
    }

    /// <summary>Records <paramref name="count"/> calls that took <paramref name="totalMs"/> together.</summary>
    public static void Add(string name, double totalMs, int count)
    {
        var (t, m, n) = sections.GetValueOrDefault(name);
        sections[name] = (t + totalMs, Math.Max(m, totalMs), n + count);
    }

    public static string Report()
    {
        var sb = new StringBuilder();
        foreach (var (k, (t, m, n)) in sections.OrderByDescending(x => x.Value.Total))
            sb.AppendLine($"  {k,-22} calls {n,6}  avg {t / Math.Max(1, n),7:F2} ms  max {m,7:F2} ms  total {t,8:F0} ms");
        return sb.ToString();
    }
}
