using System.Text;
using Sim.State;

namespace Sim;

/// <summary>
/// Tooltips for the markets (pillar 4: every number can be explained). Each recomputes the number from the saved
/// state with the same functions the monthly update used, so the explanation and the value agree.
/// </summary>
public sealed partial class Simulation
{
    static string N(double v, int d = 2) => Breakdown.Num(v, d);

    /// <summary>Normal availability the price is set against: demand × (1 + months of stock), or food to the harvest.</summary>
    public double MarketNorm(int m, int g)
    {
        var mk = Market(m);
        if (mk == null) return 0;
        return Data.MarketGoods[g].Food ? mk.Demand[g] * MonthsToHarvest(Date.Month) : mk.Demand[g] * (1 + Data.MarketGoods[g].Cover);
    }

    /// <summary>The price of a good in a market, recomputed from what was available against the normal (equals the saved price).</summary>
    public double MarketPrice(int m, int g, Breakdown? b = null)
    {
        var mk = Market(m);
        if (mk == null) return 1;
        var def = Data.MarketGoods[g];
        double norm = MarketNorm(m, g), a = mk.Avail[g];
        double price = PriceAt(g, a, norm);
        if (b != null)
        {
            if (def.Food)
            {
                b.Base($"Food in hand {N(a, 1)}k rations against {N(norm, 1)}k to feed everyone to the harvest", a);
                b.Note($"Ration {N(norm > 0 ? a / norm * D.FoodNormalRation : 0)} a head a year (normal {N(D.FoodNormalRation)}): the harvest's price law");
            }
            else
            {
                b.Base("Available after trade", a);
                b.Note($"Normal: {N(mk.Demand[g])} a month × (1 + {N(def.Cover, 0)} months of stock) = {N(norm)}");
                if (norm > 0) b.Note($"Available / normal = {N(a / norm)} → price ×{N(price)} (elasticity {N(def.Elasticity, 1)}; bounds {N(D.MarketPriceMin, 1)}–{N(D.MarketPriceMax, 1)})");
            }
        }
        return price;
    }

    /// <summary>"Wool in Ghent 1.42: ..." — the price with its reasons: supply, demand, stock cover, trade by partner, embargoes.</summary>
    public string MarketPriceTip(int m, int g)
    {
        var mk = Market(m);
        if (mk == null) return "";
        var def = Data.MarketGoods[g];
        var sb = new StringBuilder();
        double price = MarketPrice(m, g);
        sb.Append($"{def.Name} in {ProvinceName(mk.Town)}: ×{N(price)} of the base price");
        if (def.Food)
        {
            sb.Append($"\n  Food in hand {N(mk.Avail[g], 1)}k rations for {N(mk.Demand[g] * 12, 1)}k a year of normal eating;")
              .Append($" {MonthsToHarvest(Date.Month)} months to the harvest");
            sb.Append($"\n  Last harvest here {N(mk.Supply[g] * 12, 1)}k rations");
        }
        else
        {
            double made = mk.Supply[g], sent = mk.Exports[g];
            double held = mk.Avail[g] + sent - made;
            sb.Append($"\n  Made here {N(made)} + from stock and arrivals {N(held)} − sent away {N(sent)} = {N(mk.Avail[g])} available");
            var (people, inputs) = DemandParts(m, g);
            sb.Append($"\n  Normal demand {N(mk.Demand[g])} a month" + (inputs > 0.005 ? $" (people {N(people)}, workshops {N(inputs)})" : "") +
                      $", normal stock {N(def.Cover, 0)} months");
            double norm = MarketNorm(m, g);
            if (norm > 0)
                sb.Append($"\n  Stock covers {N(mk.Avail[g] / Math.Max(1e-9, mk.Demand[g]), 1)} months against a normal {N(1 + def.Cover, 0)}: ×{N(price)} (elasticity {N(def.Elasticity, 1)})");
            sb.Append($"\n  Used {N(mk.Consumed[g])} ({N(mk.Met[g] * 100, 0)}% of normal), spoiled {N(mk.Spoiled[g])}, left {N(mk.Stock[g])}");
        }
        var flows = State.Markets!.Flows;
        var ins = flows.Where(f => f.To == m && f.Good == g).OrderByDescending(f => f.Amount).Take(4).ToList();
        var outs = flows.Where(f => f.From == m && f.Good == g).OrderByDescending(f => f.Amount).Take(4).ToList();
        foreach (var f in ins)
            sb.Append($"\n  Bought in from {ProvinceName(Market(f.From)!.Town)}: {N(f.Amount)} at {N(f.PriceFrom)}" + LandedParts(f) + $" = {N(f.Landed)} (arrives next month)");
        foreach (var f in outs)
            sb.Append($"\n  Sent to {ProvinceName(Market(f.To)!.Town)}: {N(f.Amount)}, landed there at {N(f.Landed)} against {N(f.PriceTo)}");
        if (mk.Arriving[g] > 0 && ins.Count == 0) sb.Append($"\n  On the way here: {N(mk.Arriving[g])}");
        foreach (var e in EmbargoesOn(m, g)) sb.Append("\n  " + e);
        return sb.ToString();
    }

