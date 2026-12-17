namespace Sim.Stats;

/// <summary>
/// Land and settlement (docs/design/settlement.md, calibration targets; data/plausibility/55_settlement.json): the
/// world's arable, wood and deserted village sites once a year, and food eaten a head once a month, each set against
/// its level before the great pandemic, as <see cref="WagesCollector"/> does for wages.
/// </summary>
public sealed class SettlementCollector : StatsCollector
{
    static readonly string[] Ids = { "settle.arable_10y", "settle.arable_60y", "settle.deserted_end", "settle.wood_points", "settle.food_head_50y" };

    readonly PandemicClock clock = new();
    readonly SortedDictionary<int, double> arable = new(), wood = new(), ration = new();
    double area, rationSum, peopleSum, deserted = double.NaN;

    public override void Start(Simulation sim)
    {
        clock.Start(sim);
        if (!sim.SettlementOn) return;
        for (int p = 0; p < sim.Map.Count; p++) area += sim.LandKha(p);
        Sample(sim);
    }

    public override void Month(Simulation sim)
    {
        clock.Check(sim);
        if (!sim.SettlementOn) return;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            double pop = sim.TotalPop(p);
            rationSum += pop * sim.State.Provinces[p].Ration;
            peopleSum += pop;
        }
    }

    public override void Year(Simulation sim)
    {
        if (!sim.SettlementOn) return;
        Sample(sim);
        // Food eaten a head over the year just ended (labelled with that year).
        if (peopleSum > 0) { ration[sim.Date.Year - 1] = rationSum / peopleSum; Point("settle.ration", sim.Date.Year - 1, rationSum / peopleSum); }
        rationSum = peopleSum = 0;
    }

    void Sample(Simulation sim)
    {
        var s = sim.State.Settlement!;
        double a = 0, wd = 0, v = 0, d = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            a += s.Arable[p]; wd += s.Wood[p]; v += s.Villages[p]; d += s.Deserted[p];
        }
        int year = sim.Date.Year;
        arable[year] = a;
        wood[year] = area > 0 ? wd / area : 0;
        deserted = v + d > 0 ? d / (v + d) : 0;
        Point("settle.arable", year, a);
        Point("settle.wood_share", year, wood[year]);
        Point("settle.deserted_share", year, deserted);
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        if (!sim.SettlementOn)
        {
            foreach (var id in Ids) r.NotMeasured(id, "settlement is off (settlement_enabled, or wages off)");
            return;
        }
        if (clock.Day < 0)
        {
            foreach (var id in Ids) r.Set(id, null, "the pandemic never took hold in this run");
            return;
        }
        int arrival = new Date(clock.Day).Year;
        List<double> Before(SortedDictionary<int, double> s) => s.Where(kv => Date.Of(kv.Key, 1, 1).Days <= clock.Day).Select(kv => kv.Value).ToList();
        List<double> After(SortedDictionary<int, double> s, int from, int to) => s.Where(kv => kv.Key - arrival >= from && kv.Key - arrival <= to).Select(kv => kv.Value).ToList();
        double? RatioOf(SortedDictionary<int, double> s, int from, int to, out string note)
        {
            var b = Before(s);
            var a = After(s, from, to);
            note = $"mean of {a.Count} yearly samples {arrival + from}–{arrival + to} against {b.Count} before {arrival}";
            if (b.Count == 0 || a.Count < Math.Min(3, to - from + 1) || b.Average() <= 0) { note = $"run ends before {arrival + to} or no sample before the arrival"; return null; }
            return a.Average() / b.Average();
        }
        r.Set("settle.arable_10y", RatioOf(arable, 8, 12, out var n1), "world arable; " + n1);
        r.Set("settle.arable_60y", RatioOf(arable, 50, 70, out var n2), "world arable; " + n2);
        int last = arable.Keys.Max();
        r.Set("settle.deserted_end", last - arrival >= 50 ? deserted : null, $"deserted sites against all village sites in {last}, {last - arrival} years after the arrival");
        var wb = Before(wood);
        r.Set("settle.wood_points", wb.Count > 0 && last - arrival >= 50 ? wood[last] - wb.Average() : null,
            $"wood's share of the land in {last} less before {arrival}");
        r.Set("settle.food_head_50y", RatioOf(ration, 45, 55, out var n3), "rations eaten a head; " + n3);
    }
}
