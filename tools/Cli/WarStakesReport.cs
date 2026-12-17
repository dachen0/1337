using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Sim;
using Sim.Data;
using Sim.State;
using Sim.Stats;

/// <summary>
/// <c>p1337 war-stakes [--world earth|globe] [--seeds 1,2,3,4] [--years 100] [--parallel n] [--off] [--csv dir]</c>: why
/// wars begin, stage 1 (docs/design/war_motives.md §5): the game run with war_stakes_shadow on and
/// <see cref="WarStakesCollector"/> attached, and what §5 asks to measure:
/// (1) the occasions by kind: how often each arises per realm and decade, how many councils list one (by kind of
///     polity where the world says: realm types, the globe's peoples outside every realm and its placeholders);
/// (2) how the present AI's declarations fall across them: how many came with no occasion at all, how many would have
///     had none without the cultural majority, and justified wars whose claim or wrong is on no list (the detectors'
///     check);
/// (3) the succession effect against a true baseline: wars begun on a realm in the year after its ruler's natural
///     death against its other years (R§1.2: 11–15% of death years against 6.5–8.7%, the rise from being attacked);
/// (4) where the crown's stake (WeighWar) and the present decision disagree, and who was right by the outcome;
/// (5) the stakes themselves.
/// <c>--off</c> runs with the shadow off (the wars and deaths only; for the cost and the hash). <c>--csv dir</c> writes
/// occasions.csv, weighings.csv, candidates.csv, wars.csv, deaths.csv and countries.csv for further analysis.
/// </summary>
static class WarStakesReport
{
    sealed class SeedRun
    {
        public ulong Seed;
        public WarStakesCollector Log = null!;
        public Simulation Sim = null!;
        public StatsResult Stats = null!;
        public string Hash = "";
        public double Seconds, ShadowSeconds;
        public string[] Group = Array.Empty<string>();
    }

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static int Command(Dictionary<string, string> opts, Func<GameData> load, string? worldPath)
    {
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 100;
        var seeds = (opts.TryGetValue("seeds", out var s) ? s : opts.TryGetValue("seed", out var s1) ? s1 : "1,2,3,4")
            .Split(',', StringSplitOptions.RemoveEmptyEntries).Select(ulong.Parse).ToList();
        int parallel = Math.Clamp(opts.TryGetValue("parallel", out var pa) ? int.Parse(pa) : Math.Min(seeds.Count, 3), 1, Math.Max(1, seeds.Count));
        bool off = opts.ContainsKey("off");
        string? csv = opts.TryGetValue("csv", out var cv) ? cv : null;
        var types = PolityTypes(worldPath);

        var runs = new SeedRun[seeds.Count];
        Parallel.For(0, seeds.Count, new ParallelOptions { MaxDegreeOfParallelism = parallel }, i =>
        {
            var data = load();
            data.Defines.WarStakesShadow = !off;
            var t = Stopwatch.StartNew();
            var sim = Simulation.NewGame(data, seeds[i]);
            int atStart = sim.State.Countries.Count;
            double shadowMs = 0;
            sim.Profiler = (section, ms) => { if (section == "war_stakes") shadowMs += ms; };
            var log = new WarStakesCollector();
            var r = StatsObserver.Run(sim, years * 365, new StatsCollector[] { log, new WarCollector() }, seed: seeds[i], parallel: parallel > 1);
            var groups = PerfGroups.Of(sim, worldPath); // after the run: risings make new countries
            runs[i] = new SeedRun
            {
                Seed = seeds[i], Log = log, Sim = sim, Stats = r, Hash = r.StateHash, Seconds = t.Elapsed.TotalSeconds, ShadowSeconds = shadowMs / 1000,
                Group = groups.Select((g, c) => c >= atStart ? "risen" : Group(g, c, sim, types)).ToArray(),
            };
            Console.Error.WriteLine($"seed {seeds[i]}: {t.Elapsed.TotalSeconds:F0} s, hash {r.StateHash}");
        });

        var o = Console.Out;
        o.WriteLine($"Why wars begin, stage 1: occasions and stakes in shadow; {years} years, seeds {string.Join(",", seeds)}{(worldPath != null ? $", world {Path.GetFileName(worldPath)}" : "")}{(off ? " (shadow OFF)" : "")}");
        foreach (var r in runs)
            o.WriteLine($"  seed {r.Seed}: {r.Seconds:F0} s ({r.Seconds / years:F2} s a year; the council pass {r.ShadowSeconds:F1} s), hash {r.Hash}; " +
                        $"{r.Log.Councils.Count} councils, {r.Log.Decisions.Count} decisions past the roll, {r.Log.Wars.Count} wars begun");
        WarRows(o, runs);
        if (!off)
        {
            Occasions(o, runs, years);
            Declarations(o, runs);
        }
        Succession(o, runs);
        if (!off)
        {
            Disagreements(o, runs);
            Councils(o, runs);
            Stakes(o, runs);
        }
        if (csv != null) WriteCsv(csv, runs);
        return 0;
    }

    // ------------------------------------------------------------------ polity kinds

