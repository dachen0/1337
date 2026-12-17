using System.Reflection;
using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Wealth W3 part 2 (sim/Systems/WealthGuilds.cs; docs/design/wealth.md §22): bodies of masters where the data has them,
/// entry by a term and a fee, the council's decision after a plague, and the chest as a ledger holder. Constructed cases
/// in pairs on the same game; Earth for where the guilds stand; the generated world for the books and the save.
/// </summary>
[Collection("world")]
public class WealthGuildsTests
{
    static void NextMonth(Simulation sim) { do sim.Tick(); while (!sim.Date.IsFirstOfMonth); }

    static readonly BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    static object? Call(Simulation sim, string name, params object[] args) =>
        typeof(Simulation).GetMethods(Any).First(x => x.Name == name && x.GetParameters().Length == args.Length).Invoke(sim, args);

    static GameData? earthOn, generatedOn, generatedBands, generatedNoCustom;

    static GameData Generated(string defines) => GameData.Load(WorldFixture.WithDefines(
        new LayeredDataSource(Path.Combine(WorldFixture.FindRoot(), "data"), null, null), defines));

    static GameData EarthOn => earthOn ??= GameData.Load(WorldFixture.WithDefines(new LayeredDataSource(
        Path.Combine(WorldFixture.FindRoot(), "data"), null, WorldInfo.Find(WorldFixture.FindRoot(), "earth")), "{ \"wealth_bands\": true, \"wealth_guilds\": true }"));
    static GameData GeneratedOn => generatedOn ??= Generated("{ \"wealth_bands\": true, \"wealth_merchants\": true, \"wealth_guilds\": true }");
    static GameData GeneratedBands => generatedBands ??= Generated("{ \"wealth_bands\": true }");
    static GameData GeneratedNoCustom => generatedNoCustom ??= Generated("{ \"wealth_bands\": true, \"wealth_guilds\": true, \"guild_customs\": [] }");

    static void Books(Simulation sim, MoneyAccount acc, string when)
    {
        var bad = sim.CheckInvariants();
        Assert.True(bad.Count == 0, $"{when}: {string.Join("; ", bad.Take(3))}");
        double scale = 1 + sim.MoneyBalances().Sum(Math.Abs);
        foreach (double r in acc.Unexplained(sim)) Assert.True(Math.Abs(r) < 1e-9 * scale, $"unexplained {r} {when}");
    }

    // ------------------------------------------------------------------ where

    [SlowFact]
    public void GuildsStandOnlyWhereTheirCustomIs()
    {
        // Earth: a guild in every market town inside a custom's box with burghers enough, and in no other; Latin Europe has
        // them and Egypt, Iran, India and China have none (no custom is filled there). Wrong if a guild opens outside the
        // boxes, or a town inside them with burghers enough has none.
        var sim = Simulation.NewGame(EarthOn, 1);
        NextMonth(sim);
        Assert.True(sim.GuildCount > 0);
        var mm = sim.State.Money!.Markets;
        int inBox = 0;
        foreach (var mk in mm)
        {
            int p = mk.Town;
            if (p < 0 || sim.Map.Provinces[p].Sea) continue;
            var c = sim.GuildCustomAt(p);
            double burghers = Enumerable.Range(3, 3).Sum(b => sim.BandPeople(p, b));
            bool should = c != null && burghers >= sim.D.GuildMinBurghers;
            int g = sim.GuildOfTown(p);
            Assert.True(should == (g >= 0), $"town {sim.Map.Provinces[p].Name}: custom {c?.Id}, burghers {burghers:F1}, guild {g}");
            if (g >= 0) Assert.Equal(sim.D.GuildCustoms.IndexOf(c!), sim.GuildAt(g)!.Custom);
            if (c != null) inBox++;
        }
        Assert.True(inBox > 0);
        for (int i = 0; i < sim.GuildCount; i++)
        {
            var pr = sim.Map.Provinces[sim.GuildAt(i)!.Town];
            Assert.True(pr.Lat is >= 36 and <= 64 && pr.Lon is >= -10 and <= 25, $"guild at {pr.Name} ({pr.Lat}, {pr.Lon})");
        }
    }

    [Fact]
    public void WithNoCustomTheGuildStepChangesNothing()
    {
        // A pair on one seed: the bands alone, and the guilds on with no custom anywhere. After a January the people's
        // shares and every holder's metal are the same. Wrong if the guilds' step moves people or coin where there is no guild.
        var a = Simulation.NewGame(GeneratedBands, 2);
        var b = Simulation.NewGame(GeneratedNoCustom, 2);
        int start = a.State.Day;
        while (a.State.Day < start + 400) { a.Tick(); b.Tick(); }
        Assert.True(b.GuildsOn);
        Assert.Equal(0, b.GuildCount);
        Assert.Equal(a.State.Money!.Wealth!.People, b.State.Money!.Wealth!.People);
        Assert.Equal(a.MoneyBalances(), b.MoneyBalances());
        Assert.Equal(a.State.Money.Ledger!.Pops, b.State.Money.Ledger!.Pops);
    }

