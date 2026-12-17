using Sim.Data;
using Sim.Generation;
using Sim.State;

namespace Sim;

/// <summary>
/// Harvests, food, prices and famine (docs/design/harvests.md, docs/research/harvests.md).
///
/// Once a year, in the harvest month, a spatially correlated weather field sets every province's yield; the food jobs
/// bring in the harvest (fewer hands, less food); last year's stores are released; food is traded from cheap places
/// to dear ones over land and sea; and what is left is eaten month by month until the next harvest. The ration per
/// head sets the local food price (inelastic demand, King's law) and hunger, which drives famine deaths, fewer
/// births, satisfaction and dues in arrears (Economy.cs, Jobs.cs). Nothing is scripted: famines come out of weather,
/// people per acre, stores and trade.
///
/// Food is counted in thousands of rations; one ration feeds one person for a year at subsistence.
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ helpers for other systems

    /// <summary>Local food price, 1 = normal. Campaigning: the cost of feeding armies.</summary>
    public double FoodPrice(int province) => State.Provinces[province].FoodPrice;

    /// <summary>0..1: how far people in the province go hungry (the poor first). Disease: the hungry fall ill more easily.</summary>
    public double Hunger(int province) => State.Provinces[province].Hunger;

    /// <summary>This year's yield against a normal year (weather and modifiers).</summary>
    public double HarvestFactor(int province) => State.Provinces[province].HarvestFactor;

    /// <summary>
    /// Value of a food job's output against a normal year: this year's harvest (as far as the job follows the weather)
    /// × the local food price.
    /// </summary>
    public double FoodValue(int p, double weather = 1)
    {
        var ps = State.Provinces[p];
        return Math.Max(0, 1 + weather * (ps.HarvestFactor - 1)) * ps.FoodPrice;
    }

    /// <summary>Thousands of rations the province eats in a year at the normal ration.</summary>
    public double FoodNeed(int p) => TotalPop(p) * D.FoodNormalRation;

    /// <summary>
    /// Months the province's food in hand must last, counting the given month, until its next harvest comes in
    /// (<see cref="HarvestMonth"/>: harvest_month, or by climate with geo_harvest_climate).
    /// </summary>
    public int MonthsToHarvest(int p, int month)
    {
        int m = ((HarvestMonth(p) - month) % 12 + 12) % 12;
        return m == 0 ? 12 : m;
    }

    /// <summary>
    /// Which of the province's harvests this year's weather falls on (the climate's year, begun in the last
    /// harvest_month, and the year's weather draw): 1 the coming one (the province's harvest month comes before the
    /// next step), 0 the last one gathered, -1 the last one, gathered before the game began (the start takes that year
    /// as normal: this weather did not make it). The panel's weather line reads it beside the last harvest.
    /// </summary>
    public int WeatherHarvest(int p)
    {
        int h = D.HarvestMonth, now = Date.Month;
        int since = ((now - h) % 12 + 12) % 12, at = ((HarvestMonth(p) - h) % 12 + 12) % 12;
        if (at > since) return 1;
        int year = Date.Year, month = now - (since - at);
        if (month < 1) { month += 12; year--; }
        return Sim.Date.Of(year, month, 1).Days <= Sim.Date.Parse(Data.Scenario.StartDate).Days ? -1 : 0;
    }

    /// <summary>Months the province's food in hand must still last after this month's share has been eaten (0 in the last month).</summary>
    public int MonthsLeftAfterThis(int p) => MonthsToHarvest(p, Date.Month) - 1;

    /// <summary>Yearly rations per head the province is eating now, spreading what it has to the next harvest.</summary>
    public double RationPerHead(int p) => State.Provinces[p].Ration;

    /// <summary>
    /// Price index at a yearly ration per head: (ration / normal)^(-1 / elasticity), clamped. Short of the normal
    /// ration demand is very inelastic (King's law); beyond it, surplus goes to ale and fodder (more elastic).
    /// </summary>
    public double PriceAtRation(double ration)
    {
        if (ration <= 0) return D.FoodPriceMax;
        double r = ration / D.FoodNormalRation;
        double p = Math.Pow(r, -1 / (r < 1 ? D.FoodPriceElasticity : D.FoodSurplusElasticity));
        return Math.Clamp(p, D.FoodPriceMin, D.FoodPriceMax);
    }

    /// <summary>Sets the ration being eaten now and the price and hunger that follow from it.</summary>
    void SetRation(ProvinceState ps, double ration, int p = -1)
    {
        ps.Ration = ration;
        ps.Hunger = HungerAtRation(ration);
        ps.FoodPrice = p >= 0 && ProductionGrainOn ? GrainPriceAtRation(p, ration) : PriceAtRation(ration); // production part 2 (ProductionGrain.cs): bread and the uses beyond it
    }

    /// <summary>Hunger at a yearly ration per head: 0 above <c>hunger_start</c>, 1 at <c>hunger_full</c>.</summary>
    public double HungerAtRation(double ration) =>
        Math.Clamp((D.HungerStart - ration) / Math.Max(1e-6, D.HungerStart - D.HungerFull), 0, 1);

    /// <summary>Food the province's workers bring in at a normal yield, in thousands of rations a year.</summary>
    public double NormalHarvestOf(int p, Breakdown? b = null) => Gather(p, false, b);

    /// <summary>
    /// Food from the province's filled food jobs: workers × rations per worker, times this year's yield if
    /// <paramref name="actual"/>; more per worker where the land is not full (better land, more pasture per head).
    /// </summary>
    double Gather(int p, bool actual, Breakdown? b)
    {
        var j = Jobs(p);
        double count = 0, filled = 0;
        for (int s = 0; s < j.Slots.Length; s++)
            if (j.Slots[s].Food > 0) { count += j.Slots[s].Count; filled += j.Filled[s]; }
        if (count <= 0) { b?.Note("No food jobs here"); return 0; }
        double y = State.Provinces[p].HarvestFactor;
        double sum = 0;
        double lf = LandFactorOf(p, j); // wages: more food per hand where land is plentiful (Wages.cs)
        for (int s = 0; s < j.Slots.Length; s++)
        {
            var slot = j.Slots[s];
            if (slot.Food <= 0 || j.Filled[s] <= 0) continue;
            if (slot.Origin == JobOrigin.Land && SettlementOn) continue; // settlement: land's food comes from LandFood below
            double v = j.Filled[s] * slot.Food * (actual ? Math.Max(0, 1 + slot.Weather * (y - 1)) : 1) * (slot.Origin == JobOrigin.Land ? lf : 1);
            sum += v;
            b?.Base($"{slot.Source} ({Breakdown.Num(j.Filled[s], 1)}k workers × {Breakdown.Num(slot.Food, 1)})", v);
        }
        if (SettlementOn) return sum + (ProductionCropsOn ? ProductionLandFood(p, actual, b) : LandFood(p, actual, b)); // settlement (Settlement.cs), production (Production.cs): the production function of land
        if (WagesOn)
        {
            if (lf != 1) b?.Note($"Land to spare: {Breakdown.Num(LandPerHand(p), 2)} hands per holding, ×{Breakdown.Num(lf, 2)} per hand (in the lines above)");
            return sum;
        }
        double spare = 1 - filled / count;
        if (spare > 1e-9 && D.FoodLandAbundance != 0)
            b?.Pct($"Land to spare ({Breakdown.Num(spare * 100, 0)}% of food jobs unfilled)", D.FoodLandAbundance * spare);
        return sum * (1 + D.FoodLandAbundance * spare);
    }

    /// <summary>
    /// Standard deviation of the province's yield factor: terrain × climate (<see cref="HarvestSensitivity"/>: erratic
    /// rain and short seasons with the climate layer, latitude without it).
    /// </summary>
    public double YieldVariability(int p, Breakdown? b = null)
    {
        var t = TerrainOf(p);
        // With the climate layer, terrains that stood for a climate (desert, tundra) take their swing from it instead.
        double tv = HarvestClimate && D.GeoHarvestClimateTerrains.Contains(t.Id) ? 1 : t.HarvestVariability;
        double v = D.HarvestVariability * tv;
        b?.Base("Typical year-to-year swing", D.HarvestVariability);
        if (tv != 1) b?.Pct(t.Name, tv - 1);
        var cb = b != null ? new Breakdown() : null;
        double climate = HarvestSensitivity(p, cb);
        if (cb != null)
            foreach (var l in cb.Lines)
                if (l.Kind == Breakdown.Kind.Add) b!.Pct(l.Label, l.Value);
                else if (l.Kind == Breakdown.Kind.Note) b!.Note(l.Label);
        v *= TechniqueHarvestSwing(p, b); // husbandry (Technique.cs)
        return v * climate;
    }

    /// <summary>The yield factor this year's weather gives the province (with any harvest modifiers).</summary>
    public double YieldFactor(int p, Breakdown? b = null) =>
        // An irrigated valley's harvest follows its river's flood, which the rain far upstream makes (with the climate layer).
        YieldFactorFrom(p, HarvestClimate && Irrigated(p) ? FloodSource(p) : p, b);

    /// <summary>The yield factor with the year's weather read from <paramref name="src"/> (the province, or the head of its river's flood).</summary>
    double YieldFactorFrom(int p, int src, Breakdown? b)
    {
        double z = State.Provinces[src].Weather;
        double sigma = YieldVariability(p);
        if (ClimateOn) z = ClimateWeather(p, z, sigma); // climate over time (Climate.cs): the region's year, the local weather scaled to keep the swing
        // Negative skew: z − s(z² − 1)/2 keeps the mean while making failures deeper than bumper years are high.
        double skewed = z - D.HarvestSkew * (z * z - 1) / 2;
        double y = Math.Clamp(1 + sigma * skewed, D.HarvestMin, D.HarvestMax);
        if (src != p)
            b?.Base($"Flood ({Breakdown.Signed(z, 1)} standard deviations of the rains upstream in {ProvinceName(src)}, swing {Breakdown.Num(sigma * 100, 0)}%)", y);
        else
            b?.Base($"Weather ({Breakdown.Signed(z, 1)} standard deviations, swing {Breakdown.Num(sigma * 100, 0)}%)", y);
        if (ClimateOn && b != null) ClimateNotes(p, b);
        double mod = ProvinceMod(p, ModKeys.Harvest, b);
        double waste = -Devastation(p) * D.DevastationHarvestLoss; // campaigning: burned fields, lost seed and beasts
        if (waste < 0)
        {
            mod += waste;
            b?.Pct($"Devastation {Breakdown.Num(Devastation(p) * 100, 0)}%", waste);
        }
        return Math.Max(0, y * (1 + mod));
    }

    /// <summary>Thousands of rations the province can keep in store across years.</summary>
    public double StoreCapacity(int p, Breakdown? b = null)
    {
        double share = StoreBase; // production stage P1b (ProductionBuffers.cs): the evidence's 5% with buffers on, else food_store_base
        b?.Base("Barns and households", share);
        foreach (var id in State.Provinces[p].Buildings)
            if (Data.Buildings.TryGet(id, out var bd) && bd.FoodStorage != 0)
            {
                share += bd.FoodStorage;
                b?.Add(bd.Name, bd.FoodStorage);
            }
        return Math.Max(0, share) * FoodNeed(p);
    }

    /// <summary>Share of stored food lost each year.</summary>
    public double StoreSpoilage(int p, Breakdown? b = null)
    {
        double mod = 0;
        double baseLoss = StoreSpoilageBase; // production stage P1b (ProductionBuffers.cs): a tenth with buffers on, else food_spoilage
        b?.Base("Rot, mice and damp", baseLoss);
        foreach (var id in State.Provinces[p].Buildings)
            if (Data.Buildings.TryGet(id, out var bd) && bd.FoodSpoilage != 0)
            {
                mod += bd.FoodSpoilage;
                b?.Pct(bd.Name, bd.FoodSpoilage);
            }
        return Math.Clamp(baseLoss * (1 + mod), 0, 1);
    }

    // ------------------------------------------------------------------ the food year

    /// <summary>A new game starts part-way through a normal food year: enough food in hand to reach the harvest.</summary>
    void InitHarvest()
    {
        int next = Date.Month % 12 + 1;
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            int months = next == HarvestMonth(p) ? 0 : MonthsToHarvest(p, next);
            var ps = State.Provinces[p];
            ps.Weather = 0;
            ps.HarvestFactor = 1;
            ps.FoodPrice = 1;
            ps.Hunger = 0;
            ps.Ration = D.FoodNormalRation;
            if (Map.Provinces[p].Sea) continue;
            ps.NormalHarvest = ps.Harvested = Gather(p, false, null);
            ps.Food = FoodNeed(p) * months / 12.0;
            ps.Stores = StoreCapacity(p) * 0.5;
        }
    }

    /// <summary>
    /// The weather field is drawn once a year, in harvest_month; each province brings in its harvest in its own
    /// <see cref="HarvestMonth"/> (all in harvest_month without the climate layer) with the latest draw.
    /// </summary>
    void MonthlyHarvest()
    {
        int month = Date.Month;
        if (AgriculturalYearTurns(month)) RollWeather(); // one draw a year serves both hemispheres' harvests (Geography.cs)
        bool harvest = false;
        for (int p = 0; p < Map.Count && !harvest; p++) harvest = !Map.Provinces[p].Sea && HarvestMonth(p) == month;
        if (harvest) GatherHarvest(month);
        GrainMonth(month); // production part 2 (ProductionGrain.cs): grain moved within each market, and the holders' stock at a town's harvest
        ConsumeFood();
        if (harvest) HarvestMessages(month);
    }

    /// <summary>Harvest in the provinces whose harvest month it is, stores released there, trade, and new stores put by.</summary>
    void GatherHarvest(int month)
    {
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            if (Map.Provinces[p].Sea || HarvestMonth(p) != month) continue;
            var ps = State.Provinces[p];
            ps.HarvestFactor = YieldFactor(p);
            ps.FamineDeathsLastYear = ps.FamineDeaths;
            ps.FamineDeaths = 0;
            if (ps.Pops.Count == 0)
            {
                ps.NormalHarvest = ps.Harvested = ps.Food = ps.Stores = ps.FoodTrade = 0;
                continue;
            }
            ps.NormalHarvest = Gather(p, false, null);
            ps.Harvested = Gather(p, true, null);
            ProductionHarvest(p); // production (Production.cs): the seed reserve kept from the crop
            if (FoodAcct is { } fa) { fa.Grown[p] += ps.Harvested; fa.Normal[p] += ps.NormalHarvest; fa.Spoiled[p] += ps.Stores * StoreSpoilage(p); } // counting only (FoodAccount.cs)
            WealthHarvest(p, ps.Harvested); // wealth W1 (Wealth.cs): the crop to the bands that grew it and the demesne's to the barn
            if (ProductionGrainOn) { ps.Food += ps.Harvested; ps.Stores *= 1 - StoreSpoilage(p); } // production part 2 (ProductionGrain.cs): the holders' stock stays held, less its loss
            else
            {
                ps.Food += ps.Harvested + ps.Stores * (1 - StoreSpoilage(p));
                ps.Stores = 0;
            }
        }
        TradeFood(month);
        // What is more than the normal eating to the next harvest goes into store, as far as there is room; the rest
        // is eaten, brewed and fed to animals over the year (a cheap year).
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            if (Map.Provinces[p].Sea || ProductionGrainOn) continue; // production part 2: the market's holders decide (ProductionGrain.cs)
            var ps = State.Provinces[p];
            double excess = ps.Food - FoodNeed(p) * (MonthsToHarvest(p, month) / 12.0);
            if (excess <= 0) continue;
            double put = Math.Min(excess, StoreCapacity(p) - ps.Stores);
            if (put <= 0) continue;
            ps.Stores += put;
            ps.Food -= put;
        }
        EconomyVersion++;
    }

    /// <summary>Each month people eat what they have spread over the months to the next harvest.</summary>
    void ConsumeFood()
    {
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            int months = MonthsToHarvest(p, Date.Month);
            var ps = State.Provinces[p];
            double pop = TotalPop(p);
            if (pop <= 1e-9) { ps.Hunger = 0; ps.FoodPrice = 1; ps.Ration = D.FoodNormalRation; continue; }
            double eat = ps.Food / months;
            if (FoodAcct is { } fa) fa.Eaten[p] += eat; // counting only (FoodAccount.cs)
            ps.Food -= eat;
            eat += FamineReserves(p, eat, pop); // production (Production.cs, ProductionBuffers.cs): below the famine line the hungry slaughter beasts, then eat the seed
            SetRation(ps, eat * 12 / pop, p);
        }
    }

    /// <summary>
    /// A spatially correlated weather anomaly for every province, in standard deviations: a large-scale and a regional
    /// noise field (fresh each year from the state's RNG), plus local noise, blended with last year's (persistence).
    /// </summary>
    void RollWeather()
    {
        int n = Map.Count;
        var rng = State.Rng;
        var large = new Perlin(rng.NextU64());
        var regional = new Perlin(rng.NextU64());
        double lx = rng.NextDouble() * 64, ly = rng.NextDouble() * 64, rx = rng.NextDouble() * 64, ry = rng.NextDouble() * 64;
        var a = new double[n];
        var r = new double[n];
        double ls = Math.Max(1, D.WeatherLargeScale), rs = Math.Max(1, D.WeatherRegionalScale);
        for (int p = 0; p < n; p++)
        {
            var pd = Map.Provinces[p];
            if (pd.Sea) continue;
            var (x, y) = Map.PlaneXY(p, D.CampaignKmPerPixel); // the label pixel; true km on the globe (MapData.PlaneXY)
            a[p] = large.Fbm(x / ls + lx, y / ls + ly, 2);
            r[p] = regional.Fbm(x / rs + rx, y / rs + ry, 2);
        }
        Standardise(a);
        Standardise(r);
        double wl = D.WeatherLargeWeight, wr = D.WeatherRegionalWeight, wo = D.WeatherLocalWeight;
        double norm = Math.Sqrt(wl * wl + wr * wr + wo * wo);
        if (norm <= 0) norm = 1;
        double rho = Math.Clamp(D.WeatherPersistence, 0, 0.99), fresh = Math.Sqrt(1 - rho * rho);
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            double e = (wl * a[p] + wr * r[p] + wo * rng.Gaussian()) / norm;
            var ps = State.Provinces[p];
            ps.Weather = rho * ps.Weather + fresh * e;
        }

        void Standardise(double[] v)
        {
            double s = 0, s2 = 0; int k = 0;
            for (int p = 0; p < n; p++) if (!Map.Provinces[p].Sea) { s += v[p]; s2 += v[p] * v[p]; k++; }
            if (k == 0) return;
            double mean = s / k, sd = Math.Sqrt(Math.Max(1e-12, s2 / k - mean * mean));
            for (int p = 0; p < n; p++) if (!Map.Provinces[p].Sea) v[p] = (v[p] - mean) / sd;
        }
    }

    // ------------------------------------------------------------------ trade

    /// <summary>Routes food can take: land neighbours and ports within a few sea zones of each other. Derived from the map, never saved.</summary>
    sealed class FoodRoutes
    {
        public int[] A = Array.Empty<int>(), B = Array.Empty<int>();
        public bool[] Sea = Array.Empty<bool>();
        /// <summary>(1 + cost)^(-elasticity) within a realm and across a border: the price ratio below which food moves.</summary>
        public double[] Ratio = Array.Empty<double>(), BorderRatio = Array.Empty<double>();
        public double[] Used = Array.Empty<double>();
        public int Count => A.Length;
    }

    FoodRoutes? foodRoutes;

    FoodRoutes Routes()
    {
        if (foodRoutes != null) return foodRoutes;
        var a = new List<int>(); var b = new List<int>(); var sea = new List<bool>(); var cost = new List<double>();
        // Overland: by the days it takes to cross into the neighbour (terrain, distance, straits).
        for (int p = 0; p < Map.Count; p++)
        {
            var pd = Map.Provinces[p];
            if (pd.Sea) continue;
            for (int k = 0; k < pd.Neighbors.Length; k++)
            {
                int q = pd.Neighbors[k];
                if (q <= p || Map.Provinces[q].Sea) continue;
                double days = Math.Max(1, (pd.NeighborDays[k] + Map.EdgeDays(q, p)) / 2);
                a.Add(p); b.Add(q); sea.Add(false); cost.Add(D.LandCostPerDay * days);
            }
        }
        // By sea: ports on the same or nearby sea zones; longer voyages go from port to port.
        int range = Math.Max(0, D.FoodTradeSeaRange);
        var coast = new List<int>[Map.Count];
        for (int z = 0; z < Map.Count; z++)
        {
            if (!Map.Provinces[z].Sea) continue;
            coast[z] = new List<int>();
            foreach (int q in Map.Provinces[z].Neighbors) if (!Map.Provinces[q].Sea) coast[z].Add(q);
            coast[z].Sort();
        }
        var hops = new Dictionary<long, int>();
        var dist = new int[Map.Count];
        Array.Fill(dist, -1);
        var frontier = new List<int>();
        var seen = new List<int>();
        for (int z0 = 0; z0 < Map.Count; z0++)
        {
            if (!Map.Provinces[z0].Sea) continue;
            // Breadth-first over sea zones up to the range.
            foreach (int s in seen) dist[s] = -1;
            seen.Clear();
            frontier.Clear();
            frontier.Add(z0); dist[z0] = 0; seen.Add(z0);
            for (int h = 0; h < range; h++)
            {
                var next = new List<int>();
                foreach (int z in frontier)
                    foreach (int y in Map.Provinces[z].Neighbors)
                        if (Map.Provinces[y].Sea && dist[y] < 0) { dist[y] = h + 1; seen.Add(y); next.Add(y); }
                frontier = next;
            }
            foreach (int z1 in seen)
            {
                if (z1 < z0) continue;
                int h = dist[z1];
                foreach (int p in coast[z0])
                    foreach (int q in coast[z1])
                    {
                        if (p == q) continue;
                        long key = p < q ? ((long)p << 32) | (uint)q : ((long)q << 32) | (uint)p;
                        if (!hops.TryGetValue(key, out int old) || h < old) hops[key] = h;
                    }
            }
        }
        var keys = hops.Keys.ToArray();
        Array.Sort(keys);
        foreach (long key in keys)
        {
            a.Add((int)(key >> 32)); b.Add((int)(key & 0xFFFFFFFF)); sea.Add(true);
            cost.Add(D.FoodTradeSeaBase + D.FoodTradeSeaPerZone * hops[key]);
        }
        double el = D.FoodPriceElasticity;
        var r = new FoodRoutes
        {
            A = a.ToArray(), B = b.ToArray(), Sea = sea.ToArray(),
            Ratio = cost.Select(c => Math.Pow(1 + c, -el)).ToArray(),
            BorderRatio = cost.Select(c => Math.Pow(1 + c + D.FoodTradeBorderCost, -el)).ToArray(),
            Used = new double[a.Count],
        };
        return foodRoutes = r;
    }

    /// <summary>Number of overland and sea routes food can take (for tests and statistics).</summary>
    public (int Land, int Sea) FoodRouteCount()
    {
        var r = Routes();
        int sea = 0;
        foreach (bool s in r.Sea) if (s) sea++;
        return (r.Count - sea, sea);
    }

    /// <summary>
    /// After the harvest, food moves from cheap to dear places along routes while the price gap pays the carriage
    /// (and tolls across borders): a few passes over all routes, each moving half the way to the price equilibrium
    /// of its two ends, within the route's yearly capacity. No trade between enemies or out of a country that bans it.
    /// Only routes with a harvesting end trade: with harvest months by climate the others traded at their own harvest.
    /// </summary>
    void TradeFood(int month)
    {
        var routes = Routes();
        int n = Map.Count;
        var need = new double[n];
        var before = new double[n];
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            need[p] = FoodNeed(p) * (MonthsToHarvest(p, Date.Month) / 12.0); // what must last to its next harvest
            before[p] = State.Provinces[p].Food;
        }
        Array.Clear(routes.Used);
        var prov = State.Provinces;
        for (int pass = 0; pass < D.FoodTradePasses; pass++)
        {
            bool forward = pass % 2 == 0;
            for (int i = 0; i < routes.Count; i++)
            {
                int e = forward ? i : routes.Count - 1 - i;
                int a = routes.A[e], b = routes.B[e];
                double na = need[a], nb = need[b];
                if (na <= 0 || nb <= 0) continue;
                if (HarvestMonth(a) != month && HarvestMonth(b) != month) continue; // one end harvests now
                if (MarketsCarryFood && !SameMarket(a, b)) continue; // markets: trade between markets runs monthly (Markets.cs)
                if (ProductionGrainOn) continue; // production part 2: within a market the grain moves monthly (ProductionGrain.cs)
                double cap = (routes.Sea[e] ? D.FoodTradeSeaCapacity : D.FoodTradeLandCapacity) * Math.Min(na, nb) - routes.Used[e];
                if (cap <= 1e-9) continue;
                var pa = prov[a]; var pb = prov[b];
                int ca = pa.Controller, cb = pb.Controller;
                double r = routes.Ratio[e];
                if (ca != cb)
                {
                    if (AtWar(ca, cb)) continue;
                    r = routes.BorderRatio[e];
                }
                double sa = pa.Food / na, sb = pb.Food / nb;
                ProvinceState from, to;
                double x;
                int cf, ct;
                if (sb < sa * r) { from = pa; to = pb; cf = ca; ct = cb; x = (r * sa - sb) * na * nb / (na + r * nb); }
                else if (sa < sb * r) { from = pb; to = pa; cf = cb; ct = ca; x = (r * sb - sa) * na * nb / (nb + r * na); }
                else continue;
                if (cf != ct && cf >= 0 && State.Countries[cf].GrainExportBan) continue;
                x = Math.Min(x * 0.5, cap);
                if (x <= 1e-9) continue;
                from.Food -= x;
                to.Food += x;
                routes.Used[e] += x;
            }
        }
        // The harvest's trade, for the harvesting provinces; their neighbours add what they took or gave.
        for (int p = 0; p < n; p++)
            if (!Map.Provinces[p].Sea)
            {
                if (HarvestMonth(p) == month) prov[p].FoodTrade = prov[p].Food - before[p];
                else prov[p].FoodTrade += prov[p].Food - before[p];
            }
    }

    // ------------------------------------------------------------------ messages

    void HarvestMessages(int month)
    {
        int c = State.PlayerCountry;
        if (c < 0 || c >= State.Countries.Count || !State.Countries[c].Alive) return;
        double got = 0, normal = 0;
        int failed = -1, failedCount = 0, famine = -1, famineCount = 0;
        double worst = double.MaxValue, hungriest = 0;
        foreach (int p in ProvincesOf(c))
        {
            if (HarvestMonth(p) != month) continue;
            var ps = State.Provinces[p];
            got += ps.Harvested;
            normal += ps.NormalHarvest;
            if (ps.HarvestFactor < 0.75)
            {
                failedCount++;
                if (ps.HarvestFactor < worst) { worst = ps.HarvestFactor; failed = p; }
            }
            if (ps.Hunger >= D.FamineThreshold)
            {
                famineCount++;
                if (ps.Hunger > hungriest) { hungriest = ps.Hunger; famine = p; }
            }
        }
        if (normal <= 0) return;
        double share = got / normal;
        Ledger.Set("harvest", share, c);
        int year = Date.Year;
        string where = failed >= 0 ? $"failed in {ProvinceName(failed)} ({worst * 100:F0}% of normal)" +
                                     (failedCount > 1 ? $" and {failedCount - 1} other province{(failedCount > 2 ? "s" : "")}" : "") : "";
        if (share < 0.9)
        {
            Post(MessageKind.Bad, $"Poor harvest of {year}: {share * 100:F0}% of a normal year" + (where.Length > 0 ? $"; it {where}." : "."), c);
            // A bad year is worth a line in the annals; an ordinary poor one is not.
            ChronicleTag("harvest", share < 0.75 ? Importance.Notable : Importance.Minor);
        }
        else if (failedCount > 0) Post(MessageKind.Info, $"Harvest of {year}: {share * 100:F0}% of normal across the realm, but it {where}.", c);
        else if (share > 1.12) Post(MessageKind.Good, $"Harvest of {year}: a bumper year, {share * 100:F0}% of normal.", c);
        if (famine >= 0)
        {
            var ps = State.Provinces[famine];
            Post(MessageKind.Bad, $"Famine in {ProvinceName(famine)}" + (famineCount > 1 ? $" and {famineCount - 1} other province{(famineCount > 2 ? "s" : "")}" : "") +
                                  $": food costs ×{ps.FoodPrice:F1}, the poor are starving.", c);
            ChronicleTag("famine", famineCount > 2 ? Importance.Major : Importance.Notable, new[] { famine });
        }
    }
}

