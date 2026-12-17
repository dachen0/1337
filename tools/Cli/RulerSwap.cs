using System.Globalization;
using System.Reflection;
using System.Text;
using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// The ruler-swap experiment (docs/design/structures.md, "Calibration"; great-man audit): how much of the variance in
/// war onset, war outcome, revenue and territory is explained by the ruler's person and how much by the realm's
/// structure. For each seed, replicate 0 plays the world as it is; each other replicate deals the persons of the
/// first rulers (their skills and traits) out among the realms at random (a permutation drawn outside the game's
/// random stream), so a realm keeps its position and gets another man. Over the horizon each realm's outcomes are
/// measured; the variance splits into the realm's (its mean over replicates), the ruler's (what his skills and
/// ambition explain of the rest, adjusted R²) and chance.
/// Uses only state and public calls that predate the structures work, so the same file measures the code before it.
/// </summary>
static class RulerSwap
{
    sealed record Person(int[] Skills, List<string> Traits);

    sealed class Outcome
    {
        public int Realm;
        public string Type = "";
        public double ZGov, ZLead, ZState, Ambition;
        public double Wars, Net, Revenue = double.NaN, Territory;
    }

    public static int Run(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        var seeds = (opts.TryGetValue("seeds", out var ss) ? ss : "1,2").Split(',').Select(int.Parse).ToList();
        int reps = opts.TryGetValue("replicates", out var rr) ? int.Parse(rr) : 6;
        int years = opts.TryGetValue("years", out var yy) ? int.Parse(yy) : 20;
        int parallel = opts.TryGetValue("parallel", out var pp) ? int.Parse(pp) : Math.Min(Environment.ProcessorCount, seeds.Count * reps);
        Console.WriteLine($"Ruler swap: seeds {string.Join(",", seeds)}, {reps} replicates each (replicate 0 as dealt), {years} years");
        var jobs = seeds.SelectMany(s => Enumerable.Range(0, reps).Select(k => (Seed: s, Rep: k))).ToArray();
        var results = new List<Outcome>[jobs.Length];
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Parallel.For(0, jobs.Length, new ParallelOptions { MaxDegreeOfParallelism = parallel }, j =>
        {
            results[j] = RunOne(data, jobs[j].Seed, jobs[j].Rep, years);
        });
        Console.WriteLine($"  {jobs.Length} runs in {sw.Elapsed.TotalSeconds:F0} s");
        var sb = new StringBuilder();
        foreach (int seed in seeds)
        {
            var rows = new List<(int Rep, Outcome O)>();
            for (int j = 0; j < jobs.Length; j++)
                if (jobs[j].Seed == seed) rows.AddRange(results[j].Select(o => (jobs[j].Rep, o)));
            Analyse(sb, $"seed {seed}", rows);
        }
        var all = new List<(int, Outcome)>();
        for (int j = 0; j < jobs.Length; j++)
            all.AddRange(results[j].Select(o => (jobs[j].Rep, new Outcome
            {
                Realm = jobs[j].Seed * 100000 + o.Realm, Type = o.Type, ZGov = o.ZGov, ZLead = o.ZLead, ZState = o.ZState, Ambition = o.Ambition,
                Wars = o.Wars, Net = o.Net, Revenue = o.Revenue, Territory = o.Territory,
            })));
        Analyse(sb, "all seeds", all);
        Console.Write(sb.ToString());
        if (opts.TryGetValue("out", out var path)) File.WriteAllText(path, sb.ToString());
        return 0;
    }

