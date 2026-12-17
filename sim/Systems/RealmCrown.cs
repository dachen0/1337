using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Commands of a crown towards its lords (docs/design/realm.md "Crown actions"). Player and AI alike.</summary>
public abstract record RealmCommand(int Country) : Command(Country);
/// <summary>Grants a province of the crown's domain to a lord, or (Lord -1) raises a new house to hold it.</summary>
public sealed record GrantProvinceCmd(int Country, int Province, int Lord, int House = -1, bool Quiet = false) : RealmCommand(Country);
/// <summary>Takes a lord's lands (Province -1: all of them) into the crown's domain.</summary>
public sealed record ConfiscateCmd(int Country, int Lord, int Province = -1) : RealmCommand(Country);
public sealed record GrantPrivilegeCmd(int Country, int Lord, string Privilege) : RealmCommand(Country);
public sealed record RevokePrivilegeCmd(int Country, int Lord, string Privilege) : RealmCommand(Country);
public sealed record GiftGoldCmd(int Country, int Lord, double Gold) : RealmCommand(Country);
/// <summary>Keeps lands that fell to the crown in the domain (the realm's business: fallen lands); lords may resent it.</summary>
public sealed record KeepFallenLandsCmd(int Country, int[] Provinces, string From, bool Price = true) : RealmCommand(Country);

public sealed partial class Simulation
{
    const string GiftReason = "A gift", PrivilegeReason = "Granted the privilege of";

    /// <summary>The lord remembers something the crown did (memory reason starting so) within the last years.</summary>
    bool RecentMemory(Lord l, string reason, double years)
    {
        foreach (var m in l.Memories)
            if (State.Day - m.Day < years * 365 && m.Reason.StartsWith(reason, StringComparison.Ordinal)) return true;
        return false;
    }

    CommandResult DoRealm(RealmCommand cmd) => cmd switch
    {
        GrantProvinceCmd g => DoGrant(g),
        KeepFallenLandsCmd k => DoKeepFallenLands(k),
        ConfiscateCmd c => DoConfiscate(c),
        GrantPrivilegeCmd g => DoGrantPrivilege(g),
        RevokePrivilegeCmd r => DoRevokePrivilege(r),
        GiftGoldCmd g => DoGift(g),
        _ => CommandResult.Fail("Unknown command"),
    };

    Lord? OwnLord(int country, int id) => LordById(id) is { Alive: true } l && l.Realm == country ? l : null;

    // ------------------------------------------------------------------ grant

    public string? CannotGrant(int c, int p, int lordId)
    {
        if (p < 0 || p >= State.Provinces.Length || Map.Provinces[p].Sea) return "No such province";
        var ps = State.Provinces[p];
        if (ps.Owner != c) return "Not your province";
        if (ps.Controller != c) return "Occupied";
        if (ps.Holder >= 0) return $"Held by {LordName(State.Realm.Lords[ps.Holder])}";
        if (State.Countries[c].Capital == p) return "The capital stays with the crown";
        if (lordId >= 0 && OwnLord(c, lordId) == null) return "No such lord in your realm";
        return null;
    }

    /// <summary>Loyalty a lord would gain from being granted a province: more for a small lord, capped.</summary>
    public double GrantGratitude(Lord l, int p)
    {
        double mine = 0;
        foreach (int q in HoldingsOf(l.Id)) mine += TotalPop(q);
        double v = RR.GrantLoyalty * Math.Sqrt((TotalPop(p) + 1) / Math.Max(1, mine));
        return Math.Clamp(v, 2, RR.GrantLoyaltyCap);
    }

