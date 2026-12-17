using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Money and bullion, first version (docs/design/money.md "First version and later"; research:
/// early_modern_economy_and_world.md §3, crown_finance.md, trade.md §7).
///
/// Each market holds a stock of silver coin. Named flows change it each month: trade between markets (coin follows
/// goods the other way, and a market pays out at most coin_pay_share of its coin beyond its takings), the crown's
/// purse (taxes taken where they are raised, spent where the armies stand and at the capital), silver from the
/// market's mines, bullion landed from beyond the map or paid out through the eastern gateways, wear, good coin
/// leaving a debased realm, and transfers other systems book (<see cref="MoveCoin"/>). The price level P of a market
/// follows its coin against the coin its trade needs, P* = M / (κ μ Y), closing 1/12 of the gap in logs each month;
/// P = 1 everywhere on day 1. Silver prices are P × the markets' relative prices, and trade compares them, so dear
/// markets buy in and send silver out. A realm's money of account holds <c>Finance.Coin</c> of silver: its prices
/// (<c>Finance.Prices</c>) follow its silver level over its debasement within months; customary rents follow over
/// decades (Finance.cs), and debts and dues fixed in money lose or gain as they do.
///
/// Nothing is dated: the bullion famine comes from mines running down while the drain goes on, and the price
/// revolution only from a source opening. One monthly pass over the markets after the markets' step (plus the
/// settlement booked inside it), and a yearly pass in January. With money off nothing here runs.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>True while money runs (the define is on, markets are on and the game has coin stocks).</summary>
    public bool MoneyOn => D.MoneyEnabled && State.Money != null && MarketsOn;

    MoneyState MoneyS => State.Money!;

    // ------------------------------------------------------------------ accessors for other systems

    /// <summary>The market's silver price level P (1 at the start), or 1 without money.</summary>
    public double MarketLevel(int m) => MoneyOn && m >= 0 && m < MoneyS.Markets.Count ? MoneyS.Markets[m].Level : 1;

    /// <summary>The silver price level where the province trades (1 at the start).</summary>
    public double SilverPriceLevel(int p) => MarketLevel(MarketOf(p));

    /// <summary>
    /// The price level at a province in its owner's money of account (1 in 1337): silver level × the owner's money
    /// against silver (debasement, within the months prices take to follow). For wages, rents and dues fixed in money.
    /// Without money: the owner's <c>Finance.Prices</c> (debasement only), as before.
    /// </summary>
    public double PriceLevel(int p)
    {
        int c = p >= 0 ? State.Provinces[p].Owner : -1;
        if (!MoneyOn) return c >= 0 ? State.Countries[c].Finance.Prices : 1;
        return SilverPriceLevel(p) * MoneyAgainstSilver(c);
    }

    /// <summary>The level at a province in its owner's money now against <paramref name="years"/> years ago (1: unchanged).</summary>
    public double PriceLevelChange(int p, int years)
    {
        if (years <= 0) return 1;
        int c = p >= 0 ? State.Provinces[p].Owner : -1;
        if (!MoneyOn) return PriceLevel(p); // no history without money: against 1337
        int m = MarketOf(p);
        if (m < 0) return 1;
        var mk = MoneyS.Markets[m];
        double then = Then(mk.History, years);
        double money = c >= 0 && c < MoneyS.Realms.Count ? Then(MoneyS.Realms[c].MoneyHistory, years) : 1;
        return mk.Level * MoneyAgainstSilver(c) / Math.Max(1e-9, then * money);
    }

    static double Then(List<double> h, int years) => h.Count == 0 ? 1 : h.Count >= years ? h[h.Count - years] : 1;

    /// <summary>A realm's silver level: its markets' levels weighted by its output in each (1 without money).</summary>
    public double RealmSilverLevel(int c) => MoneyOn && c >= 0 && c < MoneyS.Realms.Count ? MoneyS.Realms[c].Level : 1;

    /// <summary>A realm's money against silver: its prices over its silver level (1/Coin once prices have caught up).</summary>
    public double MoneyAgainstSilver(int c)
    {
        if (c < 0) return 1;
        double level = RealmSilverLevel(c);
        return State.Countries[c].Finance.Prices / Math.Max(1e-9, level);
    }

    /// <summary>A market's coin (silver, gold units), or 0.</summary>
    public double MarketCoin(int m) => MoneyOn && m >= 0 && m < MoneyS.Markets.Count ? MoneyS.Markets[m].Coin : 0;

    /// <summary>
    /// Moves coin from the market of <paramref name="fromProvince"/> to that of <paramref name="toProvince"/>:
    /// <paramref name="gold"/> is in gold at 1337 prices, paid in silver at the payer's level. For church dues and
    /// provisions, ransoms, tribute and plunder. At most a fifth of the payer's coin moves at once. Returns the silver moved.
    /// </summary>
    public double MoveCoin(int fromProvince, int toProvince, double gold, CoinFlow kind = CoinFlow.Transfers)
    {
        if (!MoneyOn || gold <= 0) return 0;
        SyncMoneyMarkets();
        int a = MarketOf(fromProvince), b = MarketOf(toProvince);
        if (a < 0 || b < 0 || a == b) return 0;
        var ma = MoneyS.Markets[a];
        var mb = MoneyS.Markets[b];
        double s = Math.Min(gold * ma.Level, 0.2 * ma.Coin);
        if (s <= 0) return 0;
        if (LedgerOn) return LedgerMoveCoin(a, b, s, kind); // the ledger (MoneyLedgerMarkets.cs): in the payer's metals
        ma.Ln[(int)kind] += Math.Log((ma.Coin - s) / ma.Coin);
        mb.Ln[(int)kind] += Math.Log((mb.Coin + s) / mb.Coin);
        ma.Coin -= s;
        mb.Coin += s;
        ma.Pending[(int)kind] -= s;
        mb.Pending[(int)kind] += s;
        return s;
    }

    // ------------------------------------------------------------------ trade (called from Markets.cs)

    double[] monthApplied = Array.Empty<double>();
    double[] tradeLevel = Array.Empty<double>();
    double[] payRoom = Array.Empty<double>(), payIn = Array.Empty<double>(), payOut = Array.Empty<double>();
    double[] foreignIn = Array.Empty<double>(), payWanted = Array.Empty<double>();
    bool tradeSettling;
    int tradeDay = -1;

    /// <summary>
    /// Called once at the top of each markets step: each market's price level for trade (all 1 when money is off or
    /// in the warm-up before day 1), and the month's settlement opened: each market may pay out coin_pay_share of its coin
    /// beyond what it takes in.
    /// </summary>
    double[] MoneyTradeLevels(bool money)
    {
        tradeSettling = money && MoneyOn;
        if (tradeSettling) SyncMoneyMarkets();
        int nm = State.Markets!.List.Count;
        if (tradeLevel.Length != nm)
        {
            tradeLevel = new double[nm];
            payRoom = new double[nm]; payIn = new double[nm]; payOut = new double[nm]; foreignIn = new double[nm]; payWanted = new double[nm];
        }
        if (!tradeSettling)
        {
            Array.Fill(tradeLevel, 1.0);
            return tradeLevel;
        }
        var mm = MoneyS.Markets;
        double share = D.CoinPayShare;
        if (WealthOn) RecountCoin(); // wealth W1 (Wealth.cs): each market's coin is its own and its bands'
        for (int m = 0; m < nm; m++)
        {
            tradeLevel[m] = mm[m].Level;
            payRoom[m] = share * mm[m].Coin;
            payIn[m] = payOut[m] = foreignIn[m] = payWanted[m] = 0;
        }
        tradeDay = State.Day;
        return tradeLevel;
    }

    /// <summary>
    /// The quantity of a flow into market <paramref name="b"/> its coin can pay for (<paramref name="unitSilver"/> a
    /// unit at the exporter's silver price): merchants cut what the market cannot pay this month.
    /// </summary>
    double CoinCap(int b, double x, double unitSilver)
    {
        if (!tradeSettling || unitSilver <= 0) return x;
        double cost = x * unitSilver;
        payWanted[b] += cost;
        double room = payRoom[b];
        return cost <= room ? x : Math.Max(0, room / unitSilver);
    }

    /// <summary>Books the silver paid by market b to market a for goods (of countries ca, cb) moved this month.</summary>
    void PayCoin(int a, int b, double silver, int ca, int cb)
    {
        if (!tradeSettling || silver <= 0) return;
        payRoom[b] -= silver;
        payRoom[a] += silver;
        payIn[a] += silver;
        payOut[b] += silver;
        if (ca != cb) foreignIn[a] += silver;
        if (LedgerOn) LedgerSettle(a, b, silver); // the ledger (MoneyLedgerMarkets.cs): paid now, in b's metals
    }

    // ------------------------------------------------------------------ a new game

    /// <summary>
    /// Coin at a new game (after the markets form): each market holds the coin its trade needs, κ μ Y, so P = 1
    /// everywhere; ore fields and bullion nodes from the data; the realms' weights.
    /// </summary>
    void InitMoney()
    {
        if (!D.MoneyEnabled || !MarketsOn) return;
        var mm = new MoneyState { Rng = new Rng(State.Rng.State ^ 0x6D6F6E6579424C4BUL), WearRate = D.CoinWear };
        State.Money = mm;
        var ms = State.Markets!;
        for (int m = 0; m < ms.List.Count; m++) mm.Markets.Add(new MarketMoney { Town = ms.List[m].Town });
        mm.ProvinceMarket = (int[])ms.ProvinceMarket.Clone();
        mm.SyncedFormedYear = ms.FormedYear;
        InitFields(); // first: the mines' miners are part of the output the coin is reckoned on
        ReckonMarkets();
        double kappa = Math.Max(0.1, D.MoneyMonths);
        foreach (var mk in mm.Markets)
        {
            double need = kappa * mk.Mu * mk.Output;
            mk.Coin = Math.Max(1e-6, need);
            mk.Base = Math.Log(mk.Coin);
            mk.Level = 1;
        }
        mm.StartCoin = mm.Markets.Sum(x => x.Coin);
        ReckonRealms();
        InitNodes();
        RegisterMoneyLedger();
    }

    /// <summary>
    /// At the first month's pass: the coin each market's trade needs now (P = 1 everywhere), the books opened, the
    /// generated fields sized against the world's coin and the bullion nodes' first flows.
    /// </summary>
    void CalibrateMoney()
    {
        var mm = MoneyS;
        ReckonMarkets();
        double kappa = Math.Max(0.1, D.MoneyMonths), before = MoneyAcct != null ? mm.Markets.Sum(x => x.Coin) : 0;
        foreach (var mk in mm.Markets)
        {
            mk.Coin = Math.Max(1e-6, kappa * mk.Mu * mk.Output);
            mk.Base = Math.Log(mk.Coin);
            mk.Level = 1;
            Array.Clear(mk.Ln);
        }
        mm.StartCoin = mm.Markets.Sum(x => x.Coin);
        Book(MoneyCause.OpeningCoin, HolderKind.None, HolderKind.Market, mm.StartCoin - before); // money account (MoneyAccount.cs): counting only
        mm.Mined = mm.Landed = mm.Drained = mm.Worn = mm.Created = 0;
        SizeFields();
        ReckonRealms();
        foreach (var n in mm.Nodes) n.Yearly = NodeYearly(n);
        mm.Calibrated = true;
        OpenLedger(); // the ledger (MoneyLedgerMarkets.cs), with ledger_enabled
    }

    // ------------------------------------------------------------------ markets re-formed

    /// <summary>
    /// Matches the coin to the markets after they re-form (every few years in January): coin, levels and their
    /// history pass by people to the markets that now hold the land; markets with no past get the coin their trade
    /// needs (booked as created). Cheap when nothing changed.
    /// </summary>
    void SyncMoneyMarkets()
    {
        var ms = State.Markets;
        var mm = State.Money;
        if (ms == null || mm == null) return;
        if (ms.FormedYear == mm.SyncedFormedYear && mm.Markets.Count == ms.List.Count) return;
        bool same = mm.Markets.Count == ms.List.Count && mm.ProvinceMarket.Length == ms.ProvinceMarket.Length;
        for (int m = 0; same && m < ms.List.Count; m++) same = mm.Markets[m].Town == ms.List[m].Town;
        for (int p = 0; same && p < ms.ProvinceMarket.Length; p++) same = mm.ProvinceMarket[p] == ms.ProvinceMarket[p];
        mm.SyncedFormedYear = ms.FormedYear;
        if (same) return;

        var old = mm.Markets;
        int no = old.Count, nn = ms.List.Count, nf = MarketMoney.Flows;
        var popOld = new double[no];
        var moved = new SortedDictionary<long, double>();
        for (int p = 0; p < Map.Count; p++)
        {
            int a = p < mm.ProvinceMarket.Length ? mm.ProvinceMarket[p] : -1, b = ms.ProvinceMarket[p];
            if (a < 0 || a >= no || b < 0) continue;
            double pop = Math.Max(1e-6, TotalPop(p));
            popOld[a] += pop;
            long key = ((long)a << 32) | (uint)b;
            moved[key] = moved.GetValueOrDefault(key) + pop;
        }
        var now = new List<MarketMoney>(nn);
        for (int b = 0; b < nn; b++) now.Add(new MarketMoney { Town = ms.List[b].Town, Level = 0 });
        var weight = new double[nn];
        var baseW = new double[nn];
        int hist = D.MoneyHistoryYears;
        var histSum = new double[nn * hist];
        var histW = new double[nn * hist];
        var passed = new bool[no];
        foreach (var (key, pop) in moved)
        {
            int a = (int)(key >> 32), b = (int)(key & 0xFFFFFFFF);
            var mo = old[a];
            var mn = now[b];
            double share = popOld[a] > 0 ? pop / popOld[a] : 0;
            mn.Coin += mo.Coin * share;
            mn.Level += mo.Level * pop;
            baseW[b] += mo.Base * pop;
            for (int k = 0; k < nf; k++) mn.Ln[k] += mo.Ln[k] * pop;
            weight[b] += pop;
            for (int i = 0; i < mo.History.Count && i < hist; i++)
            {
                int slot = hist - 1 - i; // aligned from the newest
                histSum[b * hist + slot] += mo.History[mo.History.Count - 1 - i] * pop;
                histW[b * hist + slot] += pop;
            }
            passed[a] = true;
        }
        // Coin of a market whose land all left the map goes to the market holding its town, or the first market.
        for (int a = 0; a < no; a++)
        {
            if (passed[a] || old[a].Coin <= 0) continue;
            int b = MarketOf(old[a].Town);
            if (b < 0) b = 0;
            if (b < nn) now[b].Coin += old[a].Coin;
        }
        bool ledger = LedgerOn;
        if (ledger) LedgerReform(now, moved, popOld, passed, old); // the ledger (MoneyLedgerMarkets.cs): metal by people
        mm.Markets = now;
        ReckonMarkets();
        double kappa = Math.Max(0.1, D.MoneyMonths);
        for (int b = 0; b < nn; b++)
        {
            var mk = now[b];
            if (weight[b] > 0)
            {
                mk.Level /= weight[b];
                mk.Base = baseW[b] / weight[b];
                for (int k = 0; k < nf; k++) mk.Ln[k] /= weight[b];
                for (int s = 0; s < hist; s++)
                    if (histW[b * hist + s] > 0) mk.History.Add(Math.Round(histSum[b * hist + s] / histW[b * hist + s], 4));
            }
            if (mk.Coin <= 1e-9 && !ledger)
            {
                // A market with no past: the coin its trade needs, at the level of its neighbours' mean (1 if none).
                double need = Math.Max(1e-6, kappa * mk.Mu * mk.Output);
                mk.Coin = need;
                mm.Created += need;
                Book(MoneyCause.CoinForNewMarket, HolderKind.None, HolderKind.Market, need); // money account (MoneyAccount.cs): counting only
                if (weight[b] <= 0) { mk.Level = 1; mk.Base = Math.Log(need); }
            }
            mk.Level = Math.Clamp(mk.Level, D.MoneyLevelMin, D.MoneyLevelMax);
            // Whatever the mixing left over is booked as the re-forming, so ln(coin) = base + Σ ln by flow holds.
            double sum = 0;
            for (int k = 0; k < nf; k++) if (k != (int)CoinFlow.Reformed) sum += mk.Ln[k];
            if (ledger && weight[b] <= 0) { mk.Level = 1; mk.Base = Math.Log(Math.Max(1e-12, kappa * mk.Mu * mk.Output)); }
            mk.Ln[(int)CoinFlow.Reformed] = Math.Log(Math.Max(1e-12, mk.Coin)) - mk.Base - sum;
        }
        mm.ProvinceMarket = (int[])ms.ProvinceMarket.Clone();
        ReckonRealms();
        tradeLevel = Array.Empty<double>();
    }

    // ------------------------------------------------------------------ yearly reckoning

    double[] reckonOut = Array.Empty<double>();
    int reckonDay = -1;

    /// <summary>Every province's output now (0 for empty land), once a day at most: the yearly reckoning reads it twice.</summary>
    double[] ReckonOutputs()
    {
        if (reckonDay == State.Day && reckonOut.Length == Map.Count) return reckonOut;
        if (reckonOut.Length != Map.Count) reckonOut = new double[Map.Count];
        for (int p = 0; p < Map.Count; p++)
            reckonOut[p] = !Map.Provinces[p].Sea && State.Provinces[p].Pops.Count > 0 ? ProvinceOutput(p) : 0;
        reckonDay = State.Day;
        return reckonOut;
    }

    /// <summary>Each market's real output (gold a month) and monetization, from its provinces now.</summary>
    void ReckonMarkets()
    {
        var provOut = ReckonOutputs();
        var mm = MoneyS;
        int nm = mm.Markets.Count, nc = Data.PopClasses.Count;
        var output = new double[nm];
        var pop = new double[nm];
        var burghers = new double[nm];
        var serf = new double[nm];
        int town = TownClass;
        for (int p = 0; p < Map.Count; p++)
        {
            int m = MarketOf(p);
            if (m < 0 || m >= nm) continue;
            var ps = State.Provinces[p];
            if (ps.Pops.Count == 0) continue;
            output[m] += provOut[p];
            double n = 0, b = 0;
            foreach (var g in ps.Pops) { n += g.Size; if (g.Class == town) b += g.Size; }
            pop[m] += n;
            burghers[m] += b;
            serf[m] += n * MoneySerfdom(p);
        }
        for (int m = 0; m < nm; m++)
        {
            var mk = mm.Markets[m];
            mk.Output = output[m];
            double share = pop[m] > 0 ? burghers[m] / pop[m] : 0, s = pop[m] > 0 ? serf[m] / pop[m] : 0;
            mk.Mu = Math.Clamp(D.MonetizationBase + D.MonetizationBurghers * share + D.MonetizationSerfdom * s, D.MonetizationMin, D.MonetizationMax);
            if (MarketCoinless(m)) mk.Mu = WeightMuAt(m); // the ledger (MoneyLedgerMarkets.cs): a coinless market pays in kind (L9); wealth W3: by weight in part (WealthMerchants.cs)
        }
    }

    /// <summary>
    /// The share of a province's land in villeinage, which pays in labour, not coin: the wages system's
    /// (Wages.cs, docs/design/wages.md §4), 0 while wages are off.
    /// </summary>
    double MoneySerfdom(int p) => Serfdom(p);

    /// <summary>Per realm: the markets it has output in, its share of each market's output, and its output and revenue weights.</summary>
    void ReckonRealms()
    {
        var mm = MoneyS;
        int nc = State.Countries.Count, nm = mm.Markets.Count;
        while (mm.Realms.Count < nc) mm.Realms.Add(new RealmMoney());
        var byRealm = new Dictionary<int, double>[nc];
        var revRealm = new Dictionary<int, double>[nc];
        var marketOut = new double[nm];
        var provOut = ReckonOutputs();
        for (int p = 0; p < Map.Count; p++)
        {
            int m = MarketOf(p);
            if (m < 0 || m >= nm) continue;
            marketOut[m] += provOut[p];
        }
        for (int p = 0; p < Map.Count; p++)
        {
            int m = MarketOf(p), c = State.Provinces[p].Owner;
            if (m < 0 || m >= nm || c < 0 || provOut[p] <= 0) continue;
            (byRealm[c] ??= new())[m] = byRealm[c].GetValueOrDefault(m) + provOut[p];
            double rev = State.Provinces[p].Controller == c ? provOut[p] * CrownShare(p) : 0;
            (revRealm[c] ??= new())[m] = revRealm[c].GetValueOrDefault(m) + rev;
        }
        for (int c = 0; c < nc; c++)
        {
            var r = mm.Realms[c];
            var d = byRealm[c];
            if (d == null || d.Count == 0)
            {
                r.Markets = Array.Empty<int>(); r.Share = Array.Empty<double>(); r.OutputWeight = Array.Empty<double>(); r.RevenueWeight = Array.Empty<double>();
                continue;
            }
            var keys = d.Keys.ToArray();
            Array.Sort(keys);
            double tot = d.Values.Sum(), rev = revRealm[c]?.Values.Sum() ?? 0;
            r.Markets = keys;
            r.Share = keys.Select(m => marketOut[m] > 0 ? d[m] / marketOut[m] : 0).ToArray();
            r.OutputWeight = keys.Select(m => tot > 0 ? d[m] / tot : 0).ToArray();
            r.RevenueWeight = keys.Select(m => rev > 0 ? (revRealm[c]!.GetValueOrDefault(m)) / rev : tot > 0 ? d[m] / tot : 0).ToArray();
        }
        RealmLevels();
    }

    void RealmLevels()
    {
        var mm = MoneyS;
        foreach (var r in mm.Realms)
        {
            if (r.Markets.Length == 0) continue;
            double l = 0;
            for (int i = 0; i < r.Markets.Length; i++) l += r.OutputWeight[i] * mm.Markets[r.Markets[i]].Level;
            r.Level = l > 0 ? l : 1;
        }
    }

    // ------------------------------------------------------------------ each month

    /// <summary>
    /// The month's money, right after the markets' step: settle trade, run the purse, mines, bullion, wear and good coin
    /// leaving debased realms, then move each market's price level toward its coin against its trade. In January first
    /// the yearly reckoning (output, monetization, weights, prospecting, the bullion models, history, chronicle).
    /// </summary>
    internal void MonthlyMoney()
    {
        if (!D.MoneyEnabled || !MarketsOn) return;
        if (State.Money == null) { InitMoney(); return; }
        SyncMoneyMarkets();
        var mm = MoneyS;
        if (!mm.Calibrated) CalibrateMoney();
        int nm = mm.Markets.Count, nf = MarketMoney.Flows;
        // Transfers during the month (MoveCoin) were applied to the coin as they happened: they open the month's
        // flows for display but are not applied again.
        var applied = monthApplied.Length == nm * nf ? monthApplied : monthApplied = new double[nm * nf];
        for (int m = 0; m < nm; m++)
        {
            var mk = mm.Markets[m];
            for (int k = 0; k < nf; k++) { mk.Last[k] = mk.Pending[k]; applied[m * nf + k] = mk.Pending[k]; mk.Pending[k] = 0; }
        }

        // Trade settled during this month's markets step.
        if (tradeDay == State.Day && payIn.Length == nm)
            for (int m = 0; m < nm; m++)
            {
                var mk = mm.Markets[m];
                if (!LedgerOn) // with the ledger on, trade was paid as it was settled (Pending)
                {
                    mk.Last[(int)CoinFlow.TradeIn] += payIn[m];
                    mk.Last[(int)CoinFlow.TradeOut] -= payOut[m];
                }
                mk.Cut = payWanted[m] > 0 ? Math.Max(0, 1 - payOut[m] / payWanted[m]) : 0;
            }
        else foreach (var mk in mm.Markets) mk.Cut = 0;

        if (Date.Month == 1) YearlyMoney();
        if (LedgerOn)
        {
            // The ledger (MoneyLedger*.cs): the crown's own payments replace the purse, and every flow is a transfer now.
            MoneyMines();
            MoneyNodes();
            if (mm.WearRate > 0) LedgerWear(1 - Math.Pow(1 - mm.WearRate, 1 / 12.0));
            MoneyGresham();
            LedgerCarry();
            CoinlessMetalOut(); // wealth (WealthWeight.cs): metal by weight leaves where coin is not used; off without the bands
            var before = RealmLevelsNow();
            LedgerRatios();
            LedgerMonthEnd();
            RealmLevels();
            RevalueChests();
            MoneyRealmsMonthly(before);
            return;
        }
        MoneyPurse();
        MoneyMines();
        MoneyNodes();
        if (mm.WearRate > 0)
        {
            double w = 1 - Math.Pow(1 - mm.WearRate, 1 / 12.0);
            foreach (var mk in mm.Markets) mk.Last[(int)CoinFlow.Wear] -= mk.Coin * w;
        }
        MoneyGresham();
        MoneyCarry();

        // Apply the month's flows (except transfers already applied) and record what moved ln(coin).
        double kappa = Math.Max(0.1, D.MoneyMonths), lag = Math.Max(1, D.MoneyLevelMonths);
        var levelBefore = RealmLevelsNow();
        Array.Clear(mm.WorldFlows);
        for (int m = 0; m < nm; m++)
        {
            var mk = mm.Markets[m];
            double add = 0;
            for (int k = 0; k < nf; k++) { add += mk.Last[k] - applied[m * nf + k]; mm.WorldFlows[k] += mk.Last[k]; }
            if (MoneyAcct != null) BookMarketMonth(mk); // money account (MoneyAccount.cs): counting only
            double after = Math.Max(1e-9, mk.Coin + add);
            if (MoneyAcct != null)
            {
                Book(MoneyCause.Worn, HolderKind.Market, HolderKind.Wear, -mk.Last[(int)CoinFlow.Wear]); // money account (MoneyAccount.cs): counting only
                Book(MoneyCause.CoinFloor, HolderKind.None, HolderKind.Market, after - (mk.Coin + add));
            }
            // Each flow's share of the month's change in ln(coin): exact, so the causes add up to the level.
            double scale = Math.Abs(add) > 1e-12 * mk.Coin ? Math.Log(after / mk.Coin) / add : 2 / (mk.Coin + after);
            for (int k = 0; k < nf; k++) mk.Ln[k] += (mk.Last[k] - applied[m * nf + k]) * scale;
            mk.Coin = after;
            mm.Worn -= mk.Last[(int)CoinFlow.Wear];
            // The price level follows coin against what trade needs.
            double need = kappa * mk.Mu * mk.Output;
            if (need > 0)
            {
                double target = mk.Coin / need;
                double lp = Math.Log(mk.Level);
                lp += (Math.Log(Math.Clamp(target, D.MoneyLevelMin, D.MoneyLevelMax)) - lp) / lag;
                mk.Level = Math.Clamp(Math.Exp(lp), D.MoneyLevelMin, D.MoneyLevelMax);
            }
        }
        RealmLevels();
        MoneyRealmsMonthly(levelBefore);
    }

    /// <summary>
    /// Merchants carry bullion over each open link from the market where coin is plentiful against its trade (its price
    /// level heading higher) to the one where it is scarce, when the gap passes the mint's charges and the road's cost:
    /// a share of the gap beyond that a month, at most coin_pay_share of the payer's coin. Spreads new silver from the
    /// mines, the crown's spending and the drain over the network, leaving a gradient of a few percent a link.
    /// </summary>
    void MoneyCarry()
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
            carryTarget[m] = need > 0 ? Math.Log(Math.Max(1e-9, mk.Coin / need)) : double.NaN;
            carryRoom[m] = D.BullionCarryCap * mk.Coin; // all links together
        }
        var links = MarketLinks;
        for (int li = 0; li < links.Count; li++)
        {
            var l = links[li];
            if (l.A >= nm || l.B >= nm || double.IsNaN(carryTarget[l.A]) || double.IsNaN(carryTarget[l.B])) continue;
            double gap = carryTarget[l.A] - carryTarget[l.B];
            double thr = D.BullionCarryBase + D.BullionCarryPerDay * l.Days;
            if (Math.Abs(gap) <= thr) continue;
            int from = gap > 0 ? l.A : l.B, to = gap > 0 ? l.B : l.A;
            if (AtWar(MarketCountry(from), MarketCountry(to))) continue;
            var a = mm.Markets[from];
            var b = mm.Markets[to];
            double x = rate * (Math.Abs(gap) - thr) * a.Coin * b.Coin / Math.Max(1e-12, a.Coin + b.Coin);
            x = Math.Min(x, carryRoom[from]);
            if (x <= 0) continue;
            carryRoom[from] -= x;
            a.Last[(int)CoinFlow.Carried] -= x;
            b.Last[(int)CoinFlow.Carried] += x;
        }
    }

    double[] carryTarget = Array.Empty<double>(), carryRoom = Array.Empty<double>();

    void YearlyMoney()
    {
        var mm = MoneyS;
        ReckonMarkets();
        ReckonRealms();
        int hist = D.MoneyHistoryYears;
        foreach (var mk in mm.Markets)
        {
            mk.History.Add(Math.Round(mk.Level, 4));
            if (mk.History.Count > hist) mk.History.RemoveRange(0, mk.History.Count - hist);
        }
        for (int c = 0; c < mm.Realms.Count && c < State.Countries.Count; c++)
        {
            var r = mm.Realms[c];
            r.MoneyHistory.Add(Math.Round(MoneyAgainstSilver(c), 4));
            if (r.MoneyHistory.Count > hist) r.MoneyHistory.RemoveRange(0, r.MoneyHistory.Count - hist);
        }
        YearlyFields();
        foreach (var n in mm.Nodes) { n.ThisYear = 0; n.Yearly = NodeYearly(n); }
        YearlyMints();
        MoneyStats();
        if (LedgerOn) RebalanceLenders(); // the ledger: banking houses hold their capital in coin (MoneyLedgerMarkets.cs)
    }
}
