using Microsoft.CodeAnalysis;

namespace Deps;

/// <summary>
/// The differences <c>deps check</c> finds, by kind (new reads, new writes, new lags, new cascade reach, new streams,
/// then what is gone), each with the method that makes it: the field, the line that touches it, and the chain of calls
/// from the step. Run on a branch against <c>main</c>'s <c>access.json</c>, it is the branch's review at merge.
/// </summary>
public static class Review
{
    sealed class Group(string title)
    {
        public readonly string Title = title;
        public readonly List<string> Lines = new();
        public int Count;
    }

    public static int Print(Analysis a, Lock.File was, Lock.File now, string path)
    {
        var cat = a.Fx.Cat;
        var byId = new Dictionary<string, Step>();
        foreach (var s in a.Schedule("year").Concat(a.Events)) byId.TryAdd($"{s.Phase}:{s.Name}", s);
        var cut = new HashSet<int>(a.Core);
        cut.UnionWith(a.Init);

        var steps = new Group("New steps or handlers");
        var reads = new Group("New reads (a step reads a module it did not)");
        var writes = new Group("New writes (a step writes a module it did not)");
        var lags = new Group("New lags (a step reads what a later step of the same tick writes)");
        var cascades = new Group("New cascade reach (a step can now set off a death, a war, a command...)");
        var streams = new Group("New random streams");
        var gone = new Group("Gone");
        var groups = new[] { steps, reads, writes, lags, cascades, streams, gone };

        static IEnumerable<string> Added(IEnumerable<string> b, IEnumerable<string> n) => n.Except(b).OrderBy(x => x, StringComparer.Ordinal);


        foreach (var id in was.Steps.Keys.Union(now.Steps.Keys).OrderBy(x => x, StringComparer.Ordinal))
        {
            var b = was.Steps.GetValueOrDefault(id) ?? new Lock.StepAccess();
            var n = now.Steps.GetValueOrDefault(id) ?? new Lock.StepAccess();
            byId.TryGetValue(id, out var step);
            if (!was.Steps.ContainsKey(id)) { steps.Count++; steps.Lines.Add($"+ {id}{(step != null ? $" ({step.Target}, {step.Where})" : "")}"); }
            if (!now.Steps.ContainsKey(id)) { gone.Count++; gone.Lines.Add($"- step {id}"); }
            foreach (var m in Added(b.Reads, n.Reads))
            {
                reads.Count++;
                reads.Lines.Add($"+ {id} reads {m}");
                if (step != null) reads.Lines.AddRange(Fields(a, step, m, write: false, cut));
            }
            foreach (var m in Added(b.Writes, n.Writes))
            {
                writes.Count++;
                writes.Lines.Add($"+ {id} writes {m}");
                if (step != null) writes.Lines.AddRange(Fields(a, step, m, write: true, cut));
            }
            foreach (var t in Added(b.Triggers, n.Triggers))
            {
                cascades.Count++;
                cascades.Lines.Add($"+ {id} can set off {t}");
                if (step != null && TriggerPath(a, step.Node.Id, t) is { } line) cascades.Lines.Add(line);
            }
            foreach (var r in Added(b.Streams, n.Streams))
            {
                streams.Count++;
                streams.Lines.Add($"+ {id} draws from {r}");
                int k = cat.Find(r);
                if (step != null && k >= 0 && a.Fx.Witness(step.Node.Id, k, true, a.Core) is { } w)
                    streams.Lines.Add($"      {Chain(a, w.Path, w.Site)}");
            }
            foreach (var m in b.Reads.Except(n.Reads)) { gone.Count++; gone.Lines.Add($"- {id} reads {m}"); }
            foreach (var m in b.Writes.Except(n.Writes)) { gone.Count++; gone.Lines.Add($"- {id} writes {m}"); }
            foreach (var t in b.Triggers.Except(n.Triggers)) { gone.Count++; gone.Lines.Add($"- {id} can set off {t}"); }
            foreach (var r in b.Streams.Except(n.Streams)) { gone.Count++; gone.Lines.Add($"- {id} draws from {r}"); }
        }

        // Lags by pair of steps ("reader < writer"), so a pair that gains a module shows that module alone.
        static Dictionary<string, HashSet<string>> Pairs(IEnumerable<string> lines)
        {
            var res = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (var l in lines)
            {
                int colon = l.IndexOf(": ", StringComparison.Ordinal);
                if (colon < 0) continue;
                if (!res.TryGetValue(l[..colon], out var set)) res[l[..colon]] = set = new HashSet<string>(StringComparer.Ordinal);
                set.UnionWith(l[(colon + 2)..].Split(", ", StringSplitOptions.RemoveEmptyEntries));
            }
            return res;
        }
        foreach (var kind in was.Lags.Keys.Union(now.Lags.Keys).OrderBy(x => x, StringComparer.Ordinal))
        {
            var b = Pairs(was.Lags.GetValueOrDefault(kind) ?? new());
            var n = Pairs(now.Lags.GetValueOrDefault(kind) ?? new());
            DayGraph? g = null;
            foreach (var pair in n.Keys.Union(b.Keys).OrderBy(x => x, StringComparer.Ordinal))
            {
                var bm = b.GetValueOrDefault(pair) ?? new HashSet<string>();
                var nm = n.GetValueOrDefault(pair) ?? new HashSet<string>();
                var added = nm.Except(bm).OrderBy(x => x, StringComparer.Ordinal).ToList();
                if (added.Count > 0)
                {
                    lags.Count++;
                    string had = bm.Count > 0 ? $" (it lagged already on {string.Join(", ", bm.OrderBy(x => x, StringComparer.Ordinal))})" : "";
                    lags.Lines.Add($"+ {kind}: {pair}: {string.Join(", ", added)}{had}");
                    g ??= new DayGraph(a, kind);
                    lags.Lines.AddRange(LagFields(a, g, pair, added.ToHashSet()));
                }
                var lost = bm.Except(nm).OrderBy(x => x, StringComparer.Ordinal).ToList();
                if (lost.Count > 0) { gone.Count++; gone.Lines.Add($"- {kind} lag: {pair}: {string.Join(", ", lost)}"); }
            }
        }

        foreach (var gr in groups.Where(x => x.Count > 0))
        {
            Console.WriteLine($"{gr.Title}: {gr.Count}");
            foreach (var line in gr.Lines) Console.WriteLine($"  {line}");
            Console.WriteLine();
        }
        int total = groups.Sum(x => x.Count);
        Console.WriteLine(total == 0
            ? $"access as recorded in {path}"
            : $"{total} differences from {path}: read them; if they are meant, record them with `deps lock`");
        return total == 0 ? 0 : 1;
    }

