using System.Globalization;
using System.Text;
using Sim;

/// <summary>
/// The population and food accounts (<c>run --popaccount [file.csv] --foodaccount [file.csv]</c>).
/// Population, per decade: people at the start and end and every flow that changed them (natural increase, each
/// disease, hunger, war, unemployment, migration, groups dropped), with the residual no flow explains, summed by
/// region, terrain, town or countryside and realm; the console gets the world by decade with each flow as a rate a
/// year, and the run's totals by century. Food, per region and year: grown, eaten, spoiled, moved, stock, price,
/// the share of people in want and in famine, and for those in want how far the nearest food to spare was and
/// whether carrying it would have paid. Regions: boxes of latitude and longitude on the earth map (Europe's main
/// regions and the rest), a three-by-two grid of the map in the fictional world.
/// </summary>
sealed class PopAccountReport
{
    readonly Simulation sim;
    readonly string? popPath, foodPath;
    readonly PopulationAccount acc;
    readonly FoodAccount? food;
    readonly int n, startYear;
    readonly (string Name, string[] Groups, int[] Of)[] fixedGroupings;
    readonly int[] regionOf;
    readonly string[] regions;
    readonly StringBuilder popCsv = new(), foodCsv = new();
    readonly double[] popAtDecade, prevPop, personYears;
    int decadeStart;
    double worldStart;
    // Century totals (world): flows and person-years.
    readonly SortedDictionary<int, double[]> centuryFlows = new();
    readonly SortedDictionary<int, double> centuryPersonYears = new();
    // Food by decade (world), for the console.
    readonly double[] foodDecade = new double[12];
    // Land in use against people, famine by how full the land is (settlement; LandAccountReport.cs).
    readonly LandAccountReport land;

    public PopAccountReport(Simulation sim, string? popPath, string? foodPath, bool withFood)
    {
        this.sim = sim;
        this.popPath = popPath;
        this.foodPath = foodPath;
        n = sim.Map.Count;
        acc = sim.EnsurePopAccount();
        acc.Reset();
        if (withFood) { food = sim.EnsureFoodAccount(); food.Reset(sim); }
        (regions, regionOf) = Regions(sim);
        fixedGroupings = new[] { ("region", regions, regionOf), Terrains(sim), Settlement(sim) };
        popAtDecade = Pops();
        prevPop = (double[])popAtDecade.Clone();
        personYears = new double[n];
        worldStart = popAtDecade.Sum();
        land = new LandAccountReport(sim);
        decadeStart = startYear = sim.Date.Year;
        popCsv.Append("from,to,grouping,group,pop_start,pop_end,person_years,capacity_use");
        for (int c = 0; c < acc.Causes; c++) popCsv.Append(',').Append(PopulationAccount.CauseName(sim, c));
        foreach (var m in PopulationAccount.MoveNames) popCsv.Append(',').Append(m);
        popCsv.Append(",residual\n");
        foodCsv.Append("year,region,people,grown,normal,eaten,spoiled,bought_abroad,moved_in,stock_start,stock_end,eaten_per_head,price,want_share,famine_share,want_surplus_cost,want_surplus_km,want_unreached_share,want_would_pay_share\n");
    }

    // ------------------------------------------------------------------ groupings

    public static (string[] Names, int[] Of) Regions(Simulation sim)
    {
        var map = sim.Map;
        int n = map.Count;
        var of = new int[n];
        if (map.HasCoordinates)
        {
            // Rough boxes, first match wins; "Europe" is every region but the last.
            var boxes = new (string Name, double LatMin, double LatMax, double LonMin, double LonMax)[]
            {
                ("British Isles", 49.9, 61.5, -11, 1.8),
                ("Low Countries", 50.5, 53.7, 2.5, 7.2),
                ("Scandinavia", 55, 72, 4, 20),
                ("Scandinavia", 60, 72, 20, 32),
                ("Iberia", 35.9, 43.9, -10, 3.4),
                ("France", 42.3, 51.2, -5, 8.2),
                ("Italy", 36.5, 46.6, 6.6, 18.6),
                ("Germany and the centre", 45.5, 55.5, 5.8, 17.5),
                ("East", 44.5, 70, 16, 60),
                ("Balkans and Anatolia", 34.5, 46, 13, 45),
                ("Egypt", 22, 31.7, 25, 35),
            };
            var names = boxes.Select(b => b.Name).Distinct().ToList();
            names.Add("Rest of the map");
            for (int p = 0; p < n; p++)
            {
                var pd = map.Provinces[p];
                of[p] = names.Count - 1;
                if (pd.Sea || pd.Lat is not double lat || pd.Lon is not double lon) continue;
                foreach (var b in boxes)
                    if (lat >= b.LatMin && lat < b.LatMax && lon >= b.LonMin && lon < b.LonMax) { of[p] = names.IndexOf(b.Name); break; }
            }
            return (names.ToArray(), of);
        }
        var grid = new[] { "North-west", "North", "North-east", "South-west", "South", "South-east" };
        for (int p = 0; p < n; p++)
        {
            var pd = map.Provinces[p];
            int col = Math.Clamp(pd.CenterX * 3 / Math.Max(1, map.Width), 0, 2);
            int row = Math.Clamp(pd.CenterY * 2 / Math.Max(1, map.Height), 0, 1);
            of[p] = row * 3 + col;
        }
        return (grid, of);
    }

