using Sim.Data;

namespace Sim;

/// <summary>
/// Disease round two, stage 2: how hard it strikes follows how many people live there now and how they live
/// (docs/design/disease.md "Round two"; research docs/research/epidemics.md "Round two" §b).
///
/// Round one read the terrain's capacity per unit of area — a number fixed when the map was made — so a province
/// that had lost four-fifths of its people transmitted as well as a full one, and the toll of a later outbreak did
/// not fall where the land had emptied (the population diagnosis measured exactly that: mean later tolls of
/// 13.8–19.4% with no trend against fullness). History says transmission follows people. Tuscan tax records put
/// later-medieval mortality higher the larger the town; by the sixteenth century plague was "essentially a disease
/// of towns and of overcrowding"; Milan 1523 had 42% of its victims in 4 of 60 parishes, the poorest and most
/// crowded; Florence 1400 began in the poor periphery and never bit in the rich centre.
///
/// Two consequences the model needs and round one could not give: an emptied region stops being a plague engine,
/// and the places that keep being struck are the full and the crowded ones.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>
    /// Transmission multiplier from the people actually there: how many per unit of area, how much of them is town,
    /// and how hungry they are.
    /// </summary>
    double PresentDensityFactor(DiseaseDef def, int p, double n, double trade, Breakdown? b = null)
    {
        var dd = Data.DiseaseDefines;
        // People per province of average size, against the reference province: the reference terrain at the
        // reference fullness (reference_capacity x reference_crowding), so the reference itself has not moved.
        double people = n / areaNorm[p];
        double fs = Math.Pow(Math.Max(1e-6, people / Math.Max(1e-6, dd.DensityReferencePeople)), def.DensityExponent);
        // Crowding against what the land can hold is now inside that number (people per area = capacity per area x
        // fullness), so it is not counted twice; crowding keeps its separate hold on case fatality, where it stands
        // for want rather than for contact.
        double f = Math.Clamp(fs, def.DensityMin, def.DensityMax);
        double tradeShare = n > 0 ? trade / n : 0;
        double town = Math.Max(0.2, 1 + def.TownTransmission * (tradeShare - def.ReferenceTradeShare));
        // Want. Hunger is the share of the ration missing; the sources have dearth preceding and sparking waves,
        // the opposite sign to modern Yersinia. The wage index replaces this term when wages land (agent/wages).
        double hunger = State.Provinces[p].Hunger;
        double want = hunger > 0 ? 1 + dd.PovertyTransmission * hunger : 1;
        if (b != null)
        {
            b.Pct($"People here now ({Breakdown.Num(people, 1)}k per province of average size)", fs - 1);
            if (f != fs) b.Note($"Density effect capped at {Breakdown.Num(f, 2)}x");
            b.Pct($"Towns ({Breakdown.Num(tradeShare * 100, 0)}% traders)", town - 1);
            if (hunger > 0) b.Pct($"Want ({Breakdown.Num(hunger * 100, 0)}% of the ration missing)", want - 1);
        }
        return f * town * want;
    }
}
