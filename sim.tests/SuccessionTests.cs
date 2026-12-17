using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Contested successions, depositions and wars for the throne (docs/design/succession_wars.md): claims and the lords'
/// choice add up, contests open for weak heirs only, a rising's aim follows its structure and its demand is an offer,
/// deposition, a dead claimant's claim, attainder and restoration, precedent, truces, save and load mid-contest.
/// </summary>
[Collection("world")]
public class SuccessionTests
{
    readonly WorldFixture w;

    public SuccessionTests(WorldFixture fixture) { w = fixture; }

    Simulation NewSim(ulong seed = 1) => Simulation.NewGame(w.Data, seed);

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    static string Json(IEnumerable<Command> cmds) => string.Join("\n", cmds.Select(c => c.GetType().Name + System.Text.Json.JsonSerializer.Serialize(c, c.GetType())));

    static double Sum(Breakdown b) => b.Lines.Where(l => l.Kind != Breakdown.Kind.Note).Sum(l => l.Value);

    /// <summary>Realms with lords and a ruler, largest first.</summary>
    static IEnumerable<Country> Realms(Simulation sim, int minLords = 2) =>
        sim.State.Countries.Where(c => c.Alive && c.Ruler >= 0 && sim.LordsOf(c.Id).Count >= minLords && sim.RealmOf(c.Id).RebelFrom < 0)
            .OrderByDescending(c => sim.LordsOf(c.Id).Count).ThenBy(c => c.Id);

    [Fact]
    public void ClaimsAndLeaningsAreTheSumOfTheirNamedTerms()
    {
        var sim = NewSim(2);
        Run(sim, 40);
        int checkedLeans = 0;
        foreach (var c in Realms(sim).Take(4))
        {
            var ruler = sim.RulerOf(c.Id)!;
            var line = sim.LineFrom(c.Id, ruler);
            var cands = sim.Candidates(c.Id, ruler, ruler, line);
            foreach (var (ch, claim) in cands)
            {
                var b = new Breakdown();
                Assert.Equal(claim, sim.ClaimStrength(c.Id, ch, line, ruler, b), 9);
                Assert.Equal(claim, Sum(b), 9);
            }
            if (cands.Count < 2) continue;
            var ids = cands.Select(x => x.C.Id).ToList();
            var res = sim.Choose(c.Id, ids, ruler.Id, line: line, keepLeans: true);
            Assert.Equal(1.0, res.Shares.Sum() + res.Leans.Where(l => l.Waits).Sum(l => l.Voter.Weight) / res.Total, 6);
            var chars = ids.Select(id => sim.Ch(id)!).ToArray();
            foreach (var lean in res.Leans.Where(l => l.Voter.Kind == VoterKind.Lord))
                for (int i = 0; i < chars.Length; i++)
                {
                    var b = new Breakdown();
                    double v = sim.LeanScore(c.Id, lean.Voter, chars, i, res.Claims[i], ruler, line, 0.3, 0, b);
                    Assert.Equal(v, Sum(b), 9);
                    checkedLeans++;
                }
        }
        Assert.True(checkedLeans > 0);
    }

    [Fact]
    public void AnAdultHeirWithNoAmbitiousRivalSucceedsUnopposed()
    {
        var sim = NewSim(3);
        Run(sim, 10);
        foreach (var c in Realms(sim))
        {
            if (!sim.Primo(c.Id)) continue;
            var (heir, _) = sim.HeirOf(c.Id);
            if (heir == null || !sim.IsAdult(heir) || heir.Female || heir.Country != c.Id) continue;
            foreach (var x in sim.State.Characters) x.Traits.Remove("ambitious");
            var ruler = sim.RulerOf(c.Id)!;
            sim.Kill(ruler, DeathCause.Natural);
            Assert.Equal(heir.Id, sim.C(c.Id).Ruler);
            Assert.DoesNotContain(sim.State.Succession.Contests, ct => ct.Realm == c.Id);
            return;
        }
        Assert.Fail("no realm with an adult heir");
    }

