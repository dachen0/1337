using Sim.Data;
using Sim.State;
using Xunit.Abstractions;

namespace Sim.Tests;

/// <summary>
/// Two councillors' opinions on one peace offer, as a shadow (docs/design/court.md step 2; Counsel.cs, CounselLog.cs):
/// they read the state and change nothing, the chancellor's forecast of a ceded seat mirrors what the realm then does,
/// an empty office gives no advice, and the ledger follows both courses when a game is branched from one save.
/// </summary>
[Collection("world")]
public class CounselTests
{
    readonly WorldFixture w;
    readonly ITestOutputHelper output;
    public CounselTests(WorldFixture w, ITestOutputHelper output) { this.w = w; this.output = output; }

    /// <summary>A war in which the attacker occupies the seat of one of the defender's lords, the lord holding other land too.</summary>
    static (Simulation Sim, War War, int A, int B, int Seat, Lord Lord) Scene(GameData data, ulong seed)
    {
        var sim = Simulation.NewGame(data, seed);
        foreach (var l in sim.State.Realm.Lords.Where(l => l.Alive && sim.HoldingsOf(l.Id).Count >= 2).OrderByDescending(l => sim.HoldingsOf(l.Id).Count).ThenBy(l => l.Id))
        {
            int b = l.Realm;
            int a = sim.NeighborCountries(b).Where(x => sim.CannotDeclareWar(x, b) == null).OrderBy(x => x).DefaultIfEmpty(-1).First();
            if (a < 0 || sim.OfficeHolder(b, Office.Treasurer) == null) continue;
            Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
            var war = sim.WarBetween(a, b)!;
            sim.SetController(l.Seat, a);
            return (sim, war, a, b, l.Seat, l);
        }
        throw new InvalidOperationException("No lord with a seat and other land in the test world");
    }

    [Fact]
    public void ReadingAdviceChangesNothing()
    {
        var (sim, war, a, b, seat, _) = Scene(w.Data, 1);
        string before = SaveGame.StateHash(sim.State);
        var advice = sim.AdvisePeace(b, war, a, new PeaceTerms(a, new[] { seat }, Gold: 10, TributeYears: 2));
        sim.AdvisePeace(a, war, b, PeaceTerms.White(b));
        Assert.Equal(before, SaveGame.StateHash(sim.State));
        Assert.Null(advice.Treasurer.NoAdvice);
        Assert.Null(advice.Chancellor.NoAdvice);
    }

    /// <summary>A game run with the ledger on ends in the same state as one without it (pinned format version, as the golden hashes are).</summary>
    [Fact]
    public void HashUnchangedWithAdvice()
    {
        // Seed 3 since structures (wars from pressures, not temperaments): seed 5 has no peace offer in three years.
        var plain = Simulation.NewGame(w.Data, 3);
        var shadowed = Simulation.NewGame(w.Data, 3);
        var log = shadowed.CounselLog = new CounselLog();
        for (int i = 0; i < 3 * 365; i++)
        {
            plain.Tick();
            shadowed.Tick();
            log.Observe(shadowed);
        }
        plain.State.Version = shadowed.State.Version = 5;
        Assert.Equal(SaveGame.StateHash(plain.State), SaveGame.StateHash(shadowed.State));
        Assert.NotEmpty(log.Entries);
        Assert.Contains(log.Entries, e => e.Accepted != null);
        output.WriteLine($"{log.Entries.Count} offers advised in three years, {log.Entries.Count(e => e.Accepted == true)} accepted");
    }

    [Fact]
    public void TheForecastOfACededSeatMirrorsTheRealm()
    {
        var (sim, war, a, b, seat, lord) = Scene(w.Data, 1);
        var terms = new PeaceTerms(a, new[] { seat });
        var advice = sim.AdvisePeace(b, war, a, terms);
        var lf = Assert.Single(advice.Chancellor.Land);
        Assert.True(lf.Seat);
        Assert.Equal(0, lf.CrownNow);                // occupied: nothing reaches our crown now
        Assert.True(lf.CrownTitle > 0);              // but the title is worth something
        Assert.Equal(lord.Id, lf.HolderAfter);       // the lord goes over with its seat
        Assert.Equal(sim.RealmType(a).Privileges, lf.PrivilegesAfter);
        var others = sim.HoldingsOf(lord.Id).Where(p => p != seat).ToList();
        Assert.Equal(others.OrderBy(p => p), advice.Chancellor.Separated.Select(s => s.Province).OrderBy(p => p));

        sim.ApplyPeace(war, a, b, terms);
        sim.Tick(); // the holdings follow their seats (SyncHoldings, daily)
        Assert.Equal(a, lord.Realm);
        Assert.Equal(lord.Id, sim.State.Provinces[seat].Holder);
        Assert.Equal(lf.PrivilegesAfter, lord.Privileges);
        var sp = sim.Split(seat);
        Assert.Equal(lf.GripAfter, sp.Grip, 6);
        Assert.Equal(lf.OwedAfter, sp.Owed, 6);
        Assert.Equal(lf.ShareAfter, sp.Crown, 6);
        foreach (var s in advice.Chancellor.Separated)
        {
            Assert.Equal(b, sim.State.Provinces[s.Province].Owner);
            Assert.Equal(-1, sim.State.Provinces[s.Province].Holder);
            Assert.Equal(s.GripAfter, sim.Split(s.Province).Grip, 6);
        }
        output.WriteLine($"Seat: predicted crown share {lf.ShareAfter:F4} (grip {lf.GripAfter:F3}, owed {lf.OwedAfter:F3}); actual {sp.Crown:F4}; " +
                         $"output then {lf.Output:F2}, now {sim.ProvinceOutput(seat):F2}");
    }

