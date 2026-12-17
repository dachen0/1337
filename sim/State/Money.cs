namespace Sim.State;

/// <summary>
/// Named flows of coin into and out of a market (sim/Systems/Money.cs). Used as array indices in saves: never renumber.
/// </summary>
public enum CoinFlow : byte
{
    /// <summary>Goods sold to other markets: their buyers' coin comes in.</summary>
    TradeIn = 0,
    /// <summary>Goods bought from other markets: coin goes out to pay for them.</summary>
    TradeOut = 1,
    /// <summary>The crown's revenue collected here (the purse takes it in).</summary>
    Taxes = 2,
    /// <summary>The crown's spending here: armies where they stand, the court and the balance at the capital.</summary>
    Spending = 3,
    /// <summary>Silver from the market's mines, struck at its mint.</summary>
    Mines = 4,
    /// <summary>Bullion landed from beyond the map (the western placeholder; ventures' far shores later).</summary>
    Sources = 5,
    /// <summary>Bullion paid out through the gateways to the East (sinks).</summary>
    Sinks = 6,
    /// <summary>Coin worn thin, lost and buried.</summary>
    Wear = 7,
    /// <summary>Good coin leaving a debased realm for its neighbours (negative there, positive where it arrives).</summary>
    Gresham = 8,
    /// <summary>Church dues, ransoms, tribute and plunder moved by other systems (<c>MoveCoin</c>).</summary>
    Transfers = 9,
    /// <summary>The markets were re-formed: coin passed on with the land.</summary>
    Reformed = 10,
    /// <summary>Bullion carried by merchants from markets where silver buys little to where it buys more.</summary>
    Carried = 11,
}

/// <summary>
/// Saved state of money and bullion (sim/Systems/Money*.cs, docs/design/money.md). Null in <see cref="GameState"/>
/// while money is off (money_enabled false, or markets off), so such a game saves exactly as before.
/// Silver is counted in gold units: the silver in one gold of 1340 (£35, about 11.2 kg).
/// </summary>
public sealed class MoneyState
{
    /// <summary>Per market, in the order of <see cref="MarketsState.List"/>.</summary>
    public List<MarketMoney> Markets = new();
    /// <summary>The markets' map (province → market) when coin was last matched to them, to pass coin on when they re-form.</summary>
    public int[] ProvinceMarket = Array.Empty<int>();
    /// <summary><see cref="MarketsState.FormedYear"/> when coin was last matched to the markets.</summary>
    public int SyncedFormedYear;
    /// <summary>Per country (indexed by country id): its silver level, mints and coinage.</summary>
    public List<RealmMoney> Realms = new();
    /// <summary>Ore fields, known and hidden, in province order.</summary>
    public List<OreField> Fields = new();
    /// <summary>
    /// Bullion entering or leaving the map: the placeholder West and East, and later the ventures' far shores. The one
    /// interface between prices and the world beyond the map: each record gives a yearly flow by metal and the markets
    /// it passes through.
    /// </summary>
    public List<BullionNode> Nodes = new();
    /// <summary>
    /// False until the first month's pass: the game's output is only reckoned right after the first markets step, so
    /// the coin is set to what trade needs then (P = 1), and the start's books open there.
    /// </summary>
    public bool Calibrated;
    /// <summary>A harness scenario applied at the start ("" none; "closed", "west"): see <c>Simulation.ApplyMoneyScenario</c>.</summary>
    public string Scenario = "";
    /// <summary>The stream of chance for prospecting and the fields' richness (apart from the game's, so money does not shift other draws).</summary>
    public Rng Rng = new(1);
    /// <summary>Coin worn, lost and buried each year (coin_wear; a harness scenario may close it).</summary>
    public double WearRate;
    /// <summary>
    /// World coin at the start, and silver mined, landed from beyond the map, drained out, worn and created for new
    /// markets since: coin now = start + mined + landed − drained − worn + created (checked by the invariants).
    /// </summary>
    public double StartCoin, Mined, Landed, Drained, Worn, Created;
    /// <summary>Last month's world totals by <see cref="CoinFlow"/> (statistics and the ledger).</summary>
    public double[] WorldFlows = new double[MarketMoney.Flows];
    /// <summary>
    /// The ledger (docs/design/money.md "The ledger"; sim/Systems/MoneyLedger.cs): every holder's coin by metal, opened at
    /// the first month's pass. Null while ledger_enabled is off or before the opening, so such a game saves as before.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CoinLedger? Ledger;
    /// <summary>
    /// Wealth W1 (Wealth*.cs, docs/design/wealth.md §15 W1): the holding bands' balance sheets other than coin (their coin
    /// is the ledger's <see cref="CoinLedger.Pops"/>). Null while wealth_bands is off, so such a game saves as before.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public WealthState? Wealth;
}

