using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// <c>p1337 persons [--world earth] [--years 50] [--seed 1] [--profile]</c>: persons after a run (docs/design/persons.md):
/// knowledge by field and by kind of person (rulers, regents, lords, officers, commanders, clergy, other men, women);
/// the correlation of aptitude with competence in a person's main field among adult laymen of one rank (the design's
/// calibration, 0.4-0.6); the gain of a field against years of full use, beside the design's curve and the period's
/// times (P§2.5); how often a councillor's field is one he never practised before his office; and the ties (stage 1).
/// </summary>
static class PersonsReport
{
    public static int Command(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        int seed = opts.TryGetValue("seed", out var s) ? int.Parse(s) : 1;
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 50;
        Dump = opts.TryGetValue("dump", out var d) ? int.Parse(d) : 0;
        if (!data.Persons.Enabled) { Console.WriteLine("Persons are off (common/persons enabled false)."); return 1; }
        var t0 = System.Diagnostics.Stopwatch.StartNew();
        var sim = Simulation.NewGame(data, (ulong)seed);
        double personsMs = 0;
        if (opts.ContainsKey("profile")) sim.Profiler = (k, ms) => { if (k == "persons") personsMs += ms; };
        for (int i = 0; i < years * 365; i++) sim.Tick();
        Console.WriteLine($"{sim.Date}: {years} years on seed {seed} in {t0.Elapsed.TotalSeconds:F1} s" + (opts.ContainsKey("profile") ? $" (monthly persons pass {personsMs / 1000:F2} s)" : ""));
        Print(sim);
        return 0;
    }

    sealed class Row
    {
        public Character C = null!;
        public PersonRecord R = null!;
        public string Kind = "";
        public string Rank = "";
    }

