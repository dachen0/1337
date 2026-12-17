using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Disease round two, stage 3: where it comes back from (docs/design/disease.md "Round two"; research
/// docs/research/epidemics.md "Round two" §c).
///
/// Round one drew a flat Poisson of <c>reservoir_per_year</c> introductions — twenty a year for the plague — and
/// put half of them on the map's edge and half on any province ever struck, weighted by its people, whatever its
/// trade, whatever had happened to it since. The diagnosis counted 900–1,000 of them a century, unchanging to
/// 1737. History has two channels and the model takes both, because the historians have not settled between them:
///
/// 1. Flares in distant foci carried by trade. Schmid et al. (2015) find 61 candidate new introductions into 17 of
///    Europe's 46 main trade harbours over 1346–1859 — one every eight or nine years for the whole continent — and
///    16 years traceable to a fresh episode out of central Asia, 11 of them 15 ± 1 years after a climate event
///    there. London 1665 came by ship from Amsterdam, which had it from Smyrna.
/// 2. Circulation and persistence inside the map. Ell (1984), which Schmid endorses as the alternative to a
///    European wildlife reservoir: plague "could have persisted solely by circulating between cities and villages,
///    revisiting them as their population of susceptible individuals recovered from earlier outbreaks". Varlık: a
///    commensal rat population of sixty thousand can hold it a century, so a town is its own focus.
///
/// So: a small, steady rate of new arrivals from outside that lands where the trade is, and local flares only in
/// places that have a town and have held the plague within living memory. A village that was struck in 1350 and
/// has no market is no longer a reservoir, and that is the difference from round one.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>
    /// One year's introductions of a disease already established, by contact: flares in the foci beyond the map,
    /// and flares in the towns that still hold it. Returns false if the caller should use round one's rule.
    /// </summary>
    readonly List<int> focusSites = new();
    readonly List<double> focusWeight = new();

    bool YearlyReturn(int d)
    {
        var def = Data.Diseases[d];
        if (!Data.DiseaseDefines.ContactReturn || def.Endemic) return false;

        // 1. Beyond the map. The site is the disease's own arrival rule, which already weights harbours by the
        //    trade they carry, so a port that has lost its trade stops being a gateway.
        int flares = Poisson(def.FocusFlarePerYear);
        for (int j = 0; j < flares; j++)
        {
            int seeds = Math.Max(1, (int)Math.Round(def.SeedsPerFlare));
            for (int s = 0; s < seeds; s++)
            {
                int site = ArrivalSite(d);
                if (site >= 0)
                    Schedule(State.Day + DRng.Next(365), EventKind.DiseaseIntroduction, d + 256 * (int)OutbreakRoute.Outside, site);
            }
        }

        // 2. Inside the map: the towns that have held it within living memory.
        if (def.LocalFlarePerYear > 0)
        {
            var last = Epi.Diseases[d].LastStart;
            int memory = (int)Math.Round(def.ReservoirMemoryYears * 365);
            // Gather the foci and their weights once a year, in province order, and pick from that.
            focusSites.Clear();
            focusWeight.Clear();
            double total = 0;
            foreach (int p in allLand)
            {
                if (last[p] == NeverDay || State.Day - last[p] > memory) continue;
                double town = TradePop(p);
                if (town < def.ReservoirMinTradePeople) continue;
                focusSites.Add(p);
                focusWeight.Add(town);
                total += town;
            }
            if (focusSites.Count > 0)
            {
                int k = Poisson(focusSites.Count * def.LocalFlarePerYear);
                for (int j = 0; j < k; j++)
                {
                    // Weighted by the size of the town: the bigger the market, the more rats and the more traffic.
                    double r = DRng.NextDouble() * total;
                    int site = focusSites[^1];
                    for (int i = 0; i < focusSites.Count; i++)
                    {
                        r -= focusWeight[i];
                        if (r < 0) { site = focusSites[i]; break; }
                    }
                    Schedule(State.Day + DRng.Next(365), EventKind.DiseaseIntroduction, d + 256 * (int)OutbreakRoute.Reservoir, site);
                }
            }
        }
        return true;
    }

    /// <summary>
    /// How many places still count as local foci of a disease, and how many people's worth of town they hold: the
    /// report's measure of where it could come back from, and the AI's.
    /// </summary>
    public (int Places, double TownPeople) LocalFoci(int disease)
    {
        EnsureDiseases();
        var def = Data.Diseases[disease];
        var last = Epi.Diseases[disease].LastStart;
        int memory = (int)Math.Round(def.ReservoirMemoryYears * 365);
        int count = 0;
        double town = 0;
        foreach (int p in allLand)
        {
            if (last[p] == NeverDay || State.Day - last[p] > memory) continue;
            double t = TradePop(p);
            if (t < def.ReservoirMinTradePeople) continue;
            count++;
            town += t;
        }
        return (count, town);
    }
}
