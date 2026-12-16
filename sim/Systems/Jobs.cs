using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Where a job slot comes from.</summary>
public enum JobOrigin { Land, Building, Population }

/// <summary>
/// Work offered in one province: <see cref="Count"/> thousand jobs for one pop class, each thousand workers
/// producing <see cref="Output"/> gold a month (already multiplied by the goods price for goods jobs).
/// </summary>
/// <param name="Source">Label for tooltips ("Fields", "Wool", "Marketplace").</param>
/// <param name="OriginId">Terrain id, building id or population job name.</param>
public readonly record struct JobSlot(string Source, int Class, double Count, double Output, JobOrigin Origin, string OriginId);

/// <summary>Workers of one class filling (part of) one slot.</summary>
public readonly record struct JobFill(int Slot, int Class, double Workers);

/// <summary>
/// How a province's pops are matched to its jobs. Derived from the state (pops by class, buildings, static data)
/// and never saved: <see cref="Simulation.Jobs"/> rebuilds it whenever those change.
/// </summary>
public sealed class ProvinceJobs
{
    /// <summary>Best-paying first (ties in the order land, buildings, population).</summary>
    public JobSlot[] Slots = Array.Empty<JobSlot>();
    /// <summary>Thousands of workers in each slot.</summary>
    public double[] Filled = Array.Empty<double>();
    public readonly List<JobFill> Fills = new(8);
    /// <summary>Per pop class: thousands of pops, how many have work, and how many of those work in their fallback class's jobs.</summary>
    public double[] ClassSize, Employed, InFallback;
    internal string[] BuildingsSnapshot = Array.Empty<string>();

    public ProvinceJobs(int classes)
    {
        ClassSize = new double[classes];
        Employed = new double[classes];
        InFallback = new double[classes];
    }

    /// <summary>Thousands of the class without work (rounding noise below a millionth of a pop counts as none).</summary>
    public double Unemployed(int cls)
    {
        double u = ClassSize[cls] - Employed[cls];
        return u > 1e-9 ? u : 0;
    }

    public double UnemployedShare(int cls) => ClassSize[cls] > 0 ? Unemployed(cls) / ClassSize[cls] : 0;

    public double TotalUnemployed
    {
        get { double u = 0; for (int c = 0; c < ClassSize.Length; c++) u += Unemployed(c); return u; }
    }

    public double TotalSlots
    {
        get { double n = 0; foreach (var s in Slots) n += s.Count; return n; }
    }

    public double TotalFilled
    {
        get { double n = 0; foreach (var f in Filled) n += f; return n; }
    }

    /// <summary>Jobs nobody fills, in thousands.</summary>
    public double Vacant => Math.Max(0, TotalSlots - TotalFilled);
}

/// <summary>What a new building would change in a province, given the workers there now.</summary>
public readonly record struct BuildingEffect(
    double Jobs, double Workers, double NewlyEmployed, double OutputChange, double RevenueChange, double[] WorkersByClass);

/// <summary>Jobs v1 (PLAN.md D5): output comes from filled jobs; the crown takes a share of it.</summary>
public sealed partial class Simulation
{
    ProvinceJobs?[]? jobCache;

    /// <summary>Province size relative to the average land province, clamped; scales pop capacity and land jobs.</summary>
    public double AreaFactor(int p) =>
        Math.Clamp(Map.Provinces[p].Area / Map.MeanLandArea, D.AreaFactorMin, D.AreaFactorMax);

    /// <summary>
    /// The province's jobs and who fills them. Cached per province; the cache checks itself against the current
    /// pops (by class) and buildings, so it is always the same as a fresh computation.
    /// </summary>
    public ProvinceJobs Jobs(int p)
    {
        var cache = jobCache ??= new ProvinceJobs?[State.Provinces.Length];
        var ps = State.Provinces[p];
        var j = cache[p];
        if (j != null && IsCurrent(j, ps)) return j;
        // Always build a fresh object and publish it when complete, so a reader never sees a half-built one.
        j = new ProvinceJobs(Data.PopClasses.Count);
        Match(p, j, null);
        cache[p] = j;
        return j;
    }

