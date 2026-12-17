using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>The crown's orders to its lords' contingents (armies by source, docs/design/armies.md).</summary>
public abstract record ArmiesCommand(int Country) : Command(Country);
/// <summary>Gives a lord's contingent an objective (Kind None clears it), with an incentive the crown offers.</summary>
public sealed record SetObjectiveCmd(int Country, int ArmyId, ObjectiveKind Kind, int Province, Incentive Incentive = Incentive.None) : ArmiesCommand(Country);
/// <summary>Keep a contingent for pay when its term ends (or no longer).</summary>
public sealed record RetainContingentCmd(int Country, int ArmyId, bool Retain = true) : ArmiesCommand(Country);
/// <summary>Whether the crown offers wages to the lords it summons (the next summons; contingents now out keep their terms).</summary>
public sealed record SetMusterPayCmd(int Country, bool Pay) : ArmiesCommand(Country);
/// <summary>Summons the lords again to a war (a second summons: lords who have served their term this year like it less).</summary>
public sealed record SummonLordsCmd(int Country, int WarId) : ArmiesCommand(Country);
/// <summary>Offers a lord who refused (or sent few) wages to come: it reconsiders with the crown's pay.</summary>
public sealed record OfferLordPayCmd(int Country, int Lord, int WarId) : ArmiesCommand(Country);
/// <summary>Answers a question the armies system put to the player (accept or refuse).</summary>
public sealed record AnswerMusterCmd(int Country, int Request, bool Accept) : ArmiesCommand(Country);
/// <summary>Sets the men the crown keeps in its household (0 dismisses it): it is re-formed at the capital if it has none.</summary>
public sealed record KeepHouseholdCmd(int Country, int Men) : ArmiesCommand(Country);

/// <summary>How a lord sees a war: the context its backing is scored in (a war that exists, or one being proposed).</summary>
public sealed class WarView
{
    public int Realm, War = -1;
    public int[] Enemies = Array.Empty<int>();
    public bool Defending, Justified, Paid;
    public WarAimKind Aim;
    public int[] AimProvinces = Array.Empty<int>();
    public double Ours, Theirs;
}

/// <summary>One lord's answer to a summons, previewed or made: its backing with the reasons, and the men it sends.</summary>
public sealed class LordAnswer
{
    public int Lord;
    public double Backing, Owed, Turnout, Men;
    public bool Threatened, Scutage, Refuses, SeatLost, Serving;
    public int Days;
    public Breakdown? Why;
}

/// <summary>
/// Armies by source (docs/design/armies.md): every army records who raised it. The crown arrays men on its own domain
/// and keeps a household; lords decide whether to back a war and how many men to send, serve their term and go home
/// unless paid; companies fight for pay. This file: sources and pay, lords' backing, summons, contingents and their
/// objectives, the start forces and the hooks other systems call. Companies.cs: the free companies.
/// </summary>
public sealed partial class Simulation
{
    ArmyRules AMR => Data.Armies;
    MusterState Mu => State.Musters ??= new();
    /// <summary>Armies by source on (armies_enabled): off, the crown's regiments only, and saves exactly as before.</summary>
    public bool ArmiesOn => D.ArmiesEnabled;

    /// <summary>Bumped when a contingent, company or request changes (the front end rebuilds its panels).</summary>
    public int MusterVersion { get; private set; }

    // ------------------------------------------------------------------ sources and pay

    public static bool IsCrownSource(ArmySource s) => s is ArmySource.Crown or ArmySource.Household;
    /// <summary>The crown commands this army directly (its arrayed men and household).</summary>
    public bool IsCrownArmy(Army a) => IsCrownSource(a.Source);
    public bool IsContingent(Army a) => a.Source == ArmySource.Lord;
    /// <summary>The men an army is kept at and refilled to (Military.cs): a household its establishment, what its pay was
    /// set for; other armies their regiments' full strength.</summary>
    public double FullStrength(Army a) => a.Establishment > 0 ? a.Establishment : a.Regiments * D.RegimentSize;
    /// <summary>A hired company (finance's rule for unpaid men: companies plunder even their employer's land).</summary>
    public bool IsCompanyArmy(Army a) => a.Source == ArmySource.Company;

    /// <summary>Gold a month per 1,000 men of a source's usual composition (common/armies compositions).</summary>
    public double SourceRate(string composition)
    {
        int i = Array.IndexOf(Compositions.All, composition);
        return i >= 0 && i < AMR.CompositionPay.Length ? AMR.CompositionPay[i] : D.RegimentUpkeep * 1000.0 / Math.Max(1, D.RegimentSize);
    }

    /// <summary>Pay rate of a lord's contingent: its retinue and its levy at their wages.</summary>
    double ContingentRate(double retinue, double levy) =>
        retinue + levy <= 0 ? SourceRate(Compositions.Levy)
            : (retinue * SourceRate(Compositions.Retinue) + levy * SourceRate(Compositions.Levy)) / (retinue + levy);

    /// <summary>
    /// Gold a month the owner pays this army: crown troops always; a lord's contingent only while the crown pays its
    /// wages; a company while hired (its price). Unpaid contingents cost the crown nothing (the lord bears its service).
    /// </summary>
    public double ArmyPay(Army a, Breakdown? b = null)
    {
        double rate = a.PayRate > 0 ? a.PayRate : SourceRate(Compositions.Arrayed);
        switch (a.Source)
        {
            case ArmySource.Lord:
                var k = ContingentOf(a);
                if (k == null || !k.Paid || k.Stance == ContingentStance.GoingHome)
                {
                    b?.Note($"{a.Name}: unpaid customary service");
                    return 0;
                }
                break;
            case ArmySource.Company:
                var co = CompanyOf(a);
                if (co == null) return 0;
                rate = co.Price * 1000 / Math.Max(1, a.Men);
                break;
        }
        double v = a.Men * rate / 1000;
        b?.Add($"{a.Name}: {a.Men:N0} men × {Breakdown.Num(rate, 1)} per 1,000", v);
        return v;
    }

    string SourceText(Army a) => a.Source switch
    {
        ArmySource.Household => "the crown's household",
        ArmySource.Lord => LordById(a.SourceId) is { } l ? $"the contingent of {LordName(l)}" : "a lord's contingent",
        ArmySource.Company => CompanyById(a.SourceId) is { } c ? $"{c.Name}, a hired company" : "a hired company",
        ArmySource.Town => "a town's militia",
        _ => "men arrayed on the crown's domain",
    };

    /// <summary>A short description of who raised an army, who pays it and who commands it (the army panel).</summary>
    public string ArmySourceLine(Army a) => a.Source switch
    {
        ArmySource.Household => "The crown's household: paid men-at-arms and archers, kept in peace and war.",
        ArmySource.Lord => ContingentOf(a) is { } k ? ContingentLine(k) : "A lord's contingent.",
        ArmySource.Company => CompanyOf(a) is { } co ? CompanyLine(co) : "A hired company.",
        ArmySource.Town => "A town's militia.",
        _ => "Men arrayed on the crown's domain and paid by the crown while they serve.",
    };

    string ContingentLine(Contingent k)
    {
        var l = State.Realm.Lords[k.Lord];
        string term = k.Rising ? "bound to the rising's cause" :
            k.Stance == ContingentStance.GoingHome ? "marching home" :
            k.ServiceEnds == int.MaxValue ? "serving" :
            $"{Math.Max(0, k.ServiceEnds - State.Day)} days of {(k.Paid ? "paid" : "unpaid")} service left";
        return $"The men of {LordName(l)}: {term}.";
    }

    /// <summary>Why the crown cannot give this army direct orders (a lord's contingent), or null.</summary>
    public string? ArmyOrderRefused(Army a, string what = "move")
    {
        if (a.Source != ArmySource.Lord) return null;
        var l = LordById(a.SourceId);
        string who = l != null ? LordName(l) : "its lord";
        return $"The {a.Name} answer to {who}, not to the crown: they will not {what} at our word. " +
               "Give them an objective (with pay, land or plunder if they need persuading), or let them go home.";
    }

    /// <summary>Why two armies cannot merge (different sources never do; the crown's arrayed men and household may), or null.</summary>
    public string? CannotMergeSources(Army a, Army b)
    {
        // Arrayed men and the household are both the crown's but are paid and counted apart: they too only stand together.
        if (IsCrownArmy(a) && a.Source == b.Source) return null;
        return $"Armies of different sources stand and fight together but do not merge: the {a.Name} are {SourceText(a)}, the {b.Name} {SourceText(b)}.";
    }

    // ------------------------------------------------------------------ lookups

    static readonly LordService NoService = new();
    static readonly CountryMuster NoMuster = new();

    /// <summary>A lord's service record, created when written to.</summary>
    LordService LS(int lordId)
    {
        while (Mu.Lords.Count <= lordId) Mu.Lords.Add(new LordService());
        return Mu.Lords[lordId];
    }

    /// <summary>A lord's service record for reading (never changes the state).</summary>
    public LordService LordServiceOf(int lordId) => lordId >= 0 && lordId < Mu.Lords.Count ? Mu.Lords[lordId] : NoService;

    /// <summary>A realm's muster terms, created when written to.</summary>
    CountryMuster CM(int c)
    {
        while (Mu.Countries.Count <= c) Mu.Countries.Add(new CountryMuster());
        return Mu.Countries[c];
    }

    /// <summary>A realm's muster terms for reading (never changes the state).</summary>
    public CountryMuster MusterOf(int c) => c >= 0 && c < Mu.Countries.Count ? Mu.Countries[c] : NoMuster;

    public Contingent? ContingentById(int id)
    {
        foreach (var k in Mu.Contingents) if (k.Id == id) return k;
        return null;
    }

    public Contingent? ContingentOf(Army a)
    {
        if (a.Source != ArmySource.Lord) return null;
        foreach (var k in Mu.Contingents) if (k.ArmyId == a.Id) return k;
        return null;
    }

    /// <summary>The lord's contingent now mustering or out (one at a time), or null.</summary>
    public Contingent? ContingentOfLord(int lordId)
    {
        foreach (var k in Mu.Contingents) if (k.Lord == lordId) return k;
        return null;
    }

    public IEnumerable<Contingent> ContingentsOf(int c) => Mu.Contingents.Where(k => k.Realm == c);

    Army? ArmyById(int id) => id < 0 ? null : FindArmySorted(id);

