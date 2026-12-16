using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// The crown's money when it runs out (FinanceArrears.cs, Finance.cs): budgets that balance at the start, start armies
/// the budget carries, a credit limit and a debt ceiling, arrears of wages and pay, unpaid men who desert.
/// </summary>
[Collection("world")]
public class FinanceArrearsTests
{
    readonly WorldFixture w;

    public FinanceArrearsTests(WorldFixture fixture) { w = fixture; }

    static GameData? fictional, earth;
    static GameData Fictional => fictional ??= GameData.Load(new LayeredDataSource(Path.Combine(WorldFixture.FindRoot(), "data"), null, null));
    static GameData Earth => earth ??= GameData.Load(new LayeredDataSource(Path.Combine(WorldFixture.FindRoot(), "data"), null,
        WorldInfo.Find(WorldFixture.FindRoot(), "earth")));

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    static void NextMonth(Simulation sim)
    {
        do sim.Tick(); while (!sim.Date.IsFirstOfMonth);
    }

    /// <summary>The largest realm of the test world as the player's (the AI leaves its purse and army alone), a month in.</summary>
    Simulation Start(ulong seed, out int c)
    {
        var sim = Simulation.NewGame(w.Data, seed);
        c = sim.State.Countries.Where(x => x.Alive).OrderByDescending(x => sim.ProvincesOf(x.Id).Count).ThenBy(x => x.Id).First().Id;
        sim.State.PlayerCountry = c;
        NextMonth(sim);
        return sim;
    }

    /// <summary>No lender will lend (a fresh default), and an army far beyond what the crown can pay.</summary>
    static Army Overreach(Simulation sim, int c, double timesIncome = 10)
    {
        var country = sim.C(c);
        country.Finance.DefaultMemory = 20;
        country.Treasury = 0;
        int regiments = Math.Max(3, (int)(timesIncome * Math.Max(1, country.LastIncome) / sim.D.RegimentUpkeep));
        return sim.CreateArmy(c, country.Capital, regiments, 1.0);
    }

    [Fact]
    public void NewGameBudgetsBalanceOnBothWorlds()
    {
        foreach (var (name, data) in new[] { ("fictional", Fictional), ("earth", Earth) })
        {
            var sim = Simulation.NewGame(data, 1);
            foreach (var c in sim.State.Countries.Where(x => x.Alive && !sim.AtWarAny(x.Id)))
            {
                double inc = sim.CountryIncome(c.Id), exp = sim.CountryExpenses(c.Id);
                Assert.True(exp <= inc + 0.02 * Math.Max(1, inc), $"{name}: {c.Tag} spends {exp:F2} against {inc:F2} at the start");
                Assert.True(sim.ArmyUpkeep(c.Id) <= Math.Max(0, inc - sim.OrdinaryCosts(c.Id)) + 0.01,
                    $"{name}: {c.Tag} army upkeep {sim.ArmyUpkeep(c.Id):F2} above what its budget leaves");
                Assert.Empty(c.Finance.Loans);
            }
            // Men not kept are never taken from the manpower pool.
            foreach (var c in sim.State.Countries.Where(x => x.Alive)) Assert.Equal(c.MaxManpower, c.Manpower, 6);
            // Credit is known from the first day.
            int big = sim.State.Countries.Where(x => x.Alive).OrderByDescending(x => x.LastIncome).First().Id;
            Assert.False(double.IsNaN(sim.LoanRateOffered(big)), $"{name}: no willing lender on day one");
            Assert.Empty(sim.CheckInvariants());
        }
    }

    [Fact]
    public void AiArmyIsStableThroughTheFirstYearOfPeace()
    {
        var sim = Simulation.NewGame(Fictional, 1);
        var start = sim.State.Countries.Select(c => sim.MenUnderArms(c.Id)).ToArray();
        var peace = sim.State.Countries.Select(c => c.Alive && !sim.AtWarAny(c.Id)).ToArray();
        for (int d = 0; d < 365; d++)
        {
            sim.Tick();
            foreach (var c in sim.State.Countries) if (c.Id < peace.Length && (!c.Alive || sim.AtWarAny(c.Id))) peace[c.Id] = false;
        }
        int n = 0, stable = 0;
        for (int i = 0; i < peace.Length; i++)
        {
            if (!peace[i]) continue;
            n++;
            if (Math.Abs(sim.MenUnderArms(i) - start[i]) <= 0.2 * Math.Max(sim.D.RegimentSize, start[i])) stable++;
        }
        Assert.True(n > 50, $"only {n} realms at peace all year");
        Assert.True(stable >= 0.9 * n, $"{stable} of {n} AI armies at peace within 20% (or a regiment) of January 1337");
    }

