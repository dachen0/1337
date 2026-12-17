using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Crown finance (Finance.cs): debt against revenue, loan rates, ordinary charges against revenue, spending at war
/// against output, defaults, debasements, forced loans and arrears. Debts and rates are sampled monthly from the
/// countries' loan lists; costs and output yearly (they need a pass over the provinces).
/// </summary>
public sealed class FinanceCollector : StatsCollector
{
    int months, years;
    double countryMonths, indebtedMonths, forcedMonths, arrearsMonths, debasedMonths;
    double debtSum, revenueSum;
    double ratePrincipal, rateWeighted;
    readonly List<double> indebtedYears = new();
    double ordinaryPeace, incomePeace, warSpending, warOutput;
    int peaceSamples, warSamples;
    int defaultsStart, debasementsStart, restorationsStart;
    double countryYears;
    // Arrears of wages and pay (FinanceArrears.cs); defaults of great crowns; the deepest debt seen.
    double peaceMonths, warMonths, payArrearsPeace, payArrearsWar, householdArrearsMonths, longWarMonths, payArrearsLongWar;
    double greatYears;
    int greatDefaults;
    int[] defaultsSeen = Array.Empty<int>();
    double maxDebtYears;
    string maxDebtNote = "no crown was in debt";
    /// <summary>Provinces that make a great crown (research: defaults of great crowns, once in 50-100 years).</summary>
    const int GreatProvinces = 20;
    /// <summary>A war counts as long, for the arrears row, after this many years (a measure, not a rule of the simulation).</summary>
    const int LongWarYears = 2;

    public override void Start(Simulation sim)
    {
        var fw = sim.State.Finance;
        defaultsStart = fw.Defaults;
        defaultsSeen = sim.State.Countries.Select(c => c.Finance.Defaults).ToArray();
        debasementsStart = fw.Debasements;
        restorationsStart = fw.Restorations;
    }

    public override void Month(Simulation sim)
    {
        months++;
        double debt = 0, revenue = 0;
        foreach (var c in sim.State.Countries)
        {
            if (!c.Alive) continue;
            countryMonths++;
            countryYears += 1 / 12.0;
            var f = c.Finance;
            double d = 0;
            bool forced = false, arrears = false;
            foreach (var l in f.Loans)
            {
                d += l.Principal;
                ratePrincipal += l.Principal;
                rateWeighted += l.Principal * l.Rate;
                if (l.Lender == LenderKind.Forced) forced = true;
                if (l.Arrears > 0) arrears = true;
            }
            debt += d;
            revenue += 12 * Math.Max(0, c.LastIncome);
            if (d > 0)
            {
                indebtedMonths++;
                if (c.LastIncome > 0) indebtedYears.Add(d / (12 * c.LastIncome));
            }
            if (forced) forcedMonths++;
            if (arrears) arrearsMonths++;
            if (f.Coin < 1) debasedMonths++;

            bool war = sim.AtWarAny(c.Id);
            bool unpaid = f.PayArrears > sim.D.MinLoan;
            if (war)
            {
                warMonths++;
                if (unpaid) payArrearsWar++;
                bool longWar = false;
                foreach (var w in sim.WarsOf(c.Id)) if (sim.State.Day - w.StartDay > 365 * LongWarYears) { longWar = true; break; }
                if (longWar) { longWarMonths++; if (unpaid) payArrearsLongWar++; }
            }
            else { peaceMonths++; if (unpaid) payArrearsPeace++; }
            if (f.HouseholdArrears > sim.D.MinLoan) householdArrearsMonths++;
            bool great = sim.ProvincesOf(c.Id).Count >= GreatProvinces;
            if (great) greatYears += 1 / 12.0;
            if (c.Id >= defaultsSeen.Length) Array.Resize(ref defaultsSeen, sim.State.Countries.Count);
            if (f.Defaults > defaultsSeen[c.Id])
            {
                if (great) greatDefaults += f.Defaults - defaultsSeen[c.Id];
                defaultsSeen[c.Id] = f.Defaults;
            }
            // Debt against the revenue lenders judge by (a year's average), so one month of occupation does not count.
            double rev = 12 * Math.Max(1, sim.CreditRevenue(c.Id));
            if (d > 0 && d / rev > maxDebtYears)
            {
                maxDebtYears = d / rev;
                maxDebtNote = $"{sim.CountryName(c.Id)} in {sim.Date.Year}: {d:F0} gold against {rev:F0} a year of revenue";
            }
        }
        debtSum += debt;
        revenueSum += revenue;
    }

