using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>How a holder came to know a unit (what the map's hover says).</summary>
public enum KnownVia : byte
{
    None = 0,
    /// <summary>Regular contact: its own land and seas, its neighbours, its couriers, its trade links, its ties.</summary>
    Contact,
    /// <summary>Its own entries: a court's archive or memory, a community's.</summary>
    Own,
    /// <summary>A route it holds.</summary>
    Route,
    /// <summary>Its own subjects' merchants (a community based in the realm).</summary>
    Community,
    /// <summary>Foreign merchants resident at its markets, as report at most.</summary>
    Foreign,
}

/// <summary>A holder's view of every unit: the best of what it and those it hears know (design §1.2).</summary>
public sealed class KnownView
{
    public KnownGrade[] Grade;
    public short[] AsOf;
    public byte[] Hops;
    public ushort[] Lineage;
    public KnownVia[] Via;
    /// <summary>Community and Foreign: the culture whose merchants know it; Route: the route's index.</summary>
    public int[] ViaId;
    public int Key;

    public KnownView(int units)
    {
        Grade = new KnownGrade[units]; AsOf = new short[units]; Hops = new byte[units]; Lineage = new ushort[units];
        Via = new KnownVia[units]; ViaId = new int[units];
        Array.Fill(ViaId, -1);
    }

    /// <summary>Takes an entry if it is better than what the view holds for its unit.</summary>
    public bool Offer(ulong e, KnownVia via, int viaId)
    {
        int u = KnownEntry.Unit(e);
        if (u >= Grade.Length) return false;
        var g = KnownEntry.Grade(e);
        if (g == KnownGrade.Unknown) return false;
        if (g < Grade[u]) return false;
        int m = KnownEntry.AsOf(e), h = KnownEntry.Hops(e);
        if (g == Grade[u] && (m < AsOf[u] || (m == AsOf[u] && h >= Hops[u]))) return false;
        Grade[u] = g; AsOf[u] = (short)m; Hops[u] = (byte)h; Lineage[u] = (ushort)KnownEntry.Lineage(e); Via[u] = via; ViaId[u] = viaId;
        return true;
    }

    public ulong Entry(int u) => Grade[u] == KnownGrade.Unknown ? 0 : KnownEntry.Make(u, Grade[u], AsOf[u], Lineage[u], Hops[u]);

    public void Clear()
    {
        Array.Clear(Grade); Array.Clear(AsOf); Array.Clear(Hops); Array.Clear(Lineage); Array.Clear(Via);
        Array.Fill(ViaId, -1);
    }

    /// <summary>Offers every unit another view knows (at report at most if <paramref name="capAtReport"/>), as known by
    /// <paramref name="via"/>: the same as offering every entry the other view was made from, grade for grade.</summary>
    public void Merge(KnownView o, KnownVia via, int viaId, bool capAtReport)
    {
        for (int u = 0; u < Grade.Length; u++)
        {
            var g = o.Grade[u];
            if (g == KnownGrade.Unknown) continue;
            ulong e = o.Entry(u);
            if (capAtReport && g > KnownGrade.Report) e = KnownEntry.WithGrade(e, KnownGrade.Report);
            Offer(e, via, viaId);
        }
    }
}

public sealed partial class Simulation
{
    // ------------------------------------------------------------------ communities at markets

    /// <summary>The markets as taken at the last pass (<see cref="KnownWorldState.Markets"/>), indexed for reading.</summary>
    sealed class KwPresence
    {
        public List<KnownMarket>? For;
        /// <summary>Per market taken: its town, the cultures whose merchants are there (ascending), and whether by its own
        /// people (else a quarter).</summary>
        public int[] Town = Array.Empty<int>();
        public int[][] Cultures = Array.Empty<int[]>();
        public bool[][] Subjects = Array.Empty<bool[]>();
        /// <summary>Per culture: the markets taken where its merchants are, ascending.</summary>
        public List<int>[] MarketsOf = Array.Empty<List<int>>();
        /// <summary>Per market taken: the units its merchants know by regular contact, packed, by unit.</summary>
        public ulong[][] Contact = Array.Empty<ulong[]>();
        /// <summary>Market taken at a town.</summary>
        public Dictionary<int, int> AtTown = new();
    }

    KwPresence? kwPresence;
    int[] kwStamp = Array.Empty<int>(), kwOrigin = Array.Empty<int>();
    int kwStampNow;

    /// <summary>The markets as the last pass took them, indexed (rebuilt when the state's list is another).</summary>
    KwPresence Presence()
    {
        var kw = State.KnownWorld!;
        if (kwPresence != null && ReferenceEquals(kwPresence.For, kw.Markets)) return kwPresence;
        var pr = new KwPresence { For = kw.Markets };
        int nc = Data.Cultures.Count, n = kw.Markets.Count, units = KnownUnits.Count;
        pr.MarketsOf = new List<int>[nc];
        for (int c = 0; c < nc; c++) pr.MarketsOf[c] = new List<int>();
        pr.Town = new int[n]; pr.Cultures = new int[n][]; pr.Subjects = new bool[n][]; pr.Contact = new ulong[n][];
        for (int i = 0; i < n; i++)
        {
            var m = kw.Markets[i];
            pr.Town[i] = m.Town;
            pr.AtTown.TryAdd(m.Town, i);
            var cs = new List<int>(); var subj = new List<bool>();
            foreach (int x in m.Cultures)
            {
                int c = x >> 1;
                if (c < 0 || c >= nc) continue;
                cs.Add(c); subj.Add((x & 1) != 0);
                pr.MarketsOf[c].Add(i);
            }
            pr.Cultures[i] = cs.ToArray(); pr.Subjects[i] = subj.ToArray();
            var con = new List<ulong>(m.Contact.Length);
            foreach (int x in m.Contact)
                if (x >> 3 is int u && u >= 0 && u < units) con.Add(KnownEntry.Make(u, (KnownGrade)(x & 7), kw.MarketsMonth, RegularContactLineage));
            pr.Contact[i] = con.ToArray();
        }
        return kwPresence = pr;
    }

    bool[]? kwNoCommunity;

    /// <summary>Per culture: never a community (known_world_no_community).</summary>
    bool[] NoCommunity()
    {
        if (kwNoCommunity != null) return kwNoCommunity;
        var a = new bool[Data.Cultures.Count];
        foreach (var id in D.KnownWorldNoCommunity)
        {
            if (id.EndsWith('*'))
            {
                for (int i = 0; i < a.Length; i++) if (Data.Cultures[i].Id.StartsWith(id[..^1], StringComparison.Ordinal)) a[i] = true;
            }
            else if (Data.Cultures.IndexOf(id) is int i and >= 0) a[i] = true;
        }
        return kwNoCommunity = a;
    }

    /// <summary>
    /// Takes the markets as they are now (the start, each 1 January, a load that starts the known world): the cultures
    /// whose merchants are a share of each market's burghers or keep a quarter there, and what its merchants know by
    /// regular contact: its provinces and its sea (chart), the towns its links that carried goods last month reach
    /// (itinerary; a link that carried nothing is a road, not a trade). Read until the next pass.
    /// </summary>
    void TakeKnownMarkets()
    {
        var kw = State.KnownWorld!;
        var list = new List<KnownMarket>();
        kw.MarketsMonth = KnownMonth;
        if (MarketsOn && State.Markets is { } ms)
        {
            int nm = ms.List.Count, nc = Data.Cultures.Count;
            int burg = Data.PopClasses.IndexOf("burghers");
            var none = NoCommunity();
            var share = new Dictionary<int, double>();
            var units = KnownUnits;
            var links = MarketLinks;
            var traded = new bool[links.Count];
            foreach (var f in ms.Flows) if (f.Amount > 0 && f.Link >= 0 && f.Link < traded.Length) traded[f.Link] = true;
            var grade = new KnownGrade[units.Count];
            var touched = new List<int>();
            for (int m = 0; m < nm; m++)
            {
                share.Clear();
                double total = 0;
                foreach (int p in ProvincesOfMarket(m))
                    foreach (var g in State.Provinces[p].Pops)
                    {
                        if (burg >= 0 && g.Class != burg) continue;
                        share[g.Culture] = share.GetValueOrDefault(g.Culture) + g.Size;
                        total += g.Size;
                    }
                var cs = new SortedDictionary<int, bool>();
                if (total > 0)
                    foreach (var (c, sh) in share)
                        if (sh >= D.KnownWorldCommunityShare * total && c >= 0 && c < nc && !none[c]) cs[c] = true;
                foreach (var q in kw.Quarters)
                    if (q.Culture >= 0 && q.Culture < nc && !none[q.Culture] && MarketOf(q.Province) == m) cs.TryAdd(q.Culture, false);

                void Set(int u, KnownGrade g)
                {
                    if (grade[u] == KnownGrade.Unknown) touched.Add(u);
                    if (g > grade[u]) grade[u] = g;
                }
                foreach (int p in ProvincesOfMarket(m)) Set(units.UnitOf[p], KnownGrade.Chart);
                int port = PortOf(m);
                if (port >= 0) foreach (int z in SeaWithin(new[] { port }, D.KnownWorldNearSeaZones)) Set(units.UnitOf[z], KnownGrade.Chart);
                foreach (int li in LinksOfMarket(m))
                    if (traded[li] && Market(links[li].Other(m)) is { } far) Set(units.UnitOf[far.Town], KnownGrade.Itinerary);
                touched.Sort();
                var contact = new int[touched.Count];
                for (int i = 0; i < contact.Length; i++) { contact[i] = touched[i] * 8 + (int)grade[touched[i]]; grade[touched[i]] = KnownGrade.Unknown; }
                touched.Clear();
                list.Add(new KnownMarket { Town = ms.List[m].Town, Cultures = cs.Select(x => x.Key * 2 + (x.Value ? 1 : 0)).ToArray(), Contact = contact });
            }
        }
        kw.Markets = list;
        KwChanged();
    }

    /// <summary>Sea provinces within <paramref name="depth"/> zones of the given provinces (the adjacent zone is 1) and
    /// within near_sea_km of the coast each is reached from.</summary>
    List<int> SeaWithin(IEnumerable<int> from, int depth)
    {
        if (kwStamp.Length != Map.Count) { kwStamp = new int[Map.Count]; kwOrigin = new int[Map.Count]; }
        int stamp = ++kwStampNow;
        double maxKm = D.KnownWorldNearSeaKm;
        double kmPx = Map.KmPerPixel;
        var result = new List<int>();
        var frontier = new List<int>();
        foreach (int p in from)
            foreach (int q in Map.Provinces[p].Neighbors)
                if (Map.Provinces[q].Sea && kwStamp[q] != stamp) { kwStamp[q] = stamp; kwOrigin[q] = p; frontier.Add(q); result.Add(q); }
        for (int d = 1; d < depth && frontier.Count > 0; d++)
        {
            var next = new List<int>();
            foreach (int p in frontier)
                foreach (int q in Map.Provinces[p].Neighbors)
                {
                    if (!Map.Provinces[q].Sea || kwStamp[q] == stamp) continue;
                    if (Map.CenterDistance(kwOrigin[p], q) * kmPx > maxKm) continue;
                    kwStamp[q] = stamp; kwOrigin[q] = kwOrigin[p]; next.Add(q); result.Add(q);
                }
            frontier = next;
        }
        return result;
    }

    // ------------------------------------------------------------------ regular contact

    /// <summary>
    /// A court's regular contact (design §1.4): its own regions and the seas off its coasts, the regions and seas it
    /// borders, and the seas within near_sea_zones of its coasts (chart); land within near_days courier days of its seat
    /// and the towns its own markets' links carried goods to at the last pass (itinerary). Dated now; derived, never
    /// stored. Its ties (alliance, homage, tribute, war) are not in it: they are read when asked (<see cref="Knows"/>),
    /// so that a view need not be taken again when a war begins.
    /// </summary>
    public void CourtContact(int c, KnownView v)
    {
        if (c < 0 || c >= State.Countries.Count) return;
        var units = KnownUnits;
        int now = KnownMonth;
        void Set(int p, KnownGrade g) => v.Offer(KnownEntry.Make(units.UnitOf[p], g, now, RegularContactLineage), KnownVia.Contact, -1);
        var own = ProvincesOf(c);
        var coast = new List<int>();
        foreach (int p in own)
        {
            Set(p, KnownGrade.Chart);
            bool coastal = false;
            foreach (int q in Map.Provinces[p].Neighbors) { Set(q, KnownGrade.Chart); coastal |= Map.Provinces[q].Sea; }
            if (coastal) coast.Add(p);
        }
        foreach (int z in SeaWithin(coast, D.KnownWorldNearSeaZones)) Set(z, KnownGrade.Chart);
        int cap = State.Countries[c].Capital;
        if (cap >= 0)
        {
            // Courier days over land from the seat.
            var dist = new Dictionary<int, double> { [cap] = 0 };
            var pq = new PriorityQueue<int, double>();
            pq.Enqueue(cap, 0);
            while (pq.TryDequeue(out int p, out double d))
            {
                if (d > dist[p]) continue;
                Set(p, KnownGrade.Itinerary);
                var pd = Map.Provinces[p];
                for (int k = 0; k < pd.Neighbors.Length; k++)
                {
                    int q = pd.Neighbors[k];
                    if (Map.Provinces[q].Sea || Map.Provinces[q].Impassable) continue;
                    double nd = d + Math.Max(0.5, pd.NeighborDays[k]);
                    if (nd > D.KnownWorldNearDays || (dist.TryGetValue(q, out double od) && od <= nd)) continue;
                    dist[q] = nd;
                    pq.Enqueue(q, nd);
                }
            }
        }
        // The towns its own markets traded with (as taken at the last pass).
        var pr = Presence();
        foreach (int p in own)
            if (pr.AtTown.TryGetValue(p, out int m))
                foreach (ulong e in pr.Contact[m])
                    if (KnownEntry.Grade(e) == KnownGrade.Itinerary) v.Offer(KnownEntry.WithAsOf(e, now), KnownVia.Contact, -1);
    }

    /// <summary>The realms a court has a tie, treaty or war with (vassalage, alliance, tribute, war), ascending.</summary>
    public List<int> KnownTiesOf(int c)
    {
        var r = new List<int>();
        var dip = State.Diplomacy;
        foreach (var a in dip.Alliances) { if (a.A == c) r.Add(a.B); else if (a.B == c) r.Add(a.A); }
        foreach (var h in dip.Homages) { if (h.Overlord == c) r.Add(h.Subject); else if (h.Subject == c) r.Add(h.Overlord); }
        foreach (var t in dip.Tributes) { if (t.Payer == c) r.Add(t.Receiver); else if (t.Receiver == c) r.Add(t.Payer); }
        foreach (var w in State.Wars)
        {
            if (w.Attackers.Contains(c)) r.AddRange(w.Defenders);
            else if (w.Defenders.Contains(c)) r.AddRange(w.Attackers);
        }
        r.RemoveAll(o => o < 0 || o >= State.Countries.Count || o == c);
        r.Sort();
        return r.Distinct().ToList();
    }

    /// <summary>The tie that makes a court know a realm at report at least (its envoys, its enemies' heralds), or null:
    /// "war", "alliance", "homage" or "tribute".</summary>
    public string? TieWith(int court, int other)
    {
        if (court == other || court < 0 || other < 0) return null;
        if (AtWar(court, other)) return "war";
        if (Allied(court, other)) return "alliance";
        if (OverlordOf(court) == other || OverlordOf(other) == court) return "homage";
        foreach (var t in State.Diplomacy.Tributes)
            if ((t.Payer == court && t.Receiver == other) || (t.Payer == other && t.Receiver == court)) return "tribute";
        return null;
    }

    // ------------------------------------------------------------------ views

    /// <summary>A community's view: its own entries, its routes, its markets' contact.</summary>
    void CommunityInto(int culture, KnownView v, KnownVia via, bool capAtReport)
    {
        var pr = Presence();
        var kw = State.KnownWorld!;
        int h = KwHolder(KnownHolderKind.Community, culture, false);
        ulong Cap(ulong e) => capAtReport && KnownEntry.Grade(e) > KnownGrade.Report ? KnownEntry.WithGrade(e, KnownGrade.Report) : e;
        if (culture >= 0 && culture < pr.MarketsOf.Length)
            foreach (int m in pr.MarketsOf[culture])
                foreach (ulong e in pr.Contact[m]) v.Offer(Cap(e), via, culture);
        if (h < 0) return;
        foreach (ulong e in kw.Holders[h].Entries) v.Offer(Cap(e), via, culture);
        RoutesInto(h, v, capAtReport ? KnownVia.Foreign : via, capAtReport);
    }

    void RoutesInto(int holder, KnownView v, KnownVia via, bool capAtReport)
    {
        var kw = State.KnownWorld!;
        foreach (int i in RoutesOf(holder))
        {
            var r = kw.Routes[i];
            var g = capAtReport && r.Grade > KnownGrade.Report ? KnownGrade.Report : r.Grade;
            foreach (int u in r.Units) v.Offer(KnownEntry.Make(u, g, r.AsOf, r.Lineage), via, via == KnownVia.Route ? i : kw.Holders[holder].Id);
        }
    }

    // Caches. None is saved; each is keyed by everything it reads: the known world's stored state (the epoch, moved by
    // every change to it and by another state after a load), and for a court its lands, its seat and its culture.
    int kwEpoch;
    KnownWorldState? kwEpochFor;
    List<KnownMarket>? kwEpochMarkets;
    Dictionary<int, List<int>>? kwRoutesOf;
    int kwRoutesEpoch = -1;
    KnownView?[] kwCultureViews = Array.Empty<KnownView?>();
    int[] kwCultureEpoch = Array.Empty<int>();
    KwCourtSlot?[] kwCourts = Array.Empty<KwCourtSlot?>();
    readonly KwCourtSlot kwFull = new();
    KnownView? kwScratch;

    sealed class KwCourtSlot
    {
        public int Court = -1, Epoch = -1, Owners = -1, Capital, Culture;
        public ulong Lands;
        public byte[] Grade = Array.Empty<byte>();
        public KnownView? View;
    }

    /// <summary>The known world's stored state changed: every view is taken again.</summary>
    void KwChanged() => kwEpoch++;

    int KwEpoch()
    {
        var kw = State.KnownWorld;
        if (!ReferenceEquals(kwEpochFor, kw) || !ReferenceEquals(kwEpochMarkets, kw?.Markets))
        {
            kwEpochFor = kw;
            kwEpochMarkets = kw?.Markets;
            kwEpoch++;
        }
        return kwEpoch;
    }

    /// <summary>The routes a holder holds (indices into the state's list).</summary>
    IReadOnlyList<int> RoutesOf(int holder)
    {
        int epoch = KwEpoch();
        if (kwRoutesOf == null || kwRoutesEpoch != epoch)
        {
            kwRoutesOf = new Dictionary<int, List<int>>();
            var routes = State.KnownWorld!.Routes;
            for (int i = 0; i < routes.Count; i++)
            {
                if (!kwRoutesOf.TryGetValue(routes[i].Holder, out var l)) kwRoutesOf[routes[i].Holder] = l = new List<int>();
                l.Add(i);
            }
            kwRoutesEpoch = epoch;
        }
        return kwRoutesOf.TryGetValue(holder, out var r) ? r : Array.Empty<int>();
    }

    /// <summary>A hash of a court's lands (the provinces it owns, ascending).</summary>
    ulong LandsKey(int court)
    {
        var own = ProvincesOf(court);
        ulong h = 14695981039346656037UL ^ (ulong)own.Count;
        foreach (int p in own) { h ^= (uint)p; h *= 1099511628211UL; }
        return h;
    }

    /// <summary>Whether a slot still holds this court's view: same epoch, seat and culture, and the same lands (looked at
    /// again only when some owner has changed).</summary>
    bool SlotFresh(KwCourtSlot s, int court, int epoch)
    {
        var co = State.Countries[court];
        if (s.Court != court || s.Epoch != epoch || s.Capital != co.Capital || s.Culture != co.PrimaryCulture) return false;
        if (s.Owners == OwnerVersion) return true;
        if (LandsKey(court) != s.Lands) return false;
        s.Owners = OwnerVersion;
        return true;
    }

    void Stamp(KwCourtSlot s, int court, int epoch)
    {
        var co = State.Countries[court];
        s.Court = court; s.Epoch = epoch; s.Owners = OwnerVersion; s.Lands = LandsKey(court); s.Capital = co.Capital; s.Culture = co.PrimaryCulture;
    }

    /// <summary>A community's view (its own entries, routes and markets' contact), kept until the known world changes.
    /// Read only.</summary>
    public KnownView CommunityView(int culture)
    {
        var units = KnownUnits;
        if (!KnownWorldOn || culture < 0 || culture >= Data.Cultures.Count) return new KnownView(units.Count);
        int epoch = KwEpoch();
        if (kwCultureViews.Length != Data.Cultures.Count) { kwCultureViews = new KnownView?[Data.Cultures.Count]; kwCultureEpoch = new int[Data.Cultures.Count]; }
        if (kwCultureViews[culture] is { } v && kwCultureEpoch[culture] == epoch) return v;
        v = kwCultureViews[culture] ?? new KnownView(units.Count);
        v.Clear();
        CommunityInto(culture, v, KnownVia.Own, false);
        kwCultureViews[culture] = v;
        kwCultureEpoch[culture] = epoch;
        return v;
    }

    /// <summary>
    /// A court's view (design §1.2) but for its ties: the best of its regular contact, its own entries and routes, the
    /// views of the communities based in its realm (its primary culture's merchants, and those present at its own
    /// markets by its own people), and, at report at most, of the foreign merchants resident at its markets.
    /// </summary>
    void ComposeCourt(int court, KnownView v)
    {
        CourtContact(court, v);
        int h = KwHolder(KnownHolderKind.Court, court, false);
        if (h >= 0)
        {
            foreach (ulong e in State.KnownWorld!.Holders[h].Entries) v.Offer(e, KnownVia.Own, -1);
            RoutesInto(h, v, KnownVia.Route, false);
        }
        var (based, foreign) = CommunitiesOf(court);
        foreach (int c in based) v.Merge(CommunityView(c), KnownVia.Community, c, false);
        foreach (int c in foreign) v.Merge(CommunityView(c), KnownVia.Foreign, c, true);
    }

    /// <summary>A court's view with the dates and sources of what it knows (for the map's hover, refusals and reports;
    /// its ties are read apart, <see cref="Knows"/>). The last court's is kept. Read only.</summary>
    public KnownView KnownViewOf(int court)
    {
        var units = KnownUnits;
        if (!KnownWorldOn || court < 0 || court >= State.Countries.Count) return new KnownView(units.Count);
        int epoch = KwEpoch();
        var s = kwFull;
        if (s.View != null && s.View.Grade.Length == units.Count && SlotFresh(s, court, epoch)) return s.View;
        s.View = new KnownView(units.Count); // a new one: a caller may still hold the last
        ComposeCourt(court, s.View);
        Stamp(s, court, epoch);
        return s.View;
    }

    /// <summary>The grade of every unit in a court's view (what decisions read), kept per court until the known world,
    /// its lands, its seat or its culture change.</summary>
    byte[] CourtGrades(int court)
    {
        var units = KnownUnits;
        int epoch = KwEpoch();
        if (kwCourts.Length < State.Countries.Count) Array.Resize(ref kwCourts, State.Countries.Count);
        var s = kwCourts[court] ??= new KwCourtSlot();
        if (s.Grade.Length == units.Count && SlotFresh(s, court, epoch)) return s.Grade;
        KnownView v;
        if (kwFull.View != null && kwFull.View.Grade.Length == units.Count && SlotFresh(kwFull, court, epoch)) v = kwFull.View;
        else
        {
            v = kwScratch is { } k && k.Grade.Length == units.Count ? k : kwScratch = new KnownView(units.Count);
            v.Clear();
            ComposeCourt(court, v);
        }
        if (s.Grade.Length != units.Count) s.Grade = new byte[units.Count];
        for (int u = 0; u < s.Grade.Length; u++) s.Grade[u] = (byte)v.Grade[u];
        Stamp(s, court, epoch);
        return s.Grade;
    }

    /// <summary>The communities a court hears: based in its realm (full grade) and foreign ones resident at its markets.</summary>
    public (List<int> Based, List<int> Foreign) CommunitiesOf(int court)
    {
        var based = new SortedSet<int>();
        var foreign = new SortedSet<int>();
        if (court < 0 || court >= State.Countries.Count) return (new List<int>(), new List<int>());
        if (State.Countries[court].PrimaryCulture is int pc and >= 0 && pc < Data.Cultures.Count && !NoCommunity()[pc]) based.Add(pc);
        var pr = Presence();
        foreach (int p in ProvincesOf(court))
        {
            if (!pr.AtTown.TryGetValue(p, out int m)) continue;
            for (int i = 0; i < pr.Cultures[m].Length; i++)
                (pr.Subjects[m][i] ? based : foreign).Add(pr.Cultures[m][i]);
        }
        foreign.ExceptWith(based);
        return (based.ToList(), foreign.ToList());
    }

    /// <summary>The markets where a culture's merchants were at the last pass (their towns, ascending; empty while the
    /// known world is off).</summary>
    public IReadOnlyList<int> KnownMarketsOf(int culture)
    {
        if (!KnownWorldOn || culture < 0 || culture >= Presence().MarketsOf.Length) return Array.Empty<int>();
        var pr = Presence();
        var towns = pr.MarketsOf[culture].Select(m => pr.Town[m]).ToList();
        towns.Sort();
        return towns;
    }

    /// <summary>
    /// What a court knows of a province (the seam for frontiers, orders and the AI): the grade of its unit, or of the
    /// sea off it if the coast is known better (design §1.1); its own land is charted, and a realm it is tied to
    /// (alliance, homage, tribute, war) known at report at least. Chart for everything while the known world is off, so
    /// callers may ask unconditionally.
    /// </summary>
    public KnownGrade Knows(int court, int province) => KnowsAt(court, province, true);

    /// <summary><see cref="Knows"/>, with the tie's report left out unless <paramref name="ties"/> (a caller that needs
    /// more than a report need not look for one).</summary>
    KnownGrade KnowsAt(int court, int province, bool ties)
    {
        if (!KnownWorldOn) return KnownGrade.Chart;
        if (province < 0 || province >= Map.Count || court < 0 || court >= State.Countries.Count) return KnownGrade.Unknown;
        int owner = State.Provinces[province].Owner;
        if (owner == court) return KnownGrade.Chart;
        var g = GradeIn(CourtGrades(court), province);
        if (ties && g < KnownGrade.Report && owner >= 0 && TieWith(court, owner) != null) g = KnownGrade.Report;
        return g;
    }

    KnownGrade GradeIn(byte[] grades, int province)
    {
        var units = KnownUnits;
        var g = (KnownGrade)grades[units.UnitOf[province]];
        if (g < KnownGrade.Chart && !Map.Provinces[province].Sea)
            foreach (int q in Map.Provinces[province].Neighbors)
                if (Map.Provinces[q].Sea && (KnownGrade)grades[units.UnitOf[q]] > g) g = (KnownGrade)grades[units.UnitOf[q]];
        return g;
    }

    /// <summary>A province's grade in a view: its unit's, or the best sea zone's off its coast if higher.</summary>
    public KnownGrade GradeAt(KnownView v, int province)
    {
        var units = KnownUnits;
        var g = v.Grade[units.UnitOf[province]];
        if (!Map.Provinces[province].Sea)
            foreach (int q in Map.Provinces[province].Neighbors)
                if (Map.Provinces[q].Sea && v.Grade[units.UnitOf[q]] > g) g = v.Grade[units.UnitOf[q]];
        return g;
    }

    public static string GradeName(KnownGrade g) => g switch
    {
        KnownGrade.Rumour => "rumour", KnownGrade.Report => "report", KnownGrade.Itinerary => "itinerary", KnownGrade.Chart => "chart", _ => "unknown",
    };

    /// <summary>How a court knows a province, for the map's hover: grade, date and age, who brought it, hands, holder then.</summary>
    public List<string> KnownReason(int court, int province)
    {
        var lines = new List<string>();
        if (!KnownWorldOn || province < 0 || province >= Map.Count || court < 0 || court >= State.Countries.Count) return lines;
        var units = KnownUnits;
        var v = KnownViewOf(court);
        int u = units.UnitOf[province];
        var g = v.Grade[u];
        var gp = GradeAt(v, province);
        string unitName = units.Name[u];
        int owner = State.Provinces[province].Owner;
        if (Knows(court, province) > gp)
        {
            lines.Add($"{unitName}: {GradeName(Knows(court, province))}, through our {TieWith(court, owner)} with {CountryName(owner)}");
            if (gp == KnownGrade.Unknown) return lines;
            lines.Add($"besides: {GradeName(gp)}");
        }
        if (g == KnownGrade.Unknown && gp == KnownGrade.Unknown) { lines.Add($"{unitName}: unknown to {CountryName(court)}"); return lines; }
        if (gp > g)
        {
            // Known as coast from the sea off it.
            int best = BestSeaOff(v, province);
            lines.Add($"{unitName}: {GradeName(gp)} of the coast (from {ProvinceName(best)}), {GradeName(g)} inland");
            u = units.UnitOf[best];
        }
        int month = v.AsOf[u], age = KnownMonth - month;
        string when = v.Via[u] == KnownVia.Contact || age <= 0 ? "news of this year" : $"news of {KnownYear(month)} ({AgeText(age)} old)";
        if (gp <= g) lines.Add($"{unitName}: {GradeName(g)}, {when}");
        else lines.Add(when);
        lines.Add(Brought(v, u));
        if (v.Hops[u] > 0) lines.Add($"passed through {v.Hops[u]} hand{(v.Hops[u] > 1 ? "s" : "")} at markets");
        if (!units.IsSea(u) && v.Via[u] != KnownVia.Contact && KnownHolderAsOf(u, month) is int then and >= 0 && then < State.Countries.Count)
            lines.Add($"held then by {CountryName(then)}" + (State.Provinces[units.Seat[u]].Owner != then ? $" (now {CountryName(State.Provinces[units.Seat[u]].Owner)})" : ""));
        return lines;
    }

    /// <summary>The sea zone off a coast that a view knows best.</summary>
    int BestSeaOff(KnownView v, int province)
    {
        var units = KnownUnits;
        int best = -1;
        foreach (int q in Map.Provinces[province].Neighbors)
            if (Map.Provinces[q].Sea && (best < 0 || v.Grade[units.UnitOf[q]] > v.Grade[units.UnitOf[best]])) best = q;
        return best;
    }

    /// <summary>Where, how fresh and who brought it, in one line (for refusals): "Niani (news of 1335 (2 years old);
    /// Majorcan merchants resident at its markets (report at most); ...)".</summary>
    string KnownHow(KnownView v, int province)
    {
        var units = KnownUnits;
        int u = units.UnitOf[province];
        string name = units.Name[u];
        if (GradeAt(v, province) > v.Grade[u] && BestSeaOff(v, province) is int z and >= 0) { u = units.UnitOf[z]; name += $" (its coast, from {ProvinceName(z)})"; }
        int month = v.AsOf[u], age = KnownMonth - month;
        if (v.Via[u] == KnownVia.Contact) return $"{name} (by regular contact)";
        string when = age <= 0 ? "news of this year" : $"news of {KnownYear(month)}, {AgeText(age)} old";
        return $"{name} ({when}; {Brought(v, u)})";
    }

    static string AgeText(int months) => months < 12 ? $"{months} month{(months == 1 ? "" : "s")}" : $"{months / 12} year{(months / 12 == 1 ? "" : "s")}";

    string CultureName(int c) => c >= 0 && c < Data.Cultures.Count ? Data.Cultures[c].Name : "unknown";

    string Brought(KnownView v, int u)
    {
        var kw = State.KnownWorld!;
        string who = v.Via[u] switch
        {
            KnownVia.Contact => "regular contact: its own land and seas, its neighbours, its couriers and trade links, its ties",
            KnownVia.Own => "the court's own knowledge",
            KnownVia.Route => "a route it holds",
            KnownVia.Community => $"its own {CultureName(v.ViaId[u])} merchants",
            KnownVia.Foreign => $"{CultureName(v.ViaId[u])} merchants resident at its markets (report at most)",
            _ => "",
        };
        int lin = v.Lineage[u];
        if (lin == RegularContactLineage && v.Via[u] is KnownVia.Community or KnownVia.Foreign) return who + ", from the markets where they trade";
        if (lin == RegularContactLineage || lin >= kw.Lineages.Count) return who;
        var l = kw.Lineages[lin];
        string src = l.Kind switch
        {
            KnownSource.Talk => $"told by {(l.Holder >= 0 && l.Holder < kw.Holders.Count ? CultureName(kw.Holders[l.Holder].Id) : "merchants")} merchants at {(l.Province >= 0 ? ProvinceName(l.Province) : "a market")}",
            KnownSource.Tie => "a tie of the start",
            KnownSource.Trade => $"the trade: {l.Source}",
            KnownSource.Horizon => $"{l.Source}",
            _ => l.Source,
        };
        return $"{who}; {src}";
    }

    // ------------------------------------------------------------------ talk at shared markets

    readonly Dictionary<long, int> kwTalkLineage = new();
    KnownWorldState? kwTalkLineageFor;

    int TalkLineage(int speakerHolder, int town)
    {
        var kw = State.KnownWorld!;
        if (!ReferenceEquals(kwTalkLineageFor, kw))
        {
            kwTalkLineage.Clear();
            for (int i = 0; i < kw.Lineages.Count; i++)
                if (kw.Lineages[i].Kind == KnownSource.Talk) kwTalkLineage[((long)kw.Lineages[i].Holder << 32) | (uint)kw.Lineages[i].Province] = i;
            kwTalkLineageFor = kw;
        }
        long key = ((long)speakerHolder << 32) | (uint)town;
        if (kwTalkLineage.TryGetValue(key, out int lin)) return lin;
        lin = NewLineage(KnownSource.Talk, "", speakerHolder, town);
        kwTalkLineage[key] = lin;
        return lin;
    }

    static double TalkRoll(int key, int listener, int speaker, int unit)
    {
        ulong x = (ulong)(uint)key * 0x9E3779B97F4A7C15UL ^ (ulong)(uint)listener * 0xBF58476D1CE4E5B9UL ^ (ulong)(uint)speaker * 0x94D049BB133111EBUL ^ (ulong)(uint)unit << 32;
        x ^= x >> 30; x *= 0xBF58476D1CE4E5B9UL; x ^= x >> 27; x *= 0x94D049BB133111EBUL; x ^= x >> 31;
        return (x >> 11) * (1.0 / (1UL << 53));
    }

    /// <summary>
    /// Talk at shared markets (design §2.2): each community hears, from every community it meets at a market, the land
    /// it knows better, with chance <paramref name="share"/> an entry: at report at most, its date kept, one hand more,
    /// a rumour at max_hops (and no further). Routes and seas are not learned by talk. Everyone hears what the others knew
    /// at the start of the pass, so a report moves one market a year. <paramref name="key"/> keys the dice.
    /// </summary>
    void KnownTalk(double share, int key)
    {
        var pr = Presence();
        var units = KnownUnits;
        int nc = Data.Cultures.Count;
        int maxHops = Math.Clamp(D.KnownWorldMaxHops, 1, 3);
        // Holders for every community present (in culture order, so the list's order does not depend on the talk).
        for (int c = 0; c < nc; c++) if (pr.MarketsOf[c].Count > 0) State.KnownWorld!.Holders[KwHolder(KnownHolderKind.Community, c, true)].LastPresent = State.KnownWorld.Passes;
        var said = new List<ulong>?[nc];
        for (int c = 0; c < nc; c++)
        {
            if (pr.MarketsOf[c].Count == 0) continue;
            var v = new KnownView(units.Count);
            CommunityInto(c, v, KnownVia.Own, false);
            var list = new List<ulong>();
            for (int u = 0; u < units.Land; u++)
                if (v.Grade[u] != KnownGrade.Unknown && v.Hops[u] < maxHops) list.Add(v.Entry(u));
            said[c] = list;
        }
        var best = new ulong[units.Count];
        var touched = new List<int>();
        var heard = new KnownView(units.Count);
        var speakers = new SortedDictionary<int, int>();
        for (int l = 0; l < nc; l++)
        {
            if (pr.MarketsOf[l].Count == 0) continue;
            speakers.Clear();
            foreach (int m in pr.MarketsOf[l])
                foreach (int s in pr.Cultures[m])
                    if (s != l && !speakers.ContainsKey(s)) speakers[s] = m;
            if (speakers.Count == 0) continue;
            // What the listener knows now.
            Array.Clear(heard.Grade); Array.Clear(heard.AsOf); Array.Clear(heard.Hops);
            CommunityInto(l, heard, KnownVia.Own, false);
            int hl = KwHolder(KnownHolderKind.Community, l, true);
            foreach (var (s, m) in speakers)
            {
                int hs = KwHolder(KnownHolderKind.Community, s, true);
                int town = pr.Town[m];
                int lin = -1;
                foreach (ulong e in said[s]!)
                {
                    int u = KnownEntry.Unit(e);
                    int hops = KnownEntry.Hops(e) + 1;
                    var g = KnownEntry.Grade(e);
                    if (g > KnownGrade.Report) g = KnownGrade.Report;
                    if (hops >= maxHops) { g = KnownGrade.Rumour; hops = maxHops; }
                    int asOf = KnownEntry.AsOf(e);
                    var hg = heard.Grade[u];
                    if (g < hg || (g == hg && (asOf < heard.AsOf[u] || (asOf == heard.AsOf[u] && hops >= heard.Hops[u])))) continue;
                    if (share < 1 && TalkRoll(key, l, s, u) >= share) continue;
                    int el = KnownEntry.Lineage(e);
                    if (el == RegularContactLineage) { if (lin < 0) lin = TalkLineage(hs, town); el = lin; }
                    ulong offer = KnownEntry.Make(u, g, asOf, el, hops);
                    if (best[u] == 0) touched.Add(u);
                    if (best[u] == 0 || Better(offer, best[u])) best[u] = offer;
                    heard.Offer(offer, KnownVia.Own, s);
                }
            }
            foreach (int u in touched) { Learn(hl, best[u]); best[u] = 0; }
            touched.Clear();
        }
    }
}
