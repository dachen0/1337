namespace Sim.Data;

/// <summary>
/// Lineage succession (docs/design/orders.md §4, v1 item 2; sim/Systems/Lineage.cs). Values and sources:
/// data/common/defines/08_lineage.json.
/// </summary>
public sealed partial class Defines
{
    /// <summary>
    /// Off: realms the gazetteers record as succeeding by lineage, rotation or tanistry keep the law the game gave them
    /// (tanistry elective; lineage and rotation drawn at random), and every game hashes as before. On: they succeed by
    /// lineage (SuccessionLaw.Lineage) under the rule the gazetteer records.
    /// </summary>
    public bool LineageEnabled = false;
    /// <summary>Claim by kinship to the dead ruler: steps between them through their nearest common ancestor (a son 1,
    /// a brother 2, a nephew or uncle 3, a cousin 4, further 5 and more).</summary>
    public double[] LineageCloseness = { 1.0, 0.9, 0.7, 0.5, 0.4 };
    /// <summary>Claim for a man in his prime: this much at lineage_prime_age, scaled from 0 at 16.</summary>
    public double LineagePrime = 0.2;
    public int LineagePrimeAge = 30;
    /// <summary>Claim per standard deviation of ability (the kin choose the able: tanistry).</summary>
    public double LineageAbility = 0.05;
    /// <summary>Claim for the branch whose turn it is, where the crown turns among branches.</summary>
    public double LineageTurn = 0.5;
}
