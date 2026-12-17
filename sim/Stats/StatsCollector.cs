using System.Diagnostics;

namespace Sim.Stats;

// Read-only statistics collected while a game runs, for the plausibility harness (docs/plausibility.md).
//
// Rules for collectors:
// - Never change the state, never draw from the simulation's RNG, never call Execute. Calling the simulation's
//   public getters is fine: their caches (jobs, owned provinces, war matrix, ruler modifiers) always give the same
//   result as a fresh computation, so filling them early changes nothing. The test
//   StatsTests.CollectorsDoNotChangeTheStateHash checks this for every collector in StatsCollectors.Default.
// - Be cheap: sample monthly or yearly. Daily and per-section hooks are opt-in and must do very little.
// - Be defensive: a collector should keep working when other systems are added, and report a metric as
//   "not measured" (with the reason) rather than a misleading number when what it measures does not exist yet.

/// <summary>Settings for collectors, from the "settings" object of the files in data/plausibility/.</summary>
public sealed class StatsSettings
{
    /// <summary>Pop classes that count as urban (the research's urban share).</summary>
    public List<string> UrbanClasses = new() { "burghers" };
    /// <summary>Pop classes that count as landowners.</summary>
    public List<string> LandownerClasses = new() { "nobles" };
    /// <summary>Sector of all land jobs (terrain land_jobs).</summary>
    public string LandSector = "agriculture";
    /// <summary>Sector of other jobs, by job name (as shown in tooltips) or building id. Unknown jobs count as "unclassified".</summary>
    public Dictionary<string, string> JobSectors = new();
    /// <summary>Sector that counts as farming for the share of workers outside it.</summary>
    public string FarmSector = "agriculture";
    /// <summary>Months between samples of the province economy (a full pass over all provinces).</summary>
    public int EconomySampleMonths = 12;
}

/// <summary>What the observer knows about the run, for collectors that report on the run itself (performance).</summary>
public sealed class StatsContext
{
    public StatsSettings Settings = new();
    public int StartDay;
    /// <summary>Wall-clock ticks (Stopwatch) spent in the simulation and in the collectors.</summary>
    public long WallTicks, OverheadTicks;
    /// <summary>Bytes allocated on the simulation's thread during the run, and by the collectors themselves.</summary>
    public long AllocatedBytes, CollectorAllocatedBytes;
    /// <summary>Garbage collections during the run (process-wide: includes other seeds running in parallel).</summary>
    public int[] Collections = new int[3];
    public int Days;
    public bool Parallel;
    /// <summary>The result being filled: collectors add series points to it as they sample.</summary>
    public StatsResult Result = new();
    /// <summary>All collectors of the run (each records its own time in <see cref="StatsCollector.Ticks"/>).</summary>
    public IReadOnlyList<StatsCollector> Collectors = Array.Empty<StatsCollector>();
}

/// <summary>One measured value. <see cref="Value"/> is null for "no data"; <see cref="NotMeasured"/> marks a known gap.</summary>
public sealed class MetricValue
{
    public double? Value;
    public string? Note;
    public bool NotMeasured;
}

/// <summary>Everything collected in one run: scalar metrics by id and yearly series.</summary>
public sealed class StatsResult
{
    public ulong Seed;
    public int Years, Days;
    public string StateHash = "";
    public readonly SortedDictionary<string, MetricValue> Metrics = new(StringComparer.Ordinal);
    /// <summary>Series by id, then year → value (sampled at the start of each year).</summary>
    public readonly SortedDictionary<string, SortedDictionary<int, double>> Series = new(StringComparer.Ordinal);

    /// <summary>Reports a metric (null = the collector measures it but had nothing to measure in this run).</summary>
    public void Set(string id, double? value, string? note = null)
    {
        if (value is double v && (double.IsNaN(v) || double.IsInfinity(v))) value = null;
        Metrics[id] = new MetricValue { Value = value, Note = note };
    }

    /// <summary>Reports that a metric cannot be measured in this build, and why.</summary>
    public void NotMeasured(string id, string reason) => Metrics[id] = new MetricValue { NotMeasured = true, Note = reason };

