using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Wages, rents and lords' incomes (docs/design/wages.md, calibration; data/plausibility/50_wages.json), and the three
/// "wages and rents" rows of the chain (chain.real_wage_ratio, chain.rent_ratio, chain.lord_income_ratio). Once a year
/// it divides every province's output (Simulation.Division) and keeps world series: the peasants' welfare ratio, the
/// customary rent of a holding, the holder's income per province on lords' land, serfdom; at the end each is set
/// against its level before the great pandemic, as <see cref="PostPlagueCollector"/> does for output.
/// </summary>
public sealed class WagesCollector : StatsCollector
{
    static readonly string[] Ids =
    {
        "chain.real_wage_ratio", "chain.rent_ratio", "chain.lord_income_ratio",
        "wages.start_labour_share", "wages.start_holder_share", "wages.start_crown_share", "wages.start_tithe_share",
        "wages.welfare_start", "wages.welfare_after", "wages.real_wage_10y", "wages.real_wage_25y", "wages.rent_15y",
        "wages.lord_income_low", "wages.serfdom_start", "wages.serfdom_ratio_60y", "wages.wage_law_hold",
        "wages.irrigated_real_wage_30y", "wages.irrigated_output_ratio",
    };

    readonly PandemicClock clock = new();
    readonly SortedDictionary<int, double> welfare = new(), rent = new(), lordIncome = new(), serfdomFree = new(),
        irrigatedWage = new(), irrigatedOutput = new();
    double labour0 = double.NaN, holder0, crown0, tithe0;
    double holdSum;
    int holdSamples;
    int[] lawSince = Array.Empty<int>();

    public override void Start(Simulation sim)
    {
        clock.Start(sim);
        if (!sim.WagesOn) return;
        lawSince = new int[sim.Map.Count];
        Array.Fill(lawSince, -1);
        Sample(sim, start: true);
    }