    [Fact]
    public void AnEmptyOfficeGivesNoAdvice()
    {
        var (sim, war, a, b, seat, _) = Scene(w.Data, 1);
        // Everyone at the court leaves for the enemy's: no council, no treasurer, no chancellor.
        foreach (var ch in sim.State.Characters.Where(c => c.Alive && c.Country == b && c.Id != sim.State.Countries[b].Ruler)) ch.Country = a;
        foreach (var ch in sim.Council(b).ToList()) ch.Country = a;
        Assert.Null(sim.OfficeHolder(b, Office.Treasurer));
        var advice = sim.AdvisePeace(b, war, a, new PeaceTerms(a, new[] { seat }));
        Assert.NotNull(advice.Treasurer.NoAdvice);
        Assert.NotNull(advice.Chancellor.NoAdvice);
        Assert.Empty(advice.Treasurer.Accept);
        Assert.Empty(advice.Chancellor.Land);
        Assert.Null(advice.Treasurer.Prefers);
        Assert.Null(advice.Chancellor.Prefers);
    }

    /// <summary>
    /// The alternative history: one save, two branches. In one the defender cedes its occupied lord's seat, in the other
    /// it fights on. The ledger in each follows the course taken; the forecasts are compared with what happened.
    /// </summary>
    [Fact]
    public void BranchesFromOneSaveFollowEachCourse()
    {
        var (sim, war, a, b, seat, lord) = Scene(w.Data, 2);
        var terms = new PeaceTerms(a, new[] { seat });
        string save = SaveGame.Serialize(sim);
        var results = new List<(string Course, CounselEntry Entry)>();
        foreach (bool accept in new[] { true, false })
        {
            var s = SaveGame.Load(w.Data, save, out _);
            var log = s.CounselLog = new CounselLog();
            var wr = s.FindDispute(war.Id)!;
            var e = log.Offered(s, wr, a, b, terms);
            log.Answered(s, e, accept, accept ? "Accepted in this branch" : "Refused in this branch");
            if (accept) s.ApplyPeace(wr, a, b, terms);
            for (int i = 0; i < 400; i++) { s.Tick(); log.Observe(s); }
            results.Add((accept ? "accept" : "refuse", e));
        }
        var acc = results[0].Entry;
        var refuse = results[1].Entry;
        // Same advice in both branches: it was read from the same state.
        Assert.Equal(acc.Advice.Treasurer.CashAccept, refuse.Advice.Treasurer.CashAccept);
        Assert.Equal(acc.Advice.Chancellor.Lasting, refuse.Advice.Chancellor.Lasting);
        // The accepted branch: the holder the chancellor predicted holds the seat a day later.
        Assert.All(acc.Land, o => Assert.True(o.HolderMatch, $"province {o.Province}: holder {o.Holder}"));
        Assert.NotNull(acc.Cash);
        Assert.NotNull(refuse.Cash);
        Assert.NotNull(acc.ReceiptsAt[0]);
        foreach (var (course, e) in results)
        {
            var t = e.Advice.Treasurer;
            output.WriteLine($"{course}: treasury then {t.Treasury:F1}, net a month {t.Net:F2} over {t.Months} months; " + string.Join("; ", t.Accept.Select(f => $"{f.Label} {f.Value:F1}")));
            output.WriteLine($"{course}: cash at {new Date(t.Horizon).ToShort()} forecast {t.Cash(e.Taken):F1} (accept {t.CashAccept:F1}, continue {t.CashContinue:F1}, truce {t.CashTruce:F1}), " +
                             $"actual {e.Cash:F1} ({e.Settlement}, borrowed {e.Borrowed:F1}); receipts from the land in a year {e.ReceiptsAt[0]:F1}, forecast {12 * e.ForecastReceipts:F1}; " +
                             $"treasurer prefers {t.Prefers?.ToString() ?? "nothing"}, chancellor {e.Advice.Chancellor.Prefers?.ToString() ?? "nothing"} ({e.Advice.Chancellor.Lasting:+0.0;-0.0} a month)");
        }
    }
}
