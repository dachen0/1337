using System.Text.Json;
using Sim;

/// <summary>
/// <c>run --profile --profile-groups</c>: the AI's and the realm's timed sections split by the kind of polity whose
/// decision is being timed (<see cref="Simulation.ProfileCountry"/>): a realm from the gazetteers, a placeholder realm,
/// or a tribal polity (a people outside every realm, on the globe). For docs/reviews/performance_globe.md.
/// </summary>
static class PerfGroups
{
    /// <summary>The group of each country: "realm", "placeholder" or "tribal" (only "realm" on worlds without the files).</summary>
    public static string[] Of(Simulation sim, string? worldPath)
    {
        var res = new string[sim.State.Countries.Count];
        Array.Fill(res, "realm");
        if (worldPath == null) return res;
        string pol = Path.Combine(worldPath, "history", "polities.json"), ph = Path.Combine(worldPath, "history", "placeholders.json");
        if (!File.Exists(pol)) return res;
        var opt = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var gazetteer = new HashSet<string>(StringComparer.Ordinal);
        using (var d = JsonDocument.Parse(File.ReadAllText(pol), opt))
            foreach (var e in d.RootElement.EnumerateArray()) gazetteer.Add(e.GetProperty("tag").GetString()!);
        var placeholder = new HashSet<string>(StringComparer.Ordinal);
        if (File.Exists(ph))
            using (var d = JsonDocument.Parse(File.ReadAllText(ph), opt))
                foreach (var e in d.RootElement.EnumerateArray())
                    if (e.TryGetProperty("realms", out var rs)) foreach (var r in rs.EnumerateArray()) placeholder.Add(r.GetString()!);
        for (int c = 0; c < res.Length; c++)
        {
            string tag = sim.State.Countries[c].Tag;
            res[c] = gazetteer.Contains(tag) ? "realm" : placeholder.Contains(tag) ? "placeholder" : "tribal";
        }
        return res;
    }

    /// <summary>The section's name with the group of the country being timed, for the AI's and the realm's sections.</summary>
    public static string Name(Simulation sim, string[] groups, string name) =>
        sim.ProfileCountry >= 0 && sim.ProfileCountry < groups.Length && (name.StartsWith("ai.", StringComparison.Ordinal) || name.StartsWith("realm_", StringComparison.Ordinal))
            ? name + "@" + groups[sim.ProfileCountry] : name;
}
