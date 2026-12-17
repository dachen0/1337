using System.Diagnostics;
using System.Text.Json;
using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// <c>p1337 frontiers [--world earth] [--seed 1] [--years 0] [--edges] [--pair TAG,TAG] [--realm TAG] [--pairs]
/// [--tests file]</c>: the frontier shadow (docs/design/frontiers.md §12 item 0). Reach by channel, the class of every
/// edge between realms, its exposure to dispute by term, whether a commission would pay on each stretch between two
/// holders; on Earth, agreement with the edges of 1337 whose class the research establishes
/// (worlds/earth/src/frontier_edges_1337.json) and the design's "wrong if" checks. Changes no state.
/// </summary>
static class FrontierReport
{
    public static int Command(Dictionary<string, string> opts, Func<GameData> load, string root)
    {
        var data = load();
        var sim = Simulation.NewGame(data, (ulong)(opts.TryGetValue("seed", out var s) ? int.Parse(s) : 1));
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 0;
        if (opts.ContainsKey("unheld")) return Unheld(sim, years, opts);
        for (int i = 0; i < years * 365; i++) sim.Tick();
        string before = SaveGame.StateHash(sim.State);

        // Sensitivity only: the frozen values are FrontierRules' defaults.
        var rules = new FrontierRules();
        if (opts.TryGetValue("ordinary-km", out var ok)) rules.OrdinaryKm = double.Parse(ok, System.Globalization.CultureInfo.InvariantCulture);
        if (opts.TryGetValue("contested", out var cs)) rules.ContestedShare = double.Parse(cs, System.Globalization.CultureInfo.InvariantCulture);
        if (opts.TryGetValue("patrol-days", out var pd)) rules.PatrolDays = double.Parse(pd, System.Globalization.CultureInfo.InvariantCulture);

        var sw = Stopwatch.StartNew();
        sim.BorderKm();
        double borderMs = sw.Elapsed.TotalMilliseconds;
        sw.Restart();
        var x = sim.FrontierInput(rules);
        double inputMs = sw.Elapsed.TotalMilliseconds;
        sw.Restart();
        var f = Frontier.Compute(x, rules);
        double computeMs = sw.Elapsed.TotalMilliseconds;
        string after = SaveGame.StateHash(sim.State);

        var st = sim.State;
        Console.WriteLine($"Frontier shadow, {sim.Date}: {st.Countries.Count(c => c.Alive)} realms, {x.Sources.Count} sources " +
                          $"({string.Join(", ", Enum.GetValues<ReachChannel>().Select(c => $"{Simulation.ChannelName(c).ToLowerInvariant()} {x.Sources.Count(z => z.Channel == c)}"))}).");
        Console.WriteLine($"Cost: border lengths {borderMs:F0} ms (once per map), snapshot {inputMs:F0} ms, reach, edges and commissions {computeMs:F0} ms. " +
                          $"State hash before {before}, after {after}: {(before == after ? "unchanged" : "CHANGED")}.");
        Console.WriteLine($"Ordinary reach {f.OrdinaryDays:F1} messenger days ({f.Rules.OrdinaryKm:F0} km at {x.KmPerDay:F1} km a day); patrols {f.Rules.PatrolDays:F1} days; " +
                          $"people live at {f.Rules.SettledPerKm2} a km² or more; a commissioner's retinue costs {x.CommissionCostSide:F1} gold a side.");

        Classes(sim, f, x);
        Exposure(sim, f, x);
        Commissions(sim, f);
        if (opts.ContainsKey("pairs")) Pairs(sim, f, opts.GetValueOrDefault("realm"));
        string? tests = opts.GetValueOrDefault("tests");
        if (tests == null && opts.GetValueOrDefault("world") == "earth") tests = Path.Combine(root, "worlds", "earth", "src", "frontier_edges_1337.json");
        if (tests != null && File.Exists(tests)) TestList(sim, f, tests);
        if (opts.ContainsKey("edges") || opts.ContainsKey("pair") || opts.ContainsKey("realm") && !opts.ContainsKey("pairs")) Edges(sim, f, opts);
        return before == after ? 0 : 1;
    }