    bool IsCurrent(ProvinceJobs j, ProvinceState ps)
    {
        if (j.BuildingsSnapshot.Length != ps.Buildings.Count) return false;
        for (int i = 0; i < ps.Buildings.Count; i++)
            if (!string.Equals(j.BuildingsSnapshot[i], ps.Buildings[i], StringComparison.Ordinal)) return false;
        Span<double> size = stackalloc double[j.ClassSize.Length];
        foreach (var g in ps.Pops) size[g.Class] += g.Size;
        for (int c = 0; c < size.Length; c++)
            if (size[c] != j.ClassSize[c]) return false;
        return true;
    }

    /// <summary>Lists the province's job slots (plus those of <paramref name="extra"/>, if given) and fills them.</summary>
    void Match(int p, ProvinceJobs j, BuildingDef? extra)
    {
        var ps = State.Provinces[p];
        int nc = j.ClassSize.Length;
        foreach (var g in ps.Pops) j.ClassSize[g.Class] += g.Size;
        j.BuildingsSnapshot = ps.Buildings.ToArray();

        var terrain = TerrainOf(p);
        var goods = GoodsOf(p);
        int max = terrain.LandJobs.Count + D.PopulationJobs.Count + (extra?.Jobs.Count ?? 0);
        foreach (var id in ps.Buildings)
            if (Data.Buildings.TryGet(id, out var bd)) max += bd.Jobs.Count;
        var slots = new JobSlot[max];
        int n = 0;
        double area = AreaFactor(p);
        foreach (var jd in terrain.LandJobs)
            AddSlot(slots, ref n, jd, jd.Count * area, JobOrigin.Land, terrain.Id, jd.Goods && goods != null ? goods.Name : terrain.Name, goods);
        foreach (var id in ps.Buildings)
            if (Data.Buildings.TryGet(id, out var bd))
                foreach (var jd in bd.Jobs) AddSlot(slots, ref n, jd, jd.Count, JobOrigin.Building, bd.Id, bd.Name, goods);
        if (extra != null)
            foreach (var jd in extra.Jobs) AddSlot(slots, ref n, jd, jd.Count, JobOrigin.Building, extra.Id, extra.Name, goods);
        double pop = 0;
        for (int c = 0; c < nc; c++) pop += j.ClassSize[c];
        foreach (var pj in D.PopulationJobs)
            if (pj.PerPop * pop > 0)
                slots[n++] = new JobSlot(pj.Name, pj.ClassIndex, pj.PerPop * pop, pj.Output, JobOrigin.Population, pj.Name);
        if (n < slots.Length) Array.Resize(ref slots, n);

        // Best-paying first. A stable insertion sort (there are only a handful of slots): ties keep the listing order.
        for (int i = 1; i < n; i++)
        {
            var x = slots[i];
            int k = i - 1;
            for (; k >= 0 && slots[k].Output < x.Output; k--) slots[k + 1] = slots[k];
            slots[k + 1] = x;
        }
        j.Slots = slots;

        Span<double> open = stackalloc double[n];
        for (int s = 0; s < n; s++) open[s] = slots[s].Count;
        Span<double> left = stackalloc double[nc];
        j.ClassSize.CopyTo(left);
        // 1. Every class fills its own jobs, best first.
        for (int c = 0; c < nc; c++) Fill(j, open, left, c, c);
        // 2. Those still without work take what is left of their fallback class's jobs.
        for (int c = 0; c < nc; c++)
        {
            int f = Data.PopClasses[c].FallbackIndex;
            if (f >= 0) Fill(j, open, left, c, f);
        }
        j.Filled = new double[n];
        for (int s = 0; s < n; s++) j.Filled[s] = slots[s].Count - open[s];
    }