    CommandResult DoGrant(GrantProvinceCmd g)
    {
        var why = CannotGrant(g.Country, g.Province, g.Lord);
        if (why != null) return CommandResult.Fail(why);
        var rt = RealmType(g.Country);
        Lord l;
        bool isNew = g.Lord < 0;
        if (isNew)
        {
            var house = HouseById(g.House);
            if (house != null && (house.Extinct || LordOfHouse(house.Id) != null || house.Ruled)) house = null;
            Character head;
            if (house == null)
            {
                var country = State.Countries[g.Country];
                head = Generator.FoundHouse(g.Country, 22, 45, country.PrimaryCulture, country.Religion);
                house = HouseById(head.House)!;
            }
            else head = Ch(house.Head)!;
            l = NewLord(house.Id, g.Country, g.Province, rt);
            l.Head = head.Id;
            l.CapitalDays = State.Provinces[g.Province].GripDays;
            RealmOf(g.Country).NewLords++;
            ScheduleLord(l.Id);
            Remember(l, $"Raised to the lordship of {ProvinceName(g.Province)}", RR.GrantLoyaltyCap);
        }
        else
        {
            l = State.Realm.Lords[g.Lord];
            if (!g.Quiet) Remember(l, $"Granted {ProvinceName(g.Province)}", GrantGratitude(l, g.Province));
        }
        State.Provinces[g.Province].Holder = l.Id;
        RealmOf(g.Country).Grants++;
        PersonsGrant(g.Country, l); // persons (PersonsTies.cs): the lord's head owes the ruler
        RealmChanged();
        RecomputeGrip(g.Country);
        l.Loyalty = Loyalty(l);
        return CommandResult.Done($"{ProvinceName(g.Province)} granted to {LordName(l)}.");
    }

    // ------------------------------------------------------------------ confiscate

    /// <summary>The crown has cause when the lord withholds its dues (compliance below <c>cause_compliance</c>).</summary>
    public bool HasCause(Lord l) => l.Compliance < RR.CauseCompliance;

    public string? CannotConfiscate(int c, int lordId, int p)
    {
        var l = OwnLord(c, lordId);
        if (l == null) return "No such lord in your realm";
        if (p >= 0 && (p >= State.Provinces.Length || State.Provinces[p].Holder != l.Id)) return "Not held by this lord";
        return null;
    }

    /// <summary>
    /// Would the lord resist a confiscation of all its lands by rising in revolt? It does if its side would be strong
    /// enough to rise at all (see <see cref="RevoltOdds"/>).
    /// </summary>
    public bool WouldResist(Lord l)
    {
        var (_, rebel, loyal) = RevoltOdds(l);
        var head = LordHead(l);
        // A lord whose head wears another crown does not rise for a second (as in ConsiderRevolt): he gives the land up.
        return head != null && IsAdult(head) && RealmRuledBy(head.Id) < 0 && rebel >= RR.RevoltPowerRatio * loyal;
    }

    CommandResult DoConfiscate(ConfiscateCmd cmd)
    {
        var why = CannotConfiscate(cmd.Country, cmd.Lord, cmd.Province);
        if (why != null) return CommandResult.Fail(why);
        var l = State.Realm.Lords[cmd.Lord];
        bool cause = HasCause(l);
        bool all = cmd.Province < 0 || HoldingsOf(l.Id).Count == 1;
        foreach (int id in LordsOf(cmd.Country))
            if (id != l.Id)
                Remember(State.Realm.Lords[id], cause ? $"The crown took the lands of House {HouseName(l.House)} for withheld dues"
                                                      : $"The crown seized the lands of House {HouseName(l.House)} without cause",
                         cause ? RR.ConfiscateWithCause : RR.ConfiscateWithoutCause);
        if (all && WouldResist(l))
        {
            var (rebels, _, _) = RevoltOdds(l);
            int rebel = Revolt(l, rebels);
            return CommandResult.Done($"{LordName(l)} refuses to give up its lands and rises in revolt as {CountryName(rebel)}!");
        }
        RealmOf(cmd.Country).Confiscations++;
        PersonsConfiscated(cmd.Country, l); // persons (PersonsTies.cs): lands taken, a named wrong
        string names;
        if (all)
        {
            names = HoldingNames(l.Id);
            var lands = HoldingsOf(l.Id).ToList();
            EndLord(l, LordEnd.Confiscated);
            if (!IsPlayer(cmd.Country)) Patronage(cmd.Country, lands, $"House {HouseName(l.House)}", price: false);
        }
        else
        {
            names = ProvinceName(cmd.Province);
            State.Provinces[cmd.Province].Holder = -1;
            Remember(l, $"The crown took {names}", cause ? -15 : -40);
            RealmChanged();
        }
        RecomputeGrip(cmd.Country);
        return CommandResult.Done($"{names} confiscated from House {HouseName(l.House)}{(cause ? " for withheld dues" : "")}.");
    }

    // ------------------------------------------------------------------ privileges and gifts

