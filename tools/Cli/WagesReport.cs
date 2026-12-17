using System.Diagnostics;
using Sim;
using Sim.Data;
using Sim.State;
using Sim.Stats;

/// <summary>
/// Wages for the CLI (docs/design/wages.md): `wages` runs a game and prints the arc after the great plague for one
/// feudal and one household realm (the largest of each at the start): the peasants' real income (welfare ratio), the
/// customary rent of a holding, the lords' income per province they hold, output per head and population, at 0, 10,
/// 25, 50 and 100 years after the plague took hold, each against the year before; and the world's serfdom, wage laws
/// and manor policies. Options: --years (default 110), --seed, --kill &lt;share&gt; --at &lt;year&gt; (a plague made by hand: the
/// great plague is kept away and the share of every province dies on 1 January of that year).
/// It also keeps a population account by cause, region and decade (Account below): births and deaths by cause,
/// migration in and out, so a fall or a rise can be traced to the system that makes it.
/// </summary>
static class WagesReport
{
    sealed class Row
    {
        public double Pop, Output, Welfare, WelfareN, Rent, Holdings, Lord, LordN, Serf, SerfN;
        public double PerHead => Pop > 0 ? Output / Pop : 0;
        public double Real => WelfareN > 0 ? Welfare / WelfareN : 0;
        public double RentPerHolding => Holdings > 0 ? Rent / Holdings : 0;
        public double LordIncome => LordN > 0 ? Lord / LordN : 0;
        public double Serfdom => SerfN > 0 ? Serf / SerfN : 0;
    }

    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        double kill = opts.TryGetValue("kill", out var k) ? double.Parse(k, System.Globalization.CultureInfo.InvariantCulture) : 0;
        int at = opts.TryGetValue("at", out var a) ? int.Parse(a) : 1347;
        if (kill > 0)
            foreach (var d in data.Diseases.All)
                if (!d.Endemic) d.ArrivalChanceYearly = 0;
        var sw = Stopwatch.StartNew();
        var sim = Simulation.NewGame(data, (ulong)(opts.TryGetValue("seed", out var s) ? int.Parse(s) : 1));
        if (!sim.WagesOn) { Console.WriteLine("Wages are off (wages_enabled)."); return 1; }
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 110;
        var realms = new List<(string Type, int Country)>();
        foreach (var type in new[] { "feudal", "household" })
        {
            int c = sim.State.Countries.Where(x => x.Alive && sim.RealmType(x.Id).Id == type)
                .OrderByDescending(x => sim.ProvincesOf(x.Id).Count).Select(x => x.Id).DefaultIfEmpty(-1).First();
            if (c >= 0) realms.Add((type, c));
        }
        // The provinces each realm held at the start: the arc follows the land, not the crown's later conquests.
        var land = realms.ToDictionary(r => r.Country, r => sim.ProvincesOf(r.Country).ToArray());
        var rows = realms.ToDictionary(r => r.Country, _ => new SortedDictionary<int, Row>());
        var world = new SortedDictionary<int, Row>();
        var clock = new PandemicClock();
        clock.Start(sim);
        int arrival = -1;
        void Sample()
        {
            int year = sim.Date.Year;
            foreach (var (_, c) in realms) rows[c][year] = Measure(sim, land[c]);
            world[year] = Measure(sim, Enumerable.Range(0, sim.Map.Count).ToArray());
        }
        Sample();
        var account = new Account(sim);
        for (int i = 0; i < years * 365; i++)
        {
            if (kill > 0 && sim.Date.Year == at && sim.Date.Month == 1 && sim.Date.Day == 1 && arrival < 0)
            {
                foreach (var ps in sim.State.Provinces) foreach (var g in ps.Pops) g.Size *= 1 - kill;
                arrival = at;
                Console.WriteLine($"{kill * 100:F0}% of everyone died on 1 January {at}.");
            }
            sim.Tick();
            if (sim.Date.IsFirstOfMonth) { clock.Check(sim); account.Month(); }
            if (arrival < 0 && clock.Day >= 0) arrival = new Date(clock.Day).Year;
            if (sim.Date.IsFirstOfYear) Sample();
        }
        Console.WriteLine($"{years} years in {sw.Elapsed.TotalSeconds:F0}s; " + (arrival >= 0 ? $"the plague took hold in {arrival}." : "the plague never took hold."));
        if (arrival < 0) return 0;
        int before = arrival - 1;
        foreach (var (type, c) in realms)
        {
            Console.WriteLine();
            Console.WriteLine($"{sim.CountryName(c)} ({type}, {land[c].Length} provinces at the start), against {before}:");
            Table(rows[c], before, arrival);
        }
        Console.WriteLine();
        Console.WriteLine($"The world, against {before}:");
        Table(world, before, arrival);
        // Policies now.
        var ws = sim.State.Wages!;
        int laws = ws.Countries.Count(x => x.WageLaw > 0), justices = ws.Countries.Count(x => x.WageLaw >= 2);
        var policies = ws.Lords.Where((l, i) => i < sim.State.Realm.Lords.Count && sim.State.Realm.Lords[i].Alive).GroupBy(l => l.Policy)
            .Select(g => $"{Simulation.PolicyName(g.Key).ToLowerInvariant()} {g.Count()}");
        Console.WriteLine($"Now: {laws} wage laws ({justices} with justices); lords' manors: {string.Join(", ", policies)}.");
        account.Print();
        return 0;
    }

    static void Table(SortedDictionary<int, Row> rows, int before, int arrival)
    {
        if (!rows.TryGetValue(before, out var b) && !rows.TryGetValue(arrival, out b)) return;
        Console.WriteLine("  years  real income  rent/holding  lords' income  output/head  population  serfdom");
        foreach (int after in new[] { 0, 10, 25, 50, 100 })
        {
            if (!rows.TryGetValue(arrival + after, out var r)) continue;
            string Ratio(double x, double y) => y > 0 ? $"{x / y:F2}" : "-";
            Console.WriteLine($"  {after,5}  {Ratio(r.Real, b.Real),11}  {Ratio(r.RentPerHolding, b.RentPerHolding),12}  {Ratio(r.LordIncome, b.LordIncome),13}  " +
                              $"{Ratio(r.PerHead, b.PerHead),11}  {Ratio(r.Pop, b.Pop),10}  {r.Serfdom,7:F2}");
        }
        Console.WriteLine($"  before: welfare ratio {b.Real:F2}, rent {b.RentPerHolding:F3} a holding, lords {b.LordIncome:F2} g/m a province, " +
                          $"output {b.PerHead:F2} g/m per 1k, {b.Pop / 1000:F2}M people, serfdom {b.Serfdom:F2}");
    }

    static Row Measure(Simulation sim, int[] provinces)
    {
        var r = new Row();
        int pc = sim.Data.PopClasses.IndexOf("peasants");
        foreach (int p in provinces)
        {
            if (sim.Map.Provinces[p].Sea || sim.State.Provinces[p].Pops.Count == 0) continue;
            var d = sim.Division(p);
            double pop = sim.TotalPop(p);
            r.Pop += pop;
            r.Output += d.Output;
            if (pc >= 0 && d.Size[pc] > 0) { r.Welfare += d.Welfare[pc] * d.Size[pc]; r.WelfareN += d.Size[pc]; }
            double k = sim.Jobs(p).LandSlots * sim.State.Wages!.LandKept[p];
            r.Rent += sim.RentPerHolding(p) * k;
            r.Holdings += k;
            if (sim.State.Provinces[p].Holder >= 0) { r.Lord += d.Holder; r.LordN++; }
            r.Serf += sim.Serfdom(p) * pop;
            r.SerfN += pop;
        }
        return r;
    }

    /// <summary>
    /// The population account: each month's change in every province split by cause, summed by region (the realm type
    /// of the province's owner at the start) and decade. The growth terms are read from the rules after the month's
    /// update (the hunger and jobs it used, the people it acted on), so they are exact to within the month's own
    /// change; epidemics have no hook here and are what is left (with war's deaths in battle, which take no pops).
    /// Columns, a year per 1,000 people: natural (the net base rate under crowding, with pop_growth modifiers such as
    /// occupation), births that follow living standards, deaths of chronic want, the unemployed's fewer births, births
    /// lost to hunger, deaths of hunger, migration in and out, epidemics and other (by difference); then food at a
    /// normal yield a head against the normal ration, and the share of province-years in famine.
    /// </summary>
    sealed class Account
    {
        const int Natural = 0, Living = 1, Want = 2, Unemployed = 3, FamineBirths = 4, FamineDeaths = 5, In = 6, Out = 7, Other = 8, N = 9;
        static readonly string[] Names = { "natural", "living", "want", "unempl", "f.births", "f.deaths", "mig.in", "mig.out", "epid+oth" };
        readonly Simulation sim;
        readonly int[] region;
        readonly List<string> regions = new();
        readonly double[] last, moved;
        readonly int[] seen; // the decade each province last added its people to a decade's start
        // [region][decade] -> sums
        readonly Dictionary<(int Region, int Decade), double[]> flows = new();
        readonly Dictionary<(int Region, int Decade), double[]> extra = new(); // person-years, start pop, end pop, food a head × years, famine years, harvest years

        public Account(Simulation sim)
        {
            this.sim = sim;
            int n = sim.Map.Count;
            region = new int[n];
            last = new double[n];
            moved = new double[n];
            seen = new int[n];
            for (int p = 0; p < n; p++)
            {
                var ps = sim.State.Provinces[p];
                string name = ps.Owner >= 0 ? sim.RealmType(ps.Owner).Id : "unowned";
                int r = regions.IndexOf(name);
                if (r < 0) { r = regions.Count; regions.Add(name); }
                region[p] = r;
                last[p] = sim.TotalPop(p);
            }
            sim.WagesMigrated = (from, to, k) => { moved[from] -= k; moved[to] += k; Flow(from, Out, -k); Flow(to, In, k); };
        }

        int Decade => sim.Date.Year / 10 * 10;

        double[] Get(Dictionary<(int, int), double[]> d, int p, int len)
        {
            var key = (region[p], Decade);
            if (!d.TryGetValue(key, out var v)) d[key] = v = new double[len];
            return v;
        }

        void Flow(int p, int k, double x) => Get(flows, p, N)[k] += x;

        /// <summary>After the tick that ran the month's update.</summary>
        public void Month()
        {
            var D = sim.D;
            bool harvestYear = sim.Date.Month == 1;
            for (int p = 0; p < sim.Map.Count; p++)
            {
                if (sim.Map.Provinces[p].Sea) continue;
                var ps = sim.State.Provinces[p];
                double pop = sim.TotalPop(p);
                var e = Get(extra, p, 6);
                if (seen[p] != Decade) { seen[p] = Decade; e[1] += last[p]; } // the decade's people at its start
                e[0] += pop / 12;
                if (ps.Pops.Count > 0)
                {
                    var j = sim.Jobs(p);
                    double hunger = ps.Hunger;
                    double[] f = Get(flows, p, N);
                    double sum = 0;
                    foreach (var g in ps.Pops)
                    {
                        double rate = sim.PopGrowthRate(p, g);
                        double size = g.Size / (1 + rate / 12); // the people the month's rate acted on
                        var (births, want) = sim.LivingGrowthTerms(p, g);
                        double un = j.UnemployedShare(g.Class), unemployed = un > 0 ? D.GrowthUnemployment * un : 0;
                        double fb = hunger > 0 ? D.FamineFertility * hunger : 0, fd = hunger > 0 ? -sim.FamineDeathRate(g, hunger) : 0;
                        double natural = rate - births - want - unemployed - fb - fd;
                        double m = size / 12;
                        f[Natural] += natural * m; f[Living] += births * m; f[Want] += want * m;
                        f[Unemployed] += unemployed * m; f[FamineBirths] += fb * m; f[FamineDeaths] += fd * m;
                        sum += rate * m;
                    }
                    f[Other] += pop - last[p] - sum - moved[p];
                    if (harvestYear && pop > 0)
                    {
                        e[3] += ps.NormalHarvest / Math.Max(1e-9, sim.FoodNeed(p));
                        e[5] += 1;
                        if (ps.FamineDeathsLastYear > 0 && ps.FamineDeathsLastYear > 1e-4 * pop) e[4] += 1;
                    }
                }
                else Get(flows, p, N)[Other] += pop - last[p] - moved[p];
                e[2] = pop;
                last[p] = pop;
                moved[p] = 0;
            }
        }

        public void Print()
        {
            Console.WriteLine();
            Console.WriteLine("Population account, a year per 1,000 people (regions: the owner's realm type at the start). food: normal");
            Console.WriteLine("harvest a head against the normal ration; famine: share of province-years with deaths of hunger.");
            for (int r = 0; r < regions.Count; r++)
            {
                var keys = flows.Keys.Where(k => k.Region == r).Select(k => k.Decade).Distinct().OrderBy(x => x).ToList();
                if (keys.Count == 0) continue;
                Console.WriteLine($"  {regions[r]}");
                Console.WriteLine("    decade   people  " + string.Join(" ", Names.Select(x => $"{x,8}")) + "     net   food  famine");
                foreach (int d in keys)
                {
                    var f = flows[(r, d)];
                    var e = extra.TryGetValue((r, d), out var x) ? x : new double[6];
                    double py = Math.Max(1e-9, e[0]);
                    double net = f.Sum();
                    Console.WriteLine($"    {d}s {e[1] / 1000,7:F2}M  " + string.Join(" ", f.Select(v => $"{v / py * 1000,8:F1}")) +
                                      $" {net / py * 1000,7:F1} {(e[5] > 0 ? e[3] / e[5] : 0),6:F2} {(e[5] > 0 ? e[4] / e[5] : 0),6:P0}");
                }
            }
        }
    }
}
