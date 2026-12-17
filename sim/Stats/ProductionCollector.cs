namespace Sim.Stats;

/// <summary>
/// Production, stage P1 (docs/design/production.md §11; data/plausibility/56_production.json): once a year, the crop
/// classes in a normal year by system (area, gross, days worked, fallow), and from the start the crop function's response
/// to doubled days on each system's own classes; set against the great pandemic as <see cref="SettlementCollector"/>.
/// </summary>
public sealed class ProductionCollector : StatsCollector
{
    static readonly string[] Ids =
    {
        "prod.dry_level", "prod.dry_level_practices", "prod.fallow", "prod.rice_level", "prod.wheat_zone_ceiling", "prod.days_dry",
        "prod.days_rice", "prod.rice_day_against_dry", "prod.double_dry", "prod.double_rice", "prod.yield_after_plague",
    };

    const string Dry = "dry_grain_northwest", Rice = "wet_rice_one_crop", Double = "wet_rice_double", Continental = "dry_grain_continental";

    /// <summary>A year's sums for one system: area, gross, labour-days, area × fallow, hands.</summary>
    sealed class Sums { public double Area, Gross, Days, Fallow, Hands; }

    readonly PandemicClock clock = new();
    readonly SortedDictionary<int, Dictionary<string, Sums>> years = new();
    double? doubleDry, doubleRice;

    public override void Start(Simulation sim)
    {
        clock.Start(sim);
        if (!sim.ProductionCropsOn) return;
        Sample(sim);
        doubleDry = Doubled(sim, Dry);
        doubleRice = Doubled(sim, Rice) ?? Doubled(sim, Double);
    }

    public override void Month(Simulation sim) => clock.Check(sim);

    public override void Year(Simulation sim)
    {
        if (sim.ProductionCropsOn) Sample(sim);
    }

    void Sample(Simulation sim)
    {
        var y = new Dictionary<string, Sums>();
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            foreach (var c in sim.CropClasses(p))
            {
                if (!y.TryGetValue(c.System.Id, out var s)) y[c.System.Id] = s = new Sums();
                s.Area += c.Area; s.Gross += c.Gross; s.Days += c.LabourDays; s.Fallow += c.Area * c.System.Fallow; s.Hands += c.Hands;
            }
        }
        years[sim.Date.Year] = y;
        if (y.TryGetValue(Dry, out var d) && d.Area > 0) Point("prod.dry_yield", sim.Date.Year, d.Gross / d.Area);
    }

    /// <summary>Gross of the system's classes with their days doubled against as they are, where they are worked at
    /// least at custom's half and at most at half the ceiling (the response on full land).</summary>
    static double? Doubled(Simulation sim, string id)
    {
        double before = 0, after = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            foreach (var c in sim.CropClasses(p))
            {
                if (c.System.Id != id || c.Gross <= 0 || c.U < 0.5 || 2 * c.U > c.Ceiling) continue;
                var twice = new CropClass
                {
                    Water = c.Water, System = c.System, Area = c.Area, Worth = c.Worth, Sown = c.Sown, Level = c.Level, Climate = c.Climate,
                    Soil = c.Soil, Technique = c.Technique, Weather = c.Weather, Hands = 2 * c.Hands, LabourDays = 2 * c.LabourDays,
                };
                Simulation.EvaluateCrop(twice);
                before += c.Gross;
                after += twice.Gross;
            }
        }
        return before > 0 ? after / before : null;
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        if (!sim.ProductionCropsOn)
        {
            foreach (var id in Ids) r.NotMeasured(id, "production_crops is off");
            return;
        }
        int startYear = years.Keys.Min();
        int arrival = clock.Day >= 0 ? new Date(clock.Day).Year : int.MaxValue;
        // Before the pandemic: the start to its arrival (at most the first ten years).
        IEnumerable<Dictionary<string, Sums>> Before() => years.Where(kv => kv.Key < Math.Min(arrival, startYear + 10)).Select(kv => kv.Value);
        double? Ratio(IEnumerable<Dictionary<string, Sums>> ys, string id, Func<Sums, double> num, Func<Sums, double> den)
        {
            double a = 0, b = 0;
            foreach (var y in ys) if (y.TryGetValue(id, out var s)) { a += num(s); b += den(s); }
            return b > 0 ? a / b : null;
        }
        string Absent(string id) => $"no {id} land on this map";
        void SetOr(string row, double? v, string id, string note)
        {
            if (v == null) r.NotMeasured(row, Absent(id));
            else r.Set(row, v, note);
        }
        var before = Before().ToList();
        string span = $"{before.Count} yearly samples from {startYear}";
        SetOr("prod.dry_level", Ratio(before, Dry, s => s.Gross, s => s.Area), Dry, $"gross over arable, {span}");
        r.NotMeasured("prod.dry_level_practices", "stage P1 reads know-how's factor on the land's jobs, and no run reaches the 1690s' practices");
        SetOr("prod.fallow", Ratio(before.Take(1), Dry, s => s.Fallow, s => s.Area), Dry, "the system's fallow over its arable in 1337");
        SetOr("prod.rice_level", Ratio(before, Double, s => s.Gross, s => s.Area), Double, $"gross over paddy, {span}");
        SetOr("prod.wheat_zone_ceiling", Ratio(before, Continental, s => s.Gross, s => s.Area), Continental, $"gross over arable, {span}");
        SetOr("prod.days_dry", Ratio(before.Take(1), Dry, s => s.Days, s => s.Area), Dry, "labour-days over arable in 1337");
        SetOr("prod.days_rice", Ratio(before.Take(1), Rice, s => s.Days, s => s.Area), Rice, "labour-days over paddy in 1337");
        double? riceDay = Ratio(before.Take(1), Rice, s => s.Gross, s => s.Days), dryDay = Ratio(before.Take(1), Dry, s => s.Gross, s => s.Days);
        if (riceDay == null || dryDay == null) r.NotMeasured("prod.rice_day_against_dry", "the map lacks wet rice or north-west dry grain");
        else r.Set("prod.rice_day_against_dry", riceDay / dryDay, $"gross a labour-day in 1337: rice {riceDay:F3}, dry grain {dryDay:F3}");
        SetOr("prod.double_dry", doubleDry, Dry, "gross with the days doubled against as they are, classes worked at 0.5 of custom or more in 1337");
        SetOr("prod.double_rice", doubleRice, Rice, "as for dry grain, on wet rice's classes in 1337");
        if (arrival == int.MaxValue) { r.Set("prod.yield_after_plague", null, "the pandemic never took hold in this run"); return; }
        var after = years.Where(kv => kv.Key - arrival >= 25 && kv.Key - arrival <= 35).Select(kv => kv.Value).ToList();
        double? yb = Ratio(before, Dry, s => s.Gross, s => s.Area), ya = Ratio(after, Dry, s => s.Gross, s => s.Area);
        double? hb = Ratio(before, Dry, s => s.Hands, s => s.Area), ha = Ratio(after, Dry, s => s.Hands, s => s.Area);
        if (yb == null || after.Count < 3) r.Set("prod.yield_after_plague", null, $"run ends before {arrival + 35} or no {Dry} land");
        else r.Set("prod.yield_after_plague", ya / yb, $"{after.Count} yearly samples {arrival + 25}–{arrival + 35}; hands a hectare ×{(hb > 0 ? ha / hb : 0):F2}");
    }
}
