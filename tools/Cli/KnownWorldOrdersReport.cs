using System.Diagnostics;
using Sim;
using Sim.Data;
using Sim.State;

/// <summary>
/// <c>p1337 known-world orders [--world w] [--years n] [--seeds 1,2]</c> (docs/design/known_world.md §16, stage KW1):
/// the same game with the known world's orders on and off (the known world kept in both), and what courts did: wars
/// declared, alliances made, marriages across realms, posts founded and trade between realms, each by the grade the
/// actor held of the other at the time (its ties left out: the war or the alliance itself makes one); what the orders
/// refused, by kind and by the actor's part of the world; the farthest pairs that still acted; and the seconds a year.
/// </summary>
static class KnownWorldOrdersReport
{
    sealed record Act(string Kind, int Year, int Actor, int Target, int Province, KnownGrade Grade, double Km, bool Neighbours);

    sealed class Run
    {
        public bool On;
        public int Seed;
        public double Seconds, AiMs;
        public int Years;
        public readonly List<Act> Acts = new();
        public KnownRefusalLog? Refusals;
        public readonly Dictionary<int, string> Names = new();
    }

    static readonly string[] Kinds = { "war", "alliance", "marriage", "founding", "trade" };

    public static int Main(Dictionary<string, string> opts, Func<GameData> load)
    {
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 20;
        var seeds = (opts.TryGetValue("seeds", out var ss) ? ss : opts.GetValueOrDefault("seed", "1")).Split(',').Select(int.Parse).ToArray();
        var runs = new List<Run>();
        foreach (int seed in seeds)
            foreach (bool on in new[] { true, false })
            {
                var data = load();
                data.Defines.KnownWorldEnabled = true;
                data.Defines.KnownWorldOrders = on;
                var r = new Run { On = on, Seed = seed, Years = years };
                Play(data, r);
                runs.Add(r);
                Console.WriteLine($"seed {seed}, orders {(on ? "on" : "off")}: {r.Seconds / years:F2} s a year (the AI {r.AiMs / 1000 / years:F2} s), " +
                                  string.Join(", ", Kinds.Select(k => $"{r.Acts.Count(a => a.Kind == k)} {k}")));
            }
        Console.WriteLine();
        Console.WriteLine("Acts by the grade the actor held of the other (ties left out), orders off -> on, summed over the seeds:");
        Console.WriteLine($"  {"",-10} {"chart",-20}{"itinerary",-20}{"report",-20}{"rumour",-20}{"unknown",-20}");
        foreach (var k in Kinds)
        {
            string Cell(KnownGrade g) => $"{runs.Where(r => !r.On).Sum(r => r.Acts.Count(a => a.Kind == k && a.Grade == g))} -> {runs.Where(r => r.On).Sum(r => r.Acts.Count(a => a.Kind == k && a.Grade == g))}";
            Console.WriteLine($"  {k,-10} {Cell(KnownGrade.Chart),-20}{Cell(KnownGrade.Itinerary),-20}{Cell(KnownGrade.Report),-20}{Cell(KnownGrade.Rumour),-20}{Cell(KnownGrade.Unknown),-20}");
        }
        foreach (var r in runs.Where(r => r.On))
        {
            Console.WriteLine();
            Console.WriteLine($"Seed {r.Seed}, orders on: refused for want of knowledge (each court, target and kind once a year), by the actor's part of the world:");
            var refused = r.Refusals!.Seen;
            var regions = refused.Select(x => Region(r, x.Court)).Distinct().OrderBy(x => x).ToList();
            var purposes = Enum.GetValues<KnownPurpose>();
            Console.WriteLine($"  {"",-22}" + string.Concat(purposes.Select(p => $"{p,-9}")) + "all");
            foreach (var reg in regions)
                Console.WriteLine($"  {reg,-22}" + string.Concat(purposes.Select(p => $"{refused.Count(x => x.Purpose == p && Region(r, x.Court) == reg),-9}")) + refused.Count(x => Region(r, x.Court) == reg));
            Console.WriteLine($"  {"total",-22}" + string.Concat(purposes.Select(p => $"{refused.Count(x => x.Purpose == p),-9}")) + refused.Count);
            Console.WriteLine($"  The farthest pairs that still acted, land neighbours left out (wars, alliances, marriages, posts; km between seats):");
            foreach (var a in r.Acts.Where(a => a.Kind != "trade" && !a.Neighbours).OrderByDescending(a => a.Km).Take(10))
                Console.WriteLine($"    {a.Km,7:F0} km  {a.Year}  {a.Kind,-9} {Name(r, a.Actor)} [{Region(r, a.Actor)}] -> " +
                                  (a.Target >= 0 ? $"{Name(r, a.Target)} [{Region(r, a.Target)}]" : $"province {a.Province}") + $"  ({GradeName(a.Grade)})");
            Console.WriteLine($"  The farthest trade (not filtered: the markets' own):");
            foreach (var a in r.Acts.Where(a => a.Kind == "trade").GroupBy(a => (a.Actor, a.Target)).Select(g => g.First()).OrderByDescending(a => a.Km).Take(5))
                Console.WriteLine($"    {a.Km,7:F0} km  {a.Year}  {Name(r, a.Actor)} [{Region(r, a.Actor)}] -> {Name(r, a.Target)} [{Region(r, a.Target)}]  ({GradeName(a.Grade)})");
        }
        return 0;
    }

