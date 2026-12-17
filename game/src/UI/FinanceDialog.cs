using System.Text;
using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The treasury: the monthly budget line by line, debts with repayment, what each lender offers and why, the
/// coinage, the household and largesse, and repudiation. Every number has its breakdown in a tooltip.
/// </summary>
public static class FinanceDialog
{
    static Hud Hud => Main.I.Hud;

    [UiModule]
    static void Register(UiRegistry r)
    {
        r.Panel(new PanelSpec { Id = "finance", Title = "Treasury", Dock = Dock.Modal, Order = 100, Open = _ => Open() });
        r.Alerts(new AlertSource { Id = "finance", Label = "Crown finance: arrears, credit, bankruptcy", Collect = Alerts });
    }

    /// <summary>Wages or pay in arrears; no willing lender left; a default, or debts close to the ceiling where payment stops.</summary>
    static IEnumerable<Alert> Alerts(Simulation sim, int c)
    {
        var country = sim.C(c);
        var f = country.Finance;
        var jump = UiTarget.OpenPanel("finance");
        if (sim.InArrears(c))
        {
            bool soldiers = sim.TroopsUnpaid(c);
            yield return new Alert(soldiers
                    ? $"Pay {Ui.F(f.MonthsUnpaid, 1)} months in arrears: {Ui.F(sim.ArrearsOwed(c), 0)} gold owed"
                    : $"Wages and pensions in arrears: {Ui.F(sim.ArrearsOwed(c), 0)} gold owed",
                soldiers && sim.UnpaidMonthsBeyondGrace(c) > 0 ? Severity.Urgent : Severity.Warning)
            {
                Key = soldiers ? "finance:pay" : "finance:arrears", Jump = jump, PauseByDefault = soldiers,
                Tip = ArrearsSummary(sim, c) + "\n\nUnpaid men lose heart, desert and, abroad, plunder. Arrears are paid from the first surplus, or written off at a cost.",
            };
        }
        double limit = sim.CreditLimit(c), used = sim.VoluntaryDebt(c);
        if (used > sim.D.MinLoan && limit - used <= sim.D.MinLoan)
        {
            var lb = new Breakdown();
            sim.CreditLimit(c, lb);
            yield return new Alert($"Credit exhausted: {Ui.F(used, 0)} gold owed to willing lenders", Severity.Warning)
            {
                Key = "finance:credit", Jump = jump,
                Tip = lb.Format("Credit limit", limit, 0, " gold") + "\n\nNext: forced loans from the propertied classes, then wages go unpaid.",
            };
        }
        bool defaulted = f.LastDefaultDay >= 0 && sim.State.Day - f.LastDefaultDay <= 90;
        double debt = sim.TotalDebt(c), ceiling = sim.DebtCeiling(c);
        if (defaulted || (debt > sim.D.MinLoan && debt >= 0.9 * ceiling))
            yield return new Alert(defaulted ? "The crown has defaulted on its debts" : $"Near bankruptcy: debts {Ui.F(debt, 0)} of the {Ui.F(ceiling, 0)} it can service",
                Severity.Urgent)
            {
                Key = defaulted ? $"finance:default:{f.LastDefaultDay}" : "finance:ceiling", Jump = jump, PauseByDefault = !defaulted,
                Tip = defaulted
                    ? "The lenders were not paid. Credit is closed for years and dearer after; only forced loans remain."
                    : $"Above {Ui.F(ceiling, 0)} gold ({Ui.F(sim.D.DebtCeilingYears, 0)} years of revenue and the forced loans) the crown cannot pay its interest and suspends payment: a default.",
            };
    }

    /// <summary>For the top bar's army tooltip: armies, their upkeep line by line, its share of income.</summary>
    public static string ArmyTooltip(Simulation sim, int c)
    {
        int n = sim.ArmiesOf(c).Count();
        var b = new Breakdown();
        double upkeep = sim.ArmyUpkeep(c, b);
        return $"{n} {(n == 1 ? "army" : "armies")}, {Ui.Pct(sim.UpkeepShare(c))} of last month's income.\n\n" + b.Format("Upkeep a month", upkeep) +
               "\n\nRecruit in a province you own (select it on the map).";
    }

