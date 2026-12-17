using System.Text.Json.Serialization;

namespace Sim.State;

// Contested successions, depositions and wars for the throne (docs/design/succession_wars.md). Plain data with ids only,
// kept in stable (insertion) order. Enum values are stored in saves: never renumber.

/// <summary>Why a character holds a recorded claim to a crown (claims by law and blood are computed, not recorded).</summary>
public enum ClaimBasis : byte
{
    /// <summary>A ruler who was deposed (or set aside), and his heirs after him.</summary>
    Deposed = 0,
    /// <summary>A candidate who lost a contest for the crown and kept his backers' memory.</summary>
    LostContest = 1,
    /// <summary>The lords swore to him as the heir (a compromise, or bought by the crown).</summary>
    SwornHeir = 2,
    /// <summary>The heir of a claimant who died: the claim passed to him.</summary>
    Inherited = 3,
    /// <summary>A pretender by blood whom a foreign ruler backs (in a contest or a war for the throne).</summary>
    Backed = 4,
}

/// <summary>What a rising of lords wants, stated when it starts (docs/design/succession_wars.md, "Civil war").</summary>
public enum RisingAim : byte
{
    /// <summary>Redress of the grievances in the rebels' loyalty: terms that bind the crown, or the rising is crushed.</summary>
    Liberties = 0,
    /// <summary>To replace or control the king: a claimant crowned, or a council forced on him. The realm stays whole.</summary>
    Crown = 1,
    /// <summary>To leave the realm: only a coherent edge that could stand alone.</summary>
    Independence = 2,
}

/// <summary>Why a contest for the crown is open.</summary>
public enum ContestKind : byte
{
    /// <summary>The ruler died and the heir by law is weak, or a rival strong: the lords choose.</summary>
    Succession = 0,
}

/// <summary>How a contest, a demand or a war for the throne ended (statistics, history).</summary>
public enum ContestOutcome : byte
{
    Open = 0,
    /// <summary>The provisional ruler (the heir by law) was accepted.</summary>
    HeirAccepted = 1,
    /// <summary>The lords chose another candidate without a war.</summary>
    RivalChosen = 2,
    /// <summary>The losers' backers rose: a war for the throne.</summary>
    War = 3,
    /// <summary>The losers' backers submitted with a grievance.</summary>
    Submitted = 4,
}

/// <summary>A recorded claim to a crown: who, on what basis, since when, whether pressed, and who backs it.</summary>
public sealed class Claim
{
    public int Id;
    public int Claimant;
    /// <summary>The country whose crown is claimed.</summary>
    public int Realm;
    public ClaimBasis Basis;
    public int Since;
    /// <summary>The claimant presses it (an exile seeking backers, a loser of a contest): he is a candidate for a rising.</summary>
    public bool Pressed;
    /// <summary>A foreign country that shelters or backs the claimant, or -1.</summary>
    public int Backer = -1;
    /// <summary>The character whose claim this descends from (the deposed king himself, or the dead claimant), or -1.</summary>
    public int From = -1;
}

/// <summary>An open contest for a crown, decided by the realm's lords once the news has reached them.</summary>
public sealed class Contest
{
    public int Id;
    public int Realm;
    public ContestKind Kind;
    /// <summary>Candidates, strongest claim first (at most six). The provisional ruler is among them.</summary>
    public List<int> Candidates = new();
    /// <summary>The provisional ruler (the heir by law, crowned because he holds the capital).</summary>
    public int Incumbent = -1;
    /// <summary>The ruler whose death opened it.</summary>
    public int Dead = -1;
    public int Opened;
    /// <summary>Day the lords decide (news to the farthest great lord, and some weeks more).</summary>
    public int Decides;
    public ContestOutcome Outcome;
    /// <summary>The winner once decided, and the candidates' shares of the lords' weight at the last count (same order).</summary>
    public int Winner = -1;
    public List<double> Shares = new();
}

