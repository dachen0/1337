namespace Sim.Tests;

/// <summary>The population and food accounts (PopulationAccount.cs, FoodAccount.cs): pure observers that explain every person.</summary>
[Collection("world")]
public class PopulationAccountTests
{
    readonly WorldFixture w;
    public PopulationAccountTests(WorldFixture w) => this.w = w;

    static Simulation PlagueGame(WorldFixture w, bool accounts)
    {
        var sim = Simulation.NewGame(w.Data, 3);
        if (accounts) { sim.EnsurePopAccount(); sim.EnsureFoodAccount(); }
        // The most populous province, so the plague spreads and every flow is exercised within the run.
        int p = Enumerable.Range(0, sim.Map.Count).Where(q => !sim.Map.Provinces[q].Sea).MaxBy(sim.TotalPop);
        Assert.NotNull(sim.StartOutbreak("great_plague", p));
        return sim;
    }

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++)
        {
            sim.Tick();
            if (sim.FoodAcct != null && sim.Date.IsFirstOfMonth) sim.SampleFoodAccount();
        }
    }

    [Fact]
    public void AccountsChangeNoState()
    {
        var plain = PlagueGame(w, false);
        var counted = PlagueGame(w, true);
        Run(plain, 500);
        Run(counted, 500);
        Assert.Equal(SaveGame.StateHash(plain.State), SaveGame.StateHash(counted.State));
        Assert.True(counted.FoodAcct!.PersonMonths.Sum() > 0);
    }

    [Fact]
    public void FlowsExplainEveryProvince()
    {
        var sim = PlagueGame(w, true);
        var start = Enumerable.Range(0, sim.Map.Count).Select(sim.TotalPop).ToArray();
        Run(sim, 500);
        var acc = sim.PopAccount!;
        double plague = 0, natural = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            double flows = 0;
            for (int c = 0; c < acc.Causes; c++) flows += acc.Flow[c][p];
            Assert.True(Math.Abs(sim.TotalPop(p) - start[p] - flows) < 1e-6, $"province {p}: {sim.TotalPop(p) - start[p]} changed, flows {flows}");
            plague += acc.Flow[(int)PopFlow.Disease0 + sim.Data.Diseases.IndexOf("great_plague")][p];
            natural += acc.Flow[(int)PopFlow.Natural][p];
        }
        Assert.True(plague < 0, "the plague killed people and the account counted them");
        Assert.True(natural > 0, "natural increase is counted");
    }

    [Fact]
    public void FoodBalanceIsGrownLessEatenAndSpoiledPlusMoved()
    {
        var sim = PlagueGame(w, true);
        double transit0 = sim.FoodInTransit();
        Run(sim, 400);
        var f = sim.FoodAcct!;
        double grown = f.Grown.Sum(), eaten = f.Eaten.Sum();
        Assert.True(grown > 0 && eaten > 0, "a harvest came in and people ate");
        // Food is neither made nor lost on the routes: what moved between provinces sums to what the markets have on the
        // road at the end less what they had at the start (grain bought abroad is counted apart).
        double moved = sim.FoodInTransit() - transit0;
        for (int p = 0; p < sim.Map.Count; p++) moved += sim.FoodStock(p) - f.StockAtReset[p] - f.Grown[p] - f.Bought[p] + f.Eaten[p] + f.Spoiled[p];
        Assert.True(Math.Abs(moved) < 1e-6 * Math.Max(1, eaten), $"world's net trade {moved}");
    }
}