    /// <summary>For the top bar's manpower tooltip: the most men the realm can raise, by class and modifier.</summary>
    public static string ManpowerTooltip(Simulation sim, int c)
    {
        var b = new Breakdown();
        double max = sim.CountryMaxManpower(c, b);
        return "Men available to recruit and reinforce.\n\n" + b.Format("Most men the realm can raise", max, 0);
    }

    /// <summary>Tooltip of the top bar's gold: the full budget, debts, credit and coinage.</summary>
    public static string BudgetTooltip(Simulation sim, int c)
    {
        var country = sim.C(c);
        var inc = new Breakdown();
        double income = sim.CountryIncome(c, inc);
        var exp = new Breakdown();
        double expenses = sim.CountryExpenses(c, exp);
        var sb = new StringBuilder();
        sb.Append($"Treasury: {Ui.F(country.Treasury, 0)} gold\n");
        sb.Append(NetLine(sim, c)).Append("\n\n");
        sb.Append(inc.Format("Monthly income (as of today)", income)).Append("\n\n");
        sb.Append(exp.Format("Monthly expenses (as of today)", expenses)).Append("\n\n");
        sb.Append(DebtSummary(sim, c)).Append('\n');
        if (sim.InArrears(c)) sb.Append(ArrearsSummary(sim, c)).Append('\n');
        sb.Append(CreditLine(sim, c)).Append('\n');
        sb.Append(CoinSummary(sim, c)).Append("\n\nClick for the treasury: loans, coinage, household.");
        return sb.ToString();
    }

    /// <summary>The balance of the last full month (income less expenses as charged on the 1st): the top bar's figure.</summary>
    static string NetLine(Simulation sim, int c)
    {
        var country = sim.C(c);
        return $"Last month: income {Ui.F(country.LastIncome, 1)}, expenses {Ui.F(country.LastExpenses, 1)}, balance {Ui.Signed(sim.LastNet(c), 1)}";
    }

    /// <summary>The cheapest willing lender, or why none will lend.</summary>
    public static string CreditLine(Simulation sim, int c)
    {
        var b = new Breakdown();
        double rate = sim.LoanRateOffered(c, b);
        if (!double.IsNaN(rate)) return $"Credit: {b.Lines[0].Label} at {Ui.F(rate * 100, 1)}% a year";
        var refusal = sim.CreditOffers(c).Where(o => o.Lender != LenderKind.Forced).Select(o => o.Refusal).FirstOrDefault(r => r != null);
        return $"Credit: no willing lender{(refusal != null ? $" ({refusal})" : "")}; only forced loans";
    }

    public static string ArrearsSummary(Simulation sim, int c)
    {
        var f = sim.C(c).Finance;
        var sb = new StringBuilder($"Arrears: {Ui.F(sim.ArrearsOwed(c), 0)} gold");
        if (f.HouseholdArrears > 0) sb.Append($"\n  household, pensions and garrisons: {Ui.F(f.HouseholdArrears, 0)}");
        if (f.PayArrears > 0) sb.Append($"\n  soldiers' pay: {Ui.F(f.PayArrears, 0)} ({Ui.F(f.MonthsUnpaid, 1)} months)");
        return sb.ToString();
    }

    public static string DebtSummary(Simulation sim, int c)
    {
        var f = sim.C(c).Finance;
        if (f.Loans.Count == 0) return "Debts: none";
        double debt = sim.TotalDebt(c);
        var sb = new StringBuilder($"Debts: {Ui.F(debt, 0)} gold ({Ui.F(debt / Math.Max(1, 12 * sim.CreditRevenue(c)), 2)} years of revenue), interest {Ui.F(sim.MonthlyInterest(c), 2)} a month");
        foreach (var l in f.Loans)
            sb.Append($"\n  {sim.LenderName(l)}: {Ui.F(l.Principal, 0)} at {Ui.F(l.Rate * 100, 1)}%, due {new Date(l.Due).ToShort()}{(l.Arrears > 0 ? $" (in arrears ×{l.Arrears})" : "")}");
        return sb.ToString();
    }