    public string? CannotGrantPrivilege(int c, int lordId, string privilege)
    {
        var l = OwnLord(c, lordId);
        if (l == null) return "No such lord in your realm";
        if (!Data.Privileges.TryGet(privilege, out _)) return "No such privilege";
        if (l.Privileges.Contains(privilege)) return "Already held";
        return null;
    }

    CommandResult DoGrantPrivilege(GrantPrivilegeCmd g)
    {
        var why = CannotGrantPrivilege(g.Country, g.Lord, g.Privilege);
        if (why != null) return CommandResult.Fail(why);
        var l = State.Realm.Lords[g.Lord];
        Data.Privileges.TryGet(g.Privilege, out var pr);
        l.Privileges.Add(g.Privilege);
        PersonsGrant(g.Country, l); // persons (PersonsTies.cs): the lord's head owes the ruler
        Remember(l, $"{PrivilegeReason} {pr!.Name.ToLowerInvariant()}", pr.Loyalty * RR.PrivilegeGrantMemory);
        l.Loyalty = Loyalty(l);
        RealmChanged();
        if (pr.Grip != 0) RecomputeGrip(g.Country);
        return CommandResult.Done($"{LordName(l)} now holds {pr.Name.ToLowerInvariant()}.");
    }

    public string? CannotRevokePrivilege(int c, int lordId, string privilege)
    {
        var l = OwnLord(c, lordId);
        if (l == null) return "No such lord in your realm";
        if (!l.Privileges.Contains(privilege)) return "Not held";
        return null;
    }

    CommandResult DoRevokePrivilege(RevokePrivilegeCmd r)
    {
        var why = CannotRevokePrivilege(r.Country, r.Lord, r.Privilege);
        if (why != null) return CommandResult.Fail(why);
        var l = State.Realm.Lords[r.Lord];
        var name = Data.Privileges.TryGet(r.Privilege, out var pr) ? pr.Name : r.Privilege;
        l.Privileges.Remove(r.Privilege);
        PrivilegeRevoked(l, r.Privilege, r.Country); // court step 3: a privilege this crown confirmed was a promise; revoking it breaks it
        Remember(l, $"Lost {name.ToLowerInvariant()}", (pr?.Loyalty ?? 5) * RR.PrivilegeRevokeMemory);
        l.Loyalty = Loyalty(l);
        RealmChanged();
        return CommandResult.Done($"{LordName(l)} no longer holds {name.ToLowerInvariant()}.");
    }

    /// <summary>Loyalty a gift buys: <c>gift_loyalty_per_month</c> per month of the lord's income, capped.</summary>
    public double GiftGratitude(Lord l, double gold) =>
        Math.Min(RR.GiftLoyaltyCap, RR.GiftLoyaltyPerMonth * gold / Math.Max(0.5, l.LastIncome));

    public string? CannotGift(int c, int lordId, double gold)
    {
        if (OwnLord(c, lordId) == null) return "No such lord in your realm";
        if (!(gold > 0)) return "Give some gold";
        if (State.Countries[c].Treasury < gold) return $"Not enough gold (need {gold:F0})";
        return null;
    }

    CommandResult DoGift(GiftGoldCmd g)
    {
        var why = CannotGift(g.Country, g.Lord, g.Gold);
        if (why != null) return CommandResult.Fail(why);
        var l = State.Realm.Lords[g.Lord];
        double v = GiftGratitude(l, g.Gold);
        State.Countries[g.Country].Treasury -= g.Gold;
        l.Treasury += g.Gold;
        Book(MoneyCause.GiftToLord, CrownKind(g.Country), LordKind(l), g.Gold); // money account (MoneyAccount.cs): counting only
        Remember(l, $"{GiftReason} of {g.Gold:F0} gold", v);
        l.Loyalty = Loyalty(l);
        RealmChanged();
        return CommandResult.Done($"{LordName(l)} received {g.Gold:F0} gold (loyalty {Breakdown.Signed(v, 0)}).");
    }

    // ------------------------------------------------------------------ building on crown land

