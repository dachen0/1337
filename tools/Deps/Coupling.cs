using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Deps;

/// <summary>The real coupling table: per file, what of other files it uses and who uses it.</summary>
public static class Coupling
{
    static readonly (string Prefix, string System)[] Map =
    {
        ("AiCampaign", "Ai"), ("AiDisputes", "Ai"), ("AiSea", "Ai"), ("Ai", "Ai"),
        ("Alerts", "Chronicle"), ("Annals", "Chronicle"), ("Chronicle", "Chronicle"),
        ("Assemblies", "Assemblies"), ("Business", "Business"), ("HolderTermsKind", "Realm"),
        ("CharacterIndex", "Characters"), ("Characters", "Characters"), ("MarriageIndex", "Characters"),
        ("ProvinceClaims", "Claims"), ("Claims", "Claims"), ("Climate", "Climate"), ("Commitments", "Court"), ("CourtStep4", "Court"),
        ("CounselLog", "Court"), ("Counsel", "Court"), ("PeaceDecision", "Diplomacy"), ("Diplomacy", "Diplomacy"), ("Disputes", "Diplomacy"),
        ("Relations", "Diplomacy"), ("Disease", "Disease"), ("Economy", "Economy"), ("Jobs", "Economy"), ("Family", "Family"),
        ("Finance", "Finance"), ("FoodAccount", "Harvest"), ("Harvest", "Harvest"), ("Founding", "Frontiers"), ("FrontierShadow", "Frontiers"),
        ("Geography", "Geography"), ("Institutions", "Structures"), ("Interests", "Structures"), ("Pressures", "Structures"),
        ("KnownWorld", "KnownWorld"), ("Markets", "Markets"), ("Military", "Military"), ("Movements", "Military"), ("Campaign", "Military"),
        ("Money", "Money"), ("Musters", "Armies"), ("Companies", "Armies"), ("Parallelism", "Core"), ("PopulationAccount", "Population"),
        ("Persons", "Persons"), ("Production", "Production"), ("Prospect", "Prospect"), ("Realm", "Realm"), ("Sea", "Sea"),
        ("Settlement", "Settlement"), ("StartHistory", "StartHistory"), ("Succession", "Succession"), ("Technique", "Technique"),
        ("Ties", "Ties"), ("Wages", "Wages"), ("Wealth", "Wealth"), ("WarStakes", "WarMotives"), ("WarOccasions", "WarMotives"),
    };

    static readonly Dictionary<string, string> StateFileSystem = new()
    {
        ["Armies"] = "Armies", ["Assemblies"] = "Assemblies", ["Business"] = "Business", ["Campaign"] = "Military", ["Characters"] = "Characters",
        ["Chronicle"] = "Chronicle", ["Climate"] = "Climate", ["Commitments"] = "Court", ["Diplomacy"] = "Diplomacy", ["Epidemics"] = "Disease",
        ["Family"] = "Family", ["Finance"] = "Finance", ["Frontiers"] = "Frontiers", ["GameState"] = "(shared)", ["KnownWorld"] = "KnownWorld",
        ["Ledger"] = "Chronicle", ["Markets"] = "Markets", ["Money"] = "Money", ["Persons"] = "Persons", ["Production"] = "Production",
        ["ProvinceClaim"] = "Claims", ["Realm"] = "Realm", ["Sea"] = "Sea", ["Settlement"] = "Settlement", ["Structures"] = "Structures",
        ["Succession"] = "Succession", ["Techniques"] = "Technique", ["Wages"] = "Wages", ["Wealth"] = "Wealth", ["Ties"] = "Ties",
    };

    public static string SystemOf(string file)
    {
        string name = Path.GetFileNameWithoutExtension(file);
        if (file.StartsWith("sim/Systems/"))
            foreach (var (p, s) in Map) if (name.StartsWith(p, StringComparison.Ordinal)) return s;
        if (file.StartsWith("sim/State/")) return StateFileSystem.TryGetValue(name, out var s2) ? s2 : name;
        if (file.StartsWith("sim/Generation/")) return "Generation";
        if (file.StartsWith("sim/Data/") || file.StartsWith("sim/Map/")) return "Data";
        if (file.StartsWith("sim/Stats/")) return "Stats";
        return "Core";
    }

