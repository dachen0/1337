using System.Diagnostics;

namespace Deps;

/// <summary>
/// deps analyse [--root dir] [--out dir]: the static graph (docs/design/architecture.md, Part A).
/// deps record [--root dir] [--out dir] [--world id] [--seed n] [--mods a,b]: the run-time recorder, checked against it.
/// deps lock [--file path]: records every step's access at the grain of a system (docs/design/architecture_graph/access.json).
/// deps check [--file path]: compares the access now with the record; exit 1 on any difference. The differences come by
/// kind (new reads, writes, lags, cascade reach, streams; then what is gone), each with the field, the line and the chain
/// of calls that makes it (Review.cs). On a branch that leaves access.json as main's, it is the branch's review at merge.
/// deps declare [--owners]: rewrites sim/ScheduleAccess.cs (the declared access of the schedule) from the measurement,
///   keeping the owners of the shared tables' fields and the words and notes on lags; --owners adds owners it can propose.
/// deps lags [--kind k] [--step s] [--module m] [--all]: the fields behind the lags, with where they are written and read.
/// deps lags --unread: the lags without a word, counted by the module read and by the module reading.
/// deps lags --unread --module m [--read r] [--step s] [--worded]: for m's owner, each lag m's steps and handlers read,
///   with its fields, the reader's line and the later writers' lines for each, and the `deps word` line to word it.
/// deps word &lt;step&gt; &lt;module[,module...]&gt; meant|unknown|suspect|unread "&lt;note&gt;": writes a lag's word into
///   sim/ScheduleAccess.cs (no analysis: seconds); deps word --file f: many, a tab-separated line each.
/// deps bench [--world id] [--reps n]: one hot loop on objects and on columns (docs/design/architecture.md).
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        string cmd = args.Length > 0 && !args[0].StartsWith("--") ? args[0] : "analyse";
        string root = Opt(args, "--root") ?? FindRoot();
        string outDir = Opt(args, "--out") ?? Path.Combine(root, "out", "tmp", "architecture", "deps");
        Directory.CreateDirectory(outDir);
        if (cmd == "bench") return Bench.Run(root, args);
        if (cmd == "word") return Declarations.Word(root, args);
        var sw = Stopwatch.StartNew();
        var a = Analysis.Run(root, Console.Error);
        Console.Error.WriteLine($"analysed in {sw.Elapsed.TotalSeconds:F1} s: {a.Fx.Nodes.Count} methods, {a.Fx.Cat.Keys.Count} keys");
        switch (cmd)
        {
            case "analyse":
                Reports.WriteAll(a, outDir);
                Console.Error.WriteLine($"written to {outDir}");
                return 0;
            case "hubs":
                return Hubs.Run(a, args);
            case "callscc":
                return CallScc.Run(a, args);
            case "sizes":
                return Sizes.Run(a, args);
            case "core":
                return CoreView.Run(a, args);
            case "keys":
                return Keys.Run(a, args);
            case "lock":
                return Lock.Write(a, Opt(args, "--file") ?? Path.Combine(root, "docs", "design", "architecture_graph", "access.json"));
            case "check":
                return Lock.Check(a, Opt(args, "--file") ?? Path.Combine(root, "docs", "design", "architecture_graph", "access.json"));
            case "lags":
                return Lags.Run(a, args);
            case "declare":
                return Declarations.Run(a, args);
            case "lazy":
                return Lazy.Run(a, args);
            case "why":
                return Query.Run(a, args);
            case "record":
                return Recorder.Run(a, root, outDir, args);
            default:
                Console.Error.WriteLine($"unknown command {cmd}");
                return 2;
        }
    }

    public static string? Opt(string[] args, string name)
    {
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    static string FindRoot()
    {
        for (var d = new DirectoryInfo(Directory.GetCurrentDirectory()); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "sim", "Sim.csproj"))) return d.FullName;
        throw new InvalidOperationException("run inside the repository or pass --root");
    }
}

/// <summary>The analysis, done once: sources, catalog of fields, effects, steps.</summary>
public sealed class Analysis
{
    public required SimSource Src;
    public required Effects Fx;
    /// <summary>The schedule in its order (the calendar, then <c>Simulation.Steps</c>), and the handlers of events.</summary>
    public required List<Step> Table, Events;
    /// <summary>The declared module of each field of the shared tables (sim/ScheduleAccess.cs, <c>Declared.Owners</c>).</summary>
    public Dictionary<string, string> Owners = new();

