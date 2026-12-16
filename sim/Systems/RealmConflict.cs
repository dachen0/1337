using Sim.State;

namespace Sim;

/// <summary>
/// Lords against their crown (docs/design/realm.md "Behaviour"): grievances when the crown leaves their lands to
/// the enemy, defection to an occupier, and revolt, where the rebels' lands become a country of their own at war
/// with the crown. Each is an outcome of loyalty, strength and opportunity, drawn monthly with a rate.
/// </summary>
public sealed partial class Simulation
{
    int[] crownStrengthDay = Array.Empty<int>();
    double[] crownStrength = Array.Empty<double>();

    /// <summary>The crown's strength, cached for the day (loyalty asks for it once per lord).</summary>
    double CrownStrengthToday(int c)
    {
        int n = State.Countries.Count;
        if (crownStrengthDay.Length != n)
        {
            crownStrengthDay = new int[n];
            Array.Fill(crownStrengthDay, int.MinValue);
            crownStrength = new double[n];
        }
        if (crownStrengthDay[c] != State.Day)
        {
            crownStrengthDay[c] = State.Day;
            crownStrength[c] = CrownStrength(c);
        }
        return crownStrength[c];
    }

    // ------------------------------------------------------------------ war: abandonment and defection

    /// <summary>
    /// A lord whose seat or most of whose land is occupied: it remembers that the crown left it to the enemy (more
    /// each month), and below <c>defect_loyalty</c> it may go over to the occupier with all its lands. Returns true
    /// if the lord defected.
    /// </summary>
    bool LordAtWar(Lord l, double loyalty)
    {
        var holdings = HoldingsOf(l.Id);
        double all = 0, occupied = 0;
        int occupier = -1;
        double best = 0;
        Span<int> who = stackalloc int[4];
        Span<double> how = stackalloc double[4];
        int nWho = 0;
        foreach (int p in holdings)
        {
            var ps = State.Provinces[p];
            double pop = TotalPop(p) + 1;
            all += pop;
            if (ps.Controller == ps.Owner || !AtWar(ps.Controller, l.Realm)) continue;
            occupied += pop;
            int k = 0;
            while (k < nWho && who[k] != ps.Controller) k++;
            if (k == nWho && nWho < who.Length) { who[nWho] = ps.Controller; how[nWho] = 0; nWho++; }
            if (k < nWho) how[k] += pop;
        }
        for (int k = 0; k < nWho; k++)
            if (how[k] > best) { best = how[k]; occupier = who[k]; }
        var seat = State.Provinces[l.Seat];
        bool seatTaken = seat.Controller != seat.Owner && AtWar(seat.Controller, l.Realm);
        if (seatTaken) occupier = seat.Controller;
        if (occupier < 0 || (!seatTaken && occupied < 0.5 * all)) return false;

        // The grievance grows each month the crown leaves the lands to the enemy (one memory per war).
        var war = WarBetween(l.Realm, occupier);
        if (war != null)
        {
            string reason = $"Left to the enemy in the {war.Name}";
            var m = l.Memories.FirstOrDefault(x => x.Reason == reason);
            if (m == null) Remember(l, reason, RR.AbandonedPerMonth);
            else
            {
                m.Value = Math.Max(RR.AbandonedCap, MemoryNow(m) + RR.AbandonedPerMonth);
                m.Day = State.Day;
            }
            l.AbandonedWar = war.Id;
        }
        if (loyalty >= RR.DefectLoyalty || IsPlayerLord(l)) return false;
        double chance = Math.Min(RR.DefectMaxChance, (RR.DefectLoyalty - loyalty) * RR.DefectChancePerPoint);
        if (!Rng.Chance(chance)) return false;
        Defect(l, occupier);
        return true;
    }

    /// <summary>The player's own lords are never controlled by the player; reserved for a later "lord" play mode.</summary>
    static bool IsPlayerLord(Lord l) => false;