    // ------------------------------------------------------------------ what a lord owes

    /// <summary>The lord's levy it can still raise: its levy less men out and men lost (refilling over the recovery time).</summary>
    public double LevyAvailable(Lord l)
    {
        var s = LordServiceOf(l.Id);
        return Math.Max(0, l.Levy - s.LevyOut - s.LevyLost);
    }

    /// <summary>Men a lord owes when summoned: part of its retinue and a small share of its levy.</summary>
    public double ServiceOwed(Lord l, Breakdown? b = null)
    {
        double ret = l.Retinue * AMR.ServiceRetinueShare, levy = LevyAvailable(l) * AMR.ServiceLevyShare;
        b?.Add($"Retinue: {AMR.ServiceRetinueShare:P0} of {l.Retinue:N0}", ret);
        b?.Add($"Levy: {AMR.ServiceLevyShare:P0} of {LevyAvailable(l):N0} men of its lands", levy);
        return ret + levy;
    }

    /// <summary>The crown's manpower pool: crown_array_share of its domain's levy (as of the realm's last recompute).</summary>
    public double CrownArrayPool(int c) => RealmOf(c).Levy;

    /// <summary>
    /// Wages the crown has promised and not yet paid: lords summoned with pay whose men are still mustering (their pay
    /// starts when they take the field). The AI counts them before it arrays men or hires companies.
    /// </summary>
    public double CommittedWages(int c)
    {
        double w = 0, rate = SourceRate(Compositions.Retinue);
        foreach (var k in Mu.Contingents)
            if (k.Realm == c && k.Paid && k.ArmyId < 0 && k.Stance != ContingentStance.GoingHome) w += k.Raised * rate / 1000;
        return w;
    }

    /// <summary>Men the crown can count on from its lords (what they owe, at a usual turnout), for its strength.</summary>
    /// <summary>
    /// The men a realm can put in the field and keep there, by source: its armies now (household, arrayed men, lords'
    /// contingents, hired companies), by morale; the men its war budget would array and pay beyond what it pays now,
    /// at recruits' morale (<see cref="ArrayableMen"/>); and the service its lords not yet in the field would send at
    /// the usual turnout (<see cref="LordsPotential"/>). Not the reserve: men no budget can pay to raise do not fight.
    /// The AI's war ratio reads it (<c>Strength</c>, Relations.cs); the prospect forecast's forces should read the same.
    /// </summary>
    public double FieldStrength(int c)
    {
        double s = 0, men = 0;
        foreach (var a in ArmiesOwnedBy(c)) // State.Armies by owner, in its order
        {
            if (a.Owner != c || a.Removed) continue;
            s += a.Men * (0.5 + 0.5 * Math.Min(1, a.Morale / Math.Max(0.1, MaxMorale(a))));
            men += a.Men;
        }
        if (c < 0 || c >= State.Countries.Count || !State.Countries[c].Alive) return s;
        return s + ArrayableMen(c, men) * (0.5 + 0.5 * Math.Min(1, D.RecruitMorale)) + LordsPotential(c);
    }

    /// <summary>
    /// The men the crown's war budget would array beyond the armies it pays now: what the budget at war leaves after
    /// the army's pay and the wages promised to lords, at arrayed men's pay; capped by its levy pool (manpower) and by
    /// the food the realm can spare for more men than it has under arms.
    /// </summary>
    public double ArrayableMen(int c, double underArms)
    {
        var country = State.Countries[c];
        double room = AiMilitaryBudget(country, atWar: true) - ArmyUpkeep(c) - CommittedWages(c);
        double men = Math.Max(0, room) / Math.Max(1e-9, SourceRate(Compositions.Arrayed)) * 1000;
        men = Math.Min(men, Math.Max(0, country.Manpower));
        return Math.Min(men, Math.Max(0, RealmSupply(c) - underArms));
    }

    /// <summary>
    /// Whether drafts reach a crown army standing on land its side does not hold: yes when it has stopped (a siege, a
    /// camp) next to land its crown holds, so men and supplies come up the line. The Calais army grew from about 10,000
    /// at the landing in 1346 to about 32,000 in 1347 while it besieged the town (Ormrod 1990; Sumption;
    /// <c>economy_lords_military.md</c>); Rouen 1418–19 and Meaux 1421–22 were held through winter with resupply
    /// (<c>campaigning.md</c>). An army marching deep in enemy land gets none.
    /// </summary>
    public bool DraftsReach(Army a)
    {
        if (a.Path.Count > 0) return false;
        foreach (int nb in Map.Provinces[a.Location].Neighbors)
            if (State.Provinces[nb].Controller == a.Owner) return true;
        return false;
    }

    public double LordsPotential(int c)
    {
        double v = 0;
        foreach (int id in LordsOf(c))
        {
            var l = State.Realm.Lords[id];
            if (ContingentOfLord(id) != null) continue; // already counted among the armies
            v += ServiceOwed(l);
        }
        return v * AMR.PotentialTurnout;
    }

    /// <summary>Share of what it owes a lord sends at this backing: none at backing_refuse, all at backing_full.</summary>
    /// <summary>
    /// Share of a lord's port's ships the crown can arrest: in a war the lord was summoned to, his turnout at the
    /// backing he gave it (a lord who refused the war keeps his ships); else, and in the domain, all.
    /// </summary>
    public double LordPortCompliance(int c, int p)
    {
        var l = HolderOf(p);
        if (l == null || l.Realm != c || LordServiceOf(l.Id) is not { BackedWar: >= 0 } ls) return 1.0;
        return FindWar(ls.BackedWar) is { } w && SideOf(w, c) != 0 ? Turnout(ls.Backing) : 1.0;
    }

    public double Turnout(double backing) => Math.Clamp((backing - AMR.BackingRefuse) / (AMR.BackingFull - AMR.BackingRefuse), 0, 1);

    // ------------------------------------------------------------------ backing

    /// <summary>How a realm sees an existing war it fights in.</summary>
    public WarView ViewOf(War w, int realm)
    {
        int side = SideOf(w, realm);
        var enemies = side == 1 ? w.Defenders : w.Attackers;
        var friends = side == 1 ? w.Attackers : w.Defenders;
        var v = new WarView
        {
            Realm = realm, War = w.Id, Enemies = enemies.ToArray(), Defending = side == -1, Justified = w.Justified, Aim = w.Aim,
            AimProvinces = w.AimProvinces.ToArray(), Paid = MusterOf(realm).PayContingents,
        };
        foreach (int f in friends) v.Ours += Strength(f);
        foreach (int e in enemies) v.Theirs += Strength(e);
        return v;
    }

    /// <summary>How a realm would see a war it is thinking of declaring (the declare-war dialog, the AI).</summary>
    public WarView ProposedView(int attacker, int target, WarAimKind aim, IReadOnlyList<int> provinces, bool? paid = null)
    {
        bool just = IsJustified(attacker, target, aim, provinces);
        var v = new WarView
        {
            Realm = attacker, Enemies = new[] { target }, Defending = false, Justified = just, Aim = aim,
            AimProvinces = provinces.ToArray(), Paid = paid ?? MusterOf(attacker).PayContingents,
            Ours = Strength(attacker), Theirs = Strength(target),
        };
        var (atts, defs) = ExpectedAllies(attacker, target, just);
        foreach (var x in atts) v.Ours += x.Chance * Strength(x.Country);
        foreach (var x in defs) v.Theirs += x.Chance * Strength(x.Country);
        return v;
    }

    /// <summary>
    /// How far a lord backs a war (-100..100), the sum of named reasons (PLAN.md §5.1): its loyalty at half weight,
    /// the realm's defence, a just cause, the crown's pay, land to gain and plunder within reach, the march, the risk,
    /// the enemy on its lands, religion and culture, a border, service already done this year, and its head's temper.
    /// The ruler's person enters only through loyalty (great man audit). The lords of a realm decide by this; so do
    /// rising lords' allies and (later) the estates and parties.
    /// </summary>
    public double WarBacking(Lord l, WarView w, Breakdown? b = null)
    {
        var r = AMR;
        double v = 0;
        void Add(string label, double x) { if (x == 0) return; v += x; b?.Add(label, x); }
        Add($"Loyalty {Breakdown.Num(l.Loyalty, 0)} (at half weight)", l.Loyalty * r.BackingLoyalty);
        if (w.Defending) Add("The realm is attacked: its defence", r.BackingDefence);
        else Add(w.Justified ? "A just cause" : "No just cause", w.Justified ? r.BackingJust : r.BackingUnjust);
        var hood = Neighbourhood(l.Seat);
        bool enemyOnLands = false, border = false;
        foreach (int p in HoldingsOf(l.Id))
        {
            int ctl = State.Provinces[p].Controller;
            if (Array.IndexOf(w.Enemies, ctl) >= 0) enemyOnLands = true;
            if (!border)
                foreach (int n in Map.Provinces[p].Neighbors)
                    if (Array.IndexOf(w.Enemies, State.Provinces[n].Owner) >= 0) { border = true; break; }
        }
        double nearest = double.PositiveInfinity, wealth = 0;
        int gain = 0;
        bool aimNear = false;
        for (int i = 0; i < hood.Provinces.Length; i++)
        {
            int p = hood.Provinces[i];
            double d = hood.Days[i];
            if (w.AimProvinces.Length > 0 && d <= r.GainDays && Array.IndexOf(w.AimProvinces, p) >= 0) aimNear = true;
            if (Array.IndexOf(w.Enemies, State.Provinces[p].Owner) < 0) continue;
            nearest = Math.Min(nearest, d);
            if (d <= r.GainDays)
            {
                gain++;
                wealth += TotalPop(p) * (1 - State.Provinces[p].Devastation);
            }
        }
        if (w.Paid) Add("The crown pays wages", r.BackingPaid);
        else if (!w.Defending && !border) Add("Unpaid service abroad", r.BackingUnpaidAbroad);
        if (!w.Defending && gain > 0) Add($"{gain} of the enemy's provinces lie within {r.GainDays:F0} days of our seat", Math.Min(r.BackingGainCap, gain * r.BackingGainPerProvince));
        if (aimNear) Add("The war is fought for land near our own", r.BackingAimNear);
        if (wealth > 0)
        {
            // Plunder within reach against a month of the lord's income (thousands of people ≈ a month's plunder).
            double ratio = wealth * D.PlunderPerPop * 0.1 / Math.Max(1, l.LastIncome);
            Add("Plunder within reach", Math.Min(r.BackingPlunderCap, r.BackingPlunderWeight * Math.Log2(1 + ratio)));
        }
        double far = double.IsFinite(nearest) ? nearest : hood.MaxDays;
        if (far > r.BackingDistanceFreeDays)
            Add(double.IsFinite(nearest) ? $"The enemy is {far:F0} days' march from our seat" : $"The enemy is more than {hood.MaxDays:F0} days' march away",
                Math.Max(r.BackingDistanceCap, (far - r.BackingDistanceFreeDays) * r.BackingDistancePerDay));
        if (w.Ours > 0 && w.Theirs > 0)
        {
            double risk = Math.Clamp(Math.Log2(w.Theirs / w.Ours) * r.BackingRiskPerDoubling, -r.BackingRiskCap, r.BackingRiskCap);
            if (Math.Abs(risk) >= 0.5)
                Add(risk < 0 ? $"The enemy is {w.Theirs / w.Ours:F1} times our strength" : $"The enemy has {w.Ours / w.Theirs:F1} times less strength than our side", risk);
        }
        if (enemyOnLands) Add("The enemy holds our lands", r.BackingOnOurLands);
        else if (border) Add("Our lands border the enemy", r.BackingBorder);
        var house = HouseById(l.House);
        if (house != null && w.Enemies.Length > 0)
        {
            var e = State.Countries[w.Enemies[0]];
            if (e.Religion != house.Religion) Add($"{e.Name} is of another faith", r.BackingOtherReligion);
            if (e.PrimaryCulture == house.Culture && State.Countries[l.Realm].PrimaryCulture != house.Culture)
                Add($"{e.Name} is of our own people", r.BackingEnemyOurCulture);
        }
        var s = LordServiceOf(l.Id);
        if (!w.Paid && s.ServedYear == State.Day / 365 && s.ServedDays >= RealmType(l.Realm).LevyServiceDays)
            Add("We have done our service this year", r.BackingAlreadyServed);
        if (LordHead(l) is { } head)
            foreach (var t in head.Traits)
                if (r.BackingTraits.TryGetValue(t, out var tv) && Data.Traits.TryGet(t, out var td))
                    Add($"{NameOf(head)} is {td.Name.ToLowerInvariant()}", tv);
        v += StructuresWarTerms(l, b); // the lord's own needs: a squeezed income, younger sons without land (Interests.cs)
        return Math.Clamp(v, -100, 100);
    }

