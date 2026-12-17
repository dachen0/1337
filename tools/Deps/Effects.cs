using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Deps;

/// <summary>A place in the source where a method calls another (a method group handed on counts as a call).</summary>
public sealed class CallSite
{
    public int Callee;
    /// <summary>Per parameter of the callee, the roots of the argument passed (null: unknown or none).</summary>
    public HashSet<int>?[]? ArgRoots;
    public Location Loc = Location.None;
    public bool ViaDelegate;
}

/// <summary>A method (or accessor, constructor, local function, or a step's pseudo-body) and its effects.</summary>
public sealed class MethodNode
{
    public int Id;
    public required ISymbol Symbol;
    public required string Name;
    public required string File;
    public int Line;
    public IOperation? Body;
    public bool Pseudo;
    /// <summary>Operations of the body not walked (the arms of a type switch, which are nodes of their own).</summary>
    public HashSet<IOperation>? Skip;
    /// <summary>For a method that switches on a parameter's type: that parameter, the prefix node (the body without the
    /// arms) and each arm's matched type and node.</summary>
    public TypeSwitch? Switch;
    // Direct effects.
    public readonly HashSet<int> Reads = new(), Writes = new();
    public readonly Dictionary<int, Location> ReadSite = new(), WriteSite = new();
    public readonly List<CallSite> Calls = new();
    /// <summary>Bit i: the method writes through (or draws from) what was passed as parameter i.</summary>
    public ulong ParamWrites;
    public readonly HashSet<int> ReturnRoots = new();
    public readonly List<Location> DelegateInvokes = new();
    /// <summary>Every direct write: key, place, and the form (=, +=, -=, ++, ref, add...).</summary>
    public readonly List<(int Key, Location Loc, string Op)> AllWrites = new();
    // Transitive effects.
    public Bits TReads = null!, TWrites = null!;
    public ulong TParamWrites;
    /// <summary>The core view (cascades cut): reads, writes and the cascades triggered.</summary>
    public Bits CReads = null!, CWrites = null!;
    public HashSet<int> Triggers = new();
    /// <summary>Where a key reached the transitive writes by a parameter resolved at a call site in this method.</summary>
    public readonly Dictionary<int, Location> ResolvedWriteSite = new();
}

public sealed class TypeSwitch
{
    public int Param;
    public int Prefix;
    public readonly List<(ITypeSymbol Type, int Node)> Arms = new();
}

/// <summary>A growable bit set over interned keys.</summary>
public sealed class Bits
{
    ulong[] w;
    public Bits(int n) { w = new ulong[(n + 63) / 64 + 1]; }
    public bool Set(int i)
    {
        Grow(i);
        ulong m = 1UL << (i & 63);
        if ((w[i >> 6] & m) != 0) return false;
        w[i >> 6] |= m;
        return true;
    }
    public bool Get(int i) => (i >> 6) < w.Length && (w[i >> 6] & (1UL << (i & 63))) != 0;
    void Grow(int i) { if ((i >> 6) >= w.Length) Array.Resize(ref w, Math.Max(w.Length * 2, (i >> 6) + 1)); }
    public bool Or(Bits o)
    {
        if (o.w.Length > w.Length) Array.Resize(ref w, o.w.Length);
        bool ch = false;
        for (int i = 0; i < o.w.Length; i++)
        {
            ulong n = w[i] | o.w[i];
            if (n != w[i]) { w[i] = n; ch = true; }
        }
        return ch;
    }
    public IEnumerable<int> Items()
    {
        for (int i = 0; i < w.Length; i++)
        {
            ulong x = w[i];
            while (x != 0)
            {
                int b = System.Numerics.BitOperations.TrailingZeroCount(x);
                yield return i * 64 + b;
                x &= x - 1;
            }
        }
    }
    public Bits Clone() { var b = new Bits(0) { w = (ulong[])w.Clone() }; return b; }
}

/// <summary>
/// The effects analysis: every method's direct reads and writes of fields (at the grain of a field of a type), its
/// draws from random streams, its calls, and what it does to what its parameters point at; then the transitive
/// closure through the call graph, with parameters resolved at each call site.
/// </summary>
public sealed class Effects
{
    public readonly SimSource Src;
    public readonly Catalog Cat;
    public readonly List<MethodNode> Nodes = new();
    readonly Dictionary<ISymbol, int> nodeOf = new(SymbolEqualityComparer.Default);
    readonly Dictionary<ISymbol, List<int>> overrides = new(SymbolEqualityComparer.Default);
    public int LocalStream, UnknownStream;

