using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Sim;
using Sim.Data;
using Sim.State;

namespace Deps;

/// <summary>
/// The run-time recorder: runs the real simulation and, after each step of chosen days, fingerprints every field of
/// the saved state (at the same grain as the analyser: one value per field of a type, over all its instances) and the
/// engine's own fields (Simulation's and the AI's caches and stamps). A field whose fingerprint changed was written by
/// the step. This under-approximates (a write of the same value, or a path the day did not take, is not seen), so it
/// checks the analyser one way: every field the run saw a step change must be in the step's static write set.
/// </summary>
public static class Recorder
{
    public static int Run(Analysis a, string root, string outDir, string[] args)
    {
        string? world = Program.Opt(args, "--world");
        ulong seed = ulong.Parse(Program.Opt(args, "--seed") ?? "1");
        string modsOpt = Program.Opt(args, "--mods") ?? "";
        var mods = new List<ModInfo>();
        var available = ModInfo.Discover(Path.Combine(root, "mods"));
        foreach (var id in modsOpt.Split(',', StringSplitOptions.RemoveEmptyEntries))
            mods.Add(available.First(m => m.Id == id));
        var winfo = world is { Length: > 0 } and not "default" ? WorldInfo.Find(root, world) : null;
        var data = GameData.Load(new LayeredDataSource(Path.Combine(root, "data"), mods, winfo), mods.Select(m => m.Id));
        var sim = Simulation.NewGame(data, seed);
        var days = (Program.Opt(args, "--days") ?? "1337-01-02,1337-01-03,1337-02-01,1337-03-01,1337-06-15,1337-09-01,1338-01-01,1338-01-02,1338-02-01")
            .Split(',').Select(d => Date.Parse(d).Days).OrderBy(d => d).ToList();
        string tag = (world != null ? "_" + world : "") + (modsOpt.Length > 0 ? "_mods" : "");
        var fp = new Fingerprinter();
        var records = new List<Record>();
        foreach (int target in days)
        {
            sim.Profiler = null;
            while (sim.State.Day < target - 1) sim.Tick();
            var date = new Date(target);
            string kind = date.IsFirstOfYear ? "year" : date.IsFirstOfMonth ? "month" : "day";
            var steps = a.Schedule(kind);
            int next = 0;
            var before = fp.Take(sim);
            sim.Profiler = (section, _) =>
            {
                int j = steps.FindIndex(next, s => s.Name == section);
                if (j < 0) return;
                var after = fp.Take(sim);
                records.Add(new Record
                {
                    Day = date.ToString(), Kind = kind, Steps = steps.Skip(next).Take(j - next + 1).Select(s => s.Name).ToList(),
                    Changed = fp.Diff(before, after),
                });
                before = after;
                next = j + 1;
            };
            sim.Tick();
            sim.Profiler = null;
            var rest = fp.Diff(before, fp.Take(sim));
            if (rest.Count > 0)
                records.Add(new Record { Day = date.ToString(), Kind = kind, Steps = steps.Skip(next).Select(s => s.Name).ToList(), Changed = rest });
            Console.Error.WriteLine($"recorded {date} ({kind})");
        }
        File.WriteAllText(Path.Combine(outDir, $"runtime{tag}.json"),
            JsonSerializer.Serialize(records, new JsonSerializerOptions { WriteIndented = true, IncludeFields = true }));
        File.WriteAllText(Path.Combine(outDir, $"runtime_check{tag}.md"), Check(a, records, $"{world ?? "generated"}, seed {seed}, mods [{modsOpt}]", days));
        return 0;
    }