    /// <summary>
    /// A provisional ruler who dies before the lords have met (plague years do this) starts a new succession: the
    /// contest still open is overtaken, and the realm never has two open at once.
    /// </summary>
    [Fact]
    public void AProvisionalRulerWhoDiesBeforeTheLordsMeetLeavesOneOpenContestAtMost()
    {
        // The first of a few worlds where a minor heir's succession is contested (see ContestSeeds).
        int tried = 0;
        foreach (ulong seed in ContestSeeds)
            if ((tried = ProvisionalRulerDies(seed)) > 0) break;
        Assert.True(tried > 0, "no contest opened for a minor heir");
    }

    int ProvisionalRulerDies(ulong seed)
    {
        var sim = NewSim(seed);
        Run(sim, 10);
        int tried = 0;
        foreach (var c in Realms(sim))
        {
            var (heir, _) = sim.HeirOf(c.Id);
            if (heir == null || heir.Female) continue;
            var ruler = sim.RulerOf(c.Id)!;
            heir.Birth = sim.State.Day - 6 * 365;
            var line = sim.LineFrom(c.Id, ruler);
            if (line.Law.Count == 0 || line.Law[0] != heir) continue;
            if (!sim.Candidates(c.Id, ruler, heir, line).Any(x => x.C != heir && sim.IsAdult(x.C) && !x.C.Female)) continue;
            sim.Kill(ruler, DeathCause.Natural);
            if (!sim.State.Succession.Contests.Any(x => x.Realm == c.Id)) continue;
            sim.Kill(sim.RulerOf(c.Id)!, DeathCause.Natural);
            Assert.True(sim.State.Succession.Contests.Count(x => x.Realm == c.Id && x.Outcome == ContestOutcome.Open) <= 1);
            Assert.True(sim.CheckInvariants().Count == 0, string.Join("; ", sim.CheckInvariants()));
            tried++;
        }
        return tried;
    }

    [Fact]
    public void AMinorHeirWithAnAdultKinsmanOpensAContestTheLordsDecide()
    {
        // The first of a few worlds where some realm's lords back a rival (which realms that is follows every change to
        // who is born and rules before the start).
        foreach (ulong seed in ContestSeeds)
            if (MinorHeirContest(seed)) return;
        Assert.Fail("no contest opened for a minor heir");
    }

    // Seeds 4-9 had none after the structures merge (fewer lords tied to a rival by blood or marriage), 10 and 11 do.
    static readonly ulong[] ContestSeeds = { 4, 5, 6, 7, 8, 9, 10, 11, 12 };

    bool MinorHeirContest(ulong seed)
    {
        var sim = NewSim(seed);
        Run(sim, 10);
        foreach (var c in Realms(sim))
        {
            var (heir, _) = sim.HeirOf(c.Id);
            if (heir == null || heir.Female) continue;
            var ruler = sim.RulerOf(c.Id)!;
            heir.Birth = sim.State.Day - 6 * 365;
            var line = sim.LineFrom(c.Id, ruler);
            if (line.Law.Count == 0 || line.Law[0] != heir) continue;
            if (!sim.Candidates(c.Id, ruler, heir, line).Any(x => x.C != heir && sim.IsAdult(x.C) && !x.C.Female)) continue;
            sim.Kill(ruler, DeathCause.Natural);
            var ct = sim.State.Succession.Contests.FirstOrDefault(x => x.Realm == c.Id);
            if (ct == null) continue;
            Assert.Equal(heir.Id, ct.Incumbent);
            Assert.InRange(ct.Decides - ct.Opened, sim.Data.Succession.DecideMinDays, sim.Data.Succession.DecideMaxDays);
            Assert.True(sim.CheckInvariants().Count == 0, string.Join("; ", sim.CheckInvariants()));
            Run(sim, ct.Decides - sim.State.Day + 1);
            Assert.DoesNotContain(sim.State.Succession.Contests, x => x.Id == ct.Id);
            Assert.Contains(sim.State.Succession.Past, x => x.Id == ct.Id && x.Outcome != ContestOutcome.Open);
            return true;
        }
        return false;
    }

