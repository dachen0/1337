namespace Sim;

/// <summary>
/// Deterministic, serialisable random number generator (SplitMix64).
/// The simulation owns exactly one of these, stored in the game state, so that
/// a saved game continues with the same random sequence.
/// </summary>
public sealed class Rng
{
    public ulong State;

    public Rng() { }
    public Rng(ulong seed) { State = seed; }

    public ulong NextU64()
    {
        ulong z = State += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>Uniform double in [0, 1).</summary>
    public double NextDouble() => (NextU64() >> 11) * (1.0 / (1UL << 53));

    /// <summary>Uniform int in [0, maxExclusive).</summary>
    public int Next(int maxExclusive) => maxExclusive <= 1 ? 0 : (int)(NextU64() % (ulong)maxExclusive);

    public int Range(int min, int maxExclusive) => min + Next(maxExclusive - min);
    public double Range(double min, double max) => min + NextDouble() * (max - min);
    public bool Chance(double p) => NextDouble() < p;

    /// <summary>Roll of a die with the given number of sides: 1..sides.</summary>
    public int Dice(int sides) => 1 + Next(sides);

    /// <summary>Approximately normal(0,1) (Box-Muller).</summary>
    public double Gaussian()
    {
        double u1 = 1.0 - NextDouble(), u2 = NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2);
    }

    public void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    public T Pick<T>(IReadOnlyList<T> list) => list[Next(list.Count)];
}
