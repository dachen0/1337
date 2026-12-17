using System.Linq;
using Sim.Data;
using Sim.State;
using Xunit;
using Xunit.Abstractions;

namespace Sim.Tests;

/// <summary>
/// Ties, v1 item 2 (docs/design/orders.md "As built: ties, item 2"; sim/Systems/TiesLog.cs, TiesPeace.cs,
/// TiesRefusal.cs): the log of ended ties and its read-out, a peace's tie term on and off, refusal at an opening against
/// a busy overlord (paired with openings off), the battle clause, a refused call, and a tie beyond the search saved.
/// </summary>
public class TiesLogTests : IClassFixture<WorldFixture>
{
    readonly WorldFixture w;
    readonly ITestOutputHelper output;

    public TiesLogTests(WorldFixture w, ITestOutputHelper output)
    {
        this.w = w;
        this.output = output;
    }

    const string On = "\"realm_ties_enabled\": true";
    const string V1 = "\"realm_ties_enabled\": true, \"tie_openings_enabled\": false, \"tie_battle_clause\": false";

    /// <summary>The largest realm A and four neighbours: B does homage, C pays tribute until <paramref name="until"/>, D sends
    /// gifts, E is free (an enemy for A elsewhere).</summary>
    (GameData Data, string A, string B, string C, string D, string E) World(string defines, string until = "1345.1.1")
    {
        var sim = Simulation.NewGame(w.Data, 1);
        var a = sim.State.Countries.Where(c => c.Alive).OrderByDescending(c => sim.ProvincesOf(c.Id).Count).ThenBy(c => c.Id).First();
        var near = new SortedSet<int>();
        foreach (int p in sim.ProvincesOf(a.Id))
            foreach (int q in sim.Map.Provinces[p].Neighbors)
                if (sim.State.Provinces[q].Owner is int o && o >= 0 && o != a.Id) near.Add(o);
        var n = near.Take(3).Select(i => sim.State.Countries[i].Tag).ToList();
        Assert.Equal(3, n.Count);
        n.Add(sim.State.Countries.First(c => c.Alive && c.Id != a.Id && !n.Contains(c.Tag)).Tag);
        string dip = $$"""
            { "homages": [ { "overlord": "{{a.Tag}}", "subject": "{{n[0]}}", "since": "1330.1.1" } ],
              "tributes": [ { "payer": "{{n[1]}}", "receiver": "{{a.Tag}}", "share": 0.08, "since": "1332.1.1", "until": "{{until}}" } ],
              "ties": [ { "id": "test:gifts", "overlord": "{{a.Tag}}", "subject": "{{n[2]}}", "grade": "gifts", "sent": "coin", "since": "1320.1.1" } ] }
            """;
        var src = new MemoryDataSource(w.Source);
        src.Put(HistorySetupData.DiplomacyPath, dip);
        src.Put("common/defines/99_test_defines.json", "{ " + defines + " }");
        return (GameData.Load(src), a.Tag, n[0], n[1], n[2], n[3]);
    }

    static int Id(Simulation sim, string tag) => sim.State.Countries.First(c => c.Tag == tag).Id;
    static void NextMonth(Simulation sim) { do sim.Tick(); while (!sim.Date.IsFirstOfMonth); }

    // ------------------------------------------------------------------ the log

