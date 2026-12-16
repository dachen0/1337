namespace Sim.Generation.Earth;

/// <summary>Grid helpers for the earth generator: components, distances, box filters, region growing.</summary>
static class Raster
{
    /// <summary>4-connected components of equal values of <paramref name="cls"/>. Returns the component of every pixel.</summary>
    public static int[] Components(byte[] cls, int W, int H, out List<int> size, out List<byte> value, out List<bool> edge)
    {
        int N = W * H;
        var comp = new int[N];
        Array.Fill(comp, -1);
        var queue = new int[N];
        size = new List<int>(); value = new List<byte>(); edge = new List<bool>();
        for (int s = 0; s < N; s++)
        {
            if (comp[s] >= 0) continue;
            byte v = cls[s];
            int id = size.Count, head = 0, tail = 0;
            bool e = false;
            queue[tail++] = s; comp[s] = id;
            while (head < tail)
            {
                int i = queue[head++];
                int x = i % W, y = i / W;
                if (x == 0 || y == 0 || x == W - 1 || y == H - 1) e = true;
                if (x > 0 && comp[i - 1] < 0 && cls[i - 1] == v) { comp[i - 1] = id; queue[tail++] = i - 1; }
                if (x < W - 1 && comp[i + 1] < 0 && cls[i + 1] == v) { comp[i + 1] = id; queue[tail++] = i + 1; }
                if (y > 0 && comp[i - W] < 0 && cls[i - W] == v) { comp[i - W] = id; queue[tail++] = i - W; }
                if (y < H - 1 && comp[i + W] < 0 && cls[i + W] == v) { comp[i + W] = id; queue[tail++] = i + W; }
            }
            size.Add(tail); value.Add(v); edge.Add(e);
        }
        return comp;
    }

