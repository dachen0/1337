using Sim.State;

namespace Sim;

// Why wars begin, stage 1: stakes in shadow (docs/design/war_motives.md §1, §2.2, §5 stage 1). For every candidate the
// present AI considers (Ai.ConsiderWar) and at each court's council (once a season), every party's stake in months of
// its own income and WeighWar's answer, handed to an observer beside the present decision. Nothing reads them.
//
// Purity (as the conquest prospect's, ProspectForecast.cs): no random draws, no writes, no commands, no reservations.
// Inside the AI's day (the candidates) it reads only what the AI has already looked up for that pair today or what no
// day's cache holds: the forecast (ForecastProspect), the lords' answers on a war view built here from strengths
// computed fresh (FieldStrength), the claims the AI's own aim choice has just reckoned, and a crown's claim by blood
// reckoned afresh. The council runs after the day's last system, when the day's caches can no longer be read stale.
// Not saved: a loaded game's shadow is computed from the state alone, and nothing in the game reads it.

/// <summary>One party's stake in a course, in months of its own income (design §1).</summary>
public sealed class PartyStake
{
    public WarSponsor Party;
    /// <summary>The lord's id (Party Lords), or the country.</summary>
    public int Id;
    /// <summary>Gold a month: the crown's last month's income, the lord's last reckoned income (at least 0.1).</summary>
    public double Income;
    /// <summary>A lord: what plunder within reach of his seat would bring over his term in the field (months).</summary>
    public double Plunder;
    /// <summary>A lord: what his rents have lost in a year against their twenty-year average (months), the want that
    /// plunder and pay would make up.</summary>
    public double Squeeze;
    /// <summary>A lord: sons without land (land for them from a conquest is not granted in this build: no value).</summary>
    public int Sons;
    /// <summary>The stake, net (months of income).</summary>
    public double Months;
    /// <summary>A lord's backing for the war (-100..100) as the armies system reckons it, on the same war view.</summary>
    public double Backing = double.NaN;
    public bool For;
    /// <summary>A lord's weight in consent (its strength).</summary>
    public double Weight;
    public Breakdown? Why;
}

/// <summary>
/// The crown's weighing of one course against doing nothing (design §2.2): the crown decides, and what the others want
/// enters its stake through what they do (their consent, the loyalty a war against their will or a refused war costs,
/// their turnout in the forecast). In months of the crown's income.
/// </summary>
public sealed class WarWeighing
{
    public int Day, Country, Target;
    public WarAimKind Aim;
    public int[] Provinces = Array.Empty<int>();
    public ConquestProspect Prospect = null!;
    /// <summary>The crown's income a month (at least 0.5).</summary>
    public double Income;
    /// <summary>The chance the forecast gives of taking (and, for land, keeping) what the aim names: Yes 1, Doubtful ½, No 0.</summary>
    public double TakeChance, KeepChance;
    /// <summary>The war: the land's receipts over the ten years after the peace, net of holding it (as if taken), and the
    /// tribute a peace would impose; the campaign (recruits, forces and war garrisons over the forecast war, less the
    /// lords' war-rate dues) and the interest on what it borrows; the loyalty of lords dragged in against their will.</summary>
    public double Land, Tribute, Campaign, Interest, DraggedIn;
    public double WarMonths;
    /// <summary>Doing nothing: the loyalty of lords who want this war and remember that the king will not fight.</summary>
    public double WillNotFight;
    public double War => TakeChance * KeepChance * Land + TakeChance * Tribute - Campaign - Interest - DraggedIn;
    public double Peace => -WillNotFight;
    /// <summary>The crown's stake in the war against doing nothing (months of its income).</summary>
    public double Stake => War - Peace;
    public readonly List<PartyStake> Lords = new();
    public double Support = 1, Needed, CrownShare = 1;
    public bool ConsentRequired, ConsentGiven = true;
    /// <summary>WeighWar's answer: go to war on this course.</summary>
    public bool Go;
    public string Answer = "";
    public Breakdown? Crown;
}

/// <summary>A candidate the present AI considered in <c>ConsiderWar</c>, with its own answer and the shadow's.</summary>
public sealed class WarShadowCandidate
{
    public int Target;
    public WarAimKind Aim;
    public int[] Provinces = Array.Empty<int>();
    public bool OverSea, Just, Truce;
    /// <summary>The present AI's refusal (null: it passed with <see cref="Score"/>).</summary>
    public string? Refusal;
    public double Score, Ratio, Need;
    public readonly List<WarOccasion> Occasions = new();
    public WarWeighing Weighing = null!;
}

