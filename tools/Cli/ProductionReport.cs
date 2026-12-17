using System.Globalization;
using Sim;
using Sim.Data;

/// <summary>
/// Production (docs/design/production.md, stage P1: crops by farming system) for the CLI. `production [--world earth]
/// [--mods production_crops_on] [--seed 1] [--years 0] [--every 10]` prints, at the start and every few years: by
/// region the people, crop hands, arable, days against custom, yields a hectare and a day, seed against gross and the
/// ration eaten; the farming systems in use; and England (on the earth map) as the measured case.
/// </summary>
static class ProductionReport
{
    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        int seed = opts.TryGetValue("seed", out var s) ? int.Parse(s) : 1;
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 0;
        int every = opts.TryGetValue("every", out var e) ? int.Parse(e) : 10;
        var sim = Simulation.NewGame(data, (ulong)seed);
        if (sim.ProductionHerdsOn) sim.HerdAcct = new HerdLog(sim.Map.Count, sim.Data.Beasts.Count); // the herds' flows since the start
        Console.WriteLine($"Production P1 {(sim.ProductionCropsOn ? "on" : "off")}; settlement {(sim.SettlementOn ? "on" : "off")}; seed {seed}");
        Assignment(sim);
        Report(sim);
        var gaz = GazetteerRegions(sim, opts, out var regionOf);
        if (gaz != null) Gazetteers(sim, gaz, null);
        if (regionOf != null) Extremes(sim, regionOf);
        if (opts.TryGetValue("explain", out var ex))
            foreach (var t in ex.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                int p = int.Parse(t, CultureInfo.InvariantCulture);
                var b = new Breakdown();
                double f = sim.NormalHarvestOf(p, b);
                Console.WriteLine($"province {p} {sim.ProvinceName(p)} ({(regionOf != null ? regionOf[p] : "")}): {sim.MainFarmingSystem(p).Id}, holds {sim.Data.CropNames(sim.HeldMask(p))}, " +
                                  $"people {F(sim.TotalPop(p), 1)}k need {F(sim.FoodNeed(p), 1)}k, land {F(sim.LandKha(p), 0)} kha arable {F(sim.State.Settlement?.Arable[p] ?? 0, 1)} pasture {F(sim.State.Settlement?.Pasture[p] ?? 0, 1)}, coast {F(sim.CoastKm(p), 0)} km");
                Console.WriteLine(b.Format("  normal harvest", f, 2, "k"));
                var jj = sim.Jobs(p);
                Console.WriteLine("  jobs: " + string.Join("; ", Enumerable.Range(0, jj.Slots.Length).Select(k =>
                    $"{jj.Slots[k].Source} ({jj.Slots[k].Origin}, food {F(jj.Slots[k].Food, 2)}) {F(jj.Filled[k], 1)}/{F(jj.Slots[k].Count, 1)}")));
            }
        var taken = new SortedDictionary<string, int>(StringComparer.Ordinal);
        sim.CropTakenUp += (p, c, yr) => { string k = sim.Data.CropDefs[c].Id; taken[k] = taken.GetValueOrDefault(k) + 1; };
        int start = sim.Date.Year;
        if (opts.TryGetValue("trace", out var tr)) { Trace(sim, tr, years); return 0; }
        if (opts.TryGetValue("track", out var tk)) { Track(sim, tk, years, opts.TryGetValue("track-n", out var tn) ? int.Parse(tn) : 3); return 0; }
        if (opts.TryGetValue("kind", out var kd)) { KindAt(sim, kd, opts.TryGetValue("top", out var tp) ? int.Parse(tp) : 25); return 0; }
        if (opts.ContainsKey("wage-terms")) { WageTerms(sim, years); return 0; }
        var (names, of) = PopAccountReport.Regions(sim);
        var first = new double[names.Length + 1, 4]; // ration × people, people over the first ten years, then the first year (England last)
        int firstMonths = 0;
        int eng = sim.State.Countries.FindIndex(c => c.Tag == "ENG");
        if (sim.ProductionCropsOn) ClassChecks(sim);
        // The land's food a head in a normal year at the start (net of seed): the 1337 ration the land gives, whatever
        // the first harvest's weather draws.
        var normal = new double[names.Length + 1, 2];
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            double pop = sim.TotalPop(p), food = sim.State.Provinces[p].NormalHarvest;
            normal[of[p], 0] += food; normal[of[p], 1] += pop;
            if (eng >= 0 && sim.State.Provinces[p].Owner == eng && sim.Latitude(p) <= 55.8) { normal[names.Length, 0] += food; normal[names.Length, 1] += pop; }
        }
        for (int k = 1; k <= years; k++)
        {
            int target = start + k;
            while (sim.Date.Year < target)
            {
                sim.Tick();
                if (!sim.Date.IsFirstOfMonth || sim.Date.Year >= start + 10 && !(sim.Date.Year == start + 10 && sim.Date.Month == 1)) continue;
                bool y1 = sim.Date.Year == start || sim.Date.Year == start + 1 && sim.Date.Month == 1;
                if (y1) firstMonths++;
                for (int p = 0; p < sim.Map.Count; p++)
                {
                    if (sim.Map.Provinces[p].Sea) continue;
                    double pop = sim.TotalPop(p), r = sim.State.Provinces[p].Ration;
                    first[of[p], 0] += r * pop; first[of[p], 1] += pop;
                    if (y1) { first[of[p], 2] += r * pop; first[of[p], 3] += pop; }
                    if (eng >= 0 && sim.State.Provinces[p].Owner == eng && sim.Latitude(p) <= 55.8)
                    {
                        first[names.Length, 0] += r * pop; first[names.Length, 1] += pop;
                        if (y1) { first[names.Length, 2] += r * pop; first[names.Length, 3] += pop; }
                    }
                }
            }
            if (k % every == 0 || k == years)
            {
                Console.WriteLine(); Report(sim);
                if (gaz != null) Gazetteers(sim, gaz, start);
                if (taken.Count > 0) Console.WriteLine("  crops taken up since 1337 (provinces): " + string.Join(", ", taken.Select(kv => $"{kv.Key} {kv.Value}")));
            }
        }
        if (years > 0)
        {
            Console.WriteLine();
            int last = Math.Min(start + years, start + 10) - 1;
            Console.WriteLine($"Wrong if (design §14 P1): the 1337 ration a head (England's 0.9–1.4; a region over a million people below 1.0 or above 1.8):");
            Console.WriteLine($"  judged on the rations eaten, mean of the months to {last} (the weather averaged); beside, those eaten in {start} (one draw of");
            Console.WriteLine($"  the weather) and the land's own food a head in a normal year at the start (before trade, net of seed)");
            for (int r = 0; r <= names.Length; r++)
            {
                if (first[r, 1] <= 0 || first[r, 3] <= 0 || normal[r, 1] <= 0) continue;
                double n0 = normal[r, 0] / normal[r, 1], m = first[r, 2] / first[r, 3], ten = first[r, 0] / first[r, 1], people = normal[r, 1];
                bool england = r == names.Length;
                bool Out(double x) => england ? x < 0.9 || x > 1.4 : people > 1000 && (x < 1.0 || x > 1.8);
                Console.WriteLine($"  {(england ? "England (ENG, south of 55.8°)" : names[r]),-28} {F(people, 0),8}k  to {last}: {F(ten, 2)}{(Out(ten) ? " WRONG" : "     ")}   in {start}: {F(m, 2)}{(Out(m) ? " (outside)" : "")}   land's normal: {F(n0, 2)}{(Out(n0) ? " (outside)" : "")}");
            }
        }
        return 0;
    }

    /// <summary>The crop classes' wrong-if conditions in a normal year at the start (design §14 P1).</summary>
    static void ClassChecks(Simulation sim)
    {
        double hands = 0, below = 0, above = 0, seedHigh = 0, overFloor = 0;
        double paddyG = 0, paddyA = 0, dryG = 0, dryA = 0;
        var worst = new List<(double Ratio, string What)>();
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            foreach (var c in sim.CropClasses(p))
            {
                if (c.Gross <= 0 || c.Area <= 0) continue;
                var s = c.System;
                hands += c.Hands;
                double y = Simulation.RangeYield(c); // at the system's own husbandry: know-how moves yields off the 1337 evidence
                if (s.LevelRange.Length == 2 && y < s.LevelRange[0]) { below += c.Hands; worst.Add((y / s.LevelRange[0], $"{sim.ProvinceName(p)} {s.Id} {F(y, 2)}/ha (u {F(c.U, 2)}, climate {F(c.Climate, 2)}, technique {F(c.Technique, 2)})")); }
                if (s.LevelRange.Length == 2 && y > s.LevelRange[1]) above += c.Hands;
                if (c.Seed > 0.4 * c.Gross || c.SeedNeed > 0.4 * c.Gross) seedHigh += c.Hands;
                double normalDay = c.Level * c.Climate * c.Soil * c.Technique / Math.Max(1e-9, c.Days);
                if (c.OutputPerDay > s.FloorOutput * normalDay * (1 + 1e-9)) overFloor += c.Hands;
                if (s.Water == "paddy") { paddyG += c.Gross; paddyA += c.Area; }
                else if (s.Id.StartsWith("dry_grain", StringComparison.Ordinal)) { dryG += c.Gross; dryA += c.Area; }
            }
        }
        string Share(double x) => hands > 0 ? $"{F(100 * x / hands, 1)}% of crop hands" : "-";
        Console.WriteLine($"Wrong if (design §14 P1), the crop classes in a normal year at the start:");
        Console.WriteLine($"  yield a hectare (at technique 1) below the system's range: {Share(below)}; above: {Share(above)}");
        foreach (var (_, what) in worst.OrderBy(x => x.Ratio).Take(5)) Console.WriteLine($"    {what}");
        Console.WriteLine($"  seed above 40% of gross: {Share(seedHigh)}");
        Console.WriteLine($"  output a day above the floor's bound (floor_output × the system's normal): {Share(overFloor)}");
        Console.WriteLine($"  rice a hectare {(paddyA > 0 ? F(paddyG / paddyA, 2) : "-")} against dry grain {(dryA > 0 ? F(dryG / dryA, 2) : "-")}{(paddyA > 0 && dryA > 0 && paddyG / paddyA < dryG / dryA ? "  WRONG" : "")}");
    }

    /// <summary>--trace: month by month for the lowest-sown provinces after a year (or the given index): seed, sown, food, ration.</summary>
    static void Trace(Simulation sim, string which, int years)
    {
        var picks = new List<int>();
        if (which != "true") picks.Add(int.Parse(which));
        else
        {
            var probe = SaveGame.Load(sim.Data, SaveGame.Serialize(sim), out _);
            for (int i = 0; i < 400; i++) probe.Tick();
            picks.AddRange(Enumerable.Range(0, probe.Map.Count).Where(p => !probe.Map.Provinces[p].Sea && probe.TotalPop(p) > 1)
                .OrderBy(p => probe.State.Production!.Sown[p]).Take(3));
        }
        foreach (int p in picks)
        {
            Console.WriteLine($"province {p} {sim.ProvinceName(p)}: {sim.MainFarmingSystem(p).Id}, harvest month {sim.HarvestMonth(p)}, sowing {sim.SowingMonth(p)}, climate {sim.ClimateOf(p)}, land factor {F(sim.LandFactor(p), 3)}, arable {F(sim.State.Settlement?.Arable[p] ?? 0, 1)} kha");
            var j = sim.Jobs(p);
            for (int i = 0; i < j.Slots.Length; i++)
                Console.WriteLine($"   slot {j.Slots[i].Source,-20} {j.Slots[i].Origin,-10} food {F(j.Slots[i].Food, 2)} count {F(j.Slots[i].Count, 2)} filled {F(j.Filled[i], 2)}");
            foreach (var c in sim.CropClasses(p))
                Console.WriteLine($"   class {c.System.Id}: area {F(c.Area, 2)} hands {F(c.Hands, 2)} u {F(c.U, 2)} gross {F(c.Gross, 2)} seed {F(c.Seed, 2)} net {F(c.Net, 2)}");
        }
        Console.WriteLine("date        prov  seed     sown  food     stores  ration  harvested  normal  pop");
        int end = sim.Date.Year + Math.Max(1, years);
        while (sim.Date.Year < end)
        {
            sim.Tick();
            if (!sim.Date.IsFirstOfMonth) continue;
            foreach (int p in picks)
            {
                var ps = sim.State.Provinces[p];
                Console.WriteLine($"{sim.Date}  {p,5} {F(sim.SeedStock(p), 2),7} {F(sim.State.Production?.Sown[p] ?? 0, 2),5} {F(ps.Food, 2),8} {F(ps.Stores, 2),7} {F(ps.Ration, 2),6} {F(ps.Harvested, 2),9} {F(ps.NormalHarvest, 2),7} {F(sim.TotalPop(p), 2),6}");
            }
        }
    }

    /// <summary>
    /// --track auto|p,p,…: year by year, read at each province's own harvest: its yield, harvest against normal, the herd
    /// (livestock units against what the land carries), the teams (oxen, horses), the draught's customary days, the
    /// ration, price and hunger, the beasts eaten in famine and the famine's deaths. "auto" picks the provinces with the
    /// most famine harvests in the run (ties by people); a list gives the same provinces to another run.
    /// </summary>
    static void Track(Simulation sim, string which, int years, int count)
    {
        int n = sim.Map.Count, k = sim.Data.Beasts.Count, start = sim.Date.Year;
        int Kind(string id) { for (int i = 0; i < k; i++) if (sim.Data.Beasts[i].Id == id) return i; return -1; }
        int ox = Kind("oxen"), horse = Kind("horses"), cattle = Kind("cattle"), sheep = Kind("sheep_goats");
        double Head(int p, int i) => i >= 0 ? sim.Beasts(p, i) : 0;
        double Eaten(int p) { var log = sim.HerdAcct; if (log == null) return 0; double e = 0; for (int i = 0; i < k; i++) e += log.FamineEaten[p * k + i]; return e; }
        var rows = new List<(int P, string Line)>();
        var famine = new int[n];
        var eaten0 = new double[n];
        double threshold = sim.D.FamineThreshold;
        int end = start + Math.Max(1, years);
        while (sim.Date.Year < end)
        {
            sim.Tick();
            if (!sim.Date.IsFirstOfMonth) continue;
            int month = sim.Date.Month;
            for (int p = 0; p < n; p++)
            {
                if (sim.Map.Provinces[p].Sea || sim.HarvestMonth(p) != month || sim.TotalPop(p) <= 1e-9) continue;
                var ps = sim.State.Provinces[p];
                double cover = 0, area = 0, sown = sim.State.Production?.Sown.Length > p ? sim.State.Production.Sown[p] : 0;
                foreach (var c in sim.CropClasses(p)) if (c.System.DraughtHead > 0) { cover += c.DraughtDays * c.Area; area += c.Area; }
                double e = Eaten(p), ate = e - eaten0[p];
                eaten0[p] = e;
                if (ps.Hunger >= threshold) famine[p]++;
                rows.Add((p, $"{sim.Date.Year,4} {p,5} {F(ps.HarvestFactor, 2),5} {F(ps.NormalHarvest > 0 ? ps.Harvested / ps.NormalHarvest : 0, 2),5} " +
                    $"{F(sim.Herd(p), 1),8} {F(sim.HerdTargetLu(p), 1),8} {F(Head(p, ox), 1),7} {F(Head(p, horse), 1),7} {F(Head(p, cattle), 1),7} {F(Head(p, sheep), 1),8} " +
                    $"{F(area > 0 ? cover / area : 1, 3),6} {F(sown, 2),5} {F(ps.Ration, 2),6} {F(ps.FoodPrice, 2),5} {F(ps.Hunger, 2),5} {F(ate, 1),7} {F(ps.FamineDeathsLastYear, 2),6} {F(sim.TotalPop(p), 1),7}"));
            }
        }
        var picks = which == "auto"
            ? Enumerable.Range(0, n).Where(p => famine[p] > 0).OrderByDescending(p => famine[p]).ThenByDescending(p => sim.TotalPop(p)).Take(count).ToList()
            : which.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(t => int.Parse(t, CultureInfo.InvariantCulture)).ToList();
        Console.WriteLine($"Tracked (famine harvests in {years} years): " + string.Join(", ", picks.Select(p => $"{p} {sim.ProvinceName(p)} {sim.MainFarmingSystem(p).Id} ({famine[p]})")));
        Console.WriteLine("year  prov  yield  harv  herd kLU  carries   oxen k horses k cattle k  sheep k  draught sown  ration price hunger eaten k deaths  pop k");
        foreach (int p in picks)
        {
            foreach (var r in rows) if (r.P == p) Console.WriteLine(r.Line);
            Console.WriteLine();
        }
        int all = 0, provs = 0;
        for (int p = 0; p < n; p++) if (!sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 0) { all += famine[p]; provs++; }
        Console.WriteLine($"famine harvests: {all} of about {provs * years} province-years");
    }

    /// <summary>The world's farming map against geography's assignment: ids the data lacks, and where the two differ.</summary>
    static void Assignment(Simulation sim)
    {
        var data = sim.Data;
        var land = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && !sim.Map.Provinces[p].Impassable).ToList();
        var main = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (int p in land) { string id = sim.MainFarmingSystem(p).Id; main[id] = main.GetValueOrDefault(id) + 1; }
        Console.WriteLine($"Farming systems of {land.Count} land provinces: " + string.Join(", ", main.Select(kv => $"{kv.Key} {kv.Value}")));
        if (data.FarmingOverride.Count == 0 && data.FarmingUnknown.Count == 0) { Console.WriteLine("  (no world farming map: all from geography)"); return; }
        Console.WriteLine($"  the world's farming map names {data.FarmingOverride.Count} provinces; the rest from geography");
        foreach (var (id, n) in data.FarmingUnknown)
            Console.WriteLine($"  not in common/farming: '{id}' ({n} provinces, left to geography)");
        var pairs = new Dictionary<(string World, string Geo), int>();
        int same = 0;
        foreach (var (p, si) in data.FarmingOverride)
        {
            string wid = data.FarmingSystems[si].Id, gid = sim.FarmingFromGeography(p).Id;
            if (wid == gid) { same++; continue; }
            pairs[(wid, gid)] = pairs.GetValueOrDefault((wid, gid)) + 1;
        }
        Console.WriteLine($"  geography agrees with the world's map in {same} of {data.FarmingOverride.Count}; where they differ (world ← geography):");
        foreach (var ((wid, gid), n) in pairs.OrderByDescending(kv => kv.Value).Take(25))
            Console.WriteLine($"    {wid,-24} ← {gid,-26} {n,5}");
    }

    static string F(double v, int d = 2) => v.ToString("F" + d, CultureInfo.InvariantCulture);

    /// <summary>The world's gazetteer folder of each province (history/province_regions.json, the globe), or null.</summary>
    static string?[]? GazetteerRegions(Simulation sim, Dictionary<string, string> opts, out string?[]? regionOf)
    {
        regionOf = null;
        if (!opts.TryGetValue("world", out var w) || w.Length == 0 || w == "default") return null;
        string root = opts.TryGetValue("root", out var r) ? Path.GetFullPath(r) : Directory.GetCurrentDirectory();
        string path;
        try { path = Path.Combine(WorldInfo.Find(root, w).Path, "history", "province_regions.json"); }
        catch (Exception e) { Console.Error.WriteLine($"(no gazetteers: {e.Message})"); return null; }
        if (!File.Exists(path)) { Console.Error.WriteLine($"(no gazetteers: no {path})"); return null; }
        var of = new string?[sim.Map.Count];
        var reg = regionOf = new string?[sim.Map.Count];
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path), new System.Text.Json.JsonDocumentOptions { CommentHandling = System.Text.Json.JsonCommentHandling.Skip });
        foreach (var e in doc.RootElement.EnumerateArray())
        {
            int id = e.GetProperty("id").GetInt32();
            if (id >= 0 && id < of.Length && e.TryGetProperty("gazetteer", out var g) && g.ValueKind == System.Text.Json.JsonValueKind.String) of[id] = g.GetString();
            if (id >= 0 && id < of.Length && e.TryGetProperty("region", out var rg) && rg.ValueKind == System.Text.Json.JsonValueKind.String) reg[id] = rg.GetString();
        }
        return of;
    }

    /// <summary>
    /// The peasants' real wage after the pandemic split into its terms (design §14 P1d): every 1 January the world's
    /// peasants' size S, land hands LH and other hands OH, the food the land hands make LF (rations), what land and other
    /// work make in baskets (ML, MO: each province's gold ÷ its basket) and what they keep K; with production on the crop
    /// classes' days against custom (u) and hectares a crop hand. W = K/S = (K/M) × ((LH/S)(LF/LH)(ML/LF) + (OH/S)(MO/OH)).
    /// At the end, each term's ratio 22–28 years after the arrival against the years before, and the wage's ratio with
    /// that term held at its value before (what the term costs or gives).
    /// </summary>
    static void WageTerms(Simulation sim, int years)
    {
        var clock = new Sim.Stats.PandemicClock();
        clock.Start(sim);
        var rows = new SortedDictionary<int, double[]>();
        const int N = 13; // S LH OH U ML MO LF K M foodPrice×S cropDays cropCustom cropArea(+hands at 13)
        string[] head = { "S", "LH", "OH", "U", "ML", "MO", "LF", "K", "M", "Pf", "days", "custom", "area", "hands", "rent" };
        void Sample()
        {
            var v = new double[N + 2];
            for (int p = 0; p < sim.Map.Count; p++)
            {
                if (sim.Map.Provinces[p].Sea) continue;
                var t = sim.WageTerms(p);
                if (t.Size <= 0 || t.Basket <= 0) continue;
                v[0] += t.Size; v[1] += t.LandHands; v[2] += t.OtherHands; v[3] += t.Unemployed;
                v[4] += t.LandMade / t.Basket; v[5] += t.OtherMade / t.Basket; v[6] += t.LandFood; v[7] += t.Kept / t.Basket;
                v[8] += (t.LandMade + t.OtherMade) / t.Basket; v[9] += t.FoodPrice * t.Size;
                v[10] += t.CropDays; v[11] += t.CropCustom; v[12] += t.CropArea; v[13] += t.CropHands;
                v[14] += sim.RentPerHolding(p) * t.Size;
            }
            rows[sim.Date.Year] = v;
        }
        Sample();
        int start = sim.Date.Year;
        while (sim.Date.Year < start + years)
        {
            sim.Tick();
            clock.Check(sim);
            if (sim.Date.Month == 1 && sim.Date.IsFirstOfMonth) Sample();
        }
        if (clock.Day < 0) { Console.WriteLine("The pandemic did not take hold."); return; }
        int arrival = new Date(clock.Day).Year;
        Console.WriteLine($"The pandemic took hold in {arrival}. The world's peasants on 1 January (thousands; baskets a month):");
        Console.WriteLine("  year     S k    LH/S   OH/S    U/S   LF/LH   ML/LF   MO/OH    K/M      W  food price  u (days/custom)  ha/crop hand  rent/holding");
        double[] Terms(double[] v)
        {
            double S = v[0], LH = v[1], OH = v[2];
            return new[]
            {
                S, LH / S, OH / S, v[3] / S, LH > 0 ? v[6] / LH : 0, v[6] > 0 ? v[4] / v[6] : 0, OH > 0 ? v[5] / OH : 0, v[8] > 0 ? v[7] / v[8] : 0,
                v[7] / S, v[9] / S, v[11] > 0 ? v[10] / v[11] : 0, v[13] > 0 ? v[12] / v[13] : 0, v[14] / S,
            };
        }
        foreach (var (yr, v) in rows)
        {
            if (yr > arrival + 35 || (yr - arrival) % 1 != 0 && yr < arrival - 1) continue;
            var t = Terms(v);
            Console.WriteLine($"  {yr} {F(t[0], 0),8} {F(t[1], 3),7} {F(t[2], 3),6} {F(t[3], 3),6} {F(t[4], 3),7} {F(t[5], 4),7} {F(t[6], 4),7} {F(t[7], 3),6} {F(t[8], 3),6} {F(t[9], 3),11} {F(t[10], 3),16} {F(t[11], 3),13} {F(t[12], 4),13}");
        }
        double[] Mean(Func<int, bool> when)
        {
            var sel = rows.Where(kv => when(kv.Key)).Select(kv => Terms(kv.Value)).ToList();
            var m = new double[13];
            foreach (var t in sel) for (int i = 0; i < 13; i++) m[i] += t[i] / sel.Count;
            return m;
        }
        var b = Mean(y => y <= arrival);
        var a = Mean(y => y - arrival >= 22 && y - arrival <= 28);
        Console.WriteLine($"Ratios 22–28 years after against the years to {arrival}:");
        string[] names = { "peasants", "land hands a head (LH/S)", "other hands a head (OH/S)", "without work a head", "food a land hand (LF/LH)",
                           "baskets a ration of land food (ML/LF)", "baskets an other hand (MO/OH)", "share kept (K/M)", "real wage (W = K/S)", "food price",
                           "crop days against custom (u)", "hectares a crop hand", "customary rent a holding" };
        for (int i = 0; i < 13; i++) Console.WriteLine($"  {names[i],-40} {F(b[i] > 0 ? a[i] / b[i] : 0, 3)}");
        // W = k × (lh·lf·vl + oh·vo); hold each at its value before, the rest after.
        double Wage(double k, double lh, double lf, double vl, double oh, double vo) => k * (lh * lf * vl + oh * vo);
        double w0 = Wage(b[7], b[1], b[4], b[5], b[2], b[6]), w1 = Wage(a[7], a[1], a[4], a[5], a[2], a[6]);
        Console.WriteLine($"  the wage from its terms: {F(w1 / w0, 3)} (land's part of income before {F(b[1] * b[4] * b[5] / (b[1] * b[4] * b[5] + b[2] * b[6]), 2)}, after {F(a[1] * a[4] * a[5] / (a[1] * a[4] * a[5] + a[2] * a[6]), 2)})");
        Console.WriteLine("  the wage's ratio with one term held at its value before (above the whole: the term held it down):");
        Console.WriteLine($"    share kept         {F(Wage(b[7], a[1], a[4], a[5], a[2], a[6]) / w0, 3)}");
        Console.WriteLine($"    land hands a head  {F(Wage(a[7], b[1], a[4], a[5], a[2], a[6]) / w0, 3)}");
        Console.WriteLine($"    food a land hand   {F(Wage(a[7], a[1], b[4], a[5], a[2], a[6]) / w0, 3)}");
        Console.WriteLine($"    a ration's worth   {F(Wage(a[7], a[1], a[4], b[5], a[2], a[6]) / w0, 3)}");
        Console.WriteLine($"    other hands a head {F(Wage(a[7], a[1], a[4], a[5], b[2], a[6]) / w0, 3)}");
        Console.WriteLine($"    an other hand's    {F(Wage(a[7], a[1], a[4], a[5], a[2], b[6]) / w0, 3)}");
    }

    /// <summary>The gazetteers' population regions of 200k people or more whose land feeds the fewest and the most a head in a normal year (P1c).</summary>
    static void Extremes(Simulation sim, string?[] regionOf)
    {
        var acc = new Dictionary<string, (double People, double Food, double Need, Dictionary<string, double> Sys)>();
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea || regionOf[p] is not { } r) continue;
            var a = acc.TryGetValue(r, out var x) ? x : (0, 0, 0, new Dictionary<string, double>());
            double pop = sim.TotalPop(p);
            a.Sys[sim.MainFarmingSystem(p).Id] = a.Sys.GetValueOrDefault(sim.MainFarmingSystem(p).Id) + pop;
            acc[r] = (a.People + pop, a.Food + sim.State.Provinces[p].NormalHarvest, a.Need + sim.FoodNeed(p), a.Sys);
        }
        var big = acc.Where(kv => kv.Value.People >= 200 && kv.Value.Need > 0).Select(kv => (kv.Key, kv.Value.People, Ratio: kv.Value.Food / kv.Value.Need,
            Sys: kv.Value.Sys.OrderByDescending(s => s.Value).First().Key)).ToList();
        Console.WriteLine($"  population regions of 200k or more ({big.Count}): {big.Count(b => b.Ratio < 0.8)} with land food below 0.8 of need, {big.Count(b => b.Ratio > 1.5)} above 1.5; the lowest and the highest:");
        foreach (var b in big.OrderBy(b => b.Ratio).Take(10).Concat(big.OrderByDescending(b => b.Ratio).Take(6)))
            Console.WriteLine($"    {b.Key,-34} {F(b.People, 0),7}k  food/need {F(b.Ratio, 2)}  {b.Sys}");
    }

    /// <summary>
    /// The globe by gazetteer (stage P1c): the gazetteers' people at the start against what their land gives in a normal
    /// year (crops net of seed, the wild, the grass, the rest), a head against the normal ration: who starves and who is fat
    /// before trade; with <paramref name="start"/>, the people now against the start and the ration eaten this month.
    /// </summary>
    static void Gazetteers(Simulation sim, string?[] gaz, int? start)
    {
        var names = gaz.Where(g => g != null).Distinct().OrderBy(g => g, StringComparer.Ordinal).ToList()!;
        names.Add("(no gazetteer)");
        int nr = names.Count;
        var idx = names.Select((g, i) => (g, i)).ToDictionary(x => x.g!, x => x.i);
        var acc = new double[nr + 1, 10]; // people, crops, wild, grass, other, need, people0, ration×people, forage provinces, famine deaths
        var sys = new Dictionary<string, double>[nr];
        for (int i = 0; i < nr; i++) sys[i] = new Dictionary<string, double>();
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            int r = gaz[p] is { } g0 ? idx[g0] : nr - 1;
            double pop = sim.TotalPop(p);
            double crops = 0, wild = 0, grass = 0;
            foreach (var c in sim.CropClasses(p)) crops += c.Net;
            foreach (var c in sim.WildClasses(p)) wild += c.Net;
            if (sim.GrassClass(p, false) is { } gc) grass = gc.Net;
            double all = sim.State.Provinces[p].NormalHarvest;
            void Add(int i, double v) { acc[r, i] += v; acc[nr, i] += v; }
            Add(0, pop); Add(1, crops); Add(2, wild); Add(3, grass); Add(4, Math.Max(0, all - crops - wild - grass)); Add(5, sim.FoodNeed(p));
            Add(6, sim.State.Settlement?.People0[p] ?? pop); Add(7, sim.State.Provinces[p].Ration * pop);
            if (sim.MainFarmingSystem(p).Kind == "forage") Add(8, 1);
            Add(9, sim.State.Provinces[p].FamineDeathsLastYear);
            string id = sim.MainFarmingSystem(p).Id;
            sys[r][id] = sys[r].GetValueOrDefault(id) + pop;
        }
        Console.WriteLine(start == null
            ? "By gazetteer at the start (P1c): the land's food in a normal year (thousand rations, before trade) against the people's need (1.3 a head):"
            : $"By gazetteer in {sim.Date.Year}: the people against 1337, the ration eaten this month, famine deaths last year (k):");
        Console.WriteLine(start == null
            ? "  gazetteer           people k   food/need  crops%  wild%  grass%  other%  foraging provinces  main systems (by people)"
            : "  gazetteer           people k   of 1337   ration  famine k  food/need (normal)");
        for (int r = 0; r <= nr; r++)
        {
            if (acc[r, 0] <= 0 && acc[r, 6] <= 0) continue;
            string name = r == nr ? "World" : names[r]!;
            double food = acc[r, 1] + acc[r, 2] + acc[r, 3] + acc[r, 4];
            double fn = acc[r, 5] > 0 ? food / acc[r, 5] : 0;
            string Pct(int i) => food > 0 ? F(100 * acc[r, i] / food, 0) : "-";
            if (start == null)
            {
                string top = r == nr ? "" : string.Join(", ", sys[r].OrderByDescending(kv => kv.Value).Take(3).Select(kv => $"{kv.Key} {F(100 * kv.Value / acc[r, 0], 0)}%"));
                Console.WriteLine($"  {name,-18} {F(acc[r, 0], 0),9}   {F(fn, 2),9}  {Pct(1),6}  {Pct(2),5}  {Pct(3),6}  {Pct(4),6}  {F(acc[r, 8], 0),18}  {top}");
            }
            else
                Console.WriteLine($"  {name,-18} {F(acc[r, 0], 0),9}   {F(acc[r, 6] > 0 ? acc[r, 0] / acc[r, 6] : 0, 3),7}   {F(acc[r, 0] > 0 ? acc[r, 7] / acc[r, 0] : 0, 2),6}  {F(acc[r, 9], 1),8}  {F(fn, 2),9}");
        }
    }

    /// <summary>
    /// Stage P1b (ProductionBuffers.cs) by region: the stores in months of need, the seed held and owed, the herd against
    /// what its land carries and a head, the grass's food, grazed and ungrazed, idle arable, and the rents of a hectare.
    /// </summary>
    static void Buffers(Simulation sim, string[] names, int[] of)
    {
        int nr = names.Length;
        var acc = new double[nr + 1, 12]; // need, stores, seed, owed, herd, herd normal, people, grass food, grass kha, grazed kha, idle kha, arable kha
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            int r = of[p];
            void Add(int i, double v) { acc[r, i] += v; acc[nr, i] += v; }
            Add(0, sim.FoodNeed(p)); Add(1, sim.State.Provinces[p].Stores); Add(2, sim.SeedStock(p)); Add(3, sim.SeedOwed(p));
            Add(4, sim.Herd(p)); Add(5, sim.HerdNormal(p, out _)); Add(6, sim.TotalPop(p));
            if (sim.GrassClass(p, false) is { } g) { Add(7, g.Net); Add(8, g.Area); Add(9, g.Workable); }
            Add(10, sim.IdleArable(p)); Add(11, sim.State.Settlement?.Arable[p] ?? 0);
        }
        Console.WriteLine("  buffers (P1b): region       stores months  seed months  seed owed k  herd k LU  of normal  LU/head  grass food k  grass kha  grazed  idle arable");
        for (int r = 0; r <= nr; r++)
        {
            if (acc[r, 6] <= 0) continue;
            double m = acc[r, 0] / 12;
            Console.WriteLine($"  {(r < nr ? names[r] : "World"),-28} {F(m > 0 ? acc[r, 1] / m : 0, 2),13} {F(m > 0 ? acc[r, 2] / m : 0, 2),12} {F(acc[r, 3], 1),12} {F(acc[r, 4], 0),10} " +
                              $"{F(acc[r, 5] > 0 ? acc[r, 4] / acc[r, 5] : 0, 2),10} {F(acc[r, 4] / acc[r, 6], 2),8} {F(acc[r, 7], 0),13} {F(acc[r, 8], 0),10} {F(acc[r, 8] > 0 ? acc[r, 9] / acc[r, 8] : 0, 3),7} {F(acc[r, 11] > 0 ? acc[r, 10] / acc[r, 11] : 0, 3),12}");
        }
    }

    /// <summary>The herds by kind (stage P5a): world head against 1337's, and the means a province of care, draught cover and the goods job's factor.</summary>
    /// <summary>The provinces holding most head of a kind at the start: where, how high, how many people and herders, what the grass carries.</summary>
    static void KindAt(Simulation sim, string id, int top)
    {
        int ki = sim.Data.Beasts.IndexOf(id);
        if (ki < 0) { Console.WriteLine($"no beast '{id}'"); return; }
        for (int d = 0; d < 40; d++) sim.Tick(); // the herds are split by kind at the first month
        var pr = sim.State.Production!;
        int k = sim.Data.Beasts.Count;
        var b = sim.Data.Beasts[ki];
        var rows = new List<(int P, double Head)>();
        double all = 0, pop = 0, recHead = 0, herdersAll = 0;
        int held = 0, recN = 0;
        var byElev = new SortedDictionary<int, (double Head, int N)>();
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea || pr.Beasts.Length < (p + 1) * k) continue;
            double h = pr.Beasts[p * k + ki];
            if (h <= 1e-9) continue;
            rows.Add((p, h)); all += h; pop += sim.TotalPop(p); held++;
            if (sim.Data.BeastsHeld1337.ContainsKey(p)) { recHead += h; recN++; }
            herdersAll += sim.GrassClass(p, false)?.Hands ?? 0;
            int e = sim.Map.Geography?.Of(p) is { } g ? g.Elev / 1000 * 1000 : -1;
            var x = byElev.GetValueOrDefault(e); byElev[e] = (x.Head + h, x.N + 1);
        }
        Console.WriteLine($"{b.Name}: {all:F0}k head ({all * b.Lu:F0}k LU) in {held} provinces of {pop:F0}k people; by the province's mean elevation: " +
                          string.Join(", ", byElev.Select(kv => $"{kv.Key}m+ {kv.Value.Head:F0}k ({kv.Value.N})")) +
                          $"; in provinces with a record {recHead:F0}k ({recN}), the rest by the neighbours'; their herders {herdersAll:F1}k hands");
        Console.WriteLine("  province                    elev  max  temp climate      people  herders  grassLU  herdLU  head   head/person");
        foreach (var (p, h) in rows.OrderByDescending(r => r.Head).Take(top))
        {
            var g = sim.Map.Geography?.Of(p);
            double herders = sim.GrassClass(p, false)?.Hands ?? 0;
            Console.Write(sim.Data.BeastsHeld1337.ContainsKey(p) ? "R" : "n");
            Console.WriteLine($" {p,5} {sim.ProvinceName(p),-20} {g?.Elev ?? 0,5} {g?.ElevMax ?? 0,5} {g?.Temp ?? 0,5:F1} {g?.Climate ?? "",-10} {sim.TotalPop(p),7:F1} {herders,8:F2} {sim.HerdOnGrassLu(p),8:F1} {sim.Herd(p),7:F1} {h,7:F1} {h / Math.Max(1e-9, sim.TotalPop(p)),6:F1}");
        }
    }

    static void Herds(Simulation sim)
    {
        var kinds = sim.Data.Beasts.All;
        var now = new double[kinds.Count]; var then = new double[kinds.Count];
        double care = 0, cw = 0, lu = 0, pop = 0, dung = 0, dungA = 0, luNo = 0, cover = 0, coverW = 0, pairMax = 0;
        double herders = 0, herdDays = 0, onGrass = 0, herdersLu = 0;
        int pairOver = 0, pairN = 0;
        var pr = sim.State.Production!;
        int k = kinds.Count;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea || pr.Beasts.Length < (p + 1) * k) continue;
            for (int i = 0; i < k; i++) { now[i] += pr.Beasts[p * k + i]; then[i] += pr.Beasts0[p * k + i]; }
            double h = sim.Herd(p);
            if (pr.HerdBase.Length > p * 6 + 1 && pr.HerdBase[p * 6 + 1] <= 1e-12) luNo += h; // no herders in 1337: the households' custom
            else if (sim.GrassClass(p, false) is { } g && h > 0) { care += g.U * h; cw += h; }
            if (sim.GrassClass(p, false) is { } gc && gc.Hands > 0)
            {
                double gl = sim.HerdOnGrassLu(p);
                herders += gc.Hands; herdDays += gc.LabourDays; onGrass += gl; herdersLu += h;
            }
            double arable = 0, need = 0, work = 0;
            foreach (var c in sim.CropClasses(p))
            {
                if (c.System.DraughtHead > 0) { cover += c.DraughtDays * c.Area; coverW += c.Area; }
                arable += c.Area; need += c.Area * c.System.DraughtHead;
            }
            foreach (var b in kinds) work += pr.Beasts[p * k + b.Index] * b.Draught;
            if (need > 1e-9 && work > 1e-9)
            {
                // Design P5 wrong-if: a team ploughs more than 15 ha a year (the arable the teams cover, a pair of ox-equivalents).
                double ha = arable * Math.Min(1, work / need) / (work / 2);
                pairMax = Math.Max(pairMax, ha); pairN++;
                if (ha > 15) pairOver++;
            }
            lu += h; pop += sim.TotalPop(p);
            dung += sim.Dung(p, out double da); dungA += da;
        }
        Console.WriteLine("  herds (P5a), thousand head (of 1337): " + string.Join(", ", kinds.Where(b => then[b.Index] > 0).Select(b => $"{b.Id} {F(now[b.Index], 0)} ({F(now[b.Index] / then[b.Index], 2)})")));
        Console.WriteLine($"  livestock units a head {F(pop > 0 ? lu / pop : 0, 2)}; herders' care a beast against 1337's {F(cw > 0 ? care / cw : 0, 2)} (units-weighted; {F(lu > 0 ? luNo / lu : 0, 2)} of the units where no one herded in 1337); " +
                          $"customary days for the draught ×{F(coverW > 0 ? cover / coverW : 1, 3)} (arable-weighted); dung {F(dung / 1000, 1)} Mt, {F(dung > 0 ? dungA / dung : 0, 2)} on the arable");
        Console.WriteLine($"  herders {F(herders, 0)}k: {F(onGrass > 0 ? 100 * herders / onGrass : 0, 2)} a hundred livestock units on the grass ({F(onGrass, 0)}k), " +
                          $"{F(herdersLu > 0 ? 100 * herders / herdersLu : 0, 2)} a hundred of all the units where they herd; {F(onGrass > 0 ? herdDays / onGrass : 0, 1)} days a unit on the grass a year");
        Console.WriteLine($"  Wrong if (design §14 P5): a team ploughs more than 15 ha a year: the arable a pair of ox-equivalents works, at most {F(pairMax, 1)} ha; {pairOver} of {pairN} provinces above 15");
        if (sim.HerdAcct is { } log)
            Console.WriteLine("  since 1337, thousand head (born / reared in or out / died / killed / eaten in famine; hides k; wool t): " + string.Join("; ", kinds.Where(b => then[b.Index] > 0).Select(b =>
                $"{b.Id} {F(log.Total(log.Born, b.Index), 0)}/{F(log.Total(log.Reared, b.Index), 0)}/{F(log.Total(log.Died, b.Index), 0)}/{F(log.Total(log.Killed, b.Index), 0)}/{F(log.Total(log.FamineEaten, b.Index), 0)}; hides {F(log.Total(log.Hides, b.Index), 0)}; wool {F(log.Total(log.Wool, b.Index), 0)}")));
    }

    static void Report(Simulation sim)
    {
        var (names, of) = PopAccountReport.Regions(sim);
        int nr = names.Length;
        // people, crop hands, arable, worth × sown × custom days, days worked, -, gross, seed, eaten, land food hands, land food (normal), class area
        var acc = new double[nr + 2, 16]; // regions, England, the world; 15: pasture
        int eng = sim.State.Countries.FindIndex(c => c.Tag == "ENG");
        var systems = new SortedDictionary<string, double[]>();
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            double pop = sim.TotalPop(p);
            int r = of[p];
            bool england = eng >= 0 && sim.State.Provinces[p].Owner == eng && sim.Latitude(p) <= 55.8;
            void Add(int i, double v) { acc[r, i] += v; acc[nr + 1, i] += v; if (england) acc[nr, i] += v; }
            Add(0, pop);
            Add(8, sim.RationPerHead(p) * pop);
            var j = sim.Jobs(p);
            for (int i = 0; i < j.Slots.Length; i++)
                if (j.Slots[i].Origin == JobOrigin.Land && j.Slots[i].Food > 0) Add(9, j.Filled[i]);
            Add(10, sim.NormalHarvestOf(p));
            Add(2, sim.State.Settlement?.Arable[p] ?? 0);
            Add(15, sim.State.Settlement?.Pasture[p] ?? 0);
            Add(13, sim.SeedStock(p));
            Add(14, sim.State.Provinces[p].FamineDeathsLastYear);
            if (!sim.ProductionCropsOn) continue;
            foreach (var c in sim.CropClasses(p))
            {
                Add(1, c.Hands);
                Add(3, c.Worth * c.Sown * c.Days);
                Add(4, c.LabourDays);
                Add(6, c.Gross);
                Add(7, c.Seed);
                Add(11, c.Area);
                Add(12, c.Area * c.Sown);
                string key = $"{c.System.Id} ({GameData.FarmingWaterClasses[Math.Max(0, c.Water)]})";
                if (!systems.TryGetValue(key, out var v)) systems[key] = v = new double[9];
                v[0]++; v[1] += c.Area; v[2] += c.Hands; v[3] += c.Gross; v[4] += c.LabourDays; v[5] += c.Worth * c.Sown * c.Days;
                if (c.System == sim.MainFarmingSystem(p)) { v[6] += pop; v[7] += sim.State.Provinces[p].FamineDeathsLastYear; v[8] += sim.RationPerHead(p) * pop; }
            }
        }
        Console.WriteLine($"{sim.Date.Year}: region                 people k  crop hands k  arable kha  ha/head  u (days/custom)  yield/ha  out/day  seed/gross  ration  food/hand  sown  seed k  famine k  pasture kha  land food/ha");
        for (int r = 0; r <= nr + 1; r++)
        {
            if (acc[r, 0] <= 0) continue;
            string name = r < nr ? names[r] : r == nr ? "England (ENG, south of 55.8°)" : "World";
            double u = acc[r, 3] > 0 ? acc[r, 4] / acc[r, 3] : 0;
            Console.WriteLine($"  {name,-28} {F(acc[r, 0], 0),10} {F(acc[r, 1], 0),12} {F(acc[r, 2], 0),11} {F(acc[r, 2] / acc[r, 0], 2),8} {F(u, 2),16} " +
                              $"{F(acc[r, 11] > 0 ? acc[r, 6] / acc[r, 11] : 0, 2),9} {F(acc[r, 4] > 0 ? acc[r, 6] / acc[r, 4] : 0, 3),8} " +
                              $"{F(acc[r, 6] > 0 ? acc[r, 7] / acc[r, 6] : 0, 2),11} {F(acc[r, 8] / acc[r, 0], 2),7} {F(acc[r, 9] > 0 ? acc[r, 10] / acc[r, 9] : 0, 2),10} {F(acc[r, 11] > 0 ? acc[r, 12] / acc[r, 11] : 0, 2),5} {F(acc[r, 13], 0),7} {F(acc[r, 14], 1),9} {F(acc[r, 15], 0),12} {F(acc[r, 2] > 0 ? acc[r, 10] / acc[r, 2] : 0, 2),13}");
        }
        if (sim.ProductionBuffersOn || sim.ProductionPastoralOn) Buffers(sim, names, of);
        if (sim.ProductionHerdsOn) Herds(sim);
        if (systems.Count == 0) return;
        Console.WriteLine("  farming system (water)                       classes   arable kha  hands k   u     yield/ha  out/day  people k  ration  famine k");
        foreach (var (k, v) in systems)
            Console.WriteLine($"  {k,-44} {F(v[0], 0),8} {F(v[1], 0),12} {F(v[2], 0),8} {F(v[5] > 0 ? v[4] / v[5] : 0, 2),5} {F(v[1] > 0 ? v[3] / v[1] : 0, 2),10} {F(v[4] > 0 ? v[3] / v[4] : 0, 3),8} {F(v[6], 0),9} {F(v[6] > 0 ? v[8] / v[6] : 0, 2),7} {F(v[7], 1),9}");
    }
}