/// <summary>The two metals of the coin. Every balance and transfer of the ledger names one. Never renumber.</summary>
public enum Metal : byte { Silver = 0, Gold = 1 }

/// <summary>
/// The ledger's balances (sim/Systems/MoneyLedger.cs). Each holder kind keeps its coin here by metal, at [id × 2 + metal]:
/// silver in gold units of silver (11.2 kg), gold in the same unit at the reference ratio (gold_silver_ratio, 1 = 1.02 kg
/// of gold). The views every system reads (a crown's <c>Treasury</c>, a lord's chest, a company's purse, a market's
/// <c>Coin</c>) are derived from these and re-derived after every transfer. The counters close the books per metal:
/// Σ balances = opening + struck + from beyond − worn − lost − to beyond.
/// </summary>
public sealed class CoinLedger
{
    /// <summary>Crowns by country id, lords by lord id, lenders (banking houses) by province, markets by market index.</summary>
    public double[] Crown = Array.Empty<double>(), Lord = Array.Empty<double>(), Lender = Array.Empty<double>(), Market = Array.Empty<double>();
    /// <summary>Free companies' purses by company id, in id order.</summary>
    public List<CompanyCoin> Companies = new();
    /// <summary>Wealth W1: the holding bands' coin by (province × 8 + band) × 2 + metal; empty while wealth_bands is off.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public double[]? Pops;
    /// <summary>Wealth W1: the lordships' plate and jewels by lord × 2 + metal (WealthLords.cs); absent until a lord buys plate.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public double[]? Plate;
    /// <summary>Wealth W3: the named firms' metal [firm × 2 + metal] (WealthFirms.cs); null until they open.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public double[]? Firm;
    /// <summary>Wealth W3: each firm's seat (province), so that the ledger prices a firm's coin without the wealth state.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int[]? FirmSeat;
    /// <summary>Wealth W3: the guilds' chests [guild × 2 + metal] and their towns (WealthGuilds.cs); null until they open.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public double[]? Guild;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int[]? GuildTown;
    /// <summary>Per market: gold's price in silver against the reference ratio (1 = gold_silver_ratio), and the
    /// market's opening silver and gold (the quantity rule moves the ratio with each metal's stock against these).</summary>
    public double[] Ratio = Array.Empty<double>(), Opening = Array.Empty<double>();
    /// <summary>Per market: its coin (in silver) at the last money pass, to split the month's change by flow.</summary>
    public double[] AtPass = Array.Empty<double>();
    /// <summary>What crowns and lords booked as paid and could not pay for want of coin, by payer and payee (gold at
    /// 1337 prices): paid first from the next coin they receive, cleared into Finance's arrears or forgiven.</summary>
    public List<Owed> Owed = new();
    /// <summary>The books per metal [silver, gold]: opening stock (struck before 1337), mined and struck, landed from
    /// beyond the map, worn, lost (hoards no one recovers), paid beyond the map.</summary>
    public double[] Opened = new double[2], Struck = new double[2], FromBeyond = new double[2], Worn = new double[2], Lost = new double[2], ToBeyond = new double[2];
    /// <summary>Statistics (gold at 1337 prices since the opening): dues not collected for want of coin, kind consumed on the spot.</summary>
    public double DuesUncollected, KindConsumed;
}

/// <summary>A free company's coin by metal.</summary>
public sealed class CompanyCoin
{
    public int Id;
    public double Silver, Gold;
}

/// <summary>A sum a crown or lord booked as paid and could not pay: owed by the payer to the payee.</summary>
public sealed class Owed
{
    public byte PayerKind, PayeeKind;
    public int Payer, Payee;
    public byte Cause;
    public double Gold;
}

/// <summary>A market's coin and price level.</summary>
public sealed class MarketMoney
{
    public const int Flows = 12;
    /// <summary>The market's town (province), to recognise it when the markets re-form.</summary>
    public int Town;
    /// <summary>Silver in circulation here (gold units).</summary>
    public double Coin;
    /// <summary>The silver price level P: 1 at the start. Multiplies the markets' relative prices into silver prices.</summary>
    public double Level = 1;
    /// <summary>Monetization μ: the share of output that passes through coin (towns use coin, labour rent does not). Yearly.</summary>
    public double Mu;
    /// <summary>Real output of the market's provinces, gold a month at 1337 prices (reckoned each January).</summary>
    public double Output;
    /// <summary>ln(κμY) at the start: the coin the market's trade then needed. ln P = Σ <see cref="Ln"/> − (ln κμY − this) + lag.</summary>
    public double Base;
    /// <summary>Last month's coin in (positive) and out (negative), by <see cref="CoinFlow"/>.</summary>
    public double[] Last = new double[Flows];
    /// <summary>This month's coin moved by other systems (<c>MoveCoin</c>), already applied; shown with the month's flows.</summary>
    public double[] Pending = new double[Flows];
    /// <summary>Change in ln(coin) since the start, by <see cref="CoinFlow"/>: what moved the coin.</summary>
    public double[] Ln = new double[Flows];
    /// <summary>Last month: the share of imports merchants wanted that the market could not pay for.</summary>
    public double Cut;
    /// <summary>The price level each January, oldest first (at most money_history_years).</summary>
    public List<double> History = new();
}