    /// <summary>Up to three fields of the module the step touches, each with its line and chain of calls.</summary>
    static IEnumerable<string> Fields(Analysis a, Step s, string module, bool write, HashSet<int> cut)
    {
        var cat = a.Fx.Cat;
        var set = write ? a.WNoInit[s.Node.Id] : s.Node.CReads;
        var keys = set.Items().Where(k => DayGraph.Data(cat, k) && a.ModuleOf(k) == module).OrderBy(k => cat.Keys[k], StringComparer.Ordinal).ToList();
        foreach (int k in keys.Take(3))
        {
            var w = a.Fx.Witness(s.Node.Id, k, write, write ? cut : a.Core) ?? a.Fx.Witness(s.Node.Id, k, write, a.Core);
            yield return $"      {cat.Keys[k]}: {(w is { } x ? Chain(a, x.Path, x.Site) : "?")}";
        }
        if (keys.Count > 3) yield return $"      and {keys.Count - 3} more: {string.Join(", ", keys.Skip(3).Take(8).Select(k => cat.Keys[k]))}{(keys.Count > 11 ? ", ..." : "")}";
    }

    /// <summary>The fields behind a new lag ("reader &lt; writer: modules"): where the reader reads and the writer writes.</summary>
    static IEnumerable<string> LagFields(Analysis a, DayGraph g, string pair, HashSet<string> modules)
    {
        var cat = a.Fx.Cat;
        int lt = pair.IndexOf(" < ", StringComparison.Ordinal);
        if (lt < 0) yield break;
        string reader = pair[..lt], writer = pair[(lt + 3)..];
        var edge = g.Edges().FirstOrDefault(e => e.Lag && g.Steps[e.To].Name == reader && g.Steps[e.From].Name == writer);
        if (edge == null) yield break;
        var rs = g.Steps[edge.To];
        var ws = g.Steps[edge.From];
        var fields = edge.Fields.Where(k => modules.Contains(a.ModuleOf(k))).OrderBy(k => cat.Keys[k], StringComparer.Ordinal).ToList();
        foreach (int k in fields.Take(3))
        {
            var r = a.Fx.Witness(rs.Node.Id, k, false, a.Core);
            var w = a.Fx.Witness(ws.Node.Id, k, true, a.Core);
            yield return $"      {cat.Keys[k]} [{a.ModuleOf(k)}]";
            yield return $"         read by {reader}: {(r is { } x ? Chain(a, x.Path, x.Site) : "?")}";
            yield return $"         written by {writer}: {(w is { } y ? Chain(a, y.Path, y.Site) : "?")}";
        }
        if (fields.Count > 3) yield return $"      and {fields.Count - 3} more: {string.Join(", ", fields.Skip(3).Take(8).Select(k => cat.Keys[k]))}{(fields.Count > 11 ? ", ..." : "")}";
    }

    /// <summary>The chain of calls from a step to the call that sets off the cascade.</summary>
    static string? TriggerPath(Analysis a, int from, string trigger)
    {
        var fx = a.Fx;
        int target = fx.Nodes.FindIndex(n => n.Name == trigger || n.Name == "Simulation." + trigger);
        if (target < 0) return null;
        var prev = new Dictionary<int, int> { [from] = -1 };
        var q = new Queue<int>();
        q.Enqueue(from);
        while (q.Count > 0)
        {
            int x = q.Dequeue();
            foreach (var c in fx.Nodes[x].Calls)
            {
                if (c.Callee == target)
                {
                    var path = new List<int>();
                    for (int y = x; y >= 0; y = prev[y]) path.Add(y);
                    path.Reverse();
                    return $"      {Chain(a, path, c.Loc)} > {Short(fx.Nodes[target].Name)}";
                }
                if (prev.ContainsKey(c.Callee) || a.Core.Contains(c.Callee) || !fx.Nodes[c.Callee].Triggers.Contains(target)) continue;
                prev[c.Callee] = x;
                q.Enqueue(c.Callee);
            }
        }
        return null;
    }

    static string Short(string name) => name.Replace("Simulation.", "");

    /// <summary>"in Method at file:line, from First > ... > Method" (the step's own pseudo-node left out).</summary>
    static string Chain(Analysis a, List<int> path, Location site)
    {
        var names = path.Skip(1).Select(i => Short(a.Fx.Nodes[i].Name)).ToList();
        if (names.Count == 0) return $"at {SimSource.LineOf(site)}, in the step's own line";
        string shown = names.Count <= 8 ? string.Join(" > ", names) : string.Join(" > ", names.Take(3)) + " > ... > " + string.Join(" > ", names.TakeLast(4));
        return $"in {names[^1]} at {SimSource.LineOf(site)}, from {shown}";
    }
}