    // ------------------------------------------------------------------ entry

    /// <summary>A game with the guilds open, at a guild whose town has burghers in every band; two copies of it.</summary>
    static (Simulation A, Simulation B, int Guild) Pair(ulong seed)
    {
        var a = Simulation.NewGame(GeneratedOn, seed);
        NextMonth(a); NextMonth(a);
        Assert.True(a.GuildCount > 0);
        int i = Enumerable.Range(0, a.GuildCount).OrderByDescending(k => a.BandPeople(a.GuildAt(k)!.Town, 3)).First();
        var b = SaveGame.Load(GeneratedOn, SaveGame.Serialize(a), out _);
        // A month on in both, so the copy has the month's division (not saved: the wages step makes it each month).
        NextMonth(a); NextMonth(b);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        return (a, b, i);
    }

    static double Size(Simulation s, int p) => Enumerable.Range(3, 3).Sum(b => s.BandPeople(p, b));

    [Fact]
    public void NewcomersComeInAsJourneymenAndMastersAreMadeOnlyByPaying()
    {
        // A guild town whose burghers grew by a quarter since last year, whose journeymen hold no coin, and whose council the
        // guild holds: the newcomers are journeymen (the masters' share falls by the growth), the places masters leave go to
        // their sons and no further (no journeyman can pay), so the share is exactly s4 x keep less the vacancies the sons
        // do not fill. The pair: the same with the journeymen's coin, where some of them enter and pay the chest. Wrong if a
        // newcomer becomes a master on arrival, or anyone enters without paying.
        var (a, b, i) = Pair(1);
        foreach (var s in new[] { a, b })
        {
            var g = s.GuildAt(i)!;
            g.Council = true; g.Relief = 0;
            g.LastSize = Size(s, g.Town) * 0.75;
        }
        int p = a.GuildAt(i)!.Town, o = p * WealthState.Bands;
        var acc = a.EnsureMoneyAccount();
        // A's journeymen give all their coin to the town's market (booked), so they can pay no fee.
        var band = Holder.Band(p, 3);
        Call(a, "MoveValue", band, Holder.Market(a.MarketOf(p)), MoneyCause.Wages, a.CoinValue(band));
        Assert.Equal(0, a.CoinValue(band), 12);
        Assert.True(b.CoinValue(Holder.Band(p, 3)) > 0);
        double s4 = a.State.Money!.Wealth!.People[o + 4], keep = 0.75;
        double chestA = a.GuildChest(i), chestB = b.GuildChest(i), enteredA = a.GuildAt(i)!.Entered, enteredB = b.GuildAt(i)!.Entered, feesB = b.GuildAt(i)!.Fees;
        Call(a, "GuildYear", i); Call(b, "GuildYear", i);
        double s4n = s4 * keep, vacant = s4n / a.D.GuildCareerYears, sons = vacant * a.D.GuildKinShare;
        Assert.Equal(s4n - (vacant - sons), a.State.Money.Wealth.People[o + 4], 12);
        Assert.Equal(enteredA, a.GuildAt(i)!.Entered);
        var wb = b.State.Money!.Wealth!;
        Assert.True(wb.People[o + 4] > s4n - (vacant - sons) + 1e-9, $"with coin nobody entered: {wb.People[o + 4]}");
        Assert.True(b.GuildAt(i)!.Entered > enteredB && b.GuildAt(i)!.Fees > feesB);
        Assert.True(b.GuildChest(i) > chestB);
        foreach (var s in new[] { a, b })
        {
            var w = s.State.Money!.Wealth!;
            Assert.Equal(1, w.People[o + 3] + w.People[o + 4] + w.People[o + 5], 12);
        }
        Books(a, acc, "after the guild's year");
        Assert.True(a.GuildChest(i) >= chestA - 1e-9);
    }