    [Fact]
    public void ARisingsAimFollowsItsStructure()
    {
        var sim = NewSim(5);
        Run(sim, 10);
        int plans = 0;
        foreach (var c in Realms(sim, 3).Take(6))
        {
            var lords = sim.LordsOf(c.Id).Select(id => sim.State.Realm.Lords[id])
                .Where(l => l.Seat != c.Capital && sim.P(l.Seat).Controller == c.Id && sim.LordHead(l) is { } h && sim.IsAdult(h)).ToList();
            if (lords.Count == 0) continue;
            var all = sim.PlanRising(lords[0], lords.Select(l => l.Id).ToList());
            var one = sim.PlanRising(lords[^1], new List<int> { lords[^1].Id });
            foreach (var plan in new[] { all, one })
            {
                plans++;
                bool crown = plan.Share >= sim.Data.Succession.CrownAimShare || plan.Claimant != null;
                Assert.Equal(crown, plan.Aim == RisingAim.Crown);
                if (plan.Aim == RisingAim.Independence)
                {
                    // Only an edge: every rebel's seat near the leader's, and the realm's lesser part.
                    Assert.True(plan.Share < 0.5);
                    Assert.Contains(plan.Leader.Id, plan.Rebels);
                }
                var why = new Breakdown();
                sim.PlanRising(plan.Leader, plan.Rebels, why);
                Assert.Contains(why.Lines, l => l.Kind == Breakdown.Kind.Note);
            }
        }
        Assert.True(plans > 0);
    }

    [Fact]
    public void ARisingForRedressEndsInTermsNotANewRealm()
    {
        var sim = NewSim(6);
        Run(sim, 10);
        foreach (var c in Realms(sim, 3))
        {
            var l = sim.LordsOf(c.Id).Select(id => sim.State.Realm.Lords[id])
                .FirstOrDefault(x => x.Seat != c.Capital && sim.LordHead(x) is { } h && sim.IsAdult(h) && sim.RealmRuledBy(h.Id) < 0);
            if (l == null) continue;
            var plan = new Simulation.RisingPlan { Leader = l, Aim = RisingAim.Liberties, Share = 0.2 };
            plan.Rebels.Add(l.Id);
            int crown = c.Id;
            int rebel = sim.Revolt(l, plan.Rebels, plan);
            Assert.True(rebel >= 0);
            var war = sim.WarBetween(rebel, crown)!;
            Assert.Equal(WarAimKind.Redress, war.Aim);
            Assert.True(sim.IsRising(war));
            Assert.NotNull(sim.CannotSuspend(crown, war));
            // The rebels win big: for redress that is terms, never independence.
            sim.RealmOf(rebel).RebelScore = 90;
            sim.EndRising(rebel, crown, atPeace: true);
            Assert.Equal(3, sim.RealmOf(rebel).RebelOutcome);
            Assert.False(sim.C(rebel).Alive);
            Assert.Equal(3, sim.RisingRecord(rebel)!.Outcome);
            return;
        }
        Assert.Fail("no lord to rise");
    }

    [Fact]
    public void AWarForTheThroneMayBeSuspendedByATruce()
    {
        var sim = NewSim(7);
        Run(sim, 10);
        var c = Realms(sim, 3).First();
        var l = sim.LordsOf(c.Id).Select(id => sim.State.Realm.Lords[id])
            .First(x => x.Seat != c.Capital && sim.LordHead(x) is { } h && sim.IsAdult(h) && sim.RealmRuledBy(h.Id) < 0);
        var plan = new Simulation.RisingPlan { Leader = l, Aim = RisingAim.Crown, Claimant = sim.LordHead(l), Share = 0.4 };
        plan.Rebels.Add(l.Id);
        int rebel = sim.Revolt(l, plan.Rebels, plan);
        var war = sim.WarBetween(rebel, c.Id)!;
        Assert.Equal(WarAimKind.Throne, war.Aim);
        Assert.False(sim.IsRising(war));
        Assert.True(sim.StandingCause(war));
        Assert.Null(sim.CannotSuspend(c.Id, war));
        Assert.Equal(sim.LordHead(l)!.Id, sim.RisingOf(rebel)!.Claimant);
    }

