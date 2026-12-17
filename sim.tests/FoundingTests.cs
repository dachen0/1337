using System.Linq;
using Sim.Data;
using Sim.State;
using Xunit;
using Xunit.Abstractions;

namespace Sim.Tests;

/// <summary>
/// Frontiers stage 1, claims and ownerless land (docs/design/frontiers.md §12 item 1).
/// </summary>
public class FoundingTests : IClassFixture<WorldFixture>
{
    readonly WorldFixture w;
    readonly ITestOutputHelper output;

    public FoundingTests(WorldFixture w, ITestOutputHelper output)
    {
        this.w = w;
        this.output = output;
    }

    /// <summary>
    /// Makes one peopled province of the crown's domain unheld at the start, as the whole-Earth assembler leaves thin
    /// peoples: the first land province in id order that is no capital and no lord's seat, has people and no army, and
    /// whose realm keeps at least three provinces.
    /// </summary>
    internal static int MakeUnheld(Simulation sim)
    {
        for (int p = 0; p < sim.Map.Count; p++)
        {
            var pd = sim.Map.Provinces[p];
            var ps = sim.State.Provinces[p];
            if (pd.Sea || pd.Impassable || ps.Owner < 0 || ps.Holder >= 0 || sim.TotalPop(p) <= 0) continue;
            var c = sim.State.Countries[ps.Owner];
            if (c.Capital == p || sim.ProvincesOf(c.Id).Count < 3 || sim.ArmiesAt(p).Count > 0) continue;
            if (sim.State.Realm.Lords.Any(l => l.Alive && l.Seat == p)) continue;
            sim.SetOwner(p, -1);
            return p;
        }
        throw new InvalidOperationException("no province to leave unheld");
    }

    /// <summary>Off: a game with an unheld province runs exactly as before this system (pinned on main before it).</summary>
    [Fact]
    public void OffTheStateIsAsBefore()
    {
        var sim = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(w.Source, "{ " + WorldFixture.OffFrom("frontiers") + " }")), 7);
        int p = MakeUnheld(sim);
        for (int i = 0; i < 2 * 365; i++) sim.Tick();
        Assert.Empty(sim.CheckInvariants());
        Assert.Equal(-1, sim.State.Provinces[p].Owner);
        Assert.Null(sim.State.Frontiers);
        sim.State.Version = 5;
        Assert.Equal("A3B9A0B4D5F4AD39", SaveGame.StateHash(sim.State)); // main at df2b350, before this system (province 43)
    }
}
