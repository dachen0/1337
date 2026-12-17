using Sim.State;

namespace Sim.Scheduling;

/// <summary>When a step runs: every day, on the first of each month, or on the first of each year.</summary>
public enum Phase { Day, Month, Year }

/// <summary>
/// One step of the schedule (<see cref="Simulation.Steps"/>). <c>Name</c> is also the profiler's section;
/// <c>Module</c> is the system the step belongs to; <c>When</c>, if given, is read as the step's turn comes and the
/// step is skipped when it is false; <c>After</c> and <c>Before</c> name steps (space-separated) whose order to this one
/// is meant, checked at start.
/// </summary>
public sealed record Step(string Name, Phase Phase, string Module, Action<Simulation> Run,
    Func<Simulation, bool>? When = null, string? After = null, string? Before = null)
{
    /// <summary>The step's id in the declarations and in <c>access.json</c>: "day:technique", "month:markets".</summary>
    public string Id => $"{Phase.ToString().ToLowerInvariant()}:{Name}";
}

/// <summary>The handler of one kind of scheduled event (<see cref="Simulation.Handlers"/>), run by the events step.</summary>
public sealed record Handler(EventKind Kind, string Module, Action<Simulation, ScheduledEvent> Run)
{
    public string Id => $"event:{Kind}";
}

/// <summary>Whether a lag is meant: the word a declared lag carries once someone has read it (<see cref="Lag"/>).</summary>
public enum Verdict
{
    /// <summary>The reader wants the previous period's value, or a value held for a period, and gets it.</summary>
    Meant,
    /// <summary>Read, and the order decides the result, but nothing says which period was wanted: a question for the module's owner.</summary>
    Unknown,
    /// <summary>Read, and the reader seems to want this period's value and gets the last one: a likely accident.</summary>
    Suspect,
}

/// <summary>
/// A declared lag that someone has read: the step reads <c>Module</c>'s state, which a later step of the same tick
/// writes, so it sees the value of the last period (the previous day, month or year) for that part, or a value the
/// later step will change. <c>Note</c> says which fields and why the word.
/// </summary>
public sealed record Lag(string Module, Verdict Word, string Note);

