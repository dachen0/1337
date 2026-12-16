namespace Sim.Data;

/// <summary>
/// One kind of lender to a crown. Rates are per year (0.10 = 10%); capacities are in gold.
/// </summary>
public sealed class LenderDef
{
    public string Name = "";
    /// <summary>Interest a sound crown pays this lender, per year, before its credit standing.</summary>
    public double BaseRate = 0.1;
    /// <summary>
    /// Lending capital as a multiple of a year's output of the lending class: the realm's for towns, the bank's home
    /// province's for bankers, the whole realm's output (all classes) for forced loans.
    /// </summary>
    public double Depth = 0.2;
    /// <summary>Months until a loan falls due (it is then repaid, rolled over or left in arrears).</summary>
    public int TermMonths = 12;
    /// <summary>The lender refuses while the crown's memory of defaults is above this.</summary>
    public double ClosedAbove = 0.5;
    /// <summary>Extra rate per unit of debasement (1 - coin): lenders repaid in bad money ask more.</summary>
    public double CoinPremium = 0;
    /// <summary>Extra rate at full use of the lender's capital (times the used share squared).</summary>
    public double UsePremium = 0.08;
    /// <summary>Whether the crown's record (defaults, ruler, repayments) moves this lender's rate. Forced loans ignore it.</summary>
    public bool Standing = true;
}

/// <summary>Crown finance (sim/Systems/Finance.cs). Values and sources: data/common/defines/01_finance.json.</summary>
public sealed partial class Defines
{
    // --- Ordinary charges: shares of the crown's establishment (a slow average of its revenue) ---
    public double CourtShare = 0.3;
    public double PatronageShare = 0.12;
    /// <summary>Officials, collectors' fees and justice: a share of this month's revenue.</summary>
    public double AdministrationShare = 0.08;
    public double GarrisonPerFortLevel = 0.3;
    /// <summary>Most of the establishment the crown spends on garrisons in peace (the rest of its castles hold by castle-guard).</summary>
    public double GarrisonMaxShare = 0.25;
    public double GarrisonWarFactor = 2;
    /// <summary>Months for the establishment to close most of the gap when revenue rises, and when it falls.</summary>
    public double EstablishmentRiseMonths = 24;
    public double EstablishmentFallMonths = 120;
    /// <summary>The establishment never exceeds this multiple of current revenue (beyond it, wages and annuities go unpaid).</summary>
    public double EstablishmentCap = 1.5;
    /// <summary>Change in the court's cost per point of the ruler's governance above the average.</summary>
    public double CourtPerGovernance = -0.03;
    /// <summary>Ruler traits that change the court's cost, and patronage (fees, annuities, gifts).</summary>
    public Dictionary<string, double> CourtTraits = new();
    public Dictionary<string, double> PatronageTraits = new();

    // --- Lenders and credit ---
    public LenderDef LenderTowns = new() { Name = "Towns", BaseRate = 0.1 };
    public LenderDef LenderBankers = new() { Name = "Bankers", BaseRate = 0.12, Depth = 6 };
    public LenderDef LenderForced = new() { Name = "Forced loans", BaseRate = 0.25, Depth = 0.05, ClosedAbove = 1e9, UsePremium = 0, Standing = false };
    /// <summary>Pop class whose wealth lends to crowns (towns and banks).</summary>
    public string LenderClass = "burghers";
    /// <summary>Banking houses in the world: the provinces with the largest output of the lender class.</summary>
    public int BankCount = 8;
    /// <summary>Lenders stop lending once the crown owes them all this many years of its revenue.</summary>
    public double MaxDebtYears = 3;
    /// <summary>Extra rate per year of revenue owed.</summary>
    public double DebtPremium = 0.04;
    public double WarPremium = 0.02;
    /// <summary>Extra rate per unit of default memory (1 just after a default).</summary>
    public double DefaultPremium = 0.1;
    public double DefaultMemoryHalfLifeYears = 8;
    /// <summary>Extra rate while the ruler who repudiated the debts still reigns.</summary>
    public double DefaulterRulerPremium = 0.04;
    public double MinorityPremium = 0.02;
    /// <summary>Change in rate per point of the ruler's governance above the average.</summary>
    public double GovernancePremium = -0.004;
    /// <summary>Discount for a record of repaid loans: per year of revenue repaid, up to the maximum.</summary>
    public double HistoryDiscount = 0.01;
    public double MaxHistoryDiscount = 0.02;
    public double HistoryHalfLifeYears = 20;
    /// <summary>Surcharge on money raised in haste when the treasury runs dry.</summary>
    public double EmergencySurcharge = 0.06;
    /// <summary>Extra rate and default memory when a loan falls due and can be neither repaid nor rolled over.</summary>
    public double ArrearsPenalty = 0.05;
    public double ArrearsMemory = 0.15;
    public int ArrearsMonths = 6;
    public double MinRate = 0.04;
    public double MaxRate = 0.6;
    public double MinLoan = 1;

