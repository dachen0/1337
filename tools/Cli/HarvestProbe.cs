using Sim;
using Sim.State;

/// <summary>
/// Where a poor harvest's price goes (`markets --probe harvest [--years 20]`): at each province's harvest, by its
/// yield band, the normal harvest against need, what was left over and stored, its own supply against need, the
/// harvest-time trade within its market, the market trade over the year, and the price at the harvest and later.
/// </summary>
static class HarvestProbe
{
    static readonly string[] Bands = { "<0.67", "0.67-0.8", "0.8-0.9", "0.9-1.1", ">1.1" };
    static int Band(double y) => y < 2.0 / 3 ? 0 : y < 0.8 ? 1 : y < 0.9 ? 2 : y <= 1.1 ? 3 : 4;

    public static int Run(Simulation sim, Dictionary<string, string> opts)
    {
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 20;
        int n = sim.Map.Count;
        var prevFood = new double[n];
        var prevStores = new double[n];
        var tradeYear = new double[n]; // market food in and out since the harvest
        var bandOf = new int[n];
        var since = new int[n];
        Array.Fill(bandOf, -1);
        var sum = new double[5, 12];
        var cnt = new double[5];
        var later = new double[5, 13];
        var flowProv = new double[5];   // province food trade over the year after the harvest (all channels), / need
        var flowMkt = new double[5];    // its market's net food imports over the year, / the market's need
        var flowN = new double[5];
        var accProv = new double[n];
        var accMkt = new double[n];
        var laterN = new double[5, 13];
        for (int day = 0; day < years * 365; day++)
        {
            for (int p = 0; p < n; p++) { prevFood[p] = sim.State.Provinces[p].Food; prevStores[p] = sim.State.Provinces[p].Stores; }
            var tradeBefore = new double[n];
            for (int p = 0; p < n; p++) tradeBefore[p] = sim.State.Provinces[p].FoodTrade;
            sim.Tick();
            if (!sim.Date.IsFirstOfMonth) continue;
            int month = sim.Date.Month;
            for (int p = 0; p < n; p++)
            {
                if (sim.Map.Provinces[p].Sea) continue;
                var ps = sim.State.Provinces[p];
                double need = sim.FoodNeed(p), pop = sim.TotalPop(p);
                if (need <= 0 || pop <= 0 || ps.NormalHarvest <= 0) continue;
                if (sim.HarvestMonth(p) == month && day > 400)
                {
                    int b = Band(ps.HarvestFactor);
                    bandOf[p] = b; since[p] = 0;
                    cnt[b]++;
                    double own = (prevFood[p] + prevStores[p] + ps.Harvested) / need;
                    sum[b, 0] += ps.HarvestFactor;
                    sum[b, 1] += ps.NormalHarvest / need;
                    sum[b, 2] += prevFood[p] / need;
                    sum[b, 3] += prevStores[p] / need;
                    sum[b, 4] += own;
                    sum[b, 5] += ps.FoodTrade / need;
                    sum[b, 6] += ps.Stores / need;
                    sum[b, 7] += ps.Ration / sim.D.FoodNormalRation;
                    sum[b, 8] += ps.FoodPrice;
                    sum[b, 9] += sim.Market(sim.MarketOf(p)) is { } mk && sim.FoodGood >= 0 ? mk.Price[sim.FoodGood] : 1;
                    later[b, 0] += ps.FoodPrice; laterN[b, 0]++;
                    accProv[p] = 0; accMkt[p] = 0;
                }
                else if (bandOf[p] >= 0 && ++since[p] <= 12)
                {
                    later[bandOf[p], since[p]] += ps.FoodPrice; laterN[bandOf[p], since[p]]++;
                    accProv[p] += (ps.FoodTrade - tradeBefore[p]) / need;
                    var mk = sim.Market(sim.MarketOf(p));
                    int fg = sim.FoodGood;
                    if (mk != null && fg >= 0 && mk.Demand[fg] > 0) accMkt[p] += (mk.Imports[fg] - mk.Exports[fg]) / (mk.Demand[fg] * 12);
                    if (since[p] == 11) { flowProv[bandOf[p]] += accProv[p]; flowMkt[bandOf[p]] += accMkt[p]; flowN[bandOf[p]]++; }
                }
            }
        }
        Console.WriteLine("band      n      yield normal/need carry stores_in own/need harv_trade stores_out ration price mkt_price");
        for (int b = 0; b < 5; b++)
        {
            if (cnt[b] == 0) continue;
            Console.Write($"{Bands[b],-9} {cnt[b],6:F0}");
            for (int k = 0; k < 10; k++) Console.Write($" {sum[b, k] / cnt[b],8:F3}");
            Console.WriteLine();
        }
        Console.WriteLine("food traded in over the 11 months after the harvest (share of a year's need): province (all channels) / its market's net imports");
        for (int b = 0; b < 5; b++) if (flowN[b] > 0) Console.WriteLine($"{Bands[b],-9} {flowProv[b] / flowN[b],8:F3} {flowMkt[b] / flowN[b],8:F3}");
        Console.WriteLine("price by months after the harvest:");
        for (int b = 0; b < 5; b++)
        {
            Console.Write($"{Bands[b],-9}");
            for (int k = 0; k <= 12; k += 1) Console.Write($" {(laterN[b, k] > 0 ? later[b, k] / laterN[b, k] : 0),5:F2}");
            Console.WriteLine();
        }
        return 0;
    }
}