    // ------------------------------------------------------------------ unheld land (stage 1)

    /// <summary>
    /// Unheld country (frontiers stage 1, Founding.cs): what nobody holds, who claims it, the foundings and posts, year by
    /// year over the run; then the best founding accounts of the realms next to it (--accounts N, default 10).
    /// </summary>
    static int Unheld(Simulation sim, int years, Dictionary<string, string> opts)
    {
        var st = sim.State;
        int accounts = opts.TryGetValue("accounts", out var ac) ? (ac == "all" ? int.MaxValue : int.Parse(ac)) : 10;
        var start = Enumerable.Range(0, sim.Map.Count).Where(sim.Unheld).ToList();
        Console.WriteLine($"Unheld country, {sim.Date}: {start.Count} provinces that can be entered and that nobody holds, {start.Count(p => sim.TotalPop(p) > 0)} with people " +
                          $"({start.Sum(sim.TotalPop):N0}k); frontiers {(sim.FrontiersOn ? "on" : "off")}.");
        var sw = Stopwatch.StartNew();
        string Line()
        {
            int unheld = 0; double people = 0;
            for (int p = 0; p < sim.Map.Count; p++) if (sim.Unheld(p)) { unheld++; people += sim.TotalPop(p); }
            int claims = st.Diplomacy.ProvinceClaims?.Count(c => sim.Unheld(c.Province)) ?? 0;
            int possession = st.Diplomacy.ProvinceClaims?.Count(c => c.Origin == ClaimOrigin.Possession) ?? 0;
            return $"{sim.Date}: {unheld} unheld ({people:N0}k people), {claims} claims on unheld land, {sim.Foundings.Count} foundings under way, " +
                   $"{sim.Posts.Count} posts, {possession} claims of possession";
        }
        Console.WriteLine(Line());
        for (int yr = 1; yr <= years; yr++)
        {
            for (int i = 0; i < 365; i++) sim.Tick();
            Console.WriteLine(Line() + $" ({sw.Elapsed.TotalSeconds:F0} s)");
        }
        var bad = sim.CheckInvariants();
        if (bad.Count > 0) { Console.WriteLine($"INVARIANTS: {bad.Count}"); foreach (var b in bad.Take(10)) Console.WriteLine("  " + b); }

        // Possessed by founding, by realm.
        var held = (st.Diplomacy.ProvinceClaims ?? new()).Where(c => c.Origin == ClaimOrigin.Possession).ToList();
        if (held.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("Possessed by founding (claims of possession), by realm:");
            foreach (var g in held.GroupBy(c => c.Claimant).OrderByDescending(g => g.Count()).ThenBy(g => g.Key))
            {
                var c = st.Countries[g.Key];
                Console.WriteLine($"  {c.Tag} {c.Name} ({sim.RealmType(g.Key).Id}): {g.Count()} — " +
                                  string.Join("; ", g.Select(x => $"{sim.ProvinceName(x.Province)} {new Date(x.Day).Year} ({sim.TotalPop(x.Province):N1}k, now {(st.Provinces[x.Province].Owner == g.Key ? "held" : sim.CountryName(st.Provinces[x.Province].Owner))})")));
            }
        }

        // The best accounts now, realm by realm next to unheld land.
        if (accounts > 0 && sim.FrontiersOn)
        {
            var list = new List<FoundingAccount>();
            for (int c = 0; c < st.Countries.Count; c++)
            {
                if (!st.Countries[c].Alive) continue;
                var seen = new HashSet<int>();
                foreach (int p in sim.ProvincesOf(c))
                    foreach (int q in sim.Map.Provinces[p].Neighbors)
                        if (sim.Unheld(q) && seen.Add(q)) list.Add(sim.FoundingAccountFor(c, q));
            }
            Console.WriteLine();
            Console.WriteLine($"Founding accounts now: {list.Count} pairs of a realm and an unheld province next to it; {list.Count(a => a.Net > 0)} positive, " +
                              $"{list.Count(a => a.Net > 0 && a.Cannot == null)} positive and possible. {(accounts >= list.Count ? "All" : $"Best {accounts}, then the median")}:");
            void Print(FoundingAccount a)
            {
                var c = st.Countries[a.Country];
                Console.WriteLine($"  {c.Tag} → {sim.ProvinceName(a.Province)} #{a.Province} ({sim.TotalPop(a.Province):N1}k): net {a.Net:F1} = receipts {a.PvReceipts:F1} " +
                                  $"({a.Receipts:F3}/mo, grip {a.Grip:P0} at {a.GripDays:F0} d){(sim.RealmTiesOn ? $" − a tie instead {a.PvReceipts:F1}" : "")} + settlers {a.PvSettlers:F1} − post {a.PvPay:F1} − founding {a.OneOff:F1}; " + // ties (TiesStart.cs): the tie's yield is the alternative
                                  $"rate {a.Rate:P1}{(a.Cannot != null ? $"; cannot: {a.Cannot}" : "")}{(a.SettlersNote != null ? $"; settlers: {a.SettlersNote}" : "")}");
            }
            foreach (var a in list.OrderByDescending(a => a.Net).ThenBy(a => a.Country).ThenBy(a => a.Province).Take(accounts)) Print(a);
            if (list.Count > 0) Print(list.OrderBy(a => a.Net).ThenBy(a => a.Country).ThenBy(a => a.Province).ElementAt(list.Count / 2));
        }
        return bad.Count == 0 ? 0 : 1;
    }

