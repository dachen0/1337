namespace Sim.State;

// Ties between rulers (docs/design/orders.md §1, v1 item 1; sim/Systems/Ties*.cs). Not the persons' ties
// (State/Persons.cs TieRecord, between persons): these are a realm's obligations to another realm, or a people's to a
// realm. Saved only while realm_ties_enabled is on (DiplomacyState.Ties is null otherwise).

/// <summary>What a tie obliges (never renumber).</summary>
public enum TieGrade : byte
{
    /// <summary>Embassies and presents for recognition; the overlord gives back a counter-gift.</summary>
    Gifts = 0,
    /// <summary>Regular payment, no men. Any number per subject.</summary>
    Tribute = 1,
    /// <summary>Payment, and the subject follows the overlord to war when called (homage). One per subject: the liege.</summary>
    Service = 2,
}

/// <summary>How a due is paid (never renumber).</summary>
public enum TiePayment : byte
{
    /// <summary>In coin, crown to crown (the ledger's Pay).</summary>
    Coin = 0,
    /// <summary>In kind: with wealth W1 on, grain from the payer's people to the overlord's granary (Deliver); otherwise,
    /// or for a named good, goods the markets carry: bought in the payer's market, carried to the overlord's, sold there.</summary>
    Goods = 1,
    /// <summary>In labour: with wealth W1 on, days worked for the overlord (Labour); off, as <see cref="Goods"/>.</summary>
    Labour = 2,
}

/// <summary>The paths a tie's last payment took (flags): which of coin, market goods, the bands' grain and labour carried it.</summary>
[Flags]
public enum TiePaidBy : byte
{
    None = 0,
    /// <summary>Coin from the payer's treasury (a people: its market) to the overlord's.</summary>
    Coin = 1,
    /// <summary>Market goods, bought at the payer's market, carried and sold at the overlord's (TiesKind.cs).</summary>
    MarketGoods = 2,
    /// <summary>Grain from the payer's holding bands into the overlord's granary (wealth W1's Deliver).</summary>
    BandGrain = 4,
    /// <summary>Days worked for the overlord, booked by wealth W1's Labour.</summary>
    BandLabour = 8,
}

/// <summary>Where a tie came from (never renumber).</summary>
public enum TieOrigin : byte
{
    /// <summary>The world's history at the start (homage, tribute, or a full tie record).</summary>
    Start = 0,
    /// <summary>A peace's terms (homage or years of tribute).</summary>
    Peace = 1,
    /// <summary>A rising that won its independence and settled as a tributary.</summary>
    Rebel = 2,
    /// <summary>A court's demand on a people without a state, which its sum accepted.</summary>
    Demand = 3,
    /// <summary>Homage sworn by any other path (SwearHomage).</summary>
    Homage = 4,
    /// <summary>A subject that refused its overlord under a rival's cover sought that rival's protection (TiesRefusal.cs).</summary>
    Protection = 5,
}

/// <summary>
/// One tie: a subject (a country, or the people of an unheld province) owes its overlord a due at intervals. All gold
/// figures are a year's. While <see cref="Open"/> (from a ruler's death until the renewal six months later) nothing is
/// paid and no one is called to war.
/// </summary>
public sealed class Tie
{
    public int Id;
    /// <summary>The paying country, or -1 for a people without a state (then <see cref="People"/> is its province).</summary>
    public int Subject = -1;
    /// <summary>The province whose people pay, for a tie to a people (-1 for a country).</summary>
    public int People = -1;
    public int Overlord = -1;
    public TieGrade Grade;
    public TiePayment Payment;
    /// <summary>The market good sent when paid in goods (-1: the one with the most value in the payer's market).</summary>
    public int Good = -1;
    /// <summary>The due as a share of the payer's income a year (a people: of what its headmen could hand over).</summary>
    public double Share;
    /// <summary>Months between payments (1 for a peace's instalments and homage, 12 for most, 36 for the bunga mas).</summary>
    public int EveryMonths = 12;
    public int NextDue = -1;
    /// <summary>The token of the pending TieDue event (a later schedule supersedes the earlier).</summary>
    public int Token;
    public int Since;
    /// <summary>The day it ends of itself (a peace's years of tribute), or -1.</summary>
    public int Until = -1;
    /// <summary>Gold owed and not paid; paid first from what the payer has.</summary>
    public double Arrears;
    /// <summary>Gold paid in the current reckoning year, and what was due in it (the court's promise record, Commitments.cs).</summary>
    public double YearPaid, YearDue;
    public int YearFrom = -1;
    public bool Open;
    public int OpenSince = -1;
    /// <summary>The rulers (character ids) of the two ends when it was last made or renewed; a change opens the tie.</summary>
    public int SubjectRuler = -1, OverlordRuler = -1;
    /// <summary>Courier days from the overlord's court to the subject at the last reckoning (orders and news: travel days
    /// by messenger as the grip search counts them, until that design is built).</summary>
    public double Days = -1;
    /// <summary>The day it was last renewed at a death (-1: never).</summary>
    public int Renewed = -1;
    /// <summary>The last day the subject weighed its sum (at most once a year between deaths).</summary>
    public int Weighed = -1;
    public TieOrigin Origin;
    /// <summary>The world's record it came from (history/diplomacy.json), if any.</summary>
    public string? Record;
    /// <summary>The paths the last payment took.</summary>
    public TiePaidBy LastPaidBy;

