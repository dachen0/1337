using System.Text.Json;
using Sim.Data;

namespace Sim.Map;

/// <summary>
/// Builds <see cref="MapData"/> from map/provinces.png (one unique RGB colour per province),
/// map/provinces.json (what each colour is) and the optional map/adjacencies.json (straits).
/// Adjacency, areas, coasts and label points are all derived here, so modders only edit the
/// bitmap and the definitions.
/// </summary>
public static class MapLoader
{
    public static MapData Load(IDataSource src, List<string> errors)
    {
        var map = new MapData();
        List<ProvinceDef>? defs;
        try
        {
            defs = JsonSerializer.Deserialize<List<ProvinceDef>>(src.ReadText("map/provinces.json"), Json.Data);
        }
        catch (Exception e)
        {
            errors.Add($"{src.Origin("map/provinces.json")}: {e.Message}");
            return map;
        }
        if (defs == null || defs.Count == 0) { errors.Add("map/provinces.json: no provinces"); return map; }
        if (defs.Count > ushort.MaxValue) { errors.Add("map/provinces.json: too many provinces (max 65535)"); return map; }

        var colorToId = new Dictionary<uint, int>();
        for (int i = 0; i < defs.Count; i++)
        {
            var d = defs[i];
            if (d.Id != i) errors.Add($"map/provinces.json: entry #{i} has id {d.Id}; ids must be 0..N-1 in order");
            try { d.Rgb = Json.ParseColor(d.Color); }
            catch (FormatException e) { errors.Add($"map/provinces.json: province {i}: {e.Message}"); continue; }
            if (!colorToId.TryAdd(d.Rgb, i)) errors.Add($"map/provinces.json: province {i} reuses colour {d.Color} of province {colorToId[d.Rgb]}");
        }
        map.Provinces = defs.ToArray();

        var bytes = src.ReadBytes("map/provinces.png");
        map.FileHash = Fnv64(bytes).ToString("x16");
        var img = Png.Decode(bytes);
        map.Hash = ContentHash(img.Width, img.Height, img.Channels, img.Pixels);
        if (img.Channels < 3) { errors.Add("map/provinces.png must be an RGB image"); return map; }
        int w = img.Width, h = img.Height, ch = img.Channels;
        map.Width = w; map.Height = h;
        var pixels = new ushort[w * h];
        var unknown = new HashSet<uint>();
        uint lastRgb = uint.MaxValue; int lastId = 0;
        var px = img.Pixels;
        for (int i = 0; i < w * h; i++)
        {
            int o = i * ch;
            uint rgb = ((uint)px[o] << 16) | ((uint)px[o + 1] << 8) | px[o + 2];
            if (rgb != lastRgb)
            {
                lastRgb = rgb;
                if (!colorToId.TryGetValue(rgb, out lastId)) { unknown.Add(rgb); lastId = 0; }
            }
            pixels[i] = (ushort)lastId;
        }
        if (unknown.Count > 0)
            errors.Add($"map/provinces.png has {unknown.Count} colour(s) not in provinces.json, e.g. " +
                       string.Join(", ", unknown.Take(8).Select(Json.ColorHex)));
        map.Pixels = pixels;

        int n = defs.Count;
        ReadProjection(src, map, errors);
        foreach (var d in defs) { d.MinX = int.MaxValue; d.MinY = int.MaxValue; d.MaxX = -1; d.MaxY = -1; }
        var pairs = new HashSet<long>();
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                int i = row + x;
                int id = pixels[i];
                var d = defs[id];
                d.Area++;
                if (x < d.MinX) d.MinX = x;
                if (x > d.MaxX) d.MaxX = x;
                if (y < d.MinY) d.MinY = y;
                if (y > d.MaxY) d.MaxY = y;
                if (x + 1 < w && pixels[i + 1] != id) AddPair(pairs, defs, id, pixels[i + 1]);
                if (y + 1 < h && pixels[i + w] != id) AddPair(pairs, defs, id, pixels[i + w]);
            }
            // A map that wraps east to west: the last column touches the first (no province spans the seam).
            if (map.WrapsX && pixels[row + w - 1] != pixels[row]) AddPair(pairs, defs, pixels[row + w - 1], pixels[row]);
        }
        if (map.RowKm2 != null)
        {
            // A map whose scale varies by row: each province's true area, summed row by row.
            var area = new double[n];
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                double k = map.RowKm2[y];
                for (int x = 0; x < w; x++) area[pixels[row + x]] += k;
            }
            map.TrueAreaKm2 = area;
        }
        // An island drawn larger than it is (a footprint that can be seen and clicked): its true area, not its pixels'.
        foreach (var d in defs)
        {
            if (d.AreaKm2 is not double a) continue;
            if (map.TrueAreaKm2 == null) { errors.Add($"map/provinces.json: province {d.Id} ({d.Name}) gives area_km2, which needs a map with a projection (map/projection.json)"); break; }
            if (!(a > 0)) errors.Add($"map/provinces.json: province {d.Id} ({d.Name}) has area_km2 {a}; it must be positive");
            else map.TrueAreaKm2[d.Id] = a;
        }

        if (src.Exists("map/adjacencies.json"))
        {
            try
            {
                map.Straits = JsonSerializer.Deserialize<List<AdjacencyDef>>(src.ReadText("map/adjacencies.json"), Json.Data) ?? new();
                foreach (var a in map.Straits)
                {
                    if (a.From < 0 || a.From >= n || a.To < 0 || a.To >= n || a.From == a.To)
                        errors.Add($"map/adjacencies.json: bad adjacency {a.From} -> {a.To}");
                    else pairs.Add(Key(a.From, a.To));
                }
            }
            catch (JsonException e) { errors.Add($"{src.Origin("map/adjacencies.json")}: {e.Message}"); }
        }

        var nb = new List<int>[n];
        for (int i = 0; i < n; i++) nb[i] = new List<int>();
        foreach (var k in pairs)
        {
            int a = (int)(k >> 16), b = (int)(k & 0xFFFF);
            nb[a].Add(b);
            nb[b].Add(a);
        }
        for (int i = 0; i < n; i++)
        {
            nb[i].Sort();
            defs[i].Neighbors = nb[i].ToArray();
            if (defs[i].Area == 0) errors.Add($"province {i} ({defs[i].Name}) has no pixels in map/provinces.png");
        }

        ComputeCenters(map);
        int withCoords = defs.Count(d => d.Lat != null && d.Lon != null);
        if (withCoords > 0 && withCoords < defs.Count) errors.Add($"map/provinces.json: {withCoords} of {defs.Count} provinces have lat/lon; give them for all or none");
        map.HasCoordinates = withCoords == defs.Count;
        var land = defs.Where(d => !d.Sea && d.Area > 0).ToList();
        map.MeanLandArea = land.Count > 0 ? land.Average(d => map.AreaUnits(d.Id)) : 1;
        if (errors.Count == 0) GeographyLoader.Load(src, map, errors);
        return map;
    }

    /// <summary>
    /// What map/projection.json (written by earthgen) says the loader needs: whether the map wraps east to west and
    /// where its seam is, and on Miller's cylindrical projection (the whole globe) the true size of a pixel in each
    /// row (<see cref="MapData.RowKm2"/>). Other projections (the stage-1 conic) keep pixels counting alike.
    /// </summary>
    static void ReadProjection(IDataSource src, MapData map, List<string> errors)
    {
        if (!src.Exists("map/projection.json")) return;
        try
        {
            using var doc = JsonDocument.Parse(src.ReadText("map/projection.json"), Json.Doc);
            var root = doc.RootElement;
            map.WrapsX = root.TryGetProperty("wraps", out var v) && v.ValueKind == JsonValueKind.True;
            if (root.TryGetProperty("seam_lon", out var seam) && seam.ValueKind == JsonValueKind.Number) map.SeamLon = seam.GetDouble();
            if (!root.TryGetProperty("projection", out var pr) || pr.GetString() != "miller_cylindrical") return;
            double r = root.GetProperty("radius_km").GetDouble(), kmpp = root.GetProperty("km_per_pixel").GetDouble();
            double yMax = root.GetProperty("y_max_km").GetDouble();
            int h = map.Height;
            map.RowKm2 = new double[h]; map.RowKmEW = new double[h]; map.RowKmNS = new double[h];
            for (int y = 0; y < h; y++)
            {
                // Miller: y = 1.25 ln tan(pi/4 + 0.4 phi), so phi = 2.5 atan(e^(0.8 y)) - 0.625 pi; a pixel spans
                // kmpp cos(phi) east-west and kmpp cos(0.8 phi) north-south.
                double ym = (yMax - (y + 0.5) * kmpp) / r;
                double phi = 2.5 * Math.Atan(Math.Exp(0.8 * ym)) - 0.625 * Math.PI;
                map.RowKmEW[y] = kmpp * Math.Cos(phi);
                map.RowKmNS[y] = kmpp * Math.Cos(0.8 * phi);
                map.RowKm2[y] = map.RowKmEW[y] * map.RowKmNS[y];
            }
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            errors.Add($"{src.Origin("map/projection.json")}: {e.Message}");
        }
    }

    static long Key(int a, int b) => a < b ? ((long)a << 16) | (uint)b : ((long)b << 16) | (uint)a;

    static void AddPair(HashSet<long> pairs, List<ProvinceDef> defs, int a, int b)
    {
        pairs.Add(Key(a, b));
        if (defs[a].Sea != defs[b].Sea)
        {
            if (!defs[a].Sea) defs[a].Coastal = true;
            if (!defs[b].Sea) defs[b].Coastal = true;
        }
    }

    /// <summary>Chamfer distance transform to the nearest province border; each province's centre is its deepest pixel.</summary>
    static void ComputeCenters(MapData map)
    {
        int w = map.Width, h = map.Height;
        var p = map.Pixels;
        var d = new int[w * h];
        const int Inf = int.MaxValue / 4;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x, id = p[i];
                bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1
                            || p[i - 1] != id || p[i + 1] != id || p[i - w] != id || p[i + w] != id;
                d[i] = edge ? 0 : Inf;
            }
        for (int y = 1; y < h; y++)
            for (int x = 1; x < w - 1; x++)
            {
                int i = y * w + x;
                int v = d[i];
                if (v == 0) continue;
                v = Math.Min(v, d[i - 1] + 3);
                v = Math.Min(v, d[i - w] + 3);
                v = Math.Min(v, d[i - w - 1] + 4);
                v = Math.Min(v, d[i - w + 1] + 4);
                d[i] = v;
            }
        for (int y = h - 2; y >= 0; y--)
            for (int x = w - 2; x >= 1; x--)
            {
                int i = y * w + x;
                int v = d[i];
                if (v == 0) continue;
                v = Math.Min(v, d[i + 1] + 3);
                v = Math.Min(v, d[i + w] + 3);
                v = Math.Min(v, d[i + w + 1] + 4);
                v = Math.Min(v, d[i + w - 1] + 4);
                d[i] = v;
            }
        var best = new int[map.Count];
        Array.Fill(best, -1);
        for (int i = 0; i < w * h; i++)
        {
            int id = p[i];
            if (best[id] < 0 || d[i] > d[best[id]]) best[id] = i;
        }
        for (int id = 0; id < map.Count; id++)
        {
            var pd = map.Provinces[id];
            if (best[id] < 0) continue;
            pd.CenterX = best[id] % w;
            pd.CenterY = best[id] / w;
        }
    }

    /// <summary>The bitmap's identity (<see cref="MapData.Hash"/>): FNV-1a over width, height, channels and the
    /// decoded pixels. The same picture gives the same hash however the file was compressed or re-saved.</summary>
    public static string ContentHash(int width, int height, int channels, byte[] pixels)
    {
        ulong hash = 14695981039346656037UL;
        void Mix(int v) { for (int i = 0; i < 4; i++) { hash ^= (byte)(v >> (8 * i)); hash *= 1099511628211UL; } }
        Mix(width); Mix(height); Mix(channels);
        foreach (var b in pixels) { hash ^= b; hash *= 1099511628211UL; }
        return hash.ToString("x16");
    }

    /// <summary>Both identities of a provinces.png: its content hash and the older hash of the file's bytes.</summary>
    public static (string Content, string File) Hashes(byte[] png)
    {
        var img = Png.Decode(png);
        return (ContentHash(img.Width, img.Height, img.Channels, img.Pixels), Fnv64(png).ToString("x16"));
    }

    public static ulong Fnv64(byte[] data)
    {
        ulong hash = 14695981039346656037UL;
        foreach (var b in data) { hash ^= b; hash *= 1099511628211UL; }
        return hash;
    }
}
