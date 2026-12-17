using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Production, stage P1b: what carries a household from one harvest to the next, and somewhere for arable to go
/// (sim/Systems/ProductionBuffers.cs; docs/design/production.md §14 P1b; research P§1.11–1.12). Each mechanism against
/// its own evidence.
/// </summary>
[Collection("world")]
public class ProductionBuffersTests
{
    readonly WorldFixture w;
    public ProductionBuffersTests(WorldFixture fixture) { w = fixture; }

    GameData? on, p1;
    /// <summary>The test world with P1 and P1b on (the data's defaults with production_crops).</summary>
    GameData On => on ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"production_crops\": true }"));
    /// <summary>P1 alone.</summary>
    GameData P1 => p1 ??= GameData.Load(WorldFixture.WithDefines(w.Source,
        "{ \"production_crops\": true, \"production_buffers\": false, \"production_pastoral\": false }"));

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    static IEnumerable<int> Land(Simulation sim) =>
        Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 1e-6);

    [Fact]
    public void OffIsStageP1()
    {
        var sim = Simulation.NewGame(P1, 2);
        Assert.False(sim.ProductionBuffersOn);
        Assert.False(sim.ProductionPastoralOn);
        Days(sim, 400);
        foreach (int p in Land(sim))
        {
            Assert.Equal(0, sim.Herd(p));
            Assert.Equal(0, sim.SeedOwed(p));
            Assert.Null(sim.GrassClass(p, false));
        }
        Assert.Empty(sim.State.Production!.Advances);
    }

    // ------------------------------------------------------------------ carry-over (McCloskey & Nash: about 5% or less)

    [Fact]
    public void LittleIsCarriedOverAfterANormalYear()
    {
        // McCloskey & Nash 1984: carry-over "probably closer to 5 percent or less, except after a spectacularly good
        // year", the usual case none: at a harvest after a normal year, under a month and a fifth of need in hand.
        var sim = Simulation.NewGame(On, 2);
        sim.ProdLog = new ProductionLog();
        Days(sim, 3 * 365);
        var byP = sim.ProdLog.Harvests.Where(h => h.Need > 0).GroupBy(h => h.Province).ToDictionary(g => g.Key, g => g.OrderBy(h => h.Year).ToList());
        var months = new List<double>();
        foreach (var hs in byP.Values)
            for (int i = 1; i < hs.Count; i++)
                if (hs[i - 1].Year == hs[i].Year - 1 && Math.Abs(hs[i - 1].Yield - 1) <= 0.1) months.Add(hs[i].CarryOver / (hs[i].Need / 12));
        Assert.True(months.Count > 10, $"{months.Count} harvests after a normal year");
        double mean = months.Average();
        Assert.InRange(mean, 0.0, 1.2);
        // The store at its base share of a year's need, a tenth lost a year (Broadberry T19; McCloskey & Nash).
        Assert.Equal(0.05, On.Defines.ProductionStoreBase, 9);
        Assert.Equal(0.1, On.Defines.ProductionStoreSpoilage, 9);
    }

    // ------------------------------------------------------------------ seed: a quarter, more of a bad crop

    [Fact]
    public void SeedIsAQuarterOfANormalCropAndMoreOfABadOne()
    {
        // The seed a hectare does not fall with the crop (McCloskey & Nash: "fully a quarter"; Winchester's net yields
        // 1315–16 about 45% of 1314's): north-west dry grain at custom keeps a quarter of a normal crop, 0.42 of one at
        // 0.6, and over half of one at 0.45.
        var dry = w.Data.FarmingSystems.All.First(s => s.Id == "dry_grain_northwest");
        double Share(double weather)
        {
            var c = new CropClass { Water = 0, System = dry, Area = 100, Worth = 100, Sown = 1, Level = dry.Level, Climate = 1, Technique = 1, Weather = weather };
            c.LabourDays = 100 * dry.Days;
            Simulation.EvaluateCrop(c);
            return c.Seed / c.Gross;
        }
        Assert.Equal(0.25, Share(1), 9);
        Assert.InRange(Share(0.6), 0.40, 0.43);
        Assert.True(Share(0.45) > 0.5);
        // In the game: north-west dry grain's provinces in normal years keep 0.18–0.33 of the crop as seed.
        var sim = Simulation.NewGame(On, 2);
        sim.ProdLog = new ProductionLog();
        Days(sim, 2 * 365);
        var normal = sim.ProdLog.Harvests.Where(h => h.System == "dry_grain_northwest" && Math.Abs(h.Yield - 1) <= 0.1 && h.Gross > 0).ToList();
        if (normal.Count > 0) Assert.InRange(normal.Sum(h => h.SeedKept) / normal.Sum(h => h.Gross), 0.18, 0.33);
    }

    // ------------------------------------------------------------------ seed short at sowing: own grain, then advanced

    [Fact]
    public void SeedShortComesFromOwnGrainThenIsAdvancedAndOwed()
    {
        var sim = Simulation.NewGame(On, 3);
        Days(sim, 40);
        int p = Land(sim).First(q => sim.State.Provinces[q].Owner >= 0 && sim.CropClasses(q).Sum(c => c.Hands) > 1);
        var ps = sim.State.Provinces[p];
        var pr = sim.State.Production!;
        double pop = sim.TotalPop(p);
        int months = sim.MonthsToHarvest(p, sim.Date.Month);
        double keep = sim.D.ProductionSeedEatenBelow * pop * months / 12.0;
        // No food above the line, stores well above it: all of it is advanced from the stores and owed to the holder.
        ps.Food = 0; ps.Stores = keep + 10;
        double seed0 = pr.Seed[p], total0 = ps.Food + ps.Stores + pr.Seed[p];
        double got = sim.SeedChain(p, 2);
        Assert.Equal(2, got, 9);
        Assert.Equal(seed0 + 2, pr.Seed[p], 9);
        Assert.Equal(total0, ps.Food + ps.Stores + pr.Seed[p], 9); // conserved: moved, not made
        var a = Assert.Single(sim.SeedAdvances(p));
        Assert.Equal(ps.Holder, a.Lord);
        Assert.Equal(ps.Owner, a.Country);
        Assert.Equal(2, a.Rations, 9);
        Assert.Equal(2, sim.SeedOwed(p), 9);
        // A second advance to the same creditor adds to the one claim.
        sim.SeedChain(p, 1);
        Assert.Equal(3, Assert.Single(sim.SeedAdvances(p)).Rations, 9);
        // With the households' own grain plentiful, they sow their own: nothing more is owed.
        ps.Food = 100 * keep + 100;
        sim.SeedChain(p, 1);
        Assert.Equal(3, sim.SeedOwed(p), 9);
        // With nothing above the line anywhere, nothing is found: the land lies unsown.
        ps.Food = 0; ps.Stores = 0;
        Assert.Equal(0, sim.SeedChain(p, 1), 12);
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ the second bad year (1315–17)

    [Fact]
    public void TwoBadHarvestsInARow()
    {
        // 1315–17: two harvests at about half (Winchester's net yields 45% of 1314's), the seed eaten and the beasts
        // killed; the sowing after the second is smaller than after the first (Bekar 2019: a failure raises the chance
        // of the next), and what was advanced is recorded, owed in kind to a named creditor.
        var a = Simulation.NewGame(On, 5);
        var b = Simulation.NewGame(On, 5);
        a.EnsureFoodAccount(); b.EnsureFoodAccount();
        int month = Land(a).GroupBy(p => a.HarvestMonth(p)).OrderByDescending(g => g.Count()).First().Key;
        var reap = Land(a).Where(p => a.HarvestMonth(p) == month && a.SowingMonth(p) != month).ToList();
        Assert.NotEmpty(reap);
        var sown = new List<(double A, double B)>();
        for (int year = 0; year < 2; year++)
        {
            do { a.Tick(); b.Tick(); } while (!(a.Date.IsFirstOfMonth && a.Date.Month == month));
            foreach (int p in reap)
            {
                double gross = a.CropClasses(p, true).Sum(c => c.Gross);
                var ps = a.State.Provinces[p];
                ps.Food = Math.Max(0, ps.Food - 0.55 * gross);
                ps.Stores = Math.Max(0, ps.Stores - 0.55 * gross);
            }
            Days(a, 300); Days(b, 300);
            sown.Add((reap.Sum(p => a.State.Production!.Sown[p] * a.State.Settlement!.Arable[p]),
                      reap.Sum(p => b.State.Production!.Sown[p] * b.State.Settlement!.Arable[p])));
        }
        var fa = a.FoodAcct!; var fb = b.FoodAcct!;
        Assert.True(fa.SeedEaten.Sum() > fb.SeedEaten.Sum());
        Assert.True(fa.SlaughterEaten.Sum() > fb.SlaughterEaten.Sum(), $"beasts eaten {fa.SlaughterEaten.Sum():F1} against {fb.SlaughterEaten.Sum():F1}");
        Assert.True(reap.Sum(a.Herd) < reap.Sum(b.Herd));
        Assert.True(sown[0].A < 0.99 * sown[0].B && sown[1].A < 0.99 * sown[1].B, string.Join("; ", sown.Select(s => $"{s.A:F0}/{s.B:F0}")));
        // Every ration advanced is on a claim with its creditor: the claims hold what the account says was advanced.
        double claims = a.State.Production!.Advances.Sum(x => x.Rations);
        Assert.Equal(fa.SeedAdvanced.Sum(), claims, 6);
        foreach (var x in a.State.Production!.Advances)
        {
            Assert.True(x.Lord == -1 || (x.Lord >= 0 && x.Lord < a.State.Realm!.Lords.Count));
            Assert.True(x.Lord >= 0 || x.Country >= 0, "a claim with no creditor");
        }
        // Some of every herd lives: a short year kills at most production_herd_loss_max, famine eats down to the core.
        foreach (int p in reap)
            Assert.True(a.Herd(p) >= Math.Pow(1 - a.D.ProductionHerdLossMax, 2) * a.D.ProductionHerdKeep * a.HerdNormal(p, out _) - 1e-9,
                $"province {p}: herd {a.Herd(p):F3}, normal {a.HerdNormal(p, out _):F3}, b's {b.Herd(p):F3}, harvest {a.State.Provinces[p].HarvestFactor:F2}, killed {fa.HerdKilled[p]:F3}, born {fa.HerdBorn[p]:F3}, eaten {fa.SlaughterEaten[p]:F3}");
        Assert.Empty(a.CheckInvariants());
    }

    // ------------------------------------------------------------------ the herd: slaughter when the feed fails, growth after

    [Fact]
    public void BeastsTheFeedCannotCarryAreKilledAndAHerdBelowGrowsBack()
    {
        var sim = Simulation.NewGame(On, 4);
        sim.EnsureFoodAccount();
        var pr = sim.State.Production!;
        var land = Land(sim).Where(p => sim.HerdNormal(p, out _) > 1e-3).Take(6).ToList();
        Assert.NotEmpty(land);
        int over = land[0], under = land[1];
        double n0 = sim.HerdNormal(over, out _), n1 = sim.HerdNormal(under, out double inc);
        var ps = sim.State.Provinces[over];
        double food0 = ps.Food;
        pr.Herd[over] = 1.5 * n0;
        sim.HerdYear(over);
        double feed = Math.Max(0, 1 + (sim.GrassSystemOf(over)?.Weather ?? 0.5) * (ps.HarvestFactor - 1));
        double cap = n0 * Math.Max(feed, 1 - sim.D.ProductionHerdLossMax);
        Assert.Equal(cap, pr.Herd[over], 9);
        Assert.Equal((1.5 * n0 - cap) * sim.D.ProductionSlaughterRations, ps.Food - food0, 9);
        Assert.Equal(ps.Food - food0, sim.FoodAcct!.Slaughtered[over], 9);
        // A herd at half grows by the increase, not to full at once (the steppe: six years from a 40% loss).
        pr.Herd[under] = 0.5 * n1;
        sim.HerdYear(under);
        Assert.True(pr.Herd[under] > 0.5 * n1 && pr.Herd[under] <= 0.5 * n1 * (1 + inc) + 1e-9);
        // The grass's food follows the herd.
        Assert.True(sim.HerdFactor(under) < 1);
        // In famine the households eat their beasts down to the breeding core and no further.
        int hungry = land[2];
        double n2 = sim.HerdNormal(hungry, out _);
        pr.Herd[hungry] = n2;
        double meat = 0;
        for (int m = 0; m < 24; m++) meat += sim.FamineReserves(hungry, 0, sim.TotalPop(hungry));
        Assert.True(meat > 0);
        Assert.Equal(sim.D.ProductionHerdKeep * n2, pr.Herd[hungry], 6);
    }

    // ------------------------------------------------------------------ somewhere for arable to go

    [Fact]
    public void ArableTheHandsCannotWorkGoesToGrass()
    {
        // Abandonment reads u: after four in five die, arable the crop days cannot work at the floor lies idle and goes
        // to grass at settlement's step; where the days still work it all nothing is neglected.
        var sim = Simulation.NewGame(On, 8);
        foreach (var ps in sim.State.Provinces) foreach (var g in ps.Pops) g.Size *= 0.2;
        Days(sim, 20);
        var s = sim.State.Settlement!;
        var idle = Land(sim).ToDictionary(p => p, sim.IdleArable);
        Assert.Contains(idle.Values, v => v > 1e-6);
        double a0 = idle.Keys.Sum(p => s.Arable[p]), pa0 = idle.Keys.Sum(p => s.Pasture[p]);
        Days(sim, 365);
        double neglected = idle.Keys.Sum(p => s.Neglected[p]);
        Assert.True(neglected > 0);
        Assert.True(idle.Keys.Sum(p => s.Arable[p]) < a0);
        // Below the floor the last hectare of arable adds nothing.
        foreach (int p in idle.Keys.Where(p => sim.IdleArable(p) > 1e-6 && sim.IdleArable(p) >= 0.999 * s.Arable[p]))
            Assert.Equal(0, sim.ArableRent(p), 12);
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void GrassIsFarmedByTheHerdersDaysAndItsOwnSystem()
    {
        var sim = Simulation.NewGame(On, 1);
        Days(sim, 5);
        var withGrass = Land(sim).Where(p => sim.GrassClass(p, false) is { Hands: > 0 }).ToList();
        Assert.NotEmpty(withGrass);
        foreach (int p in withGrass.Take(20))
        {
            var g = sim.GrassClass(p, false)!;
            Assert.Equal("grass", g.System.Kind);
            Assert.Equal(sim.State.Settlement!.Pasture[p], g.Area, 9);
            Assert.True(g.Net > 0 && g.Seed == 0);
            // The holders plough no grass back while a hectare of arable returns more than a hectare of grass.
            if (sim.ArableRent(p) > sim.GrassRent(p)) Assert.Equal(0, sim.PastoralConversion(p, sim.State.Settlement!.Arable[p]));
        }
    }

    // ------------------------------------------------------------------ the panel's weather against the harvest it made

    [Fact]
    public void TheStartsWeatherDidNotMakeTheLastHarvest()
    {
        var sim = Simulation.NewGame(On, 1);
        int august = Land(sim).First(p => sim.HarvestMonth(p) == sim.D.HarvestMonth);
        Assert.Equal(-1, sim.WeatherHarvest(august)); // 1 January 1337: the harvest of August 1336 was before the game
        while (!(sim.Date.Month == sim.D.HarvestMonth + 1 && sim.Date.IsFirstOfMonth)) sim.Tick();
        Assert.Equal(0, sim.WeatherHarvest(august)); // September 1337: this year's weather made this harvest
        int before = Land(sim).FirstOrDefault(p => sim.HarvestMonth(p) < sim.D.HarvestMonth && sim.HarvestMonth(p) > 1, -1);
        if (before >= 0)
        {
            var fresh = Simulation.NewGame(On, 1);
            Assert.Equal(1, fresh.WeatherHarvest(before)); // a spring harvest still to come reads this year's weather
        }
    }
}
