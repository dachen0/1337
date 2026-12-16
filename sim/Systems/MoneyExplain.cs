using System.Text;
using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Money explained (docs/design/money.md §7): what moved a market's coin, and why its prices stand where they do,
/// named by cause. The price level's log splits exactly: ln P = Σ by flow (what moved the coin since the start) −
/// (ln κμY − its start: more trade to carry) + (ln P − ln P*: prices still catching up), and in the realm's money
/// add ln(money against silver: debasement).
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Names of the coin flows for players.</summary>
    public static string CoinFlowName(CoinFlow k) => k switch
    {
        CoinFlow.TradeIn => "Sales to other markets",
        CoinFlow.TradeOut => "Purchases from other markets",
        CoinFlow.Taxes => "Taxes to the crown",
        CoinFlow.Spending => "Crown spending (court, armies)",
        CoinFlow.Mines => "New silver from mines",
        CoinFlow.Sources => "Bullion landed from beyond the sea",
        CoinFlow.Sinks => "Silver paid out to the East",
        CoinFlow.Wear => "Wear, loss and hoards",
        CoinFlow.Gresham => "Good coin fleeing bad",
        CoinFlow.Transfers => "Dues, ransoms and tribute",
        CoinFlow.Reformed => "Markets re-formed",
        CoinFlow.Carried => "Bullion carried by merchants",
        _ => k.ToString(),
    };

    /// <summary>One cause of a level and its share in log points.</summary>
    public readonly record struct LevelCause(string Name, double Log);

    /// <summary>
    /// Why the market's silver level stands where it does, since the start: causes in log points, largest first
    /// (they sum to ln P). Trade both ways is netted into one "trade balance"; taxes and spending into "the crown's purse".
    /// </summary>
    public List<LevelCause> LevelCauses(int m, int country = -1)
    {
        var list = new List<LevelCause>();
        if (!MoneyOn || m < 0 || m >= MoneyS.Markets.Count) return list;
        var mk = MoneyS.Markets[m];
        double Ln(CoinFlow k) => mk.Ln[(int)k];
        void Add(string name, double v) { if (v != 0) list.Add(new LevelCause(name, v)); }
        Add("trade balance (coin follows goods)", Ln(CoinFlow.TradeIn) + Ln(CoinFlow.TradeOut));
        Add("the crown's purse (taxes out, spending in)", Ln(CoinFlow.Taxes) + Ln(CoinFlow.Spending));
        Add("new silver from mines", Ln(CoinFlow.Mines));
        Add("bullion landed from beyond the sea", Ln(CoinFlow.Sources));
        Add("silver drained to the East", Ln(CoinFlow.Sinks));
        Add("coin worn, lost and hoarded", Ln(CoinFlow.Wear));
        Add("good coin fleeing debased money", Ln(CoinFlow.Gresham));
        Add("dues, ransoms and tribute", Ln(CoinFlow.Transfers));
        Add("markets re-formed", Ln(CoinFlow.Reformed));
        Add(Ln(CoinFlow.Carried) >= 0 ? "bullion carried in by merchants" : "bullion carried away by merchants", Ln(CoinFlow.Carried));
        double need = Math.Max(1e-12, Math.Max(0.1, D.MoneyMonths) * mk.Mu * mk.Output);
        double trade = Math.Log(need) - mk.Base;
        Add(trade >= 0 ? "more trade for the coin to carry" : "less trade for the coin to carry", -trade);
        double lnTarget = Math.Log(Math.Max(1e-12, mk.Coin / need));
        Add(Math.Log(mk.Level) > lnTarget ? "prices not yet fallen to the coin" : "prices not yet risen to the coin", Math.Log(mk.Level) - lnTarget);
        if (country >= 0)
        {
            double money = Math.Log(Math.Max(1e-9, MoneyAgainstSilver(country)));
            Add(money >= 0 ? "debasement of the coin" : "the coin strengthened", money);
        }
        list.Sort((a, b) => Math.Abs(b.Log).CompareTo(Math.Abs(a.Log)));
        return list;
    }

    /// <summary>
    /// One sentence for players: "Prices here stand 18% above the first years: 11 from new silver, 7 from debasement
    /// (…)". The causes' log points are shared out over the change in percent.
    /// </summary>
    public string PriceLevelSentence(int p)
    {
        if (!MoneyOn) return "";
        int m = MarketOf(p), c = State.Provinces[p].Owner;
        if (m < 0) return "";
        double level = PriceLevel(p), pct = (level - 1) * 100;
        var causes = LevelCauses(m, c);
        double sum = causes.Sum(x => x.Log);
        var sb = new StringBuilder();
        sb.Append(Math.Abs(pct) < 1 ? "Prices here stand where they did in the first years" : $"Prices here stand {Math.Abs(pct):F0}% {(pct > 0 ? "above" : "below")} the first years");
        double gen = (PriceLevelChange(p, 25) - 1) * 100;
        if (Math.Abs(gen) >= 1 && Date.Year - 1337 > 25) sb.Append($" ({(gen > 0 ? "up" : "down")} {Math.Abs(gen):F0}% in a generation)");
        if (Math.Abs(sum) > 1e-4 && Math.Abs(pct) >= 1)
        {
            var parts = causes.Where(x => Math.Abs(x.Log / sum * pct) >= 0.5).Take(4)
                              .Select(x => $"{(x.Log / sum * pct >= 0 ? "+" : "−")}{Math.Abs(x.Log / sum * pct):F0} from {x.Name}");
            sb.Append(": " + string.Join(", ", parts));
        }
        return sb.Append('.').ToString();
    }

    /// <summary>A market's money in full: coin, level, what trade needs, last month's flows and the level's causes.</summary>
    public string MarketMoneyText(int m)
    {
        if (!MoneyOn || m < 0 || m >= MoneyS.Markets.Count) return "Money is off.";
        var mk = MoneyS.Markets[m];
        double kg = D.SilverKgPerGold;
        double need = Math.Max(0.1, D.MoneyMonths) * mk.Mu * mk.Output;
        var sb = new StringBuilder();
        sb.AppendLine($"Market of {ProvinceName(mk.Town)}: coin {mk.Coin:F1} gold of silver ({mk.Coin * kg / 1000:F2} t), level {mk.Level:F3} (coin against need {mk.Coin / Math.Max(1e-9, need):F3})");
        sb.AppendLine($"  output {mk.Output:F1} g/m, monetized {mk.Mu * 100:F0}%, coin needed {need:F1} ({D.MoneyMonths:F0} months of the monetized output); merchants cut {mk.Cut * 100:F0}% for want of coin");
        sb.AppendLine("  last month's flows (gold of silver):");
        for (int k = 0; k < MarketMoney.Flows; k++)
            if (Math.Abs(mk.Last[k]) > 1e-4) sb.AppendLine($"    {CoinFlowName((CoinFlow)k),-36} {mk.Last[k],9:+0.000;-0.000}");
        sb.AppendLine("  the level since the start, by cause (log points):");
        foreach (var c in LevelCauses(m).Where(c => Math.Abs(c.Log) >= 5e-4)) sb.AppendLine($"    {c.Name,-44} {c.Log * 100,7:+0.0;-0.0}");
        return sb.ToString();
    }

    /// <summary>The mint of a realm in words: coin, debasement forecast, seigniorage, mints' income.</summary>
    public string MintText(int c)
    {
        if (c < 0) return "";
        var country = State.Countries[c];
        var f = country.Finance;
        var sb = new StringBuilder();
        sb.AppendLine($"The coin holds {f.Coin * 100:F0}% of its silver; prices stand at ×{f.Prices:F2} of the first years" +
                      (MoneyOn ? $" (in silver ×{RealmSilverLevel(c):F2}" + (f.Coin < 1 ? $"; the lighter coin ×{1 / f.Coin:F2}" : "") + "; prices follow within months)." : "."));
        double coin = MoneyStock(c);
        sb.AppendLine($"Coin in circulation: {coin:F0} gold" + (MoneyOn ? $" ({RealmSilver(c) * D.SilverKgPerGold / 1000:F1} t of silver)." : "."));
        if (CannotDebase(c) is { } no) sb.AppendLine(no);
        else
        {
            double gain = SeigniorageNow(c);
            double income = Math.Max(1e-9, country.LastIncome);
            sb.AppendLine($"Debasing one step ({f.Coin * 100:F0}% → {NextCoin(c) * 100:F0}% silver) would yield {gain:F0} gold now ({gain / income:F1} months of income)" +
                          (MoneyOn && RecentDebasements(c) > 0 ? $", only {DebaseRepeat(c) * 100:F0}% of a first step: {RecentDebasements(c)} step(s) in the last {D.DebaseRepeatYears:F0} years taught people to hoard the old coin." : "."));
            double nextPrices = CoinPriceTarget(c, NextCoin(c));
            sb.AppendLine($"  Prices would rise to ×{nextPrices:F2} within a year or so; customary rents would follow over {D.RentAdjustYears:F0} years; " +
                          (MoneyOn ? $"{D.GreshamShare * 100:F0}% of the silver taken would leave for neighbours in good coin." : ""));
        }
        if (f.Coin < 1) sb.AppendLine(CannotRestore(c) is { } nr ? $"Restoring: {nr}." : $"Restoring one step costs {RestoreCostNow(c):F0} gold.");
        if (MoneyOn && c < MoneyS.Realms.Count)
        {
            var r = MoneyS.Realms[c];
            sb.AppendLine($"Mints last month: {r.Struck * D.SilverKgPerGold:F0} kg of silver struck, fees {r.MintIncome:F2} gold, mining regale {r.Regale:F2} gold" + (r.Idle ? " — the mints stand all but idle." : "."));
            sb.AppendLine($"Debasement profit since the start: {r.Seigniorage:F0} gold.");
        }
        return sb.ToString();
    }
}
