using System.Text;
using Sim;
using Sim.State;

/// <summary>
/// Epidemic statistics for long headless runs (run --disease): per decade outbreaks, deaths and population, and
/// for each disease when and where it first arrived, how fast it crossed the continent, how many it killed in the
/// first wave (overall, by place and by class), how long a local wave lasted and how often it came back.
/// </summary>
sealed class DiseaseStats
{
    sealed record Rec(int Disease, int Province, int Country, int Start, int End, int Peak, OutbreakRoute Route, int Source,
                      double Deaths, double Pop0, double S0, double[] DeathsByClass, double[] PopByClass0,
                      OutbreakSplit? Split = null);

    readonly Simulation sim;
    readonly int startYear;
    readonly List<Rec> done = new();
    // Carrier diagnostics (disease7): how each carried outbreak ended, and what came after in the place.
    sealed record EndNote(int Province, int Start, int End, double LeftTown, double LeftCountry, double Q, double Sick, double WindowNow, bool First);
    readonly List<EndNote> endNotes = new();
    readonly Dictionary<(int Disease, int Province), int> lastEnd = new();
    readonly List<(int Gap, bool First, int Source)> restarts = new();
    readonly Dictionary<Outbreak, double[]> popAtStart = new(ReferenceEqualityComparer.Instance);
    readonly int[][] firstStart;                       // [disease][province] first outbreak start day
    readonly double[][] popAtArrival;                  // [disease][province] pop when the disease first arrived on the map
    readonly List<(int Decade, int Disease, bool Significant)> starts = new();
    readonly List<(int Year, double Pop)> popByDecade = new();
    // Country waves as the sim sees them: from the first outbreak in a country to the end of its last one.
    sealed class CWave { public int Country, Disease, Start, End, N; public double Pop, Deaths; }
    readonly Dictionary<(int, int), CWave> openWaves = new();
    readonly List<CWave> closedWaves = new();

    // First arrival in each continent (by boxes of longitude and latitude, rough) with its route, and provinces first
    // struck by year since the start: for reading how far a sickness goes and by what road.
    readonly Dictionary<(int, string), (int Day, OutbreakRoute Route, int Province, string From)> firstByContinent = new();
    readonly int[,] struckByYear = new int[8, 40];
    readonly Dictionary<(int, int), double> peakShare = new();   // (disease, province) -> highest share infectious seen

    /// <summary>The regions of the first-wave table (by position; the literature's regions, rough boxes of latitude and longitude).</summary>
    static readonly string[] Regions = { "Europe", "Near East", "North Africa", "Central Asia", "China", "India", "South-East Asia", "Africa south of the Sahara", "Islands and the rest" };

    string RegionOf(int p)
    {
        var pd = sim.Map.Provinces[p];
        if (!sim.Map.HasCoordinates || pd.Lat == null || pd.Lon == null) return Regions[^1];
        double la = pd.Lat.Value, lo = pd.Lon.Value;
        if (lo < -30 || lo > 150 && la < 20) return Regions[^1];
        if (la >= 36 && lo >= -12 && lo < 45 && la <= 72) return "Europe";
        if (la >= 23 && la < 38 && lo >= -20 && lo <= 36) return "North Africa";
        if (la >= 12 && la < 42 && lo >= 26 && lo < 63) return "Near East";
        if (la >= 36 && lo >= 45 && lo < 93 || la >= 42 && lo >= 93 && lo < 120 || la >= 56 && lo >= 45) return "Central Asia";
        if (la >= 6 && la < 36 && lo >= 63 && lo < 93) return "India";
        if (la >= 18 && lo >= 93 && lo <= 150) return "China";
        if (la >= -11 && la < 23 && lo >= 93 && lo < 141) return "South-East Asia";
        if (la >= -36 && la < 23 && lo >= -20 && lo <= 52) return "Africa south of the Sahara";
        return Regions[^1];
    }

    /// <summary>The first wave's toll by region, beside what the literature gives (written in docs/research/epidemics.md).</summary>
    string RegionTollReport(int d, List<Rec> first, IList<double> pop0)
    {
        var sb = new StringBuilder("  first wave by region (people at arrival, struck provinces, dead as a share of the region's people):\n");
        foreach (var r in Regions)
        {
            var ps = Enumerable.Range(0, sim.Map.Count).Where(p => pop0[p] > 0 && RegionOf(p) == r).ToList();
            if (ps.Count == 0) continue;
            double people = ps.Sum(p => pop0[p]);
            var set = ps.ToHashSet();
            var rec = first.Where(x => set.Contains(x.Province)).ToList();
            double dead = rec.Sum(x => x.Deaths);
            sb.AppendLine($"    {r,-28} {people / 1000,7:F1}M people, {rec.Count,5} of {ps.Count,5} provinces struck, {dead / 1000,7:F2}M dead = {dead / people * 100,5:F1}%");
        }
        return sb.ToString();
    }

