using System.Globalization;
using System.Text;
using Sim;

/// <summary>
/// The population account (<c>run --popaccount file.csv</c>): per decade, the world's and each region's people at the
/// start and end, and every flow that changed them (natural increase, each disease, hunger, war, unemployment, groups
/// dropped), with the residual that no flow explains. Regions: boxes of latitude and longitude on the earth map
/// (Europe's main regions and the rest), a three-by-two grid of the map in the fictional world.
/// </summary>
sealed class PopAccountReport
{
    readonly Simulation sim;
    readonly string? path;
    readonly PopulationAccount acc;
    readonly int[] regionOf;
    readonly string[] regions;
    readonly StringBuilder csv = new();
    readonly double[] runTotals;
    double[] popAt;
    int decadeStart;
    readonly int startYear;
    double worldStart;

    public PopAccountReport(Simulation sim, string? path)
    {
        this.sim = sim;
        this.path = path;
        acc = sim.EnsurePopAccount();
        acc.Reset();
        (regions, regionOf) = Regions(sim);
        runTotals = new double[acc.Causes];
        popAt = PopByRegion();
        worldStart = popAt.Sum();
        decadeStart = startYear = sim.Date.Year;
        csv.Append("from,to,region,pop_start,pop_end,capacity_use");
        for (int c = 0; c < acc.Causes; c++) csv.Append(',').Append(PopulationAccount.CauseName(sim, c));
        csv.Append(",residual\n");
    }

    static (string[] Names, int[] Of) Regions(Simulation sim)
    {
        var map = sim.Map;
        int n = map.Count;
        var of = new int[n];
        if (map.HasCoordinates)
        {
            // Rough boxes, first match wins; "Europe" in the summary is every region but the last.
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

    double[] PopByRegion()
    {
        var v = new double[regions.Length];
        for (int p = 0; p < sim.Map.Count; p++) v[regionOf[p]] += sim.TotalPop(p);
        return v;
    }

    public void Year()
    {
        if ((sim.Date.Year - startYear) % 10 == 0) Decade();
    }

    void Decade()
    {
        int year = sim.Date.Year;
        if (year == decadeStart) return;
        var popNow = PopByRegion();
        int k = regions.Length;
        var flows = new double[k + 1, acc.Causes];
        var cap = new double[k + 1];
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            int r = regionOf[p];
            for (int c = 0; c < acc.Causes; c++) { double f = acc.Flow[c][p]; flows[r, c] += f; flows[k, c] += f; }
            double cp = sim.PopCapacity(p);
            cap[r] += cp; cap[k] += cp;
        }
        for (int c = 0; c < acc.Causes; c++) runTotals[c] += flows[k, c];
        for (int r = 0; r <= k; r++)
        {
            double a = r < k ? popAt[r] : popAt.Sum(), b = r < k ? popNow[r] : popNow.Sum();
            csv.Append(CultureInfo.InvariantCulture, $"{decadeStart},{year},{(r < k ? regions[r] : "World")},{a:F1},{b:F1},{(cap[r] > 0 ? b / cap[r] : 0):F3}");
            double sum = 0;
            for (int c = 0; c < acc.Causes; c++) { csv.Append(CultureInfo.InvariantCulture, $",{flows[r, c]:F1}"); sum += flows[r, c]; }
            csv.Append(CultureInfo.InvariantCulture, $",{b - a - sum:F2}\n");
        }
        double wa = popAt.Sum(), wb = popNow.Sum(), ws = 0;
        var line = new StringBuilder($"  {decadeStart}-{year}: {wa / 1000,5:F1}M -> {wb / 1000,5:F1}M ({(cap[k] > 0 ? wb / cap[k] * 100 : 0):F0}% of capacity)");
        for (int c = 0; c < acc.Causes; c++)
        {
            ws += flows[k, c];
            if (Math.Abs(flows[k, c]) >= 0.5) line.Append(CultureInfo.InvariantCulture, $"  {PopulationAccount.CauseName(sim, c)} {(flows[k, c] >= 0 ? "+" : "")}{flows[k, c] / 1000:F2}M");
        }
        line.Append(CultureInfo.InvariantCulture, $"  residual {(wb - wa - ws) * 1000:F0}");
        Console.WriteLine(line.ToString());
        popAt = popNow;
        decadeStart = year;
        acc.Reset();
    }

    public void Finish()
    {
        Decade();
        double end = popAt.Sum();
        var sb = new StringBuilder($"Population account {startYear}-{sim.Date.Year}: {worldStart / 1000:F1}M -> {end / 1000:F1}M ({(end - worldStart) / 1000:+0.0;-0.0}M)\n ");
        double sum = 0;
        for (int c = 0; c < acc.Causes; c++)
        {
            sum += runTotals[c];
            sb.Append(CultureInfo.InvariantCulture, $"  {PopulationAccount.CauseName(sim, c)} {runTotals[c] / 1000:+0.00;-0.00}M");
        }
        sb.Append(CultureInfo.InvariantCulture, $"\n   unexplained {(end - worldStart - sum) * 1000:F0} people");
        Console.WriteLine(sb.ToString());
        if (path != null) { File.WriteAllText(path, csv.ToString()); Console.WriteLine($"Population account written to {path}"); }
    }
}
