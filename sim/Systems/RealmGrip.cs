using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// The share of a province's output that its holder takes and how it is split between the lord and the crown
/// (all as shares of output). <see cref="Take"/> = <see cref="Crown"/> + <see cref="Lord"/>.
/// </summary>
public readonly record struct TakeSplit(double Take, double Crown, double Lord, double Grip, double Owed, double Compliance);

/// <summary>
/// Grip (PLAN.md §5.2): how firmly each province's holder runs it, falling with travel days from the holder's
/// seats; and the split of the take that replaces jobs' crown share (docs/design/realm.md "Who gets what").
/// </summary>
public sealed partial class Simulation
{
    public RealmRules RR => Data.Realm;

    // ------------------------------------------------------------------ distance search

    double[] gDist = Array.Empty<double>();
    int[] gSeat = Array.Empty<int>();
    int[] gSeen = Array.Empty<int>();
    int[] gDone = Array.Empty<int>();
    int[] gTarget = Array.Empty<int>();
    int gGen, gTargetGen;
    readonly PriorityQueue<int, double> gQueue = new();
    readonly List<int> gReached = new();

    /// <summary>
    /// Multi-source shortest paths in messenger days over land and sea (any owner), up to <paramref name="maxDays"/>.
    /// Afterwards <see cref="GripDistance"/> and <see cref="GripSource"/> answer for reached provinces; the reached
    /// provinces are in <see cref="gReached"/> in order of distance. <paramref name="allowed"/> limits where the
    /// search may go (null: everywhere). With <paramref name="targets"/>, the search stops once that many provinces
    /// marked by <see cref="MarkTarget"/> since the last <see cref="ClearTargets"/> have been reached.
    /// </summary>
    void GripSearch(IReadOnlyList<int> sources, double maxDays, Func<int, bool>? allowed = null, int targets = int.MaxValue)
    {
        int n = Map.Count;
        if (gDist.Length != n)
        {
            gDist = new double[n]; gSeat = new int[n]; gSeen = new int[n]; gDone = new int[n]; gTarget = new int[n];
        }
        gGen++;
        gQueue.Clear();
        gReached.Clear();
        foreach (int s in sources)
        {
            if (s < 0 || s >= n) continue;
            if (gSeen[s] == gGen && gDist[s] <= 0) continue;
            gSeen[s] = gGen; gDist[s] = 0; gSeat[s] = s;
            gQueue.Enqueue(s, 0);
        }
        var r = RR;
        while (gQueue.TryDequeue(out int cur, out double d))
        {
            if (gDone[cur] == gGen || d > gDist[cur]) continue;
            gDone[cur] = gGen;
            gReached.Add(cur);
            if (gTarget[cur] == gTargetGen && --targets <= 0) break;
            var pd = Map.Provinces[cur];
            for (int k = 0; k < pd.Neighbors.Length; k++)
            {
                int nb = pd.Neighbors[k];
                if (gDone[nb] == gGen) continue;
                if (allowed != null && !allowed(nb)) continue;
                bool seaHop = pd.Sea || Map.Provinces[nb].Sea;
                double step = pd.NeighborDays[k] * r.GripSpeedFactor * (seaHop ? r.GripSeaFactor : 1);
                if (!pd.Sea && Map.Provinces[nb].Sea) step += r.GripEmbarkDays;
                double nd = d + step;
                if (nd > maxDays) continue;
                if (gSeen[nb] != gGen || nd < gDist[nb])
                {
                    gSeen[nb] = gGen; gDist[nb] = nd; gSeat[nb] = gSeat[cur];
                    gQueue.Enqueue(nb, nd);
                }
            }
        }
    }

    void ClearTargets()
    {
        if (gTarget.Length != Map.Count)
        {
            int n = Map.Count;
            gDist = new double[n]; gSeat = new int[n]; gSeen = new int[n]; gDone = new int[n]; gTarget = new int[n];
        }
        gTargetGen++;
    }

    /// <summary>Marks a province as one the next search must reach; returns 1 if newly marked.</summary>
    int MarkTarget(int p)
    {
        if (gTarget[p] == gTargetGen) return 0;
        gTarget[p] = gTargetGen;
        return 1;
    }

    double GripDistance(int p) => gDone.Length > p && gDone[p] == gGen ? gDist[p] : double.PositiveInfinity;
    int GripSource(int p) => gDone.Length > p && gDone[p] == gGen ? gSeat[p] : -1;

