using System.Text.Json;
using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>Armies by source: households at the start, lords' backing and contingents, their terms and objectives, companies.</summary>
[Collection("world")]
public class ArmiesTests
{
    readonly WorldFixture w;

    public ArmiesTests(WorldFixture fixture) { w = fixture; }

    Simulation NewSim(ulong seed = 1) => Simulation.NewGame(w.Data, seed);

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    /// <summary>A realm with lords and a neighbour it may declare war on, as the player (so the AI leaves it be).</summary>
    static (int Attacker, int Target) PlayerWithLords(Simulation sim, int minLords = 3)
    {
        foreach (var c in sim.State.Countries.Where(c => c.Alive).OrderByDescending(c => sim.LordsOf(c.Id).Count).ThenBy(c => c.Id))
        {
            if (sim.LordsOf(c.Id).Count < minLords) continue;
            foreach (int n in sim.Neighbours(c.Id).OrderBy(x => x))
                if (sim.CannotDeclareWar(c.Id, n) == null && sim.ProvincesOf(n).Count >= 2)
                {
                    sim.State.PlayerCountry = c.Id;
                    return (c.Id, n);
                }
        }
        throw new InvalidOperationException("no realm with lords and a neighbour");
    }

    [Fact]
    public void RealmsStartWithTheirHouseholdAndTheWorldWithFreeCompanies()
    {
        var sim = NewSim();
        Assert.All(sim.State.Armies, a => Assert.Equal(ArmySource.Household, a.Source));
        foreach (var c in sim.State.Countries.Where(c => c.Alive))
            Assert.True(sim.ArmiesOf(c.Id).Count() <= 1);
        Assert.NotEmpty(sim.State.Musters.Companies);
        Assert.All(sim.State.Musters.Companies, co => Assert.True(co.Employer < 0 && co.Men > 0 && sim.Ch(co.Captain) is { Alive: true }));
        // The crown pays its household at household wages.
        var a = sim.State.Armies[0];
        Assert.Equal(a.Men * sim.SourceRate(Compositions.Household) / 1000, sim.ArmyPay(a), 6);
    }

