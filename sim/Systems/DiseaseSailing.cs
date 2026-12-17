using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Where ships carry sickness: the ports that are actually sailed between (disease_defines <c>sailed_links</c>).
///
/// Before, a port was linked to every coast within <c>max_voyage_days</c> at the ship speed, whether anyone sailed
/// there or not (the Azores to Newfoundland, Greenland to Labrador, both shores of the Bering Strait). Ships carry
/// sickness where ships go, in proportion to how many go, and a crossing must be shorter than the time the sickness
/// lasts aboard (that last test stays, in <see cref="SendShip"/>: the voyage-survival chance). So the links are now
/// what the simulation already knows of sailing:
///   1. the sea trade between markets: the loads carried by sea between the two ports' markets last month, as the
///      weight of the link (nothing carried, no link);
///   2. coastal traffic: fishing and coasting between ports on the same or neighbouring sea zones, at most
///      <c>coastal_voyage_days</c> away, at <c>coastal_share</c> of a port's own sea loads;
///   3. voyages other systems add through <see cref="ExtraVoyages"/> (the seam for ventures and discovery,
///      docs/design/known_world.md §6.6: a venture that sails somewhere registers that sailing here).
/// Fleets and armies that move by sea infect through the army route, which is unchanged.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>One sailing: the port reached, the days at sea, and its weight against the port's other sailings (loads).</summary>
    public readonly record struct Sailing(int Province, double Days, double Weight);

    /// <summary>
    /// The seam for later systems (ventures, the known world): given a port, the sailings to add to what trade and
    /// coasting already give. Null by default. The weights are loads a month, as the markets count them.
    /// </summary>
    public Func<int, IEnumerable<Sailing>>? ExtraVoyages;

    /// <summary>
    /// A cheap stamp of last month's trade flows, so that what is built from them is rebuilt exactly when they change and
    /// is therefore the same after a save and load (a cache keyed by the calendar would hold a stale month in one game and
    /// a fresh one in the loaded copy).
    /// </summary>
    long FlowsStamp()
    {
        if (!MarketsOn || State.Markets is not { } ms || ms.Flows.Count == 0) return 0;
        var f = ms.Flows;
        long h = f.Count;
        for (int k = 0; k < 8; k++)
        {
            var x = f[(int)((long)k * (f.Count - 1) / 7)];
            h = h * 1000003 + BitConverter.DoubleToInt64Bits(x.Amount) + x.Link * 31L + x.Good;
        }
        return h;
    }

    PortLink[]?[] sailedLinks = Array.Empty<PortLink[]?>();
    long[] sailedStamp = Array.Empty<long>();
    MarketNet? sailedNet;

    /// <summary>The links ships sail from a port this month: what <see cref="SendShip"/> picks among. Falls back to the
    /// geometric links when the switch is off. Cached for a month.</summary>
    PortLink[] ShipLinks(int from)
    {
        if (!Data.DiseaseDefines.SailedLinks) return PortLinks(from);
        int n = Map.Count;
        if (sailedLinks.Length != n) { sailedLinks = new PortLink[]?[n]; sailedStamp = new long[n]; }
        // Coasting weights read the ports' trade, which changes by the day: the cache holds for a day, not a month, so that
        // a game and its loaded copy always pick among the same links.
        // The links read the market network, which a finished harbour rebuilds mid-month (MarketsReformed): a cache made on
        // the old one must not outlive it, as a loaded game would build the new.
        var net = Net();
        if (!ReferenceEquals(sailedNet, net)) { Array.Clear(sailedLinks); Array.Clear(sailedStamp); sailedNet = net; }
        long stamp = FlowsStamp() * 1000003 + State.Day;
        if (sailedLinks[from] is { } c && sailedStamp[from] == stamp) return c;
        var list = SailedLinks(from);
        double cum = 0;
        var links = new PortLink[list.Count];
        for (int k = 0; k < links.Length; k++)
        {
            cum += list[k].Weight;
            links[k] = new PortLink(list[k].Province, (float)list[k].Days, cum);
        }
        sailedLinks[from] = links;
        sailedStamp[from] = stamp;
        return links;
    }

    /// <summary>
    /// The sailings out of a port, in province order: trade by sea between markets (last month's loads), coasting to
    /// near ports, and whatever <see cref="ExtraVoyages"/> adds. Crossing time is the days at sea; the cut-off is
    /// applied by the caller against how long the sickness lasts aboard.
    /// </summary>
    public List<Sailing> SailedLinks(int from)
    {
        var dd = Data.DiseaseDefines;
        var weight = new SortedDictionary<int, double>();
        var days = new Dictionary<int, double>();
        void Add(int p, double d, double w)
        {
            if (w <= 0 || p == from || p < 0 || p >= Map.Count || d > dd.MaxVoyageDays) return;
            weight[p] = weight.GetValueOrDefault(p) + w;
            days[p] = days.TryGetValue(p, out var old) ? Math.Min(old, d) : d;
        }

        // 1. Sea trade between markets: the loads that moved on each sea link in the last month.
        if (MarketsOn && State.Markets is { } ms)
        {
            var links = Net().Links;
            double seaLoads = 0;
            // The flows on sea links that touch this port, in flow order (the same flows, in the same order, as a scan of
            // every flow would meet: see SeaFlowIndex).
            var (start, idx) = SeaFlowIndex(ms, links);
            for (int k = start[from]; k < start[from + 1]; k++)
            {
                var f = ms.Flows[idx[k]];
                var l = links[f.Link];
                int other = l.PortA == from ? l.PortB : l.PortB == from ? l.PortA : -1;
                if (other < 0) continue;
                Add(other, l.Days, f.Amount);
                seaLoads += f.Amount;
            }
            // 2. Coasting: a share of what the port itself ships, to ports on the same or a neighbouring sea zone.
            if (dd.CoastalShare > 0)
            {
                double own = Math.Max(seaLoads, TradePop(from) * D.PortLoadsPerPop);
                var near = CoastalPorts(from, dd.CoastalVoyageDays);
                double total = 0;
                foreach (var (p, _) in near) total += TradePop(p) + 0.001;
                foreach (var (p, d) in near) Add(p, d, dd.CoastalShare * own * (TradePop(p) + 0.001) / total);
            }
        }
        else if (dd.CoastalShare > 0)
        {
            var near = CoastalPorts(from, dd.CoastalVoyageDays);
            double total = 0;
            foreach (var (p, _) in near) total += TradePop(p) + 0.001;
            foreach (var (p, d) in near) Add(p, d, (TradePop(from) + 0.001) * (TradePop(p) + 0.001) / total);
        }
        // 3. What other systems sail.
        if (ExtraVoyages != null) foreach (var s in ExtraVoyages(from)) Add(s.Province, s.Days, s.Weight);

        var res = new List<Sailing>(weight.Count);
        foreach (var kv in weight) res.Add(new Sailing(kv.Key, days[kv.Key], kv.Value));
        return res;
    }

    /// <summary>Bumped by the markets each time they clear last month's flows to record this month's (Markets.cs, Step).</summary>
    internal int FlowsVersion;

    // The index of sea flows by port (derived, never saved): for port p, idx[start[p] .. start[p + 1]) are the indices in
    // ms.Flows of the flows on a sea link with p at one end, in ascending order. Valid while the flows are the same
    // records in the same list (FlowsVersion, the list and its length) over the same network.
    int[] seaFlowStart = Array.Empty<int>(), seaFlowIdx = Array.Empty<int>();
    int seaFlowVersion = -1, seaFlowCount = -1;
    List<LinkFlow>? seaFlowList;
    MarketLink[]? seaFlowLinks;

    /// <summary>
    /// Which of last month's flows went by sea from or to each port. A port's sailings used to scan every flow of the
    /// month (Markets.cs) for the few at that port, once for each port each month: on the globe 12% of the run. The
    /// index visits the same flows in the same order, so the sums are the same to the bit.
    /// </summary>
    (int[] Start, int[] Idx) SeaFlowIndex(MarketsState ms, MarketLink[] links)
    {
        var flows = ms.Flows;
        if (seaFlowVersion == FlowsVersion && ReferenceEquals(seaFlowList, flows) && seaFlowCount == flows.Count
            && ReferenceEquals(seaFlowLinks, links) && seaFlowStart.Length == Map.Count + 1)
            return (seaFlowStart, seaFlowIdx);
        int n = Map.Count;
        var start = new int[n + 1];
        int total = 0;
        for (int pass = 0; pass < 2; pass++)
        {
            var at = pass == 0 ? null : (int[])start.Clone();
            var idx = pass == 0 ? null : new int[total];
            for (int i = 0; i < flows.Count; i++)
            {
                var f = flows[i];
                if (f.Link < 0 || f.Link >= links.Length) continue;
                var l = links[f.Link];
                if (l.Mode != LinkMode.Sea) continue;
                for (int end = 0; end < 2; end++)
                {
                    int p = end == 0 ? l.PortA : l.PortB;
                    if (p < 0 || p >= n || (end == 1 && l.PortB == l.PortA)) continue;
                    if (pass == 0) start[p + 1]++;
                    else idx![at![p]++] = i;
                }
            }
            if (pass == 0)
            {
                for (int p = 0; p < n; p++) start[p + 1] += start[p];
                total = start[n];
            }
            else seaFlowIdx = idx!;
        }
        seaFlowStart = start;
        seaFlowVersion = FlowsVersion;
        seaFlowList = flows;
        seaFlowCount = flows.Count;
        seaFlowLinks = links;
        return (seaFlowStart, seaFlowIdx);
    }

    /// <summary>Every coast within max_voyage_days of a port, by the shortest sea path: what ships were linked to before
    /// sailed links (and what the coasting range is cut from).</summary>
    internal List<(int Province, double Days)> GeometricLinks(int from) => PortLinks(from).Select(l => (l.Province, (double)l.Days)).ToList();

    /// <summary>Ports within <paramref name="maxDays"/> by ship of a port, from the geometric search (shortest sea path),
    /// that lie on the same or a neighbouring sea zone: the coasting range.</summary>
    List<(int Province, double Days)> CoastalPorts(int from, double maxDays)
    {
        var zones = new HashSet<int>();
        foreach (int z in Map.Provinces[from].Neighbors)
        {
            if (!Map.Provinces[z].Sea) continue;
            zones.Add(z);
            foreach (int y in Map.Provinces[z].Neighbors) if (Map.Provinces[y].Sea) zones.Add(y);
        }
        var res = new List<(int, double)>();
        foreach (var l in PortLinks(from))
        {
            if (l.Days > maxDays) continue;
            bool near = false;
            foreach (int z in Map.Provinces[l.Province].Neighbors) if (zones.Contains(z)) { near = true; break; }
            if (near) res.Add((l.Province, l.Days));
        }
        return res;
    }
}
