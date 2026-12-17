using Sim.Data;
using Sim.State;

namespace Sim;

// Court step 3: one negotiable condition (docs/design/court.md "Let the decision bind"; state in
// sim/State/Commitments.cs; notes, sources and measurements in docs/design/court_experiment.md).
//
// When an offer of peace would move a lord's seat to another crown and the lord would lose a privilege he holds (the
// new crown's custom lacks it), the lord names the privilege he values most and offers to remit his dues to the new
// crown if it is confirmed. Who answers for the new crown: its envoy, if it sent the offer (within the mandate it gave
// him: privileges it reserved, and the dues one peace may give up), otherwise its court. What the envoy may not grant
// he refers to his court; an AI court answers at once, the player's court through its business. A lord who stands by
// his crown does not treat with its enemy at all. If the peace is signed while he has no confirmation the title still
// passes and his dues are unsecured. A confirmed privilege survives his change of liege. At the first collection after
// the transfer the realm's own accounts (the crown's revenue from his land) are recorded against his promise, once.
//
// Precedents (court_experiment.md has the citations): towns and lords that came over on terms had their privileges
// confirmed (Rouen 1419 and 1449, Falaise 1418, Bordeaux 1451, Galata 1453, each new duke of Brabant from 1356 and
// 1406); a crown could refuse a condition (Charles VII to the captal de Buch, 1451) or later not honour an exemption
// its negotiators had granted (Bordeaux 1452); the sovereigns could settle over the holders' heads (Brabant, Maastricht
// 1357); lords who would not swear to the new crown left (the Foix heads, 1451).

/// <summary>Commands of a court about its commitments. Player and AI alike.</summary>
public abstract record CourtCommand(int Country) : Command(Country);
/// <summary>Instructs the court's envoys: who goes (-1: the chancellor), privileges no envoy may confirm, and the dues a
/// month one peace's confirmations may give up before the envoy must refer back (negative: no limit).</summary>
public sealed record InstructEnvoysCmd(int Country, int Envoy, string[] Reserved, double Limit) : CourtCommand(Country);
/// <summary>Answers a holder's condition referred to the court: confirm his privilege (he remits his dues) or refuse.</summary>
public sealed record AnswerHolderCmd(int Country, int Commitment, bool Confirm) : CourtCommand(Country);

public sealed partial class Simulation
{
    /// <summary>Court commitments are on (court_commitments, or turned on by a tool): the state exists.</summary>
    public bool CommitmentsOn => State.Commitments != null;

    /// <summary>Turns commitments on from today (a new game does it when court_commitments is set).</summary>
    public void StartCommitments() => State.Commitments ??= new CommitmentState();

    CommitmentState Cm => State.Commitments!;

    // ------------------------------------------------------------------ reading

    /// <summary>A commitment by id, open or closed.</summary>
    public Commitment? CommitmentById(int id)
    {
        var cs = State.Commitments;
        if (cs == null) return null;
        foreach (var c in cs.Open) if (c.Id == id) return c;
        foreach (var c in cs.Closed) if (c.Id == id) return c;
        return null;
    }

    /// <summary>Commitments a party is in: a lord (<see cref="Actor.Lord"/>) as holder, a realm (<see cref="Actor.Country"/>)
    /// as the crown asked or the crown giving the seat up; open ones first, in id order, then closed ones.</summary>
    public List<Commitment> CommitmentsOf(Actor party)
    {
        var l = new List<Commitment>();
        var cs = State.Commitments;
        if (cs == null) return l;
        foreach (var c in cs.Open.Concat(cs.Closed))
            if ((party.Kind == ActorKind.Lord && c.Holder == party.Id) ||
                (party.Kind == ActorKind.Country && (c.Grantor == party.Id || c.From == party.Id)))
                l.Add(c);
        return l;
    }

    /// <summary>The offers of peace still undecided whose holders have spoken.</summary>
    public Mission? MissionById(int id)
    {
        var cs = State.Commitments;
        if (cs == null) return null;
        foreach (var m in cs.Missions) if (m.Id == id) return m;
        return null;
    }

    /// <summary>The mission of a peace offer waiting in State.Offers, or null.</summary>
    public Mission? MissionOfOffer(int offerId)
    {
        var cs = State.Commitments;
        if (cs == null || offerId < 0) return null;
        foreach (var m in cs.Missions) if (m.Offer == offerId) return m;
        return null;
    }

