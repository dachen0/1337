using Sim.State;

namespace Sim.Tests;

/// <summary>Standing disputes: truces inside wars, resumption, renewal, breach, lapse; offers to the player; chains of calls.</summary>
[Collection("world")]
public class DisputeTests
{
    readonly WorldFixture w;

    public DisputeTests(WorldFixture fixture) { w = fixture; }

    Simulation NewSim(ulong seed = 1) => Simulation.NewGame(w.Data, seed);

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    /// <summary>Two neighbours a and b (b with at least two provinces) and a third country c that borders a but not b.</summary>
    static (int A, int B, int C) Three(Simulation sim)
    {
        foreach (var ca in sim.State.Countries)
        {
            var na = sim.Neighbours(ca.Id);
            foreach (int b in na)
            {
                if (sim.ProvincesOf(b).Count < 2) continue;
                foreach (int c in na)
                    if (c != b && !sim.AreNeighbours(c, b)) return (ca.Id, b, c);
            }
        }
        throw new InvalidOperationException("no suitable countries");
    }

    /// <summary>a attacks b; the war is then suspended by a truce of two years.</summary>
    static War Suspended(Simulation sim, int a, int b)
    {
        Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
        var war = sim.WarBetween(a, b)!;
        war.BattleScore = 20;
        sim.SuspendWar(war, 2, a);
        return war;
    }

    static void Clean(Simulation sim) => Assert.Empty(sim.CheckInvariants());

    [Fact]
    public void TruceSuspendsTheWarAndKeepsItsAims()
    {
        var sim = NewSim(11);
        var (a, b, _) = Three(sim);
        Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
        var war = sim.WarBetween(a, b)!;
        var aims = war.AimProvinces.ToList();
        int held = sim.ProvincesOf(b).First();
        sim.SetController(held, a);
        war.BattleScore = 20;

        sim.SuspendWar(war, 2, a);

        Assert.DoesNotContain(war, sim.State.Wars);
        Assert.Contains(war, sim.State.Diplomacy.Suspended);
        Assert.True(war.Suspended);
        Assert.False(sim.AtWar(a, b));
        Assert.Same(war, sim.FindDispute(war.Id));
        Assert.Same(war, sim.DisputeBetween(a, b));
        Assert.Equal(aims, war.AimProvinces);
        Assert.Equal(10, war.BattleScore, 6);
        Assert.Equal(b, sim.P(held).Controller);
        var truce = sim.TruceBetween(a, b)!;
        Assert.Equal(war.Id, truce.WarId);
        Assert.Equal(war.TruceUntil, truce.Until);
        Assert.Equal(sim.State.Day + 2 * 365, war.TruceUntil);
        Assert.Contains(war.Events, e => e.Kind == WarEventKind.Truce && e.Years == 2);
        // A new war over the same quarrel is the old one resumed, not declared anew.
        Assert.Contains("resume", sim.CannotDeclareWar(a, b));
        Assert.Equal(1, sim.State.Diplomacy.Stats.WarTruces);
        Clean(sim);
    }

    [Fact]
    public void ResumingAfterTheTruceIsTheSameWarAndCostsNothing()
    {
        var sim = NewSim(12);
        var (a, b, _) = Three(sim);
        var war = Suspended(sim, a, b);
        double trust = sim.Trust(a), standing = sim.Standing(a);
        // The truce has run out.
        war.TruceUntil = sim.State.Day;
        sim.State.Truces.RemoveAll(t => t.WarId == war.Id);

        Assert.True(sim.Execute(new ResumeWarCmd(a, war.Id)).Ok);

        Assert.Same(war, sim.FindWar(war.Id));
        Assert.Same(war, sim.WarBetween(a, b));
        Assert.DoesNotContain(war, sim.State.Diplomacy.Suspended);
        Assert.False(war.Suspended);
        Assert.Equal(sim.State.Day, war.PhaseStart);
        Assert.True(war.StartDay < war.PhaseStart || war.StartDay == war.PhaseStart);
        Assert.Equal(1, war.Resumptions);
        Assert.Equal(0, war.Breaches);
        Assert.Equal(trust, sim.Trust(a), 6);
        Assert.Equal(standing, sim.Standing(a), 6);
        Assert.Equal(new[] { WarEventKind.Declared, WarEventKind.Truce, WarEventKind.Resumed }, war.Events.Select(e => e.Kind));
        Clean(sim);
    }

