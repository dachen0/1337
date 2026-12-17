using Sim.State;

namespace Sim;

/// <summary>
/// Towns for know-how (Technique.cs): some advances are town things (a public clock on the tower, a university) and
/// are only recognised in one of the world's larger towns (<see cref="Sim.Data.AdvanceDef.Town"/>: the share of land
/// provinces, most townspeople first, that count). A rank rather than a size, so it holds while plague and growth
/// change every town's numbers. Towns are ranked each new year and saved, so whether an advance is recognised stays a
/// pure function of saved state, the same in a loaded game as in one that ran on.
/// </summary>
public sealed partial class Simulation
{
    float[] khTownRank = Array.Empty<float>();    // share of land provinces with more townspeople, at the last count (1: not a town)
    int[] khTownAdvances = Array.Empty<int>();     // advances that need a town
    double khTownMax;                              // the widest town share any advance accepts (0: none needs a town)

    void BuildTownCache()
    {
        khTownAdvances = Enumerable.Range(0, Data.Advances.Count).Where(a => Data.Advances[a].Town > 0).ToArray();
        khTownMax = khTownAdvances.Length == 0 ? 0 : khTownAdvances.Max(a => Data.Advances[a].Town);
        khTownRank = new float[Map.Count];
        Array.Fill(khTownRank, 1f);
        int n = Math.Min(KH.Towns.Count, KH.TownSizes.Count);
        for (int i = 0; i < n; i++)
            if (KH.Towns[i] >= 0 && KH.Towns[i] < khTownRank.Length) khTownRank[KH.Towns[i]] = KH.TownSizes[i];
    }

    /// <summary>Where a province's town ranked at the last new year: the share of land provinces with more townspeople
    /// (0 for the largest town in the world), or 1 if it is not among the towns any advance needs.</summary>
    public double KnowHowTown(int p) => p >= 0 && p < khTownRank.Length ? khTownRank[p] : 1;

    /// <summary>Thousands of townspeople (burghers) in a province now.</summary>
    double Townspeople(int p)
    {
        if (UrbanOn) return UrbanPeople(p); // towns (Urban.cs): the town record's people
        int bc = BurghersClass;
        double v = 0;
        if (bc >= 0) foreach (var g in State.Provinces[p].Pops) if (g.Class == bc) v += g.Size;
        return v;
    }

    /// <summary>Ranks the towns now (saved) and rebuilds the cache; returns the provinces whose rank changed.</summary>
    List<int> CountTowns()
    {
        var changed = new List<int>();
        if (khTownMax <= 0) return changed;
        var old = khTownRank;
        var towns = new List<(double People, int P)>();
        foreach (int p in khLand)
        {
            double t = Townspeople(p);
            if (t > 0) towns.Add((t, p));
        }
        towns.Sort((x, y) => x.People != y.People ? y.People.CompareTo(x.People) : x.P.CompareTo(y.P));
        int keep = (int)Math.Ceiling(khTownMax * khLand.Length);
        var kept = new List<(int P, float Rank)>();
        for (int i = 0; i < towns.Count && i < keep; i++) kept.Add((towns[i].P, Round((double)i / khLand.Length)));
        kept.Sort((x, y) => x.P.CompareTo(y.P));
        KH.Towns.Clear();
        KH.TownSizes.Clear();
        foreach (var (p, rank) in kept) { KH.Towns.Add(p); KH.TownSizes.Add(rank); }
        BuildTownCache();
        foreach (int p in khLand)
            if (p < old.Length && old[p] != khTownRank[p]) changed.Add(p);
        return changed;
    }

    /// <summary>New year: rank the towns again and re-read the town advances where a town rose or fell.</summary>
    void UpdateTowns()
    {
        if (khTownAdvances.Length == 0) return;
        foreach (int p in CountTowns())
            foreach (int a in khTownAdvances) CheckAdvance(a, p, KnowRoute.Doing);
    }
}
