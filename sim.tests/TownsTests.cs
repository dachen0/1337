using System.Text.Json;
using Sim.Data;
using Sim.Map;
using Sim.State;

namespace Sim.Tests;

/// <summary>Towns, stage 1: the town record (sim/Systems/Urban.cs, UrbanProvision.cs; docs/design/towns_record.md).</summary>
[Collection("world")]
public class TownsTests(WorldFixture w)
{
    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    static GameData World(string id, string defines = "")
    {
        var root = WorldFixture.FindRoot();
        IDataSource src = new LayeredDataSource(Path.Combine(root, "data"), null, WorldInfo.Find(root, id));
        return GameData.Load(defines.Length > 0 ? WorldFixture.WithDefines(src, defines) : src);
    }

    const string On = "{ \"towns_enabled\": true }";
    /// <summary>The record as the readers had it before: the trading classes only, nobody moving in, the fitted density.</summary>
    const string AsBefore = "{ \"towns_enabled\": true, \"town_seat_classes\": {}, \"town_follow_classes\": [], \"town_migration_rate\": 0, \"town_density_fixed_km2\": 10000 }";

    GameData? on, asBefore;
    GameData DataOn => on ??= GameData.Load(WorldFixture.WithDefines(w.Source, On));
    GameData DataAsBefore => asBefore ??= GameData.Load(WorldFixture.WithDefines(w.Source, AsBefore));

