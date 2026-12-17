namespace Sim.State;

// Assemblies and consent to taxation (docs/design/assemblies.md, sim/Systems/Assemblies*.cs). Plain data with ids only.
// Enum values are stored in saves: never renumber.

/// <summary>The estates an assembly can seat.</summary>
public enum Estate : byte
{
    /// <summary>The realm's lords, each answering for itself (the realm's <c>Lord</c>s).</summary>
    Lords = 0,
    /// <summary>The untracked knights and gentry: the <c>nobles</c> pops, as one bloc.</summary>
    Knights = 1,
    /// <summary>The clergy (one estate until the church's sees are holders).</summary>
    Clergy = 2,
    /// <summary>The towns (one estate until chartered towns are holders).</summary>
    Towns = 3,
    /// <summary>The peasants' representatives, where the realm seats them.</summary>
    Commons = 4,
}

/// <summary>Who collects a grant (state.md's collectors: the estates' receivers, royal receivers, lords).</summary>
public enum Collector : byte
{
    /// <summary>The assembly's own receivers or commissioners: no grip factor, and the practice deepens fully.</summary>
    Estates = 0,
    /// <summary>Royal receivers: their yield falls with the crown's grip.</summary>
    Crown = 1,
    /// <summary>Each lord in its own lands, at its compliance.</summary>
    Lords = 2,
}

/// <summary>What a grant is asked for, as the estates see the realm's situation.</summary>
public enum AskPurpose : byte
{
    /// <summary>No war and no debts to speak of.</summary>
    None = 0,
    /// <summary>The realm is attacked (and perhaps invaded).</summary>
    Defence = 1,
    /// <summary>A war the crown began.</summary>
    War = 2,
    /// <summary>A war for an ally.</summary>
    Ally = 3,
    /// <summary>To pay the crown's debts.</summary>
    Debts = 4,
}

public enum SessionStatus : byte
{
    /// <summary>Writs sent; members on the road.</summary>
    Summoned = 0,
    /// <summary>Sitting and debating.</summary>
    Sitting = 1,
    /// <summary>The estates have answered; the crown must answer their petitions.</summary>
    Answered = 2,
    /// <summary>Over: the grant (if any) is being collected.</summary>
    Closed = 3,
    /// <summary>Called off (the realm fell, or its capital).</summary>
    Cancelled = 4,
}

public enum AssemblyAnswer : byte
{
    None = 0,
    /// <summary>Granted in full.</summary>
    Full = 1,
    /// <summary>Granted in part.</summary>
    Part = 2,
    /// <summary>Granted on conditions: the petitions tied to it must be granted for the whole of it.</summary>
    Conditions = 3,
    /// <summary>Refused.</summary>
    Refused = 4,
}

public enum PetitionStatus : byte
{
    Open = 0,
    Granted = 1,
    Refused = 2,
    /// <summary>Left unanswered until it lapsed: counts as refused.</summary>
    Lapsed = 3,
    /// <summary>The session ended without it (the realm fell).</summary>
    Withdrawn = 4,
}

/// <summary>One named reason behind a stance (a saved copy of a breakdown line).</summary>
public sealed class AssemblyReason
{
    public string Label = "";
    public double Value;
}

/// <summary>The assemblies of the world: one per realm whose type needs consent, their sessions, grants and petitions.</summary>
public sealed class AssemblyWorld
{
    /// <summary>Every assembly there has been, indexed by id (one per country at most).</summary>
    public List<Assembly> Assemblies = new();
    /// <summary>Open sessions and the recent past ones of each assembly, by id.</summary>
    public List<AssemblySession> Sessions = new();
    /// <summary>Grants being collected and the recent past ones of each assembly, by id (the rows of state.md's collection chain).</summary>
    public List<Grant> Grants = new();
    /// <summary>Open petitions and the recent past ones of each assembly, by id.</summary>
    public List<Petition> Petitions = new();
    public int NextSession = 1, NextGrant = 1, NextPetition = 1;
    // World counters since the start (plausibility checks).
    public int Sittings, GrantsMade, Refusals, Levies, BrokenPromises, PerpetualGrants;
}

