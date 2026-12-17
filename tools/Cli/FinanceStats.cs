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

/// <summary>
/// `finance-probe [--seed 1] [--world earth] [--play TAG] [--years 20]`: the crowns' budgets at the start (how many
/// spend more than they take, how soon the treasury would be empty), the AI's armies over the first year of peace, and
/// with --play a passive player (no commands) run for some years: debt, arrears, army and the share of finance lines
/// in the player's message log.
/// </summary>
static class FinanceProbe
{
    public static int Run(Dictionary<string, string> opts, Func<Sim.Data.GameData> load)
    {
        var data = load();
        ulong seed = ulong.Parse(opts.GetValueOrDefault("seed", "1"), CultureInfo.InvariantCulture);
        var sim = Simulation.NewGame(data, seed);
        var alive = sim.State.Countries.Where(c => c.Alive).ToList();
        int deficit = 0, armyAbove = 0, marginal = 0, empty6 = 0, atWar = 0, warDeficit = 0;
        var warMonths = new List<double>();
        var months = new List<double>();
        double men = 0, pop = 0;
        foreach (var c in alive)
        {
            double inc = sim.CountryIncome(c.Id), exp = sim.CountryExpenses(c.Id), army = sim.ArmyUpkeep(c.Id);
            pop += sim.CountryPopulation(c.Id);
            // Realms at war at the start keep a war budget (treasury and credit): counted apart.
            if (sim.AtWarAny(c.Id))
            {
                atWar++;
                if (exp > inc) warDeficit++;
                warMonths.Add(exp > inc ? (c.Treasury + Math.Max(0, sim.CreditAvailable(c.Id, sim.D.MaxRate))) / (exp - inc) : double.PositiveInfinity);
                continue;
            }
            if (exp > inc) deficit++;
            if (exp > inc + 0.02 * Math.Max(1, inc))
            {
                marginal++;
                if (opts.ContainsKey("verbose"))
                {
                    var eb = new Breakdown();
                    sim.CountryExpenses(c.Id, eb);
                    Console.WriteLine($"  deficit {c.Tag} {sim.ProvincesOf(c.Id).Count}p income {inc:F2} {eb.Format("expenses", exp).Replace("\n", "; ")}");
                }
            }
            if (army > inc) armyAbove++;
            if (exp > inc)
            {
                double m = c.Treasury / (exp - inc);
                months.Add(m);
                if (m < 6) empty6++;
            }
        }
        foreach (var a in sim.State.Armies) men += a.Men;
        months.Sort();
        // What the lenders could give, in years of revenue (median over the realms).
        double Median(IEnumerable<double> xs) { var l = xs.OrderBy(x => x).ToList(); return l.Count > 0 ? l[l.Count / 2] : 0; }
        Console.WriteLine($"  lenders (median years of revenue): towns {Median(alive.Select(c => c.Finance.TownCapacity / Math.Max(1, 12 * c.LastIncome))):F2}, " +
                          $"forced {Median(alive.Select(c => c.Finance.ForcedCapacity / Math.Max(1, 12 * c.LastIncome))):F2}, " +
                          $"credit limit {Median(alive.Select(c => sim.CreditLimit(c.Id) / Math.Max(1, 12 * c.LastIncome))):F2}");
        warMonths.Sort();
        Console.WriteLine($"Start {sim.Date}: {alive.Count} realms, {atWar} at war; of those at peace, {deficit} spend more than they take ({marginal} by more than 2% of income); " +
                          $"army upkeep above income in {armyAbove}; {empty6} would empty the treasury within six months" +
                          (months.Count > 0 ? $" (median {months[months.Count / 2]:F1} months)" : "") + ".");
        if (atWar > 0)
            Console.WriteLine($"  at war: {warDeficit} of {atWar} spend more than they take; treasury and credit last a median {warMonths[warMonths.Count / 2]:F1} months at that rate");
        Console.WriteLine($"  men under arms {men:F0} ({100 * men / Math.Max(1, pop * 1000):F3}% of {pop / 1000:F1}M people), {sim.State.Armies.Count} armies, " +
                          $"{alive.Count(c => sim.AtWarAny(c.Id))} realms at war");

        string? tag = opts.GetValueOrDefault("play");
        int player = tag != null ? sim.State.Countries.FindIndex(c => c.Tag.Equals(tag, StringComparison.OrdinalIgnoreCase)) : -1;
        if (tag != null && player < 0) { Console.Error.WriteLine($"No country with tag {tag}"); return 1; }
        if (player >= 0) sim.State.PlayerCountry = player;

        // The first year: the AI's armies at peace the whole year, January to January.
        bool verbose = opts.ContainsKey("verbose");
        string Budget(Country c) => $"{c.Tag} {sim.ProvincesOf(c.Id).Count}p inc {c.LastIncome:F1} exp {c.LastExpenses:F1} army {sim.ArmyUpkeep(c.Id):F1} " +
                                    $"tre {c.Treasury:F0} chest {sim.D.AiWarChestYears * 12 * c.LastIncome:F0} budget {sim.AiMilitaryBudget(c):F2} target {sim.ArmyTarget(c.Id)} est {sim.Establishment(c.Id):F1} loans {c.Finance.Loans.Count}";
        var startBudget = sim.State.Countries.Select(c => c.Alive ? Budget(c) : "").ToArray();
        var startMen = new double[sim.State.Countries.Count];
        foreach (var a in sim.State.Armies) startMen[a.Owner] += a.Men;
        var everAtWar = new bool[sim.State.Countries.Count];
        for (int i = 0; i < 365; i++)
        {
            sim.Tick();
            if (sim.Date.Day == 1) foreach (var c in alive) if (sim.AtWarAny(c.Id)) everAtWar[c.Id] = true;
        }
        var endMen = new double[sim.State.Countries.Count];
        foreach (var a in sim.State.Armies) endMen[a.Owner] += a.Men;
        double m0 = 0, m1 = 0;
        int peaceRealms = 0, within20 = 0, withArmy = 0;
        foreach (var c in alive)
        {
            if (everAtWar[c.Id] || !c.Alive || c.Id == player) continue;
            peaceRealms++;
            m0 += startMen[c.Id];
            m1 += endMen[c.Id];
            if (startMen[c.Id] > 0) withArmy++;
            if (Math.Abs(endMen[c.Id] - startMen[c.Id]) <= 0.2 * Math.Max(1000, startMen[c.Id])) within20++;
            else if (verbose) Console.WriteLine($"  {startMen[c.Id]:F0} -> {endMen[c.Id]:F0}: {startBudget[c.Id]}\n      now {Budget(c)}");
        }
        Console.WriteLine($"First year, {peaceRealms} AI realms at peace throughout ({withArmy} with an army at the start): men {m0:F0} -> {m1:F0} " +
                          $"({(m0 > 0 ? 100 * (m1 - m0) / m0 : 0):+0;-0}%); {within20} within 20% (or a regiment) of where they began.");

        if (player < 0) return 0;
        int years = int.Parse(opts.GetValueOrDefault("years", "20"), CultureInfo.InvariantCulture);
        int firstSerial = 0, financeLines = 0, lines = 0;
        for (int y = 1; y < years; y++)
        {
            for (int i = 0; i < 365; i++) sim.Tick();
            if (y % 5 == 4 || y == years - 1) Report(sim, player);
        }
        foreach (var m in sim.Messages)
        {
            if (m.Serial <= firstSerial || !m.Countries.Contains(player)) continue;
            lines++;
            if (IsFinance(m.Text)) financeLines++;
        }
        Console.WriteLine($"Message log of {tag}: {lines} lines kept, {financeLines} of them about money ({100.0 * financeLines / Math.Max(1, lines):F0}%).");
        return 0;
    }

    static bool IsFinance(string t) =>
        t.Contains("borrow", StringComparison.OrdinalIgnoreCase) || t.Contains("loan", StringComparison.OrdinalIgnoreCase) ||
        t.Contains("treasury", StringComparison.OrdinalIgnoreCase) || t.Contains("arrears", StringComparison.OrdinalIgnoreCase) ||
        t.Contains("debt", StringComparison.OrdinalIgnoreCase) || t.Contains("unpaid", StringComparison.OrdinalIgnoreCase);

    static void Report(Simulation sim, int c)
    {
        var country = sim.C(c);
        double men = sim.ArmiesOf(c).Sum(a => a.Men);
        Console.WriteLine($"  {sim.Date}: {country.Name} income {country.LastIncome:F1}, expenses {country.LastExpenses:F1} (army {sim.ArmyUpkeep(c):F1}, " +
                          $"interest {sim.MonthlyInterest(c):F1}), treasury {country.Treasury:F0}, debt {sim.TotalDebt(c):F0} " +
                          $"({sim.TotalDebt(c) / Math.Max(1, 12 * country.LastIncome):F2} years), {men:F0} men" + Extra(sim, c));
    }

    static string Extra(Simulation sim, int c) => "";
}
