using System.Text.Json;
using Sim.Scheduling;
using Xunit;

namespace Sim.Tests;

/// <summary>
/// The schedule as data (docs/design/architecture.md, C.2; stage 1): the table of steps and handlers passes its
/// start-up checks; the declarations (sim/ScheduleAccess.cs) contain every access the analyser measures
/// (docs/design/architecture_graph/access.json, kept equal to the code by <c>deps check</c>); each check fails when
/// it should.
/// </summary>
public class ScheduleTests
{
    sealed class Measured
    {
        public Dictionary<string, StepAccess> Steps { get; set; } = new();
        public Dictionary<string, List<string>> Lags { get; set; } = new();
    }

    sealed class StepAccess
    {
        public List<string> Writes { get; set; } = new();
        public List<string> Reads { get; set; } = new();
        public List<string> Triggers { get; set; } = new();
        public List<string> Streams { get; set; } = new();
    }

    static Measured Load() =>
        JsonSerializer.Deserialize<Measured>(File.ReadAllText(Path.Combine(WorldFixture.FindRoot(), "docs", "design", "architecture_graph", "access.json")))!;

    static Dictionary<string, Access> Declared() => Sim.Declared.Steps.ToDictionary(a => a.Step);

    [Fact]
    public void The_schedule_passes_its_start_up_checks()
    {
        Assert.Empty(Plan.Check(Simulation.Steps, Simulation.Handlers, Sim.Declared.Steps));
        var plan = Simulation.SchedulePlan;
        Assert.Equal(Simulation.Steps.Length, plan.Year.Length);
        Assert.All(plan.Day, s => Assert.Equal(Phase.Day, s.Phase));
        Assert.DoesNotContain(plan.Month, s => s.Phase == Phase.Year);
    }

    /// <summary>
    /// Every step and handler is in the record, and every module, cascade and stream the analyser measured for it is
    /// declared; every lag it measured (a step reading what a later step writes) is declared. The events step counts
    /// its handlers' declarations as its own.
    /// </summary>
    [Fact]
    public void The_declarations_contain_the_measured_access()
    {
        var measured = Load();
        var decl = Declared();
        var ids = Simulation.Steps.Select(s => s.Id).Concat(Simulation.Handlers.Select(h => h.Id)).ToList();
        var missing = ids.Where(id => !measured.Steps.ContainsKey(id)).ToList();
        Assert.True(missing.Count == 0, $"not in access.json (run `deps lock`): {string.Join(", ", missing)}");

        var handlers = Simulation.Handlers.Select(h => decl[h.Id]).ToList();
        string eventsId = Simulation.Steps.Single(s => s.Name == Plan.EventsStep).Id;
        IEnumerable<string> Of(string id, Func<Access, IEnumerable<string>> part) =>
            id == eventsId ? part(decl[id]).Concat(handlers.SelectMany(part)) : part(decl[id]);

        var gaps = new List<string>();
        foreach (var (id, m) in measured.Steps)
        {
            if (id == "day:calendar") continue; // the tick's own State.Day++, before every step
            if (!decl.ContainsKey(id)) { gaps.Add($"{id}: measured but not declared"); continue; }
            void Need(string what, IEnumerable<string> have, IEnumerable<string> need)
            {
                var h = have.ToHashSet();
                foreach (var x in need.Where(x => !h.Contains(x))) gaps.Add($"{id} {what} {x}");
            }
            Need("reads", Of(id, a => a.ReadSet), m.Reads);
            Need("writes", Of(id, a => a.WriteSet), m.Writes);
            Need("triggers", Of(id, a => a.TriggerSet), m.Triggers);
            Need("draws from", Of(id, a => a.Streams ?? []), m.Streams);
        }
        var byName = Simulation.Steps.ToDictionary(s => s.Name, s => s.Id);
        foreach (var (kind, lags) in measured.Lags)
            foreach (var line in lags) // "reader < writer: Module, Module"
            {
                string reader = line[..line.IndexOf(" < ", StringComparison.Ordinal)];
                if (!byName.TryGetValue(reader, out var id)) { gaps.Add($"{kind} lag of {reader}, which is no step"); continue; }
                var said = Of(id, a => a.LagSet).ToHashSet();
                foreach (var module in line[(line.IndexOf(": ", StringComparison.Ordinal) + 2)..].Split(", "))
                    if (!said.Contains(module)) gaps.Add($"{id} lag on {module} ({kind}: {line})");
            }
        Assert.True(gaps.Count == 0, "run `deps declare` (tools/Deps):\n" + string.Join("\n", gaps.Take(40)));
    }

