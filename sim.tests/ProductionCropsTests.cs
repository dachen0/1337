using Sim.Data;

namespace Sim.Tests;

/// <summary>
/// Production, stage P1c: crops held by peoples (sim/Systems/ProductionCrops.cs, sim/Data/CropDefs.cs; design
/// production.md §14 P1c; research P§1.13). A province's systems are those its climate and land allow among what its
/// people hold; what is held comes from the crops records; crops pass between peoples by contact where they out-yield
/// what is grown; a people without crops forages, and every coast is fished.
/// </summary>
[Collection("world")]
public class ProductionCropsTests
{
    readonly WorldFixture w;
    public ProductionCropsTests(WorldFixture fixture) { w = fixture; }

    GameData? on, maizeWorld;
    GameData On => on ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"production_crops\": true }"));

    /// <summary>A rain-fed maize plot that matches everywhere and yields twice north-west dry grain: a crop that out-yields wherever it comes.</summary>
    const string MaizePlot = """
        { "test_maize_plot": {
            "name": "Maize plot (test)", "water": "rain_fed", "order": 0, "crops": ["maize"],
            "level": 4, "level_range": [3, 5], "days": 50, "days_range": [40, 60],
            "alpha": 0.3, "floor_output": 2.5, "ceiling": 2, "seed": 0.02, "feed": 0, "fallow": 0.3,
            "draught_share": 0, "draught_hand": 1, "crop_days": 0.5, "weather": 1, "sowing_lag": 6,
            "stock": 0, "increase": 0.15,
            "season_min": 0, "season_full": 0, "rain_min": 0, "rain_full": 0, "fit_floor": 1,
            "sources": { "level": "test", "days": "test", "alpha": "test", "floor_output": "test", "ceiling": "test", "seed": "test",
              "feed": "test", "fallow": "test", "draught_share": "test", "draught_hand": "test", "crop_days": "test", "weather": "test",
              "sowing_lag": "test", "fit": "test", "stock": "test", "increase": "test" } } }
        """;
    GameData MaizeWorld => maizeWorld ??= GameData.Load(WorldFixture.WithFile(WorldFixture.WithDefines(w.Source, "{ \"production_crops\": true }"), "common/farming/99_test_maize.json", MaizePlot));

    static IEnumerable<int> Land(Simulation sim) =>
        Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 1e-6);

    ulong Mask(params string[] ids) => On.CropMask(ids);

    [Fact]
    public void ARecordsStaplesAndAnimalsSayWhatItsPeopleHold()
    {
        var d = On;
        // The sweet potato is not the potato, wild rice not rice (the "not" phrases); the plough comes with wheat or rice
        // and draught cattle, not with the tsetse belt's dwarf cattle; double-cropped rice brings the early rice.
        Assert.Equal(Mask("sweet_potato", "maize"), d.CropsOfRecord(new[] { "sweet potato", "maize", "squash" }, new[] { "dog" }, null));
        Assert.Equal(0UL, d.CropsOfRecord(new[] { "wild rice", "fish", "berries" }, new[] { "dogs" }, null));
        Assert.Equal(Mask("wheat_barley", "plough", "herding"), d.CropsOfRecord(new[] { "wheat_barley" }, new[] { "cattle", "sheep" }, null));
        Assert.Equal(Mask("millet_sorghum", "roots", "herding"), d.CropsOfRecord(new[] { "sorghum", "yams (north)" }, new[] { "dwarf cattle (N'Dama)", "goats" }, "hoe_millet_sorghum"));
        Assert.Equal(Mask("rice", "early_rice", "plough", "herding"), d.CropsOfRecord(new[] { "wet rice", "lychee and fruit" }, new[] { "water_buffalo", "pigs" }, "wet_rice_double"));
        // A record whose system names crops it does not list holds the system's first.
        Assert.Equal(Mask("wheat_barley", "plough", "herding"), d.CropsOfRecord(new[] { "fruit and grain" }, new[] { "cattle", "camels" }, "irrigated_valley"));
        // Andean tubers, the potato among them.
        Assert.Equal(Mask("potato", "maize", "herding"), d.CropsOfRecord(new[] { "potato (bitter and sweet)", "oca", "maize" }, new[] { "llama", "guinea pig" }, null));
    }

    [Fact]
    public void AWorldWithoutCropsRecordsHoldsTheOldWorlds()
    {
        var sim = Simulation.NewGame(On, 3);
        Assert.False(sim.Data.CropsFromWorld);
        foreach (int p in Land(sim))
        {
            Assert.Equal(sim.Data.CropsDefaultMask, sim.HeldMask(p));
            Assert.NotEqual("maize_beans", sim.MainFarmingSystem(p).Id);
            Assert.NotEqual("potato_and_grain", sim.MainFarmingSystem(p).Id);
            Assert.Equal("crop", sim.MainFarmingSystem(p).Kind);
        }
    }

    [Fact]
    public void APeopleWithoutCropsForagesAndOneWithoutBeastsKeepsNone()
    {
        var sim = Simulation.NewGame(On, 3);
        int p = Land(sim).OrderByDescending(q => sim.TotalPop(q)).First();
        double before = sim.State.Provinces[p].NormalHarvest;
        Assert.NotEmpty(sim.CropClasses(p));
        for (int c = 0; c < sim.Data.CropDefs.Count; c++) sim.SetCropShare(p, c, 0);
        Assert.Equal(0UL, sim.HeldMask(p));
        Assert.Equal("forage", sim.MainFarmingSystem(p).Kind);
        Assert.Empty(sim.CropClasses(p));
        Assert.Null(sim.GrassClass(p, false));
        Assert.Equal(0, sim.HerdNormal(p, out _));
        var wild = sim.WildClasses(p);
        var forage = wild.Single(c => c.System.Kind == "forage");
        // All its land but nothing grazed is ranged, and the grass too (no beasts): the province's land.
        Assert.Equal(sim.LandKha(p), forage.Area, 6);
        Assert.True(forage.Net > 0);
        // Foragers feed far fewer than farmers on the same land.
        double food = sim.WildFood(p, false);
        Assert.True(food > 0 && food < 0.25 * before, $"foraging {food:F2}k rations against farming's {before:F2}k");
    }

    [Fact]
    public void ACropSpreadsByContactWhereItOutYieldsAndNotWhereItDoesNot()
    {
        var sim = Simulation.NewGame(MaizeWorld, 3);
        var d = sim.Data;
        int crop = d.CropDefs.IndexOf("maize"), nc = d.CropDefs.Count;
        Assert.DoesNotContain(Land(sim), x => sim.MainFarmingSystem(x).Id == "test_maize_plot"); // nobody holds maize in the Old World
        // A province and a land neighbour of the same realm and a farmed rain-fed class.
        int p = -1, q = -1;
        foreach (int x in Land(sim))
        {
            if (sim.ClassArable(x, 0) <= 0) continue;
            int y = sim.Map.Provinces[x].Neighbors.FirstOrDefault(n => !sim.Map.Provinces[n].Sea && sim.TotalPop(n) > 1e-6, -1);
            if (y < 0) continue;
            p = x; q = y; break;
        }
        Assert.True(p >= 0);
        var was = sim.MainFarmingSystem(p);
        sim.SetCropShare(q, crop, 1);
        Assert.Equal("test_maize_plot", sim.MainFarmingSystem(q).Id); // held: its system replaces what out-yields less
        double Share(int x) => sim.State.Production!.CropShare[x * nc + crop];
        var taken = new List<int>();
        sim.CropTakenUp += (x, c, _) => { if (c == crop) taken.Add(x); };
        sim.CropSpreadYear();
        double s1 = Share(p);
        Assert.True(s1 > 0 && s1 < d.Defines.ProductionCropHeld, $"after a year {s1:F3}: slowly, not at once");
        int years = 1;
        while (Share(p) < d.Defines.ProductionCropHeld && years < 200) { sim.CropSpreadYear(); years++; }
        Assert.Contains(p, taken);
        Assert.InRange(years, 5, 60); // a province in one to a few decades (McCann; Ho; Nunn and Qian)
        Assert.Equal("test_maize_plot", sim.MainFarmingSystem(p).Id);
        Assert.NotEqual(was.Id, sim.MainFarmingSystem(p).Id);
        // It goes on to the neighbours' neighbours: by land, slowly.
        Assert.True(Land(sim).Count(x => Share(x) > 0) > 2);
        Assert.True(Land(sim).Count(x => Share(x) >= d.Defines.ProductionCropHeld) < Land(sim).Count());
    }

    [Fact]
    public void ACropThatOpensNothingBetterIsNotTakenUp()
    {
        // The plough does not spread (Goody 1971: not south of Ethiopia before the tsetse and the herds are built): take it
        // from one province whose neighbours hold it, and it does not come back.
        var sim = Simulation.NewGame(On, 3);
        var d = sim.Data;
        int plough = d.CropDefs.IndexOf("plough"), nc = d.CropDefs.Count;
        int p = Land(sim).First(x => sim.Map.Provinces[x].Neighbors.Any(n => !sim.Map.Provinces[n].Sea && sim.TotalPop(n) > 1e-6));
        sim.SetCropShare(p, plough, 0);
        for (int k = 0; k < 20; k++) sim.CropSpreadYear();
        Assert.Equal(0, sim.State.Production!.CropShare[p * nc + plough]);
        // Rice is held everywhere in a world without records: nothing to take up, nothing changes.
        var before = Land(sim).Select(x => sim.MainFarmingSystem(x).Id).ToArray();
        for (int k = 0; k < 5; k++) sim.CropSpreadYear();
        Assert.Equal(before, Land(sim).Select(x => sim.MainFarmingSystem(x).Id).ToArray());
    }

    [Fact]
    public void TheCoastIsFishedAndTheReefGivesMore()
    {
        var sim = Simulation.NewGame(On, 3);
        int p = Land(sim).Where(x => sim.CoastKm(x) > 0).OrderByDescending(x => sim.CoastKm(x)).First();
        var fish = sim.WildClasses(p).Single(c => c.System.Kind == "fish");
        double reef = Math.Abs(sim.Latitude(p)) <= sim.Data.Defines.ProductionFishReefLat ? sim.Data.Defines.ProductionFishReef : 1;
        Assert.Equal(sim.CoastKm(p) * sim.Data.Defines.ProductionFishBeltKm * 0.1 * reef, fish.Area, 9);
        Assert.True(fish.Net > 0 && fish.Hands > 0);
        // A day's fishing returns about a marginal crop day's at custom (Newton et al. 2007; Kelly 1995).
        Assert.InRange(fish.System.Level / fish.System.Days, 0.01, 0.05);
        // Inland, no fishing.
        int inland = Land(sim).First(x => sim.CoastKm(x) == 0);
        Assert.DoesNotContain(sim.WildClasses(inland), c => c.System.Kind == "fish");
    }

    [Fact]
    public void FoodAccountClosesWithTheWild()
    {
        var sim = Simulation.NewGame(On, 4);
        int p = Land(sim).OrderByDescending(q => sim.TotalPop(q)).First();
        for (int c = 0; c < sim.Data.CropDefs.Count; c++) sim.SetCropShare(p, c, 0); // a people of foragers
        for (int i = 0; i < 2 * 365; i++) sim.Tick();
        Assert.True(sim.State.Provinces[p].Harvested > 0);
        Assert.Equal("forage", sim.MainFarmingSystem(p).Kind);
        Assert.Empty(sim.CropClasses(p));
    }
}
