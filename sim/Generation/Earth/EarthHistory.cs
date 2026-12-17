using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Sim.Data;
using Sim.Map;

namespace Sim.Generation.Earth;

public sealed class EarthHistoryResult
{
    public readonly Dictionary<string, byte[]> Files = new();
    public string Summary = "";
    public readonly List<string> Report = new();
}

/// <summary>
/// Assembles the earth world's 1337 history from the gazetteer in src/ onto the generated map: each province takes
/// owner, culture, religion, region and lordship from the place inside it, else from the nearest place on the same
/// landmass within reach; populations follow the map's density model, scaled to the gazetteer's regional totals,
/// with towns added where they stand; countries, rulers and houses are written in the formats the game reads.
/// Land no place reaches goes to placeholder realms (tags Q..), so the world runs with any amount of gazetteer.
/// </summary>
public static class EarthHistory
{
    public const string Unassigned = "unassigned";
    static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    /// <summary>Farthest a place decides a province (km): settled land, and sparse land (density under 2 per km²).</summary>
    const double ReachKm = 160, SparseReachKm = 350;
    /// <summary>Placeholder realms aim at this many provinces.</summary>
    const int PlaceholderSize = 30;
    /// <summary>Generated terrain overlay that scales capacities to the world's population (common/terrain).</summary>
    public const string CapacityFile = "common/terrain/90_earth_capacity.json";
    public const string DiseaseFile = "common/diseases/90_earth_capacity.json";

    public static EarthHistoryResult Assemble(IDataSource src, Gazetteer gz, string startDate, Action<string> log, JsonObject? diseasePatch = null,
                                              EarthPlaceholders? placeholders = null, bool undefinedOwnersUnassigned = false,
                                              int placeholderRealmSize = PlaceholderSize)
    {
        var res = new EarthHistoryResult();
        var rep = res.Report;
        var errors = new List<string>();
        var map = MapLoader.Load(src, errors);
        if (errors.Count > 0) throw new DataException(errors);
        var infos = EarthMapGenerator.ReadInfos(src.ReadText("map/earth_provinces.json"));
        using var projDoc = JsonDocument.Parse(src.ReadText("map/projection.json"), Json.Doc);
        var grid = EarthGrid.FromJson(projDoc.RootElement);
        var terrain = ReadTerrain(src);
        int n = map.Count;
        if (infos.Count != n) throw new DataException(new List<string> { $"map/earth_provinces.json has {infos.Count} provinces, the map {n}: rebuild the map" });

        var passable = new bool[n];
        for (int p = 0; p < n; p++)
        {
            var pd = map.Provinces[p];
            passable[p] = !pd.Sea && !infos[p].Waste && !(terrain.TryGetValue(pd.Terrain, out var t) && t.Impassable);
        }
        var landNb = new List<int>[n];
        for (int p = 0; p < n; p++) landNb[p] = map.Provinces[p].Neighbors.Where(q => passable[q]).ToList();
        foreach (var s in map.Straits)
            if (passable[s.From] && passable[s.To]) { landNb[s.From].Add(s.To); landNb[s.To].Add(s.From); }

        // ------------------------------------------------------------ places onto provinces
        var placeProv = new int[gz.Places.Count];
        var inProv = new List<int>[n];
        for (int p = 0; p < n; p++) inProv[p] = new List<int>();
        int offMap = 0;
        // Enclaves (map/enclaves.json): the carved province belongs to its town alone; other places inside it count
        // for the province it was carved from.
        var enclaves = src.Exists(EarthEnclave.FilePath)
            ? JsonSerializer.Deserialize<List<EarthEnclave>>(src.ReadText(EarthEnclave.FilePath), Json.Data) ?? new() : new List<EarthEnclave>();
        var enclaveOf = enclaves.Where(e => e.Province < n && e.Parent < n).ToDictionary(e => e.Province);
        int enclavesPlaced = 0;
        for (int k = 0; k < gz.Places.Count; k++)
        {
            var pl = gz.Places[k];
            placeProv[k] = ProvinceAt(map, grid, pl.Lon, pl.Lat, passable);
            var own = enclaves.FirstOrDefault(e => e.Name == pl.Name && e.Owner == pl.Owner && e.Lat == pl.Lat && e.Lon == pl.Lon);
            if (own != null && own.Province < n) { placeProv[k] = own.Province; enclavesPlaced++; }
            else if (placeProv[k] >= 0 && enclaveOf.TryGetValue(placeProv[k], out var e)) placeProv[k] = e.Parent;
            if (placeProv[k] < 0) { offMap++; continue; }
            inProv[placeProv[k]].Add(k);
        }
        if (enclaves.Count > 0) rep.Add($"{enclavesPlaced} of {enclaves.Count} enclave towns hold their own province (map/enclaves.json)");
        if (offMap > 0) rep.Add($"{offMap} places fall outside the map or on no passable land: " +
            string.Join(", ", gz.Places.Where((_, k) => placeProv[k] < 0).Take(25).Select(x => $"{x.Name} (src/{x.Region})")) + (offMap > 25 ? ", ..." : ""));

        // Places are samples of owner, region, lordship, culture and religion: a province takes, field by field, the
        // value with most place weight inside it (a city outweighs a town, a town a castle, a castle a rural anchor;
        // bigger towns weigh more). A province without a place takes the values of the nearest province with one,
        // measured overland between province centres (no sea crossings, no wastelands), within reach.
        var decider = new int[n];  // representative place: the heaviest of the winning owner's places
        var how = new byte[n];     // 0 none, 1 places inside, 2 nearest province with places
        var srcProv = new int[n];
        Array.Fill(decider, -1);
        Array.Fill(srcProv, -1);
        var fOwner = new string?[n]; var fRegion = new string?[n]; var fLord = new string?[n]; var fCul = new string?[n]; var fRel = new string?[n];
        string? Vote(List<int> places, Func<GzPlace, string?> field)
        {
            var w = new Dictionary<string, double>();
            foreach (int k in places)
            {
                var v = field(gz.Places[k]);
                if (!string.IsNullOrEmpty(v)) w[v] = w.GetValueOrDefault(v) + PlaceWeight(gz.Places[k]);
            }
            return w.Count == 0 ? null : w.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).First().Key;
        }
        var dist = new double[n];
        Array.Fill(dist, double.MaxValue);
        var pq = new PriorityQueue<int, double>();
        for (int p = 0; p < n; p++)
        {
            if (!passable[p] || inProv[p].Count == 0) continue;
            var pls = inProv[p];
            fOwner[p] = Vote(pls, x => x.Owner);
            fRegion[p] = Vote(pls, x => x.RegionId);
            // Places the gazetteer marks as the crown's (a royal town or castle) vote for the crown, so a lordship takes a
            // province only where its places outweigh them; other places without a lordship do not vote.
            fLord[p] = Vote(pls.Where(k => gz.Places[k].Owner == fOwner[p]).ToList(), x => x.Lordship ?? (RoyalPlace(x) ? CrownVote : null));
            if (fLord[p] == CrownVote) fLord[p] = null;
            fCul[p] = Vote(pls, x => x.Culture);
            fRel[p] = Vote(pls, x => x.Religion);
            decider[p] = pls.Where(k => gz.Places[k].Owner == fOwner[p]).DefaultIfEmpty(pls[0])
                .OrderByDescending(k => PlaceWeight(gz.Places[k])).ThenBy(k => k).First();
            how[p] = 1; srcProv[p] = p;
            dist[p] = 0;
            pq.Enqueue(p, 0);
        }
        var overland = new List<int>[n];
        for (int p = 0; p < n; p++) overland[p] = map.Provinces[p].Neighbors.Where(q => passable[q]).ToList();
        while (pq.TryDequeue(out int p, out double d))
        {
            if (d > dist[p]) continue;
            foreach (int q in overland[p])
            {
                double nd = d + EarthGrid.GreatCircleKm(infos[p].Lon, infos[p].Lat, infos[q].Lon, infos[q].Lat);
                double reach = infos[q].Density < 2 ? SparseReachKm : ReachKm;
                if (nd >= dist[q] || nd > reach || how[q] == 1) continue;
                dist[q] = nd; srcProv[q] = srcProv[p]; how[q] = 2;
                pq.Enqueue(q, nd);
            }
        }
        for (int p = 0; p < n; p++)
            if (how[p] == 2)
            {
                int s0 = srcProv[p];
                decider[p] = decider[s0]; fOwner[p] = fOwner[s0]; fRegion[p] = fRegion[s0]; fLord[p] = fLord[s0]; fCul[p] = fCul[s0]; fRel[p] = fRel[s0];
            }

        // ------------------------------------------------------------ placeholder areas (regions without a gazetteer)
        // Land no gazetteer place reaches takes the nearest anchor of an area whose gazetteer has not landed: its
        // population region, culture and religion; it stays without an owner and becomes tribal placeholder realms.
        var areas = placeholders?.Active(gz) ?? new List<EarthPlaceholders.Area>();
        var areaOf = new int[n];
        Array.Fill(areaOf, -1);
        if (areas.Count > 0)
        {
            var anchors = areas.SelectMany((a, k) => a.Anchors.Where(x => x.Length >= 2).Select(x => (K: k, Lon: x[0], Lat: x[1]))).ToList();
            for (int p = 0; p < n; p++)
            {
                if (!passable[p] || decider[p] >= 0) continue;
                double best = double.MaxValue; int bk = -1;
                foreach (var (k, lon, lat) in anchors)
                {
                    double dd = EarthGrid.GreatCircleKm(infos[p].Lon, infos[p].Lat, lon, lat);
                    if (dd < best && dd <= areas[k].ReachKm) { best = dd; bk = k; }
                }
                if (bk < 0) continue;
                areaOf[p] = bk; how[p] = 3;
                fRegion[p] = areas[bk].RegionId; fCul[p] = areas[bk].Culture; fRel[p] = areas[bk].Religion;
            }
        }

