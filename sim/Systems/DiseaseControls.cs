using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Disease round two, stage 4: quarantine and cordons as practices with their cost (docs/design/disease.md
/// "Round two"; research docs/research/epidemics.md "Round two" §d).
///
/// Know-how (docs/design/technique.md, branch agent/technique) is where practices live, and it has not merged yet,
/// so this stage stops at the design and this hook, as the task asked. What is here is the join: one place that
/// says how well a plague control is enforced where it is ordered, so that the practice can be plugged in by adding
/// one term and nothing else moves.
///
/// Why enforcement has to vary. The historians will say controls worked locally — Rome held 1656-57 to 80 per
/// thousand against 300-400 in the rest of Latium, credited to its cordons; western Piedmont and Apennine Tuscany
/// were spared in 1630 where the ground made cordons easy; the Habsburg military-border cordon of 1728 stood to
/// 1831 with the border troops enforcing it as their chief peacetime duty. What they will not say is that it
/// banished plague: Liguria's cordons failed completely in 1656, and Tuscany's health boards were no better run
/// than Lombardy's while the outcome was far better. The difference is who could actually hold the line, which in
/// this model is the crown's grip on the place (pillar 3: rule through others).
/// </summary>
public sealed partial class Simulation
{
    /// <summary>
    /// How much of an arriving seed a country's plague controls stop in one of its provinces, 0..1. The base is the
    /// data's <c>quarantine_effect</c>; with <c>controls_by_place</c> on it is scaled by the crown's grip there, so
    /// a crown that does not hold a place cannot close its harbour.
    ///
    /// When know-how merges this becomes <c>baseEffect * (1 + CountryMod(country, ModKeys.Quarantine)) * grip</c>
    /// and the medicine practice's depth starts to tell; the name is deliberately not know-how's own
    /// <c>QuarantineStops(int)</c>, so that the merge adds a term instead of colliding.
    /// </summary>
    public double ControlStrength(int country, int province)
    {
        double b = QuarantineStops(country);   // know-how: the data's base plus the court's quarantine modifier
        if (!Data.DiseaseDefines.ControlsByPlace) return b;
        if (province < 0 || province >= Map.Count) return b;
        // What is actually done here, over and above what the court knows: a lazaretto and a health board are at a
        // port, not at the seat (know-how's PracticeDepthAt; the practice is declared in data alone).
        double here = PracticeDepthAt(province, QuarantinePractice);
        b = Math.Min(0.98, b + Data.DiseaseDefines.ControlPerLocalDepth * here);
        // The crown's grip on the place: nothing at all while the province is occupied. Rome held 1656-57 to 80 per
        // thousand where Liguria's cordons failed completely.
        double grip = Math.Clamp(Grip(province), 0, 1);
        return Math.Clamp(b * grip, 0, 1);
    }

    /// <summary>The practice that holds the plague controls (declared in data under common/practices).</summary>
    public const string QuarantinePractice = "quarantine";

    /// <summary>Whether a seed arriving in this province is stopped by its owner's controls.</summary>
    bool ControlsStop(int province)
    {
        int owner = State.Provinces[province].Owner;
        if (owner < 0 || !IsQuarantined(owner)) return false;
        return DRng.Chance(ControlStrength(owner, province));
    }
}