    [Fact]
    public void ThePlayersCrownIsAskedAndYieldingGrantsRedress()
    {
        var sim = NewSim(8);
        Run(sim, 10);
        foreach (var c in Realms(sim, 3))
        {
            var lords = sim.LordsOf(c.Id).Select(id => sim.State.Realm.Lords[id])
                .Where(x => x.Seat != c.Capital && sim.P(x.Seat).Controller == c.Id && sim.LordHead(x) is { } h && sim.IsAdult(h)).ToList();
            if (lords.Count < 2) continue;
            var leader = lords[^1];
            var plan = sim.PlanRising(leader, new List<int> { leader.Id });
            if (plan.Aim != RisingAim.Liberties) continue;
            sim.State.PlayerCountry = c.Id;
            int before = sim.RealmOf(c.Id).Revolts;
            Assert.True(sim.RiseOrDemand(leader, new List<int> { leader.Id }));
            Assert.Equal(before + 1, sim.RealmOf(c.Id).Revolts);
            // The demand is the realm's business: answering runs exactly the previewed commands.
            var it = Assert.Single(sim.OpenBusiness(c.Id), i => i.Kind == LordsDemandKind.Key);
            Assert.Equal(Actor.Lord(leader.Id), it.From);
            var kind = sim.KindOf(it);
            Assert.NotEmpty(sim.BusinessReasons(it).Lines);
            Assert.Empty(sim.CheckInvariants());
            int privileges = leader.Privileges.Count;
            var preview = sim.PreviewBusiness(it, kind.Yes);
            Assert.Null(preview.Blocked);
            Assert.True(sim.Execute(new AnswerBusinessCmd(c.Id, it.Id, kind.Yes)).Ok);
            Assert.Equal(Json(preview.Commands.Select(x => x.Command)), Json(sim.LastBusinessCommands));
            Assert.Equal(BusinessStatus.Answered, it.Status);
            Assert.True(leader.Alive);
            Assert.Equal(c.Id, leader.Realm);
            Assert.True(leader.Privileges.Count >= privileges);
            Assert.Contains(sim.State.Succession.Redresses, r => r.Lord == leader.Id);
            var b = new Breakdown();
            sim.Loyalty(leader, b);
            Assert.Contains(b.Lines, x => x.Label.StartsWith("The crown swore to the lords' charter"));
            Assert.Empty(sim.State.Succession.Demands);
            return;
        }
        Assert.Fail("no lord would rise for redress");
    }

