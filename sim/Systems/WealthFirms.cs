using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Wealth W3 part 1 (docs/design/wealth.md §6, §22; data "firms", with wealth_merchants): the named firms of 1337 as
/// ledger holders. A firm's capital is its partners' stake in the stock in trade of the markets where it keeps a house
/// (goods held, at their prices: the merchants' band of each town holds the rest), and it takes the same share of the
/// merchants' margin there, in coin from the market. Lords whose seat's market has one of its houses deposit with it part
/// of what they would put into plate, up to firm_deposits_max × its capital, at a yearly interest credited monthly, and
/// draw on the deposit before melting plate. It pays the interest monthly in coin where it can (what it cannot pay is added
/// to the deposit), and takes no more deposits than it can employ. It keeps firm_reserve_share of its deposits in coin and
/// employs the rest by buying stock from the merchants of its towns (selling it back when deposits are drawn); each
/// January its profit (what it holds above its deposits and its partners' capital, out of the coin above its reserve) is
/// paid to its partners, the merchants of its seat. Where the data names no firm, the merchants' band of
/// a market town is the firm (WealthMerchants.cs). Lending to crowns, lords and towns, failure and contagion are part 3's.
/// </summary>
public partial class Simulation
{
    List<FirmState>? FirmList => State.Money?.Wealth?.Firms;

    /// <summary>The named firms opened (0 before they open or with merchants off); kept by the ledger with their seats.</summary>
    public int FirmCount => State.Money?.Ledger?.FirmSeat?.Length ?? 0;

    /// <summary>A firm's seat (the partners' town), or -1: the ledger's copy, so that pricing a firm's coin reads no wealth state.</summary>
    public int FirmSeat(int id) => State.Money?.Ledger?.FirmSeat is { } s && id >= 0 && id < s.Length ? s[id] : -1;

    public FirmState? FirmAt(int id) => FirmList is { } l && id >= 0 && id < l.Count ? l[id] : null;

    /// <summary>A firm's coin in gold at 1337 prices (at its seat's level).</summary>
    public double FirmCoin(int id) => CoinValue(Holder.Firm(id)) / Math.Max(1e-12, HolderLevel(Holder.Firm(id)));

    /// <summary>What a firm owes its depositors (gold at 1337 prices).</summary>
    public double FirmDeposits(int id) => FirmAt(id) is { } f ? f.Deposits.Sum(d => d.Principal) : 0;

    /// <summary>The value of a firm's stake in the stock in trade of its towns (gold at 1337 prices).</summary>
    public double FirmStock(int id)
    {
        if (FirmAt(id) is not { } f) return 0;
        double s = 0;
        int k = 0;
        foreach (int p in FirmTowns(f)) s += (k < f.Stake.Length ? f.Stake[k++] : 0) * TownStock(p);
        return s;
    }

    /// <summary>The firms' share of the merchants' margin this month in all (gold at 1337 prices), for the reports.</summary>
    public double FirmsMarginMonth()
    {
        double s = 0;
        if (FirmList is { } l)
            foreach (var f in l)
            {
                int k = 0;
                foreach (int p in FirmTowns(f)) s += (k < f.Stake.Length ? f.Stake[k++] : 0) * MarketTradeOutput(p, null);
            }
        return s;
    }

    /// <summary>A lord's deposits with all firms (gold at 1337 prices): a claim it holds.</summary>
    public double LordDeposits(int lord)
    {
        double s = 0;
        if (FirmList is { } l)
            foreach (var f in l)
                foreach (var d in f.Deposits)
                    if (d.Lord == lord) s += d.Principal;
        return s;
    }

