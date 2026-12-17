using Sim.Data;
using Sim.State;

namespace Sim.Tests;

[Collection("world")]
public class CharacterTests
{
    readonly WorldFixture w;

    public CharacterTests(WorldFixture fixture) { w = fixture; }

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    string Tag(int i) => w.Data.Scenario.Countries[i].Tag;
    string Culture => w.Data.Cultures.All[0].Id;
    string Religion => w.Data.Religions.All[0].Id;

    /// <summary>A game whose first country is ruled by the family described in history/characters.json.</summary>
    Simulation WithScenario(string law, string characters, string ruler = "king", ulong seed = 5)
    {
        var src = new MemoryDataSource(w.Source);
        src.Put("history/characters.json", $$"""
            {
              "houses": {
                "anjou": { "name": "Anjou", "culture": "{{Culture}}", "religion": "{{Religion}}", "country": "{{Tag(0)}}" },
                "blois": { "name": "Blois", "culture": "{{Culture}}", "religion": "{{Religion}}", "country": "{{Tag(0)}}" }
              },
              "characters": { {{characters}} },
              "countries": { "{{Tag(0)}}": { "ruler": "{{ruler}}", "succession": "{{law}}" } }
            }
            """);
        return Simulation.NewGame(GameData.Load(src), seed);
    }

    // A dead old king with two sons; the elder (the king) has a wife, a daughter and a younger son.
    const string Family = """
        "old_king": { "name": "Arnaud", "house": "anjou", "birth": "1260.1.1", "death": "1320.1.1" },
        "king":     { "name": "Bernard", "house": "anjou", "birth": "1290.1.1", "father": "old_king", "spouse": "queen" },
        "brother":  { "name": "Charles", "house": "anjou", "birth": "1295.1.1", "father": "old_king" },
        "queen":    { "name": "Douce", "house": "blois", "female": true, "birth": "1296.1.1", "spouse": "king" },
        "daughter": { "name": "Eleanor", "house": "anjou", "female": true, "birth": "1314.1.1", "father": "king", "mother": "queen" },
        "son":      { "name": "Fulk", "house": "anjou", "birth": "1317.1.1", "father": "king", "mother": "queen" }
        """;

    static TraitDef Trait(Simulation sim, string id) => sim.Data.Traits.TryGet(id, out var d) ? d : throw new KeyNotFoundException(id);

    static Character Named(Simulation sim, string name) => sim.State.Characters.First(c => c.Name == name);

    [Fact]
    public void EveryCountryStartsWithALivingRulerOfAHouse()
    {
        var sim = Simulation.NewGame(w.Data, 1);
        Assert.NotEmpty(sim.State.Characters);
        foreach (var c in sim.State.Countries)
        {
            var r = sim.RulerOf(c.Id);
            Assert.NotNull(r);
            Assert.True(r!.Alive && !r.Church && r.House >= 0, $"{c.Name}: bad ruler");
            // The house records a realm it rules: this one, or another throne the house also holds (Realm is the latest).
            var house = sim.State.Houses[r.House];
            Assert.True(house.Ruled && sim.RulingHouse(house.Realm) == r.House, $"{c.Name}: house {house.Name} records realm {house.Realm}");
            Assert.False(string.IsNullOrWhiteSpace(r.Name));
            Assert.Equal(c.Minority, !sim.IsAdult(r));
            Assert.Single(c.Reigns, x => x.End < 0);
        }
        // Prehistory statistics and messages are reset at the start.
        Assert.Equal(0, sim.State.Demography.Births);
        // Characters are kept sorted by id for binary search.
        for (int i = 1; i < sim.State.Characters.Count; i++)
            Assert.True(sim.State.Characters[i - 1].Id < sim.State.Characters[i].Id);
    }

    [Fact]
    public void SameSeedGivesSameCharactersAndSaveLoadContinuesIdentically()
    {
        // A seed with a succession in its first six years (seed 11 has none since climate over time).
        var a = Simulation.NewGame(w.Data, 10);
        var b = Simulation.NewGame(w.Data, 10);
        Run(a, 6 * 365 + 17);
        Run(b, 6 * 365 + 17);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(b.State));
        Assert.True(a.State.Demography.Births > 0 && a.State.Demography.Successions > 0);

