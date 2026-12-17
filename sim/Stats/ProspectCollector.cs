using Sim.State;

namespace Sim.Stats;

/// <summary>
/// The shadow log of conquest prospects (PLAN.md §12 item 5, first stage; docs/design/conquest_shadow.md). Beside every
/// target the present AI considers in <c>Ai.ConsiderWar</c> it records the AI's own value and choice and a
/// <see cref="ConquestProspect"/>; for every war the AI declares it follows the outcome (did the attackers hold the
/// objective, how long, what it cost, what the crown received from the land in years 1, 5 and 10, was it kept); and
/// every few years it sweeps every realm's neighbours for prospects the present AI never looks at.
///
/// A collector: it changes nothing, draws nothing and executes nothing. It is not added to the plausibility harness's
/// default collectors (it costs a forecast per target); <c>tools/Cli/ProspectReport.cs</c> runs it.
/// </summary>
public sealed class ProspectCollector : StatsCollector, IProspectObserver
{
    /// <summary>Years between sweeps for prospects the AI never considers (0: no sweep).</summary>
    public int SweepYears = 5;
    /// <summary>Months of receipts followed after a war's end.</summary>
    public const int FollowMonths = 120;

    Simulation? sim;
    public int StartDay, EndDay;

    // ------------------------------------------------------------------ the AI's decisions

    public sealed class Candidate
    {
        public int Target;
        public WarAimKind Aim;
        public int[] Provinces = Array.Empty<int>();
        /// <summary>The present AI's gain (population value of the aim provinces, or 0.3 × the target's value).</summary>
        public double PresentGain;
        /// <summary>The AI's score, or NaN if a filter dropped the candidate before scoring (odds, justification, truce...).</summary>
        public double Score = double.NaN;
        public ConquestProspect Prospect = null!;
        public bool Chosen;
    }

    public sealed class Decision
    {
        public int Day, Taker;
        public readonly List<Candidate> Candidates = new();
        public Candidate? Chosen;
        public WarRecord? War;
        /// <summary>With ai_war_reads_prospect: the target the AI chose by the prospects (-1: none; null: the present choice).</summary>
        public int? ChosenByProspect;
        /// <summary>The chosen war was put off because the lords would not follow (AiLordsWillFollow).</summary>
        public bool PutOff;
    }

    public readonly List<Decision> Decisions = new();
    Decision? open;

    public void Considered(int taker, int target, WarAimKind aim, int[] provinces)
    {
        var s = sim;
        if (s == null) return;
        if (open == null || open.Day != s.State.Day || open.Taker != taker)
        {
            open = new Decision { Day = s.State.Day, Taker = taker };
            Decisions.Add(open);
        }
        open.Candidates.Add(new Candidate
        {
            Target = target, Aim = aim, Provinces = provinces.ToArray(),
            PresentGain = provinces.Length > 0 ? provinces.Sum(s.ProvinceValue) : 0.3 * s.CountryValue(target),
            Prospect = s.ForecastProspect(taker, target, aim, provinces),
        });
    }

    public void Scored(int taker, int target, double score)
    {
        if (open == null || open.Taker != taker) return;
        for (int i = open.Candidates.Count - 1; i >= 0; i--)
            if (open.Candidates[i].Target == target) { open.Candidates[i].Score = score; return; }
    }

    public void Chose(int taker, int target)
    {
        if (open != null && open.Taker == taker && open.Day == sim?.State.Day) open.ChosenByProspect = target;
    }

    public void PutOff(int taker, int target)
    {
        if (open != null && open.Taker == taker && open.Day == sim?.State.Day) open.PutOff = true;
    }

    // ------------------------------------------------------------------ wars

    public sealed class WarRecord
    {
        public int Id, Start, End = -1, Attacker, Defender;
        public WarAimKind Aim;
        public bool Justified;
        public int[] AimProvinces = Array.Empty<int>();
        public Decision? Decision;
        public Candidate? Candidate;
        public WarResult Outcome;
        /// <summary>Highest share of the aim provinces the attacking side held at once, and days it held all of them.</summary>
        public double MaxAimShare;
        public int DaysAllHeld, FirstAllHeld = -1;
        /// <summary>Attacker's army upkeep at the start and summed over the war's months; peak men; months in straits.</summary>
        public double UpkeepStart, UpkeepSum, PeakMen, MenStart;
        public int Months, StraitsMonths, FirstStraitsMonth = -1;
        public double TreasuryStart, DebtStart, TreasuryEnd, DebtEnd;
        public readonly List<int> Ceded = new();
        /// <summary>The crown's receipts a month from the ceded land after the war, while the attacker owns it.</summary>
        public readonly List<double> Receipts = new();
        public int MonthsKept;
        public bool Lost;
        public int SeparatePeaces;
        public bool Rising => Simulation.IsRising(Aim);
    }