/// <summary>
/// The declared access of a step or a handler, at the grain of a module (ScheduleAccess.cs, filled from the measured
/// access in <c>docs/design/architecture_graph/access.json</c> by <c>deps declare</c>). Modules are space-separated.
/// Triggers are the cascades the step can start (a death, a command, a war...), whose own writes are not counted here
/// because they reach nearly everything until they are deferred (architecture.md, C.3). The lags are <c>Unread</c>
/// (modules nobody has looked at yet) and <c>Lags</c> (each with its word).
/// </summary>
public sealed record Access(string Step, string Reads = "", string Writes = "", string Triggers = "",
    string[]? Streams = null, string Unread = "", params Lag[] Lags)
{
    public IEnumerable<string> ReadSet => Split(Reads);
    public IEnumerable<string> WriteSet => Split(Writes);
    public IEnumerable<string> TriggerSet => Split(Triggers);
    /// <summary>Every module declared a lag, read or not.</summary>
    public IEnumerable<string> LagSet => Split(Unread).Concat(Lags.Select(l => l.Module));
    static IEnumerable<string> Split(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
}

/// <summary>
/// The schedule, built once from <see cref="Simulation.Steps"/>, <see cref="Simulation.Handlers"/> and the declarations,
/// and checked before the first tick (architecture.md, C.2). <see cref="Day"/>, <see cref="Month"/> and
/// <see cref="Year"/> are the steps of an ordinary day, of a month's first day and of a year's first day, in the order
/// of the list.
/// </summary>
public sealed class Plan
{
    public readonly Step[] Day, Month, Year;
    public readonly Handler?[] ByKind;
    public readonly IReadOnlyDictionary<string, Access> Declared;

    Plan(Step[] steps, Handler[] handlers, Access[] declared)
    {
        Day = steps.Where(s => s.Phase == Phase.Day).ToArray();
        Month = steps.Where(s => s.Phase != Phase.Year).ToArray();
        Year = steps.ToArray();
        ByKind = new Handler?[handlers.Length == 0 ? 0 : handlers.Max(h => (int)h.Kind) + 1];
        foreach (var h in handlers) ByKind[(int)h.Kind] = h;
        var d = new Dictionary<string, Access>();
        foreach (var a in declared) d.TryAdd(a.Step, a);
        Declared = d;
    }

    /// <summary>Builds the plan, or throws naming every check that fails.</summary>
    public static Plan Build(Step[] steps, Handler[] handlers, Access[] declared)
    {
        var problems = Check(steps, handlers, declared);
        if (problems.Count > 0)
            throw new InvalidOperationException("The schedule fails its start-up checks (sim/Schedule.cs, sim/ScheduleAccess.cs):\n  "
                                                + string.Join("\n  ", problems));
        return new Plan(steps, handlers, declared);
    }

    /// <summary>The name of the step that runs the handlers; its access is its own and theirs.</summary>
    public const string EventsStep = "events";

    /// <summary>
    /// The start-up checks. Empty when the schedule passes:
    /// <list type="number">
    /// <item>Every step and handler is declared once and every declaration names one; <c>After</c> and <c>Before</c>
    /// name steps, and the list's order keeps them (the order is the list, so it cannot have a cycle; a constraint
    /// against it is one).</item>
    /// <item>Two steps that write one module are ordered by their declarations, not by the list alone: a chain of steps
    /// each reading a module the one before writes, or a stated <c>After</c> or <c>Before</c>, leads from one to the
    /// other.</item>
    /// <item>Every module a step reads and a later step of the same tick writes is declared as a lag of the reader, and
    /// every declared lag is one (a handler's lags are those against the steps after the events step).</item>
    /// </list>
    /// The checks take every step as present, whatever its <c>When</c>.
    /// </summary>
    public static List<string> Check(Step[] steps, Handler[] handlers, Access[] declared)
    {
        var problems = new List<string>();
        var index = new Dictionary<string, int>();
        for (int i = 0; i < steps.Length; i++)
            if (!index.TryAdd(steps[i].Name, i)) problems.Add($"two steps are named {steps[i].Name}");
        foreach (var g in handlers.GroupBy(h => h.Kind).Where(g => g.Count() > 1))
            problems.Add($"{g.Count()} handlers for {g.Key}");

        // 0. Declarations: one for each step and handler, none for anything else.
        var decl = new Dictionary<string, Access>();
        foreach (var a in declared)
            if (!decl.TryAdd(a.Step, a)) problems.Add($"{a.Step} is declared twice");
        var ids = steps.Select(s => s.Id).Concat(handlers.Select(h => h.Id)).ToHashSet();
        foreach (var id in ids.Where(id => !decl.ContainsKey(id)))
            problems.Add($"{id} has no declaration: run `deps lock` and `deps declare` (tools/Deps)");
        foreach (var id in decl.Keys.Where(id => !ids.Contains(id)))
            problems.Add($"{id} is declared but is no step or handler");

        // 1. The meant order: every constraint names a step and agrees with the list.
        for (int i = 0; i < steps.Length; i++)
        {
            foreach (var other in Names(steps[i].After))
                if (!index.TryGetValue(other, out int j)) problems.Add($"{steps[i].Name}: after {other}, which is no step");
                else if (j > i) problems.Add($"{steps[i].Name} is meant to run after {other} but is listed before it");
            foreach (var other in Names(steps[i].Before))
                if (!index.TryGetValue(other, out int j)) problems.Add($"{steps[i].Name}: before {other}, which is no step");
                else if (j < i) problems.Add($"{steps[i].Name} is meant to run before {other} but is listed after it");
        }
        if (problems.Count > 0) return problems;

        // The access of each step at the grain of a module; the events step's includes its handlers'.
        var stepIds = steps.Select(x => x.Id).ToList();
        var handlerIds = handlers.Select(h => h.Id).ToList();
        var (reads, writes) = Effective(stepIds, handlerIds, decl);

        // 2. Two steps that write one module are ordered by what they declare: a chain of steps, each reading a module
        // the one before it writes, or a stated After or Before. Then moving one past the other makes a lag (check 3)
        // or breaks a constraint (check 1). Otherwise only the list's order decides which write lands last.
        int n = steps.Length;
        var pinned = new bool[n, n];
        for (int x = n - 1; x >= 0; x--)
            for (int y = x + 1; y < n; y++)
            {
                if (pinned[x, y] || !(writes[x].Overlaps(reads[y]) || Names(steps[y].After).Contains(steps[x].Name)
                                      || Names(steps[x].Before).Contains(steps[y].Name))) continue;
                pinned[x, y] = true;
                for (int z = y + 1; z < n; z++) if (pinned[y, z]) pinned[x, z] = true;
            }
        for (int x = 0; x < n; x++)
            for (int y = x + 1; y < n; y++)
                if (!pinned[x, y] && writes[x].Overlaps(writes[y]))
                    problems.Add($"{steps[x].Name} and {steps[y].Name} both write {string.Join(", ", writes[x].Intersect(writes[y]).OrderBy(m => m))}, "
                                 + $"and nothing they read orders them: say which comes first (After or Before)");

        // 3. Lags: every one the order makes is declared, and every one declared is made.
        var required = RequiredLags(stepIds, handlerIds, decl);
        foreach (var id in stepIds.Concat(handlerIds))
        {
            var need = required[id];
            var said = decl[id].LagSet.ToList();
            foreach (var g in said.GroupBy(m => m).Where(g => g.Count() > 1)) problems.Add($"{id} declares its lag on {g.Key} twice");
            foreach (var (m, by) in need)
                if (!said.Contains(m)) problems.Add($"{id} reads {m}, which {string.Join(", ", by)} write(s) later in the tick: declare it a lag, and say whether it is meant");
            foreach (var m in said.Distinct())
                if (!need.ContainsKey(m)) problems.Add($"{id} declares a lag on {m}, but no later step writes {m}{(decl[id].ReadSet.Contains(m) ? "" : $" (nor does it read {m})")}");
        }
        return problems;
    }

    /// <summary>Each step's reads and writes at the grain of a module, in the list's order; the events step's include its handlers'.</summary>
    static (HashSet<string>[] Reads, HashSet<string>[] Writes) Effective(IReadOnlyList<string> stepIds, IReadOnlyList<string> handlerIds,
        IReadOnlyDictionary<string, Access> decl)
    {
        var reads = new HashSet<string>[stepIds.Count];
        var writes = new HashSet<string>[stepIds.Count];
        for (int i = 0; i < stepIds.Count; i++)
        {
            var a = decl[stepIds[i]];
            reads[i] = a.ReadSet.ToHashSet();
            writes[i] = a.WriteSet.ToHashSet();
            if (NameOf(stepIds[i]) != EventsStep) continue;
            foreach (var h in handlerIds)
            {
                reads[i].UnionWith(decl[h].ReadSet);
                writes[i].UnionWith(decl[h].WriteSet);
            }
        }
        return (reads, writes);
    }

    /// <summary>
    /// The lags the order makes (check 3): for each step and handler, by id, the modules it reads that a later step
    /// of the same tick writes, with those steps. Every step is in the year's first day, in the list's order, and the
    /// month's and the day's ticks are that list less some steps, so the year's has every pair. A handler's lags are
    /// against the steps after the events step. <c>deps declare</c> writes the declarations' lags from this.
    /// </summary>
    public static Dictionary<string, SortedDictionary<string, List<string>>> RequiredLags(IReadOnlyList<string> stepIds,
        IReadOnlyList<string> handlerIds, IReadOnlyDictionary<string, Access> decl)
    {
        var (_, writes) = Effective(stepIds, handlerIds, decl);
        var res = new Dictionary<string, SortedDictionary<string, List<string>>>();
        void Need(string id, int after)
        {
            var need = res[id] = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var m in decl[id].ReadSet)
                for (int j = after + 1; j < stepIds.Count; j++)
                    if (writes[j].Contains(m))
                    {
                        if (!need.TryGetValue(m, out var by)) need[m] = by = new();
                        by.Add(NameOf(stepIds[j]));
                    }
        }
        int ev = -1;
        for (int i = 0; i < stepIds.Count; i++)
        {
            Need(stepIds[i], i);
            if (NameOf(stepIds[i]) == EventsStep) ev = i;
        }
        foreach (var h in handlerIds) Need(h, ev < 0 ? stepIds.Count : ev);
        return res;
    }

    static string NameOf(string id) => id[(id.IndexOf(':') + 1)..];

    static IEnumerable<string> Names(string? list) => (list ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
}
