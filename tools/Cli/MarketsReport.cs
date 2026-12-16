using System.Diagnostics;
using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// Markets and trade for the CLI (docs/design/markets.md): `run --markets` prints a yearly summary (trade across
/// borders and margins against output, customs and tolls, price spread across markets, links in use);
/// `markets` dumps one market in full after a run (`--market <town id or name>`, `--years`, `--seed`), and
/// `markets --probe embargo` runs the wool-embargo experiment against a cloth town.
/// </summary>
sealed class MarketsReport
{
    readonly Simulation sim;

    public MarketsReport(Simulation sim)
    {
        this.sim = sim;
        if (!sim.MarketsOn) Console.WriteLine("Markets are off (markets_enabled): nothing to report.");
        else Console.WriteLine("Markets " + Header());
    }

    string Header()
    {
        var links = sim.MarketLinks;
        int land = links.Count(l => l.Mode == LinkMode.Land), river = links.Count(l => l.Mode == LinkMode.River), sea = links.Count(l => l.Mode == LinkMode.Sea);
        int ports = Enumerable.Range(0, sim.State.Markets!.List.Count).Count(m => sim.PortOf(m) >= 0);
        return $"{sim.State.Markets!.List.Count} markets ({ports} ports), links {land} land, {river} river, {sea} sea";
    }

    public void Year()
    {
        if (!sim.MarketsOn) return;
        var s = Measure(sim);
        Console.WriteLine($"  markets {sim.Date.Year}: {s.Markets} markets; across borders {s.CrossBorder:F0} g/m = {s.CrossShare * 100:F1}% of output " +
                          $"(all trade {s.AllTrade:F0}); margins {s.MarginShare * 100:F2}%; customs {s.Customs:F1} g/m ({s.CustomsShare * 100:F1}% of crown income), " +
                          $"tolls {s.Tolls:F1}; food price CV {s.FoodCv:F2} (ports {s.FoodCvPorts:F2}, inland {s.FoodCvInland:F2}); " +
                          $"cloth spread among ports {s.ClothSpread * 100:F0}%; duties {s.Duties}, staples {s.Staples}, embargoes {s.Embargoes}");
        var ms = sim.State.Markets!;
        int landFull = ms.List.Count(mk => mk.LandCapacity > 0 && mk.LandUsed >= 0.99 * mk.LandCapacity);
        int seaFull = ms.List.Count(mk => mk.SeaCapacity > 0 && mk.SeaUsed >= 0.99 * mk.SeaCapacity);
        int seaAny = ms.List.Count(mk => mk.SeaCapacity > 0);
        Console.WriteLine($"    carriers full: land {landFull} of {ms.List.Count} markets, sea {seaFull} of {seaAny}; " +
                          $"land loads {ms.List.Sum(mk => mk.LandUsed):F0} of {ms.List.Sum(mk => mk.LandCapacity):F0}, sea {ms.List.Sum(mk => mk.SeaUsed):F0} of {ms.List.Sum(mk => mk.SeaCapacity):F0}");
        var byGood = new double[sim.Data.MarketGoods.Count];
        var crossByGood = new double[sim.Data.MarketGoods.Count];
        foreach (var f in ms.Flows)
        {
            byGood[f.Good] += f.Value;
            if (f.FromCountry != f.ToCountry) crossByGood[f.Good] += f.Value;
        }
        Console.WriteLine("    trade by good (all / across borders, g/m): " + string.Join(", ", Enumerable.Range(0, byGood.Length).Select(g => $"{sim.Data.MarketGoods[g].Name} {byGood[g]:F0}/{crossByGood[g]:F0}")));
        var alive = sim.State.Countries.Where(c => c.Alive && c.Trade != null).ToList();
        if (alive.Count > 0)
            Console.WriteLine("    mean duties (export/import): " + string.Join(", ", Enumerable.Range(0, byGood.Length).Select(g =>
                $"{sim.Data.MarketGoods[g].Name} {alive.Average(c => c.Trade!.ExportDuty[g]) * 100:F0}%/{alive.Average(c => c.Trade!.ImportDuty[g]) * 100:F0}%")));
        Console.WriteLine("    prices (mean, CV): " + string.Join(", ", s.PriceStats.Select(x => $"{x.Name} {x.Mean:F2}/{x.Cv:F2}")));
    }

    public sealed record Stats(int Markets, double CrossBorder, double AllTrade, double CrossShare, double MarginShare, double Customs,
        double CustomsShare, double Tolls, double FoodCv, double FoodCvPorts, double FoodCvInland, double ClothSpread, int Duties, int Staples,
        int Embargoes, List<(string Name, double Mean, double Cv)> PriceStats);

