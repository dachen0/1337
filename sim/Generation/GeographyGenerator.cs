using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Sim.Map;

namespace Sim.Generation;

/// <summary>Knobs of <see cref="GeographyGenerator"/>. Sources for the numbers: docs/research/geography.md.</summary>
public sealed class GeoGenOptions
{
    public int Seed = 1337;
    /// <summary>Map scale (defines campaign_km_per_pixel) and the latitudes of the top and bottom map rows
    /// (campaign_lat_top / campaign_lat_bottom), so climate and the campaign seasons agree.</summary>
    public double KmPerPixel = 1.6;
    public double LatTop = 70, LatBottom = -70;
    /// <summary>True latitude at a map pixel (x, y), for maps drawn from real geography (earthgen); null: by row as
    /// above. Province climate and coastal winds use it; the prevailing-wind bands still go by row.</summary>
    public Func<double, double, double>? LatitudeAt;
    /// <summary>Last say on rain over a land province (province, modelled mm, the arid line in mm or NaN when asked
    /// for one heightmap cell's rain, which feeds the rivers), e.g. from real land cover (earthgen); null: none.</summary>
    public Func<int, double, double, double>? RainAdjust;
    /// <summary>Last say on the share of a land province's rain that falls in the summer half-year (province, modelled
    /// share), e.g. from real seasons the two half-year wind runs cannot know (earthgen: the subtropical summer drought,
    /// the monsoon); null: none. Applied to each heightmap cell of the province.</summary>
    public Func<int, double, double>? SummerShareAdjust;
    /// <summary>Last say on a land province's continentality (province, modelled value from 0 maritime to 1
    /// continental), which sets its yearly temperature range and moves its mean (earthgen); null: none. Applied to
    /// each heightmap cell of the province, so runoff and the rivers see the same temperatures.</summary>
    public Func<int, double, double>? ContinentalityAdjust;
    /// <summary>Last say on a land province's annual mean temperature (province, modelled °C at its settled height),
    /// e.g. warmth the zonal formula cannot know (earthgen: the Gulf Stream's north, the hot dry interiors); null:
    /// none. Applied to each heightmap cell of the province too, for runoff.</summary>
    public Func<int, double, double>? TempAdjust;
    /// <summary>Last say on a land province's yearly temperature range (province, modelled °C); null: none (earthgen
    /// on the globe: the east sides of the northern continents, whose winters come off the land).</summary>
    public Func<int, double, double>? RangeAdjust;
    /// <summary>Heightmap byte of the coastline (WorldGenerator writes the sea at or below 100).</summary>
    public double SeaByte = 100;
    /// <summary>Land height in metres = MaxElevation × ((byte - SeaByte) / (255 - SeaByte)) ^ ElevationExponent.</summary>
    public double MaxElevation = 4500;
    public double ElevationExponent = 1.6;
    /// <summary>Temperature lapse rate, °C per km of height.</summary>
    public double LapseRate = 6.5;
    /// <summary>Mean flow (m³/s) at which a river is drawn (minor), navigable, and a great river.</summary>
    public double MinorFlow = 20, NavigableFlow = 60, GreatFlow = 600;
    /// <summary>Sea moisture decays inland over this distance (km) along the prevailing wind.</summary>
    public double MoistureKm = 2500;
    /// <summary>Air holds e-fold less water vapour per this many metres of ascent (the vapour scale height).</summary>
    public double VapourScaleM = 2200;
    /// <summary>Sea air's mildness (against continental extremes) decays over this distance (km).</summary>
    public double MaritimeKm = 1200;
    /// <summary>Share of the zonal rainfall that falls even where no sea moisture arrives (local recycling, storms).</summary>
    public double RainFloor = 0.12;
    /// <summary>Rain from moisture forced out by ascent: mm per (mm of zonal rain × vapour removed per km).</summary>
    public double OrographicKm = 230;
    /// <summary>A border is a range crossing when its col is this many metres above both valley floors and this high.</summary>
    public double RangeMinClimb = 250, RangeMinCol = 600;
    /// <summary>A range crossing is a pass when no other crossing within this distance (km) has a lower col.</summary>
    public double PassSpacingKm = 150;
    /// <summary>A navigable river forms a border (a crossing) when it runs this close to it for this many cells, or this share of it.</summary>
    public int CrossingMinCells = 5;
    public double CrossingShare = 0.25;
}

/// <summary>Output of <see cref="GeographyGenerator.Generate"/>.</summary>
public sealed class GeoGenResult
{
    public GeographyFile File = new();
    public byte[] Json = Array.Empty<byte>();
    public string Summary = "";
    /// <summary>For tests: river paths in heightmap cells from source to sea, with the water surface height along each (m).</summary>
    public List<(int[] Cells, float[] Surface)> RawRivers = new();
    public int GridWidth, GridHeight;
}

/// <summary>
/// Derives geography layers from an existing province map and heightmap without changing either: climate (latitude
/// bands, height, distance from the sea, prevailing winds and rain shadow), rivers (flow accumulation on the
/// depression-filled heightmap, weighted by runoff), harbours, relief, mountain passes and town sites.
/// Deterministic for a given map, heightmap and seed. Works on the heightmap's grid (half the map resolution).
/// </summary>
public static class GeographyGenerator
{
    // Zonal tables on |latitude| (degrees), piecewise linear. Rain: mm a year over the sea at that latitude
    // (ITCZ, subtropical highs, mid-latitude storm tracks, polar desert). Wind: eastward component and component
    // towards the equator of the mean surface wind (trades, westerlies, polar easterlies).
    static readonly double[] TabLat = { 0, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55, 60, 65, 70, 80, 90 };
    static readonly double[] TabRain = { 2300, 2200, 1800, 1300, 1000, 800, 750, 800, 950, 1050, 1050, 950, 800, 600, 450, 300, 200 };
    static readonly double[] TabWindE = { -0.8, -0.9, -1.0, -1.0, -0.8, -0.5, 0, 0.6, 0.9, 1.0, 1.0, 0.9, 0.3, -0.2, -0.5, -0.6, -0.6 };
    static readonly double[] TabWindEq = { 0, 0.2, 0.3, 0.35, 0.35, 0.3, 0, -0.2, -0.3, -0.3, -0.3, -0.2, 0, 0.2, 0.3, 0.3, 0.3 };
    /// <summary>Bands move this many degrees towards the summer pole and back (Mediterranean dry summers, monsoon rains).</summary>
    const double SeasonShift = 6;
    public static double RouteSigma = 2.5;

    static double Tab(double[] v, double absLat)
    {
        absLat = Math.Clamp(absLat, 0, 90);
        int i = 1;
        while (i < TabLat.Length - 1 && TabLat[i] < absLat) i++;
        double t = (absLat - TabLat[i - 1]) / (TabLat[i] - TabLat[i - 1]);
        return v[i - 1] + (v[i] - v[i - 1]) * Math.Clamp(t, 0, 1);
    }

    /// <summary>Sea-level annual mean temperature (°C): warmer on mild coasts, colder in continental interiors at high latitude.</summary>
    public static double SeaLevelTemp(double lat, double continentality)
    {
        double a = Math.Abs(lat);
        double hi = Math.Max(0, a - 35);
        return 27 - 0.0068 * a * a + (1 - continentality) * hi * 0.1 - continentality * hi * 0.15;
    }

    /// <summary>Warmest minus coldest monthly mean (°C).</summary>
    public static double TempRange(double lat, double continentality) => 1 + Math.Abs(lat) * (0.13 + 0.5 * continentality);

    /// <summary>Days a year with mean temperature above a threshold, for a sinusoidal year.</summary>
    public static double DaysAbove(double mean, double range, double threshold)
    {
        double amp = Math.Max(0.01, range / 2);
        if (mean - amp >= threshold) return 365;
        if (mean + amp <= threshold) return 0;
        return 365 * Math.Acos((threshold - mean) / amp) / Math.PI;
    }

    /// <summary>Potential evapotranspiration, mm a year, from the annual mean temperature (a Thornthwaite-like fit).</summary>
    public static double Pet(double temp) => Math.Max(150, 330 + 42 * temp);

    /// <summary>Runoff (mm a year) by Fu's form of the Budyko curve.</summary>
    public static double Runoff(double rain, double pet)
    {
        if (rain <= 0) return 0;
        const double w = 2.2;
        double phi = pet / rain;
        return Math.Max(0, rain * (Math.Pow(1 + Math.Pow(phi, w), 1 / w) - phi));
    }