/// <summary>Grain policies a crown can adopt (<see cref="SetGrainPolicyCmd"/>).</summary>
public enum GrainPolicy { ExportBan, RemitTaxes }

public sealed partial class Simulation
{
    // ------------------------------------------------------------------ grain policies

    /// <summary>What a policy does, for tooltips.</summary>
    public static string GrainPolicyEffect(GrainPolicy p) => p switch
    {
        GrainPolicy.ExportBan => "No food leaves the country after the harvest: cheaper bread at home in a dearth, but neighbours " +
                                 "who relied on our grain go hungrier, and our farmers sell for less when we have a surplus.",
        GrainPolicy.RemitTaxes => "No crown taxes from provinces in famine: people there are more content " +
                                  "(and pay their rents more readily later), but the crown loses that revenue.",
        _ => "",
    };

    /// <summary>Gold to buy a thousand rations from abroad for a province now: the local price plus the import mark-up.</summary>
    public double GrainImportCost(int p) => D.GrainGoldPerRation * Math.Max(1, State.Provinces[p].FoodPrice) * (1 + D.GrainImportPremium);

    /// <summary>Thousands of rations that would bring the province back to the normal ration until the next harvest.</summary>
    public double FoodShortfall(int p)
    {
        double wanted = FoodNeed(p) * MonthsLeftAfterThis(p) / 12.0;
        return Math.Max(0, wanted - State.Provinces[p].Food);
    }

