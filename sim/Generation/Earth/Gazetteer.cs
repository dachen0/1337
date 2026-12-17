using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Sim.Generation.Earth;

// The hand-written historical inputs of the earth world (docs/design/earth.md, "Gazetteer schema"): one folder per
// region under worlds/earth/src/, each with polities, places, lordships, regions and wars for 1 January 1337 plus its
// cultures and religions. Everything is by latitude and longitude, independent of province ids. Loading is lenient:
// unknown keys are ignored, numbers may be strings and the other way round, and broken files are reported and
// skipped (the regions are written in parallel with the map and may be half-finished).

public sealed class GzPerson
{
    public string Name = "";
    [JsonConverter(typeof(FlexString))] public string? Regnal;
    public string? House;
    [JsonConverter(typeof(FlexString))] public string? Born;
    public bool Female;
    public GzPerson? Spouse;
    public List<GzPerson> Children = new();
    public List<GzPerson> Kin = new();
    public string? Relation;
    /// <summary>Fields nothing reads yet, kept as written (on a ruler: body, members, regent, custody, senior).</summary>
    [JsonExtensionData] public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class GzPolity
{
    public string Tag = "";
    public string Name = "";
    public string? Adjective;
    public string? Capital;
    public string? RealmType;
    public string? Succession;
    public string? Religion;
    public string? PrimaryCulture;
    public string? Overlord;
    public bool Empire;
    public GzPerson? Ruler;
    /// <summary>The crown's domain as a share of people, from src/domains_1337.json (research figures), or null.</summary>
    [JsonIgnore] public double? DomainShare;
    /// <summary>Rulers of each name before the 1337 ruler ({"Edward": 2, "Henry": 3}); src/regnal_1337.json fills the rest.</summary>
    public Dictionary<string, int>? RegnalBefore;
    [JsonConverter(typeof(FlexString))] public string? Strength;
    public string? Color;
    [JsonIgnore] public string Region = "";
    /// <summary>Fields nothing reads yet, kept as written (titular, bonds, crown_men, labour, in_kind, court, ...).</summary>
    [JsonExtensionData] public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class GzMinority
{
    public string? Culture;
    public string? Religion;
    public double Share;
}

public sealed class GzPlace
{
    public string Name = "";
    public double Lat, Lon;
    public string? Owner;
    public string? Lordship;
    public string? Culture;
    public string? Religion;
    public List<GzMinority> Minorities = new();
    [JsonPropertyName("region")] public string? RegionId;
    public string Kind = "rural";
    public double Pop;
    public bool Port;
    /// <summary>A people outside every realm (with "owner": null), or inside one but answering to no one (stage-2 schema).</summary>
    public string? People;
    [JsonConverter(typeof(FlexString))] public string? Notes;
    /// <summary>An island or rock nobody lived on in 1337 (pop 0, "people": "(none: uninhabited)"; the Americas' files):
    /// it marks land to be drawn and found, with nobody (EarthHistory, EarthMapGenerator.CarveIslands).</summary>
    public bool Uninhabited;
    /// <summary>The true land area (km²) of the island or atoll the place stands for, where the map's grain is too
    /// coarse for it (the Pacific's atolls): with the position alone it makes an island province of that area, whether
    /// or not the coast data has a polygon for it (EarthMapGenerator.CarveIslands). Places of one group add up.</summary>
    [JsonPropertyName("island_km2")] public double? IslandKm2;
    /// <summary>How a people outside every realm was ruled (17 December schema): bands, villages, chiefdoms or lordships.
    /// "lordships" (many petty lords with tribute and no one over them) makes a polity of each town and its country,
    /// of the place's realm_type (else "circle"), not one tribal polity (EarthHistory, globe_rules).</summary>
    public string? Order;
    [JsonPropertyName("realm_type")] public string? RealmType;
    [JsonIgnore] public string Region = "";

    /// <summary>Rank for "the main place of a province": cities over towns over castles over rural anchors, then size.</summary>
    [JsonIgnore] public double Weight => Kind switch { "city" => 3000, "town" => 2000, "castle" => 1000, _ => 0 } + Pop;
}

public sealed class GzLordship
{
    public string Id = "";
    public string Name = "";
    public string? Realm;
    public string? Seat;
    public string? Kind;
    public string? House;
    /// <summary>Kept as written (name, born, heir, ...): the titles design builds on it.</summary>
    public JsonNode? Head;
    public bool Hereditary;
    public double Autonomy;
    [JsonConverter(typeof(FlexString))] public string? Notes;
    [JsonIgnore] public string Region = "";
}

public sealed class GzRegion
{
    public string Id = "";
    public string Name = "";
    public double PopulationK;
    public double UrbanShare;
    [JsonConverter(typeof(FlexString))] public string? Source;
    /// <summary>Grain the region sends to its realm's capital each year, in shi, and how (bureaucracy.md "What a
    /// gazetteer must record"): the town record's flows (history/towns.json, EarthHistory.TownsFile).</summary>
    public double GrainTributeShi;
    [JsonConverter(typeof(FlexString))] public string? TributeRoute;
    /// <summary>The region's river and canal works as written (read leniently: the regions' files differ).</summary>
    public JsonArray? Works;
    [JsonIgnore] public string Region = "";
}

public sealed class GzNamed
{
    public string Id = "";
    public string Name = "";
    public string? Group;
    public string? Color;
    /// <summary>On a copy of a definition another region owns: that home region (the reconciliation's rule).</summary>
    public string? Home;
    [JsonIgnore] public string Region = "";
}

/// <summary>Reads JSON strings, numbers and booleans (and arrays of them, joined) into a string.</summary>
public sealed class FlexString : JsonConverter<string?>
{
    public override string? Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        switch (r.TokenType)
        {
            case JsonTokenType.String: return r.GetString();
            case JsonTokenType.Number: return r.TryGetInt64(out var l) ? l.ToString(CultureInfo.InvariantCulture) : r.GetDouble().ToString(CultureInfo.InvariantCulture);
            case JsonTokenType.True: return "true";
            case JsonTokenType.False: return "false";
            case JsonTokenType.Null: return null;
            default:
                using (var doc = JsonDocument.ParseValue(ref r)) return doc.RootElement.ToString();
        }
    }

    public override void Write(Utf8JsonWriter w, string? v, JsonSerializerOptions o) => w.WriteStringValue(v);
}

/// <summary>The merged gazetteer of all regions, with tags made unique and every problem found listed.</summary>
public sealed class Gazetteer
{
    /// <summary>Tags other regions may refer to, the region that defines each, and its name (used for stubs).</summary>
    public static readonly Dictionary<string, (string Region, string Name)> FixedTags = BuildFixed();