    /// <summary>
    /// The crown builds only on its own domain (lords build on theirs); a royal castle must be some days from the
    /// crown's other seats to be worth one.
    /// </summary>
    string? RealmCannotBuild(int c, int p, BuildingDef b)
    {
        var ps = State.Provinces[p];
        if (ps.Holder >= 0 && ps.Holder < State.Realm.Lords.Count)
            return $"Held by {LordName(State.Realm.Lords[ps.Holder])}: lords build on their own land";
        if (b.Id == RR.RoyalCastle && ps.GripSeat >= 0 && ps.GripDays < RR.RoyalCastleMinDays)
            return $"Only {Breakdown.Num(ps.GripDays, 0)} days from {ProvinceName(ps.GripSeat)}: a royal castle needs {Breakdown.Num(RR.RoyalCastleMinDays, 0)}";
        return null;
    }

    // ------------------------------------------------------------------ the crown's AI

    /// <summary>
    /// An AI ruler's dealings with its lords, monthly: soothe a dangerous lord with gold or a privilege, take back the
    /// lands of one that withholds its dues when the crown is far stronger, grant distant domain it cannot hold
    /// firmly, and build a royal castle where much of its domain is out of reach.
    /// </summary>
    void CrownAi(int c)
    {
        var lords = LordsOf(c);
        var country = State.Countries[c];
        var r = RR;
        if (lords.Count > 0)
        {
            // The most dangerous lord: close to rising, weighted by strength. The crown soothes it, sparingly: a gift at
            // most every few years, a privilege more rarely; or, if it withholds its dues and the crown is far stronger,
            // takes its lands.
            Lord? worst = null;
            double worstScore = 0, danger = r.RevoltLoyalty + r.AiSootheMargin;
            foreach (int id in lords)
            {
                var l = State.Realm.Lords[id];
                if (l.Loyalty >= danger) continue;
                double score = (danger - l.Loyalty) * Math.Sqrt(LordStrength(id) + 1);
                if (score > worstScore) { worstScore = score; worst = l; }
            }
            if (worst != null)
            {
                double gift = Math.Max(5, worst.LastIncome * 6);
                if (HasCause(worst) && CrownStrengthToday(c) > 4 * LordStrength(worst.Id) && Rng.Chance(0.05) && !AtWarAny(c))
                    Execute(new ConfiscateCmd(c, worst.Id));
                else if (country.Treasury > gift * 3 && !RecentMemory(worst, GiftReason, r.AiGiftYears) && Rng.Chance(0.2))
                    Execute(new GiftGoldCmd(c, worst.Id, Math.Round(gift)));
                else if (!RecentMemory(worst, PrivilegeReason, r.AiPrivilegeYears) && Rng.Chance(0.05))
                {
                    string? best = null;
                    double bestV = double.MaxValue;
                    foreach (var pr in Data.Privileges.All)
                    {
                        if (worst.Privileges.Contains(pr.Id)) continue;
                        // Cheapest to the crown: privileges that cost no dues first.
                        double cost = (1 - pr.OwedFactor) * 20 - pr.Compliance * 20 + 1 / Math.Max(0.1, pr.Loyalty);
                        if (cost < bestV) { bestV = cost; best = pr.Id; }
                    }
                    if (best != null) Execute(new GrantPrivilegeCmd(c, worst.Id, best));
                }
            }
        }

        // Grant domain land: a distant province the crown can barely hold (rarely), or, when the domain has grown well
        // beyond the realm's custom (escheats, returned grants), whatever it holds least firmly. To a neighbouring
        // loyal lord of modest lands, or to a new house.
        if (ProvincesOf(c).Count >= r.MinProvincesForLords)
        {
            double keep = AiDomainKeep(c);
            bool tooMuch = Rng.Chance(r.AiRegrantChance) && DomainShare(c) > CustomDomain(c) * keep;
            if (tooMuch || Rng.Chance(r.AiGrantChance)) AiGrantOne(c, tooMuch ? 1.0 : r.AiGrantGrip, newHouse: tooMuch);
        }

        // A royal castle where most domain people are far from any crown seat.
        if ((State.Day / 30 + c) % 12 == 0 && country.Treasury > 0)
            ConsiderRoyalCastle(c);
    }

    /// <summary>The domain's customary share of the people: what it held at the start (or the type's share).</summary>
    public double CustomDomain(int c)
    {
        double v = RealmOf(c).CustomDomain;
        return v > 0 ? v : RealmType(c).DomainShare;
    }

