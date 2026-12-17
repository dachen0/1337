using System.Globalization;
using System.Text;
using Sim.Map;

namespace Sim.Generation.Earth;

/// <summary>
/// A first cut of the winds and currents of 1337 per sea zone, for the whole globe (docs/design/earth.md, "Seas"):
/// map/sea_climate.json, written by `earthgen geography` on a map that wraps. Sea data only: no system reads it yet
/// (what Sea.cs and SeaFleets.cs would need is in worlds/globe/README.md).
/// <para>Winds by belt, the belts moving with the sun (the thermal equator about 5 N in July, 3 S in January): the
/// doldrums, the trade winds (north-east and south-east), the horse latitudes, the westerlies (the roaring forties in
/// the south) and the polar easterlies; then the monsoons, which reverse with the season: the Arabian Sea and the Bay
/// of Bengal (north-east in winter, south-west in summer), the South China Sea and the western Pacific, the China Sea
/// and Japan (north-west winter monsoon, south-east summer), the Indonesian seas and northern Australia (north-west
/// monsoon in the southern summer) and the Gulf of Guinea (the harmattan, the south-west monsoon). Directions are the
/// compass bearing the wind blows FROM, strength 0-1.</para>
/// <para>Currents by belt and side of the ocean basin: the equatorial currents run west, with the counter-current
/// east at 4-9 N; at 20-40 degrees the western side of a basin carries a strong current poleward (the Gulf Stream,
/// the Kuroshio, the Brazil, East Australian and Agulhas currents) and the eastern side a weak one towards the equator
/// (the Canary, California, Humboldt, Benguela and West Australian currents); the westerly drift and the circumpolar
/// current run east; the North Indian Ocean's currents turn with the monsoon (the Somali current north in summer).
/// The side of the basin is read from the map: distance to land west and east along the zone's parallel. Directions
/// are the bearing the water flows TOWARDS, speed in knots.</para>
/// Sources: the general circulation as in any physical geography (e.g. A. N. Strahler, Physical Geography); the
/// monsoons and sailing seasons of the Indian Ocean in K. N. Chaudhuri, Trade and Civilisation in the Indian Ocean
/// (1985) ch. 6; currents' speeds rounded from the US Navy's Atlas of Pilot Charts (orders of magnitude only).
/// <para>With the sea data of src/map/seas.json (SeaInputs; §9.4): the wind of every month (the monsoon seas' from the
/// data, the turn of each monsoon its own months; elsewhere the belts moved month by month), the currents the data
/// gives instead of the rule (the Mozambique Channel), the ice of each month, each zone's named sea or ocean, and the
/// ports' shelter resolved to provinces (map/harbours.json).</para>
/// </summary>
public static class EarthSeaClimate
{
    public sealed class Zone
    {
        public int Id;
        public string Name = "";
        public double Lat, Lon;
        public (double? From, double Strength) WindJan, WindJul;
        public (double? To, double Knots) CurrentJan, CurrentJul;
        public bool Monsoon;
        public double LandWestKm, LandEastKm;
        /// <summary>With sea data: the wind of each month, the monsoon sea's and the data's current's names, the ice of
        /// each month (null: none), the zone's sea or ocean.</summary>
        public (double? From, double Strength)[]? Months;
        public string? MonsoonSea, CurrentName, Basin;
        public double[]? Ice;
    }

    public sealed class Harbour
    {
        public string Name = "", Source = "";
        public int Quality, Province = -1, Sea = -1;
        public double Km;
    }

    public static List<Zone> Build(MapData map, ISet<int> lakes, SeaInputs? sea = null)
    {
        var zones = new List<Zone>();
        if (!map.HasCoordinates) return zones;
        var land = new bool[map.Count];
        for (int p = 0; p < map.Count; p++) land[p] = !map.Provinces[p].Sea;
        for (int p = 0; p < map.Count; p++)
        {
            var pd = map.Provinces[p];
            if (!pd.Sea || lakes.Contains(p)) continue;
            double lat = pd.Lat!.Value, lon = pd.Lon!.Value;
            var z = new Zone { Id = p, Name = pd.Name, Lat = lat, Lon = lon };
            (z.LandWestKm, z.LandEastKm) = LandAlongParallel(map, land, pd.CenterX, pd.CenterY);
            z.WindJan = Wind(lat, lon, july: false, out bool mj);
            z.WindJul = Wind(lat, lon, july: true, out bool ml);
            z.Monsoon = mj || ml;
            z.CurrentJan = Current(lat, lon, z.LandWestKm, z.LandEastKm, july: false);
            z.CurrentJul = Current(lat, lon, z.LandWestKm, z.LandEastKm, july: true);
            if (sea != null) ApplySeaData(z, sea);
            zones.Add(z);
        }
        if (sea != null) NameOceans(map, zones, sea);
        return zones;
    }

