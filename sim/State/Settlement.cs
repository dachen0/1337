using System.Text.Json.Serialization;

namespace Sim.State;

/// <summary>
/// Land and settlement (sim/Systems/Settlement.cs, docs/design/settlement.md): every land province's area in five
/// stocks, thousands of hectares (kha), which always sum to the province's area; what it held in 1337; its villages; and
/// last year's flows, for the panel and the reports. Null, and not saved, while settlement is off.
/// </summary>
public sealed class SettlementState
{
    /// <summary>Per province, kha: ploughed land (with its fallow), grazing, reverting land, woods, and waste (heath, moor, marsh, rock).</summary>
    public double[] Arable = Array.Empty<double>(), Pasture = Array.Empty<double>(), Scrub = Array.Empty<double>(),
        Wood = Array.Empty<double>(), Waste = Array.Empty<double>();
    /// <summary>Per province, kha: the most land that can be ploughed (without works).</summary>
    public double[] Ploughable = Array.Empty<double>();
    /// <summary>Per province, 1337: arable, pasture and scrub (kha), the land workers' and all people (thousands).</summary>
    public double[] Arable0 = Array.Empty<double>(), Pasture0 = Array.Empty<double>(), Scrub0 = Array.Empty<double>(),
        Hands0 = Array.Empty<double>(), People0 = Array.Empty<double>();
    /// <summary>Per province: wages' hands per holding in 1337 (1 where the land was full; less where it was to spare).</summary>
    public double[] Full0 = Array.Empty<double>();
    /// <summary>Per province: villages that till the arable, and deserted sites (fractional counts).</summary>
    public double[] Villages = Array.Empty<double>(), Deserted = Array.Empty<double>();
    /// <summary>Per province: the ration households grow for, against the normal (the harvest seam; 1 = normal).</summary>
    public double[] FoodTarget = Array.Empty<double>();
    /// <summary>Per province: the food price against wool the holders reckon with (a running mean, 1 = as at the first
    /// yearly step), and that first step's ratio (0 until it is taken).</summary>
    public double[] Dear = Array.Empty<double>(), Dear0 = Array.Empty<double>();
    /// <summary>Per province, last year: kha of arable left to grass untenanted, put to grass by holders, ploughed back; labour-days (thousands) spent clearing.</summary>
    public double[] Neglected = Array.Empty<double>(), Converted = Array.Empty<double>(), Cleared = Array.Empty<double>(),
        Days = Array.Empty<double>();
    /// <summary>
    /// Production (Production.cs, design §1.6): the arable split by water, kha (rain-fed, irrigated, paddy, terraced),
    /// summing to Arable. Null, and not saved, while production_crops is off.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public double[]? RainFed, Irrigated, Paddy, Terraced;
}