    // --- Default: creditors' ruin ---
    /// <summary>At full ruin (the lender lost all its lending capital): change in output and in the lending class's satisfaction.</summary>
    public double RuinProduction = -0.2;
    public double RuinSatisfaction = -0.3;
    public double RuinHalfLifeYears = 4;
    /// <summary>
    /// Pop classes forced loans are taken from: a year of what they produce, times the forced lender's depth, is all
    /// they can be made to lend. Their satisfaction at full use of it (scaled by the share used).
    /// </summary>
    public List<string> ForcedClasses = new();
    public Dictionary<string, double> ForcedLoanSatisfaction = new();

    // --- Credit limit, arrears and unpaid troops ---
    /// <summary>Months over which lenders average the crown's revenue (for the credit limit and the ceiling of debt).</summary>
    public double CreditRevenueMonths = 12;
    /// <summary>Share of the credit limit lost per unit of default memory (1 just after a default).</summary>
    public double CreditLimitMemoryCut = 0.5;
    /// <summary>Years of revenue added to the limit per year of revenue repaid on time (a decaying record), up to the maximum.</summary>
    public double CreditLimitRecord = 0.25;
    public double CreditLimitRecordMax = 0.5;
    /// <summary>Debts above this many years of revenue cannot be serviced: the crown suspends payment (a default).</summary>
    public double DebtCeilingYears = 6;
    /// <summary>The crown suspends payment once this share of a month's interest cannot be paid.</summary>
    public double SuspendShare = 0.5;
    /// <summary>Household, court and garrison wages are left unpaid for at most this many months of their bill.</summary>
    public double HouseholdArrearsMonths = 12;
    /// <summary>Satisfaction per class when household arrears reach their cap (fees and pensions unpaid), scaled below it.</summary>
    public Dictionary<string, double> HouseholdArrearsSatisfaction = new();
    /// <summary>Lords' loyalty when household arrears reach their cap, and when the propertied classes have lent all they can be forced to.</summary>
    public double HouseholdArrearsLoyalty = -8;
    public double ForcedLoanLoyalty = -8;
    /// <summary>Months of pay owed that men take as the normal delay: no extra desertion or loss of morale below it.</summary>
    public double UnpaidGraceMonths = 1;
    /// <summary>Desertion a month for each month of pay owed beyond the grace, growing up to the months given.</summary>
    public double UnpaidDesertion = 0.02;
    public double UnpaidMonthsMax = 12;
    /// <summary>Army morale per month of pay owed beyond the grace (up to the same months).</summary>
    public double UnpaidMorale = -0.05;
    /// <summary>Devastation a month that unpaid men abroad do where they stand, at full raiding strength and long arrears.</summary>
    public double UnpaidPlunder = 0.5;
    /// <summary>Writing off pay: share of the men owed it who leave, per month owed, up to the maximum.</summary>
    public double WriteOffMenPerMonth = 0.1;
    public double WriteOffMenMax = 0.6;
    /// <summary>Default memory per year of revenue of arrears written off (lenders hear of it).</summary>
    public double WriteOffMemory = 0.3;
    /// <summary>The AI writes off arrears in peace that its surplus would take longer than this many months to pay.</summary>
    public double AiWriteOffMonths = 12;
    /// <summary>At war the AI pays off men only when the pay is this many months behind, or forced loans pass this share of what the propertied classes can lend.</summary>
    public double AiWarArrearsMonths = 2;
    /// <summary>Years after which a war counts as long (the AI then tolerates forced loans and arrears).</summary>
    public double AiLongWarYears = 2;
    public double AiWarForcedShare = 0.25;

