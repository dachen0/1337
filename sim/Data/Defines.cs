namespace Sim.Data;

/// <summary>
/// Tunable constants. Loaded from every file in common/defines/ (later files override single keys),
/// so a mod can change one number without copying the rest. JSON keys are snake_case of the field names.
/// </summary>
public sealed class Defines
{
    // --- Economy (per month; pops and jobs are counted in thousands) ---
    /// <summary>Crown taxes as a share of a province's output (before tax_efficiency).</summary>
    public double TaxShare = 0.02;
    /// <summary>The landholder's take (rents, dues, demesne profit) as a share of the output of the land they hold.</summary>
    public double RentShare = 0.16;
    /// <summary>Share of every province's land the crown holds as its own domain, and the extra share in its capital.</summary>
    public double CrownDomainShare = 0;
    public double CapitalDomainShare = 0.5;
    /// <summary>The money unit in pounds sterling of 1340, for display (output per head) only.</summary>
    public double PoundsPerGold = 35;
    /// <summary>Output per worker is multiplied by this plus the workers' satisfaction.</summary>
    public double OutputSatisfactionBase = 0.5;
    /// <summary>Jobs everyone's presence creates (parish clergy, village crafts), per inhabitant.</summary>
    public List<PopulationJobDef> PopulationJobs = new();
    /// <summary>Bounds on a province's size relative to the average, for pop capacity and land jobs.</summary>
    public double AreaFactorMin = 0.4;
    public double AreaFactorMax = 2.5;
    public double ManpowerPerPop = 1.0;
    public int ManpowerRecoveryMonths = 60;
    public double DebtInterest = 0.01;

    // --- Population ---
    public double BasePopGrowth = 0.003;
    public double SatisfactionBase = 0.5;
    public double SatisfactionPrimaryCulture = 0.15;
    public double SatisfactionForeignCulture = -0.15;
    public double SatisfactionStateReligion = 0.15;
    public double SatisfactionOtherReligion = -0.2;
    public double SatisfactionDrift = 0.1;
    /// <summary>Satisfaction target change for a group whose class is entirely unemployed (scaled by the unemployed share).</summary>
    public double SatisfactionUnemployment = -0.3;
    /// <summary>Yearly growth change for a group whose class is entirely unemployed (scaled by the unemployed share).</summary>
    public double GrowthUnemployment = -0.02;
    public double AssimilationYearly = 0.01;
    public double ConversionYearly = 0.008;

