using System.Reflection;
using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// The ledger when a holder ends (money.md L5, wealth.md §2): each end is constructed, then the books must close every
/// month after it. The first is the fault found at W1's merge: a sum owed to a market kept the market's old number
/// through a re-forming of the markets, so the payment landed past the end of the list and the next re-forming dropped it
/// (seed 1: metal short of the books from 1 January 1392 with the bands, 1417 with the ledger alone).
/// </summary>
[Collection("world")]
public class LedgerEndsTests
{
    readonly WorldFixture w;
    static GameData? dataLedger, dataBands;

    public LedgerEndsTests(WorldFixture fixture) { w = fixture; }

    GameData DataLedger => dataLedger ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"ledger_enabled\": true }"));
    GameData DataBands => dataBands ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"wealth_bands\": true }"));

    static void NextMonth(Simulation sim) { do sim.Tick(); while (!sim.Date.IsFirstOfMonth); }

    /// <summary>Runs a month at a time with the invariants (the books per metal among them) and the money account checked.</summary>
    static void Closes(Simulation sim, MoneyAccount acc, int months, string what)
    {
        for (int i = 0; i < months; i++)
        {
            NextMonth(sim);
            var bad = sim.CheckInvariants();
            Assert.True(bad.Count == 0, $"{what}, {sim.Date}: {string.Join("; ", bad.Take(3))}");
            var u = acc.Unexplained(sim);
            double scale = 1 + sim.MoneyBalances().Sum(Math.Abs);
            foreach (double x in u) Assert.True(Math.Abs(x) < 1e-9 * scale, $"{what}: unexplained {x} on {sim.Date}");
        }
    }

    static object? Call(Simulation sim, string name, params object[] args)
    {
        var m = typeof(Simulation).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .First(x => x.Name == name && x.GetParameters().Length == args.Length);
        return m.Invoke(sim, args);
    }

    /// <summary>A lord with an empty chest that owes <paramref name="gold"/> to market <paramref name="m"/>.</summary>
    static Lord OwingLord(Simulation sim, int m, double gold)
    {
        var l = sim.State.Realm.Lords.First(x => x.Alive && sim.HoldingsOf(x.Id).Count > 0);
        var lord = Holder.Lord(l.Id);
        sim.Pay(lord, Holder.Market(sim.MarketOf(l.Seat)), MoneyCause.LordHousehold, sim.CoinValue(lord) * 2); // the chest emptied (the rest owed to its own market)
        sim.Pay(lord, Holder.Market(m), MoneyCause.LordUpkeep, gold);
        Assert.True(sim.OwedBy(lord) >= gold * 0.999, "the lord owes");
        return l;
    }

    [Fact]
    public void AMarketThatLosesItsTownPassesOnWhatIsOwedToIt()
    {
        foreach (var data in new[] { DataLedger, DataBands })
        {
            var sim = Simulation.NewGame(data, 1);
            var acc = sim.EnsureMoneyAccount();
            NextMonth(sim);
            var mm = sim.State.Money!;
            int last = mm.Markets.Count - 1, town = mm.Markets[last].Town;
            var itsLand = Enumerable.Range(0, sim.Map.Count).Where(p => sim.MarketOf(p) == last).ToHashSet();
            var l = OwingLord(sim, last, 5);
            // The town is emptied (a plague, a sack) and the markets re-form at the next new year without it.
            sim.State.Provinces[town].Pops.Clear();
            sim.State.Markets!.FormedYear = sim.Date.Year - 50;
            int count = mm.Markets.Count;
            while (sim.Date.Month != 1) NextMonth(sim);
            NextMonth(sim);
            Assert.DoesNotContain(sim.State.Money!.Markets, m => m.Town == town); // the market is gone
            // What the lord owes now names the market that took the old market's land, within the list.
            var owed = sim.State.Money!.Ledger!.Owed.Where(o => o.PayerKind == (byte)HolderKind.Lord && o.Payer == l.Id && o.PayeeKind == (byte)HolderKind.Market).ToList();
            foreach (var o in owed)
            {
                Assert.InRange(o.Payee, 0, sim.State.Money.Markets.Count - 1);
                if (o.Cause == (byte)MoneyCause.LordUpkeep) Assert.Contains(itsLand, p => sim.MarketOf(p) == o.Payee);
            }
            // The lord is paid and settles; then two more re-formings, and the books close throughout.
            sim.Pay(Holder.Crown(l.Realm), Holder.Lord(l.Id), MoneyCause.Grants, 50);
            Assert.Empty(sim.CheckInvariants());
            for (int k = 0; k < 2; k++)
            {
                sim.State.Markets!.FormedYear = sim.Date.Year - 50;
                Closes(sim, acc, 12, $"markets re-formed (with {(sim.WealthOn ? "the bands" : "the ledger alone")}, {count} markets before)");
            }
        }
    }

    [Fact]
    public void ARealmAnnexedHandsOnItsChestAndItsDebts()
    {
        var sim = Simulation.NewGame(DataBands, 2);
        var acc = sim.EnsureMoneyAccount();
        NextMonth(sim);
        var alive = sim.State.Countries.Where(c => c.Alive && sim.ProvincesOf(c.Id).Count > 0).ToList();
        var small = alive.OrderBy(c => sim.ProvincesOf(c.Id).Count).ThenBy(c => c.Id).First();
        var big = alive.First(c => c.Id != small.Id);
        // It owes its capital's market before it falls.
        sim.Pay(Holder.Crown(small.Id), Holder.Market(sim.MarketOf(small.Capital)), MoneyCause.LordHousehold, sim.CoinValue(Holder.Crown(small.Id)) * 2);
        foreach (int p in sim.ProvincesOf(small.Id).ToList()) sim.TransferProvince(p, big.Id);
        Call(sim, "Annex", small.Id, big.Id, false);
        Closes(sim, acc, 14, "a realm annexed");
    }

    [Theory]
    [InlineData(LordEnd.Escheat)]
    [InlineData(LordEnd.Confiscated)]
    [InlineData(LordEnd.Returned)]
    [InlineData(LordEnd.Landless)]
    public void ALordshipThatEndsPassesOnItsChest(LordEnd why)
    {
        var sim = Simulation.NewGame(DataBands, 3);
        var acc = sim.EnsureMoneyAccount();
        NextMonth(sim);
        var rich = sim.State.Realm.Lords.Where(x => x.Alive && sim.HoldingsOf(x.Id).Count > 0).OrderByDescending(x => sim.CoinValue(Holder.Lord(x.Id))).ThenBy(x => x.Id).First();
        var poor = OwingLord(sim, sim.MarketOf(sim.State.Realm.Lords.First(x => x.Alive && x.Id != rich.Id).Seat), 3);
        Call(sim, "EndLord", rich, why);
        if (poor.Alive) Call(sim, "EndLord", poor, why);
        Assert.Equal(0, sim.CoinValue(Holder.Lord(rich.Id)), 9);
        Closes(sim, acc, 14, $"lordships ended ({why})");
    }

    [Fact]
    public void ACompanyDissolvedScattersItsPurse()
    {
        var sim = Simulation.NewGame(DataBands, 1);
        var acc = sim.EnsureMoneyAccount();
        NextMonth(sim);
        int months = 0;
        while ((sim.State.Musters?.Companies.Count ?? 0) == 0 && months++ < 240) NextMonth(sim);
        Assert.NotEmpty(sim.State.Musters!.Companies);
        foreach (var co in sim.State.Musters!.Companies.ToList()) Call(sim, "Dissolve", co, "a test");
        Assert.Empty(sim.State.Money!.Ledger!.Companies.Where(c => c.Silver != 0 || c.Gold != 0));
        Closes(sim, acc, 6, "companies dissolved");
    }

    [Fact]
    public void ABandEmptiedByPlagueLeavesItsCoinOnTheBooks()
    {
        var sim = Simulation.NewGame(DataBands, 2);
        var acc = sim.EnsureMoneyAccount();
        NextMonth(sim);
        int p = Enumerable.Range(0, sim.Map.Count).Where(q => !sim.Map.Provinces[q].Sea && sim.BandCoin(q, 2) > 0).OrderByDescending(q => sim.BandCoin(q, 2)).First();
        double before = 0;
        for (int b = 0; b < WealthState.Bands; b++) before += sim.BandCoin(p, b);
        Assert.True(before > 0);
        sim.State.Provinces[p].Pops.Clear(); // everyone dies
        Closes(sim, acc, 14, "a province emptied");
        double after = 0;
        for (int b = 0; b < WealthState.Bands; b++) after += sim.BandCoin(p, b);
        Assert.True(after < before, $"the dead's coin stays with no one to spend it: {before} then {after}");
    }
}

