using System.Diagnostics;
using System.Globalization;
using System.Text;
using Sim;
using Sim.Data;
using Sim.State;
using Sim.Stats;

/// <summary>
/// <c>p1337 prospects [--years 100] [--seeds 1,2,3,4] [--world earth] [--sweep 5] [--parallel N] [--csv dir] [--examples 2]</c>:
/// the shadow log of conquest prospects (PLAN.md §12 item 5, first stage; docs/design/conquest_shadow.md). Runs the
/// AI-only game on each seed with <see cref="ProspectCollector"/> attached and prints
/// (a) the present AI's target ranking (population value and strength ratio) against the prospects' ordering,
/// (b) forecast against outcome for every war the AI declared, by the forecast's binding limit and what happened,
/// (c) the misses: wars declared that the prospect says cannot be taken or paid for, and worthwhile prospects the AI
///     never considered.
/// <c>--csv dir</c> writes decisions.csv, wars.csv and sweep.csv; <c>--examples n</c> prints the full evidence of n
/// declared wars' prospects (the debug listing).
/// Stage 2: <c>--arms present,once,prospect</c> runs each arm on every seed (present: the AI's choice by score with the
/// lords' gate; once: the lords asked once, ai_lords_gate off; prospect: ai_war_reads_prospect on) and prints, per arm,
/// the wars the decision starts that the forecast calls losing and the ones it declines that the forecast calls worth
/// it, with outcomes, and the war rows (major wars a decade, years at war).
/// </summary>
static class ProspectReport
{
    sealed class SeedRun
    {
        public string Arm = "present";
        public StatsResult Stats = null!;
        public ulong Seed;
        public ProspectCollector Log = null!;
        public Simulation Sim = null!;
        public string Hash = "";
        public double Seconds;
    }

    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 100;
        var seeds = (opts.TryGetValue("seeds", out var s) ? s : opts.TryGetValue("seed", out var s1) ? s1 : "1,2,3,4")
            .Split(',', StringSplitOptions.RemoveEmptyEntries).Select(ulong.Parse).ToList();
        int sweep = opts.TryGetValue("sweep", out var sw) ? int.Parse(sw) : 5;
        int parallel = Math.Clamp(opts.TryGetValue("parallel", out var pa) ? int.Parse(pa) : Math.Min(seeds.Count, Environment.ProcessorCount), 1, Math.Max(1, seeds.Count));
        int examples = opts.TryGetValue("examples", out var ex) ? int.Parse(ex) : 2;
        string? csv = opts.TryGetValue("csv", out var cv) ? cv : null;

