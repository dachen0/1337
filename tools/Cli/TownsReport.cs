using System.Globalization;
using System.Text;
using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// Towns stage 1 (docs/design/towns_record.md) for the CLI. `towns [--world earth|globe] --mods towns_on [--seed 1]
/// [--years 0] [--every 5] [--top 20] [--cut <work id or name part>] [--cut-year Y]` prints, at the start, every few
/// years and at the end: the urban share (all town people, and in towns of 2,000, 5,000 and 10,000); the largest towns
/// with their people by class, area, density, what fed them and what was spent there; the states' grain flows
/// delivered and short; and, where the world has gazetteer regions, the record's urban share against theirs by folder.
/// `--cut` lowers the named works to condition 0 on 1 January of the cut year (the constructed test: the canal lost).
/// </summary>
static class TownsReport
{
    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        int seed = Int(opts, "seed", 1), years = Int(opts, "years", 0), top = Int(opts, "top", 20);
        int every = Int(opts, "every", Math.Max(1, years));
        var sim = Simulation.NewGame(data, (ulong)seed);
        int start = sim.Date.Year;
        var track = (opts.GetValueOrDefault("track") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(name => Enumerable.Range(0, sim.Map.Count).FirstOrDefault(p => !sim.Map.Provinces[p].Sea && sim.ProvinceName(p) == name, -1))
            .Where(p => p >= 0).ToList();
        if (!sim.UrbanOn)
        {
            // Off: the same provinces' people, town (the trading classes, as the readers count it off) and hunger, to
            // compare with a run with the record on.
            Console.WriteLine($"Towns off (the readers' town is the trading classes): seed {seed}, start {sim.Date}");
            Tracked(sim, track);
            for (int k = 1; k <= years; k++)
            {
                while (sim.Date.Year < start + k) sim.Tick();
                if (k % every == 0 || k == years) Tracked(sim, track);
            }
            return 0;
        }
        string? cut = opts.GetValueOrDefault("cut");
        int cutYear = Int(opts, "cut-year", start + 1);
        Console.WriteLine($"Towns stage 1: seed {seed}, start {sim.Date}, {sim.Data.UrbanStart.Flows.Count} grain flows, {sim.Data.UrbanStart.Regions.Count} gazetteer regions");
        Print(sim, top, true);
        var popStart = sim.State.Provinces.Sum(ps => ps.Pops.Sum(g => g.Size));
        for (int k = 1; k <= years; k++)
        {
            int target = start + k;
            while (sim.Date.Year < target)
            {
                sim.Tick();
                if (cut != null && sim.Date.Year == cutYear && sim.Date.Month == 1 && sim.Date.Day == 1)
                    foreach (var w in sim.State.Urban!.Works)
                        if (w.Id.Contains(cut, StringComparison.OrdinalIgnoreCase) || w.Name.Contains(cut, StringComparison.OrdinalIgnoreCase))
                        {
                            Console.WriteLine($"{sim.Date}: cut {w.Name} ({w.Id}, condition {w.Condition:F2} -> 0)");
                            w.Condition = 0;
                        }
            }
            if (k % every == 0 || k == years) { Print(sim, top, k == years); Tracked(sim, track); }
        }
        return 0;
    }