    [Fact]
    public void ACrownThatCannotBorrowFallsIntoArrearsAndItsUnpaidMenDesert()
    {
        var sim = Start(5, out int c);
        var army = Overreach(sim, c);
        var f = sim.C(c).Finance;
        Assert.NotNull(sim.CreditOffers(c).First(o => o.Lender == LenderKind.Towns).Refusal);
        double menBefore = army.Men;
        for (int m = 0; m < 5; m++) NextMonth(sim);
        Assert.True(sim.InArrears(c));
        Assert.True(sim.TroopsUnpaid(c));
        Assert.True(f.PayArrears > 0 && f.MonthsUnpaid > sim.D.UnpaidGraceMonths, $"pay arrears {f.PayArrears:F1}, {f.MonthsUnpaid:F2} months");
        Assert.True(f.HouseholdArrears > 0);
        // Forced loans first, up to what the propertied classes hold (as reckoned when taken: it moves month to month).
        Assert.True(sim.DebtOf(c, LenderKind.Forced) > 0);
        Assert.InRange(sim.DebtOf(c, LenderKind.Forced), 0, 1.15 * f.ForcedCapacity);
        Assert.True(sim.C(c).Treasury >= 0);
        // The unpaid men desert at a rate that grows with the months owed, and lose heart.
        Assert.True(sim.UnpaidDesertion(army) > 0);
        Assert.True(sim.UnpaidMorale(army) < 0);
        Assert.True(army.Men < menBefore * 0.95, $"{army.Men:F0} of {menBefore:F0} men left");
        Assert.True(sim.CountryMod(c, ModKeys.ArmyMorale) < 0);
        // The record: the chronicle tags the arrears, the ledger carries them.
        Assert.Contains(sim.Chronicle.Entries, e => e.Kind == "arrears" && e.Countries.Contains(c));
        Assert.Contains(sim.Messages, m => m.Topic == "finance.arrears");
        Assert.Empty(sim.CheckInvariants());

        // Writing them off clears them at a cost: men leave, lenders remember.
        double memory = f.DefaultMemory, men = army.Men;
        Assert.True(sim.Execute(new WriteOffArrearsCmd(c)).Ok);
        Assert.Equal(0, sim.ArrearsOwed(c));
        Assert.False(sim.InArrears(c) && f.Loans.All(l => l.Arrears == 0));
        Assert.True(army.Men < men);
        Assert.True(f.DefaultMemory > memory);
        Assert.False(sim.Execute(new WriteOffArrearsCmd(c)).Ok);
    }

    [Fact]
    public void ArrearsArePaidFromTheFirstSurplus()
    {
        var sim = Start(6, out int c);
        var army = Overreach(sim, c);
        for (int m = 0; m < 5; m++) NextMonth(sim);
        Assert.True(sim.ArrearsOwed(c) > 0);
        sim.RemoveArmy(army);
        sim.C(c).Treasury += 10 * sim.ArrearsOwed(c);
        NextMonth(sim);
        Assert.Equal(0, sim.ArrearsOwed(c), 6);
        Assert.False(sim.TroopsUnpaid(c));
    }

