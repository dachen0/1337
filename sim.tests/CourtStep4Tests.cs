using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Court step 4 (sim/Systems/CourtStep4.cs; docs/design/court_experiment.md "4."): the war rate ends with the peace, a
/// holder settled over his head answers it, outsiders with a stake read whether he assented, and reparations promised
/// for a term are kept or broken on the record. Reuses the step-3 scene (CommitmentTests.cs).
/// </summary>
public partial class CommitmentTests
{
    GameData? step4Off;
    /// <summary>Commitments' step-4 pieces off (step 3's paths).</summary>
    GameData Step4Off => step4Off ??= GameData.Load(WorldFixture.WithDefines(w.Source,
        "{ \"court_read_bargain\": false, \"court_holder_answers\": false, \"court_payment_promises\": false, \"court_common_fear_once\": false }"));

    /// <summary>The war rate of dues ends on the day of the realm's last peace, not at the next monthly review.</summary>
    [Fact]
    public void TheWarRateEndsOnTheDayOfThePeace()
    {
        Assert.True(w.Data.Defines.WarRateEndsWithPeace);
        var s = Make();
        var sim = s.Sim;
        foreach (int x in new[] { s.A, s.B }) sim.RealmOf(x).WarRate = true;
        MakeWilling(s);
        int day = sim.State.Day;
        Assert.True(sim.Execute(s.Offer).Ok); // both AI: accepted at once
        Assert.Null(sim.WarBetween(s.A, s.B));
        Assert.Equal(day, sim.State.Day);
        foreach (int x in new[] { s.A, s.B })
            if (!sim.AtWarAny(x)) Assert.False(sim.RealmOf(x).WarRate);
        Assert.Empty(sim.CheckInvariants());
    }

    /// <summary>
    /// Settled over their heads: the loyal holder who would not treat leaves the ceded land (it falls to the new crown's
    /// domain and he is landless); the one whose condition was refused comes over aggrieved, remembering it.
    /// </summary>
    [Fact]
    public void AHolderSettledOverHisHeadAnswersIt()
    {
        var s = Make();
        var sim = s.Sim;
        s.L1.Loyalty = sim.RR.LoyalLoyalty;
        Assert.True(sim.Execute(new InstructEnvoysCmd(s.A, -1, new[] { "exemption" }, -1)).Ok);
        MakeWilling(s);
        Assert.True(sim.Execute(s.Offer).Ok);
        var cs = Of(s);
        var c1 = cs.Single(c => c.Holder == s.L1.Id);
        var c2 = cs.Single(c => c.Holder == s.L2.Id);
        Assert.Equal(HolderAnswer.Left, c1.Answer);
        Assert.Equal(HolderAnswer.Aggrieved, c2.Answer);
        Ticks(sim, 1); // SyncHoldings: the change of liege
        Assert.False(s.L1.Alive && s.L1.Realm == s.A);
        Assert.Equal(-1, sim.State.Provinces[c1.Seat].Holder);
        Assert.Equal(s.A, sim.State.Provinces[c1.Seat].Owner);
        Assert.Equal(CommitmentStage.Void, c1.Stage);
        Assert.Equal(s.A, s.L2.Realm);
        Assert.Contains(s.L2.Memories, m => m.Reason.Contains("without his assent"));
        Assert.Contains(s.L2.Memories, m => m.Reason.StartsWith("Lost"));
        Assert.True(sim.State.Commitments!.Counts.Left >= 1);
        Assert.Empty(sim.CheckInvariants());
    }

    /// <summary>A holder who assented (the envoy bound his condition) comes over on his terms: no conquered lord's grievance.</summary>
    [Fact]
    public void AHolderWhoAssentedComesOverOnHisTerms()
    {
        var s = Make();
        var sim = s.Sim;
        Assert.True(sim.Execute(new InstructEnvoysCmd(s.A, -1, Array.Empty<string>(), -1)).Ok);
        sim.State.PlayerCountry = s.B;
        Assert.True(sim.Execute(s.Offer).Ok);
        var offer = sim.State.Offers.Single(o => o.To == s.B);
        Assert.True(sim.Execute(new RespondPeaceCmd(s.B, offer.Id, true)).Ok);
        Ticks(sim, 1);
        foreach (var c in Of(s))
        {
            Assert.Equal(HolderAnswer.OnTerms, c.Answer);
            Assert.True(CourtStep4Assented(c));
        }
        Assert.Equal(s.A, s.L1.Realm);
        Assert.DoesNotContain(s.L1.Memories, m => m.Reason.StartsWith("Conquered by") || m.Reason.Contains("without his assent"));
        Assert.Contains("exemption", s.L1.Privileges);
    }

    static bool CourtStep4Assented(Commitment c) => Simulation.Assented(c);