    // --- Harvest, food, prices and famine (Harvest.cs; docs/design/harvests.md) ---
    // Food is counted in rations: one ration feeds one person for a year at subsistence.
    /// <summary>Month (1-12) the harvest comes in; the food year runs from it to the next.</summary>
    public int HarvestMonth = 8;
    /// <summary>Rations a head eats in a year when food is plentiful at a normal price (above subsistence: ale, fodder, a better diet).</summary>
    public double FoodNormalRation = 1.3;
    /// <summary>Standard deviation of a province's yearly yield factor on average land (before terrain and latitude).</summary>
    public double HarvestVariability = 0.2;
    /// <summary>Negative skew of yields: failures are deeper than bumper years are high.</summary>
    public double HarvestSkew = 0.15;
    /// <summary>Extra variability towards the poles: × (1 + this) at the pole, from half-way there.</summary>
    public double HarvestColdVariability = 0.4;
    public double HarvestMin = 0.1;
    public double HarvestMax = 1.6;
    /// <summary>Correlation of a province's weather with last year's (seed corn, persistent patterns).</summary>
    public double WeatherPersistence = 0.25;
    /// <summary>Feature sizes of the weather field in map pixels, and the weights of the large, regional and local parts.</summary>
    public double WeatherLargeScale = 1500;
    public double WeatherRegionalScale = 400;
    public double WeatherLargeWeight = 0.7;
    public double WeatherRegionalWeight = 0.55;
    public double WeatherLocalWeight = 0.35;
    /// <summary>Food per worker rises by this × the share of the province's food jobs left vacant (better land per head when the land is not full).</summary>
    public double FoodLandAbundance = 0.5;
    /// <summary>Share of a year's need a province keeps in store without granaries, and the yearly spoilage of stores.</summary>
    public double FoodStoreBase = 0.08;
    public double FoodSpoilage = 0.2;
    /// <summary>Price elasticity of food demand (King's law ≈ 0.4): the price index is (supply / normal)^(-1/elasticity).</summary>
    public double FoodPriceElasticity = 0.4;
    /// <summary>Elasticity above the normal ration: surplus goes to ale, fodder and a better diet, so prices fall less steeply.</summary>
    public double FoodSurplusElasticity = 1.0;
    public double FoodPriceMin = 0.4;
    public double FoodPriceMax = 5.0;
    /// <summary>Trade after the harvest: cost per day of overland carting and per sea crossing, as a share of the price.</summary>
    public double FoodTradeLandCost = 0.025;
    public double FoodTradeSeaBase = 0.08;
    public double FoodTradeSeaPerZone = 0.03;
    /// <summary>Sea zones a cargo crosses at most in one leg (longer voyages go port to port).</summary>
    public int FoodTradeSeaRange = 2;
    /// <summary>Extra cost of trading across a border (tolls, staples).</summary>
    public double FoodTradeBorderCost = 0.08;
    /// <summary>Most food a route can carry in a year, as a share of the smaller end's yearly need.</summary>
    public double FoodTradeLandCapacity = 0.12;
    public double FoodTradeSeaCapacity = 0.3;
    public int FoodTradePasses = 6;
    /// <summary>Hunger starts when the yearly ration per head falls below this (the poor first) and is total at the second.</summary>
    public double HungerStart = 1.0;
    public double HungerFull = 0.5;
    /// <summary>Extra yearly deaths at total hunger (scaled by hunger squared and the class's vulnerability).</summary>
    public double FamineMortality = 0.15;
    /// <summary>Yearly growth change at total hunger (fewer births).</summary>
    public double FamineFertility = -0.02;
    /// <summary>Satisfaction target change at total hunger, and per 100% the food price is above normal (up to +200%).</summary>
    public double FamineSatisfaction = -0.5;
    public double FoodPriceSatisfaction = -0.1;
    /// <summary>Share of the crown's take left unpaid (arrears) at total hunger.</summary>
    public double FamineArrears = 0.5;
    /// <summary>A province counts as in famine (messages, statistics) at this hunger.</summary>
    public double FamineThreshold = 0.25;
    /// <summary>Gold for a thousand rations of grain at a normal price, and the mark-up on grain bought from abroad.</summary>
    public double GrainGoldPerRation = 6;
    public double GrainImportPremium = 0.5;
    /// <summary>Satisfaction target change in provinces in famine while the crown remits its taxes.</summary>
    public double RemitTaxesSatisfaction = 0.1;

    // --- Military ---
    public int RegimentSize = 1000;
    public double RegimentCost = 10;
    public double RegimentUpkeep = 0.2;
    public double BaseMorale = 3.0;
    public double RecruitMorale = 0.5;
    public double MoraleRecoveryDaily = 0.03;
    public double ReinforceMonthly = 0.2;
    public double CasualtyRate = 0.012;
    public double MoraleDamage = 0.25;
    public double PursuitLosses = 0.1;
    public double MinArmyMen = 100;
    public double SiegeBaseDays = 20;
    public double SiegeDaysPerFortLevel = 60;
    public double MinSiegeMen = 1000;
    public double MovePixelsPerDay = 12;
    public double RetreatSpeed = 1.5;

    // --- War and peace ---
    public double BattleScorePerThousand = 1.5;
    public double MaxBattleScoreGain = 10;
    public double MaxBattleScore = 40;
    public int TruceYears = 5;
    public double PeaceGoldMonths = 60;
    public double UnoccupiedProvinceCostFactor = 1.5;
    public double WillingnessPerMonth = 0.5;
    public double MaxWillingness = 30;
    public int OfferExpiryDays = 60;

    // --- AI ---
    public double AiWarChance = 0.02;
    public double AiWarRatio = 1.5;
    public int AiWarCooldownMonths = 36;
    public int AiPeaceCooldownDays = 120;
    public double AiMilitaryShare = 0.3;
    public double AiMilitaryShareWar = 0.55;
    public int AiGraceMonths = 6;
}
