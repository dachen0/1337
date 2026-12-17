using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Sim.Map;

namespace Sim.Generation.Earth;

public sealed class EarthMapOptions
{
    public int Seed = 1337;
    /// <summary>Passable land provinces to aim for (wastelands and islands without a seed come on top).</summary>
    public int LandProvinces = 5000;
    public int SeaZones = 620;
    /// <summary>Province size bounds for passable land, km².</summary>
    public double MinProvinceKm2 = 650, MaxProvinceKm2 = 90000;
    /// <summary>Provinces per area grow with expected density to this power (0: equal areas, 1: equal populations).</summary>
    public double DensityExponent = 0.65;
    /// <summary>Wastelands: modelled density (people/km²) below which land is empty, smallest contiguous waste, size of a waste province.</summary>
    public double WasteDensity = 0.25, AridWasteDensity = 0.6;
    public double MinWasteKm2 = 40000, WasteProvinceKm2 = 130000;
    /// <summary>Gazetteer places keep land within this distance settled (anchors in the far north and the deserts
    /// stand up to 300 km apart, so their land joins up); land outside the extent further than OutsideKm from a place is waste.</summary>
    public double PlaceKeepsKm = 150, OutsideKm = 250;
    /// <summary>A place in desert or dry scrub keeps only its oasis: the gazetteer's rural anchors there mark who owns
    /// the routes and wells, not settled land (the density model and the routes decide the rest).</summary>
    public double AridPlaceKeepsKm = 30;
    /// <summary>Gazetteer regions' population totals rescale the model only this close to one of their places.</summary>
    public double RegionReachKm = 160;
    /// <summary>Islands smaller than this (km²) are dropped; smaller than IslandSeedKm2 they join the nearest province.</summary>
    public double MinIslandKm2 = 25, IslandSeedKm2 = 460;
    /// <summary>Enclosed water smaller than this (km²) is filled in; below LakeSingleKm2 a lake is one zone.</summary>
    public double MinLakeKm2 = 460, LakeSingleKm2 = 100000;
    /// <summary>Sea zones near the coast cover about this many km², growing with distance from land.</summary>
    public double SeaGrowthKm = 110;
    public int LloydIterations = 2;
    /// <summary>Enclave towns (another realm's town inside a province): radius of their province, its smallest size in pixels, how many.</summary>
    public double EnclaveRadiusKm = 12;
    public int EnclaveMinPx = 90, EnclaveMax = 60;
    /// <summary>Islands below the grain get provinces of their own (world.json earthgen "island_provinces"; the globe):
    /// every island or group a gazetteer place stands on that is too small for a province (or not in the land raster at
    /// all), and every entry of src/map/islands.json. The footprint is a disc of IslandRadiusPx pixels around each place
    /// (so it can be seen and clicked) over the island's own pixels; the province's area is the island's true area.
    /// Places of one population region within IslandLinkKm of each other are one group.</summary>
    public bool IslandProvinces;
    public double IslandRadiusPx = 2.5, IslandLinkKm = 300;
    /// <summary>A polity or population region whose places win no province (outweighed wherever they lie: the Samoan
    /// titles on Upolu, the Mexica in the basin's lake towns, the Wahgi) cuts the province where its places weigh most:
    /// each pixel goes to its nearest place, the claimant's or the others', if both parts keep a sixteenth of the smallest
    /// province's area, which is about an island's footprint (world.json earthgen "split_shared_provinces"; the globe).
    /// </summary>
    public bool SplitSharedProvinces;
}

/// <summary>Per-province facts the history assembly and the geography layers need, written to map/earth_provinces.json.</summary>
public sealed class EarthProvinceInfo
{
    public int Id;
    public double Lat, Lon;
    public double AreaKm2;
    public bool Sea, Lake, Waste, Inside;
    public int Landmass;
    /// <summary>Modelled people per km² (relative: biome, latitude, relief, rivers, coast and places).</summary>
    public double Density;
    public int River;
    public bool Coast;
    public double Elev, Rough;
    public double[] Biome = Array.Empty<double>();
    /// <summary>The staple and the animals kept here in 1337, from src/map/crops.json (null without crop zones).</summary>
    public string? Staple;
    public string[]? Animals;
}

public sealed class EarthMapResult
{
    public readonly Dictionary<string, byte[]> Files = new();
    public string Summary = "";
    public List<EarthProvinceInfo> Provinces = new();
    public List<ProvinceDef> Defs = new();
    public int[] Label = Array.Empty<int>();
    public int LandCount;
    public readonly List<string> Notes = new();
}

/// <summary>
/// Builds the earth world's province map from the prepared real geography (tools/earthgen/prepare.py) with our own
/// algorithm: seeds placed by expected population density along a Hilbert curve, grown over land with borders that
/// prefer rivers and ridges, relaxed towards density-weighted centroids; empty land as large impassable wastelands;
/// sea zones sized by distance from the coast; terrain from relief, land cover and latitude; goods by rule with an
/// override table; names from the gazetteer, then Natural Earth, then descriptive.
/// </summary>
public static class EarthMapGenerator
{
    // Relative people per km² by land cover class (water, ice, tundra, boreal, forest, open, grassland, shrub, desert).
    static readonly double[] BaseDensity = { 0, 0, 0.5, 1.3, 9, 16, 2.5, 1.5, 0.12 };
    const byte ClsWater = 0, ClsLand = 1, ClsWaste = 2;

