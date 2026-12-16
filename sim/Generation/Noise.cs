namespace Sim.Generation;

/// <summary>Classic 2D Perlin gradient noise with a seeded permutation table. Thread-safe after construction.</summary>
public sealed class Perlin
{
    readonly int[] perm = new int[512];

    public Perlin(ulong seed)
    {
        var rng = new Rng(seed);
        var p = new int[256];
        for (int i = 0; i < 256; i++) p[i] = i;
        rng.Shuffle(p);
        for (int i = 0; i < 512; i++) perm[i] = p[i & 255];
    }

    static double Fade(double t) => t * t * t * (t * (t * 6 - 15) + 10);
    static double Lerp(double t, double a, double b) => a + t * (b - a);

    static double Grad(int h, double x, double y) => (h & 7) switch
    {
        0 => x + y,
        1 => -x + y,
        2 => x - y,
        3 => -x - y,
        4 => x,
        5 => -x,
        6 => y,
        _ => -y,
    };

    /// <summary>Noise in roughly [-1, 1].</summary>
    public double Noise(double x, double y)
    {
        double fx = Math.Floor(x), fy = Math.Floor(y);
        int X = (int)fx & 255, Y = (int)fy & 255;
        x -= fx; y -= fy;
        double u = Fade(x), v = Fade(y);
        int a = perm[X] + Y, b = perm[X + 1] + Y;
        return Lerp(v,
            Lerp(u, Grad(perm[a], x, y), Grad(perm[b], x - 1, y)),
            Lerp(u, Grad(perm[a + 1], x, y - 1), Grad(perm[b + 1], x - 1, y - 1)));
    }

    /// <summary>Fractal sum of octaves, normalised to roughly [-1, 1].</summary>
    public double Fbm(double x, double y, int octaves, double lacunarity = 2.0, double gain = 0.5)
    {
        double sum = 0, amp = 1, freq = 1, norm = 0;
        for (int i = 0; i < octaves; i++)
        {
            sum += amp * Noise(x * freq, y * freq);
            norm += amp;
            amp *= gain;
            freq *= lacunarity;
        }
        return sum / norm;
    }
}