    static void AddSlot(JobSlot[] slots, ref int n, JobDef jd, double count, JobOrigin origin, string originId, string defaultName, GoodsDef? goods)
    {
        if (count <= 0) return;
        double output = jd.Goods ? jd.Output * (goods?.Price ?? 0) : jd.Output;
        slots[n++] = new JobSlot(jd.Name ?? defaultName, jd.ClassIndex, count, output, origin, originId);
    }

    static void Fill(ProvinceJobs j, Span<double> open, Span<double> left, int workerClass, int jobClass)
    {
        for (int s = 0; s < j.Slots.Length && left[workerClass] > 0; s++)
        {
            if (j.Slots[s].Class != jobClass || open[s] <= 0) continue;
            double take = Math.Min(open[s], left[workerClass]);
            open[s] -= take;
            left[workerClass] -= take;
            j.Employed[workerClass] += take;
            if (workerClass != jobClass) j.InFallback[workerClass] += take;
            j.Fills.Add(new JobFill(s, workerClass, take));
        }
    }

    /// <summary>Output per worker scales with satisfaction: <c>output_satisfaction_base</c> + the class's average satisfaction.</summary>
    public double[] ClassSatisfactionFactors(int p)
    {
        var sat = new double[Data.PopClasses.Count];
        SatisfactionFactors(p, sat);
        return sat;
    }

    void SatisfactionFactors(int p, Span<double> sat)
    {
        Span<double> size = stackalloc double[sat.Length];
        sat.Clear();
        foreach (var g in State.Provinces[p].Pops) { sat[g.Class] += g.Satisfaction * g.Size; size[g.Class] += g.Size; }
        for (int c = 0; c < sat.Length; c++) sat[c] = D.OutputSatisfactionBase + (size[c] > 0 ? sat[c] / size[c] : 0);
    }

    /// <summary>Gold produced each month in each slot, before production efficiency.</summary>
    public double[] SlotOutput(int p, ProvinceJobs j)
    {
        var sat = ClassSatisfactionFactors(p);
        var v = new double[j.Slots.Length];
        foreach (var f in j.Fills) v[f.Slot] += f.Workers * j.Slots[f.Slot].Output * sat[f.Class];
        return v;
    }

    /// <summary>Value of everything the province's workers produce in a month, in gold at fixed prices.</summary>
    public double ProvinceOutput(int p, Breakdown? b = null) => Output(p, Jobs(p), null, b);

    double Output(int p, ProvinceJobs j, BuildingDef? extra, Breakdown? b)
    {
        Span<double> satFactor = stackalloc double[j.ClassSize.Length];
        SatisfactionFactors(p, satFactor);
        double total = 0;
        foreach (var f in j.Fills) total += f.Workers * j.Slots[f.Slot].Output * satFactor[f.Class];
        if (b != null)
        {
            var slotOut = SlotOutput(p, j);
            for (int s = 0; s < j.Slots.Length; s++)
            {
                if (j.Filled[s] <= 0) continue;
                var who = new List<string>();
                foreach (var f in j.Fills)
                    if (f.Slot == s) who.Add($"{Breakdown.Num(f.Workers, 1)}k {Data.PopClasses[f.Class].Name.ToLowerInvariant()}");
                b.Base($"{j.Slots[s].Source} ({string.Join(", ", who)})", slotOut[s]);
            }
            var parts = new List<string>();
            for (int c = 0; c < satFactor.Length; c++)
                if (j.Employed[c] > 0) parts.Add($"{Data.PopClasses[c].Name} ×{Breakdown.Num(satFactor[c], 2)}");
            if (parts.Count > 0) b.Note("Output per worker grows with satisfaction: " + string.Join(", ", parts));
        }
        double eff = ProvinceMod(p, ModKeys.ProductionEfficiency, b);
        if (extra != null && extra.Modifiers.TryGetValue(ModKeys.ProductionEfficiency, out var more) && more != 0)
        {
            eff += more;
            b?.Pct(extra.Name, more);
        }
        return Math.Max(0, total * (1 + eff));
    }