    /// <summary>Commitments heard on one mission, in the order they were heard.</summary>
    public List<Commitment> CommitmentsOfMission(int mission)
    {
        var l = new List<Commitment>();
        var cs = State.Commitments;
        if (cs == null) return l;
        foreach (var c in cs.Open.Concat(cs.Closed)) if (c.Mission == mission) l.Add(c);
        l.Sort((a, b) => a.Id.CompareTo(b.Id));
        return l;
    }

    public string StageText(Commitment c) => c.Stage switch
    {
        CommitmentStage.Offered => "offered",
        CommitmentStage.Referred => "referred to the court",
        CommitmentStage.Bound => c.By == CommitmentBy.Envoy ? "accepted by the envoy" : "confirmed by the court",
        CommitmentStage.Refused => c.By == CommitmentBy.Lapse ? "no answer came" : "refused",
        CommitmentStage.Declined => "he would not treat",
        CommitmentStage.Settled => "the title passed with his assent",
        CommitmentStage.Unsecured => "the title passed over his head",
        CommitmentStage.Lapsed => "no peace moved the seat",
        CommitmentStage.Collected => "first collection recorded",
        CommitmentStage.Void => "void",
        _ => c.Stage.ToString(),
    };

    // ------------------------------------------------------------------ the envoy's mandate

    /// <summary>
    /// The court's standing instruction to its envoys, or the default one: no envoy may confirm a privilege that its
    /// own lords do not hold by custom and that cuts the dues the crown receives (a smaller owed share or less
    /// compliance). Such grants wait for the court, which knows when its debts fall due; the rest the envoy may grant.
    /// </summary>
    public EnvoyMandate MandateOf(int country)
    {
        var cs = State.Commitments;
        if (cs != null)
            foreach (var m in cs.Mandates) if (m.Country == country) return m;
        var custom = RealmType(country).Privileges;
        var d = new EnvoyMandate { Country = country, Day = -1 };
        foreach (var pr in Data.Privileges.All)
            if (!custom.Contains(pr.Id) && (pr.OwedFactor < 1 || pr.Compliance < 0)) d.Reserved.Add(pr.Id);
        return d;
    }

    /// <summary>Who would go as envoy: the person named, if he can serve, else the chancellor (null if no one can).</summary>
    public Character? EnvoyOf(int country, EnvoyMandate m)
    {
        if (m.Envoy >= 0 && Ch(m.Envoy) is { } named && CannotServe(named, country) == null) return named;
        return OfficeHolder(country, Office.Chancellor);
    }

    /// <summary>The envoy is of the holder's house, or close kin of the lord holding it.</summary>
    bool KinOfHolder(Character envoy, Lord l)
    {
        if (envoy.House >= 0 && envoy.House == l.House) return true;
        return Ch(l.Head) is { } head && CloseKinOf(envoy, head);
    }

    /// <summary>Why the envoy may not accept this condition himself, or null.</summary>
    string? EnvoyCannotConfirm(Mission m, Commitment c)
    {
        if (m.Reserved.Contains(c.Privilege)) return $"{PrivilegeName(c.Privilege)} is reserved to the court of {CountryName(m.Sender)}";
        double cost = Math.Max(0, c.Without - c.Expected);
        if (m.Limit >= 0 && m.Used + cost > m.Limit + 1e-9)
            return $"it gives up {Breakdown.Num(cost, 2)} a month in dues; the envoy may give up {Breakdown.Num(m.Limit, 2)} in this peace and has given {Breakdown.Num(m.Used, 2)}";
        return null;
    }

    // ------------------------------------------------------------------ the holders speak

    /// <summary>The privilege a lord would lose under the new crown's custom that he values most (by the loyalty it buys), or null.</summary>
    string? PrivilegeAtStake(Lord l, int recipient)
    {
        var custom = RealmType(recipient).Privileges;
        string? best = null;
        double bestValue = double.MinValue;
        foreach (var pid in l.Privileges)
        {
            if (custom.Contains(pid) || !Data.Privileges.TryGet(pid, out var pr)) continue;
            if (pr.Loyalty > bestValue || (pr.Loyalty == bestValue && Data.Privileges.IndexOf(pid) < Data.Privileges.IndexOf(best!)))
            {
                best = pid;
                bestValue = pr.Loyalty;
            }
        }
        return best;
    }

