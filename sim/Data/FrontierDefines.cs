namespace Sim.Data;

/// <summary>
/// Frontiers stage 1, claims and ownerless land (sim/Systems/Founding.cs; docs/design/frontiers.md §2, §3 and §12 item
/// 1). Values and sources: data/common/defines/05_frontiers.json.
/// </summary>
public sealed partial class Defines
{
    /// <summary>
    /// Off: nobody founds anything in unheld country, a world's history records no claim on it, and every game hashes as
    /// before. On: a realm may found a post in an unheld province next to its land (possession by occupation, with a
    /// claim of that basis); in a world with no unheld land nothing changes.
    /// </summary>
    public bool FrontiersEnabled = true;
    /// <summary>Men of a founding party, who stay as the post.</summary>
    public int FoundingMen = 40;
    /// <summary>Days the party works on the palisade, huts and stores after it arrives.</summary>
    public int FoundingDays = 120;
    /// <summary>Tools, iron and presents for a founding, as a share of a fortress's building cost.</summary>
    public double FoundingWorksShare = 0.05;
    /// <summary>Years over which a court weighs what a founding brings against what it costs (as the commission's horizon
    /// in the shadow, FrontierRules.HorizonYears). 0: the future counts for nothing, so no court founds.</summary>
    public int FoundingHorizonYears = 30;
}
