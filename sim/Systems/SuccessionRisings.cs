using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// What a lords' rising is for (docs/design/succession_wars.md, "Usurpation and deposition" and "Civil war"). A rising
/// has an aim that follows from its structure, stated when it starts: <b>liberties</b> (redress of the grievances in
/// the rebels' loyalty: terms that bind the crown, or crushed), <b>the crown</b> (the rebels are most of the realm's
/// strength, or a claimant stands with them: the king deposed for the claimant, or a council forced on him; the realm
/// stays whole) or <b>independence</b> (only a coherent edge of the realm that could stand alone). Before it comes to
/// battle the rebels put a demand to the crown (<see cref="Demand"/>): an AI crown weighs it (<see cref="DemandValue"/>),
/// the player answers it as the realm's business (<see cref="LordsDemandKind"/>, <c>AnswerDemandCmd</c>). Refused, the rebels rise in arms through the realm's revolt
/// (a rebel country at war with the crown: the war system needs a country for a side) and the war's end follows the aim.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Wars fought by rebels against their own crown (for independence, for redress, for the throne).</summary>
    public static bool IsRising(WarAimKind aim) => aim is WarAimKind.Independence or WarAimKind.Throne or WarAimKind.Redress;

    public static WarAimKind WarAimOf(RisingAim aim) => aim switch
    {
        RisingAim.Crown => WarAimKind.Throne,
        RisingAim.Independence => WarAimKind.Independence,
        _ => WarAimKind.Redress,
    };

    public static string AimLabel(RisingAim aim) => aim switch
    {
        RisingAim.Crown => "the crown",
        RisingAim.Independence => "independence",
        _ => "redress of grievances",
    };

    /// <summary>The war of a rising, fought or suspended by a truce (a war for the throne may be), or null.</summary>
    War? RisingWar(int faction, int crown) => WarBetween(faction, crown) ?? DisputeBetween(faction, crown);

    /// <summary>Why a foreign ruler cannot join a war for another's throne (null if it can): it could not declare war, or holds a truce.</summary>
    public string? CannotJoinThroneWar(int c, int crown) =>
        CannotDeclareWar(c, crown) ?? (TruceBetween(c, crown) != null ? $"We hold a truce with {CountryName(crown)}" : null);

    /// <summary>The ruler's name, or "the crown" if there is none.</summary>
    public string RulerName(int country) => RulerOf(country) is { } r ? NameOf(r) : "the crown";

    /// <summary>The latest rising of a rebel country, ended or not.</summary>
    public Rising? RisingRecord(int faction)
    {
        for (int i = Sx.Risings.Count - 1; i >= 0; i--) if (Sx.Risings[i].Country == faction) return Sx.Risings[i];
        return null;
    }

    /// <summary>The rising a rebel country fights (outcome 0: still fighting), or null.</summary>
    public Rising? RisingOf(int faction)
    {
        foreach (var rs in Sx.Risings) if (rs.Country == faction && rs.Outcome == 0) return rs;
        return null;
    }

    /// <summary>The aim of the war's rising in words (Diplomacy's AimText for wars of rebels).</summary>
    public string? RisingAimText(War w)
    {
        if (!IsRising(w.Aim)) return null;
        var rs = RisingOf(w.Attacker);
        string crown = CountryName(w.Defender);
        return w.Aim switch
        {
            WarAimKind.Throne when rs != null && Ch(rs.Claimant) is { } c && State.Countries[rs.Country].Ruler == c.Id
                => $"to put {NameOf(c)} on the throne of {crown}",
            WarAimKind.Throne => $"to force a council of the lords on the crown of {crown}",
            WarAimKind.Redress => $"for redress of their grievances against the crown of {crown}",
            _ => "for independence",
        };
    }

    // ------------------------------------------------------------------ planning a rising

    /// <summary>A rising as its leader plans it: who rises, with what aim, for whom, and how strong.</summary>
    public sealed class RisingPlan
    {
        public Lord Leader = null!;
        public List<int> Rebels = new();
        public RisingAim Aim;
        public Character? Claimant;
        /// <summary>Rebels' share of the realm's strength (crown and every lord who can act).</summary>
        public double Share;
        public double Rebel, Loyal;
        public int Contest = -1;
    }

    /// <summary>
    /// The aim of a rising from its structure: for the crown when the rebels are most of the realm's strength
    /// (<c>crown_aim_share</c>) or a claimant stands with them; for independence when its leader's seat is the realm's
    /// edge and the lords near it could stand alone (<see cref="EdgeCanLeave"/>); otherwise for redress. The aim is the
    /// whole test: a rising for redress or the crown never ends in a new realm, one for independence does when it wins.
    /// </summary>
    public RisingPlan PlanRising(Lord leader, List<int> rebels, Breakdown? why = null)
    {
        int crown = leader.Realm;
        var plan = new RisingPlan { Leader = leader };
        plan.Rebels.AddRange(rebels);
        double rebel = 0, all = CrownStrengthToday(crown), loyal = CrownStrengthToday(crown);
        foreach (int id in rebels) rebel += LordStrength(id);
        foreach (int id in LordsOf(crown))
        {
            var o = State.Realm.Lords[id];
            if (State.Provinces[o.Seat].Controller != crown || o.Seat == State.Countries[crown].Capital) continue;
            all += LordStrength(id);
            if (!rebels.Contains(id) && o.Loyalty >= RR.LoyalLoyalty) loyal += LordStrength(id);
        }
        plan.Rebel = rebel;
        plan.Loyal = loyal;
        plan.Share = all > 0 ? rebel / all : 0;
        plan.Claimant = RisingClaimant(crown, rebels);
        if (plan.Claimant != null)
        {
            plan.Aim = RisingAim.Crown;
            why?.Note($"{FullName(plan.Claimant)} stands with them: they rise to put him on the throne");
            return plan;
        }
        if (plan.Share >= SR.CrownAimShare)
        {
            plan.Aim = RisingAim.Crown;
            why?.Note($"They are {plan.Share:P0} of the realm's strength: they rise to control the king");
            return plan;
        }
        var edge = EdgeCoalition(leader, rebels);
        int mine = 0;
        double edgeStrength = 0;
        foreach (int id in edge) { mine += HoldingsOf(id).Count; edgeStrength += LordStrength(id); }
        int theirs = ProvincesOf(crown).Count - mine;
        var house = HouseById(leader.House);
        if (edgeStrength >= RR.RevoltPowerRatio * loyal && EdgeCanLeave(leader.CapitalDays, house?.Culture ?? -1, mine, theirs, crown, why))
        {
            plan.Aim = RisingAim.Independence;
            plan.Rebels.Clear();
            plan.Rebels.AddRange(edge);
            plan.Rebel = edgeStrength;
            plan.Share = all > 0 ? edgeStrength / all : 0;
            why?.Note("The realm's edge could stand alone: they rise for independence");
            return plan;
        }
        plan.Aim = RisingAim.Liberties;
        why?.Note("They are the lesser part of the realm and at its heart: they rise for redress of their grievances");
        return plan;
    }

    /// <summary>
    /// Whether an edge of the realm could leave it rather than bind its king: its leader's seat far from the crown by
    /// messenger (<c>edge_days</c>; half as far where its people are not the crown's: Portugal 1640, the Netherlands
    /// 1568-81, Catalonia 1640), and its lands the lesser part of the realm (<c>edge_max_share</c>): lords who beat their
    /// king at the heart of the realm do not found a kingdom there (1215, 1258, 1388 ended in charters and councils).
    /// </summary>
    public bool EdgeCanLeave(double days, int culture, int mine, int theirs, int crown, Breakdown? b = null)
    {
        double share = mine + theirs > 0 ? (double)mine / (mine + theirs) : 1;
        bool foreign = crown >= 0 && crown < State.Countries.Count && culture >= 0 && culture != State.Countries[crown].PrimaryCulture;
        double need = foreign ? SR.EdgeDays / 2 : SR.EdgeDays;
        b?.Add($"Its seat is {days:F0} days from the crown's nearest seat (it needs {need:F0}{(foreign ? ": its people are not the crown's" : "")})", days - need);
        b?.Add($"It holds {share:P0} of the realm's land (it must hold less than {SR.EdgeMaxShare:P0})", SR.EdgeMaxShare - share);
        return days >= need && share < SR.EdgeMaxShare;
    }

    /// <summary>The leader and the rebels whose seats lie within <c>edge_join_days</c> of its seat (an edge rises together).</summary>
    List<int> EdgeCoalition(Lord leader, List<int> rebels)
    {
        var result = new List<int> { leader.Id };
        ClearTargets();
        int marks = 0;
        foreach (int id in rebels) if (id != leader.Id) marks += MarkTarget(State.Realm.Lords[id].Seat);
        if (marks == 0) return result;
        GripSearch(new[] { leader.Seat }, SR.EdgeJoinDays, null, marks);
        foreach (int id in rebels)
            if (id != leader.Id && GripDistance(State.Realm.Lords[id].Seat) <= SR.EdgeJoinDays) result.Add(id);
        return result;
    }

    /// <summary>
    /// A claimant who would stand with the rebels: one of the realm's candidates (not the ruler, nor his child, nor one
    /// who rules elsewhere) with at least <c>rising_claimant_claim</c>, adult, and either a rebel lord himself, the holder
    /// of a pressed claim, or ambitious; the rebels' favourite by their leaning.
    /// </summary>
    Character? RisingClaimant(int crown, List<int> rebels)
    {
        var ruler = RulerOf(crown);
        if (ruler == null) return null;
        var line = LineFrom(crown, ruler);
        var cands = Candidates(crown, ruler, ruler, line);
        Character? best = null;
        double bestV = double.MinValue;
        var heads = new HashSet<int>();
        foreach (int id in rebels) if (LordHead(State.Realm.Lords[id]) is { } h) heads.Add(h.Id);
        foreach (var (c, claim) in cands)
        {
            if (c == ruler || !IsAdult(c) || c.Female || c.Church || RealmRuledBy(c.Id) >= 0 || IsCaptive(c.Id)) continue;
            if (Ch(c.Father) == ruler || Ch(c.Mother) == ruler || claim < SR.RisingClaimantClaim) continue;
            bool rebelHead = heads.Contains(c.Id);
            bool pressed = Sx.Claims.Exists(x => x.Claimant == c.Id && x.Realm == crown && x.Pressed && ClaimLive(x));
            if (!rebelHead && !pressed && !c.Has("ambitious")) continue;
            if (!rebelHead && c.Country != crown && !pressed) continue;
            double v = claim + (rebelHead ? 20 : 0);
            if (v > bestV) { bestV = v; best = c; }
        }
        return best;
    }

    // ------------------------------------------------------------------ the demand

    /// <summary>
    /// A lord has decided to rise (<see cref="ConsiderRevolt"/>): the rising's aim is fixed and its demand put to the
    /// crown. The AI crown answers at once; the player's crown has <c>demand_answer_days</c>. Returns true.
    /// </summary>
    public bool RiseOrDemand(Lord leader, List<int> rebels)
    {
        var plan = PlanRising(leader, rebels);
        return Demand(plan);
    }

    /// <summary>Puts the plan's demand to the crown (or, at a contest's split, goes straight to war).</summary>
    bool Demand(RisingPlan plan)
    {
        int crown = plan.Leader.Realm;
        var d = new Demand
        {
            Id = Sx.NextDemandId++, Realm = crown, Leader = plan.Leader.Id, Aim = plan.Aim, Claimant = plan.Claimant?.Id ?? -1,
            Share = plan.Share, Day = State.Day, Until = State.Day + SR.DemandAnswerDays,
        };
        d.Rebels.Add(plan.Leader.Id);
        foreach (int id in plan.Rebels) if (id != plan.Leader.Id) d.Rebels.Add(id);
        var st = Sx.Stats;
        st.Demands++;
        switch (plan.Aim)
        {
            case RisingAim.Crown: st.AimCrown++; break;
            case RisingAim.Independence: st.AimIndependence++; break;
            default: st.AimLiberties++; break;
        }
        RealmOf(crown).Revolts++;
        Ledger.Track("revolts", 1, crown);
        Ledger.Track("revolts", 1);
        foreach (int id in d.Rebels) State.Realm.Lords[id].RestiveSince = -1;
        if (UsesBusiness(crown, LordsDemandKind.Key))
        {
            // The crown answers it as the realm's business (BusinessSuccession.cs); an AI realm routed through the
            // queue answers on arrival by the same rule as below.
            Sx.Demands.Add(d);
            CharacterVersion++;
            if (IsPlayer(crown))
            {
                Post(MessageKind.Major, $"{DemandTitle(d)}. They await the crown's answer until {new Date(d.Until)}.", crown);
                ChronicleTag("demand", Importance.Major, null, LordHead(plan.Leader) is { } h ? new[] { h.Id } : null);
            }
            RaiseBusiness(LordsDemandKind.Key, Actor.Lord(plan.Leader.Id), crown, new[] { d.Id });
            return true;
        }
        if (AiYields(crown, d)) YieldDemand(d);
        else RefuseDemand(d);
        return true;
    }

    /// <summary>The AI crown's rule for a demand: yield when the weighing is positive.</summary>
    internal bool AiYields(int crown, Demand d) => DemandValue(crown, d, null) > 0;

    /// <summary>The crown's answer to a waiting demand (AnswerDemandCmd, the business inbox, or silence at its lapse).</summary>
    internal string AnswerDemand(Demand d, bool yield, bool lapsed = false)
    {
        Sx.Demands.Remove(d);
        CharacterVersion++;
        if (yield) { YieldDemand(d); return "The crown yields to the lords."; }
        if (lapsed) Post(MessageKind.Bad, "No answer came from the crown: the lords take it for a refusal.", d.Realm);
        RefuseDemand(d);
        return lapsed ? "Lapsed: the lords rise." : "Refused: the lords rise.";
    }

    /// <summary>What the rebels ask, in a line.</summary>
    public string DemandTitle(Demand d)
    {
        var leader = LordById(d.Leader);
        string who = leader != null ? LordName(leader) : "The lords";
        string with = d.Rebels.Count > 1 ? $" and {d.Rebels.Count - 1} other lord{(d.Rebels.Count > 2 ? "s" : "")}" : "";
        return d.Aim switch
        {
            RisingAim.Crown when Ch(d.Claimant) is { } c => $"{who}{with} demand that {RulerName(d.Realm)} give up the crown to {FullName(c)}",
            RisingAim.Crown => $"{who}{with} demand that the king govern with a council of the lords",
            RisingAim.Independence => $"{who}{with} demand to leave the realm of {CountryName(d.Realm)}",
            _ => $"{who}{with} demand redress of their grievances",
        };
    }

    /// <summary>
    /// The rebels' reasons: what they hold against the crown (the named grievances in their loyalty, summed over those
    /// who rise, weighted by strength), why their aim is what it is, and how strong they are.
    /// </summary>
    public void DemandReasons(Demand d, Breakdown b)
    {
        var sums = new Dictionary<string, double>();
        var order = new List<string>();
        double w = 0;
        foreach (int id in d.Rebels)
        {
            var l = State.Realm.Lords[id];
            if (!l.Alive) continue;
            double s = Math.Max(1, LordStrength(id));
            w += s;
            var lb = new Breakdown();
            Loyalty(l, lb);
            foreach (var line in lb.Lines)
            {
                if (line.Kind == Breakdown.Kind.Note || line.Value >= 0) continue;
                string key = StripYear(line.Label);
                if (!sums.ContainsKey(key)) { sums[key] = 0; order.Add(key); }
                sums[key] += line.Value * s;
            }
        }
        b.Note($"They are {d.Share:P0} of the realm's strength.");
        foreach (var key in order.OrderBy(k => sums[k]).ThenBy(k => k, StringComparer.Ordinal).Take(8))
            b.Add(key, w > 0 ? sums[key] / w : 0);
        if (LordById(d.Leader) is { } leader) PlanRising(leader, d.Rebels, b);
    }

    static string StripYear(string label)
    {
        int i = label.LastIndexOf(" (", StringComparison.Ordinal);
        return i > 0 && label.EndsWith(")") ? label[..i] : label;
    }

    /// <summary>
    /// The AI crown's weighing of a demand (positive: yield), every term named: the rebels' strength against the crown's
    /// side, what yielding costs (redress, a council, the crown itself, a province lost), the king's temper, a war already
    /// being fought, an empty treasury, a minority.
    /// </summary>
    public double DemandValue(int crown, Demand d, Breakdown? b)
    {
        var r = SR;
        double v = 0;
        void Add(string label, double x) { v += x; if (x != 0) b?.Add(label, x); }
        double rebel = 0, loyal = CrownStrengthToday(crown);
        foreach (int id in d.Rebels) if (LordById(id) is { Alive: true }) rebel += LordStrength(id);
        foreach (int id in LordsOf(crown))
        {
            var o = State.Realm.Lords[id];
            if (d.Rebels.Contains(id) || State.Provinces[o.Seat].Controller != crown) continue;
            if (o.Loyalty >= RR.LoyalLoyalty) loyal += LordStrength(id);
        }
        double p = rebel + loyal > 0 ? rebel / (rebel + loyal) : 0;
        Add($"Their strength against ours ({rebel / 1000:F1}k to {loyal / 1000:F1}k men)", (p - 0.5) * 2 * r.YieldOdds);
        switch (d.Aim)
        {
            case RisingAim.Crown when d.Claimant >= 0: Add("They ask for the crown itself", -r.YieldCrownCost); break;
            case RisingAim.Crown: Add("A council of the lords would govern with the king", -r.YieldCouncilCost); break;
            case RisingAim.Independence: Add("The realm would lose their lands", -r.YieldIndependenceCost); break;
            default: Add("Privileges and a charter for every lord who rose", -r.YieldLibertiesCost); break;
        }
        var ruler = RulerOf(crown);
        if (ruler != null && !State.Countries[crown].Minority)
        {
            if (ruler.Has("bold")) Add("The king is bold", r.YieldBold);
            if (ruler.Has("timid")) Add("The king is timid", r.YieldTimid);
        }
        if (State.Countries[crown].Minority) Add("A regency yields more easily", 10);
        if (AtWarAny(crown)) Add("Already at war", 10);
        if (!CanAffordWar(crown)) Add("Cannot pay for a war", 10);
        return v;
    }

    /// <summary>
    /// Monthly: a demand that no longer stands (its leader or claimant dead, the realm gone) is withdrawn; one left
    /// unanswered past its day (with no business to lapse it) is taken for a refusal.
    /// </summary>
    void DemandsMonth()
    {
        for (int i = Sx.Demands.Count - 1; i >= 0; i--)
        {
            var d = Sx.Demands[i];
            if (DemandInvalid(d) is { } why)
            {
                Sx.Demands.RemoveAt(i);
                CharacterVersion++;
                Post(MessageKind.Info, $"The lords' demand is withdrawn: {why}.", d.Realm);
                BusinessRecordGone(d.Realm, LordsDemandKind.Key, d.Id, why);
            }
            else if (State.Day > d.Until)
            {
                AnswerDemand(d, false, lapsed: true);
                BusinessRecordGone(d.Realm, LordsDemandKind.Key, d.Id, "It has lapsed");
            }
        }
    }

    /// <summary>Why a demand no longer stands (null if it does): the crown or its leader gone.</summary>
    public string? DemandInvalid(Demand d)
    {
        if (d.Realm >= State.Countries.Count || !State.Countries[d.Realm].Alive) return "the realm is no more";
        if (LordById(d.Leader) is not { Alive: true } l || l.Realm != d.Realm) return "its leader no longer holds land of the crown";
        if (LordHead(l) is not { } h || !h.Alive) return "its leader is dead";
        // The house's head may have inherited another crown since the demand: he does not rise for a second
        // (RealmConflict.cs), and a realm let go would have one ruler for two crowns.
        if (RealmRuledBy(h.Id) >= 0) return "its leader now wears another crown";
        if (d.Claimant >= 0 && Ch(d.Claimant) is not { Alive: true }) return "the claimant is dead";
        return null;
    }

    /// <summary>The crown yields: redress, a council, the crown itself, or the edge's leave.</summary>
    void YieldDemand(Demand d)
    {
        int crown = d.Realm;
        var st = Sx.Stats;
        st.DemandsYielded++;
        var leader = State.Realm.Lords[d.Leader];
        switch (d.Aim)
        {
            case RisingAim.Crown when Ch(d.Claimant) is { Alive: true } claimant:
                st.DemandsDeposed++;
                foreach (int id in d.Rebels)
                    if (LordById(id) is { Alive: true } l) RememberHouse(l.House, claimant.House, $"Raised {NameOf(claimant)} to the throne", SR.MemoryFoughtFor);
                DeposeRuler(crown, claimant, HowDeposition, $"the lords rose for {NameOf(claimant)} and the crown gave way");
                break;
            case RisingAim.Crown:
                st.DemandsCouncil++;
                st.Councils++;
                ForceCouncil(crown, d.Rebels);
                break;
            case RisingAim.Independence:
                var plan = new RisingPlan { Leader = leader, Aim = RisingAim.Independence, Share = d.Share };
                plan.Rebels.AddRange(d.Rebels.Where(id => LordById(id) is { Alive: true } x && x.Realm == crown));
                int rebel = Revolt(leader, plan.Rebels, plan, counted: true);
                if (rebel >= 0 && WarBetween(rebel, crown) is { } w)
                {
                    EndWar(w, WarResult.AttackersWon, 0);
                    RealmOf(crown).Rebels.Remove(rebel);
                    WinIndependence(rebel, crown);
                    SetTruce(rebel, crown, D.TruceYears);
                    // Let go before arms: no rising in arms ended (the realm's and the risings' counts of outcomes).
                    RealmOf(crown).RevoltsWon--;
                    st.RisingsIndependent--;
                    st.DemandsLeave++;
                }
                break;
            default:
                st.DemandsRedress++;
                GrantRedress(crown, d.Rebels, $"the crown granted the lords' demands");
                break;
        }
        if (d.Aim != RisingAim.Independence) AddStanding(crown, -SR.RedressStanding);
    }

    /// <summary>The crown refuses: the rebels rise in arms.</summary>
    void RefuseDemand(Demand d)
    {
        Sx.Stats.DemandsRefused++;
        if (DemandInvalid(d) != null) return;
        var leader = State.Realm.Lords[d.Leader];
        var rebels = d.Rebels.Where(id => LordById(id) is { Alive: true } x && x.Realm == d.Realm && (id == leader.Id || CanRise(x))).ToList();
        var plan = new RisingPlan { Leader = leader, Aim = d.Aim, Claimant = Ch(d.Claimant), Share = d.Share };
        plan.Rebels.AddRange(rebels);
        Revolt(leader, rebels, plan, counted: true);
    }

    /// <summary>A lord whose seat its crown holds and who does not sit at the capital can rise.</summary>
    bool CanRise(Lord l) => State.Provinces[l.Seat].Controller == l.Realm && l.Seat != State.Countries[l.Realm].Capital;

    /// <summary>Redress won: a privilege each lacked, the memory of the terms, and a charter that keeps them quiet for a generation.</summary>
    void GrantRedress(int crown, List<int> lords, string why)
    {
        int n = 0;
        foreach (int id in lords)
        {
            if (LordById(id) is not { Alive: true } l || l.Realm != crown) continue;
            var won = Data.Privileges.All.FirstOrDefault(pr => !l.Privileges.Contains(pr.Id));
            if (won != null) l.Privileges.Add(won.Id);
            Remember(l, $"Won redress from the crown{(won != null ? $" ({won.Name})" : "")}", SR.RedressMemory);
            Sx.Redresses.RemoveAll(x => x.Lord == id);
            Sx.Redresses.Add(new Redress { Lord = id, Realm = crown, Day = State.Day });
            l.RestiveSince = -1;
            n++;
        }
        RealmChanged();
        RecomputeGrip(crown);
        foreach (int id in lords) if (LordById(id) is { Alive: true } l && l.Realm == crown) l.Loyalty = Loyalty(l);
        Post(IsPlayer(crown) ? MessageKind.Major : MessageKind.Info, $"The crown of {CountryName(crown)} grants redress to {n} lord{(n == 1 ? "" : "s")}: {why}.", crown);
        ChronicleTag("redress", Importance.Notable);
    }

    /// <summary>A council of the lords is forced on the king for <c>council_years</c>; those who rose win redress too.</summary>
    void ForceCouncil(int crown, List<int> lords)
    {
        var cs = SuccessionOf(crown);
        cs.CouncilUntil = State.Day + SR.CouncilYears * 365;
        GrantRedress(crown, lords, "a council of the lords will govern with the king");
        Post(MessageKind.Major, $"A council of the lords now governs {CountryName(crown)} beside {RulerName(crown)} until {new Date(cs.CouncilUntil).Year}.", crown);
        ChronicleTag("council", Importance.Major);
    }

    /// <summary>
    /// Loyalty from the succession system (a realm hook): a charter won keeps those who rose quiet for a generation
    /// (fading over <c>redress_years</c>); a council of the lords governing with the king; and the lord's house's memory
    /// of the ruling house.
    /// </summary>
    [RealmHook(RealmHookKind.Loyalty, order: 40)]
    double SuccessionLoyalty(Lord l, Breakdown? b)
    {
        double v = 0;
        foreach (var x in Sx.Redresses)
        {
            if (x.Lord != l.Id || x.Realm != l.Realm) continue;
            double years = (State.Day - x.Day) / 365.0;
            if (years >= SR.RedressYears) continue;
            double t = SR.RedressLoyalty * (1 - years / SR.RedressYears);
            v += t;
            b?.Add($"The crown swore to the lords' charter ({new Date(x.Day).Year})", t);
        }
        if (l.Realm < Sx.Countries.Count && Sx.Countries[l.Realm].CouncilUntil > State.Day)
        {
            v += SR.CouncilLoyalty;
            b?.Add("A council of the lords governs with the king", SR.CouncilLoyalty);
        }
        int ruling = RulingHouse(l.Realm);
        if (ruling >= 0 && l.House >= 0 && Sx.Memories.Count > 0)
        {
            double m = HouseMemoryOf(l.House, ruling);
            if (Math.Abs(m) >= 0.5) { v += m * 0.5; b?.Add($"Our house remembers House {HouseName(ruling)}", m * 0.5); }
        }
        return v;
    }

    // ------------------------------------------------------------------ rising for a claimant

    /// <summary>
    /// A claimant's party rises: at a contest's split straight to war; otherwise its demand (the crown for him) is put
    /// to the king first. The leader is the claimant's own lordship, else his strongest backer. Returns true if it rose
    /// or its demand was made.
    /// </summary>
    internal bool RiseForClaimant(int realm, Character claimant, List<int> backers, double share, int contest)
    {
        var lords = backers.Where(id => LordById(id) is { Alive: true } l && l.Realm == realm && CanRise(l) && LordHead(l) is { } h && IsAdult(h) && RealmRuledBy(h.Id) < 0).ToList();
        Lord? leader = null;
        if (claimant.House >= 0 && LordOfHouse(claimant.House) is { Alive: true } own && own.Realm == realm && lords.Contains(own.Id)) leader = own;
        leader ??= lords.Select(id => State.Realm.Lords[id]).OrderByDescending(l => LordStrength(l.Id)).ThenBy(l => l.Id).FirstOrDefault();
        if (leader == null) return false;
        var plan = new RisingPlan { Leader = leader, Aim = RisingAim.Crown, Claimant = claimant, Share = share, Contest = contest };
        plan.Rebels.Add(leader.Id);
        foreach (int id in lords) if (id != leader.Id) plan.Rebels.Add(id);
        AddClaim(claimant.Id, realm, ClaimBasis.LostContest, pressed: true);
        if (contest < 0) return Demand(plan);
        var st = Sx.Stats;
        st.AimCrown++;
        RealmOf(realm).Revolts++;
        Ledger.Track("revolts", 1, realm);
        Ledger.Track("revolts", 1);
        return Revolt(leader, plan.Rebels, plan, counted: true) >= 0;
    }

    /// <summary>Records a rising in arms (called by <see cref="Revolt"/>).</summary>
    internal void RecordRising(int faction, int crown, RisingPlan plan, int leaderHouse)
    {
        var rs = new Rising
        {
            Country = faction, Crown = crown, Aim = plan.Aim, Claimant = plan.Aim == RisingAim.Crown ? State.Countries[faction].Ruler : -1,
            Day = State.Day, Share = plan.Share, Contest = plan.Contest, LeaderHouse = leaderHouse,
        };
        if (rs.Claimant >= 0 && plan.Claimant == null) rs.Claimant = -1;
        rs.Lords.AddRange(plan.Rebels);
        Sx.Risings.Add(rs);
        if (plan.Aim == RisingAim.Crown && rs.Claimant >= 0)
        {
            Sx.Stats.ThroneWars++;
            foreach (var m in Sx.Minorities) if (m.Realm == crown && m.End < 0) m.War = true;
        }
    }

    // ------------------------------------------------------------------ the war's end

    /// <summary>
    /// Monthly, while the rising fights: a war for the throne is won when the rebels lead by <c>throne_win_score</c>, or
    /// hold the capital with <c>throne_victory_lords</c> of the lords' weight behind them; after <c>compromise_months</c>
    /// near a draw the claimant is made heir. Returns true if the rising ended.
    /// </summary>
    internal bool RisingCheck(int rebel, int crown, War war)
    {
        var rs = RisingOf(rebel);
        if (rs == null || rs.Aim != RisingAim.Crown) return false;
        double score = RealmOf(rebel).RebelScore;
        if (rs.ClaimantDied && rs.Claimant < 0)
        {
            if (RisingWar(rebel, crown) is { } lost) EndWar(lost, WarResult.DefendersWon, 0);
            Attaint(rebel, crown, "its claimant is dead");
            return true;
        }
        if (rs.KingDied)
        {
            rs.KingDied = false;
            var king = RulerOf(crown);
            if (king != null && (!IsAdult(king) || king.Female || score >= -SR.CompromiseScore))
            {
                ThroneVictory(rs, "the king they fought is dead and the lords go over to the claimant");
                return true;
            }
        }
        int cap = State.Countries[crown].Capital;
        bool capital = cap >= 0 && SideOf(war, State.Provinces[cap].Controller) == SideOf(war, rebel);
        if (score >= SR.ThroneWinScore || (capital && FactionLordsShare(rs) >= SR.ThroneVictoryLords))
        {
            ThroneVictory(rs, capital ? $"{ProvinceName(cap)} has fallen to them" : "the crown's armies are beaten");
            return true;
        }
        double months = (State.Day - war.StartDay) / 30.0;
        if (months >= SR.CompromiseMonths && Math.Abs(score) <= SR.CompromiseScore && rs.Claimant >= 0)
        {
            Compromise(rs);
            return true;
        }
        return false;
    }

    /// <summary>
    /// A war for the throne suspended by a truce: the rising stands (its claimant rules the faction, its lords hold
    /// their lands); a truce that has lasted <c>compromise_months</c> with the score near even ends in a compromise,
    /// and after <c>throne_max_years</c> from its start the rising ends as its war stood.
    /// </summary>
    internal void RisingUnderTruce(int rebel, int crown, War w)
    {
        var cr = RealmOf(rebel);
        cr.RebelScore = WarScore(w, rebel);
        var rs = RisingOf(rebel);
        if (rs == null || rs.Aim != RisingAim.Crown) { EndRising(rebel, crown, atPeace: true); return; }
        double months = (State.Day - w.StartDay) / 30.0;
        if (months >= SR.CompromiseMonths && Math.Abs(cr.RebelScore) <= SR.CompromiseScore && rs.Claimant >= 0) Compromise(rs);
        else if (months >= SR.ThroneMaxYears * 12) EndRising(rebel, crown, atPeace: true);
    }

    /// <summary>Years after which a rising ends as its war stands (wars for the throne last longer).</summary>
    internal double RisingMaxYears(int rebel) => RisingOf(rebel)?.Aim == RisingAim.Crown ? SR.ThroneMaxYears : RR.RevoltMaxYears;

    /// <summary>The faction's lords' share of the realm's lords' weight (faction and crown together).</summary>
    double FactionLordsShare(Rising rs)
    {
        double mine = 0, all = 0;
        foreach (int id in LordsOf(rs.Country)) { double s = LordStrength(id); mine += s; all += s; }
        mine += CrownStrengthToday(rs.Country);
        all += CrownStrengthToday(rs.Country);
        foreach (int id in LordsOf(rs.Crown)) all += LordStrength(id);
        all += CrownStrengthToday(rs.Crown);
        return all > 0 ? mine / all : 0;
    }

    /// <summary>
    /// A rising's war has ended (a peace, or its years run out): how it ends follows its aim. Independence as before
    /// (the aim was set only for an edge: <see cref="EdgeCanLeave"/>); redress: terms or attainder, never a new realm; the crown: the
    /// claimant crowned (or a council) when the rebels are well ahead, the claimant made heir near a draw, else attainder.
    /// </summary>
    public void EndRising(int rebel, int crown, bool atPeace)
    {
        var cr = RealmOf(rebel);
        var rs = RisingOf(rebel);
        var aim = rs?.Aim ?? RisingAim.Independence;
        double score = cr.RebelScore;
        bool keptLand = ProvincesOf(rebel).Count >= cr.RebelLands;
        switch (aim)
        {
            case RisingAim.Crown:
                if (score >= SR.ThroneWinScore || (score >= RR.RevoltIndependenceScore && keptLand)) ThroneVictory(rs!, "the crown made peace on the rebels' terms");
                else if (score >= RR.RevoltTermsScore && keptLand) { if (rs!.Claimant >= 0) Compromise(rs); else { ForceCouncilAfterWar(rs, rebel, crown); } }
                else if (Math.Abs(score) <= SR.CompromiseScore && rs!.Claimant >= 0 && keptLand) Compromise(rs);
                else Attaint(rebel, crown, atPeace ? "it lost the war for the crown" : "its cause is lost");
                break;
            case RisingAim.Liberties:
                if (score >= RR.RevoltTermsScore && keptLand) SubmitOnTerms(rebel, crown);
                else Attaint(rebel, crown, score < 0 || !keptLand ? "it lost the war" : "it won no terms");
                break;
            default:
                if (score >= RR.RevoltIndependenceScore && keptLand && CanStandAlone(rebel)) WinIndependence(rebel, crown);
                else if (!keptLand || score < RR.RevoltTermsScore) Attaint(rebel, crown, atPeace ? (score < 0 || !keptLand ? "it lost the war" : "it won no terms") : "its cause is lost");
                else SubmitOnTerms(rebel, crown);
                break;
        }
    }

    /// <summary>A rising for the crown without a claimant wins: the rebels come back under a council they force on the king.</summary>
    void ForceCouncilAfterWar(Rising rs, int rebel, int crown)
    {
        var lords = new List<int>(rs.Lords);
        if (RisingWar(rebel, crown) is { } w) EndWar(w, WarResult.AttackersWon, 0);
        SubmitOnTerms(rebel, crown);
        Sx.Stats.Councils++;
        ForceCouncil(crown, lords.Where(id => LordById(id) is { Alive: true } l && l.Realm == crown).ToList());
    }

    /// <summary>
    /// Victory in a war for the throne: the rebels' lands and lords return to the crown (the realm stays whole) and the
    /// claimant is crowned; the king is deposed (prison, exile or death). Without a living claimant, a council.
    /// </summary>
    void ThroneVictory(Rising rs, string why)
    {
        int faction = rs.Country, crown = rs.Crown;
        var claimant = Ch(rs.Claimant);
        var lords = new List<int>(rs.Lords);
        var st = Sx.Stats;
        if (claimant == null || !claimant.Alive)
        {
            ForceCouncilAfterWar(rs, faction, crown);
            return;
        }
        st.RisingsDeposed++;
        rs.Outcome = 4;
        rs.End = State.Day;
        ThroneWarEnded(rs);
        if (RisingWar(faction, crown) is { } w) EndWar(w, WarResult.AttackersWon, 0);
        SubmitOnTerms(faction, crown, victory: true);
        foreach (int id in LordsOf(crown))
        {
            var l = State.Realm.Lords[id];
            if (lords.Contains(id)) { Remember(l, $"Fought for {NameOf(claimant)}", SR.MemoryFoughtFor); RememberHouse(l.House, claimant.House, $"Fought for {NameOf(claimant)}", SR.MemoryFoughtFor); }
        }
        DeposeRuler(crown, claimant, HowThroneWar, why);
    }

    /// <summary>A draw: the claimant is sworn heir, the rebels come back on terms (1420, 1460).</summary>
    void Compromise(Rising rs)
    {
        int faction = rs.Country, crown = rs.Crown;
        var claimant = Ch(rs.Claimant);
        rs.Outcome = 5;
        rs.End = State.Day;
        Sx.Stats.CompromiseHeirs++;
        Sx.Stats.ThroneWarsSettled++;
        Sx.Stats.RisingsTerms++;
        ThroneWarEnded(rs);
        if (RisingWar(faction, crown) is { } w) EndWar(w, WarResult.WhitePeace, 0);
        SubmitOnTerms(faction, crown);
        if (claimant != null && claimant.Alive)
        {
            AddClaim(claimant.Id, crown, ClaimBasis.SwornHeir, pressed: false);
            Post(MessageKind.Major, $"The war for the crown of {CountryName(crown)} ends in a compromise: {FullName(claimant)} is sworn heir to {RulerName(crown)}.", crown);
            ChronicleTag("compromise", Importance.Major, null, new[] { claimant.Id });
        }
    }

    void ThroneWarEnded(Rising rs)
    {
        if (rs.Aim != RisingAim.Crown || rs.Claimant < 0 && !rs.ClaimantDied) return;
        Sx.Stats.ThroneWarsEnded++;
        Sx.Stats.ThroneWarDays.Add(State.Day - rs.Day);
        if (rs.ClaimantDied) Sx.Stats.ThroneWarsClaimantDied++;
    }

    /// <summary>
    /// The faction's ruler (its claimant) has died and his heir was crowned in the faction: with an adult heir, or a
    /// champion, the war goes on in his name; otherwise the rising ends and its lords submit.
    /// </summary>
    void OnFactionSucceeded(Rising rs, Character heir, Character dead)
    {
        if (rs.Aim != RisingAim.Crown || dead.Id != rs.Claimant) return;
        rs.ClaimantDied = true;
        bool goesOn = (IsAdult(heir) || Champion(rs.Crown, heir) != null) && heir.House == dead.House;
        if (goesOn)
        {
            rs.Claimant = heir.Id;
            AddClaim(heir.Id, rs.Crown, ClaimBasis.Inherited, pressed: true, from: dead.Id);
            Post(MessageKind.Major, $"{FullName(heir)} takes up the claim of {NameOf(dead)} to the crown of {CountryName(rs.Crown)}: the war goes on.", rs.Crown, rs.Country);
            return;
        }
        // The cause dies with him: the rising collapses at the next month's reckoning (not inside a succession).
        rs.Claimant = -1;
    }

    /// <summary>Called by <see cref="Attaint"/>, <see cref="SubmitOnTerms"/> and <see cref="WinIndependence"/>: the rising's record closes.</summary>
    internal void RisingClosed(int rebel, int outcome)
    {
        var rs = RisingOf(rebel);
        if (rs == null) return;
        rs.Outcome = outcome;
        rs.End = State.Day;
        var st = Sx.Stats;
        switch (outcome)
        {
            case 1: st.RisingsCrushed++; break;
            case 2: st.RisingsIndependent++; break;
            case 3: st.RisingsTerms++; break;
        }
        if (outcome is 1 or 2 or 3) ThroneWarEnded(rs);
        Sx.Risings.RemoveAll(x => x.Outcome != 0 && State.Day - x.End > 365 * 30);
    }

    // ------------------------------------------------------------------ during a war for the throne

    /// <summary>
    /// Monthly for a crown fighting a war for its throne: the claimant seeks a foreign backer, the neighbour who most
    /// dislikes the crown or is his kin (<see cref="BackingValue"/>). A realm that answers through the business inbox is
    /// asked (<see cref="ClaimantBackingKind"/>); an AI realm decides by the same rule and, backing him, joins the war.
    /// </summary>
    void ThroneWarMonth(int crown)
    {
        foreach (var rs in Sx.Risings)
        {
            if (rs.Crown != crown || rs.Outcome != 0 || rs.Aim != RisingAim.Crown || Ch(rs.Claimant) is not { Alive: true } claimant) continue;
            if (WarBetween(rs.Country, crown) is not { } w || w.Attackers.Count > 1) continue;
            if (!Rng.Chance(SR.BackerChance)) continue;
            int best = BestBacker(crown, claimant, n => n != rs.Country && !AtWarAny(n) && SideOf(w, n) == 0 && CannotJoinThroneWar(n, crown) == null);
            if (best >= 0) SeekBacking(best, claimant, crown, w.Id, -1);
        }
    }

    /// <summary>The neighbour of the crown most willing to back the claimant (by <see cref="BackingValue"/>), or -1.</summary>
    int BestBacker(int crown, Character claimant, Func<int, bool> can)
    {
        int best = -1;
        double bestV = SR.BackerMin * 0.5;
        foreach (int n in Neighbours(crown))
        {
            if (!State.Countries[n].Alive || n == crown || !can(n)) continue;
            double v = BackingValue(n, claimant, crown, null);
            if (v > bestV) { bestV = v; best = n; }
        }
        return best;
    }

    /// <summary>
    /// A claimant asks a foreign realm to back him: through its business if it answers there (the player; an AI realm
    /// only when routed), else its ruler decides at once by <see cref="AiBacks"/>. Payload: claimant, crown, war, contest.
    /// </summary>
    void SeekBacking(int country, Character claimant, int crown, int war, int contest)
    {
        if (UsesBusiness(country, ClaimantBackingKind.Key))
        {
            var open = State.Business?.Open;
            if (open != null)
                foreach (var it in open)
                    if (it.Kind == ClaimantBackingKind.Key && it.To == country && it.Int(0) == claimant.Id && it.Int(1) == crown) return;
            if (IsPlayer(country))
                Post(MessageKind.Major, $"{FullName(claimant)} asks us to back his claim to the crown of {CountryName(crown)}.", country, crown);
            RaiseBusiness(ClaimantBackingKind.Key, Actor.Character(claimant.Id), country, new[] { claimant.Id, crown, war, contest });
            return;
        }
        if (AiBacks(country, claimant, crown)) DoBackClaimant(new BackClaimantCmd(country, claimant.Id, crown));
    }

    /// <summary>
    /// How much a realm would like to back a claimant to another crown, every term named: its ruler's dislike of that
    /// crown, kinship with the claimant, his claim, and the purse for a war. The AI backs at <c>backer_min</c> or more.
    /// </summary>
    public double BackingValue(int country, Character claimant, int crown, Breakdown? b)
    {
        double v = 0;
        void Add(string label, double x) { v += x; if (x != 0) b?.Add(label, x); }
        Add(b == null ? "" : $"Our opinion of {CountryName(crown)}", -Opinion(country, crown));
        if (RulerOf(country) is { } r && (r.House == claimant.House && r.House >= 0 || CloseKinOf(r, claimant))) Add("He is our kinsman", SR.BackerKin);
        if (!CanAffordWar(country)) Add("We cannot pay for a war", -SR.BackerMin);
        return v;
    }

    /// <summary>The AI ruler's rule for backing a claimant (the same whether asked through business or not).</summary>
    internal bool AiBacks(int country, Character claimant, int crown) => BackingValue(country, claimant, crown, null) >= SR.BackerMin;

    // ------------------------------------------------------------------ attainder and restoration

    /// <summary>
    /// Called by <see cref="Attaint"/> before the rebels' lands return: every house that rose is attainted (its lands
    /// recorded for a later restoration), the leader may be executed, and the houses remember.
    /// </summary>
    internal void OnAttainted(int rebel, int crown)
    {
        var st = Sx.Stats;
        RisingClosed(rebel, 1);
        var head = RulerOf(rebel);
        var houses = new List<(int House, List<int> Lands)>();
        if (head != null && head.House >= 0) houses.Add((head.House, ProvincesOf(rebel).Where(p => State.Provinces[p].Holder < 0).ToList()));
        foreach (int id in LordsOf(rebel))
        {
            var l = State.Realm.Lords[id];
            if (l.House >= 0 && !houses.Exists(x => x.House == l.House)) houses.Add((l.House, HoldingsOf(id).ToList()));
        }
        int ruling = RulingHouse(crown);
        foreach (var (house, lands) in houses)
        {
            if (lands.Count == 0) continue;
            var a = new Attainder { Id = Sx.NextAttainderId++, House = house, Realm = crown, Day = State.Day };
            a.Provinces.AddRange(lands);
            Sx.Attainders.Add(a);
            st.Attainders++;
            RememberHouse(house, ruling, "Attainted by the crown", -15);
        }
        if (head != null && head.Alive && !head.Female && IsAdult(head) && Rng.Chance(SR.ExecutionChance) && RulerOf(crown) is { } king && king != head)
        {
            st.Executions++;
            if (head.House >= 0) RememberHouse(head.House, king.House, $"{NameOf(head)} executed by {NameOf(king)}", SR.MemoryExecuted);
            Post(MessageKind.Major, $"{FullName(head)}, who led the rising of {CountryName(rebel)}, is executed by order of {NameOf(king)}.", crown);
            ChronicleTag("execution", Importance.Notable, null, new[] { head.Id });
            pendingExecution = head.Id;
        }
    }

    /// <summary>A rebel leader to be executed once his rising's country is gone (killing a ruler would start a succession there).</summary>
    int pendingExecution = -1;

    /// <summary>Carries out an execution ordered by <see cref="OnAttainted"/> (after the rebel country has been annexed).</summary>
    internal void CarryOutExecution()
    {
        if (pendingExecution < 0) return;
        var c = Ch(pendingExecution);
        pendingExecution = -1;
        if (c != null && c.Alive && RealmRuledBy(c.Id) < 0) Kill(c, DeathCause.Violence);
    }

    /// <summary>Yearly per crown: the AI restores an attainted house (two thirds were, in time; fewer under an insecure king).</summary>
    void YearlyRestorations(int c)
    {
        if (IsPlayer(c)) return;
        bool insecure = State.Countries[c].Reigns.Count > 0 && IsUsurpation(State.Countries[c].Reigns[^1].How);
        double chance = insecure ? SR.RestoreChanceInsecure : SR.RestoreChanceSecure;
        foreach (var a in Sx.Attainders.ToList())
        {
            if (a.Realm != c || a.Restored || CannotRestore(c, a.Id) != null) continue;
            if (Rng.Chance(chance)) Execute(new RestoreCmd(c, a.Id));
        }
    }
}