    /// <summary>The firms' invariants: stakes within [0, 1] and at most 1 at a town in all, deposits not below zero, the ledger sized to them.</summary>
    void CheckFirms(List<FirmState> l, Action<string> bad)
    {
        if (LG.Firm == null || LG.Firm.Length < l.Count * 2) bad($"firms: {l.Count} firms, the ledger keeps {LG.Firm?.Length / 2 ?? 0}");
        if (LG.FirmSeat == null || LG.FirmSeat.Length != l.Count || l.Where((f, i) => LG.FirmSeat[i] != f.Seat).Any()) bad("firms: the ledger's seats differ from the firms'");
        var at = new Dictionary<int, double>();
        for (int i = 0; i < l.Count; i++)
        {
            var f = l[i];
            if (f.Stake.Length != 1 + f.Branches.Length) bad($"firm {f.Id}: {f.Stake.Length} stakes for {1 + f.Branches.Length} towns");
            int k = 0;
            foreach (int p in FirmTowns(f))
            {
                double s = k < f.Stake.Length ? f.Stake[k++] : 0;
                if (s < -1e-12 || s > 1 + 1e-9 || !double.IsFinite(s)) bad($"firm {f.Id}: stake {s} at {p}");
                at[p] = at.GetValueOrDefault(p) + s;
            }
            foreach (var d in f.Deposits)
                if (d.Principal < -1e-9 || !double.IsFinite(d.Principal)) bad($"firm {f.Id}: deposit of lord {d.Lord} is {d.Principal}");
        }
        foreach (var (p, s) in at)
            if (s > 1 + 1e-9) bad($"firms: stakes at {p} sum to {s}");
    }

    static IEnumerable<int> FirmTowns(FirmState f)
    {
        yield return f.Seat;
        foreach (int b in f.Branches) yield return b;
    }

    /// <summary>The stock in trade at the market whose town is p (goods at their prices, gold at 1337 prices); 0 elsewhere.</summary>
    internal double TownStock(int p)
    {
        if (p < 0 || Market(MarketOf(p)) is not { } mk || mk.Town != p) return 0;
        var goods = Goods();
        double s = 0;
        for (int g = 0; g < mk.Stock.Length && g < goods.Length; g++) s += Math.Max(0, mk.Stock[g]) * mk.Price[g] * goods[g].UnitValue;
        return s;
    }

    /// <summary>Once, with merchants on: the named firms open with their partners' stake (the data's capital spread over
    /// their towns' stock, or firm_rule_stake), all firms of a town together within firm_stake_cap. No coin moves.</summary>
    void OpenFirms()
    {
        var w = WS;
        if (w.Firms != null) return;
        var list = new List<FirmState>();
        foreach (var d in D.Firms)
            list.Add(new FirmState { Id = d.Id, Seat = d.SeatProvince, Branches = d.BranchProvinces.ToArray(), Stake = new double[1 + d.BranchProvinces.Length] });
        w.Firms = list;
        LG.Firm = new double[list.Count * 2];
        LG.FirmSeat = list.Select(f => f.Seat).ToArray();
        var asked = new Dictionary<int, double>();
        for (int i = 0; i < list.Count; i++)
        {
            var f = list[i];
            if (f.Seat < 0) continue;
            double all = FirmTowns(f).Sum(TownStock);
            double stake = D.Firms[i].Capital > 0 ? (all > 0 ? D.Firms[i].Capital / all : 0) : D.FirmRuleStake;
            int k = 0;
            foreach (int p in FirmTowns(f)) { f.Stake[k++] = stake; asked[p] = asked.GetValueOrDefault(p) + stake; }
        }
        for (int i = 0; i < list.Count; i++)
        {
            var f = list[i];
            int k = 0;
            foreach (int p in FirmTowns(f))
            {
                double a = asked.GetValueOrDefault(p);
                if (a > D.FirmStakeCap) f.Stake[k] *= D.FirmStakeCap / a;
                k++;
            }
            f.Capital = FirmStock(i);
        }
        firmShareFor = null;
    }

    Dictionary<int, double>? firmShareAt;
    List<FirmState>? firmShareFor;
    int firmShareStamp = -1, firmStakeStamp;

