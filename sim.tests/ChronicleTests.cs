using System.Reflection;
using System.Text.Json;
using Sim.State;

namespace Sim.Tests;

[Collection("world")]
public class ChronicleTests
{
    readonly WorldFixture w;

    public ChronicleTests(WorldFixture fixture) { w = fixture; }

    Simulation NewSim(ulong seed = 1) => Simulation.NewGame(w.Data, seed);

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    /// <summary>Hash of everything but the chronicle.</summary>
    static string GameHash(Simulation sim)
    {
        var keep = sim.State.Chronicle;
        sim.State.Chronicle = new Chronicle();
        var h = SaveGame.StateHash(sim.State);
        sim.State.Chronicle = keep;
        return h;
    }

    [Fact]
    public void SameSeedGivesSameChronicle()
    {
        // A seed with an accession in its first four years (seed 4 has none since know-how, seeds 2 and 4 since climate
        // over time).
        var a = NewSim(3);
        var b = NewSim(3);
        Run(a, 4 * 365 + 20);
        Run(b, 4 * 365 + 20);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Assert.NotEmpty(a.Chronicle.Entries);
        Assert.Equal(5, a.Ledger.Years.Count); // the start, then four new years
        Assert.Contains(a.Chronicle.Entries, e => e.Kind == EntryKind.Accession);
    }

    [Fact]
    public void AnAbsorbedSubjectIsTheOneAnnexed()
    {
        // The overlord absorbs a subject: one annexation entry, the subject first and the overlord second, so the annals
        // say the subject was annexed by its overlord and not the other way round; and the end is announced once.
        var sim = NewSim(3);
        Run(sim, 40);
        var alive = sim.State.Countries.Where(c => c.Alive && sim.ProvincesOf(c.Id).Count > 0).OrderByDescending(c => sim.ProvincesOf(c.Id).Count).ToList();
        int overlord = alive[0].Id, subject = alive[^1].Id;
        int before = sim.Chronicle.Entries.Count, messages = sim.Messages.Count;
        sim.AbsorbSubject(overlord, subject);
        Assert.False(sim.State.Countries[subject].Alive);
        var today = sim.Chronicle.Entries.Skip(before).Where(e => e.Kind == EntryKind.Annexation).ToList();
        var x = Assert.Single(today);
        Assert.Equal(subject, x.Country(0));
        Assert.Equal(overlord, x.Country(1));
        Assert.NotNull(x.Provinces);
        Assert.DoesNotContain(sim.Chronicle.Entries.Skip(before), e => e.Kind == EntryKind.Cession);
        // One announcement of the realm's end (its lords' new allegiance is its own message).
        Assert.Single(sim.Messages.Skip(messages), m => m.Text.Contains("was absorbed"));
        Assert.DoesNotContain(sim.Messages.Skip(messages), m => m.Text.Contains("has been annexed"));
        Assert.Empty(sim.CheckInvariants());
    }

    [Fact]
    public void ChronicleDoesNotChangeWhatHappens()
    {
        var on = NewSim(6);
        var off = NewSim(6);
        off.State.Chronicle = new Chronicle(); // not started: records nothing until the next new year
        Run(on, 3 * 365 + 100);
        Run(off, 3 * 365 + 100);
        Assert.Equal(GameHash(on), GameHash(off));
        Assert.True(on.Chronicle.Entries.Count > off.Chronicle.Entries.Count);
    }

    [Fact]
    public void ChronicleSurvivesSaveAndLoad()
    {
        var a = NewSim(9);
        Run(a, 2 * 365 + 200);
        // Mid-year: something tracked but not yet closed into a row.
        a.Ledger.Track("test_flow", 2.5, 1);
        a.Ledger.Set("test_level", 7, -1);
        var json = SaveGame.Serialize(a);
        var b = SaveGame.Load(w.Data, json, out _);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Assert.Equal(a.Chronicle.Entries.Count, b.Chronicle.Entries.Count);
        Assert.Equal(a.Ledger.Value("population", 1338, 2), b.Ledger.Value("population", 1338, 2));
        Run(a, 400);
        Run(b, 400);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Assert.Equal(2.5f, b.Ledger.Value("test_flow", 1339, 1));
        Assert.Equal(2.5f, b.Ledger.Value("test_flow", 1339, -1));
        Assert.Equal(7f, b.Ledger.Value("test_level", 1339, -1));
    }

    [Fact]
    public void AnOldSaveStartsTheChronicleAtTheNextNewYear()
    {
        var a = NewSim(2);
        Run(a, 100);
        a.State.Chronicle = new Chronicle(); // as if saved before the chronicle existed
        var b = SaveGame.Load(w.Data, SaveGame.Serialize(a), out _);
        Assert.False(b.Chronicle.Started);
        Run(b, 365);
        Assert.True(b.Chronicle.Started);
        Assert.Single(b.Ledger.Years);
        Run(b, 200);
        Assert.NotEmpty(b.Chronicle.Entries);
    }