    /// <summary>
    /// Each end is logged with its reason and the tie's record: a renounced homage (Renounced), a war between the two ends
    /// (War), a peace-term tribute whose years ran out (TermRanOut), and the ties a death opens (renewed lower or not
    /// renewed). The log agrees with the counts, each entry's life and money are consistent, and the invariants hold.
    /// </summary>
    [Fact]
    public void TheLogRecordsEachEndWithItsReason()
    {
        var (data, at, bt, ct, dt, _) = World(On, until: "1337.6.1");
        var sim = Simulation.NewGame(data, 5);
        int a = Id(sim, at), b = Id(sim, bt), c = Id(sim, ct), d = Id(sim, dt);
        var ts = sim.State.Diplomacy.Ties!;
        Assert.True(ts.LogFromStart);
        for (int i = 0; i < 3; i++) NextMonth(sim);
        Assert.True(sim.Execute(new RenounceTieCmd(b, sim.TiesOwedBy(b).Single().Id)).Ok);
        var gifts = sim.TiesOwedBy(d).Single(x => x.Overlord == a);
        sim.StartWar(a, d, WarAimKind.Conquest, sim.ProvincesOf(d).Take(1).ToList(), callAllies: false);
        for (int i = 0; i < 4; i++) NextMonth(sim);
        Assert.Contains(ts.Ended, e => e.Subject == b && e.Why == TieEndReason.Renounced && e.Grade == TieGrade.Service);
        Assert.Contains(ts.Ended, e => e.TieId == gifts.Id && e.Why == TieEndReason.War && e.Grade == TieGrade.Gifts);
        var term = Assert.Single(ts.Ended, e => e.Subject == c && e.Grade == TieGrade.Tribute);
        Assert.Equal(TieEndReason.TermRanOut, term.Why);
        Assert.True(term.Paid > 0 && term.Paid <= term.Due + 1e-9, $"paid {term.Paid} of {term.Due}");

        // A death opens the overlord's remaining ties; whatever ends at the renewal is logged as such.
        sim.Kill(sim.RulerOf(a)!, DeathCause.Natural);
        for (int i = 0; i < 9; i++) NextMonth(sim);
        Assert.Equal(ts.Counts.Ended, ts.Ended.Count(e => e.Why != TieEndReason.RenewedLower));
        Assert.Equal(ts.Counts.RenewedLower, ts.Ended.Count(e => e.Why == TieEndReason.RenewedLower));
        foreach (var e in ts.Ended)
        {
            Assert.True(e.Made <= e.Ended && e.Paid >= 0 && e.Due >= 0, $"tie {e.TieId}");
            output.WriteLine($"{e.TieId} {e.Grade} {e.Why}: {new Date(e.Made)}-{new Date(e.Ended)}, paid {e.Paid:F1} of {e.Due:F1}, days {e.Days:F0}, strength {e.Strength:F2}");
        }
        Assert.Empty(sim.CheckInvariants());
    }

    /// <summary>The read-out widens from the cell to the grade to all ties until tie_outlook_min_ended have ended.</summary>
    [Fact]
    public void TheOutlookWidensUntilEnoughHaveEnded()
    {
        var (data, _, _, _, _, _) = World(On);
        var sim = Simulation.NewGame(data, 2);
        var ts = sim.State.Diplomacy.Ties!;
        Assert.Equal(5, sim.D.TieOutlookMinEnded);
        // Five tribute ties near and weak, of two years each, paying half; one gifts tie far.
        for (int i = 0; i < 5; i++)
            ts.Ended.Add(new EndedTie { TieId = 1000 + i, Grade = TieGrade.Tribute, Days = 10, Strength = 0.1, Made = 0, Ended = 730, Paid = 5, Due = 10, Why = TieEndReason.Refused });
        ts.Ended.Add(new EndedTie { TieId = 2000, Grade = TieGrade.Gifts, Days = 120, Strength = 2, Made = 0, Ended = 3650, Paid = 1, Due = 1, Why = TieEndReason.War });
        var cell = sim.TieOutlookFor(TieGrade.Tribute, 10, 0.1);
        Assert.Equal(("grade, days and strength", 5), (cell.Pool, cell.Ended));
        var grade = sim.TieOutlookFor(TieGrade.Tribute, 80, 0.1); // another days bin: too few there, the grade has five
        Assert.Equal("grade", grade.Pool);
        Assert.True(grade.Ended >= 5);
        var all = sim.TieOutlookFor(TieGrade.Gifts, 120, 2); // one gifts tie ended: all ties
        Assert.Equal("all", all.Pool);
        Assert.True(all.Ended >= 6);
        output.WriteLine(sim.TieOutlookLine(cell));
        output.WriteLine(sim.TieOutlookLine(all));
    }

