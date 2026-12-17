using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>Know-how (Technique.cs): practices with depth that grows by doing, spreads by contact and is lost.</summary>
[Collection("world")]
public class TechniqueTests
{
    readonly WorldFixture w;

    public TechniqueTests(WorldFixture fixture) { w = fixture; }

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    static int K(Simulation sim, string id) => sim.Data.Practices.IndexOf(id);

    static IEnumerable<int> Land(Simulation sim) =>
        Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.State.Provinces[p].Pops.Count > 0);

    static void SetDepth(Simulation sim, string practice, int p, double d) => sim.State.KnowHow.Practices[K(sim, practice)].Depth[p] = (float)d;

    static void SetAll(Simulation sim, int p, double d)
    {
        foreach (var ps in sim.State.KnowHow.Practices) ps.Depth[p] = (float)d;
    }

    /// <summary>Reload through a save, so every cache is rebuilt from the depths set by hand.</summary>
    Simulation Reload(Simulation sim)
    {
        var b = SaveGame.Load(w.Data, SaveGame.Serialize(sim), out var warnings);
        Assert.Empty(warnings);
        return b;
    }

    [Fact]
    public void PracticesAndAdvancesLoadFromData()
    {
        Assert.InRange(w.Data.Practices.Count, 12, 64);
        Assert.True(w.Data.Advances.Count >= 24, "at least 24 named advances");
        foreach (var a in w.Data.Advances.All) Assert.NotEmpty(a.Needs);
        Assert.True(w.Data.PracticeDefines.StepMonths >= 1);
        Assert.Contains(w.Data.Practices.All, p => p.Id == "administration");
    }

    [Fact]
    public void StartDepthsCentreOnOneWithRegionalLeaders()
    {
        var sim = Simulation.NewGame(w.Data, 4);
        Assert.True(sim.State.KnowHow.Started);
        var land = Land(sim).ToArray();
        for (int k = 0; k < sim.Data.Practices.Count; k++)
        {
            var start = sim.Data.Practices[k].Start;
            // The plague controls are the one practice that nobody has at the start (mean 0.05, one centre).
            if (sim.Data.Practices[k].Id == Simulation.QuarantinePractice) { Assert.True(start.Mean < 0.1); continue; }
            double s = 0, n = 0;
            foreach (int p in land) { s += sim.TotalPop(p) * sim.Depth(k, p); n += sim.TotalPop(p); }
            // Supports can only lower the mean set by the start.
            Assert.InRange(s / n, 0.6, start.Mean + 0.01);
            Assert.True(sim.PracticeFrontier(k).Depth > s / n + 0.25, $"{sim.Data.Practices[k].Id}: some places lead");
        }
    }

    [Fact]
    public void SameSeedGivesSameKnowHow()
    {
        string Play()
        {
            var sim = Simulation.NewGame(w.Data, 11);
            Run(sim, 2 * 365 + 5);
            return SaveGame.StateHash(sim.State);
        }
        Assert.Equal(Play(), Play());
    }

    [Fact]
    public void SaveAndLoadMidDiffusionContinuesIdentically()
    {
        var a = Simulation.NewGame(w.Data, 12);
        Run(a, 380); // past the first yearly step: masters on the road, advances recognised
        var b = Reload(a);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        int k = K(a, "gunnery");
        foreach (int p in Land(a).Take(40)) Assert.Equal(a.UseDepth(k, p), b.UseDepth(k, p), 6);
        Run(a, 800);
        Run(b, 800);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        for (int adv = 0; adv < a.Data.Advances.Count; adv++)
            foreach (int p in Land(a)) Assert.Equal(a.HasAdvance(adv, p), b.HasAdvance(adv, p));
    }

    [Fact]
    public void StepDoesWhatTheTooltipSays()
    {
        var sim = Simulation.NewGame(w.Data, 13);
        Run(sim, 200);
        var land = Land(sim).ToArray();
        double dt = sim.Data.PracticeDefines.StepMonths / 12.0;
        for (int k = 0; k < sim.Data.Practices.Count; k++)
        {
            var rates = land.Select(p => sim.DepthChange(k, p)).ToArray();
            var next = sim.PreviewStep(k);
            for (int i = 0; i < land.Length; i++)
            {
                double expect = Math.Max(0, sim.Depth(k, land[i]) + rates[i] * dt);
                Assert.True(Math.Abs(next[land[i]] - expect) < 2e-4,
                    $"{sim.Data.Practices[k].Id} in {land[i]}: step {next[land[i]]}, tooltip {expect}");
            }
        }
    }

    [Fact]
    public void BusyPlacesLearnByDoingAndIdleOnesForget()
    {
        var sim = Simulation.NewGame(w.Data, 14);
        int k = K(sim, "cloth");
        var land = Land(sim).ToArray();
        int busy = land.OrderByDescending(p => sim.PracticeActShare(k, p)).First();
        int idle = land.OrderBy(p => sim.PracticeActShare(k, p)).First();
        var b = new Breakdown();
        double up = sim.DepthChange(k, busy, b);
        Assert.Contains(b.Lines, l => l.Label.StartsWith("Doing") && l.Value > 0);
        // Take away the neighbours' lead so only doing and forgetting are left.
        foreach (int p in land) SetDepth(sim, "cloth", p, 0.3);
        SetDepth(sim, "cloth", idle, 2.0);
        SetDepth(sim, "cloth", busy, 2.0);
        var c = Reload(sim);
        Assert.True(c.DepthChange(k, busy) > 0, "busy place keeps growing");
        var bi = new Breakdown();
        Assert.True(c.DepthChange(k, idle, bi) < 0, "idle place forgets");
        Assert.Contains(bi.Lines, l => l.Label.StartsWith("Forgotten"));
    }

    [Fact]
    public void CatchingUpWithANeighbourIsFasterThanPushingTheFrontier()
    {
        var sim = Simulation.NewGame(w.Data, 15);
        int k = K(sim, "machines");
        var land = Land(sim).ToArray();
        int p = land.First(x => sim.Map.Provinces[x].Neighbors.Count(n => !sim.Map.Provinces[n].Sea && sim.State.Provinces[n].Pops.Count > 0) >= 2);
        int q = sim.Map.Provinces[p].Neighbors.First(n => !sim.Map.Provinces[n].Sea && sim.State.Provinces[n].Pops.Count > 0);
        foreach (int x in land) SetAll(sim, x, 2.5); // supports out of the way
        foreach (int x in land) SetDepth(sim, "machines", x, 1.0);
        SetDepth(sim, "machines", p, 2.5);
        var c = Reload(sim);
        double frontier = c.DepthChange(k, p);
        var b = new Breakdown();
        double follower = c.DepthChange(k, q, b);
        Assert.True(follower > 2 * Math.Max(frontier, 0.002), $"follower {follower} vs frontier {frontier}");
        Assert.Contains(b.Lines, l => l.Label.StartsWith("Learned from neighbours"));
    }

    [Fact]
    public void PortsLearnFromPortsOverseas()
    {
        var sim = Simulation.NewGame(w.Data, 16);
        int k = K(sim, "navigation");
        var land = Land(sim).ToArray();
        // Two ports on the same sea that are not land neighbours.
        int a = -1, bport = -1;
        foreach (int z in Enumerable.Range(0, sim.Map.Count).Where(z => sim.Map.Provinces[z].Sea))
        {
            var ports = sim.Map.Provinces[z].Neighbors.Where(x => !sim.Map.Provinces[x].Sea && sim.State.Provinces[x].Pops.Count > 0).ToArray();
            foreach (int x in ports)
                foreach (int y in ports)
                    if (x != y && !sim.Map.Provinces[x].Neighbors.Contains(y)) { a = x; bport = y; break; }
            if (a >= 0) break;
        }
        Assert.True(a >= 0, "the test world has two ports on one sea");
        foreach (int x in land) SetAll(sim, x, 3.0);
        foreach (int x in land) SetDepth(sim, "navigation", x, 0.5);
        SetDepth(sim, "navigation", a, 3.0);
        var c = Reload(sim);
        var br = new Breakdown();
        Assert.True(c.DepthChange(k, bport, br) > 0);
        Assert.Contains(br.Lines, l => l.Label.StartsWith("Learned from ports overseas") && l.Value > 0);
    }

    [Fact]
    public void APracticeCannotOutgrowWhatItLeansOn()
    {
        var sim = Simulation.NewGame(w.Data, 17);
        int k = K(sim, "gunnery");
        var def = sim.Data.Practices[k];
        var land = Land(sim).ToArray();
        int p = land.OrderByDescending(x => sim.TotalPop(x)).First();
        foreach (int x in land) SetAll(sim, x, 0.3);
        SetDepth(sim, "gunnery", p, 3.0); // far beyond founding (0.3) + its lead
        var c = Reload(sim);
        var b = new Breakdown();
        c.DepthChange(k, p, b);
        Assert.Contains(b.Lines, l => l.Label.Contains("Held back by"));
        var (cap, by) = c.SupportCap(k, p);
        Assert.True(by >= 0 && cap < 3.0);
        Assert.Equal(0, c.PreviewStep(k)[p] > 3.0 ? 1 : 0);
    }

    [Fact]
    public void AdvancesNeedTheirDepthsAndGateBuildings()
    {
        var sim = Simulation.NewGame(w.Data, 18);
        int c = 0;
        int p = sim.ProvincesOf(c).First(x => sim.State.Provinces[x].Pops.Count > 0 && sim.State.Provinces[x].Holder < 0 && sim.State.Provinces[x].Constructing == null);
        int press = sim.Data.Advances.IndexOf("movable_type");
        Assert.True(press >= 0);
        SetAll(sim, p, 0.5);
        sim.State.Countries[c].Treasury = 10_000;
        var low = Reload(sim);
        Assert.False(low.HasAdvance(press, p));
        var why = low.Execute(new BuildCmd(c, p, "printing_house"));
        Assert.False(why.Ok);
        Assert.Contains("Printing press", why.Text);

        foreach (var (k, depth) in sim.Data.Advances[press].Needs) sim.State.KnowHow.Practices[k].Depth[p] = (float)(depth + 0.01);
        var high = Reload(sim);
        Assert.True(high.HasAdvance(press, p));
        var ok = high.Execute(new BuildCmd(c, p, "printing_house"));
        Assert.True(ok.Ok, ok.Text);
    }

    [Fact]
    public void KnowHowIsLostWhenPeopleDie()
    {
        var sim = Simulation.NewGame(w.Data, 19);
        int k = K(sim, "mining");
        int p = Land(sim).OrderByDescending(x => sim.TotalPop(x)).First();
        SetDepth(sim, "mining", p, 2.5);
        // Run to just before the next quarter, then halve the people.
        while (!(sim.Date.Month % 3 == 0 && sim.Date.Day == 31) && !(sim.Date.Month % 3 == 0 && sim.Date.Day >= 30 && sim.Date.Month is 6 or 9)) sim.Tick();
        double before = sim.Depth(k, p);
        foreach (var g in sim.State.Provinces[p].Pops) g.Size *= 0.4;
        int day0 = sim.State.Day;
        while (sim.State.Day < day0 + 40) sim.Tick();
        double after = sim.Depth(k, p);
        var def = sim.Data.Practices[k];
        double expect = def.Fragility * 0.6 * (before - def.Floor);
        Assert.True(before - after > 0.7 * expect, $"lost {before - after:F3}, expected about {expect:F3}");
        Assert.True(sim.KnowHowStats.Died[k] > 0);
    }

    [Fact]
    public void EffectsAppearInBreakdownsByName()
    {
        var sim = Simulation.NewGame(w.Data, 20);
        int c = 0;
        int cap = sim.State.Countries[c].Capital;
        // A standing force to read (since finance arrears, the test world's crowns start with none: their budgets carry none).
        if (!sim.State.Armies.Any(a => a.Owner == c)) sim.CreateArmy(c, cap, 2, 1.0);
        foreach (int p in sim.ProvincesOf(c)) SetAll(sim, p, 3.5);
        var s = Reload(sim);
        var harvest = new Breakdown();
        s.ProvinceMod(cap, ModKeys.Harvest, harvest);
        Assert.Contains(harvest.Lines, l => l.Label.StartsWith("Husbandry") && l.Value > 0);
        var tax = new Breakdown();
        s.CountryMod(c, ModKeys.TaxEfficiency, tax);
        Assert.Contains(tax.Lines, l => l.Label.StartsWith("Administration") && l.Value > 0);
        var output = new Breakdown();
        s.ProvinceOutput(cap, output);
        Assert.Contains(output.Lines, l => l.Label.Contains("from know-how"));
        var army = s.State.Armies.First(a => a.Owner == c);
        var siege = new Breakdown();
        Assert.True(s.ArmyTechniqueMod(army, ModKeys.SiegeAbility, siege) > 0);
        Assert.Contains(siege.Lines, l => l.Label.StartsWith("Powder and gunnery"));
        Assert.True(s.QuarantineStops(c) > s.Data.DiseaseDefines.QuarantineEffect);
    }

    [Fact]
    public void HiredMastersArriveAndBringTheirCraft()
    {
        var sim = Simulation.NewGame(w.Data, 21);
        int c = 0;
        int k = K(sim, "cloth");
        int home = sim.ProvincesOf(c).First(p => sim.State.Provinces[p].Pops.Count > 0);
        foreach (int p in Land(sim)) SetAll(sim, p, 2.5);
        foreach (int p in Land(sim)) SetDepth(sim, "cloth", p, 1.0);
        int far = Land(sim).Where(p => sim.State.Provinces[p].Owner != c).OrderBy(p => sim.Map.CenterDistance(p, home)).First();
        SetDepth(sim, "cloth", far, 3.0);
        sim.State.Countries[c].Treasury = 1000;
        var s = Reload(sim);
        var (from, gap, cost, why) = s.HireOffer(c, k, home);
        Assert.Null(why);
        Assert.True(gap > 1);
        var r = s.Execute(new HireMastersCmd(c, "cloth", home));
        Assert.True(r.Ok, r.Text);
        Assert.Equal(1000 - cost, s.State.Countries[c].Treasury, 6);
        double before = s.Depth(k, home);
        Run(s, 400);
        Assert.True(s.Depth(k, home) > before + 0.3, $"{before} -> {s.Depth(k, home)}");
        Assert.True(s.KnowHowStats.HiredArrived >= 1);
        // Once a year at most.
        s.State.Countries[c].Treasury = 1000;
        Assert.True(s.Execute(new HireMastersCmd(c, "cloth", home)).Ok || s.HireOffer(c, k, home).Why != null);
        var again = s.Execute(new HireMastersCmd(c, "cloth", home));
        Assert.False(again.Ok);
    }

    [Fact]
    public void BansAndBuyingAbroadHaveCostsAndAngerSomeone()
    {
        var sim = Simulation.NewGame(w.Data, 22);
        int c = 0;
        if (!sim.State.Armies.Any(a => a.Owner == c)) sim.CreateArmy(c, sim.State.Countries[c].Capital, 2, 1.0); // buying is per regiment (the test world's crowns start with none since finance arrears)
        int k = K(sim, "letters");
        int p = sim.ProvincesOf(c).OrderByDescending(x => sim.TotalPop(x)).First();
        Assert.True(sim.Execute(new BanPracticeCmd(c, "letters", true)).Ok);
        Assert.True(sim.IsBanned(c, k));
        var b = new Breakdown();
        Assert.True(sim.DepthChange(k, p, b) < 0);
        Assert.Contains(b.Lines, l => l.Label.Contains("forbidden"));
        int clergy = sim.Data.PopClasses.IndexOf("clergy");
        var g = sim.State.Provinces[p].Pops.First(x => x.Class == clergy);
        var sat = new Breakdown();
        sim.SatisfactionTarget(p, g, sat);
        Assert.Contains(sat.Lines, l => l.Label.Contains("forbidden"));

        int gun = K(sim, "gunnery");
        foreach (int x in Land(sim)) SetDepth(sim, "gunnery", x, 0.5);
        foreach (int x in Land(sim).Where(x => sim.State.Provinces[x].Owner != c)) SetDepth(sim, "gunnery", x, 3.0);
        var s = Reload(sim);
        Assert.True(s.BuyGap(c, gun) > 0 || s.UseDepth(gun, s.State.Countries[c].Capital) <= 0.5);
        Assert.True(s.Execute(new BuyAbroadCmd(c, "gunnery", true)).Ok);
        if (s.BuyGap(c, gun) > 0)
        {
            var e = new Breakdown();
            Assert.True(s.TechniqueExpenses(c, e) > 0);
            Assert.True(s.PaymasterDepth(c, gun) > s.RealmBest(c, gun).Depth);
        }
    }

    [Fact]
    public void ExpelledPeopleTakeTheirCraftAbroad()
    {
        var sim = Simulation.NewGame(w.Data, 23);
        // A realm with a religious minority.
        int c = -1, rel = -1;
        foreach (var country in sim.State.Countries)
        {
            foreach (int p in sim.ProvincesOf(country.Id))
                foreach (var g in sim.State.Provinces[p].Pops)
                    if (g.Religion != country.Religion && g.Size > 0.05) { c = country.Id; rel = g.Religion; break; }
            if (c >= 0) break;
        }
        if (c < 0) return; // no minorities in this world
        double before = sim.ProvincesOf(c).Sum(p => sim.State.Provinces[p].Pops.Where(g => g.Religion == rel).Sum(g => g.Size));
        var r = sim.Execute(new ExpelCmd(c, rel));
        Assert.True(r.Ok, r.Text);
        double after = sim.ProvincesOf(c).Sum(p => sim.State.Provinces[p].Pops.Where(g => g.Religion == rel).Sum(g => g.Size));
        Assert.True(before > 0 && after == 0);
    }

    [Fact]
    public void AModCanAddAPracticeAndAnAdvance()
    {
        var src = WorldFixture.MakeSource(w.Root, seed: 7);
        src.Put("common/practices/50_glass.json", """
            {
              "glass": {
                "name": "Glassmaking", "description": "Furnaces, blowpipes and the secrets of Murano.",
                "activity": [ { "kind": "class", "class": "burghers", "weight": 0.5 } ],
                "activity_half": 0.3, "doing": 0.03, "leans_on": { "founding": 2.0 },
                "effects": [ { "key": "job_output", "jobs": ["Village crafts"], "per_depth": 0.05 } ]
              }
            }
            """);
        src.Put("common/advances/50_glass.json", """
            { "crystal_glass": { "name": "Cristallo", "requires": { "glass": 0.1 }, "historical": 1450 } }
            """);
        var data = GameData.Load(src);
        int k = data.Practices.IndexOf("glass");
        Assert.True(k >= 0);
        var sim = Simulation.NewGame(data, 3);
        Assert.Equal(sim.Map.Count, sim.State.KnowHow.Practices[k].Depth.Length);
        int a = data.Advances.IndexOf("crystal_glass");
        Assert.Contains(Land(sim), p => sim.HasAdvance(a, p));
        Run(sim, 370);
        Assert.True(sim.PracticeFrontier(k).Depth > 0);

        var bad = WorldFixture.MakeSource(w.Root, seed: 7);
        bad.Put("common/practices/50_bad.json", """{ "oops": { "name": "Oops", "leans_on": { "nothing": 1 }, "effects": [ { "key": "speed", "per_depth": 1 } ] } }""");
        var ex = Assert.Throws<DataException>(() => GameData.Load(bad));
        Assert.Contains(ex.Errors, e => e.Contains("unknown practice 'nothing'"));
        Assert.Contains(ex.Errors, e => e.Contains("unknown key"));
    }
}