    /// <summary>The realm type each tag has in the world's history/polities.json (the globe's gazetteer realms).</summary>
    static Dictionary<string, string> PolityTypes(string? worldPath)
    {
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        if (worldPath == null) return d;
        string pol = Path.Combine(worldPath, "history", "polities.json");
        if (!File.Exists(pol)) return d;
        var opt = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        using var doc = JsonDocument.Parse(File.ReadAllText(pol), opt);
        foreach (var e in doc.RootElement.EnumerateArray())
            if (e.TryGetProperty("realm_type", out var rt) && rt.ValueKind == JsonValueKind.String) d[e.GetProperty("tag").GetString()!] = rt.GetString()!;
        return d;
    }

    /// <summary>"realm type" for the generated world and Earth; on the globe the gazetteer's type, "people" for the
    /// peoples outside every realm, "placeholder" for placeholder realms; "risen" for realms born in the run.</summary>
    static string Group(string g, int c, Simulation sim, Dictionary<string, string> types)
    {
        if (types.Count == 0) return sim.RealmType(c).Id;
        if (g == "tribal") return "people";
        if (g == "placeholder") return "placeholder";
        return types.TryGetValue(sim.State.Countries[c].Tag, out var t) ? t : sim.RealmType(c).Id;
    }

    // ------------------------------------------------------------------ helpers

    static string P(double x) => double.IsNaN(x) ? "–" : (x * 100).ToString("F0", Inv) + "%";
    static string F(double x, int d = 2) => double.IsNaN(x) ? "–" : x.ToString("F" + d, Inv);
    static double Share(int a, int b) => b > 0 ? (double)a / b : double.NaN;
    static double Quantile(List<double> v, double q)
    {
        if (v.Count == 0) return double.NaN;
        var s = v.OrderBy(x => x).ToList();
        return s[Math.Clamp((int)Math.Round(q * (s.Count - 1)), 0, s.Count - 1)];
    }

    static bool Natural(DeathCause c) => c is DeathCause.Natural or DeathCause.Childbirth or DeathCause.Epidemic;

    static readonly WarOccasionKind[] Kinds = Enum.GetValues<WarOccasionKind>();

    static void WarRows(TextWriter o, SeedRun[] runs)
    {
        var ids = new[] { "war.wars_per_decade_major", "war.wars_per_decade_minor", "war.at_war_share_major", "war.wars_per_country_decade", "war.start_apr_sep" };
        o.WriteLine();
        o.Write("The war rows (WarCollector), mean of the seeds:");
        foreach (var id in ids)
        {
            var vals = runs.Select(r => r.Stats.Metrics.TryGetValue(id, out var m) ? m.Value : null).Where(v => v.HasValue).Select(v => v!.Value).ToList();
            if (vals.Count > 0) o.Write($" {id} {F(vals.Average())};");
        }
        o.WriteLine();
    }

    // ------------------------------------------------------------------ (1) occasions by kind

    static void Occasions(TextWriter o, SeedRun[] runs, int years)
    {
        o.WriteLine();
        o.WriteLine("(1) Occasions by kind. Arising: occasions with a date that arose since the court's last council, per realm and");
        o.WriteLine("    decade (realm-decades: councils × council months / 120). Listed: share of councils with the kind on the list.");
        int period = runs[0].Sim.D.WarCouncilMonths * 30;
        var groups = runs.SelectMany(r => r.Log.Councils.Select(c => r.Group[c.Country])).Distinct().OrderBy(g => g).ToList();
        var cols = new List<string> { "all" };
        if (groups.Count > 1) cols.AddRange(groups);
        foreach (var col in cols)
        {
            var councils = runs.SelectMany(r => r.Log.Councils.Where(c => col == "all" || r.Group[c.Country] == col)).ToList();
            if (councils.Count == 0) continue;
            double decades = councils.Count * (double)period / 3650;
            int withAny = councils.Count(c => c.Occasions.Any(x => x.Target >= 0));
            var sim0 = runs[0].Sim;
            int withOpening = councils.Count(c => c.Occasions.Any(x => x.Target >= 0 && sim0.IsOpening(x, c.Day)));
            int withPeriod = councils.Count(c => c.Occasions.Any(x => x.Target >= 0 && x.OfThePeriod && x.Kind != WarOccasionKind.AtWarElsewhere));
            o.WriteLine();
            o.WriteLine($"  {col}: {councils.Select(c => c.Country).Distinct().Count()} polities, {councils.Count} councils ({F(decades, 0)} realm-decades); " +
                        $"councils with any occasion against a realm {P(Share(withAny, councils.Count))}; with one other than the cultural majority and a war elsewhere {P(Share(withPeriod, councils.Count))}; " +
                        $"with an opening (a change within the year, not a standing claim or petition) {P(Share(withOpening, councils.Count))}");
            o.WriteLine($"    {"kind",-18} {"arising/decade",15} {"listed",8} {"targets/listing",16}");
            foreach (var k in Kinds)
            {
                int arising = 0, listing = 0, targets = 0;
                foreach (var c in councils)
                {
                    bool any = false;
                    foreach (var x in c.Occasions)
                    {
                        if (x.Kind != k) continue;
                        any = true; targets++;
                        if (x.Since >= 0 && c.Day - x.Since < period) arising++;
                    }
                    if (any) listing++;
                }
                string note = !Simulation.Detected(k) ? "  (no detector in this build)" : "";
                o.WriteLine($"    {k,-18} {F(arising / Math.Max(1e-9, decades), 2),15} {P(Share(listing, councils.Count)),8} {F(listing > 0 ? (double)targets / listing : double.NaN, 1),16}{note}");
            }
        }
    }

