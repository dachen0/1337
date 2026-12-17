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
    /// and the climate over time came later and are off too (sea_enabled, climate_enabled false), so this is the world the
    /// golden hashes were taken from.</summary>
    public GameData DataNoMarkets => dataNoMarkets ??= GameData.Load(WithDefines(Source, "{ \"markets_enabled\": false, \"sea_enabled\": false, \"climate_enabled\": false }"));

    GameData? dataNoWages, dataNoMarketsNoWages, dataNoWagesNoRoundTwo, dataNoMarketsNoWagesNoRoundTwo;

    /// <summary>
    /// Disease round two's switches, all off (docs/design/disease.md "Round two"). The golden hashes were taken
    /// before it, and the lesser epidemic is endemic from the start, so its stages move every state from day one.
    /// </summary>
    public const string RoundTwoOff =
        "{ \"cohort_immunity\": false, \"present_numbers\": false, \"contact_return\": false, \"controls_by_place\": false }";

    /// <summary>The same world with wages off (wages_enabled false): jobs v1's output and the realm's fixed rent share.</summary>
    public GameData DataNoWages => dataNoWages ??= GameData.Load(WithDefines(Source, "{ \"wages_enabled\": false }"));

    /// <summary>DataNoMarkets with wages off too: the world the golden hashes were taken from, before wages.</summary>
    public GameData DataNoMarketsNoWages => dataNoMarketsNoWages ??= GameData.Load(WithDefines(Source,
        "{ \"markets_enabled\": false, \"sea_enabled\": false, \"climate_enabled\": false, \"wages_enabled\": false }"));

    /// <summary>DataNoWages with disease round two off as well.</summary>
    public GameData DataNoWagesNoRoundTwo => dataNoWagesNoRoundTwo ??= GameData.Load(
        WithDiseaseDefines(WithDefines(Source, "{ \"wages_enabled\": false }"), RoundTwoOff));

    /// <summary>DataNoMarketsNoWages with disease round two off as well: the world the golden hashes were taken from.</summary>
    public GameData DataNoMarketsNoWagesNoRoundTwo => dataNoMarketsNoWagesNoRoundTwo ??= GameData.Load(
        WithDiseaseDefines(WithDefines(Source,
            "{ \"markets_enabled\": false, \"sea_enabled\": false, \"climate_enabled\": false, \"wages_enabled\": false }"), RoundTwoOff));

    /// <summary>The source with one more disease_defines file merged last.</summary>
    public static MemoryDataSource WithDiseaseDefines(IDataSource src, string json)
    {
        var m = new MemoryDataSource(src);
        m.Put("common/disease_defines/99_test.json", System.Text.Encoding.UTF8.GetBytes(json));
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