/// <summary>A realm's assembly: its kind, the depth of its practice, its grievances and the crown's promises to it.</summary>
public sealed class Assembly
{
    public int Id;
    public int Country = -1;
    /// <summary>Kind (common/assemblies "kinds"), from the realm type.</summary>
    public string Kind = "";
    /// <summary>Depth of the practice, 0..1: collection, conditions, the price of ruling without it.</summary>
    public double Depth;
    /// <summary>Who collects its grants unless a concession says otherwise.</summary>
    public Collector Collector;
    /// <summary>Gold one standard subsidy brings (the frozen assessed quota), and the day it was assessed.</summary>
    public double Quota;
    public int AssessedDay;
    /// <summary>The perpetual tax being collected (a grant id), or -1.</summary>
    public int Perpetual = -1;
    /// <summary>The session summoned or sitting now, or -1.</summary>
    public int Session = -1;
    /// <summary>Days of the last sitting, the last grant, the last ask, the last refusal, the last levy without consent (-1: never).</summary>
    public int LastMet = -1, LastGrant = -1, LastAsk = -1, LastRefusal = -1, LastLevy = -1;
    /// <summary>Months at war over about the last ten years (a decaying count).</summary>
    public double WarMonths;
    /// <summary>Sittings, lay grants and levies without consent in the last ten years, with their weight as use (§7).</summary>
    public List<AssemblyUse> Uses = new();
    public List<AssemblyGrievance> Grievances = new();
    public List<Promise> Promises = new();
    /// <summary>The realm's confiscations and kept lands when last looked at (a new one is a grievance).</summary>
    public int SeizedSeen;
    /// <summary>Stage last recorded: 0 no longer summoned, 1 summoned, 2 regular, 3 holds the purse.</summary>
    public int Stage = 1;
    // Counters since the start.
    public int Sittings, Grants, Refusals, Levies, Broken, Founded;
    public double GrantedGold, CollectedGold;
}

/// <summary>One use of the practice (a sitting, a grant, a levy without consent) and its weight.</summary>
public sealed class AssemblyUse
{
    public int Day;
    public double Weight;
}

/// <summary>Something the estates complain of. <see cref="Size"/> is its stance points as of <see cref="Day"/>; it halves by its kind's half-life.</summary>
public sealed class AssemblyGrievance
{
    public string Kind = "";
    public double Size;
    /// <summary>Day of the size (refreshed while its cause lasts), and day it first arose.</summary>
    public int Day, Since;
    /// <summary>Estates it touches (bit per <see cref="Estate"/>); 0 means the kind's own.</summary>
    public int Estates;
    public string Detail = "";
}

/// <summary>A promise the crown made for a grant (a concession), and until when it holds.</summary>
public sealed class Promise
{
    /// <summary>Concession id.</summary>
    public string Kind = "";
    public int Since, Until;
    public int Session = -1;
    /// <summary>The realm's debasements and confiscations when it was made (a later one breaks a promise watching it).</summary>
    public int Debasements, Confiscations;
}

/// <summary>What the crown asks for.</summary>
public sealed class Ask
{
    /// <summary>Standard subsidies (lay grant); 0 to ask the clergy only.</summary>
    public double Subsidies;
    /// <summary>Clerical tenths.</summary>
    public double Tenths;
    /// <summary>Form of the lay tax (common/assemblies "forms").</summary>
    public string Form = "movables";
    /// <summary>A tax for ever, collected by the crown's officials.</summary>
    public bool Perpetual;
    /// <summary>Concessions the crown offers with the ask.</summary>
    public List<string> Concessions = new();
}

/// <summary>A session of an assembly: the ask, the members' votes, the estates' answers and what came of it.</summary>
public sealed class AssemblySession
{
    public int Id;
    public int Assembly;
    public int Country;
    /// <summary>Where it sits (a province).</summary>
    public int Place;
    public int Summoned, Opens, Decides, Closed = -1;
    public SessionStatus Status;
    public Ask Ask = new();
    /// <summary>The situation as the estates saw it on the day they answered.</summary>
    public AskPurpose Purpose;
    public int War = -1, Enemy = -1;
    public AssemblyAnswer Answer;
    /// <summary>Share of the lay ask granted without the petitions, and with the tied ones granted; the clergy's share of the tenths.</summary>
    public double Share, ConditionalShare, TenthShare;
    /// <summary>Share finally granted (after the crown answered the petitions).</summary>
    public double Granted;
    public double AskedGold, GrantedGold;
    /// <summary>The lay grant and the clergy's grant made (-1: none).</summary>
    public int Grant = -1, TenthGrant = -1;
    public double Hospitality;
    public List<EstateAnswer> Estates = new();
    /// <summary>Every member's vote (kept for the last few sessions of each assembly).</summary>
    public List<MemberVote> Votes = new();
}