        // ------------------------------------------------------------ polities
        var polities = new Dictionary<string, GzPolity>();
        foreach (var pol in gz.Polities) polities[pol.Tag] = pol;
        var owner = new string?[n];
        var undefinedOwner = new SortedDictionary<string, int>(StringComparer.Ordinal);
        for (int p = 0; p < n; p++)
        {
            if (decider[p] < 0) continue;
            var tag = fOwner[p];
            if (string.IsNullOrEmpty(tag)) continue;
            if (undefinedOwnersUnassigned && !polities.ContainsKey(tag))
            {
                // A tag no landed gazetteer defines (YUA before the china region lands): the land stays unassigned.
                undefinedOwner[tag] = undefinedOwner.GetValueOrDefault(tag) + 1;
                continue;
            }
            owner[p] = tag;
            if (!polities.ContainsKey(tag))
            {
                string name = Gazetteer.FixedTags.TryGetValue(tag, out var f) ? f.Name : tag;
                polities[tag] = new GzPolity { Tag = tag, Name = name, Region = gz.Places[decider[p]].Region };
                rep.Add($"places name owner {tag}, which no polity defines yet: a stub '{name}' holds them" +
                        (Gazetteer.FixedTags.TryGetValue(tag, out var ff) ? $" (src/{ff.Region} defines it)" : ""));
            }
        }

        foreach (var (tag, cnt) in undefinedOwner)
            rep.Add($"places name owner {tag}, which no landed gazetteer defines" +
                    (Gazetteer.FixedTags.TryGetValue(tag, out var fx) ? $" (src/{fx.Region} will)" : "") + $": {cnt} provinces left unassigned (placeholder realms)");

        // ------------------------------------------------------------ every polity gets a province if it can
        // A small polity outvoted everywhere takes its capital's province (else the province of its heaviest place)
        // when that province's owner keeps others; failing that it is folded into its overlord, or listed.
        {
            var count = new Dictionary<string, int>();
            for (int p = 0; p < n; p++) if (owner[p] != null) count[owner[p]!] = count.GetValueOrDefault(owner[p]!) + 1;
            var rescued = new HashSet<int>();
            foreach (var pol in gz.Polities.OrderBy(x => x.Tag, StringComparer.Ordinal))
            {
                if (count.GetValueOrDefault(pol.Tag) > 0) continue;
                var cands = Enumerable.Range(0, gz.Places.Count)
                    .Where(k => placeProv[k] >= 0 && (gz.Places[k].Owner == pol.Tag ||
                                (pol.Capital != null && string.Equals(gz.Places[k].Name, pol.Capital, StringComparison.OrdinalIgnoreCase))))
                    .OrderByDescending(k => pol.Capital != null && string.Equals(gz.Places[k].Name, pol.Capital, StringComparison.OrdinalIgnoreCase))
                    .ThenByDescending(k => PlaceWeight(gz.Places[k])).ThenBy(k => k)
                    .Select(k => placeProv[k]).Distinct().ToList();
                int got = -1;
                foreach (int q in cands)
                {
                    if (rescued.Contains(q) || (owner[q] != null && count.GetValueOrDefault(owner[q]!) <= 1)) continue;
                    if (owner[q] != null) count[owner[q]!]--;
                    owner[q] = pol.Tag; count[pol.Tag] = 1; rescued.Add(q); got = q;
                    var pk = inProv[q].Where(k => gz.Places[k].Owner == pol.Tag).OrderByDescending(k => PlaceWeight(gz.Places[k])).FirstOrDefault(-1);
                    if (pk >= 0) { decider[q] = pk; fLord[q] = gz.Places[pk].Lordship; }
                    break;
                }
                if (got >= 0) rep.Add($"{pol.Tag} ({pol.Name}) was outvoted everywhere: given province {got} ({map.Provinces[got].Name})");
                else if (!string.IsNullOrEmpty(pol.Overlord) && count.GetValueOrDefault(pol.Overlord) > 0)
                    rep.Add($"{pol.Tag} ({pol.Name}) has no province: folded into its overlord {pol.Overlord}");
                else if (cands.Count > 0)
                    rep.Add($"{pol.Tag} ({pol.Name}) has no province: its places lie in {string.Join(", ", cands.Select(q => $"{q} {map.Provinces[q].Name} ({owner[q] ?? "unowned"})"))}, " +
                            "whose owners hold nothing else; left with them");
                else rep.Add($"{pol.Tag} ({pol.Name}) has no province: its places are off the map or on wasteland");
            }
        }

        // ------------------------------------------------------------ placeholders for land no place reaches
        var usedTags = new HashSet<string>(polities.Keys);
        var placeholder = new Dictionary<string, (string Name, int Capital)>();
        // Placeholder realms do not cross from one placeholder area, or one named people, to another.
        var groupKey = new string[n];
        for (int p = 0; p < n; p++)
            groupKey[p] = areaOf[p] >= 0 ? "area:" + areas[areaOf[p]].Id
                : decider[p] >= 0 && !string.IsNullOrEmpty(gz.Places[decider[p]].People) ? "people:" + gz.Places[decider[p]].People : "";
        {
            var realm = new int[n];
            Array.Fill(realm, -1);
            int nextRealm = 0;
            var seen = new bool[n];
            var smallComps = new List<List<int>>();
            for (int s = 0; s < n; s++)
            {
                if (!passable[s] || owner[s] != null || seen[s]) continue;
                // One component of unowned land (ids follow a Hilbert curve, so id order walks it compactly).
                var compList = new List<int>();
                var stack = new Stack<int>();
                stack.Push(s); seen[s] = true;
                while (stack.Count > 0)
                {
                    int p = stack.Pop();
                    compList.Add(p);
                    foreach (int q in landNb[p])
                        if (!seen[q] && owner[q] == null && groupKey[q] == groupKey[s]) { seen[q] = true; stack.Push(q); }
                }
                compList.Sort();
                // Placeholder areas' land in realms of placeholder_realm_provinces each (world.json; 0: left without
                // an owner, to measure what the placeholder realms cost); other unowned land in realms of 30.
                int size = groupKey[s].StartsWith("area:", StringComparison.Ordinal) ? placeholderRealmSize : PlaceholderSize;
                if (size <= 0) continue;
                // Scraps (oases, a coastal strip, an island) cut off by wasteland or sea join a neighbour, below.
                if (compList.Count < size / 4) { smallComps.Add(compList); continue; }
                int k = Math.Max(1, (int)Math.Round(compList.Count / (double)size));
                var queue = new Queue<int>();
                for (int j = 0; j < k; j++)
                {
                    int seed = compList[(int)((j + 0.5) * compList.Count / k)];
                    realm[seed] = nextRealm + j;
                    queue.Enqueue(seed);
                }
                nextRealm += k;
                while (queue.Count > 0)
                {
                    int p = queue.Dequeue();
                    foreach (int q in landNb[p])
                        if (owner[q] == null && realm[q] < 0 && groupKey[q] == groupKey[p]) { realm[q] = realm[p]; queue.Enqueue(q); }
                }
            }
            // Each scrap goes to whoever holds the nearest province within reach (a gazetteer realm or a placeholder),
            // else becomes a small placeholder realm of its own.
            foreach (var compList in smallComps)
            {
                double best = 400; int bestP = -1;
                foreach (int p in compList)
                    for (int q = 0; q < n; q++)
                    {
                        if (!passable[q] || (owner[q] == null && realm[q] < 0) || (owner[q] == null && groupKey[q] != groupKey[p])) continue;
                        double dd = EarthGrid.GreatCircleKm(infos[p].Lon, infos[p].Lat, infos[q].Lon, infos[q].Lat);
                        if (dd < best) { best = dd; bestP = q; }
                    }
                foreach (int p in compList)
                {
                    if (bestP < 0) realm[p] = nextRealm;
                    else if (owner[bestP] != null) owner[p] = owner[bestP];
                    else realm[p] = realm[bestP];
                }
                if (bestP < 0) nextRealm++;
            }
            var tagOf = new string[nextRealm];
            for (int r = 0; r < nextRealm; r++) tagOf[r] = PlaceholderTag(r, usedTags);
            var members = new List<int>[nextRealm];
            for (int r = 0; r < nextRealm; r++) members[r] = new List<int>();
            for (int p = 0; p < n; p++) if (realm[p] >= 0) { owner[p] = tagOf[realm[p]]; members[realm[p]].Add(p); }
            for (int r = 0; r < nextRealm; r++)
            {
                int cap = members[r].OrderByDescending(p => infos[p].Density * infos[p].AreaKm2).ThenBy(p => p).First();
                string key = groupKey[cap];
                string nm = key.StartsWith("area:", StringComparison.Ordinal) ? $"{areas[areaOf[cap]].Name} (placeholder): {map.Provinces[cap].Name}"
                          : key.StartsWith("people:", StringComparison.Ordinal) ? $"The {key[7..]} of {map.Provinces[cap].Name}"
                          : $"Lands of {map.Provinces[cap].Name}";
                placeholder[tagOf[r]] = (nm, cap);
            }
        }

        // ------------------------------------------------------------ populations (thousands)
        var pop = new double[n];
        var urban = new double[n];
        for (int p = 0; p < n; p++) if (passable[p]) pop[p] = Math.Max(0.2, infos[p].Density * infos[p].AreaKm2 / 1000);
        // Towns where they stand (the place's own province, or the province it decided if it fell between).
        for (int k = 0; k < gz.Places.Count; k++)
        {
            int q = placeProv[k];
            if (q >= 0 && gz.Places[k].Pop > 0) urban[q] += gz.Places[k].Pop;
        }
        var regionOf = new string?[n];
        for (int p = 0; p < n; p++) regionOf[p] = fRegion[p];
        var regionStats = new List<string>();
        var popRegions = new List<GzRegion>(gz.PopRegions);
        foreach (var a in areas)
            popRegions.Add(new GzRegion { Id = a.RegionId, Name = a.Name + " (placeholder)", PopulationK = a.PopulationK, UrbanShare = a.UrbanShare, Source = a.Source, Region = "placeholder" });
        foreach (var r in popRegions)
        {
            var provs = Enumerable.Range(0, n).Where(p => passable[p] && regionOf[p] == r.Id).ToList();
            if (provs.Count == 0) { rep.Add($"region {r.Id} ({r.Name}, {r.PopulationK:F0}k) has no province: no place names it, or its places are off the map"); continue; }
            if (r.PopulationK <= 0) continue;
            double towns = provs.Sum(p => urban[p]);
            double rural = Math.Max(r.PopulationK * 0.3, r.PopulationK - towns);
            double model = provs.Sum(p => pop[p]);
            foreach (int p in provs) pop[p] *= rural / model;
            // The places listed are not every town: grow the listed towns to the region's urban share.
            if (r.UrbanShare > 0 && towns > 0 && r.UrbanShare * r.PopulationK > towns)
            {
                double k = Math.Min(3, r.UrbanShare * r.PopulationK / towns);
                foreach (int p in provs)
                    if (urban[p] > 0)
                    {
                        double add = Math.Min(urban[p] * (k - 1), Math.Max(0, 0.6 * (pop[p] + urban[p]) - urban[p]));
                        urban[p] += add; pop[p] = Math.Max(0.2, pop[p] - add);
                    }
            }
            regionStats.Add($"{r.Id}: {r.PopulationK:F0}k over {provs.Count} provinces (model said {model + towns:F0}k)");
        }
        for (int p = 0; p < n; p++) pop[p] += urban[p];