    [Fact]
    public void ChronicleStaysBoundedOverCenturies()
    {
        var sim = NewSim(3);
        var ch = sim.Chronicle;
        int start = sim.State.Day;
        // 500 years of a busy world (about the volume of the full map: 1,300 entries a year, mostly trivial),
        // and a ledger row each year.
        static byte Imp(int i) => (byte)(i < 2 ? 4 : i < 17 ? 3 : i < 50 ? 2 : i < 120 ? 1 : 0);
        for (int year = 0; year < 500; year++)
        {
            for (int i = 0; i < 1300; i++)
                ch.Entries.Add(new ChronicleEntry
                {
                    Day = start + year * 365 + i % 365, Kind = "test", Importance = Imp(i),
                    Countries = new[] { i % 18 }, Text = "Something happened somewhere in the realm of a test.",
                });
            sim.State.Day = start + (year + 1) * 365;
            sim.Ledger.Track("test_flow", year, 0);
            sim.ThinChronicle();
            sim.Ledger.Close(1337 + year, new List<(string, double[])> { ("population", Enumerable.Range(0, 19).Select(x => 100.0 + x + year).ToArray()) },
                Enumerable.Repeat(true, 18).ToArray());
        }
        Assert.InRange(ch.Entries.Count, 4000, 7000);
        // Everything of the last year, but only the great entries of the first centuries.
        Assert.Contains(ch.Entries, e => e.Day < start + 100 * 365 && e.Importance == Importance.Great);
        Assert.DoesNotContain(ch.Entries, e => e.Day < start + 300 * 365 && e.Importance < Importance.Great);
        Assert.Contains(ch.Entries, e => e.Day >= start + 499 * 365 && e.Importance == Importance.Trivial);
        Assert.InRange(sim.Ledger.Years.Count, 60, 90);
        Assert.Equal(1336, sim.Ledger.Years[0].Year); // the state at the start
        Assert.Equal(1836, sim.Ledger.Years[^1].Year);
        long bytes = JsonSerializer.SerializeToUtf8Bytes(sim.Ledger, Json.Save).Length;
        Assert.True(bytes < 40_000, $"ledger {bytes} bytes");

        // A flood beyond the cap loses its least important entries first.
        for (int i = 0; i < 2 * Simulation.MaxChronicleEntries; i++)
            ch.Entries.Add(new ChronicleEntry { Day = sim.State.Day, Kind = "flood", Importance = (byte)(i % 2 == 0 ? 0 : 2), Text = "x" });
        sim.ThinChronicle();
        Assert.Equal(Simulation.MaxChronicleEntries, ch.Entries.Count);
        Assert.DoesNotContain(ch.Entries, e => e.Kind == "flood" && e.Importance == 0);
        Assert.Contains(ch.Entries, e => e.Importance == Importance.Great && e.Day < start + 10 * 365);
    }

    [Fact]
    public void LongRunKeepsTheChronicleSmall()
    {
        var sim = NewSim(5);
        Run(sim, 60 * 365);
        var ch = sim.Chronicle;
        Assert.True(ch.Thinned > 0);
        Assert.True(ch.Entries.Count < Simulation.MaxChronicleEntries);
        for (int i = 1; i < ch.Entries.Count; i++) Assert.True(ch.Entries[i - 1].Day <= ch.Entries[i].Day, "entries out of order");
        long bytes = JsonSerializer.SerializeToUtf8Bytes(ch, Json.Save).Length;
        Assert.True(bytes < 400_000, $"chronicle {bytes} bytes");
        // Every year of the annals of every realm can be written.
        foreach (var c in sim.State.Countries)
            foreach (var reign in Annals.OfCountry(sim, c.Id))
                foreach (var y in reign.Years) Assert.False(string.IsNullOrWhiteSpace(y.Text));
        Assert.Equal(61, Annals.OfWorld(sim).Count);
    }

    [Fact]
    public void LedgerValuesRoundTripExactly()
    {
        var values = new[] { 1234.5678, double.NaN, -0.25, 0, 3e7, 12, 0.0004, double.NaN };
        var packed = LedgerValues.Pack(values);
        var back = LedgerValues.Decode(packed.Encode());
        Assert.Equal(packed.Scale, back.Scale);
        Assert.Equal(packed.Raw, back.Raw);
        Assert.True(float.IsNaN(packed[0]));
        Assert.Equal(12f, packed[4]);
        Assert.InRange(packed[-1], 1233, 1236);
        Assert.InRange(packed[3], 2.99e7, 3.01e7);
    }