    /// <summary>The firms' stake in the stock in trade at province p, and so their share of its merchants' margin (0
    /// where none keeps a house); cached against the firms' list and the stakes' last change.</summary>
    internal double FirmMarginShare(int p)
    {
        var l = FirmList;
        if (l == null) return 0;
        if (firmShareAt == null || !ReferenceEquals(firmShareFor, l) || firmShareStamp != firmStakeStamp)
        {
            firmShareAt = new Dictionary<int, double>();
            foreach (var f in l)
            {
                int k = 0;
                foreach (int t in FirmTowns(f)) { if (k < f.Stake.Length) firmShareAt[t] = firmShareAt.GetValueOrDefault(t) + f.Stake[k]; k++; }
            }
            firmShareFor = l;
            firmShareStamp = firmStakeStamp;
        }
        return Math.Min(1, firmShareAt.GetValueOrDefault(p));
    }

    /// <summary>The month's pass (MonthlyWealth, with merchants on): margins in, interest credited, dead lords repaid,
    /// deposits employed in stock or stock sold to meet them, January's dividends.</summary>
    void FirmsMonth()
    {
        var w = WS;
        if (w.Firms == null) OpenFirms();
        var l = w.Firms!;
        double monthRate = D.FirmDepositRate / 12;
        for (int i = 0; i < l.Count; i++)
        {
            var f = l[i];
            if (f.Seat < 0) continue;
            var firm = Holder.Firm(i);
            int k = 0;
            foreach (int p in FirmTowns(f))
            {
                double share = k < f.Stake.Length ? f.Stake[k] : 0;
                k++;
                int m = MarketOf(p);
                double x = share * MarketTradeOutput(p, null);
                if (x <= 0 || m < 0) continue;
                double lv = Math.Max(1e-12, MarketLevel(m));
                f.Earned += MoveValue(Holder.Market(m), firm, MoneyCause.FirmMargin, x * lv) / lv;
            }
            if (f.FailedDay >= 0) { Liquidate(i); continue; } // what its stock still earns goes to its creditors
            foreach (var d in f.Deposits)
            {
                // The month's interest, paid in coin where the firm has it; what it cannot pay is added to the deposit.
                double due = d.Principal * monthRate, lvf = Math.Max(1e-12, HolderLevel(firm));
                double paid = Math.Min(due, Math.Max(0, FirmCoin(i)));
                if (paid > 0) { paid = MoveValue(firm, Holder.Lord(d.Lord), MoneyCause.DepositInterest, paid * lvf) / lvf; SyncView(Holder.Lord(d.Lord)); }
                d.Principal += due - paid;
                f.Interest += due;
                if (LordById(d.Lord) is { Alive: false }) RepayDeposit(i, d, d.Principal); // the lordship ended: its chest takes the deposit back
            }
            f.Deposits.RemoveAll(d => d.Principal <= 1e-12);
            // Insolvent (its coin and stock worth less than its deposits) for firm_fail_months in a row: it fails.
            double owed = FirmDeposits(i);
            f.Insolvent = owed > 0 && FirmCoin(i) + FirmStock(i) < owed ? f.Insolvent + 1 : 0;
            if (f.Insolvent >= D.FirmFailMonths)
            {
                f.FailedDay = State.Day;
                Liquidate(i);
                continue;
            }
            Employ(i);
            if (Date.Month == 1)
            {
                // Only profit: what the firm holds above what it owes its depositors and its partners' capital, out of
                // the coin above its reserve (deposits not yet employed are not profit).
                double dep = FirmDeposits(i), coin = FirmCoin(i);
                double above = Math.Min(coin - D.FirmReserveShare * dep, coin + FirmStock(i) - dep - f.Capital);
                if (above > 0)
                {
                    double lv = Math.Max(1e-12, HolderLevel(firm));
                    f.Dividends += MoveValue(firm, Holder.Band(f.Seat, 5), MoneyCause.Dividend, above * lv) / lv;
                }
            }
        }
    }

