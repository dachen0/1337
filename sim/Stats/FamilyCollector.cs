namespace Sim.Stats;

/// <summary>
/// Family (docs/design/family.md, Tests and plausibility; data/plausibility/57_family.json): at the start, the world's
/// life expectancy at birth and at 20, infant mortality, the share under 15 and the married share of women 15–44 (each
/// people-weighted over the provinces' levels and ages); birth and ordinary death rates by month, before and after the
/// great pandemic; marriages a year around its arrival; and women's age at first marriage by regime, once a year.
/// </summary>
public sealed class FamilyCollector : StatsCollector
{
    static readonly string[] Ids =
    {
        "family.e0_start", "family.e20_start", "family.imr_start", "family.under15_start", "family.married_start",
        "family.cbr_before", "family.marriage_boom", "family.age_northwest_late", "family.age_eastern_late",
        "family.age_mediterranean_late",
    };

    readonly PandemicClock clock = new();
    double births, deaths, people;
    readonly SortedDictionary<int, double> marriages = new();
    // Women's age at first marriage by regime and year (people-weighted means).
    readonly Dictionary<string, SortedDictionary<int, double>> ages = new();
    double e0, e20, imr, under15, married;
    bool measuredStart;

    public override void Start(Simulation sim)
    {
        clock.Start(sim);
        if (!sim.FamilyOn) return;
        var f = sim.State.Family!;
        double w = 0, wb = 0, kids = 0, all = 0, wm = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            double pop = sim.TotalPop(p);
            if (pop <= 0) continue;
            var (a0, a20) = sim.LifeExpectancy(f.Level[p]);
            e0 += pop * a0; e20 += pop * a20; w += pop;
            double b = 0;
            foreach (var g in sim.State.Provinces[p].Pops) { b += g.Size * g.Births; married += g.Size * g.Married; wm += g.Size; }
            imr += b * f.Infant[p]; wb += b;
            var bands = sim.AgeBands(p);
            kids += bands[0] + bands[1]; all += bands.Sum();
        }
        if (w <= 0) return;
        e0 /= w; e20 /= w; imr = wb > 0 ? imr / wb : double.NaN; under15 = all > 0 ? kids / all : double.NaN; married = wm > 0 ? married / wm : double.NaN;
        measuredStart = true;
        Ages(sim);
    }

    public override void Month(Simulation sim)
    {
        clock.Check(sim);
        if (!sim.FamilyOn || clock.Day >= 0) return;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            foreach (var g in sim.State.Provinces[p].Pops) { births += g.Size * g.Births / 12; deaths += g.Size * g.Deaths / 12; people += g.Size / 12; }
        }
    }

    public override void Year(Simulation sim)
    {
        if (!sim.FamilyOn) return;
        // The year just closed: its marriages are counted at this 1 January's pass, before the ledger closes the year.
        float v = sim.Ledger.Value("marriages", sim.Date.Year - 1, -1);
        double m = float.IsNaN(v) ? 0 : v;
        marriages[sim.Date.Year - 1] = m;
        Point("family.marriages", sim.Date.Year - 1, m);
        Ages(sim);
    }

    void Ages(Simulation sim)
    {
        var sum = new Dictionary<string, (double Age, double Size)>();
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            foreach (var g in sim.State.Provinces[p].Pops)
            {
                var r = sim.RegimeOf(g);
                var (age, _, _) = sim.MarriageTargets(p, g);
                sum.TryGetValue(r.Id, out var s);
                sum[r.Id] = (s.Age + g.Size * age, s.Size + g.Size);
            }
        }
        foreach (var (id, s) in sum)
        {
            if (s.Size <= 0) continue;
            if (!ages.TryGetValue(id, out var series)) ages[id] = series = new SortedDictionary<int, double>();
            series[sim.Date.Year] = s.Age / s.Size;
            Point("family.age_" + id, sim.Date.Year, s.Age / s.Size);
        }
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        if (!sim.FamilyOn)
        {
            foreach (var id in Ids) r.NotMeasured(id, "family is off (family_enabled)");
            return;
        }
        r.Set("family.e0_start", measuredStart ? e0 : null, "people-weighted over the provinces' levels in 1337 (a normal year, no crises)");
        r.Set("family.e20_start", measuredStart ? e20 : null, "as e0");
        r.Set("family.imr_start", measuredStart ? imr : null, "births-weighted first-year deaths, 1337");
        r.Set("family.under15_start", measuredStart ? under15 : null, "people under 15 against all, 1337");
        r.Set("family.married_start", measuredStart ? married : null, "married share of women 15–44, people-weighted, 1337");
        r.Set("family.cbr_before", people > 0 ? births / people : null, $"births a head a year before the pandemic took hold ({people:F0} thousand person-years)");
        if (clock.Day < 0) r.Set("family.marriage_boom", null, "the pandemic never took hold in this run");
        else
        {
            int arrival = new Date(clock.Day).Year;
            var before = marriages.Where(kv => kv.Key < arrival && kv.Key >= arrival - 3).Select(kv => kv.Value).ToList();
            var after = marriages.Where(kv => kv.Key > arrival && kv.Key <= arrival + 3).Select(kv => kv.Value).ToList();
            r.Set("family.marriage_boom", before.Count > 0 && after.Count > 0 && before.Average() > 0 ? after.Average() / before.Average() : null,
                $"marriages a year {arrival + 1}–{arrival + 3} against {arrival - 3}–{arrival - 1}");
        }
        void Late(string id, string regime)
        {
            if (!ages.TryGetValue(regime, out var s)) { r.Set(id, null, $"no {regime} people in this world"); return; }
            var late = s.Where(kv => kv.Key >= 1600).Select(kv => kv.Value).ToList();
            r.Set(id, late.Count > 0 ? late.Average() : null, late.Count > 0 ? $"mean of {late.Count} yearly samples from 1600" : "the run ends before 1600");
        }
        Late("family.age_northwest_late", "northwest");
        Late("family.age_eastern_late", "eastern");
        Late("family.age_mediterranean_late", "mediterranean");
    }
}
