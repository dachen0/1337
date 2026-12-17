using Sim.State;

namespace Sim;

/// <summary>
/// Wealth W1: lords live to their estate (docs/design/wealth.md §20; data lords_live_to_estate, with wealth_bands).
/// The household's standard follows the lordship's income (quickly up, slowly down), so a good year is spent rather
/// than saved and a bad one runs into debts to the household's suppliers and servants. Alms by custom go to the church
/// and the poor of the seat, and a share of the estate to the church when the head dies. Coin above the steward's
/// reserve goes, in the half-year when the steward does not weigh works that pay for themselves, on building for show
/// (to the seat's masters and wage-workers) and on plate (the goldsmith's charge to the masters, the metal into the
/// lordship's plate, on the books). Plate is melted before a payment would leave a debt.
/// </summary>
public partial class Simulation
{
    bool EstateOn => WealthOn && D.LordsLiveToEstate;

    static T[] GrowTo<T>(T[] a, int n) { if (a.Length < n) Array.Resize(ref a, n); return a; }

    /// <summary>The month's household under the standard the lordship keeps; moves the standard toward what its income allows.</summary>
    double EstateHousehold(Lord l, double income, double household, double retinue, double upkeep, double m)
    {
        var w = WS;
        // What the lordship kept since its last reckoning (its kind sold, arrears and gifts since included), counted.
        w.LordNetLast = GrowTo(w.LordNetLast, State.Realm.Lords.Count);
        w.LordHead = GrowTo(w.LordHead, State.Realm.Lords.Count);
        double net = LordNet(l);
        if (w.LordHead[l.Id] != 0) Flow(LordFlow.Saved, net - w.LordNetLast[l.Id]); // seen at an earlier reckoning
        w.LordNetLast[l.Id] = net;
        w.LordStandard = GrowTo(w.LordStandard, State.Realm.Lords.Count);
        ref double s = ref w.LordStandard[l.Id];
        if (s <= 0) s = household; // first reckoning: the household it kept before
        // All it can, after its alms, men and works, and its creditors paid over a few years (a lord in debt retrenches).
        double debt = OwedBy(Holder.Lord(l.Id)) / (12 * D.LordDebtRepayYears);
        double target = Math.Max(0, income * (1 - D.LordAlmsShare) - retinue - upkeep - debt);
        double years = target > s ? D.LordStandardRiseYears : D.LordStandardFallYears;
        s += (target - s) * (1 - Math.Exp(-m / (12 * years)));
        return s;
    }

    /// <summary>After the half-year's outgoings: alms, the dead head's bequest, and the coin above the reserve on show and plate.</summary>
    void EstateAfter(Lord l, double income, double household, double retinue, double upkeep, double m, int seat, Holder home)
    {
        var w = WS;
        var lord = Holder.Lord(l.Id);
        Flow(LordFlow.Income, Math.Max(0, income) * m);
        Flow(LordFlow.Household, household * m);
        Flow(LordFlow.Retinue, retinue * m);
        Flow(LordFlow.Upkeep, upkeep * m);
        // Alms by custom: the church of the seat (its clergy) and its poor (the landless).
        double alms = Math.Max(0, income) * D.LordAlmsShare * m;
        if (alms > 0)
        {
            Pay(lord, Holder.Band(seat, 7), MoneyCause.Alms, alms * D.LordAlmsChurchShare);
            Pay(lord, Holder.Band(seat, 0), MoneyCause.Alms, alms * (1 - D.LordAlmsChurchShare));
            Flow(LordFlow.Alms, alms);
        }
        // A new head: the old one's will gives its pious share to the church of the seat (a chantry, masses, the poor).
        w.LordHead = GrowTo(w.LordHead, State.Realm.Lords.Count);
        int was = w.LordHead[l.Id] - 1; // stored +1 so that 0 is "not seen"
        if (was >= 0 && was != l.Head)
        {
            double level = Math.Max(1e-12, HolderLevel(lord));
            double estate = (CoinValue(lord) + CoinValue(Holder.Plate(l.Id))) / level;
            double gift = estate * D.LordBequestShare;
            if (gift > 0) { Pay(lord, Holder.Band(seat, 7), MoneyCause.PiousBequest, gift); Flow(LordFlow.Bequests, gift); }
        }
        w.LordHead[l.Id] = l.Head + 1;
        // Coin above the steward's reserve, in the half-year it does not weigh paying works (Realm.ConsiderLordBuilding).
        if ((State.Day / LordThinkDays + l.Id) % 2 == 0) return;
        double reserve = Math.Max(0, income) * (AtWarAny(l.Realm) ? RR.ReserveMonthsWar : RR.ReserveMonths);
        double surplus = l.Treasury - reserve;
        if (surplus <= 0) return;
        double show = surplus * D.LordShowShare, plate = surplus - show;
        if (show > 0) { PayBands(lord, seat, MoneyCause.ShowBuilding, show, 4, 3, home); Flow(LordFlow.Show, show); }
        if (plate > 0 && MerchantsOn) plate -= DepositFrom(l, plate * D.FirmDepositShare); // wealth W3 (WealthFirms.cs): deposited where a firm keeps a house
        if (plate > 0)
        {
            double fashion = plate * D.GoldsmithFashionShare, lv = Math.Max(1e-12, HolderLevel(lord));
            Pay(lord, Holder.Band(seat, 4), MoneyCause.GoldsmithWork, fashion);
            double made = MoveValue(lord, Holder.Plate(l.Id), MoneyCause.PlateMade, (plate - fashion) * lv) / lv;
            SyncView(lord);
            Flow(LordFlow.Goldsmith, fashion);
            Flow(LordFlow.PlateMade, made);
        }
    }

