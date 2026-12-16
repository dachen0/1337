using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Wars (how often, how long, how much of the time), armies against population, men lost in battle and outside it,
/// provinces changing hands, countries alive and the largest realm's share of the land.
/// Uses only war ids, start days, <see cref="Simulation.WarsOf"/> and <see cref="Simulation.AtWarAny"/>, so it keeps
/// working when wars gain more parties.
/// </summary>
public sealed class WarCollector : StatsCollector
{
    // Wars, tracked daily by id.
    sealed class WarRecord { public int Start, End = -1, LastSeen; public bool BeforeRun; }
    readonly Dictionary<int, WarRecord> wars = new();
    readonly List<WarRecord> active = new();
    readonly HashSet<long> participations = new();
    int startDay;

    // Months sampled.
    int months;
    double countryMonths, atWarMonths;
    double menWar, popWar, menPeace, popPeace, menAll, popAll;
    double[] peakShare = Array.Empty<double>();
    int[] monthsAlive = Array.Empty<int>();
    double[] menBy = Array.Empty<double>(), popBy = Array.Empty<double>();
    int[] provincesBy = Array.Empty<int>();
    int[] owners = Array.Empty<int>();
    long ownerChanges;
    int landProvinces, aliveStart, largestStart;
    double yearAtWar, yearAlive;

    // Men in armies before each profiled section, to attribute losses to the section that caused them.
    Army[] snap = new Army[64];
    double[] snapMen = new double[64];
    int snapCount;
    readonly SortedDictionary<string, double> lossesBySection = new(StringComparer.Ordinal);
    double destroyedInBattle;
    int belowZero;
    bool sawBattleSection;

    public override bool WantsDays => true;
    public override bool WantsSections => true;

    public override void Start(Simulation sim)
    {
        startDay = sim.State.Day;
        owners = new int[sim.Map.Count];
        for (int p = 0; p < owners.Length; p++)
        {
            owners[p] = sim.State.Provinces[p].Owner;
            if (!sim.Map.Provinces[p].Sea) landProvinces++;
        }
        foreach (var c in sim.State.Countries) if (c.Alive) aliveStart++;
        foreach (var w in sim.State.Wars) Track(w, sim.State.Day).BeforeRun = true;
        Snapshot(sim);
        CountProvinces(sim);
        largestStart = provincesBy.Length > 0 ? provincesBy.Max() : 0;
        Point("war.countries_alive", sim.Date.Year, aliveStart);
        Point("war.largest_share", sim.Date.Year, Ratio(largestStart, landProvinces));
        ArmySeries(sim, sim.Date.Year);
    }

    WarRecord Track(War w, int day)
    {
        if (!wars.TryGetValue(w.Id, out var rec))
        {
            rec = new WarRecord { Start = w.StartDay };
            wars[w.Id] = rec;
            active.Add(rec);
        }
        rec.LastSeen = day;
        return rec;
    }

