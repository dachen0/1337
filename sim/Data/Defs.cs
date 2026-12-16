using System.Text.Json.Serialization;

namespace Sim.Data;

/// <summary>Base for everything defined in content files under common/. The JSON key is the id.</summary>
public abstract class Def
{
    [JsonIgnore] public string Id = "";
    [JsonIgnore] public int Index;
    [JsonIgnore] public uint Rgb;
    public string Name = "";
    public string Color = "#808080";
}

public sealed class TerrainDef : Def
{
    /// <summary>Multiplier on the days it takes to march into a province of this terrain.</summary>
    public double MovementCost = 1.0;
    /// <summary>Thousands of people a province of average size can hold.</summary>
    public double PopCapacity = 10;
    /// <summary>Work the land offers in a province of average size (scaled by the same area factor as capacity).</summary>
    public List<JobDef> LandJobs = new();
    public Dictionary<string, double> Modifiers = new();
    /// <summary>Multiplier on how much harvests vary from year to year here (marginal land and uplands suffer more).</summary>
    public double HarvestVariability = 1.0;
}

public sealed class GoodsDef : Def
{
    /// <summary>Gold per unit produced (fixed prices until markets exist).</summary>
    public double Price = 1.0;
    /// <summary>
    /// Food a worker in this good's job produces in a normal year, in rations (one ration feeds one person for a year at
    /// subsistence). 0 for goods that are not food. Food jobs are valued at the local food price (Harvest.cs).
    /// </summary>
    public double Food = 0;
    /// <summary>How much this good's output follows the weather, 0..1 (grain 1, fish little).</summary>
    public double Weather = 1.0;
}

public sealed class BuildingDef : Def
{
    public string Description = "";
    public double Cost = 50;
    public int Months = 6;
    /// <summary>Gold per month while the building stands.</summary>
    public double Upkeep = 0;
    public bool CoastalOnly = false;
    /// <summary>Allowed terrain ids; empty means any land terrain.</summary>
    public List<string> Terrain = new();
    /// <summary>Jobs the building offers once it stands.</summary>
    public List<JobDef> Jobs = new();
    public Dictionary<string, double> Modifiers = new();
    /// <summary>Extra food the province can keep in store across years, as a share of a year's need.</summary>
    public double FoodStorage = 0;
    /// <summary>Change in the yearly spoilage of stored food (-0.5 halves it).</summary>
    public double FoodSpoilage = 0;
}

/// <summary>
/// Work offered by the land or a building: <see cref="Count"/> thousand jobs for one pop class, each thousand
/// workers producing <see cref="Output"/> gold a month (times the price of the province's trade good if
/// <see cref="Goods"/> is set).
/// </summary>
public sealed class JobDef
{
    /// <summary>Label in tooltips. Defaults to the trade good (for goods jobs), the terrain or the building.</summary>
    public string? Name;
    public string Class = "";
    public double Count;
    public double Output;
    public bool Goods;
    /// <summary>
    /// Rations of food each worker produces in a normal year (non-goods jobs; goods jobs take the good's food). Food
    /// jobs follow the harvest and are valued at the local food price.
    /// </summary>
    public double Food;
    /// <summary>How much the job's food follows the weather, 0..1 (non-goods jobs; goods jobs take the good's).</summary>
    public double Weather = 1.0;
    [JsonIgnore] public int ClassIndex = -1;
}

/// <summary>
/// Work that every inhabited province needs in proportion to its people (parish clergy, village crafts):
/// <see cref="PerPop"/> jobs per inhabitant.
/// </summary>
public sealed class PopulationJobDef
{
    public string Name = "";
    public string Class = "";
    public double PerPop;
    public double Output;
    [JsonIgnore] public int ClassIndex = -1;
}

/// <summary>A social class of pop groups.</summary>
public sealed class PopClassDef : Def
{
    /// <summary>Men per thousand pops, times the manpower_per_pop define.</summary>
    public double Manpower = 0;
    /// <summary>Extra yearly growth rate on top of the base rate.</summary>
    public double Growth = 0;
    /// <summary>Class whose jobs this class takes when its own are full (e.g. burghers work the fields), or null.</summary>
    public string? Fallback;
    /// <summary>How hard hunger and dear food hit the class (famine deaths, satisfaction), 1 for the poor.</summary>
    public double FamineVulnerability = 1.0;
    [JsonIgnore] public int FallbackIndex = -1;
}

public sealed class CultureDef : Def { }

public sealed class ReligionDef : Def { }

/// <summary>Every modifier key the simulation understands. Content using any other key is rejected.</summary>
public static class ModKeys
{
    public const string TaxEfficiency = "tax_efficiency";
    public const string ProductionEfficiency = "production_efficiency";
    public const string Manpower = "manpower";
    public const string PopGrowth = "pop_growth";
    public const string PopCapacity = "pop_capacity";
    public const string Satisfaction = "satisfaction";
    public const string Assimilation = "assimilation";
    public const string Conversion = "conversion";
    public const string FortLevel = "fort_level";
    public const string Defence = "defence";
    public const string ArmyMorale = "army_morale";
    public const string ArmyMaintenance = "army_maintenance";
    public const string CombatAbility = "combat_ability";
    public const string SiegeAbility = "siege_ability";
    public const string BuildCost = "build_cost";
    /// <summary>Change in the harvest's yield (devastation, sieges, improvements).</summary>
    public const string Harvest = "harvest";

    public static readonly HashSet<string> All = new()
    {
        TaxEfficiency, ProductionEfficiency, Manpower, PopGrowth, PopCapacity, Satisfaction,
        Assimilation, Conversion, FortLevel, Defence, ArmyMorale, ArmyMaintenance, CombatAbility,
        SiegeAbility, BuildCost, Harvest,
    };

    /// <summary>Keys shown as absolute numbers rather than percentages.</summary>
    public static bool IsFlat(string key) => key == FortLevel;
}

/// <summary>Ordered collection of defs keyed by id. Re-defining an id replaces it in place.</summary>
public sealed class Registry<T> where T : Def
{
    public readonly string Kind;
    readonly List<T> items = new();
    readonly Dictionary<string, int> index = new();

    public Registry(string kind) { Kind = kind; }

    public int Count => items.Count;
    public T this[int i] => items[i];
    public IReadOnlyList<T> All => items;

    public void Set(string id, T def)
    {
        def.Id = id;
        def.Rgb = Json.ParseColor(def.Color);
        if (index.TryGetValue(id, out int i))
        {
            def.Index = i;
            items[i] = def;
        }
        else
        {
            def.Index = items.Count;
            index[id] = items.Count;
            items.Add(def);
        }
    }

    public bool TryGet(string id, out T def)
    {
        if (index.TryGetValue(id, out int i)) { def = items[i]; return true; }
        def = null!;
        return false;
    }

    public int IndexOf(string id) => index.TryGetValue(id, out int i) ? i : -1;
}