    static (string, string[], int[]) Terrains(Simulation sim)
    {
        var names = sim.Data.Terrains.All.Select(t => t.Id).ToArray();
        var of = new int[sim.Map.Count];
        for (int p = 0; p < of.Length; p++) of[p] = Math.Max(0, sim.Map.Provinces[p].TerrainIndex);
        return ("terrain", names, of);
    }

    /// <summary>Market towns (with markets on), else provinces where burghers are 15% or more of the people at the start.</summary>
    static (string, string[], int[]) Settlement(Simulation sim)
    {
        var of = new int[sim.Map.Count];
        if (sim.State.Markets is { } ms && ms.List.Count > 0)
        {
            foreach (var m in ms.List)
                if (m.Town >= 0 && m.Town < of.Length) of[m.Town] = 1;
        }
        else
        {
            int b = sim.Data.PopClasses.IndexOf("burghers");
            for (int p = 0; p < of.Length; p++)
            {
                double all = 0, burghers = 0;
                foreach (var g in sim.State.Provinces[p].Pops) { all += g.Size; if (g.Class == b) burghers += g.Size; }
                of[p] = all > 0 && burghers / all >= 0.15 ? 1 : 0;
            }
        }
        return ("settlement", new[] { "countryside", "town" }, of);
    }

    (string, string[], int[]) Realms()
    {
        var names = sim.State.Countries.Select(c => c.Tag).Append("none").ToArray();
        var of = new int[n];
        for (int p = 0; p < n; p++) of[p] = sim.State.Provinces[p].Owner is int o && o >= 0 ? o : names.Length - 1;
        return ("realm", names, of);
    }

    double[] Pops()
    {
        var v = new double[n];
        for (int p = 0; p < n; p++) v[p] = sim.TotalPop(p);
        return v;
    }

    // ------------------------------------------------------------------ hooks

    public void Month() { sim.SampleFoodAccount(); land.Month(); }

    public void Year()
    {
        var now = Pops();
        for (int p = 0; p < n; p++) personYears[p] += (prevPop[p] + now[p]) / 2;
        Array.Copy(now, prevPop, n);
        if (food != null) FoodYear();
        land.Year();
        if ((sim.Date.Year - startYear) % 10 == 0) Decade();
    }

    // ------------------------------------------------------------------ population

