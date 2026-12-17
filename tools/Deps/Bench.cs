using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Sim;
using Sim.Data;
using Sim.State;

namespace Deps;

/// <summary>
/// One hot loop both ways: population's monthly pass over every group of people (Economy.cs MonthlyPopulation, the part
/// inside its own loop), on the objects as they are (a list of <see cref="PopGroup"/> per province) and on columns (one
/// array per field, a province's groups a contiguous range). The province-level terms (modifiers, capacity, employment)
/// are computed once beforehand and shared by every version, so the versions differ only in how they reach the groups'
/// fields. The real <c>MonthlyPopulation</c> is timed too, for scale.
/// </summary>
public static class Bench
{
    // the columns: a province's groups are rows Start[p] .. Start[p+1]-1
    sealed class Columns
    {
        public int[] Start = [], Class = [], Culture = [], Religion = [];
        public double[] Size = [], Satisfaction = [];
        public double[] FamineDeaths = [];
    }

    // the terms the real loop computes per province before its inner loop, shared by every version
    sealed class Terms
    {
        public double[] GrowthMod = [], Capacity = [], Total = [], Hunger = [];
        public double[,] Unemployed = new double[0, 0];
        public int[] Owner = [];
        public int[] CountryCulture = [], CountryReligion = [];
        public double[] ClassGrowth = [], ClassFamine = [];
        public double Base, GrowthUnemployment, FamineFertility, FamineMortality, Drift, SatBase;
    }

    public static int Run(string root, string[] args)
    {
        string world = Opt(args, "--world") ?? "globe";
        ulong seed = ulong.Parse(Opt(args, "--seed") ?? "1");
        int reps = int.Parse(Opt(args, "--reps") ?? "200");
        var winfo = world is { Length: > 0 } and not "default" ? WorldInfo.Find(root, world) : null;
        var sw = Stopwatch.StartNew();
        var data = GameData.Load(new LayeredDataSource(Path.Combine(root, "data"), new List<ModInfo>(), winfo), []);
        var sim = Simulation.NewGame(data, seed);
        Console.WriteLine($"{world}: new game in {sw.Elapsed.TotalSeconds:F1} s; {sim.State.Provinces.Length} provinces, " +
                          $"{sim.State.Provinces.Sum(p => p.Pops.Count)} groups, {sim.State.Countries.Count} countries");

        var t = TermsOf(sim);
        var termTimes = new List<double>();
        for (int r = 0; r < 10; r++) { long t0 = Stopwatch.GetTimestamp(); TermsOf(sim); termTimes.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds); }
        termTimes.Sort();
        Console.WriteLine($"the province terms alone (ProvinceMod, PopCapacity, TotalPop, Jobs for every province): median {termTimes[5]:F1} ms");
        var cols = ColumnsOf(sim.State);
        var check = new Access(["PopGroup.Size", "PopGroup.Satisfaction", "ProvinceState.FamineDeaths"],
                               ["PopGroup.Class", "PopGroup.Culture", "PopGroup.Religion", "Pops.Start"]);

        // equal results first: one pass each way from the same start
        var a = Clone(sim);
        var c = ColumnsOf(a);
        double fa = Objects(a, t), fc = ColumnsPass(c, t);
        double maxDiff = 0;
        for (int p = 0, r = 0; p < a.Provinces.Length; p++)
            foreach (var g in a.Provinces[p].Pops) { maxDiff = Math.Max(maxDiff, Math.Abs(g.Size - c.Size[r]) + Math.Abs(g.Satisfaction - c.Satisfaction[r])); r++; }
        Console.WriteLine($"same results: famine sums {fa:R} vs {fc:R}; largest difference in a group {maxDiff:G3}");

