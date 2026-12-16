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

    // --- AI ---
    public double AiWarChance = 0.02;
    public double AiWarRatio = 1.5;
    public int AiWarCooldownMonths = 36;
    public int AiPeaceCooldownDays = 120;
    public double AiMilitaryShare = 0.3;
    public double AiMilitaryShareWar = 0.55;
    public int AiGraceMonths = 6;
}
