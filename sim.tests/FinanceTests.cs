using Sim.Data;
using Sim.State;

namespace Sim.Tests;

[Collection("world")]
public class FinanceTests
{
    readonly WorldFixture w;

    public FinanceTests(WorldFixture fixture) { w = fixture; }

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    /// <summary>A new game whose largest country is the player's (so the AI leaves its purse alone), a month in.</summary>
    Simulation Start(ulong seed, out int c)
    {
        var sim = Simulation.NewGame(w.Data, seed);
        c = sim.State.Countries.Where(x => x.Alive).OrderByDescending(x => sim.ProvincesOf(x.Id).Count).ThenBy(x => x.Id).First().Id;
        sim.State.PlayerCountry = c;
        Run(sim, 40);
        return sim;
    }

    static CreditOffer Towns(Simulation sim, int c) => sim.CreditOffers(c).First(o => o.Lender == LenderKind.Towns);

    static double Borrow(Simulation sim, int c, LenderKind kind = LenderKind.Towns)
    {
        var o = sim.CreditOffers(c).First(x => x.Lender == kind && x.Refusal == null);
        double amount = Math.Floor(Math.Min(o.Available, 50));
        var r = sim.Execute(new BorrowCmd(c, o.Lender, o.Home, amount));
        Assert.True(r.Ok, r.Text);
        return amount;
    }

    [Fact]
    public void TownsLendAtAnExplainedRate()
    {
        var sim = Start(2, out int c);
        var o = sim.CreditOffers(c, breakdowns: true).First(x => x.Lender == LenderKind.Towns);
        Assert.Null(o.Refusal);
        Assert.True(o.Available > 1, $"towns offer {o.Available}");
        Assert.InRange(o.Rate, sim.D.MinRate, sim.D.MaxRate);
        Assert.NotEmpty(o.RateBreakdown.Lines);
        double before = sim.C(c).Treasury;
        double amount = Borrow(sim, c);
        Assert.Equal(before + amount, sim.C(c).Treasury, 6);
        Assert.Equal(amount, sim.TotalDebt(c), 6);
        Assert.False(sim.Execute(new BorrowCmd(c, LenderKind.Towns, -1, 1e9)).Ok);
    }

    [Fact]
    public void InterestAccruesMonthly()
    {
        var sim = Start(3, out int c);
        Borrow(sim, c);
        var loan = sim.C(c).Finance.Loans.Single();
        double expected = loan.Principal * loan.Rate / 12;
        Assert.Equal(expected, sim.MonthlyInterest(c), 6);
        var b = new Breakdown();
        sim.CountryExpenses(c, b);
        Assert.Contains(b.Lines, l => l.Label.StartsWith("Interest") && Math.Abs(l.Value - expected) < 1e-6);
        double paid = sim.C(c).Finance.InterestPaid;
        Run(sim, 31);
        Assert.True(sim.C(c).Finance.InterestPaid >= paid + expected - 1e-6, "a month of interest was charged");
    }

    [Fact]
    public void RepaymentClearsTheLoanAndBuildsCredit()
    {
        var sim = Start(4, out int c);
        Borrow(sim, c);
        var loan = sim.C(c).Finance.Loans.Single();
        sim.C(c).Treasury += loan.Principal;
        var r = sim.Execute(new RepayLoanCmd(c, loan.Id, loan.Principal));
        Assert.True(r.Ok, r.Text);
        Assert.Empty(sim.C(c).Finance.Loans);
        Assert.True(sim.C(c).Finance.Repaid > 0);
    }

    [Fact]
    public void EmptyTreasuryBorrowsInsteadOfOverdrawing()
    {
        var sim = Start(5, out int c);
        sim.C(c).Treasury = -10 * Math.Max(5, sim.C(c).LastIncome);
        Run(sim, 31);
        Assert.True(sim.C(c).Treasury >= 0, $"treasury {sim.C(c).Treasury}");
        Assert.NotEmpty(sim.C(c).Finance.Loans);
        var loan = sim.C(c).Finance.Loans[0];
        Assert.True(loan.Rate >= sim.D.MinRate + sim.D.EmergencySurcharge - 1e-9 || loan.Lender == LenderKind.Forced,
            "emergency loans cost more than ordinary ones");
    }

