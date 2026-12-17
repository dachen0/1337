using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// The crown's purse, its mints and its coinage (docs/design/money.md §3 "Purse", §4, §5; crown_finance.md).
///
/// One mechanism of debasement with Finance.cs: its command, step, floor and restoration stay there; what a step
/// yields is now reckoned on the realm's share of its markets' coin (so it falls in a bullion famine and rises in a
/// mining realm), less for each step in the last few years (those caught once keep their silver); afterwards the
/// realm's prices move to its silver level over its coin within months (Finance.cs), and a share of the silver
/// taken leaves in good coin for its neighbours (Gresham). Debts to the realm's subjects are in its money; bankers'
/// loans are in silver, so they lighten as silver prices rise.
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ the purse

    readonly List<(int Country, int Market, int Regiments)> pursedArmies = new();

    /// <summary>
    /// Taxes leave the markets where they are raised (by the realm's revenue there, in silver at their level, at most a
    /// tenth of a market's coin); the same silver is spent where the armies stand (their share of the crown's
    /// expenses) and at the capital (the rest). The purse balances: what the crown takes in it pays out, so it moves
    /// coin between markets without making or destroying any. A war abroad exports coin.
    /// </summary>
    void MoneyPurse()
    {
        var mm = MoneyS;
        int nc = State.Countries.Count;
        pursedArmies.Clear();
        var regs = new int[nc];
        foreach (var a in State.Armies)
        {
            if (a.Removed || a.Owner < 0 || a.Owner >= nc) continue;
            int m = MarketOf(a.Location);
            pursedArmies.Add((a.Owner, m, a.Regiments));
            regs[a.Owner] += a.Regiments;
        }
        for (int c = 0; c < nc && c < mm.Realms.Count; c++)
        {
            var country = State.Countries[c];
            var r = mm.Realms[c];
            if (!country.Alive || r.Markets.Length == 0) continue;
            double income = Math.Max(0, country.LastIncome);
            if (income <= 0) continue;
            double taken = 0;
            for (int i = 0; i < r.Markets.Length; i++)
            {
                var mk = mm.Markets[r.Markets[i]];
                double t = Math.Min(r.RevenueWeight[i] * income * mk.Level, 0.15 * r.Share[i] * mk.Coin); // each realm its share
                if (t <= 0) continue;
                mk.Last[(int)CoinFlow.Taxes] -= t;
                taken += t;
            }
            if (taken <= 0) continue;
            double army = regs[c] * D.RegimentUpkeep * Math.Max(0, 1 + CountryMod(c, ModKeys.ArmyMaintenance));
            double alpha = country.LastExpenses > 0 ? Math.Clamp(army / country.LastExpenses, 0, 1) : 0;
            int home = MarketOf(country.Capital);
            if (home < 0) home = r.Markets[0];
            double rest = taken;
            if (alpha > 0 && regs[c] > 0)
                foreach (var (oc, m, n) in pursedArmies)
                {
                    if (oc != c) continue;
                    double s = taken * alpha * n / regs[c];
                    mm.Markets[m >= 0 ? m : home].Last[(int)CoinFlow.Spending] += s;
                    rest -= s;
                }
            mm.Markets[home].Last[(int)CoinFlow.Spending] += rest;
        }
    }

    /// <summary>Good coin leaving debased realms for the foreign markets their markets trade with, a share each month.</summary>
    void MoneyGresham()
    {
        var mm = MoneyS;
        for (int c = 0; c < mm.Realms.Count && c < State.Countries.Count; c++)
        {
            var r = mm.Realms[c];
            if (r.GreshamPending <= 0 || r.GreshamMonths <= 0) continue;
            double amount = r.GreshamPending / r.GreshamMonths;
            r.GreshamMonths--;
            r.GreshamPending -= amount;
            if (r.GreshamMonths <= 0) r.GreshamPending = 0;
            if (!State.Countries[c].Alive || r.Markets.Length == 0) continue;
            var dest = new SortedSet<int>();
            var own = new HashSet<int>(r.Markets);
            foreach (int m in r.Markets)
                foreach (int li in LinksOfMarket(m))
                {
                    int o = MarketLinks[li].Other(m);
                    if (!own.Contains(o) && MarketCountry(o) != c) dest.Add(o);
                }
            if (dest.Count == 0) continue;
            double held = 0;
            for (int i = 0; i < r.Markets.Length; i++) held += r.Share[i] * mm.Markets[r.Markets[i]].Coin;
            if (held <= 0) continue;
            double sent = 0;
            for (int i = 0; i < r.Markets.Length; i++)
            {
                var mk = mm.Markets[r.Markets[i]];
                double x = Math.Min(amount * r.Share[i] * mk.Coin / held, 0.05 * mk.Coin);
                if (LedgerOn) { foreach (int o in dest) LedgerGresham(r.Markets[i], o, x / dest.Count); continue; } // the ledger: market to market
                mk.Last[(int)CoinFlow.Gresham] -= x;
                sent += x;
            }
            if (LedgerOn) continue;
            foreach (int o in dest) mm.Markets[o].Last[(int)CoinFlow.Gresham] += sent / dest.Count;
        }
    }

    /// <summary>After the levels move: bankers' loans (in silver) lighten as the realm's silver prices rise; the year's struck silver.</summary>
    void MoneyRealmsMonthly(double[] levelBefore)
    {
        var mm = MoneyS;
        for (int c = 0; c < mm.Realms.Count && c < State.Countries.Count; c++)
        {
            var r = mm.Realms[c];
            var country = State.Countries[c];
            r.StruckYear += r.Struck;
            if (!country.Alive || c >= levelBefore.Length || levelBefore[c] <= 0 || r.Level == levelBefore[c]) continue;
            double f = levelBefore[c] / r.Level;
            foreach (var l in country.Finance.Loans)
                if (l.Lender == LenderKind.Bankers) l.Principal *= f;
        }
    }

    double[] RealmLevelsNow()
    {
        var mm = MoneyS;
        var a = new double[mm.Realms.Count];
        for (int c = 0; c < a.Length; c++) a[c] = mm.Realms[c].Level;
        return a;
    }

    // ------------------------------------------------------------------ the mint's income line (Economy.cs)

    /// <summary>
    /// Last month's mint fees and mining regale, in gold at 1337 prices: an income line of <c>CountryIncome</c>.
    /// </summary>
    public double MintIncome(int c, Breakdown? b = null)
    {
        if (!MoneyOn || c < 0 || c >= MoneyS.Realms.Count) return 0;
        var r = MoneyS.Realms[c];
        if (r.MintIncome <= 0 && r.Regale <= 0) return 0;
        if (b != null)
        {
            if (r.MintIncome > 0) b.Add($"Mints: {Breakdown.Num(D.MintFee * 100, 0)}% of the silver struck ({Breakdown.Num(r.Struck * D.SilverKgPerGold, 0)} kg)", r.MintIncome);
            if (r.Regale > 0) b.Add($"Mining regale: {Breakdown.Num(D.MiningRegale * 100, 0)}% of the silver mined", r.Regale);
        }
        return r.MintIncome + r.Regale;
    }

    // ------------------------------------------------------------------ coinage (Finance.cs)

    /// <summary>The realm's coin: its share of its markets' silver, in gold at the realm's level (Finance.MoneyStock with money on).</summary>
    public double RealmCoin(int c)
    {
        if (!MoneyOn || c < 0 || c >= MoneyS.Realms.Count) return 0;
        var r = MoneyS.Realms[c];
        double s = 0;
        for (int i = 0; i < r.Markets.Length; i++) s += r.Share[i] * MoneyS.Markets[r.Markets[i]].Coin;
        return s / Math.Max(1e-9, r.Level);
    }

    /// <summary>Silver in the realm's share of its markets (gold units of silver).</summary>
    public double RealmSilver(int c) => RealmCoin(c) * RealmSilverLevel(c);

    /// <summary>Debasement steps within debase_repeat_years before now.</summary>
    public int RecentDebasements(int c)
    {
        if (!MoneyOn || c < 0 || c >= MoneyS.Realms.Count) return 0;
        int since = State.Day - (int)(365 * D.DebaseRepeatYears), k = 0;
        foreach (int d in MoneyS.Realms[c].DebaseDays) if (d > since) k++;
        return k;
    }

    /// <summary>What a debasement step yields against the first (1, or debase_repeat_factor^k after k recent steps).</summary>
    public double DebaseRepeat(int c) => MoneyOn ? Math.Pow(D.DebaseRepeatFactor, RecentDebasements(c)) : 1;

    /// <summary>The AI's test: a step must yield at least ai_debase_min_months of the crown's income (always true without money).</summary>
    bool DebaseWorthIt(int c, double income) => !MoneyOn || SeigniorageNow(c) >= D.AiDebaseMinMonths * Math.Max(0, income);

    /// <summary>The price level (in the realm's money) its prices move toward: the silver level over the silver in its coin.</summary>
    double CoinPriceTarget(int c, double coin) => (MoneyOn ? RealmSilverLevel(c) : 1) / coin;

    /// <summary>Called by Finance.DoDebase after the step: remembered for the next yield, and good coin starts to leave.</summary>
    void MoneyDebased(int c, double gain)
    {
        if (!MoneyOn || c < 0 || c >= MoneyS.Realms.Count) return;
        var r = MoneyS.Realms[c];
        int since = State.Day - (int)(365 * D.DebaseRepeatYears);
        r.DebaseDays.RemoveAll(d => d <= since);
        r.DebaseDays.Add(State.Day);
        r.Seigniorage += gain;
        r.GreshamPending += D.GreshamShare * gain * r.Level;
        r.GreshamMonths = Math.Max(1, D.GreshamMonths);
        Ledger.Track("seigniorage", gain, c);
        Ledger.Track("seigniorage", gain);
    }

    // ------------------------------------------------------------------ yearly: mints, prices, the ledger

    /// <summary>Yearly: a realm whose mints struck under mint_idle_share of their usual silver is chronicled; so are its prices at each new multiple of 1337's.</summary>
    void YearlyMints()
    {
        var mm = MoneyS;
        for (int c = 0; c < mm.Realms.Count && c < State.Countries.Count; c++)
        {
            var r = mm.Realms[c];
            var country = State.Countries[c];
            double year = r.StruckYear;
            r.StruckYear = 0;
            if (!country.Alive || r.Markets.Length == 0) continue;
            if (r.StruckMean <= 0) { r.StruckMean = year; continue; }
            bool idle = year < D.MintIdleShare * r.StruckMean;
            if (idle && !r.Idle && year >= 0)
            {
                Record("mints", Importance.Notable, $"The mints of {country.Name} stand all but idle: {Breakdown.Num(year * D.SilverKgPerGold, 0)} kg of silver struck in the year, against {Breakdown.Num(r.StruckMean * D.SilverKgPerGold, 0)} kg in usual years.", new[] { c });
            }
            r.Idle = idle;
            r.StruckMean += (year - r.StruckMean) * 0.04;
            double n = country.Finance.Prices, step = D.MoneyChronicleStep;
            if (n >= r.Chronicled * step || n <= r.Chronicled / step)
            {
                double next = r.Chronicled;
                while (n >= next * step) next *= step;
                while (n <= next / step) next /= step;
                string why = MoneyAgainstSilver(c) > 1.05
                    ? $" (silver ×{Breakdown.Num(r.Level, 2)}, debased coin ×{Breakdown.Num(MoneyAgainstSilver(c), 2)})"
                    : $" (silver ×{Breakdown.Num(r.Level, 2)})";
                Record("prices", Importance.Minor, $"Prices in {country.Name} stand at ×{Breakdown.Num(n, 2)} of what they were in the first years{why}.", new[] { c });
                r.Chronicled = next;
            }
        }
    }

    static readonly bool moneyLedgerKeys = RegisterMoneyLedger();

    static bool RegisterMoneyLedger()
    {
        LedgerInfo.Register("price_level", "Prices", LedgerUnit.Number, "Economy", "The price level in the realm's own money (1 = the start): silver prices over the silver in its coin.");
        LedgerInfo.Register("silver_level", "Silver prices", LedgerUnit.Number, "Economy", "The price level in silver over the realm's markets (1 = the start): coin against trade.");
        LedgerInfo.Register("coin", "Coin", LedgerUnit.Gold, "Economy", "Silver coin in circulation in the realm's share of its markets (in gold of silver, 1 gold = 11.2 kg).");
        LedgerInfo.Register("coin_per_head", "Coin per head", LedgerUnit.Number, "Economy", "Grams of silver coin per person.");
        LedgerInfo.Register("mine_output", "Silver mined", LedgerUnit.Gold, "Economy", "Silver from the realm's mines during the year (gold units of silver).", true);
        LedgerInfo.Register("seigniorage", "Debasement profit", LedgerUnit.Gold, "Crown", "Gold the crown took by debasing its coin during the year.", true);
        return true;
    }

    /// <summary>Each January, into the year just closing: prices, silver prices, coin and coin per head by realm and for the world.</summary>
    void MoneyStats()
    {
        _ = moneyLedgerKeys;
        var mm = MoneyS;
        double worldPop = 0, worldCoin = 0, wl = 0, wy = 0;
        foreach (var mk in mm.Markets) { worldCoin += mk.Coin; wl += mk.Level * mk.Output; wy += mk.Output; }
        for (int c = 0; c < mm.Realms.Count && c < State.Countries.Count; c++)
        {
            var country = State.Countries[c];
            if (!country.Alive || mm.Realms[c].Markets.Length == 0) continue;
            double silver = RealmSilver(c), pop = CountryPopulation(c);
            worldPop += pop;
            Ledger.Set("price_level", country.Finance.Prices, c);
            Ledger.Set("silver_level", mm.Realms[c].Level, c);
            Ledger.Set("coin", silver, c);
            if (pop > 0) Ledger.Set("coin_per_head", silver * D.SilverKgPerGold / pop, c); // kg per thousand = g per head
        }
        Ledger.Set("silver_level", wy > 0 ? wl / wy : 1);
        Ledger.Set("coin", worldCoin);
        if (worldPop > 0) Ledger.Set("coin_per_head", worldCoin * D.SilverKgPerGold / worldPop);
    }

    // ------------------------------------------------------------------ invariants (Invariants.cs)

    /// <summary>Coin finite and positive, levels in bounds, one record per market, and silver conserved: coin = start + mined + landed − drained − worn + created.</summary>
    void CheckMoneyInvariants(Action<string> bad)
    {
        var mm = State.Money;
        if (mm == null) return;
        if (State.Markets != null && mm.Markets.Count != State.Markets.List.Count && mm.SyncedFormedYear == State.Markets.FormedYear)
            bad($"money: {mm.Markets.Count} coin records for {State.Markets.List.Count} markets");
        double sum = 0;
        for (int m = 0; m < mm.Markets.Count; m++)
        {
            var mk = mm.Markets[m];
            if (!double.IsFinite(mk.Coin) || mk.Coin < 0) bad($"money: market {m} coin {mk.Coin}");
            if (!(mk.Level >= D.MoneyLevelMin - 1e-9 && mk.Level <= D.MoneyLevelMax + 1e-9)) bad($"money: market {m} level {mk.Level}");
            foreach (var v in mk.Ln) if (!double.IsFinite(v)) { bad($"money: market {m} decomposition not finite"); break; }
            sum += mk.Coin;
        }
        double books = mm.StartCoin + mm.Mined + mm.Landed - mm.Drained - mm.Worn + mm.Created;
        if (mm.Ledger != null) CheckLedger(bad); // the ledger keeps the books per metal (MoneyLedgerMarkets.cs)
        else if (Math.Abs(sum - books) > 1e-6 * Math.Max(1, mm.StartCoin))
            bad($"money: coin {sum:F3} against the books {books:F3} (start {mm.StartCoin:F1}, mined {mm.Mined:F1}, landed {mm.Landed:F1}, drained {mm.Drained:F1}, worn {mm.Worn:F1}, created {mm.Created:F1})");
        foreach (var f in mm.Fields)
            if (!double.IsFinite(f.Extracted) || f.Extracted < 0 || f.Extracted > f.Reserves.Sum() + 1e-6) bad($"money: field {f.Id} extracted {f.Extracted} of {f.Reserves.Sum()}");
        foreach (var n in mm.Nodes)
            if (!double.IsFinite(n.Yearly) || n.Yearly < 0 || !double.IsFinite(n.Stock)) bad($"money: node {n.Id} yearly {n.Yearly}, stock {n.Stock}");
        foreach (var r in mm.Realms)
            if (!double.IsFinite(r.Level) || r.Level <= 0 || !double.IsFinite(r.GreshamPending)) bad($"money: realm level {r.Level}, Gresham {r.GreshamPending}");
    }
}
