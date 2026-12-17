using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Where a change in the number of people came from (the population account).</summary>
public enum PopFlow
{
    /// <summary>
    /// The pops' natural increase: births less ordinary deaths. The rule has no separate birth or death rate (one net
    /// rate a year: base, class, terrain and other pop_growth modifiers, times the room left under the capacity), so
    /// this is net; whatever later moves births and deaths (wages' living standards, family) lands here too.
    /// </summary>
    Natural,
    /// <summary>Occupation and siege: the share of the net rate that their pop_growth modifiers take.</summary>
    War,
    /// <summary>Fewer marriages and births among the unemployed (growth_unemployment).</summary>
    Unemployment,
    /// <summary>Births lost to hunger (famine_fertility).</summary>
    FamineBirths,
    /// <summary>Deaths from hunger (famine_mortality).</summary>
    FamineDeaths,
    /// <summary>People moving into the province (a hook for migration; nothing moves people between provinces yet).</summary>
    MigrationIn,
    /// <summary>People moving out of the province (negative).</summary>
    MigrationOut,
    /// <summary>Pop groups too small to keep (under one person in a thousand), removed.</summary>
    Dropped,
    /// <summary>Family on (Family.cs): births, before hunger's toll (which is FamineBirths). Natural then holds only the pop_growth modifiers other than war's.</summary>
    Births,
    /// <summary>Family on: ordinary deaths by age, infants included (negative).</summary>
    Deaths,
    /// <summary>Deaths from epidemics: <c>Disease0 + disease index</c>.</summary>
    Disease0,
}

/// <summary>
/// The population account: people added and removed by cause and province since the last <see cref="Reset"/>, in
/// thousands. Not part of the state (never saved, never hashed): set <see cref="Simulation.PopAccount"/> to collect,
/// leave it null to pay nothing. The CLI's <c>run --popaccount</c> reads it. Every flow that changes a province's
/// people must land here: <c>pop_end − pop_start − Σ flows</c> is the unexplained residual, which the report prints
/// and a test keeps at zero. Moves between groups inside a province (culture, religion, class) are counted apart in
/// <see cref="Moves"/>: they change no province's total.
/// </summary>
public sealed class PopulationAccount
{
    public readonly int Provinces, Diseases;
    /// <summary>[cause][province]: thousands of people added (positive) or removed (negative).</summary>
    public readonly double[][] Flow;
    /// <summary>[kind][province]: thousands who changed culture (0), religion (1) or class (2) inside the province.</summary>
    public readonly double[][] Moves;
    public static readonly string[] MoveNames = { "assimilated", "converted", "changed_class" };

    public PopulationAccount(int provinces, int diseases)
    {
        Provinces = provinces;
        Diseases = diseases;
        Flow = new double[Causes][];
        for (int c = 0; c < Flow.Length; c++) Flow[c] = new double[provinces];
        Moves = new double[MoveNames.Length][];
        for (int k = 0; k < Moves.Length; k++) Moves[k] = new double[provinces];
    }

    public int Causes => (int)PopFlow.Disease0 + Diseases;

    public void Add(PopFlow cause, int p, double thousands) => Flow[(int)cause][p] += thousands;
    public void AddDisease(int disease, int p, double thousands) => Flow[(int)PopFlow.Disease0 + disease][p] += thousands;

    /// <summary>For a system that moves people between provinces: counts them out of one and into the other.</summary>
    public void Migrated(int from, int to, double thousands)
    {
        Flow[(int)PopFlow.MigrationOut][from] -= thousands;
        Flow[(int)PopFlow.MigrationIn][to] += thousands;
    }

    public void Reset()
    {
        foreach (var f in Flow) Array.Clear(f);
        foreach (var m in Moves) Array.Clear(m);
    }

    /// <summary>Name of a cause, for reports (diseases by their data id).</summary>
    public static string CauseName(Simulation sim, int cause) =>
        cause >= (int)PopFlow.Disease0 ? sim.Data.Diseases[cause - (int)PopFlow.Disease0].Id : CauseNames[cause];

    static readonly string[] CauseNames = { "natural", "war", "unemployment", "famine_births", "famine_deaths", "migration_in", "migration_out", "dropped", "births", "deaths" };
}

public sealed partial class Simulation
{
    /// <summary>Optional population account (statistics only, not state). Null: nothing is recorded.</summary>
    public PopulationAccount? PopAccount;

    /// <summary>Starts a population account sized to the map and the diseases, or returns the one already running.</summary>
    public PopulationAccount EnsurePopAccount() => PopAccount ??= new PopulationAccount(Map.Count, Data.Diseases.Count);

    /// <summary>
    /// Splits one month's growth of a pop group (<paramref name="rate"/>, yearly, as <c>PopGrowthRate</c> gave it) into
    /// the account's causes. Hunger, unemployment and war are the terms the rule adds for them; natural increase is
    /// what remains, so the parts always sum to the change. Counting only: reads the state, changes nothing.
    /// </summary>
    void AccountGrowth(PopulationAccount a, int p, PopGroup g, double rate, double growthMod, double capacity, double total,
        double unemployed, double hunger)
    {
        double famineDeaths = FamineDeathRate(g, hunger);
        double famineBirths = hunger > 0 ? D.FamineFertility * hunger : 0;
        double unemp = unemployed > 0 ? D.GrowthUnemployment * unemployed : 0;
        // The rule multiplies a positive rate (modifiers included) by the room left, so the war modifiers' share is too.
        double war = WarGrowthMod(p);
        if (war != 0 && D.BasePopGrowth + ClassOf(g).Growth + growthMod > 0) war *= capacity > 0 ? 1 - total / capacity : -1;
        double natural = rate - (famineBirths - famineDeaths) - unemp - war;
        double m = g.Size / 12.0;
        a.Add(PopFlow.Natural, p, natural * m);
        a.Add(PopFlow.War, p, war * m);
        a.Add(PopFlow.Unemployment, p, unemp * m);
        a.Add(PopFlow.FamineBirths, p, famineBirths * m);
        a.Add(PopFlow.FamineDeaths, p, -famineDeaths * m);
    }

    /// <summary>The part of a province's pop_growth modifier that comes from occupation and siege (for the account).</summary>
    double WarGrowthMod(int p)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) return 0;
        double w = 0;
        if (ps.Controller != ps.Owner && Static("occupied") is { } occ) w += occ.GetValueOrDefault(ModKeys.PopGrowth);
        if (ps.SiegeBy >= 0 && Static("under_siege") is { } sg) w += sg.GetValueOrDefault(ModKeys.PopGrowth);
        return w;
    }

    /// <summary>Drops pop groups under one person in a thousand, counting them in the account.</summary>
    void RemoveTinyPops(ProvinceState ps, int p)
    {
        if (PopAccount is { } account)
            foreach (var g in ps.Pops)
                if (g.Size < 0.001) account.Add(PopFlow.Dropped, p, -g.Size);
        ps.Pops.RemoveAll(g => g.Size < 0.001);
    }

    /// <summary>Counts people changing culture (kind 0), religion (1) or class (2) inside a province.</summary>
    void AccountMove(int kind, int p, double thousands)
    {
        if (PopAccount is { } account) account.Moves[kind][p] += thousands;
    }
}