    public static string CoinSummary(Simulation sim, int c)
    {
        var f = sim.C(c).Finance;
        if (f.Coin >= 1 && f.Prices == 1 && f.Rents == 1) return "Coinage: sound";
        return $"Coinage: {Ui.F(f.Coin * 100, 0)}% silver; prices ×{Ui.F(f.Prices, 2)}; rents worth {Ui.F(sim.RealRents(c) * 100, 0)}% of their old value";
    }

    // ------------------------------------------------------------------ dialog

    public static void Open()
    {
        int c = Main.I.Player;
        if (c < 0) return;
        var body = Ui.Column(6);
        // Room for the scrollbar on the right, so the header's figure is not clipped by it.
        var margin = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        margin.AddThemeConstantOverride("margin_right", 16);
        margin.AddChild(body);
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(700, Math.Min(640, (int)(Main.I.GetViewport().GetVisibleRect().Size.Y - 140))),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        scroll.AddChild(margin);
        var frame = new PanelContainer { CustomMinimumSize = new Vector2(720, 0) };
        frame.AddChild(Ui.Column(8, scroll, Ui.Row(8, Ui.Spacer(), Ui.Btn("Close", Hud.CloseModal))));
        Build(body, c);
        Hud.OpenModal(frame);
    }

    static void Do(VBoxContainer body, int c, Command cmd)
    {
        var r = Main.I.Do(cmd);
        if (r.Ok && r.Text.Length > 0) Hud.Toast(r.Text);
        Build(body, c);
    }

    static Label Line(string label, double value, string tip, Color? color = null) =>
        Ui.Text($"{label}: {Ui.F(value, 2)}", 13, color, tip);