    // ------------------------------------------------------------------ classes

    static void Classes(Simulation sim, FrontierResult f, FrontierInput x)
    {
        int n = f.Edges.Count;
        double km = f.Edges.Sum(e => e.BorderKm);
        Console.WriteLine($"\nEdges between realms or beside ownerless land: {n} province pairs, {km:F0} km " +
                          $"(not classed: {f.StraitPairs} across straits, {f.WastePairs} beside impassable waste).");
        Console.WriteLine($"  {"class",-16} {"pairs",6} {"share",6} {"km",8} {"share",6}");
        foreach (var c in Enum.GetValues<EdgeClass>())
        {
            int k = f.Edges.Count(e => e.Class == c);
            double kk = f.Edges.Where(e => e.Class == c).Sum(e => e.BorderKm);
            Console.WriteLine($"  {Simulation.ClassName(c),-16} {k,6} {Pct(k, n),6} {kk,8:F0} {Pct(kk, km),6}");
        }
        int ownerless = f.Edges.Count(e => e.A.Owner < 0 || e.B.Owner < 0);
        Console.WriteLine($"  of which beside ownerless passable land: {ownerless}. No boundary record exists in the state, so nothing is a recorded line.");
        // Why edges are marches: which side fails, and on what.
        int oneSide = 0, bothSides = 0, empty = 0, revenueFar = 0, justiceFar = 0;
        foreach (var e in f.Edges.Where(e => e.Class == EdgeClass.March))
        {
            int fail = (e.A.Ordinary ? 0 : 1) + (e.B.Ordinary ? 0 : 1);
            if (fail == 1) oneSide++; else if (fail == 2) bothSides++; else empty++;
            foreach (var sd in new[] { e.A, e.B })
            {
                if (sd.Owner < 0 || sd.Ordinary) continue;
                if (f.DaysOf(ReachChannel.Revenue, sd.Province) > f.OrdinaryDays) revenueFar++;
                else if (f.DaysOf(ReachChannel.Justice, sd.Province) > f.OrdinaryDays) justiceFar++;
            }
        }
        Console.WriteLine($"  marches: {oneSide} with one side beyond ordinary reach, {bothSides} with both, {empty} with both ordinary but a side almost empty; " +
                          $"sides beyond ordinary revenue {revenueFar}, revenue ordinary but justice not {justiceFar}.");
        // Where the frontier's revenue comes from: a lord's seat or the crown's.
        var sides = f.Edges.SelectMany(e => new[] { e.A, e.B }).Where(sd => sd.Owner >= 0).ToList();
        int lordSide = sides.Count(sd => f.Source[(int)ReachChannel.Revenue][sd.Province] is int si && si >= 0 && x.Sources[si].Scope >= 0);
        Console.WriteLine($"  edge sides whose revenue comes from a lord's seat: {lordSide} of {sides.Count} ({Pct(lordSide, sides.Count)}); the rest from the crown's seats.");
        // Reach of each channel over owned land.
        var owned = Enumerable.Range(0, x.Count).Where(p => x.Land[p] && x.Passable[p] && x.Owner[p] >= 0).ToList();
        Console.WriteLine($"  reach over {owned.Count} owned passable provinces: " + string.Join("; ", Enum.GetValues<ReachChannel>().Select(c =>
        {
            int reach = owned.Count(p => f.DaysOf(c, p) <= f.CapOf(c, x.MaxDays));
            int ord = owned.Count(p => f.DaysOf(c, p) <= f.OrdinaryDays);
            return $"{Simulation.ChannelName(c).ToLowerInvariant()} reaches {Pct(reach, owned.Count)} (within {f.OrdinaryDays:F1} d: {Pct(ord, owned.Count)})";
        })));
    }

