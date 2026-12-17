namespace Sim.State;

// Court step 3 (docs/design/court.md "Let the decision bind"; docs/design/court_experiment.md): one negotiable
// condition. The holder of a seat that a peace would move to another crown offers to remit his dues to the new crown
// if it confirms a privilege he holds now; the new crown's envoy may accept within his mandate, its court decides what
// the envoy may not, and the holder can decline to treat at all. If the sovereigns settle without his assent the
// title still passes and his dues are unsecured. Either way the first collection after the transfer records what was
// delivered against what was promised. No general treaty language: one kind of commitment.

/// <summary>Where a holder's condition stands.</summary>
public enum CommitmentStage : byte
{
    /// <summary>The holder has named his privilege; no one has answered yet.</summary>
    Offered = 0,
    /// <summary>Beyond the envoy's mandate (or heard by the court itself): waiting for the court's answer.</summary>
    Referred = 1,
    /// <summary>Accepted by someone with authority: binds the crown if the title passes to it.</summary>
    Bound = 2,
    /// <summary>The court refused to confirm the privilege.</summary>
    Refused = 3,
    /// <summary>The holder would not treat with the enemy of his crown.</summary>
    Declined = 4,
    /// <summary>The title passed with the holder's assent: the privilege confirmed, the dues promised.</summary>
    Settled = 5,
    /// <summary>The title passed without his assent (declined, refused, or still waiting at the signing): dues unsecured.</summary>
    Unsecured = 6,
    /// <summary>No peace moved the seat (refused, withdrawn, lapsed).</summary>
    Lapsed = 7,
    /// <summary>The first collection is recorded.</summary>
    Collected = 8,
    /// <summary>Failed its check before the first collection: the holder's line ended, the seat changed hands again, he left the realm.</summary>
    Void = 9,
}

/// <summary>What a commitment is about (court step 4 added the second use; never renumber).</summary>
public enum CommitmentKind : byte
{
    /// <summary>A holder's condition on a seat a peace moves (step 3).</summary>
    HolderCondition = 0,
    /// <summary>Gold of a peace the paying crown did not hold at the signing, promised for a term (step 4).</summary>
    Payment = 1,
    /// <summary>A year's dues on a tie between rulers (Ties.cs), recorded closed at the year's reckoning, kept or broken.</summary>
    TieDue = 2,
}

/// <summary>How a holder whose seat passed answered the bargain (court step 4; never renumber).</summary>
public enum HolderAnswer : byte
{
    None = 0,
    /// <summary>He assented: he came over on his terms.</summary>
    OnTerms = 1,
    /// <summary>Settled over his head (refused, or no answer in time): he came over with the grievance.</summary>
    Aggrieved = 2,
    /// <summary>He would not treat with his crown's enemy: he left the ceded land rather than hold it of the new crown.</summary>
    Left = 3,
}

/// <summary>Who answered for the crown asked to confirm.</summary>
public enum CommitmentBy : byte { None = 0, Envoy = 1, Court = 2, Lapse = 3 }

/// <summary>One cause of the difference between what was expected and what arrived (gold a month).</summary>
public sealed class VarianceLine
{
    public string Cause = "";
    public double Value;
}

