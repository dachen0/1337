using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Structures (docs/design/structures.md, research docs/research/structure_and_agency.md): how much a ruler's person
/// moves his realm's fortunes where rule is personal and where it is constrained (log territory per reign on ability,
/// R§1.2), civil war after a minority by personalness (R§4), risings and wars where pressures are high against low, and
/// the pressures, personalness and war appetite as information. Reads stored values and pure accessors only.
/// </summary>
public sealed class StructuresCollector : StatsCollector
{
    sealed class ReignRow { public int Country, Start, Provinces, Index; public double Z, Pi; }
    sealed class MinorityRow { public int Country, Day, Revolts; public double Pi; public bool Minor; }

    readonly Dictionary<int, ReignRow> open = new();
    readonly List<(double Z, double Y, double Pi)> reigns = new();
    readonly List<MinorityRow> minorities = new();
    readonly HashSet<int> seenWars = new();
    // Realm-years: pressure at 1 January, and the risings and wars of the year that follows.
    readonly List<(double Stress, double Elite, int Revolts, int Wars)> realmYears = new();
    readonly Dictionary<int, (double Stress, double Elite, int Revolts, int Wars)> thisYear = new();
    int startDay;

    static int Revolts(Simulation sim, int c) => c < sim.State.Realm.Countries.Count ? sim.State.Realm.Countries[c].Revolts : 0;

    public override void Start(Simulation sim)
    {
        startDay = sim.State.Day;
        foreach (var w in sim.State.Wars) seenWars.Add(w.Id);
        foreach (var c in sim.State.Countries)
            if (c.Alive) open[c.Id] = new ReignRow { Country = c.Id, Index = c.Reigns.Count - 1, Start = -1 };
        OpenYear(sim);
    }

    public override void Month(Simulation sim)
    {
        var st = sim.State;
        foreach (var w in st.Wars)
            if (seenWars.Add(w.Id) && thisYear.TryGetValue(w.Attacker, out var y)) thisYear[w.Attacker] = y with { Wars = y.Wars + 1 };
        foreach (var c in st.Countries)
        {
            if (!c.Alive)
            {
                if (open.Remove(c.Id, out var dead) && dead.Start >= 0) Close(sim, dead, 0);
                continue;
            }
            if (!open.TryGetValue(c.Id, out var r)) { open[c.Id] = r = new ReignRow { Country = c.Id, Index = c.Reigns.Count - 1, Start = -1 }; continue; }
            if (c.Reigns.Count - 1 == r.Index) continue;
            // A new reign: close the last (if it began in the run), open this one.
            if (r.Start >= 0) Close(sim, r, sim.ProvincesOf(c.Id).Count);
            var reign = c.Reigns[^1];
            var ruler = sim.RulerOf(c.Id);
            var row = new ReignRow { Country = c.Id, Index = c.Reigns.Count - 1, Start = sim.State.Day, Provinces = sim.ProvincesOf(c.Id).Count, Pi = sim.Personalness(c.Id) };
            if (ruler != null && reign.How != Simulation.HowRising)
                row.Z = (sim.SkillZ(ruler, Skill.Governance) + sim.SkillZ(ruler, Skill.Leadership) + sim.SkillZ(ruler, Skill.Statecraft)) / 3;
            else row.Start = -1; // a rising's leader is not a ruler's reign
            open[c.Id] = row;
            // Every accession of the run, the minorities marked: an adult's accession is the base rate to read them against.
            if (row.Start >= 0 && sim.LordsOf(c.Id).Count > 0)
                minorities.Add(new MinorityRow { Country = c.Id, Day = sim.State.Day, Revolts = Revolts(sim, c.Id), Pi = row.Pi, Minor = c.Minority });
        }
        CheckMinorities(sim);
    }

    void Close(Simulation sim, ReignRow r, int provinces)
    {
        if (sim.State.Day - r.Start < 3 * 365) return; // too short to say anything
        reigns.Add((r.Z, Math.Log((provinces + 0.5) / (r.Provinces + 0.5)), r.Pi));
    }

    public override void Year(Simulation sim)
    {
        foreach (var (c, y) in thisYear)
            realmYears.Add(y with { Revolts = Revolts(sim, c) - y.Revolts });
        OpenYear(sim);
        int year = sim.Date.Year - 1;
        var alive = sim.State.Countries.Where(c => c.Alive).Select(c => c.Id).ToList();
        if (alive.Count == 0) return;
        double pop = 0;
        double[] sums = new double[7];
        foreach (int c in alive)
        {
            double n = sim.CountryPopulation(c);
            pop += n;
            sums[0] += n * sim.Pressure(c, PressureKind.Land);
            sums[1] += n * sim.Pressure(c, PressureKind.Elite);
            sums[2] += n * sim.Pressure(c, PressureKind.Fiscal);
            sums[3] += n * sim.Pressure(c, PressureKind.Trade);
            sums[4] += n * sim.Stress(c);
            sums[5] += n * sim.Personalness(c);
            sums[6] += n * sim.WarAppetite(c);
        }
        if (pop <= 0) return;
        string[] names = { "structures.land", "structures.elite", "structures.fiscal", "structures.trade", "structures.stress", "structures.personalness", "structures.appetite" };
        for (int i = 0; i < names.Length; i++) Point(names[i], year + 1, sums[i] / pop);
    }