    public string? CannotBuyGrain(int c, int p, double rations)
    {
        if (p < 0 || p >= Map.Count || Map.Provinces[p].Sea) return "No such province";
        var ps = State.Provinces[p];
        if (ps.Owner != c || ps.Controller != c) return "Must be a province we own and hold";
        if (!double.IsFinite(rations) || rations <= 0) return "Nothing to buy";
        double cost = rations * GrainImportCost(p);
        if (NoGrainSeller(p, c) is { } noSeller) return noSeller; // the ledger (MoneyLedgerBooks.cs): someone on the map must sell it
        if (State.Countries[c].Treasury < cost)
            return $"Not enough gold (need {Breakdown.Num(cost, cost >= 10 ? 0 : cost >= 1 ? 1 : 2)}, have {Breakdown.Num(State.Countries[c].Treasury, 0)})";
        return null;
    }

    CommandResult DoGrainPolicy(SetGrainPolicyCmd g)
    {
        var c = State.Countries[g.Country];
        switch (g.Policy)
        {
            case GrainPolicy.ExportBan: c.GrainExportBan = g.On; break;
            case GrainPolicy.RemitTaxes: c.RemitTaxes = g.On; break;
            default: return CommandResult.Fail("Unknown policy");
        }
        EconomyVersion++;
        return CommandResult.Done(g.Policy switch
        {
            GrainPolicy.ExportBan => g.On ? "Grain exports banned." : "Grain may be sold abroad again.",
            _ => g.On ? "Taxes will be remitted in provinces in famine." : "Taxes are collected everywhere again.",
        });
    }

    CommandResult DoBuyGrain(BuyGrainCmd g)
    {
        var why = CannotBuyGrain(g.Country, g.Province, g.Rations);
        if (why != null) return CommandResult.Fail(why);
        double cost = g.Rations * GrainImportCost(g.Province);
        PayGrainAbroad(g.Country, g.Province, cost); // the ledger (MoneyLedgerBooks.cs): paid to the foreign market that sells it; off, as before
        var ps = State.Provinces[g.Province];
        ps.Food += g.Rations;
        ps.FoodTrade += g.Rations;
        if (FoodAcct is { } fa) fa.Bought[g.Province] += g.Rations; // counting only (FoodAccount.cs)
        // The new food is eaten over the months left to the harvest, from now on.
        double pop = TotalPop(g.Province);
        if (pop > 0) SetRation(ps, ps.Ration + g.Rations / Math.Max(1, MonthsLeftAfterThis(g.Province)) * 12 / pop, g.Province);
        EconomyVersion++;
        return CommandResult.Done($"Bought {g.Rations * 1000:N0} rations of grain for {ProvinceName(g.Province)} ({cost:F0} gold).");
    }
}