    public static EarthMapResult Generate(EarthBase b, Gazetteer gz, EarthMapInputs inputs, EarthMapOptions o, Action<string>? log = null)
    {
        log ??= _ => { };
        var clock = Stopwatch.StartNew();
        void Step(string what) => log($"[{clock.Elapsed.TotalSeconds,5:F1}s] {what}");
        int W = b.W, H = b.H, N = W * H;
        var grid = b.Grid;
        double pxKm2 = grid.KmPerPx * grid.KmPerPx;
        // Scale by row. Stage 1's conic is treated as constant (every row its nominal scale, S = 1, so its output does
        // not change); on the globe's Miller map a pixel's ground area and length vary with latitude: areas and the
        // seed intensity are summed by row, distances in km converted by row, and the pixel-size heuristics tuned on
        // stage 1's 1.6 km pixels (smoothing radii, kernels) scaled by S to the map's scale at 40°.
        bool vs = grid.VariableScale;
        var rowKm2 = new double[H];
        var rowKm = new double[H];
        for (int y = 0; y < H; y++)
        {
            double la = vs ? grid.ToLonLat(W / 2.0, y + 0.5).Lat : 0;
            rowKm2[y] = vs ? grid.Km2PerPxAt(la) : pxKm2;
            rowKm[y] = vs ? grid.LinearKmPerPxAt(la) : grid.KmPerPx;
        }
        double refKm = vs ? grid.LinearKmPerPxAt(40) : grid.KmPerPx;
        double S = vs ? 1.6 / refKm : 1.0;
        int R(double px) => (int)Math.Max(1, Math.Round(px * S));
        // A pixel distance over a length tuned in stage 1's pixels (single-precision there, as it always was).
        double Dv(float d, int k) => vs ? d / (k * S) : d / k;
        var rng = new Rng((ulong)o.Seed * 0x9E3779B97F4A7C15UL + 0xE4E7);
        var res = new EarthMapResult();

        // ------------------------------------------------------------ land and water cleanup
        Step("Coast cleanup");
        var land = (byte[])b.Land.Clone();
        var comp = Raster.Components(land, W, H, out var cSize, out var cVal, out var cEdge);
        int minIsland = Px(o.MinIslandKm2), minLake = Px(o.MinLakeKm2);
        for (int i = 0; i < N; i++)
        {
            int c = comp[i];
            if (cVal[c] == 1 && cSize[c] < minIsland) land[i] = 0;
            else if (cVal[c] == 0 && !cEdge[c] && cSize[c] < minLake) land[i] = 1;
        }
        comp = Raster.Components(land, W, H, out cSize, out cVal, out cEdge);
        // Water bodies: the ocean (touches the frame) and large inland seas get zones by distance; lakes one zone each.
        int lakeSingle = Px(o.LakeSingleKm2), islandSeed = Px(o.IslandSeedKm2);
        bool IsLakeComp(int c) => cVal[c] == 0 && !cEdge[c] && cSize[c] < lakeSingle;

        // ------------------------------------------------------------ per-pixel latitude, longitude, fields
        Step("Latitude, distances, relief");
        var lat = new float[N];
        var inside = new bool[N];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                var (lo, la) = grid.ToLonLat(x + 0.5, y + 0.5);
                lat[y * W + x] = (float)la;
                inside[y * W + x] = grid.InsideExtent(lo, la);
            }
        });
        var isLand = new bool[N];
        var ocean = new bool[N];
        for (int i = 0; i < N; i++) { isLand[i] = land[i] == 1; ocean[i] = !isLand[i] && !IsLakeComp(comp[i]); }
        var distOcean = Raster.Distance(ocean, W, H);
        var distLand = Raster.Distance(isLand, W, H);
        var river2 = new bool[N];
        var river3 = new bool[N];
        for (int i = 0; i < N; i++) { river2[i] = isLand[i] && b.River[i] >= 2; river3[i] = isLand[i] && b.River[i] >= 3; }
        var distRiver2 = Raster.Distance(river2, W, H);
        var distRiver3 = Raster.Distance(river3, W, H);
        var elevF = new float[N];
        var elev2 = new float[N];
        for (int i = 0; i < N; i++) { float e = isLand[i] ? Math.Max(0, (float)b.Elev[i]) : 0; elevF[i] = e; elev2[i] = e * e; }
        var meanE = Raster.BoxMean(elevF, isLand, W, H, R(12));
        var meanE2 = Raster.BoxMean(elev2, isLand, W, H, R(12));
        var rough = new float[N];
        for (int i = 0; i < N; i++) rough[i] = isLand[i] ? (float)Math.Sqrt(Math.Max(0, meanE2[i] - (double)meanE[i] * meanE[i])) : 0;
        var meanSmall = Raster.BoxMean(elevF, isLand, W, H, R(6));
        elev2 = null!; meanE2 = null!;

        // ------------------------------------------------------------ gazetteer and Natural Earth places
        var gzPx = new List<(int Pixel, GzPlace Place)>();
        foreach (var p in gz.Places)
        {
            var (x, y) = grid.ToPx(p.Lon, p.Lat);
            int px = NearestLand(isLand, W, H, (int)x, (int)y, 12);
            if (px >= 0) gzPx.Add((px, p));
            else res.Notes.Add($"place {p.Name} ({p.Lat}, {p.Lon}, src/{p.Region}) is off the map or in the sea");
        }
        var nePx = new List<(int Pixel, NePlace Place, string Name)>();
        foreach (var p in b.Places)
        {
            string name = p.Name;
            if (inputs.Names.TryGetValue(name, out var rename))
            {
                if (rename == null) continue;
                name = rename;
            }
            int px = NearestLand(isLand, W, H, (int)p.X, (int)p.Y, 6);
            if (px >= 0) nePx.Add((px, p, name));
        }
        var placeSeeds = new bool[N];
        foreach (var (px, _) in gzPx) placeSeeds[px] = true;
        var distPlace = gzPx.Count > 0 ? Raster.Distance(placeSeeds, W, H) : null;
        // Places in dry country (most of the land within about 30 km desert or scrub) keep only their oasis from the
        // wasteland; others keep the land around them out to PlaceKeepsKm.
        float[]? distHumidPlace = null, distAridPlace = null;
        if (gzPx.Count > 0)
        {
            var aridF = new float[N];
            for (int i = 0; i < N; i++) aridF[i] = b.Biome[i] == EarthBase.Desert || b.Biome[i] == EarthBase.Shrub ? 1 : 0;
            var aridShare = Raster.BoxMean(aridF, isLand, W, H, R(18));
            var hs = new bool[N]; var ars = new bool[N];
            foreach (var (px, _) in gzPx) if (aridShare[px] > 0.5f) ars[px] = true; else hs[px] = true;
            distHumidPlace = Raster.Distance(hs, W, H);
            distAridPlace = Raster.Distance(ars, W, H);
        }
        bool PlaceKeeps(int i) => distHumidPlace != null &&
            (distHumidPlace[i] * rowKm[i / W] <= o.PlaceKeepsKm || distAridPlace![i] * rowKm[i / W] <= o.AridPlaceKeepsKm);

        // ------------------------------------------------------------ density model
        Step("Density model");
        var dens = new float[N];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (!isLand[i]) continue;
                int bm = b.Biome[i];
                double d = BaseDensity[bm];
                double la = lat[i];
                if (la > 57) d *= Math.Exp(-(la - 57) / 6);
                d /= 1 + Math.Max(0, elevF[i] - 500) / 1200;
                d /= 1 + rough[i] / 300;
                bool arid = bm == EarthBase.Shrub || bm == EarthBase.Desert;
                if (arid) d = Math.Max(d, 35 * Math.Exp(-Dv(distRiver3[i], 4)) + 12 * Math.Exp(-Dv(distRiver2[i], 3)));
                else d *= 1 + 0.5 * Math.Exp(-Dv(distRiver2[i], 5));
                d *= 1 + 0.35 * Math.Exp(-Dv(distOcean[i], 5));
                if (distOcean[i] <= 4 * S) d = Math.Max(d, 0.45);
                dens[i] = (float)d;
            }
        });
        // Places: a bump of settlement around each (gazetteer: by size; Natural Earth: a small, even nudge).
        AddKernels(dens, isLand, W, H, gzPx.Select(t => (t.Pixel, 2.0 + 0.4 * Math.Max(0, t.Place.Pop))), 14 * S);
        // Natural Earth places are modern: they only sharpen the model where it already expects people (×1.5 to ×2).
        var bump = new float[N];
        AddKernels(bump, isLand, W, H, nePx.Select(t => (t.Pixel, t.Place.Rank <= 6 ? 1.0 : 0.5)), 10 * S);
        for (int i = 0; i < N; i++) if (bump[i] > 0) dens[i] *= 1 + Math.Min(1f, bump[i]);
        bump = null!;

        if (inputs.Density.Count > 0) ApplyPrior(dens, isLand, b.Biome, W, H, grid, refKm, inputs.Density, Step);

        // ------------------------------------------------------------ wastelands
        Step("Wastelands");
        var cls = new byte[N];
        var road = RouteMask(inputs.Routes, isLand, W, H, grid);
        {
            var cand = new byte[N];
            for (int i = 0; i < N; i++)
            {
                if (!isLand[i]) continue;
                double dp = distPlace == null ? double.MaxValue : distPlace[i] * rowKm[i / W];
                bool aridPx = b.Biome[i] == EarthBase.Desert || b.Biome[i] == EarthBase.Shrub;
                bool keep = PlaceKeeps(i) || road[i];
                bool empty = b.Biome[i] == EarthBase.Ice || (!inside[i] && dp > o.OutsideKm) || dens[i] < (aridPx ? o.AridWasteDensity : o.WasteDensity);
                cand[i] = (byte)(empty && !keep ? 1 : 0);
            }
            var wc = Raster.Components(cand, W, H, out var wSize, out var wVal, out _);
            int minWaste = Px(o.MinWasteKm2);
            for (int i = 0; i < N; i++)
                cls[i] = !isLand[i] ? ClsWater : wVal[wc[i]] == 1 && wSize[wc[i]] >= minWaste ? ClsWaste : ClsLand;
            // Settled specks inside a wasteland (an oasis the model guessed, no gazetteer place, no road) join it; so do
            // coastal strips too small for a province of their own.
            var settled = new byte[N];
            for (int i = 0; i < N; i++) settled[i] = (byte)(cls[i] == ClsLand ? 1 : 0);
            var sc = Raster.Components(settled, W, H, out var sSize, out var sVal, out _);
            var touchesWater = new bool[sSize.Count];
            var touchesWaste = new bool[sSize.Count];
            var keepIt = new bool[sSize.Count];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (cls[i] != ClsLand) continue;
                    int c = sc[i];
                    if (road[i] || PlaceKeeps(i)) keepIt[c] = true;
                    if ((x > 0 && cls[i - 1] == ClsWater) || (x < W - 1 && cls[i + 1] == ClsWater) ||
                        (y > 0 && cls[i - W] == ClsWater) || (y < H - 1 && cls[i + W] == ClsWater)) touchesWater[c] = true;
                    if ((x > 0 && cls[i - 1] == ClsWaste) || (x < W - 1 && cls[i + 1] == ClsWaste) ||
                        (y > 0 && cls[i - W] == ClsWaste) || (y < H - 1 && cls[i + W] == ClsWaste)) touchesWaste[c] = true;
                }
            int enclave = Px(o.MaxProvinceKm2 / 3);
            for (int i = 0; i < N; i++)
                if (cls[i] == ClsLand && touchesWaste[sc[i]] && !keepIt[sc[i]] && sSize[sc[i]] < (touchesWater[sc[i]] ? Px(o.MinProvinceKm2) * 2 : enclave)) cls[i] = ClsWaste;
        }

        // Region totals from the gazetteer: scale the model so each region's share follows its population.
        if (gzPx.Count > 0 && gz.PopRegions.Count > 0) ScaleToRegions(dens, cls, W, H, gzPx, gz, rowKm2, distPlace!, rowKm.Select(k => o.RegionReachKm / k).ToArray(), res.Notes, Step);

        // ------------------------------------------------------------ seed intensity
        Step("Seeds");
        var lambda = new float[N];
        // Land: provinces per pixel ∝ density^a, clamped to the size bounds, scaled to the target count.
        double lMin = 1 / (double)Px(o.MaxProvinceKm2), lMax = 1 / (double)Px(o.MinProvinceKm2);
        var landComp = new int[cSize.Count];
        {
            // Histogram of density^a over eligible land, so the bisection on the scale is cheap.
            var pw = new float[N];
            Parallel.For(0, N, i =>
            {
                if (cls[i] == ClsLand && cSize[comp[i]] >= islandSeed) pw[i] = (float)Math.Pow(Math.Max(0.02, dens[i]), o.DensityExponent);
            });
            var vals = pw.Where(v => v > 0).ToArray();
            Array.Sort(vals);
            var prefix = new double[vals.Length + 1];
            for (int k = 0; k < vals.Length; k++) prefix[k + 1] = prefix[k] + vals[k];
            double Sum(double c)
            {
                // Σ clamp(c·v, lMin, lMax) with v sorted: below lMin/c → lMin, above lMax/c → lMax, between → c·v.
                int lo = LowerBound(vals, lMin / c), hi = LowerBound(vals, lMax / c);
                return lo * lMin + c * (prefix[hi] - prefix[lo]) + (vals.Length - hi) * lMax;
            }
            double a = 1e-9, z = 1;
            for (int it = 0; it < 80; it++)
            {
                double mid = Math.Sqrt(a * z);
                if (Sum(mid) > o.LandProvinces) z = mid; else a = mid;
            }
            double cc = Math.Sqrt(a * z);
            if (vs) cc = AreaWeightedScale(pw, W, rowKm2, 1 / o.MaxProvinceKm2, 1 / o.MinProvinceKm2, o.LandProvinces);
            for (int i = 0; i < N; i++)
                if (pw[i] > 0) lambda[i] = vs ? (float)(Math.Clamp(cc * pw[i], 1 / o.MaxProvinceKm2, 1 / o.MinProvinceKm2) * rowKm2[i / W])
                                              : (float)Math.Clamp(cc * pw[i], lMin, lMax);
        }
        double lWaste = 1 / (double)Px(o.WasteProvinceKm2);
        for (int i = 0; i < N; i++) if (cls[i] == ClsWaste) lambda[i] = vs ? (float)(rowKm2[i / W] / o.WasteProvinceKm2) : (float)lWaste;
        var landSeeds = Raster.SampleSeeds(lambda, W, H, rng);
        // Islands big enough for their own province but missed by the sampling get one at their most inland pixel.
        var lakeSeeds = new List<int>();
        {
            var hasSeed = new bool[cSize.Count];
            foreach (int s in landSeeds) hasSeed[comp[s]] = true;
            var best = new int[cSize.Count];
            Array.Fill(best, -1);
            for (int i = 0; i < N; i++)
            {
                int c = comp[i];
                if (hasSeed[c]) continue;
                bool want = cVal[c] == 1 ? cSize[c] >= islandSeed : IsLakeComp(c);
                if (!want) continue;
                float depth = cVal[c] == 1 ? distOcean[i] : distLand[i];
                if (best[c] < 0 || depth > (cVal[c] == 1 ? distOcean[best[c]] : distLand[best[c]])) best[c] = i;
            }
            for (int c = 0; c < cSize.Count; c++)
            {
                if (best[c] < 0) continue;
                if (cVal[c] == 1) landSeeds.Add(best[c]); else lakeSeeds.Add(best[c]);
            }
        }
        // Sea: zones grow with distance from land.
        var seaLambda = new float[N];
        {
            int target = Math.Max(1, o.SeaZones - lakeSeeds.Count);
            double g = o.SeaGrowthKm / refKm;
            double unit = 0;
            // On a map whose scale varies, a sea pixel's weight is its ground area (relative to the scale at 40°).
            double Wt(int i) => vs ? rowKm2[i / W] / (refKm * refKm) : 1;
            for (int i = 0; i < N; i++)
                if (land[i] == 0 && !IsLakeComp(comp[i])) { double f = 1 + distLand[i] / g; unit += Wt(i) / (f * f); }
            double a0 = unit / target;
            for (int i = 0; i < N; i++)
                if (land[i] == 0 && !IsLakeComp(comp[i])) { double f = 1 + distLand[i] / g; seaLambda[i] = (float)(Wt(i) / (a0 * f * f)); }
        }
        var seaSeeds = Raster.SampleSeeds(seaLambda, W, H, rng);
        seaSeeds.AddRange(lakeSeeds);

        // ------------------------------------------------------------ growth costs
        var nWig = new Perlin((ulong)o.Seed * 31 + 7);
        var cost = new byte[N];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                double wig = Math.Clamp(0.5 + 0.9 * nWig.Fbm(x / (38.0 * S), y / (38.0 * S), 3), 0, 1);
                if (cls[i] == ClsWater) { cost[i] = (byte)(10 + wig * 6); continue; }
                double c = 10 + wig * 10;
                if (cls[i] == ClsLand)
                {
                    c += Math.Clamp((elevF[i] - meanSmall[i]) / 25.0, 0, 45);
                    bool arid = b.Biome[i] == EarthBase.Shrub || b.Biome[i] == EarthBase.Desert;
                    if (!arid && b.River[i] >= 3) c += 70;
                    else if (!arid && b.River[i] == 2) c += 40;
                }
                cost[i] = (byte)Math.Clamp(c, 1, 250);
            }
        });

        // ------------------------------------------------------------ grow, relax, grow
        var seeds = new List<int>(landSeeds);
        seeds.AddRange(seaSeeds);
        int[] label = Array.Empty<int>();
        for (int it = 0; it <= o.LloydIterations; it++)
        {
            Step($"Growing {landSeeds.Count} land and {seaSeeds.Count} sea regions (pass {it + 1})");
            label = Raster.Grow(W, H, cls, seeds, cost);
            if (it == o.LloydIterations) break;
            int k = seeds.Count;
            var sx = new double[k]; var sy = new double[k]; var sw = new double[k];
            for (int i = 0; i < N; i++)
            {
                int l = label[i];
                if (l < 0) continue;
                double w = cls[i] == ClsLand ? lambda[i] : 1;
                sx[l] += w * (i % W); sy[l] += w * (i / W); sw[l] += w;
            }
            var bestD = new double[k];
            var bestI = new int[k];
            Array.Fill(bestD, double.MaxValue);
            for (int l = 0; l < k; l++) bestI[l] = seeds[l];
            for (int i = 0; i < N; i++)
            {
                int l = label[i];
                if (l < 0 || sw[l] <= 0) continue;
                double dx = i % W - sx[l] / sw[l], dy = i / W - sy[l] / sw[l];
                double d = dx * dx + dy * dy;
                if (d < bestD[l]) { bestD[l] = d; bestI[l] = i; }
            }
            for (int l = 0; l < k; l++) seeds[l] = bestI[l];
        }

        // ------------------------------------------------------------ islands without a seed, leftovers
        Step("Small islands and leftovers");
        AttachIslands(label, isLand, comp, W, H, 60);
        int nextLabel = seeds.Count;
        {
            // Anything still unlabelled (remote islets, cut-off water) becomes its own region, per component.
            var queue = new int[N];
            for (int s = 0; s < N; s++)
            {
                if (label[s] >= 0) continue;
                int l = nextLabel++;
                byte t = cls[s];
                int head = 0, tail = 0;
                queue[tail++] = s; label[s] = l;
                while (head < tail)
                {
                    int i = queue[head++];
                    int x = i % W, y = i / W;
                    if (x > 0 && label[i - 1] < 0 && cls[i - 1] == t) { label[i - 1] = l; queue[tail++] = i - 1; }
                    if (x < W - 1 && label[i + 1] < 0 && cls[i + 1] == t) { label[i + 1] = l; queue[tail++] = i + 1; }
                    if (y > 0 && label[i - W] < 0 && cls[i - W] == t) { label[i - W] = l; queue[tail++] = i - W; }
                    if (y < H - 1 && label[i + W] < 0 && cls[i + W] == t) { label[i + W] = l; queue[tail++] = i + W; }
                }
            }
        }
        // Tiny passable regions squeezed between others fold into the neighbour they share most border with.
        MergeSmall(label, cls, W, H, nextLabel, Px(o.MinProvinceKm2) / 4, Px(2000), comp, cSize);

        // Passable land no army can reach (an oasis ringed by wasteland, a pocket behind a desert) becomes wasteland.
        int unreachable = FoldUnreachable(label, cls, W, H, nextLabel, inputs.Straits.Where(st => st.A.Length >= 2 && st.B.Length >= 2).Select(st => (grid.ToPx(st.A[0], st.A[1]), grid.ToPx(st.B[0], st.B[1]))));
        if (unreachable > 0) res.Notes.Add($"{unreachable} pieces of passable land that neither land nor sea reaches became wasteland");
        // Trading towns held by another realm than their hinterland (Caffa, Tana, Modon, Pera) get a province of their own.
        var enclaves = new List<EarthEnclave>();
        if (gzPx.Count > 0) CarveEnclaves(label, cls, W, H, ref nextLabel, gzPx, o, grid, res.Notes, enclaves);
        // Islands below the grain: a province each, with a footprint that can be seen and the island's true area.
        var islands = new List<EarthIsland>();
        if (o.IslandProvinces)
        {
            var enclaveLabels = enclaves.Select(e => e.Province).ToHashSet();
            CarveIslands(label, cls, isLand, land, comp, cSize, W, H, ref nextLabel, gz, inputs.Islands, grid, o, islandSeed, rowKm2, enclaveLabels, res.Notes, islands);
            // A place whose own pixel is now an island's stands there, not on the shore it was snapped to (Tenochtitlan),
            // and a place that stood on no land now stands on its island.
            var islandLabels = islands.Where(x => x.Carved).Select(x => x.Province).ToHashSet();
            int IslandPixel(GzPlace pl)
            {
                var (fx, fy) = grid.ToPx(pl.Lon, pl.Lat);
                int x = (int)Math.Floor(fx), y = (int)Math.Floor(fy);
                if (x < 0 || y < 0 || x >= W || y >= H) return -1;
                int i = y * W + x;
                return cls[i] == ClsLand && islandLabels.Contains(label[i]) ? i : -1;
            }
            var had = new HashSet<GzPlace>(ReferenceEqualityComparer.Instance);
            for (int k = 0; k < gzPx.Count; k++)
            {
                had.Add(gzPx[k].Place);
                int i = IslandPixel(gzPx[k].Place);
                if (i >= 0) gzPx[k] = (i, gzPx[k].Place);
            }
            int landed = 0;
            foreach (var pl in gz.Places)
                if (!had.Contains(pl) && IslandPixel(pl) is int i && i >= 0)
                {
                    gzPx.Add((i, pl));
                    res.Notes.Remove($"place {pl.Name} ({pl.Lat}, {pl.Lon}, src/{pl.Region}) is off the map or in the sea");
                    landed++;
                }
            if (landed > 0) res.Notes.Add($"{landed} places in the sea stand on the islands drawn for them");
        }
        // Polities and regions whose places win no province cut the province where they weigh most.
        if (o.SplitSharedProvinces && gzPx.Count > 0)
        {
            var keep = enclaves.Select(e => e.Province).Concat(islands.Select(e => e.Province)).ToHashSet();
            SplitShared(label, cls, W, H, ref nextLabel, gzPx, grid, Px(o.MinProvinceKm2 / 16), keep, res.Notes);
        }

        // ------------------------------------------------------------ compact ids: land (Hilbert order), then sea
        Step("Province ids and statistics");
        int L = nextLabel;
        var area = new int[L];
        var sumX = new double[L]; var sumY = new double[L];
        var landPx = new int[L]; var wastePx = new int[L];
        for (int i = 0; i < N; i++)
        {
            int l = label[i];
            area[l]++; sumX[l] += i % W; sumY[l] += i / W;
            if (cls[i] == ClsLand) landPx[l]++; else if (cls[i] == ClsWaste) wastePx[l]++;
        }
        int hn = 1;
        while (hn < Math.Max(W, H)) hn *= 2;
        var order = Enumerable.Range(0, L).Where(l => area[l] > 0)
            .OrderBy(l => landPx[l] + wastePx[l] > 0 ? 0 : 1)
            .ThenBy(l => Raster.Hilbert(hn, (int)(sumX[l] / area[l]), (int)(sumY[l] / area[l])))
            .ThenBy(l => l).ToList();
        var remap = new int[L];
        Array.Fill(remap, -1);
        for (int k = 0; k < order.Count; k++) remap[order[k]] = k;
        int total = order.Count;
        int landCount = order.Count(l => landPx[l] + wastePx[l] > 0);
        for (int i = 0; i < N; i++) label[i] = remap[label[i]];
        foreach (var e in enclaves) { e.Province = remap[e.Province]; e.Parent = remap[e.Parent]; }
        res.Files[EarthEnclave.FilePath] = JsonSerializer.SerializeToUtf8Bytes(enclaves.OrderBy(e => e.Province).ToList(), Json.DataWrite);
        foreach (var e in islands) e.Province = remap[e.Province];
        islands.RemoveAll(e => e.Province < 0);
        if (o.IslandProvinces) res.Files[EarthIsland.FilePath] = JsonSerializer.SerializeToUtf8Bytes(islands.OrderBy(e => e.Province).ToList(), Json.DataWrite);
        var islandAt = new Dictionary<int, EarthIsland>();
        foreach (var e in islands) islandAt.TryAdd(e.Province, e);

        // ------------------------------------------------------------ statistics
        var pArea = new int[total];
        var pAreaKm2 = new double[total];
        var pLandPx = new int[total]; var pWastePx = new int[total];
        var pSumX = new double[total]; var pSumY = new double[total];
        var pElev = new double[total]; var pRough = new double[total]; var pDens = new double[total];
        var pBiome = new int[total, EarthBase.BiomeCount];
        var pRiver = new int[total];
        var pRiverPx = new int[total];
        var pCoast = new bool[total]; var pLake = new bool[total];
        var pInside = new int[total];
        var pComp = new int[total];
        var pGeoReg = new Dictionary<int, int>[total];
        var pMarine = new Dictionary<int, int>[total];
        var pLakeName = new Dictionary<int, int>[total];
        for (int p = 0; p < total; p++) { pGeoReg[p] = new(); pMarine[p] = new(); pLakeName[p] = new(); }
        var pairs = new HashSet<long>();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x, p = label[i];
                pArea[p]++; pSumX[p] += x; pSumY[p] += y;
                if (vs) pAreaKm2[p] += rowKm2[y];
                if (inside[i]) pInside[p]++;
                pComp[p] = comp[i];
                if (isLand[i])
                {
                    if (cls[i] == ClsWaste) pWastePx[p]++; else pLandPx[p]++;
                    pElev[p] += elevF[i]; pRough[p] += rough[i]; pDens[p] += dens[i];
                    pBiome[p, b.Biome[i]]++;
                    if (b.River[i] > 0) { pRiverPx[p]++; pRiver[p] = Math.Max(pRiver[p], b.River[i]); }
                    if (b.GeoReg[i] > 0) Inc(pGeoReg[p], b.GeoReg[i] - 1);
                }
                else
                {
                    if (b.Marine[i] > 0) Inc(pMarine[p], b.Marine[i] - 1);
                    if (b.Lakes[i] > 0) Inc(pLakeName[p], b.Lakes[i] - 1);
                    if (IsLakeComp(comp[i])) pLake[p] = true;
                }
                if (x + 1 < W && label[i + 1] != p) Pair(i, i + 1);
                if (y + 1 < H && label[i + W] != p) Pair(i, i + W);
                if (grid.Wraps && x == W - 1 && label[i - W + 1] != p) Pair(i, i - W + 1);
            }
        void Pair(int i, int j)
        {
            int p = label[i], q = label[j];
            pairs.Add(p < q ? ((long)p << 20) | (uint)q : ((long)q << 20) | (uint)p);
            if (isLand[i] != isLand[j]) { if (isLand[i]) pCoast[p] = true; else pCoast[q] = true; }
        }
        static void Inc(Dictionary<int, int> d, int k) => d[k] = d.GetValueOrDefault(k) + 1;
        var adj = new List<int>[total];
        for (int p = 0; p < total; p++) adj[p] = new List<int>();
        foreach (var k in pairs.OrderBy(v => v))
        {
            int a = (int)(k >> 20), c = (int)(k & 0xFFFFF);
            adj[a].Add(c); adj[c].Add(a);
        }

        var infos = new EarthProvinceInfo[total];
        for (int p = 0; p < total; p++)
        {
            int lp = pLandPx[p] + pWastePx[p];
            var bio = new double[EarthBase.BiomeCount];
            for (int k = 0; k < bio.Length; k++) bio[k] = lp > 0 ? Math.Round(pBiome[p, k] / (double)lp, 3) : 0;
            infos[p] = new EarthProvinceInfo
            {
                Id = p, AreaKm2 = Math.Round(vs ? pAreaKm2[p] : pArea[p] * pxKm2), Sea = p >= landCount, Lake = p >= landCount && pLake[p],
                Waste = p < landCount && pWastePx[p] > pLandPx[p], Inside = pInside[p] * 2 >= pArea[p], Landmass = pComp[p],
                Density = lp > 0 ? Math.Round(pDens[p] / lp, 3) : 0, River = pRiver[p], Coast = pCoast[p],
                Elev = lp > 0 ? Math.Round(pElev[p] / lp) : 0, Rough = lp > 0 ? Math.Round(pRough[p] / lp) : 0, Biome = bio,
            };
            // An island drawn larger than it is: its true area; its density from its own land, else a settled coast's.
            if (islandAt.TryGetValue(p, out var isl) && isl.Carved)
            {
                infos[p].AreaKm2 = isl.Km2;
                infos[p].Density = isl.Inhabited ? Math.Max(infos[p].Density, IslandDensity) : 0;
            }
        }

        // ------------------------------------------------------------ terrain
        Step("Terrain, goods and names");
        var terrain = new string[total];
        for (int p = 0; p < total; p++) terrain[p] = p >= landCount ? "sea" : Classify(infos[p], pSumY[p] / pArea[p], grid, pSumX[p] / pArea[p], gz.Empty);
        var center = new (double X, double Y)[total];
        for (int p = 0; p < total; p++) center[p] = (pSumX[p] / pArea[p], pSumY[p] / pArea[p]);
        int ProvinceAtPoint(double lon, double la, bool wantLand)
        {
            var (x, y) = grid.ToPx(lon, la);
            int px = wantLand ? NearestLand(isLand, W, H, (int)x, (int)y, 10) : (int)y * W + (int)x;
            return px >= 0 && px < N ? label[px] : -1;
        }
        foreach (var r in inputs.Terrain)
        {
            if (r.Terrain == null) continue;
            foreach (int p in RuleProvinces(r))
                if (p < landCount && !infos[p].Waste) terrain[p] = r.Terrain;
        }
        IEnumerable<int> RuleProvinces(PointRule r)
        {
            int at = ProvinceAtPoint(r.Lon, r.Lat, true);
            if (at >= 0) yield return at;
            if (r.RadiusKm <= 0) yield break;
            for (int p = 0; p < landCount; p++)
            {
                if (p == at) continue;
                var (lo, la) = grid.ToLonLat(center[p].X, center[p].Y);
                if (EarthGrid.GreatCircleKm(lo, la, r.Lon, r.Lat) <= r.RadiusKm) yield return p;
            }
        }

        // ------------------------------------------------------------ goods
        var goods = new string?[total];
        CropZone?[] zone = new CropZone?[total];
        if (inputs.Crops.Count > 0)
            for (int p = 0; p < landCount; p++)
            {
                var ll = grid.ToLonLat(center[p].X, center[p].Y);
                for (int k = inputs.Crops.Count - 1; k >= 0 && zone[p] == null; k--)
                    if (inputs.Crops[k].Contains(ll.Lon, ll.Lat, infos[p].Elev)) zone[p] = inputs.Crops[k];
                if (zone[p] != null) { infos[p].Staple = zone[p]!.Staple; infos[p].Animals = zone[p]!.Animals; }
            }
        for (int p = 0; p < landCount; p++) goods[p] = PickGoods(infos[p], terrain[p], grid.ToLonLat(center[p].X, center[p].Y), rng, zone[p]?.Absent);
        foreach (var r in inputs.Goods)
        {
            if (r.Goods == null) continue;
            foreach (int p in RuleProvinces(r))
                if (p < landCount && !infos[p].Waste) goods[p] = r.Goods;
        }

        // ------------------------------------------------------------ names
        var names = new string[total];
        var named = new bool[total];
        // 1. the main gazetteer place inside the province
        var bestGz = new double[total];
        Array.Fill(bestGz, -1);
        foreach (var (px, pl) in gzPx)
        {
            int p = label[px];
            if (p < 0 || p >= landCount) continue;
            if (pl.Weight > bestGz[p]) { bestGz[p] = pl.Weight; names[p] = pl.Name; named[p] = true; }
        }
        // 2. the largest Natural Earth place inside
        var bestNe = new double[total];
        Array.Fill(bestNe, double.MinValue);
        foreach (var (px, pl, nm) in nePx)
        {
            int p = label[px];
            if (p < 0 || p >= landCount || named[p] && bestGz[p] >= 0) continue;
            double score = -pl.Rank * 1e7 + pl.Pop;
            if (score > bestNe[p]) { bestNe[p] = score; names[p] = nm; }
        }
        for (int p = 0; p < landCount; p++) if (bestNe[p] > double.MinValue) named[p] = true;
        // 3. descriptive: a geographic region, or the nearest named province with the kind of country
        var used = new Dictionary<string, int>();
        for (int p = 0; p < landCount; p++) if (named[p]) used[names[p]] = used.GetValueOrDefault(names[p]) + 1;
        for (int p = 0; p < landCount; p++)
        {
            if (named[p]) continue;
            string? region = null;
            if (pGeoReg[p].Count > 0)
            {
                var (rid, cnt) = pGeoReg[p].OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First();
                var rg = b.Regions[rid];
                if (cnt * 2 >= pLandPx[p] + pWastePx[p] && rg.Area < 450_000 && rg.Class != "Continent") region = rg.Name;
            }
            if (region == null)
            {
                int near = NearestNamed(p, adj, named, landCount, center);
                string noun = Noun(terrain[p], infos[p]);
                region = near >= 0 ? $"{names[near]} {noun}" : noun;
            }
            names[p] = region;
        }
        foreach (var (p, isl) in islandAt) if (isl.Carved) names[p] = isl.Name;
        // Seas: the marine area name; lakes their own; repeated names qualified by the nearest coast.
        for (int p = landCount; p < total; p++)
        {
            if (pLakeName[p].Count > 0) names[p] = b.LakeNames[pLakeName[p].OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key].Name;
            else if (pMarine[p].Count > 0) names[p] = b.Seas[pMarine[p].OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key].Name;
            else names[p] = infos[p].Lake ? "Lake" : "Open Sea";
        }
        Disambiguate(names, 0, landCount, center, compass: true);
        QualifySeas(names, landCount, total, adj, center, landCount);
        Disambiguate(names, landCount, total, center, compass: true);

        // ------------------------------------------------------------ straits
        var straits = new List<AdjacencyDef>();
        foreach (var s in inputs.Straits)
        {
            if (s.A.Length < 2 || s.B.Length < 2) continue;
            int a = ProvinceAtPoint(s.A[0], s.A[1], true), c = ProvinceAtPoint(s.B[0], s.B[1], true);
            if (a < 0 || c < 0 || a >= landCount || c >= landCount) { res.Notes.Add($"strait {s.Name}: a shore is off the map"); continue; }
            if (a == c || adj[a].Contains(c)) { res.Notes.Add($"strait {s.Name}: both shores are already neighbours ({names[a]}, {names[c]})"); continue; }
            straits.Add(new AdjacencyDef { From = Math.Min(a, c), To = Math.Max(a, c), Type = "strait" });
        }

        // ------------------------------------------------------------ outputs
        Step("Writing images");
        var colors = new uint[total];
        var usedColors = new HashSet<uint> { 0 };
        for (int p = 0; p < total; p++)
        {
            uint c;
            do { c = (uint)(rng.NextU64() & 0xFFFFFF); } while (c < 0x101010 || !usedColors.Add(c));
            colors[p] = c;
        }
        var rgb = new byte[N * 3];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                uint c = colors[label[i]];
                rgb[i * 3] = (byte)(c >> 16); rgb[i * 3 + 1] = (byte)(c >> 8); rgb[i * 3 + 2] = (byte)c;
            }
        });
        res.Files["map/provinces.png"] = Png.Encode(W, H, 3, rgb);
        rgb = null!;
        res.Files["map/heightmap.png"] = Heightmap(b, isLand, W, H);

        var defs = new List<ProvinceDef>();
        for (int p = 0; p < total; p++)
            defs.Add(new ProvinceDef { Id = p, Name = names[p], Color = Json.ColorHex(colors[p]), Sea = p >= landCount, Terrain = terrain[p], Goods = goods[p],
                                       AreaKm2 = islandAt.TryGetValue(p, out var isl) && isl.Carved ? isl.Km2 : null });
        res.Defs = defs;
        res.Files["map/adjacencies.json"] = JsonSerializer.SerializeToUtf8Bytes(straits, Json.DataWrite);
        res.Files["map/projection.json"] = Encoding.UTF8.GetBytes(b.GridJson + "\n");
        res.Label = label;
        res.LandCount = landCount;
        res.Provinces = infos.ToList();
        int waste = infos.Count(x => x.Waste), lakes = infos.Count(x => x.Lake);
        res.Summary = $"{W}x{H} map at {grid.KmPerPx} km/px, {landCount} land provinces ({landCount - waste} passable, {waste} wasteland), " +
                      $"{total - landCount} water ({total - landCount - lakes} sea zones, {lakes} lakes), {straits.Count} straits, seed {o.Seed}";
        Step("Map done: " + res.Summary);
        return res;

        int Px(double km2) => (int)Math.Max(1, Math.Round(km2 / (vs ? refKm * refKm : pxKm2)));
    }

    /// <summary>The seed intensity's scale on a map whose pixel area varies: c such that Σ clamp(c·v, lo, hi)·area over
    /// the eligible pixels (v &gt; 0) is the target count of provinces (lo and hi per km²).</summary>
    static double AreaWeightedScale(float[] v, int W, double[] rowKm2, double lo, double hi, int target)
    {
        var idx = new List<int>();
        for (int i = 0; i < v.Length; i++) if (v[i] > 0) idx.Add(i);
        var vals = new double[idx.Count];
        var areas = new double[idx.Count];
        for (int k = 0; k < idx.Count; k++) { vals[k] = v[idx[k]]; areas[k] = rowKm2[idx[k] / W]; }
        Array.Sort(vals, areas);
        var pa = new double[vals.Length + 1];
        var pva = new double[vals.Length + 1];
        for (int k = 0; k < vals.Length; k++) { pa[k + 1] = pa[k] + areas[k]; pva[k + 1] = pva[k] + vals[k] * areas[k]; }
        int Lb(double x) { int a = 0, b = vals.Length; while (a < b) { int m = (a + b) >> 1; if (vals[m] < x) a = m + 1; else b = m; } return a; }
        double Sum(double c)
        {
            int l = Lb(lo / c), h = Lb(hi / c);
            return lo * pa[l] + c * (pva[h] - pva[l]) + hi * (pa[vals.Length] - pa[h]);
        }
        double a0 = 1e-12, z = 1e3;
        for (int it = 0; it < 120; it++)
        {
            double mid = Math.Sqrt(a0 * z);
            if (Sum(mid) > target) z = mid; else a0 = mid;
        }
        return Math.Sqrt(a0 * z);
    }

    /// <summary>Fills in lat/lon (at the engine's label point) and writes provinces.json and map/earth_provinces.json.</summary>
    public static void Finish(EarthMapResult res, MapData loaded, EarthGrid grid)
    {
        for (int p = 0; p < res.Defs.Count; p++)
        {
            var pd = loaded.Provinces[p];
            var (lo, la) = grid.ToLonLat(pd.CenterX + 0.5, pd.CenterY + 0.5);
            res.Defs[p].Lat = Math.Round(la, 3);
            res.Defs[p].Lon = Math.Round(lo, 3);
            res.Provinces[p].Lat = res.Defs[p].Lat!.Value;
            res.Provinces[p].Lon = res.Defs[p].Lon!.Value;
        }
        res.Files["map/provinces.json"] = JsonSerializer.SerializeToUtf8Bytes(res.Defs, Json.DataWrite);
        res.Files["map/earth_provinces.json"] = InfoJson(res.Provinces);
    }

    /// <summary>One line per province: compact enough to commit, easy to diff.</summary>
    static byte[] InfoJson(List<EarthProvinceInfo> infos)
    {
        var sb = new StringBuilder();
        sb.Append("// Generated by earthgen: per-province facts from the real geography (see worlds/earth/README.md).\n");
        sb.Append("// lat/lon of the label point; area km²; density: modelled relative people per km²; river: largest class 0-3;\n");
        sb.Append("// landmass: connected land (or water) body; biome: shares of water, ice, tundra, boreal, forest, open, grassland, shrub, desert.\n[\n");
        var ci = CultureInfo.InvariantCulture;
        for (int k = 0; k < infos.Count; k++)
        {
            var p = infos[k];
            sb.Append(ci, $"  {{\"id\":{p.Id},\"lat\":{p.Lat},\"lon\":{p.Lon},\"area\":{p.AreaKm2},\"sea\":{B(p.Sea)},\"lake\":{B(p.Lake)},\"waste\":{B(p.Waste)}," +
                          $"\"inside\":{B(p.Inside)},\"landmass\":{p.Landmass},\"density\":{p.Density},\"river\":{p.River},\"coast\":{B(p.Coast)}," +
                          $"\"elev\":{p.Elev},\"rough\":{p.Rough},\"biome\":[{string.Join(",", p.Biome.Select(v => v.ToString(ci)))}]");
            // Crop zones (the globe): the staple and the animals; without them (the stage-1 map) the line ends as before.
            if (p.Staple != null || p.Animals != null)
                sb.Append(",\"staple\":").Append(p.Staple == null ? "null" : "\"" + p.Staple + "\"")
                  .Append(",\"animals\":[").Append(string.Join(",", (p.Animals ?? Array.Empty<string>()).Select(a => "\"" + a + "\""))).Append(']');
            sb.Append('}');
            sb.Append(k + 1 < infos.Count ? ",\n" : "\n");
        }
        sb.Append("]\n");
        return Encoding.UTF8.GetBytes(sb.ToString());
        static string B(bool v) => v ? "true" : "false";
    }

    public static List<EarthProvinceInfo> ReadInfos(string json)
    {
        var list = new List<EarthProvinceInfo>();
        using var doc = JsonDocument.Parse(json, Json.Doc);
        foreach (var e in doc.RootElement.EnumerateArray())
            list.Add(new EarthProvinceInfo
            {
                Id = e.GetProperty("id").GetInt32(), Lat = e.GetProperty("lat").GetDouble(), Lon = e.GetProperty("lon").GetDouble(),
                AreaKm2 = e.GetProperty("area").GetDouble(), Sea = e.GetProperty("sea").GetBoolean(), Lake = e.GetProperty("lake").GetBoolean(),
                Waste = e.GetProperty("waste").GetBoolean(), Inside = e.GetProperty("inside").GetBoolean(), Landmass = e.GetProperty("landmass").GetInt32(),
                Density = e.GetProperty("density").GetDouble(), River = e.GetProperty("river").GetInt32(), Coast = e.GetProperty("coast").GetBoolean(),
                Elev = e.GetProperty("elev").GetDouble(), Rough = e.GetProperty("rough").GetDouble(),
                Biome = e.GetProperty("biome").EnumerateArray().Select(v => v.GetDouble()).ToArray(),
                Staple = e.TryGetProperty("staple", out var st) && st.ValueKind == JsonValueKind.String ? st.GetString() : null,
                Animals = e.TryGetProperty("animals", out var an) && an.ValueKind == JsonValueKind.Array ? an.EnumerateArray().Select(v => v.GetString() ?? "").ToArray() : null,
            });
        return list;
    }

    // ================================================================ helpers

    static int LowerBound(float[] sorted, double v)
    {
        int lo = 0, hi = sorted.Length;
        while (lo < hi) { int m = (lo + hi) >> 1; if (sorted[m] < v) lo = m + 1; else hi = m; }
        return lo;
    }

    static int NearestLand(bool[] isLand, int W, int H, int x, int y, int radius)
    {
        int best = -1; int bd = int.MaxValue;
        for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                int xx = x + dx, yy = y + dy;
                if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue;
                int d = dx * dx + dy * dy;
                if (d < bd && isLand[yy * W + xx]) { bd = d; best = yy * W + xx; }
            }
        return best;
    }

    static void AddKernels(float[] dens, bool[] isLand, int W, int H, IEnumerable<(int Pixel, double Weight)> items, double sigma)
    {
        int r = (int)Math.Ceiling(sigma * 2.5);
        double s2 = 2 * sigma * sigma;
        foreach (var (px, w) in items)
        {
            int cx = px % W, cy = px / W;
            for (int y = Math.Max(0, cy - r); y <= Math.Min(H - 1, cy + r); y++)
                for (int x = Math.Max(0, cx - r); x <= Math.Min(W - 1, cx + r); x++)
                {
                    int i = y * W + x;
                    if (!isLand[i]) continue;
                    double d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                    dens[i] += (float)(w * Math.Exp(-d2 / s2));
                }
        }
    }

    /// <summary>
    /// Calibrates the model's level (not its local shape) to the anchors: around each anchor the model's mean density
    /// within ~100 km is compared with the anchor; the log ratios are blended with a ~300 km Gaussian and fade out
    /// beyond the anchors (factor 1). Empty desert is only ever scaled down, so oasis valleys do not lift the sand.
    /// </summary>
    static void ApplyPrior(float[] dens, bool[] isLand, byte[] biome, int W, int H, EarthGrid grid, double refKm, List<DensityAnchor> anchors, Action<string> step)
    {
        step($"Calibrating density to {anchors.Count} anchors");
        int rad = (int)Math.Round(100 / refKm);
        var pts = new List<(double X, double Y, double LogR)>();
        foreach (var a in anchors)
        {
            if (a.Density <= 0) continue;
            var (ax, ay) = grid.ToPx(a.Lon, a.Lat);
            double sum = 0; int n = 0;
            for (int y = Math.Max(0, (int)ay - rad); y <= Math.Min(H - 1, (int)ay + rad); y++)
                for (int x = Math.Max(0, (int)ax - rad); x <= Math.Min(W - 1, (int)ax + rad); x++)
                {
                    int i = y * W + x;
                    if (!isLand[i] || (x - ax) * (x - ax) + (y - ay) * (y - ay) > rad * rad) continue;
                    sum += dens[i]; n++;
                }
            if (n < 50 || sum <= 0) continue;
            pts.Add((ax, ay, Math.Log(a.Density / (sum / n))));
        }
        const int cell = 16;
        int cw = W / cell + 2, ch = H / cell + 2;
        var f = new float[cw * ch];
        double s2 = 2 * Math.Pow(300 / refKm, 2), w0 = 0.02;
        Parallel.For(0, ch, cy =>
        {
            for (int cx = 0; cx < cw; cx++)
            {
                double sw = w0, sv = 0;
                foreach (var (x, y, lr) in pts)
                {
                    double d2 = (cx * cell - x) * (cx * cell - x) + (cy * cell - y) * (cy * cell - y);
                    double w = Math.Exp(-d2 / s2);
                    sw += w; sv += w * lr;
                }
                f[cy * cw + cx] = (float)(sv / sw);
            }
        });
        Parallel.For(0, H, y =>
        {
            int cy = y / cell; double ty = (y % cell) / (double)cell;
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (!isLand[i]) continue;
                int cx = x / cell; double tx = (x % cell) / (double)cell;
                double v = (1 - ty) * ((1 - tx) * f[cy * cw + cx] + tx * f[cy * cw + cx + 1]) + ty * ((1 - tx) * f[(cy + 1) * cw + cx] + tx * f[(cy + 1) * cw + cx + 1]);
                double k = Math.Exp(v);
                bool sand = (biome[i] == EarthBase.Desert || biome[i] == EarthBase.Shrub) && dens[i] < 1;
                if (sand) k = Math.Min(k, 1);
                dens[i] = (float)(dens[i] * k);
            }
        });
    }

    /// <summary>Land within each road's half width of its line.</summary>
    static bool[] RouteMask(List<RouteDef> routes, bool[] isLand, int W, int H, EarthGrid grid)
    {
        var mask = new bool[W * H];
        foreach (var r in routes)
        {
            double half = r.WidthKm / 2 / grid.LinearKmPerPxAt(r.Points.Length > 0 ? r.Points[0][1] : 0);
            for (int k = 0; k + 1 < r.Points.Length; k++)
            {
                var (x0, y0) = grid.ToPx(r.Points[k][0], r.Points[k][1]);
                var (x1, y1) = grid.ToPx(r.Points[k + 1][0], r.Points[k + 1][1]);
                int minX = (int)Math.Max(0, Math.Min(x0, x1) - half - 1), maxX = (int)Math.Min(W - 1, Math.Max(x0, x1) + half + 1);
                int minY = (int)Math.Max(0, Math.Min(y0, y1) - half - 1), maxY = (int)Math.Min(H - 1, Math.Max(y0, y1) + half + 1);
                double dx = x1 - x0, dy = y1 - y0, len2 = Math.Max(1e-9, dx * dx + dy * dy);
                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        double t = Math.Clamp(((x - x0) * dx + (y - y0) * dy) / len2, 0, 1);
                        double ex = x0 + t * dx - x, ey = y0 + t * dy - y;
                        if (ex * ex + ey * ey <= half * half && isLand[y * W + x]) mask[y * W + x] = true;
                    }
            }
        }
        return mask;
    }

    /// <summary>
    /// Each land pixel belongs to the region of its nearest gazetteer place (over land); where a region gives its
    /// population, the model's density there is scaled towards it (partially: the model still shapes the inside).
    /// </summary>
    static void ScaleToRegions(float[] dens, byte[] cls, int W, int H, List<(int Pixel, GzPlace Place)> places, Gazetteer gz,
                               double[] rowKm2, float[] distPlace, double[] reachPx, List<string> notes, Action<string> step)
    {
        step("Scaling density to the gazetteer's regional populations");
        int N = W * H;
        var unit = new byte[N];
        for (int i = 0; i < N; i++) unit[i] = 1;
        var landCls = new byte[N];
        for (int i = 0; i < N; i++) landCls[i] = cls[i] == ClsWater ? (byte)0 : (byte)1;
        var seeds = places.Select(t => t.Pixel).ToList();
        var near = Raster.Grow(W, H, landCls, seeds, unit);
        var regionIdx = new Dictionary<string, int>();
        foreach (var r in gz.PopRegions) regionIdx.TryAdd(r.Id, regionIdx.Count);
        var placeRegion = places.Select(t => t.Place.RegionId != null && regionIdx.TryGetValue(t.Place.RegionId, out var k) ? k : -1).ToArray();
        var model = new double[regionIdx.Count];
        var areaKm = new double[regionIdx.Count];
        for (int i = 0; i < N; i++)
        {
            if (cls[i] == ClsWater || near[i] < 0 || distPlace[i] > reachPx[i / W]) continue;
            int r = placeRegion[near[i]];
            if (r < 0) continue;
            model[r] += dens[i] * rowKm2[i / W]; areaKm[r] += rowKm2[i / W];
        }
        var factor = new double[regionIdx.Count];
        double mean = 0; int nm = 0;
        foreach (var r in gz.PopRegions)
        {
            int k = regionIdx[r.Id];
            if (r.PopulationK <= 0 || model[k] <= 0) { factor[k] = double.NaN; continue; }
            factor[k] = r.PopulationK * 1000 / model[k];
            mean += Math.Log(factor[k]); nm++;
        }
        if (nm == 0) return;
        mean /= nm;
        for (int k = 0; k < factor.Length; k++) factor[k] = double.IsNaN(factor[k]) ? 1 : Math.Exp(0.75 * (Math.Log(factor[k]) - mean));
        for (int i = 0; i < N; i++)
        {
            if (cls[i] != ClsLand || near[i] < 0 || distPlace[i] > reachPx[i / W]) continue;
            int r = placeRegion[near[i]];
            if (r >= 0) dens[i] *= (float)factor[r];
        }
        notes.Add($"density scaled to {nm} regional populations");
    }

    /// <summary>Unlabelled land (islands without a seed) joins the province of the nearest labelled land across water.</summary>
    static void AttachIslands(int[] label, bool[] isLand, int[] comp, int W, int H, int reach)
    {
        int N = W * H;
        // Only islands with no province at all: unlabelled settled land inside a wasteland is not an island and gets
        // a province of its own later (it must not join the wasteland around it).
        var hasLabel = new HashSet<int>();
        for (int i = 0; i < N; i++) if (isLand[i] && label[i] >= 0) hasLabel.Add(comp[i]);
        var from = new int[N];
        var depth = new int[N];
        Array.Fill(from, -1);
        var queue = new int[N];
        int head = 0, tail = 0;
        for (int i = 0; i < N; i++)
            if (isLand[i] && label[i] >= 0) { from[i] = label[i]; queue[tail++] = i; }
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
                if (from[j] >= 0) return;
                if (isLand[j] && (label[j] >= 0 || hasLabel.Contains(comp[j]))) return;
                int d = isLand[j] ? 0 : depth[i] + 1;
                if (d > reach) return;
                from[j] = from[i]; depth[j] = d;
                if (isLand[j]) label[j] = from[i];
                queue[tail++] = j;
            }
        }
    }

    /// <summary>
    /// Regions of passable land that are not connected, through passable land, water and the straits, to the largest
    /// such network become wasteland and join the wasteland region they share most border with. Returns how many.
    /// </summary>
    static int FoldUnreachable(int[] label, byte[] cls, int W, int H, int nLabels, IEnumerable<((double X, double Y) A, (double X, double Y) B)> straits)
    {
        var type = new byte[nLabels];
        var area = new long[nLabels];
        for (int i = 0; i < label.Length; i++) { area[label[i]]++; type[label[i]] = cls[i]; }
        var parent = new int[nLabels];
        for (int l = 0; l < nLabels; l++) parent[l] = l;
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        void Union(int a, int c) { a = Find(a); c = Find(c); if (a != c) parent[Math.Max(a, c)] = Math.Min(a, c); }
        var wasteBorder = new Dictionary<long, int>();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (x + 1 < W) Link(i, i + 1);
                if (y + 1 < H) Link(i, i + W);
            }
        void Link(int i, int j)
        {
            int a = label[i], c = label[j];
            if (a == c) return;
            bool pa = type[a] != ClsWaste, pc = type[c] != ClsWaste;
            if (pa && pc) Union(a, c);
            else if (pa != pc)
            {
                int land = pa ? a : c, waste = pa ? c : a;
                long k = ((long)land << 32) | (uint)waste;
                wasteBorder[k] = wasteBorder.GetValueOrDefault(k) + 1;
            }
        }
        foreach (var (sa, sb) in straits)
        {
            int ia = (int)Math.Clamp(sa.Y, 0, H - 1) * W + (int)Math.Clamp(sa.X, 0, W - 1), ib = (int)Math.Clamp(sb.Y, 0, H - 1) * W + (int)Math.Clamp(sb.X, 0, W - 1);
            if (type[label[ia]] == ClsLand && type[label[ib]] == ClsLand) Union(label[ia], label[ib]);
        }
        var compArea = new Dictionary<int, long>();
        for (int l = 0; l < nLabels; l++) if (area[l] > 0 && type[l] != ClsWaste) compArea[Find(l)] = compArea.GetValueOrDefault(Find(l)) + area[l];
        if (compArea.Count == 0) return 0;
        int main = compArea.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key;
        var target = new int[nLabels];
        int n = 0;
        for (int l = 0; l < nLabels; l++)
        {
            target[l] = l;
            if (area[l] == 0 || type[l] != ClsLand || Find(l) == main) continue;
            n++;
            target[l] = -1;
            int best = 0;
            foreach (var (k, cnt) in wasteBorder)
                if ((int)(k >> 32) == l && cnt > best) { best = cnt; target[l] = (int)(k & 0xFFFFFFFF); }
        }
        if (n == 0) return 0;
        for (int i = 0; i < label.Length; i++)
        {
            int t = target[label[i]];
            if (t == label[i]) continue;
            if (cls[i] == ClsLand) cls[i] = ClsWaste;
            if (t >= 0) label[i] = t;
        }
        return n;
    }

    /// <summary>
    /// A city or town whose owner loses its province's vote (EarthHistory's place weights) and holds none of the
    /// neighbouring provinces either is an enclave: it gets a small province carved around it (EnclaveRadiusKm, grown
    /// until it has EnclaveMinPx pixels, clipped to land and to the parent province, never more than half of it).
    /// The EnclaveMax largest by population are carved; the rest are listed.
    /// </summary>
    /// <summary>
    /// SplitSharedProvinces: each polity (by its places' owner) and each population region whose places win no province
    /// by weight cuts the province where its places weigh most. The province's pixels go to the nearest of its places
    /// (a breadth-first search inside the province from every place at once), the claimant's places against all the
    /// others; the claimant's part becomes a province of its own if both parts keep at least minPx pixels.
    /// </summary>
    static void SplitShared(int[] label, byte[] cls, int W, int H, ref int nextLabel, List<(int Pixel, GzPlace Place)> places, EarthGrid grid,
                            int minPx, HashSet<int> keep, List<string> notes)
    {
        int N = W * H;
        var byLabel = new Dictionary<int, List<int>>();
        for (int k = 0; k < places.Count; k++)
        {
            int px = places[k].Pixel;
            if (cls[px] != ClsLand || places[k].Place.Uninhabited) continue;
            int l = label[px];
            if (!byLabel.TryGetValue(l, out var list)) byLabel[l] = list = new List<int>();
            list.Add(k);
        }
        string? Winner(List<int> ks, Func<GzPlace, string?> f)
        {
            var w = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (int k in ks) if (f(places[k].Place) is { Length: > 0 } v) w[v] = w.GetValueOrDefault(v) + EarthHistory.PlaceWeight(places[k].Place);
            return w.Count == 0 ? null : w.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).First().Key;
        }
        var fields = new (string Kind, Func<GzPlace, string?> F)[] { ("polity", pl => pl.Owner), ("region", pl => pl.RegionId) };
        var area = new Dictionary<int, int>();
        foreach (int l in byLabel.Keys) area[l] = 0;
        for (int i = 0; i < N; i++) if (area.ContainsKey(label[i])) area[label[i]]++;
        int split = 0;
        foreach (var (kind, f) in fields)
        {
            var wins = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (l, ks) in byLabel) if (Winner(ks, f) is { } w) wins.Add(w);
            var claimants = byLabel.Values.SelectMany(ks => ks).Select(k => f(places[k].Place)).Where(v => !string.IsNullOrEmpty(v) && !wins.Contains(v!))
                .Distinct().OrderBy(v => v, StringComparer.Ordinal).ToList();
            foreach (var c in claimants)
            {
                // The province where the claimant's places weigh most (not an enclave or island province).
                int best = -1; double bw = 0;
                foreach (var (l, ks) in byLabel.OrderBy(kv => kv.Key))
                {
                    if (keep.Contains(l)) continue;
                    double w = ks.Where(k => f(places[k].Place) == c).Sum(k => EarthHistory.PlaceWeight(places[k].Place));
                    if (w > bw) { bw = w; best = l; }
                }
                if (best < 0) continue;
                var ks0 = byLabel[best];
                // Nearest place inside the province: the claimant's (1) or another's (0).
                var seen = new Dictionary<int, sbyte>();
                var queue = new Queue<int>();
                foreach (int k in ks0)
                {
                    int px = places[k].Pixel;
                    if (seen.ContainsKey(px)) continue;
                    seen[px] = (sbyte)(f(places[k].Place) == c ? 1 : 0);
                    queue.Enqueue(px);
                }
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue();
                    int x = i % W, y = i / W;
                    foreach (int j in new[] { y > 0 ? i - W : -1, y < H - 1 ? i + W : -1, x > 0 ? i - 1 : grid.Wraps ? i + W - 1 : -1, x < W - 1 ? i + 1 : grid.Wraps ? i - W + 1 : -1 })
                    {
                        if (j < 0 || label[j] != best || seen.ContainsKey(j)) continue;
                        seen[j] = seen[i];
                        queue.Enqueue(j);
                    }
                }
                int mine = seen.Count(kv => kv.Value == 1), rest = area[best] - mine;
                if (mine < minPx || rest < minPx) { notes.Add($"split: {kind} {c} wins no province; the one where its places weigh most is too small to cut ({mine} and {rest} pixels)"); continue; }
                int nl = nextLabel++;
                foreach (var (i, s) in seen) if (s == 1) label[i] = nl;
                var moved = ks0.Where(k => f(places[k].Place) == c).ToList();
                byLabel[best] = ks0.Where(k => f(places[k].Place) != c).ToList();
                byLabel[nl] = moved;
                area[best] = rest; area[nl] = mine;
                split++;
                notes.Add($"split: {kind} {c} won no province; it takes {mine} of {mine + rest} pixels of the province of {places[ks0.OrderByDescending(k => places[k].Place.Weight).First()].Place.Name}");
            }
        }
        notes.Add($"shared provinces cut for polities and regions that won none: {split}");
    }

    /// <summary>Modelled density of a carved island with no land of its own in the raster (a settled coast's).</summary>
    const double IslandDensity = 10;

    /// <summary>
    /// Islands below the grain (EarthMapOptions.IslandProvinces): each gazetteer place standing on land too small for a
    /// province of its own (a component below the island-seed size, which would join the nearest province across the
    /// water) or on no land in the raster at all is an island place; places of one population region within
    /// IslandLinkKm of each other (or on one islet) are a group, and an islands.json entry joins the groups it names
    /// (by region, or by a place within its radius_km) and gives the group its name and true area. Entries no place
    /// reaches are islands with no gazetteer place (Bermuda, uninhabited in 1337). Each group or entry becomes one
    /// province: its islets' own pixels and a disc of IslandRadiusPx around each place and point, over water only and
    /// never touching other land or another island. An uninhabited entry whose point already lies on a province's land
    /// (the Azores, Madeira) is recorded without carving, for the history to leave with nobody.
    /// </summary>
    static void CarveIslands(int[] label, byte[] cls, bool[] isLand, byte[] land, int[] comp, List<int> cSize, int W, int H, ref int nextLabel,
                             Gazetteer gz, List<IslandDef> defs, EarthGrid grid, EarthMapOptions o, int islandSeed, double[] rowKm2,
                             HashSet<int> enclaveLabels, List<string> notes, List<EarthIsland> islands)
    {
        int N = W * H;
        // 1. Island places.
        var pls = new List<(GzPlace Pl, int X, int Y, int Comp)>();
        var shoreDefs = defs.Where(d => d.NearShore).ToList();
        foreach (var pl in gz.Places)
        {
            var (fx, fy) = grid.ToPx(pl.Lon, pl.Lat);
            int x = (int)Math.Floor(fx), y = (int)Math.Floor(fy);
            if (x < 0 || y < 0 || x >= W || y >= H) continue;
            // An uninhabited place, or one that gives an island below a province's size (island_km2), marks its island
            // exactly (a rock or an atoll off a coast is not the coast); so does a place in the water by a near-shore
            // entry (Tenochtitlan). A larger island's place snaps to the land like any other.
            bool byShore = !isLand[y * W + x] && shoreDefs.Any(d => new[] { new[] { d.Lon, d.Lat } }.Concat(d.Points ?? Array.Empty<double[]>())
                               .Any(q => q.Length >= 2 && EarthGrid.GreatCircleKm(q[0], q[1], pl.Lon, pl.Lat) <= d.RadiusKm));
            if (byShore) { pls.Add((pl, x, y, -1)); continue; }
            int px = NearestLand(isLand, W, H, x, y, pl.Uninhabited || pl.IslandKm2 < o.IslandSeedKm2 ? 1 : 12);
            if (px >= 0)
            {
                if (enclaveLabels.Contains(label[px]) || cSize[comp[px]] >= islandSeed) continue;
                pls.Add((pl, x, y, comp[px]));
            }
            else pls.Add((pl, x, y, -1));
        }
        // 2. Groups: one population region (else owner, else people) within the link distance, or one islet.
        var parent = Enumerable.Range(0, pls.Count + defs.Count).ToArray();
        int Find(int a) { while (parent[a] != a) a = parent[a] = parent[parent[a]]; return a; }
        void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[Math.Max(a, b)] = Math.Min(a, b); }
        // One region and one holder: two lordships' islets (La Gomera, El Hierro) stay two provinces; an uninhabited
        // place is an island of its own (it joins others only on one islet or through an entry).
        string Key(GzPlace pl) => pl.Uninhabited ? "uninhabited:" + pl.Name :
            (pl.RegionId ?? "") + "|" + (pl.Owner is { Length: > 0 } ow ? ow : pl.People is { Length: > 0 } pe ? "people:" + pe : "place:" + pl.Name);
        for (int a = 0; a < pls.Count; a++)
            for (int b = a + 1; b < pls.Count; b++)
                if ((pls[a].Comp >= 0 && pls[a].Comp == pls[b].Comp) ||
                    (Key(pls[a].Pl) == Key(pls[b].Pl) && EarthGrid.GreatCircleKm(pls[a].Pl.Lon, pls[a].Pl.Lat, pls[b].Pl.Lon, pls[b].Pl.Lat) <= o.IslandLinkKm))
                    Union(a, b);
        // 3. Entries: each joins the groups it names; an entry no place reaches stands alone.
        bool RegionIs(string? id, string? want) => id != null && want != null && (id == want || id.EndsWith(":" + want, StringComparison.Ordinal));
        var defPoints = defs.Select(d => new[] { new[] { d.Lon, d.Lat } }.Concat(d.Points ?? Array.Empty<double[]>()).Where(q => q.Length >= 2).ToList()).ToList();
        // Each entry's points: on land big enough for a province (an island the map already has: recorded, not drawn),
        // on an islet (drawn with its pixels), or in the sea (drawn).
        var defBig = new List<int>[defs.Count];
        var defSmall = new List<(int X, int Y, int Comp)>[defs.Count];
        for (int d = 0; d < defs.Count; d++)
        {
            var def = defs[d];
            for (int a = 0; a < pls.Count; a++)
                if (RegionIs(pls[a].Pl.RegionId, def.Region) ||
                    defPoints[d].Any(q => EarthGrid.GreatCircleKm(q[0], q[1], pls[a].Pl.Lon, pls[a].Pl.Lat) <= def.RadiusKm))
                    Union(pls.Count + d, a);
            defBig[d] = new List<int>();
            defSmall[d] = new List<(int, int, int)>();
            foreach (var q in defPoints[d])
            {
                var (fx, fy) = grid.ToPx(q[0], q[1]);
                int x = (int)Math.Floor(fx), y = (int)Math.Floor(fy);
                if (x < 0 || y < 0 || x >= W || y >= H) { notes.Add($"island {def.Name}: a point ({q[1]}, {q[0]}) is off the map"); continue; }
                int at = NearestLand(isLand, W, H, x, y, def.NearShore ? 0 : 2);
                if (at >= 0 && (cSize[comp[at]] >= islandSeed || enclaveLabels.Contains(label[at]))) { if (!defBig[d].Contains(label[at])) defBig[d].Add(label[at]); }
                else defSmall[d].Add((x, y, at >= 0 ? comp[at] : -1));
            }
        }
        var units = new SortedDictionary<int, (List<int> Places, List<int> Defs)>();
        for (int a = 0; a < pls.Count + defs.Count; a++)
        {
            int r = Find(a);
            if (!units.TryGetValue(r, out var u)) units[r] = u = (new List<int>(), new List<int>());
            if (a < pls.Count) u.Places.Add(a); else u.Defs.Add(a - pls.Count);
        }
        // 4. Footprints.
        var regionPlaces = gz.Places.Where(pl => pl.RegionId != null).GroupBy(pl => pl.RegionId!).ToDictionary(g => g.Key, g => g.Count());
        var carved = new int[N];
        Array.Fill(carved, -1);
        var wantComp = new bool[cSize.Count];
        foreach (var u in units.Values) foreach (int a in u.Places) if (pls[a].Comp >= 0) wantComp[pls[a].Comp] = true;
        var compPixels = new Dictionary<int, List<int>>();
        for (int i = 0; i < N; i++)
            if (isLand[i] && wantComp[comp[i]]) { if (!compPixels.TryGetValue(comp[i], out var l)) compPixels[comp[i]] = l = new List<int>(); l.Add(i); }
        int rr = (int)Math.Ceiling(o.IslandRadiusPx);
        double r2 = o.IslandRadiusPx * o.IslandRadiusPx;
        int Wrap(int x) => grid.Wraps ? ((x % W) + W) % W : x;
        int unitNo = 0;
        foreach (var (_, u) in units)
        {
            var def = u.Defs.Count > 0 ? defs[u.Defs[0]] : null;
            // Islands of an entry the map already has: an uninhabited one is recorded for the history (with nobody).
            foreach (int d in u.Defs)
                if (!defs[d].Inhabited && u.Places.Count == 0)
                    foreach (int l in defBig[d])
                        islands.Add(new EarthIsland { Name = defs[d].Name, Km2 = defs[d].Km2, Inhabited = false, Carved = false, Province = l, Source = defs[d].Source });
            if (u.Places.Count == 0 && u.Defs.All(d => defSmall[d].Count == 0)) continue;
            var comps = u.Places.Select(a => pls[a].Comp).Where(c => c >= 0).Distinct().ToHashSet();
            var pts = u.Places.Select(a => (pls[a].X, pls[a].Y)).ToList();
            foreach (int d in u.Defs)
                foreach (var (x, y, c) in defSmall[d])
                {
                    pts.Add((x, y));
                    if (c >= 0) comps.Add(c);
                }
            var foot = new List<int>();
            double landKm2 = 0;
            foreach (int c in comps)
                foreach (int i in compPixels.GetValueOrDefault(c) ?? CompPixels(c))
                    if (carved[i] < 0) { foot.Add(i); landKm2 += rowKm2[i / W]; }
            bool OtherLand(int j) => (isLand[j] && !comps.Contains(comp[j]) && carved[j] < 0) || (carved[j] >= 0 && carved[j] != unitNo);
            foreach (var (x0, y0) in pts)
                for (int dy = -rr; dy <= rr; dy++)
                    for (int dx = -rr; dx <= rr; dx++)
                    {
                        if (dx * dx + dy * dy > r2) continue;
                        int y = y0 + dy, x = Wrap(x0 + dx);
                        if (y < 1 || y >= H - 1 || x < 0 || x >= W) continue;
                        int i = y * W + x;
                        if (isLand[i] || carved[i] >= 0) continue;
                        bool clear = true;
                        for (int ey = -1; ey <= 1 && clear; ey++)
                            for (int ex = -1; ex <= 1 && clear; ex++)
                            {
                                int xx = Wrap(x + ex);
                                if (xx < 0 || xx >= W) continue;
                                int j = (y + ey) * W + xx;
                                if (OtherLand(j)) clear = false;
                            }
                        if (!clear) continue;
                        carved[i] = unitNo; foot.Add(i);
                    }
            // A near-shore entry keeps its points' own pixels where the disc left none (a lake island beside the shore).
            if (foot.Count == 0)
                foreach (int d in u.Defs.Where(d => defs[d].NearShore))
                    foreach (var (x, y, _) in defSmall[d])
                    {
                        int i = y * W + x;
                        if (!isLand[i] && carved[i] < 0 && !foot.Contains(i)) foot.Add(i);
                    }
            foreach (int i in foot) carved[i] = unitNo;
            var places = u.Places.Select(a => pls[a].Pl).ToList();
            string? region = places.GroupBy(pl => pl.RegionId).Where(g => g.Key != null).OrderByDescending(g => g.Sum(pl => pl.Weight + 1)).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key).FirstOrDefault()
                             ?? (def?.Region is { } dr ? gz.PopRegions.FirstOrDefault(r => RegionIs(r.Id, dr))?.Id : null);
            // The entry's name; else the region's where every place of the region is on this island (the Maldives); else
            // the main place's (Key West, Corn Islands, Navassa).
            bool wholeRegion = region != null && regionPlaces.GetValueOrDefault(region) == places.Count(pl => pl.RegionId == region) && places.All(pl => !pl.Uninhabited);
            string name = def?.Name ?? (wholeRegion ? gz.PopRegions.FirstOrDefault(r => r.Id == region)?.Name : null)
                          ?? places.OrderByDescending(pl => pl.Weight).ThenBy(pl => pl.Name, StringComparer.Ordinal).First().Name;
            if (foot.Count == 0) { notes.Add($"island {name}: no water around it to draw it in; left out"); unitNo++; continue; }
            // The entry's area where the province is the whole entry; where part of it is already on the map (Cape Verde's
            // larger islands), the drawn part's own land.
            bool whole = def != null && def.Km2 > 0 && u.Defs.All(d => defBig[d].Count == 0);
            // Else the gazetteer's island_km2 on the group's places, added up (the Pacific's atolls).
            bool given = !whole && places.Any(pl => pl.IslandKm2 > 0);
            double km2 = whole ? def!.Km2 : given ? places.Sum(pl => Math.Max(0, pl.IslandKm2 ?? 0)) : landKm2 > 0 ? Math.Round(landKm2) : 10 * Math.Max(1, places.Count);
            string source = whole ? def!.Source : given ? "the gazetteer's island_km2" : landKm2 > 0 ? "the land raster's area" + (def == null ? " (no entry in src/map/islands.json)" : "") : "no area known: 10 km² a place (add it to src/map/islands.json)";
            if (!whole && !given && landKm2 <= 0) notes.Add($"island {name} ({string.Join(", ", places.Select(pl => pl.Name))}): no area known, add it to src/map/islands.json");
            int nl = nextLabel++;
            foreach (int i in foot)
            {
                label[i] = nl;
                if (!isLand[i]) { isLand[i] = true; land[i] = 1; }
                cls[i] = ClsLand;
            }
            var dwellers = places.Where(pl => !pl.Uninhabited).ToList();
            bool inhabited = (def?.Inhabited ?? true) && (dwellers.Count > 0 || places.Count == 0);
            if (!inhabited && dwellers.Count > 0) { notes.Add($"island {name}: listed as uninhabited, but gazetteer places stand on it ({string.Join(", ", dwellers.Select(pl => pl.Name))}); inhabited"); inhabited = true; }
            islands.Add(new EarthIsland { Name = name, Region = inhabited ? region : null, Km2 = km2, Inhabited = inhabited, Carved = true, Province = nl, Places = places.Count, Source = source });
            unitNo++;
        }
        notes.Add($"islands below the grain: {islands.Count(x => x.Carved)} carved ({islands.Count(x => x.Carved && x.Inhabited)} inhabited, " +
                  $"{islands.Count(x => x.Carved && !x.Inhabited)} uninhabited), {islands.Count(x => !x.Carved)} uninhabited islands already on the map");

        List<int> CompPixels(int c)
        {
            var l = new List<int>();
            for (int i = 0; i < N; i++) if (isLand[i] && comp[i] == c) l.Add(i);
            return compPixels[c] = l;
        }
    }

    static void CarveEnclaves(int[] label, byte[] cls, int W, int H, ref int nextLabel, List<(int Pixel, GzPlace Place)> places,
                              EarthMapOptions o, EarthGrid grid, List<string> notes, List<EarthEnclave> enclaves)
    {
        int L = nextLabel;
        var area = new int[L];
        for (int i = 0; i < label.Length; i++) area[label[i]]++;
        var inLabel = new Dictionary<int, List<int>>();
        for (int k = 0; k < places.Count; k++)
        {
            int px = places[k].Pixel;
            if (cls[px] != ClsLand) continue;
            int l = label[px];
            if (!inLabel.TryGetValue(l, out var list)) inLabel[l] = list = new List<int>();
            list.Add(k);
        }
        var winner = new Dictionary<int, string>();
        foreach (var (l, ks) in inLabel)
        {
            var w = new Dictionary<string, double>();
            foreach (int k in ks) if (places[k].Place.Owner is { Length: > 0 } ow) w[ow] = w.GetValueOrDefault(ow) + EarthHistory.PlaceWeight(places[k].Place);
            if (w.Count > 0) winner[l] = w.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).First().Key;
        }
        var adj = new Dictionary<int, HashSet<int>>();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (x + 1 < W && label[i + 1] != label[i]) Link(label[i], label[i + 1]);
                if (y + 1 < H && label[i + W] != label[i]) Link(label[i], label[i + W]);
            }
        void Link(int a, int b)
        {
            if (!adj.TryGetValue(a, out var sa)) adj[a] = sa = new HashSet<int>();
            if (!adj.TryGetValue(b, out var sb)) adj[b] = sb = new HashSet<int>();
            sa.Add(b); sb.Add(a);
        }
        // Swallowed: the town's owner loses the province. Swallowing: the town is its owner's only place in a province
        // it wins over other realms' places (Caffa over the Crimean villages), so the rest of the province goes to them.
        var cands = new List<(int K, bool Swallowed)>();
        foreach (var (l, ks) in inLabel.OrderBy(kv => kv.Key))
        {
            if (!winner.TryGetValue(l, out var win)) continue;
            var near = adj.GetValueOrDefault(l) ?? new HashSet<int>();
            foreach (int k in ks)
            {
                var pl = places[k].Place;
                if (pl.Kind is not ("city" or "town") || string.IsNullOrEmpty(pl.Owner)) continue;
                if (near.Any(n => winner.GetValueOrDefault(n) == pl.Owner)) continue;
                if (pl.Owner != win) { cands.Add((k, true)); continue; }
                bool alone = ks.All(j => j == k || places[j].Place.Owner != pl.Owner);
                double others = ks.Where(j => places[j].Place.Owner is { Length: > 0 } ow && ow != pl.Owner).Sum(j => EarthHistory.PlaceWeight(places[j].Place));
                if (alone && others >= 2.5 && area[l] >= 6 * o.EnclaveMinPx) cands.Add((k, false));
            }
        }
        // Ports first (the trading stations the rule is for: Caffa, Tana, Pera, Modon), then inland towns; within each,
        // swallowed towns before swallowing ones, then by population.
        bool Coastal(int k)
        {
            var (px, pl) = places[k];
            if (pl.Port) return true;
            int cx = px % W, cy = px / W;
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (x >= 0 && y >= 0 && x < W && y < H && cls[y * W + x] == ClsWater) return true;
                }
            return false;
        }
        var chosen = cands.OrderByDescending(c => Coastal(c.K)).ThenByDescending(c => c.Swallowed).ThenByDescending(c => places[c.K].Place.Pop)
            .ThenBy(c => places[c.K].Place.Name, StringComparer.Ordinal).ThenBy(c => c.K).Select(c => c.K).ToList();
        var swallowed = cands.Where(c => c.Swallowed).Select(c => c.K).ToHashSet();
        var carved = new List<string>(); var lost = new List<string>();
        var taken = new HashSet<int>();
        foreach (int k in chosen)
        {
            var (px, pl) = places[k];
            int parent = label[px];
            if (parent >= L) { lost.Add($"{pl.Name} ({pl.Owner}): inside the enclave carved for a bigger town"); continue; }
            if (carved.Count >= o.EnclaveMax || taken.Contains(parent) && area[parent] < 3 * o.EnclaveMinPx) { lost.Add($"{pl.Name} ({pl.Owner})"); continue; }
            int cx = px % W, cy = px / W;
            List<int> pick = new();
            for (double r = o.EnclaveRadiusKm / grid.KmPerPx; r <= 3 * o.EnclaveRadiusKm / grid.KmPerPx; r += 1)
            {
                pick.Clear();
                int ri = (int)Math.Ceiling(r);
                // Grow from the town over the parent's land only, so the enclave is one piece.
                var seen = new HashSet<int> { px };
                var q = new Queue<int>(); q.Enqueue(px);
                while (q.Count > 0)
                {
                    int i = q.Dequeue();
                    pick.Add(i);
                    int x = i % W, y = i / W;
                    foreach (int j in new[] { x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, y > 0 ? i - W : -1, y < H - 1 ? i + W : -1 })
                    {
                        if (j < 0 || seen.Contains(j) || label[j] != parent || cls[j] != ClsLand) continue;
                        int dx = j % W - cx, dy = j / W - cy;
                        if (dx * dx + dy * dy > r * r) continue;
                        seen.Add(j); q.Enqueue(j);
                    }
                }
                if (pick.Count >= o.EnclaveMinPx) break;
            }
            if (pick.Count < 4 || pick.Count * 2 > area[parent]) { lost.Add($"{pl.Name} ({pl.Owner}): its province is too small to share"); continue; }
            int nl = nextLabel++;
            foreach (int i in pick) label[i] = nl;
            area[parent] -= pick.Count;
            taken.Add(parent);
            enclaves.Add(new EarthEnclave { Name = pl.Name, Lat = pl.Lat, Lon = pl.Lon, Owner = pl.Owner!, Region = pl.Region, Province = nl, Parent = parent });
            carved.Add($"{pl.Name} ({pl.Owner}{(Coastal(k) ? ", port" : "")}{(swallowed.Contains(k) ? "" : ", took the province")}, {pick.Count * grid.KmPerPx * grid.KmPerPx:F0} km²)");
        }
        if (carved.Count > 0) notes.Add($"enclaves carved ({carved.Count}): {string.Join(", ", carved)}");
        if (lost.Count > 0) notes.Add($"enclaves not carved ({lost.Count}, left inside another realm's province): {string.Join(", ", lost)}");
    }

    static void MergeSmall(int[] label, byte[] cls, int W, int H, int nLabels, int minLand, int minSea, int[] comp, List<int> compSize)
    {
        var area = new int[nLabels];
        var type = new byte[nLabels];
        var compOf = new int[nLabels];
        for (int i = 0; i < label.Length; i++) { area[label[i]]++; type[label[i]] = cls[i]; compOf[label[i]] = comp[i]; }
        var small = new bool[nLabels];
        bool any = false;
        for (int l = 0; l < nLabels; l++)
        {
            if (area[l] == 0) continue;
            bool wholeIsland = compSize[compOf[l]] <= area[l];
            if (!wholeIsland && area[l] < (type[l] == ClsWater ? minSea : minLand)) { small[l] = true; any = true; }
        }
        if (!any) return;
        var border = new Dictionary<long, int>();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x, a = label[i];
                if (x + 1 < W) Count(a, label[i + 1], cls[i] == cls[i + 1]);
                if (y + 1 < H) Count(a, label[i + W], cls[i] == cls[i + W]);
            }
        void Count(int a, int c, bool same)
        {
            if (a == c || !same) return;
            if (small[a]) { long k = ((long)a << 32) | (uint)c; border[k] = border.GetValueOrDefault(k) + 1; }
            if (small[c]) { long k = ((long)c << 32) | (uint)a; border[k] = border.GetValueOrDefault(k) + 1; }
        }
        var target = new int[nLabels];
        for (int l = 0; l < nLabels; l++) target[l] = l;
        var best = new int[nLabels];
        foreach (var (k, cnt) in border.OrderBy(kv => kv.Key))
        {
            int a = (int)(k >> 32), c = (int)(k & 0xFFFFFFFF);
            int score = cnt + (small[c] ? 0 : 1_000_000);
            if (score > best[a]) { best[a] = score; target[a] = c; }
        }
        var final = new int[nLabels];
        for (int l = 0; l < nLabels; l++)
        {
            int t = l;
            for (int s = 0; s < 64 && target[t] != t; s++) t = target[t];
            final[l] = t;
        }
        for (int i = 0; i < label.Length; i++) label[i] = final[label[i]];
    }

    static string Classify(EarthProvinceInfo p, double cy, EarthGrid grid, double cx, bool noGazetteer)
    {
        if (p.Waste) return "wasteland";
        var bio = p.Biome;
        double lat = grid.ToLonLat(cx, cy).Lat;
        double cold = bio[EarthBase.Ice] + bio[EarthBase.Tundra];
        double woods = bio[EarthBase.Forest] + bio[EarthBase.Boreal];
        double arid = bio[EarthBase.Desert] + 0.5 * bio[EarthBase.Shrub];
        if (p.Rough > 380 || (p.Elev > 2300 && p.Rough > 220)) return "mountains";
        if (cold > 0.5 || (lat > 66.5 && woods < 0.5)) return "tundra";
        if (bio[EarthBase.Desert] > 0.45 && p.Density < 8) return "desert";
        if (p.Rough > 170 || (p.Elev > 1500 && p.Rough > 90)) return "hills";
        if (arid > 0.45 && p.River >= 2 && p.Density >= 8) return "farmland"; // irrigated valley
        if (arid > 0.5 && p.Density < 3) return "desert";
        if (woods > 0.55 && p.Density < 16) return "forest";
        if (p.Density >= 16 && p.Rough < 120) return "farmland";
        return "plains";
    }

    static string Noun(string terrain, EarthProvinceInfo p) => terrain switch
    {
        "forest" => "Forest",
        "hills" => "Hills",
        "mountains" => "Mountains",
        "desert" => "Desert",
        "tundra" => "Tundra",
        "marsh" => "Marshes",
        "wasteland" => "Wilds",
        "plains" when p.Biome[EarthBase.Grassland] + p.Biome[EarthBase.Shrub] > 0.5 => "Steppe",
        "farmland" => "Fields",
        _ => "Plain",
    };

    static string? PickGoods(EarthProvinceInfo p, string terrain, (double Lon, double Lat) at, Rng rng, string[]? absent = null)
    {
        double lat = at.Lat, lon = at.Lon;
        bool warm = lat < 47.5 && !(lon > 50 && lat > 40);
        bool wine = lat < 50.5 && lon < 45 && p.Biome[EarthBase.Desert] + p.Biome[EarthBase.Shrub] < 0.3;
        bool steppe = p.Biome[EarthBase.Grassland] + p.Biome[EarthBase.Shrub] > 0.5;
        (string, int)[] opts = terrain switch
        {
            "wasteland" => new[] { ("salt", 1) },
            "farmland" => wine ? new[] { ("grain", 6), ("wine", warm ? 3 : 2), ("livestock", 1) } : new[] { ("grain", 7), ("livestock", 2) },
            "plains" => steppe ? new[] { ("livestock", 4), ("horses", 3), ("wool", 2), ("grain", 2) }
                       : wine ? new[] { ("grain", 5), ("livestock", 2), ("wine", 1), ("wool", 1) }
                       : new[] { ("grain", 5), ("livestock", 3), ("wool", 1), ("horses", 1) },
            "forest" => lat > 57 ? new[] { ("furs", 4), ("wood", 4), ("iron", 1) } : new[] { ("wood", 6), ("livestock", 1), ("iron", 1), ("furs", 1) },
            "hills" => wine ? new[] { ("wool", 3), ("wine", 3), ("livestock", 1), ("iron", 1) } : new[] { ("wool", 4), ("livestock", 2), ("iron", 1), ("copper", 1) },
            "mountains" => new[] { ("wool", 2), ("iron", 3), ("copper", 2), ("livestock", 2), ("gold", 1), ("salt", 1) },
            "marsh" => new[] { ("fish", 3), ("salt", 2), ("livestock", 2) },
            "desert" => new[] { ("livestock", 3), ("salt", 3), ("horses", 1) },
            "tundra" => p.Coast ? new[] { ("furs", 3), ("fish", 3) } : new[] { ("furs", 5), ("livestock", 1) },
            _ => new[] { ("grain", 1) },
        };
        if (absent != null && absent.Length > 0)
        {
            // A crop zone without some goods (the Americas: no horses, iron, wool or wine): the rest keep their weights.
            var kept = opts.Where(t => Array.IndexOf(absent, t.Item1) < 0).ToArray();
            opts = kept.Length > 0 ? kept : new[] { (Array.IndexOf(absent, "grain") < 0 ? "grain" : "fish", 1) };
        }
        if (p.Coast && terrain is not ("desert" or "wasteland") && rng.Chance(0.18)) return "fish";
        int sum = opts.Sum(t => t.Item2), r = rng.Next(sum);
        foreach (var (g, w) in opts)
        {
            if (r < w) return g;
            r -= w;
        }
        return opts[0].Item1;
    }

    static int NearestNamed(int p, List<int>[] adj, bool[] named, int landCount, (double X, double Y)[] center)
    {
        // Breadth-first over land neighbours, then nearest by distance among the first named found.
        var seen = new HashSet<int> { p };
        var frontier = new List<int> { p };
        for (int depth = 0; depth < 12 && frontier.Count > 0; depth++)
        {
            var next = new List<int>();
            int best = -1; double bd = double.MaxValue;
            foreach (int q in frontier)
                foreach (int n in adj[q])
                {
                    if (n >= landCount || !seen.Add(n)) continue;
                    next.Add(n);
                    if (!named[n]) continue;
                    double dx = center[n].X - center[p].X, dy = center[n].Y - center[p].Y, d = dx * dx + dy * dy;
                    if (d < bd) { bd = d; best = n; }
                }
            if (best >= 0) return best;
            frontier = next;
        }
        return -1;
    }

    static readonly string[] Compass = { "East", "South-East", "South", "South-West", "West", "North-West", "North", "North-East" };

    /// <summary>Repeated names get a compass qualifier relative to the group's middle ("North Kazakh Steppe"), then numbers.</summary>
    static void Disambiguate(string[] names, int from, int to, (double X, double Y)[] center, bool compass)
    {
        var groups = Enumerable.Range(from, to - from).GroupBy(p => names[p]).Where(g => g.Count() > 1).ToList();
        foreach (var g in groups)
        {
            var list = g.ToList();
            double mx = list.Average(p => center[p].X), my = list.Average(p => center[p].Y);
            var taken = new HashSet<string>(StringComparer.Ordinal);
            foreach (int p in list.OrderBy(p => p))
            {
                double ang = Math.Atan2(center[p].Y - my, center[p].X - mx);
                int sector = ((int)Math.Round(ang / (Math.PI / 4)) % 8 + 8) % 8;
                double dist = Math.Sqrt((center[p].X - mx) * (center[p].X - mx) + (center[p].Y - my) * (center[p].Y - my));
                string baseName = g.Key;
                string cand = compass && dist > 8 ? $"{Compass[sector]} {baseName}" : baseName;
                if (!taken.Add(cand))
                    for (int k = 2; ; k++)
                        if (taken.Add($"{cand} {Roman(k)}")) { cand = $"{cand} {Roman(k)}"; break; }
                names[p] = cand;
            }
        }
    }

    static string Roman(int k) => k switch { 2 => "II", 3 => "III", 4 => "IV", 5 => "V", 6 => "VI", 7 => "VII", 8 => "VIII", 9 => "IX", 10 => "X", _ => k.ToString(CultureInfo.InvariantCulture) };

    /// <summary>Sea zones sharing a name are called after the nearest coast where they touch one: "North Sea off Holland".</summary>
    static void QualifySeas(string[] names, int from, int to, List<int>[] adj, (double X, double Y)[] center, int landCount)
    {
        var groups = Enumerable.Range(from, to - from).GroupBy(p => names[p]).Where(g => g.Count() > 1).ToList();
        foreach (var g in groups)
            foreach (int p in g)
            {
                int best = -1; double bd = double.MaxValue;
                foreach (int n in adj[p])
                {
                    if (n >= landCount) continue;
                    double dx = center[n].X - center[p].X, dy = center[n].Y - center[p].Y, d = dx * dx + dy * dy;
                    if (d < bd) { bd = d; best = n; }
                }
                if (best >= 0 && !names[best].Contains(' ')) names[p] = $"{g.Key} off {names[best]}";
            }
    }

    /// <summary>Metres at heightmap byte 255 (the highest land in the frame, the Pamir and Karakoram edge, is above it).</summary>
    public const double HeightmapMaxElevation = 5500;

    /// <summary>Half-resolution greyscale: sea 0..100 by depth, land 101..254 by height (the renderer's hillshade and sea tint).</summary>
    static byte[] Heightmap(EarthBase b, bool[] isLand, int W, int H)
    {
        int hw = W / 2, hh = H / 2;
        var px = new byte[hw * hh];
        Parallel.For(0, hh, y =>
        {
            for (int x = 0; x < hw; x++)
            {
                double e = 0; int nl = 0;
                for (int dy = 0; dy < 2; dy++)
                    for (int dx = 0; dx < 2; dx++)
                    {
                        int i = (y * 2 + dy) * W + x * 2 + dx;
                        e += b.Elev[i];
                        if (isLand[i]) nl++;
                    }
                e /= 4;
                // Land as the geography layers decode it (GeoGenOptions: SeaByte 100, ElevationExponent 1.6, with
                // MaxElevation = HeightmapMaxElevation), never below 101 so the coast stays where the land mask says.
                double v = nl >= 2
                    ? Math.Max(101, 100 + 155 * Math.Pow(Math.Clamp(e, 0, HeightmapMaxElevation) / HeightmapMaxElevation, 1 / 1.6))
                    : 100 * (1 - Math.Sqrt(Math.Clamp(-e, 0, 5000) / 5000));
                px[y * hw + x] = (byte)Math.Clamp(Math.Round(v), 0, 255);
            }
        });
        return Png.Encode(hw, hh, 1, px);
    }
}

/// <summary>map/enclaves.json: a town carved out as its own province (Caffa, Pera, Modon); the history step gives that
/// province to this place alone and the other places inside it to the parent province.</summary>
/// <summary>
/// An island below the map's grain with a province of its own (map/islands.json, written by earthgen map on the globe):
/// carved (a footprint drawn larger than the island, its true area in provinces.json's area_km2) or an existing
/// province an islands.json entry names (an uninhabited stepping stone big enough for the map: the Azores, Madeira).
/// The history leaves an uninhabited island with nobody and no owner.
/// </summary>
public sealed class EarthIsland
{
    public const string FilePath = "map/islands.json";
    public string Name = "";
    public string? Region;
    public double Km2;
    public bool Inhabited = true, Carved;
    public int Province, Places;
    public string Source = "";
}

public sealed class EarthEnclave
{
    public const string FilePath = "map/enclaves.json";
    public string Name = "", Owner = "", Region = "";
    public double Lat, Lon;
    public int Province, Parent;
}
