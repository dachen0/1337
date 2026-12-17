using System.Diagnostics;
using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// <c>p1337 court4 [--world earth] [--seeds 1,2,3,4] [--years 30] [--parallel n]</c>: court step 4 against the step-3
/// shortcuts it would replace (docs/design/court_experiment.md "4."). Each seed runs twice with court commitments on:
/// "step 3" (court_read_bargain, court_holder_answers and court_payment_promises off) and "step 4" (on). Prints, per
/// arm: what the holders whose seats passed did and where they stood a year on; the givers' wars to take a seat back,
/// whether the holder came over and whether the seat was recovered; reparations promised, paid and broken, and the
/// tribute imposed instead; the threat assessments' growth term under the old rule and the new on the same state
/// (each month, every pair the assessment considers), by the assessor's stake; and the diplomacy that reads them
/// (alliances, guarantees, wars). Reads the state between days only.
/// </summary>
static class Court4Report
{
    sealed class Transfer
    {
        public Commitment C = null!;
        public int Signed;
        public HolderAnswer Answer;
        public bool Assent;
        public bool Followed;
        public double LoyaltyYear = double.NaN, ComplianceYear = double.NaN;
        public string FateYear = "";
        public bool RecoveryWar, CameOver, Recovered;
    }

    sealed class Run
    {
        public string Arm = "";
        public ulong Seed;
        public double Seconds;
        public string Hash = "";
        public CommitmentCounts Counts = new();
        public List<Transfer> Transfers = new();
        public int Wars, Unjust, Rising, RecoveryWars, Alliances, Guarantees, Tributes, TributesFromPeace, Revolts, Defections;
        public int Peaces, PeacesWithGold, PeacesWithPromise, PeacesWithTribute;
        public double GoldPaidAtPeace;
        // Side by side (the same state, both rules): every pair the month's assessment considers.
        public long Pairs, OldPos, NewPos, BothPos, NewOnlyPos, OldOnlyPos;
        public double OldSum, NewSum;
        public Dictionary<string, long> NewByStake = new();
        public long CommonFearPairs;
        public double CommonFearOpinion;
        public List<Commitment> Payments = new();
    }

    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 30;
        var seeds = (opts.TryGetValue("seeds", out var s) ? s : opts.GetValueOrDefault("seed", "1,2,3,4"))
            .Split(',', StringSplitOptions.RemoveEmptyEntries).Select(ulong.Parse).ToList();
        if (opts.ContainsKey("warrate")) return WarRate(opts, load, years, seeds);
        // step4-fear: step 4 with the common fear still counted through opinion too (to separate the two changes).
        var arms = opts.ContainsKey("split") ? new[] { "step3", "step4", "step4-fear" } : new[] { "step3", "step4" };
        var jobs = seeds.SelectMany(sd => arms.Select(a => (Seed: sd, Arm: a))).ToList();
        int parallel = Math.Clamp(opts.TryGetValue("parallel", out var pa) ? int.Parse(pa) : Math.Min(jobs.Count, Environment.ProcessorCount), 1, jobs.Count);
        var runs = new Run[jobs.Count];
        Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = parallel }, i =>
        {
            var data = load();
            data.Defines.CourtCommitments = true;
            bool four = jobs[i].Arm.StartsWith("step4");
            data.Defines.CourtReadBargain = four;
            data.Defines.CourtHolderAnswers = four;
            data.Defines.CourtPaymentPromises = four;
            data.Defines.CourtCommonFearOnce = jobs[i].Arm == "step4";
            runs[i] = Play(data, jobs[i].Seed, jobs[i].Arm, years);
        });

        var o = Console.Out;
        o.WriteLine($"Court step 4 against step 3: {years} years, seeds {string.Join(",", seeds)}; court commitments on in both arms");
        foreach (var r in runs) o.WriteLine($"  {r.Arm} seed {r.Seed}: {r.Seconds:F0} s, hash {r.Hash}");
        foreach (var arm in arms)
        {
            var rs = runs.Where(r => r.Arm == arm).ToList();
            o.WriteLine();
            o.WriteLine($"== {arm} ==");
            Holders(o, rs);
            Payments(o, rs);
            Diplomacy(o, rs);
            if (arm != "step3") SideBySide(o, rs);
        }
        return 0;
    }

    /// <summary>
    /// <c>--warrate</c>: the default game (court off) with war_rate_ends_with_peace off ("lag": the rate ends at the next
    /// monthly review) and on ("ends": on the day of the last peace). Counts the realm-days a realm with no war still
    /// owed the war rate, the war rates that outlived their war, and the hash.
    /// </summary>
    static int WarRate(Dictionary<string, string> opts, Func<GameData> load, int years, List<ulong> seeds)
    {
        var arms = new[] { "lag", "ends" };
        var jobs = seeds.SelectMany(sd => arms.Select(a => (Seed: sd, Arm: a))).ToList();
        int parallel = Math.Clamp(opts.TryGetValue("parallel", out var pa) ? int.Parse(pa) : Math.Min(jobs.Count, Environment.ProcessorCount), 1, jobs.Count);
        var res = new (long Days, int Outlived, int Ended, string Hash, int Wars)[jobs.Count];
        Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = parallel }, i =>
        {
            var data = load();
            data.Defines.WarRateEndsWithPeace = jobs[i].Arm == "ends";
            var sim = Simulation.NewGame(data, jobs[i].Seed);
            var st = sim.State;
            long days = 0;
            int outlived = 0, ended = 0;
            var on = new bool[st.Countries.Count];
            var lagging = new bool[st.Countries.Count];
            for (int d = 0; d < years * 365; d++)
            {
                sim.Tick();
                if (on.Length < st.Countries.Count) { Array.Resize(ref on, st.Countries.Count); Array.Resize(ref lagging, st.Countries.Count); }
                for (int c = 0; c < st.Countries.Count; c++)
                {
                    if (!st.Countries[c].Alive) { on[c] = lagging[c] = false; continue; }
                    bool rate = sim.RealmOf(c).WarRate, war = sim.WarsOf(c).Count > 0;
                    if (rate && !war) { days++; if (!lagging[c]) { outlived++; lagging[c] = true; } }
                    else lagging[c] = false;
                    if (on[c] && !rate) ended++;
                    on[c] = rate;
                }
            }
            res[i] = (days, outlived, ended, SaveGame.StateHash(st), st.NextWarId);
        });
        var o = Console.Out;
        o.WriteLine($"The war rate of dues after the last war: {years} years, seeds {string.Join(",", seeds)} (court off; war_rate_ends_with_peace off = lag, on = ends)");
        for (int i = 0; i < jobs.Count; i++)
            o.WriteLine($"  {jobs[i].Arm,-4} seed {jobs[i].Seed}: war rates ended {res[i].Ended}, of which outlived the realm's last war {res[i].Outlived}; realm-days owing the war rate at peace {res[i].Days}"
                        + $" ({(res[i].Outlived > 0 ? (double)res[i].Days / res[i].Outlived : 0):F1} days each); wars begun {res[i].Wars}; hash {res[i].Hash}");
        return 0;
    }

    static Run Play(GameData data, ulong seed, string arm, int years)
    {
        var t = Stopwatch.StartNew();
        var sim = Simulation.NewGame(data, seed);
        sim.StartCommitments();
        var st = sim.State;
        var r = new Run { Arm = arm, Seed = seed };
        var seen = new HashSet<int>();
        var wars = new HashSet<int>();
        var tributes = new HashSet<(int, int, int)>();
        foreach (var x in st.Diplomacy.Tributes) tributes.Add((x.Payer, x.Receiver, x.Until));
        int guarantees = st.Diplomacy.Guarantees.Count;
        var guaranteeKeys = new HashSet<(int, int, int)>(st.Diplomacy.Guarantees.Select(g => (g.Guarantor, g.Protected, g.Since)));
        int historySeen = st.Diplomacy.History.Count;
        for (int day = 0; day < years * 365; day++)
        {
            sim.Tick();
            var cs = st.Commitments!;
            // Transfers: watched from the signing.
            foreach (var c in cs.Open.Concat(cs.Closed))
            {
                if (c.Kind != CommitmentKind.HolderCondition || c.Signed < 0 || !seen.Add(c.Id)) continue;
                if (c.Stage is not (CommitmentStage.Settled or CommitmentStage.Unsecured or CommitmentStage.Collected or CommitmentStage.Void)) { seen.Remove(c.Id); continue; }
                r.Transfers.Add(new Transfer { C = c, Signed = c.Signed, Assent = c.Promised > 0 || c.Answer == HolderAnswer.OnTerms });
            }
            foreach (var tr in r.Transfers)
            {
                if (tr.Answer == HolderAnswer.None && tr.C.Answer != HolderAnswer.None) tr.Answer = tr.C.Answer;
                if (!tr.Followed && st.Day >= tr.Signed + 365)
                {
                    tr.Followed = true;
                    var l = st.Realm.Lords[tr.C.Holder];
                    tr.FateYear = !l.Alive ? $"ended ({l.End})" : l.Realm == tr.C.Grantor ? "holds of the new crown" : l.DefectedFrom == tr.C.Grantor ? "went over" : "in another realm";
                    if (l.Alive && l.Realm == tr.C.Grantor) { tr.LoyaltyYear = l.Loyalty; tr.ComplianceYear = l.Compliance; }
                }
                if (st.Provinces[tr.C.Seat].Owner == tr.C.From && st.Day > tr.Signed) tr.Recovered = true;
                var hl = st.Realm.Lords[tr.C.Holder];
                if (hl.Alive && hl.Realm == tr.C.From && hl.DefectedFrom == tr.C.Grantor) tr.CameOver = true;
            }
            // New wars: recovery wars by a giver on the crown that took a seat with a bargain.
            foreach (var w in st.Wars)
            {
                if (!wars.Add(w.Id)) continue;
                if (Simulation.IsRising(w.Aim)) { r.Rising++; continue; }
                r.Wars++;
                if (!w.Justified) r.Unjust++;
                foreach (var tr in r.Transfers)
                    if (w.Attacker == tr.C.From && w.Defender == tr.C.Grantor && w.AimProvinces.Contains(tr.C.Seat) && !tr.RecoveryWar) { tr.RecoveryWar = true; r.RecoveryWars++; }
            }
            foreach (var x in st.Diplomacy.Tributes) if (tributes.Add((x.Payer, x.Receiver, x.Until))) r.Tributes++;
            foreach (var g in st.Diplomacy.Guarantees) if (guaranteeKeys.Add((g.Guarantor, g.Protected, g.Since))) r.Guarantees++;
            for (; historySeen < st.Diplomacy.History.Count; historySeen++)
            {
                var h = st.Diplomacy.History[historySeen];
                if (h.Outcome is WarResult.WhitePeace or WarResult.AttackersWon or WarResult.DefendersWon) r.Peaces++;
                if (h.Gold > 0) { r.PeacesWithGold++; r.GoldPaidAtPeace += h.Gold; }
                if (h.TributeYears > 0) r.PeacesWithTribute++;
            }
            if (r.Arm != "step3" && new Date(st.Day).IsFirstOfMonth) Compare(sim, r);
        }
        r.Counts = st.Commitments!.Counts;
        r.Payments = st.Commitments.Open.Concat(st.Commitments.Closed).Where(c => c.Kind == CommitmentKind.Payment).ToList();
        r.PeacesWithPromise = r.Payments.Count;
        r.Alliances = st.Diplomacy.Stats.AlliancesFormed;
        foreach (var cr in st.Realm.Countries) { r.Revolts += cr.Revolts; r.Defections += cr.Defections; }
        r.Hash = SaveGame.StateHash(st);
        r.Seconds = t.Elapsed.TotalSeconds;
        return r;
    }

    /// <summary>The growth term under both rules, on today's state, for every pair the month's assessment considers.</summary>
    static void Compare(Simulation sim, Run r)
    {
        var st = sim.State;
        foreach (var a in st.Countries)
        {
            if (!a.Alive) continue;
            var cand = new SortedSet<int>(sim.Neighbours(a.Id));
            foreach (int x in sim.SecondNeighbours(a.Id)) cand.Add(x);
            foreach (int x in cand)
            {
                var (old, nw, stake) = sim.GrowthBoth(a.Id, x);
                if (double.IsNaN(old)) continue;
                r.Pairs++;
                r.OldSum += old;
                r.NewSum += nw;
                if (old > 0) r.OldPos++;
                if (nw > 0) r.NewPos++;
                if (old > 0 && nw > 0) r.BothPos++;
                if (nw > 0 && old <= 0) r.NewOnlyPos++;
                if (old > 0 && nw <= 0) r.OldOnlyPos++;
                if (nw > 0 && stake != null) r.NewByStake[stake] = r.NewByStake.GetValueOrDefault(stake) + 1;
            }
            foreach (int b in sim.Neighbours(a.Id))
            {
                var (x, common) = sim.CommonThreat(a.Id, b);
                if (x >= 0) { r.CommonFearPairs++; r.CommonFearOpinion += Math.Min(20, common * 0.5); }
            }
        }
    }

    static string Pct(double a, double b) => b > 0 ? $"{100 * a / b:F0}%" : "-";

    static void Holders(TextWriter o, List<Run> rs)
    {
        var all = rs.SelectMany(r => r.Transfers).ToList();
        o.WriteLine($"Transfers of a seat whose holder had a condition: {all.Count} (with his assent {all.Count(t => t.Assent)}, over his head {all.Count(t => !t.Assent)})");
        foreach (var g in all.GroupBy(t => t.Answer == HolderAnswer.None ? (t.Assent ? "assented (step-3 rule)" : "over his head (step-3 rule)") : t.Answer.ToString()).OrderBy(g => g.Key))
        {
            var fol = g.Where(t => t.Followed).ToList();
            var held = fol.Where(t => !double.IsNaN(t.LoyaltyYear)).ToList();
            o.WriteLine($"  {g.Key}: {g.Count()}; a year on ({fol.Count} followed): " + string.Join(", ", fol.GroupBy(t => t.FateYear).OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Count()}"))
                        + (held.Count > 0 ? $"; loyalty {held.Average(t => t.LoyaltyYear):F1}, compliance {held.Average(t => t.ComplianceYear):P0} (mean of {held.Count})" : "")
                        + $"; the giver went to war to take the seat back {g.Count(t => t.RecoveryWar)}, the holder came over {g.Count(t => t.CameOver)}, the seat recovered {g.Count(t => t.Recovered)}");
        }
        var k = new CommitmentCounts();
        foreach (var r in rs) { k.OnTerms += r.Counts.OnTerms; k.Aggrieved += r.Counts.Aggrieved; k.Left += r.Counts.Left; }
        o.WriteLine($"  answers at the change of liege: on his terms {k.OnTerms}, aggrieved {k.Aggrieved}, left {k.Left}");
    }

    static void Payments(TextWriter o, List<Run> rs)
    {
        var ps = rs.SelectMany(r => r.Payments).ToList();
        var due = ps.Where(c => c.Stage is CommitmentStage.Collected).ToList();
        o.WriteLine($"Peaces {rs.Sum(r => r.Peaces)}: with gold paid at the signing {rs.Sum(r => r.PeacesWithGold)} ({rs.Sum(r => r.GoldPaidAtPeace):F0} gold), with gold promised {ps.Count} ({ps.Sum(c => c.Promised):F0} gold), with tribute {rs.Sum(r => r.PeacesWithTribute)}; tributes imposed {rs.Sum(r => r.Tributes)}");
        if (ps.Count > 0)
            o.WriteLine($"  promises at their term {due.Count}: kept {due.Count(c => c.Broken < 0)}, broken {due.Count(c => c.Broken >= 0)} ({Pct(due.Count(c => c.Broken >= 0), due.Count)}); paid {due.Sum(c => c.Delivered):F0} of {due.Sum(c => c.Promised):F0} ({Pct(due.Sum(c => c.Delivered), due.Sum(c => c.Promised))}); void {ps.Count(c => c.Stage == CommitmentStage.Void)}; open {ps.Count(c => c.Stage == CommitmentStage.Settled)}");
    }

    static void Diplomacy(TextWriter o, List<Run> rs)
    {
        o.WriteLine($"Wars declared {rs.Sum(r => r.Wars)} (unjust {rs.Sum(r => r.Unjust)}), risings {rs.Sum(r => r.Rising)}; wars of a giver to take back a seat moved with a bargain {rs.Sum(r => r.RecoveryWars)}; "
                    + $"alliances formed {rs.Sum(r => r.Alliances)}, guarantees given {rs.Sum(r => r.Guarantees)}; lords' revolts {rs.Sum(r => r.Revolts)}, defections {rs.Sum(r => r.Defections)}");
    }

    static void SideBySide(TextWriter o, List<Run> rs)
    {
        long pairs = rs.Sum(r => r.Pairs);
        o.WriteLine($"Threat's growth term, old rule and new on the same state (monthly, {pairs:N0} assessor-suspect pairs):");
        o.WriteLine($"  positive under the old rule {rs.Sum(r => r.OldPos):N0} ({Pct(rs.Sum(r => r.OldPos), pairs)}), under the new {rs.Sum(r => r.NewPos):N0} ({Pct(rs.Sum(r => r.NewPos), pairs)}); both {rs.Sum(r => r.BothPos):N0}; "
                    + $"old only {rs.Sum(r => r.OldOnlyPos):N0}, new only {rs.Sum(r => r.NewOnlyPos):N0}; summed growth {rs.Sum(r => r.OldSum):N0} old against {rs.Sum(r => r.NewSum):N0} new");
        var stakes = rs.SelectMany(r => r.NewByStake).GroupBy(x => x.Key).Select(g => $"{g.Key} {g.Sum(x => x.Value):N0}");
        o.WriteLine($"  the new rule's positive pairs by the assessor's stake: {string.Join(", ", stakes)}");
        o.WriteLine($"  neighbours sharing a fear {rs.Sum(r => r.CommonFearPairs):N0}: the opinion the old rule added for it {rs.Sum(r => r.CommonFearOpinion):N0} in all (counted once now, in alliances and guarantees)");
    }
}