    /// <summary>How far beyond the realm's custom an AI crown lets its domain grow: its ruler's appetite.</summary>
    double AiDomainKeep(int c)
    {
        var r = RR;
        var ruler = Ch(State.Countries[c].Ruler);
        // The ruler's character moves the custom only as far as his person weighs (Institutions.cs).
        double pi = Personalness(c, PersonalFunction.Revenue);
        if (ruler != null && (ruler.Has("grasping") || ruler.Has("ambitious"))) return r.AiDomainKeep + pi * (r.AiDomainKeepGrasping - r.AiDomainKeep);
        if (ruler != null && (ruler.Has("openhanded") || ruler.Has("trusting"))) return r.AiDomainKeep + pi * (r.AiDomainKeepGenerous - r.AiDomainKeep);
        return r.AiDomainKeep;
    }

    /// <summary>
    /// Lands that have fallen to the crown (an escheat, a forfeiture, a grant returned and not renewed). Crowns lived
    /// by patronage: an AI crown keeps them only while its domain is within its custom (the realm type's share,
    /// times its ruler's appetite) and otherwise grants them out again, to a loyal neighbouring lord or to a new
    /// house. A crown that keeps fallen lands while its domain is already above the realm's custom pays for it in
    /// loyalty: every lord remembers (<c>kept_lands_memory</c>).
    /// </summary>
    void Patronage(int c, List<int> lands, string from, bool price = true)
    {
        if (c < 0 || !State.Countries[c].Alive) return;
        lands = lands.Where(p => State.Provinces[p].Owner == c && State.Provinces[p].Holder < 0 && State.Provinces[p].Controller == c).ToList();
        if (lands.Count == 0) return;
        var cr = RealmOf(c);
        double custom = CustomDomain(c);
        double share = DomainShare(c);
        if (!IsPlayer(c) && ProvincesOf(c).Count >= RR.MinProvincesForLords && share > custom * AiDomainKeep(c))
        {
            if (RegrantLands(c, lands)) { cr.Regranted++; return; }
        }
        // The player's crown is asked, as the realm's business (BusinessRealm.cs): grant them out, or keep them.
        if (UsesBusiness(c, FallenLandsKind.Key) && RaiseBusiness(FallenLandsKind.Key, Actor.LordsOf(c), c, lands.ToArray(), strs: new[] { from, price ? "price" : "" }) != null)
            return;
        KeepFallenLands(c, from, price);
    }

    /// <summary>The crown keeps fallen lands: counted, and remembered by every lord when the domain is already beyond custom.</summary>
    void KeepFallenLands(int c, string from, bool price)
    {
        var cr = RealmOf(c);
        double custom = CustomDomain(c);
        double share = DomainShare(c);
        cr.Kept++;
        if (price && share > custom)
        {
            foreach (int id in LordsOf(c)) Remember(State.Realm.Lords[id], $"The crown kept the lands of {from}", RR.KeptLandsMemory);
            if (IsPlayer(c))
                Post(MessageKind.Info, $"The lands of {from} fall to the crown. The lords expected them granted out again: your domain is already beyond custom " +
                                       $"({Breakdown.Num(share * 100, 0)}% of the people against {Breakdown.Num(custom * 100, 0)}%).", c);
        }
    }

    /// <summary>Grants fallen lands out: each to a loyal neighbouring lord of modest lands, or in blocks to new houses.</summary>
    bool RegrantLands(int c, List<int> lands)
    {
        double perLord = RealmType(c).ProvincesPerLord;
        bool any = false;
        foreach (int p in lands)
        {
            var ps = State.Provinces[p];
            if (ps.Holder >= 0 || CannotGrant(c, p, -1) != null) continue;
            int to = -1;
            double bestL = RR.LoyalLoyalty;
            foreach (int n in Map.Provinces[p].Neighbors)
            {
                var h = HolderOf(n);
                if (h == null || h.Realm != c || !h.Alive || h.Loyalty < bestL || HoldingsOf(h.Id).Count >= perLord * 1.5) continue;
                bestL = h.Loyalty;
                to = h.Id;
            }
            if (to >= 0) { any |= Execute(new GrantProvinceCmd(c, p, to)).Ok; continue; }
            if (!Execute(new GrantProvinceCmd(c, p, -1)).Ok) continue;
            any = true;
            // The new house takes the fallen lands next to it, up to a lordship of the realm's usual size.
            int lord = ps.Holder;
            var block = new List<int> { p };
            for (int i = 0; i < block.Count && block.Count < Math.Round(perLord); i++)
                foreach (int n in Map.Provinces[block[i]].Neighbors)
                {
                    if (block.Count >= Math.Round(perLord)) break;
                    if (!lands.Contains(n) || State.Provinces[n].Holder >= 0 || block.Contains(n)) continue;
                    if (Execute(new GrantProvinceCmd(c, n, lord, Quiet: true)).Ok) block.Add(n);
                }
        }
        return any;
    }