    static void Build(VBoxContainer body, int c)
    {
        Ui.Clear(body);
        var sim = Main.I.Sim;
        var country = sim.C(c);
        var f = country.Finance;
        const int W = 680;

        var inc = new Breakdown();
        double income = sim.CountryIncome(c, inc);
        var exp = new Breakdown();
        double expenses = sim.CountryExpenses(c, exp);
        double net = sim.LastNet(c);
        body.AddChild(Ui.Row(8, Ui.Header($"Treasury of {country.Name}"), Ui.Spacer(),
            Ui.Text($"{Ui.F(country.Treasury, 0)} gold  ({Ui.Signed(net, 2)} last month)", 15,
                net >= 0 ? Ui.Good : Ui.Bad, BudgetTooltip(sim, c))));

        // ---- how long the money lasts
        var mb = new Breakdown();
        double months = sim.MonthsOfTreasury(c, mb);
        var ub = new Breakdown();
        double share = sim.UpkeepShare(c, ub);
        body.AddChild(Ui.Row(16,
            Ui.Text(double.IsPositiveInfinity(months) ? "The treasury is not running down" : $"The treasury lasts {Ui.F(months, 1)} months at last month's balance", 13,
                months < 6 ? Ui.Bad : null, mb.Format("Treasury", country.Treasury, 0, " gold")),
            Ui.Spacer(),
            Ui.Text($"Army upkeep: {(double.IsFinite(share) ? Ui.Pct(share) : "all")} of income", 13, share > 0.5 ? Ui.Bad : null,
                ub.Format("Army upkeep", sim.ArmyUpkeep(c)))));

        // ---- budget
        body.AddChild(Section("Monthly budget (as of today)"));
        var cols = Ui.Row(30);
        var left = Ui.Column(2);
        var right = Ui.Column(2);
        cols.AddChild(left);
        cols.AddChild(right);
        left.AddChild(Line("Income", income, inc.Format("Monthly income", income), Ui.Good));
        double ordinary = sim.OrdinaryCosts(c);
        left.AddChild(Ui.Text($"Ordinary charges: {Ui.F(ordinary, 2)} ({Ui.F(100 * ordinary / Math.Max(0.01, income), 0)}% of income)", 13, null,
            "Household and court, fees and annuities, administration and garrisons.\nResearch: English ordinary charges ran at 77-93% of ordinary revenue in the 1420s-30s."));
        double est = sim.Establishment(c);
        left.AddChild(Ui.Text($"Establishment: {Ui.F(est, 2)} a month", 13, Ui.Dim,
            "The revenue the household, court and annuities have grown to fit: a slow average of income.\n" +
            $"It rises within about {Ui.F(sim.D.EstablishmentRiseMonths / 12, 0)} years of richer revenue and falls only over about {Ui.F(sim.D.EstablishmentFallMonths / 12, 0)}."));
        Cost(right, "Household and court", b => sim.CourtCost(c, b));
        Cost(right, "Fees, annuities and gifts", b => sim.PatronageCost(c, b));
        Cost(right, "Administration", b => sim.AdministrationCost(c, b));
        Cost(right, "Garrisons", b => sim.GarrisonCost(c, b));
        Cost(right, "Army", b => sim.ArmyUpkeep(c, b));
        var ib = new Breakdown();
        double interest = sim.MonthlyInterest(c, ib);
        right.AddChild(Line("Interest", interest, ib.Lines.Count > 0 ? ib.Format("Interest", interest) : "No debts."));
        right.AddChild(Line("All expenses", expenses, exp.Format("Monthly expenses", expenses), Ui.Bad));
        body.AddChild(cols);

        // ---- debts
        double debt = sim.TotalDebt(c);
        body.AddChild(Section(f.Loans.Count == 0 ? "Debts: none" :
            $"Debts: {Ui.F(debt, 0)} gold, {Ui.F(debt / Math.Max(1, 12 * sim.CreditRevenue(c)), 2)} years of revenue, {Ui.F(interest, 2)} a month in interest"));
        // By lender: what is owed each and what it costs a month.
        if (f.Loans.Count > 1)
            foreach (var g in f.Loans.GroupBy(l => sim.LenderName(l)).OrderByDescending(g => g.Sum(l => l.Principal)))
                body.AddChild(Ui.Text($"{g.Key}: {Ui.F(g.Sum(l => l.Principal), 0)} gold, {Ui.F(g.Sum(l => l.Principal * l.Rate / 12), 2)} a month", 12, Ui.Dim));
        var lb = new Breakdown();
        double limit = sim.CreditLimit(c, lb);
        double voluntary = sim.VoluntaryDebt(c);
        body.AddChild(Ui.Text($"Credit limit with willing lenders: {Ui.F(limit, 0)} gold, of which {Ui.F(voluntary, 0)} used. " +
                              $"Forced loans: {Ui.F(sim.DebtOf(c, LenderKind.Forced), 0)} of {Ui.F(f.ForcedCapacity, 0)}.", 13,
            voluntary >= limit ? Ui.Bad : null,
            lb.Format("Credit limit", limit, 0, " gold") +
            $"\n\nAbove {Ui.F(sim.DebtCeiling(c), 0)} gold in all ({Ui.F(sim.D.DebtCeilingYears, 0)} years of revenue and the forced loans) the crown cannot pay its interest and suspends payment."));
        foreach (var l in f.Loans)
        {
            var loan = l;
            double pay = Math.Min(loan.Principal, Math.Max(0, Math.Floor(country.Treasury)));
            var row = Ui.Row(8,
                Ui.Text($"{sim.LenderName(loan)}", 13, null, $"Opened {new Date(loan.Taken).ToShort()}. Interest is paid monthly; at the due date the crown repays if it can spare the gold (keeping a month of expenses), else the lender renews at the current rate, else the loan falls into arrears (+{sim.D.ArrearsPenalty * 100:F0} points, and lenders remember)."),
                Ui.Spacer(),
                Ui.Text($"{Ui.F(loan.Principal, 0)} at {Ui.F(loan.Rate * 100, 1)}%  ({Ui.F(loan.Principal * loan.Rate / 12, 2)}/month)  due {new Date(loan.Due).ToShort()}" +
                        (loan.Arrears > 0 ? $"  in arrears ×{loan.Arrears}" : ""), 13, loan.Arrears > 0 ? Ui.Bad : null),
                Ui.Btn(pay >= loan.Principal ? "Repay" : $"Repay {Ui.F(pay, 0)}", () => Do(body, c, new RepayLoanCmd(c, loan.Id, pay)),
                    "Repay now from the treasury. A record of repaid loans lowers future rates.", pay < 1));
            body.AddChild(row);
        }

        // ---- arrears
        if (sim.ArrearsOwed(c) > 0)
        {
            body.AddChild(Section($"Arrears: {Ui.F(sim.ArrearsOwed(c), 0)} gold unpaid"));
            string arrearsTip = "When no one will lend, wages go unpaid: the household, pensions and garrisons first (up to " +
                                $"{Ui.F(sim.D.HouseholdArrearsMonths, 0)} months of their bill), then the army's pay. Arrears are paid from the first surplus.\n" +
                                $"Unpaid men lose heart and desert ({Ui.F(sim.D.UnpaidDesertion * 100, 0)}% a month more for each month owed beyond " +
                                $"{Ui.F(sim.D.UnpaidGraceMonths, 0)}); abroad they plunder where they stand. Unpaid pensions anger the nobles, clergy and lords.";
            if (f.HouseholdArrears > 0)
                body.AddChild(Ui.Text($"Household, pensions and garrisons: {Ui.F(f.HouseholdArrears, 0)} gold", 13, Ui.Bad, arrearsTip));
            if (f.PayArrears > 0)
                body.AddChild(Ui.Text($"Soldiers' pay: {Ui.F(f.PayArrears, 0)} gold, {Ui.F(f.MonthsUnpaid, 1)} months behind" +
                                      (sim.UnpaidMonthsBeyondGrace(c) > 0 ? $"; morale {Ui.Signed(sim.D.UnpaidMorale * sim.UnpaidMonthsBeyondGrace(c) * 100, 0)}%" : ""), 13, Ui.Bad, arrearsTip));
            string? noWriteOff = sim.CannotWriteOffArrears(c);
            double go = f.PayArrears > 0 ? Math.Min(sim.D.WriteOffMenMax, sim.D.WriteOffMenPerMonth * f.MonthsUnpaid) : 0;
            string writeOffTip = $"Pay none of it. Those owed wages and pensions resent it as they would a resumption of grants" +
                                 (go > 0 ? $"; {Ui.Pct(go)} of the unpaid men go home and the rest are sullen (morale halved)" : "") +
                                 "; lenders remember it, a little like a default.";
            body.AddChild(Ui.Row(8, Ui.Spacer(),
                Ui.Btn("Write off the arrears", () => Confirm(body, c, "Write off the arrears?", writeOffTip, new WriteOffArrearsCmd(c)),
                    noWriteOff ?? writeOffTip, noWriteOff != null)));
        }

        // ---- lenders
        body.AddChild(Section("Lenders"));
        var amount = new SpinBox { MinValue = sim.D.MinLoan, MaxValue = 100000, Step = 1, CustomMinimumSize = new Vector2(110, 0) };
        amount.SetValueNoSignal(Math.Max(sim.D.MinLoan, Math.Round(3 * Math.Max(1, country.LastIncome))));
        body.AddChild(Ui.Row(8, Ui.Text("Amount to borrow:", 13), amount,
            Ui.Text("Rates are per year; hover a rate for its reasons.", 12, Ui.Dim)));
        // The towns, forced loans, banks already owed, and the cheapest few other banking houses.
        var offers = sim.CreditOffers(c, breakdowns: true);
        var owed = new HashSet<int>(f.Loans.Where(l => l.Lender == LenderKind.Bankers).Select(l => l.Home));
        var otherBanks = offers.Where(o => o.Lender == LenderKind.Bankers && !owed.Contains(o.Home))
            .OrderBy(o => o.Refusal != null).ThenBy(o => o.Rate).ThenByDescending(o => o.Available).ToList();
        var shown = offers.Where(o => o.Lender != LenderKind.Bankers || owed.Contains(o.Home) || otherBanks.IndexOf(o) < 4).ToList();
        foreach (var o in shown)
        {
            var offer = o;
            var rate = Ui.Text($"{Ui.F(offer.Rate * 100, 1)}%", 13, offer.Refusal == null ? Ui.TextColor : Ui.Dim,
                offer.RateBreakdown.Format("Interest per year", offer.Rate * 100, 1, "%"));
            rate.CustomMinimumSize = new Vector2(60, 0);
            var what = offer.Refusal == null
                ? Ui.Text($"up to {Ui.F(offer.Available, 0)} gold for {offer.TermMonths} months", 13)
                : Ui.Text(offer.Refusal, 12, Ui.Bad, offer.Refusal);
            var name = Ui.Text(offer.Name, 13, offer.Refusal == null ? null : Ui.Dim);
            name.CustomMinimumSize = new Vector2(300, 0);
            body.AddChild(Ui.Row(8, name, rate, what, Ui.Spacer(),
                Ui.Btn("Borrow", () => Do(body, c, new BorrowCmd(c, offer.Lender, offer.Home, Math.Min(amount.Value, Math.Floor(offer.Available)))),
                    offer.Lender == LenderKind.Forced
                        ? $"Force a loan from the realm's propertied classes. While it is unpaid they resent it ({ClassEffects(sim, sim.D.ForcedLoanSatisfaction, 1)} satisfaction when all they can lend is taken), and the lords' loyalty falls (up to {Ui.F(sim.D.ForcedLoanLoyalty, 0)})."
                        : "Borrow the amount above (or as much as the lender offers).",
                    offer.Refusal != null || offer.Available < sim.D.MinLoan)));
        }

        if (otherBanks.Count > 4)
            body.AddChild(Ui.Text($"{otherBanks.Count - 4} other banking houses lend on similar or worse terms.", 12, Ui.Dim));

        // ---- coinage
        body.AddChild(Section($"Coinage: {Ui.F(f.Coin * 100, 0)}% silver"));
        var coinTip = new StringBuilder();
        coinTip.Append($"Prices: ×{Ui.F(f.Prices, 3)} (they follow the coin within about {Ui.F(sim.D.PriceAdjustMonths, 0)} months)\n");
        coinTip.Append($"Customary rents: ×{Ui.F(f.Rents, 3)} (they follow prices only over about {Ui.F(sim.D.RentAdjustYears, 0)} years)\n");
        coinTip.Append($"Real value of rents and fixed dues: {Ui.F(sim.RealRents(c) * 100, 1)}%\n");
        coinTip.Append($"Debasements {f.Debasements}, restorations {f.Restorations}");
        body.AddChild(Ui.Text($"Prices ×{Ui.F(f.Prices, 2)}; rents and fixed dues worth {Ui.F(sim.RealRents(c) * 100, 0)}% of their old value", 13, null, coinTip.ToString()));
        string? noDebase = sim.CannotDebase(c), noRestore = sim.CannotRestore(c);
        body.AddChild(Ui.Row(8,
            Ui.Btn($"Debase (+{Ui.F(sim.SeigniorageNow(c), 0)} gold)", () => Confirm(body, c, "Debase the coin?", DebaseEffects(sim, c), new ChangeCoinageCmd(c, true)),
                noDebase ?? DebaseEffects(sim, c), noDebase != null),
            Ui.Btn(f.Coin >= 1 ? "Restore (coin is sound)" : $"Strengthen (−{Ui.F(sim.RestoreCostNow(c), 0)} gold)",
                () => Confirm(body, c, "Strengthen the coin?", RestoreEffects(sim, c), new ChangeCoinageCmd(c, false)),
                noRestore ?? RestoreEffects(sim, c), noRestore != null)));

        // ---- household
        body.AddChild(Section("Household and patronage"));
        string? noRetrench = sim.CannotRetrench(c);
        double after = sim.RetrenchedEstablishment(c);
        string retrenchTip = $"Household ordinances and resumption of grants: the establishment falls from {Ui.F(est, 2)} to {Ui.F(after, 2)} a month, " +
                             $"cutting household, court and annuities by about {Ui.F((est - after) * (sim.D.CourtShare + sim.D.PatronageShare), 2)} a month.\n" +
                             $"Those who lose grants and places resent it: {ClassEffects(sim, sim.D.RetrenchSatisfaction, 1)} satisfaction, fading over about {Ui.F(sim.D.RetrenchHalfLifeYears * 2, 0)} years.";
        var largesse = new SpinBox { MinValue = 1, MaxValue = Math.Max(1, Math.Floor(country.Treasury)), Step = 1, CustomMinimumSize = new Vector2(110, 0) };
        largesse.SetValueNoSignal(Math.Max(1, Math.Round(Math.Min(country.Treasury, 6 * est))));
        string largesseTip = $"Gifts, feasts and pious endowments. Per year of establishment given ({Ui.F(12 * est, 0)} gold): " +
                             $"{ClassEffects(sim, sim.D.LargesseSatisfaction, 1)} satisfaction (up to {Ui.F(sim.D.LargesseMax, 1)} years' worth), fading with a half-life of {Ui.F(sim.D.LargesseHalfLifeYears, 0)} years." +
                             (f.Largesse > 0 ? $"\nNow: {Ui.F(f.Largesse, 2)} years' worth remembered." : "");
        body.AddChild(Ui.Row(8,
            Ui.Btn("Retrench", () => Confirm(body, c, "Cut the household and resume grants?", retrenchTip, new RetrenchCmd(c)), noRetrench ?? retrenchTip, noRetrench != null),
            Ui.Spacer(), Ui.Text("Largesse:", 13, null, largesseTip), largesse,
            Ui.Btn("Give", () => Do(body, c, new GrantLargesseCmd(c, largesse.Value)), largesseTip, country.Treasury < 1)));

        // ---- repudiation
        body.AddChild(Section("Repudiation"));
        string? noDefault = sim.CannotRepudiate(c);
        body.AddChild(Ui.Row(8,
            Ui.Text(f.Defaults > 0 ? $"The crown has repudiated {f.Defaults} time(s); memory of it {Ui.F(f.DefaultMemory, 2)}." : "The crown has never repudiated its debts.", 13, Ui.Dim),
            Ui.Spacer(),
            Ui.Btn("Repudiate all debts", () => Confirm(body, c, "Repudiate every debt of the crown?", DefaultEffects(sim, c), new RepudiateDebtsCmd(c)),
                noDefault ?? DefaultEffects(sim, c), noDefault != null)));
    }