    /// <summary>The tracked provinces' people, town and hunger (on or off), and the world's people.</summary>
    static void Tracked(Simulation sim, List<int> track)
    {
        if (track.Count == 0) return;
        var acc = sim.PopAccount;
        if (acc != null)
        {
            // What moved each tracked province's people since the last print (the population account's flows).
            foreach (int p in track)
            {
                var parts = new List<string>();
                for (int c = 0; c < acc.Causes; c++)
                    if (Math.Abs(acc.Flow[c][p]) >= 0.05) parts.Add($"{PopulationAccount.CauseName(sim, c)} {F(acc.Flow[c][p], 1)}");
                for (int m = 0; m < PopulationAccount.MoveNames.Length; m++)
                    if (Math.Abs(acc.Moves[m][p]) >= 0.05) parts.Add($"{PopulationAccount.MoveNames[m]} {F(acc.Moves[m][p], 1)}");
                Console.WriteLine($"    {sim.ProvinceName(p)} since the last: " + (parts.Count > 0 ? string.Join(", ", parts) : "nothing"));
            }
            acc.Reset();
        }
        else sim.EnsurePopAccount().Reset();
        double all = 0;
        for (int p = 0; p < sim.Map.Count; p++) if (!sim.Map.Provinces[p].Sea) all += sim.TotalPop(p);
        Console.WriteLine($"  tracked, {sim.Date} (world {F(all / 1000, 2)}M): " + string.Join("; ", track.Select(p =>
            $"{sim.ProvinceName(p)} {F(sim.TotalPop(p), 1)}k, town {F(sim.TownPeople(p), 1)}k, hunger {F(sim.State.Provinces[p].Hunger, 2)}{(sim.UrbanOn ? $" (last year {F(sim.UrbanHungerLast(p), 2)})" : "")}, unemployed {F(100 * Unemployed(sim, p), 0)}%")));
    }

    static double Unemployed(Simulation sim, int p)
    {
        var j = sim.Jobs(p);
        double u = 0, n = 0;
        for (int c = 0; c < sim.Data.PopClasses.Count; c++) u += j.Unemployed(c);
        foreach (var g in sim.State.Provinces[p].Pops) n += g.Size;
        return n > 0 ? u / n : 0;
    }

    static int Int(Dictionary<string, string> o, string k, int d) => o.TryGetValue(k, out var v) ? int.Parse(v, CultureInfo.InvariantCulture) : d;
    static string F(double x, int d) => x.ToString("F" + d, CultureInfo.InvariantCulture);