    static void ApplySeaData(Zone z, SeaInputs sea)
    {
        double lat = z.Lat, lon = z.Lon;
        var m = sea.Monsoons.FirstOrDefault(x => SeaInputs.In(x.Box, lat, lon));
        z.Months = new (double? From, double Strength)[12];
        for (int k = 0; k < 12; k++)
            z.Months[k] = m != null ? (m.Months[k][0], m.Months[k][1]!.Value) : Belts(lat, ThermalEquator(k));
        z.MonsoonSea = m?.Name;
        z.Monsoon = m != null;
        z.WindJan = z.Months[0];
        z.WindJul = z.Months[6];
        var c = sea.Currents.FirstOrDefault(x => SeaInputs.In(x.Box, lat, lon));
        if (c != null)
        {
            z.CurrentName = c.Name;
            z.CurrentJan = (c.Jan[0], c.Jan[1]);
            z.CurrentJul = (c.Jul[0], c.Jul[1]);
        }
        z.Ice = sea.Ice.FirstOrDefault(x => SeaInputs.In(x.Box, lat, lon))?.Months;
        z.Basin = sea.Basins.FirstOrDefault(x => SeaInputs.In(x.Box, lat, lon))?.Name;
    }

    /// <summary>The thermal equator in month k (0 January): 3 S in January, 5 N in July.</summary>
    static double ThermalEquator(int k) => 1 - 4 * Math.Cos(2 * Math.PI * k / 12.0);

    /// <summary>
    /// A zone in no named sea takes the ocean whose seed point is nearest through the seas (great-circle steps between
    /// neighbouring zones' centres), North or South for the Atlantic and the Pacific by its latitude.
    /// </summary>
    static void NameOceans(MapData map, List<Zone> zones, SeaInputs sea)
    {
        if (sea.Oceans.Count == 0) return;
        var at = zones.ToDictionary(z => z.Id);
        var dist = new Dictionary<int, double>();
        var ocean = new Dictionary<int, string>();
        var pq = new PriorityQueue<int, double>();
        foreach (var o in sea.Oceans)
        {
            var seed = zones.OrderBy(z => MapData.GreatCircleKm(z.Lat, z.Lon, o.Lat, o.Lon)).ThenBy(z => z.Id).First();
            if (dist.ContainsKey(seed.Id)) continue;
            dist[seed.Id] = 0; ocean[seed.Id] = o.Name; pq.Enqueue(seed.Id, 0);
        }
        while (pq.TryDequeue(out int p, out double d))
        {
            if (d > dist[p]) continue;
            var zp = at[p];
            foreach (int q in map.Provinces[p].Neighbors)
            {
                if (!at.TryGetValue(q, out var zq)) continue;
                double nd = d + MapData.GreatCircleKm(zp.Lat, zp.Lon, zq.Lat, zq.Lon);
                if (dist.TryGetValue(q, out double old) && (old < nd || (old == nd && string.CompareOrdinal(ocean[q], ocean[p]) <= 0))) continue;
                dist[q] = nd; ocean[q] = ocean[p]; pq.Enqueue(q, nd);
            }
        }
        foreach (var z in zones)
        {
            if (z.Basin != null || !ocean.TryGetValue(z.Id, out var name)) continue;
            z.Basin = name is "Atlantic Ocean" or "Pacific Ocean" ? (z.Lat >= 0 ? "North " : "South ") + name : name;
        }
    }