    [Fact]
    public void BreakingTheTruceEarlyCostsTrustAndStanding()
    {
        var sim = NewSim(13);
        var (a, b, _) = Three(sim);
        var war = Suspended(sim, a, b);
        double trust = sim.Trust(a), standing = sim.Standing(a);
        int broken = sim.State.Diplomacy.Stats.TrucesBroken;
        // Only a leader may resume it.
        Assert.False(sim.Execute(new ResumeWarCmd(sim.Neighbours(a).First(n => n != b), war.Id)).Ok);

        Assert.True(sim.Execute(new ResumeWarCmd(a, war.Id)).Ok);

        Assert.True(sim.AtWar(a, b));
        Assert.Null(sim.TruceBetween(a, b));
        Assert.Equal(1, war.Breaches);
        Assert.Equal(1, sim.State.Diplomacy.Stats.WarTrucesBroken);
        Assert.Equal(broken + 1, sim.State.Diplomacy.Stats.TrucesBroken);
        Assert.True(sim.Trust(a) < trust);
        Assert.True(sim.Standing(a) < standing);
        Assert.Equal(WarEventKind.Broken, war.Events[^1].Kind);
        Assert.Contains(sim.Messages, m => m.Text.Contains("broke the truce"));
        Clean(sim);
    }

    [Fact]
    public void RenewingExtendsTheTruce()
    {
        var sim = NewSim(14);
        var (a, b, _) = Three(sim);
        var war = Suspended(sim, a, b);
        Run(sim, 40);
        Assert.True(war.Suspended || sim.FindDispute(war.Id) == null || sim.FindWar(war.Id) != null);
        if (!war.Suspended) return; // the AI made peace or broke the truce in the meantime
        int until = war.TruceUntil;

        sim.RenewTruce(war, 3, b);

        Assert.Equal(sim.State.Day + 3 * 365, war.TruceUntil);
        Assert.True(war.TruceUntil > until);
        Assert.Equal(1, war.Renewals);
        Assert.Equal(war.TruceUntil, sim.TruceBetween(a, b)!.Until);
        Assert.Equal(WarEventKind.Renewed, war.Events[^1].Kind);
        // Renewing a war being fought is not possible; a truce is proposed instead.
        Assert.NotNull(sim.CannotSuspend(a, war));
        Clean(sim);
    }

    [Fact]
    public void ADisputeNobodyPressesLapses()
    {
        var sim = NewSim(15);
        var (a, b, _) = Three(sim);
        var war = Suspended(sim, a, b);
        int ended = sim.State.Day - 2;
        war.TruceUntil = ended;
        war.LastFought = sim.State.Day - sim.D.DisputeLapseYears * 365 - 1;
        sim.State.Truces.RemoveAll(t => t.WarId == war.Id);

        sim.LapseDisputes();

        Assert.Null(sim.FindDispute(war.Id));
        Assert.Null(sim.DisputeBetween(a, b));
        var past = sim.State.Diplomacy.History[^1];
        Assert.Equal(war.Id, past.Id);
        Assert.Equal(WarResult.Lapsed, past.Outcome);
        Assert.Equal(ended, past.End);
        Assert.Equal(WarEventKind.Lapsed, past.Events[^1].Kind);
        Assert.Equal(1, sim.State.Diplomacy.Stats.DisputesLapsed);
        Assert.Null(sim.CannotDeclareWar(a, b) is string why && why.Contains("resume") ? why : null);
        Clean(sim);
    }

