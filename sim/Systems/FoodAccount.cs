namespace Sim;

/// <summary>
/// The food account beside the population account: per province since the last <see cref="Reset"/>, in thousands of
/// rations (one feeds a person for a year at subsistence): grown, what a normal year would have grown, eaten, spoiled
/// in store; and, sampled once a month and weighted by people, how many went short, how dear food was, and for those
/// who went short, how far the nearest province with food to spare was and whether carrying it would have paid.
/// Grain a ruler bought abroad is counted as it arrives (<see cref="Bought"/>). What moved in or out between provinces
/// (harvest routes, markets) is the balance: <c>stock_end − stock_start − grown − bought + eaten + spoiled</c>. Not state: set <see cref="Simulation.FoodAcct"/> to
/// collect; computing it changes nothing.
/// </summary>
public sealed class FoodAccount
{
    public readonly int Provinces;
    public readonly double[] Grown, Normal, Eaten, Spoiled;
    /// <summary>Grain bought from outside the map (the buy-grain command), thousands of rations.</summary>
    public readonly double[] Bought;
    /// <summary>Food in hand and in store at the last reset (thousands of rations).</summary>
    public readonly double[] StockAtReset;
    /// <summary>Monthly samples, weighted by people (thousand-person-months).</summary>
    public readonly double[] PersonMonths, WantMonths, FamineMonths, PriceMonths;
    /// <summary>For people in want: carriage cost (share of the grain's price) and kilometres to the nearest province with
    /// food to spare, people for whom no such province was reachable, and people for whom carrying it would have paid
    /// (their price above the source's by more than the carriage), all person-month weighted.</summary>
    public readonly double[] SurplusCost, SurplusKm, Unreached, WouldPay;
    /// <summary>
    /// Production (Production.cs, production_crops): the crops' gross; seed reserved from it and fed to draught animals
    /// (neither enters the food stock: Grown is net of them); seed the hungry ate (counted in Eaten too, not through the
    /// food stock); grain taken from the food stock to sow when the reserve was short; seed sown. The food stock's
    /// balance adds SeedEaten back (Eaten counts it) and takes SeedTaken; the seed reserve's: seed_end − seed_start =
    /// SeedKept + SeedTaken − SeedEaten − SeedSown.
    /// </summary>
    public readonly double[] Gross, SeedKept, Fed, SeedEaten, SeedTaken, SeedSown, SeedAtReset;
    /// <summary>
    /// Production stage P1b (ProductionBuffers.cs, production_buffers): of SeedTaken, what was advanced from the place's
    /// stores and grain (owed); beasts slaughtered when the feed failed, into the food stock (rations); beasts slaughtered
    /// and eaten in famine (rations, counted in Eaten too, not through the food stock); the herd's units killed and
    /// born, and the herd at the reset: herd_end − herd_start = HerdBorn − HerdKilled.
    /// </summary>
    public readonly double[] SeedAdvanced, Slaughtered, SlaughterEaten, HerdKilled, HerdBorn, HerdAtReset;

    public FoodAccount(int provinces)
    {
        Provinces = provinces;
        double[] A() => new double[provinces];
        Grown = A(); Normal = A(); Eaten = A(); Spoiled = A(); Bought = A(); StockAtReset = A();
        PersonMonths = A(); WantMonths = A(); FamineMonths = A(); PriceMonths = A();
        SurplusCost = A(); SurplusKm = A(); Unreached = A(); WouldPay = A();
        Gross = A(); SeedKept = A(); Fed = A(); SeedEaten = A(); SeedTaken = A(); SeedSown = A(); SeedAtReset = A();
        SeedAdvanced = A(); Slaughtered = A(); SlaughterEaten = A(); HerdKilled = A(); HerdBorn = A(); HerdAtReset = A();
    }

    public void Reset(Simulation sim)
    {
        foreach (var a in new[] { Grown, Normal, Eaten, Spoiled, Bought, PersonMonths, WantMonths, FamineMonths, PriceMonths, SurplusCost, SurplusKm, Unreached, WouldPay,
                     Gross, SeedKept, Fed, SeedEaten, SeedTaken, SeedSown, SeedAdvanced, Slaughtered, SlaughterEaten, HerdKilled, HerdBorn })
            Array.Clear(a);
        for (int p = 0; p < Provinces; p++) { StockAtReset[p] = sim.FoodStock(p); SeedAtReset[p] = sim.SeedStock(p); HerdAtReset[p] = sim.Herd(p); }
    }

    /// <summary>
    /// What moved into the province's food stock from elsewhere since the reset (harvest routes, markets): the stock's
    /// change less what was grown, bought and slaughtered into it, plus what was eaten from it (not the seed and beasts
    /// eaten, which never were in it), spoiled, and taken to sow. Summed over the map it is zero but for food in transit.
    /// </summary>
    public double Moved(Simulation sim, int p) =>
        sim.FoodStock(p) - StockAtReset[p] - Grown[p] - Bought[p] - Slaughtered[p] + Eaten[p] - SeedEaten[p] - SlaughterEaten[p] + Spoiled[p] + SeedTaken[p];

