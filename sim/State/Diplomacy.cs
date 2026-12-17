namespace Sim.State;

// Diplomatic state: alliances, guarantees, homage, tribute, claims from lost land, remembered grievances,
// pending calls to arms, each country's trust and standing, and the record of past wars.
// Everything is ids and plain values, kept in stable (insertion) order. Enum values are stored in saves: never renumber.

/// <summary>What the attackers declared they are fighting for. Set at the declaration and shown to everyone.</summary>
public enum WarAimKind : byte
{
    /// <summary>Take named provinces without a right to them.</summary>
    Conquest = 0,
    /// <summary>Press a claim: named provinces the attacker has a right to (lost land, kin, an inheritance).</summary>
    Claim = 1,
    /// <summary>Make the enemy pay a yearly tribute for some years.</summary>
    Tribute = 2,
    /// <summary>Make the enemy's ruler do homage: a subject who pays and follows the overlord to war.</summary>
    Subjugation = 3,
    /// <summary>Make the enemy admit defeat (standing and reparations, no land).</summary>
    Humble = 4,
    /// <summary>Rebels fighting to be free of their former liege (used by revolts).</summary>
    Independence = 5,
    /// <summary>Rebels fighting for their own crown: to put a claimant on it, or to force a council on the king (Succession).</summary>
    Throne = 6,
    /// <summary>Rebels fighting for redress of grievances: terms that bind the crown, never a new realm (Succession).</summary>
    Redress = 7,
}

public enum AllianceKind : byte
{
    /// <summary>Each comes to the other's aid when attacked.</summary>
    Defensive = 0,
    /// <summary>Each may also call the other into wars it starts.</summary>
    Full = 1,
}

public enum ClaimKind : byte
{
    /// <summary>Land the claimant lost in a war within living memory.</summary>
    Lost = 0,
    /// <summary>Land next to the claimant whose people share its culture (not the holder's).</summary>
    Cultural = 1,
    /// <summary>The claimant's ruler descends from the holder's ruling house: a claim to the whole inheritance.</summary>
    Dynastic = 2,
    /// <summary>A claim recorded in diplomacy with its own origin and date (<see cref="ProvinceClaim"/>): a world's opening claims.</summary>
    Recorded = 3,
}

/// <summary>Why a call to arms was sent. Decides how strong the obligation is.</summary>
public enum CallKind : byte
{
    /// <summary>A defensive or full ally was attacked.</summary>
    Defensive = 0,
    /// <summary>A full ally started a war.</summary>
    Offensive = 1,
    /// <summary>The guarantor of an attacked country.</summary>
    Guarantee = 2,
    /// <summary>A subject owes its overlord service in war.</summary>
    Service = 3,
    /// <summary>An overlord protects an attacked subject.</summary>
    Protection = 4,
}

/// <summary>Remembered deeds that colour one country's opinion of another, fading over the years.</summary>
public enum GrievanceKind : byte
{
    /// <summary>Fought a war against us.</summary>
    War = 0,
    /// <summary>Took land from us in a peace.</summary>
    TookLand = 1,
    /// <summary>Broke a truce with us.</summary>
    BrokeTruceWithUs = 2,
    /// <summary>Broke a truce with someone else (a bad name).</summary>
    BrokeTruce = 3,
    /// <summary>Refused our call to arms.</summary>
    RefusedCall = 4,
    /// <summary>Answered our call to arms.</summary>
    AnsweredCall = 5,
    /// <summary>Attacked us without a claim or a grievance.</summary>
    UnjustWarOnUs = 6,
    /// <summary>Attacked a neighbour of ours without a claim.</summary>
    Aggression = 7,
    /// <summary>Made a separate peace and left us in a war.</summary>
    Deserted = 8,
    /// <summary>Forced us to admit defeat.</summary>
    Humbled = 9,
    /// <summary>Broke off an alliance with us.</summary>
    BrokeAlliance = 10,
    /// <summary>Renounced the homage it owed us.</summary>
    RenouncedHomage = 11,
    /// <summary>Failed to pay the tribute it owes us.</summary>
    UnpaidTribute = 12,
    /// <summary>Turned down our proposal (an alliance, a guarantee, a truce).</summary>
    Rebuffed = 13,
    /// <summary>Did not pay the gold it promised us in a peace (court step 4: CourtStep4.cs).</summary>
    BrokePayment = 14,
}