    /// <summary>The lord goes over to the occupier with all its lands, which become the occupier's.</summary>
    void Defect(Lord l, int to)
    {
        int from = l.Realm;
        var provinces = HoldingsOf(l.Id).ToList();
        l.DefectedFrom = from;
        ChangeLiege(l, to, $"Came over to {CountryName(to)}", RR.NewLiege);
        foreach (int p in provinces)
            if (State.Provinces[p].Owner == from) SetOwner(p, to);
        realmSeenOwnership = OwnershipVersion;
        RealmOf(from).Defections++;
        RealmOf(to).DefectionsGained++;
        RealmChanged();
        RecomputeGrip(from);
        RecomputeGrip(to);
        Post(MessageKind.Major, $"{LordName(l)} has gone over to {CountryName(to)} with its lands ({string.Join(", ", provinces.Select(ProvinceName))})!", from, to);
        if (ProvincesOf(from).Count == 0) { Annex(from, to); return; }
        if (provinces.Contains(State.Countries[from].Capital)) { MoveCapital(from); KeepCapitalInDomain(from); }
    }

    // ------------------------------------------------------------------ revolt

    /// <summary>
    /// A lord far below <c>revolt_loyalty</c> counts who would rise with it (lords below <c>like_minded_loyalty</c>)
    /// against who would stand by the crown (its armies and own levy, and the other lords). If the rebels are strong
    /// enough, it rises with a monthly chance growing with its grievance, higher while the crown is at war.
    /// Returns true if it rose.
    /// </summary>
    bool ConsiderRevolt(Lord l, double loyalty)
    {
        var r = RR;
        if (loyalty >= r.RevoltLoyalty || IsPlayerLord(l)) return false;
        int c = l.Realm;
        if (RealmOf(c).RebelFrom >= 0 && RealmOf(c).RebelOutcome == 0) return false; // a rebel realm does not split while it fights
        var head = LordHead(l);
        if (head == null || !IsAdult(head) || State.Provinces[l.Seat].Controller != c || l.Seat == State.Countries[c].Capital) return false;
        var (rebels, rebelStrength, loyalStrength) = RevoltOdds(l);
        if (rebelStrength < r.RevoltPowerRatio * loyalStrength) return false;
        double chance = Math.Min(r.RevoltMaxChance, (r.RevoltLoyalty - loyalty) * r.RevoltChancePerPoint);
        if (AtWarAny(c)) chance *= 2;
        if (!Rng.Chance(chance)) return false;
        Revolt(l, rebels);
        return true;
    }

    /// <summary>
    /// Makes a lord rise now with the lords who would join it (debug console and tests). Returns the new country, or
    /// -1 if the lord cannot (no such lord, or its head is not an adult).
    /// </summary>
    public int StartRevolt(int lordId)
    {
        var l = LordById(lordId);
        if (l == null || !l.Alive || LordHead(l) is not { } head || !IsAdult(head) || l.Seat == State.Countries[l.Realm].Capital) return -1;
        var (rebels, _, _) = RevoltOdds(l);
        return Revolt(l, rebels);
    }

    /// <summary>Who would rise with a lord, and the strength of the rebels against the crown's side.</summary>
    public (List<int> Rebels, double Rebel, double Loyal) RevoltOdds(Lord l)
    {
        int c = l.Realm;
        var rebels = new List<int> { l.Id };
        double rebel = LordStrength(l.Id), loyal = CrownStrengthToday(c);
        foreach (int id in LordsOf(c))
        {
            if (id == l.Id) continue;
            var o = State.Realm.Lords[id];
            // A lord whose seat an enemy holds cannot rise (nor send men to the crown); nor can one sitting at the capital.
            if (State.Provinces[o.Seat].Controller != c || o.Seat == State.Countries[c].Capital) continue;
            double s = LordStrength(id);
            if (o.Loyalty < RR.LikeMindedLoyalty) { rebels.Add(id); rebel += s; }
            else if (o.Loyalty >= RR.LoyalLoyalty) loyal += s;
        }
        return (rebels, rebel, loyal);
    }