    /// <summary>Another enemy of the realm (not in this war) or a rising borders the lord's lands: it keeps men at home.</summary>
    bool ThreatenedAtHome(Lord l, WarView w)
    {
        foreach (int p in HoldingsOf(l.Id))
            foreach (int n in Map.Provinces[p].Neighbors)
            {
                int o = State.Provinces[n].Owner;
                if (o < 0 || o == l.Realm || Array.IndexOf(w.Enemies, o) >= 0) continue;
                if (AtWar(o, l.Realm)) return true;
            }
        return false;
    }

    /// <summary>A lord's answer to a summons for this war: backing, men owed and sent, and why (for a preview or the muster).</summary>
    public LordAnswer Answer(Lord l, WarView w, bool explain)
    {
        var why = explain ? new Breakdown() : null;
        var ans = new LordAnswer { Lord = l.Id, Why = why };
        if (ContingentOfLord(l.Id) != null)
        {
            ans.Serving = true;
            why?.Note("Its men are already in the field");
            return ans;
        }
        if (State.Provinces[l.Seat].Controller != l.Realm)
        {
            ans.SeatLost = true;
            ans.Refuses = true;
            why?.Note($"The enemy holds its seat, {ProvinceName(l.Seat)}");
            return ans;
        }
        ans.Backing = WarBacking(l, w, why);
        ans.Owed = ServiceOwed(l);
        ans.Turnout = Turnout(ans.Backing);
        ans.Threatened = ThreatenedAtHome(l, w);
        double share = ans.Turnout * (ans.Threatened ? 1 - AMR.ThreatenedKeepHome : 1);
        ans.Men = ans.Owed * share;
        if (ans.Threatened) why?.Note($"Another enemy borders its lands: it keeps {AMR.ThreatenedKeepHome:P0} of its men at home");
        ans.Refuses = ans.Backing <= AMR.BackingRefuse || ans.Men < 1;
        ans.Scutage = !ans.Refuses && ans.Men < AMR.ContingentMinMen;
        ans.Days = (int)Math.Round(AMR.MusterBaseDays + l.CapitalDays * AMR.MusterDaysPerDay + AMR.MusterReluctanceDays * (1 - ans.Turnout));
        why?.Note(ans.Refuses ? "It refuses the summons"
            : ans.Scutage ? $"It owes too few men to raise ({ans.Men:N0}): it pays scutage instead"
            : $"It sends {ans.Men:N0} of the {ans.Owed:N0} men it owes ({ans.Turnout:P0}), mustered in {ans.Days} days");
        return ans;
    }

    /// <summary>Every lord's answer to a summons, in lord id order (the declare-war preview, the AI, the muster).</summary>
    public List<LordAnswer> Answers(WarView w, bool explain)
    {
        var list = new List<LordAnswer>();
        foreach (int id in LordsOf(w.Realm).OrderBy(x => x)) list.Add(Answer(State.Realm.Lords[id], w, explain));
        return list;
    }

    /// <summary>Mean backing of a realm's lords for a war, weighted by the men they owe (consent, the AI). NaN without lords.</summary>
    public double MeanBacking(List<LordAnswer> answers)
    {
        double s = 0, wsum = 0;
        foreach (var a in answers)
        {
            if (a.Serving || a.SeatLost) continue;
            double wt = Math.Max(1, a.Owed);
            s += a.Backing * wt;
            wsum += wt;
        }
        return wsum > 0 ? s / wsum : double.NaN;
    }

    /// <summary>Whether a realm of this type needs its lords' consent to summon them, and the mean backing needed.</summary>
    public double ConsentNeeded(int c) => AMR.ConsentRealmTypes.TryGetValue(RealmOf(c).Type, out var v) ? v : double.NaN;

    // ------------------------------------------------------------------ neighbourhoods (map distances from a seat; a cache)

    readonly record struct Hood(int[] Provinces, double[] Days, double MaxDays);
    readonly Dictionary<int, Hood> hoods = new();

    /// <summary>Land provinces within reach of a seat, by march days ignoring borders (depends on the map only).</summary>
    Hood Neighbourhood(int seat)
    {
        if (hoods.TryGetValue(seat, out var h)) return h;
        double max = Math.Max(AMR.GainDays, AMR.BackingDistanceFreeDays - AMR.BackingDistanceCap / Math.Max(1e-9, -AMR.BackingDistancePerDay));
        max = Math.Min(max, 60);
        var reached = Search(-1, seat, max, ignoreAccess: true);
        var days = new double[reached.Count];
        for (int i = 0; i < reached.Count; i++) days[i] = Distance(reached[i]);
        h = new Hood(reached.ToArray(), days, max);
        hoods[seat] = h;
        return h;
    }

    // ------------------------------------------------------------------ the summons

    /// <summary>Daily: wars the realms have not yet mustered for, contingents' fates and decisions.</summary>
    void ArmiesDaily()
    {
        // Every day, and from saved state only. This scan used to run only when the diplomatic version had changed
        // since it last looked, and that memory was a field of the simulation that no save carried: a realm at war
        // that gained its first lords after the war began was passed over by the game that ran on until the next
        // treaty, and summoned at once by the same game loaded (code review wave 3, finding 1).
        if (State.Wars.Count > 0)
            foreach (var w in State.Wars.ToArray())
                foreach (int c in w.Attackers.Concat(w.Defenders).ToArray())
                {
                    if (!State.Countries[c].Alive || LordsOf(c).Count == 0) continue;
                    var cm = CM(c);
                    if (cm.Mustered.Contains(w.Id)) continue;
                    if (!IsPlayer(c)) AiChooseMusterPay(c, w);
                    Summon(c, w, first: true);
                }
        for (int i = Mu.Contingents.Count - 1; i >= 0; i--)
        {
            if (i >= Mu.Contingents.Count) continue;
            var k = Mu.Contingents[i];
            if (k.ArmyId < 0) continue;
            var a = ArmyById(k.ArmyId);
            if (a == null) { ContingentDestroyed(k); continue; }
            if (a.Fleet > 0) continue; // aboard the crown's ships (Sea.cs): the lord decides again ashore
            if (k.Stance == ContingentStance.GoingHome)
            {
                if (a.Path.Count == 0) ContingentHomeStep(k, a);
                continue;
            }
            if ((State.Day + k.Id) % AMR.DecideDays == 0) DecideContingent(k, a);
        }
    }

