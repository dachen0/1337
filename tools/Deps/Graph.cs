using System.Text;
using Microsoft.CodeAnalysis;

namespace Deps;

/// <summary>The step-level graph of one kind of day (core view): who writes what who reads, in which order.</summary>
public sealed class DayGraph
{
    public readonly string Kind;
    public readonly List<Step> Steps;
    public readonly List<HashSet<int>> R = new(), W = new();
    readonly Analysis a;

    /// <summary>
    /// Fields that are channels or records rather than inputs: the event queue (every scheduler pushes, ordered by its
    /// sequence number), the chronicle and ledgers (written to be read by people), the random streams (reported on their
    /// own). They are left out of the data-flow edges and cycles and reported separately.
    /// </summary>
    public static bool Channel(string key) =>
        key.StartsWith("EventQueue.") || key.StartsWith("ScheduledEvent.") || key.StartsWith("Chronicle") || key.StartsWith("Ledger")
        || key.StartsWith("DemographyStats.") || key.StartsWith("ArmyCounters.") || key.EndsWith("Stats") || key.Contains("Stats.");

    public DayGraph(Analysis a, string kind, bool core = true)
    {
        this.a = a;
        Kind = kind;
        Steps = a.Schedule(kind);
        var cat = a.Fx.Cat;
        foreach (var s in Steps)
        {
            var rs = core ? s.Node.CReads : s.Node.TReads;
            var ws = core ? a.WNoInit[s.Node.Id] : s.Node.TWrites;
            R.Add(rs.Items().Where(k => Data(cat, k)).ToHashSet());
            W.Add(ws.Items().Where(k => Data(cat, k)).ToHashSet());
        }
    }

    public static bool Data(Catalog cat, int k) => cat.Cats[k] is Cat.State or Cat.StateUnsaved && !Channel(cat.Keys[k]);

    public sealed record Edge(int From, int To, List<int> Fields)
    {
        public bool Lag => From > To;
    }

    public List<Edge> Edges()
    {
        var res = new List<Edge>();
        for (int i = 0; i < Steps.Count; i++)
            for (int j = 0; j < Steps.Count; j++)
            {
                if (i == j) continue;
                var f = W[i].Where(R[j].Contains).OrderBy(k => a.Fx.Cat.Keys[k], StringComparer.Ordinal).ToList();
                if (f.Count > 0) res.Add(new Edge(i, j, f));
            }
        return res;
    }

    public List<List<int>> Cycles(List<Edge> edges)
    {
        var adj = new List<int>[Steps.Count];
        for (int i = 0; i < adj.Length; i++) adj[i] = new();
        foreach (var e in edges) adj[e.From].Add(e.To);
        return Scc.Of(Steps.Count, i => adj[i]).Where(c => c.Count > 1).Select(c => c.OrderBy(x => x).ToList()).ToList();
    }

    /// <summary>For each field: the steps that touch it, in order, with R, W or RW.</summary>
    public SortedDictionary<string, List<(int Step, bool Read, bool Write)>> Fields()
    {
        var res = new SortedDictionary<string, List<(int, bool, bool)>>(StringComparer.Ordinal);
        var keys = R.SelectMany(x => x).Concat(W.SelectMany(x => x)).Distinct();
        foreach (int k in keys)
        {
            var l = new List<(int, bool, bool)>();
            for (int i = 0; i < Steps.Count; i++)
            {
                bool r = R[i].Contains(k), w = W[i].Contains(k);
                if (r || w) l.Add((i, r, w));
            }
            res[a.Fx.Cat.Keys[k]] = l;
        }
        return res;
    }
}

public static partial class Reports
{
    static string Code(string s) => "`" + s + "`";

    /// <summary>Rows a candidate table shows in markdown (sorted: quantities first); the JSON has them all.</summary>
    const int Cap = 80;

    /// <summary>A number that measures something (not an id, a count of a list, a flag, an enum or a reference).</summary>
    public static bool Quantity(Catalog cat, string key)
    {
        int k = cat.Find(key);
        if (k < 0 || cat.Decls[k] is not { } d) return false;
        var t = d switch { Microsoft.CodeAnalysis.IFieldSymbol f => f.Type, Microsoft.CodeAnalysis.IPropertySymbol p => p.Type, _ => null };
        if (t == null) return false;
        string name = key.Split('.').Last();
        if (name == "Id" || name.EndsWith("Id") || name.EndsWith("Version") || name.EndsWith("Stamp")) return false;
        if (t is Microsoft.CodeAnalysis.IArrayTypeSymbol at) t = at.ElementType;
        return t.SpecialType is Microsoft.CodeAnalysis.SpecialType.System_Double or Microsoft.CodeAnalysis.SpecialType.System_Single
            or Microsoft.CodeAnalysis.SpecialType.System_Int64 or Microsoft.CodeAnalysis.SpecialType.System_Decimal;
    }