    /// <summary>
    /// The rising: the leader's head becomes the ruler of a new country made of the rebels' lands (the leader's as
    /// its domain, the others' as its lordships), with armies of their retinues and levies, at war with the crown.
    /// </summary>
    internal int Revolt(Lord leader, List<int> rebels)
    {
        int crown = leader.Realm;
        var head = LordHead(leader)!;
        var house = HouseById(leader.House)!;
        var old = State.Countries[crown];
        int id = State.Countries.Count;
        var country = new Country
        {
            Id = id,
            Tag = UniqueTag(house.Name),
            Name = ProvinceName(leader.Seat),
            Color = RebelColor(old.Color, id),
            Capital = leader.Seat,
            PrimaryCulture = house.Culture,
            Religion = house.Religion,
            Aggressiveness = 1,
            Builder = 1,
            Succession = old.Succession,
        };
        State.Countries.Add(country);
        ownedDirty = true;
        WarsChanged();
        var cr = RealmOf(id);
        cr.Type = RealmOf(crown).Type;
        cr.RebelFrom = crown;
        RealmOf(crown).Revolts++;
        int landsBefore = 0;

        double men = 0, gold = 0;
        var armies = new List<(int Seat, double Men)>();
        foreach (int lid in rebels)
        {
            var l = State.Realm.Lords[lid];
            double m = l.Retinue + LevyPool(lid) * RR.LevyTurnout;
            men += m;
            armies.Add((l.Seat, m));
            gold += Math.Max(0, l.Treasury);
            l.Retinue = 0;
            l.Treasury = Math.Min(l.Treasury, 0);
            foreach (int p in HoldingsOf(lid).ToList())
            {
                var ps = State.Provinces[p];
                if (ps.Owner == crown && ps.Controller == crown && p != old.Capital) { SetOwner(p, id); landsBefore++; }
            }
        }
        country.Treasury = gold;
        cr.RebelLands = landsBefore;
        foreach (int lid in rebels)
        {
            if (lid == leader.Id) continue;
            ChangeLiege(State.Realm.Lords[lid], id, $"Rose with House {house.Name} against {old.Name}", 10);
        }
        foreach (var ch in State.Characters)
            if (ch.Alive && ch.House == house.Id && ch.Country == crown && RealmRuledBy(ch.Id) < 0) MoveTo(ch, id);
        EndLord(leader, LordEnd.Seceded);
        Crown(id, head, "Rebellion", null);
        realmSeenOwnership = OwnershipVersion;
        foreach (var (seat, m) in armies)
        {
            int regiments = (int)Math.Round(m / D.RegimentSize);
            if (regiments >= 1 && State.Provinces[seat].Owner == id) CreateArmy(id, seat, regiments, 1.0);
        }
        UpdateCountryStats(country);
        country.Manpower = country.MaxManpower * 0.5;
        RealmChanged();
        RecomputeGrip(crown);
        RecomputeGrip(id);
        ScheduleRealmMonth(id);
        DeclareWar(id, crown);
        string with = rebels.Count > 1 ? $", joined by {rebels.Count - 1} other lord{(rebels.Count > 2 ? "s" : "")}," : "";
        Post(MessageKind.Major, $"{FullName(head)} has risen in revolt against {old.Name}{with} and rules {country.Name} as its own " +
                                $"({ProvincesOf(id).Count} provinces, {men / 1000:F1}k men)!", crown, id);
        return id;
    }

    string UniqueTag(string name)
    {
        string root = new string(name.Where(char.IsLetter).Select(char.ToUpperInvariant).Take(2).ToArray()).PadRight(2, 'X');
        for (int i = 0; ; i++)
        {
            string tag = root + (char)('A' + i % 26) + (i >= 26 ? (i / 26).ToString() : "");
            if (!State.Countries.Any(c => c.Tag == tag)) return tag;
        }
    }

    /// <summary>A colour near the crown's, shifted so the rebels stand out.</summary>
    static uint RebelColor(uint baseColor, int salt)
    {
        int r = (int)(baseColor >> 16) & 255, g = (int)(baseColor >> 8) & 255, b = (int)baseColor & 255;
        uint h = (uint)salt * 2654435761u;
        r = Math.Clamp(r + (int)(h % 120) - 60, 20, 235);
        g = Math.Clamp(g + (int)((h >> 8) % 120) - 60, 20, 235);
        b = Math.Clamp(b + (int)((h >> 16) % 120) - 60, 20, 235);
        return (uint)((r << 16) | (g << 8) | b);
    }