    // ------------------------------------------------------------------ exposure

    static void Exposure(Simulation sim, FrontierResult f, FrontierInput x)
    {
        Console.WriteLine("\nExposure to dispute (frontiers.md §4), gold of output a month within a day of the edge, by term (never summed):");
        Console.WriteLine($"  {"term",-34} {"edges",6} {"total",9} {"largest term on",16}");
        var terms = new (string Name, Func<FrontierEdge, double> V)[]
        {
            ("two collectors, one base", e => e.TwoCollectors), ("pasture, wood and water", e => e.Pasture),
            ("people counted by the other side", e => e.PeopleCounted), ("seizures (land laid waste)", e => e.Seizures),
        };
        foreach (var (name, v) in terms)
            Console.WriteLine($"  {name,-34} {f.Edges.Count(e => v(e) > 0),6} {f.Edges.Sum(v),9:F1} {f.Edges.Count(e => v(e) > 0 && terms.All(t => t.V(e) <= v(e))),10} edges");
        Console.WriteLine("  new value: 0 (events; none in a shadow). Registers, migration flows, disorder and peacetime raids are not built: their factors are absent.");

        // Does exposure track people and output, or the number of provinces? Across realm pairs: the two-collector term
        // against the band's output (by construction) and against the count of province pairs on the frontier.
        var pairs = f.Edges.Where(e => e.A.Owner >= 0 && e.B.Owner >= 0).GroupBy(e => (Math.Min(e.A.Owner, e.B.Owner), Math.Max(e.A.Owner, e.B.Owner)))
            .Select(g => (Count: (double)g.Count(), Km: g.Sum(e => e.BorderKm), Band: g.Sum(e => e.A.BandOutput + e.B.BandOutput),
                          People: g.Sum(e => e.A.BandPeople + e.B.BandPeople), Two: g.Sum(e => e.TwoCollectors), Pasture: g.Sum(e => e.Pasture),
                          Area: g.Sum(e => x.AreaKm2[e.A.Province] + x.AreaKm2[e.B.Province]) / g.Count()))
            .ToList();
        if (pairs.Count > 3)
        {
            Console.WriteLine($"  across {pairs.Count} realm pairs (Spearman): pasture term against band people {Spearman(pairs.Select(p => p.Pasture), pairs.Select(p => p.People)):F2}, " +
                              $"against province pairs {Spearman(pairs.Select(p => p.Pasture), pairs.Select(p => p.Count)):F2}; " +
                              $"band output per km against mean province area {Spearman(pairs.Select(p => p.Band / Math.Max(1e-9, p.Km)), pairs.Select(p => p.Area)):F2}");
            // The same frontier length in small and in large provinces: exposure per km of border by the size of the
            // provinces on it (quartiles of mean area), against output density.
            var byArea = pairs.Where(p => p.Km > 0).OrderBy(p => p.Area).ToList();
            int q = byArea.Count / 4;
            if (q > 0)
            {
                Console.WriteLine($"  {"provinces on the frontier",-28} {"pairs",6} {"km² each",9} {"band output/km",15} {"province pairs/1000 km",23}");
                for (int i = 0; i < 4; i++)
                {
                    var part = byArea.Skip(i * q).Take(i == 3 ? byArea.Count - 3 * q : q).ToList();
                    Console.WriteLine($"  {(i == 0 ? "smallest quarter" : i == 3 ? "largest quarter" : $"quarter {i + 1}"),-28} {part.Count,6} {part.Average(p => p.Area),9:F0} " +
                                      $"{part.Sum(p => p.Band) / part.Sum(p => p.Km),15:F4} {1000 * part.Sum(p => p.Count) / part.Sum(p => p.Km),23:F1}");
                }
            }
        }
    }

