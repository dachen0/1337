using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Sim.Scheduling;

namespace Deps;

/// <summary>
/// The declared access of the schedule (sim/ScheduleAccess.cs): every step's and handler's reads, writes, cascades,
/// random streams and lags at the grain of a module, and the module of each field of the shared tables. Read from the
/// source; written by <c>deps declare</c> from the measurement, keeping the owners and, on each lag, the word and the
/// note written by hand.
/// </summary>
public static class Declarations
{
    public const string RelPath = "sim/ScheduleAccess.cs";
    /// <summary>The word of a lag nobody has read (listed in <c>Unread</c>, not as a <c>Lag</c>).</summary>
    public const string Unread = "Unread";
    /// <summary>
    /// The word <c>deps declare</c> gives, at each run, a lag of the module and not of a field: the reader reads none of
    /// the module's fields that a later step writes (listed in <c>NoField</c>). Not kept: measured again each time.
    /// </summary>
    public const string NoField = "NoField";

    public sealed class Entry
    {
        public required string Id;
        public List<string> Reads = new(), Writes = new(), Triggers = new(), Streams = new();
        public List<(string Module, string Word, string Note)> Lags = new();
    }

    static (IFieldSymbol Field, IOperation Init)? Field(SimSource src, string name)
    {
        var type = src.Compilation.GetTypeByMetadataName("Sim.Declared");
        var field = type?.GetMembers(name).OfType<IFieldSymbol>().FirstOrDefault();
        if (field == null) return null;
        var vd = (VariableDeclaratorSyntax)field.DeclaringSyntaxReferences[0].GetSyntax();
        var init = (IFieldInitializerOperation)src.Model(vd.SyntaxTree).GetOperation(vd.Initializer!)!;
        var v = init.Value;
        while (v is IConversionOperation c) v = c.Operand; // a target-typed new()
        return (field, v);
    }

    /// <summary>The declared module of each field of the shared tables (<c>Declared.Owners</c>).</summary>
    public static Dictionary<string, string> ReadOwners(SimSource src)
    {
        var res = new Dictionary<string, string>(StringComparer.Ordinal);
        if (Field(src, "Owners") is not { Init: IObjectCreationOperation { Initializer: { } init } }) return res;
        foreach (var op in init.Initializers)
            if (op is ISimpleAssignmentOperation { Target: IPropertyReferenceOperation { Arguments: [var key] }, Value: var v }
                && key.Value.ConstantValue is { HasValue: true, Value: string k } && v.ConstantValue is { HasValue: true, Value: string m })
                res[k] = m;
        return res;
    }

    /// <summary>The declarations as written (<c>Declared.Steps</c>), by id.</summary>
    public static Dictionary<string, Entry> ReadEntries(SimSource src)
    {
        var res = new Dictionary<string, Entry>();
        if (Field(src, "Steps") is not { Init: IArrayCreationOperation { Initializer: { } arr } }) return res;
        foreach (var el in arr.ElementValues)
        {
            var v = el;
            while (v is IConversionOperation c) v = c.Operand;
            if (v is not IObjectCreationOperation oc) continue;
            string id = Str(Arg(oc, "Step"));
            var e = new Entry
            {
                Id = id, Reads = Words(Str(Arg(oc, "Reads"))), Writes = Words(Str(Arg(oc, "Writes"))),
                Triggers = Words(Str(Arg(oc, "Triggers"))),
            };
            if (Arg(oc, "Streams") is IArrayCreationOperation { Initializer: { } st })
                e.Streams = st.ElementValues.Select(Str).ToList();
            foreach (var m in Words(Str(Arg(oc, "Unread")))) e.Lags.Add((m, Unread, ""));
            foreach (var m in Words(Str(Arg(oc, "NoField")))) e.Lags.Add((m, NoField, ""));
            if (Arg(oc, "Lags") is IArrayCreationOperation { Initializer: { } lags })
                foreach (var l in lags.ElementValues)
                {
                    var lv = l;
                    while (lv is IConversionOperation c) lv = c.Operand;
                    if (lv is not IObjectCreationOperation lo) continue;
                    string word = Arg(lo, "Word") is IFieldReferenceOperation f ? f.Field.Name : "?";
                    e.Lags.Add((Str(Arg(lo, "Module")), word, Str(Arg(lo, "Note"))));
                }
            res[id] = e;
        }
        return res;
    }

    static IOperation? Arg(IObjectCreationOperation oc, string param)
    {
        var a = oc.Arguments.FirstOrDefault(x => x.Parameter?.Name == param);
        if (a == null || a.ArgumentKind == ArgumentKind.DefaultValue) return null;
        var v = a.Value;
        while (v is IConversionOperation c && c.IsImplicit) v = c.Operand;
        return v;
    }

