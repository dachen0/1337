using Sim.Data;
using Sim.State;

namespace Sim.Tests;

[Collection("world")]
public class SimulationTests
{
    readonly WorldFixture w;

    public SimulationTests(WorldFixture fixture) { w = fixture; }

    Simulation NewSim(ulong seed = 1) => Simulation.NewGame(w.Data, seed);

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    [Fact]
    public void MapAdjacencyIsSymmetricAndAllLandIsOwned()
    {
        var map = w.Data.Map;
        foreach (var p in map.Provinces)
            foreach (int n in p.Neighbors)
                Assert.Contains(p.Id, map.Provinces[n].Neighbors);
        var sim = NewSim();
        foreach (var p in map.Provinces)
            if (!p.Sea) Assert.True(sim.P(p.Id).Owner >= 0, $"{p.Name} has no owner");
        foreach (var c in sim.State.Countries)
            Assert.Equal(c.Id, sim.P(c.Capital).Owner);
    }

    [Fact]
    public void SameSeedGivesSameGame()
    {
        var a = NewSim(3);
        var b = NewSim(3);
        Run(a, 3 * 365);
        Run(b, 3 * 365);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
    }

    [Fact]
    public void SaveAndLoadContinuesIdentically()
    {
        var a = NewSim(9);
        Run(a, 2 * 365 + 40);
        var json = SaveGame.Serialize(a);
        var b = SaveGame.Load(w.Data, json, out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Run(a, 400);
        Run(b, 400);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
    }

    [Fact]
    public void SavesOfAnotherFormatVersionAreRefused()
    {
        var sim = NewSim(9);
        Run(sim, 40);
        string Edit(Action<System.Text.Json.Nodes.JsonNode> change)
        {
            var node = System.Text.Json.Nodes.JsonNode.Parse(SaveGame.Serialize(sim))!;
            change(node);
            return node.ToJsonString();
        }
        Assert.Equal(SaveGame.FormatVersion, SaveGame.Load(w.Data, SaveGame.Serialize(sim), out _).State.Version);

        // The format before this one still loads, and is this format from then on.
        var seven = SaveGame.Load(w.Data, Edit(n => { n["Header"]!["Version"] = SaveGame.OldestReadableVersion; n["State"]!["Version"] = SaveGame.OldestReadableVersion; }), out _);
        Assert.Equal(SaveGame.FormatVersion, seven.State.Version);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(seven.State));

        // An old save (format 1, before characters) and one from a newer build are refused with a clear message.
        var old = Assert.Throws<InvalidDataException>(() => SaveGame.Load(w.Data, Edit(n => { n["Header"]!["Version"] = 1; n["State"]!["Version"] = 1; }), out _));
        Assert.Contains("older version", old.Message);
        var newer = Assert.Throws<InvalidDataException>(() => SaveGame.Load(w.Data, Edit(n => n["State"]!["Version"] = SaveGame.FormatVersion + 1), out _));
        Assert.Contains("newer version", newer.Message);
        // A scheduled event of a kind this build does not know.
        var unknown = Assert.Throws<InvalidDataException>(() => SaveGame.Load(w.Data, Edit(n => n["State"]!["Events"]!["Heap"]![0]!["Kind"] = 999), out _));
        Assert.Contains("scheduled event", unknown.Message);
    }

    /// <summary>
    /// A huge army against a small one: a battle round's casualties are capped at the men a side has, shared
    /// by its armies in proportion to their men, so no army ends with negative strength (the plausibility
    /// harness found 91 such armies in a 100-year run).
    /// </summary>
    [Fact]
    public void ABattleCannotKillMoreMenThanASideHas()
    {
        var sim = NewSim(5);
        int a = sim.State.Countries.First(c => sim.NeighborCountries(c.Id).Count > 0).Id;
        int b = sim.NeighborCountries(a)[0];
        Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
        int p = sim.C(b).Capital;
        foreach (var x in sim.ArmiesAt(p).ToList()) sim.RemoveArmy(x);
        // 400,000 men against 1,300: even the lowest roll kills 1,371 a round without the cap.
        var big = sim.CreateArmy(a, p, 400, 1.0);
        var d1 = sim.CreateArmy(b, p, 1, 1.0);
        var d2 = sim.CreateArmy(b, p, 1, 1.0);
        d2.Men = 300;
        double lossesBefore = sim.CampaignStats.BattleLosses;
        sim.Tick();
        foreach (var x in new[] { big, d1, d2 }) Assert.True(double.IsFinite(x.Men) && x.Men >= 0, $"{x.Name} of {sim.CountryName(x.Owner)} has {x.Men} men");
        // Nearly all of them go in the round (a dice roll and the ground decide the last few: 27 of 1,300 stood in a
        // world that a new practice in data had reshuffled), and none can fall below nothing.
        Assert.True(d1.Men + d2.Men < 130, $"{d1.Men + d2.Men:F0} of 1,300 left");
        double losses = sim.CampaignStats.BattleLosses - lossesBefore;
        Assert.True(losses <= 1300 + 100, $"{losses:F0} men lost in a battle where the small side had 1,300");

        // An even fight: each army of a side loses the same share of its men.
        var sim2 = NewSim(5);
        Assert.True(sim2.Execute(new DeclareWarCmd(a, b)).Ok);
        foreach (var x in sim2.ArmiesAt(p).ToList()) sim2.RemoveArmy(x);
        sim2.CreateArmy(a, p, 8, 1.0);
        var e1 = sim2.CreateArmy(b, p, 6, 1.0);
        var e2 = sim2.CreateArmy(b, p, 2, 1.0);
        sim2.Tick();
        Assert.NotNull(sim2.BattleAt(p));
        Assert.True(e1.Men < 6000 && e2.Men < 2000);
        Assert.Equal(e1.Men / 6000, e2.Men / 2000, 3);
    }

