using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Family stage 2 (sim/Systems/FamilyMoves.cs, docs/design/family.md "Stage 2"): each mechanism in a constructed case
/// on the test world. Notes go to out/tmp/family2/tests.txt.
/// </summary>
[Collection("world")]
public class FamilyMovesTests
{
    readonly WorldFixture w;
    public FamilyMovesTests(WorldFixture fixture) { w = fixture; }

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }
    static IEnumerable<int> Land(Simulation sim) => Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 0);
    static double People(Simulation sim) => Enumerable.Range(0, sim.Map.Count).Sum(sim.TotalPop);
    static double ClassSize(Simulation sim, string cls)
    {
        int c = sim.Data.PopClasses.IndexOf(cls);
        return Land(sim).Sum(p => sim.State.Provinces[p].Pops.Where(g => g.Class == c).Sum(g => g.Size));
    }
    static double Left(Simulation sim, string cls)
    {
        int c = sim.Data.PopClasses.IndexOf(cls);
        return Land(sim).Sum(p => sim.LeftClassLastYear(p, c));
    }
    static void Scale(Simulation sim, string cls, double k)
    {
        int c = sim.Data.PopClasses.IndexOf(cls);
        foreach (int p in Land(sim).ToList()) foreach (var g in sim.State.Provinces[p].Pops) if (g.Class == c) g.Size *= k;
    }
    static void Out(string line)
    {
        Directory.CreateDirectory("/home/ra/Documents/1337/out/tmp/family2");
        File.AppendAllText("/home/ra/Documents/1337/out/tmp/family2/tests.txt", line + "\n");
    }

    GameData? stage1, moves;
    GameData Stage1 => stage1 ??= NoPlague("{ \"family_enabled\": true }");
    GameData Moves => moves ??= NoPlague("{ \"family_enabled\": true, \"family_moves_enabled\": true }");
    GameData NoPlague(string defines)
    {
        var d = GameData.Load(WorldFixture.WithDefines(w.Source, defines));
        foreach (var x in d.Diseases.All) if (!x.Endemic) x.ArrivalChanceYearly = 0;
        return d;
    }

    [Fact]
    public void WithMovesOffStageOneIsUnchanged()
    {
        var a = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"family_enabled\": true }")), 3);
        var b = Simulation.NewGame(GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"family_enabled\": true, \"family_moves_enabled\": false }")), 3);
        Assert.False(b.FamilyMovesOn);
        Days(a, 400); Days(b, 400);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        var json = SaveGame.Serialize(b);
        Assert.DoesNotContain("\"MenShort\"", json);
        Assert.DoesNotContain("\"LeftClass\"", json);
    }

    /// <summary>The generated world with family on (stage 1), three years, seed 1: the hash of main at e53f168.</summary>
    [SlowFact]
    public void GeneratedWorldStageOneHashAsMain()
    {
        var data = GameData.Load(WorldFixture.WithDefines(new LayeredDataSource(Path.Combine(WorldFixture.FindRoot(), "data"), null, null), "{ \"family_enabled\": true }"));
        var sim = Simulation.NewGame(data, 1);
        while (sim.Date.Year < 1340) sim.Tick();
        Assert.Equal("784A6166A5CCAEB7", SaveGame.StateHash(sim.State));
    }

    [Fact]
    public void TheRuleOfPassingSetsWhoStaysNoble()
    {
        // The same world under the heir rule and under the rule of every child, nobles four times their manors' places.
        double LeftShare(string regime, out double peasantsGain)
        {
            var sim = Simulation.NewGame(Moves, 1);
            sim.FamilyRecalibrate(regime);
            Scale(sim, "nobles", 4);
            double nobles = ClassSize(sim, "nobles"), peasants = ClassSize(sim, "peasants"), people = People(sim);
            sim.FamilyLabMoves();
            Assert.Equal(people, People(sim), 6);
            peasantsGain = ClassSize(sim, "peasants") - peasants;
            Assert.Equal(nobles - ClassSize(sim, "nobles"), Left(sim, "nobles"), 6);
            Assert.Empty(sim.CheckInvariants());
            return Left(sim, "nobles") / nobles;
        }
        double heir = LeftShare("northwest", out double downHeir), all = LeftShare("east_central", out double downAll);
        Out($"rule of passing: nobles leaving in a year, heir {heir:P1}, every child {all:P2}; peasants gain {downHeir:F1}k against {downAll:F2}k");
        // Three quarters of them have no place; a fifth or so of those are 15–29 (the ring): heir lets them all go.
        Assert.InRange(heir, 0.08, 0.3);
        Assert.True(heir > 15 * all, $"heir {heir:P1} against every child {all:P2}");
        Assert.True(downHeir > 0 && downHeir > 10 * downAll, "the rest go down to the land");
    }

    [Fact]
    public void ANobleWithoutAPlaceHasACommonersFamily()
    {
        // Nobles three times their manors' places under the rule of every child (few leave): with stage 2 the two thirds
        // without a manor marry, bear and die as commoners; in stage 1 every noble keeps the class's advantages.
        (double Births, double Deaths) Rates(GameData d)
        {
            var sim = Simulation.NewGame(d, 1);
            sim.FamilyRecalibrate("east_central");
            Scale(sim, "nobles", 3);
            sim.FamilyLabYear();
            int c = d.PopClasses.IndexOf("nobles");
            double n = 0, b = 0, x = 0;
            foreach (int p in Land(sim)) foreach (var g in sim.State.Provinces[p].Pops.Where(g => g.Class == c)) { n += g.Size; b += g.Size * g.Births; x += g.Size * g.Deaths; }
            return (b / n, x / n);
        }
        var one = Rates(Stage1);
        var two = Rates(Moves);
        Out($"nobles without places: births {one.Births * 1000:F1} -> {two.Births * 1000:F1} a 1,000, deaths {one.Deaths * 1000:F1} -> {two.Deaths * 1000:F1}");
        Assert.True(two.Births < one.Births * 0.95, "fewer births");
        Assert.True(two.Deaths > one.Deaths * 1.03, "more deaths");
    }

    [Fact]
    public void VocationsFillTheChurchFromEveryClassTheRichFirst()
    {
        var sim = Simulation.NewGame(Moves, 1);
        Scale(sim, "clergy", 0.5); // half the benefices fall vacant
        double clergy = ClassSize(sim, "clergy"), nobles = ClassSize(sim, "nobles"), peasants = ClassSize(sim, "peasants"), people = People(sim);
        sim.FamilyLabMoves();
        double gain = ClassSize(sim, "clergy") - clergy;
        double perNoble = Left(sim, "nobles") / nobles, perPeasant = Left(sim, "peasants") / peasants;
        Out($"vocations: clergy +{gain:F2}k on {clergy:F1}k (vacant about {clergy:F1}k); left a head: nobles {perNoble:P2}, peasants {perPeasant:P3}");
        Assert.Equal(people, People(sim), 6);
        Assert.True(gain > 0 && gain <= clergy * 1.0001, "recruits fill open places only");
        Assert.True(perNoble > 2 * perPeasant, "younger children of the rich are the church's first recruits");
    }

    [Fact]
    public void BurghersDieMoreInTowns()
    {
        double Ratio(GameData d)
        {
            var sim = Simulation.NewGame(d, 1);
            int b = d.PopClasses.IndexOf("burghers"), pe = d.PopClasses.IndexOf("peasants");
            double db = 0, nb = 0, dp = 0, np = 0;
            foreach (int p in Land(sim)) foreach (var g in sim.State.Provinces[p].Pops)
            {
                if (g.Class == b) { db += g.Size * g.Deaths; nb += g.Size; }
                if (g.Class == pe) { dp += g.Size * g.Deaths; np += g.Size; }
            }
            return db / nb / (dp / np);
        }
        double off = Ratio(Stage1), on = Ratio(Moves);
        Out($"towns: burghers' deaths against peasants' ×{off:F3} in stage 1, ×{on:F3} with towns' graveyard");
        Assert.InRange(on / off, 1.1, 1.3);
    }

    [Fact]
    public void TheDrawToTownsTakesTheSingle()
    {
        // Wages' draw to towns with stage 2: the married stay in the village and the arrivals come single (C§4, Sharlin),
        // so married people are neither made nor lost; in stage 1 the movers take their group's married share.
        double Moved(GameData d, out double peasantsBefore, out double peasantsAfter, out double burghersBefore, out double burghersAfter)
        {
            var sim = Simulation.NewGame(d, 1);
            int pe = d.PopClasses.IndexOf("peasants"), bu = d.PopClasses.IndexOf("burghers");
            int p = Land(sim).First(q => sim.State.Provinces[q].Pops.Any(g => g.Class == bu) && sim.State.Provinces[q].Pops.Any(g => g.Class == pe));
            var ps = sim.State.Provinces[p];
            var g = ps.Pops.First(x => x.Class == pe);
            var h = ps.Pops.FirstOrDefault(x => x.Class == bu && x.Culture == g.Culture && x.Religion == g.Religion);
            double married0 = g.Married * g.Size + (h != null ? h.Married * h.Size : 0);
            peasantsBefore = g.Married; burghersBefore = h?.Married ?? 0;
            double take = 0.05 * g.Size;
            sim.FamilyLeaveSingle(g, take);
            g.Size -= take;
            sim.FamilyArriveSingle(ps, bu, g.Culture, g.Religion, take);
            Simulation.AddPops(ps, bu, g.Culture, g.Religion, take, g.Satisfaction);
            h = ps.Pops.First(x => x.Class == bu && x.Culture == g.Culture && x.Religion == g.Religion);
            peasantsAfter = g.Married; burghersAfter = h.Married;
            return g.Married * g.Size + h.Married * h.Size - married0;
        }
        double one = Moved(Stage1, out double p0, out double p1, out _, out _);
        double two = Moved(Moves, out double q0, out double q1, out double b0, out double b1);
        Out($"draw to towns: married made {one:F3}k in stage 1, {two:F6}k in stage 2; village married {q0:P1} -> {q1:P1}, town {b0:P1} -> {b1:P1}");
        Assert.Equal(p0, p1, 12);
        Assert.Equal(0, two, 6);
        Assert.True(q1 > q0 && b1 < b0);
    }

    [Fact]
    public void BattleLossesLeaveMenMissingAndFewerMarriages()
    {
        var a = Simulation.NewGame(Moves, 1);
        var b = Simulation.NewGame(Moves, 1);
        int c = Land(a).Select(p => a.State.Provinces[p].Owner).Where(o => o >= 0).GroupBy(o => o).OrderByDescending(x => x.Count()).First().Key;
        var mine = Land(a).Where(p => a.State.Provinces[p].Owner == c).ToList();
        double men = mine.Sum(p => a.ShareFighting(p) * a.TotalPop(p) * 1000 * 0.5);
        a.Ledger.Track("battle_losses", 0.1 * men, c);
        a.FamilyLabYear(); b.FamilyLabYear();
        int p0 = mine[0];
        double missing = 1 - a.MenAtHome(p0);
        var g = a.State.Provinces[p0].Pops.OrderByDescending(x => x.Size).First();
        var h = b.State.Provinces[p0].Pops.First(x => x.Class == g.Class && x.Culture == g.Culture && x.Religion == g.Religion);
        double ta = a.MarriageTargets(p0, g).Target, tb = b.MarriageTargets(p0, h).Target;
        double man = mine.Sum(p => a.ManpowerOf(p)) / mine.Sum(p => b.ManpowerOf(p));
        // In the game the chronicle closes the ledger's year after the pass; the laboratory does not, so take the losses back.
        a.Ledger.Track("battle_losses", -0.1 * men, c);
        a.FamilyLabYear();
        double later = 1 - a.MenAtHome(p0);
        Out($"men missing: {missing:P1} after losses of a tenth; married target {ta:F3} against {tb:F3}; manpower ×{man:F3}; a year on {later:P2}");
        Assert.InRange(missing, 0.09, 0.11);
        Assert.InRange(ta / tb, 0.88, 0.92);
        Assert.InRange(man, 0.85, 0.95);
        Assert.InRange(later, missing * 0.95, missing * 0.98);
    }

    [Fact]
    public void MigrantsTakeTheirYoungAgesWithThem()
    {
        var sim = Simulation.NewGame(Moves, 1);
        var land = Land(sim).OrderByDescending(sim.TotalPop).ToList();
        int from = land[0], to = land[^1]; // the most people to the fewest
        double[] Share(int p) { var b = sim.AgeBands(p); double s = b.Sum(); return b.Select(x => x / s).ToArray(); }
        var before = Share(to);
        double moved = 0.2 * sim.TotalPop(to);
        sim.FamilyMove(from, to, moved);
        var after = Share(to);
        Out($"migrants: the receiving province's 15–24 band {before[2]:P1} -> {after[2]:P1}, 45+ {before[4]:P1} -> {after[4]:P1}");
        Assert.True(after[2] > before[2] + 0.01, "the young arrive");
        Assert.True(after[4] < before[4], "the old stay home");
    }

    [Fact]
    public void SaveAndLoadWithMovesContinueBitForBit()
    {
        var data = GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"family_enabled\": true, \"family_moves_enabled\": true }"));
        foreach (int start in new[] { 200, 360, 700 })
        {
            var a = Simulation.NewGame(data, 2);
            Days(a, start);
            var b = SaveGame.Load(data, SaveGame.Serialize(a), out _);
            Assert.True(b.FamilyMovesOn);
            for (int d = 1; d <= 120; d++)
            {
                a.Tick(); b.Tick();
                Assert.True(SaveGame.StateHash(a.State) == SaveGame.StateHash(b.State), $"saved on day {start}: differs {d} days on");
            }
        }
    }

    [Fact]
    public void ACenturyWithMovesKeepsTheClassesToTheirPlaces()
    {
        var sim = Simulation.NewGame(Moves, 4);
        Days(sim, 365 * 40 + 10);
        int nobles = sim.Data.PopClasses.IndexOf("nobles");
        double idle = Land(sim).Sum(p => sim.Jobs(p).Unemployed(nobles)), size = ClassSize(sim, "nobles"), share = size / People(sim);
        Out($"forty years with moves: nobles {share:P2} of the people, {idle / size:P1} of them without a place");
        Assert.True(idle / size < 0.3, $"{idle / size:P1} of nobles without a place");
        Assert.Empty(sim.CheckInvariants());
    }
}