    /// <summary>The crown summons its lords to a war: each answers by its backing; contingents muster at their seats.</summary>
    void Summon(int c, War w, bool first)
    {
        var cm = CM(c);
        if (!cm.Mustered.Contains(w.Id)) cm.Mustered.Add(w.Id);
        cm.LastSummons = State.Day;
        var view = ViewOf(w, c);
        bool player = IsPlayer(c);
        var answers = Answers(view, player);
        double need = ConsentNeeded(c);
        double mean = MeanBacking(answers);
        cm.Consented = double.IsNaN(need) || double.IsNaN(mean) || mean >= need;
        int come = 0, refuse = 0, scutage = 0;
        double men = 0, gold = 0;
        var refusers = new List<string>();
        foreach (var ans in answers)
        {
            if (ans.Serving) continue;
            var l = State.Realm.Lords[ans.Lord];
            var ls = LS(l.Id);
            if (ans.SeatLost) continue;
            ls.Summoned++;
            ls.BackedWar = w.Id;
            ls.Backing = ans.Backing;
            Mu.Stats.Summons++;
            Mu.Stats.MenOwed += ans.Owed;
            if (view.Paid) { Mu.Stats.PaidSummons++; }
            bool volunteer = cm.Consented || ans.Backing >= AMR.VolunteerBacking;
            if (ans.Refuses || !volunteer)
            {
                ls.Refused++;
                Mu.Stats.Refusals++;
                refuse++;
                refusers.Add(LordName(l));
                if (AsksMuster(c, MusterRequestKind.Refusal)) RaiseRequest(MusterRequestKind.Refusal, c, l.Id, OfferCost(l, ans.Owed), w.Id);
                continue;
            }
            ls.Answered++;
            Mu.Stats.Answers++;
            if (view.Paid) Mu.Stats.PaidAnswers++;
            Mu.Stats.MenSent += ans.Men;
            if (ans.Scutage)
            {
                // Too few men to raise: the lord pays their wages for the term instead.
                double fee = ans.Men * SourceRate(Compositions.Levy) / 1000 * RealmType(c).LevyServiceDays / 30.0;
                fee = Math.Min(fee, Math.Max(0, l.Treasury));
                PayScutage(l, c, fee);
                gold += fee;
                scutage++;
                continue;
            }
            Raise(l, c, w.Id, ans, view.Paid);
            come++;
            men += ans.Men;
        }
        MusterVersion++;
        if (player)
        {
            string text = $"The lords answer the summons to the {w.Name}: {come} send {men:N0} men" +
                          (scutage > 0 ? $", {scutage} pay {gold:N0} gold in scutage" : "") +
                          (refuse > 0 ? $"; {refuse} refuse ({string.Join(", ", refusers.Take(4))}{(refusers.Count > 4 ? "..." : "")})" : "") +
                          (!cm.Consented ? $". Without the lords' consent (mean backing {mean:F0}, needed {need:F0}) only volunteers come" : "") + ".";
            Post(refuse > come ? MessageKind.Bad : MessageKind.Info, text, c);
            ChronicleTag("muster", refuse > come ? Importance.Notable : Importance.Minor);
        }
        Ledger.Track("men_summoned", men, c);
    }

    double OfferCost(Lord l, double owed) => owed * ContingentRate(l.Retinue * AMR.ServiceRetinueShare, LevyAvailable(l) * AMR.ServiceLevyShare) / 1000;

    /// <summary>A contingent promised: its men gather at the lord's seat and take the field when the muster is done.</summary>
    Contingent Raise(Lord l, int realm, int war, LordAnswer ans, bool paid, bool rising = false)
    {
        double ret = Math.Min(l.Retinue * AMR.ServiceRetinueShare, ans.Men);
        // A rising lord's retinue left with it (the realm has emptied it): what is not its levy is its retinue.
        if (rising) ret = Math.Max(0, ans.Men - LevyAvailable(l) * AMR.ServiceLevyShare);
        double levy = Math.Max(0, ans.Men - ret);
        var k = new Contingent
        {
            Id = Mu.NextContingentId++, Lord = l.Id, Realm = realm, War = war, Summoned = State.Day,
            Arrives = State.Day + Math.Max(rising ? 0 : 1, ans.Days), FromRetinue = ret, FromLevy = levy, Paid = paid, Rising = rising,
            Why = rising ? "Rising with its lord" : $"Backing {ans.Backing:F0}",
        };
        var ls = LS(l.Id);
        ls.LevyOut += levy;
        Mu.Contingents.Add(k);
        if (rising) ContingentArrives(k.Id);
        else Schedule(k.Arrives, EventKind.ContingentArrives, k.Id);
        return k;
    }

    /// <summary>The men have gathered at the seat: the contingent takes the field.</summary>
    void ContingentArrives(int id)
    {
        var k = ContingentById(id);
        if (k == null || k.ArmyId >= 0) return;
        var l = LordById(k.Lord);
        var w = FindWar(k.War);
        string? cancel = l == null || !l.Alive ? "its lord is gone"
            : l.Realm != k.Realm ? "its lord has changed sides"
            : w == null || SideOf(w, k.Realm) == 0 ? "the war is over"
            : State.Provinces[l.Seat].Controller != k.Realm ? $"the enemy holds {ProvinceName(l.Seat)}"
            : null;
        if (cancel != null)
        {
            ReturnMen(k, k.Raised, 0);
            Mu.Contingents.Remove(k);
            MusterVersion++;
            return;
        }
        double men = k.Raised;
        var a = CreateArmy(k.Realm, l!.Seat, Math.Max(1, (int)Math.Ceiling(men / D.RegimentSize)), 1.0);
        a.Men = men;
        a.Source = ArmySource.Lord;
        a.SourceId = l.Id;
        a.PayRate = ContingentRate(k.FromRetinue, k.FromLevy);
        a.Name = ContingentName(l);
        if (LordHead(l) is { } head && CannotCommand(head, k.Realm) == null && ArmyCommandedBy(head.Id) == null) a.Commander = head.Id;
        k.ArmyId = a.Id;
        k.Mustered = State.Day;
        if (!k.Rising)
        {
            int term = k.Paid ? AMR.PaidTermDays : RealmType(k.Realm).LevyServiceDays;
            k.ServiceEnds = State.Day + term;
            k.Token++;
            Schedule(k.ServiceEnds, EventKind.ContingentServiceEnds, k.Id, k.Token);
        }
        k.Decided = -1;
        DecideContingent(k, a);
        MusterVersion++;
        if (IsPlayer(k.Realm))
            Post(MessageKind.Info, $"{LordName(l)} has mustered {men:N0} men at {ProvinceName(l.Seat)} for the {w!.Name}" +
                                   (k.Rising ? "." : $" ({(k.Paid ? "paid" : "unpaid")} service until {new Date(k.ServiceEnds)})."), k.Realm);
    }

    string ContingentName(Lord l) => $"Men of {HouseName(l.House)}";

    /// <summary>The term is served: the crown keeps them for pay if it said so and can pay, else they go home.</summary>
    void ContingentServiceEnds(int id, int token)
    {
        var k = ContingentById(id);
        if (k == null || k.Token != token || k.Rising || k.Stance == ContingentStance.GoingHome) return;
        var a = ArmyById(k.ArmyId);
        if (a == null) return;
        if (k.Retain && !TroopsUnpaid(k.Realm) && State.Countries[k.Realm].Treasury >= ArmyPayIfPaid(a))
        {
            if (!k.Paid) RecordUnpaidService(k);
            k.Paid = true;
            k.ServiceEnds = State.Day + AMR.ExtensionDays;
            k.Token++;
            Schedule(k.ServiceEnds, EventKind.ContingentServiceEnds, k.Id, k.Token);
            MusterVersion++;
            return;
        }
        string why = k.Paid ? "the crown's pay has ended" : $"their {RealmType(k.Realm).LevyServiceDays} days of service are done";
        GoHome(k, a, why);
    }

    double ArmyPayIfPaid(Army a) => a.Men * a.PayRate / 1000;

    void RecordUnpaidService(Contingent k)
    {
        int days = State.Day - k.Mustered;
        var ls = LS(k.Lord);
        int year = State.Day / 365;
        if (ls.ServedYear != year) { ls.ServedYear = year; ls.ServedDays = 0; }
        ls.ServedDays += days;
    }

    /// <summary>The contingent leaves the crown's service and marches home.</summary>
    void GoHome(Contingent k, Army a, string why)
    {
        if (k.Stance == ContingentStance.GoingHome) return;
        int served = Math.Max(0, State.Day - k.Mustered);
        if (k.Paid) { Mu.Stats.PaidDaysSum += served; Mu.Stats.PaidContingents++; }
        else if (!k.Rising)
        {
            RecordUnpaidService(k);
            if (State.Day >= k.ServiceEnds) { Mu.Stats.UnpaidDaysSum += served; Mu.Stats.UnpaidTermsServed++; }
        }
        Mu.Stats.ServiceDaysSum += served;
        Mu.Stats.ContingentsHome++;
        k.Stance = ContingentStance.GoingHome;
        k.Why = why;
        k.Paid = false;
        a.Stance = ArmyStance.Normal;
        var l = State.Realm.Lords[k.Lord];
        if (IsPlayer(k.Realm))
            Post(MessageKind.Info, $"{LordName(l)}'s {a.Men:N0} men leave the host and march home: {why}.", k.Realm);
        RequestsAbout(k.Id, MusterRequestKind.TermEnding).ForEach(r => CloseRequest(r, why: $"They march home: {why}"));
        ContingentHomeStep(k, a);
        MusterVersion++;
    }

    void ContingentHomeStep(Contingent k, Army a)
    {
        var l = LordById(k.Lord);
        if (l == null || !l.Alive || l.Realm != k.Realm) { Disband(k, a); return; }
        if (a.Fleet > 0) return; // aboard: home from where they land
        if (a.Location == l.Seat || InBattle(a)) { if (!InBattle(a)) Disband(k, a); return; }
        var path = FindPath(a.Owner, a.Location, l.Seat);
        // Cut off from home: they slip back by other roads.
        if (path == null || path.Count == 0) { Disband(k, a); return; }
        a.Path = path;
        a.MoveProgress = 0;
        ArmyVersion++;
    }

    /// <summary>The contingent breaks up: its survivors return to the lord's retinue and levy, the dead are lost to it.</summary>
    void Disband(Contingent k, Army a)
    {
        ReturnMen(k, a.Men, 1);
        RemoveArmy(a);
        Mu.Contingents.Remove(k);
        MusterVersion++;
    }

    void ContingentDestroyed(Contingent k)
    {
        if (k.Stance != ContingentStance.GoingHome)
        {
            int served = Math.Max(0, State.Day - k.Mustered);
            Mu.Stats.ServiceDaysSum += served;
            Mu.Stats.ContingentsHome++;
        }
        if (IsPlayer(k.Realm) && LordById(k.Lord) is { } l)
            Post(MessageKind.Bad, $"The contingent of {LordName(l)} is no more.", k.Realm);
        ReturnMen(k, 0, 1);
        Mu.Contingents.Remove(k);
        MusterVersion++;
    }

    /// <summary>Survivors and deserters go back to the lord's pools; the rest are lost (its levy refills over the recovery time).</summary>
    void ReturnMen(Contingent k, double survivors, double lossFactor)
    {
        var l = LordById(k.Lord);
        var ls = LS(k.Lord);
        ls.LevyOut = Math.Max(0, ls.LevyOut - k.FromLevy);
        double raised = Math.Max(1e-9, k.Raised);
        double back = Math.Min(raised, survivors + k.Deserted);
        double lost = Math.Max(0, raised - back) * lossFactor;
        ls.LevyLost += lost * k.FromLevy / raised;
        if (l == null) return;
        // A rising's retinue left its seat with it (the realm emptied it): survivors come back to it.
        if (k.Rising) l.Retinue += back * k.FromRetinue / raised;
        else l.Retinue = Math.Max(0, l.Retinue - lost * k.FromRetinue / raised);
    }

