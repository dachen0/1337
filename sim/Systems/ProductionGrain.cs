namespace Sim;

/// <summary>
/// Production, part 2: the price of grain (docs/design/production.md §15; research P§1.15; production_grain, off). With
/// production_crops and markets that carry food, three mechanisms, each the smallest that gives the province and its
/// market each a price:
/// <list type="number">
/// <item>Uses beyond bread. A head's demand for grain is bread, hunger_start's ration at a price of 1 as inelastic as
/// food_price_elasticity, plus what goes beyond bread (ale, the beasts' grain, a better diet) as elastic as
/// food_surplus_elasticity, at its market's custom a head (<see cref="State.ProductionState.GrainOther"/>: what the market's
/// normal crop held beyond bread when the switch first ran). The price clears what a province eats against that sum,
/// in place of one curve kinked at food_normal_ration (Harvest.cs PriceAtRation); seed (P1b) and the teams' fodder (P1)
/// are taken from the crop before it, and export is the markets' (Markets.cs).</item>
/// <item>One market, one price apart by carriage. Each month before the eating, grain moves within a market until no
/// province's price sits below the town's less its carriage there or above the town's plus it (Markets.cs Access);
/// the town's price is the one at which what the cheap places send equals what the dear places take (Clark 2001: local
/// prices followed the national one for one, local yields hardly at all). Within a market the coin stays with the
/// market's holder (MoneyLedger), so the moves are not sales between holders; a province at war with the town's
/// controller is cut off, and a grain export ban keeps a foreign province's grain at home.</item>
/// <item>Holders carry grain from a cheap year against the expected price. At the town's harvest the market's holders
/// keep back what makes the price now, carried a year at production_grain_interest and the store's loss, equal to the
/// price expected at the next harvest (a normal crop with the stock added), within the barns' room
/// (production_grain_hold_room, and granaries); after a dear year they carry nothing (Clark 2001 Table 7; McCloskey &amp;
/// Nash 1984; Williams &amp; Wright 1991). The stock lies in the provinces' stores in proportion to their room.</item>
/// </list>
/// </summary>
public partial class Simulation
{
    /// <summary>Part 2 (production_grain): uses beyond bread, one price a market apart by carriage, and holders' stocks.</summary>
    public bool ProductionGrainOn => ProductionCropsOn && D.ProductionGrain && MarketsCarryFood;

    /// <summary>Per market, the town's price at the last exchange (a read-out; not saved).</summary>
    double[] grainTown = Array.Empty<double>();
    readonly List<int> grainList = new();
    double[] grainN = Array.Empty<double>(), grainF = Array.Empty<double>(), grainA = Array.Empty<double>(), grainO = Array.Empty<double>();
    double[] grainOwn = Array.Empty<double>();
    bool[] grainOut = Array.Empty<bool>();

    /// <summary>The town's grain price in the market at the last month's exchange (NaN: none yet, or the switch off).</summary>
    public double GrainTownPrice(int m) => ProductionGrainOn && m >= 0 && m < grainTown.Length ? grainTown[m] : double.NaN;

    /// <summary>Yearly rations a head beyond bread at a price of 1 in the province (its market's custom; 0 with the switch off).</summary>
    public double GrainOther(int p)
    {
        if (!ProductionGrainOn) return 0;
        EnsureGrain();
        return Prod.GrainOther[p];
    }

    /// <summary>Rations a head at a price: bread plus what goes beyond it.</summary>
    internal double GrainRation(double price, double other)
    {
        double hs = D.HungerStart;
        return hs * Math.Pow(price, -D.FoodPriceElasticity) + other * Math.Pow(price, -D.FoodSurplusElasticity);
    }

    /// <summary>The price (unclamped) at which a head eats the given rations: the inverse of <see cref="GrainRation"/>.</summary>
    internal double GrainPriceAt(double ration, double other)
    {
        if (ration <= 1e-12) return 1e6;
        double hs = D.HungerStart, a = D.FoodPriceElasticity, b = D.FoodSurplusElasticity, lr = Math.Log(ration);
        // Newton on ln p (ln R(e^x) falls and is smooth), from bread's own price, kept within a bracket.
        double lo = Math.Log(1e-4), hi = Math.Log(1e6);
        double x = Math.Clamp(-Math.Log(ration / hs) / a, lo, hi);
        for (int k = 0; k < 60; k++)
        {
            double pa = hs * Math.Exp(-a * x), pb = other * Math.Exp(-b * x), r = pa + pb;
            double f = Math.Log(r) - lr;
            if (Math.Abs(f) < 1e-13) break;
            if (f > 0) lo = x; else hi = x; // too much eaten at this price: it is higher
            double step = f * r / (a * pa + b * pb);
            double next = x + step;
            x = next > lo && next < hi ? next : 0.5 * (lo + hi);
        }
        return Math.Exp(x);
    }

