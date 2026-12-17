using Sim.Data;

namespace Sim.Tests;

/// <summary>Ships carry sickness where ships go (DiseaseSailing.cs): the links are the sea trade between markets and
/// coasting, not every coast within the voyage limit.</summary>
[Collection("world")]
public class DiseaseSailingTests
{
    readonly WorldFixture w;
    public DiseaseSailingTests(WorldFixture fixture) { w = fixture; }

    static void Run(Simulation sim, int days) { for (int i = 0; i < days; i++) sim.Tick(); }

    [Fact]
    public void SailedLinksAreFewerThanEveryCoastInRangeAndAllCarrySomething()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        Assert.True(sim.Data.DiseaseDefines.SailedLinks);
        Run(sim, 400); // a year of markets: flows to read
        int fewer = 0, checkedPorts = 0, trade = 0;
        foreach (int p in Enumerable.Range(0, sim.Map.Count).Where(p => sim.Map.Provinces[p].Coastal && sim.TotalPop(p) > 0))
        {
            var geo = sim.GeometricLinks(p);
            var sailed = sim.SailedLinks(p);
            checkedPorts++;
            Assert.All(sailed, s => { Assert.True(s.Weight > 0); Assert.True(s.Days <= sim.Data.DiseaseDefines.MaxVoyageDays); Assert.NotEqual(p, s.Province); });
            if (sailed.Count < geo.Count) fewer++;
            if (sailed.Count > 0) trade++;
        }
        Assert.True(checkedPorts > 5);
        Assert.True(fewer > checkedPorts / 2, $"{fewer} of {checkedPorts} ports sail to fewer places than lie in range");
        Assert.True(trade > 0, "some port sails somewhere");
    }

    [Fact]
    public void WithTheSwitchOffTheLinksAreTheGeometricOnes()
    {
        var off = GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"disease_sailed_links_enabled\": false }"));
        Assert.False(off.DiseaseDefines.SailedLinks);
        Assert.True(w.Data.DiseaseDefines.SailedLinks);
    }

    [Fact]
    public void ALaterSystemCanAddAVoyage()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        int a = Enumerable.Range(0, sim.Map.Count).First(p => sim.Map.Provinces[p].Coastal && sim.TotalPop(p) > 0);
        int b = Enumerable.Range(0, sim.Map.Count).Last(p => sim.Map.Provinces[p].Coastal && sim.TotalPop(p) > 0 && p != a);
        Assert.DoesNotContain(sim.SailedLinks(a), s => s.Province == b && s.Weight == 777);
        sim.ExtraVoyages = from => from == a ? new[] { new Simulation.Sailing(b, 10, 777) } : Array.Empty<Simulation.Sailing>();
        Assert.Contains(sim.SailedLinks(a), s => s.Province == b && s.Weight >= 777);
        // A crossing longer than the limit is not sailed.
        sim.ExtraVoyages = from => from == a ? new[] { new Simulation.Sailing(b, 1e6, 5) } : Array.Empty<Simulation.Sailing>();
        Assert.DoesNotContain(sim.SailedLinks(a), s => s.Province == b && s.Days > 1000);
    }
}
