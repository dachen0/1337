using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Production, stage P5a: herds as a stock of beasts by kind (sim/Systems/ProductionHerds.cs; docs/design/production.md
/// §14 P5a; research P§1.14). Paired cases on constructed herds: take the oxen, a murrain, a short crop, a famine, the
/// sheep halved; and the books closing.
/// </summary>
[Collection("world")]
public class ProductionHerdsTests
{
    readonly WorldFixture w;
    public ProductionHerdsTests(WorldFixture fixture) { w = fixture; }

    GameData? on, without, hands;
    GameData On => on ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"production_crops\": true, \"production_herds\": true }"));
    GameData Without => without ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"production_crops\": true }"));
    GameData Hands => hands ??= GameData.Load(WorldFixture.WithDefines(w.Source,
        "{ \"production_crops\": true, \"production_herds\": true, \"production_hands\": true }"));

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    static IEnumerable<int> Land(Simulation sim) =>
        Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 1e-6);

    static int Kind(Simulation sim, string id) => sim.Data.Beasts.IndexOf(id);

    static double B(Simulation sim, int p, string id) => sim.Beasts(p, Kind(sim, id));

    static void SetB(Simulation sim, int p, string id, double head)
    {
        var pr = sim.State.Production!;
        pr.Beasts[p * sim.Data.Beasts.Count + Kind(sim, id)] = head;
        double lu = 0;
        foreach (var b in sim.Data.Beasts.All) lu += pr.Beasts[p * sim.Data.Beasts.Count + b.Index] * b.Lu;
        pr.Herd[p] = lu;
        sim.HerdsChanged();
    }

    /// <summary>A normal year at the harvest for the province (the weather's factor 1), then its herds' year.</summary>
    static void NormalYear(Simulation sim, int p)
    {
        sim.State.Provinces[p].HarvestFactor = 1;
        sim.HerdYear(p);
    }

    /// <summary>Provinces with arable, a draught need and grass worked by herders in 1337.</summary>
    static List<int> Mixed(Simulation sim) => Land(sim).Where(p =>
        B(sim, p, "oxen") > 1e-3 && B(sim, p, "sheep_goats") > 1e-3 && sim.State.Production!.HerdBase[p * 6 + 1] > 1e-6
        && sim.CropClasses(p).Any(c => c.System.DraughtHead > 0 && c.Area > 1)).ToList();

    [Fact]
    public void TheStartIsP1bsHerdByKind()
    {
        var a = Simulation.NewGame(On, 5);
        var b = Simulation.NewGame(Without, 5);
        Assert.True(a.ProductionHerdsOn);
        Assert.Empty(b.State.Production!.Beasts);
        Assert.NotEmpty(Mixed(a));
        int k = a.Data.Beasts.Count, moved = 0, kept = 0;
        foreach (int p in Land(a))
        {
            // The same livestock units as P1b's herd, now by kind, at most what the herders keep (the grass's units the
            // area their days work at the system's least care); the same food in a normal year (the grass's with it).
            // Where the game's first day was a harvest the herds have had a year since: P1b's and P5a's years differ.
            double lu = 0;
            foreach (var d in a.Data.Beasts.All) lu += a.State.Production!.Beasts0[p * k + d.Index] * d.Lu;
            Assert.True(lu <= b.State.Production!.Herd0[p] + 1e-6);
            if (a.GrassClass(p, false, withHerd: false, capacity: true) is { } gc)
                Assert.True(a.State.Production!.HerdBase[p * 6 + 2] <= gc.Workable * gc.System.Stock * gc.Climate + 1e-9);
            if (lu < b.State.Production!.Herd0[p] - 1e-6) { kept++; continue; }
            Assert.Equal(b.State.Provinces[p].NormalHarvest, a.State.Provinces[p].NormalHarvest, 6);
            if (Math.Abs(b.Herd(p) - b.State.Production!.Herd0[p]) > 1e-12 || Math.Abs(a.Herd(p) - b.State.Production!.Herd0[p]) > 1e-9) { moved++; continue; }
            foreach (var c in a.CropClasses(p)) Assert.Equal(1, c.DraughtDays, 9);
            for (int i = 0; i < k; i++) Assert.Equal(a.State.Production!.Beasts0[p * k + i], a.State.Production!.Beasts[p * k + i]);
        }
        Assert.True(moved < Land(a).Count() / 4, $"{moved} herds had a harvest on the first day");
        Assert.True(kept < Land(a).Count() / 2, $"{kept} herds bound by their keepers");
    }

    [Fact]
    public void NoPairWorksMoreThanFifteenHectares()
    {
        // Design P5 wrong-if: a team ploughs no more than 15 ha a year. Where the teams cover the arable, the hectares
        // a pair of ox-equivalents works (the rest are worked by hand at draught_hand times the days).
        var sim = Simulation.NewGame(On, 5);
        int k = sim.Data.Beasts.Count, n = 0;
        foreach (int p in Land(sim))
        {
            double arable = 0, need = 0, work = 0;
            foreach (var c in sim.CropClasses(p)) { arable += c.Area; need += c.Area * c.System.DraughtHead; }
            if (need <= 1e-9) continue;
            foreach (var d in sim.Data.Beasts.All) work += sim.Beasts(p, d.Index) * d.Draught;
            if (work <= 1e-9) continue;
            double ploughed = arable * Math.Min(1, work / need), pairs = work / 2;
            Assert.True(ploughed / pairs <= 15 + 1e-9, $"{sim.ProvinceName(p)}: {ploughed / pairs:F1} ha a pair");
            n++;
        }
        Assert.True(n > 0);
    }

    [Fact]
    public void TakeTheOxenAndTheSameHandsGrowLess()
    {
        // Paired: the same province, the same hands, with and without its draught beasts. Without, the draught tasks are
        // done by hand at draught_hand times the days: the customary days a hectare rise and the harvest falls.
        var with = Simulation.NewGame(On, 5);
        var take = Simulation.NewGame(On, 5);
        int p = Mixed(with).OrderByDescending(x => with.CropClasses(x).Sum(c => c.Area)).First();
        double before = take.NormalHarvestOf(p);
        SetB(take, p, "oxen", 0);
        SetB(take, p, "horses", 0);
        double taken = take.NormalHarvestOf(p);
        var cls = take.CropClasses(p).First(c => c.System.DraughtHead > 0);
        double s = cls.System.DraughtShare, m = cls.System.DraughtHand;
        Assert.Equal(((1 - s) + s * m) / 1, cls.DraughtDays, 6); // 1337's cover was full
        Assert.True(taken < before, $"{taken} against {before}");
        Assert.Equal(before, with.NormalHarvestOf(p), 9);
        // The team is reared back from the cattle's steers (half their calves at most), not at once.
        double t0 = with.Beasts(p, Kind(with, "oxen"));
        for (int y = 0; y < 30; y++) NormalYear(take, p);
        Assert.InRange(B(take, p, "oxen"), 0.8 * t0, 1.0 * t0 + 1e-9);
        // The horses breed back slowly (a mare foals one year in two or three): the harvest is between.
        Assert.InRange(take.NormalHarvestOf(p), taken + 1e-9, before + 1e-9);
    }

    [Fact]
    public void AMurrainKillsTheCattleTheirHidesAreCountedAndTheHerdBreedsBack()
    {
        // Slavin 2012: about 62% of bovines in England and Wales died in 1319–20; the herds took years to recover.
        var sim = Simulation.NewGame(On, 5);
        sim.EnsureFoodAccount();
        sim.HerdAcct = new HerdLog(sim.Map.Count, sim.Data.Beasts.Count);
        int p = Mixed(sim).First();
        double cattle = B(sim, p, "cattle"), oxen = B(sim, p, "oxen"), sheep = B(sim, p, "sheep_goats"), lu0 = sim.Herd(p);
        double dead = sim.StrikeBeasts(p, "bovine", 0.62);
        Assert.Equal(0.62 * (cattle + oxen), dead, 9);
        Assert.Equal(0.38 * cattle, B(sim, p, "cattle"), 9);
        Assert.Equal(sheep, B(sim, p, "sheep_goats"));
        // Nothing from nothing: a hide comes from a dead beast.
        var log = sim.HerdAcct;
        int kc = Kind(sim, "cattle"), ko = Kind(sim, "oxen");
        Assert.Equal(0.62 * (cattle + oxen), log.Total(log.Hides, kc) + log.Total(log.Hides, ko), 9);
        Assert.Equal(lu0 - sim.Herd(p), sim.FoodAcct!.HerdKilled[p], 9);
        sim.HerdsChanged();
        // Ploughing falls with the oxen where the horses do not cover the arable's draught.
        double need = sim.CropClasses(p).Sum(c => c.Area * c.Sown * c.System.DraughtHead), work = 0;
        foreach (var d in sim.Data.Beasts.All) work += sim.Beasts(p, d.Index) * d.Draught;
        foreach (var c in sim.CropClasses(p).Where(c => c.System.DraughtHead > 0))
            if (work < need * sim.State.Production!.HerdBase[p * 6 + 3] - 1e-9) Assert.True(c.DraughtDays > 1);
            else Assert.Equal(1, c.DraughtDays, 9);
        NormalYear(sim, p);
        double after1 = B(sim, p, "cattle");
        Assert.InRange(after1, 0.38 * cattle * 1.01, 0.38 * cattle * (1 + sim.Data.Beasts[kc].Birth)); // less the steers reared as oxen
        for (int y = 0; y < 25; y++) NormalYear(sim, p);
        Assert.InRange(B(sim, p, "cattle"), 0.9 * cattle, cattle + 1e-9);
    }

    [Fact]
    public void SheepAndPigsRestockFasterThanCattle()
    {
        // Dahl & Hjort 1976: small stock grow much faster than cattle or camels (and die faster in a drought).
        var sim = Simulation.NewGame(On, 5);
        int p = Mixed(sim).First();
        double c0 = B(sim, p, "cattle"), s0 = B(sim, p, "sheep_goats"), g0 = B(sim, p, "pigs");
        SetB(sim, p, "cattle", 0.5 * c0);
        SetB(sim, p, "sheep_goats", 0.5 * s0);
        if (g0 > 0) SetB(sim, p, "pigs", 0.5 * g0);
        for (int y = 0; y < 3; y++) NormalYear(sim, p);
        double c = B(sim, p, "cattle") / c0, s = B(sim, p, "sheep_goats") / s0;
        Assert.True(s > c, $"sheep {s:F3} cattle {c:F3} of their targets after three years");
        if (g0 > 0) Assert.True(B(sim, p, "pigs") / g0 >= s - 1e-9);
    }

    [Fact]
    public void AShortCropKillsBeastsTheWinterCannotFeedAndTheirMeatIsEaten()
    {
        // The winter's feed is the hay and the crop's straw and fodder: a harvest at half kills the farms' beasts the
        // winter cannot carry; the meat above the normal offtake goes into the food in hand, and the books close.
        var sim = Simulation.NewGame(On, 5);
        sim.EnsureFoodAccount();
        sim.HerdAcct = new HerdLog(sim.Map.Count, sim.Data.Beasts.Count);
        int p = Mixed(sim).First();
        var ps = sim.State.Provinces[p];
        double food0 = ps.Food, lu0 = sim.Herd(p);
        ps.HarvestFactor = 0.5;
        sim.HerdYear(p);
        Assert.True(sim.Herd(p) < 0.95 * lu0, $"{sim.Herd(p)} of {lu0}");
        Assert.True(ps.Food > food0);
        Assert.Equal(ps.Food - food0, sim.FoodAcct!.Slaughtered[p], 9);
        var log = sim.HerdAcct;
        double meat = 0;
        for (int i = 0; i < sim.Data.Beasts.Count; i++) meat += log.Meat[p * sim.Data.Beasts.Count + i];
        Assert.Equal(ps.Food - food0, meat, 9);
        // The units born less those gone are the herd's change.
        Assert.Equal(sim.Herd(p) - lu0, sim.FoodAcct.HerdBorn[p] - sim.FoodAcct.HerdKilled[p], 9);
        // Hides from every beast that died or was killed.
        int k = sim.Data.Beasts.Count;
        for (int i = 0; i < k; i++)
            Assert.Equal((log.Died[p * k + i] + log.Killed[p * k + i]) * sim.Data.Beasts[i].Hide, log.Hides[p * k + i], 9);
        // A normal year after: nothing killed beyond the normal offtake, nothing into the food.
        double food1 = ps.Food;
        for (int y = 0; y < 30; y++) NormalYear(sim, p);
        double food2 = ps.Food;
        NormalYear(sim, p);
        Assert.Equal(food2, ps.Food, 9);
        Assert.True(food2 >= food1);
    }

    [Fact]
    public void FamineEatsTheSmallStockFirstAndKeepsTheTeam()
    {
        var sim = Simulation.NewGame(On, 5);
        sim.EnsureFoodAccount();
        int p = Mixed(sim).First();
        double s0 = B(sim, p, "sheep_goats"), o0 = B(sim, p, "oxen"), c0 = B(sim, p, "cattle"), g0 = B(sim, p, "pigs");
        double pop = sim.TotalPop(p);
        double first = sim.FamineReserves(p, 0, pop);
        Assert.True(first > 0);
        Assert.Equal(o0, B(sim, p, "oxen"));
        Assert.Equal(c0, B(sim, p, "cattle"));
        Assert.True(B(sim, p, "pigs") < g0 || B(sim, p, "sheep_goats") < s0);
        for (int m = 0; m < 60; m++) sim.FamineReserves(p, 0, pop);
        double keep = sim.D.ProductionHerdKeep;
        Assert.Equal(keep * s0, B(sim, p, "sheep_goats"), 6);
        Assert.Equal(keep * c0, B(sim, p, "cattle"), 6);
        Assert.InRange(B(sim, p, "oxen"), keep * o0 - 1e-6, o0);
        Assert.True(sim.FoodAcct!.SlaughterEaten[p] > 0);
    }

    [Fact]
    public void TheWoolSoldFollowsTheSheep()
    {
        // The province's goods job sells the fleeces of its sheep: halve the flock and the job's output halves.
        var sim = Simulation.NewGame(On, 5);
        static bool Wool(Simulation sim, int p, JobSlot s) => s.Origin == JobOrigin.Land && s.Food <= 0 && s.Source == sim.GoodsOf(p)!.Name;
        var cands = Land(sim).Where(p => sim.GoodsOf(p)?.Id == "wool" && sim.Jobs(p).Slots.Any(s => Wool(sim, p, s))).ToList();
        Assert.NotEmpty(cands);
        int p = cands.First();
        var slot = sim.Jobs(p).Slots.First(s => Wool(sim, p, s));
        Assert.Equal(1, sim.HerdGoodsFactor(p, slot), 9);
        double s0 = B(sim, p, "sheep_goats");
        SetB(sim, p, "sheep_goats", 0.5 * s0);
        Assert.InRange(sim.HerdGoodsFactor(p, slot), 0.5 - 1e-9, 0.6); // other fleeces (llamas, yaks, camels) where held
        // Any other job is not the herd's.
        foreach (var s in sim.Jobs(p).Slots.Where(s => !Wool(sim, p, s)))
            Assert.Equal(1, sim.HerdGoodsFactor(p, s));
    }

    [Fact]
    public void AHerdingHandsReturnCountsTheRestockingOfAHerdBelowItsLand()
    {
        // With the herd below what its land carries, a herding hand's care breeds it back: the hand's return counts that
        // (the herd as capital); at a full herd there is nothing to restock.
        var sim = Simulation.NewGame(Hands, 5);
        int p = Mixed(sim).First();
        Assert.Equal(0, sim.HerdRestock(p, 1), 9);
        SetB(sim, p, "sheep_goats", 0.5 * B(sim, p, "sheep_goats"));
        SetB(sim, p, "cattle", 0.5 * B(sim, p, "cattle"));
        Assert.True(sim.HerdRestock(p, 1) > 0);
        Assert.True(sim.HerdRestock(p, 0.5) < sim.HerdRestock(p, 1));
    }

    [Fact]
    public void FoodAccountClosesWithHerdsAndHandsOn()
    {
        var sim = Simulation.NewGame(Hands, 3);
        sim.EnsureFoodAccount();
        foreach (var ps in sim.State.Provinces) foreach (var g in ps.Pops) g.Size *= 0.5;
        double transit0 = sim.FoodInTransit();
        for (int i = 0; i < 800; i++)
        {
            sim.Tick();
            if (sim.Date.IsFirstOfMonth) sim.SampleFoodAccount();
        }
        Assert.True(sim.FoodAcct!.HerdBorn.Sum() > 0 && sim.FoodAcct.HerdKilled.Sum() > 0);
        ProductionTests.AssertFoodAccountCloses(sim, transit0);
    }

    [Fact]
    public void SavesAtSeveralPointsRunOnInLockstep()
    {
        var a = Simulation.NewGame(Hands, 11);
        foreach (int days in new[] { 200, 300, 500 })
        {
            Days(a, days);
            var json = SaveGame.Serialize(a);
            Assert.Contains("\"Beasts\"", json);
            var b = SaveGame.Load(a.Data, json, out _);
            Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
            var c = SaveGame.Load(a.Data, json, out _);
            Days(b, 400);
            Days(c, 400);
            Assert.Equal(SaveGame.StateHash(b.State), SaveGame.StateHash(c.State));
        }
        // A game saved before the herds by kind: they start from the herd as it stands.
        var d = Simulation.NewGame(Without, 11);
        Days(d, 300);
        var e = SaveGame.Load(On, SaveGame.Serialize(d), out _);
        Days(e, 400);
        Assert.Equal(e.Map.Count * e.Data.Beasts.Count, e.State.Production!.Beasts.Length);
    }

    [Fact]
    public void OffNothingIsHeldByKind()
    {
        var sim = Simulation.NewGame(Without, 5);
        Days(sim, 400);
        Assert.False(sim.ProductionHerdsOn);
        Assert.Empty(sim.State.Production!.Beasts);
        Assert.Equal(0, sim.Beasts(Land(sim).First(), 0));
    }
}
