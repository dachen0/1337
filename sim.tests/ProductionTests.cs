using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>Production, stage P1: crops by farming system (sim/Systems/Production.cs, docs/design/production.md §14 P1).</summary>
[Collection("world")]
public class ProductionTests
{
    readonly WorldFixture w;
    public ProductionTests(WorldFixture fixture) { w = fixture; }

    static GameData With(IDataSource src, string defines) => GameData.Load(WorldFixture.WithDefines(src, defines));

    GameData? on, ext;
    /// <summary>The test world with P1 on.</summary>
    GameData On => on ??= With(w.Source, "{ \"production_crops\": true }");
    /// <summary>P1 on in the extension: settlement's holdings as one dry-grain class.</summary>
    GameData Ext => ext ??= With(w.Source, "{ \"production_crops\": true, \"production_settlement_extension\": true }");

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    static IEnumerable<int> Land(Simulation sim) =>
        Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 1e-6);

    static double Rel(double a, double b) => Math.Abs(a - b) / Math.Max(1e-9, Math.Max(Math.Abs(a), Math.Abs(b)));

    // ------------------------------------------------------------------ the extension: settlement's curve is the special case

    [Fact]
    public void ExtensionReproducesSettlementLandFood()
    {
        // Dry grain carrying settlement's holdings, its level the full holding's output and its customary days 1337's
        // (design §14 P1): the crop function gives settlement's LandFood, and the land factor derived from it is
        // settlement's curve per hand, every month for 20 years on seed 1.
        var sim = Simulation.NewGame(Ext, 1);
        Assert.True(sim.ProductionCropsOn);
        int months = 0, compared = 0;
        double worst = 0, worstFactor = 0;
        while (sim.Date.Year < 1337 + 20)
        {
            sim.Tick();
            if (!sim.Date.IsFirstOfMonth) continue;
            months++;
            foreach (int p in Land(sim))
            {
                foreach (bool actual in new[] { false, true })
                {
                    double crop = sim.ProductionLandFood(p, actual, null), settlement = sim.SettlementLandFood(p, actual);
                    worst = Math.Max(worst, Rel(crop, settlement));
                    compared++;
                }
                var j = sim.Jobs(p);
                double k = j.LandSlots * sim.State.Wages!.LandKept[p];
                bool foodHands = Enumerable.Range(0, j.Slots.Length).Any(i => j.Slots[i].Origin == JobOrigin.Land && j.Slots[i].Food > 0 && j.Filled[i] > 0);
                if (k > 1e-9 && foodHands)
                    worstFactor = Math.Max(worstFactor, Rel(sim.LandFactor(p), sim.LandFactorAt(j.LandFilled / k)));
            }
        }
        Assert.Equal(240, months);
        Assert.True(compared > 100_000);
        Assert.True(worst < 1e-9, $"crop function against settlement's LandFood: worst relative difference {worst:E2}");
        Assert.True(worstFactor < 1e-9, $"derived land factor against settlement's curve per hand: worst {worstFactor:E2}");
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ off

    [Fact]
    public void HashUnchangedWithProductionOff()
    {
        // Golden hashes of the test world (seed 3, persons off) taken from main at ffc9c5f before production (save format
        // 12, structures in), with the same days run. With production off nothing is saved and nothing moves.
        var sim = Simulation.NewGame(GameData.Load(PersonsTests.WithPersons(WorldFixture.WithDefines(w.Source, "{ \"production_crops\": false }"), PersonsTests.Off)), 3);
        Assert.False(sim.ProductionCropsOn);
        Assert.Null(sim.State.Production);
        Assert.Null(sim.State.Settlement!.RainFed);
        sim.State.Version = 12; // pinned, so that a later format bump alone does not change the hashes
        Assert.Equal("035D02142F1245D7", SaveGame.StateHash(sim.State));
        Days(sim, 400);
        Assert.Equal("539ACD6E931F32B1", SaveGame.StateHash(sim.State));
        var json = SaveGame.Serialize(sim);
        Assert.DoesNotContain("\"Production\"", json);
        Assert.DoesNotContain("\"RainFed\"", json);
        Assert.Equal(0, sim.SeedStock(0));
        Assert.Empty(sim.CropClasses(Land(sim).First()));
    }
}
