namespace Deps;

/// <summary>deps why &lt;node name substring&gt; &lt;key&gt; [w]: a chain of calls from a node to a direct access of the key.</summary>
public static class Query
{
    public static int Run(Analysis a, string[] args)
    {
        var fx = a.Fx;
        string what = args[1];
        var nodes = fx.Nodes.Where(n => n.Name == what).ToList();
        if (nodes.Count == 0) nodes = fx.Nodes.Where(n => n.Name.Contains(what)).Take(5).ToList();
        if (args.Length < 3)
        {
            foreach (var n in nodes)
            {
                Console.WriteLine($"{n.Name} {n.File}:{n.Line}");
                foreach (var g in n.TReads.Items().GroupBy(k => fx.Cat.Cats[k]))
                    Console.WriteLine($"  reads {g.Key}: {g.Count()}");
                foreach (var g in n.TWrites.Items().GroupBy(k => fx.Cat.Cats[k]))
                    Console.WriteLine($"  writes {g.Key}: {g.Count()}");
                Console.WriteLine("  calls: " + string.Join(", ", n.Calls.Select(c => fx.Nodes[c.Callee].Name).Distinct().Take(40)));
            }
            return 0;
        }
        int key = fx.Cat.Find(args[2]);
        if (key < 0) { Console.WriteLine("no key " + args[2]); return 1; }
        bool write = args.Length > 3 && args[3] == "w";
        foreach (var n in nodes)
        {
            var w = fx.Witness(n.Id, key, write);
            if (w == null) { Console.WriteLine($"{n.Name}: no path"); continue; }
            Console.WriteLine($"{n.Name} -> {(write ? "writes" : "reads")} {args[2]} at {SimSource.LineOf(w.Value.Site)}");
            foreach (int x in w.Value.Path) Console.WriteLine($"   {fx.Nodes[x].Name}  ({fx.Nodes[x].File}:{fx.Nodes[x].Line})");
        }
        return 0;
    }
}

public static class Hubs
{
    /// <summary>Methods whose transitive writes are large while every callee's are much smaller: where a cascade begins.</summary>
    public static int Run(Analysis a, string[] args)
    {
        var fx = a.Fx;
        int min = args.Length > 1 ? int.Parse(args[1]) : 300;
        var sizes = fx.Nodes.Select(n => n.TWrites.Items().Count(k => fx.Cat.Cats[k] is Cat.State)).ToArray();
        var steps = a.Schedule("year").Concat(a.Events).ToList();
        var reachedBy = new int[fx.Nodes.Count];
        foreach (var st in steps) foreach (int x in fx.Reach(st.Node.Id)) reachedBy[x]++;
        var big = fx.Nodes.Where(n => !n.Pseudo && sizes[n.Id] >= min && reachedBy[n.Id] >= 4).Select(n => n.Id).ToHashSet();
        // the lowest of the big: none of its callees is big
        foreach (int id in big.OrderByDescending(i => sizes[i]))
        {
            var n = fx.Nodes[id];
            var bigCallees = n.Calls.Select(c => c.Callee).Where(big.Contains).Distinct().Count();
            Console.WriteLine($"{sizes[id],5} steps {reachedBy[id],3} bigcallees {bigCallees,2} {n.Name}  {n.File}:{n.Line}");
        }
        return 0;
    }
}

public static class CallScc
{
    public static int Run(Analysis a, string[] args)
    {
        var fx = a.Fx;
        var sccs = Scc.Of(fx.Nodes.Count, i => fx.Nodes[i].Calls.Select(c => c.Callee));
        foreach (var c in sccs.Where(c => c.Count > 1).OrderByDescending(c => c.Count).Take(8))
        {
            var files = c.Select(i => fx.Nodes[i].File).Distinct().ToList();
            Console.WriteLine($"SCC of {c.Count} methods in {files.Count} files");
            if (args.Length > 1) foreach (var i in c.OrderBy(i => fx.Nodes[i].Name)) Console.WriteLine("   " + fx.Nodes[i].Name);
            else Console.WriteLine("   e.g. " + string.Join(", ", c.Take(12).Select(i => fx.Nodes[i].Name)));
        }
        return 0;
    }
}

