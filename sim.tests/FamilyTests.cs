using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Family stage 1 (sim/Systems/Family.cs, docs/design/family.md, Tests). The paired tests run the family alone in its
/// laboratory (Simulation.FamilyLabYear: the rest of the world held still, no crises unless the test makes one), so a
/// difference between the pair is the family's answer to the one thing that differs.
/// </summary>
[Collection("world")]
public class FamilyTests
{
    readonly WorldFixture w;
    public FamilyTests(WorldFixture fixture) { w = fixture; }

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }
    static IEnumerable<int> Land(Simulation sim) => Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 0);
    static double People(Simulation sim) => Enumerable.Range(0, sim.Map.Count).Sum(sim.TotalPop);

    GameData? off, on, noPlague;
    /// <summary>The test world with family off (everything else as it is on main).</summary>
    GameData Off => off ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"family_enabled\": false }"));
    /// <summary>The test world with family on.</summary>
    GameData On => on ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"family_enabled\": true }"));
    /// <summary>Family on and no pandemic arriving (as SettlementTests.NoPlague).</summary>
    GameData OnNoPlague
    {
        get
        {
            if (noPlague != null) return noPlague;
            noPlague = GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"family_enabled\": true }"));
            foreach (var d in noPlague.Diseases.All)
                if (!d.Endemic) d.ArrivalChanceYearly = 0;
            return noPlague;
        }
    }

    /// <summary>World births a year a woman 15–44 (births a head against half the people 15–44).</summary>
    static double BirthsAWoman(Simulation sim) => Rates(sim).Births / Women(sim);

    /// <summary>World births and ordinary deaths a head a year, as set by the last pass.</summary>
    static (double Births, double Deaths) Rates(Simulation sim)
    {
        double b = 0, d = 0, n = 0;
        foreach (int p in Land(sim))
            foreach (var g in sim.State.Provinces[p].Pops) { b += g.Size * g.Births; d += g.Size * g.Deaths; n += g.Size; }
        return (b / n, d / n);
    }

    /// <summary>People-weighted married share of women 15–44.</summary>
    static double Married(Simulation sim)
    {
        double m = 0, n = 0;
        foreach (int p in Land(sim))
            foreach (var g in sim.State.Provinces[p].Pops) { m += g.Size * g.Married; n += g.Size; }
        return m / n;
    }

    /// <summary>People-weighted women's age at first marriage (the targets of this year's squeeze).</summary>
    static double MarriageAge(Simulation sim, int? cls = null)
    {
        double a = 0, n = 0;
        var b = new Breakdown();
        foreach (int p in Land(sim))
            foreach (var g in sim.State.Provinces[p].Pops)
            {
                if (cls != null && g.Class != cls) continue;
                b.Lines.Clear();
                a += g.Size * sim.ExplainMarriage(p, g, b).Age;
                n += g.Size;
            }
        return a / n;
    }

    /// <summary>Women 15–44 a head (half the people of those ages).</summary>
    static double Women(Simulation sim) { var b = Bands(sim); return 0.5 * (b[2] + b[3]) / b.Sum(); }

    static double[] Bands(Simulation sim)
    {
        var all = new double[5];
        foreach (int p in Land(sim)) { var b = sim.AgeBands(p); for (int i = 0; i < 5; i++) all[i] += b[i]; }
        return all;
    }

    /// <summary>
    /// Every group loses <paramref name="share"/>, and the family is told the dead's ages by the epidemic hook: a
    /// previous outbreak <paramref name="priorYears"/> ago (−1: none) whose survivors, that share of those old enough, are immune.
    /// </summary>
    static void Epidemic(Simulation sim, double share, double priorYears, double immuneOfOlder)
    {
        foreach (int p in Land(sim).ToList())
        {
            double older = 0;
            if (priorYears >= 0)
            {
                var bands = sim.AgeBands(p);
                double kids = priorYears >= 15 ? bands[0] + bands[1] : priorYears >= 5 ? bands[0] + bands[1] * (priorYears - 5) / 10 : bands[0] * priorYears / 5;
                older = bands.Sum() - kids;
            }
            sim.State.Epidemics.Diseases[0].Immune[p] = immuneOfOlder * older;
            double dead = 0;
            foreach (var g in sim.State.Provinces[p].Pops) { dead += g.Size * share; g.Size *= 1 - share; }
            sim.FamilyLabEpidemic(new Outbreak { Province = p, Disease = 0, StartDay = sim.State.Day, PriorYears = priorYears }, p, dead);
        }
    }

    // ------------------------------------------------------------------ off, and the start

    [Fact]
    public void HashUnchangedWithFamilyOff()
    {
        // Golden hashes of the test world (seed 3, the default data of main at a854036, save format 14) with the same
        // days run, taken from main's code before family: with family off nothing is saved and nothing moves. Trodden
        // links and the town and country split (disease) landed after the pin, so both are off here.
        var sim = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"family_enabled\": false, " + WorldFixture.OffFrom("disease_trodden_links") + " }")), 3);
        Assert.False(sim.FamilyOn);
        Assert.Null(sim.State.Family);
        sim.State.Version = 14;
        Assert.Equal("303A8CBAEAAD9CEE", SaveGame.StateHash(sim.State));
        Days(sim, 800);
        Assert.Equal("55F19C950692766D", SaveGame.StateHash(sim.State));
        var json = SaveGame.Serialize(sim);
        Assert.DoesNotContain("\"Family\"", json);
        Assert.DoesNotContain("\"Married\"", json);
        Assert.DoesNotContain("\"PriorYears\"", json);
    }

    [Fact]
    public void EveryProvinceStartsAtTheStartGrowth()
    {
        var sim = Simulation.NewGame(On, 3);
        Assert.True(sim.FamilyOn);
        Assert.Empty(sim.CheckInvariants());
        var f = sim.State.Family!;
        foreach (int p in Land(sim))
        {
            // Births less deaths, with the pop_growth modifiers, is family_start_growth on day 1 (the calibration).
            double net = 0, n = 0;
            foreach (var g in sim.State.Provinces[p].Pops) { net += g.Size * (g.Births - g.Deaths); n += g.Size; }
            double growth = net / n + sim.ProvinceMod(p, ModKeys.PopGrowth);
            Assert.InRange(f.Place[p], sim.D.FamilyPlaceMin, sim.D.FamilyPlaceMax);
            Assert.InRange(growth, sim.D.FamilyStartGrowth - 1e-4, sim.D.FamilyStartGrowth + 1e-4);
            // The ages are the province's people, and manpower is as it was.
            Assert.Equal(sim.TotalPop(p), sim.AgeBands(p).Sum(), 6);
            Assert.InRange(sim.FamilyManpowerFactor(p), 1 - 1e-9, 1 + 1e-9);
        }
    }

    // ------------------------------------------------------------------ 1. stable

    [Fact]
    public void StableWithoutCrises()
    {
        // The start's squeeze held (the world still), no crises: the world grows at about the start's rate and keeps its shape.
        var sim = Simulation.NewGame(On, 3);
        double p0 = People(sim);
        var b0 = Bands(sim);
        var shape0 = b0.Select(x => x / b0.Sum()).ToArray();
        for (int y = 0; y < 200; y++) sim.FamilyLabYear();
        double yearly = Math.Pow(People(sim) / p0, 1.0 / 200) - 1;
        var bands = Bands(sim);
        Out($"stable: yearly {yearly:F5}; shape {string.Join(" ", shape0.Select(x => x.ToString("F3")))} -> {string.Join(" ", bands.Select(x => (x / bands.Sum()).ToString("F3")))}");
        Assert.InRange(yearly, -0.003, 0.003 + sim.D.FamilyStartGrowth);
        for (int i = 0; i < 5; i++) Assert.InRange(bands[i] / bands.Sum() - shape0[i], -0.03, 0.03);
        // Right after a pass the ring holds exactly the province's people.
        foreach (int p in Land(sim)) Assert.Equal(sim.TotalPop(p), sim.AgeBands(p).Sum(), 6);
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void ReferenceConditionsGrowAsLateEighteenthCenturyEngland()
    {
        // Place 1 (the reference schedule, e0 about 37) and a living standard at the regime's own: no want and no squeeze
        // from it. The north-west grows 0.9–1.3% a year (England late in the 18th century, R§1).
        var sim = Simulation.NewGame(On, 3);
        Array.Fill(sim.State.Family!.Place, 1.0);
        var nw = sim.Data.MarriageRegimes[sim.Data.MarriageRegimes.IndexOf("northwest")];
        sim.FamilyWelfareOverride = (p, cls) => nw.Standard;
        for (int y = 0; y < 30; y++) sim.FamilyLabYear(); // the ages and the adult death rate settle
        double a = People(sim);
        for (int y = 0; y < 20; y++) sim.FamilyLabYear();
        double yearly = Math.Pow(People(sim) / a, 1.0 / 20) - 1;
        Out($"reference: yearly {yearly:F5}, age {MarriageAge(sim):F2}, married {Married(sim):F3}, rates {Rates(sim)}");
        Assert.InRange(yearly, 0.009, 0.013);
    }

    // ------------------------------------------------------------------ 2. brake: two regimes side by side

    [Fact]
    public void TheBrakeIsMarriageInTheNorthWestAndDeathInTheEast()
    {
        // The same fall in the living standard, 1.4 to 0.9 over 30 years, under two regimes in the same world.
        (double Births, double Deaths) Change(string regime)
        {
            var sim = Simulation.NewGame(On, 3);
            if (regime != "northwest") sim.FamilyRecalibrate(regime);
            double wr = 1.4;
            sim.FamilyWelfareOverride = (p, cls) => wr;
            for (int y = 0; y < 10; y++) sim.FamilyLabYear();
            var before = Rates(sim);
            Out($"brake {regime} before: married {Married(sim):F3} age {MarriageAge(sim):F2} W {Women(sim):F3}");
            for (int y = 1; y <= 30; y++) { wr = 1.4 - 0.5 * y / 30; sim.FamilyLabYear(); }
            for (int y = 0; y < 3; y++) sim.FamilyLabYear(); // the married share catches up with the last targets
            var after = Rates(sim);
            Out($"brake {regime} after: married {Married(sim):F3} age {MarriageAge(sim):F2} W {Women(sim):F3}");
            Out($"brake {regime}: {before} -> {after}");
            return (after.Births / before.Births - 1, after.Deaths / before.Deaths - 1);
        }
        var nw = Change("northwest");
        var east = Change("eastern");
        Out($"brake: north-west births {nw.Births:P1} deaths {nw.Deaths:P1}; eastern births {east.Births:P1} deaths {east.Deaths:P1}");
        // North-west: births fall as the research's elasticities of births to the wage say, 0.12–0.26 (Klemp; Lee and
        // Anderson, R§2): ln(0.9/1.4) = −0.44, so 5–12%. (The design's 15–25% counted the married share alone; the
        // share of women 15–44 rises as fewer children are born, and dearer deaths free a few holdings.)
        Assert.InRange(nw.Births, -0.12, -0.05);
        // Eastern: births hardly move (joint households barely answer, R§7).
        Assert.InRange(east.Births, -0.05, 0.05);
        Assert.True(nw.Births < east.Births - 0.05, "the brake through marriage is the north-west's");
        // Deaths rise in both by want's elasticity, (0.9/1.4)^-0.3 = +14%, less where the people grow older.
        Assert.InRange(nw.Deaths, 0.08, 0.16);
        Assert.InRange(east.Deaths, 0.08, 0.16);
    }

    // ------------------------------------------------------------------ 3. crisis

    [Fact]
    public void ACrisisWidowsAndAMarriageBoomFollows()
    {
        var sim = Simulation.NewGame(On, 3);
        for (int y = 0; y < 5; y++) sim.FamilyLabYear();
        double before = sim.FamilyLabYear();
        double married0 = Married(sim);
        double births0 = Rates(sim).Births;
        // 40% of all ages die (no immunity by age: a first outbreak).
        Epidemic(sim, 0.4, -1, 0);
        double widowed = Married(sim) / married0;
        double boom1 = sim.FamilyLabYear(), boom2 = sim.FamilyLabYear();
        for (int y = 0; y < 3; y++) sim.FamilyLabYear();
        double births5 = Rates(sim).Births;
        Out($"crisis: married x{widowed:F3}; marriages {before:F2} -> {boom1:F2}, {boom2:F2}; births a head {births0:F4} -> {births5:F4} five years on");
        Assert.InRange(widowed, 0.58, 0.62);
        Assert.InRange(boom1 / before, 1.5, 3);
        Assert.InRange(boom2 / before, 1.2, 3);
        Assert.True(births5 >= 0.97 * births0, $"births a head {births5:F4} five years on against {births0:F4} before");
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ 4. the children's plague

    [Fact]
    public void ARecurrenceStrikesTheChildrenAndLeavesADentInTheMen()
    {
        var hit = Simulation.NewGame(On, 3);
        var twin = Simulation.NewGame(On, 3);
        for (int y = 0; y < 3; y++) { hit.FamilyLabYear(); twin.FamilyLabYear(); }
        var b0 = Bands(hit);
        // A recurrence 13 years after the last outbreak, whose survivors (90% of those older than 13) are immune.
        Epidemic(hit, 0.08, 13, 0.9);
        var b1 = Bands(hit);
        double kids = 1 - (b1[0] + b1[1]) / (b0[0] + b0[1]), adults = 1 - (b1[2] + b1[3] + b1[4]) / (b0[2] + b0[3] + b0[4]);
        // 15 years on the 15–24 band is 10–35% below the twin's, and manpower shows it.
        for (int y = 0; y < 15; y++) { hit.FamilyLabYear(); twin.FamilyLabYear(); }
        var bh = Bands(hit); var bt = Bands(twin);
        double dent = bh[2] / bh.Sum() / (bt[2] / bt.Sum()) - 1;
        double man = Land(hit).Average(hit.FamilyManpowerFactor), manTwin = Land(twin).Average(twin.FamilyManpowerFactor);
        Out($"children's plague: children died {kids:P1}, others {adults:P1}; 15–24 band {dent:P1}; manpower factor {man:F3} against {manTwin:F3}");
        Assert.True(kids >= 1.5 * adults, $"children died at {kids:P1}, the others at {adults:P1}");
        Assert.InRange(dent, -0.35, -0.10);
        Assert.True(man < manTwin - 0.01, $"manpower factor {man:F3} against the twin's {manTwin:F3}");
    }

    // ------------------------------------------------------------------ vacated holdings

    [Fact]
    public void VacatedHoldingsBringMarriageForwardUntilTheLandFills()
    {
        // The whole game, no pandemic: a world that lost 40% of its people against the same world that did not. Births
        // are counted a woman 15–44, so the boom's daughters coming of age do not count twice.
        var full = Simulation.NewGame(OnNoPlague, 5);
        var emptied = Simulation.NewGame(OnNoPlague, 5);
        foreach (var ps in emptied.State.Provinces) foreach (var g in ps.Pops) g.Size *= 0.6;
        int peasants = full.Data.PopClasses.IndexOf("peasants");
        Days(full, 365 * 2 + 1); Days(emptied, 365 * 2 + 1);
        double ageGap2 = MarriageAge(emptied, peasants) - MarriageAge(full, peasants);
        Days(full, 365 * 6); Days(emptied, 365 * 6);
        double birthGap8 = BirthsAWoman(emptied) / BirthsAWoman(full) - 1; // the married share has had time to rise
        Days(full, 365 * 52); Days(emptied, 365 * 52);
        double ageGap60 = MarriageAge(emptied, peasants) - MarriageAge(full, peasants);
        double birthGap60 = BirthsAWoman(emptied) / BirthsAWoman(full) - 1;
        double refill = People(emptied) / People(full);
        Out($"vacated: age gap {ageGap2:F2} at two years, {ageGap60:F2} at sixty; births a woman {birthGap8:P1} at eight years, {birthGap60:P1} at sixty; people x{refill:F3} of the full world's at sixty");
        Assert.True(ageGap2 <= -1, $"two years on, the emptied world's peasant women marry {ageGap2:F2} years later than the full world's");
        Assert.True(birthGap8 >= 0.08, $"eight years on, births a woman {birthGap8:P1} against the full world");
        Assert.True(refill > 0.75, $"the emptied world refills (x{refill:F3})");
        // As the land fills, marriage and births return to the full world's.
        Assert.True(ageGap60 > ageGap2 / 3, $"sixty years on: age gap {ageGap60:F2} (was {ageGap2:F2})");
        Assert.True(birthGap60 < birthGap8 / 2, $"sixty years on: births a woman {birthGap60:P1} (was {birthGap8:P1})");
        Assert.Empty(emptied.CheckInvariants());
    }

    // ------------------------------------------------------------------ the disease hook

    [Fact]
    public void TheImmuneDieAtTheirAgesRate()
    {
        var sim = Simulation.NewGame(On, 3);
        int p = Land(sim).First();
        var ds = sim.State.Epidemics.Diseases[0];
        ds.LastStart[p] = sim.State.Day - 2 * 365;
        double recent = sim.FamilyImmuneDeathRate(0, p);
        ds.LastStart[p] = sim.State.Day - 40 * 365;
        double old = sim.FamilyImmuneDeathRate(0, p);
        Out($"immune death rate: two years on {recent:F4}, forty years on {old:F4}");
        // Survivors of an outbreak 40 years ago are all past 40: they die faster than survivors of one two years ago.
        Assert.InRange(recent, 0.005, 0.2);
        Assert.True(old > recent * 1.3, $"40 years on {old:F4}, two years on {recent:F4}");
    }

    // ------------------------------------------------------------------ 7. determinism, 8. invariants

    [Fact]
    public void SaveAndLoadMidYearContinueBitForBit()
    {
        var a = Simulation.NewGame(On, 11);
        Days(a, 400 + 180);
        var b = SaveGame.Load(a.Data, SaveGame.Serialize(a), out _);
        Assert.True(b.FamilyOn);
        Days(a, 400); Days(b, 400);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
    }

    [Fact]
    public void InvariantsHoldAfterEveryPass()
    {
        var sim = Simulation.NewGame(On, 4);
        for (int y = 0; y < 4; y++)
        {
            do sim.Tick(); while (!sim.Date.IsFirstOfYear);
            var bad = sim.CheckInvariants();
            foreach (var l in bad.Take(5)) Out("invariant: " + l);
            Assert.Empty(bad);
        }
    }

    static readonly object outLock = new();
    static void Out(string line)
    {
        lock (outLock) File.AppendAllText("/home/ra/Documents/1337/out/tmp/family/tests.txt", line + "\n");
    }
}