    [Fact]
    public void AThirdPartyMakesASeparatePeaceInsideASuspendedWar()
    {
        var sim = NewSim(16);
        var (a, b, c) = Three(sim);
        // b attacks a, whose ally c joins; the war is then suspended.
        sim.FormAlliance(a, c, AllianceKind.Defensive);
        Assert.True(sim.Execute(new DeclareWarCmd(b, a)).Ok);
        var war = sim.WarBetween(a, b)!;
        Assert.True(sim.Execute(new AnswerCallCmd(c, war.Id, true)).Ok);
        Assert.Equal(new[] { a, c }, war.Defenders);
        sim.SuspendWar(war, 2, b);
        Assert.Equal(war.Id, sim.TruceBetween(c, b)!.WarId);

        // c settles with the enemy leader on its own: the dispute between a and b stays open.
        sim.ApplyPeace(war, c, b, PeaceTerms.White(c));

        Assert.True(war.Suspended);
        Assert.Contains(war, sim.State.Diplomacy.Suspended);
        Assert.Equal(new[] { a }, war.Defenders);
        var ct = sim.TruceBetween(c, b)!;
        Assert.Equal(-1, ct.WarId);
        Assert.Contains(war.Events, e => e.Kind == WarEventKind.SeparatePeace && e.Country == c);
        Clean(sim);

        // When b resumes the dispute, c is no longer in it.
        war.TruceUntil = sim.State.Day;
        Assert.True(sim.Execute(new ResumeWarCmd(b, war.Id)).Ok);
        Assert.True(sim.AtWar(a, b));
        Assert.False(sim.AtWar(c, b));
        Assert.NotNull(sim.TruceBetween(c, b));
        Clean(sim);
    }

