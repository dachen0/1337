using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Disease round two, stage 1: the pool at risk (docs/design/disease.md "Round two"; research
/// docs/research/epidemics.md "Round two" §a).
///
/// Round one refilled the susceptible by a clock — immunity halved every ten years — so 81–95% of a province's
/// people were susceptible at every later outbreak whatever had happened there, and an emptied country suffered as
/// a full one did. History says the dead at a recurrence are the people a place has gained since it was last
/// struck: Pisa 1374, 80% of plague deaths aged twelve or under, exactly the interval since the last wave; Milan
/// 1523, at least two-thirds of the deaths recent immigrants from the countryside.
///
/// The rule here is that one sentence and nothing more. The immune are kept as people, not as a share, so every
/// person the population rule adds lowers the immune share by itself; the immune themselves die at the ordinary
/// death rate of the age, and with everyone else in a famine. Writing I for the immune and N for the people, the
/// share I/N therefore falls at the crude birth rate (−d − (b − d) = −b), which is the mechanism as arithmetic and
/// needs no age pyramid: at a twelve-year interval the people at risk are the under-twelves, and at a seventy-year
/// interval they are almost everybody.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>
    /// One month of change in the immune stock of every province, for one disease. Stage 1 on: the immune die of
    /// ordinary causes and of hunger, and births and newcomers dilute them through the population. Off: round one's
    /// fixed half-life.
    /// </summary>
    void StepImmunity(int disease)
    {
        var def = Data.Diseases[disease];
        var imm = Epi.Diseases[disease].Immune;
        var dd = Data.DiseaseDefines;
        if (!dd.CohortImmunity)
        {
            // Round one: a clock, the same code and the same numbers as before.
            double keep = def.ImmunityHalfLifeYears > 0 ? Math.Pow(0.5, 1.0 / (12 * def.ImmunityHalfLifeYears)) : 1;
            for (int p = 0; p < imm.Length; p++)
            {
                if (imm[p] <= 0) continue;
                double v = imm[p] * keep;
                imm[p] = v < 1e-6 ? 0 : v;
            }
            return;
        }

        // The clock is replaced, not added to: immunity_half_life_years applies only with the switch off, so that
        // turning it off restores round one exactly and the two readings of that number never mix.
        double ordinary = Math.Clamp(dd.OrdinaryDeathRate, 0, 1) / 12.0;
        var town = SplitOn ? Epi.Diseases[disease].TownImmune : null;
        for (int p = 0; p < imm.Length; p++)
        {
            if (imm[p] <= 0) continue;
            // Family on (Family.cs): the death rate of the ages that lived through the last outbreak, at the province's level.
            double v = imm[p] * (1 - (FamilyOn ? FamilyImmuneDeathRate(disease, p) / 12.0 : ordinary));
            // Hunger takes the immune with everyone else, in proportion, which keeps the SHARE honest when a famine
            // thins a province -- without this the share would climb for nothing. The sources' other link, dearth
            // before plague, is stage 2's want term on transmission (DiseasePlace.cs), not this.
            double hunger = State.Provinces[p].Hunger;
            if (hunger > 0 && dd.ImmuneFamineLoss > 0)
                v *= 1 - Math.Clamp(dd.ImmuneFamineLoss * ProvinceFamineDeathRate(p, hunger) / 12.0, 0, 1);
            // The stock cannot outlive the people: war, flight and anything else that empties a province takes the
            // immune with it, and this is the only place that needs to know.
            double n = TotalPop(p);
            if (v > n) v = n;
            // The town's part (DiseaseSplit.cs) wanes and starves with the whole, and cannot outlive the town's people.
            if (town != null) town[p] = Math.Min(town[p] * (v / imm[p]), Math.Min(v, TownPeople(p)));
            imm[p] = v < 1e-6 ? 0 : v;
        }
        if (town != null) for (int p = 0; p < town.Length; p++) if (town[p] < 1e-6 || imm[p] <= 0) town[p] = 0;
    }

    /// <summary>The province's people-weighted yearly famine death rate (Economy.cs's rule, averaged over its groups).</summary>
    double ProvinceFamineDeathRate(int p, double hunger)
    {
        var pops = State.Provinces[p].Pops;
        double size = 0, dead = 0;
        foreach (var g in pops)
        {
            size += g.Size;
            dead += g.Size * FamineDeathRate(g, hunger);
        }
        return size > 0 ? dead / size : 0;
    }

    /// <summary>
    /// For a system that moves people between provinces (towns, wages): the movers carry their share of the
    /// origin's immunity with them, so newcomers from a place that was never struck arrive susceptible and
    /// newcomers from a place that was arrive immune. Milan 1523: at least two-thirds of the plague's victims were
    /// recent immigrants from the countryside.
    ///
    /// Call it **after** the people have moved, with the same thousands as <see cref="PopulationAccount.Migrated"/>:
    /// the share carried is worked out against the origin's population before they left, which is its population now
    /// plus the movers. Nothing moves people between provinces yet, so nothing calls it yet.
    /// </summary>
    public void MoveImmunity(int from, int to, double thousands)
    {
        // Only under the cohort rule: with round one's clock the stock is not a cohort and moving it would change
        // the state with the switch off.
        if (!Data.DiseaseDefines.CohortImmunity || Data.Diseases.Count == 0 || thousands <= 0) return;
        if (from < 0 || from >= Map.Count || to < 0 || to >= Map.Count || from == to) return;
        EnsureDiseases();
        double nFrom = TotalPop(from) + thousands;   // before they left
        if (nFrom <= 0) return;
        double share = Math.Min(1, thousands / nFrom);
        for (int d = 0; d < Data.Diseases.Count; d++)
        {
            var imm = Epi.Diseases[d].Immune;
            double carried = imm[from] * share;
            if (carried <= 0) continue;
            imm[from] -= carried;
            imm[to] += carried;
            if (imm[from] < 1e-6) imm[from] = 0;
        }
        diseaseChanged = true;
    }

    /// <summary>
    /// Years since the last outbreak of this disease in a province, or -1 if it has never been struck. The toll of
    /// the next outbreak follows this through the immune share: Dyer on the English towns that escaped for decades,
    /// "the terminating epidemic was often marked by especial virulence … [for] the lack of that partial immunity".
    /// </summary>
    public double YearsSinceOutbreak(int disease, int province)
    {
        if (Data.Diseases.Count == 0) return -1;
        EnsureDiseases();
        int last = Epi.Diseases[disease].LastStart[province];
        return last == NeverDay ? -1 : (State.Day - last) / 365.0;
    }
}
