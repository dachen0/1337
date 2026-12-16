using Sim;

/// <summary>
/// Harvest statistics for `run --harvest`: each province sampled just after its own harvest (all in harvest_month
/// unless harvests read the climate layer), world and regional totals once a year in harvest_month, printed per
/// decade: yields (mean and coefficient of variation at province, region and world level), how often harvests fail,
/// famines, famine deaths, food prices and population; at the end the same by climate class.
/// Calibration targets: docs/design/harvests.md.
/// </summary>
sealed class HarvestReport
{
    readonly Simulation sim;
    readonly int cellSize;
    // Per decade.
    readonly List<double> worldYield = new();
    double[] provSum = Array.Empty<double>(), provSq = Array.Empty<double>();
    int[] provN = Array.Empty<int>();
    readonly Dictionary<int, List<double>> cellYields = new();
    int provYears, failed, famineProvYears, countryFamines, dear15, dear20, years;
    double priceSum, pricePop, maxPrice, famineDeathsAtStart, faminePopShareMax;
    readonly List<string> lines = new();
    // Price by this year's regional yield (whole run): < 0.67, 0.67-0.8, 0.8-0.9, 0.9-1.1, > 1.1.
    readonly double[] bucketPrice = new double[5], bucketPop = new double[5];
    double worstDeathShare; string worstDeathWhere = "";
    // Whole run.
    int allProvYears, allFailed, allFamineProvYears, allCountryFamines, allDear15, allDear20, allYears;
    readonly List<double> allWorldYield = new();
    // Whole run, per province (for the climate classes).
    double[] runSum = Array.Empty<double>(), runSq = Array.Empty<double>();
    int[] runN = Array.Empty<int>(), runFailed = Array.Empty<int>(), runFamine = Array.Empty<int>();

    public HarvestReport(Simulation sim)
    {
        this.sim = sim;
        cellSize = 600;
        int n = sim.Map.Count;
        runSum = new double[n]; runSq = new double[n]; runN = new int[n]; runFailed = new int[n]; runFamine = new int[n];
        ResetDecade();
    }

    void ResetDecade()
    {
        int n = sim.Map.Count;
        worldYield.Clear();
        provSum = new double[n]; provSq = new double[n]; provN = new int[n];
        cellYields.Clear();
        provYears = failed = famineProvYears = countryFamines = dear15 = dear20 = years = 0;
        priceSum = pricePop = maxPrice = faminePopShareMax = 0;
        famineDeathsAtStart = sim.State.FamineDeaths;
    }

