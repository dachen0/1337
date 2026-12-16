namespace Sim.State;

/// <summary>
/// Saved state of the markets (sim/Systems/Markets.cs, docs/design/markets.md). Null in <see cref="GameState"/> while
/// markets are off, so a game without them saves exactly as before. Arrays "per good" are indexed by market good
/// (common/market_goods). Links between markets and the days from each province to its town are derived from this
/// and the map, and rebuilt on load.
/// </summary>
public sealed class MarketsState
{
    /// <summary>Per good: the multiplier on the pop classes' demand that made the world's demand equal its supply at base prices.</summary>
    public double[] DemandScale = Array.Empty<double>();
    /// <summary>
    /// Per good: the output-weighted share of the town price lost carting goods to market at the start. Farm-gate
    /// prices are relative to it (the average producer gets the base price when the town's price is 1), so a new game
    /// starts at fixed-price output.
    /// </summary>
    public double[] AccessMean = Array.Empty<double>();
    /// <summary>Per province: the market it belongs to (index into <see cref="List"/>), or -1 for the sea.</summary>
    public int[] ProvinceMarket = Array.Empty<int>();
    /// <summary>Markets in order of their town's province id.</summary>
    public List<MarketState> List = new();
    /// <summary>Last month's trade between markets (for the map, tooltips and statistics).</summary>
    public List<LinkFlow> Flows = new();
    /// <summary>Year the markets last formed (1 January).</summary>
    public int FormedYear;
}

/// <summary>A town and its hinterland: one price per good.</summary>
public sealed class MarketState
{
    public int Town;
    /// <summary>Toll on goods leaving the market, as a share of their value.</summary>
    public double Toll;
    // Per good. Food: stocks are the provinces' food (Harvest.cs); Stock stays 0 and prices are for display.
    public double[] Stock = Array.Empty<double>(), Price = Array.Empty<double>();
    /// <summary>Goods on the way here; they arrive at the start of next month.</summary>
    public double[] Arriving = Array.Empty<double>();
    // Last month, per good: made here, normal demand (people and inputs), available after trade, eaten or used,
    // spoiled, sent away and bought in (in transit), and the share of normal demand that was met.
    public double[] Supply = Array.Empty<double>(), Demand = Array.Empty<double>(), Avail = Array.Empty<double>();
    /// <summary>Food the market's provinces must hold to last to their harvests, as the food price last saw it.</summary>
    public double FoodNorm;
    public double[] Consumed = Array.Empty<double>(), Spoiled = Array.Empty<double>();
    public double[] Exports = Array.Empty<double>(), Imports = Array.Empty<double>(), Met = Array.Empty<double>();
    /// <summary>Last month: merchants' margins earned in the town (a "Trade" line in its output), and tolls taken (gold).</summary>
    public double Margin, Tolls;
    /// <summary>Last month: loads the market's carriers could move by land and by sea, and loads used.</summary>
    public double LandCapacity, SeaCapacity, LandUsed, SeaUsed;
}

/// <summary>
/// One good moved along one link in one direction in a month, with the prices that made it pay (for "no flow below
/// cost" and the link tooltip). Prices are indices (1 = base price); carriage, toll and duties are shares of the base
/// price per unit.
/// </summary>
public sealed class LinkFlow
{
    public int Link, From, To, Good;
    /// <summary>The countries holding the two towns when the goods moved.</summary>
    public int FromCountry = -1, ToCountry = -1;
    public double Amount;
    public double PriceFrom, PriceTo, Carriage, Toll, DutyOut, DutyIn;
    /// <summary>Gold: the value at the exporter's price, and the margin, toll and customs it paid.</summary>
    public double Value, Margin, TollPaid, CustomsOut, CustomsIn;

    /// <summary>What the goods cost landed at the importer: price × (1 + toll + duties) + carriage.</summary>
    public double Landed => PriceFrom * (1 + Toll + DutyOut + DutyIn) + Carriage;
}

/// <summary>A crown's trade policy (Markets.cs). Null while markets are off.</summary>
public sealed class CountryTrade
{
    /// <summary>Per good: duty on exports leaving and imports entering the realm, as a share of value.</summary>
    public double[] ExportDuty = Array.Empty<double>(), ImportDuty = Array.Empty<double>();
    /// <summary>Per good: the town of the market through which all exports must leave, or -1.</summary>
    public int[] Staple = Array.Empty<int>();
    public List<Embargo> Embargoes = new();
    /// <summary>Last month (gold): customs collected, and per good; tolls from the crown's towns.</summary>
    public double Customs, Tolls;
    public double[] CustomsByGood = Array.Empty<double>();
    // AI memory: when each duty last changed (day), its rate and taxed trade (gold a month) before the change.
    public int[] DutyChanged = Array.Empty<int>();
    public double[] DutyBefore = Array.Empty<double>(), BaseBefore = Array.Empty<double>();
    /// <summary>Why the crown last changed its trade policy (for tooltips).</summary>
    public string Reason = "";
}

/// <summary>No goods in <see cref="Goods"/> (a bit per market good) go from our markets to the target's.</summary>
public sealed class Embargo
{
    public int Target;
    public int Goods;
    public int Since;
    public string Reason = "";
}
