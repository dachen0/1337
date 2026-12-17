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
}

public sealed partial class Simulation
{
    // ------------------------------------------------------------------ communities at markets

    sealed class KwPresence
    {
        /// <summary>Per market: cultures whose merchants are there, ascending, and whether by its own people (else a quarter).</summary>
        public int[][] Cultures = Array.Empty<int[]>();
        public bool[][] Subjects = Array.Empty<bool[]>();
        /// <summary>Per culture: markets where its merchants are, ascending.</summary>
        public List<int>[] MarketsOf = Array.Empty<List<int>>();
        /// <summary>Per market: the units its merchants know by regular contact, packed (unit and grade), by unit.</summary>
        public ulong[][] Contact = Array.Empty<ulong[]>();
    }

    KwPresence? kwPresence;
    int[] kwStamp = Array.Empty<int>(), kwOrigin = Array.Empty<int>();
    int kwStampNow;

    KwPresence Presence() => kwPresence ??= BuildPresence();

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

    KwPresence BuildPresence()
    {
        var pr = new KwPresence();
        int nc = Data.Cultures.Count;
        pr.MarketsOf = new List<int>[nc];
        for (int c = 0; c < nc; c++) pr.MarketsOf[c] = new List<int>();
        if (!MarketsOn || State.Markets is not { } ms) return pr;
        int nm = ms.List.Count;
        pr.Cultures = new int[nm][];
        pr.Subjects = new bool[nm][];
        pr.Contact = new ulong[nm][];
        int burg = Data.PopClasses.IndexOf("burghers");
        var none = NoCommunity();
        var share = new Dictionary<int, double>();
        var quarters = State.KnownWorld?.Quarters ?? new List<KnownQuarter>();
        var units = KnownUnits;
        var links = MarketLinks;
        var grade = new KnownGrade[units.Count];
        var touched = new List<int>();
        int now = KnownMonth;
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
            var cs = new List<int>();
            if (total > 0)
                foreach (var (c, s) in share)
                    if (s >= D.KnownWorldCommunityShare * total && c >= 0 && c < nc && !none[c]) cs.Add(c);
            cs.Sort();
            var subj = cs.Select(_ => true).ToList();
            foreach (var q in quarters)
                if (MarketOf(q.Province) == m && !cs.Contains(q.Culture) && !none[q.Culture])
                {
                    int at = cs.BinarySearch(q.Culture);
                    cs.Insert(~at, q.Culture); subj.Insert(~at, false);
                }
            pr.Cultures[m] = cs.ToArray();
            pr.Subjects[m] = subj.ToArray();
            foreach (int c in cs) pr.MarketsOf[c].Add(m);

            // The market's own world: its provinces and its sea (chart), the towns its links reach (itinerary).
            void Set(int u, KnownGrade g)
            {
                if (grade[u] == KnownGrade.Unknown) touched.Add(u);
                if (g > grade[u]) grade[u] = g;
            }
            foreach (int p in ProvincesOfMarket(m)) Set(units.UnitOf[p], KnownGrade.Chart);
            int port = PortOf(m);
            if (port >= 0) foreach (int z in SeaWithin(new[] { port }, D.KnownWorldNearSeaZones)) Set(units.UnitOf[z], KnownGrade.Chart);
            foreach (int li in LinksOfMarket(m))
                if (Market(links[li].Other(m)) is { } far) Set(units.UnitOf[far.Town], KnownGrade.Itinerary);
            touched.Sort();
            var arr = new ulong[touched.Count];
            for (int i = 0; i < arr.Length; i++) { arr[i] = KnownEntry.Make(touched[i], grade[touched[i]], now, RegularContactLineage); grade[touched[i]] = KnownGrade.Unknown; }
            touched.Clear();
            pr.Contact[m] = arr;
        }
        return pr;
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
    /// and the towns its own markets trade with (itinerary); the seats of the realms it has a tie, treaty or war with
    /// (report). Dated now; derived, never stored.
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
        if (MarketsOn && State.Markets is { } ms)
        {
            var links = MarketLinks;
            for (int m = 0; m < ms.List.Count; m++)
            {
                if (State.Provinces[ms.List[m].Town].Owner != c) continue;
                foreach (int li in LinksOfMarket(m))
                    if (Market(links[li].Other(m)) is { } far) Set(far.Town, KnownGrade.Itinerary);
            }
        }
        foreach (int o in KnownTiesOf(c))
            if (State.Countries[o].Capital is int oc and >= 0) Set(oc, KnownGrade.Report);
    }

    /// <summary>The realms a court has a tie, treaty or war with (vassalage, alliance, tribute, war).</summary>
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

    // ------------------------------------------------------------------ views

    /// <summary>A community's view: its own entries, its routes, its markets' regular contact.</summary>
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
        for (int i = 0; i < kw.Routes.Count; i++)
        {
            var r = kw.Routes[i];
            if (r.Holder != holder) continue;
            var g = capAtReport && r.Grade > KnownGrade.Report ? KnownGrade.Report : r.Grade;
            foreach (int u in r.Units) v.Offer(KnownEntry.Make(u, g, r.AsOf, r.Lineage), via, via == KnownVia.Route ? i : kw.Holders[holder].Id);
        }
    }

    readonly Dictionary<int, KnownView> kwViewCache = new();
    int kwViewOwners = -1;

    /// <summary>
    /// A court's view (design §1.2): the best of its regular contact, its own entries and routes, the entries, routes
    /// and markets of the communities based in its realm (its primary culture's merchants, and those present at its own
    /// markets by its own people), and, at report at most, what foreign merchants resident at its markets know. Cached
    /// until the next yearly pass or a change of owners.
    /// </summary>
    public KnownView KnownViewOf(int court)
    {
        var units = KnownUnits;
        if (!KnownWorldOn || court < 0 || court >= State.Countries.Count) return new KnownView(units.Count);
        if (kwViewOwners != OwnerVersion) { kwViewCache.Clear(); kwViewOwners = OwnerVersion; }
        if (kwViewCache.TryGetValue(court, out var cached)) return cached;
        var v = new KnownView(units.Count);
        CourtContact(court, v);
        int h = KwHolder(KnownHolderKind.Court, court, false);
        if (h >= 0)
        {
            foreach (ulong e in State.KnownWorld!.Holders[h].Entries) v.Offer(e, KnownVia.Own, -1);
            RoutesInto(h, v, KnownVia.Route, false);
        }
        var (based, foreign) = CommunitiesOf(court);
        foreach (int c in based) CommunityInto(c, v, KnownVia.Community, false);
        foreach (int c in foreign) CommunityInto(c, v, KnownVia.Foreign, true);
        if (kwViewCache.Count > 64) kwViewCache.Clear();
        kwViewCache[court] = v;
        return v;
    }

    /// <summary>The communities a court hears: based in its realm (full grade) and foreign ones resident at its markets.</summary>
    public (List<int> Based, List<int> Foreign) CommunitiesOf(int court)
    {
        var based = new SortedSet<int>();
        var foreign = new SortedSet<int>();
        if (court >= 0 && court < State.Countries.Count && State.Countries[court].PrimaryCulture is int pc and >= 0 && !NoCommunity()[pc]) based.Add(pc);
        var pr = Presence();
        if (State.Markets is { } ms)
            for (int m = 0; m < pr.Cultures.Length; m++)
            {
                if (State.Provinces[ms.List[m].Town].Owner != court) continue;
                for (int i = 0; i < pr.Cultures[m].Length; i++)
                    (pr.Subjects[m][i] ? based : foreign).Add(pr.Cultures[m][i]);
            }
        foreign.ExceptWith(based);
        return (based.ToList(), foreign.ToList());
    }

    /// <summary>The markets where a culture's merchants are (ascending; empty while the known world is off).</summary>
    public IReadOnlyList<int> KnownMarketsOf(int culture) =>
        KnownWorldOn && culture >= 0 && culture < Presence().MarketsOf.Length ? Presence().MarketsOf[culture] : Array.Empty<int>();

    /// <summary>A community's view (its own entries, routes and markets' contact).</summary>
    public KnownView CommunityView(int culture)
    {
        var v = new KnownView(KnownUnits.Count);
        if (KnownWorldOn) CommunityInto(culture, v, KnownVia.Own, false);
        return v;
    }

    /// <summary>
    /// What a court knows of a province (the seam for frontiers, orders and the AI; stage KW1 makes them ask it): the
    /// grade of its unit, or of the sea off it if the coast is known better (design §1.1). Chart for everything while
    /// the known world is off, so callers may ask unconditionally.
    /// </summary>
    public KnownGrade Knows(int court, int province)
    {
        if (!KnownWorldOn) return KnownGrade.Chart;
        if (province < 0 || province >= Map.Count) return KnownGrade.Unknown;
        return GradeAt(KnownViewOf(court), province);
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
        if (!KnownWorldOn || province < 0 || province >= Map.Count) return lines;
        var units = KnownUnits;
        var v = KnownViewOf(court);
        int u = units.UnitOf[province];
        var g = v.Grade[u];
        var gp = GradeAt(v, province);
        string unitName = units.Name[u];
        if (g == KnownGrade.Unknown && gp == KnownGrade.Unknown) { lines.Add($"{unitName}: unknown to {CountryName(court)}"); return lines; }
        if (gp > g)
        {
            // Known as coast from the sea off it.
            int best = -1;
            foreach (int q in Map.Provinces[province].Neighbors)
                if (Map.Provinces[q].Sea && (best < 0 || v.Grade[units.UnitOf[q]] > v.Grade[units.UnitOf[best]])) best = q;
            lines.Add($"{unitName}: {GradeName(gp)} of the coast (from {ProvinceName(best)}), {GradeName(g)} inland");
            u = units.UnitOf[best];
            g = gp;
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
                int town = State.Markets!.List[m].Town;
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
