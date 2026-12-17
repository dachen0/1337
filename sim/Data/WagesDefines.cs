namespace Sim.Data;

/// <summary>
/// Wages, rents and the land–labour ratio (sim/Systems/Wages.cs, docs/design/wages.md). Values and sources:
/// data/common/defines/04_wages.json and docs/research/wages_rents_risings.md.
/// </summary>
public sealed partial class Defines
{
    /// <summary>Off: jobs v1 (fixed output per worker, the realm's flat rent share), and saves exactly as before.</summary>
    public bool WagesEnabled = true;

    // --- Land per hand ---
    /// <summary>Elasticity of land output to labour (α): land output per hand × x^(α−1) at x hands per holding.</summary>
    public double LandLabourElasticity = 0.3;
    public double LandFactorMax = 2.5;
    /// <summary>The subsistence fill's land factor moves only when the land factor has moved this much (relative): each move re-matches the province's jobs.</summary>
    public double FillFactorStep = 0.01;
    /// <summary>Income elasticity of the commons' demand for crafts and services (population jobs).</summary>
    public double EngelElasticity = 1.0;
    /// <summary>At most this many times the start's population jobs a head.</summary>
    public double DemandMax = 2.5;
    /// <summary>With land to spare (land factor 1.25 and more), the subsistence fill grows this much more than the normal ration (seed, fodder, ale, a bad year).</summary>
    public double FoodMargin = 0.25;
    /// <summary>More hands than holdings (land over-full until it is cleared): less per hand, down to this.</summary>
    public double LandFactorMin = 0.6;
    /// <summary>Land in use grows this share of the gap a year while the land is over-full (assarting, new holdings).</summary>
    public double LandClearing = 0.02;
    /// <summary>Irrigated land: kept land falls this share a year while hands per holding are below irrigation_decay_below ...</summary>
    public double IrrigationDecay = 0.02;
    public double IrrigationDecayBelow = 0.7;
    /// <summary>... and recovers this share a year above irrigation_recover_above.</summary>
    public double IrrigationRecovery = 0.01;
    public double IrrigationRecoverAbove = 0.9;
    public double LandKeptMin = 0.2;

    // --- The division of output ---
    /// <summary>The free rent's share of land output that the land bears when full (Clark; Campbell).</summary>
    public double FreeRentShare = 0.16;
    /// <summary>Extra rent on land held in villeinage, as a share of the free rent (villein land paid about twice).</summary>
    public double ServilePremium = 1.0;
    /// <summary>Holders' dues on output that is not land (mills, tolls, courts).</summary>
    public double DuesShare = 0.04;
    /// <summary>Tithe: the church's share of land output (nominally a tenth, under-assessed).</summary>
    public double TitheShare = 0.08;
    /// <summary>The land rent never takes more than this share of land output (the rest feeds the tenants).</summary>
    public double RentShareMax = 0.5;

    // --- Sticky rent ---
    /// <summary>The rent the land bears: free_rent_share × min(1, x)^rent_land_exponent × (1 + rent_unemployed × u).</summary>
    public double RentLandExponent = 0.0;
    public double RentUnemployed = 0.5;
    /// <summary>Share of the gap between the customary rent and what the land bears closed in a year, falling and rising.</summary>
    public double RentFallRate = 0.05;
    public double RentRiseRate = 0.05;

    // --- Serfdom ---
    /// <summary>Mobility = 1 − serf_tether × serfdom × grip.</summary>
    public double SerfTether = 0.7;
    /// <summary>Yearly erosion: serfdom × serf_erosion × max(0, 1 − x / serf_scarcity_x) × policy × exit.</summary>
    public double SerfErosion = 0.1;
    public double SerfScarcityX = 0.95;
    /// <summary>Exit options: 1 + towns (burgher share against world_town_share) + weak grip + rival holders nearby, within bounds.</summary>
    public double SerfExitTowns = 0.5;
    public double WorldTownShare = 0.07;
    public double SerfExitGrip = 1.0;
    public double SerfExitRivals = 0.15;
    public double SerfExitMin = 0.2;
    public double SerfExitMax = 2.5;
    /// <summary>Binding: serfdom grows this share of (1 − serfdom) a year under a lord's Bind policy.</summary>
    public double SerfBindGrowth = 0.02;
    /// <summary>A lord may bind only where the crown's grip at its seat is below this.</summary>
    public double SerfBindGripMax = 0.4;
    /// <summary>Serfdom where most people are burghers is lower: × (1 − serf_town_factor × burgher share).</summary>
    public double SerfTownFactor = 2.0;
    /// <summary>Added to the realm type's serfdom on irrigated land (canals need many hands, kept by force).</summary>
    public double SerfIrrigated = 0.25;

