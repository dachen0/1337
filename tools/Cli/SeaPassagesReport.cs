using System.Diagnostics;
using System.Globalization;
using Sim;
using Sim.Data;

/// <summary>
/// <c>p1337 sea-passages stats|check|trade|port</c> (docs/design/sea_passages.md):
/// <list type="bullet">
/// <item><c>stats --world globe</c>: the markets' sea links with passages against the zone count (sea_link_zones): how
/// many, how long, the ports that hold each tradition, the markets left without a sea link, and the time to build them.</item>
/// <item><c>check --world globe</c>: the passages the research says must be open and must not
/// (worlds/earth/src/sea_passages_1337.json), each with the tradition, days out and home and the month to leave.</item>
/// <item><c>trade --world globe [--months 24] [--seed 1]</c>: the sea trade, by value and loads, month by month, with
/// passages and with the zone count.</item>
/// <item><c>port --world globe --name Calicut</c>: one port's peoples, traditions and sea links.</item>
/// </list>
/// </summary>
static class SeaPassagesReport
{
    public static int Command(string[] args, Dictionary<string, string> opts, Func<GameData> load, string root)
    {
        string sub = args.Length > 1 && !args[1].StartsWith("--") ? args[1] : "stats";
        return sub switch
        {
            "stats" => Stats(opts, load),
            "check" => Check(opts, load, root),
            "trade" => Trade(opts, load),
            "port" => Port(opts, load),
            "reach" => Reach(opts, load),
            "steps" => Steps(opts, load),
            _ => Usage(),
        };
    }

    static int Usage()
    {
        Console.WriteLine("sea-passages stats --world <w> [--lost] | check --world <w> | trade --world <w> [--months 24] [--seed 1] | port --world <w> --name <province> [--to <province>]");
        return 1;
    }

    static GameData Load(Func<GameData> load, bool on)
    {
        var data = load();
        data.Defines.SeaPassagesEnabled = on;
        return data;
    }

    static string Q(IEnumerable<double> xs)
    {
        var v = xs.OrderBy(x => x).ToList();
        if (v.Count == 0) return "none";
        double At(double q) => v[(int)Math.Min(v.Count - 1, Math.Floor(q * v.Count))];
        return $"median {At(0.5):F0}, 90% {At(0.9):F0}, 99% {At(0.99):F0}, max {v[^1]:F0}";
    }