    /// <summary>
    /// disease7 measurements of the carrier: H1 the toll among the reached by town size and ploughed share; H4 how a carried outbreak
    /// ends (the month, the stock left, the window) and what follows; H5 the places never struck, by cause.
    /// </summary>
    string CarrierDiagnostics(int d, List<Rec> first, IList<double> pop0)
    {
        var def = sim.Data.Diseases[d];
        var sb = new StringBuilder();
        string Med(IEnumerable<double> v) { var l = v.OrderBy(x => x).ToList(); return l.Count == 0 ? "-" : $"{l[l.Count / 2]:F2}"; }
        string Pct(IEnumerable<double> v, double q) { var l = v.OrderBy(x => x).ToList(); return l.Count == 0 ? "-" : $"{l[(int)(l.Count * q)]:F2}"; }
        // H1
        sb.AppendLine("  H1 toll among the reached, by town size (people in the province's town part, now) and by ploughed share of its land (first wave, struck provinces):");
        var byTown = new (string Name, double Lo, double Hi)[] { ("no town", -1, 0.05), ("town under 0.3k", 0.05, 0.3), ("0.3-1k", 0.3, 1), ("1-3k", 1, 3), ("3k and over", 3, 1e9) };
        foreach (var (name, lo, hi) in byTown)
        {
            var r = first.Where(x => { double t = sim.TownPeople(x.Province); return t >= lo && t < hi; }).ToList();
            if (r.Count == 0) continue;
            sb.AppendLine($"    {name,-18} {r.Count,6} provinces, toll {r.Sum(x => x.Deaths) / Math.Max(1, r.Sum(x => x.Pop0)) * 100,5:F1}% (median province {Med(r.Select(x => x.Deaths / Math.Max(1, x.Pop0) * 100))}%)");
        }
        var byPl = new (string Name, double Lo, double Hi)[] { ("ploughed under 5%", -1, 0.05), ("5-15%", 0.05, 0.15), ("15-25%", 0.15, 0.25), ("25% and over", 0.25, 9) };
        foreach (var (name, lo, hi) in byPl)
        {
            var r = first.Where(x => { double t = sim.CarrierStockNow(d, x.Province).Ploughed; return t >= lo && t < hi; }).ToList();
            if (r.Count == 0) continue;
            sb.AppendLine($"    {name,-18} {r.Count,6} provinces, toll {r.Sum(x => x.Deaths) / Math.Max(1, r.Sum(x => x.Pop0)) * 100,5:F1}% (median province {Med(r.Select(x => x.Deaths / Math.Max(1, x.Pop0) * 100))}%)");
        }
        // H4
        var firsts = endNotes.Where(e => e.First).ToList();
        if (firsts.Count > 0)
        {
            sb.AppendLine($"  H4 how the first outbreak of a place ended ({firsts.Count}): length median {Med(firsts.Select(e => (e.End - e.Start) / 30.4))} months; month of the end " +
                string.Join(" ", Enumerable.Range(1, 12).Select(m => $"{Date.MonthNames[m - 1]} {firsts.Count(e => new Date(e.End).Month == m) * 100 / firsts.Count}%")));
            sb.AppendLine($"    stock left at the end (share of what feeds it): town median {Med(firsts.Select(e => e.LeftTown))}, country median {Med(firsts.Select(e => e.LeftCountry))}; ended with the window shut (below 1/R0): {firsts.Count(e => e.WindowNow * def.CarrierR0 < 1) * 100 / firsts.Count}%; infected carriers left {Med(firsts.Select(e => e.Q))}; sick left (people) {Med(firsts.Select(e => e.Sick))}");
            var rs = restarts.Where(r => true).ToList();
            sb.AppendLine($"    after an end the place was struck again: {rs.Count} times; gap median {Med(rs.Select(r => r.Gap / 365.25))} years; within a year {rs.Count(r => r.Gap < 365) * 100 / Math.Max(1, rs.Count)}%; by route (land/sea/outside/other) " +
                string.Join("/", new[] { OutbreakRoute.Land, OutbreakRoute.Sea, OutbreakRoute.Outside }.Select(rt => rs.Count(r => r.Source == (int)rt))));
            // wave length by climate: mean annual temperature of the place
            sb.AppendLine("    first outbreak length by the town's people (months, median; Olea and Christakos 2005: longer in larger cities, mean about 6.3 months):");
            foreach (var (lo, hi) in new[] { (-1.0, 0.05), (0.05, 0.3), (0.3, 1.0), (1.0, 3.0), (3.0, 1e9) })
            {
                var r = firsts.Where(e => { double t = sim.TownPeople(e.Province); return t >= lo && t < hi; }).ToList();
                if (r.Count > 0) sb.AppendLine($"      town {Math.Max(0, lo):F2}-{(hi > 1e8 ? "up" : hi.ToString("F2"))}k: {r.Count,6} outbreaks, length {Med(r.Select(e => (e.End - e.Start) / 30.4))} months (p25 {Pct(r.Select(e => (e.End - e.Start) / 30.4), 0.25)}, p75 {Pct(r.Select(e => (e.End - e.Start) / 30.4), 0.75)})");
            }
            sb.AppendLine("    first outbreak length by the place's mean annual temperature (months, median):");
            foreach (var (lo, hi) in new[] { (-99.0, 5.0), (5.0, 10.0), (10.0, 15.0), (15.0, 20.0), (20.0, 99.0) })
            {
                var r = firsts.Where(e => { double t = Enumerable.Range(1, 12).Average(m => sim.MonthTemp(e.Province, m)); return t >= lo && t < hi; }).ToList();
                if (r.Count > 0) sb.AppendLine($"      {lo:F0}..{hi:F0} C: {r.Count,6} outbreaks, length {Med(r.Select(e => (e.End - e.Start) / 30.4))} months, ended with the window shut {r.Count(e => e.WindowNow * def.CarrierR0 < 1) * 100 / r.Count}%");
            }
        }
        // H5
        var struck = first.Select(x => x.Province).ToHashSet();
        var spared = Enumerable.Range(0, sim.Map.Count).Where(p => pop0[p] > 0 && !struck.Contains(p)).ToList();
        if (spared.Count > 0)
        {
            double people = spared.Sum(p => pop0[p]), all = Enumerable.Range(0, sim.Map.Count).Sum(p => pop0[p]);
            int win = 0, feed = 0, noNeighbour = 0, other = 0; double pw = 0, pf = 0, pn = 0, po = 0;
            foreach (int p in spared)
            {
                double best = def.CarrierR0 > 0 ? Enumerable.Range(1, 12).Max(m => sim.CarrierWindow(def, p, m, false)) * def.CarrierR0 : Enumerable.Range(1, 12).Max(m => sim.SeasonWindowNow(def, p, m, false)) * def.Transmission * def.DaysInfectious;
                var (fT, fC, _) = sim.CarrierFeedNow(d, p);
                if (best < 1) { win++; pw += pop0[p]; }
                else if (Math.Max(fT, fC) < 0.02) { feed++; pf += pop0[p]; }
                else if (!sim.Map.Provinces[p].Neighbors.Any(n => struck.Contains(n))) { noNeighbour++; pn += pop0[p]; }
                else { other++; po += pop0[p]; }
            }
            var cold = spared.Where(p => (def.CarrierR0 > 0 ? Enumerable.Range(1, 12).Max(m => sim.CarrierWindow(def, p, m, false)) * def.CarrierR0 : Enumerable.Range(1, 12).Max(m => sim.SeasonWindowNow(def, p, m, false)) * def.Transmission * def.DaysInfectious) < 1).ToList();
            if (cold.Count > 0)
            {
                var warm = cold.Select(p => Enumerable.Range(1, 12).Max(m => sim.MonthTemp(p, m))).OrderBy(x => x).ToList();
                var lat = cold.Where(p => sim.Map.Provinces[p].Lat != null).Select(p => Math.Abs(sim.Map.Provinces[p].Lat!.Value)).OrderBy(x => x).ToList();
                sb.AppendLine($"  H5 the cold belt ({cold.Count} provinces where the window never opens): warmest month's mean temperature p10 {warm[warm.Count / 10]:F1}, median {warm[warm.Count / 2]:F1}, p90 {warm[warm.Count * 9 / 10]:F1} C" +
                              (lat.Count > 0 ? $"; latitude median {lat[lat.Count / 2]:F0}, p10 {lat[lat.Count / 10]:F0}, p90 {lat[lat.Count * 9 / 10]:F0}" : ""));
            }
            sb.AppendLine($"  H5 never struck: {spared.Count} provinces, {people / all * 100:F0}% of the people at arrival; by cause (provinces, share of all people): " +
                $"the window never opens {win} ({pw / all * 100:F1}%); the place feeds under 0.02 of a stock in both parts {feed} ({pf / all * 100:F1}%); no struck neighbour {noNeighbour} ({pn / all * 100:F1}%); " +
                $"a struck neighbour and neither of the above (the seed did not take, or no load) {other} ({po / all * 100:F1}%)");
        }
        return sb.ToString();
    }