    Commitment? OpenCondition(int holder, int grantor)
    {
        foreach (var c in Cm.Open)
            if (c.Holder == holder && c.Grantor == grantor && c.Stage <= CommitmentStage.Declined) return c;
        return null;
    }

    /// <summary>
    /// An offer of peace is sent (Commands.DoOfferPeace): the holders of the seats it would move speak first, and the
    /// envoy or the court answers them. Returns the mission (null when commitments are off or no holder has anything
    /// at stake). <see cref="Mission.Held"/>: the receiver must wait for the grantor's court to reply before it answers.
    /// </summary>
    internal Mission? HearHolders(int sender, int receiver, War w, PeaceTerms t)
    {
        var cs = State.Commitments;
        if (cs == null || t.Provinces.Count == 0) return null;
        int ben = t.Beneficiary, giver = ben == sender ? receiver : sender;
        var asks = new List<(Lord L, string Privilege)>();
        foreach (int p in t.Provinces)
        {
            int h = State.Provinces[p].Holder;
            if (h < 0) continue;
            var l = State.Realm.Lords[h];
            if (!l.Alive || l.Seat != p || l.Realm != giver) continue;
            if (RealmOf(l.Realm).RebelFrom == ben || l.DefectedFrom == ben) continue; // confiscated, not treated with (SyncHoldings)
            var priv = PrivilegeAtStake(l, ben);
            if (priv == null || OpenCondition(l.Id, ben) != null) continue;
            asks.Add((l, priv));
        }
        if (asks.Count == 0) return null;

        var m = new Mission { Id = cs.NextMission++, War = w.Id, Sender = sender, Receiver = receiver, Recipient = ben, Giver = giver, Sent = State.Day };
        Character? envoy = null;
        if (ben == sender)
        {
            var md = MandateOf(sender);
            envoy = EnvoyOf(sender, md);
            m.Envoy = envoy?.Id ?? -1;
            m.Reserved = md.Reserved.ToList();
            m.Limit = md.Limit;
        }
        cs.Missions.Add(m);
        cs.Counts.Missions++;
        bool full = IsFullPeace(w, sender, receiver);
        bool atWar = AtWarAfter(ben, w, full, sender, receiver);
        PeaceCounsel? treasurer = null;

        // A kinsman's message reaches the envoy first; the others in the order of the terms.
        var heard = asks.Select((a, i) => (a.L, a.Privilege, Kin: envoy != null && KinOfHolder(envoy, a.L), Order: i))
            .OrderBy(x => x.Kin ? 0 : 1).ThenBy(x => x.Order).ToList();
        foreach (var a in heard)
        {
            var c = new Commitment
            {
                Id = cs.NextId++, Mission = m.Id, War = w.Id, Holder = a.L.Id, HolderHead = a.L.Head, Seat = a.L.Seat,
                From = giver, Grantor = ben, Privilege = a.Privilege, Envoy = m.Envoy, Kin = a.Kin, Made = State.Day,
            };
            foreach (int p in t.Provinces) if (State.Provinces[p].Holder == a.L.Id) c.Lands.Add(p);
            ForecastCommitment(c, t.Provinces, atWar);
            cs.Open.Add(c);
            cs.Counts.Heard++;
            if (a.Kin) cs.Counts.KinFirst++;
            // A lord who stands by his crown (loyal enough to stand by it against a revolt) does not treat with its enemy.
            if (a.L.Loyalty >= RR.LoyalLoyalty)
            {
                c.Stage = CommitmentStage.Declined;
                c.Why = $"{LordName(a.L)} stands by {CountryName(giver)} (loyalty {Breakdown.Num(a.L.Loyalty, 0)}, at least {Breakdown.Num(RR.LoyalLoyalty, 0)}) and will not treat with its enemy";
                cs.Counts.Declined++;
                continue;
            }
            if (m.Envoy >= 0)
            {
                var why = EnvoyCannotConfirm(m, c);
                if (why == null)
                {
                    Bind(c, CommitmentBy.Envoy);
                    m.Used += Math.Max(0, c.Without - c.Expected);
                    cs.Counts.EnvoyBound++;
                    continue;
                }
                c.Why = $"Beyond the envoy's mandate: {why}";
            }
            else c.Why = ben == sender ? $"No one at the court of {CountryName(ben)} can go as envoy: it answers by letter" : $"The court of {CountryName(ben)} hears it itself";
            treasurer ??= AdvisePeace(ben, w, ben == sender ? receiver : sender, t);
            CashTest(c, treasurer);
            Refer(c);
        }
        m.Held = ben == sender && cs.Open.Any(c => c.Mission == m.Id && c.Stage == CommitmentStage.Referred);
        if (m.Held) cs.Counts.HeldOffers++;
        Schedule(State.Day + D.OfferExpiryDays, EventKind.MissionLapses, m.Id);
        return m;
    }