    public static string Check(Analysis a, List<Record> records, string what, List<int> days)
    {
        var fx = a.Fx;
        var byName = a.Schedule("year").GroupBy(s => s.Name).ToDictionary(g => g.Key, g => g.First());
        var sb = new StringBuilder();
        int misses = 0, seen = 0, coreOnly = 0;
        var missList = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        foreach (var r in records)
        {
            var full = new HashSet<string>();
            var core = new HashSet<string>();
            foreach (var n in r.Steps)
                if (byName.TryGetValue(n, out var st))
                {
                    foreach (int k in st.Node.TWrites.Items()) full.Add(fx.Cat.Keys[k]);
                    foreach (int k in st.Node.CWrites.Items()) core.Add(fx.Cat.Keys[k]);
                }
            foreach (var k in r.Changed)
            {
                seen++;
                if (!core.Contains(k) && full.Contains(k)) coreOnly++;
                if (full.Contains(k)) continue;
                int key = fx.Cat.Find(k);
                misses++;
                string g = string.Join("+", r.Steps);
                if (!missList.TryGetValue(g, out var set)) missList[g] = set = new();
                set.Add(k + (key < 0 ? " (not a key of the analyser)" : $" [{fx.Cat.Cats[key]}]"));
            }
        }
        sb.AppendLine($"# Run-time check: {what}");
        sb.AppendLine();
        sb.AppendLine($"Days recorded: {string.Join(", ", days.Select(d => new Date(d).ToString()))}.");
        sb.AppendLine();
        sb.AppendLine($"{seen} (step, field) changes seen at run time; {misses} not in the step's static write set (full view); " +
                      $"{coreOnly} in the full view only (written inside a cascade the core view cuts).");
        sb.AppendLine();
        if (missList.Count > 0)
        {
            sb.AppendLine("## Changes the analyser did not predict");
            sb.AppendLine();
            foreach (var (g, set) in missList) sb.AppendLine($"- **{g}**: {string.Join(", ", set)}");
            sb.AppendLine();
        }
        sb.AppendLine("## Fields each step changed at run time");
        sb.AppendLine();
        foreach (var grp in records.GroupBy(r => string.Join("+", r.Steps)))
        {
            var all = grp.SelectMany(r => r.Changed).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
            sb.AppendLine($"- **{grp.Key}** ({grp.Count()} days): {all.Count} fields: {string.Join(", ", all)}");
        }
        return sb.ToString();
    }

    public sealed class Record
    {
        public string Day = "";
        public string Kind = "";
        public List<string> Steps = new();
        public List<string> Changed = new();
    }
}

/// <summary>
/// A snapshot of every object reachable from the state (each object's fields hashed one by one) and of the engine's
/// fields. Two snapshots differ in a field key ("Type.Field") when some object present in both changed that field;
/// an object added to or removed from a collection shows as a change of the field holding the collection.
/// </summary>
public sealed class Snapshot
{
    public readonly Dictionary<object, ulong[]> Objects = new(ReferenceEqualityComparer.Instance);
    public readonly Dictionary<string, ulong> Engine = new();
}

public sealed class Fingerprinter
{
    readonly Dictionary<Type, (FieldInfo F, string Key)[]> fieldsOf = new();

    static string TypeName(Type t)
    {
        string n = t.Name;
        int tick = n.IndexOf('`');
        if (tick >= 0) n = n[..tick];
        return t.DeclaringType != null ? TypeName(t.DeclaringType) + "." + n : n;
    }

    static string FieldName(FieldInfo f)
    {
        string n = f.Name;
        if (n.StartsWith('<') && n.Contains(">k__BackingField")) n = n[1..n.IndexOf('>')];
        return n;
    }

