using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// The ledger's markets (docs/design/money.md "The ledger", L3, L5, L6, L8): the opening, every market flow of money v1
/// as a transfer of metal, the two metals' local ratio, banking houses' coin, and the books' invariant.
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ the opening (L6)

    /// <summary>The region whose coin a market town opens with (worlds with coordinates), or the default.</summary>
    public MetalRegion MetalRegionAt(int province)
    {
        if (Map.HasCoordinates && province >= 0 && province < Map.Count && Map.Provinces[province].Lat is double lat && Map.Provinces[province].Lon is double lon)
            foreach (var r in D.MetalRegions)
                if (lat >= r.Lat[0] && lat <= r.Lat[1] && lon >= r.Lon[0] && lon <= r.Lon[1]) return r;
        return D.MetalDefault;
    }

    /// <summary>Markets that do not use coin (L9), from the region of each market's town (derived from data, not saved).</summary>
    bool[]? coinless;
    int anyCoinless = -1;

    /// <summary>
    /// A market that does not use coin (docs/design/money.md L9; its region's <c>coin_use: false</c>, with the ledger
    /// switched on): its monetization μ is zero, it opens with no coin, its dues are paid in kind and its trade is
    /// settled in goods; coin that reaches it by a transfer is held there as metal.
    /// </summary>
    internal bool MarketCoinless(int m)
    {
        if (!LedgerWanted || !D.MoneyEnabled || State.Money == null || m < 0) return false;
        if (anyCoinless < 0) anyCoinless = !D.MetalDefault.CoinUse || D.MetalRegions.Exists(r => !r.CoinUse) ? 1 : 0;
        if (anyCoinless == 0) return false;
        var mm = MoneyS;
        if (coinless == null || coinless.Length != mm.Markets.Count)
        {
            coinless = new bool[mm.Markets.Count];
            for (int i = 0; i < coinless.Length; i++) coinless[i] = !MetalRegionAt(mm.Markets[i].Town).CoinUse;
        }
        return m < coinless.Length && coinless[m];
    }

    /// <summary>A unit's coin price on a trade link (Markets.cs's hook): none where either end is coinless (settled in goods, L9).</summary>
    internal double TradeUnitSilver(int a, int b, double silver) => (MarketBarters(a) || MarketBarters(b)) ? 0 : silver;

    /// <summary>
    /// At the first month's pass, right after the coin is set to what trade needs (CalibrateMoney): every holder's coin
    /// is set once, struck before 1337 (booked from the ground): the markets' as calibrated, the crowns' treasuries
    /// (history), the lords' chests and the companies' purses; each split into silver and gold by the region's gold
    /// share and ratio. A treasury below zero is owed to its market. Then the banking houses draw their capital.
    /// </summary>
    void OpenLedger()
    {
        if (!LedgerWanted || State.Money == null) return;
        var mm = MoneyS;
        var lg = new CoinLedger();
        mm.Ledger = lg;
        MoneyAcct?.ResetToZero(); // the account opens with the ledger: every balance is booked from the ground below
        int nm = mm.Markets.Count;
        lg.Market = new double[nm * 2];
        lg.Ratio = new double[nm];
        lg.Opening = new double[nm * 2];
        lg.AtPass = new double[nm];
        lg.Crown = new double[State.Countries.Count * 2];
        lg.Lord = new double[State.Realm.Lords.Count * 2];
        lg.Lender = new double[Map.Count * 2];
        double r0 = D.GoldSilverRatio;
        for (int m = 0; m < nm; m++)
        {
            var mk = mm.Markets[m];
            var r = MetalRegionAt(mk.Town);
            lg.Ratio[m] = r.Ratio / r0;
            // A market paying by weight (wealth W3) opens with the metal its exchange by weight needs.
            double v = MarketBarters(m) ? 0 : MarketCoinless(m) ? Math.Max(0.1, D.MoneyMonths) * WeightMuAt(m) * mk.Output : mk.Coin;
            double s = (1 - r.GoldShare) * v, g = r.GoldShare * v / lg.Ratio[m];
            Create(HolderKind.Ground, Holder.Market(m), MoneyCause.OpeningCoin, Metal.Silver, s);
            Create(HolderKind.Ground, Holder.Market(m), MoneyCause.OpeningCoin, Metal.Gold, g);
            lg.Opening[m * 2] = s;
            lg.Opening[m * 2 + 1] = g;
            lg.AtPass[m] = mk.Coin;
        }
        // Only standing holders: a realm fallen or a lordship ended before the ledger opens (it opens on 1 February 1337)
        // has a chest nothing will ever spend (review 3, finding 5: 37.6 on the generated world, seed 1).
        for (int c = 0; c < State.Countries.Count; c++) if (State.Countries[c].Alive) OpenChest(Holder.Crown(c), State.Countries[c].Treasury, MoneyCause.Household);
        for (int l = 0; l < State.Realm.Lords.Count; l++) if (State.Realm.Lords[l].Alive) OpenChest(Holder.Lord(l), State.Realm.Lords[l].Treasury, MoneyCause.LordHousehold);
        if (State.Musters is { } mu) foreach (var co in mu.Companies) OpenChest(Holder.Company(co.Id), co.Purse, MoneyCause.CompanyEnded);
        RebalanceLenders();
        RevalueChests();
        OpenWealth(); // wealth W1 (Wealth.cs): the bands' balance sheets, once
    }

    void OpenChest(Holder h, double gold, MoneyCause owedCause)
    {
        int m = HolderMarket(h);
        if (gold < 0)
        {
            if (IsChest(h)) AddOwed(h, Holder.Market(m >= 0 ? m : 0), owedCause, -gold);
            return;
        }
        if (MarketCoinless(m)) return; // a chest at a coinless market holds goods, not coin (L9): nothing to open
        var r = MetalRegionAt(m >= 0 ? MoneyS.Markets[m].Town : -1);
        double v = gold * HolderLevel(h), rho = RatioAt(m);
        Create(HolderKind.Ground, h, MoneyCause.OpeningCoin, Metal.Silver, (1 - r.GoldShare) * v);
        Create(HolderKind.Ground, h, MoneyCause.OpeningCoin, Metal.Gold, r.GoldShare * v / rho);
    }

    // ------------------------------------------------------------------ banking houses' coin

    /// <summary>
    /// Yearly and at the opening: each lending banking house holds as coin its lending capital not lent out (Finance's
    /// capacity), at most lender_coin_cap of its market's coin, drawn from the market or returned to it; a house that no
    /// longer lends returns its coin.
    /// </summary>
    void RebalanceLenders()
    {
        var lg = LG;
        var lent = new Dictionary<int, double>();
        foreach (var c in State.Countries)
            foreach (var l in c.Finance.Loans)
                if (l.Lender == LenderKind.Bankers && l.Home >= 0) lent[l.Home] = lent.GetValueOrDefault(l.Home) + l.Principal;
        var target = new Dictionary<int, double>();
        foreach (var b in State.Finance.Banks)
        {
            if (!b.Lending || b.Province < 0) continue;
            int m = MarketOf(b.Province);
            if (m < 0) continue;
            double want = Math.Max(0, b.Capacity - lent.GetValueOrDefault(b.Province)) * MarketLevel(m);
            target[b.Province] = Math.Min(want, D.LenderCoinCap * MoneyS.Markets[m].Coin);
        }
        lg.Lender = Grow(lg.Lender, Map.Count - 1, Map.Count);
        for (int p = 0; p < Map.Count; p++)
        {
            bool has = lg.Lender[p * 2] > 0 || lg.Lender[p * 2 + 1] > 0;
            if (!has && !target.ContainsKey(p)) continue;
            int m = MarketOf(p);
            if (m < 0) continue;
            double now = CoinValue(Holder.Lender(p)), want = target.GetValueOrDefault(p);
            if (want > now) MoveValue(Holder.Market(m), Holder.Lender(p), MoneyCause.LenderCapital, want - now);
            else if (now > want) MoveValue(Holder.Lender(p), Holder.Market(m), MoneyCause.LenderCapital, now - want);
        }
    }

    // ------------------------------------------------------------------ market flows as transfers

    (double S, double G) moved;

    /// <summary>Value at market <paramref name="m"/> of the metal the last transfer moved.</summary>
    double MovedValueAt(int m) => moved.S + RatioAt(m) * moved.G;

    /// <summary>Trade settled in coin (PayCoin): market b pays market a, in b's metals.</summary>
    void LedgerSettle(int a, int b, double silver)
    {
        double paid = MoveValueTracked(Holder.Market(b), Holder.Market(a), MoneyCause.TradeSettled, silver);
        if (paid <= 0) return;
        CountWeightFlow(b, a, moved.Item1, moved.Item2); // wealth W3 (WealthMerchants.cs): counting only
        MoneyS.Markets[b].Pending[(int)CoinFlow.TradeOut] -= paid;
        MoneyS.Markets[a].Pending[(int)CoinFlow.TradeIn] += MovedValueAt(a);
    }

    /// <summary><see cref="MoveValue"/> that remembers the metal moved (<see cref="moved"/>).</summary>
    double MoveValueTracked(Holder from, Holder to, MoneyCause cause, double value)
    {
        double s0 = Balance(from, Metal.Silver), g0 = Balance(from, Metal.Gold);
        double paid = MoveValue(from, to, cause, value);
        moved = (s0 - Balance(from, Metal.Silver), g0 - Balance(from, Metal.Gold));
        return paid;
    }

    /// <summary>MoveCoin with the ledger on: market to market in the payer's metals, recorded as moved during the month.</summary>
    double LedgerMoveCoin(int a, int b, double value, CoinFlow kind)
    {
        double paid = MoveValueTracked(Holder.Market(a), Holder.Market(b), MoneyCause.CoinMoved, value);
        if (paid <= 0) return 0;
        MoneyS.Markets[a].Pending[(int)kind] -= paid;
        MoneyS.Markets[b].Pending[(int)kind] += MovedValueAt(b);
        return paid;
    }

    /// <summary>A month's mine output struck at the field's market (from the ground), in the field's metal.</summary>
    void LedgerStrike(OreField f, int m, double amount)
    {
        var metal = f.Gold ? Metal.Gold : Metal.Silver;
        Create(HolderKind.Ground, Holder.Market(m), MoneyCause.Struck, metal, amount);
        MoneyS.Markets[m].Last[(int)CoinFlow.Mines] += metal == Metal.Gold ? RatioAt(m) * amount : amount;
    }

    /// <summary>A node's bullion at a gate: landed from beyond, or paid out (at most a tenth of the gate's metal a month).</summary>
    double LedgerNode(BullionNode n, int nodeIndex, int m, double x)
    {
        var metal = n.Gold ? Metal.Gold : Metal.Silver;
        var mk = MoneyS.Markets[m];
        double rho = metal == Metal.Gold ? RatioAt(m) : 1;
        if (n.Sink)
        {
            double paid = MoveMetal(Holder.Market(m), new Holder(HolderKind.Beyond, nodeIndex), MoneyCause.ToBeyond, metal, Math.Min(x, 0.1 * Balance(Holder.Market(m), metal)));
            mk.Last[(int)CoinFlow.Sinks] -= paid * rho;
            return paid;
        }
        Create(HolderKind.Beyond, Holder.Market(m), MoneyCause.FromBeyond, metal, x);
        mk.Last[(int)CoinFlow.Sources] += x * rho;
        return x;
    }

    /// <summary>The month's wear: a share of each market's silver and gold worn, lost and buried.</summary>
    void LedgerWear(double w)
    {
        var mm = MoneyS;
        for (int m = 0; m < mm.Markets.Count; m++)
        {
            var h = Holder.Market(m);
            double s = MoveMetal(h, new Holder(HolderKind.Wear, m), MoneyCause.Worn, Metal.Silver, Balance(h, Metal.Silver) * w);
            double g = MoveMetal(h, new Holder(HolderKind.Wear, m), MoneyCause.Worn, Metal.Gold, Balance(h, Metal.Gold) * w);
            double v = s + RatioAt(m) * g;
            mm.Markets[m].Last[(int)CoinFlow.Wear] -= v;
            mm.Worn += v;
        }
        if (WealthOn) WearBands(w); // wealth W1 (Wealth.cs): the bands' coin wears at the same rate
    }

    /// <summary>Good coin leaving a debased realm's market for a foreign one (Gresham).</summary>
    void LedgerGresham(int from, int to, double value)
    {
        double paid = MoveValueTracked(Holder.Market(from), Holder.Market(to), MoneyCause.GoodCoinLeft, value);
        if (paid <= 0) return;
        MoneyS.Markets[from].Last[(int)CoinFlow.Gresham] -= paid;
        MoneyS.Markets[to].Last[(int)CoinFlow.Gresham] += MovedValueAt(to);
    }

    /// <summary>
    /// Merchants carry each metal over each open link toward where it buys more: silver from where coin is plentiful
    /// against trade to where it is scarce (v1's gap), gold the same less the gap in its price in silver. Each metal by
    /// its own gap and stock, at most bullion_carry_cap of a market's coin a month over all links.
    /// </summary>
    void LedgerCarry()
    {
        var mm = MoneyS;
        double rate = D.BullionCarryRate;
        if (rate <= 0) return;
        int nm = mm.Markets.Count;
        if (carryTarget.Length != nm) { carryTarget = new double[nm]; carryRoom = new double[nm]; }
        double kappa = Math.Max(0.1, D.MoneyMonths);
        for (int m = 0; m < nm; m++)
        {
            var mk = mm.Markets[m];
            double need = kappa * mk.Mu * mk.Output;
            carryTarget[m] = need > 0 && mk.Coin > 0 ? Math.Log(mk.Coin / need) : double.NaN;
            carryRoom[m] = D.BullionCarryCap * mk.Coin;
        }
        var links = MarketLinks;
        for (int li = 0; li < links.Count; li++)
        {
            var l = links[li];
            if (l.A >= nm || l.B >= nm || double.IsNaN(carryTarget[l.A]) || double.IsNaN(carryTarget[l.B])) continue;
            double thr = D.BullionCarryBase + D.BullionCarryPerDay * l.Days;
            for (int k = 0; k < 2; k++)
            {
                var metal = (Metal)k;
                double gap = carryTarget[l.A] - carryTarget[l.B];
                if (metal == Metal.Gold) gap -= Math.Log(LG.Ratio[l.A] / LG.Ratio[l.B]);
                if (Math.Abs(gap) <= thr) continue;
                int from = gap > 0 ? l.A : l.B, to = gap > 0 ? l.B : l.A;
                if (AtWar(MarketCountry(from), MarketCountry(to))) continue;
                double xa = Balance(Holder.Market(from), metal), xb = Balance(Holder.Market(to), metal);
                if (xa <= 0) continue;
                double rho = metal == Metal.Gold ? LG.Ratio[from] : 1;
                double x = rate * (Math.Abs(gap) - thr) * xa * Math.Max(xb, 1e-12) / (xa + Math.Max(xb, 1e-12));
                x = Math.Min(x, carryRoom[from] / rho);
                if (x <= 0) continue;
                x = MoveMetal(Holder.Market(from), Holder.Market(to), MoneyCause.BullionCarried, metal, x);
                if (metal == Metal.Gold) CountWeightFlow(from, to, 0, x); else CountWeightFlow(from, to, x, 0); // wealth W3 (WealthMerchants.cs): counting only
                carryRoom[from] -= x * rho;
                mm.Markets[from].Last[(int)CoinFlow.Carried] -= x * rho;
                mm.Markets[to].Last[(int)CoinFlow.Carried] += x * (metal == Metal.Gold ? LG.Ratio[to] : 1);
            }
        }
    }

    /// <summary>
    /// Each month, before the levels move: gold's price in silver at each market moves toward its opening ratio × (its
    /// silver against the opening) / (its gold against the opening), the quantity rule for each metal, at v1's level lag;
    /// the market's coin is revalued (not a flow).
    /// </summary>
    void LedgerRatios()
    {
        var lg = LG;
        var mm = MoneyS;
        if (WealthOn) RecountCoin(); // wealth W1 (Wealth.cs): each market's coin is its own and its bands'
        double lag = Math.Max(1, D.MoneyLevelMonths), lo = D.GoldRatioMin / D.GoldSilverRatio, hi = D.GoldRatioMax / D.GoldSilverRatio;
        for (int m = 0; m < mm.Markets.Count && m < lg.Ratio.Length; m++)
        {
            double s = lg.Market[m * 2], g = lg.Market[m * 2 + 1], s0 = lg.Opening[m * 2], g0 = lg.Opening[m * 2 + 1];
            if (bandMetal != null && m * 2 + 1 < bandMetal.Length) { s += bandMetal[m * 2]; g += bandMetal[m * 2 + 1]; } // wealth W1: the bands' coin is the market's
            if (s0 > 0 && g0 > 0)
            {
                double target = s > 0 && g > 0 ? OpeningRatio(m) * (s / s0) / (g / g0) : g > 0 ? lo : hi;
                double lr = Math.Log(lg.Ratio[m]);
                lr += (Math.Log(Math.Clamp(target, lo, hi)) - lr) / lag;
                lg.Ratio[m] = Math.Clamp(Math.Exp(lr), lo, hi);
            }
            SyncView(Holder.Market(m));
        }
    }

    double OpeningRatio(int m) => MetalRegionAt(MoneyS.Markets[m].Town).Ratio / D.GoldSilverRatio;

    /// <summary>
    /// The month's pass with the ledger on: every flow was a transfer as it happened, so nothing is applied here; each
    /// market's change in ln(coin) since the last pass is split over the month's flows (a change with no flow, from the
    /// ratio, goes with the carriage), and the level follows coin against trade as in v1.
    /// </summary>
    void LedgerMonthEnd()
    {
        var mm = MoneyS;
        var lg = LG;
        int nf = MarketMoney.Flows;
        double kappa = Math.Max(0.1, D.MoneyMonths), lag = Math.Max(1, D.MoneyLevelMonths);
        if (WealthOn) RecountCoin(); // wealth W1 (Wealth.cs): each market's coin is its own and its bands'
        Array.Clear(mm.WorldFlows);
        if (lg.AtPass.Length < mm.Markets.Count) Array.Resize(ref lg.AtPass, mm.Markets.Count);
        for (int m = 0; m < mm.Markets.Count; m++)
        {
            var mk = mm.Markets[m];
            double add = 0;
            for (int k = 0; k < nf; k++) { add += mk.Last[k]; mm.WorldFlows[k] += mk.Last[k]; }
            if (MarketBarters(m)) { lg.AtPass[m] = mk.Coin; continue; } // no level of its own, nothing to decompose (L9); by weight, one (WealthMerchants.cs)
            double before = Math.Max(1e-12, lg.AtPass[m]), after = Math.Max(1e-12, mk.Coin), ln = Math.Log(after / before);
            if (Math.Abs(add) > 1e-9 * before)
            {
                double scale = ln / add;
                for (int k = 0; k < nf; k++) mk.Ln[k] += mk.Last[k] * scale;
            }
            else mk.Ln[(int)CoinFlow.Carried] += ln;
            lg.AtPass[m] = mk.Coin;
            double need = kappa * mk.Mu * mk.Output;
            if (need > 0)
            {
                double target = Math.Max(1e-12, mk.Coin) / need;
                double lp = Math.Log(mk.Level);
                lp += (Math.Log(Math.Clamp(target, D.MoneyLevelMin, D.MoneyLevelMax)) - lp) / lag;
                mk.Level = Math.Clamp(Math.Exp(lp), D.MoneyLevelMin, D.MoneyLevelMax);
            }
        }
    }

    // ------------------------------------------------------------------ markets re-formed

    /// <summary>
    /// The markets re-formed (SyncMoneyMarkets): each old market's silver and gold pass by people to the markets that now
    /// hold its land, as v1's coin does; its ratio and opening stock likewise. A market with no past opens with none.
    /// </summary>
    void LedgerReform(List<MarketMoney> now, SortedDictionary<long, double> movedPop, double[] popOld, bool[] passed, List<MarketMoney> old)
    {
        var lg = LG;
        coinless = null;
        weighs = null; areaOf = null; // wealth W3 (WealthMerchants.cs): which markets pay by weight, and their areas, again
        int nn = now.Count, no = old.Count;
        var metal = new double[nn * 2];
        var opening = new double[nn * 2];
        var ratio = new double[nn];
        var weight = new double[nn];
        foreach (var (key, pop) in movedPop)
        {
            int a = (int)(key >> 32), b = (int)(key & 0xFFFFFFFF);
            double share = popOld[a] > 0 ? pop / popOld[a] : 0;
            for (int k = 0; k < 2; k++)
            {
                metal[b * 2 + k] += lg.Market[a * 2 + k] * share;
                opening[b * 2 + k] += lg.Opening[a * 2 + k] * share;
            }
            ratio[b] += lg.Ratio[a] * pop;
            weight[b] += pop;
        }
        for (int a = 0; a < no; a++)
        {
            if (passed[a] || lg.Market[a * 2] + lg.Market[a * 2 + 1] <= 0) continue;
            int b = MarketOf(old[a].Town);
            if (b < 0) b = 0;
            if (b >= nn) continue;
            for (int k = 0; k < 2; k++) { metal[b * 2 + k] += lg.Market[a * 2 + k]; opening[b * 2 + k] += lg.Opening[a * 2 + k]; }
        }
        for (int b = 0; b < nn; b++) ratio[b] = weight[b] > 0 ? ratio[b] / weight[b] : MetalRegionAt(now[b].Town).Ratio / D.GoldSilverRatio;
        // Sums owed to or by a market follow its people: to the market that took most of them (its town's, if none
        // moved). Kept under the old number, a payment to it would land in another market's slot or one past the end,
        // which the next re-forming dropped (metal short of the books on seed 1 from 1392 with the bands, 1417 without).
        var heir = new int[no];
        var heirPop = new double[no];
        for (int a = 0; a < no; a++) { heir[a] = -1; heirPop[a] = -1; }
        foreach (var (key, pop) in movedPop)
        {
            int a = (int)(key >> 32), b = (int)(key & 0xFFFFFFFF);
            if (pop > heirPop[a]) { heirPop[a] = pop; heir[a] = b; }
        }
        for (int a = 0; a < no; a++)
            if (heir[a] < 0) { int b = MarketOf(old[a].Town); heir[a] = b >= 0 && b < nn ? b : 0; }
        foreach (var o in lg.Owed)
        {
            if (o.PayeeKind == (byte)HolderKind.Market && o.Payee >= 0) o.Payee = o.Payee < no ? heir[o.Payee] : 0;
            if (o.PayerKind == (byte)HolderKind.Market && o.Payer >= 0) o.Payer = o.Payer < no ? heir[o.Payer] : 0;
        }
        owing = null;
        lg.Market = metal;
        lg.Opening = opening;
        lg.Ratio = ratio;
        lg.AtPass = new double[nn];
        for (int b = 0; b < nn; b++)
        {
            now[b].Coin = metal[b * 2] + ratio[b] * metal[b * 2 + 1];
            lg.AtPass[b] = now[b].Coin;
        }
        if (WealthOn) { RecountCoin(); for (int b = 0; b < nn; b++) lg.AtPass[b] = now[b].Coin; } // wealth W1: the bands' coin counts at their new market
    }

    // ------------------------------------------------------------------ the books (L5)

    /// <summary>The ledger's invariants: per metal, Σ balances = opening + struck + from beyond − worn − lost − to beyond; no balance below zero; every view equal to its metal.</summary>
    void CheckLedger(Action<string> bad)
    {
        var lg = State.Money?.Ledger;
        if (lg == null || !LedgerWanted) return;
        var sum = new double[2];
        double scale = 1;
        void Add(double[] a, string who)
        {
            for (int i = 0; i < a.Length; i++)
            {
                if (!double.IsFinite(a[i]) || a[i] < -1e-9) { bad($"ledger: {who} {i / 2} holds {a[i]} {(Metal)(i % 2)}"); continue; }
                sum[i % 2] += a[i];
            }
        }
        Add(lg.Market, "market");
        int nmk = State.Money!.Markets.Count;
        for (int i = nmk * 2; i < lg.Market.Length; i++)
            if (lg.Market[i] != 0) { bad($"ledger: market slot {i / 2} past the {nmk} markets holds {lg.Market[i]} {(Metal)(i % 2)} (a payment to a market that no longer exists)"); break; }
        foreach (var o in lg.Owed)
            if ((o.PayeeKind == (byte)HolderKind.Market && o.Payee >= nmk) || (o.PayerKind == (byte)HolderKind.Market && o.Payer >= nmk))
            { bad($"ledger: a sum owed names market {(o.PayeeKind == (byte)HolderKind.Market ? o.Payee : o.Payer)} past the {nmk} markets"); break; }
        Add(lg.Crown, "crown");
        Add(lg.Lord, "lord");
        Add(lg.Lender, "lender");
        if (lg.Pops != null) Add(lg.Pops, "band");
        if (lg.Plate != null) Add(lg.Plate, "plate of lord");
        if (lg.Firm != null) Add(lg.Firm, "firm"); // wealth W3
        if (lg.Guild != null) Add(lg.Guild, "guild"); // wealth W3
        foreach (var cc in lg.Companies)
        {
            if (cc.Silver < -1e-9 || cc.Gold < -1e-9) bad($"ledger: company {cc.Id} holds {cc.Silver} silver, {cc.Gold} gold");
            sum[0] += cc.Silver;
            sum[1] += cc.Gold;
        }
        for (int k = 0; k < 2; k++)
        {
            double books = lg.Opened[k] + lg.Struck[k] + lg.FromBeyond[k] - lg.Worn[k] - lg.Lost[k] - lg.ToBeyond[k];
            scale = Math.Max(1, lg.Opened[k] + lg.Struck[k] + lg.FromBeyond[k]);
            if (Math.Abs(sum[k] - books) > 1e-9 * scale)
                bad($"ledger: {(Metal)k} held {sum[k]:F6} against the books {books:F6} (opened {lg.Opened[k]:F1}, struck {lg.Struck[k]:F1}, from beyond {lg.FromBeyond[k]:F1}, worn {lg.Worn[k]:F1}, lost {lg.Lost[k]:F1}, to beyond {lg.ToBeyond[k]:F1})");
        }
        if (LedgerRefused > 0) bad($"ledger: {LedgerRefused} transfers named no one");
        foreach (var o in lg.Owed) if (!(o.Gold > 0) || !double.IsFinite(o.Gold)) bad($"ledger: owed {o.Gold} by {(HolderKind)o.PayerKind} {o.Payer}");
        void View(string who, double shown, double truth)
        {
            if (Math.Abs(shown - truth) > 1e-6 * Math.Max(1, Math.Abs(truth))) bad($"ledger: {who} shows {shown:F6} but holds {truth:F6} (written outside the ledger)");
        }
        // What a system reads against what the ledger last wrote there (a write outside the ledger changes one).
        for (int c = 0; c < State.Countries.Count; c++)
            if (viewShown.TryGetValue(Key(Holder.Crown(c)), out double v)) View($"the treasury of {State.Countries[c].Name}", State.Countries[c].Treasury, v);
        for (int l = 0; l < State.Realm.Lords.Count; l++)
            if (viewShown.TryGetValue(Key(Holder.Lord(l)), out double v)) View($"lord {l}'s chest", State.Realm.Lords[l].Treasury, v);
        if (State.Musters is { } mu)
            foreach (var co in mu.Companies)
                if (viewShown.TryGetValue(Key(Holder.Company(co.Id)), out double v)) View($"company {co.Id}'s purse", co.Purse, v);
        if (!WealthOn) for (int m = 0; m < MoneyS.Markets.Count; m++) View($"market {m}'s coin", MoneyS.Markets[m].Coin, CoinValue(Holder.Market(m)));
        if (WealthOn) CheckWealth(bad); // wealth W1 (WealthViews.cs): balances, grain, land and claims
    }

    /// <summary>The ledger's balances by kind, in metal at the reference ratio (the money account with the ledger on).</summary>
    double[] LedgerBalances()
    {
        var lg = LG;
        var b = new double[MoneyAccount.Kinds];
        static double Sum(double[] a) { double s = 0; foreach (var x in a) s += x; return s; }
        b[(int)HolderKind.Market] = Sum(lg.Market);
        b[(int)HolderKind.Crown] = Sum(lg.Crown);
        b[(int)HolderKind.Lord] = Sum(lg.Lord);
        b[(int)HolderKind.Lender] = Sum(lg.Lender);
        foreach (var cc in lg.Companies) b[(int)HolderKind.Company] += cc.Silver + cc.Gold;
        if (lg.Pops != null) b[(int)HolderKind.Pops] = Sum(lg.Pops); // wealth W1: the bands
        if (lg.Plate != null) b[(int)HolderKind.Plate] = Sum(lg.Plate); // wealth W1: the lords' plate
        if (lg.Firm != null) b[(int)HolderKind.Firm] = Sum(lg.Firm); // wealth W3: the firms
        if (lg.Guild != null) b[(int)HolderKind.Guild] = Sum(lg.Guild); // wealth W3: the guilds' chests
        return b;
    }
}
