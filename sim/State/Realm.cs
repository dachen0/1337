using System.Text.Json.Serialization;

namespace Sim.State;

/// <summary>
/// The realm layer (docs/design/realm.md): lords holding provinces inside countries, what each country's crown
/// is like (its realm type), and running counters for plausibility checks. Lives in <see cref="GameState.Realm"/>;
/// a province's holder is <see cref="ProvinceState.Holder"/>.
/// </summary>
public sealed class RealmState
{
    /// <summary>Every lordship there has ever been, indexed by id. Ended lordships stay for history.</summary>
    public List<Lord> Lords = new();
    /// <summary>Per country (indexed by country id): realm type, rebel origin, counters.</summary>
    public List<CountryRealm> Countries = new();
    /// <summary>Lords' kin the record stopped following (RealmRecord.cs), for statistics.</summary>
    public int LeftRecord;
    /// <summary>Houses the record follows only in part (lords' houses, sorted ids): see RealmRecord.cs.</summary>
    public List<int> TrimmedHouses = new();
}

/// <summary>Why a lordship ended. Stored in saves: never renumber.</summary>
public enum LordEnd : byte
{
    None = 0,
    /// <summary>The house died out in the male line: the lands escheated to the crown.</summary>
    Escheat = 1,
    /// <summary>A grant that was not hereditary returned to the crown on the holder's death.</summary>
    Returned = 2,
    /// <summary>The crown confiscated the lands.</summary>
    Confiscated = 3,
    /// <summary>The lord rebelled and its lands became a country of their own.</summary>
    Seceded = 4,
    /// <summary>The lord became the ruler of its realm: the lands joined the crown's domain.</summary>
    Crowned = 5,
    /// <summary>The lord lost all its lands (ceded in a peace, taken by an enemy).</summary>
    Landless = 6,
}

/// <summary>
/// A lordship: lands within one realm held by a house. The person is the house's head (a character); when the head
/// dies, the next head inherits (or, in realms whose grants are not hereditary, the lands return to the crown).
/// </summary>
public sealed class Lord
{
    public int Id;
    public int House = -1;
    /// <summary>Country the lord answers to.</summary>
    public int Realm = -1;
    /// <summary>The lord's residence: grip spreads from here.</summary>
    public int Seat = -1;
    public int Founded;
    public LordEnd End;
    public int EndDay = -1;
    /// <summary>Gold kept by the lord (its own; it builds and pays its retinue from here).</summary>
    public double Treasury;
    /// <summary>Armed men kept at the seat.</summary>
    public double Retinue;
    /// <summary>Share of the dues owed that the lord actually pays (0..1); follows loyalty slowly.</summary>
    public double Compliance = 0.8;
    /// <summary>Privilege ids (common/privileges) the lord holds.</summary>
    public List<string> Privileges = new();
    /// <summary>Memories of what the crown did to or for the lord: grievances (negative) and favours, decaying.</summary>
    public List<LordMemory> Memories = new();
    /// <summary>The person holding the lordship (the house's head when it inherited), to notice the holder's death.</summary>
    public int Head = -1;
    /// <summary>Loyalty at the last decision day (for statistics and the AI; the tooltip computes it fresh).</summary>
    public double Loyalty;
    /// <summary>Last month's money: income from the lands, household spending, retinue pay, buildings.</summary>
    public double LastIncome, LastHousehold, LastRetinue, LastBuilding;
    /// <summary>Men of the lord's lands times its grip there, as of its last reckoning (what it could raise).</summary>
    public double Levy;
    /// <summary>Day of the lord's last reckoning of its lands (income, levy, upkeep; twice a year), or -1.</summary>
    public int Reckoned = -1;
    /// <summary>Messenger days from the crown's nearest seat to the lord's seat (as of the last grip recompute).</summary>
    public double CapitalDays;
    /// <summary>Kinship with the ruling family as last checked (0 none, 1 same house, 2 close kin, 3 married into it), for which ruler and head, and when.</summary>
    public int Kin, KinRuler = -1, KinHead = -1, KinDay = -100000;
    /// <summary>Realm the lord defected from (it confiscates the lands if it takes the seat back), or -1.</summary>
    public int DefectedFrom = -1;
    /// <summary>War in which the crown last left this lord's lands to the enemy (one grievance per war), or -1.</summary>
    public int AbandonedWar = -1;
    /// <summary>Day the lord's loyalty fell below the revolt threshold (-1: it is not below): grievances must last.</summary>
    public int RestiveSince = -1;

    [JsonIgnore] public bool Alive => End == LordEnd.None;
}

/// <summary>Something the crown did that the lord remembers. <see cref="Value"/> is loyalty now; it halves over time.</summary>
public sealed class LordMemory
{
    public string Reason = "";
    public double Value;
    public int Day;
}

/// <summary>A country's realm: its type (common/realm_types) and what has happened to its lords.</summary>
public sealed class CountryRealm
{
    public string Type = "";
    /// <summary>For a country born of a revolt: the country it broke away from, else -1.</summary>
    public int RebelFrom = -1;
    /// <summary>For a rebel country: 0 still fighting, 1 crushed, 2 independent, 3 submitted on terms.</summary>
    public int RebelOutcome;
    /// <summary>For a rebel country: provinces it held when it rose, and its war score against the crown last month.</summary>
    public int RebelLands;
    public double RebelScore;
    /// <summary>The domain's customary share of the people (its share at the start, or at the country's birth).</summary>
    public double CustomDomain;
    /// <summary>For a crown: rebel countries born of it that are still fighting (ids, oldest first).</summary>
    public List<int> Rebels = new();
    /// <summary>The crown collects the war rate of dues (at war, and with consent where the realm type needs it).</summary>
    public bool WarRate;
    /// <summary>Day the lords last refused or granted the war rate (messages only once per war).</summary>
    public int ConsentAsked = -1;
    /// <summary>Men of the crown's own domain times its grip there, as of the last monthly recompute.</summary>
    public double Levy;

    // Counters since the start (plausibility checks).
    public int Escheats, Kept, Regranted, Returns, Inheritances, Defections, Revolts, RevoltsCrushed, RevoltsWon, RevoltsSettled, Grants, Confiscations, NewLords;
    /// <summary>Lordships that defected to this country, and provinces gained that way.</summary>
    public int DefectionsGained;
}