/// <summary>An estate's answer: its weight in the vote, the share it grants and its main reasons (weighted over its members).</summary>
public sealed class EstateAnswer
{
    public Estate Estate;
    public string Name = "";
    /// <summary>Gold a month of income behind it, and its share of the vote.</summary>
    public double Weight, Vote;
    public double Share, ShareWithPetitions;
    /// <summary>Its answer on the clergy's tenths (clergy only), or -1.</summary>
    public double TenthShare = -1;
    public List<AssemblyReason> Reasons = new();
}

/// <summary>A member's vote: weight, points, share and reasons.</summary>
public sealed class MemberVote
{
    public Estate Estate;
    /// <summary>The lord (realm <c>Lord</c> id), or -1 for a bloc.</summary>
    public int Lord = -1;
    public string Name = "";
    public double Weight, Points, Share;
    public List<AssemblyReason> Reasons = new();
}

/// <summary>
/// A petition the estates present with their answer: the concession they ask, the grievance it would redress, what it
/// adds to the grant, and the crown's answer. An item of business for the player (AnswerPetitionCmd).
/// </summary>
public sealed class Petition
{
    public int Id;
    public int Session;
    public int Assembly;
    public int Country;
    /// <summary>Concession asked (common/assemblies "concessions").</summary>
    public string Concession = "";
    /// <summary>Grievance it redresses, or empty.</summary>
    public string Grievance = "";
    /// <summary>Estates asking (bit per <see cref="Estate"/>).</summary>
    public int Estates;
    /// <summary>Share of the lay ask it adds if granted; tied to the grant when large enough.</summary>
    public double Gain;
    public bool Condition;
    public PetitionStatus Status;
    public int Day, Lapses, Answered = -1;
    /// <summary>Why the estates ask (their grievance and what it costs them), as lines.</summary>
    public List<AssemblyReason> Reasons = new();
}

/// <summary>
/// A tax being collected: a grant of an assembly, or a levy without consent. One row of state.md's collection chain:
/// channel (lay or clerical), collector, rate, consent, end, last gross and net.
/// </summary>
public sealed class Grant
{
    public int Id;
    public int Assembly;
    public int Country;
    /// <summary>The session that granted it, or -1 for a levy without consent.</summary>
    public int Session = -1;
    public int Day;
    /// <summary>Form (common/assemblies "forms").</summary>
    public string Form = "";
    /// <summary>Standard subsidies (or tenths) it amounts to.</summary>
    public double Units;
    public bool Consent = true;
    /// <summary>Spent only on the war: collection stops at the peace, and none of it feeds the household.</summary>
    public bool Appropriated;
    /// <summary>A tax for ever.</summary>
    public bool Perpetual;
    /// <summary>What it brings in first repays the forced loans.</summary>
    public bool RepayForced;
    public Collector Collector;
    public AskPurpose Purpose;
    public int War = -1;
    /// <summary>Gross gold it was meant to raise over its term (a year's worth for a perpetual tax).</summary>
    public double Amount;
    /// <summary>Rate a month by pop class index, then the lords' slot: share of output, or gold per thousand heads for a head tax.</summary>
    public double[] Rates = Array.Empty<double>();
    /// <summary>Share of each class's yearly income it takes (at the grant; the lords' slot last), for satisfaction and stances.</summary>
    public double[] Burden = Array.Empty<double>();
    public int Months, MonthsDone;
    /// <summary>Day it ends (int.MaxValue for a perpetual tax).</summary>
    public int Until = int.MaxValue;
    /// <summary>Gross paid by the taxpayers and net reaching the treasury, in all and last month.</summary>
    public double Paid, Collected, LastGross, LastNet;
    public bool Ended;
    /// <summary>Provinces of the realm and score in the war it was granted for, at the grant ("the last grant was wasted").</summary>
    public int Provinces;
    public double Score;
}
