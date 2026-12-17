using System.Text.Json;
using System.Text.Json.Nodes;
using Sim.State;

namespace Sim.Data;

// ---------------------------------------------------------------------- history/diplomacy.json

/// <summary>
/// Optional history/diplomacy.json: wars under way at the start date and the ties between realms (homage, tribute,
/// alliances, truces, claims). Applied once at new-game time; tags refer to history/setup.json, provinces to the map.
/// </summary>
public sealed class DiplomacySetup
{
    public List<WarSetup> Wars = new();
    public List<HomageSetup> Homages = new();
    public List<TributeSetup> Tributes = new();
    public List<AllianceSetup> Alliances = new();
    public List<TruceSetup> Truces = new();
    public List<ClaimSetup> Claims = new();
    /// <summary>Ties with their grade, what was sent and how often (docs/design/orders.md "What a gazetteer must record"),
    /// read only with ties on (sim/Systems/TiesStart.cs). A tie given here is not also read from homages and tributes.</summary>
    public List<TieSetup> Ties = new();
}

/// <summary>
/// A tie of the start (orders.md "What a gazetteer must record"): a subject realm, or the people of unheld provinces,
/// owes an overlord gifts, tribute or service. Read only with realm_ties_enabled on.
/// </summary>
public sealed class TieSetup
{
    /// <summary>The gazetteer's record id (e.g. "south:mali_jolof").</summary>
    public string Id = "";
    public string Overlord = "";
    /// <summary>The subject's tag; empty for a people without a state, whose provinces are then named.</summary>
    public string? Subject;
    public List<int> Provinces = new();
    /// <summary>The people's name, for messages (a people without a state).</summary>
    public string? People;
    /// <summary>gifts, tribute or service.</summary>
    public string Grade = "tribute";
    /// <summary>What was sent ("gold", "furs", "cloth", "horses", "men for war", ...): a named market good makes the due paid in it.</summary>
    public string? Sent;
    /// <summary>The due as a share of the payer's income a year (none: the homage or tribute share, or the overlord's ask for a people).</summary>
    public double? Share;
    /// <summary>Years between payments (none: every year).</summary>
    public double? Every;
    public string Since = "";
    /// <summary>The year the present pair of rulers renewed it, if known.</summary>
    public string? Renewed;
}

/// <summary>
/// One record of history/records.json, which the globe's assembler writes (earthgen history, globe_rules): every
/// gazetteer record with what the built world makes of it. Ties (TiesStart.cs) read the tie records for what
/// diplomacy.json does not carry: grade, what was sent, the interval and the peoples (as the polities they became and
/// their provinces).
/// </summary>
public sealed class GazetteerRecordSetup
{
    public string Id = "";
    public string Type = "";
    public string? Region;
    /// <summary>Whether diplomacy.json carries it (as a war, homage, tribute, alliance, truce or claim).</summary>
    public bool Carried;
    /// <summary>Its countries as built, and the tags it names that are none.</summary>
    public List<string> Countries = new(), NotCountries = new();
    public List<RecordPeopleSetup> Peoples = new();
    /// <summary>Its lordships, guests and places as the built world placed them (not read).</summary>
    public JsonElement Lordships, Guests, Places;
    /// <summary>The record as the gazetteer wrote it.</summary>
    public JsonElement Record;
}

/// <summary>A people a record names: the polities it became in this world and its places' provinces.</summary>
public sealed class RecordPeopleSetup
{
    public string People = "";
    public string? Region;
    public List<string> Polities = new();
    public List<int> Provinces = new();
}

public sealed class WarSetup
{
    public string Id = "";
    public string Name = "";
    /// <summary>Tags; the first leads its side.</summary>
    public List<string> Attackers = new(), Defenders = new();
    /// <summary>conquest, claim, tribute, subjugation, humble or independence.</summary>
    public string Aim = "conquest";
    /// <summary>Provinces the aim names (conquest and claim); empty: the defender provinces next to the attacker.</summary>
    public List<int> AimProvinces = new();
    /// <summary>When the war began (y.m.d). The war's clock starts at most a year before the start date: the AI's
    /// weariness counts from it, and a war of fifty years is one campaign season at a time.</summary>
    public string Since = "";
}

/// <summary>The subject's ruler has done homage to the overlord (pays a share of income, owes service in war).</summary>
public sealed class HomageSetup
{
    public string Overlord = "", Subject = "";
    public string Since = "";
    /// <summary>What the homage is for, if a fief rather than the whole realm (e.g. "west:gascony"): kept for the
    /// lordship system, which will move the tie from the realm to the fief.</summary>
    public string? Fief;
}

/// <summary>A yearly tribute: the payer gives this share of its income each month until the date (none: 30 years).</summary>
public sealed class TributeSetup
{
    public string Payer = "", Receiver = "";
    public double Share = 0.1;
    public string Since = "";
    public string? Until;
}

public sealed class AllianceSetup
{
    public string A = "", B = "";
    /// <summary>defensive or full.</summary>
    public string Kind = "defensive";
    public string Since = "";
}

public sealed class TruceSetup
{
    public string A = "", B = "";
    public string Until = "";
}