    // ------------------------------------------------------------------ (2) the present declarations across occasions

    static HashSet<WarOccasionKind> KindsOf(WarShadowCandidate k) => k.Occasions.Where(x => x.Target == k.Target).Select(x => x.Kind).ToHashSet();

    static readonly WarOccasionKind[] ClaimKinds = { WarOccasionKind.ThroneClaim, WarOccasionKind.LostLand, WarOccasionKind.RecordedClaim,
        WarOccasionKind.CulturalMajority, WarOccasionKind.Wrong, WarOccasionKind.TieBroken };

    static readonly string[] FamilyOrder = { "an opening", "a claim or wrong standing", "the lords' petition only", "the cultural majority only", "idle men only", "none" };

    static readonly WarOccasionKind[] StandingClaims = { WarOccasionKind.ThroneClaim, WarOccasionKind.LostLand, WarOccasionKind.RecordedClaim,
        WarOccasionKind.Wrong, WarOccasionKind.TieBroken, WarOccasionKind.ContestedThrone, WarOccasionKind.Minority, WarOccasionKind.TruceEnding };

    /// <summary>The strongest occasion a candidate had against its target on the day: an opening, a standing claim or
    /// wrong, the lords' petition, the cultural majority, idle men, or none.</summary>
    static string Family(Simulation sim, WarShadowCandidate k, int day)
    {
        var os = k.Occasions.Where(x => x.Target == k.Target).ToList();
        if (os.Any(x => sim.IsOpening(x, day))) return FamilyOrder[0];
        if (os.Any(x => StandingClaims.Contains(x.Kind))) return FamilyOrder[1];
        if (os.Any(x => x.Kind == WarOccasionKind.LordsPetition)) return FamilyOrder[2];
        if (os.Any(x => x.Kind == WarOccasionKind.CulturalMajority)) return FamilyOrder[3];
        if (os.Any(x => x.Kind == WarOccasionKind.IdleMen)) return FamilyOrder[4];
        return FamilyOrder[5];
    }

    static void Declarations(TextWriter o, SeedRun[] runs)
    {
        o.WriteLine();
        o.WriteLine("(2) The present AI's declarations (ConsiderWar) by the occasions its court had against the target that day:");
        var declared = runs.SelectMany(r => r.Log.Wars.Where(w => w.Candidate != null)).ToList();
        int all = runs.Sum(r => r.Log.Wars.Count), risings = runs.Sum(r => r.Log.Wars.Count(w => w.Rising));
        int other = runs.Sum(r => r.Log.Wars.Count(w => !w.Rising && w.Candidate == null));
        o.WriteLine($"  wars begun {all}: by ConsiderWar {declared.Count}, risings {risings}, other (calls, resumed, the player) {other}");
        if (declared.Count == 0) return;
        int none = 0, onlyCultural = 0, period = 0, justNoClaim = 0;
        var byKind = new Dictionary<WarOccasionKind, int>();
        var combos = new Dictionary<string, int>();
        foreach (var w in declared)
        {
            var ks = KindsOf(w.Candidate!);
            foreach (var k in ks) byKind[k] = byKind.GetValueOrDefault(k) + 1;
            if (ks.Count == 0) none++;
            else if (ks.All(k => k == WarOccasionKind.CulturalMajority)) onlyCultural++;
            else period++;
            if (w.Justified && !ks.Any(k => ClaimKinds.Contains(k))) justNoClaim++;
            string key = ks.Count == 0 ? "(none)" : string.Join("+", ks.OrderBy(k => k));
            combos[key] = combos.GetValueOrDefault(key) + 1;
        }
        int justified = declared.Count(w => w.Justified);
        o.WriteLine($"  declared {declared.Count}: with no occasion at all {none} ({P(Share(none, declared.Count))}); " +
                    $"with the cultural majority as the only occasion {onlyCultural} ({P(Share(onlyCultural, declared.Count))}); " +
                    $"with an occasion of the period {period} ({P(Share(period, declared.Count))})");
        o.WriteLine($"  so without the cultural majority {none + onlyCultural} ({P(Share(none + onlyCultural, declared.Count))}) would have had no occasion");
        o.WriteLine($"  justified by the present rule {justified} ({P(Share(justified, declared.Count))}); of them with no claim or wrong on the court's list (the detectors' miss): {justNoClaim}");
        int unjust = declared.Count - justified;
        int unjustNone = declared.Count(w => !w.Justified && KindsOf(w.Candidate!).Count == 0);
        o.WriteLine($"  unjust by the present rule {unjust}: with no occasion at all {unjustNone}");
        // Families, in this order: an opening (a change within war_occasion_months), a standing claim or wrong, the
        // lords' petition alone, the cultural majority alone, idle men alone, nothing.
        var fam = new Dictionary<string, int>();
        foreach (var r in runs)
            foreach (var w in r.Log.Wars.Where(w => w.Candidate != null))
            {
                string f = Family(r.Sim, w.Candidate!, w.Start);
                fam[f] = fam.GetValueOrDefault(f) + 1;
            }
        o.WriteLine("  by the strongest occasion on the list: " + string.Join("; ", FamilyOrder.Where(fam.ContainsKey).Select(f => $"{f} {fam[f]} ({P(Share(fam[f], declared.Count))})")));
        o.WriteLine($"  {"kind on the list",-18} {"wars",6} {"share",6}");
        foreach (var k in Kinds)
            if (byKind.TryGetValue(k, out int n)) o.WriteLine($"  {k,-18} {n,6} {P(Share(n, declared.Count)),6}");
        o.WriteLine("  the commonest combinations:");
        foreach (var (key, n) in combos.OrderByDescending(x => x.Value).Take(12)) o.WriteLine($"    {n,5} {P(Share(n, declared.Count)),5}  {key}");
    }