    /// <summary>Hook for attrition (Campaign.cs): men deserting a lord's contingent go home to its lord; others straggle.</summary>
    void AddDeserters(Army a, double men)
    {
        if (a.Source == ArmySource.Lord && ContingentOf(a) is { } k) { k.Deserted += men; return; }
        if (a.Source == ArmySource.Company) return; // they leave the company and its trade
        State.Countries[a.Owner].Stragglers += men;
    }

    /// <summary>
    /// Hook for raids (Campaign.cs), a seam for the ledger: who keeps the plunder (the crown its third of lords' winnings; a
    /// company its own). The gold is made by Campaign.cs from devastation times people, not taken from a stock: no payer yet.
    /// </summary>
    void TakePlunder(Army a, double gold)
    {
        if (gold <= 0) return;
        if (a.Source == ArmySource.Lord && ContingentOf(a) is { } k && LordById(k.Lord) is { } l)
        {
            double crown = k.Incentive == Incentive.Plunder ? 0 : gold * AMR.CrownPlunderShare;
            Pay(MarketAt(a.Location), Holder.Crown(a.Owner), MoneyCause.Plunder, crown); // the ledger (MoneyLedger*.cs): off, as before
            Pay(MarketAt(a.Location), Holder.Lord(l.Id), MoneyCause.Plunder, gold - crown); // the ledger (MoneyLedger*.cs): off, as before
            k.Plunder += gold - crown;
            return;
        }
        if (a.Source == ArmySource.Company && CompanyOf(a) is { } co)
        {
            Pay(MarketAt(a.Location), Holder.Company(co.Id), MoneyCause.Plunder, gold); // the ledger (MoneyLedger*.cs): off, as before
            Mu.Stats.CompanyPlunder += gold;
            return;
        }
        Pay(MarketAt(a.Location), Holder.Crown(a.Owner), MoneyCause.Plunder, gold); // the ledger (MoneyLedger*.cs): off, as before
    }

    /// <summary>Disbanding by source: a lord's contingent is let go home, a company released; null for the crown's own men.</summary>
    CommandResult? DisbandBySource(Army a)
    {
        if (a.Source == ArmySource.Lord && ContingentOf(a) is { } k)
        {
            if (k.Stance == ContingentStance.GoingHome) return CommandResult.Fail($"The {a.Name} are already marching home");
            GoHome(k, a, "the crown has let them go");
            return CommandResult.Done($"The {a.Name} go home.");
        }
        if (a.Source == ArmySource.Company && CompanyOf(a) is { } co) return DoReleaseCompany(new ReleaseCompanyCmd(a.Owner, co.Id));
        return null;
    }

    // ------------------------------------------------------------------ objectives and the lord's own goals

    /// <summary>
    /// How a lord weighs the crown's objective: its backing, the incentive, the march from where its men stand and the
    /// danger there. At or above objective_follow it follows; below objective_go_home it goes home.
    /// </summary>
    public double ObjectiveScore(Contingent k, Army a, ObjectiveKind kind, int p, Incentive inc, Breakdown? b = null)
    {
        var l = State.Realm.Lords[k.Lord];
        var w = FindWar(k.War);
        double v = 0;
        void Add(string label, double x) { if (x == 0) return; v += x; b?.Add(label, x); }
        double backing = w != null ? WarBacking(l, ViewOf(w, k.Realm), null) : 0;
        Add($"Backing for the war {backing:F0}", backing);
        if (k.Paid && TroopsUnpaid(k.Realm)) Add("The crown owes their wages", -AMR.IncentivePay);
        switch (inc)
        {
            case Incentive.Pay when !k.Paid: Add("The crown offers wages", AMR.IncentivePay); break;
            case Incentive.Land when p >= 0:
                bool near = Neighbourhood(l.Seat) is var h && Array.IndexOf(h.Provinces, p) is int i && i >= 0 && h.Days[i] <= AMR.GainDays;
                Add(near ? $"The crown promises {ProvinceName(p)}, near our lands" : $"The crown promises {ProvinceName(p)}", near ? AMR.IncentiveLand : AMR.IncentiveLandFar);
                break;
            case Incentive.Plunder: Add("The plunder is all ours", AMR.IncentivePlunder); break;
        }
        if (kind != ObjectiveKind.None && p >= 0)
        {
            double days = Map.CenterDistance(a.Location, p) / D.MovePixelsPerDay * Map.MinMovementCost;
            if (days > AMR.ObjectiveDistanceFreeDays)
                Add($"{ProvinceName(p)} is about {days:F0} days' march", (days - AMR.ObjectiveDistanceFreeDays) * AMR.ObjectiveDistancePerDay);
            double enemy = EnemyMenAt(k.Realm, p);
            double ours = a.Men + FriendlyMenAt(k.Realm, p, a);
            if (enemy > ours) Add($"{enemy:N0} enemy men stand there against {ours:N0} of ours", AMR.ObjectiveDanger * Math.Min(2, enemy / Math.Max(1, ours) - 1));
            if (kind == ObjectiveKind.Defend && HoldingsOf(l.Id).Contains(p)) Add("It is our own land", AMR.BackingOnOurLands * 0.5);
        }
        return v;
    }

    double FriendlyMenAt(int c, int p, Army? except)
    {
        double m = 0;
        foreach (var o in ArmiesAt(p)) if (o != except && SameSide(o.Owner, c) && !o.Retreating) m += o.Men;
        return m;
    }

    /// <summary>
    /// Every few days for each contingent in the field: whether its war goes on, whether the lord follows the crown's
    /// objective or its own goal (its lands threatened, the host, plunder nearby) or goes home, and where its men march.
    /// </summary>
    void DecideContingent(Contingent k, Army a)
    {
        var l = LordById(k.Lord);
        if (l == null || !l.Alive) { Disband(k, a); return; }
        if (l.Realm != k.Realm)
        {
            if (IsPlayer(k.Realm)) Post(MessageKind.Bad, $"The {a.Name} leave the host: {LordName(l)} has gone over to {CountryName(l.Realm)}.", k.Realm);
            Disband(k, a);
            return;
        }
        var w = FindWar(k.War);
        if (w == null || SideOf(w, k.Realm) == 0 || !w.Attackers.Concat(w.Defenders).Any(e => AtWar(e, k.Realm)))
        {
            // Bound to another war the realm fights? Rising contingents stay with their cause while it fights.
            var other = WarsOf(k.Realm).FirstOrDefault();
            if (other != null && k.Rising) k.War = other.Id;
            else { GoHome(k, a, "the war is over"); return; }
            w = other;
        }
        if (InBattle(a) || a.Retreating) return;
        k.Decided = State.Day;
        // A term ending soon: the player is asked; the AI keeps them for pay when a siege is well along.
        if (!k.Rising && k.ServiceEnds != int.MaxValue && k.ServiceEnds - State.Day <= AMR.TermWarningDays && !k.Retain)
        {
            if (AsksMuster(k.Realm, MusterRequestKind.TermEnding)) { if (RequestsAbout(k.Id, MusterRequestKind.TermEnding).Count == 0) RaiseRequest(MusterRequestKind.TermEnding, k.Realm, k.Id, ArmyPayIfPaid(a), k.War); }
            else k.Retain = AiWouldRetain(k, a);
        }
        int target = -1;
        bool raid = false;
        string why;
        if (k.Objective != ObjectiveKind.None && k.ObjectiveProvince >= 0)
        {
            double score = ObjectiveScore(k, a, k.Objective, k.ObjectiveProvince, k.Incentive);
            if (score < AMR.ObjectiveGoHome && !k.Rising && !LandsThreatened(l, out _))
            {
                GoHome(k, a, $"{LordName(l)} will not {ObjectiveVerb(k.Objective)} {ProvinceName(k.ObjectiveProvince)} (its reasons weigh {score:F0})");
                return;
            }
            if (score >= AMR.ObjectiveFollow)
            {
                k.Stance = ContingentStance.Following;
                target = k.ObjectiveProvince;
                raid = k.Objective == ObjectiveKind.Raid;
                if (raid && State.Provinces[target].Devastation >= 0.5) target = NextRaidTarget(k, a, target);
                why = $"Following the crown's objective: {ObjectiveVerb(k.Objective)} {ProvinceName(k.ObjectiveProvince)}";
            }
            else (target, raid, why) = OwnGoal(k, a, l);
        }
        else (target, raid, why) = OwnGoal(k, a, l);
        k.Why = why;
        if (target < 0) target = a.Location;
        // Not into a slaughter: stay out of reach of a much stronger enemy.
        double enemy = EnemyMenAt(k.Realm, target);
        if (target != a.Location && enemy > 1.5 * (a.Men + FriendlyMenAt(k.Realm, target, a)))
        {
            k.Why = $"Holding back: {enemy:N0} enemy men at {ProvinceName(target)}";
            target = a.Location;
        }
        var stance = raid && IsHostileTo(k.Realm, target) ? ArmyStance.Raid : ArmyStance.Normal;
        if (a.Stance != stance) { a.Stance = stance; ArmyVersion++; }
        if (target == a.Location) { if (a.Path.Count > 0) { a.Path.Clear(); a.MoveProgress = 0; ArmyVersion++; } return; }
        if (a.Path.Count > 0 && a.Path[^1] == target) return;
        var path = FindPath(a.Owner, a.Location, target);
        if (path == null) { k.Why = $"No road to {ProvinceName(target)}"; return; }
        bool sameStep = a.Path.Count > 0 && path.Count > 0 && a.Path[0] == path[0];
        a.Path = path;
        if (!sameStep) a.MoveProgress = 0;
        ArmyVersion++;
    }

    static string ObjectiveVerb(ObjectiveKind k) => k switch
    {
        ObjectiveKind.Besiege => "besiege",
        ObjectiveKind.Defend => "defend",
        ObjectiveKind.Raid => "raid",
        _ => "go to",
    };

