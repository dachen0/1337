namespace Sim.State;

// The log of ended ties (docs/design/orders.md "As built: the log of ended ties"; sim/Systems/TiesLog.cs): what each tie
// was, how long it stood, why it ended and what it paid against what it owed. War motives values a stake of "make them a
// tributary" from it (WarStakes.cs). Saved with the ties (DiplomacyState.Ties), only while realm_ties_enabled is on.

/// <summary>Why a tie (or one grade of a tie) ended (never renumber).</summary>
public enum TieEndReason : byte
{
    /// <summary>A war between its two ends.</summary>
    War = 0,
    /// <summary>A year's due in arrears: tribute or gifts left unpaid.</summary>
    Lapsed = 1,
    /// <summary>At the renewal after a death: no grade the subject would pay, or a lower one the overlord would not accept.</summary>
    NotRenewed = 2,
    /// <summary>At the renewal after a death: the subject renewed only at a lower grade (a new entry follows at that grade).</summary>
    RenewedLower = 3,
    /// <summary>The subject's yearly sum said no, or it refused the overlord's call to arms.</summary>
    Refused = 4,
    /// <summary>Renounced by either end: homage renounced by command or by the AI, or the overlord refused to protect it.</summary>
    Renounced = 5,
    /// <summary>The overlord took the subject's land (annexation, or a people's province taken).</summary>
    Absorbed = 6,
    /// <summary>A peace's years of tribute paid to the end.</summary>
    TermRanOut = 7,
    /// <summary>An end ceased to be by another's hand, or a people's province taken by a third party.</summary>
    Gone = 8,
    /// <summary>A new tie between the same ends, or a new liege's service, replaced it.</summary>
    Replaced = 9,
}

/// <summary>One ended tie, or one grade of a tie that was renewed lower. Gold is totals over its life.</summary>
public sealed class EndedTie
{
    public int TieId;
    public int Overlord = -1;
    /// <summary>The paying country, or -1 for a people without a state (then <see cref="People"/> is its province).</summary>
    public int Subject = -1;
    public int People = -1;
    public TieGrade Grade;
    public TieOrigin Origin;
    public TiePayment Payment;
    /// <summary>The due as a share of the payer's income a year.</summary>
    public double Share;
    /// <summary>Courier days from the overlord's court to the subject when the entry began (-1: unknown, a save from
    /// before the log; a large number beyond the courier search).</summary>
    public double Days = -1;
    /// <summary>The payer's strength over the overlord's when the entry began (a people: its fighting men); -1 unknown.</summary>
    public double Strength = -1;
    /// <summary>The day the entry began (made, or renewed at this grade) and the day it ended.</summary>
    public int Made, Ended;
    public TieEndReason Why;
    /// <summary>Gold paid (coin, goods, grain and labour at their value) and gold due over the entry's life.</summary>
    public double Paid, Due;
    /// <summary>Service only: calls to arms answered and refused, and the men the subject had under arms when it answered.</summary>
    public int CallsAnswered, CallsRefused;
    public double MenSent;
}

/// <summary>
/// What the record says of ties like one proposed (TieOutlookFor): how many have ended and still stand in the pool used,
/// the years at risk, the expected life (years at risk over endings; +∞ when none ended), the share of their dues paid
/// (NaN when nothing was due yet), and which pool was used ("grade, days and strength", "grade", "all").
/// </summary>
public sealed record TieOutlook(int Ended, int Standing, double ExposureYears, double ExpectedYears, double PaidShare, string Pool);

/// <summary>A peace's tie term (PeaceTerms.Tie): the grade, the due as a share of the payer's income, and the years it
/// runs (0: until it ends by the record's own rules). With realm ties off it falls back to homage or years of tribute.</summary>
public sealed record TieTerm(TieGrade Grade, double Share, int Years);
