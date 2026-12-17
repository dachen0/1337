using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;

namespace Deps;

/// <summary>Hand-kept caches and stamps: what each is derived from, what invalidates it, and writes of its inputs that touch neither.</summary>
public static class Caches
{
    static readonly Regex StampName = new("(Version|Stamp|Dirty|Seen|Day|Key|Epoch|Signature|Ready|Pass|Count|Set|Valid|Built|Year|Month|Tick|Serial|Ver|N)$", RegexOptions.IgnoreCase);

    static bool Scalar(ITypeSymbol? t) => t != null && (t.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Boolean
        or SpecialType.System_UInt64 or SpecialType.System_Double or SpecialType.System_UInt32 || t.TypeKind == TypeKind.Enum);

    public static string Report(Analysis a, Dictionary<string, object> json)
    {
        var fx = a.Fx;
        var cat = fx.Cat;
        var nodes = fx.Nodes.Where(n => !n.Pseudo).ToList();
        var writersOf = new Dictionary<int, List<MethodNode>>();
        var readersOf = new Dictionary<int, List<MethodNode>>();
        foreach (var n in nodes)
        {
            foreach (int k in n.Writes) Get(writersOf, k).Add(n);
            foreach (int k in n.Reads) Get(readersOf, k).Add(n);
        }
        ITypeSymbol? TypeOf(int k) => cat.Decls[k] switch { IFieldSymbol f => f.Type, IPropertySymbol p => p.Type, _ => null };
        bool IsStamp(int k) => cat.Cats[k] is Cat.Engine or Cat.StateUnsaved && Scalar(TypeOf(k)) && StampName.IsMatch(cat.Keys[k]);
        bool SavedStamp(int k) => cat.Cats[k] == Cat.State && Scalar(TypeOf(k)) && Regex.IsMatch(cat.Keys[k], "(Version|Stamp|Epoch|Serial)$");
        // long-lived: a field of the simulation or the AI themselves, or an unsaved field of a saved type; the rest are
        // fields of working objects (answers, buffers, per-call records), reported by type
        bool LongLived(int k) => cat.Cats[k] == Cat.StateUnsaved || cat.Keys[k].StartsWith("Simulation.") || cat.Keys[k].StartsWith("Ai.");
        int day = cat.Find("GameState.Day");
        var rows = new List<Row>();
        foreach (var (k, ws) in writersOf)
        {
            if (cat.Cats[k] is not (Cat.Engine or Cat.StateUnsaved)) continue;
            if (IsStamp(k)) continue;
            var t = TypeOf(k);
            var rs = readersOf.TryGetValue(k, out var rl) ? rl : new();
            // derived from: saved fields read by its writers and their callees in the same file
            var from = new HashSet<int>();
            var touched = new List<MethodNode>();
            foreach (var w in ws)
            {
                var seen = new HashSet<int> { w.Id };
                var st = new Stack<int>();
                st.Push(w.Id);
                while (st.Count > 0)
                {
                    var x = fx.Nodes[st.Pop()];
                    touched.Add(x);
                    foreach (int r in x.Reads) if (cat.Cats[r] == Cat.State) from.Add(r);
                    foreach (var c in x.Calls)
                        if (fx.Nodes[c.Callee].File == w.File && !a.Core.Contains(c.Callee) && seen.Add(c.Callee)) st.Push(c.Callee);
                }
            }
            // guards: stamp-like fields read or written by its writers or readers
            var guards = new HashSet<int>();
            var saved = new HashSet<int>();
            foreach (var m in ws.Concat(rs))
                foreach (int g in m.Reads.Concat(m.Writes))
                {
                    if (g != k && IsStamp(g)) guards.Add(g);
                    if (SavedStamp(g)) saved.Add(g);
                }
            bool dayKeyed = ws.Concat(rs).Any(m => m.Reads.Contains(day));
            // writes of an input that reach neither the cache nor any guard (full view)
            var unseen = new List<(MethodNode W, int Input)>();
            foreach (int d in from)
            {
                if (d == day || !writersOf.TryGetValue(d, out var dws)) continue;
                foreach (var dw in dws)
                {
                    if (Setup(dw)) continue;
                    if (dw.TWrites.Get(k) || guards.Any(g => dw.TWrites.Get(g))) continue;
                    unseen.Add((dw, d));
                }
            }
            // a scratch buffer: read only by its writers and their same-file helpers (reused within a call, not kept between calls)
            var touchedIds = touched.Select(x => x.Id).ToHashSet();
            bool scratch = rs.All(r => touchedIds.Contains(r.Id));
            rows.Add(new Row
            {
                Scratch = scratch,
                Key = cat.Keys[k], Cat = cat.Cats[k].ToString(), Type = t?.ToDisplayString() ?? "?", File = SimSource.FileOf(cat.Decls[k]!).Replace("sim/", ""),
                Writers = ws.Count, Readers = rs.Count, From = from.Select(x => cat.Keys[x]).OrderBy(x => x).ToList(),
                Guards = guards.Select(x => cat.Keys[x]).OrderBy(x => x).ToList(), DayKeyed = dayKeyed, LongLived = LongLived(k),
                SavedStamps = saved.Select(x => cat.Keys[x]).OrderBy(x => x).ToList(),
                UnseenMethods = unseen.Select(u => u.W).Distinct().Count(),
                Unseen = unseen.GroupBy(u => u.W).Take(6).Select(g => $"{g.Key.Name.Replace("Simulation.", "")} ({Path.GetFileName(g.Key.File)}:{g.Key.Line}) writes {string.Join(", ", g.Select(u => cat.Keys[u.Input]).Distinct().Take(3))}").ToList(),
                WriterNames = ws.Select(w => w.Name.Replace("Simulation.", "")).Take(4).ToList(),
            });
        }
        var stamps = writersOf.Keys.Where(IsStamp).Select(k => new
        {
            key = cat.Keys[k], cat = cat.Cats[k].ToString(), file = SimSource.FileOf(cat.Decls[k]!).Replace("sim/", ""),
            bumped_in = writersOf[k].Count, read_in = readersOf.TryGetValue(k, out var r) ? r.Count : 0,
        }).OrderBy(x => x.key).ToList();
        json["caches"] = rows;
        json["stamps"] = stamps;
        var sb = new StringBuilder();
        static string Root(string key) => string.Join('.', key.Split('.').Take(2));
        var liveAll = rows.Where(r => r.LongLived).ToList();
        var live = liveAll.Where(r => !r.Scratch).GroupBy(r => Root(r.Key)).Select(g => new Row
        {
            Key = g.Key + (g.Count() > 1 ? $" ({g.Count()} fields)" : ""), Cat = g.First().Cat, File = g.First().File,
            Writers = g.Max(r => r.Writers), Readers = g.Max(r => r.Readers),
            From = g.SelectMany(r => r.From).Distinct().OrderBy(x => x).ToList(), Guards = g.SelectMany(r => r.Guards).Distinct().OrderBy(x => x).ToList(),
            SavedStamps = g.SelectMany(r => r.SavedStamps).Distinct().OrderBy(x => x).ToList(), DayKeyed = g.Any(r => r.DayKeyed),
            UnseenMethods = g.Max(r => r.UnseenMethods), Unseen = g.OrderByDescending(r => r.UnseenMethods).First().Unseen,
        }).ToList();
        var scratchRoots = liveAll.Where(r => r.Scratch).Select(r => Root(r.Key)).Distinct().Except(live.Select(r => Root(r.Key.Split(' ')[0]))).OrderBy(x => x).ToList();
        json["caches_long_lived"] = live;
        sb.AppendLine("# Hand-kept caches and stamps");
        sb.AppendLine();
        sb.AppendLine($"Engine fields and unsaved fields of saved types that some method writes: {rows.Count} stores and {stamps.Count} stamps or flags. " +
                      $"Of the stores, {liveAll.Count} are long-lived (fields of the simulation or the AI, or unsaved fields of saved types): {live.Count} caches kept between calls, listed below one row a field of the simulation, " +
                      $"and {scratchRoots.Count} scratch buffers (read only by the methods that fill them, reused within a call), named at the end; " +
                      $"the other {rows.Count - liveAll.Count} are fields of working objects (answers, buffers, per-call records) held by them, counted by type at the end. " +
                      "None is saved: a store must be rebuilt from saved state after a load, and a stamp restarts. " +
                      "*Derived from*: saved fields its writers (and their helpers in the same file) read. " +
                      "*Guards*: stamp-like engine fields its writers or readers read or set (what invalidates it). *Saved stamps*: version counters in the saved state they compare against. " +
                      "*Day*: a reader or writer reads the day (keyed on the day, rebuilt daily; still stale within the day if an input changes after it is built). " +
                      "*Unseen writes*: methods anywhere that write one of its inputs and, through everything they call, set neither the store nor a guard. " +
                      "That is where a stale value can survive; each is a candidate to read, not a finding (an input may be read for another purpose).");
        sb.AppendLine();
        sb.AppendLine("| store | file | writers / readers | derived from (saved fields) | guards | saved stamps | day | unseen writes (methods) | e.g. |");
        sb.AppendLine("|---|---|---:|---|---|---|---|---:|---|");
        foreach (var r in live.OrderByDescending(r => r.UnseenMethods).ThenBy(r => r.Key))
            sb.AppendLine($"| {r.Key}{(r.Cat == "StateUnsaved" ? " (unsaved field of a saved type)" : "")} | {r.File} | {r.Writers} / {r.Readers} | {r.From.Count}: {string.Join(", ", r.From.Take(4))}{(r.From.Count > 4 ? ", …" : "")} | " +
                          $"{string.Join(", ", r.Guards.Take(3))}{(r.Guards.Count > 3 ? $", … ({r.Guards.Count})" : "")} | {string.Join(", ", r.SavedStamps.Take(3))}{(r.SavedStamps.Count > 3 ? ", …" : "")} | {(r.DayKeyed ? "day" : "")} | {r.UnseenMethods} | {string.Join("; ", r.Unseen.Take(2))} |");
        sb.AppendLine();
        sb.AppendLine("## Stamps and flags of the simulation and the AI");
        sb.AppendLine();
        sb.AppendLine("| stamp | file | set in (methods) | read in (methods) |");
        sb.AppendLine("|---|---|---:|---:|");
        foreach (var s in stamps.Where(s => s.key.StartsWith("Simulation.") || s.key.StartsWith("Ai.") || s.cat == "StateUnsaved")) sb.AppendLine($"| {s.key} | {s.file} | {s.bumped_in} | {s.read_in} |");
        sb.AppendLine();
        sb.AppendLine("## Scratch buffers (read only by the methods that fill them)");
        sb.AppendLine();
        sb.AppendLine(string.Join(", ", scratchRoots));
        sb.AppendLine();
        sb.AppendLine("## Fields of working objects, by type");
        sb.AppendLine();
        sb.AppendLine("| type | fields written | file |");
        sb.AppendLine("|---|---:|---|");
        foreach (var g in rows.Where(r => !r.LongLived).GroupBy(r => r.Key.Split('.')[0]).OrderByDescending(g => g.Count()).ThenBy(g => g.Key))
            sb.AppendLine($"| {g.Key} | {g.Count()} | {g.First().File} |");
        return sb.ToString();
    }

    public sealed class Row
    {
        public string Key = "", Cat = "", Type = "", File = "";
        public int Writers, Readers, UnseenMethods;
        public List<string> From = new(), Guards = new(), Unseen = new(), WriterNames = new();
        public bool DayKeyed, LongLived, Scratch;
        public List<string> SavedStamps = new();
    }

    /// <summary>Set-up: the new game, the world's generation, a system's opening or calibration (they run before any cache exists).</summary>
    static bool Setup(MethodNode m)
    {
        string nm = m.Name.Split('.').Last();
        return m.File.Contains("/Generation/") || m.File.EndsWith("StartHistory.cs") || nm is "NewGame" || nm.StartsWith("Init") || nm.StartsWith("Calibrate")
            || nm.StartsWith("Open") || nm.StartsWith("Start") || nm.StartsWith("Migrate") || nm.StartsWith("Seed");
    }

    static List<T> Get<T>(Dictionary<int, List<T>> d, int k)
    {
        if (!d.TryGetValue(k, out var l)) d[k] = l = new();
        return l;
    }
}
