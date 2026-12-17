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

    /// <summary>
    /// The record of the AI's wars (stage 2, WarReckoning.cs), measured by <c>p1337 war-stakes --csv</c> and pooled by
    /// <c>--pool</c>: by the forecast's Take answer ("Yes", "Doubtful", "No"), by answer and the attacker's realm type
    /// ("Yes/feudal"), and by answer and the target's size against the attacker ("No@larger": smaller, near, larger,
    /// much larger),
    /// [wars, share won, share lost, mean months, months of the forecast's war footing the war cost, gold a won peace
    /// took in months of the loser's income, years of tribute it took, the same two for a lost peace, the war's own
    /// income a month in months of the attacker's: the war rate and plunder less what the war disrupts, in wars not
    /// lost]; by the
    /// forecast's Keep answer ("keep/Yes"), [province-months followed, share still held]; "land", [wars, what conquered
    /// land paid the crown a month over what the forecast said]. Empty: stage 1's 1, ½, 0.
    /// </summary>
    public Dictionary<string, double[]> WarRecord = new();
    /// <summary>Wars of the pooled record a kind's own record is drawn toward (a kind with few wars reads mostly the pool).</summary>
    public double WarRecordPrior = 30;
    /// <summary>The years the stake's land and losses run over: "ten_years" (the forecast's) or "reign" (the ruler's and
    /// his heir's expected lives, WarReckoning.ReignHorizonYears). Both are computed; this one decides the shadow's go.</summary>
    public string WarStakesHorizon = "ten_years";
}
