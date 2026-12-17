using Sim.Data;
using Sim.State;

namespace Sim;

// Frontiers stage 0: the shadow (docs/design/frontiers.md §12 item 0). It computes, from today's state and without
// changing it, how far each realm's channels reach, the class of every edge between realms (or beside ownerless land),
// each edge's exposure to dispute by the separate terms of frontiers.md §4, and whether a boundary commission would pay
// on each stretch between two holders. Nothing here is stored, nothing is read by a rule, and nothing sums a frontier
// score: the one sum is the design's own test of whether a commission pays (§4, §12).
//
// The arithmetic is a pure function of a snapshot (FrontierInput → FrontierResult), so tests can run it on a test map
// and split provinces (PLAN D3). Simulation.FrontierInput() takes the snapshot from the state; Simulation.Frontiers()
// caches the result for the UI by the versions it depends on.

/// <summary>The channels of the state's local ledger that reach out from sources (state.md "The 1337 start is a local
/// ledger"). Possession is the province's owner and is not a reach.</summary>
public enum ReachChannel { Force = 0, Revenue = 1, Justice = 2, Market = 3, Religion = 4 }

/// <summary>An edge's class (frontiers.md §7): a label for the map and the harness, never stored, never read by a rule.</summary>
public enum EdgeClass { Recorded = 0, Customary = 1, March = 2, Open = 3 }

/// <summary>The shadow's numbers, each with its source. Stage 2 moves them into data with the posts.</summary>
public sealed class FrontierRules
{
    /// <summary>Ordinary reach of collectors and courts, in km overland. Scott (2009) ch. 2: state control is "tenuous
    /// indeed beyond a radius of three hundred kilometers" (frontiers research R§2.1, F13; Lieberman's 700 km by river is
    /// the objection, and the grip search already counts water at land pace plus the embarking days).</summary>
    public double OrdinaryKm = 300;
    /// <summary>A post's force reaches as far as its patrols ride and return in a week: 3.5 days out at the messenger's
    /// pace (frontiers.md §3 [estimate]; the rule that sovereignty ended where the guards' patrols turned back is
    /// Thongchai 1994 via F6, the week is the design's estimate). Garrisons' composition is not stored, so mounted and
    /// foot posts reach alike.</summary>
    public double PatrolDays = 3.5;
    /// <summary>People live here: at least this many a km² (orders.md: ownerless land becomes a tribal polity where
    /// people exceed about 0.5 a km²). Used for "people live on both sides" (§7) and for pasture disputes (§4).</summary>
    public double SettledPerKm2 = 0.5;
    /// <summary>The band in which things are disputed: within a day of the edge (frontiers.md §4), a day's march on
    /// the map (defines move_pixels_per_day, about 19 km on open ground, divided by the terrain's movement cost).</summary>
    public double BandDays = 1;

    // ---- Would a commission pay (frontiers.md §4 "Settling", §12 item 0). Each holder pays its own commissioner's
    // retinue; it pays if the disputes a listed record removes from its side, over a generation at its own borrowing
    // rate, are worth more than that retinue.
    /// <summary>A commissioner's retinue: Grimani brought 100 horse, 100 foot and 250 servants to the Venetian–Ottoman
    /// demarcation after Karlowitz (Doğan 2021 via research R§1.2) [read]; servants are costed as foot.</summary>
    public double CommissionHorse = 100, CommissionFoot = 350;
    /// <summary>Months a commission sits [estimate]: the Cerdanya commission argued a month and failed (1660); its
    /// successor sat at Figueres 1665–68; the Bosnian survey of 43 districts took 1701/2 (research R§1.1, R§1.2).</summary>
    public double CommissionMonths = 6;
    /// <summary>Horse against foot, by the defines' own note on regiment_upkeep: arrayed foot about 7, indentured about
    /// 31 gold a month per 1,000 men (crown_finance.md).</summary>
    public double HorseOverFoot = 31.0 / 7.0;
    /// <summary>Share of the band's taxable output whose dues are in dispute in a year without a record [estimate: no
    /// source gives it; the research searched for the share of Hungarian villages paying both sides and did not find
    /// it, R§5]. The value lost is the holders' take of that share (defines rent_share). The report gives, for every
    /// stretch, the share at which the commission would pay, so the verdict can be read without trusting this number.</summary>
    public double ContestedShare = 0.1;
    /// <summary>A listed record halves disputes of the first two kinds (frontiers.md §4 [estimate]); without the
    /// surveying practice a commission can only list places (F3), so stage 0 prices a listed record.</summary>
    public double ListedReduction = 0.5;
    /// <summary>Years over which a record's value is counted: a generation, after which the memory of the marks fades
    /// halfway (frontiers.md §4).</summary>
    public double HorizonYears = 30;
}

/// <summary>One source of a channel: a seat, castle, fortress, court, market town or temple of a realm.</summary>
/// <param name="Scope">-2: the whole realm; -1: the crown's domain; a lord id: that lord's holdings.</param>
public readonly record struct ReachSource(int Realm, ReachChannel Channel, int Scope, int Province, string What);