    public static Stats Measure(Simulation sim)
    {
        var ms = sim.State.Markets!;
        double cross = 0, all = 0, margin = 0;
        foreach (var f in ms.Flows)
        {
            all += f.Value;
            margin += f.Margin;
            if (f.FromCountry != f.ToCountry) cross += f.Value;
        }
        double output = 0;
        for (int p = 0; p < sim.Map.Count; p++) if (!sim.Map.Provinces[p].Sea) output += sim.ProvinceOutput(p);
        double customs = 0, tolls = 0, income = 0;
        int duties = 0, staples = 0, embargoes = 0;
        foreach (var c in sim.State.Countries)
        {
            if (!c.Alive) continue;
            income += c.LastIncome;
            if (c.Trade == null) continue;
            customs += c.Trade.Customs;
            tolls += c.Trade.Tolls;
            duties += c.Trade.ExportDuty.Count(d => d > 0) + c.Trade.ImportDuty.Count(d => d > 0);
            staples += c.Trade.Staple.Count(s => s >= 0);
            embargoes += c.Trade.Embargoes.Count;
        }
        int fg = sim.FoodGood;
        var foodAll = new List<(double P, double W)>();
        var foodPorts = new List<(double P, double W)>();
        var foodInland = new List<(double P, double W)>();
        var priceStats = new List<(string, double, double)>();
        for (int m = 0; m < ms.List.Count; m++)
        {
            if (fg < 0) break;
            double pop = sim.ProvincesOfMarket(m).Sum(p => sim.TotalPop(p));
            if (pop <= 0) continue;
            double price = ms.List[m].Price[fg];
            foodAll.Add((price, 1));
            (sim.PortOf(m) >= 0 ? foodPorts : foodInland).Add((price, 1));
        }
        for (int g = 0; g < sim.Data.MarketGoods.Count; g++)
        {
            var v = ms.List.Where((mk, m) => mk.Demand[g] > 0).Select(mk => (mk.Price[g], 1.0)).ToList();
            priceStats.Add((sim.Data.MarketGoods[g].Name, v.Count > 0 ? v.Average(x => x.Item1) : 0, Cv(v)));
        }
        int cloth = sim.Data.MarketGoods.IndexOf("cloth");
        double spread = 0;
        if (cloth >= 0)
        {
            var ports = Enumerable.Range(0, ms.List.Count).Where(m => sim.PortOf(m) >= 0 && ms.List[m].Demand[cloth] > 0).Select(m => ms.List[m].Price[cloth]).ToList();
            if (ports.Count > 1)
            {
                ports.Sort();
                // Spread between the 10th and 90th percentile port, relative to the median.
                double lo = ports[(int)(0.1 * (ports.Count - 1))], hi = ports[(int)(0.9 * (ports.Count - 1))], mid = ports[ports.Count / 2];
                spread = (hi - lo) / Math.Max(1e-9, mid);
            }
        }
        return new Stats(ms.List.Count, cross, all, output > 0 ? cross / output : 0, output > 0 ? margin / output : 0, customs,
            income > 0 ? customs / income : 0, tolls, Cv(foodAll), Cv(foodPorts), Cv(foodInland), spread, duties, staples, embargoes, priceStats);
    }

    static double Cv(List<(double P, double W)> v)
    {
        double w = v.Sum(x => x.W);
        if (w <= 0 || v.Count < 2) return 0;
        double mean = v.Sum(x => x.P * x.W) / w;
        double var = v.Sum(x => x.W * (x.P - mean) * (x.P - mean)) / w;
        return mean > 0 ? Math.Sqrt(var) / mean : 0;
    }