    /// <summary>
    /// The module a field belongs to: its declared owner (<c>Declared.Owners</c>: a field of a shared table that one
    /// system writes, or a part of a module's state declared apart, such as the climate's records); else the system of
    /// the file its type is declared in (sim/State/Climate.cs: Climate); else, for the shared tables of GameState.cs, the
    /// table (ProvinceState: Province).
    /// </summary>
    public string ModuleOf(int k)
    {
        var cat = Fx.Cat;
        if (cat.Decls[k]?.ContainingType is not { } t) return "?";
        if (Owners.TryGetValue(cat.Keys[k], out var o)) return o;
        string sys = Coupling.SystemOf(SimSource.FileOf(t));
        if (sys != "(shared)") return sys;
        return t.Name.EndsWith("State") && t.Name.Length > 5 ? t.Name[..^5] : t.Name;
    }

    public static Analysis Run(string root, TextWriter log)
    {
        var src = new SimSource(root);
        var errs = src.Errors();
        if (errs.Count > 0)
        {
            foreach (var e in errs.Take(20)) log.WriteLine(e);
            throw new InvalidOperationException($"{errs.Count} compile errors: the analysis would be of another program");
        }
        var cat = new Catalog(src);
        var fx = new Effects(src, cat);
        fx.Collect();
        var (table, events) = StepReader.Read(fx);
        fx.Analyze();
        fx.Propagate();
        var a = new Analysis { Src = src, Fx = fx, Table = table, Events = events, Owners = Declarations.ReadOwners(src) };
        a.FindCore();
        fx.PropagateCore(a.Core.Contains);
        a.FindInit();
        a.WNoInit = fx.PropagateCut(i => a.Core.Contains(i) || a.Init.Contains(i)).W;
        return a;
    }

    /// <summary>
    /// Lazy initialisers of saved state: methods that create a part of the state on first touch (Ensure…, …Ensured,
    /// property getters that write). Every step that reads through one is a writer of what it creates; the candidate
    /// accidents leave those writes out (<see cref="WNoInit"/>), and the reports list the initialisers apart.
    /// </summary>
    public HashSet<int> Init = new();
    /// <summary>Each method's writes in the core view without the writes made only inside lazy initialisers.</summary>
    public Bits[] WNoInit = [];

    void FindInit()
    {
        foreach (var n in Fx.Nodes)
        {
            if (n.Pseudo) continue;
            string nm = n.Name.Split('.').Last();
            bool getter = n.Symbol is Microsoft.CodeAnalysis.IMethodSymbol { MethodKind: Microsoft.CodeAnalysis.MethodKind.PropertyGet };
            if (!(getter || nm.StartsWith("Ensure") || nm.EndsWith("Ensured"))) continue;
            if (n.Writes.Any(k => Fx.Cat.Cats[k] == Cat.State)) Init.Add(n.Id);
        }
    }

    /// <summary>
    /// Entry points of the world's cascades: a command, a death, a succession or deposition, a war begun, a peace, an
    /// annexation, an item of business raised. Each reaches nearly the whole state; the core view cuts calls into them.
    /// </summary>
    public static readonly string[] CoreSeeds =
    {
        "Simulation.Execute", "Simulation.Kill", "Simulation.Succeed", "Simulation.DeposeRuler", "Simulation.StartWar",
        "Simulation.ApplyPeace", "Simulation.Annex", "Simulation.RaiseBusiness",
    };

    /// <summary>The core: the seeds and every method they reach whose own closure writes at least 80% of the largest seed's.</summary>
    public HashSet<int> Core = new();

    void FindCore()
    {
        var fx = Fx;
        int Size(int i) => fx.Nodes[i].TWrites.Items().Count(k => fx.Cat.Cats[k] == Cat.State);
        var seeds = fx.Nodes.Where(n => !n.Pseudo && CoreSeeds.Contains(n.Name)).Select(n => n.Id).ToList();
        int max = seeds.Max(Size);
        var reach = new HashSet<int>();
        foreach (int s in seeds) reach.UnionWith(fx.Reach(s));
        foreach (int i in reach)
            if (seeds.Contains(i) || (!fx.Nodes[i].Pseudo && Size(i) >= 0.8 * max)) Core.Add(i);
        // the arms and prefix of a split type switch whose method is in the core
        foreach (var n in fx.Nodes)
            if (n.Switch != null && Core.Contains(n.Id)) { foreach (var (_, a) in n.Switch.Arms) if (Size(a) >= 0.8 * max) Core.Add(a); }
        CoreMax = max;
    }

    public int CoreMax;

    /// <summary>The steps of one kind of day, in the order they run: an ordinary day, the first of a month, the first of a year.</summary>
    public List<Step> Schedule(string kind) =>
        Table.Where(s => s.Phase == "day" || s.Phase == "month" && kind is "month" or "year" || s.Phase == "year" && kind == "year").ToList();
}
