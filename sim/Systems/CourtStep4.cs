using Sim.Data;
using Sim.State;

namespace Sim;

// Court step 4 (docs/design/court.md "Replace the shortcuts one at a time"; notes and measurements in
// docs/design/court_experiment.md "4."). Read only while court commitments are on (court_commitments, the mod
// court_on), each piece behind its own define so that it can be compared with the step-3 shortcut it replaces:
//
// - court_holder_answers: a holder settled over his head answers it. Who would not treat with his crown's enemy leaves
//   the ceded land rather than hold it of the new crown (the heads of the house of Foix, 1451: A. Green, PhD thesis,
//   Durham 2023, pp. 66-68); whose condition was refused or never answered comes over with the grievance of a conquered
//   lord and of each privilege taken from him (Bordeaux, 1452-53: Beaucourt, Histoire de Charles VII V, pp. 261-263,
//   283-284), so that he pays less as his compliance follows his loyalty, and may rise or go over to a later invader
//   by the realm's own rules (RealmConflict.cs); who assented comes over on his terms, without the conquered lord's
//   grievance (Rouen 1419: Wylie and Waugh, The Reign of Henry the Fifth III, p. 140).
// - court_read_bargain: the realms with a stake in a transfer read it, instead of every neighbour counting every
//   recent cession (Relations.Threat's growth term, three points a province, unsourced: docs/research/diplomacy.md).
//   The realm that gave the land up and the realms that claim it count it as before; a guarantor of the giver counts
//   it unless the seat's holder assented (a transfer its own holder accepted leaves no quarrel to take up); a realm
//   with no stake does not count it at all ("a tally of unrelated cessions tells them little", court.md). The claimant
//   also reads who would come over: a holder handed over without his assent, and disloyal enough to go over to an
//   invader (defect_loyalty), counts on its side in the odds of a war to take the land back (Bordeaux called the
//   English back in 1452). A common fear is counted once: in alliances and guarantees, not again through opinion.
// - court_payment_promises: the second use of a binding promise. The reparations of a peace the paying crown cannot
//   pay at the signing are promised for a term, as ransoms were (David II, Berwick 1357; John II, Bretigny 1360),
//   instead of being turned into tribute. At the term the payer pays as far as its treasury goes; short, the promise
//   is broken on the record: the payee holds the wrong (a just cause, as unpaid tribute is), the payer's word is
//   doubted (trust), and the rulers' ties count it (Persons: PromisesOn). A winner does not take the promise of a
//   crown that broke one to it.
public sealed partial class Simulation
{
    bool HolderAnswersOn => State.Commitments != null && D.CourtHolderAnswers;
    bool ReadBargainOn => State.Commitments != null && D.CourtReadBargain;
    bool CommonFearOnce => State.Commitments != null && D.CourtCommonFearOnce;
    /// <summary>Promises of payment in a peace are in force (court step 4).</summary>
    public bool PaymentPromisesOn => State.Commitments != null && D.CourtPaymentPromises;

    // ------------------------------------------------------------------ the holder answers

    /// <summary>At the signing (SettleHolders): how the holder will answer when his seat passes.</summary>
    void MarkHolderAnswer(Commitment c, bool assented, bool wouldNotTreat)
    {
        if (!HolderAnswersOn) return;
        c.Answer = assented ? HolderAnswer.OnTerms : wouldNotTreat ? HolderAnswer.Left : HolderAnswer.Aggrieved;
    }