    public readonly List<string> Regions = new();
    public readonly List<GzPolity> Polities = new();
    public readonly List<GzPlace> Places = new();
    public readonly List<GzLordship> Lordships = new();
    public readonly List<GzRegion> PopRegions = new();
    public readonly Dictionary<string, GzNamed> Cultures = new();
    public readonly Dictionary<string, GzNamed> Religions = new();
    /// <summary>Wars, truces, alliances and ties as written (tags renamed), one array per region.</summary>
    public readonly List<(string Region, JsonNode Node)> Wars = new();
    public readonly List<string> Issues = new();
    public readonly List<string> Renames = new();
    /// <summary>Each region's resources_1337.json (docs/design/earth.md, "Resources file"), as written.</summary>
    public readonly Dictionary<string, JsonObject> Resources = new();
    /// <summary>Polities of a later region that took a tag already held (a tag in use keeps its holder).</summary>
    public readonly List<string> Refused = new();

    /// <summary>The regions of stage 1, which settle their shared tags among themselves as they always have: the first
    /// folder by name keeps the tag, the others' polities are renamed (THO, BAL, POW, MEC, TYR, FER, BRE).</summary>
    public static readonly string[] StageOneRegions = { "centre", "east", "inner_asia", "south", "west" };
    /// <summary>Regions landed after stage 1, in the order they landed (append on merge). A tag in use keeps its holder:
    /// a polity of one of these taking a tag a stage-1 region or an earlier one holds is refused, and earthgen stops.
    /// A region not listed (one still being written) comes after every listed one.</summary>
    public static readonly string[] LandedAfterStageOne = { "india", "seasia", "china", "africa_south", "northeast", "mesoamerica", "south_america", "north_america", "oceania" };

    /// <summary>Stops the build when a region's polity took a tag already held.</summary>
    public void ThrowIfRefused()
    {
        if (Refused.Count > 0)
            throw new InvalidOperationException("gazetteer tags refused (a tag in use keeps its holder; the later region must choose another):\n  " +
                                                string.Join("\n  ", Refused));
    }

    /// <summary>The order in which regions claim tags: stage 1 by folder name, then the later regions as they landed.</summary>
    static int ClaimRank(string region)
    {
        int s = Array.IndexOf(StageOneRegions, region);
        if (s >= 0) return 0;
        int l = Array.IndexOf(LandedAfterStageOne, region);
        return l >= 0 ? 1 + l : 1 + LandedAfterStageOne.Length;
    }
    /// <summary>Places dropped as duplicates of another region's place nearby.</summary>
    public readonly List<string> Duplicates = new();

    public bool Empty => Places.Count == 0 && Polities.Count == 0;