    /// <summary>The ports of the sea data, each at the coastal land province nearest it, with the open sea zone beside
    /// that province nearest the port.</summary>
    public static List<Harbour> Harbours(MapData map, ISet<int> lakes, SeaInputs sea)
    {
        var res = new List<Harbour>();
        var coastal = Enumerable.Range(0, map.Count)
            .Where(p => !map.Provinces[p].Sea && map.Provinces[p].Lat != null && map.Provinces[p].Neighbors.Any(q => map.Provinces[q].Sea && !lakes.Contains(q)))
            .ToList();
        foreach (var h in sea.Harbours)
        {
            int best = coastal.OrderBy(p => MapData.GreatCircleKm(map.Provinces[p].Lat!.Value, map.Provinces[p].Lon!.Value, h.Lat, h.Lon)).ThenBy(p => p).FirstOrDefault(-1);
            if (best < 0) continue;
            var pd = map.Provinces[best];
            int seaZone = pd.Neighbors.Where(q => map.Provinces[q].Sea && !lakes.Contains(q))
                .OrderBy(q => MapData.GreatCircleKm(map.Provinces[q].Lat!.Value, map.Provinces[q].Lon!.Value, h.Lat, h.Lon)).ThenBy(q => q).First();
            res.Add(new Harbour { Name = h.Name, Quality = h.Quality, Source = h.Source, Province = best, Sea = seaZone,
                                  Km = MapData.GreatCircleKm(pd.Lat!.Value, pd.Lon!.Value, h.Lat, h.Lon) });
        }
        return res;
    }

