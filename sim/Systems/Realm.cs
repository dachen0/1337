using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// The realm (docs/design/realm.md): every country is a crown domain plus lordships held by houses. This file has
/// the lookups, the setup at new game (realm types, the domain, lordships and their houses), the scheduled events
/// (each lord's decisions twice a year, each country's monthly realm upkeep), holdings following changes of owner,
/// inheritance and escheat, and the lords' money and building. Grip and the split of the take are in
/// RealmGrip.cs, loyalty in RealmLoyalty.cs, defection and revolt in RealmConflict.cs, crown actions in RealmCrown.cs.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Bumped whenever holders, lords or their loyalty change in a way the interface shows.</summary>
    public int RealmVersion;

    List<int>?[] lordHoldings = Array.Empty<List<int>?>();
    List<int>?[] countryLords = Array.Empty<List<int>?>();
    int[] houseLord = Array.Empty<int>();
    bool[] houseHeldLordship = Array.Empty<bool>();
    bool realmDirty = true;
    int realmSeenOwnership = -1;
    /// <summary>True while the new game's family history is simulated: lordships are planned but not yet held.</summary>
    bool realmPrehistory;
    List<(int Lord, List<int> Provinces)>? plannedLordships;

    void RealmChanged()
    {
        realmDirty = true;
        RealmVersion++;
    }

    void EnsureRealmCache()
    {
        var lords = State.Realm.Lords;
        int nl = lords.Count, nc = State.Countries.Count, nh = State.Houses.Count;
        if (!realmDirty && lordHoldings.Length == nl && countryLords.Length == nc && houseLord.Length == nh) return;
        // New lists at each rebuild (a caller may be walking last version's), made only where there is something to list;
        // the house arrays, read only through this class, are reused.
        lordHoldings = new List<int>?[nl];
        countryLords = new List<int>?[nc];
        if (houseLord.Length != nh) { houseLord = new int[nh]; houseHeldLordship = new bool[nh]; }
        else Array.Clear(houseHeldLordship);
        Array.Fill(houseLord, -1);
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            int h = State.Provinces[p].Holder;
            if (h >= 0 && h < nl) (lordHoldings[h] ??= new List<int>()).Add(p);
        }
        foreach (var l in lords)
        {
            if (l.House >= 0 && l.House < nh) houseHeldLordship[l.House] = true;
            if (!l.Alive) continue;
            if (l.Realm >= 0 && l.Realm < nc) (countryLords[l.Realm] ??= new List<int>()).Add(l.Id);
            if (l.House >= 0 && l.House < nh && houseLord[l.House] < 0) houseLord[l.House] = l.Id;
        }
        realmDirty = false;
    }

    // ------------------------------------------------------------------ lookups

    public Lord? LordById(int id) => id >= 0 && id < State.Realm.Lords.Count ? State.Realm.Lords[id] : null;

    /// <summary>Provinces a lord holds, by id.</summary>
    public IReadOnlyList<int> HoldingsOf(int lordId)
    {
        EnsureRealmCache();
        return lordId >= 0 && lordId < lordHoldings.Length ? lordHoldings[lordId] ?? (IReadOnlyList<int>)Array.Empty<int>() : Array.Empty<int>();
    }

    /// <summary>Living lords of a country, by id.</summary>
    public IReadOnlyList<int> LordsOf(int country)
    {
        EnsureRealmCache();
        return country >= 0 && country < countryLords.Length ? countryLords[country] ?? (IReadOnlyList<int>)Array.Empty<int>() : Array.Empty<int>();
    }

    /// <summary>The living lordship a house holds, or null.</summary>
    public Lord? LordOfHouse(int house)
    {
        EnsureRealmCache();
        return house >= 0 && house < houseLord.Length && houseLord[house] >= 0 ? State.Realm.Lords[houseLord[house]] : null;
    }

    /// <summary>The lord holding a province, or null for the crown's domain.</summary>
    public Lord? HolderOf(int p) => LordById(State.Provinces[p].Holder);

    /// <summary>The person holding a lordship: its house's head.</summary>
    public Character? LordHead(Lord l) => Ch(HouseById(l.House)?.Head ?? -1);

    /// <summary>Realm information of a country (created with the default type for countries made during the game).</summary>
    public CountryRealm RealmOf(int c)
    {
        var list = State.Realm.Countries;
        while (list.Count <= c) list.Add(new CountryRealm { Type = DefaultRealmType().Id });
        return list[c];
    }

    public RealmTypeDef RealmType(int c)
    {
        var cr = RealmOf(c);
        if (realmTypeCache.Length <= c) Array.Resize(ref realmTypeCache, State.Countries.Count + 16);
        var t = realmTypeCache[c];
        if (t != null && t.Id == cr.Type) return t;
        return realmTypeCache[c] = Data.RealmTypes.TryGet(cr.Type, out var def) ? def : DefaultRealmType();
    }

    RealmTypeDef?[] realmTypeCache = Array.Empty<RealmTypeDef?>();

    RealmTypeDef DefaultRealmType()
    {
        RealmTypeDef? best = null;
        foreach (var t in Data.RealmTypes.All)
            if (best == null || t.Weight > best.Weight) best = t;
        return best!;
    }

    /// <summary>"House Arnaud (Brisel)": the house and its seat.</summary>
    public string LordName(Lord l) => $"House {HouseName(l.House)} of {ProvinceName(l.Seat)}";

    /// <summary>Share of the realm's people living on the crown's own land.</summary>
    public double DomainShare(int c)
    {
        double all = 0, domain = 0;
        foreach (int p in ProvincesOf(c))
        {
            double pop = TotalPop(p);
            all += pop;
            if (State.Provinces[p].Holder < 0) domain += pop;
        }
        return all > 0 ? domain / all : 1;
    }

    // ------------------------------------------------------------------ new game

    /// <summary>
    /// Called by the character generator once the ruling houses exist, before the family history before the start
    /// is simulated: gives every country a realm type, plans the crown's domain and the lordships, and founds a house
    /// for each lordship so that lord houses start with grown family trees.
    /// </summary>
    internal void PlanRealms()
    {
        realmPrehistory = true;
        plannedLordships = new();
        AssignRealmTypes();
        HistoryRealmTypes(); // a world's own realm types (history/realms.json, StartHistory.cs); none in the fictional world
        foreach (var country in State.Countries)
        {
            var rt = RealmType(country.Id);
            // A world's own lordships (history/lordships.json, StartHistory.cs) and crown land come first; the cut below
            // covers only the land they leave. Both are null in the fictional world.
            var (historyTaken, historyCrown, historyShare) = PlanHistoryLordships(country.Id, rt);
            foreach (var provinces in PartitionRealm(country.Id, rt, historyTaken, historyCrown, historyShare))
            {
                int seat = provinces[0];
                foreach (int p in provinces)
                    if (TotalPop(p) > TotalPop(seat) || (TotalPop(p) == TotalPop(seat) && p < seat)) seat = p;
                var (culture, religion) = MajorityOf(seat);
                if (culture < 0) { culture = country.PrimaryCulture; religion = country.Religion; }
                var founder = Generator.FoundHouse(country.Id, CR.Generation.FounderMinAge, CR.Generation.FounderMaxAge, culture, religion);
                var lord = NewLord(founder.House, country.Id, seat, rt);
                plannedLordships.Add((lord.Id, provinces));
            }
        }
    }

    /// <summary>Called when the new game reaches its start date: the planned lordships take up their lands.</summary>
    internal void StartRealms()
    {
        if (plannedLordships == null) PlanRealms();
        foreach (var (id, provinces) in plannedLordships!)
        {
            var l = State.Realm.Lords[id];
            var head = LordHead(l);
            if (head == null || head.Female || head.Church)
            {
                // The house died out before the start: a new house holds the lands.
                var (culture, religion) = (HouseById(l.House)?.Culture ?? 0, HouseById(l.House)?.Religion ?? 0);
                var founder = Generator.FoundHouse(l.Realm, 25, 50, culture, religion);
                l.House = founder.House;
                head = founder;
            }
            l.Head = head.Id;
            l.Founded = State.Day;
            foreach (int p in provinces) State.Provinces[p].Holder = id;
        }
        plannedLordships = null;
        realmPrehistory = false;
        RealmChanged();
        foreach (var c in State.Countries) { RecomputeGrip(c.Id); RealmOf(c.Id).Levy = CrownLevyPool(c.Id); RealmOf(c.Id).CustomDomain = DomainShare(c.Id); }
        foreach (var l in State.Realm.Lords)
        {
            if (!l.Alive) continue;
            l.Compliance = RealmType(l.Realm).BaseCompliance;
            double income = LordIncome(l.Id);
            l.Levy = LevyPool(l.Id);
            l.LastIncome = income;
            l.Retinue = TargetRetinue(l, income);
            l.Treasury = income * 6;
        }
        foreach (var l in State.Realm.Lords)
        {
            if (!l.Alive) continue;
            // The realm of 1337 is settled: its lords' oaths are fresh while the crowns muster (the memory fades
            // as the crown's real strength and favours take over).
            Remember(l, "Swore fealty to the crown", RR.StartFealty);
            l.Loyalty = Loyalty(l);
            l.Compliance = TargetCompliance(l, l.Loyalty);
            ScheduleLord(l.Id);
        }
        foreach (var c in State.Countries) ScheduleRealmMonth(c.Id);
        TrimLordHouses();
        RealmChanged();
    }

    void ScheduleLord(int id) => Schedule(State.Day + 1 + (id * 7) % LordThinkDays, EventKind.LordThink, id);

    /// <summary>Lords take stock every half-year (staggered by id); wars are watched monthly by their crown.</summary>
    const int LordThinkDays = 180;
    const double LordThinkMonths = 6;
    void ScheduleRealmMonth(int c) => Schedule(State.Day + 1 + (c * 11) % 30, EventKind.GripRecompute, c);

    Lord NewLord(int house, int realm, int seat, RealmTypeDef rt)
    {
        var l = new Lord
        {
            Id = State.Realm.Lords.Count, House = house, Realm = realm, Seat = seat, Founded = State.Day,
            Compliance = rt.BaseCompliance, Head = HouseById(house)?.Head ?? -1,
        };
        l.Privileges.AddRange(rt.Privileges);
        State.Realm.Lords.Add(l);
        var h = HouseById(house);
        if (h != null) h.Realm = realm;
        RealmChanged();
        return l;
    }

    /// <summary>
    /// Realm types by culture, with variety: each culture prefers one type (drawn by weight), and most of its
    /// countries take it; the rest draw their own.
    /// </summary>
    void AssignRealmTypes()
    {
        var types = Data.RealmTypes.All;
        var preferred = new int[Data.Cultures.Count];
        for (int i = 0; i < preferred.Length; i++) preferred[i] = DrawType();
        foreach (var c in State.Countries)
        {
            int t = Rng.Chance(RR.RegionalTypeShare) && c.PrimaryCulture >= 0 && c.PrimaryCulture < preferred.Length ? preferred[c.PrimaryCulture] : DrawType();
            RealmOf(c.Id).Type = types[t].Id;
        }

        int DrawType()
        {
            double total = 0;
            foreach (var t in types) total += Math.Max(0, t.Weight);
            double x = Rng.NextDouble() * total;
            for (int i = 0; i < types.Count; i++)
            {
                x -= Math.Max(0, types[i].Weight);
                if (x < 0) return i;
            }
            return 0;
        }
    }

    /// <summary>
    /// Splits a country into the crown's domain (grown from the capital until it holds the realm type's share of the
    /// people) and lordships: seeds spread far apart, each growing over the land nearest to it, some faster than others
    /// (great magnates and small lords), so holdings are contiguous where the land allows. Returns the lordships.
    /// </summary>
    /// <param name="taken">Provinces already held by a world's own lordships: neither domain nor cut.</param>
    /// <param name="crown">Provinces that start in the domain whatever the share (a world's royal towns and castles).</param>
    /// <param name="domainShare">The domain's share of the people, instead of the realm type's.</param>
    List<List<int>> PartitionRealm(int c, RealmTypeDef rt, HashSet<int>? taken = null, HashSet<int>? crown = null, double? domainShare = null)
    {
        var result = new List<List<int>>();
        var country = State.Countries[c];
        var provinces = ProvincesOf(c);
        if (provinces.Count < RR.MinProvincesForLords || country.Capital < 0 || rt.MaxLords <= 0) return result;
        bool Mine(int p) => Map.Provinces[p].Sea || State.Provinces[p].Owner == c;

        double total = 0;
        foreach (int p in provinces) total += TotalPop(p);
        GripSearch(new[] { country.Capital }, 1e9, Mine);
        var fromCapital = new Dictionary<int, double>();
        var order = new List<int>();
        foreach (int p in gReached)
            if (!Map.Provinces[p].Sea) { order.Add(p); fromCapital[p] = gDist[p]; }
        var domain = new HashSet<int>();
        double domainPop = 0;
        if (taken != null || crown != null)
        {
            // The capital and the crown's own land first; then the domain grows over what no lordship holds.
            foreach (int p in order)
                if ((p == country.Capital || crown?.Contains(p) == true) && taken?.Contains(p) != true && domain.Add(p)) domainPop += TotalPop(p);
        }
        foreach (int p in order)
        {
            if (taken != null && taken.Contains(p)) continue;
            if (domain.Contains(p)) continue;
            if (domain.Count > 0 && domainPop >= (domainShare ?? rt.DomainShare) * total) break;
            if (taken == null && domain.Count >= provinces.Count - 1) break;
            domain.Add(p);
            domainPop += TotalPop(p);
        }
        var rest = new List<int>();
        foreach (int p in provinces) if (!domain.Contains(p) && fromCapital.ContainsKey(p) && taken?.Contains(p) != true) rest.Add(p);
        if (rest.Count == 0) return result;
        int k = Math.Clamp((int)Math.Round(rest.Count / rt.ProvincesPerLord), 1, Math.Min(rt.MaxLords, rest.Count));

        // Seeds far from the capital and from each other.
        var minDist = new Dictionary<int, double>();
        foreach (int p in rest) minDist[p] = fromCapital[p];
        var seeds = new List<int>();
        var restSet = new HashSet<int>(rest);
        for (int i = 0; i < k; i++)
        {
            int best = -1;
            double bestD = -1;
            foreach (int p in rest)
            {
                if (seeds.Contains(p)) continue;
                double dd = minDist[p] * Rng.Range(0.85, 1.15);
                if (dd > bestD) { bestD = dd; best = p; }
            }
            if (best < 0) break;
            seeds.Add(best);
            GripSearch(new[] { best }, 1e9, Mine);
            foreach (int p in rest)
            {
                double dd = GripDistance(p);
                if (dd < minDist[p]) minDist[p] = dd;
            }
        }

        // Weighted growth: each seed spreads over the remaining land at its own pace.
        var weight = new double[seeds.Count];
        for (int i = 0; i < weight.Length; i++) weight[i] = Math.Exp(rt.SizeSpread * Rng.Gaussian() * 0.6);
        var owner = new Dictionary<int, int>();
        var cost = new Dictionary<int, double>();
        var done = new HashSet<int>();
        var queue = new PriorityQueue<int, double>();
        for (int i = 0; i < seeds.Count; i++)
        {
            owner[seeds[i]] = i;
            cost[seeds[i]] = 0;
            queue.Enqueue(seeds[i], 0);
        }
        while (queue.TryDequeue(out int cur, out double d))
        {
            if (!done.Add(cur) || d > cost[cur]) continue;
            int o = owner[cur];
            var pd = Map.Provinces[cur];
            for (int j = 0; j < pd.Neighbors.Length; j++)
            {
                int nb = pd.Neighbors[j];
                if (done.Contains(nb)) continue;
                bool sea = Map.Provinces[nb].Sea;
                if (!sea && !restSet.Contains(nb)) continue;
                double step = pd.NeighborDays[j] * (sea || pd.Sea ? 3 : 1) / weight[o];
                double nd = d + step;
                if (!cost.TryGetValue(nb, out var old) || nd < old)
                {
                    cost[nb] = nd;
                    owner[nb] = o;
                    queue.Enqueue(nb, nd);
                }
            }
        }
        var groups = new List<int>[seeds.Count];
        for (int i = 0; i < groups.Length; i++) groups[i] = new List<int>();
        foreach (int p in rest)
            if (owner.TryGetValue(p, out int o)) groups[o].Add(p);
        foreach (var g in groups)
            if (g.Count > 0) { g.Sort(); result.Add(g); }
        return result;
    }

    // ------------------------------------------------------------------ scheduled events

    /// <summary>Runs an event handler under its own profiler section (the time is also inside "events").</summary>
    void RunTimed(string section, int arg, Action<int> handler)
    {
        if (Profiler == null) { handler(arg); return; }
        long t = System.Diagnostics.Stopwatch.GetTimestamp();
        handler(arg);
        Profiler(section, System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds);
    }

    /// <summary>A lord's decisions, twice a year (EventKind.LordThink).</summary>
    void OnLordThink(int id)
    {
        var l = LordById(id);
        if (l == null || !l.Alive) return;
        Schedule(State.Day + LordThinkDays, EventKind.LordThink, id);
        LordReckoning(l);
    }

    /// <summary>
    /// A country's monthly realm upkeep (EventKind.GripRecompute): grip from the seats, whether the lords pay the war
    /// rate, the fate of a rebellion, and the AI ruler's dealings with its lords.
    /// </summary>
    void OnRealmMonth(int c)
    {
        if (c < 0 || c >= State.Countries.Count || !State.Countries[c].Alive) return;
        Schedule(State.Day + 30, EventKind.GripRecompute, c);
        KeepCapitalInDomain(c);
        RecomputeGrip(c);
        var cr = RealmOf(c);
        if ((State.Day / 30 + c) % 3 == 0 || cr.Levy <= 0) cr.Levy = CrownLevyPool(c);
        UpdateWarRate(c);
        if (AtWarAny(c))
            foreach (int id in LordsOf(c).ToArray())
                if (State.Realm.Lords[id] is { Alive: true } l && l.Realm == c) LordAtWar(l, l.Loyalty);
        CheckRebellion(c);
        CheckOrphanedRising(c);
        if (!IsPlayer(c)) CrownAi(c);
    }

    /// <summary>
    /// The crown sits on its own land: when its capital has moved into a lordship (after a loss), the capital
    /// becomes domain; the lord keeps the rest (moving its seat if it sat there) or, with nothing else, is landless.
    /// </summary>
    void KeepCapitalInDomain(int c)
    {
        if (c < 0 || c >= State.Countries.Count || !State.Countries[c].Alive) return;
        int cap = State.Countries[c].Capital;
        if (cap < 0 || State.Provinces[cap].Holder < 0) return;
        var l = State.Realm.Lords[State.Provinces[cap].Holder];
        State.Provinces[cap].Holder = -1;
        RealmChanged();
        var rest = HoldingsOf(l.Id);
        if (rest.Count == 0) { EndLord(l, LordEnd.Landless); return; }
        if (l.Seat == cap) l.Seat = rest.OrderByDescending(TotalPop).ThenBy(p => p).First();
        Remember(l, $"The crown took {ProvinceName(cap)} for its seat", -5);
    }

    /// <summary>Daily: lordships follow changes of province owner (peace treaties, annexation, the console).</summary>
    void DailyRealm()
    {
        if (Date.IsFirstOfYear) TrimLordHouses();
        if (Date.Month == 12 && Date.Day == 1) RealmLedger();
        // A capital moved into a lordship (a loss, a peace) becomes domain the same day.
        foreach (var c in State.Countries)
            if (c.Alive && c.Capital >= 0 && State.Provinces[c.Capital].Holder >= 0) KeepCapitalInDomain(c.Id);
        if (OwnershipVersion == realmSeenOwnership) return;
        realmSeenOwnership = OwnershipVersion;
        SyncHoldings(); // returns after one pass over the provinces when no holding has changed hands
    }

    /// <summary>
    /// A lord holds land only in its own realm. When a lord's seat changes hands, the lord goes with it to the new
    /// owner (conquest changes the liege, not the lord), unless the new owner is the crown it rebelled against, which
    /// confiscates. Its lands left behind fall to their crown; lands of a lord ceded without its seat become the new
    /// owner's domain.
    /// </summary>
    void SyncHoldings()
    {
        var lords = State.Realm.Lords;
        var touched = new SortedSet<int>();
        List<int>? moved = null;
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            var ps = State.Provinces[p];
            if (ps.Holder < 0) continue;
            var l = lords[ps.Holder];
            if (l.Alive && ps.Owner == l.Realm) continue;
            (moved ??= new List<int>()).Add(ps.Holder);
        }
        if (moved == null) return;
        var seen = new HashSet<int>();
        foreach (int id in moved)
        {
            if (!seen.Add(id)) continue;
            var l = lords[id];
            touched.Add(l.Realm);
            if (!l.Alive)
            {
                foreach (int p in HoldingsOf(id).ToList()) { State.Provinces[p].Holder = -1; touched.Add(State.Provinces[p].Owner); }
                RealmChanged();
                continue;
            }
            int seatOwner = State.Provinces[l.Seat].Owner;
            if (seatOwner == l.Realm)
            {
                foreach (int p in HoldingsOf(id).ToList())
                {
                    var ps = State.Provinces[p];
                    if (ps.Owner == l.Realm) continue;
                    ps.Holder = -1;
                    touched.Add(ps.Owner);
                }
                RealmChanged();
                if (HoldingsOf(id).Count == 0) EndLord(l, LordEnd.Landless);
                continue;
            }
            int oldRealm = l.Realm;
            bool crushed = seatOwner >= 0 && (RealmOf(oldRealm).RebelFrom == seatOwner || l.DefectedFrom == seatOwner);
            var forfeit = HoldingsOf(id).ToList();
            foreach (int p in forfeit)
            {
                var ps = State.Provinces[p];
                if (crushed || ps.Owner != seatOwner) { ps.Holder = -1; touched.Add(ps.Owner); }
            }
            RealmChanged();
            if (crushed)
            {
                RealmOf(seatOwner).Confiscations++;
                EndLord(l, LordEnd.Confiscated);
                Patronage(seatOwner, forfeit, $"House {HouseName(l.House)}", price: false);
                if (IsPlayer(seatOwner)) Post(MessageKind.Good, $"The lands of {LordName(l)}, who turned against us, are confiscated into the domain.", seatOwner);
                continue;
            }
            if (seatOwner < 0 || HoldingsOf(id).Count == 0) { EndLord(l, LordEnd.Landless); continue; }
            if (HolderAnswers(l, seatOwner)) { touched.Add(seatOwner); continue; } // court step 4 (CourtStep4.cs): the bargain decides how he comes over, or that he leaves
            ChangeLiege(l, seatOwner, $"Conquered by {CountryName(seatOwner)}", -10);
            touched.Add(seatOwner);
            Post(MessageKind.Info, $"{LordName(l)} now holds its lands of {CountryName(seatOwner)}, which took them from {CountryName(oldRealm)}.", seatOwner, oldRealm);
        }
        foreach (int c in touched) if (c >= 0) { KeepCapitalInDomain(c); RecomputeGrip(c); }
    }

    /// <summary>A lord and its house go over to another realm with the lands it holds.</summary>
    void ChangeLiege(Lord l, int realm, string reason, double memory)
    {
        int old = l.Realm;
        l.Realm = realm;
        l.Memories.Clear();
        l.AbandonedWar = -1;
        l.RestiveSince = -1;
        if (memory != 0) Remember(l, reason, memory);
        l.Privileges.Clear();
        l.Privileges.AddRange(RealmType(realm).Privileges);
        KeepConfirmed(l, realm); // court step 3 (Commitments.cs): a privilege this crown confirmed to the lord survives the reset
        var house = HouseById(l.House);
        if (house != null)
        {
            house.Realm = realm;
            foreach (var c in State.Characters)
                if (c.Alive && c.House == house.Id && c.Country == old && RealmRuledBy(c.Id) < 0) MoveTo(c, realm);
            CharacterVersion++;
        }
        RealmChanged();
    }

    void EndLord(Lord l, LordEnd why)
    {
        if (!l.Alive) return;
        ChestOfEndedLord(l); // the ledger (MoneyLedgerBooks.cs): the chest passes with the lands to the crown; off, booked as before
        foreach (int p in HoldingsOf(l.Id).ToList()) State.Provinces[p].Holder = -1;
        l.End = why;
        l.EndDay = State.Day;
        l.Retinue = 0;
        RealmChanged();
    }

    // ------------------------------------------------------------------ inheritance and escheat

    /// <summary>
    /// Called by the character system after a house's head has died and the next head has been chosen. The
    /// lordship passes to the new head if he is a layman of the house (the male line); otherwise the house has died
    /// out in the male line and the lands escheat to the crown. Where grants are not hereditary they return to the
    /// crown at every death, and the crown decides whether to grant them again.
    /// </summary>
    internal void RealmOnHeadDied(Character dead, House house)
    {
        if (realmPrehistory) return;
        var l = LordOfHouse(house.Id);
        if (l == null || l.Head != dead.Id) return;
        var heir = Ch(house.Head);
        bool male = heir != null && heir.Alive && !heir.Female && !heir.Church;
        int realm = l.Realm;
        if (!male)
        {
            var names = HoldingNames(l.Id);
            var lands = HoldingsOf(l.Id).ToList();
            RealmOf(realm).Escheats++;
            Ledger.Track("escheats", 1, realm);
            EndLord(l, LordEnd.Escheat);
            if (IsPlayer(realm))
            {
                Post(MessageKind.Good, $"House {HouseName(l.House)} has died out in the male line with {NameOf(dead)}: its lands ({names}) escheat to the crown.", realm);
                ChronicleTag("escheat", Importance.Minor, lands.ToArray());
            }
            Patronage(realm, lands, $"House {HouseName(l.House)}");
            RecomputeGrip(realm);
            return;
        }
        if (!RealmType(realm).Hereditary)
        {
            var provinces = HoldingsOf(l.Id).ToList();
            RealmOf(realm).Returns++;
            EndLord(l, LordEnd.Returned);
            RecomputeGrip(realm);
            if (IsPlayer(realm))
            {
                Post(MessageKind.Info, $"{NameOf(dead)} of House {HouseName(l.House)} has died: the grant of {string.Join(", ", provinces.Select(ProvinceName))} " +
                                       $"returns to the crown. It may be granted again, to his heir {NameOf(heir!)} or to another.", realm);
                return;
            }
            // The AI ruler usually confirms the heir in the grant; otherwise the lands are the crown's to dispose of.
            if (Rng.Chance(RR.AiRegrantHeir))
            {
                int lordId = -1;
                foreach (int p in provinces)
                {
                    var r = Execute(new GrantProvinceCmd(realm, p, lordId, lordId < 0 ? house.Id : -1));
                    if (r.Ok && lordId < 0) lordId = State.Provinces[p].Holder;
                }
            }
            else Patronage(realm, provinces, $"House {HouseName(l.House)}", price: false);
            return;
        }
        l.Head = heir!.Id;
        RealmOf(realm).Inheritances++;
        RealmVersion++;
        if (IsPlayer(realm))
            Post(MessageKind.Info, $"{FullName(heir)}{(IsAdult(heir) ? "" : $", aged {AgeOf(heir)},")} inherits the lands of House {HouseName(l.House)} " +
                                   $"({ProvinceName(l.Seat)}) on the death of {NameOf(dead)}.", realm);
    }

    string HoldingNames(int lordId)
    {
        var h = HoldingsOf(lordId);
        var names = h.Take(4).Select(ProvinceName).ToList();
        if (h.Count > 4) names.Add($"{h.Count - 4} more");
        return string.Join(", ", names);
    }

    /// <summary>
    /// Which men of a lord's house (one that has never ruled) the record follows into marriage: the head and his heir
    /// apparent, his eldest living son. Younger sons, brothers and cadets live on as lesser kin outside the model and
    /// marry only if they become the head or his heir. This keeps a lord's house to a handful of tracked people while
    /// its male line fails at about the research's rate.
    /// </summary>
    internal bool LordCadet(Character c, Character head)
    {
        if (c.Church) return true;
        if (c.Father != head.Id) return true;
        foreach (int id in head.Children)
            if (id != c.Id && Ch(id) is { Alive: true, Female: false, Church: false } son && son.House == head.House && son.Birth < c.Birth) return true;
        return false;
    }

    /// <summary>A man of a lord's house whom the record does not follow into marriage (see <see cref="LordCadet"/>).</summary>
    internal bool IsLordCadet(Character c)
    {
        var house = HouseById(c.House);
        if (house == null || house.Ruled) return false;
        if (LordOfHouse(house.Id) == null) return HeldLordship(house.Id);
        if (house.Head == c.Id) return false;
        var head = Ch(house.Head);
        return head != null && LordCadet(c, head);
    }

    /// <summary>The house once held a lordship (and holds none now, nor ever ruled): the record no longer follows it.</summary>
    internal bool HeldLordship(int house)
    {
        EnsureRealmCache();
        return house >= 0 && house < houseHeldLordship.Length && houseHeldLordship[house];
    }

    /// <summary>
    /// Where a character lives, for local hazards such as epidemics: a lord's family at the lordship's seat, everyone
    /// else at their country's capital (or -1 if it has none).
    /// </summary>
    public int ResidenceOf(Character c)
    {
        if (c.Country < 0 || c.Country >= State.Countries.Count) return -1;
        if (c.House >= 0 && LordOfHouse(c.House) is { } l && l.Realm == c.Country) return l.Seat;
        return State.Countries[c.Country].Capital;
    }

    // ------------------------------------------------------------------ memories

    public void Remember(Lord l, string reason, double value)
    {
        if (value == 0) return;
        l.Memories.Add(new LordMemory { Reason = reason, Value = value, Day = State.Day });
        RealmVersion++;
    }

    /// <summary>A memory's weight today (it halves every <c>memory_half_life_years</c>).</summary>
    public double MemoryNow(LordMemory m) => m.Value * Math.Pow(0.5, (State.Day - m.Day) / (RR.MemoryHalfLifeYears * 365.0));

    // ------------------------------------------------------------------ the lords' month

    void LordReckoning(Lord l)
    {
        var head = LordHead(l);
        if (head == null || !head.Alive) return;
        int realm = l.Realm;
        if (realm < 0 || realm >= State.Countries.Count || !State.Countries[realm].Alive) return;
        if (HoldingsOf(l.Id).Count == 0) { EndLord(l, LordEnd.Landless); return; }
        if (head.Id != l.Head) l.Head = head.Id;

        // A lord who has become the ruler of its own realm brings its lands into the domain.
        if (State.Countries[realm].Ruler == head.Id)
        {
            EndLord(l, LordEnd.Crowned);
            RecomputeGrip(realm);
            if (IsPlayer(realm)) Post(MessageKind.Good, $"The lands of House {HouseName(l.House)} join the crown's domain now that its head wears the crown.", realm);
            return;
        }

        // The steward's reckoning: income after dues, the levy the lord could raise, the buildings' upkeep (a month's).
        double income = LordIncomeNow(l, null), upkeep = 0, levy = 0;
        foreach (int p in HoldingsOf(l.Id))
        {
            var ps = State.Provinces[p];
            foreach (var id in ps.Buildings)
                if (Data.Buildings.TryGet(id, out var bd)) upkeep += bd.Upkeep;
            if (ps.Controller == ps.Owner) levy += ManpowerOf(p) * Grip(p);
        }
        l.Levy = levy;
        l.Reckoned = State.Day;

        for (int i = l.Memories.Count - 1; i >= 0; i--)
            if (Math.Abs(MemoryNow(l.Memories[i])) < 0.5) l.Memories.RemoveAt(i);
        double loyalty = Loyalty(l);
        l.Loyalty = loyalty;
        const double m = LordThinkMonths;
        l.Compliance += (TargetCompliance(l, loyalty) - l.Compliance) * (1 - Math.Pow(1 - RR.ComplianceDrift, m));

        // Money for the half-year: the household, the retinue, the buildings' upkeep.
        double household = income * RR.HouseholdShare;
        double target = TargetRetinue(l, income);
        l.Retinue += (target - l.Retinue) * (1 - Math.Pow(1 - RR.RetinueGrowth, m));
        double retinue = l.Retinue * RR.RetinueCostPerMan;
        LordHalfYear(l, income, household, retinue, upkeep, m); // the ledger (MoneyLedgerBooks.cs): off, the chest takes the half-year's net as before
        BookLordMonths(l, income * m, household * m, retinue * m, upkeep * m, (income - household - retinue - upkeep) * m); // money account (MoneyAccount.cs): counting only
        if (l.Treasury < 0)
        {
            // In debt: men are let go.
            l.Retinue *= 0.8;
            LordDebtFloor(l, income); // the ledger (MoneyLedgerBooks.cs): off, floored at six months' income as before
        }
        l.LastIncome = income;
        l.LastHousehold = household;
        l.LastRetinue = retinue;
        l.LastBuilding = upkeep;
        RealmVersion++;

        if (ConsiderRevolt(l, loyalty)) return;
        ConsiderLordBuilding(l, income);
    }

    /// <summary>
    /// A lord's income a month: its share of its lands' output (after dues), plus any lines other systems add
    /// (<see cref="RealmHookKind.LordIncome"/>). Occupied land yields nothing.
    /// </summary>
    public double LordIncomeNow(Lord l, Breakdown? b)
    {
        double v = 0;
        foreach (int p in HoldingsOf(l.Id))
        {
            var ps = State.Provinces[p];
            if (ps.Controller != ps.Owner) continue;
            v += ProvinceOutput(p) * Split(p, null, null, null).Lord;
        }
        b?.Base("Its share of its lands' output", v);
        return v + LordIncomeHooks(l, b);
    }

    /// <summary>Retinue a lord keeps on its income (its privileges may allow more men).</summary>
    public double TargetRetinue(Lord l, double income)
    {
        double share = RR.RetinueShare;
        foreach (var pid in l.Privileges)
            if (Data.Privileges.TryGet(pid, out var pr)) share *= 1 + pr.Retinue;
        return Math.Max(0, income) * share / RR.RetinueCostPerMan;
    }

    /// <summary>
    /// A lord with gold beyond its reserve builds in its own lands: whatever raises its own take most for the cost,
    /// if it pays for itself in time (castles only with the privilege, and near a border).
    /// </summary>
    void ConsiderLordBuilding(Lord l, double income)
    {
        bool war = AtWarAny(l.Realm);
        double reserve = Math.Max(0, income) * (war ? RR.ReserveMonthsWar : RR.ReserveMonths);
        if (l.Treasury < reserve + 25 || (State.Day / LordThinkDays + l.Id) % 2 != 0) return; // once a year
        BuildingDef? bestB = null;
        int bestP = -1;
        double bestScore = 1.0 / (RR.BuildPaybackYears * 12);
        // One holding per decision day, in turn (the lord's steward looks at one estate at a time).
        var holdings = HoldingsOf(l.Id);
        int p = holdings[(State.Day / 90 + l.Id) % holdings.Count];
        foreach (var b in Data.Buildings.All)
        {
            if (l.Treasury - b.Cost < reserve || CannotLordBuild(l, p, b) != null) continue;
            double score = LordBuildingValue(l, p, b) / b.Cost;
            if (score > bestScore) { bestScore = score; bestB = b; bestP = p; }
        }
        if (bestB == null) return;
        Pay(Holder.Lord(l.Id), MarketAt(bestP), MoneyCause.LordBuilding, bestB.Cost); // the ledger (MoneyLedger*.cs): off, as before
        var ps = State.Provinces[bestP];
        ps.Constructing = bestB.Id;
        ps.ConstructionDone = State.Day + bestB.Months * 30;
        EconomyVersion++;
    }

    /// <summary>Why a lord cannot build something in a province now, or null.</summary>
    public string? CannotLordBuild(Lord l, int p, BuildingDef b)
    {
        var ps = State.Provinces[p];
        if (ps.Holder != l.Id) return "Not the lord's land";
        if (ps.Controller != ps.Owner) return "Occupied";
        if (ps.Buildings.Contains(b.Id)) return "Already built";
        if (ps.Constructing != null) return "Already building";
        if (b.Id == RR.RoyalCastle) return "Only the crown builds royal castles";
        if (b.CoastalOnly && !Map.Provinces[p].Coastal) return "Needs a coast";
        if (b.Terrain.Count > 0 && !b.Terrain.Contains(Map.Provinces[p].Terrain)) return "Wrong terrain";
        if (b.OreOnly && MineCannotStand(p) is { } noOre) return noOre; // money (MoneyMines.cs): mines only on known ore, as for the crown
        if (b.Modifiers.TryGetValue(ModKeys.FortLevel, out var fort) && fort > 0 && !HasCastlePrivilege(l)) return "Needs the privilege to build castles";
        if (TechniqueBuildingBlock(p, b) is { } knowHow) return knowHow; // the advance it needs (Technique.cs)
        if (l.Treasury < b.Cost) return "Not enough gold";
        return null;
    }

    bool HasCastlePrivilege(Lord l)
    {
        foreach (var pid in l.Privileges)
            if (Data.Privileges.TryGet(pid, out var pr) && pr.Castles) return true;
        return false;
    }

    /// <summary>Monthly gold a building is worth to the lord: the change in its own take, minus upkeep, plus rough indirect values.</summary>
    double LordBuildingValue(Lord l, int p, BuildingDef b)
    {
        double v = -b.Upkeep;
        double output = ProvinceOutput(p);
        double shareNow = Split(p).Lord;
        if (b.Jobs.Count > 0 || b.Modifiers.ContainsKey(ModKeys.TaxEfficiency) || b.Modifiers.ContainsKey(ModKeys.ProductionEfficiency))
        {
            var e = ExpectedEffect(p, b);
            v += (output + e.OutputChange) * Split(p, b, null, null).Lord - output * shareNow;
        }
        double take = output * shareNow;
        foreach (var (key, amount) in b.Modifiers)
        {
            v += key switch
            {
                ModKeys.Satisfaction => take * amount * 0.8,
                ModKeys.PopGrowth => take * amount * 10,
                ModKeys.PopCapacity => take * amount * 0.2,
                ModKeys.FortLevel => IsBorderProvince(p) ? 0.1 * amount : 0,
                _ => 0,
            };
        }
        return v;
    }

    bool IsBorderProvince(int p)
    {
        int owner = State.Provinces[p].Owner;
        foreach (int n in Map.Provinces[p].Neighbors)
        {
            int o = State.Provinces[n].Owner;
            if (o >= 0 && o != owner) return true;
        }
        return false;
    }
}