    // ------------------------------------------------------------------ (3) the succession effect

    static void Succession(TextWriter o, SeedRun[] runs)
    {
        o.WriteLine();
        o.WriteLine("(3) The succession effect against a true baseline: wars begun against a realm (it the defender's leader; risings apart)");
        o.WriteLine("    in the 365 days after its ruler's natural death (illness, childbirth, epidemic), against its other days, from the");
        o.WriteLine("    end of the AI's grace months. R§1.2 (Kokkonen and Sundell 2017): interstate onset in 11-15% of death years against");
        o.WriteLine("    6.5-8.7% of others, about 1.7 times; the rise from being attacked.");
        foreach (var arm in new[] { "all", "minor heir", "adult heir" })
        {
            double expIn = 0, expOut = 0;
            int attIn = 0, attOut = 0, invIn = 0, invOut = 0, windows = 0, windowsHit = 0, years = 0, yearsHit = 0, risIn = 0, risOut = 0;
            foreach (var r in runs)
            {
                var log = r.Log;
                int n = log.AliveFrom.Length;
                var deathsBy = new List<WarStakesCollector.Death>[n];
                foreach (var d in log.Deaths)
                    if (Natural(d.Cause) && d.Country < n) (deathsBy[d.Country] ??= new()).Add(d);
                var attacked = new List<int>[n];
                var involved = new List<int>[n];
                var risen = new List<int>[n];
                foreach (var w in log.Wars)
                {
                    if (w.Defender < 0 || w.Defender >= n || w.Start < log.GraceDay) continue;
                    if (w.Rising) { (risen[w.Defender] ??= new()).Add(w.Start); continue; }
                    (attacked[w.Defender] ??= new()).Add(w.Start);
                    (involved[w.Defender] ??= new()).Add(w.Start);
                    if (w.Attacker >= 0 && w.Attacker < n) (involved[w.Attacker] ??= new()).Add(w.Start);
                }
                for (int c = 0; c < n; c++)
                {
                    int from = Math.Max(log.AliveFrom[c], log.GraceDay), to = log.AliveTo[c];
                    if (log.AliveFrom[c] < 0 || to <= from) continue;
                    var ds = (deathsBy[c] ?? new()).Where(d => arm == "all" || (arm == "minor heir") == d.Minor).ToList();
                    var all = deathsBy[c] ?? new();
                    // In a window: within 365 days after a death of this arm. Out: no death of any kind within 365 days before.
                    bool In(int day) => ds.Any(d => day >= d.Day && day < d.Day + 365);
                    bool AnyWindow(int day) => all.Any(d => day >= d.Day && day < d.Day + 365);
                    for (int day = from; day <= to; day += 1)
                    {
                        if (In(day)) expIn++;
                        else if (!AnyWindow(day)) expOut++;
                    }
                    void Count(List<int>? starts, ref int inC, ref int outC)
                    {
                        if (starts == null) return;
                        foreach (int st in starts)
                        {
                            if (st < from || st > to) continue;
                            if (In(st)) inC++;
                            else if (!AnyWindow(st)) outC++;
                        }
                    }
                    Count(attacked[c], ref attIn, ref attOut);
                    Count(involved[c], ref invIn, ref invOut);
                    Count(risen[c], ref risIn, ref risOut);
                    foreach (var d in ds)
                    {
                        if (d.Day < from || d.Day + 365 > to) continue;
                        windows++;
                        if (attacked[c]?.Any(st => st >= d.Day && st < d.Day + 365) == true) windowsHit++;
                    }
                    // Calendar years clear of every window, for the share of years with an attack.
                    for (int y0 = from; y0 + 365 <= to; y0 += 365)
                    {
                        bool clear = true;
                        for (int day = y0; day < y0 + 365 && clear; day += 15) if (AnyWindow(day)) clear = false;
                        if (!clear || AnyWindow(y0 + 364)) continue;
                        years++;
                        if (attacked[c]?.Any(st => st >= y0 && st < y0 + 365) == true) yearsHit++;
                    }
                }
            }
            double yi = expIn / 365, yo = expOut / 365;
            double ra = attIn / Math.Max(1e-9, yi), rb = attOut / Math.Max(1e-9, yo);
            double ia = invIn / Math.Max(1e-9, yi), ib = invOut / Math.Max(1e-9, yo);
            double sa = risIn / Math.Max(1e-9, yi), sb = risOut / Math.Max(1e-9, yo);
            o.WriteLine($"  {arm}: realm-years in a year after a death {F(yi, 0)}, clear of any {F(yo, 0)}");
            double se = attIn > 0 && attOut > 0 ? Math.Sqrt(1.0 / attIn + 1.0 / attOut) : double.NaN;
            o.WriteLine($"    attacked: {attIn} and {attOut} wars, {F(ra, 4)} and {F(rb, 4)} a realm-year, ratio {F(ra / rb, 2)} (95% {F(ra / rb * Math.Exp(-1.96 * se), 2)}-{F(ra / rb * Math.Exp(1.96 * se), 2)}); " +
                        $"death years with an attack {windowsHit} of {windows} ({P(Share(windowsHit, windows))}) against years clear of deaths {yearsHit} of {years} ({P(Share(yearsHit, years))})");
            o.WriteLine($"    any interstate onset as a leader on either side: {F(ia, 4)} and {F(ib, 4)}, ratio {F(ia / ib, 2)}; risings against it: {F(sa, 4)} and {F(sb, 4)}, ratio {F(sa / sb, 2)}");
        }
    }

