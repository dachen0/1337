using System.Text.Json;
using System.Text.Json.Nodes;
using Sim.Data;
using Sim.Generation.Earth;
using Sim.Map;

namespace Sim.Generation;

/// <summary>
/// Writes a built earth world's <c>history/known_world.json</c> (docs/design/known_world.md §9) from the gazetteers it
/// was built from and the built map, reading the assembler's classes without changing them:
/// <list type="bullet">
/// <item>Regions: each land province's gazetteer population region, by the assembler's own rule (the places inside a
/// province vote by weight; a province without a place takes the region of the nearest province with one overland,
/// within the same reach). A stand-in until earthgen writes <c>history/regions.json</c> from its own vote; places of
/// every gazetteer folder vote, so land whose history is still a placeholder has its regions too.</item>
/// <item>Routes: each trade record's ends (its ports where it names them, else its parties' seats) joined by the
/// cheapest way over land and sea (sea at a fifth of the cost a km, as a ship against a caravan), held by its carriers
/// (the record's carriers field, else the merchants of its first party's culture).</item>
/// <item>Horizons: worlds/earth/src/horizons_1337.json, places and regions resolved to provinces; a holder the world
/// lacks is stood in for by the realm that holds its seat, named in the entry.</item>
/// </list>
/// </summary>
public static class KnownWorldBuild
{
    public const string HorizonsFile = "horizons_1337.json";
    const double ReachKm = 160, SparseReachKm = 350; // the assembler's (EarthHistory)
    const double SeaCost = 0.2;

    public static KnownWorldFile Build(GameData data, string worldPath, Action<string> log)
    {
        var settings = EarthSettings.Read(worldPath);
        var gz = Gazetteer.Load(settings.Src, null);
        var map = data.Map;
        var src = data.Source;
        int n = map.Count;
        var file = new KnownWorldFile { MapHash = map.Hash };
        void Report(string s) { file.Report.Add(s); log(s); }

        using var projDoc = JsonDocument.Parse(src.ReadText("map/projection.json"), Json.Doc);
        var grid = EarthGrid.FromJson(projDoc.RootElement);
        var infos = src.Exists("map/earth_provinces.json") ? EarthMapGenerator.ReadInfos(src.ReadText("map/earth_provinces.json")) : new();
        var passable = new bool[n];
        for (int p = 0; p < n; p++)
            passable[p] = !map.Provinces[p].Sea && !map.Provinces[p].Impassable && !(p < infos.Count && infos[p].Waste);

        // ------------------------------------------------------------ places onto provinces
        int ProvinceAt(double lon, double lat, Func<int, bool> ok)
        {
            var (fx, fy) = grid.ToPx(lon, lat);
            int x0 = (int)fx, y0 = (int)fy;
            for (int r = 0; r <= 12; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        int x = x0 + dx, y = y0 + dy;
                        if (map.WrapsX) x = ((x % map.Width) + map.Width) % map.Width;
                        if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) continue;
                        int p = map.Pixels[y * map.Width + x];
                        if (p < n && ok(p)) return p;
                    }
            return -1;
        }
        var placeProv = new int[gz.Places.Count];
        for (int k = 0; k < gz.Places.Count; k++) placeProv[k] = ProvinceAt(gz.Places[k].Lon, gz.Places[k].Lat, p => passable[p]);
        // For naming a place known (not for the regions' vote): any land, waste and ice included.
        var placeLand = new int[gz.Places.Count];
        for (int k = 0; k < gz.Places.Count; k++)
            placeLand[k] = placeProv[k] >= 0 ? placeProv[k] : ProvinceAt(gz.Places[k].Lon, gz.Places[k].Lat, p => !map.Provinces[p].Sea);

