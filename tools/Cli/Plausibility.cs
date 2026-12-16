using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Sim;
using Sim.Data;
using Sim.Stats;

/// <summary>
/// <c>p1337 plausibility</c>: AI-only games on several seeds, measured by the read-only collectors in sim/Stats and
/// compared with the research targets in data/plausibility/ (docs/plausibility.md).
/// </summary>
static class Plausibility
{
    public const string Usage =
        "plausibility [--years 100] [--seeds 1,2,3,4] [--out report.md] [--json report.json] [--parallel N] [--strict] [--determinism [--seed N]]";

    public static int Run(Dictionary<string, string> opts, Func<GameData> loadData)
    {
        var sw = Stopwatch.StartNew();
        var data = loadData();
        var errors = new List<string>();
        var targets = PlausibilityTargets.Load(data.Source, errors);
        if (errors.Count > 0) throw new DataException(errors);
        Console.Error.WriteLine($"Data loaded in {sw.Elapsed.TotalSeconds:F1}s; {targets.Targets.Count} targets from {string.Join(", ", targets.Files)}");

        if (opts.ContainsKey("determinism")) return Determinism(opts, data, targets);

        int years = Int(opts, "years", 100);
        var seeds = (opts.TryGetValue("seeds", out var s) ? s : "1,2,3,4")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(ulong.Parse).ToList();
        int parallel = Math.Clamp(Int(opts, "parallel", Math.Min(seeds.Count, Environment.ProcessorCount)), 1, Math.Max(1, seeds.Count));
        var results = RunSeeds(data, targets.Settings, seeds, years * 365, parallel);
        double seconds = sw.Elapsed.TotalSeconds;

        var report = new Report(data, targets, results, years, parallel, seconds);
        string md = report.Markdown();
        Console.WriteLine(md);
        if (opts.TryGetValue("out", out var outPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
            File.WriteAllText(outPath, md);
            Console.Error.WriteLine($"Report written to {outPath}");
        }
        if (opts.TryGetValue("json", out var jsonPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(jsonPath))!);
            File.WriteAllText(jsonPath, report.Json());
            Console.Error.WriteLine($"JSON written to {jsonPath}");
        }
        if (opts.ContainsKey("strict"))
        {
            var failed = report.Rows.Where(r => r.Target.Confidence == "high" && r.Verdict is Verdict.Low or Verdict.High).ToList();
            if (failed.Count > 0)
            {
                Console.Error.WriteLine($"--strict: {failed.Count} high-confidence metric(s) out of range: {string.Join(", ", failed.Select(f => f.Target.Id))}");
                return 1;
            }
        }
        return 0;
    }

    static int Int(Dictionary<string, string> opts, string key, int def) => opts.TryGetValue(key, out var v) ? int.Parse(v, CultureInfo.InvariantCulture) : def;

    /// <summary>Each seed gets its own simulation and collectors; the static data is shared read-only.</summary>
    static List<StatsResult> RunSeeds(GameData data, StatsSettings settings, List<ulong> seeds, int days, int parallel)
    {
        var results = new StatsResult[seeds.Count];
        var lockObj = new object();
        Parallel.For(0, seeds.Count, new ParallelOptions { MaxDegreeOfParallelism = parallel }, i =>
        {
            ulong seed = seeds[i];
            var sw = Stopwatch.StartNew();
            var sim = Simulation.NewGame(data, seed);
            int startYear = sim.Date.Year;
            results[i] = StatsObserver.Run(sim, days, StatsCollectors.Default(), settings, seed, parallel > 1,
                year =>
                {
                    if ((year - startYear) % 10 != 0) return;
                    lock (lockObj) Console.Error.WriteLine($"  seed {seed}: {year} ({sw.Elapsed.TotalSeconds:F0}s)");
                });
            lock (lockObj) Console.Error.WriteLine($"  seed {seed}: done in {sw.Elapsed.TotalSeconds:F1}s, state hash {results[i].StateHash}");
        });
        return results.ToList();
    }