    // ------------------------------------------------------------------ commissions

    static void Commissions(Simulation sim, FrontierResult f)
    {
        var s = f.Stretches;
        double km = s.Sum(z => z.BorderKm);
        var courts = s.Where(z => z.CourtsBothSides && z.RealmA >= 0 && z.RealmB >= 0).ToList();
        var rec = s.Where(z => z.WouldRecord).ToList();
        Console.WriteLine($"\nStretches between two holders: {s.Count} ({km:F0} km); with courts on both sides somewhere {courts.Count} ({Pct(courts.Sum(z => z.BorderKm), km)} of km); " +
                          $"a commission would pay on {rec.Count} ({Pct(rec.Sum(z => z.BorderKm), km)} of km) at {f.Rules.ContestedShare * 100:F0}% contested a year.");
        var shares = courts.Select(z => z.BreakEvenShare).Where(double.IsFinite).OrderBy(v => v).ToList();
        if (shares.Count > 0)
        {
            Console.WriteLine("  the contested share at which both sides would pay, over stretches with courts on both sides: " +
                              string.Join(", ", new[] { 0.1, 0.25, 0.5, 0.75, 0.9 }.Select(qv => $"{qv * 100:F0}th percentile {shares[(int)(qv * (shares.Count - 1))] * 100:F1}%")));
            foreach (double share in new[] { 0.02, 0.05, 0.1, 0.2, 0.5 })
                Console.WriteLine($"    at {share * 100,4:F0}% a commission would pay on {courts.Count(z => z.BreakEvenShare <= share),5} stretches ({Pct(courts.Where(z => z.BreakEvenShare <= share).Sum(z => z.BorderKm), km)} of km)");
        }
        foreach (var z in rec.OrderBy(z => z.BreakEvenShare).Take(12))
            Console.Write(sim.StretchText(z, f));
    }

    // ------------------------------------------------------------------ realm pairs

    sealed record PairSummary(string A, string B, double Km, int Count, Dictionary<EdgeClass, double> KmByClass, double Two, double Pasture, double People, double Seizures, double RecordedKm, double OrdinaryKmA, double OrdinaryKmB)
    {
        public EdgeClass Majority => KmByClass.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key;
        public string Mix => string.Join(" ", KmByClass.Where(kv => kv.Value > 0).OrderBy(kv => kv.Key).Select(kv => $"{Simulation.ClassName(kv.Key).Split(' ')[0]} {kv.Value / Km * 100:F0}%"));
    }

    /// <summary>Edges between the realms of two tag sets, summarised (side A is the first set).</summary>
    static PairSummary? Summary(Simulation sim, FrontierResult f, HashSet<int> a, HashSet<int> b)
    {
        double km = 0, two = 0, pas = 0, ppl = 0, sz = 0, rec = 0, ordA = 0, ordB = 0;
        int count = 0;
        var byClass = Enum.GetValues<EdgeClass>().ToDictionary(c => c, _ => 0.0);
        foreach (var e in f.Edges)
        {
            EdgeSide sa, sb;
            if (a.Contains(e.A.Owner) && b.Contains(e.B.Owner)) { sa = e.A; sb = e.B; }
            else if (a.Contains(e.B.Owner) && b.Contains(e.A.Owner)) { sa = e.B; sb = e.A; }
            else continue;
            count++;
            km += e.BorderKm;
            byClass[e.Class] += e.BorderKm;
            two += e.TwoCollectors; pas += e.Pasture; ppl += e.PeopleCounted; sz += e.Seizures;
            if (e.Stretch >= 0 && f.Stretches[e.Stretch].WouldRecord) rec += e.BorderKm;
            if (sa.Ordinary) ordA += e.BorderKm;
            if (sb.Ordinary) ordB += e.BorderKm;
        }
        if (count == 0) return null;
        string Name(HashSet<int> set) => string.Join("+", set.Select(c => sim.State.Countries[c].Tag));
        return new PairSummary(Name(a), Name(b), km, count, byClass, two, pas, ppl, sz, rec, ordA, ordB);
    }