    static List<Outcome> RunOne(GameData data, int seed, int rep, int years)
    {
        var sim = Simulation.NewGame(data, (ulong)seed);
        var st = sim.State;
        int n = st.Countries.Count;
        // The first rulers (adults ruling in their own right).
        var realms = new List<int>();
        for (int c = 0; c < n; c++)
            if (st.Countries[c].Alive && !st.Countries[c].Minority && sim.RulerOf(c) != null) realms.Add(c);
        var persons = realms.Select(c => new Person((int[])sim.RulerOf(c)!.Skills.Clone(), sim.RulerOf(c)!.Traits.ToList())).ToList();
        var dealt = Enumerable.Range(0, realms.Count).ToArray();
        if (rep > 0)
        {
            var rng = new Random(seed * 7919 + rep);
            for (int i = dealt.Length - 1; i > 0; i--) { int k = rng.Next(i + 1); (dealt[i], dealt[k]) = (dealt[k], dealt[i]); }
            for (int i = 0; i < realms.Count; i++)
            {
                var ruler = sim.RulerOf(realms[i])!;
                var p = persons[dealt[i]];
                ruler.Skills = (int[])p.Skills.Clone();
                ruler.Traits = p.Traits.ToList();
            }
            // The ruler's modifiers are cached by a version the game bumps when a ruler's traits change.
            var f = typeof(Simulation).GetField("rulerVersion", BindingFlags.Instance | BindingFlags.NonPublic);
            if (f != null) f.SetValue(sim, (int)f.GetValue(sim)! + 1);
            sim.CharacterVersion++;
        }
        var outcomes = new List<Outcome>();
        var index = new Dictionary<int, Outcome>();
        double mean = sim.CR.Generation.SkillMean, spread = Math.Max(0.1, sim.CR.Generation.SkillSpread);
        for (int i = 0; i < realms.Count; i++)
        {
            var ruler = sim.RulerOf(realms[i])!;
            double amb = ruler.Traits.Contains("ambitious") ? 1 : ruler.Traits.Contains("content") ? -1 : 0;
            var o = new Outcome
            {
                Realm = realms[i],
                Type = RealmTypeName(sim, realms[i]),
                ZGov = (sim.SkillOf(ruler, Skill.Governance) - mean) / spread,
                ZLead = (sim.SkillOf(ruler, Skill.Leadership) - mean) / spread,
                ZState = (sim.SkillOf(ruler, Skill.Statecraft) - mean) / spread,
                Ambition = amb,
            };
            outcomes.Add(o);
            index[realms[i]] = o;
        }
        var startProvinces = realms.ToDictionary(c => c, c => sim.ProvincesOf(c).Count);
        var firstIncome = new Dictionary<int, double>();
        var lastIncome = realms.ToDictionary(c => c, _ => 0.0);
        int lastYears = Math.Min(3, years);
        var seenWars = new HashSet<int>(st.Wars.Select(w => w.Id));
        for (int day = 0; day < years * 365; day++)
        {
            sim.Tick();
            foreach (var w in st.Wars)
                if (seenWars.Add(w.Id) && index.TryGetValue(w.Attacker, out var o)) o.Wars++;
            if (sim.Date.IsFirstOfMonth && day < 366)
                foreach (int c in realms) firstIncome[c] = firstIncome.GetValueOrDefault(c) + Math.Max(0, st.Countries[c].LastIncome) / 12;
            if (sim.Date.IsFirstOfMonth && day >= (years - lastYears) * 365)
                foreach (int c in realms) lastIncome[c] += Math.Max(0, st.Countries[c].LastIncome) / (12.0 * lastYears);
        }
        foreach (var pw in st.Diplomacy.History)
        {
            if (index.TryGetValue(pw.Attacker, out var a))
                a.Net += pw.Outcome == WarResult.AttackersWon ? 1 : pw.Outcome == WarResult.DefendersWon ? -1 : 0;
            if (index.TryGetValue(pw.Defender, out var d))
                d.Net += pw.Outcome == WarResult.DefendersWon ? 1 : pw.Outcome == WarResult.AttackersWon ? -1 : 0;
        }
        foreach (int c in realms)
        {
            var o = index[c];
            int end = st.Countries[c].Alive ? sim.ProvincesOf(c).Count : 0;
            o.Territory = Math.Log((end + 0.5) / (startProvinces[c] + 0.5));
            if (st.Countries[c].Alive && firstIncome.GetValueOrDefault(c) > 0 && lastIncome[c] > 0)
                o.Revenue = Math.Log(lastIncome[c] / firstIncome[c]);
        }
        return outcomes;
    }

    static string RealmTypeName(Simulation sim, int c)
    {
        // The realm's type id (State.Realm), if the realm layer is present.
        var realm = typeof(GameState).GetField("Realm")?.GetValue(sim.State);
        if (realm == null) return "";
        var list = realm.GetType().GetField("Countries")?.GetValue(realm) as System.Collections.IList;
        if (list == null || c >= list.Count) return "";
        return list[c]!.GetType().GetField("Type")?.GetValue(list[c]) as string ?? "";
    }

    static void Analyse(StringBuilder sb, string title, List<(int Rep, Outcome O)> rows)
    {
        sb.AppendLine($"\n{title}: {rows.Select(r => r.O.Realm).Distinct().Count()} realms × {rows.Select(r => r.Rep).Distinct().Count()} replicates");
        sb.AppendLine("  outcome                     structure   ruler   chance   (share of variance)   per +1 SD governance / leadership / statecraft, ambitious");
        Row(sb, "wars declared", rows, o => o.Wars, "F2", "wars");
        Row(sb, "wars won − lost", rows, o => o.Net, "F2", "");
        Row(sb, "log revenue change", rows, o => o.Revenue, "P1", "");
        Row(sb, "log territory change", rows, o => o.Territory, "P1", "");
        foreach (var type in rows.Select(r => r.O.Type).Where(t => t.Length > 0).Distinct().OrderBy(t => t))
        {
            var sub = rows.Where(r => r.O.Type == type).ToList();
            var (beta, _, nn) = Fit(sub.Where(r => !double.IsNaN(r.O.Revenue)).ToList(), o => o.Revenue);
            var (bt, _, _) = Fit(sub, o => o.Territory);
            if (beta != null && bt != null)
                sb.AppendLine($"    {type,-14} n={nn,4}: revenue per +1 SD governance {beta[1]:P1}; territory per +1 SD leadership {bt[2]:P1}, ambitious {bt[4]:P1}");
        }
    }

