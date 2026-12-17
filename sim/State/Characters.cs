using System.Text.Json.Serialization;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Sim.Tests")]

namespace Sim.State;

/// <summary>How a character died. Stored in saves and in <see cref="EventKind.CharacterDeath"/> events: never renumber.</summary>
public enum DeathCause : byte
{
    None = 0,
    /// <summary>Illness, accident, old age: the age- and sex-specific life table.</summary>
    Natural = 1,
    /// <summary>Died giving birth (maternal mortality, rolled per birth).</summary>
    Childbirth = 2,
    /// <summary>Killed in or after a battle (a separate hazard tied to battles).</summary>
    Battle = 3,
    /// <summary>Background violence of adult men: feuds, tournaments, hunting, executions (a separate hazard).</summary>
    Violence = 4,
    /// <summary>A ruler murdered (regicide hazard per ruler-year).</summary>
    Murder = 5,
    /// <summary>Died in an epidemic that struck the realm's seat (the disease system).</summary>
    Epidemic = 6,
}

/// <summary>Who inherits a realm. Stored in saves: never renumber.</summary>
public enum SuccessionLaw : byte
{
    /// <summary>Cognatic primogeniture: sons before daughters, each child's line before the next child's.</summary>
    MalePreference = 0,
    /// <summary>Only men, and only through men (the line of sons).</summary>
    Agnatic = 1,
    /// <summary>The most able adult man of the ruling house or of the realm's other houses.</summary>
    Elective = 2,
    // 3 Partible (titles), 4 Open (hordes; Claims.OpenLaw), 5 Seniority: claimed in the registry.
    /// <summary>Among the eligible men of a lineage, by its rule (Country.Lineage; sim/Systems/Lineage.cs).</summary>
    Lineage = 6,
}

[Flags]
public enum CharacterFlags : byte
{
    None = 0,
    /// <summary>Entered the church: never marries, never inherits.</summary>
    Church = 1,
    /// <summary>
    /// A woman of a house married to a man from an untracked family whose children belong to her house
    /// (rulers and heiresses). Without it, such a marriage takes her out of the record: no tracked children.
    /// </summary>
    Matrilineal = 2,
    /// <summary>A woman whose current marriage is childless (sterile couple, rolled per marriage).</summary>
    Sterile = 4,
    /// <summary>A man with a son who reached 20 (for statistics).</summary>
    AdultSon = 8,
    /// <summary>A widow or widower who will remarry at the next birthday.</summary>
    WillRemarry = 16,
    /// <summary>A younger son who will not marry (no land to marry on).</summary>
    StaysSingle = 32,
    /// <summary>Statistics only: this married man has been counted as leaving, or not leaving, a son who reached 20.</summary>
    SonCounted = 64,
    /// <summary>Not dead, but no longer followed by the record (a lord's cadet; see RealmRecord.cs). Death is the day they left.</summary>
    LeftRecord = 128,
}

/// <summary>Indices of the fixed skills in <see cref="Character.Skills"/>. Names and effects are in data.</summary>
public static class Skill
{
    public const int Governance = 0, Leadership = 1, Statecraft = 2, Count = 3;
    public static readonly string[] Ids = { "governance", "leadership", "statecraft" };
    public static int IndexOf(string id) => Array.IndexOf(Ids, id);
}

/// <summary>
/// A person: a ruler, a member of a ruling (later: a lord's) house, or a spouse from outside.
/// Characters are kept in <see cref="GameState.Characters"/> sorted by id. Dead characters stay while they
/// matter for family history (they have living descendants or a living spouse) and are pruned afterwards.
/// </summary>
public sealed class Character
{
    public int Id;
    /// <summary>Given name (the regnal number is separate).</summary>
    public string Name = "";
    /// <summary>House the character was born into (wives keep theirs), or -1 for a spouse from an untracked family.</summary>
    public int House = -1;
    public bool Female;
    public int Birth;
    /// <summary>Day of death, or -1 while alive.</summary>
    public int Death = -1;
    public DeathCause Cause;
    public int Father = -1, Mother = -1;
    /// <summary>Current spouse while alive (or -1); for the dead, the spouse they had when they died.</summary>
    public int Spouse = -1;
    /// <summary>Every marriage, oldest first.</summary>
    public List<int> Spouses = new();
    /// <summary>Children in birth order.</summary>
    public List<int> Children = new();
    public int Culture;
    public int Religion;
    /// <summary>Realm the character lives in (its household, its court).</summary>
    public int Country = -1;
    /// <summary>Inborn skills, indexed by <see cref="Skill"/>; traits add to them.</summary>
    public int[] Skills = new int[Skill.Count];
    /// <summary>Trait ids (common/traits).</summary>
    public List<string> Traits = new();
    public CharacterFlags Flags;
    /// <summary>Regnal number once the character has ruled (Aldric II), else 0.</summary>
    public int Regnal;
    /// <summary>For women: day of the last scheduled birth, to keep births apart.</summary>
    public int LastBirth = -100000;

