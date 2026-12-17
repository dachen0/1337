using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>Assemblies and consent to taxation (docs/design/assemblies.md): stances, sessions, petitions, grants, depth, levies.</summary>
[Collection("world")]
public class AssembliesTests
{
    readonly WorldFixture w;

    public AssembliesTests(WorldFixture fixture) { w = fixture; }

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    /// <summary>
    /// A game whose largest realm (by lords) is of the given realm type and played by the "player", so that only the
    /// test asks its assembly; run until the lords have reckoned their incomes.
    /// </summary>
    (Simulation Sim, int C) Realm(string type, ulong seed = 1, int days = 200, GameData? data = null)
    {
        var sim = Simulation.NewGame(data ?? w.Data, seed);
        int c = sim.State.Countries.Where(x => x.Alive).OrderByDescending(x => sim.LordsOf(x.Id).Count).ThenBy(x => x.Id).First().Id;
        sim.RealmOf(c).Type = type;
        sim.State.PlayerCountry = c;
        Days(sim, days);
        Assert.True(sim.State.Countries[c].Alive);
        return (sim, c);
    }

    /// <summary>Some neighbour attacks the country (the first that can).</summary>
    static int Attack(Simulation sim, int c)
    {
        var near = new SortedSet<int>();
        foreach (int p in sim.ProvincesOf(c))
            foreach (int n in sim.Map.Provinces[p].Neighbors)
                if (sim.State.Provinces[n].Owner is var o and >= 0 && o != c) near.Add(o);
        foreach (int e in near.Concat(sim.State.Countries.Where(x => x.Alive && x.Id != c).Select(x => x.Id)))
            if (sim.AtWar(e, c) || sim.Execute(new DeclareWarCmd(e, c)).Ok) return e;
        throw new InvalidOperationException("nobody can attack");
    }

    /// <summary>Runs the game until the assembly's open session is over (the player answers nothing: petitions lapse).</summary>
    static AssemblySession Sit(Simulation sim, int c, bool grantPetitions)
    {
        var a = sim.AssemblyOf(c)!;
        int id = a.Session;
        Assert.True(id >= 0);
        for (int i = 0; i < 200 && sim.FindSession(id)!.Status is SessionStatus.Summoned or SessionStatus.Sitting; i++) sim.Tick();
        var s = sim.FindSession(id)!;
        if (s.Status == SessionStatus.Answered)
            Assert.True(sim.Execute(new AnswerAllPetitionsCmd(c, grantPetitions)).Ok);
        Assert.Equal(SessionStatus.Closed, s.Status);
        return s;
    }

    // ------------------------------------------------------------------ off

    [Fact]
    public void HashUnchangedWithAssembliesOff()
    {
        // Golden hashes of the test world (seed 3) with assemblies, the climate over time and wages off: the same values as
        // realism's own HashUnchangedWithClimateOff (realism a3c4e79, after the map identity fix), so the code with
        // assemblies off leaves realism's state untouched.
        // Know-how (on by default, agent/technique) is switched off too: that code had none, and off it leaves the state untouched.
        // Retaken once for the structures (agent/structures: no temperaments; pressures and institutions in the state; no switch).
        var sim = Simulation.NewGame(GameData.Load(PersonsTests.WithPersons(WorldFixture.WithFile(WorldFixture.WithDefines(w.Source,
            "{ \"climate_enabled\": false, \"wages_enabled\": false, " + WorldFixture.LaterOff + " }"), "common/assemblies/99_test_off.json", WorldFixture.AssembliesOff), PersonsTests.Off)), 3); // persons off too
        Assert.False(sim.AssembliesOn);
        Assert.Null(sim.State.Assemblies);
        sim.State.Version = 7; // pinned, so that a later format bump alone does not change the hashes
        Assert.Equal("C2B2BDCFB6DF6A85", SaveGame.StateHash(sim.State));
        Days(sim, 400);
        Assert.Equal("AB89AE25D372B010", SaveGame.StateHash(sim.State));
        Assert.Null(sim.State.Assemblies);
        Assert.DoesNotContain("\"Assemblies\"", SaveGame.Serialize(sim));
        int c = sim.State.Countries.First(x => x.Alive).Id;
        Assert.NotNull(sim.CannotSummon(new SummonAssemblyCmd(c, 1)));
        Assert.False(sim.Execute(new LevyWithoutConsentCmd(c, 1)).Ok);
        Assert.Equal(0, sim.GrantIncome(c));
    }

