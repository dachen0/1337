using System.Globalization;
using System.Text;
using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// <c>climate</c>: the climate process alone (docs/design/climate_change.md), for each seed the very climate a game on
/// that seed would have (the climate has its own random stream), stepped once a year for many years in milliseconds.
/// Prints the temperature of a latitude band by decade, its statistics against HadCET, the cold spells that arose
/// (when, how long, how deep), the eruptions, the floods, and how the patterns correlate with distance.
/// </summary>
static class ClimateReport
{
    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var inv = CultureInfo.InvariantCulture;
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 400;
        var seeds = (opts.TryGetValue("seeds", out var ss) ? ss : "1,2,3").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(ulong.Parse).ToArray();
        double latLo = opts.TryGetValue("lat-min", out var a) ? double.Parse(a, inv) : 40;
        double latHi = opts.TryGetValue("lat-max", out var b) ? double.Parse(b, inv) : 60;
        bool verbose = opts.ContainsKey("verbose");
        var data = load();
        var d = data.Defines;
        if (!d.ClimateEnabled) { Console.WriteLine("climate_enabled is off."); return 1; }
        var allStats = new List<string>();
        foreach (var seed in seeds)
        {
            var sim = Simulation.NewGame(data, seed);
            var g = sim.Climate.Grid!;
            var st = ClimateModel.Copy(sim.State.Climate!);
            int start = sim.Date.Year; // the first step comes in this year's harvest month
            var band = Enumerable.Range(0, g.Count).Where(n => g.NodeLand[n] && g.NodeLat[n] >= latLo && g.NodeLat[n] <= latHi).ToArray();
            var series = new double[years];
            var winters = new double[years];
            var nodeSeries = band.Select(_ => new double[years]).ToArray();
            var nodeWinters = band.Select(_ => new double[years]).ToArray();
            var eruptions = new List<(int Year, double Size, int Hem, double Cool)>();
            var sources = sim.Climate.FloodSources;
            long floodYears = 0, floodFails = 0, veilYears = 0, veilFails = 0;
            var corr = new CorrBins();
            int lastVeil = -100;
            for (int k = 0; k < years; k++)
            {
                ClimateModel.Step(st, g, d);
                int year = start + k;
                foreach (var e in st.Eruptions)
                    if (e.Year == st.Years) { eruptions.Add((year, e.Size, e.Hemisphere, ClimateModel.Cooling(e.Size, d))); if (e.Size >= 8) lastVeil = k; }
                double s = 0, w = 0;
                for (int i = 0; i < band.Length; i++)
                {
                    double ns = ClimateModel.NodeSummer(st, g, band[i], d), nw = ClimateModel.NodeWinter(st, g, band[i], d);
                    nodeSeries[i][k] = ns; nodeWinters[i][k] = nw;
                    s += ns; w += nw;
                }
                series[k] = band.Length > 0 ? s / band.Length : 0;
                winters[k] = band.Length > 0 ? w / band.Length : 0;
                // Floods: the moisture at each source as the game computes it (sim's interpolation needs its state).
                sim.State.Climate = st;
                foreach (int src in sources)
                {
                    bool fail = sim.Climate.Wetness(src) <= d.ClimateFloodFail;
                    floodYears++; if (fail) floodFails++;
                    if (k - lastVeil <= 1) { veilYears++; if (fail) veilFails++; }
                }
                if (k % 5 == 0) corr.Add(g, st.Wet, st.Summer);
            }
            var stats = Stats(series);
            var nodeStats = nodeSeries.Select(Stats).ToList();
            double M(Func<Summary, double> f) => nodeStats.Average(f);
            var sb = new StringBuilder();
            sb.AppendLine($"== Seed {seed}: {years} years from {start}; the {band.Length} land nodes at {latLo:F0}–{latHi:F0}° (summer anomaly, °C) ==");
            sb.AppendLine($"one place (mean over the nodes): annual SD {M(x => x.Sd):F2} (HadCET 0.64, summers 0.80), lag-1 {M(x => x.Lag1):F2} (0.22; summers 0.10), " +
                          $"SD of decade means {M(x => x.Dec):F2} (0.32; 0.28–0.43), of 30-year means {M(x => x.Thirty):F2} (0.18; 0.17–0.26), " +
                          $"coldest decade {M(x => x.Coldest):F2} (−0.6 to −1.0), trend {M(x => x.Trend):+0.00;-0.00} °C/century; winter SD {nodeWinters.Average(x => Stats(x).Sd):F2} (CET 1.36)");
            sb.AppendLine($"the band's mean: annual SD {stats.Sd:F2}, SD of decade means {stats.Dec:F2}, coldest decade {stats.Coldest:F2} in the {start + stats.ColdestYear}s, trend {stats.Trend:+0.00;-0.00} °C/century");
            sb.Append("band mean by decade: ");
            for (int k = 0; k + 10 <= years; k += 10) sb.Append(series.Skip(k).Take(10).Average().ToString("+0.00;-0.00", inv)).Append(k % 100 == 90 ? "\n         " : " ");
            sb.AppendLine();
            sb.AppendLine($"cold spells of the band (10-year mean ≤ −0.25 °C): {Spells(series, -0.25, start)}");
            // Three regions at the band's middle latitude: west, centre and east.
            double mid = (latLo + latHi) / 2;
            var row = Enumerable.Range(0, band.Length).Where(i => Math.Abs(g.NodeLat[band[i]] - mid) <= g.StepLat / 2 + 1e-9).OrderBy(i => g.NodeKm[band[i]]).ToList();
            foreach (var (label, at) in new[] { ("west", 0.15), ("centre", 0.5), ("east", 0.85) })
            {
                if (row.Count == 0) break;
                int i = row[Math.Clamp((int)(at * row.Count), 0, row.Count - 1)];
                sb.AppendLine($"cold spells in the {label} (node at {g.NodeKm[band[i]]:F0} km, {g.NodeLat[band[i]]:F0}°; 10-year mean ≤ −0.4 °C): {Spells(nodeSeries[i], -0.4, start)}");
            }
            var big = eruptions.Where(e => e.Cool >= d.ClimateVeilNotable).ToList();
            sb.AppendLine($"eruptions: {eruptions.Count} of ≥ {d.ClimateEruptionMinTg} Tg ({eruptions.Count * 100.0 / years:F1} a century), {big.Count} cooling 50° by ≥ {d.ClimateVeilNotable:F1} °C " +
                          $"({big.Count * 100.0 / years:F1} a century): " + string.Join(", ", big.Select(e => $"{e.Year} {e.Size:F0} Tg (−{e.Cool:F1} °C{(e.Hem == 0 ? "" : e.Hem > 0 ? ", north" : ", south")})")));
            if (sources.Count > 0)
                sb.AppendLine($"floods: {sources.Count} sources; failed in {(double)floodFails / floodYears:P1} of years; in a veil year or the year after {(veilYears > 0 ? (double)veilFails / veilYears : double.NaN):P1}");
            if (verbose)
            {
                sb.AppendLine("year by year: ");
                for (int k = 0; k < years; k++) sb.Append(series[k].ToString("+0.0;-0.0", inv)).Append(k % 25 == 24 ? "\n" : " ");
                sb.AppendLine();
            }
            sb.AppendLine("moisture correlation by distance east-west (same latitude ±3°): " + corr.Report(true));
            sb.AppendLine("moisture correlation by latitude apart (within 800 km east-west): " + corr.Report(false));
            Console.Write(sb.ToString());
            allStats.Add($"{seed}: SD {stats.Sd:F2}, decade SD {stats.Dec:F2}, coldest decade {stats.Coldest:F2}, trend {stats.Trend:F2}");
        }
        Console.WriteLine("Summary: " + string.Join(" | ", allStats));
        // How much of each province's yield swing the climate carries (long-run, from the defines), by latitude band.
        {
            var sim = Simulation.NewGame(data, seeds[0]);
            var lines = new List<string>();
            foreach (var (lo, hi) in new[] { (0.0, 20.0), (20.0, 35.0), (35.0, 45.0), (45.0, 55.0), (55.0, 70.0) })
            {
                var ps = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && Math.Abs(sim.Latitude(p)) >= lo && Math.Abs(sim.Latitude(p)) < hi).ToList();
                if (ps.Count == 0) continue;
                var share = ps.Select(p => sim.Climate.YieldVariance(p) / Math.Pow(Math.Max(0.02, sim.YieldVariability(p)), 2)).ToList();
                var sens = ps.Select(sim.Climate.SensitivityOf).ToList();
                lines.Add($"{lo:F0}–{hi:F0}°: {ps.Count} provinces, climate share of yield variance mean {share.Average():P0} (capped at {1 - d.ClimateWeatherMinShare:P0}: {share.Count(x => x > 1 - d.ClimateWeatherMinShare):N0}), " +
                          $"per °C {sens.Average(x => x.PerDegree) * 100:F1}%, per SD of rain {sens.Average(x => x.PerWet) * 100:+0.0;-0.0}%, floods {sens.Count(x => x.Flood)}");
            }
            Console.WriteLine("Yield sensitivity by latitude:\n  " + string.Join("\n  ", lines));
        }
        return 0;
    }

    /// <summary>Stretches where the 10-year running mean is at or below the threshold: when, how long, how deep.</summary>
    static string Spells(double[] x, double threshold, int start)
    {
        var spells = new List<string>();
        int n = x.Length;
        double Mean(int k) { double s = 0; for (int i = k; i < k + 10; i++) s += x[i]; return s / 10; }
        for (int k = 0; k + 10 <= n;)
        {
            double m = Mean(k);
            if (m > threshold) { k++; continue; }
            int s0 = k;
            double depth = m;
            while (k + 10 <= n && Mean(k) <= threshold) { depth = Math.Min(depth, Mean(k)); k++; }
            int last = k - 1 + 9;
            spells.Add($"{start + s0}–{start + last} ({last - s0 + 1} years, decade mean down to {depth:F2})");
        }
        return spells.Count == 0 ? "none" : string.Join("; ", spells);
    }

    sealed record Summary(double Sd, double Lag1, double Dec, double Thirty, double Coldest, int ColdestYear, double Trend);

    static Summary Stats(double[] x)
    {
        int n = x.Length;
        double m = x.Average();
        double sd = Math.Sqrt(x.Sum(v => (v - m) * (v - m)) / Math.Max(1, n - 1));
        double c1 = 0;
        for (int i = 1; i < n; i++) c1 += (x[i] - m) * (x[i - 1] - m);
        double lag1 = sd > 0 ? c1 / (n - 1) / (sd * sd) : 0;
        double Block(int len) { var b = new List<double>(); for (int i = 0; i + len <= n; i += len) b.Add(x.Skip(i).Take(len).Average()); double bm = b.Average(); return Math.Sqrt(b.Sum(v => (v - bm) * (v - bm)) / Math.Max(1, b.Count - 1)); }
        double coldest = double.MaxValue; int at = 0;
        for (int i = 0; i + 10 <= n; i += 10) { double v = x.Skip(i).Take(10).Average() - m; if (v < coldest) { coldest = v; at = i; } }
        double tm = (n - 1) / 2.0, num = 0, den = 0;
        for (int i = 0; i < n; i++) { num += (i - tm) * (x[i] - m); den += (i - tm) * (i - tm); }
        return new Summary(sd, lag1, Block(10), Block(30), coldest, at, den > 0 ? num / den * 100 : 0);
    }

    /// <summary>Correlation of node fields by distance, for the record of the patterns' scale.</summary>
    sealed class CorrBins
    {
        readonly double[] ewKm = { 1000, 2000, 3000, 4500 };
        readonly double[] nsLat = { 7, 14, 21, 28 };
        readonly double[] sxy = new double[8], sxx = new double[8], syy = new double[8];

        public void Add(ClimateGrid g, double[] f, double[] t)
        {
            for (int a = 0; a < g.Count; a++)
            {
                if (!g.NodeLand[a]) continue;
                for (int b = a + 1; b < g.Count; b++)
                {
                    if (!g.NodeLand[b]) continue;
                    double dx = Math.Abs(g.NodeKm[a] - g.NodeKm[b]), dl = Math.Abs(g.NodeLat[a] - g.NodeLat[b]);
                    int bin = -1;
                    if (dl <= 3) { for (int i = 0; i < 4; i++) if (Math.Abs(dx - ewKm[i]) <= 300) bin = i; }
                    else if (dx <= 800) { for (int i = 0; i < 4; i++) if (Math.Abs(dl - nsLat[i]) <= 2) bin = 4 + i; }
                    if (bin < 0) continue;
                    sxy[bin] += f[a] * f[b]; sxx[bin] += f[a] * f[a]; syy[bin] += f[b] * f[b];
                }
            }
        }

        public string Report(bool ew)
        {
            var parts = new List<string>();
            for (int i = 0; i < 4; i++)
            {
                int k = ew ? i : 4 + i;
                double r = sxx[k] > 0 && syy[k] > 0 ? sxy[k] / Math.Sqrt(sxx[k] * syy[k]) : double.NaN;
                parts.Add(ew ? $"{ewKm[i]:F0} km {r:+0.00;-0.00}" : $"{nsLat[i]:F0}° {r:+0.00;-0.00}");
            }
            return string.Join(", ", parts);
        }
    }
}
