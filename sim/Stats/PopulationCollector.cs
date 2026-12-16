namespace Sim.Stats;

/// <summary>Population by class, sampled at the start and on every first of January: growth per decade, class shares.</summary>
public sealed class PopulationCollector : StatsCollector
{
    double[] start = Array.Empty<double>();
    double[] last = Array.Empty<double>();
    double startTotal, lastTotal, firstDecadeTotal = double.NaN;
    int startYear, lastYear;
    string[] classIds = Array.Empty<string>();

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
        if (lastYear - startYear == 10) firstDecadeTotal = lastTotal;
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
        r.Set("pop.growth_first_decade", double.IsNaN(firstDecadeTotal) ? null : PerDecade(startTotal, firstDecadeTotal, 10),
            double.IsNaN(firstDecadeTotal) ? "run shorter than ten years" : null);
        for (int c = 0; c < classIds.Length; c++)
        {
            r.Set($"pop.growth_per_decade.{classIds[c]}", PerDecade(start[c], last[c], years));
            r.Set($"pop.share.{classIds[c]}", Ratio(last[c], lastTotal), "at the end of the run");
        }
    }
}