    [Fact]
    public void RealmTypesHaveTheirAssemblies()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        Assert.NotNull(sim.State.Assemblies);
        foreach (var c in sim.State.Countries.Where(x => x.Alive))
        {
            var a = sim.AssemblyOf(c.Id);
            string kind = sim.RealmType(c.Id).Assembly;
            if (kind.Length == 0) Assert.Null(a);
            else
            {
                Assert.NotNull(a);
                Assert.Equal(kind, a!.Kind);
                Assert.Equal(sim.Data.Assemblies.Kinds.All[sim.Data.Assemblies.Kinds.IndexOf(kind)].Depth, a.Depth);
                Assert.True(a.Quota > 0);
            }
        }
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ stances

    [Fact]
    public void StanceLinesSumToThePoints()
    {
        var (sim, c) = Realm("feudal");
        Attack(sim, c);
        var a = sim.AssemblyOf(c)!;
        var ask = new Ask { Subsidies = 3, Tenths = 1, Form = "poll", Concessions = { "sound_money" } };
        var members = sim.EstateMembers(c);
        Assert.Contains(members, m => m.Estate == Estate.Lords);
        Assert.Contains(members, m => m.Estate == Estate.Towns);
        foreach (var m in members)
            foreach (bool tenth in new[] { false, true })
            {
                var b = new Breakdown();
                double v = sim.EstateStance(a, m, ask, tenth, b);
                Assert.Equal(v, b.Lines.Sum(l => l.Value), 9);
                Assert.Contains(b.Lines, l => l.Label.Contains("attacked") || l.Label.Contains("invaded"));
            }
        // The forecast's estates answer by the same scores.
        var f = sim.ForecastAsk(c, ask)!;
        Assert.Equal(AskPurpose.Defence, f.Purpose);
        foreach (var e in f.Estates)
        {
            var ms = f.Members.Where(m => m.Estate == e.Estate).ToList();
            double share = ms.Sum(m => m.Weight / (1 + Math.Exp(-sim.EstateStance(a, m, ask, e.Vote <= 0, null) / sim.Data.Assemblies.Rules.StanceScale))) / ms.Sum(m => m.Weight);
            Assert.Equal(share, e.Share, 9);
        }
    }

    [Fact]
    public void DefensiveWarWithNoRecentGrantGrantsAtLeastFourFifths()
    {
        foreach (var type in new[] { "parliamentary", "feudal" })
        {
            var (sim, c) = Realm(type);
            var a = sim.AssemblyOf(c)!;
            Attack(sim, c);
            a.Grievances.Clear(); // no grievances: the war and the burden alone
            var f = sim.ForecastAsk(c, new Ask { Subsidies = 2 })!;
            Assert.Equal(AskPurpose.Defence, f.Purpose);
            Assert.True(f.Share >= 0.8, $"{type}: granted {f.Share:F2}");
        }
    }

