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
        // Stage 2: the war's own income is set against its cost, never above it; the record's chances are chances.
        foreach (var ww in log.Councils.SelectMany(c => c.Weighed).Concat(log.Decisions.SelectMany(d => d.Candidates.Select(k => k.Weighing))))
        {
            Assert.True(ww.WarRate <= ww.Campaign + 1e-9);
            Assert.InRange(ww.WinChance + ww.LoseChance, 0, 1 + 1e-9);
            Assert.True(ww.HorizonYears > 0);
        }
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
        Assert.Equal(s.D.WarStakesHorizon == "reign" ? again.StakeReign : again.Stake, sum, 6);
    }

    // ------------------------------------------------------------------ stage 2 part 1: the record and the cost of defeat

    /// <summary>
    /// Stage 2: the odds come from the record by the forecast's answer, a finer row drawn toward its answer's by
    /// war_record_prior wars: the chance of winning and losing by the target's size against ours, the months and the
    /// footing by the kind of realm; a bin with no record reads its answer's; no record at all reads stage 1's 1, ½, 0
    /// and never lost.
    /// </summary>
    [Fact]
    public void TheRecordDrawsAKindTowardItsAnswer()
    {
        var data = GameData.Load(WorldFixture.WithDefines(w.Source, """
            { "war_stakes_shadow": true, "war_record_prior": 30,
              "war_record": { "Yes": [100, 0.7, 0.1, 10, 6], "Yes/feudal": [10, 0.3, 0.4, 20, 12], "Yes@larger": [30, 0.4, 0.3, 14, 0],
                              "keep/Yes": [500, 0.9] } }
            """));
        var s = Simulation.NewGame(data, 1);
        var feudal = s.OddsOf(ProspectVerdict.Yes, "feudal", 11);
        Assert.True(feudal.FromRecord);
        Assert.Equal((10 * 0.3 + 30 * 0.7) / 40, feudal.Win, 9);
        Assert.Equal((10 * 0.4 + 30 * 0.1) / 40, feudal.Lose, 9);
        Assert.Equal((10 * 20 + 30 * 10) / 40.0, feudal.Months, 9);
        Assert.Equal((10 * 12 + 30 * 6) / 40.0, feudal.Effort, 9);
        // By the target's size the chance of winning and losing; by the kind the months and the footing.
        var larger = s.OddsOf(ProspectVerdict.Yes, "feudal", 11, sizeRatio: 1.5);
        Assert.Equal("larger", Simulation.SizeBin(1.5));
        Assert.Equal((30 * 0.4 + 30 * 0.7) / 60, larger.Win, 9);
        Assert.Equal((30 * 0.3 + 30 * 0.1) / 60, larger.Lose, 9);
        Assert.Equal(feudal.Months, larger.Months, 9);
        Assert.Equal(feudal.Effort, larger.Effort, 9);
        var smaller = s.OddsOf(ProspectVerdict.Yes, "feudal", 11, sizeRatio: 0.2);
        Assert.Equal(0.7, smaller.Win, 9);
        var other = s.OddsOf(ProspectVerdict.Yes, "household", 11);
        Assert.Equal(0.7, other.Win, 9);
        Assert.Equal(6, other.Effort, 9);
        Assert.Equal(0.9, s.KeepShareOf(ProspectVerdict.Yes), 9);
        var none = s.OddsOf(ProspectVerdict.Doubtful, "feudal", 11);
        Assert.False(none.FromRecord);
        Assert.Equal(0.5, none.Win);
        Assert.Equal(0, none.Lose);
        Assert.Equal(11, none.Effort);
    }

    /// <summary>
    /// Stage 2, the cost of defeat: the same war weighed with a record where such wars are never lost and with one where
    /// half of them are. The stake falls by what a lost peace takes and the occupation of our border land, each times the
    /// chance of losing, and the interest on what they add to the debt; nothing else moves.
    /// </summary>
    [Fact]
    public void AWarThatMayBeLostWeighsWhatALostPeaceTakes()
    {
        WarWeighing Weigh(string lose)
        {
            string row = $"[100, 0.4, {lose}, 12, 8]";
            var data = GameData.Load(WorldFixture.WithDefines(w.Source,
                "{ \"war_stakes_shadow\": true, \"war_record\": { \"Yes\": " + row + ", \"Doubtful\": " + row + ", \"No\": " + row + " } }"));
            var s = Simulation.NewGame(data, 3);
            for (int i = 0; i < 200; i++) s.Tick();
            bool Fit(int x, int n) => s.State.Countries[n].Alive && s.CannotDeclareWar(x, n) == null && s.RevenueOnTheBorder(x, n) > 0;
            int c = Enumerable.Range(0, s.State.Countries.Count).First(x => s.State.Countries[x].Alive && s.WarsOf(x).Count == 0 && s.Neighbours(x).Any(n => Fit(x, n)));
            int n = s.Neighbours(c).First(n => Fit(c, n));
            var (aim, provinces) = s.SuggestAim(c, n);
            return s.WeighWar(c, n, aim, provinces, explain: false);
        }
        var never = Weigh("0");
        var half = Weigh("0.5");
        Assert.Equal(0, never.LoseChance);
        Assert.Equal(0.5, half.LoseChance);
        Assert.True(half.Occupation > 0);
        Assert.Equal(never.Campaign, half.Campaign, 9);
        Assert.Equal(never.WarRate, half.WarRate, 9);
        Assert.Equal(never.Land, half.Land, 9);
        Assert.Equal(never.Spoils, half.Spoils, 9);
        Assert.Equal(never.WillNotFight, half.WillNotFight, 9);
        double defeat = 0.5 * (half.LostLand + half.LostGold + half.LostTribute) + half.Occupation + (half.Interest - never.Interest);
        Assert.Equal(never.Stake - defeat, half.Stake, 9);
        Assert.True(half.Stake < never.Stake);
        output.WriteLine($"never lost {never.Stake:F2}, lost half the time {half.Stake:F2}: lost land {half.LostLand:F2}, gold {half.LostGold:F2}, tribute {half.LostTribute:F2}, occupation {half.Occupation:F2} months");
    }

    /// <summary>
    /// Stage 2: the record's cost line. The AI's wars cost on the books a + b × the forecast's figure (Campaign less
    /// WarRate plus Occupation), so the stake takes off what the line adds beyond that figure: a war the forecast thinks
    /// cheap costs more than it says. Without the line nothing is added.
    /// </summary>
    [Fact]
    public void AWarTheForecastThinksCheapCostsWhatSuchWarsHaveCost()
    {
        WarWeighing Weigh(string line)
        {
            const string row = "[100, 0.6, 0, 12, 8]";
            var data = GameData.Load(WorldFixture.WithDefines(w.Source,
                "{ \"war_stakes_shadow\": true, \"war_record\": { \"Yes\": " + row + ", \"Doubtful\": " + row + ", \"No\": " + row + line + " } }"));
            var s = Simulation.NewGame(data, 3);
            for (int i = 0; i < 200; i++) s.Tick();
            bool Fit(int x, int n) => s.State.Countries[n].Alive && s.CannotDeclareWar(x, n) == null;
            int c = Enumerable.Range(0, s.State.Countries.Count).First(x => s.State.Countries[x].Alive && s.WarsOf(x).Count == 0 && s.Neighbours(x).Any(n => Fit(x, n)));
            int n = s.Neighbours(c).First(n => Fit(c, n));
            var (aim, provinces) = s.SuggestAim(c, n);
            return s.WeighWar(c, n, aim, provinces, explain: false);
        }
        var none = Weigh("");
        var line = Weigh(", \"cost\": [500, 3, 0.5]");
        Assert.Equal(0, none.Beyond);
        double figure = line.Campaign - line.WarRate + line.Occupation;
        Assert.Equal(3 + (0.5 - 1) * figure, line.Beyond, 9);
        Assert.Equal(none.Campaign, line.Campaign, 9);
        Assert.Equal(none.Stake - line.Beyond - (line.Interest - none.Interest) - line.LoseChance * (line.LostGold - none.LostGold + line.LostTribute - none.LostTribute), line.Stake, 9);
        output.WriteLine($"the forecast's figure {figure:F2} months; the line adds {line.Beyond:F2}; stake {none.Stake:F2} -> {line.Stake:F2}");
    }
}

