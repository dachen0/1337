using Microsoft.CodeAnalysis;

namespace Deps;

/// <summary>What a field is, for the purposes of the graph.</summary>
public enum Cat
{
    /// <summary>A public field of a type reachable from <c>GameState</c>, written to the save.</summary>
    State,
    /// <summary>A field of a saved type that the save leaves out ([JsonIgnore], or not public): a cache inside the state.</summary>
    StateUnsaved,
    /// <summary>An instance field of the engine (Simulation, Ai, helpers): caches, stamps, buffers, never saved.</summary>
    Engine,
    /// <summary>A mutable static field.</summary>
    Static,
    /// <summary>Loaded data (definitions, map, defines): read freely; a write is reported.</summary>
    Data,
    /// <summary>A random stream (a field of type Rng): a draw reads and writes it.</summary>
    Rng,
    /// <summary>A handle every method holds (Simulation.State, .Data, .Ai, Ai.sim): not a dependency.</summary>
    Plumbing,
}

/// <summary>Interns field keys ("Type.Field") and knows each one's category and declaration.</summary>
public sealed class Catalog
{
    readonly SimSource src;
    public readonly HashSet<INamedTypeSymbol> Reachable = new(SymbolEqualityComparer.Default);
    public readonly List<string> Keys = new();
    public readonly List<Cat> Cats = new();
    public readonly List<ISymbol?> Decls = new();
    readonly Dictionary<string, int> index = new();
    readonly Dictionary<ISymbol, int> bySymbol = new(SymbolEqualityComparer.Default);
    readonly INamedTypeSymbol rngType, simType, stateType, dataType, aiType;
    readonly HashSet<ISymbol> autoProps = new(SymbolEqualityComparer.Default);

    public Catalog(SimSource src)
    {
        this.src = src;
        rngType = src.Type("Sim.Rng");
        simType = src.Type("Sim.Simulation");
        stateType = src.Type("Sim.State.GameState");
        dataType = src.Type("Sim.Data.GameData");
        aiType = src.Type("Sim.Ai");
        Walk(stateType);
        foreach (var t in AllTypes(src.Compilation.Assembly.GlobalNamespace))
            foreach (var f in t.GetMembers().OfType<IFieldSymbol>())
                if (f.AssociatedSymbol is IPropertySymbol p) autoProps.Add(p);
    }

    public INamedTypeSymbol RngType => rngType;
    public INamedTypeSymbol SimType => simType;
    public INamedTypeSymbol AiType => aiType;

    public static IEnumerable<INamedTypeSymbol> AllTypes(INamespaceSymbol ns)
    {
        foreach (var m in ns.GetMembers())
        {
            if (m is INamespaceSymbol n) foreach (var t in AllTypes(n)) yield return t;
            else if (m is INamedTypeSymbol t)
            {
                yield return t;
                foreach (var nt in Nested(t)) yield return nt;
            }
        }
        static IEnumerable<INamedTypeSymbol> Nested(INamedTypeSymbol t)
        {
            foreach (var n in t.GetTypeMembers())
            {
                yield return n;
                foreach (var nn in Nested(n)) yield return nn;
            }
        }
    }

    void Walk(ITypeSymbol t)
    {
        switch (t)
        {
            case IArrayTypeSymbol a: Walk(a.ElementType); return;
            case INamedTypeSymbol n:
                foreach (var ta in n.TypeArguments) Walk(ta);
                if (!SimSource.InSource(n) || n.TypeKind == TypeKind.Enum) return;
                if (!Reachable.Add(n.OriginalDefinition)) return;
                for (var b = n.BaseType; b != null; b = b.BaseType) Walk(b);
                foreach (var m in n.GetMembers())
                {
                    if (m.IsStatic) continue;
                    if (m is IFieldSymbol f) Walk(f.Type);
                    else if (m is IPropertySymbol p && !p.IsIndexer) Walk(p.Type);
                }
                // Subtypes held through a base (records of a hierarchy): every source type deriving from a reachable one.
                foreach (var st in AllTypes(src.Compilation.Assembly.GlobalNamespace))
                    for (var b = st.BaseType; b != null; b = b.BaseType)
                        if (SymbolEqualityComparer.Default.Equals(b.OriginalDefinition, n.OriginalDefinition)) { Walk(st); break; }
                return;
        }
    }

