using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Climate over time (docs/design/climate_change.md, docs/research/climate_change.md): the temperature at one place
/// (each land node) against HadCET, eruptions and their harvests, floods, and how bad years are shared in space and
/// time. Each province's harvest is counted in the food year it belongs to (from one harvest_month to the next: the
/// weather and the climate of that year), so a continent's year is measured together even where harvest months
/// differ. Regions are cells of about 950 km (east-west km × 8.5° of latitude), continents cells of about 3,000 km.
/// The yield measures work with the climate off too, for comparison.
/// </summary>
public sealed class ClimateCollector : StatsCollector
{
    const double RegionKm = 950, RegionLat = 8.5, ContinentKm = 3000, ContinentLat = 27;
    const double FailedRegion = 0.8;

    int n, harvestMonth, year = -1, regionCols, regions, contCols, continents;
    bool[] land = Array.Empty<bool>();
    int[] regionOf = Array.Empty<int>(), contOf = Array.Empty<int>(), regionCont = Array.Empty<int>(), months = Array.Empty<int>();
    double[] lat = Array.Empty<double>(), season = Array.Empty<double>();
    // The food year being gathered.
    double[] got = Array.Empty<double>(), normal = Array.Empty<double>();
    double northGot, northNormal, worldGot, worldNormal;
    readonly List<double> worldYield = new();
    // Closed years.
    readonly List<double[]> regionYield = new();
    readonly List<double> northYield = new();
    readonly List<bool> veilYear = new();
    // Cold decades: yields of short- and long-season provinces in cold decades and otherwise.
    readonly double[] coldSum = new double[4];
    readonly long[] coldN = new long[4];
    // Temperature at the nodes, by step.
    readonly List<double[]> nodeTemp = new();
    bool[] nodeUse = Array.Empty<bool>();
    double[] nodeLat = Array.Empty<double>();
    long floodYears, floodFails, floodVeilYears, floodVeilFails;
    int eruptionsSeen, lastVeilStep = -100, steps;
    readonly List<double> veilCooling = new();
    bool climate;

    public override void Start(Simulation sim)
    {
        n = sim.Map.Count;
        harvestMonth = sim.D.HarvestMonth;
        climate = sim.ClimateOn && sim.State.Climate != null;
        land = new bool[n]; regionOf = new int[n]; contOf = new int[n]; lat = new double[n]; season = new double[n]; months = new int[n];
        double maxKm = 1, latMin = double.MaxValue;
        for (int p = 0; p < n; p++)
        {
            lat[p] = sim.Latitude(p);
            maxKm = Math.Max(maxKm, (sim.Map.Provinces[p].CenterX + 0.5) * sim.D.CampaignKmPerPixel);
            latMin = Math.Min(latMin, lat[p]);
        }
        regionCols = (int)(maxKm / RegionKm) + 1;
        contCols = (int)(maxKm / ContinentKm) + 1;
        int regionRows = 0, contRows = 0;
        for (int p = 0; p < n; p++)
        {
            double km = (sim.Map.Provinces[p].CenterX + 0.5) * sim.D.CampaignKmPerPixel;
            int rr = (int)((lat[p] - latMin) / RegionLat), cr = (int)((lat[p] - latMin) / ContinentLat);
            regionRows = Math.Max(regionRows, rr + 1); contRows = Math.Max(contRows, cr + 1);
            regionOf[p] = rr * regionCols + (int)(km / RegionKm);
            contOf[p] = cr * contCols + (int)(km / ContinentKm);
            land[p] = !sim.Map.Provinces[p].Sea;
            season[p] = sim.GrowingSeasonDays(p);
            months[p] = sim.HarvestMonth(p);
        }
        regions = regionRows * regionCols;
        continents = contRows * contCols;
        regionCont = new int[regions];
        Array.Fill(regionCont, -1);
        for (int p = 0; p < n; p++) if (land[p]) regionCont[regionOf[p]] = contOf[p];
        got = new double[regions];
        normal = new double[regions];
        if (climate)
        {
            var g = sim.ClimateGridInfo!;
            nodeUse = new bool[g.Count];
            for (int k = 0; k < g.Count; k++) nodeUse[k] = g.NodeLand[k];
            nodeLat = g.NodeLat;
            eruptionsSeen = sim.State.Climate!.EruptionCount;
        }
    }