    // ------------------------------------------------------------------ (4) the crown's stake against the present decision

    sealed class Outcomes
    {
        public int N, Won, Lost, White, Ongoing;
        public double Ceded, Worth, Forecast, Realized, Excess, ExcessForecast;
        public int WorthN, FollowedN, ExcessN;
        public void Add(WarStakesCollector.WarRec w)
        {
            N++;
            if (w.End < 0) { Ongoing++; return; }
            if (w.AttackerWon) Won++;
            else if (w.Outcome == WarResult.DefendersWon) Lost++;
            else White++;
            Ceded += w.Ceded;
            if (double.IsNaN(w.WorthEnd)) return;
            double worth = (w.WorthEnd - w.WorthStart) / w.IncomeStart;
            Worth += worth; WorthN++;
            // Followed to the forecast's horizon (ten years after the peace, or no land received): the realized money
            // against WeighWar's stake for the same war.
            if (w.Received.Length == 0 || w.MonthsFollowed >= WarStakesCollector.FollowMonths)
            {
                FollowedN++;
                Realized += worth + w.Receipts / w.IncomeStart;
                Forecast += w.Candidate?.Weighing.Stake ?? 0;
                // Against the attacker's course in the year before (what its treasury would have gained without the war).
                if (!double.IsNaN(w.Drift))
                {
                    ExcessN++;
                    Excess += worth - w.Drift * (w.End - w.Start) / 30.0 / w.IncomeStart + w.Receipts / w.IncomeStart;
                    ExcessForecast += w.Candidate?.Weighing.Stake ?? 0;
                }
            }
        }
        public string Line()
        {
            int ended = N - Ongoing;
            return $"{N,5} wars, ended {ended}: attackers won {P(Share(Won, ended)),4}, lost {P(Share(Lost, ended)),4}, white or nothing {P(Share(White, ended)),4}; " +
                   $"provinces ceded a war {F(ended > 0 ? Ceded / ended : double.NaN, 2)}; the attacker's treasury less debt over the war {F(WorthN > 0 ? Worth / WorthN : double.NaN, 1)} months of income; " +
                   $"followed ten years {FollowedN}: realized {F(FollowedN > 0 ? Realized / FollowedN : double.NaN, 1)}, against the course of the year before {F(ExcessN > 0 ? Excess / ExcessN : double.NaN, 1)} " +
                   $"({ExcessN}; WeighWar's stake for them {F(ExcessN > 0 ? ExcessForecast / ExcessN : double.NaN, 1)}) months";
        }
    }