    public bool IsAutoProperty(IPropertySymbol p) => autoProps.Contains(p.OriginalDefinition);

    public static string TypeName(ITypeSymbol t) =>
        t.ContainingType != null ? TypeName(t.ContainingType) + "." + t.Name : t.Name;

    static bool Ignored(ISymbol m) => m.GetAttributes().Any(a =>
        a.AttributeClass?.Name == "JsonIgnoreAttribute" && a.NamedArguments.All(na => na.Key != "Condition"));

    /// <summary>The key of a field or auto-property, interned; -1 for one that is not tracked.</summary>
    public int Of(ISymbol member)
    {
        member = member.OriginalDefinition;
        if (bySymbol.TryGetValue(member, out int k)) return k;
        var type = member.ContainingType;
        ITypeSymbol valueType = member is IFieldSymbol f ? f.Type : ((IPropertySymbol)member).Type;
        bool isConst = member is IFieldSymbol { IsConst: true };
        Cat cat;
        if (isConst || type == null || !SimSource.InSource(type)) cat = Cat.Plumbing;
        else if (SymbolEqualityComparer.Default.Equals(valueType.OriginalDefinition, rngType)) cat = Cat.Rng;
        else if (member.IsStatic)
            cat = member is IFieldSymbol { IsReadOnly: true } && !Mutable(valueType) ? Cat.Plumbing : Cat.Static;
        else if (Reachable.Contains(type.OriginalDefinition))
            cat = member.DeclaredAccessibility == Accessibility.Public && !Ignored(member) ? Cat.State : Cat.StateUnsaved;
        else if (type.ContainingNamespace?.ToDisplayString() is "Sim.Data" or "Sim.Map" || IsDataType(type)) cat = Cat.Data;
        else if (IsPlumbingType(valueType)) cat = Cat.Plumbing;
        else cat = Cat.Engine;
        string key = TypeName(type!) + "." + member.Name;
        if (!index.TryGetValue(key, out k))
        {
            k = Keys.Count;
            Keys.Add(key);
            Cats.Add(cat);
            Decls.Add(member);
            index[key] = k;
        }
        bySymbol[member] = k;
        return k;
    }

    /// <summary>The key of a random stream held in the given field (its own key, category Rng).</summary>
    public int Intern(string key, Cat cat)
    {
        if (index.TryGetValue(key, out int k)) return k;
        k = Keys.Count;
        Keys.Add(key);
        Cats.Add(cat);
        Decls.Add(null);
        index[key] = k;
        return k;
    }

    public int Find(string key) => index.TryGetValue(key, out int k) ? k : -1;

    bool IsDataType(INamedTypeSymbol t)
    {
        for (var x = t; x != null; x = x.ContainingType)
            if (SymbolEqualityComparer.Default.Equals(x.OriginalDefinition, dataType)) return true;
        return false;
    }

    bool IsPlumbingType(ITypeSymbol t) =>
        SymbolEqualityComparer.Default.Equals(t.OriginalDefinition, simType)
        || SymbolEqualityComparer.Default.Equals(t.OriginalDefinition, stateType)
        || SymbolEqualityComparer.Default.Equals(t.OriginalDefinition, dataType)
        || SymbolEqualityComparer.Default.Equals(t.OriginalDefinition, aiType)
        || t.ContainingNamespace?.ToDisplayString() is "Sim.Data" or "Sim.Map";

    static bool Mutable(ITypeSymbol t) =>
        t is IArrayTypeSymbol || (t is INamedTypeSymbol n && n.AllInterfaces.Any(i => i.Name is "ICollection" or "ICollection`1" || i.MetadataName == "ICollection`1"));

    public string Describe(int k) => $"{Keys[k]} [{Cats[k]}]";
}