    /// <summary>Seats of the crown: the capital and every royal castle it holds and controls.</summary>
    public List<int> CrownSeats(int c)
    {
        var list = new List<int>();
        var country = State.Countries[c];
        if (country.Capital >= 0 && State.Provinces[country.Capital].Owner == c) list.Add(country.Capital);
        foreach (int p in ProvincesOf(c))
        {
            if (p == country.Capital) continue;
            var ps = State.Provinces[p];
            if (ps.Holder < 0 && ps.Controller == c && ps.Buildings.Contains(RR.RoyalCastle)) list.Add(p);
        }
        return list;
    }

    /// <summary>
    /// Recomputes travel days from the holders' seats for every province of a country: the crown's domain from the
    /// crown's seats, each lordship from its lord's seat. Runs monthly per country and whenever holdings change.
    /// </summary>
    public void RecomputeGrip(int c)
    {
        if (c < 0 || c >= State.Countries.Count || !State.Countries[c].Alive) return;
        EnsureRealmCache();
        var r = RR;
        var seats = CrownSeats(c);
        // Travel days depend only on the seats and who holds what: skip the searches when neither has changed.
        ulong sig = GripSignature(c, seats);
        if (gripSignature.Length < State.Countries.Count) Array.Resize(ref gripSignature, State.Countries.Count + 16);
        if (gripSignature[c] == sig) return;
        gripSignature[c] = sig;
        ClearTargets();
        int targets = 0;
        foreach (int p in ProvincesOf(c))
            if (State.Provinces[p].Holder < 0) targets += MarkTarget(p);
        foreach (int id in LordsOf(c)) targets += MarkTarget(State.Realm.Lords[id].Seat);
        GripSearch(seats, r.GripMaxDays, null, targets);
        foreach (int p in ProvincesOf(c))
        {
            var ps = State.Provinces[p];
            if (ps.Holder >= 0) continue;
            SetGripDays(ps, GripDistance(p), GripSource(p));
        }
        realmEpoch++;
        // The crown's distance to each lord's seat (loyalty falls with it).
        foreach (int id in LordsOf(c))
        {
            var l = State.Realm.Lords[id];
            double d = GripDistance(l.Seat);
            l.CapitalDays = double.IsFinite(d) ? d : r.GripMaxDays;
        }
        foreach (int id in LordsOf(c))
        {
            var l = State.Realm.Lords[id];
            var holdings = HoldingsOf(id);
            ClearTargets();
            targets = 0;
            foreach (int p in holdings) targets += MarkTarget(p);
            lordSeat[0] = l.Seat;
            GripSearch(lordSeat, r.GripMaxDays, null, targets);
            foreach (int p in holdings) SetGripDays(State.Provinces[p], GripDistance(p), GripSource(p));
        }
    }

    readonly int[] lordSeat = new int[1];
    /// <summary>Per country, a hash of its seats and holdings at the last search (a cache: empty after loading).</summary>
    ulong[] gripSignature = Array.Empty<ulong>();

    ulong GripSignature(int c, List<int> seats)
    {
        ulong h = 14695981039346656037UL;
        foreach (int p in seats) Mix(ref h, p);
        Mix(ref h, -1);
        foreach (int p in ProvincesOf(c)) { Mix(ref h, p); Mix(ref h, State.Provinces[p].Holder); }
        foreach (int id in LordsOf(c)) { Mix(ref h, id); Mix(ref h, State.Realm.Lords[id].Seat); }
        return h == 0 ? 1 : h;

        static void Mix(ref ulong h, long v)
        {
            h ^= (ulong)v;
            h *= 1099511628211UL;
        }
    }

    void SetGripDays(ProvinceState ps, double days, int seat)
    {
        bool reached = double.IsFinite(days);
        ps.GripDays = reached ? Math.Round(days, 3) : RR.GripMaxDays;
        ps.GripSeat = reached ? seat : -1;
    }

    /// <summary>Grip from distance alone: 1 / (1 + (days / half_days)^exponent).</summary>
    public double GripFromDays(double days) => 1.0 / (1.0 + Math.Pow(Math.Max(0, days) / RR.GripHalfDays, RR.GripExponent));