/// <summary>Everything the shadow reads, taken from the state in one pass (or built by hand for a test map).</summary>
public sealed class FrontierInput
{
    public int Count;
    public bool[] Land = Array.Empty<bool>(), Passable = Array.Empty<bool>();
    public int[] Owner = Array.Empty<int>(), Holder = Array.Empty<int>();
    /// <summary>Area in km², output in gold a month, people and peasants in thousands, devastation 0..1, and the depth
    /// of the band (a day's travel) in km.</summary>
    public double[] AreaKm2 = Array.Empty<double>(), Output = Array.Empty<double>(), People = Array.Empty<double>(),
        Peasants = Array.Empty<double>(), Devastation = Array.Empty<double>(), BandKm = Array.Empty<double>();
    public int[][] Neighbors = Array.Empty<int[]>();
    /// <summary>Messenger days into each neighbour, as the grip search counts them.</summary>
    public double[][] StepDays = Array.Empty<double[]>();
    /// <summary>Length of the shared border with each neighbour, in km (0 across a strait).</summary>
    public double[][] BorderKm = Array.Empty<double[]>();
    /// <summary>Beyond this many days no channel is followed (the realm's grip_max_days).</summary>
    public double MaxDays = 60;
    /// <summary>Km a messenger covers in a day of the grip search.</summary>
    public double KmPerDay = 35;
    public int Realms;
    public List<ReachSource> Sources = new();
    /// <summary>Per realm: the rate a year at which it borrows (finance), to discount a record's value.</summary>
    public double[] Rate = Array.Empty<double>();
    /// <summary>Ties under which a ruler pays the other side (homage pays a share of income; tribute under a peace):
    /// the payer's people are counted by the receiver.</summary>
    public List<(int Payer, int Receiver, string Kind)> Ties = new();
    /// <summary>Gold one holder spends on its commissioner's retinue, and the holders' take of a gold of output (rent share).</summary>
    public double CommissionCostSide, TakeShare = 0.16;
}

/// <summary>One side of an edge: the province, its owner and holder, how its realm reaches it and what lies in the band.</summary>
public struct EdgeSide
{
    public int Province, Owner, Holder;
    /// <summary>Revenue and justice both reach here within the ordinary distance.</summary>
    public bool Ordinary;
    /// <summary>Some channel of its realm reaches here (within its cap); none for ownerless land.</summary>
    public bool Reaches;
    /// <summary>People live here (at least SettledPerKm2).</summary>
    public bool Settled;
    /// <summary>Within a day of the edge: area (km²), output (gold a month), people and peasants (thousands).</summary>
    public double BandKm2, BandOutput, BandPeople, BandPeasants;
    /// <summary>Output of the band's peasants (gold a month): the users of pasture, wood and water.</summary>
    public double BandPeasantOutput;
}

/// <summary>An edge between two land provinces of different possession holders (or one with none).</summary>
public sealed class FrontierEdge
{
    public EdgeSide A, B;
    public double BorderKm;
    public EdgeClass Class;
    /// <summary>Exposure to dispute by the terms of frontiers.md §4, each in gold of output a month within a day of the
    /// edge, each with its own condition. Never summed into a score.</summary>
    public double TwoCollectors, Pasture, PeopleCounted, Seizures;
    /// <summary>The ties that make <see cref="PeopleCounted"/> (payer pays receiver: kind).</summary>
    public string Ties = "";
    /// <summary>The stretch (two holders) it belongs to; the commission's verdict is the stretch's.</summary>
    public int Stretch = -1;
}

/// <summary>Where two holders' lands meet (a lord or a crown's domain on each side): the unit a dispute is raised
/// between, and so the unit a commission sits for (frontiers.md §4). Independent of how the land is cut into provinces.</summary>
public sealed class FrontierStretch
{
    public int RealmA, HolderA, RealmB, HolderB;
    public double BorderKm;
    public readonly List<int> Edges = new();
    /// <summary>Per side: output a month in the band on edges where both sides keep courts, of the first two kinds of
    /// dispute (two collectors; pasture): what a listed record would protect.</summary>
    public double ValueBaseA, ValueBaseB;
    /// <summary>Per side: the present value of the disputes a listed record would remove from it, and its retinue's cost.</summary>
    public double WorthA, WorthB, Cost;
    /// <summary>The contested share at which both sides would pay (∞ if one side has nothing to protect).</summary>
    public double BreakEvenShare = double.PositiveInfinity;
    public bool CourtsBothSides, WouldRecord;
}

/// <summary>What the shadow computed. Days are messenger days (+∞ where nothing reaches).</summary>
public sealed class FrontierResult
{
    public readonly double[][] Days;
    /// <summary>Index into <see cref="FrontierInput.Sources"/> of the nearest source, or -1.</summary>
    public readonly int[][] Source;
    public readonly List<FrontierEdge> Edges = new();
    public readonly List<FrontierStretch> Stretches = new();
    /// <summary>Province pairs of different holders that were not classed: across a strait (no shared border), or
    /// beside impassable waste.</summary>
    public int StraitPairs, WastePairs;
    public double OrdinaryDays;
    public FrontierRules Rules = new();
    /// <summary>Edges of each province, for the UI.</summary>
    public List<int>[] EdgesOf = Array.Empty<List<int>>();