    public static void Print(Simulation sim)
    {
        var st = sim.State;
        var ps = st.Persons;
        if (ps == null) { Console.WriteLine("No persons state."); return; }
        int living = st.Characters.Count(c => c.Alive);
        Console.WriteLine($"Records {ps.Records.Count} (characters kept {st.Characters.Count}, living {living}); spells {ps.Records.Sum(r => r.Career.Count)}; ties {ps.Ties.Count}");

        // Who is who now.
        var rulers = new HashSet<int>(st.Countries.Where(k => k.Alive && k.Ruler >= 0).Select(k => k.Ruler));
        var regents = new HashSet<int>(st.Countries.Where(k => k.Alive && k.Minority && k.Regent >= 0).Select(k => k.Regent));
        var lordHeads = new HashSet<int>(st.Realm.Lords.Where(l => l.Alive && l.Head >= 0).Select(l => l.Head));
        var commanders = new HashSet<int>(st.Armies.Where(a => a.Commander >= 0).Select(a => a.Commander));
        var officers = new Dictionary<int, (int Realm, Office Office)>();
        foreach (var k in st.Countries.Where(k => k.Alive))
            foreach (var o in Enum.GetValues<Office>())
                if (sim.OfficeHolder(k.Id, o) is { } h) officers.TryAdd(h.Id, (k.Id, o));
        var rows = new List<Row>();
        foreach (var c in st.Characters)
        {
            if (!c.Alive || sim.AgeOf(c) < sim.CR.MajorityAge || sim.Person(c.Id) is not { } r) continue;
            string kind = rulers.Contains(c.Id) ? "rulers" : regents.Contains(c.Id) ? "regents" : lordHeads.Contains(c.Id) ? "lords"
                : officers.ContainsKey(c.Id) ? "officers" : commanders.Contains(c.Id) ? "commanders" : c.Church ? "clergy" : c.Female ? "women" : "other men";
            string rank = rulers.Contains(c.Id) ? "ruler" : lordHeads.Contains(c.Id) ? "lord" : c.House >= 0 ? "house" : "outsider";
            rows.Add(new Row { C = c, R = r, Kind = kind, Rank = rank });
        }

        // Aptitude.
        var apts = ps.Records.Where(r => sim.Ch(r.Id) is { Alive: true }).Select(Simulation.AptitudeOf).ToList();
        Console.WriteLine($"\nAptitude of the living (hidden): n {apts.Count}, mean {apts.DefaultIfEmpty().Average():F2}, SD {Sd(apts):F2}; " +
                          $"by source: born under persons {ps.Records.Count(r => r.Source == 0)}, from old skills {ps.Records.Count(r => r.Source == 1)}, untracked family {ps.Records.Count(r => r.Source == 2)}; " +
                          $"inbred (F > 0) {ps.Records.Count(r => r.Inbreeding > 0)}, mean F of those {ps.Records.Where(r => r.Inbreeding > 0).Select(r => r.Inbreeding / 100.0).DefaultIfEmpty().Average():F2}%");

        // Knowledge by field and kind.
        Console.WriteLine("\nKnowledge of adults by kind of person: median [p10-p90], share at 0.6 or more (a working command), share above 0.8");
        Console.WriteLine($"{"kind",-11} {"n",5}  " + string.Join("  ", KnowledgeField.Ids.Select(f => $"{f,-26}")));
        string[] kinds = { "rulers", "regents", "lords", "officers", "commanders", "clergy", "other men", "women" };
        foreach (var kind in kinds.Append("all"))
        {
            var group = kind == "all" ? rows : rows.Where(x => x.Kind == kind).ToList();
            if (group.Count == 0) continue;
            var cells = new List<string>();
            for (int f = 0; f < KnowledgeField.Count; f++)
            {
                var v = group.Select(x => Simulation.LevelOf(x.R, f)).OrderBy(x => x).ToList();
                cells.Add($"{Q(v, 0.5):F2} [{Q(v, 0.1):F2}-{Q(v, 0.9):F2}] {Share(v, 0.6),4:P0} {Share(v, 0.8),4:P0}".PadRight(26));
            }
            Console.WriteLine($"{kind,-11} {group.Count,5}  " + string.Join("  ", cells));
        }
        var laymen40 = rows.Where(x => !x.C.Female && !x.C.Church && sim.AgeOf(x.C) >= 40).ToList();
        int masters = laymen40.Count(x => Simulation.LevelOf(x.R, KnowledgeField.War) > 0.8 && Simulation.LevelOf(x.R, KnowledgeField.Accounts) > 0.8);
        Console.WriteLine($"Laymen of 40 or more who are masters of war and accounts at once: {masters} of {laymen40.Count} " +
                          $"({(laymen40.Count > 0 ? (double)masters / laymen40.Count : 0):P0}; the design is wrong above a third, §12)");

        // Aptitude against competence.
        Console.WriteLine("\nAptitude against competence in the main field (the field of most years of use), adult laymen; target r 0.4-0.6 (§1.2, §13)");
        var lay = rows.Where(x => !x.C.Church && !x.C.Female).ToList();
        double pooledNum = 0; int pooledN = 0;
        foreach (var rank in new[] { "ruler", "lord", "house", "outsider" })
        {
            var g = lay.Where(x => x.Rank == rank).ToList();
            if (g.Count < 5) continue;
            var a = g.Select(x => Simulation.AptitudeOf(x.R)).ToList();
            var l = g.Select(x => Simulation.LevelOf(x.R, MainField(x.R))).ToList();
            var yrs = g.Select(x => Simulation.YearsOf(x.R, MainField(x.R))).ToList();
            double r = Corr(a, l);
            pooledNum += r * g.Count; pooledN += g.Count;
            var practised = g.Where(x => Simulation.YearsOf(x.R, MainField(x.R)) >= 2).ToList();
            double r2 = practised.Count >= 5 ? Corr(practised.Select(x => Simulation.AptitudeOf(x.R)).ToList(), practised.Select(x => Simulation.LevelOf(x.R, MainField(x.R))).ToList()) : double.NaN;
            Console.WriteLine($"  {rank,-9} n {g.Count,5}  r {r,5:F2}  (with 2+ years in the field: n {practised.Count,5}, r {r2,5:F2}); r(years of use, level) {Corr(yrs, l),5:F2}; " +
                              $"median years {Q(yrs.OrderBy(v => v).ToList(), 0.5):F1}, median level {Q(l.OrderBy(v => v).ToList(), 0.5):F2}");
        }
        if (pooledN > 0) Console.WriteLine($"  within ranks, weighted: r {pooledNum / pooledN:F2}");
        foreach (var (src, name) in new[] { (0, "born under persons"), (1, "from old skills (§11.1)"), (2, "untracked family") })
        {
            var g = lay.Where(x => x.R.Source == src).ToList();
            if (g.Count < 5) continue;
            Console.WriteLine($"  {name}: n {g.Count}, r {Corr(g.Select(x => Simulation.AptitudeOf(x.R)).ToList(), g.Select(x => Simulation.LevelOf(x.R, MainField(x.R))).ToList()):F2}; " +
                              "by rank " + string.Join(", ", new[] { "ruler", "lord", "house", "outsider" }.Select(rk => (rk, h: g.Where(x => x.Rank == rk).ToList())).Where(t => t.h.Count >= 5)
                                  .Select(t => $"{t.rk} n {t.h.Count} r {Corr(t.h.Select(x => Simulation.AptitudeOf(x.R)).ToList(), t.h.Select(x => Simulation.LevelOf(x.R, MainField(x.R))).ToList()):F2}")));
        }
        // Per field, among those still learning it (2 to 8 years of use).
        var perField = new List<string>();
        for (int f = 0; f < KnowledgeField.Count; f++)
        {
            var g = lay.Where(x => Simulation.YearsOf(x.R, f) is >= 2 and <= 8).ToList();
            perField.Add($"{KnowledgeField.Ids[f]} n {g.Count} r {(g.Count >= 5 ? Corr(g.Select(x => Simulation.AptitudeOf(x.R)).ToList(), g.Select(x => Simulation.LevelOf(x.R, f)).ToList()) : double.NaN):F2}");
        }
        Console.WriteLine("  laymen with 2-8 years of use of a field: " + string.Join("; ", perField));

        // The gain curve.
        Console.WriteLine("\nLevel against years of full use (all living with a record): median level by bin; the design's curve 1 - e^(-Y/τ) at a = 0 without forgetting");
        double[] bins = { 0, 0.5, 1, 2, 4, 7, 12, 20, 100 };
        Console.WriteLine($"{"field",-9} τ  " + string.Join(" ", Enumerable.Range(0, bins.Length - 1).Select(i => $"{bins[i]}-{bins[i + 1]}y".PadLeft(14))));
        var all = ps.Records.Where(r => sim.Ch(r.Id) is { Alive: true }).ToList();
        for (int f = 0; f < KnowledgeField.Count; f++)
        {
            double tau = sim.PR.FieldList[f].Tau;
            var cells = new List<string>();
            for (int i = 0; i < bins.Length - 1; i++)
            {
                var g = all.Where(r => Simulation.YearsOf(r, f) >= bins[i] && Simulation.YearsOf(r, f) < bins[i + 1]).Select(r => Simulation.LevelOf(r, f)).OrderBy(v => v).ToList();
                double mid = Math.Min(bins[i + 1], 30) / 2 + bins[i] / 2;
                cells.Add($"{(g.Count > 0 ? Q(g, 0.5).ToString("F2") : "  - ")}/{1 - Math.Exp(-mid / tau):F2} n{g.Count}".PadLeft(14));
            }
            Console.WriteLine($"{KnowledgeField.Ids[f],-9} {tau,-2} " + string.Join(" ", cells));
        }
        Console.WriteLine("  the period's times to working competence (P§2.5): accounts 2 years of school then 5+ of practice; law 5-7; letters 5-7 (15-25 for examinations); war 6-7, careers of 20+");
        // Time to 0.63 at full use, by aptitude (the model's own curve, to read against the routes).
        var lam = sim.PR.Aptitude.Learning;
        Console.WriteLine("  years of full use to 0.63 at a = -1, 0, +1, +2: " + string.Join("; ", Enumerable.Range(0, KnowledgeField.Count).Select(f =>
            $"{KnowledgeField.Ids[f]} " + string.Join("/", new[] { -1.0, 0, 1, 2 }.Select(a => YearsTo(0.63, sim.PR.FieldList[f].Tau, 1 + lam * a).ToString("F1"))))));

        // The routes, stepped yearly by the model (Simulation.Step) at a = -1, 0, +1 from nothing, with the uses in data.
        Console.WriteLine("  the routes the game records, by the model (level reached at a = -1 / 0 / +1, from nothing, D = 1):");
        void Route(string name, string use, int field, int years, double start = 0)
        {
            var mix = sim.PR.Use(use);
            double u = Math.Min(1, mix[field]);
            double tot = mix.Sum(x => Math.Min(1, x));
            if (tot > 1) u /= tot;
            var cells = new[] { -1.0, 0, 1 }.Select(a =>
            {
                double L = start, peak = start, y = 0;
                for (int i = 0; i < years; i++) { L = Simulation.Step(sim.PR.FieldList[field], L, peak, y, u, 1 + lam * a, 1, 1); peak = Math.Max(peak, L); y += u; }
                return L.ToString("F2");
            });
            Console.WriteLine($"    {name,-58} {KnowledgeField.Ids[field],-8} after {years,2} y: {string.Join(" / ", cells)}");
        }
        int boyhood = sim.CR.MajorityAge - sim.PR.Upbringing.FromAge;
        Route("raised in a lord's household (page and squire)", "upbringing_household", KnowledgeField.War, boyhood);
        Route("raised at a ruler's court", "upbringing_court", KnowledgeField.Letters, boyhood);
        Route("the Church (clerk, from majority)", "church", KnowledgeField.Letters, 5);
        Route("the Church (clerk, from majority)", "church", KnowledgeField.Law, 7);
        Route("treasurer (P§2.5: abacus school 2 y, then the counting house)", "office_treasurer", KnowledgeField.Accounts, 2);
        Route("treasurer", "office_treasurer", KnowledgeField.Accounts, 5);
        Route("chancellor (P§2.5: law 5-7 y at a university)", "office_chancellor", KnowledgeField.Law, 6);
        Route("marshal (P§2.5: janissary novices 6-7 y)", "office_marshal", KnowledgeField.War, 6);
        Route("a reign", "reign", KnowledgeField.Accounts, 10);
        Route("a lordship", "lordship", KnowledgeField.Accounts, 10);

        // Councillors.
        Console.WriteLine("\nCouncillors (who holds each office now): the office's field, his level, and whether he practised it before the office");
        var offField = new Dictionary<Office, int[]> { [Office.Chancellor] = new[] { KnowledgeField.Law, KnowledgeField.Letters }, [Office.Treasurer] = new[] { KnowledgeField.Accounts }, [Office.Marshal] = new[] { KnowledgeField.War } };
        foreach (var o in Enum.GetValues<Office>())
        {
            int n = 0, never = 0, low = 0;
            var levels = new List<double>();
            foreach (var k in st.Countries.Where(k => k.Alive))
            {
                if (sim.OfficeHolder(k.Id, o) is not { } h || sim.Person(h.Id) is not { } r) continue;
                n++;
                int f = offField[o].OrderByDescending(x => Simulation.LevelOf(r, x)).First();
                double lv = Simulation.LevelOf(r, f);
                levels.Add(lv);
                if (lv < 0.3) low++;
                // Years of use before this office: all years less those the open office spell gave.
                double fromOffice = 0;
                foreach (var sp in r.Career)
                    if (sp.Kind == SpellKind.Office && sp.Ref == (int)o && sp.Realm == k.Id)
                        fromOffice += Math.Max(0, (sp.IsOpen ? st.Day : sp.End) - sp.Start) / 365.0 * sim.SpellUse(h, sp)[f];
                if (Simulation.YearsOf(r, f) - fromOffice < 0.25) never++;
            }
            levels.Sort();
            Console.WriteLine($"  {o,-10} held in {n,3} realms: median level {Q(levels, 0.5):F2}; below 0.3 {(n > 0 ? (double)low / n : 0):P0}; " +
                              $"never practised the field before the office {never} ({(n > 0 ? (double)never / n : 0):P0})");
        }

        // Spells.
        var spellKinds = ps.Records.SelectMany(r => r.Career).GroupBy(x => x.Kind).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}");
        Console.WriteLine($"\nSpells by kind: {string.Join(", ", spellKinds)}");
        var langs = rows.Select(x => x.R.Languages.Count(l => l.Level >= sim.PR.Languages.Shown * 10000)).ToList();
        var places = rows.Select(x => x.R.Places.Count).ToList();
        Console.WriteLine($"Adults' languages spoken: mean {langs.DefaultIfEmpty().Average():F2} (2+: {Share(langs.Select(v => (double)v).ToList(), 2):P0}); regions known: mean {places.DefaultIfEmpty().Average():F2}");
        PersonsTiesReport.Print(sim, rows.Select(x => (x.C, x.Kind)).ToList(), lordHeads);
        if (Dump > 0)
            foreach (var kind in kinds)
                foreach (var x in rows.Where(x => x.Kind == kind).Take(Dump))
                {
                    Console.WriteLine($"\n[{kind}] {sim.NameOf(x.C)} ({x.C.Id}), {sim.AgeOf(x.C)}, a {Simulation.AptitudeOf(x.R):F2}, source {x.R.Source}; " +
                                      string.Join(" ", Enumerable.Range(0, KnowledgeField.Count).Select(f => $"{KnowledgeField.Ids[f]} {Simulation.LevelOf(x.R, f):F2}/{Simulation.YearsOf(x.R, f):F1}y")));
                    foreach (var sp in x.R.Career) Console.WriteLine($"    {sim.DescribeSpell(sp)}");
                }
    }

    public static int Dump;

    static int MainField(PersonRecord r)
    {
        int best = 0;
        for (int f = 1; f < KnowledgeField.Count; f++) if (r.Years[f] > r.Years[best]) best = f;
        return best;
    }

    static double YearsTo(double level, double tau, double learn)
    {
        double L = 0; int n = 0;
        while (L < level && n < 200) { L += learn / tau * (1 - L); n++; }
        return n - (L - level) / Math.Max(1e-9, learn / tau * (1 - L + (L - level)));
    }

    public static double Q(List<double> sorted, double q) => sorted.Count == 0 ? double.NaN : sorted[Math.Clamp((int)Math.Floor(q * (sorted.Count - 1) + 0.5), 0, sorted.Count - 1)];
    public static double Share(List<double> v, double min) => v.Count == 0 ? 0 : (double)v.Count(x => x >= min) / v.Count;
    static double Sd(List<double> v)
    {
        if (v.Count < 2) return 0;
        double m = v.Average();
        return Math.Sqrt(v.Sum(x => (x - m) * (x - m)) / (v.Count - 1));
    }

    public static double Corr(List<double> a, List<double> b)
    {
        int n = a.Count;
        if (n < 3) return double.NaN;
        double ma = a.Average(), mb = b.Average(), sab = 0, saa = 0, sbb = 0;
        for (int i = 0; i < n; i++) { sab += (a[i] - ma) * (b[i] - mb); saa += (a[i] - ma) * (a[i] - ma); sbb += (b[i] - mb) * (b[i] - mb); }
        return saa > 0 && sbb > 0 ? sab / Math.Sqrt(saa * sbb) : double.NaN;
    }
}