    [Fact]
    public void ADeposedRulerIsImprisonedExiledOrKilledAndHisLineKeepsAClaim()
    {
        for (ulong seed = 1; seed <= 6; seed++)
        {
            var sim = NewSim(seed);
            Run(sim, 10);
            var c = Realms(sim).First();
            var old = sim.RulerOf(c.Id)!;
            var claimant = sim.State.Characters.FirstOrDefault(x => x.Alive && x.Country == c.Id && sim.IsAdult(x) && !x.Female && !x.Church
                                                                    && sim.RealmRuledBy(x.Id) < 0 && x.House != old.House);
            if (claimant == null) continue;
            sim.DeposeRuler(c.Id, claimant, Simulation.HowDeposition, "a test");
            Assert.Equal(claimant.Id, sim.C(c.Id).Ruler);
            Assert.Equal(ReignEnd.Deposed, sim.C(c.Id).Reigns[^2].Ended);
            Assert.Equal(1, sim.SuccessionOf(c.Id).Depositions);
            var st = sim.State.Succession.Stats;
            Assert.Equal(1, st.DeposedPrison + st.DeposedExile + st.DeposedKilled);
            if (old.Alive) Assert.Contains(sim.State.Succession.Claims, x => x.Claimant == old.Id && x.Basis == ClaimBasis.Deposed && x.Realm == c.Id);
            if (st.DeposedPrison == 1) Assert.True(sim.IsCaptive(old.Id));
            Assert.Empty(sim.CheckInvariants());
            // The usurper's legitimacy suffers; his claim names it.
            var b = new Breakdown();
            sim.ClaimStrength(c.Id, claimant, null, claimant, b);
            Assert.Contains(b.Lines, x => x.Label == "A usurper");
            return;
        }
        Assert.Fail("no claimant found");
    }

    [Fact]
    public void ADeadClaimantsPressedClaimPassesToHisHeir()
    {
        var sim = NewSim(9);
        Run(sim, 10);
        var c = Realms(sim).First();
        var claimant = sim.State.Characters.First(x => x.Alive && x.Country == c.Id && sim.IsAdult(x) && !x.Female && !x.Church && sim.RealmRuledBy(x.Id) < 0
                                                       && x.Children.Any(k => sim.Ch(k) is { Alive: true, Female: false, Church: false } s && sim.IsAdult(s) && sim.RealmRuledBy(s.Id) < 0));
        sim.AddClaim(claimant.Id, c.Id, ClaimBasis.LostContest, pressed: true);
        sim.Kill(claimant, DeathCause.Battle);
        var inherited = sim.State.Succession.Claims.Single(x => x.Basis == ClaimBasis.Inherited && x.Realm == c.Id);
        Assert.Equal(claimant.Id, inherited.From);
        var heir = sim.Ch(inherited.Claimant)!;
        Assert.True(heir.Alive && !heir.Female);
        Assert.Equal(sim.IsAdult(heir), inherited.Pressed);
    }

    [Fact]
    public void AnAttaintedHouseCanBeRestored()
    {
        var sim = NewSim(10);
        Run(sim, 10);
        foreach (var c in Realms(sim, 3))
        {
            var l = sim.LordsOf(c.Id).Select(id => sim.State.Realm.Lords[id])
                .FirstOrDefault(x => x.Seat != c.Capital && sim.LordHead(x) is { } h && sim.IsAdult(h) && sim.RealmRuledBy(h.Id) < 0);
            if (l == null) continue;
            int house = l.House;
            var lands = sim.HoldingsOf(l.Id).ToList();
            int rebel = sim.StartRevolt(l.Id);
            Assert.True(rebel >= 0);
            sim.RealmOf(rebel).RebelScore = -80;
            sim.EndRising(rebel, c.Id, atPeace: true);
            var a = sim.State.Succession.Attainders.FirstOrDefault(x => x.House == house);
            if (a == null || sim.HouseById(house) is not { Extinct: false } hh || sim.Ch(hh.Head) is not { Alive: true }) continue;
            // The crown keeps one of the lands in its domain, then restores the house to it.
            foreach (int p in a.Provinces.Where(p => sim.P(p).Owner == c.Id && p != c.Capital).Take(1))
                if (sim.P(p).Holder >= 0) sim.Execute(new ConfiscateCmd(c.Id, sim.P(p).Holder, p));
            if (sim.CannotRestore(c.Id, a.Id) is { } why) { Assert.False(sim.Execute(new RestoreCmd(c.Id, a.Id)).Ok, why); continue; }
            Assert.True(sim.Execute(new RestoreCmd(c.Id, a.Id)).Ok);
            Assert.True(a.Restored);
            Assert.NotNull(sim.LordOfHouse(house));
            Assert.NotNull(sim.CannotRestore(c.Id, a.Id));
            return;
        }
        Assert.Fail("no attainder to restore");
    }

