using System.Globalization;
using System.Text;
using System.Text.Json;
using Sim.Data;
using Sim.Map;
using Sim.State;
using Xunit.Abstractions;

namespace Sim.Tests;

/// <summary>
/// Sea passages (sim/Systems/SeaPassages.cs, docs/design/sea_passages.md): who sails where. The generated worlds have
/// no sea data, so they keep the zone count; here a sea climate is written for them to switch passages on, and the
/// globe is checked against the passages the research says were and were not sailed in 1337
/// (worlds/earth/src/sea_passages_1337.json).
/// </summary>
[Collection("world")]
public class SeaPassageTests
{
    readonly WorldFixture w;
    readonly ITestOutputHelper output;

    public SeaPassageTests(WorldFixture fixture, ITestOutputHelper output) { w = fixture; this.output = output; }

    /// <summary>A sea climate for every sea zone of a map: the given wind (from, strength) in every month, no current,
    /// the given ice.</summary>
    static string Climate(MapData map, double? windFrom = 270, double strength = 0.5, double ice = 0)
    {
        var sb = new StringBuilder("[\n");
        bool first = true;
        string W = windFrom is { } f ? f.ToString(CultureInfo.InvariantCulture) : "null";
        string S = strength.ToString(CultureInfo.InvariantCulture), I = ice.ToString(CultureInfo.InvariantCulture);
        foreach (var p in map.Provinces)
        {
            if (!p.Sea) continue;
            if (!first) sb.Append(",\n");
            first = false;
            sb.Append($"{{\"id\":{p.Id},\"wind\":{{\"jan\":[{W},{S}],\"jul\":[{W},{S}]}},\"current\":{{\"jan\":[null,0],\"jul\":[null,0]}},");
            sb.Append("\"months\":[" + string.Join(",", Enumerable.Repeat($"[{W},{S}]", 12)) + "],");
            sb.Append("\"ice\":[" + string.Join(",", Enumerable.Repeat(I, 12)) + "]}");
        }
        return sb.Append("\n]").ToString();
    }

    /// <summary>The boats of every coast made sea-going (the test world's peoples hold no tradition of 1337), so that
    /// its ports are linked.</summary>
    const string LongCoastCraft = """
        { "coast_craft": { "default": true, "days_at_sea": 10, "voyage_days": 30, "km_fair": 150, "km_beam": 120,
          "km_foul": 40, "km_calm": 60, "offshore_days": -1, "max_wind": 0.9 } }
        """;

    static MemoryDataSource WithSea(IDataSource src, MapData map, string? climate = null, string? defines = null, bool longCraft = true)
    {
        var s = WorldFixture.WithFile(src, SeaClimateData.FilePath, climate ?? Climate(map));
        if (longCraft) s = WorldFixture.WithFile(s, "common/sea_traditions/99_test.json", LongCoastCraft);
        if (defines != null) s = WorldFixture.WithDefines(s, defines);
        return s;
    }

    static List<(int A, int B, LinkMode Mode, double Km)> Links(Simulation sim) =>
        sim.MarketLinks.Select(l => (l.A, l.B, l.Mode, Math.Round(l.Km, 6))).ToList();

    [Fact]
    public void TraditionsLoadAndOneIsTheDefault()
    {
        var t = w.Data.SeaTraditions;
        Assert.True(t.Count >= 18, $"{t.Count} traditions");
        Assert.Single(t.All, x => x.Default);
        Assert.Contains(t.All, x => x.Id == "sewn_ship" && x.Merchant && x.OffshoreDays < 0);
        Assert.Contains(t.All, x => x.Id == "knarr" && x.Months.SequenceEqual(new[] { 5, 6, 7, 8, 9 }));
    }

