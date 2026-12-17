using System.Text.Json;
using Sim.State;

namespace Sim.Tests;

/// <summary>The realm's business (Business.cs): the life of an item, previews, saves, delegation, the AI path, alerts.</summary>
[Collection("world")]
public class BusinessTests
{
    readonly WorldFixture w;

    public BusinessTests(WorldFixture fixture) { w = fixture; }

    Simulation NewSim(ulong seed = 1) => Simulation.NewGame(w.Data, seed);

    static void Days(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    /// <summary>A neighbour (AI) declares war on the player's realm.</summary>
    static (int Ai, int Player, War War) WarOnPlayer(Simulation sim)
    {
        int a = sim.State.Countries.First(c => c.Alive && sim.NeighborCountries(c.Id).Count > 0 && sim.ProvincesOf(c.Id).Count > 1).Id;
        int b = sim.NeighborCountries(a)[0];
        sim.State.PlayerCountry = b;
        Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
        return (a, b, sim.WarBetween(a, b)!);
    }

    static BusinessItem OfferWhitePeace(Simulation sim, int from, War war)
    {
        Assert.True(sim.Execute(new OfferPeaceCmd(from, war.Id, from, Array.Empty<int>(), 0)).Ok);
        return sim.Business.Open.Last(i => i.Kind == PeaceOfferKind.Key);
    }

    static string Json(IEnumerable<Command> cmds) => string.Join("\n", cmds.Select(c => c.GetType().Name + JsonSerializer.Serialize(c, c.GetType())));

    // ------------------------------------------------------------------ the life of an item

    [Fact]
    public void PeaceOfferToThePlayerBecomesBusinessAndIsAnswered()
    {
        var sim = NewSim(6);
        var (a, b, war) = WarOnPlayer(sim);
        var it = OfferWhitePeace(sim, a, war);
        Assert.Equal(BusinessStatus.Open, it.Status);
        Assert.Equal(b, it.To);
        Assert.Equal(Actor.Country(a), it.From);
        Assert.Equal(sim.State.Day, it.Arrives);
        Assert.Equal(it.Arrives + sim.D.OfferExpiryDays, it.Lapses);
        Assert.Contains(sim.OpenBusiness(b), x => x.Id == it.Id);
        Assert.Contains(sim.BusinessArrivals, x => x.Item == it.Id && x.Severity == Severity.Important);
        Assert.False(string.IsNullOrEmpty(it.Title));
        Assert.DoesNotContain(".", it.Title[..^1]); // a filled template, not a key
        Assert.NotEmpty(sim.BusinessReasons(it).Lines);

        // Answering runs exactly the previewed commands.
        var kind = sim.KindOf(it);
        var preview = sim.PreviewBusiness(it, kind.Yes);
        Assert.Null(preview.Blocked);
        Assert.Single(preview.Commands);
        Assert.True(sim.Execute(new AnswerBusinessCmd(b, it.Id, kind.Yes)).Ok);
        Assert.Equal(Json(preview.Commands.Select(p => p.Command)), Json(sim.LastBusinessCommands));
        Assert.False(sim.AtWar(a, b));
        Assert.Equal(BusinessStatus.Answered, it.Status);
        Assert.Equal(AnsweredBy.Ruler, it.By);
        Assert.Equal(kind.Yes, it.Answer);
        Assert.Contains(sim.BusinessHistoryOf(b), x => x.Id == it.Id);
        Assert.Contains(sim.State.Chronicle.Entries, e => e.Kind == "business" && e.Text.Contains(it.Title));
        Assert.Empty(sim.CheckInvariants());
        // It cannot be answered twice.
        Assert.False(sim.Execute(new AnswerBusinessCmd(b, it.Id, kind.No)).Ok);
    }

    [Fact]
    public void UnansweredOfferLapsesWithItsLapseOption()
    {
        var sim = NewSim(6);
        var (a, b, war) = WarOnPlayer(sim);
        var it = OfferWhitePeace(sim, a, war);
        int lapses = it.Lapses;
        while (sim.State.Day < lapses && it.Status == BusinessStatus.Open) sim.Tick();
        Assert.True(it.Status is BusinessStatus.Lapsed or BusinessStatus.Withdrawn, $"status {it.Status}");
        if (it.Status == BusinessStatus.Lapsed)
        {
            Assert.Equal(lapses, it.Closed);
            Assert.Equal(sim.KindOf(it).LapseOption, it.Answer);
            Assert.Equal(AnsweredBy.Silence, it.By);
            Assert.DoesNotContain(sim.State.Offers, o => o.Id == it.Int(0));
        }
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void ItemIsWithdrawnWhenTheWarEnds()
    {
        var sim = NewSim(6);
        var (a, b, war) = WarOnPlayer(sim);
        var it = OfferWhitePeace(sim, a, war);
        // The war ends by another road: the player offers a white peace, which the AI accepts or not; force it.
        sim.ApplyPeace(war, b, a, PeaceTerms.White(b));
        Assert.Null(sim.FindWar(war.Id));
        sim.Tick();
        Assert.Equal(BusinessStatus.Withdrawn, it.Status);
        Assert.Equal("The war is over", it.Outcome);
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void AnsweringTheRecordDirectlyClosesTheItem()
    {
        var sim = NewSim(6);
        var (a, b, war) = WarOnPlayer(sim);
        var it = OfferWhitePeace(sim, a, war);
        Assert.True(sim.Execute(new RespondPeaceCmd(b, it.Int(0), false)).Ok);
        Assert.Equal(BusinessStatus.Answered, it.Status);
        Assert.Equal(sim.KindOf(it).No, it.Answer);
    }

    [Fact]
    public void CallToArmsIsBusinessAndLapsesAsARefusal()
    {
        var sim = NewSim(4);
        // A player realm allied to a realm that is attacked.
        int a = -1, b = -1, c = -1;
        foreach (var ca in sim.State.Countries)
        {
            var na = sim.Neighbours(ca.Id);
            foreach (int x in na)
            foreach (int y in na)
                if (x != y && a < 0 && !sim.AreNeighbours(x, y)) { a = ca.Id; b = x; c = y; }
        }
        Assert.True(a >= 0);
        sim.State.PlayerCountry = c;
        sim.FormAlliance(a, c, AllianceKind.Defensive);
        Assert.True(sim.Execute(new DeclareWarCmd(b, a)).Ok);
        var it = Assert.Single(sim.OpenBusiness(c), i => i.Kind == CallToArmsKind.Key);
        Assert.Equal(a, it.Int(1));
        var kind = sim.KindOf(it);
        var join = sim.PreviewBusiness(it, kind.Yes);
        var refuse = sim.PreviewBusiness(it, kind.No);
        Assert.Contains(join.Commands, p => p.Breakdown!.Lines.Any(l => l.Value > 0));
        Assert.Contains(refuse.Commands, p => p.Breakdown!.Lines.Any(l => l.Value < 0));
        double interest = sim.BusinessInterest(it, new Breakdown());
        Assert.True(double.IsFinite(interest));
        double trust = sim.Trust(c);
        while (it.Status == BusinessStatus.Open && sim.State.Day <= it.Lapses) sim.Tick();
        if (it.Status == BusinessStatus.Lapsed)
        {
            Assert.Equal(kind.No, it.Answer);
            Assert.DoesNotContain(sim.State.Diplomacy.Calls, x => x.Called == c);
            Assert.True(sim.Trust(c) < trust);
            Assert.Contains(sim.Messages, m => m.Text.Contains("no answer came"));
        }
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ proposals (diplomacy's offer records)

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

    [Fact]
    public void ProposalToThePlayerIsBusinessAndAnsweredAsPreviewed()
    {
        var sim = NewSim(19);
        var (a, b, _) = Three(sim);
        sim.State.PlayerCountry = a;
        Assert.True(sim.Execute(new ProposeAllianceCmd(b, a, AllianceKind.Defensive)).Ok);
        var p = Assert.Single(sim.State.Diplomacy.Proposals);
        var it = Assert.Single(sim.OpenBusiness(a), i => i.Kind == ProposalOfferKind.Key);
        Assert.Equal(p.Id, it.Int(0));
        Assert.Equal(Actor.Country(b), it.From);
        Assert.Equal(p.Until, it.Lapses);
        Assert.Contains("alliance", it.Title);
        Assert.Equal(sim.ProposalReasons(p).Lines.Count, sim.BusinessReasons(it).Lines.Count);
        Assert.True(double.IsFinite(sim.BusinessInterest(it, new Breakdown())));
        var kind = sim.KindOf(it);
        var preview = sim.PreviewBusiness(it, kind.Yes);
        Assert.Null(preview.Blocked);
        Assert.True(sim.Execute(new AnswerBusinessCmd(a, it.Id, kind.Yes)).Ok);
        Assert.Equal(Json(preview.Commands.Select(c => c.Command)), Json(sim.LastBusinessCommands));
        Assert.NotNull(sim.AllianceBetween(a, b));
        Assert.Empty(sim.State.Diplomacy.Proposals);
        Assert.Equal(BusinessStatus.Answered, it.Status);
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void ProposalAnsweredDirectlyOrUnansweredClosesTheItem()
    {
        var sim = NewSim(19);
        var (a, b, c) = Three(sim);
        sim.State.PlayerCountry = a;
        // Refused in the diplomacy panel: the item is answered, by the ruler.
        Assert.True(sim.Execute(new RequestGuaranteeCmd(c, a)).Ok);
        var it = Assert.Single(sim.OpenBusiness(a), i => i.Kind == ProposalOfferKind.Key);
        Assert.True(sim.Execute(new AnswerProposalCmd(a, it.Int(0), false)).Ok);
        Assert.Equal(BusinessStatus.Answered, it.Status);
        Assert.Equal(sim.KindOf(it).No, it.Answer);
        // Unanswered: it lapses as a refusal on the proposal's own day, and the record goes with it.
        Assert.True(sim.Execute(new ProposeAllianceCmd(b, a, AllianceKind.Defensive)).Ok);
        var next = Assert.Single(sim.OpenBusiness(a), i => i.Kind == ProposalOfferKind.Key);
        while (next.Status == BusinessStatus.Open && sim.State.Day <= next.Lapses) sim.Tick();
        Assert.True(next.Status is BusinessStatus.Lapsed or BusinessStatus.Withdrawn);
        if (next.Status == BusinessStatus.Lapsed) Assert.Equal(sim.KindOf(next).No, next.Answer);
        Assert.DoesNotContain(sim.State.Diplomacy.Proposals, x => x.Id == next.Int(0));
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ loans

    static (Simulation Sim, int Country, Loan Loan) LoanThatWillNotRenew(WorldFixture w)
    {
        var sim = Simulation.NewGame(w.Data, 5);
        int c = sim.State.Countries.First(x => x.Alive && sim.ProvincesOf(x.Id).Count > 2).Id;
        sim.State.PlayerCountry = c;
        // A banker's loan from a town with no bank: the bankers there cannot renew it.
        int home = sim.ProvincesOf(c).First(p => sim.State.Finance.Banks.All(bk => bk.Province != p));
        var l = new Loan { Id = sim.State.Finance.NextLoanId++, Lender = LenderKind.Bankers, Home = home, Principal = 40, Rate = 0.1, Taken = sim.State.Day, Due = sim.State.Day + 70 };
        sim.C(c).Finance.Loans.Add(l);
        Assert.False(sim.LenderWillRenew(c, l));
        return (sim, c, l);
    }

    [Fact]
    public void LoanFallingDueIsRaisedMonthlyAndSettledAsPreviewed()
    {
        var (sim, c, l) = LoanThatWillNotRenew(w);
        while (sim.Business.Open.All(i => i.Kind != LoanDueKind.Key) && sim.State.Day < l.Due) sim.Tick();
        var it = Assert.Single(sim.OpenBusiness(c), i => i.Kind == LoanDueKind.Key);
        Assert.Equal(l.Id, it.Int(0));
        Assert.Equal(l.Due, it.Lapses);
        Assert.Contains(sim.Alerts(c), x => x.Kind == "loan_due" && x.Subject == new AlertSubject(SubjectKind.Loan, l.Id));
        // Only one item for the loan, however many months pass.
        sim.Tick();
        Assert.Single(sim.OpenBusiness(c), i => i.Kind == LoanDueKind.Key);

        sim.C(c).Treasury = 1000;
        var kind = sim.KindOf(it);
        var preview = sim.PreviewBusiness(it, kind.Yes);
        Assert.Null(preview.Blocked);
        // 40 lent; with money on a banker's loan is in silver, so its principal in gold moves with the realm's silver prices.
        double principal = l.Principal;
        Assert.InRange(principal, 39, 41);
        Assert.Equal(principal, preview.Cost!.Value, 3);
        Assert.True(sim.Execute(new AnswerBusinessCmd(c, it.Id, kind.Yes)).Ok);
        Assert.Equal(Json(preview.Commands.Select(p => p.Command)), Json(sim.LastBusinessCommands));
        Assert.DoesNotContain(sim.C(c).Finance.Loans, x => x.Id == l.Id);
        Assert.Equal(1000 - principal, sim.C(c).Treasury, 3);
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void SettlingWithAnEmptyTreasuryBorrowsFromAnotherLenderFirst()
    {
        var (sim, c, l) = LoanThatWillNotRenew(w);
        while (sim.Business.Open.All(i => i.Kind != LoanDueKind.Key) && sim.State.Day < l.Due) sim.Tick();
        var it = Assert.Single(sim.OpenBusiness(c), i => i.Kind == LoanDueKind.Key);
        sim.C(c).Treasury = 0;
        var kind = sim.KindOf(it);
        var plan = LoanDueKind.Plan(sim, it);
        var preview = sim.PreviewBusiness(it, kind.Yes);
        if (plan.Lender == null)
        {
            Assert.NotNull(preview.Blocked);
            Assert.False(sim.Execute(new AnswerBusinessCmd(c, it.Id, kind.Yes)).Ok);
            Assert.Equal(BusinessStatus.Open, it.Status);
            return;
        }
        Assert.Equal(2, preview.Commands.Count);
        Assert.IsType<BorrowCmd>(preview.Commands[0].Command);
        Assert.True(sim.Execute(new AnswerBusinessCmd(c, it.Id, kind.Yes)).Ok, preview.Blocked);
        Assert.Equal(Json(preview.Commands.Select(p => p.Command)), Json(sim.LastBusinessCommands));
        Assert.DoesNotContain(sim.C(c).Finance.Loans, x => x.Id == l.Id);
    }

    // ------------------------------------------------------------------ the realm: fallen lands

    /// <summary>Lands fall to the player's crown (RealmCrown.Patronage, private: called as the realm system does).</summary>
    static (Simulation Sim, int Country, int Province) LandsFallToThePlayer(WorldFixture w)
    {
        var sim = Simulation.NewGame(w.Data, 4);
        foreach (var c in sim.State.Countries)
        {
            if (!c.Alive || sim.LordsOf(c.Id).Count == 0) continue;
            sim.State.PlayerCountry = c.Id;
            int p = sim.ProvincesOf(c.Id).FirstOrDefault(x => x != c.Capital && sim.State.Provinces[x].Holder < 0 && sim.CannotGrant(c.Id, x, -1) == null, -1);
            if (p < 0)
            {
                // All given out: take back one province of a lord with several (which leaves it in the domain).
                var lord = sim.LordsOf(c.Id).Select(id => sim.State.Realm.Lords[id]).FirstOrDefault(l => sim.HoldingsOf(l.Id).Count > 1);
                if (lord == null) continue;
                p = sim.HoldingsOf(lord.Id).First(x => x != lord.Seat);
                if (!sim.Execute(new ConfiscateCmd(c.Id, lord.Id, p)).Ok || sim.CannotGrant(c.Id, p, -1) != null) continue;
            }
            typeof(Simulation).GetMethod("Patronage", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .Invoke(sim, new object[] { c.Id, new List<int> { p }, "House Test", true });
            return (sim, c.Id, p);
        }
        throw new InvalidOperationException("no realm with lords and land to give");
    }

    [Fact]
    public void FallenLandsAreGrantedOutAsPreviewed()
    {
        var (sim, c, p) = LandsFallToThePlayer(w);
        var it = Assert.Single(sim.OpenBusiness(c), i => i.Kind == FallenLandsKind.Key);
        Assert.Equal(new[] { p }, it.Ints);
        Assert.Equal(ActorKind.Lord, it.From.Kind);
        var kind = sim.KindOf(it);
        var preview = sim.PreviewBusiness(it, kind.Yes);
        Assert.Null(preview.Blocked);
        Assert.IsType<GrantProvinceCmd>(Assert.Single(preview.Commands).Command);
        Assert.True(sim.Execute(new AnswerBusinessCmd(c, it.Id, kind.Yes)).Ok);
        Assert.Equal(Json(preview.Commands.Select(x => x.Command)), Json(sim.LastBusinessCommands));
        Assert.True(sim.State.Provinces[p].Holder >= 0);
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void FallenLandsUnansweredAreKept()
    {
        var (sim, c, p) = LandsFallToThePlayer(w);
        var it = Assert.Single(sim.OpenBusiness(c), i => i.Kind == FallenLandsKind.Key);
        int kept = sim.RealmOf(c).Kept;
        while (it.Status == BusinessStatus.Open) sim.Tick();
        if (it.Status != BusinessStatus.Lapsed) return; // the land was lost or granted meanwhile
        Assert.Equal(sim.KindOf(it).No, it.Answer);
        Assert.Equal(kept + 1, sim.RealmOf(c).Kept);
        Assert.True(sim.State.Provinces[p].Holder < 0);
    }

    // ------------------------------------------------------------------ saves and determinism

    [Fact]
    public void OpenItemsSurviveSaveAndLoad()
    {
        var sim = NewSim(6);
        var (a, b, war) = WarOnPlayer(sim);
        var it = OfferWhitePeace(sim, a, war);
        Assert.True(sim.Execute(new DelegateBusinessCmd(b, CallToArmsKind.Key, DelegateTo.Office, Office.Marshal, Instruction: Instruction.AlwaysRefuse)).Ok);
        var json = SaveGame.Serialize(sim);
        Assert.Contains("\"Business\"", json);
        var loaded = SaveGame.Load(w.Data, json, out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
        var again = loaded.FindBusiness(it.Id)!;
        Assert.Equal(BusinessStatus.Open, again.Status);
        Assert.Equal(it.Title, again.Title);
        Assert.Equal(Instruction.AlwaysRefuse, loaded.DelegationOf(b, CallToArmsKind.Key)!.Instruction);
        Days(sim, 90);
        Days(loaded, 90);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
        Assert.NotEqual(BusinessStatus.Open, loaded.FindBusiness(it.Id)!.Status);
    }

    [Fact]
    public void BusinessIsDeterministic()
    {
        string Run()
        {
            var sim = NewSim(9);
            var (a, _, war) = WarOnPlayer(sim);
            OfferWhitePeace(sim, a, war);
            Days(sim, 200);
            return SaveGame.StateHash(sim.State);
        }
        Assert.Equal(Run(), Run());
    }

    [Fact]
    public void ObserverRunsSaveNoBusiness()
    {
        var sim = NewSim(2);
        Days(sim, 120);
        Assert.Null(sim.State.Business);
        Assert.DoesNotContain("\"Business\"", SaveGame.Serialize(sim));
    }

    /// <summary>
    /// The AI's peace offers to AI realms, routed through the queue, end exactly as when the receiver's system decides
    /// directly: the same seed gives the same world, except the queue's own records.
    /// </summary>
    [Fact]
    public void AiPeaceOffersThroughTheQueueEqualTheDirectPath()
    {
        const int days = 15 * 365;
        var direct = NewSim(11);
        var routed = NewSim(11);
        routed.Business.RouteAi.Add(PeaceOfferKind.Key);
        for (int d = 0; d < days; d++)
        {
            direct.Tick();
            routed.Tick();
        }
        var items = routed.State.Business!.Closed;
        Assert.True(items.Count > 0, $"no peace offer between AI realms in fifteen years ({direct.State.Diplomacy.History.Count} wars ended, {direct.State.Wars.Count} open)");
        Assert.Contains(items, i => i.By == AnsweredBy.Ai);
        Assert.Empty(routed.State.Business.Open);
        Assert.Empty(routed.CheckInvariants());

        static string Normal(Simulation s)
        {
            var st = s.State;
            var business = st.Business;
            var chronicle = st.Chronicle;
            int offers = st.NextOfferId;
            st.Business = null;
            st.Chronicle = new Chronicle();
            st.NextOfferId = 0;
            try { return SaveGame.StateHash(st); }
            finally { st.Business = business; st.Chronicle = chronicle; st.NextOfferId = offers; }
        }
        var opts = new JsonSerializerOptions { IncludeFields = true };
        Assert.Equal(JsonSerializer.Serialize(direct.State.Chronicle.Ledger, opts), JsonSerializer.Serialize(routed.State.Chronicle.Ledger, opts));
        Assert.Equal(direct.State.Wars.Count, routed.State.Wars.Count);
        Assert.Equal(direct.State.Diplomacy.History.Count, routed.State.Diplomacy.History.Count);
        Assert.Equal(Normal(direct), Normal(routed));
    }

    // ------------------------------------------------------------------ delegation

    static (Simulation Sim, int Ai, int Player, War War) WarOnPlayerWithCouncil(WorldFixture w)
    {
        for (ulong seed = 1; seed < 40; seed++)
        {
            var sim = Simulation.NewGame(w.Data, seed);
            foreach (var x in sim.State.Countries)
            {
                if (!x.Alive || sim.Council(x.Id).Count == 0) continue;
                foreach (int a in sim.NeighborCountries(x.Id))
                {
                    if (!sim.C(a).Alive) continue;
                    sim.State.PlayerCountry = x.Id;
                    if (!sim.Execute(new DeclareWarCmd(a, x.Id)).Ok) continue;
                    return (sim, a, x.Id, sim.WarBetween(a, x.Id)!);
                }
            }
        }
        throw new InvalidOperationException("no realm with a council");
    }

    [Fact]
    public void OfficerDecidesAfterADelayAndSaysWhy()
    {
        var (sim, a, b, war) = WarOnPlayerWithCouncil(w);
        var officer = sim.OfficeHolder(b, Office.Chancellor)!;
        Assert.NotNull(officer);
        Assert.True(sim.Execute(new DelegateBusinessCmd(b, PeaceOfferKind.Key, DelegateTo.Office, Office.Chancellor)).Ok);
        var it = OfferWhitePeace(sim, a, war);
        Assert.True(it.DecideOn > sim.State.Day, "an officer takes time");
        Assert.True(it.DecideOn < it.Lapses);
        int decide = it.DecideOn;
        while (sim.State.Day < decide) sim.Tick();
        Assert.NotEqual(BusinessStatus.Open, it.Status);
        if (it.Status != BusinessStatus.Answered) return; // withdrawn: the war ended meanwhile
        Assert.Equal(AnsweredBy.Officer, it.By);
        Assert.Equal(officer.Id, it.Officer);
        Assert.Equal(decide, it.Closed);
        Assert.NotEmpty(it.Why);
        Assert.Contains(sim.Messages, m => m.Text.Contains(sim.NameOf(officer)));
        Assert.Contains(sim.State.Chronicle.Entries, e => e.Kind == "business" && e.Characters != null && e.Characters.Contains(officer.Id));
    }

    [Fact]
    public void StandingInstructionsAreFollowed()
    {
        var (sim, a, b, war) = WarOnPlayerWithCouncil(w);
        // Always refuse.
        Assert.True(sim.Execute(new DelegateBusinessCmd(b, PeaceOfferKind.Key, DelegateTo.Office, Office.Chancellor, Instruction: Instruction.AlwaysRefuse)).Ok);
        var it = OfferWhitePeace(sim, a, war);
        while (it.Status == BusinessStatus.Open) sim.Tick();
        if (it.Status == BusinessStatus.Answered) Assert.Equal(sim.KindOf(it).No, it.Answer);
        // Accept unless it costs more than 0: a white peace costs nothing, so it is accepted.
        if (sim.FindWar(war.Id) == null) return;
        Assert.True(sim.Execute(new DelegateBusinessCmd(b, PeaceOfferKind.Key, DelegateTo.Office, Office.Chancellor, Instruction: Instruction.AcceptUnlessCostAbove, Limit: 0)).Ok);
        var it2 = OfferWhitePeace(sim, a, war);
        Assert.Equal(0, sim.KindOf(it2).Cost(sim, it2, sim.KindOf(it2).Yes, null));
        while (it2.Status == BusinessStatus.Open) sim.Tick();
        if (it2.Status == BusinessStatus.Answered) Assert.Equal(sim.KindOf(it2).Yes, it2.Answer);
        // Taking it back: business comes to the ruler again.
        Assert.True(sim.Execute(new DelegateBusinessCmd(b, PeaceOfferKind.Key, DelegateTo.Ruler)).Ok);
        Assert.Null(sim.DelegationOf(b, PeaceOfferKind.Key));
        // A limit makes no sense for a kind without a cost.
        Assert.False(sim.Execute(new DelegateBusinessCmd(b, CallToArmsKind.Key, DelegateTo.Office, Office.Marshal, Instruction: Instruction.AcceptUnlessCostAbove, Limit: 5)).Ok);
    }

    [Fact]
    public void DelegatingToSomeoneWhoCannotServeFails()
    {
        var sim = NewSim(3);
        int c = sim.State.Countries.First(x => x.Alive).Id;
        sim.State.PlayerCountry = c;
        int ruler = sim.C(c).Ruler;
        Assert.False(sim.Execute(new DelegateBusinessCmd(c, PeaceOfferKind.Key, DelegateTo.Person, Character: ruler)).Ok);
        Assert.False(sim.Execute(new DelegateBusinessCmd(c, "no_such_kind", DelegateTo.Office)).Ok);
    }

    // ------------------------------------------------------------------ alerts

    [Fact]
    public void AlertsAppearAndClear()
    {
        var sim = NewSim(6);
        var (a, b, war) = WarOnPlayer(sim);
        Assert.Contains(sim.Alerts(b), x => x.Kind == "war_on_us" && x.Subject == new AlertSubject(SubjectKind.War, war.Id));
        sim.Tick();
        Assert.Single(sim.NewAlerts, x => x.Alert.Kind == "war_on_us");
        Days(sim, 5);
        Assert.Single(sim.NewAlerts, x => x.Alert.Kind == "war_on_us"); // announced once
        sim.ApplyPeace(war, b, a, PeaceTerms.White(b));
        Assert.DoesNotContain(sim.Alerts(b), x => x.Kind == "war_on_us");
        // A truce follows the peace, and its end is announced in the six months before.
        var t = sim.State.Truces.First(x => (x.A == a && x.B == b) || (x.A == b && x.B == a));
        Assert.DoesNotContain(sim.Alerts(b), x => x.Kind == "truce_ending");
        t.Until = sim.State.Day + 100;
        sim.Tick();
        Assert.Contains(sim.Alerts(b), x => x.Kind == "truce_ending");
        foreach (var x in sim.Alerts(b)) Assert.False(string.IsNullOrWhiteSpace(x.Text));
    }

    [Fact]
    public void HeirAlertWhenTheHeirIsAChildOrMissing()
    {
        var sim = NewSim(3);
        foreach (var c in sim.State.Countries.Where(x => x.Alive).Take(10))
        {
            var (heir, _) = sim.HeirOf(c.Id);
            var alerts = sim.Alerts(c.Id);
            if (heir == null) Assert.Contains(alerts, x => x.Kind == "heir" && x.Severity == Severity.Important);
            else if (!sim.IsAdult(heir)) Assert.Contains(alerts, x => x.Kind == "heir" && x.Subject.Id == heir.Id);
            else Assert.DoesNotContain(alerts, x => x.Kind == "heir");
        }
    }

    [Fact]
    public void TreasuryAlertFromTheMonthsLeft()
    {
        var sim = NewSim(3);
        int c = sim.State.Countries.First(x => x.Alive).Id;
        var country = sim.C(c);
        country.LastIncome = 10;
        country.LastExpenses = 30;
        country.Treasury = 60;
        Assert.Contains(sim.Alerts(c), x => x.Kind == "treasury" && x.Text.Contains("3 months"));
        sim.Tick(); // the cache moves with the day
        country.LastIncome = 40;
        country.LastExpenses = 30;
        country.Treasury = 60;
        sim.Tick();
        country.LastIncome = 40;
        country.LastExpenses = 30;
        Assert.DoesNotContain(sim.Alerts(c), x => x.Kind == "treasury");
    }

    // ------------------------------------------------------------------ invariants

    [Fact]
    public void InvariantsCatchAnOpenItemAboutAnEndedWar()
    {
        var sim = NewSim(6);
        var (a, b, war) = WarOnPlayer(sim);
        var it = OfferWhitePeace(sim, a, war);
        Assert.Empty(sim.CheckInvariants());
        // End the war behind the business's back (no tick, so nothing withdraws it yet).
        sim.ApplyPeace(war, b, a, PeaceTerms.White(b));
        Assert.Contains(sim.CheckInvariants(), p => p.Contains($"business item {it.Id}"));
        sim.Tick();
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void EveryKindHasItsTextsAndARoleForEachAnswer()
    {
        foreach (var k in BusinessKinds.All)
        {
            Assert.True(k.Yes >= 0 && k.No >= 0, k.Id);
            Assert.InRange(k.LapseOption, 0, k.Options.Count - 1);
            foreach (var o in k.Options) Assert.NotNull(BusinessKinds.Template(o.Label));
            Assert.Matches("^[a-z_]+$", k.Id);
        }
        Assert.Equal(BusinessKinds.All.Count, BusinessKinds.All.Select(k => k.Id).Distinct().Count());
        Assert.Equal(AlertCheckers.All.Count, AlertCheckers.All.Select(k => k.Id).Distinct().Count());
    }
}