    /// <summary>Chamfer (3-4) distance in pixels from every pixel to the nearest pixel where <paramref name="src"/> is true.</summary>
    public static float[] Distance(bool[] src, int W, int H)
    {
        const int Inf = int.MaxValue / 4;
        var d = new int[W * H];
        for (int i = 0; i < d.Length; i++) d[i] = src[i] ? 0 : Inf;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x, v = d[i];
                if (v == 0) continue;
                if (x > 0) v = Math.Min(v, d[i - 1] + 3);
                if (y > 0)
                {
                    v = Math.Min(v, d[i - W] + 3);
                    if (x > 0) v = Math.Min(v, d[i - W - 1] + 4);
                    if (x < W - 1) v = Math.Min(v, d[i - W + 1] + 4);
                }
                d[i] = v;
            }
        for (int y = H - 1; y >= 0; y--)
            for (int x = W - 1; x >= 0; x--)
            {
                int i = y * W + x, v = d[i];
                if (v == 0) continue;
                if (x < W - 1) v = Math.Min(v, d[i + 1] + 3);
                if (y < H - 1)
                {
                    v = Math.Min(v, d[i + W] + 3);
                    if (x < W - 1) v = Math.Min(v, d[i + W + 1] + 4);
                    if (x > 0) v = Math.Min(v, d[i + W - 1] + 4);
                }
                d[i] = v;
            }
        var f = new float[W * H];
        for (int i = 0; i < f.Length; i++) f[i] = d[i] >= Inf ? float.MaxValue : d[i] / 3f;
        return f;
    }

    /// <summary>Mean over a (2r+1)² box, counting only pixels where <paramref name="mask"/> is true (all if null).</summary>
    public static float[] BoxMean(float[] v, bool[]? mask, int W, int H, int r)
    {
        var sum = new double[W * H];
        var cnt = new float[W * H];
        Parallel.For(0, H, y =>
        {
            int row = y * W;
            double s = 0; int c = 0;
            for (int x = -r; x < W; x++)
            {
                int xa = x + r, xr = x - r - 1;
                if (xa < W && (mask == null || mask[row + xa])) { s += v[row + xa]; c++; }
                if (xr >= 0 && (mask == null || mask[row + xr])) { s -= v[row + xr]; c--; }
                if (x >= 0) { sum[row + x] = s; cnt[row + x] = c; }
            }
        });
        var outv = new float[W * H];
        Parallel.For(0, W, x =>
        {
            double s = 0, c = 0;
            for (int y = -r; y < H; y++)
            {
                int ya = y + r, yr = y - r - 1;
                if (ya < H) { s += sum[ya * W + x]; c += cnt[ya * W + x]; }
                if (yr >= 0) { s -= sum[yr * W + x]; c -= cnt[yr * W + x]; }
                if (y >= 0) outv[y * W + x] = c > 0.5 ? (float)(s / c) : 0f;
            }
        });
        return outv;
    }

    /// <summary>
    /// Multi-source shortest-path growth (Dial's bucket queue) over pixels of the same class as the seed. cost[i] (1..250)
    /// is the price of stepping onto pixel i. Pixels no seed reaches stay -1.
    /// </summary>
    public static int[] Grow(int W, int H, byte[] cls, IReadOnlyList<int> seeds, byte[] cost)
    {
        int N = W * H;
        var label = new int[N];
        var dist = new int[N];
        Array.Fill(label, -1);
        Array.Fill(dist, int.MaxValue);
        const int B = 256;
        var buckets = new List<int>[B];
        for (int b = 0; b < B; b++) buckets[b] = new List<int>();
        long pending = 0;
        for (int k = 0; k < seeds.Count; k++)
        {
            int i = seeds[k];
            if (label[i] >= 0) continue;
            label[i] = k; dist[i] = 0;
            buckets[0].Add(i);
            pending++;
        }
        int d = 0;
        while (pending > 0)
        {
            var bucket = buckets[d % B];
            for (int bi = 0; bi < bucket.Count; bi++)
            {
                int i = bucket[bi];
                pending--;
                if (dist[i] != d) continue;
                int x = i % W, y = i / W;
                byte t = cls[i];
                int lab = label[i];
                if (x > 0) Relax(i - 1);
                if (x < W - 1) Relax(i + 1);
                if (y > 0) Relax(i - W);
                if (y < H - 1) Relax(i + W);

                void Relax(int j)
                {
                    if (cls[j] != t) return;
                    int nd = d + cost[j];
                    if (nd >= dist[j]) return;
                    dist[j] = nd;
                    label[j] = lab;
                    buckets[nd % B].Add(j);
                    pending++;
                }
            }
            bucket.Clear();
            d++;
        }
        return label;
    }

    /// <summary>Hilbert-curve index of (x, y) in an n×n square (n a power of two).</summary>
    public static long Hilbert(int n, int x, int y)
    {
        long d = 0;
        for (int s = n / 2; s > 0; s /= 2)
        {
            int rx = (x & s) > 0 ? 1 : 0, ry = (y & s) > 0 ? 1 : 0;
            d += (long)s * s * ((3 * rx) ^ ry);
            if (ry == 0)
            {
                if (rx == 1) { x = s - 1 - x; y = s - 1 - y; }
                (x, y) = (y, x);
            }
        }
        return d;
    }

    /// <summary>
    /// Seeds by systematic sampling of an intensity (expected seeds per pixel) along a Hilbert curve: evenly spread,
    /// denser where the intensity is higher, and exactly round(sum) of them.
    /// </summary>
    public static List<int> SampleSeeds(float[] lambda, int W, int H, Rng rng)
    {
        int n = 1;
        while (n < Math.Max(W, H)) n *= 2;
        var keys = new List<long>();
        for (int i = 0; i < lambda.Length; i++)
            if (lambda[i] > 0) keys.Add(Hilbert(n, i % W, i / W) << 26 | (long)i);
        var arr = keys.ToArray();
        Array.Sort(arr);
        var seeds = new List<int>();
        double acc = 0, next = rng.NextDouble();
        foreach (long k in arr)
        {
            int i = (int)(k & ((1L << 26) - 1));
            acc += lambda[i];
            if (acc >= next)
            {
                seeds.Add(i);
                while (next <= acc) next += 1;
            }
        }
        return seeds;
    }
}