    /// <summary>Simplified Köppen class (see docs/research/geography.md).</summary>
    public static string ClassifyClimate(double temp, double range, double rain, double summerShare)
    {
        double cold = temp - range / 2, warm = temp + range / 2;
        double add = summerShare >= 0.7 ? 280 : summerShare <= 0.3 ? 0 : 140;
        double dry = 20 * temp + add;
        if (warm < 10) return "tundra";
        if (rain < dry) return rain < dry / 2 ? "desert" : "steppe";
        if (cold >= 18) return rain >= 1500 && summerShare < 0.75 ? "tropical" : "savanna";
        if (cold >= -3)
        {
            double summer = rain * summerShare, winter = rain - summer;
            if (summer < winter * 0.45 && summer / 6 < 60) return "mediterranean";
            return warm >= 22 ? "subtropical" : "oceanic";
        }
        return DaysAbove(temp, range, 10) >= 120 ? "continental" : "subarctic";
    }

    /// <summary>Rain-multiplier the existing terrain implies (log), so the climate agrees with the deserts, marshes and forests already drawn.</summary>
    static double TerrainMoisture(string terrain) => terrain switch
    {
        "desert" => Math.Log(0.3),
        "marsh" => Math.Log(1.3),
        "forest" => Math.Log(1.15),
        "plains" => Math.Log(0.9),
        "tundra" => Math.Log(0.85),
        _ => 0,
    };

    static readonly int[] DX8 = { 1, -1, 0, 0, 1, -1, 1, -1 };
    static readonly int[] DY8 = { 0, 0, 1, -1, 1, 1, -1, -1 };