    string Continent(int p)
    {
        var pd = sim.Map.Provinces[p];
        if (!sim.Map.HasCoordinates || pd.Lat == null || pd.Lon == null) return "map";
        double la = pd.Lat.Value, lo = pd.Lon.Value;
        if (la >= 63 && la <= 67 && lo >= -25 && lo <= -13) return "Iceland";
        if (la >= 59 && lo >= -75 && lo <= -10) return "Greenland";
        if (lo < -30 && lo >= -170 && la >= 24) return "North America";
        if (lo < -55 && la >= 7 && la < 24 && lo >= -120) return "Mesoamerica and Caribbean";
        if (lo < -30 && la < 12 && lo >= -85) return "South America";
        if (lo <= -140 || lo >= 155) return "Oceania";
        if (la >= 44 && la <= 56 && lo >= 30 && lo < 62) return "Volga and Pontic steppe";
        if (la >= 25 && la <= 39.5 && lo >= 48 && lo < 63) return "Iran";
        if (la >= 32 && la <= 42 && lo >= 105 && lo <= 122) return "North China";
        if (la >= 24 && la < 36 && lo >= 68 && lo <= 88) return "North India";
        if ((la >= 27 && la <= 42 && lo >= 26 && lo <= 62) || (la >= 12 && la < 27 && lo >= 35 && lo <= 60)) return "West Asia";
        if (la >= 36 && lo >= -12 && lo < 45 && la <= 72) return "Europe";
        if (la >= -36 && la < 37 && lo >= -20 && lo <= 52) return "Africa";
        if (la >= 56 && lo >= 45) return "North Asia";
        if (la >= 36 && lo >= 45 && lo < 93) return "Central Asia";
        if (la >= 6 && lo >= 60 && lo < 93) return "South Asia";
        if (la >= 18 && lo >= 93 && lo <= 150) return "East Asia";
        if (la >= -11 && lo >= 93 && lo < 141) return "South-East Asia";
        if (la < 0 && lo >= 100) return "Oceania";
        return "elsewhere";
    }