    public FrontierResult(int n)
    {
        int ch = Enum.GetValues<ReachChannel>().Length;
        Days = new double[ch][];
        Source = new int[ch][];
        for (int c = 0; c < ch; c++)
        {
            Days[c] = new double[n];
            Source[c] = new int[n];
            Array.Fill(Days[c], double.PositiveInfinity);
            Array.Fill(Source[c], -1);
        }
    }

    public double DaysOf(ReachChannel c, int p) => Days[(int)c][p];

    /// <summary>The cap within which a channel counts as reaching: force by its patrols, market and religion by
    /// ordinary presence, revenue and justice as far as the realm follows them at all (tribute-like visits beyond the
    /// ordinary distance).</summary>
    public double CapOf(ReachChannel c, double maxDays) => c switch
    {
        ReachChannel.Force => Rules.PatrolDays,
        ReachChannel.Market or ReachChannel.Religion => OrdinaryDays,
        _ => maxDays,
    };
}

/// <summary>The pure arithmetic of the shadow.</summary>
public static class Frontier
{
    public static FrontierResult Compute(FrontierInput x, FrontierRules? rules = null)
    {
        var r = rules ?? new FrontierRules();
        var res = new FrontierResult(x.Count) { Rules = r, OrdinaryDays = r.OrdinaryKm / Math.Max(1e-9, x.KmPerDay) };
        Reach(x, res);
        Classify(x, r, res);
        Commission(x, r, res);
        return res;
    }

    // ------------------------------------------------------------------ reach

    /// <summary>
    /// One multi-source shortest-path search per (channel, realm, scope), over messenger days as grip counts them,
    /// capped at the realm's grip_max_days; each province keeps the nearest source of its owner whose scope covers it
    /// (the whole realm, the crown's domain, or one lord's holdings).
    /// </summary>
    static void Reach(FrontierInput x, FrontierResult res)
    {
        int n = x.Count;
        // Provinces by realm, and by (realm, holder).
        var byRealm = new Dictionary<int, List<int>>();
        var byHolder = new Dictionary<(int, int), List<int>>();
        for (int p = 0; p < n; p++)
        {
            int o = x.Owner[p];
            if (o < 0 || !x.Land[p]) continue;
            (byRealm.TryGetValue(o, out var l) ? l : byRealm[o] = new()).Add(p);
            var key = (o, x.Holder[p] >= 0 ? x.Holder[p] : -1);
            (byHolder.TryGetValue(key, out var h) ? h : byHolder[key] = new()).Add(p);
        }
        // Group the sources (sorted keys: the order of searches never depends on the input's list order).
        var groups = new SortedDictionary<(int Ch, int Realm, int Scope), List<int>>();
        for (int i = 0; i < x.Sources.Count; i++)
        {
            var s = x.Sources[i];
            if (s.Province < 0 || s.Province >= n) continue;
            var key = ((int)s.Channel, s.Realm, s.Scope);
            (groups.TryGetValue(key, out var l) ? l : groups[key] = new()).Add(i);
        }
        var search = new Search(n);
        var srcProvinces = new List<int>();
        var provToSource = new Dictionary<int, int>();
        foreach (var ((ch, realm, scope), idx) in groups)
        {
            List<int>? targets = scope == -2 ? byRealm.GetValueOrDefault(realm) : byHolder.GetValueOrDefault((realm, scope));
            if (targets == null || targets.Count == 0) continue;
            srcProvinces.Clear();
            provToSource.Clear();
            foreach (int i in idx)
            {
                int sp = x.Sources[i].Province;
                if (provToSource.TryAdd(sp, i)) srcProvinces.Add(sp);
            }
            search.Run(x, srcProvinces, x.MaxDays, targets);
            var days = res.Days[ch];
            var source = res.Source[ch];
            foreach (int p in targets)
            {
                double d = search.Distance(p);
                if (!(d < days[p])) continue;
                days[p] = d;
                source[p] = provToSource[search.From(p)];
            }
        }
    }

    sealed class Search
    {
        readonly double[] dist;
        readonly int[] from, seen, done, target;
        int gen;
        readonly PriorityQueue<int, double> queue = new();

        public Search(int n)
        {
            dist = new double[n]; from = new int[n]; seen = new int[n]; done = new int[n]; target = new int[n];
        }

