using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Where travellers on the roads carry sickness: the land twin of sailed links (DiseaseSailing.cs; disease_defines
/// <c>trodden_links</c>). Neighbour-to-neighbour spread by local contact is unchanged (Disease.cs Spread). This adds
/// what crosses country with almost nobody in it: loads carried overland between markets, along the road they take.
///
/// A market link joins two neighbouring markets, and what is carried between them goes from the one town to the other
/// by the cheapest way over land and rivers (the same edge costs and the same nearest-town tree the markets use to
/// divide the land: <see cref="TownDistances"/>). So the route of a link is the chain from the one town up to the
/// border crossing and down to the other town, and every province on it is trodden by the loads. A province's
/// <see cref="TroddenLinks"/> are the other provinces on the routes that pass through it, weighted by the loads those
/// routes carried last month; the days between them are the days on the road. A party leaving an infected province
/// reaches one of them if the sickness lasts that long aboard (the same survival law as ships).
/// Armies marching infect through the army route, which is unchanged. Herding peoples' seasonal moves are not built
/// (hordes_households.md: "seasons move no pops"), so nothing here reads them: <see cref="ExtraRoutes"/> is where they
/// and the known world's couriers and envoys would add theirs.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>One stretch of road from a province: where it leads, the days on the road, and the loads a month.</summary>
    public readonly record struct Trodden(int Province, double Days, double Weight);

    /// <summary>The seam for later systems: given a province, the roads to add (couriers, envoys, herds on the move).</summary>
    public Func<int, IEnumerable<Trodden>>? ExtraRoutes;

    sealed class RoadMonth
    {
        public long Stamp = long.MinValue;
        /// <summary>The market network the roads were laid on: it is rebuilt mid-month when a harbour is finished, and the roads must follow.</summary>
        public MarketNet? Net;
        public readonly List<(int[] Provinces, double[] Days, double Loads)> Routes = new();
        public readonly Dictionary<int, List<(int Route, int Pos)>> At = new();
        public readonly Dictionary<int, double> LoadsThrough = new();
        /// <summary>The loads through a province that carry a carrier's sickness (named kinds of load, DiseaseCarrier.cs).</summary>
        public readonly Dictionary<int, double> CarriedThrough = new();
        public readonly Dictionary<int, List<Trodden>> Cache = new();
    }

    RoadMonth roads = new();
    int[]? townParent; float[]? townParentDays; MarketNet? townTreeFor;
    Dictionary<long, (int U, int V)>? crossings; MarketNet? crossingsFor;

    /// <summary>The nearest-town tree the markets divide the land by: each province's step towards its town, and the raw days of that step.</summary>
    void EnsureTownTree(MarketNet net)
    {
        if (townParent != null && ReferenceEquals(townTreeFor, net)) return;
        EnsureEdges();
        int n = Map.Count;
        var ms = State.Markets!;
        var dist = new double[n]; Array.Fill(dist, double.PositiveInfinity);
        townParent = new int[n]; Array.Fill(townParent, -1);
        townParentDays = new float[n];
        var pq = new PriorityQueue<int, (double, int)>();
        foreach (var m in ms.List) { dist[m.Town] = 0; pq.Enqueue(m.Town, (0, m.Town)); }
        while (pq.TryDequeue(out int u, out var pri))
        {
            if (pri.Item1 > dist[u]) continue;
            var nb = Map.Provinces[u].Neighbors;
            for (int k = 0; k < nb.Length; k++)
            {
                double nd = pri.Item1 + edgeCost![u][k];
                int v = nb[k];
                if (nd < dist[v]) { dist[v] = nd; townParent[v] = u; townParentDays[v] = (float)edgeDays![u][k]; pq.Enqueue(v, (nd, v)); }
            }
        }
        townTreeFor = net;
    }

    /// <summary>The border crossing the markets' land link uses between two markets (the cheapest, as Markets chose it).</summary>
    void EnsureCrossings(MarketNet net)
    {
        if (crossings != null && ReferenceEquals(crossingsFor, net)) return;
        var ms = State.Markets!;
        var best = new Dictionary<long, (double Cost, int U, int V)>();
        for (int u = 0; u < Map.Count; u++)
        {
            int mu = ms.ProvinceMarket[u];
            if (mu < 0) continue;
            var nb = Map.Provinces[u].Neighbors;
            for (int k = 0; k < nb.Length; k++)
            {
                int v = nb[k], mv = ms.ProvinceMarket[v];
                if (mv < 0 || mv <= mu) continue;
                double cost = net.DaysToTown[u] + edgeCost![u][k] + net.DaysToTown[v];
                long key = ((long)mu << 32) | (uint)mv;
                if (best.TryGetValue(key, out var old) && old.Cost <= cost) continue;
                best[key] = (cost, u, v);
            }
        }
        crossings = best.ToDictionary(kv => kv.Key, kv => (kv.Value.U, kv.Value.V));
        crossingsFor = net;
    }

    /// <summary>Last month's overland loads laid along the roads they take (rebuilt once a month).</summary>
    RoadMonth RoadsThisMonth()
    {
        long stamp = FlowsStamp();
        // Keyed by everything it reads: the month's flows and the network they are laid on. A finished harbour rebuilds the
        // network in the middle of a month (MarketsReformed), and a loaded game lays its roads on the new one.
        var net = Net();
        if (roads.Stamp == stamp && ReferenceEquals(roads.Net, net)) return roads;
        roads = new RoadMonth { Stamp = stamp, Net = net };
        if (!MarketsOn || State.Markets is not { } ms) return roads;
        if (net.Links.Length == 0) return roads;
        EnsureTownTree(net);
        EnsureCrossings(net);
        var loads = new Dictionary<int, double>();
        var carried = new Dictionary<int, double>();
        var cw = CarrierLoadWeights();
        foreach (var f in ms.Flows)
        {
            if (f.Link < 0 || f.Link >= net.Links.Length || f.Amount <= 0) continue;
            var l = net.Links[f.Link];
            if (l.Mode == LinkMode.Sea) continue;
            loads[f.Link] = loads.GetValueOrDefault(f.Link) + f.Amount;
            if (cw != null) carried[f.Link] = carried.GetValueOrDefault(f.Link) + f.Amount * cw[f.Good];
        }
        foreach (var (li, amount) in loads.OrderBy(k => k.Key))
        {
            var l = net.Links[li];
            if (!crossings!.TryGetValue(((long)l.A << 32) | (uint)l.B, out var x)) continue;
            // From the one town to the crossing, over, and on to the other town.
            var a = new List<int>(); for (int p = x.U; p >= 0 && a.Count < 400; p = townParent![p]) { a.Add(p); if (townParent[p] < 0) break; }
            var b = new List<int>(); for (int p = x.V; p >= 0 && b.Count < 400; p = townParent![p]) { b.Add(p); if (townParent[p] < 0) break; }
            a.Reverse();
            var path = a.Concat(b).ToArray();
            var days = new double[path.Length];
            for (int i = 1; i < path.Length; i++)
            {
                int p = path[i], q = path[i - 1];
                int k = Array.IndexOf(Map.Provinces[q].Neighbors, p);
                days[i] = days[i - 1] + (k >= 0 ? Math.Max(1, edgeDays![q][k]) : 1);
            }
            int ri = roads.Routes.Count;
            roads.Routes.Add((path, days, amount));
            for (int i = 0; i < path.Length; i++)
            {
                if (!roads.At.TryGetValue(path[i], out var list)) roads.At[path[i]] = list = new();
                list.Add((ri, i));
                roads.LoadsThrough[path[i]] = roads.LoadsThrough.GetValueOrDefault(path[i]) + amount;
                if (cw != null) roads.CarriedThrough[path[i]] = roads.CarriedThrough.GetValueOrDefault(path[i]) + carried.GetValueOrDefault(li);
            }
        }
        return roads;
    }

    /// <summary>Loads a month that pass through a province on the roads (what the traffic channel scales with).</summary>
    double LoadsThrough(int p) => RoadsThisMonth().LoadsThrough.GetValueOrDefault(p);

    /// <summary>
    /// The roads out of a province: every other province on a route that passes through it, with the days on the road and
    /// the loads a month those routes carried, in province order; plus <see cref="ExtraRoutes"/>. The caller applies the
    /// cut-off against how long the sickness lasts aboard.
    /// </summary>
    public List<Trodden> TroddenLinks(int from)
    {
        var dd = Data.DiseaseDefines;
        var w = new SortedDictionary<int, double>();
        var days = new Dictionary<int, double>();
        void Add(int p, double d, double wt)
        {
            if (wt <= 0 || p == from || p < 0 || p >= Map.Count || Map.Provinces[p].Sea || d > dd.MaxTrodDays) return;
            w[p] = w.GetValueOrDefault(p) + wt;
            days[p] = days.TryGetValue(p, out var o) ? Math.Min(o, d) : d;
        }
        var r = RoadsThisMonth();
        if (r.At.TryGetValue(from, out var here))
            foreach (var (ri, pos) in here)
            {
                var (path, dys, loads) = r.Routes[ri];
                for (int j = 0; j < path.Length; j++)
                    if (j != pos) Add(path[j], Math.Abs(dys[j] - dys[pos]), loads);
            }
        if (ExtraRoutes != null) foreach (var t in ExtraRoutes(from)) Add(t.Province, t.Days, t.Weight);
        return w.Select(kv => new Trodden(kv.Key, days[kv.Key], kv.Value)).ToList();
    }

    /// <summary>Parties on the road from an infected province this day: they carry it to somewhere on a loaded route.</summary>
    void SendTravellers(int from, int d, DiseaseDef def, double infectedShare, double dt)
    {
        // A carried disease travels with the kinds of load that carry it (DiseaseCarrier.cs); others with every load.
        double loads = (CarrierOn(def) ? RoadsThisMonth().CarriedThrough.GetValueOrDefault(from) : LoadsThrough(from)) + (ExtraRoutes != null ? TroddenLinks(from).Sum(t => t.Weight) : 0);
        if (loads <= 0) return;
        int parties = Poisson(def.LandTraffic * infectedShare * loads * dt / 30.0);
        for (int v = 0; v < parties; v++)
        {
            var r = RoadsThisMonth();
            if (!r.Cache.TryGetValue(from, out var links)) r.Cache[from] = links = TroddenLinks(from);
            if (links.Count == 0) return;
            // Weighted by the loads, the days on the road and where there is trade to stop for (a caravan's halts are its
            // towns). The trade is read now, not cached: it changes by the day and a cache would differ after a load.
            double decay = Math.Max(0.1, Data.DiseaseDefines.TroddenDecayDays), total = 0;
            var cum = new double[links.Count];
            for (int k = 0; k < cum.Length; k++)
            {
                total += links[k].Weight * Math.Exp(-links[k].Days / decay) * (TradePop(links[k].Province) + 0.01);
                cum[k] = total;
            }
            double rr = DRng.NextDouble() * total;
            int lo = 0, hi = cum.Length - 1;
            while (lo < hi) { int mid = (lo + hi) >> 1; if (cum[mid] > rr) hi = mid; else lo = mid + 1; }
            var pick = links[lo];
            if (!DRng.Chance(Math.Exp(-pick.Days / Math.Max(0.1, def.VoyageSurvivalDays)))) continue;
            Schedule(State.Day + Math.Max(1, (int)Math.Ceiling(pick.Days)), EventKind.DiseaseCaravan, pick.Province, d + 256 * from);
        }
    }

    void OnDiseaseCaravan(in ScheduledEvent e)
    {
        if (Data.Diseases.Count == 0) return;
        EnsureDiseases();
        int d = e.B & 255, from = e.B >> 8, p = e.A;
        if (d >= Data.Diseases.Count || p < 0 || p >= Map.Count || outbreakAt[d][p] != null) return;
        Seed(d, p, OutbreakRoute.Land, from, Data.Diseases[d].SeedPeople, false, true);
    }
}