    static readonly JsonSerializerOptions Opts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        IncludeFields = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>Loads every region folder under src (all but src/map), sorted by name; with <paramref name="only"/>,
    /// just those folders.</summary>
    public static Gazetteer Load(string srcDir, IReadOnlyCollection<string>? only = null, bool globeRules = false)
    {
        var gz = new Gazetteer();
        if (!Directory.Exists(srcDir)) return gz;
        foreach (var dir in Directory.GetDirectories(srcDir).OrderBy(d => d, StringComparer.Ordinal))
        {
            string region = Path.GetFileName(dir);
            if (region == "map") continue;
            if (only != null && !only.Contains(region)) continue;
            gz.LoadRegion(dir, region);
        }
        gz.Resolve();
        if (globeRules)
        {
            gz.TakeHomeCopies();
            gz.ApplyStageOneCorrections(Path.Combine(srcDir, "stage1_corrections_1337.json"));
        }
        // Earlier rulers by name (src/regnal_1337.json), under what a polity entry gives itself.
        var regnalPath = Path.Combine(srcDir, "regnal_1337.json");
        if (File.Exists(regnalPath) && JsonNode.Parse(File.ReadAllText(regnalPath), documentOptions: Json.Doc) is JsonObject table)
            foreach (var p in gz.Polities)
                if (table[p.Tag] is JsonObject counts)
                {
                    p.RegnalBefore ??= new Dictionary<string, int>();
                    foreach (var (name, v) in counts)
                        if (v is JsonValue jv && jv.TryGetValue<int>(out int n)) p.RegnalBefore.TryAdd(name, n);
                }
        var domainsPath = Path.Combine(srcDir, "domains_1337.json");
        if (File.Exists(domainsPath) && JsonNode.Parse(File.ReadAllText(domainsPath), documentOptions: Json.Doc) is JsonObject domains)
            foreach (var p in gz.Polities)
                if (domains[p.Tag]?["domain_share"] is JsonValue dv && dv.TryGetValue<double>(out double share) && share is > 0 and < 1)
                    p.DomainShare = share;
        return gz;
    }

    List<T> ReadList<T>(string dir, string file)
    {
        var path = Path.Combine(dir, file);
        if (!File.Exists(path)) return new List<T>();
        try
        {
            var text = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(text)) return new List<T>();
            var node = JsonNode.Parse(text, documentOptions: Json.Doc);
            var list = new List<T>();
            if (node is not JsonArray arr) { Issues.Add($"{Rel(path)}: expected a JSON array"); return list; }
            for (int i = 0; i < arr.Count; i++)
            {
                try
                {
                    var v = arr[i] == null ? default : arr[i]!.Deserialize<T>(Opts);
                    if (v != null) list.Add(v);
                }
                catch (Exception e) when (e is JsonException or FormatException or InvalidOperationException)
                {
                    Issues.Add($"{Rel(path)}: entry {i + 1}: {e.Message}");
                }
            }
            return list;
        }
        catch (Exception e) when (e is JsonException or IOException)
        {
            Issues.Add($"{Rel(path)}: unreadable, skipped ({e.Message})");
            return new List<T>();
        }
    }

    static string Rel(string path)
    {
        int k = path.Replace('\\', '/').IndexOf("/src/", StringComparison.Ordinal);
        return k >= 0 ? "src" + path.Replace('\\', '/')[(k + 4)..] : path;
    }

    // Per-region raw data until tags are resolved.
    readonly Dictionary<string, (List<GzPolity> Pol, List<GzPlace> Pl, List<GzLordship> Lo, List<GzRegion> Re, JsonNode? Wars)> raw = new();

    void LoadRegion(string dir, string region)
    {
        Regions.Add(region);
        var pol = ReadList<GzPolity>(dir, "polities_1337.json");
        var pl = ReadList<GzPlace>(dir, "places_1337.json");
        var lo = ReadList<GzLordship>(dir, "lordships_1337.json");
        var re = ReadList<GzRegion>(dir, "regions_1337.json");
        JsonNode? wars = null;
        var warPath = Path.Combine(dir, "wars_1337.json");
        if (File.Exists(warPath))
        {
            try { wars = JsonNode.Parse(File.ReadAllText(warPath), documentOptions: Json.Doc); }
            catch (JsonException e) { Issues.Add($"{Rel(warPath)}: unreadable, skipped ({e.Message})"); }
        }
        var resPath = Path.Combine(dir, "resources_1337.json");
        if (File.Exists(resPath))
        {
            try { if (JsonNode.Parse(File.ReadAllText(resPath), documentOptions: Json.Doc) is JsonObject res) Resources[region] = res; }
            catch (JsonException e) { Issues.Add($"{Rel(resPath)}: unreadable, skipped ({e.Message})"); }
        }
        foreach (var c in ReadList<GzNamed>(dir, "cultures.json")) AddNamed(Cultures, c, region, "culture");
        foreach (var r in ReadList<GzNamed>(dir, "religions.json")) AddNamed(Religions, r, region, "religion");
        foreach (var p in pol) p.Region = region;
        foreach (var p in pl) p.Region = region;
        foreach (var l in lo) l.Region = region;
        foreach (var r in re) r.Region = region;
        raw[region] = (pol, pl, lo, re, wars);
    }