    public override void Year(Simulation sim)
    {
        years++;
        double debt = 0, revenue = 0;
        foreach (var c in sim.State.Countries)
        {
            if (!c.Alive) continue;
            debt += sim.TotalDebt(c.Id);
            revenue += 12 * Math.Max(0, c.LastIncome);
            if (c.LastIncome <= 0) continue;
            if (sim.AtWarAny(c.Id))
            {
                double output = 0;
                foreach (int p in sim.ProvincesOf(c.Id)) output += sim.ProvinceOutput(p);
                if (output <= 0) continue;
                warSpending += c.LastExpenses;
                warOutput += output;
                warSamples++;
            }
            else
            {
                ordinaryPeace += sim.OrdinaryCosts(c.Id);
                incomePeace += c.LastIncome;
                peaceSamples++;
            }
        }
        Point("finance.debt_years", sim.Date.Year, Ratio(debt, revenue));
        Point("finance.defaults", sim.Date.Year, sim.State.Finance.Defaults - defaultsStart);
        Point("finance.debasements", sim.Date.Year, sim.State.Finance.Debasements - debasementsStart);
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        var fw = sim.State.Finance;
        double century = countryYears / 100;
        int defaults = fw.Defaults - defaultsStart, debasements = fw.Debasements - debasementsStart;
        r.Set("finance.defaults_per_century", century > 0 ? defaults / century : null,
            $"{defaults} defaults in {countryYears:F0} crown-years");
        r.Set("finance.debasements_per_century", century > 0 ? debasements / century : null,
            $"{debasements} debasements and {fw.Restorations - restorationsStart} restorations in {countryYears:F0} crown-years");
        r.Set("finance.debt_years", months > 0 ? Ratio(debtSum, revenueSum) : null,
            "all crowns' debts / all crowns' yearly revenue, monthly samples");
        indebtedYears.Sort();
        r.Set("finance.debt_years_indebted", indebtedYears.Count > 0 ? indebtedYears[indebtedYears.Count / 2] : null,
            indebtedYears.Count > 0
                ? $"median of {indebtedYears.Count} crown-months in debt; 90th percentile {indebtedYears[(int)(0.9 * (indebtedYears.Count - 1))]:F2}"
                : "no crown was in debt");
        r.Set("finance.indebted_share", countryMonths > 0 ? indebtedMonths / countryMonths : null, "crown-months with any debt");
        r.Set("finance.loan_rate", ratePrincipal > 0 ? rateWeighted / ratePrincipal : null, "mean yearly rate, weighted by principal, monthly samples");
        r.Set("finance.ordinary_cost_share", peaceSamples > 0 ? Ratio(ordinaryPeace, incomePeace) : null,
            $"household, court, annuities, administration and garrisons / revenue; {peaceSamples} crown-years at peace");
        r.Set("finance.war_spending_with_loans", warSamples > 0 ? Ratio(warSpending, warOutput) : null,
            $"monthly expenses (army, ordinary charges, interest, buildings) / output; {warSamples} crown-years at war");
        r.Set("finance.forced_loan_share", countryMonths > 0 ? forcedMonths / countryMonths : null, "crown-months owing forced loans");
        r.Set("finance.arrears_share", countryMonths > 0 ? arrearsMonths / countryMonths : null, "crown-months with a loan in arrears");
        r.Set("finance.debased_share", countryMonths > 0 ? debasedMonths / countryMonths : null, "crown-months with the coin below full silver");
        r.Set("finance.max_debt_years", maxDebtYears, maxDebtNote);
        r.Set("finance.defaults_per_century_great", greatYears >= 1 ? greatDefaults / (greatYears / 100) : null,
            $"{greatDefaults} defaults in {greatYears:F0} crown-years of crowns with {GreatProvinces}+ provinces");
        r.Set("finance.pay_arrears_peace", peaceMonths > 0 ? payArrearsPeace / peaceMonths : null, $"crown-months at peace with the army's pay in arrears ({peaceMonths:F0} months)");
        r.Set("finance.pay_arrears_war", warMonths > 0 ? payArrearsWar / warMonths : null, $"crown-months at war with the army's pay in arrears ({warMonths:F0} months)");
        r.Set("finance.pay_arrears_long_war", longWarMonths > 0 ? payArrearsLongWar / longWarMonths : null,
            $"crown-months in a war of more than {LongWarYears} years with the army's pay in arrears ({longWarMonths:F0} months)");
        r.Set("finance.household_arrears_share", countryMonths > 0 ? householdArrearsMonths / countryMonths : null, "crown-months owing wages, fees or pensions");
    }
}