    void Decade()
    {
        int year = sim.Date.Year;
        if (year == decadeStart) return;
        var popNow = Pops();
        var groupings = fixedGroupings.Append(Realms()).Prepend(("world", new[] { "World" }, new int[n])).ToArray();
        var cap = new double[n];
        for (int p = 0; p < n; p++) cap[p] = sim.Map.Provinces[p].Sea ? 0 : sim.PopCapacity(p);
        foreach (var (name, groups, of) in groupings)
        {
            int k = groups.Length;
            var flows = new double[k, acc.Causes];
            var moves = new double[k, PopulationAccount.MoveNames.Length];
            var a = new double[k]; var b = new double[k]; var py = new double[k]; var cp = new double[k];
            for (int p = 0; p < n; p++)
            {
                if (sim.Map.Provinces[p].Sea) continue;
                int g = of[p];
                a[g] += popAtDecade[p]; b[g] += popNow[p]; py[g] += personYears[p]; cp[g] += cap[p];
                for (int c = 0; c < acc.Causes; c++) flows[g, c] += acc.Flow[c][p];
                for (int m = 0; m < moves.GetLength(1); m++) moves[g, m] += acc.Moves[m][p];
            }
            for (int g = 0; g < k; g++)
            {
                if (a[g] <= 0 && b[g] <= 0) continue;
                popCsv.Append(CultureInfo.InvariantCulture, $"{decadeStart},{year},{name},{Csv(groups[g])},{a[g]:F2},{b[g]:F2},{py[g]:F1},{(cp[g] > 0 ? b[g] / cp[g] : 0):F3}");
                double sum = 0;
                for (int c = 0; c < acc.Causes; c++) { popCsv.Append(CultureInfo.InvariantCulture, $",{flows[g, c]:F3}"); sum += flows[g, c]; }
                for (int m = 0; m < moves.GetLength(1); m++) popCsv.Append(CultureInfo.InvariantCulture, $",{moves[g, m]:F3}");
                popCsv.Append(CultureInfo.InvariantCulture, $",{b[g] - a[g] - sum:F4}\n");
            }
            if (name != "world") continue;
            // Console: the world's decade, each flow as a rate a year per thousand people.
            double years = Math.Max(1e-9, py[0]);
            var line = new StringBuilder($"  {decadeStart}-{year}: {a[0] / 1000,5:F1}M -> {b[0] / 1000,5:F1}M ({(cp[0] > 0 ? b[0] / cp[0] * 100 : 0):F0}% of capacity), per 1,000 a year:");
            double s = 0;
            for (int c = 0; c < acc.Causes; c++)
            {
                s += flows[0, c];
                if (Math.Abs(flows[0, c]) / years * 1000 >= 0.05) line.Append(CultureInfo.InvariantCulture, $" {PopulationAccount.CauseName(sim, c)} {flows[0, c] / years * 1000:+0.0;-0.0}");
            }
            line.Append(CultureInfo.InvariantCulture, $"; unexplained {(b[0] - a[0] - s) * 1000:F0} people");
            Console.WriteLine(line.ToString());
            int century = startYear + (decadeStart - startYear) / 100 * 100;
            if (!centuryFlows.TryGetValue(century, out var cf)) centuryFlows[century] = cf = new double[acc.Causes];
            for (int c = 0; c < acc.Causes; c++) cf[c] += flows[0, c];
            centuryPersonYears[century] = centuryPersonYears.GetValueOrDefault(century) + py[0];
        }
        if (food != null && foodDecade[0] > 0)
        {
            var f = foodDecade;
            Console.WriteLine(
                $"      food: harvests {f[1] / Math.Max(1e-9, f[2]) * 100:F0}% of normal, eaten {f[3] * 12 / f[0]:F2} rations a head, {f[4] / f[0] * 100:F1}% of person-months in want, " +
                $"{f[5] / f[0] * 100:F1}% in famine, price {f[6] / f[0]:F2}; moved between provinces {f[7] / Math.Max(1e-9, f[3]) * 100:F1}% of what was eaten; " +
                $"in want: nearest surplus {(f[4] > 0 ? f[9] / Math.Max(1e-9, f[4] - f[10]) : 0):F0} km at {(f[4] > 0 ? f[8] / Math.Max(1e-9, f[4] - f[10]) * 100 : 0):F0}% of its price, " +
                $"none reachable {(f[4] > 0 ? f[10] / f[4] * 100 : 0):F0}%, carrying it would have paid for {(f[4] > 0 ? f[11] / f[4] * 100 : 0):F0}%");
            Array.Clear(foodDecade);
        }
        Array.Copy(popNow, popAtDecade, n);
        Array.Clear(personYears);
        decadeStart = year;
        acc.Reset();
    }

    static string Csv(string s) => s.Contains(',') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

    // ------------------------------------------------------------------ food

