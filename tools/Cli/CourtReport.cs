using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// <c>p1337 court [--world earth] [--seeds 1,2,3] [--years 10] [--off] [--list 6]</c>: runs games with court commitments
/// on (Commitments.cs; docs/design/court_experiment.md, step 3) and prints, per seed: how often holders named a
/// condition, declined to treat, found the envoy without authority, were confirmed or refused by the court, and were
/// settled over; what arrived at the first collection against what was promised and expected, by cause; how affected
/// outsiders (the giver's allies and guarantors, claimants of the seat, neighbours of the seat) answered within a year,
/// secured and unsecured transfers apart; and the treasurer's error by course (CounselLog, with the court's plan for
/// its men). <c>--off</c> runs the same games without commitments (the treasurer only, for comparison).
/// </summary>
static class CourtReport
{
    sealed class Watch
    {
        public Commitment C = null!;
        public int Signed;
        public bool Secured;
        public HashSet<int> Allies = new(), Claimants = new(), Neighbours = new();
        public HashSet<int> AtWarThen = new();
        public HashSet<int> Fought = new(), Allied = new(), Guaranteed = new();
        public Dictionary<int, double> FearThen = new(), FearYear = new();
        /// <summary>The same crown in the eyes of every other living realm (a baseline): mean threat at the signing and a year on.</summary>
        public double RestThen, RestYear;
        public int Rest;
        public bool Done;
        public IEnumerable<int> All => Allies.Concat(Claimants).Concat(Neighbours).Distinct();
    }

    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        var seeds = (opts.TryGetValue("seeds", out var ss) ? ss : opts.GetValueOrDefault("seed", "1")).Split(',').Select(ulong.Parse).ToList();
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 10;
        int list = opts.TryGetValue("list", out var l) ? int.Parse(l) : 6;
        bool off = opts.ContainsKey("off");
        var allWatches = new List<Watch>();
        var allEntries = new List<CounselEntry>();
        var collected = new List<Commitment>();
        var totals = new CommitmentCounts();
        int heardByCourt = 0; // conditions put to the grantor's court itself (it received the offer: no envoy of its own)
        foreach (var seed in seeds)
        {
            var sim = Simulation.NewGame(data, seed);
            if (!off) sim.StartCommitments();
            var log = sim.CounselLog = new CounselLog();
            var watches = new List<Watch>();
            var seen = new HashSet<int>();
            for (int i = 0; i < years * 365; i++)
            {
                sim.Tick();
                log.Observe(sim);
                if (!off) Follow(sim, watches, seen);
            }
            allEntries.AddRange(log.Entries);
            allWatches.AddRange(watches);
            if (off) { Console.WriteLine($"seed {seed}: {years} years without commitments; {log.Entries.Count} peace offers advised"); continue; }
            var cs = sim.State.Commitments!;
            var k = cs.Counts;
            Console.WriteLine($"seed {seed}: {years} years. Offers on which holders spoke {k.Missions}; conditions heard {k.Heard} (the envoy's kinsman heard first {k.KinFirst}); " +
                              $"declined to treat {k.Declined}; envoy accepted {k.EnvoyBound}; referred to the court {k.Referred} (receiver waited {k.HeldOffers}): " +
                              $"confirmed {k.CourtConfirmed}, refused {k.CourtRefused}, no answer in time {k.LapsedReplies}");
            Console.WriteLine($"  peace signed with the holder's assent {k.Settled}, over his head {k.OverHead}; lapsed (no peace moved the seat) {k.Lapsed}; " +
                              $"first collections {k.Collected} (short of the promise {k.Short}); void before it {k.Void}; confirmations broken by the crown {k.Broken}");
            var named = cs.Open.Concat(cs.Closed).GroupBy(c => c.Privilege).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}");
            Console.WriteLine($"  privileges named: {string.Join(", ", named)}; still open {cs.Open.Count}");
            foreach (var c in cs.Closed.Where(c => c.Stage == CommitmentStage.Collected)) collected.Add(c);
            foreach (var c in cs.Closed.Concat(cs.Open).Where(c => c.Stage is CommitmentStage.Collected or CommitmentStage.Void).Take(list))
                Console.WriteLine("    " + Line(sim, c));
            Add(totals, k);
            heardByCourt += cs.Open.Concat(cs.Closed).Count(c => c.Envoy < 0 && c.By != CommitmentBy.Envoy && c.Stage != CommitmentStage.Declined && !c.Why.Contains("stands by"));
        }

        if (!off)
        {
            Console.WriteLine();
            Console.WriteLine($"All seeds: conditions heard {totals.Heard}; holders declined to treat {totals.Declined} ({Pct(totals.Declined, totals.Heard)}); " +
                              $"accepted by an envoy {totals.EnvoyBound}; referred to a court {totals.Referred} ({Pct(totals.Referred, totals.Heard)}: the envoy without authority {totals.Referred - heardByCourt}, the grantor received the offer and heard it itself {heardByCourt}): " +
                              $"confirmed {totals.CourtConfirmed}, refused {totals.CourtRefused}, no answer in time {totals.LapsedReplies}");
            Console.WriteLine($"  transfers with a condition: with the holder's assent {totals.Settled}, over his head {totals.OverHead} ({Pct(totals.OverHead, totals.Settled + totals.OverHead)})");
            var sec = collected.Where(c => c.Promised > 0).ToList();
            var uns = collected.Where(c => c.Promised <= 0).ToList();
            Console.WriteLine($"First collection, secured ({sec.Count}): delivered {Sum(sec, c => c.Delivered)} against promised {Sum(sec, c => c.Promised)} ({Ratio(sec, c => c.Delivered, c => c.Promised)}) " +
                              $"and expected {Sum(sec, c => c.Expected)} ({Ratio(sec, c => c.Delivered, c => c.Expected)}); short of the promise {sec.Count(c => c.Shortfall > 1e-9)}, by {Sum(sec, c => c.Shortfall)} in all; " +
                              $"delivered nothing {sec.Count(c => c.Delivered <= 1e-9)}");
            Console.WriteLine($"First collection, unsecured ({uns.Count}): delivered {Sum(uns, c => c.Delivered)} against expected under the custom {Sum(uns, c => c.Without)} ({Ratio(uns, c => c.Delivered, c => c.Without)}); " +
                              $"with the privilege confirmed the forecast was {Sum(uns, c => c.Expected)}; delivered nothing {uns.Count(c => c.Delivered <= 1e-9)}");
            foreach (var (name, group) in new[] { ("secured", sec), ("unsecured", uns) })
            {
                var causes = group.SelectMany(c => c.Variance).GroupBy(v => v.Cause).OrderBy(g => g.Key).Select(g => $"{g.Key} {Sg(g.Sum(v => v.Value))}");
                Console.WriteLine($"  {name}: delivered less expected, by cause: {string.Join(", ", causes)}");
            }
            Outsiders(allWatches);
        }
        Treasurer(allEntries);
        return 0;
    }

    static void Add(CommitmentCounts t, CommitmentCounts k)
    {
        foreach (var f in typeof(CommitmentCounts).GetFields())
            if (f.FieldType == typeof(double)) f.SetValue(t, (double)f.GetValue(t)! + (double)f.GetValue(k)!);
            else f.SetValue(t, (int)f.GetValue(t)! + (int)f.GetValue(k)!);
    }

    static string Pct(int a, int b) => b > 0 ? $"{100.0 * a / b:F0}%" : "-";
    static string Sum(List<Commitment> l, Func<Commitment, double> f) => l.Sum(f).ToString("F1");

    static string Ratio(List<Commitment> l, Func<Commitment, double> a, Func<Commitment, double> b)
    {
        double y = l.Sum(b);
        return y > 1e-9 ? $"{100 * l.Sum(a) / y:F0}%" : "-";
    }

    static string Line(Simulation sim, Commitment c)
    {
        var l = sim.State.Realm.Lords[c.Holder];
        string causes = string.Join(", ", c.Variance.Select(v => $"{v.Cause} {Sg(v.Value)}"));
        return $"#{c.Id} {new Date(c.Made).ToShort()} {sim.LordName(l)} ({sim.State.Countries[c.From].Tag}->{sim.State.Countries[c.Grantor].Tag}), {c.Privilege}: {sim.StageText(c)}" +
               (c.Stage == CommitmentStage.Collected ? $"; promised {c.Promised:F2}, expected {(c.Promised > 0 ? c.Expected : c.Without):F2}, delivered {c.Delivered:F2}" + (causes.Length > 0 ? $" [{causes}]" : "") : "") +
               (c.Why.Length > 0 ? $" ({c.Why})" : "");
    }

    // ---------------------------------------------------------------- outsiders

    /// <summary>Starts watching each transfer the day it is signed, and follows its outsiders for a year. Reads stored state only.</summary>
    static void Follow(Simulation sim, List<Watch> watches, HashSet<int> seen)
    {
        var st = sim.State;
        foreach (var c in st.Commitments!.Open.Concat(st.Commitments.Closed))
        {
            if (c.Signed < 0 || c.Stage is not (CommitmentStage.Settled or CommitmentStage.Unsecured or CommitmentStage.Collected) || !seen.Add(c.Id)) continue;
            var w = new Watch { C = c, Signed = c.Signed, Secured = c.Promised > 0 };
            int giver = c.From, grantor = c.Grantor;
            var dip = st.Diplomacy;
            foreach (var a in dip.Alliances) { if (a.A == giver) w.Allies.Add(a.B); if (a.B == giver) w.Allies.Add(a.A); }
            foreach (var g in dip.Guarantees) if (g.Protected == giver) w.Allies.Add(g.Guarantor);
            foreach (var pc in dip.ProvinceClaims ?? new()) if (pc.Province == c.Seat) w.Claimants.Add(pc.Claimant);
            foreach (var x in dip.Cessions) if (x.Province == c.Seat && x.From != grantor) w.Claimants.Add(x.From);
            foreach (int n in sim.Map.Provinces[c.Seat].Neighbors) { int o = st.Provinces[n].Owner; if (o >= 0) w.Neighbours.Add(o); }
            foreach (var set in new[] { w.Allies, w.Claimants, w.Neighbours }) { set.Remove(giver); set.Remove(grantor); set.RemoveWhere(x => !st.Countries[x].Alive); }
            foreach (int o in w.All)
            {
                if (Enemies(st, o, grantor)) w.AtWarThen.Add(o);
                w.FearThen[o] = Fear(st, o, grantor);
            }
            var rest = Others(st, w).ToList();
            w.Rest = rest.Count;
            w.RestThen = rest.Count > 0 ? rest.Average(o => Fear(st, o, grantor)) : 0;
            watches.Add(w);
        }
        foreach (var w in watches)
        {
            if (w.Done) continue;
            int grantor = w.C.Grantor, giver = w.C.From;
            foreach (int o in w.All)
            {
                if (!st.Countries[o].Alive) continue;
                if (!w.AtWarThen.Contains(o) && Enemies(st, o, grantor)) w.Fought.Add(o);
                foreach (var a in st.Diplomacy.Alliances)
                    if (a.Since > w.Signed && ((a.A == o && a.B == giver) || (a.B == o && a.A == giver))) w.Allied.Add(o);
                foreach (var g in st.Diplomacy.Guarantees)
                    if (g.Since > w.Signed && g.Guarantor == o && g.Protected == giver) w.Guaranteed.Add(o);
            }
            if (st.Day >= w.Signed + 365)
            {
                foreach (int o in w.All) w.FearYear[o] = Fear(st, o, grantor);
                var rest = Others(st, w).ToList();
                w.RestYear = rest.Count > 0 ? rest.Average(o => Fear(st, o, grantor)) : 0;
                w.Done = true;
            }
        }
    }

    static IEnumerable<int> Others(GameState st, Watch w) =>
        st.Countries.Where(c => c.Alive && c.Id != w.C.From && c.Id != w.C.Grantor && !w.All.Contains(c.Id)).Select(c => c.Id);

    static bool Enemies(GameState st, int a, int b)
    {
        foreach (var w in st.Wars)
            if ((w.Attackers.Contains(a) && w.Defenders.Contains(b)) || (w.Defenders.Contains(a) && w.Attackers.Contains(b))) return true;
        return false;
    }

    static double Fear(GameState st, int from, int of)
    {
        foreach (var f in st.Diplomacy.Fears) if (f.From == from && f.Of == of) return f.Value;
        return 0;
    }

    static void Outsiders(List<Watch> watches)
    {
        var done = watches.Where(w => w.Done).ToList();
        Console.WriteLine();
        Console.WriteLine($"Affected outsiders a year after the signing ({done.Count} transfers followed a full year; {watches.Count - done.Count} not yet):");
        foreach (var (name, group) in new[] { ("secured (with the holder's assent)", done.Where(w => w.Secured).ToList()), ("unsecured (over his head)", done.Where(w => !w.Secured).ToList()) })
        {
            if (group.Count == 0) { Console.WriteLine($"  {name}: none"); continue; }
            int outsiders = group.Sum(w => w.All.Count());
            Console.WriteLine($"  {name}: {group.Count} transfers, {outsiders} outsiders (allies and guarantors of the giver {group.Sum(w => w.Allies.Count)}, claimants of the seat {group.Sum(w => w.Claimants.Count)}, neighbours of the seat {group.Sum(w => w.Neighbours.Count)})");
            Console.WriteLine($"    went to war with the new crown {group.Sum(w => w.Fought.Count)} ({Pct(group.Sum(w => w.Fought.Count), outsiders)}; transfers with any {group.Count(w => w.Fought.Count > 0)}); " +
                              $"allied with the giver {group.Sum(w => w.Allied.Count)}; guaranteed the giver {group.Sum(w => w.Guaranteed.Count)}");
            var fear = group.SelectMany(w => w.All.Select(o => (Then: w.FearThen.GetValueOrDefault(o), Year: w.FearYear.GetValueOrDefault(o)))).ToList();
            if (fear.Count > 0)
                Console.WriteLine($"    their threat assessment of the new crown: mean {fear.Average(x => x.Then):F2} at the signing, {fear.Average(x => x.Year):F2} a year on; rose for {fear.Count(x => x.Year > x.Then + 0.5)}, fell for {fear.Count(x => x.Year < x.Then - 0.5)}; " +
                                  $"every other realm's (the baseline): {group.Average(w => w.RestThen):F2} then, {group.Average(w => w.RestYear):F2} a year on");
        }
    }

    // ---------------------------------------------------------------- the treasurer

    static void Treasurer(List<CounselEntry> es)
    {
        var cash = es.Where(e => e.Cash != null && e.Advice.Treasurer.NoAdvice == null).ToList();
        Console.WriteLine();
        Console.WriteLine($"Treasurer: cash at the next payment (or twelve months on), actual less forecast on the course taken ({cash.Count} offers reached the horizon):");
        foreach (var course in new[] { CounselPath.Accept, CounselPath.Continue })
        {
            var g = cash.Where(e => e.Taken == course).ToList();
            if (g.Count == 0) { Console.WriteLine($"  {course}: none"); continue; }
            var withPlan = g.Select(e => (e.Cash!.Value - e.Advice.Treasurer.Cash(course)) / Math.Max(1, e.Advice.Treasurer.Months)).ToList();
            var noPlan = g.Select(e => (e.Cash!.Value - (e.Advice.Treasurer.Cash(course) - e.Advice.Treasurer.PlanSaving(course))) / Math.Max(1, e.Advice.Treasurer.Months)).ToList();
            var rel = g.Select(e => Math.Abs(e.Cash!.Value - e.Advice.Treasurer.Cash(course)) / Math.Max(1, e.IncomeThen)).ToList();
            var relNo = g.Select(e => Math.Abs(e.Cash!.Value - (e.Advice.Treasurer.Cash(course) - e.Advice.Treasurer.PlanSaving(course))) / Math.Max(1, e.IncomeThen)).ToList();
            Console.WriteLine($"  {course} ({g.Count}): error a month, median {Median(withPlan):F2} with the plan for the men, {Median(noPlan):F2} without it; " +
                              $"actual above forecast {withPlan.Count(x => x > 0)}/{g.Count} with the plan, {noPlan.Count(x => x > 0)}/{g.Count} without; " +
                              $"within one month's income {rel.Count(x => x <= 1)}/{g.Count} with, {relNo.Count(x => x <= 1)}/{g.Count} without");
        }
    }

    static double Median(IEnumerable<double> xs)
    {
        var l = xs.Where(x => !double.IsNaN(x)).OrderBy(x => x).ToList();
        if (l.Count == 0) return double.NaN;
        return l.Count % 2 == 1 ? l[l.Count / 2] : (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2;
    }

    /// <summary>Signed to two places, without "-0.00" for a value that rounds to nothing.</summary>
    static string Sg(double v) => Math.Round(v, 2) == 0 ? "0.00" : v.ToString("+0.00;-0.00");
}
