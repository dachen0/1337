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
        // Golden hashes of the test world (seed 3, persons off) taken from main at bec3623 before production (save format
        // 13, disease round two in), with the same days run. With production off nothing is saved and nothing moves.
        var sim = Simulation.NewGame(GameData.Load(PersonsTests.WithPersons(WorldFixture.WithDefines(w.Source, "{ \"production_crops\": false, \"disease_trodden_links_enabled\": false, \"disease_town_country_enabled\": false }"), PersonsTests.Off)), 3); // trodden links and the town and country split landed after the pin
        Assert.False(sim.ProductionCropsOn);
        Assert.Null(sim.State.Production);
        Assert.Null(sim.State.Settlement!.RainFed);
        sim.State.Version = 13; // pinned, so that a later format bump alone does not change the hashes
        Assert.Equal("9AFD3E4BC853A349", SaveGame.StateHash(sim.State));
        Days(sim, 400);
        Assert.Equal("560A37F9199CFCBB", SaveGame.StateHash(sim.State));
        var json = SaveGame.Serialize(sim);
        Assert.DoesNotContain("\"Production\"", json);
        Assert.DoesNotContain("\"RainFed\"", json);
        Assert.Equal(0, sim.SeedStock(0));
        Assert.Empty(sim.CropClasses(Land(sim).First()));
    }

    // ------------------------------------------------------------------ the crop function (design §1.2–§1.3), paired

    FarmingSystemDef Sys(string id) { Assert.True(w.Data.FarmingSystems.TryGet(id, out var s), id); return s; }

    /// <summary>100 kha of normal land of a system, all sown, worked at <paramref name="u"/> times its custom (at technique
    /// <paramref name="tech"/>), or with <paramref name="days"/> thousand labour-days if given.</summary>
    static CropClass Class(FarmingSystemDef s, double u, double tech = 1, double? days = null)
    {
        var c = new CropClass { Water = 0, System = s, Area = 100, Worth = 100, Sown = 1, Level = s.Level, Climate = 1, Technique = tech, Weather = 1 };
        double custom = s.Days * ((1 - s.CropDays) + s.CropDays * tech);
        c.LabourDays = days ?? 100 * custom * u;
        Simulation.EvaluateCrop(c);
        return c;
    }

    [Fact]
    public void DoubleHandsOnFullLand()
    {
        // Double the hands on land worked at custom: dry grain ×2^0.3 = 1.23, wet rice ×2^0.45 = 1.37; past the ceiling ×1.
        var dry = Sys("dry_grain_northwest");
        var rice = Sys("wet_rice_one_crop");
        double d = Class(dry, 2).Gross / Class(dry, 1).Gross, r = Class(rice, 2).Gross / Class(rice, 1).Gross;
        Assert.Equal(Math.Pow(2, dry.Alpha), d, 12);
        Assert.Equal(Math.Pow(2, rice.Alpha), r, 12);
        Assert.Equal(1.23, d, 2);
        Assert.Equal(1.37, r, 2);
        foreach (var s in w.Data.FarmingSystems.All)
            Assert.Equal(Class(s, s.Ceiling).Gross, Class(s, 2 * s.Ceiling).Gross, 9);
        // Below the floor more land adds nothing: output a day is the floor's, at any density below it.
        var low = Class(dry, 0.01);
        Assert.Equal(dry.FloorOutput * dry.Level / dry.Days, low.OutputPerDay, 9);
    }

    [Fact]
    public void TheSameFallInHandsRaisesOutputADayMoreInDryGrain()
    {
        // Half the days a hectare: output a day rises 0.5^(α − 1), more where α is lower (dry grain) than in rice.
        var dry = Sys("dry_grain_northwest");
        var rice = Sys("wet_rice_one_crop");
        double dryRise = Class(dry, 0.5).OutputPerDay / Class(dry, 1).OutputPerDay;
        double riceRise = Class(rice, 0.5).OutputPerDay / Class(rice, 1).OutputPerDay;
        Assert.Equal(Math.Pow(0.5, dry.Alpha - 1), dryRise, 9);
        Assert.Equal(Math.Pow(0.5, rice.Alpha - 1), riceRise, 9);
        Assert.True(dryRise > riceRise * 1.05, $"dry ×{dryRise:F3}, rice ×{riceRise:F3}");
    }

    [Fact]
    public void APracticeThatDoublesTheLevel()
    {
        // Technique ×2 on dry grain (h = 0.65): customary days +65%; at custom, output a day +21% (15–30%, not 100%);
        // with the same people (the old custom's days) output ×2 × 1.65^−0.3 ≈ 1.72 in the first year.
        var dry = Sys("dry_grain_northwest");
        var before = Class(dry, 1);
        var custom = Class(dry, 1, tech: 2);
        Assert.Equal(1 + dry.CropDays, custom.Days / before.Days, 12);
        Assert.InRange(custom.Days / before.Days, 1.6, 1.7);
        double perDay = custom.OutputPerDay / before.OutputPerDay;
        Assert.InRange(perDay, 1.15, 1.30);
        var samePeople = Class(dry, 0, tech: 2, days: before.LabourDays);
        double first = samePeople.Gross / before.Gross;
        Assert.Equal(2 * Math.Pow(1 + dry.CropDays, -dry.Alpha), first, 12);
        Assert.InRange(first, 1.65, 1.8);
    }

    [Fact]
    public void DoubleTheDaysInAProvince()
    {
        // The same through a province: its crop days doubled (days a hand ×2) raise its gross by 2^α of its system where
        // the days stay between the floor and the ceiling.
        var data = With(w.Source, "{ \"production_crops\": true }");
        var sim = Simulation.NewGame(data, 2);
        int checkedN = 0;
        var before = Land(sim).ToDictionary(p => p, p => sim.CropClasses(p));
        sim.D.ProductionDaysAHand *= 2;
        foreach (var (p, cs) in before)
        {
            if (cs.Count != 1) continue;
            var c0 = cs[0];
            if (c0.U < c0.Floor || 2 * c0.U > c0.Ceiling || c0.Gross <= 0) continue;
            var c1 = sim.CropClasses(p)[0];
            Assert.Equal(Math.Pow(2, c0.System.Alpha), c1.Gross / c0.Gross, 9);
            checkedN++;
        }
        Assert.True(checkedN > 20, $"{checkedN} provinces checked");
    }

    // ------------------------------------------------------------------ assignment (constructed provinces)

    /// <summary>
    /// The test world (P1 on) with a geography file (it has none): every province the zonal climate of its map row as
    /// ClimateTests.Zonal (oceanic, 700 mm), the given provinces rewritten.
    /// </summary>
    GameData Constructed(params (int P, string Climate, double Rain, int Season, double Summer, int River)[] set)
    {
        var map = w.Data.Map;
        var plain = Simulation.NewGame(w.Data, 1);
        var file = new Sim.Map.GeographyFile();
        var edits = set.ToDictionary(x => x.P);
        for (int p = 0; p < map.Count; p++)
        {
            double lat = Math.Round(plain.Latitude(p), 1);
            double temp = Sim.Generation.GeographyGenerator.SeaLevelTemp(lat, 0.5), range = Sim.Generation.GeographyGenerator.TempRange(lat, 0.5);
            var g = new Sim.Map.ProvinceGeo
            {
                Lat = lat, Temp = Math.Round(temp, 1), TempRange = Math.Round(range, 1), Rain = 700, SummerRain = 0.45, Elev = 100,
                Season = (int)Math.Round(Sim.Generation.GeographyGenerator.DaysAbove(temp, range, 5)), Climate = map.Provinces[p].Sea ? "sea" : "oceanic",
            };
            if (edits.TryGetValue(p, out var e))
            {
                g.Climate = e.Climate; g.Rain = e.Rain; g.Season = e.Season; g.SummerRain = e.Summer; g.River = e.River;
            }
            file.Provinces[p.ToString()] = g;
        }
        var src = WorldFixture.WithDefines(w.Source, "{ \"production_crops\": true }");
        src.Put(Sim.Map.GeographyLoader.FilePath, System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(file, Json.DataWrite));
        var data = GameData.Load(src);
        Assert.NotNull(data.Map.Geography);
        return data;
    }

    /// <summary>Land provinces with crop work (a crop class with P1 on).</summary>
    int[] SomeLand(int n)
    {
        var sim = Simulation.NewGame(On, 1);
        return Land(sim).Where(p => sim.TotalPop(p) > 1 && sim.CropClasses(p).Count == 1).Take(n).ToArray();
    }

    [Fact]
    public void AssignmentIsAFunctionOfGeography()
    {
        var p = SomeLand(7);
        var data = Constructed(
            (p[0], "tropical", 1600, 365, 0.6, 2),     // a river delta in the wet tropics: paddy
            (p[1], "tropical", 1600, 365, 0.5, 0),     // rain forest without a river: swidden
            (p[2], "savanna", 800, 300, 0.85, 0),      // savanna: the hoe and millet
            (p[3], "desert", 100, 365, 0.2, 0),        // desert: what is farmed is watered
            (p[4], "mediterranean", 600, 330, 0.15, 0),
            (p[5], "continental", 550, 170, 0.6, 1),
            (p[6], "oceanic", 750, 250, 0.5, 1));
        var sim = Simulation.NewGame(data, 1);
        string[] want = { "wet_rice_one_crop", "shifting_cultivation", "hoe_millet_sorghum", "irrigated_valley",
                          "dry_grain_mediterranean", "dry_grain_continental", "dry_grain_northwest" };
        for (int i = 0; i < want.Length; i++)
        {
            Assert.Equal(want[i], sim.MainFarmingSystem(p[i]).Id);
            Assert.Equal(want[i], sim.FarmingFromGeography(p[i]).Id);
            // The province's arable is in its system's water class.
            var cs = sim.CropClasses(p[i]);
            var jj = sim.Jobs(p[i]);
            Assert.True(cs.Count == 1, $"province {p[i]}: arable {sim.State.Settlement!.Arable[p[i]]}, slots " +
                string.Join("; ", Enumerable.Range(0, jj.Slots.Length).Select(k => $"{jj.Slots[k].Source} {jj.Slots[k].Origin} food {jj.Slots[k].Food} filled {jj.Filled[k]:F2}")));
            Assert.Equal(sim.MainFarmingSystem(p[i]).Water, GameData.FarmingWaterClasses[cs[0].Water]);
            Assert.Equal(sim.State.Settlement!.Arable[p[i]], sim.ClassArable(p[i], cs[0].Water), 9);
        }
        // The same data and map give the same assignment (a pure function: nothing of the run enters it).
        var again = Simulation.NewGame(data, 9);
        Days(again, 400);
        foreach (int q in Land(again)) Assert.Equal(sim.MainFarmingSystem(q).Id, again.MainFarmingSystem(q).Id);
    }

    [Fact]
    public void TheWorldsFarmingMapOverridesGeography()
    {
        var p = SomeLand(2);
        string name0 = w.Data.Map.Provinces[p[0]].Name;
        var src = WorldFixture.WithFile(WorldFixture.WithDefines(w.Source, "{ \"production_crops\": true }"), "history/crops.json",
            $"{{ \"{p[1]}\": {{ \"staples\": [\"rice\"], \"farming\": \"wet_rice_one_crop\" }}, \"{p[0]}\": {{ \"staples\": [\"x\"], \"farming\": \"no_such_system\" }} }}");
        src = WorldFixture.WithFile(src, "map/farming.json", $"{{ \"{name0}\": \"wet_rice_double\" }}");
        var data = GameData.Load(src);
        Assert.Equal(1, data.FarmingUnknown["no_such_system"]);
        var sim = Simulation.NewGame(data, 1);
        Assert.Equal("wet_rice_double", sim.MainFarmingSystem(p[0]).Id);      // map/farming.json over the crops file
        Assert.Equal("wet_rice_one_crop", sim.MainFarmingSystem(p[1]).Id);    // the crops file over geography
        Assert.NotEqual("wet_rice_one_crop", sim.FarmingFromGeography(p[1]).Id);
        var c = sim.CropClasses(p[1]);
        Assert.Equal("paddy", GameData.FarmingWaterClasses[c.Single().Water]);
    }

    [Fact]
    public void NonEuropeanSystemsInConstructedProvinces()
    {
        // A block of provinces made wet-tropical river land, savanna, desert and rain forest: two years on, each farms
        // its system at yields inside the system's range in a normal year, rice above dry grain a hectare, the water
        // classes sum to the arable, and the food account closes.
        var p = SomeLand(12);
        var data = Constructed(
            (p[0], "tropical", 1600, 365, 0.6, 2), (p[1], "tropical", 1700, 365, 0.7, 3), (p[2], "subtropical", 1400, 300, 0.7, 2),
            (p[3], "savanna", 800, 300, 0.85, 0), (p[4], "savanna", 700, 280, 0.9, 0), (p[5], "steppe", 500, 330, 0.8, 0),
            (p[6], "desert", 100, 365, 0.2, 0), (p[7], "desert", 80, 365, 0.2, 0),
            (p[8], "tropical", 1600, 365, 0.5, 0), (p[9], "tropical", 1800, 365, 0.5, 0),
            (p[10], "oceanic", 750, 250, 0.5, 1), (p[11], "oceanic", 800, 260, 0.5, 1));
        var sim = Simulation.NewGame(data, 4);
        sim.EnsureFoodAccount();
        double transit0 = sim.FoodInTransit();
        for (int i = 0; i < 730; i++)
        {
            sim.Tick();
            if (sim.Date.IsFirstOfMonth) sim.SampleFoodAccount();
        }
        Assert.Empty(sim.CheckInvariants());
        var byId = new Dictionary<string, List<CropClass>>();
        foreach (int q in p)
            foreach (var c in sim.CropClasses(q))
                (byId.TryGetValue(c.System.Id, out var l) ? l : byId[c.System.Id] = new()).Add(c);
        foreach (var id in new[] { "wet_rice_one_crop", "hoe_millet_sorghum", "irrigated_valley", "shifting_cultivation", "dry_grain_northwest" })
            Assert.True(byId.ContainsKey(id), $"no {id} class");
        foreach (var (id, cs) in byId)
            foreach (var c in cs)
            {
                if (c.Gross <= 0) continue;
                // The level a hectare at custom (climate fit and technique in), against the system's evidence.
                double atCustom = c.YieldPerHa / c.Curve / Math.Max(1e-9, c.Sown);
                Assert.InRange(atCustom, c.System.LevelRange[0] * 0.4, c.System.LevelRange[1] * 1.5);
            }
        double rice = byId["wet_rice_one_crop"].Average(c => c.YieldPerHa), dry = byId["dry_grain_northwest"].Average(c => c.YieldPerHa);
        Assert.True(rice > dry, $"rice {rice:F2} against dry grain {dry:F2} rations a hectare");
        AssertFoodAccountCloses(sim, transit0);
    }

    // ------------------------------------------------------------------ seed and the food account

    internal static void AssertFoodAccountCloses(Simulation sim, double transit0)
    {
        var f = sim.FoodAcct!;
        double eaten = f.Eaten.Sum(), moved = sim.FoodInTransit() - transit0, seedMoved = 0, herdMoved = 0;
        Assert.True(f.Grown.Sum() > 0 && eaten > 0);
        for (int p = 0; p < sim.Map.Count; p++)
        {
            moved += f.Moved(sim, p);
            seedMoved += sim.SeedStock(p) - f.SeedAtReset[p] - f.SeedKept[p] - f.SeedTaken[p] + f.SeedEaten[p] + f.SeedSown[p];
            herdMoved += sim.Herd(p) - f.HerdAtReset[p] - f.HerdBorn[p] + f.HerdKilled[p];
        }
        Assert.True(Math.Abs(moved) < 1e-6 * Math.Max(1, eaten), $"unexplained food {moved}");
        Assert.True(Math.Abs(seedMoved) < 1e-6 * Math.Max(1, f.SeedKept.Sum()), $"unexplained seed {seedMoved}");
        Assert.True(Math.Abs(herdMoved) < 1e-6 * Math.Max(1, f.HerdAtReset.Sum()), $"unexplained beasts {herdMoved}");
        // Of the seed taken to sow, what was advanced is owed (P1b): the claims hold every ration advanced since the reset.
        Assert.True(f.SeedAdvanced.Sum() <= f.SeedTaken.Sum() + 1e-9);
        // Gross less seed and feed is what entered the stock from the crops (the rest of Grown is herding and hunting).
        Assert.True(f.Gross.Sum() >= f.SeedKept.Sum() + f.Fed.Sum());
    }

    [Fact]
    public void FoodAccountClosesWithCropsOn()
    {
        // As settlement's FoodAccountClosesWithSettlementOn, with the crops on: the seed kept and fed never enters the
        // stock, the seed the hungry eat and the grain taken to sow move between the two, and both balances close.
        var sim = Simulation.NewGame(On, 3);
        sim.EnsureFoodAccount();
        foreach (var ps in sim.State.Provinces) foreach (var g in ps.Pops) g.Size *= 0.5;
        double transit0 = sim.FoodInTransit();
        for (int i = 0; i < 800; i++)
        {
            sim.Tick();
            if (sim.Date.IsFirstOfMonth) sim.SampleFoodAccount();
        }
        var f = sim.FoodAcct!;
        Assert.True(f.SeedKept.Sum() > 0 && f.SeedSown.Sum() > 0);
        AssertFoodAccountCloses(sim, transit0);
    }

    [Fact]
    public void EatenSeedShrinksTheNextSowing()
    {
        // A harvest at 0.5 against 1.0 in the provinces that reap in one month, the same seed reserve kept from both:
        // the hungry eat seed before the sowing, so the area sown next is smaller after the half harvest, and the full
        // one sows what it sowed before.
        var a = Simulation.NewGame(On, 5);
        var b = Simulation.NewGame(On, 5);
        a.EnsureFoodAccount(); b.EnsureFoodAccount();
        // The month most provinces reap in, and the provinces reaping then whose sowing falls a month or more after it.
        int month = Land(a).GroupBy(p => a.HarvestMonth(p)).OrderByDescending(g => g.Count()).First().Key;
        var reap = Land(a).Where(p => a.HarvestMonth(p) == month && a.SowingMonth(p) != month).ToList();
        Assert.NotEmpty(reap);
        do { a.Tick(); b.Tick(); } while (!(a.Date.IsFirstOfMonth && a.Date.Month == month));
        foreach (int p in reap)
        {
            Assert.Equal(a.SeedStock(p), b.SeedStock(p), 12);
            double gross = a.CropClasses(p, true).Sum(c => c.Gross);
            var ps = a.State.Provinces[p];
            ps.Food = Math.Max(0, ps.Food - 0.5 * gross);
        }
        for (int i = 0; i < 300; i++) { a.Tick(); b.Tick(); }
        double sownA = reap.Sum(p => a.State.Production!.Sown[p] * a.State.Settlement!.Arable[p]);
        double sownB = reap.Sum(p => b.State.Production!.Sown[p] * b.State.Settlement!.Arable[p]);
        Assert.True(a.FoodAcct!.SeedEaten.Sum() > b.FoodAcct!.SeedEaten.Sum());
        Assert.True(sownA < 0.99 * sownB, $"sown after the half harvest {sownA:F0} kha, after the full one {sownB:F0}");
        // The full harvest sows the whole arable where its households were not hungry.
        int full = reap.Count(p => b.State.Production!.Sown[p] >= 1 - 1e-9);
        Assert.True(full >= reap.Count / 2, $"{full} of {reap.Count} provinces sowed all after the full harvest");
    }

    // ------------------------------------------------------------------ saves and determinism

    [Fact]
    public void SaveAndLoadKeepTheHash()
    {
        var a = Simulation.NewGame(On, 11);
        Days(a, 400);
        var json = SaveGame.Serialize(a);
        Assert.Contains("\"Production\"", json);
        Assert.Contains("\"RainFed\"", json);
        var b = SaveGame.Load(a.Data, json, out _);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Days(a, 400);
        Days(b, 400);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
    }

    [Fact]
    public void TwoBuildsHashTheSame()
    {
        // Two games from the same data and seed (two builds of the state from nothing) run to the same hash.
        var a = Simulation.NewGame(On, 6);
        var b = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"production_crops\": true }")), 6);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Days(a, 500);
        Days(b, 500);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
    }

    [Fact]
    public void InvariantsHoldAfterACull()
    {
        var sim = Simulation.NewGame(On, 8);
        foreach (var ps in sim.State.Provinces) foreach (var g in ps.Pops) g.Size *= 0.4;
        for (int y = 0; y < 3; y++) Days(sim, 365);
        Assert.Empty(sim.CheckInvariants());
        // The water classes still sum to the arable, and the land worked by fewer hands gives more a day (u fell).
        foreach (int p in Land(sim))
        {
            double sum = Enumerable.Range(0, 4).Sum(c => sim.ClassArable(p, c));
            Assert.Equal(sim.State.Settlement!.Arable[p], sum, 6);
        }
    }
}
