using System.Text;
using System.Text.Json;
using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Persons (docs/design/persons.md), stage 0: a shadow. The career record, aptitude and knowledge change nothing else
/// in the game; old saves load; the record follows the systems that own the positions; the numbers follow the design.
/// </summary>
[Collection("world")]
public class PersonsTests
{
    readonly WorldFixture w;
    public PersonsTests(WorldFixture w) => this.w = w;

    static void Days(Simulation sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

    /// <summary>Persons off (a rules file merged last).</summary>
    public const string Off = "{ \"enabled\": false, \"person_ties_enabled\": false }";

    GameData? off;
    GameData DataOff => off ??= GameData.Load(WithPersons(w.Source, Off));

    /// <summary>The source with one more persons rules file merged last.</summary>
    public static MemoryDataSource WithPersons(IDataSource src, string json)
    {
        var m = new MemoryDataSource(src);
        m.Put("common/persons/99_test_persons.json", Encoding.UTF8.GetBytes(json));
        return m;
    }

    /// <summary>The hash of everything but persons, with the format version pinned.</summary>
    static string HashOutsidePersons(Simulation sim)
    {
        var keep = sim.State.Persons;
        int version = sim.State.Version;
        sim.State.Persons = null;
        sim.State.Version = 8;
        try { return SaveGame.StateHash(sim.State); }
        finally { sim.State.Persons = keep; sim.State.Version = version; }
    }

    // ------------------------------------------------------------------ a shadow

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void FiftyYearsOnAndOffHashTheSameOutsidePersons(ulong seed)
    {
        var on = Simulation.NewGame(w.Data, seed);
        var no = Simulation.NewGame(DataOff, seed);
        Assert.True(on.PersonsOn);
        Assert.False(no.PersonsOn);
        Assert.NotNull(on.State.Persons);
        Assert.Null(no.State.Persons);
        Assert.Equal(HashOutsidePersons(no), HashOutsidePersons(on));
        for (int decade = 1; decade <= 5; decade++)
        {
            Days(on, 3652);
            Days(no, 3652);
            Assert.Equal(HashOutsidePersons(no), HashOutsidePersons(on));
        }
        Assert.Null(no.State.Persons);
        Assert.DoesNotContain("\"Persons\"", SaveGame.Serialize(no));
        Assert.Empty(on.CheckInvariants());
        // The record is full: rulers and officers have one, and all but those who came into the game since their last
        // birthday (a record begins when persons begin, on a birthday, or with a position); careers have been written.
        var ps = on.State.Persons!;
        Assert.All(on.State.Countries.Where(k => k.Alive && k.Ruler >= 0), k => Assert.NotNull(on.Person(k.Ruler)));
        // A record begins with a position at the month's pass (PersonsCareer.cs), and fifty years of days end on the
        // eleventh of a month: at seed 2 a marshal appointed since the first has none until the next pass. So run on to
        // the next first of a month: whoever held a great office before it and holds it still has a record.
        var officers = on.GreatOfficesNow().Keys.ToHashSet();
        do on.Tick(); while (!on.Date.IsFirstOfMonth);
        var still = on.GreatOfficesNow().Keys.Where(officers.Contains).ToList();
        Assert.NotEmpty(still);
        Assert.All(still, id => Assert.NotNull(on.Person(id)));
        var living = on.State.Characters.Where(c => c.Alive).ToList();
        Assert.True(living.Count(c => on.Person(c.Id) != null) >= 0.95 * living.Count);
        Assert.Contains(ps.Records, r => r.Career.Any(s => s.Kind == SpellKind.Reign));
        Assert.Contains(ps.Records, r => r.Career.Any(s => s.Kind == SpellKind.Office));
        Assert.Contains(ps.Records, r => r.Career.Any(s => s.Kind == SpellKind.Upbringing));
        // Aptitude of those born under persons: about N(0, 1) (§1.2: heritability keeps the variance; tails and inbreeding move it a little).
        var born = ps.Records.Where(r => r.Source == 0).Select(Simulation.AptitudeOf).ToList();
        Assert.True(born.Count > 200, $"{born.Count} born under persons");
        double mean = born.Average(), sd = Math.Sqrt(born.Sum(a => (a - mean) * (a - mean)) / (born.Count - 1));
        Assert.InRange(mean, -0.2, 0.2);
        Assert.InRange(sd, 0.85, 1.25);
    }

    [Fact]
    public void SameSeedGivesTheSamePersonsAndTies()
    {
        var a = Simulation.NewGame(w.Data, 5);
        var b = Simulation.NewGame(w.Data, 5);
        Assert.True(a.TiesOn);
        Days(a, 12 * 365);
        Days(b, 12 * 365);
        Assert.NotEmpty(a.State.Persons!.Ties);
        Assert.Equal(JsonSerializer.Serialize(a.State.Persons!.Ties, Json.Save), JsonSerializer.Serialize(b.State.Persons!.Ties, Json.Save));
        Assert.Equal(JsonSerializer.Serialize(a.State.Persons, Json.Save), JsonSerializer.Serialize(b.State.Persons, Json.Save));
    }

    // ------------------------------------------------------------------ ties (stage 1)

    [Fact]
    public void TiesFormFromEventsAndFollowTheRules()
    {
        var sim = Simulation.NewGame(w.Data, 3);
        Days(sim, 15 * 365);
        while (!sim.Date.IsFirstOfMonth) sim.Tick();
        var ties = sim.State.Persons!.Ties;
        Assert.Empty(sim.CheckInvariants());
        foreach (var k in new[] { TieKind.Service, TieKind.Upbringing, TieKind.Acquaintance, TieKind.Patron })
            Assert.Contains(ties, t => t.Kind == k);
        // A service by office or command lasts the term: the servant holds one under his master, or serves his heir
        // (inherited) until renewed or lapsed.
        foreach (var t in ties.Where(t => t.Kind == TieKind.Service && t.Basis is TieBasis.Office or TieBasis.Command && !t.Inherited))
        {
            var r = sim.Person(t.A)!;
            Assert.Contains(r.Career, s => s.IsOpen && s.Kind is SpellKind.Office or SpellKind.Command && sim.State.Countries[s.Realm].Ruler == t.B);
        }
        // Inherited ties are halved favours of an older tie, and none older than the rule allows.
        foreach (var t in ties.Where(t => t.Inherited))
            Assert.True(sim.State.Day - t.LastContact <= sim.PR.Ties.InheritedYears * 365 + 365);
        // Familiar kinds are never stored between close kin (they are read from the family record).
        foreach (var t in ties.Where(t => t.Kind is TieKind.Upbringing or TieKind.Companion or TieKind.Acquaintance && t.A >= 0 && t.B >= 0))
        {
            var a = sim.Ch(t.A)!;
            var b = sim.Ch(t.B)!;
            Assert.False(a.Father == b.Id || b.Father == a.Id || a.Mother == b.Id || b.Mother == a.Id || (a.Father >= 0 && a.Father == b.Father));
        }
        // Lapses: no tie of a kind that lapses is older in contact than its lapse (checked on the first of January).
        foreach (var t in ties)
        {
            double lapse = sim.PR.Ties.Lapse.GetValueOrDefault(Sim.Data.PersonsData.TieKindIds[(int)t.Kind], 0);
            if (lapse > 0) Assert.True(sim.State.Day - t.LastContact <= (lapse + 1) * 365, $"{t.Kind} {t.A}-{t.B} last contact {t.LastContact}");
        }
    }

    // ------------------------------------------------------------------ saves

    [Fact]
    public void SaveAndLoadRoundTripAndGoOnAlike()
    {
        var sim = Simulation.NewGame(w.Data, 6);
        Days(sim, 2 * 365 + 40);
        var json = SaveGame.Serialize(sim);
        Assert.Contains("\"Persons\"", json);
        var loaded = SaveGame.Load(w.Data, json, out _);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
        // The monthly pass's list of who holds a position is not saved: the loaded game rebuilds it and goes on alike.
        Days(sim, 400);
        Days(loaded, 400);
        Assert.Equal(SaveGame.StateHash(sim.State), SaveGame.StateHash(loaded.State));
    }

    [Fact]
    public void OldSaveWithoutPersonsLoadsAndBeginsThem()
    {
        var old = Simulation.NewGame(DataOff, 4);
        Days(old, 200);
        var json = SaveGame.Serialize(old);
        Assert.DoesNotContain("\"Persons\"", json);
        var sim = SaveGame.Load(w.Data, json, out var warnings);
        Assert.Null(sim.State.Persons);
        var before = sim.State.Characters.Where(c => c.Alive).Select(c => c.Id).ToList();
        Days(sim, 40); // a first of the month passes
        var ps = sim.State.Persons;
        Assert.NotNull(ps);
        Assert.All(before.Where(id => sim.Ch(id)!.Alive), id => Assert.NotNull(sim.Person(id)));
        // Those already alive are read from the old skills (§11.1), or drawn if from an untracked family.
        Assert.All(ps!.Records.Where(r => sim.Ch(r.Id)!.Birth < ps.Since), r => Assert.NotEqual((byte)0, r.Source));
        var ruler = sim.RulerOf(sim.State.Countries.First(k => k.Alive && k.Ruler >= 0).Id)!;
        Assert.Contains(sim.Person(ruler.Id)!.Career, s => s.Kind == SpellKind.Reign && s.IsOpen);
        Assert.Empty(sim.CheckInvariants());
    }

    // ------------------------------------------------------------------ the record follows the systems

    [Fact]
    public void GreatOfficesAreThoseOfficeHolderNames()
    {
        var sim = Simulation.NewGame(w.Data, 3);
        for (int step = 0; step < 6; step++)
        {
            Days(sim, 97);
            var all = sim.GreatOfficesNow();
            foreach (var k in sim.State.Countries.Where(k => k.Alive))
                foreach (var o in Enum.GetValues<Office>())
                {
                    var h = sim.OfficeHolder(k.Id, o);
                    var mine = all.Where(kv => kv.Value.Contains((k.Id, o))).Select(kv => kv.Key).ToList();
                    if (h == null) Assert.Empty(mine);
                    else Assert.Equal(new[] { h.Id }, mine);
                }
        }
    }

    [Fact]
    public void OpenSpellsMatchPositionsAfterTheMonthlyPass()
    {
        var sim = Simulation.NewGame(w.Data, 2);
        Days(sim, 3 * 365);
        while (!sim.Date.IsFirstOfMonth) sim.Tick();
        var ps = sim.State.Persons!;
        foreach (var k in sim.State.Countries.Where(k => k.Alive && k.Ruler >= 0))
            Assert.Contains(sim.Person(k.Ruler)!.Career, s => s.Kind == SpellKind.Reign && s.Realm == k.Id && s.IsOpen);
        foreach (var l in sim.State.Realm.Lords.Where(l => l.Alive && l.Head >= 0 && sim.Ch(l.Head) is { Alive: true }))
            Assert.Contains(sim.Person(l.Head)!.Career, s => s.Kind == SpellKind.Lordship && s.Ref == l.Id && s.IsOpen);
        // No one holds an open reign he does not hold.
        foreach (var r in ps.Records)
            foreach (var s in r.Career.Where(s => s.IsOpen && s.Kind == SpellKind.Reign))
                Assert.Equal(r.Id, sim.State.Countries[s.Realm].Ruler);
        // The dead have closed careers, cut to the last few.
        foreach (var r in ps.Records.Where(r => sim.Ch(r.Id) is { Alive: false } c && c.Death < sim.State.Day - 31))
        {
            Assert.DoesNotContain(r.Career, s => s.IsOpen);
            Assert.True(r.Career.Count <= sim.PR.Career.DeadKeep);
        }
    }

    // ------------------------------------------------------------------ the numbers of the design

    [Fact]
    public void FirstCousinsChildIsInbredBySixteenth()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        int next = sim.State.Characters.Max(c => c.Id) + 1;
        Character Add(bool female, int father = -1, int mother = -1)
        {
            var c = new Character { Id = next++, Name = "Test", Female = female, Father = father, Mother = mother, House = -1, Country = -1, Birth = sim.State.Day - 30 * 365, Death = -1 };
            sim.State.Characters.Add(c);
            return c;
        }
        var g1 = Add(false); var g2 = Add(true);
        var a = Add(false, g1.Id, g2.Id); var b = Add(true, g1.Id, g2.Id);
        var x = Add(true); var y = Add(false);
        var c1 = Add(false, a.Id, x.Id); var d1 = Add(true, y.Id, b.Id);
        var e = Add(false, c1.Id, d1.Id);
        Assert.Equal(1 / 16.0, sim.Inbreeding(e), 9);
        Assert.Equal(0, sim.Inbreeding(c1), 9);
        // Full siblings' child: 1/4.
        var s = Add(false, a.Id, b.Id);
        Assert.Equal(0.25, sim.Inbreeding(s), 9);
    }