    /// <summary>
    /// Reparations promised: paid in monthly shares; paid in full the promise is kept, short at the term it is broken
    /// (a grievance that justifies a war, trust lost, and a broken promise between the two rulers on the record).
    /// </summary>
    [Fact]
    public void APromisedPaymentIsKeptOrBroken()
    {
        foreach (bool keep in new[] { true, false })
        {
            var s = Make();
            var sim = s.Sim;
            MakeWilling(s);
            double ceiling = sim.PromiseCeiling(s.B);
            Assert.True(ceiling > 1, $"ceiling {ceiling}");
            double promised = Math.Min(50, ceiling);
            var offer = new OfferPeaceCmd(s.A, s.War.Id, s.A, Array.Empty<int>(), 0, To: s.B, Promised: promised);
            var r = sim.Execute(offer);
            Assert.True(r.Ok, r.Text);
            Assert.Null(sim.WarBetween(s.A, s.B));
            var pay = sim.State.Commitments!.Open.Single(c => c.Kind == CommitmentKind.Payment);
            Assert.Equal(s.B, pay.From);
            Assert.Equal(s.A, pay.Grantor);
            int rulerA = sim.State.Countries[s.A].Ruler, rulerB = sim.State.Countries[s.B].Ruler;
            double trust = sim.Trust(s.B);
            if (keep) sim.State.Countries[s.B].Treasury += 10 * promised;
            else pay.Promised *= 1000; // a test device: far beyond what the payer can find in its term
            while (sim.State.Day < pay.Due)
            {
                if (!keep) sim.State.Countries[s.B].Treasury = 0;
                sim.Tick();
                if (!keep) sim.State.Countries[s.B].Treasury = 0;
            }
            Ticks(sim, 31);
            Assert.Equal(CommitmentStage.Collected, pay.Stage);
            var tie = new TieRecord { A = rulerA, B = rulerB, Kind = TieKind.Upbringing };
            var (kept, broken) = sim.PromisesOn(tie);
            if (keep)
            {
                Assert.True(pay.Broken < 0);
                Assert.Equal(promised, pay.Delivered, 6);
                Assert.Equal(1, kept);
                Assert.Equal((1, 0), sim.PaymentRecord(s.B));
            }
            else
            {
                Assert.True(pay.Broken >= 0);
                Assert.True(pay.Shortfall > 0.5);
                Assert.Equal(1, broken);
                Assert.Equal((0, 1), sim.PaymentRecord(s.B));
                Assert.True(sim.Trust(s.B) < trust);
                Assert.Contains(sim.State.Diplomacy.Grievances, g => g.From == s.A && g.Against == s.B && g.Kind == GrievanceKind.BrokePayment);
                Assert.True(sim.IsJustified(s.A, s.B, WarAimKind.Conquest, Array.Empty<int>()));
            }
        }
    }

    /// <summary>With commitments off, step 4's switches change nothing: the run hashes the same with them on and off.</summary>
    [Fact]
    public void StepFourSwitchesWithCommitmentsOffLeaveTheHashUnchanged()
    {
        Assert.False(w.Data.Defines.CourtCommitments);
        var on = Simulation.NewGame(w.Data, 3);
        var off = Simulation.NewGame(Step4Off, 3);
        Ticks(on, 400);
        Ticks(off, 400);
        Assert.Equal(SaveGame.StateHash(off.State), SaveGame.StateHash(on.State));
    }

    /// <summary>
    /// The growth term side by side on one state: after a cession over its holders' heads, the old rule counts it for
    /// every assessor, the new only for those with a stake (the giver; a guarantor of the giver); a cession the holder
    /// assented to is no quarrel of the guarantor's.
    /// </summary>
    [Fact]
    public void TheGrowthTermOldAndNewSideBySide()
    {
        foreach (bool assent in new[] { false, true })
        {
            var s = Make();
            var sim = s.Sim;
            int g = sim.State.Countries.Where(c => c.Alive && c.Id != s.A && c.Id != s.B && !sim.Allied(c.Id, s.A) && sim.OverlordOf(c.Id) != s.A && sim.OverlordOf(s.A) != c.Id)
                .Select(c => c.Id).First();
            sim.State.Diplomacy.Guarantees.Add(new Guarantee { Guarantor = g, Protected = s.B, Since = sim.State.Day });
            if (assent)
            {
                Assert.True(sim.Execute(new InstructEnvoysCmd(s.A, -1, Array.Empty<string>(), -1)).Ok);
                sim.State.PlayerCountry = s.B;
                Assert.True(sim.Execute(s.Offer).Ok);
                Assert.True(sim.Execute(new RespondPeaceCmd(s.B, sim.State.Offers.Single(o => o.To == s.B).Id, true)).Ok);
            }
            else
            {
                s.L1.Loyalty = sim.RR.LoyalLoyalty;
                s.L2.Loyalty = sim.RR.LoyalLoyalty;
                MakeWilling(s);
                Assert.True(sim.Execute(s.Offer).Ok);
            }
            Ticks(sim, 1);
            var giver = sim.GrowthBoth(s.B, s.A);
            var guarantor = sim.GrowthBoth(g, s.A);
            // An outsider: a realm with no stake in the land (not the giver, its guarantor, a claimant or a past owner).
            int other = sim.State.Countries.Where(c => c.Alive && c.Id != s.A && c.Id != s.B && c.Id != g)
                .Select(c => c.Id).First(c => sim.GrowthBoth(c, s.A) is { Stake: null } x && double.IsFinite(x.Old));
            var outsider = sim.GrowthBoth(other, s.A);
            Assert.True(giver.Old >= 6 && giver.New >= 6, $"giver {giver}");
            Assert.Equal("gave it up", giver.Stake);
            Assert.True(outsider.Old >= 6, $"outsider {outsider}");
            Assert.Equal(0, outsider.New);
            if (assent) { Assert.Equal(0, guarantor.New); Assert.Null(guarantor.Stake); }
            else { Assert.True(guarantor.New >= 6); Assert.Equal("guarantees the giver", guarantor.Stake); }
        }
    }
}