    /// <summary>Every copy of each culture and religion id, in folder order (for the home rule).</summary>
    readonly Dictionary<(string What, string Id), List<GzNamed>> copies = new();

    /// <summary>Notes of the globe's rules applied while loading (home copies, stage-1 corrections), for the report.</summary>
    public readonly List<string> Applied = new();

    /// <summary>
    /// The reconciliation's rule for a culture or religion defined in more than one region (globe_rules): the home
    /// region's copy, which the other copies name with "home"; where no copy names one and the copies differ (the
    /// frozen stage-1 regions'), the copy of the region with most people of it in its places. Group and colour still
    /// fall back to the other copies where the home's lack them.
    /// </summary>
    void TakeHomeCopies()
    {
        var weight = new Dictionary<(string What, string Id, string Region), double>();
        foreach (var pl in Places)
        {
            if (pl.Culture is { } c) weight[("culture", c, pl.Region)] = weight.GetValueOrDefault(("culture", c, pl.Region)) + 1 + pl.Pop;
            if (pl.Religion is { } r) weight[("religion", r, pl.Region)] = weight.GetValueOrDefault(("religion", r, pl.Region)) + 1 + pl.Pop;
        }
        int marked = 0, weighed = 0;
        foreach (var ((what, id), list) in copies.OrderBy(kv => kv.Key.What, StringComparer.Ordinal).ThenBy(kv => kv.Key.Id, StringComparer.Ordinal))
        {
            if (list.Count < 2) continue;
            var into = what == "culture" ? Cultures : Religions;
            GzNamed? home = null;
            var named = list.Select(x => x.Home).Where(h => !string.IsNullOrEmpty(h)).Distinct().ToList();
            if (named.Count > 0)
            {
                home = list.FirstOrDefault(x => x.Region == named[0] && string.IsNullOrEmpty(x.Home));
                if (named.Count > 1) Issues.Add($"{what} '{id}': copies name different homes ({string.Join(", ", named)}); took {named[0]}");
                if (home != null) marked++;
            }
            else if (list.Select(x => (x.Name, x.Group ?? "", x.Color ?? "")).Distinct().Count() > 1)
            {
                home = list.OrderByDescending(x => weight.GetValueOrDefault((what, id, x.Region))).ThenBy(x => list.IndexOf(x)).First();
                weighed++;
                if (home != list[0]) Applied.Add($"{what} '{id}': copies differ; took src/{home.Region}'s, where most of its people are (was src/{list[0].Region}'s)");
            }
            if (home == null || ReferenceEquals(into[id], home)) continue;
            var keep = new GzNamed { Id = id, Name = string.IsNullOrEmpty(home.Name) ? into[id].Name : home.Name, Region = home.Region,
                                     Group = !string.IsNullOrEmpty(home.Group) ? home.Group : into[id].Group,
                                     Color = !string.IsNullOrEmpty(home.Color) ? home.Color : into[id].Color };
            into[id] = keep;
        }
        Applied.Add($"shared definitions: {marked} taken from the home their copies name, {weighed} differing ones from the region with most of their people");
    }