    static readonly System.Text.RegularExpressions.Regex LagWords = new(@"\b(last|previous|yesterday|before|lag|stale|old|month's|year's|prior|earlier)\b",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>Whether a comment within three lines of a site speaks of the previous period.</summary>
    static bool Said(Microsoft.CodeAnalysis.Location loc)
    {
        var tree = loc.SourceTree;
        if (tree == null) return false;
        var text = tree.GetText();
        int line = loc.GetLineSpan().StartLinePosition.Line;
        for (int l = Math.Max(0, line - 3); l <= Math.Min(text.Lines.Count - 1, line + 3); l++)
        {
            string s = text.Lines[l].ToString();
            int c = s.IndexOf("//", StringComparison.Ordinal);
            if (c < 0) c = s.IndexOf("///", StringComparison.Ordinal);
            if (c >= 0 && LagWords.IsMatch(s[c..])) return true;
        }
        return false;
    }

    /// <summary>A site in the source, "file:line", for a step touching a key (core view: not inside a cut cascade).</summary>
    static string Site(Analysis a, Step s, int key, bool write)
    {
        var w = a.Fx.Witness(s.Node.Id, key, write, a.Core);
        if (w == null) return "?";
        var path = w.Value.Path.Skip(1).Select(i => a.Fx.Nodes[i].Name.Replace("Simulation.", "")).ToList();
        return $"{SimSource.LineOf(w.Value.Site)} (via {string.Join(" > ", path.Count > 3 ? path.Take(1).Append("…").Concat(path.TakeLast(2)) : path)})";
    }

    public static void WriteAll(Analysis a, string outDir)
    {
        var json = new Dictionary<string, object>();
        var md = new StringBuilder();
        var cat = a.Fx.Cat;
        md.AppendLine("# The measured graph (generated by `dotnet run --project tools/Deps -- analyse`)");
        md.AppendLine();
        md.AppendLine(Summary(a));
        File.WriteAllText(Path.Combine(outDir, "steps.md"), StepsTable(a, json));
        var cyc = new StringBuilder();
        var cand = new StringBuilder();
        var fieldsMd = new StringBuilder();
        var pairsMd = new StringBuilder();
        foreach (var kind in new[] { "day", "month", "year" })
        {
            var g = new DayGraph(a, kind);
            var edges = g.Edges();
            var cycles = g.Cycles(edges);
            json[$"graph_{kind}"] = new
            {
                steps = g.Steps.Select(s => s.Name).ToList(),
                edges = edges.Select(e => new { from = g.Steps[e.From].Name, to = g.Steps[e.To].Name, lag = e.Lag, fields = e.Fields.Select(k => cat.Keys[k]).ToList() }).ToList(),
                cycles = cycles.Select(c => c.Select(i => g.Steps[i].Name).ToList()).ToList(),
            };
            md.AppendLine($"- **{kind}** ({g.Steps.Count} steps): {edges.Count} edges (one step writes a field another reads), of which " +
                          $"{edges.Count(e => !e.Lag)} forward (read after the write, the same day) and {edges.Count(e => e.Lag)} lags (read before the write: last period's value); " +
                          $"{cycles.Count} cycle(s) (strongly connected sets of steps) of sizes {string.Join(", ", cycles.Select(c => c.Count))}; " +
                          $"{edges.Sum(e => e.Fields.Count)} (edge, field) pairs.");
            pairsMd.AppendLine(Pairs(a, g, edges));
            cyc.AppendLine(CyclesMd(a, g, edges, cycles));
            var (fm, cm, counts) = FieldsAndCandidates(a, g);
            fieldsMd.AppendLine(fm);
            cand.AppendLine(cm);
            json[$"candidates_{kind}"] = counts;
        }
        md.AppendLine();
        md.AppendLine(SourcesSinks(a, json));
        File.WriteAllText(Path.Combine(outDir, "summary.md"), md.ToString());
        File.WriteAllText(Path.Combine(outDir, "pairs.md"), pairsMd.ToString());
        File.WriteAllText(Path.Combine(outDir, "cycles.md"), cyc.ToString());
        File.WriteAllText(Path.Combine(outDir, "fields.md"), fieldsMd.ToString());
        File.WriteAllText(Path.Combine(outDir, "candidates.md"), cand.ToString());
        File.WriteAllText(Path.Combine(outDir, "streams.md"), Streams(a, json));
        File.WriteAllText(Path.Combine(outDir, "systems.md"), BySystem(a, json));
        File.WriteAllText(Path.Combine(outDir, "coupling.md"), Coupling.Report(a, json));
        File.WriteAllText(Path.Combine(outDir, "caches.md"), Caches.Report(a, json));
        File.WriteAllText(Path.Combine(outDir, "conserved.md"), Conserved.Report(a, json));
        File.WriteAllText(Path.Combine(outDir, "limits.md"), Limits(a));
        {
            var kc = a.Fx.Cat;
            json["quantities"] = Enumerable.Range(0, kc.Keys.Count).Where(k => kc.Cats[k] is Cat.State or Cat.StateUnsaved && Quantity(kc, kc.Keys[k])).Select(k => kc.Keys[k]).ToList();
            json["owners"] = Enumerable.Range(0, kc.Keys.Count).Where(k => kc.Cats[k] is Cat.State or Cat.StateUnsaved && kc.Decls[k]?.ContainingType != null)
                .ToDictionary(k => kc.Keys[k], k => Coupling.SystemOf(SimSource.FileOf(kc.Decls[k]!.ContainingType!)));
        }
        File.WriteAllText(Path.Combine(outDir, "graph.json"), System.Text.Json.JsonSerializer.Serialize(json,
            new System.Text.Json.JsonSerializerOptions { WriteIndented = true, IncludeFields = true }));
    }

    static string Summary(Analysis a)
    {
        var fx = a.Fx;
        var cat = fx.Cat;
        int state = cat.Cats.Count(c => c == Cat.State), unsaved = cat.Cats.Count(c => c == Cat.StateUnsaved), engine = cat.Cats.Count(c => c == Cat.Engine);
        var sb = new StringBuilder();
        sb.AppendLine($"Sources: {a.Src.Trees.Length - 1} files of `sim/`. Methods analysed: {fx.Nodes.Count(n => !n.Pseudo)} (plus {fx.Nodes.Count(n => n.Pseudo)} step and type-switch bodies). " +
                      $"Fields: {state} saved state fields, {unsaved} unsaved fields of saved types, {engine} engine fields (caches, stamps, buffers), " +
                      $"{cat.Cats.Count(c => c == Cat.Static)} mutable statics, {cat.Cats.Count(c => c == Cat.Rng)} random streams (including the two pseudo-streams).");
        sb.AppendLine();
        sb.AppendLine($"Two views. **Full**: everything a step can reach. **Core**: the same with calls into the world's cascades cut " +
                      $"(a command executed, a death, a succession or deposition, a war begun, a peace, an annexation, an item of business: " +
                      $"{a.Core.Count} methods, each reaching at least {0.8 * a.CoreMax:F0} of the {a.CoreMax} saved fields the largest writes); the cut calls are listed as the step's triggers. " +
                      "Unless stated, tables are the core view, over saved and unsaved state fields, without the channels (event queue, chronicle, ledgers, statistics) and the random streams, which have their own tables.");
        sb.AppendLine();
        var sccs = Scc.Of(fx.Nodes.Count, i => fx.Nodes[i].Calls.Select(c => c.Callee)).Where(c => c.Count > 1).OrderByDescending(c => c.Count).ToList();
        sb.AppendLine($"Call graph: {fx.Nodes.Sum(n => n.Calls.Count)} call sites; {sccs.Count} recursive clusters, the largest {sccs[0].Count} methods in " +
                      $"{sccs[0].Select(i => fx.Nodes[i].File).Distinct().Count()} files ({string.Join(", ", sccs[0].Select(i => Path.GetFileNameWithoutExtension(fx.Nodes[i].File)).Distinct().OrderBy(x => x))}).");
        sb.AppendLine();
        return sb.ToString();
    }

    static string StepsTable(Analysis a, Dictionary<string, object> json)
    {
        var fx = a.Fx;
        var cat = fx.Cat;
        var sb = new StringBuilder();
        sb.AppendLine("# Steps: what each reads and writes");
        sb.AppendLine();
        sb.AppendLine("Counts of fields. *R/W saved*: saved state fields; *core* without the cascades, *full* with. *Caches*: engine fields read / set. " +
                      "*Streams*: random streams drawn from (G = the shared `GameState.Rng`, D = disease's own, M = musters', C = climate's, $ = money's, K = keyed on the spot). " +
                      "*Files*: other files whose methods the step reaches (core view).");
        sb.AppendLine();
        sb.AppendLine("| phase | step | where | condition | R core | W core | R full | W full | caches R/W | streams | triggers (cut cascades) | files |");
        sb.AppendLine("|---|---|---|---|---:|---:|---:|---:|---|---|---|---:|");
        var list = new List<object>();
        foreach (var s in a.Schedule("year").Concat(a.Events))
        {
            var n = s.Node;
            int C(Bits b, Cat c) => b.Items().Count(k => cat.Cats[k] == c);
            var streams = n.CWrites.Items().Where(k => cat.Cats[k] == Cat.Rng).Select(k => StreamCode(cat.Keys[k])).Distinct().OrderBy(x => x).ToList();
            var fullStreams = n.TWrites.Items().Where(k => cat.Cats[k] == Cat.Rng).Select(k => StreamCode(cat.Keys[k])).Distinct().OrderBy(x => x).ToList();
            var reach = CoreReach(a, n.Id);
            var files = reach.Select(i => Path.GetFileNameWithoutExtension(fx.Nodes[i].File)).Where(f => f != "Simulation").Distinct().OrderBy(x => x).ToList();
            var trig = n.Triggers.Select(t => fx.Nodes[t].Name.Replace("Simulation.", "")).Distinct().OrderBy(x => x).ToList();
            sb.AppendLine($"| {s.Phase} | {s.Name} | {s.Where.Replace("sim/", "")} | {s.Condition ?? ""} | {C(n.CReads, Cat.State)} | {C(n.CWrites, Cat.State)} | " +
                          $"{C(n.TReads, Cat.State)} | {C(n.TWrites, Cat.State)} | {C(n.CReads, Cat.Engine)}/{C(n.CWrites, Cat.Engine)} | {string.Join("", streams)}{(fullStreams.Count > streams.Count ? " (" + string.Join("", fullStreams.Except(streams)) + " in cascades)" : "")} | " +
                          $"{string.Join(", ", trig)} | {files.Count} |");
            list.Add(new
            {
                phase = s.Phase, name = s.Name, where = s.Where, condition = s.Condition, target = s.Target, comment = s.Comment,
                reads_core = n.CReads.Items().Where(k => cat.Cats[k] is Cat.State or Cat.StateUnsaved).Select(k => cat.Keys[k]).OrderBy(x => x).ToList(),
                writes_core = n.CWrites.Items().Where(k => cat.Cats[k] is Cat.State or Cat.StateUnsaved).Select(k => cat.Keys[k]).OrderBy(x => x).ToList(),
                reads_full = n.TReads.Items().Where(k => cat.Cats[k] is Cat.State or Cat.StateUnsaved).Select(k => cat.Keys[k]).OrderBy(x => x).ToList(),
                writes_full = n.TWrites.Items().Where(k => cat.Cats[k] is Cat.State or Cat.StateUnsaved).Select(k => cat.Keys[k]).OrderBy(x => x).ToList(),
                caches_read = n.CReads.Items().Where(k => cat.Cats[k] == Cat.Engine).Select(k => cat.Keys[k]).OrderBy(x => x).ToList(),
                caches_set = n.CWrites.Items().Where(k => cat.Cats[k] == Cat.Engine).Select(k => cat.Keys[k]).OrderBy(x => x).ToList(),
                statics_written = n.TWrites.Items().Where(k => cat.Cats[k] == Cat.Static).Select(k => cat.Keys[k]).ToList(),
                data_written = n.TWrites.Items().Where(k => cat.Cats[k] == Cat.Data).Select(k => cat.Keys[k]).ToList(),
                streams_core = n.CWrites.Items().Where(k => cat.Cats[k] == Cat.Rng).Select(k => cat.Keys[k]).ToList(),
                streams_full = n.TWrites.Items().Where(k => cat.Cats[k] == Cat.Rng).Select(k => cat.Keys[k]).ToList(),
                triggers = trig,
                files,
            });
        }
        json["steps"] = list;
        return sb.ToString();
    }

    static string StreamCode(string key) => key switch
    {
        "GameState.Rng" => "G",
        "DiseaseRandom.Stream" => "D",
        "MusterState.Rng" => "M",
        "ClimateState.Rng" => "C",
        "MoneyState.Rng" => "$",
        _ when key.StartsWith("(a stream made") => "K",
        _ when key.StartsWith("(a stream the") => "?",
        _ => key,
    };

    /// <summary>Nodes a step reaches without entering the cut cascades.</summary>
    public static HashSet<int> CoreReach(Analysis a, int from)
    {
        var seen = new HashSet<int> { from };
        var st = new Stack<int>();
        st.Push(from);
        while (st.Count > 0)
            foreach (var c in a.Fx.Nodes[st.Pop()].Calls)
                if (!a.Core.Contains(c.Callee) && seen.Add(c.Callee)) st.Push(c.Callee);
        return seen;
    }

    static string Pairs(Analysis a, DayGraph g, List<DayGraph.Edge> edges)
    {
        var cat = a.Fx.Cat;
        var sb = new StringBuilder();
        sb.AppendLine($"# Step pairs on {Article(g.Kind)}");
        sb.AppendLine();
        sb.AppendLine("For each step: the earlier steps whose writes it reads the same day (*after*), and the later steps whose writes it reads " +
                      "before they happen, so as last period's value (*lag*). Numbers are fields; up to four named.");
        sb.AppendLine();
        sb.AppendLine("| # | step | reads, the same day, what these wrote earlier | reads last period's value of what these write later (implicit lags) |");
        sb.AppendLine("|---:|---|---|---|");
        for (int j = 0; j < g.Steps.Count; j++)
        {
            string F(DayGraph.Edge e) => $"**{g.Steps[e.From].Name}** {e.Fields.Count} ({string.Join(", ", e.Fields.Take(4).Select(k => cat.Keys[k]))}{(e.Fields.Count > 4 ? ", …" : "")})";
            var fwd = edges.Where(e => e.To == j && !e.Lag).OrderBy(e => e.From).Select(F);
            var lag = edges.Where(e => e.To == j && e.Lag).OrderBy(e => e.From).Select(F);
            sb.AppendLine($"| {j} | {g.Steps[j].Name} | {string.Join("; ", fwd)} | {string.Join("; ", lag)} |");
        }
        return sb.ToString();
    }

    static string Article(string kind) => kind switch { "day" => "an ordinary day", "month" => "the first day of a month", _ => "the first day of a year" };

    static string CyclesMd(Analysis a, DayGraph g, List<DayGraph.Edge> edges, List<List<int>> cycles)
    {
        var cat = a.Fx.Cat;
        var sb = new StringBuilder();
        sb.AppendLine($"# Cycles on {Article(g.Kind)}");
        sb.AppendLine();
        if (cycles.Count == 0) { sb.AppendLine("None."); return sb.ToString(); }
        foreach (var c in cycles)
        {
            var set = c.ToHashSet();
            var inner = edges.Where(e => set.Contains(e.From) && set.Contains(e.To)).ToList();
            var back = inner.Where(e => e.Lag).ToList();
            sb.AppendLine($"A strongly connected set of {c.Count} steps: {string.Join(", ", c.Select(i => g.Steps[i].Name))}.");
            sb.AppendLine();
            sb.AppendLine($"{inner.Count} edges inside it; the present order cuts it at {back.Count} of them (a later step writes what an earlier one read: the earlier one used last period's value), " +
                          $"carrying {back.Sum(e => e.Fields.Count)} (edge, field) pairs over {back.SelectMany(e => e.Fields).Distinct().Count()} distinct fields.");
            sb.AppendLine();
            sb.AppendLine("| writer (later) | reader (earlier) | fields read before they are written |");
            sb.AppendLine("|---|---|---|");
            foreach (var e in back.OrderBy(e => e.To).ThenBy(e => e.From))
                sb.AppendLine($"| {g.Steps[e.From].Name} | {g.Steps[e.To].Name} | {e.Fields.Count}: {string.Join(", ", e.Fields.Take(12).Select(k => cat.Keys[k]))}{(e.Fields.Count > 12 ? ", …" : "")} |");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    static (string Fields, string Candidates, object Counts) FieldsAndCandidates(Analysis a, DayGraph g)
    {
        var fields = g.Fields();
        var sb = new StringBuilder();
        var cb = new StringBuilder();
        sb.AppendLine($"# Fields on {Article(g.Kind)}: who touches each, in order");
        sb.AppendLine();
        sb.AppendLine("R read, W written, RW both; steps in the order they run. Only fields touched by two steps or more.");
        sb.AppendLine();
        sb.AppendLine("| field | steps in order | writers | pattern |");
        sb.AppendLine("|---|---|---:|---|");
        int clean = 0, lagOnly = 0, multi = 0, half = 0;
        var halfList = new List<(string F, int Reader, List<int> Before, List<int> After)>();
        var multiList = new List<(string F, List<int> W)>();
        var lagList = new List<(string F, int Reader, List<int> Writers)>();
        foreach (var (f, l) in fields)
        {
            if (l.Count < 2) continue;
            var writers = l.Where(x => x.Write).Select(x => x.Step).ToList();
            string pattern;
            if (writers.Count == 0) pattern = "read only (written elsewhere: an event, a command, the start)";
            else if (writers.Count == 1)
            {
                var early = l.Where(x => x.Read && !x.Write && x.Step < writers[0]).Select(x => x.Step).ToList();
                if (early.Count == 0) { pattern = "one writer, read after it"; clean++; }
                else
                {
                    pattern = $"one writer; {early.Count} read it before (last period's)"; lagOnly++;
                    foreach (int r in early) lagList.Add((f, r, writers));
                }
            }
            else
            {
                multi++;
                multiList.Add((f, writers));
                var halfReaders = l.Where(x => x.Read && writers.Any(w => w < x.Step) && writers.Any(w => w > x.Step)).Select(x => x.Step).ToList();
                pattern = $"{writers.Count} writers" + (halfReaders.Count > 0 ? $"; {halfReaders.Count} read between them (half-updated)" : "");
                if (halfReaders.Count > 0) half++;
                foreach (int r in halfReaders) halfList.Add((f, r, writers.Where(w => w < r).ToList(), writers.Where(w => w > r).ToList()));
            }
            sb.AppendLine($"| {f} | {string.Join(" ", l.Select(x => $"{g.Steps[x.Step].Name}:{(x.Read ? "R" : "")}{(x.Write ? "W" : "")}"))} | {writers.Count} | {pattern} |");
        }
        cb.AppendLine($"# Candidate accidents on {Article(g.Kind)}");
        cb.AppendLine();
        cb.AppendLine($"Fields touched by two steps or more: {fields.Count(x => x.Value.Count >= 2)}. One writer read only after it: {clean}. " +
                      $"One writer read before it by someone (an implicit lag): {lagOnly}. Several writers: {multi}, of which {half} are read between two of their writers (half-updated).");
        cb.AppendLine();
        cb.AppendLine("These are candidates from a static over-approximation (a path that exists, not one that is taken every day); each needs reading. Sites are the first direct access the analyser finds on a shortest call chain.");
        cb.AppendLine();
        var cat = a.Fx.Cat;
        string Names(IEnumerable<int> ix) => string.Join(", ", ix.Distinct().OrderBy(i => i).Select(i => g.Steps[i].Name));
        cb.AppendLine("## Read between two writers (half-updated), one row a field");
        cb.AppendLine();
        cb.AppendLine("Each row: the steps that write the field, in order, and the steps that read it between the first and the last of them. " +
                      "*Quantity*: a number (not an id, a flag or a list). Sorted: quantities first, then by the number of readers between.");
        cb.AppendLine();
        cb.AppendLine("| field | quantity | writers, in order | read between by | the first such read |");
        cb.AppendLine("|---|---|---|---|---|");
        var halfGroups = halfList.GroupBy(x => x.F).OrderByDescending(gr => Quantity(cat, gr.Key)).ThenByDescending(gr => gr.Count()).ThenBy(gr => gr.Key).ToList();
        foreach (var grp in halfGroups.Take(Cap))
        {
            var first = grp.First();
            var writers = grp.SelectMany(x => x.Before.Concat(x.After)).Distinct().OrderBy(i => i);
            cb.AppendLine($"| {grp.Key} | {(Quantity(cat, grp.Key) ? "yes" : "")} | {Names(writers)} | {Names(grp.Select(x => x.Reader))} | {g.Steps[first.Reader].Name}: {Site(a, g.Steps[first.Reader], cat.Find(grp.Key), false)} |");
        }
        cb.AppendLine();
        if (halfGroups.Count > Cap) cb.AppendLine($"\n{halfGroups.Count - Cap} more fields: `graph.json`, `candidates_{g.Kind}.half_list`.");
        cb.AppendLine();
        cb.AppendLine("## Several steps write the same field in one tick");
        cb.AppendLine();
        cb.AppendLine("| field | quantity | writers, in order | first two writes |");
        cb.AppendLine("|---|---|---|---|");
        foreach (var (f, w) in multiList.OrderByDescending(x => Quantity(cat, x.F)).ThenByDescending(x => x.W.Count).ThenBy(x => x.F).Take(Cap))
            cb.AppendLine($"| {f} | {(Quantity(cat, f) ? "yes" : "")} | {Names(w)} | {string.Join("; ", w.Take(2).Select(i => g.Steps[i].Name + ": " + Site(a, g.Steps[i], cat.Find(f), true)))} |");
        cb.AppendLine();
        if (multiList.Count > Cap) cb.AppendLine($"\n{multiList.Count - Cap} more fields: `graph.json`, `candidates_{g.Kind}.multi_list`.");
        cb.AppendLine();
        cb.AppendLine("## Read before its only writer (implicit lag), one row a field");
        cb.AppendLine();
        cb.AppendLine("*Said?*: whether a comment within three lines of the first early read speaks of the previous period " +
                      "(last, previous, yesterday, before, lag, stale, old, month's, year's). A blank is a lag nobody wrote down, or one the words missed.");
        cb.AppendLine();
        cb.AppendLine("| field | quantity | read early by | writer (later) | the first early read | said? |");
        cb.AppendLine("|---|---|---|---|---|---|");
        var lagGroups = lagList.GroupBy(x => x.F).OrderByDescending(gr => Quantity(cat, gr.Key)).ThenByDescending(gr => gr.Count()).ThenBy(gr => gr.Key).ToList();
        foreach (var grp in lagGroups.Take(Cap))
        {
            var first = grp.First();
            var w = a.Fx.Witness(g.Steps[first.Reader].Node.Id, cat.Find(grp.Key), false, a.Core);
            string said = w != null && Said(w.Value.Site) ? "yes" : "";
            cb.AppendLine($"| {grp.Key} | {(Quantity(cat, grp.Key) ? "yes" : "")} | {Names(grp.Select(x => x.Reader))} | {g.Steps[first.Writers[0]].Name} | {Site(a, g.Steps[first.Reader], cat.Find(grp.Key), false)} | {said} |");
        }
        if (lagGroups.Count > Cap) cb.AppendLine($"\n{lagGroups.Count - Cap} more fields: `graph.json`, `candidates_{g.Kind}.lag_list`.");
        var counts = new
        {
            fields = fields.Count(x => x.Value.Count >= 2), clean, lag = lagOnly, multi, half,
            half_list = halfList.Select(x => new { field = x.F, reader = g.Steps[x.Reader].Name, before = x.Before.Select(i => g.Steps[i].Name), after = x.After.Select(i => g.Steps[i].Name) }).ToList(),
            multi_list = multiList.Select(x => new { field = x.F, writers = x.W.Select(i => g.Steps[i].Name) }).ToList(),
            lag_list = lagList.Select(x => new { field = x.F, reader = g.Steps[x.Reader].Name, writer = g.Steps[x.Writers[0]].Name }).ToList(),
        };
        return (sb.ToString(), cb.ToString(), counts);
    }

    static string SourcesSinks(Analysis a, Dictionary<string, object> json)
    {
        var cat = a.Fx.Cat;
        var steps = a.Schedule("year").Concat(a.Events).ToList();
        var R = steps.Select(s => s.Node.CReads.Items().Where(k => DayGraph.Data(cat, k)).ToHashSet()).ToList();
        var W = steps.Select(s => s.Node.CWrites.Items().Where(k => DayGraph.Data(cat, k)).ToHashSet()).ToList();
        int day = cat.Find("GameState.Day");
        var sb = new StringBuilder();
        sb.AppendLine("## Sources and sinks (all steps and event handlers, core view)");
        sb.AppendLine();
        sb.AppendLine("| step | fields it reads that another step writes (the calendar's day excepted) | fields it writes that another step reads |");
        sb.AppendLine("|---|---:|---:|");
        var rows = new List<object>();
        for (int i = 0; i < steps.Count; i++)
        {
            var others = Enumerable.Range(0, steps.Count).Where(j => j != i).ToList();
            int inn = R[i].Count(k => k != day && others.Any(j => W[j].Contains(k)));
            int outn = W[i].Count(k => others.Any(j => R[j].Contains(k)));
            sb.AppendLine($"| {steps[i].Phase} {steps[i].Name} | {inn} | {outn} |");
            rows.Add(new { step = steps[i].Name, phase = steps[i].Phase, inputs = inn, outputs = outn });
        }
        json["sources_sinks"] = rows;
        return sb.ToString();
    }

    static string Streams(Analysis a, Dictionary<string, object> json)
    {
        var cat = a.Fx.Cat;
        var sb = new StringBuilder();
        sb.AppendLine("# Random streams: who draws, in what order");
        sb.AppendLine();
        sb.AppendLine("Every draw from a shared sequential stream depends on every earlier draw: the order below is a hidden dependency of every step on every earlier drawer. Core view; *(cascade)* where the draw is only inside a cut cascade.");
        sb.AppendLine();
        var steps = a.Schedule("year").Concat(a.Events).ToList();
        var streams = cat.Keys.Select((k, i) => (k, i)).Where(x => cat.Cats[x.i] == Cat.Rng).ToList();
        sb.AppendLine("| stream | steps that draw, in order (first of a year, then the event handlers) |");
        sb.AppendLine("|---|---|");
        var j = new Dictionary<string, object>();
        foreach (var (k, i) in streams)
        {
            var core = steps.Where(s => s.Node.CWrites.Get(i)).Select(s => s.Name).ToList();
            var full = steps.Where(s => s.Node.TWrites.Get(i) && !s.Node.CWrites.Get(i)).Select(s => s.Name + " (cascade)").ToList();
            if (core.Count + full.Count == 0) continue;
            sb.AppendLine($"| {k} | {string.Join(", ", core.Concat(full))} |");
            j[k] = new { core, cascade = full };
        }
        json["streams"] = j;
        // Sites of draws from the shared stream, by file.
        int shared = cat.Find("GameState.Rng");
        var sites = a.Fx.Nodes.Where(n => !n.Pseudo && n.Writes.Contains(shared)).GroupBy(n => Path.GetFileName(n.File)).OrderByDescending(gr => gr.Count()).ToList();
        sb.AppendLine();
        sb.AppendLine($"Methods that draw from the shared stream directly: {sites.Sum(s => s.Count())}, in {sites.Count} files: " +
                      string.Join(", ", sites.Select(s => $"{s.Key} {s.Count()}")) + ".");
        int local = cat.Find("(a stream made on the spot: new Rng(key))");
        var keyed = a.Fx.Nodes.Where(n => !n.Pseudo && n.Writes.Contains(local)).Select(n => n.Name).ToList();
        sb.AppendLine();
        sb.AppendLine($"Methods drawing from a stream made on the spot from a key (counter-based, order-free): {keyed.Count}: {string.Join(", ", keyed)}.");
        return sb.ToString();
    }

    /// <summary>Each step's reads and writes by the system that owns the state (its sim/State file), core view.</summary>
    static string BySystem(Analysis a, Dictionary<string, object> json)
    {
        var cat = a.Fx.Cat;
        string Owner(int k) => cat.Decls[k]?.ContainingType is { } t ? Coupling.SystemOf(SimSource.FileOf(t)) : "?";
        var steps = a.Schedule("year").Concat(a.Events).ToList();
        var sb = new StringBuilder();
        sb.AppendLine("# What each step touches, by the system that owns the state");
        sb.AppendLine();
        sb.AppendLine("Core view (cascades cut), saved fields without the channels. *Own*: the system the step's entry method belongs to. " +
                      "*(shared)*: the types of `GameState.cs` (provinces, countries, armies, wars, pops) that no system owns. Numbers are fields.");
        sb.AppendLine();
        sb.AppendLine("| step | own system | writes: own / shared / others (systems) | reads: own / shared / others (systems) |");
        sb.AppendLine("|---|---|---|---|");
        var rows = new List<object>();
        foreach (var s in steps)
        {
            // the entry: the first callee of the step's body
            var entry = s.Node.Calls.Select(c => a.Fx.Nodes[c.Callee]).FirstOrDefault(n => !n.Name.EndsWith(".Run") && !n.Name.EndsWith("RunTimed"));
            string own = entry != null ? Coupling.SystemOf(entry.File) : "Core";
            var w = s.Node.CWrites.Items().Where(k => DayGraph.Data(cat, k)).GroupBy(Owner).ToDictionary(g => g.Key, g => g.Count());
            var r = s.Node.CReads.Items().Where(k => DayGraph.Data(cat, k)).GroupBy(Owner).ToDictionary(g => g.Key, g => g.Count());
            string Fmt(Dictionary<string, int> d)
            {
                int o = d.TryGetValue(own, out var x) ? x : 0, sh = d.TryGetValue("(shared)", out var y) ? y : 0;
                var others = d.Where(kv => kv.Key != own && kv.Key != "(shared)").OrderByDescending(kv => kv.Value).ToList();
                return $"{o} / {sh} / {others.Sum(kv => kv.Value)} ({string.Join(", ", others.Select(kv => $"{kv.Key} {kv.Value}"))})";
            }
            sb.AppendLine($"| {s.Phase} {s.Name} | {own} | {Fmt(w)} | {Fmt(r)} |");
            rows.Add(new { step = s.Name, phase = s.Phase, own, writes = w, reads = r });
        }
        json["by_system"] = rows;
        return sb.ToString();
    }

    static string Limits(Analysis a)
    {
        var fx = a.Fx;
        var sb = new StringBuilder();
        sb.AppendLine("# Where the analyser over- or under-approximates");
        sb.AppendLine();
        var dels = fx.Nodes.Where(n => n.DelegateInvokes.Count > 0).ToList();
        sb.AppendLine($"Delegate invocations not resolved (their callees' effects are missed unless the delegate was made from a method group or lambda inside the same step): {dels.Sum(n => n.DelegateInvokes.Count)} in {dels.Count} methods:");
        sb.AppendLine();
        foreach (var n in dels) sb.AppendLine($"- {n.Name}: {string.Join(", ", n.DelegateInvokes.Select(SimSource.LineOf))}");
        sb.AppendLine();
        var unknown = fx.Cat.Find("(a stream the analyser cannot name)");
        var un = fx.Nodes.Where(n => n.Writes.Contains(unknown)).ToList();
        sb.AppendLine($"Draws from a stream the analyser cannot name (a lambda's parameter, a stream stored in an engine field): {un.Count}: {string.Join(", ", un.Select(n => $"{n.Name} ({SimSource.LineOf(n.WriteSite[unknown])})"))}");
        return sb.ToString();
    }
}
