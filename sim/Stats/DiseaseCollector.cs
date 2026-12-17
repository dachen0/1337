using Sim.Data;
using Sim.State;

namespace Sim.Stats;

/// <summary>The great pandemic: which disease it is and whether it has taken hold, for collectors that compare before and after it.</summary>
public static class Pandemic
{
    /// <summary>The disease that comes from beyond the map (not endemic) with the highest case fatality, or -1.</summary>
    public static int Index(GameData data)
    {
        int best = -1;
        for (int d = 0; d < data.Diseases.Count; d++)
        {
            var def = data.Diseases[d];
            if (def.Endemic || def.ArrivalChanceYearly <= 0) continue;
            if (best < 0 || def.CaseFatality > data.Diseases[best].CaseFatality) best = d;
        }
        return best;
    }

    /// <summary>True once the pandemic has spread beyond the place it was brought to (read from the state, never created).</summary>
    public static bool Established(Simulation sim, int d)
    {
        var list = sim.State.Epidemics.Diseases;
        return d >= 0 && d < list.Count && list[d].Established;
    }
}

/// <summary>Notes the first monthly sample at which the great pandemic had taken hold (-1 until then).</summary>
public sealed class PandemicClock
{
    public int Disease = -1;
    public int Day = -1;
    public void Start(Simulation sim) { Disease = Pandemic.Index(sim.Data); Check(sim); }
    public void Check(Simulation sim) { if (Day < 0 && Pandemic.Established(sim, Disease)) Day = sim.State.Day; }
    /// <summary>Years from the pandemic taking hold to the given day (NaN before it).</summary>
    public double YearsSince(int day) => Day < 0 ? double.NaN : (day - Day) / 365.0;
}

/// <summary>
/// The great pandemic and its recurrences (docs/design/disease.md, docs/research/epidemics.md), the same measures as
/// the CLI's <c>run --disease</c>: when it arrived, how fast it crossed the map, the first wave's toll overall, where
/// struck, by class and how much of the land it spared, how long a local wave lasted, how often it came back to a
/// country and how many each return killed, the population trough, the system's cost per day; and the ruling
/// houses in it: the share of adult characters of a realm dying in the two years after the first wave struck its
/// seat, and their death rate in plague years against other years.
/// Outbreaks come through <see cref="Simulation.OutbreakObserver"/> (chained with any observer already set and
/// restored at the end); characters are compared month by month in id order.
/// </summary>
public sealed class DiseaseCollector : StatsCollector
{
    const int AdultDays = 15 * 365;
    int gp = -1;
    int startDay, startYear, provinces;
    Action<Outbreak, OutbreakPhase>? previous;
    bool hooked;

    // Arrival: the introduction from beyond the map that led to the first spread on land, by sea or with an army.
    int arrivalDay = -1, lastIntroDay = -1;
    double[] introPop = Array.Empty<double>(), popAtArrival = Array.Empty<double>();

    // Every outbreak of the pandemic: its record, filled while it runs and closed when it ends.
    sealed class Rec
    {
        public int Province, Country, Start, End = -1, Peak;
        public double Deaths, Pop0, S0;
        public double[] ByClass = Array.Empty<double>(), PopByClass0 = Array.Empty<double>();
    }
    readonly Dictionary<Outbreak, Rec> open = new(ReferenceEqualityComparer.Instance);
    readonly List<Rec> done = new();

    // Waves as the simulation counts them: from the first outbreak in a country to the end of the last one running.
    sealed class CWave { public int Country, Start, Open; public double Pop, Deaths; }
    readonly Dictionary<int, CWave> openWaves = new();
    readonly List<CWave> closedWaves = new();

    // Adults of a realm when the pandemic first struck its seat (if that outbreak killed at least 0.5%).
    sealed class Cohort { public int Country, Start; public int[] Ids = Array.Empty<int>(); }
    readonly Dictionary<Outbreak, Cohort> openCohorts = new(ReferenceEqualityComparer.Instance);
    readonly List<Cohort> cohorts = new();
    readonly HashSet<int> seatStruck = new();