    // The log's record of the present grade (TiesLog.cs): when it began, the courier days and the payer's strength over
    // the overlord's then, gold due and paid since, and for service the calls answered and refused and the men sent.
    /// <summary>The day the present grade began (made, or renewed lower); -1 in a save from before the log (then <see cref="Since"/>).</summary>
    public int GradeSince = -1;
    public double StartDays = -1, StartStrength = -1;
    public double LifeDue, LifePaid;
    public int CallsAnswered, CallsRefused;
    public double MenSent;
}

/// <summary>Counts since the start (statistics, the plausibility rows and the CLI report).</summary>
public sealed class TieCounts
{
    public int Made, Ended, Opened, Renewed, RenewedLower, Lapsed, Refused, Punished, Absorbed;
    /// <summary>Ties ended because their two ends were at war with each other.</summary>
    public int BrokenByWar;
    public int MadeByPeace, MadeByRebels, MadeOnPeoples;
    /// <summary>Ties of gifts a refusing subject made with the rival whose cover it refused under (TiesRefusal.cs).</summary>
    public int MadeForProtection;
    /// <summary>Weighings opened by an opening against the overlord rather than the year's (TiesRefusal.cs), and the
    /// refusals they ended in; punitive wars declared after the refusal, when the overlord was free.</summary>
    public int OpeningWeighs, OpeningRefusals, PunishedLater;
    /// <summary>Gold paid in coin, the value sent in market goods (at the payer's prices), counter-gifts given back.</summary>
    public double PaidCoin, PaidGoods, Returned;
    /// <summary>With wealth W1 on: the value of grain delivered from the payers' bands (at their grain price) and of the
    /// labour worked (at the landless day wage).</summary>
    public double PaidGrain, PaidLabour;
    /// <summary>Units of each market good sent by payers and arrived at overlords' markets (equal: nothing is lost on the way).</summary>
    public double[] GoodsSent = Array.Empty<double>(), GoodsArrived = Array.Empty<double>();
}

/// <summary>A founder's ties at his death (the after-founder rows): the people tied to him then, followed for 20 years.</summary>
public sealed class TieCircle
{
    public int Overlord;
    public int Day;
    public bool Contested;
    /// <summary>Subjects (country ids, or -1 - province for a people) and their people (thousands) at the death.</summary>
    public List<int> Subjects = new();
    public List<double> People = new();
}

public sealed class TiesState
{
    /// <summary>Ties in id order.</summary>
    public List<Tie> List = new();
    public int NextId = 1;
    public TieCounts Counts = new();
    /// <summary>Overlords' deaths still being followed (at most 20 years), in day order.</summary>
    public List<TieCircle> Circles = new();
    /// <summary>Refusals of a tie whose overlord's pull was above 0.5, for the punished row: followed 3 years.</summary>
    public List<TieRefusal> Refusals = new();
    /// <summary>Refusals followed to their end: punished by a war within 3 years, or not.</summary>
    public int RefusalsPunished, RefusalsCounted;
    /// <summary>The log of ended ties (and grades renewed lower), in the order they ended (TiesLog.cs).</summary>
    public List<EndedTie> Ended = new();
    /// <summary>The day each country last won a battle (TiesRefusal.cs: a new ruler who has won one has his full pull).</summary>
    public Dictionary<int, int> Victories = new();
    /// <summary>The log holds every tie ended since the start (false in a save from before the log).</summary>
    public bool LogFromStart;
}

/// <summary>A refusal being followed (the punished row): a war by the overlord on the subject within three years.</summary>
public sealed class TieRefusal
{
    public int Day, Overlord, Subject;
    public double Pull;
    /// <summary>The overlord's pull at peace (all its strength free, no new-ruler or contest factor; the punished row's
    /// measure); -1 in a save from before (then <see cref="Pull"/>).</summary>
    public double PullAtPeace = -1;
    /// <summary>The grade and share refused (what a punitive war would restore).</summary>
    public TieGrade Grade;
    public double Share;
}
