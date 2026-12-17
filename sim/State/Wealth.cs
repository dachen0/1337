namespace Sim.State;

/// <summary>
/// Wealth W1 (sim/Systems/Wealth*.cs; docs/design/wealth.md §1.2, §2, §3, §8.1, §9, §15 W1): the holding bands of each
/// province. Bands by index: 0 landless, 1 smallholders, 2 full holders (peasants); 3 wage-workers, 4 masters, 5
/// merchants and rentiers (burghers); 6 the nobles; 7 the clergy. A band's coin is in the ledger (CoinLedger.Pops).
/// </summary>
public sealed class WealthState
{
    public const int Bands = 8;
    /// <summary>Grain slots a province: the eight bands, then the barn of the province's holder (its lord, or the crown's
    /// stewards on the domain) and the crown's granary.</summary>
    public const int Slots = 10;
    public const int HolderBarn = 8, CrownBarn = 9;

    /// <summary>[province × 8 + band]: the band's share of its class's people in the province (each class sums to 1).</summary>
    public double[] People = Array.Empty<double>();
    /// <summary>[province × 8 + band]: the band's share of the land its class works (peasants) or of its stock (burghers).</summary>
    public double[] Holdings = Array.Empty<double>();
    /// <summary>[province × 2 + owner]: the share of the peasants' land owned by the merchants' band (0) or the province's
    /// holder (1) and let to the peasants, who pay its rent.</summary>
    public double[] Leased = Array.Empty<double>();
    /// <summary>[province]: last month's rent of the land the holder bought or took and let (gold at 1337 prices), the
    /// lord's income from it (read between the monthly passes, so kept).</summary>
    public double[] LeaseRent = Array.Empty<double>();
    /// <summary>[province × 10 + slot]: thousands of rations of the province's food each band, barn or granary owns.</summary>
    public double[] Grain = Array.Empty<double>();
    /// <summary>[province]: the province's food at the last pass; owned grain falls with it as the province eats.</summary>
    public double[] FoodRef = Array.Empty<double>();
    /// <summary>[province × 8 + band]: dues the band could not pay, owed to the province's holder and to the crown (gold at
    /// 1337 prices, no interest; payable at the next rent day).</summary>
    public double[] Arrears = Array.Empty<double>(), ArrearsCrown = Array.Empty<double>();
    /// <summary>[province × 8 + band]: the day its oldest unpaid debt fell due (-1: none).</summary>
    public int[] DebtSince = Array.Empty<int>();
    /// <summary>Village loans, one record a creditor and debtor band of a province.</summary>
    public List<BandLoan> Loans = new();
    /// <summary>[province × Counters + counter]: this year's and last year's counts (see <c>WealthCounter</c>).</summary>
    public double[] Year = Array.Empty<double>(), LastYear = Array.Empty<double>();
    /// <summary>World totals since the opening, by <c>WealthCounter</c>.</summary>
    public double[] World = Array.Empty<double>();
    /// <summary>[lord]: the household's standard a month (gold at 1337 prices) the lordship keeps (WealthLords.cs); 0: not yet set.</summary>
    public double[] LordStandard = Array.Empty<double>();
    /// <summary>[lord]: the head at the last reckoning (a new one: the old has died and his bequests are paid).</summary>
    public int[] LordHead = Array.Empty<int>();
    /// <summary>World totals since the opening of the lords' half-years, by <c>LordFlow</c> (gold at 1337 prices).</summary>
    public double[] LordFlows = Array.Empty<double>();
    /// <summary>[lord]: its coin and plate less debts at its last reckoning (LordFlow.Saved).</summary>
    public double[] LordNetLast = Array.Empty<double>();
}

/// <summary>A village loan: what a band owes another band of the same province (gold at 1337 prices).</summary>
public sealed class BandLoan
{
    public int Province;
    public byte Creditor, Debtor;
    public double Principal;
    /// <summary>Interest accrued and not yet paid.</summary>
    public double Interest;
    /// <summary>The day it was made (or last added to).</summary>
    public int Day;
}
