using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Ties in shadow (persons.md §3, stage 1). Stored kinds only: upbringing, companion, service, patron, comrade,
/// acquaintance, enmity (godparenthood waits for a religion flag and a choice). Kin, homage, office and debt are read
/// from the systems that own them and never stored. Ties form at events the simulation already has (a battle, a siege,
/// an office or command, an upbringing or regency, a year at one court, a loan, a grant, a confiscation, a call to arms
/// answered or refused, a truce broken, a commander killed), are refreshed by contact, lapse by kind, pass at a death
/// as §3.5 says, and are capped per person. Nothing reads them.
/// <para>
/// Nodes: a character id (≥ 0) or a body (&lt; 0): a lender (<see cref="LenderNode"/>). Directed kinds follow the
/// design's table: <c>Upbringing</c> A was raised by B; <c>Service</c> A serves B; <c>Patron</c> B owes A; <c>Enmity</c>
/// A holds a wrong against B. Symmetric kinds (companion, comrade, acquaintance) have A &lt; B. The list is sorted by
/// (A, B, kind).
/// </para>
/// </summary>
public sealed partial class Simulation
{
    public bool TiesOn => PersonsOn && PR.TiesEnabled;

    /// <summary>A lender as a node: a banking house by its town, the towns or the forced lenders of a realm.</summary>
    public static int LenderNode(LenderKind kind, int home, int realm) =>
        kind == LenderKind.Bankers && home >= 0 ? -(1_000_000 + home) : -(2_000_000 + (int)kind * 100_000 + Math.Max(0, realm));

    public static bool Symmetric(TieKind k) => k is TieKind.Companion or TieKind.Comrade or TieKind.Acquaintance;

    /// <summary>Ties by node, built from the stored list after a load; not state.</summary>
    Dictionary<int, List<TieRecord>>? tieIndex;

    /// <summary>Commanders in today's battles and the commanders they faced, for a death in battle (not state).</summary>
    (int Day, Dictionary<int, List<int>> Foes)? battleFoes;

    Dictionary<int, List<TieRecord>> TieIndex()
    {
        if (tieIndex != null) return tieIndex;
        tieIndex = new Dictionary<int, List<TieRecord>>();
        if (State.Persons != null)
            foreach (var t in State.Persons.Ties) { IndexAdd(t.A, t); IndexAdd(t.B, t); }
        return tieIndex;
    }

    void IndexAdd(int node, TieRecord t)
    {
        if (!tieIndex!.TryGetValue(node, out var l)) tieIndex[node] = l = new List<TieRecord>();
        l.Add(t);
    }

    void IndexRemove(int node, TieRecord t)
    {
        if (tieIndex != null && tieIndex.TryGetValue(node, out var l))
        {
            l.Remove(t);
            if (l.Count == 0) tieIndex.Remove(node);
        }
    }

    /// <summary>The stored ties of a node, in (A, B, kind) order of the stored list. Empty when ties are off.</summary>
    public List<TieRecord> TiesOf(int node)
    {
        if (State.Persons == null || !TieIndex().TryGetValue(node, out var l)) return new List<TieRecord>();
        var copy = new List<TieRecord>(l);
        copy.Sort(CompareTies);
        return copy;
    }

    static int CompareTies(TieRecord x, TieRecord y)
    {
        int c = x.A.CompareTo(y.A);
        if (c != 0) return c;
        c = x.B.CompareTo(y.B);
        return c != 0 ? c : x.Kind.CompareTo(y.Kind);
    }

