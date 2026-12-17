using Sim.State;

namespace Sim;

/// <summary>A holding band's balance sheet and income as the player and the reports see them (gold at 1337 prices).</summary>
public readonly record struct BandView(int Band, string Name, double People, double Holdings, double Coin, double Grain,
    double Debt, double Lent, double Gross, double Kept, double Want);

/// <summary>Wealth W1: views of the bands for the UI and the reports, and the invariants (design §2.6).</summary>
public sealed partial class Simulation
{
    /// <summary>The bands of a province (empty while wealth is off).</summary>
    public BandView[] BandsOf(int p)
    {
        if (!WealthOn || p < 0 || p >= Map.Count) return Array.Empty<BandView>();
        var w = WS;
        var row = wDiv.Length == Map.Count * DL ? wDiv : FreshRow(p);
        int o = row == wDiv ? p * DL : 0;
        int m = MarketOf(p);
        double level = Math.Max(1e-12, MarketLevel(m)), gv = GrainValue(p);
        var v = new BandView[NB];
        for (int b = 0; b < NB; b++)
        {
            var (gross, _, kept) = BandIncome(p, b, row, o);
            v[b] = new BandView(b, BandNames[b], BandPeople(p, b), BandClassSlot(b) < 2 ? w.Holdings[p * NB + b] : 0,
                BandCoin(p, b) / level, w.Grain[p * NS + b] * gv, BandDebt(p, b), BandLent(p, b), gross, kept, BandWant(p, b, row, o));
        }
        return v;
    }

    /// <summary>A province's counters for this year (or last year), by <see cref="WealthCounter"/>.</summary>
    public double WealthCount(int p, int counter, bool lastYear = false)
    {
        if (!WealthOn) return 0;
        var a = lastYear ? WS.LastYear : WS.Year;
        return a[p * WealthCounter.Count + counter];
    }

    /// <summary>World totals since the opening, by <see cref="WealthCounter"/>.</summary>
    public double WealthWorld(int counter) => WealthOn ? WS.World[counter] : 0;

    /// <summary>The share of the peasants' land let by the merchants (0) or the province's holder (1).</summary>
    public double LeasedShare(int p, int owner) => WealthOn ? WS.Leased[p * 2 + owner] : 0;

    /// <summary>Gold in the holder's barn (0) or the crown's granary (1) of a province.</summary>
    public double BarnGrain(int p, int which) => WealthOn ? WS.Grain[p * NS + (which == 0 ? WealthState.HolderBarn : WealthState.CrownBarn)] * GrainValue(p) : 0;

    /// <summary>The coinless markets (§9.2): how many, the coin their markets hold and the coin their bands hold (both should stay zero unless coin was booked to them by a payment from outside).</summary>
    public (int Markets, double MarketCoin, double BandCoin) CoinlessCoin()
    {
        if (!WealthOn) return (0, 0, 0);
        int n = 0;
        double mc = 0, bc = 0;
        var ms = State.Money!.Markets;
        for (int m = 0; m < ms.Count; m++) if (MarketCoinless(m)) { n++; mc += ms[m].Coin; }
        for (int p = 0; p < Map.Count; p++)
        {
            int m = MarketOf(p);
            if (Map.Provinces[p].Sea || m < 0 || !MarketCoinless(m)) continue;
            for (int b = 0; b < NB; b++) bc += BandCoin(p, b);
        }
        return (n, mc, bc);
    }