    // Characters: living adults at the last monthly sample (by id), whether their seat was in a plague year.
    int[] prevIds = Array.Empty<int>(), nextIds = Array.Empty<int>();
    // 0: no epidemic at the seat; 1: a recurrence (some of the people immune); 2: a first wave, left out of the
    // plague-year multiplier because its target (Cummins) is about the later plague years.
    byte[] prevPlague = Array.Empty<byte>(), nextPlague = Array.Empty<byte>();
    const double FirstWaveSeverity = 0.9;
    int prevCount;
    double plagueMonths, normalMonths;
    int plagueDeaths, normalDeaths;
    readonly Dictionary<int, int> deathDay = new();

    // Population on 1 January, and the disease section's time per year.
    readonly SortedDictionary<int, double> pop = new();
    readonly SortedDictionary<int, (double Ms, int Days)> msByYear = new();

    public override bool WantsSections => true;

    public override void Start(Simulation sim)
    {
        startDay = sim.State.Day;
        startYear = sim.Date.Year;
        provinces = sim.Map.Count;
        gp = Pandemic.Index(sim.Data);
        pop[startYear] = TotalPop(sim);
        if (gp < 0) return;
        previous = sim.OutbreakObserver;
        var prev = previous;
        sim.OutbreakObserver = prev == null ? Observe(sim) : ChainWith(prev, Observe(sim));
        hooked = true;
        SampleCharacters(sim, false);
    }

    static Action<Outbreak, OutbreakPhase> ChainWith(Action<Outbreak, OutbreakPhase> a, Action<Outbreak, OutbreakPhase> b) =>
        (o, ph) => { a(o, ph); b(o, ph); };

    Action<Outbreak, OutbreakPhase> Observe(Simulation sim) => (o, phase) =>
    {
        if (o.Disease != gp) return;
        // Called from inside the simulation's tick: count the time as the harness's, not the simulation's.
        long t = System.Diagnostics.Stopwatch.GetTimestamp();
        if (phase == OutbreakPhase.Started) Started(sim, o);
        else Ended(sim, o, sim.State.Day);
        long dt = System.Diagnostics.Stopwatch.GetTimestamp() - t;
        Ticks += dt;
        Ctx.OverheadTicks += dt;
    };

    void Started(Simulation sim, Outbreak o)
    {
        var ps = sim.State.Provinces[o.Province];
        var byClass = new double[sim.Data.PopClasses.Count];
        foreach (var g in ps.Pops) if (g.Class >= 0 && g.Class < byClass.Length) byClass[g.Class] += g.Size;
        open[o] = new Rec { Province = o.Province, Country = o.Country, Start = o.StartDay, PopByClass0 = byClass };

        if (arrivalDay < 0)
        {
            if (o.Route == OutbreakRoute.Outside)
            {
                lastIntroDay = o.StartDay;
                introPop = LandPop(sim);
            }
            else if (o.Route is OutbreakRoute.Land or OutbreakRoute.Sea or OutbreakRoute.Army)
            {
                arrivalDay = lastIntroDay >= 0 ? lastIntroDay : o.StartDay;
                popAtArrival = introPop.Length == provinces ? introPop : LandPop(sim);
            }
        }

        if (o.Country >= 0)
        {
            if (!openWaves.TryGetValue(o.Country, out var w))
                openWaves[o.Country] = w = new CWave { Country = o.Country, Start = o.StartDay, Pop = sim.CountryPopulation(o.Country) };
            w.Open++;
            // The first strike at a realm's seat (within five years of the arrival): its adults form a cohort.
            var c = sim.State.Countries[o.Country];
            if (c.Capital == o.Province && !seatStruck.Contains(o.Country) && !openCohorts.Values.Any(x => x.Country == o.Country)
                && (arrivalDay < 0 || o.StartDay < arrivalDay + 5 * 365))
            {
                var ids = new List<int>();
                foreach (var ch in sim.State.Characters)
                    if (ch.Alive && ch.Country == o.Country && sim.State.Day - ch.Birth >= AdultDays) ids.Add(ch.Id);
                openCohorts[o] = new Cohort { Country = o.Country, Start = o.StartDay, Ids = ids.ToArray() };
            }
        }
    }