    static void Disagreements(TextWriter o, SeedRun[] runs)
    {
        o.WriteLine();
        o.WriteLine("(4) The crown's stake (WeighWar) against the present decision. Every run of ConsiderWar past its roll:");
        var decisions = runs.SelectMany(r => r.Log.Decisions).ToList();
        int chose = decisions.Count(d => d.Chosen >= 0 && !d.PutOff), putOff = decisions.Count(d => d.PutOff), nothing = decisions.Count(d => d.Chosen < 0);
        int chosenGo = decisions.Count(d => d.Chosen >= 0 && !d.PutOff && d.Candidates.Find(k => k.Target == d.Chosen)?.Weighing.Go == true);
        int anyGo = decisions.Count(d => d.Candidates.Any(k => k.Weighing.Go));
        int noneButGo = decisions.Count(d => d.Chosen < 0 && d.Candidates.Any(k => k.Weighing.Go));
        int putOffGo = decisions.Count(d => d.PutOff && d.Candidates.Find(k => k.Target == d.Chosen)?.Weighing.Go == true);
        int otherBest = decisions.Count(d => d.Chosen >= 0 && !d.PutOff && d.Candidates.Where(k => k.Weighing.Go).OrderByDescending(k => k.Weighing.Stake).FirstOrDefault() is { } b && b.Target != d.Chosen);
        o.WriteLine($"  {decisions.Count} decisions, {decisions.Sum(d => d.Candidates.Count)} candidates ({P(Share(decisions.Sum(d => d.Candidates.Count(k => k.Weighing.Go)), decisions.Sum(d => d.Candidates.Count)))} of them go by WeighWar)");
        o.WriteLine($"  the present AI chose a target {chose} times; WeighWar says go to it {chosenGo} ({P(Share(chosenGo, chose))}); WeighWar's best target is another {otherBest}");
        o.WriteLine($"  it chose nothing {nothing} times; WeighWar would go to one of the candidates in {noneButGo} of them ({P(Share(noneButGo, nothing))})");
        o.WriteLine($"  it put its choice off (the lords would not follow) {putOff} times; WeighWar says go in {putOffGo}");
        o.WriteLine($"  decisions with any candidate WeighWar would go to: {anyGo} ({P(Share(anyGo, decisions.Count))})");

        o.WriteLine("  The wars it declared, by WeighWar's answer, and how they ended:");
        var declared = runs.SelectMany(r => r.Log.Wars.Where(w => w.Candidate != null)).ToList();
        var go = new Outcomes(); var no = new Outcomes(); var noConsent = new Outcomes();
        foreach (var w in declared)
        {
            var ww = w.Candidate!.Weighing;
            if (ww.Go) go.Add(w); else if (!ww.ConsentGiven) noConsent.Add(w); else no.Add(w);
        }
        o.WriteLine($"    WeighWar go:                 {go.Line()}");
        o.WriteLine($"    WeighWar no (stake):         {no.Line()}");
        o.WriteLine($"    WeighWar no (lords refuse):  {noConsent.Line()}");
        o.WriteLine("  By the forecast's take answer (the chance WeighWar reads):");
        foreach (var v in new[] { ProspectVerdict.Yes, ProspectVerdict.Doubtful, ProspectVerdict.No, ProspectVerdict.NotEvaluated })
        {
            var oc = new Outcomes();
            foreach (var w in declared.Where(w => w.Candidate!.Weighing.Prospect.Take.Verdict == v)) oc.Add(w);
            if (oc.N > 0) o.WriteLine($"    take {v,-13} {oc.Line()}");
        }
        o.WriteLine("  By the occasion (wars with the kind on the list; a war may count under several):");
        foreach (var k in Kinds)
        {
            var oc = new Outcomes();
            foreach (var w in declared.Where(w => KindsOf(w.Candidate!).Contains(k))) oc.Add(w);
            if (oc.N > 0) o.WriteLine($"    {k,-17} {oc.Line()}");
        }
        var noneOc = new Outcomes();
        foreach (var w in declared.Where(w => KindsOf(w.Candidate!).Count == 0)) noneOc.Add(w);
        if (noneOc.N > 0) o.WriteLine($"    {"(no occasion)",-17} {noneOc.Line()}");
    }

    // ------------------------------------------------------------------ (5) councils: weighed occasions and what followed

    static void Councils(TextWriter o, SeedRun[] runs)
    {
        o.WriteLine();
        o.WriteLine("(5) The councils' weighings (occasions new since the last council, and every target once a year; courts at peace and");
        o.WriteLine("    under no overlord), and what followed within a year: did the present AI declare on that target, did anyone?");
        int n = 0, go = 0, goDeclared = 0, goAnyone = 0, noDeclared = 0, refused = 0;
        var byKind = new Dictionary<WarOccasionKind, (int N, int Go, int Declared)>();
        foreach (var r in runs)
        {
            var byPair = new Dictionary<(int, int), List<int>>();
            var byTarget = new Dictionary<int, List<int>>();
            foreach (var w in r.Log.Wars.Where(w => !w.Rising))
            {
                if (!byPair.TryGetValue((w.Attacker, w.Defender), out var l)) byPair[(w.Attacker, w.Defender)] = l = new();
                l.Add(w.Start);
                if (!byTarget.TryGetValue(w.Defender, out var t)) byTarget[w.Defender] = t = new();
                t.Add(w.Start);
            }
            foreach (var c in r.Log.Councils)
                foreach (var ww in c.Weighed)
                {
                    if (c.Day + 365 > r.Log.EndDay) continue;
                    n++;
                    bool declared = byPair.TryGetValue((c.Country, ww.Target), out var l) && l.Any(d => d > c.Day && d <= c.Day + 365);
                    bool anyone = byTarget.TryGetValue(ww.Target, out var t) && t.Any(d => d > c.Day && d <= c.Day + 365);
                    if (!ww.ConsentGiven) refused++;
                    if (ww.Go) { go++; if (declared) goDeclared++; if (anyone) goAnyone++; }
                    else if (declared) noDeclared++;
                    foreach (var k in c.Occasions.Where(x => x.Target == ww.Target).Select(x => x.Kind).Distinct())
                    {
                        var e = byKind.GetValueOrDefault(k);
                        byKind[k] = (e.N + 1, e.Go + (ww.Go ? 1 : 0), e.Declared + (declared ? 1 : 0));
                    }
                }
        }
        o.WriteLine($"  weighed {n}: go {go} ({P(Share(go, n))}), the lords refuse {refused} ({P(Share(refused, n))})");
        o.WriteLine($"  of the go: the present AI declared on the target within a year {goDeclared} ({P(Share(goDeclared, go))}); anyone did {goAnyone} ({P(Share(goAnyone, go))})");
        {
            var pairs = new HashSet<(ulong, int, int, int)>();
            int goNo = 0, goPays = 0, goAll = 0, goOut = 0;
            double worldYears = 0;
            foreach (var r in runs)
            {
                worldYears += (r.Log.EndDay - Math.Max(r.Log.StartDay, r.Log.GraceDay)) / 365.0;
                foreach (var c in r.Log.Councils)
                    foreach (var ww in c.Weighed)
                    {
                        if (!ww.Go) continue;
                        pairs.Add((r.Seed, c.Country, ww.Target, c.Day / 365));
                        goAll++;
                        if (ww.Prospect.Take.Verdict == ProspectVerdict.No) goNo++;
                        if (ww.Campaign < 0) goPays++;
                        if (ww.Stake + Math.Min(0, ww.Campaign) > 0) goOut++; // the stake without the war rate's surplus
                    }
            }
            int declaredAi = runs.Sum(r => r.Log.Wars.Count(w => w.Candidate != null));
            o.WriteLine($"  courts with a go against a target, counted once a year: {pairs.Count}, {F(pairs.Count / Math.Max(1e-9, worldYears), 1)} a world-year, against the present AI's " +
                        $"{F(declaredAi / Math.Max(1e-9, worldYears), 1)} declarations a world-year");
            o.WriteLine($"  of the go's: the forecast says the target cannot be taken {P(Share(goNo, goAll))}; the campaign pays (the lords' war rate above the war's cost) {P(Share(goPays, goAll))}; " +
                        $"go's left with a campaign that pays counted as costing nothing: {goOut} ({P(Share(goOut, n))} of the weighed)");
        }
        o.WriteLine($"  of the no: the present AI declared on the target within a year {noDeclared} ({P(Share(noDeclared, n - go))})");
        o.WriteLine($"  {"by occasion",-18} {"weighed",8} {"go",6} {"declared in a year",19}");
        foreach (var k in Kinds)
            if (byKind.TryGetValue(k, out var e)) o.WriteLine($"  {k,-18} {e.N,8} {P(Share(e.Go, e.N)),6} {P(Share(e.Declared, e.N)),19}");
    }

