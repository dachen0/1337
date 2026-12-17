using System.Diagnostics;
using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// Money for the CLI (docs/design/money.md): `money --years 200 [--seed 1] [--scenario closed|nomines|west] [--every 10]`
/// runs the AI and prints the price level (world, western and eastern thirds of the map), coin, coin per head, mines,
/// bullion in and out, velocity and the spread of levels, every few years; `--market <town>` ends with one market's
/// coin flows and its level's decomposition.
/// </summary>
static class MoneyReport
{
    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        var sw = Stopwatch.StartNew();
        var sim = Simulation.NewGame(data, (ulong)(opts.TryGetValue("seed", out var s) ? int.Parse(s) : 1));
        if (!sim.MoneyOn) { Console.WriteLine("Money is off (money_enabled, markets_enabled)."); return 1; }
        if (opts.TryGetValue("scenario", out var scen))
        {
            var why = sim.ApplyMoneyScenario(scen);
            if (why != null) { Console.Error.WriteLine(why); return 2; }
        }
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 100;
        int every = opts.TryGetValue("every", out var e) ? int.Parse(e) : 10;
        var mm = sim.State.Money!;
        Console.WriteLine($"Money: {mm.Markets.Count} markets, world coin {mm.StartCoin:F0} gold of silver ({mm.StartCoin * sim.Data.Defines.SilverKgPerGold / 1000:F0} t), " +
                          $"{mm.Fields.Count(f => f.Known)} known ore fields ({mm.Fields.Count} in all), nodes {string.Join(", ", mm.Nodes.Select(n => $"{n.Id}{(n.Open ? "" : " (closed)")}"))}" +
                          (string.IsNullOrEmpty(mm.Scenario) ? "" : $"; scenario {mm.Scenario}") + $"; new game in {sw.ElapsedMilliseconds} ms");
        Console.WriteLine(" year  world   west   east  coin%  g/head  mined t/y  landed t/y  drained t/y  worn t/y  velocity  CV    fields  realm N (largest)");
        var prev = (Mined: mm.Mined, Landed: mm.Landed, Drained: mm.Drained, Worn: mm.Worn, Year: sim.Date.Year);
        Line(sim, ref prev);
        bool flows = opts.ContainsKey("flows");
        var cum = new double[MarketMoney.Flows];
        double kappa = sim.Data.Defines.MoneyMonths, need0 = mm.Markets.Sum(m => kappa * m.Mu * m.Output);
        if (flows)
        {
            double y0 = mm.Markets.Sum(m => m.Output);
            Console.WriteLine($"        start: output {y0:F0} g/m, mean μ {mm.Markets.Sum(m => m.Mu * m.Output) / Math.Max(1e-9, y0):F3}, need {need0:F0}, coin {mm.Markets.Sum(m => m.Coin):F0}");
        }
        for (int i = 0; i < years * 365; i++)
        {
            sim.Tick();
            if (opts.ContainsKey("outputs") && sim.Date.IsFirstOfMonth)
            {
                double o = 0;
                for (int p = 0; p < sim.Map.Count; p++) if (sim.State.Provinces[p].Pops.Count > 0) o += sim.ProvinceOutput(p);
                Console.WriteLine($"    {sim.Date}: output {o:F0}");
            }
            if (flows && sim.Date.IsFirstOfMonth) for (int k = 0; k < cum.Length; k++) cum[k] += sim.State.Money!.WorldFlows[k];
            if (sim.Date.IsFirstOfYear && (sim.Date.Year - 1337) % every == 0)
            {
                Line(sim, ref prev);
                if (flows)
                {
                    var m2 = sim.State.Money!;
                    double need = m2.Markets.Sum(m => kappa * m.Mu * m.Output), yy = m2.Markets.Sum(m => m.Output);
                    double mu = m2.Markets.Sum(m => m.Mu * m.Output) / Math.Max(1e-9, yy);
                    Console.WriteLine($"        need {need / need0 * 100:F1}% of start (output {yy:F0} g/m, mean μ {mu:F3}); flows since start: " +
                                      string.Join(", ", Enumerable.Range(0, cum.Length).Where(k => Math.Abs(cum[k]) > 0.5).Select(k => $"{(CoinFlow)k} {cum[k]:F0}")));
                }
            }
        }
        if (opts.ContainsKey("spread"))
        {
            var order = Enumerable.Range(0, mm.Markets.Count).OrderBy(m => mm.Markets[m].Level).ToList();
            foreach (int m in order.Take(4).Concat(order.Skip(order.Count - 4)))
            {
                var mk = mm.Markets[m];
                Console.WriteLine($"  {sim.ProvinceName(mk.Town)} ({sim.CountryName(sim.MarketCountry(m))}): level {mk.Level:F2}, output {mk.Output:F0}, μ {mk.Mu:F2}, cut {mk.Cut * 100:F0}%: " +
                                  string.Join(", ", sim.LevelCauses(m).Take(5).Select(c => $"{c.Name} {c.Log * 100:+0;-0}")));
            }
        }
        if (opts.ContainsKey("fields"))
            foreach (var f in mm.Fields)
                Console.WriteLine($"  {f.Name} ({sim.CountryName(sim.State.Provinces[f.Province].Owner)}): {(f.Known ? "known" : "hidden")}{(f.FoundYear >= 0 ? $" (found {f.FoundYear})" : "")}{(f.ExhaustedYear >= 0 ? $" (worked out {f.ExhaustedYear})" : "")}, " +
                                  $"peak {f.Peak * sim.Data.Defines.SilverKgPerGold / 1000:F2} t/y, last year {f.LastYear * sim.Data.Defines.SilverKgPerGold / 1000:F2} t, manning {sim.MineManning(f.Province) * 100:F0}%, " +
                                  $"richness {sim.FieldRichness(f) * 100:F0}%, reserves {string.Join("/", f.Reserves.Select(r => (r * sim.Data.Defines.SilverKgPerGold / 1000).ToString("F0")))} t, extracted {f.Extracted * sim.Data.Defines.SilverKgPerGold / 1000:F0} t, prior {f.Prior:F2}");
        if (opts.TryGetValue("market", out var which))
        {
            int p = int.TryParse(which, out var id) ? id : Array.FindIndex(sim.Map.Provinces, x => x.Name.Equals(which, StringComparison.OrdinalIgnoreCase));
            int m = sim.MarketOf(p);
            if (m >= 0) Console.WriteLine(sim.MarketMoneyText(m));
        }
        Console.WriteLine($"State hash {SaveGame.StateHash(sim.State)}");
        return 0;
    }

    /// <summary>Output-weighted silver level of the markets whose towns lie in a band of the map's width (0..1).</summary>
    public static double BandLevel(Simulation sim, double from, double to)
    {
        var mm = sim.State.Money!;
        double w = 0, l = 0, width = sim.Map.Width;
        foreach (var mk in mm.Markets)
        {
            double x = sim.Map.Provinces[mk.Town].CenterX / width;
            if (x < from || x >= to) continue;
            w += mk.Output;
            l += mk.Output * mk.Level;
        }
        return w > 0 ? l / w : 1;
    }

    static void Line(Simulation sim, ref (double Mined, double Landed, double Drained, double Worn, int Year) prev)
    {
        var mm = sim.State.Money!;
        double kg = sim.Data.Defines.SilverKgPerGold;
        double dy = Math.Max(1, sim.Date.Year - prev.Year);
        double coin = mm.Markets.Sum(m => m.Coin), y = mm.Markets.Sum(m => m.Output), py = mm.Markets.Sum(m => m.Output * m.Level);
        double pop = 0;
        for (int p = 0; p < sim.Map.Count; p++) pop += sim.TotalPop(p);
        double mean = y > 0 ? py / y : 1, var = 0;
        foreach (var mk in mm.Markets) var += mk.Output * (mk.Level - mean) * (mk.Level - mean);
        double cv = y > 0 ? Math.Sqrt(var / y) / mean : 0;
        int largest = -1;
        double best = 0;
        foreach (var c in sim.State.Countries)
            if (c.Alive && sim.CountryPopulation(c.Id) > best) { best = sim.CountryPopulation(c.Id); largest = c.Id; }
        string realm = largest >= 0 ? $"{sim.State.Countries[largest].Tag} {sim.State.Countries[largest].Finance.Prices:F2} (coin {sim.State.Countries[largest].Finance.Coin * 100:F0}%)" : "";
        Console.WriteLine($" {sim.Date.Year}  {mean,5:F2}  {BandLevel(sim, 0, 1 / 3.0),5:F2}  {BandLevel(sim, 2 / 3.0, 1.01),5:F2}  {coin / mm.StartCoin * 100,5:F0}  {(pop > 0 ? coin * kg / pop : 0),6:F1}" +
                          $"  {(mm.Mined - prev.Mined) / dy * kg / 1000,9:F1}  {(mm.Landed - prev.Landed) / dy * kg / 1000,10:F1}  {(mm.Drained - prev.Drained) / dy * kg / 1000,11:F1}  {(mm.Worn - prev.Worn) / dy * kg / 1000,8:F1}" +
                          $"  {(coin > 0 ? 12 * py / coin : 0),8:F1}  {cv,4:F2}  {mm.Fields.Count(f => f.Known),3}/{mm.Fields.Count(f => f.Known && f.ExhaustedYear < 0),-3}  {realm}");
        prev = (mm.Mined, mm.Landed, mm.Drained, mm.Worn, sim.Date.Year);
        if (mm.Ledger is { } lg && sim.LedgerOn) LedgerLine(sim, lg);
        CrownLine(sim);
    }

    /// <summary>The crowns: income, treasuries, the AI's budget for its armies (at peace or war as each stands) and the men kept.</summary>
    static void CrownLine(Simulation sim)
    {
        double income = 0, treasury = 0, budget = 0, upkeep = 0, men = 0;
        foreach (var c in sim.State.Countries)
        {
            if (!c.Alive) continue;
            income += Math.Max(0, c.LastIncome);
            treasury += c.Treasury;
            budget += sim.AiMilitaryBudget(c);
            upkeep += sim.ArmyUpkeep(c.Id);
            men += sim.ArmiesOf(c.Id).Sum(a => a.Men);
        }
        Console.WriteLine($"        crowns: income {income:F0} g/m, treasuries {treasury:F0}, army budget {budget:F0} g/m ({budget / Math.Max(1e-9, income) * 100:F0}% of income), " +
                          $"army upkeep {upkeep:F0} g/m, men {men / 1000:F0}k");
    }

    /// <summary>The ledger (docs/design/money.md "The ledger"): metal by holder kind, owed, dues not collected, kind eaten, gold's price in silver.</summary>
    static void LedgerLine(Simulation sim, CoinLedger lg)
    {
        static (double S, double G) Sum(double[] a)
        {
            double s = 0, g = 0;
            for (int i = 0; i + 1 < a.Length; i += 2) { s += a[i]; g += a[i + 1]; }
            return (s, g);
        }
        string M((double S, double G) x) => $"{x.S + x.G:F0} ({x.G / Math.Max(1e-9, x.S + x.G) * 100:F0}% gold)";
        var co = (lg.Companies.Sum(c => c.Silver), lg.Companies.Sum(c => c.Gold));
        var mm = sim.State.Money!;
        double r0 = sim.Data.Defines.GoldSilverRatio, rMin = double.MaxValue, rMax = 0, rSum = 0, ySum = 0;
        for (int m = 0; m < mm.Markets.Count && m < lg.Ratio.Length; m++)
        {
            double r = lg.Ratio[m] * r0, y = mm.Markets[m].Output;
            rMin = Math.Min(rMin, r); rMax = Math.Max(rMax, r); rSum += r * y; ySum += y;
        }
        Console.WriteLine($"        ledger: crowns {M(Sum(lg.Crown))}, lords {M(Sum(lg.Lord))}, markets {M(Sum(lg.Market))}, banking houses {M(Sum(lg.Lender))}, " +
                          $"companies {M(co)}{(lg.Pops != null ? $", bands {M(Sum(lg.Pops))}" : "")}{(lg.Plate != null ? $", plate {M(Sum(lg.Plate))}" : "")}; owed {lg.Owed.Sum(o => o.Gold):F0} ({lg.Owed.Count}); since 1337: dues not collected {lg.DuesUncollected:F0}, " +
                          $"kind eaten {lg.KindConsumed:F0}; gold:silver {rMin:F1}-{rSum / Math.Max(1e-9, ySum):F1}-{rMax:F1}");
        if (lg.Owed.Count > 0)
            Console.WriteLine("        owed by: " + string.Join(", ", lg.Owed.GroupBy(o => ((HolderKind)o.PayerKind, (MoneyCause)o.Cause))
                .OrderByDescending(g => g.Sum(o => o.Gold)).Take(6).Select(g => $"{g.Key.Item1} {MoneyAccount.Describe(g.Key.Item2).Name} {g.Sum(o => o.Gold):F0} ({g.Count()})")));
        if (sim.WealthOn) WealthLine(sim);
        // Coinless markets (L9): how many, their share of output, the coin that has reached them since by transfers.
        int nc = 0;
        double yc = 0, cc = 0, open = 0;
        for (int m = 0; m < mm.Markets.Count; m++)
        {
            if (sim.MetalRegionAt(mm.Markets[m].Town).CoinUse) continue;
            nc++;
            yc += mm.Markets[m].Output;
            cc += mm.Markets[m].Coin;
            if (m * 2 + 1 < lg.Opening.Length) open += lg.Opening[m * 2] + lg.Opening[m * 2 + 1];
        }
        if (nc > 0)
            Console.WriteLine($"        coinless: {nc} markets, {yc / Math.Max(1e-9, ySum) * 100:F1}% of output; opened with {open:F0}, hold {cc:F0} now");
    }

    /// <summary>Wealth W1: the bands' coin per head and debts, and the year's dues, credit and land sales (world).</summary>
    static void WealthLine(Simulation sim)
    {
        var (coin, debt, people) = sim.WealthTotals();
        var parts = new List<string>();
        for (int b = 0; b < coin.Length; b++)
            parts.Add($"{Simulation.BandNames[b]} {people[b] / 1000:F1}M {coin[b] / Math.Max(1e-9, people[b]) * 1000:F2}/kh debt {debt[b]:F0}");
        Console.WriteLine("        bands (people, coin per thousand, debt): " + string.Join("; ", parts));
        double inc = sim.LordFlowTotal(LordFlow.Income);
        if (inc > 0)
            Console.WriteLine($"        lords since 1337: income {inc:F0}; " + string.Join(", ", Enumerable.Range(1, LordFlow.Count - 1).Select(k => $"{LordFlow.Names[k]} {sim.LordFlowTotal(k) / inc * 100:F1}%")) +
                              $"; plate held {sim.PlateHeld():F0}");
        var (nc, mcoin, bcoin) = sim.CoinlessCoin();
        if (nc > 0) Console.WriteLine($"        coinless markets {nc}: their markets' coin {mcoin:F4}, their bands' coin {bcoin:F4}");
        if (nc > 0) // where coin is not used, the metal held by region (markets and bands; value with gold at each market's price in silver)
            Console.WriteLine("        stranded metal by region: " + string.Join("; ", sim.CoinlessMetalByRegion().Select(kv =>
                $"{kv.Key} {kv.Value.Markets} markets {kv.Value.Value:F0} (gold {kv.Value.Gold:F1})")));
        if (sim.WeightFlows.Count > 0)
        {
            // Metal by weight across the edges of the coinless regions since the run began (trade paid by weight, bullion
            // carried, and W1's rule when it runs): out of each coinless region by destination, and in.
            foreach (var region in sim.WeightFlows.Keys.SelectMany(k => new[] { k.From, k.To }).Distinct().Where(r => sim.Data.Defines.MetalRegions.Any(x => x.Id == r && !x.CoinUse)).ToList())
            {
                var outs = sim.WeightFlows.Where(kv => kv.Key.From == region).Select(kv => $"{kv.Key.To} {kv.Value.Value:F0} (gold {kv.Value.Gold:F1})");
                var ins = sim.WeightFlows.Where(kv => kv.Key.To == region).Select(kv => $"{kv.Key.From} {kv.Value.Value:F0} (gold {kv.Value.Gold:F1})");
                Console.WriteLine($"        metal out of {region} since the start: " + string.Join("; ", outs) + "; in from " + string.Join("; ", ins));
            }
        }
        if (sim.FirmCount > 0)
        {
            // The named firms (WealthFirms.cs): capital paid in, coin, deposits; since the opening, margin earned, interest credited, dividends.
            var firms = new List<string>();
            double cap = 0, dep = 0;
            for (int i = 0; i < sim.FirmCount; i++)
            {
                var f = sim.FirmAt(i)!;
                cap += f.Capital; dep += sim.FirmDeposits(i);
                firms.Add($"{f.Id} capital {f.Capital:F0} stock {sim.FirmStock(i):F0} coin {sim.FirmCoin(i):F0} deposits {sim.FirmDeposits(i):F0} ({f.Deposits.Count} lords) earned {f.Earned:F0} interest {f.Interest:F0} dividends {f.Dividends:F0}"
                    + (f.FailedDay >= 0 ? $" FAILED {new Sim.Date(f.FailedDay)} (lost {f.WrittenOff:F0})" : ""));
            }
            Console.WriteLine($"        firms (deposits/capital {dep / Math.Max(1e-9, cap):F2}): " + string.Join("; ", firms));
        }
        if (sim.GuildCount > 0)
        {
            // The guilds (WealthGuilds.cs): how many, held councils, masters' share in their towns, entry since the opening.
            double entered = 0, sons = 0, refused = 0, fees = 0, aid = 0, chest = 0, s4 = 0, s4g = 0, pr = 0, prg = 0;
            int council = 0, plagues = 0, relief = 0;
            for (int i = 0; i < sim.GuildCount; i++)
            {
                var g = sim.GuildAt(i)!;
                entered += g.Entered; sons += g.Sons; refused += g.Refused; fees += g.Fees; aid += g.Aid; chest += sim.GuildChest(i);
                double prem = sim.GuildPremium(i);
                pr += prem;
                if (g.Council) { council++; s4g += sim.State.Money!.Wealth!.People[g.Town * Sim.State.WealthState.Bands + 4]; prg += prem; }
                plagues += g.Plagues;
                if (g.Relief > 0) relief++;
                s4 += sim.State.Money!.Wealth!.People[g.Town * Sim.State.WealthState.Bands + 4];
            }
            var (gm, am) = sim.GuildMasters();
            Console.WriteLine($"        guilds {sim.GuildCount} ({council} hold the council, {relief} easing entry now; plagues seen {plagues}): masters' share in their towns {s4 / sim.GuildCount:F3} (where the guild holds the council {s4g / Math.Max(1, council):F3}, elsewhere {(s4 - s4g) / Math.Max(1, sim.GuildCount - council):F3}; a master's income a head against a journeyman's {prg / Math.Max(1, council):F2} and {(pr - prg) / Math.Max(1, sim.GuildCount - council):F2}), "
                + $"masters in guild towns {gm / Math.Max(1e-9, am):P0} of all; since the start {entered:F1}k entered by the fee, {sons:F1}k sons, {refused:F1}k journeyman-years waiting with the term served; fees {fees:F0}, aid {aid:F0}, chests {chest:F0}");
        }
        if (sim.LedgerOn)
        {
            // Gold by weight held in the Maghrib and in Egypt (markets and bands), where the Sahel's gold is to arrive.
            double Held(Func<double, double, bool> inBox)
            {
                double gsum = 0;
                var mm = sim.State.Money!.Markets;
                for (int m = 0; m < mm.Count; m++)
                {
                    var pr = sim.Map.Provinces[mm[m].Town];
                    if (pr.Lat is not double la || pr.Lon is not double lo || !inBox(la, lo)) continue;
                    gsum += sim.Balance(Holder.Market(m), Metal.Gold);
                }
                if (sim.WealthOn)
                    for (int p = 0; p < sim.Map.Count; p++)
                    {
                        var pr = sim.Map.Provinces[p];
                        if (pr.Sea || pr.Lat is not double la || pr.Lon is not double lo || !inBox(la, lo)) continue;
                        for (int b = 0; b < WealthState.Bands; b++) gsum += sim.Balance(Holder.Band(p, b), Metal.Gold);
                    }
                return gsum;
            }
            Console.WriteLine($"        gold by weight held: the Maghrib {Held((la, lo) => la is >= 27 and <= 38 && lo is >= -10 and <= 12):F1}, Egypt {Held((la, lo) => la is >= 22 and <= 32 && lo is >= 25 and <= 36):F1}");
        }
        double Y(int k)
        {
            double s = 0;
            for (int p = 0; p < sim.Map.Count; p++) s += sim.WealthCount(p, k, lastYear: true);
            return s;
        }
        double dc = Y(WealthCounter.DuesCoin), dk = Y(WealthCounter.DuesKind), dl = Y(WealthCounter.DuesLabour);
        Console.WriteLine($"        last year: dues coin {dc:F0}, kind {dk:F0}, labour {dl:F0} ({Y(WealthCounter.LabourDays) / 1000:F1}M days); arrears added {Y(WealthCounter.ArrearsAdded):F0}, paid {Y(WealthCounter.ArrearsPaid):F0}; " +
                          $"village loans {Y(WealthCounter.LoansMade):F0}, repaid {Y(WealthCounter.LoansRepaid):F0}, interest {Y(WealthCounter.InterestPaid):F0}, written off {Y(WealthCounter.WrittenOff):F0}; " +
                          $"land sold {Y(WealthCounter.LandSold):F0} gold ({Y(WealthCounter.LandShareSold):F2} provinces' peasant land), people down a band {Y(WealthCounter.PeopleDown):F0}k; " +
                          $"tithe coin {Y(WealthCounter.TitheCoin):F0}, kind {Y(WealthCounter.TitheKind):F0}, unpaid {Y(WealthCounter.TitheUnpaid):F0}; kind sold {Y(WealthCounter.KindSold):F0}");
    }
}