    /// <summary>How full the province's land was when the outbreak began (people against capacity now).</summary>
    static double Fullness(Simulation sim, Rec x)
    {
        double c = sim.PopCapacity(x.Province);
        return c > 0 ? x.Pop0 / c : 0;
    }

    void Ended(Simulation sim, Outbreak o, int day)
    {
        if (open.Remove(o, out var r))
        {
            r.End = day;
            r.Peak = o.PeakDay;
            r.Deaths = o.Deaths;
            r.Pop0 = o.Pop0;
            r.S0 = o.S0;
            r.ByClass = o.DeathsByClass.ToArray();
            done.Add(r);
        }
        if (o.Country >= 0 && openWaves.TryGetValue(o.Country, out var w))
        {
            w.Deaths += o.Deaths;
            if (--w.Open <= 0) { closedWaves.Add(w); openWaves.Remove(o.Country); }
        }
        if (openCohorts.Remove(o, out var cohort) && o.Pop0 > 0 && o.Deaths / o.Pop0 >= 0.005)
        {
            cohorts.Add(cohort);
            seatStruck.Add(cohort.Country);
        }
    }

    double[] LandPop(Simulation sim)
    {
        var v = new double[provinces];
        for (int p = 0; p < provinces; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            foreach (var g in sim.State.Provinces[p].Pops) v[p] += g.Size;
        }
        return v;
    }

    static double TotalPop(Simulation sim)
    {
        double s = 0;
        foreach (var ps in sim.State.Provinces) foreach (var g in ps.Pops) s += g.Size;
        return s;
    }

    public override void Section(Simulation sim, string section, double ms)
    {
        if (section != "disease") return;
        int y = sim.Date.Year;
        var (t, n) = msByYear.GetValueOrDefault(y);
        msByYear[y] = (t + ms, n + 1);
    }

    public override void Month(Simulation sim)
    {
        if (gp >= 0) SampleCharacters(sim, true);
    }

    public override void Year(Simulation sim)
    {
        pop[sim.Date.Year] = TotalPop(sim);
    }

    /// <summary>
    /// Walks the characters (sorted by id) against last month's living adults: those now dead or pruned died this
    /// month, counted as plague-year or normal deaths by their seat's state last month; the living add a month of
    /// exposure to either.
    /// </summary>
    void SampleCharacters(Simulation sim, bool count)
    {
        var chars = sim.State.Characters;
        var ds = gp < sim.State.Epidemics.Diseases.Count ? sim.State.Epidemics.Diseases[gp] : null;
        int day = sim.State.Day;
        if (nextIds.Length < chars.Count)
        {
            nextIds = new int[chars.Count * 2];
            nextPlague = new byte[chars.Count * 2];
        }
        var ids = nextIds;
        var plague = nextPlague;
        int n = 0, i = 0;
        foreach (var c in chars)
        {
            while (i < prevCount && prevIds[i] < c.Id) Died(prevIds[i], prevPlague[i++], day);
            if (i < prevCount && prevIds[i] == c.Id)
            {
                if (!c.Alive) Died(c.Id, prevPlague[i], c.Death);
                i++;
            }
            if (!c.Alive || day - c.Birth < AdultDays) continue;
            byte p = 0;
            if (ds != null && c.Country >= 0 && c.Country < sim.State.Countries.Count)
            {
                int seat = sim.State.Countries[c.Country].Capital;
                if (seat >= 0 && seat < ds.LastStart.Length && day - ds.LastStart[seat] < 365 && ds.LastSeverity[seat] > 0)
                    p = ds.LastSeverity[seat] >= FirstWaveSeverity ? (byte)2 : (byte)1;
            }
            if (count) { if (p == 1) plagueMonths++; else if (p == 0) normalMonths++; }
            ids[n] = c.Id;
            plague[n++] = p;
        }
        while (i < prevCount) Died(prevIds[i], prevPlague[i++], day);
        (prevIds, nextIds) = (ids, prevIds);
        (prevPlague, nextPlague) = (plague, prevPlague);
        prevCount = n;

        void Died(int id, byte inPlague, int when)
        {
            if (!count) return;
            if (inPlague == 1) plagueDeaths++; else if (inPlague == 0) normalDeaths++;
            deathDay[id] = when;
        }
    }

