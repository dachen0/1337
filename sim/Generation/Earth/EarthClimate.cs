using Sim.Map;

namespace Sim.Generation.Earth;

/// <summary>
/// The earth world's seasons, continentality and temperature corrections: what the shared generator's two half-year
/// wind runs and zonal temperature cannot know of the real Old World. It has no subtropical summer drought (the
/// Azores high over the Mediterranean, the subsidence over Iran and Turan), no monsoon front, its sea air treats the
/// warm Mediterranean like the Atlantic, and its zonal temperature is too cold in the hot dry interiors, the tropics
/// and the Gulf Stream's north. Derived from the map alone (land, sea and lakes per pixel, the heightmap, the land
/// cover, true latitude and directions from the projection) on a grid of 8 × 8 map pixels (12.8 km):
/// <list type="bullet">
/// <item>Water bodies: sea joined only through straits about 40 km wide or more (one cell of erosion), so the
/// Mediterranean (with the Aegean, the Adriatic and the Sea of Marmara), the Black Sea and the inland seas come apart
/// from the ocean; the Arctic east of the North Cape, the Sea of Azov and the northern Caspian freeze and temper
/// nothing.</item>
/// <item>Fetch over land from the ice-free ocean north of 33° N along the westerlies (paths within 60° of due east;
/// a km over ground above 300 m counts up to several times, so ranges block the sea air), from the ocean on the west
/// and south-west (the subtropical high's side), distance to the Mediterranean and to any warm sea, and which way
/// the nearest sea lies.</item>
/// <item>Summer drought (0..1): full south of a line that runs up to 5.5° further north near the Mediterranean and
/// 3.8° on west coasts than inland (40.5° N), and at 42–43.5° N across the dry interior of Asia; lifted on
/// north-facing Black Sea and Caspian shores, which get onshore rain. The monsoon takes over south of 19° N in Africa
/// and Arabia and of 25–33° N in the Indus lands.</item>
/// <item>Summer share of the year's rain: 0.40 on the Atlantic fringe rising to 0.68 deep inland (the summer rains
/// of the plains), 0.10–0.22 under full summer drought (coast to interior), 0.92 under the monsoon. It stands for
/// what Köppen's test sees (the driest summer month against the wettest winter one), so Mediterranean lands sit
/// a little below their half-year share.</item>
/// <item>Continentality: from the westerly fetch (0.2 on the open coast, ~0.6 at 1,000 km), less near any warm sea,
/// from the distance to the sea in the tropics, and at least the hot-summer continentality of the summer-drought
/// lands (inland 1, on their coasts about 0.45).</item>
/// <item>Temperature, added to the generator's: the Gulf Stream's warmth north of 53° N, the hot summers of the dry
/// lands (more on deserts and scrub and on high dry plateaus), the tropics away from the sea, and the colder winters
/// of the steppe north of the Black Sea and the Caspian; fitted on 105 stations (docs/research/geography.md).</item>
/// </list>
/// </summary>
public sealed class EarthClimate
{
    /// <summary>Per province: share of the year's rain in the summer half-year (NaN for sea and lakes).</summary>
    public double[] SummerShare = Array.Empty<double>();
    /// <summary>Per province: continentality, 0 maritime .. 1 continental (NaN for sea and lakes).</summary>
    public double[] Continentality = Array.Empty<double>();
    /// <summary>Per province: °C to add to the generator's annual mean (NaN for sea and lakes).</summary>
    public double[] TempAnomaly = Array.Empty<double>();
    /// <summary>Per province, on the globe only: the least yearly rain (mm) the monsoon of South and East Asia brings
    /// (0 elsewhere and in the stage-1 world); the zonal model's subtropical dry belt knows no monsoon.</summary>
    public double[] RainFloor = Array.Empty<double>();
    /// <summary>Per province, on the globe only: °C to add to the yearly temperature range (0 elsewhere).</summary>
    public double[] RangeAnomaly = Array.Empty<double>();
    public string Summary = "";

    const int F = 8;
    const byte Land = 0, Lake = 1, Ocean = 2, Med = 3, Black = 4, Inland = 5;

