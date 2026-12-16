using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Markets and trade (docs/design/markets.md, targets in data/plausibility/10_markets.json): trade across borders and
/// merchants' margins against output, customs against crown revenue (world and the largest wool exporter), the spread
/// of food prices across markets (all, ports, inland, within one realm), price gaps along links (grain by sea and by
/// land, cloth by sea), and carriage against distance. Monthly from the last month's flows and prices (cheap: one pass
/// over markets and links); output and revenue once a year on 1 December, like the economy collector. Reports "not
/// measured" when markets are off.
/// </summary>
public sealed class MarketsCollector : StatsCollector
{
    int months;
    // Monthly means.
    double cvFood, cvPorts, cvInland, cvRealm, gapSeaFood, gapLandFood, gapSeaCloth;
    bool[] foodMoved = Array.Empty<bool>();
    int nCv, nPorts, nInland, nRealm, nSeaFood, nLandFood, nSeaCloth;
    // Yearly samples (1 December): flows against output and revenue.
    double crossValue, allValue, marginValue, outputSum, customsSum, revenueSum, woolCustoms, woolRevenue, woolOutput;
    int yearly;
    // Months with any embargo or closed link between enemies, and trade between enemies (must be 0).
    double enemyTrade;

    bool On(Simulation sim) => sim.MarketsOn;

    public override bool WantsSections => true;

    /// <summary>Right after the monthly markets step (wars as they were when goods moved): trade between enemies.</summary>
    public override void Section(Simulation sim, string section, double ms)
    {
        if (section != "markets" || !On(sim)) return;
        foreach (var f in sim.State.Markets!.Flows)
            if (sim.AtWar(f.FromCountry, f.ToCountry)) enemyTrade += f.Value;
    }

    public override void Start(Simulation sim) { }

    public override void Month(Simulation sim)
    {
        if (!On(sim)) return;
        months++;
        var ms = sim.State.Markets!;
        int fg = sim.FoodGood, cloth = sim.Data.MarketGoods.IndexOf("cloth");
        // The harvest month's food price waits for the new harvest; skip months right after it so dearths and gluts
        // count but the turn of the food year does not.
        if (fg >= 0)
        {
            var all = new List<double>();
            var ports = new List<double>();
            var inland = new List<double>();
            var byRealm = new SortedDictionary<int, List<double>>();
            for (int m = 0; m < ms.List.Count; m++)
            {
                var mk = ms.List[m];
                if (mk.Demand[fg] <= 0) continue;
                double p = mk.Price[fg];
                all.Add(p);
                (sim.PortOf(m) >= 0 ? ports : inland).Add(p);
                int c = sim.MarketCountry(m);
                if (c >= 0) { if (!byRealm.TryGetValue(c, out var l)) byRealm[c] = l = new List<double>(); l.Add(p); }
            }
            Add(ref cvFood, ref nCv, Cv(all));
            Add(ref cvPorts, ref nPorts, Cv(ports));
            Add(ref cvInland, ref nInland, Cv(inland));
            double realm = 0, w = 0;
            foreach (var l in byRealm.Values)
                if (l.Count >= 4) { realm += Cv(l) * l.Count; w += l.Count; }
            if (w > 0) Add(ref cvRealm, ref nRealm, realm / w);
        }
        // Gaps along open links: |Pa − Pb| / mean. Food where it moved last month (there the gap is what carriage and
        // dues cost; where it did not move the gap is smaller), by sea and by land per 10 days; cloth on any sea link.
        var links = sim.MarketLinks;
        if (foodMoved.Length != links.Count) foodMoved = new bool[links.Count];
        Array.Clear(foodMoved);
        foreach (var f in ms.Flows)
            if (f.Good == fg && f.Link < foodMoved.Length) foodMoved[f.Link] = true;
        double gs = 0, gl = 0, gc = 0;
        int ns = 0, nl = 0, nc = 0;
        for (int li = 0; li < links.Count; li++)
        {
            var l = links[li];
            if (sim.LinkClosed(l) != null) continue;
            var a = ms.List[l.A];
            var b = ms.List[l.B];
            if (fg >= 0 && foodMoved[li] && a.Demand[fg] > 0 && b.Demand[fg] > 0)
            {
                double gap = Math.Abs(a.Price[fg] - b.Price[fg]) / ((a.Price[fg] + b.Price[fg]) / 2);
                if (l.Mode == LinkMode.Sea) { gs += gap; ns++; }
                else if (l.Days > 0) { gl += gap * 10 / l.Days; nl++; }
            }
            if (cloth >= 0 && l.Mode == LinkMode.Sea && a.Demand[cloth] > 0 && b.Demand[cloth] > 0)
            {
                gc += Math.Abs(a.Price[cloth] - b.Price[cloth]) / ((a.Price[cloth] + b.Price[cloth]) / 2);
                nc++;
            }
        }
        if (ns > 0) Add(ref gapSeaFood, ref nSeaFood, gs / ns);
        if (nl > 0) Add(ref gapLandFood, ref nLandFood, gl / nl);
        if (nc > 0) Add(ref gapSeaCloth, ref nSeaCloth, gc / nc);
        if (months % 12 == 11) Sample(sim);
    }

    static void Add(ref double sum, ref int n, double v)
    {
        if (double.IsNaN(v)) return;
        sum += v;
        n++;
    }