    /// <summary>
    /// The share of a province's output that reaches the crown: <c>rent_share</c> on the part of the land that is
    /// crown domain plus <c>tax_share</c>, both times (1 + tax_efficiency). This is the only place that decides the
    /// crown's take; lords, grip, obligation and compliance (PLAN.md §5.2) will replace it.
    /// </summary>
    public double CrownShare(int p, Breakdown? b = null) => CrownShare(p, null, b);

    double CrownShare(int p, BuildingDef? extra, Breakdown? b)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) { b?.Note("No owner"); return 0; }
        if (ps.Controller != ps.Owner) { b?.Note("Occupied: nothing reaches the owner"); return 0; }
        // Rent from the crown's own domain, plus taxes on everything. Until lords exist, the rest of the land's
        // rent goes to nobody in particular.
        double domain = Math.Clamp(D.CrownDomainShare + (State.Countries[ps.Owner].Capital == p ? D.CapitalDomainShare : 0), 0, 1);
        double rent = D.RentShare * domain;
        if (rent > 0) b?.Base($"Rent from crown domain ({Breakdown.Num(domain * 100, 0)}% of the land)", rent);
        b?.Base("Crown taxes", D.TaxShare);
        double eff = ProvinceMod(p, ModKeys.TaxEfficiency, b);
        if (extra != null && extra.Modifiers.TryGetValue(ModKeys.TaxEfficiency, out var more) && more != 0)
        {
            eff += more;
            b?.Pct(extra.Name, more);
        }
        return Math.Clamp((rent + D.TaxShare) * (1 + eff), 0, 1);
    }

    /// <summary>Gold the province gives its owner each month: output × crown share.</summary>
    public double CrownRevenue(int p, Breakdown? b = null)
    {
        double output = ProvinceOutput(p);
        var sb = b == null ? null : new Breakdown();
        double share = CrownShare(p, sb);
        if (b != null)
        {
            b.Base("Output", output);
            b.Note($"× crown share {Breakdown.Num(share * 100, 1)}%");
            foreach (var l in sb!.Lines) b.Note("      " + ShareLine(l));
        }
        return output * share;
    }

    static string ShareLine(Breakdown.Line l) => l.Kind switch
    {
        Breakdown.Kind.Base => $"{l.Label}: {Breakdown.Num(l.Value * 100, 1)}%",
        Breakdown.Kind.Percent => $"{l.Label}: {Breakdown.SignedPct(l.Value)}",
        Breakdown.Kind.Add => $"{l.Label}: {Breakdown.Signed(l.Value * 100, 1)} points",
        _ => l.Label,
    };

    /// <summary>
    /// Expected effect of adding a building to a province with the pops it has now: the jobs it offers, who would
    /// fill them, and the change in output and crown revenue (including the building's own efficiency modifiers).
    /// </summary>
    public BuildingEffect ExpectedEffect(int p, BuildingDef bd)
    {
        var now = Jobs(p);
        var with = new ProvinceJobs(Data.PopClasses.Count);
        Match(p, with, bd);
        double jobs = 0, workers = 0;
        var byClass = new double[Data.PopClasses.Count];
        for (int s = 0; s < with.Slots.Length; s++)
        {
            if (with.Slots[s].Origin != JobOrigin.Building || with.Slots[s].OriginId != bd.Id) continue;
            jobs += with.Slots[s].Count;
            workers += with.Filled[s];
        }
        foreach (var f in with.Fills)
            if (with.Slots[f.Slot].Origin == JobOrigin.Building && with.Slots[f.Slot].OriginId == bd.Id) byClass[f.Class] += f.Workers;
        double employedNow = 0, employedWith = 0;
        for (int c = 0; c < byClass.Length; c++) { employedNow += now.Employed[c]; employedWith += with.Employed[c]; }
        double outNow = Output(p, now, null, null), outWith = Output(p, with, bd, null);
        double revNow = outNow * CrownShare(p, null, null), revWith = outWith * CrownShare(p, bd, null);
        return new BuildingEffect(jobs, workers, employedWith - employedNow, outWith - outNow, revWith - revNow, byClass);
    }
}