/// <summary>A standing claim: recorded as a claim (Simulation.RecordClaim, origin StartHistory), so it justifies a war
/// for the land, without counting as an acquisition of the holder.</summary>
public sealed class ClaimSetup
{
    /// <summary>Holder left out (empty): a claim on unheld country, which must name its provinces (frontiers, Founding.cs).</summary>
    public string Claimant = "", Holder = "";
    /// <summary>Provinces claimed; empty: the holder's capital.</summary>
    public List<int> Provinces = new();
    public string Since = "";
}

// ---------------------------------------------------------------------- history/lordships.json

/// <summary>
/// Optional history/lordships.json: great fiefs inside realms (a duchy, a bishopric, an imperial city), each with
/// its seat, provinces and head. Loaded and validated now; the realm system (lords) takes them over at new-game time
/// through <c>Simulation.ApplyLordships</c>.
/// </summary>
public sealed class LordshipSetup
{
    public string Id = "";
    public string Name = "";
    /// <summary>Tag of the realm the lordship lies in (its overlord).</summary>
    public string Realm = "";
    public string Seat = "";
    public int SeatProvince = -1;
    /// <summary>lay, church, town, order or league.</summary>
    public string Kind = "lay";
    public string? House;
    public bool Hereditary = true;
    /// <summary>0 (an office) .. 1 (a prince in all but name).</summary>
    public double Autonomy = 0.5;
    /// <summary>The head as the gazetteer gives it (name, born, title...).</summary>
    public JsonNode? Head;
    /// <summary>Tag of the realm whose ruler is the head (Gascony: ENG), if the head rules a realm.</summary>
    public string? HeadRules;
    /// <summary>The head's given name and birth year, where the gazetteer has them.</summary>
    public string? HeadName;
    public int? HeadBorn;
    public List<int> Provinces = new();
}

// ---------------------------------------------------------------------- history/realms.json

/// <summary>A country's realm at the start (history/realms.json, optional, by tag): its realm type, instead of the
/// one drawn by culture, and provinces that start in the crown's domain.</summary>
public sealed class RealmStartSetup
{
    /// <summary>A realm type id (common/realm_types), or null to keep the drawn one.</summary>
    public string? Type;
    /// <summary>The domain's share of the realm's people at the start, instead of the realm type's (research figures).</summary>
    public double? DomainShare;
    public List<int> CrownProvinces = new();
}

public static class HistorySetupData
{
    public const string DiplomacyPath = "history/diplomacy.json", LordshipsPath = "history/lordships.json", RealmsPath = "history/realms.json";
    public const string RecordsPath = "history/records.json";

    /// <summary>history/records.json (optional; the globe's): the gazetteer's records with what the built world made of them.</summary>
    public static List<GazetteerRecordSetup> LoadRecords(IDataSource src, List<string> errors) => Load<List<GazetteerRecordSetup>>(src, RecordsPath, errors) ?? new();

    public static Dictionary<string, RealmStartSetup> LoadRealms(IDataSource src, List<string> errors) =>
        Load<Dictionary<string, RealmStartSetup>>(src, RealmsPath, errors) ?? new();

    /// <summary>Checks history/realms.json: known tags and realm types, land provinces of the country.</summary>
    public static void ValidateRealms(Dictionary<string, RealmStartSetup> realms, ScenarioDef sc, IReadOnlyList<string> realmTypes, Sim.Map.MapData map, List<string> errors)
    {
        var owned = sc.Countries.ToDictionary(c => c.Tag, c => new HashSet<int>(c.Provinces));
        foreach (var (tag, r) in realms.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            string who = $"{RealmsPath}: {tag}";
            if (!owned.TryGetValue(tag, out var provs)) { errors.Add($"{who}: unknown country"); continue; }
            if (r.DomainShare is { } ds && !(ds > 0 && ds < 1)) errors.Add($"{who}: domain_share must lie between 0 and 1");
            if (r.Type != null && !realmTypes.Contains(r.Type)) errors.Add($"{who}: unknown realm type '{r.Type}' (common/realm_types: {string.Join(", ", realmTypes)})");
            foreach (int p in r.CrownProvinces)
                if (!provs.Contains(p)) errors.Add($"{who}: crown province {p} is not the country's");
        }
    }

    static readonly string[] Aims = { "conquest", "claim", "tribute", "subjugation", "humble", "independence" };

    public static WarAimKind ParseAim(string aim) => (WarAimKind)Math.Max(0, Array.IndexOf(Aims, aim));

    public static DiplomacySetup LoadDiplomacy(IDataSource src, List<string> errors) => Load<DiplomacySetup>(src, DiplomacyPath, errors) ?? new();

    public static List<LordshipSetup> LoadLordships(IDataSource src, List<string> errors) => Load<List<LordshipSetup>>(src, LordshipsPath, errors) ?? new();

    static T? Load<T>(IDataSource src, string path, List<string> errors) where T : class
    {
        if (!src.Exists(path)) return null;
        try { return JsonSerializer.Deserialize<T>(src.ReadText(path), Json.Data); }
        catch (JsonException e) { errors.Add($"{src.Origin(path)}: {e.Message}"); return null; }
    }

