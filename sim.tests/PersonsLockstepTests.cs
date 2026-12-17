using Sim.State;
using Xunit.Abstractions;

namespace Sim.Tests;

/// <summary>
/// Persons (docs/design/persons.md §9): a loaded game runs on in lockstep with the game it was saved from, across the
/// monthly pass, when a position the birthday refresh opened between two passes ended before the next.
/// </summary>
[Collection("world")]
public class PersonsLockstepTests
{
    readonly WorldFixture w;
    readonly ITestOutputHelper output;
    public PersonsLockstepTests(WorldFixture w, ITestOutputHelper output) { this.w = w; this.output = output; }

    static bool Fit(Simulation sim, Character x, int realm, int notHouse) =>
        x.Alive && x.Country == realm && sim.IsAdult(x) && !x.Female && !x.Church && sim.RealmRuledBy(x.Id) < 0
        && sim.RealmRegentFor(x.Id) < 0 && x.House != notHouse && !HoldsAny(sim, x.Id);

    /// <summary>Holds a position the monthly pass reads (a lordship, a command, a great office), or has one open.</summary>
    static bool HoldsAny(Simulation sim, int id) =>
        sim.State.Realm.Lords.Any(l => l.Alive && l.Head == id) || sim.State.Armies.Any(a => !a.Removed && a.Commander == id)
        || sim.GreatOfficesNow().ContainsKey(id)
        || sim.Person(id) is { } r && r.Career.Any(s => s.IsOpen && s.Kind is SpellKind.Office or SpellKind.Command
                                                    or SpellKind.Campaign or SpellKind.Lordship or SpellKind.Regency);

    /// <summary>
    /// A man crowned in the middle of a month whose birthday falls before the month ends: the birthday opens his reign;
    /// deposed again the day after, he holds nothing at the next pass, and his reign must close there in the game as in
    /// a copy loaded the day before it. The pass's list of last month's holders, kept in memory between passes, missed
    /// him (the game kept his reign open; the copy, whose list a load rebuilt from the records, closed it: globe, seed 1,
    /// a save at day 400).
    /// </summary>
    [Fact]
    public void AReignTheBirthdayOpenedAndThatEndedBeforeThePassRunsOnInLockstep()
    {
        for (ulong seed = 1; seed <= 6; seed++)
        {
            var sim = Simulation.NewGame(w.Data, seed);
            // To the 3rd of a month, some months in: a birthday between the 4th and the 24th leaves time for the rest.
            int start = sim.State.Day;
            while (sim.State.Day < start + 60 || new Date(sim.State.Day).Day != 3) sim.Tick();
            int monthEnd = sim.State.Day - 3 + 28;
            Character? man = null;
            int realm = -1, birthday = -1;
            foreach (var k in sim.State.Countries)
            {
                if (!k.Alive || sim.Ch(k.Ruler) is not { Alive: true } ruler) continue;
                foreach (var x in sim.State.Characters)
                {
                    if (!Fit(sim, x, k.Id, ruler.House)) continue;
                    int next = sim.State.Day + 1 + ((x.Birth - sim.State.Day - 1) % 365 + 365) % 365;
                    if (next > sim.State.Day && next <= monthEnd - 4) { man = x; realm = k.Id; birthday = next; break; }
                }
                if (man != null) break;
            }
            if (man == null) continue;
            sim.DeposeRuler(realm, man, Simulation.HowDeposition, "a test");
            while (sim.State.Day <= birthday) sim.Tick();
            var r = sim.Person(man.Id);
            if (r == null || !r.Career.Any(s => s.IsOpen && s.Kind == SpellKind.Reign && s.Realm == realm)) continue;
            var next2 = sim.State.Characters.FirstOrDefault(x => x.Id != man.Id && Fit(sim, x, realm, man.House));
            if (next2 == null) continue;
            sim.DeposeRuler(realm, next2, Simulation.HowDeposition, "a test");
            if (!man.Alive) continue; // put to death: his career closed with him
            // The day before the pass: his reign is open, and he holds nothing.
            while (!new Date(sim.State.Day + 1).IsFirstOfMonth) sim.Tick();
            Assert.Contains(sim.Person(man.Id)!.Career, s => s.IsOpen && s.Kind == SpellKind.Reign && s.Realm == realm);
            Assert.Equal(-1, sim.RealmRuledBy(man.Id));
            if (HoldsAny(sim, man.Id)) continue; // the pass visits a holder whatever it kept
            var loaded = SaveGame.Load(w.Data, SaveGame.Serialize(sim), out _);
            Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
            output.WriteLine($"seed {seed}: {man.Id} crowned in realm {realm}, his reign opened by his birthday ({new Date(birthday)}), deposed the day after; saved {sim.Date}");
            for (int d = 0; d < 40; d++)
            {
                sim.Tick();
                loaded.Tick();
                Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
            }
            // The pass closed it in both.
            Assert.DoesNotContain(sim.Person(man.Id)!.Career, s => s.IsOpen && s.Kind == SpellKind.Reign && s.Realm == realm);
            return;
        }
        Assert.Fail("no seed gave the case: the test tests nothing");
    }
}
