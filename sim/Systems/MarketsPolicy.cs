using Sim.State;

namespace Sim;

/// <summary>
/// Trade policy (docs/design/markets.md): duties, staples, embargoes and tolls as commands for the player and the AI,
/// and the AI's reasons. Duties are collected on flows that cross a border (Markets.cs, <c>TryFlow</c>).
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ commands

    public string? CannotSetDuty(int c, string good, bool export, double rate)
    {
        if (!MarketsOn) return "Markets are not in this game (markets_enabled)";
        int g = Data.MarketGoods.IndexOf(good);
        if (g < 0) return $"No market good '{good}'";
        if (!double.IsFinite(rate) || rate < 0 || rate > D.DutyMax) return $"A duty must be between 0 and {D.DutyMax * 100:F0}%";
        return null;
    }

    CommandResult DoSetDuty(SetDutyCmd d)
    {
        var why = CannotSetDuty(d.Country, d.Good, d.Export, d.Rate);
        if (why != null) return CommandResult.Fail(why);
        int g = Data.MarketGoods.IndexOf(d.Good);
        var t = TradeOf(d.Country);
        var arr = d.Export ? t.ExportDuty : t.ImportDuty;
        int idx = (d.Export ? 0 : Data.MarketGoods.Count) + g;
        if (Math.Abs(arr[g] - d.Rate) > 1e-9)
        {
            // Remember what trade was like before the change, to see how it moves (AI).
            t.DutyBefore[idx] = arr[g];
            t.BaseBefore[idx] = DutyBase(d.Country, g, d.Export);
            t.DutyChanged[idx] = State.Day;
        }
        arr[g] = d.Rate;
        EconomyVersion++;
        return CommandResult.Done($"{(d.Export ? "Export" : "Import")} duty on {Data.MarketGoods[g].Name.ToLowerInvariant()} set to {d.Rate * 100:F0}%.");
    }

    public string? CannotSetStaple(int c, string good, int town)
    {
        if (!MarketsOn) return "Markets are not in this game (markets_enabled)";
        if (Data.MarketGoods.IndexOf(good) < 0) return $"No market good '{good}'";
        if (town < 0) return null;
        int m = MarketOf(town);
        if (m < 0 || State.Markets!.List[m].Town != town) return "The staple must be a market town";
        if (State.Provinces[town].Owner != c || State.Provinces[town].Controller != c) return "The staple must be a town we own and hold";
        return null;
    }

    CommandResult DoSetStaple(SetStapleCmd s)
    {
        var why = CannotSetStaple(s.Country, s.Good, s.Town);
        if (why != null) return CommandResult.Fail(why);
        int g = Data.MarketGoods.IndexOf(s.Good);
        TradeOf(s.Country).Staple[g] = s.Town;
        EconomyVersion++;
        string name = Data.MarketGoods[g].Name.ToLowerInvariant();
        return CommandResult.Done(s.Town < 0 ? $"The {name} staple is lifted: exports may leave from any of our markets."
            : $"All {name} exports must now leave through {ProvinceName(s.Town)}.");
    }

    /// <summary>Bit mask of the goods named: one market good id, or "all".</summary>
    public int GoodsMask(string good)
    {
        if (good == "all") return (1 << Data.MarketGoods.Count) - 1;
        int g = Data.MarketGoods.IndexOf(good);
        return g < 0 ? 0 : 1 << g;
    }

    public string? CannotSetEmbargo(int c, int target, string good)
    {
        if (!MarketsOn) return "Markets are not in this game (markets_enabled)";
        if (target < 0 || target >= State.Countries.Count || target == c) return "No such country";
        if (GoodsMask(good) == 0) return $"No market good '{good}'";
        return null;
    }

    CommandResult DoSetEmbargo(SetEmbargoCmd e) => SetEmbargo(e.Country, e.Target, GoodsMask(e.Good), e.On, e.Reason ?? "", CannotSetEmbargo(e.Country, e.Target, e.Good) ?? (e.On ? KnownRefusal(e.Country, e.Target, KnownPurpose.Embargo) : null));

    CommandResult SetEmbargo(int c, int target, int mask, bool on, string reason, string? why = null)
    {
        if (why != null) return CommandResult.Fail(why);
        var t = TradeOf(c);
        var e = t.Embargoes.Find(x => x.Target == target);
        if (on)
        {
            if (e == null) t.Embargoes.Add(e = new Embargo { Target = target, Since = State.Day });
            e.Goods |= mask;
            if (reason.Length > 0) e.Reason = reason;
        }
        else if (e != null)
        {
            e.Goods &= ~mask;
            if (e.Goods == 0) t.Embargoes.Remove(e);
        }
        EconomyVersion++;
        string what = mask == (1 << Data.MarketGoods.Count) - 1 ? "all goods" : GoodsNames(mask);
        string text = on ? $"{CountryName(c)} embargoes {what} to {CountryName(target)}." : $"{CountryName(c)} lifts its embargo on {what} to {CountryName(target)}.";
        if (IsPlayer(target) || IsPlayer(c)) Post(on ? MessageKind.Bad : MessageKind.Info, text + (reason.Length > 0 ? " " + reason : ""), c, target);
        return CommandResult.Done(text);
    }

    public string GoodsNames(int mask)
    {
        var names = new List<string>();
        for (int g = 0; g < Data.MarketGoods.Count; g++) if ((mask >> g & 1) != 0) names.Add(Data.MarketGoods[g].Name.ToLowerInvariant());
        return string.Join(", ", names);
    }

    public string? CannotSetToll(int c, int town, double rate)
    {
        if (!MarketsOn) return "Markets are not in this game (markets_enabled)";
        var mk = Market(MarketOf(town));
        if (mk == null || mk.Town != town) return "Not a market town";
        if (TollReceiver(town) != c) return "Only whoever holds the town sets its toll";
        if (!double.IsFinite(rate) || rate < 0 || rate > D.TollMax) return $"A toll must be between 0 and {D.TollMax * 100:F0}%";
        return null;
    }

    CommandResult DoSetToll(SetTollCmd s)
    {
        var why = CannotSetToll(s.Country, s.Town, s.Rate);
        if (why != null) return CommandResult.Fail(why);
        Market(MarketOf(s.Town))!.Toll = s.Rate;
        EconomyVersion++;
        return CommandResult.Done($"The toll at {ProvinceName(s.Town)} is now {s.Rate * 100:F1}%.");
    }

    /// <summary>Monthly: staples that are no longer our market towns lapse; embargoes on countries that are gone end.</summary>
    void TradePolicyUpkeep()
    {
        foreach (var c in State.Countries)
        {
            var t = c.Trade;
            if (t == null) continue;
            for (int g = 0; g < t.Staple.Length; g++)
            {
                int s = t.Staple[g];
                if (s < 0) continue;
                var mk = Market(MarketOf(s));
                if (mk == null || mk.Town != s || State.Provinces[s].Controller != c.Id) t.Staple[g] = -1;
            }
            for (int k = t.Embargoes.Count - 1; k >= 0; k--)
            {
                int target = t.Embargoes[k].Target;
                if (target < 0 || target >= State.Countries.Count || !State.Countries[target].Alive) t.Embargoes.RemoveAt(k);
            }
        }
    }

    // ------------------------------------------------------------------ trade of a country, from last month's flows

    /// <summary>A country's trade across its borders last month (gold) by good, from the recorded flows.</summary>
    public sealed class CountryTradeSums
    {
        public double[] Exports = Array.Empty<double>(), Imports = Array.Empty<double>();
        /// <summary>Per good: value-weighted share of a duty borne at home (export: our sellers; import: our buyers).</summary>
        public double[] HomeShareExport = Array.Empty<double>(), HomeShareImport = Array.Empty<double>();
        /// <summary>Per good: the market of ours that exported most, and how much.</summary>
        public int[] TopExporter = Array.Empty<int>();
        public double[] TopExports = Array.Empty<double>();
        public double TotalExports;
    }

    /// <summary>
    /// Last month's trade across borders for every country, from one pass over the flows (derived, never saved). Built
    /// once a month on first use; its buffers are kept and cleared, not reallocated.
    /// </summary>
    sealed class TradeTable
    {
        public int Countries, Goods;
        public bool Valid;
        /// <summary>Per country × good: exports and imports (gold), and the value-weighted share of a duty borne at home.</summary>
        public double[] Exports = Array.Empty<double>(), Imports = Array.Empty<double>(), HomeExport = Array.Empty<double>(), HomeImport = Array.Empty<double>();
        /// <summary>Per exporter × importer: value; per exporter × importer × good: value.</summary>
        public double[] Pair = Array.Empty<double>();
        public Dictionary<long, double> PairGood = new();
        /// <summary>Per country × good: the market of ours that exported most, and how much.</summary>
        public int[] TopExporter = Array.Empty<int>();
        public double[] TopExports = Array.Empty<double>();
        public double[] ByMarket = Array.Empty<double>();
        public int[] ExporterOf = Array.Empty<int>();
    }

    readonly TradeTable tradeTable = new();
    readonly CountryTradeSums tradeSums = new();
    readonly List<int> enemiesScratch = new();

    /// <summary>Marks last month's trade table stale (a new month's flows).</summary>
    void InvalidateTradeTable() => tradeTable.Valid = false;

    TradeTable Table()
    {
        var t = tradeTable;
        int ng = Data.MarketGoods.Count, nc = State.Countries.Count;
        if (t.Valid && t.Countries == nc && t.Goods == ng) return t; // new countries (risings) rebuild it
        var ms = State.Markets;
        int nm = ms?.List.Count ?? 0;
        if (t.Countries != nc || t.Goods != ng)
        {
            t.Countries = nc; t.Goods = ng;
            t.Exports = new double[nc * ng]; t.Imports = new double[nc * ng]; t.HomeExport = new double[nc * ng]; t.HomeImport = new double[nc * ng];
            t.Pair = new double[nc * nc]; t.TopExporter = new int[nc * ng]; t.TopExports = new double[nc * ng];
        }
        else
        {
            Array.Clear(t.Exports); Array.Clear(t.Imports); Array.Clear(t.HomeExport); Array.Clear(t.HomeImport);
            Array.Clear(t.Pair); Array.Clear(t.TopExports);
        }
        Array.Fill(t.TopExporter, -1);
        t.PairGood.Clear();
        if (t.ByMarket.Length != nm * ng) { t.ByMarket = new double[nm * ng]; t.ExporterOf = new int[nm]; }
        else Array.Clear(t.ByMarket);
        Array.Fill(t.ExporterOf, -1);
        if (ms != null)
        {
            foreach (var f in ms.Flows)
            {
                int ca = f.FromCountry, cb = f.ToCountry;
                if (ca == cb || ca < 0 || cb < 0 || ca >= nc || cb >= nc) continue;
                int g = f.Good;
                t.Exports[ca * ng + g] += f.Value;
                t.Imports[cb * ng + g] += f.Value;
                t.HomeExport[ca * ng + g] += f.Value * HomeShare(f, true);
                t.HomeImport[cb * ng + g] += f.Value * HomeShare(f, false);
                t.Pair[ca * nc + cb] += f.Value;
                long key = ((long)ca * nc + cb) * ng + g;
                t.PairGood[key] = t.PairGood.GetValueOrDefault(key) + f.Value;
                t.ByMarket[f.From * ng + g] += f.Value;
                t.ExporterOf[f.From] = ca;
            }
            for (int m = 0; m < nm; m++)
            {
                int c = t.ExporterOf[m];
                if (c < 0) continue;
                for (int g = 0; g < ng; g++)
                    if (t.ByMarket[m * ng + g] > t.TopExports[c * ng + g]) { t.TopExports[c * ng + g] = t.ByMarket[m * ng + g]; t.TopExporter[c * ng + g] = m; }
            }
        }
        t.Valid = true;
        return t;
    }

    /// <summary>A country's trade by good last month. The result is a shared buffer: read it before the next call.</summary>
    public CountryTradeSums TradeSums(int c)
    {
        int ng = Data.MarketGoods.Count;
        var t = Table();
        var s = tradeSums;
        if (s.Exports.Length != ng)
        {
            s.Exports = new double[ng]; s.Imports = new double[ng]; s.HomeShareExport = new double[ng]; s.HomeShareImport = new double[ng];
            s.TopExporter = new int[ng]; s.TopExports = new double[ng];
        }
        s.TotalExports = 0;
        for (int g = 0; g < ng; g++)
        {
            int i = c * ng + g;
            s.Exports[g] = t.Exports[i];
            s.Imports[g] = t.Imports[i];
            s.TotalExports += t.Exports[i];
            s.HomeShareExport[g] = t.Exports[i] > 0 ? t.HomeExport[i] / t.Exports[i] : 0.5;
            s.HomeShareImport[g] = t.Imports[i] > 0 ? t.HomeImport[i] / t.Imports[i] : 0.5;
            s.TopExporter[g] = t.TopExporter[i];
            s.TopExports[g] = t.TopExports[i];
        }
        return s;
    }

    /// <summary>Taxed trade a duty falls on (gold a month): the realm's exports or imports of the good last month.</summary>
    double DutyBase(int c, int g, bool export)
    {
        var s = TradeSums(c);
        return export ? s.Exports[g] : s.Imports[g];
    }

    /// <summary>
    /// Incidence of a duty on a flow: the share borne at home, from how fast each end's price moves with the quantity
    /// (price / (elasticity × available)). For an export, the exporter's sellers bear m·dA / (m·dA + dB); for an import,
    /// the importer's buyers bear dB / (m·dA + dB). A small market facing a large one bears most of it.
    /// </summary>
    public double HomeShare(LinkFlow f, bool export)
    {
        double dA = PriceSlope(f.From, f.Good), dB = PriceSlope(f.To, f.Good);
        double m = 1 + f.Toll + f.DutyOut + f.DutyIn;
        double sum = m * dA + dB;
        if (sum <= 0) return 0.5;
        return export ? m * dA / sum : dB / sum;
    }

    /// <summary>How fast a market's price moves per unit of a good: price / (elasticity × available).</summary>
    double PriceSlope(int m, int g)
    {
        var mk = Market(m);
        if (mk == null) return 0;
        double a = Math.Max(1e-6, mk.Avail[g]);
        return mk.Price[g] / (Data.MarketGoods[g].Elasticity * a);
    }

    // ------------------------------------------------------------------ AI

    /// <summary>
    /// Monthly, from the country's strategic update. Duties by expected revenue against the anger of the subjects who
    /// bear them (growers for export duties, towns for import duties), which grows faster than the rate; a staple for a
    /// good whose customs are a large share of revenue; a coercive embargo in war on a partner who depends on us for a
    /// good, matters little to our trade and sells to our enemy.
    /// </summary>
    public void AiConsiderTrade(int c)
    {
        if (!MarketsOn || !State.Countries[c].Alive) return;
        if (Profiler == null) AiTrade(c); else Run("  ai_trade", () => AiTrade(c));
    }

    void AiTrade(int c)
    {
        var t = TradeOf(c);
        var sums = TradeSums(c);
        AiDuties(c, t, sums);
        AiStaples(c, t, sums);
        AiEmbargoes(c, t, sums);
    }

    void AiDuties(int c, CountryTrade t, CountryTradeSums s)
    {
        int ng = Data.MarketGoods.Count;
        var country = State.Countries[c];
        double need = AtWarAny(c) || InFinancialStraits(c) ? 2 : 1;
        double w = D.AiDutyAngerWeight / need;
        for (int dir = 0; dir < 2; dir++)
        {
            bool export = dir == 0;
            for (int g = 0; g < ng; g++)
            {
                if (g == FoodGood) continue; // grain policies are the harvest's (bans), not duties
                int idx = dir * ng + g;
                if (t.DutyChanged[idx] >= 0 && State.Day - t.DutyChanged[idx] < D.AiDutyReviewMonths * 30) continue;
                double rate = export ? t.ExportDuty[g] : t.ImportDuty[g];
                double baseNow = export ? s.Exports[g] : s.Imports[g];
                if (baseNow < D.AiDutyMinBase && rate <= 0) continue;
                bool staple = export && t.Staple[g] >= 0;
                double collect = staple ? 1 : 1 - D.CustomsSmuggling;
                double h = export ? s.HomeShareExport[g] : s.HomeShareImport[g];
                // How the taxed trade moved after the last change, or, before any, what the markets' price law gives:
                // the duty raises the importers' price by their share of it, and they buy less by the good's
                // elasticity; the value is counted at the exporters' price, which falls by their share.
                double importers = export ? 1 - h : h;
                double eta = Data.MarketGoods[g].Elasticity * importers + (1 - importers);
                double dr = rate - t.DutyBefore[idx];
                if (t.DutyChanged[idx] >= 0 && Math.Abs(dr) > 1e-6 && t.BaseBefore[idx] > 0 && baseNow > 0)
                    eta = Math.Clamp(-Math.Log(baseNow / t.BaseBefore[idx]) / dr, 0.2, 20);
                double Utility(double r)
                {
                    double b = baseNow * Math.Exp(-eta * (r - rate));
                    return collect * r * b - w * h * r * b * (1 + r / 0.2);
                }
                double now = Utility(rate);
                double up = Math.Min(D.AiDutyMax, rate + D.AiDutyStep), down = Math.Max(0, rate - D.AiDutyStep);
                double uUp = Utility(up), uDown = Utility(down);
                double threshold = 0.02 * Math.Max(0.1, baseNow * 0.05);
                double target = rate;
                if (up > rate && uUp > now + threshold && uUp >= uDown) target = up;
                else if (down < rate && uDown > now + threshold) target = down;
                if (Math.Abs(target - rate) < 1e-9) continue;
                string name = Data.MarketGoods[g].Name.ToLowerInvariant();
                t.Reason = $"{(export ? "Export" : "Import")} duty on {name} {(target > rate ? "raised" : "lowered")} to {target * 100:F0}%: " +
                           $"expected revenue {Breakdown.Num(collect * target * baseNow * Math.Exp(-eta * (target - rate)), 1)} gold a month " +
                           $"against {(export ? "our growers'" : "our towns'")} loss ({h * 100:F0}% of it falls on them)" + (need > 1 ? "; we need money." : ".");
                Execute(new SetDutyCmd(c, Data.MarketGoods[g].Id, export, Math.Round(target, 4)));
            }
        }
    }

    void AiStaples(int c, CountryTrade t, CountryTradeSums s)
    {
        double revenue = Math.Max(0, State.Countries[c].LastIncome);
        for (int g = 0; g < t.Staple.Length; g++)
        {
            if (t.Staple[g] >= 0 || s.TopExporter[g] < 0) continue;
            if (t.CustomsByGood[g] <= D.AiStapleRevenueShare * revenue || revenue <= 0) continue;
            int town = State.Markets!.List[s.TopExporter[g]].Town;
            if (CannotSetStaple(c, Data.MarketGoods[g].Id, town) != null) continue;
            t.Reason = $"Staple for {Data.MarketGoods[g].Name.ToLowerInvariant()} at {ProvinceName(town)}: its customs are " +
                       $"{t.CustomsByGood[g] / revenue * 100:F0}% of our revenue, and a staple stops the smuggling.";
            Execute(new SetStapleCmd(c, Data.MarketGoods[g].Id, town));
        }
    }

    void AiEmbargoes(int c, CountryTrade t, CountryTradeSums s)
    {
        int ng = Data.MarketGoods.Count;
        bool atWar = AtWarAny(c);
        // Lift embargoes once the wars are over, or when they have run long enough.
        for (int k = t.Embargoes.Count - 1; k >= 0; k--)
        {
            var e = t.Embargoes[k];
            if (e.Reason.Length == 0) continue; // the player's own or a set policy: not the AI's to lift
            if (!atWar || State.Day - e.Since > D.AiEmbargoMaxYears * 365)
                Execute(new SetEmbargoCmd(c, e.Target, "all", false, atWar ? "It has run its course." : "The war is over."));
        }
        if (!atWar || s.TotalExports <= 0) return;
        var table = Table();
        int nc = table.Countries;
        var enemies = enemiesScratch;
        enemies.Clear();
        for (int e = 0; e < nc; e++) if (e != c && AtWar(c, e)) enemies.Add(e);
        for (int target = 0; target < nc; target++)
        {
            double to = table.Pair[c * nc + target];
            if (target == c || to <= 0 || !State.Countries[target].Alive || AtWar(c, target)) continue;
            if (KnownRefusal(c, target, KnownPurpose.Embargo) != null) continue; // known world (KW1): who their merchants are
            if (to / s.TotalExports >= D.AiEmbargoMaxShare) continue;
            bool sellsToEnemy = false;
            foreach (int e in enemies) if (table.Pair[target * nc + e] > 0) { sellsToEnemy = true; break; }
            if (!sellsToEnemy) continue;
            for (int g = 0; g < ng; g++)
            {
                if (g == FoodGood) continue;
                double all = table.Imports[target * ng + g], ours = table.PairGood.GetValueOrDefault(((long)c * nc + target) * ng + g);
                if (all <= 0 || ours / all <= D.AiEmbargoDependence || ours < D.AiDutyMinBase) continue;
                var e = t.Embargoes.Find(x => x.Target == target);
                if (e != null && (e.Goods >> g & 1) != 0) continue;
                string reason = $"{CountryName(target)} gets {ours / all * 100:F0}% of its {Data.MarketGoods[g].Name.ToLowerInvariant()} from us, " +
                                $"takes only {to / s.TotalExports * 100:F0}% of our exports, and trades with our enemy.";
                t.Reason = "Embargo: " + reason;
                Execute(new SetEmbargoCmd(c, target, Data.MarketGoods[g].Id, true, reason));
            }
        }
    }
}
