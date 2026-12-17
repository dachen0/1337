using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Where the climate's regional anomalies live: a grid of nodes, regular in km east-west (map x × campaign_km_per_pixel)
/// and in degrees of latitude, covering the provinces; and the smoothing kernels that make the yearly random fields
/// spatially coherent. Derived from the map and the defines, never saved. Nothing here depends on the map's shape:
/// only on the provinces' latitude and east-west position. On a map that wraps (the globe) the east-west axis is a
/// circle of <see cref="SpanKm"/>: the nodes go round it and the kernels measure across the seam.
/// </summary>
public sealed class ClimateGrid
{
    public int Nx, Ny;
    public double StepKm, StepLat, LatMin;
    /// <summary>Length of the east-west axis where it closes on itself (the globe, MapData.EastKmSpan); 0 on a map with edges.</summary>
    public double SpanKm;
    public double[] NodeKm = Array.Empty<double>(), NodeLat = Array.Empty<double>();
    /// <summary>Nodes that are the nearest node of at least one land province.</summary>
    public bool[] NodeLand = Array.Empty<bool>();
    /// <summary>Row-normalised smoothing kernels (n × n): temperature (broad), moisture and winter (zonal, with a seesaw).</summary>
    public double[] KTemp = Array.Empty<double>(), KWet = Array.Empty<double>(), KWinter = Array.Empty<double>();
    public int Count => Nx * Ny;

    public static ClimateGrid Build(Defines d, int n, Func<int, double> km, Func<int, double> lat, Func<int, bool> land, double spanKm = 0)
    {
        double maxKm = 1, latMin = double.MaxValue, latMax = double.MinValue;
        for (int p = 0; p < n; p++)
        {
            maxKm = Math.Max(maxKm, km(p));
            double l = lat(p);
            latMin = Math.Min(latMin, l);
            latMax = Math.Max(latMax, l);
        }
        if (latMin > latMax) { latMin = 0; latMax = 1; }
        var g = new ClimateGrid
        {
            Nx = spanKm > 0 ? Math.Max(3, (int)Math.Ceiling(spanKm / d.ClimateNodeKm)) : Math.Max(2, (int)Math.Ceiling(maxKm / d.ClimateNodeKm) + 1),
            Ny = Math.Max(2, (int)Math.Ceiling((latMax - latMin) / d.ClimateNodeLat) + 1),
            LatMin = latMin,
            SpanKm = Math.Max(0, spanKm),
        };
        // Round the globe the nodes are Nx steps apart with no node repeated at the seam; on a map with edges the
        // first and last nodes sit on its edges.
        g.StepKm = spanKm > 0 ? spanKm / g.Nx : maxKm / (g.Nx - 1);
        g.StepLat = Math.Max(1e-6, (latMax - latMin) / (g.Ny - 1));
        int c = g.Count;
        g.NodeKm = new double[c];
        g.NodeLat = new double[c];
        g.NodeLand = new bool[c];
        for (int j = 0; j < g.Ny; j++)
            for (int i = 0; i < g.Nx; i++)
            {
                g.NodeKm[j * g.Nx + i] = i * g.StepKm;
                g.NodeLat[j * g.Nx + i] = latMin + j * g.StepLat;
            }
        for (int p = 0; p < n; p++) if (land(p)) g.NodeLand[g.Nearest(km(p), lat(p))] = true;
        // Kernel lengths are half the correlation lengths (smoothing white noise with a Gaussian of length l gives a
        // field whose correlation falls to 1/e at 2l).
        g.KTemp = g.Kernel(d.ClimateTempKm / 2, d.ClimateTempLat / 2, 0);
        g.KWet = g.Kernel(d.ClimateWetKm / 2, d.ClimateWetLat / 2, d.ClimateSeesaw);
        g.KWinter = g.Kernel(d.ClimateWetKm / 2, d.ClimateWetLat / 2, d.ClimateSeesaw);
        return g;
    }

    /// <summary>
    /// Gaussian smoothing (difference of Gaussians with a seesaw: the wide negative part makes neighbouring regions
    /// a few thousand km apart move against each other), each row scaled so the field has unit variance at the node.
    /// </summary>
    double[] Kernel(double lKm, double lLat, double seesaw)
    {
        int c = Count;
        var k = new double[c * c];
        for (int a = 0; a < c; a++)
        {
            double s2 = 0;
            for (int b = 0; b < c; b++)
            {
                double ex = Math.Abs(NodeKm[a] - NodeKm[b]);
                if (SpanKm > 0) ex = Math.Min(ex, SpanKm - ex); // across the seam
                double dx = ex / lKm, dl = (NodeLat[a] - NodeLat[b]) / lLat;
                double d2 = dx * dx + dl * dl;
                double v = Math.Exp(-d2 / 2) - seesaw * 0.25 * Math.Exp(-d2 / 8);
                k[a * c + b] = v;
                s2 += v * v;
            }
            double norm = s2 > 0 ? 1 / Math.Sqrt(s2) : 0;
            for (int b = 0; b < c; b++) k[a * c + b] *= norm;
        }
        return k;
    }

    /// <summary>
    /// Variance of a bilinear mix of four nodes of a unit-variance field smoothed by this kernel (below 1 where the
    /// nodes are not perfectly correlated): provinces divide by its square root so every place has unit variance.
    /// </summary>
    public double MixVariance(double[] kernel, ReadOnlySpan<int> nodes, ReadOnlySpan<double> w)
    {
        int c = Count;
        double v = 0;
        for (int a = 0; a < nodes.Length; a++)
            for (int b = 0; b < nodes.Length; b++)
            {
                if (w[a] == 0 || w[b] == 0) continue;
                double cov = 0;
                int ra = nodes[a] * c, rb = nodes[b] * c;
                for (int j = 0; j < c; j++) cov += kernel[ra + j] * kernel[rb + j];
                v += w[a] * w[b] * cov;
            }
        return v;
    }

    public int Nearest(double km, double lat)
    {
        int i = SpanKm > 0 ? (((int)Math.Round(km / StepKm)) % Nx + Nx) % Nx : Math.Clamp((int)Math.Round(km / StepKm), 0, Nx - 1);
        int j = Math.Clamp((int)Math.Round((lat - LatMin) / StepLat), 0, Ny - 1);
        return j * Nx + i;
    }

    /// <summary>The four nodes around a point and their bilinear weights.</summary>
    public void Corners(double km, double lat, Span<int> nodes, Span<double> w)
    {
        if (SpanKm > 0)
        {
            // Round the globe: the node east of the last is the first.
            double gx = (km % SpanKm + SpanKm) % SpanKm / StepKm, gy = Math.Clamp((lat - LatMin) / StepLat, 0, Ny - 1 - 1e-9);
            int i0 = Math.Min(Nx - 1, (int)gx), i1 = (i0 + 1) % Nx, j0 = Math.Min(Ny - 2, (int)gy);
            double ux = gx - i0, uy = gy - j0;
            nodes[0] = j0 * Nx + i0; w[0] = (1 - ux) * (1 - uy);
            nodes[1] = j0 * Nx + i1; w[1] = ux * (1 - uy);
            nodes[2] = (j0 + 1) * Nx + i0; w[2] = (1 - ux) * uy;
            nodes[3] = (j0 + 1) * Nx + i1; w[3] = ux * uy;
            return;
        }
        double fx = Math.Clamp(km / StepKm, 0, Nx - 1 - 1e-9), fy = Math.Clamp((lat - LatMin) / StepLat, 0, Ny - 1 - 1e-9);
        int i = Math.Min(Nx - 2, (int)fx), j = Math.Min(Ny - 2, (int)fy);
        double tx = fx - i, ty = fy - j;
        nodes[0] = j * Nx + i; w[0] = (1 - tx) * (1 - ty);
        nodes[1] = j * Nx + i + 1; w[1] = tx * (1 - ty);
        nodes[2] = (j + 1) * Nx + i; w[2] = (1 - tx) * ty;
        nodes[3] = (j + 1) * Nx + i + 1; w[3] = tx * ty;
    }

