using System.Globalization;
using System.Text;
using Sim;

/// <summary>
/// The land account beside the population and food accounts (with <c>run --popaccount</c>; settlement, docs/design/
/// settlement.md): famine, want and food eaten a head by how full each province is against 1337 and by land a head;
/// the world's land in use against its people by decade; at the end, deserted villages by region and terrain. With
/// settlement off, the land in use is wages' land kept (holdings) and nothing is deserted. Counting only.
/// </summary>
sealed class LandAccountReport
{
    readonly Simulation sim;
    readonly int n;
    readonly double[] pop0, land0;
    readonly string[] regions;
    readonly int[] regionOf;
    static readonly double[] Edges = { 0.4, 0.6, 0.8, 1.0, 1.2 };
    // Per bucket of fullness (people against 1337) and of land a head: person-months, in want, in famine, rations eaten.
    readonly double[,] byFull = new double[Edges.Length + 1, 4], byLand = new double[Edges.Length + 1, 4];
    readonly StringBuilder csv = new("year,people_k,land_in_use,arable_kha,pasture_kha,scrub_kha,wood_kha,villages,deserted,cleared_kha,clearing_kdays,neglected_kha,converted_kha,food_target\n");
    readonly List<string> lines = new();
    readonly int startYear;
    double world0Pop, world0Land, wood0, area;

    public LandAccountReport(Simulation sim)
    {
        this.sim = sim;
        n = sim.Map.Count;
        startYear = sim.Date.Year;
        pop0 = new double[n];
        land0 = new double[n];
        (regions, regionOf) = PopAccountReport.Regions(sim);
        for (int p = 0; p < n; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            pop0[p] = sim.TotalPop(p);
            land0[p] = LandInUse(p);
            area += sim.LandKha(p);
        }
        world0Pop = pop0.Sum();
        world0Land = land0.Sum();
        if (sim.State.Settlement is { } s) wood0 = s.Wood.Sum();
    }

    /// <summary>Arable in use (kha) with settlement on; wages' holdings in use (thousand slots) with it off.</summary>
    double LandInUse(int p)
    {
        if (sim.State.Settlement is { } s) return s.Arable[p];
        double kept = sim.State.Wages is { } w ? w.LandKept[p] : 1;
        return sim.Jobs(p).LandSlots * kept;
    }

    static int Bucket(double v)
    {
        int i = 0;
        while (i < Edges.Length && v >= Edges[i]) i++;
        return i;
    }

    static string BucketName(int i) =>
        i == 0 ? $"< {Edges[0]:F1}" : i == Edges.Length ? $">= {Edges[^1]:F1}" : $"{Edges[i - 1]:F1}-{Edges[i]:F1}";

    public void Month()
    {
        var d = sim.D;
        for (int p = 0; p < n; p++)
        {
            if (sim.Map.Provinces[p].Sea || pop0[p] <= 1e-6) continue;
            var ps = sim.State.Provinces[p];
            double pop = sim.TotalPop(p);
            if (pop <= 1e-9) continue;
            double full = pop / pop0[p];
            double landHead = land0[p] > 1e-9 ? LandInUse(p) / land0[p] / full : 1;
            bool famine = ps.Hunger >= d.FamineThreshold, want = ps.Ration < d.HungerStart;
            foreach (var (t, b) in new[] { (byFull, Bucket(full)), (byLand, Bucket(landHead)) })
            {
                t[b, 0] += pop;
                if (want) t[b, 1] += pop;
                if (famine) t[b, 2] += pop;
                t[b, 3] += pop * ps.Ration;
            }
        }
    }