    bool LandsThreatened(Lord l, out int where)
    {
        where = -1;
        foreach (int p in HoldingsOf(l.Id))
        {
            var ps = State.Provinces[p];
            if (ps.Controller != l.Realm && ps.Controller >= 0 && AtWar(ps.Controller, l.Realm)) { where = p; return true; }
            if (HasEnemyArmy(l.Realm, p)) { where = p; return true; }
        }
        return false;
    }

    /// <summary>What a lord does without (or against) the crown's objective: defend its lands, join the host, or raid nearby.</summary>
    (int Target, bool Raid, string Why) OwnGoal(Contingent k, Army a, Lord l)
    {
        k.Stance = ContingentStance.OwnGoal;
        if (LandsThreatened(l, out int home)) return (home, false, $"Defending its own lands at {ProvinceName(home)}");
        // The host: the realm's largest crown army in the field.
        Army? host = null;
        foreach (var o in ArmiesOf(k.Realm))
            if (IsCrownArmy(o) && !o.Retreating && (host == null || o.Men > host.Men || (o.Men == host.Men && o.Id < host.Id))) host = o;
        if (host != null && host.Men >= a.Men * 0.5)
        {
            int at = host.Path.Count > 0 ? host.Path[^1] : host.Location;
            return (at, false, $"Following the host ({host.Name})");
        }
        // No host worth the name: plunder the nearest enemy land.
        int best = NextRaidTarget(k, a, -1);
        if (best >= 0) return (best, true, $"Raiding {ProvinceName(best)} for plunder");
        return (l.Seat, false, "Waiting at its seat");
    }

    int NextRaidTarget(Contingent k, Army a, int except)
    {
        var reached = Search(a.Owner, a.Location, 15);
        int best = -1;
        double bestV = 0;
        foreach (int p in reached)
        {
            if (p == except) continue;
            var ps = State.Provinces[p];
            if (ps.Owner < 0 || !AtWar(k.Realm, ps.Owner) || ps.Controller == k.Realm) continue;
            if (EnemyMenAt(k.Realm, p) > a.Men) continue;
            double left = 1 - ps.Devastation;
            double v = (TotalPop(p) + 1) * left * left / (1 + Distance(p) / 5);
            if (v > bestV) { bestV = v; best = p; }
        }
        return best;
    }

    // ------------------------------------------------------------------ commands

    CommandResult DoArmies(ArmiesCommand cmd) => !ArmiesOn ? CommandResult.Fail("Armies by source are off (armies_enabled)") : cmd switch
    {
        SetObjectiveCmd o => DoSetObjective(o),
        RetainContingentCmd r => DoRetain(r),
        SetMusterPayCmd p => DoSetMusterPay(p),
        SummonLordsCmd s => DoSummonLords(s),
        OfferLordPayCmd o => DoOfferLordPay(o),
        AnswerMusterCmd a => DoAnswerMuster(a),
        KeepHouseholdCmd k => DoKeepHousehold(k),
        HireCompanyCmd h => DoHireCompany(h),
        ReleaseCompanyCmd r => DoReleaseCompany(r),
        PayArrearsCmd p => DoPayCompanyArrears(p),
        BuyOffCompanyCmd b => DoBuyOff(b),
        _ => CommandResult.Fail("Unknown command"),
    };

    /// <summary>The crown's household army (the largest, if it keeps more than one), or null.</summary>
    public Army? HouseholdOf(int c)
    {
        Army? best = null;
        foreach (var a in State.Armies)
            if (a.Owner == c && !a.Removed && a.Source == ArmySource.Household && (best == null || a.Men > best.Men)) best = a;
        return best;
    }

    /// <summary>What taking <paramref name="men"/> more into the household costs at once: recruits' bounty, as for arrayed men.</summary>
    public double HouseholdRecruitCost(int c, double men) => Math.Max(0, men) / D.RegimentSize * D.RegimentCost;

    public string? CannotKeepHousehold(int c, int men)
    {
        if (c < 0 || c >= State.Countries.Count || !State.Countries[c].Alive) return "No such realm";
        if (men < 0) return "A household cannot be fewer than no men";
        var h = HouseholdOf(c);
        double now = h?.Establishment > 0 ? h.Establishment : h?.Men ?? 0;
        if (men == (int)now) return "The household is already kept at that";
        if (men > 0 && men < D.MinArmyMen) return $"A household of fewer than {D.MinArmyMen:N0} men is no household";
        if (h == null && men > 0)
        {
            var country = State.Countries[c];
            if (country.Capital < 0 || State.Provinces[country.Capital].Controller != c) return "The household gathers at the capital, which we do not hold";
        }
        if (h != null && (InBattle(h) || h.Fleet > 0)) return "The household is in battle or aboard a fleet";
        double cost = HouseholdRecruitCost(c, men - now);
        if (cost > State.Countries[c].Treasury) return $"Taking the men on costs {cost:F1} gold, more than the treasury holds";
        return null;
    }

    /// <summary>
    /// The household is kept at an establishment the crown sets and pays (Prestwich, <i>Armies and Warfare</i>: the
    /// household's knights and archers were the permanent core of the king's army). A crown that has lost it re-forms it
    /// at its capital with the men its manpower gives now; the rest come with the monthly drafts (Military.cs).
    /// </summary>
    CommandResult DoKeepHousehold(KeepHouseholdCmd k)
    {
        if (CannotKeepHousehold(k.Country, k.Men) is { } why) return CommandResult.Fail(why);
        var country = State.Countries[k.Country];
        var h = HouseholdOf(k.Country);
        double now = h?.Establishment > 0 ? h.Establishment : h?.Men ?? 0;
        PayHouseholdBounty(k.Country, country.Capital, HouseholdRecruitCost(k.Country, k.Men - now));
        if (k.Men == 0)
        {
            CM(k.Country).KeepsHousehold = false;
            country.Manpower += h!.Men;
            RemoveArmy(h);
            return CommandResult.Done("The household is dismissed.");
        }
        if (h == null)
        {
            double men = Math.Min(k.Men, Math.Max(D.MinArmyMen, country.Manpower));
            h = CreateArmy(k.Country, country.Capital, Math.Max(1, (int)Math.Ceiling(k.Men / (double)D.RegimentSize)), D.RecruitMorale);
            h.Men = men;
            country.Manpower = Math.Max(0, country.Manpower - men);
            h.Source = ArmySource.Household;
            h.PayRate = SourceRate(Compositions.Household);
            h.Name = "Royal Household";
        }
        else if (k.Men < h.Men)
        {
            country.Manpower += h.Men - k.Men;
            h.Men = k.Men;
        }
        h.Establishment = k.Men;
        h.Regiments = Math.Max(1, (int)Math.Ceiling(k.Men / (double)D.RegimentSize));
        CM(k.Country).KeepsHousehold = true;
        ArmiesChanged();
        MusterVersion++;
        return CommandResult.Done($"The household is kept at {k.Men:N0} men.");
    }

    public string? CannotSetObjective(int c, Army? a, ObjectiveKind kind, int p)
    {
        if (a == null || a.Owner != c) return "Not your army";
        if (a.Source != ArmySource.Lord || ContingentOf(a) is not { } k) return "Only lords' contingents take objectives; the crown orders its own men and its companies directly";
        if (k.Stance == ContingentStance.GoingHome) return $"The {a.Name} are marching home";
        if (kind == ObjectiveKind.None) return null;
        if (p < 0 || p >= Map.Count || Map.Provinces[p].Sea) return "No such province";
        if (KnownRefusalAt(c, p, KnownPurpose.March, KnownNearOurArmies) is { } unknown) return unknown; // known world (KW1): the way there
        var ps = State.Provinces[p];
        return kind switch
        {
            ObjectiveKind.Besiege when ps.Controller == c || ps.Controller < 0 || !AtWar(c, ps.Controller) => $"{ProvinceName(p)} is not held by an enemy",
            ObjectiveKind.Raid when ps.Owner < 0 || !AtWar(c, ps.Owner) => $"{ProvinceName(p)} is not enemy land",
            ObjectiveKind.Defend when ps.Owner != c && !SameSide(ps.Owner, c) => $"{ProvinceName(p)} is not ours to defend",
            _ => null,
        };
    }

    CommandResult DoSetObjective(SetObjectiveCmd o)
    {
        var a = FindArmy(o.ArmyId);
        var why = CannotSetObjective(o.Country, a, o.Kind, o.Province);
        if (why != null) return CommandResult.Fail(why);
        var k = ContingentOf(a!)!;
        k.Objective = o.Kind;
        k.ObjectiveProvince = o.Kind == ObjectiveKind.None ? -1 : o.Province;
        k.Incentive = o.Incentive;
        if (o.Incentive == Incentive.Pay && !k.Paid)
        {
            // Pay offered as an incentive: the contingent goes on the crown's wages for a paid term from today.
            k.Paid = true;
            RecordUnpaidService(k);
            k.ServiceEnds = Math.Max(k.ServiceEnds, State.Day + AMR.PaidTermDays);
            k.Token++;
            Schedule(k.ServiceEnds, EventKind.ContingentServiceEnds, k.Id, k.Token);
        }
        var b = new Breakdown();
        double score = o.Kind == ObjectiveKind.None ? 0 : ObjectiveScore(k, a!, o.Kind, o.Province, o.Incentive, b);
        DecideContingent(k, a!);
        MusterVersion++;
        var l = State.Realm.Lords[k.Lord];
        if (o.Kind == ObjectiveKind.None) return CommandResult.Done($"{LordName(l)} is free to choose its own goal.");
        return score >= AMR.ObjectiveFollow
            ? CommandResult.Done($"{LordName(l)} will {ObjectiveVerb(o.Kind)} {ProvinceName(o.Province)} (its reasons weigh {score:F0}).")
            : CommandResult.Done($"{LordName(l)} declines to {ObjectiveVerb(o.Kind)} {ProvinceName(o.Province)} (its reasons weigh {score:F0}, it follows from {AMR.ObjectiveFollow:F0}); {k.Why}.");
    }

