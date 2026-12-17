using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>Land and settlement (sim/Systems/Settlement.cs, docs/design/settlement.md, first version).</summary>
[Collection("world")]
public class SettlementTests
{
    readonly WorldFixture w;
    public SettlementTests(WorldFixture fixture) { w = fixture; }

    GameData? off;
    /// <summary>The test world with settlement off (and persons off, as every golden-hash variant).</summary>
    GameData Off => off ??= GameData.Load(PersonsTests.WithPersons(WorldFixture.WithDefines(w.Source, "{ \"settlement_enabled\": false }"), PersonsTests.Off));
    /// <summary>Know-how off, settlement on and off: on day 1 the two must agree (know-how's factor on the land's jobs is
    /// read by settlement's harvest and not by wages' own, so it is left out to see settlement alone).</summary>
    GameData NoKnowHow(bool settlement) => GameData.Load(PersonsTests.WithPersons(WorldFixture.WithDefines(w.Source,
        $"{{ \"know_how_enabled\": false, \"settlement_enabled\": {(settlement ? "true" : "false")} }}"), PersonsTests.Off));
    GameData? noPlague;
    /// <summary>The test world with no pandemic arriving (as WagesTests.NoPlague): the arc of a cull alone.</summary>
    GameData NoPlague
    {
        get
        {
            if (noPlague != null) return noPlague;
            noPlague = GameData.Load(w.Source);
            foreach (var d in noPlague.Diseases.All)
                if (!d.Endemic) d.ArrivalChanceYearly = 0;
            return noPlague;
        }
    }

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    /// <summary>Runs to just after the next yearly settlement step (1 September).</summary>
    static void ToNextStep(Simulation sim)
    {
        do sim.Tick(); while (!(sim.Date.IsFirstOfMonth && sim.Date.Month == sim.D.SettlementMonth));
    }