    /// <summary>Where a disease's front stands and which land term is near zero across the country in front of it.</summary>
    string FrontReport()
    {
        var sb = new StringBuilder();
        var map = sim.Map;
        for (int d = 0; d < sim.Data.Diseases.Count; d++)
        {
            if (sim.Data.Diseases[d].Endemic) continue;
            var struck = new HashSet<int>();
            for (int p = 0; p < map.Count; p++) if (firstStart[d][p] >= 0) struck.Add(p);
            if (struck.Count == 0) continue;
            sb.AppendLine();
            sb.AppendLine($"Front of the {sim.Data.Diseases[d].Name} at the end: {struck.Count} provinces struck.");
            var byCont = struck.GroupBy(Continent).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}");
            sb.AppendLine("  struck by place: " + string.Join(", ", byCont));
            var pairs = new List<(double Thrown, double Gate, double Days, double PopTo, double PopFrom, bool Land)>();
            int edge = 0;
            foreach (int p in struck)
            {
                bool isEdge = false;
                foreach (int q in map.Provinces[p].Neighbors)
                {
                    if (map.Provinces[q].Sea || struck.Contains(q)) continue;
                    isEdge = true;
                    double peak = peakShare.GetValueOrDefault((d, p));
                    var (th, gate, days) = sim.LandTerms(d, p, q, peak);
                    pairs.Add((th, gate, days, sim.TotalPop(q), sim.TotalPop(p), true));
                }
                if (isEdge) edge++;
            }
            if (pairs.Count == 0) { sb.AppendLine("  no unstruck land neighbours"); continue; }
            double Med(IEnumerable<double> v) { var a = v.OrderBy(x => x).ToArray(); return a[a.Length / 2]; }
            sb.AppendLine($"  {edge} edge provinces with {pairs.Count} unstruck land neighbours; at the peak infection each province reached, per year:");
            sb.AppendLine($"    chance a seed is thrown across: median {Med(pairs.Select(x => x.Thrown)):P2}, under 1% for {pairs.Count(x => x.Thrown < 0.01) * 100 / pairs.Count}% of pairs, under 10% for {pairs.Count(x => x.Thrown < 0.1) * 100 / pairs.Count}%");
            sb.AppendLine($"    the neighbour's own gate (needs 0.5): median {Med(pairs.Select(x => x.Gate)):F2}, below 0.5 for {pairs.Count(x => x.Gate < 0.5) * 100 / pairs.Count}% of pairs");
            sb.AppendLine($"    days apart: median {Med(pairs.Select(x => x.Days)):F1}; people in the struck edge province: median {Med(pairs.Select(x => x.PopFrom)):F1}k, in the neighbour {Med(pairs.Select(x => x.PopTo)):F1}k");
            int both = pairs.Count(x => x.Gate >= 0.5 && x.Thrown < 0.1), gateOnly = pairs.Count(x => x.Gate < 0.5 && x.Thrown >= 0.1), neither = pairs.Count(x => x.Gate < 0.5 && x.Thrown < 0.1);
            sb.AppendLine($"    the front is held by: too little thrown only {both * 100 / pairs.Count}%, the neighbour's gate only {gateOnly * 100 / pairs.Count}%, both {neither * 100 / pairs.Count}%");
        }
        return sb.ToString();
    }

    /// <summary>Town and country: the toll of the first wave and of later outbreaks by part, and the speed of the front.</summary>
    string TownCountryReport(int d, List<Rec> first, List<Rec> recs)
    {
        var sb = new StringBuilder();
        string Part(IEnumerable<Rec> rs, string name)
        {
            var l = rs.Where(r => r.Split != null && r.Split.TownPop0 > 0).ToList();
            if (l.Count == 0) return "";
            double tp = l.Sum(r => r.Split!.TownPop0), cp = l.Sum(r => r.Split!.CountryPop0);
            double td = l.Sum(r => r.Split!.TownDeaths), cd = l.Sum(r => r.Split!.CountryDeaths);
            double tc = l.Sum(r => r.Split!.TownCases), cc = l.Sum(r => r.Split!.CountryCases);
            var ratio = l.Select(r => r.Split!.TownDeaths / r.Split.TownPop0 / Math.Max(1e-9, r.Split.CountryDeaths / Math.Max(1e-9, r.Split.CountryPop0))).OrderBy(x => x).ToList();
            return $"  {name}: {l.Count} outbreaks with a town ({tp / (tp + cp) * 100:F1}% of their people): town toll {td / tp * 100:F1}% of town people (infected {tc / tp * 100:F0}%), " +
                   $"country toll {cd / cp * 100:F1}% (infected {cc / cp * 100:F0}%); town {td / Math.Max(1e-9, td + cd) * 100:F0}% of the dead; median province town:country toll ratio {ratio[ratio.Count / 2]:F1}\n";
        }
        string a = Part(first, "first wave"), b = Part(recs.Where(r => !first.Contains(r)), "later outbreaks");
        if (a.Length + b.Length == 0) return "";
        sb.Append(a.Replace("\\n", "\n")).Append(b.Replace("\\n", "\n"));
        var upland = first.Where(r => r.Split != null && r.Split.TownPop0 > 0 && r.Split.CountryDeaths / r.Split.CountryPop0 < 0.02).ToList();
        sb.AppendLine($"  first-wave outbreaks that spared the country (under 2% dead) while striking a town: {upland.Count} of {first.Count(r => r.Split != null && r.Split.TownPop0 > 0)}");
        return sb.ToString();
    }

    /// <summary>First ports struck on the Black Sea and the Mediterranean, and how long Europe took, in days from the first arrival.</summary>
    string PortsReport()
    {
        var sb = new StringBuilder();
        var map = sim.Map;
        if (!map.HasCoordinates) return "";
        string Sea(int p)
        {
            var pd = map.Provinces[p];
            if (!pd.Coastal || pd.Lat == null || pd.Lon == null) return "";
            double la = pd.Lat.Value, lo = pd.Lon.Value;
            if (la >= 40.5 && la <= 47.5 && lo >= 27 && lo <= 42) return "Black Sea";
            if (la >= 30 && la <= 46 && lo >= -6 && lo <= 36) return "Mediterranean";
            return "";
        }
        for (int d = 0; d < sim.Data.Diseases.Count; d++)
        {
            var def = sim.Data.Diseases[d];
            var ds = sim.DiseaseStateOf(d);
            if (def.Endemic || ds.FirstArrivalDay < 0) continue;
            sb.AppendLine($"  The {def.Name} at the Black Sea and the Mediterranean (days from the first arrival):");
            foreach (var sea in new[] { "Black Sea", "Mediterranean" })
            {
                var l = Enumerable.Range(0, map.Count).Where(p => firstStart[d][p] >= 0 && Sea(p) == sea).OrderBy(p => firstStart[d][p]).ToList();
                if (l.Count == 0) { sb.AppendLine($"    {sea}: no port struck"); continue; }
                int f = l[0];
                sb.AppendLine($"    {sea}: first port {sim.ProvinceName(f)} on day {firstStart[d][f] - ds.FirstArrivalDay}; 10th on day {firstStart[d][l[Math.Min(9, l.Count - 1)]] - ds.FirstArrivalDay}; {l.Count} ports struck");
            }
            var eu = Enumerable.Range(0, map.Count).Where(p => firstStart[d][p] >= 0 && Continent(p) == "Europe").Select(p => firstStart[d][p] - ds.FirstArrivalDay).OrderBy(x => x).ToList();
            if (eu.Count > 0)
                sb.AppendLine($"    Europe (box): {eu.Count} provinces struck; days to 10% / 50% / 90% of them: {eu[eu.Count / 10]} / {eu[eu.Count / 2]} / {eu[eu.Count * 9 / 10]}");
        }
        return sb.ToString();
    }

    string ContinentReport()
    {
        var sb = new StringBuilder();
        var defs = sim.Data.Diseases;
        sb.AppendLine();
        sb.AppendLine("First arrival by continent (year, route, and the continent it came from when by sea or land):");
        for (int d = 0; d < defs.Count; d++)
        {
            sb.AppendLine($"  {defs[d].Name}:");
            foreach (var g in firstByContinent.Where(k => k.Key.Item1 == d).OrderBy(k => k.Value.Day))
                sb.AppendLine($"    {g.Key.Item2,-28} {new Date(g.Value.Day).Year} {g.Value.Route,-9} {(g.Value.From.Length > 0 ? "from " + g.Value.From : ""),-28} first at {sim.ProvinceName(g.Value.Province)}");
            var seen = firstByContinent.Where(k => k.Key.Item1 == d).Select(k => k.Key.Item2).ToHashSet();
            var all = new[] { "Europe", "Volga and Pontic steppe", "Iran", "North China", "North India", "West Asia", "Africa", "Central Asia", "South Asia", "East Asia", "South-East Asia", "North Asia", "North America", "Mesoamerica and Caribbean", "South America", "Greenland", "Iceland", "Oceania" };
            var none = all.Where(c => !seen.Contains(c)).ToList();
            if (none.Count > 0) sb.AppendLine($"    not reached: {string.Join(", ", none)}");
            sb.Append("    provinces first struck by year since the start:");
            for (int y = 0; y < 40; y++) { if (y > 0 && y % 10 == 0 && struckByYear[d, y] == 0 && struckByYear[d, y - 1] == 0) break; sb.Append(' ').Append(struckByYear[d, y]); }
            sb.AppendLine();
        }
        return sb.ToString();
    }

    /// <summary>What a land province's town and country can feed of a carrier, by percentile, at the start and at the end.</summary>
    string CarrierFeedLine(string when)
    {
        var sb = new StringBuilder();
        for (int d = 0; d < sim.Data.Diseases.Count; d++)
        {
            if (sim.Data.Diseases[d].CarrierR0 <= 0) continue;
            var land = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 0).ToList();
            string Pct(Func<int, double> f)
            {
                var v = land.Select(f).OrderBy(x => x).ToArray();
                return $"p10 {v[v.Length / 10]:F2}, p25 {v[v.Length / 4]:F2}, median {v[v.Length / 2]:F2}, p75 {v[v.Length * 3 / 4]:F2}, p90 {v[v.Length * 9 / 10]:F2}";
            }
            sb.AppendLine($"  carrier feed of the {sim.Data.Diseases[d].Name} {when}: {land.Count} provinces; town {Pct(p => sim.CarrierFeedNow(d, p).Town)}; country {Pct(p => sim.CarrierFeedNow(d, p).Country)}; town people (thousands) {Pct(p => sim.CarrierFeedNow(d, p).TownPeople)}");
        }
        return sb.ToString();
    }

    string startFeed = "";

    public DiseaseStats(Simulation sim)
    {
        this.sim = sim;
        startYear = sim.Date.Year;
        int nd = sim.Data.Diseases.Count, n = sim.Map.Count;
        firstStart = new int[nd][];
        popAtArrival = new double[nd][];
        for (int d = 0; d < nd; d++) { firstStart[d] = Enumerable.Repeat(-1, n).ToArray(); }
        sim.OutbreakObserver = Observe;
        startFeed = CarrierFeedLine("at the start");
    }

    void Observe(Outbreak o, OutbreakPhase phase)
    {
        if (phase == OutbreakPhase.Started)
        {
            var byClass = new double[sim.Data.PopClasses.Count];
            foreach (var g in sim.State.Provinces[o.Province].Pops) byClass[g.Class] += g.Size;
            popAtStart[o] = byClass;
            if (popAtArrival[o.Disease] == null)
                popAtArrival[o.Disease] = Enumerable.Range(0, sim.Map.Count).Select(p => sim.Map.Provinces[p].Sea ? 0 : sim.TotalPop(p)).ToArray();
            if (lastEnd.TryGetValue((o.Disease, o.Province), out int le))
                restarts.Add((o.StartDay - le, false, (int)o.Route));
            if (firstStart[o.Disease][o.Province] < 0)
            {
                firstStart[o.Disease][o.Province] = o.StartDay;
                int yr = new Date(o.StartDay).Year - startYear;
                if (yr >= 0 && yr < 40) struckByYear[o.Disease, yr]++;
                string cont = Continent(o.Province);
                if (!firstByContinent.ContainsKey((o.Disease, cont)))
                    firstByContinent[(o.Disease, cont)] = (o.StartDay, o.Route, o.Province, o.Source >= 0 ? Continent(o.Source) : "");
            }
            if (o.Country >= 0)
            {
                if (!openWaves.TryGetValue((o.Disease, o.Country), out var w))
                    openWaves[(o.Disease, o.Country)] = w = new CWave { Country = o.Country, Disease = o.Disease, Start = o.StartDay, Pop = sim.CountryPopulation(o.Country) };
                w.N++;
            }
            return;
        }
        if (sim.Data.Diseases[o.Disease].CarrierR0 > 0 && o.Split is { Carried: true } cs)
        {
            var (fT, fC, _) = sim.CarrierFeedNow(o.Disease, o.Province);
            var (sT, sC, _) = sim.CarrierStockNow(o.Disease, o.Province);
            endNotes.Add(new EndNote(o.Province, o.StartDay, sim.State.Day, fT > 0 ? sT / fT : 0, fC > 0 ? sC / fC : 0, cs.TownQ + cs.CountryQ,
                (cs.TownSick + cs.CountrySick) * 1000, sim.CarrierWindow(sim.Data.Diseases[o.Disease], o.Province), firstStart[o.Disease][o.Province] == o.StartDay));
            lastEnd[(o.Disease, o.Province)] = sim.State.Day;
        }
        if (o.Country >= 0 && openWaves.TryGetValue((o.Disease, o.Country), out var cw))
        {
            cw.Deaths += o.Deaths;
            if (--cw.N <= 0) { cw.End = sim.State.Day; closedWaves.Add(cw); openWaves.Remove((o.Disease, o.Country)); }
        }
        { var key = (o.Disease, o.Province); peakShare[key] = Math.Max(peakShare.GetValueOrDefault(key), o.PeakInfected); }
        popAtStart.Remove(o, out var pop0);
        done.Add(new Rec(o.Disease, o.Province, o.Country, o.StartDay, sim.State.Day, o.PeakDay, o.Route, o.Source, o.Deaths, o.Pop0, o.S0,
                         o.DeathsByClass.ToArray(), pop0 ?? new double[sim.Data.PopClasses.Count], o.Split == null ? null : new OutbreakSplit
                         { TownPop0 = o.Split.TownPop0, CountryPop0 = o.Split.CountryPop0, TownDeaths = o.Split.TownDeaths, CountryDeaths = o.Split.CountryDeaths, TownCases = o.Split.TownCases, CountryCases = o.Split.CountryCases, TownS0 = o.Split.TownS0, CountryS0 = o.Split.CountryS0 }));
        starts.Add(((new Date(o.StartDay).Year - startYear) / 10, o.Disease, o.Pop0 > 0 && o.Deaths / o.Pop0 >= 0.01));
    }

    readonly Dictionary<(int Army, int Disease, int Until), double> armyLosses = new();
    readonly Dictionary<int, (double Ms, int Days)> msByYear = new();

    /// <summary>Called after every tick: follows infected armies (their records disappear when the infection ends).</summary>
    public void DayTick()
    {
        foreach (var x in sim.State.Epidemics.Armies) armyLosses[(x.ArmyId, x.Disease, x.Until)] = x.MenLost;
        quarantineDays += sim.State.Epidemics.Quarantine.Count;
        days++;
    }

    long quarantineDays, days;

    /// <summary>Receives the profiler's timings; keeps the disease system's time per year.</summary>
    public void Profile(string section, double ms)
    {
        if (section != "disease") return;
        int y = sim.Date.Year;
        var (t, n) = msByYear.GetValueOrDefault(y);
        msByYear[y] = (t + ms, n + 1);
    }

    public void YearTick()
    {
        int y = sim.Date.Year;
        if ((y - startYear) % 10 == 0) popByDecade.Add((y, sim.State.Provinces.Sum(p => p.Pops.Sum(g => g.Size))));
    }

    /// <summary>Closes outbreaks still running at the end so their deaths count.</summary>
    void Flush()
    {
        foreach (var o in sim.State.Epidemics.Active.ToList())
        {
            if (!popAtStart.ContainsKey(o)) continue;
            Observe(o, OutbreakPhase.Ended);
        }
    }

    public string Report(double popStart)
    {
        Flush();
        var sb = new StringBuilder();
        var defs = sim.Data.Diseases;
        double kmpx = sim.Data.DiseaseDefines.KmPerPixel;
        int decades = popByDecade.Count;
        sb.AppendLine();
        sb.AppendLine("Epidemics by decade (outbreaks started: all / killing at least 1%; deaths in thousands; pop in millions at the decade's end)");
        sb.Append("decade      ");
        foreach (var d in defs.All) sb.Append($"{d.Name,-30}");
        sb.AppendLine("pop");
        for (int k = 0; k < Math.Max(decades, 1); k++)
        {
            int y0 = startYear + k * 10;
            sb.Append($"{y0}-{y0 + 9}   ");
            for (int d = 0; d < defs.Count; d++)
            {
                int all = starts.Count(s => s.Decade == k && s.Disease == d);
                int sig = starts.Count(s => s.Decade == k && s.Disease == d && s.Significant);
                double deaths = done.Where(r => r.Disease == d && (new Date(r.Start).Year - startYear) / 10 == k).Sum(r => r.Deaths);
                sb.Append($"{all,5} / {sig,-5} {deaths,9:F0}k dead     ");
            }
            double pop = k + 1 < popByDecade.Count ? popByDecade[k + 1].Pop : sim.State.Provinces.Sum(p => p.Pops.Sum(g => g.Size));
            sb.AppendLine($"{pop / 1000:F2}M");
        }

        for (int d = 0; d < defs.Count; d++)
        {
            var def = defs[d];
            var ds = sim.DiseaseStateOf(d);
            sb.AppendLine();
            sb.AppendLine($"== {def.Name}");
            if (ds.FirstArrivalDay < 0) { sb.AppendLine("  never arrived"); continue; }
            int fp = ds.FirstArrivalProvince;
            int owner = sim.State.Provinces[fp].Owner;
            sb.AppendLine($"  first outbreak {new Date(ds.FirstArrivalDay)} ({new Date(ds.FirstArrivalDay).Year - startYear} years in) at {sim.ProvinceName(fp)} ({fp}), " +
                          $"{(owner >= 0 ? sim.CountryName(owner) : "unowned")}{(sim.Map.Provinces[fp].Coastal ? ", a port" : "")}; established: {ds.Established}");
            var recs = done.Where(r => r.Disease == d).ToList();
            var routes = recs.GroupBy(r => r.Route).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}");
            sb.AppendLine($"  outbreaks {recs.Count} ({string.Join(", ", routes)}), {recs.Count(r => r.Deaths / Math.Max(1e-9, r.Pop0) >= 0.01)} killed 1% or more; deaths {recs.Sum(r => r.Deaths) / 1000:F2}M");

            // Spread of the first pandemic: share of the land's population reached over time.
            var pop0 = popAtArrival[d];
            if (pop0 != null)
            {
                double land = pop0.Sum();
                var reached = Enumerable.Range(0, sim.Map.Count).Where(p => firstStart[d][p] >= 0).OrderBy(p => firstStart[d][p]).ToList();
                double acc = 0;
                var marks = new[] { 0.01, 0.25, 0.5, 0.75, 0.9 };
                var when = new int[marks.Length];
                int mi = 0;
                var line = new StringBuilder("  first sweep reached ");
                foreach (int p in reached)
                {
                    acc += pop0[p];
                    while (mi < marks.Length && acc >= marks[mi] * land)
                    {
                        when[mi] = firstStart[d][p];
                        line.Append($"{marks[mi] * 100:F0}% of people after {(firstStart[d][p] - ds.FirstArrivalDay) / 365.0:F1}y, ");
                        mi++;
                    }
                }
                line.Append($"in all {acc / land * 100:F0}% of people by the end");
                if (mi == marks.Length) line.Append($"; 1% to 90% took {(when[^1] - when[0]) / 365.0:F1}y");
                sb.AppendLine(line.ToString());

                // Hop speeds: distance between province centres over days between starts.
                foreach (var route in new[] { OutbreakRoute.Land, OutbreakRoute.Sea })
                {
                    var speeds = recs.Where(r => r.Route == route && r.Source >= 0 && firstStart[d][r.Province] == r.Start)
                        .Select(r =>
                        {
                            int sd = firstStart[d][r.Source];
                            int days = Math.Max(1, r.Start - sd);
                            return sim.Map.CenterDistance(r.Source, r.Province) * kmpx / days;
                        }).OrderBy(x => x).ToList();
                    if (speeds.Count > 0)
                        sb.AppendLine($"  {route,-4} hops (first infections): {speeds.Count}, km/day median {speeds[speeds.Count / 2]:F1}, " +
                                      $"mean {speeds.Average():F1}, p10 {speeds[speeds.Count / 10]:F1}, p90 {speeds[speeds.Count * 9 / 10]:F1}");
                }

                // First wave mortality, overall and by place.
                var first = recs.Where(r => firstStart[d][r.Province] == r.Start).ToList();
                double firstDeaths = first.Sum(r => r.Deaths);
                sb.AppendLine($"  first wave: {firstDeaths / 1000:F2}M dead = {firstDeaths / land * 100:F1}% of the land's people at arrival " +
                              $"({first.Count} provinces struck of {pop0.Count(x => x > 0)})");
                double reachedPeople = first.Sum(r => r.Pop0);
                sb.AppendLine($"  toll among the reached: {firstDeaths / Math.Max(1, reachedPeople) * 100:F1}% of the {reachedPeople / 1000:F1}M people in the {first.Count} provinces struck; people never reached {(1 - acc / land) * 100:F0}%; introductions asked of the gate {sim.SeedsTried}, taken {sim.SeedsTaken}" +
                              (sim.SeedsTried > 0 ? $" ({sim.SeedsTaken * 100.0 / sim.SeedsTried:F0}%)" : ""));
                sb.Append(TownCountryReport(d, first, recs));
                sb.Append(RegionTollReport(d, first, pop0));
                if (sim.Data.Diseases[d].CarrierR0 > 0 || sim.Data.Diseases[d].SeasonWindowC.Count >= 5) sb.Append(CarrierDiagnostics(d, first, pop0));
                var tolls = Enumerable.Range(0, sim.Map.Count).Where(p => pop0[p] > 0)
                    .Select(p => (Pop: pop0[p], Toll: first.FirstOrDefault(r => r.Province == p) is { } r ? r.Deaths / r.Pop0 : 0.0))
                    .OrderBy(x => x.Toll).ToList();
                double Pct(double q)
                {
                    double target = q * land, a = 0;
                    foreach (var t in tolls) { a += t.Pop; if (a >= target) return t.Toll; }
                    return tolls[^1].Toll;
                }
                sb.AppendLine($"  first-wave toll by province (people-weighted): p10 {Pct(0.1) * 100:F0}%, p25 {Pct(0.25) * 100:F0}%, median {Pct(0.5) * 100:F0}%, " +
                              $"p75 {Pct(0.75) * 100:F0}%, p90 {Pct(0.9) * 100:F0}%; spared (<5%) {tolls.Where(t => t.Toll < 0.05).Sum(t => t.Pop) / land * 100:F0}% of people, " +
                              $"over 50%: {tolls.Where(t => t.Toll > 0.5).Sum(t => t.Pop) / land * 100:F0}%");
                // Dense versus sparse places.
                var dens = first.Select(r => (r, Dens: r.Pop0 / Math.Clamp(sim.Map.Provinces[r.Province].Area / sim.Map.MeanLandArea, 0.4, 2.5))).OrderBy(x => x.Dens).ToList();
                if (dens.Count >= 10)
                {
                    var lo = dens.Take(dens.Count / 5).ToList();
                    var hi = dens.Skip(dens.Count * 4 / 5).ToList();
                    sb.AppendLine($"  first-wave toll in the sparsest fifth {lo.Sum(x => x.r.Deaths) / lo.Sum(x => x.r.Pop0) * 100:F0}%, densest fifth {hi.Sum(x => x.r.Deaths) / hi.Sum(x => x.r.Pop0) * 100:F0}%");
                }
                // By class.
                var cls = sim.Data.PopClasses;
                var parts = new List<string>();
                for (int c = 0; c < cls.Count; c++)
                {
                    double dead = first.Sum(r => r.DeathsByClass.Length > c ? r.DeathsByClass[c] : 0);
                    double had = first.Sum(r => r.PopByClass0.Length > c ? r.PopByClass0[c] : 0);
                    if (had > 0) parts.Add($"{cls[c].Name} {dead / had * 100:F0}%");
                }
                sb.AppendLine($"  first-wave toll where struck, by class: {string.Join(", ", parts)} (all {first.Sum(r => r.Deaths) / Math.Max(1e-9, first.Sum(r => r.Pop0)) * 100:F0}%)");
                var sigFirst = first.Where(r => r.Deaths / r.Pop0 >= 0.01).ToList();
                if (sigFirst.Count > 0)
                {
                    var len = sigFirst.Select(r => r.End - r.Start).OrderBy(x => x).ToList();
                    var rise = sigFirst.Select(r => r.Peak - r.Start).OrderBy(x => x).ToList();
                    sb.AppendLine($"  local wave (first wave, killing 1%+): start to peak median {rise[rise.Count / 2] / 30.0:F1} months " +
                                  $"(p10 {rise[rise.Count / 10] / 30.0:F1}, p90 {rise[rise.Count * 9 / 10] / 30.0:F1}); start to last case median {len[len.Count / 2] / 30.0:F1} months " +
                                  $"(p10 {len[len.Count / 10] / 30.0:F1}, p90 {len[len.Count * 9 / 10] / 30.0:F1})");
                    var peakMonths = sigFirst.GroupBy(r => new Date(r.Peak).Month).OrderBy(g => g.Key).Select(g => $"{Date.MonthNames[g.Key - 1][..3]} {g.Count() * 100 / sigFirst.Count}%");
                    sb.AppendLine($"  month of the local peak: {string.Join(" ", peakMonths)}");
                }
            }

            // Recurrence, by province and by country (outbreaks in a country within a year of each other are one wave).
            const double sigToll = 0.02;
            var byProv = recs.Where(r => r.Deaths / Math.Max(1e-9, r.Pop0) >= sigToll).GroupBy(r => r.Province)
                .Select(g => g.OrderBy(r => r.Start).ToList()).ToList();
            var intervals = byProv.SelectMany(l => l.Zip(l.Skip(1), (a, b) => (b.Start - a.Start) / 365.0)).OrderBy(x => x).ToList();
            if (intervals.Count > 0)
                sb.AppendLine($"  recurrence in a province (outbreaks killing 2%+): {intervals.Count} intervals, median {intervals[intervals.Count / 2]:F1}y, " +
                              $"p25 {intervals[intervals.Count / 4]:F1}y, p75 {intervals[intervals.Count * 3 / 4]:F1}y");
            // The same by century: history has a province struck every 10-12 years in the fourteenth century and
            // every 30 or more by the seventeenth, with absences of a century for some (Cohn 2008, Dyer 1989).
            var cent = byProv.SelectMany(l => l.Zip(l.Skip(1), (a, b) => (Cent: (new Date(b.Start).Year - startYear) / 100, Years: (b.Start - a.Start) / 365.0)))
                .GroupBy(x => x.Cent).OrderBy(g => g.Key)
                .Select(g => { var v = g.Select(x => x.Years).OrderBy(x => x).ToList(); return $"{startYear + g.Key * 100}s {v.Count} x median {v[v.Count / 2]:F0}y (p75 {v[v.Count * 3 / 4]:F0})"; });
            sb.AppendLine($"  recurrence in a province by century: {string.Join(", ", cent)}");
            var byWave = byProv.SelectMany(l => l.Select((r, i) => (Wave: i + 1, Toll: r.Deaths / r.Pop0))).GroupBy(x => Math.Min(x.Wave, 5))
                .OrderBy(g => g.Key).Select(g => $"{(g.Key == 5 ? "5+" : g.Key.ToString())}: {g.Count()} x {g.Average(x => x.Toll) * 100:F1}%");
            sb.AppendLine($"  mean toll of a province's nth outbreak (2%+): {string.Join(", ", byWave)}");
            // Later outbreaks (after a province's first) by century and by how full the land was: does the plague's force
            // follow density, immunity and contact as the people thin out? S0: share not immune at the start.
            var firstOf = recs.GroupBy(r => r.Province).ToDictionary(g => g.Key, g => g.Min(r => r.Start));
            var later = recs.Where(r => r.Start > firstOf[r.Province] && r.Pop0 > 0).ToList();
            foreach (var g in later.GroupBy(r => (new Date(r.Start).Year - startYear) / 100).OrderBy(g => g.Key))
            {
                var sig = g.Where(r => r.Deaths / r.Pop0 >= sigToll).ToList();
                sb.AppendLine($"  later outbreaks {startYear + g.Key * 100}-{startYear + g.Key * 100 + 99}: {g.Count()} started ({g.Count(r => r.Route == OutbreakRoute.Reservoir)} reintroduced), " +
                              $"{sig.Count} killed 2%+, their mean toll {(sig.Count > 0 ? sig.Average(r => r.Deaths / r.Pop0) * 100 : 0):F1}%, " +
                              $"share not immune at the start {(sig.Count > 0 ? sig.Average(r => r.S0) * 100 : 0):F0}%; by people against capacity at the start: " +
                              string.Join(", ", new[] { (0.0, 0.1), (0.1, 0.2), (0.2, 0.35), (0.35, 9.0) }.Select(b =>
                              {
                                  var x = sig.Where(r => { double c = sim.PopCapacity(r.Province); double u = c > 0 ? r.Pop0 / c : 0; return u >= b.Item1 && u < b.Item2; }).ToList();
                                  return $"{b.Item1 * 100:F0}-{(b.Item2 > 1 ? "" : (b.Item2 * 100).ToString("F0"))}% {x.Count} x {(x.Count > 0 ? x.Average(r => r.Deaths / r.Pop0) * 100 : 0):F1}%";
                              })));
            }

            // The pool at risk against the interval since the place's last outbreak (round two, stage 1). History:
            // at 10-20 years the dead are the children born since (Pisa 1374, 80% aged twelve or under) and the
            // share falling ill drops to a tenth or a twentieth (Avignon); at 40 years and more nearly everybody is
            // new again (Nonantola 1630 peaks at 40-60).
            // Between real epidemics, not fizzles: an outbreak that killed almost nobody leaves almost nobody immune,
            // so counting it would say a place is still susceptible when nothing has happened to it.
            var prevOf = new Dictionary<(int, int), double>();
            foreach (var l in byProv)
                for (int i = 1; i < l.Count; i++) prevOf[(l[i].Province, l[i].Start)] = (l[i].Start - l[i - 1].Start) / 365.0;
            var gapped = byProv.SelectMany(l => l.Skip(1)).Where(r => prevOf.ContainsKey((r.Province, r.Start))).ToList();
            if (gapped.Count > 0)
                sb.AppendLine("  epidemics (2%+) by the years since the place's last one: " + string.Join(", ",
                    new[] { (0.0, 10.0), (10.0, 20.0), (20.0, 40.0), (40.0, 1e9) }.Select(b =>
                    {
                        var x = gapped.Where(r => prevOf[(r.Province, r.Start)] >= b.Item1 && prevOf[(r.Province, r.Start)] < b.Item2).ToList();
                        return $"{b.Item1:F0}-{(b.Item2 > 1e8 ? "" : b.Item2.ToString("F0"))}y {x.Count} x not immune " +
                               $"{(x.Count > 0 ? x.Average(r => r.S0) * 100 : 0):F0}%, toll {(x.Count > 0 ? x.Average(r => r.Deaths / r.Pop0) * 100 : 0):F1}%";
                    })));
            // Where it could come back from now (round two, stage 3), and how it came back over the run.
            var foci = sim.LocalFoci(d);
            sb.AppendLine($"  at the end: {foci.Places} places still count as local foci ({foci.TownPeople:F0}k town people); " +
                          "introductions by route " + string.Join(" ", recs.GroupBy(r => r.Route).OrderBy(g => (int)g.Key).Select(g => $"{g.Key} {g.Count()}")));

            var countryWaves = new List<(int Country, int Start, int End, double Deaths, int Wave)>();
            foreach (var g in recs.Where(r => r.Country >= 0).GroupBy(r => r.Country))
            {
                var list = g.OrderBy(r => r.Start).ToList();
                int ws = list[0].Start, we = list[0].End, n = 0;
                double dead = 0;
                foreach (var r in list)
                {
                    if (r.Start > we + 365)
                    {
                        countryWaves.Add((g.Key, ws, we, dead, ++n));
                        ws = r.Start; dead = 0;
                    }
                    we = Math.Max(we, r.End);
                    dead += r.Deaths;
                }
                countryWaves.Add((g.Key, ws, we, dead, ++n));
            }
            var cw = countryWaves.Where(w => w.Deaths >= 1).GroupBy(w => w.Country).Select(g => g.OrderBy(w => w.Start).ToList()).ToList();
            var cint = cw.SelectMany(l => l.Zip(l.Skip(1), (a, b) => (b.Start - a.Start) / 365.0)).OrderBy(x => x).ToList();
            if (cint.Count > 0)
                sb.AppendLine($"  recurrence in a country (waves killing 1000+): {cint.Count} intervals, median {cint[cint.Count / 2]:F1}y, " +
                              $"p25 {cint[cint.Count / 4]:F1}y, p75 {cint[cint.Count * 3 / 4]:F1}y");
            // Waves by country, as a share of the country's people when the wave began.
            var waves = closedWaves.Where(w => w.Disease == d && w.Pop > 0 && w.Deaths / w.Pop >= 0.005)
                .GroupBy(w => w.Country).Select(g => g.OrderBy(w => w.Start).ToList()).ToList();
            var wint = waves.SelectMany(l => l.Zip(l.Skip(1), (a, b) => (b.Start - a.Start) / 365.0)).OrderBy(x => x).ToList();
            var wtoll = waves.SelectMany(l => l.Select((w, i) => (N: Math.Min(i + 1, 5), Toll: w.Deaths / w.Pop))).GroupBy(x => x.N).OrderBy(g => g.Key)
                .Select(g => $"{(g.Key == 5 ? "5+" : g.Key.ToString())}: {g.Count()} x {g.Average(x => x.Toll) * 100:F1}% (median {g.Select(x => x.Toll).OrderBy(x => x).ElementAt(g.Count() / 2) * 100:F1}%)");
            if (wint.Count > 0)
                sb.AppendLine($"  country waves killing 0.5%+ of its people: interval median {wint[wint.Count / 2]:F1}y (p25 {wint[wint.Count / 4]:F1}, p75 {wint[wint.Count * 3 / 4]:F1}); " +
                              $"toll by wave: {string.Join(", ", wtoll)}");
            var armies = armyLosses.Where(kv => kv.Key.Disease == d).ToList();
            sb.AppendLine($"  armies infected: {armies.Count}, men lost {armies.Sum(kv => kv.Value):F0}");
        }
        if (days > 0)
            sb.AppendLine($"Port quarantines: on average {quarantineDays / (double)days:F1} countries at a time");
        if (msByYear.Count > 0)
        {
            var worst = msByYear.Where(kv => kv.Value.Days >= 300).DefaultIfEmpty(msByYear.First()).OrderByDescending(kv => kv.Value.Ms / kv.Value.Days).First();
            sb.AppendLine();
            sb.AppendLine($"Disease system time: mean {msByYear.Values.Sum(v => v.Ms) / msByYear.Values.Sum(v => v.Days):F3} ms/day; " +
                          $"worst year {worst.Key}: {worst.Value.Ms / worst.Value.Days:F3} ms/day");
        }
        sb.AppendLine(); sb.Append(startFeed); sb.Append(CarrierFeedLine("at the end"));
        sb.Append(ContinentReport());
        sb.Append(PortsReport());
        sb.Append(FrontReport());
        return sb.ToString();
    }
}