        public void Run(FrontierInput x, List<int> sources, double maxDays, List<int> targets)
        {
            gen++;
            queue.Clear();
            int left = 0;
            foreach (int t in targets) if (target[t] != gen) { target[t] = gen; left++; }
            foreach (int s in sources)
            {
                seen[s] = gen; dist[s] = 0; from[s] = s;
                queue.Enqueue(s, 0);
            }
            while (queue.TryDequeue(out int cur, out double d))
            {
                if (done[cur] == gen || d > dist[cur]) continue;
                done[cur] = gen;
                if (target[cur] == gen && --left <= 0) break;
                var nb = x.Neighbors[cur];
                var step = x.StepDays[cur];
                for (int k = 0; k < nb.Length; k++)
                {
                    int q = nb[k];
                    if (done[q] == gen) continue;
                    double nd = d + step[k];
                    if (nd > maxDays) continue;
                    if (seen[q] != gen || nd < dist[q])
                    {
                        seen[q] = gen; dist[q] = nd; from[q] = from[cur];
                        queue.Enqueue(q, nd);
                    }
                }
            }
        }

        public double Distance(int p) => done[p] == gen ? dist[p] : double.PositiveInfinity;
        public int From(int p) => done[p] == gen ? from[p] : -1;
    }

    // ------------------------------------------------------------------ edges

    static void Classify(FrontierInput x, FrontierRules r, FrontierResult res)
    {
        int n = x.Count;
        res.EdgesOf = new List<int>[n];
        var ties = new Dictionary<(int, int), string>();
        foreach (var (payer, receiver, kind) in x.Ties)
        {
            var key = (payer, receiver);
            ties[key] = ties.TryGetValue(key, out var k0) ? k0 + ", " + kind : kind;
        }
        for (int p = 0; p < n; p++)
        {
            if (!x.Land[p]) continue;
            var nb = x.Neighbors[p];
            for (int k = 0; k < nb.Length; k++)
            {
                int q = nb[k];
                if (q <= p || !x.Land[q] || x.Owner[p] == x.Owner[q]) continue;
                if (!x.Passable[p] || !x.Passable[q]) { res.WastePairs++; continue; }
                if (x.BorderKm[p][k] <= 0) { res.StraitPairs++; continue; }
                var e = new FrontierEdge { BorderKm = x.BorderKm[p][k], A = Side(x, r, res, p, x.BorderKm[p][k]), B = Side(x, r, res, q, x.BorderKm[p][k]) };
                // Class (§7): no record exists in the state, so nothing is a recorded line.
                e.Class = e.A.Ordinary && e.B.Ordinary && e.A.Settled && e.B.Settled ? EdgeClass.Customary
                    : !e.A.Reaches && !e.B.Reaches ? EdgeClass.Open : EdgeClass.March;
                // Exposure (§4), each term with its own condition.
                if (e.A.Ordinary && e.B.Ordinary) e.TwoCollectors = e.A.BandOutput + e.B.BandOutput;
                if (e.A.Settled && e.B.Settled) e.Pasture = e.A.BandPeasantOutput + e.B.BandPeasantOutput;
                if (e.A.Owner >= 0 && e.B.Owner >= 0)
                {
                    var tl = new List<string>();
                    if (ties.TryGetValue((e.A.Owner, e.B.Owner), out var ab)) { e.PeopleCounted += e.A.BandOutput; tl.Add($"{e.A.Owner}>{e.B.Owner}:{ab}"); }
                    if (ties.TryGetValue((e.B.Owner, e.A.Owner), out var ba)) { e.PeopleCounted += e.B.BandOutput; tl.Add($"{e.B.Owner}>{e.A.Owner}:{ba}"); }
                    e.Ties = string.Join("; ", tl);
                }
                e.Seizures = e.A.BandOutput * x.Devastation[p] + e.B.BandOutput * x.Devastation[q];
                int id = res.Edges.Count;
                res.Edges.Add(e);
                (res.EdgesOf[p] ??= new()).Add(id);
                (res.EdgesOf[q] ??= new()).Add(id);
            }
        }
    }

    static EdgeSide Side(FrontierInput x, FrontierRules r, FrontierResult res, int p, double borderKm)
    {
        var s = new EdgeSide { Province = p, Owner = x.Owner[p], Holder = x.Owner[p] >= 0 ? Math.Max(-1, x.Holder[p]) : -1 };
        double area = x.AreaKm2[p];
        s.Settled = area > 0 && x.People[p] * 1000 / area >= r.SettledPerKm2;
        if (s.Owner >= 0)
        {
            s.Ordinary = res.DaysOf(ReachChannel.Revenue, p) <= res.OrdinaryDays && res.DaysOf(ReachChannel.Justice, p) <= res.OrdinaryDays;
            foreach (var c in Enum.GetValues<ReachChannel>())
                if (res.DaysOf(c, p) <= res.CapOf(c, x.MaxDays)) { s.Reaches = true; break; }
        }
        // The band: density of the province × border length × a day's depth. Splitting a province into parts of the same
        // density changes neither the density nor the total length, so the exposure does not depend on the grid (D3).
        if (area > 0)
        {
            s.BandKm2 = borderKm * x.BandKm[p] * r.BandDays;
            double f = s.BandKm2 / area;
            s.BandOutput = x.Output[p] * f;
            s.BandPeople = x.People[p] * f;
            s.BandPeasants = x.Peasants[p] * f;
            s.BandPeasantOutput = x.People[p] > 0 ? s.BandOutput * x.Peasants[p] / x.People[p] : 0;
        }
        return s;
    }

