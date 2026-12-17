using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>Know-how as other systems see it: accessors, the off switch, towns, the chronicle and the ledger.</summary>
[Collection("world")]
public class TechniqueAccessTests
{
    readonly WorldFixture w;

    public TechniqueAccessTests(WorldFixture fixture) { w = fixture; }

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    Simulation Reload(Simulation sim, GameData? data = null)
    {
        var b = SaveGame.Load(data ?? w.Data, SaveGame.Serialize(sim), out var warnings);
        Assert.Empty(warnings);
        return b;
    }

    GameData Off => GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"know_how_enabled\": false }"));

    [Fact]
    public void AccessorsReadTheDepthsTheEffectsUse()
    {
        var sim = Simulation.NewGame(w.Data, 31);
        int gun = sim.Data.Practices.IndexOf(Simulation.Gunnery);
        int fort = sim.Data.Practices.IndexOf(Simulation.Fortification);
        int c = sim.State.Countries.First(x => x.Alive && sim.ProvincesOf(x.Id).Count > 2).Id;
        int p = sim.ProvincesOf(c).First(x => sim.State.Provinces[x].Pops.Count > 0);
        Assert.Equal(sim.PaymasterDepth(c, gun), sim.GunneryDepth(c));
        Assert.Equal(sim.RealmBest(c, gun).Depth, sim.GunneryDepth(c));
        Assert.Equal(sim.Depth(gun, p), sim.GunneryDepthAt(p));
        Assert.Equal(sim.PaymasterDepth(c, fort), sim.FortificationDepth(c));
        Assert.Equal(sim.Depth(fort, p), sim.FortificationDepthAt(p));
        Assert.InRange(sim.GunneryDepth(c), 0.3, 4);
        int port = Enumerable.Range(0, sim.Map.Count).First(x => sim.Map.Provinces[x].Coastal && !sim.Map.Provinces[x].Sea);
        int inland = Enumerable.Range(0, sim.Map.Count).First(x => !sim.Map.Provinces[x].Coastal && !sim.Map.Provinces[x].Sea);
        Assert.Equal(sim.PracticeDepthAt(port, Simulation.Shipbuilding), sim.ShipbuildingDepthAt(port));
        Assert.Equal(0, sim.ShipbuildingDepthAt(inland));
        Assert.InRange(sim.ShipbuildingDepth(port), 0, 1); // the sea's yard depth (Sea.cs) reads know-how when it is on
        Assert.Equal(0, sim.PracticeDepth(c, "no_such_practice"));

        // An advance practised somewhere in the realm, by id; and one nobody has.
        var held = sim.Data.Advances.All.First(a => sim.State.KnowHow.Advances[a.Index].Realms.Count > 0);
        int holder = sim.State.KnowHow.Advances[held.Index].Realms[0];
        Assert.True(sim.HasAdvance(holder, held.Id));
        Assert.False(sim.HasAdvance(holder, "no_such_advance"));
        Assert.Contains(sim.ProvincesOf(holder), x => sim.HasAdvanceAt(x, held.Id));
    }

    [Fact]
    public void SwitchedOffItLeavesNoTraceAndRefusesItsLevers()
    {
        var sim = Simulation.NewGame(Off, 5);
        Assert.False(sim.KnowHowOn);
        Assert.False(sim.State.KnowHow.Started);
        Assert.DoesNotContain("\"KnowHow\"", SaveGame.Serialize(sim));
        Run(sim, 400);
        Assert.False(sim.State.KnowHow.Started);
        Assert.Equal(0, sim.GunneryDepth(0));
        Assert.False(sim.HasAdvance(0, "early_guns"));
        Assert.False(sim.Execute(new BuyAbroadCmd(0, "gunnery", true)).Ok);
        Assert.False(sim.Execute(new GuildPolicyCmd(0, 1)).Ok);
        int p = sim.ProvincesOf(0).First(x => sim.State.Provinces[x].Constructing == null);
        Assert.NotNull(sim.CannotBuild(0, p, sim.Data.Buildings.All.First(b => b.Id == "printing_house"), checkMoney: false));
        // On: saved, and a save made with it on keeps it.
        var on = Simulation.NewGame(w.Data, 5);
        Assert.True(on.KnowHowOn);
        Assert.Contains("\"KnowHow\"", SaveGame.Serialize(on));
        Assert.True(Reload(on).KnowHowOn);
    }

    [Fact]
    public void PublicClocksAndUniversitiesNeedATown()
    {
        var sim = Simulation.NewGame(w.Data, 44);
        int clock = sim.Data.Advances.IndexOf("mechanical_clock");
        var def = sim.Data.Advances[clock];
        Assert.True(def.Town > 0);
        Assert.True(sim.Data.Advances[sim.Data.Advances.IndexOf("studium_generale")].Town > 0);
        int burghers = sim.Data.PopClasses.IndexOf("burghers");
        var land = Enumerable.Range(0, sim.Map.Count).Where(x => !sim.Map.Provinces[x].Sea && sim.State.Provinces[x].Pops.Count > 0).ToList();
        double Burghers(Simulation s, int x) => s.State.Provinces[x].Pops.Where(g => g.Class == burghers).Sum(g => g.Size);
        int town = land.OrderByDescending(x => Burghers(sim, x)).First();
        int village = land.Where(x => x != town).OrderBy(x => Burghers(sim, x)).First();
        // Make sure the town is one: more townspeople there, and none in the village.
        sim.State.Provinces[town].Pops.First(g => g.Class == burghers).Size += 50;
        foreach (var g in sim.State.Provinces[village].Pops.Where(g => g.Class == burghers)) g.Size = 0;
        // Towns are ranked at the new year: run into the next one, then give both places the depths it needs.
        int toNewYear = Date.Parse("1338-01-01").Days - sim.State.Day + 1;
        Run(sim, toNewYear);
        Assert.True(sim.KnowHowTown(town) < def.Town);
        Assert.Equal(1, sim.KnowHowTown(village));
        foreach (int x in new[] { town, village })
            foreach (var (k, depth) in def.Needs) sim.SetDepth(k, x, depth + 0.2);
        Assert.True(sim.HasAdvance(clock, town));
        Assert.False(sim.HasAdvance(clock, village));
        var b = Reload(sim);
        Assert.True(b.HasAdvance(clock, town));
        Assert.False(b.HasAdvance(clock, village));
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(b.State));
        Run(sim, 40);
        Run(b, 40);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(b.State));
    }

    [Fact]
    public void CrossingsGoInTheChronicleAndDepthsInTheLedger()
    {
        var sim = Simulation.NewGame(w.Data, 9);
        Run(sim, 20);
        // An advance nobody practises yet, crossed in four realms' busiest places in turn.
        var adv = sim.Data.Advances.All.First(a => sim.State.KnowHow.Advances[a.Index].Realms.Count == 0 && a.Town == 0
                                                && !a.Coastal && a.Goods.Count == 0 && a.Terrain.Count == 0);
        var realms = sim.State.Countries.Where(x => x.Alive && sim.ProvincesOf(x.Id).Count > 0).Take(Simulation.KnowHowMajorFirsts + 1).ToList();
        foreach (var country in realms)
        {
            int p = sim.ProvincesOf(country.Id).OrderByDescending(x => sim.TotalPop(x)).First();
            foreach (var (k, depth) in adv.Needs) sim.SetDepth(k, p, depth + 0.1);
            Assert.True(sim.HasAdvance(adv.Index, p));
            Assert.True(sim.HasAdvance(country.Id, adv.Id));
        }
        // (Raising those practices may bring other advances along; keep this one's entries.)
        var entries = sim.Chronicle.Entries.Where(e => e.Kind == "know-how" && e.Text.Contains(adv.Began)).ToList();
        Assert.Equal(realms.Count, entries.Count);
        for (int i = 0; i < entries.Count; i++)
        {
            Assert.Equal(i < Simulation.KnowHowMajorFirsts ? Importance.Major : Importance.Notable, entries[i].Importance);
            Assert.Equal(new[] { realms[i].Id }, entries[i].Countries);
            Assert.NotNull(entries[i].Provinces);
            Assert.DoesNotContain("discover", entries[i].Text);
            Assert.DoesNotContain("invent", entries[i].Text);
        }

        // The ledger keeps the realms' depth in the headline practices and the world's frontier.
        Run(sim, Date.Parse("1338-01-02").Days - sim.State.Day);
        var row = sim.Ledger.Latest;
        Assert.NotNull(row);
        foreach (var id in Simulation.KnowHowLedgerPractices)
        {
            Assert.True(row!.Values.ContainsKey("depth_" + id), id);
            Assert.InRange(sim.Ledger.Value("depth_" + id, row.Year, -1), 1, 6);
            int c = realms[0].Id;
            Assert.InRange(sim.Ledger.Value("depth_" + id, row.Year, c), 0.1, 6);
        }
        Assert.Equal("Powder and gunnery", LedgerInfo.Of("depth_gunnery").Label);
    }

    [Fact]
    public void OtherSystemsAddDoingAtTheSeat()
    {
        var a = Simulation.NewGame(w.Data, 21);
        var b = Simulation.NewGame(w.Data, 21);
        int c = Enumerable.Range(0, a.State.Countries.Count).First(x => a.State.Countries[x].Alive && a.ProvincesOf(x).Count > 3);
        int seat = a.State.Countries[c].Capital;
        int k = a.PracticeIndex("administration");
        Assert.True(k >= 0 && a.PracticeIndex("letters") >= 0 && a.PracticeIndex("credit") >= 0);
        Assert.False(a.AddPractice(c, "no_such_practice", 1, "x"));
        Assert.False(a.AddPractice(c, "administration", -1, "x"));
        Assert.False(a.AddPractice(c, "administration", double.NaN, "x"));
        // Twelve monthly sittings of an assembly: they add up under one reason.
        for (int m = 0; m < 12; m++) Assert.True(a.AddPractice(c, "administration", 0.25, "Sittings of the estates"));
        Assert.Single(a.State.KnowHow.Doing);
        Assert.Equal(3.0, a.State.KnowHow.Doing[0].Amount, 9);
        // Saved: a reload before the step carries on the same.
        var r = Reload(a);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(r.State));
        int toNewYear = Date.Parse("1338-01-02").Days - a.State.Day;
        Run(a, toNewYear);
        Run(r, toNewYear);
        Run(b, toNewYear);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(r.State));
        Assert.True(a.Depth(k, seat) > b.Depth(k, seat) + 0.001, $"{a.Depth(k, seat)} vs {b.Depth(k, seat)}");
        Assert.Empty(a.State.KnowHow.Doing);
        Assert.Single(a.State.KnowHow.LastDoing);
        // Off: nothing is added.
        var off = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"know_how_enabled\": false }")), 21);
        Assert.False(off.AddPractice(c, "administration", 1, "x"));
        Assert.Equal(0, off.PracticeDepth(c, "administration"));
    }
}