    // ------------------------------------------------------------------ (6) the stakes

    static void Stakes(TextWriter o, SeedRun[] runs)
    {
        o.WriteLine();
        o.WriteLine("(6) The stakes (months of each party's own income). The crown's, every weighing (candidates and councils):");
        var all = runs.SelectMany(r => r.Log.Councils.SelectMany(c => c.Weighed).Concat(r.Log.Decisions.SelectMany(d => d.Candidates.Select(k => k.Weighing)))).ToList();
        if (all.Count == 0) return;
        void Row(string label, Func<WarWeighing, double> f)
        {
            var v = all.Select(f).Where(x => double.IsFinite(x)).ToList();
            o.WriteLine($"    {label,-48} mean {F(v.Average(), 1),8}; median {F(Quantile(v, 0.5), 1),7}; 10% {F(Quantile(v, 0.1), 1),7}; 90% {F(Quantile(v, 0.9), 1),7}");
        }
        Row("land × chance of taking and keeping", w => w.TakeChance * w.KeepChance * w.Land);
        Row("tribute × chance of taking", w => w.TakeChance * w.Tribute);
        Row("the campaign", w => -w.Campaign);
        Row("interest", w => -w.Interest);
        Row("lords dragged in", w => -w.DraggedIn);
        Row("doing nothing: the king will not fight", w => w.WillNotFight);
        Row("the stake (war against doing nothing)", w => w.Stake);
        o.WriteLine($"    by aim: {string.Join("; ", all.GroupBy(w => w.Aim).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()} (go {P(Share(g.Count(w => w.Go), g.Count()))})"))}");
        o.WriteLine($"    by take: {string.Join("; ", all.GroupBy(w => w.Prospect.Take.Verdict).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()} (go {P(Share(g.Count(w => w.Go), g.Count()))})"))}");
        var lords = all.SelectMany(w => w.Lords).ToList();
        if (lords.Count > 0)
        {
            o.WriteLine($"  The lords' ({lords.Count} answers): for the war {P(Share(lords.Count(l => l.For), lords.Count))}; " +
                        $"plunder within reach: mean {F(lords.Average(l => l.Plunder), 2)}, 90% {F(Quantile(lords.Select(l => l.Plunder).ToList(), 0.9), 2)}; " +
                        $"squeeze: mean {F(lords.Average(l => l.Squeeze), 2)}, squeezed {P(Share(lords.Count(l => l.Squeeze > 0.6), lords.Count))}; with sons without land {P(Share(lords.Count(l => l.Sons > 0), lords.Count))}");
            var forL = lords.Where(l => l.For).ToList(); var against = lords.Where(l => !l.For).ToList();
            o.WriteLine($"    stake of those for {F(forL.Count > 0 ? forL.Average(l => l.Months) : double.NaN, 2)} months, of those against {F(against.Count > 0 ? against.Average(l => l.Months) : double.NaN, 2)}");
        }
    }

    // ------------------------------------------------------------------ CSV

    static void WriteCsv(string dir, SeedRun[] runs)
    {
        Directory.CreateDirectory(dir);
        var occ = new StringBuilder("seed,day,country,group,at_war,subject,kind,target,since,sponsor,provinces\n");
        var wg = new StringBuilder("seed,source,day,country,group,target,aim,take,keep,income,land,tribute,campaign,interest,dragged,will_not_fight,stake,go,consent_required,consent_given,support,lords,war_months,ten_years\n");
        var cand = new StringBuilder("seed,day,country,target,aim,just,truce,refusal,score,chosen,put_off,kinds,go,stake\n");
        var wars = new StringBuilder("seed,id,start,end,attacker,defender,att_group,def_group,aim,justified,rising,declared,kinds,go,stake,take,outcome,ceded,gold,tribute_years,homage,worth_start,worth_end,income_start,drift,received,receipts,months_followed,family\n");
        var deaths = new StringBuilder("seed,country,day,cause,minor\n");
        var countries = new StringBuilder("seed,country,tag,group,alive_from,alive_to\n");
        string W(WarWeighing w) => string.Join(",", new[] { w.Aim.ToString(), w.Prospect.Take.Verdict.ToString(), w.Prospect.Keep.Verdict.ToString(),
            F(w.Income, 3), F(w.Land, 3), F(w.Tribute, 3), F(w.Campaign, 3), F(w.Interest, 3), F(w.DraggedIn, 3), F(w.WillNotFight, 3), F(w.Stake, 3),
            w.Go ? "1" : "0", w.ConsentRequired ? "1" : "0", w.ConsentGiven ? "1" : "0", F(w.Support, 3), w.Lords.Count.ToString(), F(w.WarMonths, 0), F(w.Prospect.Worth.TenYears, 1) });
        foreach (var r in runs)
        {
            var g = r.Group;
            foreach (var c in r.Log.Councils)
            {
                foreach (var x in c.Occasions)
                    occ.Append($"{r.Seed},{c.Day},{c.Country},{g[c.Country]},{(c.AtWar ? 1 : 0)},{(c.Subject ? 1 : 0)},{x.Kind},{x.Target},{x.Since},{x.Sponsor},{x.Provinces.Length}\n");
                foreach (var w in c.Weighed) wg.Append($"{r.Seed},council,{c.Day},{c.Country},{g[c.Country]},{w.Target},{W(w)}\n");
            }
            foreach (var d in r.Log.Decisions)
                foreach (var k in d.Candidates)
                {
                    cand.Append($"{r.Seed},{d.Day},{d.Country},{k.Target},{k.Aim},{(k.Just ? 1 : 0)},{(k.Truce ? 1 : 0)},\"{k.Refusal?.Replace("\"", "'")}\",{F(k.Score, 4)},{(d.Chosen == k.Target ? 1 : 0)},{(d.PutOff ? 1 : 0)}," +
                                $"{string.Join("+", KindsOf(k).OrderBy(x => x))},{(k.Weighing.Go ? 1 : 0)},{F(k.Weighing.Stake, 3)}\n");
                    wg.Append($"{r.Seed},candidate,{d.Day},{d.Country},{g[d.Country]},{k.Target},{W(k.Weighing)}\n");
                }
            foreach (var w in r.Log.Wars)
            {
                string ag = w.Attacker >= 0 && w.Attacker < g.Length ? g[w.Attacker] : "", dg = w.Defender >= 0 && w.Defender < g.Length ? g[w.Defender] : "";
                var k = w.Candidate;
                wars.Append($"{r.Seed},{w.Id},{w.Start},{w.End},{w.Attacker},{w.Defender},{ag},{dg},{w.Aim},{(w.Justified ? 1 : 0)},{(w.Rising ? 1 : 0)},{(k != null ? 1 : 0)}," +
                            $"{(k != null ? string.Join("+", KindsOf(k).OrderBy(x => x)) : "")},{(k != null ? (k.Weighing.Go ? "1" : "0") : "")},{(k != null ? F(k.Weighing.Stake, 3) : "")}," +
                            $"{(k != null ? k.Weighing.Prospect.Take.Verdict.ToString() : "")},{w.Outcome},{w.Ceded},{F(w.Gold, 1)},{w.TributeYears},{(w.Homage ? 1 : 0)},{F(w.WorthStart, 1)},{F(w.WorthEnd, 1)},{F(w.IncomeStart, 3)},{F(w.Drift, 3)},{w.Received.Length},{F(w.Receipts, 1)},{w.MonthsFollowed},{(k != null ? Family(r.Sim, k, w.Start) : "")}\n");
            }
            foreach (var d in r.Log.Deaths) deaths.Append($"{r.Seed},{d.Country},{d.Day},{d.Cause},{(d.Minor ? 1 : 0)}\n");
            for (int c = 0; c < r.Log.AliveFrom.Length; c++)
                countries.Append($"{r.Seed},{c},{r.Sim.State.Countries[c].Tag},{(c < g.Length ? g[c] : "")},{r.Log.AliveFrom[c]},{r.Log.AliveTo[c]}\n");
        }
        File.WriteAllText(Path.Combine(dir, "occasions.csv"), occ.ToString());
        File.WriteAllText(Path.Combine(dir, "weighings.csv"), wg.ToString());
        File.WriteAllText(Path.Combine(dir, "candidates.csv"), cand.ToString());
        File.WriteAllText(Path.Combine(dir, "wars.csv"), wars.ToString());
        File.WriteAllText(Path.Combine(dir, "deaths.csv"), deaths.ToString());
        File.WriteAllText(Path.Combine(dir, "countries.csv"), countries.ToString());
    }
}
