using Sim.Generation.Earth;

namespace Sim.Tests;

/// <summary>
/// The globe's rules for reading the gazetteers (worlds/earth/src/RECONCILE.md, "Needs code"): a culture or religion
/// defined in several regions is its home region's copy, and the stage-1 corrections file is applied where all
/// regions are read; the stage-1 world reads neither.
/// </summary>
public class GazetteerGlobeRulesTests
{
    static readonly object Gate = new();
    static Gazetteer? globe, stage1;

    static Gazetteer Load(bool globeRules)
    {
        lock (Gate)
        {
            var src = Path.Combine(WorldFixture.FindRoot(), "worlds", "earth", "src");
            if (globeRules) return globe ??= Gazetteer.Load(src, null, true);
            return stage1 ??= Gazetteer.Load(src, new[] { "centre", "east", "south", "west" });
        }
    }

    [Fact]
    public void TheStageOneCorrectionsHoldOnTheGlobeOnly()
    {
        var g = Load(true);
        Assert.Equal("Delhi", g.Polities.First(p => p.Tag == "DEL" && p.Region == "south").Capital);
        Assert.Equal("Almaliq", g.Polities.First(p => p.Tag == "CHA" && p.Region == "south").Capital);
        Assert.Equal("lineage", g.Polities.First(p => p.Tag == "GOL" && p.Region == "east").Succession);
        Assert.Equal("Daulatabad (Deogir)", g.Lordships.First(l => l.Id.EndsWith("del_deccan", StringComparison.Ordinal)).Seat);
        Assert.True(g.Polities.First(p => p.Tag == "ETH").Extra?.ContainsKey("court"));
        // The three new quarters join east's wars file.
        var east = g.Wars.Where(w => w.Region == "east").Select(w => w.Node.ToJsonString()).ToList();
        Assert.Contains(east, s => s.Contains("venetian_quarter_tana", StringComparison.Ordinal));
        Assert.Contains(g.Applied, a => a.StartsWith("stage-1 corrections: ", StringComparison.Ordinal));

        var s1 = Load(false);
        Assert.Equal("Lahore", s1.Polities.First(p => p.Tag == "DEL").Capital);
        Assert.Empty(s1.Applied);
    }

    [Fact]
    public void ASharedDefinitionIsItsHomeRegionsCopy()
    {
        var g = Load(true);
        // Every copy that names a home: the definition kept is that region's.
        var src = Path.Combine(WorldFixture.FindRoot(), "worlds", "earth", "src");
        int checkedHomes = 0;
        foreach (var file in new[] { "cultures_1337.json", "religions_1337.json" })
            foreach (var dir in Directory.GetDirectories(src).Where(d => Path.GetFileName(d) != "map"))
            {
                var path = Path.Combine(dir, file);
                if (!File.Exists(path)) continue;
                var text = File.ReadAllText(path);
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text,
                             "\"id\"\\s*:\\s*\"([^\"]+)\"[^}]*\"home\"\\s*:\\s*\"([^\"]+)\""))
                {
                    var into = file.StartsWith("cultures", StringComparison.Ordinal) ? g.Cultures : g.Religions;
                    if (!into.TryGetValue(m.Groups[1].Value, out var kept)) continue;
                    var homeFile = Path.Combine(src, m.Groups[2].Value, file);
                    if (!File.Exists(homeFile) || !File.ReadAllText(homeFile).Contains($"\"{m.Groups[1].Value}\"", StringComparison.Ordinal)) continue;
                    Assert.Equal(m.Groups[2].Value, kept.Region);
                    checkedHomes++;
                }
            }
        Assert.True(checkedHomes > 0, "no copy names a home");
    }
}
