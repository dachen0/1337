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
    public Dictionary<string, double> Modifiers = new();
}

public sealed class GoodsDef : Def
{
    /// <summary>Gold per unit produced (fixed prices until markets exist).</summary>
    public double Price = 1.0;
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
    public Dictionary<string, double> Modifiers = new();
}

/// <summary>A social class of pop groups. Per-thousand rates are multiplied by the matching define.</summary>
public sealed class PopClassDef : Def
{
    public double Tax = 1;
    public double Production = 1;
    public double Manpower = 0;
    /// <summary>Extra yearly growth rate on top of the base rate.</summary>
    public double Growth = 0;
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

    public static readonly HashSet<string> All = new()
    {
        TaxEfficiency, ProductionEfficiency, Manpower, PopGrowth, PopCapacity, Satisfaction,
        Assimilation, Conversion, FortLevel, Defence, ArmyMorale, ArmyMaintenance, CombatAbility,
        SiegeAbility, BuildCost,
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