    /// <summary>A spatially smooth random field with unit variance at each node.</summary>
    public double[] Field(double[] kernel, Rng rng)
    {
        int c = Count;
        var white = new double[c];
        for (int b = 0; b < c; b++) white[b] = rng.Gaussian();
        var f = new double[c];
        for (int a = 0; a < c; a++)
        {
            double s = 0;
            int row = a * c;
            for (int b = 0; b < c; b++) s += kernel[row + b] * white[b];
            f[a] = s;
        }
        return f;
    }
}

/// <summary>
/// The climate's own processes (docs/design/climate_change.md), on the grid and for the world, with no reference to
/// provinces, dates or other systems: a century-scale wander, decadal regional anomalies, the year's summer, winter and
/// moisture patterns, the monsoon index and volcanic eruptions. Pure functions of the state, the grid and the defines.
/// </summary>
public static class ClimateModel
{
    /// <summary>A new climate in its long-run (stationary) distribution, with this year's anomalies drawn.</summary>
    public static ClimateState Init(ulong seed, ClimateGrid g, Defines d)
    {
        var s = new ClimateState { Rng = new Rng(seed) };
        var r = s.Rng;
        s.Slow = d.ClimateSlowSd * r.Gaussian();
        s.Monsoon = r.Gaussian();
        s.Decade = g.Field(g.KTemp, r);
        s.WetSlow = g.Field(g.KWet, r);
        int c = g.Count;
        s.Summer = new double[c];
        s.Winter = new double[c];
        s.Wet = new double[c];
        s.Effect = new double[c];
        s.BadRun = new int[c];
        Step(s, g, d);
        return s;
    }

    static double Ar(double x, double rho, double sd, Rng r) => rho * x + Math.Sqrt(1 - rho * rho) * sd * r.Gaussian();

    /// <summary>One year: the slow processes move on, eruptions may come and old veils clear, and this year's fields are drawn.</summary>
    public static void Step(ClimateState s, ClimateGrid g, Defines d)
    {
        var r = s.Rng;
        int c = g.Count;
        if (s.Decade.Length != c) Resize(s, c);
        s.Years++;
        s.Slow = Ar(s.Slow, d.ClimateSlowPersistence, d.ClimateSlowSd, r);
        s.Monsoon = Ar(s.Monsoon, d.ClimateMonsoonPersistence, 1, r);

        // Eruptions: random arrivals; a Pareto size (few large, many small), capped.
        int years = d.ClimateEruptionDecay.Length;
        s.Eruptions.RemoveAll(e => s.Years - e.Year >= years);
        int k = Poisson(d.ClimateEruptionsPerCentury / 100, r);
        for (int i = 0; i < k; i++)
        {
            double u = r.NextDouble();
            double size = Math.Min(d.ClimateEruptionMaxTg, d.ClimateEruptionMinTg * Math.Pow(1 - u, -1 / d.ClimateEruptionTail));
            double h = r.NextDouble();
            int hemisphere = h < d.ClimateEruptionTropicalShare ? 0 : r.NextDouble() < 0.6 ? 1 : -1;
            s.Eruptions.Add(new Eruption { Year = s.Years, Size = size, Hemisphere = hemisphere });
            s.EruptionCount++;
            s.LargestEruption = Math.Max(s.LargestEruption, size);
        }

        var decInn = g.Field(g.KTemp, r);
        var tOwn = g.Field(g.KTemp, r);
        var wetInn = g.Field(g.KWet, r);
        var wetFresh = g.Field(g.KWet, r);
        var winter = g.Field(g.KWinter, r);
        double rd = d.ClimateDecadePersistence, rw = d.ClimateWetPersistence;
        double ps = d.ClimateWetPersistentShare, a = d.ClimateWetCold;
        for (int n = 0; n < c; n++)
        {
            s.Decade[n] = rd * s.Decade[n] + Math.Sqrt(1 - rd * rd) * decInn[n];
            s.WetSlow[n] = rw * s.WetSlow[n] + Math.Sqrt(1 - rw * rw) * wetInn[n];
            s.Wet[n] = Math.Sqrt(ps) * s.WetSlow[n] + Math.Sqrt(1 - ps) * wetFresh[n];
            // A wet summer is a cloudy, cool one: the fresh summer anomaly leans against the fresh wetness.
            s.Summer[n] = d.ClimateDecadeSd * s.Decade[n] + d.ClimateSummerSd * (-a * wetFresh[n] + Math.Sqrt(1 - a * a) * tOwn[n]);
            s.Winter[n] = d.ClimateWinterDecade * d.ClimateDecadeSd * s.Decade[n] + d.ClimateWinterSd * winter[n];
        }
    }

    static void Resize(ClimateState s, int c)
    {
        // The grid changed (other defines or map): start the regional fields afresh.
        s.Decade = new double[c]; s.WetSlow = new double[c]; s.Summer = new double[c]; s.Winter = new double[c];
        s.Wet = new double[c]; s.Effect = new double[c]; s.BadRun = new int[c];
    }

    static int Poisson(double mean, Rng r)
    {
        double l = Math.Exp(-mean), p = 1;
        int k = 0;
        do { k++; p *= r.NextDouble(); } while (p > l && k < 50);
        return k - 1;
    }

    /// <summary>Peak summer cooling at 50–60° of an eruption of this size, °C (positive).</summary>
    public static double Cooling(double size, Defines d) => d.ClimateEruptionCooling * Math.Pow(size, 2.0 / 3);

    /// <summary>Share of the peak cooling an eruption gives at this latitude (more towards the poles; little in the other hemisphere).</summary>
    public static double LatitudeShare(double lat, int hemisphere, Defines d)
    {
        double f = d.ClimateEruptionTropics + (1 - d.ClimateEruptionTropics) * Math.Clamp((Math.Abs(lat) - 10) / 40, 0, 1);
        if (hemisphere != 0 && Math.Sign(lat) != hemisphere) f *= d.ClimateEruptionOtherHemisphere;
        return f;
    }

    /// <summary>Amplitude of temperature anomalies at a latitude against 50° (smaller in the tropics, larger near the poles).</summary>
    public static double Amplitude(double lat, Defines d) =>
        Math.Clamp(d.ClimateTropicsAmplitude + (1 - d.ClimateTropicsAmplitude) * (Math.Abs(lat) - 15) / 35, d.ClimateTropicsAmplitude, d.ClimatePolarAmplitude);

    /// <summary>E[min(X, max)^q] for X Pareto(min, tail): the long-run mean of an eruption's size to the power q.</summary>
    public static double SizeMoment(double q, Defines d)
    {
        double m = d.ClimateEruptionMinTg, cap = d.ClimateEruptionMaxTg, a = d.ClimateEruptionTail;
        double tail = Math.Abs(q - a) < 1e-9 ? q * Math.Pow(m, a) * Math.Log(cap / m) : q * Math.Pow(m, a) * (Math.Pow(cap, q - a) - Math.Pow(m, q - a)) / (q - a);
        return Math.Pow(m, q) + tail;
    }

