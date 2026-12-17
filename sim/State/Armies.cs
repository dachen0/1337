using System.Text.Json.Serialization;

namespace Sim.State;

/// <summary>
/// Who raised an army, and so who pays it, who commands it, when it goes home and whose pool its losses fall on
/// (docs/design/armies.md). Stored in saves: never renumber.
/// </summary>
public enum ArmySource : byte
{
    /// <summary>Men the crown arrayed on its own domain, paid by the crown while they serve.</summary>
    Crown = 0,
    /// <summary>The crown's household: its standing, paid men-at-arms and archers (and companies taken into its pay).</summary>
    Household = 1,
    /// <summary>A lord's contingent (<see cref="Army.SourceId"/> = lord id): serves its term, then goes home unless paid.</summary>
    Lord = 2,
    /// <summary>A hired company (<see cref="Army.SourceId"/> = company id): fights for monthly pay under its captain.</summary>
    Company = 3,
    /// <summary>Reserved for town militias and leagues (towns' work): a town's own men.</summary>
    Town = 4,
}

/// <summary>What the crown asks of a lord's contingent. Stored in saves: never renumber.</summary>
public enum ObjectiveKind : byte
{
    /// <summary>No objective: the lord follows the host or chooses its own goal.</summary>
    None = 0,
    /// <summary>Lay siege to (or help besiege) a province.</summary>
    Besiege = 1,
    /// <summary>Hold a province of the realm against the enemy.</summary>
    Defend = 2,
    /// <summary>Raid the enemy's land around a province (the chevauchée).</summary>
    Raid = 3,
}

/// <summary>What the crown offers a lord to take an objective. Stored in saves: never renumber.</summary>
public enum Incentive : byte
{
    None = 0,
    /// <summary>The crown pays the contingent's wages while it serves the objective.</summary>
    Pay = 1,
    /// <summary>The crown promises the lord the province (granted to it if the crown wins it in the peace).</summary>
    Land = 2,
    /// <summary>The lord keeps all the plunder its men take (the crown forgoes its third).</summary>
    Plunder = 3,
}

/// <summary>What a lord's contingent is doing. Stored in saves: never renumber.</summary>
public enum ContingentStance : byte
{
    /// <summary>Following the crown's objective.</summary>
    Following = 0,
    /// <summary>Pursuing the lord's own goal (defending its lands, raiding for plunder, joining the host).</summary>
    OwnGoal = 1,
    /// <summary>Marching home: its service is over, the war has ended or the lord has had enough.</summary>
    GoingHome = 2,
}

/// <summary>
/// Armies by source (docs/design/armies.md): the realm's lords' contingents and their service, the world's free
/// companies, per-realm muster terms, the questions put to the player, and counters for the plausibility checks.
/// Lives in <see cref="GameState.Musters"/>.
/// </summary>
public sealed class MusterState
{
    /// <summary>Lords' contingents mustering, in the field or marching home (ended ones are removed).</summary>
    public List<Contingent> Contingents = new();
    /// <summary>Free companies of the world, hired or roaming (dissolved ones are removed).</summary>
    public List<Company> Companies = new();
    /// <summary>Per lord id: men out of its lands and lost from them, and its service this year.</summary>
    public List<LordService> Lords = new();
    /// <summary>Per country id: muster terms and what has been raised for each war.</summary>
    public List<CountryMuster> Countries = new();
    /// <summary>Questions waiting for the player (terms ending, arrears demanded, service offered, refusals).</summary>
    public List<MusterRequest> Requests = new();
    public int NextContingentId = 1, NextCompanyId = 1, NextRequestId = 1;
    /// <summary>The armies system's own random stream (seeded from the game's seed at the start).</summary>
    public Rng Rng = new(1);
    public ArmyCounters Stats = new();
}