    static int Stats(Dictionary<string, string> opts, Func<GameData> load)
    {
        var runs = new List<(string Name, Simulation Sim, double Seconds)>();
        foreach (bool on in new[] { false, true })
        {
            var data = Load(load, on);
            var sw = Stopwatch.StartNew();
            var cpu0 = Process.GetCurrentProcess().TotalProcessorTime;
            var sim = Simulation.NewGame(data, 1);
            _ = sim.MarketLinks.Count;
            double cpu = (Process.GetCurrentProcess().TotalProcessorTime - cpu0).TotalSeconds;
            runs.Add((on ? "passages" : "zone count", sim, sw.Elapsed.TotalSeconds));
            Console.WriteLine($"{(on ? "passages" : "zone count")}: new game {sw.Elapsed.TotalSeconds:F1} s wall, {cpu:F1} s CPU" +
                              (on && sim.SeaPassagesOn ? $"; the passage world {sim.PassageWorldMs:F0} ms, the links {sim.PassageLinksFirstMs:F0} ms ({sim.PassageLinksCalls} times, {sim.PassageLinksMs:F0} ms in all)" : ""));
        }
        var off = runs[0].Sim;
        Console.WriteLine($"Sea passages {(runs[1].Sim.SeaPassagesOn ? "on" : "OFF (no sea data on this world)")}; {off.State.Markets!.List.Count} markets.");
        foreach (var (name, sim, secs) in runs)
        {
            var sea = sim.MarketLinks.Where(l => l.Mode == LinkMode.Sea).ToList();
            int nm = sim.State.Markets!.List.Count;
            int ports = Enumerable.Range(0, nm).Count(m => sim.PortOf(m) >= 0);
            int linked = Enumerable.Range(0, nm).Count(m => sim.LinksOfMarket(m).Any(li => sim.MarketLinks[li].Mode == LinkMode.Sea));
            Console.WriteLine($"\n{name}: {sea.Count} sea links (new game {secs:F1} s); {ports} markets with a port, {linked} with a sea link");
            Console.WriteLine($"  km: {Q(sea.Select(l => l.Km))}; over 1000 km {sea.Count(l => l.Km > 1000)}, over 2000 {sea.Count(l => l.Km > 2000)}, over 3000 {sea.Count(l => l.Km > 3000)}");
            Console.WriteLine($"  days: {Q(sea.Select(l => l.Days))}");
            Console.WriteLine("  longest:");
            foreach (var l in sea.OrderByDescending(l => l.Km).Take(15))
                Console.WriteLine($"    {l.Km,6:F0} km {l.Days,5:F1} d  {sim.ProvinceName(l.PortA)} -- {sim.ProvinceName(l.PortB)}");
        }
        var on1 = runs[1].Sim;
        if (!on1.SeaPassagesOn) return 0;
        int nm2 = off.State.Markets!.List.Count;
        bool Linked(Simulation s, int m) => s.LinksOfMarket(m).Any(li => s.MarketLinks[li].Mode == LinkMode.Sea);
        var lost = Enumerable.Range(0, nm2).Where(m => Linked(off, m) && !Linked(on1, m)).ToList();
        var lostPeopled = lost.Where(m => off.PortOf(m) >= 0 && on1.PassagePeopled(off.PortOf(m))).ToList();
        Console.WriteLine($"\nMarkets with a sea link under the zone count and none with passages: {lost.Count} " +
                          $"({lost.Count - lostPeopled.Count} because their port had nobody at the start, {lostPeopled.Count} with people)");
        var byTradition = new Dictionary<string, int>();
        foreach (var lm in lostPeopled)
        {
            ulong h = on1.SeaTraditionsAt(off.PortOf(lm));
            string k = h == 0 ? "(no boats)" : string.Join("+", Enumerable.Range(0, on1.Data.SeaTraditions.Count).Where(i => (h & (1UL << i)) != 0).Select(i => on1.Data.SeaTraditions[i].Id));
            byTradition[k] = byTradition.GetValueOrDefault(k) + 1;
        }
        foreach (var (k, c) in byTradition.OrderByDescending(kv => kv.Value).Take(12)) Console.WriteLine($"  {c,5}  {k}");
        Console.WriteLine("  for example: " + string.Join("; ", lostPeopled.Take(12).Select(m => on1.ProvinceName(off.PortOf(m)))));
        if (opts.ContainsKey("lost"))
        {
            // Each market that lost its sea links: the passage to its nearest partner under the zone count, and why closed.
            var why = new Dictionary<string, int>();
            foreach (var lm in lostPeopled)
            {
                int pa = off.PortOf(lm);
                var near = off.LinksOfMarket(lm).Select(li => off.MarketLinks[li]).Where(l => l.Mode == LinkMode.Sea).OrderBy(l => l.Km).First();
                int pb = near.PortA == pa ? near.PortB : near.PortA;
                var r = on1.SeaPassage(pa, pb);
                string reason = r.Open ? $"open by {r.Tradition} (a port on the way, or not in one run)" : r.Why;
                Console.WriteLine($"    {on1.ProvinceName(pa)} -- {on1.ProvinceName(pb)} ({near.Km:F0} km): {reason}");
                foreach (var part in reason.Split("; "))
                {
                    string k = part.Contains(": ") ? part[(part.IndexOf(": ") + 2)..] : part;
                    if (k.StartsWith("no people at")) k = "no people at the far end";
                    why[k] = why.GetValueOrDefault(k) + 1;
                }
            }
            foreach (var (k, c) in why.OrderByDescending(kv => kv.Value)) Console.WriteLine($"  {c,5}  {k}");
        }
        Console.WriteLine("\nPorts (markets' ports with people) holding each tradition:");
        for (int i = 0; i < on1.Data.SeaTraditions.Count; i++)
        {
            int c = Enumerable.Range(0, nm2).Count(m => on1.PortOf(m) >= 0 && (on1.SeaTraditionsAt(on1.PortOf(m)) & (1UL << i)) != 0);
            Console.WriteLine($"  {on1.Data.SeaTraditions[i].Id,-22} {c,5}");
        }
        return 0;
    }