    /// <summary>
    /// How firmly the holder runs the province, 0..1: the distance from the holder's nearest seat, then castles and
    /// courts, whether the people share the holder's culture and religion, sieges, the holder's privileges and (for
    /// the crown) the ruler's governance. Nothing while the province is occupied.
    /// </summary>
    public double Grip(int p, Breakdown? b = null)
    {
        var ps = State.Provinces[p];
        if (b != null) return Grip(p, ps.Holder, ps.GripDays, ps.GripSeat, b);
        int stamp = RealmStamp();
        if (gripStamp.Length <= p) { Array.Resize(ref gripStamp, Map.Count); Array.Resize(ref gripValue, Map.Count); }
        if (gripStamp[p] == stamp) return gripValue[p];
        double g = Grip(p, ps.Holder, ps.GripDays, ps.GripSeat, null);
        gripStamp[p] = stamp;
        gripValue[p] = g;
        return g;
    }

    // Day cache of grip (no breakdown), per province. A stamp is valid for one day and until the holdings or seats
    // change; entries are pure functions of the state that day, so saving and loading (between days) and read-only
    // callers (the UI, the plausibility collectors) cannot change what the simulation computes. Every split of the
    // day uses the same grip, so comparisons (a building's expected revenue) stay consistent.
    int[] gripStamp = Array.Empty<int>();
    double[] gripValue = Array.Empty<double>();
    int realmEpoch = 1, realmEpochDay = int.MinValue, realmStamp;

    int RealmStamp()
    {
        if (realmEpochDay != State.Day) { realmEpochDay = State.Day; realmEpoch++; }
        if (realmStamp != realmEpoch) realmStamp = realmEpoch;
        return realmStamp;
    }



