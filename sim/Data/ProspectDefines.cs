namespace Sim.Data;

public sealed partial class Defines
{
    /// <summary>
    /// Conquest prospects, stage 2 (docs/design/conquest_shadow.md "Stage 2"): the AI ranks the targets its present
    /// filters pass (justification, odds, a score above zero) by their prospects (<c>ConquestProspect.CompareForChoice</c>:
    /// take, keep, worth, then the ten-year net) and declares none that the forecast says cannot be taken, kept or made
    /// to pay. Its lords are asked once: where the realm's custom requires their consent (<c>WhoMustAgree</c>), and in
    /// the forecast through the men who would come; the armies' second gate (<c>AiLordsWillFollow</c>) is not asked.
    /// Off: the present choice by score; the prospect is only logged when an observer asks for it.
    /// </summary>
    public bool AiWarReadsProspect = false;

    /// <summary>
    /// With armies by source and the present choice: the AI puts a chosen war to its lords' mean backing before
    /// declaring it (<c>AiLordsWillFollow</c>), besides their consent where the custom requires it. False: asked once
    /// (consent only), to measure what the second gate does.
    /// </summary>
    public bool AiLordsGate = true;
}