    public override void Day(Simulation sim)
    {
        int day = sim.State.Day;
        foreach (var w in sim.State.Wars) Track(w, day);
        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (active[i].LastSeen == day) continue;
            active[i].End = day;
            active.RemoveAt(i);
        }
    }

    public override void Section(Simulation sim, string section, double ms)
    {
        if (section == "battles") sawBattleSection = true;
        var armies = sim.State.Armies;
        double lost = 0;
        // Usually the section did not add or remove armies: compare and update the snapshot in one pass.
        if (armies.Count == snapCount)
        {
            int i = 0;
            for (; i < snapCount; i++)
            {
                var a = armies[i];
                if (!ReferenceEquals(a, snap[i])) break;
                double now = a.Men, before = snapMen[i];
                if (now != before)
                {
                    if (now < 0 && before >= 0) belowZero++;
                    double d = before - Math.Max(0, now);
                    if (d > 0) lost += d;
                    snapMen[i] = now;
                }
            }
            if (i == snapCount)
            {
                if (lost > 0) lossesBySection[section] = lossesBySection.GetValueOrDefault(section) + lost;
                return;
            }
            // The list changed part-way: undo nothing (the snapshot men up to i are already current) and redo the
            // rest the slow way below, counting only armies not yet compared.
            for (int k = i; k < snapCount; k++) Compare(k, section, ref lost);
        }
        else
            for (int k = 0; k < snapCount; k++) Compare(k, section, ref lost);
        if (lost > 0) lossesBySection[section] = lossesBySection.GetValueOrDefault(section) + lost;
        Snapshot(sim);
    }

    void Compare(int i, string section, ref double lost)
    {
        var a = snap[i];
        // An army cannot lose more men than it had (casualties can drive Men below zero).
        double now = a.Men;
        if (now < 0 && snapMen[i] >= 0) belowZero++;
        double d = snapMen[i] - Math.Max(0, now);
        if (d > 0) lost += d;
        if (a.Removed && section == "battles") destroyedInBattle += Math.Max(0, now);
    }

    void Snapshot(Simulation sim)
    {
        var armies = sim.State.Armies;
        if (snap.Length < armies.Count)
        {
            snap = new Army[armies.Count * 2];
            snapMen = new double[armies.Count * 2];
        }
        for (int i = 0; i < armies.Count; i++) { snap[i] = armies[i]; snapMen[i] = armies[i].Men; }
        for (int i = armies.Count; i < snapCount; i++) snap[i] = null!;
        snapCount = armies.Count;
    }

    void CountProvinces(Simulation sim)
    {
        int n = sim.State.Countries.Count;
        if (provincesBy.Length != n) provincesBy = new int[n];
        Array.Clear(provincesBy);
        for (int p = 0; p < owners.Length; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            int o = sim.State.Provinces[p].Owner;
            if (o >= 0 && o < n) provincesBy[o]++;
        }
    }

    public override void Month(Simulation sim)
    {
        months++;
        var st = sim.State;
        int n = st.Countries.Count;
        if (menBy.Length != n)
        {
            Array.Resize(ref menBy, n);
            Array.Resize(ref popBy, n);
            Array.Resize(ref peakShare, n);
            Array.Resize(ref monthsAlive, n);
        }
        Array.Clear(menBy);
        Array.Clear(popBy);
        foreach (var a in st.Armies) if (a.Owner >= 0 && a.Owner < n) menBy[a.Owner] += a.Men;
        for (int p = 0; p < owners.Length; p++)
        {
            var ps = st.Provinces[p];
            if (ps.Owner >= 0 && ps.Owner < n) foreach (var g in ps.Pops) popBy[ps.Owner] += g.Size * 1000;
            if (ps.Owner != owners[p])
            {
                if (!sim.Map.Provinces[p].Sea) ownerChanges++;
                owners[p] = ps.Owner;
            }
        }
        foreach (var c in st.Countries)
        {
            if (!c.Alive) continue;
            countryMonths++;
            yearAlive++;
            monthsAlive[c.Id]++;
            bool atWar = sim.AtWarAny(c.Id);
            if (atWar)
            {
                atWarMonths++;
                yearAtWar++;
                menWar += menBy[c.Id];
                popWar += popBy[c.Id];
                foreach (var w in sim.WarsOf(c.Id)) participations.Add(((long)w.Id << 20) | (uint)c.Id);
            }
            else
            {
                menPeace += menBy[c.Id];
                popPeace += popBy[c.Id];
            }
            menAll += menBy[c.Id];
            popAll += popBy[c.Id];
            if (popBy[c.Id] > 0) peakShare[c.Id] = Math.Max(peakShare[c.Id], menBy[c.Id] / popBy[c.Id]);
        }
    }

    public override void Year(Simulation sim)
    {
        int year = sim.Date.Year;
        int alive = 0;
        foreach (var c in sim.State.Countries) if (c.Alive) alive++;
        CountProvinces(sim);
        Point("war.countries_alive", year, alive);
        Point("war.largest_share", year, Ratio(provincesBy.Length > 0 ? provincesBy.Max() : 0, landProvinces));
        Point("war.at_war_share", year, Ratio(yearAtWar, yearAlive));
        ArmySeries(sim, year);
        yearAtWar = yearAlive = 0;
    }

    void ArmySeries(Simulation sim, int year)
    {
        double men = 0, pop = 0;
        foreach (var a in sim.State.Armies) men += a.Men;
        foreach (var ps in sim.State.Provinces) foreach (var g in ps.Pops) pop += g.Size * 1000;
        Point("war.army_share", year, Ratio(men, pop));
        Point("war.wars_active", year, sim.State.Wars.Count);
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        double years = (sim.State.Day - startDay) / 365.0;
        double countryDecades = countryMonths / 120.0;

        // Parties per war: from the monthly participation samples; wars too short to be sampled count two.
        var parties = new Dictionary<int, int>();
        foreach (long key in participations)
        {
            int id = (int)(key >> 20);
            parties[id] = parties.GetValueOrDefault(id) + 1;
        }
        int begun = 0, partiesBegun = 0, ended = 0;
        double endedDays = 0;
        foreach (var (id, rec) in wars)
        {
            if (rec.BeforeRun) continue;
            begun++;
            partiesBegun += Math.Max(2, parties.GetValueOrDefault(id));
            if (rec.End >= 0) { ended++; endedDays += rec.End - rec.Start; }
        }
        r.Set("war.wars_per_country_decade", countryDecades > 0 ? partiesBegun / countryDecades : null,
            $"{begun} wars begun, {partiesBegun} countries entering them, over {countryDecades:F0} country-decades");
        r.Set("war.mean_war_years", ended > 0 ? endedDays / ended / 365.0 : null,
            $"{ended} wars begun and ended in the run" + (active.Count > 0 ? $"; {active.Count} still going at the end" : ""));
        r.Set("war.at_war_share", Ratio(atWarMonths, countryMonths), "country-months at war / country-months alive");
        r.Set("war.army_share_war", Ratio(menWar, popWar), "men in the armies of countries at war / their population");
        r.Set("war.army_share_peace", Ratio(menPeace, popPeace), "men in the armies of countries at peace / their population");
        r.Set("war.army_share_mean", Ratio(menAll, popAll), "all men in armies / population, mean of months");

        var peaks = new List<double>();
        for (int c = 0; c < peakShare.Length; c++) if (monthsAlive[c] >= 12 && peakShare[c] > 0) peaks.Add(peakShare[c]);
        peaks.Sort();
        r.Set("war.army_share_peak", peaks.Count > 0 ? peaks[peaks.Count / 2] : null,
            $"median over {peaks.Count} countries of their highest monthly share" + (peaks.Count > 0 ? $" (largest {peaks[^1]:P1})" : ""));

        double pop = 0;
        foreach (var ps in sim.State.Provinces) foreach (var g in ps.Pops) pop += g.Size * 1000;
        double meanPop = months > 0 ? popAll / months : pop;
        double battle = lossesBySection.GetValueOrDefault("battles");
        double other = 0;
        foreach (var (section, v) in lossesBySection)
        {
            if (section != "battles") other += v;
            r.Set($"war.men_lost_per_year.{section}", years > 0 ? v / years : null, "men lost from armies in this tick section");
        }
        if (!sawBattleSection)
        {
            r.NotMeasured("war.battle_deaths_per_1000", "no tick section named \"battles\" (Simulation.Tick changed?)");
            r.NotMeasured("war.attrition_to_battle", "no tick section named \"battles\"");
        }
        else
        {
            r.Set("war.battle_deaths_per_1000", years > 0 && meanPop > 0 ? battle / meanPop * 1000 / years : null,
                $"{battle:F0} men lost in battle, {destroyedInBattle:F0} more in armies destroyed after battle" +
                (belowZero > 0 ? $"; {belowZero} times an army's men fell below zero (casualties larger than the army: a simulation bug)" : ""));
            if (other > 0) r.Set("war.attrition_to_battle", Ratio(other, battle), $"{other:F0} men lost outside battle, {battle:F0} in battle");
            else r.NotMeasured("war.attrition_to_battle", "no men lost outside battle: no attrition, camp disease or desertion system in this build");
        }

        r.Set("war.provinces_changed_per_decade", years > 0 ? ownerChanges / (double)landProvinces / (years / 10) : null,
            $"{ownerChanges} changes of owner of {landProvinces} land provinces");
        int aliveEnd = 0;
        foreach (var c in sim.State.Countries) if (c.Alive) aliveEnd++;
        r.Set("war.countries_alive_end", Ratio(aliveEnd, aliveStart), $"{aliveEnd} of {aliveStart} alive at the end");
        r.Set("war.countries_survival_century", aliveStart > 0 && years > 0 ? Math.Pow((double)aliveEnd / aliveStart, 100 / years) : null,
            $"{aliveEnd} of {aliveStart} alive after {years:F0} years, scaled to a century");
        CountProvinces(sim);
        int largest = provincesBy.Length > 0 ? provincesBy.Max() : 0;
        r.Set("war.largest_share", Ratio(largest, landProvinces), $"{largest} of {landProvinces} land provinces at the end ({largestStart} at the start)");
        r.Set("war.largest_growth", Ratio(largest, largestStart), "largest realm at the end / largest at the start");
    }
}