/// <summary>A realm's money: its silver level over its markets, its mints and its coinage.</summary>
public sealed class RealmMoney
{
    /// <summary>The silver price level over the realm's markets, weighted by its output in each (1 at the start).</summary>
    public double Level = 1;
    /// <summary>Markets the realm has output in and its share of each market's output (its part of the coin). Yearly.</summary>
    public int[] Markets = Array.Empty<int>();
    public double[] Share = Array.Empty<double>();
    /// <summary>Of the realm's output, the share in each of <see cref="Markets"/> (for its level); of its revenue, the share raised in each (for the purse).</summary>
    public double[] OutputWeight = Array.Empty<double>(), RevenueWeight = Array.Empty<double>();
    /// <summary>Last month: silver struck at the realm's mints, and the crown's fees and mining regale (gold at 1337 prices).</summary>
    public double Struck, MintIncome, Regale;
    /// <summary>Silver struck this year so far, and a slow mean of past years (for an idle mint).</summary>
    public double StruckYear, StruckMean;
    public bool Idle;
    /// <summary>Days of debasement steps in the last debase_repeat_years (each one yields less).</summary>
    public List<int> DebaseDays = new();
    /// <summary>Silver still to leave the realm in good coin after a debasement (Gresham), and the months left.</summary>
    public double GreshamPending;
    public int GreshamMonths;
    /// <summary>Silver taken by debasement since the start (statistics).</summary>
    public double Seigniorage;
    /// <summary>The realm's money against silver (<c>Finance.Prices / Level</c>) each January, oldest first.</summary>
    public List<double> MoneyHistory = new();
    /// <summary>The highest multiple of the 1337 price level (in the realm's money) already chronicled.</summary>
    public double Chronicled = 1;
}

/// <summary>
/// An ore field (docs/design/money.md §6): a province's silver (or gold, counted as silver), in four classes reached
/// with mining depth: shallow, deep (deep drainage), silver in copper (the saiger process) and low-grade (amalgamation).
/// </summary>
public sealed class OreField
{
    public string Id = "";
    public string Name = "";
    public int Province;
    /// <summary>Gold counts as silver at gold_silver_ratio.</summary>
    public bool Gold;
    /// <summary>Silver a year at full manning on fresh ore (gold units).</summary>
    public double Peak;
    /// <summary>Silver in the ground by class: shallow, deep, copper, low-grade (gold units).</summary>
    public double[] Reserves = new double[4];
    /// <summary>Silver taken out so far (gold units), the oldest workings first.</summary>
    public double Extracted;
    public bool Known;
    /// <summary>How likely prospectors are to find it in a year, relative to others (hidden fields).</summary>
    public double Prior = 1;
    /// <summary>Last month's silver, this year's so far, and last year's.</summary>
    public double Month, ThisYear, LastYear;
    /// <summary>Year the field was found (-1: known at the start) and year its reachable ore ran out (-1).</summary>
    public int FoundYear = -1, ExhaustedYear = -1;
}

/// <summary>
/// Bullion passing between the map and the world beyond it: a source (silver or gold landed) or a sink (silver paid out).
/// The placeholder West and East run their own stylised models (<see cref="Model"/>); a record with no model is driven
/// by whoever supplies it (the ventures system), which sets <see cref="Yearly"/> each year.
/// </summary>
public sealed class BullionNode
{
    public string Id = "";
    public string Name = "";
    /// <summary>Leaves the map (true) or enters it.</summary>
    public bool Sink;
    public bool Gold;
    public bool Open;
    /// <summary>"east" or "west" (placeholders run in Money.cs), "steady" (a fixed flow), or "" (set from outside).</summary>
    public string Model = "";
    /// <summary>Town provinces of the markets it passes through, and the share through each.</summary>
    public int[] Gates = Array.Empty<int>();
    public double[] GateWeights = Array.Empty<double>();
    /// <summary>This year's flow (silver, gold units a year).</summary>
    public double Yearly;
    /// <summary>The East: silver piled up beyond the gateways. The West: silver taken out of its fields.</summary>
    public double Stock;
    /// <summary>Year it opened, or -1.</summary>
    public int OpenedYear = -1;
    /// <summary>Silver that passed this year so far, and since the start.</summary>
    public double ThisYear, Total;
}
