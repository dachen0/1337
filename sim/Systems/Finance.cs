using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Crown finance commands. One case in <see cref="Simulation.Execute"/> routes them all here.</summary>
public abstract record FinanceCommand(int Country) : Command(Country);
/// <summary>Borrows <paramref name="Amount"/> gold from a lender (<paramref name="Home"/>: the bank's province, or -1).</summary>
public sealed record BorrowCmd(int Country, LenderKind Lender, int Home, double Amount) : FinanceCommand(Country);
/// <summary>Repays part or all of a loan before it falls due.</summary>
public sealed record RepayLoanCmd(int Country, int LoanId, double Amount) : FinanceCommand(Country);
/// <summary>Repudiates every debt of the crown.</summary>
public sealed record RepudiateDebtsCmd(int Country) : FinanceCommand(Country);
/// <summary>Debases the coinage one step (mint profit now), or restores sound money (at a cost).</summary>
public sealed record ChangeCoinageCmd(int Country, bool Debase) : FinanceCommand(Country);
/// <summary>Household ordinances and resumption of grants: cuts the establishment to current means, at a cost in goodwill.</summary>
public sealed record RetrenchCmd(int Country) : FinanceCommand(Country);
/// <summary>Gifts, feasts and pious endowments: gold for the goodwill of nobles and clergy.</summary>
public sealed record GrantLargesseCmd(int Country, double Amount) : FinanceCommand(Country);
// WriteOffArrearsCmd: FinanceArrears.cs

/// <summary>
/// One lender as credit sees it: its kind and home (a bank's province, or -1), what it can lend in all (Capital), what
/// all crowns owe it (LentOut) and what this crown owes it (Owed).
/// </summary>
public readonly record struct LenderSource(LenderKind Kind, int Home, string Name, double Capital, double LentOut, double Owed);

/// <summary>What one lender would lend the crown now, at what rate and why.</summary>
public sealed record CreditOffer(LenderKind Lender, int Home, string Name, double Available, double Rate, int TermMonths,
    string? Refusal, Breakdown RateBreakdown);

