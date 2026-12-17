using System.Globalization;
using System.Text;
using Sim.Data;

namespace Sim.Tests;

/// <summary>
/// The climate as a module (sim/Systems/Climate.cs, ClimateRecords.cs; docs/design/architecture.md, part F): saved and
/// loaded at any point of the year, above all on the days around the agricultural turn when its steps change its state,
/// the loaded game's climate answers every question of its read interface as the game that ran on does, day by day.
/// </summary>
[Collection("world")]
public class ClimateModuleTests
{
    readonly WorldFixture w;

    public ClimateModuleTests(WorldFixture w) { this.w = w; }

    /// <summary>
    /// The climate's view: its saved state (ClimateState, as the save writes it) and, for every peopled land province, each
    /// value its read interface gives (the year's fields, the flood, the yield, the explanation, this month's season and
    /// storms), printed exactly (round-trip), one province a line.
    /// </summary>
    static string View(Simulation s)
    {
        var c = s.Climate;
        var sb = new StringBuilder();
        sb.Append(ModuleLockstep.Saved(s.State.Climate)).Append('\n');
        if (!c.On) return sb.ToString();
        sb.Append("monsoon ").Append(R(c.Monsoon())).Append('\n');
        int month = s.Date.Month;
        for (int p = 0; p < s.Map.Count; p++)
        {
            if (s.Map.Provinces[p].Sea) { sb.Append(p).Append(" storms ").Append(R(c.Storminess(p, month))).Append('\n'); continue; }
            var (t, wet) = c.SeasonAnomaly(p, month);
            var (perDegree, perWet, flood) = c.SensitivityOf(p);
            sb.Append(p).Append(' ').AppendJoin(' ', new[]
            {
                R(c.Summer(p)), R(c.WinterTemp(p)), R(c.DecadeTemp(p)), R(c.Wetness(p)), R(c.Veil(p)), R(c.FloodIndex(p)),
                R(c.YieldChange(p)), R(c.LocalShare(p)), R(c.YieldVariance(p)), R(t), R(wet), R(perDegree), R(perWet),
                flood ? "flood" : "-", c.WinterMonthsThisYear(p).ToString(CultureInfo.InvariantCulture),
                R(c.GrowingSeasonThisYear(p)), c.NodeOf(p).ToString(CultureInfo.InvariantCulture),
            }).Append(' ').Append(c.Cause(p) ?? "(no cause)").Append('\n');
        }
        return sb.ToString();
        static string R(double v) => v.ToString("R", CultureInfo.InvariantCulture);
    }

    [Fact]
    public void LoadedClimateFollowsTheGameThatRanOn()
    {
        int turn = w.Data.Defines.HarvestMonth;
        int before = turn == 1 ? 12 : turn - 1;
        // Mid-year, the last day before the turn, the turn's first and second days, and the first of the year; each in the
        // first two years. Each copy follows the game 400 days, over the next turn.
        bool SavePoint(Date d) => d.Month == 3 && d.Day == 15 || d.Month == before && d.Day == 28 || d.Month == turn && d.Day <= 2
            || d.IsFirstOfYear;
        var (problems, copies) = ModuleLockstep.Run(w.Data, 21, 2 * 365, SavePoint, 400, View);
        Assert.True(problems.Count == 0, string.Join("\n", problems.Take(5)));
        Assert.True(copies >= 8, $"only {copies} save points");
    }

    [Fact]
    public void ClimateSwitchedOnMidGameStartsAtItsFirstStepAndSurvivesSaves()
    {
        // A game begun with the climate off and loaded with it on (a mod added): the climate starts in its first month step
        // (climate_year_ended), and a save from then on loads to the same climate.
        var off = LoadDefines("{ \"climate_enabled\": false }");
        var on = LoadDefines("{ \"climate_enabled\": true }");
        var a = Simulation.NewGame(off, 5);
        for (int i = 0; i < 40; i++) a.Tick();
        Assert.Null(a.State.Climate);
        var b = SaveGame.Load(on, SaveGame.Serialize(a), out _);
        Assert.Null(b.State.Climate);
        while (!b.Date.IsFirstOfMonth) b.Tick();
        Assert.NotNull(b.State.Climate);
        var c = SaveGame.Load(on, SaveGame.Serialize(b), out _);
        Assert.Equal(View(b), View(c));
        for (int i = 0; i < 400; i++) { b.Tick(); c.Tick(); }
        Assert.Equal(View(b), View(c));
        Assert.Equal(SaveGame.StateHash(b.State), SaveGame.StateHash(c.State));
    }

    GameData LoadDefines(string defines)
    {
        var m = new MemoryDataSource(w.Source);
        m.Put("common/defines/99_test_climate_module.json", Encoding.UTF8.GetBytes(defines));
        return GameData.Load(m);
    }
}
