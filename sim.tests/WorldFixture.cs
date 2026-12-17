using System.Linq;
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
    /// and the climate over time came later and are off too (sea_enabled, climate_enabled false), and so are persons (a
    /// shadow: PersonsTests), so this is the world the golden hashes were taken from.</summary>
    public GameData DataNoMarkets => dataNoMarkets ??= GameData.Load(NoPersons(WithDefines(Source, NoMarketsDefines)));
    const string NoMarketsDefines = "{ \"markets_enabled\": false, \"sea_enabled\": false, \"climate_enabled\": false }";

    /// <summary>Persons off (a shadow whose records are hashed when on): every variant below that a pinned hash is taken
    /// from goes through this, since the pins predate persons.</summary>
    static MemoryDataSource NoPersons(IDataSource src) => PersonsTests.WithPersons(src, PersonsTests.Off);

    /// <summary>The same world with assemblies off (common/assemblies rules "enabled" false): the realm's war rate as before.</summary>
    public GameData DataNoAssemblies => dataNoAssemblies ??= GameData.Load(NoPersons(WithFile(Source, "common/assemblies/99_test_off.json", AssembliesOff)));
    /// <summary>Assemblies and the climate over time (which came after them in realism) off: the world of the golden hashes.</summary>
    public GameData DataNoAssembliesNoClimate => dataNoAssembliesNoClimate ??=
        GameData.Load(NoPersons(WithFile(WithDefines(Source, "{ \"climate_enabled\": false }"), "common/assemblies/99_test_off.json", AssembliesOff)));
    GameData? dataNoAssembliesNoClimate;
    /// <summary>Markets and assemblies off: the code paths the markets-off golden hashes were taken on.</summary>
    public GameData DataNoMarketsNoAssemblies => dataNoMarketsNoAssemblies ??=
        GameData.Load(NoPersons(WithFile(WithDefines(Source, NoMarketsDefines), "common/assemblies/99_test_off.json", AssembliesOff)));
    GameData? dataNoAssemblies, dataNoMarketsNoAssemblies;
    public const string AssembliesOff = "{ \"rules\": { \"enabled\": false } }";

    /// <summary>The source with one more file (merged last in its folder).</summary>
    public static MemoryDataSource WithFile(IDataSource src, string path, string json)
    {
        var m = new MemoryDataSource(src);
        m.Put(path, System.Text.Encoding.UTF8.GetBytes(json));
        return m;
    }

    GameData? dataNoWages, dataNoMarketsNoWages, dataNoMarketsNoWagesNoRoundTwo;

    /// <summary>
    /// Disease round two's switches, all off (docs/design/disease.md "Round two"). The golden hashes were taken
    /// before it, and the lesser epidemic is endemic from the start, so its stages move every state from day one.
    /// </summary>
    public const string RoundTwoOff =
        "{ \"cohort_immunity\": false, \"present_numbers\": false, \"contact_return\": false, " +
        "\"controls_by_place\": false, \"own_random_stream\": false }";

    /// <summary>The same world with wages off (wages_enabled false): jobs v1's output and the realm's fixed rent share.
    /// Armies by source are off too (armies_enabled false): the golden hashes predate them.
    /// Persons are off too (a shadow: PersonsTests), as in the worlds the golden hashes were taken from.</summary>
    public GameData DataNoWages => dataNoWages ??= GameData.Load(PersonsTests.WithPersons(WithDefines(Source, "{ \"wages_enabled\": false, \"armies_enabled\": false }"), PersonsTests.Off));

    /// <summary>DataNoMarkets with wages off too: the world the golden hashes were taken from, before wages (and before
    /// persons, which are off).</summary>
    public GameData DataNoMarketsNoWages => dataNoMarketsNoWages ??= GameData.Load(PersonsTests.WithPersons(WithDefines(Source,
        "{ \"markets_enabled\": false, \"sea_enabled\": false, \"climate_enabled\": false, \"wages_enabled\": false, \"armies_enabled\": false }"), PersonsTests.Off));

    GameData? dataNoMarketsNoWagesNoAssemblies, dataNoAssembliesNoClimateNoWages;

    /// <summary>DataNoMarketsNoWages with assemblies off too (the markets golden hashes predate both).</summary>
    public GameData DataNoMarketsNoWagesNoAssemblies => dataNoMarketsNoWagesNoAssemblies ??= GameData.Load(NoPersons(WithFile(WithDefines(Source,
        "{ \"markets_enabled\": false, \"sea_enabled\": false, \"climate_enabled\": false, \"wages_enabled\": false, \"armies_enabled\": false }"), "common/assemblies/99_test_off.json", AssembliesOff)));

    /// <summary>Assemblies, the climate over time, wages and money off: the world of realism's climate-off golden hashes.</summary>
    public GameData DataNoAssembliesNoClimateNoWages => dataNoAssembliesNoClimateNoWages ??= GameData.Load(NoPersons(WithFile(WithDefines(Source,
        "{ \"climate_enabled\": false, \"wages_enabled\": false, \"armies_enabled\": false, \"money_enabled\": false }"), "common/assemblies/99_test_off.json", AssembliesOff)));

    /// <summary>
    /// The systems that are on by default and came later than the golden pins, in the order they landed on main, each
    /// with the defines member that switches it off. A new system adds its line here and nowhere else. Persons and
    /// assemblies are switched off by files (PersonsTests.Off, AssembliesOff).
    /// </summary>
    static readonly (string Name, string Off)[] Landed =
    {
        ("know_how", "\"know_how_enabled\": false"),
        ("armies", "\"armies_enabled\": false"),
        ("money", "\"money_enabled\": false"),
        ("settlement", "\"settlement_enabled\": false"),
        ("disease_round_two", "\"disease_round_two_enabled\": false"),
        ("frontiers", "\"frontiers_enabled\": false"),
        ("disease_sailed_links", "\"disease_sailed_links_enabled\": false"),
        ("war_rate", "\"war_rate_ends_with_peace\": false"),
        ("disease_trodden_links", "\"disease_trodden_links_enabled\": false"),
        ("disease_town_country", "\"disease_town_country_enabled\": false"),
        ("disease_carrier", "\"disease_carrier_enabled\": false"),   // off in the base game for now; the line is ready for when it is on
    };

    /// <summary>All of them off: every test that pins an older hash appends this to its own switches.</summary>
    public static readonly string LaterOff = OffFrom(Landed[0].Name);

    /// <summary>
    /// The named system and every one that landed after it, off: for a system's own "off, the state is as it was before
    /// this system" test, whose pins were taken when the later ones did not exist.
    /// </summary>
    public static string OffFrom(string name)
    {
        int i = System.Array.FindIndex(Landed, x => x.Name == name);
        if (i < 0) throw new System.ArgumentException($"no system '{name}' in WorldFixture.Landed");
        return string.Join(", ", Landed.Skip(i).Select(x => x.Off));
    }

    /// <summary>
    /// DataNoMarketsNoWagesNoAssemblies with disease round two off as well: the world the markets golden hashes were
    /// taken from. Every system that came after those hashes is off here — markets, the sea, the climate over time,
    /// wages, assemblies, persons and round two — so the values stay exactly as they were pinned.
    /// </summary>
    public GameData DataNoMarketsNoWagesNoRoundTwo => dataNoMarketsNoWagesNoRoundTwo ??= GameData.Load(
        NoPersons(WithFile(WithDefines(Source,
            "{ \"markets_enabled\": false, \"sea_enabled\": false, \"climate_enabled\": false, \"wages_enabled\": false, " + LaterOff + " }"),
            "common/assemblies/99_test_off.json", AssembliesOff)));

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