    /// <summary>The long-run mean of the veils' sum of size^(2/3) × decay in a year (subtracted, so eruptions do not shift the normal).</summary>
    public static double MeanVeil(Defines d) => d.ClimateEruptionsPerCentury / 100 * SizeMoment(2.0 / 3, d) * d.ClimateEruptionDecay.Sum();

    /// <summary>Sum over this year's dust veils of size^(2/3) × decay × latitude share (no latitude share if lat is NaN).</summary>
    public static double Veil(ClimateState s, double lat, Defines d)
    {
        double v = 0;
        foreach (var e in s.Eruptions)
        {
            int age = s.Years - e.Year;
            if (age < 0 || age >= d.ClimateEruptionDecay.Length) continue;
            double share = double.IsNaN(lat) ? 1 : LatitudeShare(lat, e.Hemisphere, d);
            v += Math.Pow(e.Size, 2.0 / 3) * d.ClimateEruptionDecay[age] * share;
        }
        return v;
    }

    /// <summary>This year's cooling from the veils at a latitude, °C (negative), against the long-run mean of all eruptions.</summary>
    public static double VeilCooling(ClimateState s, double lat, Defines d) =>
        -d.ClimateEruptionCooling * (Veil(s, lat, d) - MeanVeil(d) * LatitudeShare(lat, 0, d));

    /// <summary>A node's summer anomaly this year, °C (as a province at the node's latitude would have it).</summary>
    public static double NodeSummer(ClimateState s, ClimateGrid g, int n, Defines d) =>
        Amplitude(g.NodeLat[n], d) * (s.Slow + s.Summer[n]) + VeilCooling(s, g.NodeLat[n], d);

    /// <summary>A node's winter anomaly this year, °C.</summary>
    public static double NodeWinter(ClimateState s, ClimateGrid g, int n, Defines d) =>
        Amplitude(g.NodeLat[n], d) * (s.Slow + s.Winter[n]) + d.ClimateEruptionWinter * VeilCooling(s, g.NodeLat[n], d);

    /// <summary>A node's slow part (decade and century), °C.</summary>
    public static double NodeDecade(ClimateState s, ClimateGrid g, int n, Defines d) =>
        Amplitude(g.NodeLat[n], d) * (s.Slow + d.ClimateDecadeSd * s.Decade[n]);

    /// <summary>The world's monsoon index this year with the eruptions' weakening, SDs.</summary>
    public static double Monsoon(ClimateState s, Defines d) =>
        s.Monsoon - d.ClimateEruptionMonsoon * (Veil(s, double.NaN, d) - MeanVeil(d));

    /// <summary>A deep copy (for runs of the process alone, e.g. the CLI's climate report).</summary>
    public static ClimateState Copy(ClimateState s) =>
        System.Text.Json.JsonSerializer.Deserialize<ClimateState>(System.Text.Json.JsonSerializer.Serialize(s, Json.Save), Json.Save)!;
}

/// <summary>
/// Climate over time for the rest of the game (docs/design/climate_change.md): what each province's year looks like
/// against its normals, how that moves the harvest and the winter, and what the chronicle records. Off with
/// climate_enabled false (no state, no random draws: the game is the one before this system existed).
/// <para>Once a year, in harvest_month before the harvest rolls its weather, the climate takes a step
/// (<see cref="ClimateModel.Step"/>). A province reads the four nodes around it: this year's summer and winter
/// temperature anomalies (°C; larger towards the poles), the world's slow wander, the dust veils of recent eruptions
/// (stronger towards the poles), and moisture (SDs of rain; in summer-rain lands partly the world's monsoon, which
/// eruptions weaken). The harvest's weather draw then becomes its local part (scaled so a province swings as much as
/// before) plus the climate's change of yield: per °C where the season is short (and a little in mild lands), per SD
/// of moisture where rain is scant (drought) or where cool summers are wet (rot); an irrigated valley follows the
/// flood at its river's source.</para>
/// </summary>
public sealed partial class Simulation
{
    public bool ClimateOn => D.ClimateEnabled;

    /// <summary>The climate grid and per-province constants (not saved; built once from the map and defines).</summary>
    sealed class ClimateCache
    {
        public ClimateGrid Grid = null!;
        public int[] Nodes = Array.Empty<int>();
        public double[] Weights = Array.Empty<double>();
        public int[] Near = Array.Empty<int>();
        public double[] Lat = Array.Empty<double>(), Amp = Array.Empty<double>(), Monsoon = Array.Empty<double>();
        /// <summary>1 / SD of the four-node mix of a temperature-like and a moisture-like field at the province.</summary>
        public double[] NormT = Array.Empty<double>(), NormW = Array.Empty<double>();
        public double[] BetaT = Array.Empty<double>(), BetaM = Array.Empty<double>();
        /// <summary>Irrigated provinces: the province whose moisture is their flood (else -1).</summary>
        public int[] Flood = Array.Empty<int>();
        /// <summary>Distinct flood sources, ascending, and the irrigated provinces of each.</summary>
        public int[] FloodSources = Array.Empty<int>();
        public List<int>[] FloodLands = Array.Empty<List<int>>();
        public double MeanVeil;
    }

    ClimateCache? climateCache;
    /// <summary>Local weather's share per province (needs YieldVariability, so filled on first use by the harvest).</summary>
    double[] climateLocal = Array.Empty<double>();
    double[] climateLocalSwing = Array.Empty<double>(); // husbandry's factor on the swing each share was taken with (TechniqueAccess.cs)

    ClimateCache Cc()
    {
        var c = climateCache;
        if (c != null && c.Near.Length == Map.Count) return c;
        return climateCache = BuildClimateCache();
    }

    double ProvinceKm(int p) => Map.EastKm(p, D.CampaignKmPerPixel);

    ClimateCache BuildClimateCache()
    {
        int n = Map.Count;
        var lat = new double[n];
        for (int p = 0; p < n; p++) lat[p] = Latitude(p);
        var grid = ClimateGrid.Build(D, n, ProvinceKm, p => lat[p], p => !Map.Provinces[p].Sea, Map.EastKmSpan);
        var c = new ClimateCache
        {
            Grid = grid, Nodes = new int[n * 4], Weights = new double[n * 4], Near = new int[n], Lat = lat,
            Amp = new double[n], Monsoon = new double[n], BetaT = new double[n], BetaM = new double[n], Flood = new int[n],
            NormT = new double[n], NormW = new double[n],
            MeanVeil = ClimateModel.MeanVeil(D),
        };
        Span<int> nodes = stackalloc int[4];
        Span<double> w = stackalloc double[4];
        var floods = new SortedDictionary<int, List<int>>();
        for (int p = 0; p < n; p++)
        {
            double km = ProvinceKm(p);
            grid.Corners(km, lat[p], nodes, w);
            for (int k = 0; k < 4; k++) { c.Nodes[p * 4 + k] = nodes[k]; c.Weights[p * 4 + k] = w[k]; }
            c.Near[p] = grid.Nearest(km, lat[p]);
            c.NormT[p] = 1 / Math.Sqrt(Math.Max(0.25, grid.MixVariance(grid.KTemp, nodes, w)));
            c.NormW[p] = 1 / Math.Sqrt(Math.Max(0.25, grid.MixVariance(grid.KWet, nodes, w)));
            c.Amp[p] = ClimateModel.Amplitude(lat[p], D);
            c.Flood[p] = -1;
            if (Map.Provinces[p].Sea) continue;
            var (bt, bm, mon) = ClimateSensitivity(p);
            c.BetaT[p] = bt; c.BetaM[p] = bm; c.Monsoon[p] = mon;
            if (HarvestClimate && Irrigated(p))
            {
                int src = FloodSource(p);
                c.Flood[p] = src;
                if (!floods.TryGetValue(src, out var list)) floods[src] = list = new List<int>();
                list.Add(p);
            }
        }
        c.FloodSources = floods.Keys.ToArray();
        c.FloodLands = floods.Values.ToArray();
        return c;
    }

