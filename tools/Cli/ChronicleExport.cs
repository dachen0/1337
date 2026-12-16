using Sim;

/// <summary>
/// <c>run --chronicle annals.md [--country TAG]</c>: writes the annals of the world (or of one realm) of a headless
/// run as Markdown, a way to read what a simulation did.
/// </summary>
static class ChronicleExport
{
    public static void Write(Simulation sim, string path, string? country)
    {
        int c = -1;
        if (!string.IsNullOrEmpty(country) && !country.Equals("world", StringComparison.OrdinalIgnoreCase))
        {
            var found = sim.State.Countries.FirstOrDefault(x => x.Tag.Equals(country, StringComparison.OrdinalIgnoreCase)
                                                               || x.Name.Equals(country, StringComparison.OrdinalIgnoreCase));
            if (found == null)
            {
                Console.Error.WriteLine($"No country with tag or name '{country}'; writing the world's annals.");
            }
            else c = found.Id;
        }
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (dir != null) Directory.CreateDirectory(dir);
        File.WriteAllText(path, Annals.Markdown(sim, c));
        var ch = sim.Chronicle;
        Console.WriteLine($"Annals of {(c >= 0 ? sim.CountryName(c) : "the world")} written to {path} " +
                          $"({ch.Entries.Count} entries kept, {ch.Thinned} thinned, {ch.Wars.Count} wars, {sim.Ledger.Years.Count} ledger years).");
    }
}
