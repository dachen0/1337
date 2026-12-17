using Sim.State;

namespace Sim;

/// <summary>
/// Relations between countries: opinion with named reasons, threat from growing neighbours, claims (lost land,
/// shared culture, dynastic descent), alliances and guarantees, homage and tribute, calls to arms and how a ruler
/// weighs them, trust and standing. Everything here is computed from the state on demand; the caches below are
/// keyed by the day (or by ownership changes) so they never change the outcome of a save and load.
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ reputation

    /// <summary>0..100: how far other rulers trust the country's word.</summary>
    /// <summary>
    /// Can the crown pay for a war (or more of one)? The one money test that war and peace decisions use: the AI's
    /// choice of war, its weariness, allies' answers to calls and the will to make peace. Crown finance decides:
    /// not when it lives on forced loans, owes arrears, or has no lender and less than a month's expenses in hand.
    /// </summary>
    public bool CanAffordWar(int c) => c >= 0 && c < State.Countries.Count && !InFinancialStraits(c);

    public double Trust(int c) => c >= 0 && c < Dip.Countries.Count ? Dip.Countries[c].Trust : D.TrustBase;

    /// <summary>-100..100: standing from wars won and lost, just and unjust. Other systems (lords' loyalty) may read it.</summary>
    public double Standing(int c) => c >= 0 && c < Dip.Countries.Count ? Dip.Countries[c].Standing : 0;

    CountryDiplomacy Rep(int c)
    {
        while (Dip.Countries.Count <= c) Dip.Countries.Add(new CountryDiplomacy { Trust = D.TrustBase });
        return Dip.Countries[c];
    }

    void AddTrust(int c, double v) { var r = Rep(c); r.Trust = Math.Clamp(r.Trust + v, 0, 100); }
    void AddStanding(int c, double v) { var r = Rep(c); r.Standing = Math.Clamp(r.Standing + v, -100, 100); }

    // ------------------------------------------------------------------ grievances

    List<int>[] grievIndex = Array.Empty<List<int>>();
    bool grievDirty = true;

    double GrievanceNow(Grievance g)
    {
        double age = (State.Day - g.Day) / (365.0 * Math.Max(1, g.Years));
        return age >= 1 ? 0 : g.Value * (1 - age);
    }

    IReadOnlyList<int> GrievancesFrom(int c)
    {
        if (grievDirty || grievIndex.Length != State.Countries.Count)
        {
            grievIndex = new List<int>[State.Countries.Count];
            for (int i = 0; i < grievIndex.Length; i++) grievIndex[i] = new List<int>();
            for (int i = 0; i < Dip.Grievances.Count; i++)
            {
                int f = Dip.Grievances[i].From;
                if (f >= 0 && f < grievIndex.Length) grievIndex[f].Add(i);
            }
            grievDirty = false;
        }
        return c >= 0 && c < grievIndex.Length ? grievIndex[c] : Array.Empty<int>();
    }

    /// <summary>Remembers a deed. A second deed of the same kind adds to what is left of the first and starts the clock again.</summary>
    void AddGrievance(int from, int against, GrievanceKind kind, double value, int years)
    {
        if (from < 0 || against < 0 || from == against) return;
        foreach (int i in GrievancesFrom(from))
        {
            var g = Dip.Grievances[i];
            if (g.Against != against || g.Kind != kind) continue;
            g.Value = Math.Clamp(GrievanceNow(g) + value, -100, 100);
            g.Day = State.Day;
            g.Years = Math.Max(g.Years, years);
            return;
        }
        Dip.Grievances.Add(new Grievance { From = from, Against = against, Kind = kind, Value = value, Day = State.Day, Years = years });
        grievDirty = true;
    }

    double GrievanceValue(int from, int against, GrievanceKind kind)
    {
        foreach (int i in GrievancesFrom(from))
        {
            var g = Dip.Grievances[i];
            if (g.Against == against && g.Kind == kind) return GrievanceNow(g);
        }
        return 0;
    }

    static string GrievanceLabel(GrievanceKind k) => k switch
    {
        GrievanceKind.War => "Fought a war against us",
        GrievanceKind.TookLand => "Took our land",
        GrievanceKind.BrokeTruceWithUs => "Broke a truce with us",
        GrievanceKind.BrokeTruce => "Broke a truce",
        GrievanceKind.RefusedCall => "Refused our call to arms",
        GrievanceKind.AnsweredCall => "Came to our aid",
        GrievanceKind.UnjustWarOnUs => "Attacked us without just cause",
        GrievanceKind.Aggression => "Attacked a neighbour without just cause",
        GrievanceKind.Deserted => "Made a separate peace and left us",
        GrievanceKind.Humbled => "Humbled us",
        GrievanceKind.BrokeAlliance => "Broke off our alliance",
        GrievanceKind.RenouncedHomage => "Renounced the homage owed to us",
        GrievanceKind.UnpaidTribute => "Failed to pay tribute",
        GrievanceKind.Rebuffed => "Turned down our proposal",
        GrievanceKind.BrokePayment => "Broke its promise to pay us",
        _ => k.ToString(),
    };

    // ------------------------------------------------------------------ cached geography and power

    int[] borderCount = Array.Empty<int>();
    List<int>[] neighbourList = Array.Empty<List<int>>();
    int neighbourVersion = -1, neighbourN;
    /// <summary>The cells of <see cref="borderCount"/> set by the last rebuild, so the next one clears only those.</summary>
    readonly List<int> borderCells = new();

    void EnsureNeighbours()
    {
        int n = State.Countries.Count;
        if (neighbourVersion == OwnerVersion && neighbourN == n) return;
        // The n × n matrix is kept and only its set cells cleared (on the globe it is 9 MB, and rebuilt at every change of
        // owner); the neighbour lists come from the set cells, sorted, as the scan of every pair gave them.
        if (borderCount.Length != n * n) { borderCount = new int[n * n]; borderCells.Clear(); }
        foreach (int cell in borderCells) borderCount[cell] = 0;
        borderCells.Clear();
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            int o = State.Provinces[p].Owner;
            if (o < 0) continue;
            foreach (int q in Map.Provinces[p].Neighbors)
            {
                if (Map.Provinces[q].Sea) continue;
                int o2 = State.Provinces[q].Owner;
                if (o2 >= 0 && o2 != o && borderCount[o * n + o2]++ == 0) borderCells.Add(o * n + o2);
            }
        }
        // New lists each time, as before: a caller may still hold (and be walking) last version's list.
        neighbourList = new List<int>[n];
        for (int a = 0; a < n; a++) neighbourList[a] = new List<int>();
        foreach (int cell in borderCells) neighbourList[cell / n].Add(cell % n);
        foreach (var l in neighbourList) l.Sort();
        secondList = new List<int>?[n];
        neighbourVersion = OwnerVersion;
        neighbourN = n;
    }

    /// <summary>Countries sharing a land border with this one, in id order (cached).</summary>
    public IReadOnlyList<int> Neighbours(int c)
    {
        EnsureNeighbours();
        return neighbourList[c];
    }

    /// <summary>Number of province-to-province contacts along the border of a with b.</summary>
    public int BorderLength(int a, int b)
    {
        EnsureNeighbours();
        return a >= 0 && b >= 0 ? borderCount[a * neighbourN + b] : 0;
    }

    public bool AreNeighbours(int a, int b) => BorderLength(a, b) > 0;

    List<int>?[] secondList = Array.Empty<List<int>?>();

    /// <summary>Neighbours of neighbours that are not themselves neighbours, in id order (cached).</summary>
    public IReadOnlyList<int> SecondNeighbours(int c)
    {
        EnsureNeighbours();
        if (secondList[c] is { } cached) return cached;
        var set = new SortedSet<int>();
        foreach (int n in Neighbours(c))
            foreach (int m in Neighbours(n))
                if (m != c && !AreNeighbours(c, m)) set.Add(m);
        return secondList[c] = set.ToList();
    }

    double[] strengthCache = Array.Empty<double>();
    double[] valueCache = Array.Empty<double>();
    int powerDay = -1;

    void EnsurePower()
    {
        int n = State.Countries.Count;
        if (powerDay == State.Day && strengthCache.Length == n) return;
        if (strengthCache.Length != n) { strengthCache = new double[n]; valueCache = new double[n]; }
        Array.Fill(strengthCache, double.NaN); // armies by source: FieldStrength (Musters.cs), on first use each day
        Array.Fill(valueCache, double.NaN);
        if (!ArmiesOn) // off: men under arms by morale and half the manpower in reserve
        {
            Array.Clear(strengthCache);
            foreach (var a in State.Armies)
                strengthCache[a.Owner] += a.Men * (0.5 + 0.5 * Math.Min(1, a.Morale / Math.Max(0.1, MaxMorale(a))));
            for (int c = 0; c < n; c++)
                if (State.Countries[c].Alive) strengthCache[c] += State.Countries[c].Manpower * 0.5;
        }
        powerDay = State.Day;
    }

    /// <summary>Military strength: the men each source can put in the field and keep there (<see cref="FieldStrength"/>).</summary>
    public double Strength(int c)
    {
        EnsurePower();
        if (c < 0 || c >= strengthCache.Length) return 0;
        if (double.IsNaN(strengthCache[c])) strengthCache[c] = FieldStrength(c);
        return strengthCache[c];
    }

    /// <summary>Value of the realm's land (its population), cached for the day.</summary>
    public double RealmValue(int c)
    {
        EnsurePower();
        if (c < 0 || c >= valueCache.Length || !State.Countries[c].Alive) return 0;
        if (double.IsNaN(valueCache[c])) valueCache[c] = CountryValue(c);
        return valueCache[c];
    }

    /// <summary>
    /// Fills the day's <see cref="RealmValue"/> of every living realm not yet asked today, in parallel: each is what
    /// the first call would compute now (the realm's own provinces, read only), so a later call returns the same.
    /// </summary>
    internal void FillRealmValues()
    {
        EnsurePower();
        EnsureOwned();
        var cache = valueCache;
        ParallelFor(State.Countries.Count, c =>
        {
            if (State.Countries[c].Alive && double.IsNaN(cache[c])) cache[c] = CountryValue(c);
        });
    }

    int[] conquestCount = Array.Empty<int>();
    int[] unjustCount = Array.Empty<int>();
    List<int>[] lostClaims = Array.Empty<List<int>>();
    /// <summary>Provinces each country holds a recorded claim on (ProvinceClaims.cs): claims without a transfer.</summary>
    List<int>[] recordedClaims = Array.Empty<List<int>>();
    int conquestDay = -1;

    void EnsureHistory()
    {
        int n = State.Countries.Count;
        if (conquestDay == State.Day && conquestCount.Length == n) return;
        conquestCount = new int[n];
        unjustCount = new int[n];
        lostClaims = new List<int>[n];
        recordedClaims = new List<int>[n];
        for (int i = 0; i < n; i++) { lostClaims[i] = new List<int>(); recordedClaims[i] = new List<int>(); }
        int threatFrom = State.Day - D.ThreatYears * 365, claimFrom = State.Day - D.LostClaimYears * 365;
        // Cessions are actual transfers only: a gain for the receiver, a claim on lost land for the giver.
        foreach (var c in Dip.Cessions)
        {
            if (c.Day >= threatFrom && c.To < n) conquestCount[c.To]++;
            if (c.Day >= claimFrom && c.From < n && !lostClaims[c.From].Contains(c.Province)) lostClaims[c.From].Add(c.Province);
        }
        FillRecordedClaims(recordedClaims, claimFrom);
        int unjustFrom = State.Day - 20 * 365;
        foreach (var r in Dip.History)
            if (!r.Justified && r.Start >= unjustFrom && r.Attacker >= 0 && r.Attacker < n && !IsRising(r.Aim)) unjustCount[r.Attacker]++;
        foreach (var w in State.Wars)
            if (!w.Justified && w.StartDay >= unjustFrom && w.Attacker >= 0 && w.Attacker < n && !IsRising(w.Aim)) unjustCount[w.Attacker]++;
        conquestDay = State.Day;
    }

    /// <summary>Provinces the country gained in peace treaties within the last <see cref="Defines.ThreatYears"/> years.</summary>
    public int RecentConquests(int c) { EnsureHistory(); return c >= 0 && c < conquestCount.Length ? conquestCount[c] : 0; }

    /// <summary>Wars the country started without a just cause in the last 20 years.</summary>
    public int RecentUnjustWars(int c) { EnsureHistory(); return c >= 0 && c < unjustCount.Length ? unjustCount[c] : 0; }

    // ------------------------------------------------------------------ threat

    /// <summary>
    /// How threatening c looks to a: a larger realm next door, and above all one that has been growing by conquest
    /// or making unjust wars. Neighbours of neighbours count half. Allies, overlords and subjects are no threat.
    /// </summary>
    public double Threat(int a, int c, Breakdown? b = null)
    {
        if (a == c || a < 0 || c < 0 || !State.Countries[c].Alive || !State.Countries[a].Alive) return 0;
        if (Allied(a, c) || OverlordOf(a) == c || OverlordOf(c) == a) return 0;
        double reach;
        if (AreNeighbours(a, c)) reach = 1;
        else
        {
            reach = 0;
            foreach (int n in Neighbours(a)) if (AreNeighbours(n, c)) { reach = 0.5; break; }
            if (reach == 0) return 0;
        }
        double ratio = RealmValue(c) / Math.Max(1, RealmValue(a));
        double power = ratio > 1.5 ? Math.Min(20, 10 * Math.Log2(ratio / 1.5)) : 0;
        // Court step 4 (CourtStep4.cs): with the bargain read, only realms with a stake in a transfer count it.
        double growth = ReadBargainOn ? StakeGrowth(a, c, b) : Math.Min(30, 3 * RecentConquests(c));
        double unjust = Math.Min(15, 5 * RecentUnjustWars(c));
        if (b != null)
        {
            if (power > 0) b.Add($"Realm {ratio:F1} times our size", power * reach);
            if (growth > 0) b.Add(ReadBargainOn ? $"Took land in which we have a stake ({growth / 3:F0} provinces in {D.ThreatYears} years)" : $"Took {RecentConquests(c)} provinces in {D.ThreatYears} years", growth * reach);
            if (unjust > 0) b.Add($"{RecentUnjustWars(c)} unjust wars in 20 years", unjust * reach);
            if (reach < 1 && power + growth + unjust > 0) b.Note("Not a neighbour: counts half");
        }
        return (power + growth + unjust) * reach;
    }

    List<(int Country, double Threat)>[] fearIndex = Array.Empty<List<(int, double)>>();
    List<Fear>? fearSource;

    /// <summary>
    /// The month's threat assessment: for every country, the neighbours and their neighbours that threaten it.
    /// Run on the first of the month (and at the start of a game); kept in the state.
    /// </summary>
    internal void AssessThreats()
    {
        var fears = new List<Fear>();
        var cand = new SortedSet<int>();
        foreach (var c in State.Countries)
        {
            if (!c.Alive) continue;
            cand.Clear();
            foreach (int x in Neighbours(c.Id)) cand.Add(x);
            foreach (int x in SecondNeighbours(c.Id)) cand.Add(x);
            foreach (int x in cand)
            {
                double t = Threat(c.Id, x);
                if (t > 0) fears.Add(new Fear { From = c.Id, Of = x, Value = Math.Round(t, 3) });
            }
        }
        Dip.Fears = fears;
    }

    /// <summary>Countries that threaten c (threat above zero) in id order, from this month's assessment.</summary>
    public IReadOnlyList<(int Country, double Threat)> Threats(int c)
    {
        int n = State.Countries.Count;
        if (!ReferenceEquals(fearSource, Dip.Fears) || fearIndex.Length != n)
        {
            fearIndex = new List<(int, double)>[n];
            for (int i = 0; i < n; i++) fearIndex[i] = new List<(int, double)>();
            foreach (var f in Dip.Fears)
                if (f.From < n && f.Of < n && State.Countries[f.Of].Alive) fearIndex[f.From].Add((f.Of, f.Value));
            fearSource = Dip.Fears;
        }
        return c >= 0 && c < n ? fearIndex[c] : Array.Empty<(int, double)>();
    }

    double ThreatFromList(int a, int x)
    {
        foreach (var (c, t) in Threats(a)) if (c == x) return t;
        return 0;
    }

    /// <summary>The strongest threat a and b share (the seed of a coalition): (country, value) or (-1, 0).</summary>
    public (int Country, double Value) CommonThreat(int a, int b)
    {
        int best = -1; double bestV = 0;
        foreach (var (x, t) in Threats(a))
        {
            if (x == b) continue;
            double v = Math.Min(t, ThreatFromList(b, x));
            if (v > bestV) { bestV = v; best = x; }
        }
        return (best, bestV);
    }

    // ------------------------------------------------------------------ dynastic ties and claims

    /// <summary>Family ties between the two rulers, with a label for each (opinion and claims).</summary>
    public double DynasticTies(int a, int b, Breakdown? bd = null)
    {
        var ra = RulerOf(a);
        var rb = RulerOf(b);
        if (ra == null || rb == null) return 0;
        double v = 0;
        var sa = Ch(ra.Spouse);
        var sb = Ch(rb.Spouse);
        if ((sa != null && sa.Alive && sa.House >= 0 && sa.House == rb.House) || (sb != null && sb.Alive && sb.House >= 0 && sb.House == ra.House))
        {
            v += 15; bd?.Add("Our ruler married into their house", 15);
        }
        if (CloseKin(ra, rb)) { v += 15; bd?.Add("Our rulers are close kin", 15); }
        else if (ra.House >= 0 && ra.House == rb.House) { v += 10; bd?.Add("Same ruling house", 10); }
        else if (DescendsFrom(ra, rb.House) || DescendsFrom(rb, ra.House)) { v += 8; bd?.Add("Related through a mother or grandmother", 8); }
        bool childMarried = false;
        foreach (int id in ra.Children)
        {
            var ch = Ch(id);
            var sp = ch != null && ch.Alive ? Ch(ch.Spouse) : null;
            if (sp != null && sp.House >= 0 && sp.House == rb.House) { childMarried = true; break; }
        }
        if (!childMarried)
            foreach (int id in rb.Children)
            {
                var ch = Ch(id);
                var sp = ch != null && ch.Alive ? Ch(ch.Spouse) : null;
                if (sp != null && sp.House >= 0 && sp.House == ra.House) { childMarried = true; break; }
            }
        if (childMarried) { v += 10; bd?.Add("Our children are married", 10); }
        return Math.Min(25, v);
    }

    /// <summary>The character's mother or a grandmother was born into the house.</summary>
    bool DescendsFrom(Character c, int house)
    {
        if (house < 0) return false;
        var f = Ch(c.Father);
        var m = Ch(c.Mother);
        if (m != null && m.House == house && c.House != house) return true;
        if (f != null && Ch(f.Mother) is { } fm && fm.House == house && c.House != house) return true;
        if (m != null && Ch(m.Mother) is { } mm && mm.House == house && c.House != house) return true;
        if (m != null && Ch(m.Father) is { } mf && mf.House == house && c.House != house) return true;
        return false;
    }

    /// <summary>
    /// A claim to b's whole inheritance: a's ruler descends through a woman from b's ruling house, or belongs to the
    /// same house (a cadet line). Text explains it, or null if there is no claim.
    /// </summary>
    public string? DynasticClaim(int a, int b)
    {
        if (a == b) return null;
        // One notion of a claim to a crown: the succession system's (Claims.cs, ForeignClaim): the line under the
        // crown's law and the other rule, and recorded claims (deposed lines, lost contests, sworn heirs).
        if (SR.Enabled) return ForeignClaim(a, b);
        var ra = RulerOf(a);
        var rb = RulerOf(b);
        if (ra == null || rb == null || rb.House < 0) return null;
        if (ra.House == rb.House) return $"{NameOf(ra)} is of House {HouseName(rb.House)}, which rules {CountryName(b)}";
        if (DescendsFrom(ra, rb.House)) return $"{NameOf(ra)} descends from House {HouseName(rb.House)} through his mother's line";
        return null;
    }

    /// <summary>Does a have a claim on province p (lost land, shared culture, or a dynastic claim on its holder)?</summary>
    public bool Claims(int a, int p) => ClaimOn(a, p) != null;

    /// <summary>Did a lose p in a peace within <see cref="Defines.LostClaimYears"/> years (and not hold it now)?</summary>
    public bool LostClaim(int a, int p)
    {
        if (a < 0 || State.Provinces[p].Owner == a) return false;
        EnsureHistory();
        return a < lostClaims.Length && lostClaims[a].Contains(p);
    }

    /// <summary>The kind of a's claim on p, or null.</summary>
    public ClaimKind? ClaimOn(int a, int p)
    {
        int owner = State.Provinces[p].Owner;
        if (owner < 0 || owner == a || a < 0) return null;
        EnsureHistory();
        if (a < lostClaims.Length && lostClaims[a].Contains(p)) return ClaimKind.Lost;
        if (a < recordedClaims.Length && recordedClaims[a].Contains(p)) return ClaimKind.Recorded;
        if (CulturalClaim(a, p)) return ClaimKind.Cultural;
        if (DynasticClaim(a, owner) != null) return ClaimKind.Dynastic;
        return null;
    }

    List<int>?[] culturalCache = Array.Empty<List<int>?>();
    int culturalDay = -1;

    /// <summary>Provinces next to a's land, held by a realm of another culture, whose people share a's culture (cached for the day).</summary>
    public IReadOnlyList<int> CulturalClaims(int a)
    {
        int n = State.Countries.Count;
        if (culturalDay != State.Day || culturalCache.Length != n)
        {
            culturalCache = new List<int>?[n];
            culturalDay = State.Day;
        }
        if (culturalCache[a] is { } cached) return cached;
        var l = new List<int>();
        int culture = State.Countries[a].PrimaryCulture;
        foreach (int p in ProvincesOf(a))
            foreach (int q in Map.Provinces[p].Neighbors)
            {
                int o = State.Provinces[q].Owner;
                if (o < 0 || o == a || Map.Provinces[q].Sea || State.Countries[o].PrimaryCulture == culture || l.Contains(q)) continue;
                if (MajorityCulture(q) == culture) l.Add(q);
            }
        l.Sort();
        culturalCache[a] = l;
        return l;
    }

    bool CulturalClaim(int a, int p) => CulturalClaims(a).Contains(p);

    double[] cultureSums = Array.Empty<double>();

    /// <summary>The province's largest culture (as <see cref="MajorityOf"/>, without allocating).</summary>
    int MajorityCulture(int p)
    {
        var pops = State.Provinces[p].Pops;
        if (pops.Count == 0) return -1;
        if (pops.Count == 1) return pops[0].Culture;
        int n = Data.Cultures.All.Count;
        if (cultureSums.Length < n) cultureSums = new double[n];
        foreach (var g in pops) if (g.Culture >= 0 && g.Culture < n) cultureSums[g.Culture] += g.Size;
        int best = -1; double bestV = double.MinValue;
        foreach (var g in pops)
        {
            if (g.Culture < 0 || g.Culture >= n) continue;
            if (cultureSums[g.Culture] > bestV) { bestV = cultureSums[g.Culture]; best = g.Culture; }
        }
        foreach (var g in pops) if (g.Culture >= 0 && g.Culture < n) cultureSums[g.Culture] = 0;
        return best;
    }

    /// <summary>Provinces of b that a claims as lost land or by culture (not the dynastic claim to everything).</summary>
    public List<int> ClaimableProvinces(int a, int b)
    {
        var l = new List<int>();
        if (a == b) return l;
        EnsureHistory();
        foreach (int p in ProvincesOf(b))
            if ((a < lostClaims.Length && lostClaims[a].Contains(p)) || (a < recordedClaims.Length && recordedClaims[a].Contains(p)) || CulturalClaim(a, p)) l.Add(p);
        if (l.Count == 0 && DynasticClaim(a, b) != null)
            foreach (int p in ProvincesOf(b)) if (BordersCountry(p, a)) l.Add(p);
        return l;
    }

    /// <summary>
    /// Is a war of a on b with this aim just? Yes with a claim on every named province, a dynastic claim, land of ours
    /// they hold, or a fresh wrong done to us (a broken truce, renounced homage, unpaid tribute, an unjust attack).
    /// </summary>
    public bool IsJustified(int a, int b, WarAimKind aim, IReadOnlyList<int> provinces, Breakdown? why = null)
    {
        if (IsRising(aim)) { why?.Note(aim == WarAimKind.Independence ? "Rebels fighting for freedom" : "Lords rising against their own crown"); return true; }
        if (provinces.Count > 0 && provinces.All(p => Claims(a, p))) { why?.Note("We claim every province we name"); return true; }
        var dyn = DynasticClaim(a, b);
        if (dyn != null) { why?.Note($"Dynastic claim: {dyn}"); return true; }
        if (ClaimableProvinces(a, b).Count > 0 && aim != WarAimKind.Conquest) { why?.Note("They hold land we claim"); return true; }
        foreach (var k in new[] { GrievanceKind.BrokeTruceWithUs, GrievanceKind.RenouncedHomage, GrievanceKind.UnpaidTribute, GrievanceKind.UnjustWarOnUs, GrievanceKind.BrokePayment })
            if (GrievanceValue(a, b, k) <= -10) { why?.Note($"A wrong to avenge: {GrievanceLabel(k).ToLowerInvariant()}"); return true; }
        why?.Note("No claim and no wrong to avenge: an unjust war");
        return false;
    }

    void UnjustWar(int a, int b)
    {
        Dip.Stats.UnjustWars++;
        AddStanding(a, -D.UnjustWarStanding);
        AddGrievance(b, a, GrievanceKind.UnjustWarOnUs, -25, 20);
        foreach (int n in Neighbours(b).Concat(Neighbours(a)).Distinct().OrderBy(x => x).ToList())
            if (n != a && n != b) AddGrievance(n, a, GrievanceKind.Aggression, -10, 15);
    }

    void BreakTruce(int a, int b, Truce t, bool announce = true)
    {
        State.Truces.Remove(t);
        Dip.Stats.TrucesBroken++;
        PersonsTruceBroken(a, b); // persons (PersonsTies.cs): a promise broken to the other's loss
        AddTrust(a, -D.TruceBreakTrust);
        AddStanding(a, -D.TruceBreakStanding);
        AddGrievance(b, a, GrievanceKind.BrokeTruceWithUs, -50, 50);
        var witnesses = new SortedSet<int>(Neighbours(a));
        foreach (int n in Neighbours(b)) witnesses.Add(n);
        foreach (int n in AlliesOf(b)) witnesses.Add(n);
        foreach (int n in witnesses) if (n != a && n != b) AddGrievance(n, a, GrievanceKind.BrokeTruce, -15, 30);
        if (announce) Post(MessageKind.Major, $"{CountryName(a)} broke its truce with {CountryName(b)}. Every court will remember it.", a, b);
    }

    // ------------------------------------------------------------------ opinion

    /// <summary>Opinion of a towards b, -100..100, with every reason in the breakdown.</summary>
    public double Opinion(int a, int b, Breakdown? bd = null)
    {
        if (a == b || a < 0 || b < 0) return 0;
        var ca = State.Countries[a];
        var cb = State.Countries[b];
        double v = 0;
        void Add(string label, double x) { if (Math.Abs(x) < 0.5) return; v += x; bd?.Add(label, x); }

        Add(ca.Religion == cb.Religion ? "Same faith" : "Different faith", ca.Religion == cb.Religion ? 15 : -20);
        if (ca.PrimaryCulture == cb.PrimaryCulture) Add("Same culture", 10);
        int border = BorderLength(a, b);
        if (border > 0) Add("Border disputes", -Math.Min(15, 4 + border / 2.0));

        var al = AllianceBetween(a, b);
        if (al != null) Add(al.Kind == AllianceKind.Full ? "Allies" : "Defensive allies", al.Kind == AllianceKind.Full ? 30 : 25);
        if (GuaranteeBy(b, a) != null) Add("Guarantees our lands", 15);
        if (OverlordOf(a) == b) Add("Our overlord", -10);
        if (OverlordOf(b) == a) Add("Our subject", 10);
        if (AtWar(a, b)) Add("At war with us", -50);
        else if (DisputeBetween(a, b) is War dispute) Add($"The {dispute.Name} is unsettled", D.DisputeOpinion);
        else if (SameSide(a, b)) Add("Fighting beside us", 20);

        if (bd != null)
        {
            var ties = new Breakdown();
            double t = DynasticTies(a, b, ties);
            foreach (var l in ties.Lines) bd.Add(l.Label, l.Value);
            v += t;
            if (t < ties.Lines.Sum(l => l.Value) - 0.01) bd.Add("Family ties count at most", t - ties.Lines.Sum(l => l.Value));
        }
        else v += DynasticTies(a, b);

        Add("Their word (trust)", (Trust(b) - D.TrustBase) * 0.4);
        if (ClaimsHeldBy(a, b)) Add("They hold land we claim", -15);
        if (ClaimsHeldBy(b, a)) Add("They claim our land", -10);

        double threat = Threat(a, b);
        if (threat > 0) Add("They threaten us", -threat);
        var (x, common) = CommonThreat(a, b);
        // Court step 4: a common fear is counted once, where it is a reason (alliances, guarantees), not also through opinion.
        if (x >= 0 && !CommonFearOnce) Add($"Common fear of {CountryName(x)}", Math.Min(20, common * 0.5));

        double sum = 0;
        foreach (int i in GrievancesFrom(a))
        {
            var g = Dip.Grievances[i];
            if (g.Against != b) continue;
            double gv = GrievanceNow(g);
            if (Math.Abs(gv) < 0.5) continue;
            sum += gv;
            bd?.Add(GrievanceLabel(g.Kind), gv);
        }
        v += sum;
        return Math.Clamp(v, -100, 100);
    }

    /// <summary>Does b hold any province a claims as lost land or by culture?</summary>
    bool ClaimsHeldBy(int a, int b)
    {
        EnsureHistory();
        if (a < lostClaims.Length)
            foreach (int p in lostClaims[a]) if (State.Provinces[p].Owner == b) return true;
        if (a < recordedClaims.Length)
            foreach (int p in recordedClaims[a]) if (State.Provinces[p].Owner == b) return true;
        if (!AreNeighbours(a, b)) return false;
        foreach (int p in CulturalClaims(a)) if (State.Provinces[p].Owner == b) return true;
        return false;
    }

    // ------------------------------------------------------------------ alliances, guarantees, homage

    bool[] allyMatrix = Array.Empty<bool>();
    int[] overlordCache = Array.Empty<int>();
    int bondsDay = -1, bondsN;

    /// <summary>Alliance and homage lookups, rebuilt once a day and whenever a bond changes.</summary>
    void EnsureBonds()
    {
        int n = State.Countries.Count;
        if (bondsDay == State.Day && bondsN == n) return;
        if (allyMatrix.Length != n * n) allyMatrix = new bool[n * n];
        else Array.Clear(allyMatrix);
        foreach (var al in Dip.Alliances) { allyMatrix[al.A * n + al.B] = true; allyMatrix[al.B * n + al.A] = true; }
        if (overlordCache.Length != n) overlordCache = new int[n];
        Array.Fill(overlordCache, -1);
        foreach (var h in Dip.Homages) overlordCache[h.Subject] = h.Overlord;
        bondsDay = State.Day;
        bondsN = n;
    }

    void BondsChanged()
    {
        bondsDay = -1;
        DiplomacyVersion++;
    }

    public bool Allied(int a, int b)
    {
        if (a == b || a < 0 || b < 0) return false;
        EnsureBonds();
        return allyMatrix[a * bondsN + b];
    }

    public Alliance? AllianceBetween(int a, int b)
    {
        if (!Allied(a, b)) return null;
        int lo = Math.Min(a, b), hi = Math.Max(a, b);
        foreach (var al in Dip.Alliances) if (al.A == lo && al.B == hi) return al;
        return null;
    }

    /// <summary>The country's allies in order of the alliance list.</summary>
    public List<int> AlliesOf(int c)
    {
        var l = new List<int>();
        foreach (var al in Dip.Alliances)
            if (al.A == c) l.Add(al.B); else if (al.B == c) l.Add(al.A);
        return l;
    }

    public Guarantee? GuaranteeBy(int guarantor, int prot)
    {
        foreach (var g in Dip.Guarantees) if (g.Guarantor == guarantor && g.Protected == prot) return g;
        return null;
    }

    public List<int> GuarantorsOf(int c) => Dip.Guarantees.Where(g => g.Protected == c).Select(g => g.Guarantor).ToList();
    public List<int> GuaranteedBy(int c) => Dip.Guarantees.Where(g => g.Guarantor == c).Select(g => g.Protected).ToList();

    public int OverlordOf(int c)
    {
        if (c < 0) return -1;
        EnsureBonds();
        return c < overlordCache.Length ? overlordCache[c] : -1;
    }

    public List<int> SubjectsOf(int c) => Dip.Homages.Where(h => h.Overlord == c).Select(h => h.Subject).ToList();

    public List<TributeDue> TributesOf(int c) => Dip.Tributes.Where(t => t.Payer == c || t.Receiver == c).ToList();

    public string? CannotProposeAlliance(int a, int b, AllianceKind kind)
    {
        if (a == b || b < 0 || b >= State.Countries.Count || !State.Countries[b].Alive) return "No such country";
        var al = AllianceBetween(a, b);
        if (al != null && al.Kind == kind) return "Already allied";
        if (AtWar(a, b)) return "At war with them";
        if (OverlordOf(a) == b || OverlordOf(b) == a) return "Homage already binds us";
        return null;
    }

    /// <summary>How willing the receiver is to ally with the proposer; it agrees at <see cref="Defines.AllianceAcceptThreshold"/> or more.</summary>
    public double AllianceAcceptance(int receiver, int proposer, AllianceKind kind, Breakdown? b = null)
    {
        double v = 0;
        void Add(string label, double x) { if (Math.Abs(x) < 0.5) return; v += x; b?.Add(label, x); }
        Add("Opinion of them", Opinion(receiver, proposer) * 0.5);
        var (x, common) = CommonThreat(receiver, proposer);
        if (x >= 0) Add($"Common fear of {CountryName(x)}", Math.Min(30, common));
        double ratio = Strength(proposer) / Math.Max(500, Strength(receiver));
        Add("Their strength", Math.Clamp(8 * Math.Log2(Math.Max(0.01, ratio)), -15, 15));
        int count = AlliesOf(receiver).Count(o => o != proposer);
        if (count > 0) Add($"We have {count} all{(count == 1 ? "y" : "ies")} already", -12 * count);
        if (AtWarAny(proposer)) Add("They are at war", -20);
        if (!AreNeighbours(receiver, proposer))
        {
            bool near = Neighbours(receiver).Any(n => AreNeighbours(n, proposer));
            Add(near ? "Not a neighbour" : "Too far away", near ? -5 : -25);
        }
        Add("Their word (trust)", (Trust(proposer) - D.TrustBase) * 0.5);
        if (kind == AllianceKind.Full) Add("Bound to join their wars too", -15);
        if (RecentUnjustWars(proposer) > 0) Add("They make unjust wars", -8 * RecentUnjustWars(proposer));
        return v;
    }

    /// <summary>How willing a stronger country is to guarantee a smaller one's lands (accepted at the alliance threshold).</summary>
    public double GuaranteeAcceptance(int guarantor, int protege, Breakdown? b = null)
    {
        double v = 0;
        void Add(string label, double x) { if (Math.Abs(x) < 0.5) return; v += x; b?.Add(label, x); }
        Add("Opinion of them", Opinion(guarantor, protege) * 0.5);
        var (x, common) = CommonThreat(guarantor, protege);
        if (x >= 0) Add($"Common fear of {CountryName(x)}", Math.Min(30, common));
        double ratio = Strength(guarantor) / Math.Max(500, Strength(protege));
        Add(ratio >= 2 ? "We are far stronger" : "Hardly stronger than they", ratio >= 2 ? 5 : -20);
        int count = GuaranteedBy(guarantor).Count;
        if (count > 0) Add($"We guarantee {count} realm{(count == 1 ? "" : "s")} already", -12 * count);
        if (AtWarAny(protege)) Add("They are at war", -25);
        if (!AreNeighbours(guarantor, protege)) Add("Not a neighbour", -15);
        return v;
    }

    internal void FormAlliance(int a, int b, AllianceKind kind)
    {
        var old = AllianceBetween(a, b);
        if (old != null) Dip.Alliances.Remove(old);
        int lo = Math.Min(a, b), hi = Math.Max(a, b);
        Dip.Alliances.Add(new Alliance
        {
            A = lo, B = hi, Kind = kind, Since = State.Day,
            RulerA = State.Countries[lo].Ruler, RulerB = State.Countries[hi].Ruler,
        });
        Dip.Stats.AlliancesFormed++;
        BondsChanged();
        Post(MessageKind.Info, $"{CountryName(a)} and {CountryName(b)} made a{(kind == AllianceKind.Full ? "n" : " defensive")} alliance.", a, b);
    }

    void BreakAlliance(int a, int b)
    {
        var al = AllianceBetween(a, b);
        if (al == null) return;
        Dip.Alliances.Remove(al);
        Dip.Stats.AlliancesBroken++;
        AddTrust(a, -D.BreakAllianceTrust);
        AddGrievance(b, a, GrievanceKind.BrokeAlliance, -20, 15);
        BondsChanged();
        Post(MessageKind.Bad, $"{CountryName(a)} broke off its alliance with {CountryName(b)}.", a, b);
    }

    internal void SwearHomage(int overlord, int subject)
    {
        Dip.Homages.RemoveAll(h => h.Subject == subject);
        Dip.Homages.Add(new Homage { Overlord = overlord, Subject = subject, Since = State.Day });
        Dip.Alliances.RemoveAll(al => al.A == subject || al.B == subject);
        Dip.Guarantees.RemoveAll(g => g.Guarantor == subject);
        Dip.Stats.HomagesSworn++;
        BondsChanged();
        if (RealmTiesOn) TieSworn(overlord, subject); // ties (Ties.cs): the service tie
        Post(MessageKind.Major, $"The ruler of {CountryName(subject)} did homage to the ruler of {CountryName(overlord)}.", subject, overlord);
    }

    void EndHomage(int overlord, int subject)
    {
        if (Dip.Homages.RemoveAll(h => h.Overlord == overlord && h.Subject == subject) > 0) BondsChanged();
        if (RealmTiesOn) TieHomageEnded(overlord, subject); // ties (Ties.cs): the service tie ends
    }

    // ------------------------------------------------------------------ calls to arms

    /// <summary>
    /// How willing country x is to answer a call to fight beside <paramref name="friends"/> (the caller first) against
    /// <paramref name="enemies"/> (their leader first). Turned into a chance by <see cref="CallChance"/>.
    /// </summary>
    public double CallScore(int x, IReadOnlyList<int> friends, IReadOnlyList<int> enemies, CallKind kind, bool justified, Breakdown? b = null, int depth = 0)
    {
        int caller = friends[0], enemy = enemies[0];
        double v = 0;
        void Add(string label, double y) { if (Math.Abs(y) < 0.5) return; v += y; b?.Add(label, y); }
        var (label, bas) = kind switch
        {
            CallKind.Defensive => ("Bound by alliance to defend them", D.CallDefensiveBase),
            CallKind.Offensive => ("Allied, but this is their attack", D.CallOffensiveBase),
            CallKind.Guarantee => ("We guaranteed their lands", D.CallGuaranteeBase),
            CallKind.Service => ("Homage owes them service in war", D.CallServiceBase),
            _ => ("Bound to protect our subject", D.CallProtectionBase),
        };
        Add(label, bas);
        Add($"Opinion of {CountryName(caller)}", Opinion(x, caller) * 0.3);
        double oe = Opinion(x, enemy);
        if (oe > 0) Add($"Opinion of {CountryName(enemy)}", -oe * 0.3);
        Add("Our good name (trust)", (Trust(x) - 50) * 0.3);
        double ours = Strength(x), theirs = 0;
        foreach (int f in friends) if (f != x) ours += Strength(f);
        foreach (int e in enemies) theirs += Strength(e);
        double ratio = theirs / Math.Max(500, ours);
        if (ratio > 1) Add("The enemy is stronger", -Math.Min(35, 20 * Math.Log2(ratio)));
        else if (ratio < 0.5) Add("Victory looks likely", Math.Min(10, -5 * Math.Log2(ratio)));
        bool bordersEnemy = enemies.Any(e => AreNeighbours(x, e));
        if (bordersEnemy) Add("We border the enemy", 5);
        else if (!AreNeighbours(x, caller)) Add("Far from the war", -20);
        int wars = WarsOf(x).Count;
        if (wars > 0) Add("Already at war", -25 * wars);
        if (!CanAffordWar(x)) Add("Cannot pay for a war", -15);
        if (State.Countries[x].Minority) Add("A regency rules", -10);
        if (!justified && kind is CallKind.Offensive or CallKind.Service) Add("Their war is unjust", -15);
        double t = Threat(x, enemy);
        if (t > 0) Add($"{CountryName(enemy)} threatens us too", t * 0.5);
        if (depth > 0) Add(depth == 1 ? "Not our ally's war: an ally of an ally" : "Far down a chain of alliances", -D.CallDepthPenalty * depth);
        return v;
    }

    public double CallChance(double score) => 1 / (1 + Math.Exp(-score / Math.Max(1, D.CallScale)));

    /// <summary>Score of a pending call, from the war as it stands.</summary>
    public double CallScore(CallToArms call, Breakdown? b = null)
    {
        var w = FindWar(call.WarId);
        if (w == null) return 0;
        var friends = new List<int> { call.Caller };
        friends.AddRange(SideList(w, call.Attackers).Where(f => f != call.Caller));
        var enemies = new List<int>(SideList(w, !call.Attackers));
        return CallScore(call.Called, friends, enemies, call.Kind, w.Justified, b, call.Depth);
    }

    public readonly record struct ExpectedAlly(int Country, CallKind Kind, double Chance, string? Excuse);

    /// <summary>
    /// Who would be called if a declared war on b, and how likely each is to come: (attacker's side, defender's side).
    /// The AI uses this to weigh its odds; the declare-war dialog shows it.
    /// </summary>
    public (List<ExpectedAlly> Attackers, List<ExpectedAlly> Defenders) ExpectedAllies(int a, int b, bool justified)
    {
        var defCalls = new List<(int, CallKind)>();
        foreach (int x in AlliesOf(b)) defCalls.Add((x, CallKind.Defensive));
        foreach (int x in GuarantorsOf(b)) defCalls.Add((x, CallKind.Guarantee));
        if (OverlordOf(b) >= 0) defCalls.Add((OverlordOf(b), CallKind.Protection));
        foreach (int x in SubjectsOf(b)) defCalls.Add((x, CallKind.Service));
        var attCalls = new List<(int, CallKind)>();
        foreach (var al in Dip.Alliances)
            if (al.Kind == AllianceKind.Full && (al.A == a || al.B == a)) attCalls.Add((al.A == a ? al.B : al.A, CallKind.Offensive));
        foreach (int x in SubjectsOf(a)) attCalls.Add((x, CallKind.Service));

        var defs = new List<ExpectedAlly>();
        var seen = new HashSet<int> { a, b };
        foreach (var (x, k) in defCalls)
        {
            if (!seen.Add(x)) continue;
            string? excuse = TruceBetween(x, a) != null ? $"truce with {CountryName(a)}" : AllianceBetween(x, a) != null ? $"allied to {CountryName(a)} too" : null;
            double chance = excuse != null ? 0 : CallChance(CallScore(x, new[] { b }, new[] { a }, k, true));
            defs.Add(new ExpectedAlly(x, k, chance, excuse));
        }
        var atts = new List<ExpectedAlly>();
        foreach (var (x, k) in attCalls)
        {
            if (!seen.Add(x)) continue;
            string? excuse = TruceBetween(x, b) != null ? $"truce with {CountryName(b)}" : AllianceBetween(x, b) != null ? $"allied to {CountryName(b)} too" : null;
            double chance = excuse != null ? 0 : CallChance(CallScore(x, new[] { a }, new[] { b }, k, justified));
            atts.Add(new ExpectedAlly(x, k, chance, excuse));
        }
        return (atts, defs);
    }

    // ------------------------------------------------------------------ monthly and yearly upkeep

    void PayTributes()
    {
        if (RealmTiesOn) { TiesMonth(); return; } // ties between rulers (Ties.cs): dues are paid at each tie's own date
        foreach (var t in Dip.Tributes.ToArray())
        {
            if (t.Until <= State.Day || !State.Countries[t.Payer].Alive || !State.Countries[t.Receiver].Alive) { Dip.Tributes.Remove(t); DiplomacyVersion++; continue; }
            var payer = State.Countries[t.Payer];
            double paid = Math.Min(t.Monthly, Math.Max(0, payer.Treasury));
            Pay(Holder.Crown(t.Payer), Holder.Crown(t.Receiver), MoneyCause.Tribute, paid); // the ledger (MoneyLedger*.cs): off, as before
            if (paid < t.Monthly * 0.5 && ++t.Missed >= 12)
            {
                Dip.Tributes.Remove(t);
                DiplomacyVersion++;
                AddGrievance(t.Receiver, t.Payer, GrievanceKind.UnpaidTribute, -25, 20);
                Post(MessageKind.Bad, $"{CountryName(t.Payer)} has stopped paying its tribute to {CountryName(t.Receiver)}.", t.Payer, t.Receiver);
            }
        }
        foreach (var h in Dip.Homages)
        {
            var sub = State.Countries[h.Subject];
            double due = D.HomageShare * Math.Max(0, sub.LastIncome);
            double paid = Math.Min(due, Math.Max(0, sub.Treasury));
            Pay(Holder.Crown(h.Subject), Holder.Crown(h.Overlord), MoneyCause.Homage, paid); // the ledger (MoneyLedger*.cs): off, as before
        }
    }

    /// <summary>Alliances and guarantees bind the rulers who swore them: they lapse when a ruler changes.</summary>
    void LapseBonds()
    {
        foreach (var al in Dip.Alliances.ToArray())
        {
            int ra = State.Countries[al.A].Ruler, rb = State.Countries[al.B].Ruler;
            if (ra == al.RulerA && rb == al.RulerB) continue;
            Dip.Alliances.Remove(al);
            Dip.Stats.AlliancesLapsed++;
            BondsChanged();
            int changed = ra != al.RulerA ? al.A : al.B;
            Post(MessageKind.Info, $"The alliance between {CountryName(al.A)} and {CountryName(al.B)} lapsed with the new ruler of {CountryName(changed)}.", al.A, al.B);
        }
        foreach (var g in Dip.Guarantees.ToArray())
            if (State.Countries[g.Guarantor].Ruler != g.Ruler)
            {
                Dip.Guarantees.Remove(g);
                DiplomacyVersion++;
            }
    }

    void YearlyDiplomacy()
    {
        foreach (var r in Dip.Countries)
        {
            if (r.Trust < D.TrustBase) r.Trust = Math.Min(D.TrustBase, r.Trust + D.TrustRecoveryYearly);
            else if (r.Trust > D.TrustBase) r.Trust = Math.Max(D.TrustBase, r.Trust - D.TrustRecoveryYearly * 0.5);
            r.Standing *= 1 - D.StandingDecayYearly;
        }
        if (Dip.Grievances.RemoveAll(g => State.Day - g.Day >= g.Years * 365) > 0) grievDirty = true;
        int keep = State.Day - Math.Max(D.LostClaimYears, D.ThreatYears) * 365;
        Dip.Cessions.RemoveAll(c => c.Day < keep);
        PruneRecordedClaims();
        AbsorbSubjects();
    }

    /// <summary>A country that ceased to exist: its bonds, calls and grudges go with it.</summary>
    void ForgetCountry(int c)
    {
        Dip.Alliances.RemoveAll(al => al.A == c || al.B == c);
        Dip.Guarantees.RemoveAll(g => g.Guarantor == c || g.Protected == c);
        Dip.Homages.RemoveAll(h => h.Overlord == c || h.Subject == c);
        Dip.Tributes.RemoveAll(t => t.Payer == c || t.Receiver == c);
        Dip.Calls.RemoveAll(x => x.Caller == c || x.Called == c);
        Dip.Proposals.RemoveAll(x => x.From == c || x.To == c);
        if (Dip.Grievances.RemoveAll(g => g.From == c || g.Against == c) > 0) grievDirty = true;
        Dip.Fears = Dip.Fears.Where(f => f.From != c && f.Of != c).ToList();
        if (RealmTiesOn) ForgetRealmTies(c); // ties (Ties.cs)
        BondsChanged();
    }
}