    /// <summary>Points that name water bodies: the Mediterranean (Ionian, Aegean, Adriatic, Sea of Marmara) and the Black Sea.</summary>
    static readonly (double Lon, double Lat, byte Body)[] Anchors =
    {
        (18, 35, Med), (25, 38.5, Med), (16, 43, Med), (28, 40.75, Med), (34, 43, Black),
    };

    /// <summary>Northern edge of the monsoon (° N) by longitude: the Sahel and Yemen, the Makran coast, Sindh, Punjab.</summary>
    static readonly double[] MonLon = { 60, 64, 67, 71, 75 }, MonLat = { 19, 22, 27, 31, 33 };

    /// <summary>
    /// On the globe, the poleward edge of the summer rains (°) by longitude, north and south of the equator: the
    /// stage-1 edge from the Sahel to Punjab, then the Himalaya and Tibet, the East Asian monsoon to Manchuria, Korea
    /// and Japan, the Pacific islands, the Mexican monsoon, the Caribbean and the Guianas; in the south the summer
    /// rains of Brazil, the Kalahari and the Highveld (to 28° S), the Australian monsoon and Indonesia.
    /// </summary>
    static readonly double[] GlobeMonLonN = { -180, -118, -112, -100, -92, -80, -60, -31, -29, 60, 64, 67, 71, 75, 90, 100, 108, 145, 150, 160, 180 },
                             GlobeMonLatN = { 20, 22, 28, 26, 22, 20, 15, 15, 19, 19, 22, 27, 31, 33, 35, 37, 44, 44, 30, 20, 20 },
                             GlobeMonLonS = { -180, 12, 18, 40, 45, 180 },
                             GlobeMonLatS = { 24, 24, 28, 28, 24, 24 };
    static readonly double[] FloorLon = { 70, 75, 90, 97, 150, 156 }, FloorRain = { 0, 1300, 1300, 1900, 1900, 0 };

    // 16 moves: the 8 neighbours and the 8 knight's moves, for paths in more directions than the grid's.
    static readonly int[] DX = { 1, -1, 0, 0, 1, -1, 1, -1, 2, 2, -2, -2, 1, 1, -1, -1 };
    static readonly int[] DY = { 0, 0, 1, -1, 1, 1, -1, -1, 1, -1, 1, -1, 2, -2, 2, -2 };

