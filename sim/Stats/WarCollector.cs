using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Wars (how often major and minor powers enter them, the share of years at war, how long they last, when they
/// begin, how they end: land changing hands, a party absorbed, the truce that follows), armies against population,
/// men lost in battle and outside it, provinces changing hands, countries alive and the largest realm's share of the land.
/// Majors are the largest tenth of the countries by population at the start (the research's ten major powers among
/// Europe's states); the rest are minors. Wars are followed daily by id with their two parties; land found to have
/// changed owner between the parties of a running war (scanned monthly and on the day a war ends, so the peace is
/// included) counts as that war's transfer. A war suspended by a truce inside it (a standing dispute) is still a war
/// while the truce runs, as Brecke codes the Hundred Years' War: a dispute resumed after its truce is the same war,
/// from its declaration to its final end.
/// </summary>
public sealed class WarCollector : StatsCollector
{
    // Wars, tracked daily by id.
    sealed class WarRecord
    {
        public int Id, Start, End = -1, LastSeen, Attacker, Defender, Transfers;
        public bool BeforeRun, Absorbed, SouthernStart;
        /// <summary>A rising of lords against their crown (a war for independence): kept out of the rows about wars between realms.</summary>
        public bool Rising;
        public double TruceYears = double.NaN;
        /// <summary>Every country that fought on either side (allies join and leave).</summary>
        public readonly List<int> Parties = new();
    }
    readonly Dictionary<int, WarRecord> wars = new();
    readonly List<WarRecord> active = new();
    int startDay;

    // Majors and minors; years alive and years with any war, per country.
    bool[] major = Array.Empty<bool>();
    int majors;
    bool[] atWarThisYear = Array.Empty<bool>(), aliveThisYear = Array.Empty<bool>();
    int[] yearsAlive = Array.Empty<int>(), yearsAtWar = Array.Empty<int>();
    int yearOpen;

    // Months sampled.
    int months;
    double countryMonths, atWarMonths;
    // Months of truce inside wars (one per suspended war) and the breaches counted by the diplomacy system.
    double truceMonths;
    int trucesBrokenAtStart;
    double menWar, popWar, menPeace, popPeace, menAll, popAll;
    double[] peakShare = Array.Empty<double>();
    int[] monthsAlive = Array.Empty<int>();
    double[] menBy = Array.Empty<double>(), popBy = Array.Empty<double>();
    int[] provincesBy = Array.Empty<int>();
    int[] owners = Array.Empty<int>();
    int ownershipVersion;
    long ownerChanges, risingChanges, changesOutsideWar, changesWithNewRealm, independenceChanges;
    int landProvinces, aliveStart, largestStart;
    bool[] startAlive = Array.Empty<bool>();
    double yearAtWar, yearAlive;

    // Men in armies before each profiled section, to attribute losses to the section that caused them.
    Army[] snap = new Army[64];
    double[] snapMen = new double[64];
    int snapCount;
    readonly HashSet<Army> known = new(ReferenceEqualityComparer.Instance);
    readonly SortedDictionary<string, double> lossesBySection = new(StringComparer.Ordinal);
    double destroyedInBattle;
    int belowZero;
    bool sawBattleSection;

    public override bool WantsDays => true;
    public override bool WantsSections => true;

    public override void Start(Simulation sim)
    {
        startDay = sim.State.Day;
        yearOpen = sim.Date.Year;
        trucesBrokenAtStart = sim.State.Diplomacy.Stats.WarTrucesBroken;
        owners = new int[sim.Map.Count];
        for (int p = 0; p < owners.Length; p++)
        {
            owners[p] = sim.State.Provinces[p].Owner;
            if (!sim.Map.Provinces[p].Sea) landProvinces++;
        }
        ownershipVersion = sim.OwnershipVersion;
        int nc = sim.State.Countries.Count;
        startAlive = new bool[sim.State.Countries.Count];
        foreach (var c in sim.State.Countries) if (c.Alive) { aliveStart++; startAlive[c.Id] = true; }
        // The largest tenth by population are the major powers.
        var pop = new double[nc];
        foreach (var ps in sim.State.Provinces)
            if (ps.Owner >= 0 && ps.Owner < nc) foreach (var g in ps.Pops) pop[ps.Owner] += g.Size;
        major = new bool[nc];
        majors = Math.Max(1, (aliveStart + 9) / 10);
        foreach (int c in Enumerable.Range(0, nc).Where(c => sim.State.Countries[c].Alive).OrderByDescending(c => pop[c]).ThenBy(c => c).Take(majors)) major[c] = true;
        atWarThisYear = new bool[nc];
        aliveThisYear = new bool[nc];
        yearsAlive = new int[nc];
        yearsAtWar = new int[nc];
        foreach (var c in sim.State.Countries) if (c.Alive) aliveThisYear[c.Id] = true;
        foreach (var w in sim.State.Wars) Track(sim, w, sim.State.Day).BeforeRun = true;
        foreach (var w in sim.State.Diplomacy.Suspended) if (w.TruceUntil > sim.State.Day) Track(sim, w, sim.State.Day).BeforeRun = true;
        MarkWars(sim);
        Snapshot(sim);
        CountProvinces(sim);
        largestStart = provincesBy.Length > 0 ? provincesBy.Max() : 0;
        Point("war.countries_alive", sim.Date.Year, aliveStart);
        Point("war.largest_share", sim.Date.Year, Ratio(largestStart, landProvinces));
        ArmySeries(sim, sim.Date.Year);
    }

    WarRecord Track(Simulation sim, War w, int day)
    {
        if (!wars.TryGetValue(w.Id, out var rec))
        {
            int cap = w.Attacker >= 0 && w.Attacker < sim.State.Countries.Count ? sim.State.Countries[w.Attacker].Capital : -1;
            rec = new WarRecord
            {
                Id = w.Id, Start = w.StartDay, Attacker = w.Attacker, Defender = w.Defender,
                SouthernStart = cap >= 0 && sim.Latitude(cap) < 0,
                Rising = w.Aim == WarAimKind.Independence,
            };
            wars[w.Id] = rec;
            active.Add(rec);
        }
        else if (rec.End >= 0)
        {
            // A dispute fought again (or its truce renewed) after its truce ran out: the same war goes on.
            rec.End = -1;
            rec.TruceYears = double.NaN;
            active.Add(rec);
        }
        rec.LastSeen = day;
        foreach (int x in w.Attackers) if (!rec.Parties.Contains(x)) rec.Parties.Add(x);
        foreach (int x in w.Defenders) if (!rec.Parties.Contains(x)) rec.Parties.Add(x);
        return rec;
    }

    void MarkWars(Simulation sim)
    {
        foreach (var w in sim.State.Wars) Mark(w);
        foreach (var w in sim.State.Diplomacy.Suspended) if (w.TruceUntil > sim.State.Day) Mark(w);
    }

    void Mark(War w)
    {
        foreach (int x in w.Attackers) if (x >= 0 && x < atWarThisYear.Length) atWarThisYear[x] = true;
        foreach (int x in w.Defenders) if (x >= 0 && x < atWarThisYear.Length) atWarThisYear[x] = true;
    }

    static bool InDisputeTruce(Simulation sim, int c)
    {
        foreach (var w in sim.State.Diplomacy.Suspended)
            if (w.TruceUntil > sim.State.Day && (w.Attackers.Contains(c) || w.Defenders.Contains(c))) return true;
        return false;
    }

    void CloseYear()
    {
        for (int c = 0; c < atWarThisYear.Length; c++)
        {
            if (!aliveThisYear[c]) continue;
            yearsAlive[c]++;
            if (atWarThisYear[c]) yearsAtWar[c]++;
        }
        Array.Clear(atWarThisYear);
        Array.Clear(aliveThisYear);
    }

    public override void Day(Simulation sim)
    {
        int day = sim.State.Day;
        if (sim.Date.Year != yearOpen)
        {
            CloseYear();
            yearOpen = sim.Date.Year;
            foreach (var c in sim.State.Countries) if (c.Alive && c.Id < aliveThisYear.Length) aliveThisYear[c.Id] = true;
        }
        foreach (var w in sim.State.Wars) Track(sim, w, day);
        foreach (var w in sim.State.Diplomacy.Suspended) if (w.TruceUntil > day) Track(sim, w, day);
        MarkWars(sim);
        bool ended = false;
        foreach (var rec in active) if (rec.LastSeen != day) { ended = true; break; }
        if (!ended) return;
        // A peace moves land: look for owner changes while the ended wars are still in the active list.
        ScanOwners(sim);
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var rec = active[i];
            if (rec.LastSeen == day) continue;
            rec.End = day;
            var countries = sim.State.Countries;
            rec.Absorbed = !countries[rec.Attacker].Alive || !countries[rec.Defender].Alive;
            var truce = sim.TruceBetween(rec.Attacker, rec.Defender);
            if (truce != null) rec.TruceYears = (truce.Until - day) / 365.0;
            active.RemoveAt(i);
        }
    }

    /// <summary>True when <paramref name="rebel"/> is a rising against <paramref name="crown"/> that has not won its independence.</summary>
    static bool Undecided(Simulation sim, int rebel, int crown)
    {
        var realms = sim.State.Realm.Countries;
        if (rebel < 0 || rebel >= realms.Count) return false;
        var cr = realms[rebel];
        return cr.RebelFrom == crown && cr.RebelOutcome != 2;
    }

    /// <summary>Risings that have won since the last look: the land they hold has left its crown.</summary>
    void CountIndependence(Simulation sim)
    {
        var realms = sim.State.Realm.Countries;
        for (int c = startAlive.Length; c < sim.State.Countries.Count && c < realms.Count; c++)
        {
            if (wonCounted.Contains(c)) continue;
            var cr = realms[c];
            if (cr.RebelFrom < 0 || cr.RebelOutcome != 2) continue;
            wonCounted.Add(c);
            int took = 0, left = 0;
            for (int p = 0; p < sim.State.Provinces.Length; p++)
            {
                if (sim.Map.Provinces[p].Sea) continue;
                int o = sim.State.Provinces[p].Owner;
                if (o == c) took++; else if (o == cr.RebelFrom) left++;
            }
            ownerChanges += took;
            independenceChanges += took;
            wonLands.Add(took);
            wonShares.Add(took + left > 0 ? (double)took / (took + left) : 1);
        }
    }
    readonly HashSet<int> wonCounted = new();
    /// <summary>For each rising that won: the land provinces it left with, and that as a share of the realm it left.</summary>
    readonly List<double> wonLands = new(), wonShares = new();

    /// <summary>
    /// Land changing owner since the last scan (on the day a war ends and monthly), attributed to a running war
    /// between the old and the new owner.
    /// </summary>
    void ScanOwners(Simulation sim)
    {
        CountIndependence(sim);
        if (sim.OwnershipVersion == ownershipVersion) return;
        ownershipVersion = sim.OwnershipVersion;
        var provinces = sim.State.Provinces;
        for (int p = 0; p < owners.Length; p++)
        {
            int now = provinces[p].Owner, was = owners[p];
            if (now == was) continue;
            owners[p] = now;
            if (sim.Map.Provinces[p].Sea) continue;
            // Land passing between a rising and its own crown before the rising has won is not a border moving (the
            // rising begins, is crushed, or comes back on terms): it is counted once, when independence is won.
            if (Undecided(sim, was, now) || Undecided(sim, now, was)) { risingChanges++; continue; }
            ownerChanges++;
            bool inWar = false;
            foreach (var rec in active)
                if ((rec.Attacker == was && rec.Defender == now) || (rec.Attacker == now && rec.Defender == was)) { rec.Transfers++; inWar = true; break; }
            if (!inWar)
            {
                // Not between the two leaders of a running war: an ally's gain, a lord going over, a realm that ends.
                bool bornInRun = (was >= startAlive.Length || was < 0) || (now >= startAlive.Length || now < 0);
                if (bornInRun) changesWithNewRealm++; else changesOutsideWar++;
            }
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
            // The list changed part-way: the snapshot men up to i are already current; compare the rest the slow way.
            for (int k = i; k < snapCount; k++) Compare(k, section, ref lost);
        }
        else
            for (int k = 0; k < snapCount; k++) Compare(k, section, ref lost);
        // Armies that appeared in this section: men split off an army (or raised) are not a loss, so their men offset
        // what the others lost here (a split moves men from one army to a new one).
        known.Clear();
        for (int k = 0; k < snapCount; k++) known.Add(snap[k]);
        double gained = 0;
        foreach (var a in armies) if (!known.Contains(a)) gained += Math.Max(0, a.Men);
        // What remains of a split is rounding (1e-13 men), not a loss.
        lost -= gained;
        if (lost < 1e-6 * Math.Max(1, gained)) lost = 0;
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
        ScanOwners(sim);
        months++;
        var st = sim.State;
        foreach (var w in st.Diplomacy.Suspended) if (w.TruceUntil > st.Day) truceMonths++;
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
        }
        foreach (var c in st.Countries)
        {
            if (!c.Alive) continue;
            countryMonths++;
            yearAlive++;
            monthsAlive[c.Id]++;
            bool atWar = sim.AtWarAny(c.Id);
            if (atWar || InDisputeTruce(sim, c.Id))
            {
                atWarMonths++;
                yearAtWar++;
            }
            if (atWar)
            {
                menWar += menBy[c.Id];
                popWar += popBy[c.Id];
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

    static double Median(List<double> v)
    {
        if (v.Count == 0) return double.NaN;
        v.Sort();
        return v.Count % 2 == 1 ? v[v.Count / 2] : (v[v.Count / 2 - 1] + v[v.Count / 2]) / 2;
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        int end = sim.State.Day;
        double years = (end - startDay) / 365.0;
        double countryDecades = countryMonths / 120.0;
        // The year in progress counts if at least half of it has run.
        if (new Date(end).DayOfYear >= 182) CloseYear();

        // Wars begun in the run: entries per country by class, length in calendar years, season, outcome.
        // Wars between realms only: risings of lords are the realm system's and are counted in its own rows.
        var begun = wars.Values.Where(w => !w.BeforeRun && !w.Rising).OrderBy(w => w.Id).ToList();
        int risings = wars.Values.Count(w => !w.BeforeRun && w.Rising);
        var entries = new int[major.Length];
        foreach (var w in begun)
            foreach (int x in w.Parties)
                if (x >= 0 && x < entries.Length) entries[x]++;
        double DecadesOf(bool isMajor) => Enumerable.Range(0, Math.Min(major.Length, monthsAlive.Length)).Where(c => major[c] == isMajor).Sum(c => monthsAlive[c]) / 120.0;
        int EntriesOf(bool isMajor) => Enumerable.Range(0, major.Length).Where(c => major[c] == isMajor).Sum(c => entries[c]);
        double majorDecades = DecadesOf(true), minorDecades = DecadesOf(false);
        int parties = begun.Sum(w => w.Parties.Count);
        r.Set("war.wars_per_country_decade", countryDecades > 0 ? (double)parties / countryDecades : null,
            $"{begun.Count} wars begun, {parties} countries entering them (allies included), over {countryDecades:F0} country-decades");
        r.Set("war.wars_per_decade_major", majorDecades > 0 ? EntriesOf(true) / majorDecades : null,
            $"{EntriesOf(true)} wars entered by the {majors} largest countries (by population at the start) over {majorDecades:F0} country-decades");
        r.Set("war.wars_per_decade_minor", minorDecades > 0 ? EntriesOf(false) / minorDecades : null,
            $"{EntriesOf(false)} wars entered by the other {major.Length - majors} over {minorDecades:F0} country-decades");
        double YearShare(bool isMajor, out int alive)
        {
            int at = 0;
            alive = 0;
            for (int c = 0; c < major.Length; c++) if (major[c] == isMajor) { at += yearsAtWar[c]; alive += yearsAlive[c]; }
            return Ratio(at, alive);
        }
        r.Set("war.at_war_share_major", YearShare(true, out int ma), $"calendar years with any war / years alive, majors ({ma} country-years)");
        r.Set("war.at_war_share_minor", YearShare(false, out int mi), $"calendar years with any war / years alive, minors ({mi} country-years)");
        r.Set("war.at_war_share", Ratio(atWarMonths, countryMonths), "country-months at war (or under a truce inside a war) / country-months alive");

        // Length in calendar years (end year − start year), for wars begun at least ten years before the end, so a war
        // still going counts in "10+" rather than being dropped.
        int cutoff = end - 10 * 365;
        var lengths = new List<double>();
        var buckets = new int[5];
        foreach (var w in begun)
        {
            if (w.Start > cutoff) continue;
            int len = new Date(w.End >= 0 ? w.End : end).Year - new Date(w.Start).Year;
            lengths.Add(len);
            buckets[len == 0 ? 0 : len == 1 ? 1 : len <= 4 ? 2 : len <= 9 ? 3 : 4]++;
        }
        string[] names = { "0", "1", "2_4", "5_9", "10plus" };
        for (int b = 0; b < 5; b++)
            r.Set($"war.length_share.{names[b]}", lengths.Count > 0 ? (double)buckets[b] / lengths.Count : null,
                $"of {lengths.Count} wars begun by {new Date(cutoff).Year}");
        r.Set("war.mean_war_years", lengths.Count > 0 ? lengths.Average() : null,
            $"end year − start year of {lengths.Count} wars begun by {new Date(cutoff).Year} (those still going count to the end); median {Median(new List<double>(lengths)):F0}");
        r.Set("war.median_war_years", lengths.Count > 0 ? Median(lengths) : null, "end year − start year");
        r.Set("war.mean_war_days", begun.Count(w => w.End >= 0) is int ended && ended > 0 ? begun.Where(w => w.End >= 0).Average(w => (w.End - w.Start) / 365.0) : null,
            "mean length in years of the wars begun and ended in the run (days / 365)");

        // Season of the declaration (months counted from the start of the attacker's own year: south of the
        // equator April–September is autumn and winter).
        int warm = begun.Count(w =>
        {
            int m = new Date(w.Start).Month;
            if (w.SouthernStart) m = (m + 5) % 12 + 1;
            return m is >= 4 and <= 9;
        });
        r.Set("war.start_apr_sep", begun.Count > 0 ? (double)warm / begun.Count : null, $"{warm} of {begun.Count} wars begun April–September (seasons turned round south of the equator)");

        var ended2 = begun.Where(w => w.End >= 0).ToList();
        int noChange = ended2.Count(w => w.Transfers == 0 && !w.Absorbed);
        r.Set("war.no_territory_change", ended2.Count > 0 ? (double)noChange / ended2.Count : null,
            $"{noChange} of {ended2.Count} ended wars with no land changing hands between the two and neither absorbed");
        var withTransfer = ended2.Where(w => w.Transfers > 0).ToList();
        r.Set("war.provinces_per_transfer", withTransfer.Count > 0 ? withTransfer.Average(w => w.Transfers) : null,
            $"mean land provinces changing hands in the {withTransfer.Count} wars with a transfer");
        int absorbed = ended2.Count(w => w.Absorbed);
        r.Set("war.absorbed_share", ended2.Count > 0 ? (double)absorbed / ended2.Count : null, $"{absorbed} of {ended2.Count} ended wars ended with a party annexed");
        var truces = ended2.Where(w => !double.IsNaN(w.TruceYears)).Select(w => w.TruceYears).ToList();
        r.Set("war.truce_years", truces.Count > 0 ? truces.Average() : null, $"mean term of the truces of {truces.Count} peace treaties");
        // Payments and breaches from the diplomacy system's record of each peace.
        var peaces = sim.State.Diplomacy.History.Where(h => h.Start >= startDay && h.Outcome is not (WarResult.Ended or WarResult.Lapsed)).ToList();
        int paid = peaces.Count(h => h.Paid);
        r.Set("war.peace_payment_share", peaces.Count > 0 ? (double)paid / peaces.Count : null,
            $"{paid} of {peaces.Count} peaces with gold or tribute ({peaces.Count(h => h.Gold > 0)} gold, {peaces.Count(h => h.TributeYears > 0)} tribute, {peaces.Count(h => h.Homage)} homage)");
        var ds = sim.State.Diplomacy.Stats;
        int broken = ds.WarTrucesBroken - trucesBrokenAtStart;
        r.Set("war.truce_breach_rate", truceMonths > 0 ? broken / (truceMonths / 12) : null,
            $"{broken} truces inside wars broken in {truceMonths / 12:F0} truce-years ({ds.WarTruces} truces, {ds.WarTrucesRenewed} renewals, {ds.WarsResumed} resumed at expiry, {ds.DisputesLapsed} lapsed)");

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
            r.Set($"war.men_lost_per_year.{section}", years > 0 ? v / years : null, "men lost from armies in this tick section (net of armies split off)");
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
            $"{ownerChanges} changes of owner of {landProvinces} land provinces ({independenceChanges} left with a rising that won, {changesWithNewRealm} more to or from a realm born in the run, {changesOutsideWar} between older realms not leading a war against each other); {risingChanges} more passed between a rising and its crown before the rising was decided");
        // Only realms that existed at the start: a rising that wins its independence is a new realm, not a survivor.
        int aliveEnd = 0;
        for (int c = 0; c < startAlive.Length && c < sim.State.Countries.Count; c++) if (startAlive[c] && sim.State.Countries[c].Alive) aliveEnd++;
        int aliveNow = sim.State.Countries.Count(c => c.Alive);
        wonLands.Sort(); wonShares.Sort();
        r.Set("war.independence_land_share", wonShares.Count > 0 ? wonShares[wonShares.Count / 2] : null,
            wonLands.Count > 0 ? $"{wonLands.Count} risings won: they left with a median of {wonLands[wonLands.Count / 2]:F0} land provinces (mean {wonLands.Average():F1}, largest {wonLands[^1]:F0}); {wonShares.Count(x => x >= 0.5)} took half or more of the realm they left" : "no rising won");
        r.Set("war.realms_born", aliveStart > 0 && years > 0 ? 100.0 * (aliveNow - aliveEnd) / aliveStart * (100 / years) : null,
            $"{aliveNow - aliveEnd} realms alive at the end that did not exist at the start (of {sim.State.Countries.Count - startAlive.Length} born in the run); {risings} risings of lords");
        r.Set("war.countries_alive_end", Ratio(aliveEnd, aliveStart), $"{aliveEnd} of {aliveStart} alive at the end");
        r.Set("war.countries_survival_century", aliveStart > 0 && years > 0 ? Math.Pow((double)aliveEnd / aliveStart, 100 / years) : null,
            $"{aliveEnd} of {aliveStart} alive after {years:F0} years, scaled to a century");
        CountProvinces(sim);
        int largest = provincesBy.Length > 0 ? provincesBy.Max() : 0;
        r.Set("war.largest_share", Ratio(largest, landProvinces), $"{largest} of {landProvinces} land provinces at the end ({largestStart} at the start)");
        r.Set("war.largest_growth", Ratio(largest, largestStart), "largest realm at the end / largest at the start");
    }
}