    string LandedParts(LinkFlow f)
    {
        var sb = new StringBuilder();
        if (f.Toll > 0) sb.Append($" + toll {N(f.Toll * 100, 1)}%");
        int ca = MarketCountry(f.From), cb = MarketCountry(f.To);
        if (f.DutyOut > 0) sb.Append($" + {CountryName(ca)}'s export duty {N(f.DutyOut * 100, 0)}%");
        if (f.DutyIn > 0) sb.Append($" + {CountryName(cb)}'s import duty {N(f.DutyIn * 100, 0)}%");
        sb.Append($" + carriage {N(f.Carriage, 3)}");
        return sb.ToString();
    }

    /// <summary>Normal demand split between people and workshops' inputs (now).</summary>
    (double People, double Inputs) DemandParts(int m, int g)
    {
        var mk = Market(m);
        if (mk == null) return (0, 0);
        double inputs = 0;
        foreach (int p in ProvincesOfMarket(m))
        {
            var j = Jobs(p);
            foreach (var f in j.Fills)
            {
                var t = j.Slots[f.Slot].Trade;
                if (t == null || t.Input != g) continue;
                inputs += f.Workers * j.Slots[f.Slot].Output * t.InputPerUnit;
            }
        }
        inputs = Math.Min(inputs, mk.Demand[g]);
        return (mk.Demand[g] - inputs, inputs);
    }

    /// <summary>Embargoes that stop a good reaching this market or leaving it, in words.</summary>
    public List<string> EmbargoesOn(int m, int g)
    {
        var res = new List<string>();
        int c = MarketCountry(m);
        if (c < 0) return res;
        foreach (var other in State.Countries)
        {
            if (other.Trade == null) continue;
            foreach (var e in other.Trade.Embargoes)
                if (e.Target == c && (e.Goods >> g & 1) != 0)
                    res.Add($"Embargo by {other.Name}: no {Data.MarketGoods[g].Name.ToLowerInvariant()} from its markets" + (e.Reason.Length > 0 ? $" ({e.Reason})" : ""));
        }
        var own = State.Countries[c];
        if (own.Trade != null)
        {
            foreach (var e in own.Trade.Embargoes)
                if ((e.Goods >> g & 1) != 0) res.Add($"Our embargo: none sent to {CountryName(e.Target)}");
            if (g < own.Trade.Staple.Length && own.Trade.Staple[g] >= 0 && own.Trade.Staple[g] != Market(m)!.Town)
                res.Add($"Staple: exports abroad must leave through {ProvinceName(own.Trade.Staple[g])}");
        }
        if (g == FoodGood && own.GrainExportBan) res.Add("Grain exports banned: no food leaves the realm");
        return res;
    }

    /// <summary>A link's flow: the price gap against carriage, tolls and duties, and what was paid.</summary>
    public string LinkFlowTip(LinkFlow f)
    {
        var def = Data.MarketGoods[f.Good];
        var l = MarketLinks.Count > f.Link ? MarketLinks[f.Link] : null;
        string from = ProvinceName(Market(f.From)!.Town), to = ProvinceName(Market(f.To)!.Town);
        var sb = new StringBuilder();
        sb.Append($"{def.Name}, {from} → {to}: {N(f.Amount)} {(def.Food ? "k rations" : "units")} worth {N(f.Value)} gold");
        if (l != null) sb.Append($" by {l.Mode.ToString().ToLowerInvariant()}, {N(l.Days, 0)} days");
        sb.Append($"\n  Price in {from} {N(f.PriceFrom)}; landed in {to}: {N(f.PriceFrom)}" + LandedParts(f) + $" = {N(f.Landed)}");
        sb.Append($"\n  Price in {to} {N(f.PriceTo)} beats it by {N(f.PriceTo - f.Landed)}: merchants move half the quantity that would close the gap");
        sb.Append($"\n  Paid: toll {N(f.TollPaid)}");
        if (f.CustomsOut > 0) sb.Append($", export customs {N(f.CustomsOut)} ({CountryName(MarketCountry(f.From))})");
        if (f.CustomsIn > 0) sb.Append($", import customs {N(f.CustomsIn)} ({CountryName(MarketCountry(f.To))})");
        sb.Append($"; merchants' margin {N(f.Margin)} gold");
        sb.Append($"\n  Who bears a duty here: sellers in {from} {N(HomeShare(f, true) * 100, 0)}%, buyers in {to} {N(100 - HomeShare(f, true) * 100, 0)}%");
        return sb.ToString();
    }

