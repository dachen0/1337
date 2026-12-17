using System.Buffers.Binary;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sim.State;

/// <summary>What a holder knows of a unit (docs/design/known_world.md §1.3), in order of what it lets the holder do.</summary>
public enum KnownGrade : byte
{
    /// <summary>Nothing: blank parchment.</summary>
    Unknown = 0,
    /// <summary>A name, a direction and a distance, a good.</summary>
    Rumour = 1,
    /// <summary>Who ruled, what was sold, roughly where, as of its date.</summary>
    Report = 2,
    /// <summary>A route with stages, seasons and days; the provinces and zones along it.</summary>
    Itinerary = 3,
    /// <summary>Positions good enough to plan a new route: familiar ground, one's own sea.</summary>
    Chart = 4,
}

public enum KnownHolderKind : byte { Court = 0, Community = 1 }

/// <summary>Where an entry came from (its lineage's kind).</summary>
public enum KnownSource : byte
{
    /// <summary>A tie of 1337 (vassalage, alliance, tribute, war): each side's report of the other's seat.</summary>
    Tie = 0,
    /// <summary>A gazetteer trade record: the route its carriers sailed or walked.</summary>
    Trade = 1,
    /// <summary>The horizons file (worlds/earth/src/horizons_1337.json): what the research found the data lacks.</summary>
    Horizon = 2,
    /// <summary>Told at a shared market: the speaker's own world, as report.</summary>
    Talk = 3,
}

/// <summary>
/// One entry, packed in 8 bytes (design §1.6): unit (16 bits), grade (3), written, secret, tongue, land believed,
/// hops (2), passages (6), as-of (16, signed months from the game's start month), lineage (16). Kept per holder in a
/// list sorted by unit, one entry a unit.
/// </summary>
public static class KnownEntry
{
    public static ulong Make(int unit, KnownGrade grade, int asOf, int lineage, int hops = 0, bool written = false, int passages = 0) =>
        (ulong)(ushort)unit | (ulong)((int)grade & 7) << 16 | (written ? 1UL << 19 : 0) | (ulong)(Math.Clamp(hops, 0, 3)) << 24 |
        (ulong)Math.Clamp(passages, 0, 63) << 26 | (ulong)(ushort)(short)Math.Clamp(asOf, short.MinValue, short.MaxValue) << 32 |
        (ulong)(ushort)lineage << 48;

    public static int Unit(ulong e) => (int)(e & 0xFFFF);
    public static KnownGrade Grade(ulong e) => (KnownGrade)((e >> 16) & 7);
    public static bool Written(ulong e) => ((e >> 19) & 1) != 0;
    public static bool Secret(ulong e) => ((e >> 20) & 1) != 0;
    public static bool Tongue(ulong e) => ((e >> 21) & 1) != 0;
    public static bool LandBelieved(ulong e) => ((e >> 22) & 1) != 0;
    public static int Hops(ulong e) => (int)((e >> 24) & 3);
    public static int Passages(ulong e) => (int)((e >> 26) & 63);
    /// <summary>Months from the game's start month (negative: before the start).</summary>
    public static int AsOf(ulong e) => (short)(ushort)((e >> 32) & 0xFFFF);
    public static int Lineage(ulong e) => (int)((e >> 48) & 0xFFFF);

    public static ulong WithGrade(ulong e, KnownGrade g) => (e & ~(7UL << 16)) | (ulong)((int)g & 7) << 16;
    public static ulong WithHops(ulong e, int h) => (e & ~(3UL << 24)) | (ulong)Math.Clamp(h, 0, 3) << 24;
    public static ulong WithPassages(ulong e, int p) => (e & ~(63UL << 26)) | (ulong)Math.Clamp(p, 0, 63) << 26;
    public static ulong WithAsOf(ulong e, int m) => (e & ~(0xFFFFUL << 32)) | (ulong)(ushort)(short)Math.Clamp(m, short.MinValue, short.MaxValue) << 32;
    public static ulong WithWritten(ulong e, bool w) => w ? e | 1UL << 19 : e & ~(1UL << 19);
}