    /// <summary>World totals by band: coin (gold at its market's level), debts, land share held (peasants' bands, by people).</summary>
    public (double[] Coin, double[] Debt, double[] People) WealthTotals()
    {
        var coin = new double[NB];
        var debt = new double[NB];
        var people = new double[NB];
        if (!WealthOn) return (coin, debt, people);
        var w = WS;
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            double level = Math.Max(1e-12, MarketLevel(MarketOf(p)));
            for (int b = 0; b < NB; b++)
            {
                coin[b] += BandCoin(p, b) / level;
                debt[b] += w.Arrears[p * NB + b] + w.ArrearsCrown[p * NB + b];
                people[b] += BandPeople(p, b);
            }
        }
        foreach (var ln in w.Loans) debt[ln.Debtor] += ln.Principal + ln.Interest;
        return (coin, debt, people);
    }

    /// <summary>
    /// The price of a province's whole peasant land (gold at 1337 prices): its net rent a year ÷ the secure rate
    /// (design §8.1, land_secure_rate); 0 before the month's division is noted.
    /// </summary>
    public double PeasantLandPrice(int p) =>
        WealthOn && wDiv.Length == Map.Count * DL ? (1 - D.BandLabourSharePeasants) * Math.Max(0, wDiv[p * DL + RowKept]) * 12 / D.LandSecureRate : 0;

    /// <summary>A band's wealth in gold at 1337 prices: coin, grain, and the land it owns (the merchants: the land they let).</summary>
    public (double Coin, double Grain, double Land) BandWealth(int p, int b)
    {
        if (!WealthOn) return (0, 0, 0);
        var w = WS;
        double level = Math.Max(1e-12, MarketLevel(MarketOf(p)));
        double land = b is 1 or 2 ? OwnHeld(p, b) * PeasantLandPrice(p) : b == 5 ? w.Leased[p * 2] * PeasantLandPrice(p) : 0;
        if (MerchantsOn && b is >= 3 and <= 5) land += BurgherCapital(p, b).Total; // W3 (WealthMerchants.cs): stock, shop and tools, the house
        return (BandCoin(p, b) / level, w.Grain[p * NS + b] * GrainValue(p), land);
    }

    /// <summary>A band's gross income a month (gold at 1337 prices) from this month's division (0 before it is noted).</summary>
    public double BandGross(int p, int b) => WealthOn && wDiv.Length == Map.Count * DL ? Math.Max(0, BandIncome(p, b, wDiv, p * DL).Gross) : 0;

    /// <summary>The bands' invariants: shares within bounds, grain owned no more than the food there is, claims well formed.</summary>
    void CheckWealth(Action<string> bad)
    {
        var w = WS;
        int n = Map.Count;
        for (int p = 0; p < n; p++)
        {
            for (int k = 0; k < 2; k++)
            {
                double sp = 0, sh = 0;
                for (int i = 0; i < 3; i++)
                {
                    double pe = w.People[p * NB + k * 3 + i], ho = w.Holdings[p * NB + k * 3 + i];
                    if (pe < -1e-9 || ho < -1e-9 || !double.IsFinite(pe) || !double.IsFinite(ho)) bad($"wealth: province {p} band {k * 3 + i} people {pe} holdings {ho}");
                    sp += pe; sh += ho;
                }
                if (Math.Abs(sp - 1) > 1e-6 || Math.Abs(sh - 1) > 1e-6) bad($"wealth: province {p} class {k}: people shares sum {sp}, holdings {sh}");
            }
            double owned = 0;
            for (int s = 0; s < NS; s++)
            {
                double g = w.Grain[p * NS + s];
                if (g < -1e-9 || !double.IsFinite(g)) bad($"wealth: province {p} grain slot {s} holds {g}");
                owned += g;
            }
            double food = Math.Max(0, State.Provinces[p].Food);
            if (owned > food * (1 + 1e-6) + 1e-6) bad($"wealth: province {p} grain owned {owned} above its food {food}");
            for (int b = 0; b < NB; b++)
                if (w.Arrears[p * NB + b] < -1e-9 || w.ArrearsCrown[p * NB + b] < -1e-9) bad($"wealth: province {p} band {b} arrears below zero");
            double leased = w.Leased[p * 2] + w.Leased[p * 2 + 1];
            if (w.Leased[p * 2] < -1e-9 || w.Leased[p * 2 + 1] < -1e-9 || leased > 1 + 1e-6) bad($"wealth: province {p} land let {leased}");
        }
        foreach (var ln in w.Loans)
            if (ln.Creditor == ln.Debtor || ln.Principal < -1e-9 || ln.Interest < -1e-9 || ln.Province < 0 || ln.Province >= n || ln.Creditor >= NB || ln.Debtor >= NB)
                bad($"wealth: loan in {ln.Province} from band {ln.Creditor} to {ln.Debtor}: {ln.Principal} + {ln.Interest}");
        if (w.Firms != null) CheckFirms(w.Firms, bad); // wealth W3 (WealthFirms.cs)
        if (w.Guilds != null) CheckGuilds(w.Guilds, bad); // wealth W3 (WealthGuilds.cs)
    }
}