    void FoodYear()
    {
        var f = food!;
        int k = regions.Length + 1;
        var v = new double[k, 17];
        for (int p = 0; p < n; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            int r = regionOf[p];
            double stock = sim.FoodStock(p);
            double moved = stock - f.StockAtReset[p] - f.Grown[p] - f.Bought[p] + f.Eaten[p] + f.Spoiled[p];
            double[] x =
            {
                f.PersonMonths[p] / 12, f.Grown[p], f.Normal[p], f.Eaten[p], f.Spoiled[p], moved, f.StockAtReset[p], stock,
                f.PriceMonths[p], f.WantMonths[p], f.FamineMonths[p], f.SurplusCost[p], f.SurplusKm[p], f.Unreached[p], f.WouldPay[p],
                f.PersonMonths[p], f.Bought[p],
            };
            for (int j = 0; j < x.Length; j++) { v[r, j] += x[j]; v[k - 1, j] += x[j]; }
            foodDecade[7] += Math.Abs(moved) / 2;
        }
        int year = sim.Date.Year - 1;
        for (int r = 0; r < k; r++)
        {
            double pm = v[r, 15], want = v[r, 9], reached = want - v[r, 13];
            if (pm <= 0) continue;
            foodCsv.Append(CultureInfo.InvariantCulture,
                $"{year},{Csv(r < k - 1 ? regions[r] : "World")},{v[r, 0]:F1},{v[r, 1]:F1},{v[r, 2]:F1},{v[r, 3]:F1},{v[r, 4]:F1},{v[r, 16]:F1},{v[r, 5]:F1},{v[r, 6]:F1},{v[r, 7]:F1}," +
                $"{v[r, 3] / v[r, 0]:F3},{v[r, 8] / pm:F3},{want / pm:F4},{v[r, 10] / pm:F4},{(reached > 0 ? v[r, 11] / reached : 0):F3},{(reached > 0 ? v[r, 12] / reached : 0):F0}," +
                $"{(want > 0 ? v[r, 13] / want : 0):F3},{(want > 0 ? v[r, 14] / want : 0):F3}\n");
        }
        int w = k - 1;
        foodDecade[0] += v[w, 15]; foodDecade[1] += v[w, 1]; foodDecade[2] += v[w, 2]; foodDecade[3] += v[w, 3];
        foodDecade[4] += v[w, 9]; foodDecade[5] += v[w, 10]; foodDecade[6] += v[w, 8];
        foodDecade[8] += v[w, 11]; foodDecade[9] += v[w, 12]; foodDecade[10] += v[w, 13]; foodDecade[11] += v[w, 14];
        f.Reset(sim);
    }

    // ------------------------------------------------------------------ end

    public void Finish()
    {
        Decade();
        double end = Pops().Sum();
        var sb = new StringBuilder($"Population account {startYear}-{sim.Date.Year}: {worldStart / 1000:F1}M -> {end / 1000:F1}M; by century, per 1,000 a year:\n");
        var total = new double[acc.Causes];
        foreach (var (century, cf) in centuryFlows)
        {
            double py = Math.Max(1e-9, centuryPersonYears[century]);
            sb.Append(CultureInfo.InvariantCulture, $"  {century}-{century + 100}:");
            double deaths = 0;
            // Family's ordinary deaths (PopFlow.Deaths) are left out, so the shares compare with a run without family.
            for (int c = 0; c < acc.Causes; c++) if (cf[c] < 0 && c != (int)PopFlow.FamineBirths && c != (int)PopFlow.Unemployment && c != (int)PopFlow.MigrationOut && c != (int)PopFlow.Deaths) deaths -= cf[c];
            for (int c = 0; c < acc.Causes; c++)
            {
                total[c] += cf[c];
                if (Math.Abs(cf[c]) / py * 1000 >= 0.05) sb.Append(CultureInfo.InvariantCulture, $" {PopulationAccount.CauseName(sim, c)} {cf[c] / py * 1000:+0.00;-0.00}");
            }
            sb.Append("\n    share of the deaths counted (disease, hunger, war, dropped):");
            for (int c = 0; c < acc.Causes; c++)
                if (cf[c] < 0 && c != (int)PopFlow.FamineBirths && c != (int)PopFlow.Unemployment && c != (int)PopFlow.MigrationOut && c != (int)PopFlow.Natural && c != (int)PopFlow.Deaths)
                    sb.Append(CultureInfo.InvariantCulture, $" {PopulationAccount.CauseName(sim, c)} {-cf[c] / deaths * 100:F0}%");
            sb.Append('\n');
        }
        sb.Append("  whole run (millions):");
        double sum = 0;
        for (int c = 0; c < acc.Causes; c++)
        {
            if (total[c] == 0 && c is (int)PopFlow.Births or (int)PopFlow.Deaths) continue; // family off: as before family
            sum += total[c]; sb.Append(CultureInfo.InvariantCulture, $" {PopulationAccount.CauseName(sim, c)} {total[c] / 1000:+0.00;-0.00}");
        }
        sb.Append(CultureInfo.InvariantCulture, $"\n  unexplained over the run: {(end - worldStart - sum) * 1000:F0} people");
        Console.WriteLine(sb.ToString());
        land.Finish(popPath);
        if (popPath != null) { File.WriteAllText(popPath, popCsv.ToString()); Console.WriteLine($"Population account written to {popPath}"); }
        if (foodPath != null && food != null) { File.WriteAllText(foodPath, foodCsv.ToString()); Console.WriteLine($"Food account written to {foodPath}"); }
    }
}
