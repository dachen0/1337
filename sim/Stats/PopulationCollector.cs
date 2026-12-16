namespace Sim.Stats;

/// <summary>
/// Population by class, sampled at the start and on every first of January: growth per decade over the run and in
/// three periods of the great pandemic (before it reached its first province, the ten years from then, and after),
/// class shares.
/// </summary>
public sealed class PopulationCollector : StatsCollector
{
    double[] start = Array.Empty<double>();
    double[] last = Array.Empty<double>();
    double startTotal, lastTotal;
    int startYear, lastYear;
    string[] classIds = Array.Empty<string>();
    readonly SortedDictionary<int, double> totals = new();

    public override void Start(Simulation sim)
    {
        classIds = sim.Data.PopClasses.All.Select(c => c.Id).ToArray();
        startYear = lastYear = sim.Date.Year;
        start = ByClass(sim, out startTotal);
        last = start;
        lastTotal = startTotal;
        Record(sim.Date.Year, start, startTotal);
    }

    public override void Year(Simulation sim)
    {
        last = ByClass(sim, out lastTotal);
        lastYear = sim.Date.Year;
        Record(lastYear, last, lastTotal);
    }

    double[] ByClass(Simulation sim, out double total)
    {
        var v = new double[classIds.Length];
        total = 0;
        foreach (var ps in sim.State.Provinces)
            foreach (var g in ps.Pops)
            {
                if (g.Class >= 0 && g.Class < v.Length) v[g.Class] += g.Size;
                total += g.Size;
            }
        return v;
    }

    void Record(int year, double[] byClass, double total)
    {
        totals[year] = total;
        Point("pop.total_millions", year, total / 1000);
        for (int c = 0; c < byClass.Length; c++) Point($"pop.share.{classIds[c]}", year, Ratio(byClass[c], total));
    }

    static double PerDecade(double from, double to, double years) =>
        from > 0 && to > 0 && years > 0 ? Math.Pow(to / from, 10 / years) - 1 : double.NaN;

    public override void Finish(Simulation sim, StatsResult r)
    {
        int years = lastYear - startYear;
        if (years <= 0)
        {
            r.Set("pop.growth_per_decade", null, "run shorter than a year");
            return;
        }
        r.Set("pop.growth_per_decade", PerDecade(startTotal, lastTotal, years), $"{startTotal / 1000:F1}M in {startYear}, {lastTotal / 1000:F1}M in {lastYear}");
        Periods(sim, r);
        for (int c = 0; c < classIds.Length; c++)
        {
            r.Set($"pop.growth_per_decade.{classIds[c]}", PerDecade(start[c], last[c], years));
            r.Set($"pop.share.{classIds[c]}", Ratio(last[c], lastTotal), "at the end of the run");
        }
    }

    /// <summary>
    /// Growth per decade before the great pandemic reached its first province (1 January of the start year to 1 January
    /// of the year it arrived; none for a seed where it came within five years), in the ten years from then, and from
    /// ten years after the arrival to the end (at least five years).
    /// </summary>
    void Periods(Simulation sim, StatsResult r)
    {
        int gp = Pandemic.Index(sim.Data);
        var list = sim.State.Epidemics.Diseases;
        int first = gp >= 0 && gp < list.Count ? list[gp].FirstArrivalDay : -1;
        string M(double v) => $"{v / 1000:F1}M";
        if (first < 0)
        {
            string why = gp < 0 ? "no pandemic disease in the data" : "the pandemic never reached the map";
            r.Set("pop.growth_before_pandemic", PerDecade(startTotal, lastTotal, lastYear - startYear), $"{why}: the whole run");
            r.Set("pop.growth_during_pandemic", null, why);
            r.Set("pop.growth_after_pandemic", null, why);
            return;
        }
        int a = new Date(first).Year;
        if (a - startYear >= 5 && totals.TryGetValue(a, out var atArrival))
            r.Set("pop.growth_before_pandemic", PerDecade(startTotal, atArrival, a - startYear),
                $"{M(startTotal)} in {startYear}, {M(atArrival)} on 1 January {a}; the pandemic reached its first province in {new Date(first).ToShort()}");
        else
            r.Set("pop.growth_before_pandemic", null, $"not measured for this seed: the pandemic reached its first province in {a}, under five years in");
        if (totals.TryGetValue(a, out var p0) && totals.TryGetValue(a + 10, out var p10))
            r.Set("pop.growth_during_pandemic", PerDecade(p0, p10, 10), $"{M(p0)} on 1 January {a}, {M(p10)} in {a + 10}");
        else r.Set("pop.growth_during_pandemic", null, $"the run ends before {a + 10}");
        if (totals.TryGetValue(a + 10, out var q0) && lastYear - (a + 10) >= 5)
            r.Set("pop.growth_after_pandemic", PerDecade(q0, lastTotal, lastYear - (a + 10)), $"{M(q0)} in {a + 10}, {M(lastTotal)} in {lastYear}");
        else r.Set("pop.growth_after_pandemic", null, $"under five years after {a + 10}");
    }
}