    [JsonIgnore] public bool Alive => Death < 0;
    [JsonIgnore] public bool Church => (Flags & CharacterFlags.Church) != 0;
    public bool Has(string trait) => Traits.Contains(trait);
}

/// <summary>
/// A dynasty. Ruling houses now; later also the houses of lords, which hold land within a realm
/// (<see cref="Realm"/> is the realm the house belongs to, whether it rules it or serves it).
/// </summary>
public sealed class House
{
    public int Id;
    public string Name = "";
    public int Founder = -1;
    /// <summary>Senior living member, or -1 once extinct.</summary>
    public int Head = -1;
    public int Culture;
    public int Religion;
    /// <summary>Realm the house rules or lives in, or -1.</summary>
    public int Realm = -1;
    public int Founded;
    /// <summary>Living members born into the house (spouses keep their own house).</summary>
    public int Living;
    public bool Extinct;
    public int ExtinctDay = -1;
    /// <summary>Has ever held a throne.</summary>
    public bool Ruled;
}

public enum ReignEnd : byte { Ongoing = 0, Death = 1, Deposed = 2 }

/// <summary>One reign in a country's list of rulers. Kept even after the ruler is pruned.</summary>
public sealed class Reign
{
    public int Ruler;
    public string Name = "";
    public int Regnal;
    public int House = -1;
    public int Start;
    public int End = -1;
    public ReignEnd Ended;
    /// <summary>Age when the reign began.</summary>
    public int StartAge;
    /// <summary>How the ruler came to the throne ("Primogeniture", "Elected", "Nearest kin", "New house", ...).</summary>
    public string How = "";
}

/// <summary>Running demographic counters since the game started (for statistics and plausibility checks).</summary>
public sealed class DemographyStats
{
    public int Births;
    public int Marriages;
    /// <summary>Marriages whose children are tracked (the husband has a house, or the wife's line continues).</summary>
    public int FertileMarriages;
    /// <summary>Births by the mother's age, and years lived married (at each birthday) by age: observed marital fertility.</summary>
    public int[] BirthsByMotherAge = new int[50];
    public double[] MarriedYears = new double[50];
    /// <summary>Marriages where both partners belong to tracked houses (alliances between houses).</summary>
    public int HouseMarriages;
    public int ChurchEntries;
    /// <summary>Natural deaths under the age of 15.</summary>
    public int ChildDeaths;
    /// <summary>Natural deaths at 15 or older.</summary>
    public int AdultNaturalDeaths;
    public int ChildbirthDeaths;
    public int BattleDeaths;
    public int ViolentDeaths;
    public int Murders;
    /// <summary>Deaths in epidemics (all ages).</summary>
    public int EpidemicDeaths;
    public int BattleWounds;
    /// <summary>Deaths at 15 or older from any cause, and the sum of their ages (mean age at death of adults).</summary>
    public int AdultDeaths;
    public double AdultDeathAgeSum;
    public int Successions;
    /// <summary>Successions in which the new ruler was a minor (a regency followed).</summary>
    public int Minorities;
    /// <summary>The throne passed outside the law's line to the nearest kin.</summary>
    public int KinSuccessions;
    /// <summary>The throne passed to a new house (no kin at all).</summary>
    public int NewHouseSuccessions;
    /// <summary>The ruling house changed (inheritance through a woman, election, new house).</summary>
    public int HouseChanges;
    public int FemaleSuccessions;
    /// <summary>Houses that had ruled and then died out.</summary>
    public int RulingHousesExtinct;
    public int Pruned;
    /// <summary>Successions to rulers under 15 (the research's measure of minorities).</summary>
    public int AccessionsUnder15;
    /// <summary>Deaths of men at 15 or older, and how many of them were violent (battle, violence, murder).</summary>
    public int AdultMaleDeaths, AdultMaleViolentDeaths;
    /// <summary>Married laymen of a house dying at 20 or older, and how many left no son (living, or one who reached 20).</summary>
    public int MarriedMenDied, MarriedMenDiedSonless;
    /// <summary>
    /// Period life table: person-years lived from each birthday (age 0..99, men then women: index age + 100 × female)
    /// and deaths at each age.
    /// </summary>
    public double[] Exposure = new double[200];
    public int[] Deaths = new int[200];
}
