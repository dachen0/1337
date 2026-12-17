using System.Text.Json.Serialization;

namespace Sim.State;

/// <summary>
/// What a person brings (docs/design/persons.md): a hidden aptitude, knowledge by field gained from a recorded career,
/// languages and places, and (stage 1) ties. A side table beside <see cref="GameState.Characters"/>, so the family record
/// changes nothing. Stages 0 and 1 are shadows: nothing in the simulation reads any of it (sim/Systems/Persons*.cs).
/// Null, and not saved, while persons are off (common/persons <c>enabled</c> false).
/// Levels are stored as integers (knowledge in 1/10000 of practice depth, years in 1/1000) so the save is compact and
/// every update rounds the same way on every machine.
/// </summary>
public sealed class PersonsState
{
    /// <summary>Seed of the persons' own draws (aptitude residuals): taken from the game's stream when persons began,
    /// without drawing from it, so turning persons on changes nothing else.</summary>
    public ulong Seed;
    /// <summary>Day the persons system began (the first birthday it saw, or the month an old save was loaded).</summary>
    public int Since;
    /// <summary>One record per character the family record keeps, sorted by id.</summary>
    public List<PersonRecord> Records = new();
    /// <summary>Stored ties (stage 1), sorted by (A, B, Kind); kin, homage, office and debt are never stored.</summary>
    public List<TieRecord> Ties = new();
}