public enum WarResult : byte
{
    Ongoing = 0,
    /// <summary>Peace with nothing changing hands.</summary>
    WhitePeace = 1,
    AttackersWon = 2,
    DefendersWon = 3,
    /// <summary>One side ceased to exist (annexed).</summary>
    Ended = 4,
    /// <summary>A dispute under a truce that nobody pressed for a generation.</summary>
    Lapsed = 5,
}

/// <summary>What happened in a war, for its history in the war panel.</summary>
public enum WarEventKind : byte
{
    Declared = 0,
    Joined = 1,
    SeparatePeace = 2,
    /// <summary>A truce inside the war: the fighting stops, the dispute stays open.</summary>
    Truce = 3,
    Renewed = 4,
    /// <summary>The war resumed before its truce ran out.</summary>
    Broken = 5,
    /// <summary>The war resumed after its truce ran out.</summary>
    Resumed = 6,
    Ended = 7,
    Lapsed = 8,
    Left = 9,
}

public sealed class WarEvent
{
    public int Day;
    public WarEventKind Kind;
    /// <summary>The country that acted (declared, joined, made a separate peace, broke the truce), or -1.</summary>
    public int Country = -1;
    /// <summary>The other party (a separate peace's counterpart), or -1.</summary>
    public int Other = -1;
    /// <summary>Years of a truce or a renewal.</summary>
    public int Years;
}

/// <summary>What an AI ruler proposes to the human player, answered in the diplomacy panel.</summary>
public enum ProposalKind : byte
{
    Alliance = 0,
    /// <summary>The proposer asks the player to guarantee its lands.</summary>
    GuaranteeRequest = 1,
    /// <summary>A truce inside a war that is being fought.</summary>
    Truce = 2,
    /// <summary>Renewing the truce of a suspended war.</summary>
    Renewal = 3,
}

/// <summary>
/// An AI ruler's offer waiting for the human player's answer (as <see cref="PeaceOffer"/> for peace): an alliance, a
/// request for a guarantee, a truce inside a war or its renewal. A plain record: <c>Simulation.ProposalInvalid</c>
/// says whether it still stands, <c>ProposalReasons</c> gives the offerer's reasons, <c>AiAcceptsProposal</c> what
/// an AI receiver would answer; <c>AnswerProposalCmd</c> accepts or refuses it; unanswered by <see cref="Until"/> it
/// lapses as a refusal.
/// </summary>
public sealed class Proposal
{
    public int Id;
    public ProposalKind Kind;
    public int From, To;
    /// <summary>Alliance proposals: defensive or full.</summary>
    public AllianceKind Alliance;
    /// <summary>Truce and renewal: the war.</summary>
    public int WarId = -1;
    /// <summary>Truce and renewal: its term in years.</summary>
    public int Years;
    /// <summary>The day it was made and the day it lapses unanswered.</summary>
    public int Day, Until;
}

public sealed class Alliance
{
    /// <summary>The two members, A &lt; B.</summary>
    public int A, B;
    public AllianceKind Kind;
    public int Since;
    /// <summary>The rulers who swore it. An alliance binds the persons: it lapses when either ruler changes.</summary>
    public int RulerA = -1, RulerB = -1;
}

/// <summary>A one-sided promise to defend a country.</summary>
public sealed class Guarantee
{
    public int Guarantor, Protected;
    public int Since;
    public int Ruler = -1;
}

/// <summary>A subject ruler has done homage to an overlord: pays a share of its income and owes service in war.</summary>
public sealed class Homage
{
    public int Overlord, Subject;
    public int Since;
}

/// <summary>Tribute (or a ransom in instalments) owed under a peace treaty.</summary>
public sealed class TributeDue
{
    public int Payer, Receiver;
    public double Monthly;
    public int Until;
    /// <summary>Months in which nothing could be paid.</summary>
    public int Missed;
}

/// <summary>A province changing hands, kept for claims on lost land and for how fast a realm grows. Only actual
/// transfers (<c>Simulation.TransferProvince</c>): a claim without a transfer is a <see cref="ProvinceClaim"/>.</summary>
public sealed class Cession
{
    public int Province;
    public int From, To;
    public int Day;
}

public sealed class Grievance
{
    /// <summary>The country that remembers.</summary>
    public int From;
    /// <summary>The country remembered.</summary>
    public int Against;
    public GrievanceKind Kind;
    /// <summary>Opinion change when new; fades linearly to nothing over <see cref="Years"/>.</summary>
    public double Value;
    public int Day;
    public int Years;
}