    /// <summary>
    /// SyncHoldings, when a lord's seat has passed to <paramref name="crown"/> in a peace and he is not confiscated: the
    /// bargain on the record decides how he comes over, or that he leaves. Returns false (the old change of liege) when
    /// no condition of his was settled at the signing.
    /// </summary>
    internal bool HolderAnswers(Lord l, int crown)
    {
        var cs = State.Commitments;
        if (cs == null || !D.CourtHolderAnswers) return false;
        int at = -1;
        for (int i = 0; i < cs.Open.Count; i++)
        {
            var c = cs.Open[i];
            if (c.Kind == CommitmentKind.HolderCondition && c.Holder == l.Id && c.Grantor == crown && c.Seat == l.Seat && c.Answer != HolderAnswer.None
                && c.Stage is CommitmentStage.Settled or CommitmentStage.Unsecured) { at = i; break; }
        }
        if (at < 0) return false;
        var k = cs.Open[at];
        string name = CountryName(crown);
        switch (k.Answer)
        {
            case HolderAnswer.OnTerms:
                ChangeLiege(l, crown, $"Came over to {name} on his terms", 0);
                cs.Counts.OnTerms++;
                Post(MessageKind.Info, $"{LordName(l)} now holds its lands of {name}, on the terms it agreed.", crown, k.From);
                return true;
            case HolderAnswer.Aggrieved:
            {
                var before = l.Privileges.ToList();
                ChangeLiege(l, crown, $"Handed over to {name} without his assent", -10);
                // Each privilege the change takes from him weighs as a revocation would (privilege_revoke_memory).
                foreach (var pid in before)
                    if (!l.Privileges.Contains(pid))
                    {
                        Data.Privileges.TryGet(pid, out var pr);
                        Remember(l, $"Lost {PrivilegeName(pid).ToLowerInvariant()} when handed over", (pr?.Loyalty ?? 5) * RR.PrivilegeRevokeMemory);
                    }
                cs.Counts.Aggrieved++;
                Post(MessageKind.Info, $"{LordName(l)} now holds its lands of {name}, handed over without its assent.", crown, k.From);
                return true;
            }
            case HolderAnswer.Left:
            {
                var lands = HoldingsOf(l.Id).ToList();
                foreach (int p in lands) State.Provinces[p].Holder = -1;
                RealmChanged();
                EndLord(l, LordEnd.Landless);
                k.Stage = CommitmentStage.Void;
                k.Why = (k.Why.Length > 0 ? k.Why + "; " : "") + $"he left rather than hold his lands of {name}: they fall to its domain";
                cs.Counts.Left++;
                CloseCommitment(at);
                Post(MessageKind.Info, $"{LordName(l)} would not hold its lands of {name} and has left them ({string.Join(", ", lands.Select(ProvinceName))}).", crown, k.From);
                ChronicleTag("holder_left", Importance.Minor, lands.ToArray(), l.Head >= 0 ? new[] { l.Head } : null);
                return true;
            }
        }
        return false;
    }

    // ------------------------------------------------------------------ outsiders read the bargain

    // Recent cessions by receiver (the threat window), rebuilt when the record changes or the day turns.
    Dictionary<int, List<Cession>>? cessionsTo;
    int cessionsToDay = -1, cessionsToCount = -1;

    List<Cession>? RecentCessionsTo(int c)
    {
        if (cessionsTo == null || cessionsToDay != State.Day || cessionsToCount != Dip.Cessions.Count)
        {
            cessionsTo = new Dictionary<int, List<Cession>>();
            int from = State.Day - D.ThreatYears * 365;
            foreach (var x in Dip.Cessions)
            {
                if (x.Day < from) continue;
                if (!cessionsTo.TryGetValue(x.To, out var l)) cessionsTo[x.To] = l = new List<Cession>();
                l.Add(x);
            }
            cessionsToDay = State.Day;
            cessionsToCount = Dip.Cessions.Count;
        }
        return cessionsTo.TryGetValue(c, out var list) ? list : null;
    }

    /// <summary>Why <paramref name="a"/> has a stake in a cession: it gave the land up, it claims the land, or it guarantees the giver (null: no stake).</summary>
    public string? StakeIn(int a, Cession x)
    {
        if (a == x.From) return "gave it up";
        int claimFrom = State.Day - D.LostClaimYears * 365;
        foreach (var y in Dip.Cessions)
            if (y.From == a && y.Province == x.Province && y.Day >= claimFrom) return "lost it before";
        if (Dip.ProvinceClaims != null)
            foreach (var rc in Dip.ProvinceClaims)
                if (rc.Claimant == a && rc.Province == x.Province && rc.Day >= claimFrom) return "claims it";
        foreach (var g in Dip.Guarantees)
            if (g.Guarantor == a && g.Protected == x.From) return "guarantees the giver";
        return null;
    }

    /// <summary>
    /// How the transfer of a seat stands on the record: the holder's condition settled at the signing (null when no
    /// holder spoke: domain land, or a lord with nothing at stake).
    /// </summary>
    public Commitment? BargainOf(Cession x)
    {
        var cs = State.Commitments;
        if (cs == null) return null;
        Commitment? found = null;
        foreach (var c in cs.Open.Concat(cs.Closed))
            if (c.Kind == CommitmentKind.HolderCondition && c.Seat == x.Province && c.Grantor == x.To && c.From == x.From && c.Signed >= 0 && c.Signed <= x.Day + 1 && c.Signed >= x.Day - 1)
                found = c;
        return found;
    }

    /// <summary>The holder of the seat assented to the transfer (his condition was settled with his privilege confirmed).</summary>
    public static bool Assented(Commitment c) =>
        c.Answer == HolderAnswer.OnTerms
        || (c.Answer == HolderAnswer.None && (c.Stage == CommitmentStage.Settled || (c.Stage == CommitmentStage.Collected && c.Promised > 0)));