    [Fact]
    public void LongRunKeepsInvariants()
    {
        var sim = NewSim(11);
        int wars = 0;
        for (int day = 0; day < 40 * 365; day++)
        {
            sim.Tick();
            wars = Math.Max(wars, sim.State.Wars.Count);
            if (day % 365 != 0) continue;
            var problems = sim.CheckInvariants();
            Assert.True(problems.Count == 0, string.Join("\n", problems));
            foreach (var ps in sim.State.Provinces)
            {
                foreach (var g in ps.Pops)
                {
                    Assert.True(g.Size >= 0 && double.IsFinite(g.Size));
                    Assert.InRange(g.Satisfaction, -0.001, 1.001);
                }
                if (ps.Owner >= 0) Assert.True(sim.C(ps.Owner).Alive);
                if (ps.Controller != ps.Owner) Assert.True(sim.AtWar(ps.Controller, ps.Owner), "occupier must be at war with the owner");
            }
            foreach (var a in sim.State.Armies)
            {
                Assert.True(sim.C(a.Owner).Alive);
                Assert.True(a.Men >= 0 && double.IsFinite(a.Morale));
                Assert.False(sim.Map.Provinces[a.Location].Sea);
            }
            foreach (var war in sim.State.Wars)
                Assert.True(sim.C(war.Attacker).Alive && sim.C(war.Defender).Alive);
            foreach (var c in sim.State.Countries.Where(c => c.Alive))
            {
                Assert.True(double.IsFinite(c.Treasury));
                Assert.NotEmpty(sim.ProvincesOf(c.Id));
            }
        }
        Assert.True(wars > 0, "the AI never went to war in 40 years");
    }

    [Fact]
    public void WarOccupationAndPeaceTransferProvinces()
    {
        var sim = NewSim(5);
        // Find two neighbours.
        int a = -1, b = -1;
        foreach (var c in sim.State.Countries)
        {
            var n = sim.NeighborCountries(c.Id);
            if (n.Count > 0 && sim.ProvincesOf(n[0]).Count >= 2) { a = c.Id; b = n[0]; break; }
        }
        Assert.True(a >= 0);
        int taken = sim.ProvincesOf(b).First(p => p != sim.C(b).Capital);
        Assert.True(sim.Execute(new DeclareWarCmd(a, b, WarAimKind.Conquest, new[] { taken })).Ok);
        Assert.True(sim.AtWar(a, b));
        var war = sim.WarBetween(a, b)!;
        Assert.Equal(new[] { taken }, war.AimProvinces);
        double before = sim.WarScore(war, a);
        sim.SetController(taken, a);
        double ws = sim.WarScore(war, a);
        Assert.True(ws > before, "occupying enemy land raises the war score");
        Assert.Equal(-ws, sim.WarScore(war, b), 6);
        // Holding the aim for a long time, and the enemy's will to fight gone, make the province affordable.
        war.AimScore = sim.D.MaxAimScore;
        war.BattleScore = sim.D.MaxBattleScore;
        foreach (var army in sim.ArmiesOf(b).ToList()) sim.RemoveArmy(army);
        ws = sim.WarScore(war, a);
        double cost = sim.PeaceCost(war, a, new[] { taken }, 0);
        Assert.True(cost <= ws + sim.Willingness(b, war) + sim.D.PeaceAcceptSlack, $"cost {cost}, war score {ws}");

        var result = sim.Execute(new OfferPeaceCmd(a, war.Id, a, new[] { taken }, 0));
        Assert.True(result.Ok, result.Text);
        Assert.Equal(a, sim.P(taken).Owner);
        Assert.False(sim.AtWar(a, b));
        Assert.NotNull(sim.TruceBetween(a, b));
        Assert.Contains(sim.State.Diplomacy.History, r => r.Id == war.Id && r.Outcome == WarResult.AttackersWon && r.ProvincesCeded == 1);
        // The loser remembers: a claim on the lost province.
        Assert.Equal(ClaimKind.Lost, sim.ClaimOn(b, taken));
    }

