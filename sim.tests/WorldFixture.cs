using Sim.Data;
using Sim.Generation;

namespace Sim.Tests;

/// <summary>
/// Generates a small world in memory once per test run, on top of the real content files in data/common,
/// so tests exercise the same pipeline as the game without depending on the committed map.
/// </summary>
public sealed class WorldFixture
{
    public readonly string Root;
    public readonly MemoryDataSource Source;
    public readonly GameData Data;
    GameData? dataNoMarkets;

    /// <summary>The same world with markets off (markets_enabled false): fixed prices, the harvest's own food trade. The sea
    /// came later and is off too (sea_enabled false), so this is the world the golden hashes were taken from.</summary>
    public GameData DataNoMarkets => dataNoMarkets ??= GameData.Load(WithDefines(Source, NoMarketsDefines));
    const string NoMarketsDefines = "{ \"markets_enabled\": false, \"sea_enabled\": false }";

    /// <summary>The same world with assemblies off (common/assemblies rules "enabled" false): the realm's war rate as before.</summary>
    public GameData DataNoAssemblies => dataNoAssemblies ??= GameData.Load(WithFile(Source, "common/assemblies/99_test_off.json", AssembliesOff));
    /// <summary>Markets and assemblies off: the code paths the markets-off golden hashes were taken on.</summary>
    public GameData DataNoMarketsNoAssemblies => dataNoMarketsNoAssemblies ??=
        GameData.Load(WithFile(WithDefines(Source, NoMarketsDefines), "common/assemblies/99_test_off.json", AssembliesOff));
    GameData? dataNoAssemblies, dataNoMarketsNoAssemblies;
    const string AssembliesOff = "{ \"rules\": { \"enabled\": false } }";

    /// <summary>The source with one more file (merged last in its folder).</summary>
    public static MemoryDataSource WithFile(IDataSource src, string path, string json)
    {
        var m = new MemoryDataSource(src);
        m.Put(path, System.Text.Encoding.UTF8.GetBytes(json));
        return m;
    }

    /// <summary>The source with one more defines file merged last.</summary>
    public static MemoryDataSource WithDefines(IDataSource src, string json)
    {
        var m = new MemoryDataSource(src);
        m.Put("common/defines/99_test_defines.json", System.Text.Encoding.UTF8.GetBytes(json));
        return m;
    }

    public WorldFixture()
    {
        Root = FindRoot();
        Source = MakeSource(Root, seed: 7);
        Data = GameData.Load(Source);
    }

    public static MemoryDataSource MakeSource(string root, int seed, IEnumerable<ModInfo>? mods = null)
    {
        var world = WorldGenerator.Generate(new WorldGenOptions
        {
            Seed = seed, Width = 1024, Height = 512, LandProvinces = 260, SeaZones = 30,
            Countries = 18, Cultures = 6, Religions = 3,
        });
        var src = new MemoryDataSource(new LayeredDataSource(Path.Combine(root, "data"), mods));
        foreach (var (path, bytes) in world.Files) src.Put(path, bytes);
        return src;
    }

    public static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "data", "common")) && Directory.Exists(Path.Combine(dir.FullName, "sim")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not find the repository root (folder with data/common and sim/)");
    }
}

[CollectionDefinition("world")]
public class WorldCollection : ICollectionFixture<WorldFixture> { }