    /// <summary>
    /// A firm's stock in trade follows its capital and the deposits it employs: target = capital + (1 − reserve) ×
    /// deposits. Below it, it buys stock from the merchants of its towns with the coin above its reserve (by each town's
    /// stock, within firm_stake_cap); above it, it sells stock back to them for what coin they have.
    /// </summary>
    void Employ(int i)
    {
        var f = FirmList![i];
        double have = FirmStock(i), target = f.Capital + (1 - D.FirmReserveShare) * FirmDeposits(i);
        double gap = target - have;
        if (Math.Abs(gap) <= 1e-9 * Math.Max(1, target)) return;
        var firm = Holder.Firm(i);
        if (gap > 0) gap = Math.Min(gap, FirmCoin(i) - D.FirmReserveShare * FirmDeposits(i));
        if (gap > 0)
        {
            var towns = FirmTowns(f).ToArray();
            var stock = towns.Select(TownStock).ToArray();
            double all = stock.Sum();
            if (all <= 0) return;
            for (int k = 0; k < towns.Length; k++)
            {
                int p = towns[k];
                if (stock[k] <= 0) continue;
                double room = Math.Max(0, D.FirmStakeCap - FirmMarginShare(p)) * stock[k];
                double buy = Math.Min(gap * stock[k] / all, room);
                if (buy <= 0) continue;
                double lv = Math.Max(1e-12, HolderLevel(firm));
                double paid = MoveValue(firm, Holder.Band(p, 5), MoneyCause.FirmStock, buy * lv) / lv;
                f.Stake[k] += paid / stock[k];
                f.Bought += paid;
                firmStakeStamp++;
            }
        }
        else if (gap < 0) SellStock(i, -gap);
    }

    /// <summary>
    /// A failed firm's month (part 1's failure; part 3's claims replace it): it sells what stock it can to the merchants of
    /// its towns and shares its coin among its depositors pro rata; when nothing is left to sell, what they are still owed
    /// is lost, and anything over goes to its partners. It takes no deposits and earns nothing more.
    /// </summary>
    void Liquidate(int i)
    {
        var f = FirmList![i];
        var firm = Holder.Firm(i);
        if (FirmStock(i) > 1e-9) SellStock(i, FirmStock(i));
        double coin = FirmCoin(i), owed = FirmDeposits(i);
        if (owed > 0 && coin > 1e-12)
        {
            double share = Math.Min(1, coin / owed);
            foreach (var d in f.Deposits.ToArray()) RepayDeposit(i, d, d.Principal * share);
        }
        f.Deposits.RemoveAll(d => d.Principal <= 1e-12);
        if (FirmStock(i) <= 1e-9)
        {
            for (int k = 0; k < f.Stake.Length; k++) f.Stake[k] = 0;
            firmStakeStamp++;
            foreach (var d in f.Deposits) { f.WrittenOff += d.Principal; d.Principal = 0; }
            f.Deposits.Clear();
            double left = FirmCoin(i);
            if (left > 1e-12)
            {
                double lv = Math.Max(1e-12, HolderLevel(firm));
                f.Dividends += MoveValue(firm, Holder.Band(f.Seat, 5), MoneyCause.Dividend, left * lv) / lv;
            }
        }
    }

    /// <summary>The stock a firm could still buy at its towns within firm_stake_cap (gold at 1337 prices).</summary>
    double EmployRoom(int i)
    {
        double r = 0;
        foreach (int p in FirmTowns(FirmList![i])) r += Math.Max(0, D.FirmStakeCap - FirmMarginShare(p)) * TownStock(p);
        return r;
    }

    /// <summary>A firm sells up to <paramref name="gold"/> of its stock to the merchants of its towns (by each town's
    /// stake), for what coin they have; returns what it raised.</summary>
    double SellStock(int i, double gold)
    {
        var f = FirmList![i];
        var towns = FirmTowns(f).ToArray();
        var held = new double[towns.Length];
        double all = 0;
        for (int k = 0; k < towns.Length; k++) all += held[k] = (k < f.Stake.Length ? f.Stake[k] : 0) * TownStock(towns[k]);
        if (all <= 0 || !(gold > 0)) return 0;
        double raised = 0;
        for (int k = 0; k < towns.Length; k++)
        {
            if (held[k] <= 0) continue;
            double sell = Math.Min(gold * held[k] / all, held[k]);
            var band = Holder.Band(towns[k], 5);
            double lv = Math.Max(1e-12, HolderLevel(band));
            double paid = MoveValue(band, Holder.Firm(i), MoneyCause.FirmStock, sell * lv) / lv;
            f.Stake[k] = Math.Max(0, f.Stake[k] * (1 - paid / held[k]));
            f.Sold += paid;
            raised += paid;
            firmStakeStamp++;
        }
        return raised;
    }

