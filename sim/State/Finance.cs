namespace Sim.State;

/// <summary>Who lent the money. Stored in saves: never renumber.</summary>
public enum LenderKind : byte
{
    /// <summary>The realm's own towns and merchants, lending against assigned revenues.</summary>
    Towns = 0,
    /// <summary>A banking house in one of the world's great commercial towns (<see cref="Loan.Home"/>).</summary>
    Bankers = 1,
    /// <summary>Pawnbrokers and loans forced from subjects when nobody lends willingly: dear and resented.</summary>
    Forced = 2,
}

/// <summary>
/// What a crown owes one lender. A crown has at most one account per lender: borrowing more adds to it at the
/// principal-weighted average rate.
/// </summary>
public sealed class Loan
{
    public int Id;
    public LenderKind Lender;
    /// <summary>Province of the bank for <see cref="LenderKind.Bankers"/>, otherwise -1 (the realm's own subjects).</summary>
    public int Home = -1;
    public double Principal;
    /// <summary>Interest per year (0.12 = 12%), paid monthly.</summary>
    public double Rate;
    public int Taken;
    /// <summary>Day the principal falls due: then it is repaid, rolled over, or left in arrears.</summary>
    public int Due;
    /// <summary>Times the loan fell due and could be neither repaid nor rolled over.</summary>
    public int Arrears;
}

/// <summary>A crown's money matters beyond the treasury: debts, credit history and the coinage.</summary>
public sealed class CrownFinance
{
    /// <summary>Accounts with lenders, in the order they were opened.</summary>
    public List<Loan> Loans = new();
    /// <summary>
    /// The crown's establishment: a slow average of its revenue (gold a month) to which the household, the court and
    /// the annuities have grown. It rises within a few years of richer revenue and falls only over decades.
    /// </summary>
    public double Establishment;
    /// <summary>What the realm's towns can lend, in gold (recomputed monthly from their trade).</summary>
    public double TownCapacity;
    /// <summary>What the crown can squeeze from its subjects in forced loans, in gold (recomputed monthly).</summary>
    public double ForcedCapacity;
    /// <summary>Memory of past defaults: +1 per repudiation, less for arrears, halving every few years.</summary>
    public double DefaultMemory;
    public int Defaults;
    public int LastDefaultDay = -1;
    /// <summary>Ruler (character id) who last repudiated the crown's debts, or -1.</summary>
    public int Defaulter = -1;
    /// <summary>Principal repaid on time (gold), decaying slowly: the crown's record as a borrower.</summary>
    public double Repaid;
    /// <summary>Silver in the coin relative to sound money (1 = sound).</summary>
    public double Coin = 1;
    /// <summary>Price level (1 = before any debasement). Follows 1 / coin within months.</summary>
    public double Prices = 1;
    /// <summary>Level of customary money rents and dues. Follows prices only over decades.</summary>
    public double Rents = 1;
    public int Debasements;
    public int Restorations;
    public int LastCoinChange = -1;
    /// <summary>Interest paid since the game began (statistics).</summary>
    public double InterestPaid;
    /// <summary>Memory of the last retrenchment (1 just after, fading): resumed grants and a dismissed household rankle.</summary>
    public double Retrenchment;
    /// <summary>Largesse given, in years of the establishment, fading: gratitude of those who received it.</summary>
    public double Largesse;
    public int Retrenchments;

    // --- When no one will lend (Finance.cs, FinanceArrears.cs) ---
    /// <summary>
    /// The crown's revenue as its lenders judge it: a slow average of its monthly income (gold a month). The credit
    /// limit and the ceiling of debt are reckoned on it, so a bad month does not close the crown's credit.
    /// </summary>
    public double Revenue;
    /// <summary>Wages, fees and pensions of the household, the court and the garrisons left unpaid (gold).</summary>
    public double HouseholdArrears;
    /// <summary>Pay owed to the men under arms (gold). Men who leave forfeit their share.</summary>
    public double PayArrears;
    /// <summary>Men under arms when <see cref="PayArrears"/> was last reckoned (the month's pass).</summary>
    public double PayMen;
    /// <summary>Months of the army's pay owed, as of the last monthly pass: what desertion and morale answer to.</summary>
    public double MonthsUnpaid;
    /// <summary>Times the crown could not meet the interest on its debts and suspended payment (counted in <see cref="Defaults"/> too).</summary>
    public int Suspensions;
    /// <summary>Arrears written off (gold, statistics).</summary>
    public double ArrearsWrittenOff;
}

/// <summary>A bank: a great commercial town whose merchants lend to crowns anywhere.</summary>
public sealed class Bank
{
    public int Province;
    /// <summary>Among the great banking towns this year and lending; otherwise it only collects what it is owed.</summary>
    public bool Lending = true;
    /// <summary>Lending capital in gold (recomputed monthly from the town's trade, less its losses).</summary>
    public double Capacity;
}

/// <summary>Losses of a province's lenders after a default, as a share of their lending capital (0..1, decaying).</summary>
public sealed class CreditorRuin
{
    public int Province;
    public double Severity;
    /// <summary>Country whose default caused most of it (for tooltips).</summary>
    public int Debtor;
}

/// <summary>World-wide finance state: banks, ruined creditors and counters.</summary>
public sealed class FinanceWorld
{
    public int NextLoanId = 1;
    /// <summary>Banking houses, richest first. Chosen again every year.</summary>
    public List<Bank> Banks = new();
    /// <summary>Provinces whose lenders were ruined by defaults, sorted by province.</summary>
    public List<CreditorRuin> Ruin = new();
    public int Defaults, Debasements, Restorations, ForcedLoans, Arrears, Retrenchments;
    public double InterestPaid, Repudiated, Seigniorage, Largesse;
    /// <summary>Suspensions of payment (defaults forced by debts that could not be serviced), and arrears written off.</summary>
    public int Suspensions, WriteOffs;
}