    [Fact]
    public void AfterAPlagueEntryIsTheCouncilsDecision()
    {
        // The paired case the design asks for. A guild town whose burghers fell by 30% (a plague) and whose masters are below
        // the share its trade supports: where the guild holds the council the fee stays and the gap opens a term's share a
        // year; where it does not, the council cuts the fee for guild_relief_years and the term is waived, so more
        // journeymen become masters, each paying the cut fee. Wrong if both admit the same, the eased fee is not the cut, or
        // the guild that holds the council eases entry.
        var (a, b, i) = Pair(2);
        int p = a.GuildAt(i)!.Town, o = p * WealthState.Bands;
        foreach (var (s, council) in new[] { (a, true), (b, false) })
        {
            var g = s.GuildAt(i)!;
            g.Council = council; g.Relief = 0;
            g.LastSize = Size(s, p) / 0.7;
            var w = s.State.Money!.Wealth!;
            w.People[o + 4] = 0.2;
            w.People[o + 3] = 1 - 0.2 - w.People[o + 5];
        }
        double feeA = a.GuildFeeAHead(i), feeB = b.GuildFeeAHead(i);
        Assert.Equal(feeA, feeB, 12);
        var accA = a.EnsureMoneyAccount(); var accB = b.EnsureMoneyAccount();
        var ga = a.GuildAt(i)!; var gb = b.GuildAt(i)!;
        int plagues = ga.Plagues;
        double ea = ga.Entered, eb = gb.Entered;
        Call(a, "GuildYear", i); Call(b, "GuildYear", i);
        Assert.Equal(plagues + 1, ga.Plagues); Assert.Equal(plagues + 1, gb.Plagues);
        Assert.Equal(0, ga.Relief);
        Assert.Equal(b.D.GuildReliefYears - 1, gb.Relief);
        Assert.Equal(feeA * b.D.GuildPlagueFeeCut, b.GuildFeeAHead(i), 12);
        Assert.True(gb.Entered - eb > 2 * (ga.Entered - ea), $"eased {gb.Entered - eb}, kept {ga.Entered - ea}");
        Assert.True(b.State.Money!.Wealth!.People[o + 4] > a.State.Money!.Wealth!.People[o + 4] + 0.01);
        // The kept guild: no more than a term's share of the gap and the vacancies; journeymen pay the full fee for it.
        var c = a.D.GuildCustoms[ga.Custom];
        double size = Size(a, p), vacant = 0.2 / a.D.GuildCareerYears, open = vacant * (1 - a.D.GuildKinShare) + (a.D.BandPeopleBurghers[1] - 0.2) / c.ApprenticeYears;
        Assert.True(ga.Entered - ea <= open * size * (1 + 1e-9), $"kept guild admitted {ga.Entered - ea} of {open * size}");
        Books(a, accA, "kept"); Books(b, accB, "eased");
        // The next year with no plague: the eased council keeps easing for its years, the other still does not.
        foreach (var s in new[] { a, b }) s.GuildAt(i)!.LastSize = Size(s, p);
        Call(a, "GuildYear", i); Call(b, "GuildYear", i);
        Assert.Equal(plagues + 1, ga.Plagues); Assert.Equal(plagues + 1, gb.Plagues);
        Assert.Equal(b.D.GuildReliefYears - 2, gb.Relief);
    }

    // ------------------------------------------------------------------ the chest and the books

    [Fact]
    public void TheChestIsAHolderAndTheBooksClose()
    {
        // Two years with the guilds and the merchants on: fees and dues reach the chests and aid leaves them, all booked;
        // the ledger keeps a chest per guild at its town, the account explains every kind, and the burghers' shares sum to one.
        var sim = Simulation.NewGame(GeneratedOn, 3);
        var acc = sim.EnsureMoneyAccount();
        int start = sim.State.Day;
        while (sim.State.Day < start + 2 * 366 + 10) sim.Tick();
        Assert.True(sim.GuildCount > 0);
        double fees = 0, dues = 0, aid = 0, chests = 0;
        for (int i = 0; i < sim.GuildCount; i++)
        {
            var g = sim.GuildAt(i)!;
            fees += g.Fees; dues += g.Dues; aid += g.Aid;
            Assert.True(sim.GuildChest(i) >= 0);
            chests += sim.GuildChest(i);
            Assert.Equal(g.Town, sim.GuildTown(i));
        }
        Assert.True(fees > 0 && dues > 0 && aid > 0 && chests > 0, $"fees {fees} dues {dues} aid {aid} chests {chests}");
        Assert.True(sim.MoneyBalances()[(int)HolderKind.Guild] > 0);
        Books(sim, acc, "two years");
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    public void ASaveRunsOnInLockstep(ulong seed)
    {
        // The generated world with the merchants and the guilds on: saves before and after the guilds' first January run on
        // day by day with the game that was not saved.
        var a = Simulation.NewGame(GeneratedOn, seed);
        int start = a.State.Day;
        foreach (int at in new[] { 45, 400 + 17, 800 })
        {
            while (a.State.Day < start + at) a.Tick();
            Assert.True(a.GuildsOn && a.GuildCount > 0);
            var b = SaveGame.Load(GeneratedOn, SaveGame.Serialize(a), out _);
            Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
            for (int d = 1; d <= 40; d++)
            {
                a.Tick(); b.Tick();
                Assert.True(SaveGame.StateHash(a.State) == SaveGame.StateHash(b.State), $"saved on day {at}: diverged {d} days on");
            }
        }
    }
}
