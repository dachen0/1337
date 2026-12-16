using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>How goods travel along a link between two markets.</summary>
public enum LinkMode { Land, River, Sea }

/// <summary>
/// A route between two markets (derived from the markets and the map, never saved). Land links join markets whose
/// provinces touch; their length is the cheapest carriage between the two towns (navigable rivers at
/// river_cost_per_day). Sea links join port markets within sea_link_zones of each other, with a land leg from each
/// town to its port.
/// </summary>
public sealed class MarketLink
{
    /// <summary>Markets (A below B).</summary>
    public int A, B;
    public LinkMode Mode;
    /// <summary>Days on the way: by land, from town to town; by sea, the voyage.</summary>
    public double Days;
    /// <summary>Carriage over land and river in days of land carriage (sea links: the legs between towns and ports).</summary>
    public double CostDays;
    /// <summary>Length in km (sea: the voyage).</summary>
    public double Km;
    /// <summary>Sea links: the port provinces at each end.</summary>
    public int PortA = -1, PortB = -1;
    public int Other(int m) => m == A ? B : A;
}

/// <summary>
/// Markets and trade (docs/design/markets.md; numbers in docs/research/trade.md).
///
/// A market is a town and its hinterland. Every 1 January the towns with the most burghers become market towns, each
/// at least market_min_days of carriage from the last, and every land province joins the town it reaches most
/// cheaply. Each month, per market and good: goods made here (supply, from the filled jobs) and goods arriving join the
/// stock; goods move along links where the price gap pays for carriage, tolls and duties, within the carriers'
/// capacity, and arrive next month; the price follows the harvest's ration law, (available / normal)^(-1/elasticity);
/// people consume what that price lets them; the rest is stock, less spoilage. A province sells its goods at its
/// market's price less the carriage to the town. Food is the harvest's: the market's stock is its provinces' food, and
/// market links replace the harvest's trade between markets. Nothing here runs daily.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>True while markets set prices (the define is on and the game has markets).</summary>
    public bool MarketsOn => D.MarketsEnabled && State.Markets != null;

    /// <summary>The harvest's food runs through the market links (and the harvest keeps only trade inside one market).</summary>
    public bool MarketsCarryFood => MarketsOn && FoodGood >= 0;

    /// <summary>The market good that is the harvest's food, or -1.</summary>
    public int FoodGood
    {
        get
        {
            if (foodGood == -2)
            {
                foodGood = -1;
                for (int g = 0; g < Data.MarketGoods.Count; g++) if (Data.MarketGoods[g].Food) foodGood = g;
            }
            return foodGood;
        }
    }
    int foodGood = -2;

    /// <summary>The province's market (index into State.Markets.List), or -1.</summary>
    public int MarketOf(int p) => State.Markets is { } ms && p >= 0 && p < ms.ProvinceMarket.Length ? ms.ProvinceMarket[p] : -1;

    public MarketState? Market(int m) => State.Markets is { } ms && m >= 0 && m < ms.List.Count ? ms.List[m] : null;

    /// <summary>The country whose market it is (the controller of its town, so an occupier collects its dues), or -1.</summary>
    public int MarketCountry(int m) => Market(m) is { } mk ? State.Provinces[mk.Town].Controller : -1;

    /// <summary>Who takes a town's tolls: the crown that holds the town (an occupier collects them). The realm can redirect this to the town's holder.</summary>
    public int TollReceiver(int townProvince) => State.Provinces[townProvince].Controller;

    /// <summary>Gold a unit of the good is worth at the base price (food: a thousand rations).</summary>
    public double UnitValue(int g) => Data.MarketGoods[g].Food ? D.GrainGoldPerRation : 1;

    /// <summary>Loads (bulk × value) a unit of the good takes up.</summary>
    public double LoadsPerUnit(int g) => Data.MarketGoods[g].Bulk * UnitValue(g);

    /// <summary>A crown's trade policy, created on first use while markets are on.</summary>
    public CountryTrade TradeOf(int c)
    {
        var country = State.Countries[c];
        if (country.Trade != null && country.Trade.ExportDuty.Length == Data.MarketGoods.Count) return country.Trade;
        int ng = Data.MarketGoods.Count;
        var t = country.Trade ?? new CountryTrade();
        t.ExportDuty = Resize(t.ExportDuty, ng, 0);
        t.ImportDuty = Resize(t.ImportDuty, ng, 0);
        t.Staple = ResizeInt(t.Staple, ng, -1);
        t.CustomsByGood = Resize(t.CustomsByGood, ng, 0);
        t.DutyChanged = ResizeInt(t.DutyChanged, 2 * ng, -1);
        t.DutyBefore = Resize(t.DutyBefore, 2 * ng, 0);
        t.BaseBefore = Resize(t.BaseBefore, 2 * ng, 0);
        return country.Trade = t;
    }

    static double[] Resize(double[] a, int n, double fill)
    {
        if (a.Length == n) return a;
        var r = new double[n];
        Array.Fill(r, fill);
        Array.Copy(a, r, Math.Min(n, a.Length));
        return r;
    }

    static int[] ResizeInt(int[] a, int n, int fill)
    {
        if (a.Length == n) return a;
        var r = new int[n];
        Array.Fill(r, fill);
        Array.Copy(a, r, Math.Min(n, a.Length));
        return r;
    }

    // ------------------------------------------------------------------ prices

    /// <summary>
    /// Share of a good's price lost carrying it from the province to its market town (von Thünen): bulk × land
    /// carriage × days, at most access_max. 0 in the town itself.
    /// </summary>
    public double Access(int p, int g)
    {
        var net = Net();
        if (p < 0 || p >= net.DaysToTown.Length) return 0;
        return Math.Min(D.AccessMax, Data.MarketGoods[g].Bulk * D.LandCostPerDay * net.DaysToTown[p]);
    }

    /// <summary>Days of land carriage (rivers cheaper) from the province to its market town.</summary>
    public double DaysToMarket(int p) { var net = Net(); return p >= 0 && p < net.DaysToTown.Length ? net.DaysToTown[p] : 0; }

    /// <summary>Price index (1 = base) a province's producers get for a good: the market price less carriage to the town.</summary>
    public double FarmGatePrice(int p, int g, Breakdown? b = null)
    {
        int m = MarketOf(p);
        var mk = Market(m);
        if (mk == null) { b?.Base("No market: base price", 1); return 1; }
        double price = mk.Price[g], access = Access(p, g);
        b?.Base($"Price in {ProvinceName(mk.Town)}", price);
        if (access > 0) b?.Pct($"Carriage to town ({Breakdown.Num(DaysToMarket(p), 1)} days)", -access);
        return price * (1 - access);
    }

    /// <summary>
    /// Gold a month per thousand workers in a slot that sells a market good: its output × the farm-gate price; a job with
    /// an input earns its output less the input at the town's price, both scaled by how much of the input the market
    /// supplied last month (looms stand idle without wool). Called from <c>SlotValue</c> in Jobs.cs.
    /// </summary>
    double MarketSlotValue(int p, in JobSlot slot)
    {
        if (slot.Good < 0) return slot.Output;
        var mk = Market(MarketOf(p));
        if (mk == null) return slot.Output;
        double price = mk.Price[slot.Good] * (1 - Access(p, slot.Good));
        var t = slot.Trade;
        if (t == null || t.Input < 0) return slot.Output * price;
        double met = mk.Met[t.Input];
        double cost = t.InputPerUnit * mk.Price[t.Input] * (1 + Access(p, t.Input));
        return Math.Max(0, slot.Output * met * (price - cost));
    }

    /// <summary>Merchants' margins earned in a market town last month: the "Trade" line of its output (Jobs.cs).</summary>
    double MarketTradeOutput(int p, Breakdown? b)
    {
        var mk = Market(MarketOf(p));
        if (mk == null || mk.Town != p || mk.Margin <= 0) return 0;
        b?.Base("Trade: merchants' margins on goods bought in", mk.Margin);
        return mk.Margin;
    }

    /// <summary>Customs the crown collected last month (an income line; Economy.cs adds it).</summary>
    public double CustomsIncome(int c, Breakdown? b = null)
    {
        var t = MarketsOn && c >= 0 ? State.Countries[c].Trade : null;
        if (t == null || t.Customs == 0) return 0;
        if (b != null)
        {
            b.Add("Customs on trade", t.Customs);
            for (int g = 0; g < t.CustomsByGood.Length; g++)
                if (t.CustomsByGood[g] > 0.005) b.Note($"      {Data.MarketGoods[g].Name}: {Breakdown.Num(t.CustomsByGood[g], 2)}");
        }
        return t.Customs;
    }

    /// <summary>Tolls the crown's towns took last month (an income line; Economy.cs adds it).</summary>
    public double TollIncome(int c, Breakdown? b = null)
    {
        var t = MarketsOn && c >= 0 ? State.Countries[c].Trade : null;
        if (t == null || t.Tolls == 0) return 0;
        b?.Add("Tolls of our market towns", t.Tolls);
        return t.Tolls;
    }

    /// <summary>Price index from what is available against the normal (demand over the months it must last, plus normal stock).</summary>
    double PriceAt(int g, double avail, double norm)
    {
        var def = Data.MarketGoods[g];
        if (norm <= 0) return avail > 0 ? (def.Food ? D.FoodPriceMin : D.MarketPriceMin) : 1;
        double r = avail / norm;
        if (def.Food) return PriceAtRation(r * D.FoodNormalRation);
        if (r <= 0) return D.MarketPriceMax;
        return Math.Clamp(Math.Pow(r, -1 / def.Elasticity), D.MarketPriceMin, D.MarketPriceMax);
    }

    double Elasticity(int g, double ratio) =>
        Data.MarketGoods[g].Food ? (ratio < 1 ? D.FoodPriceElasticity : D.FoodSurplusElasticity) : Data.MarketGoods[g].Elasticity;

    (double Min, double Max) PriceBounds(int g) =>
        Data.MarketGoods[g].Food ? (D.FoodPriceMin, D.FoodPriceMax) : (D.MarketPriceMin, D.MarketPriceMax);

    // ------------------------------------------------------------------ the network (derived)

    sealed class MarketNet
    {
        public MarketLink[] Links = Array.Empty<MarketLink>();
        public double[] DaysToTown = Array.Empty<double>();
        public int[] Port = Array.Empty<int>();
        public int[][] ProvincesOf = Array.Empty<int[]>();
        public int[][] LinksOf = Array.Empty<int[]>();
    }

    MarketNet? marketNet;
    MarketsState? marketNetFor;

    /// <summary>Per province and neighbour: carriage in days of land carriage (rivers cheaper), and raw days; built once.</summary>
    double[][]? edgeCost, edgeDays;
    bool[][]? edgeRiver;

    void EnsureEdges()
    {
        if (edgeCost != null) return;
        int n = Map.Count;
        var cost = new double[n][];
        var days = new double[n][];
        var river = new bool[n][];
        double ratio = D.LandCostPerDay > 0 ? D.RiverCostPerDay / D.LandCostPerDay : 1;
        for (int p = 0; p < n; p++)
        {
            var pd = Map.Provinces[p];
            cost[p] = new double[pd.Neighbors.Length];
            days[p] = new double[pd.Neighbors.Length];
            river[p] = new bool[pd.Neighbors.Length];
            if (pd.Sea) continue;
            for (int k = 0; k < pd.Neighbors.Length; k++)
            {
                int q = pd.Neighbors[k];
                if (Map.Provinces[q].Sea) { cost[p][k] = double.PositiveInfinity; continue; }
                double d = Math.Max(1, (pd.NeighborDays[k] + Map.EdgeDays(q, p)) / 2);
                bool r = ratio < 1 && (RiverLink(p) == q || RiverLink(q) == p);
                days[p][k] = d;
                river[p][k] = r;
                cost[p][k] = r ? d * ratio : d;
            }
        }
        edgeDays = days;
        edgeRiver = river;
        edgeCost = cost;
    }

    /// <summary>Links, days to town and ports for the current markets; rebuilt after the markets form and after loading.</summary>
    MarketNet Net()
    {
        var ms = State.Markets;
        if (ms == null) return emptyNet;
        if (marketNet != null && ReferenceEquals(marketNetFor, ms) && marketNet.ProvincesOf.Length == ms.List.Count) return marketNet;
        var net = BuildNet(ms);
        marketNetFor = ms;
        return marketNet = net;
    }

    static readonly MarketNet emptyNet = new();

    void MarketsReformed() { marketNet = null; }

    /// <summary>Multi-source cheapest carriage from the towns over land (and rivers): distance and nearest town per province.</summary>
    (double[] Dist, int[] From) TownDistances(IReadOnlyList<int> towns, double radius = double.PositiveInfinity, double[]? into = null)
    {
        EnsureEdges();
        int n = Map.Count;
        var dist = into ?? new double[n];
        if (into == null) Array.Fill(dist, double.PositiveInfinity);
        var from = new int[n];
        Array.Fill(from, -1);
        var pq = new PriorityQueue<int, (double, int)>();
        foreach (int t in towns)
        {
            dist[t] = 0;
            from[t] = t;
            pq.Enqueue(t, (0, t));
        }
        while (pq.TryDequeue(out int u, out var pri))
        {
            if (pri.Item1 > dist[u]) continue;
            var nb = Map.Provinces[u].Neighbors;
            var ec = edgeCost![u];
            for (int k = 0; k < nb.Length; k++)
            {
                double nd = pri.Item1 + ec[k];
                if (nd >= radius) continue;
                int v = nb[k];
                if (nd < dist[v])
                {
                    dist[v] = nd;
                    from[v] = from[u];
                    pq.Enqueue(v, (nd, v));
                }
            }
        }
        return (dist, from);
    }

    /// <summary>A coast with a harbour good enough for a port (geography; without it, every coast).</summary>
    public bool IsPortProvince(int p)
    {
        var pd = Map.Provinces[p];
        if (pd.Sea || !pd.Coastal) return false;
        if (HasSeaCarriers(p)) return true;
        return Map.Geography == null || HarbourQuality(p) >= D.PortMinHarbour;
    }

    bool HasSeaCarriers(int p)
    {
        foreach (var id in State.Provinces[p].Buildings)
            if (Data.Buildings.TryGet(id, out var bd))
                foreach (var j in bd.Jobs)
                    if (j.Trade is { Carries: 2 }) return true;
        return false;
    }

    MarketNet BuildNet(MarketsState ms)
    {
        int n = Map.Count, nm = ms.List.Count;
        var towns = new int[nm];
        for (int m = 0; m < nm; m++) towns[m] = ms.List[m].Town;
        var (dist, _) = TownDistances(towns);
        var net = new MarketNet { DaysToTown = new double[n], Port = new int[nm] };
        for (int p = 0; p < n; p++) net.DaysToTown[p] = double.IsFinite(dist[p]) ? dist[p] : 0;
        var members = new List<int>[nm];
        for (int m = 0; m < nm; m++) members[m] = new List<int>();
        for (int p = 0; p < n; p++)
            if (ms.ProvinceMarket[p] >= 0) members[ms.ProvinceMarket[p]].Add(p);
        net.ProvincesOf = members.Select(l => l.ToArray()).ToArray();

        // Ports: the best harbour of the market (the town itself if it is one), nearest the town on ties.
        for (int m = 0; m < nm; m++)
        {
            int best = -1;
            double bestQ = -1, bestD = double.MaxValue;
            foreach (int p in net.ProvincesOf[m])
            {
                if (!IsPortProvince(p)) continue;
                double q = Map.Geography == null ? 1 : HarbourQuality(p);
                if (p == towns[m]) q += 0.5;
                if (q > bestQ + 1e-9 || (Math.Abs(q - bestQ) <= 1e-9 && net.DaysToTown[p] < bestD))
                {
                    best = p; bestQ = q; bestD = net.DaysToTown[p];
                }
            }
            net.Port[m] = best;
        }

        // Land links: cheapest crossing of each border between two markets.
        var land = new Dictionary<long, MarketLink>();
        for (int u = 0; u < n; u++)
        {
            int mu = ms.ProvinceMarket[u];
            if (mu < 0) continue;
            var nb = Map.Provinces[u].Neighbors;
            for (int k = 0; k < nb.Length; k++)
            {
                int v = nb[k];
                int mv = ms.ProvinceMarket[v];
                if (mv < 0 || mv <= mu) continue;
                double cost = net.DaysToTown[u] + edgeCost![u][k] + net.DaysToTown[v];
                long key = ((long)mu << 32) | (uint)mv;
                if (land.TryGetValue(key, out var old) && old.CostDays <= cost) continue;
                land[key] = new MarketLink
                {
                    A = mu, B = mv, Mode = LinkMode.Land, CostDays = cost,
                    Km = Map.CenterDistance(towns[mu], towns[mv]) * D.CampaignKmPerPixel,
                };
            }
        }
        // Days and mode of each land link: walk the cheapest path back is costly; estimate raw days from the cost and
        // whether the crossing runs on rivers (cost well below the straight-line days).
        foreach (var l in land.Values)
        {
            double straight = l.Km / Math.Max(1e-6, D.MovePixelsPerDay * D.CampaignKmPerPixel);
            l.Days = Math.Max(l.CostDays, straight);
            if (D.RiverCostPerDay < D.LandCostPerDay && l.CostDays < 0.75 * straight) l.Mode = LinkMode.River;
        }

        // Sea links: from each port, over sea zones up to sea_link_zones crossings, to other markets' ports.
        var sea = new Dictionary<long, MarketLink>();
        if (D.SeaLinkZones > 0)
        {
            var portsByZone = new List<int>[n];
            for (int m = 0; m < nm; m++)
            {
                int port = net.Port[m];
                if (port < 0) continue;
                foreach (int z in Map.Provinces[port].Neighbors)
                    if (Map.Provinces[z].Sea) (portsByZone[z] ??= new List<int>()).Add(m);
            }
            var zd = new double[n];
            var zh = new int[n];
            Array.Fill(zd, double.PositiveInfinity);
            var touched = new List<int>();
            var pq = new PriorityQueue<int, (double, int)>();
            for (int m = 0; m < nm; m++)
            {
                int port = net.Port[m];
                if (port < 0) continue;
                foreach (int z in touched) { zd[z] = double.PositiveInfinity; zh[z] = 0; }
                touched.Clear();
                foreach (int z in Map.Provinces[port].Neighbors)
                {
                    if (!Map.Provinces[z].Sea) continue;
                    double d0 = Map.CenterDistance(port, z);
                    if (d0 < zd[z]) { zd[z] = d0; zh[z] = 1; touched.Add(z); pq.Enqueue(z, (d0, z)); }
                }
                while (pq.TryDequeue(out int z, out var pri))
                {
                    if (pri.Item1 > zd[z]) continue;
                    if (portsByZone[z] != null)
                        foreach (int m2 in portsByZone[z])
                        {
                            if (m2 <= m) continue;
                            double km = (pri.Item1 + Map.CenterDistance(z, net.Port[m2])) * D.CampaignKmPerPixel;
                            long key = ((long)m << 32) | (uint)m2;
                            if (sea.TryGetValue(key, out var old) && old.Km <= km) continue;
                            sea[key] = new MarketLink
                            {
                                A = m, B = m2, Mode = LinkMode.Sea, Km = km, PortA = port, PortB = net.Port[m2],
                                CostDays = net.DaysToTown[port] + net.DaysToTown[net.Port[m2]],
                                Days = km / Math.Max(1, D.ShipKmPerDay),
                            };
                        }
                    if (zh[z] >= D.SeaLinkZones) continue;
                    foreach (int y in Map.Provinces[z].Neighbors)
                    {
                        if (!Map.Provinces[y].Sea) continue;
                        double nd = pri.Item1 + Map.CenterDistance(z, y);
                        if (nd < zd[y])
                        {
                            if (double.IsPositiveInfinity(zd[y])) touched.Add(y);
                            zd[y] = nd;
                            zh[y] = zh[z] + 1;
                            pq.Enqueue(y, (nd, y));
                        }
                    }
                }
            }
        }

        var all = new List<MarketLink>(land.Count + sea.Count);
        all.AddRange(land.Values);
        all.AddRange(sea.Values);
        all.Sort((x, y) => x.A != y.A ? x.A.CompareTo(y.A) : x.B != y.B ? x.B.CompareTo(y.B) : x.Mode.CompareTo(y.Mode));
        net.Links = all.ToArray();
        var linksOf = new List<int>[nm];
        for (int m = 0; m < nm; m++) linksOf[m] = new List<int>();
        for (int i = 0; i < net.Links.Length; i++) { linksOf[net.Links[i].A].Add(i); linksOf[net.Links[i].B].Add(i); }
        net.LinksOf = linksOf.Select(l => l.ToArray()).ToArray();
        return net;
    }

    /// <summary>The links between markets (derived; for the map, tooltips and statistics).</summary>
    public IReadOnlyList<MarketLink> MarketLinks => Net().Links;

    /// <summary>Indices into <see cref="MarketLinks"/> of a market's links.</summary>
    public IReadOnlyList<int> LinksOfMarket(int m) { var net = Net(); return m >= 0 && m < net.LinksOf.Length ? net.LinksOf[m] : Array.Empty<int>(); }

    /// <summary>A market's provinces (in id order).</summary>
    public IReadOnlyList<int> ProvincesOfMarket(int m) { var net = Net(); return m >= 0 && m < net.ProvincesOf.Length ? net.ProvincesOf[m] : Array.Empty<int>(); }

    /// <summary>The market's port province, or -1 if it has none.</summary>
    public int PortOf(int m) { var net = Net(); return m >= 0 && m < net.Port.Length ? net.Port[m] : -1; }

    /// <summary>Carriage per unit of a good along a link, as a share of its base price.</summary>
    public double Carriage(MarketLink l, int g, Breakdown? b = null)
    {
        double bulk = Data.MarketGoods[g].Bulk;
        double landPart = bulk * D.LandCostPerDay * l.CostDays;
        if (l.Mode != LinkMode.Sea)
        {
            b?.Base($"{(l.Mode == LinkMode.River ? "By river and road" : "By road")}: {Breakdown.Num(l.CostDays, 1)} days of carting × bulk {Breakdown.Num(bulk, 3)}", landPart);
            return landPart;
        }
        double voyage = bulk * (D.SeaCostPer100Km * l.Km / 100 + D.PortCost);
        b?.Base($"By sea: {Breakdown.Num(l.Km, 0)} km and the ports × bulk {Breakdown.Num(bulk, 3)}", voyage);
        if (landPart > 0) b?.Base($"Carting to and from the ports ({Breakdown.Num(l.CostDays, 1)} days)", landPart);
        return voyage + landPart;
    }

    // ------------------------------------------------------------------ forming markets

    int TownClass => Data.PopClasses.IndexOf(D.MarketTownClass);

    double TownSize(int p)
    {
        int c = TownClass;
        double s = 0;
        foreach (var g in State.Provinces[p].Pops) if (g.Class == c || c < 0) s += g.Size;
        return s;
    }

    /// <summary>
    /// Towns and hinterlands, re-formed every 1 January: towns with most burghers first (a sitting market town counts
    /// market_incumbency times its burghers), each at least market_min_days from the last accepted; good harbours far
    /// from any town; then every land province joins the town it reaches most cheaply. Stocks of a market that
    /// dissolves or loses provinces pass, by people, to the markets that take its land.
    /// </summary>
    void FormMarkets()
    {
        int n = Map.Count;
        var old = State.Markets;
        var oldTown = new bool[n];
        if (old != null) foreach (var mk in old.List) oldTown[mk.Town] = true;

        var candidates = new List<(double Score, int P)>();
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
            double s = TownSize(p) * (oldTown[p] ? D.MarketIncumbency : 1);
            candidates.Add((s, p));
        }
        candidates.Sort((a, b) => a.Score != b.Score ? b.Score.CompareTo(a.Score) : a.P.CompareTo(b.P));
        var towns = new List<int>();
        var near = new double[n];
        Array.Fill(near, double.PositiveInfinity);
        double radius = Math.Max(D.MarketMinDays, D.MarketHarbourDays);
        foreach (var (_, p) in candidates)
        {
            if (near[p] < D.MarketMinDays) continue;
            towns.Add(p);
            TownDistances(new[] { p }, radius, near);
        }
        // Good harbours far from any town trade on their own.
        var harbours = new List<(double Q, double S, int P)>();
        for (int p = 0; p < n; p++)
        {
            var pd = Map.Provinces[p];
            if (pd.Sea || !pd.Coastal || State.Provinces[p].Pops.Count == 0) continue;
            double q = Map.Geography != null ? HarbourQuality(p) : HasSeaCarriers(p) ? 1 : 0;
            if (q >= D.MarketHarbourMin) harbours.Add((q, TownSize(p), p));
        }
        harbours.Sort((a, b) => a.Q != b.Q ? b.Q.CompareTo(a.Q) : a.S != b.S ? b.S.CompareTo(a.S) : a.P.CompareTo(b.P));
        foreach (var (_, _, p) in harbours)
        {
            if (near[p] <= D.MarketHarbourDays) continue;
            towns.Add(p);
            TownDistances(new[] { p }, radius, near);
        }
        // Every land province joins its cheapest town; land no town reaches (islands) makes its own.
        var (dist, from) = TownDistances(towns);
        while (true)
        {
            int best = -1;
            double bestS = -1;
            for (int p = 0; p < n; p++)
            {
                if (Map.Provinces[p].Sea || from[p] >= 0) continue;
                double s = TownSize(p);
                if (s > bestS) { bestS = s; best = p; }
            }
            if (best < 0) break;
            towns.Add(best);
            (dist, from) = TownDistances(towns);
        }
        towns.Sort();

        int ng = Data.MarketGoods.Count;
        var ms = new MarketsState
        {
            DemandScale = old?.DemandScale ?? new double[ng],
            ProvinceMarket = new int[n],
            FormedYear = Date.Year,
            Flows = old?.Flows ?? new List<LinkFlow>(),
        };
        var townIndex = new int[n];
        Array.Fill(townIndex, -1);
        for (int i = 0; i < towns.Count; i++) townIndex[towns[i]] = i;
        for (int p = 0; p < n; p++) ms.ProvinceMarket[p] = Map.Provinces[p].Sea || from[p] < 0 ? -1 : townIndex[from[p]];

        var oldByTown = new Dictionary<int, MarketState>();
        if (old != null) foreach (var mk in old.List) oldByTown[mk.Town] = mk;
        foreach (int t in towns)
            ms.List.Add(oldByTown.TryGetValue(t, out var keep) ? keep : NewMarket(t, ng));

        if (old != null) PassOnStocks(old, ms);
        bool changed = old == null || old.List.Count != ms.List.Count;
        if (!changed)
            for (int p = 0; p < n && !changed; p++) changed = old!.ProvinceMarket[p] != ms.ProvinceMarket[p] || old.List[Math.Max(0, old.ProvinceMarket[p])].Town != ms.List[Math.Max(0, ms.ProvinceMarket[p])].Town;
        if (!changed && old != null)
        {
            // Nothing moved: keep the saved object (and its derived network).
            old.FormedYear = Date.Year;
            return;
        }
        if (old != null) ms.Flows = new List<LinkFlow>();
        State.Markets = ms;
        MarketsReformed();
        EconomyVersion++;
    }

    MarketState NewMarket(int town, int ng)
    {
        var mk = new MarketState { Town = town, Toll = D.TollDefault };
        mk.Stock = new double[ng]; mk.Price = Enumerable.Repeat(1.0, ng).ToArray(); mk.Arriving = new double[ng];
        mk.Supply = new double[ng]; mk.Demand = new double[ng]; mk.Avail = new double[ng]; mk.Consumed = new double[ng];
        mk.Spoiled = new double[ng]; mk.Exports = new double[ng]; mk.Imports = new double[ng]; mk.Met = Enumerable.Repeat(1.0, ng).ToArray();
        return mk;
    }

    /// <summary>Old markets' stocks go, by people, to the markets that now hold their land; goods on the way go to the market holding their town.</summary>
    void PassOnStocks(MarketsState old, MarketsState now)
    {
        int ng = Data.MarketGoods.Count, no = old.List.Count, nn = now.List.Count;
        var popOld = new double[no];
        var moved = new Dictionary<long, double>();
        for (int p = 0; p < Map.Count; p++)
        {
            int a = old.ProvinceMarket[p], b = now.ProvinceMarket[p];
            if (a < 0 || b < 0) continue;
            double pop = Math.Max(1e-6, TotalPop(p));
            popOld[a] += pop;
            long key = ((long)a << 32) | (uint)b;
            moved[key] = moved.GetValueOrDefault(key) + pop;
        }
        var stock = new double[nn * ng];
        var arriving = new double[nn * ng];
        var priceW = new double[nn * ng];
        var weight = new double[nn];
        var keys = moved.Keys.ToArray();
        Array.Sort(keys);
        foreach (long key in keys)
        {
            int a = (int)(key >> 32), b = (int)(key & 0xFFFFFFFF);
            double share = popOld[a] > 0 ? moved[key] / popOld[a] : 0;
            var mo = old.List[a];
            for (int g = 0; g < ng; g++)
            {
                stock[b * ng + g] += mo.Stock[g] * share;
                priceW[b * ng + g] += mo.Price[g] * moved[key];
            }
            weight[b] += moved[key];
        }
        for (int a = 0; a < no; a++)
        {
            int b = now.ProvinceMarket[old.List[a].Town];
            if (b < 0) continue;
            for (int g = 0; g < ng; g++) arriving[b * ng + g] += old.List[a].Arriving[g];
        }
        for (int b = 0; b < nn; b++)
        {
            var mk = now.List[b];
            bool kept = old.List.Contains(mk);
            for (int g = 0; g < ng; g++)
            {
                mk.Stock[g] = stock[b * ng + g];
                mk.Arriving[g] = arriving[b * ng + g];
                if (!kept && weight[b] > 0) mk.Price[g] = priceW[b * ng + g] / weight[b];
            }
        }
    }

    // ------------------------------------------------------------------ a new game

    /// <summary>
    /// Markets at a new game (markets on): form them, put the starting draperies in the largest towns, scale demand so
    /// the world's demand equals its supply at base prices (the unit trick), fill stocks to normal, and play out
    /// market_warmup_months of trade so 1337 opens with its trade already running. No money changes hands then.
    /// </summary>
    void InitMarkets()
    {
        if (!D.MarketsEnabled) return;
        int ng = Data.MarketGoods.Count;
        FormMarkets();
        var ms = State.Markets!;
        foreach (var c in State.Countries) TradeOf(c.Id);
        PlaceStartingBuildings();
        // The unit trick: world demand = world supply at base prices, after inputs and normal spoilage of stock.
        var w = Work();
        Gather(w);
        var supply = new double[ng];
        var inputs = new double[ng];
        var raw = new double[ng];
        int nm = ms.List.Count;
        for (int m = 0; m < nm; m++)
            for (int g = 0; g < ng; g++)
            {
                supply[g] += w.Qbase[m * ng + g];
                for (int i = 0; i < ng; i++) supply[g] += w.QinBy[(m * ng + g) * ng + i];
                inputs[g] += w.InputNeed[m * ng + g];
                raw[g] += w.RawDemand[m * ng + g];
            }
        for (int g = 0; g < ng; g++)
        {
            var def = Data.MarketGoods[g];
            double need = supply[g] / (1 + def.Spoilage * def.Cover) - inputs[g];
            ms.DemandScale[g] = def.Food || raw[g] <= 0 ? 0 : Math.Max(0, need) / raw[g];
        }
        ScaleDemand(w);
        for (int m = 0; m < nm; m++)
            for (int g = 0; g < ng; g++)
                if (!Data.MarketGoods[g].Food) ms.List[m].Stock[g] = w.Dn[m * ng + g] * Data.MarketGoods[g].Cover;
        for (int k = 0; k < D.MarketWarmupMonths; k++) Step(w, money: false, food: false);
        EconomyVersion++;
    }

    void PlaceStartingBuildings()
    {
        var ms = State.Markets!;
        var order = Enumerable.Range(0, ms.List.Count).Select(m => ms.List[m].Town)
            .OrderByDescending(TownSize).ThenBy(t => t).ToList();
        foreach (var bd in Data.Buildings.All)
        {
            if (bd.StartInTowns <= 0) continue;
            int count = (int)Math.Round(bd.StartInTowns * order.Count);
            foreach (int t in order)
            {
                if (count <= 0) break;
                var ps = State.Provinces[t];
                if (ps.Owner < 0 || ps.Buildings.Contains(bd.Id)) continue;
                if (bd.CoastalOnly && !Map.Provinces[t].Coastal) continue;
                if (bd.Terrain.Count > 0 && !bd.Terrain.Contains(Map.Provinces[t].Terrain)) continue;
                ps.Buildings.Add(bd.Id);
                count--;
            }
        }
    }

    // ------------------------------------------------------------------ each month

    /// <summary>Scratch arrays for one month (never saved). Per market × good unless noted.</summary>
    sealed class MarketWork
    {
        public int Markets, Goods;
        public double[] Qbase = Array.Empty<double>(), QinBy = Array.Empty<double>(), InputNeed = Array.Empty<double>();
        public double[] RawDemand = Array.Empty<double>(), Dn = Array.Empty<double>(), Q = Array.Empty<double>();
        public double[] A = Array.Empty<double>(), E = Array.Empty<double>();
        public double[] DemandScaled = Array.Empty<double>(); // per class × good
        // Per market.
        public double[] LandCap = Array.Empty<double>(), SeaCap = Array.Empty<double>(), LandUsed = Array.Empty<double>(), SeaUsed = Array.Empty<double>();
        public double[] FoodNeed = Array.Empty<double>(), FoodHarvest = Array.Empty<double>();
        public int[] Country = Array.Empty<int>();
        public bool[] Besieged = Array.Empty<bool>();
        // Per link × good × direction: index of this month's flow record, or -1.
        public int[] FlowAt = Array.Empty<int>();
    }

    MarketWork? marketWork;

    MarketWork Work()
    {
        var ms = State.Markets!;
        int nm = ms.List.Count, ng = Data.MarketGoods.Count;
        var w = marketWork;
        if (w == null || w.Markets != nm || w.Goods != ng)
        {
            w = new MarketWork
            {
                Markets = nm, Goods = ng,
                Qbase = new double[nm * ng], QinBy = new double[nm * ng * ng], InputNeed = new double[nm * ng],
                RawDemand = new double[nm * ng], Dn = new double[nm * ng], Q = new double[nm * ng],
                A = new double[nm * ng], E = new double[nm * ng],
                DemandScaled = new double[Data.PopClasses.Count * ng],
                LandCap = new double[nm], SeaCap = new double[nm], LandUsed = new double[nm], SeaUsed = new double[nm],
                FoodNeed = new double[nm], FoodHarvest = new double[nm], Country = new int[nm], Besieged = new bool[nm],
            };
            marketWork = w;
        }
        int links = Net().Links.Length * ng * 2;
        if (w.FlowAt.Length != links) w.FlowAt = new int[links];
        return w;
    }

    void MonthlyMarkets()
    {
        if (!D.MarketsEnabled) return;
        if (State.Markets == null) InitMarkets();
        else if (Date.Month == 1 && State.Markets.FormedYear != Date.Year) FormMarkets();
        var w = Work();
        Gather(w);
        ScaleDemand(w);
        Step(w, money: true, food: FoodGood >= 0 && Date.Month != D.HarvestMonth);
        TradePolicyUpkeep();
    }

    /// <summary>
    /// Once per province: goods made (by the filled jobs, with the same satisfaction, efficiency and devastation as
    /// output), people's demand before scaling, inputs wanted, carriers, and the harvest's food; summed per market.
    /// </summary>
    void Gather(MarketWork w)
    {
        var ms = State.Markets!;
        var net = Net();
        int ng = w.Goods, nc = Data.PopClasses.Count;
        Array.Clear(w.Qbase); Array.Clear(w.QinBy); Array.Clear(w.InputNeed); Array.Clear(w.RawDemand);
        Array.Clear(w.LandCap); Array.Clear(w.SeaCap); Array.Clear(w.FoodNeed); Array.Clear(w.FoodHarvest);
        var demand = new double[nc * ng];
        for (int c = 0; c < nc; c++)
            foreach (var (id, v) in Data.PopClasses[c].Demand)
            {
                int g = Data.MarketGoods.IndexOf(id);
                if (g >= 0) demand[c * ng + g] = v;
            }
        Span<double> size = stackalloc double[nc];
        Span<double> sat = stackalloc double[nc];
        for (int p = 0; p < Map.Count; p++)
        {
            int m = ms.ProvinceMarket[p];
            if (m < 0) continue;
            var ps = State.Provinces[p];
            if (ps.Pops.Count == 0) continue;
            size.Clear(); sat.Clear();
            foreach (var grp in ps.Pops) { size[grp.Class] += grp.Size; sat[grp.Class] += grp.Satisfaction * grp.Size; }
            double pop = 0;
            for (int c = 0; c < nc; c++)
            {
                if (size[c] <= 0) continue;
                pop += size[c];
                sat[c] = D.OutputSatisfactionBase + sat[c] / size[c];
                for (int g = 0; g < ng; g++) w.RawDemand[m * ng + g] += size[c] * demand[c * ng + g];
            }
            w.FoodNeed[m] += pop * D.FoodNormalRation;
            w.FoodHarvest[m] += ps.Harvested;
            if (net.Port[m] >= 0 && Map.Provinces[p].Coastal) w.SeaCap[m] += pop * D.PortLoadsPerPop;

            var j = Jobs(p);
            double eff = double.NaN;
            foreach (var f in j.Fills)
            {
                var slot = j.Slots[f.Slot];
                var t = slot.Trade;
                if (t != null && t.Carries != 0)
                {
                    if (t.Carries == 1) w.LandCap[m] += f.Workers * t.Loads; else w.SeaCap[m] += f.Workers * t.Loads;
                }
                if (slot.Good < 0 || slot.Food > 0) continue;
                if (double.IsNaN(eff)) eff = Math.Max(0, 1 + ProvinceMod(p, ModKeys.ProductionEfficiency) + DevastationOutputFactor(p) - 1);
                double u = f.Workers * slot.Output * sat[f.Class] * eff;
                if (t != null && t.Input >= 0)
                {
                    w.InputNeed[m * ng + t.Input] += u * t.InputPerUnit;
                    w.QinBy[(m * ng + slot.Good) * ng + t.Input] += u;
                }
                else w.Qbase[m * ng + slot.Good] += u;
            }
        }
        for (int m = 0; m < ms.List.Count; m++)
        {
            var town = State.Provinces[ms.List[m].Town];
            w.Country[m] = town.Controller;
            w.Besieged[m] = town.SiegeBy >= 0;
        }
    }

    void ScaleDemand(MarketWork w)
    {
        var ms = State.Markets!;
        int ng = w.Goods;
        for (int i = 0; i < w.Dn.Length; i++) w.Dn[i] = w.RawDemand[i] * ms.DemandScale[i % ng] + w.InputNeed[i];
    }

    /// <summary>Normal availability: a month's demand plus normal stock (food: what feeds the people to the harvest).</summary>
    double Norm(MarketWork w, int m, int g)
    {
        if (Data.MarketGoods[g].Food) return w.FoodNeed[m] * MonthsToHarvest(Date.Month) / 12.0;
        return w.Dn[m * w.Goods + g] * (1 + Data.MarketGoods[g].Cover);
    }

    /// <summary>One month of the markets: goods arrive, are made, traded along the links, priced and consumed.</summary>
    void Step(MarketWork w, bool money, bool food)
    {
        var ms = State.Markets!;
        var net = Net();
        int nm = ms.List.Count, ng = w.Goods, fg = FoodGood;
        // Arrivals and what is made this month.
        for (int m = 0; m < nm; m++)
        {
            var mk = ms.List[m];
            mk.Margin = mk.Tolls = 0;
            for (int g = 0; g < ng; g++)
            {
                int i = m * ng + g;
                double q = w.Qbase[i];
                for (int k = 0; k < ng; k++)
                {
                    double v = w.QinBy[i * ng + k];
                    if (v > 0) q += v * mk.Met[k];
                }
                w.Q[i] = q;
                if (g == fg)
                {
                    if (mk.Arriving[g] > 0) DeliverFood(net, m, mk.Arriving[g]);
                    mk.Arriving[g] = 0;
                    w.A[i] = FoodIn(net, m);
                }
                else
                {
                    mk.Stock[g] += mk.Arriving[g];
                    mk.Arriving[g] = 0;
                    w.A[i] = mk.Stock[g] + q;
                }
                w.E[i] = w.A[i];
                mk.Exports[g] = mk.Imports[g] = 0;
            }
            w.LandUsed[m] = w.SeaUsed[m] = 0;
        }
        if (money)
            foreach (var c in State.Countries)
                if (c.Trade != null) { c.Trade.Customs = c.Trade.Tolls = 0; Array.Clear(c.Trade.CustomsByGood); }
        ms.Flows.Clear();
        Array.Fill(w.FlowAt, -1);

        // Trade: passes over the links in fixed order, alternating direction.
        var links = net.Links;
        for (int pass = 0; pass < D.MarketFlowPasses; pass++)
        {
            bool forward = pass % 2 == 0;
            for (int k = 0; k < links.Length; k++)
            {
                int li = forward ? k : links.Length - 1 - k;
                var l = links[li];
                if (w.Besieged[l.A] || w.Besieged[l.B] || AtWar(w.Country[l.A], w.Country[l.B])) continue;
                for (int g = 0; g < ng; g++)
                {
                    if (g == fg && !food) continue;
                    if (!TryFlow(w, l, li, l.A, l.B, g, money)) TryFlow(w, l, li, l.B, l.A, g, money);
                }
            }
        }

        // Prices, consumption and stocks.
        for (int m = 0; m < nm; m++)
        {
            var mk = ms.List[m];
            for (int g = 0; g < ng; g++)
            {
                int i = m * ng + g;
                var def = Data.MarketGoods[g];
                double a = g == fg ? FoodIn(net, m) : w.A[i];
                double norm = Norm(w, m, g);
                double price = PriceAt(g, a, norm);
                mk.Price[g] = price;
                mk.Avail[g] = a;
                if (g == fg)
                {
                    mk.Supply[g] = w.FoodHarvest[m] / 12;
                    mk.Demand[g] = w.FoodNeed[m] / 12;
                    mk.Consumed[g] = mk.Spoiled[g] = 0;
                    mk.Met[g] = 1;
                    continue;
                }
                double d = w.Dn[i];
                double eat = Math.Min(a, d * Math.Pow(price, -def.Elasticity));
                double rest = a - eat;
                double spoil = rest * def.Spoilage;
                mk.Supply[g] = w.Q[i];
                mk.Demand[g] = d;
                mk.Consumed[g] = eat;
                mk.Spoiled[g] = spoil;
                mk.Stock[g] = Math.Max(0, rest - spoil);
                mk.Met[g] = d > 0 ? Math.Min(1, eat / d) : 1;
            }
            mk.LandCapacity = w.LandCap[m];
            mk.SeaCapacity = w.SeaCap[m];
            mk.LandUsed = w.LandUsed[m];
            mk.SeaUsed = w.SeaUsed[m];
        }
    }

    double FoodIn(MarketNet net, int m)
    {
        double s = 0;
        foreach (int p in net.ProvincesOf[m]) s += State.Provinces[p].Food;
        return s;
    }

    /// <summary>
    /// Tries to move good g from market a to b along link l: if the price at b beats the landed cost, move half the
    /// quantity that would close the gap (linearised with both ends' elasticities), within the carriers' spare loads
    /// and half of what a has. Returns true if goods moved.
    /// </summary>
    bool TryFlow(MarketWork w, MarketLink l, int li, int a, int b, int g, bool money)
    {
        int ng = w.Goods, ia = a * ng + g, ib = b * ng + g;
        double aPhys = w.A[ia];
        if (aPhys <= 1e-9) return false;
        double na = Norm(w, a, g), nb = Norm(w, b, g);
        if (nb <= 0) return false;
        int ca = w.Country[a], cb = w.Country[b];
        if (Blocked(ca, cb, a, g)) return false;
        var ms = State.Markets!;
        double pa = PriceAt(g, w.E[ia], na), pb = PriceAt(g, w.E[ib], nb);
        double toll = ms.List[a].Toll;
        var (dOut, dIn) = Duties(ca, cb, a, g);
        double carriage = Carriage(l, g);
        double m = 1 + toll + dOut + dIn;
        double landed = pa * m + carriage;
        if (pb <= landed * (1 + 1e-9) + 1e-12) return false;

        var (pmin, pmax) = PriceBounds(g);
        double ea = Elasticity(g, na > 0 ? w.E[ia] / na : 2), eb = Elasticity(g, w.E[ib] / nb);
        double aEff = na > 0 ? Math.Min(w.E[ia], na * Math.Pow(pmin, -ea)) : 0;
        double bEff = Math.Max(w.E[ib], nb * Math.Pow(pmax, -eb));
        double da = aEff > 0 ? pa / (ea * aEff) : 0;
        double db = pb / (eb * bEff);
        double xStar = (pb - landed) / (db + m * da);
        double x = Math.Min(0.5 * xStar, 0.5 * aPhys);
        double perUnit = LoadsPerUnit(g);
        bool bySea = l.Mode == LinkMode.Sea;
        var cap = bySea ? w.SeaCap : w.LandCap;
        var used = bySea ? w.SeaUsed : w.LandUsed;
        double spare = Math.Max(0, cap[a] - used[a]) + Math.Max(0, cap[b] - used[b]);
        if (perUnit > 0) x = Math.Min(x, spare / perUnit);
        if (x <= 1e-9 || x * Math.Max(1e-9, perUnit) < 1e-9) return false;

        // Move the goods: they leave now and arrive next month.
        double loads = x * perUnit;
        double fromA = Math.Min(loads, Math.Max(0, cap[a] - used[a]));
        used[a] += fromA;
        used[b] += loads - fromA;
        w.A[ia] -= x;
        w.E[ia] -= x;
        w.E[ib] += x;
        var mkA = ms.List[a];
        var mkB = ms.List[b];
        if (g == FoodGood) DrawFood(Net(), a, x);
        mkB.Arriving[g] += x;
        mkA.Exports[g] += x;
        mkB.Imports[g] += x;

        // Money: tolls to the town's holder, customs to the crowns, the margin to the importing town (or the staple).
        double uv = UnitValue(g);
        double value = x * pa * uv;
        double tollPaid = value * toll, outPaid = value * dOut, inPaid = value * dIn;
        double margin = D.MarketMarginShare * (pb - landed) * x * uv;
        if (money)
        {
            mkA.Tolls += tollPaid;
            int tr = TollReceiver(mkA.Town);
            if (tr >= 0) TradeOf(tr).Tolls += tollPaid;
            if (ca >= 0 && outPaid > 0) { var t = TradeOf(ca); t.Customs += outPaid; t.CustomsByGood[g] += outPaid; }
            if (cb >= 0 && inPaid > 0) { var t = TradeOf(cb); t.Customs += inPaid; t.CustomsByGood[g] += inPaid; }
            bool stapleExport = ca != cb && ca >= 0 && TradeOf(ca).Staple[g] == mkA.Town;
            (stapleExport ? mkA : mkB).Margin += margin;
        }
        int key = (li * ng + g) * 2 + (a == l.A ? 0 : 1);
        int fi = w.FlowAt[key];
        if (fi < 0)
        {
            w.FlowAt[key] = ms.Flows.Count;
            ms.Flows.Add(new LinkFlow
            {
                Link = li, From = a, To = b, Good = g, Amount = x, PriceFrom = pa, PriceTo = pb, Carriage = carriage,
                Toll = toll, DutyOut = dOut, DutyIn = dIn, Value = value, Margin = margin, TollPaid = tollPaid,
                CustomsOut = outPaid, CustomsIn = inPaid,
            });
        }
        else
        {
            var f = ms.Flows[fi];
            f.Amount += x; f.Value += value; f.Margin += margin; f.TollPaid += tollPaid; f.CustomsOut += outPaid; f.CustomsIn += inPaid;
        }
        return true;
    }

    /// <summary>Whether goods may not leave market a (of country ca) for a market of country cb: embargo, grain ban, staple.</summary>
    bool Blocked(int ca, int cb, int a, int g)
    {
        if (ca == cb || ca < 0) return false;
        var t = State.Countries[ca].Trade;
        if (g == FoodGood && State.Countries[ca].GrainExportBan) return true;
        if (t == null) return false;
        foreach (var e in t.Embargoes)
            if (e.Target == cb && (e.Goods >> g & 1) != 0) return true;
        int staple = g < t.Staple.Length ? t.Staple[g] : -1;
        return staple >= 0 && staple != State.Markets!.List[a].Town;
    }

    /// <summary>Export and import duty rates actually collected on a flow from a (country ca) to country cb: outside a staple, smuggling takes a share.</summary>
    (double Out, double In) Duties(int ca, int cb, int a, int g)
    {
        if (ca == cb) return (0, 0);
        double dOut = 0, dIn = 0;
        if (ca >= 0 && State.Countries[ca].Trade is { } ta && g < ta.ExportDuty.Length)
        {
            bool staple = ta.Staple[g] >= 0 && ta.Staple[g] == State.Markets!.List[a].Town;
            dOut = ta.ExportDuty[g] * (staple ? 1 : 1 - D.CustomsSmuggling);
        }
        if (cb >= 0 && State.Countries[cb].Trade is { } tb && g < tb.ImportDuty.Length)
            dIn = tb.ImportDuty[g] * (1 - D.CustomsSmuggling);
        return (dOut, dIn);
    }

    /// <summary>Food leaves from the market's provinces with most to spare (above the market's mean food per need).</summary>
    void DrawFood(MarketNet net, int m, double x)
    {
        var provs = net.ProvincesOf[m];
        double food = 0, need = 0;
        foreach (int p in provs) { food += State.Provinces[p].Food; need += FoodNeed(p); }
        if (food <= 0) return;
        x = Math.Min(x, food);
        double mean = need > 0 ? food / need : 0, excess = 0;
        foreach (int p in provs) excess += Math.Max(0, State.Provinces[p].Food - mean * FoodNeed(p));
        double fromExcess = Math.Min(x, excess), rest = x - fromExcess;
        double left = food - fromExcess;
        foreach (int p in provs)
        {
            var ps = State.Provinces[p];
            double take = excess > 0 ? fromExcess * Math.Max(0, ps.Food - mean * FoodNeed(p)) / excess : 0;
            double after = ps.Food - take;
            if (rest > 0 && left > 0) take += rest * after / left;
            take = Math.Min(take, ps.Food);
            ps.Food -= take;
            ps.FoodTrade -= take;
        }
    }

    /// <summary>Food arriving goes to the market's provinces furthest below its mean food per need.</summary>
    void DeliverFood(MarketNet net, int m, double x)
    {
        var provs = net.ProvincesOf[m];
        double food = x, need = 0;
        foreach (int p in provs) { food += State.Provinces[p].Food; need += FoodNeed(p); }
        if (need <= 0)
        {
            // Nobody lives here to eat it: it waits in the town.
            var town = State.Provinces[State.Markets!.List[m].Town];
            town.Food += x;
            town.FoodTrade += x;
            return;
        }
        double mean = food / need, deficit = 0;
        foreach (int p in provs) deficit += Math.Max(0, mean * FoodNeed(p) - State.Provinces[p].Food);
        foreach (int p in provs)
        {
            var ps = State.Provinces[p];
            double give = deficit > 0 ? x * Math.Max(0, mean * FoodNeed(p) - ps.Food) / deficit : x * FoodNeed(p) / need;
            ps.Food += give;
            ps.FoodTrade += give;
        }
    }

    /// <summary>Whether the harvest's food trade between two provinces stays (with markets on, only inside one market).</summary>
    bool SameMarket(int a, int b) => MarketOf(a) == MarketOf(b);
}
