using Sim.Scheduling;

namespace Deps;

/// <summary>
/// deps lags [--kind day|month|year] [--step name] [--module name] [--all]: the fields behind the declared lags, for
/// whoever writes their words (sim/ScheduleAccess.cs). For each field one step writes and an earlier step of the same
/// tick reads: its module, the writer and where it writes, and each early reader and where it reads (a handler of the
/// events step by name). Quantities only unless --all; the first of a month unless --kind.
/// <para>deps lags --unread: the lags nobody has given a word, counted by the module read and by the module reading.</para>
/// <para>deps lags --unread --module M [--read R] [--step S] [--worded]: for an owner, the lags M's steps and handlers read
/// (M as the reader), each with its fields, the line where the reader reads each and the lines where the later steps
/// write it, and the <c>deps word</c> line that gives it a word. --read R: only the lags on module R (R as the module
/// read; with no --module, every reader of R). --worded: the lags with a word too, with it. --brief: a line a lag, by the
/// module reading (docs/design/architecture_graph/unread_lags.md is this, for every module).</para>
/// </summary>
public static class Lags
{
    public static int Run(Analysis a, string[] args)
    {
        if (args.Contains("--unread")) return Unread(a, args);
        var cat = a.Fx.Cat;
        var g = new DayGraph(a, Program.Opt(args, "--kind") ?? "month");
        string? onlyStep = Program.Opt(args, "--step"), onlyModule = Program.Opt(args, "--module");
        bool all = args.Contains("--all");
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
                        lines.Add($"   events/{h.Name}: {Site(a, h, k, false)}");
                }
                else lines.Add($"   {rs.Name}: {Site(a, rs, k, false)}");
            }
            if (lines.Count == 0) continue;
            n++;
            var ws = g.Steps[writers[0]];
            Console.WriteLine($"## {f} [{a.ModuleOf(k)}] written by {ws.Name}: {Site(a, ws, k, true)}");
            foreach (var line in lines) Console.WriteLine(line);
        }
        Console.WriteLine($"{n} fields read before their one writer ({g.Kind}{(all ? "" : ", quantities")})");
        return 0;
    }

    /// <summary>Where a step reads or writes a field: the line, and the calls from the step to it.</summary>
    static string Site(Analysis a, Step s, int key, bool write)
    {
        var w = a.Fx.Witness(s.Node.Id, key, write, a.Core) ?? a.Fx.Witness(s.Node.Id, key, write);
        if (w == null) return "?";
        var path = w.Value.Path.Skip(1).Select(i => a.Fx.Nodes[i].Name.Replace("Simulation.", "")).ToList();
        return $"{SimSource.LineOf(w.Value.Site)}{(path.Count > 0 ? " via " + string.Join(" > ", path) : "")}";
    }

    /// <summary>The schedule's steps and handlers by declared id (month:climate, event:TieDue), and the steps by name.</summary>
    public sealed class Readers
    {
        public readonly List<Step> Steps;
        public readonly Dictionary<string, Step> ById = new(), ByName = new();
        public readonly List<string> StepIds, HandlerIds;

        public Readers(Analysis a)
        {
            Steps = a.Schedule("year").Where(s => s.Name != "calendar").ToList();
            foreach (var s in Steps) { ById[$"{s.Phase}:{s.Name}"] = s; ByName[s.Name] = s; }
            foreach (var h in a.Events) ById[$"event:{h.Name}"] = h;
            StepIds = Steps.Select(s => $"{s.Phase}:{s.Name}").ToList();
            HandlerIds = a.Events.Select(h => $"event:{h.Name}").ToList();
        }
    }

    /// <summary>
    /// The fields behind a lag at module grain: those of <paramref name="module"/> that <paramref name="reader"/> reads and
    /// one of <paramref name="writers"/> (later steps, by name) writes, lazy initialisers left out. None: the reader reads
    /// only fields of the module that no later step writes, so it is a lag of the module, not of a field.
    /// </summary>
    public static List<int> Fields(Analysis a, Readers rs, Step reader, string module, IEnumerable<string> writers)
    {
        var cat = a.Fx.Cat;
        var written = writers.Where(rs.ByName.ContainsKey).SelectMany(w => a.WNoInit[rs.ByName[w].Node.Id].Items()).ToHashSet();
        return reader.Node.CReads.Items().Where(k => DayGraph.Data(cat, k) && a.ModuleOf(k) == module && written.Contains(k))
            .OrderBy(k => cat.Keys[k], StringComparer.Ordinal).ToList();
    }

    static int Unread(Analysis a, string[] args)
    {
        string? reader = Program.Opt(args, "--module"), read = Program.Opt(args, "--read"), onlyStep = Program.Opt(args, "--step");
        bool worded = args.Contains("--worded"), brief = args.Contains("--brief");
        var cat = a.Fx.Cat;
        var rs = new Readers(a);
        var decl = Declarations.ReadEntries(a.Src);
        var access = decl.ToDictionary(x => x.Key, x => new Access(x.Key, string.Join(" ", x.Value.Reads), string.Join(" ", x.Value.Writes)));
        var required = Plan.RequiredLags(rs.StepIds, rs.HandlerIds, access);
        bool detail = reader != null || read != null || onlyStep != null || brief;
        var found = new List<(string ReaderModule, string Id, Step Reader, string Module, string Word, string Note, List<string> Writers)>();
        foreach (var (id, e) in decl)
        {
            if (!rs.ById.TryGetValue(id, out var r) || !required.TryGetValue(id, out var req)) continue;
            if (reader != null && r.Module != reader) continue;
            if (onlyStep != null && id != onlyStep && r.Name != onlyStep) continue;
            foreach (var (m, word, note) in e.Lags)
                if ((word == Declarations.Unread || worded && detail) && (read == null || m == read) && req.TryGetValue(m, out var writers))
                    found.Add((r.Module, id, r, m, word, note, writers));
        }
        if (!detail)
        {
            Console.WriteLine("Lags without a word, by the module read:");
            foreach (var g in found.GroupBy(f => f.Module).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal))
                Console.WriteLine($"   {g.Key,-22} {g.Count()}");
            Console.WriteLine("By the module reading (its owner words them: deps lags --unread --module <M>):");
            foreach (var g in found.GroupBy(f => f.ReaderModule).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal))
                Console.WriteLine($"   {g.Key,-22} {g.Count()}");
            Console.WriteLine($"{found.Count} lags without a word");
            return 0;
        }
        int moduleOnly = 0;
        string? lastModule = null;
        foreach (var f in brief ? found.OrderBy(f => f.ReaderModule, StringComparer.Ordinal).ToList() : found)
        {
            var fields = Fields(a, rs, f.Reader, f.Module, f.Writers);
            if (fields.Count == 0) moduleOnly++;
            string said = f.Word == Declarations.Unread ? "no word yet" : $"{f.Word}, \"{f.Note}\"";
            if (brief)
            {
                if (f.ReaderModule != lastModule)
                {
                    lastModule = f.ReaderModule;
                    Console.WriteLine($"\n## {f.ReaderModule}: {found.Count(x => x.ReaderModule == f.ReaderModule)}\n");
                }
                string fs = fields.Count == 0 ? "(no field it reads is written later)"
                    : string.Join(", ", fields.Take(6).Select(k => cat.Keys[k])) + (fields.Count > 6 ? $" and {fields.Count - 6} more" : "");
                Console.WriteLine($"- `{f.Id}` reads {f.Module}: {fs}; written later by {string.Join(", ", f.Writers)}{(f.Word == Declarations.Unread ? "" : $" ({said})")}");
                continue;
            }
            Console.WriteLine($"## {f.Id} [{f.ReaderModule}] reads {f.Module}, written later by {string.Join(", ", f.Writers)}: {said}");
            if (fields.Count == 0)
                Console.WriteLine("   no field it reads is written later: a lag of the module, not of a field (deps declare words it NoField)");
            foreach (int k in fields)
            {
                Console.WriteLine($"   {cat.Keys[k]}");
                Console.WriteLine($"      read    {Site(a, f.Reader, k, false)}");
                foreach (var w in f.Writers.Where(rs.ByName.ContainsKey).Select(w => rs.ByName[w]).Where(w => a.WNoInit[w.Node.Id].Get(k)))
                    Console.WriteLine($"      written by {w.Name}: {Site(a, w, k, true)}");
            }
            if (f.Word == Declarations.Unread && fields.Count > 0)
                Console.WriteLine($"   deps word {f.Id} {f.Module} meant|unknown|suspect \"{string.Join(", ", fields.Take(4).Select(k => cat.Keys[k]))}{(fields.Count > 4 ? ", ..." : "")}: <why>\"");
        }
        Console.WriteLine($"{(brief ? "\n" : "")}{found.Count} lag{(found.Count == 1 ? "" : "s")}{(worded ? "" : " without a word")}" +
                          $"{(reader != null ? $" read by {reader}'s steps and handlers" : "")}{(read != null ? $" on {read}" : "")}" +
                          $"{(moduleOnly > 0 ? $"; {moduleOnly} of them read no field a later step writes" : "")}");
        return 0;
    }
}
