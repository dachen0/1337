using Sim.State;

namespace Sim.Stats;

/// <summary>
/// The sea (docs/design/sea.md, targets in data/plausibility/50_sea.json): what fleets cost and carry, how long they
/// take to gather, storms by season, naval battles, and how often wars across water see an army cross. Reads the
/// session's <see cref="SeaLog"/> (never the rules' state) and samples wars monthly. Wars across water and overseas
/// land changing hands are measured with the sea on or off, so a run with sea_enabled false is the baseline.
/// </summary>
public sealed class SeaCollector : StatsCollector
{
    // Wars by id: across water (the leaders share no land border and both have a coast). Naval war: months of a war in
    // which both sides had a fleet in being.
    readonly Dictionary<int, (bool Across, int Attacker, int Defender, int Start)> wars = new();
    double coastalWarYears;
    int[] owners = Array.Empty<int>();
    int overseasChanged, landChanged;
    int startDay;

    public override void Start(Simulation sim)
    {
        owners = sim.State.Provinces.Select(p => p.Owner).ToArray();
        startDay = sim.State.Day;
    }

    public override void Month(Simulation sim)
    {
        foreach (var w in sim.State.Wars)
        {
            if (!wars.ContainsKey(w.Id))
            {
                bool across = !sim.AreNeighbours(w.Attacker, w.Defender) && HasCoast(sim, w.Attacker) && HasCoast(sim, w.Defender);
                wars[w.Id] = (across, w.Attacker, w.Defender, sim.State.Day);
            }
            if (sim.SeaOn && SideHasFleet(sim, w.Attackers) && SideHasFleet(sim, w.Defenders)) coastalWarYears += 1 / 12.0;
        }
        // Land changing hands: overseas when the new owner's capital is on another landmass.
        for (int p = 0; p < owners.Length; p++)
        {
            int o = sim.State.Provinces[p].Owner;
            if (o == owners[p]) continue;
            owners[p] = o;
            if (o < 0 || sim.Map.Provinces[p].Sea) continue;
            landChanged++;
            int cap = sim.State.Countries[o].Capital;
            if (cap >= 0 && !sim.SameLandmass(cap, p)) overseasChanged++;
        }
    }

    static bool SideHasFleet(Simulation sim, List<int> side)
    {
        foreach (var f in sim.State.Sea!.Fleets) if (side.Contains(f.Owner) && f.Stance != FleetStance.LaidUp) return true;
        return false;
    }

    static bool HasCoast(Simulation sim, int c)
    {
        if (c < 0) return false;
        foreach (int p in sim.ProvincesOf(c)) if (sim.Map.Provinces[p].Coastal) return true;
        return false;
    }

