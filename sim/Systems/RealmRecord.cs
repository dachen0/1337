using Sim.State;

namespace Sim;

/// <summary>
/// Keeps the record of lords' houses small (docs/design/characters.md "Keeping the population bounded";
/// docs/design/realm.md): a lord's house is followed through its head, his wife, his children and the heir's
/// family; brothers, uncles, cousins, widows and daughters married outside the record drop out of it, as do the
/// members of houses that have lost their lands. They are not dead: they live on as lesser kin outside the model
/// (marked <see cref="CharacterFlags.LeftRecord"/>), so they no longer marry, inherit, or count. Houses that rule a
/// country follow the character system's own rules.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Yearly: every lord's house is trimmed to the people who matter for its lordship.</summary>
    void TrimLordHouses()
    {
        EnsureRealmCache();
        int n = State.Houses.Count;
        var keep = new bool[n];         // lords' houses (and houses that held a lordship) to trim
        var kept = new HashSet<int>();  // character ids the record still follows
        // Houses on a throne now follow the character system's rules (a house that rose and lost, or ruled once and
        // holds a lordship again, is a lord's house).
        var reigning = new bool[n];
        foreach (var country in State.Countries)
            if (country.Alive && Ch(country.Ruler) is { House: >= 0 } r && r.House < n) reigning[r.House] = true;
        for (int h = 0; h < n; h++)
        {
            if (reigning[h] || !HeldLordship(h) && LordOfHouse(h) == null) continue;
            keep[h] = true;
            var trimmed = State.Realm.TrimmedHouses;
            int at = trimmed.BinarySearch(h);
            if (at < 0) trimmed.Insert(~at, h);
            var l = LordOfHouse(h);
            if (l == null) continue; // lost its lands: nobody is followed
            var head = Ch(State.Houses[h].Head);
            if (head == null || !head.Alive) continue;
            Follow(head);
            // The heirs: the first of the male line with his family, and the next two (brothers, uncles) alone, as the
            // house's headship goes (Characters.UpdateHead).
            int heirs = 0;
            foreach (var heir in Line(head, true, x => x.Alive && x.House == h && !x.Church))
            {
                if (heirs == 0) Follow(heir);
                else kept.Add(heir.Id);
                if (++heirs >= 3) break;
            }
        }

        var leaving = new List<Character>();
        foreach (var c in State.Characters)
        {
            if (!c.Alive || c.House < 0 || c.House >= n || !keep[c.House] || kept.Contains(c.Id)) continue;
            if (!MayLeaveRecord(c)) continue;
            // A woman married to a man the record follows stays as his wife.
            if (Ch(c.Spouse) is { Alive: true } sp && sp.House >= 0 && sp.House != c.House && !(sp.House < n && keep[sp.House] && !kept.Contains(sp.Id))) continue;
            leaving.Add(c);
        }
        foreach (var c in leaving)
        {
            LeaveRecord(c);
            // An untracked spouse goes with them.
            if (Ch(c.Spouse) is { Alive: true } sp && sp.House < 0 && MayLeaveRecord(sp)) LeaveRecord(sp);
        }
        State.Realm.LeftRecord += leaving.Count;

        void Follow(Character c)
        {
            kept.Add(c.Id);
            if (Ch(c.Spouse) is { Alive: true } sp) kept.Add(sp.Id);
            foreach (int id in c.Children)
                if (Ch(id) is { Alive: true } child && !(child.Female && Ch(child.Spouse) is { House: < 0 })) kept.Add(child.Id);
        }
    }

    /// <summary>Whether the record follows this house only in part (a lord's house, now or once).</summary>
    public bool RecordTrimmed(int house) => State.Realm.TrimmedHouses.BinarySearch(house) >= 0;

    /// <summary>Rulers, regents and heirs to a throne stay in the record whatever their house.</summary>
    bool MayLeaveRecord(Character c)
    {
        if (RealmRuledBy(c.Id) >= 0 || IsHeirPresumptive(c)) return false;
        // A captive is someone's business until he is ransomed or freed: his keeper holds him and his house owes
        // for him, so the record keeps him (seen on the whole Earth: six captives left the record in 25 years).
        if (IsCaptive(c.Id)) return false;
        foreach (var country in State.Countries)
            if (country.Alive && country.Regent == c.Id) return false;
        return true;
    }

    /// <summary>The record stops following a living character (see <see cref="TrimLordHouses"/>).</summary>
    void LeaveRecord(Character c)
    {
        if (!c.Alive) return;
        c.Death = State.Day;
        c.Cause = DeathCause.None;
        c.Flags |= CharacterFlags.LeftRecord;
        var house = HouseById(c.House);
        if (house != null)
        {
            house.Living--;
            if (house.Head == c.Id) UpdateHead(house, c);
        }
        if (Ch(c.Spouse) is { } sp && sp.Spouse == c.Id && sp.Alive) sp.Spouse = -1;
        foreach (var a in State.Armies) if (a.Commander == c.Id) a.Commander = -1;
        // A man the record stops following is no longer held in anyone's prison (the yearly prune drops him, and the
        // captive list would name a character that does not exist).
        if (Sx.Captives.Count > 0) Sx.Captives.RemoveAll(x => x.Character == c.Id);
        PersonsOnDeath(c); // persons (PersonsCareer.cs): the career ends where the record stops following him
        CharacterVersion++;
    }

    // ------------------------------------------------------------------ the ledger (Chronicle.cs)

    static readonly bool realmLedgerKeys = RegisterRealmLedger();

    static bool RegisterRealmLedger()
    {
        LedgerInfo.Register("crown_share", "Crown's share of output", LedgerUnit.Share, "Crown", "Crown income in December over the output of the realm's provinces (realm.md: 1-2.5% in peace).");
        LedgerInfo.Register("lords", "Lords", LedgerUnit.Count, "Realm", "Lords holding land of the crown at the year's end.");
        LedgerInfo.Register("lord_loyalty", "Lords' loyalty", LedgerUnit.Number, "Realm", "Mean loyalty of the realm's lords (-100 to 100).");
        LedgerInfo.Register("domain_share", "Crown domain", LedgerUnit.Share, "Realm", "Share of the realm's people living on the crown's own land.");
        LedgerInfo.Register("revolts", "Revolts", LedgerUnit.Count, "Realm", "Lords rising against the crown during the year.", true);
        LedgerInfo.Register("defections", "Defections", LedgerUnit.Count, "Realm", "Lords going over to an enemy with their lands during the year.", true);
        LedgerInfo.Register("escheats", "Escheats", LedgerUnit.Count, "Realm", "Lordships falling to the crown when the house died out during the year.", true);
        return true;
    }

    /// <summary>Yearly (1 December): the realm's levels for the ledger.</summary>
    void RealmLedger()
    {
        _ = realmLedgerKeys;
        int n = State.Countries.Count;
        var output = new double[n];
        for (int p = 0; p < State.Provinces.Length; p++)
            if (State.Provinces[p].Owner is >= 0 and var o && o < n) output[o] += ProvinceOutput(p);
        double allOut = 0, allIncome = 0, loyalty = 0;
        int lordsAll = 0;
        for (int c = 0; c < n; c++)
        {
            var country = State.Countries[c];
            if (!country.Alive) continue;
            allOut += output[c];
            allIncome += country.LastIncome;
            if (output[c] > 0) Ledger.Set("crown_share", country.LastIncome / output[c], c);
            var lords = LordsOf(c);
            double sum = 0;
            foreach (int id in lords) sum += State.Realm.Lords[id].Loyalty;
            Ledger.Set("lords", lords.Count, c);
            if (lords.Count > 0) Ledger.Set("lord_loyalty", sum / lords.Count, c);
            Ledger.Set("domain_share", DomainShare(c), c);
            loyalty += sum;
            lordsAll += lords.Count;
        }
        if (allOut > 0) Ledger.Set("crown_share", allIncome / allOut);
        Ledger.Set("lords", lordsAll);
        if (lordsAll > 0) Ledger.Set("lord_loyalty", loyalty / lordsAll);
    }

    // ------------------------------------------------------------------ invariants (Invariants.cs)

    /// <summary>
    /// The realm's part of <see cref="CheckInvariants"/>: every holding belongs to a living lord of its owner's realm
    /// (outside the day an owner changes, which the daily sync settles), lords hold their seats, a living lord has a
    /// living head of its house, no capital is a lordship, shares stay in range, and no rising outlives its crown.
    /// </summary>
    void CheckRealmInvariants(Action<string> bad)
    {
        var lords = State.Realm.Lords;
        // Owners changed since the last daily sync (later in today's tick): holdings follow tomorrow.
        bool pending = OwnershipVersion != realmSeenOwnership;
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            var ps = State.Provinces[p];
            if (ps.Holder < 0 || pending) continue;
            string where = $"province {p} ({ProvinceName(p)})";
            if (ps.Holder >= lords.Count) { bad($"{where}: holder {ps.Holder} is no lord"); continue; }
            var l = lords[ps.Holder];
            if (!l.Alive) bad($"{where}: held by lord {l.Id}, whose lordship has ended ({l.End})");
            else if (ps.Owner != l.Realm) bad($"{where}: held by lord {l.Id} of {CountryName(l.Realm)} but owned by {CountryName(ps.Owner)}");
            if (ps.Owner >= 0 && State.Countries[ps.Owner].Capital == p) bad($"{where}: the capital of {CountryName(ps.Owner)} is a lordship");
        }
        foreach (var l in lords)
        {
            // A realm annexed later in today's tick (a peace on the first of the month) leaves its lords to the same sync.
            if (!l.Alive || pending) continue;
            string who = $"lord {l.Id} (House {HouseName(l.House)})";
            if (l.Realm < 0 || l.Realm >= State.Countries.Count || !State.Countries[l.Realm].Alive) bad($"{who}: realm {l.Realm} is not a living country");
            if (HoldingsOf(l.Id).Count == 0) bad($"{who}: alive with no holdings");
            else if (State.Provinces[l.Seat].Holder != l.Id) bad($"{who}: does not hold its seat {ProvinceName(l.Seat)}");
            if (Ch(HouseById(l.House)?.Head ?? -1) is not { Alive: true }) bad($"{who}: its house has no living head");
            if (!(l.Compliance >= 0 && l.Compliance <= 1) || !double.IsFinite(l.Loyalty) || !double.IsFinite(l.Treasury) || !(l.Retinue >= 0))
                bad($"{who}: compliance {l.Compliance}, loyalty {l.Loyalty}, treasury {l.Treasury}, retinue {l.Retinue}");
        }
        foreach (var c in State.Countries)
        {
            if (!c.Alive) continue;
            var cr = RealmOf(c.Id);
            if (cr.RebelFrom >= 0 && cr.RebelOutcome == 0 && WarBetween(c.Id, cr.RebelFrom) == null
                && cr.RebelFrom < State.Countries.Count && State.Countries[cr.RebelFrom].Alive && !RealmOf(cr.RebelFrom).Rebels.Contains(c.Id))
                bad($"country {c.Id} ({c.Name}): a rising its crown no longer follows");
        }
        foreach (var ch in State.Characters)
            if ((ch.Flags & CharacterFlags.LeftRecord) != 0 && ch.Alive) bad($"character {ch.Id}: left the record but alive");
    }
}
