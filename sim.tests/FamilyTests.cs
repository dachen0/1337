using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>Family stage 1 (sim/Systems/Family.cs, docs/design/family.md).</summary>
[Collection("world")]
public class FamilyTests
{
    readonly WorldFixture w;
    public FamilyTests(WorldFixture fixture) { w = fixture; }

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    GameData? off;
    /// <summary>The test world with family off (everything else as it is on main).</summary>
    GameData Off => off ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"family_enabled\": false }"));
    GameData? on;
    /// <summary>The test world with family on.</summary>
    GameData On => on ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"family_enabled\": true }"));

    [Fact]
    public void HashUnchangedWithFamilyOff()
    {
        // Golden hashes of the test world (seed 3, the default data of main at a854036, save format 14) with the same days
        // run, taken from main's code before family: with family off nothing is saved and nothing moves.
        var sim = Simulation.NewGame(Off, 3);
        Assert.False(sim.FamilyOn);
        Assert.Null(sim.State.Family);
        sim.State.Version = 14;
        Assert.Equal("303A8CBAEAAD9CEE", SaveGame.StateHash(sim.State));
        Days(sim, 800);
        Assert.Equal("55F19C950692766D", SaveGame.StateHash(sim.State));
        var json = SaveGame.Serialize(sim);
        Assert.DoesNotContain("\"Family\"", json);
        Assert.DoesNotContain("\"Married\"", json);
        Assert.DoesNotContain("\"PriorYears\"", json);
    }

    [Fact]
    public void Smoke()
    {
        var sim = Simulation.NewGame(On, 3);
        Assert.True(sim.FamilyOn);
        double p0 = Enumerable.Range(0, sim.Map.Count).Sum(sim.TotalPop);
        Days(sim, 365 * 3);
        Assert.Empty(sim.CheckInvariants());
        double p1 = Enumerable.Range(0, sim.Map.Count).Sum(sim.TotalPop);
        System.IO.File.WriteAllText("/home/ra/Documents/1337/out/tmp/family/smoke.txt", $"{p0} {p1}");
    }
}
