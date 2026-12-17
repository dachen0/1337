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

    /// <summary>
    /// Share of the town price a province's producers keep after carting to the town, against the average producer's at
    /// the start (the base price is the average farm-gate price, so a new game starts at fixed-price output).
    /// </summary>
    public double GateFactor(int p, int g)
    {
        var ms = State.Markets;
        double mean = ms != null && g < ms.AccessMean.Length ? ms.AccessMean[g] : 0;
        return (1 - Access(p, g)) / (1 - Math.Min(D.AccessMax, mean));
    }

    /// <summary>Price index (1 = base) a province's producers get for a good: the market price less carriage to the town.</summary>
    public double FarmGatePrice(int p, int g, Breakdown? b = null)
    {
        int m = MarketOf(p);
        var mk = Market(m);
        if (mk == null) { b?.Base("No market: base price", 1); return 1; }
        double price = mk.Price[g], access = Access(p, g), mean = State.Markets!.AccessMean.Length > g ? State.Markets.AccessMean[g] : 0;
        double gate = GateFactor(p, g);
        b?.Base($"Price in {ProvinceName(mk.Town)}", price);
        if (access > 0 || mean > 0)
            b?.Pct($"Carting to town ({Breakdown.Num(DaysToMarket(p), 1)} days, {Breakdown.Num(access * 100, 0)}% of the price) " +
                   $"against the average producer's ({Breakdown.Num(mean * 100, 0)}%)", gate - 1);
        return price * gate;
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
        double price = mk.Price[slot.Good] * GateFactor(p, slot.Good);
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
        // Epidemics round two, stage 4: ships held in quarantine pay no duty (DiseaseControls.cs ControlTradeShare).
        double q = ControlTradeShare(c);
        if (q < 1) b?.Note($"      less the quarantine: ×{Breakdown.Num(q, 2)}");
        return t.Customs * q;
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

    /// <summary>Per good, for the monthly loops: price bounds, and the availability ratios at which they bind.</summary>
    sealed class GoodConst
    {
        public bool Food;
        public double Elasticity, Min, Max, RatioAtMin, RatioAtMax, Loads, UnitValue;
    }

    GoodConst[]? goodConst;

    GoodConst[] Goods()
    {
        if (goodConst != null) return goodConst;
        var r = new GoodConst[Data.MarketGoods.Count];
        for (int g = 0; g < r.Length; g++)
        {
            var def = Data.MarketGoods[g];
            var c = new GoodConst { Food = def.Food, Elasticity = def.Elasticity, Loads = LoadsPerUnit(g), UnitValue = UnitValue(g) };
            if (def.Food)
            {
                c.Min = D.FoodPriceMin; c.Max = D.FoodPriceMax;
                c.RatioAtMin = Math.Pow(c.Min, -D.FoodSurplusElasticity);
                c.RatioAtMax = Math.Pow(c.Max, -D.FoodPriceElasticity);
            }
            else
            {
                c.Min = D.MarketPriceMin; c.Max = D.MarketPriceMax;
                c.RatioAtMin = Math.Pow(c.Min, -def.Elasticity);
                c.RatioAtMax = Math.Pow(c.Max, -def.Elasticity);
            }
            r[g] = c;
        }
        return goodConst = r;
    }

    // ------------------------------------------------------------------ the network (derived)

    sealed class MarketNet
    {
        public MarketLink[] Links = Array.Empty<MarketLink>();
        public double[] DaysToTown = Array.Empty<double>();
        public int[] Port = Array.Empty<int>();
        public int[][] ProvincesOf = Array.Empty<int[]>();
        public int[][] LinksOf = Array.Empty<int[]>();
        /// <summary>Per link × good: carriage per unit as a share of the base price.</summary>
        public double[] Carry = Array.Empty<double>();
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

    /// <summary>
    /// Multi-source cheapest carriage from the towns over land (and rivers): distance and nearest town per province.
    /// With <paramref name="dist"/> and <paramref name="from"/> given, adds the towns to an earlier search (provinces
    /// keep their town unless a new one is cheaper); beyond <paramref name="radius"/> nothing is updated.
    /// </summary>
    (double[] Dist, int[] From) TownDistances(IReadOnlyList<int> towns, double radius = double.PositiveInfinity, double[]? dist = null, int[]? from = null)
    {
        EnsureEdges();
        int n = Map.Count;
        if (dist == null) { dist = new double[n]; Array.Fill(dist, double.PositiveInfinity); }
        if (from == null) { from = new int[n]; Array.Fill(from, -1); }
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
                if (!IsPortProvince(p) || !PassagePeopled(p)) continue; // with sea passages a port needs people (SeaPassages.cs)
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
                    A = mu, B = mv, Mode = edgeRiver![u][k] ? LinkMode.River : LinkMode.Land, CostDays = cost,
                    Km = Map.CenterDistance(towns[mu], towns[mv]) * D.CampaignKmPerPixel,
                };
            }
        }
        // Days and mode of each land link: walking the cheapest path back is costly; estimate raw days from the cost.
        // A river link crosses the border on a navigable river, or costs well below the straight-line days.
        foreach (var l in land.Values)
        {
            double straight = l.Km / Math.Max(1e-6, D.MovePixelsPerDay * D.CampaignKmPerPixel);
            l.Days = Math.Max(l.CostDays, straight);
            if (D.RiverCostPerDay < D.LandCostPerDay && l.CostDays < 0.75 * straight) l.Mode = LinkMode.River;
        }

        // Sea links: with sea passages (SeaPassages.cs), the passages the ports' peoples can sail; else from each port,
        // over sea zones up to sea_link_zones crossings, to other markets' ports.
        var sea = new Dictionary<long, MarketLink>();
        if (SeaPassagesOn) SeaLinksFromPassages(ms, net.Port, net.DaysToTown, land.Values, sea);
        else if (D.SeaLinkZones > 0)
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
        int ng = Data.MarketGoods.Count;
        net.Carry = new double[net.Links.Length * ng];
        for (int i = 0; i < net.Links.Length; i++)
            for (int g = 0; g < ng; g++) net.Carry[i * ng + g] = Carriage(net.Links[i], g);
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
        if (UrbanOn) return UrbanPeople(p); // towns (Urban.cs): the town record's people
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
        var scratch = new int[n];
        foreach (var (_, p) in candidates)
        {
            if (near[p] < D.MarketMinDays) continue;
            towns.Add(p);
            TownDistances(new[] { p }, radius, near, scratch);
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
            TownDistances(new[] { p }, radius, near, scratch);
        }
        // Every land province joins its cheapest town; land no town reaches (islands) makes its own, largest first.
        var (dist, from) = TownDistances(towns);
        var unreached = new List<(double S, int P)>();
        for (int p = 0; p < n; p++)
            if (!Map.Provinces[p].Sea && from[p] < 0) unreached.Add((TownSize(p), p));
        unreached.Sort((a, b) => a.S != b.S ? b.S.CompareTo(a.S) : a.P.CompareTo(b.P));
        foreach (var (_, p) in unreached)
        {
            if (from[p] >= 0) continue;
            towns.Add(p);
            TownDistances(new[] { p }, double.PositiveInfinity, dist, from);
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
        ms.AccessMean = new double[ng];
        for (int g = 0; g < ng; g++)
        {
            double made = 0, lost = 0;
            for (int m = 0; m < nm; m++)
            {
                made += w.Qbase[m * ng + g];
                for (int i = 0; i < ng; i++) made += w.QinBy[(m * ng + g) * ng + i];
                lost += w.AccessSum[m * ng + g];
            }
            ms.AccessMean[g] = made > 0 ? lost / made : 0;
        }
        for (int m = 0; m < nm; m++)
            for (int g = 0; g < ng; g++)
                if (!Data.MarketGoods[g].Food) ms.List[m].Stock[g] = w.Dn[m * ng + g] * Data.MarketGoods[g].Cover;
        w.FoodMonth = Date.Month % 12 + 1; // as the harvest's start: food to last from next month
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
        /// <summary>Goods physically here (A) and expected after this month's flows (E: counts goods on the way here).</summary>
        public double[] A = Array.Empty<double>(), E = Array.Empty<double>();
        /// <summary>Normal availability, and the price at E (kept current as goods move).</summary>
        public double[] Norm = Array.Empty<double>(), Pc = Array.Empty<double>();
        /// <summary>Output-weighted carriage share to the town (for the start's farm-gate base).</summary>
        public double[] AccessSum = Array.Empty<double>();
        // Per market.
        public double[] LandCap = Array.Empty<double>(), SeaCap = Array.Empty<double>(), LandUsed = Array.Empty<double>(), SeaUsed = Array.Empty<double>();
        public double[] FoodNeed = Array.Empty<double>(), FoodHarvest = Array.Empty<double>(), FoodOut = Array.Empty<double>();
        /// <summary>Per province: food needed in a year (thousands of rations).</summary>
        public double[] ProvNeed = Array.Empty<double>();
        public int[] Country = Array.Empty<int>();
        public bool[] Besieged = Array.Empty<bool>();
        /// <summary>The month whose count of months to the harvest the food in hand must last (each province's harvest month).</summary>
        public int FoodMonth = 1;
        /// <summary>
        /// Per province: food it should hold now to last to its harvest (0 in its harvest month: the old year's food is
        /// gone and the new comes in after the markets). Per market: the sum (the food price's normal); and whether
        /// most of it is harvesting this month, when the food price waits for the new harvest and food does not trade.
        /// </summary>
        public double[] ProvHold = Array.Empty<double>(), FoodNorm = Array.Empty<double>();
        public bool[] FoodWait = Array.Empty<bool>();
        // Per link: open this month, and food moved this month; per link × good × direction: index of this month's flow record, or -1.
        public bool[] Open = Array.Empty<bool>();
        public double[] FoodUsed = Array.Empty<double>();
        public int[] FlowAt = Array.Empty<int>();
        /// <summary>Per link × good × direction: last month's amount (merchants keep a profitable trade going).</summary>
        public double[] LastX = Array.Empty<double>();
    }

    MarketWork? marketWork;

    MarketWork Work()
    {
        var ms = State.Markets!;
        int nm = ms.List.Count, ng = Data.MarketGoods.Count;
        var w = marketWork;
        if (w == null || w.Markets != nm || w.Goods != ng)
        {
            int k = nm * ng;
            w = new MarketWork
            {
                Markets = nm, Goods = ng,
                Qbase = new double[k], QinBy = new double[k * ng], InputNeed = new double[k], RawDemand = new double[k],
                Dn = new double[k], Q = new double[k], A = new double[k], E = new double[k], Norm = new double[k], Pc = new double[k],
                AccessSum = new double[k],
                LandCap = new double[nm], SeaCap = new double[nm], LandUsed = new double[nm], SeaUsed = new double[nm],
                FoodNeed = new double[nm], FoodHarvest = new double[nm], FoodOut = new double[nm], Country = new int[nm], Besieged = new bool[nm],
                ProvNeed = new double[Map.Count],
            };
            marketWork = w;
        }
        int links = Net().Links.Length;
        if (w.Open.Length != links) { w.Open = new bool[links]; w.FoodUsed = new double[links]; }
        if (w.FlowAt.Length != links * ng * 2) { w.FlowAt = new int[links * ng * 2]; w.LastX = new double[links * ng * 2]; }
        return w;
    }

    /// <summary>Flow records of past months, reused for this month's (derived, never saved).</summary>
    readonly List<LinkFlow> flowPool = new();

    internal void MonthlyMarkets()
    {
        if (!D.MarketsEnabled) return;
        if (State.Markets == null) InitMarkets();
        else if (Date.Month == 1 && Date.Year - State.Markets.FormedYear >= Math.Max(1, D.MarketReformYears)) FormMarkets();
        var w = Work();
        Run("  markets_gather", () => { Gather(w); ScaleDemand(w); });
        w.FoodMonth = Date.Month;
        Run("  markets_trade", () => Step(w, money: true, food: FoodGood >= 0));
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
        Array.Clear(w.Qbase); Array.Clear(w.QinBy); Array.Clear(w.InputNeed); Array.Clear(w.RawDemand); Array.Clear(w.AccessSum);
        Array.Clear(w.LandCap); Array.Clear(w.SeaCap); Array.Clear(w.FoodNeed); Array.Clear(w.FoodHarvest);
        var demand = classDemand ??= ClassDemand();
        Span<double> size = stackalloc double[nc];
        Span<double> sat = stackalloc double[nc];
        double landCost = D.LandCostPerDay, accessMax = D.AccessMax;
        for (int p = 0; p < Map.Count; p++)
        {
            int m = ms.ProvinceMarket[p];
            if (m < 0) continue;
            var ps = State.Provinces[p];
            w.ProvNeed[p] = 0;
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
            w.ProvNeed[p] = pop * D.FoodNormalRation;
            w.FoodNeed[m] += w.ProvNeed[p];
            w.FoodHarvest[m] += ps.Harvested; // a meant lag: in a harvest month this is last year's (markets runs before the harvest), read only as the supply shown, and that month the price waits (FoodWait)
            // The sea (Sea.cs): ships held by the crown, piracy and blockade cut the coast's sea carrying capacity.
            double seaCut = Map.Provinces[p].Coastal ? SeaCapacityFactor(p) : 1;
            if (net.Port[m] >= 0 && Map.Provinces[p].Coastal) w.SeaCap[m] += pop * D.PortLoadsPerPop * seaCut;

            var j = Jobs(p);
            double eff = double.NaN, days = net.DaysToTown[p], lf = LandFactorOf(p, j); // wages: land output per hand (Wages.cs)
            foreach (var f in j.Fills)
            {
                var slot = j.Slots[f.Slot];
                var t = slot.Trade;
                if (t != null && t.Carries != 0)
                {
                    if (t.Carries == 1) w.LandCap[m] += f.Workers * t.Loads; else w.SeaCap[m] += f.Workers * t.Loads * seaCut;
                }
                if (slot.Good < 0 || slot.Food > 0) continue;
                if (double.IsNaN(eff)) eff = Math.Max(0, 1 + ProvinceMod(p, ModKeys.ProductionEfficiency) + DevastationOutputFactor(p) - 1);
                double u = f.Workers * slot.Output * OutputSat(p, slot, sat[f.Class]) * eff * (slot.Origin == JobOrigin.Land ? lf * HerdGoodsFactor(p, slot) : 1); // production: land output without satisfaction or efficiency; P5a: the herd's goods (ProductionHerds.cs)
                int i = m * ng + slot.Good;
                if (t != null && t.Input >= 0)
                {
                    w.InputNeed[m * ng + t.Input] += u * t.InputPerUnit;
                    w.QinBy[i * ng + t.Input] += u;
                }
                else w.Qbase[i] += u;
                w.AccessSum[i] += u * Math.Min(accessMax, Data.MarketGoods[slot.Good].Bulk * landCost * days);
            }
        }
        for (int m = 0; m < ms.List.Count; m++)
        {
            var town = State.Provinces[ms.List[m].Town];
            w.Country[m] = town.Controller;
            w.Besieged[m] = town.SiegeBy >= 0;
            w.SeaCap[m] = SeaCapacity(m, w.SeaCap[m]);
        }
    }

    /// <summary>
    /// A market's sea carrying capacity this month (loads): <paramref name="shipping"/> is what Gather summed, the
    /// ships of its coastal people (port_loads_per_pop) and its sea carriers (docks). The one place the capacity is set:
    /// anything that takes ships off the sea (arrests, blockade, piracy) multiplies it here.
    /// </summary>
    double SeaCapacity(int m, double shipping) => shipping;

    double[]? classDemand;

    double[] ClassDemand()
    {
        int ng = Data.MarketGoods.Count, nc = Data.PopClasses.Count;
        var demand = new double[nc * ng];
        for (int c = 0; c < nc; c++)
            foreach (var (id, v) in Data.PopClasses[c].Demand)
            {
                int g = Data.MarketGoods.IndexOf(id);
                if (g >= 0) demand[c * ng + g] = v;
            }
        return demand;
    }

    void ScaleDemand(MarketWork w)
    {
        var ms = State.Markets!;
        int ng = w.Goods;
        for (int i = 0; i < w.Dn.Length; i++) w.Dn[i] = w.RawDemand[i] * ms.DemandScale[i % ng] + w.InputNeed[i];
    }

    /// <summary>One month of the markets: goods arrive, are made, traded along the links, priced and consumed.</summary>
    void Step(MarketWork w, bool money, bool food)
    {
        var ms = State.Markets!;
        var net = Net();
        int nm = ms.List.Count, ng = w.Goods, fg = FoodGood;
        if (fg >= 0)
        {
            // Food to last each province to its own harvest (harvest months differ by climate).
            if (w.FoodNorm.Length != nm) { w.FoodNorm = new double[nm]; w.FoodWait = new bool[nm]; }
            if (w.ProvHold.Length != w.ProvNeed.Length) w.ProvHold = new double[w.ProvNeed.Length];
            for (int m = 0; m < nm; m++)
            {
                double n = 0, all = 0, harvesting = 0;
                foreach (int p in net.ProvincesOf[m])
                {
                    bool now = HarvestMonth(p) == w.FoodMonth;
                    w.ProvHold[p] = now ? 0 : w.ProvNeed[p] * MonthsToHarvest(p, w.FoodMonth) / 12.0;
                    n += w.ProvHold[p];
                    all += w.ProvNeed[p];
                    if (now) harvesting += w.ProvNeed[p];
                }
                w.FoodNorm[m] = n;
                w.FoodWait[m] = harvesting >= 0.5 * all;
            }
        }
        // Arrivals and what is made this month.
        for (int m = 0; m < nm; m++)
        {
            var mk = ms.List[m];
            mk.Margin = mk.Tolls = 0;
            w.FoodOut[m] = 0;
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
                    if (mk.Arriving[g] > 0) DeliverFood(w, net, m, mk.Arriving[g]);
                    mk.Arriving[g] = 0;
                    w.A[i] = FoodIn(net, m);
                    w.Norm[i] = w.FoodNorm[m];
                }
                else
                {
                    mk.Stock[g] += mk.Arriving[g];
                    mk.Arriving[g] = 0;
                    w.A[i] = mk.Stock[g] + q;
                    w.Norm[i] = w.Dn[i] * (1 + Data.MarketGoods[g].Cover);
                }
                w.E[i] = w.A[i];
                w.Pc[i] = PriceAt(g, w.E[i], w.Norm[i]);
                mk.Exports[g] = mk.Imports[g] = 0;
            }
            w.LandUsed[m] = w.SeaUsed[m] = 0;
        }
        if (money)
            foreach (var c in State.Countries)
                if (c.Trade != null) { c.Trade.Customs = c.Trade.Tolls = 0; Array.Clear(c.Trade.CustomsByGood); }
        Array.Clear(w.LastX);
        foreach (var f in ms.Flows)
        {
            int key = (f.Link * ng + f.Good) * 2 + (f.From == links0(net, f.Link) ? 0 : 1);
            if (f.Link < net.Links.Length && key < w.LastX.Length) w.LastX[key] = f.Amount;
        }
        flowPool.AddRange(ms.Flows); // last month's records are reused, not reallocated
        ms.Flows.Clear();
        FlowsVersion++; // the sea flows' index by port (DiseaseSailing.cs) is rebuilt on its next use
        InvalidateTradeTable();
        Array.Fill(w.FlowAt, -1);
        var links = net.Links;
        for (int li = 0; li < links.Length; li++)
        {
            var l = links[li];
            w.Open[li] = !w.Besieged[l.A] && !w.Besieged[l.B] && !AtWar(w.Country[l.A], w.Country[l.B]);
            w.FoodUsed[li] = 0;
        }

        // Trade: passes over the links in fixed order, alternating direction. Prices compare in silver: each market's
        // relative prices × its price level (money, Money.cs; all 1 without money).
        var lv = MoneyTradeLevels(money);
        for (int pass = 0; pass < D.MarketFlowPasses; pass++)
        {
            bool forward = pass % 2 == 0;
            for (int k = 0; k < links.Length; k++)
            {
                int li = forward ? k : links.Length - 1 - k;
                if (!w.Open[li]) continue;
                var l = links[li];
                for (int g = 0; g < ng; g++)
                {
                    if (g == fg && (!food || w.FoodWait[l.A] || w.FoodWait[l.B])) continue;
                    double carry = net.Carry[li * ng + g];
                    double pa = w.Pc[l.A * ng + g], pb = w.Pc[l.B * ng + g], rab = lv[l.A] / lv[l.B], rba = lv[l.B] / lv[l.A];
                    // Cheap test first: tolls and duties only add to the landed cost.
                    if (pb > pa * rab + carry) TryFlow(w, l, li, l.A, l.B, g, carry, money, pass == 0, rab);
                    else if (pa > pb * rba + carry) TryFlow(w, l, li, l.B, l.A, g, carry, money, pass == 0, rba);
                }
            }
        }
        if (fg >= 0)
            for (int m = 0; m < nm; m++)
                if (w.FoodOut[m] > 0) DrawFood(w, net, m, w.FoodOut[m]);

        // Prices, consumption and stocks.
        for (int m = 0; m < nm; m++)
        {
            var mk = ms.List[m];
            for (int g = 0; g < ng; g++)
            {
                int i = m * ng + g;
                var def = Data.MarketGoods[g];
                double a = w.A[i], norm = w.Norm[i];
                if (g == fg)
                {
                    // In the harvest month the food in hand is the last of the old year: the price waits for the new.
                    if (!money || !w.FoodWait[m]) { mk.Price[g] = money ? PriceAt(g, a, norm) : 1; mk.Avail[g] = a; mk.FoodNorm = norm; }
                    mk.Supply[g] = w.FoodHarvest[m] / 12;
                    mk.Demand[g] = w.FoodNeed[m] / 12;
                    mk.Consumed[g] = mk.Spoiled[g] = 0;
                    mk.Met[g] = 1;
                    continue;
                }
                double price = PriceAt(g, a, norm);
                double d = w.Dn[i];
                // Demand at the price: D·P^(−ε), which is D·(available / normal) unless the price is at a bound.
                var gc = Goods()[g];
                double ratio = norm > 0 ? a / norm : 0;
                double want = price <= gc.Min ? d * gc.RatioAtMin : price >= gc.Max ? d * gc.RatioAtMax : d * ratio;
                double eat = Math.Min(a, want);
                double rest = a - eat;
                double spoil = rest * def.Spoilage;
                mk.Price[g] = price;
                mk.Avail[g] = a;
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

    static int links0(MarketNet net, int li) => li < net.Links.Length ? net.Links[li].A : -1;

    double FoodIn(MarketNet net, int m)
    {
        double s = 0;
        foreach (int p in net.ProvincesOf[m]) s += State.Provinces[p].Food;
        return s;
    }

    /// <summary>
    /// Tries to move good g from market a to b along link l: if the price at b beats the landed cost, move half the
    /// quantity that would close the gap (linearised with both ends' elasticities), within the carriers' spare loads
    /// and half of what a has. In the first pass merchants also keep last month's trade going: they move the mean of
    /// that and the gap-closing quantity, never more than closes the gap, so a steady trade feeding a steady demand
    /// closes its gap instead of leaving half of it open. Returns true if goods moved.
    /// </summary>
    /// <param name="r">Market a's price level over b's: a's prices in b's terms (money, Money.cs; 1 without money).</param>
    bool TryFlow(MarketWork w, MarketLink l, int li, int a, int b, int g, double carriage, bool money, bool first, double r = 1)
    {
        int ng = w.Goods, ia = a * ng + g, ib = b * ng + g;
        double aPhys = w.A[ia];
        if (aPhys <= 1e-9) return false;
        double na = w.Norm[ia], nb = w.Norm[ib];
        if (nb <= 0) return false;
        int ca = w.Country[a], cb = w.Country[b];
        if (ca != cb && Blocked(ca, cb, a, g)) return false;
        var ms = State.Markets!;
        double pa = w.Pc[ia], pb = w.Pc[ib], paB = pa * r;
        double toll = ms.List[a].Toll;
        var (dOut, dIn) = Duties(ca, cb, a, g);
        double m = 1 + toll + dOut + dIn;
        double landed = paB * m + carriage;
        if (pb <= landed * (1 + 1e-9) + 1e-12) return false;

        var gc = Goods()[g];
        double ea = Elasticity(g, na > 0 ? w.E[ia] / na : 2), eb = Elasticity(g, w.E[ib] / nb);
        // Near a price bound the price barely moves with quantity: treat the stock as large there.
        double aEff = na > 0 ? Math.Min(w.E[ia], na * gc.RatioAtMin) : 0;
        double bEff = Math.Max(w.E[ib], nb * gc.RatioAtMax);
        double da = aEff > 0 ? paB / (ea * aEff) : 0;
        double db = pb / (eb * bEff);
        double xStar = (pb - landed) / (db + m * da);
        int key = (li * ng + g) * 2 + (a == l.A ? 0 : 1);
        double x = first ? Math.Min(xStar, 0.5 * (xStar + w.LastX[key])) : 0.5 * xStar;
        x = Math.Min(x, 0.5 * aPhys);
        double perUnit = gc.Loads;
        bool bySea = l.Mode == LinkMode.Sea;
        var cap = bySea ? w.SeaCap : w.LandCap;
        var used = bySea ? w.SeaUsed : w.LandUsed;
        double spareA = Math.Max(0, cap[a] - used[a]), spare = spareA + Math.Max(0, cap[b] - used[b]);
        if (perUnit > 0) x = Math.Min(x, spare / perUnit);
        if (g == FoodGood)
        {
            // Grain is bulky and few carts and boats carry it between regions: a link moves at most a share of the
            // smaller end's monthly need (food_trade_land_capacity / food_trade_sea_capacity, as the harvest's routes),
            // so a regional failure is relieved over months, not traded away in one.
            double share = bySea ? D.FoodTradeSeaCapacity : D.FoodTradeLandCapacity;
            x = Math.Min(x, share * Math.Min(w.FoodNeed[a], w.FoodNeed[b]) / 12 - w.FoodUsed[li]);
        }
        double silver = tradeSettling ? TradeUnitSilver(a, b, pa * gc.UnitValue * tradeLevel[a]) : 0; // money (Money.cs): coin paid a unit; the ledger: none to or from a coinless market
        if (silver > 0) x = CoinCap(b, x, silver);
        if (x <= 1e-9) return false;
        if (g == FoodGood) w.FoodUsed[li] += x;

        // Move the goods: they leave now and arrive next month.
        double loads = x * perUnit;
        double fromA = Math.Min(loads, spareA);
        used[a] += fromA;
        used[b] += loads - fromA;
        w.A[ia] -= x;
        w.E[ia] -= x;
        w.E[ib] += x;
        w.Pc[ia] = PriceAt(g, w.E[ia], na);
        w.Pc[ib] = PriceAt(g, w.E[ib], nb);
        var mkA = ms.List[a];
        var mkB = ms.List[b];
        if (g == FoodGood) w.FoodOut[a] += x;
        mkB.Arriving[g] += x;
        mkA.Exports[g] += x;
        mkB.Imports[g] += x;

        // Money: tolls to the town's holder, customs to the crowns, the margin to the importing town (or the staple).
        double uv = gc.UnitValue;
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
            bool stapleExport = ca != cb && ca >= 0 && State.Countries[ca].Trade is { } st && st.Staple[g] == mkA.Town;
            (stapleExport ? mkA : mkB).Margin += margin;
            if (silver > 0) PayCoin(a, b, x * silver, ca, cb);
        }
        int fi = w.FlowAt[key];
        if (fi < 0)
        {
            w.FlowAt[key] = ms.Flows.Count;
            LinkFlow f;
            if (flowPool.Count > 0) { f = flowPool[^1]; flowPool.RemoveAt(flowPool.Count - 1); } else f = new LinkFlow();
            f.Link = li; f.From = a; f.To = b; f.FromCountry = ca; f.ToCountry = cb; f.Good = g; f.Amount = x; f.PriceFrom = paB; f.PriceTo = pb;
            f.Carriage = carriage; f.Toll = toll; f.DutyOut = dOut; f.DutyIn = dIn; f.Value = value; f.Margin = margin; f.TollPaid = tollPaid;
            f.CustomsOut = outPaid; f.CustomsIn = inPaid;
            ms.Flows.Add(f);
        }
        else
        {
            // A later pass: the record keeps the first pass's prices (the gap that started the trade).
            var f = ms.Flows[fi];
            f.Amount += x; f.Value += value; f.Margin += margin; f.TollPaid += tollPaid; f.CustomsOut += outPaid; f.CustomsIn += inPaid;
        }
        return true;
    }

    /// <summary>Whether goods may not leave market a (of country ca) for a market of country cb: embargo, grain ban, staple.</summary>
    bool Blocked(int ca, int cb, int a, int g)
    {
        if (ca == cb || ca < 0) return false;
        if (g == FoodGood && State.Countries[ca].GrainExportBan) return true;
        var t = State.Countries[ca].Trade;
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
        if (ca >= 0 && State.Countries[ca].Trade is { } ta && g < ta.ExportDuty.Length && ta.ExportDuty[g] > 0)
        {
            bool staple = ta.Staple[g] >= 0 && ta.Staple[g] == State.Markets!.List[a].Town;
            dOut = ta.ExportDuty[g] * (staple ? 1 : 1 - D.CustomsSmuggling);
        }
        if (cb >= 0 && State.Countries[cb].Trade is { } tb && g < tb.ImportDuty.Length)
            dIn = tb.ImportDuty[g] * (1 - D.CustomsSmuggling);
        return (dOut, dIn);
    }

    /// <summary>
    /// Weights for sharing a market's food among its provinces: what each should hold now to last to its harvest, or,
    /// when none should hold any (all harvesting), a year's need.
    /// </summary>
    static double[] Hold(MarketWork w, int[] provs)
    {
        if (w.ProvHold.Length != w.ProvNeed.Length) return w.ProvNeed;
        foreach (int p in provs) if (w.ProvHold[p] > 0) return w.ProvHold;
        return w.ProvNeed;
    }

    /// <summary>Food leaves from the market's provinces with most to spare (above the market's mean food per need).</summary>
    void DrawFood(MarketWork w, MarketNet net, int m, double x)
    {
        var provs = net.ProvincesOf[m];
        var need_ = Hold(w, provs);
        double food = 0, need = 0;
        foreach (int p in provs) { food += State.Provinces[p].Food; need += need_[p]; }
        if (food <= 0) return;
        x = Math.Min(x, food);
        double mean = need > 0 ? food / need : 0, excess = 0;
        foreach (int p in provs) excess += Math.Max(0, State.Provinces[p].Food - mean * need_[p]);
        double fromExcess = Math.Min(x, excess), rest = x - fromExcess;
        double left = food - fromExcess;
        foreach (int p in provs)
        {
            var ps = State.Provinces[p];
            double take = excess > 0 ? fromExcess * Math.Max(0, ps.Food - mean * need_[p]) / excess : 0;
            double after = ps.Food - take;
            if (rest > 0 && left > 0) take += rest * after / left;
            take = Math.Min(take, ps.Food);
            ps.Food -= take;
            ps.FoodTrade -= take;
        }
    }

    /// <summary>Food arriving goes to the market's provinces furthest below its mean food per need.</summary>
    void DeliverFood(MarketWork w, MarketNet net, int m, double x)
    {
        var provs = net.ProvincesOf[m];
        var need_ = Hold(w, provs);
        double food = x, need = 0;
        foreach (int p in provs) { food += State.Provinces[p].Food; need += need_[p]; }
        if (need <= 0)
        {
            // Nobody lives here to eat it: it waits in the town.
            var town = State.Provinces[State.Markets!.List[m].Town];
            town.Food += x;
            town.FoodTrade += x;
            return;
        }
        double mean = food / need, deficit = 0;
        foreach (int p in provs) deficit += Math.Max(0, mean * need_[p] - State.Provinces[p].Food);
        foreach (int p in provs)
        {
            var ps = State.Provinces[p];
            double give = deficit > 0 ? x * Math.Max(0, mean * need_[p] - ps.Food) / deficit : x * need_[p] / need;
            ps.Food += give;
            ps.FoodTrade += give;
        }
    }

    /// <summary>Whether the harvest's food trade between two provinces stays (with markets on, only inside one market).</summary>
    bool SameMarket(int a, int b) => MarketOf(a) == MarketOf(b);
}