    public readonly List<WarRecord> Wars = new();
    readonly Dictionary<int, WarRecord> warById = new();
    readonly List<WarRecord> fighting = new(), following = new();
    int historySeen, nextWarSeen;
    /// <summary>Wars begun in the run that nobody's ConsiderWar declared (risings, resumed... ) by aim.</summary>
    public int OtherWars, Risings;

    // ------------------------------------------------------------------ sweeps

    public sealed class SweepEntry
    {
        public int Day, Taker, Target, Province;
        public ConquestProspect Prospect = null!;
        public bool Worthwhile;
        /// <summary>Before the next sweep: did the taker run ConsiderWar at all, consider this target, choose it, fight it?</summary>
        public bool TakerConsidered, PairConsidered, PairScored, PairChosen;
    }

    public readonly List<SweepEntry> Sweeps = new();
    public int SweepCount;

    // ------------------------------------------------------------------ hooks

    public override bool WantsDays => true;

    public override void Start(Simulation s)
    {
        sim = s;
        s.Prospects = this;
        StartDay = s.State.Day;
        historySeen = s.State.Diplomacy.History.Count;
        nextWarSeen = s.State.NextWarId;
    }

    public override void Day(Simulation s)
    {
        // The day's decision: the AI declares the highest score above zero (the first among equals).
        if (open != null && open.Day == s.State.Day)
        {
            Candidate? best = null;
            if (open.ChosenByProspect is int pick)
            {
                foreach (var c in open.Candidates)
                    if (c.Target == pick && !double.IsNaN(c.Score)) { best = c; break; }
            }
            else
                foreach (var c in open.Candidates)
                    if (!double.IsNaN(c.Score) && c.Score > (best?.Score ?? 0)) best = c;
            if (best != null) { best.Chosen = true; open.Chosen = best; }
            foreach (var c in open.Candidates) if (!c.Chosen) c.Prospect.Facts.Clear();
            open = null;
        }

        // New wars.
        if (s.State.NextWarId != nextWarSeen)
        {
            foreach (var w in s.State.Wars)
                if (w.Id >= nextWarSeen && !warById.ContainsKey(w.Id)) Begin(s, w);
            nextWarSeen = s.State.NextWarId;
        }
        // The aim held, daily, for wars being fought.
        foreach (var r in fighting)
        {
            var w = FindWar(s, r.Id);
            if (w == null || w.Suspended || r.AimProvinces.Length == 0) continue;
            int held = 0;
            foreach (int p in r.AimProvinces)
            {
                int ctl = s.State.Provinces[p].Controller;
                if (ctl >= 0 && w.Attackers.Contains(ctl)) held++;
            }
            double share = (double)held / r.AimProvinces.Length;
            if (share > r.MaxAimShare) r.MaxAimShare = share;
            if (held == r.AimProvinces.Length) { r.DaysAllHeld++; if (r.FirstAllHeld < 0) r.FirstAllHeld = s.State.Day - r.Start; }
        }
        // Wars ended.
        var hist = s.State.Diplomacy.History;
        for (; historySeen < hist.Count; historySeen++)
        {
            var pw = hist[historySeen];
            if (warById.TryGetValue(pw.Id, out var r) && r.End < 0) Finish(s, r, pw);
        }
    }

    static War? FindWar(Simulation s, int id)
    {
        foreach (var w in s.State.Wars) if (w.Id == id) return w;
        foreach (var w in s.State.Diplomacy.Suspended) if (w.Id == id) return w;
        return null;
    }

    void Begin(Simulation s, War w)
    {
        var r = new WarRecord
        {
            Id = w.Id, Start = w.StartDay, Attacker = w.Attacker, Defender = w.Defender, Aim = w.Aim, Justified = w.Justified,
            AimProvinces = w.AimProvinces.ToArray(),
            UpkeepStart = s.ArmyUpkeep(w.Attacker), TreasuryStart = s.State.Countries[w.Attacker].Treasury, DebtStart = s.TotalDebt(w.Attacker),
            MenStart = Men(s, w.Attacker),
        };
        r.PeakMen = r.MenStart;
        foreach (var d in Enumerable.Reverse(Decisions))
        {
            if (d.Day != w.StartDay) { if (d.Day < w.StartDay) break; continue; }
            if (d.Taker == w.Attacker && d.Chosen != null && d.Chosen.Target == w.Defender && d.War == null)
            {
                r.Decision = d; r.Candidate = d.Chosen; d.War = r;
                break;
            }
        }
        if (r.Rising) Risings++;
        else if (r.Decision == null) OtherWars++;
        Wars.Add(r);
        warById[r.Id] = r;
        fighting.Add(r);
    }

