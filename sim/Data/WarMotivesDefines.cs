namespace Sim.Data;

/// <summary>
/// Why wars begin, stage 1 (sim/Systems/WarOccasions.cs, WarStakes.cs; docs/design/war_motives.md §5 stage 1). Values
/// and sources: data/common/defines/08_war_motives.json, docs/research/war_motives.md.
/// </summary>
public sealed partial class Defines
{
    /// <summary>
    /// The shadow: each court's occasions for war (<c>OccasionsOf</c>) and every party's stake with the crown's answer
    /// (<c>WeighWar</c>), beside every candidate the present AI considers and at a council every
    /// <see cref="WarCouncilMonths"/>. It reads the state only and is not saved: on or off, the state is the same.
    /// </summary>
    public bool WarStakesShadow;
    /// <summary>Months between a court's councils (design §2.1: once a season).</summary>
    public int WarCouncilMonths = 3;
    /// <summary>Months an opening stands after the change that made it: a ruler's death, a war begun elsewhere, a wrong
    /// done, a truce run out, a cession (R§1.2: Kokkonen and Sundell measure the year of a death).</summary>
    public int WarOccasionMonths = 12;
}