    // ------------------------------------------------------------------ the peace term

    /// <summary>
    /// A peace's tie term: on, a tribute tie with an end date and a service tie with its homage; off, the tribute term is
    /// years of tribute (TributeDue) and the service term a homage. Either way the peace is not white.
    /// </summary>
    [Fact]
    public void APeacesTieTermMakesATieOnAndTributeOff()
    {
        foreach (bool on in new[] { true, false })
        {
            var (data, at, _, _, _, et) = World(on ? On : "\"realm_ties_enabled\": false");
            var sim = Simulation.NewGame(data, 3);
            int a = Id(sim, at), e = Id(sim, et);
            var term = new TieTerm(TieGrade.Tribute, 0.1, 5);
            Assert.False(new PeaceTerms(a, System.Array.Empty<int>(), Tie: term).IsWhite);
            sim.ApplyTieTerm(e, a, term);
            if (on)
            {
                var t = Assert.Single(sim.TiesOwedBy(e), x => x.Overlord == a);
                Assert.Equal((TieGrade.Tribute, TieOrigin.Peace), (t.Grade, t.Origin));
                Assert.InRange(t.Until - sim.State.Day, 5 * 365 - 31, 5 * 365 + 31);
                Assert.Empty(sim.State.Diplomacy.Tributes);
            }
            else
            {
                var due = Assert.Single(sim.State.Diplomacy.Tributes, x => x.Payer == e && x.Receiver == a);
                Assert.True(due.Monthly > 0);
                Assert.Null(sim.State.Diplomacy.Ties);
            }
            var (data2, _, _, _, _, _) = World(on ? On : "\"realm_ties_enabled\": false");
            var s2 = Simulation.NewGame(data2, 3);
            s2.ApplyTieTerm(Id(s2, et), Id(s2, at), new TieTerm(TieGrade.Service, sim.D.HomageShare, 0));
            Assert.Contains(s2.State.Diplomacy.Homages, h => h.Subject == Id(s2, et) && h.Overlord == Id(s2, at));
            if (on) Assert.Contains(s2.TiesOwedBy(Id(s2, et)), x => x.Grade == TieGrade.Service);
            NextMonth(sim);
            NextMonth(s2);
            Assert.Empty(sim.CheckInvariants());
            Assert.Empty(s2.CheckInvariants());
        }
    }

    // ------------------------------------------------------------------ openings (paired)

    /// <summary>
    /// The overlord goes to war elsewhere: with openings on, its committed share rises with the enemy's strength, the
    /// subject has an opening (at war elsewhere) and weighs its sum at the next due; with item 1's rule (openings off) the
    /// war frees a fixed share and nothing is weighed before the year.
    /// </summary>
    [Fact]
    public void ABusyOverlordOpensTheQuestionOnlyWithOpenings()
    {
        foreach (bool openings in new[] { true, false })
        {
            var (data, at, _, ct, _, et) = World(openings ? On : V1);
            var sim = Simulation.NewGame(data, 4);
            int a = Id(sim, at), c = Id(sim, ct), e = Id(sim, et);
            var t = sim.TiesOwedBy(c).Single(x => x.Overlord == a);
            NextMonth(sim);
            sim.StartWar(e, a, WarAimKind.Conquest, sim.ProvincesOf(a).Take(1).ToList(), callAllies: false);
            NextMonth(sim);
            double committed = sim.TieCommitted(a);
            var ops = sim.TieOpenings(t);
            if (openings)
            {
                Assert.InRange(committed, 1e-6, 1);
                Assert.Contains(ops, x => x.Kind == WarOccasionKind.AtWarElsewhere);
            }
            else Assert.Equal(1 - sim.D.TieWarFree, committed, 9);
            int weighs = sim.State.Diplomacy.Ties!.Counts.OpeningWeighs;
            for (int i = 0; i < 3 * t.EveryMonths + 1; i++) NextMonth(sim);
            int after = sim.State.Diplomacy.Ties!.Counts.OpeningWeighs;
            output.WriteLine($"openings {openings}: committed {committed:F2}, openings [{string.Join(", ", ops.Select(x => x.Kind))}], weighs at openings {after - weighs}, refusals there {sim.State.Diplomacy.Ties!.Counts.OpeningRefusals}");
            if (openings) Assert.True(after > weighs || sim.TieById(t.Id) == null, "the subject weighs at the opening");
            else Assert.Equal(0, after);
            Assert.Empty(sim.CheckInvariants());
        }
    }

