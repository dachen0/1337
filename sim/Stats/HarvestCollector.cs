namespace Sim.Stats;

/// <summary>
/// Harvests, food prices and famine (docs/design/harvests.md, docs/research/harvests.md), the same measures as the
/// CLI's <c>run --harvest</c>: each province is read on the first day of its own harvest month (by climate, or
/// harvest_month for all), when its new harvest is in and priced, and the food year is tallied once in harvest_month
/// from those readings. Yield variability of a province, a region (cells of about 950 km, roughly England's size) and the
/// world; harvests a third or more below normal; the food price by the province's and the region's yield; famine
/// (hunger at the famine threshold) before the great pandemic and after its first wave; and the deaths of a famine
/// year, from the province's famine deaths counted over the food year that followed.
/// </summary>
public sealed class HarvestCollector : StatsCollector
{
    const int CellPx = 600;
    static readonly string[] Bands = { "below_0.67", "0.67_0.8", "0.8_0.9", "0.9_1.1", "above_1.1" };

    readonly PandemicClock clock = new();
    int harvestMonth, n, cells, cols, startDay;
    double famineThreshold, famineDeathsStart;
    bool[] land = Array.Empty<bool>();
    int[] cellOf = Array.Empty<int>();
    double[] provSum = Array.Empty<double>(), provSq = Array.Empty<double>();
    int[] provN = Array.Empty<int>();
    double[] cellSum = Array.Empty<double>(), cellSq = Array.Empty<double>();
    int[] cellN = Array.Empty<int>();
    double[] cellGot = Array.Empty<double>(), cellNormal = Array.Empty<double>(), cellPrice = Array.Empty<double>(), cellPop = Array.Empty<double>();
    readonly List<double> world = new();
    long provYears, failed, famineAll, regionYears, dearRegionYears;
    long yearsBefore, famineBefore, yearsAfter, famineAfter;
    readonly double[] bandPrice = new double[5], bandPop = new double[5], regionBandPrice = new double[5], regionBandPop = new double[5];
    readonly long[] regionBandN = new long[5], regionBandDear = new long[5];
    bool[] famineLast = Array.Empty<bool>();
    // Each province at its latest harvest: people, normal and actual harvest, yield, price, hunger, last year's famine deaths.
    bool[] seen = Array.Empty<bool>();
    double[] hSize = Array.Empty<double>(), hNormal = Array.Empty<double>(), hGot = Array.Empty<double>(), hYield = Array.Empty<double>(),
        hPrice = Array.Empty<double>(), hHunger = Array.Empty<double>(), hFamineDeaths = Array.Empty<double>();
    readonly List<double> famineTolls = new();
    double popSum;
    int samples;

    public override void Start(Simulation sim)
    {
        clock.Start(sim);
        startDay = sim.State.Day;
        harvestMonth = sim.D.HarvestMonth;
        famineThreshold = sim.D.FamineThreshold;
        famineDeathsStart = sim.State.FamineDeaths;
        n = sim.Map.Count;
        land = new bool[n];
        cellOf = new int[n];
        cols = sim.Map.Width / CellPx + 1;
        cells = cols * (sim.Map.Height / CellPx + 1);
        for (int p = 0; p < n; p++)
        {
            var pd = sim.Map.Provinces[p];
            land[p] = !pd.Sea;
            cellOf[p] = Math.Clamp(pd.CenterY / CellPx * cols + pd.CenterX / CellPx, 0, cells - 1);
        }
        provSum = new double[n]; provSq = new double[n]; provN = new int[n];
        famineLast = new bool[n];
        seen = new bool[n];
        hSize = new double[n]; hNormal = new double[n]; hGot = new double[n]; hYield = new double[n];
        hPrice = new double[n]; hHunger = new double[n]; hFamineDeaths = new double[n];
        cellSum = new double[cells]; cellSq = new double[cells]; cellN = new int[cells];
        cellGot = new double[cells]; cellNormal = new double[cells]; cellPrice = new double[cells]; cellPop = new double[cells];
    }

    public override void Month(Simulation sim)
    {
        clock.Check(sim);
        int month = sim.Date.Month;
        for (int p = 0; p < n; p++)
        {
            if (!land[p] || sim.HarvestMonth(p) != month) continue;
            var ps = sim.State.Provinces[p];
            double size = 0;
            foreach (var g in ps.Pops) size += g.Size;
            seen[p] = true;
            hSize[p] = size; hNormal[p] = ps.NormalHarvest; hGot[p] = ps.Harvested; hYield[p] = ps.HarvestFactor;
            hPrice[p] = ps.FoodPrice; hHunger[p] = ps.Hunger; hFamineDeaths[p] = ps.FamineDeathsLastYear;
        }
        if (month == harvestMonth) Sample(sim);
    }