    public void Year()
    {
        var s = sim.State.Settlement;
        double people = 0, land = 0, ft = 0;
        double[] stock = new double[10];
        for (int p = 0; p < n; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            double pop = sim.TotalPop(p);
            people += pop;
            land += LandInUse(p);
            if (s == null) continue;
            stock[0] += s.Arable[p]; stock[1] += s.Pasture[p]; stock[2] += s.Scrub[p]; stock[3] += s.Wood[p];
            stock[4] += s.Villages[p]; stock[5] += s.Deserted[p]; stock[6] += s.Cleared[p]; stock[7] += s.Days[p];
            stock[8] += s.Neglected[p]; stock[9] += s.Converted[p];
            ft += s.FoodTarget[p] * pop;
        }
        int year = sim.Date.Year;
        csv.Append(CultureInfo.InvariantCulture,
            $"{year},{people:F1},{land / Math.Max(1e-9, world0Land):F4},{stock[0]:F1},{stock[1]:F1},{stock[2]:F1},{stock[3]:F1},{stock[4]:F1},{stock[5]:F1},{stock[6]:F2},{stock[7]:F1},{stock[8]:F2},{stock[9]:F2},{(people > 0 ? ft / people : 1):F3}\n");
        if ((year - startYear) % 10 != 0) return;
        double pr = people / Math.Max(1e-9, world0Pop), lr = land / Math.Max(1e-9, world0Land);
        var line = new StringBuilder(string.Create(CultureInfo.InvariantCulture, $"  {year}: people ×{pr:F2} of the start, land in use ×{lr:F2}, land a head ×{lr / Math.Max(1e-9, pr):F2}"));
        if (s != null)
        {
            double all = stock[4] + stock[5];
            line.Append(CultureInfo.InvariantCulture,
                $"; pasture {stock[1] / area * 100:F1}%, scrub {stock[2] / area * 100:F1}%, wood {stock[3] / area * 100:F1}% ({(stock[3] - wood0) / area * 100:+0.0;-0.0;+0.0} points) of the land; " +
                $"deserted {(all > 0 ? stock[5] / all * 100 : 0):F1}% of village sites; this year cleared {stock[6]:F1} kha with {stock[7]:F0}k days, neglected {stock[8]:F1}, put to grass {stock[9]:F1}; " +
                $"food target ×{(people > 0 ? ft / people : 1):F2}");
        }
        lines.Add(line.ToString());
    }

    public void Finish(string? popPath)
    {
        var sb = new StringBuilder("Land account (people and land in use against the start, by decade):\n");
        foreach (var l in lines) sb.Append(l).Append('\n');
        foreach (var (title, t) in new[] { ("people against 1337 (how full the province is)", byFull), ("land in use a head against 1337", byLand) })
        {
            sb.Append($"  By {title}: person-months, in want, in famine, rations eaten a head a year\n");
            double all = 0;
            for (int b = 0; b <= Edges.Length; b++) all += t[b, 0];
            for (int b = 0; b <= Edges.Length; b++)
            {
                double pm = t[b, 0];
                if (pm <= 0) continue;
                sb.Append(CultureInfo.InvariantCulture,
                    $"    {BucketName(b),-9} {pm / all * 100,5:F1}% of person-months  want {t[b, 1] / pm * 100,5:F2}%  famine {t[b, 2] / pm * 100,5:F2}%  eaten {t[b, 3] / pm:F2}\n");
            }
        }
        if (sim.State.Settlement is { } s)
        {
            sb.Append("  Deserted village sites at the end (share of all sites), arable and people against 1337:\n");
            void Group(string name, string[] names, Func<int, int> of)
            {
                var v = new double[names.Length, 6];
                for (int p = 0; p < n; p++)
                {
                    if (sim.Map.Provinces[p].Sea) continue;
                    int g = of(p);
                    v[g, 0] += s.Villages[p]; v[g, 1] += s.Deserted[p]; v[g, 2] += s.Arable[p]; v[g, 3] += s.Arable0[p];
                    v[g, 4] += sim.TotalPop(p); v[g, 5] += s.People0[p];
                }
                sb.Append($"    by {name}:");
                for (int g = 0; g < names.Length; g++)
                    if (v[g, 0] + v[g, 1] > 0)
                        sb.Append(CultureInfo.InvariantCulture, $" {names[g]} {v[g, 1] / (v[g, 0] + v[g, 1]) * 100:F0}% (arable ×{v[g, 2] / Math.Max(1e-9, v[g, 3]):F2}, people ×{v[g, 4] / Math.Max(1e-9, v[g, 5]):F2});");
                sb.Append('\n');
            }
            Group("region", regions, p => regionOf[p]);
            var terrains = sim.Data.Terrains.All.Select(t => t.Id).ToArray();
            Group("terrain", terrains, p => Math.Max(0, sim.Map.Provinces[p].TerrainIndex));
        }
        Console.Write(sb.ToString());
        if (popPath != null)
        {
            string path = Path.ChangeExtension(popPath, null) + "_land.csv";
            File.WriteAllText(path, csv.ToString());
            Console.WriteLine($"Land account written to {path}");
        }
    }
}