    [Fact]
    public void LostWarAfterTwoGrantsGrantsAtMostHalf()
    {
        var (sim, c) = Realm("parliamentary");
        int e = Attack(sim, c);
        for (int i = 0; i < 2; i++)
        {
            Assert.True(sim.Execute(new SummonAssemblyCmd(c, 2)).Ok);
            var s = Sit(sim, c, grantPetitions: false);
            Assert.True(s.Grant >= 0, $"grant {i + 1} refused (share {s.Share:F2})");
        }
        // The war goes badly: provinces lost to the enemy since the grants.
        var lost = sim.ProvincesOf(c).Where(p => p != sim.State.Countries[c].Capital).Take(3).ToList();
        foreach (int p in lost) sim.TransferProvince(p, e);
        Days(sim, 31);
        var f = sim.ForecastAsk(c, new Ask { Subsidies = 2 })!;
        Assert.True(f.Share <= 0.5, $"granted {f.Share:F2}");
        var lords = f.Estates.First(x => x.Estate == Estate.Lords);
        Assert.Contains(lords.Reasons, r => r.Label.StartsWith("The last grant was wasted") || r.Label.StartsWith("Grant upon grant"));
    }

    [Fact]
    public void ConcessionMovesOnlyMembersItAnswers()
    {
        var (sim, c) = Realm("feudal");
        Attack(sim, c);
        var a = sim.AssemblyOf(c)!;
        a.Grievances.Clear();
        a.Grievances.Add(new AssemblyGrievance { Kind = "bad_coin", Size = 2, Day = sim.State.Day, Since = sim.State.Day, Detail = "test" });
        var members = sim.EstateMembers(c);
        var plain = new Ask { Subsidies = 2 };
        var offered = new Ask { Subsidies = 2, Concessions = { "sound_money" } };
        var answers = sim.Data.Assemblies.Concessions.All[sim.Data.Assemblies.Concessions.IndexOf("sound_money")];
        foreach (var m in members)
        {
            double d = sim.EstateStance(a, m, offered, false, null) - sim.EstateStance(a, m, plain, false, null);
            bool touched = answers.EstateMask[(int)m.Estate] || sim.Data.Assemblies.Grievances.All[sim.Data.Assemblies.Grievances.IndexOf("bad_coin")].EstateMask[(int)m.Estate];
            if (touched) Assert.True(d > 0, $"{m.Name}: {d}");
            else Assert.Equal(0, d, 9);
        }
        // The burghers, touched by bad coin, would ask for sound money: a petition with a gain.
        var f = sim.ForecastAsk(c, plain)!;
        Assert.Contains(f.Petitions, p => p.Concession == "sound_money" && p.Gain > 0);
    }

    // ------------------------------------------------------------------ sessions, petitions, grants