    static int Band(double y) => y < 2.0 / 3 ? 0 : y < 0.8 ? 1 : y < 0.9 ? 2 : y <= 1.1 ? 3 : 4;

    void Sample(Simulation sim)
    {
        var st = sim.State;
        int day = st.Day;
        // Before the pandemic took hold, or from five years after (its first wave is over), or neither.
        int era = clock.Day < 0 ? 0 : day >= clock.Day + 5 * 365 ? 1 : -1;
        Array.Clear(cellGot); Array.Clear(cellNormal); Array.Clear(cellPrice); Array.Clear(cellPop);
        double got = 0, normal = 0, pop = 0, faminePop = 0;
        int counted = 0;
        for (int p = 0; p < n; p++)
        {
            if (!land[p] || !seen[p]) continue;
            double size = hSize[p];
            if (size <= 0 || hNormal[p] <= 0) { famineLast[p] = false; continue; }
            counted++;
            double y = hYield[p];
            provSum[p] += y; provSq[p] += y * y; provN[p]++;
            provYears++;
            if (y < 2.0 / 3) failed++;
            got += hGot[p]; normal += hNormal[p]; pop += size;
            int c = cellOf[p];
            cellGot[c] += hGot[p]; cellNormal[c] += hNormal[p];
            cellPrice[c] += hPrice[p] * size; cellPop[c] += size;
            int b = Band(y);
            bandPrice[b] += hPrice[p] * size; bandPop[b] += size;
            // The famine deaths of the food year just ended, for provinces that started it in famine.
            if (famineLast[p]) famineTolls.Add(hFamineDeaths[p] / (size + hFamineDeaths[p]));
            bool famine = hHunger[p] >= famineThreshold;
            famineLast[p] = famine;
            if (famine) { famineAll++; faminePop += size; }
            if (era == 0) { yearsBefore++; if (famine) famineBefore++; }
            else if (era == 1) { yearsAfter++; if (famine) famineAfter++; }
        }
        if (counted == 0) return;
        samples++;
        popSum += pop;
        if (normal > 0) world.Add(got / normal);
        for (int c = 0; c < cells; c++)
        {
            if (cellNormal[c] <= 0 || cellPop[c] <= 0) continue;
            double y = cellGot[c] / cellNormal[c], price = cellPrice[c] / cellPop[c];
            cellSum[c] += y; cellSq[c] += y * y; cellN[c]++;
            int b = Band(y);
            regionBandPrice[b] += price * cellPop[c]; regionBandPop[b] += cellPop[c];
            regionYears++;
            regionBandN[b]++;
            if (price > 1.5) { dearRegionYears++; regionBandDear[b]++; }
        }
        Point("harvest.world_yield", sim.Date.Year, normal > 0 ? got / normal : double.NaN);
        Point("harvest.famine_share", sim.Date.Year, Ratio(faminePop, pop));
    }

    static double Cv(double sum, double sq, int k)
    {
        if (k < 2) return double.NaN;
        double m = sum / k;
        double sd = Math.Sqrt(Math.Max(0, (sq - k * m * m) / (k - 1)));
        return m > 0 ? sd / m : double.NaN;
    }

