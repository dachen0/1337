namespace Sim.State;

/// <summary>
/// Production (sim/Systems/Production.cs, docs/design/production.md), stage P1: the seed reserve, the share of the
/// arable sown for this year's crop, and the running ration health reads. The farming system of each class is data
/// (derived from geography and the world's farming map, never saved); the arable's split by water is settlement's
/// (SettlementState.RainFed …). Null, and not saved, while production_crops is off.
/// </summary>
public sealed class ProductionState
{
    /// <summary>Per province: thousands of rations of seed reserved from the harvest for the next sowing.</summary>
    public double[] Seed = Array.Empty<double>();
    /// <summary>Per province: the area sown for this year's crop, a share of the arable (seed short or hands few: less).</summary>
    public double[] Sown = Array.Empty<double>();
    /// <summary>Per province: the ration eaten a head, a running mean over about a year (health reads it).</summary>
    public double[] Ration = Array.Empty<double>();
}
