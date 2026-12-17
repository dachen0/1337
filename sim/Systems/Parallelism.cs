namespace Sim;

/// <summary>
/// Parallel passes that leave the results exactly as a sequential pass gives them (docs/reviews/performance_globe.md).
/// The rules every caller keeps:
///   - the body of a parallel loop reads shared state and writes only its own item's slot (an array cell by index, an
///     object only it owns); it never draws from a shared random stream, never fills a lazy cache shared with others
///     (fill those before the loop), never executes a command or posts a message;
///   - whatever combines the items (a sum, a choice of the best) is done afterwards, sequentially, in index order, so
///     the floating-point sums add the same terms in the same order as before;
///   - the number of threads changes only the speed: 1 runs the same bodies in a plain loop.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>
    /// Most threads a parallel pass may use: <c>P1337_THREADS</c> if set, else every core. 1 runs every pass in a plain
    /// loop. The results never depend on it (the determinism tests run at 1 and at many).
    /// </summary>
    public static int MaxThreads = DefaultThreads();

    static int DefaultThreads() =>
        int.TryParse(Environment.GetEnvironmentVariable("P1337_THREADS"), out int t) && t > 0 ? t : Environment.ProcessorCount;

    /// <summary>
    /// Runs <paramref name="body"/> for 0..n-1, in parallel when there are threads and items enough
    /// (<paramref name="minItems"/>: below it the overhead outweighs the gain). See the rules above.
    /// </summary>
    internal static void ParallelFor(int n, Action<int> body, int minItems = 64)
    {
        if (MaxThreads <= 1 || n < minItems)
        {
            for (int i = 0; i < n; i++) body(i);
            return;
        }
        Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = MaxThreads }, body);
    }

    /// <summary>
    /// As <see cref="ParallelFor"/>, but in contiguous chunks of indices (one delegate call per chunk): for loops whose
    /// items are too cheap to be handed out one at a time.
    /// </summary>
    internal static void ParallelChunks(int n, Action<int, int> chunk, int minItems = 1024)
    {
        if (MaxThreads <= 1 || n < minItems)
        {
            chunk(0, n);
            return;
        }
        int chunks = Math.Min(n, MaxThreads * 4);
        Parallel.For(0, chunks, new ParallelOptions { MaxDegreeOfParallelism = MaxThreads }, k =>
        {
            int lo = (int)((long)n * k / chunks), hi = (int)((long)n * (k + 1) / chunks);
            chunk(lo, hi);
        });
    }
}