/// <summary>A call to arms waiting for an answer (the AI answers the next day; the player has some weeks).</summary>
public sealed class CallToArms
{
    public int WarId;
    public int Caller;
    public int Called;
    /// <summary>True if the call is to join the attacking side.</summary>
    public bool Attackers;
    public CallKind Kind;
    /// <summary>The day the call was made and the day it lapses unanswered (as a refusal).</summary>
    public int Day, Until;
    /// <summary>0: called by the side's leader; 1: by an ally that joined; 2: by an ally of that ally.</summary>
    public int Depth;
}

/// <summary>A country's diplomatic reputation.</summary>
public sealed class CountryDiplomacy
{
    /// <summary>0..100: how far other rulers trust its word. Broken truces, refused calls and renounced oaths cost trust.</summary>
    public double Trust = 60;
    /// <summary>-100..100: the ruler's standing from wars won and lost, just and unjust. Fades over the years.</summary>
    public double Standing;
}

/// <summary>An ended war, for statistics and history.</summary>
public sealed class PastWar
{
    public int Id;
    public string Name = "";
    public WarAimKind Aim;
    public bool Justified;
    /// <summary>Leaders of the two sides when the war ended.</summary>
    public int Attacker = -1, Defender = -1;
    public int Start, End;
    public int Attackers, Defenders;
    public WarResult Outcome;
    public int ProvincesCeded;
    public int SeparatePeaces;
    /// <summary>Payments at the peace: gold, years of tribute, homage sworn.</summary>
    public double Gold;
    public int TributeYears;
    public bool Homage;
    public bool Paid => Gold > 0 || TributeYears > 0;
    /// <summary>Every country on each side when the war ended (leaders first).</summary>
    public List<int> AttackerIds = new(), DefenderIds = new();
    /// <summary>Truces inside the war, and its whole history.</summary>
    public int Truces;
    public List<WarEvent> Events = new();
}

public sealed class DiplomacyStats
{
    public int WarsStarted;
    public int CallsMade;
    public int CallsHonoured;
    /// <summary>Refusals with a good excuse (a truce with the enemy, allied to both sides).</summary>
    public int CallsExcused;
    public int SeparatePeaces;
    public int TrucesBroken;
    public int UnjustWars;
    public int AlliancesFormed;
    public int AlliancesLapsed;
    public int AlliancesBroken;
    public int HomagesSworn;
    /// <summary>Truces inside wars (suspensions), their renewals, breaches (resumed early) and resumptions after expiry.</summary>
    public int WarTruces;
    public int WarTrucesRenewed;
    public int WarTrucesBroken;
    public int WarsResumed;
    public int DisputesLapsed;
    public int ChainCalls;
    public int SubjectsAbsorbed;
}

/// <summary>How much a country fears another, assessed on the first of each month (see Simulation.AssessThreats).</summary>
public sealed class Fear
{
    public int From;
    public int Of;
    public double Value;
}

public sealed class DiplomacyState
{
    public List<Alliance> Alliances = new();
    public List<Guarantee> Guarantees = new();
    public List<Homage> Homages = new();
    public List<TributeDue> Tributes = new();
    public List<Cession> Cessions = new();
    public List<Grievance> Grievances = new();
    public List<CallToArms> Calls = new();
    /// <summary>Indexed by country id; grown on demand (countries can appear during the game).</summary>
    public List<CountryDiplomacy> Countries = new();
    /// <summary>The month's threat assessment, sorted by From then Of (stored so that a game loaded mid-month goes on identically).</summary>
    public List<Fear> Fears = new();
    public List<PastWar> History = new();
    public DiplomacyStats Stats = new();
    /// <summary>Wars under a truce (or whose truce has run out), their aims still open; sorted by id. Not in State.Wars.</summary>
    public List<War> Suspended = new();
    /// <summary>Offers from AI rulers waiting for the human player's answer.</summary>
    public List<Proposal> Proposals = new();
    public int NextProposalId;
    /// <summary>Claims recorded with their own origin and date (sim/Systems/ProvinceClaims.cs), in the order recorded; null,
    /// and not saved, in a world that has none (the fictional world), so its saves and hashes are unchanged.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<ProvinceClaim>? ProvinceClaims;
    /// <summary>Ties between rulers (orders.md §1; sim/Systems/Ties*.cs); null, and not saved, while realm_ties_enabled is off.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TiesState? Ties;
}