        var json = SaveGame.Serialize(a);
        var c = SaveGame.Load(w.Data, json, out var warnings);
        Assert.Empty(warnings);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(c.State));
        // Ruler modifiers are cached: the loaded game must compute the same values.
        foreach (var country in a.State.Countries)
            Assert.Equal(a.CountryMod(country.Id, ModKeys.TaxEfficiency), c.CountryMod(country.Id, ModKeys.TaxEfficiency));
        Run(a, 3 * 365);
        Run(c, 3 * 365);
        Assert.Equal(SaveGame.StateHash(a.State), SaveGame.StateHash(c.State));
    }

    [Fact]
    public void MalePreferencePrefersSonsThenDaughtersBeforeBrothers()
    {
        var sim = WithScenario("male_preference", Family);
        var king = Named(sim, "Bernard");
        Assert.Equal(king.Id, sim.State.Countries[0].Ruler);
        Assert.Equal("Fulk", sim.HeirOf(0).Heir?.Name);
        sim.Kill(king, DeathCause.Natural);
        Assert.Equal("Fulk", sim.RulerOf(0)?.Name);
        sim.Kill(Named(sim, "Fulk"), DeathCause.Natural);
        Assert.Equal("Eleanor", sim.RulerOf(0)?.Name);
        Assert.Equal(DeathCause.Natural, king.Cause);
        Assert.Equal(3, sim.State.Countries[0].Reigns.Count);
        Assert.Equal(ReignEnd.Death, sim.State.Countries[0].Reigns[0].Ended);
    }

    [Fact]
    public void AgnaticPrimogenitureSkipsDaughters()
    {
        var sim = WithScenario("agnatic", Family);
        sim.Kill(Named(sim, "Bernard"), DeathCause.Natural);
        sim.Kill(Named(sim, "Fulk"), DeathCause.Natural);
        Assert.Equal("Charles", sim.RulerOf(0)?.Name);
        Assert.Equal("Agnatic primogeniture", sim.State.Countries[0].Reigns[^1].How);
        // With no man of the line left, a woman can only come in as nearest kin, outside the law.
        var (heir, how) = sim.HeirOf(0);
        Assert.Equal("Eleanor", heir?.Name);
        Assert.Equal("Nearest kin", how);
    }

    [Fact]
    public void WithoutAnyHeirTheCrownGoesToKinThroughOtherLinesThenToANewHouse()
    {
        // Agnatic law, no male-line kin: the king's dead sister's son of another house is the nearest kin.
        const string chars = """
            "father": { "name": "Arnaud", "house": "anjou", "birth": "1260.1.1", "death": "1320.1.1" },
            "king":   { "name": "Bernard", "house": "anjou", "birth": "1290.1.1", "father": "father" },
            "sister": { "name": "Clemence", "house": "anjou", "female": true, "birth": "1292.1.1", "death": "1330.1.1", "father": "father", "spouse": "count" },
            "count":  { "name": "Denis", "house": "blois", "birth": "1288.1.1", "death": "1331.1.1", "spouse": "sister" },
            "nephew": { "name": "Etienne", "house": "blois", "birth": "1312.1.1", "father": "count", "mother": "sister" }
            """;
        var sim = WithScenario("agnatic", chars);
        int blois = Named(sim, "Etienne").House;
        sim.Kill(Named(sim, "Bernard"), DeathCause.Murder);
        Assert.Equal("Etienne", sim.RulerOf(0)?.Name);
        Assert.Equal(blois, sim.RulingHouse(0));
        Assert.Equal(1, sim.State.Demography.HouseChanges);

        // Nobody related to the last ruler at all: a new house takes the throne.
        int before = sim.State.Houses.Count;
        sim.Kill(Named(sim, "Etienne"), DeathCause.Battle);
        var r = sim.RulerOf(0);
        Assert.NotNull(r);
        Assert.True(r!.Alive && sim.IsAdult(r));
        Assert.True(r.House >= before, "expected a newly founded house");
        Assert.Equal(1, sim.State.Demography.NewHouseSuccessions);
    }

    [Fact]
    public void ElectiveMonarchyElectsAnAdultLayman()
    {
        var sim = WithScenario("elective", Family);
        sim.Kill(Named(sim, "Bernard"), DeathCause.Natural);
        var r = sim.RulerOf(0)!;
        Assert.False(r.Female);
        Assert.True(sim.IsAdult(r) && !r.Church);
        // The family, or a man of one of the realm's lords' houses (they are electable too).
        Assert.True(new[] { "Charles", "Fulk" }.Contains(r.Name) || sim.LordOfHouse(r.House) != null, $"elected {r.Name}");
    }

    [Fact]
    public void AMinorRulesUnderARegentUntilMajority()
    {
        const string chars = """
            "king":  { "name": "Bernard", "house": "anjou", "birth": "1290.1.1", "spouse": "queen" },
            "queen": { "name": "Douce", "house": "blois", "female": true, "birth": "1300.1.1", "spouse": "king" },
            "son":   { "name": "Fulk", "house": "anjou", "birth": "1321.3.1", "father": "king", "mother": "queen", "traits": ["robust"] }
            """;
        var sim = WithScenario("male_preference", chars);
        var country = sim.State.Countries[0];
        Assert.False(country.Minority);
        sim.Kill(Named(sim, "Bernard"), DeathCause.Natural);
        var fulk = Named(sim, "Fulk");
        Assert.Equal(fulk.Id, country.Ruler);
        Assert.True(country.Minority);
        // Where the realm has lords they choose the regent among the mother, the king's kinsmen and the greatest lords;
        // without a majority a council governs (succession wars, "Regency politics"). Without lords, the mother.
        if (sim.LordsOf(0).Count == 0) Assert.Equal(Named(sim, "Douce").Id, country.Regent);
        else Assert.True(country.Regent == Named(sim, "Douce").Id || country.Regent == -1 || sim.Ch(country.Regent) is { Alive: true },
                         $"regent {country.Regent}");
        Assert.Contains(sim.RulerModifiers(0), m => m.Label.StartsWith("Regency"));
        var b = new Breakdown();
        sim.CountryMod(0, ModKeys.TaxEfficiency, b);
        Assert.Contains(b.Lines, l => l.Label.StartsWith("Regency"));

        // Fulk turns 16 on 1 March 1337.
        Run(sim, 70);
        Assert.True(fulk.Alive, "Fulk died before his majority with this seed; pick another seed");
        Assert.False(country.Minority);
        Assert.Equal(-1, country.Regent);
        Assert.DoesNotContain(sim.RulerModifiers(0), m => m.Label.StartsWith("Regency"));
    }

    [Fact]
    public void RulerTraitsAndSkillsAppearInModifierBreakdowns()
    {
        var sim = Simulation.NewGame(w.Data, 2);
        // A ruler whose governance is not exactly average (an average one adds no line).
        int c = sim.State.Countries.FindIndex(x => !x.Minority && sim.RulerModifiers(x.Id).Any(m => m.Label.StartsWith("Ruler's governance")));
        var ruler = sim.RulerOf(c)!;
        ruler.Traits.RemoveAll(t => t == "diligent" || t == "idle");
        ruler.Skills[Skill.Governance] = sim.CR.Generation.SkillMax;
        sim.AddTrait(ruler, Trait(sim, "diligent"));
        var b = new Breakdown();
        double v = sim.CountryMod(c, ModKeys.TaxEfficiency, b);
        Assert.Contains(b.Lines, l => l.Label == "Ruler: Diligent");
        Assert.Contains(b.Lines, l => l.Label.StartsWith("Ruler's governance"));
        Assert.True(v != 0);
        // Scaled by the weight of the person in the realm's revenue (structures.md §5): the data's rate a point × π.
        double pi = sim.Personalness(c, PersonalFunction.Revenue);
        double per = sim.CR.SkillList[Skill.Governance].RulerPerPoint[ModKeys.TaxEfficiency];
        int skill = sim.SkillOf(ruler, Skill.Governance);
        Assert.True(pi < 1);
        Assert.Contains(b.Lines, l => l.Label.StartsWith("Ruler's governance") &&
                                      Math.Abs(l.Value - per * (skill - sim.CR.Generation.SkillMean) * pi) < 1e-9);
        // No ruler term touches the peasants' satisfaction (structures.md §5).
        var sat = new Breakdown();
        sim.CountryMod(c, ModKeys.Satisfaction, sat);
        Assert.DoesNotContain(sat.Lines, l => l.Label.StartsWith("Ruler"));
    }

    [Fact]
    public void RulersAndMenOfTheRulingHouseCanCommandOthersCannot()
    {
        var sim = Simulation.NewGame(w.Data, 4);
        int c = sim.State.Countries.FindIndex(x => x.Alive && !x.Minority);
        // Most realms start without a field army now (the start force is what the budget carries): raise one if needed.
        var army = sim.State.Armies.FirstOrDefault(a => a.Owner == c) ?? sim.CreateArmy(c, sim.State.Countries[c].Capital, 1, 1.0);
        var ruler = sim.RulerOf(c)!;
        ruler.Traits.RemoveAll(t => Trait(sim, t).PreventsCommand);
        Assert.True(sim.Execute(new AssignCommanderCmd(c, army.Id, ruler.Id)).Ok);
        Assert.Equal(ruler.Id, army.Commander);
        var stranger = sim.State.Characters.First(x => x.Alive && x.House != ruler.House && x.Country != c);
        Assert.False(sim.Execute(new AssignCommanderCmd(c, army.Id, stranger.Id)).Ok);
        Assert.True(sim.Execute(new AssignCommanderCmd(c, army.Id, -1)).Ok);
        Assert.Equal(-1, army.Commander);
    }

    [Fact]
    public void LivingPopulationStaysBoundedAndPlausibleOverACentury()
    {
        var sim = Simulation.NewGame(w.Data, 21);
        int start = sim.State.Characters.Count(c => c.Alive);
        int max = start, maxLords = sim.State.Realm.Lords.Count(l => l.Alive);
        for (int year = 0; year < 100; year++)
        {
            Run(sim, 365);
            max = Math.Max(max, sim.State.Characters.Count(c => c.Alive));
            maxLords = Math.Max(maxLords, sim.State.Realm.Lords.Count(l => l.Alive));
        }
        int alive = sim.State.Countries.Count(c => c.Alive);
        // Ruling houses and their spouses, plus the lords' houses (the head, his heir and their close family).
        Assert.True(max <= 60 * sim.State.Countries.Count + 15 * maxLords, $"living characters peaked at {max} (start {start}, lords up to {maxLords})");
        Assert.True(sim.State.Characters.Count <= 3 * max, $"{sim.State.Characters.Count} kept for {max} living: pruning does not work");

        foreach (var country in sim.State.Countries.Where(c => c.Alive))
        {
            var r = sim.RulerOf(country.Id);
            Assert.True(r is { Alive: true, Church: false }, $"{country.Name} has no living ruler");
        }
        foreach (var c in sim.State.Characters)
        {
            foreach (int k in c.Children) Assert.NotNull(sim.Ch(k));
            if (c.Alive && c.Spouse >= 0) Assert.Equal(c.Id, sim.Ch(c.Spouse)!.Spouse);
        }
        foreach (var h in sim.State.Houses)
            Assert.Equal(h.Living, sim.State.Characters.Count(c => c.Alive && c.House == h.Id));

        // Broad plausibility against the research targets (docs/research/demography_and_succession.md);
        // the small world gives noisy numbers, the CLI run on the full map gives tighter ones.
        var d = sim.Demography();
        // With epidemics the small test world is hit harder and more often than the full map (which gives about 24).
        Assert.InRange(d.MaleE0, 13, 36);
        Assert.InRange(d.DieBefore5, 0.22, 0.50);
        Assert.InRange(d.MeanReign, 14, 32);
        Assert.InRange(d.SonlessShare, 0.15, 0.5);
        Assert.InRange(d.AdultMaleViolentShare, 0.1, 0.45);
    }

    [Fact]
    public void BadTraitsAndScenarioCharactersAreReported()
    {
        var src = new MemoryDataSource(w.Source);
        src.Put("common/traits/99_bad.json", """
            { "bad": { "name": "Bad", "kind": "moody", "ruler": { "tax_efficency": 0.1 }, "skills": { "charm": 1 }, "opposites": ["nobody"] } }
            """);
        src.Put("history/characters.json", """
            { "characters": { "x": { "name": "X", "birth": "1300.1.1", "father": "nobody" } } }
            """);
        var e = Assert.Throws<DataException>(() => GameData.Load(src));
        Assert.Contains(e.Errors, x => x.Contains("moody"));
        Assert.Contains(e.Errors, x => x.Contains("tax_efficency"));
        Assert.Contains(e.Errors, x => x.Contains("charm"));
        Assert.Contains(e.Errors, x => x.Contains("nobody"));
    }
}
