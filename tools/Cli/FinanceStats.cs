using System.Globalization;
using System.Text;
using Sim;
using Sim.State;

/// <summary>Yearly crown-finance statistics for `run --finance file.csv` (docs/research/crown_finance.md targets).</summary>
sealed class FinanceStats
{
    readonly Simulation sim;
    readonly StringBuilder csv = new("year,alive,total_treasury,total_debt,total_income,ordinary_costs,army_upkeep,interest,treasury_years,debt_years," +
                                     "median_treasury_years,max_treasury_years,indebted,forced_debt,mean_rate,defaults,debasements,restorations,arrears,forced_loans," +
                                     "debased_crowns,min_coin,interest_paid,repudiated,seigniorage,ruined_provinces\n");

    public FinanceStats(Simulation sim) { this.sim = sim; }

    public void Year()
    {
        var alive = sim.State.Countries.Where(c => c.Alive).ToList();
        double treasury = alive.Sum(c => c.Treasury), debt = alive.Sum(c => sim.TotalDebt(c.Id));
        double income = alive.Sum(c => c.LastIncome), ordinary = alive.Sum(c => sim.OrdinaryCosts(c.Id));
        double army = alive.Sum(c => sim.ArmyUpkeep(c.Id)), interest = alive.Sum(c => sim.MonthlyInterest(c.Id));
        var tyears = alive.Select(c => c.Treasury / Math.Max(1, 12 * c.LastIncome)).OrderBy(x => x).ToList();
        int indebted = alive.Count(c => c.Finance.Loans.Count > 0);
        double forced = alive.Sum(c => c.Finance.Loans.Where(l => l.Lender == LenderKind.Forced).Sum(l => l.Principal));
        double rate = debt > 0 ? alive.Sum(c => c.Finance.Loans.Sum(l => l.Principal * l.Rate)) / debt : 0;
        var w = sim.State.Finance;
        csv.Append(string.Join(",", new object[]
        {
            sim.Date.Year, alive.Count, F(treasury, 0), F(debt, 0), F(income, 1), F(ordinary, 1), F(army, 1), F(interest, 1),
            F(treasury / Math.Max(1, 12 * income), 2), F(debt / Math.Max(1, 12 * income), 2),
            F(tyears[tyears.Count / 2], 2), F(tyears[^1], 2), indebted, F(forced, 0), F(rate, 4),
            w.Defaults, w.Debasements, w.Restorations, w.Arrears, w.ForcedLoans,
            alive.Count(c => c.Finance.Coin < 1), F(alive.Min(c => c.Finance.Coin), 2),
            F(w.InterestPaid, 0), F(w.Repudiated, 0), F(w.Seigniorage, 0), w.Ruin.Count,
        })).Append('\n');
    }

    public string Summary()
    {
        var alive = sim.State.Countries.Where(c => c.Alive).ToList();
        double income = alive.Sum(c => c.LastIncome);
        double debt = alive.Sum(c => sim.TotalDebt(c.Id));
        double ordinary = alive.Sum(c => sim.OrdinaryCosts(c.Id));
        var w = sim.State.Finance;
        return $"finance: treasury {alive.Sum(c => c.Treasury):F0}g ({alive.Sum(c => c.Treasury) / Math.Max(1, 12 * income):F2} yr), " +
               $"debt {debt:F0}g ({debt / Math.Max(1, 12 * income):F2} yr, {alive.Count(c => c.Finance.Loans.Count > 0)} crowns), " +
               $"ordinary costs {100 * ordinary / Math.Max(1, income):F0}% of revenue, defaults {w.Defaults}, debasements {w.Debasements}, " +
               $"restorations {w.Restorations}, arrears {w.Arrears}, forced loans {w.ForcedLoans}";
    }

    public void Write(string path) => File.WriteAllText(path, csv.ToString());

    static string F(double v, int d) => v.ToString("F" + d, CultureInfo.InvariantCulture);
}

/// <summary>`inspect --load save.json --country TAG`: a crown's budget, debts, credit and coinage with every breakdown.</summary>
static class FinanceInspect
{
    public static void Print(Simulation sim, int c)
    {
        var country = sim.C(c);
        Console.WriteLine($"{country.Name} ({country.Tag}) on {sim.Date}: {sim.ProvincesOf(c).Count} provinces, treasury {country.Treasury:F1}");
        var inc = new Breakdown();
        double income = sim.CountryIncome(c, inc);
        Console.WriteLine(inc.Format("Income", income));
        var exp = new Breakdown();
        double expenses = sim.CountryExpenses(c, exp);
        Console.WriteLine(exp.Format("Expenses", expenses));
        foreach (var (name, f) in new (string, Func<Breakdown, double>)[]
                 { ("Court", b => sim.CourtCost(c, b)), ("Patronage", b => sim.PatronageCost(c, b)), ("Administration", b => sim.AdministrationCost(c, b)), ("Garrisons", b => sim.GarrisonCost(c, b)) })
        {
            var b = new Breakdown();
            Console.WriteLine(b.Format(name, f(b)));
        }
        foreach (var o in sim.CreditOffers(c, true))
            Console.WriteLine(o.RateBreakdown.Format($"{o.Name}: {o.Available:F0} available{(o.Refusal != null ? " (" + o.Refusal + ")" : "")}; rate", o.Rate * 100, 1, "%"));
        var fin = country.Finance;
        Console.WriteLine($"Coin {fin.Coin:F2}, prices {fin.Prices:F2}, rents {fin.Rents:F2}, memory {fin.DefaultMemory:F2}, defaults {fin.Defaults}, retrenchment {fin.Retrenchment:F2}");
        int cap = country.Capital;
        if (cap >= 0)
        {
            var ob = new Breakdown();
            Console.WriteLine(ob.Format($"Output of the capital {sim.ProvinceName(cap)}", sim.ProvinceOutput(cap, ob)));
            var sb = new Breakdown();
            Console.WriteLine(sb.Format("Crown share there", sim.CrownShare(cap, sb)));
            foreach (var g in sim.P(cap).Pops)
            {
                var gb = new Breakdown();
                Console.WriteLine(gb.Format($"Satisfaction target of {sim.Data.PopClasses[g.Class].Name} (now {g.Satisfaction:F2})", sim.SatisfactionTarget(cap, g, gb)));
            }
        }
    }
}