    [Fact]
    public void DebtStaysWithinItsLimitAndDefaultTriggersBeyondIt()
    {
        var sim = Start(7, out int c);
        var f = sim.C(c).Finance;
        // Willing lenders lend up to the credit limit, no further.
        double limit = sim.CreditLimit(c);
        Assert.True(limit > 0);
        double total = 0;
        for (int i = 0; i < 40; i++)
        {
            var o = sim.BestOffer(c, voluntaryOnly: true);
            if (o == null) break;
            Assert.True(sim.Execute(new BorrowCmd(c, o.Lender, o.Home, Math.Floor(o.Available))).Ok);
            total += Math.Floor(o.Available);
        }
        Assert.True(total > 0);
        Assert.InRange(sim.VoluntaryDebt(c), 0, limit + 1e-6);
        Assert.NotNull(sim.CreditOffers(c).First(o => o.Lender == LenderKind.Towns).Refusal);
        Assert.True(double.IsNaN(sim.LoanRateOffered(c)));
        Assert.Empty(sim.CheckInvariants());

        // Revenue collapses: the debt is beyond servicing, and the monthly pass suspends payment instead of compounding.
        int defaults = f.Defaults, suspensions = f.Suspensions;
        f.Revenue = 0.01;
        NextMonth(sim);
        Assert.True(f.Defaults > defaults && f.Suspensions > suspensions, "no default above the debt ceiling");
        Assert.True(sim.TotalDebt(c) <= sim.DebtCeiling(c) + 1e-6);
        Assert.Contains(sim.Chronicle.Entries, e => e.Kind == "default" && e.Countries.Contains(c));
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void ArrearsSurviveSaveAndLoadAndAreDeterministic()
    {
        var a = Start(8, out int c);
        Overreach(a, c);
        for (int m = 0; m < 5; m++) NextMonth(a);
        Assert.True(a.ArrearsOwed(c) > 0);
        var b = SaveGame.Load(a.Data, SaveGame.Serialize(a), out _);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Assert.Equal(a.C(c).Finance.PayArrears, b.C(c).Finance.PayArrears);
        Assert.Equal(a.C(c).Finance.MonthsUnpaid, b.C(c).Finance.MonthsUnpaid);
        Run(a, 75);
        Run(b, 75);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));

        var x = Start(8, out int c2);
        Overreach(x, c2);
        for (int m = 0; m < 5; m++) NextMonth(x);
        Run(x, 75);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(x.State));
    }

    [Fact]
    public void PassiveVaexedeshEndsTwentyYearsWithBoundedDebtAndAnArmyItCanCarry()
    {
        var sim = Simulation.NewGame(Fictional, 1);
        int c = sim.State.Countries.FindIndex(x => x.Tag == "VAE");
        Assert.True(c >= 0);
        sim.State.PlayerCountry = c;
        for (int y = 0; y < 20; y++)
        {
            for (int d = 0; d < 365; d++) sim.Tick();
            if (!sim.C(c).Alive) break;
        }
        var country = sim.C(c);
        Assert.True(country.Alive);
        double revenue = 12 * Math.Max(1, sim.CreditRevenue(c));
        Assert.True(sim.TotalDebt(c) <= 3 * revenue, $"debt {sim.TotalDebt(c):F0} against {revenue:F0} a year");
        // Its army is paid: by its income, or (a passive crown that has lost land to risings and wars) from savings
        // that last at least another year; no pay is owed beyond the normal delay.
        double deficit = sim.ArmyUpkeep(c) - Math.Max(0, country.LastIncome - sim.OrdinaryCosts(c) - sim.MonthlyInterest(c));
        Assert.True(deficit <= 0 || country.Treasury >= 12 * deficit,
            $"army upkeep {sim.ArmyUpkeep(c):F1} against income {country.LastIncome:F1}, treasury {country.Treasury:F0}");
        Assert.True(country.Finance.MonthsUnpaid <= sim.D.UnpaidGraceMonths, $"pay {country.Finance.MonthsUnpaid:F1} months behind");
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void RepeatedNewsCollapsesAndCarriesItsImportance()
    {
        var sim = Start(9, out int c);
        Overreach(sim, c);
        for (int m = 0; m < 6; m++) NextMonth(sim);
        var arrears = sim.Messages.Where(m => m.Topic == "finance.arrears" && m.Countries.Contains(c)).ToList();
        Assert.True(arrears.Count <= 2, $"{arrears.Count} lines of the same news");
        Assert.Contains(arrears, m => m.Repeats > 1);
        // The first notice of arrears is notable; the routine borrowing in haste is trivial.
        Assert.All(sim.Messages.Where(m => m.Topic == "finance.borrow"), m => Assert.Equal(Importance.Trivial, m.Importance));
    }
}