    static double Percentile(List<double> v, double q)
    {
        if (v.Count == 0) return double.NaN;
        var s = v.OrderBy(x => x).ToList();
        return s[Math.Min(s.Count - 1, (int)(q * s.Count))];
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        if (samples == 0)
        {
            foreach (var id in new[]
            {
                "harvest.yield_cv", "harvest.yield_cv_region", "harvest.yield_cv_world", "harvest.bad_per_decade",
                "harvest.price_rise_poor_year", "harvest.price_rise_poor_year_region", "harvest.price_famine", "harvest.dear_region_share",
                "harvest.famine_share", "harvest.famine_share_before", "harvest.famine_share_after", "harvest.famine_after_to_before",
                "harvest.famine_mortality", "harvest.famine_deaths_per_1000",
            }.Concat(Bands.Select(b => $"harvest.price_by_yield.{b}")))
                r.NotMeasured(id, "no harvest sampled: no food jobs (NormalHarvest is 0 everywhere) or the run ended before the harvest month");
            return;
        }
        double provCv = 0;
        int k = 0;
        for (int p = 0; p < n; p++)
        {
            double cv = Cv(provSum[p], provSq[p], provN[p]);
            if (double.IsNaN(cv)) continue;
            provCv += cv;
            k++;
        }
        r.Set("harvest.yield_cv", k > 0 ? provCv / k : null, $"mean over {k} provinces of the coefficient of variation of the yield over {samples} harvests");
        double cellCv = 0;
        int kc = 0;
        for (int c = 0; c < cells; c++)
        {
            double cv = Cv(cellSum[c], cellSq[c], cellN[c]);
            if (double.IsNaN(cv)) continue;
            cellCv += cv;
            kc++;
        }
        r.Set("harvest.yield_cv_region", kc > 0 ? cellCv / kc : null, $"mean over {kc} cells of {CellPx} px (about 950 km) of the CV of their total harvest against normal");
        double wm = world.Count > 0 ? world.Average() : 0;
        double wsd = world.Count > 1 ? Math.Sqrt(world.Sum(x => (x - wm) * (x - wm)) / (world.Count - 1)) : double.NaN;
        r.Set("harvest.yield_cv_world", wm > 0 ? wsd / wm : null, "CV of the world's total harvest against normal");
        r.Set("harvest.bad_per_decade", Ratio(failed, provYears) * 10, $"{failed} of {provYears} province-harvests a third or more below normal");

        double BandPrice(double[] price, double[] w, int b) => w[b] > 0 ? price[b] / w[b] : double.NaN;
        r.Set("harvest.price_rise_poor_year", BandPrice(bandPrice, bandPop, 1) - 1,
            "people-weighted food price where the province's yield was 2/3–0.8 of normal, against 1; by yield band: " +
            string.Join(", ", Enumerable.Range(0, 5).Select(b => $"{Bands[b]} ×{BandPrice(bandPrice, bandPop, b):F2}")));
        r.Set("harvest.price_famine", BandPrice(bandPrice, bandPop, 0), "people-weighted food price where the yield was below 2/3 of normal");
        for (int b = 0; b < 5; b++) r.Set($"harvest.price_by_yield.{Bands[b]}", BandPrice(bandPrice, bandPop, b), "food price (× normal) by the province's yield");
        r.Set("harvest.price_rise_poor_year_region", BandPrice(regionBandPrice, regionBandPop, 1) - 1,
            "food price in a region (cell) whose total yield was 2/3–0.8 of normal; by band: " +
            string.Join(", ", Enumerable.Range(0, 5).Select(b => $"{Bands[b]} ×{BandPrice(regionBandPrice, regionBandPop, b):F2}")));
        r.Set("harvest.dear_region_share", Ratio(dearRegionYears, regionYears), $"{dearRegionYears} of {regionYears} region-years with the food price above ×1.5; dear of all by the region's yield: " +
            string.Join(", ", Enumerable.Range(0, 5).Select(b => $"{Bands[b]} {regionBandDear[b]} of {regionBandN[b]}")));

        r.Set("harvest.famine_share", Ratio(famineAll, provYears), "province-years starting the food year in famine (hunger at the famine threshold)");
        r.Set("harvest.famine_share_before", yearsBefore > 0 ? Ratio(famineBefore, yearsBefore) : null, $"{famineBefore} of {yearsBefore} province-years before the pandemic took hold");
        r.Set("harvest.famine_share_after", yearsAfter > 0 ? Ratio(famineAfter, yearsAfter) : null, $"{famineAfter} of {yearsAfter} province-years from five years after it took hold");
        double before = Ratio(famineBefore, yearsBefore), after = Ratio(famineAfter, yearsAfter);
        // Five harvests' worth of province-years on each side, or the ratio rests on one year (a pandemic that arrives in the second year).
        bool enough = yearsBefore >= 5 * sim.State.Provinces.Length && yearsAfter >= 5 * sim.State.Provinces.Length;
        r.Set("harvest.famine_after_to_before", enough && before > 0 ? after / before : null,
            enough ? $"{after:P2} of province-years after against {before:P2} before"
                : clock.Day < 0 ? "the pandemic never took hold" : "too few harvests on one side of the pandemic");
        r.Set("harvest.famine_mortality", famineTolls.Count >= 10 ? Percentile(famineTolls, 0.9) : null,
            famineTolls.Count > 0 ? $"90th percentile of the deaths of {famineTolls.Count} famine province-years; mean {famineTolls.Average():P1}, worst {famineTolls.Max():P1}" : "no famine");
        double years = (sim.State.Day - startDay) / 365.0;
        double meanPop = popSum / samples;
        r.Set("harvest.famine_deaths_per_1000", years > 0 && meanPop > 0 ? (sim.State.FamineDeaths - famineDeathsStart) / meanPop / years * 1000 : null,
            $"{(sim.State.FamineDeaths - famineDeathsStart) / 1000:F2}M dead of hunger in {years:F0} years");
    }
}
