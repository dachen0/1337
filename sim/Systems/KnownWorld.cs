using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// The known world, stage KW0: the shadow (docs/design/known_world.md §1–3, §9, §11). Who knows of what, by unit
/// (gazetteer region or derived grouping on land, sea zone at sea), at four grades, with the date the news left.
/// Nothing reads it yet: the frontiers' and orders' questions go to <see cref="Knows"/> when stage KW1 turns them on.
///
/// Holders: courts (every country; those whose seat writes keep an archive) and communities (the merchants of a
/// culture, present at a market where they are a share of its burghers, or resident in a quarter the horizons name).
/// Stored: only what is not derived (entries beyond regular contact, routes, lineages, quarters, the regions' log).
/// Derived each year and on demand: regular contact (a court's own land and seas, its neighbours, its couriers' reach,
/// its port markets' links, its ties' seats; a community's markets and their links) and the views.
///
/// Once a year (1 January): communities at a shared market tell each other what they know better, as report at most,
/// one hop more, with its date kept; routes whose two ends trade no longer and reports nobody renews fade; the
/// regions' log notes changed holders. The start (1337) is derived: ties give report of each other's seat, the
/// world's file gives the trade records' routes and the research's horizons, archives come from letters, and the talk
/// runs to its rest (as many rounds as a report has hops) so that what trade chains carried by 1337 is there.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>The known world runs (the define is on and the game has its state).</summary>
    public bool KnownWorldOn => D.KnownWorldEnabled && State.KnownWorld != null;

    /// <summary>An entry from regular contact: derived, never stored.</summary>
    public const int RegularContactLineage = 0xFFFF;

    KnownUnits? kwUnits;
    KnownWorldFile? kwFile;
    bool kwFileLoaded;
    readonly List<string> kwWarnings = new();
    int kwStartMonth = int.MinValue;

    /// <summary>What the known world could not use (a file built for another map, holders not in this world).</summary>
    public IReadOnlyList<string> KnownWorldWarnings => kwWarnings;

    /// <summary>The known world's units (derived from the map and the world's file; built on first use).</summary>
    public KnownUnits KnownUnits => kwUnits ??= KnownUnits.Build(Map, KnownFile, D.KnownWorldClusterProvinces, kwWarnings);

    /// <summary>The world's history/known_world.json, if it has one built for this map.</summary>
    public KnownWorldFile? KnownFile
    {
        get
        {
            if (kwFileLoaded) return kwFile;
            kwFileLoaded = true;
            var errors = new List<string>();
            kwFile = KnownWorldFile.Load(Data.Source, errors);
            if (errors.Count > 0) throw new DataException(errors);
            if (kwFile != null && kwFile.MapHash != Map.Hash)
            {
                kwWarnings.Add($"known world: {KnownWorldFile.FilePath} was built for map {kwFile.MapHash}, this map is {Map.Hash}: its regions, " +
                               "routes and horizons are not used (rebuild it: known-world build)");
                kwFile = null;
            }
            return kwFile;
        }
    }

    /// <summary>Months from the game's start month to now (the known world's only clock).</summary>
    public int KnownMonth
    {
        get
        {
            if (kwStartMonth == int.MinValue)
            {
                var s = Sim.Date.Parse(Data.Scenario.StartDate);
                kwStartMonth = s.Year * 12 + s.Month - 1;
            }
            var d = Date;
            return d.Year * 12 + d.Month - 1 - kwStartMonth;
        }
    }

    /// <summary>The calendar year of a known-world month (for display only).</summary>
    public int KnownYear(int month) { _ = KnownMonth; return (int)Math.Floor((kwStartMonth + month) / 12.0); }

    // ------------------------------------------------------------------ holders and entries

    Dictionary<long, int>? kwHolderIndex;
    KnownWorldState? kwIndexFor;
    int kwIndexCount = -1;

    static long HolderKey(KnownHolderKind kind, int id) => ((long)kind << 32) | (uint)id;

    /// <summary>The index of a holder in the state's list, or -1: a read; it adds no holder.</summary>
    internal int KwFindHolder(KnownHolderKind kind, int id) => KwHolderIndex().TryGetValue(HolderKey(kind, id), out int h) ? h : -1;

    /// <summary>The index of a holder in the state's list, added if it is not there yet: a write.</summary>
    internal int KwHolder(KnownHolderKind kind, int id)
    {
        var index = KwHolderIndex();
        if (index.TryGetValue(HolderKey(kind, id), out int h)) return h;
        var kw = State.KnownWorld!;
        kw.Holders.Add(new KnownHolder { Kind = kind, Id = id });
        index[HolderKey(kind, id)] = kw.Holders.Count - 1;
        kwIndexCount = kw.Holders.Count;
        return kw.Holders.Count - 1;
    }

    /// <summary>The holders by kind and id (a cache of the state's list, rebuilt when the list was replaced or grew elsewhere).</summary>
    Dictionary<long, int> KwHolderIndex()
    {
        var kw = State.KnownWorld!;
        if (kwHolderIndex == null || !ReferenceEquals(kwIndexFor, kw) || kwIndexCount != kw.Holders.Count)
        {
            kwHolderIndex = new Dictionary<long, int>(kw.Holders.Count);
            for (int i = 0; i < kw.Holders.Count; i++) kwHolderIndex[HolderKey(kw.Holders[i].Kind, kw.Holders[i].Id)] = i;
            kwIndexFor = kw;
            kwIndexCount = kw.Holders.Count;
        }
        return kwHolderIndex;
    }

    static int FindEntry(List<ulong> es, int unit)
    {
        int lo = 0, hi = es.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            int u = KnownEntry.Unit(es[mid]);
            if (u == unit) return mid;
            if (u < unit) lo = mid + 1; else hi = mid - 1;
        }
        return ~lo;
    }

    /// <summary>An entry a holder holds for a unit, or 0 (grade unknown).</summary>
    public static ulong EntryOf(KnownHolder h, int unit) { int i = FindEntry(h.Entries, unit); return i >= 0 ? h.Entries[i] : 0; }

    static void PutEntry(KnownHolder h, ulong e)
    {
        int i = FindEntry(h.Entries, KnownEntry.Unit(e));
        if (i >= 0) h.Entries[i] = e; else h.Entries.Insert(~i, e);
    }

    /// <summary>Better: a higher grade; at the same grade, newer news; at the same date, fewer hands.</summary>
    static bool Better(ulong a, ulong b)
    {
        var ga = KnownEntry.Grade(a); var gb = KnownEntry.Grade(b);
        if (ga != gb) return ga > gb;
        if (ga == KnownGrade.Unknown) return false;
        int ma = KnownEntry.AsOf(a), mb = KnownEntry.AsOf(b);
        if (ma != mb) return ma > mb;
        return KnownEntry.Hops(a) < KnownEntry.Hops(b);
    }

    /// <summary>Gives a holder an entry if it is better than what the holder stores.</summary>
    internal void Learn(int holder, ulong e)
    {
        var h = State.KnownWorld!.Holders[holder];
        int i = FindEntry(h.Entries, KnownEntry.Unit(e));
        if (i >= 0) { if (Better(e, h.Entries[i])) h.Entries[i] = e; }
        else h.Entries.Insert(~i, e);
        KwChanged();
    }

    int NewLineage(KnownSource kind, string source, int holder = -1, int province = -1)
    {
        var kw = State.KnownWorld!;
        if (kw.Lineages.Count >= RegularContactLineage) return RegularContactLineage - 1; // full: the last stands for the rest
        kw.Lineages.Add(new KnownLineage { Kind = kind, Source = source, Holder = holder, Province = province, Month = KnownMonth });
        return kw.Lineages.Count - 1;
    }

    // ------------------------------------------------------------------ the start

    /// <summary>The known world of the start (design §9): ties, the world's file, archives, and the talk at rest.</summary>
    public void InitKnownWorld()
    {
        if (D.KnownWorldOrders) KnownNeeds(); // the grades the orders need, checked before the game runs
        var units = KnownUnits;
        var kw = State.KnownWorld = new KnownWorldState { Units = units.Count, LandUnits = units.Land };
        int now = KnownMonth;

        // Archives: courts whose seat writes (know-how's letters).
        foreach (var c in State.Countries)
        {
            if (!c.Alive || c.Capital < 0) continue;
            if (PracticeDepthAt(c.Capital, "letters") > D.KnownWorldArchiveLetters)
                kw.Holders[KwHolder(KnownHolderKind.Court, c.Id)].Archive = true;
        }

        // Ties: each side knows the other's seat as report.
        int tie = -1;
        void Tie(int a, int b)
        {
            if (a == b || a < 0 || b < 0 || a >= State.Countries.Count || b >= State.Countries.Count) return;
            int ca = State.Countries[a].Capital, cb = State.Countries[b].Capital;
            if (ca < 0 || cb < 0) return;
            if (tie < 0) tie = NewLineage(KnownSource.Tie, "ties of the start (vassalage, alliance, tribute, war)");
            int ha = KwHolder(KnownHolderKind.Court, a), hb = KwHolder(KnownHolderKind.Court, b);
            Learn(ha, KnownEntry.Make(units.UnitOf[cb], KnownGrade.Report, now - 6, tie, 0, kw.Holders[ha].Archive));
            Learn(hb, KnownEntry.Make(units.UnitOf[ca], KnownGrade.Report, now - 6, tie, 0, kw.Holders[hb].Archive));
        }
        var dip = State.Diplomacy;
        foreach (var a in dip.Alliances) Tie(a.A, a.B);
        foreach (var h in dip.Homages) Tie(h.Overlord, h.Subject);
        foreach (var t in dip.Tributes) Tie(t.Payer, t.Receiver);
        foreach (var w in State.Wars)
            foreach (int x in w.Attackers)
                foreach (int y in w.Defenders) Tie(x, y);

        if (KnownFile is { } file) ApplyKnownFile(file, now);
        TakeKnownMarkets();

        // What trade chains had carried by the start: the talk to its rest, every report passing (as many rounds as a
        // report has hands), the dates those of the news it passed on.
        for (int round = 0; round < Math.Max(1, D.KnownWorldMaxHops); round++) KnownTalk(1.0, -1 - round);
        LogRegions(now);
        KwChanged();
    }

    void ApplyKnownFile(KnownWorldFile file, int now)
    {
        var units = KnownUnits;
        var kw = State.KnownWorld!;
        int Resolve(string holder, string what)
        {
            if (holder.StartsWith("community:", StringComparison.Ordinal))
            {
                int cul = Data.Cultures.IndexOf(holder["community:".Length..]);
                if (cul >= 0) return KwHolder(KnownHolderKind.Community, cul);
            }
            else
            {
                int c = CountryByTag(holder);
                if (c >= 0) return KwHolder(KnownHolderKind.Court, c);
            }
            kwWarnings.Add($"known world: {what}: holder {holder} is not in this world");
            return -1;
        }

        foreach (var r in file.Routes)
        {
            var path = new List<int>();
            foreach (int p in r.Provinces)
                if (p >= 0 && p < Map.Count && (path.Count == 0 || path[^1] != units.UnitOf[p])) path.Add(units.UnitOf[p]);
            if (path.Count == 0 || r.Provinces.Count == 0) continue;
            int from = r.Provinces[0], to = r.Provinces[^1];
            int lin = NewLineage(KnownSource.Trade, $"{r.Id}: {r.Source}");
            foreach (var hr in r.Holders)
            {
                int h = Resolve(hr, r.Id);
                if (h < 0) continue;
                bool written = kw.Holders[h].Archive;
                switch (r.Contact)
                {
                    case "lapsed":
                        // Remembered, not sailed: the far end as a tradition.
                        Learn(h, KnownEntry.Make(units.UnitOf[to], KnownGrade.Rumour, now - r.AgeMonths, lin, 0, written));
                        break;
                    case "gifts":
                    case "tie":
                        Learn(h, KnownEntry.Make(units.UnitOf[to], KnownGrade.Report, now - r.AgeMonths, lin, 0, written));
                        Learn(h, KnownEntry.Make(units.UnitOf[from], KnownGrade.Report, now - r.AgeMonths, lin, 0, written));
                        break;
                    default:
                        kw.Routes.Add(new KnownRoute
                        {
                            Holder = h, Lineage = lin, Grade = KnownGrade.Itinerary, AsOf = now - r.AgeMonths, LastUsed = now - r.AgeMonths,
                            From = from, To = to, Units = path.ToArray(),
                        });
                        break;
                }
            }
        }
        if (!D.KnownWorldHorizons) return;
        foreach (var e in file.Horizons)
        {
            if (e.Province < 0 || e.Province >= Map.Count || KnownWorldFile.ParseGrade(e.Grade) is not { } g) continue;
            int h = Resolve(e.Holder, e.Unit);
            if (h < 0) continue;
            int lin = NewLineage(KnownSource.Horizon, $"{e.Source} [{e.Mark}]" + (e.For != null ? $" (for {e.For}, not in this world)" : "") + (e.Uncertain ? " (uncertain)" : ""));
            bool written = e.Written && (kw.Holders[h].Kind == KnownHolderKind.Community || kw.Holders[h].Archive);
            Learn(h, KnownEntry.Make(units.UnitOf[e.Province], g, now - e.AgeMonths, lin, 0, written));
        }
        foreach (var q in file.Quarters)
        {
            int cul = Data.Cultures.IndexOf(q.Culture);
            if (cul < 0 || q.Province < 0 || q.Province >= Map.Count) { kwWarnings.Add($"known world: quarter of {q.Culture} at {q.Place}: not in this world"); continue; }
            kw.Quarters.Add(new KnownQuarter { Culture = cul, Province = q.Province, Lineage = NewLineage(KnownSource.Horizon, $"{q.Source} [{q.Mark}]") });
            KwHolder(KnownHolderKind.Community, cul);
        }
    }

    int CountryByTag(string tag)
    {
        foreach (var c in State.Countries) if (c.Tag == tag) return c.Id;
        return -1;
    }

    // ------------------------------------------------------------------ the yearly pass

    internal void YearlyKnownWorld()
    {
        ProfileKnownOrders();
        var kw = State.KnownWorld!;
        kw.Passes++;
        int now = KnownMonth;
        TakeKnownMarkets(); // markets and people have moved on: who trades where, and the markets' contact, are taken again
        KnownTalk(D.KnownWorldContactShare, kw.Passes);
        RenewAndFadeRoutes(now);
        FadeEntries(now);
        LogRegions(now);
        KwChanged();
    }

    /// <summary>Routes renew while their two ends still trade (their markets joined by links that carried goods last
    /// month: in KW0 the market's trade stands for the carriers, KW3's voyages replace it); unused a generation, a route
    /// falls to a report of its far end (design §3).</summary>
    void RenewAndFadeRoutes(int now)
    {
        var kw = State.KnownWorld!;
        if (kw.Routes.Count == 0) return;
        int[]? comp = null;
        if (State.Markets is { } ms && MarketsOn)
        {
            int nm = ms.List.Count;
            comp = new int[nm];
            for (int i = 0; i < nm; i++) comp[i] = i;
            int Find(int x) { while (comp[x] != x) { comp[x] = comp[comp[x]]; x = comp[x]; } return x; }
            var links = MarketLinks;
            foreach (var f in ms.Flows)
            {
                if (f.Amount <= 0 || f.Link < 0 || f.Link >= links.Count) continue;
                int a = Find(links[f.Link].A), b = Find(links[f.Link].B);
                if (a != b) comp[Math.Max(a, b)] = Math.Min(a, b);
            }
            for (int i = 0; i < nm; i++) comp[i] = Find(i);
        }
        int limit = D.KnownWorldRouteUnusedYears * 12;
        var units = KnownUnits;
        for (int i = kw.Routes.Count - 1; i >= 0; i--)
        {
            var r = kw.Routes[i];
            int ma = MarketOf(r.From), mb = MarketOf(r.To);
            if (comp != null && ma >= 0 && mb >= 0 && comp[ma] == comp[mb]) { r.LastUsed = now; r.AsOf = now; continue; }
            if (now - r.LastUsed < limit) continue;
            var h = kw.Holders[r.Holder];
            bool written = h.Archive;
            Learn(r.Holder, KnownEntry.Make(units.UnitOf[r.To], KnownGrade.Report, r.AsOf, r.Lineage, 0, written));
            kw.Routes.RemoveAt(i);
        }
    }

    /// <summary>Loss (design §3): unwritten reports fall to rumour, unwritten rumours go, unrenewed itineraries fall to
    /// report, passages halve; written entries of an archive stay. A community whose culture has no people left goes.</summary>
    void FadeEntries(int now)
    {
        var kw = State.KnownWorld!;
        int route = D.KnownWorldRouteUnusedYears * 12, oral = D.KnownWorldOralReportYears * 12, rumour = D.KnownWorldRumourYears * 12;
        bool halve = D.KnownWorldPassageHalfYears > 0 && kw.Passes % D.KnownWorldPassageHalfYears == 0;
        int maxHops = Math.Clamp(D.KnownWorldMaxHops, 1, 3);
        var alive = new bool[Data.Cultures.Count];
        foreach (var ps in State.Provinces)
            foreach (var g in ps.Pops)
                if (g.Size > 0 && g.Culture >= 0 && g.Culture < alive.Length) alive[g.Culture] = true;
        foreach (var h in kw.Holders)
        {
            if (h.Kind == KnownHolderKind.Community && h.Id < alive.Length && !alive[h.Id]) { h.Entries.Clear(); continue; }
            var es = h.Entries;
            int w = 0;
            for (int i = 0; i < es.Count; i++)
            {
                ulong e = es[i];
                int age = now - KnownEntry.AsOf(e);
                bool kept = KnownEntry.Written(e) && (h.Kind == KnownHolderKind.Community || h.Archive);
                var g = KnownEntry.Grade(e);
                if (halve && KnownEntry.Passages(e) > 0) e = KnownEntry.WithPassages(e, KnownEntry.Passages(e) / 2);
                if (!kept)
                {
                    if (g >= KnownGrade.Itinerary && age > route) e = KnownEntry.WithGrade(e, KnownGrade.Report);
                    else if (g == KnownGrade.Report && age > oral) e = KnownEntry.WithHops(KnownEntry.WithGrade(e, KnownGrade.Rumour), maxHops);
                    else if (g == KnownGrade.Rumour && age > rumour) continue;
                }
                es[w++] = e;
            }
            if (w < es.Count) es.RemoveRange(w, es.Count - w);
        }
        for (int i = kw.Routes.Count - 1; i >= 0; i--)
            if (kw.Holders[kw.Routes[i].Holder] is { Kind: KnownHolderKind.Community } ch && ch.Id < alive.Length && !alive[ch.Id]) kw.Routes.RemoveAt(i);
    }

    /// <summary>The regions' log: the holder of each land unit's seat, noted when it changes (ring of log_snapshots).</summary>
    void LogRegions(int now)
    {
        var kw = State.KnownWorld!;
        var units = KnownUnits;
        int keep = Math.Max(1, D.KnownWorldLogSnapshots) * 2;
        while (kw.Log.Count < units.Land) kw.Log.Add(Array.Empty<int>());
        for (int u = 0; u < units.Land; u++)
        {
            int owner = State.Provinces[units.Seat[u]].Owner;
            var log = kw.Log[u];
            if (log.Length >= 2 && log[^1] == owner) continue;
            var next = new int[Math.Min(keep, log.Length + 2)];
            int skip = log.Length + 2 - next.Length;
            Array.Copy(log, skip, next, 0, log.Length - skip);
            next[^2] = now; next[^1] = owner;
            kw.Log[u] = next;
        }
    }

    /// <summary>Who held a land unit's seat as of a month, from the log (-1 if the log does not go back so far).</summary>
    public int KnownHolderAsOf(int unit, int month)
    {
        var kw = State.KnownWorld;
        if (kw == null || unit < 0 || unit >= kw.Log.Count) return -1;
        var log = kw.Log[unit];
        int owner = log.Length >= 2 ? log[1] : -1; // before the log begins: its first holder
        for (int i = 0; i + 1 < log.Length; i += 2) if (log[i] <= month) owner = log[i + 1];
        return owner;
    }
}