        var versions = new (string Name, Func<double> Pass)[]
        {
            ("objects (today: a list of groups per province)", () => Objects(sim.State, t)),
            ("columns (an array per field)", () => ColumnsPass(cols, t)),
            ("columns through a declared handle (checked once a pass)", () => HandlePass(cols, t, check)),
            ("columns, every access checked against the declaration", () => CheckedPass(cols, t, check)),
            ("columns, in parallel by province chunks", () => ParallelPass(cols, t)),
            ("objects copied to columns, the pass, copied back", () => GatherScatter(sim.State, t)),
        };
        var times = versions.Select(_ => new List<double>()).ToArray();
        for (int w = 0; w < 5; w++) foreach (var v in versions) v.Pass(); // warm up
        for (int r = 0; r < reps; r++)
            for (int i = 0; i < versions.Length; i++)
            {
                int k = (i + r) % versions.Length; // rotate the order
                long t0 = Stopwatch.GetTimestamp();
                versions[k].Pass();
                times[k].Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
            }
        Console.WriteLine();
        Console.WriteLine($"| version | median ms a pass | 10th–90th percentile |");
        Console.WriteLine($"|---|---:|---:|");
        for (int i = 0; i < versions.Length; i++)
        {
            var s = times[i].OrderBy(x => x).ToList();
            Console.WriteLine($"| {versions[i].Name} | {s[s.Count / 2]:F3} | {s[s.Count / 10]:F3}–{s[s.Count * 9 / 10]:F3} |");
        }

        // the real pass, for scale (it changes the state: run it on the copy)
        var real = typeof(Simulation).GetMethod("MonthlyPopulation", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var realTimes = new List<double>();
        for (int r = 0; r < Math.Max(10, reps / 10); r++)
        {
            long t0 = Stopwatch.GetTimestamp();
            real.Invoke(sim, null);
            realTimes.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
        }
        realTimes.Sort();
        Console.WriteLine($"| the real MonthlyPopulation (helpers included) | {realTimes[realTimes.Count / 2]:F3} | {realTimes[realTimes.Count / 10]:F3}–{realTimes[realTimes.Count * 9 / 10]:F3} |");
        return 0;
    }