    static double Run(FieldRules fr, double L, double u, double a, int years, double lambda = 0.35)
    {
        double peak = L, y = 0;
        for (int i = 0; i < years; i++)
        {
            L = Simulation.Step(fr, L, peak, y, u, 1 + lambda * a, 1, 1);
            peak = Math.Max(peak, L);
            y += u;
        }
        return L;
    }

    [Fact]
    public void LearningAndForgettingFollowTheDesign()
    {
        var pr = w.Data.Persons;
        var war = pr.FieldList[KnowledgeField.War];
        var accounts = pr.FieldList[KnowledgeField.Accounts];
        Assert.Equal(6, war.Tau);
        Assert.Equal(4, accounts.Tau);
        // §2.3 in yearly steps, as the design's forgetting figures are taken (42% in three years, 18% in six): full use
        // reaches 1 − (1 − 1/τ)^Y, a little above the continuous 1 − e^(−Y/τ) the design quotes for learning.
        Assert.Equal(1 - Math.Pow(1 - 1 / 6.0, 14), Run(war, 0, 1, 0, 14), 6);
        Assert.InRange(Run(war, 0, 1, 0, 14), 0.90, 0.93);          // page and squire 7 to 21: ≈ 0.90 [design, continuous]
        // A person 1 SD above the mean reaches a level in about a quarter less time (§1.2, λ = 0.35).
        int YearsTo(double a) { int n = 0; double L = 0; while (L < 0.6) { L = Simulation.Step(accounts, L, L, n, 1, 1 + 0.35 * a, 1, 1); n++; } return n; }
        Assert.InRange(YearsTo(1) / (double)YearsTo(0), 0.6, 0.85);
        // Forgetting (§2.3): the design's squire, two years of use (F = 0.56), four years of disuse from 0.6.
        double floor = Math.Min(war.FloorMax, war.FloorBase + war.FloorPerYear * 2);
        Assert.Equal(0.56, floor, 6);
        double L4 = 0.6;
        for (int i = 0; i < 4; i++) L4 = Simulation.Step(war, L4, 0.6, 2, 0, 1, 1, 1);
        Assert.Equal(floor * 0.6 + (0.6 - floor * 0.6) * Math.Pow(0.75, 4), L4, 6);
        Assert.Equal(0.42, L4, 2); // the design says 0.39; its own rule gives 0.42 (see As built)
        Assert.True(L4 > floor * 0.6);
        // The design's commander: ten campaigning years (F = 0.8), four years at court, 1.0 → 0.86.
        double C4 = 1;
        for (int i = 0; i < 4; i++) C4 = Simulation.Step(war, C4, 1, 10, 0, 1, 1, 1);
        Assert.Equal(0.86, C4, 2);
        // Never above the depth, never below zero.
        Assert.Equal(1, Run(accounts, 0.99, 1, 2.5, 50), 6);
        Assert.InRange(Run(accounts, 1, 1, 2.5, 50), 0, 1);
    }
}