    /// <summary>The province's price at a ration a head eaten, clamped to food_price_min…max (Harvest.cs SetRation's hook).</summary>
    internal double GrainPriceAtRation(int p, double ration) =>
        ration <= 0 ? D.FoodPriceMax : Math.Clamp(GrainPriceAt(ration, GrainOther(p)), D.FoodPriceMin, D.FoodPriceMax);

    /// <summary>Each market's custom beyond bread, set once: its normal crop over its need, in rations a head, less bread's.</summary>
    void EnsureGrain()
    {
        var pr = Prod;
        int n = Map.Count;
        if (pr.GrainOther.Length == n) return;
        pr.GrainOther = new double[n];
        var ms = State.Markets!;
        int nm = ms.List.Count;
        var crop = new double[nm];
        var need = new double[nm];
        for (int p = 0; p < n; p++)
        {
            int m = MarketOf(p);
            if (m < 0 || m >= nm || Map.Provinces[p].Sea) continue;
            crop[m] += Math.Max(0, State.Provinces[p].NormalHarvest);
            need[m] += TotalPop(p);
        }
        for (int p = 0; p < n; p++)
        {
            int m = MarketOf(p);
            if (m < 0 || m >= nm || need[m] <= 1e-9) continue;
            pr.GrainOther[p] = Math.Max(0, crop[m] / need[m] - D.HungerStart);
        }
    }

    /// <summary>
    /// The month's grain before the eating (Harvest.cs MonthlyHarvest's hook): the exchange within each market; at a
    /// market town's harvest, the holders' stock, and the exchange again.
    /// </summary>
    internal void GrainMonth(int month)
    {
        if (!ProductionGrainOn) return;
        EnsureGrain();
        var ms = State.Markets!;
        int nm = ms.List.Count;
        if (grainTown.Length != nm) { grainTown = new double[nm]; Array.Fill(grainTown, double.NaN); }
        var members = new List<int>[nm];
        for (int m = 0; m < nm; m++) members[m] = new List<int>();
        for (int p = 0; p < Map.Count; p++)
        {
            int m = MarketOf(p);
            if (m >= 0 && m < nm && !Map.Provinces[p].Sea && TotalPop(p) > 1e-9) members[m].Add(p);
        }
        for (int m = 0; m < nm; m++)
        {
            if (members[m].Count == 0) continue;
            Exchange(m, members[m], month);
            int town = ms.List[m].Town;
            if (town >= 0 && HarvestMonth(town) == month)
            {
                Hold(m, members[m], month);
                Exchange(m, members[m], month);
            }
        }
    }