    static IEnumerable<int> Land(Simulation sim) => Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea);

    /// <summary>A realm of the test world with a capital and at least four provinces it holds, and its provinces.</summary>
    static (Country C, List<int> Provs) Realm(Simulation sim)
    {
        foreach (var c in sim.State.Countries.Where(c => c.Alive && c.Capital >= 0).OrderBy(c => c.Id))
        {
            var provs = Land(sim).Where(p => sim.State.Provinces[p].Owner == c.Id && sim.State.Provinces[p].Controller == c.Id).ToList();
            if (provs.Count >= 4 && provs.Contains(c.Capital)) return (c, provs);
        }
        throw new InvalidOperationException("no realm of four provinces in the test world");
    }

    /// <summary>The test world with towns on and a constructed grain flow: the realm's other provinces send
    /// <paramref name="shi"/> a year to its capital through one canal at the capital.</summary>
    GameData WithFlow(double shi, string defines = On)
    {
        var probe = Simulation.NewGame(DataOn, 5);
        var (c, provs) = Realm(probe);
        var start = new UrbanStartDef();
        start.Works.Add(new UrbanWorkDef { Id = "test:canal", Name = "The test canal", Kind = "canal", Province = c.Capital, Condition = 0.8 });
        start.Flows.Add(new UrbanFlowDef
        {
            Id = "test:tribute", Name = "Test tribute", Owner = c.Tag, Route = "canal", Shi = shi, To = c.Capital,
            From = provs.Where(p => p != c.Capital).Select(p => new UrbanFlowSourceDef { Province = p, Weight = 1 }).ToList(),
            Via = new List<string> { "test:canal" },
        });
        var json = JsonSerializer.Serialize(start, Json.DataWrite);
        return GameData.Load(WorldFixture.WithFile(WorldFixture.WithDefines(w.Source, defines), "history/towns.json", json));
    }

    // ------------------------------------------------------------------ off

    [Fact]
    public void OffEveryReaderAsMain()
    {
        // Golden hashes taken from main's code without the record's (the test world at 4b8bd46; Earth and the globe at
        // ce77628, after the sea passages; save format 16), with the same days run: with the switch off nothing is saved
        // and every reader (disease, markets, wages, know-how, the statistics, population) reads what it read before.
        var sim = Simulation.NewGame(w.Data, 3);
        Assert.False(sim.UrbanOn);
        Assert.Null(sim.State.Urban);
        sim.State.Version = 16; // pinned, so that a later format bump alone does not change the hashes
        Assert.Equal("D05590F3EAF4B99D", SaveGame.StateHash(sim.State));
        Days(sim, 800);
        Assert.Equal("562FAA1EE5CD5A0B", SaveGame.StateHash(sim.State));
        Assert.DoesNotContain("\"Urban\"", SaveGame.Serialize(sim));

        // Earth (seed 1) reads its new history/towns.json and saves nothing of it.
        var e = Simulation.NewGame(World("earth"), 1);
        Assert.Null(e.State.Urban);
        e.State.Version = 16;
        Assert.Equal("9CF76C7C82DB903C", SaveGame.StateHash(e.State));
        Days(e, 120);
        Assert.Equal("294B91C068BA1E9A", SaveGame.StateHash(e.State));
    }

    [SlowFact]
    public void OffGlobeAsMain()
    {
        var g = Simulation.NewGame(World("globe"), 1);
        Assert.Null(g.State.Urban);
        Assert.NotEmpty(g.Data.UrbanStart.Flows); // read, and not used
        g.State.Version = 16;
        Assert.Equal("FAED7B05B4D1DB15", SaveGame.StateHash(g.State));
        Days(g, 31);
        Assert.Equal("11D4B6EDFEB2A0DF", SaveGame.StateHash(g.State));
    }

    // ------------------------------------------------------------------ the readers

    [Fact]
    public void ReadersReadTheRecord()
    {
        // Paired at the start: the record set to what the readers computed before gives each of them the same town.
        var off = Simulation.NewGame(w.Data, 4);
        var same = Simulation.NewGame(DataAsBefore, 4);
        Assert.True(same.UrbanOn);
        foreach (int p in Land(off))
        {
            Assert.Equal(off.TownPeople(p), same.TownPeople(p), 9);
            Assert.Equal(off.TownPeople(p), same.UrbanPeople(p), 9);
        }
        Assert.Equal(10000, same.D.TownDensityFixedKm2);

        // With the record as built, every reader reads it: disease's town, the town count, the market town's size.
        var sim = Simulation.NewGame(DataOn, 4);
        int seatTowns = 0;
        foreach (int p in Land(sim))
        {
            double t = sim.UrbanPeople(p);
            Assert.Equal(t, sim.TownPeople(p), 12);
            Assert.Equal(t >= sim.D.TownMinK, sim.UrbanIsTown(p));
            Assert.True(t <= sim.TotalPop(p) + 1e-9);
            Assert.True(sim.UrbanCountryPeople(p) >= -1e-9);
            if (t > off.TownPeople(p) + 1e-9) seatTowns++;
            if (t > 0)
            {
                // Density from the built area: people over the area the 1300 fit gives a town of that size.
                double ha = sim.UrbanAreaHa(p);
                Assert.Equal(0.119 * Math.Pow(t * 1000, 0.714), ha, 6);
                Assert.Equal(t * 1000 / (ha / 100), sim.UrbanDensityKm2(p), 6);
            }
        }
        Assert.True(seatTowns > 0, "the seats' households add to their towns");
        // The statistics' urban share is the record's.
        double all = Land(sim).Sum(p => sim.TotalPop(p)), towns = Land(sim).Sum(p => sim.UrbanPeople(p));
        Assert.Equal(towns / all, sim.UrbanWorldShare, 9);
    }

    [Fact]
    public void DensityFollowsSize()
    {
        // The derived density rises with the town (people grow faster than the area: exponent 0.714 < 1): a town of
        // 2,000 is about 7,400 a km², one of 10,000 about 11,700 and one of 100,000 about 22,500.
        var sim = Simulation.NewGame(DataOn, 4);
        foreach (var (n, d) in new[] { (2.0, 7400.0), (10.0, 11700.0), (100.0, 22500.0) })
        {
            double ha = 0.119 * Math.Pow(n * 1000, 0.714);
            Assert.InRange(n * 1000 / (ha / 100), d * 0.97, d * 1.03);
        }
    }

    // ------------------------------------------------------------------ the flows

    [Fact]
    public void FlowMovesFoodAndLosesNone()
    {
        var sim = Simulation.NewGame(WithFlow(400_000), 5);
        var u = sim.State.Urban!;
        var f = Assert.Single(u.Flows);
        Assert.Null(sim.ProvisionCut(f));
        Assert.Equal(400_000 * 0.49 / 1000, f.Rations, 9);
        foreach (int q in f.From) sim.State.Provinces[q].Hunger = 0;
        double before = Land(sim).Sum(p => sim.State.Provinces[p].Food), toBefore = sim.State.Provinces[f.To].Food;
        sim.MonthlyProvision();
        double after = Land(sim).Sum(p => sim.State.Provinces[p].Food);
        Assert.Equal(before, after, 6);
        Assert.True(f.Delivered > 0);
        Assert.Equal(toBefore + f.Delivered, sim.State.Provinces[f.To].Food, 9);
        Assert.Equal(f.Rations / 12, f.Delivered + f.Short, 9);

        // A hungry province is remitted its due.
        int q0 = f.From[0];
        sim.State.Provinces[q0].Hunger = 0.3;
        double q0Food = sim.State.Provinces[q0].Food;
        sim.MonthlyProvision();
        Assert.Equal(q0Food, sim.State.Provinces[q0].Food);

        // The canal lost: nothing moves, all of it is short.
        u.Works[0].Condition = 0;
        Assert.NotNull(sim.ProvisionCut(f));
        double d0 = f.Delivered, s0 = f.Short, to0 = sim.State.Provinces[f.To].Food;
        sim.MonthlyProvision();
        Assert.Equal(d0, f.Delivered);
        Assert.Equal(s0 + f.Rations / 12, f.Short, 9);
        Assert.Equal(to0, sim.State.Provinces[f.To].Food);

        // The capital lost: the flow stops too.
        u.Works[0].Condition = 0.8;
        sim.State.Provinces[f.To].Controller = -1;
        Assert.Contains("capital", sim.ProvisionCut(f));
    }

    [Fact]
    public void CanalLostStarvesTheCapital()
    {
        // A capital of four times its people, fed by a flow from its realm. Paired, the same seed: with the canal
        // standing, and with it lost from the start. Without it the capital goes hungrier and its town is smaller.
        GameData data = WithFlow(2_000_000);
        Simulation Make(bool cut)
        {
            var s = Simulation.NewGame(data, 6);
            int cap = s.State.Urban!.Flows[0].To;
            foreach (var g in s.State.Provinces[cap].Pops) g.Size *= 4;
            if (cut) s.State.Urban.Works[0].Condition = 0;
            return s;
        }
        var a = Make(false);
        var b = Make(true);
        int to = a.State.Urban!.Flows[0].To;
        double ha = 0, hb = 0;
        for (int m = 0; m < 24; m++)
        {
            for (int d = 0; d < 31 && (d == 0 || !a.Date.IsFirstOfMonth); d++) a.Tick();
            for (int d = 0; d < 31 && (d == 0 || !b.Date.IsFirstOfMonth); d++) b.Tick();
            ha += a.State.Provinces[to].Hunger; hb += b.State.Provinces[to].Hunger;
        }
        var fa = a.State.Urban.Flows[0];
        var fb = b.State.Urban!.Flows[0];
        Assert.True(fa.DeliveredLast > 0);
        Assert.Equal(0, fb.DeliveredLast);
        Assert.True(fb.ShortLast > 0);
        Assert.True(hb > ha, $"hunger at the capital: canal {ha / 24:F3}, lost {hb / 24:F3}");
        Assert.True(b.TotalPop(to) < a.TotalPop(to), $"the capital's people: canal {a.TotalPop(to):F1}k, lost {b.TotalPop(to):F1}k");
        Assert.Empty(a.CheckInvariants());
        Assert.Empty(b.CheckInvariants());
    }

    // ------------------------------------------------------------------ servants, area, threshold

    [Fact]
    public void ServantsFollowTheHouseholdsWages()
    {
        // Paired: households that pay no servants keep none in town.
        var a = Simulation.NewGame(DataOn, 7);
        var b = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"towns_enabled\": true, \"household_wages_share\": 0 }")), 7);
        Days(a, 760);
        Days(b, 760);
        int mig = a.Data.PopClasses.IndexOf(a.D.TownMigrantClass);
        double MigrantsIn(Simulation s) => Land(s).Sum(p => s.State.Provinces[p].Pops.Where(g => g.Class == mig).Sum(g => g.Size) * s.UrbanClassShare(p, mig));
        Assert.True(MigrantsIn(a) > 0);
        Assert.Equal(0, MigrantsIn(b), 9);
        // Only where households reside: a province no realm and no lord holds as a seat keeps none.
        var seat = new HashSet<int>(a.State.Countries.Where(c => c.Alive).Select(c => c.Capital).Concat(a.State.Realm.Lords.Where(l => l.End == LordEnd.None).Select(l => l.Seat)));
        foreach (int p in Land(a))
            if (!seat.Contains(p)) Assert.True(a.UrbanMigrantTarget(p) == 0);
        Assert.Contains(Land(a), p => a.UrbanMigrantTarget(p) > 0);
    }

    [Fact]
    public void HungerSendsTheServantsAway()
    {
        var sim = Simulation.NewGame(DataOn, 8);
        Days(sim, 400);
        int p = Land(sim).Where(q => sim.UrbanSpending(q) > 0).OrderByDescending(q => sim.UrbanSpending(q)).First();
        var u = sim.State.Urban!;
        u.HungerSum[p] = 0; u.HungerMonths = 12;
        sim.YearlyUrban();
        double fed = sim.UrbanMigrantTarget(p);
        Assert.True(fed > 0);
        u.HungerSum[p] = 12 * 0.5; u.HungerMonths = 12;
        sim.YearlyUrban();
        Assert.Equal(0.5 * fed, sim.UrbanMigrantTarget(p), 1);
    }

    [Fact]
    public void AreaGrowsAndNeverShrinks()
    {
        var sim = Simulation.NewGame(DataOn, 9);
        int p = Land(sim).OrderByDescending(q => sim.UrbanPeople(q)).First();
        double ha0 = sim.UrbanAreaHa(p), t0 = sim.UrbanPeople(p), d0 = sim.UrbanDensityKm2(p);
        // A plague halves the town: the houses stand, the density halves.
        foreach (var g in sim.State.Provinces[p].Pops) g.Size *= 0.5;
        sim.YearlyUrban();
        Assert.Equal(ha0, sim.UrbanAreaHa(p));
        Assert.InRange(sim.UrbanDensityKm2(p), 0.4 * d0, 0.6 * d0);
        // Then it grows past its walls: the area moves a tenth of the way toward the fit a year.
        foreach (var g in sim.State.Provinces[p].Pops) g.Size *= 8;
        double t = sim.UrbanPeople(p); // before the year moves its servants
        sim.YearlyUrban();
        double fit = 0.119 * Math.Pow(sim.UrbanPeople(p) * 1000, 0.714);
        Assert.True(sim.UrbanAreaHa(p) > ha0);
        Assert.Equal(ha0 + 0.1 * (fit - ha0), sim.UrbanAreaHa(p), 6);
        Assert.True(t > t0);
    }

    [Fact]
    public void IsATownFromTheThreshold()
    {
        var sim = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"towns_enabled\": true, \"town_min_k\": 3 }")), 4);
        foreach (int p in Land(sim)) Assert.Equal(sim.UrbanPeople(p) >= 3, sim.UrbanIsTown(p));
        var provs = Land(sim).ToList();
        Assert.Equal(provs.Where(p => sim.UrbanPeople(p) >= 3).Sum(p => sim.UrbanPeople(p)) / provs.Sum(p => sim.TotalPop(p)),
                     sim.UrbanShareOf(provs, 3), 12);
    }

    [Fact]
    public void LandCrowdsTheCountryOnly()
    {
        // Paired at the start: the same province's growth with the town counted in the crowd (off) and not (on).
        var off = Simulation.NewGame(w.Data, 4);
        var on = Simulation.NewGame(DataOn, 4);
        int p = Land(on).OrderByDescending(q => on.UrbanPeople(q)).First();
        var g = on.State.Provinces[p].Pops.First(x => x.Class == on.Data.PopClasses.IndexOf("peasants"));
        var go = off.State.Provinces[p].Pops.First(x => x.Class == off.Data.PopClasses.IndexOf("peasants"));
        Assert.True(on.PopGrowthRate(p, g, null) >= off.PopGrowthRate(p, go, null));
    }

    // ------------------------------------------------------------------ saves and checks

    [Fact]
    public void SaveAndLoadRunOnInLockstep()
    {
        var a = Simulation.NewGame(WithFlow(400_000), 11);
        foreach (int point in new[] { 45, 400, 380 })
        {
            Days(a, point);
            var b = SaveGame.Load(a.Data, SaveGame.Serialize(a), out _);
            Assert.NotNull(b.State.Urban);
            Assert.Single(b.State.Urban!.Flows);
            Days(a, 200);
            Days(b, 200);
            Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        }
        Assert.Empty(a.CheckInvariants());
    }

    [Fact]
    public void BadStartDataIsRefused()
    {
        var start = new UrbanStartDef();
        start.Flows.Add(new UrbanFlowDef { Id = "x", Owner = "NOBODY", To = -3, Shi = -1, Via = new List<string> { "nowhere" } });
        var json = JsonSerializer.Serialize(start, Json.DataWrite);
        var ex = Assert.Throws<DataException>(() => GameData.Load(WorldFixture.WithFile(w.Source, "history/towns.json", json)));
        string all = string.Join("\n", ex.Errors);
        Assert.Contains("NOBODY", all);
        Assert.Contains("nowhere", all);
        Assert.Contains("comes from no province", all);
    }

    [Fact]
    public void GlobeStartNamesTheYuanGrain()
    {
        // The data, not the run: the gazetteers' tribute grain to Dadu and Kaegyong is in the globe's start file.
        var d = World("globe");
        var flows = d.UrbanStart.Flows;
        Assert.Contains(flows, f => f.Owner == "YUA");
        double yuan = flows.Where(f => f.Owner == "YUA").Sum(f => f.Shi);
        Assert.InRange(yuan, 2_000_000, 4_000_000);
        Assert.All(flows.Where(f => f.Owner == "YUA"), f => Assert.Contains("china:zs_dadu:0", f.Via));
        Assert.Empty(World("earth").UrbanStart.Flows);
    }
}
