namespace Sim.Stats;

/// <summary>
/// The price of grain against the medieval series (design production.md, part 2: the price of grain; research P§1.15):
/// each province read on the first day of its own harvest month, once its new harvest is in and priced (as
/// <see cref="HarvestCollector"/>), and each year in harvest_month a market's price taken as its provinces' people-weighted
/// mean (a national series is such a mean: Clark's 227 manors) and its yield as its harvest over its normal. Four rows:
/// the rise of a market's price in a poor year against its own normal years; how far a province's price follows its own
/// harvest rather than its market's; how far provinces' price levels sit apart within a market; and the year-to-year
/// persistence of a market's price, beside its yield's.
/// </summary>
public sealed class GrainCollector : StatsCollector
{
    static readonly string[] Ids = { "grain.rise_poor_year", "grain.local_yield", "grain.spread", "grain.persistence" };

    int n, harvestMonth;
    bool[] land = Array.Empty<bool>(), seen = Array.Empty<bool>();
    double[] hPrice = Array.Empty<double>(), hGot = Array.Empty<double>(), hNormal = Array.Empty<double>(), hSize = Array.Empty<double>();
    /// <summary>Per market: (year, its price, its yield, its people).</summary>
    readonly Dictionary<int, List<(int Year, double Price, double Yield, double People)>> markets = new();
    /// <summary>Per province: (year, ln its price over its market's, ln its yield over its market's, its people).</summary>
    readonly Dictionary<int, List<(int Year, double LnP, double LnY, double People)>> provinces = new();

    public override void Start(Simulation sim)
    {
        n = sim.Map.Count;
        harvestMonth = sim.D.HarvestMonth;
        land = new bool[n]; seen = new bool[n];
        hPrice = new double[n]; hGot = new double[n]; hNormal = new double[n]; hSize = new double[n];
        for (int p = 0; p < n; p++) land[p] = !sim.Map.Provinces[p].Sea;
    }

    public override void Month(Simulation sim)
    {
        int month = sim.Date.Month;
        for (int p = 0; p < n; p++)
        {
            if (!land[p] || sim.HarvestMonth(p) != month) continue;
            var ps = sim.State.Provinces[p];
            seen[p] = true;
            hPrice[p] = ps.FoodPrice; hGot[p] = ps.Harvested; hNormal[p] = ps.NormalHarvest; hSize[p] = sim.TotalPop(p);
        }
        if (month == harvestMonth && sim.State.Day > 0) Sample(sim);
    }