/// <summary>One run of the present AI's <c>ConsiderWar</c> past its roll: the candidates and what it chose.</summary>
public sealed class WarShadowDecision
{
    public int Day, Country;
    public readonly List<WarShadowCandidate> Candidates = new();
    /// <summary>The target the present AI chose (-1: none), its aim and provinces; put off when the lords would not follow.</summary>
    public int Chosen = -1;
    public WarAimKind ChosenAim;
    public int[] ChosenProvinces = Array.Empty<int>();
    public bool PutOff;
}

/// <summary>A court's council: its occasions, and the weighing of those that were weighed.</summary>
public sealed class WarShadowCouncil
{
    public int Day, Country;
    public bool AtWar, Subject;
    public readonly List<WarOccasion> Occasions = new();
    public readonly List<WarWeighing> Weighed = new();
}

/// <summary>
/// An observer of the war shadow (sim/Stats/WarStakesCollector.cs). It must not change the state, draw from the random
/// stream or call <see cref="Simulation.Execute"/>.
/// </summary>
public interface IWarStakesObserver
{
    void Decision(WarShadowDecision d);
    void Council(WarShadowCouncil c);
}

public sealed partial class Simulation
{
    /// <summary>The war shadow's observer (null: what the shadow computes is dropped). Not saved, not hashed.</summary>
    public IWarStakesObserver? WarStakes;

    /// <summary>The shadow runs (war_stakes_shadow).</summary>
    public bool WarStakesOn => D.WarStakesShadow;

    WarShadowDecision? warShadowOpen;

    // ------------------------------------------------------------------ the hooks in Ai.ConsiderWar

    /// <summary>The AI has weighed a candidate (Ai.ConsiderWar, after <c>WarOptionOn</c>): the shadow's stakes beside it.</summary>
    internal void WarShadowCandidate(int c, int n, WarAimKind aim, int[] provinces, WarOption option, bool overSea)
    {
        if (!D.WarStakesShadow) return;
        if (warShadowOpen == null || warShadowOpen.Day != State.Day || warShadowOpen.Country != c)
            warShadowOpen = new WarShadowDecision { Day = State.Day, Country = c };
        var k = new WarShadowCandidate
        {
            Target = n, Aim = aim, Provinces = provinces.ToArray(), OverSea = overSea, Just = option.Just, Truce = option.Truce,
            Refusal = option.Refusal, Score = option.Score, Ratio = option.Ratio, Need = option.Need,
        };
        k.Weighing = WeighWar(c, n, aim, provinces, explain: false);
        OccasionsAgainst(c, n, k.Occasions, inDay: true, lordsSupport: k.Weighing.Lords.Count > 0 ? k.Weighing.Support : null);
        warShadowOpen.Candidates.Add(k);
    }

    /// <summary>The AI has chosen (or chosen nothing, or put its choice off because the lords would not follow).</summary>
    internal void WarShadowDecided(int c, int best, WarAimKind aim, int[] provinces, bool putOff)
    {
        if (!D.WarStakesShadow) return;
        var d = warShadowOpen;
        warShadowOpen = null;
        if (d == null || d.Day != State.Day || d.Country != c) return; // no candidate was weighed
        d.Chosen = best;
        d.ChosenAim = aim;
        d.ChosenProvinces = provinces.ToArray();
        d.PutOff = putOff;
        WarStakes?.Decision(d);
    }

    // ------------------------------------------------------------------ the council