    static string? Opt(string[] args, string name)
    {
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    static GameState Clone(Simulation sim) => SaveGame.Load(sim.Data, SaveGame.Serialize(sim), out _).State;

    static Terms TermsOf(Simulation sim)
    {
        var s = sim.State; var d = sim.Data;
        int n = s.Provinces.Length, classes = d.PopClasses.Count;
        var t = new Terms
        {
            GrowthMod = new double[n], Capacity = new double[n], Total = new double[n], Hunger = new double[n],
            Unemployed = new double[n, classes], Owner = new int[n],
            CountryCulture = s.Countries.Select(c => c.PrimaryCulture).ToArray(),
            CountryReligion = s.Countries.Select(c => c.Religion).ToArray(),
            ClassGrowth = d.PopClasses.All.Select(c => c.Growth).ToArray(),
            ClassFamine = d.PopClasses.All.Select(c => c.FamineVulnerability).ToArray(),
            Base = d.Defines.BasePopGrowth, GrowthUnemployment = d.Defines.GrowthUnemployment,
            FamineFertility = d.Defines.FamineFertility, FamineMortality = d.Defines.FamineMortality,
            Drift = d.Defines.SatisfactionDrift, SatBase = d.Defines.SatisfactionBase,
        };
        var rnd = new Random(1);
        for (int p = 0; p < n; p++)
        {
            var ps = s.Provinces[p];
            t.Owner[p] = ps.Owner;
            t.GrowthMod[p] = sim.ProvinceMod(p, ModKeys.PopGrowth);
            t.Capacity[p] = sim.PopCapacity(p);
            t.Total[p] = sim.TotalPop(p);
            // a hungry province in ten, so the famine branch is exercised as in a bad year
            t.Hunger[p] = rnd.Next(10) == 0 ? 0.3 : ps.Hunger;
            var jobs = sim.Jobs(p);
            for (int k = 0; k < classes; k++) t.Unemployed[p, k] = jobs.UnemployedShare(k);
        }
        return t;
    }

    static Columns ColumnsOf(GameState s)
    {
        int n = s.Provinces.Length, rows = s.Provinces.Sum(p => p.Pops.Count);
        var c = new Columns
        {
            Start = new int[n + 1], Class = new int[rows], Culture = new int[rows], Religion = new int[rows],
            Size = new double[rows], Satisfaction = new double[rows], FamineDeaths = new double[n],
        };
        int r = 0;
        for (int p = 0; p < n; p++)
        {
            c.Start[p] = r;
            c.FamineDeaths[p] = s.Provinces[p].FamineDeaths;
            foreach (var g in s.Provinces[p].Pops)
            {
                c.Class[r] = g.Class; c.Culture[r] = g.Culture; c.Religion[r] = g.Religion;
                c.Size[r] = g.Size; c.Satisfaction[r] = g.Satisfaction; r++;
            }
        }
        c.Start[n] = r;
        return c;
    }

    // the per-group arithmetic, the same in every version
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static double Rate(Terms t, int p, int cls, double hunger, out double famine)
    {
        double rate = t.Base + t.ClassGrowth[cls] + t.GrowthMod[p];
        double crowd = t.Capacity[p] > 0 ? 1 - t.Total[p] / t.Capacity[p] : -1;
        if (rate > 0) rate *= crowd;
        double un = t.Unemployed[p, cls];
        if (un > 0 && t.GrowthUnemployment != 0) rate += t.GrowthUnemployment * un;
        famine = hunger > 0 ? t.FamineMortality * t.ClassFamine[cls] * hunger * hunger : 0;
        if (hunger > 0) rate += t.FamineFertility * hunger - famine;
        return rate;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static double Target(Terms t, int owner, int culture, int religion, double un) =>
        t.SatBase + (culture == t.CountryCulture[owner] ? 0.1 : -0.05) + (religion == t.CountryReligion[owner] ? 0.1 : -0.1) - 0.2 * un;

    static double Objects(GameState s, Terms t)
    {
        double total = 0;
        var provinces = s.Provinces;
        for (int p = 0; p < provinces.Length; p++)
        {
            var ps = provinces[p];
            if (ps.Pops.Count == 0) continue;
            double hunger = t.Hunger[p];
            int owner = t.Owner[p];
            foreach (var g in ps.Pops)
            {
                double rate = Rate(t, p, g.Class, hunger, out double famine);
                if (hunger > 0) { double dead = g.Size * famine / 12.0; ps.FamineDeaths += dead; total += dead; }
                g.Size += g.Size * rate / 12.0 * 1e-9; // scaled: repeated passes must not grow the people away
                if (owner >= 0) g.Satisfaction += (Target(t, owner, g.Culture, g.Religion, t.Unemployed[p, g.Class]) - g.Satisfaction) * t.Drift;
            }
        }
        return total;
    }

    static double ColumnsPass(Columns c, Terms t) => Range(c.Start, c.Class, c.Culture, c.Religion, c.Size, c.Satisfaction, c.FamineDeaths, t, 0, c.Start.Length - 1);

    static double Range(int[] start, int[] cls, int[] cul, int[] rel, double[] size, double[] sat, double[] famineDeaths, Terms t, int p0, int p1)
    {
        double total = 0;
        for (int p = p0; p < p1; p++)
        {
            int r0 = start[p], r1 = start[p + 1];
            if (r0 == r1) continue;
            double hunger = t.Hunger[p];
            int owner = t.Owner[p];
            for (int r = r0; r < r1; r++)
            {
                int k = cls[r];
                double rate = Rate(t, p, k, hunger, out double famine);
                if (hunger > 0) { double dead = size[r] * famine / 12.0; famineDeaths[p] += dead; total += dead; }
                size[r] += size[r] * rate / 12.0 * 1e-9;
                if (owner >= 0) sat[r] += (Target(t, owner, cul[r], rel[r], t.Unemployed[p, k]) - sat[r]) * t.Drift;
            }
        }
        return total;
    }

    /// <summary>A step's declared access, checked when it asks for a column (once a pass) or at every access.</summary>
    sealed class Access(string[] writes, string[] reads)
    {
        readonly HashSet<string> w = [.. writes], r = [.. reads, .. writes];
        public T[] Write<T>(string key, T[] col) => w.Contains(key) ? col : throw new InvalidOperationException(key);
        public T[] Read<T>(string key, T[] col) => r.Contains(key) ? col : throw new InvalidOperationException(key);
        public readonly bool[] Mask = [true, true, true, true, true, true];
    }

    static double HandlePass(Columns c, Terms t, Access a) =>
        Range(a.Read("Pops.Start", c.Start),
              a.Read("PopGroup.Class", c.Class), a.Read("PopGroup.Culture", c.Culture), a.Read("PopGroup.Religion", c.Religion),
              a.Write("PopGroup.Size", c.Size), a.Write("PopGroup.Satisfaction", c.Satisfaction),
              a.Write("ProvinceState.FamineDeaths", c.FamineDeaths), t, 0, c.Start.Length - 1);

    // a column whose every element access asks whether the running step may (a lock table consulted per access)
    [MethodImpl(MethodImplOptions.NoInlining)]
    static ref T At<T>(Access a, int col, T[] arr, int i)
    {
        if (!a.Mask[col]) throw new InvalidOperationException();
        return ref arr[i];
    }

    static double CheckedPass(Columns c, Terms t, Access a)
    {
        double total = 0;
        int n = c.Start.Length - 1;
        for (int p = 0; p < n; p++)
        {
            int r0 = c.Start[p], r1 = c.Start[p + 1];
            if (r0 == r1) continue;
            double hunger = t.Hunger[p];
            int owner = t.Owner[p];
            for (int r = r0; r < r1; r++)
            {
                int k = At(a, 0, c.Class, r);
                double rate = Rate(t, p, k, hunger, out double famine);
                ref double size = ref At(a, 3, c.Size, r);
                if (hunger > 0) { double dead = size * famine / 12.0; At(a, 5, c.FamineDeaths, p) += dead; total += dead; }
                size += size * rate / 12.0 * 1e-9;
                if (owner >= 0)
                {
                    ref double sat = ref At(a, 4, c.Satisfaction, r);
                    sat += (Target(t, owner, At(a, 1, c.Culture, r), At(a, 2, c.Religion, r), t.Unemployed[p, k]) - sat) * t.Drift;
                }
            }
        }
        return total;
    }

    static double ParallelPass(Columns c, Terms t)
    {
        int n = c.Start.Length - 1, chunks = Math.Min(Environment.ProcessorCount, 16);
        var sums = new double[chunks];
        Parallel.For(0, chunks, k =>
        {
            int p0 = (int)((long)n * k / chunks), p1 = (int)((long)n * (k + 1) / chunks);
            sums[k] = Range(c.Start, c.Class, c.Culture, c.Religion, c.Size, c.Satisfaction, c.FamineDeaths, t, p0, p1);
        });
        double total = 0;
        foreach (var x in sums) total += x; // in chunk order: the same bits for a given chunk count, not the serial sum's
        return total;
    }

    static double GatherScatter(GameState s, Terms t)
    {
        var c = ColumnsOf(s);
        double total = ColumnsPass(c, t);
        for (int p = 0, r = 0; p < s.Provinces.Length; p++)
        {
            s.Provinces[p].FamineDeaths = c.FamineDeaths[p];
            foreach (var g in s.Provinces[p].Pops) { g.Size = c.Size[r]; g.Satisfaction = c.Satisfaction[r]; r++; }
        }
        return total;
    }
}