    double RepayDeposit(int i, FirmDeposit d, double gold)
    {
        var firm = Holder.Firm(i);
        double lv = Math.Max(1e-12, HolderLevel(firm));
        double paid = MoveValue(firm, Holder.Lord(d.Lord), MoneyCause.DepositRepaid, Math.Min(gold, d.Principal) * lv) / lv;
        d.Principal -= paid;
        FirmList![i].Repaid += paid;
        SyncView(Holder.Lord(d.Lord));
        return paid;
    }

    /// <summary>
    /// A lord deposits up to <paramref name="gold"/> with a firm that keeps a house at its seat's market and has room under
    /// firm_deposits_max × its capital (the one with most room); returns what was deposited (EstateAfter's hook, from what
    /// would become plate).
    /// </summary>
    double DepositFrom(Lord lord, double gold)
    {
        var l = FirmList;
        if (l == null || !(gold > 0)) return 0;
        int seatMarket = MarketOf(lord.Seat), best = -1;
        double bestRoom = 0;
        for (int i = 0; i < l.Count; i++)
        {
            if (l[i].Seat < 0 || l[i].FailedDay >= 0 || !FirmTowns(l[i]).Any(p => MarketOf(p) == seatMarket)) continue;
            // Within its bound on deposits, and no more than it can employ in stock (within firm_stake_cap) with its reserve.
            double room = Math.Min(D.FirmDepositsMax * l[i].Capital - FirmDeposits(i), EmployRoom(i) / Math.Max(1e-9, 1 - D.FirmReserveShare));
            if (room > bestRoom) { best = i; bestRoom = room; }
        }
        if (best < 0) return 0;
        var from = Holder.Lord(lord.Id);
        double lv = Math.Max(1e-12, HolderLevel(from));
        double paid = MoveValue(from, Holder.Firm(best), MoneyCause.Deposit, Math.Min(gold, bestRoom) * lv) / lv;
        if (paid <= 0) return 0;
        SyncView(from);
        var f = l[best];
        var d = f.Deposits.Find(x => x.Lord == lord.Id);
        if (d == null) f.Deposits.Add(d = new FirmDeposit { Lord = lord.Id });
        d.Principal += paid;
        f.Deposited += paid;
        return paid;
    }

    /// <summary>Before a lord pays <paramref name="value"/> (silver at its ratio): its deposits drawn for what its coin
    /// lacks (Pay's hook, before plate); a firm short of coin sells stock to its towns' merchants to pay.</summary>
    void WithdrawFor(int lordId, double value)
    {
        var l = FirmList;
        if (l == null) return;
        var lord = Holder.Lord(lordId);
        // Silver at the lord's ratio; each firm repays at its own level and ratio, so the need is read again after each
        // repayment (a second draw tops up what the two ratios left).
        for (int i = 0; i < l.Count; i++)
            if (l[i].FailedDay < 0) // a failed firm pays its depositors pro rata (Liquidate), not on demand
            foreach (var d in l[i].Deposits)
                for (int tries = 0; tries < 8 && d.Lord == lordId && d.Principal > 1e-12; tries++)
                {
                    double need = value - CoinValue(lord);
                    if (need <= 1e-12 * Math.Max(1, value)) return;
                    double lv = Math.Max(1e-12, HolderLevel(Holder.Firm(i)));
                    double want = Math.Min(need * 1.001 / lv, d.Principal), coin = FirmCoin(i); // a little over: the two ratios differ
                    if (coin < want) SellStock(i, (want - coin) * 1.001); // stock sold to the merchants of its towns to pay
                    if (RepayDeposit(i, d, want) <= 1e-15) break;
                }
    }
}
