using Sim.State;

namespace Sim;

/// <summary>
/// Wealth W1: metal by weight leaves places where coin is not used (docs/design/wealth.md §9.4; data
/// coinless_metal_out_months, with wealth_bands). Where coin is not used metal is a good, worth more where it is money:
/// traders carry it out along the market links toward the nearest market that uses coin (the Sahel's gold north across
/// the desert, Rus' silver to the Horde and the Hanse), in exchange for goods the link's trade already prices. Each month
/// a share of what a coinless market holds moves one link, to the linked markets nearer to coin (by links), in
/// proportion to 1 / the link's days; not across a war.
/// </summary>
public partial class Simulation
{
    int[] coinHops = Array.Empty<int>(), hopOrder = Array.Empty<int>();

    /// <summary>After bullion is carried between coin-using markets (LedgerCarry): metal by weight one link toward coin.</summary>
    void CoinlessMetalOut()
    {
        if (!WealthOn || !(D.CoinlessMetalOutMonths > 0)) return;
        int nm = MoneyS.Markets.Count;
        if (coinHops.Length != nm) { coinHops = new int[nm]; hopOrder = new int[nm]; }
        int head = 0, tail = 0;
        bool any = false;
        for (int m = 0; m < nm; m++)
        {
            // Wealth W3 (WealthMerchants.cs): where metal by weight is a means of payment, trade and bullion carriage move it
            // (as between coin-using markets), so such a market is a destination here, as a coin-using one is.
            if (MarketBarters(m)) { coinHops[m] = int.MaxValue; any = true; }
            else { coinHops[m] = 0; hopOrder[tail++] = m; }
        }
        if (!any) return;
        var links = MarketLinks;
        while (head < tail) // links from the coin-using markets outward: hopOrder ends in rising hops
        {
            int m = hopOrder[head++];
            foreach (int li in LinksOfMarket(m))
            {
                var l = links[li];
                int o = l.A == m ? l.B : l.A;
                if (o < nm && coinHops[o] == int.MaxValue) { coinHops[o] = coinHops[m] + 1; hopOrder[tail++] = o; }
            }
        }
        double f = 1 - Math.Exp(-1 / D.CoinlessMetalOutMonths);
        // Nearest to coin first: what a market receives this month moves on next month (one link a month).
        for (int i = 0; i < tail; i++)
        {
            int m = hopOrder[i];
            if (coinHops[m] == 0) continue;
            var from = Holder.Market(m);
            double s = Balance(from, Metal.Silver), g = Balance(from, Metal.Gold);
            if (s + g <= 0) continue;
            double wsum = 0;
            foreach (int li in LinksOfMarket(m))
            {
                var l = links[li];
                int o = l.A == m ? l.B : l.A;
                if (o < nm && coinHops[o] < coinHops[m] && !AtWar(MarketCountry(m), MarketCountry(o))) wsum += 1 / Math.Max(1.0, l.Days);
            }
            if (wsum <= 0) continue;
            foreach (int li in LinksOfMarket(m))
            {
                var l = links[li];
                int o = l.A == m ? l.B : l.A;
                if (o >= nm || coinHops[o] >= coinHops[m] || AtWar(MarketCountry(m), MarketCountry(o))) continue;
                double k = f * (1 / Math.Max(1.0, l.Days)) / wsum;
                for (int x = 0; x < 2; x++)
                {
                    var metal = (Metal)x;
                    double q = (metal == Metal.Silver ? s : g) * k;
                    if (q <= 0) continue;
                    q = MoveMetal(from, Holder.Market(o), MoneyCause.BullionCarried, metal, q);
                    if (metal == Metal.Gold) CountWeightFlow(m, o, 0, q); else CountWeightFlow(m, o, q, 0); // counting only (WealthMerchants.cs)
                    MoneyS.Markets[m].Last[(int)CoinFlow.Carried] -= q * (metal == Metal.Gold ? RatioAt(m) : 1);
                    MoneyS.Markets[o].Last[(int)CoinFlow.Carried] += q * (metal == Metal.Gold ? RatioAt(o) : 1);
                }
            }
        }
    }
}