    [Fact]
    public void SaveAndLoadMidTruceContinuesIdentically()
    {
        var sim = NewSim(17);
        var (a, b, _) = Three(sim);
        var war = Suspended(sim, a, b);
        Run(sim, 20);
        var json = SaveGame.Serialize(sim);
        var loaded = SaveGame.Load(w.Data, json, out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
        var lw = loaded.FindDispute(war.Id);
        if (war.Suspended)
        {
            Assert.NotNull(lw);
            Assert.True(lw!.Suspended);
            Assert.Equal(war.Events.Count, lw.Events.Count);
            Assert.Equal(war.Id, loaded.TruceBetween(a, b)!.WarId);
        }
        Clean(loaded);
        Run(sim, 400);
        Run(loaded, 400);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
    }

    [Fact]
    public void ARisingIsNeverSuspendedByATruce()
    {
        var sim = NewSim(21);
        var (a, b, _) = Three(sim);
        // a rises against its crown b (as RealmConflict starts a rising).
        sim.RealmOf(a).RebelFrom = b;
        var war = sim.StartWar(a, b, WarAimKind.Independence, callAllies: false);
        Assert.True(sim.IsRising(war));
        Assert.False(sim.StandingCause(war));
        Assert.NotNull(sim.CannotSuspend(a, war));
        Assert.NotNull(sim.CannotSuspend(b, war));
        // Still none once the realm has decided the rising and its war goes on.
        sim.RealmOf(a).RebelOutcome = 2;
        Assert.NotNull(sim.CannotSuspend(b, war));
        Assert.False(sim.Execute(new OfferTruceCmd(b, war.Id, 2)).Ok);
        Assert.False(war.Suspended);
    }

    [Fact]
    public void BrokenTruceTagsAreCaughtByTheInvariants()
    {
        var sim = NewSim(18);
        var (a, b, _) = Three(sim);
        var war = Suspended(sim, a, b);
        Clean(sim);
        sim.State.Truces.First(t => t.WarId == war.Id).WarId = war.Id + 1000;
        Assert.Contains(sim.CheckInvariants(), p => p.Contains("not suspended"));
        sim.State.Truces.First(t => t.WarId == war.Id + 1000).WarId = war.Id;
        sim.State.Wars.Add(war);
        Assert.Contains(sim.CheckInvariants(), p => p.Contains("has a truce until"));
    }

    [Fact]
    public void OffersToThePlayerWaitForAnAnswerAndLapse()
    {
        var sim = NewSim(19);
        var (a, b, c) = Three(sim);
        sim.State.PlayerCountry = a;
        // The AI's alliance proposal waits as a plain record.
        Assert.True(sim.Execute(new ProposeAllianceCmd(b, a, AllianceKind.Defensive)).Ok);
        var p = Assert.Single(sim.State.Diplomacy.Proposals);
        Assert.Equal(ProposalKind.Alliance, p.Kind);
        Assert.Equal(sim.State.Day + sim.D.ProposalExpiryDays, p.Until);
        Assert.Null(sim.ProposalInvalid(p));
        Assert.NotEmpty(sim.ProposalReasons(p).Lines);
        _ = sim.AiAcceptsProposal(p);
        // Only the receiver answers it.
        Assert.False(sim.Execute(new AnswerProposalCmd(c, p.Id, true)).Ok);
        Assert.True(sim.Execute(new AnswerProposalCmd(a, p.Id, true)).Ok);
        Assert.NotNull(sim.AllianceBetween(a, b));
        Assert.Empty(sim.State.Diplomacy.Proposals);

        // Unanswered, a guarantee request lapses as a refusal.
        Assert.True(sim.Execute(new RequestGuaranteeCmd(c, a)).Ok);
        var q = Assert.Single(sim.State.Diplomacy.Proposals);
        Assert.Equal(ProposalKind.GuaranteeRequest, q.Kind);
        q.Until = sim.State.Day - 1;
        sim.ExpireProposals();
        Assert.Empty(sim.State.Diplomacy.Proposals);
        Assert.Null(sim.GuaranteeBy(a, c));

        // A truce offered by the AI enemy waits for the player too.
        Assert.True(sim.Execute(new DeclareWarCmd(c, a)).Ok);
        var war = sim.WarBetween(a, c)!;
        Assert.True(sim.Execute(new OfferTruceCmd(c, war.Id, 2)).Ok);
        var t = Assert.Single(sim.State.Diplomacy.Proposals, x => x.Kind == ProposalKind.Truce);
        Assert.True(sim.Execute(new AnswerProposalCmd(a, t.Id, true)).Ok);
        Assert.True(war.Suspended);
        Clean(sim);
    }

    [Fact]
    public void AnAllysAllyIsCalledInTurnAndMayRefuseFreely()
    {
        var sim = NewSim(20);
        var (a, b, c) = Three(sim);
        // d: allied to c only, at peace with everyone involved.
        int d = sim.State.Countries.First(x => x.Alive && x.Id != a && x.Id != b && x.Id != c && !sim.AreNeighbours(x.Id, b)
                                               && sim.AlliesOf(x.Id).Count == 0 && sim.OverlordOf(x.Id) < 0 && sim.SubjectsOf(x.Id).Count == 0).Id;
        sim.FormAlliance(a, c, AllianceKind.Defensive);
        sim.FormAlliance(c, d, AllianceKind.Defensive);
        Assert.True(sim.Execute(new DeclareWarCmd(b, a)).Ok);
        var war = sim.WarBetween(a, b)!;
        Assert.DoesNotContain(sim.State.Diplomacy.Calls, x => x.Called == d);
        Assert.True(sim.Execute(new AnswerCallCmd(c, war.Id, true)).Ok);
        var chained = Assert.Single(sim.State.Diplomacy.Calls, x => x.Called == d);
        Assert.Equal(c, chained.Caller);
        Assert.Equal(1, chained.Depth);
        Assert.False(chained.Attackers);
        Assert.Null(sim.CallInvalid(chained));
        Assert.Contains(sim.CallReasons(chained).Lines, l => l.Label.Contains("ally of an ally"));
        double trust = sim.Trust(d);
        Assert.True(sim.Execute(new AnswerCallCmd(d, war.Id, false)).Ok);
        Assert.Equal(trust, sim.Trust(d), 6);
        Assert.NotNull(sim.AllianceBetween(c, d));
        Assert.Equal(1, sim.State.Diplomacy.Stats.ChainCalls);
        Clean(sim);
    }
}