    public (FieldInfo F, string Key)[] Fields(Type t)
    {
        if (fieldsOf.TryGetValue(t, out var fs)) return fs;
        var list = new List<(FieldInfo, string)>();
        for (var x = t; x != null && x != typeof(object); x = x.BaseType)
            foreach (var f in x.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                list.Add((f, TypeName(f.DeclaringType!) + "." + FieldName(f)));
        return fieldsOf[t] = list.ToArray();
    }

    static bool IsSim(Type t) => t.Assembly == typeof(Simulation).Assembly;

    public Snapshot Take(Simulation sim)
    {
        var snap = new Snapshot();
        var work = new Stack<object>();
        work.Push(sim.State);
        while (work.Count > 0)
        {
            var obj = work.Pop();
            if (snap.Objects.ContainsKey(obj)) continue;
            var fs = Fields(obj.GetType());
            var h = new ulong[fs.Length];
            snap.Objects[obj] = h;
            for (int i = 0; i < fs.Length; i++)
            {
                var v = fs[i].F.GetValue(obj);
                h[i] = v is Rng r ? r.State : Value(v, work);
            }
        }
        foreach (var obj in new object[] { sim, sim.Ai })
            foreach (var (f, key) in Fields(obj.GetType()))
            {
                if (f.FieldType == typeof(GameState) || f.FieldType == typeof(GameData) || f.FieldType == typeof(Simulation) || f.FieldType == typeof(Ai)) continue;
                if (typeof(Delegate).IsAssignableFrom(f.FieldType)) continue;
                snap.Engine[key] = Shallow(f.GetValue(obj));
            }
        return snap;
    }

    public List<string> Diff(Snapshot a, Snapshot b)
    {
        var keys = new HashSet<string>();
        foreach (var (obj, hb) in b.Objects)
        {
            if (!a.Objects.TryGetValue(obj, out var ha)) continue;
            var fs = Fields(obj.GetType());
            for (int i = 0; i < hb.Length; i++)
                if (ha[i] != hb[i]) keys.Add(fs[i].Key);
        }
        foreach (var (k, v) in b.Engine)
            if (!a.Engine.TryGetValue(k, out var old) || old != v) keys.Add(k);
        return keys.OrderBy(k => k, StringComparer.Ordinal).ToList();
    }

    /// <summary>A field's value: primitives by value; a collection by its contents; a struct by its fields; an object of
    /// the simulation by identity (and queued to be snapshot on its own).</summary>
    ulong Value(object? v, Stack<object> work)
    {
        switch (v)
        {
            case null: return 0x1234567UL;
            case string s: return Str(s);
            case double d: return (ulong)BitConverter.DoubleToInt64Bits(d);
            case float f: return (ulong)BitConverter.SingleToInt32Bits(f);
            case int i: return (ulong)(uint)i;
            case long l: return (ulong)l;
            case ulong u: return u;
            case bool b: return b ? 1UL : 2UL;
            case byte by: return by;
            case sbyte sb: return (ulong)(byte)sb;
            case short sh: return (ulong)(ushort)sh;
            case ushort us: return us;
            case uint ui: return ui;
            case char ch: return ch;
            case Enum e: return Convert.ToUInt64(Convert.ToInt64(e));
            case Rng r: return r.State;
            case IDictionary dict:
            {
                ulong h = (ulong)dict.Count;
                foreach (DictionaryEntry de in dict) h = Mix(h, Mix(Value(de.Key, work), Value(de.Value, work)));
                return h;
            }
            case IEnumerable en:
            {
                ulong h = 77;
                foreach (var x in en) h = Mix(h, Value(x, work));
                return h;
            }
        }
        var t = v.GetType();
        if (t.IsPrimitive) return (ulong)v.GetHashCode();
        if (t.IsValueType)
        {
            ulong h = 99;
            foreach (var (f, _) in Fields(t)) h = Mix(h, Value(f.GetValue(v), work));
            return h;
        }
        if (IsSim(t)) work.Push(v);
        return (ulong)RuntimeHelpers.GetHashCode(v);
    }

    static ulong Shallow(object? v)
    {
        switch (v)
        {
            case null: return 1;
            case string s: return Str(s);
            case double d: return (ulong)BitConverter.DoubleToInt64Bits(d);
            case int i: return (ulong)(uint)i;
            case long l: return (ulong)l;
            case bool b: return b ? 3UL : 5UL;
            case Enum e: return Convert.ToUInt64(Convert.ToInt64(e));
            case ICollection c:
            {
                ulong h = Mix((ulong)RuntimeHelpers.GetHashCode(v), (ulong)c.Count);
                int n = 0;
                foreach (var x in c)
                {
                    if (++n > 200000) break;
                    h = Mix(h, Elem(x));
                }
                return h;
            }
        }
        if (v.GetType().IsValueType) return Elem(v);
        return (ulong)RuntimeHelpers.GetHashCode(v);
    }

    static ulong Elem(object? x)
    {
        switch (x)
        {
            case null: return 0;
            case double d: return (ulong)BitConverter.DoubleToInt64Bits(d);
            case int i: return (ulong)(uint)i;
            case bool b: return b ? 3UL : 5UL;
            case string s: return Str(s);
            case ICollection ic: return Mix((ulong)RuntimeHelpers.GetHashCode(ic), (ulong)ic.Count);
        }
        var t = x.GetType();
        if (t.IsPrimitive || t.IsEnum) return (ulong)x.GetHashCode() * 0x9E3779B97F4A7C15UL;
        if (t.IsValueType)
        {
            // a struct (KeyValuePair, a tuple): its fields, objects by identity
            ulong h = 13;
            foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                var fv = f.GetValue(x);
                h = Mix(h, fv == null ? 0 : fv.GetType().IsValueType || fv is string ? Elem(fv) : (ulong)RuntimeHelpers.GetHashCode(fv));
            }
            return h;
        }
        return (ulong)RuntimeHelpers.GetHashCode(x);
    }

    static ulong Str(string s)
    {
        ulong h = 1469598103934665603UL;
        foreach (char c in s) h = (h ^ c) * 1099511628211UL;
        return h;
    }

    static ulong Mix(ulong a, ulong b)
    {
        ulong z = a ^ (b + 0x9E3779B97F4A7C15UL + (a << 6) + (a >> 2));
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        return z ^ (z >> 31);
    }
}