/// <summary>
/// The known world (sim/Systems/KnownWorld*.cs, docs/design/known_world.md): who knows of what. Holds only what is
/// not derived: entries beyond regular contact, routes, lineages, foreign merchants' quarters and the regions' log.
/// Regular contact and the views are derived each year and on demand. No absolute dates: months count from the
/// game's start month, and the talk's dice are keyed by the passes run, so a game started a century later runs the same.
/// </summary>
public sealed class KnownWorldState
{
    /// <summary>Yearly passes run since the start.</summary>
    public int Passes;
    /// <summary>Units (land, then sea) the state was made for: a check on load.</summary>
    public int Units, LandUnits;
    /// <summary>Courts and communities that hold entries, in the order they were first given one.</summary>
    public List<KnownHolder> Holders = new();
    public List<KnownRoute> Routes = new();
    /// <summary>Sources of entries, by id (an entry's lineage).</summary>
    public List<KnownLineage> Lineages = new();
    /// <summary>Foreign merchants resident at a market (the Genoese at Caffa): their community is present there.</summary>
    public List<KnownQuarter> Quarters = new();
    /// <summary>Per land unit: the holder of its seat as it changed, pairs (month, country), oldest first, at most
    /// known_world_log_snapshots of them (design §1.6's log, holders only in KW0).</summary>
    public List<int[]> Log = new();
    /// <summary>The markets as the start or the last yearly pass found them (KW1): who trades at each and what its
    /// merchants know by regular contact, read until the next pass (so that what a court knows between passes rests on
    /// what is saved, not on when it is asked).</summary>
    public List<KnownMarket> Markets = new();
    /// <summary>Month the markets were taken (the date of what their merchants know by contact).</summary>
    public int MarketsMonth;
}

/// <summary>A market as the known world took it at a pass (KW1).</summary>
public sealed class KnownMarket
{
    /// <summary>Its town (a market is found again by its town after the markets re-form).</summary>
    public int Town;
    /// <summary>Communities present, ascending: culture * 2, plus 1 where the realm's own people (else a quarter).</summary>
    public int[] Cultures = Array.Empty<int>();
    /// <summary>What its merchants know by regular contact, ascending: unit * 8 + grade (chart: its provinces and its
    /// sea; itinerary: the towns its links that carried goods reach).</summary>
    public int[] Contact = Array.Empty<int>();
}

public sealed class KnownHolder
{
    public KnownHolderKind Kind;
    /// <summary>The country (a court) or the culture's index (a community).</summary>
    public int Id;
    /// <summary>A court that writes down what it is told: its written reports do not fade.</summary>
    public bool Archive;
    /// <summary>The pass at which a community was last present at a market (its entries go when it trades nowhere).</summary>
    public int LastPresent;
    /// <summary>Packed entries (<see cref="KnownEntry"/>), sorted by unit.</summary>
    [JsonConverter(typeof(PackedEntriesConverter))] public List<ulong> Entries = new();
}

/// <summary>A route a holder can follow (design §1.1): the units along it from one end to the other.</summary>
public sealed class KnownRoute
{
    public int Holder;
    public int Lineage;
    public KnownGrade Grade = KnownGrade.Itinerary;
    /// <summary>Months from the start: when the news behind it left, and when it was last used.</summary>
    public int AsOf, LastUsed;
    /// <summary>The provinces at its two ends.</summary>
    public int From = -1, To = -1;
    /// <summary>Units along it, in order.</summary>
    public int[] Units = Array.Empty<int>();
}

public sealed class KnownLineage
{
    public KnownSource Kind;
    /// <summary>Talk: the holder that told it. Trade and horizons: -1.</summary>
    public int Holder = -1;
    /// <summary>Talk: the market town where it was told.</summary>
    public int Province = -1;
    /// <summary>Months from the start when this source first gave an entry.</summary>
    public int Month;
    /// <summary>Data sources: the record's id and its source, as the data gives them.</summary>
    public string Source = "";
}

public sealed class KnownQuarter
{
    /// <summary>The culture whose merchants live there, and the province of their quarter.</summary>
    public int Culture, Province;
    public int Lineage;
}

/// <summary>Writes a holder's packed entries as one base64 string (8 little-endian bytes each).</summary>
public sealed class PackedEntriesConverter : JsonConverter<List<ulong>>
{
    public override List<ulong> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var bytes = reader.GetBytesFromBase64();
        var list = new List<ulong>(bytes.Length / 8);
        for (int i = 0; i + 8 <= bytes.Length; i += 8) list.Add(BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(i)));
        return list;
    }

    public override void Write(Utf8JsonWriter writer, List<ulong> value, JsonSerializerOptions options)
    {
        var bytes = new byte[value.Count * 8];
        for (int i = 0; i < value.Count; i++) BinaryPrimitives.WriteUInt64LittleEndian(bytes.AsSpan(i * 8), value[i]);
        writer.WriteBase64StringValue(bytes);
    }
}