    public void PrintStart()
    {
        var ratios = new List<(double Ratio, double Pop)>();
        double food = 0, need = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            double pop = sim.TotalPop(p);
            if (pop <= 0) continue;
            double normal = sim.NormalHarvestOf(p), n = sim.FoodNeed(p);
            food += normal; need += n;
            ratios.Add((normal / n, pop));
        }
        ratios.Sort((a, b) => a.Ratio.CompareTo(b.Ratio));
        double total = ratios.Sum(r => r.Pop);
        string Pct(double q)
        {
            double acc = 0;
            foreach (var r in ratios) { acc += r.Pop; if (acc >= q * total) return r.Ratio.ToString("F2"); }
            return ratios[^1].Ratio.ToString("F2");
        }
        // Self-sufficiency by trade good and by terrain (people-weighted means).
        string By(Func<int, string> key, Func<int, bool>? only = null)
        {
            var groups = new SortedDictionary<string, (double Food, double Need)>();
            for (int p = 0; p < sim.Map.Count; p++)
            {
                if (sim.Map.Provinces[p].Sea || sim.TotalPop(p) <= 0 || (only != null && !only(p))) continue;
                var g = groups.GetValueOrDefault(key(p));
                groups[key(p)] = (g.Food + sim.NormalHarvestOf(p), g.Need + sim.FoodNeed(p));
            }
            return string.Join(", ", groups.Select(kv => $"{kv.Key} {kv.Value.Food / kv.Value.Need:F2}"));
        }
        Console.WriteLine("  by goods: " + By(p => sim.GoodsOf(p)?.Id ?? "none"));
        Console.WriteLine("  by terrain: " + By(p => sim.TerrainOf(p).Id));
        Console.WriteLine("  by terrain, goods not food: " + By(p => sim.TerrainOf(p).Id, p => (sim.GoodsOf(p)?.Food ?? 0) == 0));
        Console.WriteLine("  by terrain, grain: " + By(p => sim.TerrainOf(p).Id, p => sim.GoodsOf(p)?.Id == "grain"));
        var (land, sea) = sim.FoodRouteCount();
        if (sim.HarvestClimate)
        {
            // Harvest month by 10-degree band of latitude (by distance from the equator): the most common month, and
            // every month with a tenth or more of the band's provinces (the year wraps, so no min..max).
            var bands = new SortedDictionary<int, List<int>>();
            for (int p = 0; p < sim.Map.Count; p++)
            {
                if (sim.Map.Provinces[p].Sea) continue;
                double lat = sim.Latitude(p);
                int band = (int)Math.Floor(Math.Abs(lat) / 10) * 10 * (lat < 0 ? -1 : 1) + (lat < 0 ? -1 : 0);
                if (!bands.TryGetValue(band, out var l)) bands[band] = l = new List<int>();
                l.Add(sim.HarvestMonth(p));
            }
            static string M(int m) => Date.MonthNames[m - 1][..3];
            Console.WriteLine("  harvest month by latitude: " + string.Join(", ", bands.Reverse().Select(kv =>
            {
                int deg = Math.Abs(kv.Key < 0 ? kv.Key + 1 : kv.Key);
                var counts = kv.Value.GroupBy(m => m).ToDictionary(g => g.Key, g => g.Count());
                int mode = counts.OrderByDescending(c => c.Value).ThenBy(c => c.Key).First().Key;
                var common = counts.Where(c => c.Value * 10 >= kv.Value.Count).Select(c => c.Key).OrderBy(m => m);
                return $"{deg}-{deg + 10}°{(kv.Key >= 0 ? "N" : "S")} {M(mode)} ({string.Join("/", common.Select(M))})";
            })));
        }
        Console.WriteLine($"Food at the start: normal harvest / need at the normal ration = {food / need:F3} world-wide; " +
                          $"by province (people-weighted) p5 {Pct(0.05)}, p25 {Pct(0.25)}, median {Pct(0.5)}, p75 {Pct(0.75)}, p95 {Pct(0.95)}. " +
                          $"Routes: {land} overland, {sea} by sea.");
    }

    public bool Verbose;

    /// <summary>
    /// Call on the first day of every month, after the tick (the month's harvests are in and priced). Provinces are
    /// counted in their own harvest month; world and regional totals and realm famines in harvest_month.
    /// </summary>
    public void Sample()
    {
        int month = sim.Date.Month;
        bool yearly = month == sim.D.HarvestMonth;
        bool due = yearly;
        for (int p = 0; p < sim.Map.Count && !due; p++) due = !sim.Map.Provinces[p].Sea && sim.HarvestMonth(p) == month;
        if (!due) return;
        if (Verbose && yearly) Diagnose();
        if (yearly) { years++; allYears++; }
        double got = 0, normal = 0, faminePop = 0, worldPop = 0;
        var countryPop = new double[sim.State.Countries.Count];
        var countryFaminePop = new double[sim.State.Countries.Count];
        var cells = new SortedDictionary<int, (double Got, double Normal)>();
        int cols = sim.Map.Width / cellSize + 1;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            var pd = sim.Map.Provinces[p];
            if (pd.Sea) continue;
            var ps = sim.State.Provinces[p];
            double pop = sim.TotalPop(p);
            if (pop <= 0 || ps.NormalHarvest <= 0) continue;
            double y = ps.HarvestFactor;
            if (yearly)
            {
                // The latest harvest of every province, once a year.
                got += ps.Harvested; normal += ps.NormalHarvest;
                int cell = pd.CenterY / cellSize * cols + pd.CenterX / cellSize;
                var c = cells.GetValueOrDefault(cell);
                cells[cell] = (c.Got + ps.Harvested, c.Normal + ps.NormalHarvest);
                worldPop += pop;
                if (ps.Owner >= 0) countryPop[ps.Owner] += pop;
                if (ps.Hunger >= sim.D.FamineThreshold)
                {
                    faminePop += pop;
                    if (ps.Owner >= 0) countryFaminePop[ps.Owner] += pop;
                }
            }
            if (sim.HarvestMonth(p) != month) continue;
            provSum[p] += y; provSq[p] += y * y; provN[p]++;
            runSum[p] += y; runSq[p] += y * y; runN[p]++;
            provYears++; allProvYears++;
            if (y < 2.0 / 3) { failed++; allFailed++; runFailed[p]++; }
            priceSum += ps.FoodPrice * pop; pricePop += pop;
            int bucket = y < 2.0 / 3 ? 0 : y < 0.8 ? 1 : y < 0.9 ? 2 : y <= 1.1 ? 3 : 4;
            bucketPrice[bucket] += ps.FoodPrice * pop; bucketPop[bucket] += pop;
            // Deaths of the food year just ended, against the people there now plus the dead.
            if (ps.FamineDeathsLastYear > 0 && ps.FamineDeathsLastYear / (pop + ps.FamineDeathsLastYear) > worstDeathShare)
            {
                worstDeathShare = ps.FamineDeathsLastYear / (pop + ps.FamineDeathsLastYear);
                worstDeathWhere = $"{sim.ProvinceName(p)} {sim.Date.Year - 1}-{sim.Date.Year}";
            }
            maxPrice = Math.Max(maxPrice, ps.FoodPrice);
            if (ps.FoodPrice > 1.5) { dear15++; allDear15++; }
            if (ps.FoodPrice > 2.0) { dear20++; allDear20++; }
            if (ps.Hunger >= sim.D.FamineThreshold) { famineProvYears++; allFamineProvYears++; runFamine[p]++; }
        }
        if (!yearly) return;
        faminePopShareMax = Math.Max(faminePopShareMax, worldPop > 0 ? faminePop / worldPop : 0);
        for (int c = 0; c < countryPop.Length; c++)
            if (countryPop[c] > 0 && countryFaminePop[c] >= 0.1 * countryPop[c]) { countryFamines++; allCountryFamines++; }
        if (normal > 0) { worldYield.Add(got / normal); allWorldYield.Add(got / normal); }
        foreach (var (cell, v) in cells)
        {
            if (v.Normal <= 0) continue;
            if (!cellYields.TryGetValue(cell, out var l)) cellYields[cell] = l = new List<double>();
            l.Add(v.Got / v.Normal);
        }
    }

    /// <summary>Famine provinces by their normal self-sufficiency, this year's yield and trade.</summary>
    void Diagnose()
    {
        var buckets = new SortedDictionary<int, (int N, int Famine, double Yield, double Trade, double Stores)>();
        double traded = 0, need = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            var ps = sim.State.Provinces[p];
            double n = sim.FoodNeed(p);
            if (n <= 0) continue;
            traded += Math.Abs(ps.FoodTrade); need += n;
            int key = (int)Math.Floor(ps.NormalHarvest / n * 10);
            var b = buckets.GetValueOrDefault(key);
            bool f = ps.Hunger >= sim.D.FamineThreshold;
            buckets[key] = (b.N + 1, b.Famine + (f ? 1 : 0), b.Yield + (f ? ps.HarvestFactor : 0), b.Trade + (f ? ps.FoodTrade / n : 0), b.Stores + (f ? ps.Stores / n : 0));
        }
        Console.WriteLine($"  {sim.Date.Year}: traded {traded / 2 / need * 100:F1}% of need; famine by normal self-sufficiency: " +
            string.Join(", ", buckets.Select(kv => $"{kv.Key / 10.0:F1}: {kv.Value.Famine}/{kv.Value.N}" +
                (kv.Value.Famine > 0 ? $" (y {kv.Value.Yield / kv.Value.Famine:F2}, trade {kv.Value.Trade / kv.Value.Famine:+0.00;-0.00})" : ""))));
    }

    static double Cv(IReadOnlyList<double> v)
    {
        if (v.Count < 2) return 0;
        double m = v.Average();
        double sd = Math.Sqrt(v.Sum(x => (x - m) * (x - m)) / (v.Count - 1));
        return m > 0 ? sd / m : 0;
    }

    /// <summary>Call at the end of each decade; returns the line printed.</summary>
    public void Decade(string label)
    {
        if (years == 0) return;
        double provCv = 0, provMean = 0; int k = 0;
        for (int p = 0; p < provN.Length; p++)
        {
            if (provN[p] < 2) continue;
            double m = provSum[p] / provN[p];
            double sd = Math.Sqrt(Math.Max(0, (provSq[p] - provN[p] * m * m) / (provN[p] - 1)));
            provCv += sd / m; provMean += m; k++;
        }
        provCv = k > 0 ? provCv / k : 0; provMean = k > 0 ? provMean / k : 0;
        double regionCv = cellYields.Values.Where(l => l.Count >= 2).Select(Cv).DefaultIfEmpty(0).Average();
        double deaths = sim.State.FamineDeaths - famineDeathsAtStart;
        double pop = 0;
        for (int p = 0; p < sim.Map.Count; p++) if (!sim.Map.Provinces[p].Sea) pop += sim.TotalPop(p);
        string line = $"{label}  yield mean {provMean:F3} CV prov {provCv:F3} region {regionCv:F3} world {Cv(worldYield):F3}  " +
                      $"<2/3: {100.0 * failed / Math.Max(1, provYears):F1}% of prov-years  " +
                      $"famine: {100.0 * famineProvYears / Math.Max(1, provYears):F1}% prov-years, {countryFamines} realm-years, worst {100 * faminePopShareMax:F1}% of people  " +
                      $"deaths {deaths:F0}k  price mean {priceSum / Math.Max(1e-9, pricePop):F2} max {maxPrice:F2} " +
                      $">1.5: {100.0 * dear15 / Math.Max(1, provYears):F1}% >2: {100.0 * dear20 / Math.Max(1, provYears):F1}%  pop {pop / 1000:F2}M";
        Console.WriteLine(line);
        lines.Add(line);
        ResetDecade();
    }

    public void Summary()
    {
        Console.WriteLine($"Harvest summary over {allYears} harvests: world yield CV {Cv(allWorldYield):F3}; " +
                          $"{100.0 * allFailed / Math.Max(1, allProvYears):F1}% of province-years a third or more below normal " +
                          $"(once every {(allFailed > 0 ? (double)allProvYears / allFailed : double.PositiveInfinity):F0} years per province); " +
                          $"famine in {100.0 * allFamineProvYears / Math.Max(1, allProvYears):F2}% of province-years, {allCountryFamines} realm-years with 10%+ of people in famine; " +
                          $"food dearer than ×1.5 in {100.0 * allDear15 / Math.Max(1, allProvYears):F1}%, ×2 in {100.0 * allDear20 / Math.Max(1, allProvYears):F1}%; " +
                          $"famine deaths {sim.State.FamineDeaths:F0}k in all.");
        string[] names = { "yield <2/3", "2/3-0.8", "0.8-0.9", "0.9-1.1", ">1.1" };
        Console.WriteLine("  Mean food price by the province's yield: " +
                          string.Join(", ", names.Select((n, i) => $"{n} ×{(bucketPop[i] > 0 ? bucketPrice[i] / bucketPop[i] : 0):F2}")) +
                          $". Worst famine year in a province: {100 * worstDeathShare:F1}% dead ({worstDeathWhere}).");
        if (sim.Map.Geography == null) return;
        // By climate class: mean of the provinces' yield CV (at least 5 harvests), harvests a third below normal per
        // decade, famine share of province-years, and the yield swing (sigma) the model gives them now.
        var rows = new SortedDictionary<string, (int N, double Cv, int Years, int Failed, int Famine, double Sigma)>();
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea || runN[p] < 5) continue;
            double m = runSum[p] / runN[p];
            double sd = Math.Sqrt(Math.Max(0, (runSq[p] - runN[p] * m * m) / (runN[p] - 1)));
            string key = sim.Irrigated(p) ? "irrigated" : sim.ClimateOf(p);
            var r = rows.GetValueOrDefault(key);
            rows[key] = (r.N + 1, r.Cv + (m > 0 ? sd / m : 0), r.Years + runN[p], r.Failed + runFailed[p], r.Famine + runFamine[p], r.Sigma + sim.YieldVariability(p));
        }
        Console.WriteLine("  By climate (provinces: yield CV, harvests a third below normal per decade, famine share of province-years, swing): " +
                          string.Join("; ", rows.Select(kv => $"{kv.Key} n={kv.Value.N} CV {kv.Value.Cv / kv.Value.N:F3}, " +
                              $"{10.0 * kv.Value.Failed / Math.Max(1, kv.Value.Years):F2}/decade, famine {100.0 * kv.Value.Famine / Math.Max(1, kv.Value.Years):F1}%, " +
                              $"sigma {kv.Value.Sigma / kv.Value.N:F3}")));
    }
}