    /// <summary>
    /// Monthly, for a crown: how its rebellions stand. A rebel country that has been annexed was crushed: the other
    /// lords have seen the crown's strength. One at peace with the crown either won its independence (it kept its lands
    /// and was ahead in the war when it ended) or submitted on terms: its house comes back as a lordship of the crown
    /// with what it still holds and a privilege won, as most risings that were neither crushed nor victorious ended.
    /// </summary>
    void CheckRebellion(int c)
    {
        var list = State.Realm.Countries;
        for (int i = 0; i < list.Count && i < State.Countries.Count; i++)
        {
            var cr = list[i];
            if (cr.RebelFrom != c || cr.RebelOutcome != 0) continue;
            var rebel = State.Countries[i];
            if (!rebel.Alive)
            {
                cr.RebelOutcome = 1;
                RealmOf(c).RevoltsCrushed++;
                foreach (int id in LordsOf(c)) Remember(State.Realm.Lords[id], $"Saw the rising of {rebel.Name} crushed", RR.RevoltCrushed);
                if (IsPlayer(c)) Post(MessageKind.Good, $"The rising of {rebel.Name} has been crushed; the rebels' lands are confiscated.", c);
            }
            else if (WarBetween(i, c) is { } war) cr.RebelScore = WarScore(war, i);
            else if (cr.RebelScore >= RR.RevoltIndependenceScore && ProvincesOf(i).Count >= cr.RebelLands)
            {
                cr.RebelOutcome = 2;
                RealmOf(c).RevoltsWon++;
                Post(MessageKind.Major, $"{rebel.Name} has won its independence from {CountryName(c)}.", c, i);
            }
            else SubmitOnTerms(i, c);
        }
    }

    /// <summary>
    /// A rising that ends in a peace short of independence: the rebel house submits and holds what it still has as a
    /// lordship of the crown again, with a privilege it lacked (if there is one to win) and the memory of the terms.
    /// </summary>
    void SubmitOnTerms(int rebelId, int crown)
    {
        var cr = RealmOf(rebelId);
        var rebel = State.Countries[rebelId];
        var head = rebel.Ruler >= 0 ? Ch(rebel.Ruler) : null;
        int house = head?.House ?? -1;
        var lands = ProvincesOf(rebelId).ToList();
        cr.RebelOutcome = 3;
        RealmOf(crown).RevoltsSettled++;
        int seat = lands.Contains(rebel.Capital) ? rebel.Capital : lands.Count > 0 ? lands[0] : -1;
        // The rebel's own lords come back with it, under the crown.
        foreach (int id in LordsOf(rebelId).ToList())
            ChangeLiege(State.Realm.Lords[id], crown, $"Submitted with {rebel.Name}", 0);
        foreach (int p in lands) SetOwner(p, crown);
        Annex(rebelId, crown);
        Depose(rebel);
        if (house >= 0 && seat >= 0)
        {
            var rt = RealmType(crown);
            var l = NewLord(house, crown, seat, rt);
            foreach (int p in lands)
                if (State.Provinces[p].Holder < 0 && State.Provinces[p].Owner == crown) State.Provinces[p].Holder = l.Id;
            var won = Data.Privileges.All.FirstOrDefault(pr => !l.Privileges.Contains(pr.Id));
            if (won != null) l.Privileges.Add(won.Id);
            Remember(l, $"Won terms from {CountryName(crown)}" + (won != null ? $" ({won.Name})" : ""), RR.RevoltTerms);
            l.Treasury = Math.Max(0, rebel.Treasury);
            RealmChanged();
            l.Loyalty = Loyalty(l);
            ScheduleLord(l.Id);
        }
        RecomputeGrip(crown);
        Post(MessageKind.Major, $"The rising of {rebel.Name} has ended: House {(house >= 0 ? HouseById(house)?.Name : "?")} submits to {CountryName(crown)} on terms.", crown);
    }
}
