using Sim.Scheduling;

namespace Deps;

/// <summary>
/// deps lags [--kind day|month|year] [--step name] [--module name] [--all]: the fields behind the declared lags, for
/// whoever writes their words (sim/ScheduleAccess.cs). For each field one step writes and an earlier step of the same
/// tick reads: its module, the writer and where it writes, and each early reader and where it reads (a handler of the
/// events step by name). Quantities only unless --all; the first of a month unless --kind.
/// <para>deps lags --unread [--module name]: the lags nobody has given a word, by the module read, for its owner: each
/// reader, the fields of the module it reads that a later step writes, and those writers.</para>
/// </summary>
public static class Lags
{
    public static int Run(Analysis a, string[] args)
    {
        if (args.Contains("--unread")) return Unread(a, Program.Opt(args, "--module"));
        var cat = a.Fx.Cat;
        var g = new DayGraph(a, Program.Opt(args, "--kind") ?? "month");
        string? onlyStep = Program.Opt(args, "--step"), onlyModule = Program.Opt(args, "--module");
        bool all = args.Contains("--all");
        string Site(Step s, int key, bool write)
        {
            var w = a.Fx.Witness(s.Node.Id, key, write, a.Core);
            if (w == null) return "?";
            var path = w.Value.Path.Skip(1).Select(i => a.Fx.Nodes[i].Name.Replace("Simulation.", "")).ToList();
            return $"{SimSource.LineOf(w.Value.Site)} via {string.Join(" > ", path)}";
        }
        int n = 0;
        foreach (var (f, l) in g.Fields())
        {
            var writers = l.Where(x => x.Write).Select(x => x.Step).ToList();
            if (writers.Count != 1 || !all && !Reports.Quantity(cat, f)) continue;
            int k = cat.Find(f);
            if (onlyModule != null && a.ModuleOf(k) != onlyModule) continue;
            var early = l.Where(x => x.Read && !x.Write && x.Step < writers[0]).Select(x => x.Step)
                .Where(r => onlyStep == null || g.Steps[r].Name == onlyStep || g.Steps[r].Name == Plan.EventsStep).ToList();
            var lines = new List<string>();
            foreach (int r in early)
            {
                var rs = g.Steps[r];
                if (rs.Name == Plan.EventsStep)
                {
                    foreach (var h in a.Events.Where(h => h.Node.CReads.Get(k) && (onlyStep == null || h.Name == onlyStep || onlyStep == Plan.EventsStep)))
                        lines.Add($"   events/{h.Name}: {Site(h, k, false)}");
                }
                else lines.Add($"   {rs.Name}: {Site(rs, k, false)}");
            }
            if (lines.Count == 0) continue;
            n++;
            var ws = g.Steps[writers[0]];
            Console.WriteLine($"## {f} [{a.ModuleOf(k)}] written by {ws.Name}: {Site(ws, k, true)}");
            foreach (var line in lines) Console.WriteLine(line);
        }
        Console.WriteLine($"{n} fields read before their one writer ({g.Kind}{(all ? "" : ", quantities")})");
        return 0;
    }

    static int Unread(Analysis a, string? onlyModule)
    {
        var cat = a.Fx.Cat;
        var steps = a.Schedule("year").Where(s => s.Name != "calendar").ToList();
        var nodes = steps.ToDictionary(s => $"{s.Phase}:{s.Name}");
        foreach (var h in a.Events) nodes[$"event:{h.Name}"] = h;
        var byName = steps.ToDictionary(s => s.Name);
        var decl = Declarations.ReadEntries(a.Src);
        var access = decl.ToDictionary(x => x.Key, x => new Access(x.Key, string.Join(" ", x.Value.Reads), string.Join(" ", x.Value.Writes)));
        var required = Plan.RequiredLags(steps.Select(s => $"{s.Phase}:{s.Name}").ToList(), a.Events.Select(h => $"event:{h.Name}").ToList(), access);
        var lines = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        int moduleOnly = 0;
        foreach (var (id, e) in decl)
            foreach (var (m, word, _) in e.Lags.Where(l => l.Word == "Unread" && (onlyModule == null || l.Module == onlyModule)))
            {
                if (!nodes.TryGetValue(id, out var reader) || !required.TryGetValue(id, out var req) || !req.TryGetValue(m, out var writers)) continue;
                var written = writers.Where(byName.ContainsKey).SelectMany(w => a.WNoInit[byName[w].Node.Id].Items()).ToHashSet();
                var fields = reader.Node.CReads.Items().Where(k => DayGraph.Data(cat, k) && a.ModuleOf(k) == m && written.Contains(k))
                    .Select(k => cat.Keys[k]).OrderBy(f => f, StringComparer.Ordinal).ToList();
                if (fields.Count == 0) moduleOnly++;
                string shown = fields.Count == 0 ? "no field it reads is written later (a lag of the module, not of a field)"
                    : string.Join(", ", fields.Take(8)) + (fields.Count > 8 ? $" and {fields.Count - 8} more" : "");
                if (!lines.TryGetValue(m, out var l)) lines[m] = l = new();
                l.Add($"   {id}: {shown}; written later by {string.Join(", ", writers)}");
            }
        foreach (var (m, l) in lines.OrderByDescending(x => x.Value.Count).ThenBy(x => x.Key, StringComparer.Ordinal))
        {
            Console.WriteLine($"## {m}: {l.Count} lag{(l.Count == 1 ? "" : "s")} without a word");
            foreach (var line in l) Console.WriteLine(line);
        }
        Console.WriteLine($"{lines.Values.Sum(l => l.Count)} lags without a word, on {lines.Count} modules; {moduleOnly} of them read no field a later step writes");
        return 0;
    }
}