    /// <summary>
    /// How a province's yield answers the climate: per °C of summer (cold-limited land most, mild land a little, hot
    /// land not), per SD of moisture (dry land gains from rain, cool wet land loses), and its monsoon loading.
    /// </summary>
    (double BetaT, double BetaM, double Monsoon) ClimateSensitivity(int p)
    {
        var g = Geo(p);
        double lat = Latitude(p);
        if (g == null)
            // No climate layer: only the cold towards the poles is known.
            return (D.ClimateYieldMild + (D.ClimateYieldCold - D.ClimateYieldMild) * Math.Clamp((Math.Abs(lat) - 45) / 20, 0, 1), 0, 0);
        double warmest = g.Temp + g.TempRange / 2;
        double cold = Math.Clamp((D.ClimateSeasonFull - g.Season) / (D.ClimateSeasonFull - D.ClimateSeasonMargin), 0, 1);
        double mild = Math.Clamp((D.ClimateSummerHot - warmest) / (D.ClimateSummerHot - D.ClimateSummerWarm), 0, 1);
        double bt = D.ClimateYieldCold * cold + D.ClimateYieldMild * (1 - cold) * mild;
        double monsoonness = Math.Clamp((g.SummerRain - D.ClimateMonsoonShare) / 0.15, 0, 1) * Math.Clamp((g.Temp - D.ClimateMonsoonTemp) / 5, 0, 1);
        double ample = D.ClimateRainAmple + D.ClimateRainPerC * Math.Max(0, g.Temp - 5);
        double scant = D.ClimateRainScant * ample;
        double dry = Math.Max(Math.Clamp((ample - g.Rain) / (ample - scant), 0, 1), D.ClimateMonsoonDry * monsoonness);
        double cool = Math.Clamp((D.ClimateWetCool + 8 - warmest) / 8, 0, 1);
        double bm = D.ClimateYieldDry * dry - D.ClimateYieldWet * (1 - dry) * cool;
        return (bt, bm, D.ClimateMonsoonWeight * monsoonness);
    }

    // ------------------------------------------------------------------ the year

    /// <summary>
    /// A new game: the climate's own stream is seeded from the game's (without drawing from it, so the game's own
    /// stream runs as it would without the climate), and its long-run state drawn.
    /// </summary>
    void InitClimate()
    {
        if (!ClimateOn) return;
        State.Climate = ClimateModel.Init(ClimateSeed(), Cc().Grid, D);
        ClimateRegionEffects();
    }

    ulong ClimateSeed() => new Rng(State.Rng.State ^ 0xC11A7E0FC11A7E0FUL).NextU64();

    /// <summary>Monthly: in harvest_month (before the harvest rolls its weather) the climate takes its yearly step; in midwinter great frosts are recorded.</summary>
    void MonthlyClimate()
    {
        if (!ClimateOn) return;
        if (State.Climate == null)
        {
            // A game begun with the climate off: it starts now.
            State.Climate = ClimateModel.Init(ClimateSeed(), Cc().Grid, D);
            ClimateRegionEffects();
        }
        int month = Date.Month;
        if (AgriculturalYearTurns(month))
        {
            ClimateYearEnded();
            ClimateModel.Step(State.Climate, Cc().Grid, D);
            ClimateYearBegun();
            ClimateLedger();
        }
        if (month == 1) RecordFrosts(north: true);
        else if (month == 7) RecordFrosts(north: false);
    }

    // ------------------------------------------------------------------ what a province sees

    /// <summary>A node field at the province: the four nodes around it, scaled back to the nodes' variance (temperature-like or moisture-like).</summary>
    double Interp(double[] field, int p, bool wet = false)
    {
        var c = Cc();
        if (field.Length != c.Grid.Count) return 0;
        int o = p * 4;
        double v = field[c.Nodes[o]] * c.Weights[o] + field[c.Nodes[o + 1]] * c.Weights[o + 1]
                 + field[c.Nodes[o + 2]] * c.Weights[o + 2] + field[c.Nodes[o + 3]] * c.Weights[o + 3];
        return v * (wet ? c.NormW[p] : c.NormT[p]);
    }

    /// <summary>The climate grid (null with the climate off): for statistics and the map.</summary>
    public ClimateGrid? ClimateGridInfo => ClimateOn ? Cc().Grid : null;

    /// <summary>The node whose region a province belongs to (the nearest), or -1.</summary>
    public int ClimateNodeOf(int p) => ClimateOn ? Cc().Near[p] : -1;

    /// <summary>This year's values per province, computed once a year (or after a load) from the climate state.</summary>
    sealed class ClimateYear
    {
        public ClimateState? Of;
        public int Years = -1;
        public double Monsoon;
        public double[] Veil = Array.Empty<double>(), Summer = Array.Empty<double>(), Winter = Array.Empty<double>();
        public double[] Decade = Array.Empty<double>(), Wet = Array.Empty<double>(), Yield = Array.Empty<double>();
    }

    ClimateYear climateYear = new();

    /// <summary>Forget this year's per-province values (after the climate state was changed other than by its yearly step).</summary>
    public void ClimateChanged() => climateYear = new ClimateYear();

