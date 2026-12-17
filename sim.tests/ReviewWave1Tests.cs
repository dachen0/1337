using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Tests written for the wave-1 code review (docs/reviews/code_wave1.md). Each test names the finding it
/// demonstrates; the ones that fail on the reviewed code show a bug, the others record behaviour that was
/// checked and found sound.
/// </summary>
[Collection("world")]
public class ReviewWave1Tests
{
    readonly WorldFixture w;

    public ReviewWave1Tests(WorldFixture fixture) { w = fixture; }

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    string Tag(int i) => w.Data.Scenario.Countries[i].Tag;
    string Culture => w.Data.Cultures.All[0].Id;
    string Religion => w.Data.Religions.All[0].Id;

    static Character Named(Simulation sim, string name) => sim.State.Characters.First(c => c.Name == name);

    MemoryDataSource ScenarioSource(string characters, string countries, string? rules = null)
    {
        var src = new MemoryDataSource(w.Source);
        src.Put("history/characters.json", $$"""
            {
              "houses": {
                "anjou": { "name": "Anjou", "culture": "{{Culture}}", "religion": "{{Religion}}", "country": "{{Tag(0)}}" },
                "blois": { "name": "Blois", "culture": "{{Culture}}", "religion": "{{Religion}}", "country": "{{Tag(0)}}" }
              },
              "characters": { {{characters}} },
              "countries": { {{countries}} }
            }
            """);
        if (rules != null) src.Put("common/characters/99_review.json", rules);
        return src;
    }

    // ------------------------------------------------------------------ F1: double fertility roll in the wedding year

    /// <summary>
    /// Shows finding "A woman who marries on her birthday gets two birth rolls that year": OnCharacterYearly calls
    /// ConsiderMarriage -> Wed -> ConsiderBirth(woman, age, 365) and then ConsiderBirth(c, age, 365) again.
    /// With fertility 1 and no minimum interval, the bride ends up with two births scheduled in one year and two
    /// married years counted at her age. FAILS on the reviewed code.
    /// </summary>
    [Fact]
    public void ABrideGetsOneBirthRollPerYearNotTwo()
    {
        // Certain fertility, no sterile couples, no maternal deaths, no minimum gap: every roll schedules a birth.
        const string rules = """
            { "fertility": [ { "age": 0, "rate": 1.0 } ], "sterile_couple": 0, "maternal_death": 0, "min_birth_interval_days": 0 }
            """;
        // The bride turns 17 (the last first-marriage age, so she marries for certain) on 10 January 1337; the
        // only eligible groom at court is a Blois, born in June so his own birthday comes later.
        const string chars = """
            "king":  { "name": "Bernard", "house": "anjou", "birth": "1290.1.1" },
            "bride": { "name": "Eleanor", "house": "anjou", "female": true, "birth": "1320.1.10" },
            "groom": { "name": "Gaston", "house": "blois", "birth": "1315.6.1" }
            """;
        bool tested = false;
        for (ulong seed = 1; seed <= 20 && !tested; seed++)
        {
            var src = ScenarioSource(chars, $"\"{Tag(0)}\": {{ \"ruler\": \"king\" }}", rules);
            src.Put("common/realm/99_review.json", "{ \"min_provinces_for_lords\": 100000 }"); // no lords' houses: only the bride's marriage counts
            var sim = Simulation.NewGame(GameData.Load(src), seed);
            var bride = Named(sim, "Eleanor");
            int wedding = bride.Birth + 17 * 365;
            double marriedBefore = sim.State.Demography.MarriedYears[17];
            while (sim.State.Day < wedding) sim.Tick();
            if (!bride.Alive || bride.Spouse < 0 || sim.Ch(bride.Spouse)!.House < 0) continue; // inconclusive seed
            tested = true;
            int births = sim.State.Events.Pending(EventKind.CharacterBirth).Count(e => e.A == bride.Id);
            Assert.True(births <= 1, $"{births} births scheduled for the bride in her wedding year (expected at most one roll)");
            // Only she can add married years at 17 on this day in this setup (other married 17-year-olds would need
            // a birthday on the same day): one year of marriage should count once.
            Assert.Equal(1.0, sim.State.Demography.MarriedYears[17] - marriedBefore, 6);
        }
        Assert.True(tested, "no seed produced a wedding to a house man; adjust the scenario");
    }