/// <summary>
/// A lord's contingent for one war: promised (mustering, no army yet), then an army in the field
/// (<see cref="ArmyId"/>), until it marches home and its men return to the lord's lands.
/// </summary>
public sealed class Contingent
{
    public int Id;
    public int Lord;
    /// <summary>Realm the contingent serves (the lord's realm when it was summoned).</summary>
    public int Realm;
    public int War;
    /// <summary>The army once the men have mustered at the lord's seat; -1 while mustering.</summary>
    public int ArmyId = -1;
    /// <summary>Day summoned, day the men are due at the lord's seat, day they mustered.</summary>
    public int Summoned, Arrives, Mustered = -1;
    /// <summary>Day their term of service ends (unpaid: the realm's custom; paid: a paid term). int.MaxValue: bound to the cause.</summary>
    public int ServiceEnds = int.MaxValue;
    /// <summary>Men raised from the lord's retinue and from its levy.</summary>
    public double FromRetinue, FromLevy;
    /// <summary>Men who deserted (they went home: back to the lord's pool, not lost).</summary>
    public double Deserted;
    /// <summary>The crown pays their wages (a paid summons, an extension, or pay offered as an incentive).</summary>
    public bool Paid;
    /// <summary>The crown will pay to keep them when the term ends (an order the player or AI gives in advance).</summary>
    public bool Retain;
    /// <summary>Raised for a rising (they fight for their own cause: no term, no pay).</summary>
    public bool Rising;
    public ObjectiveKind Objective;
    public int ObjectiveProvince = -1;
    public Incentive Incentive;
    public ContingentStance Stance;
    /// <summary>The lord's own goal when it does not follow the objective (a province), or -1.</summary>
    public int OwnTarget = -1;
    /// <summary>Why the lord does what it does now (the headline of its reasons).</summary>
    public string Why = "";
    /// <summary>Gold the crown has paid this contingent, and days of paid service.</summary>
    public double PaidGold;
    public int PaidDays;
    /// <summary>Plunder the lord's men took (the lord's).</summary>
    public double Plunder;
    /// <summary>Token for the scheduled end of service (events of older tokens are stale).</summary>
    public int Token;
    /// <summary>Day of the lord's last decision about the objective.</summary>
    public int Decided = -1;

    [JsonIgnore] public double Raised => FromRetinue + FromLevy;
}

/// <summary>
/// A free company: a captain (a character) and his men, who fight for whoever pays. Hired, it is an army of its
/// employer (<see cref="ArmyId"/>); free, it roams and ravages where it stands (<see cref="Location"/>).
/// </summary>
public sealed class Company
{
    public int Id;
    public string Name = "";
    /// <summary>Character leading the company, or -1 between captains.</summary>
    public int Captain = -1;
    public double Men;
    /// <summary>Province where a free company stands (a hired one is where its army is).</summary>
    public int Location = -1;
    /// <summary>Country that pays it, or -1 when free.</summary>
    public int Employer = -1;
    public int ArmyId = -1;
    public int Formed;
    /// <summary>Day hired and day the contract ends; day it entered its employer's service without a break (for standing companies).</summary>
    public int Hired = -1, ContractEnds = -1, ServingSince = -1;
    /// <summary>Gold a month the contract pays (fixed for the contract).</summary>
    public double Price;
    /// <summary>Pay days missed in a row, and gold owed.</summary>
    public int MonthsUnpaid;
    public double Arrears;
    /// <summary>Gold the company holds (plunder, extortion, pay): it lives on it while free.</summary>
    public double Purse;
    /// <summary>A realm that bought the company off, and until when it keeps away.</summary>
    public int BoughtOffBy = -1, BoughtOffUntil = -1;
    /// <summary>Token for its monthly day and the contract's end.</summary>
    public int Token;
    /// <summary>Contracts it has had, and with how many employers (statistics; rehiring of captains).</summary>
    public int Contracts, Rehired;
    public int LastEmployer = -1;
    /// <summary>The employer has said it will renew the contract when it ends.</summary>
    public bool Renew;
}