    // ------------------------------------------------------------------ determinism

    /// <summary>
    /// The same seed four ways: plain, plain again, with a save and load in the middle, and with the collectors
    /// attached. The last three run in parallel on the shared static data, so a difference also exposes shared
    /// mutable state between simulations. All four state hashes must match.
    /// </summary>
    static int Determinism(Dictionary<string, string> opts, GameData data, PlausibilityTargets targets)
    {
        ulong seed = (ulong)Int(opts, "seed", 1);
        int years = Int(opts, "years", 20);
        int days = years * 365, half = days / 2;
        Console.WriteLine($"Determinism check: seed {seed}, {years} years ({days} days); save and load after {half} days.");

        string Plain()
        {
            var sim = Simulation.NewGame(data, seed);
            for (int i = 0; i < days; i++) sim.Tick();
            return SaveGame.StateHash(sim.State);
        }

        var notes = new List<string>();
        string SaveLoad()
        {
            var sim = Simulation.NewGame(data, seed);
            for (int i = 0; i < half; i++) sim.Tick();
            string before = SaveGame.StateHash(sim.State);
            var json = SaveGame.Serialize(sim);
            var loaded = SaveGame.Load(data, json, out var warnings);
            string after = SaveGame.StateHash(loaded.State);
            lock (notes)
            {
                notes.Add($"save at day {half}: {json.Length / 1024} KiB; hash before save {before}, after load {after}" +
                          (before == after ? "" : "  MISMATCH") + (warnings.Count > 0 ? $"; warnings: {string.Join("; ", warnings)}" : ""));
            }
            for (int i = half; i < days; i++) loaded.Tick();
            return SaveGame.StateHash(loaded.State);
        }

        string WithCollectors()
        {
            var sim = Simulation.NewGame(data, seed);
            return StatsObserver.Run(sim, days, StatsCollectors.Default(), targets.Settings, seed, parallel: true).StateHash;
        }

        var sw = Stopwatch.StartNew();
        string a = Plain();
        Console.WriteLine($"  {"plain run:",-30}{a}  ({sw.Elapsed.TotalSeconds:F1}s)");
        var tasks = new (string Name, Func<string> Run)[]
        {
            ("plain run again (parallel)", Plain),
            ("save and load in the middle", SaveLoad),
            ("with the collectors", WithCollectors),
        };
        var hashes = new string[tasks.Length];
        Parallel.For(0, tasks.Length, i => hashes[i] = tasks[i].Run());
        bool ok = true;
        for (int i = 0; i < tasks.Length; i++)
        {
            bool same = hashes[i] == a;
            ok &= same;
            Console.WriteLine($"  {tasks[i].Name + ":",-30}{hashes[i]}  {(same ? "same" : "DIFFERENT")}");
        }
        foreach (var n in notes)
        {
            Console.WriteLine($"  {n}");
            if (n.Contains("MISMATCH")) ok = false;
        }
        Console.WriteLine(ok ? $"Deterministic ({sw.Elapsed.TotalSeconds:F1}s)." : "NOT deterministic: see the differing hashes above.");
        return ok ? 0 : 1;
    }

    // ------------------------------------------------------------------ report

    sealed class Row
    {
        public TargetDef Target = null!;
        public double?[] Values = Array.Empty<double?>();
        public double? Mean;
        public Verdict Verdict;
        public double? Deviation;
        public string? Note;
    }

    sealed class Report
    {
        readonly GameData data;
        readonly PlausibilityTargets targets;
        readonly List<StatsResult> results;
        readonly int years, parallel;
        readonly double seconds;
        public readonly List<Row> Rows = new();
        readonly List<string> extraIds;