/// <summary>
/// The lords' demand to their crown at a rising: a plain record answered by <c>AnswerDemandCmd</c> (yield or refuse).
/// The reasons are <c>Simulation.DemandReasons</c>, the AI crown's weighing <c>Simulation.DemandValue</c>. Refused or
/// unanswered by <see cref="Until"/>, the rebels rise in arms.
/// </summary>
public sealed class Demand
{
    public int Id;
    /// <summary>The crown asked.</summary>
    public int Realm;
    /// <summary>The lord leading the rising, and every lord who rises with it (leader first).</summary>
    public int Leader = -1;
    public List<int> Rebels = new();
    public RisingAim Aim;
    /// <summary>For the crown: the claimant the rebels would crown, or -1 (they would force a council on the king).</summary>
    public int Claimant = -1;
    /// <summary>The rebels' share of the realm's strength (crown and every lord) when they rose.</summary>
    public double Share;
    public int Day, Until;
}

/// <summary>A rising in arms: the rebel country born of it, its crown, its aim and its claimant.</summary>
public sealed class Rising
{
    /// <summary>The rebel (faction) country.</summary>
    public int Country;
    public int Crown;
    public RisingAim Aim;
    /// <summary>The claimant the rising would crown (its ruler while it fights), or -1.</summary>
    public int Claimant = -1;
    public int Day;
    /// <summary>The rebels' share of the realm's strength when they rose.</summary>
    public double Share;
    /// <summary>Lords (ids) who rose; and the opened succession contest it grew from, or -1.</summary>
    public List<int> Lords = new();
    public int Contest = -1;
    /// <summary>Its war ended: 0 fighting, 1 crushed, 2 independent, 3 terms, 4 the claimant crowned, 5 compromise (sworn heir).</summary>
    public int Outcome;
    public int End = -1;
    /// <summary>The claimant died during the war (statistics: wars ending in a claimant's death).</summary>
    public bool ClaimantDied;
    /// <summary>The king fought died during the war: the claimant's party presses its advantage next month.</summary>
    public bool KingDied;
    /// <summary>The house of the lord who led it (it comes back as a lordship on terms), or -1.</summary>
    public int LeaderHouse = -1;
}

/// <summary>A house attainted after a rising: its lands are forfeit; the crown may restore it.</summary>
public sealed class Attainder
{
    public int Id;
    public int House;
    public int Realm;
    public int Day;
    /// <summary>The lands it held when attainted.</summary>
    public List<int> Provinces = new();
    public bool Restored;
    public int RestoredDay = -1;
}

/// <summary>A character held captive by a crown (a deposed ruler, a child king set aside, a claimant taken).</summary>
public sealed class Captive
{
    public int Character;
    /// <summary>The country holding him.</summary>
    public int Holder;
    public int Since;
    /// <summary>The crown he was deposed from (anyone acting in his name raises the danger to his life), or -1.</summary>
    public int Realm = -1;
    /// <summary>A deposed ruler (not a child set aside or a claimant taken).</summary>
    public bool Deposed;
}

/// <summary>A house's memory of another line: partisans and feuds (halves every <c>house_memory_half_life_years</c>).</summary>
public sealed class HouseMemory
{
    public int House;
    /// <summary>The house remembered.</summary>
    public int Of;
    public string Reason = "";
    public double Value;
    public int Day;
}

/// <summary>Lords of a realm who won redress: their charter keeps them quiet for a generation.</summary>
public sealed class Redress
{
    public int Lord;
    public int Realm;
    public int Day;
}

