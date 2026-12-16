using Sim.State;

namespace Sim;

/// <summary>
/// Characters by the country they live in, for finding marriage partners without scanning everyone (the lords'
/// houses make the scan quadratic). A cache, not state: built on first use, kept up to date where a character is
/// created or changes country, and cleaned lazily (the dead, the clergy and those who moved away are dropped when
/// met). Each country's list is in id order, so the candidates that pass the filters, and the random draws made for
/// them, are the same whether the game was loaded or not.
/// </summary>
public sealed partial class Simulation
{
    List<Character>[]? charactersByCountry;

    /// <summary>Records a new character or one who has moved to another country.</summary>
    void IndexCharacter(Character c)
    {
        if (charactersByCountry == null || c.Country < 0) return;
        EnsureCharacterIndexSize();
        var list = charactersByCountry[c.Country];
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

    void EnsureCharacterIndexSize()
    {
        int n = State.Countries.Count;
        if (charactersByCountry!.Length >= n) return;
        var grown = new List<Character>[n];
        Array.Copy(charactersByCountry, grown, charactersByCountry.Length);
        for (int i = charactersByCountry.Length; i < n; i++) grown[i] = new List<Character>();
        charactersByCountry = grown;
    }

    /// <summary>Living lay characters of a country (and a few who will be dropped as they are met), in id order.</summary>
    List<Character> CharactersIn(int country)
    {
        if (charactersByCountry == null)
        {
            charactersByCountry = new List<Character>[State.Countries.Count];
            for (int i = 0; i < charactersByCountry.Length; i++) charactersByCountry[i] = new List<Character>();
            foreach (var c in State.Characters)
                if (c.Alive && !c.Church && c.Country >= 0 && c.Country < charactersByCountry.Length) charactersByCountry[c.Country].Add(c);
        }
        EnsureCharacterIndexSize();
        var list = charactersByCountry[country];
        list.RemoveAll(c => !c.Alive || c.Church || c.Country != country);
        return list;
    }

    /// <summary>Possible partners for someone living in <paramref name="country"/>: those of that country, then of its neighbours.</summary>
    IEnumerable<Character> MatchPool(int country, List<int> near)
    {
        if (country < 0 || country >= State.Countries.Count)
        {
            foreach (var c in State.Characters) yield return c;
            yield break;
        }
        foreach (var c in CharactersIn(country)) yield return c;
        foreach (int n in near)
            if (n >= 0 && n < State.Countries.Count && n != country)
                foreach (var c in CharactersIn(n)) yield return c;
    }
}