    /// <summary>Every holder and exception names a people of the globe (a misspelt id would silently hold nothing).</summary>
    [Fact]
    public void HoldersArePeoplesOfTheGlobe()
    {
        var root = WorldFixture.FindRoot();
        var ids = new HashSet<string>();
        foreach (var f in Directory.GetFiles(Path.Combine(root, "worlds", "globe", "common", "cultures"), "*.json"))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(f), Json.Doc);
            foreach (var p in doc.RootElement.EnumerateObject()) ids.Add(p.Name);
        }
        var missing = w.Data.SeaTraditions.All.SelectMany(t => t.Holders.Concat(t.Except).Where(c => !ids.Contains(c)).Select(c => $"{t.Id}: {c}")).ToList();
        Assert.True(missing.Count == 0, "not peoples of the globe: " + string.Join(", ", missing));
    }

    /// <summary>Without sea data (the generated worlds), or with the switch off, the links are the zone count's, exactly.</summary>
    [Fact]
    public void WithoutSeaDataOrSwitchedOffTheLinksAreTheZoneCounts()
    {
        var plain = Simulation.NewGame(w.Data, 3);
        Assert.False(plain.SeaPassagesOn);
        var off = Simulation.NewGame(GameData.Load(WithSea(w.Source, w.Data.Map, defines: "{ \"sea_passages_enabled\": false }")), 3);
        Assert.False(off.SeaPassagesOn);
        Assert.Equal(Links(plain), Links(off));
        Assert.Equal(SaveGame.StateHash(plain.State), SaveGame.StateHash(off.State));
        Assert.True(plain.MarketLinks.Count(l => l.Mode == LinkMode.Sea) > 0);
    }

    /// <summary>With sea data, the links are the passages: every sea link joins two peopled ports within the run its
    /// ships can make, out and home; ice in every month, or gales beyond every ship, close the sea.</summary>
    [Fact]
    public void PassagesMakeTheSeaLinksAndIceOrGalesCloseThem()
    {
        var map = w.Data.Map;
        var on = Simulation.NewGame(GameData.Load(WithSea(w.Source, map)), 3);
        Assert.True(on.SeaPassagesOn);
        var sea = on.MarketLinks.Where(l => l.Mode == LinkMode.Sea).ToList();
        Assert.NotEmpty(sea);
        foreach (var l in sea)
        {
            Assert.True(on.PassagePeopled(l.PortA) && on.PassagePeopled(l.PortB));
            Assert.InRange(l.Days, 0, 30);
            Assert.True(on.SeaPassage(l.PortA, l.PortB).Open, $"{on.ProvinceName(l.PortA)} -- {on.ProvinceName(l.PortB)}");
        }
        var iced = Simulation.NewGame(GameData.Load(WithSea(w.Source, map, Climate(map, ice: 1))), 3);
        Assert.DoesNotContain(iced.MarketLinks, l => l.Mode == LinkMode.Sea);
        Assert.False(iced.SeaPassage(sea[0].PortA, sea[0].PortB).Open);
        var gales = Simulation.NewGame(GameData.Load(WithSea(w.Source, map, Climate(map, strength: 1))), 3);
        Assert.DoesNotContain(gales.MarketLinks, l => l.Mode == LinkMode.Sea);
        // The 1337 boats of the coast (no sea-going tradition in the test world) reach fewer ports than long craft.
        var coast = Simulation.NewGame(GameData.Load(WithSea(w.Source, map, longCraft: false)), 3);
        Assert.True(coast.MarketLinks.Count(l => l.Mode == LinkMode.Sea) < sea.Count);
    }

    /// <summary>
    /// A loaded game sails as the one that ran on: the passages are built from data and the start only, and the links
    /// from the markets as saved, so saves on several days (before and after the first reforming of the markets, on
    /// the fictional world, whose harbours rebuild the network mid-month) run on in lockstep with the game not saved.
    /// </summary>
    [Fact]
    public void ALoadedGameSailsAsTheOneThatRanOn()
    {
        var root = WorldFixture.FindRoot();
        var baseSrc = new LayeredDataSource(Path.Combine(root, "data"), null, null);
        var fictional = GameData.Load(baseSrc);
        var data = GameData.Load(WithSea(baseSrc, fictional.Map));
        var a = Simulation.NewGame(data, 1);
        Assert.True(a.SeaPassagesOn);
        int day = 0;
        foreach (int at in new[] { 40, 370, 520 })
        {
            for (; day < at; day++) a.Tick();
            var b = SaveGame.Load(data, SaveGame.Serialize(a), out _);
            Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
            var la = Links(a); var lb = Links(b);
            Assert.Equal(la, lb);
            for (int d = 1; d <= 20; d++)
            {
                a.Tick(); b.Tick(); day++;
                Assert.True(SaveGame.StateHash(a.State) == SaveGame.StateHash(b.State), $"saved on day {at}, apart {d} days later");
            }
        }
    }

    // ------------------------------------------------------------------ the globe: who sailed where in 1337

    static GameData? globe;
    static GameData Globe => globe ??= GameData.Load(new LayeredDataSource(Path.Combine(WorldFixture.FindRoot(), "data"), null,
        WorldInfo.Find(WorldFixture.FindRoot(), "globe")));

    /// <summary>
    /// The passages of 1337 (docs/research/sea_passages.md §3): those that must be open are, those that must not be
    /// are not; those at the edge are reported either way. Nothing reaches Tristan da Cunha, the Azores, Madeira or
    /// Bermuda (nobody lived there), nor crosses an ocean.
    /// </summary>
    [SlowFact]
    public void ThePassagesOf1337OnTheGlobe()
    {
        var sim = Simulation.NewGame(Globe, 1);
        Assert.True(sim.SeaPassagesOn);
        var checks = SeaPassageChecks.Load(Path.Combine(WorldFixture.FindRoot(), "worlds", "earth", "src", SeaPassageChecks.FileName));
        var res = SeaPassageChecks.Run(sim, checks);
        foreach (var r in res)
            output.WriteLine($"{(r.Check.Expect == "edge" ? "edge" : r.Met ? "met " : "NOT ")} {r.Check.Expect,-6} {r.Check.From} -- {r.Check.To}: " +
                             (r.Result.Open ? $"open by {r.Result.Tradition}, {r.Result.OutDays:F0} out, {r.Result.HomeDays:F0} home" : "closed: " + r.Result.Why));
        Assert.All(res, r => Assert.True(r.OnMap, $"{r.Check.From} -- {r.Check.To} is not on the globe"));
        var failed = res.Where(r => !r.Met).Select(r => $"{r.Check.From} -- {r.Check.To} ({r.Check.Expect}): " +
                                                         (r.Result.Open ? "open by " + r.Result.Tradition : r.Result.Why)).ToList();
        Assert.True(failed.Count == 0, string.Join("\n", failed));
        // No sea link to a port where nobody lived at the start.
        Assert.DoesNotContain(sim.MarketLinks, l => l.Mode == LinkMode.Sea && !(sim.PassagePeopled(l.PortA) && sim.PassagePeopled(l.PortB)));
    }

    /// <summary>The globe saved in its first month and after the first new year (the markets reformed, the links formed
    /// again from the passages) runs on in lockstep with the game that did not stop.</summary>
    [SlowFact]
    public void TheGlobeLoadedSailsAsTheOneThatRanOn()
    {
        var a = Simulation.NewGame(Globe, 1);
        Assert.True(a.SeaPassagesOn);
        int day = 0;
        foreach (int at in new[] { 20, 368 })
        {
            for (; day < at; day++) a.Tick();
            var b = SaveGame.Load(Globe, SaveGame.Serialize(a), out _);
            Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
            Assert.Equal(Links(a), Links(b));
            for (int d = 1; d <= 15; d++) { a.Tick(); b.Tick(); day++; }
            Assert.True(SaveGame.StateHash(a.State) == SaveGame.StateHash(b.State), $"saved on day {at}, apart 15 days later");
            Assert.Equal(Links(a), Links(b));
        }
    }
}
