using Sim.State;

namespace Sim.Stats;

/// <summary>
/// The war shadow's log (docs/design/war_motives.md §5 stage 1; sim/Systems/WarStakes.cs). It records every court's
/// councils (the occasions on its list, and the weighing of those weighed), every run of the present AI's
/// <c>ConsiderWar</c> past its roll (each candidate with its occasions and the shadow's weighing), every war begun with
/// the decision that began it and how it ended, and every ruler's death, so that the report can set the wars begun on
/// a realm in the year after its ruler's death against its other years (Kokkonen and Sundell 2017; R§1.2).
///
/// A collector: it changes nothing, draws nothing and executes nothing. It needs war_stakes_shadow on for the councils
/// and the decisions; the wars and the deaths it records either way. <c>tools/Cli/WarStakesReport.cs</c> runs it.
/// </summary>
public sealed class WarStakesCollector : StatsCollector, IWarStakesObserver
{
    Simulation? sim;
    public int StartDay, EndDay;
    /// <summary>The day the present AI may first declare (the grace months after the start).</summary>
    public int GraceDay;

    // ------------------------------------------------------------------ councils

    /// <summary>A court's council, kept compact: the occasions by kind and target, and the weighings.</summary>
    public sealed class CouncilRec
    {
        public int Day, Country;
        public bool AtWar, Subject;
        public WarOccasion[] Occasions = Array.Empty<WarOccasion>();
        public WarWeighing[] Weighed = Array.Empty<WarWeighing>();
    }

    public readonly List<CouncilRec> Councils = new();

    public void Council(WarShadowCouncil c)
    {
        foreach (var w in c.Weighed) Trim(w);
        Councils.Add(new CouncilRec { Day = c.Day, Country = c.Country, AtWar = c.AtWar, Subject = c.Subject, Occasions = c.Occasions.ToArray(), Weighed = c.Weighed.ToArray() });
    }

    /// <summary>The forecast's facts are text for one war's explanation: dropped to keep a century's log small.</summary>
    static void Trim(WarWeighing w) { w.Prospect.Facts.Clear(); w.Prospect.Provinces.Clear(); }

    // ------------------------------------------------------------------ the present AI's decisions

    public readonly List<WarShadowDecision> Decisions = new();

    public void Decision(WarShadowDecision d)
    {
        foreach (var k in d.Candidates) Trim(k.Weighing);
        Decisions.Add(d);
    }

    // ------------------------------------------------------------------ wars

    public sealed class WarRec
    {
        public int Id, Start, End = -1, Attacker, Defender;
        public WarAimKind Aim;
        public bool Justified, Rising;
        /// <summary>The present AI's decision that declared it, and the chosen candidate (null: a rising, a call, the player).</summary>
        public WarShadowDecision? Decision;
        public WarShadowCandidate? Candidate;
        public WarResult Outcome;
        public int Ceded;
        public double Gold;
        public int TributeYears;
        public bool Homage;
        /// <summary>The attacker's treasury less its debt at the start and at the end, and its income at the start.</summary>
        public double WorthStart, WorthEnd = double.NaN, IncomeStart;
        /// <summary>The attacker's treasury less debt gained a month over the year before the war (its course without
        /// this war; NaN when it was not followed a year).</summary>
        public double Drift = double.NaN;
        public bool AttackerWon => Outcome == WarResult.AttackersWon || Outcome == WarResult.Ended && Ceded > 0;
        /// <summary>The provinces the attacker's crown received at the peace, the crown's receipts from them a month while
        /// it holds them (gold, summed), and the months followed (up to <see cref="FollowMonths"/>).</summary>
        public int[] Received = Array.Empty<int>();
        public double Receipts;
        public int MonthsFollowed;
        /// <summary>Province-months the attacker still held the land it received (of Received.Length × MonthsFollowed),
        /// and the receipts net of holding it: the forecast's administration and establishment shares, garrisons and
        /// buildings, as the stake reckons them.</summary>
        public int HeldMonths;
        public double NetReceipts;
        /// <summary>The attacker's realm type at the start (the record's kind of realm).</summary>
        public string Kind = "";
        /// <summary>The attacker's income and expenses a month over the year before the war (NaN when not followed a
        /// year), and over the war the sums of each month's income and expenses above them: what the war cost its books.</summary>
        public double IncomeBefore = double.NaN, ExpensesBefore = double.NaN, ExtraIncome, ExtraExpenses;
        public int MonthsBooked;
        /// <summary>Provinces the attacker ceded to the other side at the peace.</summary>
        public int LostProvinces;
        /// <summary>The attacker's and the defender's treasuries and the defender's income at the start (what a peace's
        /// gold is drawn from, in the record).</summary>
        public double AttackerTreasury, DefenderTreasury, DefenderIncome;
    }