    /// <summary>Grip a given holder (-1 the crown) would have at a given distance (used for "what if granted" previews).</summary>
    double Grip(int p, int holder, double days, int seat, Breakdown? b)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) { b?.Note("No owner"); return 0; }
        if (ps.Controller != ps.Owner) { b?.Note("Occupied: the holder collects nothing here"); return 0; }
        var r = RR;
        double g = GripFromDays(days);
        b?.Base(seat == p ? $"Seat of the {(holder >= 0 ? "lord" : "crown")} ({Breakdown.Num(days, 0)} days)"
                : seat >= 0 ? $"{Breakdown.Num(days, 0)} days from {ProvinceName(seat)}" : $"Out of reach (over {Breakdown.Num(r.GripMaxDays, 0)} days)", g);
        double mod = 0;
        foreach (var id in ps.Buildings)
            if (r.GripBuildings.TryGetValue(id, out var v) && v != 0)
            {
                mod += v;
                b?.Pct(Data.Buildings.TryGet(id, out var bd) ? bd.Name : id, v);
            }
        int culture, religion;
        if (holder >= 0)
        {
            var lord = State.Realm.Lords[holder];
            var house = HouseById(lord.House);
            culture = house?.Culture ?? State.Countries[ps.Owner].PrimaryCulture;
            religion = house?.Religion ?? State.Countries[ps.Owner].Religion;
            foreach (var pid in lord.Privileges)
                if (Data.Privileges.TryGet(pid, out var pr) && pr.Grip != 0)
                {
                    mod += pr.Grip;
                    b?.Pct($"Privilege: {pr.Name}", pr.Grip);
                }
        }
        else
        {
            var country = State.Countries[ps.Owner];
            culture = country.PrimaryCulture;
            religion = country.Religion;
            var gov = Governor(ps.Owner);
            if (gov != null && r.GripGovernancePerPoint != 0)
            {
                int skill = SkillOf(gov, Skill.Governance);
                double v = (skill - CR.Generation.SkillMean) * r.GripGovernancePerPoint;
                if (v != 0)
                {
                    mod += v;
                    b?.Pct($"{(country.Minority ? "Regent" : "Ruler")}'s governance ({skill})", v);
                }
            }
        }
        double total = 0, foreignCulture = 0, foreignReligion = 0;
        foreach (var gr in ps.Pops)
        {
            total += gr.Size;
            if (gr.Culture != culture) foreignCulture += gr.Size;
            if (gr.Religion != religion) foreignReligion += gr.Size;
        }
        if (total > 0)
        {
            double fc = foreignCulture / total * r.GripForeignCulture, fr = foreignReligion / total * r.GripForeignReligion;
            if (fc != 0) { mod += fc; b?.Pct($"People of another culture ({Breakdown.Num(100 * foreignCulture / total, 0)}%)", fc); }
            if (fr != 0) { mod += fr; b?.Pct($"People of another religion ({Breakdown.Num(100 * foreignReligion / total, 0)}%)", fr); }
        }
        if (ps.SiegeBy >= 0 && r.GripSiege != 0) { mod += r.GripSiege; b?.Pct("Under siege", r.GripSiege); }
        return Math.Clamp(g * (1 + mod), 0, 1);
    }

    /// <summary>Whoever governs a country: the regent during a minority (or nobody for a council), else the ruler.</summary>
    public Character? Governor(int c)
    {
        var country = State.Countries[c];
        return country.Minority ? Ch(country.Regent) : Ch(country.Ruler);
    }

    // ------------------------------------------------------------------ the split of the take

    /// <summary>
    /// The take and its split for a province, as shares of output: on crown land the crown takes rent and taxes
    /// times its grip; on a lord's land the lord takes rent times its grip and owes the crown its owed share of that,
    /// of which it pays its compliance. Tax efficiency (courts, the capital, the ruler) scales the whole take.
    /// </summary>
    public TakeSplit Split(int p, Breakdown? crown = null, Breakdown? lord = null) => Split(p, null, crown, lord);

    TakeSplit Split(int p, BuildingDef? extra, Breakdown? crownB, Breakdown? lordB, double knownGrip = -1)
    {
        return ComputeSplit(p, extra, crownB, lordB, knownGrip);
    }

    TakeSplit ComputeSplit(int p, BuildingDef? extra, Breakdown? crownB, Breakdown? lordB, double knownGrip)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) { crownB?.Note("No owner"); lordB?.Note("No owner"); return default; }
        if (ps.Controller != ps.Owner)
        {
            crownB?.Note("Occupied: nothing reaches the holder or the crown");
            lordB?.Note("Occupied: nothing reaches the holder");
            return default;
        }
        var d = D;
        double grip = knownGrip >= 0 ? knownGrip : Grip(p);
        double eff = ProvinceMod(p, ModKeys.TaxEfficiency, crownB);
        if (extra != null && extra.Modifiers.TryGetValue(ModKeys.TaxEfficiency, out var more) && more != 0)
        {
            eff += more;
            crownB?.Pct(extra.Name, more);
        }
        var l = ps.Holder >= 0 ? State.Realm.Lords[ps.Holder] : null;
        if (l != null && eff != 0) lordB?.Pct("Tax efficiency", eff);
        var t = new SplitTerms
        {
            Province = p, Holder = ps.Holder, Grip = grip, Rent = d.RentShare, Efficiency = eff,
            Yield = l == null ? DomainYield(ps.Owner) : 1, Tax = l == null ? d.TaxShare : 0,
            Owed = l != null ? OwedShare(l) : 1, Compliance = l?.Compliance ?? 1,
        };
        // Other systems' terms (RealmHooks.cs): harvests, and whatever is added later.
        SplitHooks(ref t, crownB, lordB);
        grip = t.Grip;
        double factor = Math.Max(0, 1 + t.Efficiency);
        if (l == null)
        {
            double rent = t.Rent * t.Yield * grip, tax = t.Tax * grip;
            if (crownB != null)
            {
                InsertBase(crownB, $"Rent from the crown's own land: {Breakdown.Num(t.Rent * 100, 0)}% × {Breakdown.Num(t.Yield * 100, 0)}% reaching the crown × grip {Breakdown.Num(grip * 100, 0)}%", rent);
                if (tax > 0) InsertBase(crownB, $"Crown taxes: {Breakdown.Num(t.Tax * 100, 0)}% × grip {Breakdown.Num(grip * 100, 0)}%", tax);
            }
            lordB?.Note("Crown land: no lord takes a share");
            double take = Math.Clamp((rent + tax + t.CrownExtra) * factor, 0, 1);
            return new TakeSplit(take, take, 0, grip, 1, 1);
        }
        double owed = t.Owed, comp = t.Compliance;
        double lordTake = Math.Clamp(t.Rent * grip * factor, 0, 1);
        double dues = lordTake * owed * comp;
        string house = $"House {HouseName(l.House)}";
        if (crownB != null)
            InsertBase(crownB, $"Dues from {house}: rent {Breakdown.Num(t.Rent * 100, 0)}% × grip {Breakdown.Num(grip * 100, 0)}% × owed " +
                               $"{Breakdown.Num(owed * 100, 0)}% × compliance {Breakdown.Num(comp * 100, 0)}%", t.Rent * grip * owed * comp);
        if (lordB != null)
        {
            InsertBase(lordB, $"Rent: {Breakdown.Num(t.Rent * 100, 0)}% × grip {Breakdown.Num(grip * 100, 0)}%", t.Rent * grip);
            InsertBase(lordB, $"Less dues paid to the crown ({Breakdown.Num(owed * comp * 100, 1)}%)", -t.Rent * grip * owed * comp);
        }
        double crownShare = Math.Clamp(dues + t.CrownExtra * factor, 0, 1);
        double lordShare = Math.Clamp(lordTake - dues + t.LordExtra * factor, 0, 1);
        return new TakeSplit(lordTake + (t.CrownExtra + t.LordExtra) * factor, crownShare, lordShare, grip, owed, comp);
    }

    double DomainYield(int c)
    {
        double y = RealmType(c).DomainYield;
        return y >= 0 ? y : RR.DomainYield;
    }

    /// <summary>Base lines go before the modifier lines that <see cref="ProvinceMod"/> has already written.</summary>
    internal static void InsertBase(Breakdown b, string label, double v)
    {
        int i = 0;
        while (i < b.Lines.Count && b.Lines[i].Kind == Breakdown.Kind.Base) i++;
        b.Lines.Insert(i, new Breakdown.Line(label, v, Breakdown.Kind.Base));
    }

    /// <summary>Called by jobs' <c>CrownShare</c>: the share of output that reaches the crown.</summary>
    double RealmCrownShare(int p, BuildingDef? extra, Breakdown? b) => Split(p, extra, b, null).Crown;

    /// <summary>Share of its take a lord owes the crown now: the realm's peace or war rate, times its privileges.</summary>
    public double OwedShare(Lord l, Breakdown? b = null)
    {
        var cr = RealmOf(l.Realm);
        var rt = RealmType(l.Realm);
        double v = cr.WarRate ? rt.WarOwedShare : rt.OwedShare;
        b?.Base(cr.WarRate ? $"{rt.Name}: war rate" : $"{rt.Name}: peace rate", v);
        foreach (var pid in l.Privileges)
            if (Data.Privileges.TryGet(pid, out var pr) && pr.OwedFactor != 1)
            {
                b?.Note($"Privilege {pr.Name}: ×{Breakdown.Num(pr.OwedFactor, 2)}");
                v *= pr.OwedFactor;
            }
        return Math.Clamp(v, 0, 1);
    }

    /// <summary>Gold a lord takes from its lands each month (after its dues).</summary>
    public double LordIncome(int lordId) => LordIncomeNow(State.Realm.Lords[lordId], null);

    /// <summary>Dues the crown gets from a lord each month.</summary>
    public double LordDues(int lordId)
    {
        double v = 0;
        foreach (int p in HoldingsOf(lordId)) v += ProvinceOutput(p) * Split(p).Crown;
        return v;
    }

    // ------------------------------------------------------------------ levies and strength (API for armies)

    /// <summary>A lord's levy pool: the men of its lands times its grip there (what it could raise).</summary>
    public double LevyPool(int lordId)
    {
        double v = 0;
        foreach (int p in HoldingsOf(lordId)) v += ManpowerOf(p) * Grip(p);
        return v;
    }

    /// <summary>The crown's own levy pool: the men of its domain times its grip there.</summary>
    public double CrownLevyPool(int c)
    {
        double v = 0;
        foreach (int p in ProvincesOf(c))
            if (State.Provinces[p].Holder < 0) v += ManpowerOf(p) * Grip(p);
        return v;
    }

    /// <summary>
    /// Men a lord can bring to a fight: its retinue and the part of its levy that turns out (the levy as of its last
    /// decision day).
    /// </summary>
    public double LordStrength(int lordId) => State.Realm.Lords[lordId].Retinue + State.Realm.Lords[lordId].Levy * RR.LevyTurnout;

    /// <summary>
    /// The crown's own strength: its armies in the field (weighted) and the part of its own levy that turns out (the
    /// levy as of the last monthly recompute).
    /// </summary>
    public double CrownStrength(int c)
    {
        double men = 0;
        foreach (var a in State.Armies) if (a.Owner == c) men += a.Men;
        return men * RR.ArmyWeight + RealmOf(c).Levy * RR.LevyTurnout;
    }
}
