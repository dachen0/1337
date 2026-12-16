using System.Text.Json.Serialization;

namespace Sim.State;

/// <summary>
/// How much an entry matters. It decides what the record keeps as it grows (everything recent, only the
/// important far back) and what the annals mention first.
/// </summary>
public static class Importance
{
    public const byte Trivial = 0, Minor = 1, Notable = 2, Major = 3, Great = 4;
    public static readonly string[] Names = { "Trivial", "Minor", "Notable", "Major", "Great" };
    public static string Name(int i) => Names[Math.Clamp(i, 0, Names.Length - 1)];
}

/// <summary>
/// Kinds of chronicle entries. A system may use any other string (for example "plague"); unknown kinds are kept,
/// filtered and shown under their own name, so new systems need not register anything.
/// </summary>
public static class EntryKind
{
    public const string Accession = "accession", Death = "death", Regency = "regency", Majority = "majority",
        Birth = "birth", Extinction = "extinction", War = "war", Peace = "peace", Battle = "battle", Siege = "siege",
        Annexation = "annexation", Cession = "cession", Devastation = "devastation";

    /// <summary>Kinds of entries made from messages that no rule recognised (by the message's kind).</summary>
    public const string Military = "military", Diplomacy = "diplomacy", Notice = "notice", News = "news";

    public static bool IsGeneric(string kind) => kind is Military or Diplomacy or Notice or News;

    /// <summary>The known kinds in the order a reader expects them.</summary>
    public static readonly string[] All =
    {
        Accession, Death, Regency, Majority, Birth, Extinction, War, Peace, Battle, Siege, Annexation, Cession,
        Devastation, Military, Diplomacy, Notice, News,
    };

    static readonly Dictionary<string, string> shortNames = new()
    {
        [Accession] = "Accession", [Death] = "Death", [Regency] = "Regency", [Majority] = "Of age", [Birth] = "Birth",
        [Extinction] = "House ends", [War] = "War", [Peace] = "Peace", [Battle] = "Battle", [Siege] = "Siege",
        [Annexation] = "Annexation", [Cession] = "Cession", [Devastation] = "Waste", [Military] = "Military",
        [Diplomacy] = "Diplomacy", [Notice] = "Notice", [News] = "News",
    };

    /// <summary>One word or two for a list column: "Battle"; unknown kinds as in <see cref="Label"/>.</summary>
    public static string Short(string kind) => shortNames.TryGetValue(kind, out var s) ? s : Label(kind);

    static readonly Dictionary<string, string> labels = new()
    {
        [Accession] = "Accessions", [Death] = "Deaths of rulers", [Regency] = "Regencies", [Majority] = "Comings of age",
        [Birth] = "Births", [Extinction] = "Houses ended", [War] = "Wars declared", [Peace] = "Peace and war's end",
        [Battle] = "Battles", [Siege] = "Sieges", [Annexation] = "Realms annexed", [Cession] = "Land changing hands",
        [Devastation] = "Devastation", [Military] = "Other military", [Diplomacy] = "Other diplomacy",
        [Notice] = "Notices", [News] = "News",
    };

    /// <summary>Plural label for filters: "Battles"; unknown kinds "plague_outbreak" become "Plague outbreak".</summary>
    public static string Label(string kind)
    {
        if (labels.TryGetValue(kind, out var l)) return l;
        if (kind.Length == 0) return "Other";
        var s = kind.Replace('_', ' ');
        return char.ToUpperInvariant(s[0]) + s[1..];
    }
}

/// <summary>
/// The record of what the systems did: entries, the wars fought, the yearly ledger, and the snapshot of the state
/// it compares against to notice what changed. Saved with the game. Nothing in the simulation reads it back.
/// See <c>Systems/Chronicle.cs</c>.
/// </summary>
public sealed class Chronicle
{
    public bool Started;
    /// <summary>Day the chronicle began (the start of the game, or the first new year after loading an older save).</summary>
    public int StartDay;
    /// <summary>Entries in order of their day.</summary>
    public List<ChronicleEntry> Entries = new();
    /// <summary>Every war since the chronicle began, the open ones last; old minor wars are thinned like entries.</summary>
    public List<WarRecord> Wars = new();
    public Ledger Ledger = new();
    public ChronicleWatch Watch = new();
    /// <summary>Entries dropped so far as the record aged (statistics).</summary>
    public int Thinned;

    [JsonIgnore] public ChronicleEntry? Last => Entries.Count > 0 ? Entries[^1] : null;