    static Label Section(string title)
    {
        var l = Ui.Text(title, 14, Ui.Gold);
        l.CustomMinimumSize = new Vector2(0, 26);
        l.VerticalAlignment = VerticalAlignment.Bottom;
        return l;
    }

    static void Cost(VBoxContainer col, string label, Func<Breakdown, double> f)
    {
        var b = new Breakdown();
        double v = f(b);
        col.AddChild(Line(label, v, b.Format(label, v)));
    }

    static void Confirm(VBoxContainer body, int c, string title, string effects, Command cmd)
    {
        var p = new PanelContainer { CustomMinimumSize = new Vector2(480, 0) };
        p.AddChild(Ui.Column(8, Ui.Header(title), Ui.Text(effects, 13, null, width: 460),
            Ui.Row(8, Ui.Spacer(),
                Ui.Btn("Do it", () => { Hud.CloseModal(); Do(body, c, cmd); }),
                Ui.Btn("Cancel", Hud.CloseModal))));
        Hud.OpenModal(p);
    }

    static string ClassEffects(Simulation sim, Dictionary<string, double> byClass, double scale)
    {
        var parts = new List<string>();
        foreach (var cls in sim.Data.PopClasses.All)
            if (byClass.TryGetValue(cls.Id, out var v) && v != 0) parts.Add($"{cls.Name} {Ui.Signed(v * scale * 100, 0)}%");
        return parts.Count > 0 ? string.Join(", ", parts) : "no change in";
    }