        public Report(GameData data, PlausibilityTargets targets, List<StatsResult> results, int years, int parallel, double seconds)
        {
            this.data = data;
            this.targets = targets;
            this.results = results;
            this.years = years;
            this.parallel = parallel;
            this.seconds = seconds;
            foreach (var t in targets.Targets) Rows.Add(MakeRow(t));
            var known = new HashSet<string>(targets.Targets.Select(t => t.Id));
            extraIds = results.SelectMany(r => r.Metrics.Keys).Distinct().Where(id => !known.Contains(id)).OrderBy(id => id, StringComparer.Ordinal).ToList();
        }

        Row MakeRow(TargetDef t)
        {
            var row = new Row { Target = t, Values = new double?[results.Count] };
            bool reported = false, notMeasured = false;
            for (int i = 0; i < results.Count; i++)
            {
                if (!results[i].Metrics.TryGetValue(t.Id, out var m)) continue;
                reported = true;
                if (m.NotMeasured) notMeasured = true;
                row.Values[i] = m.Value;
                row.Note ??= m.Note;
            }
            var vals = row.Values.Where(v => v.HasValue).Select(v => v!.Value).ToList();
            row.Mean = vals.Count > 0 ? vals.Average() : null;
            row.Verdict = PlausibilityTargets.Judge(t, row.Mean, reported, notMeasured);
            if (row.Mean is double mean && row.Verdict is Verdict.Low or Verdict.High) row.Deviation = PlausibilityTargets.Deviation(t, mean);
            if (!reported) row.Note = t.Needs != null ? "needs " + t.Needs : "no collector reports this metric yet";
            return row;
        }

        static bool IsShare(string unit) => unit == "share";

        static string Num(double v)
        {
            double a = Math.Abs(v);
            if (a == 0) return "0";
            if (a >= 10000) return v.ToString("N0", CultureInfo.InvariantCulture);
            if (a >= 100) return v.ToString("F0", CultureInfo.InvariantCulture);
            if (a >= 10) return v.ToString("F1", CultureInfo.InvariantCulture);
            if (a >= 1) return v.ToString("F2", CultureInfo.InvariantCulture);
            return v.ToString("G3", CultureInfo.InvariantCulture);
        }

        static string Fmt(double? v, string unit)
        {
            if (v is not double x) return "–";
            if (!IsShare(unit)) return Num(x);
            double pct = x * 100, a = Math.Abs(pct);
            return (a == 0 ? "0" : a < 0.1 ? pct.ToString("F3", CultureInfo.InvariantCulture) : a < 1 ? pct.ToString("F2", CultureInfo.InvariantCulture)
                : pct.ToString("F1", CultureInfo.InvariantCulture)) + "%";
        }

        static string Range(TargetDef t) => (t.Min, t.Max) switch
        {
            (double lo, double hi) => $"{Fmt(lo, t.Unit)} – {Fmt(hi, t.Unit)}",
            (double lo, null) => $"≥ {Fmt(lo, t.Unit)}",
            (null, double hi) => $"≤ {Fmt(hi, t.Unit)}",
            _ => "–",
        };

        static string VerdictText(Row r)
        {
            string dev = "";
            if (r.Deviation is double d && d != 0) dev = $" ({(r.Verdict == Verdict.Low ? "−" : "+")}{d * 100:F0}%)";
            else if (r.Verdict is Verdict.Low or Verdict.High && r.Mean is double m)
            {
                double bound = (r.Verdict == Verdict.Low ? r.Target.Min : r.Target.Max) ?? 0;
                double diff = m - bound;
                dev = IsShare(r.Target.Unit) ? $" ({diff * 100:+0.0;−0.0} pts)" : $" ({(diff >= 0 ? "+" : "−")}{Num(Math.Abs(diff))})";
            }
            return r.Verdict switch
            {
                Verdict.Ok => "ok",
                Verdict.Low => $"**low**{dev}",
                Verdict.High => $"**high**{dev}",
                Verdict.NoData => "no data",
                Verdict.NotMeasured => "not measured",
                _ => "info",
            };
        }

        static string Cell(string s) => s.Replace("|", "\\|").Replace("\n", " ");