    [Fact]
    public void SessionOpensAfterNoticeAndGrantIsCollectedFromNamedClasses()
    {
        var (sim, c) = Realm("parliamentary");
        Attack(sim, c);
        var a = sim.AssemblyOf(c)!;
        var cmd = new SummonAssemblyCmd(c, 2, 1, "movables");
        Assert.Null(sim.CannotSummon(cmd));
        double before = sim.State.Countries[c].LastIncome;
        Assert.True(sim.Execute(cmd).Ok);
        var s = sim.FindSession(a.Session)!;
        Assert.True(s.Opens - s.Summoned >= sim.Data.Assemblies.Kinds.All[sim.Data.Assemblies.Kinds.IndexOf("parliament")].NoticeDays);
        Assert.Equal("The Parliament is already summoned", sim.CannotSummon(cmd));
        Sit(sim, c, grantPetitions: true);
        Assert.True(s.Grant >= 0);
        Assert.True(s.Votes.Count > 0 && s.Estates.Count > 0);
        var g = sim.FindGrant(s.Grant)!;
        Assert.True(g.Consent);
        Assert.Equal(Collector.Estates, g.Collector);
        int peasants = sim.Data.PopClasses.IndexOf("peasants"), burghers = sim.Data.PopClasses.IndexOf("burghers"), clergy = sim.Data.PopClasses.IndexOf("clergy");
        Assert.True(g.Burden[peasants] > 0 && g.Burden[burghers] > g.Burden[peasants]);
        Assert.Equal(0, g.Burden[clergy]); // the clergy pay their own tenth
        Days(sim, 62);
        Assert.True(g.MonthsDone >= 1 && g.Collected > 0 && g.Collected <= g.Paid);
        Assert.True(sim.GrantIncome(c) > 0);
        var b = new Breakdown();
        sim.CountryIncome(c, b);
        Assert.Contains(b.Lines, l => l.Label.Contains("granted by the Parliament"));
        // Felt where it is collected: the burghers of a province of the realm.
        int p = sim.ProvincesOf(c).First(x => sim.State.Provinces[x].Controller == c);
        Assert.True(sim.TaxBurden(p, burghers) > 0);
        Assert.True(sim.ClassTaxBurden(c, burghers) > 0);
        // Paid out of what the classes keep in the wages division: the grant lowers their welfare ratio there.
        Assert.True(sim.WagesOn);
        var d = sim.Division(p);
        Assert.True(d.Grant > 0);
        double paid = sim.GrantTakenFrom(p, burghers, d.Made[burghers], d.Size[burghers]);
        Assert.True(paid > 0);
        Assert.Equal(d.Output, d.Labour + d.Holder + d.Crown + d.Tithe, 6);
        double withGrant = sim.WelfareRatio(p, burghers), peasantsWith = sim.WelfareRatio(p, peasants);
        foreach (var x in sim.State.Assemblies!.Grants) x.Ended = true;
        var free = sim.Division(p);
        Assert.Equal(0, free.Grant);
        Assert.True(free.Welfare[burghers] > withGrant && free.Welfare[peasants] > peasantsWith);
        Assert.Equal(free.Kept[burghers] - paid, d.Kept[burghers], 6);
        foreach (var x in sim.State.Assemblies!.Grants) x.Ended = false;
        Assert.Equal(sim.LastGrantDay(c), sim.AssemblyOf(c)!.LastGrant);
        Assert.Empty(sim.CheckInvariants());
        _ = before;
    }

    [Fact]
    public void RefusedPetitionsBecomeGrievancesAndCommandsSayWhy()
    {
        var (sim, c) = Realm("feudal");
        Attack(sim, c);
        var a = sim.AssemblyOf(c)!;
        a.Grievances.Add(new AssemblyGrievance { Kind = "bad_coin", Size = 3, Day = sim.State.Day, Since = sim.State.Day, Detail = "test" });
        Assert.True(sim.Execute(new SummonAssemblyCmd(c, 4)).Ok);
        int id = a.Session;
        for (int i = 0; i < 200 && sim.FindSession(id)!.Status != SessionStatus.Answered; i++) sim.Tick();
        var s = sim.FindSession(id)!;
        Assert.Equal(SessionStatus.Answered, s.Status);
        var p = sim.PetitionsOf(s).First(x => x.Concession == "sound_money");
        Assert.Equal("No such petition", sim.CannotAnswerPetition(new AnswerPetitionCmd(c, 999999, true)));
        Assert.True(sim.Execute(new AnswerPetitionCmd(c, p.Id, false)).Ok);
        Assert.Equal("The petition has been answered", sim.CannotAnswerPetition(new AnswerPetitionCmd(c, p.Id, true)));
        Assert.Contains(a.Grievances, g => g.Kind == "refused_petition");
        if (s.Status == SessionStatus.Answered) Assert.True(sim.Execute(new CloseSessionCmd(c)).Ok);
        Assert.Equal(SessionStatus.Closed, s.Status);
        Assert.Equal(-1, a.Session);
        Assert.Contains("Ask for something", sim.CannotSummon(new SummonAssemblyCmd(c, 0)));
        Assert.Contains("Unknown form", sim.CannotSummon(new SummonAssemblyCmd(c, 1, 0, "tithe")));
        Assert.Contains("At most", sim.CannotSummon(new SummonAssemblyCmd(c, 99)));
    }