    [Fact]
    public void AHouseholdIsKeptAtItsEstablishmentAndReformedWhenLost()
    {
        var sim = NewSim();
        var c = sim.State.Countries.Where(x => x.Alive && !sim.AtWarAny(x.Id) && sim.HouseholdOf(x.Id) != null)
            .OrderByDescending(x => sim.HouseholdOf(x.Id)!.Establishment).ThenBy(x => x.Id).First();
        var h = sim.HouseholdOf(c.Id)!;
        Assert.Equal(h.Men, h.Establishment);
        Assert.True(h.Establishment < sim.FullStrength(h) + 1 && h.Establishment <= h.Regiments * sim.D.RegimentSize);
        // Losses are made good by drafts up to the establishment, never beyond it.
        h.Men = Math.Max(sim.D.MinArmyMen + 1, h.Establishment / 2);
        Run(sim, 200);
        Assert.InRange(h.Men, h.Establishment * 0.99, h.Establishment + 0.01);
        // Refusals with reasons; dismissing it returns the men to the pool.
        Assert.NotNull(sim.CannotKeepHousehold(c.Id, (int)sim.D.MinArmyMen - 1));
        Assert.NotNull(sim.CannotKeepHousehold(c.Id, (int)h.Establishment));
        var copy = SaveGame.Load(w.Data, SaveGame.Serialize(sim), out _);
        double pool = c.Manpower;
        Assert.True(sim.Execute(new KeepHouseholdCmd(c.Id, 0)).Ok);
        Assert.Null(sim.HouseholdOf(c.Id));
        Assert.True(c.Manpower > pool);
        Assert.False(sim.MusterOf(c.Id).KeepsHousehold);
        // The AI re-forms a household it lost (here: destroyed) at its capital when its peace budget carries one.
        sim = copy;
        c = sim.C(c.Id);
        Assert.True(sim.MusterOf(c.Id).KeepsHousehold);
        sim.RemoveArmy(sim.HouseholdOf(c.Id)!);
        sim.State.PlayerCountry = -1;
        for (int m = 0; m < 3 && sim.HouseholdOf(c.Id) == null; m++) Run(sim, 31);
        if (!sim.AtWarAny(c.Id) && sim.AiHouseholdMen(c.Id) > 0 && !sim.InFinancialStraits(c.Id))
        {
            var again = sim.HouseholdOf(c.Id);
            Assert.NotNull(again);
            Assert.Equal(c.Capital, again!.Location);
            Assert.True(again.Establishment >= sim.D.MinArmyMen);
        }
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void StrengthIsWhatTheSourcesCanFieldNotTheReserve()
    {
        var sim = NewSim();
        var c = sim.State.Countries.Where(x => x.Alive).OrderByDescending(x => x.Manpower).First();
        double before = sim.FieldStrength(c.Id);
        // More men in reserve that no budget can pay do not make a realm stronger.
        c.Treasury = 0;
        c.Finance.DefaultMemory = 20;
        double poor = sim.FieldStrength(c.Id);
        c.Manpower *= 10;
        Assert.Equal(poor, sim.FieldStrength(c.Id), 6);
        Assert.True(poor <= before);
    }

    [Fact]
    public void WithArmiesBySourceOffTheStateHasNoMustersAndTheCommandsRefuse()
    {
        var off = GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"armies_enabled\": false }"));
        Assert.Equal(1000, off.Defines.RegimentSize); // the military defines of 00_defines.json, not 05_armies.json's
        Assert.Equal(100, w.Data.Defines.RegimentSize);
        var sim = Simulation.NewGame(off, 22);
        Assert.False(sim.ArmiesOn);
        Run(sim, 400);
        Assert.Null(sim.State.Musters);
        string json = SaveGame.Serialize(sim);
        Assert.DoesNotContain("\"Musters\"", json);
        Assert.DoesNotContain("\"PayRate\"", json);
        Assert.All(sim.State.Armies, a => Assert.Equal(ArmySource.Crown, a.Source));
        int c = sim.State.Countries.First(x => x.Alive).Id;
        Assert.False(sim.Execute(new SetMusterPayCmd(c, true)).Ok);
        Assert.Empty(sim.CheckInvariants());
        Assert.Null(sim.State.Musters);
    }

    [Fact]
    public void ArrayedPayAgreesWithFinanceRegimentUpkeep()
    {
        var sim = NewSim();
        double arrayed = sim.SourceRate(Compositions.Arrayed);
        double finance = sim.D.RegimentUpkeep * 1000 / sim.D.RegimentSize;
        Assert.InRange(arrayed / finance, 0.85, 1.15);
        // Indentured men (household, company) cost about four times arrayed foot (research: £1,100 against £300 a month).
        Assert.InRange(sim.SourceRate(Compositions.Household) / arrayed, 2.5, 5);
    }

    [Fact]
    public void LordsScoreAWarWithNamedReasonsAndTheirTurnoutFollows()
    {
        var sim = NewSim();
        var (c, t) = PlayerWithLords(sim);
        var (aim, provinces) = sim.SuggestAim(c, t);
        var view = sim.ProposedView(c, t, aim, provinces);
        var answers = sim.Answers(view, explain: true);
        Assert.Equal(sim.LordsOf(c).Count, answers.Count);
        foreach (var a in answers)
        {
            Assert.NotNull(a.Why);
            Assert.NotEmpty(a.Why!.Lines);
            Assert.InRange(a.Turnout, 0, 1);
            Assert.True(a.Men <= a.Owed + 1e-9);
            if (a.Backing <= sim.Data.Armies.BackingRefuse) Assert.True(a.Refuses);
        }
        // Paying wages raises every lord's backing by the same named reason.
        var paid = sim.ProposedView(c, t, aim, provinces, paid: true);
        var unpaid = sim.ProposedView(c, t, aim, provinces, paid: false);
        var l = sim.State.Realm.Lords[sim.LordsOf(c)[0]];
        Assert.True(sim.WarBacking(l, paid) > sim.WarBacking(l, unpaid));
    }

    [Fact]
    public void TheRulersPersonDoesNotDecideTurnoutExceptThroughLoyalty()
    {
        var sim = NewSim();
        var (c, t) = PlayerWithLords(sim);
        var (aim, provinces) = sim.SuggestAim(c, t);
        var view = sim.ProposedView(c, t, aim, provinces);
        var ruler = sim.RulerOf(c)!;
        // A lordship the ruler heads himself (an apanage of his house) weighs the war by his own person: leave it out.
        var lords = sim.LordsOf(c).Where(id => sim.LordHead(sim.State.Realm.Lords[id])?.Id != ruler.Id).ToList();
        var before = lords.Select(id => sim.WarBacking(sim.State.Realm.Lords[id], view)).ToList();
        ruler.Traits.Clear();
        ruler.Traits.Add("bold");
        ruler.Traits.Add("ambitious");
        var after = lords.Select(id => sim.WarBacking(sim.State.Realm.Lords[id], view)).ToList();
        Assert.Equal(before, after);
    }

    [Fact]
    public void ADeclaredWarRaisesContingentsThatServeTheirTermAndGoHome()
    {
        var sim = NewSim();
        var (c, t) = PlayerWithLords(sim);
        sim.Execute(new SetMusterPayCmd(c, false));
        Assert.True(sim.Execute(new DeclareWarCmd(c, t)).Ok);
        Run(sim, 1);
        var mine = sim.ContingentsOf(c).ToList();
        Assert.True(sim.State.Musters.Stats.Summons > 0);
        if (mine.Count == 0) return; // every lord refused: allowed, but the counters say so
        Run(sim, 45);
        var k = sim.ContingentsOf(c).FirstOrDefault(x => x.ArmyId >= 0 && x.Stance != ContingentStance.GoingHome);
        if (k != null)
        {
            var a = sim.FindArmy(k.ArmyId)!;
            Assert.Equal(ArmySource.Lord, a.Source);
            Assert.Equal(k.Lord, a.SourceId);
            Assert.Equal(0, sim.ArmyPay(a)); // unpaid customary service
            var move = sim.Execute(new MoveArmyCmd(c, a.Id, sim.State.Countries[c].Capital));
            Assert.False(move.Ok);
            Assert.Contains("objective", move.Text);
            Assert.False(sim.Execute(new AssignCommanderCmd(c, a.Id, sim.State.Countries[c].Ruler)).Ok);
            Assert.False(sim.Execute(new SplitArmyCmd(c, a.Id, 1)).Ok);
        }
        // The customary term is forty days: within a hundred days of the summons everyone unpaid is home.
        Run(sim, 120 - 46);
        foreach (var x in sim.ContingentsOf(c).Where(x => !x.Paid && !x.Rising))
            Assert.True(x.Stance == ContingentStance.GoingHome || x.ArmyId < 0, $"contingent {x.Id} still serving after {sim.State.Day - x.Mustered} days");
        Run(sim, 60);
        foreach (int id in sim.LordsOf(c))
            if (sim.ContingentOfLord(id) == null) Assert.Equal(0, sim.LordServiceOf(id).LevyOut, 6);
    }

    static string Json(IEnumerable<Command> cmds) => string.Join("\n", cmds.Select(c => c.GetType().Name + JsonSerializer.Serialize(c, c.GetType())));

    /// <summary>Declares an unpaid war as the player and runs until a contingent's term-ending question is in the business.</summary>
    static (int Country, BusinessItem? Item) TermQuestion(Simulation sim)
    {
        var (c, t) = PlayerWithLords(sim);
        sim.Execute(new SetMusterPayCmd(c, false));
        Assert.True(sim.Execute(new DeclareWarCmd(c, t)).Ok);
        for (int d = 0; d < 90; d++)
        {
            sim.Tick();
            var it = sim.OpenBusiness(c).FirstOrDefault(i => i.Kind == MusterBusinessKind.TermEnding);
            if (it != null) return (c, it);
        }
        return (c, null);
    }

    [Fact]
    public void AContingentsTermEndingIsBusinessAnsweredAsPreviewed()
    {
        var sim = NewSim();
        var (c, it) = TermQuestion(sim);
        Assert.NotNull(it);
        var kind = sim.KindOf(it!);
        var k = sim.ContingentById(MusterBusinessKind.Of(sim, it!)!.Subject)!;
        Assert.NotEmpty(sim.BusinessReasons(it!).Lines);
        var preview = sim.PreviewBusiness(it!, kind.Yes);
        Assert.Null(preview.Blocked);
        Assert.True(sim.Execute(new AnswerBusinessCmd(c, it!.Id, kind.Yes)).Ok);
        Assert.Equal(Json(preview.Commands.Select(p => p.Command)), Json(sim.LastBusinessCommands));
        Assert.Equal(BusinessStatus.Answered, it.Status);
        Assert.True(k.Retain);
        Assert.DoesNotContain(sim.MusterRequests(c), r => r.Subject == k.Id && r.Kind == MusterRequestKind.TermEnding);
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void AnUnansweredTermEndsAndTheMenGoHome()
    {
        var sim = NewSim();
        var (c, it) = TermQuestion(sim);
        Assert.NotNull(it);
        var k = sim.ContingentById(MusterBusinessKind.Of(sim, it!)!.Subject)!;
        Run(sim, Math.Max(1, k.ServiceEnds - sim.State.Day + 1));
        Assert.NotEqual(BusinessStatus.Open, it!.Status);
        Assert.False(k.Retain);
        Assert.True(k.Stance == ContingentStance.GoingHome || k.ArmyId < 0 || sim.ContingentById(k.Id) == null);
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void AiTermsThroughTheQueueEqualTheDirectPath()
    {
        // Seed 23: seed 22 had no term ending once disease sailed links reshuffled the small world (the guard stays).
        var direct = NewSim(23);
        var routed = NewSim(23);
        routed.Business.RouteAi.Add(MusterBusinessKind.TermEnding);
        for (int d = 0; d < 3 * 365; d++)
        {
            direct.Tick();
            routed.Tick();
        }
        Assert.Contains(routed.State.Business!.Closed, i => i.Kind == MusterBusinessKind.TermEnding && i.By == AnsweredBy.Ai);
        Assert.DoesNotContain(routed.State.Business.Open, i => i.Kind == MusterBusinessKind.TermEnding);
        Assert.Empty(routed.CheckInvariants());

        static string Normal(Simulation s)
        {
            var st = s.State;
            var (business, chronicle, requests) = (st.Business, st.Chronicle, st.Musters!.NextRequestId);
            st.Business = null;
            st.Chronicle = new Chronicle();
            st.Musters!.NextRequestId = 0;
            try { return SaveGame.StateHash(st); }
            finally { st.Business = business; st.Chronicle = chronicle; st.Musters!.NextRequestId = requests; }
        }
        Assert.Equal(Normal(direct), Normal(routed));
    }

    /// <summary>The forces that would serve (for war councils and the prospect log) are read without changing the state.</summary>
    [Fact]
    public void ForcesThatWouldServeAreReadWithoutChangingTheState()
    {
        var sim = NewSim();
        var (c, t) = PlayerWithLords(sim);
        sim.State.Version = 7;
        string before = SaveGame.StateHash(sim.State);
        var f = sim.ForcesFor(c, t);
        Assert.Equal(before, SaveGame.StateHash(sim.State));
        Assert.Equal(sim.LordsOf(c).Count, f.Lords.Count);
        Assert.Equal(f.Lords.Where(x => !x.Refuses && !x.Scutage && !x.Serving && !x.SeatLost && x.Men >= sim.Data.Armies.ContingentMinMen).Sum(x => x.Men), f.LordsMen, 6);
        Assert.True(f.TermDays > 0 && f.MonthlyCost >= 0 && f.ArrayMore >= 0);
        // Paired: offering wages changes the lords' answers and the term, nothing else in the realm.
        sim.Execute(new SetMusterPayCmd(c, !f.Paid));
        var g = sim.ForcesFor(c, t);
        Assert.NotEqual(f.Paid, g.Paid);
        Assert.NotEqual(f.TermDays, g.TermDays);
        Assert.Equal(f.Household, g.Household);
    }

    [Fact]
    public void ACrownCanKeepAContingentForPayAndThenItCosts()
    {
        var sim = NewSim();
        var (c, t) = PlayerWithLords(sim);
        sim.State.Countries[c].Treasury += 5000;
        Assert.True(sim.Execute(new DeclareWarCmd(c, t)).Ok);
        Run(sim, 30);
        var k = sim.ContingentsOf(c).FirstOrDefault(x => x.ArmyId >= 0);
        if (k == null) return;
        var a = sim.FindArmy(k.ArmyId)!;
        Assert.True(sim.Execute(new RetainContingentCmd(c, a.Id)).Ok);
        Run(sim, Math.Max(1, k.ServiceEnds - sim.State.Day + 1));
        k = sim.ContingentById(k.Id);
        if (k == null || sim.FindArmy(k.ArmyId) is not { } kept) return; // destroyed in the field meanwhile
        Assert.True(k.Paid);
        Assert.NotEqual(ContingentStance.GoingHome, k.Stance);
        Assert.True(sim.ArmyPay(kept) > 0);
    }

    [Fact]
    public void ObjectivesAreWeighedAndArmiesOfDifferentSourcesDoNotMerge()
    {
        var sim = NewSim();
        var (c, t) = PlayerWithLords(sim);
        sim.State.Countries[c].Treasury += 5000;
        Assert.True(sim.Execute(new DeclareWarCmd(c, t)).Ok);
        Run(sim, 30);
        var k = sim.ContingentsOf(c).FirstOrDefault(x => x.ArmyId >= 0 && x.Stance != ContingentStance.GoingHome);
        if (k == null) return;
        var a = sim.FindArmy(k.ArmyId)!;
        int target = sim.ProvincesOf(t).OrderBy(p => p).First();
        var res = sim.Execute(new SetObjectiveCmd(c, a.Id, ObjectiveKind.Besiege, target, Incentive.Pay));
        Assert.True(res.Ok, res.Text);
        Assert.Equal(ObjectiveKind.Besiege, k.Objective);
        Assert.True(k.Paid); // pay offered as an incentive puts them on wages
        Assert.False(sim.Execute(new SetObjectiveCmd(c, a.Id, ObjectiveKind.Besiege, sim.State.Countries[c].Capital)).Ok);
        // A crown army standing with the contingent cannot merge with it.
        var crown = sim.CreateArmy(c, a.Location, 1, 1.0);
        var merge = sim.Execute(new MergeArmiesCmd(c, crown.Id, a.Id));
        Assert.False(merge.Ok);
        Assert.Contains("do not merge", merge.Text);
    }

    [Fact]
    public void CrownRecruitsOnlyOnItsDomain()
    {
        var sim = NewSim();
        var l = sim.State.Realm.Lords.First(x => x.Alive);
        int c = l.Realm;
        sim.State.Countries[c].Treasury += 100;
        sim.State.Countries[c].Manpower = 1000;
        var why = sim.CannotRecruit(c, l.Seat, 1);
        Assert.NotNull(why);
        Assert.Contains("held by", why);
        Assert.Null(sim.CannotRecruit(c, sim.State.Countries[c].Capital, 1));
    }

    [Fact]
    public void CompaniesAreHiredPaidAndReleased()
    {
        var sim = NewSim();
        var (c, t) = PlayerWithLords(sim, 0);
        var co = sim.State.Musters.Companies[0];
        // Bring the company to our border so it is within reach.
        co.Location = sim.State.Countries[c].Capital;
        sim.State.Countries[c].Treasury += 1000;
        var hire = sim.Execute(new HireCompanyCmd(c, co.Id));
        Assert.True(hire.Ok, hire.Text);
        Assert.Equal(c, co.Employer);
        var a = sim.FindArmy(co.ArmyId)!;
        Assert.Equal(ArmySource.Company, a.Source);
        Assert.Equal(co.Captain, a.Commander);
        Assert.True(sim.ArmyPay(a) > 0);
        Assert.False(sim.Execute(new HireCompanyCmd(c, co.Id)).Ok);
        Assert.False(sim.Execute(new SplitArmyCmd(c, a.Id, 1)).Ok);
        Run(sim, 40);
        Assert.Equal(c, co.Employer);
        Assert.True(sim.Execute(new ReleaseCompanyCmd(c, co.Id)).Ok);
        Assert.Equal(-1, co.Employer);
        Assert.Null(sim.FindArmy(a.Id));
        Assert.True(co.Location >= 0);
    }

    [Fact]
    public void SavedAndLoadedGamesContinueTheSame()
    {
        var sim = NewSim(3);
        Run(sim, 500);
        var json = SaveGame.Serialize(sim);
        var b = SaveGame.Load(w.Data, json, out _);
        Run(sim, 200);
        Run(b, 200);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(b.State));
    }
}