public static class Sizes
{
    public static int Run(Analysis a, string[] args)
    {
        var fx = a.Fx;
        var steps = a.Schedule("year").Concat(a.Events).ToList();
        var reach = steps.Select(s => fx.Reach(s.Node.Id)).ToList();
        foreach (var name in args.Skip(1))
            foreach (var n in fx.Nodes.Where(n => n.Name == name || n.Name.EndsWith("." + name)))
            {
                int w = n.TWrites.Items().Count(k => fx.Cat.Cats[k] == Cat.State);
                int r = n.TReads.Items().Count(k => fx.Cat.Cats[k] == Cat.State);
                var by = steps.Where((s, i) => reach[i].Contains(n.Id)).Select(s => s.Name).ToList();
                Console.WriteLine($"{n.Name,-40} W {w,4} R {r,4} from {by.Count,2} steps: {string.Join(",", by.Take(14))}");
            }
        return 0;
    }
}

public static class CoreView
{
    public static int Run(Analysis a, string[] args)
    {
        var fx = a.Fx;
        Console.WriteLine($"core: {a.Core.Count} methods, largest seed closure {a.CoreMax} state writes");
        Console.WriteLine("  files: " + string.Join(", ", a.Core.Select(i => Path.GetFileNameWithoutExtension(fx.Nodes[i].File)).Distinct().OrderBy(x => x)));
        foreach (var s in a.Schedule("year").Concat(a.Events))
        {
            var n = s.Node;
            int Cnt(Bits b) => b.Items().Count(k => fx.Cat.Cats[k] is Cat.State);
            Console.WriteLine($"{s.Phase,-6} {s.Name,-24} full R {Cnt(n.TReads),4} W {Cnt(n.TWrites),4} | core R {Cnt(n.CReads),4} W {Cnt(n.CWrites),4} triggers: {string.Join(",", n.Triggers.Select(t => fx.Nodes[t].Name.Replace("Simulation.", "")).Distinct().OrderBy(x => x))}");
        }
        return 0;
    }
}

public static class Keys
{
    public static int Run(Analysis a, string[] args)
    {
        var cat = a.Fx.Cat;
        var re = new System.Text.RegularExpressions.Regex(args[1]);
        for (int k = 0; k < cat.Keys.Count; k++)
            if (cat.Cats[k] is Cat.State or Cat.StateUnsaved && re.IsMatch(cat.Keys[k]))
            {
                var t = cat.Decls[k] switch { Microsoft.CodeAnalysis.IFieldSymbol f => f.Type.ToDisplayString(), Microsoft.CodeAnalysis.IPropertySymbol p => p.Type.ToDisplayString(), _ => "?" };
                int w = a.Fx.Nodes.Count(n => !n.Pseudo && n.Writes.Contains(k));
                Console.WriteLine($"{cat.Keys[k],-45} {t,-30} writers {w}");
            }
        return 0;
    }
}

public static class Lazy
{
    public static int Run(Analysis a, string[] args)
    {
        var fx = a.Fx;
        var steps = a.Schedule("year").Concat(a.Events).ToList();
        var reach = steps.Select(s => Reports.CoreReach(a, s.Node.Id)).ToList();
        foreach (var n in fx.Nodes.Where(n => !n.Pseudo))
        {
            bool getter = n.Symbol is Microsoft.CodeAnalysis.IMethodSymbol { MethodKind: Microsoft.CodeAnalysis.MethodKind.PropertyGet };
            string nm = n.Name.Split('.').Last();
            if (!(getter || nm.StartsWith("Ensure") || nm.EndsWith("Ensured") || nm.StartsWith("Ensure"))) continue;
            var w = n.Writes.Where(k => fx.Cat.Cats[k] == Cat.State).Select(k => fx.Cat.Keys[k]).ToList();
            if (w.Count == 0) continue;
            int by = reach.Count(r => r.Contains(n.Id));
            Console.WriteLine($"{n.Name,-45} {Path.GetFileName(n.File)}:{n.Line,-5} steps {by,2} writes {w.Count}: {string.Join(", ", w.Take(6))}");
        }
        return 0;
    }
}