    static int FindTie(List<TieRecord> list, int a, int b, TieKind k)
    {
        int lo = 0, hi = list.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            var t = list[mid];
            int c = t.A != a ? t.A.CompareTo(a) : t.B != b ? t.B.CompareTo(b) : t.Kind.CompareTo(k);
            if (c == 0) return mid;
            if (c < 0) lo = mid + 1; else hi = mid - 1;
        }
        return ~lo;
    }

    public TieRecord? TieBetween(int a, int b, TieKind k)
    {
        if (State.Persons == null) return null;
        if (Symmetric(k) && a > b) (a, b) = (b, a);
        int i = FindTie(State.Persons.Ties, a, b, k);
        return i >= 0 ? State.Persons.Ties[i] : null;
    }

    bool LivingNode(int node) => node < 0 || Ch(node) is { Alive: true };

    /// <summary>
    /// Forms a tie, or refreshes its contact if it stands: returns it (null if ties are off, the ends are not two living
    /// nodes, or the cap dropped it at once).
    /// </summary>
    TieRecord? Tie(int a, int b, TieKind k, TieBasis basis, int reference = 0)
    {
        if (!TiesOn || a == b || (a < 0 && b < 0) || !LivingNode(a) || !LivingNode(b)) return null;
        if (Symmetric(k) && a > b) (a, b) = (b, a);
        var list = PersonsStateEnsured().Ties;
        int i = FindTie(list, a, b, k);
        if (i >= 0)
        {
            list[i].LastContact = State.Day;
            return list[i];
        }
        var t = new TieRecord { A = a, B = b, Kind = k, Since = State.Day, LastContact = State.Day, Basis = basis, Ref = reference };
        TieIndex();
        list.Insert(~i, t);
        IndexAdd(a, t);
        IndexAdd(b, t);
        if (a >= 0) KeepCap(a);
        if (b >= 0) KeepCap(b);
        return tieIndex!.TryGetValue(a, out var l) && l.Contains(t) ? t : null;
    }

    void RemoveTie(TieRecord t)
    {
        var list = State.Persons!.Ties;
        int i = FindTie(list, t.A, t.B, t.Kind);
        if (i >= 0) list.RemoveAt(i);
        IndexRemove(t.A, t);
        IndexRemove(t.B, t);
    }

    /// <summary>A ruler, or the holder of a great office, keeps more ties (§3.5).</summary>
    bool GreatPerson(int id)
    {
        if (RealmRuledBy(id) >= 0) return true;
        return Person(id) is { } r && HasOpenSpell(r, 1u << (int)SpellKind.Office);
    }

    int TieCap(int id) => GreatPerson(id) ? PR.Ties.CapGreat : PR.Ties.Cap;

    static readonly TieKind[] WeakestFirst = { TieKind.Acquaintance, TieKind.Comrade, TieKind.Companion };

    /// <summary>Over the cap, the tie with the oldest contact among the weakest kinds goes (acquaintance, then comrade,
    /// then companion); if he has none of those, the oldest contact of any kind but upbringing [chosen]; and if every
    /// tie he has is one of upbringing (a long-lived host of many wards), the oldest of those, so the cap always holds.</summary>
    void KeepCap(int id)
    {
        if (!tieIndex!.TryGetValue(id, out var mine)) return;
        int cap = TieCap(id);
        while (mine.Count > cap)
        {
            TieRecord? drop = null;
            foreach (var kind in WeakestFirst)
            {
                foreach (var t in mine)
                    if (t.Kind == kind && (drop == null || t.LastContact < drop.LastContact || (t.LastContact == drop.LastContact && CompareTies(t, drop) < 0))) drop = t;
                if (drop != null) break;
            }
            if (drop == null)
                foreach (var t in mine)
                    if (t.Kind != TieKind.Upbringing && (drop == null || t.LastContact < drop.LastContact || (t.LastContact == drop.LastContact && CompareTies(t, drop) < 0))) drop = t;
            if (drop == null)
                foreach (var t in mine)
                    if (drop == null || t.LastContact < drop.LastContact || (t.LastContact == drop.LastContact && CompareTies(t, drop) < 0)) drop = t;
            if (drop == null) return;
            RemoveTie(drop);
        }
    }

    /// <summary>Forms a familiar tie (upbringing, companion, acquaintance) unless the two are spouses or close kin (a
    /// parent or grandparent shared, or one the other's: Characters.cs CloseKin), whose tie is read from the family record.</summary>
    TieRecord? Familiar(int a, int b, TieKind k, TieBasis basis, int reference = 0)
    {
        if (Ch(a) is not { } ca || Ch(b) is not { } cb || ca.Spouse == b || cb.Spouse == a || CloseKin(ca, cb)) return null;
        return Tie(a, b, k, basis, reference);
    }

    /// <summary>Contact between two nodes: every stored tie between them is refreshed (§3.5).</summary>
    void Contact(int a, int b)
    {
        if (!TiesOn || State.Persons == null || a == b || !TieIndex().TryGetValue(a, out var mine)) return;
        foreach (var t in mine)
            if (t.A == b || t.B == b) t.LastContact = State.Day;
    }

    /// <summary>
    /// A promise between two nodes closed as kept or broken (§3.4): counted on the closest tie between them, or on a new
    /// acquaintance if they have none [chosen]; a broken promise that injured the other also makes an enmity.
    /// </summary>
    void Promise(int promisor, int promisee, PromiseKind kind, bool kept, bool injury)
    {
        if (!TiesOn || promisor == promisee || promisor == -1 || promisee == -1) return;
        TieRecord? on = null;
        if (TieIndex().TryGetValue(promisor, out var mine))
            foreach (var t in mine)
                if ((t.A == promisee || t.B == promisee) && t.Kind != TieKind.Enmity && (on == null || t.Kind < on.Kind)) on = t;
        // A new acquaintance, unless the two are close kin (the family record is their tie: the count is not kept).
        on ??= promisor >= 0 && promisee >= 0 ? Familiar(promisor, promisee, TieKind.Acquaintance, TieBasis.Promise, (int)kind)
                                               : Tie(promisor, promisee, TieKind.Acquaintance, TieBasis.Promise, (int)kind);
        if (on != null)
        {
            if (kept) on.Kept++; else on.Broken++;
            on.LastCommitment = (int)kind;
            on.LastCommitmentDay = State.Day;
            on.LastContact = State.Day;
        }
        if (!kept && injury && Tie(promisee, promisor, TieKind.Enmity, TieBasis.Promise, (int)kind) is { } e)
        {
            e.Broken++;
            e.LastCommitment = (int)kind;
            e.LastCommitmentDay = State.Day;
        }
    }

    /// <summary>
    /// Promises kept and broken between the two ends of a tie (§3.4): those counted on the tie at events no other system
    /// keeps a record of (calls to arms, truces, loans), and, while court commitments are on, the crown's confirmations
    /// read from that record (Commitments.cs), never copied: a holder's privilege confirmed when his seat passed and not
    /// revoked is a promise kept, revoked a promise broken, between the holder who made the condition and the present
    /// ruler of the crown that confirmed it. They count on the closest tie between the two, as the others do.
    /// </summary>
    public (int Kept, int Broken) PromisesOn(TieRecord t)
    {
        int kept = t.Kept, broken = t.Broken;
        var cs = State.Commitments;
        if (cs == null || t.A < 0 || t.B < 0 || t.Kind == TieKind.Enmity) return (kept, broken);
        if (TieIndex().TryGetValue(t.A, out var mine))
            foreach (var o in mine)
                if (o != t && o.Kind != TieKind.Enmity && o.Kind < t.Kind && ((o.A == t.A && o.B == t.B) || (o.A == t.B && o.B == t.A))) return (kept, broken);
        foreach (var c in cs.Open.Concat(cs.Closed))
        {
            if (c.Kind is CommitmentKind.Payment or CommitmentKind.TieDue) // TieDue: a year's dues on a tie between rulers (Ties.cs)
            {
                // Court step 4: reparations promised by one ruler to another, kept or broken at the term.
                if (c.Stage != CommitmentStage.Collected || !((c.Promisor == t.A && c.Promisee == t.B) || (c.Promisor == t.B && c.Promisee == t.A))) continue;
                if (c.Broken >= 0) broken++; else kept++;
                continue;
            }
            int crown = RulerNode(c.Grantor);
            if (!((c.HolderHead == t.A && crown == t.B) || (c.HolderHead == t.B && crown == t.A))) continue;
            if (c.Broken >= 0) broken++;
            else if (c.Stage is CommitmentStage.Settled or CommitmentStage.Collected) kept++;
        }
        return (kept, broken);
    }

    int RulerNode(int realm) => realm >= 0 && realm < State.Countries.Count && State.Countries[realm].Alive ? State.Countries[realm].Ruler : -1;

    // ------------------------------------------------------------------ formation in the monthly pass

    /// <summary>
    /// The monthly pass's ties: an office or a command is service to the ruler who has it (a favour from him when new);
    /// a regency raises the ward; men campaigning for one realm in one country keep in contact. A service ends with the
    /// term: a man who holds no office or command under his master any more is no longer in his service.
    /// </summary>
    void MonthlyTies(int id, List<HeldPost> posts, PersonRecord r)
    {
        if (!TiesOn) return;
        foreach (var p in posts)
        {
            if (p.Kind is SpellKind.Office or SpellKind.Command)
            {
                int master = RulerNode(p.Realm);
                if (master < 0 || master == id) continue;
                var t = Tie(id, master, TieKind.Service, p.Kind == SpellKind.Office ? TieBasis.Office : TieBasis.Command, p.Ref);
                if (t == null) continue;
                // Serving the heir renews an inherited service (§3.5).
                if (t.Inherited) t.Inherited = false;
                // A new appointment is a favour from the master.
                foreach (var s in r.Career)
                    if (s.IsOpen && s.Start == State.Day && s.Kind == p.Kind && s.Realm == p.Realm && s.Ref == p.Ref) { t.FavoursBA++; break; }
            }
            else if (p.Kind == SpellKind.Regency && p.Ref >= 0) Familiar(p.Ref, id, TieKind.Upbringing, TieBasis.Regency, p.Realm);
        }
        // The end of a term.
        if (tieIndex == null) TieIndex();
        if (!tieIndex!.TryGetValue(id, out var mine)) return;
        List<TieRecord>? ended = null;
        foreach (var t in mine)
        {
            if (t.Kind != TieKind.Service || t.A != id || t.Basis is not (TieBasis.Office or TieBasis.Command) || t.Inherited) continue;
            bool serves = false;
            foreach (var p in posts)
                if (p.Kind is SpellKind.Office or SpellKind.Command && RulerNode(p.Realm) == t.B) { serves = true; break; }
            if (!serves) (ended ??= new List<TieRecord>()).Add(t);
        }
        if (ended != null) foreach (var t in ended) RemoveTie(t);
    }

    /// <summary>Commanders campaigning for one realm in one country are in contact (§3.5).</summary>
    void CampaignContacts(List<(int Realm, int Place, int Id)> campaigning)
    {
        if (!TiesOn || campaigning.Count < 2) return;
        campaigning.Sort();
        for (int i = 0; i < campaigning.Count; i++)
            for (int j = i + 1; j < campaigning.Count && campaigning[j].Realm == campaigning[i].Realm && campaigning[j].Place == campaigning[i].Place; j++)
                Contact(campaigning[i].Id, campaigning[j].Id);
    }

    // ------------------------------------------------------------------ the yearly pass

    /// <summary>
    /// Once a year (the first monthly pass of January): upbringing and companions from the year's placements; the year at
    /// one court; lapses by kind; enmities that have faded.
    /// </summary>
    void YearlyTies()
    {
        if (!TiesOn) return;
        var ps = PersonsStateEnsured();
        TieIndex();
        // Upbringing: a child placed with a host who is not his parent; companions: children of the same host within
        // four years of age who are not close kin [chosen: pages of an age, P§2.5].
        var wards = new SortedDictionary<int, List<Character>>();
        foreach (var r in ps.Records)
        {
            Spell? up = null;
            foreach (var s in r.Career) if (s.IsOpen && s.Kind == SpellKind.Upbringing) { up = s; break; }
            if (up is not { } u || u.Variant == RaisedAtHome || Ch(r.Id) is not { Alive: true } c) continue;
            if (u.Ref == c.Father || u.Ref == c.Mother || u.Ref == c.Id) continue;
            Familiar(c.Id, u.Ref, TieKind.Upbringing, TieBasis.RaisedAt, u.Variant);
            if (!wards.TryGetValue(u.Ref, out var l)) wards[u.Ref] = l = new List<Character>();
            l.Add(c);
        }
        foreach (var (host, l) in wards)
            for (int i = 0; i < l.Count; i++)
                for (int j = i + 1; j < l.Count; j++)
                    if (Math.Abs(l[i].Birth - l[j].Birth) <= 4 * 365) Familiar(l[i].Id, l[j].Id, TieKind.Companion, TieBasis.RaisedTogether, host);
        // A year at one court: the ruler and each adult who lives at his capital, and his great officers among
        // themselves, are acquainted; any tie between two of them is refreshed [chosen: the court's centre is the ruler].
        var offices = OfficeHoldersNow(ThronesNow().Rules);
        var council = new SortedDictionary<int, List<int>>();
        foreach (var (who, held) in offices.OrderBy(kv => kv.Key))
            foreach (var (realm, _) in held)
            {
                if (!council.TryGetValue(realm, out var l)) council[realm] = l = new List<int>();
                if (!l.Contains(who)) l.Add(who);
            }
        var court = new SortedDictionary<int, List<int>>();
        foreach (var c in State.Characters)
        {
            if (!c.Alive || !IsAdult(c) || c.Country < 0 || c.Country >= State.Countries.Count) continue;
            var k = State.Countries[c.Country];
            if (!k.Alive || k.Ruler < 0 || k.Ruler == c.Id || k.Capital < 0 || ResidenceProvince(c) != k.Capital) continue;
            if (!court.TryGetValue(k.Id, out var l)) court[k.Id] = l = new List<int>();
            l.Add(c.Id);
        }
        foreach (var k in State.Countries)
        {
            if (!k.Alive || k.Ruler < 0) continue;
            var members = new SortedSet<int>();
            if (court.TryGetValue(k.Id, out var lc)) members.UnionWith(lc);
            if (council.TryGetValue(k.Id, out var lo)) members.UnionWith(lo);
            foreach (int m in members) Familiar(k.Ruler, m, TieKind.Acquaintance, TieBasis.Court, k.Id);
            if (lo != null)
                for (int i = 0; i < lo.Count; i++)
                    for (int j = i + 1; j < lo.Count; j++) Familiar(lo[i], lo[j], TieKind.Acquaintance, TieBasis.Court, k.Id);
            members.Add(k.Ruler);
            foreach (int m in members)
                if (tieIndex!.TryGetValue(m, out var mine))
                    foreach (var t in mine)
                        if (t.A == m && members.Contains(t.B) && t.Kind != TieKind.Enmity) t.LastContact = State.Day;
        }
        // Lapses (§3.3, §3.5).
        double halfLife = PR.Ties.EnmityHalfLife;
        var gone = new List<TieRecord>();
        foreach (var t in ps.Ties)
        {
            double years = (State.Day - t.LastContact) / 365.0;
            double lapse = PR.Ties.Lapse.GetValueOrDefault(PersonsData.TieKindIds[(int)t.Kind], 0);
            if (t.Inherited && years > PR.Ties.InheritedYears) gone.Add(t);
            else if (t.Kind == TieKind.Enmity ? years > 3 * halfLife : lapse > 0 && years > lapse) gone.Add(t);
        }
        foreach (var t in gone) RemoveTie(t);
    }

    // ------------------------------------------------------------------ events

    /// <summary>A battle (PersonsBattle): the commanders of a side are comrades (at most battle_max of them, the largest
    /// armies first); who faced whom is kept for the day, for a death in it.</summary>
    void TiesBattle(Battle b, List<Army> att, List<Army> def)
    {
        if (!TiesOn) return;
        var sides = new[] { Commanders(att), Commanders(def) };
        foreach (var side in sides)
            for (int i = 0; i < side.Count; i++)
                for (int j = i + 1; j < side.Count; j++) Tie(side[i], side[j], TieKind.Comrade, TieBasis.Battle, b.Id);
        if (battleFoes is not { } bf || bf.Day != State.Day) battleFoes = bf = (State.Day, new Dictionary<int, List<int>>());
        for (int s = 0; s < 2; s++)
            foreach (int id in sides[s])
            {
                if (!bf.Foes.TryGetValue(id, out var l)) bf.Foes[id] = l = new List<int>();
                foreach (int f in sides[1 - s]) if (!l.Contains(f)) l.Add(f);
            }

        List<int> Commanders(List<Army> armies)
        {
            var l = new List<(int Men, int Id)>();
            foreach (var a in armies)
                if (Ch(a.Commander) is { Alive: true } && !l.Exists(x => x.Id == a.Commander)) l.Add(((int)a.Men, a.Commander));
            return l.OrderByDescending(x => x.Men).ThenBy(x => x.Id).Take(PR.Ties.BattleMax).Select(x => x.Id).OrderBy(x => x).ToList();
        }
    }

    /// <summary>A siege brought to an end (PersonsSiege): the besieging commanders present are comrades.</summary>
    void TiesSiege(int province, List<Character> present)
    {
        if (!TiesOn) return;
        var ids = present.Select(c => c.Id).Distinct().OrderBy(x => x).Take(PR.Ties.BattleMax).ToList();
        for (int i = 0; i < ids.Count; i++)
            for (int j = i + 1; j < ids.Count; j++) Tie(ids[i], ids[j], TieKind.Comrade, TieBasis.Siege, province);
    }

    /// <summary>
    /// A death (PersonsOnDeath, before the career closes): a man killed in battle leaves his father, sons and brothers an
    /// enmity towards the commanders he faced; the dead master's or patron's service and patron ties pass to the heir of
    /// his throne, lordship or house, inherited and with favours halved (§3.5); all his other ties end.
    /// </summary>
    void TiesOnDeath(Character c, PersonRecord? r)
    {
        if (!TiesOn || State.Persons == null) return;
        if (c.Cause == DeathCause.Battle && battleFoes is { } bf && bf.Day == State.Day && bf.Foes.TryGetValue(c.Id, out var foes))
        {
            var kin = new List<int>();
            if (Ch(c.Father) is { Alive: true } f) kin.Add(f.Id);
            foreach (int k in c.Children) if (Ch(k) is { Alive: true, Female: false } s && IsAdult(s)) kin.Add(s.Id);
            if (Ch(c.Father) is { } father)
                foreach (int k in father.Children) if (k != c.Id && Ch(k) is { Alive: true, Female: false } b && IsAdult(b)) kin.Add(b.Id);
            kin.Sort();
            foreach (int k in kin.Distinct())
                foreach (int foe in foes.OrderBy(x => x)) Tie(k, foe, TieKind.Enmity, TieBasis.KinKilled, c.Id);
        }
        if (!TieIndex().TryGetValue(c.Id, out var mine)) return;
        // The heir: of the throne he held (the new ruler), else of his lordship (the new head), else of his house.
        int heir = -1;
        if (r != null)
            foreach (var s in r.Career)
            {
                if (!s.IsOpen) continue;
                if (s.Kind == SpellKind.Reign && RulerNode(s.Realm) is int h && h >= 0 && h != c.Id) { heir = h; break; }
                if (s.Kind == SpellKind.Lordship && LordById(s.Ref) is { } l && l.Head >= 0 && l.Head != c.Id && heir < 0) heir = l.Head;
            }
        if (heir < 0 && HouseById(c.House) is { } house && house.Head >= 0 && house.Head != c.Id) heir = house.Head;
        if (heir >= 0 && Ch(heir) is not { Alive: true }) heir = -1;
        var list = mine.ToList();
        list.Sort(CompareTies);
        foreach (var t in list)
        {
            RemoveTie(t);
            bool senior = (t.Kind == TieKind.Service && t.B == c.Id) || (t.Kind == TieKind.Patron && t.A == c.Id);
            if (!senior || heir < 0) continue;
            int other = t.Kind == TieKind.Service ? t.A : t.B;
            if (other == heir) continue;
            var (a, b) = t.Kind == TieKind.Service ? (other, heir) : (heir, other);
            if (TieBetween(a, b, t.Kind) != null) continue;
            if (Tie(a, b, t.Kind, t.Basis, t.Ref) is not { } n) continue;
            n.Since = t.Since;
            n.Inherited = true;
            n.FavoursAB = t.FavoursAB / 2;
            n.FavoursBA = t.FavoursBA / 2;
            n.Kept = t.Kept;
            n.Broken = t.Broken;
            n.LastCommitment = t.LastCommitment;
            n.LastCommitmentDay = t.LastCommitmentDay;
        }
    }

    /// <summary>The yearly prune: ties of pruned characters go (none should be left: a death removes them).</summary>
    void TiesPruned()
    {
        var ps = State.Persons;
        if (ps == null || ps.Ties.Count == 0) return;
        if (ps.Ties.RemoveAll(t => (t.A >= 0 && Ch(t.A) == null) || (t.B >= 0 && Ch(t.B) == null)) > 0) tieIndex = null;
    }

    // ------------------------------------------------------------------ words for the panel and reports

    /// <summary>A node's name: a character, or a body (a lender).</summary>
    public string NodeName(int node)
    {
        if (node >= 0) return Ch(node) is { } c ? NameOf(c) : "someone";
        int n = -node;
        if (n >= 1_000_000 && n < 2_000_000) return $"the bankers of {ProvinceName(n - 1_000_000)}";
        int kind = (n - 2_000_000) / 100_000, realm = (n - 2_000_000) % 100_000;
        string of = realm < State.Countries.Count ? State.Countries[realm].Name : "a realm";
        return (LenderKind)kind == LenderKind.Forced ? $"the subjects of {of}, made to lend" : $"the towns of {of}";
    }

    /// <summary>What formed a tie, in words.</summary>
    public string TieBasisText(TieRecord t) => t.Basis switch
    {
        TieBasis.Battle => "fought on one side in battle",
        TieBasis.Siege => $"besieged {(t.Ref >= 0 && t.Ref < Map.Count ? ProvinceName(t.Ref) : "a town")} together",
        TieBasis.Campaign => "campaigned together",
        TieBasis.RaisedAt => t.Ref == RaisedInHousehold ? "a page in his household" : "a ward at his court",
        TieBasis.RaisedTogether => $"raised together{(Ch(t.Ref) is { } h ? $" by {NameOf(h)}" : "")}",
        TieBasis.Office => $"appointed {OfficeName((Office)t.Ref)}",
        TieBasis.Command => "given an army to command",
        TieBasis.Marriage => "a marriage between their houses",
        TieBasis.Loan => "lent to the crown",
        TieBasis.Grant => "a grant of land or a privilege",
        TieBasis.Court => $"a year together at the court{(t.Ref >= 0 && t.Ref < State.Countries.Count ? $" of {State.Countries[t.Ref].Name}" : "")}",
        TieBasis.Promise => $"a promise ({PromiseText((PromiseKind)t.Ref)})",
        TieBasis.KinKilled => $"kin killed in battle{(Ch(t.Ref) is { } k ? $" ({NameOf(k)})" : "")}",
        TieBasis.Confiscation => "lands taken by the crown",
        TieBasis.Regency => "his regent while under age",
        _ => "",
    };

    public static string PromiseText(PromiseKind k) => k switch
    {
        PromiseKind.CallToArms => "a call to arms",
        PromiseKind.Truce => "a truce",
        PromiseKind.Loan => "a loan",
        _ => "a promise",
    };

    // ------------------------------------------------------------------ hooks in other systems (one line each)

    /// <summary>A marriage (Characters.cs Wed): contact between the two families (§3.5); in-laws are kin, read, not stored.</summary>
    void PersonsMarried(Character man, Character woman)
    {
        if (!TiesOn || State.Persons == null) return;
        var a = new SortedSet<int> { man.Id, man.Father };
        var b = new SortedSet<int> { woman.Id, woman.Father };
        if (HouseById(man.House) is { } hm) a.Add(hm.Head);
        if (HouseById(woman.House) is { } hw) b.Add(hw.Head);
        foreach (int x in a) foreach (int y in b) if (x >= 0 && y >= 0) Contact(x, y);
    }

    /// <summary>A loan taken or increased (Finance.cs): the lender does the ruler a favour; the debt itself is finance's.</summary>
    void PersonsLoan(int realm, LenderKind kind, int home)
    {
        if (!TiesOn) return;
        int ruler = RulerNode(realm);
        if (ruler < 0) return;
        if (Tie(LenderNode(kind, home, realm), ruler, TieKind.Patron, TieBasis.Loan, (int)kind) is { } t) t.FavoursAB++;
    }

    /// <summary>A loan repaid in full (Finance.cs Repay): a promise kept.</summary>
    void PersonsLoanRepaid(Country c, Loan loan)
    {
        if (!TiesOn || loan.Principal >= 0.01) return;
        Promise(c.Ruler, LenderNode(loan.Lender, loan.Home, c.Id), PromiseKind.Loan, kept: true, injury: false);
    }

    /// <summary>A default (Finance.cs): every lender's promise broken, to his loss.</summary>
    void PersonsDefault(int realm, List<Loan> loans)
    {
        if (!TiesOn) return;
        int ruler = RulerNode(realm);
        foreach (var l in loans.OrderBy(l => l.Id)) Promise(ruler, LenderNode(l.Lender, l.Home, realm), PromiseKind.Loan, kept: false, injury: true);
    }

    /// <summary>A grant of land or a privilege (RealmCrown.cs): the lord's head owes the ruler (a patron's favour).</summary>
    void PersonsGrant(int realm, Lord l)
    {
        if (!TiesOn) return;
        int ruler = RulerNode(realm);
        if (ruler >= 0 && l.Head >= 0 && Tie(ruler, l.Head, TieKind.Patron, TieBasis.Grant, l.Id) is { } t) t.FavoursAB++;
    }

    /// <summary>A confiscation (RealmCrown.cs): lands taken are a named wrong (§3.3).</summary>
    void PersonsConfiscated(int realm, Lord l)
    {
        if (!TiesOn) return;
        int ruler = RulerNode(realm);
        if (ruler >= 0 && l.Head >= 0) Tie(l.Head, ruler, TieKind.Enmity, TieBasis.Confiscation, l.Id);
    }

    /// <summary>A call to arms answered or refused (Diplomacy.cs): a promise between the two rulers kept, or broken to
    /// the caller's loss (§3.3: a broken commitment with injury is an enmity).</summary>
    void PersonsCallAnswered(int caller, int called, bool honoured)
    {
        if (!TiesOn) return;
        Promise(RulerNode(called), RulerNode(caller), PromiseKind.CallToArms, honoured, injury: !honoured);
    }

    /// <summary>A truce broken (Relations.cs): a promise broken to the other ruler's loss.</summary>
    void PersonsTruceBroken(int breaker, int victim)
    {
        if (!TiesOn) return;
        Promise(RulerNode(breaker), RulerNode(victim), PromiseKind.Truce, kept: false, injury: true);
    }
}