    // ------------------------------------------------------------------ F2: annexed family not moved

    /// <summary>
    /// Shows finding "An annexed country's family never moves to the conqueror": ApplyPeace cedes the capital, so
    /// MoveCapital sets Capital = -1 before Annex, and Depose then finds no conqueror. The family stays attached
    /// to the dead country for ever. FAILS on the reviewed code.
    /// </summary>
    [Fact]
    public void AnnexedRulingFamilyLivesOnUnderTheConqueror()
    {
        var sim = Simulation.NewGame(w.Data, 21);
        // A pair of neighbours; the victim is the "player" so that the peace offer waits for its answer.
        int a = -1, b = -1;
        foreach (var c in sim.State.Countries)
        {
            var n = sim.NeighborCountries(c.Id);
            if (n.Count == 0) continue;
            a = c.Id; b = n[0];
            break;
        }
        Assert.True(a >= 0 && b >= 0);
        sim.State.PlayerCountry = b;
        Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
        var war = sim.WarBetween(a, b)!;
        var all = sim.ProvincesOf(b).ToArray();
        Assert.True(sim.Execute(new OfferPeaceCmd(a, war.Id, a, all, 0)).Ok);
        var offer = sim.State.Offers.Single(o => o.To == b);
        Assert.True(sim.Execute(new RespondPeaceCmd(b, offer.Id, true)).Ok);
        Assert.False(sim.C(b).Alive);

        var family = sim.State.Characters.Where(c => c.Alive && c.Country == b).ToList();
        Assert.NotEmpty(family);
        // The monthly update deposes the ruler of the dead country.
        while (!sim.Date.IsFirstOfMonth || sim.C(b).Ruler >= 0) sim.Tick();
        Assert.Equal(-1, sim.C(b).Ruler);
        var stranded = family.Where(c => c.Alive && c.Country == b).Select(c => c.Name).ToList();
        Assert.True(stranded.Count == 0,
            $"{stranded.Count} living characters still belong to the annexed country (capital {sim.C(b).Capital}): {string.Join(", ", stranded)}");
    }

    // ------------------------------------------------------------------ F3: regent crowned elsewhere

    /// <summary>
    /// Shows finding "A regent who inherits another throne stays regent": Crown moves the heir's household but
    /// never clears his regencies, so he governs two realms (and lives in the other one). FAILS on the reviewed code.
    /// </summary>
    [Fact]
    public void ARegentWhoInheritsAnotherThroneStopsBeingRegent()
    {
        // Country 0: the boy-king Henri (7), whose uncle Hugues is regent. Country 1: Hugues' son Louis rules;
        // Louis has no children, so his father Hugues is his heir.
        string chars = $$"""
            "gp":     { "name": "Arnaud", "house": "anjou", "birth": "1260.1.1", "death": "1320.1.1" },
            "father": { "name": "Bernard", "house": "anjou", "birth": "1290.1.1", "death": "1335.1.1", "father": "gp" },
            "boy":    { "name": "Henri", "house": "anjou", "birth": "1330.1.1", "father": "father" },
            "uncle":  { "name": "Hugues", "house": "anjou", "birth": "1295.1.1", "father": "gp" },
            "k1":     { "name": "Louis", "house": "anjou", "birth": "1315.1.1", "father": "uncle", "country": "{{Tag(1)}}" }
            """;
        string countries = $"\"{Tag(0)}\": {{ \"ruler\": \"boy\", \"succession\": \"male_preference\" }}, " +
                           $"\"{Tag(1)}\": {{ \"ruler\": \"k1\", \"succession\": \"male_preference\" }}";
        var sim = Simulation.NewGame(GameData.Load(ScenarioSource(chars, countries)), 3);
        var uncle = Named(sim, "Hugues");
        Assert.True(sim.State.Countries[0].Minority);
        Assert.Equal(uncle.Id, sim.State.Countries[0].Regent);
        Assert.Equal(uncle, sim.HeirOf(1).Heir);

        sim.Kill(Named(sim, "Louis"), DeathCause.Natural);
        Assert.Equal(uncle.Id, sim.State.Countries[1].Ruler);
        Assert.Equal(1, uncle.Country);
        Assert.True(sim.State.Countries[0].Regent != uncle.Id,
            "the new ruler of country 1, who now lives there, is still regent of country 0");
    }

