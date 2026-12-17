using Sim.State;

namespace Sim;

/// <summary>
/// The career record (persons.md §2.5): spells appended from what the simulation already has. Positions a person holds
/// (a throne, a regency, an office, an army, a campaign, a lordship, the Church, an upbringing, a residence) are read
/// from the systems that own them once a month and on the person's birthday, and a spell is opened or closed when a
/// position begins or ends; battles and sieges are appended when they are decided.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>A position a person holds now, as a spell would record it.</summary>
    struct HeldPost
    {
        public SpellKind Kind;
        public int Realm, Ref, Place, Variant;
    }

    /// <summary>Kinds the birthday refresh owns: computed for one person by a walk over the realms.</summary>
    const uint BirthdayKinds = 1u << (int)SpellKind.Residence | 1u << (int)SpellKind.Upbringing | 1u << (int)SpellKind.Church
                               | 1u << (int)SpellKind.Reign | 1u << (int)SpellKind.Regency;
    /// <summary>Positions the monthly pass owns: computed for every realm at once, reconciled for their holders and for
    /// records that still have one open (<see cref="PersonRecord.Active"/>).</summary>
    const uint MonthlyKinds = 1u << (int)SpellKind.Reign | 1u << (int)SpellKind.Regency | 1u << (int)SpellKind.Office
                              | 1u << (int)SpellKind.Command | 1u << (int)SpellKind.Campaign | 1u << (int)SpellKind.Lordship;

    static bool In(uint mask, SpellKind k) => (mask & (1u << (int)k)) != 0;

    static bool SamePost(in HeldPost p, Spell s) => p.Kind == s.Kind && p.Kind switch
    {
        SpellKind.Upbringing => p.Ref == s.Ref && p.Variant == s.Variant,
        SpellKind.Residence or SpellKind.Office or SpellKind.Command or SpellKind.Campaign => p.Realm == s.Realm && p.Ref == s.Ref,
        SpellKind.Reign or SpellKind.Regency => p.Realm == s.Realm,
        SpellKind.Lordship => p.Ref == s.Ref,
        _ => true,
    };

    /// <summary>Thrones and regencies held now: person → realm (living realms, lowest realm id first).</summary>
    (Dictionary<int, int> Rules, Dictionary<int, int> Regent) ThronesNow()
    {
        var rules = new Dictionary<int, int>();
        var regent = new Dictionary<int, int>();
        foreach (var k in State.Countries)
        {
            if (!k.Alive) continue;
            if (k.Ruler >= 0) rules.TryAdd(k.Ruler, k.Id);
            if (k.Minority && k.Regent >= 0) regent.TryAdd(k.Regent, k.Id);
        }
        return (rules, regent);
    }

    /// <summary>The living realm a person rules, or governs as regent, lowest realm id first; -1 if none.</summary>
    int ThroneOf(int id, bool regency)
    {
        if (id >= 0) return regency ? RealmRegentFor(id) : RealmRuledBy(id); // indexed (Characters.cs): the same first country
        foreach (var k in State.Countries)
            if (k.Alive && (regency ? k.Minority && k.Regent == id : k.Ruler == id)) return k.Id;
        return -1;
    }

    void ThronePosts(int ruled, int regentOf, List<HeldPost> into)
    {
        if (ruled >= 0)
        {
            int cap = State.Countries[ruled].Capital;
            into.Add(new HeldPost { Kind = SpellKind.Reign, Realm = ruled, Place = cap >= 0 ? RegionOf(cap) : -1 });
        }
        if (regentOf >= 0)
        {
            int cap = State.Countries[regentOf].Capital;
            into.Add(new HeldPost { Kind = SpellKind.Regency, Realm = regentOf, Ref = State.Countries[regentOf].Ruler, Place = cap >= 0 ? RegionOf(cap) : -1 });
        }
    }

    /// <summary>The positions the birthday owns for one living character: residence, upbringing, the Church, throne, regency.</summary>
    void BirthdayPosts(Character c, List<HeldPost> into)
    {
        int home = ResidenceProvince(c);
        if (home >= 0) into.Add(new HeldPost { Kind = SpellKind.Residence, Realm = c.Country, Ref = home, Place = RegionOf(home) });
        int age = AgeOf(c);
        if (age >= PR.Upbringing.FromAge && age < CR.MajorityAge)
        {
            var (host, variant) = UpbringingHost(c);
            if (host >= 0) into.Add(new HeldPost { Kind = SpellKind.Upbringing, Realm = c.Country, Ref = host, Variant = variant, Place = home >= 0 ? RegionOf(home) : -1 });
        }
        if (c.Church) into.Add(new HeldPost { Kind = SpellKind.Church, Realm = c.Country, Place = home >= 0 ? RegionOf(home) : -1 });
        ThronePosts(ThroneOf(c.Id, false), ThroneOf(c.Id, true), into);
    }

    /// <summary>Upbringing variants (persons.upbringing uses): raised at a ruler's court, in a lord's household, at home.</summary>
    public const int RaisedAtCourt = 0, RaisedInHousehold = 1, RaisedAtHome = 2;

    /// <summary>
    /// Who brings a child up, until upbringing is a choice (§6.1, stage 7): the ruling house's children and the minor heads of
    /// lordships (the crown's wards) at the ruler's court; a lord's kin in the lord's household; others with their father,
    /// else their mother, else at the court of the realm they live in.
    /// </summary>
    (int Host, int Variant) UpbringingHost(Character c)
    {
        if (c.Country < 0 || c.Country >= State.Countries.Count) return (-1, 0);
        var country = State.Countries[c.Country];
        int ruler = country.Alive ? country.Ruler : -1;
        if (ruler >= 0 && (RoyalOf(c) >= 0 || ruler == c.Id)) return (ruler, RaisedAtCourt);
        if (c.House >= 0 && LordOfHouse(c.House) is { } lord && lord.Realm == c.Country)
        {
            if (lord.Head != c.Id && Ch(lord.Head) is { Alive: true }) return (lord.Head, RaisedInHousehold);
            if (ruler >= 0) return (ruler, RaisedAtCourt);
        }
        foreach (int pid in new[] { c.Father, c.Mother })
            if (Ch(pid) is { Alive: true } p && p.Country == c.Country)
                return ThroneOf(p.Id, false) >= 0 ? (p.Id, RaisedAtCourt) : (p.Id, RaisedAtHome);
        return ruler >= 0 ? (ruler, RaisedAtCourt) : (-1, 0);
    }

    /// <summary>
    /// Monthly: the positions held now in every realm (thrones, regencies, great offices, armies and campaigns, lordships)
    /// are read from the systems that own them, and the spells of their holders, and of everyone who still has one open,
    /// are opened and closed. Residence, upbringing and the Church are the birthday's.
    /// </summary>
    void MonthlyPersons()
    {
        if (!PersonsOn) return;
        var ps = PersonsStateEnsured();
        var (rules, regent) = ThronesNow();
        var offices = OfficeHoldersNow(rules);
        var commands = new Dictionary<int, Army>();
        foreach (var a in State.Armies) if (a.Commander >= 0 && !a.Removed) commands.TryAdd(a.Commander, a);
        var lords = new Dictionary<int, Lord>();
        foreach (var l in State.Realm.Lords) if (l.Alive && l.Head >= 0) lords.TryAdd(l.Head, l);
        var holders = new List<int>(rules.Count + regent.Count + offices.Count + commands.Count + lords.Count);
        holders.AddRange(rules.Keys); holders.AddRange(regent.Keys); holders.AddRange(offices.Keys); holders.AddRange(commands.Keys); holders.AddRange(lords.Keys);
        holders.Sort();
        // Who held a monthly position at any time since the last pass (the 1st of last month), read from the records and
        // not kept between passes: a list kept in memory is a cache that a load rebuilds from something else. Kept, it
        // missed a throne or regency the birthday opened between two passes and that ended before the next (the spell
        // stayed open in the game, and a loaded copy closed it: globe, seed 1, a save at day 400 left lockstep on 1 March).
        int lastPass = State.Day - new Date(State.Day - 1).Day;
        var personsActive = new List<int>();
        foreach (var x in ps.Records) if (HeldSince(x, lastPass)) personsActive.Add(x.Id);
        // This month's holders and last month's, both sorted by id, walked together in id order.
        var visit = new List<int>(holders.Count + personsActive.Count);
        for (int i = 0, j = 0; i < holders.Count || j < personsActive.Count;)
        {
            int a = i < holders.Count ? holders[i] : int.MaxValue, b = j < personsActive.Count ? personsActive[j] : int.MaxValue;
            int id = Math.Min(a, b);
            if (visit.Count == 0 || visit[^1] != id) visit.Add(id);
            if (a == id) i++; else j++;
        }
        var posts = new List<HeldPost>();
        var held = new HashSet<int>(holders);
        var campaigning = new List<(int Realm, int Place, int Id)>();
        foreach (int id in visit)
        {
            var c = Ch(id);
            var r = Person(id);
            if (c == null || !c.Alive)
            {
                // Deaths close a career at once (Kill); a lord's cadet who left the record is closed here.
                if (c != null && r != null && HasOpenSpell(r)) CloseCareer(c, r, (c.Flags & CharacterFlags.LeftRecord) != 0 ? SpellEnd.LeftRecord : SpellEnd.Died);
                continue;
            }
            r ??= PersonOf(c);
            posts.Clear();
            if (held.Contains(id))
            {
                ThronePosts(rules.GetValueOrDefault(id, -1), regent.GetValueOrDefault(id, -1), posts);
                if (offices.TryGetValue(id, out var o))
                    foreach (var (realm, office) in o)
                        posts.Add(new HeldPost { Kind = SpellKind.Office, Realm = realm, Ref = (int)office, Place = SeatRegion(realm) });
                if (commands.TryGetValue(id, out var army))
                {
                    int place = RegionOf(army.Location);
                    posts.Add(new HeldPost { Kind = SpellKind.Command, Realm = army.Owner, Ref = army.Id, Place = place });
                    if (AtWarAny(army.Owner))
                    {
                        posts.Add(new HeldPost { Kind = SpellKind.Campaign, Realm = army.Owner, Ref = army.Id, Place = place });
                        campaigning.Add((army.Owner, place, id));
                    }
                }
                if (lords.TryGetValue(id, out var lord))
                    posts.Add(new HeldPost { Kind = SpellKind.Lordship, Realm = lord.Realm, Ref = lord.Id, Place = lord.Seat >= 0 ? RegionOf(lord.Seat) : -1 });
            }
            Reconcile(c, r, posts, MonthlyKinds);
            MonthlyTies(id, posts, r);
        }
        CampaignContacts(campaigning);
        if (Date.Month == 1) YearlyTies();
    }

    /// <summary>A monthly position open now, or ended after <paramref name="day"/> (ids of such records ascending are last
    /// month's holders: the pass visits them and this month's holders only).</summary>
    static bool HeldSince(PersonRecord r, int day)
    {
        foreach (var s in r.Career)
            if (In(MonthlyKinds, s.Kind) && (s.IsOpen || s.End > day)) return true;
        return false;
    }

    int SeatRegion(int realm)
    {
        int cap = realm >= 0 && realm < State.Countries.Count ? State.Countries[realm].Capital : -1;
        return cap >= 0 ? RegionOf(cap) : -1;
    }

    /// <summary>Who holds each great office in every living realm now: holder → (realm, office). One pass for all realms; the
    /// same people <see cref="OfficeHolder"/> names one at a time (a test holds them to it).</summary>
    public Dictionary<int, List<(int Realm, Office Office)>> GreatOfficesNow() => OfficeHoldersNow(ThronesNow().Rules);

    /// <summary>
    /// Who holds each great office in every living realm now, as <see cref="OfficeHolder"/> picks him (the council member
    /// best at its skill, the elder on a tie), computed for all realms in one pass: holder → (realm, office).
    /// </summary>
    Dictionary<int, List<(int Realm, Office Office)>> OfficeHoldersNow(Dictionary<int, int> rules)
    {
        int nc = State.Countries.Count;
        var offices = Enum.GetValues<Office>();
        var best = new Character?[nc * offices.Length];
        var bestSkill = new int[nc * offices.Length];
        Array.Fill(bestSkill, int.MinValue);
        Span<int> skills = stackalloc int[Skill.Count];
        foreach (var c in State.Characters)
        {
            if (!c.Alive) continue;
            // The council: adults at court who can serve (CannotServe): not a ruler anywhere, not barred by a trait.
            if (c.Country < 0 || c.Country >= nc || !State.Countries[c.Country].Alive) continue;
            if (rules.ContainsKey(c.Id) || State.Countries[c.Country].Ruler == c.Id || !IsAdult(c)) continue;
            // SkillOf for every skill at once, and PreventsCommand, in one walk of the traits.
            bool barred = false;
            for (int k = 0; k < Skill.Count; k++) skills[k] = c.Skills[k];
            foreach (var t in c.Traits)
                if (Data.Traits.TryGet(t, out var d))
                {
                    if (d.PreventsCommand) { barred = true; break; }
                    for (int k = 0; k < Skill.Count; k++) skills[k] += d.SkillBonus[k];
                }
            if (barred) continue;
            for (int o = 0; o < offices.Length; o++)
            {
                int i = c.Country * offices.Length + o;
                int s = Math.Max(0, skills[OfficeSkill(offices[o])]);
                var b = best[i];
                if (s > bestSkill[i] || (s == bestSkill[i] && b != null && c.Birth < b.Birth)) { best[i] = c; bestSkill[i] = s; }
            }
        }
        var held = new Dictionary<int, List<(int, Office)>>();
        for (int k = 0; k < nc; k++)
            for (int o = 0; o < offices.Length; o++)
                if (best[k * offices.Length + o] is { } h)
                {
                    if (!held.TryGetValue(h.Id, out var l)) held[h.Id] = l = new List<(int, Office)>();
                    l.Add((k, offices[o]));
                }
        return held;
    }

    static bool HasOpenSpell(PersonRecord r, uint kinds = ~0u)
    {
        foreach (var s in r.Career) if (s.IsOpen && In(kinds, s.Kind)) return true;
        return false;
    }

    /// <summary>Opens the spells of positions newly held and closes the open spells of the given kinds whose positions are no
    /// longer held.</summary>
    void Reconcile(Character c, PersonRecord r, List<HeldPost> posts, uint kinds)
    {
        int day = State.Day;
        Span<bool> found = posts.Count <= 64 ? stackalloc bool[posts.Count] : new bool[posts.Count];
        var career = r.Career;
        for (int j = 0; j < career.Count; j++)
        {
            var s = career[j];
            if (!s.IsOpen || !In(kinds, s.Kind)) continue;
            int match = -1;
            for (int i = 0; i < posts.Count; i++)
                if (!found[i] && SamePost(posts[i], s)) { match = i; break; }
            if (match >= 0) { found[match] = true; continue; }
            s.End = day;
            s.How = s.Kind switch
            {
                SpellKind.Upbringing when AgeOf(c) >= CR.MajorityAge => SpellEnd.CameOfAge,
                SpellKind.Reign => SpellEnd.Deposed,
                _ => SpellEnd.ServedOut,
            };
            career[j] = s;
        }
        bool added = false;
        for (int i = 0; i < posts.Count; i++)
        {
            if (found[i]) continue;
            var p = posts[i];
            r.Career.Add(new Spell { Kind = p.Kind, Realm = p.Realm, Ref = p.Ref, Place = p.Place, Variant = p.Variant, Start = day });
            added = true;
        }
        if (added) TrimCareer(r, PR.Career.MaxSpells);
    }

    /// <summary>Keeps a living person's record short: the oldest closed battles and sieges go first, then the oldest closed spells.</summary>
    static void TrimCareer(PersonRecord r, int max)
    {
        while (r.Career.Count > max)
        {
            int drop = r.Career.FindIndex(s => !s.IsOpen && s.Kind is SpellKind.Battle or SpellKind.Siege);
            if (drop < 0) drop = r.Career.FindIndex(s => !s.IsOpen);
            if (drop < 0) return;
            r.Career.RemoveAt(drop);
        }
    }

    void CloseCareer(Character c, PersonRecord r, SpellEnd how)
    {
        int day = c.Death >= 0 ? c.Death : State.Day;
        var career = r.Career;
        for (int j = 0; j < career.Count; j++)
            if (career[j].IsOpen) career[j] = career[j] with { End = Math.Max(career[j].Start, day), How = how };
        int keep = PR.Career.DeadKeep;
        if (r.Career.Count > keep) r.Career.RemoveRange(0, r.Career.Count - keep);
    }

    // ------------------------------------------------------------------ hooks

    /// <summary>The birthday (Characters.cs OnCharacterYearly): refresh the personal positions, then a year of learning.</summary>
    void PersonsYearly(Character c, int age)
    {
        if (!PersonsOn) return;
        var r = PersonOf(c);
        var posts = new List<HeldPost>();
        BirthdayPosts(c, posts);
        Reconcile(c, r, posts, BirthdayKinds);
        LearnYear(c, r);
    }

    /// <summary>A death (Characters.cs Kill; CharacterGenerator.cs Bury, a death the start's history records), or the
    /// record ceasing to follow a cadet (RealmRecord.cs LeaveRecord): the career ends, cut to its last spells (§9).</summary>
    internal void PersonsOnDeath(Character c)
    {
        if (!PersonsOn || State.Persons == null) return;
        var r = Person(c.Id);
        TiesOnDeath(c, r);
        if (r != null) CloseCareer(c, r, (c.Flags & CharacterFlags.LeftRecord) != 0 ? SpellEnd.LeftRecord : SpellEnd.Died);
    }

    /// <summary>The yearly prune (Characters.cs PruneCharacters): a pruned character's record and ties go with it.</summary>
    void PersonsPruned()
    {
        var ps = State.Persons;
        if (ps == null) return;
        ps.Records.RemoveAll(r => Ch(r.Id) == null);
        TiesPruned();
    }

    /// <summary>A battle decided (Military.cs, before the commanders' fates): every commander present records it.</summary>
    void PersonsBattle(Battle b, int winner, List<Army> att, List<Army> def)
    {
        if (!PersonsOn) return;
        PersonsStateEnsured();
        TiesBattle(b, att, def);
        int place = RegionOf(b.Province);
        foreach (var side in new[] { att, def })
        {
            bool won = side == att ? winner == b.Attacker : winner == b.Defender;
            foreach (var a in side)
            {
                if (Ch(a.Commander) is not { Alive: true } c) continue;
                var r = PersonOf(c);
                r.Career.Add(new Spell { Kind = SpellKind.Battle, Realm = a.Owner, Ref = b.Id, Place = place, Start = State.Day, End = State.Day, How = won ? SpellEnd.Won : SpellEnd.Lost });
                TrimCareer(r, PR.Career.MaxSpells);
            }
        }
    }

    /// <summary>A siege brought to an end (Military.cs): the commanders of the besieging side present record it.</summary>
    void PersonsSiege(int province, int besieger, IReadOnlyList<Army> here)
    {
        if (!PersonsOn) return;
        PersonsStateEnsured();
        int place = RegionOf(province);
        var present = new List<Character>();
        foreach (var a in here)
        {
            if (a.Retreating || a.Removed || a.Path.Count > 0 || (a.Owner != besieger && !SameSide(a.Owner, besieger))) continue;
            if (Ch(a.Commander) is not { Alive: true } c) continue;
            var r = PersonOf(c);
            r.Career.Add(new Spell { Kind = SpellKind.Siege, Realm = a.Owner, Ref = province, Place = place, Start = State.Day, End = State.Day, How = SpellEnd.Won });
            TrimCareer(r, PR.Career.MaxSpells);
            present.Add(c);
        }
        TiesSiege(province, present);
    }
}
