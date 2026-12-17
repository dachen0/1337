using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// The structures layer (docs/design/structures.md): pressures with breakdowns that sum, personalness damping the
/// ruler's person, war from position and consent rather than temperament, the realm tiring of a war, leaders from
/// movements, determinism and save/load.
/// </summary>
[Collection("world")]
public class StructuresTests
{
    readonly WorldFixture w;

    public StructuresTests(WorldFixture fixture) { w = fixture; }

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    static GameData? noArmies;

    /// <summary>
    /// Armies by source off: the lords' backing is their loyalty and this system's terms, so a lord that hates the king
    /// backs nothing (with armies on, loyalty counts at half weight among the armies' reasons; see the test of
    /// <c>ServesOn</c> below).
    /// </summary>
    GameData NoArmies => noArmies ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"armies_enabled\": false }"));

    static double Sum(Breakdown b) => b.Lines.Where(l => l.Kind is Breakdown.Kind.Base or Breakdown.Kind.Add).Sum(l => l.Value);

    /// <summary>A realm with lords, neighbours and a type whose lords must agree to a war.</summary>
    static int FeudalRealm(Simulation sim) =>
        sim.State.Countries.Where(c => c.Alive && sim.LordsOf(c.Id).Count >= 3 && sim.Neighbours(c.Id).Count >= 2
                                       && sim.RealmStructureOf(c.Id).WarConsent == "lords" && sim.CrownShareOfMen(c.Id) < 0.4)
            .OrderByDescending(c => sim.LordsOf(c.Id).Count).ThenBy(c => c.Id).First().Id;

    [Fact]
    public void TemperamentsAreGone()
    {
        Assert.Null(typeof(Country).GetField("Aggressiveness"));
        Assert.Null(typeof(Country).GetField("Builder"));
        Assert.Null(typeof(CountrySetup).GetField("Aggressiveness"));
        Assert.Null(typeof(CountrySetup).GetField("Builder"));
    }

    [Fact]
    public void PressureBreakdownsSumToTheirValues()
    {
        var sim = Simulation.NewGame(w.Data, 3);
        Run(sim, 2 * 365 + 5);
        int checkedAny = 0;
        foreach (var c in sim.State.Countries.Where(c => c.Alive))
            foreach (var k in new[] { PressureKind.Land, PressureKind.Elite, PressureKind.Fiscal, PressureKind.Trade })
            {
                var b = new Breakdown();
                double v = sim.PressureBreakdown(c.Id, k, b);
                Assert.Equal(v, Sum(b), 6);
                Assert.InRange(v, 0, 1);
                if (k == PressureKind.Trade) continue;
                var t = new Breakdown();
                double today = sim.PressureToday(c.Id, k, t);
                Assert.Equal(today, Sum(t), 6);
                checkedAny++;
            }
        Assert.True(checkedAny > 0);
        foreach (var c in sim.State.Countries.Where(c => c.Alive))
        {
            var b = new Breakdown();
            double app = sim.WarAppetite(c.Id, b);
            double raw = Sum(b) * b.Lines.Where(l => l.Kind == Breakdown.Kind.Percent).Aggregate(1.0, (a, l) => a * (1 + l.Value));
            Assert.Equal(Math.Clamp(raw, sim.Data.Structures.AppetiteMin, sim.Data.Structures.AppetiteMax), app, 6);
        }
    }

    [Fact]
    public void WhereRuleIsConstrainedARulersSkillBarelyMovesRevenue()
    {
        var sim = Simulation.NewGame(w.Data, 4);
        // A realm whose taxes need consent: with assemblies on (Assemblies.cs), one that has an assembly, whose depth is its own.
        int c = sim.State.Countries.Where(x => x.Alive && !x.Minority && (sim.AssembliesOn ? sim.AssemblyOf(x.Id) != null : sim.RealmStructureOf(x.Id).TaxConsent))
            .OrderByDescending(x => sim.ProvincesOf(x.Id).Count).First().Id;
        var ruler = sim.RulerOf(c)!;
        ruler.Traits.Clear();
        var cs = sim.StructuresOf(c);
        double Revenue(int governance)
        {
            ruler.Skills[Skill.Governance] = governance;
            sim.ReckonNow(c); // recomputes personalness and drops the ruler modifiers' cache
            return sim.CountryIncome(c);
        }
        double mean = sim.CR.Generation.SkillMean, sd = sim.CR.Generation.SkillSpread;
        int up = (int)Math.Round(mean + sd), avg = (int)Math.Round(mean);

        // π ≈ 0.1: an assembly that holds the purse and a deep administration.
        cs.Depth[(int)Institution.Assembly] = 0.85;
        if (sim.AssemblyOf(c) is { } assembly) assembly.Depth = 0.85;
        cs.Depth[(int)Institution.Administration] = 0.4;
        Assert.InRange(sim.Personalness(c, PersonalFunction.Revenue), 0.08, 0.14);
        double constrained = Revenue(up) / Revenue(avg) - 1;

        // π = 1: a personal monarchy.
        for (int i = 0; i < cs.Depth.Length; i++) cs.Depth[i] = 0;
        if (sim.AssemblyOf(c) is { } a0) a0.Depth = 0;
        Assert.Equal(1, sim.Personalness(c, PersonalFunction.Revenue), 6);
        double personal = Revenue(up) / Revenue(avg) - 1;

        // +1 SD of governance: under 1% of revenue where rule is constrained, a few percent where it is personal.
        Assert.InRange(constrained, -0.01, 0.01);
        Assert.True(personal > 5 * Math.Abs(constrained) && personal > 0.01, $"personal {personal:P2}, constrained {constrained:P2}");
        // No ruler term touches the peasants' satisfaction or output.
        var b = new Breakdown();
        sim.CountryMod(c, ModKeys.Satisfaction, b);
        Assert.DoesNotContain(b.Lines, l => l.Label.StartsWith("Ruler"));
    }

    [Fact]
    public void TheSamePositionGivesTheSameAppetiteAndAChangedPositionAnother()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        Run(sim, 400);
        var alive = sim.State.Countries.Where(c => c.Alive && sim.LordsOf(c.Id).Count > 0 && !c.Minority).Take(2).Select(c => c.Id).ToArray();
        int a = alive[0], b = alive[1];
        foreach (int c in alive)
        {
            sim.RulerOf(c)!.Traits.Clear();
            var cs = sim.StructuresOf(c);
            cs.Land = 0.2; cs.Elite = 0.3; cs.Fiscal = 0.1; cs.Trade = 0.05; cs.WarParty = 0.7;
        }
        Assert.Equal(sim.WarAppetite(a), sim.WarAppetite(b), 9);
        Assert.Equal(sim.WarRatioFactor(a), sim.WarRatioFactor(b), 9);

        // The nobility squeezed: more appetite, worse odds accepted. The crown in debt: less appetite, better odds wanted.
        double appetite = sim.WarAppetite(a), odds = sim.WarRatioFactor(a);
        sim.StructuresOf(a).Elite = 0.7;
        Assert.True(sim.WarAppetite(a) > appetite + 0.3);
        Assert.True(sim.WarRatioFactor(a) < odds);
        sim.StructuresOf(a).Elite = 0.3;
        sim.StructuresOf(a).Fiscal = 0.6;
        Assert.True(sim.WarAppetite(a) < appetite - 0.4);
        Assert.True(sim.WarRatioFactor(a) > odds);
    }

    [Fact]
    public void NoWarWithoutTheLordsWhereTheirConsentIsNeeded()
    {
        var sim = Simulation.NewGame(NoArmies, 6);
        Run(sim, 400);
        int c = FeudalRealm(sim);
        // Every lord against any war; the crown too weak to go alone.
        foreach (int id in sim.LordsOf(c)) sim.Remember(sim.State.Realm.Lords[id], "Test: hates the king", -200);
        Assert.True(sim.CrownShareOfMen(c) < sim.Data.Structures.CrownAlone);
        foreach (int n in sim.Neighbours(c))
        {
            var check = sim.WhoMustAgree(c, ConsentAct.War, n);
            Assert.True(check.Required, check.Summary);
            Assert.False(check.Given, check.Summary);
            Assert.Contains(check.Parties, p => p.Kind == GroupKind.Lord && !p.Agrees && p.Reasons.Count > 0);
        }
        Assert.All(sim.WarOptions(c), o => Assert.NotNull(o.Refusal));
        // The AI never declares a war in these months (it would need its lords).
        for (int m = 0; m < 24; m++)
        {
            foreach (int id in sim.LordsOf(c))
                if (!sim.State.Realm.Lords[id].Memories.Any(x => x.Reason == "Test: hates the king"))
                    sim.Remember(sim.State.Realm.Lords[id], "Test: hates the king", -200);
            Run(sim, 30);
            if (!sim.State.Countries[c].Alive || sim.CrownShareOfMen(c) >= sim.Data.Structures.CrownAlone) break;
        }
        Assert.DoesNotContain(sim.State.Wars, x => x.Attacker == c && x.StartDay > sim.State.Day - 24 * 30);
        Assert.DoesNotContain(sim.State.Diplomacy.History, x => x.Attacker == c && x.Start > sim.State.Day - 24 * 30);
    }

    [Fact]
    public void ACrownThatGoesToWarOverItsLordsHeadsIsRemembered()
    {
        var sim = Simulation.NewGame(w.Data, 7);
        Run(sim, 400);
        int c = FeudalRealm(sim);
        foreach (int id in sim.LordsOf(c)) sim.Remember(sim.State.Realm.Lords[id], "Test: hates the king", -200);
        int target = sim.Neighbours(c).First(n => sim.CannotDeclareWar(c, n) == null);
        sim.State.PlayerCountry = c; // the player may act against the lords' will; the AI does not
        var result = sim.Execute(new DeclareWarCmd(c, target));
        Assert.True(result.Ok, result.Text);
        Assert.Contains(sim.State.Realm.Lords, l => l.Alive && l.Realm == c && l.Memories.Any(m => m.Reason.StartsWith("Dragged into a war")));
    }

    [Fact]
    public void LordsWhoWillNotFightOnTireTheRealm()
    {
        var sim = Simulation.NewGame(NoArmies, 8);
        Run(sim, 400);
        int c = FeudalRealm(sim);
        int target = sim.Neighbours(c).First(n => sim.CannotDeclareWar(c, n) == null);
        sim.State.PlayerCountry = c;
        Assert.True(sim.Execute(new DeclareWarCmd(c, target)).Ok);
        var war = sim.State.Wars.First(x => x.Attacker == c);
        var before = new Breakdown();
        double calm = sim.Willingness(c, war, before);
        foreach (int id in sim.LordsOf(c)) sim.Remember(sim.State.Realm.Lords[id], "Test: hates the war", -200);
        var after = new Breakdown();
        double tired = sim.Willingness(c, war, after);
        // No lord would fight on: the term is at its full weight, 40·(1 − 0).
        Assert.Contains(after.Lines, l => l.Label.StartsWith("The realm is tired") && l.Value >= sim.Data.Structures.PeaceTired * 0.99);
        Assert.True(tired > calm);
    }

    /// <summary>
    /// Armies by source on: a lord fights on while its contingent serves its term in the war, whatever it now thinks of
    /// the war; the others count as fighting on only if they would come again (ServesOn).
    /// </summary>
    [Fact]
    public void WithArmiesBySourceLordsWhoseMenServeFightOn()
    {
        // Seed 10: seed 8 had no lord's contingent serving once disease round two reshuffled the small world.
        var sim = Simulation.NewGame(w.Data, 10);
        Assert.True(sim.ArmiesOn);
        Run(sim, 400);
        int c = FeudalRealm(sim);
        int target = sim.Neighbours(c).First(n => sim.CannotDeclareWar(c, n) == null);
        Assert.True(sim.Execute(new DeclareWarCmd(c, target)).Ok);
        Run(sim, 5); // the lords are summoned the day after the war begins
        var serving = sim.LordsOf(c).Where(id => sim.ContingentOfLord(id) is { Rising: false }).ToHashSet();
        Assert.NotEmpty(serving);
        foreach (int id in sim.LordsOf(c)) sim.Remember(sim.State.Realm.Lords[id], "Test: hates the war", -200);
        var check = sim.WhoMustAgree(c, ConsentAct.Peace, target);
        var lords = check.Parties.Where(p => p.Kind == GroupKind.Lord).ToList();
        Assert.All(lords.Where(p => serving.Contains(p.Id)), p => Assert.True(p.Agrees, $"{p.Name}'s men serve, yet it is counted out"));
        Assert.All(lords.Where(p => !serving.Contains(p.Id)), p => Assert.Equal(sim.Turnout(p.Stance) > 0, p.Agrees));
        Assert.True(check.Support >= lords.Where(p => serving.Contains(p.Id)).Sum(p => p.Weight) - 1e-9);
    }

    [Fact]
    public void ElectorsChooseByInterestNotAbility()
    {
        var sim = Simulation.NewGame(w.Data, 9);
        var someone = sim.State.Characters.First(x => x.Alive && !x.Female && sim.IsAdult(x) && x.House >= 0 && sim.AgeOf(x) < 50);
        var skills = (int[])someone.Skills.Clone();
        for (int s = 0; s < Skill.Count; s++) someone.Skills[s] = sim.CR.Generation.SkillMax;
        double able = sim.ElectiveScore(someone, -1);
        for (int s = 0; s < Skill.Count; s++) someone.Skills[s] = 0;
        double dull = sim.ElectiveScore(someone, -1);
        someone.Skills = skills;
        // Ability counts only as statecraft, a little: at most ElectiveStatecraft per SD.
        double sd = sim.CR.Generation.SkillSpread;
        Assert.InRange(able - dull, 0, sim.CR.Succession.ElectiveStatecraft * (sim.CR.Generation.SkillMax + 3) / sd + 1e-9);
    }

    [Fact]
    public void MovementsRaiseLeadersFromTheirOwnPeople()
    {
        var sim = Simulation.NewGame(w.Data, 10);
        int c = sim.State.Countries.First(x => x.Alive).Id;
        int p = sim.ProvincesOf(c)[0];
        int majority = sim.State.Provinces[p].Pops.OrderByDescending(g => g.Size).First().Culture;
        foreach (var movement in new[] { "rural", "urban", "faction" })
        {
            var (leader, background) = sim.MovementLeader(c, movement, p);
            Assert.True(leader.Alive && sim.IsAdult(leader) && leader.House >= 0);
            Assert.Equal(majority, leader.Culture);
            Assert.False(string.IsNullOrEmpty(background));
        }
        Assert.InRange(sim.LeaderEmergenceChance(50, 100, 0.5), 0.2249, 0.2251);
        Assert.Equal(1, sim.LeaderEmergenceChance(1000, 100, 1));
    }

    [Fact]
    public void PersonalnessFollowsTheInstitutions()
    {
        var sim = Simulation.NewGame(w.Data, 11);
        foreach (var c in sim.State.Countries.Where(c => c.Alive))
        {
            var b = new Breakdown();
            double pi = sim.Personalness(c.Id, PersonalFunction.General, b);
            Assert.InRange(pi, sim.Data.Structures.PersonalnessMin, 1);
            double a = sim.InstitutionDepth(c.Id, Institution.Administration);
            double asm = sim.RealmStructureOf(c.Id).TaxConsent ? sim.InstitutionDepth(c.Id, Institution.Assembly) : 0;
            Assert.Equal(Math.Clamp((1 - Math.Max(asm, 0.5 * a)) * (1 - 0.5 * a), sim.Data.Structures.PersonalnessMin, 1), pi, 9);
        }
        // Household realms are the most personal, realms with assemblies the least.
        double Mean(string type) => sim.State.Countries.Where(c => c.Alive && sim.RealmOf(c.Id).Type == type).Select(c => sim.Personalness(c.Id)).DefaultIfEmpty(double.NaN).Average();
        Assert.True(Mean("household") > Mean("feudal"));
        Assert.True(Mean("feudal") > Mean("parliamentary"));
    }

    [Fact]
    public void WarOptionsAndConsentChangeNothing()
    {
        // Other systems (conquest prospects, the court's councillors) call the war-option scoring as a probe.
        var sim = Simulation.NewGame(w.Data, 6);
        Run(sim, 400);
        string before = SaveGame.StateHash(sim.State);
        foreach (var c in sim.State.Countries.Where(x => x.Alive).Take(60))
        {
            var options = sim.WarOptions(c.Id);
            foreach (var o in options.Take(3))
            {
                var b = new Breakdown();
                if (o.Refusal == null) sim.WarOptionOn(c.Id, o.Target, o.Aim, o.Provinces, sim.WarAppetite(c.Id), sim.WarRatioFactor(c.Id), sim.Strength(c.Id), b);
                sim.WhoMustAgree(c.Id, ConsentAct.War, o.Target);
            }
            sim.WhoMustAgree(c.Id, ConsentAct.Loan);
        }
        Assert.Equal(before, SaveGame.StateHash(sim.State));
    }

    [Fact]
    public void SameSeedSameStructuresAndSaveLoadContinuesIdentically()
    {
        var a = Simulation.NewGame(w.Data, 12);
        var b = Simulation.NewGame(w.Data, 12);
        Run(a, 2 * 365 + 40);
        Run(b, 2 * 365 + 40);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Assert.Contains(a.State.Structures.Countries, x => x.Known && x.Elite + x.Fiscal + x.Land > 0);
        var json = SaveGame.Serialize(a);
        var c = SaveGame.Load(w.Data, json, out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(c.State));
        foreach (var country in a.State.Countries.Where(x => x.Alive))
        {
            Assert.Equal(a.WarAppetite(country.Id), c.WarAppetite(country.Id), 12);
            Assert.Equal(a.Personalness(country.Id), c.Personalness(country.Id), 12);
            Assert.Equal(a.CountryMod(country.Id, ModKeys.TaxEfficiency), c.CountryMod(country.Id, ModKeys.TaxEfficiency), 12);
        }
        Run(a, 400);
        Run(c, 400);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(c.State));
    }

    /// <summary>
    /// A save from before the structures (format 11 on main): its countries still carry <c>Aggressiveness</c> and
    /// <c>Builder</c> and it has no <c>Structures</c>. It loads; the temperaments are ignored and the structures start
    /// from the loaded state as a new game starts them, and the game runs on with its invariants clean.
    /// </summary>
    [Fact]
    public void ASaveFromBeforeTheStructuresLoadsAndRunsOn()
    {
        var a = Simulation.NewGame(w.Data, 2);
        Run(a, 200);
        var node = System.Text.Json.Nodes.JsonNode.Parse(SaveGame.Serialize(a))!;
        var state = node["State"]!.AsObject();
        Assert.True(state.Remove("Structures"));
        foreach (var c in state["Countries"]!.AsArray()) { c!["Aggressiveness"] = 1.3; c["Builder"] = 0.7; }
        var old = SaveGame.Load(w.Data, node.ToJsonString(), out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(old.State.Countries.Count, old.State.Structures.Countries.Count);
        Assert.Equal(old.State.Provinces.Length, old.State.Structures.Land.Length);
        Assert.Contains(old.State.Countries, c => c.Alive && old.Pressure(c.Id, PressureKind.Elite) > 0);
        Assert.DoesNotContain("Aggressiveness", SaveGame.Serialize(old));
        Run(old, 400);
        Assert.Empty(old.CheckInvariants());
        // A save of this version holds its structures and resumes exactly.
        var b = SaveGame.Load(w.Data, SaveGame.Serialize(a), out _);
        Run(a, 100);
        Run(b, 100);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
    }
}
