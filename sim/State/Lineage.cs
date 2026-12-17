namespace Sim.State;

// Lineage succession (docs/design/orders.md §4 "Lineage succession", v1 item 2; sim/Systems/Lineage.cs). A realm under
// SuccessionLaw.Lineage carries the rule the gazetteer records for it: who is eligible (descent and depth), who chooses,
// and whether the crown turns among branches. Saved on the country only while it is a lineage realm.

/// <summary>Through whom eligibility runs (never renumber).</summary>
public enum LineageDescent : byte
{
    /// <summary>Through men only (agnatic seniority, tanistry).</summary>
    Agnatic = 0,
    /// <summary>Through the women of the line: the sister's son (Makuria, the Tuareg, Alwa).</summary>
    Uterine = 1,
    /// <summary>Through men or women.</summary>
    Any = 2,
}

/// <summary>Who chooses among the eligible (never renumber).</summary>
public enum LineageElectors : byte
{
    /// <summary>The eligible men and the heads of branches (tanistry).</summary>
    Kin = 0,
    /// <summary>Named title-holders (Mali's gbara, the Hausa king-makers).</summary>
    Council = 1,
    /// <summary>The realm's lords by weight.</summary>
    Lords = 2,
    /// <summary>The liege of a service tie (Cairo in Mecca, Medina and Makuria).</summary>
    Overlord = 3,
}

/// <summary>A lineage realm's rule (filled from the gazetteer's <c>lineage</c> object, or the defaults for tanistry).</summary>
public sealed class LineageRule
{
    public LineageDescent Descent;
    /// <summary>Generations below the base ancestor within which a man is eligible (Gaelic eligibility ran from a
    /// great-grandfather: 3).</summary>
    public int Depth = 3;
    public LineageElectors Electors;
    /// <summary>The crown turns among the branches (the sons of the base ancestor and their lines): the gazetteer's
    /// "rotation", or two or more houses with a turn named.</summary>
    public bool Rotation;
    /// <summary>The branch whose turn it is next (the id of the branch head, a son of the base ancestor), or -1.</summary>
    public int TurnBranch = -1;
}