    /// <summary>
    /// After the day's last system: the courts whose council falls today (once every war_council_months, staggered by
    /// id) list their occasions; those at peace and under no overlord weigh each target whose occasion is new since the
    /// last council, and every target once a year. Derived from the day and the state alone, so a loaded game holds the
    /// same councils.
    /// </summary>
    void WarShadowDay()
    {
        int period = Math.Max(1, D.WarCouncilMonths) * 30;
        int n = State.Countries.Count;
        for (int c = 0; c < n; c++)
        {
            if ((State.Day + c) % period != 0 || !State.Countries[c].Alive) continue;
            var council = new WarShadowCouncil { Day = State.Day, Country = c, AtWar = WarsOf(c).Count > 0, Subject = OverlordOf(c) >= 0 };
            council.Occasions.AddRange(OccasionsOf(c));
            if (!council.AtWar && !council.Subject)
            {
                int k = (State.Day + c) / period;
                bool yearly = k % Math.Max(1, 12 / Math.Max(1, D.WarCouncilMonths)) == 0;
                var weighed = new List<(int Target, WarAimKind Aim, int[] Provinces)>();
                foreach (var o in council.Occasions)
                {
                    if (o.Target < 0 || !Detected(o.Kind)) continue;
                    bool fresh = o.Since >= 0 && State.Day - o.Since < period;
                    if (!fresh && !yearly) continue;
                    if (CannotDeclareWar(c, o.Target) != null) continue;
                    var (aim, provinces) = AimFor(c, o);
                    if (weighed.Exists(x => x.Target == o.Target && x.Aim == aim && x.Provinces.AsSpan().SequenceEqual(provinces))) continue;
                    weighed.Add((o.Target, aim, provinces));
                    council.Weighed.Add(WeighWar(c, o.Target, aim, provinces, explain: false));
                }
            }
            WarStakes?.Council(council);
        }
    }

    /// <summary>The aim an occasion names: its claimed provinces (the nearest and richest first), else the aim a ruler
    /// would name against the target (<see cref="SuggestAim"/>, no random choice).</summary>
    public (WarAimKind Aim, int[] Provinces) AimFor(int c, WarOccasion o)
    {
        if (o.Provinces.Length > 0)
            return (WarAimKind.Claim, o.Provinces.OrderByDescending(p => BordersCountry(p, c)).ThenByDescending(ProvinceValue).ThenBy(p => p)
                .Take(D.MaxAimProvinces).ToArray());
        return SuggestAim(c, o.Target);
    }

    // ------------------------------------------------------------------ WeighWar

    /// <summary>Mean months a lord's memory weighs at its full value: ∫ 0.5^(t/half-life) dt.</summary>
    double MemoryLifeMonths => RR.MemoryHalfLifeYears * 12 / Math.Log(2);

    /// <summary>
    /// The crown's dues a lord's memory of <paramref name="memory"/> loyalty points would cost over its life: loyalty
    /// moves the compliance the lord drifts to (compliance_per_loyalty), compliance the share of his take he pays.
    /// </summary>
    double DuesAtRisk(Lord l, double memory)
    {
        double owed = OwedShare(l), comp = Math.Clamp(l.Compliance, 0, 1);
        double take = Math.Max(0, l.LastIncome) / Math.Max(0.05, 1 - owed * comp); // his take before dues
        return take * owed * RR.CompliancePerLoyalty * Math.Abs(memory) * MemoryLifeMonths;
    }

    static double Chance(ProspectVerdict v) => v switch
    {
        ProspectVerdict.Yes => 1, ProspectVerdict.Doubtful => 0.5, ProspectVerdict.NotEvaluated => 1, _ => 0,
    };