    // --- Manor policies (premium ×, erosion ×) ---
    public double ReactionPremium = 1.3;
    public double ReactionErosion = 0.5;
    public double CommutePremium = 0.5;
    public double CommuteErosion = 3;
    public double BindPremium = 1.3;
    public double BindErosion = 0;

    // --- Wage laws ---
    /// <summary>Cap: income per worker at the commons' expected standard × (1 + allowance).</summary>
    public double WageLawAllowance = 0;
    /// <summary>Enforcement at levels 1 (proclaimed) and 2 (justices), before grip, compliance and the years.</summary>
    public List<double> WageLawEnforcement = new() { 0.25, 0.5 };
    /// <summary>Enforcement × this a year in force (justices learn to look away).</summary>
    public double WageLawDecay = 0.95;
    /// <summary>Share of workers who work for hire (servants and labourers); only their pay is capped.</summary>
    public double HiredShare = 0.45;
    /// <summary>Share of wages withheld that the crown takes in fines.</summary>
    public double WageLawFines = 0.1;
    /// <summary>Gold a month per province for the justices of labourers (level 2).</summary>
    public double JusticeCost = 0.05;
    /// <summary>Towns enforce at this share of the lords' rate.</summary>
    public double TownEnforcement = 0.5;
    public double WageLawLoyalty = 5;
    public double WageLawRepealLoyalty = -5;
    /// <summary>Newcomers pay no crown tax for this many years under Welcome settlers.</summary>
    public int WelcomeSettlersYears = 5;
    public double WelcomeSettlersCost = 0.2;
    public double WelcomeSettlersPull = 0.15;

    // --- Living standards ---
    /// <summary>Gold a month per thousand people that buys the bare-bones basket at normal prices.</summary>
    public double SubsistenceCost = 0.85;
    /// <summary>Share of the basket that is food (priced at the local food price; the rest at the market's goods prices).</summary>
    public double BasketFood = 0.7;
    /// <summary>Expected standard drifts this share of the gap a year toward what people get.</summary>
    public double ExpectedDrift = 0.05;
    /// <summary>Monthly weight of this month's welfare ratio in the two-year living standard that births and deaths follow.</summary>
    public double LivingMonthly = 0.04;
    /// <summary>Satisfaction: living_standard_satisfaction × ln(WR / Expected), within ± living_standard_cap; want below WR 1.</summary>
    public double LivingStandardSatisfaction = 0.25;
    public double LivingStandardCap = 0.15;
    public double WantSatisfaction = -0.1;
    /// <summary>The standard (welfare ratio) at which births and deaths are as in 1337.</summary>
    public double WelfareReference = 1.4;
    /// <summary>Yearly growth: births × ln(WR / reference) within ± births_cap; fewer deaths likewise; chronic want below WR 1.</summary>
    public double WelfareBirths = 0.008;
    public double WelfareBirthsCap = 0.008;
    public double WelfareDeaths = 0.004;
    public double WelfareDeathsCap = 0.005;
    public double WantDeaths = 0.01;

    // --- Migration ---
    public double MigrationRate = 0.03;
    public double MigrationThreshold = 0.15;
    public double MigrationBorder = 0.5;
    public double MigrationOutflowMax = 0.05;
    /// <summary>Peasants become burghers to fill vacant burgher jobs, up to this share of the peasants a year.</summary>
    public double TownDraw = 0.005;

    // --- The lords' squeeze and their AI ---
    /// <summary>Years over which a lord's income is averaged (its expectation).</summary>
    public double LordIncomeYears = 20;
    public double SqueezeReaction = 0.15;
    public double ReactionGripMin = 0.6;
    public double CommuteFlight = 0.02;
    public double CommuteSerfdom = 0.15;
    /// <summary>Loyalty of a squeezed lord whose crown has no wage law: squeeze × this (negative).</summary>
    public double SqueezeLoyalty = -20;
    public double SqueezeLoyaltyMax = 8;
    /// <summary>Crown AI: enact a wage law when wages run this far above what the commons expected.</summary>
    public double AiWageLawGap = 0.25;
    public double AiWageLawSqueeze = 0.1;
    public int AiWagesReviewMonths = 12;
}
