namespace Sim.Data;

/// <summary>
/// Tunable constants. Loaded from every file in common/defines/ (later files override single keys),
/// so a mod can change one number without copying the rest. JSON keys are snake_case of the field names.
/// </summary>
public sealed partial class Defines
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
    /// <summary>
    /// Cost of carting grain one day's march overland, as a share of its price. Shared by the harvest's food trade and
    /// the markets (Markets.cs), which scale it by each good's bulk (docs/design/markets.md, "As built").
    /// </summary>
    public double LandCostPerDay = 0.025;
    /// <summary>Trade after the harvest: cost per sea crossing, as a share of the price.</summary>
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

    // --- Campaigning: seasons, supply, attrition, devastation (docs/design/campaigning.md) ---
    // Map scale: NeighborDays = pixels / MovePixelsPerDay, and an army on campaign covers about 19 km a
    // calendar day, so one map pixel is about 19 / 12 = 1.6 km. Used only for display.
    public double CampaignKmPerPixel = 1.6;
    /// <summary>Latitude (degrees) of the top and bottom rows of the map; south of 0 the seasons are reversed.</summary>
    public double CampaignLatTop = 70;
    public double CampaignLatBottom = -70;
    /// <summary>|latitude| where winters start to bite, and the band over which they reach full strength.</summary>
    public double CampaignColdLat = 20;
    public double CampaignColdSpan = 45;
    // Month tables, January..December, for a mid-latitude place (northern hemisphere).
    public double[] CampaignFoodByMonth = { 0.6, 0.5, 0.45, 0.45, 0.6, 0.8, 1.0, 1.25, 1.3, 1.15, 0.9, 0.7 };
    public double[] CampaignWinterByMonth = { 1.0, 0.9, 0.5, 0.1, 0, 0, 0, 0, 0, 0.1, 0.4, 0.8 };
    public double[] CampaignMudByMonth = { 0.1, 0.3, 0.7, 0.5, 0.2, 0, 0, 0, 0.1, 0.4, 0.6, 0.3 };
    public double[] CampaignHeatByMonth = { 0, 0, 0, 0, 0.2, 0.5, 0.9, 1.0, 0.7, 0.3, 0, 0 };
    /// <summary>Per terrain id; missing terrains count 1 (supply) or 0 (winter, frost).</summary>
    public Dictionary<string, double> CampaignTerrainSupply = new()
        { ["farmland"] = 1.2, ["forest"] = 0.8, ["hills"] = 0.85, ["mountains"] = 0.6, ["marsh"] = 0.7, ["desert"] = 0.5, ["tundra"] = 0.6 };
    public Dictionary<string, double> CampaignTerrainWinter = new() { ["mountains"] = 0.35, ["hills"] = 0.1, ["tundra"] = 0.2 };
    public Dictionary<string, double> CampaignTerrainDisease = new() { ["marsh"] = 0.6, ["desert"] = 0.3 };
    public Dictionary<string, double> CampaignTerrainFrost = new() { ["marsh"] = 0.35, ["tundra"] = 0.2 };
    // Movement.
    public double CampaignMudSlow = 0.3;
    public double CampaignSnowSlow = 0.45;
    public double CampaignMinSpeed = 0.35;
    public double CampaignRaidSpeed = 0.6;
    // Supply capacity: men fed per month.
    public double SupplyFriendlyPerHead = 0.06;
    public double SupplyNeighborPerHead = 0.02;
    public double SupplyForagePerHead = 0.3;
    /// <summary>Share of the realm's surplus the crown's purveyors bring to its armies in its own land at war.</summary>
    public double SupplyPurveyance = 0.5;
    public double SupplyRaidForage = 1.5;
    public double SupplySeaMen = 3000;
    public double SupplyBaseMen = 300;
    public double SupplyDevastationLoss = 0.9;
    // Attrition: shares of an army's men lost per month.
    public double AttritionDisease = 0.010;
    public double AttritionDiseaseRefMen = 10000;
    public double AttritionDiseaseSizeExp = 0.25;
    public double AttritionHeatDisease = 0.5;
    public double AttritionCampFoulingDays = 60;
    public double AttritionCampFoulingMax = 1.5;
    public double AttritionSiegeDisease = 1.5;
    public double AttritionExposure = 0.06;
    public double AttritionSiegeExposure = 1.5;
    public double AttritionHunger = 0.15;
    public double AttritionHungerMaxExcess = 3;
    public double AttritionDesertion = 0.005;
    public double AttritionDebtDesertion = 3;
    public double AttritionLowMoraleDesertion = 2;
    public double AttritionHomeDisease = 0.2;
    public double AttritionHomeExposure = 0.1;
    public double AttritionHomeDesertion = 0.1;
    public double AttritionMax = 0.6;
    public double HungerMoraleDaily = 0.02;
    // Who goes home: the rest of each kind of loss dies.
    public double DesertShareDisease = 0.15;
    public double DesertShareExposure = 0.3;
    public double DesertShareHunger = 0.6;
    public double StragglersReturnMonthly = 0.2;
    // Devastation (0..1): monthly rates at full pressure, scaled by what is left (1 - devastation).
    public double DevastationForage = 0.3;
    public double DevastationOccupiedForage = 0.5;
    public double DevastationRequisition = 0.15;
    public double DevastationRaid = 2.0;
    public double DevastationRaidMenPerHead = 0.1;
    public double DevastationSiege = 0.1;
    public double DevastationBattleDaily = 0.01;
    public double DevastationRecovery = 0.03;
    public double DevastationRecoveryFlat = 0.002;
    public double DevastationOutputLoss = 0.8;
    /// <summary>Share of the harvest lost at full devastation (burned fields, lost seed corn and plough beasts).</summary>
    public double DevastationHarvestLoss = 0.5;
    public double DevastationSatisfaction = -0.2;
    public double PlunderPerPop = 0.1;
    // Sieges: the garrison's stores, and how much faster a starving garrison gives in.
    public double SiegeStoreDays = 60;
    public double SiegeStoreDaysPerFortLevel = 45;
    public double SiegeStarvation = 1.0;
    public double SiegeStarvationRampDays = 60;

    // --- Geography layers (map/geography.json; docs/design/geography.md). Every consumer is off by default so the ---
    // --- world's calibration does not move until it is switched on. ---
    /// <summary>A border formed by a river takes extra days to cross, by river class 0..3 (none, minor, navigable, great).</summary>
    public bool GeoRiverCrossings = false;
    public double[] GeoRiverCrossingDays = { 0, 0, 1, 2 };
    /// <summary>Passes are the way over a range (days ×geo_pass_factor); other borders across a range cost ×geo_ridge_factor.</summary>
    public bool GeoMountainPasses = false;
    public double GeoPassFactor = 0.8;
    public double GeoRidgeFactor = 1.5;
    /// <summary>CarriageCost: goods moved along a navigable river cost these fractions of land carriage (per km).</summary>
    public bool GeoRiverCarriage = false;
    public double GeoCarriageDownstream = 0.2;
    public double GeoCarriageUpstream = 0.4;
    public int GeoNavigableClass = 2;
    /// <summary>
    /// Harvests read the climate layer (Geography.cs): HarvestSensitivity (dry, erratic rainfall and short growing
    /// seasons make harvests swing more; irrigated valleys follow the flood) and HarvestMonth (earlier where it is warm).
    /// </summary>
    public bool GeoHarvestClimate = false;
    public double GeoHarvestShortSeason = 200;
    public double GeoHarvestColdWeight = 0.6;
    /// <summary>Weight of erratic rain in HarvestSensitivity: + this × (rainfall CV / CV at geo_harvest_reference_rain − 1) × growing season / 365.</summary>
    public double GeoHarvestDryWeight = 0.5;
    /// <summary>Rain (mm a year) of the temperate core whose yields swing by harvest_variability (southern England, northern France).</summary>
    public double GeoHarvestReferenceRain = 700;
    /// <summary>Terrains whose harvest_variability stands for their climate: with the climate layer the climate gives it instead.</summary>
    public List<string> GeoHarvestClimateTerrains = new() { "desert", "tundra" };
    public double GeoHarvestSensitivityMin = 0.5;
    public double GeoHarvestSensitivityMax = 2.5;
    /// <summary>A desert or steppe province on a river of at least this class is irrigated: the flood, not local rain, sets its harvest.</summary>
    public int GeoIrrigationClass = 2;
    /// <summary>HarvestMonth: grain ripens when the warmth above 5 °C since midwinter reaches this many degree-days ...</summary>
    public double GeoHarvestDegreeDays = 1100;
    /// <summary>... or at the latest this many days after midsummer (short northern summers: barley, oats, spring rye).</summary>
    public double GeoHarvestLatestDays = 30;
    /// <summary>Where the coldest month is at least this warm (°C) and this share of the rain falls in summer, crops follow the rains ...</summary>
    public double GeoHarvestTropicC = 15;
    public double GeoHarvestMonsoonShare = 0.6;
    /// <summary>... and the harvest comes in this month (north of the equator; six months later south of it).</summary>
    public int GeoHarvestWetMonth = 10;
    /// <summary>
    /// Seasons by place (Geography.SeasonAt): the AI's sailing months follow the season at the realm's capital
    /// (turned round south of the equator) instead of the calendar. Off in data/common, so the regional maps keep the
    /// calendar; on for the whole globe (worlds/globe), where realms lie on both sides of the equator.
    /// </summary>
    public bool GeoSeasonByPlace;
    /// <summary>Latitude of the tropics (degrees) for Geography.SeasonAt: within it the year is wet and dry, not warm and cold.</summary>
    public double GeoTropicLat = 23.44;
    /// <summary>
    /// Campaigning reads the climate layer (Geography.cs): winter from each month's temperature, coldness from the
    /// coldest month, the food season from the province's harvest month, no forage in deserts.
    /// </summary>
    public bool GeoCampaignClimate = false;
    /// <summary>Coldness is 0 where the coldest month averages this (°C) and 1 where it averages the second.</summary>
    public double GeoColdMildC = 22.5;
    public double GeoColdHardC = -20;
    /// <summary>Winter severity of a month: 0 at this mean temperature (°C) and above, 1 at this many degrees colder.</summary>
    public double GeoWinterMildC = 13;
    public double GeoWinterSpanC = 14;
    /// <summary>Extra winter severity on high ground (in climate mode; the cold of tundra is in the climate already).</summary>
    public Dictionary<string, double> GeoTerrainWinter = new() { ["mountains"] = 0.35, ["hills"] = 0.1 };
    /// <summary>Food armies find in a desert without a river, against an average month, in every season.</summary>
    public double GeoDesertForage = 0.25;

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

    // --- Diplomacy (docs/research/diplomacy.md) ---
    /// <summary>Land of a side's allies counts at this weight against the leader's land in the occupation score.</summary>
    public double AllyLandWeight = 0.5;
    /// <summary>War score per month while the attackers hold their war aim (or the defenders while they hold none of it).</summary>
    public double AimScoreMonthly = 1.5;
    public double MaxAimScore = 25;
    /// <summary>The defenders' smaller gain while the attackers hold none of their aim: failure means status quo, not defeat.</summary>
    public double AimFailMonthly = 0.5;
    public double MaxAimFailScore = 10;
    /// <summary>Months before the defenders start gaining from the attackers holding none of their aim.</summary>
    public int AimGraceMonths = 12;
    public int MaxAimProvinces = 3;
    /// <summary>Peace cost factors: land beyond the declared war aim, and land the beneficiary has a claim on.</summary>
    public double OverreachCostFactor = 1.5;
    /// <summary>Peace cost of a province of the giver's average value (half to twice as much by its value): a province per so much war score.</summary>
    public double ProvinceWarScore = 10;
    /// <summary>Willingness lost at the start of a war, fading over the first year: nobody concedes after one battle.</summary>
    public double YoungWarResolve = 20;
    /// <summary>Willingness lost while a side's strength still matches the enemy's (scaled by the ratio, at most this).</summary>
    public double ArmyResolve = 15;
    public double ClaimedCostFactor = 0.8;
    /// <summary>Tribute: share of the payer's monthly income, and its peace cost relative to the same sum paid at once.</summary>
    public double TributeShare = 0.1;
    public double TributeCostFactor = 0.7;
    public int MaxTributeYears = 10;
    /// <summary>Peace cost of homage for a realm as valuable as the overlord's (scaled by relative size, 0.25-2x).</summary>
    public double HomageCost = 50;
    public double HumbleCost = 10;
    /// <summary>Share of a subject's income paid to its overlord each month.</summary>
    public double HomageShare = 0.1;
    /// <summary>Extra concession an enemy leader makes to be rid of one enemy (separate peace).</summary>
    public double SeparatePeaceEase = 15;
    public double PeaceAcceptSlack = 5;
    public int TruceYearsWhitePeace = 3;
    /// <summary>Years a lost province stays claimed by the loser.</summary>
    public int LostClaimYears = 50;
    /// <summary>Years over which conquests make a neighbour look threatening.</summary>
    public int ThreatYears = 30;
    public double TrustBase = 60;
    public double TrustRecoveryYearly = 2;
    public double TruceBreakTrust = 30;
    public double RefuseDefensiveCallTrust = 12;
    public double RefuseOffensiveCallTrust = 5;
    public double AnswerCallTrust = 3;
    public double BreakAllianceTrust = 5;
    public double RenounceHomageTrust = 15;
    public double UnjustWarStanding = 10;
    public double TruceBreakStanding = 15;
    public double WinStanding = 10;
    public double HumbleStanding = 15;
    /// <summary>Share of standing that fades each year.</summary>
    public double StandingDecayYearly = 0.1;
    /// <summary>Days the player has to answer a call to arms; silence counts as a refusal.</summary>
    public int CallAnswerDays = 30;
    /// <summary>Call to arms: base obligation by kind, and how scores turn into a chance (logistic scale).</summary>
    public double CallDefensiveBase = 10;
    public double CallOffensiveBase = 0;
    public double CallGuaranteeBase = 15;
    public double CallServiceBase = 30;
    public double CallProtectionBase = 25;
    public double CallScale = 12;
    public double AllianceAcceptThreshold = 10;

    // --- AI ---
    public double AiWarChance = 0.014;
    public double AiWarRatio = 1.5;
    public int AiWarCooldownMonths = 36;
    public int AiPeaceCooldownDays = 120;
    public double AiMilitaryShare = 0.3;
    public double AiMilitaryShareWar = 0.55;
    public int AiGraceMonths = 6;
    public int AiMaxAlliances = 3;
    /// <summary>How much an AI ruler values a just war over an unjust one (multiplies the target's worth).</summary>
    public double AiUnjustWarFactor = 0.35;
    public double AiUnjustWarAggressiveness = 1.2;
    public double AiJustWarRatioFactor = 0.4;
    /// <summary>Monthly chance that an AI leader opens peace talks while the war is undecided.</summary>
    public double AiPeaceTalkChance = 0.05;
    /// <summary>War score from which the war counts as decided: the AI treats at once.</summary>
    public double AiDecisiveWarScore = 50;
    /// <summary>Chance that an AI ruler aims to swallow a small, weak neighbour whole.</summary>
    public double AiAnnexChance = 0.5;
    /// <summary>Price of taking every province of a realm wholly occupied, as a share of the usual price.</summary>
    public double WhollyOccupiedCostFactor = 0.5;
    /// <summary>Largest realm (in provinces) an AI conqueror swallows whole once it holds all of it.</summary>
    public int AiAnnexMaxProvinces = 8;
    /// <summary>Share of a realm's land (by value), with its capital, held by the enemy for it to count as overrun.</summary>
    public double OverrunShare = 0.5;
    /// <summary>A war younger than this many months that has won nothing may end with the campaigning season.</summary>
    public double SeasonEndMonths = 14;
    /// <summary>By month (January first, turned round south of the equator): how far the campaigning season is over.</summary>
    public double[] SeasonEndByMonth = { 0.3, 0.1, 0, 0, 0, 0, 0, 0.2, 0.5, 0.9, 1.0, 0.8 };
    /// <summary>By month: how far the season invites a new war (declarations cluster April–September).</summary>
    public double[] WarSeasonByMonth = { 0.2, 0.3, 0.6, 1.0, 1.0, 1.0, 1.0, 1.0, 0.9, 0.5, 0.3, 0.2 };
    /// <summary>War score (either way) below which nothing counts as won.</summary>
    public double SeasonEndWarScore = 10;
    /// <summary>Willingness to settle at the height of winter in such a war.</summary>
    public double SeasonEndWillingness = 20;
    /// <summary>Added chance of talks at the height of winter in such a war.</summary>
    public double AiSeasonEndTalkChance = 0.3;

    // Standing disputes: truces inside wars (docs/design/diplomacy.md §1).
    /// <summary>First truce inside a war, in years (R3: 0.75–5, Tours 1444 two years).</summary>
    public int DisputeTruceYears = 2;
    /// <summary>Years a renewal adds (Leulinghem 1389: 3, then 5, then 19).</summary>
    public int DisputeRenewYears = 3;
    /// <summary>Share of the battle and aim score a suspended war keeps.</summary>
    public double DisputeScoreKept = 0.5;
    /// <summary>A dispute nobody presses lapses this many years after its last fighting.</summary>
    public int DisputeLapseYears = 25;
    /// <summary>Willingness to agree to a truce beyond a peace: nothing is conceded.</summary>
    public double TruceEase = 10;
    /// <summary>Opinion between parties to an unsettled dispute.</summary>
    public double DisputeOpinion = -15;
    /// <summary>Monthly chance that an AI leader with the odds breaks a truce inside a war (×3 under a new ruler, ×2 with twice the odds).</summary>
    public double AiTruceBreachChance = 0.004;
    /// <summary>Monthly chance that an AI leader with the odds resumes a war whose truce has run out.</summary>
    public double AiResumeChance = 0.15;
    /// <summary>Monthly chance that a junior member leaves a suspended war by a separate peace.</summary>
    public double AiJuniorDisputeLeaveChance = 0.05;
    /// <summary>
    /// Chance that an AI leader ends a stalemate in a war with a standing cause by a truce rather than a peace, once
    /// it has been fought this many months (one-season wars end in a peace: R3, 60% of conflicts were status quo).
    /// </summary>
    public double AiDisputeTruceChance = 0.7;
    /// <summary>A ruler whose desire for war in the dispute is below this makes peace rather than keep it open.</summary>
    public double AiDisputeKeepDesire = 0.25;
    public int AiDisputeMinMonths = 9;
    /// <summary>
    /// After a truce has run out, every half-year a leader that will not fight on offers to renew it with this chance
    /// (fading as the quarrel rests; R3: renewed with probability 0.7 when neither expects to gain), or else gives
    /// the quarrel up by a peace with this chance.
    /// </summary>
    public double AiRenewChance = 0.7;
    public double AiSettleChance = 0.2;
    /// <summary>Call score lost per step of a chain of calls (an ally's ally).</summary>
    public double CallDepthPenalty = 40;
    public int MaxCallDepth = 2;
    /// <summary>A beaten realm under this share of the winner's value is asked for homage.</summary>
    public double HomageValueRatio = 0.35;
    /// <summary>Homage turns into absorption after this many years, for a subject under this share of its overlord's value.</summary>
    public int HomageAbsorbYears = 12;
    public double HomageAbsorbRatio = 0.3;
    /// <summary>Yearly chance that an AI overlord absorbs such a subject (×3 in a minority or the first year of a reign).</summary>
    public double AiHomageAbsorbChance = 0.1;
    /// <summary>Days an AI proposal waits for the player's answer.</summary>
    public int ProposalExpiryDays = 60;

    // --- Markets and trade (Markets.cs; docs/design/markets.md; numbers in docs/research/trade.md) ---
    /// <summary>Prices from supply, demand and stocks in markets, and trade between them. Off: fixed prices, as before.</summary>
    public bool MarketsEnabled = true;
    /// <summary>Towns (largest by burghers first) at least this many days of carriage apart make markets.</summary>
    public double MarketMinDays = 14;
    /// <summary>Pop class whose numbers make a town (the largest towns become market towns first).</summary>
    public string MarketTownClass = "burghers";
    /// <summary>A good harbour (geography quality at least market_harbour_min) further than market_harbour_days from any town makes a market of its own.</summary>
    public double MarketHarbourDays = 8;
    public double MarketHarbourMin = 0.65;
    /// <summary>A town keeps its market against a rival unless the rival has this many times its burghers.</summary>
    public double MarketIncumbency = 1.25;
    /// <summary>Years between re-formings of the markets (towns rise and fall over decades; re-forming costs a network rebuild).</summary>
    public int MarketReformYears = 5;
    /// <summary>Carriage by navigable river per day, and by sea per 100 km plus loading and unloading, as shares of the price.</summary>
    public double RiverCostPerDay = 0.0125;
    [System.Text.Json.Serialization.JsonPropertyName("sea_cost_per_100km")] public double SeaCostPer100Km = 0.016;
    public double PortCost = 0.05;
    /// <summary>Sea zones a voyage between two ports crosses at most (longer trade goes from port to port).</summary>
    public int SeaLinkZones = 4;
    /// <summary>Harbour quality (geography) a coast needs to be a port; without geography every coast is.</summary>
    public double PortMinHarbour = 0.3;
    /// <summary>Sea loads a month per thousand people living on the coast of a port market (boats and coasting trade).</summary>
    public double PortLoadsPerPop = 0.4;
    /// <summary>Distance a merchant ship covers in a day (for showing how long a voyage takes).</summary>
    public double ShipKmPerDay = 60;
    /// <summary>Remote land sells for less: the carriage to its market town is taken off its price, at most this share.</summary>
    public double AccessMax = 0.9;
    public double MarketPriceMin = 0.3;
    public double MarketPriceMax = 5;
    /// <summary>Passes over every link each month (alternating direction).</summary>
    public int MarketFlowPasses = 2;
    /// <summary>Months of trade played out before a new game starts, so 1337 opens with its trade already running.</summary>
    public int MarketWarmupMonths = 48;
    /// <summary>Share of the price gap that is merchants' margin (the rest goes to the buyers as lower prices).</summary>
    public double MarketMarginShare = 0.75;
    /// <summary>Toll each market takes on goods leaving it (local tolls: under 1% of value).</summary>
    public double TollDefault = 0.01;
    public double TollMax = 0.5;
    public double DutyMax = 1.0;
    /// <summary>Share of duties lost to smuggling outside a staple (import duties always).</summary>
    public double CustomsSmuggling = 0.2;
    // AI: duties by expected revenue against the loss to the crown's own producers and towns.
    public double AiDutyStep = 0.05;
    public double AiDutyMax = 0.5;
    /// <summary>Gold of revenue the AI gives up to spare its subjects one gold of loss (towns' and growers' anger).</summary>
    public double AiDutyAngerWeight = 1.0;
    public int AiDutyReviewMonths = 12;
    /// <summary>Exports (gold a month) below which a crown does not bother with a duty.</summary>
    public double AiDutyMinBase = 1;
    /// <summary>Coercive embargo: the target gets more than this share of a good from us ...</summary>
    public double AiEmbargoDependence = 0.5;
    /// <summary>... and takes less than this share of our exports.</summary>
    public double AiEmbargoMaxShare = 0.2;
    public int AiEmbargoMaxYears = 6;
    /// <summary>A staple for a good whose customs exceed this share of crown revenue.</summary>
    public double AiStapleRevenueShare = 0.1;
}