        // ------------------------------------------------------------ cultures and religions
        var cultures = new Dictionary<string, GzNamed>(gz.Cultures);
        var religions = new Dictionary<string, GzNamed>(gz.Religions);
        foreach (var c in placeholders?.Cultures ?? new()) cultures.TryAdd(c.Id, c);
        foreach (var r in placeholders?.Religions ?? new()) religions.TryAdd(r.Id, r);
        string Cul(string? id, string? fallback)
        {
            id = string.IsNullOrWhiteSpace(id) ? fallback : id.Trim();
            if (string.IsNullOrWhiteSpace(id)) id = Unassigned;
            if (!cultures.ContainsKey(id))
            {
                cultures[id] = new GzNamed { Id = id, Name = id == Unassigned ? "Unrecorded" : GameData.Humanize(id) };
                if (id != Unassigned) rep.Add($"culture '{id}' is used but no cultures.json defines it");
            }
            return id;
        }
        string Rel(string? id, string? fallback)
        {
            id = string.IsNullOrWhiteSpace(id) ? fallback : id.Trim();
            if (string.IsNullOrWhiteSpace(id)) id = Unassigned;
            if (!religions.ContainsKey(id))
            {
                religions[id] = new GzNamed { Id = id, Name = id == Unassigned ? "Unrecorded faith" : GameData.Humanize(id) };
                if (id != Unassigned) rep.Add($"religion '{id}' is used but no religions.json defines it");
            }
            return id;
        }

        // ------------------------------------------------------------ provinces' pops
        var scenario = new ScenarioDef { StartDate = startDate };
        for (int p = 0; p < n; p++)
        {
            if (!passable[p]) continue;
            GzPlace? pl = decider[p] >= 0 ? gz.Places[decider[p]] : null;
            polities.TryGetValue(owner[p] ?? "", out var pol);
            string cul = Cul(fCul[p], pol?.PrimaryCulture), rel = Rel(fRel[p], pol?.Religion);
            var groups = new List<(string C, string R, double Share)>();
            double rest = 1;
            foreach (var m in pl?.Minorities ?? new List<GzMinority>())
            {
                double sh = Math.Clamp(m.Share, 0, rest);
                if (sh <= 0) continue;
                groups.Add((Cul(m.Culture, cul), Rel(m.Religion, rel), sh));
                rest -= sh;
            }
            groups.Insert(0, (cul, rel, rest));
            double total = pop[p];
            double burgherShare = Math.Clamp(Math.Max(0.03, urban[p] / Math.Max(1e-9, total)), 0, 0.6);
            var ps = new ProvinceSetup { Id = p };
            for (int gi = 0; gi < groups.Count; gi++)
            {
                var (c, r, sh) = groups[gi];
                double g = total * sh;
                if (g < 0.001) continue;
                void Add(string cls, double size) { if (size >= 0.001) ps.Pops.Add(new PopSetup { Class = cls, Culture = c, Religion = r, Size = Math.Round(size, 3) }); }
                if (gi > 0)
                {
                    // A minority is one group, as in the fictional world: townsfolk where the province is a town, else
                    // country people (every group costs the economy and population ticks time).
                    Add(burgherShare >= 0.15 ? "burghers" : "peasants", g);
                    continue;
                }
                Add("nobles", g * 0.012);
                Add("clergy", g * 0.015);
                Add("burghers", g * burgherShare);
                Add("peasants", g * (1 - 0.027 - burgherShare));
            }
            scenario.Provinces.Add(ps);
        }

        // ------------------------------------------------------------ countries
        var byOwner = new Dictionary<string, List<int>>();
        for (int p = 0; p < n; p++)
            if (owner[p] != null) { if (!byOwner.TryGetValue(owner[p]!, out var l)) byOwner[owner[p]!] = l = new List<int>(); l.Add(p); }
        var chars = new CharacterScenario();
        foreach (var (tag, provs) in byOwner.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            double popK = provs.Sum(p => pop[p]);
            polities.TryGetValue(tag, out var pol);
            bool ph = placeholder.TryGetValue(tag, out var phInfo);
            int capital = -1;
            if (pol?.Capital != null)
            {
                for (int k = 0; k < gz.Places.Count && capital < 0; k++)
                    if (string.Equals(gz.Places[k].Name, pol.Capital, StringComparison.OrdinalIgnoreCase) && placeProv[k] >= 0 && owner[placeProv[k]] == tag)
                        capital = placeProv[k];
                if (capital < 0) rep.Add($"{tag} ({pol.Name}): capital '{pol.Capital}' is not a place inside its provinces; using its most populous province");
            }
            if (capital < 0) capital = ph ? phInfo.Capital : provs.OrderByDescending(p => pop[p]).ThenBy(p => p).First();
            var capPd = map.Provinces[capital];
            var capPlace = decider[capital] >= 0 ? gz.Places[decider[capital]] : null;
            string cul = Cul(pol?.PrimaryCulture, capPlace?.Culture), rel = Rel(pol?.Religion, capPlace?.Religion);
            string type = pol?.RealmType ?? "";
            var c = new CountrySetup
            {
                Tag = tag,
                Name = ph ? phInfo.Name : pol?.Name ?? tag,
                Color = pol?.Color is { Length: 7 } col && col[0] == '#' ? col : TagColor(tag, ph),
                Capital = capital,
                Culture = cul,
                Religion = rel,
                Treasury = Math.Round(20 + 3 * Math.Sqrt(popK)),
                Aggressiveness = type switch { "horde" => 1.4, "tribal" => 1.2, "theocracy" or "republic" => 0.7, _ => 1.0 },
                Builder = type is "republic" ? 1.3 : 1.0,
                Provinces = provs,
            };
            c.Armies.Add(new ArmySetup { Location = capital, Regiments = Math.Max(1, (int)Math.Round(2 * Math.Sqrt(popK / 100))) });
            scenario.Countries.Add(c);
            if (pol?.Ruler != null) AddRuler(chars, tag, pol, cul, rel, startDate, rep);
        }

        // ------------------------------------------------------------ files
        res.Files["history/setup.json"] = JsonSerializer.SerializeToUtf8Bytes(scenario, Json.DataWrite);
        if (chars.Characters.Count > 0) res.Files["history/characters.json"] = JsonSerializer.SerializeToUtf8Bytes(chars, Json.DataWrite);
        res.Files["common/cultures/00_cultures.json"] = NamedFile(cultures, "Cultures of the earth world, from the gazetteer (src/*/cultures.json), with given and house names " +
            "gathered from the gazetteer's people and places; generated by earthgen history.", CultureNameLists(gz, cultures));
        res.Files["common/religions/00_religions.json"] = NamedFile(religions, "Religions of the earth world, from the gazetteer (src/*/religions.json); generated by earthgen history.");
        var lordshipHeads = gz.Lordships.Where(l => l.Realm != null).Select(l => (Id: l.Id, Realm: l.Realm!, Head: HeadRules(gz, l))).ToList();
        res.Files["history/lordships.json"] = Lordships(gz, n, fLord, placeProv, owner, rep, new HashSet<string>(scenario.Countries.Select(c => c.Tag)));
        res.Files[HistorySetupData.RealmsPath] = JsonSerializer.SerializeToUtf8Bytes(
            RealmStarts(gz, scenario, n, fLord, owner, inProv, rep), Json.DataWrite);
        res.Files[HistorySetupData.DiplomacyPath] = JsonSerializer.SerializeToUtf8Bytes(
            StartDiplomacy(gz, new HashSet<string>(scenario.Countries.Select(c => c.Tag)), lordshipHeads, startDate, rep), Json.DataWrite);
        res.Files["history/polities.json"] = PolitiesFile(gz, byOwner, pop);
        var capFile = CapacityOverlay(src, map, passable, pop, out double factor);
        if (capFile != null) res.Files[CapacityFile] = capFile;
        // Epidemics measure how settled a province is against its terrain's capacity: scale their reference with it,
        // or every province would look like the densest of the fictional world to them.
        var disFile = DiseaseOverlay(src, factor, diseasePatch);
        if (disFile != null) res.Files[DiseaseFile] = disFile;

