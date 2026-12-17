using Sim.Data;
using Sim.State;
using Sim.Stats;
using Xunit;
using Xunit.Abstractions;

namespace Sim.Tests;

/// <summary>
/// Why wars begin, stage 1: stakes and occasions in shadow (docs/design/war_motives.md §5 stage 1). Off, nothing is
/// computed; on, the state is the same as off (nothing reads the shadow and nothing is saved); a game saved and loaded
/// with it on goes on in lockstep with the game that was not saved, and its shadow says the same; the paired tests (a
/// neighbour's king dies leaving a son of six against an adult son; a squeezed lord against the same lord not
/// squeezed); every justified war the present AI declares has its claim or wrong on the court's list; a weighing's
/// breakdown sums to its stake.
/// </summary>
[Collection("world")]
public class WarStakesTests
{
    readonly WorldFixture w;
    readonly ITestOutputHelper output;
    GameData? dataOn;

    public WarStakesTests(WorldFixture w, ITestOutputHelper output) { this.w = w; this.output = output; }

    GameData On => dataOn ??= GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"war_stakes_shadow\": true }"));

    /// <summary>Records what the shadow hands its observer.</summary>
    sealed class Log : IWarStakesObserver
    {
        public readonly List<WarShadowDecision> Decisions = new();
        public readonly List<WarShadowCouncil> Councils = new();
        public void Decision(WarShadowDecision d) => Decisions.Add(d);
        public void Council(WarShadowCouncil c) => Councils.Add(c);

        /// <summary>The log as text (occasions, weighings and answers), to compare two games' shadows.</summary>
        public string Text(int fromDay)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in Councils.Where(x => x.Day >= fromDay))
            {
                sb.Append($"C {c.Day} {c.Country}:");
                foreach (var o in c.Occasions) sb.Append($" {o.Kind}/{o.Target}/{o.Since}");
                foreach (var x in c.Weighed) sb.Append($" W{x.Target}:{x.Stake:R}:{x.Go}");
                sb.AppendLine();
            }
            foreach (var d in Decisions.Where(x => x.Day >= fromDay))
            {
                sb.Append($"D {d.Day} {d.Country} {d.Chosen} {d.PutOff}:");
                foreach (var k in d.Candidates) sb.Append($" {k.Target}:{k.Refusal}:{k.Weighing.Stake:R}:{string.Join(",", k.Occasions.Select(o => o.Kind))}");
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }

    // ------------------------------------------------------------------ off, and on reads only

    [Fact]
    public void OffNothingIsComputed()
    {
        var s = Simulation.NewGame(w.Data, 1);
        Assert.False(s.D.WarStakesShadow);
        var log = new Log();
        s.WarStakes = log;
        for (int i = 0; i < 400; i++) s.Tick();
        Assert.Empty(log.Councils);
        Assert.Empty(log.Decisions);
    }

    /// <summary>On, the shadow reads the world and writes nothing: three years with it end in the state of three years
    /// without it, on two seeds, while it hands councils and decisions to its observer.</summary>
    [Theory]
    [InlineData(2UL)]
    [InlineData(5UL)]
    public void OnItReadsOnly(ulong seed)
    {
        var off = Simulation.NewGame(w.Data, seed);
        var on = Simulation.NewGame(On, seed);
        var log = new Log();
        on.WarStakes = log;
        for (int i = 0; i < 3 * 365; i++) { off.Tick(); on.Tick(); }
        Assert.Equal(SaveGame.StateHash(off.State), SaveGame.StateHash(on.State));
        Assert.NotEmpty(log.Councils);
        Assert.NotEmpty(log.Decisions);
        Assert.DoesNotContain("WarStakes", SaveGame.Serialize(on));
        output.WriteLine($"seed {seed}: {log.Councils.Count} councils, {log.Councils.Sum(c => c.Occasions.Count)} occasions, " +
                         $"{log.Councils.Sum(c => c.Weighed.Count)} weighed; {log.Decisions.Count} decisions, {log.Decisions.Sum(d => d.Candidates.Count)} candidates");
    }

    /// <summary>
    /// Code review wave 3's rule for a shadow that is not saved: it must gate nothing. The generated world with its
    /// geography (data/), seeds 1 and 2, the switch on: a game saved and loaded at several points of the year (mid-month,
    /// the first of a month, the first of a year, a council's day) goes on in lockstep with the game that was not saved,
    /// state and shadow alike.
    /// </summary>
    [SlowFact]
    public void SavedAndLoadedTheShadowGoesOnInLockstep()
    {
        var root = WorldFixture.FindRoot();
        var data = GameData.Load(WorldFixture.WithDefines(new LayeredDataSource(Path.Combine(root, "data"), null), "{ \"war_stakes_shadow\": true }"));
        foreach (ulong seed in new ulong[] { 1, 2 })
        {
            var a = Simulation.NewGame(data, seed);
            var logA = new Log();
            a.WarStakes = logA;
            int day = 0;
            foreach (int at in new[] { 200, 290, 365 + 14, 2 * 365 - 1, 2 * 365 + 61 })
            {
                for (; day < at; day++) a.Tick();
                var b = SaveGame.Load(data, SaveGame.Serialize(a), out var warnings);
                Assert.Empty(warnings);
                var logB = new Log();
                b.WarStakes = logB;
                int from = a.State.Day + 1;
                for (int i = 0; i < 45; i++, day++)
                {
                    a.Tick(); b.Tick();
                    Assert.True(SaveGame.StateHash(a.State) == SaveGame.StateHash(b.State), $"seed {seed}: loaded on day {at} of the run, the state differs {i + 1} days later");
                }
                Assert.Equal(logA.Text(from), logB.Text(from));
                output.WriteLine($"seed {seed}, saved after {at} days: 45 days in lockstep; {logB.Councils.Count} councils, {logB.Decisions.Count} decisions alike");
            }
        }
    }

    // ------------------------------------------------------------------ paired tests

    string Tag(int i) => w.Data.Scenario.Countries[i].Tag;

    /// <summary>A game whose first country is ruled by the given family (as CharacterTests sets one up).</summary>
    Simulation WithFamily(string characters, ulong seed = 5)
    {
        var src = WorldFixture.WithDefines(w.Source, "{ \"war_stakes_shadow\": true }");
        string culture = w.Data.Cultures.All[0].Id, religion = w.Data.Religions.All[0].Id;
        src.Put("history/characters.json", $$"""
            {
              "houses": { "anjou": { "name": "Anjou", "culture": "{{culture}}", "religion": "{{religion}}", "country": "{{Tag(0)}}" } },
              "characters": { {{characters}} },
              "countries": { "{{Tag(0)}}": { "ruler": "king", "succession": "male_preference" } }
            }
            """);
        return Simulation.NewGame(GameData.Load(src), seed);
    }

    /// <summary>
    /// Design §5 stage 1: a neighbour's king dies leaving a son of six, against the same king leaving a son of thirty.
    /// The death is an occasion in both (the year after a ruler's death: R§1.2); the minority is on the neighbour's list
    /// only with the child; nothing else on the list differs.
    /// </summary>
    [Fact]
    public void AMinorHeirOpensAnOccasionAnAdultHeirDoesNot()
    {
        List<WarOccasion> After(string sonBirth)
        {
            var s = WithFamily($$"""
                "king": { "name": "Bernard", "house": "anjou", "birth": "1290.1.1" },
                "son":  { "name": "Fulk", "house": "anjou", "birth": "{{sonBirth}}", "father": "king" }
                """);
            s.Kill(s.State.Characters.First(c => c.Name == "Bernard"), DeathCause.Natural);
            int neighbour = s.Neighbours(0).First(n => s.State.Countries[n].Alive);
            return s.OccasionsOf(neighbour).Where(o => o.Target == 0).ToList();
        }
        var child = After("1331.1.1");
        var adult = After("1307.1.1");
        Assert.Contains(child, o => o.Kind == WarOccasionKind.Succession);
        Assert.Contains(adult, o => o.Kind == WarOccasionKind.Succession);
        Assert.Contains(child, o => o.Kind == WarOccasionKind.Minority);
        Assert.DoesNotContain(adult, o => o.Kind == WarOccasionKind.Minority);
        Assert.Equal(adult.Select(o => o.Kind).OrderBy(k => k), child.Select(o => o.Kind).Where(k => k != WarOccasionKind.Minority).OrderBy(k => k));
    }

    /// <summary>Design §5 stage 1: one lord squeezed against the same lord not squeezed (his rents' twenty-year average
    /// raised by half): his stake differs by the squeeze line and nothing else.</summary>
    [Fact]
    public void ASqueezedLordsStakeDiffersByTheSqueezeLineOnly()
    {
        var s = Simulation.NewGame(On, 3);
        for (int i = 0; i < 400; i++) s.Tick(); // the lords' first reckonings and the wages' averages
        var lord = s.State.Realm.Lords.Where(l => l.Realm >= 0 && s.State.Countries[l.Realm].Alive && l.LastIncome > 0 && s.Squeeze(l.Id) < 0.01)
            .OrderBy(l => l.Id).FirstOrDefault(l => s.Neighbours(l.Realm).Any(n => s.State.Countries[n].Alive));
        Assert.NotNull(lord);
        int enemy = s.Neighbours(lord!.Realm).First(n => s.State.Countries[n].Alive);
        var (aim, provinces) = s.SuggestAim(lord.Realm, enemy);
        var view = s.ProposedView(lord.Realm, enemy, aim, provinces);
        var plain = s.LordStake(lord, enemy, view, 2, explain: true);
        s.State.Wages!.Lords[lord.Id].IncomeAvg = lord.LastIncome * 1.5;
        Assert.True(s.Squeeze(lord.Id) > 0.3);
        var squeezed = s.LordStake(lord, enemy, view, 2, explain: true);
        Assert.Equal(0, plain.Squeeze);
        Assert.Equal(12 * s.Squeeze(lord.Id), squeezed.Squeeze, 9);
        Assert.Equal(plain.Plunder, squeezed.Plunder);
        Assert.Equal(plain.Months + squeezed.Squeeze, squeezed.Months, 9);
        var added = squeezed.Why!.Lines.Where(l => l.Kind != Breakdown.Kind.Note).Except(plain.Why!.Lines).ToList();
        Assert.Single(added);
        Assert.StartsWith("His rents are", added[0].Label);
        Assert.Empty(plain.Why!.Lines.Where(l => l.Kind != Breakdown.Kind.Note).Except(squeezed.Why!.Lines));
    }

    // ------------------------------------------------------------------ wrong if: the detectors miss what the AI reads

    /// <summary>
    /// Design §5 stage 1, "wrong if": a claim or a wrong the present AI acts on is on no court's list. Every candidate the
    /// AI found just (a claim on every province it names, a claim by blood, land of ours it holds, a wrong to avenge) has
    /// an occasion of that kind against its target. And a weighing's breakdown sums to its stake.
    /// </summary>
    [Fact]
    public void EveryJustCauseTheAiReadsIsOnTheList()
    {
        var s = Simulation.NewGame(On, 4);
        var log = new Log();
        s.WarStakes = log;
        for (int i = 0; i < 6 * 365; i++) s.Tick();
        var just = log.Decisions.SelectMany(d => d.Candidates).Where(k => k.Just).ToList();
        Assert.NotEmpty(just);
        var claims = new[] { WarOccasionKind.ThroneClaim, WarOccasionKind.LostLand, WarOccasionKind.RecordedClaim, WarOccasionKind.CulturalMajority,
                             WarOccasionKind.Wrong, WarOccasionKind.TieBroken };
        foreach (var k in just) Assert.Contains(k.Occasions, o => claims.Contains(o.Kind));
        output.WriteLine($"{just.Count} just candidates of {log.Decisions.Sum(d => d.Candidates.Count)}, every one with its claim or wrong on the list");

        var d0 = log.Decisions.First(d => d.Candidates.Count > 0);
        var k0 = d0.Candidates[0];
        var again = s.WeighWar(d0.Country, k0.Target, k0.Aim, k0.Provinces, explain: true);
        double sum = again.Crown!.Lines.Where(l => l.Kind == Breakdown.Kind.Add).Sum(l => l.Value);
        Assert.Equal(again.Stake, sum, 6);
    }
}