    void Sample(Simulation sim)
    {
        int year = sim.Date.Year;
        var by = new Dictionary<int, (double PP, double Pop, double Got, double Normal, List<int> Ps)>();
        for (int p = 0; p < n; p++)
        {
            if (!land[p] || !seen[p] || hSize[p] <= 1e-9 || hNormal[p] <= 1e-9 || hPrice[p] <= 0) continue;
            int m = sim.MarketOf(p);
            if (m < 0) continue;
            var a = by.TryGetValue(m, out var v) ? v : (0, 0, 0, 0, new List<int>());
            a.PP += hSize[p] * Math.Log(hPrice[p]); a.Pop += hSize[p]; a.Got += hGot[p]; a.Normal += hNormal[p];
            a.Ps.Add(p);
            by[m] = a;
        }
        foreach (var (m, a) in by)
        {
            if (a.Pop <= 0 || a.Normal <= 0) continue;
            double lnPm = a.PP / a.Pop, ym = a.Got / a.Normal;
            if (!markets.TryGetValue(m, out var list)) markets[m] = list = new();
            list.Add((year, Math.Exp(lnPm), ym, a.Pop));
            if (a.Ps.Count < 2 || ym <= 1e-9) continue;
            foreach (int p in a.Ps)
            {
                double yp = hGot[p] / hNormal[p];
                if (yp <= 1e-9) continue;
                if (!provinces.TryGetValue(p, out var pl)) provinces[p] = pl = new();
                pl.Add((year, Math.Log(hPrice[p]) - lnPm, Math.Log(yp / ym), hSize[p]));
            }
        }
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        if (markets.Count == 0)
        {
            foreach (var id in Ids) r.NotMeasured(id, "no market priced a harvest (markets off, or the run ended before harvest_month)");
            return;
        }
        // The poor year: a market's price where its yield was 2/3–0.8 of normal, against its mean over the ten years before
        // (at least five), in the years after one at or above that mean, when no stocks were carried in: Clark's measure
        // (his lnP = 0.05 − 1.342 lnY on such years, price over the previous ten years' average). Beside it, the same
        // regression's slope here, and the rise in all years.
        double rise = 0, riseW = 0, riseAll = 0, riseAllW = 0;
        int poorN = 0;
        double sx = 0, sy = 0, sxy = 0, sx2 = 0, sw = 0;
        var bands = new double[5]; var bandW = new double[5];
        foreach (var (_, list) in markets)
        {
            double? prevRel = null;
            for (int i = 0; i < list.Count; i++)
            {
                var x = list[i];
                double s0 = 0; int k = 0;
                for (int j = Math.Max(0, i - 10); j < i; j++) if (list[j].Year >= x.Year - 10) { s0 += list[j].Price; k++; }
                double? rel = k >= 5 && s0 > 0 ? x.Price / (s0 / k) : null;
                bool fresh = prevRel >= 1 && i > 0 && list[i - 1].Year == x.Year - 1; // nothing worth carrying into this year
                prevRel = rel;
                if (rel is not double v) continue;
                int b = x.Yield < 2.0 / 3 ? 0 : x.Yield < 0.8 ? 1 : x.Yield < 0.9 ? 2 : x.Yield <= 1.1 ? 3 : 4;
                if (b == 1) { riseAll += x.People * (v - 1); riseAllW += x.People; }
                if (!fresh) continue;
                bands[b] += x.People * v; bandW[b] += x.People;
                if (b == 1) { rise += x.People * (v - 1); riseW += x.People; poorN++; }
                if (x.Yield > 1e-6) { double lx = Math.Log(x.Yield), ly = Math.Log(v); sx += lx; sy += ly; sxy += lx * ly; sx2 += lx * lx; sw++; }
            }
        }
        double? slope = sw > 2 && sx2 * sw - sx * sx > 0 ? (sw * sxy - sx * sy) / (sw * sx2 - sx * sx) : null;
        string[] names = { "below 0.67", "0.67–0.8", "0.8–0.9", "0.9–1.1", "above 1.1" };
        string bandNote = string.Join(", ", Enumerable.Range(0, 5).Where(b => bandW[b] > 0).Select(b => $"{names[b]} ×{bands[b] / bandW[b]:F2}"));
        r.Set("grain.rise_poor_year", riseW > 0 ? rise / riseW : null,
            $"{poorN} market-years at 2/3–0.8 of normal after a year at or above the decade's mean, people-weighted, against the decade's mean; " +
            $"ln price on ln yield in such years: slope {slope:F2}, intercept {(sw > 0 && slope is double sl ? (sy - sl * sx) / sw : 0):F2} ({sw:F0} market-years; Clark −1.34, 0.05); " +
            $"in all years {(riseAllW > 0 ? riseAll / riseAllW : 0):P0}; by the market's yield: {bandNote}");

        // A province's price against its own harvest, within its market: deviations from the province's own means.
        double sxz = 0, sxx = 0;
        double lvl = 0, lvl2 = 0, lw = 0;
        foreach (var (_, pl) in provinces)
        {
            if (pl.Count < 3) continue;
            double mx = pl.Average(x => x.LnY), mz = pl.Average(x => x.LnP), w = pl.Average(x => x.People);
            foreach (var x in pl) { sxz += (x.LnY - mx) * (x.LnP - mz); sxx += (x.LnY - mx) * (x.LnY - mx); }
            lvl += w * mz; lvl2 += w * mz * mz; lw += w;
        }
        r.Set("grain.local_yield", sxx > 0 ? sxz / sxx : null, $"slope of ln(province's price over its market's) on ln(its yield over its market's), within provinces; {provinces.Count} provinces in markets of two or more");
        double mean = lw > 0 ? lvl / lw : 0;
        r.Set("grain.spread", lw > 0 ? Math.Sqrt(Math.Max(0, lvl2 / lw - mean * mean)) : null, "people-weighted standard deviation across provinces of their mean ln price over their market's (the place's price level)");

        // Persistence: lag-one autocorrelation of each market's ln price about its own mean, pooled; the yield's beside it.
        double pp = 0, p0 = 0, yy = 0, y0 = 0;
        int pairs = 0;
        foreach (var (_, list) in markets)
        {
            if (list.Count < 4) continue;
            double mp = list.Average(x => Math.Log(x.Price)), my = list.Average(x => Math.Log(Math.Max(1e-6, x.Yield)));
            for (int i = 0; i < list.Count; i++)
            {
                double dp = Math.Log(list[i].Price) - mp, dy = Math.Log(Math.Max(1e-6, list[i].Yield)) - my;
                p0 += dp * dp; y0 += dy * dy;
                if (i > 0 && list[i - 1].Year == list[i].Year - 1)
                {
                    pp += dp * (Math.Log(list[i - 1].Price) - mp);
                    yy += dy * (Math.Log(Math.Max(1e-6, list[i - 1].Yield)) - my);
                    pairs++;
                }
            }
        }
        r.Set("grain.persistence", p0 > 0 ? pp / p0 : null, $"{pairs} market-year pairs; the markets' yields' own autocorrelation {(y0 > 0 ? yy / y0 : 0):F2}");
    }
}