    // Routes as an adjacency list with carriage cost and kilometres (built once from the harvest's food routes).
    internal int[] Start = Array.Empty<int>(), To = Array.Empty<int>();
    internal double[] Cost = Array.Empty<double>(), Km = Array.Empty<double>();
}

public sealed partial class Simulation
{
    /// <summary>Optional food account (statistics only, not state). Null: nothing is recorded.</summary>
    public FoodAccount? FoodAcct;

    public FoodAccount EnsureFoodAccount()
    {
        if (FoodAcct != null) return FoodAcct;
        FoodAcct = new FoodAccount(Map.Count);
        FoodAcct.Reset(this);
        return FoodAcct;
    }

    /// <summary>Food the markets have on the road between towns this month (thousands of rations; it arrives next month).</summary>
    public double FoodInTransit()
    {
        if (!MarketsCarryFood || State.Markets is not { } ms) return 0;
        double x = 0;
        foreach (var m in ms.List) x += m.Arriving[FoodGood];
        return x;
    }

    /// <summary>Food in hand and in store (thousands of rations).</summary>
    public double FoodStock(int p) => Map.Provinces[p].Sea ? 0 : State.Provinces[p].Food + State.Provinces[p].Stores;

    /// <summary>
    /// Takes the month's sample for the food account (call after a first-of-month tick): who went short, the price,
    /// and for those in want the nearest province with food to spare (cheapest carriage over the harvest's land and
    /// sea routes, tolls at each border) and whether carrying it would have paid. Reads the state only.
    /// </summary>
    public void SampleFoodAccount()
    {
        var a = FoodAcct;
        if (a == null) return;
        int n = Map.Count;
        bool anyWant = false;
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            var ps = State.Provinces[p];
            double pop = TotalPop(p);
            if (pop <= 0) continue;
            a.PersonMonths[p] += pop;
            a.PriceMonths[p] += pop * ps.FoodPrice;
            if (ps.Hunger > 0) { a.WantMonths[p] += pop; anyWant = true; }
            if (ps.Hunger >= D.FamineThreshold) a.FamineMonths[p] += pop;
        }
        if (anyWant) NearestSurplus(a);
    }

    void NearestSurplus(FoodAccount a)
    {
        int n = Map.Count;
        if (a.Start.Length != n + 1) BuildFoodGraph(a);
        var cost = new double[n];
        var km = new double[n];
        var src = new int[n];
        Array.Fill(cost, double.PositiveInfinity);
        var queue = new PriorityQueue<int, double>();
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            var ps = State.Provinces[p];
            double need = FoodNeed(p);
            if (need <= 0 || ps.Hunger > 0) continue;
            // Food to spare: more than it must keep to its next harvest by a tenth of a year's need.
            double keep = need * MonthsLeftAfterThis(p) / 12.0;
            if (FoodStock(p) - keep < 0.1 * need) continue;
            cost[p] = 0; km[p] = 0; src[p] = p;
            queue.Enqueue(p, 0);
        }
        while (queue.TryDequeue(out int u, out double cu))
        {
            if (cu > cost[u]) continue;
            int cu0 = State.Provinces[u].Controller;
            for (int e = a.Start[u]; e < a.Start[u + 1]; e++)
            {
                int v = a.To[e];
                double c = cu + a.Cost[e] + (State.Provinces[v].Controller != cu0 ? D.FoodTradeBorderCost : 0);
                if (c >= cost[v]) continue;
                cost[v] = c; km[v] = km[u] + a.Km[e]; src[v] = src[u];
                queue.Enqueue(v, c);
            }
        }
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            var ps = State.Provinces[p];
            if (ps.Hunger <= 0) continue;
            double pop = TotalPop(p);
            if (double.IsPositiveInfinity(cost[p])) { a.Unreached[p] += pop; continue; }
            a.SurplusCost[p] += pop * cost[p];
            a.SurplusKm[p] += pop * km[p];
            double pSrc = Math.Max(1e-6, State.Provinces[src[p]].FoodPrice);
            if (ps.FoodPrice / pSrc > 1 + cost[p]) a.WouldPay[p] += pop;
        }
    }

    void BuildFoodGraph(FoodAccount a)
    {
        var r = Routes();
        int n = Map.Count;
        double el = D.FoodPriceElasticity, kmpp = Map.KmPerPixel;
        var deg = new int[n + 1];
        for (int e = 0; e < r.Count; e++) { deg[r.A[e]]++; deg[r.B[e]]++; }
        var start = new int[n + 1];
        for (int p = 0; p < n; p++) start[p + 1] = start[p] + deg[p];
        var fill = (int[])start.Clone();
        int m = start[n];
        var to = new int[m];
        var cost = new double[m];
        var km = new double[m];
        for (int e = 0; e < r.Count; e++)
        {
            // The route's carriage as a share of the grain's price: Ratio = (1 + cost)^(-elasticity).
            double c = Math.Pow(r.Ratio[e], -1 / el) - 1, d = Map.CenterDistance(r.A[e], r.B[e]) * kmpp;
            int i = fill[r.A[e]]++; to[i] = r.B[e]; cost[i] = c; km[i] = d;
            int j = fill[r.B[e]]++; to[j] = r.A[e]; cost[j] = c; km[j] = d;
        }
        a.Start = start; a.To = to; a.Cost = cost; a.Km = km;
    }
}