    public override void Month(Simulation sim)
    {
        int month = sim.Date.Month;
        if (month == harvestMonth)
        {
            if (year >= 0) CloseYear();
            year++;
            if (climate) ClimateYear(sim);
        }
        if (year < 0) return;
        var c = sim.State.Climate;
        for (int p = 0; p < n; p++)
        {
            if (!land[p] || months[p] != month) continue;
            var ps = sim.State.Provinces[p];
            if (ps.NormalHarvest <= 0 || ps.Pops.Count == 0) continue;
            got[regionOf[p]] += ps.Harvested;
            normal[regionOf[p]] += ps.NormalHarvest;
            if (Math.Abs(lat[p]) >= 35) { northGot += ps.Harvested; northNormal += ps.NormalHarvest; }
            worldGot += ps.Harvested; worldNormal += ps.NormalHarvest;
            if (climate && c != null)
            {
                bool cold = sim.ClimateDecadeTemp(p) <= -0.3;
                int k = season[p] < 180 ? 0 : season[p] >= 250 ? 2 : -1;
                if (k >= 0)
                {
                    coldSum[k + (cold ? 1 : 0)] += ps.HarvestFactor;
                    coldN[k + (cold ? 1 : 0)]++;
                }
            }
        }
    }

    void CloseYear()
    {
        var y = new double[regions];
        for (int r = 0; r < regions; r++) y[r] = normal[r] > 0 ? got[r] / normal[r] : double.NaN;
        regionYield.Add(y);
        northYield.Add(northNormal > 0 ? northGot / northNormal : double.NaN);
        worldYield.Add(worldNormal > 0 ? worldGot / worldNormal : double.NaN);
        Array.Clear(got); Array.Clear(normal);
        northGot = northNormal = worldGot = worldNormal = 0;
    }