    /// <summary>
    /// What the holder's lands would yield the grantor's crown, a month, with the privilege confirmed (expected, at his
    /// compliance as it stands, and promised, his dues in full) and without it (the custom). Mirrors the chancellor's
    /// forecast of a ceded seat (Counsel.cs).
    /// </summary>
    void ForecastCommitment(Commitment c, IReadOnlyList<int> ceded, bool atWar, bool? keep = null)
    {
        double promised = 0, expected = 0, without = 0;
        if (keep != null) c.Terms.Clear();
        foreach (int p in c.Lands)
        {
            var with = ForecastCession(p, c.Grantor, ceded, atWar, c.Privilege);
            var plain = ForecastCession(p, c.Grantor, ceded, atWar);
            expected += with.CrownAfter;
            without += plain.CrownAfter;
            if (with.HolderAfter >= 0)
                promised += with.Output * ShareAs(p, c.Grantor, with.HolderAfter, with.GripAfter, with.OwedAfter, 1, null, out _);
            if (keep != null)
            {
                var f = keep.Value ? with : plain;
                c.Terms.Add(new LandTerms { Province = p, Holder = f.HolderAfter, Output = f.Output, Grip = f.GripAfter, Owed = f.OwedAfter, Compliance = f.ComplianceAfter, Share = f.ShareAfter,
                    WarRate = atWar && RealmOf(c.Grantor).WarRate });
            }
        }
        c.Promised = promised;
        c.Expected = expected;
        c.Without = without;
    }

    /// <summary>
    /// The treasurer's test, kept on the record: cash at the next debt payment if the peace is signed, with the
    /// holder's dues not booked (unsecured: nobody has promised them) and booked as promised (secured by his word).
    /// </summary>
    void CashTest(Commitment c, PeaceCounsel advice)
    {
        var tr = advice.Treasurer;
        if (tr.NoAdvice != null) return;
        double his = 0;
        foreach (var lf in advice.Chancellor.Land) if (c.Lands.Contains(lf.Province)) his += lf.CrownAfter;
        c.CashWithout = tr.CashAccept - tr.Months * his;
        c.CashWith = c.CashWithout + tr.Months * c.Expected;
        c.Need = tr.DueLoan >= 0 ? tr.Reserve + tr.Principal : -1;
        c.Horizon = tr.Horizon;
    }

    void Refer(Commitment c)
    {
        c.Stage = CommitmentStage.Referred;
        Cm.Counts.Referred++;
        if (UsesBusiness(c.Grantor, HolderTermsKind.Key))
        {
            RaiseBusiness(HolderTermsKind.Key, Actor.Lord(c.Holder), c.Grantor, new[] { c.Id });
            return;
        }
        // An AI court skips the inbox: it answers at once, by the rule the player's council weighs, through the same command.
        Execute(new AnswerHolderCmd(c.Grantor, c.Id, WeighHolder(c.Grantor, c, null) >= 0));
    }

    void Bind(Commitment c, CommitmentBy by)
    {
        c.Stage = CommitmentStage.Bound;
        c.By = by;
        c.Answered = State.Day;
    }

    // ------------------------------------------------------------------ the court decides (one rule for AI, officers and previews)

    /// <summary>Why the court cannot confirm the condition now (it no longer stands), or null.</summary>
    public string? CannotConfirm(Commitment c)
    {
        var l = c.Holder >= 0 && c.Holder < State.Realm.Lords.Count ? State.Realm.Lords[c.Holder] : null;
        if (l == null || !l.Alive) return "The holder's line has ended";
        if (l.Seat != c.Seat) return $"{LordName(l)} no longer sits at {ProvinceName(c.Seat)}";
        if (State.Provinces[c.Seat].Owner != c.From) return $"{ProvinceName(c.Seat)} no longer belongs to {CountryName(c.From)}";
        if (!l.Privileges.Contains(c.Privilege)) return $"{LordName(l)} no longer holds {PrivilegeName(c.Privilege).ToLowerInvariant()}";
        return null;
    }

