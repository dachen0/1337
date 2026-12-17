using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Deps;

/// <summary>
/// The simulation's sources compiled in memory with Roslyn, as <c>sim/Sim.csproj</c> compiles them (net10.0, implicit
/// usings, nullable, the latest language version), against the reference assemblies of the running runtime.
/// </summary>
public sealed class SimSource
{
    public readonly string Root;
    public readonly CSharpCompilation Compilation;
    public readonly ImmutableArray<SyntaxTree> Trees;
    readonly Dictionary<SyntaxTree, SemanticModel> models = new();

    public SimSource(string repoRoot)
    {
        Root = Path.GetFullPath(repoRoot);
        string simDir = Path.Combine(Root, "sim");
        var files = Directory.EnumerateFiles(simDir, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();
        var opts = new CSharpParseOptions(LanguageVersion.Preview);
        var trees = new List<SyntaxTree>();
        // The implicit usings of an SDK project (Microsoft.NET.Sdk, ImplicitUsings enable).
        trees.Add(CSharpSyntaxTree.ParseText(
            "global using global::System; global using global::System.Collections.Generic; global using global::System.IO; " +
            "global using global::System.Linq; global using global::System.Net.Http; global using global::System.Threading; " +
            "global using global::System.Threading.Tasks;", opts, path: "<implicit usings>"));
        foreach (var f in files)
            trees.Add(CSharpSyntaxTree.ParseText(File.ReadAllText(f), opts, path: Rel(f)));
        Trees = trees.ToImmutableArray();
        var refs = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(p => MetadataReference.CreateFromFile(p));
        Compilation = CSharpCompilation.Create("Sim", Trees, refs,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable,
                allowUnsafe: true));
    }

    public string Rel(string path) => Path.GetRelativePath(Root, path).Replace('\\', '/');

    public SemanticModel Model(SyntaxTree t)
    {
        lock (models)
        {
            if (!models.TryGetValue(t, out var m)) models[t] = m = Compilation.GetSemanticModel(t);
            return m;
        }
    }

    /// <summary>Compiler errors (there must be none, or the analysis is of a different program).</summary>
    public List<Diagnostic> Errors() =>
        Compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();

    public INamedTypeSymbol Type(string metadataName) =>
        Compilation.GetTypeByMetadataName(metadataName) ?? throw new InvalidOperationException($"no type {metadataName}");

    /// <summary>True if the symbol is declared in the simulation's sources.</summary>
    public static bool InSource(ISymbol s) => s.Locations.Any(l => l.IsInSource);

    public static string FileOf(ISymbol s) => s.Locations.FirstOrDefault(l => l.IsInSource)?.SourceTree?.FilePath ?? "?";

    public static string LineOf(Location l)
    {
        var span = l.GetLineSpan();
        return $"{span.Path}:{span.StartLinePosition.Line + 1}";
    }
}