    [Fact]
    public void BrokenPromiseCostsEveryLordAndBecomesAGrievance()
    {
        var (sim, c) = Realm("feudal");
        Attack(sim, c);
        var a = sim.AssemblyOf(c)!;
        Assert.True(sim.Execute(new SummonAssemblyCmd(c, 2, 0, "movables", false, new[] { "no_new_tax" })).Ok);
        Sit(sim, c, grantPetitions: false);
        Assert.Contains(a.Promises, p => p.Kind == "no_new_tax");
        Assert.Contains("No new tax for a year", sim.PromisesBrokenBy(c, "summon"));
        // Summoning again within the year breaks it.
        Assert.True(sim.Execute(new SummonAssemblyCmd(c, 1)).Ok);
        Assert.DoesNotContain(a.Promises, p => p.Kind == "no_new_tax");
        Assert.Contains(a.Grievances, g => g.Kind == "broken_promise");
        foreach (int id in sim.LordsOf(c))
            Assert.Contains(sim.State.Realm.Lords[id].Memories, m => m.Reason == "The king broke his word");
        Assert.Equal(1, a.Broken);
    }

    [Fact]
    public void LevyWithoutConsentYieldsHalfAndCostsMoreWhereTheAssemblyIsDeep()
    {
        var (sim, c) = Realm("parliamentary");
        Attack(sim, c);
        var a = sim.AssemblyOf(c)!;
        a.Depth = 0.6;
        var (deep, _, _) = sim.LevyPrice(c);
        a.Depth = 0.1;
        var (shallow, _, yield) = sim.LevyPrice(c);
        Assert.True(deep < shallow && shallow < 0);
        Assert.Equal(0.5, yield);
        a.Depth = 0.6;
        Assert.True(sim.Execute(new LevyWithoutConsentCmd(c, 2)).Ok);
        Assert.NotNull(sim.CannotLevy(new LevyWithoutConsentCmd(c, 1)));
        Assert.True(sim.TaxedWithoutConsentNow(c));
        foreach (int id in sim.LordsOf(c))
            Assert.Contains(sim.State.Realm.Lords[id].Memories, m => m.Reason == "Taxed without consent" && Math.Abs(m.Value - deep) < 1e-9);
        Assert.Contains(a.Grievances, g => g.Kind == "taxed_without_consent");
        Assert.Contains(a.Uses, u => u.Weight < 0);
        // Lenders remember it.
        var b = new Breakdown();
        sim.LoanRate(c, LenderKind.Towns, 0, b);
        Assert.Contains(b.Lines, l => l.Label.StartsWith("Taxed without consent"));
        Days(sim, 40);
        var g = sim.GrantsBeingCollected(c).First(x => !x.Consent);
        Assert.True(g.Collected <= 0.5 * g.Paid + 1e-9);
    }

    // ------------------------------------------------------------------ depth