    /// <summary>Grain moved within market <paramref name="m"/> to its clearing town price, apart by each province's carriage.</summary>
    void Exchange(int m, List<int> members, int month)
    {
        var ms = State.Markets!;
        int town = ms.List[m].Town, ct = town >= 0 ? State.Provinces[town].Controller : -1;
        int fg = FoodGood;
        grainList.Clear();
        foreach (int p in members)
        {
            int cp = State.Provinces[p].Controller;
            if (ct >= 0 && cp >= 0 && cp != ct && AtWar(cp, ct)) continue; // cut off from the town
            grainList.Add(p);
        }
        int k = grainList.Count;
        if (k < 2) { if (k == 1) grainTown[m] = State.Provinces[grainList[0]].FoodPrice; return; }
        if (grainN.Length < k) { grainN = new double[k * 2]; grainF = new double[k * 2]; grainA = new double[k * 2]; grainO = new double[k * 2]; grainOut = new bool[k * 2]; grainOwn = new double[k * 2]; }
        for (int i = 0; i < k; i++)
        {
            int p = grainList[i];
            var ps = State.Provinces[p];
            grainN[i] = TotalPop(p) * MonthsToHarvest(p, month) / 12.0; // heads × years to the next harvest
            grainF[i] = Math.Max(0, ps.Food);
            grainA[i] = p == town ? 0 : Access(p, fg);
            grainO[i] = Prod.GrainOther[p];
            int cp = ps.Controller;
            grainOut[i] = !(cp >= 0 && cp != ct && cp < State.Countries.Count && State.Countries[cp].GrainExportBan);
            grainOwn[i] = grainN[i] > 1e-12 ? GrainPriceAt(grainF[i] / grainN[i], grainO[i]) : 0;
        }
        // What province i sends (+) or takes (−) at a town price q.
        double Flow(int i, double q)
        {
            double n = grainN[i];
            if (n <= 1e-12) return 0;
            double own = grainOwn[i];
            double lo = q * (1 - grainA[i]), hi = q * (1 + grainA[i]);
            if (own < lo && grainOut[i]) return grainF[i] - n * GrainRation(lo, grainO[i]);
            if (own > hi) return grainF[i] - n * GrainRation(hi, grainO[i]);
            return 0;
        }
        double a = Math.Log(1e-3), b = Math.Log(1e3);
        for (int it = 0; it < 50; it++)
        {
            double mid = 0.5 * (a + b), net = 0;
            for (int i = 0; i < k; i++) net += Flow(i, Math.Exp(mid));
            if (net > 0) b = mid; else a = mid; // more sent than taken: the town's price is lower
        }
        double q = Math.Exp(0.5 * (a + b));
        grainTown[m] = Math.Clamp(q, D.FoodPriceMin, D.FoodPriceMax);
        double sent = 0, taken = 0;
        var x = new double[k];
        for (int i = 0; i < k; i++)
        {
            x[i] = Flow(i, q);
            if (x[i] > 0) sent += x[i]; else taken -= x[i];
        }
        if (sent <= 1e-12 || taken <= 1e-12) return;
        double fs = Math.Min(1, taken / sent), ft = Math.Min(1, sent / taken); // what moves is what both sides meet
        for (int i = 0; i < k; i++)
        {
            double d = x[i] > 0 ? x[i] * fs : x[i] * ft;
            if (d == 0) continue;
            var ps = State.Provinces[grainList[i]];
            ps.Food -= d;
            ps.FoodTrade -= d;
        }
    }

    /// <summary>
    /// The market's holders at its town's harvest: all its stores back into the grain in hand, then the stock that makes
    /// the price now, carried a year, equal to the next harvest's expected price, held in the provinces' stores by room.
    /// </summary>
    void Hold(int m, List<int> members, int month)
    {
        double food = 0, heads = 0, headsYear = 0, normal = 0, room = 0, other = 0, spoil = 0;
        foreach (int p in members)
        {
            var ps = State.Provinces[p];
            ps.Food = Math.Max(0, ps.Food) + Math.Max(0, ps.Stores);
            ps.Stores = 0;
            double pop = TotalPop(p);
            food += ps.Food;
            heads += pop * MonthsToHarvest(p, month) / 12.0;
            headsYear += pop;
            normal += Math.Max(0, ps.NormalHarvest);
            room += HoldRoom(p);
            other += pop * Prod.GrainOther[p];
            spoil += pop * StoreSpoilage(p);
        }
        if (heads <= 1e-9 || headsYear <= 1e-9 || room <= 1e-12) return;
        double o = other / headsYear, sigma = spoil / headsYear, keep = 1 - sigma, carry = 1 + D.ProductionGrainInterest;
        // > 0 while carrying more still pays: the next harvest's expected price, less the loss, over the price now with interest.
        double Gain(double s) => keep * GrainPriceAt((normal + keep * s) / headsYear, o) - carry * GrainPriceAt((food - s) / heads, o);
        double top = Math.Min(room, 0.95 * food);
        if (top <= 0 || Gain(0) <= 0) return;
        double stock;
        if (Gain(top) >= 0) stock = top;
        else
        {
            double lo = 0, hi = top;
            for (int it = 0; it < 50; it++) { double mid = 0.5 * (lo + hi); if (Gain(mid) > 0) lo = mid; else hi = mid; }
            stock = lo;
        }
        foreach (int p in members)
        {
            var ps = State.Provinces[p];
            double s = Math.Min(ps.Food, stock * HoldRoom(p) / room);
            ps.Food -= s;
            ps.Stores += s;
        }
    }

    /// <summary>Room the province's holders have to carry grain across a harvest: the barns' production_grain_hold_room of a year's need, with the granaries'.</summary>
    internal double HoldRoom(int p) => Math.Max(0, StoreCapacity(p) + (D.ProductionGrainHoldRoom - StoreBase) * FoodNeed(p));
}