    static void Pairs(Simulation sim, FrontierResult f, string? realm)
    {
        var keys = f.Edges.Where(e => e.A.Owner >= 0 && e.B.Owner >= 0)
            .Select(e => (Math.Min(e.A.Owner, e.B.Owner), Math.Max(e.A.Owner, e.B.Owner))).Distinct().ToList();
        int filter = realm != null ? sim.State.Countries.FindIndex(c => c.Tag == realm) : -1;
        Console.WriteLine($"\nRealm pairs{(filter >= 0 ? $" of {realm}" : "")}:");
        Console.WriteLine($"  {"pair",-12} {"km",6} {"pairs",5}  {"class mix (by km)",-40} {"two coll.",9} {"pasture",8} {"counted",8} {"record km",9}");
        foreach (var (a, b) in keys.OrderBy(k => sim.State.Countries[k.Item1].Tag).ThenBy(k => sim.State.Countries[k.Item2].Tag))
        {
            if (filter >= 0 && a != filter && b != filter) continue;
            var sm = Summary(sim, f, new() { a }, new() { b })!;
            Console.WriteLine($"  {sm.A + "-" + sm.B,-12} {sm.Km,6:F0} {sm.Count,5}  {sm.Mix,-40} {sm.Two,9:F2} {sm.Pasture,8:F2} {sm.People,8:F2} {sm.RecordedKm,9:F0}");
        }
    }

    // ------------------------------------------------------------------ the 1337 test list

    sealed class TestEdge
    {
        public string Id { get; set; } = "";
        public string What { get; set; } = "";
        public List<string> A { get; set; } = new();
        public List<string> B { get; set; } = new();
        public string Class { get; set; } = "";
        public bool Recorded { get; set; }
        public string Check { get; set; } = "";
        public string Confidence { get; set; } = "";
        public string Evidence { get; set; } = "";
        public List<string> Sources { get; set; } = new();
    }