    /// <summary>Checks every tag, province, date and kind the two files name.</summary>
    public static void Validate(DiplomacySetup d, List<LordshipSetup> lords, ScenarioDef sc, Sim.Map.MapData map, List<string> errors)
    {
        var tags = new HashSet<string>(sc.Countries.Select(c => c.Tag));
        int start = SafeDay(sc.StartDate) ?? 0;
        void Tag(string who, string? t) { if (string.IsNullOrEmpty(t) || !tags.Contains(t)) errors.Add($"{who}: unknown country '{t}'"); }
        void Prov(string who, int p) { if (p < 0 || p >= map.Count || map.Provinces[p].Sea) errors.Add($"{who}: {p} is not a land province"); }
        void Day(string who, string? s, bool required)
        {
            if (string.IsNullOrEmpty(s)) { if (required) errors.Add($"{who}: date missing"); return; }
            if (SafeDay(s) == null) errors.Add($"{who}: '{s}' is not a date (y.m.d)");
        }
        string W = DiplomacyPath;
        var warIds = new HashSet<string>();
        foreach (var w in d.Wars)
        {
            string who = $"{W}: war '{w.Id}'";
            if (w.Id.Length == 0 || !warIds.Add(w.Id)) errors.Add($"{who}: missing or repeated id");
            if (w.Attackers.Count == 0 || w.Defenders.Count == 0) errors.Add($"{who}: needs attackers and defenders");
            foreach (var t in w.Attackers.Concat(w.Defenders)) Tag(who, t);
            if (w.Attackers.Intersect(w.Defenders).Any()) errors.Add($"{who}: a country on both sides");
            if (Array.IndexOf(Aims, w.Aim) < 0) errors.Add($"{who}: aim must be one of {string.Join(", ", Aims)}");
            foreach (var p in w.AimProvinces) Prov(who, p);
            Day(who, w.Since, false);
        }
        foreach (var h in d.Homages)
        {
            string who = $"{W}: homage of {h.Subject} to {h.Overlord}";
            Tag(who, h.Overlord); Tag(who, h.Subject);
            if (h.Overlord == h.Subject) errors.Add($"{who}: to itself");
            if (h.Fief != null && !lords.Any(l => l.Id == h.Fief)) errors.Add($"{who}: unknown fief '{h.Fief}'");
            Day(who, h.Since, false);
        }
        foreach (var t in d.Tributes)
        {
            string who = $"{W}: tribute of {t.Payer} to {t.Receiver}";
            Tag(who, t.Payer); Tag(who, t.Receiver);
            if (t.Share <= 0 || t.Share > 1) errors.Add($"{who}: share must be in (0, 1]");
            Day(who, t.Until, false);
            if (t.Until != null && SafeDay(t.Until) is int u && u <= start) errors.Add($"{who}: ends before the start date");
        }
        foreach (var a in d.Alliances)
        {
            string who = $"{W}: alliance of {a.A} and {a.B}";
            Tag(who, a.A); Tag(who, a.B);
            if (a.A == a.B) errors.Add($"{who}: with itself");
            if (a.Kind is not ("defensive" or "full")) errors.Add($"{who}: kind must be defensive or full");
        }
        foreach (var t in d.Truces)
        {
            string who = $"{W}: truce of {t.A} and {t.B}";
            Tag(who, t.A); Tag(who, t.B);
            Day(who, t.Until, true);
        }
        foreach (var c in d.Claims)
        {
            string who = $"{W}: claim of {c.Claimant} on {(string.IsNullOrEmpty(c.Holder) ? "unheld country" : c.Holder)}";
            Tag(who, c.Claimant);
            if (!string.IsNullOrEmpty(c.Holder)) Tag(who, c.Holder);
            else if (c.Provinces.Count == 0) errors.Add($"{who}: a claim on unheld country (no holder) names its provinces");
            foreach (var p in c.Provinces) Prov(who, p);
        }
        var ids = new HashSet<string>();
        foreach (var l in lords)
        {
            string who = $"{LordshipsPath}: '{l.Id}'";
            if (l.Id.Length == 0 || !ids.Add(l.Id)) errors.Add($"{who}: missing or repeated id");
            Tag(who, l.Realm);
            if (l.HeadRules != null) Tag(who + " head_rules", l.HeadRules);
            // appanage, native and command are the bureaucracy design's kinds (docs/design/bureaucracy.md, "Lordships"): the
            // stage-2 gazetteers record them; until that design is built they behave as lay lordships.
            if (l.Kind is not ("lay" or "church" or "town" or "order" or "league" or "appanage" or "native" or "command"))
                errors.Add($"{who}: kind must be lay, church, town, order, league, appanage, native or command");
            if (l.Autonomy < 0 || l.Autonomy > 1) errors.Add($"{who}: autonomy must be 0..1");
            if (l.SeatProvince >= 0) Prov(who, l.SeatProvince);
            foreach (var p in l.Provinces) Prov(who, p);
        }
    }

    public static int? SafeDay(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        try { return Date.Parse(s).Days; } catch (Exception) { return null; }
    }
}