    static string DebaseEffects(Simulation sim, int c)
    {
        var f = sim.C(c).Finance;
        double next = sim.NextCoin(c);
        double prices = 1 / next;
        double erosion = 1 - f.Rents / prices;
        return $"The coin falls from {Ui.F(f.Coin * 100, 0)}% to {Ui.F(next * 100, 0)}% silver. The mints deliver about {Ui.F(sim.SeigniorageNow(c), 0)} gold now " +
               $"({Ui.F(sim.D.SeigniorageCapture * 100, 0)}% of the silver taken from coin worth about {Ui.F(sim.MoneyStock(c), 0)} gold).\n\n" +
               $"Later: prices rise toward ×{Ui.F(prices, 2)} within about a year, while customary rents and fixed dues lag for decades, " +
               $"so they lose up to {Ui.F(erosion * 100, 0)}% of their value. That moves satisfaction: {ClassEffects(sim, sim.D.RentErosionSatisfaction, erosion)}, " +
               $"and bad coin: {ClassEffects(sim, sim.D.BadCoinSatisfaction, 1 - next)}. " +
               $"The crown's own fixed revenues lose value too (tax efficiency {Ui.Signed(sim.D.RentErosionTax * erosion * 100, 0)}%), trade suffers " +
               $"(output {Ui.Signed(sim.D.BadCoinProduction * (1 - next) * 100, 0)}%), and bankers ask {Ui.F(sim.D.LenderBankers.CoinPremium * (1 - next) * 100, 1)} points more. " +
               "Debts to the realm's own towns and subjects shrink with the money.";
    }