    static string Str(IOperation? op) => op?.ConstantValue is { HasValue: true, Value: string s } ? s : "";
    static List<string> Words(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

    /// <summary>
    /// For the shared tables' fields not yet declared: the one system whose methods write the field (directly, reached
    /// from a step or a handler, lazy initialisers left out), where there is one. A field written by several stays with
    /// its table (Province, Country, Army...) until someone decides.
    /// </summary>
    static Dictionary<string, string> ProposeOwners(Analysis a)
    {
        var cat = a.Fx.Cat;
        var reach = new HashSet<int>();
        foreach (var s in a.Schedule("year").Concat(a.Events)) reach.UnionWith(a.Fx.Reach(s.Node.Id));
        var writers = new Dictionary<int, HashSet<string>>();
        foreach (int i in reach)
        {
            var n = a.Fx.Nodes[i];
            if (n.Pseudo || a.Init.Contains(i)) continue;
            foreach (int k in n.Writes.Concat(n.ResolvedWriteSite.Keys))
            {
                if (!DayGraph.Data(cat, k)) continue;
                if (!writers.TryGetValue(k, out var set)) writers[k] = set = new();
                set.Add(Coupling.SystemOf(n.File));
            }
        }
        var res = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (k, w) in writers)
            if (w.Count == 1 && cat.Decls[k]?.ContainingType is { } t && Coupling.SystemOf(SimSource.FileOf(t)) == "(shared)")
                res[cat.Keys[k]] = w.First();
        return res;
    }

    /// <summary>deps declare [--owners]: rewrites sim/ScheduleAccess.cs from the measurement, keeping what is written by hand.</summary>
    public static int Run(Analysis a, string[] args)
    {
        string path = Path.Combine(a.Src.Root, RelPath);
        var owners = new SortedDictionary<string, string>(a.Owners, StringComparer.Ordinal);
        if (args.Contains("--owners"))
        {
            foreach (var (k, m) in ProposeOwners(a))
                if (owners.TryAdd(k, m)) Console.WriteLine($"owner: {k} = {m}");
            a.Owners = new Dictionary<string, string>(owners);
        }
        var measured = Lock.Measure(a);
        var old = ReadEntries(a.Src);
        var stepIds = a.Schedule("year").Where(s => s.Name != "calendar").Select(s => $"{s.Phase}:{s.Name}").ToList();
        var handlerIds = a.Events.Select(s => $"event:{s.Name}").ToList();
        var entries = new Dictionary<string, Entry>();
        foreach (var id in stepIds.Concat(handlerIds))
        {
            var m = measured.Steps[id];
            entries[id] = new Entry { Id = id, Reads = m.Reads, Writes = m.Writes, Triggers = m.Triggers, Streams = m.Streams };
        }
        // The events step declares only what none of its handlers does: its access is its own and theirs.
        string? events = stepIds.FirstOrDefault(id => id.EndsWith(":" + Plan.EventsStep));
        if (events != null)
        {
            var e = entries[events];
            var hs = handlerIds.Select(h => entries[h]).ToList();
            e.Reads = e.Reads.Except(hs.SelectMany(h => h.Reads)).ToList();
            e.Writes = e.Writes.Except(hs.SelectMany(h => h.Writes)).ToList();
            e.Triggers = e.Triggers.Except(hs.SelectMany(h => h.Triggers)).ToList();
            e.Streams = e.Streams.Except(hs.SelectMany(h => h.Streams)).ToList();
        }
        var access = entries.ToDictionary(x => x.Key, x => new Access(x.Key, string.Join(" ", x.Value.Reads), string.Join(" ", x.Value.Writes)));
        var required = Plan.RequiredLags(stepIds, handlerIds, access);
        var rs = new Lags.Readers(a);
        int kept = 0, added = 0;
        foreach (var (id, e) in entries)
        {
            var was = old.TryGetValue(id, out var o) ? o.Lags.ToDictionary(l => l.Module) : new();
            foreach (var (m, writers) in required[id])
            {
                bool existed = was.TryGetValue(m, out var l);
                if (existed && l.Word != Unread && l.Word != NoField) { e.Lags.Add(l); kept++; continue; }
                // Not worded by hand: a lag of the module only is worded NoField, measured again each time.
                bool noField = rs.ById.TryGetValue(id, out var r) && Lags.Fields(a, rs, r, m, writers).Count == 0;
                e.Lags.Add((m, noField ? NoField : Unread, ""));
                if (old.Count > 0 && !existed && !noField)
                {
                    added++;
                    Console.WriteLine($"new lag: {id} reads {m}, written later by {string.Join(", ", writers)}");
                }
            }
            foreach (var (m, l) in was.Where(x => !required[id].ContainsKey(x.Key)))
                Console.WriteLine($"lag gone: {id} on {m}{(l.Word != Unread && l.Word != NoField ? $" (was {l.Word}: {l.Note})" : "")}");
        }
        foreach (var id in old.Keys.Where(id => !entries.ContainsKey(id))) Console.WriteLine($"step gone: {id}");
        File.WriteAllText(path, Render(owners, stepIds.Concat(handlerIds).Select(id => entries[id]).ToList()));
        int lags = entries.Values.Sum(e => e.Lags.Count);
        var words = entries.Values.SelectMany(e => e.Lags).GroupBy(l => l.Word).OrderBy(g => g.Key).Select(g => $"{g.Count()} {g.Key.ToLowerInvariant()}");
        Console.WriteLine($"written {path}: {entries.Count} steps and handlers, {owners.Count} owners, {lags} lags ({string.Join(", ", words)}); " +
                          $"{kept} words kept, {added} new lags");
        return 0;
    }