    /// <summary>Months of receipts followed after a war's end (the forecast's ten years).</summary>
    public const int FollowMonths = 120;
    readonly List<WarRec> following = new();

    public readonly List<WarRec> Wars = new();
    /// <summary>Each country's treasury less debt on the first of each of the last twelve months, and the day.</summary>
    double[][] worthRing = Array.Empty<double[]>(), incomeRing = Array.Empty<double[]>(), expensesRing = Array.Empty<double[]>();
    readonly List<WarRec> open = new();
    int[] ringDay = new int[12];
    int ringMonth;
    readonly Dictionary<int, WarRec> warById = new();
    int nextWarSeen, historySeen;

    // ------------------------------------------------------------------ rulers' deaths

    public sealed class Death
    {
        public int Country, Day;
        public DeathCause Cause;
        /// <summary>The new ruler is a minor.</summary>
        public bool Minor;
    }

    public readonly List<Death> Deaths = new();
    int[] reignsSeen = Array.Empty<int>();
    /// <summary>Each country's first and last living day in the run (for the realm-days at risk).</summary>
    public int[] AliveFrom = Array.Empty<int>(), AliveTo = Array.Empty<int>();
    public string[] RealmTypes = Array.Empty<string>();

    // ------------------------------------------------------------------ hooks

    public override bool WantsDays => true;

    public override void Start(Simulation s)
    {
        sim = s;
        s.WarStakes = this;
        StartDay = s.State.Day;
        GraceDay = Date.Parse(s.Data.Scenario.StartDate).Days + s.D.AiGraceMonths * 30;
        nextWarSeen = s.State.NextWarId;
        historySeen = s.State.Diplomacy.History.Count;
        Grow(s);
        for (int c = 0; c < s.State.Countries.Count; c++)
        {
            reignsSeen[c] = s.State.Countries[c].Reigns.Count;
            AliveFrom[c] = s.State.Countries[c].Alive ? StartDay : -1;
        }
    }

    void Grow(Simulation s)
    {
        int n = s.State.Countries.Count;
        if (reignsSeen.Length >= n) return;
        int old = reignsSeen.Length;
        Array.Resize(ref reignsSeen, n);
        Array.Resize(ref AliveFrom, n);
        Array.Resize(ref AliveTo, n);
        Array.Resize(ref RealmTypes, n);
        Array.Resize(ref worthRing, n);
        Array.Resize(ref incomeRing, n);
        Array.Resize(ref expensesRing, n);
        for (int c = old; c < n; c++)
        {
            worthRing[c] = new double[12];
            Array.Fill(worthRing[c], double.NaN);
            incomeRing[c] = new double[12];
            Array.Fill(incomeRing[c], double.NaN);
            expensesRing[c] = new double[12];
            Array.Fill(expensesRing[c], double.NaN);
            reignsSeen[c] = s.State.Countries[c].Reigns.Count;
            AliveFrom[c] = s.State.Countries[c].Alive ? s.State.Day : -1;
            AliveTo[c] = -1;
            RealmTypes[c] = s.RealmType(c).Id;
        }
    }