    /// <summary>
    /// The court's weighing of a holder's condition, in gold (at or above zero it confirms). First the treasurer: if
    /// the next debt payment can be met only with the holder's promised dues booked, confirm (the margin it leaves).
    /// Otherwise the chancellor: the dues a month with the privilege confirmed less those without it. One function for
    /// an AI court's answer, a delegated officer's (who starts from it) and the player's view of the item.
    /// </summary>
    public double WeighHolder(int country, Commitment c, Breakdown? b)
    {
        string who = Ch(State.Realm.Lords[c.Holder].Head) is { } head ? NameOf(head) : "the holder";
        if (c.Need >= 0)
        {
            bool short0 = c.CashWithout < c.Need, short1 = c.CashWith < c.Need;
            string due = $"the {Breakdown.Num(c.Need, 0)} needed at the accounts of {new Date(c.Horizon).ToShort()} (the loan and a month's expenses)";
            if (short0 && !short1)
            {
                b?.Note($"The treasurer: without {who}'s promise the treasury falls short of {due}; with his dues it is met");
                b?.Add("Cash then, his dues booked as promised", c.CashWith);
                b?.Add("Less what the payment needs", -c.Need);
                return c.CashWith - c.Need;
            }
            b?.Note(short0 ? $"The treasurer: {due} is not met either way" : $"The treasurer: {due} is met either way");
        }
        else b?.Note("The treasurer: no debt falls due, or no treasurer to reckon it");
        b?.Add($"His dues a month with {PrivilegeName(c.Privilege).ToLowerInvariant()} confirmed (at his present compliance)", c.Expected);
        b?.Add("Without it, under our custom (unsecured: nobody promised them)", -c.Without);
        return c.Expected - c.Without;
    }

    CommandResult DoCourt(CourtCommand cmd) => State.Commitments == null
        ? CommandResult.Fail("Court commitments are off (court_commitments)")
        : cmd switch
        {
            InstructEnvoysCmd i => DoInstructEnvoys(i),
            AnswerHolderCmd a => DoAnswerHolder(a),
            _ => CommandResult.Fail("Unknown command"),
        };

    CommandResult DoInstructEnvoys(InstructEnvoysCmd i)
    {
        if (i.Envoy >= 0 && CannotServe(Ch(i.Envoy), i.Country) is { } why) return CommandResult.Fail(why);
        foreach (var p in i.Reserved) if (!Data.Privileges.TryGet(p, out _)) return CommandResult.Fail($"No such privilege: {p}");
        var list = Cm.Mandates;
        list.RemoveAll(m => m.Country == i.Country);
        var md = new EnvoyMandate { Country = i.Country, Envoy = i.Envoy, Reserved = i.Reserved.Distinct().OrderBy(x => Data.Privileges.IndexOf(x)).ToList(), Limit = i.Limit, Day = State.Day };
        int at = list.FindIndex(m => m.Country > i.Country);
        list.Insert(at < 0 ? list.Count : at, md);
        return CommandResult.Done("Envoys instructed (from the next offer sent).");
    }

    CommandResult DoAnswerHolder(AnswerHolderCmd a)
    {
        Commitment? c = null;
        foreach (var x in Cm.Open) if (x.Id == a.Commitment) { c = x; break; }
        if (c == null) return CommandResult.Fail("No such condition waits for an answer");
        if (c.Grantor != a.Country) return CommandResult.Fail("The condition is not put to this court");
        if (c.Stage != CommitmentStage.Referred) return CommandResult.Fail("Already answered");
        var why = CannotConfirm(c);
        if (why != null && a.Confirm) return CommandResult.Fail(why);
        string name = LordName(State.Realm.Lords[c.Holder]);
        if (a.Confirm)
        {
            Bind(c, CommitmentBy.Court);
            Cm.Counts.CourtConfirmed++;
        }
        else
        {
            c.Stage = CommitmentStage.Refused;
            c.By = CommitmentBy.Court;
            c.Answered = State.Day;
            Cm.Counts.CourtRefused++;
        }
        if (MissionById(c.Mission) is { Held: true } m && !Pending(m)) DecideHeld(m);
        return CommandResult.Done(a.Confirm ? $"{name}'s {PrivilegeName(c.Privilege).ToLowerInvariant()} will be confirmed if the seat passes to us." : $"{name}'s condition refused.");
    }