    static int Check(Dictionary<string, string> opts, Func<GameData> load, string root)
    {
        var data = load();
        var world = WorldInfo.Find(root, opts.GetValueOrDefault("world", "globe"));
        var checks = SeaPassageChecks.Load(SeaPassageChecks.PathFor(world.Path));
        var sim = Simulation.NewGame(data, 1);
        var sw = Stopwatch.StartNew();
        var res = SeaPassageChecks.Run(sim, checks);
        int off = res.Count(r => !r.OnMap);
        res = res.Where(r => r.OnMap).ToList();
        int met = res.Count(r => r.Met && r.Check.Expect != "edge"), firm = res.Count(r => r.Check.Expect != "edge");
        Console.WriteLine($"{met} of {firm} met ({res.Count - firm} at the edge{(off > 0 ? $"; {off} not on this map" : "")}), in {sw.Elapsed.TotalSeconds:F1} s");
        foreach (var r in res)
        {
            string mark = r.Check.Expect == "edge" ? "edge" : r.Met ? "met " : "NOT ";
            string what = r.Result.Open
                ? $"open by {r.Result.Tradition}: {r.Result.OutDays:F0} days out (leaving in month {r.Result.DepartMonth}), {r.Result.HomeDays:F0} home"
                : $"closed: {r.Result.Why}";
            Console.WriteLine($"  {mark} {r.Check.Expect,-6} {r.Check.From} ({Name(sim, r.FromProvince)}) -- {r.Check.To} ({Name(sim, r.ToProvince)}): {what}" +
                              (r.SeaLinked ? "; the markets trade by sea" : ""));
            if (r.SeaLinked && (r.Check.Expect != "open" || opts.ContainsKey("why"))
                && SeaPassageChecks.SeaChain(sim, sim.MarketOf(r.FromProvince), sim.MarketOf(r.ToProvince)) is { } chain)
                Console.WriteLine($"         by {chain.Count - 1} sea links: " + string.Join(" -- ", chain.Select(p => $"{sim.ProvinceName(p)} [{Traditions(sim, p)}]")));
            if (!r.Met || opts.ContainsKey("why"))
                foreach (int p in new[] { r.FromProvince, r.ToProvince })
                {
                    if (p < 0) continue;
                    int m = sim.MarketOf(p), town = m >= 0 ? sim.State.Markets!.List[m].Town : -1;
                    Console.WriteLine($"         {sim.SeaPassageFacts(p)}; market town {(town >= 0 ? sim.ProvinceName(town) + (sim.PassageTown(town) ? " (a town)" : " (no town)") : "none")}");
                    if (m >= 0)
                        Console.WriteLine("           next by land: " + string.Join(", ", sim.LinksOfMarket(m).Select(li => sim.MarketLinks[li]).Where(l => l.Mode != LinkMode.Sea)
                            .Select(l => { int o = l.Other(m), ot = sim.State.Markets!.List[o].Town; return $"{sim.ProvinceName(ot)}{(sim.PassageTown(ot) ? "*" : "")} {l.CostDays:F1}d"; })));
                }
        }
        return 0;
    }

    static string Name(Simulation sim, int p) => p >= 0 ? sim.ProvinceName(p) : "?";

    static string Traditions(Simulation sim, int p)
    {
        ulong h = sim.SeaTraditionsAt(p);
        return string.Join("+", Enumerable.Range(0, sim.Data.SeaTraditions.Count).Where(i => (h & (1UL << i)) != 0).Select(i => sim.Data.SeaTraditions[i].Id));
    }

    static int Trade(Dictionary<string, string> opts, Func<GameData> load)
    {
        int months = opts.TryGetValue("months", out var ms) ? int.Parse(ms, CultureInfo.InvariantCulture) : 24;
        ulong seed = opts.TryGetValue("seed", out var s) ? ulong.Parse(s, CultureInfo.InvariantCulture) : 1;
        foreach (bool on in new[] { false, true })
        {
            var sim = Simulation.NewGame(Load(load, on), seed);
            var sw = Stopwatch.StartNew();
            double value = 0, loads = 0, allValue = 0;
            int seen = 0, lastMonth = sim.Date.Month;
            while (seen < months)
            {
                sim.Tick();
                if (sim.Date.Month == lastMonth) continue;
                lastMonth = sim.Date.Month;
                seen++;
                var links = sim.MarketLinks;
                foreach (var f in sim.State.Markets!.Flows)
                {
                    allValue += f.Value;
                    if (f.Link < 0 || f.Link >= links.Count || links[f.Link].Mode != LinkMode.Sea) continue;
                    value += f.Value;
                    loads += f.Amount;
                }
            }
            Console.WriteLine($"{(on ? "passages " : "zone count")}: sea trade {value / months:F0} gold a month ({100 * value / Math.Max(1e-9, allValue):F1}% of all trade between markets), " +
                              $"{loads / months:F0} units a month, over {months} months ({sw.Elapsed.TotalSeconds:F0} s); {sim.MarketLinks.Count(l => l.Mode == LinkMode.Sea)} sea links at the end");
        }
        return 0;
    }