    /// <summary>
    /// WeighWar (design §2.2): <paramref name="c"/>'s war on <paramref name="n"/> for this aim against doing nothing.
    /// Each lord's stake from his own side; the crown's from the forecast (Take, Keep, Worth: ProspectForecast.cs) and
    /// from what the lords do (consent as <c>WhoMustAgree</c> asks it, the loyalty dragged in or refused). Go if those
    /// who must agree do and the crown's stake in the war is above its stake in doing nothing.
    /// </summary>
    public WarWeighing WeighWar(int c, int n, WarAimKind aim, IReadOnlyList<int> provinces, bool explain)
    {
        var country = State.Countries[c];
        var w = new WarWeighing { Day = State.Day, Country = c, Target = n, Aim = aim, Provinces = provinces.ToArray() };
        w.Income = Math.Max(0.5, country.LastIncome);
        var pr = w.Prospect = ForecastProspect(c, n, aim, provinces);
        var wo = pr.Worth;
        bool territorial = provinces.Count > 0;
        w.TakeChance = Chance(pr.Take.Verdict);
        w.KeepChance = territorial ? Chance(pr.Keep.Verdict) : 1;
        w.WarMonths = wo.WarMonths;

        // The land's receipts after the peace, net of holding it (the forecast's own months, to its ten years).
        double land = 0;
        if (territorial && wo.Receipts > 0)
            for (int m = (int)wo.WarMonths + 1; m <= 120; m++)
            {
                double since = m - wo.WarMonths;
                double shares = wo.AdminShare + wo.EstablishmentShare * (1 - Math.Exp(-since / Math.Max(1, D.EstablishmentRiseMonths)));
                land += wo.Receipts * (1 - shares) - wo.Garrison - wo.Buildings;
            }
        double campaign = wo.Recruitment + (wo.ExtraUpkeep + wo.WarGarrison - wo.LordsPay) * wo.WarMonths;
        double interest = Math.Max(0, land - campaign - wo.TenYears);
        w.Land = land / w.Income;
        w.Campaign = campaign / w.Income;
        w.Interest = interest / w.Income;
        // Tribute: what the present AI demands for a tribute aim (tribute_share of the payer's income, max_tribute_years).
        if (aim == WarAimKind.Tribute)
            w.Tribute = D.TributeShare * Math.Max(0, State.Countries[n].LastIncome) * 12 * D.MaxTributeYears / w.Income;

        // The lords: each one's answer and stake on a war view built here (strengths fresh, as the forecast's).
        LordsOnWar(c, n, aim, pr.Objective, w, explain);
        var rs = RealmStructureOf(c);
        bool lordsCount = rs.WarConsent == "lords" && w.Lords.Count > 0;
        w.Needed = STR.ConsentNeeded;
        w.ConsentRequired = lordsCount && w.CrownShare < STR.CrownAlone;
        w.ConsentGiven = !w.ConsentRequired || w.Support >= w.Needed;
        double dragged = 0, refused = 0;
        if (lordsCount && w.Support < w.Needed)
            foreach (var ls in w.Lords)
                if (!ls.For) dragged += DuesAtRisk(State.Realm.Lords[ls.Id], STR.AgainstWillMemory);
        if (StructuresIfAny(c) is { } cs && cs.WarParty >= STR.WillNotFightShare)
            foreach (var ls in w.Lords)
                if (ls.For && (ls.Squeeze >= 0.05 * 12 || ls.Sons > 0)) refused += DuesAtRisk(State.Realm.Lords[ls.Id], STR.WillNotFightMemory);
        w.DraggedIn = dragged / w.Income;
        w.WillNotFight = refused / w.Income;

        w.Go = w.ConsentGiven && w.Stake > 0;
        w.Answer = !w.ConsentGiven ? "no: the lords refuse"
            : w.Stake > 0 ? "go"
            : "no: the crown's stake is below doing nothing";
        if (explain)
        {
            var b = w.Crown = new Breakdown();
            b.Base($"Our crown's income, {Breakdown.Num(w.Income, 1)} gold a month: every line in months of it", 0);
            if (territorial)
                b.Add($"The land's receipts over the ten years after the peace, net of holding it, × the chance of taking ({Breakdown.Num(w.TakeChance, 1)}) and keeping it ({Breakdown.Num(w.KeepChance, 1)})",
                    w.TakeChance * w.KeepChance * w.Land);
            if (w.Tribute > 0) b.Add($"Tribute a peace would impose ({Breakdown.Num(D.TributeShare * 100, 0)}% of their income for {D.MaxTributeYears} years) × the chance of taking ({Breakdown.Num(w.TakeChance, 1)})", w.TakeChance * w.Tribute);
            if (!territorial && aim != WarAimKind.Tribute) b.Note($"{AimName(aim)}: what it brings the crown is not counted in money in this build");
            b.Add($"The campaign over about {w.WarMonths:F0} months: recruits, the forces to come and war garrisons, less the lords' war-rate dues", -w.Campaign);
            if (w.Interest > 0) b.Add("Interest on what the treasury borrows for it", -w.Interest);
            if (w.DraggedIn > 0) b.Add($"Lords dragged in against their will ({Breakdown.Num(-STR.AgainstWillMemory, 0)} loyalty each): their dues at risk", -w.DraggedIn);
            if (w.WillNotFight > 0) b.Add($"Doing nothing: lords who want this war remember that the king will not fight ({Breakdown.Num(-STR.WillNotFightMemory, 0)} loyalty each)", w.WillNotFight);
            b.Note(w.ConsentRequired ? $"The lords' consent is needed: {Breakdown.Num(w.Support * 100, 0)}% of their strength is for it (needs {Breakdown.Num(w.Needed * 100, 0)}%)"
                                     : w.Lords.Count > 0 ? $"The crown can go without its lords ({Breakdown.Num(w.Support * 100, 0)}% of their strength is for it)" : "The crown has no lords");
            b.Note("A claim made good, a wrong avenged, the risk of losing land and what a war costs the realm's towns: not counted in money in this build");
        }
        return w;
    }