        public string Markdown()
        {
            var sb = new StringBuilder();
            var first = results.FirstOrDefault();
            int startYear = Date.Parse(data.Scenario.StartDate).Year;
            sb.AppendLine("# Plausibility report");
            sb.AppendLine();
            sb.AppendLine($"AI-only games from {data.Scenario.StartDate}, {years} years each, seeds {string.Join(", ", results.Select(r => r.Seed))}; " +
                          $"{data.Map.Count} provinces, {data.Scenario.Countries.Count} countries; mods [{string.Join(", ", data.ModIds)}]; " +
                          $"targets from {string.Join(", ", targets.Files)}. Run time {seconds:F0} s with {parallel} in parallel.");
            sb.AppendLine("Verdicts compare the mean over seeds with the accepted range; deviations are relative to the nearest bound. " +
                          "Generated by `p1337 plausibility` (docs/plausibility.md).");
            sb.AppendLine();
            sb.AppendLine("State hashes: " + string.Join(", ", results.Select(r => $"seed {r.Seed} `{r.StateHash}`")));
            sb.AppendLine();

            var counts = Rows.GroupBy(r => r.Verdict).ToDictionary(g => g.Key, g => g.Count());
            int C(Verdict v) => counts.GetValueOrDefault(v);
            sb.AppendLine($"**Summary:** {Rows.Count} targets: {C(Verdict.Ok)} ok, {C(Verdict.Low)} low, {C(Verdict.High)} high, " +
                          $"{C(Verdict.NoData)} no data, {C(Verdict.NotMeasured)} not measured, {C(Verdict.Info)} information only.");
            sb.AppendLine();
            foreach (var conf in PlausibilityTargets.Confidences)
            {
                var off = Rows.Where(r => r.Target.Confidence == conf && r.Verdict is Verdict.Low or Verdict.High)
                    .OrderByDescending(r => r.Deviation ?? double.MaxValue).ToList();
                if (off.Count == 0) continue;
                sb.AppendLine($"Out of range, {conf} confidence: " + string.Join("; ", off.Select(r =>
                    $"`{r.Target.Id}` {Fmt(r.Mean, r.Target.Unit)} against {Range(r.Target)} ({VerdictText(r).Replace("**", "")})")));
                sb.AppendLine();
            }

            foreach (var group in Rows.GroupBy(r => r.Target.Group))
            {
                sb.AppendLine($"## {group.Key}");
                sb.AppendLine();
                sb.Append("| Metric | Unit | Target | Range | Conf. | ");
                foreach (var r in results) sb.Append($"Seed {r.Seed} | ");
                sb.AppendLine("Mean | Verdict | Source |");
                sb.Append("|---|---|---|---|---|");
                foreach (var _ in results) sb.Append("---|");
                sb.AppendLine("---|---|---|");
                var notes = new List<string>();
                foreach (var row in group)
                {
                    var t = row.Target;
                    sb.Append($"| {Cell(t.Description)} (`{t.Id}`) | {(IsShare(t.Unit) ? "%" : Cell(t.Unit))} | {Fmt(t.Target, t.Unit)} | {Range(t)} | {t.Confidence} | ");
                    if (row.Verdict == Verdict.NotMeasured && row.Values.All(v => v == null))
                        foreach (var _ in results) sb.Append("· | ");
                    else
                        foreach (var v in row.Values) sb.Append($"{Fmt(v, t.Unit)} | ");
                    sb.AppendLine($"{Fmt(row.Mean, t.Unit)} | {VerdictText(row)} | {Cell(t.Source)} |");
                    if (row.Note != null) notes.Add($"- `{t.Id}`: {row.Note}");
                }
                sb.AppendLine();
                if (notes.Count > 0)
                {
                    sb.AppendLine("Notes (first seed):");
                    sb.AppendLine();
                    foreach (var n in notes) sb.AppendLine(n);
                    sb.AppendLine();
                }
            }

            if (extraIds.Count > 0)
            {
                sb.AppendLine("## Other measurements (no target)");
                sb.AppendLine();
                sb.Append("| Metric | ");
                foreach (var r in results) sb.Append($"Seed {r.Seed} | ");
                sb.AppendLine("Mean | Note |");
                sb.Append("|---|");
                foreach (var _ in results) sb.Append("---|");
                sb.AppendLine("---|---|");
                foreach (var id in extraIds)
                {
                    string unit = LooksLikeShare(id) ? "share" : "";
                    sb.Append($"| `{id}` | ");
                    var vals = new List<double>();
                    string? note = null;
                    foreach (var r in results)
                    {
                        r.Metrics.TryGetValue(id, out var m);
                        sb.Append($"{Fmt(m?.Value, unit)} | ");
                        if (m?.Value is double v) vals.Add(v);
                        note ??= m?.Note;
                    }
                    sb.AppendLine($"{Fmt(vals.Count > 0 ? vals.Average() : null, unit)} | {Cell(note ?? "")} |");
                }
                sb.AppendLine();
            }

            var seriesIds = results.SelectMany(r => r.Series.Keys).Distinct().OrderBy(id => id, StringComparer.Ordinal).ToList();
            if (seriesIds.Count > 0)
            {
                var decades = new List<int>();
                for (int y = startYear; y <= startYear + years; y += 10) decades.Add(y);
                if (decades[^1] != startYear + years) decades.Add(startYear + years);
                sb.AppendLine("## Over time (mean of seeds, on 1 January)");
                sb.AppendLine();
                sb.Append("| Series | ");
                foreach (var y in decades) sb.Append($"{y} | ");
                sb.AppendLine();
                sb.Append("|---|");
                foreach (var _ in decades) sb.Append("---|");
                sb.AppendLine();
                foreach (var id in seriesIds)
                {
                    string unit = LooksLikeShare(id) ? "share" : "";
                    sb.Append($"| `{id}` | ");
                    foreach (var y in decades)
                    {
                        var vals = results.Select(r => r.Series.TryGetValue(id, out var s) && s.TryGetValue(y, out var v) ? (double?)v : null)
                            .Where(v => v.HasValue).Select(v => v!.Value).ToList();
                        sb.Append($"{Fmt(vals.Count > 0 ? vals.Average() : null, unit)} | ");
                    }
                    sb.AppendLine();
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }

        bool LooksLikeShare(string id)
        {
            var t = targets.Targets.FirstOrDefault(x => x.Id == id);
            if (t != null) return IsShare(t.Unit);
            return id.Contains("share") || id.Contains("econ.sector.") || id.EndsWith("_25y") || id is "econ.nonfarm_workers" or "econ.unemployment"
                   || id.StartsWith("econ.buildings.") || id.StartsWith("pop.growth") || id.StartsWith("perf.harness");
        }

        public string Json()
        {
            var doc = new
            {
                start = data.Scenario.StartDate,
                years,
                seeds = results.Select(r => r.Seed).ToList(),
                hashes = results.ToDictionary(r => r.Seed.ToString(CultureInfo.InvariantCulture), r => r.StateHash),
                seconds,
                parallel,
                targets = Rows.Select(r => new
                {
                    r.Target.Id, r.Target.Group, r.Target.Description, r.Target.Unit, r.Target.Target, r.Target.Min, r.Target.Max,
                    r.Target.Source, r.Target.Confidence, values = r.Values, mean = r.Mean, verdict = r.Verdict.ToString(), deviation = r.Deviation, note = r.Note,
                }).ToList(),
                other = extraIds.ToDictionary(id => id, id => results.Select(r => r.Metrics.TryGetValue(id, out var m) ? m.Value : null).ToList()),
                series = results.SelectMany(r => r.Series.Keys).Distinct().OrderBy(id => id, StringComparer.Ordinal).ToDictionary(id => id,
                    id => results.Select(r => r.Series.TryGetValue(id, out var s) ? s.ToDictionary(kv => kv.Key.ToString(CultureInfo.InvariantCulture), kv => kv.Value) : null).ToList()),
            };
            return JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });
        }
    }
}