    /// <summary>Sea zones' ways out for a tradition in a month (--zones a,b --tradition t --month m).</summary>
    static int Steps(Dictionary<string, string> opts, Func<GameData> load)
    {
        var sim = Simulation.NewGame(load(), 1);
        int month = int.Parse(opts.GetValueOrDefault("month", "7"), CultureInfo.InvariantCulture);
        foreach (var name in opts.GetValueOrDefault("zones", "").Split(','))
        {
            int z = Enumerable.Range(0, sim.Map.Count).FirstOrDefault(q => sim.Map.Provinces[q].Sea && string.Equals(sim.ProvinceName(q), name, StringComparison.OrdinalIgnoreCase), -1);
            if (z < 0) { Console.WriteLine($"no sea zone named {name}"); continue; }
            foreach (var line in sim.SeaPassageSteps(z, opts.GetValueOrDefault("tradition", "coast_craft"), month)) Console.WriteLine(line);
        }
        return 0;
    }

    /// <summary>The zones one run of a tradition reaches from named ports (--names a,b,c --tradition t).</summary>
    static int Reach(Dictionary<string, string> opts, Func<GameData> load)
    {
        var sim = Simulation.NewGame(load(), 1);
        foreach (var name in opts.GetValueOrDefault("names", "").Split(','))
        {
            var parts = name.Split(':');
            int p = Enumerable.Range(0, sim.Map.Count).FirstOrDefault(q => !sim.Map.Provinces[q].Sea && string.Equals(sim.ProvinceName(q), parts[0], StringComparison.OrdinalIgnoreCase), -1);
            if (p < 0) { Console.WriteLine($"no province named {parts[0]}"); continue; }
            string t = parts.Length > 1 ? parts[1] : opts.GetValueOrDefault("tradition", "coast_craft");
            Console.WriteLine($"{sim.SeaPassageFacts(p)}\n  one run of {t}:");
            foreach (var (z, side, o, h) in sim.SeaPassageReach(p, t))
                Console.WriteLine($"    {sim.ProvinceName(z),-40} side {side,2}  out {o,6:F1}  home {h,6:F1}");
        }
        return 0;
    }

    static int Port(Dictionary<string, string> opts, Func<GameData> load)
    {
        var sim = Simulation.NewGame(load(), 1);
        string name = opts.GetValueOrDefault("name", "");
        int p = Enumerable.Range(0, sim.Map.Count).FirstOrDefault(q => !sim.Map.Provinces[q].Sea && string.Equals(sim.ProvinceName(q), name, StringComparison.OrdinalIgnoreCase), -1);
        if (p < 0) { Console.WriteLine($"no province named {name}"); return 1; }
        int m = sim.MarketOf(p), port = m >= 0 ? sim.PortOf(m) : -1;
        Console.WriteLine($"{sim.ProvinceName(p)}: market of {(m >= 0 ? sim.ProvinceName(sim.State.Markets!.List[m].Town) : "none")}, port {(port >= 0 ? sim.ProvinceName(port) : "none")}");
        if (port < 0) return 0;
        Console.WriteLine("  " + sim.SeaPassageFacts(port));
        if (m >= 0) Console.WriteLine($"  the town: {sim.ProvinceName(sim.State.Markets!.List[m].Town)}{(sim.PassageTown(sim.State.Markets!.List[m].Town) ? ", a town" : ", no town")}");
        if (opts.TryGetValue("to", out var toName))
        {
            int q = Enumerable.Range(0, sim.Map.Count).FirstOrDefault(x => !sim.Map.Provinces[x].Sea && string.Equals(sim.ProvinceName(x), toName, StringComparison.OrdinalIgnoreCase), -1);
            if (q >= 0)
            {
                Console.WriteLine("  " + sim.SeaPassageFacts(q));
                var r = sim.SeaPassage(port, q);
                Console.WriteLine(r.Open ? $"  to {sim.ProvinceName(q)}: open by {r.Tradition}, {r.OutDays:F0} days out (month {r.DepartMonth}), {r.HomeDays:F0} home" : $"  to {sim.ProvinceName(q)}: closed: {r.Why}");
            }
        }
        foreach (int li in sim.LinksOfMarket(m))
        {
            var l = sim.MarketLinks[li];
            if (l.Mode != LinkMode.Sea) continue;
            Console.WriteLine($"  {l.Km,6:F0} km {l.Days,5:F1} d  to {sim.ProvinceName(l.PortA == port ? l.PortB : l.PortA)}");
        }
        return 0;
    }
}
