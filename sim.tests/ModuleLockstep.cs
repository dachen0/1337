using System.Text.Json;
using Sim.Data;

namespace Sim.Tests;

/// <summary>
/// The save-and-load lockstep test of a module (docs/design/architecture.md, part F, step 5): one game runs on; at each
/// save point a copy is saved and loaded, and from then on the two tick together. At the load and after every tick, the
/// module's view (its saved state and what its read interface answers) must be the same in both, and so must the whole
/// state hash at the end. A difference names the first day and the first line of the view that differ, so a derived value
/// the load does not rebuild (a cache keyed on something the save drops) shows on the day it is first read.
/// </summary>
public static class ModuleLockstep
{
    /// <summary>The module's state as saved, as text: the part of GameState it owns.</summary>
    public static string Saved(object? state) => state == null ? "(none)" : JsonSerializer.Serialize(state, state.GetType(), Json.Save);

    /// <summary>
    /// Runs <paramref name="data"/> with <paramref name="seed"/> for <paramref name="days"/> days. A copy is saved and
    /// loaded on each day where <paramref name="savePoint"/> holds (the date after the tick), then follows the game for
    /// <paramref name="follow"/> days. Returns the differences (empty: none) and the number of copies made.
    /// </summary>
    public static (List<string> Problems, int Copies) Run(GameData data, ulong seed, int days, Func<Date, bool> savePoint,
        int follow, Func<Simulation, string> view)
    {
        var a = Simulation.NewGame(data, seed);
        var copies = new List<(int Until, Date Saved, Simulation Sim)>();
        var problems = new List<string>();
        int made = 0;
        for (int d = 0; d < days + follow && problems.Count == 0; d++)
        {
            a.Tick();
            string? va = null;
            foreach (var c in copies)
            {
                c.Sim.Tick();
                va ??= view(a);
                string vc = view(c.Sim);
                if (va != vc) problems.Add($"saved {c.Saved}: the module differs on {a.Date}: {FirstDifference(va, vc)}");
            }
            foreach (var c in copies.Where(x => x.Until == a.State.Day).ToList())
            {
                if (SaveGame.StateHash(a.State) != SaveGame.StateHash(c.Sim.State))
                    problems.Add($"saved {c.Saved}: the state hash differs on {a.Date}");
                copies.Remove(c);
            }
            if (d >= days || !savePoint(a.Date)) continue;
            var b = SaveGame.Load(data, SaveGame.Serialize(a), out _);
            made++;
            string v0 = view(a), v1 = view(b);
            if (v0 != v1) problems.Add($"saved {a.Date}: the module differs at the load: {FirstDifference(v0, v1)}");
            copies.Add((a.State.Day + follow, a.Date, b));
        }
        return (problems, made);
    }

    static string FirstDifference(string a, string b)
    {
        var la = a.Split('\n');
        var lb = b.Split('\n');
        for (int i = 0; i < Math.Max(la.Length, lb.Length); i++)
        {
            string x = i < la.Length ? la[i] : "(nothing)", y = i < lb.Length ? lb[i] : "(nothing)";
            if (x != y) return $"line {i + 1}: ran on \"{Cut(x)}\", loaded \"{Cut(y)}\"";
        }
        return "(same lines)";
        static string Cut(string s) => s.Length > 200 ? s[..200] + "..." : s;
    }
}