    public static GeoGenResult Generate(MapData map, PngImage height, byte[] heightBytes, GeoGenOptions o, Action<string>? log = null)
    {
        log ??= _ => { };
        var clock = Stopwatch.StartNew();
        void Step(string what) => log($"[{clock.Elapsed.TotalSeconds,5:F1}s] {what}");
        if (height.Channels != 1 && height.Channels != 3 && height.Channels != 4) throw new InvalidDataException("heightmap.png must be greyscale or RGB");

        // ------------------------------------------------------------ grid
        Step("Grid");
        int W = map.Width, H = map.Height, gw = height.Width, gh = height.Height, G = gw * gh;
        double sx = (double)W / gw, sy = (double)H / gh;
        double cellKm = o.KmPerPixel * Math.Sqrt(sx * sy), cellArea = o.KmPerPixel * sx * o.KmPerPixel * sy;
        int nProv = map.Count;
        var prov = new int[G];
        var land = new bool[G];
        var elev = new float[G];      // metres; negative below the sea
        Parallel.For(0, gh, y =>
        {
            int py = Math.Min(H - 1, (int)((y + 0.5) * sy));
            for (int x = 0; x < gw; x++)
            {
                int c = y * gw + x;
                int px = Math.Min(W - 1, (int)((x + 0.5) * sx));
                int p = map.Pixels[py * W + px];
                prov[c] = p;
                land[c] = !map.Provinces[p].Sea;
                double b = height.Pixels[c * height.Channels];
                if (land[c])
                {
                    double t = Math.Clamp((b - o.SeaByte) / (255 - o.SeaByte), 0, 1);
                    elev[c] = (float)Math.Max(1, o.MaxElevation * Math.Pow(t, o.ElevationExponent));
                }
                else elev[c] = (float)(-Math.Max(0, o.SeaByte - b) / Math.Max(1, o.SeaByte) * 4000 - 1);
            }
        });
        // A map's row latitude for the wind and rain bands: linear between its top and bottom edges, except on a map
        // that wraps (the globe, Miller's cylindrical projection), where it is the projection's latitude: a linear
        // row latitude there put 40° N at 27° N and the equator at 6° S, and with them the deserts and the rain belts.
        bool rowsFromProjection = map.WrapsX && o.LatitudeAt != null;
        double LatOfY(double mapY) => rowsFromProjection ? o.LatitudeAt!(W * 0.5, Math.Clamp(mapY, 0, H)) : o.LatTop + (o.LatBottom - o.LatTop) * mapY / H;
        double LatOfProvince(int p) => o.LatitudeAt != null ? o.LatitudeAt(map.Provinces[p].CenterX + 0.5, map.Provinces[p].CenterY + 0.5)
                                                            : LatOfY(map.Provinces[p].CenterY + 0.5);

        // Cells by province (counting sort), for per-province statistics.
        var provStart = new int[nProv + 1];
        for (int c = 0; c < G; c++) provStart[prov[c] + 1]++;
        for (int p = 0; p < nProv; p++) provStart[p + 1] += provStart[p];
        var provCells = new int[G];
        {
            var fill = (int[])provStart.Clone();
            for (int c = 0; c < G; c++) provCells[fill[prov[c]]++] = c;
        }
        int CellOfCenter(int p) =>
            Math.Min(gh - 1, (int)(map.Provinces[p].CenterY / sy)) * gw + Math.Min(gw - 1, (int)(map.Provinces[p].CenterX / sx));

        // Smoothed land height (no sea mixed in) for routing, slopes and passes.
        var landH = new float[G];
        for (int c = 0; c < G; c++) landH[c] = land[c] ? elev[c] : 0;
        // A map that wraps (the globe) is round east to west: blurs, distances, slopes and border pairs cross the seam.
        bool wrap = map.WrapsX;
        var smooth = Blur(landH, gw, gh, 1.2, wrap);
        // Rivers follow a smoother surface: the heightmap's fine grooves would otherwise line them up in parallel streaks.
        var routeH = Blur(landH, gw, gh, RouteSigma, wrap);

        // ------------------------------------------------------------ climate on a coarse grid
        Step("Climate: winds, moisture and rain shadow");
        int F = Math.Max(1, (int)Math.Round(25 / cellKm));
        int cw = (gw + F - 1) / F, ch = (gh + F - 1) / F, C = cw * ch;
        double stepKmBase = F * cellKm;
        var zC = new float[C];
        var seaC = new bool[C];
        var aNum = new float[C];
        var aDen = new float[C];
        var terrMoist = new double[nProv];
        for (int p = 0; p < nProv; p++) terrMoist[p] = map.Provinces[p].Sea ? 0 : TerrainMoisture(map.Provinces[p].Terrain);
        for (int cy = 0; cy < ch; cy++)
            for (int cx = 0; cx < cw; cx++)
            {
                double z = 0, a = 0; int n = 0, nl = 0;
                for (int y = cy * F; y < Math.Min(gh, cy * F + F); y++)
                    for (int x = cx * F; x < Math.Min(gw, cx * F + F); x++)
                    {
                        int c = y * gw + x;
                        n++;
                        if (!land[c]) continue;
                        nl++; z += elev[c]; a += terrMoist[prov[c]];
                    }
                int k = cy * cw + cx;
                zC[k] = (float)(n > 0 ? z / n : 0);
                seaC[k] = nl * 2 < n;
                aNum[k] = (float)a; aDen[k] = nl;
            }
        // Terrain moisture anomaly, smoothed over ~40 km (normalised convolution so coasts are not diluted).
        var aBlurN = Blur(aNum, cw, ch, 1.5, wrap);
        var aBlurD = Blur(aDen, cw, ch, 1.5, wrap);
        var anomC = new float[C];
        for (int k = 0; k < C; k++) anomC[k] = aBlurD[k] > 1e-3f ? aBlurN[k] / aBlurD[k] : 0;
        var seaDistKm = Chamfer(seaC, cw, ch, stepKmBase, wrap);
        var rowLat = new double[ch];
        for (int cy = 0; cy < ch; cy++) rowLat[cy] = LatOfY(Math.Min(H, (cy * F + F * 0.5) * sy));

        var rainSeason = new float[2][];
        var contSeason = new float[2][];
        for (int s = 0; s < 2; s++)
        {
            double shift = s == 0 ? -SeasonShift : SeasonShift; // 0: summer half-year (bands towards the pole), 1: winter
            var dirX = new double[ch]; var dirY = new double[ch]; var wind = new double[ch]; var p0 = new double[ch];
            for (int cy = 0; cy < ch; cy++)
            {
                double lat = rowLat[cy], eff = Math.Abs(Math.Abs(lat) + shift);
                double u = Tab(TabWindE, eff), veq = Tab(TabWindEq, eff);
                double vy = lat >= 0 ? veq : -veq;   // map y grows southwards; the equator is mid-map
                double sp = Math.Sqrt(u * u + vy * vy);
                wind[cy] = Math.Clamp(sp / 0.4, 0, 1);
                dirX[cy] = sp > 1e-6 ? u / sp : 0; dirY[cy] = sp > 1e-6 ? vy / sp : 0;
                p0[cy] = Tab(TabRain, eff);
            }
            var seaMoist = SeaMoisture(cw, ch, seaC, rowLat, shift, stepKmBase);
            var q = Advect(cw, ch, seaC, seaMoist, zC, dirX, dirY, stepKmBase, o.MoistureKm, o.VapourScaleM, out var removed, out var stepLen);
            var m = Advect(cw, ch, seaC, null, zC, dirX, dirY, stepKmBase, o.MaritimeKm, 4000, out _, out _);
            var rain = new float[C];
            var cont = new float[C];
            for (int cy = 0; cy < ch; cy++)
                for (int cx = 0; cx < cw; cx++)
                {
                    int k = cy * cw + cx;
                    double w = 0.75 * wind[cy];
                    double qIso = Math.Exp(-seaDistKm[k] / 500), mIso = Math.Exp(-seaDistKm[k] / 300);
                    double qe = seaC[k] ? seaMoist[k] : w * q[k] + (1 - w) * qIso;
                    double me = seaC[k] ? 1 : w * m[k] + (1 - w) * mIso;
                    double oro = seaC[k] ? 0 : p0[cy] * o.OrographicKm * wind[cy] * removed[k] / Math.Max(1, stepLen[k] * stepKmBase);
                    rain[k] = (float)(p0[cy] * (o.RainFloor + (1 - o.RainFloor) * qe) + oro);
                    cont[k] = (float)Math.Clamp(1 - me, 0, 1);
                }
            rainSeason[s] = Blur(rain, cw, ch, 1.0, wrap);
            contSeason[s] = Blur(cont, cw, ch, 1.0, wrap);
        }

        // Per heightmap cell: annual rain (with the terrain anomaly), summer share, continentality, temperature, runoff.
        Step("Climate per cell and runoff");
        var cellRain = new float[G];
        var cellSummer = new float[G];
        var cellCont = new float[G];
        var runoffQ = new double[G]; // m³/s generated in the cell
        Parallel.For(0, gh, y =>
        {
            double rowLatY = LatOfY((y + 0.5) * sy);
            double fy = (y + 0.5) / F - 0.5;
            for (int x = 0; x < gw; x++)
            {
                double lat = o.LatitudeAt != null ? o.LatitudeAt((x + 0.5) * sx, (y + 0.5) * sy) : rowLatY;
                int c = y * gw + x;
                double fx = (x + 0.5) / F - 0.5;
                double rs = Sample(rainSeason[0], cw, ch, fx, fy, wrap), rw = Sample(rainSeason[1], cw, ch, fx, fy, wrap);
                double cont = 0.5 * (Sample(contSeason[0], cw, ch, fx, fy, wrap) + Sample(contSeason[1], cw, ch, fx, fy, wrap));
                if (land[c] && o.ContinentalityAdjust != null) cont = o.ContinentalityAdjust(prov[c], cont);
                double anom = Sample(anomC, cw, ch, fx, fy, wrap);
                double r = 0.5 * (rs + rw);
                if (land[c]) r *= Math.Exp(0.5 * anom + 0.5 * terrMoist[prov[c]]);
                if (land[c] && o.RainAdjust != null) r = o.RainAdjust(prov[c], r, double.NaN);
                cellRain[c] = (float)r;
                double summer = rs / Math.Max(1e-6, rs + rw);
                if (land[c] && o.SummerShareAdjust != null) summer = o.SummerShareAdjust(prov[c], summer);
                cellSummer[c] = (float)summer;
                cellCont[c] = (float)cont;
                if (!land[c]) continue;
                double t = SeaLevelTemp(lat, cont) - o.LapseRate * elev[c] / 1000;
                if (o.TempAdjust != null) t = o.TempAdjust(prov[c], t);
                runoffQ[c] = Runoff(r, Pet(t)) * cellArea / 31557.6;
            }
        });

        // ------------------------------------------------------------ rivers
        Step("Rivers: priority flood");
        var noiseA = new Perlin((ulong)o.Seed * 0x9E3779B97F4A7C15UL + 101);
        var noiseB = new Perlin((ulong)o.Seed * 0x9E3779B97F4A7C15UL + 202);
        // The water surface follows the smoothed heightmap. Across flats and filled basins (where the heightmap gives
        // no slope) water spreads from the outlet at a rate that varies with smooth noise, so the channels there wind
        // like real lowland rivers instead of running in straight lines.
        var surf = new float[G];
        var jitter = new float[G];
        Parallel.For(0, gh, y =>
        {
            for (int x = 0; x < gw; x++)
            {
                int c = y * gw + x;
                surf[c] = land[c] ? routeH[c] : elev[c];
                double xk = x * cellKm, yk = y * cellKm;
                jitter[c] = (float)Math.Exp(1.6 * noiseA.Fbm(xk / 60, yk / 60, 3) + 0.6 * noiseB.Fbm(xk / 15, yk / 15, 2));
            }
        });
        var filled = new float[G];
        var receiver = new int[G];
        Array.Fill(receiver, -1);
        var visited = new bool[G];
        var order = new int[G];
        int nOrder = 0;
        var heap = new CellHeap(1 << 16);
        for (int c = 0; c < G; c++)
        {
            if (!land[c]) continue;
            int x = c % gw, y = c / gw;
            for (int d = 0; d < 8; d++)
            {
                int nx = x + DX8[d], ny = y + DY8[d];
                if (nx < 0 || ny < 0 || nx >= gw || ny >= gh) continue;
                int n = ny * gw + nx;
                if (land[n]) continue;
                receiver[c] = n;
                visited[c] = true;
                filled[c] = surf[c];
                heap.Push(surf[c], c);
                break;
            }
        }
        const float Eps = 0.0005f;
        while (heap.Count > 0)
        {
            int c = heap.Pop();
            order[nOrder++] = c;
            int x = c % gw, y = c / gw;
            float fc = filled[c];
            for (int d = 0; d < 8; d++)
            {
                int nx = x + DX8[d], ny = y + DY8[d];
                if (nx < 0 || ny < 0 || nx >= gw || ny >= gh) continue;
                int n = ny * gw + nx;
                if (visited[n] || !land[n]) continue;
                visited[n] = true;
                receiver[n] = c;
                float rise = Eps * jitter[n] * (d < 4 ? 1f : 1.4142f);
                filled[n] = Math.Max(surf[n], fc + rise);
                heap.Push(filled[n], n);
            }
        }
        // Receivers: Rho8 (Fairfield & Leymarie 1991) on the filled surface: the steepest strictly lower neighbour, with
        // diagonal distances drawn per cell from [1, 2) so channels follow the true slope direction on average instead
        // of the eight compass lines. Strictly lower keeps every path running downhill to the sea.
        ulong rhoSeed = (ulong)o.Seed * 0xD1B54A32D192ED03UL + 7;
        Parallel.For(0, gh, y =>
        {
            for (int x = 0; x < gw; x++)
            {
                int c = y * gw + x;
                if (!land[c] || !visited[c]) continue;
                double rho = (Hash64(rhoSeed ^ (ulong)c) >> 11) * (1.0 / (1UL << 53));
                double diag = 2 - rho, best = 0;
                int bestN = -1;
                float fc = filled[c];
                for (int d = 0; d < 8; d++)
                {
                    int nx = x + DX8[d], ny = y + DY8[d];
                    if (nx < 0 || ny < 0 || nx >= gw || ny >= gh) continue;
                    int n = ny * gw + nx;
                    float fn = land[n] ? filled[n] : Math.Min(0f, elev[n]);
                    if (fn >= fc) continue;
                    // Never step diagonally into a province that only touches this one at a corner.
                    if (d >= 4 && prov[n] != prov[c] && !map.AreNeighbors(prov[c], prov[n])) continue;
                    double drop = (fc - fn) / (d < 4 ? 1 : diag);
                    if (drop > best) { best = drop; bestN = n; }
                }
                if (bestN >= 0) receiver[c] = bestN;
            }
        });
        // The flood popped cells in non-decreasing filled height, so walking `order` backwards visits every cell
        // before its (strictly lower) receiver.
        var orderIndex = new int[G];
        Array.Fill(orderIndex, int.MaxValue);
        for (int i = 0; i < nOrder; i++) orderIndex[order[i]] = i;

        Step("Rivers: flow accumulation");
        var flow = new double[G];
        for (int c = 0; c < G; c++) flow[c] = runoffQ[c];
        for (int i = nOrder - 1; i >= 0; i--)
        {
            int c = order[i], r = receiver[c];
            if (r >= 0 && land[r]) flow[r] += flow[c];
        }
        var cls = new byte[G];
        for (int c = 0; c < G; c++)
            if (land[c] && visited[c]) cls[c] = (byte)(flow[c] >= o.GreatFlow ? 3 : flow[c] >= o.NavigableFlow ? 2 : flow[c] >= o.MinorFlow ? 1 : 0);

        Step("Rivers: lines");
        var up = new int[G];        // river cells flowing into this one
        var upOne = new int[G];
        var upNav = new int[G];     // navigable river cells flowing in (confluences)
        void CountUp()
        {
            Array.Clear(up); Array.Clear(upNav);
            for (int c = 0; c < G; c++)
            {
                if (cls[c] == 0) continue;
                int r = receiver[c];
                if (r < 0 || !land[r]) continue;
                up[r]++; upOne[r] = c;
                if (cls[c] >= 2) upNav[r]++;
            }
        }
        CountUp();
        // Drop minor streams shorter than ~20 km from their head to the next junction or the sea: short coastal
        // streams and side stubs that only clutter the map (their water still counts downstream).
        int minLen = Math.Max(2, (int)Math.Round(20 / cellKm));
        var stub = new List<int>();
        for (int round = 0; round < 2; round++)
        {
            for (int c0 = 0; c0 < G; c0++)
            {
                if (cls[c0] != 1 || up[c0] != 0) continue;
                stub.Clear();
                int cur = c0;
                while (cur >= 0 && land[cur] && cls[cur] == 1 && (cur == c0 || up[cur] == 1) && stub.Count <= minLen)
                {
                    stub.Add(cur);
                    cur = receiver[cur];
                }
                if (stub.Count < minLen) foreach (int c in stub) cls[c] = 0;
            }
            CountUp();
        }
        var isStart = new bool[G];
        for (int c = 0; c < G; c++)
            if (cls[c] > 0 && (up[c] != 1 || cls[upOne[c]] != cls[c])) isStart[c] = true;
        var result = new GeoGenResult { GridWidth = gw, GridHeight = gh };
        var file = result.File;
        file.Source = new GeoSource { Seed = o.Seed, Provinces = map.Hash, Heightmap = MapLoader.Fnv64(heightBytes).ToString("x16") };
        var lineCells = new List<int>();
        for (int c0 = 0; c0 < G; c0++)
        {
            if (!isStart[c0]) continue;
            lineCells.Clear();
            lineCells.Add(c0);
            int cur = c0;
            int? mouth = null;
            while (true)
            {
                int r = receiver[cur];
                if (r < 0) break;
                lineCells.Add(r);
                if (!land[r]) { mouth = prov[r]; break; }
                if (isStart[r]) break;
                cur = r;
            }
            if (lineCells.Count < 2) continue;
            var pts = new List<(double X, double Y)>(lineCells.Count);
            foreach (int c in lineCells) pts.Add(((c % gw + 0.5) * sx, (c / gw + 0.5) * sy));
            var smoothPts = Simplify(Chaikin(Chaikin(pts)), 0.35);
            var arr = new double[smoothPts.Count * 2];
            for (int i = 0; i < smoothPts.Count; i++)
            {
                arr[i * 2] = Math.Round(Math.Clamp(smoothPts[i].X, 0, W), 1);
                arr[i * 2 + 1] = Math.Round(Math.Clamp(smoothPts[i].Y, 0, H), 1);
            }
            int last = land[lineCells[^1]] ? lineCells[^1] : lineCells[^2];
            file.Rivers.Add(new RiverLine { Class = cls[c0], Flow = R1(flow[c0]), FlowEnd = R1(flow[last]), Mouth = mouth, Points = arr });
        }
        // Whole rivers from each head to the sea, for the tests and the summary.
        for (int c0 = 0; c0 < G; c0++)
        {
            if (cls[c0] == 0 || up[c0] != 0) continue;
            var cells = new List<int>();
            var surfAlong = new List<float>();
            int cur = c0;
            while (cur >= 0 && cells.Count < G)
            {
                cells.Add(cur);
                surfAlong.Add(land[cur] ? filled[cur] : elev[cur]);
                if (!land[cur]) break;
                cur = receiver[cur];
            }
            result.RawRivers.Add((cells.ToArray(), surfAlong.ToArray()));
        }

        // ------------------------------------------------------------ provinces: relief and climate
        Step("Relief and climate per province");
        var geo = new ProvinceGeo[nProv];
        var floor = new double[nProv];
        var meanElev = new double[nProv];
        var slope = new float[G];
        Parallel.For(0, gh, y =>
        {
            for (int x = 0; x < gw; x++)
            {
                int c = y * gw + x;
                if (!land[c]) continue;
                int xe = wrap ? (x + 1) % gw : Math.Min(gw - 1, x + 1), xw = wrap ? (x + gw - 1) % gw : Math.Max(0, x - 1);
                double ex = (smooth[y * gw + xe] - smooth[y * gw + xw]) / (2 * cellKm);
                double ey = (smooth[Math.Min(gh - 1, y + 1) * gw + x] - smooth[Math.Max(0, y - 1) * gw + x]) / (2 * cellKm);
                slope[c] = (float)Math.Sqrt(ex * ex + ey * ey);
            }
        });
        Parallel.For(0, nProv, p =>
        {
            var pd = map.Provinces[p];
            int a = provStart[p], b = provStart[p + 1];
            var g = new ProvinceGeo();
            geo[p] = g;
            double lat = LatOfProvince(p);
            g.Lat = Math.Round(lat, 1);
            double rain = 0, summer = 0, cont = 0;
            int n = b - a;
            if (n == 0)
            {
                int c = CellOfCenter(p);
                rain = cellRain[c]; summer = cellSummer[c]; cont = cellCont[c];
            }
            else
                for (int i = a; i < b; i++) { int c = provCells[i]; rain += cellRain[c]; summer += cellSummer[c]; cont += cellCont[c]; }
            int nn = Math.Max(1, n);
            rain /= nn; summer /= nn; cont /= nn;
            double settled = 0;
            if (!pd.Sea)
            {
                var hs = new float[Math.Max(1, n)];
                double sum = 0, mx = 0, sl = 0;
                if (n == 0) { hs[0] = elev[CellOfCenter(p)]; sum = hs[0]; mx = hs[0]; }
                for (int i = 0; i < n; i++) { int c = provCells[a + i]; hs[i] = elev[c]; sum += elev[c]; mx = Math.Max(mx, elev[c]); sl += slope[c]; }
                Array.Sort(hs);
                settled = hs[(int)(hs.Length * 0.3)];
                floor[p] = hs[(int)(hs.Length * 0.1)];
                meanElev[p] = sum / Math.Max(1, n);
                g.Elev = (int)Math.Round(meanElev[p]);
                g.ElevMax = (int)Math.Round(mx);
                g.Rough = Math.Round(sl / Math.Max(1, n), 1);
            }
            double temp = SeaLevelTemp(lat, cont) - o.LapseRate * settled / 1000;
            if (!pd.Sea && o.TempAdjust != null) temp = o.TempAdjust(p, temp);
            double range = TempRange(lat, cont);
            if (!pd.Sea && o.RangeAdjust != null) range = o.RangeAdjust(p, range);
            g.Temp = Math.Round(temp, 1);
            g.TempRange = Math.Round(range, 1);
            g.SummerRain = Math.Round(summer, 2);
            // Keep the climate consistent with the terrain already drawn: deserts are arid, forests are not.
            double dryLine = Math.Max(60, 20 * temp + (summer >= 0.7 ? 280 : summer <= 0.3 ? 0 : 140));
            if (pd.Terrain == "desert") rain = Math.Min(rain, 0.45 * dryLine);
            if (pd.Terrain == "forest") rain = Math.Max(rain, 1.15 * dryLine);
            if (o.RainAdjust != null && !pd.Sea) rain = o.RainAdjust(p, rain, dryLine);
            g.Rain = Math.Round(rain / 10) * 10;
            g.Season = (int)Math.Round(DaysAbove(temp, range, 5));
            g.Climate = pd.Sea ? "sea" : ClassifyClimate(temp, range, g.Rain, summer);
        });

        // ------------------------------------------------------------ provinces: rivers
        Step("Rivers per province");
        var mainCell = new int[nProv];
        Array.Fill(mainCell, -1);
        for (int c = 0; c < G; c++)
        {
            if (cls[c] == 0) continue;
            int p = prov[c];
            int m = mainCell[p];
            if (m < 0 || flow[c] > flow[m] || (flow[c] == flow[m] && orderIndex[c] < orderIndex[m])) mainCell[p] = c;
        }
        var mouthCell = new int[nProv];
        var confCell = new int[nProv];
        Array.Fill(mouthCell, -1);
        Array.Fill(confCell, -1);
        for (int c = 0; c < G; c++)
        {
            if (cls[c] < 2) continue;
            int p = prov[c], r = receiver[c];
            if (r >= 0 && !land[r] && (mouthCell[p] < 0 || flow[c] > flow[mouthCell[p]])) mouthCell[p] = c;
            if (upNav[c] >= 2 && (confCell[p] < 0 || flow[c] > flow[confCell[p]])) confCell[p] = c;
        }
        for (int p = 0; p < nProv; p++)
        {
            int m = mainCell[p];
            if (m < 0 || map.Provinces[p].Sea) continue;
            var g = geo[p];
            g.River = cls[m];
            g.RiverFlow = R1(flow[m]);
            // Follow the river out of the province to the next neighbour (or the sea).
            int cur = receiver[m], guard = 0;
            while (cur >= 0 && guard++ < 10000)
            {
                int q = prov[cur];
                if (q != p && map.AreNeighbors(p, q)) { g.RiverDown = q; break; }
                if (!land[cur]) break;
                if (q != p && !map.AreNeighbors(p, q)) break;
                cur = receiver[cur];
            }
            // A navigable river reaches the sea here (it may be a smaller one than the main river, which can flow on).
            g.Mouth = mouthCell[p] >= 0;
            g.Confluence = confCell[p] >= 0;
        }
        BreakRiverLoops(geo, map);
        int deadEnds = CutDeadEnds(geo, map);

        // ------------------------------------------------------------ borders: rivers along borders, passes
        Step("Borders: river crossings and passes");
        var borderLen = new Dictionary<long, int>();
        var borderH = new Dictionary<long, List<(float H, int Cell)>>();
        for (int y = 0; y < gh; y++)
            for (int x = 0; x < gw; x++)
            {
                int c = y * gw + x;
                if (!land[c]) continue;
                if (x + 1 < gw) Pair(c, c + 1);
                else if (wrap) Pair(c, c + 1 - gw); // across the seam
                if (y + 1 < gh) Pair(c, c + gw);
            }
        void Pair(int c, int n)
        {
            // Cells sample the map: two cells side by side can hold provinces that only meet at a corner, or not at all.
            if (!land[n] || prov[n] == prov[c] || !map.AreNeighbors(prov[c], prov[n])) return;
            long k = GeographyData.Key(prov[c], prov[n]);
            borderLen[k] = borderLen.GetValueOrDefault(k) + 1;
            if (!borderH.TryGetValue(k, out var list)) borderH[k] = list = new List<(float, int)>();
            list.Add((Math.Max(smooth[c], smooth[n]), smooth[c] >= smooth[n] ? c : n));
        }
        var borderRiver = new Dictionary<long, int>();
        var nearCount = new Dictionary<long, int>();
        var near = new List<int>(8);
        int rad = (int)Math.Ceiling(1.6 * Math.Max(sx, sy));
        for (int c = 0; c < G; c++)
        {
            if (cls[c] == 0) continue;
            int r = receiver[c];
            if (r >= 0 && land[r] && prov[r] != prov[c] && map.AreNeighbors(prov[c], prov[r]))
            {
                long k = GeographyData.Key(prov[c], prov[r]);
                borderRiver[k] = Math.Max(borderRiver.GetValueOrDefault(k), cls[c]);
            }
            if (cls[c] < 2) continue;
            int cx = (int)((c % gw + 0.5) * sx), cyy = (int)((c / gw + 0.5) * sy);
            near.Clear();
            for (int py = Math.Max(0, cyy - rad); py <= Math.Min(H - 1, cyy + rad); py++)
                for (int px = Math.Max(0, cx - rad); px <= Math.Min(W - 1, cx + rad); px++)
                {
                    int q = map.Pixels[py * W + px];
                    if (!map.Provinces[q].Sea && !near.Contains(q)) near.Add(q);
                }
            for (int i = 0; i < near.Count; i++)
                for (int j = i + 1; j < near.Count; j++)
                {
                    if (!map.AreNeighbors(near[i], near[j])) continue;
                    long k = GeographyData.Key(near[i], near[j]);
                    nearCount[k] = nearCount.GetValueOrDefault(k) + 1;
                    borderRiver[k] = Math.Max(borderRiver.GetValueOrDefault(k), cls[c]);
                }
        }
        var borders = new Dictionary<long, BorderGeo>();
        BorderGeo B(long k)
        {
            if (!borders.TryGetValue(k, out var b)) borders[k] = b = new BorderGeo { A = (int)(k >> 32), B = (int)(k & 0xFFFFFFFF) };
            return b;
        }
        foreach (var (k, rc) in borderRiver)
        {
            if (rc < 2) continue;
            var b = B(k);
            b.River = rc;
            int len = borderLen.GetValueOrDefault(k);
            int nc = nearCount.GetValueOrDefault(k);
            b.Crossing = nc >= Math.Max(o.CrossingMinCells, o.CrossingShare * len);
        }
        // Range crossings: borders whose lowest point is well above both valley floors.
        var crossings = new List<(long Key, double Col, int Cell, double Climb)>();
        foreach (var (k, list) in borderH)
        {
            if (list.Count < 2) continue;
            int a = (int)(k >> 32), b = (int)(k & 0xFFFFFFFF);
            float col = float.MaxValue; int colCell = -1;
            foreach (var (h, cell) in list) if (h < col || (h == col && cell < colCell)) { col = h; colCell = cell; }
            double climb = col - Math.Max(floor[a], floor[b]);
            bool Highland(int p) => map.Provinces[p].Terrain is "hills" or "mountains" || meanElev[p] >= 1000;
            if (climb >= o.RangeMinClimb && col >= o.RangeMinCol && Highland(a) && Highland(b)) crossings.Add((k, col, colCell, climb));
        }
        crossings.Sort((x, y) => x.Key.CompareTo(y.Key));
        double spacing = o.PassSpacingKm / cellKm;
        int passes = 0;
        foreach (var cr in crossings)
        {
            var b = B(cr.Key);
            b.Climb = (int)Math.Round(cr.Climb);
            b.Col = (int)Math.Round(cr.Col);
            int x0 = cr.Cell % gw, y0 = cr.Cell / gw;
            bool lowest = true;
            foreach (var other in crossings)
            {
                if (other.Key == cr.Key) continue;
                double dx = other.Cell % gw - x0, dy = other.Cell / gw - y0;
                if (dx * dx + dy * dy > spacing * spacing) continue;
                if (other.Col < cr.Col || (other.Col == cr.Col && other.Key < cr.Key)) { lowest = false; break; }
            }
            if (!lowest) continue;
            b.Pass = true;
            b.At = new[] { (int)((x0 + 0.5) * sx), (int)((y0 + 0.5) * sy) };
            passes++;
        }
        file.Borders = borders.Values.OrderBy(b => b.A).ThenBy(b => b.B).ToList();

        // ------------------------------------------------------------ coast and harbours
        Step("Harbours");
        var hq = new double[nProv];
        var hCell = new int[nProv];
        var hLand = new int[nProv];
        Array.Fill(hCell, -1);
        var mouthNear = new byte[G];
        for (int c = 0; c < G; c++)
        {
            if (cls[c] < 2) continue;
            int r = receiver[c];
            if (r < 0 || land[r]) continue;
            int rx = r % gw, ry = r / gw;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    int nx = rx + dx, ny = ry + dy;
                    if (nx < 0 || ny < 0 || nx >= gw || ny >= gh) continue;
                    int n = ny * gw + nx;
                    mouthNear[n] = Math.Max(mouthNear[n], cls[c]);
                }
        }
        const int Rays = 24;
        int rayLen = Math.Max(4, (int)Math.Round(80 / cellKm));
        var lockObj = new object();
        Parallel.For(0, gh, y =>
        {
            var local = new List<(int P, double Q, int Cell, int Land)>();
            for (int x = 0; x < gw; x++)
            {
                int c = y * gw + x;
                if (land[c]) continue;
                double nxs = 0, nys = 0; int landN = 0, firstLand = -1;
                for (int d = 0; d < 8; d++)
                {
                    int nx = x + DX8[d], ny = y + DY8[d];
                    if (nx < 0 || ny < 0 || nx >= gw || ny >= gh) continue;
                    int n = ny * gw + nx;
                    if (!land[n]) continue;
                    landN++; nxs += DX8[d]; nys += DY8[d];
                    if (firstLand < 0) firstLand = n;
                }
                if (landN == 0) continue;
                double shelter = 0;
                for (int ray = 0; ray < Rays; ray++)
                {
                    double ang = 2 * Math.PI * ray / Rays, dxr = Math.Cos(ang), dyr = Math.Sin(ang);
                    for (int st = 1; st <= rayLen; st++)
                    {
                        int rx = (int)Math.Round(x + dxr * st), ry = (int)Math.Round(y + dyr * st);
                        if (rx < 0 || ry < 0 || rx >= gw || ry >= gh) break;
                        if (land[ry * gw + rx]) { shelter += 1 - (st - 1.0) / rayLen; break; }
                    }
                }
                shelter /= Rays;
                double sh = Math.Clamp((shelter - 0.5) / 0.4, 0, 1);
                double depthB = 0; int dn = 0;
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= gw || ny >= gh) continue;
                        int n = ny * gw + nx;
                        if (land[n]) continue;
                        depthB += -elev[n]; dn++;
                    }
                double depth = Math.Clamp(depthB / Math.Max(1, dn) / 150, 0, 1);
                double lat = o.LatitudeAt != null ? o.LatitudeAt((x + 0.5) * sx, (y + 0.5) * sy) : LatOfY((y + 0.5) * sy);
                double u = Tab(TabWindE, Math.Abs(lat)), veq = Tab(TabWindEq, Math.Abs(lat));
                double vy = lat >= 0 ? veq : -veq;
                double nl = Math.Sqrt(nxs * nxs + nys * nys);
                // Onshore wind: blowing from this water cell towards the land.
                double exposure = nl > 1e-6 ? Math.Max(0, (u * nxs + vy * nys) / nl) : 0;
                double mouthBonus = mouthNear[c] == 3 ? 0.35 : mouthNear[c] == 2 ? 0.25 : 0;
                for (int d = 0; d < 8; d++)
                {
                    int nx = x + DX8[d], ny = y + DY8[d];
                    if (nx < 0 || ny < 0 || nx >= gw || ny >= gh) continue;
                    int n = ny * gw + nx;
                    if (!land[n]) continue;
                    int p = prov[n];
                    if (!map.Provinces[p].Coastal || !map.AreNeighbors(p, prov[c])) continue;
                    double marsh = map.Provinces[p].Terrain == "marsh" ? 0.08 : 0;
                    double qv = Math.Clamp(0.1 + 0.55 * sh + mouthBonus + 0.08 * depth - 0.15 * exposure * (1 - sh) - marsh, 0, 1);
                    local.Add((p, qv, c, n));
                }
            }
            lock (lockObj)
                foreach (var (p, qv, cell, ln) in local)
                    if (qv > hq[p] || (qv == hq[p] && (hCell[p] < 0 || cell < hCell[p]))) { hq[p] = qv; hCell[p] = cell; hLand[p] = ln; }
        });
        int good = 0, fair = 0, coastalCount = 0;
        for (int p = 0; p < nProv; p++)
        {
            var pd = map.Provinces[p];
            if (pd.Sea) continue;
            var seas = pd.Neighbors.Where(n => map.Provinces[n].Sea).ToArray();
            if (seas.Length > 0) geo[p].Seas = seas;
            if (!pd.Coastal) continue;
            coastalCount++;
            if (hCell[p] < 0) continue;
            var g = geo[p];
            g.Harbour = Math.Round(Math.Max(0.01, hq[p]), 2);
            g.HarbourSea = prov[hCell[p]];
            g.HarbourAt = new[] { (int)((hCell[p] % gw + 0.5) * sx), (int)((hCell[p] / gw + 0.5) * sy) };
            if (g.Harbour >= 0.65) good++;
            else if (g.Harbour >= 0.4) fair++;
        }

        // ------------------------------------------------------------ town sites
        Step("Town sites");
        var passEnds = new HashSet<int>();
        var crossingProv = new HashSet<int>();
        foreach (var b in file.Borders)
        {
            if (b.Pass) { passEnds.Add(b.A); passEnds.Add(b.B); }
            if (b.Crossing) { crossingProv.Add(b.A); crossingProv.Add(b.B); }
        }
        int[] CellPx(int c) => new[] { (int)((c % gw + 0.5) * sx), (int)((c / gw + 0.5) * sy) };
        for (int p = 0; p < nProv; p++)
        {
            var pd = map.Provinces[p];
            if (pd.Sea) continue;
            var g = geo[p];
            var why = new List<string>();
            double keep = 1, best = 0;   // factors combine as 1 - Π(1 - v): each adds, none can push past 1
            int[]? at = null;
            void Factor(string id, double v, int cell)
            {
                if (v <= 0) return;
                keep *= 1 - v;
                why.Add(id);
                if (v > best && cell >= 0) { best = v; at = CellPx(cell); }
            }
            if (g.Mouth && mouthCell[p] >= 0) Factor("mouth", 0.35 + 0.1 * (cls[mouthCell[p]] - 2), mouthCell[p]);
            if (g.Harbour >= 0.4) Factor("harbour", 0.5 * g.Harbour, hLand[p]);
            if (g.Confluence) Factor("confluence", 0.3, confCell[p]);
            if (g.River >= 2) Factor("river", g.River == 3 ? 0.25 : 0.15, mainCell[p]);
            if (crossingProv.Contains(p)) Factor("crossing", 0.08, mainCell[p]);
            if (passEnds.Contains(p)) Factor("pass", 0.12, -1);
            // Fertile lowland: a long growing season, enough rain but not a swamp, low and flat.
            double season = Math.Clamp((g.Season - 120) / 150.0, 0, 1);
            double wet = Math.Clamp((g.Rain - 250) / 400.0, 0, 1) * (g.Rain > 2200 ? 0.7 : 1);
            double flat = Math.Clamp(1 - g.Rough / 40, 0, 1) * Math.Clamp(1 - g.Elev / 1500.0, 0, 1);
            double fert = season * wet * flat * (pd.Terrain is "marsh" or "desert" or "tundra" ? 0.5 : 1);
            if (fert > 0.45) Factor("fertile", 0.3 * fert, -1);
            g.Town = Math.Round(Math.Clamp(1 - keep, 0, 1), 2);
            if (g.Town > 0)
            {
                g.TownAt = at ?? new[] { pd.CenterX, pd.CenterY };
                g.TownWhy = why.ToArray();
            }
        }

        // ------------------------------------------------------------ output
        Step("Writing");
        for (int p = 0; p < nProv; p++) file.Provinces[p.ToString(System.Globalization.CultureInfo.InvariantCulture)] = geo[p];
        result.Json = Serialize(file, nProv);

        // Summary.
        var sb = new StringBuilder();
        int landProv = map.Provinces.Count(pd => !pd.Sea);
        var navMouths = file.Rivers.Count(r => r.Mouth != null && r.Class >= 2);
        var greatMouths = file.Rivers.Count(r => r.Mouth != null && r.Class >= 3);
        double lenKm = 0;
        foreach (var r in file.Rivers)
            for (int i = 2; i + 1 < r.Points.Length; i += 2)
                lenKm += Math.Sqrt(Math.Pow(r.Points[i] - r.Points[i - 2], 2) + Math.Pow(r.Points[i + 1] - r.Points[i - 1], 2)) * o.KmPerPixel;
        sb.AppendLine($"Rivers: {file.Rivers.Count} lines, {lenKm:F0} km; {navMouths} navigable rivers reach the sea ({greatMouths} great rivers)");
        sb.AppendLine($"  provinces on a river: minor {geo.Count(g => g.River == 1)}, navigable {geo.Count(g => g.River == 2)}, great {geo.Count(g => g.River == 3)}; " +
                      $"river mouths {geo.Count(g => g.Mouth)}, confluences {geo.Count(g => g.Confluence)}; " +
                      $"borders on a navigable river {file.Borders.Count(b => b.River >= 2)}, of which crossings {file.Borders.Count(b => b.Crossing)}");
        int lakeCells = 0;
        for (int c = 0; c < G; c++) if (land[c] && filled[c] - surf[c] > 1) lakeCells++;
        if (deadEnds > 0) sb.AppendLine($"  {deadEnds} river links cut (chains that could not reach the sea)");
        sb.AppendLine($"Relief: {crossings.Count} range crossings, {passes} passes; filled basins {100.0 * lakeCells / Math.Max(1, land.Count(v => v)):F1}% of land");
        sb.AppendLine($"Coast: {coastalCount} coastal provinces; harbours good (>=0.65) {good}, fair (0.4-0.65) {fair}, poor {coastalCount - good - fair}");
        sb.Append("Climate (share of land provinces):");
        foreach (var id in Climates.Ids)
        {
            if (id == "sea") continue;
            int n = 0;
            for (int p = 0; p < nProv; p++) if (!map.Provinces[p].Sea && geo[p].Climate == id) n++;
            sb.Append($" {id} {100.0 * n / Math.Max(1, landProv):F0}%");
        }
        sb.AppendLine();
        var landGeo = Enumerable.Range(0, nProv).Where(p => !map.Provinces[p].Sea).Select(p => geo[p]).ToList();
        sb.AppendLine($"  rain median {Median(landGeo.Select(g => g.Rain))} mm, temp median {Median(landGeo.Select(g => g.Temp)):F1} °C, growing season median {Median(landGeo.Select(g => (double)g.Season))} days");
        sb.Append($"Town sites: {geo.Count(g => g.Town >= 0.5)} provinces score 0.5 or more");
        result.Summary = sb.ToString();
        Step("Done");
        return result;
    }

    /// <summary>
    /// Moisture of the air over each sea cell (1 = ordinary). In the subtropics the eastern side of an ocean is cool
    /// (the Canaries, Benguela and Humboldt currents: dry air, coastal deserts, Mediterranean summers as the belt moves
    /// poleward) and the western side warm (the Gulf Stream and Kuroshio: humid east coasts).
    /// </summary>
    static double[] SeaMoisture(int cw, int ch, bool[] seaC, double[] rowLat, double shift, double stepKm)
    {
        var v = new double[cw * ch];
        int reach = Math.Max(1, (int)(800 / stepKm));
        for (int cy = 0; cy < ch; cy++)
        {
            double a = Math.Abs(Math.Abs(rowLat[cy]) + shift);
            double cold = a < 10 || a > 42 ? 0 : a < 18 ? (a - 10) / 8 : a <= 32 ? 1 : (42 - a) / 10;
            double warm = a < 12 || a > 42 ? 0 : a < 20 ? (a - 12) / 8 : a <= 34 ? 1 : (42 - a) / 8;
            for (int cx = 0; cx < cw; cx++)
            {
                int k = cy * cw + cx;
                v[k] = 1;
                if (!seaC[k]) continue;
                int east = -1, west = -1;
                for (int i = 1; i <= reach && (east < 0 || west < 0); i++)
                {
                    if (east < 0 && cx + i < cw && !seaC[k + i]) east = i;
                    if (west < 0 && cx - i >= 0 && !seaC[k - i]) west = i;
                }
                if (east > 0 && (west < 0 || east <= west)) v[k] = 1 - 0.7 * cold * (1 - (east - 1.0) / reach);
                else if (west > 0) v[k] = 1 + 0.45 * warm * (1 - (west - 1.0) / reach);
            }
        }
        return v;
    }

    static ulong Hash64(ulong z)
    {
        z += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    static double Median(IEnumerable<double> v)
    {
        var a = v.OrderBy(x => x).ToArray();
        return a.Length == 0 ? 0 : a[a.Length / 2];
    }

    static double R1(double v) => Math.Round(v, 1);

    /// <summary>Clears the links of chains that do not reach the sea (a river stepping between provinces that touch only at a corner).</summary>
    static int CutDeadEnds(ProvinceGeo[] geo, MapData map)
    {
        int n = geo.Length, cut = 0;
        var reaches = new sbyte[n]; // 0 unknown, 1 yes, -1 no
        for (int p = 0; p < n; p++)
        {
            var path = new List<int>();
            int cur = p;
            sbyte result = 0;
            while (result == 0)
            {
                if (map.Provinces[cur].Sea) { result = 1; break; }
                if (reaches[cur] != 0) { result = reaches[cur]; break; }
                path.Add(cur);
                if (geo[cur].RiverDown is int d && path.Count <= n) cur = d;
                else result = -1;
            }
            foreach (int q in path)
            {
                reaches[q] = result;
                if (result < 0 && geo[q].RiverDown != null) { geo[q].RiverDown = null; cut++; }
            }
        }
        return cut;
    }

    /// <summary>River links must form chains to the sea; drop the weakest link of any loop (possible only on dead-flat ties).</summary>
    static void BreakRiverLoops(ProvinceGeo[] geo, MapData map)
    {
        int n = geo.Length;
        var state = new byte[n];
        for (int p = 0; p < n; p++)
        {
            var path = new List<int>();
            int cur = p;
            while (cur >= 0 && state[cur] == 0)
            {
                state[cur] = 1;
                path.Add(cur);
                cur = geo[cur].RiverDown is int d && !map.Provinces[d].Sea ? d : -1;
            }
            if (cur >= 0 && state[cur] == 1)
            {
                int start = path.IndexOf(cur);
                int weakest = path.Skip(start).OrderBy(q => geo[q].RiverFlow).ThenBy(q => q).First();
                geo[weakest].RiverDown = null;
            }
            foreach (int q in path) state[q] = 2;
        }
    }

    /// <summary>
    /// Carries a tracer (1 over the sea) inland along the prevailing wind of each row, decaying over decayKm and
    /// capped by how much water vapour air can hold at the cell's height (exp(-z / scaleM)): what the cap removes
    /// falls as orographic rain (returned in removed), so the far side of a range stays dry (rain shadow).
    /// Upwind lookups step one whole cell along the dominant axis; Gauss-Seidel sweeps in alternating orders converge.
    /// </summary>
    static double[] Advect(int cw, int ch, bool[] seaC, double[]? seaValue, float[] zC, double[] dirX, double[] dirY, double stepKm, double decayKm, double scaleM,
                           out double[] removed, out double[] stepLen)
    {
        int C = cw * ch;
        var q = new double[C];
        removed = new double[C];
        stepLen = new double[C];
        for (int k = 0; k < C; k++) q[k] = seaC[k] ? seaValue?[k] ?? 1 : 0;
        for (int pass = 0; pass < 6; pass++)
        {
            bool down = pass % 2 == 0;
            for (int yi = 0; yi < ch; yi++)
            {
                int y = down ? yi : ch - 1 - yi;
                double dx = dirX[y], dy = dirY[y];
                double ax = Math.Abs(dx), ay = Math.Abs(dy);
                double m = Math.Max(ax, ay);
                if (m < 1e-9) { dx = 1; dy = 0; m = 1; ax = 1; ay = 0; }
                double ux = dx / m, uy = dy / m;          // one whole cell along the dominant axis
                double len = Math.Sqrt(ux * ux + uy * uy);
                double decay = Math.Exp(-len * stepKm / decayKm);
                bool east = (pass / 2) % 2 == 0 ? dx >= 0 : dx < 0;
                for (int xi = 0; xi < cw; xi++)
                {
                    int x = east ? xi : cw - 1 - xi;
                    int k = y * cw + x;
                    if (seaC[k]) continue;
                    double upv = SampleD(q, cw, ch, x - ux, y - uy, 1.0);
                    double qn = upv * decay;
                    double sat = 1.45 * Math.Exp(-Math.Max(0, zC[k]) / scaleM);
                    double rem = 0;
                    if (qn > sat) { rem = qn - sat; qn = sat; }
                    q[k] = qn;
                    removed[k] = rem;
                    stepLen[k] = len;
                }
            }
        }
        return q;
    }

    static double SampleD(double[] f, int w, int h, double x, double y, double outside)
    {
        if (x < 0 || y < 0 || x > w - 1 || y > h - 1) return outside;
        int x0 = (int)x, y0 = (int)y;
        int x1 = Math.Min(w - 1, x0 + 1), y1 = Math.Min(h - 1, y0 + 1);
        double tx = x - x0, ty = y - y0;
        return (f[y0 * w + x0] * (1 - tx) + f[y0 * w + x1] * tx) * (1 - ty) + (f[y1 * w + x0] * (1 - tx) + f[y1 * w + x1] * tx) * ty;
    }

    /// <summary>Bilinear sample of a coarse field at fractional cell coordinates (clamped to the edges; round east to
    /// west where the map wraps).</summary>
    static double Sample(float[] f, int w, int h, double x, double y, bool wrap = false)
    {
        if (wrap)
        {
            y = Math.Clamp(y, 0, h - 1);
            x = (x % w + w) % w;
            int wx0 = Math.Min(w - 1, (int)x), wx1 = (wx0 + 1) % w, wy0 = (int)y, wy1 = Math.Min(h - 1, wy0 + 1);
            double ux = x - wx0, uy = y - wy0;
            return (f[wy0 * w + wx0] * (1 - ux) + f[wy0 * w + wx1] * ux) * (1 - uy) + (f[wy1 * w + wx0] * (1 - ux) + f[wy1 * w + wx1] * ux) * uy;
        }
        x = Math.Clamp(x, 0, w - 1); y = Math.Clamp(y, 0, h - 1);
        int x0 = (int)x, y0 = (int)y;
        int x1 = Math.Min(w - 1, x0 + 1), y1 = Math.Min(h - 1, y0 + 1);
        double tx = x - x0, ty = y - y0;
        return (f[y0 * w + x0] * (1 - tx) + f[y0 * w + x1] * tx) * (1 - ty) + (f[y1 * w + x0] * (1 - tx) + f[y1 * w + x1] * tx) * ty;
    }

    /// <summary>Separable Gaussian blur with clamped edges (east and west wrapping where the map does).</summary>
    static float[] Blur(float[] src, int w, int h, double sigma, bool wrap = false)
    {
        int r = Math.Max(1, (int)Math.Ceiling(sigma * 2.5));
        var k = new float[2 * r + 1];
        double sum = 0;
        for (int i = -r; i <= r; i++) { k[i + r] = (float)Math.Exp(-i * i / (2 * sigma * sigma)); sum += k[i + r]; }
        for (int i = 0; i < k.Length; i++) k[i] /= (float)sum;
        var tmp = new float[w * h];
        var dst = new float[w * h];
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                float a = 0;
                for (int i = -r; i <= r; i++) a += k[i + r] * src[y * w + (wrap ? ((x + i) % w + w) % w : Math.Clamp(x + i, 0, w - 1))];
                tmp[y * w + x] = a;
            }
        });
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                float a = 0;
                for (int i = -r; i <= r; i++) a += k[i + r] * tmp[Math.Clamp(y + i, 0, h - 1) * w + x];
                dst[y * w + x] = a;
            }
        });
        return dst;
    }

    /// <summary>Approximate distance (km) to the nearest sea cell (chamfer 3-4); round east to west where the map
    /// wraps (the passes run again with the seam's neighbours until nothing changes).</summary>
    static double[] Chamfer(bool[] sea, int w, int h, double cellKm, bool wrap = false)
    {
        var d = new double[w * h];
        for (int i = 0; i < d.Length; i++) d[i] = sea[i] ? 0 : 1e9;
        double a = cellKm, b = cellKm * Math.Sqrt(2);
        if (wrap)
        {
            bool changed = true;
            for (int round = 0; changed && round < 8; round++)
            {
                changed = false;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x, xw = (x + w - 1) % w, xe = (x + 1) % w; double v = d[i];
                        v = Math.Min(v, d[y * w + xw] + a);
                        if (y > 0) { v = Math.Min(v, d[i - w] + a); v = Math.Min(v, d[(y - 1) * w + xw] + b); v = Math.Min(v, d[(y - 1) * w + xe] + b); }
                        if (v < d[i]) { d[i] = v; changed = true; }
                    }
                for (int y = h - 1; y >= 0; y--)
                    for (int x = w - 1; x >= 0; x--)
                    {
                        int i = y * w + x, xw = (x + w - 1) % w, xe = (x + 1) % w; double v = d[i];
                        v = Math.Min(v, d[y * w + xe] + a);
                        if (y < h - 1) { v = Math.Min(v, d[i + w] + a); v = Math.Min(v, d[(y + 1) * w + xe] + b); v = Math.Min(v, d[(y + 1) * w + xw] + b); }
                        if (v < d[i]) { d[i] = v; changed = true; }
                    }
            }
            return d;
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x; double v = d[i];
                if (x > 0) v = Math.Min(v, d[i - 1] + a);
                if (y > 0) v = Math.Min(v, d[i - w] + a);
                if (x > 0 && y > 0) v = Math.Min(v, d[i - w - 1] + b);
                if (x < w - 1 && y > 0) v = Math.Min(v, d[i - w + 1] + b);
                d[i] = v;
            }
        for (int y = h - 1; y >= 0; y--)
            for (int x = w - 1; x >= 0; x--)
            {
                int i = y * w + x; double v = d[i];
                if (x < w - 1) v = Math.Min(v, d[i + 1] + a);
                if (y < h - 1) v = Math.Min(v, d[i + w] + a);
                if (x < w - 1 && y < h - 1) v = Math.Min(v, d[i + w + 1] + b);
                if (x > 0 && y < h - 1) v = Math.Min(v, d[i + w - 1] + b);
                d[i] = v;
            }
        return d;
    }

    /// <summary>One round of Chaikin corner cutting; keeps both end points.</summary>
    static List<(double X, double Y)> Chaikin(List<(double X, double Y)> p)
    {
        if (p.Count < 3) return p;
        var o = new List<(double, double)>(p.Count * 2) { p[0] };
        for (int i = 0; i + 1 < p.Count; i++)
        {
            var (ax, ay) = p[i];
            var (bx, by) = p[i + 1];
            if (i > 0) o.Add((0.75 * ax + 0.25 * bx, 0.75 * ay + 0.25 * by));
            if (i + 2 < p.Count) o.Add((0.25 * ax + 0.75 * bx, 0.25 * ay + 0.75 * by));
        }
        o.Add(p[^1]);
        return o;
    }

    /// <summary>Douglas-Peucker simplification with the given tolerance in map pixels.</summary>
    static List<(double X, double Y)> Simplify(List<(double X, double Y)> p, double tol)
    {
        if (p.Count < 3) return p;
        var keep = new bool[p.Count];
        keep[0] = keep[^1] = true;
        var stack = new Stack<(int, int)>();
        stack.Push((0, p.Count - 1));
        while (stack.Count > 0)
        {
            var (a, b) = stack.Pop();
            double best = -1; int bi = -1;
            var (ax, ay) = p[a];
            var (bx, by) = p[b];
            double dx = bx - ax, dy = by - ay, l2 = dx * dx + dy * dy;
            for (int i = a + 1; i < b; i++)
            {
                var (px, py) = p[i];
                double t = l2 > 0 ? Math.Clamp(((px - ax) * dx + (py - ay) * dy) / l2, 0, 1) : 0;
                double ex = ax + t * dx - px, ey = ay + t * dy - py, d = ex * ex + ey * ey;
                if (d > best) { best = d; bi = i; }
            }
            if (bi >= 0 && best > tol * tol) { keep[bi] = true; stack.Push((a, bi)); stack.Push((bi, b)); }
        }
        var o = new List<(double, double)>();
        for (int i = 0; i < p.Count; i++) if (keep[i]) o.Add(p[i]);
        return o;
    }

    /// <summary>One province per line, so the file diffs well and stays readable.</summary>
    static byte[] Serialize(GeographyFile f, int nProv)
    {
        var opt = new JsonSerializerOptions(Json.DataWrite) { WriteIndented = false };
        var sb = new StringBuilder();
        sb.Append("{\n  \"version\": ").Append(f.Version).Append(",\n");
        sb.Append("  \"source\": ").Append(JsonSerializer.Serialize(f.Source, opt)).Append(",\n");
        sb.Append("  \"provinces\": {\n");
        for (int p = 0; p < nProv; p++)
        {
            string key = p.ToString(System.Globalization.CultureInfo.InvariantCulture);
            sb.Append("    \"").Append(key).Append("\": ").Append(JsonSerializer.Serialize(f.Provinces[key], opt)).Append(p + 1 < nProv ? ",\n" : "\n");
        }
        sb.Append("  },\n  \"borders\": [\n");
        for (int i = 0; i < f.Borders.Count; i++)
            sb.Append("    ").Append(JsonSerializer.Serialize(f.Borders[i], opt)).Append(i + 1 < f.Borders.Count ? ",\n" : "\n");
        sb.Append("  ],\n  \"rivers\": [\n");
        for (int i = 0; i < f.Rivers.Count; i++)
            sb.Append("    ").Append(JsonSerializer.Serialize(f.Rivers[i], opt)).Append(i + 1 < f.Rivers.Count ? ",\n" : "\n");
        sb.Append("  ]\n}\n");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    /// <summary>Binary min-heap of cells keyed by height, ties broken by cell index (deterministic).</summary>
    sealed class CellHeap
    {
        float[] key;
        int[] val;
        public int Count;

        public CellHeap(int cap) { key = new float[cap]; val = new int[cap]; }

        bool Less(int i, int j) => key[i] < key[j] || (key[i] == key[j] && val[i] < val[j]);

        public void Push(float k, int v)
        {
            if (Count == key.Length) { Array.Resize(ref key, Count * 2); Array.Resize(ref val, Count * 2); }
            int i = Count++;
            key[i] = k; val[i] = v;
            while (i > 0)
            {
                int parent = (i - 1) >> 1;
                if (!Less(i, parent)) break;
                (key[i], key[parent]) = (key[parent], key[i]);
                (val[i], val[parent]) = (val[parent], val[i]);
                i = parent;
            }
        }

        public int Pop()
        {
            int top = val[0];
            Count--;
            key[0] = key[Count]; val[0] = val[Count];
            int i = 0;
            while (true)
            {
                int l = 2 * i + 1, r = l + 1, m = i;
                if (l < Count && Less(l, m)) m = l;
                if (r < Count && Less(r, m)) m = r;
                if (m == i) break;
                (key[i], key[m]) = (key[m], key[i]);
                (val[i], val[m]) = (val[m], val[i]);
                i = m;
            }
            return top;
        }
    }
}
