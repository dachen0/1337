using Sim.State;

namespace Sim;

public sealed partial class Simulation
{
    /// <summary>For CheckInvariants (persons.md §12): records sorted and resolving to characters; knowledge within
    /// [0, D_max] and below its peak; careers within their caps and closed for the dead; tongues and places within theirs.</summary>
    void CheckPersonsInvariants(Action<string> bad)
    {
        var ps = State.Persons;
        if (ps == null) return;
        if (!PersonsOn) { bad("persons: state present but persons are off"); return; }
        int prev = int.MinValue;
        foreach (var r in ps.Records)
        {
            string who = $"persons: record {r.Id}";
            if (r.Id <= prev) bad($"{who}: records out of order or repeated (after {prev})");
            prev = r.Id;
            var c = Ch(r.Id);
            if (c == null) { bad($"{who}: no such character"); continue; }
            if (r.Level.Length != KnowledgeField.Count || r.Peak.Length != KnowledgeField.Count || r.Years.Length != KnowledgeField.Count)
            { bad($"{who}: knowledge arrays of the wrong length"); continue; }
            for (int f = 0; f < KnowledgeField.Count; f++)
            {
                // D_max is 1 until know-how gives practice depth.
                if (r.Level[f] < 0 || r.Level[f] > 10000) bad($"{who}: {KnowledgeField.Ids[f]} {r.Level[f] / 10000.0} outside [0, 1]");
                if (r.Peak[f] < r.Level[f]) bad($"{who}: {KnowledgeField.Ids[f]} above its peak");
                if (r.Years[f] < 0) bad($"{who}: {KnowledgeField.Ids[f]} negative years of use");
            }
            int cap = c.Alive ? PR.Career.MaxSpells : Math.Max(PR.Career.MaxSpells, PR.Career.DeadKeep);
            if (r.Career.Count > cap) bad($"{who}: {r.Career.Count} spells, cap {cap}");
            foreach (var s in r.Career)
            {
                if (s.Kind == SpellKind.None) bad($"{who}: a spell of no kind");
                if (s.Start > State.Day) bad($"{who}: {s.Kind} begins in the future");
                if (!s.IsOpen && s.End < s.Start) bad($"{who}: {s.Kind} ends before it begins");
                // A death closes the career at once; one who left the record is closed by the next monthly pass.
                if (s.IsOpen && !c.Alive && c.Death < State.Day - 31) bad($"{who}: {s.Kind} still open though {c.Name} is gone");
            }
            int mother = 0;
            foreach (var l in r.Languages)
            {
                if (l.Mother) mother++;
                if (l.Level < 0 || l.Level > 10000 || l.Peak < l.Level) bad($"{who}: tongue {l.Language} level {l.Level} peak {l.Peak}");
            }
            if (mother != 1) bad($"{who}: {mother} mother tongues");
            if (r.Languages.Count > PR.Languages.Max) bad($"{who}: {r.Languages.Count} tongues, cap {PR.Languages.Max}");
            if (r.Places.Count > PR.Places.Max) bad($"{who}: {r.Places.Count} places, cap {PR.Places.Max}");
            foreach (var p in r.Places)
                if (p.Level < 0 || p.Level > 10000 || p.Peak < p.Level) bad($"{who}: place {p.Region} level {p.Level} peak {p.Peak}");
        }
    }
}