    /// <summary>The measures from the session's record (also printed by the CLI's `run --sea`).</summary>
    public static List<(string Id, double Value)> Measure(Simulation sim)
    {
        var log = sim.SeaLog;
        var d = sim.D;
        var l = new List<(string, double)>();
        var hostile = log.Crossings.Where(c => c.Hostile && c.Men > 0).ToList();
        double men = hostile.Sum(c => c.Men);
        l.Add(("sea.tons_per_man", men > 0 ? hostile.Sum(c => c.Tons) / men : double.NaN));
        l.Add(("sea.ships_per_1000_men", men > 0 ? hostile.Sum(c => c.Hulls) / men * 1000 : double.NaN));
        var sailed = log.Arrests.Where(a => a.Sailed >= 0).ToList();
        l.Add(("sea.months_to_gather", sailed.Count > 0 ? sailed.Average(a => (a.Sailed - a.Day) / 30.0) : double.NaN));
        var great = log.Arrests.Where(a => a.Tons >= 2000 && a.Revenue > 0).ToList();
        l.Add(("sea.fleet_cost_revenue", great.Count > 0 ? great.Average(a => a.Monthly / a.Revenue) : double.NaN));
        l.Add(("sea.great_arrest_share", great.Count > 0 ? great.Where(a => a.RealmTons > 0).Select(a => a.Tons / a.RealmTons).DefaultIfEmpty(double.NaN).Average() : double.NaN));
        var decisive = log.Battles.Where(b => !b.Draw && b.LoserHulls > 0).ToList();
        l.Add(("sea.loser_ship_loss", decisive.Count > 0 ? decisive.Average(b => b.LoserLost / b.LoserHulls) : double.NaN));
        double lost = decisive.Sum(b => b.LoserLost);
        l.Add(("sea.captured_share", lost > 0 ? decisive.Sum(b => b.Captured) / lost : double.NaN));
        l.Add(("sea.winner_ship_loss", decisive.Count > 0 ? decisive.Average(b => b.WinnerHulls > 0 ? b.WinnerLost / b.WinnerHulls : 0) : double.NaN));
        // Storm losses per crossing of a week, by season (northern: summer April-September).
        double sLost = 0, sDays = 0, wLost = 0, wDays = 0;
        for (int m = 0; m < 12; m++)
        {
            bool summer = m >= 3 && m <= 8;
            if (summer) { sLost += log.StormLostByMonth[m]; sDays += log.HullDaysByMonth[m]; }
            else { wLost += log.StormLostByMonth[m]; wDays += log.HullDaysByMonth[m]; }
        }
        double sRate = sDays > 0 ? sLost / sDays : double.NaN, wRate = wDays > 0 ? wLost / wDays : double.NaN;
        // Expected rates from the defines too (the run's own sample is small when few fleets sail in winter).
        double meanLoss = 0.5 * (d.StormLossMin + d.StormLossMax);
        double eS = 0, eW = 0;
        for (int m = 0; m < 12; m++) { if (m >= 3 && m <= 8) eS += d.StormChanceByMonth[m] / 6; else eW += d.StormChanceByMonth[m] / 6; }
        // Measured when fleets spent enough ship-days at sea in the season, else expected from the defines.
        l.Add(("sea.storm_loss_week_summer", sDays < 20000 ? 7 * eS * meanLoss : 7 * sRate));
        l.Add(("sea.storm_loss_week_winter", wDays < 20000 ? 7 * eW * meanLoss : 7 * wRate));
        l.Add(("sea.storm_winter_summer_ratio", eS > 0 ? eW / eS : double.NaN));
        l.Add(("sea.unopposed_crossings", hostile.Count > 0
            ? hostile.Count(c => !log.Battles.Any(b => b.Day >= c.Departed && b.Day <= c.Landed && (b.Winner == c.Country || b.Loser == c.Country))) / (double)hostile.Count
            : double.NaN));
        l.Add(("sea.crossings", hostile.Count));
        l.Add(("sea.naval_battles", log.Battles.Count));
        l.Add(("sea.raids", log.Raids));
        l.Add(("sea.arrests", log.Arrests.Count));
        l.Add(("sea.storms", log.Storms));
        return l;
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        double years = Math.Max(1, (sim.State.Day - startDay) / 365.0);
        var across = wars.Where(kv => kv.Value.Across).ToList();
        r.Set("sea.wars_across_water_per_decade", across.Count / years * 10,
              $"{across.Count} wars whose leaders shared no land border and both had a coast, of {wars.Count}");
        var history = sim.State.Diplomacy.History;
        int won = 0, ended = 0;
        foreach (var (id, w) in across)
        {
            var rec = history.FirstOrDefault(h => h.Id == id);
            if (rec == null) continue;
            ended++;
            if (rec.ProvincesCeded > 0) won++;
        }
        r.Set("sea.wars_across_water_land_ceded", ended > 0 ? won / (double)ended : null, $"{won} of {ended} ended wars across water ceded land");
        r.Set("sea.overseas_changes_per_decade", overseasChanged / years * 10,
              $"{overseasChanged} of {landChanged} changes of owner went to a realm whose capital is on another landmass");
        if (!sim.SeaOn)
        {
            foreach (var (id, _) in Measure(sim)) r.NotMeasured(id, "the sea is off (sea_enabled)");
            r.NotMeasured("sea.crossing_share", "the sea is off (sea_enabled)");
            r.NotMeasured("sea.fleet_actions_per_decade", "the sea is off (sea_enabled)");
            return;
        }
        var log = sim.SeaLog;
        foreach (var (id, v) in Measure(sim)) r.Set(id, v);
        // Share of wars across water in which an army crossed into the other side's land.
        int crossed = 0;
        foreach (var (id, w) in across)
            if (log.Crossings.Any(c => c.Hostile && c.War == id)) crossed++;
        r.Set("sea.crossing_share", across.Count > 0 ? crossed / (double)across.Count : null, $"{crossed} of {across.Count} wars across water saw a landing");
        r.Set("sea.fleet_actions_per_decade", coastalWarYears > 0 ? log.Battles.Count / coastalWarYears * 10 : null,
              $"{log.Battles.Count} naval battles in {coastalWarYears:F1} war-years in which both sides had ships at sea or in port");
        var hostile = log.Crossings.Where(c => c.Hostile).ToList();
        r.Set("sea.crossings", hostile.Count, $"{hostile.Count} landings in enemy land; {log.Crossings.Count} landings in all");
    }
}
