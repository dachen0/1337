namespace Sim.State;

/// <summary>
/// The structures layer (docs/design/structures.md): each realm's four pressures with the slow means they are judged
/// against, its interim institutions, and the provinces' land pressure. Lives in <see cref="GameState.Structures"/>.
/// Yearly series of the pressures go to the ledger (keys <c>pressure_*</c>), which is their history.
/// </summary>
public sealed class StructuresState
{
    /// <summary>Per country, indexed by id (grown on demand: countries born of risings get a fresh record).</summary>
    public List<CountryStructures> Countries = new();
    /// <summary>Per province: land pressure M (0..1, smoothed).</summary>
    public double[] Land = Array.Empty<double>();
    /// <summary>Per province: the welfare people expect (a slow mean of their rations) and the holders' usual take.</summary>
    public double[] Expected = Array.Empty<double>(), BurdenMean = Array.Empty<double>();
    /// <summary>Per lord id: the slow (20-year) mean of its real income (income deflated by food prices), and its
    /// recent (3-year) average: the squeeze is the average below the mean.</summary>
    public List<double> LordIncomeMean = new(), LordIncomeAvg = new();
    /// <summary>Per market (index in the markets' list): the slow means of its trade's value and of its toll.</summary>
    public List<double> TradeMean = new(), TollMean = new();
    /// <summary>Year the pressures were last computed (1 January), or 0.</summary>
    public int Year;
}

/// <summary>One realm's pressures (0..1, smoothed), the slow means behind them and its institutions.</summary>
public sealed class CountryStructures
{
    /// <summary>M̄ (population-weighted land pressure), E (elite), F (fiscal), T (trade), Ψ (stress).</summary>
    public double Land, Elite, Fiscal, Trade, Stress;
    /// <summary>This year's raw terms of each pressure (Land: want, landless, dearth, frustration, burden; Elite: squeeze,
    /// crowding, rivalry; Fiscal: debt, interest, deficit, erosion; Trade: slump, tolls, war, exactions), each its share
    /// of the raw pressure so that they sum to it.</summary>
    public double[][] Terms = Array.Empty<double[]>();
    /// <summary>Each pressure's value before this year's reckoning (for the breakdown: carried over + this year's terms).</summary>
    public double[] Prev = Array.Empty<double>();
    /// <summary>The lords' war party: their weight (0..1) that would back a war on the likeliest target, this year.</summary>
    public double WarParty;
    /// <summary>The elite's terms (realm means, raw this year): squeeze, crowding, rivalry.</summary>
    public double Squeeze, Crowding, Rivalry;
    /// <summary>The trade pressure's war term (raw): share of the realm's trade with partners it is at war with.</summary>
    public double TradeWar;
    /// <summary>Slow mean of real ordinary revenue (gold a year deflated by food prices), for erosion.</summary>
    public double RevenueMean;
    /// <summary>This year's accounts so far (gold): income and spending, and the months counted.</summary>
    public double IncomeYear, ExpensesYear;
    public int MonthsYear;
    /// <summary>Last year's accounts, for the deficit term (0 months: none yet).</summary>
    public double IncomeLastYear, ExpensesLastYear;
    public int MonthsLastYear;
    /// <summary>The pressures have been computed at least once (a new country has none until 1 January).</summary>
    public bool Known;
    /// <summary>Interim institution depths, indexed like <see cref="Sim.Data.StructuresData.Institutions"/>.</summary>
    public double[] Depth = Array.Empty<double>();
    /// <summary>Slow mean of requests for the lords' consent per year (the assembly's use).</summary>
    public double ConsentAsks;
    /// <summary>Day the crown last consulted its lords about a war (-1: never).</summary>
    public int LastAsked = -1;
    /// <summary>Personalness π (0..1), recomputed with the institutions each year.</summary>
    public double Personalness = 1;
    /// <summary>Years in a row the lords' war party has been at least will_not_fight_share while the crown kept the peace.</summary>
    public int WarPartyYears;
}
