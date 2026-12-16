namespace Sim.Generation;

/// <summary>
/// Invents pronounceable names. Each culture gets its own sound palette (a subset of syllable parts
/// and endings) so that names from one region sound related.
/// </summary>
public sealed class NameStyle
{
    static readonly string[] AllOnsets =
    {
        "b", "br", "c", "d", "dr", "f", "g", "gr", "h", "k", "kr", "l", "m", "n", "p", "r", "s", "st",
        "t", "th", "tr", "v", "z", "ch", "sh", "w", "y", "bl", "gl", "j", "q", "sk", "sl", "fr", "vr",
    };
    static readonly string[] AllVowels = { "a", "e", "i", "o", "u", "ae", "ia", "ou", "ei", "y", "au", "io", "ea" };
    static readonly string[] AllCodas = { "", "", "", "n", "r", "l", "s", "th", "nd", "rn", "st", "m", "k", "sk", "rd", "lt", "x" };
    static readonly string[] AllEndings =
    {
        "ia", "or", "en", "ar", "is", "ed", "heim", "grad", "mar", "os", "um", "ath", "ova", "ene", "ir",
        "wick", "berg", "polis", "ra", "eth", "ond", "ast", "ane", "ul", "ica", "ova", "ard", "esh",
    };

    readonly string[] onsets, vowels, codas, endings;

    public NameStyle(Rng rng)
    {
        onsets = Pick(rng, AllOnsets, 9);
        vowels = Pick(rng, AllVowels, 5);
        codas = Pick(rng, AllCodas, 6);
        endings = Pick(rng, AllEndings, 4);
    }

    static string[] Pick(Rng rng, string[] from, int n)
    {
        var copy = from.ToList();
        rng.Shuffle(copy);
        return copy.Take(n).ToArray();
    }

    public string Make(Rng rng, int minSyllables = 2, int maxSyllables = 3)
    {
        int n = rng.Range(minSyllables, maxSyllables + 1);
        var s = "";
        for (int i = 0; i < n; i++)
        {
            s += rng.Pick(onsets) + rng.Pick(vowels);
            if (i == n - 1 || rng.Chance(0.25)) s += rng.Pick(codas);
        }
        if (rng.Chance(0.35)) s += rng.Pick(endings);
        return Capitalize(s);
    }

    /// <summary>Syllables in this style without the place-name endings (for personal names).</summary>
    public string MakeRoot(Rng rng, int minSyllables = 1, int maxSyllables = 2)
    {
        int n = rng.Range(minSyllables, maxSyllables + 1);
        var s = "";
        for (int i = 0; i < n; i++)
        {
            s += rng.Pick(onsets) + rng.Pick(vowels);
            if (i < n - 1 && rng.Chance(0.25)) s += rng.Pick(codas);
        }
        return Capitalize(s);
    }

    public static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}

public sealed class UniqueNames
{
    readonly HashSet<string> used = new(StringComparer.OrdinalIgnoreCase);

    public string Get(Rng rng, Func<string> make)
    {
        for (int i = 0; i < 60; i++)
        {
            var s = make();
            if (s.Length >= 3 && s.Length <= 16 && used.Add(s)) return s;
        }
        for (int i = 2; ; i++)
        {
            var s = make() + " " + ToRoman(i);
            if (used.Add(s)) return s;
        }
    }

    public bool Reserve(string s) => used.Add(s);

    static string ToRoman(int n) => n switch { 2 => "II", 3 => "III", 4 => "IV", 5 => "V", 6 => "VI", 7 => "VII", _ => n.ToString() };
}