    public static byte[] HarboursJson(MapData map, List<Harbour> harbours)
    {
        var ci = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append("// Generated by earthgen geography (EarthSeaClimate) from src/map/seas.json: the shelter of the ports of 1337 (quality 1 an\n");
        sb.Append("// open roadstead, 2 a harbour with limits, 3 a fine natural harbour), each at the coastal province nearest it, with the\n");
        sb.Append("// sea zone beside it; km: from the port to the province's centre. Read by no system yet.\n[\n");
        for (int k = 0; k < harbours.Count; k++)
        {
            var h = harbours[k];
            sb.Append(ci, $"  {{\"name\":{JsonString(h.Name)},\"province\":{h.Province},\"province_name\":{JsonString(map.Provinces[h.Province].Name)},\"sea\":{h.Sea},");
            sb.Append(ci, $"\"quality\":{h.Quality},\"km\":{Math.Round(h.Km)},\"source\":{JsonString(h.Source)}}}");
            sb.Append(k + 1 < harbours.Count ? ",\n" : "\n");
        }
        sb.Append("]\n");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    static string JsonString(string s) => System.Text.Json.JsonSerializer.Serialize(s);

    static (double? From, double Strength) Wind(double lat, double lon, bool july, out bool monsoon)
    {
        monsoon = false;
        // Monsoon regions first.
        bool In(double w, double e, double s, double n) => lon >= w && lon <= e && lat >= s && lat <= n;
        if (In(40, 100, -2, 26)) { monsoon = true; return july ? (225, 0.9) : (45, 0.6); }          // Arabian Sea, Bay of Bengal
        if (In(100, 125, 0, 24)) { monsoon = true; return july ? (205, 0.6) : (35, 0.8); }          // South China Sea
        if (In(117, 145, 24, 42)) { monsoon = true; return july ? (160, 0.5) : (320, 0.8); }        // East China Sea, Japan
        if (In(95, 150, -16, 0)) { monsoon = true; return july ? (120, 0.7) : (300, 0.6); }         // Indonesian seas, N Australia
        if (In(-20, 10, -2, 12)) { monsoon = true; return july ? (220, 0.6) : (40, 0.4); }          // Gulf of Guinea
        return Belts(lat, july ? 5 : -3);
    }

    /// <summary>The planetary belts, moved with the sun (eq: the thermal equator's latitude).</summary>
    static (double? From, double Strength) Belts(double lat, double eq)
    {
        double phi = lat - eq;
        double a = Math.Abs(phi);
        bool north = phi >= 0;
        if (a < 5) return (null, 0.2);                                           // doldrums
        if (a < 28) return (north ? 50 : 130, 0.75);                             // trade winds
        if (a < 35) return (null, 0.3);                                          // horse latitudes
        if (a < 60) return north ? (250, 0.8) : (290, 1.0);                      // westerlies; roaring forties
        return (north ? 70 : 110, 0.5);                                          // polar easterlies
    }

    static (double? To, double Knots) Current(double lat, double lon, double westKm, double eastKm, bool july)
    {
        bool In(double w, double e, double s, double n) => lon >= w && lon <= e && lat >= s && lat <= n;
        if (In(40, 100, 0, 26))
        {
            // North Indian Ocean: the Somali current and the monsoon drift turn with the wind.
            if (lon < 55 && lat < 12) return july ? (20, 2.5) : (200, 1.0);
            return july ? (90, 0.8) : (270, 0.6);
        }
        double a = Math.Abs(lat);
        bool north = lat >= 0;
        bool westSide = westKm < 1200 && eastKm > 2500, eastSide = eastKm < 1200 && westKm > 2500;
        if (lat >= 4 && lat <= 9 && !eastSide && !westSide) return (90, 0.5);   // equatorial counter-current
        if (a < 20)
        {
            if (westSide && a > 8) return (north ? 330 : 210, 0.8);             // turning poleward along the western shore
            return (270, 0.8);                                                   // equatorial currents
        }
        if (a < 40)
        {
            if (westSide) return (north ? 30 : 200, a < 30 ? 1.5 : 1.2);        // western boundary currents
            if (eastSide) return (north ? 200 : 340, 0.5);                       // eastern boundary currents
            return (null, 0.2);                                                  // mid-gyre
        }
        if (a < 60) return (north ? 70 : 90, north ? 0.4 : 0.6);                 // westerly drift; circumpolar current
        return (null, 0.2);
    }

    /// <summary>Km of water west and east of a point along its row before land (capped at 6,000 km; round the globe).</summary>
    static (double West, double East) LandAlongParallel(MapData map, bool[] land, int x0, int y)
    {
        int w = map.Width;
        double km = map.RowKmEW != null ? map.RowKmEW[y] : map.KmPerPixel;
        int max = (int)Math.Min(w, 6000 / Math.Max(0.01, km));
        double Run(int dir)
        {
            for (int k = 1; k < max; k++)
            {
                int x = x0 + dir * k;
                if (map.WrapsX) x = ((x % w) + w) % w;
                else if (x < 0 || x >= w) return 6000;
                if (land[map.Pixels[y * w + x]]) return k * km;
            }
            return 6000;
        }
        return (Run(-1), Run(1));
    }

    public static byte[] Json(List<Zone> zones)
    {
        var ci = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append("// Generated by earthgen geography (EarthSeaClimate): winds and currents of each sea zone in January and July, a first cut\n");
        sb.Append("// by belts and monsoons. wind: [bearing the wind blows FROM (null: variable), strength 0-1]; current: [bearing the water\n");
        sb.Append("// flows TOWARDS (null: none to speak of), knots]; monsoon: the wind reverses with the season; land_w_km/land_e_km:\n");
        sb.Append("// open water along the parallel (capped at 6000). With src/map/seas.json: months: the wind of each month, January to\n");
        sb.Append("// December; monsoon_sea; current_name: a current the data gives; ice: the share of sailing closed by ice each month;\n");
        sb.Append("// basin: the named sea or ocean. Read by sea passages (sim/Systems/SeaPassages.cs).\n[\n");
        string D(double? v) => v == null ? "null" : Math.Round(v.Value, 2).ToString(ci);
        for (int k = 0; k < zones.Count; k++)
        {
            var z = zones[k];
            sb.Append(ci, $"  {{\"id\":{z.Id},\"lat\":{Math.Round(z.Lat, 2)},\"lon\":{Math.Round(z.Lon, 2)},");
            sb.Append($"\"wind\":{{\"jan\":[{D(z.WindJan.From)},{D(z.WindJan.Strength)}],\"jul\":[{D(z.WindJul.From)},{D(z.WindJul.Strength)}]}},");
            sb.Append($"\"current\":{{\"jan\":[{D(z.CurrentJan.To)},{D(z.CurrentJan.Knots)}],\"jul\":[{D(z.CurrentJul.To)},{D(z.CurrentJul.Knots)}]}},");
            sb.Append(ci, $"\"monsoon\":{(z.Monsoon ? "true" : "false")},\"land_w_km\":{Math.Round(z.LandWestKm)},\"land_e_km\":{Math.Round(z.LandEastKm)}");
            if (z.Months != null) sb.Append(",\"months\":[" + string.Join(",", z.Months.Select(w => $"[{D(w.From)},{D(w.Strength)}]")) + "]");
            if (z.MonsoonSea != null) sb.Append(",\"monsoon_sea\":" + JsonString(z.MonsoonSea));
            if (z.CurrentName != null) sb.Append(",\"current_name\":" + JsonString(z.CurrentName));
            if (z.Ice != null) sb.Append(",\"ice\":[" + string.Join(",", z.Ice.Select(v => D(v))) + "]");
            if (z.Basin != null) sb.Append(",\"basin\":" + JsonString(z.Basin));
            sb.Append('}');
            sb.Append(k + 1 < zones.Count ? ",\n" : "\n");
        }
        sb.Append("]\n");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}