    [Fact]
    public void RepudiationClosesCreditAndRuinsTheLenders()
    {
        var sim = Start(6, out int c);
        Borrow(sim, c);
        int cap = sim.C(c).Capital;
        var r = sim.Execute(new RepudiateDebtsCmd(c));
        Assert.True(r.Ok, r.Text);
        var f = sim.C(c).Finance;
        Assert.Empty(f.Loans);
        Assert.Equal(1, f.Defaults);
        Assert.True(f.DefaultMemory >= 1);
        Assert.Equal(1, sim.State.Finance.Defaults);
        Assert.True(sim.RuinOf(cap) > 0, "the realm's own lenders are ruined");
        Assert.NotNull(Towns(sim, c).Refusal);
        Assert.All(sim.CreditOffers(c).Where(o => o.Lender == LenderKind.Bankers), o => Assert.NotNull(o.Refusal));
        Assert.Null(sim.CreditOffers(c).Single(o => o.Lender == LenderKind.Forced).Refusal);

        // Burghers where the lenders lived resent it.
        int burghers = sim.Data.PopClasses.IndexOf(sim.D.LenderClass);
        var g = sim.P(cap).Pops.FirstOrDefault(x => x.Class == burghers);
        if (g != null)
        {
            var b = new Breakdown();
            sim.SatisfactionTarget(cap, g, b);
            Assert.Contains(b.Lines, l => l.Value < 0 && l.Label.Contains("ruined"));
        }

        // Memory fades: after enough years the towns lend again.
        Run(sim, 365 * 2);
        Assert.NotNull(Towns(sim, c).Refusal);
        Assert.True(sim.C(c).Finance.DefaultMemory < f.DefaultMemory + 1e-9);
    }

    [Fact]
    public void DebasementPaysNowAndCostsLater()
    {
        var sim = Start(7, out int c);
        var f = sim.C(c).Finance;
        double treasury = sim.C(c).Treasury;
        double expected = sim.SeigniorageNow(c);
        Assert.True(expected > 0);
        var r = sim.Execute(new ChangeCoinageCmd(c, Debase: true));
        Assert.True(r.Ok, r.Text);
        Assert.Equal(treasury + expected, sim.C(c).Treasury, 6);
        Assert.Equal(1 - sim.D.DebaseStep, f.Coin, 6);
        Assert.Equal(1, sim.State.Finance.Debasements);

        Run(sim, 365);
        Assert.True(f.Prices > 1.1, $"prices {f.Prices}");
        Assert.True(f.Rents < f.Prices, "rents lag prices");
        Assert.True(sim.RealRents(c) < 0.95);

        int cap = sim.C(c).Capital;
        int nobles = sim.Data.PopClasses.IndexOf("nobles");
        int burghers = sim.Data.PopClasses.IndexOf("burghers");
        foreach (var g in sim.P(cap).Pops)
        {
            if (g.Class != nobles && g.Class != burghers) continue;
            var b = new Breakdown();
            sim.SatisfactionTarget(cap, g, b);
            double finance = b.Lines.Where(l => l.Label.StartsWith("Rents worth") || l.Label.StartsWith("Debased coin")).Sum(l => l.Value);
            Assert.True(finance < -0.01, $"class {g.Class}: finance satisfaction {finance}");
        }
        var cb = new Breakdown();
        sim.CountryMod(c, ModKeys.TaxEfficiency, cb);
        Assert.Contains(cb.Lines, l => l.Value < 0 && l.Label.Contains("Fixed dues"));

        // Restoring costs gold and lifts the coin a step.
        sim.C(c).Treasury += sim.RestoreCostNow(c) + 1;
        double cost = sim.RestoreCostNow(c);
        double before = sim.C(c).Treasury;
        Assert.True(sim.Execute(new ChangeCoinageCmd(c, Debase: false)).Ok);
        Assert.Equal(1, f.Coin, 6);
        Assert.Equal(before - cost, sim.C(c).Treasury, 6);
    }

    [Fact]
    public void FinanceIsDeterministicAndSurvivesSaveLoad()
    {
        Simulation Play(ulong seed)
        {
            var s = Start(seed, out int c);
            Borrow(s, c);
            s.Execute(new ChangeCoinageCmd(c, true));
            Run(s, 200);
            return s;
        }
        var a = Play(11);
        var b = Play(11);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Assert.NotEmpty(a.State.Countries[a.State.PlayerCountry].Finance.Loans);

        var json = SaveGame.Serialize(a);
        var loaded = SaveGame.Load(w.Data, json, out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(loaded.State));
        var la = a.State.Countries[a.State.PlayerCountry].Finance;
        var lb = loaded.State.Countries[loaded.State.PlayerCountry].Finance;
        Assert.Equal(la.Loans.Count, lb.Loans.Count);
        Assert.Equal(la.Loans[0].Principal, lb.Loans[0].Principal);
        Assert.Equal(la.Coin, lb.Coin);
        Run(a, 400);
        Run(loaded, 400);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(loaded.State));
    }
}