/// <summary>What a lord has out in the field and has lost, and its customary service this year.</summary>
public sealed class LordService
{
    /// <summary>Men of the lord's levy now in the field.</summary>
    public double LevyOut;
    /// <summary>Men of the lord's levy lost (killed, captured); refilled over the manpower recovery time.</summary>
    public double LevyLost;
    /// <summary>Days of unpaid service done this year, and the year.</summary>
    public int ServedDays, ServedYear;
    /// <summary>Wars the lord was summoned to, answered and refused (statistics).</summary>
    public int Summoned, Answered, Refused;
    /// <summary>The war the lord last answered a summons to, and its backing then (its ports follow it: ArrestCompliance).</summary>
    public int BackedWar = -1;
    public double Backing;
}

/// <summary>A realm's muster terms and the wars it has summoned its lords to.</summary>
public sealed class CountryMuster
{
    /// <summary>The crown offers wages to the lords it summons (paid service) instead of their unpaid customary service.</summary>
    public bool PayContingents;
    /// <summary>Wars for which the lords were summoned (ids), so a war is mustered once (more only by a new summons).</summary>
    public List<int> Mustered = new();
    /// <summary>Last day the lords were summoned, and whether the realm consented (realm types that need consent).</summary>
    public int LastSummons = -1;
    public bool Consented = true;
    /// <summary>Days at war lately (grows a month at a time at war, fades at half that pace in peace): long wars breed companies.</summary>
    public int WarDays;
    /// <summary>The crown keeps a household (it had one at the start, or formed or took one in since): one it loses
    /// (beaten, starved, dismissed for debt) it re-forms when its budget carries it.</summary>
    public bool KeepsHousehold;
}

/// <summary>Kinds of question the armies system puts to the player. Stored in saves: never renumber.</summary>
public enum MusterRequestKind : byte
{
    /// <summary>A contingent's term is ending: keep it for pay, or let it go.</summary>
    TermEnding = 0,
    /// <summary>A company demands its arrears: pay them, or refuse.</summary>
    Arrears = 1,
    /// <summary>A company offers its service (free, or deserting an unpaying enemy).</summary>
    Offer = 2,
    /// <summary>A lord refused the summons (or sent few): offer it pay, or accept the refusal.</summary>
    Refusal = 3,
    /// <summary>A company's contract is ending: renew it, or release the company.</summary>
    ContractEnding = 4,
}

/// <summary>
/// A question for the player, as a plain record (the realm's business will adopt it): the asker, the record it is
/// about, accept and refuse run ordinary commands, and the reasons are the deciding code's own breakdown.
/// </summary>
public sealed class MusterRequest
{
    public int Id;
    public MusterRequestKind Kind;
    public int Country;
    /// <summary>The contingent (TermEnding, Refusal: the lord id) or company the question is about.</summary>
    public int Subject;
    public int Raised, Lapses;
    /// <summary>The war the question is about (a refusal), or -1.</summary>
    public int War = -1;
    /// <summary>Gold the accept answer costs (a month's pay, the arrears, the first month).</summary>
    public double Cost;
}

/// <summary>Running counters for the plausibility checks (the collector reads them).</summary>
public sealed class ArmyCounters
{
    /// <summary>Wars an AI crown put off because its lords opposed them, and wars it went ahead with after asking.</summary>
    public int WarsPutOff, WarsBacked;
    public int Summons, Answers, Refusals, PaidSummons, PaidAnswers;
    public int UnpaidTermsServed;
    public double MenOwed, MenSent;
    public int ContingentsHome;
    public double ServiceDaysSum, UnpaidDaysSum, PaidDaysSum;
    public int PaidContingents;
    public int CompaniesHired, CompaniesDeserted, CompaniesTurned, CompaniesBroken, CompaniesBoughtOff, CompaniesFormed, CompaniesDissolved, CompaniesStanding;
    public double ContractDaysSum;
    public int ContractsEnded;
    public double CompanyPlunder, Extorted;
    public int UnpaidPlunderMonths;
}