    static void Print(Simulation sim, int top, bool full)
    {
        var u = sim.State.Urban!;
        int n = sim.Map.Count;
        double all = 0, towns = 0;
        var t = new double[n];
        var thresholds = new[] { 0.0, 2, 5, 10, 100 };
        var inTowns = new double[thresholds.Length];
        var count = new int[thresholds.Length];
        for (int p = 0; p < n; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            t[p] = sim.UrbanPeople(p);
            all += sim.TotalPop(p);
            towns += t[p];
            for (int i = 0; i < thresholds.Length; i++)
                if (t[p] >= thresholds[i] && t[p] > 0) { inTowns[i] += t[p]; count[i]++; }
        }
        Console.WriteLine($"\n== {sim.Date}: {F(all / 1000, 2)}M people, {F(towns / 1000, 2)}M in towns ({F(100 * towns / Math.Max(1e-9, all), 1)}%); " +
                          string.Join(", ", Enumerable.Range(1, thresholds.Length - 1).Select(i => $"in towns of {F(thresholds[i] * 1000, 0)}+: {F(100 * inTowns[i] / Math.Max(1e-9, all), 1)}% ({count[i]} towns)")) +
                          $"; world share for wages {F(100 * u.WorldShare, 1)}%");
        int nc = sim.Data.PopClasses.Count;
        var order = Enumerable.Range(0, n).Where(p => t[p] > 0).OrderByDescending(p => t[p]).ThenBy(p => p).Take(top).ToList();
        Console.WriteLine($"  {"town",-28} {"owner",-5} {"people",8} {"of prov",7} {"by class (k)",-40} {"ha",7} {"a km2",7} {"seat",4} {"spent/m",8} {"keeps",7} {"fed own/flow/other",-22} {"hunger",6} {"market town",-20}");
        foreach (int p in order)
        {
            var ps = sim.State.Provinces[p];
            var byClass = new double[nc];
            foreach (var g in ps.Pops) byClass[g.Class] += g.Size * sim.UrbanClassShare(p, g.Class);
            string classes = string.Join(" ", Enumerable.Range(0, nc).Where(c => byClass[c] >= 0.05).Select(c => $"{sim.Data.PopClasses[c].Id[..Math.Min(4, sim.Data.PopClasses[c].Id.Length)]} {F(byClass[c], 1)}"));
            var (own, flow, other) = sim.UrbanFed(p);
            double fed = own + flow + other;
            string fedS = fed > 0 ? $"{F(100 * own / fed, 0)}/{F(100 * flow / fed, 0)}/{F(100 * other / fed, 0)}%" : "-";
            int mt = sim.MarketOf(p) is int m && m >= 0 && sim.Market(m) is { } mk ? mk.Town : -1;
            string owner = ps.Owner >= 0 ? sim.State.Countries[ps.Owner].Tag : "-";
            bool seat = sim.State.Countries.Any(c => c.Alive && c.Capital == p) ? true : sim.State.Realm.Lords.Any(l => l.End == LordEnd.None && l.Seat == p);
            string cap = sim.State.Countries.Any(c => c.Alive && c.Capital == p) ? "cap" : seat ? "lord" : "";
            Console.WriteLine($"  {Trim(sim.ProvinceName(p), 28),-28} {owner,-5} {F(t[p], 1),8} {F(100 * t[p] / Math.Max(1e-9, sim.TotalPop(p)), 0) + "%",7} {Trim(classes, 40),-40} {F(sim.UrbanAreaHa(p), 0),7} {F(sim.UrbanDensityKm2(p), 0),7} {cap,4} " +
                              $"{F(sim.UrbanSpending(p), 1),8} {F(sim.UrbanMigrantTarget(p), 1),7} {fedS,-22} {F(sim.UrbanHungerLast(p), 2),6} {(mt == p ? "itself" : mt >= 0 ? Trim(sim.ProvinceName(mt), 20) : "-"),-20}");
        }
        if (u.Flows.Count > 0)
        {
            Console.WriteLine($"  grain flows: {u.Flows.Count}");
            foreach (var g in u.Flows.GroupBy(f => f.To).OrderBy(g => g.Key))
            {
                double owed = g.Sum(f => f.Rations), del = g.Sum(f => f.DeliveredLast), shortL = g.Sum(f => f.ShortLast), delNow = g.Sum(f => f.Delivered);
                var cuts = g.Select(f => sim.ProvisionCut(f)).Where(c => c != null).Distinct().ToList();
                double need = sim.TotalPop(g.Key) * sim.D.FoodNormalRation;
                Console.WriteLine($"    to {sim.ProvinceName(g.Key)} ({g.Count()} flows): owed {F(owed, 1)}k rations a year; last year delivered {F(del, 1)}k, short {F(shortL, 1)}k; " +
                                  $"this year so far {F(delNow, 1)}k; the province needs {F(need, 1)}k a year" + (cuts.Count > 0 ? $"; cut: {string.Join("; ", cuts)}" : ""));
            }
        }
        if (full && sim.Data.UrbanStart.Regions.Count > 0) Regions(sim, t);
    }

    /// <summary>The record's urban share (towns of town_min_k and up) against the gazetteers' by folder, people-weighted.</summary>
    static void Regions(Simulation sim, double[] t)
    {
        var rows = new SortedDictionary<string, double[]>(StringComparer.Ordinal); // folder -> record town, people, gazetteer urban, gazetteer people
        foreach (var r in sim.Data.UrbanStart.Regions)
        {
            string folder = r.Id.Split(':')[0];
            if (!rows.TryGetValue(folder, out var a)) rows[folder] = a = new double[4];
            foreach (int p in r.Provinces)
            {
                a[1] += sim.TotalPop(p);
                if (t[p] >= sim.D.TownMinK) a[0] += t[p];
            }
            a[2] += r.UrbanShare * r.PopulationK;
            a[3] += r.PopulationK;
        }
        Console.WriteLine($"  urban share by gazetteer folder (record: towns of {F(sim.D.TownMinK * 1000, 0)}+ over the regions' people now; gazetteer: regions' urban_share by their 1337 people):");
        foreach (var (f, a) in rows)
            if (a[1] > 0) Console.WriteLine($"    {f,-16} record {F(100 * a[0] / a[1], 1),5}%  gazetteer {F(100 * a[2] / Math.Max(1e-9, a[3]), 1),5}%  people {F(a[1] / 1000, 1)}M");
    }

    static string Trim(string s, int n) => s.Length <= n ? s : s[..(n - 1)] + "…";
}
