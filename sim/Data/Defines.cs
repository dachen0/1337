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
    /// <summary>Peace cost added for every province ceded, however small: rulers gave up land only when beaten.</summary>
    public double ProvinceBaseCost = 15;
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
    public double AiWarChance = 0.006;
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
    public int AiAnnexMaxProvinces = 6;
}