    /// <summary>Before a lord pays <paramref name="value"/> (silver at its ratio): plate melted at the mint for what its coin lacks.</summary>
    void MeltPlateFor(int lordId, double value)
    {
        if (!D.LordsLiveToEstate || LG.Plate == null) return;
        var lord = Holder.Lord(lordId);
        double need = value - CoinValue(lord);
        if (need <= 0) return;
        var plate = Holder.Plate(lordId);
        if (CoinValue(plate) <= 0) return;
        double got = MoveValue(plate, lord, MoneyCause.PlateMelted, need);
        SyncView(lord);
        Flow(LordFlow.PlateMelted, got / Math.Max(1e-12, HolderLevel(lord)));
    }

    /// <summary>The lord's coin and plate less its debts (gold at its level), for <see cref="LordFlow.Saved"/>.</summary>
    double LordNet(Lord l)
    {
        var lord = Holder.Lord(l.Id);
        return (CoinValue(lord) + CoinValue(Holder.Plate(l.Id))) / Math.Max(1e-12, HolderLevel(lord)) - OwedBy(lord) + (MerchantsOn ? LordDeposits(l.Id) : 0);
    }

    void Flow(int k, double x)
    {
        if (!(x != 0) || State.Money?.Wealth is not { } w) return;
        w.LordFlows = GrowTo(w.LordFlows, LordFlow.Count);
        w.LordFlows[k] += x;
    }

    /// <summary>The lords' half-years since the opening, by <see cref="LordFlow"/> (gold at 1337 prices).</summary>
    public double LordFlowTotal(int k) => WealthOn && k < WS.LordFlows.Length ? WS.LordFlows[k] : 0;

    /// <summary>The lords' plate in the world (silver at the reference ratio).</summary>
    public double PlateHeld()
    {
        var p = State.Money?.Ledger?.Plate;
        if (p == null) return 0;
        double s = 0;
        foreach (var x in p) s += x;
        return s;
    }
}

/// <summary>The lords' half-year flows (WealthState.LordFlows).</summary>
public static class LordFlow
{
    /// <summary>
    /// Income to Goldsmith are the half-years' reckonings (what the steward planned; a payment the chest could not meet is
    /// owed). Saved is the change in coin and plate less debts from one reckoning to the next (realised: the kind sold, arrears,
    /// gifts and plunder between included; a lordship's last chest when it ends is not); Forgiven the debts written off
    /// past six months' income (MoneyLedgerBooks.LordDebtFloor), spent and never paid.
    /// </summary>
    public const int Income = 0, Household = 1, Retinue = 2, Upkeep = 3, Alms = 4, Show = 5, PlateMade = 6, PlateMelted = 7,
        Bequests = 8, Goldsmith = 9, Saved = 10, Forgiven = 11, Count = 12;

    public static readonly string[] Names =
    {
        "income", "household", "retinue", "upkeep", "alms", "building for show", "plate made", "plate melted",
        "pious bequests", "goldsmiths' charges", "saved in coin and plate", "debts written off",
    };
}