    // ------------------------------------------------------------------ the battle clause (paired)

    /// <summary>A new ruler whose ties are not yet renewed pulls less until they are, or (clause on) until he wins a battle.</summary>
    [Fact]
    public void ANewRulerWhoWinsABattleIsHeldAsRenewed()
    {
        foreach (bool clause in new[] { true, false })
        {
            var (data, at, _, _, _, _) = World(clause ? On : V1);
            var sim = Simulation.NewGame(data, 6);
            int a = Id(sim, at);
            NextMonth(sim);
            sim.Kill(sim.RulerOf(a)!, DeathCause.Natural);
            sim.Tick();
            double before = sim.TieRulerFactor(a, out string why);
            Assert.True(before < 1, $"a new ruler with open ties: {before} ({why})");
            sim.TieBattleWon(new[] { a });
            double after = sim.TieRulerFactor(a, out _);
            Assert.Equal(clause ? 1 : before, after, 9);
            Assert.True(sim.TieWonSince(a, sim.State.Day));
        }
    }

    // ------------------------------------------------------------------ a refused call

    /// <summary>The homage's subject refuses its overlord's call: the service tie ends, logged as refused, with the call
    /// counted on its record.</summary>
    [Fact]
    public void ARefusedCallEndsTheServiceTieAsRefused()
    {
        var (data, at, bt, _, _, et) = World(On);
        var sim = Simulation.NewGame(data, 7);
        int a = Id(sim, at), b = Id(sim, bt), e = Id(sim, et);
        var t = sim.TiesOwedBy(b).Single();
        var war = sim.StartWar(a, e, WarAimKind.Conquest, sim.ProvincesOf(e).Take(1).ToList(), callAllies: true);
        var call = sim.State.Diplomacy.Calls.FirstOrDefault(x => x.WarId == war.Id && x.Called == b);
        Assert.NotNull(call);
        Assert.Equal(CallKind.Service, call!.Kind);
        sim.AnswerCall(call, false);
        Assert.Null(sim.TieById(t.Id));
        var e0 = Assert.Single(sim.State.Diplomacy.Ties!.Ended, x => x.TieId == t.Id);
        Assert.Equal((TieEndReason.Refused, 1, 0), (e0.Why, e0.CallsRefused, e0.CallsAnswered));
        NextMonth(sim);
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ saved

    /// <summary>A tie beyond the search (no courier route) stores its days as a finite mark: it saves, loads and has no reach.</summary>
    [Fact]
    public void ATieBeyondTheSearchSaves()
    {
        var (data, _, _, ct, _, _) = World(On);
        var sim = Simulation.NewGame(data, 8);
        var t = sim.TiesOwedBy(Id(sim, ct)).First();
        t.Days = Simulation.TieBeyondDays;
        Assert.Equal(0, sim.TieReach(t.Days));
        Assert.False(sim.TieInReach(t.Days));
        var copy = SaveGame.Load(data, SaveGame.Serialize(sim), out _);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(copy.State));
        for (int i = 0; i < 60; i++) { sim.Tick(); copy.Tick(); }
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(copy.State));
    }
}
