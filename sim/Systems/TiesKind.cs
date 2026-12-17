using Sim.State;

namespace Sim;

/// <summary>
/// Dues paid in kind (orders.md §1; the owner's rule: payment in kind, nothing appearing or vanishing). A tie that pays in
/// goods sends a market good from the payer's market to the overlord's: the payer's court buys it at home (coin from its
/// treasury to its market; a people sends its own goods and pays no coin), the goods leave that market's stock and arrive
/// at the overlord's market next month, and the overlord's market buys them from its court (coin from the market to the
/// treasury). Goods are moved, never made or lost (TieCounts.GoodsSent = GoodsArrived), and every coin leg is a Pay line.
/// <para>With wealth W1 on (WealthDues.cs), a tie in kind is paid from the payer's people first: a tie in labour by days
/// worked for the overlord (<c>Labour</c>), a tie in kind with no named good, or grain, by grain from the holding bands of
/// the payer's seat into the overlord's granary at its capital (<c>Deliver</c>: the grain leaves that province's food and
/// joins the capital's). The market path carries what the bands do not, and coin the rest. With W1 off there are no bands
/// to pay from, and the market path and coin carry it all. Each payment records the paths it took (Tie.LastPaidBy) and
/// the counts keep each path's value (TieCounts).</para>
/// </summary>
public sealed partial class Simulation
{
    /// <summary>
    /// Sends up to <paramref name="gold"/> (at the payer's prices) in goods for a tie; returns the value sent. Nothing when
    /// the markets are off, either end has no market, both ends share one market, or the payer's market holds nothing
    /// worth sending (the caller pays the rest in coin).
    /// </summary>
    double TieSendGoods(Tie t, double gold)
    {
        if (!(gold > 1e-12) || !MarketsOn) return 0;
        var ms = State.Markets!;
        int pm = MarketOf(t.Subject >= 0 ? State.Countries[t.Subject].Capital : t.People);
        int rm = MarketOf(State.Countries[t.Overlord].Capital);
        if (pm < 0 || rm < 0 || pm == rm || pm >= ms.List.Count || rm >= ms.List.Count) return 0;
        var a = ms.List[pm];
        var b = ms.List[rm];
        int g = t.Good >= 0 && t.Good < a.Stock.Length && a.Stock[t.Good] > 0 ? t.Good : TieKindGood(a);
        if (g < 0) return 0;
        double unit = a.Price[g] * UnitValue(g);
        if (!(unit > 0)) return 0;
        double q = Math.Min(gold / unit, a.Stock[g] * D.TieKindStockMax);
        if (!(q > 1e-9)) return 0;
        double sent = q * unit, sold = q * b.Price[g] * UnitValue(g);
        // The payer's court buys the goods in its own market (a people sends its own: no coin moves on its side).
        if (t.Subject >= 0) Pay(Holder.Crown(t.Subject), Holder.Market(pm), MoneyCause.TieGoodsBought, sent); // the ledger (MoneyLedger*.cs)
        a.Stock[g] -= q;
        b.Arriving[g] += q;
        var ts = TieS!;
        if (ts.Counts.GoodsSent.Length != a.Stock.Length) { ts.Counts.GoodsSent = new double[a.Stock.Length]; ts.Counts.GoodsArrived = new double[a.Stock.Length]; }
        ts.Counts.GoodsSent[g] += q;
        ts.Counts.GoodsArrived[g] += q;
        // The overlord's market buys them from its court.
        if (sold > 1e-12) Pay(Holder.Market(rm), Holder.Crown(t.Overlord), MoneyCause.TieGoodsSold, sold); // the ledger (MoneyLedger*.cs)
        return sent;
    }

    /// <summary>
    /// The part of a due in kind paid by the payer's people through wealth W1 (on): labour for a tie in labour, else grain
    /// for a tie in kind whose good is unnamed or food. Returns the value of grain and of labour paid (0, 0 with W1 off, or
    /// when the bands have none: the caller's market path and coin carry the rest).
    /// </summary>
    (double Grain, double Labour) TieFromBands(Tie t, double gold)
    {
        if (!WealthOn || !(gold > 1e-12)) return (0, 0);
        int seat = TieSeat(t.Subject, t.People);
        if (seat < 0) return (0, 0);
        var payee = Holder.Crown(t.Overlord);
        if (t.Payment == TiePayment.Labour)
            return (0, Labour(seat, payee, gold) > 0 ? gold : 0);
        if (t.Good >= 0 && !Data.MarketGoods[t.Good].Food) return (0, 0);
        return (Deliver(seat, payee, t.Grade == TieGrade.Service ? MoneyCause.Homage : t.Grade == TieGrade.Gifts ? MoneyCause.TieGifts : MoneyCause.Tribute, gold), 0);
    }

    /// <summary>The good a payer in kind sends: of the goods its market carries (not food: the harvest's own account),
    /// the one with the most value in stock; -1 if none.</summary>
    int TieKindGood(MarketState m)
    {
        int best = -1;
        double bestV = 0;
        for (int g = 0; g < m.Stock.Length; g++)
        {
            if (Data.MarketGoods[g].Food) continue;
            double v = m.Stock[g] * m.Price[g] * UnitValue(g);
            if (v > bestV) { bestV = v; best = g; }
        }
        return best;
    }
}