/// <summary>A person's aptitude, knowledge and career. Field order: <see cref="KnowledgeField"/>.</summary>
public sealed class PersonRecord
{
    public int Id;
    /// <summary>Aptitude a, a z-score in 1/1000 (mean 0, SD 1000 in the tracked elite). Never shown (design §4).</summary>
    [JsonPropertyName("Apt")] public int Aptitude;
    /// <summary>Coefficient of inbreeding in 1/10000 (first cousins' child: 625), from the pedigree at birth.</summary>
    [JsonPropertyName("Inb"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Inbreeding;
    /// <summary>How the aptitude was set: 0 born under persons (heritability), 1 from the old skills (§11.1), 2 from an untracked family.</summary>
    [JsonPropertyName("Src"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public byte Source;
    /// <summary>Level L per field, in 1/10000 of the practice's reference depth.</summary>
    [JsonPropertyName("L")] public int[] Level = new int[KnowledgeField.Count];
    /// <summary>Highest level ever reached per field (the floor of forgetting is a share of it).</summary>
    [JsonPropertyName("Pk")] public int[] Peak = new int[KnowledgeField.Count];
    /// <summary>Full-time years of use per field, in 1/1000 of a year (the floor rises with them).</summary>
    [JsonPropertyName("Y")] public int[] Years = new int[KnowledgeField.Count];
    /// <summary>Languages spoken, at most persons.languages.max (the mother tongue first).</summary>
    [JsonPropertyName("Lang")] public List<LanguageLevel> Languages = new();
    /// <summary>Regions known, at most persons.places.max, strongest first.</summary>
    [JsonPropertyName("Pl")] public List<PlaceLevel> Places = new();
    /// <summary>The career, oldest first. Append-only while the person lives (old closed spells beyond the cap are dropped).</summary>
    [JsonPropertyName("C")] public List<Spell> Career = new();
    /// <summary>Day of the last yearly knowledge update (the birthday), or -1.</summary>
    [JsonPropertyName("U")] public int Updated = -1;
}

/// <summary>Indices of the dense knowledge fields (persons.md §2.1). Names and rates are in data.</summary>
public static class KnowledgeField
{
    public const int War = 0, Law = 1, Accounts = 2, Letters = 3, Count = 4;
    public static readonly string[] Ids = { "war", "law", "accounts", "letters" };
    public static int IndexOf(string id) => Array.IndexOf(Ids, id);
}

/// <summary>A language: a culture's tongue (culture index), or the learned tongue of a religion (-1 - religion index).</summary>
public struct LanguageLevel
{
    [JsonPropertyName("Id")] public int Language;
    [JsonPropertyName("L")] public int Level;
    [JsonPropertyName("Pk")] public int Peak;
    /// <summary>Years among its speakers (1/1000), for the forgetting floor.</summary>
    [JsonPropertyName("Y"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Years;
    /// <summary>The mother tongue: never forgotten.</summary>
    [JsonPropertyName("M"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Mother;
}

/// <summary>Knowledge of a region (a cell of persons.places.region_km on the map): its holders, routes and customs.</summary>
public struct PlaceLevel
{
    [JsonPropertyName("R")] public int Region;
    [JsonPropertyName("L")] public int Level;
    [JsonPropertyName("Pk")] public int Peak;
}

/// <summary>What a spell was (persons.md §2.5). Stored in saves: never renumber.</summary>
public enum SpellKind : byte
{
    None = 0,
    /// <summary>Raised in a household from persons.upbringing.from_age to majority. Ref = the host (a character).</summary>
    Upbringing = 1,
    /// <summary>Lived at a court or seat. Realm = the country; Place = the region; Ref = the province.</summary>
    Residence = 2,
    /// <summary>Ruled a realm. Realm = the country.</summary>
    Reign = 3,
    /// <summary>Governed for a minor. Realm = the country.</summary>
    Regency = 4,
    /// <summary>Held a great office (<see cref="Office"/> in Ref) at a court. Realm = the country.</summary>
    Office = 5,
    /// <summary>Commanded an army. Ref = the army; Realm = its owner.</summary>
    Command = 6,
    /// <summary>In the field with an army while its realm was at war. Ref = the army; Place = where it was when the campaign began.</summary>
    Campaign = 7,
    /// <summary>A battle fought (a day). Ref = the battle; Place = its region; How = won or lost.</summary>
    Battle = 8,
    /// <summary>A siege brought to an end (a day). Ref = the province; Place = its region; How = won (taken).</summary>
    Siege = 9,
    /// <summary>Held a lordship. Ref = the lord; Place = the seat's region.</summary>
    Lordship = 10,
    /// <summary>In the Church (from the decision at 12). Realm = where he entered.</summary>
    Church = 11,
}

/// <summary>How a spell ended. Stored in saves: never renumber.</summary>
public enum SpellEnd : byte
{
    /// <summary>Still running.</summary>
    Open = 0,
    /// <summary>Ended in the ordinary way: a term served out, replaced by another, the army disbanded, peace.</summary>
    ServedOut = 1,
    Died = 2,
    /// <summary>A reign ended by the loss of the realm (annexed, deposed).</summary>
    Deposed = 3,
    Won = 4,
    Lost = 5,
    /// <summary>The family record stopped following the person (a lord's cadet).</summary>
    LeftRecord = 6,
    /// <summary>Came of age (an upbringing ended).</summary>
    CameOfAge = 7,
}

/// <summary>One spell of a career: {kind, realm, place, start, end, how it ended} (persons.md §2.5).</summary>
public struct Spell
{
    public Spell() { }
    [JsonPropertyName("K")] public SpellKind Kind;
    /// <summary>Country the spell belongs to, or -1.</summary>
    [JsonPropertyName("R")] public int Realm = -1;
    /// <summary>Region (persons' place cell), or -1.</summary>
    [JsonPropertyName("P")] public int Place = -1;
    /// <summary>What the spell refers to: an office, army, battle, lord, host or province (see <see cref="SpellKind"/>).</summary>
    [JsonPropertyName("X")] public int Ref = -1;
    [JsonPropertyName("S")] public int Start;
    /// <summary>Last day of the spell, or -1 while it runs.</summary>
    [JsonPropertyName("E")] public int End = -1;
    [JsonPropertyName("H"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public SpellEnd How;
    /// <summary>For an upbringing: the kind of host (0 court, 1 household, 2 home); for an office: unused.</summary>
    [JsonPropertyName("V"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Variant;

    [JsonIgnore] public readonly bool IsOpen => End < 0;
}

/// <summary>Kinds of stored tie (persons.md §3.3). Kin, homage, office and debt are read from their systems instead.
/// Stored in saves: never renumber.</summary>
public enum TieKind : byte
{
    Upbringing = 0,
    Companion = 1,
    Service = 2,
    Patron = 3,
    Comrade = 4,
    Godparent = 5,
    Acquaintance = 6,
    Enmity = 7,
}

/// <summary>
/// A stored tie between two nodes (persons.md §3.4): facts, no opinion. A node is a character id (≥ 0) or a body
/// (negative: see PersonsTies.cs). For directed kinds A is the senior side (the host, the master, the patron, the
/// wronged); for symmetric kinds (companion, comrade, acquaintance) A &lt; B.
/// </summary>
public sealed class TieRecord
{
    public int A, B;
    [JsonPropertyName("K")] public TieKind Kind;
    [JsonPropertyName("S")] public int Since;
    /// <summary>Last day the two were in contact (refreshed by residence at one court, a campaign, a favour, a marriage).</summary>
    [JsonPropertyName("C")] public int LastContact;
    /// <summary>Favours done by A for B and by B for A (an office, a grant, a loan, a vote, a ransom), counted, not valued.</summary>
    [JsonPropertyName("AB"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int FavoursAB;
    [JsonPropertyName("BA"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int FavoursBA;
    /// <summary>Promises between them closed as kept or broken (the realm's business: calls to arms, truces, loans).</summary>
    [JsonPropertyName("Kp"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Kept;
    [JsonPropertyName("Br"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Broken;
    /// <summary>What the last promise was (a <see cref="PromiseKind"/>) and when, so a tooltip can name it.</summary>
    [JsonPropertyName("Lc"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int LastCommitment;
    [JsonPropertyName("Ld"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int LastCommitmentDay;
    /// <summary>Passed to an heir at a death (favours halved; lapses after persons.ties.inherited_years unless renewed).</summary>
    [JsonPropertyName("I"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Inherited;
    /// <summary>What formed it (a <see cref="TieBasis"/>), for the tooltip.</summary>
    [JsonPropertyName("F"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public TieBasis Basis;
    /// <summary>The event that formed it (a battle, a province, a lord, an office), or 0.</summary>
    [JsonPropertyName("X"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Ref;
}

/// <summary>What formed a tie (for the record and the tooltip). Stored in saves: never renumber.</summary>
public enum TieBasis : byte
{
    None = 0,
    Battle = 1,
    Siege = 2,
    Campaign = 3,
    RaisedAt = 4,
    RaisedTogether = 5,
    Office = 6,
    Marriage = 7,
    Loan = 8,
    Grant = 9,
    Court = 10,
    Promise = 11,
    KinKilled = 12,
    Confiscation = 13,
    Godchild = 14,
    Regency = 15,
    Command = 16,
}

/// <summary>Kinds of promise closed between two parties. Stored in saves: never renumber.</summary>
public enum PromiseKind : byte
{
    None = 0,
    CallToArms = 1,
    Truce = 2,
    Loan = 3,
}
