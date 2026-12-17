using Sim.Generation.Earth;

namespace Sim.Tests;

/// <summary>The globe's sea data (worlds/globe/src/map/seas.json, read by earthgen geography): it parses, its boxes,
/// months and qualities are whole, and every entry gives a source.</summary>
public class SeaDataTests
{
    static SeaInputs Load()
    {
        var path = Path.Combine(WorldFixture.FindRoot(), "worlds", "globe", "src", "map", "seas.json");
        return EarthMapInputs.LoadSeas(path) ?? throw new FileNotFoundException(path);
    }

    [Fact]
    public void TheSeaDataIsWholeAndSourced()
    {
        var sea = Load();
        Assert.Empty(sea.Check());
        Assert.NotEmpty(sea.Monsoons);
        Assert.All(sea.Monsoons, m => Assert.False(string.IsNullOrWhiteSpace(m.Source), m.Name));
        Assert.All(sea.Currents, c => Assert.False(string.IsNullOrWhiteSpace(c.Source), c.Name));
        Assert.All(sea.Harbours, h => Assert.False(string.IsNullOrWhiteSpace(h.Source), h.Name));
        Assert.False(string.IsNullOrWhiteSpace(sea.IceSource));
        Assert.False(string.IsNullOrWhiteSpace(sea.BasinSource));
        // The Mozambique Channel's water runs south, which the belts' rule (equatorial current west) gets wrong.
        var moz = sea.Currents.First(c => SeaInputs.In(c.Box, -18, 38));
        Assert.InRange(moz.Jan[0], 160, 220);
        // Each monsoon turns: some month's wind is variable (null) between the two seasons.
        Assert.All(sea.Monsoons, m => Assert.Contains(m.Months, w => w[0] == null));
    }
}