        // ------------------------------------------------------------ regions (the assembler's vote, as a stand-in)
        var regionOf = new string?[n];
        var dist = new double[n];
        Array.Fill(dist, double.MaxValue);
        var votes = new Dictionary<string, double>[n];
        for (int k = 0; k < gz.Places.Count; k++)
        {
            int p = placeProv[k];
            var rid = gz.Places[k].RegionId;
            if (p < 0 || string.IsNullOrEmpty(rid)) continue;
            votes[p] ??= new Dictionary<string, double>();
            votes[p][rid] = votes[p].GetValueOrDefault(rid) + EarthHistory.PlaceWeight(gz.Places[k]);
        }
        var pq = new PriorityQueue<int, double>();
        for (int p = 0; p < n; p++)
        {
            if (votes[p] == null) continue;
            regionOf[p] = votes[p].OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).First().Key;
            dist[p] = 0;
            pq.Enqueue(p, 0);
        }
        double Km(int a, int b) => map.GreatCircleKm(a, b);
        while (pq.TryDequeue(out int p, out double d))
        {
            if (d > dist[p]) continue;
            foreach (int q in map.Provinces[p].Neighbors)
            {
                if (!passable[q] || votes[q] != null) continue;
                double nd = d + Km(p, q);
                double reach = q < infos.Count && infos[q].Density < 2 ? SparseReachKm : ReachKm;
                if (nd >= dist[q] || nd > reach) continue;
                dist[q] = nd; regionOf[q] = regionOf[p];
                pq.Enqueue(q, nd);
            }
        }
        var names = gz.PopRegions.GroupBy(r => r.Id).ToDictionary(g => g.Key, g => g.First().Name);
        var byRegion = new SortedDictionary<string, List<int>>(StringComparer.Ordinal);
        for (int p = 0; p < n; p++)
            if (regionOf[p] is { } rg) (byRegion.TryGetValue(rg, out var l) ? l : byRegion[rg] = new List<int>()).Add(p);
        foreach (var (id, ps) in byRegion) file.Regions.Add(new KnownRegionDef { Id = id, Name = names.GetValueOrDefault(id, id), Provinces = ps });
        int land = Enumerable.Range(0, n).Count(p => !map.Provinces[p].Sea);
        int inRegion = byRegion.Values.Sum(l => l.Count);
        Report($"regions: {file.Regions.Count} gazetteer regions hold {inRegion} of {land} land provinces (the rest are grouped by the sim); " +
               $"{gz.PopRegions.Count - file.Regions.Count} regions of the gazetteers have no province on this map");

        // ------------------------------------------------------------ holders of this world
        var countries = data.Scenario.Countries;
        var tagOf = new string?[n];
        foreach (var c in countries) foreach (int p in c.Provinces) if (p >= 0 && p < n) tagOf[p] = c.Tag;
        var byTag = countries.ToDictionary(c => c.Tag);
        bool HasCulture(string id) => data.Cultures.IndexOf(id) >= 0;
        // A gazetteer tag is this world's realm only if the world's realm of that tag holds the polity's capital (the
        // globe's placeholder realms reuse tags of gazetteers it was built without: QSQ there is not Cuzco).
        bool TagHere(string tag)
        {
            if (!byTag.TryGetValue(tag, out var c)) return false;
            var cap = gz.Polities.FirstOrDefault(x => x.Tag == tag)?.Capital;
            if (cap == null) return true;
            int p = PlaceProvince(cap);
            return p < 0 || tagOf[p] == tag || c.Capital == p;
        }

        // Places by name (a name may be "folder:Name"): the heaviest of that name.
        int PlaceProvince(string name)
        {
            string? folder = null;
            int colon = name.IndexOf(':');
            if (colon > 0 && gz.Regions.Contains(name[..colon])) { folder = name[..colon]; name = name[(colon + 1)..]; }
            int best = -1;
            double bw = -1;
            for (int k = 0; k < gz.Places.Count; k++)
            {
                var pl = gz.Places[k];
                if (placeLand[k] < 0 || !string.Equals(pl.Name, name, StringComparison.OrdinalIgnoreCase)) continue;
                if (folder != null && pl.Region != folder) continue;
                double w = EarthHistory.PlaceWeight(pl);
                if (w > bw) { bw = w; best = placeLand[k]; }
            }
            return best;
        }

        // ------------------------------------------------------------ routes from the trade records
        // Gazetteer references the horizons file corrects (a tag one folder uses for another folder's polity).
        var hzNode = File.Exists(System.IO.Path.Combine(settings.Src, HorizonsFile))
            ? JsonNode.Parse(File.ReadAllText(System.IO.Path.Combine(settings.Src, HorizonsFile)), documentOptions: Json.Doc) as JsonObject : null;
        var aliases = new Dictionary<(string, string), string>();
        foreach (var a in (hzNode?["party_aliases"] as JsonArray)?.OfType<JsonObject>() ?? Enumerable.Empty<JsonObject>())
            if ((string?)a["record"] is { } ar && (string?)a["tag"] is { } at && (string?)a["means"] is { } am) aliases[(ar, at)] = am;
        bool Coastal(int p)
        {
            foreach (int q in map.Provinces[p].Neighbors)
                if (map.Provinces[q].Sea && !(q < infos.Count && infos[q].Lake)) return true;
            return false;
        }
        // A party's end: its province nearest the lead's seat (a port, where the lead's seat is one: the trade went by sea).
        int PartyEnd(string tag, int lead)
        {
            var c = byTag[tag];
            if (lead < 0) return c.Capital;
            bool sea = Coastal(lead);
            int best = -1;
            double bd = double.MaxValue;
            foreach (int p in c.Provinces)
            {
                if (p < 0 || p >= n || map.Provinces[p].Sea || (sea && !Coastal(p))) continue;
                double d = map.GreatCircleKm(lead, p);
                if (d < bd) { bd = d; best = p; }
            }
            return best >= 0 ? best : c.Capital;
        }
        int routes = 0;
        foreach (var (folder, node) in gz.Wars)
        {
            if (node is not JsonArray arr) continue;
            foreach (var rec in arr.OfType<JsonObject>())
            {
                if ((string?)rec["type"] != "trade") continue;
                string id = $"{folder}:{(string?)rec["id"] ?? (string?)rec["name"]}";
                string name = (string?)rec["name"] ?? id;
                string Alias(string t) => aliases.TryGetValue((id, t), out var m) ? m : t;
                var parties = (rec["parties"] as JsonArray)?.Select(x => (string?)x).Where(x => x != null).Select(x => Alias(x!)).Where(TagHere).ToList() ?? new();
                var ends = new List<int>();
                if (rec["ports"] is JsonArray ports)
                    foreach (var pn in ports.Select(x => (string?)x).Where(x => x != null))
                    {
                        int p = PlaceProvince(pn!);
                        if (p >= 0 && !ends.Contains(p)) ends.Add(p);
                        else if (p < 0) Report($"route {id}: port '{pn}' is no place on this map");
                    }
                var allParties = (rec["parties"] as JsonArray)?.Select(x => (string?)x).Where(x => x != null).Select(x => Alias(x!)).ToList() ?? new();
                // The ports are stations, not the whole list: each party's end too (a record's parties trade along it).
                foreach (var t in allParties)
                    {
                        // The lead's seat, then each party's nearest province to it (its realm here), else its gazetteer
                        // capital as a place on the map.
                        int cap = parties.Contains(t) ? (ends.Count == 0 ? byTag[t].Capital : PartyEnd(t, ends[0])) : -1;
                        if (cap < 0 && gz.Polities.FirstOrDefault(x => x.Tag == t)?.Capital is { } cp) cap = PlaceProvince(cp);
                        if (cap >= 0 && !ends.Contains(cap)) ends.Add(cap);
                    }
                if (ends.Count < 2) { Report($"route {id}: fewer than two ends in this world (parties present: {string.Join(", ", parties)})"); continue; }

                var holders = new List<string>();
                if (rec["carriers"] is JsonArray carriers)
                    foreach (var cu in carriers.Select(x => (string?)x).Where(x => x != null))
                        if (HasCulture(cu!)) holders.Add("community:" + cu);
                if (holders.Count == 0 && parties.Count > 0 && HasCulture(byTag[parties[0]].Culture) && byTag[parties[0]].Culture != "unassigned")
                    holders.Add("community:" + byTag[parties[0]].Culture);
                if (holders.Count == 0 && allParties.Count > 0 && gz.Polities.FirstOrDefault(x => x.Tag == allParties[0])?.PrimaryCulture is { } pc && HasCulture(pc))
                    holders.Add("community:" + pc);
                string? standIn = null;
                if (holders.Count == 0 && tagOf[ends[0]] is { } t0)
                {
                    holders.Add(t0);
                    standIn = t0;
                }
                if (holders.Count == 0) { Report($"route {id}: no carrier in this world"); continue; }
                string contact = (string?)rec["contact"] ?? "regular";
                int age = contact switch { "occasional" => 60, "lapsed" => 12 * 150, _ => 6 };
                for (int i = 1; i < ends.Count; i++)
                {
                    var path = Path(map, passable, ends[0], ends[i]);
                    if (path == null) { Report($"route {id}: no way from {map.Provinces[ends[0]].Name} to {map.Provinces[ends[i]].Name}"); continue; }
                    file.Routes.Add(new KnownRouteDef
                    {
                        Id = id, Holders = holders, Contact = contact, AgeMonths = age, Provinces = path,
                        Source = name + (standIn != null ? $" (carried by {standIn}, standing in: the carriers are not in this world)" : ""),
                    });
                    routes++;
                }
            }
        }
        Report($"routes: {routes} from the gazetteers' trade records");

        // ------------------------------------------------------------ quarters, embassies and travellers in the gazetteers
        // (docs/design/earth.md, "Additions from the reconciliation"; the frozen stage-1 files' corrections included).
        // A party's court here: its tag, else the realm that holds its gazetteer capital (a stand-in), else none.
        (string? Tag, string? For) Court(string t)
        {
            if (TagHere(t)) return (t, null);
            if (gz.Polities.FirstOrDefault(x => x.Tag == t)?.Capital is { } cp && PlaceProvince(cp) is int p and >= 0 && tagOf[p] is { } h) return (h, t);
            return (null, null);
        }
        int Seat(string t) =>
            TagHere(t) ? byTag[t].Capital : gz.Polities.FirstOrDefault(x => x.Tag == t)?.Capital is { } cp ? PlaceProvince(cp) : -1;
        string? CultureOf(string g) =>
            HasCulture(g) ? g : gz.Polities.FirstOrDefault(x => x.Tag == g)?.PrimaryCulture is { } pc && HasCulture(pc) ? pc : null;
        int startYr = Sim.Date.Parse(data.Scenario.StartDate).Year;
        int AgeOf(JsonObject rec) =>
            (string?)rec["since"] is { } since && System.Text.RegularExpressions.Regex.Match(since, @"\d{4}") is { Success: true } m
                ? Math.Max(6, (startYr - int.Parse(m.Value)) * 12 - 6) : 6;
        var records = new List<(string Folder, JsonObject Rec)>();
        foreach (var (folder, node) in gz.Wars)
            if (node is JsonArray arr) foreach (var rec in arr.OfType<JsonObject>()) records.Add((folder, rec));
        var corrections = System.IO.Path.Combine(settings.Src, "stage1_corrections_1337.json");
        if (File.Exists(corrections) && JsonNode.Parse(File.ReadAllText(corrections), documentOptions: Json.Doc) is JsonArray fixes)
            foreach (var fix in fixes.OfType<JsonObject>())
                if (fix["to"] is JsonObject to) records.Add(("stage1_corrections", to));
        int gzQuarters = 0, gzContacts = 0, gzTravellers = 0;
        foreach (var (folder, rec) in records)
        {
            string id = $"{folder}:{(string?)rec["id"] ?? (string?)rec["name"]}";
            string name = (string?)rec["name"] ?? id;
            switch ((string?)rec["type"])
            {
                case "quarter":
                {
                    int p = (string?)rec["place"] is { } place ? PlaceProvince(place) : -1;
                    if (p < 0) { Report($"quarter {id}: '{(string?)rec["place"]}' is no place on this map"); break; }
                    foreach (var g in (rec["guests"] as JsonArray)?.Select(x => (string?)x).Where(x => x != null) ?? Enumerable.Empty<string?>())
                    {
                        if (CultureOf(g!) is not { } cul) { Report($"quarter {id}: guests '{g}' have no culture in this world"); continue; }
                        if (file.Quarters.Any(q => q.Culture == cul && q.Province == p)) continue;
                        if (tagOf[p] is { } host && byTag[host].Culture == cul) continue; // their own town here (Caffa is Genoa's)
                        file.Quarters.Add(new KnownQuarterDef { Culture = cul, Province = p, Place = (string?)rec["place"] ?? "", Source = name + $" ({folder})" });
                        gzQuarters++;
                    }
                    break;
                }
                case "contact":
                {
                    // An embassy: each party's court has a report of each other's seat, in letters.
                    var ps = (rec["parties"] as JsonArray)?.Select(x => (string?)x).Where(x => x != null).Select(x => x!).ToList() ?? new();
                    foreach (var a in ps)
                        foreach (var b in ps)
                        {
                            if (a == b) continue;
                            var (h, forTag) = Court(a);
                            int seat = Seat(b);
                            if (h == null || seat < 0) { Report($"contact {id}: {a} → {b} not in this world"); continue; }
                            file.Horizons.Add(new KnownHorizonDef
                            {
                                Holder = h, For = forTag, Province = seat, Unit = b, Grade = "report", AgeMonths = AgeOf(rec), Written = true,
                                Source = name + $" ({folder})",
                            });
                            gzContacts++;
                        }
                    break;
                }
                case "traveller":
                {
                    // A traveller in a court's service: that court has a report of his home (what he carries back home
                    // is a packet, persons' and KW1's).
                    if ((string?)rec["serves"] is not { } serves || (string?)rec["from"] is not { } from) break;
                    var (h, forTag) = Court(serves);
                    int seat = Seat(from);
                    if (h == null || seat < 0) { Report($"traveller {id}: not in this world"); break; }
                    file.Horizons.Add(new KnownHorizonDef
                    {
                        Holder = h, For = forTag, Province = seat, Unit = from, Grade = "report", AgeMonths = AgeOf(rec),
                        Source = $"{(string?)rec["person"] ?? name} ({name}, {folder})",
                    });
                    gzTravellers++;
                    break;
                }
            }
        }
        Report($"gazetteer records: {gzQuarters} quarters, {gzContacts} embassy entries, {gzTravellers} travellers' entries");

        // ------------------------------------------------------------ the horizons file
        if (hzNode is JsonObject hz)
        {
            var seats = new Dictionary<string, string>();
            if (hz["holders"] is JsonObject hs)
                foreach (var (tag, h) in hs)
                    if ((string?)h?["seat"] is { } seat) seats[tag] = seat;
            int startYear = Sim.Date.Parse(data.Scenario.StartDate).Year;

            (string? Holder, string? For) Holder(string h, string what)
            {
                string? seat = seats.GetValueOrDefault(h);
                bool community = h.StartsWith("community:", StringComparison.Ordinal);
                if (community && HasCulture(h["community:".Length..])) return (h, null);
                if (!community && TagHere(h)) return (h, null);
                seat ??= community ? null : gz.Polities.FirstOrDefault(x => x.Tag == h)?.Capital;
                if (seat == null) return (null, null);
                int p = PlaceProvince(seat);
                if (p < 0 && TryLatLon(seat, out double la, out double lo)) p = ProvinceAt(lo, la, q => passable[q]);
                return p >= 0 && tagOf[p] is { } t ? (t, h) : (null, null);
            }
            int Unit(JsonObject e, string what)
            {
                if ((string?)e["place"] is { } place)
                {
                    int p = PlaceProvince(place);
                    if (p >= 0) return p;
                }
                if ((string?)e["region"] is { } region && byRegion.TryGetValue(region, out var ps)) return ps[0];
                if (e["lat"] is JsonValue la && e["lon"] is JsonValue lo)
                {
                    bool sea = (bool?)e["sea"] ?? false;
                    return ProvinceAt((double)lo, (double)la, q => sea ? map.Provinces[q].Sea : passable[q]);
                }
                return -1;
            }
            string UnitName(JsonObject e) => (string?)e["place"] ?? (string?)e["region"] ?? (string?)e["name"] ?? $"{e["lat"]}, {e["lon"]}";

            int placed = 0, skipped = 0;
            foreach (var e in (hz["entries"] as JsonArray)?.OfType<JsonObject>() ?? Enumerable.Empty<JsonObject>())
            {
                string holder = (string?)e["holder"] ?? "";
                var (h, forTag) = Holder(holder, UnitName(e));
                int p = Unit(e, UnitName(e));
                if (h == null || p < 0)
                {
                    Report($"horizon {holder} → {UnitName(e)}: " + (h == null ? "holder not in this world" : "place not on this map"));
                    skipped++;
                    continue;
                }
                file.Horizons.Add(new KnownHorizonDef
                {
                    Holder = h, For = forTag, Province = p, Unit = UnitName(e), Grade = (string?)e["grade"] ?? "report",
                    AgeMonths = Math.Max(0, (startYear - ((int?)e["as_of_year"] ?? startYear - 1)) * 12 - 6),
                    Written = (bool?)e["written"] ?? false, Uncertain = (bool?)e["uncertain"] ?? false,
                    Source = (string?)e["source"] ?? "", Mark = (string?)e["mark"] ?? "",
                });
                placed++;
            }
            foreach (var q in (hz["quarters"] as JsonArray)?.OfType<JsonObject>() ?? Enumerable.Empty<JsonObject>())
            {
                string cul = (string?)q["culture"] ?? "";
                int p = Unit(q, UnitName(q));
                if (!HasCulture(cul) || p < 0) { Report($"quarter of {cul} at {UnitName(q)}: " + (p < 0 ? "place not on this map" : "culture not in this world")); continue; }
                if (file.Quarters.Any(x => x.Culture == cul && x.Province == p)) continue; // a gazetteer record has it
                file.Quarters.Add(new KnownQuarterDef { Culture = cul, Province = p, Place = UnitName(q), Source = (string?)q["source"] ?? "", Mark = (string?)q["mark"] ?? "" });
            }
            foreach (var c in (hz["checks"] as JsonArray)?.OfType<JsonObject>() ?? Enumerable.Empty<JsonObject>())
            {
                string holder = (string?)c["holder"] ?? "";
                var (h, forTag) = Holder(holder, UnitName(c));
                int p = Unit(c, UnitName(c));
                file.Checks.Add(new KnownCheckDef
                {
                    Holder = h ?? holder, For = h == null ? "missing" : forTag, Label = (string?)c["label"] ?? holder, Province = p, Unit = UnitName(c),
                    Grade = (string?)c["grade"] ?? "report", Source = (string?)c["source"] ?? "",
                });
            }
            Report($"horizons: {placed} entries placed, {skipped} not in this world; {file.Quarters.Count} quarters; {file.Checks.Count} checks");
        }
        else Report($"horizons: no {HorizonsFile} in {settings.Src}");
        return file;
    }

    static bool TryLatLon(string s, out double lat, out double lon)
    {
        lat = lon = 0;
        var parts = s.Split(',');
        return parts.Length == 2 && double.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out lat) &&
               double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out lon);
    }

    /// <summary>The cheapest way between two provinces over passable land and the sea (sea a fifth the cost a km).</summary>
    static List<int>? Path(MapData map, bool[] passable, int from, int to)
    {
        int n = map.Count;
        var dist = new Dictionary<int, double> { [from] = 0 };
        var prev = new Dictionary<int, int>();
        var pq = new PriorityQueue<int, double>();
        pq.Enqueue(from, 0);
        var extra = new Dictionary<int, List<int>>();
        foreach (var s in map.Straits)
        {
            (extra.TryGetValue(s.From, out var a) ? a : extra[s.From] = new List<int>()).Add(s.To);
            (extra.TryGetValue(s.To, out var b) ? b : extra[s.To] = new List<int>()).Add(s.From);
        }
        while (pq.TryDequeue(out int p, out double d))
        {
            if (p == to) break;
            if (d > dist[p]) continue;
            IEnumerable<int> nb = map.Provinces[p].Neighbors;
            if (extra.TryGetValue(p, out var ex)) nb = nb.Concat(ex);
            foreach (int q in nb)
            {
                if (q < 0 || q >= n || (!map.Provinces[q].Sea && !passable[q] && q != to)) continue;
                double w = map.GreatCircleKm(p, q) * (map.Provinces[q].Sea && map.Provinces[p].Sea ? SeaCost : map.Provinces[q].Sea || map.Provinces[p].Sea ? (1 + SeaCost) / 2 : 1);
                double nd = d + Math.Max(1, w);
                if (dist.TryGetValue(q, out double od) && od <= nd) continue;
                dist[q] = nd; prev[q] = p;
                pq.Enqueue(q, nd);
            }
        }
        if (!dist.ContainsKey(to)) return null;
        var path = new List<int> { to };
        while (path[^1] != from) path.Add(prev[path[^1]]);
        path.Reverse();
        return path;
    }
}