    // ------------------------------------------------------------------ would a commission pay

    /// <summary>Annuity factor: the present value of 1 a year for <paramref name="years"/> at <paramref name="rate"/>.</summary>
    public static double Annuity(double rate, double years) => rate > 1e-9 ? (1 - Math.Pow(1 + rate, -years)) / rate : years;

    static void Commission(FrontierInput x, FrontierRules r, FrontierResult res)
    {
        var index = new Dictionary<(int, int, int, int), int>();
        for (int i = 0; i < res.Edges.Count; i++)
        {
            var e = res.Edges[i];
            // Order the two holders so that a stretch is the same whichever province is numbered first.
            bool flip = (e.A.Owner, e.A.Holder).CompareTo((e.B.Owner, e.B.Holder)) > 0;
            var a = flip ? e.B : e.A;
            var b = flip ? e.A : e.B;
            var key = (a.Owner, a.Holder, b.Owner, b.Holder);
            if (!index.TryGetValue(key, out int si))
            {
                si = res.Stretches.Count;
                index[key] = si;
                res.Stretches.Add(new FrontierStretch { RealmA = a.Owner, HolderA = a.Holder, RealmB = b.Owner, HolderB = b.Holder });
            }
            var st = res.Stretches[si];
            e.Stretch = si;
            st.Edges.Add(i);
            st.BorderKm += e.BorderKm;
            // Courts on both sides: both holders' justice reaches the edge ordinarily. Only there can a record be
            // made and kept (R§1.5 verdict 2: registers and courts on both sides come close to necessary).
            if (a.Ordinary && b.Ordinary)
            {
                st.CourtsBothSides = true;
                st.ValueBaseA += a.BandOutput + (a.Settled && b.Settled ? a.BandPeasantOutput : 0);
                st.ValueBaseB += b.BandOutput + (a.Settled && b.Settled ? b.BandPeasantOutput : 0);
            }
        }
        foreach (var st in res.Stretches)
        {
            st.Cost = x.CommissionCostSide;
            if (st.RealmA < 0 || st.RealmB < 0 || !st.CourtsBothSides) continue;
            // Gold a year lost per gold of protected output a month, at the contested share; a listed record removes
            // half of it.
            double perUnit = 12 * x.TakeShare * r.ListedReduction;
            double annA = Annuity(RateOf(x, st.RealmA), r.HorizonYears), annB = Annuity(RateOf(x, st.RealmB), r.HorizonYears);
            st.WorthA = st.ValueBaseA * perUnit * r.ContestedShare * annA;
            st.WorthB = st.ValueBaseB * perUnit * r.ContestedShare * annB;
            double needA = st.ValueBaseA > 0 ? st.Cost / (st.ValueBaseA * perUnit * annA) : double.PositiveInfinity;
            double needB = st.ValueBaseB > 0 ? st.Cost / (st.ValueBaseB * perUnit * annB) : double.PositiveInfinity;
            st.BreakEvenShare = Math.Max(needA, needB);
            st.WouldRecord = st.WorthA >= st.Cost && st.WorthB >= st.Cost;
        }
    }

    static double RateOf(FrontierInput x, int realm) => realm >= 0 && realm < x.Rate.Length && double.IsFinite(x.Rate[realm]) ? x.Rate[realm] : 0.1;
}

/// <summary>
/// The frontier shadow read from the state (frontiers.md §12 item 0): the snapshot, the cached result for the UI, and
/// the words for every number. Reads only: no state is written, no random number is drawn, and the result is not saved.
/// </summary>
public sealed partial class Simulation
{
    double[][]? frontierBorderKm;
    FrontierResult? frontierCache;
    FrontierInput? frontierInputCache;
    (int, int, int) frontierKey = (-1, -1, -1);

    /// <summary>The shadow for the current state, recomputed when ownership, holdings or the month's economy change.</summary>
    public FrontierResult Frontiers()
    {
        var key = (OwnerVersion, RealmVersion, EconomyVersion);
        if (frontierCache != null && frontierKey == key) return frontierCache;
        var input = FrontierInput();
        frontierCache = Frontier.Compute(input);
        frontierInputCache = input;
        frontierKey = key;
        return frontierCache;
    }

    /// <summary>The snapshot the last <see cref="Frontiers"/> was computed from.</summary>
    public FrontierInput FrontiersInput() { Frontiers(); return frontierInputCache!; }