    CommandResult DoRetain(RetainContingentCmd r)
    {
        var a = FindArmy(r.ArmyId);
        if (a == null || a.Owner != r.Country || ContingentOf(a) is not { } k) return CommandResult.Fail("Not one of our lords' contingents");
        if (k.Stance == ContingentStance.GoingHome) return CommandResult.Fail($"The {a.Name} are already marching home");
        if (k.Rising) return CommandResult.Fail("They fight for their own cause, not for pay");
        k.Retain = r.Retain;
        RequestsAbout(k.Id, MusterRequestKind.TermEnding).ForEach(x => CloseRequest(x, r.Retain));
        MusterVersion++;
        return CommandResult.Done(r.Retain
            ? $"The crown will pay the {a.Name} to stay when their term ends ({ArmyPayIfPaid(a):F1} gold a month)."
            : $"The {a.Name} will go home when their term ends.");
    }

    CommandResult DoSetMusterPay(SetMusterPayCmd p)
    {
        CM(p.Country).PayContingents = p.Pay;
        MusterVersion++;
        return CommandResult.Done(p.Pay ? "The lords will be offered wages when summoned." : "The lords will be summoned to their unpaid customary service.");
    }

    CommandResult DoSummonLords(SummonLordsCmd s)
    {
        var w = FindWar(s.WarId);
        if (w == null || SideOf(w, s.Country) == 0) return CommandResult.Fail("We are not at war in that war");
        if (LordsOf(s.Country).Count == 0) return CommandResult.Fail("The realm has no lords to summon");
        if (MusterOf(s.Country).LastSummons >= 0 && State.Day - MusterOf(s.Country).LastSummons < 30)
            return CommandResult.Fail("The lords were summoned less than a month ago");
        Summon(s.Country, w, first: false);
        return CommandResult.Done();
    }

    CommandResult DoOfferLordPay(OfferLordPayCmd o)
    {
        var l = LordById(o.Lord);
        var w = FindWar(o.WarId);
        if (l == null || !l.Alive || l.Realm != o.Country) return CommandResult.Fail("Not a lord of ours");
        if (w == null || SideOf(w, o.Country) == 0) return CommandResult.Fail("That war is over");
        if (ContingentOfLord(l.Id) != null) return CommandResult.Fail($"{LordName(l)}'s men are already out");
        var view = ViewOf(w, o.Country);
        view.Paid = true;
        var ans = Answer(l, view, false);
        CloseRequestsFor(MusterRequestKind.Refusal, l.Id, answered: true);
        if (ans.Refuses || ans.Scutage)
            return CommandResult.Fail($"{LordName(l)} refuses even for wages (backing {ans.Backing:F0}; it comes from {AMR.BackingRefuse:F0})");
        Raise(l, o.Country, w.Id, ans, paid: true);
        Mu.Stats.MenSent += ans.Men;
        MusterVersion++;
        return CommandResult.Done($"{LordName(l)} accepts the crown's wages and sends {ans.Men:N0} men in {ans.Days} days.");
    }

    // ------------------------------------------------------------------ requests to the player (plain records; the realm's business will adopt them)

    /// <summary>
    /// A question for a realm that takes business (the player's; AI realms when routed): the request record, and its item
    /// in the realm's business (BusinessArmies.cs), which lapses it.
    /// </summary>
    MusterRequest RaiseRequest(MusterRequestKind kind, int c, int subject, double cost, int war = -1)
    {
        var r = new MusterRequest { Id = Mu.NextRequestId++, Kind = kind, Country = c, Subject = subject, Raised = State.Day, Lapses = int.MaxValue, Cost = cost, War = war };
        Mu.Requests.Add(r);
        MusterVersion++;
        var from = kind switch
        {
            MusterRequestKind.TermEnding => Actor.Lord(ContingentById(subject)?.Lord ?? -1),
            MusterRequestKind.Refusal => Actor.Lord(subject),
            _ => new Actor(ActorKind.Company, subject),
        };
        if (RaiseBusiness(MusterBusinessKind.KeyOf(kind), from, c, new[] { r.Id }) == null) r.Lapses = State.Day + 20;
        return r;
    }

    /// <summary>Whether a realm is asked this kind of muster question (else its AI decides directly).</summary>
    bool AsksMuster(int c, MusterRequestKind kind) => UsesBusiness(c, MusterBusinessKind.KeyOf(kind));

    List<MusterRequest> RequestsAbout(int subject, MusterRequestKind kind) => Mu.Requests.Where(r => r.Subject == subject && r.Kind == kind).ToList();

    /// <summary>Closes a request: answered (its business item closes as answered) or gone (withdrawn with the reason).</summary>
    void CloseRequest(MusterRequest r, bool? answered = null, string? why = null)
    {
        Mu.Requests.Remove(r);
        MusterVersion++;
        string key = MusterBusinessKind.KeyOf(r.Kind);
        if (answered is bool yes) BusinessAnsweredDirectly(r.Country, key, r.Id, yes);
        else BusinessRecordGone(r.Country, key, r.Id, why ?? "It no longer stands");
    }

    void CloseRequestsFor(MusterRequestKind kind, int subject, bool? answered = null, string? why = null)
    {
        foreach (var r in RequestsAbout(subject, kind)) CloseRequest(r, answered, why);
    }

    /// <summary>Open questions for a realm, oldest first.</summary>
    public IReadOnlyList<MusterRequest> MusterRequests(int c) => Mu.Requests.Where(r => r.Country == c).ToList();

    /// <summary>The question in words, and the asker's reasons (the deciding code's breakdown).</summary>
    public (string Title, string Accept, string Refuse, Breakdown Why) DescribeRequest(MusterRequest r)
    {
        var b = new Breakdown();
        switch (r.Kind)
        {
            case MusterRequestKind.TermEnding when ContingentById(r.Subject) is { } k && ArmyById(k.ArmyId) is { } a:
            {
                var l = State.Realm.Lords[k.Lord];
                b.Note($"Their term ends on {new Date(k.ServiceEnds)}; they then go home unless paid");
                ObjectiveScore(k, a, k.Objective, k.ObjectiveProvince, k.Incentive, b);
                return ($"{LordName(l)}'s {a.Men:N0} men: their term is ending", $"Keep them for pay ({ArmyPayIfPaid(a):F1} gold a month)", "Let them go home", b);
            }
            case MusterRequestKind.Refusal when LordById(r.Subject) is { } l2 && FindWar(r.War) is { } w:
            {
                var view = ViewOf(w, r.Country);
                var ans = Answer(l2, view, true);
                var paid = ViewOf(w, r.Country);
                paid.Paid = true;
                var withPay = Answer(l2, paid, false);
                return ($"{LordName(l2)} refuses the summons to the {w.Name}",
                        withPay.Refuses ? "Offer wages (it would still refuse)" : $"Offer wages: it would send {withPay.Men:N0} men",
                        "Accept the refusal", ans.Why ?? b);
            }
            case MusterRequestKind.Arrears when CompanyById(r.Subject) is { } co:
                b.Add($"Months unpaid: {co.MonthsUnpaid}", co.MonthsUnpaid);
                b.Note("Unpaid, a company plunders where it stands, then may take the enemy's pay or leave");
                return ($"{co.Name} demands {co.Arrears:F0} gold of arrears", $"Pay {co.Arrears:F0} gold", "Refuse", b);
            case MusterRequestKind.Offer when CompanyById(r.Subject) is { } co2:
                b.Add($"{co2.Men:N0} men at {ProvinceName(co2.Location)}", co2.Men);
                b.Note($"Price {CompanyPrice(co2):F1} gold a month, a contract of {AMR.ContractDays} days, the first month in advance");
                return ($"{co2.Name} offers its service", $"Hire it ({CompanyPrice(co2):F1} gold now)", "Decline", b);
            case MusterRequestKind.ContractEnding when CompanyById(r.Subject) is { } co3:
                b.Note($"The contract ends on {new Date(co3.ContractEnds)}; released, the company looks for other pay or lives off the land");
                return ($"{co3.Name}'s contract is ending", $"Renew it ({CompanyPrice(co3):F1} gold a month)", "Release the company", b);
        }
        return ("(no longer open)", "", "", b);
    }

    CommandResult DoAnswerMuster(AnswerMusterCmd cmd)
    {
        var r = Mu.Requests.FirstOrDefault(x => x.Id == cmd.Request && x.Country == cmd.Country);
        if (r == null) return CommandResult.Fail("No such question");
        CloseRequest(r, cmd.Accept);
        switch (r.Kind)
        {
            case MusterRequestKind.TermEnding:
                var k = ContingentById(r.Subject);
                if (k == null || k.ArmyId < 0) return CommandResult.Fail("The contingent is gone");
                return Execute(new RetainContingentCmd(cmd.Country, k.ArmyId, cmd.Accept));
            case MusterRequestKind.Refusal:
                return cmd.Accept ? Execute(new OfferLordPayCmd(cmd.Country, r.Subject, r.War)) : CommandResult.Done("The refusal is accepted.");
            case MusterRequestKind.Arrears:
                return cmd.Accept ? Execute(new PayArrearsCmd(cmd.Country, r.Subject)) : CommandResult.Done("The company's demand is refused.");
            case MusterRequestKind.Offer:
                return cmd.Accept ? Execute(new HireCompanyCmd(cmd.Country, r.Subject)) : CommandResult.Done("The company's offer is declined.");
            case MusterRequestKind.ContractEnding:
                var co = CompanyById(r.Subject);
                if (co == null || co.Employer != cmd.Country) return CommandResult.Fail("The company is no longer ours");
                co.Renew = cmd.Accept;
                return CommandResult.Done(cmd.Accept ? $"{co.Name}'s contract will be renewed." : $"{co.Name} will be released when its contract ends.");
        }
        return CommandResult.Fail("No such question");
    }

    /// <summary>Monthly: requests lapse; lords' lost levies refill; free companies are counted.</summary>
    void ArmiesMonthly()
    {
        for (int i = Mu.Requests.Count - 1; i >= 0; i--)
            if (Mu.Requests[i].Lapses <= State.Day) CloseRequest(Mu.Requests[i], why: "It has lapsed");
        foreach (var k in Mu.Contingents)
            if (k.Paid && k.Stance != ContingentStance.GoingHome && ArmyById(k.ArmyId) is { } a)
            {
                double pay = ArmyPay(a);
                k.PaidGold += pay;
                k.PaidDays += 30;
                Ledger.Track("contingent_pay", pay, k.Realm);
            }
        double refill = 1.0 / Math.Max(1, D.ManpowerRecoveryMonths);
        foreach (var s in Mu.Lords)
            if (s.LevyLost > 0) s.LevyLost = s.LevyLost < 1 ? 0 : s.LevyLost * (1 - refill);
        CompaniesMonthly();
    }