    static readonly HashSet<string> Mutators = new()
    {
        "Add", "AddRange", "Insert", "InsertRange", "Remove", "RemoveAt", "RemoveAll", "RemoveRange", "RemoveWhere", "Clear",
        "Sort", "Reverse", "TryAdd", "Push", "Pop", "TryPop", "Enqueue", "Dequeue", "TryDequeue", "EnsureCapacity",
        "TrimExcess", "Fill", "SetCount", "UnionWith", "IntersectWith", "ExceptWith", "SymmetricExceptWith",
        "GetValueRefOrAddDefault", "Resize", "Set", "SetAll", "Shuffle", "AddFirst", "AddLast", "RemoveFirst", "RemoveLast",
        "AddOrUpdate", "GetOrAdd", "TryRemove", "TryUpdate", "Exchange", "Increment", "Decrement", "CompareExchange",
    };
    static readonly HashSet<string> Views = new()
    {
        "AsSpan", "AsMemory", "First", "FirstOrDefault", "Last", "LastOrDefault", "Single", "SingleOrDefault", "ElementAt",
        "ElementAtOrDefault", "Find", "FindLast", "Peek", "GetValueOrDefault", "GetValueRefOrNullRef", "GetValueRefOrAddDefault",
        "MaxBy", "MinBy", "GetAlternateLookup", "AsReadOnly",
    };

    public Effects(SimSource src, Catalog cat)
    {
        Src = src;
        Cat = cat;
        LocalStream = cat.Intern("(a stream made on the spot: new Rng(key))", Deps.Cat.Rng);
        UnknownStream = cat.Intern("(a stream the analyser cannot name)", Deps.Cat.Rng);
    }

    public int NodeOf(ISymbol s) => nodeOf.TryGetValue(s.OriginalDefinition, out int n) ? n : -1;

    // ------------------------------------------------------------------ collecting the methods