/// <summary>The rising machinery's ends (review 3 asked for the secession path): the rebels' chests pass to the rebel crown.</summary>
[Collection("world")]
public class LedgerRisingTests
{
    readonly WorldFixture w;
    static GameData? dataBands;

    public LedgerRisingTests(WorldFixture fixture) { w = fixture; }

    GameData DataBands => dataBands ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"wealth_bands\": true }"));

    static void NextMonth(Simulation sim) { do sim.Tick(); while (!sim.Date.IsFirstOfMonth); }

    [Fact]
    public void ASecessionMovesTheRebelsChestsAndTheBooksClose()
    {
        var sim = Simulation.NewGame(DataBands, 4);
        var acc = sim.EnsureMoneyAccount();
        NextMonth(sim);
        int crowns = sim.State.Countries.Count, rebel = -1;
        Lord? l = null;
        foreach (var x in sim.State.Realm.Lords.Where(x => x.Alive && sim.HoldingsOf(x.Id).Count > 0).OrderByDescending(x => sim.Balance(Holder.Lord(x.Id), Metal.Silver)).ThenBy(x => x.Id).ToList())
        {
            rebel = sim.StartRevolt(x.Id); // the first lord who can rise (an adult head, a seat away from the capital)
            if (rebel >= 0) { l = x; break; }
        }
        Assert.NotNull(l);
        Assert.True(rebel >= crowns, "a rebel crown is made");
        Assert.False(l.Alive);
        Assert.Equal(0, sim.CoinValue(Holder.Lord(l.Id)), 9); // its coin went to the rebel crown, not copied
        for (int i = 0; i < 24; i++)
        {
            NextMonth(sim);
            var bad = sim.CheckInvariants();
            Assert.True(bad.Count == 0, $"a secession, {sim.Date}: {string.Join("; ", bad.Take(3))}");
            var u = acc.Unexplained(sim);
            double scale = 1 + sim.MoneyBalances().Sum(Math.Abs);
            foreach (double x in u) Assert.True(Math.Abs(x) < 1e-9 * scale, $"a secession: unexplained {x} on {sim.Date}");
        }
    }
}