    /// <summary><c>known-world why --court A --realm B [--years n]</c>: how court A knows realm B (names or tags; the
    /// first whose name contains the text), and what it may do to it.</summary>
    public static int Why(Dictionary<string, string> opts, Func<GameData> load)
    {
        var data = load();
        data.Defines.KnownWorldEnabled = true;
        data.Defines.KnownWorldOrders = true;
        var s = Simulation.NewGame(data, (ulong)(opts.TryGetValue("seed", out var sd) ? int.Parse(sd) : 1));
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 0;
        for (int d = 0; d < years * 365; d++) s.Tick();
        int Find(string what) =>
            s.State.Countries.FirstOrDefault(c => c.Alive && c.Tag == what)?.Id ??
            s.State.Countries.FirstOrDefault(c => c.Alive && c.Name.Contains(what, StringComparison.OrdinalIgnoreCase))?.Id ?? -1;
        int a = Find(opts.GetValueOrDefault("court", "")), b = Find(opts.GetValueOrDefault("realm", ""));
        if (a < 0 || b < 0) { Console.Error.WriteLine("known-world why: --court and --realm (a tag or part of a name)"); return 1; }
        var (g, age, p) = s.KnownRealm(a, b);
        Console.WriteLine($"{s.Date}: {s.CountryName(a)} knows {s.CountryName(b)} at {GradeName(g)} (news {age} months old; neighbours {s.AreNeighbours(a, b)}; " +
                          $"tie {s.TieWith(a, b) ?? "none"}; seats {Km(s, s.State.Countries[a].Capital, s.State.Countries[b].Capital):F0} km apart)");
        var (based, foreign) = s.CommunitiesOf(a);
        Console.WriteLine($"  communities heard: based {string.Join(", ", based.Select(c => s.Data.Cultures[c].Name))}; foreign {string.Join(", ", foreign.Select(c => s.Data.Cultures[c].Name))}");
        if (p >= 0) foreach (var line in s.KnownReason(a, p)) Console.WriteLine($"  {s.ProvinceName(p)}: {line}");
        s.State.PlayerCountry = a;
        foreach (var k in Enum.GetValues<KnownPurpose>().Where(k => k is KnownPurpose.War or KnownPurpose.Envoy or KnownPurpose.Embargo))
            Console.WriteLine($"  {k}: {s.KnownRefusal(a, b, k) ?? "may"}");
        return 0;
    }

    static string GradeName(KnownGrade g) => Simulation.GradeName(g);

    static string Name(Run r, int c) => r.Names.TryGetValue(c, out var n) ? n : $"#{c}";

    // The actor's part of the world, from its seat's latitude and longitude (worlds with coordinates).
    static string Region(Run r, int c) => r.Names.ContainsKey(-1000 - c) ? r.Names[-1000 - c] : "?";

    static string RegionAt(Simulation s, int p)
    {
        if (p < 0 || !s.Map.HasCoordinates || s.Map.Provinces[p].Lat is not double lat || s.Map.Provinces[p].Lon is not double lon) return "all";
        if (lon >= 150 || lon <= -100 && lat < 32 && lat > -60 && lon >= -180 && !(lon > -120 && lat > 12)) return "Pacific";
        if (lon < -30) return "Americas";
        if (lat >= 15 && lat <= 35 && lon >= -20 && lon < 34) return "North Africa";
        if (lat >= 12 && lat < 43 && lon >= 26 && lon < 63) return "Middle East";
        if (lat >= 35 && lon >= -30 && lon < 45) return "Europe";
        if (lat < 15 && lon >= -20 && lon < 52) return "Sub-Saharan Africa";
        if (lat >= 35 && lat < 56 && lon >= 45 && lon < 92) return "Steppe, Central Asia";
        if (lat >= 56) return "North";
        if (lat < 35 && lon >= 60 && lon < 92) return "South Asia";
        if (lat >= 18 && lon >= 92) return "East Asia";
        return "Southeast Asia";
    }