    /// <summary>Length of the shared border of each province with each of its <see cref="Sim.Map.ProvinceDef.Neighbors"/>,
    /// in km: 4-connected pixel edges × π/4 (the mean overcount of a randomly oriented line) × km per pixel. Straits: 0.</summary>
    public double[][] BorderKm()
    {
        if (frontierBorderKm != null) return frontierBorderKm;
        int n = Map.Count, w = Map.Width, h = Map.Height;
        var counts = new int[n][];
        for (int p = 0; p < n; p++) counts[p] = new int[Map.Provinces[p].Neighbors.Length];
        var px = Map.Pixels;
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                int i = row + x, a = px[i];
                if (x + 1 < w && px[i + 1] != a) Count(a, px[i + 1]);
                if (y + 1 < h && px[i + w] != a) Count(a, px[i + w]);
            }
        }
        double km = Map.KmPerPixel * Math.PI / 4;
        var result = new double[n][];
        for (int p = 0; p < n; p++) result[p] = counts[p].Select(c => c * km).ToArray();
        return frontierBorderKm = result;

        void Count(int a, int b)
        {
            int ka = Array.IndexOf(Map.Provinces[a].Neighbors, b), kb = Array.IndexOf(Map.Provinces[b].Neighbors, a);
            if (ka >= 0) counts[a][ka]++;
            if (kb >= 0) counts[b][kb]++;
        }
    }

    /// <summary>Gold one holder pays for its commissioner's retinue (<see cref="FrontierRules"/>): horse at the
    /// indentured rate, foot and servants at regiment_upkeep, for the months a commission sits.</summary>
    public double CommissionCostSide(FrontierRules r) =>
        (r.CommissionHorse * r.HorseOverFoot + r.CommissionFoot) / 1000.0 * D.RegimentUpkeep * r.CommissionMonths;

    /// <summary>Everything the shadow reads, from the state as it is.</summary>
    public FrontierInput FrontierInput(FrontierRules? rules = null)
    {
        var r = rules ?? new FrontierRules();
        var rr = RR;
        int n = Map.Count;
        var x = new FrontierInput
        {
            Count = n, Land = new bool[n], Passable = new bool[n], Owner = new int[n], Holder = new int[n],
            AreaKm2 = new double[n], Output = new double[n], People = new double[n], Peasants = new double[n],
            Devastation = new double[n], BandKm = new double[n], Neighbors = new int[n][], StepDays = new double[n][],
            BorderKm = BorderKm(), MaxDays = rr.GripMaxDays,
            KmPerDay = Map.KmPerPixel * D.MovePixelsPerDay / rr.GripSpeedFactor,
            Realms = State.Countries.Count, Rate = new double[State.Countries.Count],
            CommissionCostSide = CommissionCostSide(r), TakeShare = D.RentShare,
        };
        int peasants = Data.PopClasses.IndexOf("peasants");
        double km2 = Map.KmPerPixel * Map.KmPerPixel;
        for (int p = 0; p < n; p++)
        {
            var pd = Map.Provinces[p];
            var ps = State.Provinces[p];
            x.Land[p] = !pd.Sea;
            x.Passable[p] = !pd.Impassable;
            x.Owner[p] = ps.Owner;
            x.Holder[p] = ps.Holder;
            x.Neighbors[p] = pd.Neighbors;
            var step = new double[pd.Neighbors.Length];
            for (int k = 0; k < step.Length; k++)
            {
                // As the grip search counts it (RealmGrip.GripSearch).
                bool nbSea = Map.Provinces[pd.Neighbors[k]].Sea;
                step[k] = pd.NeighborDays[k] * rr.GripSpeedFactor * (pd.Sea || nbSea ? rr.GripSeaFactor : 1) + (!pd.Sea && nbSea ? rr.GripEmbarkDays : 0);
            }
            x.StepDays[p] = step;
            if (pd.Sea) continue;
            x.AreaKm2[p] = pd.Area * km2;
            x.Output[p] = ProvinceOutput(p);
            foreach (var g in ps.Pops)
            {
                x.People[p] += g.Size;
                if (g.Class == peasants) x.Peasants[p] += g.Size;
            }
            x.Devastation[p] = ps.Devastation;
            x.BandKm[p] = D.MovePixelsPerDay / Math.Max(0.1, TerrainOf(p).MovementCost) * Map.KmPerPixel;
        }
        var fortress = Data.Buildings.TryGet("fortress", out _) ? "fortress" : null;
        var courthouse = Data.Buildings.TryGet("courthouse", out _) ? "courthouse" : null;
        var temple = Data.Buildings.TryGet("temple", out _) ? "temple" : null;
        foreach (var c in State.Countries)
        {
            if (!c.Alive) continue;
            int id = c.Id;
            double rate = LoanRateOffered(id);
            x.Rate[id] = double.IsFinite(rate) ? rate : D.MaxRate;
            var seats = CrownSeats(id);
            bool capital = c.Capital >= 0 && State.Provinces[c.Capital].Owner == id;
            foreach (int s in seats)
            {
                string what = s == c.Capital ? $"the capital, {ProvinceName(s)}" : $"the royal castle at {ProvinceName(s)}";
                x.Sources.Add(new(id, ReachChannel.Revenue, -1, s, $"{what} (the crown's collectors)"));
                x.Sources.Add(new(id, ReachChannel.Justice, -1, s, $"{what} (the crown's bailiffs judge its own land)"));
                x.Sources.Add(new(id, ReachChannel.Force, -2, s, s == c.Capital ? $"the crown's household at the capital, {ProvinceName(s)}" : $"the royal castle at {ProvinceName(s)}"));
            }
            if (capital) x.Sources.Add(new(id, ReachChannel.Justice, -2, c.Capital, $"the king's court at the capital, {ProvinceName(c.Capital)}"));
            foreach (int p in ProvincesOf(id))
            {
                var ps = State.Provinces[p];
                if (courthouse != null && ps.Buildings.Contains(courthouse))
                    x.Sources.Add(new(id, ReachChannel.Justice, -2, p, $"the courthouse at {ProvinceName(p)}"));
                if (fortress != null && ps.Buildings.Contains(fortress) && ps.Controller == id)
                {
                    int levels = FortLevel(p) - (int)Math.Round(TerrainOf(p).Modifiers.GetValueOrDefault(ModKeys.FortLevel));
                    x.Sources.Add(new(id, ReachChannel.Force, -2, p,
                        $"the fortress at {ProvinceName(p)} ({levels} fort levels: finance prices its garrison at {Breakdown.Num(levels * D.GarrisonPerFortLevel, 2)} gold a month; men are not stored)"));
                }
                if (temple != null && ps.Buildings.Contains(temple))
                    x.Sources.Add(new(id, ReachChannel.Religion, -2, p, $"the temple at {ProvinceName(p)}"));
            }
            foreach (int lid in LordsOf(id))
            {
                var l = State.Realm.Lords[lid];
                if (l.Seat < 0) continue;
                string house = $"House {HouseName(l.House)}";
                x.Sources.Add(new(id, ReachChannel.Revenue, lid, l.Seat, $"the seat of {house} at {ProvinceName(l.Seat)}"));
                x.Sources.Add(new(id, ReachChannel.Justice, lid, l.Seat,
                    $"{house}'s court at {ProvinceName(l.Seat)} ({(l.Privileges.Contains("high_justice") ? "high and low justice" : "low justice")})"));
                x.Sources.Add(new(id, ReachChannel.Force, -2, l.Seat, $"the retinue of {house} at {ProvinceName(l.Seat)} ({Breakdown.Num(l.Retinue, 0)} men)"));
            }
        }
        if (MarketsOn)
            foreach (var m in State.Markets!.List)
            {
                int o = m.Town >= 0 ? State.Provinces[m.Town].Owner : -1;
                if (o >= 0) x.Sources.Add(new(o, ReachChannel.Market, -2, m.Town, $"the market of {ProvinceName(m.Town)}"));
            }
        foreach (var h in State.Diplomacy.Homages) x.Ties.Add((h.Subject, h.Overlord, "homage"));
        foreach (var t in State.Diplomacy.Tributes) x.Ties.Add((t.Payer, t.Receiver, "tribute"));
        return x;
    }

    // ------------------------------------------------------------------ words

    public static string ChannelName(ReachChannel c) => c switch
    {
        ReachChannel.Force => "Force", ReachChannel.Revenue => "Revenue", ReachChannel.Justice => "Justice",
        ReachChannel.Market => "Market", _ => "Religion",
    };

    public static string ClassName(EdgeClass c) => c switch
    {
        EdgeClass.Recorded => "recorded line", EdgeClass.Customary => "customary edge", EdgeClass.March => "march", _ => "open",
    };

    /// <summary>Who holds a stretch's side: a lord, a crown's domain, or nobody.</summary>
    public string FrontierHolderName(int realm, int holder) =>
        realm < 0 ? "nobody" : holder >= 0 && LordById(holder) is { } l ? $"{LordName(l)} ({State.Countries[realm].Tag})" : $"the crown of {CountryName(realm)}";

    /// <summary>How a channel reaches a province: its days and from where, with what counts as reaching.</summary>
    public Breakdown FrontierReach(FrontierResult f, int p, ReachChannel c)
    {
        var b = new Breakdown();
        int o = State.Provinces[p].Owner;
        double d = f.DaysOf(c, p);
        var x = FrontiersInput();
        if (o < 0) { b.Note("No owner: no channel of any realm reaches here."); return b; }
        int si = f.Source[(int)c][p];
        if (si < 0 || !double.IsFinite(d))
        {
            b.Note(c switch
            {
                ReachChannel.Market => MarketsOn ? "No market town of the realm within reach" : "Markets are off",
                ReachChannel.Religion => "No temple of the realm within reach (the church system is not built yet)",
                _ => $"Nothing of the realm's within {Breakdown.Num(x.MaxDays, 0)} days",
            });
            return b;
        }
        b.Base($"{Breakdown.Num(d, 1)} days from {x.Sources[si].What}", d);
        double cap = f.CapOf(c, x.MaxDays);
        if (c is ReachChannel.Revenue or ReachChannel.Justice)
            b.Note(d <= f.OrdinaryDays ? $"Ordinary: within {Breakdown.Num(f.OrdinaryDays, 1)} days ({Breakdown.Num(f.Rules.OrdinaryKm, 0)} km, Scott's radius)"
                : $"Beyond the ordinary {Breakdown.Num(f.OrdinaryDays, 1)} days: reached by visits, not ordinarily");
        else b.Note(d <= cap ? $"Reaches: within {Breakdown.Num(cap, 1)} days" : $"Beyond {Breakdown.Num(cap, 1)} days: does not reach");
        return b;
    }

    /// <summary>An edge in words: its class and why, and each exposure term with its condition.</summary>
    public string FrontierEdgeText(FrontierResult f, FrontierEdge e)
    {
        var sb = new System.Text.StringBuilder();
        string Side(EdgeSide s) => s.Owner < 0 ? $"{ProvinceName(s.Province)} (nobody's)" : $"{ProvinceName(s.Province)} ({State.Countries[s.Owner].Tag})";
        string Reach(EdgeSide s) => s.Owner < 0 ? "nobody reaches" : s.Ordinary ? "collects and judges ordinarily" :
            s.Reaches ? $"reaches only by {string.Join(", ", ReachedBy(f, s.Province))}" : "nothing of its realm reaches";
        sb.Append($"{Side(e.A)} – {Side(e.B)}, {Breakdown.Num(e.BorderKm, 0)} km: {ClassName(e.Class)}.\n");
        sb.Append($"  No boundary record exists. {Side(e.A)}: {Reach(e.A)}; {(e.A.Settled ? "people live here" : "almost empty")}. " +
                  $"{Side(e.B)}: {Reach(e.B)}; {(e.B.Settled ? "people live here" : "almost empty")}.\n");
        sb.Append($"  Exposure (gold of output a month within a day of the edge):\n");
        sb.Append($"    two collectors, one base {Breakdown.Num(e.TwoCollectors, 2)}" + (e.A.Ordinary && e.B.Ordinary ? $" ({Breakdown.Num(e.A.BandOutput, 2)} + {Breakdown.Num(e.B.BandOutput, 2)}; registers: no system yet)" : " (needs both sides to collect and judge here)") + "\n");
        sb.Append($"    pasture, wood and water {Breakdown.Num(e.Pasture, 2)}" + (e.A.Settled && e.B.Settled ? " (the villagers' output on both sides; the commons themselves are settlement's, not built)" : " (needs people on both sides)") + "\n");
        sb.Append($"    people counted by the other side {Breakdown.Num(e.PeopleCounted, 2)}" + (e.Ties.Length > 0 ? $" ({TieText(e.Ties)})" : " (no tie; flows of people across the edge are not built)") + "\n");
        sb.Append($"    seizures {Breakdown.Num(e.Seizures, 2)} (land laid waste in the band; disorder and peacetime raids are not built)\n");
        sb.Append("    new value 0 (a mine, toll or settlers placed on claimed land: events, none in a shadow)\n");
        if (e.Stretch >= 0) sb.Append(StretchText(f.Stretches[e.Stretch], f));
        return sb.ToString();
    }

    string TieText(string ties) => string.Join("; ", ties.Split("; ").Select(t =>
    {
        var parts = t.Split(':');
        var ids = parts[0].Split('>');
        return $"{State.Countries[int.Parse(ids[0])].Tag} pays {State.Countries[int.Parse(ids[1])].Tag} ({parts[1]})";
    }));

    IEnumerable<string> ReachedBy(FrontierResult f, int p)
    {
        var x = FrontiersInput();
        foreach (var c in Enum.GetValues<ReachChannel>())
            if (f.DaysOf(c, p) <= f.CapOf(c, x.MaxDays)) yield return $"{ChannelName(c).ToLowerInvariant()} ({Breakdown.Num(f.DaysOf(c, p), 1)} d)";
    }

    /// <summary>A stretch's commission in words.</summary>
    public string StretchText(FrontierStretch s, FrontierResult f)
    {
        string a = FrontierHolderName(s.RealmA, s.HolderA), b = FrontierHolderName(s.RealmB, s.HolderB);
        if (s.RealmA < 0 || s.RealmB < 0) return $"  Stretch {a} – {b}: nobody on one side to sit on a commission.\n";
        if (!s.CourtsBothSides) return $"  Stretch {a} – {b} ({Breakdown.Num(s.BorderKm, 0)} km): no stretch where both keep courts; no record could be made or kept.\n";
        return $"  Stretch {a} – {b} ({Breakdown.Num(s.BorderKm, 0)} km): a listed record would protect {Breakdown.Num(s.ValueBaseA, 2)} and " +
               $"{Breakdown.Num(s.ValueBaseB, 2)} gold a month of output; at {Breakdown.Num(f.Rules.ContestedShare * 100, 0)}% contested a year it is worth " +
               $"{Breakdown.Num(s.WorthA, 1)} and {Breakdown.Num(s.WorthB, 1)} gold over {Breakdown.Num(f.Rules.HorizonYears, 0)} years against {Breakdown.Num(s.Cost, 1)} each for the " +
               $"commissioners' retinues: {(s.WouldRecord ? "a commission would pay" : "a commission would not pay")} (both would pay at {Breakdown.Num(s.BreakEvenShare * 100, 1)}% contested).\n";
    }
}