    void Finish(Simulation s, WarRecord r, PastWar pw)
    {
        r.End = pw.End;
        r.Outcome = pw.Outcome;
        r.SeparatePeaces = pw.SeparatePeaces;
        r.TreasuryEnd = s.State.Countries[r.Attacker].Treasury;
        r.DebtEnd = s.TotalDebt(r.Attacker);
        var attackers = new HashSet<int>(pw.AttackerIds) { r.Attacker };
        var defenders = new HashSet<int>(pw.DefenderIds) { r.Defender };
        foreach (var c in s.State.Diplomacy.Cessions)
            if (c.Day >= r.Start && c.Day <= s.State.Day && c.To == r.Attacker && defenders.Contains(c.From) && !r.Ceded.Contains(c.Province))
                r.Ceded.Add(c.Province);
        fighting.Remove(r);
        if (r.Ceded.Count > 0) following.Add(r);
    }

    static double Men(Simulation s, int c)
    {
        double m = 0;
        foreach (var a in s.State.Armies) if (a.Owner == c && !a.Removed) m += a.Men;
        return m;
    }

    public override void Month(Simulation s)
    {
        foreach (var r in fighting)
        {
            if (!s.State.Countries[r.Attacker].Alive) continue;
            r.Months++;
            r.UpkeepSum += s.ArmyUpkeep(r.Attacker);
            r.PeakMen = Math.Max(r.PeakMen, Men(s, r.Attacker));
            if (s.InFinancialStraits(r.Attacker)) { r.StraitsMonths++; if (r.FirstStraitsMonth < 0) r.FirstStraitsMonth = r.Months; }
        }
        for (int i = following.Count - 1; i >= 0; i--)
        {
            var r = following[i];
            double sum = 0;
            int kept = 0;
            foreach (int p in r.Ceded)
                if (s.State.Provinces[p].Owner == r.Attacker) { sum += s.CrownRevenue(p); kept++; }
            r.Receipts.Add(sum);
            if (kept == r.Ceded.Count) r.MonthsKept = r.Receipts.Count;
            else r.Lost = true;
            if (r.Receipts.Count >= FollowMonths) following.RemoveAt(i);
        }
    }

    public override void Year(Simulation s)
    {
        if (SweepYears <= 0) return;
        int year = (s.State.Day - StartDay) / 365;
        if (year <= 0 || year % SweepYears != 0) return;
        Sweep(s);
    }

    /// <summary>
    /// For every realm that answers to no overlord and is at peace: the best single province of each neighbour it may
    /// attack (by its crown's receipts after the transfer), with a full prospect.
    /// </summary>
    void Sweep(Simulation s)
    {
        SweepCount++;
        foreach (var c in s.State.Countries)
        {
            if (!c.Alive || s.IsPlayer(c.Id) || s.OverlordOf(c.Id) >= 0 || s.WarsOf(c.Id).Count > 0) continue;
            var seen = new HashSet<int>();
            foreach (int n in s.WarCandidates(c.Id))
            {
                if (!seen.Add(n) || s.CannotDeclareWar(c.Id, n) != null) continue;
                var cands = s.AreNeighbours(c.Id, n)
                    ? s.ProvincesOf(n).Where(p => s.BordersCountry(p, c.Id)).ToArray()
                    : s.FacingCoast(n, c.Id);
                if (cands.Length == 0) continue;
                int best = s.ProspectBestProvince(c.Id, cands);
                if (best < 0) continue;
                var pr = s.ForecastProspect(c.Id, n, WarAimKind.Conquest, new[] { best });
                bool worth = pr.Take.Verdict == ProspectVerdict.Yes && pr.Keep.Verdict == ProspectVerdict.Yes && pr.Worth.Verdict == ProspectVerdict.Yes;
                if (!worth) pr.Facts.Clear();
                Sweeps.Add(new SweepEntry { Day = s.State.Day, Taker = c.Id, Target = n, Province = best, Prospect = pr, Worthwhile = worth });
            }
        }
    }

    public override void Finish(Simulation s, StatsResult r)
    {
        EndDay = s.State.Day;
        if (ReferenceEquals(s.Prospects, this)) s.Prospects = null;
        // Did the AI look at the sweep's pairs before the next sweep?
        int window = Math.Max(1, SweepYears) * 365;
        foreach (var e in Sweeps)
            foreach (var d in Decisions)
            {
                if (d.Taker != e.Taker || d.Day < e.Day || d.Day >= e.Day + window) continue;
                e.TakerConsidered = true;
                foreach (var c in d.Candidates)
                    if (c.Target == e.Target)
                    {
                        e.PairConsidered = true;
                        if (!double.IsNaN(c.Score)) e.PairScored = true;
                        if (c.Chosen) e.PairChosen = true;
                    }
            }
        int declared = Wars.Count(w => w.Decision != null);
        r.Set("prospect.decisions", Decisions.Count);
        r.Set("prospect.candidates", Decisions.Sum(d => d.Candidates.Count));
        r.Set("prospect.wars_declared", declared);
        r.Set("prospect.wars_land", Wars.Count(w => w.Decision != null && w.Ceded.Count > 0));
    }
}
