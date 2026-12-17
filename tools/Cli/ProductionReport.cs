using System.Globalization;
using Sim;
using Sim.Data;

/// <summary>
/// Production (docs/design/production.md, stage P1: crops by farming system) for the CLI. `production [--world earth]
/// [--mods production_crops_on] [--seed 1] [--years 0] [--every 10]` prints, at the start and every few years: by
/// region the people, crop hands, arable, days against custom, yields a hectare and a day, seed against gross and the
/// ration eaten; the farming systems in use; and England (on the earth map) as the measured case.
/// </summary>
static class ProductionReport
{
    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        int seed = opts.TryGetValue("seed", out var s) ? int.Parse(s) : 1;
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 0;
        int every = opts.TryGetValue("every", out var e) ? int.Parse(e) : 10;
        var sim = Simulation.NewGame(data, (ulong)seed);
        Console.WriteLine($"Production P1 {(sim.ProductionCropsOn ? "on" : "off")}; settlement {(sim.SettlementOn ? "on" : "off")}; seed {seed}");
        Report(sim);
        int start = sim.Date.Year;
        for (int k = 1; k <= years; k++)
        {
            int target = start + k;
            while (sim.Date.Year < target) sim.Tick();
            if (k % every == 0 || k == years) { Console.WriteLine(); Report(sim); }
        }
        return 0;
    }

    static string F(double v, int d = 2) => v.ToString("F" + d, CultureInfo.InvariantCulture);

    static void Report(Simulation sim)
    {
        var (names, of) = PopAccountReport.Regions(sim);
        int nr = names.Length;
        // people, crop hands, arable, worth × sown × custom days, days worked, -, gross, seed, eaten, land food hands, land food (normal), class area
        var acc = new double[nr + 1, 12];
        int eng = sim.State.Countries.FindIndex(c => c.Tag == "ENG");
        var systems = new SortedDictionary<string, double[]>();
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            double pop = sim.TotalPop(p);
            int r = of[p];
            bool england = eng >= 0 && sim.State.Provinces[p].Owner == eng && sim.Latitude(p) <= 55.8;
            void Add(int i, double v) { acc[r, i] += v; if (england) acc[nr, i] += v; }
            Add(0, pop);
            Add(8, sim.RationPerHead(p) * pop);
            var j = sim.Jobs(p);
            for (int i = 0; i < j.Slots.Length; i++)
                if (j.Slots[i].Origin == JobOrigin.Land && j.Slots[i].Food > 0) Add(9, j.Filled[i]);
            Add(10, sim.NormalHarvestOf(p));
            Add(2, sim.State.Settlement?.Arable[p] ?? 0);
            if (!sim.ProductionCropsOn) continue;
            foreach (var c in sim.CropClasses(p))
            {
                Add(1, c.Hands);
                Add(3, c.Worth * c.Sown * c.Days);
                Add(4, c.LabourDays);
                Add(6, c.Gross);
                Add(7, c.Seed);
                Add(11, c.Area);
                string key = $"{c.System.Id} ({GameData.FarmingWaterClasses[Math.Max(0, c.Water)]})";
                if (!systems.TryGetValue(key, out var v)) systems[key] = v = new double[6];
                v[0]++; v[1] += c.Area; v[2] += c.Hands; v[3] += c.Gross; v[4] += c.LabourDays; v[5] += c.Worth * c.Sown * c.Days;
            }
        }
        Console.WriteLine($"{sim.Date.Year}: region                 people k  crop hands k  arable kha  ha/head  u (days/custom)  yield/ha  out/day  seed/gross  ration  food/hand");
        for (int r = 0; r <= nr; r++)
        {
            if (acc[r, 0] <= 0) continue;
            string name = r < nr ? names[r] : "England (ENG, south of 55.8°)";
            double u = acc[r, 3] > 0 ? acc[r, 4] / acc[r, 3] : 0;
            Console.WriteLine($"  {name,-28} {F(acc[r, 0], 0),10} {F(acc[r, 1], 0),12} {F(acc[r, 2], 0),11} {F(acc[r, 2] / acc[r, 0], 2),8} {F(u, 2),16} " +
                              $"{F(acc[r, 11] > 0 ? acc[r, 6] / acc[r, 11] : 0, 2),9} {F(acc[r, 4] > 0 ? acc[r, 6] / acc[r, 4] : 0, 3),8} " +
                              $"{F(acc[r, 6] > 0 ? acc[r, 7] / acc[r, 6] : 0, 2),11} {F(acc[r, 8] / acc[r, 0], 2),7} {F(acc[r, 9] > 0 ? acc[r, 10] / acc[r, 9] : 0, 2),10}");
        }
        if (systems.Count == 0) return;
        Console.WriteLine("  farming system (water)                       classes   arable kha  hands k   u     yield/ha  out/day");
        foreach (var (k, v) in systems)
            Console.WriteLine($"  {k,-44} {F(v[0], 0),8} {F(v[1], 0),12} {F(v[2], 0),8} {F(v[5] > 0 ? v[4] / v[5] : 0, 2),5} {F(v[1] > 0 ? v[3] / v[1] : 0, 2),10} {F(v[4] > 0 ? v[3] / v[4] : 0, 3),8}");
    }
}