    static void TestList(Simulation sim, FrontierResult f, string path)
    {
        var json = string.Join("\n", File.ReadAllLines(path).Where(l => !l.TrimStart().StartsWith("//")));
        var list = JsonSerializer.Deserialize<List<TestEdge>>(json, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower }) ?? new();
        Console.WriteLine($"\nThe edges of 1337 whose class the research establishes ({Path.GetFileName(path)}, {list.Count} edges):");
        Console.WriteLine("  shadow: the derived class of §7 (the majority of the frontier's km), or \"recorded\" where a commission would pay on");
        Console.WriteLine("  most of it (the shadow has no records; \"would this edge be recorded\" stands for the recorded class).");
        Console.WriteLine($"  {"id",-12} {"conf.",-8} {"expected",-10} {"shadow",-10} {"agree",-5} {"derived",-10} {"rec.",-4} {"km",5}  {"class mix (by km)",-34} {"two coll.",9} {"pasture",8} {"counted",8} {"seiz.",6}  why");
        var agree = new Dictionary<string, (int Yes, int N)>();
        var agreeDerived = new Dictionary<string, (int Yes, int N)>();
        var agreeConf = new Dictionary<string, (int Yes, int N)>();
        int recYes = 0, recN = 0;
        var tagIndex = sim.State.Countries.Where(c => c.Alive).ToDictionary(c => c.Tag, c => c.Id);
        int missing = 0;
        foreach (var t in list)
        {
            var a = t.A.Where(tagIndex.ContainsKey).Select(tg => tagIndex[tg]).ToHashSet();
            var b = t.B.Where(tagIndex.ContainsKey).Select(tg => tagIndex[tg]).ToHashSet();
            var sm = a.Count > 0 && b.Count > 0 ? Summary(sim, f, a, b) : null;
            if (sm == null)
            {
                missing++;
                Console.WriteLine($"  {t.Id,-12} {t.Confidence,-8} {t.Class,-10} {"(no edge on the map)",-30}");
                continue;
            }
            string derived = Simulation.ClassName(sm.Majority).Split(' ')[0];
            bool shadowRecorded = sm.RecordedKm > sm.Km / 2;
            string shadow = shadowRecorded ? "recorded" : derived;
            bool ok = shadow == t.Class;
            Add(agree, t.Class, ok);
            Add(agreeConf, t.Confidence, ok);
            if (t.Class != "recorded") Add(agreeDerived, t.Class, derived == t.Class);
            recN++;
            if (shadowRecorded == t.Recorded) recYes++;
            Console.WriteLine($"  {t.Id,-12} {t.Confidence,-8} {t.Class,-10} {shadow,-10} {(ok ? "yes" : "NO"),-5} {derived,-10} {(shadowRecorded ? "yes" : "no"),-4} {sm.Km,5:F0}  {sm.Mix,-34} {sm.Two,9:F2} {sm.Pasture,8:F2} {sm.People,8:F2} {sm.Seizures,6:F2}  {Why(sim, f, a, b)}");
        }
        Console.WriteLine("  Agreement by expected class: " + Summ(agree) + (missing > 0 ? $"; {missing} not on the map" : ""));
        Console.WriteLine("  Derived class alone (records aside): " + Summ(agreeDerived));
        Console.WriteLine($"  Would be recorded, against recorded in 1337: {recYes} of {recN} agree. By confidence: " + Summ(agreeConf));
        WrongIf(sim, f, list, tagIndex);
    }

    static void Add(Dictionary<string, (int Yes, int N)> d, string k, bool ok)
    {
        var (y, n) = d.GetValueOrDefault(k);
        d[k] = (y + (ok ? 1 : 0), n + 1);
    }

    static string Summ(Dictionary<string, (int Yes, int N)> d) =>
        string.Join("; ", d.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key} {kv.Value.Yes} of {kv.Value.N}")) + $"; all {d.Values.Sum(v => v.Yes)} of {d.Values.Sum(v => v.N)}";

    /// <summary>The causes behind a frontier's class in a few words: which side is beyond ordinary reach and on what.</summary>
    static string Why(Simulation sim, FrontierResult f, HashSet<int> a, HashSet<int> b)
    {
        var parts = new List<string>();
        foreach (var (set, label) in new[] { (a, "A"), (b, "B") })
        {
            var own = new List<EdgeSide>();
            foreach (var e in f.Edges)
            {
                if (set.Contains(e.A.Owner) && (a.Contains(e.B.Owner) || b.Contains(e.B.Owner)) && !set.Contains(e.B.Owner)) own.Add(e.A);
                if (set.Contains(e.B.Owner) && (a.Contains(e.A.Owner) || b.Contains(e.A.Owner)) && !set.Contains(e.A.Owner)) own.Add(e.B);
            }
            if (own.Count == 0) continue;
            int notOrd = own.Count(sd => !sd.Ordinary), empty = own.Count(sd => !sd.Settled);
            int byLord = own.Count(sd => f.Source[(int)ReachChannel.Revenue][sd.Province] is int si && si >= 0 && f.Input.Sources[si].Scope >= 0);
            double rev = own.Average(sd => Math.Min(99, f.DaysOf(ReachChannel.Revenue, sd.Province)));
            double force = own.Average(sd => Math.Min(99, f.DaysOf(ReachChannel.Force, sd.Province)));
            parts.Add($"{label}: {own.Count - notOrd}/{own.Count} ordinary ({byLord} from a lord's seat), revenue {rev:F1} d, force {force:F1} d" + (empty > 0 ? $", {empty} almost empty" : ""));
        }
        return string.Join("; ", parts);
    }

    static void WrongIf(Simulation sim, FrontierResult f, List<TestEdge> list, Dictionary<string, int> tags)
    {
        Console.WriteLine("\nThe design's \"wrong if\" checks (frontiers.md §12 item 0):");
        foreach (var group in list.Where(t => t.Check.Length > 0).GroupBy(t => t.Check))
        {
            foreach (var t in group)
            {
                var a = t.A.Where(tags.ContainsKey).Select(tg => tags[tg]).ToHashSet();
                var b = t.B.Where(tags.ContainsKey).Select(tg => tags[tg]).ToHashSet();
                var sm = a.Count > 0 && b.Count > 0 ? Summary(sim, f, a, b) : null;
                if (sm == null) { Console.WriteLine($"  [{group.Key}] {t.Id}: not on the map"); continue; }
                string verdict = group.Key switch
                {
                    "not_open" => sm.KmByClass[EdgeClass.Open] > 0 ? $"FAILS: {sm.KmByClass[EdgeClass.Open]:F0} km open" : "holds: no stretch is open",
                    "not_recorded" => sm.RecordedKm > 0 ? $"FAILS: a commission would pay on {sm.RecordedKm:F0} of {sm.Km:F0} km" : "holds: no commission would pay",
                    "people_largest" => sm.People > Math.Max(sm.Two, Math.Max(sm.Pasture, sm.Seizures)) ? "holds: people counted is the largest term"
                        : $"FAILS: people counted {sm.People:F2} against two collectors {sm.Two:F2}, pasture {sm.Pasture:F2}, seizures {sm.Seizures:F2}",
                    _ => "",
                };
                Console.WriteLine($"  [{group.Key}] {t.Id} ({sm.Mix}): {verdict}");
            }
        }
    }

    // ------------------------------------------------------------------ every edge

    static void Edges(Simulation sim, FrontierResult f, Dictionary<string, string> opts)
    {
        HashSet<int>? only = null;
        if (opts.TryGetValue("pair", out var pr) || opts.TryGetValue("realm", out pr))
            only = pr.Split(',').Select(t => sim.State.Countries.FindIndex(c => c.Tag == t.Trim())).Where(i => i >= 0).ToHashSet();
        bool pair = opts.ContainsKey("pair");
        Console.WriteLine("\nEdges:");
        foreach (var e in f.Edges)
        {
            if (only != null && (pair ? !(only.Contains(e.A.Owner) && only.Contains(e.B.Owner)) : !(only.Contains(e.A.Owner) || only.Contains(e.B.Owner)))) continue;
            Console.Write(sim.FrontierEdgeText(f, e));
        }
    }

    // ------------------------------------------------------------------ helpers

    static string Pct(double a, double b) => b > 0 ? $"{100 * a / b:F0}%" : "-";

    static double Spearman(IEnumerable<double> xs, IEnumerable<double> ys)
    {
        var a = Ranks(xs.ToArray());
        var b = Ranks(ys.ToArray());
        double ma = a.Average(), mb = b.Average(), num = 0, da = 0, db = 0;
        for (int i = 0; i < a.Length; i++) { num += (a[i] - ma) * (b[i] - mb); da += (a[i] - ma) * (a[i] - ma); db += (b[i] - mb) * (b[i] - mb); }
        return da > 0 && db > 0 ? num / Math.Sqrt(da * db) : 0;

        static double[] Ranks(double[] v)
        {
            var idx = Enumerable.Range(0, v.Length).OrderBy(i => v[i]).ToArray();
            var r = new double[v.Length];
            for (int i = 0; i < idx.Length;)
            {
                int j = i;
                while (j + 1 < idx.Length && v[idx[j + 1]] == v[idx[i]]) j++;
                for (int k = i; k <= j; k++) r[idx[k]] = (i + j) / 2.0;
                i = j + 1;
            }
            return r;
        }
    }
}
