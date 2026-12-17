using System.Text.Json.Serialization;
namespace Sim.State;

/// <summary>
/// Everything the epidemic system remembers between days. Sparse: only provinces with an active outbreak
/// appear in <see cref="Active"/>; per-province arrays hold what persists after an outbreak (immunity,
/// when it last struck and how hard). Lists are kept in a stable order and never stored in dictionaries,
/// so iteration is deterministic and the whole thing round-trips through the save file.
/// </summary>
public sealed class EpidemicState
{
    /// <summary>Per-disease memory, indexed like <c>GameData.Diseases</c>.</summary>
    public List<DiseaseState> Diseases = new();
    /// <summary>Outbreaks in progress, in the order they started.</summary>
    public List<Outbreak> Active = new();
    /// <summary>Armies carrying an infection, sorted by army id.</summary>
    public List<ArmyInfection> Armies = new();
    /// <summary>One entry per (country, disease) with at least one active outbreak, for messages and tolls.</summary>
    public List<CountryWave> Waves = new();
    /// <summary>Countries whose ports turn away ships from infected places, sorted by id.</summary>
    public List<int> Quarantine = new();
    /// <summary>
    /// The epidemics' own random stream (round two: <c>own_random_stream</c>), so that the year the pandemic
    /// arrives does not move when another system is switched on or off. Null while the shared stream is in use,
    /// and in a save written before round two: it is made on first use from the game's seed, without drawing from
    /// the shared stream (as the climate's and the persons' are). Left out of the save when null, so a game with
    /// round two off is byte for byte the state it was before.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DiseaseRandom? Own;
}

/// <summary>The epidemics' own randomness: a stream for the course of an outbreak, and a seed for the draws that
/// must not move at all (the year a pandemic arrives, which is derived from the seed and the year alone).</summary>
public sealed class DiseaseRandom
{
    /// <summary>The fixed seed, from the game's seed. Never drawn from: it seeds the derived streams.</summary>
    public ulong Seed;
    /// <summary>The running stream, for everything whose order already depends on the game's own history.</summary>
    public Rng Stream = new(1);
}

public sealed class DiseaseState
{
    public string Id = "";
    /// <summary>True once the disease has spread beyond the place it was introduced (or is endemic).</summary>
    public bool Established;
    /// <summary>Day of the first introduction on the map, or -1.</summary>
    public int FirstArrivalDay = -1;
    public int FirstArrivalProvince = -1;
    /// <summary>Thousands of people per province who survived the disease and are immune. Wanes, and births dilute it.</summary>
    public double[] Immune = Array.Empty<double>();
    /// <summary>
    /// The town part of <see cref="Immune"/> (the rest is the country's), when the split is on (DiseaseSplit.cs). Null,
    /// and left out of the save, while it is off.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public double[]? TownImmune;
    /// <summary>The carrier's stock in each province's town and country, as a share of a full stock (1 = what the town's housing
    /// or the country's stored grain feeds). Null, and left out of the save, for a disease with no carrier.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public double[]? CarrierTown, CarrierCountry;
    /// <summary>Day the last outbreak in each province started (int.MinValue/2 if never).</summary>
    public int[] LastStart = Array.Empty<int>();
    /// <summary>Share of the population the last outbreak in each province has killed so far.</summary>
    public double[] LastToll = Array.Empty<double>();
    /// <summary>Susceptible share when the last outbreak started (scales the character mortality factor).</summary>
    public double[] LastSeverity = Array.Empty<double>();
    /// <summary>Countries the disease has ever reached (sorted), for "first time" messages.</summary>
    public List<int> Reached = new();
}

/// <summary>How an outbreak was seeded.</summary>
public enum OutbreakRoute { Outside = 0, Reservoir = 1, Land = 2, Sea = 3, Army = 4 }

/// <summary>
/// One disease running through one province. Shares are of the province's current population; the immune share
/// comes from <see cref="DiseaseState.Immune"/>, and the rest is susceptible.
/// </summary>
public sealed class Outbreak
{
    public int Province;
    public int Disease;
    /// <summary>Owner when it started; its country wave collects the deaths.</summary>
    public int Country = -1;
    public int StartDay;
    public OutbreakRoute Route;
    /// <summary>Province it came from (-1 for introductions).</summary>
    public int Source = -1;
    /// <summary>Share of the population infectious now.</summary>
    public double Infected;
    public double PeakInfected;
    public int PeakDay;
    /// <summary>Population (thousands) and susceptible share when it started.</summary>
    public double Pop0;
    public double S0;
    /// <summary>Thousands dead so far, in total and by pop class index.</summary>
    public double Deaths;
    public double[] DeathsByClass = Array.Empty<double>();
    /// <summary>Thousands who were infected so far (dead or recovered).</summary>
    public double Cases;
    /// <summary>
    /// Family (Family.cs): years from the province's previous outbreak of the disease to this one's start, −1 if there
    /// was none; the people born since have no immunity. Set only with family on (0, the default, is not written: every
    /// age then counts as having lived through it).
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public double PriorYears;
    /// <summary>
    /// Town and country, when the province's people are taken in two parts (disease_town_country_enabled,
    /// DiseaseSplit.cs). Then <see cref="Infected"/> is still the whole province's share and is worked out from the two
    /// parts. Null for an outbreak that began without the split, and left out of the save then.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public OutbreakSplit? Split;
}

/// <summary>An outbreak's two parts. People in thousands, so a part that grows or shrinks does not move the sick.</summary>
public sealed class OutbreakSplit
{
    /// <summary>Thousands of infectious people in the town part and in the country part.</summary>
    public double TownSick, CountrySick;
    /// <summary>Thousands of people in each part, and the susceptible share of each, when the outbreak started.</summary>
    public double TownPop0, CountryPop0, TownS0, CountryS0;
    /// <summary>Thousands dead and thousands ever infected, by part.</summary>
    public double TownDeaths, CountryDeaths, TownCases, CountryCases;
    /// <summary>Highest share of each part infectious at once.</summary>
    public double TownPeak, CountryPeak;
    /// <summary>Infected carriers in each part, as a share of a full stock (DiseaseCarrier.cs); 0 for a disease with none.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public double TownQ, CountryQ;
    /// <summary>With households (carrier_structured): the share of each part's households the epizootic has reached; TownQ and
    /// CountryQ are then the share active now.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public double TownF, CountryF;
    /// <summary>The outbreak is carried: its people are infected by the carrier, not by each other.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Carried;
}

public sealed class ArmyInfection
{
    public int ArmyId;
    public int Disease;
    public int Until;
    public double MenLost;
}

public sealed class CountryWave
{
    public int Country;
    public int Disease;
    public int StartDay;
    /// <summary>Outbreaks of this wave still running in the country's provinces.</summary>
    public int ActiveOutbreaks;
    public int Provinces;
    public double Deaths;
    public double Pop0;
    /// <summary>True once the arrival was announced (small outbreaks that fizzle stay quiet).</summary>
    public bool Announced;
}
