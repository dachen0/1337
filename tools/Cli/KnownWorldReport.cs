using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Sim;
using Sim.Data;
using Sim.Generation;
using Sim.State;

/// <summary>
/// <c>p1337 known-world build|check|stats</c> (docs/design/known_world.md §9–10, stage KW0):
/// <list type="bullet">
/// <item><c>build --world globe</c>: writes the world's history/known_world.json from the gazetteers, the built map and
/// worlds/earth/src/horizons_1337.json (sim/Generation/KnownWorldBuild.cs). Run after every rebuild of the map or the
/// history (earthgen deletes history/ on a rebuild).</item>
/// <item><c>check --world globe</c>: for each court the horizons file's checks name, what the derivation alone gives
/// against what the research says (K§a.10), and what the horizons add; and each court's itinerary and report radius.</item>
/// <item><c>stats [--world w] [--years n]</c>: units, holders, entries and the state's size, with the yearly pass's time.</item>
/// </list>
/// The known world is turned on for these commands whatever the data says.
/// </summary>
static class KnownWorldReport
{
    public static int Command(string[] args, Dictionary<string, string> opts, Func<GameData> load, string root)
    {
        string sub = args.Length > 1 && !args[1].StartsWith("--") ? args[1] : "stats";
        return sub switch
        {
            "build" => Build(opts, load, root),
            "check" => Check(opts, load),
            "stats" => Stats(opts, load),
            "orders" => KnownWorldOrdersReport.Main(opts, load),
            "why" => KnownWorldOrdersReport.Why(opts, load),
            _ => Usage(),
        };
    }

    static int Usage()
    {
        Console.WriteLine("known-world build --world <earth|globe> | check --world <w> [--years n] | stats [--world w] [--years n] [--seed s] | " +
                          "orders [--world w] [--years n] [--seeds 1,2]");
        return 1;
    }

    static int Build(Dictionary<string, string> opts, Func<GameData> load, string root)
    {
        if (!opts.TryGetValue("world", out var w)) { Console.Error.WriteLine("known-world build: --world earth or globe"); return 1; }
        var world = WorldInfo.Find(root, w);
        var data = load();
        var sw = Stopwatch.StartNew();
        var path = KnownWorldBuild.Write(data, world.Path, s => Console.WriteLine("  " + s));
        Console.WriteLine($"Wrote {path} ({new FileInfo(path).Length / 1024} KB) in {sw.Elapsed.TotalSeconds:F1} s");
        return 0;
    }

    static Simulation Start(GameData data, bool horizons, int seed)
    {
        data.Defines.KnownWorldEnabled = true;
        data.Defines.KnownWorldHorizons = horizons;
        return Simulation.NewGame(data, (ulong)seed);
    }

    static int Check(Dictionary<string, string> opts, Func<GameData> load)
    {
        int seed = opts.TryGetValue("seed", out var s) ? int.Parse(s) : 1;
        var sw = Stopwatch.StartNew();
        var bare = Start(load(), false, seed);
        var full = Start(load(), true, seed);
        Console.WriteLine($"Two new games ({sw.Elapsed.TotalSeconds:F0} s): the derivation alone, and with the horizons file.");
        foreach (var w in full.KnownWorldWarnings.Distinct().Take(20)) Console.WriteLine("  " + w);
        var file = full.KnownFile;
        if (file == null) { Console.WriteLine("This world has no known-world file built for its map (known-world build)."); return 1; }
        var units = full.KnownUnits;
        Console.WriteLine(units.Note);

        int Country(string tag)
        {
            foreach (var c in full.State.Countries) if (c.Tag == tag) return c.Id;
            return -1;
        }
        int agree = 0, total = 0, bareAgree = 0;
        foreach (var g in file.Checks.GroupBy(c => c.Label))
        {
            var first = g.First();
            int c = -1, culture = -1, centre = -1;
            KnownView vb, vf;
            string who;
            if (first.Holder.StartsWith("community:", StringComparison.Ordinal))
            {
                culture = full.Data.Cultures.IndexOf(first.Holder["community:".Length..]);
                if (culture < 0) { Console.WriteLine($"\n{g.Key}: {first.Holder} not in this world"); continue; }
                vb = bare.CommunityView(culture);
                vf = full.CommunityView(culture);
                var markets = full.KnownMarketsOf(culture);
                centre = markets.Count > 0 ? markets[0] : -1;
                who = $"{full.Data.Cultures[culture].Name} merchants (a community; present at {markets.Count} markets)";
            }
            else
            {
                c = Country(first.Holder);
                if (c < 0) { Console.WriteLine($"\n{g.Key}: {first.Holder} not in this world"); continue; }
                vb = bare.KnownViewOf(c);
                vf = full.KnownViewOf(c);
                centre = full.State.Countries[c].Capital;
                who = $"{full.CountryName(c)} [{first.Holder}]" + (first.For != null ? $" standing in for {first.For}" : "");
            }
            Console.WriteLine();
            Console.WriteLine(g.Key + ": " + who);
            Console.WriteLine($"    radius (km from the seat): itinerary {Radius(bare, vb, centre, KnownGrade.Itinerary)} alone, {Radius(full, vf, centre, KnownGrade.Itinerary)} with horizons");
            Console.WriteLine($"                               report {Radius(bare, vb, centre, KnownGrade.Report)} alone, {Radius(full, vf, centre, KnownGrade.Report)} with horizons");
            foreach (var x in g)
            {
                if (x.Province < 0) { Console.WriteLine($"    {x.Unit,-34} research {x.Grade,-9} (place not on this map)"); continue; }
                var want = KnownWorldFile.ParseGrade(x.Grade) ?? KnownGrade.Report;
                var gb = bare.GradeAt(vb, x.Province);
                var gf = full.GradeAt(vf, x.Province);
                total++;
                if (gf >= want) agree++;
                if (gb >= want) bareAgree++;
                string verdict = gb >= want ? "derived" : gf >= want ? "horizons supply it" : "short";
                Console.WriteLine($"    {x.Unit,-34} research {x.Grade,-9} alone {Simulation.GradeName(gb),-9} with horizons {Simulation.GradeName(gf),-9} {verdict}" +
                                  (gf >= want ? "" : $"  [{x.Source}]"));
                if (opts.ContainsKey("why") && c >= 0) foreach (var line in full.KnownReason(c, x.Province)) Console.WriteLine("        " + line);
            }
        }
        Console.WriteLine();
        Console.WriteLine($"Checks met: {bareAgree} of {total} by the derivation alone, {agree} of {total} with the horizons file.");
        return 0;
    }