    /// <summary>Index of the first entry on or after a day (entries are in day order).</summary>
    public int FirstOnOrAfter(int day)
    {
        int lo = 0, hi = Entries.Count;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            if (Entries[mid].Day < day) lo = mid + 1; else hi = mid;
        }
        return lo;
    }

    /// <summary>Entries in [fromDay, toDay), involving a country (or all when country is -1).</summary>
    public IEnumerable<ChronicleEntry> Between(int fromDay, int toDay, int country = -1)
    {
        for (int i = FirstOnOrAfter(fromDay); i < Entries.Count; i++)
        {
            var e = Entries[i];
            if (e.Day >= toDay) yield break;
            if (country < 0 || e.Involves(country)) yield return e;
        }
    }

    public WarRecord? War(int id)
    {
        for (int i = Wars.Count - 1; i >= 0; i--) if (Wars[i].Id == id) return Wars[i];
        return null;
    }
}

/// <summary>
/// One happening. <see cref="Numbers"/> and <see cref="Names"/> hold kind-specific details (see the layouts in
/// <c>Systems/Chronicle.cs</c>); names are copied because the people they belong to may later be forgotten.
/// </summary>
public sealed class ChronicleEntry
{
    [JsonPropertyName("d")] public int Day;
    [JsonPropertyName("k")] public string Kind = EntryKind.News;
    [JsonPropertyName("i")] public byte Importance;
    /// <summary>+1 good, -1 bad, 0 neither, for the first country.</summary>
    [JsonPropertyName("o")] public sbyte Tone;
    /// <summary>Countries involved, the principal one first.</summary>
    [JsonPropertyName("c")] public int[] Countries = Array.Empty<int>();
    [JsonPropertyName("h"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[]? Characters;
    [JsonPropertyName("p"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[]? Provinces;
    [JsonPropertyName("n"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public float[]? Numbers;
    [JsonPropertyName("s"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string[]? Names;
    [JsonPropertyName("t")] public string Text = "";

    public bool Involves(int country)
    {
        foreach (int c in Countries) if (c == country) return true;
        return false;
    }

    public float Num(int i, float fallback = 0) => Numbers != null && i < Numbers.Length ? Numbers[i] : fallback;
    public string Name(int i) => Names != null && i < Names.Length ? Names[i] : "";
    public int Character(int i) => Characters != null && i < Characters.Length ? Characters[i] : -1;
    public int Province(int i) => Provinces != null && i < Provinces.Length ? Provinces[i] : -1;
    public int Country(int i) => i < Countries.Length ? Countries[i] : -1;
}

public enum WarOutcome : byte
{
    Ongoing = 0,
    /// <summary>Ended by a peace (see <see cref="WarRecord.Winner"/> and <see cref="WarRecord.Ceded"/>).</summary>
    Peace = 1,
    /// <summary>One side ceased to exist.</summary>
    Annexation = 2,
    /// <summary>Ended without a peace the chronicle saw.</summary>
    Ended = 3,
}

/// <summary>A war as the chronicle remembers it: who, when, how it ended and what it cost in battle.</summary>
public sealed class WarRecord
{
    [JsonPropertyName("id")] public int Id;
    [JsonPropertyName("a")] public int Attacker;
    [JsonPropertyName("d")] public int Defender;
    [JsonPropertyName("s")] public int Start;
    [JsonPropertyName("e")] public int End = -1;
    [JsonPropertyName("o")] public WarOutcome Outcome;
    /// <summary>The side that gained land at the peace, or -1.</summary>
    [JsonPropertyName("w")] public int Winner = -1;
    /// <summary>Provinces that changed hands at the peace.</summary>
    [JsonPropertyName("c")] public int Ceded;
    [JsonPropertyName("b")] public int Battles;
    [JsonPropertyName("la")] public float LostAttacker;
    [JsonPropertyName("ld")] public float LostDefender;
    [JsonPropertyName("i")] public byte Importance;

    [JsonIgnore] public bool Open => End < 0;
    public bool Involves(int c) => Attacker == c || Defender == c;
    public int Enemy(int c) => Attacker == c ? Defender : Attacker;
    public float LostBy(int c) => c == Attacker ? LostAttacker : LostDefender;
}

/// <summary>
/// What the chronicle last saw of the state, to notice changes when a message is posted (and once a year):
/// rulers, regents, realms alive, who owns and holds each province, the newest character, wasted land.
/// </summary>
public sealed class ChronicleWatch
{
    public int[] Ruler = Array.Empty<int>();
    public int[] Regent = Array.Empty<int>();
    public bool[] Minority = Array.Empty<bool>();
    public bool[] Alive = Array.Empty<bool>();
    /// <summary>Ruler whose death has been recorded (the dead stay on the throne until the heir is crowned).</summary>
    public int[] DeadRuler = Array.Empty<int>();
    /// <summary>Rank by population at the last new year (0 = the most populous): large realms' affairs matter more.</summary>
    public int[] Rank = Array.Empty<int>();
    public int[] Owner = Array.Empty<int>();
    public int[] Controller = Array.Empty<int>();
    public int LastCharacter;
    public int RulingHousesExtinct;
    public int ExtinctSince;
    /// <summary>Provinces recorded as laid waste that have not yet recovered, ascending.</summary>
    public List<int> Wasted = new();
}
