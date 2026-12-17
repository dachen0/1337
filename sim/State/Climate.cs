namespace Sim.State;

/// <summary>
/// The world's climate over time (sim/Systems/Climate.cs; docs/design/climate_change.md): slow processes at several
/// time scales, volcanic dust veils and the patterns that set regions wet against dry, each drawn from the climate's
/// own random stream. Node arrays are over the climate grid (regular in km east-west and in degrees of latitude),
/// which the map and the defines fix; provinces read them by interpolation. Nothing here is a date: <see cref="Years"/>
/// counts steps since the game began. Null, and not saved, while climate_enabled is off.
/// </summary>
public sealed class ClimateState
{
    /// <summary>The climate's own random stream (seeded once from the game's), so the weather does not depend on what other systems draw.</summary>
    public Rng Rng = new(1);
    /// <summary>Yearly steps taken (one at each harvest_month).</summary>
    public int Years;
    /// <summary>Century-scale wander of the whole world, °C (at 50°).</summary>
    public double Slow;
    /// <summary>The world's monsoon index this year, in SDs (positive: strong rains), before eruptions.</summary>
    public double Monsoon;

    /// <summary>Per node: the decadal anomaly (unit SD; × climate_decade_sd for °C).</summary>
    public double[] Decade = Array.Empty<double>();
    /// <summary>Per node: the persistent moisture pattern (unit SD).</summary>
    public double[] WetSlow = Array.Empty<double>();
    /// <summary>Per node, this year: the regional summer anomaly (°C at 50°, without the world's wander and eruptions).</summary>
    public double[] Summer = Array.Empty<double>();
    /// <summary>Per node, this year: the regional winter anomaly (°C at 50°, without the wander and eruptions).</summary>
    public double[] Winter = Array.Empty<double>();
    /// <summary>Per node, this year: moisture of the growing season (SDs of its rain), without the monsoon.</summary>
    public double[] Wet = Array.Empty<double>();
    /// <summary>Per node, this year: the mean change of yield the climate gives the provinces nearest it.</summary>
    public double[] Effect = Array.Empty<double>();
    /// <summary>Per node: food years running in which the harvest of the region (provinces nearest the node) failed (climate_failed_yield or less).</summary>
    public int[] BadRun = Array.Empty<int>();
    /// <summary>Per flood (irrigated valleys with the same source, in source order): years running in which it failed.</summary>
    public int[] FloodRun = Array.Empty<int>();

    /// <summary>Eruptions whose dust veil still cools the world, oldest first.</summary>
    public List<Eruption> Eruptions = new();
    /// <summary>Eruptions so far, and the largest (Tg), for the record.</summary>
    public int EruptionCount;
    public double LargestEruption;
}

/// <summary>A volcanic eruption: its dust veil cools the summers after it and weakens the monsoon.</summary>
public sealed class Eruption
{
    /// <summary>The climate step (<see cref="ClimateState.Years"/>) whose summer it first cooled.</summary>
    public int Year;
    /// <summary>Sulphur put into the stratosphere, Tg.</summary>
    public double Size;
    /// <summary>0: near the equator (both hemispheres); 1 north; -1 south (that hemisphere mostly).</summary>
    public int Hemisphere;
}