    public static EarthClimate Derive(MapData map, EarthGrid grid, IReadOnlyList<EarthProvinceInfo> infos, double kmPerPixel,
                                      Func<int, int, double> heightAt)
    {
        int W = map.Width, H = map.Height;
        int cw = (W + F - 1) / F, ch = (H + F - 1) / F, C = cw * ch;
        double km = F * kmPerPixel;
        // The globe (a map that wraps): the whole Earth's rules, not the western Old World's alone (see GlobeRules
        // below), and each cell's true size from the projection (Miller's cells shrink towards the poles; the campaign
        // scale is not the map's). The stage-1 world keeps its fitted rules and its constant scale.
        bool globe = map.WrapsX;
        var kmC = globe ? new double[C] : null;
        var prov = new int[C];
        var body = new byte[C];
        var lat = new double[C];
        var lon = new double[C];
        var nX = new double[C];   // true north as a unit vector in map pixels (y grows southwards)
        var nY = new double[C];
        var elev = new double[C];  // mean land height, m
        Parallel.For(0, ch, cy =>
        {
            for (int cx = 0; cx < cw; cx++)
            {
                int k = cy * cw + cx;
                int px = Math.Min(W - 1, cx * F + F / 2), py = Math.Min(H - 1, cy * F + F / 2);
                int p = map.Pixels[py * W + px];
                prov[k] = p;
                body[k] = !map.Provinces[p].Sea ? Land : p < infos.Count && infos[p].Lake ? Lake : Ocean;
                double h = 0;
                for (int y = cy * F; y < cy * F + F; y += 2)
                    for (int x = cx * F; x < cx * F + F; x += 2)
                        h += heightAt(Math.Min(W - 1, x), Math.Min(H - 1, y));
                elev[k] = h / (F * F / 4);
                var (lo, la) = grid.ToLonLat(px + 0.5, py + 0.5);
                lon[k] = lo; lat[k] = la;
                if (kmC != null)
                {
                    var (ex, ey) = grid.ToLonLat(px + 0.5 + F, py + 0.5);
                    var (sx2, sy2) = grid.ToLonLat(px + 0.5, py + 0.5 + F);
                    kmC[k] = 0.5 * (EarthGrid.GreatCircleKm(lo, la, ex, ey) + EarthGrid.GreatCircleKm(lo, la, sx2, sy2));
                }
                var (ax, ay) = grid.ToPx(lo, la - 0.05);
                var (bx, by) = grid.ToPx(lo, la + 0.05);
                double len = Math.Max(1e-9, Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)));
                nX[k] = (bx - ax) / len; nY[k] = (by - ay) / len;
            }
        });

        // ------------------------------------------------------------ water bodies
        bool IsSea(int k) => body[k] >= Ocean;
        var core = new bool[C];
        for (int cy = 0; cy < ch; cy++)
            for (int cx = 0; cx < cw; cx++)
            {
                int k = cy * cw + cx;
                if (!IsSea(k)) continue;
                bool all = true;
                for (int i = 0; i < 8 && all; i++)
                {
                    int x = cx + DX[i], y = cy + DY[i];
                    if (x >= 0 && y >= 0 && x < cw && y < ch && !IsSea(y * cw + x)) all = false;
                }
                core[k] = all;
            }
        var comp = new int[C];
        Array.Fill(comp, -1);
        var compEdge = new List<bool>();
        var stack = new Stack<int>();
        int Label(int start, bool coreOnly)
        {
            int id = compEdge.Count;
            bool edge = false;
            comp[start] = id;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int k = stack.Pop(), x = k % cw, y = k / cw;
                if (x == 0 || y == 0 || x == cw - 1 || y == ch - 1) edge = true;
                for (int i = 0; i < 4; i++)
                {
                    int nx = x + DX[i], ny = y + DY[i];
                    if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
                    int n = ny * cw + nx;
                    if (comp[n] >= 0 || !IsSea(n) || (coreOnly && !core[n])) continue;
                    comp[n] = id;
                    stack.Push(n);
                }
            }
            compEdge.Add(edge);
            return id;
        }
        for (int k = 0; k < C; k++) if (core[k] && comp[k] < 0) Label(k, true);
        // The cells eroded away join the nearest core body; sea with no core (fjords, lagoons) is a body of its own.
        var queue = new Queue<int>();
        for (int k = 0; k < C; k++) if (comp[k] >= 0) queue.Enqueue(k);
        while (queue.Count > 0)
        {
            int k = queue.Dequeue(), x = k % cw, y = k / cw;
            for (int i = 0; i < 4; i++)
            {
                int nx = x + DX[i], ny = y + DY[i];
                if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
                int n = ny * cw + nx;
                if (comp[n] >= 0 || !IsSea(n)) continue;
                comp[n] = comp[k];
                queue.Enqueue(n);
            }
        }
        for (int k = 0; k < C; k++) if (IsSea(k) && comp[k] < 0) Label(k, false);
        var compBody = new byte[compEdge.Count];
        for (int i = 0; i < compBody.Length; i++) compBody[i] = compEdge[i] ? Ocean : Inland;
        foreach (var (alon, alat, ab) in Anchors)
        {
            var (ax, ay) = grid.ToPx(alon, alat);
            int best = -1;
            double bestD = double.MaxValue;
            int acx = (int)(ax / F), acy = (int)(ay / F);
            for (int y = Math.Max(0, acy - 8); y <= Math.Min(ch - 1, acy + 8); y++)
                for (int x = Math.Max(0, acx - 8); x <= Math.Min(cw - 1, acx + 8); x++)
                {
                    int k = y * cw + x;
                    double d = (x - acx) * (x - acx) + (y - acy) * (y - acy);
                    if (IsSea(k) && d < bestD) { bestD = d; best = k; }
                }
            if (best < 0) throw new InvalidDataException($"earth climate: no sea near {alat}° N {alon}° E");
            int c = comp[best];
            if (compBody[c] == Ocean) throw new InvalidDataException($"earth climate: the water at {alat}° N {alon}° E is not cut off from the ocean");
            if (compBody[c] != Inland && compBody[c] != ab) throw new InvalidDataException($"earth climate: the water at {alat}° N {alon}° E joins two seas");
            compBody[c] = ab;
        }
        var cold = new bool[C];
        int[] cells = new int[6];
        for (int k = 0; k < C; k++)
        {
            if (IsSea(k)) body[k] = compBody[comp[k]];
            // The White, Pechora and Kara Seas, the Sea of Azov and the northern Caspian freeze over in winter: no
            // mild sea air from them.
            cold[k] = IsSea(k) && ((lat[k] > 63 && lon[k] > 32) || (body[k] == Inland && lat[k] > 45 && lon[k] > 30));
            // On the globe also the Arctic west of Iceland, Hudson Bay and the Labrador Sea, the Bering Sea, the Sea of
            // Okhotsk and the Southern Ocean.
            if (globe && IsSea(k) && !cold[k])
                cold[k] = (lat[k] > 63 && lon[k] < -25) || (lat[k] > 51 && lon[k] > -96 && lon[k] < -55) ||
                          (lat[k] > 57 && (lon[k] > 160 || lon[k] < -150)) || (lat[k] > 44 && lon[k] > 135 && lon[k] < 165) || lat[k] < -58;
            cells[body[k]]++;
        }

        // On the globe: how far open water runs west of each sea cell along its row (km, round the seam). A west
        // coast faces water that runs on for thousands of km; the seas off the east of the continents (the Yellow Sea,
        // the Sea of Japan, the Gulf of Mexico, the Atlantic off New York) do not, and their winter wind is off the land.
        double[]? westRun = null;
        if (globe)
        {
            westRun = new double[C];
            for (int cy = 0; cy < ch; cy++)
            {
                double run = 0;
                for (int pass = 0; pass < 2; pass++)
                    for (int cx = 0; cx < cw; cx++)
                    {
                        int k = cy * cw + cx;
                        run = IsSea(k) ? Math.Min(run + kmC![k], 1e5) : 0;
                        westRun[k] = run;
                    }
            }
        }
        bool OpenWest(int k) => westRun![k] >= 2000;

        // ------------------------------------------------------------ distances
        double MoveBearing(int k, int dx, int dy)
        {
            // East is north turned a quarter clockwise on the map: (-nY, nX).
            double north = dx * nX[k] + dy * nY[k], east = dx * -nY[k] + dy * nX[k];
            return Math.Atan2(east, north) * 180 / Math.PI;
        }
        // Shortest paths from the source cells; with a bearing, only along moves within `cone` degrees of it, and
        // moves more than half the cone off it cost up to 1.5 times their length (air carried by a prevailing wind).
        // With `climb`, every km over ground above 300 m counts (1 + climb × km of height above 300 m) times: ranges and
        // high plateaus take the sea air's mildness out of it.
        double[] Spread(Func<int, bool> source, double bearing, double cone, double climb = 0)
        {
            var d = new double[C];
            Array.Fill(d, double.PositiveInfinity);
            var pq = new PriorityQueue<int, double>();
            for (int k = 0; k < C; k++) if (source(k)) { d[k] = 0; pq.Enqueue(k, 0); }
            while (pq.TryDequeue(out int k, out double dk))
            {
                if (dk > d[k]) continue;
                int x = k % cw, y = k / cw;
                for (int i = 0; i < DX.Length; i++)
                {
                    int nx = x + DX[i], ny = y + DY[i];
                    if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
                    int n = ny * cw + nx;
                    double cost = (kmC != null ? 0.5 * (kmC[k] + kmC[n]) : km) * Math.Sqrt(DX[i] * DX[i] + DY[i] * DY[i]);
                    if (!double.IsNaN(bearing))
                    {
                        double off = Math.Abs(((MoveBearing(k, DX[i], DY[i]) - bearing) % 360 + 540) % 360 - 180);
                        if (off > cone) continue;
                        double t = Math.Max(0, off / cone - 0.5) * 2;
                        cost *= 1 + 0.5 * t * t;
                    }
                    if (climb > 0) cost *= 1 + climb * Math.Max(0, 0.5 * (elev[k] + elev[n]) - 300) / 1000;
                    if (dk + cost < d[n]) { d[n] = dk + cost; pq.Enqueue(n, dk + cost); }
                }
            }
            return d;
        }
        bool WarmSea(int k) => IsSea(k) && !cold[k];
        bool WarmOcean(int k) => body[k] == Ocean && !cold[k];
        // Westerlies: fetch over land from the ocean (on the globe, both hemispheres' westerlies).
        var dUp = globe ? Spread(k => WarmOcean(k) && Math.Abs(lat[k]) >= 33 && OpenWest(k), 90, 60, 1.5)
                        : Spread(k => WarmOcean(k) && lat[k] >= 33, 90, 60, 1.5);
        var dWest = Spread(WarmOcean, 67.5, 45);    // the ocean to the west and south-west
        // On the globe, the open ocean to the west, for the west coasts' summer drought in both hemispheres.
        var dOpenWest = globe ? Spread(k => WarmOcean(k) && OpenWest(k), 90, 45) : null;
        var dMed = Spread(k => body[k] == Med, double.NaN, 0);
        // Nearest warm sea, any body: distance and the cell, for which way it lies.
        var near = new int[C];
        var dSea = new double[C];
        {
            Array.Fill(near, -1);
            Array.Fill(dSea, double.PositiveInfinity);
            var pq = new PriorityQueue<int, double>();
            for (int k = 0; k < C; k++) if (WarmSea(k)) { near[k] = k; dSea[k] = 0; pq.Enqueue(k, 0); }
            while (pq.TryDequeue(out int k, out double dk))
            {
                if (dk > dSea[k]) continue;
                int x = k % cw, y = k / cw, s = near[k], sx = s % cw, sy = s / cw;
                for (int i = 0; i < 8; i++)
                {
                    int nx = x + DX[i], ny = y + DY[i];
                    if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
                    int n = ny * cw + nx;
                    double dn = (kmC != null ? kmC[n] : km) * Math.Sqrt((nx - sx) * (nx - sx) + (ny - sy) * (ny - sy));
                    if (dn < dSea[n]) { dSea[n] = dn; near[n] = s; pq.Enqueue(n, dn); }
                }
            }
        }

        // ------------------------------------------------------------ seasons and continentality per cell
        var share = new double[C];
        var cont = new double[C];
        var north = new double[C];
        var hot = new double[C];
        var tropic = new double[C];
        var steppe = new double[C];
        var eastCold = new double[C];
        var eastRange = new double[C];
        var floor = new double[C];
        var monsoonC = new double[C];
        var localC = new double[C];
        Parallel.For(0, C, k =>
        {
            double la = lat[k], lo = lon[k];
            double up = Math.Exp(-Km(dUp[k]) / 1300), local = Math.Exp(-Km(dSea[k]) / 150);
            // Whether the nearest warm sea lies to the north (1 within about 25° of due north), and which body it is.
            double facingN = 0;
            byte nearBody = Land;
            if (near[k] >= 0 && near[k] != k)
            {
                int s = near[k];
                double b = MoveBearing(k, s % cw - k % cw, s / cw - k / cw) * Math.PI / 180;
                facingN = Clamp01((Math.Cos(b) - 0.7) / 0.25);
                nearBody = body[s];
            }
            // Summer drought: full south of a line up to 5.5° further north near the Mediterranean and 3.8° near the
            // ocean on the west than inland, at 42–43.5° across the dry interior of Asia; north-facing Black Sea and
            // Caspian shores get onshore summer rain.
            double eMed = Math.Exp(-Km(dMed[k]) / 200), eWest = Math.Exp(-Km(dWest[k]) / 600);
            double edge = Math.Max(40.5 + 5.5 * eMed, 40.5 + 3.8 * eWest);
            double dry = Clamp01((edge - la) / 2.5);
            double asia = SmoothStep(34, 42, lo), asiaEdge = 42 + 1.5 * Clamp01((lo - 45) / 25);
            if (globe) asia *= 1 - SmoothStep(70, 78, lo);
            dry = Math.Max(dry, asia * Clamp01((asiaEdge - la) / 2.5));
            double monsoon = Clamp01((Interp(MonLon, MonLat, lo) + 2.5 - la) / 5), wet = 0.92;
            double a = globe ? Math.Abs(la) : la;
            if (globe)
            {
                // The globe: the stage-1 drought holds in the western Old World north of the equator (to the Indus);
                // elsewhere summer drought is the west coasts' between 30° and 42° N or 38° S (California, central
                // Chile, the Cape, south-western and southern Australia), within some 500 km of the ocean on the
                // subtropical high's side. The summer rains reach the poleward edge of their longitude, two rainy
                // seasons near the equator (half the year's rain in each half), and East Asia's monsoon thins northwards.
                double oldWorld = la > 0 ? SmoothStep(-32, -28, lo) * (1 - SmoothStep(68, 78, lo)) : 0;
                double eW = Math.Exp(-Km(dOpenWest![k]) / 500);
                double top = la >= 0 ? 42 + 3 * eW : 37 + 1.5 * eW;
                double coast = Clamp01((a - 26) / 5) * Clamp01((top - a) / 2.5) * Clamp01(eW * 1.6);
                dry = oldWorld * dry + (1 - oldWorld) * coast;
                double monEdge = la >= 0 ? Interp(GlobeMonLonN, GlobeMonLatN, lo) : Interp(GlobeMonLonS, GlobeMonLatS, lo);
                monsoon = Clamp01((monEdge + 2.5 - a) / 5);
                wet = Math.Min(0.55 + 0.37 * SmoothStep(3, 12, a), 0.92 - 0.15 * SmoothStep(30, 42, a));
            }
            if (nearBody is Black or Inland) dry *= 1 - 0.9 * Math.Exp(-dSea[k] / 80) * facingN;
            double s0 = (0.40 + 0.28 * (1 - up)) * (1 - dry) + (0.22 - 0.12 * local) * dry;
            share[k] = s0 * (1 - monsoon) + wet * monsoon;
            // Continentality: the westerly fetch, tempered near any warm sea (less by the enclosed seas), and at least
            // the hot summers of the summer-drought lands.
            double westerly = (1 - 0.8 * up) * (1 - (nearBody is Ocean or Med ? 0.25 : 0.15) * local);
            double trades = 1 - 0.8 * local, mid = SmoothStep(22, 34, a);
            double hotSummer = dry * (1 - monsoon) * (1 - 0.55 * local) * (1 - 0.3 * up);
            cont[k] = Clamp01(Math.Max(mid * westerly + (1 - mid) * trades, hotSummer));
            // What the zonal temperature misses (fitted on 105 stations): the Gulf Stream's air towards the pole, the
            // hot summers of the dry lands (more on high dry plateaus, per province below), the tropics away from the
            // sea, and the hard winters of the steppe between the Black Sea and the Urals.
            north[k] = Math.Exp(-Km(dUp[k]) / 2500) * Math.Clamp(la - 53, 0, 12);
            hot[k] = dry * (1 - monsoon) * (1 - 0.55 * local);
            tropic[k] = Clamp01((32 - a) / 12) * (1 - 0.6 * local);
            steppe[k] = (1 - up) * Clamp01((la - 42) / 4) * Clamp01((52 - la) / 4);
            if (globe)
            {
                // The east sides of the northern continents (China, Korea, Japan; North America east of the Plains)
                // are colder than the zonal temperature by some 3-5 °C from 35° N: their winters come off the land.
                // East Asia's winter monsoon reaches the tropic (Guangzhou's January is 13 °C); North America's cold
                // air the Gulf coast. The range grows with it (Harbin's 42 °C, Beijing's 30).
                double eastAsia = SmoothStep(95, 105, lo) * (1 - SmoothStep(145, 150, lo)) * SmoothStep(15, 40, la);
                double eastAmerica = SmoothStep(-105, -95, lo) * (1 - SmoothStep(-55, -50, lo)) * SmoothStep(25, 40, la);
                // The sea alongside tempers both (New York against Chicago, Seoul against Beijing).
                eastCold[k] = la > 0 ? Math.Max(eastAsia, eastAmerica) * (1 - up) * (1 - 0.4 * local) : 0;
                eastRange[k] = la > 0 ? Math.Max(SmoothStep(95, 105, lo) * (1 - SmoothStep(145, 150, lo)) * SmoothStep(15, 35, la), eastAmerica) * (1 - up) * (1 - 0.5 * local) : 0;
                monsoonC[k] = monsoon;
                localC[k] = local;
                // The monsoon's rain over South and East Asia: about 1,300 mm by India's coasts, 1,900 by south China's
                // and South-East Asia's, less inland (2,500 km for a factor e) and north of 24°, to some 40% by 40° N
                // in China but 70% in Korea and Japan (the Kuroshio and the early-summer front).
                double baseRain = Interp(FloorLon, FloorRain, lo);
                double north = SmoothStep(24, 40, a) * (1 - 0.5 * SmoothStep(122, 127, lo));
                floor[k] = monsoon * baseRain * Math.Exp(-Km(dSea[k]) / 2500) * (1 - 0.6 * north) * SmoothStep(-12, -8, la);
            }
        });

        // ------------------------------------------------------------ per province
        int nProv = map.Count;
        var fields = new[] { share, cont, north, hot, tropic, steppe, eastCold, floor, eastRange, monsoonC, localC };
        var sum = new double[fields.Length, nProv];
        var count = new int[nProv];
        for (int k = 0; k < C; k++)
        {
            if (body[k] != Land) continue;
            int p = prov[k];
            for (int f = 0; f < fields.Length; f++) sum[f, p] += fields[f][k];
            count[p]++;
        }
        var res = new EarthClimate { SummerShare = new double[nProv], Continentality = new double[nProv], TempAnomaly = new double[nProv], RainFloor = new double[nProv], RangeAnomaly = new double[nProv] };
        int fallback = 0;
        var v = new double[fields.Length];
        for (int p = 0; p < nProv; p++)
        {
            var pd = map.Provinces[p];
            if (pd.Sea) { res.SummerShare[p] = res.Continentality[p] = res.TempAnomaly[p] = double.NaN; continue; }
            int k0 = Math.Min(ch - 1, pd.CenterY / F) * cw + Math.Min(cw - 1, pd.CenterX / F);
            if (count[p] == 0) fallback++;
            for (int f = 0; f < fields.Length; f++) v[f] = count[p] > 0 ? sum[f, p] / count[p] : fields[f][k0];
            res.SummerShare[p] = v[0];
            res.Continentality[p] = v[1];
            // Deserts and scrub mark the driest of the hot lands; high dry plateaus are warmer than free air at their height.
            double arid = 0, elevKm = 0;
            if (p < infos.Count && infos[p].Biome.Length == EarthBase.BiomeCount)
            {
                var bio = infos[p].Biome;
                arid = (bio[EarthBase.Desert] + 0.5 * bio[EarthBase.Shrub]) / Math.Max(1e-6, 1 - bio[EarthBase.Water]);
                elevKm = Math.Max(0, infos[p].Elev) / 1000;
            }
            // On the globe the tropics' heat away from the sea is the dry tropics' (the Sahara, Arabia, the Sahel):
            // the Congo's and the Amazon's forests are not hotter than the coast.
            double tropicHeat = globe ? 6.5 * v[4] * (0.25 + 0.75 * Math.Min(1, arid)) : 6.5 * v[4];
            // On the globe the hot summers are every desert's and scrub's outside the monsoon (the Tarim, the Mojave,
            // the Kalahari), not the summer-drought lands' alone.
            double hotP = globe ? Math.Max(v[3], Math.Min(1, arid) * (1 - v[9]) * (1 - 0.55 * v[10])) : v[3];
            res.TempAnomaly[p] = 0.5 * v[2] + hotP * (1.5 + 1.25 * arid + 1.5 * elevKm) + tropicHeat - 0.9 * v[5] - 3.5 * v[6];
            res.RainFloor[p] = v[7];
            res.RangeAnomaly[p] = 6 * v[8];
        }
        res.Summary = $"Earth seasons on a {cw}x{ch} grid of {km:F1} km: water cells ocean {cells[Ocean]}, Mediterranean {cells[Med]}, " +
                      $"Black Sea {cells[Black]}, inland seas {cells[Inland]}, lakes {cells[Lake]}; {fallback} small provinces read at their centre";
        return res;

        static double Km(double d) => double.IsInfinity(d) ? 1e5 : d;
    }

    static double Clamp01(double v) => Math.Clamp(v, 0, 1);

    static double SmoothStep(double a, double b, double x)
    {
        double t = Clamp01((x - a) / (b - a));
        return t * t * (3 - 2 * t);
    }

    static double Interp(double[] xs, double[] ys, double x)
    {
        if (x <= xs[0]) return ys[0];
        for (int i = 1; i < xs.Length; i++)
            if (x <= xs[i]) return ys[i - 1] + (ys[i] - ys[i - 1]) * (x - xs[i - 1]) / (xs[i] - xs[i - 1]);
        return ys[^1];
    }
}
