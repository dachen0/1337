namespace Sim.Data;

/// <summary>Defines of wealth, stage W1 (data/common/defines/07_wealth.json; docs/design/wealth.md §15 W1).</summary>
public sealed partial class Defines
{
    /// <summary>
    /// Holding bands with balance sheets: each class of a province split by what its households hold, their coin in the
    /// ledger, their grain, their dues paid in coin, kind and labour, arrears, village credit and the land market. Reads
    /// the ledger as on (wealth_bands needs it) and needs wages.
    /// </summary>
    public bool WealthBands;
    /// <summary>Peasant households by band (landless, smallholders, full holders) and their shares of the land held.</summary>
    public List<double> BandPeoplePeasants = new() { 0.49, 0.31, 0.20 };
    public List<double> BandHoldingsPeasants = new() { 0, 0.22, 0.78 };
    /// <summary>The share of the peasants' income that is labour's (by hands); the rest goes with the land.</summary>
    public double BandLabourSharePeasants = 0.587;
    /// <summary>Burgher households by band (wage-workers, masters, merchants and rentiers) and their shares of the stock.</summary>
    public List<double> BandPeopleBurghers = new() { 0.55, 0.35, 0.10 };
    public List<double> BandHoldingsBurghers = new() { 0, 0.35, 0.65 };
    public double BandLabourShareBurghers = 0.5;
    /// <summary>Share of the tithe paid in coin (the rest in kind).</summary>
    public double TitheCoinShare = 0.1;
    /// <summary>A lord's household spending: the share that is servants' wages (paid to the seat's landless and wage-workers).</summary>
    public double HouseholdWagesShare = 0.18;
    /// <summary>A lord's retinue: the share paid to men-at-arms (the province's nobles); the rest to archers (full holders).</summary>
    public double RetinueGentryShare = 0.33;
    /// <summary>Yearly rate on village loans.</summary>
    public double VillageLoanRate = 0.1;
    /// <summary>Months a creditor waits before a debt unpaid is pressed (land sold, or written off where there is none).</summary>
    public double DebtToleranceMonths = 12;
    /// <summary>The yearly rate on secure property at which land is valued (price = net rent ÷ rate).</summary>
    public double LandSecureRate = 0.1;
    /// <summary>Days a year a hand works (labour dues are counted in days at the landless's day wage).</summary>
    public double WorkDaysYear = 250;
    /// <summary>Months of its purchases a band keeps in coin before it lends or buys land with the rest.</summary>
    public double BandReserveMonths = 3;
}

/// <summary>Checks the wealth defines.</summary>
public static class WealthDefinesCheck
{
    public static void Validate(Defines d, Action<bool, string> need)
    {
        static bool Shares(List<double> l) => l.Count == 3 && l.All(x => x >= 0) && Math.Abs(l.Sum() - 1) < 1e-6;
        need(Shares(d.BandPeoplePeasants) && Shares(d.BandPeopleBurghers), "band_people_peasants and band_people_burghers need three shares summing to 1");
        need(Shares(d.BandHoldingsPeasants) && Shares(d.BandHoldingsBurghers) && d.BandHoldingsPeasants[0] == 0 && d.BandHoldingsBurghers[0] == 0,
            "band_holdings_peasants and band_holdings_burghers need three shares summing to 1, the first 0 (the landless hold none)");
        need(d.BandLabourSharePeasants is > 0 and <= 1 && d.BandLabourShareBurghers is > 0 and <= 1, "band_labour_share_* must be in (0, 1]");
        need(d.TitheCoinShare is >= 0 and <= 1 && d.HouseholdWagesShare is >= 0 and <= 1 && d.RetinueGentryShare is >= 0 and <= 1,
            "tithe_coin_share, household_wages_share and retinue_gentry_share must be in [0, 1]");
        need(d.VillageLoanRate is >= 0 and < 1 && d.LandSecureRate is > 0 and < 1, "village_loan_rate must be in [0, 1), land_secure_rate in (0, 1)");
        need(d.DebtToleranceMonths >= 1 && d.WorkDaysYear > 0 && d.BandReserveMonths >= 0, "debt_tolerance_months >= 1, work_days_year > 0, band_reserve_months >= 0");
    }
}