    /// <summary>
    /// Court step 4's growth term (in place of three points for every recent cession to <paramref name="c"/>): the
    /// cessions in which <paramref name="a"/> has a stake, a guarantor's discounted where the seat's holder assented.
    /// Each counts as the old term did (three points, capped at thirty) so the two can be compared province for province.
    /// </summary>
    public double StakeGrowth(int a, int c, Breakdown? b = null)
    {
        var list = RecentCessionsTo(c);
        if (list == null) return 0;
        int counted = 0, settled = 0;
        foreach (var x in list)
        {
            var stake = StakeIn(a, x);
            if (stake == null) continue;
            if (stake == "guarantees the giver" && BargainOf(x) is { } k && Assented(k)) { settled++; continue; }
            counted++;
        }
        double g = Math.Min(30, 3 * counted);
        if (b != null && settled > 0) b.Note($"{settled} of the land taken from those we guarantee passed with its holders' assent: no quarrel of ours");
        return g;
    }

    /// <summary>
    /// For the side-by-side comparison (p1337 court4): the growth term of <paramref name="a"/>'s threat assessment of
    /// <paramref name="c"/> under the step-3 rule (every recent cession) and the step-4 rule (cessions with a stake),
    /// on today's state, and the stake that first counted. NaN when the assessment is zero whatever the rule (allies,
    /// overlord and subject, the same realm).
    /// </summary>
    public (double Old, double New, string? Stake) GrowthBoth(int a, int c)
    {
        if (a == c || !State.Countries[a].Alive || !State.Countries[c].Alive || Allied(a, c) || OverlordOf(a) == c || OverlordOf(c) == a) return (double.NaN, double.NaN, null);
        var list = RecentCessionsTo(c);
        double old = Math.Min(30, 3 * (list?.Count ?? 0));
        string? stake = null;
        if (list != null)
            foreach (var x in list)
                if (StakeIn(a, x) is { } st && !(st == "guarantees the giver" && BargainOf(x) is { } k && Assented(k))) { stake = st; break; }
        return (old, StakeGrowth(a, c), stake);
    }

    /// <summary>
    /// The claimant's reading: holders of the land a war would take back who were handed over without their assent and
    /// would go over to an invader (loyalty below defect_loyalty, as RealmConflict.LordAtWar decides): the service they
    /// owe (at the usual turnout) counts for <paramref name="c"/> and not for <paramref name="n"/>.
    /// </summary>
    public double HoldersWhoWouldComeOver(int c, int n, IReadOnlyList<int> provinces, Breakdown? b = null)
    {
        var cs = State.Commitments;
        if (cs == null || !D.CourtReadBargain || provinces.Count == 0) return 0;
        double men = 0;
        foreach (var k in cs.Open.Concat(cs.Closed))
        {
            if (k.Kind != CommitmentKind.HolderCondition || k.From != c || k.Grantor != n || k.Answer != HolderAnswer.Aggrieved) continue;
            var l = LordById(k.Holder);
            if (l == null || !l.Alive || l.Realm != n || !provinces.Contains(l.Seat) || l.Loyalty >= RR.DefectLoyalty) continue;
            double m = ServiceOwed(l) * AMR.PotentialTurnout;
            men += m;
            b?.Add($"{LordName(l)} was handed over without its assent and would come over (loyalty {Breakdown.Num(l.Loyalty, 0)})", m);
        }
        return men;
    }

    // ------------------------------------------------------------------ the second promise: reparations on a term

    /// <summary>Promises of payment a crown made and kept or broke within the last twenty years (the record a winner reads).</summary>
    public (int Kept, int Broken) PaymentRecord(int payer)
    {
        var cs = State.Commitments;
        if (cs == null) return (0, 0);
        int kept = 0, broken = 0, from = State.Day - 20 * 365;
        foreach (var c in cs.Closed)
        {
            if (c.Kind != CommitmentKind.Payment || c.From != payer || c.Closed < from || c.Stage != CommitmentStage.Collected) continue;
            if (c.Broken >= 0) broken++; else kept++;
        }
        return (kept, broken);
    }

    /// <summary>Whether <paramref name="payer"/> broke a promise of payment to <paramref name="payee"/> within twenty years.</summary>
    public bool BrokePromiseTo(int payer, int payee)
    {
        var cs = State.Commitments;
        if (cs == null) return false;
        int from = State.Day - 20 * 365;
        foreach (var c in cs.Closed)
            if (c.Kind == CommitmentKind.Payment && c.From == payer && c.Grantor == payee && c.Broken >= from) return true;
        return false;
    }

