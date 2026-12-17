namespace Sim.State;

/// <summary>
/// Family stage 1 (sim/Systems/Family.cs, docs/design/family.md §2): the age structure of each province, kept as a ring
/// of ten five-year birth cohorts and everyone older, and what the yearly pass carries from one year to the next. Null,
/// and not saved, while family_enabled is off (or in a game begun without it). Per pop group: PopGroup.Married, Births
/// and Deaths.
/// </summary>
public sealed class FamilyState
{
    /// <summary>Slots per province in <see cref="Ages"/>: ten birth cohorts and the older.</summary>
    public const int Slots = 11, Older = 10;

    /// <summary>
    /// Per province × 11, thousands of people of both sexes: slot (period mod 10) holds those born in the five-year
    /// period ⌊year/5⌋ = period; slot 10 everyone older than the oldest cohort. Rescaled to the province's people at
    /// each yearly pass.
    /// </summary>
    public double[] Ages = Array.Empty<double>();
    /// <summary>The year of the last yearly pass: the ring's ages are as of 1 January of it (the newest cohort is period ⌊Year/5⌋).</summary>
    public int Year;
    /// <summary>Per province: the adult death rate (15–49) with a ten-year memory, crises included.</summary>
    public double[] AdultDeaths = Array.Empty<double>();
    /// <summary>Per province: the place factor, the endemic disease environment, set at the start (design §4).</summary>
    public double[] Place = Array.Empty<double>();
    /// <summary>Per province: the size-weighted level m of its groups this year (× the reference schedule).</summary>
    public double[] Level = Array.Empty<double>();
    /// <summary>Per province: infant mortality this year (births-weighted over its groups).</summary>
    public double[] Infant = Array.Empty<double>();
    /// <summary>Per province: births this year × this for last year's hunger (1 in a normal year).</summary>
    public double[] BirthHunger = Array.Empty<double>();
    /// <summary>Per province: last year's mean ln(food price) (the squeeze's dear-bread term).</summary>
    public double[] PriceLast = Array.Empty<double>();
    /// <summary>Per province, running through the year: Σ monthly hunger, Σ monthly ln(food price), births surviving their first year (thousands).</summary>
    public double[] HungerYear = Array.Empty<double>(), PriceYear = Array.Empty<double>(), Newborn = Array.Empty<double>();
    /// <summary>Per province, this year: thousands killed by crises (epidemics, famine) under 15 and at 15–49.</summary>
    public double[] CrisisYoung = Array.Empty<double>(), CrisisAdult = Array.Empty<double>();
    /// <summary>Per province: the share aged 15–44 at the start (manpower reads the share now against it).</summary>
    public double[] Share0 = Array.Empty<double>();
    /// <summary>Per culture: its marriage regime (index into common/marriage_regimes), resolved at the start from its home.</summary>
    public int[] RegimeOf = Array.Empty<int>();

    /// <summary>Stage 2 (FamilyMoves.cs), null and not saved while family_moves is off. [province]: the share of the men
    /// 15–44 missing (battle losses spread over the realm's provinces), fading as the cohorts age out.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public double[]? MenShort;
    /// <summary>Stage 2, null while off. [province × classes]: last year's moves out of each class (thousands; for the
    /// province section and the account of moves).</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public double[]? LeftClass;
}