    // ------------------------------------------------------------------ F4: long-run invariants of characters

    /// <summary>
    /// Long run checking the references between characters, houses, countries and armies after every prune.
    /// The regent-abroad check FAILS on the reviewed code: a widowed queen mother who remarries into a neighbouring
    /// realm moves there (Wed -> MoveTo) but stays regent; see also ARegentWhoInheritsAnotherThroneStopsBeingRegent.
    /// </summary>
    [Fact]
    public void CharacterReferencesStayValidOverALongRun()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        var problems = new List<string>();
        int regentAbroad = 0;
        string? firstAbroad = null;
        for (int year = 0; year < 120; year++)
        {
            // Regents are checked monthly; everything else right after the yearly prune (1 January).
            for (int month = 0; month < 12; month++)
            {
                Run(sim, month < 11 ? 30 : 35);
                foreach (var c in sim.State.Countries)
                {
                    if (!c.Alive || sim.Ch(c.Regent) is not { Alive: true } g) continue;
                    if (g.Country == c.Id && sim.RealmRuledBy(g.Id) < 0) continue;
                    regentAbroad++;
                    firstAbroad ??= $"{sim.Date}: {sim.NameOf(g)}, regent of {c.Name}, lives in {sim.CountryName(g.Country)}" +
                                    $" and rules {sim.CountryName(sim.RealmRuledBy(g.Id))} (married {g.Spouses.Count} times)";
                }
            }
            Assert.True(sim.Date.IsFirstOfYear);
            var st = sim.State;
            for (int i = 1; i < st.Characters.Count; i++)
                if (st.Characters[i - 1].Id >= st.Characters[i].Id) problems.Add($"year {year}: characters not sorted at {i}");
            foreach (var c in st.Countries)
            {
                if (!c.Alive) continue;
                var r = sim.Ch(c.Ruler);
                if (r == null || !r.Alive) problems.Add($"year {year}: {c.Name} has no living ruler");
                if (c.Minority != (r != null && !sim.IsAdult(r))) problems.Add($"year {year}: {c.Name} minority flag {c.Minority} for a ruler aged {(r == null ? -1 : sim.AgeOf(r))}");
                if (c.Regent >= 0 && sim.Ch(c.Regent) is not { Alive: true }) problems.Add($"year {year}: {c.Name} regent {c.Regent} is dead or gone");
            }
            foreach (var a in st.Armies)
                if (a.Commander >= 0 && sim.Ch(a.Commander) is not { Alive: true }) problems.Add($"year {year}: army {a.Id} led by a dead or missing character");
            var living = new int[st.Houses.Count];
            foreach (var c in st.Characters) if (c.Alive && c.House >= 0) living[c.House]++;
            foreach (var h in st.Houses)
            {
                if (h.Living != living[h.Id]) problems.Add($"year {year}: house {h.Name} counts {h.Living} living, has {living[h.Id]}");
                if (!h.Extinct && sim.Ch(h.Head) is not { Alive: true }) problems.Add($"year {year}: house {h.Name} head {h.Head} dead or missing");
            }
            // Right after the yearly prune every reference between characters resolves.
            foreach (var c in st.Characters)
            {
                foreach (int id in c.Children.Append(c.Father).Append(c.Mother).Append(c.Spouse).Concat(c.Spouses))
                    if (id >= 0 && sim.Ch(id) == null) problems.Add($"year {year}: {c.Name} ({c.Id}) refers to missing {id}");
            }
            foreach (var e in st.Events.Heap)
                if (e.Kind == EventKind.CharacterBirth && sim.Ch(e.A) is { Alive: true } && sim.Ch(e.B) == null)
                    problems.Add($"year {year}: pending birth to {e.A} whose father {e.B} was pruned");
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems.Take(30)));
        Assert.True(regentAbroad == 0, $"{regentAbroad} country-months with a regent who lives in or rules another realm; first: {firstAbroad}");
    }

    // ------------------------------------------------------------------ determinism

    /// <summary>Save, load and continue at many points (mid-war, regencies, pending events) equals an uninterrupted run.</summary>
    [Theory]
    [InlineData(3UL)] // 3 again since the structures and settlement (22, armies' choice, has no regency at its save points)
    [InlineData(8UL)] // seed 7 before the town and country split reshuffled the small world (no war at its save points); 6 before round two
    public void SaveLoadAtManyPointsContinuesIdentically(ulong seed)
    {
        // One uninterrupted run; at each save point a loaded copy starts and runs in lockstep for 400 days.
        var a = Simulation.NewGame(w.Data, seed);
        int start = a.State.Day;
        var savePoints = new HashSet<int> { 1, 60, 360, 1091, 2591, 3001, 5191 };
        var copies = new List<(int Until, Simulation Sim)>();
        bool sawWar = false, sawRegency = false;
        for (int d = 1; d <= 5191 + 400; d++)
        {
            a.Tick();
            foreach (var (_, s) in copies) s.Tick();
            foreach (var (until, s) in copies.Where(x => x.Until == a.State.Day).ToList())
            {
                Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(s.State));
                copies.RemoveAll(x => x.Sim == s);
            }
            if (!savePoints.Contains(d)) continue;
            sawWar |= a.State.Wars.Count > 0;
            sawRegency |= a.State.Countries.Any(c => c.Alive && c.Minority);
            Assert.True(a.State.Events.Count > 0);
            var b = SaveGame.Load(w.Data, SaveGame.Serialize(a), out _);
            Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
            copies.Add((a.State.Day + 400, b));
        }
        Assert.Empty(copies);
        Assert.True(a.State.Day > start);
        Assert.True(sawWar && sawRegency, $"save points did not cover a war ({sawWar}) and a regency ({sawRegency})");
    }

    /// <summary>Two simulations sharing one GameData, run on two threads at once, match a serial run.</summary>
    [Fact]
    public async Task ParallelSimulationsMatchSerial()
    {
        string RunOne(ulong seed)
        {
            var s = Simulation.NewGame(w.Data, seed);
            Run(s, 3 * 365);
            return SaveGame.StateHash(s.State);
        }
        string serialA = RunOne(31), serialB = RunOne(32);
        var ta = Task.Run(() => RunOne(31));
        var tb = Task.Run(() => RunOne(32));
        var tc = Task.Run(() => RunOne(31));
        var results = await Task.WhenAll(ta, tb, tc);
        Assert.Equal(serialA, results[0]);
        Assert.Equal(serialB, results[1]);
        Assert.Equal(serialA, results[2]);
    }

    // ------------------------------------------------------------------ commands

    /// <summary>
    /// Shows finding "RecruitCmd with an out-of-range province throws": CannotRecruit indexes State.Provinces
    /// before checking the id. FAILS on the reviewed code (IndexOutOfRangeException instead of a failed result).
    /// </summary>
    [Fact]
    public void RecruitWithABadProvinceFailsInsteadOfThrowing()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        sim.C(0).Treasury = 1e6;
        foreach (int p in new[] { -1, sim.Map.Count, int.MaxValue })
        {
            var r = sim.Execute(new RecruitCmd(0, p, 1));
            Assert.False(r.Ok);
        }
    }

    /// <summary>
    /// Shows finding "OfferPeaceCmd with null provinces throws" (NullReferenceException in CannotOfferPeace).
    /// FAILS on the reviewed code.
    /// </summary>
    [Fact]
    public void PeaceOfferWithoutAProvinceListFailsInsteadOfThrowing()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        int a = 0, b = sim.NeighborCountries(0)[0];
        Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
        var war = sim.WarBetween(a, b)!;
        var r = sim.Execute(new OfferPeaceCmd(a, war.Id, a, null!, 0));
        Assert.False(r.Ok);
    }

    /// <summary>
    /// Shows finding "A NaN gold amount passes CannotOfferPeace and makes the game unsaveable": NaN fails both
    /// `gold &lt; 0` and `gold &gt; treasury`, the offer to a human player is stored, and System.Text.Json refuses to
    /// write NaN, so SaveGame.Serialize (and StateHash) throw until the offer expires. FAILS on the reviewed code.
    /// </summary>
    [Fact]
    public void PeaceOfferWithNaNGoldIsRefused()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        int a = 0, b = sim.NeighborCountries(0)[0];
        sim.State.PlayerCountry = b;
        Assert.True(sim.Execute(new DeclareWarCmd(a, b)).Ok);
        var war = sim.WarBetween(a, b)!;
        var r = sim.Execute(new OfferPeaceCmd(a, war.Id, a, Array.Empty<int>(), double.NaN));
        var saveError = Record.Exception(() => SaveGame.Serialize(sim));
        Assert.False(r.Ok, $"NaN gold accepted; saving now throws {saveError?.GetType().Name}: {saveError?.Message}");
    }

    /// <summary>
    /// Shows finding "BuildCmd with a null building id throws" (ArgumentNullException from the registry's
    /// dictionary). FAILS on the reviewed code.
    /// </summary>
    [Fact]
    public void BuildWithANullBuildingFailsInsteadOfThrowing()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        var r = sim.Execute(new BuildCmd(0, sim.C(0).Capital, null!));
        Assert.False(r.Ok);
    }

    /// <summary>Commands against other countries' armies and characters are refused (checked, sound).</summary>
    [Fact]
    public void CommanderCommandsRejectForeignArmiesAndPeople()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        // Most realms start without a field army now (the start force is what the budget carries): raise them if needed.
        int other = sim.State.Countries.First(x => x.Alive && x.Id != 0).Id;
        var mine = sim.ArmiesOf(0).FirstOrDefault() ?? sim.CreateArmy(0, sim.State.Countries[0].Capital, 1, 1.0);
        var theirs = sim.State.Armies.FirstOrDefault(x => x.Owner != 0) ?? sim.CreateArmy(other, sim.State.Countries[other].Capital, 1, 1.0);
        var foreignRuler = sim.RulerOf(theirs.Owner)!;
        Assert.False(sim.Execute(new AssignCommanderCmd(0, theirs.Id, sim.State.Countries[0].Ruler)).Ok);
        Assert.False(sim.Execute(new AssignCommanderCmd(0, mine.Id, foreignRuler.Id)).Ok);
        Assert.False(sim.Execute(new AssignCommanderCmd(0, mine.Id, int.MaxValue)).Ok);
        Assert.False(sim.Execute(new AssignCommanderCmd(-1, mine.Id, -1)).Ok);
        Assert.False(sim.Execute(new AssignCommanderCmd(0, -5, -1)).Ok);
    }

    // ------------------------------------------------------------------ data loading

    /// <summary>
    /// Shows finding "null entries in content files crash the loader": a JSON null where an object is expected
    /// escapes as NullReferenceException instead of a DataException listing the problem. FAILS on the reviewed code.
    /// </summary>
    [Theory]
    [InlineData("common/traits/99_bad.json", """{ "brave2": null }""")]
    [InlineData("common/characters/99_bad.json", """{ "marriage": null }""")]
    [InlineData("common/characters/99_bad.json", """{ "mortality": { "male": null } }""")]
    [InlineData("history/characters.json", """{ "characters": { "x": null } }""")]
    public void NullEntriesInContentAreReportedNotCrashed(string path, string json)
    {
        var src = new MemoryDataSource(w.Source);
        src.Put(path, json);
        var e = Record.Exception(() => GameData.Load(src));
        Assert.IsType<DataException>(e);
    }

    /// <summary>
    /// Shows finding "Two scenario characters can name the same spouse": validation only rejects a spouse who names
    /// someone else, so A -> B and C -> B (B naming nobody) passes, and ApplyScenario leaves A married to B while B
    /// is married to C. FAILS on the reviewed code (no error is reported).
    /// </summary>
    [Fact]
    public void ScenarioSpouseClaimedTwiceIsReported()
    {
        string chars = $$"""
            "king":  { "name": "Bernard", "house": "anjou", "birth": "1290.1.1", "spouse": "queen" },
            "rival": { "name": "Charles", "house": "blois", "birth": "1292.1.1", "spouse": "queen" },
            "queen": { "name": "Douce", "house": "blois", "female": true, "birth": "1300.1.1" }
            """;
        var src = ScenarioSource(chars, $"\"{Tag(0)}\": {{ \"ruler\": \"king\" }}");
        var e = Record.Exception(() => GameData.Load(src));
        if (e == null)
        {
            var sim = Simulation.NewGame(GameData.Load(src), 1);
            var king = Named(sim, "Bernard");
            var queen = Named(sim, "Douce");
            Assert.Fail($"accepted: the king's spouse is {sim.Ch(king.Spouse)?.Name}, hers is {sim.Ch(queen.Spouse)?.Name}");
        }
        Assert.IsType<DataException>(e);
    }
}
