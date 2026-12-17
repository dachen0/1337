using System.Text.Json;

namespace Deps;

/// <summary>
/// Stage 0 of the architecture (docs/design/architecture.md): the measured access of every step and event handler at the
/// grain of a system, written once (<c>deps lock</c>) and compared on every change (<c>deps check</c>). It declares nothing
/// anybody chose; it makes a change of who touches whose state, a new implicit lag, a new cascade or a new random stream
/// visible in review, the way a lock file makes a new dependency visible.
/// </summary>
public static class Lock
{
    public sealed class StepAccess
    {
        public List<string> Writes { get; set; } = new();
        public List<string> Reads { get; set; } = new();
        public List<string> Triggers { get; set; } = new();
        public List<string> Streams { get; set; } = new();
    }

    public sealed class File
    {
        public Dictionary<string, StepAccess> Steps { get; set; } = new();
        /// <summary>Per schedule (day, month, year): "reader &lt; writer: systems" for each pair where a step reads what a later step writes.</summary>
        public Dictionary<string, List<string>> Lags { get; set; } = new();
    }

    static readonly JsonSerializerOptions Opts = new() { WriteIndented = true };

    public static File Measure(Analysis a)
    {
        var cat = a.Fx.Cat;
        string Owner(int k) => cat.Decls[k]?.ContainingType is { } t ? Coupling.SystemOf(SimSource.FileOf(t)) : "?";
        var f = new File();
        foreach (var s in a.Schedule("year").Concat(a.Events))
        {
            string id = $"{s.Phase}:{s.Name}";
            if (f.Steps.ContainsKey(id)) continue;
            f.Steps[id] = new StepAccess
            {
                Writes = a.WNoInit[s.Node.Id].Items().Where(k => DayGraph.Data(cat, k)).Select(Owner).Distinct().OrderBy(x => x).ToList(),
                Reads = s.Node.CReads.Items().Where(k => DayGraph.Data(cat, k)).Select(Owner).Distinct().OrderBy(x => x).ToList(),
                Triggers = s.Node.Triggers.Select(t => a.Fx.Nodes[t].Name.Replace("Simulation.", "")).Distinct().OrderBy(x => x).ToList(),
                Streams = s.Node.CWrites.Items().Where(k => cat.Cats[k] == Cat.Rng).Select(k => cat.Keys[k]).OrderBy(x => x).ToList(),
            };
        }
        foreach (var kind in new[] { "day", "month", "year" })
        {
            var g = new DayGraph(a, kind);
            f.Lags[kind] = g.Edges().Where(e => e.Lag)
                .Select(e => $"{g.Steps[e.To].Name} < {g.Steps[e.From].Name}: {string.Join(", ", e.Fields.Select(Owner).Distinct().OrderBy(x => x))}")
                .OrderBy(x => x).ToList();
        }
        return f;
    }

    public static int Write(Analysis a, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, JsonSerializer.Serialize(Measure(a), Opts));
        Console.WriteLine($"written {path}");
        return 0;
    }

    public static int Check(Analysis a, string path)
    {
        var was = JsonSerializer.Deserialize<File>(System.IO.File.ReadAllText(path))!;
        var now = Measure(a);
        var diffs = new List<string>();
        void Cmp(string what, IEnumerable<string> before, IEnumerable<string> after)
        {
            var b = before.ToHashSet();
            var n = after.ToHashSet();
            foreach (var x in n.Except(b).OrderBy(x => x)) diffs.Add($"+ {what}: {x}");
            foreach (var x in b.Except(n).OrderBy(x => x)) diffs.Add($"- {what}: {x}");
        }
        foreach (var id in was.Steps.Keys.Union(now.Steps.Keys).OrderBy(x => x))
        {
            var b = was.Steps.GetValueOrDefault(id) ?? new StepAccess();
            var n = now.Steps.GetValueOrDefault(id) ?? new StepAccess();
            if (!was.Steps.ContainsKey(id)) diffs.Add($"+ step {id}");
            if (!now.Steps.ContainsKey(id)) diffs.Add($"- step {id}");
            Cmp($"{id} writes", b.Writes, n.Writes);
            Cmp($"{id} reads", b.Reads, n.Reads);
            Cmp($"{id} triggers", b.Triggers, n.Triggers);
            Cmp($"{id} draws from", b.Streams, n.Streams);
        }
        foreach (var kind in was.Lags.Keys.Union(now.Lags.Keys).OrderBy(x => x))
            Cmp($"{kind} lag", was.Lags.GetValueOrDefault(kind) ?? new(), now.Lags.GetValueOrDefault(kind) ?? new());
        foreach (var d in diffs) Console.WriteLine(d);
        Console.WriteLine(diffs.Count == 0
            ? $"access as recorded in {path}"
            : $"{diffs.Count} differences from {path}: read them; if they are meant, record them with `deps lock`");
        return diffs.Count == 0 ? 0 : 1;
    }
}