    void Sample(Simulation sim)
    {
        var ms = sim.State.Markets!;
        int nc = sim.State.Countries.Count;
        var output = new double[nc];
        double world = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            double o = sim.ProvinceOutput(p);
            world += o;
            int owner = sim.State.Provinces[p].Owner;
            if (owner >= 0) output[owner] += o;
        }
        double cross = 0, all = 0, margin = 0;
        int wool = sim.Data.MarketGoods.IndexOf("wool");
        var woolExports = new double[nc];
        foreach (var f in ms.Flows)
        {
            all += f.Value;
            margin += f.Margin;
            int ca = f.FromCountry, cb = f.ToCountry;
            if (ca != cb) cross += f.Value;
            if (ca != cb && ca >= 0 && f.Good == wool) woolExports[ca] += f.Value;
        }
        double customs = 0, revenue = 0;
        foreach (var c in sim.State.Countries)
        {
            if (!c.Alive) continue;
            revenue += c.LastIncome;
            if (c.Trade != null) customs += c.Trade.Customs;
        }
        crossValue += cross;
        allValue += all;
        marginValue += margin;
        outputSum += world;
        customsSum += customs;
        revenueSum += revenue;
        int top = wool >= 0 && woolExports.Max() > 0 ? Array.IndexOf(woolExports, woolExports.Max()) : -1;
        if (top >= 0 && sim.State.Countries[top].Trade is { } t)
        {
            woolCustoms += t.Customs;
            woolRevenue += sim.State.Countries[top].LastIncome;
            woolOutput += output[top];
        }
        yearly++;
        int year = sim.Date.Year + 1;
        Point("markets.cross_border_share", year, Ratio(cross, world));
        Point("markets.customs_share_revenue", year, Ratio(customs, revenue));
        Point("markets.food_price_cv", year, nCv > 0 ? cvFood / nCv : double.NaN);
    }

    static double Cv(List<double> v)
    {
        if (v.Count < 2) return double.NaN;
        double mean = v.Average();
        double var = v.Sum(x => (x - mean) * (x - mean)) / v.Count;
        return mean > 0 ? Math.Sqrt(var) / mean : double.NaN;
    }

    static double? Mean(double sum, int n) => n > 0 ? sum / n : null;

    public override void Finish(Simulation sim, StatsResult r)
    {
        string[] ids =
        {
            "markets.cross_border_share", "markets.margin_share", "markets.food_price_cv", "markets.food_price_cv_ports_vs_inland",
            "markets.food_price_cv_within_realm", "markets.grain_gap_sea", "markets.grain_gap_land_10_days", "markets.cloth_gap_sea",
            "markets.customs_share_revenue", "markets.customs_share_output", "markets.wool_exporter_customs_share_revenue",
            "markets.wool_exporter_customs_share_output", "markets.grain_doubling_km", "markets.cloth_carriage_1300km", "markets.enemy_trade",
        };
        if (!On(sim))
        {
            foreach (var id in ids) r.NotMeasured(id, "markets are off (markets_enabled)");
            return;
        }
        r.Set("markets.cross_border_share", Ratio(crossValue, outputSum), $"{yearly} yearly samples (1 December); all trade between markets {Ratio(allValue, outputSum) * 100:F1}% of output");
        r.Set("markets.margin_share", Ratio(marginValue, outputSum));
        r.Set("markets.food_price_cv", Mean(cvFood, nCv), $"{nCv} months; ports {Mean(cvPorts, nPorts):F2}, inland {Mean(cvInland, nInland):F2}");
        double? ports = Mean(cvPorts, nPorts), inland = Mean(cvInland, nInland);
        r.Set("markets.food_price_cv_ports_vs_inland", ports is double a && inland is double b && b > 0 ? a / b : null);
        r.Set("markets.food_price_cv_within_realm", Mean(cvRealm, nRealm), "realms with 4 or more markets, weighted by markets");
        r.Set("markets.grain_gap_sea", Mean(gapSeaFood, nSeaFood), "mean |Pa - Pb| / mean price over sea links where food moved");
        r.Set("markets.grain_gap_land_10_days", Mean(gapLandFood, nLandFood), "over land links where food moved, scaled to 10 days of carting");
        r.Set("markets.cloth_gap_sea", Mean(gapSeaCloth, nSeaCloth));
        r.Set("markets.customs_share_revenue", Ratio(customsSum, revenueSum));
        r.Set("markets.customs_share_output", Ratio(customsSum, outputSum));
        r.Set("markets.wool_exporter_customs_share_revenue", Ratio(woolCustoms, woolRevenue), "the country exporting most wool at each sample");
        r.Set("markets.wool_exporter_customs_share_output", Ratio(woolCustoms, woolOutput));
        var d = sim.D;
        r.Set("markets.grain_doubling_km", d.LandCostPerDay > 0 ? 19.0 / d.LandCostPerDay : null, "km of carting at ~19 km a day that doubles grain's base price (tolls not counted)");
        int cloth = sim.Data.MarketGoods.IndexOf("cloth");
        r.Set("markets.cloth_carriage_1300km", cloth >= 0 ? sim.Data.MarketGoods[cloth].Bulk * d.LandCostPerDay * 1300 / 19 + 5 * d.TollDefault : null,
            "share of cloth's value: 1,300 km overland plus five market tolls");
        r.Set("markets.enemy_trade", enemyTrade, "gold moved between markets of countries at war with each other (closed links: must be 0)");
    }
}