/// <summary>
/// A holder's condition and, if the title passed, its performance. Kept by id; read by party (holder, crown) through
/// <c>Simulation.CommitmentsOf</c>. Values are gold a month.
/// </summary>
public sealed class Commitment
{
    public int Id;
    /// <summary>A holder's condition (step 3) or a payment promised (step 4). For a payment: From pays, Grantor receives,
    /// Promised is the gold due, Due the term, Delivered what has been paid so far (monthly shares); holder, seat and lands are unused.</summary>
    public CommitmentKind Kind;
    /// <summary>A holder's answer to the bargain when his seat passed (court step 4; None before the change of liege).</summary>
    public HolderAnswer Answer;
    /// <summary>The persons who gave and took the promise (court step 4: a payment's two rulers at the signing; -1 unused).</summary>
    public int Promisor = -1, Promisee = -1;
    /// <summary>The mission (an offer of peace with its envoy and mandate) it was made to.</summary>
    public int Mission = -1;
    public int War = -1;
    /// <summary>The lord (State.Realm.Lords id) who would remit; the lordship carries the undertaking to his heir.</summary>
    public int Holder = -1;
    /// <summary>The person holding the lordship when the condition was made.</summary>
    public int HolderHead = -1;
    /// <summary>The seat changing hands.</summary>
    public int Seat = -1;
    /// <summary>Its crown now, and the crown asked to confirm (the one gaining it).</summary>
    public int From = -1, Grantor = -1;
    public string Privilege = "";
    /// <summary>Character who heard it for the grantor (-1: its court itself).</summary>
    public int Envoy = -1;
    /// <summary>The envoy is the holder's kin (heard first).</summary>
    public bool Kin;
    public CommitmentStage Stage;
    public CommitmentBy By;
    public int Made, Answered = -1, Signed = -1, Due = -1, Closed = -1;
    /// <summary>The provinces that pass with the seat and stay with the holder.</summary>
    public List<int> Lands = new();
    /// <summary>His dues owed under the confirmed privilege, in full (what he undertakes to remit).</summary>
    public double Promised;
    /// <summary>What the crown's forecast expects to arrive with the privilege confirmed (his compliance as it stands).</summary>
    public double Expected;
    /// <summary>What it expects without the confirmation (the realm's custom), also at his present compliance.</summary>
    public double Without;
    /// <summary>What arrived at the first collection (0 until then: see <see cref="Stage"/>).</summary>
    public double Delivered;
    /// <summary>Promised less delivered, if positive, recorded once at the first collection.</summary>
    public double Shortfall;
    /// <summary>Why it stands where it does (the authority that was lacking, the holder's reason, the check that failed).</summary>
    public string Why = "";
    /// <summary>The crown later revoked the privilege it confirmed (day, or -1).</summary>
    public int Broken = -1;
    /// <summary>Delivered against expected, by cause (at the first collection).</summary>
    public List<VarianceLine> Variance = new();
    /// <summary>The treasurer's reckoning when the condition was referred to the court: what the next debt payment needs
    /// (the loan and a month's expenses; negative: no payment falls due or no treasurer), and cash at the accounts that
    /// settle it if the peace is signed, the holder's dues not booked (unsecured) and booked as promised.</summary>
    public double Need = -1, CashWithout, CashWith;
    public int Horizon = -1;
    /// <summary>The forecast at the signing, province by province (for the variance at the first collection).</summary>
    public List<LandTerms> Terms = new();
}

/// <summary>What a forecast assumed for one province: its holder, output and the terms of the crown's share.</summary>
public sealed class LandTerms
{
    public int Province, Holder = -1;
    public double Output, Grip, Owed = 1, Compliance = 1, Share;
    /// <summary>The forecast took the crown's war rate of dues (it stays at war and its lords granted the rate).</summary>
    public bool WarRate;
}

/// <summary>A court's standing instruction to its envoys: who goes, which privileges no envoy may confirm, and how
/// much in dues a month one peace's confirmations may give up without referring back (negative: no limit).</summary>
public sealed class EnvoyMandate
{
    public int Country;
    /// <summary>Character sent (-1: whoever holds the office of chancellor at the time).</summary>
    public int Envoy = -1;
    public List<string> Reserved = new();
    public double Limit = -1;
    /// <summary>Day the instruction was given (a later one replaces it from that day; missions already sent keep theirs).</summary>
    public int Day;
}

/// <summary>An offer of peace as it was sent: the envoy and the mandate he carried, and whether its receiver waits for a reply.</summary>
public sealed class Mission
{
    public int Id;
    public int War = -1, Sender = -1, Receiver = -1, Recipient = -1, Giver = -1;
    /// <summary>The peace offer (State.Offers) while it waits, or -1.</summary>
    public int Offer = -1;
    public int Envoy = -1;
    public List<string> Reserved = new();
    public double Limit = -1;
    /// <summary>Dues a month the envoy has given up so far.</summary>
    public double Used;
    public int Sent;
    /// <summary>The receiver (an AI court) waits for the grantor's reply to a holder before it answers the offer.</summary>
    public bool Held;
}

/// <summary>Counts since the start, for the report (never read by the rules).</summary>
public sealed class CommitmentCounts
{
    public int Missions, Heard, Declined, Referred, EnvoyBound, CourtConfirmed, CourtRefused, LapsedReplies, KinFirst;
    public int Settled, OverHead, Lapsed, Collected, Short, Void, Broken, HeldOffers;
    /// <summary>Court step 4: holders' answers at the change of liege; payments promised, paid in full, broken.</summary>
    public int OnTerms, Aggrieved, Left, Payments, PaymentsKept, PaymentsBroken;
    public double PaymentsPromised, PaymentsPaid;
}

/// <summary>Court commitments (Commitments.cs). Null, and not saved, while court_commitments is off.</summary>
public sealed class CommitmentState
{
    public int NextId = 1, NextMission = 1;
    /// <summary>Open commitments, in id order.</summary>
    public List<Commitment> Open = new();
    /// <summary>Closed ones, in id order (lapsed ones pruned after a year, the rest after thirty).</summary>
    public List<Commitment> Closed = new();
    /// <summary>Standing instructions, in country order.</summary>
    public List<EnvoyMandate> Mandates = new();
    /// <summary>Offers still undecided, in id order.</summary>
    public List<Mission> Missions = new();
    public CommitmentCounts Counts = new();
}
