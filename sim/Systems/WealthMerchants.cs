using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Wealth W3 part 1 (docs/design/wealth.md §22; data wealth_merchants, with wealth_bands): the towns' merchants.
/// Trade carries metal by weight: where coin is not used but metal by weight is a means of payment (a metal region's
/// <see cref="MetalRegion.WeightMu"/>: Rus' silver ingots, the Sahel's gold dust), the market keeps a price level of its
/// metal against the share of its exchange paid by weight, and its trade with the markets around it is paid in metal as
/// trade between coin-using markets is paid in coin (the merchants of each market, its ledger holder, pay and are
/// paid). Metal is then worth more where it is scarce, so it goes where trade goes: Mali's gold north for salt, cloth,
/// copper and horses; Western silver into Novgorod for furs and wax. Where metal is no means of payment (the Americas,
/// Kongo, Australia) trade stays in goods. This replaces the rule that moved metal a link a month (WealthWeight.cs).
/// </summary>
public partial class Simulation
{
    /// <summary>Wealth W3 part 1 on: the bands and wealth_merchants.</summary>
    public bool MerchantsOn => WealthOn && D.WealthMerchants;

    double[]? weighs;

    /// <summary>A coinless market's share of exchange paid in metal by weight (0 with merchants off, or where metal is no means of payment).</summary>
    double WeightMuAt(int m)
    {
        if (!(D.WealthBands && D.WealthMerchants) || !MarketCoinless(m)) return 0; // by the switches (as MarketCoinless), not the bands' state: read before the ledger opens
        var mm = MoneyS;
        if (weighs == null || weighs.Length != mm.Markets.Count)
        {
            weighs = new double[mm.Markets.Count];
            for (int i = 0; i < weighs.Length; i++) weighs[i] = MarketCoinless(i) ? Math.Max(0, MetalRegionAt(mm.Markets[i].Town).WeightMu) : 0;
        }
        return m < weighs.Length ? weighs[m] : 0;
    }

    /// <summary>A market where coin is not used but metal by weight pays (wealth W3).</summary>
    internal bool MarketWeighs(int m) => WeightMuAt(m) > 0;

    /// <summary>A market whose trade is settled in goods only: coinless, and metal no means of payment there.</summary>
    internal bool MarketBarters(int m) => MarketCoinless(m) && !MarketWeighs(m);

    /// <summary>
    /// Metal moved between markets of different areas where either end does not use coin, since the game was loaded (not
    /// state; for the reports): value (gold at the payer's price in silver) and gold by weight, by (from area, to area).
    /// An area is the market's metal region, except coin-using markets in the Maghrib and in Egypt (the Sahel's gold's
    /// destinations). Fed by trade paid by weight (LedgerSettle), bullion carried (LedgerCarry) and W1's rule (CoinlessMetalOut).
    /// </summary>
    public readonly SortedDictionary<(string From, string To), (double Value, double Gold)> WeightFlows = new();

    string[]? areaOf;

    /// <summary>A market's area for <see cref="WeightFlows"/> (derived from data and the map; rebuilt when markets re-form).</summary>
    public string MarketArea(int m)
    {
        var mm = MoneyS.Markets;
        if (areaOf == null || areaOf.Length != mm.Count)
        {
            areaOf = new string[mm.Count];
            for (int i = 0; i < mm.Count; i++)
            {
                int t = mm[i].Town;
                string id = MetalRegionAt(t).Id;
                if (!MarketCoinless(i) && Map.HasCoordinates && Map.Provinces[t].Lat is double la && Map.Provinces[t].Lon is double lo)
                {
                    if (la is >= 27 and <= 38 && lo is >= -10 and <= 12) id = "maghrib";
                    else if (la is >= 22 and <= 32 && lo is >= 25 and <= 36) id = "egypt";
                }
                areaOf[i] = id;
            }
        }
        return m >= 0 && m < areaOf.Length ? areaOf[m] : "";
    }

    /// <summary>Counts metal moved from market a to market b when either does not use coin (counting only).</summary>
    void CountWeightFlow(int a, int b, double silver, double gold)
    {
        if (!WealthOn || !(silver + gold > 0) || !(MarketCoinless(a) || MarketCoinless(b))) return;
        string fa = MarketArea(a), fb = MarketArea(b);
        if (fa == fb) return;
        var v = WeightFlows.GetValueOrDefault((fa, fb));
        WeightFlows[(fa, fb)] = (v.Value + silver + RatioAt(a) * gold, v.Gold + gold);
    }