    /// <summary>The referral lapsed unanswered (HolderTermsKind.Silence): counted as such, not as a refusal.</summary>
    internal void HolderReplyLapsed(int id)
    {
        if (CommitmentById(id) is not { Stage: CommitmentStage.Refused } c) return;
        c.By = CommitmentBy.Lapse;
        Cm.Counts.CourtRefused--;
        Cm.Counts.LapsedReplies++;
    }

    bool Pending(Mission m)
    {
        foreach (var c in Cm.Open) if (c.Mission == m.Id && c.Stage == CommitmentStage.Referred) return true;
        return false;
    }

    /// <summary>
    /// The replies a waiting receiver needed are in: it answers the offer now, through the business if it takes it,
    /// otherwise by its AI's rule and the same command the player answers with.
    /// </summary>
    void DecideHeld(Mission m)
    {
        m.Held = false;
        PeaceOffer? offer = null;
        foreach (var o in State.Offers) if (o.Id == m.Offer) { offer = o; break; }
        var w = offer != null ? FindDispute(offer.WarId) : null;
        if (offer == null || w == null) { CloseMission(m, "the offer is gone"); return; }
        if (UsesBusiness(m.Receiver, PeaceOfferKind.Key))
        {
            RaiseBusiness(PeaceOfferKind.Key, Actor.Country(offer.From), m.Receiver, new[] { offer.Id, w.Id });
            return;
        }
        bool yes = WeighPeace(m.Receiver, w, offer.From, PeaceOfferKind.Terms(offer)).Accept;
        Execute(new RespondPeaceCmd(m.Receiver, offer.Id, yes));
    }

    /// <summary>An offer was answered (the AI's direct answer or RespondPeaceCmd): its conditions that no peace settled lapse.</summary>
    internal void CloseMission(Mission? m, string why)
    {
        if (m == null || State.Commitments == null) return;
        Cm.Missions.Remove(m);
        for (int i = 0; i < Cm.Open.Count; i++)
        {
            var c = Cm.Open[i];
            if (c.Mission != m.Id || c.Stage > CommitmentStage.Declined) continue;
            c.Stage = CommitmentStage.Lapsed;
            c.Why = why;
            Cm.Counts.Lapsed++;
            CloseCommitment(i--);
        }
    }

    internal void OfferAnswered(int offerId, bool accepted) => CloseMission(MissionOfOffer(offerId), accepted ? "settled by another clause" : "the peace was refused");

    void OnMissionLapses(int id)
    {
        if (MissionById(id) is not { } m) return;
        if (m.Held && m.Offer >= 0 && State.Offers.Any(o => o.Id == m.Offer)) { DecideHeld(m); if (!Cm.Missions.Contains(m)) return; }
        if (m.Offer >= 0 && State.Offers.Any(o => o.Id == m.Offer)) return; // still waiting in the receiver's business: closed with its answer
        CloseMission(m, "the offer lapsed");
    }

    void CloseCommitment(int index)
    {
        var c = Cm.Open[index];
        Cm.Open.RemoveAt(index);
        c.Closed = State.Day;
        // Kept in id order (court step 4's payments close a year after later conditions do).
        int at = Cm.Closed.Count;
        while (at > 0 && Cm.Closed[at - 1].Id > c.Id) at--;
        Cm.Closed.Insert(at, c);
    }

    // ------------------------------------------------------------------ the signing

