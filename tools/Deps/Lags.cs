using Sim.Scheduling;

namespace Deps;

/// <summary>
/// deps lags [--kind day|month|year] [--step name] [--module name] [--all]: the fields behind the declared lags, for
/// whoever writes their words (sim/ScheduleAccess.cs). For each field one step writes and an earlier step of the same
/// tick reads: its module, the writer and where it writes, and each early reader and where it reads (a handler of the
/// events step by name). Quantities only unless --all; the first of a month unless --kind.
/// </summary>
public static class Lags
{
    public static int Run(Analysis a, string[] args)
    {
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
}