    static double Median(List<double> v)
    {
        if (v.Count == 0) return double.NaN;
        v.Sort();
        return v.Count % 2 == 1 ? v[v.Count / 2] : (v[v.Count / 2 - 1] + v[v.Count / 2]) / 2;
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        if (hooked) sim.OutbreakObserver = previous;
        int end = sim.State.Day;
        double years = (end - startDay) / 365.0;
        if (gp < 0)
        {
            foreach (var id in new[]
            {
                "disease.pandemic_within_30y", "disease.pandemic_arrival_years", "disease.pandemic_mortality", "disease.pandemic_crossing_years",
                "disease.first_wave_toll_struck", "disease.first_wave_spared_share", "disease.wave_months", "disease.recurrence_interval",
                "disease.recurrence_mortality", "disease.recurrence_mortality_late", "disease.pop_trough_ratio", "disease.pop_trough_years",
                "disease.pandemic_elite_mortality", "disease.plague_year_elite_multiplier", "disease.ms_per_day",
                "disease.recurrence_interval_late", "disease.susceptible_at_return", "disease.later_toll_by_fullness",
                "disease.outbreak_decline",
            }.Concat(sim.Data.PopClasses.All.Select(c => $"disease.first_wave_toll.{c.Id}")))
                r.NotMeasured(id, "no epidemic disease that arrives from beyond the map in the data (common/diseases)");
            return;
        }
        // Outbreaks still running count with their deaths so far.
        foreach (var o in sim.State.Epidemics.Active.ToList())
            if (open.ContainsKey(o)) Ended(sim, o, end);
        var def = sim.Data.Diseases[gp];

        // Arrival.
        if (arrivalDay >= 0)
        {
            double inYears = (arrivalDay - startDay) / 365.0;
            r.Set("disease.pandemic_within_30y", inYears <= 30 ? 1 : 0, $"{def.Name} took hold in {new Date(arrivalDay).Year} ({inYears:F1} years in)");
            r.Set("disease.pandemic_arrival_years", inYears, $"{new Date(arrivalDay)}");
        }
        else
        {
            r.Set("disease.pandemic_within_30y", years >= 30 ? 0 : null, years >= 30 ? $"never took hold in {years:F0} years" : "run shorter than 30 years");
            r.Set("disease.pandemic_arrival_years", null, "never took hold");
        }

        // First wave: each province's first outbreak since the arrival.
        var first = new Dictionary<int, Rec>();
        if (arrivalDay >= 0)
            foreach (var rec in done.OrderBy(x => x.Start))
                if (rec.Start >= arrivalDay && !first.ContainsKey(rec.Province)) first[rec.Province] = rec;
        if (arrivalDay >= 0 && popAtArrival.Length == provinces)
        {
            double land = popAtArrival.Sum();
            // Crossing: from 1% to 90% of the land's people reached.
            double acc = 0;
            int day1 = -1, day90 = -1;
            var marks = new[] { 0.25, 0.5, 0.75 };
            var markDay = new int[marks.Length];
            Array.Fill(markDay, -1);
            foreach (var rec in first.Values.OrderBy(x => x.Start))
            {
                acc += popAtArrival[rec.Province];
                if (day1 < 0 && acc >= 0.01 * land) day1 = rec.Start;
                for (int m = 0; m < marks.Length; m++) if (markDay[m] < 0 && acc >= marks[m] * land) markDay[m] = rec.Start;
                if (day90 < 0 && acc >= 0.9 * land) { day90 = rec.Start; break; }
            }
            double reached = first.Values.Sum(x => popAtArrival[x.Province]) / Math.Max(1e-9, land);
            // How fast it spread on the way (on a large map it may never reach 90%): years from 1% to each share.
            string pace = day1 < 0 ? "" : "; from 1%: " + string.Join(", ", marks.Select((m, i) =>
                $"{m:P0} {(markDay[i] >= 0 ? $"{(markDay[i] - day1) / 365.0:F1} y" : "not reached")}"));
            r.Set("disease.pandemic_crossing_years", day1 >= 0 && day90 >= 0 ? (day90 - day1) / 365.0 : null,
                (day90 >= 0 ? "1% to 90% of the land's people at the arrival reached" : $"only {reached:P0} of the people reached by the end") + pace);

            double deaths = first.Values.Sum(x => x.Deaths);
            double struckPop = first.Values.Sum(x => x.Pop0);
            r.Set("disease.pandemic_mortality", Ratio(deaths, land),
                $"{deaths / 1000:F2}M dead in the first outbreak of {first.Count} provinces, of {land / 1000:F1}M people at the arrival");
            r.Set("disease.first_wave_toll_struck", Ratio(deaths, struckPop), "deaths / people where the first wave struck");
            var cls = sim.Data.PopClasses;
            for (int c = 0; c < cls.Count; c++)
            {
                double dead = first.Values.Sum(x => x.ByClass.Length > c ? x.ByClass[c] : 0);
                double had = first.Values.Sum(x => x.PopByClass0.Length > c ? x.PopByClass0[c] : 0);
                r.Set($"disease.first_wave_toll.{cls[c].Id}", Ratio(dead, had), "deaths of the class / its people where the first wave struck");
            }
            double spared = 0;
            for (int p = 0; p < provinces; p++)
            {
                if (popAtArrival[p] <= 0) continue;
                double toll = first.TryGetValue(p, out var rec) && rec.Pop0 > 0 ? rec.Deaths / rec.Pop0 : 0;
                if (toll < 0.05) spared += popAtArrival[p];
            }
            r.Set("disease.first_wave_spared_share", Ratio(spared, land), "people in provinces losing under 5% in the first wave (or not struck)");

            var sig = first.Values.Where(x => x.Pop0 > 0 && x.Deaths / x.Pop0 >= 0.01).ToList();
            var len = sig.Select(x => (x.End - x.Start) / 30.44).ToList();
            var rise = sig.Select(x => (x.Peak - x.Start) / 30.44).ToList();
            r.Set("disease.wave_months", len.Count > 0 ? Median(len) : null,
                $"median start to last case of {sig.Count} first-wave outbreaks killing 1%+; start to peak median {Median(rise):F1} months");
        }
        else
            foreach (var id in new[] { "disease.pandemic_crossing_years", "disease.pandemic_mortality", "disease.first_wave_toll_struck",
                                       "disease.first_wave_spared_share", "disease.wave_months" }
                         .Concat(sim.Data.PopClasses.All.Select(c => $"disease.first_wave_toll.{c.Id}")))
                r.Set(id, null, "the pandemic never took hold");

        // Recurrence: a country's outbreaks within a year of each other are one wave (as run --disease counts them).
        var intervals = new List<double>();
        int countryWaves = 0;
        foreach (var g in done.Where(x => x.Country >= 0).GroupBy(x => x.Country))
        {
            var list = g.OrderBy(x => x.Start).ToList();
            var starts = new List<int>();
            int ws = list[0].Start, we = list[0].End;
            double dead = 0;
            foreach (var rec in list)
            {
                if (rec.Start > we + 365)
                {
                    if (dead >= 1) starts.Add(ws);
                    ws = rec.Start;
                    dead = 0;
                }
                we = Math.Max(we, rec.End);
                dead += rec.Deaths;
            }
            if (dead >= 1) starts.Add(ws);
            countryWaves += starts.Count;
            for (int k = 1; k < starts.Count; k++) intervals.Add((starts[k] - starts[k - 1]) / 365.0);
        }
        r.Set("disease.recurrence_interval", intervals.Count > 0 ? Median(intervals) : null,
            $"median of {intervals.Count} intervals between a country's waves killing 1,000+ ({countryWaves} waves)");

        // Toll of each return, as a share of the country's people when the wave began (waves killing 0.5%+).
        foreach (var w in openWaves.Values) closedWaves.Add(w);
        var byCountry = closedWaves.Where(w => w.Pop > 0 && w.Deaths / w.Pop >= 0.005).GroupBy(w => w.Country)
            .Select(g => g.OrderBy(w => w.Start).ToList()).ToList();
        var later = byCountry.SelectMany(l => l.Skip(1)).Select(w => w.Deaths / w.Pop).ToList();
        var second = byCountry.Where(l => l.Count > 1).Select(l => l[1].Deaths / l[1].Pop).ToList();
        var fourth = byCountry.SelectMany(l => l.Skip(3)).Select(w => w.Deaths / w.Pop).ToList();
        r.Set("disease.recurrence_mortality", later.Count > 0 ? later.Average() : null,
            $"mean toll of {later.Count} country waves after the first (killing 0.5%+); second waves {(second.Count > 0 ? second.Average() : 0):P1}, " +
            $"fourth and later {(fourth.Count > 0 ? fourth.Average() : 0):P1}");
        r.Set("disease.recurrence_mortality_late", fourth.Count > 0 ? fourth.Average() : null, $"mean toll of {fourth.Count} fourth and later country waves");

        // Population trough against 1340 (three years in), and when it came.
        int baseYear = pop.ContainsKey(startYear + 3) ? startYear + 3 : startYear;
        var trough = pop.Where(kv => kv.Key >= baseYear).OrderBy(kv => kv.Value).First();
        r.Set("disease.pop_trough_ratio", Ratio(trough.Value, pop[baseYear]),
            $"lowest population on 1 January, {trough.Key} ({trough.Value / 1000:F1}M), against {baseYear} ({pop[baseYear] / 1000:F1}M)" +
            (trough.Key == pop.Keys.Last() ? "; still falling at the end" : ""));
        double troughYears = arrivalDay >= 0 ? trough.Key - new Date(arrivalDay).Year : double.NaN;
        r.Set("disease.pop_trough_years", arrivalDay >= 0 ? troughYears : null,
            arrivalDay >= 0 ? $"trough in {trough.Key}, {troughYears:F0} years after the arrival" + (trough.Key == pop.Keys.Last() ? " (the end of the run)" : "") : "the pandemic never took hold");

        // Round two (docs/design/disease.md "Round two"): how a place's own history and its numbers now tell on the
        // next outbreak. Epidemics are outbreaks killing 2%+ of a province; fizzles leave nobody immune and would
        // say a place is still susceptible when nothing has happened to it.
        var epi = done.Where(x => x.Pop0 > 0 && x.Deaths / x.Pop0 >= 0.02).GroupBy(x => x.Province)
            .Select(g => g.OrderBy(x => x.Start).ToList()).ToList();
        var gaps = epi.SelectMany(l => l.Zip(l.Skip(1), (a, b) => (Years: (b.Start - a.Start) / 365.0, Next: b))).ToList();
        int lastCentury = startDay + (sim.State.Day - startDay) - 100 * 365;
        var lateGaps = gaps.Where(x => x.Next.Start >= lastCentury).Select(x => x.Years).ToList();
        r.Set("disease.recurrence_interval_late", lateGaps.Count > 0 ? Median(lateGaps) : null,
            lateGaps.Count > 0 ? $"median of {lateGaps.Count} intervals between a province's epidemics in the run's last century"
                               : "no province had two epidemics in the run's last century");
        var atReturn = gaps.Where(x => x.Years >= 10 && x.Years < 20).Select(x => x.Next.S0).ToList();
        r.Set("disease.susceptible_at_return", atReturn.Count > 0 ? atReturn.Average() : null,
            atReturn.Count > 0 ? $"mean share not immune at the start of {atReturn.Count} epidemics 10-20 years after the place's last"
                               : "no epidemic came back to a place within 10-20 years");
        var laterEpi = epi.SelectMany(l => l.Skip(1)).ToList();
        var thin = laterEpi.Where(x => Fullness(sim, x) < 0.10).Select(x => x.Deaths / x.Pop0).ToList();
        var fullLand = laterEpi.Where(x => Fullness(sim, x) >= 0.35).Select(x => x.Deaths / x.Pop0).ToList();
        r.Set("disease.later_toll_by_fullness", thin.Count >= 5 && fullLand.Count >= 5 ? thin.Average() / fullLand.Average() : null,
            thin.Count >= 5 && fullLand.Count >= 5
                ? $"{thin.Count} epidemics where the land was under a tenth full ({thin.Average():P1}) against {fullLand.Count} over a third full ({fullLand.Average():P1})"
                : $"too few to compare ({thin.Count} thin, {fullLand.Count} full)");
        var decades = done.GroupBy(x => (new Date(x.Start).Year - startYear) / 10).ToDictionary(g => g.Key, g => g.Count());
        if (decades.Count >= 10)
        {
            int lastDec = (sim.Date.Year - startYear) / 10;
            double peak = decades.Values.Max();
            double tail = Enumerable.Range(Math.Max(0, lastDec - 6), 7).Sum(k => decades.TryGetValue(k, out var v) ? v : 0) / 7.0;
            r.Set("disease.outbreak_decline", peak > 0 ? tail / peak : null,
                $"mean outbreaks a decade over the run's last 70 years ({tail:F0}) against the peak decade ({peak:F0})");
        }
        else r.NotMeasured("disease.outbreak_decline", "the run is too short to see a decline");

        // Cost.
        var full = msByYear.Where(kv => kv.Value.Days >= 300).ToList();
        if (full.Count > 0)
        {
            var worst = full.OrderByDescending(kv => kv.Value.Ms / kv.Value.Days).First();
            r.Set("disease.ms_per_day", worst.Value.Ms / worst.Value.Days,
                $"worst year {worst.Key}; mean {msByYear.Values.Sum(v => v.Ms) / Math.Max(1, msByYear.Values.Sum(v => v.Days)):F3} ms/day over the run" +
                (Ctx.Parallel ? " (seeds ran in parallel)" : ""));
        }
        else r.NotMeasured("disease.ms_per_day", "no profiled tick section named \"disease\"");

        // Ruling houses: adults of a realm dying within two years of the first wave striking its seat.
        int windowDays = 2 * 365;
        var complete = cohorts.Where(c => c.Start + windowDays <= end).ToList();
        int members = complete.Sum(c => c.Ids.Length), died2 = 0, died1 = 0;
        foreach (var c in complete)
            foreach (int id in c.Ids)
                if (deathDay.TryGetValue(id, out int d) && d >= c.Start)
                {
                    if (d < c.Start + windowDays) died2++;
                    if (d < c.Start + 365) died1++;
                }
        r.Set("disease.pandemic_elite_mortality", members > 0 ? (double)died2 / members : null,
            $"{died2} of {members} adults in {complete.Count} realms whose seat the first wave struck died within two years ({Ratio(died1, members):P1} in the first)" +
            (cohorts.Count > complete.Count ? $"; {cohorts.Count - complete.Count} realm(s) struck too late to count" : ""));
        double plagueRate = Ratio(plagueDeaths, plagueMonths), normalRate = Ratio(normalDeaths, normalMonths);
        r.Set("disease.plague_year_elite_multiplier", plagueMonths >= 120 ? Ratio(plagueRate, normalRate) : null,
            $"adults' deaths per month while their seat is in a plague year (365 days from an outbreak there) {plagueRate * 1200:F1}% a year " +
            $"({plagueDeaths} deaths in {plagueMonths:F0} person-months) against {normalRate * 1200:F1}% otherwise");
    }
}