/// <summary>
/// Crown finance (docs/research/crown_finance.md): the ordinary charges of a medieval crown (household and court,
/// fees and annuities, administration, garrisons), credit from towns, banks and forced loans at rates set by the crown's
/// creditworthiness, repayment and arrears, repudiation and the ruin of creditors, and debasement of the coinage.
/// Everything here runs on rates and state; nothing is scripted.
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ lookups

    int lenderClass = -2;
    double[]? rentErosionByClass, badCoinByClass;

    double[]? retrenchByClass, largesseByClass, forcedByClass, householdArrearsByClass;
    bool[]? propertiedClass;

    /// <summary>Whether a pop class is among those forced loans are taken from (forced_classes).</summary>
    bool PropertiedClass(int cls)
    {
        if (propertiedClass == null)
        {
            propertiedClass = new bool[Data.PopClasses.Count];
            foreach (var id in D.ForcedClasses) { int i = Data.PopClasses.IndexOf(id); if (i >= 0) propertiedClass[i] = true; }
        }
        return cls >= 0 && cls < propertiedClass.Length && propertiedClass[cls];
    }

    int LenderClass => lenderClass != -2 ? lenderClass : lenderClass = Data.PopClasses.IndexOf(D.LenderClass);

    double[] ClassTable(Dictionary<string, double> byId)
    {
        var a = new double[Data.PopClasses.Count];
        foreach (var cls in Data.PopClasses.All)
            if (byId.TryGetValue(cls.Id, out var v)) a[cls.Index] = v;
        return a;
    }

    public LenderDef LenderDefOf(LenderKind k) => k switch
    {
        LenderKind.Towns => D.LenderTowns,
        LenderKind.Bankers => D.LenderBankers,
        _ => D.LenderForced,
    };

    public string LenderName(Loan l) => LenderName(l.Lender, l.Home);

    public string LenderName(LenderKind k, int home) => k switch
    {
        LenderKind.Bankers when home >= 0 => $"{D.LenderBankers.Name} of {ProvinceName(home)}",
        _ => LenderDefOf(k).Name,
    };

    /// <summary>The person who governs: the regent during a minority, otherwise the ruler.</summary>
    public Character? Governor(int c)
    {
        var country = State.Countries[c];
        return country.Minority ? Ch(country.Regent) : Ch(country.Ruler);
    }

    /// <summary>The crown's monthly revenue as its lenders judge it: a slow average of its income (this month's at first).</summary>
    public double CreditRevenue(int c)
    {
        var country = State.Countries[c];
        return country.Finance.Revenue > 0 ? country.Finance.Revenue : Math.Max(0, country.LastIncome);
    }

    double AnnualRevenue(int c) => 12 * Math.Max(1, CreditRevenue(c));

    /// <summary>
    /// What willing lenders (the towns and the banks together) will lend the crown in all: years of its revenue, less
    /// for a record of defaults and arrears, more for loans repaid on time. Forced loans have their own limit, what the
    /// propertied classes hold (<see cref="CrownFinance.ForcedCapacity"/>).
    /// </summary>
    public double CreditLimit(int c, Breakdown? b = null)
    {
        var f = State.Countries[c].Finance;
        double rev = AnnualRevenue(c);
        double years = D.MaxDebtYears;
        b?.Base($"{Breakdown.Num(D.MaxDebtYears, 1)} years of revenue ({Breakdown.Num(rev / 12, 1)} a month, as lenders average it)", D.MaxDebtYears * rev);
        double cut = Math.Min(1, D.CreditLimitMemoryCut * f.DefaultMemory);
        if (cut > 0.005)
        {
            b?.Add($"Memory of defaults and arrears ({Breakdown.Num(f.DefaultMemory, 2)}, fading)", -cut * years * rev);
            years *= 1 - cut;
        }
        double record = Math.Min(D.CreditLimitRecordMax, D.CreditLimitRecord * f.Repaid / rev);
        if (record > 0.005)
        {
            b?.Add($"Record of loans repaid on time ({Breakdown.Num(f.Repaid, 0)} gold, fading)", record * rev);
            years += record;
        }
        b?.Note("England owed about 2.5 years of its revenue in 1433 and 6 in 1449, when its credit collapsed");
        return years * rev;
    }

    /// <summary>
    /// The most the crown can owe and still service its debts (debt_ceiling_years of revenue, plus what its subjects
    /// were forced to lend). The monthly pass suspends payment above it, so debts never stay beyond it.
    /// </summary>
    public double DebtCeiling(int c) => D.DebtCeilingYears * AnnualRevenue(c) + State.Countries[c].Finance.ForcedCapacity;

    public double TotalDebt(int c)
    {
        double d = 0;
        foreach (var l in State.Countries[c].Finance.Loans) d += l.Principal;
        return d;
    }

    public double DebtOf(int c, LenderKind k)
    {
        double d = 0;
        foreach (var l in State.Countries[c].Finance.Loans) if (l.Lender == k) d += l.Principal;
        return d;
    }

    /// <summary>Debt to willing lenders (towns and banks), which counts against their limit.</summary>
    public double VoluntaryDebt(int c) => DebtOf(c, LenderKind.Towns) + DebtOf(c, LenderKind.Bankers);

    public double MonthlyInterest(int c, Breakdown? b = null)
    {
        double total = 0;
        foreach (var l in State.Countries[c].Finance.Loans)
        {
            double i = l.Principal * l.Rate / 12;
            total += i;
            b?.Add($"Interest to the {LenderName(l)} ({Breakdown.Num(l.Rate * 100, 1)}% on {Breakdown.Num(l.Principal, 0)})", i);
        }
        return total;
    }

    // ------------------------------------------------------------------ ordinary charges

    /// <summary>The establishment the household and annuities have grown to (gold a month).</summary>
    public double Establishment(int c)
    {
        var country = State.Countries[c];
        return country.Finance.Establishment > 0 ? country.Finance.Establishment : Math.Max(0, country.LastIncome);
    }

    public double CourtCost(int c, Breakdown? b = null)
    {
        double est = Establishment(c);
        double factor = 1;
        b?.Base($"{Breakdown.Num(D.CourtShare * 100, 0)}% of the crown's establishment ({Breakdown.Num(est, 1)} a month)", D.CourtShare * est);
        var g = Governor(c);
        if (g != null)
        {
            double pi = Personalness(c, PersonalFunction.Revenue); // the person's weight (Institutions.cs)
            double d = AbilityPoints(g, AbilityUse.CourtCost); // the one read (Institutions.cs, PLAN §5.12)
            if (d != 0 && D.CourtPerGovernance != 0)
            {
                factor += D.CourtPerGovernance * d * pi;
                b?.Pct($"Governance of {NameOf(g)} ({Breakdown.Signed(d, 0)} from the mean)", D.CourtPerGovernance * d * pi);
            }
            factor += TraitFactor(g, D.CourtTraits, b, pi);
        }
        return D.CourtShare * est * Math.Max(0.2, factor);
    }

    public double PatronageCost(int c, Breakdown? b = null)
    {
        double est = Establishment(c);
        b?.Base($"{Breakdown.Num(D.PatronageShare * 100, 0)}% of the crown's establishment", D.PatronageShare * est);
        var g = Governor(c);
        double factor = 1 + (g != null ? TraitFactor(g, D.PatronageTraits, b, Personalness(c, PersonalFunction.Revenue)) : 0);
        return D.PatronageShare * est * Math.Max(0.2, factor);
    }

    double TraitFactor(Character g, Dictionary<string, double> table, Breakdown? b, double scale = 1)
    {
        double f = 0;
        foreach (var t in g.Traits)
        {
            if (!table.TryGetValue(t, out var v) || v == 0) continue;
            v *= scale;
            f += v;
            b?.Pct(Data.Traits.TryGet(t, out var td) ? $"{NameOf(g)} is {td.Name.ToLowerInvariant()}" : t, v);
        }
        return f;
    }

    public double AdministrationCost(int c, Breakdown? b = null)
    {
        double rev = Math.Max(0, State.Countries[c].LastIncome);
        b?.Base($"{Breakdown.Num(D.AdministrationShare * 100, 0)}% of revenue ({Breakdown.Num(rev, 1)} a month): officials, collectors, justice", D.AdministrationShare * rev);
        return D.AdministrationShare * rev;
    }

    public double GarrisonCost(int c, Breakdown? b = null)
    {
        int levels = 0, places = 0;
        foreach (int p in ProvincesOf(c))
        {
            if (State.Provinces[p].Controller != c) continue;
            // Walls and castles need garrisons; the lie of the land does not.
            int f = FortLevel(p) - (int)Math.Round(TerrainOf(p).Modifiers.GetValueOrDefault(ModKeys.FortLevel));
            if (f > 0) { levels += f; places++; }
        }
        double cost = levels * D.GarrisonPerFortLevel;
        b?.Base($"{places} fortified places, {levels} fort levels × {Breakdown.Num(D.GarrisonPerFortLevel, 2)}", cost);
        // A small crown does not pay for more garrisons than its revenue allows (a share of the establishment, and no
        // more than the household, annuities and officials leave of it): the rest hold by castle-guard.
        if (cost > 0)
        {
            double est = Establishment(c);
            double cap = Math.Min(D.GarrisonMaxShare * est, Math.Max(0, est - CourtCost(c) - PatronageCost(c) - AdministrationCost(c)));
            if (cost > cap)
            {
                b?.Add($"More than the establishment can pay ({Breakdown.Num(D.GarrisonMaxShare * 100, 0)}% of it at most): held by castle-guard and the lords' men", cap - cost);
                cost = cap;
            }
        }
        if (AtWarAny(c) && D.GarrisonWarFactor != 1)
        {
            b?.Pct("At war: garrisons reinforced", D.GarrisonWarFactor - 1);
            cost *= D.GarrisonWarFactor;
        }
        return cost;
    }

    public double OrdinaryCosts(int c) => CourtCost(c) + PatronageCost(c) + AdministrationCost(c) + GarrisonCost(c);

    /// <summary>
    /// Called from <c>CountryExpenses</c>: the crown's ordinary charges and the interest on its debts, each a line in
    /// the budget.
    /// </summary>
    double FinanceExpenses(int c, Breakdown? b)
    {
        double court = CourtCost(c), patronage = PatronageCost(c), admin = AdministrationCost(c), garrisons = GarrisonCost(c);
        b?.Add("Household and court", court);
        b?.Add("Fees, annuities and gifts", patronage);
        b?.Add("Administration", admin);
        if (garrisons > 0) b?.Add("Garrisons", garrisons);
        return court + patronage + admin + garrisons + MonthlyInterest(c, b);
    }

    // ------------------------------------------------------------------ credit

    /// <summary>Gold a month the lender class of a province earns in its own trades (towns' and banks' wealth).</summary>
    public double Commerce(int p) => LenderOutputs(p).Commerce;

    /// <summary>
    /// What a province's lenders earn a month: the lender class in its own trades (towns and banks lend from it), and
    /// the propertied classes in all their work (forced loans are taken from it).
    /// </summary>
    (double Commerce, double Propertied) LenderOutputs(int p)
    {
        int lc = LenderClass;
        var ps = State.Provinces[p];
        if (ps.Pops.Count == 0) return (0, 0);
        var j = Jobs(p);
        Span<double> sat = stackalloc double[j.ClassSize.Length];
        SatisfactionFactors(p, sat);
        double commerce = 0, propertied = 0;
        foreach (var f in j.Fills)
        {
            double v = f.Workers * j.Slots[f.Slot].Output * sat[f.Class];
            if (lc >= 0 && f.Class == lc && j.Slots[f.Slot].Class == lc) commerce += v;
            if (PropertiedClass(f.Class)) propertied += v;
        }
        return (commerce, propertied);
    }

    /// <summary>Gold a month the propertied classes of a province (forced_classes) earn: what forced loans are taken from.</summary>
    public double PropertiedOutput(int p) => LenderOutputs(p).Propertied;

    Bank? BankAt(int province)
    {
        foreach (var bk in State.Finance.Banks) if (bk.Province == province) return bk;
        return null;
    }

    /// <summary>Lent by a bank to all crowns together.</summary>
    double BankOutstanding(int province)
    {
        double d = 0;
        foreach (var c in State.Countries)
            foreach (var l in c.Finance.Loans)
                if (l.Lender == LenderKind.Bankers && l.Home == province) d += l.Principal;
        return d;
    }

    double[] banksOutstanding = Array.Empty<double>();
    int[] bankAt = Array.Empty<int>(), bankNext = Array.Empty<int>(); // banks by province, a chain in index order (scratch)

    /// <summary>
    /// <see cref="BankOutstanding"/> of every bank in <c>State.Finance.Banks</c>, by its index there, from one walk over
    /// the crowns' loans (each bank's sum takes the same loans in the same order as its own walk would). The array is
    /// reused: read it before the next call.
    /// </summary>
    double[] BanksOutstanding()
    {
        var banks = State.Finance.Banks;
        if (banksOutstanding.Length != banks.Count) banksOutstanding = new double[banks.Count];
        Array.Clear(banksOutstanding);
        // Each loan goes to the banks of its home province, found by the province instead of by trying every bank (on
        // the globe, with the ledger on, a tenth of the run). Built and cleared here, so nothing is kept between calls.
        int n = Map.Count;
        if (bankAt.Length != n) { bankAt = new int[n]; Array.Fill(bankAt, -1); }
        if (bankNext.Length < banks.Count) bankNext = new int[banks.Count];
        bool indexed = true;
        for (int bi = banks.Count - 1; bi >= 0; bi--)
        {
            int p = banks[bi].Province;
            if ((uint)p >= (uint)n) { indexed = false; continue; }
            bankNext[bi] = bankAt[p];
            bankAt[p] = bi;
        }
        foreach (var c in State.Countries)
            foreach (var l in c.Finance.Loans)
            {
                if (l.Lender != LenderKind.Bankers) continue;
                if (indexed)
                {
                    if ((uint)l.Home < (uint)n)
                        for (int bi = bankAt[l.Home]; bi >= 0; bi = bankNext[bi]) banksOutstanding[bi] += l.Principal;
                }
                else
                    for (int bi = 0; bi < banks.Count; bi++)
                        if (banks[bi].Province == l.Home) banksOutstanding[bi] += l.Principal;
            }
        foreach (var b in banks) if ((uint)b.Province < (uint)n) bankAt[b.Province] = -1;
        return banksOutstanding;
    }

    /// <summary>
    /// Interest a lender asks of the crown, per year, with every reason as a line in percentage points.
    /// <paramref name="used"/> is the share of the lender's capital already lent (0..1).
    /// </summary>
    public double LoanRate(int c, LenderKind kind, double used, Breakdown? b = null)
    {
        var def = LenderDefOf(kind);
        var country = State.Countries[c];
        var f = country.Finance;
        double r = def.BaseRate;
        b?.Base($"{def.Name}: base rate for a sound crown", def.BaseRate * 100);
        void Add(string label, double v) { if (v == 0) return; r += v; b?.Add(label, v * 100); } // labels are built only for a breakdown

        if (AtWarAny(c)) Add("At war", D.WarPremium);
        if (!def.Standing)
        {
            b?.Note("Subjects are compelled: the crown's debts and record as a borrower do not matter");
            return Math.Clamp(r, D.MinRate, D.MaxRate);
        }
        double years = TotalDebt(c) / AnnualRevenue(c);
        if (years > 0.01)
            Add(b == null ? "" : $"Debts of {Breakdown.Num(years, 1)} years of revenue" + (years > D.MaxDebtYears ? $" (counted up to {Breakdown.Num(D.MaxDebtYears, 1)})" : ""),
                D.DebtPremium * Math.Min(years, D.MaxDebtYears));
        if (f.DefaultMemory > 0.01)
            Add(b == null ? "" : $"Repudiated or fell into arrears (memory {Breakdown.Num(f.DefaultMemory, 2)}, fading)", D.DefaultPremium * f.DefaultMemory);
        if (f.Defaulter >= 0 && f.Defaulter == country.Ruler) Add("The ruler who repudiated still reigns", D.DefaulterRulerPremium);
        // The governor's person counts as far as it weighs in the crown's finances (Institutions.cs).
        double pi = Personalness(c, PersonalFunction.Revenue);
        if (country.Minority) Add("A minor on the throne", D.MinorityPremium * pi);
        var g = Governor(c);
        if (g != null)
        {
            double gov = AbilityPoints(g, AbilityUse.Credit); // the one read (Institutions.cs, PLAN §5.12)
            Add(b == null ? "" : $"Governance of {NameOf(g)} ({Breakdown.Signed(gov, 0)} from the mean)", D.GovernancePremium * gov * pi);
        }
        if (f.Repaid > 0)
            Add(b == null ? "" : $"Record of repaid loans ({Breakdown.Num(f.Repaid, 0)} gold)", -Math.Min(D.MaxHistoryDiscount, D.HistoryDiscount * f.Repaid / AnnualRevenue(c)));
        if (f.Coin < 1 && def.CoinPremium > 0) Add(b == null ? "" : $"Debased coin ({Breakdown.Num(f.Coin * 100, 0)}% silver): repaid in bad money", def.CoinPremium * (1 - f.Coin));
        if (used > 0.01 && def.UsePremium > 0) Add(b == null ? "" : $"Lender's capital {Breakdown.Num(used * 100, 0)}% lent out", def.UsePremium * used * used);
        Add("Book-keeping and credit (public debt, banks)", TechniqueLoanRate(c, r)); // know-how (Technique.cs)
        r += AssemblyRateTerm(c, kind, b); // the estates' guarantee, a refusal, a levy without consent (Assemblies.cs)
        double clamped = Math.Clamp(r, D.MinRate, D.MaxRate);
        if (clamped != r) b?.Note($"Limited to {Breakdown.Num(D.MinRate * 100, 0)}–{Breakdown.Num(D.MaxRate * 100, 0)}%");
        return clamped;
    }

    /// <summary>Years until lenders who refuse above <paramref name="closedAbove"/> lend again (0 if they lend now).</summary>
    public double YearsUntilCredit(int c, double closedAbove)
    {
        double m = State.Countries[c].Finance.DefaultMemory;
        if (m <= closedAbove || closedAbove <= 0) return 0;
        return D.DefaultMemoryHalfLifeYears * Math.Log2(m / closedAbove);
    }

    /// <summary>
    /// The lenders a crown could turn to now, whoever stands behind each: the realm's towns together, each banking
    /// house, the propertied classes under compulsion. A new kind of lender (a town selling annuities on its own
    /// account) adds its sources here, a <see cref="LenderKind"/> and a <see cref="Sim.Data.LenderDef"/>; offers, rates,
    /// limits and repayment then treat it like the others.
    /// </summary>
    public List<LenderSource> LendersOf(int c) => LendersOf(c, true);

    /// <summary><see cref="LendersOf(int)"/>; without <paramref name="names"/> the banks' names are left empty (for sums).</summary>
    List<LenderSource> LendersOf(int c, bool names)
    {
        var f = State.Countries[c].Finance;
        var list = new List<LenderSource>(State.Finance.Banks.Count + 2)
        {
            new(LenderKind.Towns, -1, $"{D.LenderTowns.Name} of {State.Countries[c].Name}", f.TownCapacity,
                DebtOf(c, LenderKind.Towns), DebtOf(c, LenderKind.Towns)),
        };
        var banks = State.Finance.Banks;
        var lentOut = BanksOutstanding(); // what each bank has lent to all crowns: one walk over the loans for all banks
        for (int bi = 0; bi < banks.Count; bi++)
        {
            var bank = banks[bi];
            if (!bank.Lending) continue;
            double owedHere = 0;
            foreach (var l in f.Loans) if (l.Lender == LenderKind.Bankers && l.Home == bank.Province) owedHere += l.Principal;
            int owner = State.Provinces[bank.Province].Owner;
            string name = !names ? "" : LenderName(LenderKind.Bankers, bank.Province) + (owner >= 0 && owner != c ? $" ({CountryName(owner)})" : "");
            list.Add(new(LenderKind.Bankers, bank.Province, name, bank.Capacity, lentOut[bi], owedHere));
        }
        list.Add(new(LenderKind.Forced, -1, D.LenderForced.Name, f.ForcedCapacity, DebtOf(c, LenderKind.Forced), DebtOf(c, LenderKind.Forced)));
        return list;
    }

    /// <summary>What each lender would lend the crown now (<see cref="LendersOf"/>), at what rate and why.</summary>
    public List<CreditOffer> CreditOffers(int c, bool breakdowns = false) => CreditOffers(c, breakdowns, true);

    /// <summary>A refusal without its sentence (<see cref="CreditOffers(int, bool, bool)"/> with texts off).</summary>
    const string RefusedNoText = "refused";
    static readonly Breakdown NoBreakdown = new();

    /// <summary>
    /// <see cref="CreditOffers(int, bool)"/>; with <paramref name="texts"/> off (for sums: <see cref="CreditAvailable"/>)
    /// the same lenders, amounts and rates in the same order, but no names, refusals marked by <see cref="RefusedNoText"/>
    /// and one shared empty breakdown (performance review, globe: the offers were built in full to be summed).
    /// </summary>
    List<CreditOffer> CreditOffers(int c, bool breakdowns, bool texts)
    {
        var list = new List<CreditOffer>(State.Finance.Banks.Count + 2);
        double creditLimit = CreditLimit(c);
        double room = creditLimit - VoluntaryDebt(c);
        string? limit = room <= D.MinLoan ? (texts ? $"The crown already owes {Breakdown.Num(VoluntaryDebt(c) / AnnualRevenue(c), 1)} years of revenue; its credit stops at {Breakdown.Num(creditLimit / AnnualRevenue(c), 1)}" : RefusedNoText) : null;
        if (!texts) breakdowns = false;
        foreach (var src in LendersOf(c, texts))
        {
            var def = LenderDefOf(src.Kind);
            var b = breakdowns ? new Breakdown() : null;
            double used = src.Capital > 0 ? Math.Min(1, src.LentOut / src.Capital) : 1;
            double left = src.Capital - src.LentOut;
            double rate = LoanRate(c, src.Kind, def.Standing ? used : 0, b);
            string? why;
            double avail;
            if (def.Standing)
            {
                double y = YearsUntilCredit(c, def.ClosedAbove);
                avail = Math.Max(0, Math.Min(left, room));
                avail = Math.Min(avail, LenderCoinFor(c, src.Kind, src.Home)); // the ledger (MoneyLedgerBooks.cs): a lender lends only coin he holds; off, unchanged
                why = !texts ? (y > 0 || limit != null || left <= D.MinLoan ? RefusedNoText : null)
                    : y > 0 ? $"Will not lend after the crown's default (for about {Breakdown.Num(Math.Ceiling(y), 0)} more years)"
                    : limit ?? (left <= D.MinLoan ? $"{src.Name} have lent all their capital ({Breakdown.Num(src.Capital, 0)})" : null);
                b?.Note($"Capital: {Breakdown.Num(src.Capital, 0)} gold; lent to all crowns {Breakdown.Num(src.LentOut, 0)}, to us {Breakdown.Num(src.Owed, 0)}");
                b?.Note($"Our credit limit with all willing lenders: {Breakdown.Num(creditLimit, 0)} gold, of which {Breakdown.Num(VoluntaryDebt(c), 0)} used");
            }
            else
            {
                avail = Math.Max(0, left);
                avail = Math.Min(avail, LenderCoinFor(c, src.Kind, src.Home)); // the ledger (MoneyLedgerBooks.cs): forced loans only from coin that exists; off, unchanged
                string who = texts && (avail <= D.MinLoan || b != null) ? string.Join(", ", D.ForcedClasses.Select(id => Data.PopClasses.TryGet(id, out var pc) ? pc.Name.ToLowerInvariant() : id)) : "";
                why = avail <= D.MinLoan ? (texts ? $"The {who} have nothing more to lend ({Breakdown.Num(src.Owed, 0)} of {Breakdown.Num(src.Capital, 0)} taken)" : RefusedNoText) : null;
                b?.Note($"The {who} can be pressed for about {Breakdown.Num(src.Capital, 0)} gold ({Breakdown.Num(def.Depth * 12, 1)} months of what they earn); {Breakdown.Num(src.Owed, 0)} already taken");
                b?.Note("Resented by them while unpaid, the more the larger the share taken");
            }
            list.Add(new CreditOffer(src.Kind, src.Home, src.Name, why == null ? avail : 0, rate, def.TermMonths, why, b ?? (texts ? new Breakdown() : NoBreakdown)));
        }
        return list;
    }

    /// <summary>The cheapest lender willing to lend at least a little, or null.</summary>
    public CreditOffer? BestOffer(int c, bool voluntaryOnly)
    {
        CreditOffer? best = null;
        foreach (var o in CreditOffers(c))
        {
            if (o.Refusal != null || o.Available <= D.MinLoan) continue;
            if (voluntaryOnly && o.Lender == LenderKind.Forced) continue;
            if (best == null || o.Rate < best.Rate) best = o;
        }
        return best;
    }

    /// <summary>Gold the crown could borrow at or below a rate from willing lenders.</summary>
    public double CreditAvailable(int c, double maxRate)
    {
        double sum = 0;
        foreach (var o in CreditOffers(c, false, texts: false)) // a sum: no names or sentences
            if (o.Refusal == null && o.Lender != LenderKind.Forced && o.Rate <= maxRate) sum += o.Available;
        return Math.Min(sum, Math.Max(0, CreditLimit(c) - VoluntaryDebt(c)));
    }

    void AddToAccount(int c, LenderKind kind, int home, double amount, double rate, int termMonths)
    {
        var f = State.Countries[c].Finance;
        Ledger.Track("borrowed", amount, c);
        if (kind == LenderKind.Forced) Ledger.Track("forced_loans", amount, c);
        PersonsLoan(c, kind, home); // persons (PersonsTies.cs): a lender's favour
        int due = State.Day + termMonths * 30;
        foreach (var l in f.Loans)
        {
            if (l.Lender != kind || l.Home != home) continue;
            l.Rate = (l.Rate * l.Principal + rate * amount) / (l.Principal + amount);
            l.Principal += amount;
            l.Due = Math.Max(l.Due, due);
            return;
        }
        f.Loans.Add(new Loan { Id = State.Finance.NextLoanId++, Lender = kind, Home = home, Principal = amount, Rate = rate, Taken = State.Day, Due = due });
    }

    // ------------------------------------------------------------------ commands

    CommandResult DoFinance(FinanceCommand cmd) => cmd switch
    {
        BorrowCmd b => DoBorrow(b),
        RepayLoanCmd r => DoRepay(r),
        RepudiateDebtsCmd d => DoRepudiate(d),
        ChangeCoinageCmd m => m.Debase ? DoDebase(m.Country) : DoRestore(m.Country),
        RetrenchCmd r => DoRetrench(r.Country),
        GrantLargesseCmd l => DoLargesse(l),
        WriteOffArrearsCmd w => DoWriteOffArrears(w.Country),
        _ => CommandResult.Fail("Unknown command"),
    };

    /// <summary>Establishment after a retrenchment now.</summary>
    public double RetrenchedEstablishment(int c) => Math.Min(Establishment(c), D.RetrenchTo * Math.Max(0, State.Countries[c].LastIncome));

    public string? CannotRetrench(int c)
    {
        var f = State.Countries[c].Finance;
        if (f.Retrenchment > D.RetrenchBlockedAbove)
            return $"Grants were resumed too recently (memory {f.Retrenchment:F2}, must fall below {D.RetrenchBlockedAbove:F2})";
        if (RetrenchedEstablishment(c) >= Establishment(c) - 0.01) return "The household already lives within the crown's means";
        return null;
    }

    CommandResult DoRetrench(int c)
    {
        var why = CannotRetrench(c);
        if (why != null) return CommandResult.Fail(why);
        var country = State.Countries[c];
        double before = Establishment(c);
        country.Finance.Establishment = RetrenchedEstablishment(c);
        country.Finance.Retrenchment += 1;
        country.Finance.Retrenchments++;
        State.Finance.Retrenchments++;
        FinanceNews(c, "retrenchment", Importance.Minor, MessageKind.Info,
            $"{country.Name} cuts its household and resumes grants: the establishment falls from {before:F1} to {country.Finance.Establishment:F1} a month.");
        FinanceChanged();
        return CommandResult.Done($"Establishment cut from {before:F1} to {country.Finance.Establishment:F1} gold a month.");
    }

    CommandResult DoLargesse(GrantLargesseCmd cmd)
    {
        var c = State.Countries[cmd.Country];
        if (!(cmd.Amount >= D.MinLoan) || !double.IsFinite(cmd.Amount)) return CommandResult.Fail($"Give at least {D.MinLoan:F0} gold");
        if (c.Treasury < cmd.Amount) return CommandResult.Fail($"Not enough gold (need {cmd.Amount:F0})");
        Pay(Holder.Crown(cmd.Country), CapitalMarket(cmd.Country), MoneyCause.Largesse, cmd.Amount); // the ledger (MoneyLedger*.cs): off, as before
        c.Finance.Largesse += cmd.Amount / (12 * Math.Max(1, Establishment(cmd.Country)));
        State.Finance.Largesse += cmd.Amount;
        FinanceChanged();
        return CommandResult.Done($"Gave {cmd.Amount:F0} gold in gifts and endowments.");
    }

    CommandResult DoBorrow(BorrowCmd cmd)
    {
        if (!(cmd.Amount >= D.MinLoan) || !double.IsFinite(cmd.Amount)) return CommandResult.Fail($"Borrow at least {D.MinLoan:F0} gold");
        CreditOffer? offer = null;
        foreach (var o in CreditOffers(cmd.Country))
            if (o.Lender == cmd.Lender && o.Home == cmd.Home) { offer = o; break; }
        if (offer == null) return CommandResult.Fail("No such lender");
        if (offer.Refusal != null) return CommandResult.Fail(offer.Refusal);
        if (cmd.Amount > offer.Available + 0.001) return CommandResult.Fail($"{offer.Name} will lend at most {offer.Available:F0} gold");
        var c = State.Countries[cmd.Country];
        AddToAccount(cmd.Country, cmd.Lender, cmd.Home, cmd.Amount, offer.Rate, offer.TermMonths);
        Borrowed(cmd.Country, cmd.Lender, cmd.Home, cmd.Amount); // the ledger (MoneyLedgerBooks.cs): from the lender's coin; off, as before
        if (cmd.Lender == LenderKind.Forced)
        {
            State.Finance.ForcedLoans++;
            FinanceNews(cmd.Country, "forced_loan", Importance.Minor, MessageKind.Info,
                $"{c.Name} forces a loan of {cmd.Amount:F0} gold from its subjects at {offer.Rate * 100:F0}%.");
        }
        else
            FinanceNews(cmd.Country, "loan", Importance.Trivial, MessageKind.Info,
                $"{c.Name} borrows {cmd.Amount:F0} gold from the {offer.Name} at {offer.Rate * 100:F1}%.", "finance.loan");
        FinanceChanged();
        return CommandResult.Done($"Borrowed {cmd.Amount:F0} gold from the {offer.Name} at {offer.Rate * 100:F1}% a year.");
    }

    CommandResult DoRepay(RepayLoanCmd cmd)
    {
        var c = State.Countries[cmd.Country];
        Loan? loan = null;
        foreach (var l in c.Finance.Loans) if (l.Id == cmd.LoanId) { loan = l; break; }
        if (loan == null) return CommandResult.Fail("No such loan");
        double amount = Math.Min(cmd.Amount, loan.Principal);
        if (!(amount > 0)) return CommandResult.Fail("Nothing to repay");
        if (c.Treasury < amount - 0.001) return CommandResult.Fail($"Not enough gold (need {amount:F0})");
        Repay(c, loan, amount);
        FinanceChanged();
        return CommandResult.Done($"Repaid {amount:F0} gold to the {LenderName(loan)}.");
    }

    void Repay(Country c, Loan loan, double amount)
    {
        RepayLender(c.Id, loan, amount); // the ledger (MoneyLedgerBooks.cs): to the lender; off, as before
        loan.Principal -= amount;
        c.Finance.Repaid += amount;
        PersonsLoanRepaid(c, loan); // persons (PersonsTies.cs): repaid in full, a promise kept
        if (loan.Principal < 0.01) c.Finance.Loans.Remove(loan);
    }

    /// <summary>Why the crown cannot repudiate now, or null.</summary>
    public string? CannotRepudiate(int c) => State.Countries[c].Finance.Loans.Count == 0 ? "The crown owes nothing" : null;

    CommandResult DoRepudiate(RepudiateDebtsCmd cmd)
    {
        var why = CannotRepudiate(cmd.Country);
        if (why != null) return CommandResult.Fail(why);
        double total = TotalDebt(cmd.Country);
        WriteOff(cmd.Country, fallen: false);
        return CommandResult.Done($"Repudiated {total:F0} gold of debts.");
    }

    /// <summary>
    /// Cancels every debt of a crown (a repudiation, a suspension of payment by a crown that cannot pay its interest,
    /// or a crown that fell with its debts). Each lender loses its loans: a bank in proportion to its capital, the
    /// realm's towns and subjects in proportion to theirs.
    /// </summary>
    void WriteOff(int c, bool fallen, bool suspended = false)
    {
        var country = State.Countries[c];
        var f = country.Finance;
        if (fallen) { f.HouseholdArrears = f.PayArrears = f.MonthsUnpaid = 0; }
        if (f.Loans.Count == 0) return;
        double domestic = 0, forced = 0, total = 0;
        var ruined = new List<string>();
        foreach (var l in f.Loans)
        {
            total += l.Principal;
            if (l.Lender == LenderKind.Towns) domestic += l.Principal;
            else if (l.Lender == LenderKind.Forced) forced += l.Principal;
            else if (l.Home >= 0)
            {
                double capital = D.LenderBankers.Depth * 12 * Commerce(l.Home);
                double sev = capital > 0 ? Math.Min(1, l.Principal / capital) : 1;
                AddRuin(l.Home, sev, c);
                if (sev >= 0.25) ruined.Add($"the {LenderName(l)}");
                int owner = State.Provinces[l.Home].Owner;
                if (owner >= 0 && owner != c)
                {
                    Post(sev >= 0.25 ? MessageKind.Bad : MessageKind.Info,
                        $"{country.Name}'s {(fallen ? "fall" : suspended ? "suspension of payment" : "repudiation")} cost the {LenderName(l)} {l.Principal:F0} gold ({sev * 100:F0}% of their capital).", owner);
                    ChronicleTag("default", sev >= 0.25 ? Importance.Notable : Importance.Minor, new[] { l.Home });
                }
            }
        }
        if ((domestic > 0 || forced > 0) && !fallen)
        {
            double townBase = 0, outputBase = 0;
            foreach (int p in ProvincesOf(c)) { townBase += Commerce(p); outputBase += ProvinceOutput(p); }
            double sev = (townBase > 0 ? domestic / (D.LenderTowns.Depth * 12 * townBase) : 0) +
                         (outputBase > 0 ? forced / (D.LenderForced.Depth * 12 * outputBase) : 0);
            sev = Math.Min(1, sev);
            if (sev > 0.005)
                foreach (int p in ProvincesOf(c))
                    if (State.Provinces[p].Pops.Count > 0) AddRuin(p, sev, c);
            if (sev >= 0.25) ruined.Add($"the towns of {country.Name}");
        }
        PersonsDefault(c, f.Loans); // persons (PersonsTies.cs): every lender's promise broken
        f.Loans.Clear();
        State.Finance.Repudiated += total;
        if (!fallen)
        {
            f.DefaultMemory += 1;
            f.Defaults++;
            f.LastDefaultDay = State.Day;
            f.Defaulter = country.Ruler;
            State.Finance.Defaults++;
            Ledger.Track("defaults", 1, c);
            if (suspended) { f.Suspensions++; State.Finance.Suspensions++; }
            string how = suspended
                ? $"{country.Name} cannot pay the interest on its debts and suspends payment to its creditors: {total:F0} gold is lost to them"
                : $"{country.Name} repudiates its debts of {total:F0} gold";
            Post(MessageKind.Major, how + (ruined.Count > 0 ? $"{(suspended ? "; " : ": ")}{string.Join(" and ", ruined)} are ruined." : ".") +
                " Lenders will shun the crown for years.", c);
            ChronicleTag("default", Importance.Major);
        }
        else
        {
            Post(MessageKind.Info, $"The debts of fallen {country.Name} ({total:F0} gold) are lost to its creditors.", c);
            ChronicleTag("default", Importance.Minor);
        }
        FinanceChanged();
    }

    void AddRuin(int p, double sev, int debtor)
    {
        var list = State.Finance.Ruin;
        int i = 0;
        while (i < list.Count && list[i].Province < p) i++;
        if (i < list.Count && list[i].Province == p)
        {
            var r = list[i];
            if (sev > r.Severity) r.Debtor = debtor;
            r.Severity = 1 - (1 - r.Severity) * (1 - sev);
        }
        else list.Insert(i, new CreditorRuin { Province = p, Severity = Math.Min(1, sev), Debtor = debtor });
        ruinDense = null;
    }

    // ------------------------------------------------------------------ coinage

    /// <summary>
    /// Coin in circulation in a realm (gold), on which mint profit and the cost of restoring are reckoned. With money on
    /// (MoneyCoinage.cs): the realm's share of its markets' silver, in gold at its silver prices.
    /// </summary>
    public double MoneyStock(int c)
    {
        if (MoneyOn) return RealmCoin(c);
        double o = 0;
        foreach (int p in ProvincesOf(c)) o += ProvinceOutput(p);
        return D.MoneyMonths * o;
    }

    public double NextCoin(int c) => Math.Max(D.CoinFloor, State.Countries[c].Finance.Coin * (1 - D.DebaseStep));

    /// <summary>Mint profit from debasing one step now (with money on, less for each step in the last few years: DebaseRepeat).</summary>
    public double SeigniorageNow(int c) => D.SeigniorageCapture * (State.Countries[c].Finance.Coin - NextCoin(c)) * MoneyStock(c) * DebaseRepeat(c);

    /// <summary>Coin after restoring one step (the reverse of a debasement step).</summary>
    public double RestoredCoin(int c) => Math.Min(1, State.Countries[c].Finance.Coin / Math.Max(0.01, 1 - D.DebaseStep));

    /// <summary>Gold needed to restore the coin one step now.</summary>
    public double RestoreCostNow(int c) => D.RestoreCost * (RestoredCoin(c) - State.Countries[c].Finance.Coin) * MoneyStock(c);

    public string? CannotDebase(int c) =>
        State.Countries[c].Finance.Coin <= D.CoinFloor + 1e-6 ? $"The coin cannot be debased further (floor {D.CoinFloor * 100:F0}% silver)" : null;

    public string? CannotRestore(int c)
    {
        var f = State.Countries[c].Finance;
        if (f.Coin >= 1 - 1e-6) return "The coin is already sound";
        double cost = RestoreCostNow(c);
        if (State.Countries[c].Treasury < cost) return $"Not enough gold (need {cost:F0})";
        return null;
    }

    CommandResult DoDebase(int c)
    {
        var why = CannotDebase(c);
        if (why != null) return CommandResult.Fail(why);
        var country = State.Countries[c];
        double gain = SeigniorageNow(c);
        double from = country.Finance.Coin;
        country.Finance.Coin = NextCoin(c);
        country.Finance.Debasements++;
        country.Finance.LastCoinChange = State.Day;
        Seigniorage(c, gain); // the ledger (MoneyLedgerBooks.cs): the silver taken from the realm's coin; off, as before
        State.Finance.Debasements++;
        State.Finance.Seigniorage += gain;
        MoneyDebased(c, gain); // money: the next step yields less; good coin starts to leave (MoneyCoinage.cs)
        Post(MessageKind.Info, $"{country.Name} debases its coin from {from * 100:F0}% to {country.Finance.Coin * 100:F0}% silver; the mints yield {gain:F0} gold.", c);
        ChronicleTag("debasement", Importance.Notable);
        FinanceChanged();
        return CommandResult.Done($"The coin now holds {country.Finance.Coin * 100:F0}% of its silver. Mint profit: {gain:F0} gold.");
    }

    CommandResult DoRestore(int c)
    {
        var why = CannotRestore(c);
        if (why != null) return CommandResult.Fail(why);
        var country = State.Countries[c];
        double cost = RestoreCostNow(c);
        double from = country.Finance.Coin;
        Recoin(c, cost); // the ledger (MoneyLedgerBooks.cs): the crown's silver into the realm's coin; off, as before
        country.Finance.Coin = RestoredCoin(c);
        if (country.Finance.Coin > 1 - 1e-6) country.Finance.Coin = 1;
        country.Finance.Restorations++;
        country.Finance.LastCoinChange = State.Day;
        State.Finance.Restorations++;
        Post(MessageKind.Info, $"{country.Name} strengthens its coin from {from * 100:F0}% to {country.Finance.Coin * 100:F0}% silver at a cost of {cost:F0} gold.", c);
        ChronicleTag("coinage", Importance.Minor);
        FinanceChanged();
        return CommandResult.Done($"Coin strengthened to {country.Finance.Coin * 100:F0}% silver for {cost:F0} gold.");
    }

    /// <summary>Real value of customary rents and fixed dues: below 1 after a debasement, above 1 after a restoration.</summary>
    public double RealRents(int c)
    {
        var f = State.Countries[c].Finance;
        return f.Prices > 0 ? f.Rents / f.Prices : 1;
    }

    // ------------------------------------------------------------------ modifiers

    double[]? ruinDense;
    Dictionary<string, double>?[]? ruinMods;
    /// <summary>Per country: one-entry modifier dictionaries for the coinage and unpaid troops, and the state they were made from.</summary>
    (Dictionary<string, double>? Tax, Dictionary<string, double>? Prod, Dictionary<string, double>? Morale)[] coinMods =
        Array.Empty<(Dictionary<string, double>?, Dictionary<string, double>?, Dictionary<string, double>?)>();
    (double Coin, double Real, double Unpaid)[] coinModsKey = Array.Empty<(double, double, double)>();

    /// <summary>Severity of creditors' ruin in a province (0..1).</summary>
    public double RuinOf(int p)
    {
        if (ruinDense == null || ruinDense.Length != State.Provinces.Length)
        {
            var d = new double[State.Provinces.Length];
            var mods = new Dictionary<string, double>?[State.Provinces.Length];
            foreach (var r in State.Finance.Ruin)
            {
                d[r.Province] = r.Severity;
                mods[r.Province] = new() { [ModKeys.ProductionEfficiency] = D.RuinProduction * r.Severity };
            }
            ruinMods = mods;
            ruinDense = d;
        }
        return ruinDense[p];
    }

    /// <summary>Called from <c>ProvinceMod</c>: lenders ruined by a default produce and trade less.</summary>
    void FinanceProvinceMods(int p, ref ModSum sum)
    {
        if (RuinOf(p) <= 0) return;
        sum.Add("Ruined creditors", ruinMods![p]);
    }

    /// <summary>Called from <c>CountryModSources</c>: the coinage, and the morale of men whose pay is months behind.</summary>
    void FinanceCountryMods(int c, ref ModSum sum)
    {
        var f = State.Countries[c].Finance;
        if (f.Coin >= 1 && f.Prices == 1 && f.Rents == 1 && f.MonthsUnpaid <= D.UnpaidGraceMonths) return;
        int n = State.Countries.Count;
        if (coinMods.Length != n)
        {
            coinMods = new (Dictionary<string, double>?, Dictionary<string, double>?, Dictionary<string, double>?)[n];
            coinModsKey = new (double, double, double)[n];
            for (int i = 0; i < n; i++) coinModsKey[i] = (double.NaN, 0, 0);
        }
        double real = RealRents(c);
        double unpaid = UnpaidMonthsBeyondGrace(c);
        var key = (f.Coin, real, unpaid);
        if (!coinModsKey[c].Equals(key))
        {
            double erosion = 1 - real;
            coinMods[c] = (
                Math.Abs(erosion) > 1e-4 && D.RentErosionTax != 0 ? new() { [ModKeys.TaxEfficiency] = D.RentErosionTax * erosion } : null,
                f.Coin < 1 && D.BadCoinProduction != 0 ? new() { [ModKeys.ProductionEfficiency] = D.BadCoinProduction * (1 - f.Coin) } : null,
                unpaid > 0 && D.UnpaidMorale != 0 ? new() { [ModKeys.ArmyMorale] = D.UnpaidMorale * unpaid } : null);
            coinModsKey[c] = key;
        }
        var (tax, prod, morale) = coinMods[c];
        if (tax != null) sum.Add(real < 1 ? "Fixed dues lose value to rising prices" : "Fixed dues gain value as prices fall", tax);
        if (prod != null) sum.Add("Debased coin disrupts trade", prod);
        if (morale != null) sum.Add("Pay months in arrears", morale);
    }

    /// <summary>
    /// Called from <c>SatisfactionTarget</c>: effects of the coinage that differ by class (landlords on fixed rents
    /// lose, debtors gain, merchants hate bad coin) and the ruin of a province's lenders.
    /// </summary>
    double FinanceClassSatisfaction(int c, int cls, int p, Breakdown? b)
    {
        double v = 0;
        var f = State.Countries[c].Finance;
        if (f.Coin < 1 || f.Prices != 1 || f.Rents != 1)
        {
            rentErosionByClass ??= ClassTable(D.RentErosionSatisfaction);
            badCoinByClass ??= ClassTable(D.BadCoinSatisfaction);
            double erosion = 1 - RealRents(c);
            double e = rentErosionByClass[cls] * erosion;
            if (Math.Abs(e) > 1e-4)
            {
                v += e;
                b?.Pct(erosion > 0 ? $"Rents worth {RealRents(c) * 100:F0}% of their old value" : $"Rents worth {RealRents(c) * 100:F0}% of their old value (prices fell)", e);
            }
            double bad = badCoinByClass[cls] * (1 - f.Coin);
            if (Math.Abs(bad) > 1e-4)
            {
                v += bad;
                b?.Pct($"Debased coin ({f.Coin * 100:F0}% silver)", bad);
            }
        }
        if (f.Retrenchment > 0.01)
        {
            retrenchByClass ??= ClassTable(D.RetrenchSatisfaction);
            double r = retrenchByClass[cls] * f.Retrenchment;
            if (r != 0) { v += r; b?.Pct("Household cut and grants resumed", r); }
        }
        if (f.Largesse > 0.001)
        {
            largesseByClass ??= ClassTable(D.LargesseSatisfaction);
            double l = largesseByClass[cls] * Math.Min(D.LargesseMax, f.Largesse);
            if (l != 0) { v += l; b?.Pct("Royal largesse", l); }
        }
        // Forced loans anger those they were taken from, the more the larger the share of what they could lend.
        if (f.ForcedCapacity > 0 && PropertiedClass(cls))
        {
            double forced = DebtOf(c, LenderKind.Forced);
            if (forced > 0)
            {
                forcedByClass ??= ClassTable(D.ForcedLoanSatisfaction);
                double share = Math.Min(1, forced / f.ForcedCapacity);
                double x = forcedByClass[cls] * share;
                if (x != 0) { v += x; b?.Pct($"Forced loans ({share * 100:F0}% of what they can lend)", x); }
            }
        }
        // Wages, fees and pensions unpaid.
        if (f.HouseholdArrears > 0)
        {
            householdArrearsByClass ??= ClassTable(D.HouseholdArrearsSatisfaction);
            double share = HouseholdArrearsShare(c);
            double x = householdArrearsByClass[cls] * share;
            if (x != 0) { v += x; b?.Pct($"Pensions and fees unpaid ({f.HouseholdArrears:F0} gold)", x); }
        }
        if (cls == LenderClass && p >= 0)
        {
            double r = RuinOf(p);
            if (r > 0 && D.RuinSatisfaction != 0)
            {
                v += D.RuinSatisfaction * r;
                b?.Pct("Lenders ruined by a default", D.RuinSatisfaction * r);
            }
        }
        return v;
    }

    void FinanceChanged()
    {
        ruinDense = null;
        EconomyVersion++;
    }

    // ------------------------------------------------------------------ monthly

    /// <summary>The banking houses (chosen again each new year), and what each realm's towns and propertied classes could lend now.</summary>
    void UpdateLenders()
    {
        var fw = State.Finance;
        int n = State.Provinces.Length;
        var commerce = new double[n];
        var propertied = new double[n];
        for (int p = 0; p < n; p++)
            if (State.Provinces[p].Owner >= 0) (commerce[p], propertied[p]) = LenderOutputs(p);

        // Banking houses: the great commercial towns, chosen again each new year.
        if (fw.Banks.Count == 0 || Date.Month == 1)
        {
            var order = new List<int>();
            for (int p = 0; p < n; p++) if (commerce[p] > 0) order.Add(p);
            order.Sort((a, b) => commerce[b] != commerce[a] ? commerce[b].CompareTo(commerce[a]) : a.CompareTo(b));
            // A bank that is still owed money stays in business to collect it.
            var keep = new List<int>();
            foreach (var bk in fw.Banks) if (BankOutstanding(bk.Province) > 0) keep.Add(bk.Province);
            // (It renews its loans but makes no new ones unless it is among the great banking towns this year.)
            fw.Banks.Clear();
            int lending = 0;
            for (int i = 0; i < order.Count && (lending < D.BankCount || keep.Count > 0); i++)
            {
                int p = order[i];
                bool top = lending < D.BankCount;
                bool owed = keep.Remove(p);
                if (!top && !owed) continue;
                fw.Banks.Add(new Bank { Province = p, Lending = top });
                if (top) lending++;
            }
            foreach (int p in keep) fw.Banks.Add(new Bank { Province = p, Lending = false });
        }
        foreach (var bk in fw.Banks)
            bk.Capacity = D.LenderBankers.Depth * 12 * commerce[bk.Province] * (1 - RuinOf(bk.Province));

        // The realm's own lenders: its towns, and its propertied classes when they are forced.
        foreach (var c in State.Countries)
        {
            if (!c.Alive) continue;
            double towns = 0, prop = 0;
            foreach (int p in ProvincesOf(c.Id))
            {
                if (State.Provinces[p].Controller != c.Id) continue;
                towns += commerce[p] * (1 - RuinOf(p));
                prop += propertied[p];
            }
            c.Finance.TownCapacity = D.LenderTowns.Depth * 12 * towns;
            c.Finance.ForcedCapacity = D.LenderForced.Depth * 12 * prop;
        }
    }

    void MonthlyFinance()
    {
        var fw = State.Finance;

        // Ruin fades as the lenders recover.
        double ruinDecay = Math.Pow(0.5, 1 / (12 * Math.Max(0.1, D.RuinHalfLifeYears)));
        foreach (var r in fw.Ruin) r.Severity *= ruinDecay;
        fw.Ruin.RemoveAll(r => r.Severity < 0.01);
        ruinDense = null;

        UpdateLenders();

        double memDecay = Math.Pow(0.5, 1 / (12 * Math.Max(0.1, D.DefaultMemoryHalfLifeYears)));
        double histDecay = Math.Pow(0.5, 1 / (12 * Math.Max(0.1, D.HistoryHalfLifeYears)));
        double retrenchDecay = Math.Pow(0.5, 1 / (12 * Math.Max(0.1, D.RetrenchHalfLifeYears)));
        double largesseDecay = Math.Pow(0.5, 1 / (12 * Math.Max(0.1, D.LargesseHalfLifeYears)));
        double priceStep = 1 - Math.Exp(-1 / Math.Max(0.1, D.PriceAdjustMonths));
        double rentStep = 1 - Math.Exp(-1 / Math.Max(0.1, 12 * D.RentAdjustYears));
        double rise = 1 - Math.Exp(-1 / Math.Max(0.1, D.EstablishmentRiseMonths));
        double fall = 1 - Math.Exp(-1 / Math.Max(0.1, D.EstablishmentFallMonths));
        double revenueStep = 1 - Math.Exp(-1 / Math.Max(0.1, D.CreditRevenueMonths));

        foreach (var c in State.Countries)
        {
            var f = c.Finance;
            if (!c.Alive)
            {
                if (f.Loans.Count > 0 || f.HouseholdArrears > 0 || f.PayArrears > 0) WriteOff(c.Id, fallen: true);
                continue;
            }
            // Interest was charged with the month's expenses.
            double interest = MonthlyInterest(c.Id);
            f.InterestPaid += interest;
            fw.InterestPaid += interest;
            if (interest > 0) Ledger.Track("interest", interest, c.Id);

            // Lenders judge the crown by its revenue over about a year, not by one bad month.
            double income = Math.Max(0, c.LastIncome);
            f.Revenue = f.Revenue <= 0 ? income : f.Revenue + (income - f.Revenue) * revenueStep;

            // The establishment grows quickly with revenue and shrinks slowly.
            // It follows ordinary revenue: war grants are for the war, not the household (Assemblies.cs).
            double ordinary = Math.Max(0, c.LastIncome - ExtraordinaryIncome(c.Id));
            if (f.Establishment <= 0) f.Establishment = ordinary;
            else f.Establishment += (ordinary - f.Establishment) * (ordinary > f.Establishment ? rise : fall);
            // When revenue collapses (occupation, lost provinces) wages and annuities simply go unpaid beyond a point.
            f.Establishment = Math.Min(f.Establishment, D.EstablishmentCap * ordinary);

            // Prices follow the coin within months (with money on: the realm's silver prices over its coin,
            // MoneyCoinage.cs), customary rents follow prices over decades. Debts to the realm's own subjects are
            // reckoned in its money of account, so inflation lightens them.
            if (f.Coin < 1 || f.Prices != 1 || f.Rents != 1 || MoneyOn)
            {
                double before = f.Prices, target = CoinPriceTarget(c.Id, f.Coin);
                f.Prices += (target - f.Prices) * priceStep;
                if (Math.Abs(f.Prices - target) < 1e-4) f.Prices = target;
                f.Rents += (f.Prices - f.Rents) * rentStep;
                if (Math.Abs(f.Rents - f.Prices) < 1e-3) f.Rents = f.Prices;
                if (before != f.Prices)
                    foreach (var l in f.Loans)
                        if (l.Lender != LenderKind.Bankers) l.Principal *= before / f.Prices;
            }

            f.Retrenchment *= retrenchDecay;
            if (f.Retrenchment < 0.005) f.Retrenchment = 0;
            f.Largesse *= largesseDecay;
            if (f.Largesse < 0.0005) f.Largesse = 0;
            f.DefaultMemory *= memDecay;
            if (f.DefaultMemory < 0.005) f.DefaultMemory = 0;
            f.Repaid *= histDecay;
            if (f.Defaulter >= 0 && f.Defaulter != c.Ruler) f.Defaulter = -1;

            // Men who left since last month forfeit their pay. Then an empty treasury is refilled by borrowing in haste
            // (willing lenders up to the credit limit, then forced loans up to what the propertied classes hold), and
            // what no one lends goes unpaid; or a surplus pays the arrears.
            ReckonPay(c);
            if (c.Treasury < 0) CoverShortfall(c, -c.Treasury);
            else PayArrearsFromTreasury(c);

            // Debts beyond servicing: the crown suspends payment.
            if (f.Loans.Count > 0 && TotalDebt(c.Id) > DebtCeiling(c.Id) + 0.01) WriteOff(c.Id, fallen: false, suspended: true);

            // Loans falling due: repay, roll over, or fall into arrears.
            if (f.Loans.Count > 0) Maturities(c);

            UpdateMonthsUnpaid(c);
            Ledger.Set("debt", TotalDebt(c.Id), c.Id);
            Ledger.Set("arrears", f.HouseholdArrears + f.PayArrears, c.Id);
        }
        FinanceChanged();
    }

    /// <summary>
    /// An empty treasury is refilled in haste: from willing lenders up to the credit limit (at a surcharge), then by
    /// forcing loans from the propertied classes up to what they hold; what no one will lend goes unpaid.
    /// </summary>
    void CoverShortfall(Country c, double need)
    {
        var parts = new List<string>();
        while (need > 0.001)
        {
            var o = BestOffer(c.Id, voluntaryOnly: true);
            if (o == null) break;
            double take = Math.Min(need, o.Available);
            double rate = Math.Min(D.MaxRate, o.Rate + D.EmergencySurcharge);
            AddToAccount(c.Id, o.Lender, o.Home, take, rate, o.TermMonths);
            Borrowed(c.Id, o.Lender, o.Home, take); // the ledger (MoneyLedgerBooks.cs): from the lender's coin; off, as before
            need -= take;
            parts.Add($"{take:F0} from the {o.Name} at {rate * 100:F0}%");
        }
        bool forcedBefore = DebtOf(c.Id, LenderKind.Forced) > 0;
        double room = c.Finance.ForcedCapacity - DebtOf(c.Id, LenderKind.Forced);
        double forced = 0;
        if (need > 0.001 && room > D.MinLoan)
        {
            forced = Math.Min(need, room);
            double rate = LoanRate(c.Id, LenderKind.Forced, 0);
            AddToAccount(c.Id, LenderKind.Forced, -1, forced, rate, D.LenderForced.TermMonths);
            Borrowed(c.Id, LenderKind.Forced, -1, forced); // the ledger (MoneyLedgerBooks.cs): from the realm's markets; off, as before
            need -= forced;
            State.Finance.ForcedLoans++;
            parts.Add($"{forced:F0} in forced loans at {rate * 100:F0}%");
        }
        if (parts.Count > 0)
        {
            string text = $"The treasury of {c.Name} ran dry: borrowed {string.Join(", ", parts)}.";
            if (forced > 0)
                FinanceNews(c.Id, "forced_loan", forcedBefore ? Importance.Trivial : Importance.Minor, MessageKind.Bad, text, "finance.forced");
            else
                FinanceNews(c.Id, "loan", Importance.Trivial, MessageKind.Info, text, "finance.borrow");
        }
        if (need > 0.001)
        {
            OwedToArrears(c); // the ledger (MoneyLedgerBooks.cs): what is owed passes into the arrears; off, the treasury set to 0 as before
            LeaveUnpaid(c, need);
        }
        TreasuryFloor(c); // the ledger (MoneyLedgerBooks.cs): off, floored at 0 as before
    }

    void Maturities(Country c)
    {
        var f = c.Finance;
        double reserve = Math.Max(0, c.LastExpenses);
        foreach (var l in f.Loans.ToArray())
        {
            if (l.Due > State.Day) continue;
            double free = Math.Max(0, c.Treasury - reserve);
            if (free >= l.Principal)
            {
                Repay(c, l, l.Principal);
                continue;
            }
            // Pay what can be spared, then ask the lender to renew the rest.
            if (free > D.MinLoan) Repay(c, l, free);
            var def = LenderDefOf(l.Lender);
            if (LenderWillRenew(c.Id, l))
            {
                double used = l.Lender switch
                {
                    LenderKind.Towns => f.TownCapacity > 0 ? Math.Min(1, DebtOf(c.Id, LenderKind.Towns) / f.TownCapacity) : 1,
                    LenderKind.Bankers => BankAt(l.Home) is { Capacity: > 0 } bk ? Math.Min(1, BankOutstanding(l.Home) / bk.Capacity) : 1,
                    _ => 0,
                };
                l.Rate = LoanRate(c.Id, l.Lender, used);
                l.Due = State.Day + def.TermMonths * 30;
                continue;
            }
            l.Arrears++;
            l.Rate = Math.Min(D.MaxRate, l.Rate + D.ArrearsPenalty);
            l.Due = State.Day + D.ArrearsMonths * 30;
            f.DefaultMemory += D.ArrearsMemory;
            State.Finance.Arrears++;
            FinanceNews(c.Id, "arrears", Importance.Minor, MessageKind.Bad,
                $"{c.Name} could not repay the {LenderName(l)} ({l.Principal:F0} gold) and they will not renew: the loan is in arrears at {l.Rate * 100:F0}%.",
                "finance.overdue");
        }
    }

    /// <summary>
    /// Whether the lender renews a loan that falls due and cannot be repaid in full, with its reasons: not after the crown's
    /// default (for some years), not beyond the debt lenders allow, not when the bank no longer lends. Forced loans roll over.
    /// </summary>
    public bool LenderWillRenew(int c, Loan l, Breakdown? b = null)
    {
        if (l.Lender == LenderKind.Forced) { b?.Note("Forced loans roll over: the subjects have no say"); return true; }
        bool willing = true;
        double years = YearsUntilCredit(c, LenderDefOf(l.Lender).ClosedAbove);
        if (years > 0)
        {
            willing = false;
            b?.Note($"Will not lend after the crown's default (for about {Breakdown.Num(Math.Ceiling(years), 0)} more years)");
        }
        double owed = VoluntaryDebt(c), revenue = AnnualRevenue(c), limit = CreditLimit(c);
        if (owed > limit)
        {
            willing = false;
            b?.Note($"The crown owes {Breakdown.Num(owed / revenue, 1)} years of revenue to willing lenders; its credit stops at {Breakdown.Num(limit / revenue, 1)}");
        }
        if (l.Lender == LenderKind.Bankers && BankAt(l.Home) == null)
        {
            willing = false;
            b?.Note($"The bankers of {(l.Home >= 0 ? ProvinceName(l.Home) : "the town")} no longer lend");
        }
        if (willing) b?.Note("Willing to renew the loan");
        return willing;
    }

    // ------------------------------------------------------------------ AI

    /// <summary>Personality weight of the governing person's traits (honour, greed...), summed.</summary>
    double Personality(int c, string key)
    {
        var g = Governor(c);
        if (g == null) return 0;
        double v = 0;
        foreach (var t in g.Traits)
            if (Data.Traits.TryGet(t, out var d) && d.Personality.TryGetValue(key, out var w)) v += w;
        return v * Personalness(c); // as far as the person weighs (Institutions.cs)
    }

    /// <summary>
    /// Gold a month the AI may spend on its army: in peace a share of what is left after the ordinary charges, interest
    /// and building upkeep (less while debts are owed, so they get repaid; the rest is saved for building and the war
    /// chest) plus any treasure above the war chest; at war also what the treasury and cheap credit can sustain over a
    /// planned campaign.
    /// </summary>
    public double AiMilitaryBudget(Country c, bool? atWar = null) // atWar: as if at war or at peace (the treasurer's plan for the men, Counsel.cs)
    {
        double income = Math.Max(0, c.LastIncome);
        double other = Math.Max(0, c.LastExpenses - ArmyUpkeep(c.Id)) + PromisedInstalments(c.Id); // court step 4: reparations owed on a term
        double free = income - other;
        double chest = D.AiWarChestYears * 12 * income;
        if (!(atWar ?? AtWarAny(c.Id)))
        {
            // Part of the surplus keeps the army; the rest is saved for building, the war chest and debts.
            double budget = Math.Min(Math.Max(0, free) * D.AiPeaceArmyShare, D.AiMilitaryShare * income);
            if (c.Finance.Loans.Count > 0 || ArrearsOwed(c.Id) > D.MinLoan) budget *= D.AiPeaceArmyInDebt;
            if (c.Treasury > chest) budget += (c.Treasury - chest) / 36;
            return budget;
        }
        // At war: the surplus, or a war share of revenue while cheap credit lasts (fading as it is used up), plus what
        // the treasury and that credit can sustain over a planned campaign. A crown that has borrowed what it
        // prudently can falls back on its surplus, so the army shrinks before forced loans have to pay for it.
        double credit = AiCredit(c);
        double creditLeft = Math.Clamp(credit / Math.Max(1, D.AiMaxDebtYears * 12 * income), 0, 1);
        return Math.Max(Math.Max(0, free), D.AiMilitaryShareWar * income * creditLeft) + (Math.Max(0, c.Treasury) + credit) / Math.Max(1, D.AiWarMonths);
    }

    /// <summary>
    /// Gold a month a crown still owes on reparations it promised for a term (court step 4, CourtStep4.cs): what is
    /// unpaid over the months left to the term. Not an expense of the month (the payment goes through <c>Pay</c> in
    /// CollectPayments) but an obligation the budget for the army reads first; 0 while promises are off.
    /// </summary>
    double PromisedInstalments(int c)
    {
        var cs = State.Commitments;
        if (cs == null || !PaymentPromisesOn) return 0;
        double x = 0;
        foreach (var k in cs.Open)
        {
            if (k.Kind != CommitmentKind.Payment || k.From != c) continue;
            x += Math.Max(0, k.Promised - k.Delivered) / Math.Max(1, (k.Due - State.Day) / 30.4375);
        }
        return x;
    }

    /// <summary>Cheap credit the AI is still willing to use: up to its own prudent limit on debt.</summary>
    double AiCredit(Country c) =>
        Math.Max(0, Math.Min(CreditAvailable(c.Id, D.AiMaxBorrowRate), D.AiMaxDebtYears * 12 * Math.Max(1, c.LastIncome) - TotalDebt(c.Id)));

    /// <summary>
    /// The crown lives on forced loans, owes wages or pay, has debts in arrears, or has no willing lender and less than
    /// a month's expenses in hand. (The treasury itself never goes below zero: an empty one borrows, and what no one
    /// lends goes unpaid.)
    /// </summary>
    public bool InFinancialStraits(int c)
    {
        var country = State.Countries[c];
        if (InArrears(c)) return true;
        foreach (var l in country.Finance.Loans)
            if (l.Lender == LenderKind.Forced) return true;
        return country.Treasury < country.LastExpenses && BestOffer(c, voluntaryOnly: true) == null;
    }

    /// <summary>Whether the AI should send an army home: well above its budget, in peace or when only forced loans remain.</summary>
    public bool AiShouldDisband(Country c, int regiments, int target)
    {
        if (regiments <= target) return false;
        if (!AtWarAny(c.Id)) return regiments > target * 1.25 + 1 || (target == 0 && c.LastIncome < c.LastExpenses) || TroopsUnpaid(c.Id);
        // At war, only once the money has run out: the crown holds on through forced loans up to a share of what the
        // propertied classes can lend and a few months of arrears (beyond that its men mutinied or went home), or until
        // it has no prudent credit left, runs a deficit and has begun to force loans.
        double forced = DebtOf(c.Id, LenderKind.Forced);
        bool squeezed = forced > D.AiWarForcedShare * Math.Max(D.MinLoan, c.Finance.ForcedCapacity);
        bool unpaid = c.Finance.MonthsUnpaid > D.AiWarArrearsMonths;
        bool broke = squeezed || unpaid ||
                     (AiCredit(c) <= D.MinLoan && c.LastIncome < c.LastExpenses && c.Treasury < c.LastExpenses && forced > 0);
        // Broke: pay off men down to what the revenue can keep.
        return broke;
    }

    /// <summary>The AI's monthly money decisions, taken through the same commands as the player's.</summary>
    public void AiFinance(Country c)
    {
        int id = c.Id;
        var f = c.Finance;
        double income = Math.Max(1, c.LastIncome);
        double net = c.LastIncome - c.LastExpenses;
        bool war = AtWarAny(id);
        double debt = TotalDebt(id);

        // Cornered: interest eats the revenue or the debt is past saving, and without the interest the crown would
        // roughly pay its way (otherwise repudiating only buys a few months before it must borrow again).
        // A crown that has just repudiated owes little but what it forced from its own subjects since.
        bool recentlyDefaulted = f.Defaults > 0 && State.Day - f.LastDefaultDay < 365 * D.AiDefaultCooldownYears;
        if (debt >= D.AiDefaultMinDebtYears * 12 * income && !recentlyDefaulted)
        {
            double interest = MonthlyInterest(id);
            double primary = c.LastIncome - (c.LastExpenses - interest);
            double forced = DebtOf(id, LenderKind.Forced);
            bool squeezed = forced >= 0.9 * f.ForcedCapacity;
            // Repudiating only what was forced from one's own subjects gains little: they can be forced again.
            bool worthIt = forced < 0.5 * debt || squeezed;
            bool cornered = (interest > D.AiDefaultInterestShare * income || debt > D.AiDefaultDebtYears * 12 * income) &&
                            (primary > -0.1 * income || squeezed) && worthIt;
            if (cornered)
            {
                double honour = Math.Clamp(1 - Personality(id, "honour"), 0.25, 2);
                if (Rng.Chance(D.AiDefaultChance * honour))
                {
                    Execute(new RepudiateDebtsCmd(id));
                    return;
                }
            }
        }

        // Living beyond its means (the establishment outgrew a shrunken revenue, or forced loans keep the lights on):
        // cut the household and resume grants.
        bool squeezedDry = DebtOf(id, LenderKind.Forced) > 0 || InArrears(id);
        if (net < 0 && (Establishment(id) > 1.1 * income || squeezedDry) && CannotRetrench(id) == null && (!war || squeezedDry))
        {
            Execute(new RetrenchCmd(id));
        }

        if (war)
        {
            // Borrow to keep the war going while the deficit lasts.
            double deficit = Math.Max(0, -net);
            if (deficit > 0 && c.Treasury < 3 * deficit)
            {
                var o = BestOffer(id, voluntaryOnly: true);
                double room = AiCredit(c);
                if (o != null && o.Rate <= D.AiMaxBorrowRate && room > D.MinLoan)
                    Execute(new BorrowCmd(id, o.Lender, o.Home, Math.Min(Math.Min(o.Available, room), Math.Max(D.MinLoan, 6 * deficit))));
                else if (f.Coin > D.AiDebaseFloor && CannotDebase(id) == null && DebaseWorthIt(id, income))
                {
                    double greed = Math.Clamp(1 + Personality(id, "greed"), 0.25, 2);
                    if (Rng.Chance(D.AiDebaseChance * greed)) Execute(new ChangeCoinageCmd(id, true));
                }
            }
            return;
        }

        // Peace: arrears the surplus would take too long to pay are written off (the soldiers sent home unpaid).
        double owed = ArrearsOwed(id);
        if (owed > D.MinLoan && owed > D.AiWriteOffMonths * Math.Max(0, net))
        {
            Execute(new WriteOffArrearsCmd(id));
            return;
        }
        // Peace: repay the dearest debts from what is above a working reserve.
        double reserve = 20 + 3 * income;
        if (f.Loans.Count > 0 && c.Treasury > reserve)
        {
            Loan? dearest = null;
            foreach (var l in f.Loans) if (dearest == null || l.Rate > dearest.Rate) dearest = l;
            Execute(new RepayLoanCmd(id, dearest!.Id, Math.Min(dearest.Principal, c.Treasury - reserve)));
            return;
        }
        // Peace and money to spare: restore the coin, a step at a time.
        if (f.Coin < 1 && VoluntaryDebt(id) < 3 * income && DebtOf(id, LenderKind.Forced) <= 0)
        {
            double cost = RestoreCostNow(id);
            if (c.Treasury - cost > income && Rng.Chance(D.AiRestoreChance)) Execute(new ChangeCoinageCmd(id, false));
            return;
        }
        // Treasure far above the war chest goes in gifts, feasts and endowments.
        double chest = D.AiWarChestYears * 12 * income;
        if (c.Treasury > D.AiLargesseAbove * chest && chest > 0)
            Execute(new GrantLargesseCmd(id, Math.Floor((c.Treasury - chest) / 2)));
    }
}