    public override void Month(Simulation sim)
    {
        clock.Check(sim);
        if (!sim.WagesOn) return;
        // Wage laws: how much of the rise they hold back (enforcement) in the first fifteen years of a law with justices.
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            var ps = sim.State.Provinces[p];
            int c = ps.Owner;
            bool justices = c >= 0 && c < sim.State.Wages!.Countries.Count && sim.State.Wages.Countries[c].WageLaw >= 2 && sim.WageCapOf(p) > 0;
            if (!justices) { lawSince[p] = -1; continue; }
            if (lawSince[p] < 0) lawSince[p] = sim.State.Day;
            if (sim.State.Day - lawSince[p] > 15 * 365) continue;
            holdSum += sim.WageLawEnforcement(p);
            holdSamples++;
        }
    }

    public override void Year(Simulation sim)
    {
        if (sim.WagesOn) Sample(sim, start: false);
    }

    void Sample(Simulation sim, bool start)
    {
        int year = sim.Date.Year, pc = sim.Data.PopClasses.IndexOf("peasants");
        if (pc < 0) return;
        double wr = 0, n = 0, rentSum = 0, holdings = 0, lord = 0, serf = 0, serfPop = 0, irrWage = 0, irrPop = 0, irrOut = 0;
        double y = 0, lab = 0, hold = 0, crown = 0, tithe = 0;
        int lordLand = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            var ps = sim.State.Provinces[p];
            if (ps.Pops.Count == 0) continue;
            var d = sim.Division(p);
            y += d.Output; lab += d.Labour; hold += d.Holder; crown += d.Crown; tithe += d.Tithe;
            double size = d.Size[pc];
            if (size > 0) { wr += d.Welfare[pc] * size; n += size; }
            double k = sim.Jobs(p).LandSlots * sim.State.Wages!.LandKept[p];
            rentSum += sim.RentPerHolding(p) * k;
            holdings += k;
            if (ps.Holder >= 0) { lord += d.Holder; lordLand++; }
            if (ps.Owner >= 0 && !sim.RealmType(ps.Owner).BindPeasants)
            {
                double pop = sim.TotalPop(p);
                serf += sim.Serfdom(p) * pop;
                serfPop += pop;
            }
            if (sim.HarvestClimate && sim.Irrigated(p))
            {
                if (size > 0) { irrWage += d.Welfare[pc] * size; irrPop += size; }
                irrOut += d.Output;
            }
        }
        if (start && y > 0) { labour0 = lab / y; holder0 = hold / y; crown0 = crown / y; tithe0 = tithe / y; }
        // Like the economy collector's, a sample on 1 January is labelled with that year (the start with its own).
        if (n > 0) { welfare[year] = wr / n; Point("wages.welfare", year, wr / n); }
        if (holdings > 0) { rent[year] = rentSum / holdings; Point("wages.rent_per_holding", year, rentSum / holdings); }
        if (lordLand > 0) { lordIncome[year] = lord / lordLand; Point("wages.lord_income_per_province", year, lord / lordLand); }
        if (serfPop > 0) { serfdomFree[year] = serf / serfPop; Point("wages.serfdom", year, serf / serfPop); }
        if (irrPop > 0) irrigatedWage[year] = irrWage / irrPop;
        if (irrOut > 0) irrigatedOutput[year] = irrOut;
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        if (!sim.WagesOn)
        {
            foreach (var id in Ids) r.NotMeasured(id, "wages are off (wages_enabled)");
            return;
        }
        r.Set("wages.start_labour_share", labour0, "share of output the workers keep at the start (Simulation.Division)");
        r.Set("wages.start_holder_share", holder0, "lords' and stewards' share at the start");
        r.Set("wages.start_crown_share", crown0, "the crown's share of output at the start");
        r.Set("wages.start_tithe_share", tithe0, "the tithe at the start");
        r.Set("wages.welfare_start", welfare.Count > 0 ? welfare.First().Value : null, "peasants' welfare ratio at the start (bare-bones baskets)");
        if (serfdomFree.Count > 0) r.Set("wages.serfdom_start", serfdomFree.First().Value, "share of land in villeinage at the start, in realms that do not bind peasants");
        else r.Set("wages.serfdom_start", null);
        r.Set("wages.wage_law_hold", holdSamples > 0 ? holdSum / holdSamples : null,
            holdSamples > 0 ? $"{holdSamples} province-months under a wage law with justices, first 15 years" : "no wage law with justices in this run");

        if (clock.Day < 0)
        {
            foreach (var id in Ids)
                if (id.StartsWith("chain.") || id is "wages.welfare_after" or "wages.real_wage_10y" or "wages.real_wage_25y" or "wages.rent_15y"
                        or "wages.lord_income_low" or "wages.serfdom_ratio_60y" or "wages.irrigated_real_wage_30y" or "wages.irrigated_output_ratio")
                    r.Set(id, null, "the pandemic never took hold in this run");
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
        r.Set("chain.real_wage_ratio", RatioOf(welfare, 45, 55, out var n1), "peasants' welfare ratio; " + n1);
        r.Set("chain.rent_ratio", RatioOf(rent, 45, 55, out var n2), "customary rent per holding; " + n2);
        r.Set("chain.lord_income_ratio", RatioOf(lordIncome, 45, 55, out var n3), "holder's income per province of lords' land; " + n3);
        r.Set("wages.real_wage_10y", RatioOf(welfare, 8, 12, out var n4), n4);
        r.Set("wages.real_wage_25y", RatioOf(welfare, 22, 28, out var n5), n5);
        r.Set("wages.rent_15y", RatioOf(rent, 12, 18, out var n6), n6);
        var after = After(welfare, 45, 55);
        r.Set("wages.welfare_after", after.Count >= 3 ? after.Average() : null, $"peasants' welfare ratio {arrival + 45}–{arrival + 55}");
        // The lowest decade of lords' income within a century of the pandemic, against before.
        var b0 = Before(lordIncome);
        double? low = null;
        string lowNote = "fewer than ten years after the arrival";
        if (b0.Count > 0 && b0.Average() > 0)
            for (int from = 0; from + 9 <= 100; from++)
            {
                var a = After(lordIncome, from, from + 9);
                if (a.Count < 10) break;
                double v = a.Average() / b0.Average();
                if (low == null || v < low) { low = v; lowNote = $"lowest ten years {arrival + from}–{arrival + from + 9}, against {b0.Count} years before"; }
            }
        r.Set("wages.lord_income_low", low, lowNote);
        r.Set("wages.serfdom_ratio_60y", RatioOf(serfdomFree, 55, 65, out var n7), "realms that do not bind peasants; " + n7);
        if (irrigatedWage.Count == 0) { r.Set("wages.irrigated_real_wage_30y", null, "no irrigated provinces (or geo_harvest_climate off)"); r.Set("wages.irrigated_output_ratio", null, "no irrigated provinces"); }
        else
        {
            r.Set("wages.irrigated_real_wage_30y", RatioOf(irrigatedWage, 27, 33, out var n8), n8);
            var outs = irrigatedOutput.Where(kv => kv.Key - arrival >= 0).ToList();
            var ob = Before(irrigatedOutput);
            r.Set("wages.irrigated_output_ratio", outs.Count >= 40 && ob.Count > 0 && ob.Average() > 0 ? outs.TakeLast(5).Average(kv => kv.Value) / ob.Average() : null,
                $"irrigated provinces' output, last five years of the run against before {arrival}");
        }
    }
}