/// <summary>The ties part of the persons report (stage 1, persons.md §3, §12).</summary>
static class PersonsTiesReport
{
    public static void Print(Simulation sim, List<(Character C, string Kind)> adults, HashSet<int> lordHeads)
    {
        if (sim.State.Persons is not { } ps || !sim.TiesOn) return;
        var st = sim.State;
        Console.WriteLine($"\nTies: {ps.Ties.Count} stored; by kind " + string.Join(", ", ps.Ties.GroupBy(t => t.Kind).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}")));
        Console.WriteLine("  by basis " + string.Join(", ", ps.Ties.GroupBy(t => t.Basis).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}")) +
                          $"; with a body (a lender) {ps.Ties.Count(t => t.A < 0 || t.B < 0)}; inherited {ps.Ties.Count(t => t.Inherited)}");
        var promises = ps.Ties.Select(sim.PromisesOn).ToList();
        Console.WriteLine($"  promises kept {promises.Sum(p => p.Kept)}, broken {promises.Sum(p => p.Broken)} (of them read from court commitments: kept " +
                          $"{promises.Sum(p => p.Kept) - ps.Ties.Sum(t => t.Kept)}, broken {promises.Sum(p => p.Broken) - ps.Ties.Sum(t => t.Broken)}" +
                          $"{(sim.CommitmentsOn ? "" : ", which are off")}); favours {ps.Ties.Sum(t => t.FavoursAB + t.FavoursBA)}");
        // Per adult tracked man, by kind of person: the design's band is a median of 4-20 (§12, P§3.10).
        Console.WriteLine("\nStored ties per adult man (median [p10-p90], share with none); the design is wrong if the median is outside 4-20 (§12)");
        var men = adults.Where(x => !x.C.Female).ToList();
        foreach (var kind in men.Select(x => x.Kind).Distinct().Append("all men"))
        {
            var g = kind == "all men" ? men : men.Where(x => x.Kind == kind).ToList();
            if (g.Count == 0) continue;
            var n = g.Select(x => (double)sim.TiesOf(x.C.Id).Count).OrderBy(v => v).ToList();
            var byKind = g.SelectMany(x => sim.TiesOf(x.C.Id)).GroupBy(t => t.Kind).OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Count() / (double)g.Count:F1}");
            Console.WriteLine($"  {kind,-11} n {g.Count,5}: {PersonsReport.Q(n, 0.5),4:F0} [{PersonsReport.Q(n, 0.1):F0}-{PersonsReport.Q(n, 0.9):F0}], none {1 - PersonsReport.Share(n, 1):P0}; per man {string.Join(", ", byKind)}");
        }
        var women = adults.Where(x => x.C.Female).Select(x => (double)sim.TiesOf(x.C.Id).Count).OrderBy(v => v).ToList();
        if (women.Count > 0) Console.WriteLine($"  women       n {women.Count,5}: {PersonsReport.Q(women, 0.5),4:F0} [{PersonsReport.Q(women, 0.1):F0}-{PersonsReport.Q(women, 0.9):F0}]");
        // Across borders: the two ends live in different realms.
        int both = 0, across = 0;
        var acrossByKind = new SortedDictionary<TieKind, (int All, int Across)>();
        foreach (var t in ps.Ties)
        {
            if (t.A < 0 || t.B < 0 || sim.Ch(t.A) is not { } a || sim.Ch(t.B) is not { } b) continue;
            both++;
            bool x = a.Country != b.Country;
            if (x) across++;
            var v = acrossByKind.GetValueOrDefault(t.Kind);
            acrossByKind[t.Kind] = (v.All + 1, v.Across + (x ? 1 : 0));
        }
        Console.WriteLine($"\nAcross realm borders (the two ends live in different realms): {across} of {both} ties between persons ({(both > 0 ? (double)across / both : 0):P0}); " +
                          string.Join(", ", acrossByKind.Select(kv => $"{kv.Key} {(kv.Value.All > 0 ? (double)kv.Value.Across / kv.Value.All : 0):P0}")));
        // Lords' heads and their ruler: kin and homage are read, never stored; the design wants at least half with some
        // other tie after 50 years (§12).
        int lords = 0, tied = 0, kin = 0, tiedOrKin = 0;
        var how = new SortedDictionary<TieKind, int>();
        foreach (var l in st.Realm.Lords)
        {
            if (!l.Alive || l.Head < 0 || sim.Ch(l.Head) is not { Alive: true } head || l.Realm < 0 || l.Realm >= st.Countries.Count) continue;
            int ruler = st.Countries[l.Realm].Ruler;
            if (ruler < 0 || ruler == head.Id || sim.Ch(ruler) is not { } king) continue;
            lords++;
            var ties = sim.TiesOf(head.Id).Where(t => t.A == ruler || t.B == ruler).ToList();
            bool isKin = head.House == king.House && head.House >= 0;
            if (ties.Count > 0) tied++;
            if (isKin) kin++;
            if (ties.Count > 0 || isKin) tiedOrKin++;
            foreach (var t in ties) how[t.Kind] = how.GetValueOrDefault(t.Kind) + 1;
        }
        Console.WriteLine($"Lords' heads with a stored tie to their ruler: {tied} of {lords} ({(lords > 0 ? (double)tied / lords : 0):P0}); of his house {kin}; either {(lords > 0 ? (double)tiedOrKin / lords : 0):P0} " +
                          $"(the design is wrong below half, §12); by kind " + string.Join(", ", how.Select(kv => $"{kv.Key} {kv.Value}")));
    }
}