    [Fact]
    public void LedgerTracksSetsAndSumsTheWorld()
    {
        var l = new Ledger();
        l.Track("deaths", 3, 0);
        l.Track("deaths", 4, 0);
        l.Track("deaths", 5, 2);
        l.Set("lords", 9, 1);
        l.Set("mood", 0.5, -1);
        l.Set("mood", 0.7, 0);
        l.Close(1400, new List<(string, double[])>(), new[] { true, true, true, false });
        Assert.Equal(7f, l.Value("deaths", 1400, 0));
        Assert.Equal(0f, l.Value("deaths", 1400, 1)); // a living realm that tracked nothing: none
        Assert.True(float.IsNaN(l.Value("deaths", 1400, 3))); // a realm that is gone
        Assert.Equal(12f, l.Value("deaths", 1400, -1));
        Assert.Equal(9f, l.Value("lords", 1400, -1));
        Assert.True(float.IsNaN(l.Value("lords", 1400, 0)));
        Assert.Equal(0.5f, l.Value("mood", 1400, -1), 3);
        Assert.Contains("deaths", l.Keys);
        Assert.Equal("Deaths", LedgerInfo.Of("deaths").Label);
        Assert.Empty(l.Open);
    }

    [Fact]
    public void AnnalsTellAConstructedYear()
    {
        var sim = NewSim(11);
        Run(sim, 20);
        int year = sim.Date.Year;
        int a = sim.State.Countries.First(c => c.Alive && sim.NeighborCountries(c.Id).Count > 0 && sim.ProvincesOf(c.Id).Count >= 2).Id;
        int b = sim.NeighborCountries(a).First(x => sim.CannotDeclareWar(a, x) == null && sim.ProvincesOf(x).Count >= 2);
        string nameA = sim.CountryName(a), nameB = sim.CountryName(b);

        // The ruler falls in battle; the heir succeeds.
        var ruler = sim.RulerOf(a)!;
        string rulerName = sim.NameOf(ruler);
        sim.Kill(ruler, DeathCause.Battle);
        Assert.NotEqual(ruler.Id, sim.C(a).Ruler);

        // War; a province besieged for seven months falls; the enemy cedes it.
        Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
        int p = sim.ProvincesOf(b).First(x => x != sim.C(b).Capital);
        sim.State.Provinces[p].SiegeStartDay = sim.State.Day - 213;
        sim.SetController(p, a);
        sim.Post(MessageKind.War, $"{nameA} occupied {sim.ProvinceName(p)} ({nameB}).", a, b);
        var war = sim.WarBetween(a, b)!;
        sim.ApplyPeace(war, a, b, new PeaceTerms(a, new[] { p }, 0));
        Assert.Equal(a, sim.State.Provinces[p].Owner);

        // The year ends; its row closes.
        while (sim.Date.Year == year) sim.Tick();

        var ours = Annals.Plain(Annals.Year(sim, a, year).Text);
        string place = sim.ProvinceName(p);
        Assert.Contains($"{rulerName} fell in battle at", ours);
        Assert.Contains(place + " was taken from " + nameB + " after a siege of seven months", ours);
        Assert.Contains($"{nameB} sued for peace and ceded {place}", ours);
        Assert.True(ours.Contains($"war was declared on {nameB}") || ours.Contains($"went to war with {nameB}"), ours);
        Assert.DoesNotContain("[[", ours);

        var theirs = Annals.Plain(Annals.Year(sim, b, year).Text);
        Assert.Contains($"{place} was besieged for seven months and fell", theirs);
        Assert.Contains($"{place} was ceded to {nameA} for peace", theirs);

        var marked = Annals.Year(sim, a, year).Text;
        Assert.Contains($"[[p{p}|{place}]]", marked);
        Assert.Contains($"[[c{b}|{nameB}]]", marked);

        var record = sim.Chronicle.Wars.Single(r => r.Attacker == a && r.Defender == b);
        Assert.Equal(WarOutcome.Peace, record.Outcome);
        Assert.Equal(a, record.Winner);
        Assert.Equal(1, record.Ceded);
        var md = Annals.Markdown(sim, a);
        Assert.StartsWith($"# Annals of {nameA}", md);
        Assert.Contains($"**{year}.**", md);
    }

    [Fact]
    public void WordsReadRight()
    {
        Assert.Equal("third", Annals.OrdinalWord(3));
        Assert.Equal("twenty-first", Annals.OrdinalWord(21));
        Assert.Equal("fortieth", Annals.OrdinalWord(40));
        Assert.Equal("seven months", Annals.Duration(213));
        Assert.Equal("three weeks", Annals.Duration(20));
        Assert.Equal("two years", Annals.Duration(800));
        Assert.Equal("Aral, Moss and Fen", Annals.List(new[] { "Aral", "Moss", "Fen" }));
        Assert.Equal("−3%", Annals.Pct(-0.03));
        Assert.Equal("+0.4%", Annals.Pct(0.004));
        Assert.Equal("1.21M", LedgerInfo.People(1210));
        Assert.Equal("840k", LedgerInfo.People(840));
        Assert.Equal("Aral was taken", Annals.Plain("[[p12|Aral]] was taken"));
    }
}