    /// <summary>Metal held by markets and their bands where coin is not used, by metal region (the stranded metal): value
    /// (gold at each market's price in silver) and gold by weight.</summary>
    public SortedDictionary<string, (int Markets, double Value, double Gold)> CoinlessMetalByRegion()
    {
        var r = new SortedDictionary<string, (int, double, double)>(StringComparer.Ordinal);
        if (!LedgerOn) return r;
        var mm = MoneyS;
        var byMarket = new (double S, double G)[mm.Markets.Count];
        for (int m = 0; m < mm.Markets.Count; m++)
        {
            if (!MarketCoinless(m)) continue;
            byMarket[m] = (Balance(Holder.Market(m), Metal.Silver), Balance(Holder.Market(m), Metal.Gold));
        }
        if (WealthOn)
            for (int p = 0; p < Map.Count; p++)
            {
                int m = MarketOf(p);
                if (m < 0 || m >= mm.Markets.Count || Map.Provinces[p].Sea || !MarketCoinless(m)) continue;
                for (int b = 0; b < WealthState.Bands; b++)
                {
                    var h = Holder.Band(p, b);
                    byMarket[m].S += Balance(h, Metal.Silver);
                    byMarket[m].G += Balance(h, Metal.Gold);
                }
            }
        for (int m = 0; m < mm.Markets.Count; m++)
        {
            if (!MarketCoinless(m)) continue;
            string id = MetalRegionAt(mm.Markets[m].Town).Id + (MarketWeighs(m) ? " (by weight)" : "");
            var v = r.GetValueOrDefault(id);
            r[id] = (v.Item1 + 1, v.Item2 + byMarket[m].S + RatioAt(m) * byMarket[m].G, v.Item3 + byMarket[m].G);
        }
        return r;
    }
}

public partial class Simulation
{
    /// <summary>
    /// The burgher class's income split among its bands (wealth W3, BandIncome's hook): the merchants' margin on goods
    /// bought in at the market town (Markets.cs's "Trade" line of the town's output) is the merchants' band's (5) alone;
    /// the rest of what the class made is shared as before (by hands and by stock). The class's take falls on each band
    /// in proportion to what it made.
    /// </summary>
    (double Made, double Take) MerchantsIncome(int p, int b, double classMade, double classTake, double made, double take)
    {
        double margin = Math.Min(Math.Max(0, classMade), MarketTradeOutput(p, null));
        if (margin <= 0 || classMade <= 0) return (made, take);
        double w = BandWeight(p, b);
        double m = (classMade - margin) * w + (b == 5 ? margin * (1 - FirmMarginShare(p)) : 0); // the named firms' share is theirs (WealthFirms.cs)
        return (m, classTake * m / classMade);
    }

    /// <summary>
    /// A burgher band's capital besides coin and grain (gold at 1337 prices; wealth W3): the merchants' stock in trade at
    /// their market town (the market's stocks of goods at their prices: goods held, not values made up), the shop and
    /// tools whose return is the band's income by stock (capitalised at burgher_capital_return), and the house
    /// (burgher_house_years of the band's gross income). Read as wealth, like land; no coin or goods move.
    /// </summary>
    public (double Stock, double Shop, double House, double Total) BurgherCapital(int p, int b)
    {
        if (!MerchantsOn || b is < 3 or > 5 || wDiv.Length != Map.Count * DL) return (0, 0, 0, 0);
        double stock = b == 5 ? TownStock(p) * (1 - FirmMarginShare(p)) : 0; // the named firms hold their stake (WealthFirms.cs)
        int o = p * DL;
        double classMade = wDiv[o + RowMade + 1];
        double byStock = Math.Max(0, classMade - MarketTradeOutput(p, null)) * (1 - LabourShareOf(1)) * WS.Holdings[p * NB + b];
        double shop = D.BurgherCapitalReturn > 0 ? 12 * byStock / D.BurgherCapitalReturn : 0;
        double house = D.BurgherHouseYears * 12 * Math.Max(0, BandIncome(p, b, wDiv, o).Gross);
        return (stock, shop, house, stock + shop + house);
    }
}
