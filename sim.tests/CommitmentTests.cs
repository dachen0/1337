using System.Text.Json;
using Sim.Data;
using Sim.State;
using Xunit.Abstractions;

namespace Sim.Tests;

/// <summary>
/// Court step 3 (sim/Systems/Commitments.cs; docs/design/court.md "Let the decision bind" and "What would disprove the
/// design?"): a holder's condition, the envoy's mandate, the court's answer, the signing and the first collection.
/// </summary>
[Collection("world")]
public class CommitmentTests
{
    readonly WorldFixture w;
    readonly ITestOutputHelper output;

    public CommitmentTests(WorldFixture fixture, ITestOutputHelper output) { w = fixture; this.output = output; }

    static Simulation Clone(Simulation sim) => SaveGame.Load(sim.Data, SaveGame.Serialize(sim), out _);

    /// <summary>
    /// A war of A on B, commitments on, two lords of B whose seats A will demand, each holding the exemption that A's
    /// custom lacks and not loyal enough to refuse to treat; A has a council of at least two (a chancellor and another).
    /// </summary>
    sealed record Scene(Simulation Sim, War War, int A, int B, Lord L1, Lord L2)
    {
        public PeaceTerms Terms => new(A, new[] { L1.Seat, L2.Seat });
        public OfferPeaceCmd Offer => new(A, War.Id, A, Terms.Provinces.ToArray(), 0, To: B);
    }

    Scene Make(ulong seed = 1)
    {
        var sim = Simulation.NewGame(w.Data, seed);
        sim.StartCommitments();
        foreach (int b in sim.State.Countries.Where(c => c.Alive).Select(c => c.Id))
        {
            var lords = sim.LordsOf(b).Select(id => sim.State.Realm.Lords[id])
                .Where(l => l.Alive && l.Seat >= 0 && sim.State.Provinces[l.Seat].Owner == b && sim.State.Provinces[l.Seat].Holder == l.Id && l.Seat != sim.State.Countries[b].Capital)
                .OrderBy(l => l.Id).Take(2).ToList();
            if (lords.Count < 2) continue;
            foreach (int a in sim.NeighborCountries(b).OrderBy(x => x))
            {
                if (sim.CannotDeclareWar(a, b) != null || sim.RealmType(a).Privileges.Contains("exemption")) continue;
                if (sim.Council(a).Count < 2 || sim.OfficeHolder(a, Office.Treasurer) == null) continue;
                Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
                var war = sim.WarBetween(a, b)!;
                foreach (var l in lords)
                {
                    if (!l.Privileges.Contains("exemption")) l.Privileges.Add("exemption");
                    l.Loyalty = 0;
                }
                return new Scene(sim, war, a, b, lords[0], lords[1]);
            }
        }
        throw new InvalidOperationException("No pair of realms for the scene");
    }

    /// <summary>Occupies B's land (not its capital) until it would accept the terms (deterministic: in province order).</summary>
    static void MakeWilling(Scene s)
    {
        var sim = s.Sim;
        s.War.BattleScore = sim.D.MaxBattleScore;
        foreach (int p in s.Terms.Provinces) sim.SetController(p, s.A);
        foreach (int p in sim.ProvincesOf(s.B).ToList())
        {
            if (sim.WeighPeace(s.B, s.War, s.A, s.Terms).Accept) return;
            if (p != sim.State.Countries[s.B].Capital) sim.SetController(p, s.A);
        }
        Assert.True(sim.WeighPeace(s.B, s.War, s.A, s.Terms).Accept);
    }

    static List<Commitment> Of(Scene s) => s.Sim.CommitmentsOf(Actor.Country(s.A)).OrderBy(c => c.Id).ToList();