    /// <summary>
    /// Gold a crown may promise in a peace (0 when promises are off): what its books leave by the term at peace, its last
    /// month's income less its expenses other than the army's pay and less the army it keeps at peace (the AI's peace
    /// budget for the men, <c>AiMilitaryBudget</c>), for court_payment_months. A promise beyond what the payer's own
    /// accounts can carry is not one the winner can expect to see paid. (The first ceiling left the army out entirely,
    /// as if a beaten crown disbanded it: 63% of the promises broke in 30 years of four seeds.)
    /// </summary>
    public double PromiseCeiling(int payer)
    {
        if (!PaymentPromisesOn) return 0;
        var c = State.Countries[payer];
        double other = Math.Max(0, c.LastExpenses - ArmyUpkeep(payer));
        double army = AiMilitaryBudget(c, atWar: false);
        return Math.Max(0, c.LastIncome - other - army) * D.CourtPaymentMonths;
    }

    /// <summary>The peace is signed (Diplomacy.ApplyPeace): the gold promised is recorded, due at the first accounts after the term.</summary>
    internal void RecordPaymentPromise(War w, int payer, int payee, double gold)
    {
        var cs = State.Commitments;
        if (cs == null || gold <= 0) return;
        var c = new Commitment
        {
            Id = cs.NextId++, Kind = CommitmentKind.Payment, War = w.Id, From = payer, Grantor = payee, Made = State.Day, Signed = State.Day,
            Due = NextFirstOfMonth(State.Day + D.CourtPaymentMonths * 30 - 1), Promised = gold, Expected = gold, Stage = CommitmentStage.Settled,
            Promisor = State.Countries[payer].Ruler, Promisee = State.Countries[payee].Ruler,
            Why = $"{Breakdown.Num(gold, 0)} gold of the reparations, promised for {D.CourtPaymentMonths} months",
        };
        cs.Open.Add(c);
        cs.Counts.Payments++;
        cs.Counts.PaymentsPromised += gold;
    }

    /// <summary>
    /// Monthly (CollectCommitments): each promised payment is paid in equal monthly shares over its term, as far as the
    /// payer's treasury goes (a month short is made up later from what comes in); at the term what is still unpaid
    /// breaks the promise.
    /// </summary>
    void CollectPayments()
    {
        var cs = State.Commitments!;
        for (int i = 0; i < cs.Open.Count; i++)
        {
            var c = cs.Open[i];
            if (c.Kind != CommitmentKind.Payment || State.Day <= c.Signed) continue;
            var payer = State.Countries[c.From];
            var payee = State.Countries[c.Grantor];
            if (!payer.Alive || !payee.Alive)
            {
                c.Stage = CommitmentStage.Void;
                c.Why += (!payer.Alive ? "; the payer's realm ended before the term" : "; the payee's realm ended before the term") + $" ({Breakdown.Num(c.Delivered, 0)} paid)";
                cs.Counts.Void++;
                CloseCommitment(i--);
                continue;
            }
            double share = c.Due > c.Signed ? Math.Clamp((State.Day - c.Signed) / (double)(c.Due - c.Signed), 0, 1) : 1;
            double owed = Math.Max(0, c.Promised * share - c.Delivered);
            double paid = Math.Min(owed, Math.Max(0, payer.Treasury));
            if (paid > 0)
            {
                Pay(Holder.Crown(c.From), Holder.Crown(c.Grantor), MoneyCause.PeaceGold, paid); // the ledger (MoneyLedger*.cs): off, as the plain transfer
                c.Delivered += paid;
                cs.Counts.PaymentsPaid += paid;
            }
            if (State.Day < c.Due) continue;
            c.Shortfall = Math.Max(0, c.Promised - c.Delivered);
            if (c.Shortfall > 0.5)
            {
                c.Broken = State.Day;
                c.Why += $"; {Breakdown.Num(c.Delivered, 0)} paid by the term, {Breakdown.Num(c.Shortfall, 0)} not: the promise is broken";
                cs.Counts.PaymentsBroken++;
                AddGrievance(c.Grantor, c.From, GrievanceKind.BrokePayment, -25, 20); // as unpaid tribute (Relations.PayTributes)
                AddTrust(c.From, -D.RenounceHomageTrust); // a standing obligation to another crown repudiated, as renounced homage
                Post(MessageKind.Bad, $"{payer.Name} has not paid the {Breakdown.Num(c.Promised, 0)} gold it promised {payee.Name} (paid {Breakdown.Num(c.Delivered, 0)}).", c.From, c.Grantor);
            }
            else
            {
                c.Shortfall = 0;
                c.Why += "; paid in full by the term";
                cs.Counts.PaymentsKept++;
            }
            c.Stage = CommitmentStage.Collected;
            cs.Counts.Collected++;
            CloseCommitment(i--);
        }
    }
}