    static IEnumerable<int> Land(Simulation sim) => Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea);

    static void Cull(Simulation sim, double share)
    {
        foreach (var ps in sim.State.Provinces)
            foreach (var g in ps.Pops) g.Size *= 1 - share;
    }

    // ------------------------------------------------------------------ off

    [Fact]
    public void HashUnchangedWithSettlementOff()
    {
        // Golden hashes of the test world (seed 3, persons off) taken from the code before settlement (main at 12bc3ed:
        // know-how and armies by source on, save format 10), with the same days run. With settlement off nothing is
        // saved and nothing moves.
        // Money landed on main between the taking of these pins and settlement's merge: it is off too.
        // Retaken once for the structures (agent/structures: no temperaments; pressures and institutions in the state; no
        // switch): the same values as that branch's code before money and settlement (7cc5af5) gives.
        var sim = Simulation.NewGame(GameData.Load(PersonsTests.WithPersons(WorldFixture.WithDefines(w.Source, "{ " + WorldFixture.OffFrom("money") + " }"), PersonsTests.Off)), 3);
        Assert.False(sim.SettlementOn);
        Assert.Null(sim.State.Settlement);
        sim.State.Version = 10; // pinned, so that a later format bump alone does not change the hashes
        Assert.Equal("192C715B22901B1D", SaveGame.StateHash(sim.State));
        Days(sim, 400);
        Assert.Equal("716A82B42514B591", SaveGame.StateHash(sim.State));
        Assert.DoesNotContain("\"Settlement\"", SaveGame.Serialize(sim));
        Assert.Equal(0, sim.LeaveArable(sim.ProvincesOf(sim.State.Countries.First(c => c.Alive).Id).First(), 0.5));
    }

    // ------------------------------------------------------------------ the start

    [Fact]
    public void DayOneIsUnchanged()
    {
        var on = Simulation.NewGame(NoKnowHow(true), 3);
        var off = Simulation.NewGame(NoKnowHow(false), 3);
        Assert.True(on.SettlementOn);
        foreach (int p in Land(on))
        {
            Assert.Equal(off.Jobs(p).LandFilled, on.Jobs(p).LandFilled, 9);
            Assert.Equal(off.ProvinceOutput(p), on.ProvinceOutput(p), 9);
            Assert.Equal(off.NormalHarvestOf(p), on.NormalHarvestOf(p), 9);
            Assert.Equal(off.LandFactor(p), on.LandFactor(p), 12);
            Assert.Equal(off.State.Wages!.LandKept[p], on.State.Wages!.LandKept[p], 12);
        }
    }

    [Fact]
    public void StocksSumToTheAreaAndNoneIsNegative()
    {
        var sim = Simulation.NewGame(w.Data, 4);
        var s = sim.State.Settlement!;
        foreach (int p in Land(sim))
        {
            double sum = s.Arable[p] + s.Pasture[p] + s.Scrub[p] + s.Wood[p] + s.Waste[p];
            Assert.Equal(sim.LandKha(p), sum, 6);
            Assert.True(s.Arable[p] <= s.Ploughable[p] + 1e-9);
        }
        Cull(sim, 0.6);
        for (int y = 0; y < 3; y++) ToNextStep(sim);
        Assert.Empty(sim.CheckInvariants());
        foreach (int p in Land(sim))
            Assert.True(s.Arable[p] >= 0 && s.Pasture[p] >= 0 && s.Scrub[p] >= 0 && s.Wood[p] >= 0 && s.Waste[p] >= 0);
    }

    // ------------------------------------------------------------------ neglect and reclamation

    [Fact]
    public void FewHandsLeaveTheWorstLandToGrass()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        var s = sim.State.Settlement!;
        double a0 = Land(sim).Sum(p => s.Arable[p]), past0 = Land(sim).Sum(p => s.Pasture[p]);
        double kept0 = Land(sim).Sum(p => sim.State.Wages!.LandKept[p]);
        Cull(sim, 0.7); // 0.3 of the hands: well below half a holding's
        ToNextStep(sim);
        double a1 = Land(sim).Sum(p => s.Arable[p]), past1 = Land(sim).Sum(p => s.Pasture[p]);
        Assert.True(a1 < a0 * 0.9, $"arable {a1} against {a0}");
        Assert.True(past1 > past0, "the arable went to grass");
        Assert.True(Land(sim).Sum(p => sim.State.Wages!.LandKept[p]) < kept0, "wages' land kept follows the holdings in use");
        // Survivors on a third of the holdings' hands grow more a head: the food target rises with arable a head.
        Assert.Contains(Land(sim), p => s.FoodTarget[p] > 1.2);
        // Hands per holding climb back toward the floor as the land contracts.
        for (int y = 0; y < 5; y++) ToNextStep(sim);
        Assert.True(Land(sim).Where(p => s.Hands0[p] > 1).Average(p => sim.ArableHands(p)) > 0.35);
    }

    [Fact]
    public void ReclamationPloughsGrassFirstAndCostsLabour()
    {
        var sim = Simulation.NewGame(w.Data, 6);
        var s = sim.State.Settlement!;
        // Fields left unsown (the armies' seam) and twice the people: hands press on the land and the grass is ploughed back.
        var ps = Land(sim).Where(p => s.Arable0[p] > 0 && s.Scrub[p] > 0).OrderByDescending(p => s.Arable0[p]).Take(5).ToList();
        foreach (int p in ps) Assert.True(sim.LeaveArable(p, 0.3) > 0);
        foreach (int p in ps) foreach (var g in sim.State.Provinces[p].Pops) g.Size *= 2;
        var scrub = ps.Select(p => s.Scrub[p]).ToArray();
        var wood = ps.Select(p => s.Wood[p]).ToArray();
        var arable = ps.Select(p => s.Arable[p]).ToArray();
        ToNextStep(sim);
        Assert.Contains(ps, p => s.Cleared[p] > 0 && s.Days[p] > 0);
        for (int i = 0; i < ps.Count; i++)
        {
            int p = ps[i];
            if (s.Cleared[p] <= 0) continue;
            Assert.True(s.Arable[p] > arable[i]);
            Assert.True(Math.Abs(s.Days[p] - s.Cleared[p] * sim.D.SettlementDaysGrass) < 1e-6 || s.Scrub[p] < scrub[i],
                "grass comes first: scrub is only cleared when the grass is used up");
            Assert.True(s.Wood[p] >= wood[i] - 1e-12 || s.Scrub[p] < 1e-9, "wood only after the scrub");
            Assert.True(s.Cleared[p] <= sim.D.SettlementPaceMax * sim.LandKha(p) + 1e-9, "at most the pace a year");
        }
    }

    // ------------------------------------------------------------------ the production function

    [Fact]
    public void HandsOnGivenLandRiseAtAFallingRateUpToACeiling()
    {
        var sim = Simulation.NewGame(w.Data, 3);
        double a = sim.D.LandLabourElasticity;
        Assert.Equal(1, sim.LandCurve(1), 12);
        // Double the hands on full land: output rises by a small fraction (2^0.3, +23%).
        Assert.Equal(Math.Pow(2, a), sim.LandCurve(2), 9);
        Assert.True(sim.LandCurve(2) < 1.25);
        // Beyond the ceiling more hands add nothing.
        double hi = sim.LandHandsCeiling;
        Assert.Equal(sim.LandCurve(hi), sim.LandCurve(hi * 2), 12);
        // Wages' land factor is the same curve per hand, not a second one stacked on it.
        foreach (double x in new[] { 0.1, 0.3, 0.5, 0.8, 1.3, 2.0, 3.0 })
            Assert.Equal(sim.LandCurve(x) / x, sim.LandFactorAt(x), 12);
        // Off: the old clamp, the same between the ends.
        var off = Simulation.NewGame(Off, 3);
        foreach (double x in new[] { 0.3, 0.5, 0.8, 1.3, 2.0 })
            Assert.Equal(off.LandFactorAt(x), sim.LandFactorAt(x), 12);
    }

    [Fact]
    public void FoodAccountClosesWithSettlementOn()
    {
        var sim = Simulation.NewGame(w.Data, 3);
        sim.EnsureFoodAccount();
        Cull(sim, 0.5);
        double transit0 = sim.FoodInTransit();
        for (int i = 0; i < 800; i++)
        {
            sim.Tick();
            if (sim.Date.IsFirstOfMonth) sim.SampleFoodAccount();
        }
        Assert.True(sim.State.Settlement!.Neglected.Sum() + sim.State.Settlement.Converted.Sum() > 0 || Land(sim).Any(p => sim.State.Settlement.Arable[p] != sim.State.Settlement.Arable0[p]),
            "the land moved within the run");
        var f = sim.FoodAcct!;
        double eaten = f.Eaten.Sum(), moved = sim.FoodInTransit() - transit0;
        Assert.True(f.Grown.Sum() > 0 && eaten > 0);
        // Production's seed (zero with production_crops off; ProductionTests.FoodAccountClosesWithCropsOn closes it on):
        // seed the hungry ate is in Eaten without passing the stock, grain taken to sow left it.
        for (int p = 0; p < sim.Map.Count; p++) moved += sim.FoodStock(p) - f.StockAtReset[p] - f.Grown[p] - f.Bought[p] + f.Eaten[p] + f.Spoiled[p] - f.SeedEaten[p] + f.SeedTaken[p];
        Assert.True(Math.Abs(moved) < 1e-6 * Math.Max(1, eaten), $"unexplained food {moved}");
    }

    // ------------------------------------------------------------------ the plague arc and saves

    [Fact]
    public void ArablePlagueArc()
    {
        // No pandemic: a random arrival within the ten years would add its own losses to the cull's.
        var sim = Simulation.NewGame(NoPlague, 7);
        var s = sim.State.Settlement!;
        double a0 = Land(sim).Sum(p => s.Arable[p]);
        // A 40% loss: survivors and heirs take up the vacant holdings (hands ≈ 0.6 a holding), nothing is untenanted.
        var once = Simulation.NewGame(NoPlague, 7);
        Cull(once, 0.4);
        for (int y = 0; y < 3; y++) ToNextStep(once);
        Assert.True(Land(once).Sum(p => once.State.Settlement!.Arable[p]) > 0.98 * a0);
        // A 60% loss: the margin is untenanted and goes to grass, but not all of it at once.
        Cull(sim, 0.6);
        for (int y = 0; y < 10; y++) ToNextStep(sim);
        double a10 = Land(sim).Sum(p => s.Arable[p]);
        Assert.True(a10 < 0.97 * a0, $"arable {a10 / a0:F2} of the start after ten years");
        Assert.True(a10 > 0.6 * a0, $"arable {a10 / a0:F2} of the start after ten years");
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void SaveAndLoadKeepTheHash()
    {
        var a = Simulation.NewGame(w.Data, 11);
        Cull(a, 0.4);
        Days(a, 400);
        var b = SaveGame.Load(a.Data, SaveGame.Serialize(a), out _);
        Assert.NotNull(b.State.Settlement);
        Days(a, 400);
        Days(b, 400);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
    }
}