    [Fact]
    public void PlayerReceivesPeaceOffersInsteadOfAutoAccepting()
    {
        var sim = NewSim(6);
        int a = sim.State.Countries.First(c => sim.NeighborCountries(c.Id).Count > 0).Id;
        int b = sim.NeighborCountries(a)[0];
        sim.State.PlayerCountry = b;
        sim.Execute(new DeclareWarCmd(a, b));
        var war = sim.WarBetween(a, b)!;
        var r = sim.Execute(new OfferPeaceCmd(a, war.Id, a, Array.Empty<int>(), 0));
        Assert.True(r.Ok);
        Assert.True(sim.AtWar(a, b));
        var offer = Assert.Single(sim.State.Offers);
        Assert.True(sim.Execute(new RespondPeaceCmd(b, offer.Id, true)).Ok);
        Assert.False(sim.AtWar(a, b));
    }

    [Fact]
    public void ArmiesMoveAlongPathsAndRecruitingCostsGoldAndManpower()
    {
        var sim = NewSim(2);
        var c = sim.State.Countries.OrderByDescending(x => sim.ProvincesOf(x.Id).Count).First();
        int target = sim.ProvincesOf(c.Id).OrderByDescending(p => sim.Map.CenterDistance(p, c.Capital)).First();
        // Most realms start without a field army now (the start force is what the budget carries): raise one if needed.
        var army = sim.ArmiesOf(c.Id).FirstOrDefault() ?? sim.CreateArmy(c.Id, c.Capital, 1, 1.0);
        var path = sim.FindPath(c.Id, army.Location, target);
        Assert.NotNull(path);
        int prev = army.Location;
        foreach (int p in path!) { Assert.True(sim.Map.AreNeighbors(prev, p)); prev = p; }

        Assert.True(sim.Execute(new MoveArmyCmd(c.Id, army.Id, target)).Ok);
        sim.State.PlayerCountry = c.Id; // keep the AI from re-ordering this army
        for (int i = 0; i < 400 && army.Location != target; i++) sim.Tick();
        Assert.Equal(target, army.Location);

        c.Treasury = 100;
        double manpower = c.Manpower = 5000;
        Assert.True(sim.Execute(new RecruitCmd(c.Id, c.Capital, 2)).Ok);
        Assert.Equal(100 - 2 * sim.D.RegimentCost, c.Treasury, 6);
        Assert.Equal(manpower - 2 * sim.D.RegimentSize, c.Manpower, 6);
    }

    [Fact]
    public void BreakdownMatchesComputedValue()
    {
        var sim = NewSim();
        foreach (int p in sim.ProvincesOf(0))
        {
            var b = new Breakdown();
            Assert.Equal(sim.CrownRevenue(p), sim.CrownRevenue(p, b), 9);
            Assert.NotEmpty(b.Lines);
            Assert.Equal(sim.ProvinceOutput(p), sim.ProvinceOutput(p, new Breakdown()), 9);
            Assert.Equal(sim.CrownShare(p), sim.CrownShare(p, new Breakdown()), 9);
        }
    }
}

[Collection("world")]
public class ModdingTests
{
    readonly WorldFixture w;

    public ModdingTests(WorldFixture fixture) { w = fixture; }

    [Fact]
    public void ExampleModAddsBuildingAndOverridesOneDefine()
    {
        var mods = ModInfo.Discover(Path.Combine(w.Root, "mods")).Where(m => m.Id == "example_mod").ToList();
        Assert.Single(mods);
        var src = WorldFixture.MakeSource(w.Root, 7, mods);
        var data = GameData.Load(src, mods.Select(m => m.Id));
        Assert.True(data.Buildings.TryGet("lighthouse", out _));
        Assert.True(data.Buildings.TryGet("marketplace", out _));
        Assert.Equal(15, data.Defines.SiegeBaseDays);
        Assert.Equal(w.Data.Defines.SiegeDaysPerFortLevel, data.Defines.SiegeDaysPerFortLevel);
    }

    [Fact]
    public void ContentErrorsAreReportedNotIgnored()
    {
        var src = new MemoryDataSource(w.Source);
        src.Put("common/buildings/99_bad.json", """{ "bad_building": { "cost": 10, "modifiers": { "tax_efficency": 0.5 } } }""");
        src.Put("common/defines/99_bad.json", """{ "regiment_sise": 5 }""");
        var e = Assert.Throws<DataException>(() => GameData.Load(src));
        Assert.Contains(e.Errors, x => x.Contains("regiment_sise"));
        var src2 = new MemoryDataSource(w.Source);
        src2.Put("common/buildings/99_bad.json", """{ "bad_building": { "cost": 10, "modifiers": { "tax_efficency": 0.5 } } }""");
        var e2 = Assert.Throws<DataException>(() => GameData.Load(src2));
        Assert.Contains(e2.Errors, x => x.Contains("tax_efficency"));
    }
}
