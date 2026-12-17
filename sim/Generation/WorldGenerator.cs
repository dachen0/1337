using System.Diagnostics;
using System.Text.Json;
using Sim.Data;
using Sim.Map;

namespace Sim.Generation;

public sealed class WorldGenOptions
{
    public int Seed = 1337;
    public int Width = 6144;
    public int Height = 3072;
    public int LandProvinces = 3500;
    public int SeaZones = 450;
    public int Countries = 160;
    public int Cultures = 42;
    public int Religions = 5;
    public double LandFraction = 0.38;
    public string StartDate = "1337.1.1";
}

public sealed class WorldGenResult
{
    /// <summary>Generated files by data-relative path (map/..., common/..., history/...).</summary>
    public readonly Dictionary<string, byte[]> Files = new();
    public string Summary = "";
}

/// <summary>
/// Generates a fictional world: continents from fractal noise, provinces grown from evenly spaced
/// seeds (borders bend along noise and mountain ridges), straits between nearby landmasses, then
/// terrain, goods, pops, cultures, religions and countries. Output is ordinary moddable data files,
/// so a hand-made map can replace it later without code changes.
/// The ids used here (terrain, goods, pop classes) must exist in data/common.
/// </summary>
public static class WorldGenerator
{
    // id, weight
    static readonly Dictionary<string, (string Goods, int Weight)[]> GoodsByTerrain = new()
    {
        ["plains"] = new[] { ("grain", 5), ("livestock", 3), ("wool", 2), ("horses", 1) },
        ["farmland"] = new[] { ("grain", 6), ("wine", 2), ("livestock", 1) },
        ["forest"] = new[] { ("wood", 6), ("furs", 2), ("livestock", 1) },
        ["hills"] = new[] { ("wool", 3), ("iron", 2), ("wine", 2), ("copper", 1) },
        ["mountains"] = new[] { ("iron", 3), ("copper", 2), ("gold", 1), ("salt", 1) },
        ["marsh"] = new[] { ("fish", 3), ("salt", 2), ("livestock", 1) },
        ["desert"] = new[] { ("salt", 3), ("spices", 2), ("livestock", 1) },
        ["tundra"] = new[] { ("furs", 4), ("fish", 2), ("wood", 1) },
    };

    // thousands of people for a province of average size
    static readonly Dictionary<string, (double Min, double Max)> PopByTerrain = new()
    {
        ["plains"] = (9, 16), ["farmland"] = (14, 24), ["forest"] = (5, 9), ["hills"] = (5, 9),
        ["mountains"] = (2, 4), ["marsh"] = (3, 6), ["desert"] = (1, 3), ["tundra"] = (1, 2.5),
    };

    static readonly string[] ReligionNames =
    {
        "Solar Rite", "Old Faith", "Ashen Creed", "Tidewalkers", "Covenant of Stars",
        "Verdant Path", "Hollow Church", "Ninefold Way",
    };