    static double Km(Simulation s, int a, int b)
    {
        if (a < 0 || b < 0) return 0;
        var pa = s.Map.Provinces[a]; var pb = s.Map.Provinces[b];
        if (s.Map.HasCoordinates && pa.Lat is double la && pa.Lon is double oa && pb.Lat is double lb && pb.Lon is double ob)
        {
            double r = Math.PI / 180, dla = (lb - la) * r, dlo = (ob - oa) * r;
            double h = Math.Sin(dla / 2) * Math.Sin(dla / 2) + Math.Cos(la * r) * Math.Cos(lb * r) * Math.Sin(dlo / 2) * Math.Sin(dlo / 2);
            return 2 * 6371 * Math.Asin(Math.Min(1, Math.Sqrt(h)));
        }
        return s.Map.CenterDistance(a, b) * s.Map.KmPerPixel;
    }

    static void Play(GameData data, Run r)
    {
        var s = Simulation.NewGame(data, (ulong)r.Seed);
        if (r.On) s.KnownRefusals = r.Refusals = new KnownRefusalLog();
        double ai = 0;
        s.Profiler = (k, ms) => { if (k == "ai") ai += ms; };
        var wars = new HashSet<int>();
        var alliances = new HashSet<(int, int)>();
        var foundings = new HashSet<int>();
        var married = new HashSet<(int, int)>();
        foreach (var w in s.State.Wars) wars.Add(w.Id);
        foreach (var a in s.State.Diplomacy.Alliances) alliances.Add((a.A, a.B));
        foreach (var ch in s.State.Characters) if (ch.Spouse >= 0) married.Add((Math.Min(ch.Id, ch.Spouse), Math.Max(ch.Id, ch.Spouse)));
        var sw = new Stopwatch();
        int Seat(int c) => c >= 0 && c < s.State.Countries.Count ? s.State.Countries[c].Capital : -1;
        void Add(string kind, int actor, int target, int province, KnownGrade g)
        {
            foreach (int c in new[] { actor, target })
                if (c >= 0 && !r.Names.ContainsKey(c)) { r.Names[c] = s.CountryName(c); r.Names[-1000 - c] = RegionAt(s, Seat(c)); }
            r.Acts.Add(new Act(kind, s.Date.Year, actor, target, province, g, Km(s, Seat(actor), target >= 0 ? Seat(target) : province),
                target >= 0 && s.AreNeighbours(actor, target)));
        }
        for (int d = 0; d < r.Years * 365; d++)
        {
            sw.Start();
            s.Tick();
            sw.Stop();
            foreach (var w in s.State.Wars)
            {
                if (!wars.Add(w.Id) || w.Attackers.Count == 0 || w.Defenders.Count == 0 || s.IsRising(w)) continue;
                Add("war", w.Attackers[0], w.Defenders[0], -1, s.KnowsRealm(w.Attackers[0], w.Defenders[0], ties: false));
            }
            foreach (var a in s.State.Diplomacy.Alliances)
                if (alliances.Add((a.A, a.B)))
                {
                    var g1 = s.KnowsRealm(a.A, a.B, ties: false); var g2 = s.KnowsRealm(a.B, a.A, ties: false);
                    Add("alliance", g1 >= g2 ? a.A : a.B, g1 >= g2 ? a.B : a.A, -1, g1 >= g2 ? g1 : g2);
                }
            if (s.State.Frontiers is { } fr)
                foreach (var f in fr.Foundings)
                    if (foundings.Add(f.Id)) Add("founding", f.Country, -1, f.Province, s.Knows(f.Country, f.Province));
            if (s.Date.Day != 1) continue;
            foreach (var ch in s.State.Characters)
            {
                if (ch.Spouse < ch.Id || !ch.Alive) continue;
                if (!married.Add((ch.Id, ch.Spouse))) continue;
                if (s.Ch(ch.Spouse) is not { } sp || sp.Country < 0 || ch.Country < 0 || sp.Country == ch.Country) continue;
                Add("marriage", ch.Country, sp.Country, -1, s.KnowsRealm(ch.Country, sp.Country, ties: false));
            }
            if (s.Date.Month == 1 && s.State.Markets is { } ms)
            {
                var pairs = new HashSet<(int, int)>();
                foreach (var f in ms.Flows)
                    if (f.Amount > 0 && f.FromCountry >= 0 && f.ToCountry >= 0 && f.FromCountry != f.ToCountry) pairs.Add((f.FromCountry, f.ToCountry));
                foreach (var (a, b) in pairs.OrderBy(x => x)) Add("trade", a, b, -1, s.KnowsRealm(a, b, ties: false));
            }
        }
        r.Seconds = sw.Elapsed.TotalSeconds;
        r.AiMs = ai;
        foreach (var c in s.State.Countries)
            if (!r.Names.ContainsKey(c.Id)) { r.Names[c.Id] = c.Name; r.Names[-1000 - c.Id] = RegionAt(s, c.Capital); }
    }
}