    /// <summary>
    /// A peace moves seats (Diplomacy.ApplyPeace, before the transfer): each condition about one of them is settled.
    /// Bound: the title passes with the holder's assent and his privilege is confirmed. Otherwise (he declined, the
    /// court refused, or no answer had come) the title passes over his head and his dues are unsecured.
    /// </summary>
    internal void SettleHolders(PeaceTerms t, int giver, int ben)
    {
        var cs = State.Commitments;
        if (cs == null || t.Provinces.Count == 0) return;
        for (int i = 0; i < cs.Open.Count; i++)
        {
            var c = cs.Open[i];
            if (c.Kind != CommitmentKind.HolderCondition || c.Stage > CommitmentStage.Declined || c.Grantor != ben || c.From != giver || !t.Provinces.Contains(c.Seat)) continue;
            var why = CannotConfirm(c);
            if (why != null && c.Stage == CommitmentStage.Bound)
            {
                c.Stage = CommitmentStage.Void;
                c.Why = $"At the signing: {why}";
                cs.Counts.Void++;
                CloseCommitment(i--);
                continue;
            }
            c.Signed = State.Day;
            c.Due = NextFirstOfMonth(State.Day);
            var w = FindDispute(c.War);
            double promised = c.Promised;
            if (w != null) ForecastCommitment(c, t.Provinces, AtWarAfter(ben, w, IsFullPeace(w, giver, ben), giver, ben), keep: c.Stage == CommitmentStage.Bound);
            if (c.Stage == CommitmentStage.Bound)
            {
                c.Promised = promised; // the terms he gave his word on
                c.Stage = CommitmentStage.Settled;
                cs.Counts.Settled++;
                MarkHolderAnswer(c, assented: true, wouldNotTreat: false); // court step 4 (CourtStep4.cs)
            }
            else
            {
                MarkHolderAnswer(c, assented: false, wouldNotTreat: c.Stage == CommitmentStage.Declined); // court step 4
                c.Why = (c.Stage switch
                {
                    CommitmentStage.Declined => "He would not treat",
                    CommitmentStage.Refused => c.By == CommitmentBy.Lapse ? "No answer came from the court in time" : "The court refused his condition",
                    _ => "No answer had come when the sovereigns signed",
                }) + ": the title passes without his assent and his dues are unsecured";
                c.Promised = 0;
                c.Stage = CommitmentStage.Unsecured;
                cs.Counts.OverHead++;
            }
        }
    }

    static int NextFirstOfMonth(int day)
    {
        int d = day + 1;
        while (!new Date(d).IsFirstOfMonth) d++;
        return d;
    }

    /// <summary>ChangeLiege resets a lord's privileges to its new realm's custom: a privilege that realm's crown confirmed to him survives.</summary>
    internal void KeepConfirmed(Lord l, int realm)
    {
        var cs = State.Commitments;
        if (cs == null) return;
        foreach (var c in cs.Open.Concat(cs.Closed))
            if (c.Holder == l.Id && c.Grantor == realm && c.Broken < 0 && c.Stage is CommitmentStage.Settled or CommitmentStage.Collected
                && !l.Privileges.Contains(c.Privilege))
                l.Privileges.Add(c.Privilege);
    }

    /// <summary>The crown revokes a privilege it confirmed (RealmCrown.DoRevokePrivilege): its promise is broken, on the record.</summary>
    internal void PrivilegeRevoked(Lord l, string privilege, int crown)
    {
        var cs = State.Commitments;
        if (cs == null) return;
        foreach (var c in cs.Open.Concat(cs.Closed))
            if (c.Holder == l.Id && c.Grantor == crown && c.Privilege == privilege && c.Broken < 0 && c.Stage is CommitmentStage.Settled or CommitmentStage.Collected)
            {
                c.Broken = State.Day;
                cs.Counts.Broken++;
            }
    }

    // ------------------------------------------------------------------ the first collection

    /// <summary>
    /// Monthly, after the accounts (Economy.MonthlyEconomy): each settled transfer whose first collection has come is
    /// checked again (the holder's line, the seat, his realm) and what reached the crown from his land this month is
    /// recorded against what he promised and what was expected, once.
    /// </summary>
    internal void CollectCommitments()
    {
        var cs = State.Commitments;
        if (cs == null) return;
        // Offers that went without an answer (withdrawn with their war, expired): their conditions lapse.
        foreach (var m in cs.Missions.ToList())
            if (State.Day > m.Sent + D.OfferExpiryDays && !State.Offers.Any(o => o.Id == m.Offer)) CloseMission(m, "the offer lapsed");
        for (int i = 0; i < cs.Open.Count; i++)
        {
            var c = cs.Open[i];
            if (c.Kind != CommitmentKind.HolderCondition || c.Stage is not (CommitmentStage.Settled or CommitmentStage.Unsecured) || State.Day < c.Due) continue;
            var l = State.Realm.Lords[c.Holder];
            string? why = !l.Alive ? "the holder's line ended before the first collection"
                : State.Provinces[c.Seat].Owner != c.Grantor ? $"{ProvinceName(c.Seat)} changed hands again before the first collection"
                : l.Realm != c.Grantor ? $"{LordName(l)} left the realm before the first collection"
                : null;
            if (why != null)
            {
                c.Stage = CommitmentStage.Void;
                c.Why = why;
                cs.Counts.Void++;
                CloseCommitment(i--);
                continue;
            }
            if (l.Head != c.HolderHead && Ch(l.Head) is { } heir)
                c.Why = (c.Why.Length > 0 ? c.Why + "; " : "") + $"made by another; now held by {NameOf(heir)}, the lordship carries it";
            double delivered = 0;
            foreach (int p in c.Lands)
            {
                var ps = State.Provinces[p];
                if (ps.Owner == c.Grantor && ps.Holder == c.Holder) delivered += CrownRevenue(p);
            }
            c.Delivered = delivered;
            c.Shortfall = c.Stage == CommitmentStage.Settled ? Math.Max(0, c.Promised - delivered) : 0;
            c.Variance = CollectionVariance(c);
            if (c.Shortfall > 1e-9) cs.Counts.Short++;
            c.Stage = CommitmentStage.Collected;
            cs.Counts.Collected++;
            CloseCommitment(i--);
        }
        CollectPayments(); // court step 4 (CourtStep4.cs): reparations promised for a term
        PruneCommitments();
    }