    public static string Report(Analysis a, Dictionary<string, object> json)
    {
        var src = a.Src;
        var cat = a.Fx.Cat;
        var sim = cat.SimType;
        var ai = cat.AiType;
        // uses[file] = distinct members of Simulation/Ai declared in another file
        var uses = new Dictionary<string, HashSet<ISymbol>>();
        var lines = new Dictionary<string, int>();
        foreach (var tree in src.Trees.Skip(1))
        {
            string file = tree.FilePath;
            lines[file] = tree.GetText().Lines.Count;
            var model = src.Model(tree);
            var set = uses[file] = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                if (node is not SimpleNameSyntax) continue;
                var sym = model.GetSymbolInfo(node).Symbol;
                if (sym == null || sym is ITypeSymbol || sym is INamespaceSymbol || sym is ILocalSymbol || sym is IParameterSymbol) continue;
                var ct = sym.ContainingType?.OriginalDefinition;
                if (ct == null) continue;
                if (!SymbolEqualityComparer.Default.Equals(ct, sim) && !SymbolEqualityComparer.Default.Equals(ct, ai)) continue;
                if (sym is IMethodSymbol { MethodKind: MethodKind.LocalFunction }) continue;
                var decl = SimSource.FileOf(sym.OriginalDefinition);
                if (decl == "?" || decl == file) continue;
                set.Add(sym.OriginalDefinition);
            }
        }
        // foreign state: fields of a state type declared in another system's state file, written or read directly
        var stateFileOf = new Dictionary<int, string>();
        string StateSys(int k)
        {
            if (!stateFileOf.TryGetValue(k, out var s))
                stateFileOf[k] = s = cat.Decls[k]?.ContainingType is { } t ? SystemOf(SimSource.FileOf(t)) : "?";
            return s;
        }
        var fWrites = new Dictionary<string, HashSet<int>>();
        var fReads = new Dictionary<string, HashSet<int>>();
        var sharedWrites = new Dictionary<string, HashSet<int>>();
        foreach (var n in a.Fx.Nodes.Where(n => !n.Pseudo))
        {
            string sys = SystemOf(n.File);
            foreach (int k in n.Writes.Where(k => cat.Cats[k] == Cat.State))
            {
                string o = StateSys(k);
                if (o == "(shared)") Get(sharedWrites, n.File).Add(k);
                else if (o != sys) Get(fWrites, n.File).Add(k);
            }
            foreach (int k in n.Reads.Where(k => cat.Cats[k] == Cat.State))
            {
                string o = StateSys(k);
                if (o != "(shared)" && o != sys) Get(fReads, n.File).Add(k);
            }
        }
        var inbound = new Dictionary<string, HashSet<string>>();
        var inboundPrivate = new Dictionary<string, HashSet<string>>();
        foreach (var (f, set) in uses)
            foreach (var m in set)
            {
                string d = SimSource.FileOf(m);
                Get(inbound, d).Add(f);
                if (m.DeclaredAccessibility == Accessibility.Private) Get(inboundPrivate, d).Add(f);
            }
        var files = uses.Keys.Where(f => f.StartsWith("sim/Systems/") || f is "sim/Simulation.cs" or "sim/Commands.cs" or "sim/Invariants.cs" or "sim/SaveGame.cs").ToList();
        var rows = files.Select(f => new
        {
            file = f.Replace("sim/", ""),
            system = SystemOf(f),
            lines = lines[f],
            uses = uses[f].Count,
            usesPrivate = uses[f].Count(m => m.DeclaredAccessibility == Accessibility.Private),
            usesFiles = uses[f].Select(SimSource.FileOf).Distinct().Count(),
            usesSystems = uses[f].Select(m => SystemOf(SimSource.FileOf(m))).Where(s => s != SystemOf(f)).Distinct().Count(),
            inFiles = inbound.TryGetValue(f, out var i1) ? i1.Count : 0,
            inPrivate = inboundPrivate.TryGetValue(f, out var i2) ? i2.Count : 0,
            inSystems = inbound.TryGetValue(f, out var i3) ? i3.Select(SystemOf).Where(s => s != SystemOf(f)).Distinct().Count() : 0,
            foreignWrites = fWrites.TryGetValue(f, out var w) ? w.Count : 0,
            foreignReads = fReads.TryGetValue(f, out var r) ? r.Count : 0,
            sharedWrites = sharedWrites.TryGetValue(f, out var sw) ? sw.Count : 0,
        }).OrderByDescending(x => x.inPrivate + x.usesPrivate).ThenBy(x => x.file).ToList();
        json["coupling_files"] = rows;
        var sb = new StringBuilder();
        sb.AppendLine("# Coupling: what each file uses of others, and who reaches into it");
        sb.AppendLine();
        sb.AppendLine("*Uses*: distinct members of `Simulation` or `Ai` declared in another file that this file names (of which private: nothing but the partial class makes them reachable). " +
                      "*Reached by*: other files naming a member declared here (of which through a private member). *Foreign state*: fields of state types declared in another system's `sim/State` file that this file's methods write / read directly; " +
                      "*shared*: fields of the shared types of `GameState.cs` (provinces, countries, armies, wars) written. Ranked by private members used plus files reaching in through private members.");
        sb.AppendLine();
        sb.AppendLine("| rank | file | system | lines | uses (private) | in files / systems | reached by files (private) / systems | foreign state W / R | shared W |");
        sb.AppendLine("|---:|---|---|---:|---:|---:|---:|---:|---:|");
        int rank = 0;
        foreach (var x in rows)
            sb.AppendLine($"| {++rank} | {x.file} | {x.system} | {x.lines} | {x.uses} ({x.usesPrivate}) | {x.usesFiles} / {x.usesSystems} | {x.inFiles} ({x.inPrivate}) / {x.inSystems} | {x.foreignWrites} / {x.foreignReads} | {x.sharedWrites} |");
        // by system
        var bySys = files.GroupBy(SystemOf).Select(g =>
        {
            var used = g.SelectMany(f => uses[f]).Where(m => SystemOf(SimSource.FileOf(m)) != g.Key).Distinct(SymbolEqualityComparer.Default).ToList();
            var into = g.SelectMany(f => inbound.TryGetValue(f, out var s) ? s : new()).Select(SystemOf).Where(s => s != g.Key).Distinct().ToList();
            var fw = g.SelectMany(f => fWrites.TryGetValue(f, out var s) ? s : new()).Distinct().ToList();
            return new
            {
                system = g.Key, files = g.Count(), lines = g.Sum(f => lines[f]), usesOther = used.Count,
                usesPrivate = used.Count(m => m!.DeclaredAccessibility == Accessibility.Private),
                usesSystems = used.Select(m => SystemOf(SimSource.FileOf(m!))).Distinct().Count(),
                reachedBy = into.Count, foreignWrites = fw.Count,
                foreignWriteSystems = fw.Select(StateSys).Distinct().OrderBy(x => x).ToList(),
            };
        }).OrderByDescending(x => x.usesPrivate).ToList();
        json["coupling_systems"] = bySys;
        sb.AppendLine();
        sb.AppendLine("## By system");
        sb.AppendLine();
        sb.AppendLine("| system | files | lines | members of other systems used (private) | systems used | systems reaching in | foreign state fields written (owners) |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|---|");
        foreach (var x in bySys)
            sb.AppendLine($"| {x.system} | {x.files} | {x.lines} | {x.usesOther} ({x.usesPrivate}) | {x.usesSystems} | {x.reachedBy} | {x.foreignWrites} ({string.Join(", ", x.foreignWriteSystems)}) |");
        return sb.ToString();
    }

    static HashSet<T> Get<T>(Dictionary<string, HashSet<T>> d, string k)
    {
        if (!d.TryGetValue(k, out var s)) d[k] = s = new HashSet<T>();
        return s;
    }
}
