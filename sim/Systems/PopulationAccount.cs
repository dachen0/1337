namespace Sim;

/// <summary>Where a change in the number of people came from (the population account).</summary>
public enum PopFlow
{
    /// <summary>Births less ordinary deaths: the natural-increase rule (room on the land, terrain, class).</summary>
    Natural,
    /// <summary>Occupation and siege (their pop_growth modifiers).</summary>
    War,
    /// <summary>Fewer marriages and births among the unemployed (growth_unemployment).</summary>
    Unemployment,
    /// <summary>Births lost to hunger (famine_fertility).</summary>
    FamineBirths,
    /// <summary>Deaths from hunger (famine_mortality).</summary>
    FamineDeaths,
    /// <summary>Pop groups too small to keep (under one person in a thousand), removed.</summary>
    Other,
    /// <summary>Deaths from epidemics: <c>Disease0 + disease index</c>.</summary>
    Disease0,
}

/// <summary>
/// The population account: people added and removed by cause and province since the last <see cref="Reset"/>, in
/// thousands. Not part of the state (never saved, never hashed): set <see cref="Simulation.PopAccount"/> to collect,
/// leave it null to pay nothing. The CLI's <c>run --popaccount</c> and the long-run population collector read it.
/// </summary>
public sealed class PopulationAccount
{
    public readonly int Provinces, Diseases;
    /// <summary>[cause][province]: thousands of people added (positive) or removed (negative).</summary>
    public readonly double[][] Flow;

    public PopulationAccount(int provinces, int diseases)
    {
        Provinces = provinces;
        Diseases = diseases;
        Flow = new double[Causes][];
        for (int c = 0; c < Flow.Length; c++) Flow[c] = new double[provinces];
    }

    public int Causes => (int)PopFlow.Disease0 + Diseases;

    public void Add(PopFlow cause, int p, double thousands) => Flow[(int)cause][p] += thousands;
    public void AddDisease(int disease, int p, double thousands) => Flow[(int)PopFlow.Disease0 + disease][p] += thousands;

    public void Reset()
    {
        foreach (var f in Flow) Array.Clear(f);
    }

    /// <summary>Name of a cause, for reports (diseases by their data id).</summary>
    public static string CauseName(Simulation sim, int cause) =>
        cause >= (int)PopFlow.Disease0 ? sim.Data.Diseases[cause - (int)PopFlow.Disease0].Id : ((PopFlow)cause).ToString().ToLowerInvariant();
}

public sealed partial class Simulation
{
    /// <summary>Optional population account (statistics only, not state). Null: nothing is recorded.</summary>
    public PopulationAccount? PopAccount;

    /// <summary>Starts a population account sized to the map and the diseases, or returns the one already running.</summary>
    public PopulationAccount EnsurePopAccount() => PopAccount ??= new PopulationAccount(Map.Count, Data.Diseases.Count);
}