    // ------------------------------------------------------------------ the ledger (Chronicle.cs) and invariants

    // ------------------------------------------------------------------ flows: seams for the ledger (PLAN §5.14)
    // Every payment armies by source makes is one of these, naming who pays, who receives and why. The ledger (agent/money)
    // routes them; until then they move gold between the stocks that exist, and say where a side has none yet.

    /// <summary>A lord pays scutage instead of sending men: the lord's treasury to the crown's (coin).</summary>
    void PayScutage(Lord l, int crown, double gold)
    {
        Pay(Holder.Lord(l.Id), Holder.Crown(crown), MoneyCause.Scutage, gold); // the ledger (MoneyLedger*.cs): off, as before
        Ledger.Track("scutage", gold, crown);
    }

    /// <summary>
    /// The crown pays a company (coin): the first month of a hire, arrears, a buy-off, or the month's price that takes an
    /// unpaid enemy's company over. The crown's treasury to the company's purse.
    /// </summary>
    void PayCompany(int country, Company co, double gold, string ledgerKey)
    {
        Pay(Holder.Crown(country), Holder.Company(co.Id), MoneyCause.CompanyContract, gold); // the ledger (MoneyLedger*.cs): off, as before
        if (ledgerKey.Length > 0) Ledger.Track(ledgerKey, gold, country);
    }

    /// <summary>
    /// A company's month of pay as it arrives: the payer's side is the crown's army upkeep (Finance's expenses: ArmyUpkeep →
    /// <see cref="ArmyPay"/>), charged with the realm's other costs; the company's purse receives it here.
    /// </summary>
    void ReceiveCompanyPay(Company co, double gold)
    {
        CompanyPayArrives(co, gold); // the ledger (MoneyLedgerBooks.cs): on, the crown's month paid it; off, as before
    }

    /// <summary>
    /// The crown's bounty to men taken into its household (coin): the crown's treasury to the men of the capital's province.
    /// No stock on the receiving side yet (the people hold no coin): the gold leaves the economy until they do.
    /// </summary>
    void PayHouseholdBounty(int country, int province, double gold)
    {
        Pay(Holder.Crown(country), Holder.Pops(province), MoneyCause.HouseholdBounty, gold); // the ledger (MoneyLedger*.cs): to the men's market; off, as before
    }

    static readonly bool armiesLedgerKeys = RegisterArmiesLedger();

    static bool RegisterArmiesLedger()
    {
        LedgerInfo.Register("men_summoned", "Lords' men summoned", LedgerUnit.Men, "Armies", "Men the lords sent to the crown's summonses during the year.", true);
        LedgerInfo.Register("scutage", "Scutage", LedgerUnit.Gold, "Armies", "Gold lords paid the crown instead of serving, during the year.", true);
        LedgerInfo.Register("contingent_pay", "Contingents' wages", LedgerUnit.Gold, "Armies", "Wages the crown paid lords' contingents during the year.", true);
        LedgerInfo.Register("company_hire", "Companies hired", LedgerUnit.Gold, "Armies", "First months' pay to companies hired during the year.", true);
        LedgerInfo.Register("company_arrears_paid", "Company arrears paid", LedgerUnit.Gold, "Armies", "Arrears paid to unpaid companies during the year.", true);
        LedgerInfo.Register("company_buy_off", "Companies bought off", LedgerUnit.Gold, "Armies", "Gold paid to free companies to leave the realm alone, during the year.", true);
        LedgerInfo.Register("company_ravage", "Ravaged by companies", LedgerUnit.Number, "Armies", "Devastation free and unpaid companies added to the realm's provinces during the year.", true);
        return true;
    }

    /// <summary>Armies by source hold together: every lord's and company's army has its record and every record its army.</summary>
    void CheckArmiesInvariants(Action<string> bad)
    {
        if (!ArmiesOn) { if (State.Musters != null) bad("armies by source are off but the state has musters"); return; }
        _ = armiesLedgerKeys;
        var ids = new HashSet<int>();
        foreach (var k in Mu.Contingents)
        {
            if (!ids.Add(k.Id)) bad($"contingent {k.Id}: duplicate id");
            if (!(k.Raised >= 0) || !double.IsFinite(k.Raised)) bad($"contingent {k.Id}: raised {k.Raised}");
            if (k.ArmyId < 0) continue;
            var a = ArmyById(k.ArmyId);
            if (a == null) continue; // destroyed today: settled at the next daily pass
            if (a.Source != ArmySource.Lord || a.SourceId != k.Lord) bad($"contingent {k.Id} of lord {k.Lord}: its army {a.Id} is {a.Source} {a.SourceId}");
            if (a.Owner != k.Realm) bad($"contingent {k.Id}: army {a.Id} belongs to {a.Owner}, the contingent to {k.Realm}");
        }
        foreach (var co in Mu.Companies)
        {
            if (!(co.Men >= 0) || !double.IsFinite(co.Men)) bad($"company {co.Id} ({co.Name}): {co.Men} men");
            if (co.Employer < 0 && co.ArmyId >= 0) bad($"company {co.Id} ({co.Name}): free but with army {co.ArmyId}");
            if (co.Employer >= 0 && ArmyById(co.ArmyId) is { } a && (a.Source != ArmySource.Company || a.SourceId != co.Id || a.Owner != co.Employer))
                bad($"company {co.Id} ({co.Name}): its army {a.Id} is {a.Source} {a.SourceId} of {a.Owner}, not the employer {co.Employer}");
        }
        for (int id = 0; id < Mu.Lords.Count; id++)
            if (Mu.Lords[id] is { } ls && (!(ls.LevyOut >= -1e-6) || !(ls.LevyLost >= -1e-6))) bad($"lord {id}: levy out {ls.LevyOut}, lost {ls.LevyLost}");
        foreach (var a in State.Armies)
        {
            if (!(a.PayRate >= 0) || !double.IsFinite(a.PayRate)) bad($"army {a.Id} ({a.Name}): pay rate {a.PayRate}");
            if (!(a.Establishment >= 0) || !double.IsFinite(a.Establishment)) bad($"army {a.Id} ({a.Name}): establishment {a.Establishment}");
            if (a.Source == ArmySource.Lord && !Mu.Contingents.Any(k => k.ArmyId == a.Id)) bad($"army {a.Id} ({a.Name}): a lord's army without its contingent");
            if (a.Source == ArmySource.Company && !Mu.Companies.Any(co => co.ArmyId == a.Id && co.Employer == a.Owner)) bad($"army {a.Id} ({a.Name}): a company's army without its company");
        }
    }

    // ------------------------------------------------------------------ the start: forces by source

    /// <summary>
    /// The forces every realm starts with, by source (the one function new-game set-up and finance coordinate through):
    /// the crown's household at its capital, sized to <c>start_household_budget</c> × the crown's peacetime army
    /// budget (its share of the surplus of ordinary revenue) at household wages, and kept at that establishment; nothing arrayed (the crown arrays men when it goes to war); the lords' retinues
    /// and levies as the realm set them (they come when summoned); the world's free companies. Replaces the scenario's
    /// armies.
    /// </summary>
    internal void StartForcesBySource()
    {
        Mu.Rng = new Rng(State.Rng.NextU64() ^ 0x300A_4D1E_5000_0300UL);
        // The household is paid from ordinary revenue: what the peace budget's share of the surplus carries (not the
        // treasury's savings), reckoned before the setup's armies are dismissed (their pay is in last month's expenses).
        var budgets = State.Countries.Select(c => c.Alive ? AiPeaceBudget(c) * AMR.StartHouseholdBudget : 0).ToArray();
        foreach (var a in State.Armies.ToList()) RemoveArmy(a);
        double rate = SourceRate(Compositions.Household);
        foreach (var c in State.Countries)
        {
            if (!c.Alive || c.Capital < 0) continue;
            c.ArmyCounter = 0;
            double men = Math.Floor(budgets[c.Id] / rate * 1000);
            if (men < D.MinArmyMen) continue;
            var a = CreateArmy(c.Id, c.Capital, Math.Max(1, (int)Math.Ceiling(men / D.RegimentSize)), 1.0);
            a.Men = men;
            a.Establishment = men;
            a.Source = ArmySource.Household;
            a.PayRate = rate;
            a.Name = "Royal Household";
            CM(c.Id).KeepsHousehold = true;
        }
        SeedCompanies();
        ArmiesChanged();
        foreach (var c in State.Countries) if (c.Alive) c.Finance.PayMen = MenUnderArms(c.Id); // finance's pay book (FinanceArrears.cs)
    }

    /// <summary>Hook for risings (RealmConflict.cs): the men a rising lord brings to its own cause.</summary>
    /// <remarks>Its whole retinue (it keeps no castles for the crown) and the levy service it would owe; no source gives
    /// a rising lord more of its tenants than it could summon for the king.</remarks>
    double RisingMen(Lord l) => l.Retinue + LevyAvailable(l) * AMR.ServiceLevyShare;

    /// <summary>
    /// Hook for risings: the rebel leader's men become the new realm's household; each other rebel lord's men a
    /// contingent bound to the cause. Contingents those lords had in the crown's field go over with them.
    /// </summary>
    void RaiseRising(int country, Lord leader, List<int> rebels, List<(int Seat, double Men)> armies, int war)
    {
        for (int i = 0; i < rebels.Count; i++)
        {
            var l = State.Realm.Lords[rebels[i]];
            var (seat, men) = armies[i];
            if (ContingentOfLord(l.Id) is { } k && ArmyById(k.ArmyId) is { } out1) Disband(k, out1);
            if (men < D.MinArmyMen || State.Provinces[seat].Owner != country) continue;
            if (l.Id == leader.Id)
            {
                var a = CreateArmy(country, seat, Math.Max(1, (int)Math.Ceiling(men / D.RegimentSize)), 1.0);
                a.Men = men;
                a.Establishment = men;
                a.Source = ArmySource.Household;
                a.PayRate = SourceRate(Compositions.Household);
                a.Name = $"Host of {HouseName(l.House)}";
                CM(country).KeepsHousehold = true;
                continue;
            }
            var ans = new LordAnswer { Lord = l.Id, Men = men, Backing = 100, Turnout = 1 };
            Raise(l, country, war, ans, paid: false, rising: true);
        }
    }
}