    /// <summary>A link's carriage per good, its state (open or closed and why) and last month's flows.</summary>
    public string LinkTip(int li)
    {
        var l = MarketLinks[li];
        var ms = State.Markets!;
        string a = ProvinceName(ms.List[l.A].Town), b = ProvinceName(ms.List[l.B].Town);
        var sb = new StringBuilder($"{a} – {b}: {l.Mode.ToString().ToLowerInvariant()}, {N(l.Days, 0)} days, {N(l.Km, 0)} km");
        string? closed = LinkClosed(l);
        if (closed != null) sb.Append("\n  Closed: " + closed);
        sb.Append("\n  Carriage, share of the base price: ");
        sb.Append(string.Join(", ", Enumerable.Range(0, Data.MarketGoods.Count).Select(g => $"{Data.MarketGoods[g].Name.ToLowerInvariant()} {N(Carriage(l, g) * 100, 1)}%")));
        foreach (var f in ms.Flows.Where(f => f.Link == li).OrderByDescending(f => f.Value).Take(5))
            sb.Append($"\n  {Data.MarketGoods[f.Good].Name}: {N(f.Amount)} {ProvinceName(ms.List[f.From].Town)} → {ProvinceName(ms.List[f.To].Town)} ({N(f.Value)} gold)");
        return sb.ToString();
    }

    /// <summary>Why a link carries nothing this month (war, siege), or null if open.</summary>
    public string? LinkClosed(MarketLink l)
    {
        var ms = State.Markets!;
        int ca = MarketCountry(l.A), cb = MarketCountry(l.B);
        if (AtWar(ca, cb)) return $"{CountryName(ca)} and {CountryName(cb)} are at war";
        foreach (int m in new[] { l.A, l.B })
            if (State.Provinces[ms.List[m].Town].SiegeBy >= 0) return $"{ProvinceName(ms.List[m].Town)} is besieged";
        return null;
    }

    /// <summary>
    /// A duty with its yield and who bears it: the taxed trade last month, the customs, and the incidence (for an export
    /// duty, our sellers' lower price against foreign buyers' higher one), and the provinces that make the good.
    /// </summary>
    public string DutyTip(int c, int g, bool export)
    {
        if (!MarketsOn) return "";
        var t = TradeOf(c);
        var s = TradeSums(c);
        var def = Data.MarketGoods[g];
        double rate = export ? t.ExportDuty[g] : t.ImportDuty[g];
        double baseV = export ? s.Exports[g] : s.Imports[g];
        double h = export ? s.HomeShareExport[g] : s.HomeShareImport[g];
        var sb = new StringBuilder($"{(export ? "Export" : "Import")} duty on {def.Name.ToLowerInvariant()}: {N(rate * 100, 0)}%");
        sb.Append($"\n  Taxed trade last month: {N(baseV)} gold of {def.Name.ToLowerInvariant()} {(export ? "leaving" : "entering")} the realm");
        bool staple = export && t.Staple[g] >= 0;
        sb.Append($"\n  Collected: {N(rate * baseV * (staple ? 1 : 1 - D.CustomsSmuggling))} gold a month" +
                  (staple ? $" in full at the staple ({ProvinceName(t.Staple[g])})" : $" ({N(D.CustomsSmuggling * 100, 0)}% is smuggled past the collectors{(export ? "; a staple stops that" : "")})"));
        sb.Append(export
            ? $"\n  Who bears it: our sellers {N(h * 100, 0)}% (lower prices at home, so growers and their lords earn less), foreign buyers {N(100 - h * 100, 0)}%"
            : $"\n  Who bears it: our buyers {N(h * 100, 0)}% (dearer {def.Name.ToLowerInvariant()} in our towns), foreign sellers {N(100 - h * 100, 0)}%");
        if (export)
        {
            double made = 0;
            int places = 0;
            foreach (int p in ProvincesOf(c))
            {
                var goods = GoodsOf(p);
                if (goods != null && goods.TradeIndex == g) { places++; made += 1; }
            }
            if (places > 0) sb.Append($"\n  {places} of our provinces produce it");
        }
        if (t.Reason.Length > 0) sb.Append($"\n  Last decision: {t.Reason}");
        return sb.ToString();
    }

    /// <summary>A province's market, the days to its town and the farm-gate prices of what it makes.</summary>
    public string ProvinceMarketTip(int p)
    {
        int m = MarketOf(p);
        var mk = Market(m);
        if (mk == null) return "No market";
        var sb = new StringBuilder($"Market of {ProvinceName(mk.Town)} ({ProvincesOfMarket(m).Count} provinces)");
        sb.Append(mk.Town == p ? "\n  This is the market town." : $"\n  {N(DaysToMarket(p), 1)} days of carting to the town (rivers cheaper)");
        var goods = GoodsOf(p);
        if (goods != null && goods.TradeIndex >= 0 && !Data.MarketGoods[goods.TradeIndex].Food)
        {
            var b = new Breakdown();
            double fg = FarmGatePrice(p, goods.TradeIndex, b);
            sb.Append("\n\n").Append(b.Format($"{goods.Name} sells here at ×", fg));
        }
        return sb.ToString();
    }
}