    void ClimateYear(Simulation sim)
    {
        var s = sim.State.Climate;
        var g = sim.ClimateGridInfo;
        if (s == null || g == null) { veilYear.Add(false); return; }
        steps++;
        var d = sim.D;
        var t = new double[g.Count];
        for (int k = 0; k < g.Count; k++) t[k] = s.Summer.Length == g.Count ? ClimateModel.NodeSummer(s, g, k, d) : 0;
        nodeTemp.Add(t);
        bool veil = false;
        double cool = 0;
        if (s.EruptionCount > eruptionsSeen)
            foreach (var e in s.Eruptions)
                if (e.Year == s.Years) cool = Math.Max(cool, ClimateModel.Cooling(e.Size, d));
        eruptionsSeen = s.EruptionCount;
        if (cool >= d.ClimateVeilNotable) { veil = true; veilCooling.Add(cool); }
        veilYear.Add(veil);
        bool recentVeil = cool >= ClimateModel.Cooling(8, d) || steps - lastVeilStep <= 1;
        if (cool >= ClimateModel.Cooling(8, d)) lastVeilStep = steps;
        foreach (int src in sim.FloodSourceList)
        {
            bool fail = sim.ClimateWetness(src) <= d.ClimateFloodFail;
            floodYears++; if (fail) floodFails++;
            if (recentVeil) { floodVeilYears++; if (fail) floodVeilFails++; }
        }
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        int years = regionYield.Count;
        // Shared bad years: a continent's year is bad when most of its regions (with harvests) failed (0.8 or below).
        long contYears = 0, contBad = 0;
        for (int y = 0; y < years; y++)
        {
            var bad = new int[continents];
            var all = new int[continents];
            for (int g = 0; g < regions; g++)
            {
                double v = regionYield[y][g];
                if (double.IsNaN(v) || regionCont[g] < 0) continue;
                all[regionCont[g]]++;
                if (v <= FailedRegion) bad[regionCont[g]]++;
            }
            for (int c = 0; c < continents; c++)
            {
                if (all[c] < 3) continue;
                contYears++;
                if (bad[c] * 2 > all[c]) contBad++;
            }
        }
        r.Set("climate.continent_bad_share", contYears >= 50 ? Ratio(contBad, contYears) : null,
            $"{contBad} of {contYears} continent-years (cells of ~3,000 km with 3+ regions) in which most regions harvested {FailedRegion:P0} of normal or less");
        // Variability by food year (each province's harvest in its own month), regions and the world.
        double cvSum = 0;
        int cvN = 0;
        for (int g = 0; g < regions; g++)
        {
            var v = regionYield.Select(x => x[g]).Where(double.IsFinite).ToArray();
            if (v.Length < 20) continue;
            double m = v.Average();
            cvSum += Math.Sqrt(v.Sum(x => (x - m) * (x - m)) / (v.Length - 1)) / m;
            cvN++;
        }
        r.Set("climate.region_cv", cvN > 0 ? cvSum / cvN : null,
            $"mean over {cvN} cells of ~950 km of the CV of their harvest against normal, each province counted in its own harvest month (harvest.yield_cv_region samples all at harvest_month)");
        var w = worldYield.Where(double.IsFinite).ToArray();
        double wm = w.Length > 1 ? w.Average() : double.NaN;
        r.Set("climate.world_cv", w.Length >= 20 ? Math.Sqrt(w.Sum(x => (x - wm) * (x - wm)) / (w.Length - 1)) / wm : null, "CV of the world's harvest by food year");
        // Back-to-back failures: runs of two or more years at 0.8 or below in one region.
        long runs = 0, runs3 = 0, regionYears = 0;
        for (int g = 0; g < regions; g++)
        {
            int run = 0, counted = 0;
            for (int y = 0; y < years; y++)
            {
                double v = regionYield[y][g];
                if (double.IsNaN(v)) { run = 0; continue; }
                counted++;
                if (v <= FailedRegion) { run++; if (run == 2) runs++; if (run == 3) runs3++; }
                else run = 0;
            }
            regionYears += counted;
        }
        r.Set("climate.back_to_back_per_century", regionYears >= 500 ? runs * 100.0 / regionYears : null,
            $"{runs} runs of two or more years at {FailedRegion:P0} of normal or less in one region (~950 km), {runs3} of three or more, in {regionYears} region-years");
        r.Set("climate.three_running_per_century", regionYears >= 500 ? runs3 * 100.0 / regionYears : null, "runs of three or more failed years in one region, per region per century");

        if (!climate)
        {
            foreach (var id in new[] { "climate.temp_annual_sd", "climate.temp_decade_sd", "climate.temp_lag1", "climate.coldest_decade", "climate.trend",
                         "climate.eruptions_per_century", "climate.eruption_harvest_per_century", "climate.eruption_harvest_share", "climate.eruption_yield_drop", "climate.flood_fail_share",
                         "climate.flood_fail_after_eruption", "climate.cold_decade_marginal", "climate.cold_decade_core", "climate.cold_decade_ratio" })
                r.NotMeasured(id, "climate_enabled is off");
            return;
        }
        // Temperature at one place (each land node), as HadCET.
        double sd = 0, dec = 0, lag = 0, coldest = 0, trend = 0;
        int nodes = 0, steps2 = nodeTemp.Count;
        if (steps2 >= 30)
            for (int k = 0; k < nodeUse.Length; k++)
            {
                if (!nodeUse[k] || Math.Abs(nodeLat[k]) < 40 || Math.Abs(nodeLat[k]) > 65) continue;
                var x = nodeTemp.Select(t => t[k]).ToArray();
                double m = x.Average();
                double s2 = x.Sum(v => (v - m) * (v - m)) / (x.Length - 1);
                double c1 = 0;
                for (int i = 1; i < x.Length; i++) c1 += (x[i] - m) * (x[i - 1] - m);
                var decs = new List<double>();
                for (int i = 0; i + 10 <= x.Length; i += 10) decs.Add(x.Skip(i).Take(10).Average());
                double dm = decs.Average();
                double tm = (x.Length - 1) / 2.0, num = 0, den = 0;
                for (int i = 0; i < x.Length; i++) { num += (i - tm) * (x[i] - m); den += (i - tm) * (i - tm); }
                sd += Math.Sqrt(s2); lag += s2 > 0 ? c1 / (x.Length - 1) / s2 : 0;
                dec += Math.Sqrt(decs.Sum(v => (v - dm) * (v - dm)) / Math.Max(1, decs.Count - 1));
                coldest += decs.Min() - m;
                trend += den > 0 ? num / den * 100 : 0;
                nodes++;
            }
        r.Set("climate.temp_annual_sd", nodes > 0 ? sd / nodes : null, $"SD of the summer anomaly at a place, mean over {nodes} land nodes at 40–65° of latitude (as HadCET at 52°), {steps2} years");
        r.Set("climate.temp_decade_sd", nodes > 0 ? dec / nodes : null, "SD of decade means of the summer anomaly at a place (mean over land nodes)");
        r.Set("climate.temp_lag1", nodes > 0 ? lag / nodes : null, "year-to-year autocorrelation of the summer anomaly at a place");
        r.Set("climate.coldest_decade", nodes > 0 ? coldest / nodes : null, "coldest decade against the run's mean at a place (deeper over longer runs)");
        r.Set("climate.trend", nodes > 0 ? trend / nodes : null, "least-squares trend of the summer anomaly at a place, °C a century (no trend is built in; the century-scale wander gives each run its own)");
        // Eruptions and their harvests.
        double centuries = Math.Max(1e-9, steps / 100.0);
        // The long-run rate from the defines: arrivals × P(size ≥ the size that cools 50° by climate_veil_notable).
        var dd = sim.D;
        double sizeAt = Math.Pow(dd.ClimateVeilNotable / Math.Max(1e-9, dd.ClimateEruptionCooling), 1.5);
        double longRun = sizeAt > dd.ClimateEruptionMaxTg ? 0 : dd.ClimateEruptionsPerCentury * Math.Pow(dd.ClimateEruptionMinTg / Math.Max(dd.ClimateEruptionMinTg, sizeAt), dd.ClimateEruptionTail);
        r.Set("climate.eruptions_per_century", steps >= 30 ? veilCooling.Count / centuries : null,
            $"{veilCooling.Count} new dust veils cooling 50° by {dd.ClimateVeilNotable:F1} °C or more in {steps} years" +
            (veilCooling.Count > 0 ? $" (largest {veilCooling.Max():F1} °C)" : "") + $"; the long-run rate is {longRun:F1} a century (rare events: a run draws few)");
        int withHarvest = 0;
        double drop = 0;
        int counted2 = 0;
        double baseMean = northYield.Where((v, i) => !double.IsNaN(v) && i < veilYear.Count && !veilYear[i]).DefaultIfEmpty(1).Average();
        for (int y = 0; y < Math.Min(northYield.Count, veilYear.Count); y++)
        {
            if (!veilYear[y] || double.IsNaN(northYield[y])) continue;
            counted2++;
            drop += northYield[y] / baseMean - 1;
            if (northYield[y] / baseMean <= 0.97) withHarvest++;
        }
        r.Set("climate.eruption_harvest_per_century", steps >= 30 ? withHarvest / centuries : null,
            $"{withHarvest} of {counted2} dust-veil years in which the harvest beyond 35° of latitude fell 3% or more below the other years'");
        r.Set("climate.eruption_harvest_share", counted2 > 0 ? (double)withHarvest / counted2 : null,
            $"of {counted2} dust-veil years; × the long-run rate of veils ({longRun:F1} a century) gives {(counted2 > 0 ? (double)withHarvest / counted2 * longRun : double.NaN):F1} a century with a harvest effect");
        r.Set("climate.eruption_yield_drop", counted2 > 0 ? drop / counted2 : null, "mean harvest beyond 35° of latitude in a dust-veil year against other years");
        // Floods.
        r.Set("climate.flood_fail_share", floodYears >= 100 ? Ratio(floodFails, floodYears) : null,
            $"{floodFails} of {floodYears} flood-years (irrigated valleys' sources) at or below {sim.D.ClimateFloodFail:F2} SD");
        double after = Ratio(floodVeilFails, floodVeilYears), all2 = Ratio(floodFails, floodYears);
        r.Set("climate.flood_fail_after_eruption", floodVeilYears >= 20 && all2 > 0 ? after / all2 : null,
            $"failures in the year of a large veil (8 Tg or more) and the year after: {after:P1} of {floodVeilYears} flood-years, against {all2:P1} in all");
        // Cold decades: marginal land against good land.
        double Mean(int k) => coldN[k] > 0 ? coldSum[k] / coldN[k] : double.NaN;
        double marginal = Mean(1) / Mean(0) - 1, core = Mean(3) / Mean(2) - 1;
        bool enough = coldN[1] >= 200 && coldN[3] >= 200;
        r.Set("climate.cold_decade_marginal", enough ? marginal : null,
            $"mean yield of short-season provinces (under 180 days above 5 °C) in cold decades (−0.3 °C or colder) against other decades; {coldN[1]} cold province-years");
        r.Set("climate.cold_decade_core", enough ? core : null, $"the same for long-season provinces (250 days or more); {coldN[3]} cold province-years");
        r.Set("climate.cold_decade_ratio", enough && core < 0 ? marginal / core : null, "loss in cold decades on marginal land against good land (×)");
    }
}