    public void Point(string series, int year, double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value)) return;
        if (!Series.TryGetValue(series, out var s)) Series[series] = s = new SortedDictionary<int, double>();
        s[year] = value;
    }

    public double? Get(string id) => Metrics.TryGetValue(id, out var m) ? m.Value : null;
}

/// <summary>
/// Base class of a read-only statistics collector. The observer calls <see cref="Start"/> before the first tick,
/// then <see cref="Month"/> after each tick that is the first of a month (after the simulation's monthly update),
/// <see cref="Year"/> after each tick that is the first of a year (after <see cref="Month"/>), and
/// <see cref="Finish"/> at the end. <see cref="Day"/> (after every tick) and <see cref="Section"/> (after every
/// profiled section of a tick, through <see cref="Simulation.Profiler"/>) are opt-in.
/// </summary>
public abstract class StatsCollector
{
    protected StatsContext Ctx = new();
    public void Bind(StatsContext ctx) => Ctx = ctx;
    /// <summary>Wall-clock ticks (Stopwatch) spent in this collector's hooks.</summary>
    public long Ticks;

    public virtual bool WantsDays => false;
    public virtual bool WantsSections => false;

    public virtual void Start(Simulation sim) { }
    public virtual void Day(Simulation sim) { }
    public virtual void Section(Simulation sim, string section, double ms) { }
    public virtual void Month(Simulation sim) { }
    public virtual void Year(Simulation sim) { }
    public abstract void Finish(Simulation sim, StatsResult r);

    /// <summary>Adds a point to a yearly series (shown by decade in the report).</summary>
    protected void Point(string series, int year, double value) => Ctx.Result.Point(series, year, value);

    /// <summary>a / b, or NaN when b is not positive: a point with no data, which the report and the CSV leave empty.
    /// (The characters' summary, Characters.cs, has RatioOrZero, which gives 0 there.)</summary>
    protected static double Ratio(double a, double b) => b > 0 ? a / b : double.NaN;
}

/// <summary>
/// Attaches collectors to one simulation. The caller runs the ticks: <c>sim.Tick(); observer.AfterTick();</c>.
/// Each seed gets its own simulation, observer and collectors, so seeds can run on parallel threads.
/// </summary>
public sealed class StatsObserver
{
    readonly Simulation sim;
    readonly StatsCollector[] all, daily, sections;
    readonly StatsContext ctx;
    Action<string, double>? previousProfiler;
    long startTimestamp, startAllocated;
    readonly int[] startCollections = new int[3];
    bool running;

    public StatsContext Context => ctx;

    public StatsObserver(Simulation sim, IEnumerable<StatsCollector> collectors, StatsSettings? settings = null, bool parallel = false)
    {
        this.sim = sim;
        ctx = new StatsContext { Settings = settings ?? new StatsSettings(), StartDay = sim.State.Day, Parallel = parallel };
        all = collectors.ToArray();
        ctx.Collectors = all;
        foreach (var c in all) c.Bind(ctx);
        daily = all.Where(c => c.WantsDays).ToArray();
        sections = all.Where(c => c.WantsSections).ToArray();
    }

    public void Begin()
    {
        if (running) throw new InvalidOperationException("Observer already running");
        running = true;
        for (int g = 0; g < 3; g++) startCollections[g] = GC.CollectionCount(g);
        startAllocated = GC.GetAllocatedBytesForCurrentThread();
        startTimestamp = Stopwatch.GetTimestamp();
        long t0 = startTimestamp, a0 = startAllocated;
        foreach (var c in all)
        {
            long t = Stopwatch.GetTimestamp();
            c.Start(sim);
            c.Ticks += Stopwatch.GetTimestamp() - t;
        }
        Overhead(t0, a0);
        if (sections.Length > 0)
        {
            previousProfiler = sim.Profiler;
            var prev = previousProfiler;
            sim.Profiler = prev == null ? OnSection : (name, ms) => { prev(name, ms); OnSection(name, ms); };
        }
    }