    // --- Retrenchment and largesse ---
    /// <summary>A retrenchment cuts the establishment to this share of current revenue (if it was higher).</summary>
    public double RetrenchTo = 0.85;
    /// <summary>Retrenchment cannot be repeated while its memory (1 just after, fading) is above this.</summary>
    public double RetrenchBlockedAbove = 0.5;
    public double RetrenchHalfLifeYears = 3;
    /// <summary>Satisfaction per class while the memory of a retrenchment is 1 (resumed grants, dismissed household).</summary>
    public Dictionary<string, double> RetrenchSatisfaction = new();
    /// <summary>Satisfaction per class per year of establishment given away in largesse (up to largesse_max), fading.</summary>
    public Dictionary<string, double> LargesseSatisfaction = new();
    public double LargesseMax = 1;
    public double LargesseHalfLifeYears = 2;

    // --- Coinage ---
    public double DebaseStep = 0.2;
    public double CoinFloor = 0.25;
    /// <summary>Coin in circulation, in months of the realm's output.</summary>
    public double MoneyMonths = 3;
    /// <summary>Share of the silver taken out of the coin that reaches the crown as mint profit.</summary>
    public double SeigniorageCapture = 0.4;
    /// <summary>Cost of restoring sound money, as a share of the silver to be put back.</summary>
    public double RestoreCost = 0.6;
    /// <summary>Months for prices to close most of the gap to the coin, and years for customary rents to follow prices.</summary>
    public double PriceAdjustMonths = 9;
    public double RentAdjustYears = 20;
    /// <summary>Satisfaction per class per unit of real rent lost (1 - rents / prices): negative for landlords, positive for debtors.</summary>
    public Dictionary<string, double> RentErosionSatisfaction = new();
    /// <summary>Satisfaction per class per unit of debasement (1 - coin).</summary>
    public Dictionary<string, double> BadCoinSatisfaction = new();
    /// <summary>Crown tax efficiency per unit of real rent lost: fixed dues and assessments lose value too.</summary>
    public double RentErosionTax = -0.5;
    public double BadCoinProduction = -0.1;

    // --- AI budget ---
    /// <summary>War chest the AI aims for, in years of revenue (it spends above it and draws it down in war).</summary>
    public double AiWarChestYears = 0.75;
    /// <summary>Highest rate the AI borrows at for war.</summary>
    public double AiMaxBorrowRate = 0.25;
    /// <summary>The AI borrows only up to this many years of revenue in all.</summary>
    public double AiMaxDebtYears = 1.25;
    /// <summary>Share of the peacetime surplus (revenue less every other charge) the AI spends on its army; the rest is saved.</summary>
    public double AiPeaceArmyShare = 0.6;
    /// <summary>Share of its peacetime army budget the AI keeps while it owes money (the rest repays the debt).</summary>
    public double AiPeaceArmyInDebt = 0.35;
    /// <summary>Months of war the AI plans to finance from its chest and credit.</summary>
    public double AiWarMonths = 24;
    /// <summary>The AI repudiates only debts of at least this many years of revenue.</summary>
    /// <summary>Years after a repudiation before the AI considers another.</summary>
    public double AiDefaultCooldownYears = 5;
    public double AiDefaultMinDebtYears = 0.5;
    /// <summary>The AI spends treasure above this multiple of its war chest on largesse.</summary>
    public double AiLargesseAbove = 2;
    /// <summary>The AI considers repudiating once interest takes this share of revenue, or once debt exceeds this many years of revenue.</summary>
    public double AiDefaultInterestShare = 0.45;
    public double AiDefaultDebtYears = 4;
    public double AiDefaultChance = 0.25;
    /// <summary>Monthly chance that a hard-pressed AI debases (at war, in deficit, credit dear or closed), down to the floor.</summary>
    public double AiDebaseChance = 0.15;
    public double AiDebaseFloor = 0.45;
    public double AiRestoreChance = 0.05;
}