    void OpenYear(Simulation sim)
    {
        thisYear.Clear();
        foreach (var c in sim.State.Countries)
            if (c.Alive && sim.LordsOf(c.Id).Count > 0)
                thisYear[c.Id] = (sim.Stress(c.Id), sim.Pressure(c.Id, PressureKind.Elite), Revolts(sim, c.Id), 0);
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        foreach (var row in open.Values)
            if (row.Start >= 0 && sim.State.Countries[row.Country].Alive) Close(sim, row, sim.ProvincesOf(row.Country).Count);
        Slope(r, "structures.ruler_slope_personal", reigns.Where(x => x.Pi >= 0.8).ToList());
        Slope(r, "structures.ruler_slope_constrained", reigns.Where(x => x.Pi <= 0.3).ToList());
        Slope(r, "structures.ruler_slope_all", reigns);

        int end = sim.State.Day;
        void Minor(string id, Func<double, bool> which, bool minor = true)
        {
            var rows = minorities.Where(m => m.Minor == minor && which(m.Pi) && end - m.Day >= 10 * 365).ToList();
            if (rows.Count < 5) { r.Set(id, null, $"{rows.Count} {(minor ? "minorities" : "adult accessions")} observed for 10 years"); return; }
            // A civil war: a rising in the realm within ten years of the accession.
            int wars = 0;
            foreach (var m in rows) if (RisingWithin(m)) wars++;
            r.Set(id, (double)wars / rows.Count, $"{wars} of {rows.Count} {(minor ? "minorities" : "adult accessions")} (realms with lords)");
        }
        Minor("structures.minority_civil_war_personal", pi => pi > 0.7);
        Minor("structures.minority_civil_war_constrained", pi => pi < 0.4);
        Minor("structures.minority_civil_war_all", _ => true);
        Minor("structures.adult_civil_war_personal", pi => pi > 0.7, minor: false);
        Minor("structures.adult_civil_war_constrained", pi => pi < 0.4, minor: false);

        Ratio(r, "structures.revolts_high_stress_ratio", x => x.Stress, x => x.Revolts);
        Ratio(r, "structures.wars_high_elite_ratio", x => x.Elite, x => x.Wars);
    }

    // Risings per realm and year, for the minority check (filled from the realm-years).
    bool RisingWithin(MinorityRow m) => minorityRisings.TryGetValue((m.Country, m.Day), out var v) && v;
    readonly Dictionary<(int, int), bool> minorityRisings = new();

    /// <summary>Called by <see cref="Month"/>: marks minorities whose realm has had a rising since (within 10 years).</summary>
    void CheckMinorities(Simulation sim)
    {
        foreach (var m in minorities)
        {
            if (sim.State.Day - m.Day > 10 * 365) continue;
            if (Revolts(sim, m.Country) > m.Revolts) minorityRisings[(m.Country, m.Day)] = true;
        }
    }

    static void Slope(StatsResult r, string id, List<(double Z, double Y, double Pi)> rows)
    {
        if (rows.Count < 20) { r.Set(id, null, $"{rows.Count} reigns of 3 years or more"); return; }
        double mz = rows.Average(x => x.Z), my = rows.Average(x => x.Y), sxy = 0, sxx = 0;
        foreach (var x in rows) { sxy += (x.Z - mz) * (x.Y - my); sxx += (x.Z - mz) * (x.Z - mz); }
        r.Set(id, sxx > 0 ? sxy / sxx : null, $"{rows.Count} reigns; mean ability z {mz:F2}");
    }

    void Ratio(StatsResult r, string id, Func<(double Stress, double Elite, int Revolts, int Wars), double> key,
               Func<(double Stress, double Elite, int Revolts, int Wars), int> count)
    {
        if (realmYears.Count < 60) { r.Set(id, null, $"{realmYears.Count} realm-years"); return; }
        var sorted = realmYears.OrderBy(key).ToList();
        int third = sorted.Count / 3;
        double low = sorted.Take(third).Average(x => (double)count(x));
        double high = sorted.Skip(sorted.Count - third).Average(x => (double)count(x));
        r.Set(id, low > 0 ? high / low : null, $"{high:F3} a realm-year in the top third against {low:F3} in the bottom third ({sorted.Count} realm-years)");
    }
}