    // ------------------------------------------------------------------ `markets` command

    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        var sw = Stopwatch.StartNew();
        var sim = Simulation.NewGame(data, (ulong)(opts.TryGetValue("seed", out var s) ? int.Parse(s) : 1));
        Console.WriteLine($"New game in {sw.ElapsedMilliseconds} ms");
        if (opts.TryGetValue("probe", out var pp) && pp == "perf") return PerfProbe.Run(sim, opts); // also with markets off, to compare
        if (!sim.MarketsOn) { Console.WriteLine("Markets are off (markets_enabled)."); return 1; }
        if (opts.TryGetValue("probe", out var probe)) return probe switch { "harvest" => HarvestProbe.Run(sim, opts), "perf" => PerfProbe.Run(sim, opts), "gaps" => GapProbe.Run(sim, opts), "customs" => CustomsProbe.Run(sim, opts), _ => MarketsProbe.Run(sim, probe, opts) };
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 0;
        var report = new MarketsReport(sim);
        report.Year();
        for (int i = 0; i < years * 365; i++)
        {
            sim.Tick();
            if (sim.Date.IsFirstOfYear) report.Year();
        }
        if (opts.TryGetValue("good", out var goodId))
        {
            Console.WriteLine(GoodTable(sim, sim.Data.MarketGoods.IndexOf(goodId)));
            if (!opts.ContainsKey("market")) return 0;
        }
        int m = -1;
        if (opts.TryGetValue("market", out var which))
        {
            int p = int.TryParse(which, out var id) ? id : Array.FindIndex(sim.Map.Provinces, x => x.Name.Equals(which, StringComparison.OrdinalIgnoreCase));
            m = sim.MarketOf(p);
        }
        if (m < 0)
        {
            // The busiest market by trade value.
            var value = new double[sim.State.Markets!.List.Count];
            foreach (var f in sim.State.Markets.Flows) { value[f.From] += f.Value; value[f.To] += f.Value; }
            m = Array.IndexOf(value, value.Max());
        }
        Console.WriteLine(Dump(sim, m));
        return 0;
    }

    /// <summary>One good across all markets: the main producers, and how prices spread.</summary>
    public static string GoodTable(Simulation sim, int g)
    {
        var sb = new System.Text.StringBuilder();
        if (g < 0) return "No such market good";
        var ms = sim.State.Markets!;
        var def = sim.Data.MarketGoods[g];
        sb.AppendLine($"{def.Name} across {ms.List.Count} markets: made {ms.List.Sum(mk => mk.Supply[g]):F1}, normal demand {ms.List.Sum(mk => mk.Demand[g]):F1}, " +
                      $"used {ms.List.Sum(mk => mk.Consumed[g]):F1}, stock {ms.List.Sum(mk => mk.Stock[g]):F1}, moved {ms.Flows.Where(f => f.Good == g).Sum(f => f.Amount):F1} a month");
        var bins = new[] { 0.31, 0.5, 0.8, 1.25, 2, 3, 4.99, 99 };
        var counts = new int[bins.Length];
        foreach (var mk in ms.List) counts[Array.FindIndex(bins, b => mk.Price[g] < b)]++;
        sb.AppendLine("  prices: " + string.Join(", ", bins.Select((b, i) => $"<{b}: {counts[i]}")));
        sb.AppendLine("  largest producers (market: made, demand, price, stock, exports, imports, port):");
        foreach (int m in Enumerable.Range(0, ms.List.Count).OrderByDescending(m => ms.List[m].Supply[g]).Take(12))
        {
            var mk = ms.List[m];
            sb.AppendLine($"    {sim.ProvinceName(mk.Town),-18} {mk.Supply[g],7:F2} {mk.Demand[g],7:F2} {mk.Price[g],6:F2} {mk.Stock[g],8:F1} {mk.Exports[g],6:F2} {mk.Imports[g],6:F2} {(sim.PortOf(m) >= 0 ? "port" : "")}");
        }
        return sb.ToString();
    }

    public static string Dump(Simulation sim, int m)
    {
        var sb = new System.Text.StringBuilder();
        var mk = sim.State.Markets!.List[m];
        var provs = sim.ProvincesOfMarket(m);
        sb.AppendLine($"Market of {sim.ProvinceName(mk.Town)} (#{m}, town {mk.Town}, {sim.CountryName(sim.MarketCountry(m))}), {sim.Date}");
        sb.AppendLine($"  {provs.Count} provinces, {provs.Sum(p => sim.TotalPop(p)):F1}k people; port: {(sim.PortOf(m) >= 0 ? sim.ProvinceName(sim.PortOf(m)) : "none")}; toll {mk.Toll * 100:F1}%");
        sb.AppendLine($"  carriers: land {mk.LandUsed:F1} of {mk.LandCapacity:F1} loads, sea {mk.SeaUsed:F1} of {mk.SeaCapacity:F1}; margin {mk.Margin:F2} g/m, tolls {mk.Tolls:F2} g/m");
        for (int g = 0; g < sim.Data.MarketGoods.Count; g++)
            sb.AppendLine(sim.MarketPriceTip(m, g).Replace("\n", "\n    ").Insert(0, "  "));
        sb.AppendLine("  Links:");
        foreach (int li in sim.LinksOfMarket(m))
        {
            var l = sim.MarketLinks[li];
            sb.AppendLine($"    {l.Mode,-5} to {sim.ProvinceName(sim.State.Markets.List[l.Other(m)].Town)}: {l.Days:F1} days, {l.Km:F0} km, carting {l.CostDays:F1} days");
        }
        foreach (var f in sim.State.Markets.Flows.Where(f => f.From == m || f.To == m).OrderByDescending(f => f.Value).Take(12))
            sb.AppendLine("  " + sim.LinkFlowTip(f).Replace("\n", "\n    "));
        return sb.ToString();
    }
}