        var arms = (opts.TryGetValue("arms", out var am) ? am : "present").Split(',', StringSplitOptions.RemoveEmptyEntries);
        var jobs = arms.SelectMany(a => seeds.Select(sd => (Arm: a, Seed: sd))).ToList();
        parallel = Math.Clamp(opts.TryGetValue("parallel", out var pa2) ? int.Parse(pa2) : Math.Min(jobs.Count, Environment.ProcessorCount), 1, Math.Max(1, jobs.Count));
        var all = new SeedRun[jobs.Count];
        Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = parallel }, i =>
        {
            var t = Stopwatch.StartNew();
            var d = arms.Length == 1 && jobs[i].Arm == "present" ? data : load();
            d.Defines.AiLordsGate = jobs[i].Arm == "present";
            d.Defines.AiWarReadsProspect = jobs[i].Arm == "prospect";
            var sim = Simulation.NewGame(d, jobs[i].Seed);
            var log = new ProspectCollector { SweepYears = sweep };
            var r = StatsObserver.Run(sim, years * 365, new StatsCollector[] { log, new WarCollector() }, seed: jobs[i].Seed, parallel: parallel > 1);
            all[i] = new SeedRun { Arm = jobs[i].Arm, Seed = jobs[i].Seed, Log = log, Sim = sim, Stats = r, Hash = r.StateHash, Seconds = t.Elapsed.TotalSeconds };
        });
        if (arms.Length > 1 || arms[0] != "present")
        {
            Console.WriteLine($"Conquest prospects, stage 2: {years} years, seeds {string.Join(",", seeds)}, arms {string.Join(",", arms)}, {data.Map.Count} provinces");
            foreach (var arm in arms)
            {
                var ar = all.Where(x => x.Arm == arm).ToArray();
                Console.WriteLine();
                Console.WriteLine($"==== arm {arm} ====");
                foreach (var r in ar) Console.WriteLine($"  seed {r.Seed}: {r.Log.Decisions.Count} decisions, {r.Log.Wars.Count(w => w.Decision != null)} wars declared by ConsiderWar; {r.Seconds:F0} s; hash {r.Hash}");
                Stage2(Console.Out, ar);
                Misses(Console.Out, ar);
            }
            return 0;
        }
        var runs = all;

        var o = Console.Out;
        o.WriteLine($"Conquest prospects beside the present AI's war targets: {years} years, seeds {string.Join(",", seeds)}, {data.Map.Count} provinces");
        foreach (var r in runs)
            o.WriteLine($"  seed {r.Seed}: {r.Log.Decisions.Count} decisions, {r.Log.Decisions.Sum(d => d.Candidates.Count)} targets considered, "
                        + $"{r.Log.Wars.Count(w => w.Decision != null)} wars declared by ConsiderWar ({r.Log.Risings} risings, {r.Log.OtherWars} other); "
                        + $"{r.Log.Sweeps.Count} swept prospects; {r.Seconds:F0} s; hash {r.Hash}");
        o.WriteLine();
        Ranking(o, runs);
        Outcomes(o, runs);
        Causes(o, runs);
        Misses(o, runs);
        Inputs(o, runs);
        if (examples > 0) Examples(o, runs, examples);
        if (csv != null) WriteCsv(csv, runs);
        return 0;
    }

    static string Tag(Simulation sim, int c) => c >= 0 ? sim.State.Countries[c].Tag : "-";
    static string Pct(int a, int b) => b > 0 ? $"{100.0 * a / b,5:F1}%" : "    -";
    static double Median(IEnumerable<double> xs)
    {
        var a = xs.Where(double.IsFinite).OrderBy(x => x).ToArray();
        return a.Length == 0 ? double.NaN : a.Length % 2 == 1 ? a[a.Length / 2] : 0.5 * (a[a.Length / 2 - 1] + a[a.Length / 2]);
    }
    static double Quantile(IEnumerable<double> xs, double q)
    {
        var a = xs.Where(double.IsFinite).OrderBy(x => x).ToArray();
        return a.Length == 0 ? double.NaN : a[Math.Clamp((int)Math.Round(q * (a.Length - 1)), 0, a.Length - 1)];
    }

    static string Binding(ConquestProspect p) =>
        p.Take.Binding != TakeLimit.None ? p.Take.Binding.ToString()
        : p.Keep.Binding != KeepLimit.None ? "Keep:" + p.Keep.Binding
        : p.Worth.Binding != WorthLimit.None ? "Worth:" + p.Worth.Binding
        : p.Take.Verdict == ProspectVerdict.Doubtful ? "Doubtful(relief)" : "None";

    /// <summary>What happened to a war, in the order that explains a failure: land, the aim held, part of it, nothing.</summary>
    static string Fate(ProspectCollector.WarRecord w) =>
        w.End < 0 ? "still fought"
        : w.Ceded.Count > 0 ? "land ceded"
        : w.AimProvinces.Length == 0 ? (w.Outcome == WarResult.AttackersWon ? "won (no land aim)" : "no land aim, not won")
        : w.DaysAllHeld > 0 ? "aim held, no land"
        : w.MaxAimShare > 0 ? "aim partly held"
        : "aim never entered";

    // ------------------------------------------------------------------ (a) ranking

    static void Ranking(TextWriter o, SeedRun[] runs)
    {
        o.WriteLine("(a) The present target value against the prospect");
        int decisions = 0, multi = 0, agree = 0, chosenNo = 0, chosen = 0, bestFiltered = 0, concordant = 0, discordant = 0;
        int cands = 0, scored = 0, territorial = 0;
        var verdictOfChosen = new SortedDictionary<string, int>();
        var perGain = new List<double>();
        var gains = new List<(double Gain, double Receipts)>();
        foreach (var r in runs)
            foreach (var d in r.Log.Decisions)
            {
                decisions++;
                cands += d.Candidates.Count;
                foreach (var c in d.Candidates)
                {
                    if (!double.IsNaN(c.Score)) scored++;
                    if (c.Provinces.Length > 0)
                    {
                        territorial++;
                        gains.Add((c.PresentGain, c.Prospect.Worth.Receipts));
                        if (c.PresentGain > 0) perGain.Add(c.Prospect.Worth.Receipts * 12 / c.PresentGain);
                    }
                }
                if (d.Chosen != null)
                {
                    chosen++;
                    string key = $"{d.Chosen.Prospect.Take.Verdict}/{Binding(d.Chosen.Prospect)}";
                    verdictOfChosen[key] = verdictOfChosen.GetValueOrDefault(key) + 1;
                    if (d.Chosen.Prospect.Take.Verdict == ProspectVerdict.No) chosenNo++;
                }
                var sc = d.Candidates.Where(c => !double.IsNaN(c.Score)).ToList();
                if (sc.Count >= 2 && d.Chosen != null)
                {
                    multi++;
                    var bestP = sc.OrderBy(c => c.Prospect, Comparer<ConquestProspect>.Create(ConquestProspect.CompareForChoice)).First();
                    if (bestP == d.Chosen) agree++;
                    for (int i = 0; i < sc.Count; i++)
                        for (int j = i + 1; j < sc.Count; j++)
                        {
                            int a = sc[i].Score.CompareTo(sc[j].Score);
                            int b = -ConquestProspect.CompareForChoice(sc[i].Prospect, sc[j].Prospect);
                            if (a == 0 || b == 0) continue;
                            if (a == b) concordant++; else discordant++;
                        }
                }
                if (d.Candidates.Count >= 2)
                {
                    var bestAll = d.Candidates.OrderBy(c => c.Prospect, Comparer<ConquestProspect>.Create(ConquestProspect.CompareForChoice)).First();
                    if (double.IsNaN(bestAll.Score) && bestAll.Prospect.Take.Verdict == ProspectVerdict.Yes) bestFiltered++;
                }
            }
        o.WriteLine($"  {decisions} decisions (a realm rolled ConsiderWar), {cands} targets considered, {scored} passed the AI's filters and were scored, {chosen} chosen");
        o.WriteLine($"  Decisions with two or more scored targets: {multi}; the AI's choice is the prospects' first choice in {Pct(agree, multi)}");
        o.WriteLine($"  Pairs of scored targets ordered the same way by score and by prospect: {Pct(concordant, concordant + discordant)} (Kendall tau {(concordant + discordant > 0 ? (double)(concordant - discordant) / (concordant + discordant) : double.NaN):F2})");
        o.WriteLine($"  Decisions where the prospects' first choice (Take: Yes) was dropped by the AI's filters before scoring: {bestFiltered}");
        o.WriteLine($"  The chosen target's prospect: cannot be taken in {Pct(chosenNo, chosen)} of choices");
        foreach (var (k, v) in verdictOfChosen.OrderByDescending(x => x.Value)) o.WriteLine($"      {k,-34} {v,6}  {Pct(v, chosen)}");
        // Population value against the crown's receipts.
        double corr = Correlation(gains.Where(g => g.Gain > 0 && g.Receipts > 0).Select(g => (Math.Log(g.Gain), Math.Log(g.Receipts))).ToList());
        o.WriteLine($"  Territorial targets: {territorial}; crown receipts a year per unit of population value: median {Median(perGain):F3}, "
                    + $"10th–90th percentile {Quantile(perGain, 0.1):F3}–{Quantile(perGain, 0.9):F3}; zero receipts in {Pct(gains.Count(g => g.Receipts <= 1e-9), gains.Count)}");
        o.WriteLine($"  Correlation of log population value with log crown receipts: {corr:F2}");
        o.WriteLine();
    }

    static double Correlation(List<(double X, double Y)> v)
    {
        if (v.Count < 3) return double.NaN;
        double mx = v.Average(p => p.X), my = v.Average(p => p.Y), sxy = 0, sxx = 0, syy = 0;
        foreach (var (x, yy) in v) { sxy += (x - mx) * (yy - my); sxx += (x - mx) * (x - mx); syy += (yy - my) * (yy - my); }
        return sxx > 0 && syy > 0 ? sxy / Math.Sqrt(sxx * syy) : double.NaN;
    }

    // ------------------------------------------------------------------ (b) forecast against outcome

    static void Outcomes(TextWriter o, SeedRun[] runs)
    {
        o.WriteLine("(b) Forecast against outcome, wars declared by ConsiderWar");
        var wars = runs.SelectMany(r => r.Log.Wars.Where(w => w.Decision != null).Select(w => (r, w))).ToList();
        int ended = wars.Count(x => x.w.End >= 0);
        int land = wars.Count(x => x.w.Ceded.Count > 0);
        int won = wars.Count(x => x.w.Outcome == WarResult.AttackersWon);
        o.WriteLine($"  {wars.Count} wars ({ended} ended): land ceded to the attacker in {Pct(land, ended)}, attackers won {Pct(won, ended)}");
        var allWars = runs.SelectMany(r => r.Log.Wars.Where(w => !w.Rising)).ToList();
        o.WriteLine($"  (all wars between realms in the runs, rising excluded: {allWars.Count}; land ceded in {Pct(allWars.Count(w => w.Ceded.Count > 0), allWars.Count(w => w.End >= 0))})");

        var fates = new[] { "land ceded", "aim held, no land", "aim partly held", "aim never entered", "won (no land aim)", "no land aim, not won", "still fought" };
        o.WriteLine();
        o.WriteLine("  By the forecast's binding limit (rows) and what happened (columns):");
        o.Write($"  {"forecast",-22} {"wars",5}");
        foreach (var f in fates) o.Write($" {f,18}");
        o.WriteLine($" {"won",6} {"months",7}");
        foreach (var g in wars.GroupBy(x => $"{x.w.Candidate!.Prospect.Take.Verdict}/{Binding(x.w.Candidate.Prospect)}").OrderByDescending(g => g.Count()))
        {
            var list = g.ToList();
            o.Write($"  {g.Key,-22} {list.Count,5}");
            foreach (var f in fates) o.Write($" {list.Count(x => Fate(x.w) == f),18}");
            var done = list.Where(x => x.w.End >= 0).ToList();
            o.WriteLine($" {Pct(done.Count(x => x.w.Outcome == WarResult.AttackersWon), done.Count),6} {Median(done.Select(x => (x.w.End - x.w.Start) / 30.0)),7:F0}");
        }
        o.Write($"  {"all",-22} {wars.Count,5}");
        foreach (var f in fates) o.Write($" {wars.Count(x => Fate(x.w) == f),18}");
        o.WriteLine();

        // Each limit on its own (a war may fail several).
        o.WriteLine();
        o.WriteLine("  Every limit the forecast found (a war can fail several), and how often such wars took land:");
        foreach (TakeLimit lim in Enum.GetValues<TakeLimit>())
        {
            if (lim == TakeLimit.None) continue;
            var l = wars.Where(x => x.w.Candidate!.Prospect.Take.Limits.Contains(lim)).ToList();
            var done = l.Where(x => x.w.End >= 0).ToList();
            o.WriteLine($"    {lim,-16} {l.Count,5} wars ({Pct(l.Count, wars.Count)})  land ceded in {Pct(done.Count(x => x.w.Ceded.Count > 0), done.Count)}  aim ever held whole {Pct(done.Count(x => x.w.DaysAllHeld > 0), done.Count)}");
        }
        var clear = wars.Where(x => x.w.Candidate!.Prospect.Take.Limits.Count == 0).ToList();
        var clearDone = clear.Where(x => x.w.End >= 0).ToList();
        o.WriteLine($"    {"no limit",-16} {clear.Count,5} wars ({Pct(clear.Count, wars.Count)})  land ceded in {Pct(clearDone.Count(x => x.w.Ceded.Count > 0), clearDone.Count)}  aim ever held whole {Pct(clearDone.Count(x => x.w.DaysAllHeld > 0), clearDone.Count)}");

        // Calibration of the numbers.
        var held = wars.Where(x => x.w.FirstAllHeld >= 0).ToList();
        o.WriteLine();
        o.WriteLine("  Calibration (median of actual / forecast):");
        o.WriteLine($"    days to hold the whole aim, wars that held it ({held.Count}): {Median(held.Select(x => x.w.FirstAllHeld / Math.Max(1, x.w.Candidate!.Prospect.Take.CampaignDays))):F2}"
                    + $"  (forecast median {Median(held.Select(x => x.w.Candidate!.Prospect.Take.CampaignDays)):F0} days, actual {Median(held.Select(x => (double)x.w.FirstAllHeld)):F0})");
        var withLand = wars.Where(x => x.w.Ceded.Count > 0 && x.w.Receipts.Count >= 12).ToList();
        o.WriteLine($"    war length, wars that took land ({wars.Count(x => x.w.Ceded.Count > 0)}): {Median(wars.Where(x => x.w.Ceded.Count > 0).Select(x => (x.w.End - x.w.Start) / Math.Max(1, x.w.Candidate!.Prospect.Take.PeaceDays))):F2}");
        o.WriteLine($"    crown receipts in the first year after the peace, wars that took land ({withLand.Count}): "
                    + $"{Median(withLand.Select(x => x.w.Receipts.Take(12).Sum() / Math.Max(1e-9, 12 * ReceiptsForecastFor(x.w)))):F2}");
        var fiveY = wars.Where(x => x.w.Ceded.Count > 0 && x.w.Receipts.Count >= 60).ToList();
        var tenY = wars.Where(x => x.w.Ceded.Count > 0 && x.w.Receipts.Count >= 120).ToList();
        o.WriteLine($"    receipts in year 5 ({fiveY.Count}): {Median(fiveY.Select(x => x.w.Receipts.Skip(48).Take(12).Sum() / Math.Max(1e-9, 12 * ReceiptsForecastFor(x.w)))):F2};"
                    + $" year 10 ({tenY.Count}): {Median(tenY.Select(x => x.w.Receipts.Skip(108).Take(12).Sum() / Math.Max(1e-9, 12 * ReceiptsForecastFor(x.w)))):F2};"
                    + $" kept ten years: {Pct(tenY.Count(x => !x.w.Lost), tenY.Count)}");
        var keptY = tenY.Where(x => x.w.Candidate!.Prospect.Keep.Verdict == ProspectVerdict.Yes).ToList();
        var keptN = tenY.Where(x => x.w.Candidate!.Prospect.Keep.Verdict != ProspectVerdict.Yes).ToList();
        o.WriteLine($"    kept ten years by the keep forecast: Yes {Pct(keptY.Count(x => !x.w.Lost), keptY.Count)} of {keptY.Count}, Doubtful or No {Pct(keptN.Count(x => !x.w.Lost), keptN.Count)} of {keptN.Count}");
        var fails = wars.Where(x => x.w.End >= 0).ToList();
        int predFail = fails.Count(x => FailsBeforePeace(x.w.Candidate!.Prospect));
        int actFail = fails.Count(x => x.w.StraitsMonths > 0);
        int both = fails.Count(x => FailsBeforePeace(x.w.Candidate!.Prospect) && x.w.StraitsMonths > 0);
        o.WriteLine($"    the treasury: forecast to fail before the peace in {predFail} wars, in straits during the war in {actFail}, both in {both}");
        var straits = fails.Where(x => x.w.StraitsMonths > 0).ToList();
        if (straits.Count > 0)
            o.WriteLine($"      the wars in straits: first in straits in month {Median(straits.Select(x => (double)x.w.FirstStraitsMonth)):F0} (median), lasting {Median(straits.Select(x => (double)x.w.Months)):F0} months"
                        + $" against a forecast peace in month {Median(straits.Select(x => x.w.Candidate!.Prospect.Worth.WarMonths)):F0}; {Pct(straits.Count(x => x.w.Ceded.Count == 0 && x.w.MaxAimShare == 0), straits.Count)} never entered the aim");
        o.WriteLine($"    extra army upkeep a month: forecast median {Median(fails.Select(x => x.w.Candidate!.Prospect.Worth.ExtraUpkeep)):F2}, actual median {Median(fails.Select(x => x.w.Months > 0 ? x.w.UpkeepSum / x.w.Months - x.w.UpkeepStart : double.NaN)):F2}");
        o.WriteLine();
    }

    /// <summary>
    /// Why a war declared by the AI ended without land, by the forecast's first binding limit, the means split by
    /// whether the budget keeps any regiment at all; for wars the forecast found takeable, what happened instead.
    /// </summary>
    static string Cause(ProspectCollector.WarRecord w)
    {
        var p = w.Candidate!.Prospect;
        var t = p.Take;
        return t.Binding switch
        {
            TakeLimit.TooFewMen when t.WarRegiments == 0 => "no means: the budget keeps no regiment at war",
            TakeLimit.TooFewMen => "no means: too few men to hold a siege",
            TakeLimit.RouteCannotFeed => "no means: hunger on the way",
            TakeLimit.Outmatched => "outmatched: the other side is stronger",
            TakeLimit.NoRoute => "no route",
            TakeLimit.NoMoney => "no money",
            TakeLimit.NoBacking => "no backing: the lords refuse the war rate",
            TakeLimit.SecondSeason => "winter: a second season needed",
            _ => w.AimProvinces.Length == 0 ? "takeable; no land named"
                : w.DaysAllHeld > 0 ? "takeable; aim held, the peace gave no land"
                : w.MaxAimShare > 0 ? "takeable; aim only partly held"
                : "takeable; aim never entered",
        };
    }

    static void Causes(TextWriter o, SeedRun[] runs)
    {
        var wars = runs.SelectMany(r => r.Log.Wars.Where(w => w.Decision != null && w.End >= 0)).ToList();
        var none = wars.Where(w => w.Ceded.Count == 0).ToList();
        o.WriteLine($"(b2) The {none.Count} ended wars of {wars.Count} ({Pct(none.Count, wars.Count)}) that ceded no land to the attacker, war by war by cause (wars.csv lists each):");
        foreach (var g in none.GroupBy(Cause).OrderByDescending(g => g.Count()))
        {
            int all = wars.Count(w => Cause(w) == g.Key);
            o.WriteLine($"    {g.Key,-48} {g.Count(),5}  {Pct(g.Count(), none.Count)} of the failures  (of {all} such wars {Pct(all - g.Count(), all)} took land)");
        }
        var early = wars.Where(w => w.Start < runs[0].Log.StartDay + 20 * 365).ToList();
        var late = wars.Where(w => w.Start >= runs[0].Log.StartDay + 80 * 365).ToList();
        if (late.Count > 0)
            o.WriteLine($"    first 20 years: land in {Pct(early.Count(w => w.Ceded.Count > 0), early.Count)}, no means in {Pct(early.Count(w => Cause(w).StartsWith("no means")), early.Count)};"
                        + $" years 80+: land in {Pct(late.Count(w => w.Ceded.Count > 0), late.Count)}, no means in {Pct(late.Count(w => Cause(w).StartsWith("no means")), late.Count)}");
        var tooFew = wars.Where(w => w.Candidate!.Prospect.Take.Binding == TakeLimit.TooFewMen).ToList();
        if (tooFew.Count > 0)
            o.WriteLine($"    In the wars without the means, the present AI's strength counted a median {Median(tooFew.Select(w => w.Candidate!.Prospect.Take.ReserveShareOfStrength)):P0} of the attacker's strength from reserve manpower it could not pay to raise");
        o.WriteLine();
    }

    static bool FailsBeforePeace(ConquestProspect p) => p.Take.Limits.Contains(TakeLimit.NoMoney) || p.Take.Limits.Contains(TakeLimit.NoBacking);

    /// <summary>The forecast's receipts for the provinces actually ceded (the forecast is per province of the aim).</summary>
    static double ReceiptsForecastFor(ProspectCollector.WarRecord w)
    {
        double sum = 0;
        foreach (var pp in w.Candidate!.Prospect.Provinces) if (w.Ceded.Contains(pp.Province)) sum += pp.Receipts;
        return sum;
    }

    // ------------------------------------------------------------------ (c) misses

    static void Misses(TextWriter o, SeedRun[] runs)
    {
        o.WriteLine("(c) Misses");
        var wars = runs.SelectMany(r => r.Log.Wars.Where(w => w.Decision != null)).ToList();
        var no = wars.Where(w => w.Candidate!.Prospect.Take.Verdict == ProspectVerdict.No).ToList();
        o.WriteLine($"  Wars declared that the prospect says cannot be taken: {no.Count} of {wars.Count} ({Pct(no.Count, wars.Count)})");
        foreach (var g in no.GroupBy(w => w.Candidate!.Prospect.Take.Binding).OrderByDescending(g => g.Count()))
            o.WriteLine($"    {g.Key,-16} {g.Count(),5}  of which took land: {g.Count(w => w.Ceded.Count > 0)}");
        var unpaid = wars.Where(w => w.Candidate!.Prospect.Worth.Verdict == ProspectVerdict.No).ToList();
        o.WriteLine($"  Wars declared whose land would not pay the crown within ten years: {unpaid.Count} ({Pct(unpaid.Count, wars.Count)});"
                    + $" with no land named (tribute, homage, humbling): {wars.Count(w => w.Candidate!.Provinces.Length == 0)}");
        var sweeps = runs.SelectMany(r => r.Log.Sweeps).ToList();
        var worth = sweeps.Where(e => e.Worthwhile).ToList();
        o.WriteLine($"  Swept prospects (every realm at peace, each neighbour it may attack, its best province): {sweeps.Count}");
        o.WriteLine($"    take Yes {Pct(sweeps.Count(e => e.Prospect.Take.Verdict == ProspectVerdict.Yes), sweeps.Count)}, keep Yes {Pct(sweeps.Count(e => e.Prospect.Keep.Verdict == ProspectVerdict.Yes), sweeps.Count)}, worth Yes {Pct(sweeps.Count(e => e.Prospect.Worth.Verdict == ProspectVerdict.Yes), sweeps.Count)}; all three: {worth.Count}");
        foreach (var g in sweeps.GroupBy(e => Binding(e.Prospect)).OrderByDescending(g => g.Count()))
            o.WriteLine($"      {g.Key,-22} {g.Count(),6}  {Pct(g.Count(), sweeps.Count)}");
        o.WriteLine($"  Worthwhile prospects (all three Yes) the AI never considered before the next sweep: {worth.Count(e => !e.PairConsidered)} of {worth.Count}");
        o.WriteLine($"    the realm never rolled ConsiderWar in that time: {worth.Count(e => !e.TakerConsidered)}; rolled but did not look at this neighbour: {worth.Count(e => e.TakerConsidered && !e.PairConsidered)};"
                    + $" looked and chose it: {worth.Count(e => e.PairChosen)}; looked, scored it and chose another or none: {worth.Count(e => e.PairScored && !e.PairChosen)};"
                    + $" looked and dropped it before scoring (odds, justification, truce): {worth.Count(e => e.PairConsidered && !e.PairScored)}");
        o.WriteLine();
    }

    // ------------------------------------------------------------------ stage 2: the comparison

    /// <summary>Did the taker fight this target within five years of the decision, and what came of it?</summary>
    static ProspectCollector.WarRecord? LaterWar(SeedRun r, int day, int taker, int target) =>
        r.Log.Wars.Where(w => w.Attacker == taker && w.Defender == target && w.Start >= day && w.Start <= day + 5 * 365).OrderBy(w => w.Start).FirstOrDefault();

    /// <summary>Did the province change hands within five years (to the taker, or to anyone)?</summary>
    static (bool ToTaker, bool ToOther) Moved(SeedRun r, int day, int taker, int province)
    {
        bool t = false, o = false;
        foreach (var c in r.Sim.State.Diplomacy.Cessions)
        {
            if (c.Province != province || c.Day < day || c.Day > day + 5 * 365) continue;
            if (c.To == taker) t = true; else o = true;
        }
        return (t, o);
    }

    static string Outcome(IEnumerable<ProspectCollector.WarRecord> ws)
    {
        var l = ws.ToList();
        var done = l.Where(w => w.End >= 0).ToList();
        return $"{l.Count,5} wars: land ceded to the attacker {Pct(done.Count(w => w.Ceded.Count > 0), done.Count)}, attackers won {Pct(done.Count(w => w.Outcome == WarResult.AttackersWon), done.Count)},"
               + $" aim ever held whole {Pct(done.Count(w => w.DaysAllHeld > 0), done.Count)}, in straits {Pct(done.Count(w => w.StraitsMonths > 0), done.Count)},"
               + $" median {Median(done.Select(w => (w.End - w.Start) / 30.0)):F0} months; land kept ten years {Pct(l.Count(w => w.Ceded.Count > 0 && w.Receipts.Count >= 120 && !w.Lost), l.Count(w => w.Ceded.Count > 0 && w.Receipts.Count >= 120))}";
    }

    static void Stage2(TextWriter o, SeedRun[] runs)
    {
        o.WriteLine("(d) The decisions against the forecast (stage 2: forces by source, money by who holds it)");
        var wars = runs.SelectMany(r => r.Log.Wars.Where(w => w.Decision != null).Select(w => (r, w))).ToList();
        bool Losing(ConquestProspect p) => p.Take.Verdict == ProspectVerdict.No;
        bool Worth(ConquestProspect p) => p.Take.Verdict == ProspectVerdict.Yes && p.Keep.Verdict == ProspectVerdict.Yes && p.Worth.Verdict == ProspectVerdict.Yes;
        o.WriteLine($"  Wars the decision starts: {wars.Count}");
        o.WriteLine($"    the forecast calls them losing (take No): {Outcome(wars.Where(x => Losing(x.w.Candidate!.Prospect)).Select(x => x.w))}");
        foreach (var g in wars.Where(x => Losing(x.w.Candidate!.Prospect)).GroupBy(x => x.w.Candidate!.Prospect.Take.Binding).OrderByDescending(g => g.Count()))
            o.WriteLine($"      {g.Key,-16} {Outcome(g.Select(x => x.w))}");
        o.WriteLine($"    takeable, doubtful:             {Outcome(wars.Where(x => x.w.Candidate!.Prospect.Take.Verdict == ProspectVerdict.Doubtful).Select(x => x.w))}");
        o.WriteLine($"    takeable, yes:                  {Outcome(wars.Where(x => x.w.Candidate!.Prospect.Take.Verdict == ProspectVerdict.Yes).Select(x => x.w))}");
        o.WriteLine($"    all three yes (worth it):       {Outcome(wars.Where(x => Worth(x.w.Candidate!.Prospect)).Select(x => x.w))}");

        // Declined: targets the forecast calls worth it that the decision passed over.
        var declined = new List<(SeedRun R, ProspectCollector.Decision D, ProspectCollector.Candidate C, string Why)>();
        foreach (var r in runs)
            foreach (var d in r.Log.Decisions)
                foreach (var c in d.Candidates)
                {
                    if (!Worth(c.Prospect) || (c.Chosen && d.War != null)) continue;
                    string why = c.Chosen ? (d.PutOff ? "chosen, put off: the lords would not follow" : "chosen, not declared")
                        : double.IsNaN(c.Score) ? "dropped by the filters before scoring"
                        : c.Score <= 0 ? "scored at or below zero"
                        : d.Chosen != null ? "scored, another target chosen" : "scored, none chosen";
                    declined.Add((r, d, c, why));
                }
        int puts = runs.Sum(r => r.Log.Decisions.Count(d => d.PutOff));
        o.WriteLine($"  Targets the forecast calls worth it (take, keep and worth Yes) that the decision declined: {declined.Count} (decisions put off by the lords' gate, any target: {puts})");
        foreach (var g in declined.GroupBy(x => x.Why).OrderByDescending(g => g.Count()))
        {
            var l = g.ToList();
            int fought = 0, foughtLand = 0, toTaker = 0, toOther = 0, otherWar = 0, otherLand = 0, followed = 0;
            foreach (var (r, d, c, _) in l)
            {
                if (d.Day + 5 * 365 > r.Log.EndDay) continue;
                followed++;
                var later = LaterWar(r, d.Day, d.Taker, c.Target);
                if (later != null) { fought++; if (later.Ceded.Count > 0) foughtLand++; }
                if (c.Provinces.Length > 0)
                {
                    var (t, oth) = Moved(r, d.Day, d.Taker, c.Provinces[0]);
                    if (t) toTaker++;
                    if (oth) toOther++;
                }
                if (d.War != null) { otherWar++; if (d.War.Ceded.Count > 0) otherLand++; }
            }
            o.WriteLine($"    {g.Key,-46} {l.Count,6}; followed five years {followed}: the taker fought this target {Pct(fought, followed)} (took land {foughtLand}),"
                        + $" the province went to the taker {Pct(toTaker, followed)}, to another {Pct(toOther, followed)}; the war declared instead {otherWar} (took land {otherLand})");
        }

        // The war rows (WarCollector, as the plausibility harness reports them).
        double M(string id) => Median(runs.Select(r => r.Stats.Metrics.TryGetValue(id, out var m) && m.Value is double v ? v : double.NaN));
        o.WriteLine($"  Major wars a decade {M("war.wars_per_decade_major"):F2}, minor {M("war.wars_per_decade_minor"):F2}, all {M("war.wars_per_country_decade"):F2};"
                    + $" years at war, majors {M("war.at_war_share_major"):P0}, minors {M("war.at_war_share_minor"):P0}; land changed hands a decade {M("war.provinces_changed_per_decade"):P1} (medians over seeds)");
        o.WriteLine();
    }

    // ------------------------------------------------------------------ inputs to replace

    static void Inputs(TextWriter o, SeedRun[] runs)
    {
        o.WriteLine("Inputs read from true state (a later stage must replace them with reports) and not modelled, in the evidence of declared wars:");
        var counts = new SortedDictionary<string, int>();
        foreach (var r in runs)
            foreach (var w in r.Log.Wars)
                if (w.Candidate != null)
                    foreach (var f in w.Candidate.Prospect.Facts.Where(f => f.Source is FactSource.TrueState or FactSource.NotModelled))
                    {
                        string key = $"{f.Source,-11} {f.Question,-5} {Generic(f.Text)}";
                        counts[key] = counts.GetValueOrDefault(key) + 1;
                    }
        foreach (var (k, v) in counts.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal).Take(30)) o.WriteLine($"  {v,6}  {k}");
        o.WriteLine();
    }

    /// <summary>A fact's text with names and numbers stripped, to count kinds of facts.</summary>
    static string Generic(string text)
    {
        var sb = new StringBuilder();
        bool inNum = false;
        foreach (char ch in text)
        {
            if (char.IsDigit(ch) || ch == ',' && inNum || ch == '.' && inNum) { if (!inNum) sb.Append('#'); inNum = true; continue; }
            inNum = false;
            sb.Append(ch);
        }
        var t = sb.ToString();
        int colon = t.IndexOf(':');
        return t.Length > 90 ? t[..90] + "…" : t;
    }

    // ------------------------------------------------------------------ the debug listing

    static void Examples(TextWriter o, SeedRun[] runs, int n)
    {
        o.WriteLine($"Evidence of the first {n} declared wars (seed {runs[0].Seed}):");
        var sim = runs[0].Sim;
        foreach (var w in runs[0].Log.Wars.Where(w => w.Candidate != null).Take(n))
        {
            var p = w.Candidate!.Prospect;
            o.WriteLine($"  War {w.Id}, {new Date(w.Start).ToShort()}: {sim.CountryName(w.Attacker)} ({Tag(sim, w.Attacker)}) against {sim.CountryName(w.Defender)} ({Tag(sim, w.Defender)}), {w.Aim}"
                        + $" [{string.Join(", ", p.Objective.Select(sim.ProvinceName))}]; the AI's score {w.Candidate.Score:F2} on population value {w.Candidate.PresentGain:F0}");
            o.WriteLine($"    Take: {ConquestProspect.Say(p.Take.Verdict, p.Take.Binding.ToString())}  Keep: {ConquestProspect.Say(p.Keep.Verdict, p.Keep.Binding.ToString())}  Worth: {ConquestProspect.Say(p.Worth.Verdict, p.Worth.Binding.ToString())}");
            foreach (var f in p.Facts) o.WriteLine($"      [{f.Question}, {f.Source}] {f.Text}");
            o.WriteLine($"    Outcome: {(w.End >= 0 ? $"{w.Outcome} after {(w.End - w.Start) / 30} months" : "still fought")}; {Fate(w)}; aim held at most {w.MaxAimShare:P0}"
                        + $"{(w.Ceded.Count > 0 ? $"; receipts year 1 {w.Receipts.Take(12).Sum():F1} (forecast {12 * ReceiptsForecastFor(w):F1})" : "")}");
        }
        o.WriteLine();
    }

    // ------------------------------------------------------------------ CSV

    static void WriteCsv(string dir, SeedRun[] runs)
    {
        Directory.CreateDirectory(dir);
        var inv = CultureInfo.InvariantCulture;
        string F(double v) => double.IsFinite(v) ? v.ToString("0.####", inv) : "";
        using (var w = new StreamWriter(Path.Combine(dir, "decisions.csv")))
        {
            w.WriteLine("seed,day,taker,target,aim,provinces,gain,score,chosen,war,take,take_binding,take_limits,keep,keep_binding,worth,worth_binding,receipts,receipts_now,output,first_year,five_years,ten_years,"
                        + "fail_month,fail_month_no_war_rate,war_rate_granted,campaign_days,season_left,peace_days,operable,muster,relief,our_strength,their_strength,over_sea,lift,route_days,bottleneck_feeds,war_regiments,regiment_cap,forts_on_route,siege_days,reserve_share,domain,through_lords");
            foreach (var r in runs)
                foreach (var d in r.Log.Decisions)
                    foreach (var c in d.Candidates)
                    {
                        var p = c.Prospect; var t = p.Take;
                        w.WriteLine(string.Join(",", r.Seed, d.Day, Tag(r.Sim, d.Taker), Tag(r.Sim, c.Target), c.Aim, c.Provinces.Length, F(c.PresentGain), F(c.Score), c.Chosen ? 1 : 0,
                            d.War != null && c.Chosen ? d.War.Id : -1, t.Verdict, t.Binding, string.Join("|", t.Limits), p.Keep.Verdict, p.Keep.Binding, p.Worth.Verdict, p.Worth.Binding,
                            F(p.Worth.Receipts), F(p.Worth.ReceiptsNow), F(p.Worth.GrossOutput), F(p.Worth.FirstYear), F(p.Worth.FiveYears), F(p.Worth.TenYears),
                            t.FailureMonth, t.FailureMonthNoWarRate, t.WarRateGranted ? 1 : 0, F(t.CampaignDays), F(t.SeasonDaysLeft), F(t.PeaceDays), F(t.OperableMen), F(t.MusterMen), F(t.ReliefMen),
                            F(t.OurStrength), F(t.TheirStrength), t.OverSea ? 1 : 0, F(t.LiftMen), F(t.RouteDays), F(t.BottleneckFeeds), t.WarRegiments, $"\"{t.RegimentCap}\"", t.HostileFortsOnRoute, F(t.SiegeDays),
                            F(t.ReserveShareOfStrength), p.Keep.Domain, p.Keep.ThroughLords));
                    }
        }
        using (var w = new StreamWriter(Path.Combine(dir, "wars.csv")))
        {
            w.WriteLine("seed,war,start,end,attacker,defender,aim,justified,declared_by_ai,take,take_binding,take_limits,keep,worth,fate,outcome,months,max_aim_share,days_all_held,first_all_held,"
                        + "ceded,forecast_campaign_days,forecast_peace_days,forecast_receipts,receipts_y1,receipts_y5,receipts_y10,months_followed,kept,straits_months,first_straits_month,forecast_fail_month,"
                        + "upkeep_start,upkeep_mean,forecast_extra_upkeep,peak_men,men_start,debt_start,debt_end,war_regiments,muster,arrival,cause");
            foreach (var r in runs)
                foreach (var x in r.Log.Wars)
                {
                    var p = x.Candidate?.Prospect;
                    w.WriteLine(string.Join(",", r.Seed, x.Id, x.Start, x.End, Tag(r.Sim, x.Attacker), Tag(r.Sim, x.Defender), x.Aim, x.Justified ? 1 : 0, x.Decision != null ? 1 : 0,
                        p?.Take.Verdict.ToString() ?? "", p?.Take.Binding.ToString() ?? "", p != null ? string.Join("|", p.Take.Limits) : "", p?.Keep.Verdict.ToString() ?? "", p?.Worth.Verdict.ToString() ?? "",
                        $"\"{Fate(x)}\"", x.Outcome, x.Months, F(x.MaxAimShare), x.DaysAllHeld, x.FirstAllHeld, x.Ceded.Count,
                        F(p?.Take.CampaignDays ?? double.NaN), F(p?.Take.PeaceDays ?? double.NaN), F(p != null ? ReceiptsForecastFor(x) : double.NaN),
                        F(x.Receipts.Count >= 12 ? x.Receipts.Take(12).Sum() : double.NaN), F(x.Receipts.Count >= 60 ? x.Receipts.Skip(48).Take(12).Sum() : double.NaN),
                        F(x.Receipts.Count >= 120 ? x.Receipts.Skip(108).Take(12).Sum() : double.NaN), x.Receipts.Count, x.Ceded.Count > 0 ? (x.Lost ? 0 : 1) : -1,
                        x.StraitsMonths, x.FirstStraitsMonth, p?.Take.FailureMonth ?? -1,
                        F(x.UpkeepStart), F(x.Months > 0 ? x.UpkeepSum / x.Months : double.NaN), F(p?.Worth.ExtraUpkeep ?? double.NaN), F(x.PeakMen), F(x.MenStart), F(x.DebtStart), F(x.DebtEnd),
                        p?.Take.WarRegiments ?? -1, F(p?.Take.MusterMen ?? double.NaN), F(p?.Take.OperableMen ?? double.NaN), $"\"{(p != null ? Cause(x) : "")}\""));
                }
        }
        using (var w = new StreamWriter(Path.Combine(dir, "sweep.csv")))
        {
            w.WriteLine("seed,day,taker,target,province,take,take_binding,take_limits,keep,keep_binding,worth,worth_binding,receipts,first_year,ten_years,worthwhile,taker_considered,pair_considered,pair_chosen,pair_scored");
            foreach (var r in runs)
                foreach (var e in r.Log.Sweeps)
                {
                    var p = e.Prospect;
                    w.WriteLine(string.Join(",", r.Seed, e.Day, Tag(r.Sim, e.Taker), Tag(r.Sim, e.Target), e.Province, p.Take.Verdict, p.Take.Binding, string.Join("|", p.Take.Limits),
                        p.Keep.Verdict, p.Keep.Binding, p.Worth.Verdict, p.Worth.Binding, F(p.Worth.Receipts), F(p.Worth.FirstYear), F(p.Worth.TenYears),
                        e.Worthwhile ? 1 : 0, e.TakerConsidered ? 1 : 0, e.PairConsidered ? 1 : 0, e.PairChosen ? 1 : 0, e.PairScored ? 1 : 0));
                }
        }
        Console.WriteLine($"Wrote decisions.csv, wars.csv and sweep.csv to {dir}");
    }
}