    public static WorldGenResult Generate(WorldGenOptions o, Action<string>? log = null)
    {
        log ??= _ => { };
        var clock = Stopwatch.StartNew();
        void Step(string what) => log($"[{clock.Elapsed.TotalSeconds,5:F1}s] {what}");
        int W = o.Width, H = o.Height, N = W * H;
        ulong seed = (ulong)o.Seed * 0x9E3779B97F4A7C15UL + 12345;
        var rng = new Rng(seed);

        // ---------------------------------------------------------------- elevation
        Step("Elevation");
        var nShape = new Perlin(seed + 1);
        var nWarpX = new Perlin(seed + 2);
        var nWarpY = new Perlin(seed + 3);
        var nRidge = new Perlin(seed + 4);
        var nWiggle = new Perlin(seed + 5);
        var nMoist = new Perlin(seed + 6);
        var elev = new float[N];
        var wiggle = new float[N];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                double u = x / (double)H, v = y / (double)H;
                double qx = nWarpX.Fbm(u * 1.6 + 3.1, v * 1.6 + 7.7, 4);
                double qy = nWarpY.Fbm(u * 1.6 + 11.3, v * 1.6 + 2.9, 4);
                double e = nShape.Fbm(u * 2.3 + qx * 0.9, v * 2.3 + qy * 0.9, 8);
                double r = 1 - Math.Abs(nRidge.Fbm(u * 3.2 + qx * 0.4, v * 3.2 + qy * 0.4, 5));
                e += 0.16 * r * r * r * r;
                double ex = Math.Min(x, W - 1 - x) / (double)W, ey = Math.Min(y, H - 1 - y) / (double)H;
                double edge = Math.Min(ex * 2.0, ey);
                e -= 0.5 * (1 - SmoothStep(0, 0.09, edge));
                elev[y * W + x] = (float)e;
                wiggle[y * W + x] = (float)Math.Clamp(0.5 + 0.9 * nWiggle.Fbm(x / 42.0, y / 42.0, 3), 0, 1);
            }
        });
        var sample = new List<float>(N / 13 + 1);
        for (int i = 0; i < N; i += 13) sample.Add(elev[i]);
        sample.Sort();
        float sea = sample[(int)((1 - o.LandFraction) * (sample.Count - 1))];
        float maxE = sample[^1], minE = sample[0];
        var land = new bool[N];
        for (int i = 0; i < N; i++) land[i] = elev[i] > sea;

        // ---------------------------------------------------------------- coast cleanup
        Step("Coastline cleanup");
        double avgLandProv = N * o.LandFraction / o.LandProvinces;
        int minIsland = (int)Math.Max(60, avgLandProv * 0.45);
        int minLake = (int)Math.Max(200, avgLandProv * 2.5);
        var comp = LabelComponents(land, W, H, out var compSize, out var compLand, out var compEdge);
        for (int i = 0; i < N; i++)
        {
            int c = comp[i];
            if (compLand[c] && compSize[c] < minIsland) land[i] = false;
            else if (!compLand[c] && !compEdge[c] && compSize[c] < minLake) land[i] = true;
        }
        comp = LabelComponents(land, W, H, out compSize, out compLand, out compEdge);
        int landArea = 0;
        for (int i = 0; i < N; i++) if (land[i]) landArea++;

        // ---------------------------------------------------------------- province seeds
        Step("Province seeds");
        var landSeeds = JitterSeeds(land, true, W, H, o.LandProvinces, landArea, rng);
        var seaSeeds = JitterSeeds(land, false, W, H, o.SeaZones, N - landArea, rng);
        EnsureSeedPerComponent(comp, compSize, compLand, landSeeds, seaSeeds, W, H);

        // ---------------------------------------------------------------- grow provinces
        Step($"Growing {landSeeds.Count} land provinces and {seaSeeds.Count} sea zones");
        var cost = new byte[N];
        for (int i = 0; i < N; i++)
        {
            if (land[i])
            {
                double en = Math.Clamp((elev[i] - sea) / (maxE - sea), 0, 1);
                cost[i] = (byte)(10 + wiggle[i] * 30 + Math.Max(0, en - 0.45) * 2 * 50);
            }
            else cost[i] = (byte)(10 + wiggle[i] * 12);
        }
        var seeds = new List<int>(landSeeds);
        seeds.AddRange(seaSeeds);
        var label = GrowRegions(W, H, land, seeds, cost);
        label = MergeSmallRegions(label, land, W, H, seeds.Count, (int)(avgLandProv * 0.15), (int)(avgLandProv * 0.6));

        // compact: land first, then sea, in seed order
        var areaByLabel = new int[seeds.Count];
        foreach (int l in label) areaByLabel[l]++;
        var remap = new int[seeds.Count];
        Array.Fill(remap, -1);
        int nextId = 0;
        for (int l = 0; l < seeds.Count; l++) if (areaByLabel[l] > 0 && land[seeds[l]]) remap[l] = nextId++;
        int landCount = nextId;
        for (int l = 0; l < seeds.Count; l++) if (areaByLabel[l] > 0 && !land[seeds[l]]) remap[l] = nextId++;
        int total = nextId;
        for (int i = 0; i < N; i++) label[i] = remap[label[i]];

        // ---------------------------------------------------------------- province stats
        Step("Province statistics");
        var area = new int[total];
        var sumX = new double[total];
        var sumY = new double[total];
        var sumE = new double[total];
        var coastal = new bool[total];
        var provComp = new int[total];
        var pairs = new HashSet<long>();
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x, p = label[i];
                area[p]++; sumX[p] += x; sumY[p] += y;
                sumE[p] += Math.Clamp((elev[i] - sea) / (maxE - sea), 0, 1);
                provComp[p] = comp[i];
                if (x + 1 < W && label[i + 1] != p) AddPair(i + 1);
                if (y + 1 < H && label[i + W] != p) AddPair(i + W);

                void AddPair(int j)
                {
                    int q = label[j];
                    pairs.Add(p < q ? ((long)p << 20) | (uint)q : ((long)q << 20) | (uint)p);
                    if (land[i] != land[j]) { if (land[i]) coastal[p] = true; else coastal[q] = true; }
                }
            }
        }

        // ---------------------------------------------------------------- straits
        Step("Straits");
        var straits = FindStraits(W, H, land, label, provComp, 34);
        var adj = new List<int>[landCount];
        for (int i = 0; i < landCount; i++) adj[i] = new List<int>();
        foreach (var k in pairs)
        {
            int a = (int)(k >> 20), b = (int)(k & 0xFFFFF);
            if (a < landCount && b < landCount) { adj[a].Add(b); adj[b].Add(a); }
        }
        foreach (var s in straits) { adj[s.From].Add(s.To); adj[s.To].Add(s.From); }
        foreach (var l in adj) l.Sort();

        // ---------------------------------------------------------------- terrain & goods
        Step("Terrain and goods");
        var terrain = new string[total];
        var goods = new string?[total];
        var elevRank = Rank(Enumerable.Range(0, landCount).Select(p => sumE[p] / area[p]).ToArray());
        var moisture = new double[landCount];
        for (int p = 0; p < landCount; p++)
            moisture[p] = nMoist.Fbm(sumX[p] / area[p] / H * 3.0, sumY[p] / area[p] / H * 3.0, 4);
        var moistRank = Rank(moisture);
        for (int p = 0; p < landCount; p++)
        {
            double lat = sumY[p] / area[p] / H;
            double temp = 1 - Math.Abs(lat - 0.5) * 2 - (sumE[p] / area[p]) * 0.4;
            double er = elevRank[p], mr = moistRank[p];
            string t;
            if (er > 0.93) t = "mountains";
            else if (er > 0.80) t = "hills";
            else if (temp < 0.16) t = "tundra";
            else if (mr < 0.13 && temp > 0.45) t = "desert";
            else if (mr > 0.93 && er < 0.45) t = "marsh";
            else if (mr > 0.62) t = "forest";
            else if (mr > 0.38 && (coastal[p] || rng.Chance(0.35))) t = "farmland";
            else t = "plains";
            terrain[p] = t;
            if (coastal[p] && t != "desert" && rng.Chance(0.2)) goods[p] = "fish";
            else goods[p] = WeightedPick(rng, GoodsByTerrain[t]);
        }
        for (int p = landCount; p < total; p++) terrain[p] = "sea";

        // ---------------------------------------------------------------- cultures & religions
        Step("Cultures and religions");
        var centers = Enumerable.Range(0, landCount).Select(p => (X: sumX[p] / area[p], Y: sumY[p] / area[p])).ToArray();
        var cultureOf = GrowPartition(adj, centers, Math.Min(o.Cultures, landCount), rng, _ => 1.0, int.MaxValue);
        int nCultures = cultureOf.Max() + 1;
        var religionOf = GrowPartition(adj, centers, Math.Min(Math.Min(o.Religions, ReligionNames.Length), landCount), rng, _ => rng.Range(0.6, 1.6), int.MaxValue, islandsJoinNearest: true);
        int nReligions = religionOf.Max() + 1;

        var styles = new NameStyle[nCultures];
        var names = new UniqueNames();
        var cultureIds = new string[nCultures];
        var cultureDefs = new Dictionary<string, CultureDef>();
        string[] demonyms = { "ian", "ic", "ese", "ish", "i", "an" };
        for (int c = 0; c < nCultures; c++)
        {
            styles[c] = new NameStyle(rng);
            var cn = names.Get(rng, () => styles[c].Make(rng, 1, 2) + rng.Pick(demonyms));
            cultureIds[c] = MakeId(cn, cultureDefs.Keys);
            cultureDefs[cultureIds[c]] = new CultureDef { Name = cn, Color = Json.ColorHex(Hsv(c * 0.61803 % 1, rng.Range(0.35, 0.6), rng.Range(0.6, 0.9))) };
        }
        var religionIds = new string[nReligions];
        var religionDefs = new Dictionary<string, ReligionDef>();
        var relNames = ReligionNames.ToList();
        rng.Shuffle(relNames);
        for (int r = 0; r < nReligions; r++)
        {
            religionIds[r] = MakeId(relNames[r], religionDefs.Keys);
            religionDefs[religionIds[r]] = new ReligionDef { Name = relNames[r], Color = Json.ColorHex(Hsv((r * 0.2 + 0.05) % 1, 0.55, 0.85)) };
        }

        // ---------------------------------------------------------------- province names
        var provNames = new string[total];
        for (int p = 0; p < landCount; p++) provNames[p] = names.Get(rng, () => styles[cultureOf[p]].Make(rng));
        for (int p = landCount; p < total; p++)
        {
            // Name sea zones after a nearby coast's culture where possible.
            int coastProv = -1;
            foreach (var k in pairs)
            {
                int a = (int)(k >> 20), b = (int)(k & 0xFFFFF);
                if (a == p && b < landCount) { coastProv = b; break; }
                if (b == p && a < landCount) { coastProv = a; break; }
            }
            var style = coastProv >= 0 ? styles[cultureOf[coastProv]] : styles[rng.Next(nCultures)];
            string[] patterns = coastProv >= 0
                ? new[] { "Gulf of {0}", "{0} Sea", "Bay of {0}", "{0} Sound", "{0} Strait" }
                : new[] { "{0} Ocean", "{0} Deep", "Sea of {0}" };
            provNames[p] = names.Get(rng, () => rng.Pick(patterns).Replace("{0}", style.Make(rng, 2, 2)));
        }

        // ---------------------------------------------------------------- pops
        Step("Population");
        var popSetups = new List<ProvinceSetup>();
        var totalPop = new double[landCount];
        for (int p = 0; p < landCount; p++)
        {
            var (mn, mx) = PopByTerrain[terrain[p]];
            double size = rng.Range(mn, mx) * Math.Clamp(area[p] / avgLandProv, 0.5, 1.8);
            totalPop[p] = size;
            string cul = cultureIds[cultureOf[p]], rel = religionIds[religionOf[p]];
            double burgherShare = 0.06 + (coastal[p] ? 0.04 : 0) + (terrain[p] == "farmland" ? 0.02 : 0);
            double peasants = size * (1 - 0.015 - 0.02 - burgherShare);
            var ps = new ProvinceSetup { Id = p };
            ps.Pops.Add(new PopSetup { Class = "nobles", Culture = cul, Religion = rel, Size = R3(size * 0.015) });
            ps.Pops.Add(new PopSetup { Class = "clergy", Culture = cul, Religion = rel, Size = R3(size * 0.02) });
            ps.Pops.Add(new PopSetup { Class = "burghers", Culture = cul, Religion = rel, Size = R3(size * burgherShare) });
            // Minorities near cultural and religious borders.
            double minorityCul = 0, minorityRel = 0;
            string? otherCul = null, otherRel = null;
            foreach (int n in adj[p])
            {
                if (otherCul == null && cultureOf[n] != cultureOf[p] && rng.Chance(0.5)) otherCul = cultureIds[cultureOf[n]];
                if (otherRel == null && religionOf[n] != religionOf[p] && rng.Chance(0.4)) otherRel = religionIds[religionOf[n]];
            }
            if (otherCul != null) minorityCul = peasants * rng.Range(0.1, 0.3);
            if (otherRel != null) minorityRel = peasants * rng.Range(0.08, 0.25);
            ps.Pops.Add(new PopSetup { Class = "peasants", Culture = cul, Religion = rel, Size = R3(peasants - minorityCul - minorityRel) });
            if (otherCul != null) ps.Pops.Add(new PopSetup { Class = "peasants", Culture = otherCul, Religion = rel, Size = R3(minorityCul) });
            if (otherRel != null) ps.Pops.Add(new PopSetup { Class = "peasants", Culture = cul, Religion = otherRel, Size = R3(minorityRel) });
            popSetups.Add(ps);
        }

        // ---------------------------------------------------------------- countries
        Step("Countries");
        int nCountries = Math.Min(o.Countries, landCount);
        var weights = new double[nCountries];
        var ownerOf = GrowPartition(adj, centers, nCountries, rng, i => weights[i] = Math.Exp(rng.Gaussian() * 0.8), Math.Max(4, landCount * 6 / 100));
        int countryCount = ownerOf.Max() + 1;
        var countryProvs = new List<int>[countryCount];
        for (int c = 0; c < countryCount; c++) countryProvs[c] = new List<int>();
        for (int p = 0; p < landCount; p++) countryProvs[ownerOf[p]].Add(p);

        var countries = new List<CountrySetup>();
        var tags = new HashSet<string>();
        var colors = new uint[countryCount];
        for (int c = 0; c < countryCount; c++)
        {
            var provs = countryProvs[c];
            int capital = provs.OrderByDescending(p => totalPop[p]).First();
            int cul = cultureOf[capital];
            string[] suffixes = { "ia", "ar", "en", "or", "and", "eth", "ium", "os", "ora", "esh" };
            var name = names.Get(rng, () => styles[cul].Make(rng, 1, 2) + (rng.Chance(0.6) ? rng.Pick(suffixes) : ""));
            string tag = MakeTag(name, tags, rng);
            // Pick a colour that stands out from already-coloured neighbours.
            var neighborColors = new List<uint>();
            foreach (int p in provs)
                foreach (int n in adj[p])
                    if (ownerOf[n] < c && ownerOf[n] != c) neighborColors.Add(colors[ownerOf[n]]);
            uint best = 0; double bestD = -1;
            // Take the first random colour that is distinct enough from the neighbours, so the palette
            // stays varied instead of drifting to the most extreme colours. Purples are drawn less often.
            for (int k = 0; k < 40; k++)
            {
                double hue = rng.NextDouble();
                if (hue > 0.72 && hue < 0.94 && rng.Chance(0.6)) hue = rng.NextDouble() * 0.72;
                uint cand = Hsv(hue, rng.Range(0.28, 0.55), rng.Range(0.62, 0.9));
                double d = neighborColors.Count == 0 ? 1e9 : neighborColors.Min(nc => ColorDist(cand, nc));
                if (d > bestD) { bestD = d; best = cand; }
                if (d >= 150) break;
            }
            colors[c] = best;
            double manpower = 0;
            foreach (int p in provs) manpower += totalPop[p] * 0.9 * 60;
            int regiments = Math.Max(1, (int)Math.Round(manpower * 0.45 / 1000));
            // Two draws that once gave each country a fixed temperament (aggressiveness, builder), removed by the
            // structures work (docs/design/structures.md): still drawn so generated worlds stay as they were.
            rng.Range(0.5, 1.5);
            rng.Range(0.5, 1.5);
            countries.Add(new CountrySetup
            {
                Tag = tag,
                Name = name,
                Color = Json.ColorHex(best),
                Capital = capital,
                Culture = cultureIds[cul],
                Religion = religionIds[religionOf[capital]],
                Treasury = 25 + 3 * provs.Count,
                Provinces = provs,
                Armies = new List<ArmySetup> { new() { Location = capital, Regiments = regiments } },
            });
            popSetups[capital].Buildings.Add("marketplace");
        }

        // ---------------------------------------------------------------- outputs
        Step("Writing images");
        var provColors = new uint[total];
        var usedColors = new HashSet<uint> { 0 };
        for (int p = 0; p < total; p++)
        {
            uint c;
            do { c = (uint)(rng.NextU64() & 0xFFFFFF); } while (!usedColors.Add(c) || c < 0x101010);
            provColors[p] = c;
        }
        var rgb = new byte[N * 3];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                uint c = provColors[label[i]];
                rgb[i * 3] = (byte)(c >> 16); rgb[i * 3 + 1] = (byte)(c >> 8); rgb[i * 3 + 2] = (byte)c;
            }
        });
        var result = new WorldGenResult();
        result.Files["map/provinces.png"] = Png.Encode(W, H, 3, rgb);

        int hw = W / 2, hh = H / 2;
        var height = new byte[hw * hh];
        const double seaByte = 100;
        Parallel.For(0, hh, y =>
        {
            for (int x = 0; x < hw; x++)
            {
                double e = 0;
                for (int dy = 0; dy < 2; dy++) for (int dx = 0; dx < 2; dx++) e += elev[(y * 2 + dy) * W + x * 2 + dx];
                e /= 4;
                double v = e > sea ? seaByte + 1 + (e - sea) / (maxE - sea) * (254 - seaByte) : (e - minE) / (sea - minE) * seaByte;
                height[y * hw + x] = (byte)Math.Clamp(v, 0, 255);
            }
        });
        result.Files["map/heightmap.png"] = Png.Encode(hw, hh, 1, height);

        Step("Writing data files");
        var provDefs = new List<ProvinceDef>();
        for (int p = 0; p < total; p++)
            provDefs.Add(new ProvinceDef { Id = p, Name = provNames[p], Color = Json.ColorHex(provColors[p]), Sea = p >= landCount, Terrain = terrain[p], Goods = goods[p] });
        result.Files["map/provinces.json"] = JsonSerializer.SerializeToUtf8Bytes(provDefs, Json.DataWrite);
        result.Files["map/adjacencies.json"] = JsonSerializer.SerializeToUtf8Bytes(straits, Json.DataWrite);
        result.Files["common/cultures/00_cultures.json"] = JsonSerializer.SerializeToUtf8Bytes(cultureDefs, Json.DataWrite);
        result.Files["common/religions/00_religions.json"] = JsonSerializer.SerializeToUtf8Bytes(religionDefs, Json.DataWrite);
        var scenario = new ScenarioDef { StartDate = o.StartDate, Countries = countries, Provinces = popSetups };
        result.Files["history/setup.json"] = JsonSerializer.SerializeToUtf8Bytes(scenario, Json.DataWrite);

        result.Summary = $"{W}x{H} map, {landCount} land provinces, {total - landCount} sea zones, {straits.Count} straits, " +
                         $"{countryCount} countries, {nCultures} cultures, {nReligions} religions, seed {o.Seed}";
        Step("Done: " + result.Summary);
        return result;
    }

    // ==================================================================== helpers

    static double SmoothStep(double a, double b, double x)
    {
        double t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    static double R3(double v) => Math.Round(Math.Max(0, v), 3);

    static int[] LabelComponents(bool[] mask, int W, int H, out List<int> sizes, out List<bool> isLand, out List<bool> touchesEdge)
    {
        int N = W * H;
        var comp = new int[N];
        Array.Fill(comp, -1);
        var queue = new int[N];
        sizes = new List<int>(); isLand = new List<bool>(); touchesEdge = new List<bool>();
        for (int s = 0; s < N; s++)
        {
            if (comp[s] >= 0) continue;
            bool type = mask[s];
            int id = sizes.Count, head = 0, tail = 0, size = 0;
            bool edge = false;
            queue[tail++] = s; comp[s] = id;
            while (head < tail)
            {
                int i = queue[head++];
                size++;
                int x = i % W, y = i / W;
                if (x == 0 || y == 0 || x == W - 1 || y == H - 1) edge = true;
                if (x > 0 && comp[i - 1] < 0 && mask[i - 1] == type) { comp[i - 1] = id; queue[tail++] = i - 1; }
                if (x < W - 1 && comp[i + 1] < 0 && mask[i + 1] == type) { comp[i + 1] = id; queue[tail++] = i + 1; }
                if (y > 0 && comp[i - W] < 0 && mask[i - W] == type) { comp[i - W] = id; queue[tail++] = i - W; }
                if (y < H - 1 && comp[i + W] < 0 && mask[i + W] == type) { comp[i + W] = id; queue[tail++] = i + W; }
            }
            sizes.Add(size); isLand.Add(type); touchesEdge.Add(edge);
        }
        return comp;
    }

    /// <summary>Roughly evenly spaced seeds (one jittered point per grid cell), tuned to hit the target count.</summary>
    static List<int> JitterSeeds(bool[] mask, bool want, int W, int H, int target, double area, Rng rng)
    {
        double s = Math.Sqrt(area / Math.Max(1, target));
        var seeds = new List<int>();
        ulong baseState = rng.NextU64();
        for (int attempt = 0; attempt < 8; attempt++)
        {
            seeds.Clear();
            var r = new Rng(baseState + (ulong)attempt);
            for (double gy = 0; gy < H; gy += s)
                for (double gx = 0; gx < W; gx += s)
                {
                    int x = (int)(gx + s * (0.15 + 0.7 * r.NextDouble()));
                    int y = (int)(gy + s * (0.15 + 0.7 * r.NextDouble()));
                    if (x >= W || y >= H) continue;
                    int i = y * W + x;
                    if (mask[i] == want) seeds.Add(i);
                }
            double ratio = seeds.Count / (double)Math.Max(1, target);
            if (Math.Abs(ratio - 1) < 0.015) break;
            s *= Math.Sqrt(ratio);
        }
        return seeds;
    }

    static void EnsureSeedPerComponent(int[] comp, List<int> compSize, List<bool> compLand, List<int> landSeeds, List<int> seaSeeds, int W, int H)
    {
        int nComp = compSize.Count;
        var has = new bool[nComp];
        foreach (int s in landSeeds) has[comp[s]] = true;
        foreach (int s in seaSeeds) has[comp[s]] = true;
        var sumX = new double[nComp];
        var sumY = new double[nComp];
        for (int i = 0; i < comp.Length; i++) { sumX[comp[i]] += i % W; sumY[comp[i]] += i / W; }
        var best = new int[nComp];
        var bestD = new double[nComp];
        Array.Fill(best, -1);
        for (int i = 0; i < comp.Length; i++)
        {
            int c = comp[i];
            if (has[c]) continue;
            double cx = sumX[c] / compSize[c], cy = sumY[c] / compSize[c];
            double d = (i % W - cx) * (i % W - cx) + (i / W - cy) * (i / W - cy);
            if (best[c] < 0 || d < bestD[c]) { best[c] = i; bestD[c] = d; }
        }
        for (int c = 0; c < nComp; c++)
            if (!has[c] && best[c] >= 0) (compLand[c] ? landSeeds : seaSeeds).Add(best[c]);
    }

    /// <summary>Multi-source shortest-path growth (Dial's bucket queue). Regions never cross between land and water.</summary>
    static int[] GrowRegions(int W, int H, bool[] land, List<int> seeds, byte[] cost)
    {
        int N = W * H;
        var label = new int[N];
        var dist = new int[N];
        Array.Fill(label, -1);
        Array.Fill(dist, int.MaxValue);
        const int B = 128;
        var buckets = new List<int>[B];
        for (int b = 0; b < B; b++) buckets[b] = new List<int>();
        long pending = 0;
        for (int k = 0; k < seeds.Count; k++)
        {
            int i = seeds[k];
            if (label[i] >= 0) continue;
            label[i] = k; dist[i] = 0;
            buckets[0].Add(i);
            pending++;
        }
        int d = 0;
        while (pending > 0)
        {
            var bucket = buckets[d % B];
            for (int bi = 0; bi < bucket.Count; bi++)
            {
                int i = bucket[bi];
                pending--;
                if (dist[i] != d) continue;
                int x = i % W, y = i / W;
                bool t = land[i];
                int lab = label[i];
                if (x > 0) Relax(i - 1);
                if (x < W - 1) Relax(i + 1);
                if (y > 0) Relax(i - W);
                if (y < H - 1) Relax(i + W);

                void Relax(int j)
                {
                    if (land[j] != t) return;
                    int nd = d + cost[j];
                    if (nd >= dist[j]) return;
                    dist[j] = nd;
                    label[j] = lab;
                    buckets[nd % B].Add(j);
                    pending++;
                }
            }
            bucket.Clear();
            d++;
        }
        // Any pixel no seed could reach (should not happen) joins label 0's type neighbour later; mark it explicitly.
        for (int i = 0; i < N; i++) if (label[i] < 0) label[i] = 0;
        return label;
    }

    /// <summary>Folds regions that came out too small into the neighbour they share the longest border with.</summary>
    static int[] MergeSmallRegions(int[] label, bool[] land, int W, int H, int nLabels, int minLand, int minSea)
    {
        var area = new int[nLabels];
        var isLand = new bool[nLabels];
        for (int i = 0; i < label.Length; i++) { area[label[i]]++; isLand[label[i]] = land[i]; }
        var small = new bool[nLabels];
        bool any = false;
        for (int l = 0; l < nLabels; l++)
            if (area[l] > 0 && area[l] < (isLand[l] ? minLand : minSea)) { small[l] = true; any = true; }
        if (!any) return label;
        var border = new Dictionary<long, int>();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x, a = label[i];
                if (x + 1 < W) Count(a, label[i + 1], land[i] == land[i + 1]);
                if (y + 1 < H) Count(a, label[i + W], land[i] == land[i + W]);
            }
        void Count(int a, int b, bool sameType)
        {
            if (a == b || !sameType) return;
            if (small[a]) { long k = ((long)a << 32) | (uint)b; border[k] = border.GetValueOrDefault(k) + 1; }
            if (small[b]) { long k = ((long)b << 32) | (uint)a; border[k] = border.GetValueOrDefault(k) + 1; }
        }
        var target = new int[nLabels];
        for (int l = 0; l < nLabels; l++) target[l] = l;
        var bestCount = new int[nLabels];
        foreach (var (k, cnt) in border.OrderBy(kv => kv.Key))
        {
            int a = (int)(k >> 32), b = (int)(k & 0xFFFFFFFF);
            int score = cnt + (small[b] ? 0 : 1_000_000);
            if (score > bestCount[a]) { bestCount[a] = score; target[a] = b; }
        }
        int Find(int l)
        {
            for (int steps = 0; steps < 64 && target[l] != l; steps++) l = target[l];
            return l;
        }
        var final = new int[nLabels];
        for (int l = 0; l < nLabels; l++) final[l] = Find(l);
        for (int i = 0; i < label.Length; i++) label[i] = final[label[i]];
        return label;
    }

    /// <summary>
    /// Breadth-first search outward from every coast at once; where fronts from two different
    /// landmasses meet within the gap limit, the closest pair of provinces becomes a strait.
    /// </summary>
    static List<AdjacencyDef> FindStraits(int W, int H, bool[] land, int[] label, int[] provComp, int reach)
    {
        int N = W * H;
        var from = new int[N];
        var depth = new int[N];
        Array.Fill(from, -1);
        var queue = new int[N];
        int head = 0, tail = 0;
        for (int i = 0; i < N; i++)
        {
            if (!land[i]) continue;
            int x = i % W, y = i / W;
            if (x > 0) Seed(i - 1, i);
            if (x < W - 1) Seed(i + 1, i);
            if (y > 0) Seed(i - W, i);
            if (y < H - 1) Seed(i + W, i);
        }
        void Seed(int water, int coast)
        {
            if (land[water] || from[water] >= 0) return;
            from[water] = label[coast];
            depth[water] = 1;
            queue[tail++] = water;
        }
        var best = new Dictionary<long, (int A, int B, int Gap)>();
        while (head < tail)
        {
            int i = queue[head++];
            int x = i % W, y = i / W;
            if (x > 0) Visit(i - 1);
            if (x < W - 1) Visit(i + 1);
            if (y > 0) Visit(i - W);
            if (y < H - 1) Visit(i + W);

            void Visit(int j)
            {
                if (land[j]) return;
                if (from[j] < 0)
                {
                    if (depth[i] >= reach) return;
                    from[j] = from[i];
                    depth[j] = depth[i] + 1;
                    queue[tail++] = j;
                    return;
                }
                int a = from[i], b = from[j];
                int ca = provComp[a], cb = provComp[b];
                if (ca == cb) return;
                long key = ca < cb ? ((long)ca << 32) | (uint)cb : ((long)cb << 32) | (uint)ca;
                int gap = depth[i] + depth[j];
                if (!best.TryGetValue(key, out var cur) || gap < cur.Gap) best[key] = (Math.Min(a, b), Math.Max(a, b), gap);
            }
        }
        return best.OrderBy(kv => kv.Key).Select(kv => new AdjacencyDef { From = kv.Value.A, To = kv.Value.B, Type = "strait" }).ToList();
    }

    /// <summary>
    /// Splits the land graph into k contiguous regions grown from far-apart seeds. weightOf(i) gives each
    /// region's growth speed; maxSize caps a region. Land not reachable from any seed (islands without
    /// straits) becomes extra regions.
    /// </summary>
    static int[] GrowPartition(List<int>[] adj, (double X, double Y)[] centers, int k, Rng rng, Func<int, double> weightOf, int maxSize,
                               bool islandsJoinNearest = false)
    {
        int n = adj.Length;
        var owner = new int[n];
        Array.Fill(owner, -1);
        var seedList = new List<int> { rng.Next(n) };
        var minDist = new double[n];
        Array.Fill(minDist, double.MaxValue);
        while (seedList.Count < k)
        {
            int last = seedList[^1];
            for (int p = 0; p < n; p++)
            {
                double dx = centers[p].X - centers[last].X, dy = centers[p].Y - centers[last].Y;
                minDist[p] = Math.Min(minDist[p], dx * dx + dy * dy);
            }
            // Best of a few random candidates: spread out but not perfectly regular.
            int pick = -1; double bestD = -1;
            for (int t = 0; t < 12; t++)
            {
                int c = rng.Next(n);
                if (minDist[c] > bestD && owner[c] < 0 && !seedList.Contains(c)) { bestD = minDist[c]; pick = c; }
            }
            if (pick < 0) break;
            seedList.Add(pick);
        }
        int regions = seedList.Count;
        var weight = new double[regions];
        var size = new int[regions];
        var frontier = new List<int>[regions];
        for (int r = 0; r < regions; r++)
        {
            weight[r] = weightOf(r);
            frontier[r] = new List<int>();
            owner[seedList[r]] = r;
            size[r] = 1;
            frontier[r].Add(seedList[r]);
        }
        while (true)
        {
            double totalW = 0;
            for (int r = 0; r < regions; r++) if (frontier[r].Count > 0 && size[r] < maxSize) totalW += weight[r];
            if (totalW <= 0) break;
            double pickW = rng.NextDouble() * totalW;
            int region = -1;
            for (int r = 0; r < regions; r++)
            {
                if (frontier[r].Count == 0 || size[r] >= maxSize) continue;
                pickW -= weight[r];
                if (pickW <= 0) { region = r; break; }
            }
            if (region < 0) break;
            var f = frontier[region];
            int idx = rng.Next(f.Count);
            int from = f[idx];
            var open = adj[from].Where(nb => owner[nb] < 0).ToList();
            if (open.Count == 0) { f[idx] = f[^1]; f.RemoveAt(f.Count - 1); continue; }
            int take = open[rng.Next(open.Count)];
            owner[take] = region;
            size[region]++;
            f.Add(take);
        }
        // Leftovers (capped regions, unreachable islands) flood from any owned neighbour, else become new regions.
        bool changed = true;
        while (changed)
        {
            changed = false;
            for (int p = 0; p < n; p++)
            {
                if (owner[p] >= 0) continue;
                foreach (int nb in adj[p])
                    if (owner[nb] >= 0 && size[owner[nb]] < (long)maxSize * 2) { owner[p] = owner[nb]; size[owner[nb]]++; changed = true; break; }
            }
        }
        for (int p = 0; p < n; p++)
        {
            if (owner[p] >= 0) continue;
            int r;
            if (islandsJoinNearest)
            {
                int nearest = -1; double bestD = double.MaxValue;
                for (int q = 0; q < n; q++)
                {
                    if (owner[q] < 0) continue;
                    double dx = centers[q].X - centers[p].X, dy = centers[q].Y - centers[p].Y;
                    if (dx * dx + dy * dy < bestD) { bestD = dx * dx + dy * dy; nearest = q; }
                }
                r = nearest >= 0 ? owner[nearest] : regions++;
            }
            else r = regions++;
            var stack = new Stack<int>();
            stack.Push(p);
            owner[p] = r;
            while (stack.Count > 0)
                foreach (int nb in adj[stack.Pop()])
                    if (owner[nb] < 0) { owner[nb] = r; stack.Push(nb); }
        }
        return owner;
    }

    static double[] Rank(double[] values)
    {
        var idx = Enumerable.Range(0, values.Length).OrderBy(i => values[i]).ToArray();
        var rank = new double[values.Length];
        for (int r = 0; r < idx.Length; r++) rank[idx[r]] = idx.Length > 1 ? r / (double)(idx.Length - 1) : 0;
        return rank;
    }

    static string WeightedPick(Rng rng, (string Goods, int Weight)[] options)
    {
        int total = options.Sum(o => o.Weight);
        int r = rng.Next(total);
        foreach (var (g, w) in options)
        {
            if (r < w) return g;
            r -= w;
        }
        return options[0].Goods;
    }

    static string MakeId(string name, IEnumerable<string> existing)
    {
        var baseId = new string(name.ToLowerInvariant().Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray()).Trim('_');
        var set = existing.ToHashSet();
        string id = baseId;
        for (int i = 2; set.Contains(id); i++) id = baseId + "_" + i;
        return id;
    }

    static string MakeTag(string name, HashSet<string> used, Rng rng)
    {
        var letters = new string(name.ToUpperInvariant().Where(char.IsLetter).ToArray());
        var candidates = new List<string>();
        if (letters.Length >= 3)
        {
            candidates.Add(letters[..3]);
            for (int i = 3; i < letters.Length; i++) candidates.Add(letters[..2] + letters[i]);
        }
        foreach (var c in candidates) if (used.Add(c)) return c;
        while (true)
        {
            var t = new string(new[] { (char)('A' + rng.Next(26)), (char)('A' + rng.Next(26)), (char)('A' + rng.Next(26)) });
            if (used.Add(t)) return t;
        }
    }

    static uint Hsv(double h, double s, double v)
    {
        h = (h % 1 + 1) % 1 * 6;
        int i = (int)Math.Floor(h);
        double f = h - i, p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
        var (r, g, b) = i switch
        {
            0 => (v, t, p), 1 => (q, v, p), 2 => (p, v, t), 3 => (p, q, v), 4 => (t, p, v), _ => (v, p, q),
        };
        return ((uint)(r * 255) << 16) | ((uint)(g * 255) << 8) | (uint)(b * 255);
    }

    static double ColorDist(uint a, uint b)
    {
        double dr = ((a >> 16) & 255) - ((b >> 16) & 255);
        double dg = ((a >> 8) & 255) - ((b >> 8) & 255);
        double db = (a & 255) - (b & 255);
        return Math.Sqrt(2 * dr * dr + 4 * dg * dg + 3 * db * db);
    }
}