    [Fact]
    public void DepthRisesWithEstateCollectedGrantsAndFallsUnderAPerpetualTax()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        var r = sim.Data.Assemblies.Rules;
        // A century of grants collected by the estates' own receivers, three or so a decade: u = 1.
        double d = 0.35;
        for (int y = 0; y < 100; y++) d = sim.NextDepth(d, Math.Clamp(r.UseEstates * 5 / r.UsePerDecade, -1, 1));
        Assert.True(d > 0.6, $"estates: {d:F2}");
        // A perpetual tax in crown hands counts nothing: no use at all for a century.
        d = 0.35;
        for (int y = 0; y < 100; y++) d = sim.NextDepth(d, 0);
        Assert.True(d < 0.15, $"perpetual: {d:F2}");
        // Through the game: a perpetual grant adds no use.
        var (g, c) = Realm("feudal");
        Attack(g, c);
        var a = g.AssemblyOf(c)!;
        a.Grievances.Clear();
        Assert.True(g.Execute(new SummonAssemblyCmd(c, 0.5, 0, "movables", true)).Ok);
        Sit(g, c, grantPetitions: true);
        if (a.Perpetual >= 0)
        {
            Assert.Equal(Collector.Crown, g.FindGrant(a.Perpetual)!.Collector);
            Assert.DoesNotContain(a.Uses, u => u.Weight >= r.UseCrown);
            Assert.Equal(0, g.ExtraordinaryIncome(c), 9);
        }
    }

    // ------------------------------------------------------------------ determinism, save and load

    [Fact]
    public void DeterministicAndSurvivesSaveAndLoadMidSession()
    {
        var (sim, c) = Realm("parliamentary", seed: 5);
        Attack(sim, c);
        Assert.True(sim.Execute(new SummonAssemblyCmd(c, 2, 1)).Ok);
        Days(sim, 20); // writs out, not yet sitting
        string json = SaveGame.Serialize(sim);
        var loaded = SaveGame.Load(w.Data, json, out _);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
        for (int i = 0; i < 400; i++)
        {
            sim.Tick();
            loaded.Tick();
            if (sim.FindSession(sim.AssemblyOf(c)?.Session ?? -1) is { Status: SessionStatus.Answered })
            {
                Assert.True(sim.Execute(new AnswerAllPetitionsCmd(c, true)).Ok);
                Assert.True(loaded.Execute(new AnswerAllPetitionsCmd(c, true)).Ok);
            }
        }
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
        Assert.True(sim.AssemblyOf(c)!.Sittings >= 1);
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void AiWorldRunsCleanAndAsks()
    {
        var sim = Simulation.NewGame(w.Data, 2);
        for (int i = 0; i < 6 * 365; i++)
        {
            sim.Tick();
            if (i % 365 == 364) Assert.Empty(sim.CheckInvariants());
        }
        var aw = sim.State.Assemblies!;
        Assert.True(aw.Sittings > 0, "no assembly ever sat");
        Assert.All(aw.Assemblies, a => Assert.InRange(a.Depth, 0, 1));
    }

    // ------------------------------------------------------------------ the realm's business

    static string Json(IEnumerable<Command> cmds) =>
        string.Join("\n", cmds.Select(c => c.GetType().Name + System.Text.Json.JsonSerializer.Serialize(c, c.GetType())));

    /// <summary>A war, a grievance the estates want redressed, and an ask: the session answers with petitions.</summary>
    (Simulation Sim, int C, AssemblySession S) Answered()
    {
        var (sim, c) = Realm("feudal");
        Attack(sim, c);
        var a = sim.AssemblyOf(c)!;
        a.Grievances.Add(new AssemblyGrievance { Kind = "bad_coin", Size = 3, Day = sim.State.Day, Since = sim.State.Day, Detail = "test" });
        Assert.True(sim.Execute(new SummonAssemblyCmd(c, 4)).Ok);
        int id = a.Session;
        for (int i = 0; i < 200 && sim.FindSession(id)!.Status != SessionStatus.Answered; i++) sim.Tick();
        var s = sim.FindSession(id)!;
        Assert.Equal(SessionStatus.Answered, s.Status);
        return (sim, c, s);
    }

    [Fact]
    public void PetitionIsAnsweredAsPreviewedThroughTheBusiness()
    {
        var (sim, c, s) = Answered();
        var open = sim.PetitionsOf(s).Where(p => p.Status == PetitionStatus.Open).ToList();
        Assert.True(open.Count >= 1);
        var items = sim.OpenBusiness(c);
        Assert.Equal(open.Count, items.Count(i => i.Kind == EstatePetitionKind.Key));
        var answer = Assert.Single(items, i => i.Kind == GrantAnswerKind.Key);
        Assert.Equal(ActorKind.Estate, answer.From.Kind);
        Assert.Contains("answers the crown's ask", answer.Title);

        var it = items.First(i => i.Kind == EstatePetitionKind.Key && i.Int(0) == open[0].Id);
        var kind = sim.KindOf(it);
        Assert.NotEmpty(sim.BusinessReasons(it).Lines);
        Assert.Contains("petition", sim.Say(kind.Title(sim, it)));
        var preview = sim.PreviewBusiness(it, kind.Yes);
        Assert.Null(preview.Blocked);
        Assert.True(sim.Execute(new AnswerBusinessCmd(c, it.Id, kind.Yes)).Ok);
        Assert.Equal(Json(preview.Commands.Select(p => p.Command)), Json(sim.LastBusinessCommands));
        Assert.Equal(BusinessStatus.Answered, it.Status);
        Assert.Equal(PetitionStatus.Granted, open[0].Status);

        // The rest answered at once through the answer to the ask: the petitions' own items close with it, and the session.
        if (s.Status == SessionStatus.Answered)
        {
            var ak = sim.KindOf(answer);
            var advised = sim.PreviewBusiness(answer, 2);
            Assert.Equal(open.Count - 1, advised.Commands.Count);
            Assert.True(sim.Execute(new AnswerBusinessCmd(c, answer.Id, ak.No)).Ok);
            Assert.Equal(BusinessStatus.Answered, answer.Status);
        }
        Assert.Equal(SessionStatus.Closed, s.Status);
        Assert.DoesNotContain(sim.OpenBusiness(c), i => i.Kind is EstatePetitionKind.Key or GrantAnswerKind.Key);
        Assert.All(open.Skip(1), p => Assert.Equal(PetitionStatus.Refused, p.Status));
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void UnansweredPetitionsLapseRefusedThroughTheBusiness()
    {
        var (sim, c, s) = Answered();
        var a = sim.AssemblyOf(c)!;
        var items = sim.OpenBusiness(c).Where(i => i.Kind is EstatePetitionKind.Key or GrantAnswerKind.Key).ToList();
        Assert.NotEmpty(items);
        int lapses = items.Max(i => i.Lapses);
        while (sim.State.Day <= lapses) sim.Tick();
        Assert.All(items, i => Assert.NotEqual(BusinessStatus.Open, i.Status));
        Assert.Contains(items, i => i.Status == BusinessStatus.Lapsed);
        Assert.All(sim.PetitionsOf(s), p => Assert.True(p.Status is PetitionStatus.Refused or PetitionStatus.Lapsed));
        Assert.Contains(a.Grievances, g => g.Kind == "refused_petition");
        Assert.Equal(SessionStatus.Closed, s.Status);
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void AiPetitionsThroughTheQueueEqualTheDirectPath()
    {
        const int days = 6 * 365;
        // Seed 9 since the structures (seed 5 has no petition in the six years with money and settlement): six refused, two granted.
        var direct = Simulation.NewGame(w.Data, 9);
        var routed = Simulation.NewGame(w.Data, 9);
        routed.Business.RouteAi.Add(EstatePetitionKind.Key);
        routed.Business.RouteAi.Add(GrantAnswerKind.Key);
        for (int d = 0; d < days; d++) { direct.Tick(); routed.Tick(); }
        var items = routed.State.Business!.Closed.Where(i => i.Kind == EstatePetitionKind.Key).ToList();
        Assert.True(items.Count > 0, "no petition in six years");
        Assert.All(items, i => Assert.Equal(AnsweredBy.Ai, i.By));
        Assert.Contains(items, i => i.Answer == 0);
        Assert.Contains(items, i => i.Answer == 1);
        Assert.Empty(routed.State.Business.Open);
        Assert.Empty(routed.CheckInvariants());

        static string Normal(Simulation s)
        {
            var st = s.State;
            var business = st.Business;
            var chronicle = st.Chronicle;
            st.Business = null;
            st.Chronicle = new Chronicle();
            try { return SaveGame.StateHash(st); }
            finally { st.Business = business; st.Chronicle = chronicle; }
        }
        Assert.Equal(direct.State.Assemblies!.Petitions.Count, routed.State.Assemblies!.Petitions.Count);
        Assert.Equal(Normal(direct), Normal(routed));
    }
}
