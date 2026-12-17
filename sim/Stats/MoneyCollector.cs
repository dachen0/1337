using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Money and bullion (docs/design/money.md "Calibration targets"; rows in data/plausibility/10_money.json): coin per
/// head at the start (world and the western and eastern thirds of the map), the coin's change over the run scaled to a
/// century, the silver level's path (after the plague and over the run), mines and the drain against the coin at the
/// start, velocity, the spread of levels across markets, the crown's gain from debasement and the rise in its prices a
/// year after a step. Scenario rows (harness <c>--scenario</c>): a closed world's drift, and the rise in the western
/// and eastern thirds when the western source opens. Yearly on 1 January; debasements watched monthly. "Not measured"
/// with money off or outside the scenario a row needs.
/// </summary>
public sealed class MoneyCollector : StatsCollector
{
    bool started;
    int startYear, lastYear;
    double coin0, need0, westStart, eastStart, mined0Rate = double.NaN, drain0Rate = double.NaN;
    double perHead = double.NaN, perHeadWest = double.NaN, perHeadEast = double.NaN;
    double coinEnd, needEnd, levelEnd, westEnd, eastEnd;
    double velocitySum, cvSum;
    int years;
    readonly SortedDictionary<int, double> worldLevel = new();
    double prevMined, prevDrained;
    // Debasements: per country the count seen, and steps waiting a year to be judged.
    int[] seen = Array.Empty<int>();
    readonly List<(int Country, int Months, double Before)> pending = new();
    double riseSum, incomeSum, seigniorage0;
    int rises;

    static bool On(Simulation sim) => sim.MoneyOn && sim.State.Money!.Calibrated;

