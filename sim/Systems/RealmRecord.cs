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
        CharacterVersion++;
    }
}
