using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Pays off arrears of wages, pensions and soldiers' pay without paying them: those owed resent it, the men leave.</summary>
public sealed record WriteOffArrearsCmd(int Country) : FinanceCommand(Country);

/// <summary>
/// What a crown does when no one will lend (docs/research/crown_finance.md, 01_finance.json): the shortfall goes
/// unpaid, first the household, the pensions and the garrisons, then the army's pay; a crown that cannot pay its
/// interest suspends payment (a default). Arrears are remembered and paid from the first surplus, or written off at a
/// cost. Men whose pay is months behind lose heart, desert at rates that grow with the months owed, and abroad live
/// off the land. Also: the standing force each crown's budget carries (the start of a game, the AI's recruiting), and
/// the accessors the top bar, the alerts and the finance dialog explain their numbers with.
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ the standing force

    /// <summary>Upkeep of one more regiment now, as the AI reckons it.</summary>
    public double RegimentUpkeepNow(int c) => D.RegimentUpkeep * Math.Max(0.1, 1 + CountryMod(c, ModKeys.ArmyMaintenance));

    /// <summary>
    /// The regiments the crown's budget carries now (<see cref="AiMilitaryBudget"/>): in peace a share of what the
    /// ordinary charges leave, at war more from the treasury and cheap credit; capped by manpower and by the food the
    /// realm can spare. The AI recruits up to it and pays off men well above it; a new game starts every realm at it.
    /// One function, so that armies raised another way (lords' contingents, hired companies) can replace it.
    /// </summary>
    public int ArmyTarget(int c, bool? atWar = null) // atWar: the target as if at war or at peace (Counsel.cs)
    {
        var country = State.Countries[c];
        double upkeep = RegimentUpkeepNow(c);
        double budget = AiMilitaryBudget(country, atWar);
        int target = (int)(budget / upkeep);
        target = Math.Min(target, (int)(country.MaxManpower / D.RegimentSize * 1.2) + 1);
        target = Math.Min(target, (int)(RealmSupply(c) / D.RegimentSize));
        // A realm too poor to pay even one regiment keeps none (at war it stretches to three quarters of one).
        return Math.Max(budget >= ((atWar ?? AtWarAny(c)) ? 0.75 : 1.0) * upkeep ? 1 : 0, target);
    }

    /// <summary>
    /// Called by <see cref="NewGame"/> once the budgets are known: every realm starts with the standing force its budget
    /// carries (<see cref="ArmyTarget"/>; a war budget for realms at war), placed where the setup put its armies. Men
    /// the setup listed beyond it are simply never raised: they stay in the manpower pool and among the people.
    /// </summary>
    internal void SizeStartArmies()
    {
        foreach (var c in State.Countries)
        {
            if (!c.Alive) continue;
            int target = ArmyTarget(c.Id);
            var mine = State.Armies.Where(a => a.Owner == c.Id).OrderBy(a => a.Id).ToList();
            int left = target;
            foreach (var a in mine)
            {
                int keep = Math.Min(a.Regiments, left);
                left -= keep;
                if (keep <= 0) { RemoveArmy(a); continue; }
                a.Regiments = keep;
                a.Men = keep * D.RegimentSize;
                a.Morale = MaxMorale(a);
            }
            if (left > 0)
            {
                var first = State.Armies.FirstOrDefault(a => a.Owner == c.Id);
                if (first != null) { first.Regiments += left; first.Men = first.Regiments * D.RegimentSize; }
                else if (c.Capital >= 0) CreateArmy(c.Id, c.Capital, left, 1.0);
            }
            if (mine.Count > 0 && State.Armies.All(a => a.Owner != c.Id)) c.ArmyCounter = 0;
        }
        ArmiesChanged();
        foreach (var c in State.Countries) if (c.Alive) c.Finance.PayMen = MenUnderArms(c.Id);
    }

    /// <summary>
    /// Called by <see cref="NewGame"/> before the first budgets: the markets' warm-up already runs 1337's trade
    /// (Markets.cs, InitMarkets) but credits no money, so on the first day customs and tolls would read zero and every
    /// crown would look a quarter to a half poorer than it is a month later. Credit them from the warm-up's flows, so the
    /// start's budgets and armies answer the revenue the crowns actually have (the first market month replaces them).
    /// </summary>
    internal void StartTradeIncome()
    {
        var ms = State.Markets;
        if (!MarketsOn || ms == null) return;
        foreach (var c in State.Countries)
            if (c.Trade != null) { c.Trade.Customs = c.Trade.Tolls = 0; Array.Clear(c.Trade.CustomsByGood); }
        foreach (var f in ms.Flows)
        {
            int tr = TollReceiver(ms.List[f.From].Town);
            if (tr >= 0 && f.TollPaid > 0) TradeOf(tr).Tolls += f.TollPaid;
            if (f.FromCountry >= 0 && f.CustomsOut > 0) { var t = TradeOf(f.FromCountry); t.Customs += f.CustomsOut; t.CustomsByGood[f.Good] += f.CustomsOut; }
            if (f.ToCountry >= 0 && f.CustomsIn > 0) { var t = TradeOf(f.ToCountry); t.Customs += f.CustomsIn; t.CustomsByGood[f.Good] += f.CustomsIn; }
        }
    }

    /// <summary>
    /// Called by <see cref="NewGame"/> after the first budgets: the banking houses, what the realm's towns and
    /// propertied classes could lend, and the revenue lenders judge by, so credit is known from the first day.
    /// </summary>
    internal void InitFinance()
    {
        foreach (var c in State.Countries)
        {
            if (!c.Alive) continue;
            c.Finance.Revenue = Math.Max(0, c.LastIncome);
            if (c.Finance.Establishment <= 0) c.Finance.Establishment = Math.Max(0, c.LastIncome);
        }
        UpdateLenders();
    }

    // ------------------------------------------------------------------ arrears

    /// <summary>Wages, fees and pensions that can be left unpaid for a while: household and court, annuities, garrisons.</summary>
    public double HouseholdBill(int c) => CourtCost(c) + PatronageCost(c) + GarrisonCost(c);

    public double MenUnderArms(int c)
    {
        double m = 0;
        foreach (var a in State.Armies) if (a.Owner == c && !a.Removed) m += a.Men;
        return m;
    }

    /// <summary>Gold owed in wages, pensions and pay (the household's and the army's arrears together).</summary>
    public double ArrearsOwed(int c)
    {
        var f = State.Countries[c].Finance;
        return f.HouseholdArrears + f.PayArrears;
    }

    /// <summary>The crown owes wages, pensions or pay, or a loan it could neither repay nor renew. For alerts.</summary>
    public bool InArrears(int c)
    {
        if (c < 0 || c >= State.Countries.Count) return false;
        var f = State.Countries[c].Finance;
        if (f.HouseholdArrears > D.MinLoan || f.PayArrears > D.MinLoan) return true;
        foreach (var l in f.Loans) if (l.Arrears > 0) return true;
        return false;
    }

    /// <summary>The army's pay is behind (by more than a few gold).</summary>
    public bool TroopsUnpaid(int c) => c >= 0 && c < State.Countries.Count && State.Countries[c].Finance.PayArrears > D.MinLoan;

    // What unpaid men do is one rule for every army: crown troops are owed the crown's months, and hired companies
    // (armies by source) can answer MonthsUnpaid(army) from their own contract.

    /// <summary>Months of pay owed to an army's men (the crown's arrears of pay, as of the last monthly pass).</summary>
    public double MonthsUnpaid(Army a) => State.Countries[a.Owner].Finance.MonthsUnpaid;

    /// <summary>Months of pay owed beyond the normal delay, up to the months at which the effects stop growing.</summary>
    public double UnpaidMonthsBeyondGrace(double months) =>
        Math.Clamp(months - D.UnpaidGraceMonths, 0, Math.Max(0, D.UnpaidMonthsMax - D.UnpaidGraceMonths));

    /// <summary>The crown's troops: months owed beyond the grace (for the country-wide morale modifier).</summary>
    public double UnpaidMonthsBeyondGrace(int c) => UnpaidMonthsBeyondGrace(State.Countries[c].Finance.MonthsUnpaid);

    /// <summary>Extra desertion a month of an army's men for the pay owed them (Campaign.cs: attrition).</summary>
    public double UnpaidDesertion(Army a) => D.UnpaidDesertion * UnpaidMonthsBeyondGrace(MonthsUnpaid(a));

    /// <summary>Army morale modifier for the pay owed (negative; crown troops get it as a country modifier).</summary>
    public double UnpaidMorale(Army a) => D.UnpaidMorale * UnpaidMonthsBeyondGrace(MonthsUnpaid(a));

    /// <summary>Whether unpaid men of this army take what they are owed from the land where they stand: abroad, or a company anywhere.</summary>
    public bool PlundersWhenUnpaid(Army a)
    {
        var ps = State.Provinces[a.Location];
        return ps.Owner >= 0 && (ps.Owner != a.Owner || IsCompany(a));
    }

    /// <summary>Loans falling due within the given days (or overdue), soonest first. For the "loan falling due" alert.</summary>
    public List<Loan> LoansDueWithin(int c, int days)
    {
        var list = new List<Loan>();
        if (c < 0 || c >= State.Countries.Count) return list;
        foreach (var l in State.Countries[c].Finance.Loans)
            if (l.Due <= State.Day + days) list.Add(l);
        list.Sort((a, b) => a.Due != b.Due ? a.Due.CompareTo(b.Due) : a.Id.CompareTo(b.Id));
        return list;
    }

    /// <summary>Men who left since the last pass forfeit their share of the pay owed; then the months owed are reckoned again.</summary>
    void ReckonPay(Country c)
    {
        var f = c.Finance;
        double men = MenUnderArms(c.Id);
        if (f.PayArrears > 0)
        {
            if (men <= 0) f.PayArrears = 0;
            else if (f.PayMen > men) f.PayArrears *= men / f.PayMen;
        }
        f.PayMen = men;
    }

    void UpdateMonthsUnpaid(Country c)
    {
        var f = c.Finance;
        double bill = ArmyUpkeep(c.Id);
        f.MonthsUnpaid = f.PayArrears > 0 && bill > 0 ? f.PayArrears / bill : 0;
    }

    /// <summary>
    /// What no lender would cover this month goes unpaid: the household, pensions and garrisons first (up to their
    /// cap), then the army's pay; if that is not enough the crown cannot pay its interest and suspends payment.
    /// </summary>
    void LeaveUnpaid(Country c, double amount)
    {
        var f = c.Finance;
        bool wasInArrears = f.HouseholdArrears > D.MinLoan || f.PayArrears > D.MinLoan;
        double bill = HouseholdBill(c.Id);
        double room = Math.Max(0, D.HouseholdArrearsMonths * bill - f.HouseholdArrears);
        double h = Math.Min(amount, Math.Min(bill, room));
        f.HouseholdArrears += h;
        amount -= h;
        double pay = Math.Min(amount, ArmyUpkeep(c.Id));
        f.PayArrears += pay;
        amount -= pay;
        if (amount > 0.001)
        {
            double interest = MonthlyInterest(c.Id);
            if (interest > 0 && amount >= D.SuspendShare * interest)
            {
                WriteOff(c.Id, fallen: false, suspended: true);
                return;
            }
            // Officials' fees and part of the interest paid late.
            f.HouseholdArrears += amount;
            if (interest > 0) f.DefaultMemory += D.ArrearsMemory * Math.Min(1, amount / interest);
        }
        bool nowInArrears = f.HouseholdArrears > D.MinLoan || f.PayArrears > D.MinLoan;
        string what = f.PayArrears > D.MinLoan
            ? $"the household, pensions and garrisons are owed {f.HouseholdArrears:F0} gold and the soldiers {f.PayArrears:F0}"
            : $"the household, pensions and garrisons are owed {f.HouseholdArrears:F0} gold";
        if (!wasInArrears && nowInArrears)
            FinanceNews(c.Id, "arrears", Importance.Notable, MessageKind.Bad,
                $"{c.Name} can borrow no more and its wages go unpaid: {what}.", "finance.arrears");
        else if (nowInArrears)
            FinanceNews(c.Id, "arrears", Importance.Trivial, MessageKind.Bad, $"Wages unpaid again this month: {what}.", "finance.arrears");
    }

    /// <summary>Arrears are a first charge on any gold in the treasury: the soldiers first, then the household.</summary>
    void PayArrearsFromTreasury(Country c)
    {
        var f = c.Finance;
        if (c.Treasury <= 0) return;
        double pay = Math.Min(c.Treasury, f.PayArrears);
        f.PayArrears -= pay;
        PayArmies(c.Id, MoneyCause.ArrearsPaid, pay); // the ledger (MoneyLedgerBooks.cs): to the men where they stand; off, as before
        double h = Math.Min(c.Treasury, f.HouseholdArrears);
        f.HouseholdArrears -= h;
        Pay(Holder.Crown(c.Id), CapitalMarket(c.Id), MoneyCause.ArrearsPaid, h); // the ledger (MoneyLedger*.cs): off, as before
        if (f.PayArrears < 0.01) f.PayArrears = 0;
        if (f.HouseholdArrears < 0.01) f.HouseholdArrears = 0;
        if (pay + h > 0.01 && f.PayArrears == 0 && f.HouseholdArrears == 0)
            FinanceNews(c.Id, "arrears", Importance.Minor, MessageKind.Good, $"{c.Name} has paid its arrears of wages and pay.", "finance.arrears");
    }

    /// <summary>A hired company (armies by source, Musters.cs).</summary>
    public bool IsCompany(Army a) => IsCompanyArmy(a);

    /// <summary>
    /// Called daily for each army (Campaign.cs): men whose pay is months behind, abroad or in a company, take it from
    /// the land where they stand; what they take counts against the pay owed them.
    /// </summary>
    void UnpaidPlunder(Army a)
    {
        var f = State.Countries[a.Owner].Finance;
        double months = MonthsUnpaid(a);
        if (months <= D.UnpaidGraceMonths || a.Men <= 0 || f.PayArrears <= 0 || !PlundersWhenUnpaid(a)) return;
        var ps = State.Provinces[a.Location];
        if (ps.Pops.Count == 0) return;
        double severity = UnpaidMonthsBeyondGrace(months) / Math.Max(1, D.UnpaidMonthsMax - D.UnpaidGraceMonths);
        double pop = TotalPop(a.Location);
        double strength = Math.Min(1.5, a.Men / Math.Max(1, pop * 1000 * D.DevastationRaidMenPerHead));
        double before = ps.Devastation;
        AddDevastation(ps, D.UnpaidPlunder / 30 * strength * severity);
        double taken = (ps.Devastation - before) * pop * D.PlunderPerPop;
        f.PayArrears = Math.Max(0, f.PayArrears - taken);
        CampaignStats.Plunder += taken;
    }

    public string? CannotWriteOffArrears(int c) =>
        ArrearsOwed(c) < D.MinLoan ? "Nothing is owed in wages or pay" : null;

    CommandResult DoWriteOffArrears(int c)
    {
        var why = CannotWriteOffArrears(c);
        if (why != null) return CommandResult.Fail(why);
        var country = State.Countries[c];
        var f = country.Finance;
        double h = f.HouseholdArrears, p = f.PayArrears;
        // Those who lose wages and pensions resent it as they would a resumption of grants.
        if (h > 0) f.Retrenchment += Math.Min(1.5, h / (12 * Math.Max(1, HouseholdBill(c))));
        // Men owed pay leave, the more the longer they waited; those who stay are sullen.
        double share = p > 0 ? Math.Min(D.WriteOffMenMax, D.WriteOffMenPerMonth * f.MonthsUnpaid) : 0;
        double left = 0;
        if (share > 0)
            foreach (var a in State.Armies)
            {
                if (a.Owner != c || a.Removed) continue;
                double go = a.Men * share;
                a.Men -= go;
                a.Morale *= 0.5;
                left += go;
            }
        country.Stragglers += left;
        f.DefaultMemory += D.WriteOffMemory * (h + p) / AnnualRevenue(c);
        f.ArrearsWrittenOff += h + p;
        f.HouseholdArrears = f.PayArrears = f.MonthsUnpaid = 0;
        State.Finance.WriteOffs++;
        if (left > 0) ArmiesChanged();
        FinanceNews(c, "arrears", Importance.Notable, MessageKind.Bad,
            $"{country.Name} writes off {h + p:F0} gold of arrears" + (left >= 1 ? $": {left:F0} unpaid men go home." : "."));
        FinanceChanged();
        return CommandResult.Done($"Wrote off {h + p:F0} gold of arrears." + (left >= 1 ? $" {left:F0} men left the army." : ""));
    }

    // ------------------------------------------------------------------ the lords

    /// <summary>Share of the household's arrears cap reached (0..1): how far fees and pensions are behind.</summary>
    double HouseholdArrearsShare(int c)
    {
        var f = State.Countries[c].Finance;
        if (f.HouseholdArrears <= 0) return 0;
        double bill = Establishment(c) * (D.CourtShare + D.PatronageShare);
        return Math.Min(1, f.HouseholdArrears / Math.Max(1, D.HouseholdArrearsMonths * bill));
    }

    /// <summary>Share of what the propertied classes can lend that the crown has forced from them (0..1).</summary>
    double ForcedShare(int c)
    {
        var f = State.Countries[c].Finance;
        if (f.ForcedCapacity <= 0) return 0;
        double forced = DebtOf(c, LenderKind.Forced);
        return forced > 0 ? Math.Min(1, forced / f.ForcedCapacity) : 0;
    }

    /// <summary>Lords whose fees and pensions go unpaid, and who are made to lend, think less of the crown (realm loyalty term).</summary>
    [RealmHook(RealmHookKind.Loyalty, order: 20)]
    double FinanceLoyalty(Lord l, Breakdown? b)
    {
        if (l.Realm < 0 || l.Realm >= State.Countries.Count) return 0;
        double v = 0;
        double h = HouseholdArrearsShare(l.Realm);
        if (h > 0 && D.HouseholdArrearsLoyalty != 0)
        {
            v += D.HouseholdArrearsLoyalty * h;
            b?.Add("The crown's fees and pensions are unpaid", D.HouseholdArrearsLoyalty * h);
        }
        double f = ForcedShare(l.Realm);
        if (f > 0 && D.ForcedLoanLoyalty != 0)
        {
            v += D.ForcedLoanLoyalty * f;
            b?.Add("Forced loans taken from the lords", D.ForcedLoanLoyalty * f);
        }
        return v;
    }

    // ------------------------------------------------------------------ news

    /// <summary>
    /// Finance news: a message for the player (repeats of the same topic collapse into one line) and a chronicle
    /// entry of the given kind for any realm, so the annals of every crown can tell its debts. Routine AI lines
    /// (trivial) are not recorded.
    /// </summary>
    void FinanceNews(int c, string kind, byte importance, MessageKind mk, string text, string? topic = null)
    {
        if (IsPlayer(c) || importance >= Importance.Major)
        {
            if (topic != null) PostRepeating(mk, text, topic, c); else Post(mk, text, c);
            ChronicleTag(kind, importance);
        }
        else if (importance > Importance.Trivial)
            Record(kind, importance, text, new[] { c }, tone: (sbyte)(mk is MessageKind.Good ? 1 : mk is MessageKind.Bad or MessageKind.Major ? -1 : 0));
    }

    // ------------------------------------------------------------------ explanations

    /// <summary>Army upkeep with a line per army and the modifiers to it named.</summary>
    double ArmyUpkeepLines(int c, Breakdown b)
    {
        var mod = new Breakdown();
        double m = CountryMod(c, ModKeys.ArmyMaintenance, mod);
        double factor = Math.Max(0, 1 + m);
        double total = 0;
        int regs = 0, armies = 0;
        foreach (var a in State.Armies)
        {
            if (a.Owner != c) continue;
            double v = ArmiesOn ? ArmyPay(a) : a.Regiments * D.RegimentUpkeep; // armies by source (Musters.cs): pay by the army's men and source
            regs += a.Regiments;
            armies++;
            total += v;
            if (armies <= 12) b.Add(ArmiesOn ? $"{a.Name}: {ArmySourceLine(a)}" : $"{a.Name}: {a.Regiments} {(a.Regiments == 1 ? "regiment" : "regiments")} × {Breakdown.Num(D.RegimentUpkeep, 2)}", v);
        }
        if (armies > 12) b.Add($"{armies - 12} other armies", total - b.Lines.Where(l => l.Kind == Breakdown.Kind.Add).Sum(l => l.Value));
        if (armies == 0) b.Note("No regiments under arms");
        foreach (var l in mod.Lines) if (l.Kind == Breakdown.Kind.Percent) b.Pct(l.Label, l.Value);
        b.Note(ArmiesOn ? "Each army is paid by its source and its men (common/armies): arrayed men and the household by the crown, a lord's men only when the crown pays them, a company its price"
            : $"{Breakdown.Num(D.RegimentUpkeep, 2)} gold a month per regiment of {D.RegimentSize:N0} men (research: arrayed foot about 7)");
        return total * factor;
    }

    /// <summary>One army's monthly upkeep, with the modifiers named.</summary>
    public double ArmyUpkeepOf(Army a, Breakdown? b = null)
    {
        var mod = b != null ? new Breakdown() : null;
        double m = CountryMod(a.Owner, ModKeys.ArmyMaintenance, mod);
        double v = ArmiesOn ? ArmyPay(a) : a.Regiments * D.RegimentUpkeep; // armies by source (Musters.cs)
        b?.Base(ArmiesOn ? ArmySourceLine(a) : $"{a.Regiments} {(a.Regiments == 1 ? "regiment" : "regiments")} × {Breakdown.Num(D.RegimentUpkeep, 2)}", v);
        if (mod != null) foreach (var l in mod.Lines) if (l.Kind == Breakdown.Kind.Percent) b!.Pct(l.Label, l.Value);
        return v * Math.Max(0, 1 + m);
    }

    /// <summary>The realm's manpower by class, with each modifier's effect, and what is occupied.</summary>
    double ManpowerLines(int c, Breakdown b)
    {
        var byClass = new double[Data.PopClasses.Count];
        double total = 0, raw = 0;
        int occupied = 0;
        var mods = new Dictionary<string, double>();
        foreach (int p in ProvincesOf(c))
        {
            var ps = State.Provinces[p];
            if (ps.Controller != ps.Owner) { occupied++; continue; }
            double men = 0, age = FamilyManpowerFactor(p); // family (Family.cs): the men of fighting age against the start's share; 1 off
            foreach (var g in ps.Pops)
            {
                double v = g.Size * ClassOf(g).Manpower * D.ManpowerPerPop * age;
                byClass[g.Class] += v;
                men += v;
            }
            var pb = new Breakdown();
            double m = ProvinceMod(p, ModKeys.Manpower, pb);
            foreach (var l in pb.Lines)
                if (l.Kind == Breakdown.Kind.Percent) mods[l.Label] = mods.GetValueOrDefault(l.Label) + l.Value * men;
            raw += men;
            total += Math.Max(0, men * (1 + m));
        }
        for (int i = 0; i < byClass.Length; i++)
            if (byClass[i] > 0) b.Add($"{Data.PopClasses[i].Name} ({Breakdown.Num(Data.PopClasses[i].Manpower * D.ManpowerPerPop, 0)} men per 1,000)", byClass[i]);
        foreach (var (label, men) in mods.OrderByDescending(x => Math.Abs(x.Value)))
            if (Math.Abs(men) >= 0.5) b.Add(label, men);
        double rest = total - raw - mods.Values.Sum();
        if (Math.Abs(rest) >= 0.5) b.Add("Floors (no province gives less than none)", rest);
        if (occupied > 0) b.Note($"{occupied} occupied {(occupied == 1 ? "province gives" : "provinces give")} no recruits");
        var country = State.Countries[c];
        b.Note($"Available now: {country.Manpower:N0}; refills {country.MaxManpower / Math.Max(1, D.ManpowerRecoveryMonths):N0} a month (all of it in {D.ManpowerRecoveryMonths} months)");
        if (country.Stragglers >= 1) b.Note($"{country.Stragglers:N0} deserters and invalids on their way home rejoin it over a few months");
        double men2 = MenUnderArms(c);
        if (men2 > 0) b.Note($"Under arms: {men2:N0}");
        return total;
    }

    /// <summary>Net of the last full month (income less expenses as charged on the first of the month).</summary>
    public double LastNet(int c) => State.Countries[c].LastIncome - State.Countries[c].LastExpenses;

    /// <summary>
    /// Months the treasury lasts at last month's balance (infinity when the crown runs a surplus), with what follows:
    /// credit, forced loans, then arrears.
    /// </summary>
    public double MonthsOfTreasury(int c, Breakdown? b = null)
    {
        var country = State.Countries[c];
        double net = LastNet(c);
        b?.Base("Treasury", country.Treasury);
        b?.Note($"Last month: income {Breakdown.Num(country.LastIncome, 1)}, expenses {Breakdown.Num(country.LastExpenses, 1)}, balance {Breakdown.Signed(net, 1)}");
        if (net >= 0)
        {
            b?.Note("The crown takes in more than it spends: the treasury is not running down");
            return double.PositiveInfinity;
        }
        double months = Math.Max(0, country.Treasury) / -net;
        if (b != null)
        {
            double credit = Math.Max(0, CreditAvailable(c, D.MaxRate));
            double forced = Math.Max(0, country.Finance.ForcedCapacity - DebtOf(c, LenderKind.Forced));
            b.Note($"Then willing lenders: {Breakdown.Num(credit, 0)} gold ({Breakdown.Num(credit / -net, 1)} months more)");
            b.Note($"Then forced loans: {Breakdown.Num(forced, 0)} gold ({Breakdown.Num(forced / -net, 1)} months more)");
            b.Note("Then wages go unpaid: the household first, then the army");
        }
        return months;
    }

    /// <summary>Army upkeep as a share of last month's income, with the lines that make it.</summary>
    public double UpkeepShare(int c, Breakdown? b = null)
    {
        var country = State.Countries[c];
        double income = Math.Max(0, country.LastIncome);
        double upkeep = ArmyUpkeep(c);
        if (b != null)
        {
            b.Base("Army upkeep a month", upkeep);
            b.Note($"Income last month: {Breakdown.Num(income, 1)}");
            b.Note($"Ordinary charges (household, court, annuities, administration, garrisons): {Breakdown.Num(OrdinaryCosts(c), 1)} " +
                   $"({Breakdown.Num(100 * OrdinaryCosts(c) / Math.Max(0.01, income), 0)}% of income)");
            double interest = MonthlyInterest(c);
            if (interest > 0) b.Note($"Interest: {Breakdown.Num(interest, 1)} ({Breakdown.Num(100 * interest / Math.Max(0.01, income), 0)}% of income)");
            b.Note($"What the budget carries: {ArmyTarget(c)} regiments");
        }
        return income > 0 ? upkeep / income : upkeep > 0 ? double.PositiveInfinity : 0;
    }

    /// <summary>The rate the cheapest willing lender asks now, with its reasons; NaN when none will lend.</summary>
    public double LoanRateOffered(int c, Breakdown? b = null)
    {
        CreditOffer? best = null;
        foreach (var o in CreditOffers(c, breakdowns: b != null))
        {
            if (o.Refusal != null || o.Available <= D.MinLoan || o.Lender == LenderKind.Forced) continue;
            if (best == null || o.Rate < best.Rate) best = o;
        }
        if (best == null) { b?.Note("No willing lender: only forced loans"); return double.NaN; }
        if (b != null)
        {
            b.Note($"{best.Name}, up to {Breakdown.Num(best.Available, 0)} gold for {best.TermMonths} months");
            foreach (var l in best.RateBreakdown.Lines) b.Lines.Add(l);
        }
        return best.Rate;
    }
}