    /// <summary>
    /// deps word &lt;step&gt; &lt;module[,module...]&gt; meant|unknown|suspect|unread ["&lt;note&gt;"]: gives the lags of a step or a
    /// handler (month:markets, markets, event:TieDue, TieDue) on those modules a word and a note, in sim/ScheduleAccess.cs,
    /// keeping everything else as it is. "unread" takes a word back. deps word --file f: many, a line each (step, modules,
    /// word, note; tab-separated; # starts a comment). Reads the file without the analysis: seconds.
    /// </summary>
    public static int Word(string root, string[] args)
    {
        // One word from the command line, or many from a file: a line each, step, modules, word and note, tab-separated.
        var words = new List<string[]>();
        if (Program.Opt(args, "--file") is { } file)
            words.AddRange(File.ReadAllLines(file).Where(l => l.Trim().Length > 0 && !l.StartsWith('#')).Select(l => l.Split('\t')));
        else words.Add(args.Skip(1).ToArray());
        var src = new SimSource(root);
        var entries = ReadEntries(src);
        foreach (var pos in words)
        {
            if (pos.Length < 3)
            {
                Console.Error.WriteLine("usage: deps word <step> <module[,module...]> meant|unknown|suspect|unread [\"<fields: why>\"], or deps word --file <tsv>");
                return 2;
            }
            string who = pos[0], word = pos[2].ToLowerInvariant(), note = pos.Length > 3 ? pos[3] : "";
            string? w = word switch { "meant" => "Meant", "unknown" => "Unknown", "suspect" => "Suspect", "unread" => Unread, _ => null };
            if (w == null) { Console.Error.WriteLine($"the word is meant, unknown, suspect or unread, not {pos[2]}"); return 2; }
            if (w != Unread && note.Trim().Length == 0) { Console.Error.WriteLine($"{who}: a word needs a note: the fields, and why"); return 2; }
            var ids = entries.Keys.Where(id => id == who || id.EndsWith(":" + who)).ToList();
            if (ids.Count != 1)
            {
                Console.Error.WriteLine(ids.Count == 0 ? $"no step or handler {who}" : $"{who} is ambiguous: {string.Join(", ", ids)}");
                return 2;
            }
            var e = entries[ids[0]];
            foreach (var m in pos[1].Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                int i = e.Lags.FindIndex(l => l.Module == m);
                if (i < 0)
                {
                    Console.Error.WriteLine($"{ids[0]} has no lag on {m}; its lags: {string.Join(", ", e.Lags.Select(l => $"{l.Module} ({l.Word})"))}");
                    return 1;
                }
                var was = e.Lags[i];
                e.Lags[i] = (m, w, w == Unread ? "" : note);
                Console.WriteLine($"{ids[0]} on {m}: {w}{(was.Word != Unread ? $" (was {was.Word}{(was.Note.Length > 0 ? $": {was.Note}" : "")})" : "")}");
            }
        }
        string path = Path.Combine(root, RelPath);
        File.WriteAllText(path, Render(new SortedDictionary<string, string>(ReadOwners(src), StringComparer.Ordinal), entries.Values.ToList()));
        return 0;
    }