    static string RestoreEffects(Simulation sim, int c)
    {
        var f = sim.C(c).Finance;
        if (f.Coin >= 1) return "The coin is already sound.";
        double next = sim.RestoredCoin(c);
        return $"The coin rises from {Ui.F(f.Coin * 100, 0)}% to {Ui.F(next * 100, 0)}% silver, at a cost of {Ui.F(sim.RestoreCostNow(c), 0)} gold for the silver.\n\n" +
               $"Prices fall toward ×{Ui.F(1 / next, 2)}; rents and fixed dues gain value, which pleases landlords and burdens tenants and debtors " +
               "(the reverse of a debasement), merchants welcome good coin, and debts to the realm's subjects grow with the money.";
    }

    static string DefaultEffects(Simulation sim, int c)
    {
        var country = sim.C(c);
        var f = country.Finance;
        if (f.Loans.Count == 0) return "The crown owes nothing.";
        var sb = new StringBuilder();
        sb.Append($"Cancels {Ui.F(sim.TotalDebt(c), 0)} gold of debts and {Ui.F(sim.MonthlyInterest(c), 2)} a month of interest.\n\nThe creditors lose it:");
        foreach (var l in f.Loans)
            sb.Append($"\n  {sim.LenderName(l)}: {Ui.F(l.Principal, 0)}");
        sb.Append($"\n\nRuined lenders produce less (up to {Ui.Signed(sim.D.RuinProduction * 100, 0)}%) and their {sim.D.LenderClass} are angry " +
                  $"(up to {Ui.Signed(sim.D.RuinSatisfaction * 100, 0)}%) where they live, fading over about {Ui.F(sim.D.RuinHalfLifeYears * 2, 0)} years. ");
        double m = f.DefaultMemory + 1;
        double towns = sim.D.DefaultMemoryHalfLifeYears * Math.Log2(m / sim.D.LenderTowns.ClosedAbove);
        double banks = sim.D.DefaultMemoryHalfLifeYears * Math.Log2(m / sim.D.LenderBankers.ClosedAbove);
        sb.Append($"The towns will not lend for about {Ui.F(Math.Max(0, towns), 0)} years and the bankers for about {Ui.F(Math.Max(0, banks), 0)}; " +
                  $"afterwards rates stay higher (+{Ui.F(sim.D.DefaultPremium * 100, 0)} points, fading) and more while this ruler reigns. " +
                  "Only forced loans remain meanwhile.");
        return sb.ToString();
    }
}