    static void Ticks(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    static void ToCollection(Simulation sim, Commitment c)
    {
        while (sim.State.Day < c.Due) sim.Tick();
    }

    // ------------------------------------------------------------------ the switch

    /// <summary>Off (the default): the state hashes as on realism before court step 3 (hashes taken from realism at
    /// 97dc707 with the format version pinned, as the other golden hashes are), and nothing is saved.</summary>
    [Fact]
    public void HashUnchangedWithCommitmentsOff()
    {
        Assert.False(w.Data.Defines.CourtCommitments);
<<<<<<< HEAD
        var noWagesNoAssemblies = GameData.Load(PersonsTests.WithPersons(WorldFixture.WithDiseaseDefines(
            WorldFixture.WithFile(WorldFixture.WithDefines(w.Source, "{ \"wages_enabled\": false }"),
                "common/assemblies/99_test_off.json", WorldFixture.AssembliesOff),
            WorldFixture.RoundTwoOff), PersonsTests.Off)); // persons off too: a shadow whose records are hashed
        foreach (var (seed, start, after) in new[] { (2UL, "3AA6447EAD6AEEFD", "6455683119A73CBE"), (7UL, "6022C4913CF5E82E", "04189F5DA3A21B4E") })
        {
            // Wages, assemblies and disease round two off too: the pinned values are from before all three, which
            // are on by default and move every state (round two from day one, because the lesser epidemic is endemic).
=======
        // Know-how and armies by source (both on by default, both later than these pins) are switched off too: off, each leaves the state untouched.
        var noWagesNoAssemblies = GameData.Load(PersonsTests.WithPersons(WorldFixture.WithFile(WorldFixture.WithDefines(w.Source, "{ \"wages_enabled\": false, " + WorldFixture.LaterOff + " }"),
            "common/assemblies/99_test_off.json", WorldFixture.AssembliesOff), PersonsTests.Off)); // persons off too: a shadow whose records are hashed
        foreach (var (seed, start, after) in new[] { (2UL, "3AA6447EAD6AEEFD", "6455683119A73CBE"), (7UL, "6022C4913CF5E82E", "04189F5DA3A21B4E") })
        {
            // Wages, assemblies and armies by source off too: the pinned values are from before them, which are on by default and move
            // every state.
>>>>>>> main
            var sim = Simulation.NewGame(noWagesNoAssemblies, seed);
            Assert.False(sim.CommitmentsOn);
            sim.State.Version = 5;
            Assert.Equal(start, SaveGame.StateHash(sim.State));
            Ticks(sim, 3 * 365);
            sim.State.Version = 5;
            Assert.Equal(after, SaveGame.StateHash(sim.State));
            Assert.Null(sim.State.Commitments);
            Assert.DoesNotContain("\"Commitments\"", SaveGame.Serialize(sim));
        }
    }

    // ------------------------------------------------------------------ binding

    /// <summary>Within the mandate the envoy binds his crown; the title passes with the holder's assent, the confirmed
    /// privilege survives the change of liege, and the first collection is recorded once, the same after a save.</summary>
    [Fact]
    public void AnEnvoyWithinHisMandateBindsAndTheFirstCollectionIsRecordedOnce()
    {
        var s = Make();
        var sim = s.Sim;
        Assert.True(sim.Execute(new InstructEnvoysCmd(s.A, -1, Array.Empty<string>(), -1)).Ok);
        sim.State.PlayerCountry = s.B; // the receiver answers through its business, so the test can accept
        Assert.True(sim.Execute(s.Offer).Ok);
        var cs = Of(s);
        Assert.Equal(2, cs.Count);
        Assert.All(cs, c => Assert.Equal("exemption", c.Privilege));
        Assert.All(cs, c => Assert.Equal(CommitmentStage.Bound, c.Stage));
        Assert.All(cs, c => Assert.Equal(CommitmentBy.Envoy, c.By));
        Assert.All(cs, c => Assert.True(c.Promised > 0 && c.Expected > 0 && c.Without > c.Expected));
        var offer = sim.State.Offers.Single(o => o.To == s.B);
        Assert.True(sim.Execute(new RespondPeaceCmd(s.B, offer.Id, true)).Ok);
        Assert.All(cs, c => Assert.Equal(CommitmentStage.Settled, c.Stage));
        Ticks(sim, 1);
        Assert.Equal(s.A, s.L1.Realm);
        Assert.Contains("exemption", s.L1.Privileges); // ChangeLiege reset it to A's custom, and the confirmation kept it
        Assert.Contains("exemption", s.L2.Privileges);

        var c1 = cs[0];
        var copy = Clone(sim);
        ToCollection(sim, c1);
        ToCollection(copy, copy.CommitmentById(c1.Id)!);
        foreach (var x in new[] { sim, copy })
        {
            var c = x.CommitmentById(c1.Id)!;
            Assert.Equal(CommitmentStage.Collected, c.Stage);
            double delivered = c.Lands.Sum(p => x.CrownRevenue(p));
            Assert.Equal(delivered, c.Delivered, 9);
            Assert.Equal(Math.Max(0, c.Promised - c.Delivered), c.Shortfall, 9);
            Assert.Equal(c.Delivered - c.Expected, c.Variance.Sum(v => v.Value), 3);
        }
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(copy.State));
        int collected = sim.State.Commitments!.Counts.Collected, shorts = sim.State.Commitments.Counts.Short;
        var record = JsonSerializer.Serialize(sim.CommitmentById(c1.Id), new JsonSerializerOptions { IncludeFields = true });
        Ticks(sim, 70);
        Assert.Equal(collected, sim.State.Commitments.Counts.Collected); // collected once
        Assert.Equal(shorts, sim.State.Commitments.Counts.Short);         // a shortfall recorded once
        Assert.Equal(record, JsonSerializer.Serialize(sim.CommitmentById(c1.Id), new JsonSerializerOptions { IncludeFields = true }));
        Assert.Contains(sim.CommitmentsOf(Actor.Lord(s.L1.Id)), c => c.Id == c1.Id); // readable by party
        Assert.Empty(sim.CheckInvariants());
        output.WriteLine($"promised {c1.Promised:F3}, expected {c1.Expected:F3}, without {c1.Without:F3}, delivered {sim.CommitmentById(c1.Id)!.Delivered:F3}");
    }

    // ------------------------------------------------------------------ different envoy, same instructions

    /// <summary>Neither the chancellor nor a kinsman of the holder can grant a privilege the court reserved.</summary>
    [Fact]
    public void NeitherEnvoyCanGrantAReservedPrivilege()
    {
        foreach (bool kin in new[] { false, true })
        {
            var s = Make();
            var sim = s.Sim;
            var envoy = kin ? sim.Council(s.A).First(c => c.Id != sim.OfficeHolder(s.A, Office.Chancellor)!.Id) : sim.OfficeHolder(s.A, Office.Chancellor)!;
            if (kin) envoy.House = s.L1.House;
            Assert.True(sim.Execute(new InstructEnvoysCmd(s.A, envoy.Id, new[] { "exemption" }, -1)).Ok);
            sim.State.PlayerCountry = s.A; // the court's answer waits, so the referral can be seen
            Assert.True(sim.Execute(s.Offer).Ok);
            var cs = Of(s);
            Assert.Equal(2, cs.Count);
            Assert.All(cs, c => Assert.Equal(CommitmentStage.Referred, c.Stage));
            Assert.All(cs, c => Assert.Equal(envoy.Id, c.Envoy));
            Assert.All(cs, c => Assert.Contains("reserved", c.Why));
            Assert.Equal(kin, cs.Any(c => c.Kin));
            Assert.Equal(2, sim.OpenBusiness(s.A).Count(i => i.Kind == HolderTermsKind.Key));
            Assert.True(sim.MissionById(cs[0].Mission)!.Held); // the receiver waits for the court's reply
        }
    }

    /// <summary>With a limit that one confirmation fills, the envoy's kinsman is heard first and confirmed; another
    /// envoy with the same instructions hears the holders in the order of the terms.</summary>
    [Fact]
    public void KinshipChangesWhichOfferArrivesFirst()
    {
        var probe = Make();
        Assert.True(probe.Sim.Execute(new InstructEnvoysCmd(probe.A, -1, Array.Empty<string>(), -1)).Ok);
        probe.Sim.Execute(probe.Offer); // accepted or refused, the holders have spoken
        var heard = Of(probe);
        double f1 = heard.Single(c => c.Holder == probe.L1.Id).Without - heard.Single(c => c.Holder == probe.L1.Id).Expected;
        double f2 = heard.Single(c => c.Holder == probe.L2.Id).Without - heard.Single(c => c.Holder == probe.L2.Id).Expected;
        double limit = Math.Max(f1, f2) * 1.001;
        Assert.True(limit < f1 + f2);

        int Bound(bool kin)
        {
            var s = Make();
            var sim = s.Sim;
            var other = sim.Council(s.A).First(c => c.Id != sim.OfficeHolder(s.A, Office.Chancellor)!.Id);
            if (kin) other.House = s.L2.House;
            Assert.True(sim.Execute(new InstructEnvoysCmd(s.A, other.Id, Array.Empty<string>(), limit)).Ok);
            sim.State.PlayerCountry = s.A;
            Assert.True(sim.Execute(s.Offer).Ok);
            var cs = Of(s);
            Assert.Single(cs, c => c.Stage == CommitmentStage.Bound);
            Assert.Single(cs, c => c.Stage == CommitmentStage.Referred && c.Why.Contains("may give up"));
            return cs.Single(c => c.Stage == CommitmentStage.Bound).Holder;
        }
        var p = Make();
        Assert.Equal(p.L1.Id, Bound(kin: false)); // terms order: the first seat named
        Assert.Equal(p.L2.Id, Bound(kin: true));  // his kinsman's message reached the envoy first
    }

    /// <summary>A dispatch widening the mandate after the envoy referred a condition does not decide it; one narrowing
    /// it after he bound his crown does not unbind it.</summary>
    [Fact]
    public void ALateDispatchCannotAffectYesterdaysDecision()
    {
        var s = Make();
        var sim = s.Sim;
        Assert.True(sim.Execute(new InstructEnvoysCmd(s.A, -1, new[] { "exemption" }, -1)).Ok);
        sim.State.PlayerCountry = s.A;
        Assert.True(sim.Execute(s.Offer).Ok);
        Ticks(sim, 1);
        Assert.True(sim.Execute(new InstructEnvoysCmd(s.A, -1, Array.Empty<string>(), -1)).Ok);
        Ticks(sim, 1);
        var cs = Of(s);
        Assert.All(cs, c => Assert.Equal(CommitmentStage.Referred, c.Stage));
        Assert.Contains("exemption", sim.MissionById(cs[0].Mission)!.Reserved); // the mandate he carried

        var t = Make();
        Assert.True(t.Sim.Execute(new InstructEnvoysCmd(t.A, -1, Array.Empty<string>(), -1)).Ok);
        t.Sim.State.PlayerCountry = t.B;
        Assert.True(t.Sim.Execute(t.Offer).Ok);
        Ticks(t.Sim, 1);
        Assert.True(t.Sim.Execute(new InstructEnvoysCmd(t.A, -1, new[] { "exemption" }, 0)).Ok);
        Ticks(t.Sim, 1);
        Assert.All(Of(t), c => Assert.Equal(CommitmentStage.Bound, c.Stage));
    }

    /// <summary>The envoy who bound the crown dies before the signing: his pledge stays on the books and is honoured.</summary>
    [Fact]
    public void RemovingAMinisterLeavesAValidPledge()
    {
        var s = Make();
        var sim = s.Sim;
        var envoy = sim.OfficeHolder(s.A, Office.Chancellor)!;
        Assert.True(sim.Execute(new InstructEnvoysCmd(s.A, envoy.Id, Array.Empty<string>(), -1)).Ok);
        sim.State.PlayerCountry = s.B;
        Assert.True(sim.Execute(s.Offer).Ok);
        Assert.All(Of(s), c => Assert.Equal(CommitmentStage.Bound, c.Stage));
        sim.Kill(envoy, DeathCause.Natural); // gone from the council (the office passes to another)
        Assert.NotEqual(envoy.Id, sim.OfficeHolder(s.A, Office.Chancellor)?.Id);
        Ticks(sim, 2);
        Assert.True(sim.Execute(new RespondPeaceCmd(s.B, sim.State.Offers.Single(o => o.To == s.B).Id, true)).Ok);
        Assert.All(Of(s), c => Assert.Equal(CommitmentStage.Settled, c.Stage));
        Ticks(sim, 1);
        Assert.Contains("exemption", s.L1.Privileges);
    }

    // ------------------------------------------------------------------ same offer, different cash timing

    /// <summary>
    /// The court's answer to the same referred condition turns on when its debt falls due: if the payment can be met
    /// only with the holder's promised dues it confirms; with no payment due it refuses (the exemption halves his dues).
    /// The choice is the same after a save and load.
    /// </summary>
    [Fact]
    public void SameOfferDifferentCashTiming()
    {
        bool? Answer(bool loanDue, bool reload)
        {
            var s = Make();
            var sim = s.Sim;
            var a = sim.State.Countries[s.A];
            a.Finance.Loans.Clear();
            Assert.True(sim.Execute(new InstructEnvoysCmd(s.A, -1, new[] { "exemption" }, -1)).Ok);
            if (loanDue)
            {
                // Probe the treasurer's reckoning on a copy, then put a loan falling due that only the holders' promised dues cover.
                var probe = Clone(sim);
                probe.State.PlayerCountry = s.A;
                var pa = probe.State.Countries[s.A];
                pa.Finance.Loans.Add(new Loan { Id = 900, Principal = 1, Rate = 0.1, Taken = probe.State.Day, Due = probe.State.Day + 70 });
                Assert.True(probe.Execute(s.Offer).Ok);
                var c0 = probe.CommitmentsOf(Actor.Country(s.A)).First();
                Assert.True(c0.Need >= 0 && c0.CashWith > c0.CashWithout);
                double gap = c0.CashWith - c0.CashWithout;
                double principal = 1 + (c0.CashWithout - c0.Need) + gap / 2; // between the two
                Assert.True(principal > 0);
                a.Finance.Loans.Add(new Loan { Id = 900, Principal = principal, Rate = 0.1, Taken = sim.State.Day, Due = sim.State.Day + 70 });
            }
            sim.State.PlayerCountry = s.A;
            Assert.True(sim.Execute(s.Offer).Ok);
            if (reload) sim = Clone(sim);
            var c = sim.CommitmentsOf(Actor.Country(s.A)).First(x => x.Holder == s.L1.Id);
            var it = sim.OpenBusiness(s.A).First(i => i.Kind == HolderTermsKind.Key && i.Int(0) == c.Id);
            var kind = sim.KindOf(it);
            var why = new Breakdown();
            double v = kind.Interest(sim, it, why);
            output.WriteLine($"loan due {loanDue}, reload {reload}: interest {v:F2}; " + string.Join("; ", why.Lines.Select(l => $"{l.Label} {l.Value:F2}")));
            return kind.ChooseForAi(sim, it) == kind.Yes;
        }
        Assert.True(Answer(loanDue: true, reload: false));
        Assert.False(Answer(loanDue: false, reload: false));
        Assert.True(Answer(loanDue: true, reload: true));
        Assert.False(Answer(loanDue: false, reload: true));
    }

    // ------------------------------------------------------------------ over the holder's head

    /// <summary>A loyal holder will not treat, a refused one gets nothing: the title passes all the same, his
    /// privileges reset to the new custom, and his dues are unsecured (nothing promised, still collected).</summary>
    [Fact]
    public void TheSovereignsCanSettleOverTheHoldersHead()
    {
        var s = Make();
        var sim = s.Sim;
        s.L1.Loyalty = sim.RR.LoyalLoyalty;
        Assert.True(sim.Execute(new InstructEnvoysCmd(s.A, -1, new[] { "exemption" }, -1)).Ok);
        MakeWilling(s);
        Assert.True(sim.Execute(s.Offer).Ok); // both AI: the court answers at once (refuses: no payment needs his dues), the receiver accepts
        var cs = Of(s);
        Assert.Equal(CommitmentStage.Unsecured, cs.Single(c => c.Holder == s.L1.Id).Stage);
        Assert.Contains("would not treat", cs.Single(c => c.Holder == s.L1.Id).Why);
        var c2 = cs.Single(c => c.Holder == s.L2.Id);
        Assert.Equal(CommitmentStage.Unsecured, c2.Stage);
        Assert.Contains("refused", c2.Why);
        Assert.All(cs, c => Assert.Equal(0, c.Promised));
        Assert.Equal(s.A, sim.State.Provinces[s.L1.Seat].Owner);
        Ticks(sim, 1);
        Assert.DoesNotContain("exemption", s.L1.Privileges);
        Assert.Equal(sim.RealmType(s.A).Privileges.OrderBy(x => x), s.L2.Privileges.OrderBy(x => x));
        ToCollection(sim, c2);
        Assert.Equal(CommitmentStage.Collected, c2.Stage);
        Assert.True(c2.Delivered > 0);
        Assert.Equal(0, c2.Shortfall);
    }

    /// <summary>A seat that changes hands again before the first collection makes the commitment void at delivery.</summary>
    [Fact]
    public void ACommitmentIsRevalidatedAtDelivery()
    {
        var s = Make();
        var sim = s.Sim;
        Assert.True(sim.Execute(new InstructEnvoysCmd(s.A, -1, Array.Empty<string>(), -1)).Ok);
        sim.State.PlayerCountry = s.B;
        Assert.True(sim.Execute(s.Offer).Ok);
        Assert.True(sim.Execute(new RespondPeaceCmd(s.B, sim.State.Offers.Single(o => o.To == s.B).Id, true)).Ok);
        var c1 = Of(s).Single(c => c.Holder == s.L1.Id);
        Assert.Equal(CommitmentStage.Settled, c1.Stage);
        int third = sim.State.Countries.First(c => c.Alive && c.Id != s.A && c.Id != s.B).Id;
        sim.TransferProvince(s.L1.Seat, third);
        ToCollection(sim, c1);
        Assert.Equal(CommitmentStage.Void, c1.Stage);
        Assert.Contains("changed hands again", c1.Why);
        Assert.Equal(CommitmentStage.Collected, Of(s).Single(c => c.Holder == s.L2.Id).Stage);
    }

    // ------------------------------------------------------------------ one decision for every court

    /// <summary>
    /// The player sending the same instructions as an AI court gets the same execution: a referred condition waits for
    /// the player's answer (the receiver waits too); answered the same day as the AI answers, everything that follows is
    /// the same. Saving while the answer is pending and resuming changes nothing.
    /// </summary>
    [Fact]
    public void PlayerAndAiSendingTheSameInstructionsGetTheSameExecution()
    {
        string Run(bool player, bool save)
        {
            var s = Make();
            var sim = s.Sim;
            Assert.True(sim.Execute(new InstructEnvoysCmd(s.A, -1, new[] { "exemption" }, -1)).Ok);
            MakeWilling(s);
            if (player) sim.State.PlayerCountry = s.A;
            Assert.True(sim.Execute(s.Offer).Ok);
            if (player)
            {
                Assert.True(sim.MissionById(Of(s)[0].Mission)!.Held);
                Assert.Equal(s.B, sim.State.Provinces[s.L1.Seat].Owner); // the receiver has not answered yet
                if (save) { sim = Clone(sim); s = s with { Sim = sim }; }
                foreach (var it in sim.OpenBusiness(s.A).Where(i => i.Kind == HolderTermsKind.Key).ToList())
                {
                    var kind = sim.KindOf(it);
                    Assert.True(sim.Execute(new AnswerBusinessCmd(s.A, it.Id, kind.ChooseForAi(sim, it))).Ok);
                }
                sim.State.PlayerCountry = -1;
            }
            Ticks(sim, 40);
            var cs = sim.CommitmentsOf(Actor.Country(s.A)).OrderBy(c => c.Id)
                .Select(c => $"{c.Holder} {c.Privilege} {c.Stage} {c.By} {c.Promised:F6} {c.Expected:F6} {c.Delivered:F6} {c.Signed} {c.Due}");
            var owners = string.Join(",", sim.State.Provinces.Select(p => p.Owner));
            var privileges = string.Join("|", sim.State.Realm.Lords.Select(l => string.Join("+", l.Privileges)));
            return string.Join("\n", cs) + "\n" + owners + "\n" + privileges + "\n" + sim.State.Countries[s.A].Treasury.ToString("F6");
        }
        string ai = Run(player: false, save: false);
        Assert.Equal(ai, Run(player: true, save: false));
        Assert.Equal(ai, Run(player: true, save: true));
        output.WriteLine(ai.Split('\n')[0]);
    }

    /// <summary>AI peace offers answered through the queue (the AI's choice on arrival) equal the direct path with commitments on.</summary>
    [Fact]
    public void AiThroughTheQueueEqualsTheDirectPathWithCommitments()
    {
        const int days = 8 * 365;
        // The first of these seeds in which a holder speaks within eight years (which seed that is moves whenever
        // another system changes the course of the wars).
        Simulation? direct = null, routed = null;
        foreach (ulong seed in new ulong[] { 11, 12, 13, 14, 15, 16 })
        {
            direct = Simulation.NewGame(w.Data, seed);
            routed = Simulation.NewGame(w.Data, seed);
            direct.StartCommitments();
            routed.StartCommitments();
            routed.Business.RouteAi.Add(PeaceOfferKind.Key);
            routed.Business.RouteAi.Add(HolderTermsKind.Key);
            for (int d = 0; d < days; d++) { direct.Tick(); routed.Tick(); }
            if (direct.State.Commitments!.Counts.Heard > 0) break;
        }
        Assert.True(direct!.State.Commitments!.Counts.Heard > 0, "no holder spoke in eight years on any of six seeds");
        static string Normal(Simulation s)
        {
            var st = s.State;
            var (business, chronicle, offers) = (st.Business, st.Chronicle, st.NextOfferId);
            st.Business = null;
            st.Chronicle = new Chronicle();
            st.NextOfferId = 0;
            try { return SaveGame.StateHash(st); }
            finally { st.Business = business; st.Chronicle = chronicle; st.NextOfferId = offers; }
        }
        Assert.Equal(Normal(direct), Normal(routed!));
        var k = direct.State.Commitments.Counts;
        output.WriteLine($"heard {k.Heard}, declined {k.Declined}, envoy {k.EnvoyBound}, referred {k.Referred}, confirmed {k.CourtConfirmed}, refused {k.CourtRefused}, settled {k.Settled}, over the head {k.OverHead}, collected {k.Collected}");
    }

    /// <summary>The peace weighing is one function: the panel's interest has the sign of the AI's answer, for every offer in a run.</summary>
    [Fact]
    public void OneWeighingForEveryAnswer()
    {
        var sim = Simulation.NewGame(w.Data, 4);
        int checkedOffers = 0;
        for (int d = 0; d < 3 * 365; d++)
        {
            sim.Tick();
            foreach (var war in sim.State.Wars.Take(3))
            {
                int a = war.Attacker, b = war.Defender;
                foreach (var t in new[] { PeaceTerms.White(a), new PeaceTerms(a, sim.ProvincesOf(b).Take(1).ToArray()) })
                {
                    if (sim.CannotOfferPeace(a, war, b, t) != null) continue;
                    var x = sim.WeighPeace(b, war, a, t, new Breakdown());
                    Assert.Equal(sim.EvaluatePeace(b, war, a, t, out var reason), x.Accept);
                    Assert.Equal(reason, x.Reason);
                    Assert.Equal(x.Accept, x.Interest >= 0);
                    checkedOffers++;
                }
            }
            if (checkedOffers > 200) break;
        }
        Assert.True(checkedOffers > 0);
    }
}
