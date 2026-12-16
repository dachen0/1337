using System.Collections.Frozen;
using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>How a place gained depth in a practice (statistics, messages and tooltips).</summary>
public enum KnowRoute { Doing = 0, Land = 1, Sea = 2, Court = 3, Culture = 4, War = 5, Masters = 6, Hired = 7, Refugees = 8, Conquest = 9 }

/// <summary>An advance was recognised in (or lost by) a province: for statistics (the CLI) and tests.</summary>
public readonly record struct AdvanceNote(int Advance, int Province, int Day, bool Gained, bool Independent, KnowRoute Route);

/// <summary>Session counters for headless calibration (not saved): depth gained and lost, by route, weighted by people.</summary>
public sealed class KnowHowStats
{
    /// <summary>[practice][route]: depth × thousands of people gained by each route.</summary>
    public double[][] Gain = Array.Empty<double[]>();
    /// <summary>[practice]: depth × thousands lost to forgetting, sudden death of people, occupation, bans.</summary>
    public double[] Forgot = Array.Empty<double>(), Died = Array.Empty<double>(), Sacked = Array.Empty<double>(), Banned = Array.Empty<double>();
    public int MastersArrived, HiredArrived, RefugeesArrived;
}

/// <summary>
/// Know-how (docs/design/technique.md, PLAN.md §5.7): practices with a depth in every province that grows by doing,
/// is capped by the practices it leans on, is learned from deeper places in contact, moves with masters and is lost
/// when practitioners die, flee or go idle. Named advances are thresholds recognised from the depths. Effects run
/// through the modifier system and a few hooks, scaled continuously by depth. Work is monthly (a third of the
/// practices each month), yearly (masters, realms' announcements, the AI) and on the event queue (masters arriving).
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Bumped whenever depths change (map mode and panels refresh on it).</summary>
    public int TechniqueVersion;
    public Action<AdvanceNote>? AdvanceObserver;
    public readonly KnowHowStats KnowHowStats = new();

    KnowHowState KH => State.KnowHow;
    PracticeDefines PDef => Data.PracticeDefines;

    // ------------------------------------------------------------------ caches (not saved; rebuilt from the data, the map and the state)

    bool khReady;
    double[] khCap = Array.Empty<double>();          // land capacity by terrain and size (static)
    int[] khLand = Array.Empty<int>();               // land provinces in id order
    int[][] khZones = Array.Empty<int[]>();          // sea zones next to each province
    int[] khSeaZones = Array.Empty<int>();           // sea zones in id order
    int[][] khZonePorts = Array.Empty<int[]>();      // land provinces next to each sea zone (by zone province id)
    int[][] khZoneZones = Array.Empty<int[]>();      // sea zones next to each sea zone
    readonly Dictionary<string, int> khLabels = new(StringComparer.Ordinal);
    int[][][] khTermLabels = Array.Empty<int[][]>(); // [practice][term] label ids of the term's jobs
    int[][] khAdvancesOf = Array.Empty<int[]>();     // [practice] advances that need it
    float[][] khThresholds = Array.Empty<float[]>(); // [practice] depths at which some advance needs it
    int[][] khApplies = Array.Empty<int[]>();        // [advance] land provinces it can apply to (coast, goods, terrain)
    int[][] khGrid = Array.Empty<int[]>();           // land provinces by grid cell (cell = a master's reach)
    double khGridCell = 1;
    int khGridW = 1, khGridH = 1;

    int GridCell(int p)
    {
        var pd = Map.Provinces[p];
        int gx = Math.Clamp((int)(pd.CenterX / khGridCell), 0, khGridW - 1), gy = Math.Clamp((int)(pd.CenterY / khGridCell), 0, khGridH - 1);
        return gy * khGridW + gx;
    }
    bool[] khCrossed = Array.Empty<bool>();
    readonly Dictionary<string, int[]> khUnlockedBy = new(StringComparer.Ordinal); // building id -> advances that unlock it
    // Effects by modifier key (frozen: these are looked up on every ProvinceMod and CountryMod call).
    FrozenDictionary<string, (int K, PracticeEffect E)[]> khProvinceFx = FrozenDictionary<string, (int, PracticeEffect)[]>.Empty,
        khRealmFx = FrozenDictionary<string, (int, PracticeEffect)[]>.Empty, khArmyFx = FrozenDictionary<string, (int, PracticeEffect)[]>.Empty;
    bool[] khUnlockable = Array.Empty<bool>();       // by building index: needs an advance
    (int K, PracticeEffect E)[] khJobFx = Array.Empty<(int, PracticeEffect)>();
    readonly Dictionary<int, int> khArmyHome = new();
    int khLastArmyId = -1;
    int[] khPracticeVersion = Array.Empty<int>();
    float[][] khUse = Array.Empty<float[]>();
    int[] khUseVersion = Array.Empty<int>();
    bool[][] khHas = Array.Empty<bool[]>();
    double[][] khRealmMean = Array.Empty<double[]>();
    int[][] khRealmMeanStamp = Array.Empty<int[]>();
    int[] khRealmMeanOwnership = Array.Empty<int>();
    KnowRefs? stepRefs;
    KnowRefs? uiRefs;
    double[] khNext = Array.Empty<double>();
    double[] khAct = Array.Empty<double>();          // share of full activity of the practice being stepped (scratch)
    byte[] khRoute = Array.Empty<byte>();            // main route of its gain (scratch)
    int[] khNbrStart = Array.Empty<int>(), khNbr = Array.Empty<int>();  // land neighbours, CSR (-1 for sea)
    float[] khNbrDays = Array.Empty<float>();        // 1 / travel days to each
    // Per province: job-output factors by slot label (reference-equal strings from the data), rebuilt when depths change.
    (string Source, int Class, double Factor)[]?[] khJobFactors = Array.Empty<(string, int, double)[]?>();
    int[] khJobHint = Array.Empty<int>();             // where the next lookup in each province's factors starts (speed only)
    int[] khJobFactorStamp = Array.Empty<int>();
    int khDepthStamp;
    bool[] khHasJobFx = Array.Empty<bool>();
    readonly Dictionary<string, int[]> khJobFxByLabel = new(StringComparer.Ordinal); // job label -> indices into khJobFx
    int[][] khJobFxByGoods = Array.Empty<int[]>(), khJobFxByClass = Array.Empty<int[]>();
    List<ClassGrievance>?[] khGrievances = Array.Empty<List<ClassGrievance>?>();
    int khGrievanceCount = -1, khGrievanceDay = int.MinValue;

    const int RouteCount = 10;

    /// <summary>True once the know-how system is set up; builds its caches on first use after a load.</summary>
    bool KhOn => KH.Started && D.KnowHowEnabled && (khReady || BuildKnowHow());

    /// <summary>Know-how is on (know_how_enabled) and set up.</summary>
    public bool KnowHowOn => KhOn;

    bool BuildKnowHow() { EnsureKnowHow(); return true; }

    void EnsureKnowHow()
    {
        if (khReady && khNext.Length == Map.Count) return;
        int n = Map.Count, np = Data.Practices.Count, na = Data.Advances.Count;
        // Line saved state up with the data by id: a mod added or removed since the save must not shift depths.
        var oldP = KH.Practices;
        KH.Practices = new List<PracticeState>(np);
        for (int k = 0; k < np; k++)
        {
            var ps = oldP.Find(x => x.Id == Data.Practices[k].Id)
                     ?? (k < oldP.Count && oldP[k].Id == "" ? oldP[k] : null)
                     ?? new PracticeState { Depth = Enumerable.Repeat((float)Data.Practices[k].Floor, n).ToArray() };
            ps.Id = Data.Practices[k].Id;
            if (ps.Depth.Length != n) ps.Depth = Resized(ps.Depth, n, (float)Data.Practices[k].Floor);
            KH.Practices.Add(ps);
        }
        var oldA = KH.Advances;
        KH.Advances = new List<AdvanceState>(na);
        for (int a = 0; a < na; a++)
        {
            var ast = oldA.Find(x => x.Id == Data.Advances[a].Id)
                      ?? (a < oldA.Count && oldA[a].Id == "" ? oldA[a] : null) ?? new AdvanceState();
            ast.Id = Data.Advances[a].Id;
            KH.Advances.Add(ast);
        }
        if (KH.LastPop.Length != n) KH.LastPop = Resized(KH.LastPop, n, 0f);

        khCap = new double[n];
        var land = new List<int>();
        var zonesOf = new int[n][];
        var seaZones = new List<int>();
        for (int p = 0; p < n; p++)
        {
            var pd = Map.Provinces[p];
            if (pd.Sea) { seaZones.Add(p); zonesOf[p] = Array.Empty<int>(); continue; }
            land.Add(p);
            khCap[p] = pd.TerrainIndex < 0 ? 0 : Data.Terrains[pd.TerrainIndex].PopCapacity * AreaFactor(p);
            zonesOf[p] = pd.Neighbors.Where(z => Map.Provinces[z].Sea).OrderBy(z => z).ToArray();
        }
        khLand = land.ToArray();
        khZones = zonesOf;
        khNbrStart = new int[n + 1];
        var nbr = new List<int>();
        var nbrDays = new List<float>();
        for (int p = 0; p < n; p++)
        {
            khNbrStart[p] = nbr.Count;
            var pd = Map.Provinces[p];
            if (pd.Sea) continue;
            for (int i = 0; i < pd.Neighbors.Length; i++)
            {
                int q = pd.Neighbors[i];
                bool sea = Map.Provinces[q].Sea;
                nbr.Add(sea ? -1 : q);
                nbrDays.Add(sea ? 0f : (float)(1.0 / Math.Max(1, pd.NeighborDays[i])));
            }
        }
        khNbrStart[n] = nbr.Count;
        khNbr = nbr.ToArray();
        khNbrDays = nbrDays.ToArray();
        khSeaZones = seaZones.ToArray();
        khZonePorts = new int[n][];
        khZoneZones = new int[n][];
        for (int p = 0; p < n; p++)
        {
            if (!Map.Provinces[p].Sea) continue;
            khZonePorts[p] = Map.Provinces[p].Neighbors.Where(q => !Map.Provinces[q].Sea).OrderBy(q => q).ToArray();
            khZoneZones[p] = Map.Provinces[p].Neighbors.Where(q => Map.Provinces[q].Sea).OrderBy(q => q).ToArray();
        }

        khLabels.Clear();
        khTermLabels = new int[np][][];
        for (int k = 0; k < np; k++)
        {
            var terms = Data.Practices[k].Activity;
            khTermLabels[k] = new int[terms.Count][];
            for (int t = 0; t < terms.Count; t++)
                khTermLabels[k][t] = terms[t].Jobs.Select(j =>
                {
                    if (!khLabels.TryGetValue(j, out int id)) khLabels[j] = id = khLabels.Count;
                    return id;
                }).ToArray();
        }
        khAdvancesOf = new int[np][];
        for (int k = 0; k < np; k++)
            khAdvancesOf[k] = Enumerable.Range(0, na).Where(a => Data.Advances[a].Needs.Any(x => x.Practice == k)).ToArray();
        khThresholds = new float[np][];
        for (int k = 0; k < np; k++)
            khThresholds[k] = Data.Advances.All.SelectMany(a => a.Needs).Where(x => x.Practice == k).Select(x => (float)x.Depth).Distinct().ToArray();
        khCrossed = new bool[n];
        khApplies = new int[na][];
        for (int a = 0; a < na; a++)
        {
            var def = Data.Advances[a];
            khApplies[a] = khLand.Where(p =>
            {
                var pd = Map.Provinces[p];
                return (!def.Coastal || pd.Coastal) && (def.GoodsIndex.Length == 0 || Array.IndexOf(def.GoodsIndex, pd.GoodsIndex) >= 0)
                       && (def.TerrainIndex.Length == 0 || Array.IndexOf(def.TerrainIndex, pd.TerrainIndex) >= 0);
            }).ToArray();
        }
        // Coarse grid for finding places within a master's reach.
        double cell = PDef.MasterRangeKm / D.CampaignKmPerPixel;
        khGridCell = Math.Max(16, cell);
        khGridW = (int)Math.Ceiling(Map.Width / khGridCell) + 1;
        khGridH = (int)Math.Ceiling(Map.Height / khGridCell) + 1;
        var grid = Enumerable.Range(0, khGridW * khGridH).Select(_ => new List<int>()).ToArray();
        foreach (int p in khLand) grid[GridCell(p)].Add(p);
        khGrid = grid.Select(l => l.ToArray()).ToArray();

        khUnlockedBy.Clear();
        foreach (var bd in Data.Buildings.All)
        {
            var by = Enumerable.Range(0, na).Where(a => Data.Advances[a].Unlocks.Contains(bd.Id)).ToArray();
            if (by.Length > 0) khUnlockedBy[bd.Id] = by;
        }
        var job = new List<(int, PracticeEffect)>();
        var prov = new Dictionary<string, List<(int, PracticeEffect)>>();
        var realm = new Dictionary<string, List<(int, PracticeEffect)>>();
        var army = new Dictionary<string, List<(int, PracticeEffect)>>();
        for (int k = 0; k < np; k++)
            foreach (var e in Data.Practices[k].Effects)
            {
                if (e.Key == PracticeEffect.JobOutput) { job.Add((k, e)); continue; }
                var into = e.Scope switch { "province" => prov, "army" => army, _ => realm };
                if (!into.TryGetValue(e.Key, out var l)) into[e.Key] = l = new();
                l.Add((k, e));
            }
        khJobFx = job.ToArray();
        khHasJobFx = new bool[np];
        foreach (var (k, _) in khJobFx) khHasJobFx[k] = true;
        khJobFxByLabel.Clear();
        for (int i = 0; i < khJobFx.Length; i++)
            foreach (var label in khJobFx[i].E.Jobs)
                khJobFxByLabel[label] = khJobFxByLabel.TryGetValue(label, out var l) ? l.Append(i).ToArray() : new[] { i };
        khJobFxByGoods = Enumerable.Range(0, Data.Goods.Count)
            .Select(g => Enumerable.Range(0, khJobFx.Length).Where(i => Array.IndexOf(khJobFx[i].E.GoodsIndex, g) >= 0).ToArray()).ToArray();
        khJobFxByClass = Enumerable.Range(0, Data.PopClasses.Count)
            .Select(c => Enumerable.Range(0, khJobFx.Length).Where(i => khJobFx[i].E.ClassIndex == c).ToArray()).ToArray();
        khProvinceFx = prov.ToFrozenDictionary(x => x.Key, x => x.Value.ToArray(), StringComparer.Ordinal);
        khRealmFx = realm.ToFrozenDictionary(x => x.Key, x => x.Value.ToArray(), StringComparer.Ordinal);
        khArmyFx = army.ToFrozenDictionary(x => x.Key, x => x.Value.ToArray(), StringComparer.Ordinal);
        khUnlockable = Data.Buildings.All.Select(bd => khUnlockedBy.ContainsKey(bd.Id)).ToArray();

        khArmyHome.Clear();
        foreach (var h in KH.Armies) khArmyHome[h.Army] = h.Province;
        khLastArmyId = -1;
        khPracticeVersion = new int[np];
        khUse = new float[np][];
        khUseVersion = Enumerable.Repeat(-1, np).ToArray();
        khRealmMean = new double[np][];
        khRealmMeanStamp = new int[np][];
        khRealmMeanOwnership = Enumerable.Repeat(int.MinValue, np).ToArray();
        khNext = new double[n];
        khJobFactors = new (string, int, double)[]?[n];
        khJobHint = new int[n];
        khJobFactorStamp = Enumerable.Repeat(-1, n).ToArray();
        khDepthStamp = 0;
        stepRefs = new KnowRefs();
        uiRefs = new KnowRefs();
        if (KnowHowStats.Gain.Length != np)
        {
            KnowHowStats.Gain = Enumerable.Range(0, np).Select(_ => new double[RouteCount]).ToArray();
            KnowHowStats.Forgot = new double[np]; KnowHowStats.Died = new double[np];
            KnowHowStats.Sacked = new double[np]; KnowHowStats.Banned = new double[np];
        }
        khReady = true;
        // Advances recognised now (a pure function of the saved depths).
        khHas = new bool[na][];
        for (int a = 0; a < na; a++)
        {
            khHas[a] = new bool[n];
            foreach (int p in khLand) khHas[a][p] = Recognised(a, p);
        }
    }

    // ------------------------------------------------------------------ queries

    public int PracticeCount => Data.Practices.Count;

    /// <summary>Depth of a practice in a province: the skill of the people there.</summary>
    public double Depth(int practice, int p)
    {
        if (practice < 0 || practice >= KH.Practices.Count) return 0;
        var d = KH.Practices[practice].Depth;
        return p >= 0 && p < d.Length ? d[p] : 0;
    }

    /// <summary>
    /// Depth a province can use: its own, or what it can buy from the best place within trade reach (land neighbours
    /// and the ports on its seas) less the practice's import gap. Using is not making.
    /// </summary>
    public double UseDepth(int practice, int p)
    {
        if (practice < 0 || practice >= Data.Practices.Count || p < 0 || p >= Map.Count || Map.Provinces[p].Sea) return 0;
        EnsureKnowHow();
        return EnsureUse(practice)[p];
    }

    float[] EnsureUse(int k)
    {
        if (khUseVersion[k] == khPracticeVersion[k] && khUse[k] != null) return khUse[k];
        var dep = KH.Practices[k].Depth;
        var use = khUse[k] ?? new float[Map.Count];
        double gap = Data.Practices[k].ImportGap;
        // Best depth among the ports of each sea zone.
        var zoneMax = new double[Map.Count];
        foreach (int z in khSeaZones)
        {
            double m = 0;
            foreach (int q in khZonePorts[z]) m = Math.Max(m, dep[q]);
            zoneMax[z] = m;
        }
        foreach (int p in khLand)
        {
            double best = 0;
            foreach (int q in Map.Provinces[p].Neighbors)
                best = Math.Max(best, Map.Provinces[q].Sea ? zoneMax[q] : dep[q]);
            use[p] = (float)Math.Max(dep[p], best - gap);
        }
        khUse[k] = use;
        khUseVersion[k] = khPracticeVersion[k];
        return use;
    }

    /// <summary>Whether the advance is recognised in the province now (from the depths).</summary>
    public bool HasAdvance(int advance, int p)
    {
        if (advance < 0 || advance >= Data.Advances.Count || p < 0 || p >= Map.Count) return false;
        EnsureKnowHow();
        return khHas[advance][p];
    }

    /// <summary>Whether an advance can arise in a province at all (coast, goods, terrain).</summary>
    public bool AdvanceApplies(int advance, int p)
    {
        EnsureKnowHow();
        return Array.BinarySearch(khApplies[advance], p) >= 0;
    }

    /// <summary>How far a province is from an advance: the summed shortfall of the depths it needs (0 when recognised).</summary>
    public double AdvanceShortfall(int advance, int p)
    {
        double s = 0;
        foreach (var (k, need) in Data.Advances[advance].Needs) s += Math.Max(0, need - KH.Practices[k].Depth[p]);
        return s;
    }

    /// <summary>Share of a realm's people living where an advance is recognised.</summary>
    public double AdvanceShare(int c, int advance)
    {
        EnsureKnowHow();
        double all = 0, has = 0;
        foreach (int p in ProvincesOf(c))
        {
            double pop = TotalPop(p);
            all += pop;
            if (khHas[advance][p]) has += pop;
        }
        return all > 0 ? has / all : 0;
    }

    /// <summary>Masters on the road: (from, to, practice, route, arrival day), in arrival order.</summary>
    public List<(int From, int To, int Practice, KnowRoute Route, int Day)> MastersOnTheRoad()
    {
        var list = new List<(int, int, int, KnowRoute, int)>();
        foreach (var e in State.Events.Heap)
            if (e.Kind == EventKind.MastersArrive)
                list.Add((e.B / 64, e.A & 0xFFFF, e.B % 64, (KnowRoute)(e.A >> 16), e.Day));
        list.Sort((x, y) => x.Item5 != y.Item5 ? x.Item5.CompareTo(y.Item5) : x.Item2.CompareTo(y.Item2));
        return list;
    }

    /// <summary>The highest depth reached anywhere (the frontier), and where.</summary>
    public (double Depth, int Province) Frontier(int practice)
    {
        var dep = KH.Practices[practice].Depth;
        double best = 0; int at = -1;
        foreach (int p in khLandOrAll()) if (dep[p] > best) { best = dep[p]; at = p; }
        return (best, at);
    }

    IEnumerable<int> khLandOrAll()
    {
        EnsureKnowHow();
        return khLand;
    }

    /// <summary>Depth weighted by land capacity over a realm's provinces (make or use).</summary>
    public double RealmDepth(int c, int k, bool use = false)
    {
        if (c < 0 || c >= State.Countries.Count) return 0;
        EnsureKnowHow();
        if (use)
        {
            var u = EnsureUse(k);
            double s = 0, w = 0;
            foreach (int p in ProvincesOf(c)) { s += khCap[p] * u[p]; w += khCap[p]; }
            return w > 0 ? s / w : 0;
        }
        int stamp = khPracticeVersion[k];
        if (khRealmMeanOwnership[k] != OwnershipVersion || khRealmMean[k] == null || khRealmMean[k].Length != State.Countries.Count)
        {
            khRealmMean[k] = new double[State.Countries.Count];
            khRealmMeanStamp[k] = Enumerable.Repeat(-1, State.Countries.Count).ToArray();
            khRealmMeanOwnership[k] = OwnershipVersion;
        }
        if (khRealmMeanStamp[k][c] == stamp) return khRealmMean[k][c];
        var dep = KH.Practices[k].Depth;
        double sum = 0, wt = 0;
        foreach (int p in ProvincesOf(c)) { sum += khCap[p] * dep[p]; wt += khCap[p]; }
        double v = wt > 0 ? sum / wt : 0;
        khRealmMean[k][c] = v;
        khRealmMeanStamp[k][c] = stamp;
        return v;
    }

    /// <summary>The deepest province a realm owns in a practice (the best workshop the crown can employ), and where.</summary>
    public (double Depth, int Province) RealmBest(int c, int k, bool use = false)
    {
        if (c < 0 || c >= State.Countries.Count) return (0, -1);
        EnsureKnowHow();
        int slot = use ? 2 * k + 1 : 2 * k;
        if (khBestStamp.Length != 2 * Data.Practices.Count)
        {
            khBest = new (double, int)[2 * Data.Practices.Count][];
            khBestStamp = Enumerable.Repeat(-1, 2 * Data.Practices.Count).ToArray();
            khBestOwnership = Enumerable.Repeat(int.MinValue, 2 * Data.Practices.Count).ToArray();
        }
        if (khBestStamp[slot] != khPracticeVersion[k] || khBestOwnership[slot] != OwnershipVersion || khBest[slot] == null || khBest[slot].Length != State.Countries.Count)
        {
            var dep = use ? EnsureUse(k) : KH.Practices[k].Depth;
            var best = new (double, int)[State.Countries.Count];
            for (int i = 0; i < best.Length; i++) best[i] = (0, -1);
            foreach (int p in khLand)
            {
                int o = State.Provinces[p].Owner;
                if (o >= 0 && o < best.Length && dep[p] > best[o].Item1) best[o] = (dep[p], p);
            }
            khBest[slot] = best;
            khBestStamp[slot] = khPracticeVersion[k];
            khBestOwnership[slot] = OwnershipVersion;
        }
        return khBest[slot][c];
    }

    (double, int)[][] khBest = Array.Empty<(double, int)[]>();
    int[] khBestStamp = Array.Empty<int>(), khBestOwnership = Array.Empty<int>();

    /// <summary>
    /// What a paymaster can equip its armies with: the best its own workshops can make, or (if it buys abroad and is
    /// not in debt) the best it can buy within trade reach of its land.
    /// </summary>
    public double PaymasterDepth(int c, int k, Breakdown? b = null)
    {
        var (make, at) = RealmBest(c, k);
        b?.Base(at >= 0 ? $"Made in our realm (best: {ProvinceName(at)})" : "Made in our realm", make);
        if (!IsBuying(c, k)) return make;
        if (InFinancialStraits(c)) { b?.Note("We buy abroad, but no one sells to a crown in financial straits"); return make; }
        var (buy, from) = RealmBest(c, k, use: true);
        if (buy > make)
        {
            b?.Note($"Bought abroad: depth {Breakdown.Num(buy, 2)}" + (from >= 0 ? $" (through {ProvinceName(from)})" : ""));
            return buy;
        }
        return make;
    }

    // ------------------------------------------------------------------ policies

    RealmKnowHow? RealmPolicy(int c)
    {
        var l = KH.Realms;
        int lo = 0, hi = l.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            if (l[mid].Country == c) return l[mid];
            if (l[mid].Country < c) lo = mid + 1; else hi = mid - 1;
        }
        return null;
    }

    RealmKnowHow RealmPolicyOrNew(int c)
    {
        var r = RealmPolicy(c);
        if (r != null) return r;
        r = new RealmKnowHow { Country = c };
        int i = 0;
        while (i < KH.Realms.Count && KH.Realms[i].Country < c) i++;
        KH.Realms.Insert(i, r);
        return r;
    }

    public int GuildPolicy(int c) => c >= 0 ? RealmPolicy(c)?.Guild ?? 0 : 0;
    public bool IsBanned(int c, int k) => c >= 0 && RealmPolicy(c) is { } r && r.Bans.BinarySearch(Data.Practices[k].Id, StringComparer.Ordinal) >= 0;
    public bool IsBuying(int c, int k) => c >= 0 && RealmPolicy(c) is { } r && r.Buying.BinarySearch(Data.Practices[k].Id, StringComparer.Ordinal) >= 0;

    /// <summary>The patent in force for a practice in a province, if any.</summary>
    public Patent? PatentAt(int p, int k)
    {
        string id = Data.Practices[k].Id;
        foreach (var x in KH.Patents) if (x.Province == p && x.Practice == id && x.Until > State.Day) return x;
        return null;
    }

    public bool RealmHasPatent(int c, int k)
    {
        string id = Data.Practices[k].Id;
        foreach (var x in KH.Patents) if (x.Country == c && x.Practice == id && x.Until > State.Day) return true;
        return false;
    }

    /// <summary>0..1: how strong the guilds are here (burghers), before the crown's policy.</summary>
    public double GuildStrength(int p)
    {
        int b = Data.PopClasses.IndexOf("burghers");
        double burghers = 0;
        if (b >= 0) foreach (var g in State.Provinces[p].Pops) if (g.Class == b) burghers += g.Size;
        return Math.Clamp(burghers / PDef.GuildBurghers, 0, 1);
    }

    /// <summary>Wage index from the land–labour ratio: above 1 where people are scarce for the land (after a plague).</summary>
    public double WageIndex(int p) => WageIndex(p, TotalPop(p));

    double WageIndex(int p, double pop)
    {
        EnsureKnowHow();
        double crowd = khCap[p] > 0 ? Math.Max(0.02, pop / khCap[p]) : PDef.ReferenceCrowding;
        return Math.Clamp(Math.Pow(PDef.ReferenceCrowding / crowd, PDef.WageElasticity), PDef.WageMin, PDef.WageMax);
    }

    // ------------------------------------------------------------------ measures and references

    /// <summary>Everything a step reads besides the depths: per-province measures (the day's) and per-practice references.</summary>
    sealed class KnowRefs
    {
        public int Day = int.MinValue;
        public int Classes, Labels, Burghers = -1;
        public double[] Pop = Array.Empty<double>(), ClassK = Array.Empty<double>(), LabelW = Array.Empty<double>();
        public double[] GoodsW = Array.Empty<double>(), FoodW = Array.Empty<double>(), MenHome = Array.Empty<double>();
        public double[] Wage = Array.Empty<double>(), Guild = Array.Empty<double>(), Spread = Array.Empty<double>(), Ship = Array.Empty<double>();
        public double[] GuildForget = Array.Empty<double>();  // forgetting of burghers' practices, by the crown's guild policy
        public int[] Owner = Array.Empty<int>();
        public bool[] Occupied = Array.Empty<bool>();
        public bool[] Pushed = Array.Empty<bool>();           // besieged, occupied or struck by plague this year: masters flee
        public int[] Culture = Array.Empty<int>();
        public float[] NbrW = Array.Empty<float>();           // weight of each land neighbour (parallel to khNbr), 0 for sea
        public bool[] AtWar = Array.Empty<bool>();
        public double[] MenUnder = Array.Empty<double>(), Pressing = Array.Empty<double>(), Income = Array.Empty<double>(), Debt = Array.Empty<double>();
        public int Practice = -1, PracticeVersion = -1, RefDay = int.MinValue;
        public double[] ZoneRef = Array.Empty<double>(), RealmBest = Array.Empty<double>(), CultureBest = Array.Empty<double>(), EnemyBest = Array.Empty<double>();
        public double[] ZoneTmp = Array.Empty<double>();
        public int[] RealmBestAt = Array.Empty<int>();
        public bool AnyBan, AnyPatent;
    }

    void FillMeasures(KnowRefs r)
    {
        if (r.Day == State.Day) return;
        int n = Map.Count, nc = Data.PopClasses.Count, nl = khLabels.Count, ncountry = State.Countries.Count;
        r.Classes = nc; r.Labels = nl; r.Burghers = Data.PopClasses.IndexOf("burghers");
        if (r.Pop.Length != n || r.ClassK.Length != n * nc || r.LabelW.Length != n * nl)
        {
            r.Pop = new double[n]; r.ClassK = new double[n * nc]; r.LabelW = new double[n * nl];
            r.GoodsW = new double[n]; r.FoodW = new double[n]; r.MenHome = new double[n]; r.Culture = new int[n];
            r.Wage = new double[n]; r.Guild = new double[n]; r.Spread = new double[n]; r.Ship = new double[n];
            r.GuildForget = new double[n]; r.Owner = new int[n]; r.Occupied = new bool[n]; r.Pushed = new bool[n];
            r.NbrW = new float[khNbr.Length];
        }
        else
        {
            Array.Clear(r.Pop); Array.Clear(r.ClassK); Array.Clear(r.LabelW); Array.Clear(r.GoodsW); Array.Clear(r.FoodW); Array.Clear(r.MenHome);
        }
        if (r.AtWar.Length != ncountry)
        {
            r.AtWar = new bool[ncountry]; r.MenUnder = new double[ncountry]; r.Pressing = new double[ncountry];
            r.Income = new double[ncountry]; r.Debt = new double[ncountry];
        }
        else { Array.Clear(r.MenUnder); Array.Clear(r.Pressing); }
        Span<double> cul = stackalloc double[Math.Max(1, Data.Cultures.Count)];
        khProvinceFx.TryGetValue(ModKeys.TechniqueSpread, out var spreadFx);
        khProvinceFx.TryGetValue(ModKeys.Shipping, out var shipFx);
        foreach (int p in khLand)
        {
            var ps = State.Provinces[p];
            r.Wage[p] = 1; r.Guild[p] = 0; r.Spread[p] = 1; r.Ship[p] = 1; r.GuildForget[p] = 1;
            r.Owner[p] = ps.Owner;
            r.Occupied[p] = ps.Owner >= 0 && ps.Controller != ps.Owner;
            r.Pushed[p] = false;
            if (ps.Pops.Count == 0) { r.Culture[p] = -1; continue; }
            cul.Clear();
            double pop = 0;
            foreach (var g in ps.Pops)
            {
                pop += g.Size;
                r.ClassK[p * nc + g.Class] += g.Size;
                if (g.Culture >= 0 && g.Culture < cul.Length) cul[g.Culture] += g.Size;
            }
            r.Pop[p] = pop;
            int best = -1;
            for (int c = 0; c < cul.Length; c++) if (cul[c] > 0 && (best < 0 || cul[c] > cul[best])) best = c;
            r.Culture[p] = best;
            var j = Jobs(p);
            var goods = GoodsOf(p);
            foreach (var f in j.Fills)
            {
                var slot = j.Slots[f.Slot];
                if (slot.Food > 0) r.FoodW[p] += f.Workers;
                if (goods != null && slot.Origin == JobOrigin.Land && slot.Source == goods.Name) r.GoodsW[p] += f.Workers;
                if (nl > 0 && khLabels.TryGetValue(slot.Source, out int l)) r.LabelW[p * nl + l] += f.Workers;
            }
            r.Wage[p] = WageIndex(p, pop);
            r.Pushed[p] = ps.SiegeBy >= 0 || r.Occupied[p]
                          || (State.Day - LastEpidemicDay(p) < 365 && RecentEpidemicDead(p, pop) > 0.05 * pop);
            double burghers = r.Burghers >= 0 ? r.ClassK[p * nc + r.Burghers] : 0;
            int policy = GuildPolicy(ps.Owner);
            r.Guild[p] = Math.Clamp(burghers / PDef.GuildBurghers, 0, 1) * (policy > 0 ? PDef.BackGuildResistance : policy < 0 ? PDef.BreakGuildResistance : 1);
            r.GuildForget[p] = policy > 0 ? PDef.BackGuildForget : policy < 0 ? PDef.BreakGuildForget : 1;
            r.Spread[p] = Math.Max(0.1, 1 + FxSum(spreadFx, p) + BuildingMod(ps, ModKeys.TechniqueSpread));
            if (Map.Provinces[p].Coastal) r.Ship[p] = Math.Max(0.1, 1 + FxSum(shipFx, p) + BuildingMod(ps, ModKeys.Shipping));
        }
        // Land neighbours: 1 / travel days, less across a realm border or a change of tongue.
        foreach (int p in khLand)
        {
            int owner = State.Provinces[p].Owner, cu = r.Culture[p];
            for (int i = khNbrStart[p]; i < khNbrStart[p + 1]; i++)
            {
                int q = khNbr[i];
                if (q < 0) { r.NbrW[i] = 0; continue; }
                double w = khNbrDays[i];
                if (State.Provinces[q].Owner != owner) w *= PDef.BorderFactor;
                if (r.Culture[q] != cu) w *= PDef.CultureFactor;
                r.NbrW[i] = (float)w;
            }
        }
        for (int c = 0; c < ncountry; c++)
        {
            var country = State.Countries[c];
            r.AtWar[c] = country.Alive && AtWarAny(c);
            r.Income[c] = Math.Max(0, country.LastIncome);
            r.Debt[c] = TotalDebt(c) / 100.0; // crown loans (Finance.cs)
        }
        foreach (var a in State.Armies)
        {
            if (a.Removed) continue;
            if (a.Owner >= 0 && a.Owner < ncountry) r.MenUnder[a.Owner] += a.Men / 1000.0;
            if (khArmyHome.TryGetValue(a.Id, out int home) && home >= 0 && home < n) r.MenHome[home] += a.Men / 1000.0;
        }
        foreach (int p in khLand)
        {
            int by = State.Provinces[p].SiegeBy;
            if (by >= 0 && by < ncountry) r.Pressing[by] += 1;
        }
        r.AnyBan = false;
        foreach (var x in KH.Realms) if (x.Bans.Count > 0) r.AnyBan = true;
        r.AnyPatent = KH.Patents.Count > 0;
        r.Day = State.Day;
        r.RefDay = int.MinValue;
    }

    double FxSum((int K, PracticeEffect E)[]? fx, int p)
    {
        if (fx == null) return 0;
        double v = 0;
        foreach (var (k, e) in fx) v += EffectValue(k, e, p);
        return v;
    }

    double BuildingMod(ProvinceState ps, string key)
    {
        double v = 0;
        foreach (var id in ps.Buildings)
            if (Data.Buildings.TryGet(id, out var bd) && bd.Modifiers.TryGetValue(key, out var m)) v += m;
        return v;
    }

    /// <summary>The references a practice's places learn from: best port on each sea within a few hops, best place in each realm, culture and enemy.</summary>
    void FillRefs(KnowRefs r, int k)
    {
        if (r.Practice == k && r.PracticeVersion == khPracticeVersion[k] && r.RefDay == State.Day) return;
        int n = Map.Count, nc = State.Countries.Count, ncul = Math.Max(1, Data.Cultures.Count);
        var dep = KH.Practices[k].Depth;
        if (r.ZoneRef.Length != n) r.ZoneRef = new double[n];
        if (r.ZoneTmp.Length != khSeaZones.Length) r.ZoneTmp = new double[khSeaZones.Length];
        if (r.RealmBest.Length != nc) { r.RealmBest = new double[nc]; r.RealmBestAt = new int[nc]; r.EnemyBest = new double[nc]; }
        if (r.CultureBest.Length != ncul) r.CultureBest = new double[ncul];
        Array.Clear(r.RealmBest); Array.Clear(r.EnemyBest); Array.Clear(r.CultureBest);
        Array.Fill(r.RealmBestAt, -1);
        // Sea: the best port of each zone, then relaxed over neighbouring zones (Bellman–Ford, at most sea_hops hops).
        foreach (int z in khSeaZones)
        {
            double m = 0;
            foreach (int q in khZonePorts[z]) m = Math.Max(m, dep[q]);
            r.ZoneRef[z] = m;
        }
        var tmp = r.ZoneTmp;
        for (int h = 0; h < PDef.SeaHops; h++)
        {
            for (int i = 0; i < khSeaZones.Length; i++)
            {
                int z = khSeaZones[i];
                double m = r.ZoneRef[z];
                foreach (int y in khZoneZones[z]) m = Math.Max(m, r.ZoneRef[y] - PDef.SeaHopLoss);
                tmp[i] = m;
            }
            for (int i = 0; i < khSeaZones.Length; i++) r.ZoneRef[khSeaZones[i]] = tmp[i];
        }
        foreach (int p in khLand)
        {
            var ps = State.Provinces[p];
            double d = dep[p];
            if (ps.Owner >= 0 && ps.Owner < nc && ps.Controller == ps.Owner && d > r.RealmBest[ps.Owner]) { r.RealmBest[ps.Owner] = d; r.RealmBestAt[ps.Owner] = p; }
            int cu = r.Culture[p];
            if (cu >= 0 && cu < ncul && d > r.CultureBest[cu]) r.CultureBest[cu] = d;
        }
        foreach (var w in State.Wars)
        {
            if (w.Attacker < nc && w.Defender < nc)
            {
                r.EnemyBest[w.Attacker] = Math.Max(r.EnemyBest[w.Attacker], r.RealmBest[w.Defender]);
                r.EnemyBest[w.Defender] = Math.Max(r.EnemyBest[w.Defender], r.RealmBest[w.Attacker]);
            }
        }
        r.Practice = k;
        r.PracticeVersion = khPracticeVersion[k];
        r.RefDay = State.Day;
    }

    /// <summary>Raw activity of a practice in a province (what exercises it), from the day's measures.</summary>
    double Activity(int k, int p, KnowRefs r, Breakdown? b = null)
    {
        var def = Data.Practices[k];
        var ps = State.Provinces[p];
        bool coastal = Map.Provinces[p].Coastal;
        int owner = ps.Owner;
        bool capital = owner >= 0 && State.Countries[owner].Capital == p;
        double sum = 0;
        var terms = def.Activity;
        for (int t = 0; t < terms.Count; t++)
        {
            var term = terms[t];
            if (term.Coastal && !coastal) continue;
            double v = 0;
            switch (term.KindId)
            {
                case 0: // class
                    if (term.ClassIndex >= 0) v = r.ClassK[p * r.Classes + term.ClassIndex];
                    break;
                case 1: // jobs
                {
                    var ids = khTermLabels[k][t];
                    foreach (int l in ids) v += r.LabelW[p * r.Labels + l];
                    if (term.GoodsIndex.Length > 0 && Array.IndexOf(term.GoodsIndex, Map.Provinces[p].GoodsIndex) >= 0) v += r.GoodsW[p];
                    if (term.Food) v += r.FoodW[p];
                    break;
                }
                case 2: // buildings
                    foreach (var id in ps.Buildings) if (term.Buildings.Count == 0 || term.Buildings.Contains(id)) v += 1;
                    if (ps.Constructing != null && (term.Buildings.Count == 0 || term.Buildings.Contains(ps.Constructing))) v += 0.5;
                    break;
                case 3: // war
                    if (capital && r.AtWar[owner]) v = r.MenUnder[owner] + 2 * r.Pressing[owner];
                    break;
                case 4: // armies
                    v = r.MenHome[p] * (owner >= 0 && r.AtWar[owner] ? 2 : 1);
                    break;
                case 5: // sieges
                    v = ps.SiegeBy >= 0 ? 1 : 0;
                    break;
                case 6: // income
                    if (capital) v = r.Income[owner];
                    break;
                case 7: // debt
                    if (capital) v = r.Debt[owner];
                    break;
                case 8: // epidemic
                    v = RecentEpidemicDead(p, r.Pop[p]);
                    break;
                case 9: // pop
                    v = r.Pop[p];
                    break;
            }
            if (v <= 0) continue;
            sum += v * term.Weight;
            if (b != null) b.Add(ActivityLabel(term, v), v * term.Weight);
        }
        return sum;
    }

    string ActivityLabel(ActivityTerm term, double v) => term.Kind switch
    {
        "class" => $"{Data.PopClasses[Math.Max(0, term.ClassIndex)].Name} ({Breakdown.Num(v, 1)}k)",
        "jobs" => $"Workers in {JobTermName(term)} ({Breakdown.Num(v, 1)}k)",
        "buildings" => term.Buildings.Count == 0 ? $"Buildings ({v:F1})"
            : $"{string.Join(", ", term.Buildings.Select(x => Data.Buildings.TryGet(x, out var bd) ? bd.Name : x))} ({v:F1})",
        "war" => $"War: the crown's arsenal ({Breakdown.Num(v, 1)}: thousands of men under arms + 2 a siege)",
        "armies" => $"Men raised here ({Breakdown.Num(v, 1)}k, doubled at war)",
        "sieges" => "Under siege",
        "income" => $"The crown's income ({Breakdown.Num(v, 1)} gold a month)",
        "debt" => $"The crown's debt ({Breakdown.Num(v * 100, 0)} gold)",
        "epidemic" => $"Dead in recent epidemics ({Breakdown.Num(v, 1)}k)",
        "pop" => $"People ({Breakdown.Num(v, 1)}k)",
        _ => term.Kind,
    };

    string JobTermName(ActivityTerm t)
    {
        var parts = new List<string>(t.Jobs);
        foreach (var g in t.Goods) parts.Add(Data.Goods.TryGet(g, out var gd) ? gd.Name.ToLowerInvariant() : g);
        if (t.Food) parts.Add("food");
        return string.Join(", ", parts);
    }

    double RecentEpidemicDead(int p, double pop)
    {
        double dead = 0;
        for (int d = 0; d < Data.Diseases.Count; d++)
        {
            if (Data.Diseases[d].Endemic) continue;
            var ds = DiseaseStateOf(d);
            if (State.Day - ds.LastStart[p] < 3650) dead += ds.LastToll[p] * pop;
        }
        return dead;
    }

    /// <summary>Share of full activity: raw / (raw + half).</summary>
    static double ActShare(double raw, double half) => raw / (raw + half);

    // ------------------------------------------------------------------ the rate of change of depth

    /// <summary>
    /// Depth gained (or lost) per year in a practice here now: doing, catching up by route, forgetting, occupation and
    /// bans. The step and the tooltips both use this, so the tooltip is what happens. <paramref name="parts"/> (if
    /// given) receives the gain by route (index <see cref="KnowRoute"/>).
    /// </summary>
    double DepthRate(int k, int p, KnowRefs r, Span<double> parts, Breakdown? b, out double loss, out double act)
    {
        var def = Data.Practices[k];
        var dep = KH.Practices[k].Depth;
        var ps = State.Provinces[p];
        double d = dep[p];
        int owner = ps.Owner;
        double pop = r.Pop[p];
        loss = 0; act = 0;
        if (pop < 0.001) { b?.Note("Nobody lives here"); return 0; }

        var ab = b == null ? null : new Breakdown();
        double raw = Activity(k, p, r, ab);
        act = ActShare(raw, def.ActivityHalf);
        double wage = r.Wage[p];
        double wageF = def.LabourSaving > 0 ? Math.Pow(wage, def.LabourSaving) : 1;
        double guild = r.Guild[p];
        double resist = def.GuildResistance > 0 ? Math.Max(0, 1 - def.GuildResistance * guild) : 1;
        bool banned = r.AnyBan && IsBanned(owner, k);
        // What it leans on, as far as it can be had here: made locally or bought from neighbours and ports.
        double cap = double.PositiveInfinity;
        int capBy = -1;
        foreach (var (s, lead) in def.Supports)
        {
            double c = EnsureUse(s)[p] + lead;
            if (c < cap) { cap = c; capBy = s; }
        }
        double room = Math.Clamp(cap - d, 0, 1);
        double dim = 1 / (1 + d / def.Diminish);
        double patent = r.AnyPatent && PatentAt(p, k) != null ? PDef.PatentDoing : 1;
        double doing = banned ? 0 : def.Doing * act * wageF * resist * room * dim * patent;

        // Catching up: the gap to deeper places in contact, by route, up to what the supports allow.
        double maxGap = def.MaxGap;
        double absorb = (PDef.AbsorbBase + (1 - PDef.AbsorbBase) * act) * Math.Min(1, pop);
        double spread = r.Spread[p];
        double rate = banned ? 0 : def.CatchUp * absorb * spread * resist * (wageF == 1 ? 1 : Math.Sqrt(wageF));
        int myCulture = r.Culture[p];
        double land = 0, sea = 0, court = 0, culture = 0, war = 0, bestRef = d;
        int landFrom = -1; double landBest = 0;
        if (def.Routes.Land > 0)
            for (int i = khNbrStart[p]; i < khNbrStart[p + 1]; i++)
            {
                double w = r.NbrW[i];
                if (w <= 0) continue;
                double rf = Math.Min(dep[khNbr[i]], cap);
                double g = Math.Min(maxGap, rf - d);
                if (g <= 0) continue;
                land += w * g;
                if (rf > bestRef) bestRef = rf;
                if (b != null && w * g > landBest) { landBest = w * g; landFrom = khNbr[i]; }
            }
        land *= def.Routes.Land;
        double seaRef = 0;
        if (def.Routes.Sea > 0 && khZones[p].Length > 0)
        {
            foreach (int z in khZones[p]) seaRef = Math.Max(seaRef, r.ZoneRef[z]);
            double rf = Math.Min(seaRef, cap);
            double g = Math.Min(maxGap, rf - d);
            if (g > 0) { sea = def.Routes.Sea * r.Ship[p] * g; if (rf > bestRef) bestRef = rf; }
        }
        if (def.Routes.Court > 0 && owner >= 0 && owner < r.RealmBest.Length)
        {
            double rf = Math.Min(r.RealmBest[owner], cap);
            double g = Math.Min(maxGap, rf - d);
            if (g > 0)
            {
                court = def.Routes.Court * (r.AnyPatent && r.RealmBestAt[owner] != p && RealmHasPatent(owner, k) ? PDef.PatentSpread : 1) * g;
                if (rf > bestRef) bestRef = rf;
            }
        }
        if (def.Routes.Culture > 0 && myCulture >= 0 && myCulture < r.CultureBest.Length)
        {
            double rf = Math.Min(r.CultureBest[myCulture], cap);
            double g = Math.Min(maxGap, rf - d);
            if (g > 0) { culture = def.Routes.Culture * g; if (rf > bestRef) bestRef = rf; }
        }
        if (def.Routes.War > 0 && owner >= 0 && owner < r.EnemyBest.Length && r.AtWar[owner])
        {
            double rf = Math.Min(r.EnemyBest[owner], cap);
            double g = Math.Min(maxGap, rf - d);
            if (g > 0) { war = def.Routes.War * g; if (rf > bestRef) bestRef = rf; }
        }
        double catchUp = rate * (land + sea + court + culture + war);
        // Learning cannot carry a place past the best place it learns from in one step.
        double dt = PDef.StepMonths / 12.0;
        double learned = Math.Min(dt * catchUp, Math.Max(0, bestRef - d)) / dt;
        double scale = catchUp > 0 ? learned / catchUp : 0;

        double above = Math.Max(0, d - def.Floor);
        double forgetF = def.PractitionerClass >= 0 && def.PractitionerClass == r.Burghers ? r.GuildForget[p] : 1;
        double idle = Math.Max(0, 1 - act / PDef.IdleBelow);
        double forget = def.Forget * idle * above * forgetF;
        double ban = banned ? PDef.BanLoss * above : 0;
        double occupied = r.Occupied[p] ? PDef.OccupationLoss * above : 0;
        loss = forget + ban + occupied;

        if (!parts.IsEmpty)
        {
            parts[(int)KnowRoute.Doing] = doing;
            parts[(int)KnowRoute.Land] = rate * land * scale;
            parts[(int)KnowRoute.Sea] = rate * sea * scale;
            parts[(int)KnowRoute.Court] = rate * court * scale;
            parts[(int)KnowRoute.Culture] = rate * culture * scale;
            parts[(int)KnowRoute.War] = rate * war * scale;
        }
        if (b != null)
        {
            b.Add($"Doing: {Breakdown.Num(act * 100, 0)}% of full activity", doing);
            foreach (var l in ab!.Lines) b.Note($"      {l.Label}: {Breakdown.Num(l.Value, 2)}");
            b.Note($"      Half as busy as can be at activity {Breakdown.Num(def.ActivityHalf, 1)}; diminishing returns at depth {Breakdown.Num(d, 2)}: ×{Breakdown.Num(dim, 2)}");
            if (capBy >= 0)
                b.Note(room < 1 ? $"      Held back by {Data.Practices[capBy].Name} (to be had here: {Breakdown.Num(EnsureUse(capBy)[p], 2)}): room ×{Breakdown.Num(room, 2)}"
                                : $"      Leans on {Data.Practices[capBy].Name}: can reach {Breakdown.Num(cap, 2)}");
            if (wageF != 1) b.Note($"      Labour {(wage > 1 ? "scarce" : "cheap")} (wages ×{Breakdown.Num(wage, 2)}): ×{Breakdown.Num(wageF, 2)}");
            if (resist < 1) b.Note($"      Guilds resist (strength {Breakdown.Num(guild * 100, 0)}%): ×{Breakdown.Num(resist, 2)}");
            if (patent != 1) b.Note($"      Patent here: ×{Breakdown.Num(patent, 2)}");
            if (banned) b.Note("      Forbidden by the crown: nobody may practise it openly");
            if (rate * land > 0.0005) b.Add($"Learned from neighbours{(landFrom >= 0 ? $" (most from {ProvinceName(landFrom)}, depth {Breakdown.Num(dep[landFrom], 2)})" : "")}", rate * land);
            if (rate * sea > 0.0005) b.Add($"Learned from ports overseas (best within reach: {Breakdown.Num(seaRef, 2)})", rate * sea);
            if (rate * court > 0.0005) b.Add($"Learned through the realm (best: {ProvinceName(Math.Max(0, r.RealmBestAt[owner]))}, {Breakdown.Num(r.RealmBest[owner], 2)})", rate * court);
            if (rate * culture > 0.0005) b.Add($"Learned from people of the same tongue (best: {Breakdown.Num(r.CultureBest[myCulture], 2)})", rate * culture);
            if (rate * war > 0.0005) b.Add($"Learned from the enemy (best: {Breakdown.Num(r.EnemyBest[owner], 2)})", rate * war);
            if (catchUp > 0.0005)
                b.Note($"      Catching up ×{Breakdown.Num(rate, 3)}: absorbed by practitioners ×{Breakdown.Num(absorb, 2)}" +
                       (spread != 1 ? $", readers, schools and presses ×{Breakdown.Num(spread, 2)}" : ""));
            if (scale < 0.999 && catchUp > 0.0005)
                b.Add($"No further than the best place it learns from ({Breakdown.Num(bestRef, 2)})", learned - catchUp);
            if (forget > 0.0005) b.Add($"Forgotten where idle ({Breakdown.Num(idle * 100, 0)}% idle)", -forget);
            if (ban > 0) b.Add("Practitioners leave or stop (forbidden)", -ban);
            if (occupied > 0) b.Add("Occupied: workshops sacked, masters fled", -occupied);
        }
        return doing + learned - loss;
    }

    /// <summary>Breakdown of the yearly change in depth of a practice in a province (for tooltips).</summary>
    public double DepthChange(int k, int p, Breakdown? b = null)
    {
        EnsureKnowHow();
        var r = uiRefs!;
        FillMeasures(r);
        FillRefs(r, k);
        return DepthRate(k, p, r, Span<double>.Empty, b, out _, out _);
    }

    /// <summary>Raw activity of a practice in a province now, with its breakdown.</summary>
    public double PracticeActivity(int k, int p, Breakdown? b = null)
    {
        EnsureKnowHow();
        var r = uiRefs!;
        FillMeasures(r);
        return Activity(k, p, r, b);
    }

    /// <summary>Share of full activity (0..1) of a practice in a province now.</summary>
    public double PracticeActShare(int k, int p) => ActShare(PracticeActivity(k, p), Data.Practices[k].ActivityHalf);

    /// <summary>How far the practices it leans on let a practice grow here: the cap and the practice that sets it (-1 if none).</summary>
    public (double Cap, int By) SupportCap(int k, int p)
    {
        double cap = double.PositiveInfinity; int by = -1;
        foreach (var (s, lead) in Data.Practices[k].Supports)
        {
            double c = UseDepth(s, p) + lead;
            if (c < cap) { cap = c; by = s; }
        }
        return (cap, by);
    }

    // ------------------------------------------------------------------ daily, monthly, yearly

    void DailyTechnique()
    {
        if (Data.Practices.Count == 0 || !D.KnowHowEnabled) return;
        if (!KH.Started) InitTechniques();
        EnsureKnowHow();
        if (State.NextArmyId != khLastArmyId) Run("technique_armies", RegisterArmies);
        var date = Date;
        if (!date.IsFirstOfMonth) return;
        int month = date.Month - 1;
        if (month == 0) { PruneArmyHomes(); Run("technique_yearly", YearlyTechnique); }
        if (month % 3 == 0) Run("technique_losses", MonthlyLosses);
        // Every practice is stepped on the same day, every step_months months (so job outputs change only then).
        int step = PDef.StepMonths;
        if (month % step == 0)
        {
            double dt = step / 12.0;
            Run("technique_step", () =>
            {
                for (int k = 0; k < Data.Practices.Count; k++) StepPractice(k, dt, masters: month == 0);
            });
            TechniqueVersion++;
        }
        ExpireTechniquePolicies();
    }

    void RegisterArmies()
    {
        foreach (var a in State.Armies)
        {
            if (a.Removed || khArmyHome.ContainsKey(a.Id)) continue;
            khArmyHome[a.Id] = a.Location;
            int i = KH.Armies.Count;
            while (i > 0 && KH.Armies[i - 1].Army > a.Id) i--;
            KH.Armies.Insert(i, new ArmyHome { Army = a.Id, Province = a.Location });
        }
        khLastArmyId = State.NextArmyId;
    }

    /// <summary>Forgets armies that are gone (yearly, on a fixed date, so a loaded game prunes on the same day).</summary>
    void PruneArmyHomes()
    {
        var alive = new HashSet<int>();
        foreach (var a in State.Armies) if (!a.Removed) alive.Add(a.Id);
        if (KH.Armies.RemoveAll(h => !alive.Contains(h.Army)) == 0) return;
        khArmyHome.Clear();
        foreach (var h in KH.Armies) khArmyHome[h.Army] = h.Province;
    }

    /// <summary>Province where an army was raised, or its owner's capital if unknown.</summary>
    public int ArmyHomeOf(Army a)
    {
        EnsureKnowHow();
        return khArmyHome.TryGetValue(a.Id, out int h) ? h : a.Owner >= 0 ? State.Countries[a.Owner].Capital : -1;
    }

    /// <summary>
    /// One step of a practice everywhere. This is <see cref="DepthRate"/> unrolled over all provinces for speed (activity
    /// summed term by term over the map, constants hoisted); TechniqueTests checks that the two agree, so the tooltip is
    /// what happens. Catching up is limited so that no place learns past the best place it learns from in one step.
    /// </summary>
    /// <summary>Depths a step of practice <paramref name="k"/> would give now, without applying it (tests).</summary>
    internal float[] PreviewStep(int k)
    {
        EnsureKnowHow();
        stepRefs!.Day = int.MinValue; // measure today
        StepPractice(k, PDef.StepMonths / 12.0, masters: false, apply: false);
        var next = new float[Map.Count];
        foreach (int p in khLand) next[p] = Round(khNext[p]);
        stepRefs.Day = int.MinValue;
        return next;
    }

    void StepPractice(int k, double dt, bool masters, bool apply = true)
    {
        var r = stepRefs!;
        FillMeasures(r);
        FillRefs(r, k);
        var def = Data.Practices[k];
        var dep = KH.Practices[k].Depth;
        int n = Map.Count;
        if (khAct.Length != n) { khAct = new double[n]; khRoute = new byte[n]; khRaw = new double[n]; }
        ActivityAll(k, r, khRaw);
        var gain = KnowHowStats.Gain[k];
        var sup = def.Supports;
        var supDep = new float[sup.Length][];
        for (int i = 0; i < sup.Length; i++) supDep[i] = EnsureUse(sup[i].Practice);
        double half = def.ActivityHalf, doingK = def.Doing, dimK = def.Diminish, floor = def.Floor, forgetK = def.Forget;
        double maxGap = def.MaxGap, ls = def.LabourSaving, gr = def.GuildResistance, catchK = def.CatchUp;
        double wLand = def.Routes.Land, wSea = def.Routes.Sea, wCourt = def.Routes.Court, wCulture = def.Routes.Culture, wWar = def.Routes.War;
        double absorbBase = PDef.AbsorbBase, invIdle = 1 / PDef.IdleBelow, banLoss = PDef.BanLoss, occLoss = PDef.OccupationLoss;
        bool burgherPractice = def.PractitionerClass >= 0 && def.PractitionerClass == r.Burghers;
        bool[]? banned = null;
        if (r.AnyBan)
        {
            banned = new bool[State.Countries.Count];
            for (int c = 0; c < banned.Length; c++) banned[c] = IsBanned(c, k);
        }
        double sDoing = 0, sLand = 0, sSea = 0, sCourt = 0, sCulture = 0, sWar = 0, sForgot = 0, sSacked = 0, sBanned = 0;
        foreach (int p in khLand)
        {
            double d = dep[p];
            double pop = r.Pop[p];
            if (pop < 0.001) { khNext[p] = d; khAct[p] = 0; khRoute[p] = 0; continue; }
            int owner = r.Owner[p];
            double raw = khRaw[p];
            double act = raw / (raw + half);
            khAct[p] = act;
            double wageF = ls > 0 ? Math.Pow(r.Wage[p], ls) : 1;
            double resist = gr > 0 ? Math.Max(0, 1 - gr * r.Guild[p]) : 1;
            bool isBanned = banned != null && owner >= 0 && banned[owner];
            double cap = double.PositiveInfinity;
            for (int i = 0; i < sup.Length; i++)
            {
                double c = supDep[i][p] + sup[i].Lead;
                if (c < cap) cap = c;
            }
            double room = Math.Clamp(cap - d, 0, 1);
            double patent = r.AnyPatent && PatentAt(p, k) != null ? PDef.PatentDoing : 1;
            double doing = isBanned ? 0 : doingK * act * wageF * resist * room / (1 + d / dimK) * patent;
            double rate = isBanned ? 0 : catchK * (absorbBase + (1 - absorbBase) * act) * Math.Min(1, pop) * r.Spread[p] * resist * (wageF == 1 ? 1 : Math.Sqrt(wageF));
            double land = 0, sea = 0, court = 0, culture = 0, war = 0, bestRef = d;
            if (wLand > 0)
            {
                for (int i = khNbrStart[p], end = khNbrStart[p + 1]; i < end; i++)
                {
                    double w = r.NbrW[i];
                    if (w <= 0) continue;
                    double rf = Math.Min(dep[khNbr[i]], cap);
                    double g = Math.Min(maxGap, rf - d);
                    if (g <= 0) continue;
                    land += w * g;
                    if (rf > bestRef) bestRef = rf;
                }
                land *= wLand;
            }
            var zones = khZones[p];
            if (wSea > 0 && zones.Length > 0)
            {
                double seaRef = 0;
                foreach (int z in zones) seaRef = Math.Max(seaRef, r.ZoneRef[z]);
                double rf = Math.Min(seaRef, cap);
                double g = Math.Min(maxGap, rf - d);
                if (g > 0) { sea = wSea * r.Ship[p] * g; if (rf > bestRef) bestRef = rf; }
            }
            if (owner >= 0)
            {
                if (wCourt > 0)
                {
                    double rf = Math.Min(r.RealmBest[owner], cap);
                    double g = Math.Min(maxGap, rf - d);
                    if (g > 0)
                    {
                        court = wCourt * (r.AnyPatent && r.RealmBestAt[owner] != p && RealmHasPatent(owner, k) ? PDef.PatentSpread : 1) * g;
                        if (rf > bestRef) bestRef = rf;
                    }
                }
                if (wWar > 0 && r.AtWar[owner])
                {
                    double rf = Math.Min(r.EnemyBest[owner], cap);
                    double g = Math.Min(maxGap, rf - d);
                    if (g > 0) { war = wWar * g; if (rf > bestRef) bestRef = rf; }
                }
            }
            int cu = r.Culture[p];
            if (wCulture > 0 && cu >= 0)
            {
                double rf = Math.Min(r.CultureBest[cu], cap);
                double g = Math.Min(maxGap, rf - d);
                if (g > 0) { culture = wCulture * g; if (rf > bestRef) bestRef = rf; }
            }
            double above = Math.Max(0, d - floor);
            double forget = forgetK * Math.Max(0, 1 - act * invIdle) * above * (burgherPractice ? r.GuildForget[p] : 1);
            double ban = isBanned ? banLoss * above : 0;
            double occupied = r.Occupied[p] ? occLoss * above : 0;
            double loss = forget + ban + occupied;
            double catchUp = rate * (land + sea + court + culture + war);
            // Learning cannot carry a place past the best place it learns from.
            double learned = Math.Min(dt * catchUp, Math.Max(0, bestRef - d)) / dt;
            khNext[p] = Math.Max(0, d + (doing + learned - loss) * dt);
            // Main route of the gain (for the advances' notes) and statistics.
            double bestPart = doing; int route = 0;
            if (rate * land > bestPart) { bestPart = rate * land; route = 1; }
            if (rate * sea > bestPart) { bestPart = rate * sea; route = 2; }
            if (rate * court > bestPart) { bestPart = rate * court; route = 3; }
            if (rate * culture > bestPart) { bestPart = rate * culture; route = 4; }
            if (rate * war > bestPart) { route = 5; }
            khRoute[p] = (byte)route;
            double scale = learned >= catchUp ? 1 : catchUp > 0 ? learned / catchUp : 0;
            double wpop = dt * pop;
            sDoing += doing * wpop;
            sLand += rate * land * scale * wpop; sSea += rate * sea * scale * wpop; sCourt += rate * court * scale * wpop;
            sCulture += rate * culture * scale * wpop; sWar += rate * war * scale * wpop;
            if (isBanned) sBanned += loss * wpop;
            else if (occupied > 0) sSacked += loss * wpop;
            else sForgot += loss * wpop;
        }
        if (!apply) return;
        gain[0] += sDoing; gain[1] += sLand; gain[2] += sSea; gain[3] += sCourt; gain[4] += sCulture; gain[5] += sWar;
        KnowHowStats.Forgot[k] += sForgot; KnowHowStats.Sacked[k] += sSacked; KnowHowStats.Banned[k] += sBanned;
        var thresholds = khThresholds[k];
        foreach (int p in khLand)
        {
            float old = dep[p], now = Round(khNext[p]);
            dep[p] = now;
            foreach (var t in thresholds)
                if ((old >= t) != (now >= t)) { khCrossed[p] = true; break; }
        }
        DepthChanged(k);
        foreach (int p in khLand)
            if (khCrossed[p]) { khCrossed[p] = false; CheckAdvances(k, p, (KnowRoute)khRoute[p]); }
        if (masters) MoveMasters(k, r, khAct);
    }

    double[] khRaw = Array.Empty<double>();

    /// <summary><see cref="Activity"/> for every land province at once, term by term (same sums in the same order).</summary>
    void ActivityAll(int k, KnowRefs r, double[] raw)
    {
        var def = Data.Practices[k];
        foreach (int p in khLand) raw[p] = 0;
        var terms = def.Activity;
        int nc = r.Classes, nl = r.Labels;
        for (int t = 0; t < terms.Count; t++)
        {
            var term = terms[t];
            double w = term.Weight;
            bool coastalOnly = term.Coastal;
            switch (term.KindId)
            {
                case 0: // class
                    if (term.ClassIndex < 0) break;
                    foreach (int p in khLand)
                    {
                        if (coastalOnly && !Map.Provinces[p].Coastal) continue;
                        double v = r.ClassK[p * nc + term.ClassIndex];
                        if (v > 0) raw[p] += v * w;
                    }
                    break;
                case 1: // jobs
                {
                    var ids = khTermLabels[k][t];
                    var goods = term.GoodsIndex;
                    foreach (int p in khLand)
                    {
                        if (coastalOnly && !Map.Provinces[p].Coastal) continue;
                        double v = 0;
                        foreach (int l in ids) v += r.LabelW[p * nl + l];
                        if (goods.Length > 0 && Array.IndexOf(goods, Map.Provinces[p].GoodsIndex) >= 0) v += r.GoodsW[p];
                        if (term.Food) v += r.FoodW[p];
                        if (v > 0) raw[p] += v * w;
                    }
                    break;
                }
                case 2: // buildings
                    foreach (int p in khLand)
                    {
                        if (coastalOnly && !Map.Provinces[p].Coastal) continue;
                        var ps = State.Provinces[p];
                        if (ps.Buildings.Count == 0 && ps.Constructing == null) continue;
                        double v = 0;
                        foreach (var id in ps.Buildings) if (term.Buildings.Count == 0 || term.Buildings.Contains(id)) v += 1;
                        if (ps.Constructing != null && (term.Buildings.Count == 0 || term.Buildings.Contains(ps.Constructing))) v += 0.5;
                        if (v > 0) raw[p] += v * w;
                    }
                    break;
                case 3: // war
                case 6: // income
                case 7: // debt
                    for (int c = 0; c < State.Countries.Count; c++)
                    {
                        int p = State.Countries[c].Capital;
                        if (p < 0 || p >= Map.Count || Map.Provinces[p].Sea || State.Provinces[p].Owner != c) continue;
                        if (coastalOnly && !Map.Provinces[p].Coastal) continue;
                        double v = term.KindId == 3 ? (r.AtWar[c] ? r.MenUnder[c] + 2 * r.Pressing[c] : 0) : term.KindId == 6 ? r.Income[c] : r.Debt[c];
                        if (v > 0) raw[p] += v * w;
                    }
                    break;
                case 4: // armies
                    foreach (int p in khLand)
                    {
                        if (coastalOnly && !Map.Provinces[p].Coastal) continue;
                        int owner = r.Owner[p];
                        double v = r.MenHome[p] * (owner >= 0 && r.AtWar[owner] ? 2 : 1);
                        if (v > 0) raw[p] += v * w;
                    }
                    break;
                case 5: // sieges
                    foreach (int p in khLand)
                    {
                        if (coastalOnly && !Map.Provinces[p].Coastal) continue;
                        if (State.Provinces[p].SiegeBy >= 0) raw[p] += w;
                    }
                    break;
                case 8: // epidemic
                    foreach (int p in khLand)
                    {
                        if (coastalOnly && !Map.Provinces[p].Coastal) continue;
                        double v = RecentEpidemicDead(p, r.Pop[p]);
                        if (v > 0) raw[p] += v * w;
                    }
                    break;
                case 9: // pop
                    foreach (int p in khLand)
                    {
                        if (coastalOnly && !Map.Provinces[p].Coastal) continue;
                        double v = r.Pop[p];
                        if (v > 0) raw[p] += v * w;
                    }
                    break;
            }
        }
    }

    static float Round(double v) => (float)(Math.Round(v * 10000) / 10000);

    /// <summary>Depths of practice <paramref name="k"/> changed everywhere, or (p >= 0) only in province p.</summary>
    void DepthChanged(int k, int p = -1)
    {
        khPracticeVersion[k]++;
        if (!khHasJobFx[k]) return;
        if (p >= 0) khJobFactorStamp[p] = -1;
        else khDepthStamp++;
    }

    /// <summary>
    /// Re-reads the advances that need practice <paramref name="k"/> in province <paramref name="p"/> and records any
    /// change: the first place in the world, a realm's first, and notes for statistics.
    /// </summary>
    void CheckAdvances(int k, int p, KnowRoute route)
    {
        foreach (int a in khAdvancesOf[k])
        {
            bool now = Recognised(a, p);
            if (now == khHas[a][p]) continue;
            khHas[a][p] = now;
            if (!now) { AdvanceObserver?.Invoke(new AdvanceNote(a, p, State.Day, false, false, route)); continue; }
            bool independent = !AdvanceNearby(a, p);
            KnowRoute main = route;
            AdvanceObserver?.Invoke(new AdvanceNote(a, p, State.Day, true, independent, main));
            var st = KH.Advances[a];
            var def = Data.Advances[a];
            int owner = State.Provinces[p].Owner;
            if (st.FirstDay < 0)
            {
                st.FirstDay = State.Day;
                st.FirstProvince = p;
                if (KH.Started && State.Day > Date.Parse(Data.Scenario.StartDate).Days)
                    Post(MessageKind.Major, $"{def.Name}: first practised in {ProvinceName(p)}" + (owner >= 0 ? $" ({CountryName(owner)})" : "") +
                                            $". {def.Description}", owner >= 0 ? new[] { owner } : Array.Empty<int>());
            }
            if (owner >= 0) RealmReached(a, owner, p, main);
        }
    }

    void RealmReached(int a, int c, int p, KnowRoute route)
    {
        var st = KH.Advances[a];
        int i = st.Realms.BinarySearch(c);
        if (i >= 0) return;
        st.Realms.Insert(~i, c);
        st.RealmDays.Insert(~i, State.Day);
        if (!KH.Started || State.Day <= Date.Parse(Data.Scenario.StartDate).Days) return;
        var def = Data.Advances[a];
        string how = route switch
        {
            KnowRoute.Doing => "worked out by its own craftsmen",
            KnowRoute.Land => "learned from the neighbours",
            KnowRoute.Sea => "learned from ports overseas",
            KnowRoute.Court => "spread through the realm",
            KnowRoute.Culture => "learned from people of the same tongue",
            KnowRoute.War => "learned from the enemy",
            KnowRoute.Masters => "brought by travelling masters",
            KnowRoute.Hired => "brought by masters the crown hired",
            KnowRoute.Refugees => "brought by masters fleeing their homes",
            KnowRoute.Conquest => "gained with new lands",
            _ => "",
        };
        if (IsPlayer(c)) Post(MessageKind.Good, $"{def.Name} is now practised in {CountryName(c)}, at {ProvinceName(p)} ({how}).", c);
    }

    /// <summary>The advance is already recognised in a land neighbour, a port on the same sea, or elsewhere in the realm.</summary>
    bool AdvanceNearby(int a, int p)
    {
        var has = khHas[a];
        foreach (int q in Map.Provinces[p].Neighbors)
        {
            if (!Map.Provinces[q].Sea) { if (has[q]) return true; continue; }
            foreach (int x in khZonePorts[q]) if (x != p && has[x]) return true;
        }
        int owner = State.Provinces[p].Owner;
        if (owner >= 0) foreach (int q in ProvincesOf(owner)) if (q != p && has[q]) return true;
        return false;
    }

    bool Recognised(int a, int p, double margin = 0)
    {
        var def = Data.Advances[a];
        var pd = Map.Provinces[p];
        if (pd.Sea) return false;
        if (def.Coastal && !pd.Coastal) return false;
        if (def.GoodsIndex.Length > 0 && Array.IndexOf(def.GoodsIndex, pd.GoodsIndex) < 0) return false;
        if (def.TerrainIndex.Length > 0 && Array.IndexOf(def.TerrainIndex, pd.TerrainIndex) < 0) return false;
        // A pure function of the depths (not of who lives there now), so the recognised set rebuilt after a load
        // matches the one kept up to date by the steps.
        foreach (var (k, depth) in def.Needs) if (KH.Practices[k].Depth[p] < (float)(depth - margin)) return false;
        return true;
    }

    void MonthlyLosses()
    {
        var last = KH.LastPop;
        foreach (int p in khLand)
        {
            double pop = TotalPop(p);
            double before = last[p];
            last[p] = (float)pop;
            if (before <= 0 || pop >= before * (1 - PDef.PopLossThreshold)) continue;
            double lost = 1 - pop / before;
            for (int k = 0; k < Data.Practices.Count; k++)
            {
                var def = Data.Practices[k];
                var dep = KH.Practices[k].Depth;
                double above = Math.Max(0, dep[p] - def.Floor);
                double cut = def.Fragility * lost * above;
                if (cut <= 0) continue;
                dep[p] = Round(dep[p] - cut);
                KnowHowStats.Died[k] += cut * pop;
                DepthChanged(k, p);
                CheckAdvances(k, p, KnowRoute.Doing);
            }
        }
    }

    void ExpireTechniquePolicies()
    {
        int day = State.Day;
        KH.Patents.RemoveAll(x => x.Until <= day);
        KH.Grievances.RemoveAll(x => x.Until <= day);
    }

    void YearlyTechnique()
    {
        RealmSweep();
        for (int c = 0; c < State.Countries.Count; c++)
            if (State.Countries[c].Alive && !IsPlayer(c)) Ai.ConsiderKnowHow(c);
    }

    /// <summary>
    /// Yearly: realms that have gained an advance by conquest, realms where it has become common practice (a message),
    /// and realms that have lost it altogether.
    /// </summary>
    void RealmSweep()
    {
        int nc = State.Countries.Count;
        var people = new double[Map.Count];
        var owner = new int[Map.Count];
        foreach (int p in khLand) { people[p] = TotalPop(p); owner[p] = State.Provinces[p].Owner; }
        var has = new bool[nc];
        var keeps = new bool[nc];
        var listed = new bool[nc];
        var at = new int[nc];
        var pop = new double[nc];
        var popHas = new double[nc];
        for (int a = 0; a < Data.Advances.Count; a++)
        {
            Array.Clear(has); Array.Clear(keeps); Array.Clear(pop); Array.Clear(popHas); Array.Clear(listed);
            var h = khHas[a];
            var def = Data.Advances[a];
            foreach (int c in KH.Advances[a].Realms) if (c < nc) listed[c] = true;
            foreach (int p in khApplies[a])
            {
                int o = owner[p];
                if (o < 0) continue;
                double n = people[p];
                pop[o] += n;
                if (h[p]) { if (!has[o]) at[o] = p; has[o] = true; keeps[o] = true; popHas[o] += n; }
                else if (listed[o] && !keeps[o] && Recognised(a, p, PDef.LoseMargin)) keeps[o] = true;
            }
            var st = KH.Advances[a];
            for (int c = 0; c < nc; c++)
            {
                if (!State.Countries[c].Alive) continue;
                int i = st.Realms.BinarySearch(c);
                if (has[c] && i < 0) { RealmReached(a, c, at[c], KnowRoute.Conquest); continue; }
                // A realm loses an advance only when no place in it is even close to the depths it needs.
                if (!keeps[c] && i >= 0)
                {
                    st.Realms.RemoveAt(i);
                    st.RealmDays.RemoveAt(i);
                    int j = st.Common.BinarySearch(c);
                    if (j >= 0) st.Common.RemoveAt(j);
                    if (IsPlayer(c)) Post(MessageKind.Bad, $"{def.Name} is no longer practised anywhere in {CountryName(c)}.", c);
                    continue;
                }
                if (pop[c] > 0 && popHas[c] / pop[c] >= PDef.CommonShare && st.Common.BinarySearch(c) is int ci && ci < 0)
                {
                    st.Common.Insert(~ci, c);
                    if (IsPlayer(c)) Post(MessageKind.Good, $"{def.Name} has become common practice in {CountryName(c)}.", c);
                }
            }
        }
    }

    // ------------------------------------------------------------------ masters on the move

    /// <summary>
    /// Masters and journeymen leave deep places for places that practise the craft less well but have work and pay
    /// well; more leave places that are besieged, occupied, struck by plague or forbid the practice (refugees).
    /// </summary>
    void MoveMasters(int k, KnowRefs r, double[] act)
    {
        var def = Data.Practices[k];
        int moves = Poisson(def.Masters);
        if (moves == 0) return;
        var dep = KH.Practices[k].Depth;
        double sum = 0, wsum = 0;
        foreach (int p in khLand) { sum += r.Pop[p] * dep[p]; wsum += r.Pop[p]; }
        double mean = wsum > 0 ? sum / wsum : 0;
        var origin = new double[khLand.Length];
        var push = new bool[khLand.Length];
        double total = 0;
        for (int i = 0; i < khLand.Length; i++)
        {
            int p = khLand[i];
            double above = dep[p] - mean;
            if (above <= 0 || r.Pop[p] < 0.01) continue;
            bool pushed = r.Pushed[p] || (r.AnyBan && IsBanned(r.Owner[p], k));
            push[i] = pushed;
            double w = (0.2 + act[p]) * above * above * (pushed ? PDef.RefugeePush : 1);
            origin[i] = w;
            total += w;
        }
        if (total <= 0) return;
        double km = D.CampaignKmPerPixel;
        double range = PDef.MasterRangeKm / km, range2 = range * range;
        var dest = new double[khLand.Length];
        var cand = new List<int>();
        for (int m = 0; m < moves; m++)
        {
            double x = Rng.NextDouble() * total;
            int oi = 0;
            for (; oi < khLand.Length - 1; oi++) { x -= origin[oi]; if (x < 0) break; }
            int o = khLand[oi];
            double dsum = 0;
            int oc = State.Provinces[o].Owner;
            int orel = oc >= 0 ? State.Countries[oc].Religion : -1;
            var po = Map.Provinces[o];
            // Candidates: the 3 x 3 grid cells around the origin (a cell is a master's reach), in id order.
            cand.Clear();
            int ocell = GridCell(o), ox = ocell % khGridW, oy = ocell / khGridW;
            for (int gy = Math.Max(0, oy - 1); gy <= Math.Min(khGridH - 1, oy + 1); gy++)
                for (int gx = Math.Max(0, ox - 1); gx <= Math.Min(khGridW - 1, ox + 1); gx++)
                    cand.AddRange(khGrid[gy * khGridW + gx]);
            cand.Sort();
            for (int j = 0; j < cand.Count; j++)
            {
                dest[j] = 0;
                int q = cand[j];
                if (q == o || r.Pop[q] < 0.05) continue;
                double gap = dep[o] - dep[q];
                if (gap <= 0.2) continue;
                var pq = Map.Provinces[q];
                double dx = pq.CenterX - po.CenterX, dy = pq.CenterY - po.CenterY;
                double d2 = dx * dx + dy * dy;
                if (d2 > range2) continue;
                double dist = Math.Sqrt(d2) * km;
                var qs = State.Provinces[q];
                double w = act[q] * r.Wage[q] * Math.Min(gap, def.MaxGap) * Math.Exp(-3 * dist / PDef.MasterRangeKm);
                if (r.AnyBan && qs.Owner >= 0 && IsBanned(qs.Owner, k)) w *= 0.05;
                if (r.AnyPatent && PatentAt(q, k) != null) w *= 3;
                if (orel >= 0 && qs.Owner >= 0 && State.Countries[qs.Owner].Religion != orel) w *= 0.5;
                dest[j] = w;
                dsum += w;
            }
            if (dsum <= 0) continue;
            double y = Rng.NextDouble() * dsum;
            int di = 0;
            for (; di < cand.Count - 1; di++) { y -= dest[di]; if (y < 0) break; }
            int target = cand[di];
            if (dest[di] <= 0) continue;
            double days = Map.CenterDistance(o, target) * km / PDef.MasterKmPerDay;
            var route = push[oi] ? KnowRoute.Refugees : KnowRoute.Masters;
            Schedule(State.Day + Math.Max(1, (int)Math.Ceiling(days)), EventKind.MastersArrive, target | ((int)route << 16), k + 64 * o);
        }
    }

    int LastEpidemicDay(int p)
    {
        int last = int.MinValue / 2;
        for (int d = 0; d < Data.Diseases.Count; d++)
            if (!Data.Diseases[d].Endemic) last = Math.Max(last, DiseaseStateOf(d).LastStart[p]);
        return last;
    }

    void OnMastersArrive(in ScheduledEvent e)
    {
        if (Data.Practices.Count == 0) return;
        EnsureKnowHow();
        int p = e.A & 0xFFFF, k = e.B % 64, from = e.B / 64;
        var route = (KnowRoute)(e.A >> 16);
        if (k >= Data.Practices.Count || p < 0 || p >= Map.Count || from < 0 || from >= Map.Count || Map.Provinces[p].Sea) return;
        var dep = KH.Practices[k].Depth;
        int owner = State.Provinces[p].Owner;
        if (route != KnowRoute.Hired && owner >= 0 && IsBanned(owner, k)) return;
        double gap = dep[from] - dep[p];
        if (gap <= 0) return;
        double share = route == KnowRoute.Hired ? PDef.HireShare : PDef.MasterShare;
        // Masters bring what their supports allow here: a gunfounder needs metal to work.
        var def = Data.Practices[k];
        double cap = double.PositiveInfinity;
        foreach (var (s, lead) in def.Supports) cap = Math.Min(cap, EnsureUse(s)[p] + lead + 0.5);
        double add = Math.Max(0, Math.Min(dep[p] + share * Math.Min(gap, def.MaxGap), Math.Max(dep[p], cap)) - dep[p]);
        if (add <= 0) return;
        dep[p] = Round(dep[p] + add);
        KnowHowStats.Gain[k][(int)(route == KnowRoute.Refugees ? KnowRoute.Masters : route == KnowRoute.Hired ? KnowRoute.Hired : KnowRoute.Masters)] += add * TotalPop(p);
        if (route == KnowRoute.Hired) KnowHowStats.HiredArrived++;
        else if (route == KnowRoute.Refugees) KnowHowStats.RefugeesArrived++;
        else KnowHowStats.MastersArrived++;
        DepthChanged(k, p);
        TechniqueVersion++;
        if (route == KnowRoute.Hired && IsPlayer(owner))
            Post(MessageKind.Good,
                $"Masters of {def.Name.ToLowerInvariant()} from {ProvinceName(from)} have settled in {ProvinceName(p)} (depth {dep[p]:F2}).", owner);
        CheckAdvances(k, p, route);
    }

    // ------------------------------------------------------------------ the start of 1337

    /// <summary>
    /// Lays down the depths of 1337: a level everywhere, more where the work that exercises a practice is done
    /// (cloth where the weavers are, ships where the ports are), bumps around a few regional centres of excellence,
    /// smoothed over neighbours and limited by the practices each leans on.
    /// </summary>
    public bool InitTechniques()
    {
        if (!D.KnowHowEnabled) return false;
        if (Data.Practices.Count == 0) { KH.Started = true; return false; }
        EnsureKnowHow();
        var r = stepRefs!;
        r.Day = int.MinValue;
        FillMeasures(r);
        int n = Map.Count, np = Data.Practices.Count;
        double km = D.CampaignKmPerPixel;
        var depth = new double[np][];
        for (int k = 0; k < np; k++)
        {
            var def = Data.Practices[k];
            var s = def.Start;
            var d = depth[k] = new double[n];
            var raw = new double[n];
            double maxRaw = 0;
            foreach (int p in khLand) { raw[p] = Activity(k, p, r); maxRaw = Math.Max(maxRaw, raw[p]); }
            foreach (int p in khLand)
            {
                double act = raw[p] / (raw[p] + def.ActivityHalf);
                d[p] = r.Pop[p] > 0 ? s.Level + s.Activity * act + s.Noise * (2 * Rng.NextDouble() - 1) : 0;
            }
            // Regional centres of excellence, picked by activity and towns (squared: the busiest places count most).
            int bi = Data.PopClasses.IndexOf("burghers");
            double maxB = 0;
            if (bi >= 0) foreach (int p in khLand) maxB = Math.Max(maxB, r.ClassK[p * r.Classes + bi]);
            var pick = new double[n];
            double total = 0;
            foreach (int p in khLand)
            {
                double w = (maxRaw > 0 ? raw[p] / maxRaw : 0) + (maxB > 0 ? 0.3 * r.ClassK[p * r.Classes + bi] / maxB : 0);
                pick[p] = w * w;
                total += pick[p];
            }
            for (int c = 0; c < s.Centres && total > 0; c++)
            {
                double x = Rng.NextDouble() * total;
                int centre = khLand[^1];
                foreach (int p in khLand) { x -= pick[p]; if (x < 0) { centre = p; break; } }
                foreach (int p in khLand)
                {
                    if (r.Pop[p] <= 0) continue;
                    double dist = Map.CenterDistance(centre, p) * km;
                    if (dist > 2.5 * s.RadiusKm) continue;
                    d[p] += s.Bump * Math.Exp(-(dist / s.RadiusKm) * (dist / s.RadiusKm));
                }
            }
            var tmp = new double[n];
            for (int it = 0; it < s.Smooth; it++)
            {
                foreach (int p in khLand)
                {
                    double sum = 0; int cnt = 0;
                    foreach (int q in Map.Provinces[p].Neighbors)
                        if (!Map.Provinces[q].Sea && r.Pop[q] > 0) { sum += d[q]; cnt++; }
                    tmp[p] = cnt > 0 && r.Pop[p] > 0 ? 0.5 * d[p] + 0.5 * sum / cnt : d[p];
                }
                foreach (int p in khLand) d[p] = tmp[p];
            }
            if (s.Mean > 0)
            {
                double sum = 0, w = 0;
                foreach (int p in khLand) { sum += r.Pop[p] * d[p]; w += r.Pop[p]; }
                double shift = w > 0 ? s.Mean - sum / w : 0;
                foreach (int p in khLand) if (r.Pop[p] > 0) d[p] += shift;
            }
            foreach (int p in khLand) d[p] = Math.Max(0, d[p]);
        }
        // What leans on what: a practice cannot start deeper than its supports allow.
        for (int pass = 0; pass < 3; pass++)
            for (int k = 0; k < np; k++)
                foreach (var (s, lead) in Data.Practices[k].Supports)
                    foreach (int p in khLand) depth[k][p] = Math.Min(depth[k][p], depth[s][p] + lead);
        for (int k = 0; k < np; k++)
        {
            var dep = KH.Practices[k].Depth;
            foreach (int p in khLand) dep[p] = Round(depth[k][p]);
            DepthChanged(k);
        }
        foreach (int p in khLand) KH.LastPop[p] = (float)r.Pop[p];
        KH.Started = true;
        for (int a = 0; a < Data.Advances.Count; a++)
            foreach (int p in khLand)
            {
                bool now = Recognised(a, p);
                khHas[a][p] = now;
                if (!now) continue;
                var st = KH.Advances[a];
                if (st.FirstDay < 0) { st.FirstDay = State.Day; st.FirstProvince = p; }
                int owner = State.Provinces[p].Owner;
                if (owner >= 0 && st.Realms.BinarySearch(owner) is int i && i < 0) { st.Realms.Insert(~i, owner); st.RealmDays.Insert(~i, State.Day); }
            }
        r.Day = int.MinValue;
        TechniqueVersion++;
        return true;
    }

    // ------------------------------------------------------------------ effects through the modifier system

    /// <summary>Value of one effect of a practice in a province, from the depth there (make or use).</summary>
    double EffectValue(int k, PracticeEffect e, int p)
    {
        double d = e.Depth == "use" ? EnsureUse(k)[p] : KH.Practices[k].Depth[p];
        return Math.Clamp(e.PerDepth * (d - e.BaseDepth), e.Min, e.Max);
    }

    /// <summary>Province-scope effects of the practices here (hook in <see cref="ProvinceMod"/>).</summary>
    void TechniqueProvinceSources(int p, ref ModSum sum)
    {
        if (!KhOn || Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) return;
        if (!khProvinceFx.TryGetValue(sum.Key, out var fx)) return;
        foreach (var (k, e) in fx)
        {
            double v = EffectValue(k, e, p);
            if (v == 0) continue;
            sum.AddValue(sum.Explaining ? $"{Data.Practices[k].Name} here (depth {(e.Depth == "use" ? EnsureUse(k)[p] : KH.Practices[k].Depth[p]):F2})" : Data.Practices[k].Name, v);
        }
    }

    /// <summary>Realm and court effects of the practices (hook in <see cref="CountryModSources"/>).</summary>
    void TechniqueCountrySources(int c, ref ModSum sum)
    {
        if (!KhOn) return;
        if (!khRealmFx.TryGetValue(sum.Key, out var fx)) return;
        int cap = State.Countries[c].Capital;
        foreach (var (k, e) in fx)
        {
            double d;
            string where;
            if (e.Scope == "court")
            {
                if (cap < 0) continue;
                d = e.Depth == "use" ? EnsureUse(k)[cap] : KH.Practices[k].Depth[cap];
                where = "at court";
            }
            else
            {
                d = RealmDepth(c, k, e.Depth == "use");
                where = "in the realm";
            }
            double v = Math.Clamp(e.PerDepth * (d - e.BaseDepth), e.Min, e.Max);
            if (v == 0) continue;
            sum.AddValue(sum.Explaining ? $"{Data.Practices[k].Name} {where} (depth {d:F2})" : Data.Practices[k].Name, v);
        }
    }

    /// <summary>An army's modifier from the practices of whoever equips it (paymaster) or where its men were raised.</summary>
    public double ArmyTechniqueMod(Army a, string key, Breakdown? b = null)
    {
        if (!KhOn || !khArmyFx.TryGetValue(key, out var fx)) return 0;
        double total = 0;
        foreach (var (k, e) in fx)
        {
            double d;
            string where;
            if (e.Army == "raised")
            {
                int home = ArmyHomeOf(a);
                if (home < 0) continue;
                d = KH.Practices[k].Depth[home];
                where = $"men raised in {ProvinceName(home)}";
            }
            else
            {
                d = PaymasterDepth(a.Owner, k);
                where = IsBuying(a.Owner, k) ? "made or bought by the crown" : "made in the realm";
            }
            double v = Math.Clamp(e.PerDepth * (d - e.BaseDepth), e.Min, e.Max);
            if (v == 0) continue;
            total += v;
            b?.Pct($"{Data.Practices[k].Name}, {where} (depth {d:F2})", v);
        }
        return total;
    }

    /// <summary>Men-weighted mean of the armies' technique modifier on one side of a battle (hook in BattleRound).</summary>
    double SideTechniqueMod(List<Army> side, string key)
    {
        double men = 0, v = 0;
        foreach (var a in side) { men += a.Men; v += a.Men * ArmyTechniqueMod(a, key); }
        return men > 0 ? v / men : 0;
    }

    /// <summary>Siege ability the besiegers' guns add (hook in ProcessSieges).</summary>
    double SiegeTechniqueMod(int p, int besieger)
    {
        if (!KhOn) return 0;
        double men = 0, v = 0;
        foreach (var a in ArmiesAt(p))
            if (a.Owner == besieger && !a.Retreating && !a.Removed) { men += a.Men; v += a.Men * ArmyTechniqueMod(a, ModKeys.SiegeAbility); }
        return men > 0 ? v / men : 0;
    }

    /// <summary>A building that needs an advance first. The AI weighs these in <see cref="Ai.ConsiderKnowHow"/>, not in its
    /// general building loop (hook in Ai.Build).</summary>
    public bool IsKnowHowBuilding(BuildingDef b)
    {
        khGated ??= Data.Buildings.All.Select(bd => Data.Advances.All.Any(a => a.Unlocks.Contains(bd.Id))).ToArray();
        return (uint)b.Index < (uint)khGated.Length && khGated[b.Index];
    }

    bool[]? khGated; // by building index: some advance unlocks it (from the data alone, so it holds with know-how off)

    /// <summary>Multiplier on the output of one job slot from practices (hook in SlotValue).</summary>
    double TechniqueJobFactor(int p, in JobSlot slot)
    {
        if (!KhOn || khJobFx.Length == 0) return 1;
        var cached = khJobFactors[p];
        if (cached == null || khJobFactorStamp[p] != khDepthStamp)
        {
            cached = BuildJobFactors(p);
            khJobFactors[p] = cached;
            khJobHint[p] = 0;
            khJobFactorStamp[p] = khDepthStamp;
        }
        // Callers walk the slots in order, so start where the last lookup in this province left off.
        int n = cached.Length, h = khJobHint[p];
        for (int i = 0; i < n; i++)
        {
            int at = h + i < n ? h + i : h + i - n;
            var (src, cls, f) = cached[at];
            if ((ReferenceEquals(src, slot.Source) || src == slot.Source) && cls == slot.Class)
            {
                khJobHint[p] = at + 1 < n ? at + 1 : 0;
                return f;
            }
        }
        // A slot not seen when the cache was built (a building being considered): work it out directly.
        return 1 + JobEffectSum(p, slot.Source, slot.Class, slot.Origin, null);
    }

    (string, int, double)[] BuildJobFactors(int p)
    {
        var j = Jobs(p);
        var list = new (string, int, double)[j.Slots.Length];
        for (int s = 0; s < j.Slots.Length; s++)
        {
            var slot = j.Slots[s];
            list[s] = (slot.Source, slot.Class, 1 + JobEffectSum(p, slot.Source, slot.Class, slot.Origin, null));
        }
        return list;
    }

    double JobEffectSum(int p, string source, int cls, JobOrigin origin, Breakdown? b)
    {
        // Not on who lives there now: the per-province factors are cached until the depths change.
        if (Map.Provinces[p].Sea) return 0;
        var goods = GoodsOf(p);
        bool goodsJob = goods != null && origin == JobOrigin.Land && source == goods.Name;
        var seen = khJobFx.Length <= 64 ? null : new bool[khJobFx.Length];
        ulong mask = 0;
        double sum = 0;
        for (int pass = 0; pass < 3; pass++)
        {
            int[]? list = pass switch
            {
                0 => khJobFxByLabel.TryGetValue(source, out var byLabel) ? byLabel : null,
                1 => goodsJob ? khJobFxByGoods[goods!.Index] : null,
                _ => cls >= 0 && cls < khJobFxByClass.Length ? khJobFxByClass[cls] : null,
            };
            if (list == null) continue;
            foreach (int i in list)
            {
                if (seen != null) { if (seen[i]) continue; seen[i] = true; }
                else { if ((mask & (1UL << i)) != 0) continue; mask |= 1UL << i; }
                var (k, e) = khJobFx[i];
                double v = EffectValue(k, e, p);
                if (v == 0) continue;
                sum += v;
                b?.Pct($"{Data.Practices[k].Name} (depth {KH.Practices[k].Depth[p]:F2})", v);
            }
        }
        return Math.Max(-0.9, sum);
    }

    /// <summary>Lines in the output tooltip naming what the practices add to each job (hook in Output).</summary>
    void TechniqueOutputNotes(int p, ProvinceJobs j, Breakdown b)
    {
        if (!KhOn || khJobFx.Length == 0) return;
        for (int s = 0; s < j.Slots.Length; s++)
        {
            if (j.Filled[s] <= 0) continue;
            var slot = j.Slots[s];
            var sb = new Breakdown();
            double v = JobEffectSum(p, slot.Source, slot.Class, slot.Origin, sb);
            if (v == 0) continue;
            b.Note($"{slot.Source} ×{Breakdown.Num(1 + v, 2)} from know-how: " +
                   string.Join(", ", sb.Lines.Select(l => $"{l.Label} {Breakdown.SignedPct(l.Value)}")));
        }
    }

    /// <summary>Share of infected ships a port quarantine stops for this country (hook in Disease.cs).</summary>
    public double QuarantineStops(int country)
    {
        double v = Data.DiseaseDefines.QuarantineEffect;
        if (country >= 0 && country < State.Countries.Count) v += CountryMod(country, ModKeys.Quarantine);
        return Math.Clamp(v, 0, 0.98);
    }

    /// <summary>Why a building cannot be built here for want of an advance, or null (hook in CannotBuild).</summary>
    string? TechniqueBuildingBlock(int p, BuildingDef b)
    {
        if (Data.Advances.Count == 0 || !IsKnowHowBuilding(b)) return null;
        if (!KhOn) return "Needs know-how (know_how_enabled is off)";
        if ((uint)b.Index >= (uint)khUnlockable.Length || !khUnlockable[b.Index] || !khUnlockedBy.TryGetValue(b.Id, out var by)) return null;
        foreach (int a in by) if (khHas[a][p]) return null;
        return $"Requires {Data.Advances[by[0]].Name} to be practised here";
    }

    /// <summary>Monthly gold the crown spends buying arms abroad (hook in CountryExpenses).</summary>
    public double TechniqueExpenses(int c, Breakdown? b = null)
    {
        var pol = RealmPolicy(c);
        if (pol == null || pol.Buying.Count == 0 || !KhOn) return 0;
        int regs = 0;
        foreach (var a in State.Armies) if (a.Owner == c) regs += a.Regiments;
        double total = 0;
        foreach (var id in pol.Buying)
        {
            int k = Data.Practices.IndexOf(id);
            if (k < 0 || Data.Practices[k].Buy is not { } buy) continue;
            double gap = BuyGap(c, k);
            double cost = regs * buy.CostPerRegiment * gap;
            if (cost <= 0) continue;
            total += cost;
            b?.Add($"{(buy.Label.Length > 0 ? buy.Label : Data.Practices[k].Name)} bought abroad", cost);
        }
        return total;
    }

    /// <summary>How much deeper what the crown can buy is than what it can make (0 if it makes the best it can get).</summary>
    public double BuyGap(int c, int k)
    {
        if (InFinancialStraits(c)) return 0;
        return Math.Max(0, RealmBest(c, k, use: true).Depth - RealmBest(c, k).Depth);
    }

    /// <summary>Active grievances of one country (rebuilt when the list changes or a day passes).</summary>
    List<ClassGrievance>? GrievancesOf(int c)
    {
        if (KH.Grievances.Count == 0) return null;
        if (khGrievanceCount != KH.Grievances.Count || khGrievanceDay != State.Day || khGrievances.Length != State.Countries.Count)
        {
            khGrievances = new List<ClassGrievance>?[State.Countries.Count];
            foreach (var x in KH.Grievances)
                if (x.Country >= 0 && x.Country < khGrievances.Length && x.Until > State.Day)
                    (khGrievances[x.Country] ??= new()).Add(x);
            khGrievanceCount = KH.Grievances.Count;
            khGrievanceDay = State.Day;
        }
        return khGrievances[c];
    }

    /// <summary>Satisfaction from the crown's know-how policies and acts (hook in SatisfactionTarget).</summary>
    double TechniqueSatisfaction(int p, PopGroup g, Breakdown? b)
    {
        int c = State.Provinces[p].Owner;
        if (c < 0 || !KhOn) return 0;
        double t = 0;
        if (GrievancesOf(c) is { } griefs)
            foreach (var x in griefs)
            {
                if (x.Class != g.Class || (x.Province >= 0 && x.Province != p)) continue;
                t += x.Value;
                b?.Pct(x.Reason, x.Value);
            }
        if (KH.Realms.Count == 0) return t;
        var pol = RealmPolicy(c);
        if (pol == null) return t;
        int burghers = Data.PopClasses.IndexOf("burghers");
        if (pol.Guild != 0 && g.Class == burghers)
        {
            double v = (pol.Guild > 0 ? PDef.BackGuildSatisfaction : PDef.BreakGuildSatisfaction) * GuildStrength(p);
            t += v;
            b?.Pct(pol.Guild > 0 ? "The crown backs the guilds" : "The crown breaks the guilds", v);
        }
        foreach (var id in pol.Bans)
        {
            int k = Data.Practices.IndexOf(id);
            if (k < 0) continue;
            var def = Data.Practices[k];
            if (g.Class == def.PractitionerClass)
            {
                double v = PDef.BanAngers * Math.Min(1, Math.Max(0, KH.Practices[k].Depth[p] - def.Floor));
                t += v;
                if (v != 0) b?.Pct($"{def.Name} forbidden", v);
            }
            else if (g.Class == def.BanPleasesClass)
            {
                t += PDef.BanPleases;
                b?.Pct($"{def.Name} forbidden (pleased)", PDef.BanPleases);
            }
        }
        return t;
    }
}