    /// <summary>
    /// The lords' answers and stakes for a war of <paramref name="c"/> on <paramref name="n"/>: the war view the
    /// forecast builds (ProspectForces.cs), each lord's backing on it (the armies system's WarBacking), and his stake in
    /// months of his income. Fills the consent's support and the crown's share of the realm's men.
    /// </summary>
    void LordsOnWar(int c, int n, WarAimKind aim, int[] objective, WarWeighing w, bool explain)
    {
        var lords = LordsOf(c);
        double crown = Math.Max(0, CrownStrength(c)), total = 0, yes = 0;
        foreach (int id in lords) total += Math.Max(1, LordStrength(id));
        w.CrownShare = crown + total > 0 ? crown / (crown + total) : 1;
        if (lords.Count == 0) return;
        WarView? view = null;
        bool paid = false;
        if (ArmiesOn)
        {
            paid = IsPlayer(c) ? MusterOf(c).PayContingents : AiWouldPayLords(c);
            view = new WarView
            {
                Realm = c, Enemies = new[] { n }, Defending = false, Justified = IsJustified(c, n, aim, objective), Aim = aim,
                AimProvinces = objective, Paid = paid, Ours = FieldStrength(c), Theirs = FieldStrength(n),
            };
        }
        double serviceMonths = Math.Min(Math.Max(1, w.WarMonths), (paid ? AMR.PaidTermDays : RealmType(c).LevyServiceDays) / 30.0);
        foreach (int id in lords.OrderBy(x => x))
        {
            var l = State.Realm.Lords[id];
            var ls = LordStake(l, n, view, serviceMonths, explain);
            ls.Weight = Math.Max(1, LordStrength(id));
            if (ls.For) yes += ls.Weight;
            w.Lords.Add(ls);
        }
        w.Support = total > 0 ? yes / total : 1;
    }

    /// <summary>
    /// A lord's stake in a war on <paramref name="enemy"/> (months of his income) and his answer: plunder within reach of
    /// his seat over his term in the field (as the armies system's backing counts it: a month's plunder a tenth of what
    /// laying the land waste would yield), the year's income his rents have lost (the squeeze, which plunder and pay would
    /// make up), sons without land (no value: conquests grant no land in this build). His backing on the war view is his
    /// answer, as <c>WhoMustAgree</c> takes it.
    /// </summary>
    public PartyStake LordStake(Lord l, int enemy, WarView? view, double serviceMonths, bool explain)
    {
        var ls = new PartyStake { Party = WarSponsor.Lords, Id = l.Id, Income = Math.Max(0.1, l.LastIncome) };
        var b = explain ? ls.Why = new Breakdown() : null;
        b?.Base($"{LordName(l)}'s income, {Breakdown.Num(ls.Income, 2)} gold a month: every line in months of it", 0);
        double wealth = 0;
        if (view != null)
        {
            var hood = Neighbourhood(l.Seat);
            for (int i = 0; i < hood.Provinces.Length; i++)
            {
                int p = hood.Provinces[i];
                if (hood.Days[i] > AMR.GainDays || State.Provinces[p].Owner != enemy) continue;
                wealth += TotalPop(p) * (1 - State.Provinces[p].Devastation);
            }
        }
        ls.Plunder = wealth * D.PlunderPerPop * 0.1 * serviceMonths / ls.Income;
        if (ls.Plunder > 0) b?.Add($"Plunder within {AMR.GainDays:F0} days of his seat over {serviceMonths:F1} months in the field", ls.Plunder);
        double sq = LordSqueeze(l);
        ls.Squeeze = sq * 12;
        if (sq > 0) b?.Add($"His rents are {Breakdown.Num(sq * 100, 0)}% below their twenty-year average: a year's loss to make up", ls.Squeeze);
        ls.Sons = UnprovidedSons(l);
        if (ls.Sons > 0) b?.Note($"{ls.Sons} sons without land: a conquest grants no land in this build");
        ls.Months = ls.Plunder + ls.Squeeze;
        ls.Backing = view != null ? WarBacking(l, view) : Math.Clamp(l.Loyalty, -100, 100);
        ls.For = ls.Backing > 0;
        b?.Note($"His backing for the war: {Breakdown.Num(ls.Backing, 0)} ({(ls.For ? "for" : "against")})");
        return ls;
    }
}