    public override void Month(Simulation sim)
    {
        if (!On(sim)) return;
        var mm = sim.State.Money!;
        if (!started)
        {
            started = true;
            startYear = sim.Date.Year;
            coin0 = Coin(sim);
            need0 = Need(sim);
            westStart = MoneyBand(sim, 0, 1 / 3.0);
            eastStart = MoneyBand(sim, 2 / 3.0, 1.01);
            (perHead, perHeadWest, perHeadEast) = (PerHead(sim, 0, 1.01), PerHead(sim, 0, 1 / 3.0), PerHead(sim, 2 / 3.0, 1.01));
            prevMined = mm.Mined;
            prevDrained = mm.Drained;
            seigniorage0 = sim.State.Finance.Seigniorage;
            seen = sim.State.Countries.Select(c => c.Finance.Debasements).ToArray();
        }
        foreach (var c in sim.State.Countries) if (c.Alive) incomeSum += Math.Max(0, c.LastIncome);
        // Debasements: the realm's prices over its silver level, a year after the step against the month before it.
        if (seen.Length < sim.State.Countries.Count) Array.Resize(ref seen, sim.State.Countries.Count);
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            var (c, months, before) = pending[i];
            if (++months < 12) { pending[i] = (c, months, before); continue; }
            pending.RemoveAt(i);
            var country = sim.State.Countries[c];
            if (!country.Alive || before <= 0) continue;
            riseSum += Own(sim, c) / before;
            rises++;
        }
        foreach (var c in sim.State.Countries)
        {
            if (c.Finance.Debasements > seen[c.Id] && c.Alive)
                pending.Add((c.Id, 0, lastOwn.TryGetValue(c.Id, out var b) ? b : Own(sim, c.Id))); // the month before the step
            seen[c.Id] = c.Finance.Debasements;
            if (c.Alive) lastOwn[c.Id] = Own(sim, c.Id);
        }
        if (sim.Date.Month != 1 || sim.Date.Year == startYear) return;
        // Yearly (1 January): the year just closed.
        years++;
        lastYear = sim.Date.Year;
        double coin = Coin(sim), y = 0, py = 0;
        foreach (var mk in mm.Markets) { y += mk.Output; py += mk.Output * mk.Level; }
        double mean = y > 0 ? py / y : 1, var = 0;
        foreach (var mk in mm.Markets) var += mk.Output * (mk.Level - mean) * (mk.Level - mean);
        cvSum += y > 0 ? Math.Sqrt(var / y) / mean : 0;
        velocitySum += coin > 0 ? 12 * py / coin : 0;
        worldLevel[sim.Date.Year - 1] = mean;
        if (double.IsNaN(mined0Rate))
        {
            mined0Rate = (mm.Mined - prevMined) / coin0;
            drain0Rate = (mm.Drained - prevDrained) / coin0;
        }
        coinEnd = coin;
        needEnd = Need(sim);
        levelEnd = mean;
        westEnd = MoneyBand(sim, 0, 1 / 3.0);
        eastEnd = MoneyBand(sim, 2 / 3.0, 1.01);
        Point("money.silver_level", sim.Date.Year - 1, mean);
        Point("money.coin_share_of_start", sim.Date.Year - 1, coin / coin0);
    }

    readonly Dictionary<int, double> lastOwn = new();

    /// <summary>A realm's prices over its silver level: its money's own fall (1/Coin once prices caught up).</summary>
    static double Own(Simulation sim, int c) => sim.MoneyAgainstSilver(c);

    static double Coin(Simulation sim) => sim.State.Money!.Markets.Sum(m => m.Coin);

    static double Need(Simulation sim) => sim.State.Money!.Markets.Sum(m => sim.D.MoneyMonths * m.Mu * m.Output);

    /// <summary>Output-weighted silver level of the markets whose towns lie in a band of the map's width.</summary>
    static double MoneyBand(Simulation sim, double from, double to)
    {
        double w = 0, l = 0, width = sim.Map.Width;
        foreach (var mk in sim.State.Money!.Markets)
        {
            double x = sim.Map.Provinces[mk.Town].CenterX / width;
            if (x < from || x >= to) continue;
            w += mk.Output;
            l += mk.Output * mk.Level;
        }
        return w > 0 ? l / w : double.NaN;
    }

    /// <summary>Grams of silver coin per head in the markets whose towns lie in a band of the map's width.</summary>
    static double PerHead(Simulation sim, double from, double to)
    {
        var mm = sim.State.Money!;
        double coin = 0, pop = 0, width = sim.Map.Width;
        for (int m = 0; m < mm.Markets.Count; m++)
        {
            double x = sim.Map.Provinces[mm.Markets[m].Town].CenterX / width;
            if (x < from || x >= to) continue;
            coin += mm.Markets[m].Coin;
            foreach (int p in sim.ProvincesOfMarket(m)) pop += sim.TotalPop(p);
        }
        return pop > 0 ? coin * sim.D.SilverKgPerGold / pop : double.NaN;
    }

    double? MeanOver(int from, int to)
    {
        var v = worldLevel.Where(kv => kv.Key >= from && kv.Key <= to).Select(kv => kv.Value).ToList();
        return v.Count > 0 ? v.Average() : null;
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        string[] all =
        {
            "money.coin_per_head", "money.coin_per_head_west_vs_east", "money.coin_change_century", "money.mines_share_start",
            "money.drain_share_start", "money.velocity", "money.level_cv", "money.level_after_plague", "money.level_fall_1370_1440",
            "money.silver_level_end", "money.seigniorage_share_revenue", "money.debasement_price_rise",
            "money.closed_drift", "money.west_rise_edge", "money.west_rise_east",
        };
        if (!On(sim) || years == 0)
        {
            foreach (var id in all) r.NotMeasured(id, "money is off (money_enabled, markets_enabled) or the run is under a year");
            return;
        }
        string scenario = sim.State.Money!.Scenario;
        r.Set("money.coin_per_head", perHead, $"at the start; west third {perHeadWest:F0} g, east third {perHeadEast:F0} g");
        r.Set("money.coin_per_head_west_vs_east", perHeadEast > 0 ? perHeadWest / perHeadEast : null);
        double change = Math.Pow(coinEnd / coin0, 100.0 / years) - 1;
        r.Set("money.coin_change_century", change, $"{years} years: coin ×{coinEnd / coin0:F2}, scaled to a century" + (scenario != "" ? $" (scenario {scenario})" : ""));
        r.Set("money.mines_share_start", mined0Rate, "silver mined in the first year against the coin at the start");
        r.Set("money.drain_share_start", drain0Rate, "silver paid out to the East in the first year against the coin at the start");
        r.Set("money.velocity", velocitySum / years, "12 × output at its price level ÷ coin, yearly mean");
        r.Set("money.level_cv", cvSum / years, "output-weighted CV of the markets' silver levels, yearly mean");
        double? before = MeanOver(startYear, startYear + 10);
        double? peak = worldLevel.Count > 0 ? worldLevel.Where(kv => kv.Key <= startYear + 50).Select(kv => kv.Value).DefaultIfEmpty(double.NaN).Max() : null;
        r.Set("money.level_after_plague", before is double b && b > 0 && peak is double pk ? pk / b : null, "highest world silver level in the first 50 years against the first ten");
        double? a = MeanOver(1366, 1370), z = MeanOver(1441, 1445);
        if (a is double a1 && z is double z1) r.Set("money.level_fall_1370_1440", z1 / a1, "world silver level, mean 1441-45 against 1366-70 (England: 93 against 146)");
        else r.NotMeasured("money.level_fall_1370_1440", "needs a run through 1445");
        r.Set("money.silver_level_end", levelEnd, $"world silver level at the end ({lastYear}); against what trade needs: coin ×{coinEnd / coin0:F2}, need ×{needEnd / need0:F2}");
        double seign = sim.State.Finance.Seigniorage - seigniorage0;
        r.Set("money.seigniorage_share_revenue", incomeSum > 0 ? seign / incomeSum : null, $"{sim.State.Finance.Debasements} debasements in the run");
        if (rises > 0) r.Set("money.debasement_price_rise", riseSum / rises, $"{rises} debasement steps judged a year later");
        else r.NotMeasured("money.debasement_price_rise", "no debasement in the run");
        if (scenario.Contains("closed")) r.Set("money.closed_drift", Math.Abs(levelEnd * needEnd / need0 - 1), $"closed world: level × need / need at the start after {years} years");
        else r.NotMeasured("money.closed_drift", "needs the harness scenario \"closed\" (plausibility --scenario closed)");
        if (scenario.Contains("west"))
        {
            r.Set("money.west_rise_edge", westEnd / westStart, $"western third's silver level after {years} years");
            r.Set("money.west_rise_east", eastEnd / eastStart, $"eastern third's silver level after {years} years");
        }
        else
        {
            r.NotMeasured("money.west_rise_edge", "needs the harness scenario \"west\" (plausibility --scenario west)");
            r.NotMeasured("money.west_rise_east", "needs the harness scenario \"west\" (plausibility --scenario west)");
        }
    }
}