    public void Collect()
    {
        foreach (var tree in Src.Trees)
        {
            var model = Src.Model(tree);
            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                ISymbol? sym = null;
                IOperation? body = null;
                switch (node)
                {
                    case BaseMethodDeclarationSyntax md when md.Body != null || md.ExpressionBody != null:
                        sym = model.GetDeclaredSymbol(md);
                        body = model.GetOperation(md);
                        break;
                    case AccessorDeclarationSyntax ad when ad.Body != null || ad.ExpressionBody != null:
                        sym = model.GetDeclaredSymbol(ad);
                        body = model.GetOperation(ad);
                        break;
                    case PropertyDeclarationSyntax pd when pd.ExpressionBody != null:
                        sym = (model.GetDeclaredSymbol(pd) as IPropertySymbol)?.GetMethod;
                        body = model.GetOperation(pd.ExpressionBody);
                        break;
                    case IndexerDeclarationSyntax id when id.ExpressionBody != null:
                        sym = (model.GetDeclaredSymbol(id) as IPropertySymbol)?.GetMethod;
                        body = model.GetOperation(id.ExpressionBody);
                        break;
                    case LocalFunctionStatementSyntax lf:
                        sym = model.GetDeclaredSymbol(lf);
                        body = (model.GetOperation(lf) as ILocalFunctionOperation)?.Body;
                        break;
                }
                if (sym == null || body == null) continue;
                // The random stream's own methods are intrinsics: a call is a draw on the receiver, recorded at the call.
                if (SymbolEqualityComparer.Default.Equals(sym.ContainingType?.OriginalDefinition, Cat.RngType)) continue;
                Add(sym, body, false);
            }
        }
        // Overrides and interface implementations: a virtual call reaches every one of them.
        foreach (var n in Nodes)
        {
            if (n.Symbol is not IMethodSymbol m) continue;
            for (var o = m.OverriddenMethod; o != null; o = o.OverriddenMethod)
                Over(o).Add(n.Id);
        }
        foreach (var t in Catalog.AllTypes(Src.Compilation.Assembly.GlobalNamespace))
            foreach (var i in t.AllInterfaces)
                foreach (var im in i.GetMembers().OfType<IMethodSymbol>())
                    if (t.FindImplementationForInterfaceMember(im) is IMethodSymbol impl && NodeOf(impl) is int k and >= 0)
                        Over(im).Add(k);
        foreach (var n in Nodes.ToList())
            if (!n.Pseudo && n.Symbol is IMethodSymbol m && n.Body != null) SplitTypeSwitch(n, m);
        List<int> Over(ISymbol s)
        {
            if (!overrides.TryGetValue(s.OriginalDefinition, out var l)) overrides[s.OriginalDefinition] = l = new();
            return l;
        }
    }

    /// <summary>
    /// A method that switches on the runtime type of a parameter (<c>Execute(Command)</c>: <c>cmd switch { MoveArmyCmd m
    /// =&gt; DoMove(m), ... }</c>) gets a node per arm and a node for the rest; a call whose argument has a more specific
    /// static type reaches only the rest and the arms whose type is compatible with it.
    /// </summary>
    void SplitTypeSwitch(MethodNode n, IMethodSymbol m)
    {
        foreach (var op in n.Body!.Descendants())
        {
            IOperation? value = op switch { ISwitchExpressionOperation se => se.Value, ISwitchOperation so => so.Value, _ => null };
            while (value is IConversionOperation c) value = c.Operand;
            if (value is not IParameterReferenceOperation pr || !SymbolEqualityComparer.Default.Equals(pr.Parameter.ContainingSymbol, m)) continue;
            if (pr.Parameter.Type.TypeKind != TypeKind.Class || pr.Parameter.Type.IsSealed) continue;
            var ts = new TypeSwitch { Param = pr.Parameter.Ordinal };
            var skip = new HashSet<IOperation>();
            if (op is ISwitchExpressionOperation sw)
                foreach (var arm in sw.Arms)
                {
                    var t = PatternType(arm.Pattern);
                    if (t == null) continue;
                    var an = Add(m, arm, true, n.Name + "[" + t.Name + "]");
                    ts.Arms.Add((t, an.Id));
                    skip.Add(arm);
                }
            else if (op is ISwitchOperation sws)
                foreach (var c in sws.Cases)
                {
                    var t = c.Clauses.OfType<IPatternCaseClauseOperation>().Select(cl => PatternType(cl.Pattern)).FirstOrDefault(x => x != null);
                    if (t == null || c.Clauses.Length != 1) continue;
                    var an = Add(m, c, true, n.Name + "[" + t.Name + "]");
                    ts.Arms.Add((t, an.Id));
                    skip.Add(c);
                }
            if (ts.Arms.Count < 3) continue;
            var prefix = Add(m, n.Body, true, n.Name + "[prefix]");
            prefix.Skip = skip;
            ts.Prefix = prefix.Id;
            n.Switch = ts;
            return;
        }
    }

    static ITypeSymbol? PatternType(IPatternOperation p) => p switch
    {
        IDeclarationPatternOperation d => d.MatchedType,
        ITypePatternOperation t => t.MatchedType,
        IRecursivePatternOperation r => r.MatchedType,
        _ => null,
    };

    static bool Related(ITypeSymbol a, ITypeSymbol b)
    {
        for (var x = a; x != null; x = x.BaseType) if (SymbolEqualityComparer.Default.Equals(x.OriginalDefinition, b.OriginalDefinition)) return true;
        for (var x = b; x != null; x = x.BaseType) if (SymbolEqualityComparer.Default.Equals(x.OriginalDefinition, a.OriginalDefinition)) return true;
        return false;
    }

    /// <summary>The nodes a call reaches given the static types of its arguments (a type switch narrowed; see above).</summary>
    public IEnumerable<int> Targets(IMethodSymbol m, IEnumerable<IArgumentOperation> args)
    {
        var od = m.OriginalDefinition;
        int k = NodeOf(od);
        if (k >= 0 && Nodes[k].Switch is { } ts)
        {
            var arg = args.FirstOrDefault(a => a.Parameter?.Ordinal == ts.Param);
            var v = arg?.Value;
            while (v is IConversionOperation c && c.IsImplicit) v = c.Operand;
            var st = v?.Type;
            var pt = m.Parameters[ts.Param].Type;
            if (st != null && !SymbolEqualityComparer.Default.Equals(st.OriginalDefinition, pt.OriginalDefinition))
            {
                yield return ts.Prefix;
                foreach (var (t, node) in ts.Arms)
                    if (Related(t, st)) yield return node;
                yield break;
            }
        }
        foreach (int t in Targets(m)) yield return t;
    }

    readonly Dictionary<ISymbol, List<int>> hookTargets = new(SymbolEqualityComparer.Default);

    /// <summary>Delegates held in the schedule's tables (filled by <see cref="StepReader"/>): the member, and the entries a call through it reaches.</summary>
    public readonly Dictionary<ISymbol, List<int>> DelegateMembers = new(SymbolEqualityComparer.Default);

    /// <summary>Methods carrying an attribute whose name ends in "HookAttribute" and whose parameters (after the first,
    /// the Simulation the delegate is opened on) match the delegate type's: what a reflection-built hook table holds.</summary>
    public List<int> HookTargets(INamedTypeSymbol delegateType)
    {
        if (hookTargets.TryGetValue(delegateType, out var l)) return l;
        l = new List<int>();
        var invoke = delegateType.DelegateInvokeMethod;
        if (invoke != null && SimSource.InSource(delegateType))
            foreach (var n in Nodes)
            {
                if (n.Pseudo || n.Symbol is not IMethodSymbol m) continue;
                if (!m.GetAttributes().Any(a => a.AttributeClass?.Name.EndsWith("HookAttribute") == true)) continue;
                var ps = invoke.Parameters;
                if (ps.Length != m.Parameters.Length + 1) continue;
                bool ok = true;
                for (int i = 0; i < m.Parameters.Length && ok; i++)
                    ok = SymbolEqualityComparer.Default.Equals(ps[i + 1].Type.OriginalDefinition, m.Parameters[i].Type.OriginalDefinition)
                         && ps[i + 1].RefKind == m.Parameters[i].RefKind;
                if (ok) l.Add(n.Id);
            }
        hookTargets[delegateType] = l;
        return l;
    }

    public MethodNode Add(ISymbol sym, IOperation body, bool pseudo, string? name = null)
    {
        var loc = pseudo ? body.Syntax.GetLocation() : sym.Locations.FirstOrDefault(l => l.IsInSource) ?? Location.None;
        var n = new MethodNode
        {
            Id = Nodes.Count,
            Symbol = sym,
            Name = name ?? Display(sym),
            File = loc.SourceTree?.FilePath ?? "?",
            Line = loc.IsInSource ? loc.GetLineSpan().StartLinePosition.Line + 1 : 0,
            Body = body,
            Pseudo = pseudo,
        };
        Nodes.Add(n);
        if (!pseudo) nodeOf[sym.OriginalDefinition] = n.Id;
        return n;
    }

    public static string Display(ISymbol s)
    {
        if (s is IMethodSymbol m)
        {
            string owner = m.ContainingType != null ? Catalog.TypeName(m.ContainingType) + "." : "";
            if (m.MethodKind == MethodKind.LocalFunction && m.ContainingSymbol is IMethodSymbol outer)
                return Display(outer) + ">" + m.Name;
            if (m.AssociatedSymbol is IPropertySymbol p)
                return owner + p.Name + (m.MethodKind == MethodKind.PropertyGet ? ".get" : ".set");
            if (m.MethodKind == MethodKind.Constructor) return owner + "ctor";
            return owner + m.Name;
        }
        return s.ToDisplayString();
    }

    /// <summary>Every node the call reaches: the target and, for a virtual call, its overrides and implementations.</summary>
    public IEnumerable<int> Targets(IMethodSymbol m)
    {
        var od = m.OriginalDefinition;
        if (od.PartialImplementationPart is { } impl) od = impl;
        int k = NodeOf(od);
        if (k >= 0) yield return k;
        if (overrides.TryGetValue(od, out var l))
            foreach (int o in l) yield return o;
    }

    // ------------------------------------------------------------------ analysis

    public void Analyze()
    {
        // Roots returned by methods first (what collection or random stream a method hands back), to a fixed point.
        for (int pass = 0; pass < 20; pass++)
        {
            bool changed = false;
            foreach (var n in Nodes)
            {
                if (n.Body == null || !Rooty(n.Symbol)) continue;
                var w = new Walker(this, n);
                foreach (var r in w.ReturnRoots())
                    changed |= n.ReturnRoots.Add(r);
            }
            if (!changed) break;
        }
        foreach (var n in Nodes)
            if (n.Body != null) new Walker(this, n).Run();
    }

    static bool Rooty(ISymbol s)
    {
        if (s is not IMethodSymbol m) return false;
        if (m.ReturnsByRef || m.ReturnsByRefReadonly) return true;
        return RootyType(m.ReturnType);
    }

    internal static bool RootyType(ITypeSymbol t)
    {
        if (t.SpecialType == SpecialType.System_String) return false;
        if (t is IArrayTypeSymbol) return true;
        if (t.Name is "Rng" or "Span" or "ReadOnlySpan" or "Memory") return true;
        return t.AllInterfaces.Any(i => i.Name == "IEnumerable");
    }

    public void Propagate()
    {
        var (r, w, pw, _) = PropagateCut(_ => false);
        foreach (var n in Nodes) { n.TReads = r[n.Id]; n.TWrites = w[n.Id]; n.TParamWrites = pw[n.Id]; }
    }

    /// <summary>
    /// The core view: the closure with calls into the cut nodes left out, each such call recorded as a trigger (the
    /// cascade it would set off: a command, a death, a war, a peace). See Reports, "Two views".
    /// </summary>
    public void PropagateCore(Func<int, bool> cut)
    {
        var (r, w, _, trig) = PropagateCut(cut);
        foreach (var n in Nodes) { n.CReads = r[n.Id]; n.CWrites = w[n.Id]; n.Triggers = trig[n.Id]; }
    }

    public (Bits[] R, Bits[] W, ulong[] PW, HashSet<int>[] Trig) PropagateCut(Func<int, bool> cut)
    {
        int nk = Cat.Keys.Count, nn = Nodes.Count;
        var R = new Bits[nn]; var W = new Bits[nn]; var PW = new ulong[nn]; var T = new HashSet<int>[nn];
        var callers = new List<(int Caller, CallSite Site)>[nn];
        for (int i = 0; i < nn; i++) callers[i] = new();
        foreach (var n in Nodes)
        {
            R[n.Id] = new Bits(nk);
            W[n.Id] = new Bits(nk);
            T[n.Id] = new HashSet<int>();
            foreach (int k in n.Reads) R[n.Id].Set(k);
            foreach (int k in n.Writes) W[n.Id].Set(k);
            PW[n.Id] = n.ParamWrites;
            foreach (var c in n.Calls)
            {
                if (cut(c.Callee) && !cut(n.Id)) { T[n.Id].Add(c.Callee); continue; }
                callers[c.Callee].Add((n.Id, c));
            }
        }
        var queue = new Queue<int>(Enumerable.Range(0, nn));
        var queued = new bool[nn];
        Array.Fill(queued, true);
        while (queue.Count > 0)
        {
            int m = queue.Dequeue();
            queued[m] = false;
            foreach (var (ci, site) in callers[m])
            {
                bool ch = R[ci].Or(R[m]);
                ch |= W[ci].Or(W[m]);
                foreach (int t in T[m]) ch |= T[ci].Add(t);
                if (PW[m] != 0 && site.ArgRoots != null)
                {
                    for (int p = 0; p < 64 && p < site.ArgRoots.Length; p++)
                    {
                        if ((PW[m] & (1UL << p)) == 0 || site.ArgRoots[p] == null) continue;
                        foreach (int r in site.ArgRoots[p]!)
                        {
                            if (r >= 0)
                            {
                                if (W[ci].Set(r)) { ch = true; Nodes[ci].ResolvedWriteSite.TryAdd(r, site.Loc); }
                                if (Cat.Cats[r] == Deps.Cat.Rng) ch |= R[ci].Set(r);
                            }
                            else
                            {
                                ulong bit = 1UL << (-r - 1);
                                if ((PW[ci] & bit) == 0) { PW[ci] |= bit; ch = true; }
                            }
                        }
                    }
                }
                if (ch && !queued[ci]) { queued[ci] = true; queue.Enqueue(ci); }
            }
        }
        return (R, W, PW, T);
    }

    /// <summary>Nodes reachable from a node through calls (itself included).</summary>
    public HashSet<int> Reach(int from)
    {
        var seen = new HashSet<int> { from };
        var st = new Stack<int>();
        st.Push(from);
        while (st.Count > 0)
            foreach (var c in Nodes[st.Pop()].Calls)
                if (seen.Add(c.Callee)) st.Push(c.Callee);
        return seen;
    }

    /// <summary>A short chain of calls from a node to one that touches the key directly (for reports).</summary>
    public (List<int> Path, Location Site)? Witness(int from, int key, bool write, HashSet<int>? core = null)
    {
        var prev = new Dictionary<int, int> { [from] = -1 };
        var q = new Queue<int>();
        q.Enqueue(from);
        while (q.Count > 0)
        {
            int x = q.Dequeue();
            var n = Nodes[x];
            Location? site = null;
            if (write)
            {
                if (n.WriteSite.TryGetValue(key, out var l1)) site = l1;
                else if (n.ResolvedWriteSite.TryGetValue(key, out var l2)) site = l2;
            }
            else if (n.ReadSite.TryGetValue(key, out var l3)) site = l3;
            if (site != null)
            {
                var path = new List<int>();
                for (int y = x; y >= 0; y = prev[y]) path.Add(y);
                path.Reverse();
                return (path, site);
            }
            foreach (var c in n.Calls)
            {
                var cn = Nodes[c.Callee];
                if (prev.ContainsKey(c.Callee)) continue;
                if (core != null && core.Contains(c.Callee)) continue;
                var set = core != null ? (write ? cn.CWrites : cn.CReads) : (write ? cn.TWrites : cn.TReads);
                if (!set.Get(key)) continue;
                prev[c.Callee] = x;
                q.Enqueue(c.Callee);
            }
        }
        return null;
    }

    // ------------------------------------------------------------------ one method's walk

    sealed class Walker
    {
        readonly Effects fx;
        readonly MethodNode node;
        readonly ISymbol owner;
        readonly Dictionary<ILocalSymbol, List<IOperation>> locals = new(SymbolEqualityComparer.Default);
        readonly Dictionary<ILocalSymbol, HashSet<int>> localRoots = new(SymbolEqualityComparer.Default);
        readonly HashSet<ILocalSymbol> inProgress = new(SymbolEqualityComparer.Default);

        public Walker(Effects fx, MethodNode node)
        {
            this.fx = fx;
            this.node = node;
            owner = node.Symbol;
            CollectLocals(node.Body!);
        }

        Catalog C => fx.Cat;

        public IEnumerable<int> ReturnRoots()
        {
            var acc = new HashSet<int>();
            Returns(node.Body!, acc);
            return acc;
        }

        void Returns(IOperation op, HashSet<int> acc)
        {
            if (op is IAnonymousFunctionOperation or ILocalFunctionOperation) return;
            if (op is IReturnOperation r && r.ReturnedValue != null) acc.UnionWith(Roots(r.ReturnedValue));
            foreach (var ch in op.ChildOperations) Returns(ch, acc);
        }

        public void Run() => Visit(node.Body!);

        // ---- locals

        void CollectLocals(IOperation root)
        {
            foreach (var op in Descend(root))
            {
                switch (op)
                {
                    case IVariableDeclaratorOperation d when d.Initializer != null:
                        AddLocal(d.Symbol, d.Initializer.Value);
                        break;
                    case ISimpleAssignmentOperation a when a.Target is ILocalReferenceOperation lr:
                        AddLocal(lr.Local, a.Value);
                        break;
                    case IForEachLoopOperation fe:
                        foreach (var l in fe.Locals) AddLocal(l, fe.Collection);
                        break;
                    case IDeconstructionAssignmentOperation da:
                        foreach (var lr in Descend(da.Target).OfType<ILocalReferenceOperation>()) AddLocal(lr.Local, da.Value);
                        break;
                    case IArgumentOperation arg when arg.Value is IDeclarationExpressionOperation de
                                                     && de.Expression is ILocalReferenceOperation olr
                                                     && arg.Parent is IInvocationOperation inv && !SimSource.InSource(inv.TargetMethod)
                                                     && inv.Instance != null:
                        AddLocal(olr.Local, inv.Instance); // TryGetValue(key, out var v), TryPop(out var x): an element of the receiver
                        break;
                }
            }
        }

        void AddLocal(ILocalSymbol l, IOperation v)
        {
            if (!locals.TryGetValue(l, out var list)) locals[l] = list = new();
            list.Add(v);
        }

        static IEnumerable<IOperation> Descend(IOperation root)
        {
            var st = new Stack<IOperation>();
            st.Push(root);
            while (st.Count > 0)
            {
                var o = st.Pop();
                yield return o;
                if (o is ILocalFunctionOperation && o != root) continue;
                foreach (var c in o.ChildOperations) st.Push(c);
            }
        }

        HashSet<int> LocalRoots(ILocalSymbol l)
        {
            if (localRoots.TryGetValue(l, out var r)) return r;
            if (!inProgress.Add(l)) return new HashSet<int>();
            var acc = new HashSet<int>();
            if (locals.TryGetValue(l, out var vals))
                foreach (var v in vals) acc.UnionWith(Roots(v));
            inProgress.Remove(l);
            localRoots[l] = acc;
            return acc;
        }

        // ---- roots: which field (or parameter) holds the object an expression evaluates to

        HashSet<int> Roots(IOperation? op)
        {
            var acc = new HashSet<int>();
            if (op == null) return acc;
            switch (op)
            {
                case IFieldReferenceOperation f:
                    if (IsRngState(f.Field)) acc.UnionWith(Roots(f.Instance));
                    else acc.Add(C.Of(f.Field));
                    break;
                case IPropertyReferenceOperation p:
                    if (C.IsAutoProperty(p.Property)) acc.Add(C.Of(p.Property));
                    else if (SimSource.InSource(p.Property) && p.Property.GetMethod != null)
                        acc.UnionWith(Subst(p.Property.GetMethod, p.Arguments));
                    else if (p.Property.IsIndexer || p.Property.Name is "Values" or "Keys" or "Value" or "Span")
                        acc.UnionWith(Roots(p.Instance));
                    break;
                case IArrayElementReferenceOperation a: acc.UnionWith(Roots(a.ArrayReference)); break;
                case IInlineArrayAccessOperation ia: acc.UnionWith(Roots(ia.Instance)); break;
                case IInvocationOperation i:
                    if (SimSource.InSource(i.TargetMethod)) acc.UnionWith(Subst(i.TargetMethod, i.Arguments));
                    else if (Views.Contains(i.TargetMethod.Name))
                        acc.UnionWith(i.Instance != null ? Roots(i.Instance) : i.Arguments.Length > 0 ? Roots(i.Arguments[0].Value) : acc);
                    break;
                case ILocalReferenceOperation l: acc.UnionWith(LocalRoots(l.Local)); break;
                case IParameterReferenceOperation pr:
                    if (SymbolEqualityComparer.Default.Equals(pr.Parameter.ContainingSymbol, owner) && pr.Parameter.Ordinal < 64)
                        acc.Add(-1 - pr.Parameter.Ordinal);
                    break;
                case IConversionOperation c: acc.UnionWith(Roots(c.Operand)); break;
                case IConditionalOperation c when c.WhenFalse != null:
                    acc.UnionWith(Roots(c.WhenTrue));
                    acc.UnionWith(Roots(c.WhenFalse));
                    break;
                case ICoalesceOperation c:
                    acc.UnionWith(Roots(c.Value));
                    acc.UnionWith(Roots(c.WhenNull));
                    break;
                case IConditionalAccessOperation ca: acc.UnionWith(Roots(ca.WhenNotNull)); break;
                case IConditionalAccessInstanceOperation:
                    for (var p = op.Parent; p != null; p = p.Parent)
                        if (p is IConditionalAccessOperation ca2) { acc.UnionWith(Roots(ca2.Operation)); break; }
                    break;
                case ISimpleAssignmentOperation a: acc.UnionWith(Roots(a.Value)); break;
                case ICoalesceAssignmentOperation ca: acc.UnionWith(Roots(ca.Target)); acc.UnionWith(Roots(ca.Value)); break;
                case IObjectCreationOperation oc when SymbolEqualityComparer.Default.Equals(oc.Type?.OriginalDefinition, C.RngType):
                    acc.Add(fx.LocalStream);
                    break;
                case ISwitchExpressionOperation sw:
                    foreach (var arm in sw.Arms) acc.UnionWith(Roots(arm.Value));
                    break;
            }
            return acc;
        }

        /// <summary>A sim method's returned roots, with its parameters replaced by the arguments' roots.</summary>
        HashSet<int> Subst(IMethodSymbol m, IEnumerable<IArgumentOperation> args)
        {
            var acc = new HashSet<int>();
            HashSet<int>[]? argRoots = null;
            foreach (int t in fx.Targets(m))
                foreach (int r in fx.Nodes[t].ReturnRoots)
                {
                    if (r >= 0) { acc.Add(r); continue; }
                    argRoots ??= ArgRootsOf(m, args);
                    int p = -r - 1;
                    if (p < argRoots.Length) acc.UnionWith(argRoots[p]);
                }
            return acc;
        }

        HashSet<int>[] ArgRootsOf(IMethodSymbol m, IEnumerable<IArgumentOperation> args)
        {
            var res = new HashSet<int>[Math.Max(m.Parameters.Length, 1)];
            for (int i = 0; i < res.Length; i++) res[i] = new HashSet<int>();
            foreach (var a in args)
                if (a.Parameter != null && a.Parameter.Ordinal < res.Length)
                    res[a.Parameter.Ordinal].UnionWith(Roots(a.Value));
            return res;
        }

        bool IsRngState(IFieldSymbol f) =>
            SymbolEqualityComparer.Default.Equals(f.ContainingType?.OriginalDefinition, C.RngType);

        // ---- access modes

        [Flags] enum Mode { None = 0, Read = 1, Write = 2 }

        static Mode ModeOf(IOperation r)
        {
            var p = r.Parent;
            switch (p)
            {
                case ISimpleAssignmentOperation sa when sa.Target == r: return sa.IsRef ? Mode.Read | Mode.Write : Mode.Write;
                case ICompoundAssignmentOperation ca when ca.Target == r: return Mode.Read | Mode.Write;
                case ICoalesceAssignmentOperation co when co.Target == r: return Mode.Read | Mode.Write;
                case IIncrementOrDecrementOperation: return Mode.Read | Mode.Write;
                case IArgumentOperation a:
                    return a.Parameter?.RefKind switch
                    {
                        RefKind.Out => Mode.Write,
                        RefKind.Ref => Mode.Read | Mode.Write,
                        _ => Mode.Read,
                    };
                case ITupleOperation:
                    for (IOperation? x = p, prev = r; x != null; prev = x, x = x.Parent)
                    {
                        if (x is IDeconstructionAssignmentOperation da) return da.Target == prev ? Mode.Write : Mode.Read;
                        if (x is not ITupleOperation) break;
                    }
                    return Mode.Read;
                case IVariableInitializerOperation vi when vi.Parent is IVariableDeclaratorOperation d && d.Symbol.IsRef:
                    return d.Symbol.RefKind == RefKind.RefReadOnly ? Mode.Read : Mode.Read | Mode.Write;
                case IReturnOperation:
                    // A ref return hands the place to the caller, who may write it: counted at the caller.
                    return Mode.Read;
            }
            return Mode.Read;
        }

        void Read(int k, IOperation at)
        {
            if (k < 0 || C.Cats[k] == Deps.Cat.Plumbing) return;
            if (node.Reads.Add(k)) node.ReadSite[k] = at.Syntax.GetLocation();
        }

        void Write(int k, IOperation at)
        {
            if (k < 0) { node.ParamWrites |= 1UL << (-k - 1); return; }
            if (C.Cats[k] == Deps.Cat.Plumbing) return;
            if (node.Writes.Add(k)) node.WriteSite[k] = at.Syntax.GetLocation();
            node.AllWrites.Add((k, at.Syntax.GetLocation(), OpOf(at)));
        }

        static string OpOf(IOperation at) => at.Parent switch
        {
            ISimpleAssignmentOperation sa when sa.Target == at => "=",
            ICompoundAssignmentOperation ca when ca.Target == at => ca.OperatorKind switch
            {
                BinaryOperatorKind.Add => "+=", BinaryOperatorKind.Subtract => "-=", BinaryOperatorKind.Multiply => "*=",
                BinaryOperatorKind.Divide => "/=", _ => "op=",
            },
            ICoalesceAssignmentOperation => "??=",
            IIncrementOrDecrementOperation id => id.Kind == OperationKind.Increment ? "++" : "--",
            IArgumentOperation => "ref",
            _ => at is IInvocationOperation inv ? inv.TargetMethod.Name : at.Kind.ToString(),
        };

        void WriteRoots(HashSet<int> roots, IOperation at)
        {
            foreach (int r in roots) Write(r, at);
        }

        void Draw(HashSet<int> roots, IOperation at)
        {
            if (roots.Count == 0) { Write(fx.UnknownStream, at); Read(fx.UnknownStream, at); return; }
            foreach (int r in roots)
            {
                Write(r, at);
                if (r >= 0) Read(r, at);
            }
        }

        // ---- the walk

        void Visit(IOperation op)
        {
            if (node.Skip != null && node.Skip.Contains(op)) return;
            switch (op)
            {
                case ILocalFunctionOperation when op != node.Body:
                    return; // a node of its own
                case IFieldReferenceOperation f:
                {
                    var mode = ModeOf(f);
                    if (IsRngState(f.Field))
                    {
                        var roots = Roots(f.Instance);
                        if (roots.Count == 0) roots.Add(fx.UnknownStream);
                        foreach (int r in roots)
                        {
                            if ((mode & Mode.Read) != 0) Read(r, f);
                            if ((mode & Mode.Write) != 0) Write(r, f);
                        }
                        // the instance (State.Rng) is visited below as a read of the stream's field: fine
                        break;
                    }
                    int k = C.Of(f.Field);
                    if ((mode & Mode.Read) != 0) Read(k, f);
                    if ((mode & Mode.Write) != 0) Write(k, f);
                    break;
                }
                case IPropertyReferenceOperation p:
                {
                    var mode = ModeOf(p);
                    if (C.IsAutoProperty(p.Property))
                    {
                        int k = C.Of(p.Property);
                        if ((mode & Mode.Read) != 0) Read(k, p);
                        if ((mode & Mode.Write) != 0) Write(k, p);
                    }
                    else if (SimSource.InSource(p.Property))
                    {
                        if ((mode & Mode.Read) != 0 && p.Property.GetMethod != null) Call(p.Property.GetMethod, p.Arguments, p, false);
                        if ((mode & Mode.Write) != 0 && p.Property.SetMethod != null) Call(p.Property.SetMethod, p.Arguments, p, false);
                        if ((mode & Mode.Write) != 0 && p.Property.SetMethod == null && p.Property.ReturnsByRef)
                            WriteRoots(Roots(p), p);
                    }
                    else if ((mode & Mode.Write) != 0)
                        WriteRoots(Roots(p.Instance), p); // list[i] = x, dict[k] = v, span[i] += x
                    break;
                }
                case IArrayElementReferenceOperation a:
                    if ((ModeOf(a) & Mode.Write) != 0) WriteRoots(Roots(a.ArrayReference), a);
                    break;
                case IInlineArrayAccessOperation ia:
                    if ((ModeOf(ia) & Mode.Write) != 0) WriteRoots(Roots(ia.Instance), ia);
                    break;
                case ILocalReferenceOperation l when l.Local.IsRef:
                    if ((ModeOf(l) & Mode.Write) != 0) WriteRoots(LocalRoots(l.Local), l);
                    break;
                case IInvocationOperation inv:
                {
                    var m = inv.TargetMethod;
                    if (m.MethodKind == MethodKind.DelegateInvoke)
                    {
                        // A delegate held in a table of the schedule (Step.Run, Handler.Run): the call reaches every entry.
                        ISymbol? held = inv.Instance switch { IPropertyReferenceOperation pr => pr.Property, IFieldReferenceOperation fr => fr.Field, _ => null };
                        if (held != null && fx.DelegateMembers.TryGetValue(held.OriginalDefinition, out var entries))
                        {
                            foreach (int t in entries)
                                node.Calls.Add(new CallSite { Callee = t, Loc = inv.Syntax.GetLocation(), ViaDelegate = true });
                            break;
                        }
                        // A hook table filled by reflection from an attribute ([RealmHook]): the call reaches every
                        // attributed method with the delegate's shape. Any other delegate is listed as a limit.
                        var hooks = fx.HookTargets(m.ContainingType);
                        if (hooks.Count > 0)
                            foreach (int t in hooks)
                                node.Calls.Add(new CallSite { Callee = t, Loc = inv.Syntax.GetLocation(), ViaDelegate = true });
                        else node.DelegateInvokes.Add(inv.Syntax.GetLocation());
                        break;
                    }
                    if (!m.IsStatic && SymbolEqualityComparer.Default.Equals(m.ContainingType?.OriginalDefinition, C.RngType))
                    {
                        Draw(Roots(inv.Instance), inv);
                        break;
                    }
                    if (SimSource.InSource(m))
                    {
                        Call(m, inv.Arguments, inv, false);
                        if ((ModeOf(inv) & Mode.Write) != 0 && (m.ReturnsByRef)) WriteRoots(Roots(inv), inv);
                        break;
                    }
                    // A library method: a mutator writes its receiver (or first argument); a destination argument is written.
                    if (Mutators.Contains(m.Name))
                    {
                        if (inv.Instance != null) WriteRoots(Roots(inv.Instance), inv);
                        else if (inv.Arguments.Length > 0) WriteRoots(Roots(inv.Arguments[0].Value), inv);
                    }
                    foreach (var a in inv.Arguments)
                        if (a.Parameter != null && (a.Parameter.Name.StartsWith("dest", StringComparison.OrdinalIgnoreCase)
                                                    || a.Parameter.Name == "array" && m.Name == "CopyTo"))
                            WriteRoots(Roots(a.Value), inv);
                    if (m.Name == "CopyTo" && inv.Arguments.Length > 0 && inv.Instance != null)
                        WriteRoots(Roots(inv.Arguments[0].Value), inv);
                    break;
                }
                case IMethodReferenceOperation mr:
                    if (SimSource.InSource(mr.Method)) Call(mr.Method, Array.Empty<IArgumentOperation>(), mr, true);
                    break;
                case IObjectCreationOperation oc:
                    if (oc.Constructor != null && SimSource.InSource(oc.Constructor)) Call(oc.Constructor, oc.Arguments, oc, false);
                    break;
            }
            foreach (var ch in op.ChildOperations) Visit(ch);
        }

        void Call(IMethodSymbol m, IEnumerable<IArgumentOperation> args, IOperation at, bool viaDelegate)
        {
            HashSet<int>?[]? argRoots = null;
            if (!viaDelegate && m.Parameters.Length > 0)
            {
                argRoots = new HashSet<int>?[Math.Min(m.Parameters.Length, 64)];
                foreach (var a in args)
                {
                    if (a.Parameter == null || a.Parameter.Ordinal >= argRoots.Length) continue;
                    if (!RootyType(a.Parameter.Type) && a.Parameter.RefKind == RefKind.None) continue;
                    var r = Roots(a.Value);
                    if (r.Count > 0) (argRoots[a.Parameter.Ordinal] ??= new()).UnionWith(r);
                }
            }
            foreach (int t in viaDelegate ? fx.Targets(m) : fx.Targets(m, args))
                node.Calls.Add(new CallSite { Callee = t, ArgRoots = argRoots, Loc = at.Syntax.GetLocation(), ViaDelegate = viaDelegate });
        }
    }
}