        // ------------------------------------------------------------ report
        int land = Enumerable.Range(0, n).Count(p => passable[p]);
        int inside = how.Count(h => h == 1), nearest = how.Count(h => h == 2), ph2 = placeholder.Count;
        int phProv = Enumerable.Range(0, n).Count(p => owner[p] != null && placeholder.ContainsKey(owner[p]!));
        double totalK = pop.Sum();
        var head = new List<string>
        {
            $"Earth history assembled for {startDate} from {gz.Regions.Count} gazetteer regions ({string.Join(", ", gz.Regions)}): " +
            $"{gz.Polities.Count} polities, {gz.Places.Count} places, {gz.Lordships.Count} lordships, {gz.PopRegions.Count} population regions, " +
            $"{gz.Cultures.Count} cultures, {gz.Religions.Count} religions.",
            $"{land} passable land provinces: {inside} hold a place, {nearest} take the nearest place, {phProv} are in {ph2} placeholder realms.",
            $"{Enumerable.Range(0, n).Count(p => how[p] == 1 && inProv[p].Any(k => gz.Places[k].Owner != null && gz.Places[k].Owner != owner[p]))} provinces hold places of more than one owner (listed below).",
            $"{scenario.Countries.Count} countries ({scenario.Countries.Count - ph2} from the gazetteer), {chars.Characters.Count} characters in {chars.Houses.Count} houses.",
            $"Population {totalK / 1000:F1} million; terrain capacities and land jobs scaled ×{factor:F2} so the provinces holding 85% of it start within capacity ({CapacityFile}).",
        };
        var lines = new List<string>(head);
        if (gz.Issues.Count > 0) { lines.Add(""); lines.Add("Gazetteer issues:"); lines.AddRange(gz.Issues.Select(x => "  " + x)); }
        if (gz.Renames.Count > 0) { lines.Add(""); lines.Add("Tag renames:"); lines.AddRange(gz.Renames.Select(x => "  " + x)); }
        if (rep.Count > 0) { lines.Add(""); lines.Add("Gaps:"); lines.AddRange(rep.Distinct().Select(x => "  " + x)); }
        if (gz.Duplicates.Count > 0) { lines.Add(""); lines.Add("Duplicates dropped:"); lines.AddRange(gz.Duplicates.Select(x => "  " + x)); }
        if (gz.NearPairs.Count > 0) { lines.Add(""); lines.Add("Near places of two regions with different names (kept):"); lines.AddRange(gz.NearPairs.Select(x => "  " + x)); }
        // Border errors to look at: provinces holding places of more than one owner.
        var mixed = new List<string>();
        for (int p = 0; p < n; p++)
        {
            if (how[p] != 1) continue;
            var others = inProv[p].Where(k => gz.Places[k].Owner != null && gz.Places[k].Owner != owner[p]).ToList();
            if (others.Count == 0) continue;
            mixed.Add($"{p} {map.Provinces[p].Name}: {owner[p]} by {gz.Places[decider[p]].Name}; also " +
                      string.Join(", ", others.Select(k => $"{gz.Places[k].Name} ({gz.Places[k].Owner})")));
        }
        if (mixed.Count > 0)
        {
            lines.Add(""); lines.Add($"Provinces holding places of another owner ({mixed.Count}; the owner with most place weight inside wins):");
            lines.AddRange(mixed.Select(x => "  " + x));
        }
        // Realms against the regional totals of the regions their places name.
        var targetBy = new Dictionary<string, double>();
        var regionTarget = popRegions.GroupBy(r => r.Id).ToDictionary(g => g.Key, g => g.First().PopulationK);
        var regionOwner = new Dictionary<string, Dictionary<string, int>>();
        foreach (var pl in gz.Places)
            if (pl.RegionId != null && pl.Owner != null)
            {
                if (!regionOwner.TryGetValue(pl.RegionId, out var d)) regionOwner[pl.RegionId] = d = new();
                d[pl.Owner] = d.GetValueOrDefault(pl.Owner) + 1;
            }
        foreach (var (rid, d) in regionOwner)
            if (regionTarget.TryGetValue(rid, out var t))
            {
                string top = d.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key;
                targetBy[top] = targetBy.GetValueOrDefault(top) + t;
            }
        var realmLines = byOwner.Where(kv => !placeholder.ContainsKey(kv.Key))
            .Select(kv => (Tag: kv.Key, Pop: kv.Value.Sum(p => pop[p]), N: kv.Value.Count))
            .OrderByDescending(x => x.Pop).ToList();
        if (realmLines.Count > 0)
        {
            lines.Add(""); lines.Add("Realms: provinces, people on the map, and the total of the regions whose places they mostly own:");
            foreach (var (tag, pk, cnt) in realmLines)
            {
                double t = targetBy.GetValueOrDefault(tag);
                lines.Add($"  {tag,-4} {polities[tag].Name,-40} {cnt,4} provinces {pk,8:F0}k" + (t > 0 ? $"   regions {t,8:F0}k ({(pk - t) / t * 100:+0;-0}%)" : ""));
            }
        }
        if (regionStats.Count > 0) { lines.Add(""); lines.Add("Regions:"); lines.AddRange(regionStats.Select(x => "  " + x)); }
        if (placeholders != null)
        {
            // Coverage by gazetteer folder: people placed in provinces whose population region the folder defines,
            // against the folder's regional totals; then the placeholder areas standing in for folders not landed.
            var folderOf = popRegions.GroupBy(r => r.Id).ToDictionary(g => g.Key, g => g.First().Region);
            var placed = new SortedDictionary<string, (double Pop, int N)>(StringComparer.Ordinal);
            for (int p = 0; p < n; p++)
                if (passable[p] && regionOf[p] != null && folderOf.TryGetValue(regionOf[p]!, out var f))
                    placed[f] = (placed.GetValueOrDefault(f).Pop + pop[p], placed.GetValueOrDefault(f).N + 1);
            lines.Add(""); lines.Add("Coverage by gazetteer region (people placed against the sum of its regions_1337.json):");
            foreach (var reg in gz.Regions)
            {
                double target = gz.PopRegions.Where(r => r.Region == reg).Sum(r => r.PopulationK);
                var (pk, cnt) = placed.GetValueOrDefault(reg);
                lines.Add($"  {reg,-14} {cnt,6} provinces {pk,9:F0}k placed, regions {target,9:F0}k" + (target > 0 ? $" ({(pk - target) / target * 100:+0;-0}%)" : ""));
            }
            var phFile = new List<object>();
            lines.Add(""); lines.Add($"Placeholder areas ({areas.Count} active of {placeholders.Areas.Count}; inactive once their gazetteer folder lands):");
            for (int k = 0; k < areas.Count; k++)
            {
                var a = areas[k];
                var provs = Enumerable.Range(0, n).Where(p => areaOf[p] == k).ToList();
                var tags = provs.Select(p => owner[p]).Where(t => t != null).Distinct().OrderBy(t => t, StringComparer.Ordinal).ToList();
                double pk = provs.Sum(p => pop[p]);
                lines.Add($"  {a.Id,-16} {provs.Count,6} provinces in {tags.Count,4} realms {pk,9:F0}k placed, total {a.PopulationK,9:F0}k (range {string.Join("-", a.RangeK.Select(v => v.ToString("F0", CultureInfo.InvariantCulture)))}k), replaced by src/{a.ReplacedBy}");
                phFile.Add(new
                {
                    id = a.Id, name = a.Name, replaced_by = a.ReplacedBy, population_k = a.PopulationK, range_k = a.RangeK, source = a.Source,
                    culture = a.Culture, religion = a.Religion, placed_k = Math.Round(pk), realms = tags, provinces = provs,
                });
            }
            foreach (var a in placeholders.Areas.Where(a => !areas.Contains(a)))
                lines.Add($"  {a.Id,-16} inactive: src/{a.ReplacedBy} has landed");
            res.Files["history/placeholders.json"] = JsonSerializer.SerializeToUtf8Bytes(phFile, new JsonSerializerOptions { WriteIndented = false });
        }
        res.Files["history/report.txt"] = Encoding.UTF8.GetBytes(string.Join("\n", lines) + "\n");
        res.Summary = string.Join("\n", head);
        return res;
    }

    // ================================================================ helpers

    /// <summary>A place's vote: by kind (city 4, town 2.5, castle 1.5, rural anchor 1) plus a twentieth of its people in thousands.</summary>
    const string CrownVote = "\u0001crown";

    /// <summary>A gazetteer house, or null where it has none ("none", "unknown", empty).</summary>
    internal static string? HouseOrNull(string? h) =>
        string.IsNullOrWhiteSpace(h) || h.Trim().ToLowerInvariant() is "none" or "unknown" or "n/a" or "-" ? null : h.Trim();

    /// <summary>A place the gazetteer marks as the crown's: no lordship, and notes naming it royal or the crown's.</summary>
    static bool RoyalPlace(GzPlace pl) => pl.Lordship == null && pl.Notes != null &&
        System.Text.RegularExpressions.Regex.IsMatch(pl.Notes, @"\b(royal|crown|king's|demesne)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    internal static double PlaceWeight(GzPlace p) => (p.Kind switch { "city" => 4, "town" => 2.5, "castle" => 1.5, _ => 1.0 }) + Math.Max(0, p.Pop) / 20;

    static int ProvinceAt(MapData map, EarthGrid grid, double lon, double lat, bool[] passable)
    {
        var (fx, fy) = grid.ToPx(lon, lat);
        int x0 = (int)fx, y0 = (int)fy;
        for (int r = 0; r <= 8; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    int x = x0 + dx, y = y0 + dy;
                    if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) continue;
                    int p = map.Pixels[y * map.Width + x];
                    if (passable[p]) return p;
                }
        return -1;
    }

    /// <summary>The base diseases with reference_capacity scaled like the terrain capacities, and the world's own keys
    /// (src/diseases.json, e.g. where the plague's reservoirs lie) laid over them key by key.</summary>
    static byte[]? DiseaseOverlay(IDataSource src, double factor, JsonObject? patch)
    {
        var outObj = new JsonObject();
        foreach (var file in src.List("common/diseases", ".json"))
        {
            if (file == DiseaseFile) continue;
            if (JsonNode.Parse(src.ReadText(file), documentOptions: Json.Doc) is not JsonObject o) continue;
            foreach (var (id, node) in o)
            {
                if (node is not JsonObject d) continue;
                var own = patch?[id] as JsonObject;
                bool scale = factor > 1 && d["reference_capacity"] is JsonValue;
                if (!scale && own == null) continue;
                var copy = JsonNode.Parse(d.ToJsonString())!.AsObject();
                if (scale) copy["reference_capacity"] = Math.Round(copy["reference_capacity"]!.GetValue<double>() * factor, 2);
                if (own != null)
                    foreach (var (k, v) in own) copy[k] = v == null ? null : JsonNode.Parse(v.ToJsonString());
                outObj[id] = copy;
            }
        }
        if (outObj.Count == 0) return null;
        var text = "// Generated by earthgen history: the base diseases with reference_capacity scaled ×" +
                   factor.ToString("F2", CultureInfo.InvariantCulture) + " like the terrain capacities\n// (" + CapacityFile +
                   "), so settlement density means to an epidemic what it means in the fictional world,\n// and the world's own keys from src/diseases.json.\n" +
                   outObj.ToJsonString(Pretty) + "\n";
        return Encoding.UTF8.GetBytes(text);
    }

    sealed record TerrainInfo(double Capacity, bool Impassable, JsonObject Node);

    static Dictionary<string, TerrainInfo> ReadTerrain(IDataSource src)
    {
        var d = new Dictionary<string, TerrainInfo>();
        foreach (var file in src.List("common/terrain", ".json"))
        {
            if (file == CapacityFile) continue;
            if (JsonNode.Parse(src.ReadText(file), documentOptions: Json.Doc) is not JsonObject o) continue;
            foreach (var (id, node) in o)
                if (node is JsonObject t)
                    d[id] = new TerrainInfo(t["pop_capacity"]?.GetValue<double>() ?? 10, t["impassable"]?.GetValue<bool>() ?? false, t);
        }
        return d;
    }

    /// <summary>
    /// Terrain capacities and land jobs are tuned for the fictional world's population; the earth world holds
    /// several times as many people per average province. Re-emit the land terrains with both scaled by one factor,
    /// so that the whole map can hold its people with about a quarter to spare.
    /// </summary>
    static byte[]? CapacityOverlay(IDataSource src, MapData map, bool[] passable, double[] pop, out double factor)
    {
        factor = 1;
        var terrain = ReadTerrain(src);
        double min = 0.4, max = 2.5;
        foreach (var file in src.List("common/defines", ".json"))
            if (JsonNode.Parse(src.ReadText(file), documentOptions: Json.Doc) is JsonObject o)
            {
                if (o["area_factor_min"] is JsonValue a) min = a.GetValue<double>();
                if (o["area_factor_max"] is JsonValue b) max = b.GetValue<double>();
            }
        var land = Enumerable.Range(0, map.Count).Where(p => passable[p]).ToList();
        if (land.Count == 0) return null;
        double mean = land.Average(p => (double)map.Provinces[p].Area);
        double cap = land.Sum(p => (terrain.TryGetValue(map.Provinces[p].Terrain, out var t) ? t.Capacity : 0) * Math.Clamp(map.Provinces[p].Area / mean, min, max));
        if (cap <= 0) return null;
        // Real density varies a hundredfold while terrain capacity follows area: size the factor so that the provinces
        // holding 85% of the people start within their capacity (the empty steppe and north then have room to spare).
        var ratios = land.Select(p => (R: pop[p] / Math.Max(1e-6, (terrain.TryGetValue(map.Provinces[p].Terrain, out var t) ? t.Capacity : 0)
                                            * Math.Clamp(map.Provinces[p].Area / mean, min, max)), W: pop[p])).OrderBy(x => x.R).ToList();
        double total = ratios.Sum(x => x.W), acc = 0, q = ratios[^1].R;
        foreach (var (r, w) in ratios) { acc += w; if (acc >= 0.85 * total) { q = r; break; } }
        factor = Math.Round(Math.Max(1, Math.Max(1.25 * pop.Sum() / cap, q)), 2);
        var outObj = new JsonObject();
        foreach (var (id, t) in terrain.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            if (t.Impassable || id == "sea" || t.Capacity <= 0) continue;
            var copy = JsonNode.Parse(t.Node.ToJsonString())!.AsObject();
            copy["pop_capacity"] = Math.Round(t.Capacity * factor, 2);
            if (copy["land_jobs"] is JsonArray jobs)
                foreach (var j in jobs.OfType<JsonObject>())
                    if (j["count"] is JsonValue cnt) j["count"] = Math.Round(cnt.GetValue<double>() * factor, 3);
            outObj[id] = copy;
        }
        var text = "// Generated by earthgen history: the base terrains with pop_capacity and land job counts scaled ×" +
                   factor.ToString("F2", CultureInfo.InvariantCulture) + " so the map holds the\n// earth world's population " +
                   "(base capacities are tuned for the fictional world). Rebuild with `earthgen history` after changing terrain.\n" +
                   outObj.ToJsonString(Pretty) + "\n";
        return Encoding.UTF8.GetBytes(text);
    }

    static void AddRuler(CharacterScenario chars, string tag, GzPolity pol, string cul, string rel, string start, List<string> rep)
    {
        var r = pol.Ruler!;
        // Characters carry given names only ("Edward of Woodstock, Earl of Chester" is Edward): the game adds the
        // regnal number and the house. A ruler that is no person ("the jirgas of the Pashtun tribes") stays generated.
        if (GivenName(r.Name) is not { } rulerName) { rep.Add($"{tag}: ruler '{r.Name}' is not one person; the court is generated"); return; }
        string? rulerHouse = HouseOrNull(r.House);
        string houseId = Slug(rulerHouse ?? pol.Name) + "_" + tag.ToLowerInvariant();
        if (!chars.Houses.ContainsKey(houseId))
            chars.Houses[houseId] = new HouseSetup { Name = rulerHouse ?? $"House of {pol.Name}", Culture = cul, Religion = rel, Country = tag };
        string? Birth(GzPerson p, int fallbackAge)
        {
            var b = p.Born?.Trim();
            if (!string.IsNullOrEmpty(b))
            {
                var digits = new string(b.TakeWhile(ch => char.IsDigit(ch) || ch == '.').ToArray()).Trim('.');
                if (digits.Length >= 3)
                {
                    var parts = digits.Split('.');
                    string date = parts.Length switch { 1 => $"{parts[0]}.1.1", 2 => $"{parts[0]}.{parts[1]}.1", _ => $"{parts[0]}.{parts[1]}.{parts[2]}" };
                    try { if (Date.Parse(date).Days <= Date.Parse(start).Days) return date; } catch (Exception) { }
                }
                rep.Add($"{tag}: birth '{b}' of {p.Name} is not a usable date; guessed");
            }
            return $"{int.Parse(start.Split('.')[0], CultureInfo.InvariantCulture) - fallbackAge}.1.1";
        }
        string rid = $"{tag.ToLowerInvariant()}_ruler";
        chars.Characters[rid] = new CharacterSetup { Name = rulerName, House = houseId, Female = r.Female, Birth = Birth(r, 35)!, Country = tag };
        string? spouseId = null;
        if (r.Spouse != null && GivenName(r.Spouse.Name ?? "") is { } spouseName)
        {
            spouseId = $"{tag.ToLowerInvariant()}_spouse";
            chars.Characters[spouseId] = new CharacterSetup
            {
                Name = spouseName, Female = !r.Female, Birth = Birth(r.Spouse, 32)!, Spouse = rid, Culture = cul, Religion = rel, Country = tag,
            };
            chars.Characters[rid].Spouse = spouseId;
        }
        int k = 0;
        foreach (var ch in r.Children)
        {
            if (GivenName(ch.Name ?? "") is not { } childName) continue;
            string cid = $"{tag.ToLowerInvariant()}_child{++k}";
            var cs = new CharacterSetup { Name = childName, House = houseId, Female = ch.Female, Birth = Birth(ch, 10)!, Country = tag };
            // The listed spouse may be a later wife (children of an earlier marriage): only a parent 13 years older counts.
            string? other = spouseId != null && Date.Parse(chars.Characters[spouseId].Birth).Days + 13 * 365 <= Date.Parse(cs.Birth).Days ? spouseId : null;
            if (r.Female) { cs.Mother = rid; cs.Father = other; } else { cs.Father = rid; cs.Mother = other; }
            if (string.CompareOrdinal(cs.Birth, chars.Characters[rid].Birth) <= 0 && Date.Parse(cs.Birth).Days <= Date.Parse(chars.Characters[rid].Birth).Days)
            {
                rep.Add($"{tag}: child {ch.Name} born before the ruler; left out");
                continue;
            }
            chars.Characters[cid] = cs;
        }
        string? law = pol.Succession switch
        {
            "male_preference" => "male_preference",
            "agnatic" or "ottoman" => "agnatic",
            "elective" or "tanistry" or "republic" => "elective",
            _ => null,
        };
        // A regnal name without a number (a doge, a sultan known by his name) counts as the first of the name.
        // Without a numeral the ruler is the next of his name after those the realm had before.
        var before = pol.RegnalBefore is { Count: > 0 } rb ? new Dictionary<string, int>(rb) : null;
        chars.Countries[tag] = new RealmSetup
        {
            Ruler = rid, Succession = law, GeneratedCourt = true, RegnalBefore = before,
            Regnal = RegnalNumber(r.Regnal) ?? (before?.GetValueOrDefault(rulerName) ?? 0) + 1,
        };
    }

    /// <summary>The roman numeral ending a regnal name ("Edward III" → 3); null when there is none.</summary>
    static int? RegnalNumber(string? regnal)
    {
        if (string.IsNullOrWhiteSpace(regnal)) return null;
        var last = regnal.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim('.', ',', ')', '('))
            .LastOrDefault(t => t.Length > 0 && t.All(ch => "IVXLC".IndexOf(ch) >= 0));
        if (last == null) return null;
        int total = 0, prev = 0;
        for (int i = last.Length - 1; i >= 0; i--)
        {
            int v = last[i] switch { 'I' => 1, 'V' => 5, 'X' => 10, 'L' => 50, _ => 100 };
            total += v < prev ? -v : v;
            prev = Math.Max(prev, v);
        }
        return total is > 0 and < 100 ? total : null;
    }

    static byte[] NamedFile(Dictionary<string, GzNamed> items, string comment, Dictionary<string, (List<string> Male, List<string> Female, List<string> Houses)>? names = null)
    {
        var o = new JsonObject();
        foreach (var (id, v) in items.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            var e = new JsonObject { ["name"] = v.Name, ["color"] = v.Color is { Length: 7 } c && c[0] == '#' ? c : TagColor(id, id == Unassigned) };
            if (names != null && names.TryGetValue(id, out var n) && n.Male.Count > 0 && n.Female.Count > 0)
            {
                e["male_names"] = new JsonArray(n.Male.Select(x => (JsonNode)JsonValue.Create(x)!).ToArray());
                e["female_names"] = new JsonArray(n.Female.Select(x => (JsonNode)JsonValue.Create(x)!).ToArray());
                if (n.Houses.Count > 0) e["house_names"] = new JsonArray(n.Houses.Select(x => (JsonNode)JsonValue.Create(x)!).ToArray());
            }
            o[id] = e;
        }
        return Encoding.UTF8.GetBytes("// " + comment + "\n" + o.ToJsonString(Pretty) + "\n");
    }

    static readonly HashSet<string> NotNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Sir", "Lady", "Lord", "Saint", "St", "Commune", "Khan", "Khatun", "King", "Queen", "Prince", "Princess", "Count", "Countess", "Duke",
        "Duchess", "Emperor", "Empress", "Sultan", "Shah", "Malik", "Amir", "Emir", "Bey", "Beg", "Doge", "Pope", "Bishop", "Archbishop", "Master",
        "Brother", "Sister", "Mother", "Father", "Unknown", "Anonymous", "An", "A", "The", "Several", "Various", "Council", "Regency", "Interregnum",
        "Unnamed", "Daughter", "Son", "Wife", "Widow", "Elder", "Younger", "Grand", "Chief", "Head", "Abbot", "Abbess", "Patriarch", "Catholicos",
    };

    static readonly HashSet<string> TwoWordStarts = new(StringComparer.OrdinalIgnoreCase)
    {
        "Abu", "Abd", "Abdallah", "Ibn", "Al", "Shams", "Sayf", "Ghiyath", "Taj", "Jalal", "Rukn", "Izz", "Nur", "Qutb", "Sharaf",
        "Fakhr", "Nasir", "Badr", "Baha", "Mubariz", "Nizam", "Sultan", "Malik", "Amir", "Shah", "Mar", "Saint",
    };

    /// <summary>A given name from a gazetteer name: "Edward of Woodstock, Earl of Chester" → "Edward", "Abu Bakr" stays.</summary>
    static string? GivenName(string name)
    {
        var n = name;
        foreach (var cut in new[] { " of ", ",", "(", " ibn ", " bin ", " bint ", " ben ", " the ", " son ", " daughter ", "/", ";" })
        {
            int i = n.IndexOf(cut, StringComparison.OrdinalIgnoreCase);
            if (i > 0) n = n[..i];
        }
        var w = n.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (w.Length == 0) return null;
        var g = w.Length >= 2 && TwoWordStarts.Contains(w[0]) ? w[0] + " " + w[1] : w[0];
        g = g.Trim('\'', '"', '.', '?');
        return g.Length >= 2 && char.IsLetter(g[0]) && char.IsUpper(g[0]) && !NotNames.Contains(g) ? g : null;
    }

    /// <summary>
    /// Given names (by how often the gazetteer's rulers, spouses and children of the culture carry them) and house names
    /// (the culture's ruling houses and its castles and towns) per culture; thin lists borrow from the culture group.
    /// </summary>
    static Dictionary<string, (List<string> Male, List<string> Female, List<string> Houses)> CultureNameLists(Gazetteer gz, Dictionary<string, GzNamed> cultures)
    {
        var male = new Dictionary<string, Dictionary<string, int>>(); var female = new Dictionary<string, Dictionary<string, int>>();
        var houseW = new Dictionary<string, Dictionary<string, double>>();
        void Add(Dictionary<string, Dictionary<string, int>> d, string? cul, string? name)
        {
            if (cul == null || name == null || GivenName(name) is not { } g) return;
            if (!d.TryGetValue(cul, out var m)) d[cul] = m = new Dictionary<string, int>();
            m[g] = m.GetValueOrDefault(g) + 1;
        }
        void AddHouse(string? cul, string? name, double w)
        {
            if (cul == null || HouseOrNull(name) == null) return;
            var h = name;
            int i = h.IndexOf('('); if (i > 0) h = h[..i];
            h = h.Trim();
            if (h.Length < 3 || h.Length > 24) return;
            if (!houseW.TryGetValue(cul, out var m)) houseW[cul] = m = new Dictionary<string, double>();
            m[h] = m.GetValueOrDefault(h) + w;
        }
        // Each realm's people, by sex; a culture takes the names of the realms whose places it fills (and its own realms').
        var realmMale = new Dictionary<string, List<string>>(); var realmFemale = new Dictionary<string, List<string>>();
        foreach (var pol in gz.Polities.OrderBy(p => p.Tag, StringComparer.Ordinal))
        {
            var r = pol.Ruler;
            if (r == null) continue;
            var m = realmMale[pol.Tag] = new List<string>(); var f = realmFemale[pol.Tag] = new List<string>();
            (r.Female ? f : m).Add(r.Name);
            if (r.Spouse != null) (r.Female ? m : f).Add(r.Spouse.Name);
            foreach (var ch in r.Children) (ch.Female ? f : m).Add(ch.Name);
            foreach (var k in r.Kin)
            {
                // The relation's first kinship word says the sex ("sister, wife of Reginald" is a woman).
                var mt = System.Text.RegularExpressions.Regex.Match((k.Relation ?? "").ToLowerInvariant(),
                    @"\b(mother|sister|daughter|wife|aunt|niece|queen|widow|grandmother|father|brother|son|husband|uncle|nephew|grandfather|king|duke|count)\b");
                bool? fem = k.Female ? true : !mt.Success ? null
                    : mt.Value is "mother" or "sister" or "daughter" or "wife" or "aunt" or "niece" or "queen" or "widow" or "grandmother";
                if (fem != null) (fem.Value ? f : m).Add(k.Name);
            }
            AddHouse(pol.PrimaryCulture, r.House, 5);
        }
        var realmWeight = new Dictionary<string, Dictionary<string, int>>(); // culture → realm → weight
        void Weigh(string? cul, string? tag, int w)
        {
            if (cul == null || tag == null || !realmMale.ContainsKey(tag)) return;
            if (!realmWeight.TryGetValue(cul, out var d)) realmWeight[cul] = d = new Dictionary<string, int>();
            d[tag] = d.GetValueOrDefault(tag) + w;
        }
        var faithOf = gz.Polities.GroupBy(p => p.Tag).ToDictionary(g => g.Key, g => g.First().Religion);
        foreach (var pol in gz.Polities) Weigh(pol.PrimaryCulture, pol.Tag, 10);
        // A realm lends its court's names to the places of its own faith only (not Castile's to the Mudejars).
        foreach (var pl in gz.Places) if (pl.Owner != null && faithOf.GetValueOrDefault(pl.Owner) == pl.Religion) Weigh(pl.Culture, pl.Owner, 1);
        foreach (var (cul, realms) in realmWeight.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            // The realms that hold at least a tenth of the culture's weight lend their names, each name counted by weight.
            int top = realms.Values.Max();
            foreach (var (tag, w) in realms.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            {
                if (w * 10 < top) continue;
                foreach (var n in realmMale[tag]) for (int i = 0; i < Math.Max(1, w / 5); i++) Add(male, cul, n);
                foreach (var n in realmFemale[tag]) for (int i = 0; i < Math.Max(1, w / 5); i++) Add(female, cul, n);
            }
        }
        foreach (var pl in gz.Places)
            if (pl.Kind is "castle" or "town") AddHouse(pl.Culture, pl.Name, pl.Kind == "castle" ? 2 : 1);
        // Each culture's faith: the religion most of its places hold.
        var relOf = gz.Places.Where(pl => pl.Culture != null && pl.Religion != null).Select(pl => (C: pl.Culture!, R: pl.Religion!, W: 1))
            .Concat(gz.Polities.Where(p => p.PrimaryCulture != null && p.Religion != null).Select(p => (C: p.PrimaryCulture!, R: p.Religion!, W: 10)))
            .GroupBy(x => x.C)
            .ToDictionary(g => g.Key, g => g.GroupBy(x => x.R).OrderByDescending(x => x.Sum(y => y.W)).ThenBy(x => x.Key, StringComparer.Ordinal).First().Key);
        static List<string> Ranked<T>(Dictionary<string, T>? d, int max) where T : IComparable<T> =>
            d == null ? new() : d.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(max).Select(kv => kv.Key).ToList();
        var res = new Dictionary<string, (List<string>, List<string>, List<string>)>();
        foreach (var (id, c) in cultures.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            var mList = Ranked(male.GetValueOrDefault(id), 40); var fList = Ranked(female.GetValueOrDefault(id), 40);
            var hList = Ranked(houseW.GetValueOrDefault(id), 60);
            // Thin lists borrow from the other cultures of the group.
            var kin = cultures.Values.Where(o => o.Id != id && o.Group != null && o.Group == c.Group).Select(o => o.Id).OrderBy(x => x, StringComparer.Ordinal).ToList();
            List<string> Borrow(List<string> own, Dictionary<string, Dictionary<string, int>> d, int want)
            {
                if (own.Count >= want) return own;
                var pool = new Dictionary<string, int>();
                foreach (var k in kin) foreach (var (n, v) in d.GetValueOrDefault(k) ?? new()) pool[n] = pool.GetValueOrDefault(n) + v;
                return own.Concat(Ranked(pool, 40).Where(n => !own.Contains(n))).Take(40).ToList();
            }
            mList = Borrow(mList, male, 8); fList = Borrow(fList, female, 6);
            // Still thin (few wives and daughters are named): names of the culture's faith across all cultures.
            if (relOf.TryGetValue(id, out var faith))
            {
                List<string> Faith(List<string> own, Dictionary<string, Dictionary<string, int>> d, int want)
                {
                    if (own.Count >= want) return own;
                    var pool = new Dictionary<string, int>();
                    foreach (var (cul2, names2) in d)
                        if (relOf.GetValueOrDefault(cul2) == faith) foreach (var (n, v) in names2) pool[n] = pool.GetValueOrDefault(n) + v;
                    return own.Concat(Ranked(pool, 40).Where(n => !own.Contains(n))).Take(40).ToList();
                }
                mList = Faith(mList, male, 8); fList = Faith(fList, female, 6);
            }
            if (hList.Count < 6)
            {
                var pool = new Dictionary<string, double>();
                foreach (var k in kin) foreach (var (n, v) in houseW.GetValueOrDefault(k) ?? new()) pool[n] = pool.GetValueOrDefault(n) + v;
                hList = hList.Concat(Ranked(pool, 60).Where(n => !hList.Contains(n))).Take(60).ToList();
            }
            if (mList.Count >= 4 && fList.Count >= 3) res[id] = (mList, fList, hList);
        }
        return res;
    }

    /// <summary>history/lordships.json: the gazetteer's great fiefs with the provinces their places decide (not read by the game yet).</summary>
    static byte[] Lordships(Gazetteer gz, int n, string?[] lordOf, int[] placeProv, string?[] owner, List<string> rep, HashSet<string> countries)
    {
        var arr = new JsonArray();
        foreach (var l in gz.Lordships)
        {
            if (l.Realm == null || !countries.Contains(l.Realm)) { rep.Add($"lordship {l.Id} ({l.Name}): its realm {l.Realm} is not a country of the map; left out"); continue; }
            var decided = Enumerable.Range(0, n).Where(p => lordOf[p] == l.Id).ToList();
            // A lordship holds land only inside its realm: Gascony (realm France, held by the king of England) is
            // English land on the map, so its tie is the homage in diplomacy.json, not a French lordship.
            var provs = decided.Where(p => owner[p] == l.Realm).ToList();
            if (decided.Count > provs.Count)
                rep.Add($"lordship {l.Id} ({l.Name}): {decided.Count - provs.Count} of its {decided.Count} provinces belong to another country ({string.Join(", ", decided.Where(p => owner[p] != l.Realm).Select(p => owner[p]).Distinct())}); left to it");
            int seat = -1;
            for (int k = 0; k < gz.Places.Count && seat < 0; k++)
                if (l.Seat != null && string.Equals(gz.Places[k].Name, l.Seat, StringComparison.OrdinalIgnoreCase)) seat = placeProv[k];
            if (decided.Count == 0) rep.Add($"lordship {l.Id} ({l.Name}) decides no province (no place names it, or the crown's places outweigh its own)");
            string? headName = l.Head is JsonObject ho && ho["name"] is JsonValue hn && hn.TryGetValue<string>(out var hs) ? GivenName(hs) : null;
            int? headBorn = l.Head is JsonObject hb && hb["born"] is JsonNode bn && int.TryParse(new string(bn.ToJsonString().Trim('"').TakeWhile(char.IsDigit).ToArray()), out int by) && by > 1200 ? by : null;
            var o = new JsonObject
            {
                ["id"] = l.Id, ["name"] = l.Name, ["realm"] = l.Realm, ["seat"] = l.Seat, ["seat_province"] = seat, ["kind"] = l.Kind,
                ["house"] = HouseOrNull(l.House), ["hereditary"] = l.Hereditary, ["autonomy"] = l.Autonomy,
                ["head"] = l.Head == null ? null : JsonNode.Parse(l.Head.ToJsonString()),
                ["head_rules"] = HeadRules(gz, l),
                ["head_name"] = headName, ["head_born"] = headBorn,
                ["provinces"] = new JsonArray(provs.Select(p => (JsonNode)p).ToArray()),
            };
            arr.Add(o);
        }
        return Encoding.UTF8.GetBytes(
            "// Generated by earthgen history: the great fiefs and autonomous lordships of 1337 from src/*/lordships_1337.json, ids\n" +
            "// qualified by gazetteer region, with the provinces their places decide (inside their realm only). At a new game the\n" +
            "// realm system makes each a lord (sim/Systems/StartHistory.cs); its generator cuts only the land they leave.\n" +
            arr.ToJsonString(Pretty) + "\n");
    }

    /// <summary>The tag whose ruler heads a lordship (the king of England as duke of Aquitaine), matched by birth year
    /// and first name against the polities' rulers; null when the head is no sovereign.</summary>
    static string? HeadRules(Gazetteer gz, GzLordship l)
    {
        if (l.Head is not JsonObject h || h["name"] is not JsonValue nv || !nv.TryGetValue<string>(out var name)) return null;
        string born = h["born"]?.ToJsonString().Trim('"') ?? "";
        foreach (var p in gz.Polities)
        {
            if (p.Ruler == null || p.Tag == l.Realm || string.IsNullOrEmpty(p.Ruler.Born) || p.Ruler.Born != born) continue;
            string first = p.Ruler.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
            if (first.Length == 0 || !name.StartsWith(first, StringComparison.OrdinalIgnoreCase)) continue;
            // Same birth year and first name is not enough (many Henrys of 1290): the house, the regnal name or the
            // realm's name must agree too.
            static string Key(string? x) => new string((x ?? "").ToLowerInvariant().Where(char.IsLetter).ToArray());
            string realmWord = p.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "";
            bool house = l.House != null && p.Ruler.House != null && Key(l.House).Length > 2 &&
                         (Key(p.Ruler.House).Contains(Key(l.House)) || Key(l.House).Contains(Key(p.Ruler.House)));
            bool regnal = !string.IsNullOrEmpty(p.Ruler.Regnal) && p.Ruler.Regnal!.Contains(' ') && name.Contains(p.Ruler.Regnal!, StringComparison.OrdinalIgnoreCase);
            bool realm = realmWord.Length > 3 && name.Contains(realmWord, StringComparison.OrdinalIgnoreCase);
            if (house || regnal || realm) return p.Tag;
        }
        return null;
    }

    /// <summary>history/polities.json: what the game cannot hold yet about each realm (overlord, realm type, the
    /// emperor's electors and members, the crown's strength, adjective), for the titles and diplomacy work to read.</summary>
    static byte[] PolitiesFile(Gazetteer gz, Dictionary<string, List<int>> byOwner, double[] pop)
    {
        var arr = new JsonArray();
        foreach (var p in gz.Polities.OrderBy(p => p.Tag, StringComparer.Ordinal))
        {
            byOwner.TryGetValue(p.Tag, out var provs);
            arr.Add(new JsonObject
            {
                ["tag"] = p.Tag, ["name"] = p.Name, ["adjective"] = p.Adjective, ["region"] = p.Region, ["realm_type"] = p.RealmType,
                ["succession"] = p.Succession, ["overlord"] = string.IsNullOrEmpty(p.Overlord) ? null : p.Overlord, ["empire"] = p.Empire,
                ["regnal"] = p.Ruler?.Regnal, ["provinces"] = provs?.Count ?? 0,
                ["population_k"] = Math.Round(provs?.Sum(q => pop[q]) ?? 0), ["strength"] = p.Strength,
            });
        }
        return Encoding.UTF8.GetBytes(
            "// Generated by earthgen history: realm facts from src/*/polities_1337.json the game does not read yet (overlords,\n" +
            "// realm types, imperial membership, regnal names), with each realm's provinces and people on the generated map.\n" +
            arr.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n");
    }

    /// <summary>history/wars.json: each region's wars, truces, alliances and ties, tags renamed (not read by the game yet).</summary>
    /// <summary>The gazetteer's realm types as the realm system's four (common/realm_types): feudal, parliamentary,
    /// fragmented and household as written; a horde rules through its household and appanages; tribal confederations
    /// are fragmented; a theocracy (the papacy, prince-bishops, the Orders) is feudal in how it holds land; a republic
    /// is governed with its assembly's consent, the nearest being parliamentary.</summary>
    static string? RealmTypeOf(string? gazetteer) => gazetteer switch
    {
        "feudal" or "parliamentary" or "fragmented" or "household" => gazetteer,
        "horde" => "household",
        "tribal" => "fragmented",
        "theocracy" => "feudal",
        "republic" => "parliamentary",
        _ => null,
    };

    /// <summary>history/realms.json: each country's realm type and the provinces whose places the gazetteer marks as
    /// the crown's (royal towns and castles that no lordship outweighs), which start in the crown's domain.</summary>
    static Dictionary<string, RealmStartSetup> RealmStarts(Gazetteer gz, ScenarioDef scenario, int n, string?[] lordOf, string?[] owner,
                                                           List<int>[] inProv, List<string> rep)
    {
        var res = new Dictionary<string, RealmStartSetup>(StringComparer.Ordinal);
        int typed = 0, crownProvs = 0;
        foreach (var c in scenario.Countries)
        {
            var pol = gz.Polities.FirstOrDefault(x => x.Tag == c.Tag);
            var rs = new RealmStartSetup { Type = RealmTypeOf(pol?.RealmType), DomainShare = pol?.DomainShare };
            if (rs.Type != null) typed++;
            foreach (int p in c.Provinces)
                if (lordOf[p] == null && owner[p] == c.Tag && inProv[p].Any(k => gz.Places[k].Owner == c.Tag && RoyalPlace(gz.Places[k])))
                    rs.CrownProvinces.Add(p);
            crownProvs += rs.CrownProvinces.Count;
            if (rs.Type != null || rs.CrownProvinces.Count > 0 || rs.DomainShare != null) res[c.Tag] = rs;
        }
        rep.Add($"realms: {typed} countries take their realm type from the gazetteer; {crownProvs} provinces start in the crown's domain " +
                "because their places are royal (notes naming a royal or crown town or castle)");
        return res;
    }

    /// <summary>A gazetteer date ("1332-08-06", "1336-06", "1283", "1240s") as y.m.d, or "" when it is no date.</summary>
    static string GzDate(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var m = System.Text.RegularExpressions.Regex.Match(s.Trim(), @"^(\d{3,4})(?:-(\d{1,2}))?(?:-(\d{1,2}))?");
        if (!m.Success) return "";
        return $"{m.Groups[1].Value}.{(m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 1)}.{(m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 1)}";
    }

    /// <summary>
    /// history/diplomacy.json from the gazetteer's wars and ties: wars under way (aim: a claim if an attacker holds one on a
    /// defender, homage if one is the other's overlord, else conquest), homage (vassalage, the polities' overlords, and
    /// homage owed for a fief held of another crown), tribute, alliances, truces and claims. Ties the game has no form
    /// for (treaties, marriages, raiding, embargoes, disputes) are listed in the report.
    /// </summary>
    static DiplomacySetup StartDiplomacy(Gazetteer gz, HashSet<string> countries, List<(string Id, string Realm, string? Head)> lordships, string startDate, List<string> rep)
    {
        var d = new DiplomacySetup();
        int start = Date.Parse(startDate).Days;
        static List<string> Tags(JsonNode? n) => n switch
        {
            JsonValue v when v.TryGetValue<string>(out var s) => new List<string> { s },
            JsonArray a => a.OfType<JsonValue>().Select(x => x.TryGetValue<string>(out var s) ? s : null).Where(s => s != null).Select(s => s!).ToList(),
            _ => new List<string>(),
        };
        static string Str(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : n?.ToJsonString() ?? "";
        var entries = gz.Wars.SelectMany(w => w.Node is JsonArray a ? a.OfType<JsonObject>().Select(o => (w.Region, O: o)) : Enumerable.Empty<(string Region, JsonObject O)>()).ToList();
        var claims = entries.Where(e => Str(e.O["type"]) == "claim")
            .SelectMany(e => Tags(e.O["claimant"]).SelectMany(c => Tags(e.O["target"]).Select(t => (C: c, T: t)))).ToHashSet();
        var overlordOf = new Dictionary<string, string>();
        void Homage(string o, string sub, string since, string? fief, string why)
        {
            if (!countries.Contains(o) || !countries.Contains(sub) || o == sub) { rep.Add($"diplomacy: homage of {sub} to {o} ({why}): a country is missing"); return; }
            if (overlordOf.TryGetValue(sub, out var had)) { if (had != o) rep.Add($"diplomacy: {sub} owes homage to {had} and {o} ({why}); kept {had}"); return; }
            overlordOf[sub] = o;
            d.Homages.Add(new HomageSetup { Overlord = o, Subject = sub, Since = since, Fief = fief });
        }
        var skipped = new SortedDictionary<string, int>(StringComparer.Ordinal);
        static (string, string) Pair(string a, string b) => string.CompareOrdinal(a, b) < 0 ? (a, b) : (b, a);
        // Ties each region declares between two realms: where another region has the pair at war, the tie wins
        // (unless both regions list the war) and the conflict is reported.
        var tiesOf = new Dictionary<(string, string), List<string>>();
        foreach (var (region, o) in entries)
        {
            string type = Str(o["type"]);
            if (GzDate(Str(o["until"])) is { Length: > 0 } u0 && Date.Parse(u0).Days <= start) continue;
            IEnumerable<(string, string)> pairs = type switch
            {
                "vassalage" or "homage_dispute" => Tags(o["overlord"]).SelectMany(a => Tags(o["vassal"]).Select(b => (a, b))),
                "tributary" or "tribute" => (o["payer"] != null ? Tags(o["payer"]) : Tags(o["vassal"]))
                    .SelectMany(a => (o["payee"] != null ? Tags(o["payee"]) : Tags(o["overlord"])).Select(b => (a, b))),
                "alliance" or "truce" or "peace" => Tags(o["parties"]).SelectMany(a => Tags(o["parties"]).Where(b => string.CompareOrdinal(a, b) < 0).Select(b => (a, b))),
                _ => Enumerable.Empty<(string, string)>(),
            };
            foreach (var (a, b) in pairs)
            {
                var k = Pair(a, b);
                if (!tiesOf.TryGetValue(k, out var l)) tiesOf[k] = l = new List<string>();
                l.Add($"{region}:{Str(o["id"])} ({type})");
            }
        }
        var warPairs = new Dictionary<(string, string), string>();
        var tributePairs = new HashSet<(string, string)>(); var trucePairs = new HashSet<(string, string)>(); var claimPairs = new HashSet<(string, string)>();
        foreach (var (region, o) in entries)
        {
            string type = Str(o["type"]), id = $"{region}:{Str(o["id"])}", since = GzDate(Str(o["since"]));
            string until = GzDate(Str(o["until"]));
            if (until.Length > 0 && Date.Parse(until).Days <= start) continue;
            switch (type)
            {
                case "war" or "rebellion":
                {
                    var att = Tags(o["attackers"]).Where(countries.Contains).Distinct().ToList();
                    var def = Tags(o["defenders"]).Where(t => countries.Contains(t) && !att.Contains(t)).Distinct().ToList();
                    if (att.Count == 0 || def.Count == 0) { rep.Add($"diplomacy: war {id}: a side is lordships or countries off the map; left out"); continue; }
                    var key = Pair(att[0], def[0]);
                    if (warPairs.TryGetValue(key, out var first)) { rep.Add($"diplomacy: war {id} repeats {first} ({att[0]} against {def[0]}); kept {first}"); continue; }
                    if (tiesOf.TryGetValue(key, out var ties) && ties.Any(t => !t.StartsWith(region + ":", StringComparison.Ordinal)))
                    {
                        rep.Add($"diplomacy: conflict: war {id} ({att[0]} against {def[0]}) against {string.Join(", ", ties)}; kept the tie, left the war out");
                        continue;
                    }
                    warPairs[key] = id;
                    string aim = type == "rebellion" ? "independence"
                        : att.Any(a => def.Any(x => claims.Contains((a, x)))) ? "claim"
                        : entries.Any(e => Str(e.O["type"]) is "vassalage" or "homage_dispute" && Tags(e.O["overlord"]).Any(att.Contains) && Tags(e.O["vassal"]).Any(def.Contains)) ? "subjugation"
                        : "conquest";
                    d.Wars.Add(new WarSetup { Id = id, Name = Str(o["name"]), Attackers = att, Defenders = def, Aim = aim, Since = since });
                    break;
                }
                case "vassalage":
                    foreach (var ov in Tags(o["overlord"])) foreach (var v in Tags(o["vassal"])) Homage(ov, v, since, null, id);
                    break;
                case "homage_dispute":
                    if (o["overlord"] != null) { foreach (var ov in Tags(o["overlord"])) foreach (var v in Tags(o["vassal"])) Homage(ov, v, since, null, id); break; }
                    {
                        // Homage owed for a fief: a lordship in one party's realm headed by the other's ruler (Gascony).
                        var parties = Tags(o["parties"]);
                        var fief = lordships.FirstOrDefault(l => parties.Contains(l.Realm) && l.Head != null && l.Head != l.Realm && parties.Contains(l.Head));
                        if (fief.Id != null) Homage(fief.Realm, fief.Head!, since, fief.Id, id);
                        else skipped[type] = skipped.GetValueOrDefault(type) + 1;
                    }
                    break;
                case "tributary" or "tribute":
                {
                    var payers = o["payer"] != null ? Tags(o["payer"]) : Tags(o["vassal"]);
                    var receivers = o["payee"] != null ? Tags(o["payee"]) : Tags(o["overlord"]);
                    // A tributary the gazetteer files under the receiver (the Rus princes under the Horde) does homage:
                    // the khan's patent, a share of the revenue and service in war. Between independent realms it is tribute.
                    foreach (var pa in payers) foreach (var re in receivers)
                        if (!countries.Contains(pa) || !countries.Contains(re) || pa == re) rep.Add($"diplomacy: tribute {id}: {pa} or {re} is missing");
                        else if (gz.Polities.Any(x => x.Tag == pa && x.Overlord == re)) Homage(re, pa, since, null, id);
                        else if (tributePairs.Add((pa, re))) d.Tributes.Add(new TributeSetup { Payer = pa, Receiver = re, Since = since });
                        else rep.Add($"diplomacy: tribute {id}: {pa} to {re} listed twice; kept the first");
                    break;
                }
                case "alliance":
                {
                    var ps = Tags(o["parties"]).Where(countries.Contains).Distinct().ToList();
                    for (int i = 0; i < ps.Count; i++)
                        for (int j = i + 1; j < ps.Count; j++)
                            if (!d.Alliances.Any(a => (a.A == ps[i] && a.B == ps[j]) || (a.A == ps[j] && a.B == ps[i])))
                                d.Alliances.Add(new AllianceSetup { A = ps[i], B = ps[j], Kind = "defensive", Since = since });
                    break;
                }
                case "truce":
                {
                    // A truce without an end date runs two more years from the start.
                    var two = new Date(start + 2 * 365);
                    string end = until.Length > 0 ? until : $"{two.Year}.{two.Month}.{two.Day}";
                    var ps = Tags(o["parties"]).Where(countries.Contains).Distinct().ToList();
                    for (int i = 0; i < ps.Count; i++)
                        for (int j = i + 1; j < ps.Count; j++)
                            if (trucePairs.Add(Pair(ps[i], ps[j]))) d.Truces.Add(new TruceSetup { A = ps[i], B = ps[j], Until = end });
                    break;
                }
                case "claim":
                    foreach (var c in Tags(o["claimant"])) foreach (var t in Tags(o["target"]))
                        if (countries.Contains(c) && countries.Contains(t) && c != t)
                        {
                            if (claimPairs.Add((c, t))) d.Claims.Add(new ClaimSetup { Claimant = c, Holder = t, Since = since });
                            else rep.Add($"diplomacy: claim {id}: {c} on {t} listed twice; kept the first");
                        }
                        else rep.Add($"diplomacy: claim {id}: {c} or {t} is missing (a lordship or off the map)");
                    break;
                default:
                    skipped[type] = skipped.GetValueOrDefault(type) + 1;
                    break;
            }
        }
        // Realms the gazetteer files under an overlord and no tie names.
        foreach (var p in gz.Polities.OrderBy(p => p.Tag, StringComparer.Ordinal))
            if (!string.IsNullOrEmpty(p.Overlord) && !overlordOf.ContainsKey(p.Tag) && countries.Contains(p.Tag))
                Homage(p.Overlord!, p.Tag, "", null, $"{p.Tag}'s overlord");
        rep.Add($"diplomacy: {d.Wars.Count} wars, {d.Homages.Count} homages, {d.Tributes.Count} tributes, {d.Alliances.Count} alliances, " +
                $"{d.Truces.Count} truces, {d.Claims.Count} claims; ties with no form in the game yet: " +
                string.Join(", ", skipped.Select(kv => $"{kv.Value} {kv.Key}")));
        return d;
    }

    static byte[] Wars(Gazetteer gz)
    {
        var arr = new JsonArray();
        foreach (var (region, node) in gz.Wars)
            arr.Add(new JsonObject { ["region"] = region, ["entries"] = JsonNode.Parse(node.ToJsonString()) });
        return Encoding.UTF8.GetBytes(
            "// Generated by earthgen history: wars, truces, alliances, tributary ties and claims in force on 1 January 1337, as each\n" +
            "// gazetteer region wrote them (src/*/wars_1337.json), with renamed tags applied. Not read by the game yet (see README).\n" +
            arr.ToJsonString(Pretty) + "\n");
    }

    static string PlaceholderTag(int r, HashSet<string> used)
    {
        for (int i = r; ; i += 677)
        {
            string t = i < 676 ? $"Q{(char)('A' + i / 26)}{(char)('A' + i % 26)}" : $"Q{(char)('A' + i / 676 % 26)}{(char)('A' + i / 26 % 26)}{(char)('A' + i % 26)}";
            if (used.Add(t)) return t;
        }
    }

    /// <summary>A stable colour from a tag: placeholders muted greys-browns, real polities saturated.</summary>
    static string TagColor(string tag, bool muted)
    {
        uint h = 2166136261;
        foreach (char c in tag) h = (h ^ c) * 16777619;
        double hue = h % 360, s = muted ? 0.12 + (h >> 9) % 10 / 100.0 : 0.45 + (h >> 9) % 25 / 100.0, v = muted ? 0.62 + (h >> 17) % 14 / 100.0 : 0.66 + (h >> 17) % 22 / 100.0;
        double cc = v * s, x = cc * (1 - Math.Abs(hue / 60 % 2 - 1)), m = v - cc;
        var (r, g, b) = (int)(hue / 60) switch { 0 => (cc, x, 0.0), 1 => (x, cc, 0.0), 2 => (0.0, cc, x), 3 => (0.0, x, cc), 4 => (x, 0.0, cc), _ => (cc, 0.0, x) };
        return $"#{(int)((r + m) * 255):x2}{(int)((g + m) * 255):x2}{(int)((b + m) * 255):x2}";
    }

    static string Slug(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c) && c < 128) sb.Append(char.ToLowerInvariant(c));
            else if (sb.Length > 0 && sb[^1] != '_') sb.Append('_');
        }
        return sb.ToString().Trim('_');
    }
}
