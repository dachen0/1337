using Sim;
using Sim.State;

/// <summary>
/// The sea for the CLI (docs/design/sea.md): `run --sea` prints ports' shipping at the start, a line a decade
/// (fleets, arrests, crossings, naval battles, storms, raids, piracy), and a summary at the end with the measures
/// the plausibility harness checks.
/// </summary>
sealed class SeaReport
{
    readonly Simulation sim;
    int arrests, crossings, battles, storms, raids;

    public SeaReport(Simulation sim)
    {
        this.sim = sim;
        if (!sim.SeaOn) { Console.WriteLine("The sea is off (sea_enabled): nothing to report."); return; }
        var ports = sim.State.Sea!.Ports;
        double tons = ports.Sum(p => p.Shipping), pop = sim.State.Provinces.Sum(p => p.Pops.Sum(g => g.Size));
        var byCountry = sim.State.Countries.Where(c => c.Alive)
            .Select(c => (c, t: sim.RealmShipping(c.Id, false), pop: sim.ProvincesOf(c.Id).Sum(sim.TotalPop))).OrderByDescending(x => x.t).Take(5).ToList();
        Console.WriteLine($"Sea: {sim.SeaZoneCount} zones, {ports.Count} ports, {tons:N0} tons of shipping ({tons / Math.Max(1, pop):F1} tons per thousand people); " +
                          $"most: {string.Join(", ", byCountry.Select(x => $"{x.c.Name} {x.t:N0} t ({x.t / Math.Max(1, x.pop):F1}/k)"))}");
    }

    public void Decade()
    {
        if (!sim.SeaOn) return;
        var log = sim.SeaLog;
        var sea = sim.State.Sea!;
        double piracy = sea.Zones.Length > 0 ? sea.Zones.Average(z => z.Piracy) : 0;
        int fleets = sea.Fleets.Count, hulls = sea.Fleets.Sum(f => sim.FleetHulls(f, true));
        double held = sea.Ports.Sum(p => p.Held);
        Console.WriteLine($"    sea: fleets now {fleets} ({hulls} ships, {held:N0} tons held); this decade arrests {log.Arrests.Count - arrests}, " +
                          $"crossings {log.Crossings.Count - crossings} ({log.Crossings.Skip(crossings).Count(c => c.Hostile)} into enemy land), " +
                          $"naval battles {log.Battles.Count - battles}, storms {log.Storms - storms}, raids {log.Raids - raids}; mean piracy {piracy * 100:F1}%; " +
                          $"arsenals {sim.State.Provinces.Count(p => p.Buildings.Contains("arsenal"))}");
        arrests = log.Arrests.Count; crossings = log.Crossings.Count; battles = log.Battles.Count; storms = log.Storms; raids = log.Raids;
    }

    public void Summary()
    {
        if (!sim.SeaOn) return;
        var m = Sim.Stats.SeaCollector.Measure(sim);
        Console.WriteLine("Sea summary:");
        foreach (var (k, v) in m) Console.WriteLine($"  {k,-34} {v:G4}");
        foreach (var r in sim.SeaLog.Battles.Take(12))
            Console.WriteLine($"  battle {new Date(r.Day).ToShort(),-12} {sim.CountryName(r.Winner)} ({r.WinnerHulls:F0}, lost {r.WinnerLost:F0}) beat {sim.CountryName(r.Loser)} " +
                              $"({r.LoserHulls:F0}, lost {r.LoserLost:F0}, taken {r.Captured:F0}){(r.Draw ? " draw" : "")}");
        foreach (var c in sim.SeaLog.Crossings.Where(c => c.Hostile).Take(12))
            Console.WriteLine($"  landing {new Date(c.Landed).ToShort(),-12} {sim.CountryName(c.Country)}: {c.Men:N0} men in {sim.ProvinceName(c.Province)} " +
                              $"after {c.Landed - c.Departed} days ({c.Hulls:F0} ships, {c.StormHulls:F0} lost to storms){(c.AcrossWater ? " across water" : "")}");
    }
}
