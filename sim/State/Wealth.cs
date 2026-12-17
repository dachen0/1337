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
    /// <summary>Wealth W3: the named firms (WealthFirms.cs), by ledger holder id; null until they open.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public List<FirmState>? Firms;
    /// <summary>Wealth W3: the guilds (WealthGuilds.cs), by ledger holder id; null until they open.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public List<GuildState>? Guilds;
    /// <summary>Wealth W3: the guilds' seed, for their keyed draws (the councils), taken when they open.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public ulong GuildSeed;
}

/// <summary>A town's body of masters (wealth W3 part 2, WealthGuilds.cs): its chest is in the ledger (HolderKind.Guild).</summary>
public sealed class GuildState
{
    /// <summary>The town (province) and its custom (index into guild_customs).</summary>
    public int Town = -1, Custom;
    /// <summary>Whether the guild holds the town's council (it then keeps entry as it is after a plague).</summary>
    public bool Council;
    /// <summary>Years left of entry eased after a plague (the fee cut), and the burgher class's size last January (thousands).</summary>
    public int Relief;
    public double LastSize;
    /// <summary>Since the opening: people who became masters by the fee and as masters' sons, and journeymen who had served
    /// their term and found no place or could not pay, counted each year they waited (thousands); fees, dues and aid (gold
    /// at 1337 prices); plagues seen.</summary>
    public double Entered, Sons, Refused, Fees, Dues, Aid;
    public int Plagues;
}

/// <summary>A named firm (wealth W3, WealthFirms.cs): its coin is in the ledger (HolderKind.Firm, id its index).</summary>
public sealed class FirmState
{
    public string Id = "";
    /// <summary>The seat (the partners' town) and the branches, provinces.</summary>
    public int Seat = -1;
    public int[] Branches = Array.Empty<int>();
    /// <summary>The partners' capital at the opening (gold at 1337 prices): the value of its stake in the stock in trade then.</summary>
    public double Capital;
    /// <summary>Deposits by lord (claims on the firm, gold at 1337 prices, interest credited monthly).</summary>
    public List<FirmDeposit> Deposits = new();
    /// <summary>[seat, then each branch]: the firm's share of the stock in trade at that town's market (the merchants'
    /// band holds the rest), and so of the merchants' margin there.</summary>
    public double[] Stake = Array.Empty<double>();
    /// <summary>Since the opening (gold at 1337 prices): margin earned, interest due on deposits (paid in coin or added
    /// to them), deposits taken and repaid, stock bought and sold (from and to the merchants of its towns), dividends
    /// paid, deposits lost by its creditors when it failed.</summary>
    public double Earned, Interest, Deposited, Repaid, Bought, Sold, Dividends, WrittenOff;
    /// <summary>Months in a row that its coin and stock have been worth less than its deposits.</summary>
    public int Insolvent;
    /// <summary>The day it failed (its stock sold and its coin shared among its depositors), or -1.</summary>
    public int FailedDay = -1;
}

public sealed class FirmDeposit
{
    public int Lord;
    public double Principal;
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
