using Sim.Data;
using Sim.State;

namespace Sim.Tests;

[Collection("world")]
public class DiseaseTests
{
    readonly WorldFixture w;

    public DiseaseTests(WorldFixture fixture) { w = fixture; }

    const string Plague = "great_plague";

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    /// <summary>The most populous land province with at least three land neighbours.</summary>
    static int BusyProvince(Simulation sim) =>
        Enumerable.Range(0, sim.Map.Count)
            .Where(p => !sim.Map.Provinces[p].Sea && sim.Map.Provinces[p].Neighbors.Count(n => !sim.Map.Provinces[n].Sea) >= 3)
            .OrderByDescending(p => sim.TotalPop(p)).ThenBy(p => p).First();

    /// <summary>A new game advanced to early June, when plague spreads well.</summary>
    // These tests are about the crowd's spread and immunity; the carrier has its own (DiseaseCarrierTests).
    GameData? noCarrier;
    Simulation SummerGame(ulong seed)
    {
        noCarrier ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"disease_carrier_enabled\": false }"));
        var sim = Simulation.NewGame(noCarrier, seed);
        Run(sim, 155);
        return sim;
    }

    static double ClassPop(Simulation sim, int p, string cls)
    {
        int c = sim.Data.PopClasses.IndexOf(cls);
        return sim.State.Provinces[p].Pops.Where(g => g.Class == c).Sum(g => g.Size);
    }

    [Fact]
    public void DiseasesLoadFromData()
    {
        Assert.True(w.Data.Diseases.TryGet(Plague, out var plague));
        Assert.Equal(12, plague.Seasonality.Count);
        Assert.True(w.Data.Diseases.Count >= 2, "ship the great plague and at least one lesser epidemic");
        Assert.True(w.Data.DiseaseDefines.KmPerPixel > 0);
    }

    [Fact]
    public void SameSeedGivesSameGameWithAnOutbreak()
    {
        string Play()
        {
            var sim = SummerGame(3);
            int p = BusyProvince(sim);
            Assert.NotNull(sim.StartOutbreak(Plague, p));
            Run(sim, 2 * 365);
            return SaveGame.StateHash(sim.State);
        }
        Assert.Equal(Play(), Play());
    }

    [Fact]
    public void SaveAndLoadMidOutbreakContinuesIdentically()
    {
        var a = SummerGame(9);
        int p = BusyProvince(a);
        Assert.NotNull(a.StartOutbreak(Plague, p));
        Run(a, 90);
        Assert.NotEmpty(a.State.Epidemics.Active);
        Assert.NotNull(a.OutbreakAt(0, p));

        var b = SaveGame.Load(a.Data, SaveGame.Serialize(a), out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Assert.Equal(a.State.Epidemics.Active.Count, b.State.Epidemics.Active.Count);
        Assert.Equal(a.ImmuneShare(0, p), b.ImmuneShare(0, p), 12);
        Assert.Equal(a.CharacterMortalityFactor(p), b.CharacterMortalityFactor(p), 12);

        Run(a, 400);
        Run(b, 400);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
    }

    [Fact]
    public void ForcedOutbreakSpreadsToNeighboursAndKillsWithinRange()
    {
        var sim = SummerGame(5);
        int p = BusyProvince(sim);
        double pop0 = sim.TotalPop(p);
        double nobles0 = ClassPop(sim, p, "nobles"), peasants0 = ClassPop(sim, p, "peasants");
        int start = sim.State.Day;
        var o = sim.StartOutbreak(Plague, p)!;
        Assert.NotNull(o);

        var messages = sim.Messages.Count;
        Run(sim, 365);
        var ds = sim.DiseaseStateOf(0);

        // It spread overland: neighbours were struck after the source.
        var neighbours = sim.Map.Provinces[p].Neighbors.Where(n => !sim.Map.Provinces[n].Sea).ToList();
        int struck = neighbours.Count(n => ds.LastStart[n] > start);
        Assert.True(struck >= 1, $"no neighbour of {sim.ProvinceName(p)} was infected within a year");

        // A dense province in its first wave loses a large share, but not everyone.
        double toll = ds.LastToll[p];
        Assert.InRange(toll, 0.15, 0.70);
        Assert.InRange(sim.TotalPop(p), pop0 * 0.3, pop0 * 0.9);

        // Nobles die at a lower rate than peasants (class multipliers in data).
        double noblesToll = 1 - ClassPop(sim, p, "nobles") / nobles0;
        double peasantsToll = 1 - ClassPop(sim, p, "peasants") / peasants0;
        Assert.True(noblesToll < peasantsToll * 0.8, $"nobles {noblesToll:P0} vs peasants {peasantsToll:P0}");

        // Survivors are immune, and the country heard about it.
        Assert.True(sim.ImmuneShare(0, p) > 0.2);
        Assert.Contains(sim.Messages.Skip(messages), m => m.Text.Contains(sim.Data.Diseases[0].Name));
    }

    [Fact]
    public void ImmunityReducesASecondWave()
    {
        // Two games from the same start: one struck in the first summer, both struck in the second.
        var once = SummerGame(7);
        var twice = SummerGame(7);
        int p = BusyProvince(once);
        Assert.NotNull(twice.StartOutbreak(Plague, p));
        Run(once, 365);
        Run(twice, 365);
        double immune = twice.ImmuneShare(0, p);
        Assert.True(immune > 0.3, $"immune share after the first wave {immune:P0}");
        Assert.Null(twice.OutbreakAt(0, p));

        double popOnce = once.TotalPop(p), popTwice = twice.TotalPop(p);
        Assert.NotNull(once.StartOutbreak(Plague, p));
        Assert.NotNull(twice.StartOutbreak(Plague, p));
        Run(once, 300);
        Run(twice, 300);
        double tollFresh = 1 - once.TotalPop(p) / popOnce;
        double tollImmune = 1 - twice.TotalPop(p) / popTwice;
        Assert.True(tollFresh > 0.15, $"a fresh population should suffer, toll {tollFresh:P0}");
        Assert.True(tollImmune < tollFresh * 0.5, $"second wave {tollImmune:P0} should be well below a first wave {tollFresh:P0}");
    }

    [Fact]
    public void CharacterMortalityRisesWhereThePlagueStruck()
    {
        var sim = SummerGame(4);
        int p = BusyProvince(sim);
        int far = Enumerable.Range(0, sim.Map.Count).Where(x => !sim.Map.Provinces[x].Sea)
            .OrderByDescending(x => sim.Map.CenterDistance(x, p)).First();
        Assert.Equal(1.0, sim.CharacterMortalityFactor(p));
        sim.StartOutbreak(Plague, p);
        Run(sim, 30);
        var def = sim.Data.Diseases[0];
        Assert.InRange(sim.CharacterMortalityFactor(p), 1.3, def.CharacterMortalityFactor + 1e-9);
        Assert.True(sim.CharacterMortalityFactor(p, female: true) > sim.CharacterMortalityFactor(p));
        Assert.Equal(1.0, sim.CharacterMortalityFactor(far), 9);
    }

    [Fact]
    public void InfectedArmiesLoseMenAndCarryIt()
    {
        var sim = SummerGame(6);
        int p = BusyProvince(sim);
        int owner = sim.P(p).Owner;
        sim.State.PlayerCountry = owner; // keep the AI from moving or merging the test army
        var army = sim.CreateArmy(owner, p, 10, 1.0);
        sim.StartOutbreak(Plague, p, 400);
        for (int i = 0; i < 60 && !sim.InfectionsOf(army.Id).Any(); i++) sim.Tick();
        var inf = Assert.Single(sim.InfectionsOf(army.Id));
        double men = army.Men, lost0 = inf.MenLost;
        Run(sim, 20);
        // Four steps of 5 days at 0.15% a day: about 3% of the men (other losses and reinforcements aside).
        double lost = inf.MenLost - lost0;
        Assert.InRange(lost, men * 0.01, men * 0.06);
    }

    [Fact]
    public void PortQuarantineIsACommandWithAMonthlyCost()
    {
        Simulation Game(out int c)
        {
            var sim = Simulation.NewGame(w.Data, 8);
            c = Enumerable.Range(0, sim.State.Countries.Count).First(x => sim.State.Countries[x].Alive && sim.QuarantineCost(x) > 0);
            sim.State.PlayerCountry = c; // the AI leaves the player's ports alone
            sim.State.Countries[c].Treasury = 1000;
            return sim;
        }
        var open = Game(out int c);
        var closed = Game(out _);
        Assert.True(closed.Execute(new SetQuarantineCmd(c, true)).Ok);
        Assert.True(closed.IsQuarantined(c));
        double cost = closed.QuarantineCost(c);
        Run(open, 65);
        Run(closed, 65);
        // Two or three month starts in 65 days, each charging the monthly cost.
        double paid = open.State.Countries[c].Treasury - closed.State.Countries[c].Treasury;
        Assert.InRange(paid, cost * 1.9, cost * 3.1);

        Assert.True(closed.Execute(new SetQuarantineCmd(c, false)).Ok);
        Assert.False(closed.IsQuarantined(c));
        int landlocked = Enumerable.Range(0, open.State.Countries.Count)
            .FirstOrDefault(x => open.State.Countries[x].Alive && open.ProvincesOf(x).Count > 0 && open.QuarantineCost(x) == 0, -1);
        if (landlocked >= 0) Assert.False(open.Execute(new SetQuarantineCmd(landlocked, true)).Ok);
    }

    [Fact]
    public void BadDiseaseDataIsReported()
    {
        var src = new MemoryDataSource(w.Source);
        src.Put("common/diseases/99_bad.json",
            """{ "bad_pox": { "seasonality": [1, 1], "class_mortality": { "serfs": 1.0 }, "arrival_sites": "moon" } }""");
        var e = Assert.Throws<DataException>(() => GameData.Load(src));
        Assert.Contains(e.Errors, x => x.Contains("seasonality"));
        Assert.Contains(e.Errors, x => x.Contains("serfs"));
        Assert.Contains(e.Errors, x => x.Contains("moon"));
    }
}