    void AiGrantOne(int c, double maxGrip, bool newHouse)
    {
        var country = State.Countries[c];
        int bestP = -1;
        double bestG = maxGrip;
        foreach (int p in ProvincesOf(c))
        {
            var ps = State.Provinces[p];
            if (ps.Holder >= 0 || ps.Controller != c || p == country.Capital || ps.Buildings.Contains(RR.RoyalCastle)) continue;
            double g = Grip(p);
            if (g < bestG || (g == bestG && bestP >= 0 && p < bestP)) { bestG = g; bestP = p; }
        }
        if (bestP < 0) return;
        double perLord = RealmType(c).ProvincesPerLord;
        var block = new List<int> { bestP };
        int to = -1;
        double bestL = 0;
        foreach (int n in Map.Provinces[bestP].Neighbors)
        {
            var h = HolderOf(n);
            if (h == null || h.Realm != c || !h.Alive || h.Loyalty <= bestL || HoldingsOf(h.Id).Count >= perLord * 1.5) continue;
            bestL = h.Loyalty;
            to = h.Id;
        }
        if (to >= 0) { Execute(new GrantProvinceCmd(c, bestP, to)); return; }
        if (!newHouse) return;
        // A new house gets a lordship of the realm's usual size: the province and domain land next to it.
        for (int i = 0; i < block.Count && block.Count < Math.Round(perLord); i++)
            foreach (int n in Map.Provinces[block[i]].Neighbors)
            {
                var ns = State.Provinces[n];
                if (block.Count >= Math.Round(perLord)) break;
                if (ns.Owner != c || ns.Holder >= 0 || ns.Controller != c || n == country.Capital || block.Contains(n) || ns.Buildings.Contains(RR.RoyalCastle)) continue;
                block.Add(n);
            }
        if (!Execute(new GrantProvinceCmd(c, bestP, -1)).Ok) return;
        int lord = State.Provinces[bestP].Holder;
        for (int i = 1; i < block.Count; i++) Execute(new GrantProvinceCmd(c, block[i], lord, Quiet: true));
    }

    void ConsiderRoyalCastle(int c)
    {
        var country = State.Countries[c];
        if (!Data.Buildings.TryGet(RR.RoyalCastle, out var castle)) return;
        if (country.Treasury < BuildCost(c, castle) * 2 || AtWarAny(c)) return;
        int bestP = -1;
        double bestGain = country.LastIncome * 0.02 * 12;
        foreach (int p in ProvincesOf(c))
        {
            if (CannotBuild(c, p, castle) != null) continue;
            // Gain: crown revenue added in this province and its neighbours by moving the seat here.
            double gain = 0;
            void Add(int q)
            {
                var qs = State.Provinces[q];
                if (qs.Holder >= 0 || qs.Owner != c) return;
                double days = Math.Min(qs.GripDays, q == p ? 0 : NeighborDaysBetween(p, q));
                double now = GripFromDays(qs.GripDays), then = GripFromDays(days);
                if (then > now) gain += (then - now) * ProvinceOutput(q) * (D.RentShare + D.TaxShare) * 12;
            }
            Add(p);
            foreach (int n in Map.Provinces[p].Neighbors) Add(n);
            if (gain > bestGain) { bestGain = gain; bestP = p; }
        }
        if (bestP >= 0) Execute(new BuildCmd(c, bestP, castle.Id));
    }

    double NeighborDaysBetween(int a, int b)
    {
        var pd = Map.Provinces[a];
        for (int k = 0; k < pd.Neighbors.Length; k++)
            if (pd.Neighbors[k] == b) return pd.NeighborDays[k] * RR.GripSpeedFactor;
        return double.PositiveInfinity;
    }
}