    static string Q(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    /// <summary>A list of names as a string literal, broken into lines of about 100 characters joined by +.</summary>
    static string Names(List<string> names, string indent)
    {
        var lines = new List<string>();
        var cur = new StringBuilder();
        foreach (var n in names)
        {
            if (cur.Length > 0 && cur.Length + n.Length + 1 > 96) { lines.Add(cur.ToString() + " "); cur.Clear(); }
            if (cur.Length > 0) cur.Append(' ');
            cur.Append(n);
        }
        lines.Add(cur.ToString());
        return string.Join("\n" + indent + "+ ", lines.Select(Q));
    }

    static string Render(SortedDictionary<string, string> owners, List<Entry> entries)
    {
        var sb = new StringBuilder();
        sb.AppendLine("""
            // The declared access of every step and handler of the schedule (sim/Schedule.cs) at the grain of a module: the
            // system whose state it is (docs/design/architecture.md, C.1 and C.2). Written by `deps declare` (tools/Deps) from
            // the access the analyser measures; it keeps the owners below and, on each lag, the word and the note, which are
            // written by hand. The start-up checks (Scheduling/Plan.cs) hold it against the order of the schedule;
            // ScheduleTests holds it against the measured access in docs/design/architecture_graph/access.json.
            //
            // Reads, Writes: modules, space-separated. A field listed in Owners below counts as that module's; any other as
            // the system of the file its type is declared in, or for the shared tables of GameState.cs as its table's
            // (Province, Country, Army, PopGroup, War, Game...). Triggers: the cascades the step can
            // start (a command, a death, a war, a peace...), whose own access is left out: until they are deferred (C.3) they
            // reach nearly everything. Streams: the random streams it draws from.
            //
            // Lags: the modules the step reads that a later step of the same tick writes, so that it sees last period's value
            // for that part (or a value a later step will change). Unread lists those nobody has looked at yet; NoField those
            // where the step reads none of the module's fields that a later step writes (a lag of the module, not of a field:
            // measured again by each `deps declare`). A lag read carries a word: Meant (the previous period's value is what the
            // reader wants, or the value is held for its period: a level, an average, a count, a figure set once a month or a
            // year), Unknown (the order decides and nothing says which period was wanted: a question for the module's owner),
            // Suspect (the reader seems to want this period's value).
            //
            // Written by hand, and kept by `deps declare`: the Owners lines, and each Lag line (module, word, note). Everything
            // else is measured and rewritten. To word a lag: `deps lags --unread --module <reader's module>` lists the reader's
            // lags with their fields and lines, and `deps word <step> <module> meant|unknown|suspect "<fields: why>"` moves it
            // from Unread to a Lag line (or edit by hand: delete the module from Unread, add `new("<module>", Meant, "<note>"),`
            // to the step's Lags, creating `Lags: new Lag[] { ... }` after the other arguments if it has none).
            using Sim.Scheduling;
            using static Sim.Scheduling.Verdict;

            namespace Sim;

            public static class Declared
            {
                /// <summary>
                /// The module of a field where it is not the system of its type's file: each field of the shared tables that one
                /// module writes (<c>deps declare --owners</c> proposes the one system whose code writes it), and the parts of a
                /// module's state declared apart, written by hand (the climate's records: ClimateRecords). A field of a shared
                /// table not listed counts as its table's.
                /// </summary>
                public static readonly Dictionary<string, string> Owners = new()
                {
            """);
        foreach (var (k, m) in owners) sb.AppendLine($"        [{Q(k)}] = {Q(m)},");
        sb.AppendLine("""
                };

                /// <summary>Every step (in the schedule's order) and every handler, with its access at the grain of a module.</summary>
                public static readonly Access[] Steps =
                {
            """);
        const string ind = "            ";
        foreach (var e in entries)
        {
            sb.Append($"        new({Q(e.Id)}");
            if (e.Reads.Count > 0) sb.Append($",\n{ind}Reads: {Names(e.Reads, ind)}");
            if (e.Writes.Count > 0) sb.Append($",\n{ind}Writes: {Names(e.Writes, ind)}");
            if (e.Triggers.Count > 0) sb.Append($",\n{ind}Triggers: {Names(e.Triggers, ind)}");
            if (e.Streams.Count > 0) sb.Append($",\n{ind}Streams: new[] {{ {string.Join(", ", e.Streams.Select(Q))} }}");
            var unread = e.Lags.Where(l => l.Word == Unread).Select(l => l.Module).OrderBy(m => m, StringComparer.Ordinal).ToList();
            if (unread.Count > 0) sb.Append($",\n{ind}Unread: {Names(unread, ind)}");
            var noField = e.Lags.Where(l => l.Word == NoField).Select(l => l.Module).OrderBy(m => m, StringComparer.Ordinal).ToList();
            if (noField.Count > 0) sb.Append($",\n{ind}NoField: {Names(noField, ind)}");
            var read = e.Lags.Where(l => l.Word != Unread && l.Word != NoField).OrderBy(l => l.Module, StringComparer.Ordinal).ToList();
            if (read.Count > 0)
            {
                sb.Append($",\n{ind}Lags: new Lag[]\n{ind}{{\n");
                foreach (var (m, w, note) in read) sb.Append($"{ind}    new({Q(m)}, {w}, {Q(note)}),\n");
                sb.Append($"{ind}}}");
            }
            sb.AppendLine("),");
        }
        sb.AppendLine("""
                };
            }
            """);
        return sb.ToString();
    }
}