    ClimateYear Yr()
    {
        var s = State.Climate!;
        var y = climateYear;
        if (ReferenceEquals(y.Of, s) && y.Years == s.Years && y.Summer.Length == Map.Count) return y;
        var c = Cc();
        int n = Map.Count;
        y = new ClimateYear
        {
            Of = s, Years = s.Years, Monsoon = ClimateModel.Monsoon(s, D),
            Veil = new double[n], Summer = new double[n], Winter = new double[n], Decade = new double[n], Wet = new double[n], Yield = new double[n],
        };
        // The veils: size^(2/3) × decay once per eruption.
        var veils = new List<(double Load, int Hemisphere)>();
        foreach (var e in s.Eruptions)
        {
            int age = s.Years - e.Year;
            if (age >= 0 && age < D.ClimateEruptionDecay.Length) veils.Add((Math.Pow(e.Size, 2.0 / 3) * D.ClimateEruptionDecay[age], e.Hemisphere));
        }
        bool grid = s.Summer.Length == c.Grid.Count;
        for (int p = 0; p < n; p++)
        {
            double lat = c.Lat[p], v = 0;
            foreach (var (load, h) in veils) v += load * ClimateModel.LatitudeShare(lat, h, D);
            y.Veil[p] = -D.ClimateEruptionCooling * (v - c.MeanVeil * ClimateModel.LatitudeShare(lat, 0, D));
            if (!grid) continue;
            double amp = c.Amp[p], m = c.Monsoon[p];
            y.Summer[p] = amp * (s.Slow + Interp(s.Summer, p)) + y.Veil[p];
            y.Winter[p] = amp * (s.Slow + Interp(s.Winter, p, wet: true)) + D.ClimateEruptionWinter * y.Veil[p];
            y.Decade[p] = amp * (s.Slow + D.ClimateDecadeSd * Interp(s.Decade, p));
            y.Wet[p] = Math.Sqrt(1 - m * m) * Interp(s.Wet, p, wet: true) + m * y.Monsoon;
        }
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            int src = c.Flood[p];
            y.Yield[p] = src >= 0 ? D.ClimateYieldFlood * y.Wet[src] : c.BetaT[p] * y.Summer[p] + c.BetaM[p] * y.Wet[p];
        }
        return climateYear = y;
    }

    bool HasClimate => ClimateOn && State.Climate != null;

    /// <summary>
    /// This year's cooling from dust veils at the province, °C (negative: colder), against the long-run mean of all
    /// eruptions (so the normals hold on average; a year with no veil is a shade warmer than normal).
    /// </summary>
    public double ClimateVeil(int p) => HasClimate ? Yr().Veil[p] : 0;

    /// <summary>This year's growing-season (summer) temperature against normal, °C: the region's year, the decade, the century's wander and the dust veils.</summary>
    public double ClimateSummer(int p) => HasClimate ? Yr().Summer[p] : 0;

    /// <summary>This year's winter temperature against normal, °C.</summary>
    public double ClimateWinterTemp(int p) => HasClimate ? Yr().Winter[p] : 0;

    /// <summary>The slow part of the temperature, °C: this decade's regional anomaly and the century's wander (a cold decade is negative).</summary>
    public double ClimateDecadeTemp(int p) => HasClimate ? Yr().Decade[p] : 0;

    /// <summary>The world's monsoon index this year (SDs; negative: weak rains), with the eruptions' weakening.</summary>
    public double ClimateMonsoon() => HasClimate ? Yr().Monsoon : 0;

    /// <summary>This year's moisture of the growing season, SDs of its rain (positive: wet); in summer-rain lands partly the monsoon.</summary>
    public double ClimateWetness(int p) => HasClimate ? Yr().Wet[p] : 0;

    /// <summary>For an irrigated valley: its flood this year, SDs (the moisture at the river's source); NaN elsewhere.</summary>
    public double FloodIndex(int p)
    {
        if (!ClimateOn || State.Climate == null) return double.NaN;
        int src = Cc().Flood[p];
        return src < 0 ? double.NaN : ClimateWetness(src);
    }

    /// <summary>The flood that waters this irrigated valley failed this year.</summary>
    public bool FloodFailed(int p) => FloodIndex(p) <= D.ClimateFloodFail;

    /// <summary>The distinct flood sources of irrigated valleys (provinces), ascending.</summary>
    public IReadOnlyList<int> FloodSourceList => ClimateOn ? Cc().FloodSources : Array.Empty<int>();

    /// <summary>The change of yield this year's climate gives the province (0.1 = a tenth more than a normal year).</summary>
    public double ClimateYieldChange(int p) => HasClimate ? Yr().Yield[p] : 0;

    /// <summary>Yield change per °C of summer and per SD of moisture (or of flood) here, for tooltips and tests.</summary>
    public (double PerDegree, double PerWet, bool Flood) ClimateSensitivityOf(int p)
    {
        if (!ClimateOn || Map.Provinces[p].Sea) return (0, 0, false);
        var c = Cc();
        return c.Flood[p] >= 0 ? (0, D.ClimateYieldFlood, true) : (c.BetaT[p], c.BetaM[p], false);
    }

    /// <summary>
    /// For the harvest (YieldFactor): this year's weather in standard deviations, the province's own (local) draw
    /// scaled down by as much variance as the climate adds, plus the climate's change of yield over the swing.
    /// </summary>
    double ClimateWeather(int p, double local, double sigma)
    {
        if (State.Climate == null || Map.Provinces[p].Sea) return local;
        return ClimateLocalShare(p) * local + ClimateYieldChange(p) / Math.Max(0.02, sigma);
    }

    /// <summary>Multiplier on the province's local weather (≤ 1): what is left of its variance once the climate's is counted.</summary>
    public double ClimateLocalShare(int p)
    {
        if (!ClimateOn) return 1;
        var loc = climateLocal;
        if (loc.Length != Map.Count)
        {
            loc = new double[Map.Count];
            for (int q = 0; q < loc.Length; q++) loc[q] = Map.Provinces[q].Sea ? 1 : LocalShare(q);
            climateLocal = loc;
            climateLocalSwing = new double[Map.Count];
            for (int q = 0; q < loc.Length; q++) climateLocalSwing[q] = Map.Provinces[q].Sea ? 1 : TechniqueHarvestSwing(q, null);
        }
        // Husbandry (know-how) changes the swing as it deepens: retake the share when it has, so it follows the saved depths.
        if (!Map.Provinces[p].Sea && TechniqueHarvestSwing(p, null) is var s && s != climateLocalSwing[p])
        {
            climateLocalSwing[p] = s;
            loc[p] = LocalShare(p);
        }
        return loc[p];
    }

    /// <summary>The long-run variance of the climate's change of yield at a province (analytically, from the defines).</summary>
    public double ClimateYieldVariance(int p)
    {
        var c = Cc();
        double amp = c.Amp[p], m = c.Monsoon[p];
        double veilVar = D.ClimateEruptionsPerCentury / 100 * Math.Pow(D.ClimateEruptionCooling, 2) * ClimateModel.SizeMoment(4.0 / 3, D)
                         * D.ClimateEruptionDecay.Sum(x => x * x) * Math.Pow(ClimateModel.LatitudeShare(c.Lat[p], 0, D), 2);
        double varT = amp * amp * (D.ClimateSlowSd * D.ClimateSlowSd + D.ClimateDecadeSd * D.ClimateDecadeSd + D.ClimateSummerSd * D.ClimateSummerSd) + veilVar;
        double covTM = -D.ClimateWetCold * amp * D.ClimateSummerSd * Math.Sqrt(1 - D.ClimateWetPersistentShare) * Math.Sqrt(1 - m * m);
        if (c.Flood[p] >= 0) return D.ClimateYieldFlood * D.ClimateYieldFlood;
        double bt = c.BetaT[p], bm = c.BetaM[p];
        return bt * bt * varT + bm * bm + 2 * bt * bm * covTM;
    }

    double LocalShare(int p)
    {
        double sigma = Math.Max(0.02, YieldVariability(p));
        double share = 1 - D.ClimateWeatherRescale * ClimateYieldVariance(p) / (sigma * sigma);
        return Math.Sqrt(Math.Max(D.ClimateWeatherMinShare, share));
    }

    // ------------------------------------------------------------------ winter, seasons, the sea

    long[] winterStamp = Array.Empty<long>();
    double[] winterNow = Array.Empty<double>();

    /// <summary>0..1 (summer) .. 1 (midwinter): how far a month is into the province's winter (by its hemisphere).</summary>
    double WinterWeight(int p, int month)
    {
        double phase = 2 * Math.PI * (month - 7) / 12.0;
        return (1 - Math.Cos(Cc().Lat[p] < 0 ? phase + Math.PI : phase)) / 2;
    }

    /// <summary>
    /// The temperature of a month against normal, °C, and the moisture (SDs): winter months follow this year's winter
    /// anomaly, summer months the growing season's, the months between a blend. (0, 0) with the climate off.
    /// </summary>
    public (double Temp, double Wet) SeasonAnomaly(int p, int month)
    {
        if (!ClimateOn || State.Climate == null) return (0, 0);
        double w = WinterWeight(p, month);
        return (w * ClimateWinterTemp(p) + (1 - w) * ClimateSummer(p), ClimateWetness(p));
    }

    /// <summary>
    /// For campaigning (SeasonWinter): this month's winter severity with this year's anomaly, from the month's normal
    /// temperature shifted by it, plus <paramref name="high"/> (high ground). Cached per province and month.
    /// </summary>
    double ClimateSeasonWinter(int p, double high)
    {
        var s = State.Climate;
        int month = Date.Month;
        if (s == null) return WinterSeverity(p, month, high);
        if (winterStamp.Length != Map.Count) { winterStamp = new long[Map.Count]; winterNow = new double[Map.Count]; Array.Fill(winterStamp, -1); }
        long stamp = (long)s.Years * 16 + month;
        if (winterStamp[p] == stamp) return winterNow[p];
        double a = SeasonAnomaly(p, month).Temp;
        double v = WinterSeverity(p, month, high - a / Math.Max(1, D.GeoWinterSpanC));
        winterNow[p] = v;
        winterStamp[p] = stamp;
        return v;
    }

    /// <summary>Months this year too hard to campaign in (winter severity ≥ 0.35), with this year's anomaly.</summary>
    public int WinterMonthsThisYear(int p)
    {
        if (!ClimateOn || State.Climate == null) return WinterMonths(p);
        int n = 0;
        for (int m = 1; m <= 12; m++)
            if (WinterSeverity(p, m, -SeasonAnomaly(p, m).Temp / Math.Max(1, D.GeoWinterSpanC)) >= 0.35) n++;
        return n;
    }

    /// <summary>Days above 5 °C this year: the normal growing season shifted by the summer's anomaly (sine year).</summary>
    public double GrowingSeasonThisYear(int p)
    {
        double normal = GrowingSeasonDays(p);
        var g = Geo(p);
        if (!ClimateOn || State.Climate == null || g == null) return normal;
        return Math.Clamp(normal + DaysAbove5(g.Temp + ClimateSummer(p), g.TempRange) - DaysAbove5(g.Temp, g.TempRange), 0, 365);
    }

    static double DaysAbove5(double mean, double range)
    {
        double amp = Math.Max(1e-6, range / 2);
        if (mean - amp >= 5) return 365;
        if (mean + amp <= 5) return 0;
        return 365 * Math.Acos(Math.Clamp((5 - mean) / amp, -1, 1)) / Math.PI;
    }

    /// <summary>
    /// For the sea: how stormy a sea zone (or any province) is in a month against normal (1), from where this year's
    /// storm track lies (the moisture pattern; more so in winter). 1 with the climate off.
    /// </summary>
    public double Storminess(int seaZone, int month)
    {
        if (!ClimateOn || State.Climate == null) return 1;
        double w = WinterWeight(seaZone, month);
        double band = Interp(State.Climate.Wet, seaZone, wet: true);
        return Math.Clamp(Math.Exp(0.25 * (0.5 + 0.5 * w) * band), 0.6, 1.6);
    }

    // ------------------------------------------------------------------ explanation

    static readonly string[] Ordinals = { "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth" };
    static string OrdinalWord(int n) => n >= 1 && n <= Ordinals.Length ? Ordinals[n - 1] : Ordinal(n);

    /// <summary>
    /// This year's weather here in a few words, as the cause of the harvest: "A cold, wet summer across the region,
    /// the third bad year running; a dust veil from a great eruption last year". Null with the climate off.
    /// </summary>
    public string? ClimateCause(int p)
    {
        if (!ClimateOn || State.Climate == null || Map.Provinces[p].Sea) return null;
        var c = Cc();
        var s = State.Climate;
        double dy = ClimateYieldChange(p);
        string what;
        if (c.Flood[p] >= 0)
        {
            double f = ClimateWetness(c.Flood[p]);
            what = f <= D.ClimateFloodFail ? "the flood failed" : f < -0.3 ? "a low flood" : f >= 1 ? "a high flood" : "an ordinary flood";
        }
        else
        {
            double t = ClimateSummer(p), m = ClimateWetness(p);
            double tPart = c.BetaT[p] * t, mPart = c.BetaM[p] * m;
            var words = new List<string>();
            if (Math.Abs(dy) < 0.02) what = "an ordinary year";
            else
            {
                bool bad = dy < 0;
                // Name the terms that pull the same way as the total, by size.
                bool tCounts = Math.Abs(tPart) >= Math.Abs(dy) / 3 && Math.Sign(tPart) == Math.Sign(dy) && Math.Abs(t) >= 0.2;
                bool mCounts = Math.Abs(mPart) >= Math.Abs(dy) / 3 && Math.Sign(mPart) == Math.Sign(dy) && Math.Abs(m) >= 0.3;
                if (tCounts) words.Add(t < 0 ? "cold" : "warm");
                if (mCounts) words.Add(m > 0 ? "wet" : "dry");
                if (words.Count == 0) what = bad ? "a poor summer" : "a kind summer";
                else if (words.Count == 1 && words[0] == "dry") what = bad ? "drought" : "a dry summer";
                else if (words.Count == 1 && words[0] == "wet" && !bad) what = "good rains";
                else what = "a " + string.Join(", ", words) + " summer";
            }
        }
        string where = "";
        int near = c.Near[p];
        if (Math.Abs(dy) >= 0.02 && near < s.Effect.Length)
        {
            int same = 0, all = 0;
            var g = c.Grid;
            int ni = near % g.Nx, nj = near / g.Nx;
            for (int dj = -1; dj <= 1; dj++)
                for (int di = -1; di <= 1; di++)
                {
                    int i = ni + di, j = nj + dj;
                    if (i < 0 || j < 0 || i >= g.Nx || j >= g.Ny) continue;
                    int q = j * g.Nx + i;
                    if (!g.NodeLand[q]) continue;
                    all++;
                    if (Math.Sign(s.Effect[q]) == Math.Sign(dy) && Math.Abs(s.Effect[q]) >= 0.02) same++;
                }
            where = all >= 4 && same >= all - 1 ? " across a wide region" : same >= 2 ? " across the region" : "";
        }
        string text = what + where;
        if (dy < 0 && near < s.BadRun.Length && s.BadRun[near] >= 1)
            text += s.BadRun[near] == 1 ? ", after a failed harvest" : $", after {Annals.Words(s.BadRun[near])} failed harvests";
        double veil = ClimateVeil(p);
        if (veil <= -0.25)
        {
            int age = s.Eruptions.Count > 0 ? s.Years - s.Eruptions.OrderByDescending(e => e.Size).First().Year : 0;
            text += "; a dust veil from a great eruption" + (age <= 0 ? " this year" : age == 1 ? " last year" : $" {age} years ago");
        }
        return char.ToUpperInvariant(text[0]) + text[1..];
    }

    /// <summary>Notes for the harvest's yield breakdown: the cause in a few words and the climate's part of the weather.</summary>
    void ClimateNotes(int p, Breakdown b)
    {
        var cause = ClimateCause(p);
        if (cause == null) return;
        double dy = ClimateYieldChange(p);
        b.Note($"Climate: {char.ToLowerInvariant(cause[0])}{cause[1..]} ({Breakdown.SignedPct(dy)} of a normal yield)");
        var cb = new Breakdown();
        ClimateBreakdown(p, cb);
        foreach (var l in cb.Lines) b.Note("  " + l.Label + (l.Kind == Breakdown.Kind.Add ? $": {Breakdown.SignedPct(l.Value)}" : ""));
        double share = ClimateLocalShare(p);
        if (share < 0.999) b.Note($"  The local weather counts {Breakdown.Num(share * 100, 0)}% (the region's year carries the rest of the swing)");
    }

    /// <summary>The climate's part of this year's harvest, line by line, for tooltips.</summary>
    public void ClimateBreakdown(int p, Breakdown b)
    {
        if (!ClimateOn || State.Climate == null || Map.Provinces[p].Sea) return;
        var c = Cc();
        if (c.Flood[p] >= 0)
        {
            int src = c.Flood[p];
            double f = ClimateWetness(src);
            b.Add($"Flood from {ProvinceName(src)}: {Breakdown.Signed(f, 1)} SD" + (f <= D.ClimateFloodFail ? " (failed)" : ""), D.ClimateYieldFlood * f);
            return;
        }
        double t = ClimateSummer(p), veil = ClimateVeil(p), m = ClimateWetness(p);
        b.Add($"Summer {Breakdown.Signed(t, 1)} °C against normal" + (Math.Abs(veil) >= 0.05 ? $" (dust veil {Breakdown.Signed(veil, 1)} °C)" : "") +
              $", × {Breakdown.Num(c.BetaT[p] * 100, 0)}% a degree", c.BetaT[p] * t);
        string why = c.BetaM[p] > 0 ? "rain-fed: drought hurts" : c.BetaM[p] < 0 ? "cool and wet: rain spoils the grain" : "neither too dry nor too wet";
        b.Add($"Rain {Breakdown.Signed(m, 1)} SD ({why}), × {Breakdown.Signed(c.BetaM[p] * 100, 0)}% an SD", c.BetaM[p] * m);
        if (c.Monsoon[p] > 0.05) b.Note($"Summer rains: {Breakdown.Num(c.Monsoon[p] * 100, 0)}% from the monsoon ({Breakdown.Signed(ClimateMonsoon(), 1)} SD this year)");
    }

    // ------------------------------------------------------------------ regions, runs and the record

    /// <summary>Each node's mean change of yield this year (provinces nearest it), for the words "across the region".</summary>
    void ClimateRegionEffects()
    {
        var s = State.Climate!;
        var c = Cc();
        int nn = c.Grid.Count;
        var sum = new double[nn];
        var cnt = new int[nn];
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
            sum[c.Near[p]] += ClimateYieldChange(p);
            cnt[c.Near[p]]++;
        }
        if (s.Effect.Length != nn) s.Effect = new double[nn];
        if (s.BadRun.Length != nn) s.BadRun = new int[nn];
        for (int n = 0; n < nn; n++) s.Effect[n] = cnt[n] > 0 ? sum[n] / cnt[n] : 0;
    }

    /// <summary>
    /// The food year just ended (before the climate's step, when every province has gathered the harvest of the year
    /// that began last harvest_month): each region's harvest, runs of failed harvests, and the record of them.
    /// </summary>
    void ClimateYearEnded()
    {
        var s = State.Climate!;
        var c = Cc();
        int nn = c.Grid.Count;
        if (s.BadRun.Length != nn) s.BadRun = new int[nn];
        var got = new double[nn];
        var normal = new double[nn];
        var cnt = new int[nn];
        for (int p = 0; p < Map.Count; p++)
        {
            var ps = State.Provinces[p];
            if (Map.Provinces[p].Sea || ps.Pops.Count == 0 || ps.NormalHarvest <= 0) continue;
            got[c.Near[p]] += ps.Harvested;
            normal[c.Near[p]] += ps.NormalHarvest;
            cnt[c.Near[p]]++;
        }
        for (int n = 0; n < nn; n++)
            s.BadRun[n] = cnt[n] >= 3 && got[n] <= D.ClimateFailedYield * normal[n] ? s.BadRun[n] + 1 : 0;
        RecordRuns(cnt);
    }

    /// <summary>The new climate year: floods at the rivers' sources, and a new dust veil.</summary>
    void ClimateYearBegun()
    {
        var s = State.Climate!;
        var c = Cc();
        ClimateRegionEffects();
        if (s.FloodRun.Length != c.FloodSources.Length) s.FloodRun = new int[c.FloodSources.Length];
        for (int i = 0; i < c.FloodSources.Length; i++)
            s.FloodRun[i] = ClimateWetness(c.FloodSources[i]) <= D.ClimateFloodFail ? s.FloodRun[i] + 1 : 0;
        RecordVeil();
        RecordFloods();
    }

    /// <summary>The countries with most of these provinces, for a line of the chronicle: "England, France and Flanders".</summary>
    (string Text, int[] Countries) Lands(IEnumerable<int> provinces, int max = 3)
    {
        var count = new SortedDictionary<int, int>();
        foreach (int p in provinces)
        {
            int o = State.Provinces[p].Owner;
            if (o < 0) continue;
            count[o] = count.GetValueOrDefault(o) + 1;
        }
        var top = count.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).Select(kv => kv.Key).ToArray();
        var names = top.Take(max).Select(CountryName).ToList();
        string text = names.Count == 0 ? "many lands" : names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];
        if (top.Length > max) text += $" and {top.Length - max} other land{(top.Length - max > 1 ? "s" : "")}";
        return (text, top);
    }

    /// <summary>A chronicle entry about the weather: a message for the player when their realm is among the lands, else a record.</summary>
    void ClimateRecord(byte importance, string text, int[] countries, int[] provinces)
    {
        int player = State.PlayerCountry;
        if (player >= 0 && countries.Contains(player))
        {
            Post(importance >= Importance.Major ? MessageKind.Major : MessageKind.Bad, text, countries);
            ChronicleTag("climate", importance, provinces);
        }
        else Record("climate", importance, text, countries, provinces, tone: -1);
    }

    /// <summary>A new eruption's dust veil, as people saw it: a dry fog and a summer without warmth (nobody knew of the volcano).</summary>
    void RecordVeil()
    {
        var s = State.Climate!;
        double cool = 0;
        foreach (var e in s.Eruptions)
            if (e.Year == s.Years) cool = Math.Max(cool, ClimateModel.Cooling(e.Size, D));
        if (cool < D.ClimateVeilNotable) return;
        var hit = new List<int>();
        for (int p = 0; p < Map.Count; p++)
            if (!Map.Provinces[p].Sea && State.Provinces[p].Owner >= 0 && ClimateVeil(p) <= -0.3 && ClimateYieldChange(p) < -0.03) hit.Add(p);
        if (hit.Count == 0) return;
        var (lands, countries) = Lands(hit);
        bool great = cool >= D.ClimateVeilMajor;
        // The greatest (Samalas-sized, a few in a millennium) are remembered for ever.
        byte importance = cool >= 1.5 * D.ClimateVeilMajor ? Importance.Great : great ? Importance.Major : Importance.Notable;
        string text = great
            ? $"A dry fog hung over the world and the sun gave no warmth; snow fell in summer, and the corn did not ripen in {lands}."
            : $"A dry fog dimmed the sun all summer, and the summer was cold; the harvest was poor in {lands}.";
        ClimateRecord(importance, text, countries, hit.Take(8).ToArray());
    }

    /// <summary>Runs of bad years across a region: neighbouring nodes in their second (or later) bad year, recorded as one.</summary>
    void RecordRuns(int[] cnt)
    {
        var s = State.Climate!;
        var g = Cc().Grid;
        int nn = g.Count;
        var seen = new bool[nn];
        var queue = new Queue<int>();
        for (int start = 0; start < nn; start++)
        {
            if (seen[start] || s.BadRun[start] < 2 || cnt[start] == 0) continue;
            var cluster = new List<int>();
            seen[start] = true;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int n = queue.Dequeue();
                cluster.Add(n);
                int ni = n % g.Nx, nj = n / g.Nx;
                foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int i = ni + di, j = nj + dj;
                    if (i < 0 || j < 0 || i >= g.Nx || j >= g.Ny) continue;
                    int q = j * g.Nx + i;
                    if (seen[q] || s.BadRun[q] < 2 || cnt[q] == 0) continue;
                    seen[q] = true;
                    queue.Enqueue(q);
                }
            }
            int lands = cluster.Sum(n => cnt[n]);
            if (lands < 12) continue; // a few provinces are not a region
            int run = cluster.Max(n => s.BadRun[n]);
            var inCluster = new bool[nn];
            foreach (int n in cluster) inCluster[n] = true;
            var provinces = new List<int>();
            double tSum = 0, mSum = 0, tPart = 0, mPart = 0;
            var c = Cc();
            for (int p = 0; p < Map.Count; p++)
            {
                if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0 || !inCluster[c.Near[p]]) continue;
                provinces.Add(p);
                double t = ClimateSummer(p), m = c.Flood[p] >= 0 ? ClimateWetness(c.Flood[p]) : ClimateWetness(p);
                tSum += t; mSum += m;
                if (c.Flood[p] >= 0) mPart += ClimateYieldChange(p);
                else { tPart += c.BetaT[p] * t; mPart += c.BetaM[p] * m; }
            }
            if (provinces.Count == 0) continue;
            int k = provinces.Count;
            tPart /= k; mPart /= k; mSum /= k; tSum /= k;
            var (names, countries) = Lands(provinces);
            string nth = OrdinalWord(run);
            // The year's weather as people saw it: the larger of the climate's two parts, if it did much harm.
            string text = Math.Min(tPart, mPart) > -0.03
                ? $"The harvest failed again across {names}, the {nth} year running."
                : mPart < tPart && mSum < 0
                    ? $"Drought, and the {nth} failed harvest running: the fields of {names} burned, and the wells ran low."
                    : mPart < tPart
                        ? $"Rain and cold again: the corn rotted in the fields across {names}, the {nth} failed harvest running."
                        : $"Another summer without warmth: the corn did not ripen across {names}, the {nth} failed harvest running.";
            byte importance = run >= 3 ? Importance.Major : cluster.Count >= 2 ? Importance.Notable : Importance.Minor;
            ClimateRecord(importance, text, countries, provinces.Take(8).ToArray());
        }
    }

    /// <summary>Floods that failed this year, by river (the irrigated valleys fed from one source).</summary>
    void RecordFloods()
    {
        var s = State.Climate!;
        var c = Cc();
        for (int i = 0; i < c.FloodSources.Length; i++)
        {
            if (s.FloodRun[i] < 1) continue;
            var lands = c.FloodLands[i].Where(p => State.Provinces[p].Pops.Count > 0).ToList();
            if (lands.Count < 4) continue; // a great river's valley
            bool severe = ClimateWetness(c.FloodSources[i]) <= D.ClimateFloodFail - 0.75;
            if (s.FloodRun[i] < 2 && !severe) continue;
            var (names, countries) = Lands(lands);
            int main = lands.OrderByDescending(TotalPop).ThenBy(p => p).First();
            string text = s.FloodRun[i] >= 2
                ? $"The river failed to rise for the {OrdinalWord(s.FloodRun[i])} year running; the basins about {ProvinceName(main)} lay dry, and hunger spread in {names}."
                : $"The river did not rise; the basins about {ProvinceName(main)} lay dry and the fields of {names} were not sown.";
            ClimateRecord(s.FloodRun[i] >= 3 || (s.FloodRun[i] >= 2 && severe) ? Importance.Major : Importance.Notable, text, countries, lands.Take(8).ToArray());
        }
    }

    /// <summary>Great frosts: in midwinter, regions whose winter is climate_frost or colder (beyond the tropics).</summary>
    void RecordFrosts(bool north)
    {
        var s = State.Climate!;
        var c = Cc();
        var g = c.Grid;
        int nn = g.Count;
        var cold = new bool[nn];
        bool any = false;
        for (int n = 0; n < nn; n++)
        {
            double lat = g.NodeLat[n];
            if (!g.NodeLand[n] || Math.Abs(lat) < 35 || (lat >= 0) != north) continue;
            double w = ClimateModel.Amplitude(lat, D) * (s.Slow + s.Winter[n]);
            if (w <= D.ClimateFrost) { cold[n] = true; any = true; }
        }
        if (!any) return;
        var hit = new List<int>();
        for (int p = 0; p < Map.Count; p++)
            if (!Map.Provinces[p].Sea && State.Provinces[p].Owner >= 0 && cold[c.Near[p]] && Coldness(p) >= 0.2) hit.Add(p);
        if (hit.Count < 12) return;
        var (names, countries) = Lands(hit);
        double worst = hit.Min(ClimateWinterTemp);
        ClimateRecord(worst <= D.ClimateFrost - 1.5 ? Importance.Major : Importance.Notable,
            $"A great frost: the rivers froze hard enough to bear carts, and vines, orchards and cattle died in {names}.", countries, hit.Take(8).ToArray());
    }

    /// <summary>The ledger: each realm's summer against normal (people-weighted) and the world's.</summary>
    void ClimateLedger()
    {
        if (!climateLedgerKnown)
        {
            LedgerInfo.Register("climate_summer", "Summer warmth", LedgerUnit.Number, "Economy",
                "This year's growing season against normal, °C, weighted by people (climate over time: cold decades, dust veils).");
            climateLedgerKnown = true;
        }
        int nc = State.Countries.Count;
        var t = new double[nc + 1];
        var w = new double[nc + 1];
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            double pop = TotalPop(p);
            if (pop <= 0) continue;
            double v = ClimateSummer(p);
            int o = State.Provinces[p].Owner;
            t[0] += v * pop; w[0] += pop;
            if (o >= 0) { t[o + 1] += v * pop; w[o + 1] += pop; }
        }
        if (w[0] > 0) Ledger.Set("climate_summer", t[0] / w[0]);
        for (int k = 0; k < nc; k++)
            if (w[k + 1] > 0 && State.Countries[k].Alive) Ledger.Set("climate_summer", t[k + 1] / w[k + 1], k);
    }

    static bool climateLedgerKnown;

    // ------------------------------------------------------------------ checks

    /// <summary>For CheckInvariants: the climate's numbers are finite and within bounds, and its arrays match its grid.</summary>
    IEnumerable<string> ClimateProblems()
    {
        var s = State.Climate;
        if (s == null) yield break;
        int nn = Cc().Grid.Count;
        if (s.Decade.Length != nn || s.WetSlow.Length != nn || s.Summer.Length != nn || s.Winter.Length != nn || s.Wet.Length != nn
            || s.Effect.Length != nn || s.BadRun.Length != nn)
            yield return $"climate: node arrays do not match the grid of {nn} nodes";
        static bool In(double v, double max) => double.IsFinite(v) && Math.Abs(v) <= max;
        if (!In(s.Slow, 2) || !In(s.Monsoon, 8)) yield return $"climate: slow wander {s.Slow}, monsoon {s.Monsoon}";
        for (int n = 0; n < Math.Min(nn, s.Decade.Length); n++)
            if (!In(s.Decade[n], 8) || !In(s.WetSlow[n], 8) || !In(s.Summer[n], 8) || !In(s.Winter[n], 15) || !In(s.Wet[n], 8)
                || !In(s.Effect[n], 2) || s.BadRun[n] < 0)
            {
                yield return $"climate node {n}: decade {s.Decade[n]}, wet {s.WetSlow[n]}/{s.Wet[n]}, summer {s.Summer[n]}, winter {s.Winter[n]}, effect {s.Effect[n]}, run {s.BadRun[n]}";
                break;
            }
        foreach (var e in s.Eruptions)
            if (!(e.Size >= D.ClimateEruptionMinTg && e.Size <= D.ClimateEruptionMaxTg) || e.Year > s.Years || e.Hemisphere is < -1 or > 1)
                yield return $"climate: eruption of {e.Size} Tg in step {e.Year} (now {s.Years}), hemisphere {e.Hemisphere}";
        foreach (int r in s.FloodRun) if (r < 0) { yield return "climate: negative flood run"; break; }
    }
}