    [Fact]
    public void TwoHeiressesSetAsideExcludeWomen()
    {
        var sim = NewSim(11);
        Run(sim, 10);
        var c = Realms(sim).First(x => x.Succession == SuccessionLaw.MalePreference);
        var cs = sim.SuccessionOf(c.Id);
        Assert.Equal(2, cs.FemaleRule);
        for (int i = 0; i < 2; i++)
        {
            var queen = sim.State.Characters.First(x => x.Alive && x.Female && sim.IsAdult(x) && sim.RealmRuledBy(x.Id) < 0 && !x.Church);
            var man = sim.State.Characters.First(x => x.Alive && !x.Female && sim.IsAdult(x) && sim.RealmRuledBy(x.Id) < 0 && !x.Church && x.Country == c.Id);
            var dead = sim.RulerOf(c.Id)!;
            sim.DeposeRuler(c.Id, queen, Simulation.HowDeposition, "a test");
            sim.SetAsideHeir(c.Id, man, "a test");
            Assert.Equal(man.Id, sim.C(c.Id).Ruler);
        }
        Assert.Equal(0, cs.FemaleRule);
        Assert.Equal(SuccessionLaw.Agnatic, sim.C(c.Id).Succession);
    }

    [Fact]
    public void SaveAndLoadMidContestKeepsTheHash()
    {
        Simulation sim = null!;
        Contest? opened = null;
        foreach (ulong seed in ContestSeeds)
        {
            sim = NewSim(seed);
            Run(sim, 10);
            foreach (var c in Realms(sim))
            {
                var (heir, _) = sim.HeirOf(c.Id);
                if (heir == null || heir.Female) continue;
                var ruler = sim.RulerOf(c.Id)!;
                heir.Birth = sim.State.Day - 6 * 365;
                sim.Kill(ruler, DeathCause.Natural);
                opened = sim.State.Succession.Contests.FirstOrDefault(x => x.Realm == c.Id);
                if (opened != null) break;
            }
            if (opened != null) break;
        }
        Assert.NotNull(opened);
        var json = SaveGame.Serialize(sim);
        var loaded = SaveGame.Load(w.Data, json, out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
        Run(sim, 200);
        Run(loaded, 200);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
    }

    [Fact]
    public void SuccessionIsDeterministicOverDecades()
    {
        var a = NewSim(13);
        var b = NewSim(13);
        Run(a, 20 * 365);
        Run(b, 20 * 365);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Assert.Empty(a.CheckInvariants());
        var s = a.State.Succession.Stats;
        Assert.True(s.Successions > 0);
    }

    /// <summary>A lord about to rise for redress in the realm, with his plan (or null).</summary>
    static (Country Realm, Lord Leader)? RedressLeader(Simulation sim)
    {
        foreach (var c in Realms(sim, 3))
        {
            var lords = sim.LordsOf(c.Id).Select(id => sim.State.Realm.Lords[id])
                .Where(x => x.Seat != c.Capital && sim.P(x.Seat).Controller == c.Id && sim.LordHead(x) is { } h && sim.IsAdult(h)).ToList();
            if (lords.Count < 2) continue;
            var leader = lords[^1];
            if (sim.PlanRising(leader, new List<int> { leader.Id }).Aim == RisingAim.Liberties) return (c, leader);
        }
        return null;
    }

    [Fact]
    public void AnUnansweredDemandLapsesAndTheLordsRise()
    {
        var sim = NewSim(8);
        Run(sim, 10);
        var (c, leader) = RedressLeader(sim) ?? throw new Xunit.Sdk.XunitException("no lord would rise for redress");
        sim.State.PlayerCountry = c.Id;
        Assert.True(sim.RiseOrDemand(leader, new List<int> { leader.Id }));
        var it = Assert.Single(sim.OpenBusiness(c.Id), i => i.Kind == LordsDemandKind.Key);
        Assert.Equal(1, sim.KindOf(it).LapseOption);
        while (sim.State.Day <= it.Lapses && it.Status == BusinessStatus.Open) sim.Tick();
        Assert.Equal(BusinessStatus.Lapsed, it.Status);
        Assert.Empty(sim.State.Succession.Demands);
        Assert.Contains(sim.State.Succession.Risings, r => r.Crown == c.Id && r.Aim == RisingAim.Liberties);
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void AiDemandsAndBackingThroughTheQueueEqualTheDirectPath()
    {
        const int days = 12 * 365;
        var direct = NewSim(5);
        var routed = NewSim(5);
        routed.Business.RouteAi.Add(LordsDemandKind.Key);
        routed.Business.RouteAi.Add(ClaimantBackingKind.Key);
        for (int d = 0; d < days; d++)
        {
            direct.Tick();
            routed.Tick();
        }
        var items = routed.State.Business!.Closed;
        Assert.Contains(items, i => i.Kind == LordsDemandKind.Key && i.By == AnsweredBy.Ai);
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
        Assert.Equal(direct.State.Succession.Stats.Demands, routed.State.Succession.Stats.Demands);
        Assert.Equal(direct.State.Succession.Stats.DemandsYielded, routed.State.Succession.Stats.DemandsYielded);
        Assert.Equal(Normal(direct), Normal(routed));
    }

    [Fact]
    public void APretenderAsksThePlayerForBackingAndBackingRecordsTheClaim()
    {
        for (ulong seed = 1; seed <= 8; seed++)
        {
            var sim = NewSim(seed);
            Run(sim, 10);
            foreach (var c in Realms(sim))
            {
                var ruler = sim.RulerOf(c.Id)!;
                var pretender = sim.State.Characters.FirstOrDefault(x => x.Alive && x.Country == c.Id && sim.IsAdult(x) && !x.Female && !x.Church
                                                                         && sim.RealmRuledBy(x.Id) < 0 && x.House != ruler.House && x.House >= 0);
                if (pretender == null) continue;
                int player = sim.Neighbours(c.Id).FirstOrDefault(n => sim.State.Countries[n].Alive && n != c.Id, -1);
                if (player < 0) continue;
                sim.AddClaim(pretender.Id, c.Id, ClaimBasis.LostContest, pressed: true);
                sim.State.PlayerCountry = player;
                var it = sim.RaiseBusiness(ClaimantBackingKind.Key, Actor.Character(pretender.Id), player, new[] { pretender.Id, c.Id, -1, -1 })!;
                Assert.NotNull(it);
                var kind = sim.KindOf(it);
                Assert.Null(kind.Invalid(sim, it));
                Assert.NotEmpty(sim.BusinessReasons(it).Lines);
                var interest = new Breakdown();
                double v = sim.BusinessInterest(it, interest);
                Assert.Equal(v, Sum(interest), 6);
                var preview = sim.PreviewBusiness(it, kind.Yes);
                Assert.Null(preview.Blocked);
                Assert.True(sim.Execute(new AnswerBusinessCmd(player, it.Id, kind.Yes)).Ok);
                Assert.Equal(Json(preview.Commands.Select(x => x.Command)), Json(sim.LastBusinessCommands));
                Assert.Equal(player, sim.BackerOf(pretender.Id, c.Id));
                // The lords now see the backing among his reasons.
                var res = sim.Choose(c.Id, new List<int> { ruler.Id, pretender.Id }, ruler.Id, keepLeans: true);
                int lord = res.Leans.FindIndex(l => l.Voter.Kind == VoterKind.Lord);
                Assert.Contains(sim.LeanBreakdown(res, lord, 1).Lines, l => l.Label == $"Backed by {sim.CountryName(player)}");
                Assert.Empty(sim.CheckInvariants());
                return;
            }
        }
        Assert.Fail("no pretender found");
    }
}
