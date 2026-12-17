using Sim.State;

namespace Sim;

/// <summary>
/// Every living character by the country they live in, for the loops that used to walk all characters for one
/// country's (an elective crown's electors: <c>LineFrom</c>, <c>ElectiveChoice</c>; 40,000 characters on the globe).
/// A cache, not state: built from <see cref="GameState.Characters"/> on first use, kept up to date wherever a
/// character's country is set (<see cref="NewCharacter"/>, a move, an annexation, a captain taken into a household:
/// <see cref="CharacterCountrySet"/>), and cleaned lazily (the dead and those who moved away are dropped when met).
/// Each list is in id order, the order of <see cref="GameState.Characters"/>, so a loop over a country's list meets
/// the same characters in the same order as the walk over all of them did.
///
/// Unlike the marriage index (MarriageIndex.cs, which leaves out the clergy and is not told of every move), this one
/// is complete: every living character whose country is k is in list k.
/// </summary>
public sealed partial class Simulation
{
    List<Character>[]? livingByCountry;

    /// <summary>Called wherever a character's <see cref="Character.Country"/> is set (and at creation).</summary>
    void CharacterCountrySet(Character c)
    {
        if (livingByCountry == null || c.Country < 0) return;
        GrowLivingIndex();
        var list = livingByCountry[c.Country];
        if (list.Count == 0 || list[^1].Id < c.Id) { list.Add(c); return; }
        int lo = 0, hi = list.Count;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            if (list[mid].Id < c.Id) lo = mid + 1; else hi = mid;
        }
        if (lo < list.Count && list[lo].Id == c.Id) return;
        list.Insert(lo, c);
    }

    void GrowLivingIndex()
    {
        int n = State.Countries.Count;
        if (livingByCountry!.Length >= n) return;
        var grown = new List<Character>[n];
        Array.Copy(livingByCountry, grown, livingByCountry.Length);
        for (int i = livingByCountry.Length; i < n; i++) grown[i] = new List<Character>();
        livingByCountry = grown;
    }

    /// <summary>
    /// The living characters (lay and clergy) whose country is <paramref name="country"/>, in id order: exactly those of
    /// <see cref="GameState.Characters"/> with <c>Alive</c> and that country. Do not change it while walking it.
    /// </summary>
    internal List<Character> LivingIn(int country)
    {
        if (livingByCountry == null)
        {
            livingByCountry = new List<Character>[State.Countries.Count];
            for (int i = 0; i < livingByCountry.Length; i++) livingByCountry[i] = new List<Character>();
            foreach (var c in State.Characters)
                if (c.Alive && c.Country >= 0 && c.Country < livingByCountry.Length) livingByCountry[c.Country].Add(c);
        }
        GrowLivingIndex();
        var list = livingByCountry[country];
        int k = 0;
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (c.Alive && c.Country == country) list[k++] = c;
        }
        if (k < list.Count) list.RemoveRange(k, list.Count - k);
        return list;
    }
}