    static void Row(StringBuilder sb, string label, List<(int Rep, Outcome O)> rows, Func<Outcome, double> y, string fmt, string unit)
    {
        var ok = rows.Where(r => !double.IsNaN(y(r.O))).ToList();
        if (ok.Count < 10) { sb.AppendLine($"  {label,-26} too few"); return; }
        double mean = ok.Average(r => y(r.O));
        double total = ok.Sum(r => Sq(y(r.O) - mean)) / (ok.Count - 1);
        if (total <= 0) { sb.AppendLine($"  {label,-26} no variance"); return; }
        // Structure: the variance of the realms' means over replicates, less the part chance leaves in a mean of K.
        var byRealm = ok.GroupBy(r => r.O.Realm).Where(g => g.Count() >= 2).ToList();
        double within = 0; int dfw = 0;
        var realmMean = new Dictionary<int, double>();
        foreach (var g in byRealm)
        {
            double m = g.Average(r => y(r.O));
            realmMean[g.Key] = m;
            within += g.Sum(r => Sq(y(r.O) - m));
            dfw += g.Count() - 1;
        }
        double sigma2 = dfw > 0 ? within / dfw : 0;
        double k = byRealm.Count > 0 ? byRealm.Average(g => g.Count()) : 1;
        double between = byRealm.Count > 1 ? byRealm.Sum(g => Sq(realmMean[g.Key] - byRealm.Average(h => realmMean[h.Key]))) / (byRealm.Count - 1) : 0;
        double structure = Math.Max(0, between - sigma2 / k) / total;
        // Ruler: what the person's qualities explain of the residual within realms (adjusted R²).
        var resid = ok.Where(r => realmMean.ContainsKey(r.O.Realm)).Select(r => (r.Rep, O: r.O, R: y(r.O) - realmMean[r.O.Realm])).ToList();
        var (beta, r2, n) = Fit(resid.Select(r => (r.Rep, r.O)).ToList(), o => y(o) - realmMean[o.Realm]);
        double ruler = beta != null ? Math.Max(0, r2) * (sigma2 * (k - 1) / k) / total : 0;
        double chance = Math.Max(0, 1 - structure - ruler);
        string slopes = beta == null ? "" : string.Join(" / ", new[] { beta[1], beta[2], beta[3] }.Select(b => b.ToString(fmt, CultureInfo.InvariantCulture))) +
                                           $", {beta[4].ToString(fmt, CultureInfo.InvariantCulture)}";
        sb.AppendLine($"  {label,-26} {structure,9:P1} {ruler,7:P1} {chance,8:P1}    (mean {mean.ToString(fmt == "P1" ? "F3" : "F2", CultureInfo.InvariantCulture)}{(unit.Length > 0 ? " " + unit : "")}, sd {Math.Sqrt(total):F3})   {slopes}");
    }

    static double Sq(double x) => x * x;

    /// <summary>OLS of y on [1, zGov, zLead, zState, ambition]; returns the coefficients, adjusted R² and n.</summary>
    static (double[]? Beta, double AdjR2, int N) Fit(List<(int Rep, Outcome O)> rows, Func<Outcome, double> y)
    {
        var xs = rows.Select(r => new[] { 1, r.O.ZGov, r.O.ZLead, r.O.ZState, r.O.Ambition }).ToList();
        var ys = rows.Select(r => y(r.O)).ToList();
        int n = xs.Count, p = 5;
        if (n <= p + 2) return (null, 0, n);
        var a = new double[p, p + 1];
        for (int i = 0; i < n; i++)
            for (int r = 0; r < p; r++)
            {
                for (int c = 0; c < p; c++) a[r, c] += xs[i][r] * xs[i][c];
                a[r, p] += xs[i][r] * ys[i];
            }
        // Gaussian elimination with partial pivoting.
        for (int col = 0; col < p; col++)
        {
            int piv = col;
            for (int r = col + 1; r < p; r++) if (Math.Abs(a[r, col]) > Math.Abs(a[piv, col])) piv = r;
            if (Math.Abs(a[piv, col]) < 1e-12) return (null, 0, n);
            for (int c = 0; c <= p; c++) (a[col, c], a[piv, c]) = (a[piv, c], a[col, c]);
            for (int r = 0; r < p; r++)
            {
                if (r == col) continue;
                double f = a[r, col] / a[col, col];
                for (int c = col; c <= p; c++) a[r, c] -= f * a[col, c];
            }
        }
        var beta = new double[p];
        for (int r = 0; r < p; r++) beta[r] = a[r, p] / a[r, r];
        double my = ys.Average(), ssTot = 0, ssRes = 0;
        for (int i = 0; i < n; i++)
        {
            double fit = 0;
            for (int c = 0; c < p; c++) fit += beta[c] * xs[i][c];
            ssRes += Sq(ys[i] - fit);
            ssTot += Sq(ys[i] - my);
        }
        double r2 = ssTot > 0 ? 1 - ssRes / ssTot : 0;
        double adj = 1 - (1 - r2) * (n - 1) / (n - p);
        return (beta, adj, n);
    }
}
