using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Where a job slot comes from.</summary>
public enum JobOrigin { Land, Building, Population }

/// <summary>
/// Work offered in one province: <see cref="Count"/> thousand jobs for one pop class, each thousand workers
/// producing <see cref="Output"/> gold a month (already multiplied by the goods price for goods jobs) at a normal
/// harvest and food price.
/// </summary>
/// <param name="Source">Label for tooltips ("Fields", "Wool", "Marketplace").</param>
/// <param name="OriginId">Terrain id, building id or population job name.</param>
/// <param name="Food">Rations each worker grows in a normal year (0 for work that is not food). Food jobs follow the
/// harvest and are valued at the local food price (<see cref="Simulation.FoodValue"/>).</param>
/// <param name="Weather">How much the job's food follows the weather, 0..1.</param>
/// <param name="Good">Markets: the market good the slot makes (-1: none), valued at its market price (Markets.cs).</param>
/// <param name="Trade">Markets: the job's input and the trade its workers carry, or null.</param>
public readonly record struct JobSlot(string Source, int Class, double Count, double Output, JobOrigin Origin, string OriginId,
    double Food = 0, double Weather = 0, int Good = -1, JobTrade? Trade = null);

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
    /// <summary>Wages (Wages.cs): thousands of land job slots and of workers in them, and the land factor the subsistence fill used.</summary>
    public double LandSlots, LandFilled;
    internal double FillFactor = 1, Demand = 1;
    /// <summary>Settlement: the ration the subsistence fill grows for, against the normal (0: settlement off).</summary>
    public double FoodTarget { get; internal set; }
    /// <summary>Wages: the land factor, cached for the land kept it was computed with (NaN: not yet).</summary>
    internal double Factor = 1, FactorKept = double.NaN;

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
        Math.Clamp(Map.AreaUnits(p) / Map.MeanLandArea, D.AreaFactorMin, D.AreaFactorMax);

    /// <summary>
    /// The province's jobs and who fills them. Cached per province; the cache checks itself against the current
    /// pops (by class) and buildings, so it is always the same as a fresh computation.
    /// </summary>
    public ProvinceJobs Jobs(int p)
    {
        var cache = jobCache ??= new ProvinceJobs?[State.Provinces.Length];
        var ps = State.Provinces[p];
        var j = cache[p];
        if (j != null && IsCurrent(j, ps, p)) return j;
        // Always build a fresh object and publish it when complete, so a reader never sees a half-built one.
        j = new ProvinceJobs(Data.PopClasses.Count);
        Match(p, j, null);
        cache[p] = j;
        return j;
    }

    bool IsCurrent(ProvinceJobs j, ProvinceState ps, int p)
    {
        if (j.BuildingsSnapshot.Length != ps.Buildings.Count) return false;
        if (j.FillFactor != FillFactor(p) || j.Demand != DemandOf(p)) return false; // wages: the subsistence fill or demand moved
        if (j.FoodTarget != SettlementFoodTarget(p)) return false; // settlement: the households' food target moved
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
        j.Demand = DemandOf(p); // wages: the commons buy more crafts and services as they grow richer (Wages.cs)
        foreach (var pj in D.PopulationJobs)
            if (pj.PerPop * pop > 0)
                slots[n++] = new JobSlot(pj.Name, pj.ClassIndex, pj.PerPop * pop * (Data.PopClasses[pj.ClassIndex].PaysRent ? j.Demand : 1),
                    pj.Output, JobOrigin.Population, pj.Name, Trade: pj.Trade);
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
        // 0. Subsistence first (Harvest.cs): before anyone takes better-paid work, enough of each class's people work
        //    its food jobs to feed the province at the normal ration, as far as there are food jobs.
        // Wages (Wages.cs): with more land per hand, fewer hands grow the bread (last month's land factor), with a margin
        // for seed, fodder, ale and bad years, and the rest go to other land work (pasture, goods) before more grain.
        bool wages = WagesOn;
        j.FillFactor = FillFactor(p);
        j.FoodTarget = SettlementFoodTarget(p); // settlement (Settlement.cs)
        double foodCount = 0, foodRations = 0;
        for (int s = 0; s < n; s++)
            if (slots[s].Food > 0)
            {
                foodCount += slots[s].Count;
                foodRations += slots[s].Count * slots[s].Food * (slots[s].Origin == JobOrigin.Land ? j.FillFactor : 1);
            }
        if (wages) SubsistenceFill(j, open, left, pop); // wages: the rations, most food a hand first (Wages.cs)
        else if (foodRations > 0)
        {
            double farmers = pop * D.FoodNormalRation / (foodRations / foodCount);
            for (int c = 0; c < nc && farmers > 1e-12; c++) Fill(j, open, left, c, c, ref farmers);
        }
        // 1. Every class fills its own jobs, best first.
        for (int c = 0; c < nc; c++) Fill(j, open, left, c, c, wages);
        // 2. Those still without work take what is left of their fallback class's jobs.
        for (int c = 0; c < nc; c++)
        {
            int f = Data.PopClasses[c].FallbackIndex;
            if (f >= 0) Fill(j, open, left, c, f, wages);
        }
        j.Filled = new double[n];
        for (int s = 0; s < n; s++)
        {
            j.Filled[s] = slots[s].Count - open[s];
            if (slots[s].Origin != JobOrigin.Land) continue;
            j.LandSlots += slots[s].Count;
            j.LandFilled += j.Filled[s];
        }
    }

    static void AddSlot(JobSlot[] slots, ref int n, JobDef jd, double count, JobOrigin origin, string originId, string defaultName, GoodsDef? goods)
    {
        if (count <= 0) return;
        double output = jd.Goods ? jd.Output * (goods?.Price ?? 0) : jd.Output;
        double food = jd.Goods ? goods?.Food ?? 0 : jd.Food;
        double weather = food <= 0 ? 0 : jd.Goods ? goods?.Weather ?? 0 : jd.Weather;
        int good = jd.Goods ? goods?.TradeIndex ?? -1 : jd.Trade?.Good ?? -1; // markets: what the slot sells (Markets.cs)
        slots[n++] = new JobSlot(jd.Name ?? defaultName, jd.ClassIndex, count, output, origin, originId, food, weather, good, jd.Trade);
    }

    static void Fill(ProvinceJobs j, Span<double> open, Span<double> left, int workerClass, int jobClass, bool foodLast = false)
    {
        double unlimited = double.PositiveInfinity;
        if (!foodLast) { Fill(j, open, left, workerClass, jobClass, ref unlimited, foodOnly: false); return; }
        // Wages: food beyond the subsistence fill only after every other job of the class.
        Fill(j, open, left, workerClass, jobClass, ref unlimited, foodOnly: false, skipFood: true);
        Fill(j, open, left, workerClass, jobClass, ref unlimited, foodOnly: false);
    }

    /// <summary>Fills food jobs only, best first, up to <paramref name="limit"/> workers (reduced by those taken).</summary>
    static void Fill(ProvinceJobs j, Span<double> open, Span<double> left, int workerClass, int jobClass, ref double limit) =>
        Fill(j, open, left, workerClass, jobClass, ref limit, foodOnly: true);

    static void Fill(ProvinceJobs j, Span<double> open, Span<double> left, int workerClass, int jobClass, ref double limit, bool foodOnly, bool skipFood = false)
    {
        for (int s = 0; s < j.Slots.Length && left[workerClass] > 0 && limit > 0; s++)
        {
            if (j.Slots[s].Class != jobClass || open[s] <= 0 || (foodOnly && j.Slots[s].Food <= 0) || (skipFood && j.Slots[s].Food > 0)) continue;
            double take = Math.Min(Math.Min(open[s], left[workerClass]), limit);
            open[s] -= take;
            left[workerClass] -= take;
            limit -= take;
            j.Employed[workerClass] += take;
            if (workerClass != jobClass) j.InFallback[workerClass] += take;
            // One entry per slot and class, even when a slot fills in two steps.
            int k = j.Fills.Count - 1;
            while (k >= 0 && (j.Fills[k].Slot != s || j.Fills[k].Class != workerClass)) k--;
            if (k >= 0) j.Fills[k] = j.Fills[k] with { Workers = j.Fills[k].Workers + take };
            else j.Fills.Add(new JobFill(s, workerClass, take));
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

    /// <summary>Gold produced each month in each slot, before production efficiency (food at this year's harvest and price).</summary>
    public double[] SlotOutput(int p, ProvinceJobs j)
    {
        var sat = ClassSatisfactionFactors(p);
        var v = new double[j.Slots.Length];
        double lf = LandFactorOf(p, j); // wages: more output per hand where land is plentiful
        foreach (var f in j.Fills) v[f.Slot] += f.Workers * SlotValue(p, j.Slots[f.Slot], lf) * OutputSat(p, j.Slots[f.Slot], sat[f.Class]); // production: land output without satisfaction or efficiency
        return v;
    }

    /// <summary>Gold a month per thousand workers in a slot now: food jobs follow the harvest and the local food price.</summary>
    double SlotValue(int p, in JobSlot slot, double landFactor = 1) => (slot.Food > 0 ? slot.Output * FoodValue(p, slot.Weather)
        : slot.Good < 0 && slot.Origin == JobOrigin.Building && MoneyOn && slot.OriginId == D.MineBuilding ? MineSlotValue(p, slot) // money: ore left (MoneyMines.cs)
        : MarketsOn ? MarketSlotValue(p, slot) : slot.Output) // markets: market prices, less carriage and inputs (Markets.cs)
        * (slot.Origin == JobOrigin.Land ? landFactor * HerdGoodsFactor(p, slot) : 1) // wages: land output per hand (Wages.cs); production P5a: the herd's goods (ProductionHerds.cs)
        * TechniqueJobFactor(p, slot); // know-how (Technique.cs)

    /// <summary>Value of everything the province's workers produce in a month, in gold at fixed prices.</summary>
    public double ProvinceOutput(int p, Breakdown? b = null) => Output(p, Jobs(p), null, b);

    double Output(int p, ProvinceJobs j, BuildingDef? extra, Breakdown? b)
    {
        Span<double> satFactor = stackalloc double[j.ClassSize.Length];
        SatisfactionFactors(p, satFactor);
        double total = 0, lf = LandFactorOf(p, j);
        foreach (var f in j.Fills) total += f.Workers * SlotValue(p, j.Slots[f.Slot], lf) * OutputSat(p, j.Slots[f.Slot], satFactor[f.Class]); // production: land output without satisfaction or efficiency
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
            if (lf != 1) b.Note($"Land work ×{Breakdown.Num(lf, 2)} per hand: {Breakdown.Num(LandPerHand(p), 2)} hands per holding (Wages)");
            TechniqueOutputNotes(p, j, b);
            var ps = State.Provinces[p];
            foreach (var slot in j.Slots)
                if (slot.Food > 0)
                {
                    b.Note($"Food is worth its harvest ({Breakdown.Num(ps.HarvestFactor * 100, 0)}% of normal) × the local price " +
                           $"(×{Breakdown.Num(ps.FoodPrice, 2)})");
                    break;
                }
        }
        if (MarketsOn) total += MarketTradeOutput(p, b); // markets: merchants' margins in a market town (Markets.cs)
        double eff = ProvinceMod(p, ModKeys.ProductionEfficiency, b);
        double waste = DevastationOutputFactor(p) - 1; // campaigning: stripped and burned land
        if (waste < 0)
        {
            eff += waste;
            b?.Pct($"Devastation {Breakdown.Num(Devastation(p) * 100, 0)}%", waste);
        }
        if (extra != null && extra.Modifiers.TryGetValue(ModKeys.ProductionEfficiency, out var more) && more != 0)
        {
            eff += more;
            b?.Pct(extra.Name, more);
        }
        return Math.Max(0, total * (1 + eff));
    }

    /// <summary>
    /// The share of a province's output that reaches the crown. This is the only place that decides the crown's
    /// take; the realm decides it (Simulation.Split in RealmGrip.cs): rent and taxes times grip on crown land, the
    /// owed share of a lord's take times its compliance on a lord's land (docs/design/realm.md).
    /// </summary>
    public double CrownShare(int p, Breakdown? b = null) => CrownShare(p, null, b);

    double CrownShare(int p, BuildingDef? extra, Breakdown? b) => RealmCrownShare(p, extra, b);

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
