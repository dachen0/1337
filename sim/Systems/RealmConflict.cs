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
    /// <summary>How the leader of a rising took its throne (its reign is not counted in reign statistics).</summary>
    public const string HowRising = "Rebellion";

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
        RealmOf(from).Defections++;
        RealmOf(to).DefectionsGained++;
        RealmChanged();
        RecomputeGrip(from);
        RecomputeGrip(to);
        Post(MessageKind.Major, $"{LordName(l)} has gone over to {CountryName(to)} with its lands ({string.Join(", ", provinces.Select(ProvinceName))})!", from, to);
        ChronicleTag("defection", Importance.Notable, provinces.ToArray(), LordHead(l) is { } dh ? new[] { dh.Id } : null);
        Ledger.Track("defections", 1, from);
        Ledger.Track("defections", 1);
        if (ProvincesOf(from).Count == 0) { Annex(from, to); return; }
        if (provinces.Contains(State.Countries[from].Capital)) { MoveCapital(from); KeepCapitalInDomain(from); }
    }

    // ------------------------------------------------------------------ revolt

    /// <summary>
    /// A lord far below <c>revolt_loyalty</c> counts who would rise with it (lords below <c>like_minded_loyalty</c>)
    /// against who would stand by the crown (its armies and own levy, and the other lords). If the rebels are strong
    /// enough, and its grievance has lasted a year, it rises with a monthly chance (drawn twice a year) growing with its
    /// grievance, higher while the crown is at war.
    /// Returns true if it rose.
    /// </summary>
    bool ConsiderRevolt(Lord l, double loyalty)
    {
        var r = RR;
        if (loyalty >= r.RevoltLoyalty) { l.RestiveSince = -1; return false; }
        // Risings grow from grievances that last: a lord rises only after a year below the threshold.
        if (l.RestiveSince < 0) l.RestiveSince = State.Day;
        if (State.Day - l.RestiveSince < r.RevoltGrievanceDays || IsPlayerLord(l)) return false;
        int c = l.Realm;
        if (RealmOf(c).RebelFrom >= 0 && RealmOf(c).RebelOutcome == 0) return false; // a rebel realm does not split while it fights
        var head = LordHead(l);
        if (head == null || !IsAdult(head) || State.Provinces[l.Seat].Controller != c || l.Seat == State.Countries[c].Capital) return false;
        if (RealmRuledBy(head.Id) >= 0) return false; // a lord whose head wears another crown does not rise for a second
        var (rebels, rebelStrength, loyalStrength) = RevoltOdds(l);
        if (rebelStrength < r.RevoltPowerRatio * loyalStrength) return false;
        double chance = Math.Min(r.RevoltMaxChance, (r.RevoltLoyalty - loyalty) * r.RevoltChancePerPoint);
        if (AtWarAny(c)) chance *= 2;
        chance = 1 - Math.Pow(1 - Math.Min(1, chance), LordThinkMonths); // a monthly chance, over the half-year
        if (!Rng.Chance(chance)) return false;
        if (SR.Enabled) return RiseOrDemand(l, rebels);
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
        if (l == null || !l.Alive || LordHead(l) is not { } head || !IsAdult(head) || l.Seat == State.Countries[l.Realm].Capital || RealmRuledBy(head.Id) >= 0) return -1;
        var (rebels, _, _) = RevoltOdds(l);
        var plan = SR.Enabled ? PlanRising(l, rebels) : null;
        return Revolt(l, plan?.Rebels ?? rebels, plan);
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
    /// With a <paramref name="plan"/> (SuccessionRisings.cs) the war is fought for the plan's aim, and a claimant who
    /// is not the leader's head rules the rebel country in its place; <paramref name="counted"/>: the rising was
    /// already counted when its demand was made.
    /// </summary>
    public int Revolt(Lord leader, List<int> rebels, RisingPlan? plan = null, bool counted = false)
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
        if (!counted) RealmOf(crown).Revolts++;
        RealmOf(crown).Rebels.Add(id);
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
        cr.CustomDomain = HoldingsOf(leader.Id).Count > 0 ? (double)HoldingsOf(leader.Id).Count / Math.Max(1, landsBefore) : 0;
        foreach (int lid in rebels)
        {
            if (lid == leader.Id) continue;
            ChangeLiege(State.Realm.Lords[lid], id, $"Rose with House {house.Name} against {old.Name}", 10);
        }
        foreach (var ch in State.Characters)
            if (ch.Alive && ch.House == house.Id && ch.Country == crown && RealmRuledBy(ch.Id) < 0) MoveTo(ch, id);
        EndLord(leader, LordEnd.Seceded);
        var claimant = plan?.Aim == RisingAim.Crown && plan.Claimant is { Alive: true } pc && RealmRuledBy(pc.Id) < 0 ? plan.Claimant : null;
        Crown(id, claimant ?? head, HowRising, null);
        if (plan != null) RecordRising(id, crown, plan, house.Id);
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
        StartWar(id, crown, plan != null ? WarAimOf(plan.Aim) : WarAimKind.Independence, callAllies: false);
        string with = rebels.Count > 1 ? $", joined by {rebels.Count - 1} other lord{(rebels.Count > 2 ? "s" : "")}," : "";
        string aim = plan == null ? $"and rules {country.Name} as its own" : plan.Aim switch
        {
            RisingAim.Crown when claimant != null => $"for {(claimant == head ? "his own" : $"{FullName(claimant)}'s")} claim to the crown",
            RisingAim.Crown => "to force a council of the lords on the king",
            RisingAim.Independence => $"for the independence of {country.Name}",
            _ => "for redress of their grievances",
        };
        Post(MessageKind.Major, $"{FullName(head)} has risen in revolt against {old.Name}{with} {aim} " +
                                $"({ProvincesOf(id).Count} provinces, {men / 1000:F1}k men)!", crown, id);
        ChronicleTag("revolt", Importance.Major, ProvincesOf(id).ToArray(), claimant != null && claimant != head ? new[] { head.Id, claimant.Id } : new[] { head.Id });
        if (!counted)
        {
            Ledger.Track("revolts", 1, crown);
            Ledger.Track("revolts", 1);
        }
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
    /// Monthly, for a crown: how its rebellions stand. A rising collapses when its seat falls to the crown's side, or
    /// when its host is gone and the crown is well ahead: the rebel house is attainted and its lands forfeit (the
    /// crown keeps them or grants them to loyal lords). One annexed in a peace was crushed too. One at peace with the
    /// crown either won its independence (it kept its lands and was ahead when the war ended) or submitted on terms:
    /// its house comes back as a lordship of the crown with what it still holds and a privilege won.
    /// </summary>
    void CheckRebellion(int c)
    {
        var rebels = RealmOf(c).Rebels;
        for (int k = rebels.Count - 1; k >= 0; k--)
        {
            int i = rebels[k];
            var cr = RealmOf(i);
            if (cr.RebelOutcome != 0) { rebels.RemoveAt(k); continue; }
            var rebel = State.Countries[i];
            if (!rebel.Alive) Crushed(i, c, attainted: false);
            else if (WarBetween(i, c) is { } war)
            {
                cr.RebelScore = WarScore(war, i);
                int seat = rebel.Capital;
                bool seatFallen = seat < 0 || (State.Provinces[seat].Controller != i && AtWar(State.Provinces[seat].Controller, i));
                bool hostGone = !ArmiesOf(i).Any() && cr.RebelScore <= -RR.RevoltCollapseScore;
                if (seatFallen || hostGone) Attaint(i, c, seatFallen ? "its seat has fallen" : "its host is broken");
                else if (SR.Enabled && RisingCheck(i, c, war)) { }
                // A rising does not smoulder for ever: after revolt_max_years it ends as the war stands.
                else if (State.Day - war.StartDay >= (SR.Enabled ? RisingMaxYears(i) : RR.RevoltMaxYears) * 365)
                {
                    if (SR.Enabled) EndRising(i, c, atPeace: false);
                    else if (cr.RebelScore >= RR.RevoltIndependenceScore && CanStandAlone(i) && CanLeave(i, c)) WinIndependence(i, c);
                    else if (cr.RebelScore < RR.RevoltTermsScore) Attaint(i, c, "its cause is lost");
                    else SubmitOnTerms(i, c);
                }
            }
            // A war for the throne under a truce: the rising stands; a long stalemate ends in a compromise (1153).
            else if (SR.Enabled && DisputeBetween(i, c) is { } suspended) RisingUnderTruce(i, c, suspended);
            else if (SR.Enabled) EndRising(i, c, atPeace: true);
            else if (cr.RebelScore >= RR.RevoltIndependenceScore && ProvincesOf(i).Count >= cr.RebelLands && CanStandAlone(i) && CanLeave(i, c))
                WinIndependence(i, c);
            // A peace that cost the rebels land, or found them short of revolt_terms_score, gives them no terms.
            else if (ProvincesOf(i).Count < cr.RebelLands || cr.RebelScore < RR.RevoltTermsScore)
                Attaint(i, c, cr.RebelScore < 0 || ProvincesOf(i).Count < cr.RebelLands ? "it lost the war" : "it won no terms");
            else SubmitOnTerms(i, c);
            if (cr.RebelOutcome != 0) rebels.RemoveAt(k);
        }
    }

    void WinIndependence(int rebelId, int crown)
    {
        RisingClosed(rebelId, 2);
        RealmOf(rebelId).RebelOutcome = 2;
        RealmOf(crown).RevoltsWon++;
        // The leader of the rising is now a ruler (until then the rising's "reign" is not one).
        var reigns = State.Countries[rebelId].Reigns;
        if (reigns.Count > 0 && reigns[^1].How == HowRising) reigns[^1].How = "Independence";
        Post(MessageKind.Major, $"{CountryName(rebelId)} has won its independence from {CountryName(crown)}.", crown, rebelId);
        ChronicleTag("revolt", Importance.Major, ProvincesOf(rebelId).ToArray());
    }

    /// <summary>
    /// A rising whose crown has fallen to another power: it submits on terms to the conqueror, or, if that power is
    /// gone too or the rising is large enough to stand alone, it is independent.
    /// </summary>
    void CheckOrphanedRising(int c)
    {
        var cr = RealmOf(c);
        if (cr.RebelFrom < 0 || cr.RebelOutcome != 0) return;
        int crown = cr.RebelFrom;
        if (crown < State.Countries.Count && State.Countries[crown].Alive) return;
        int heir = crown < State.Countries.Count ? State.Countries[crown].AnnexedBy : -1;
        if (CanStandAlone(c) || heir < 0 || heir == c || !State.Countries[heir].Alive || AtWar(c, heir)) WinIndependence(c, crown);
        else SubmitOnTerms(c, heir);
    }

    /// <summary>A rising wins its independence only as a realm that could stand: at least min_provinces_for_lords.</summary>
    bool CanStandAlone(int rebel) => ProvincesOf(rebel).Count >= RR.MinProvincesForLords;

    /// <summary>
    /// Whether a rising that wins leaves the realm or only wins terms from it. Lords who beat their king at the heart
    /// of the realm do not found a kingdom there: they bind him. A rising leaves only from the edge: its seat far
    /// from every seat of the crown by messenger (nearer will do where its people are not the crown's), and its
    /// lands the lesser part of the realm.
    /// </summary>
    public bool CanLeave(int rebel, int crown, Breakdown? b = null)
    {
        var r = RR;
        int mine = ProvincesOf(rebel).Count, theirs = crown >= 0 && crown < State.Countries.Count ? ProvincesOf(crown).Count : 0;
        double days = r.GripMaxDays;
        int seat = State.Countries[rebel].Capital;
        var seats = crown >= 0 && crown < State.Countries.Count && State.Countries[crown].Alive ? CrownSeats(crown) : new List<int>();
        if (seat >= 0 && seats.Count > 0)
        {
            ClearTargets();
            MarkTarget(seat);
            GripSearch(seats, r.GripMaxDays, null, 1);
            double d = GripDistance(seat);
            if (double.IsFinite(d)) days = d;
        }
        return CanLeaveFrom(days, State.Countries[rebel].PrimaryCulture, mine, theirs, crown, b);
    }

    /// <summary>
    /// The test of <see cref="CanLeave"/> from its parts (also before a rising, from a lord's seat): days from the
    /// crown's nearest seat, the rebels' culture, their provinces and the crown's.
    /// </summary>
    public bool CanLeaveFrom(double days, int culture, int mine, int theirs, int crown, Breakdown? b = null)
    {
        var r = RR;
        double share = mine + theirs > 0 ? (double)mine / (mine + theirs) : 1;
        bool foreign = crown >= 0 && crown < State.Countries.Count && culture >= 0 && culture != State.Countries[crown].PrimaryCulture;
        double need = foreign ? r.RevoltIndependenceDays / 2 : r.RevoltIndependenceDays;
        b?.Add($"Its seat is {days:F0} days from the crown's nearest seat (it needs {need:F0}{(foreign ? ": its people are not the crown's" : "")})", days - need);
        b?.Add($"It holds {share:P0} of the realm's land (it must hold less than {r.RevoltIndependenceMaxShare:P0})", r.RevoltIndependenceMaxShare - share);
        return days >= need && share < r.RevoltIndependenceMaxShare;
    }

    void Crushed(int rebelId, int crown, bool attainted)
    {
        var rebel = State.Countries[rebelId];
        RisingClosed(rebelId, 1);
        RealmOf(rebelId).RebelOutcome = 1;
        RealmOf(crown).RevoltsCrushed++;
        foreach (int id in LordsOf(crown)) Remember(State.Realm.Lords[id], $"Saw the rising of {rebel.Name} crushed", RR.RevoltCrushed);
        if (!attainted)
        {
            Post(MessageKind.Major, $"The rising of {rebel.Name} against {CountryName(crown)} has been crushed; the rebels' lands are forfeit.", crown);
            ChronicleTag("revolt", Importance.Major);
        }
    }

    /// <summary>
    /// The rising collapses: the rebel country's lands return to the crown, its house is attainted (it holds
    /// nothing), and the crown keeps the forfeit lands or grants them to its loyal lords (<see cref="Patronage"/>).
    /// </summary>
    void Attaint(int rebelId, int crown, string why)
    {
        var rebel = State.Countries[rebelId];
        var head = Ch(rebel.Ruler);
        var lands = ProvincesOf(rebelId).ToList();
        if (SR.Enabled) OnAttainted(rebelId, crown);
        foreach (int p in lands)
        {
            SetOwner(p, crown);
            SetController(p, crown);
        }
        Annex(rebelId, crown, announce: false);
        Depose(rebel);
        Crushed(rebelId, crown, attainted: true);
        Post(MessageKind.Major, $"The rising of {rebel.Name} has collapsed ({why}): " +
                                $"{(head != null ? $"House {HouseName(head.House)}" : "the rebel house")} is attainted and its lands are forfeit to {CountryName(crown)}.", crown);
        ChronicleTag("revolt", Importance.Major, lands.ToArray(), head != null ? new[] { head.Id } : null);
        SyncHoldings();
        realmSeenOwnership = OwnershipVersion;
        Patronage(crown, lands.Where(p => State.Provinces[p].Owner == crown && State.Provinces[p].Holder < 0).ToList(), rebel.Name);
        CarryOutExecution();
    }

    /// <summary>
    /// A rising that ends in a peace short of independence: the rebel house submits and holds what it still has as a
    /// lordship of the crown again, with a privilege it lacked (if there is one to win) and the memory of the terms.
    /// </summary>
    void SubmitOnTerms(int rebelId, int crown, bool victory = false)
    {
        var cr = RealmOf(rebelId);
        var rebel = State.Countries[rebelId];
        var head = rebel.Ruler >= 0 ? Ch(rebel.Ruler) : null;
        // A rising for a claimant is led by a lord's house, not the claimant's: that house comes back as the lordship.
        // (If that house has died out meanwhile, nobody comes back as the lordship: the lands stay the crown's.)
        int house = RisingRecord(rebelId)?.LeaderHouse is int lh && lh >= 0
            ? (HouseById(lh) is { Extinct: false } lhh && Ch(lhh.Head) is { Alive: true } ? lh : -1)
            : head?.House ?? -1;
        var lands = ProvincesOf(rebelId).ToList();
        RisingClosed(rebelId, 3);
        cr.RebelOutcome = 3;
        if (!victory) RealmOf(crown).RevoltsSettled++;
        int seat = lands.Contains(rebel.Capital) ? rebel.Capital : lands.Count > 0 ? lands[0] : -1;
        // The rebel's own lords come back with it, under the crown, and share the terms it won.
        foreach (int id in LordsOf(rebelId).ToList())
            ChangeLiege(State.Realm.Lords[id], crown, $"Won terms from {CountryName(crown)} with {rebel.Name}", RR.RevoltTerms);
        foreach (int p in lands) SetOwner(p, crown);
        Annex(rebelId, crown, announce: false);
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
        if (victory) return;
        Post(MessageKind.Major, $"The rising of {rebel.Name} has ended: House {(house >= 0 ? HouseById(house)?.Name : "?")} submits to {CountryName(crown)} on terms.", crown);
        ChronicleTag("revolt", Importance.Notable);
    }
}