    public override void Day(Simulation s)
    {
        var st = s.State;
        Grow(s);
        for (int c = 0; c < st.Countries.Count; c++)
        {
            var country = st.Countries[c];
            if (country.Alive) { if (AliveFrom[c] < 0) AliveFrom[c] = st.Day; AliveTo[c] = st.Day; }
            int k = country.Reigns.Count;
            if (k <= reignsSeen[c]) { reignsSeen[c] = k; continue; }
            for (int i = Math.Max(1, reignsSeen[c]); i < k; i++)
            {
                var before = country.Reigns[i - 1];
                if (before.Ended != ReignEnd.Death) continue;
                var dead = s.Ch(before.Ruler);
                Deaths.Add(new Death { Country = c, Day = before.End >= 0 ? before.End : country.Reigns[i].Start, Cause = dead?.Cause ?? DeathCause.None, Minor = i == k - 1 && country.Minority });
            }
            reignsSeen[c] = k;
        }

        if (st.NextWarId != nextWarSeen)
        {
            foreach (var w in st.Wars)
                if (w.Id >= nextWarSeen && !warById.ContainsKey(w.Id)) Begin(s, w);
            nextWarSeen = st.NextWarId;
        }
        var hist = st.Diplomacy.History;
        for (; historySeen < hist.Count; historySeen++)
        {
            var pw = hist[historySeen];
            if (!warById.TryGetValue(pw.Id, out var r) || r.End >= 0) continue;
            r.End = pw.End;
            open.Remove(r);
            r.Outcome = pw.Outcome;
            r.Ceded = pw.ProvincesCeded;
            r.Gold = pw.Gold;
            r.TributeYears = pw.TributeYears;
            r.Homage = pw.Homage;
            if (r.Attacker >= 0 && r.Attacker < st.Countries.Count && st.Countries[r.Attacker].Alive)
            {
                r.WorthEnd = st.Countries[r.Attacker].Treasury - s.TotalDebt(r.Attacker);
                var got = new List<int>();
                var cs = st.Diplomacy.Cessions;
                for (int i = cs.Count - 1; i >= 0 && cs[i].Day >= pw.End; i--)
                {
                    if (cs[i].To == r.Attacker && pw.DefenderIds.Contains(cs[i].From)) got.Add(cs[i].Province);
                    if (cs[i].From == r.Attacker && pw.DefenderIds.Contains(cs[i].To)) r.LostProvinces++;
                }
                r.Received = got.ToArray();
                if (got.Count > 0) following.Add(r);
            }
        }
        if (s.Date.IsFirstOfMonth)
        {
            int slot = ringMonth++ % 12;
            ringDay[slot] = st.Day;
            for (int c = 0; c < st.Countries.Count; c++)
            {
                var x = st.Countries[c];
                worthRing[c][slot] = x.Alive ? x.Treasury - s.TotalDebt(c) : double.NaN;
                incomeRing[c][slot] = x.Alive ? x.LastIncome : double.NaN;
                expensesRing[c][slot] = x.Alive ? x.LastExpenses : double.NaN;
            }
            // Each open war's month on the attacker's books, against its year before.
            foreach (var r in open)
            {
                if (r.Attacker < 0 || double.IsNaN(r.IncomeBefore) || !st.Countries[r.Attacker].Alive) continue;
                r.ExtraIncome += st.Countries[r.Attacker].LastIncome - r.IncomeBefore;
                r.ExtraExpenses += st.Countries[r.Attacker].LastExpenses - r.ExpensesBefore;
                r.MonthsBooked++;
            }
        }
        // The crown's receipts from the land it received, monthly while it holds it.
        if (s.Date.IsFirstOfMonth && following.Count > 0)
        {
            foreach (var r in following)
            {
                if (r.MonthsFollowed >= FollowMonths) continue;
                r.MonthsFollowed++;
                foreach (int p in r.Received)
                    if (st.Provinces[p].Owner == r.Attacker)
                    {
                        double gross = s.CrownRevenue(p);
                        r.Receipts += gross;
                        r.NetReceipts += s.HeldNet(p, gross, r.MonthsFollowed);
                        r.HeldMonths++;
                    }
            }
            following.RemoveAll(r => r.MonthsFollowed >= FollowMonths);
        }
    }

    void Begin(Simulation s, War w)
    {
        var r = new WarRec
        {
            Id = w.Id, Start = w.StartDay, Attacker = w.Attacker, Defender = w.Defender, Aim = w.Aim, Justified = w.Justified,
            Rising = Simulation.IsRising(w.Aim),
        };
        if (r.Attacker >= 0)
        {
            r.Kind = s.RealmType(r.Attacker).Id;
            r.AttackerTreasury = s.State.Countries[r.Attacker].Treasury;
        }
        if (r.Defender >= 0)
        {
            r.DefenderTreasury = s.State.Countries[r.Defender].Treasury;
            r.DefenderIncome = Math.Max(0, s.State.Countries[r.Defender].LastIncome);
        }
        open.Add(r);
        if (r.Attacker >= 0)
        {
            var a = s.State.Countries[r.Attacker];
            r.WorthStart = a.Treasury - s.TotalDebt(r.Attacker);
            r.IncomeStart = Math.Max(0.5, a.LastIncome);
            if (ringMonth >= 12 && r.Attacker < worthRing.Length)
            {
                int oldest = ringMonth % 12;
                double then = worthRing[r.Attacker][oldest];
                if (!double.IsNaN(then)) r.Drift = (r.WorthStart - then) / Math.Max(1, (s.State.Day - ringDay[oldest]) / 30.0);
                double inc = 0, exp = 0;
                for (int i = 0; i < 12; i++) { inc += incomeRing[r.Attacker][i]; exp += expensesRing[r.Attacker][i]; }
                if (!double.IsNaN(inc + exp)) { r.IncomeBefore = inc / 12; r.ExpensesBefore = exp / 12; }
            }
        }
        for (int i = Decisions.Count - 1; i >= 0; i--)
        {
            var d = Decisions[i];
            if (d.Day != w.StartDay) { if (d.Day < w.StartDay) break; continue; }
            if (d.Country == w.Attacker && d.Chosen == w.Defender && !d.PutOff)
            {
                r.Decision = d;
                r.Candidate = d.Candidates.Find(x => x.Target == w.Defender);
                break;
            }
        }
        Wars.Add(r);
        warById[r.Id] = r;
    }

    public override void Finish(Simulation s, StatsResult result)
    {
        EndDay = s.State.Day;
        if (ReferenceEquals(s.WarStakes, this)) s.WarStakes = null;
    }
}