    /// <summary>What arrived against what was expected at the signing (with the privilege if he assented, the custom if not), by cause.</summary>
    List<VarianceLine> CollectionVariance(Commitment c)
    {
        var total = new SortedDictionary<string, double>(StringComparer.Ordinal);
        foreach (var f in c.Terms)
            foreach (var v in ExplainVariance(f.Province, c.Grantor, f.Holder, f.Output, f.Grip, f.Owed, f.Compliance, f.Share, f.WarRate))
                total[v.Cause] = total.GetValueOrDefault(v.Cause) + v.Value;
        return total.Where(x => Math.Abs(x.Value) > 1e-6).Select(x => new VarianceLine { Cause = x.Key, Value = Math.Round(x.Value, 4) }).ToList();
    }

    void PruneCommitments()
    {
        var cs = Cm;
        if (!Date.IsFirstOfYear) return;
        cs.Closed.RemoveAll(c => State.Day - c.Closed > (c.Stage == CommitmentStage.Lapsed ? 365 : 30 * 365));
    }

    /// <summary>Commitments are saved in stable order (open and closed by id, mandates by country), each id once, and
    /// each refers to a lord, a seat and two countries that exist; money is finite.</summary>
    void CheckCommitmentInvariants(Action<string> bad)
    {
        var cs = State.Commitments;
        if (cs == null) return;
        int nc = State.Countries.Count, np = State.Provinces.Length, nl = State.Realm.Lords.Count;
        foreach (var list in new[] { cs.Open, cs.Closed })
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                if (i > 0 && list[i - 1].Id >= c.Id) bad($"commitment {c.Id}: out of id order");
                if (c.Id <= 0 || c.Id >= cs.NextId) bad($"commitment {c.Id}: id outside 1..{cs.NextId - 1}");
                bool holder = c.Kind == CommitmentKind.HolderCondition;
                if ((holder && (c.Holder < 0 || c.Holder >= nl || c.Seat < 0 || c.Seat >= np)) || c.From < 0 || c.From >= nc || c.Grantor < 0 || c.Grantor >= nc)
                    bad($"commitment {c.Id}: holder {c.Holder}, seat {c.Seat}, from {c.From}, grantor {c.Grantor}");
                if (!double.IsFinite(c.Promised) || !double.IsFinite(c.Expected) || !double.IsFinite(c.Without) || !double.IsFinite(c.Delivered) || c.Shortfall < 0)
                    bad($"commitment {c.Id}: promised {c.Promised}, expected {c.Expected}, without {c.Without}, delivered {c.Delivered}, shortfall {c.Shortfall}");
                bool done = c.Stage is CommitmentStage.Collected or CommitmentStage.Void or CommitmentStage.Lapsed;
                if (done == (list == cs.Open)) bad($"commitment {c.Id}: {c.Stage} among the {(done ? "open" : "closed")}");
            }
        for (int i = 1; i < cs.Mandates.Count; i++)
            if (cs.Mandates[i - 1].Country >= cs.Mandates[i].Country) bad($"envoy mandates out of country order at {cs.Mandates[i].Country}");
    }
}