    /// <summary>
    /// The reconciliation's corrections to the frozen stage-1 files (src/stage1_corrections_1337.json), applied in a world
    /// built from all regions (globe_rules) and never in the stage-1 world: a polity's capital, succession (with its
    /// lineage) or court, a lordship's seat, and new records for a region's wars file. An entry whose "from" no longer
    /// matches, or which is text for its author (notes, doubles, places), is listed and left.
    /// </summary>
    void ApplyStageOneCorrections(string path)
    {
        if (!File.Exists(path)) return;
        JsonArray? list;
        try { list = JsonNode.Parse(File.ReadAllText(path), documentOptions: Json.Doc) as JsonArray; }
        catch (JsonException e) { Issues.Add($"{Rel(path)}: unreadable, skipped ({e.Message})"); return; }
        if (list == null) return;
        static string? S(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
        int done = 0;
        foreach (var e in list.OfType<JsonObject>())
        {
            string region = S(e["region"]) ?? "", file = S(e["file"]) ?? "", field = S(e["field"]) ?? "";
            string? tag = S(e["tag"]), id = S(e["id"]), from = S(e["from"]);
            var to = e["to"];
            string what = tag ?? id ?? "?";
            string? Left(string why) { Applied.Add($"stage-1 correction {region} {file} {what} {field}: {why}; left"); return null; }
            if (file == "polities_1337.json" && tag != null)
            {
                var pol = Polities.FirstOrDefault(x => x.Tag == tag && x.Region == region);
                if (pol == null) { Left("no such polity"); continue; }
                switch (field)
                {
                    case "capital" when S(to) is { } cap:
                        if (from != null && !string.Equals(pol.Capital, from, StringComparison.OrdinalIgnoreCase)) { Left($"its capital is '{pol.Capital}', not '{from}'"); continue; }
                        pol.Capital = cap; break;
                    case "succession" when S(to) is { } law:
                        if (from != null && pol.Succession != from) { Left($"its succession is '{pol.Succession}', not '{from}'"); continue; }
                        pol.Succession = law;
                        if (e["lineage"] is JsonNode lin) (pol.Extra ??= new())["lineage"] = JsonSerializer.SerializeToElement(lin);
                        break;
                    case "court" when to is JsonObject:
                        (pol.Extra ??= new())["court"] = JsonSerializer.SerializeToElement(to);
                        break;
                    default: Left("not a field the assembler sets"); continue;
                }
            }
            else if (file == "lordships_1337.json" && id != null && field == "seat" && S(to) is { } seat)
            {
                var l = Lordships.FirstOrDefault(x => (x.Id == id || x.Id == region + ":" + id) && x.Region == region);
                if (l == null) { Left("no such lordship"); continue; }
                if (from != null && !string.Equals(l.Seat, from, StringComparison.OrdinalIgnoreCase)) { Left($"its seat is '{l.Seat}', not '{from}'"); continue; }
                l.Seat = seat;
            }
            else if (file == "wars_1337.json" && field == "record" && to is JsonObject rec && Regions.Contains(region))
                Wars.Add((region, new JsonArray(JsonNode.Parse(rec.ToJsonString()))));
            else { Left("text for its author or the owner (notes, doubles, places)"); continue; }
            done++;
            Applied.Add($"stage-1 correction {region} {file} {what} {field}: {from ?? "(new)"} -> {(to is JsonValue ? S(to) : to?["id"] is JsonNode rid ? S(rid) : "set")}");
        }
        Applied.Add($"stage-1 corrections: {done} of {list.Count} applied");
    }

    void AddNamed(Dictionary<string, GzNamed> into, GzNamed v, string region, string what)
    {
        if (string.IsNullOrWhiteSpace(v.Id)) { Issues.Add($"src/{region}: a {what} without an id"); return; }
        v.Id = v.Id.Trim();
        v.Region = region;
        if (!copies.TryGetValue((what, v.Id), out var cl)) copies[(what, v.Id)] = cl = new List<GzNamed>();
        cl.Add(new GzNamed { Id = v.Id, Name = string.IsNullOrEmpty(v.Name) ? Sim.Data.GameData.Humanize(v.Id) : v.Name, Group = v.Group, Color = v.Color, Home = v.Home, Region = region });
        if (into.TryGetValue(v.Id, out var have))
        {
            // Regions share ids for the same people or faith (german, greek, catholic, ...): one definition, the
            // first region's name; only a different group is a real mismatch.
            if (!string.IsNullOrEmpty(have.Group) && !string.IsNullOrEmpty(v.Group) && have.Group != v.Group)
                Issues.Add($"src/{region}: {what} '{v.Id}' has group '{v.Group}', but '{have.Group}' elsewhere; keeping '{have.Group}'");
            if (string.IsNullOrEmpty(have.Group)) have.Group = v.Group;
            if (string.IsNullOrEmpty(have.Color)) have.Color = v.Color;
            return;
        }
        if (string.IsNullOrEmpty(v.Name)) v.Name = Sim.Data.GameData.Humanize(v.Id);
        into[v.Id] = v;
    }

    static bool IsTag(string? s) => s != null && s.Length is 3 or 4 && s.All(c => c is >= 'A' and <= 'Z');

    void Resolve()
    {
        // 1. Who defines each tag. Fixed tags belong to their region; any other tag to the first region to claim it:
        // the stage-1 regions by folder name, then the later regions in the order they landed. A later region's
        // polity taking a tag already held is refused.
        var owner = new Dictionary<string, string>();
        foreach (var region in Regions.OrderBy(ClaimRank).ThenBy(r => r, StringComparer.Ordinal))
            foreach (var p in raw[region].Pol)
            {
                p.Tag = (p.Tag ?? "").Trim().ToUpperInvariant();
                if (!IsTag(p.Tag)) { Issues.Add($"src/{region}: polity '{p.Name}' has a bad tag '{p.Tag}' (3-4 capital letters)"); continue; }
                bool later = ClaimRank(region) > 0;
                if (FixedTags.TryGetValue(p.Tag, out var f) && f.Region != region)
                {
                    if (raw.TryGetValue(f.Region, out var fr) && fr.Pol.Any(q => (q.Tag ?? "").Trim().ToUpperInvariant() == p.Tag))
                    {
                        if (later) Refused.Add($"{p.Tag} of src/{region} ({p.Name}): src/{f.Region} holds it");
                        Issues.Add($"src/{region}: defines {p.Tag} ({p.Name}), a fixed tag of region {f.Region}; using {f.Region}'s");
                        continue;
                    }
                    Issues.Add($"src/{region}: defines {p.Tag} ({p.Name}), a fixed tag of region {f.Region}, which has not defined it yet; using it for now");
                }
                if (later && owner.TryGetValue(p.Tag, out var holder) && holder != region)
                    Refused.Add($"{p.Tag} of src/{region} ({p.Name}): src/{holder} holds it");
                owner.TryAdd(p.Tag, region);
            }
        var used = new HashSet<string>(owner.Keys);
        foreach (var t in FixedTags.Keys) used.Add(t);
        // 2. Renames for colliding non-fixed tags.
        var renameIn = Regions.ToDictionary(r => r, _ => new Dictionary<string, string>());
        foreach (var region in Regions)
            foreach (var p in raw[region].Pol)
            {
                if (!IsTag(p.Tag) || owner.GetValueOrDefault(p.Tag) == region) continue;
                if (FixedTags.ContainsKey(p.Tag)) continue;
                if (renameIn[region].ContainsKey(p.Tag)) continue;
                string nt = NewTag(p.Tag, region, used);
                renameIn[region][p.Tag] = nt;
                Renames.Add($"{p.Tag} of src/{region} ({p.Name}) renamed {nt}: {owner[p.Tag]} uses {p.Tag}");
            }
        string Ren(string region, string? tag)
        {
            if (tag == null) return "";
            var t = tag.Trim().ToUpperInvariant();
            return renameIn[region].TryGetValue(t, out var nt) ? nt : t;
        }
        // 3. Collect, applying renames and region-qualifying region and lordship ids.
        var seenTags = new HashSet<string>();
        foreach (var region in Regions)
        {
            var (pol, pl, lo, re, wars) = raw[region];
            foreach (var p in pol)
            {
                if (!IsTag(p.Tag)) continue;
                p.Tag = Ren(region, p.Tag);
                if (owner.GetValueOrDefault(p.Tag, region) != region && FixedTags.ContainsKey(p.Tag)) continue; // another region's fixed tag
                if (!seenTags.Add(p.Tag)) { Issues.Add($"src/{region}: polity {p.Tag} defined twice; keeping the first"); continue; }
                if (p.Overlord != null) p.Overlord = Ren(region, p.Overlord);
                Polities.Add(p);
            }
            foreach (var p in pl)
            {
                if (p.Owner != null) p.Owner = Ren(region, p.Owner);
                if (p.RegionId != null) p.RegionId = region + ":" + p.RegionId.Trim();
                if (p.Lordship != null) p.Lordship = region + ":" + p.Lordship.Trim();
                p.Kind = (p.Kind ?? "rural").Trim().ToLowerInvariant();
                if (double.IsNaN(p.Lat) || double.IsNaN(p.Lon) || Math.Abs(p.Lat) > 90 || Math.Abs(p.Lon) > 180 || (p.Lat == 0 && p.Lon == 0))
                {
                    Issues.Add($"src/{region}: place '{p.Name}' has bad coordinates ({p.Lat}, {p.Lon}); skipped");
                    continue;
                }
                Places.Add(p);
            }
            foreach (var l in lo)
            {
                if (string.IsNullOrWhiteSpace(l.Id)) { Issues.Add($"src/{region}: lordship '{l.Name}' has no id"); continue; }
                l.Id = region + ":" + l.Id.Trim();
                if (l.Realm != null) l.Realm = Ren(region, l.Realm);
                Lordships.Add(l);
            }
            foreach (var r in re)
            {
                if (string.IsNullOrWhiteSpace(r.Id)) { Issues.Add($"src/{region}: a population region without an id"); continue; }
                r.Id = region + ":" + r.Id.Trim();
                PopRegions.Add(r);
            }
            if (wars != null)
            {
                RenameTags(wars, renameIn[region]);
                Wars.Add((region, wars));
            }
        }
        DropDuplicatePlaces();
        DropDuplicateRegions();
    }

    /// <summary>Within 5 km, places from two regions are one place (border regions both list frontier towns, the
    /// north Atlantic islands): keep the one from the region that defines its owner's tag, else the first region's.</summary>
    const double SameSiteKm = 1.5;

    /// <summary>Two names for one place: any of their alternatives ("Legnica (Liegnitz)", "Ragusa / Dubrovnik") agree
    /// after folding case, accents and punctuation, or one starts with the other (four letters at least).</summary>
    internal static bool SameName(string a, string b)
    {
        static IEnumerable<string> Alts(string n) => n.Split(new[] { '(', ')', '/', ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(Fold).Where(x => x.Length > 0);
        var A = Alts(a).ToList(); var B = Alts(b).ToList();
        return A.Any(x => B.Any(y => x == y || (Math.Min(x.Length, y.Length) >= 4 && (x.StartsWith(y, StringComparison.Ordinal) || y.StartsWith(x, StringComparison.Ordinal)))));
    }

    static string Fold(string s)
    {
        var d = s.Replace("ł", "l").Replace("Ł", "L").Replace("ø", "o").Replace("Ø", "O").Replace("ß", "ss").Replace("æ", "ae")
            .Replace("đ", "d").Replace("Đ", "D").Replace("ı", "i").Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder();
        foreach (char c in d)
            if (char.IsLetter(c) && System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }

    /// <summary>Places of two regions within 5 km of each other with different names, both kept.</summary>
    public readonly List<string> NearPairs = new();

    void DropDuplicatePlaces()
    {
        const double km = 5;
        var definedIn = new Dictionary<string, string>();
        foreach (var p in Polities) definedIn.TryAdd(p.Tag, p.Region);
        foreach (var (t, f) in FixedTags) definedIn.TryAdd(t, f.Region);
        var cells = new Dictionary<(int, int), List<int>>();
        (int, int) Cell(GzPlace p) => ((int)Math.Floor(p.Lat * 20), (int)Math.Floor(p.Lon * 20));
        var drop = new bool[Places.Count];
        for (int i = 0; i < Places.Count; i++)
        {
            var a = Places[i];
            var (cy, cx) = Cell(a);
            for (int dy = -1; dy <= 1 && !drop[i]; dy++)
                for (int dx = -1; dx <= 1 && !drop[i]; dx++)
                {
                    if (!cells.TryGetValue((cy + dy, cx + dx), out var list)) continue;
                    foreach (int j in list)
                    {
                        var b = Places[j];
                        if (drop[j] || b.Region == a.Region) continue;
                        double d = EarthGrid.GreatCircleKm(a.Lon, a.Lat, b.Lon, b.Lat);
                        if (d > km) continue;
                        // Within 5 km the names must agree (after folding accents and alternatives); within 1.5 km any
                        // two places are one. Near pairs with different names are both kept and listed.
                        if (d > SameSiteKm && !SameName(a.Name, b.Name))
                        {
                            NearPairs.Add($"{a.Name} (src/{a.Region}, {a.Owner}) and {b.Name} (src/{b.Region}, {b.Owner}), {d:F1} km apart: both kept");
                            continue;
                        }
                        bool aHome = a.Owner != null && definedIn.GetValueOrDefault(a.Owner) == a.Region;
                        bool bHome = b.Owner != null && definedIn.GetValueOrDefault(b.Owner) == b.Region;
                        // The place of the region that defines its owner is kept; else the earlier-landed region's (the
                        // stage-1 regions, then the landing order: ClaimRank), else the earlier folder's.
                        int ra = ClaimRank(a.Region), rb = ClaimRank(b.Region);
                        int loser = aHome != bHome ? (aHome ? j : i) : ra < rb ? j : i;
                        drop[loser] = true;
                        var w = Places[loser]; var k = Places[loser == i ? j : i];
                        // Between stage-1 regions the line is as it was (the stage-1 world regenerates unchanged); with a
                        // later region, where and why.
                        Duplicates.Add(ra == 0 && rb == 0 ? $"{w.Name} (src/{w.Region}, {w.Owner}) duplicates {k.Name} (src/{k.Region}, {k.Owner}); kept src/{k.Region}'s"
                            : $"{w.Name} (src/{w.Region}, {w.Owner}, {w.Lat}, {w.Lon}) duplicates {k.Name} (src/{k.Region}, {k.Owner}), {d:F1} km apart; kept src/{k.Region}'s" +
                              (aHome != bHome ? " (it defines the owner)" : ra != rb ? " (landed first)" : " (folder order)"));
                        if (loser == i) break;
                    }
                }
            if (!drop[i]) { if (!cells.TryGetValue((cy, cx), out var l)) cells[(cy, cx)] = l = new List<int>(); l.Add(i); }
        }
        var kept = Places.Where((_, i) => !drop[i]).ToList();
        Places.Clear();
        Places.AddRange(kept);
    }

    /// <summary>Two gazetteer regions describing the same population region (same name, e.g. Northern Khwarazm in
    /// east and south) would count its people twice: keep the copy from the region that defines the owner of most of
    /// the places naming either, and point those places at it.</summary>
    void DropDuplicateRegions()
    {
        var definedIn = new Dictionary<string, string>();
        foreach (var p in Polities) definedIn.TryAdd(p.Tag, p.Region);
        foreach (var (t, f) in FixedTags) definedIn.TryAdd(t, f.Region);
        static string Norm(string n) => new string(n.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        var remap = new Dictionary<string, string>();
        foreach (var g in PopRegions.GroupBy(r => Norm(r.Name)).Where(g => g.Key.Length > 0 && g.Select(r => r.Region).Distinct().Count() > 1))
        {
            // Keep the copy whose file holds more of the region's places (after duplicate places are dropped), then
            // the file of the realms that own them.
            var ids = g.Select(r => r.Id).ToHashSet();
            var placesIn = new Dictionary<string, int>();
            var votes = new Dictionary<string, int>();
            foreach (var pl in Places)
            {
                if (pl.RegionId == null || !ids.Contains(pl.RegionId)) continue;
                if (g.Any(r => r.Id == pl.RegionId && r.Region == pl.Region)) placesIn[pl.Region] = placesIn.GetValueOrDefault(pl.Region) + 1;
                if (pl.Owner != null && definedIn.TryGetValue(pl.Owner, out var home)) votes[home] = votes.GetValueOrDefault(home) + 1;
            }
            var keep = g.OrderByDescending(r => placesIn.GetValueOrDefault(r.Region)).ThenByDescending(r => votes.GetValueOrDefault(r.Region))
                .ThenBy(r => r.Region, StringComparer.Ordinal).First();
            foreach (var r in g)
                if (r != keep)
                {
                    remap[r.Id] = keep.Id;
                    Duplicates.Add($"region {r.Region}:{r.Id} ({r.Name}, {r.PopulationK:F0}k, {placesIn.GetValueOrDefault(r.Region)} places) duplicates " +
                                   $"{keep.Region}:{keep.Id} ({keep.PopulationK:F0}k, {placesIn.GetValueOrDefault(keep.Region)} places); kept {keep.Region}'s");
                }
        }
        if (remap.Count == 0) return;
        PopRegions.RemoveAll(r => remap.ContainsKey(r.Id));
        foreach (var pl in Places)
            if (pl.RegionId != null && remap.TryGetValue(pl.RegionId, out var to)) pl.RegionId = to;
    }

    static void RenameTags(JsonNode node, Dictionary<string, string> map)
    {
        if (map.Count == 0) return;
        switch (node)
        {
            case JsonArray a:
                for (int i = 0; i < a.Count; i++)
                {
                    if (a[i] is JsonValue v && v.TryGetValue<string>(out var s) && map.TryGetValue(s, out var nt)) a[i] = nt;
                    else if (a[i] != null) RenameTags(a[i]!, map);
                }
                break;
            case JsonObject o:
                foreach (var key in o.Select(kv => kv.Key).ToList())
                {
                    var c = o[key];
                    if (c is JsonValue v && v.TryGetValue<string>(out var s) && map.TryGetValue(s, out var nt)) o[key] = nt;
                    else if (c != null) RenameTags(c, map);
                }
                break;
        }
    }

    static string NewTag(string tag, string region, HashSet<string> used)
    {
        char r = char.ToUpperInvariant(region.FirstOrDefault('X'));
        var cands = new List<string>();
        if (tag.Length == 3) cands.Add(tag + r);
        cands.Add(tag[..3] + r);
        for (char c = 'A'; c <= 'Z'; c++) cands.Add(tag[..3] + c);
        for (char c = 'A'; c <= 'Z'; c++) cands.Add(tag[..2] + r + c);
        foreach (var c in cands)
            if (used.Add(c)) return c;
        for (int i = 0; ; i++)
        {
            var c = $"{r}{(char)('A' + i / 676 % 26)}{(char)('A' + i / 26 % 26)}{(char)('A' + i % 26)}";
            if (used.Add(c)) return c;
        }
    }

    static Dictionary<string, (string, string)> BuildFixed()
    {
        var d = new Dictionary<string, (string, string)>();
        void Add(string region, string list)
        {
            foreach (var item in list.Split(';'))
            {
                var t = item.Trim();
                d[t[..3]] = (region, t[4..].Trim());
            }
        }
        Add("west", "ENG England; SCO Scotland; FRA France; NAV Navarre; CAS Castile; ARA Aragon; POR Portugal; GRA Granada; " +
                    "FLA Flanders; BRT Brittany; BUR Burgundy; MAJ Majorca");
        Add("centre", "BAV Bavaria; BOH Bohemia; AUS Austria; BRA Brandenburg; SAX Saxony-Wittenberg; PAL The Palatinate; " +
                      "PAP The Papal States; NAP Naples; SIC Sicily; VEN Venice; GEN Genoa; FLO Florence; MIL Milan; SAV Savoy; " +
                      "DEN Denmark; SWE Sweden; NOR Norway; TEU The Teutonic Order; LIV The Livonian Order");
        Add("east", "POL Poland; LIT Lithuania; HUN Hungary; SER Serbia; BUL Bulgaria; BYZ Byzantium; WAL Wallachia; BOS Bosnia; " +
                    "MOS Moscow; NOV Novgorod; TVE Tver; GOL The Golden Horde; GEO Georgia; TRE Trebizond; ACH Achaea; ATH Athens");
        Add("south", "OTT The Ottomans; KAR Karaman; MAM The Mamluk Sultanate; MAR The Marinids; TLE Tlemcen; HAF The Hafsids; " +
                     "MAL Mali; ETH Ethiopia; MKR Makuria; YEM The Rasulids; JAL The Jalayirids; CHO The Chobanids; INJ The Injuids; " +
                     "MUZ The Muzaffarids; KRT The Kartids; CHA The Chagatai Khanate; DEL Delhi; CYP Cyprus; KNI The Knights of Rhodes; " +
                     "ARM Cilician Armenia");
        return d;
    }
}