    void OnSection(string name, double ms)
    {
        long t0 = Stopwatch.GetTimestamp(), a0 = GC.GetAllocatedBytesForCurrentThread();
        foreach (var c in sections)
        {
            long t = Stopwatch.GetTimestamp();
            c.Section(sim, name, ms);
            c.Ticks += Stopwatch.GetTimestamp() - t;
        }
        Overhead(t0, a0);
    }

    /// <summary>Call after every <see cref="Simulation.Tick"/>.</summary>
    public void AfterTick()
    {
        long t0 = Stopwatch.GetTimestamp(), a0 = GC.GetAllocatedBytesForCurrentThread();
        ctx.Days++;
        foreach (var c in daily)
        {
            long t = Stopwatch.GetTimestamp();
            c.Day(sim);
            c.Ticks += Stopwatch.GetTimestamp() - t;
        }
        var date = sim.Date;
        if (date.IsFirstOfMonth)
            foreach (var c in all)
            {
                long t = Stopwatch.GetTimestamp();
                c.Month(sim);
                if (date.IsFirstOfYear) c.Year(sim);
                c.Ticks += Stopwatch.GetTimestamp() - t;
            }
        Overhead(t0, a0);
    }

    void Overhead(long t0, long a0)
    {
        ctx.OverheadTicks += Stopwatch.GetTimestamp() - t0;
        ctx.CollectorAllocatedBytes += GC.GetAllocatedBytesForCurrentThread() - a0;
    }

    /// <summary>Stops observing (restores the profiler hook) and lets every collector report.</summary>
    public StatsResult End(ulong seed = 0)
    {
        ctx.WallTicks = Stopwatch.GetTimestamp() - startTimestamp;
        ctx.AllocatedBytes = GC.GetAllocatedBytesForCurrentThread() - startAllocated;
        for (int g = 0; g < 3; g++) ctx.Collections[g] = GC.CollectionCount(g) - startCollections[g];
        if (sections.Length > 0) sim.Profiler = previousProfiler;
        running = false;
        var r = ctx.Result;
        r.Seed = seed;
        r.Days = ctx.Days;
        r.Years = ctx.Days / 365;
        foreach (var c in all) c.Finish(sim, r);
        r.StateHash = SaveGame.StateHash(sim.State);
        return r;
    }

    /// <summary>Runs a simulation for a number of days with the given collectors and returns what they measured.</summary>
    public static StatsResult Run(Simulation sim, int days, IEnumerable<StatsCollector> collectors, StatsSettings? settings = null,
                                  ulong seed = 0, bool parallel = false, Action<int>? onYear = null)
    {
        var obs = new StatsObserver(sim, collectors, settings, parallel);
        obs.Begin();
        for (int i = 0; i < days; i++)
        {
            sim.Tick();
            obs.AfterTick();
            if (onYear != null && sim.Date.IsFirstOfYear) onYear(sim.Date.Year);
        }
        return obs.End(seed);
    }
}

/// <summary>The collectors the harness runs. Add a new collector here (one line) and its targets in data/plausibility/.</summary>
public static class StatsCollectors
{
    public static List<StatsCollector> Default() => new()
    {
        new EconomyCollector(),
        new PopulationCollector(),
        new CharacterCollector(),
        new WarCollector(),
        new DiseaseCollector(),
        new HarvestCollector(),
        new ClimateCollector(),
        new CampaignCollector(),
        new PostPlagueCollector(),
        new FinanceCollector(),
        new MarketsCollector(),
        new SeaCollector(),
        new MoneyCollector(),
        new RealmCollector(),
        new StructuresCollector(),
        new ArmiesCollector(),
        new AssembliesCollector(),
        new WagesCollector(),
        new SettlementCollector(), // settlement (Settlement.cs)
        new WealthCollector(), // wealth W1 (Wealth.cs)
        new ProductionCollector(), // production (Production.cs)
        new GrainCollector(), // production, part 2: the price of grain (GrainCollector.cs)
        new FamilyCollector(), // family (Family.cs)
        new SuccessionCollector(),
        new TiesCollector(), // ties between rulers (Ties.cs)
        new LineageCollector(), // lineage succession (Lineage.cs)
        new PerformanceCollector(),
    };
}