    /// <summary>Each declared owner names a field of the shared tables (sim/State/GameState.cs) that exists.</summary>
    [Fact]
    public void The_owners_name_fields_of_the_shared_tables()
    {
        var asm = typeof(Simulation).Assembly;
        var bad = new List<string>();
        foreach (var (key, module) in Sim.Declared.Owners)
        {
            int dot = key.LastIndexOf('.');
            var type = asm.GetType("Sim.State." + key[..dot]);
            string member = key[(dot + 1)..];
            if (type == null || type.GetMember(member, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                                                       | System.Reflection.BindingFlags.NonPublic).Length == 0)
                bad.Add($"{key} = {module}");
        }
        Assert.Empty(bad);
    }

    [Fact]
    public void A_missing_lag_fails_the_checks()
    {
        var decl = Sim.Declared.Steps.ToArray();
        int i = Array.FindIndex(decl, a => a.Unread.Length > 0);
        string module = decl[i].Unread.Split(' ')[0];
        decl[i] = decl[i] with { Unread = string.Join(" ", decl[i].Unread.Split(' ').Skip(1)) };
        var problems = Plan.Check(Simulation.Steps, Simulation.Handlers, decl);
        Assert.Contains(problems, p => p.StartsWith($"{decl[i].Step} reads {module}, which "));
        Assert.Throws<InvalidOperationException>(() => Plan.Build(Simulation.Steps, Simulation.Handlers, decl));
    }

    [Fact]
    public void A_lag_that_is_not_one_fails_the_checks()
    {
        var decl = Sim.Declared.Steps.ToArray();
        int i = Array.FindIndex(decl, a => a.Step == "year:prune_characters");
        decl[i] = decl[i] with { Lags = [.. decl[i].Lags, new Lag("Climate", Verdict.Meant, "a test")] };
        Assert.Contains(Plan.Check(Simulation.Steps, Simulation.Handlers, decl),
            p => p.StartsWith("year:prune_characters declares a lag on Climate, but no later step writes Climate"));
    }

    [Fact]
    public void A_step_listed_against_its_stated_order_fails_the_checks()
    {
        var steps = Simulation.Steps.ToArray();
        int markets = Array.FindIndex(steps, s => s.Name == "markets");
        steps[markets] = steps[markets] with { Before = null, After = "harvest" };
        Assert.Contains(Plan.Check(steps, Simulation.Handlers, Sim.Declared.Steps), p => p == "markets is meant to run after harvest but is listed before it");
    }

    /// <summary>A new step that writes what another writes, and reads nothing that orders it, must say where it stands.</summary>
    [Fact]
    public void Two_writers_ordered_only_by_the_list_fail_the_checks()
    {
        // A module one step alone writes (a handler's writes count as the events step's).
        var decl = Declared();
        IEnumerable<string> Writes(Step s) => s.Name == Plan.EventsStep
            ? decl[s.Id].WriteSet.Concat(Simulation.Handlers.SelectMany(h => decl[h.Id].WriteSet))
            : decl[s.Id].WriteSet;
        var (module, writer) = Simulation.Steps.SelectMany(s => Writes(s).Distinct().Select(m => (m, s.Name)))
            .GroupBy(x => x.m).Where(g => g.Count() == 1).Select(g => g.Single()).OrderBy(x => x.m, StringComparer.Ordinal).First();
        var probe = new Step("probe", Phase.Day, "Core", _ => { });
        var steps = Simulation.Steps.Append(probe).ToArray();
        var withProbe = Sim.Declared.Steps.Append(new Access("day:probe", Writes: module)).ToArray();
        Assert.Contains(Plan.Check(steps, Simulation.Handlers, withProbe), p => p.StartsWith($"{writer} and probe both write {module}, "));
        steps[^1] = probe with { After = writer };
        Assert.DoesNotContain(Plan.Check(steps, Simulation.Handlers, withProbe), p => p.Contains("both write"));
    }
}