    /// <summary>The farthest unit (from the seat) a holder knows at the grade or better, with how it knows it.</summary>
    static string Radius(Simulation sim, KnownView v, int centre, KnownGrade g)
    {
        if (centre < 0 || !sim.Map.HasCoordinates) return "-";
        var units = sim.KnownUnits;
        double best = 0;
        int far = -1;
        for (int u = 0; u < units.Count; u++)
            if (v.Grade[u] >= g && sim.Map.GreatCircleKm(centre, units.Seat[u]) is double d && d > best) { best = d; far = u; }
        if (far < 0) return "0";
        string via = v.Via[far] is KnownVia.Community or KnownVia.Foreign && v.ViaId[far] >= 0 ? $"{v.Via[far]} {sim.Data.Cultures[v.ViaId[far]].Id}" : v.Via[far].ToString();
        return $"{best:F0} ({units.Name[far]}, {via})";
    }

    static int Stats(Dictionary<string, string> opts, Func<GameData> load)
    {
        int seed = opts.TryGetValue("seed", out var s) ? int.Parse(s) : 1;
        int years = opts.TryGetValue("years", out var y) ? int.Parse(y) : 0;
        var data = load();
        var sw = Stopwatch.StartNew();
        var sim = Start(data, data.Defines.KnownWorldHorizons, seed);
        double startS = sw.Elapsed.TotalSeconds;
        // The known world's own share of the start: its derivation again on the same day (the units, built once, kept).
        var kept = sim.State.KnownWorld;
        sw.Restart();
        sim.InitKnownWorld();
        double initS = sw.Elapsed.TotalSeconds;
        sim.State.KnownWorld = kept;
        Console.WriteLine($"The start's derivation (ties, the world's file, talk at rest): {initS:F2} s of the new game's {startS:F0} s");
        double kwMs = 0;
        int passes = 0;
        sim.Profiler = (k, ms) => { if (k == "known_world") { kwMs += ms; passes++; } };
        Print(sim, $"start ({startS:F0} s to a new game)");
        for (int i = 0; i < years * 365; i++) sim.Tick();
        if (years > 0) Print(sim, $"after {years} years; the yearly pass {(passes > 0 ? kwMs / passes : 0):F1} ms on average ({passes} passes)");
        return 0;
    }

    static void Print(Simulation sim, string when)
    {
        var kw = sim.State.KnownWorld!;
        var units = sim.KnownUnits;
        int courts = kw.Holders.Count(h => h.Kind == KnownHolderKind.Court), comms = kw.Holders.Count - courts;
        long entries = kw.Holders.Sum(h => (long)h.Entries.Count);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(kw, Json.Save).Length;
        var all = JsonSerializer.SerializeToUtf8Bytes(sim.State, Json.Save).Length;
        Console.WriteLine($"{sim.Date} ({when}): {units.Note}");
        Console.WriteLine($"  holders: {courts} courts ({kw.Holders.Count(h => h.Archive)} with archives), {comms} communities; entries {entries} " +
                          $"(courts {kw.Holders.Where(h => h.Kind == KnownHolderKind.Court).Sum(h => h.Entries.Count)}, " +
                          $"largest community {kw.Holders.Where(h => h.Kind == KnownHolderKind.Community).Select(h => h.Entries.Count).DefaultIfEmpty(0).Max()}); " +
                          $"routes {kw.Routes.Count}; lineages {kw.Lineages.Count}; quarters {kw.Quarters.Count}");
        Console.WriteLine($"  saved: the known world {bytes / 1024.0:F0} KB of a state of {all / 1024.0 / 1024:F1} MB");
        foreach (var w in sim.KnownWorldWarnings.Distinct().Take(10)) Console.WriteLine("  " + w);
    }
}