/// <summary>Per country: the rule on women, precedents, a council forced on the ruler.</summary>
public sealed class CountrySuccession
{
    /// <summary>0: women excluded; 1: women transmit a claim but do not reign; 2: women reign.</summary>
    public int FemaleRule = 2;
    /// <summary>Times the lords chose a man over a lawful heiress (at <c>precedent_count</c> women are excluded).</summary>
    public int WomenSetAside;
    /// <summary>Queens who have reigned in their own right (later women's claims are stronger).</summary>
    public int Queens;
    /// <summary>Depositions so far (a deposition makes the next one thinkable).</summary>
    public int Depositions;
    /// <summary>Day until which a council of lords governs beside the king (forced on him by a rising), or -1.</summary>
    public int CouncilUntil = -1;
    /// <summary>The day the crown last settled the succession on its heir (sworn heir), or -1.</summary>
    public int Secured = -1;
}

/// <summary>A minority followed for the statistics: did it end in deposition or murder, did it see a war for the throne.</summary>
public sealed class Minority
{
    public int Realm, Ruler, Start;
    public int End = -1;
    public bool Usurped, War, Counted;
}

/// <summary>Running counters since the start (plausibility).</summary>
public sealed class SuccessionStats
{
    public int Successions, Contested, ContestsSettled, ContestsHeirAccepted, ContestsRivalChosen, ContestsWar, ContestsSubmitted;
    public int FemaleSuccessions, FemaleContested;
    /// <summary>Successions under primogeniture and others that ended in a war for the throne (from a contest).</summary>
    public int PrimoSuccessions, PrimoWars, OtherSuccessions, OtherWars;
    public int Depositions, DepositionsWithoutWar, Councils, CompromiseHeirs;
    /// <summary>Depositions and rulers murdered in realms with lords, under primogeniture (male preference, agnatic) and otherwise.</summary>
    public int DepositionsPrimo, DepositionsOther, RulersMurderedPrimo, RulersMurderedOther;
    public int DeposedPrison, DeposedExile, DeposedKilled, CaptivesMurdered, DeposedDiedCaptive;
    public int Demands, DemandsYielded, DemandsRefused;
    /// <summary>Demands the crown yielded to before arms, by what it gave: the crown, a council, redress, the edge's leave.</summary>
    public int DemandsDeposed, DemandsCouncil, DemandsRedress, DemandsLeave;
    /// <summary>Risings in arms by how they ended: crushed, terms (redress, councils, compromises), independent, the
    /// claimant crowned. A demand yielded to before arms is not among them (it came to no rising).</summary>
    public int RisingsCrushed, RisingsTerms, RisingsIndependent, RisingsDeposed;
    public int AimLiberties, AimCrown, AimIndependence;
    public int ThroneWars, ThroneWarsEnded, ThroneWarsClaimantDied, ThroneWarsSettled;
    /// <summary>Lengths in days of throne wars that ended.</summary>
    public List<int> ThroneWarDays = new();
    public int Attainders, Restorations, Executions;
    /// <summary>Minorities begun, and those that ended in the minor's deposition or murder, or saw a war for the throne.</summary>
    public int Minorities, MinoritiesUsurped, MinoritiesWithWar;
    public int LawsChangedByPrecedent;

    /// <summary>A copy of the counters (the list of war lengths is shared).</summary>
    public SuccessionStats Copy() => (SuccessionStats)MemberwiseClone();
}

public sealed class SuccessionState
{
    public List<Claim> Claims = new();
    public List<Contest> Contests = new();
    public List<Demand> Demands = new();
    public List<Rising> Risings = new();
    public List<Attainder> Attainders = new();
    public List<Captive> Captives = new();
    public List<HouseMemory> Memories = new();
    public List<Redress> Redresses = new();
    /// <summary>Minorities being followed (statistics).</summary>
    public List<Minority> Minorities = new();
    /// <summary>Indexed by country id; grown on demand.</summary>
    public List<CountrySuccession> Countries = new();
    /// <summary>Contests decided, kept for history (the last ones).</summary>
    public List<Contest> Past = new();
    public int NextClaimId = 1, NextContestId = 1, NextDemandId = 1, NextAttainderId = 1;
    public SuccessionStats Stats = new();
}
