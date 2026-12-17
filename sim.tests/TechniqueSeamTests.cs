using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Know-how's seams for other systems: a practice declared in data alone (disease round two's quarantine), doing added
/// at a named place (a port, a cordon, a surveyed line), and the depth persons measure knowledge against.
/// </summary>
[Collection("world")]
public class TechniqueSeamTests
{
    readonly WorldFixture w;

    public TechniqueSeamTests(WorldFixture fixture) { w = fixture; }

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    // A practice as disease round two might declare it: no code, one data file (a mod or the base game).
    const string Quarantine = """
    {
      "quarantine": {
        "name": "Quarantine", "field": "learning",
        "description": "Health boards holding ships, goods and travellers apart for a set term.",
        "activity": [
          { "kind": "epidemic", "weight": 0.5, "coastal": true },
          { "kind": "jobs", "jobs": ["Docks"], "weight": 0.2 }
        ],
        "activity_half": 0.3, "doing": 0.04, "diminish": 4, "leans_on": { "medicine": 1.5 },
        "catch_up": 0.03, "routes": { "land": 0.3, "sea": 1.2, "court": 0.8, "culture": 0.2, "war": 0 },
        "forget": 0.02, "floor": 0, "fragility": 0.3, "masters": 1,
        "start": { "level": 0.1, "activity": 0.2, "centres": 1, "radius_km": 300, "bump": 0.3 },
        "base": 1.0,
        "effects": [ { "key": "quarantine", "scope": "court", "per_depth": 0.05, "base": 0, "min": 0, "max": 0.2 } ]
      }
    }
    """;

    GameData WithQuarantine()
    {
        var m = new MemoryDataSource(w.Source);
        m.Put("common/practices/50_test_quarantine.json", System.Text.Encoding.UTF8.GetBytes(Quarantine));
        return GameData.Load(m);
    }

    [Fact]
    public void APracticeDeclaredInDataSpreadsAndIsReadWithoutCode()
    {
        var data = WithQuarantine();
        int k = data.Practices.IndexOf("quarantine");
        Assert.True(k >= 0);
        var a = Simulation.NewGame(data, 31);
        var b = Simulation.NewGame(data, 31);
        // Start depths, as for every practice.
        Assert.Contains(Enumerable.Range(0, a.Map.Count), p => a.PracticeDepthAt(p, "quarantine") > 0);
        int port = Enumerable.Range(0, a.Map.Count).First(p => a.Map.Provinces[p].Coastal && !a.Map.Provinces[p].Sea && a.State.Provinces[p].Owner >= 0
                                                               && a.State.Countries[a.State.Provinces[p].Owner].Capital != p);
        int owner = a.State.Provinces[port].Owner;
        // A health board's year at the port: doing at that place, not at the realm's seat.
        Assert.False(a.AddPracticeAt(port, "no_such_practice", 1, "x"));
        Assert.False(a.AddPracticeAt(-1, "quarantine", 1, "x"));
        Assert.False(a.AddPracticeAt(port, "quarantine", double.PositiveInfinity, "x"));
        for (int m = 0; m < 4; m++) Assert.True(a.AddPracticeAt(port, "quarantine", 0.5, "Ships held forty days"));
        Assert.Single(a.State.KnowHow.Doing);
        Assert.Equal(port, a.State.KnowHow.Doing[0].Province);
        var shown = new Breakdown();
        a.DepthChange(k, port, shown);
        Assert.Contains(shown.Lines, l => l.Label.Contains("Ships held forty days") && l.Label.Contains("place-years"));
        // Saved with its place: a reload before the step carries on the same.
        var r = SaveGame.Load(data, SaveGame.Serialize(a), out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(r.State));
        int toNewYear = Date.Parse("1338-01-02").Days - a.State.Day;
        Run(a, toNewYear);
        Run(r, toNewYear);
        Run(b, toNewYear);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(r.State));
        // Paired: the port deepened against the same game without the doing; the realm's seat did not gain it.
        Assert.True(a.PracticeDepthAt(port, "quarantine") > b.PracticeDepthAt(port, "quarantine") + 0.001,
            $"{a.PracticeDepthAt(port, "quarantine")} vs {b.PracticeDepthAt(port, "quarantine")}");
        int seat = a.State.Countries[owner].Capital;
        Assert.True(a.PracticeDepthAt(seat, "quarantine") - b.PracticeDepthAt(seat, "quarantine")
                    < a.PracticeDepthAt(port, "quarantine") - b.PracticeDepthAt(port, "quarantine"));
        // Read by a system directly (depth), or through the modifier key the data names (with a breakdown).
        Assert.True(a.PracticeDepth(owner, "quarantine") >= 0);
        var q = new Breakdown();
        a.CountryMod(owner, ModKeys.Quarantine, q);
        Assert.Contains(q.Lines, l => l.Label.StartsWith("Quarantine"));
    }

    [Fact]
    public void PersonsReadKnowledgeAgainstThePracticeOfTheirField()
    {
        var sim = Simulation.NewGame(w.Data, 32);
        int p = Enumerable.Range(0, sim.Map.Count).First(x => !sim.Map.Provinces[x].Sea && sim.State.Provinces[x].Owner >= 0);
        int c = sim.State.Provinces[p].Owner;
        double D(string id) => sim.PracticeDepthAt(p, id);
        Assert.Equal(D("drill"), sim.KnowledgeDepthAt(p, "war"));
        Assert.Equal(Math.Max(D("administration"), D("letters")), sim.KnowledgeDepthAt(p, "law"));
        Assert.Equal(Math.Max(D("credit"), D("administration")), sim.KnowledgeDepthAt(p, "accounts"));
        Assert.Equal(D("letters"), sim.KnowledgeDepthAt(p, "letters"));
        Assert.Equal(D("navigation"), sim.KnowledgeDepthAt(p, "navigation")); // a practice id
        Assert.Equal(1, sim.KnowledgeDepthAt(p, "astrology"));                 // nothing measures it
        Assert.Equal(sim.PracticeDepth(c, "drill"), sim.KnowledgeDepth(c, "war"));
        Assert.Equal(Math.Max(sim.PracticeDepth(c, "credit"), sim.PracticeDepth(c, "administration")), sim.KnowledgeDepth(c, "accounts"));
        // Units: about 1 in a typical place of 1337.
        double mean = Enumerable.Range(0, sim.Map.Count).Where(x => !sim.Map.Provinces[x].Sea).Average(x => sim.KnowledgeDepthAt(x, "letters"));
        Assert.InRange(mean, 0.5, 2.0);
        // Off: 1 everywhere, as persons.md §2.2 expects.
        var off = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"know_how_enabled\": false }")), 32);
        Assert.Equal(1, off.KnowledgeDepthAt(p, "war"));
        Assert.Equal(1, off.KnowledgeDepth(c, "accounts"));
        Assert.False(off.AddPracticeAt(p, "letters", 1, "x"));
    }
}
