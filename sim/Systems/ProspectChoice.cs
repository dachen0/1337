using Sim.State;

namespace Sim;

/// <summary>
/// Conquest prospects, stage 2: the AI's target choice reading the forecast (ai_war_reads_prospect, off by default;
/// docs/design/conquest_shadow.md "Stage 2"). The present filters stay as controls (the candidates come from
/// <c>WarCandidates</c>, each with the aim <c>ChooseAim</c> picks, and must pass <c>WarOptionOn</c>: the right to
/// declare, a just cause or the appetite for an unjust one, the odds, the lords' consent where the custom requires it,
/// and a score above zero). Among them the prospects decide, by their answers in turn and never by a blended number.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>
    /// Of the targets that passed the AI's filters, the one whose prospect comes first (<see cref="ConquestProspect.CompareForChoice"/>:
    /// take, keep, worth, then the ten-year net), leaving out any the forecast says cannot be taken. Keep and worth rank
    /// but do not forbid: measured beside the present AI, three in four of its wars take land the worth answer says
    /// would not pay the crown within ten years, and refusing those cut the wars by three quarters (conquest_shadow.md
    /// "Stage 2"): crowns fought for more than their receipts. Ties go to the first candidate. Returns -1 if none remains.
    /// </summary>
    internal (int Target, WarAimKind Aim, int[] Provinces) ChooseByProspect(int c, List<(int Target, WarAimKind Aim, int[] Provinces, double Score)> passed)
    {
        ConquestProspect? best = null;
        (int, WarAimKind, int[]) choice = (-1, WarAimKind.Conquest, Array.Empty<int>());
        foreach (var x in passed)
        {
            if (!(x.Score > 0)) continue;
            var pr = ForecastProspect(c, x.Target, x.Aim, x.Provinces);
            if (pr.Take.Verdict == ProspectVerdict.No) continue;
            if (best == null || ConquestProspect.CompareForChoice(pr, best) < 0) { best = pr; choice = (x.Target, x.Aim, x.Provinces); }
        }
        Prospects?.Chose(c, choice.Item1);
        return choice;
    }
}
