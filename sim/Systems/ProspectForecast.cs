using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// The conquest prospect's forecast (docs/design/conquest.md; as built: docs/design/conquest_shadow.md). Three separate
/// answers, each from facts the simulation already holds, each line with its source:
///
/// 1. <b>Can it be taken?</b> The crown's own regiments and what its war budget keeps (the only men that serve in this
///    build), the march from the muster point through land the army may enter, sea lift where there is no land route,
///    the narrowest point's food, the other side's relief, the AI's own raid rule, sieges by fort level and stores, the
///    season left at the objective, and the month the treasury fails (with and without the lords' war rate of dues).
/// 2. <b>Can it be kept?</b> What a treaty cession does today, province by province (SyncHoldings, ChangeLiege): a lord
///    whose seat is ceded comes over with its privileges reset to the new realm type's; every other province becomes the
///    taker's domain at the taker's grip from its seats. Forts to garrison, the old owner's claim and men, cultural claimants.
/// 3. <b>Is it worth it to the crown?</b> Receipts after grip and the holders' shares, against the campaign (recruits,
///    upkeep, war garrisons, interest on what it borrows) and the holding (garrisons, the domain's buildings, and the
///    shares of new revenue the build spends on administration and on a court that grows with revenue), first year
///    apart from five and ten years.
///
/// Reading the state only. Nothing here draws from the random stream, writes the state or uses another system's
/// scratch buffers, and it avoids the lookups that are cached for the day on first use (<c>Strength</c>,
/// <c>RealmValue</c>, <c>Loyalty</c> through the crown's strength of the day, claims through <c>EnsureHistory</c>,
/// <c>Supply</c> on friendly land through the realm's food pool, sea reach and relief): if a prospect were the first to
/// fill such a cache, a system later in the same day would read a stale value and the run would change.
/// </summary>
public sealed partial class Simulation
{
    // The prospect's own search buffers.
    double[] prDist = Array.Empty<double>();
    int[] prPrev = Array.Empty<int>(), prSeen = Array.Empty<int>(), prDone = Array.Empty<int>();
    int prGen;
    readonly PriorityQueue<int, double> prQueue = new();

    // Rules of the present AI the forecast must follow to predict what this build will do (each named where it lives).
    /// <summary>Armies go to winter quarters from this winter severity unless close to winning (Ai.Operational).</summary>
    const double ProspectWinterPause = 0.35;
    /// <summary>Armies raid instead of besieging when the enemy leader is this much stronger (AiCampaign.RaidPowerRatio).</summary>
    const double ProspectRaidRatio = 1.3;
    /// <summary>Armies seek battle only with this advantage in men (Ai.Operational: myMen &gt; enemyMen × 1.25).</summary>
    const double ProspectBattleRatio = 1.25;
    /// <summary>Months an attacker holds its whole aim before asking for it (Ai.HandlePeace: AimScore ≥ 6 × aim_score_monthly).</summary>
    const double ProspectHoldMonths = 6;
    /// <summary>Months the treasury is projected (ten years: the long return).</summary>
    const int ProspectHorizonMonths = 120;
    /// <summary>Days of march within which the other side's armies count as relief for a siege.</summary>
    const double ProspectReliefDays = 60;
    /// <summary>The furthest march searched.</summary>
    const double ProspectMaxMarchDays = 180;

    /// <summary>
    /// The prospect of <paramref name="taker"/> taking <paramref name="provinces"/> from <paramref name="target"/> (an
    /// aim without provinces: the target's capital, and no settlement evaluated), as of today.
    /// </summary>
    public ConquestProspect ForecastProspect(int taker, int target, WarAimKind aim, IReadOnlyList<int> provinces)
    {
        var pr = new ConquestProspect { Day = State.Day, Taker = taker, Target = target, Aim = aim, Objective = provinces.ToArray() };
        bool territorial = provinces.Count > 0;
        var tc = State.Countries[target];
        int[] objective = territorial ? pr.Objective
            : tc.Capital >= 0 && State.Provinces[tc.Capital].Owner == target ? new[] { tc.Capital }
            : ProvincesOf(target).Take(1).ToArray();
        if (objective.Length == 0 || !State.Countries[taker].Alive || !tc.Alive)
        {
            pr.Take.Verdict = pr.Keep.Verdict = pr.Worth.Verdict = ProspectVerdict.NotEvaluated;
            pr.Fact("take", "The target holds no land: nothing to take", double.NaN, FactSource.Rule);
            return pr;
        }
        foreach (int p in objective)
        {
            var pp = new ProspectProvince { Province = p, PopulationValue = ProvinceValue(p), Output = ProvinceOutput(p), ReceiptsNow = CrownRevenue(p) };
            if (SettlementOn && !Map.Provinces[p].Sea)
            {
                // Settlement's land in use (read from its stocks): the output the receipts are drawn from follows it.
                double h0 = Holdings0(p);
                pp.LandInUse = h0 > 1e-9 ? Holdings(p, Sett.Arable[p], Sett.Pasture[p]) / h0 : double.NaN;
                pp.Deserted = DesertedShare(p);
            }
            pr.Provinces.Add(pp);
        }
        var (ours, theirs) = ProspectSides(taker, target);

        ProspectCampaign(pr, ours, theirs);
        if (territorial) ProspectKeep(pr);
        else
        {
            pr.Keep.Verdict = pr.Worth.Verdict = ProspectVerdict.NotEvaluated;
            pr.Fact("keep", $"The aim ({AimName(aim)}) names no land: tribute, homage and humbling are settlements this stage does not evaluate; the campaign is forecast against the capital",
                double.NaN, FactSource.NotModelled);
        }
        ProspectMoneyAndWorth(pr, territorial);
        ProspectTakeVerdict(pr);
        if (territorial) ProspectWorthVerdict(pr);
        return pr;
    }

    // ------------------------------------------------------------------ sides

    /// <summary>
    /// Who would fight: the target and those its declaration calls (allies, guarantors, its overlord and subjects),
    /// and the taker with its full allies and subjects, less those excused (allied to both, a truce with the other
    /// side, homage owed to it), as <c>SendCalls</c> and <c>CallExcuse</c> do. Whether a called ally answers is not
    /// forecast: the route counts their land as open, the relief counts their armies.
    /// </summary>
    (List<int> Ours, List<int> Theirs) ProspectSides(int taker, int target)
    {
        var theirs = new List<int> { target };
        var ours = new List<int> { taker };
        bool Excused(int x, int enemy) =>
            AllianceBetween(x, enemy) != null || TruceBetween(x, enemy) != null || OverlordOf(x) == enemy;
        void AddTo(List<int> side, int x, int enemy)
        {
            if (x < 0 || x == taker || x == target || side.Contains(x) || !State.Countries[x].Alive || Excused(x, enemy)) return;
            side.Add(x);
        }
        foreach (var al in Dip.Alliances)
            if (al.A == target) AddTo(theirs, al.B, taker); else if (al.B == target) AddTo(theirs, al.A, taker);
        foreach (var g in Dip.Guarantees) if (g.Protected == target) AddTo(theirs, g.Guarantor, taker);
        AddTo(theirs, OverlordOf(target), taker);
        foreach (int s in SubjectsOf(target)) AddTo(theirs, s, taker);
        foreach (var al in Dip.Alliances)
        {
            if (al.Kind != AllianceKind.Full) continue;
            int other = al.A == taker ? al.B : al.B == taker ? al.A : -1;
            if (other >= 0 && !theirs.Contains(other)) AddTo(ours, other, target);
        }
        foreach (int s in SubjectsOf(taker)) if (!theirs.Contains(s)) AddTo(ours, s, target);
        return (ours, theirs);
    }

    // ------------------------------------------------------------------ 1. can it be taken?

    void ProspectCampaign(ConquestProspect pr, List<int> ours, List<int> theirs)
    {
        var t = pr.Take;
        int c = pr.Taker, n = pr.Target;
        var country = State.Countries[c];
        const string Q = "take";

        // Forces. With armies by source on (stage 2): who would come, by source, and the money that pays them
        // (ProspectForces.cs). Off: the crown's paid regiments, as stage 1 read the build before armies by source.
        double raiseMen, theirRaiseMen;
        if (ArmiesOn) (raiseMen, theirRaiseMen) = ProspectForcesBySource(pr, ours, theirs);
        else
        {
            // Forces. In this build the crown's paid regiments are the only men that fight: lords keep retinues and levies
            // that serve only in risings, and no companies are for hire on land.
            foreach (var a in State.Armies)
                if (a.Owner == c && !a.Removed) { t.FieldMen += a.Men; t.Regiments += a.Regiments; }
            var (warRegs, cap, budget, upkeep) = ProspectWarRegiments(c);
            t.WarRegiments = warRegs;
            int raise = Math.Max(0, warRegs - t.Regiments);
            int manpower = (int)(country.Manpower / D.RegimentSize);
            if (raise > manpower) { raise = manpower; cap = "the manpower in reserve now"; }
            // Recruits are paid from the treasury (Ai.Recruit keeps 5 gold back); regiments raised later, as money comes in,
            // are not counted in the muster.
            int affordable = Math.Max(0, (int)((country.Treasury - 5) / D.RegimentCost));
            if (raise > affordable) { raise = affordable; cap = "the treasury now (recruits are paid in cash)"; }
            t.NewRegiments = raise;
            t.RegimentCap = cap;
            t.MusterMen = t.FieldMen + raise * D.RegimentSize;
            pr.Fact(Q, $"The crown's armies: {t.FieldMen:N0} men in {t.Regiments} regiments", t.FieldMen);
            pr.Fact(Q, $"At war its budget keeps {warRegs} regiments ({budget:F1} gold a month at {upkeep:F2} a regiment): {raise} to raise now (limited by {cap})",
                raise, FactSource.Rule);
            foreach (int x in ours.Skip(1))
            {
                double men = ArmyMen(x);
                t.AllyMen += men;
                pr.Fact(Q, $"{CountryName(x)} would be called to our side ({men:N0} men): whether it answers is not forecast", men, FactSource.NotModelled);
            }
            foreach (int id in LordsOf(c)) t.LordMen += LordStrength(id);
            if (LordsOf(c).Count > 0)
                pr.Fact(Q, $"Our {LordsOf(c).Count} lords keep {t.LordMen:N0} men (retinues and the levy that would turn out): lords' contingents do not join the crown's armies in this build",
                    t.LordMen, FactSource.NotModelled);
            pr.Fact(Q, "Hired companies: none for hire on land in this build", double.NaN, FactSource.NotModelled);
            var rt = RealmType(c);
            t.ServiceDays = rt.LevyServiceDays;
            pr.Fact(Q, $"Service expiry: the {rt.Name} levy owes {rt.LevyServiceDays} days of unpaid service, but nothing musters levies in this build (crown regiments serve while paid)",
                rt.LevyServiceDays, FactSource.NotModelled);

            // The other side, from its true state: a later stage reads these from reports.
            foreach (var a in State.Armies)
                if (a.Owner == n && !a.Removed) t.EnemyFieldMen += a.Men;
            int theirRegs = 0;
            foreach (var a in State.Armies) if (a.Owner == n && !a.Removed) theirRegs += a.Regiments;
            var (theirWar, _, _, _) = ProspectWarRegiments(n);
            int theirRaise = Math.Min(Math.Max(0, theirWar - theirRegs), (int)(State.Countries[n].Manpower / D.RegimentSize));
            theirRaise = Math.Min(theirRaise, Math.Max(0, (int)((State.Countries[n].Treasury - 5) / D.RegimentCost)));
            t.EnemyMusterMen = t.EnemyFieldMen + theirRaise * D.RegimentSize;
            pr.Fact(Q, $"{CountryName(n)}: {t.EnemyFieldMen:N0} men in the field; its war budget keeps {theirWar} regiments ({theirRaise} to raise)",
                t.EnemyMusterMen, FactSource.TrueState);
            foreach (int x in theirs.Skip(1))
            {
                double men = ArmyMen(x);
                t.EnemyAllyMen += men;
                pr.Fact(Q, $"{CountryName(x)} would be called to their side ({men:N0} men)", men, FactSource.TrueState);
            }
            t.OurStrength = ProspectStrength(c, raise);
            double strengthNow = ProspectStrength(c, 0);
            t.ReserveShareOfStrength = strengthNow > 0 ? 0.5 * Math.Max(0, country.Manpower) / strengthNow : 0;
            pr.Fact(Q, $"The present AI's strength counts {t.ReserveShareOfStrength:P0} of ours from the manpower in reserve (half of it), which the budget cannot pay to raise",
                t.ReserveShareOfStrength, FactSource.Rule);
            t.TheirStrength = ProspectStrength(n, theirRaise);
            raiseMen = raise * D.RegimentSize;
            theirRaiseMen = theirRaise * D.RegimentSize;
        }

        // The route: a march from the muster point through land the army may enter once at war (its own, the other
        // side's, its allies', unowned), or by sea from a port it can reach.
        int muster = ProspectMuster(c);
        t.Muster = muster;
        var open = new HashSet<int>(ours);
        open.UnionWith(theirs);
        ProspectSearch(muster >= 0 ? new[] { muster } : Array.Empty<int>(), ProspectMaxMarchDays, messenger: false,
            p => State.Provinces[p].Owner < 0 || open.Contains(State.Provinces[p].Owner));
        var ports = new List<(int Port, double Days)>();
        if (SeaOn)
            foreach (int p in ProvincesOf(c))
                if (State.Provinces[p].Controller == c && IsPort(p) && double.IsFinite(ProspectDistance(p))) ports.Add((p, ProspectDistance(p)));
        // Morale: desertion rises as morale falls short of the maximum, and recruits start at recruit_morale of it.
        double moraleSum = 0, moraleMen = 0;
        foreach (var a in State.Armies)
            if (a.Owner == c && !a.Removed) { moraleSum += a.Men * Math.Min(1, a.Morale / Math.Max(0.1, MaxMorale(a))); moraleMen += a.Men; }
        moraleSum += raiseMen * D.RecruitMorale;
        moraleMen += raiseMen;
        double desertFactor = 1 + D.AttritionLowMoraleDesertion * (1 - (moraleMen > 0 ? moraleSum / moraleMen : 1));

        // Each objective's march: the steps of the path from the muster, with what each hostile step feeds.
        var fortsSeen = new HashSet<int>();
        var marches = new List<(int Province, double Days, double Feeds, bool Home)>[pr.Provinces.Count];
        for (int i = 0; i < pr.Provinces.Count; i++)
        {
            var pp = pr.Provinces[i];
            pp.RouteDays = ProspectDistance(pp.Province);
            pp.Feeds = ProspectFeeds(pp.Province, c);
            var steps = marches[i] = new List<(int, double, double, bool)>();
            if (!double.IsFinite(pp.RouteDays)) continue;
            for (int q = pp.Province; q >= 0 && q != muster; q = prPrev[q])
            {
                double days = prDist[q] - (prPrev[q] >= 0 ? prDist[prPrev[q]] : 0);
                bool home = SuppliesAsFriend(q, c);
                double f = home ? double.PositiveInfinity : q == pp.Province ? pp.Feeds : ProspectFeeds(q, c);
                steps.Add((q, days, f, home));
                if (!home && f < t.BottleneckFeeds) { t.BottleneckFeeds = f; t.Bottleneck = q; }
                if (q != pp.Province && theirs.Contains(State.Provinces[q].Owner) && FortLevel(q) > 0) fortsSeen.Add(q);
            }
            steps.Reverse();
        }
        t.HostileFortsOnRoute = fortsSeen.Count;
        if (fortsSeen.Count > 0)
            pr.Fact(Q, $"{fortsSeen.Count} fortified places of the other side on the way: armies pass forts in this build (they need not be taken)",
                fortsSeen.Count, FactSource.Rule);
        t.LiftMen = ProspectLiftMen(c);
        bool noRoute = false;
        foreach (var pp in pr.Provinces)
        {
            if (double.IsFinite(pp.RouteDays)) continue;
            foreach (var (port, days) in ports)
            {
                double sea = SeaDaysBetween(port, pp.Province);
                if (double.IsFinite(sea)) pp.SeaDays = Math.Min(pp.SeaDays, days + sea);
            }
            if (double.IsFinite(pp.SeaDays) && t.LiftMen >= D.MinSiegeMen)
            {
                t.OverSea = true;
                if (pp.Feeds < t.BottleneckFeeds) { t.BottleneckFeeds = pp.Feeds; t.Bottleneck = pp.Province; }
            }
            else noRoute = true;
        }
        if (t.OverSea)
            pr.Fact(Q, $"By sea: the realm's ships can carry {t.LiftMen:N0} men in one arrest (shipping and the budget for seamen, AiSea.SeaLiftMen)", t.LiftMen);
        t.RouteDays = pr.Provinces.Max(pp => double.IsFinite(pp.RouteDays) ? pp.RouteDays : double.IsFinite(pp.SeaDays) ? pp.SeaDays : 0);
        if (noRoute)
        {
            t.Limits.Add(TakeLimit.NoRoute);
            var lost = pr.Provinces.First(pp => !double.IsFinite(pp.RouteDays) && !(double.IsFinite(pp.SeaDays) && t.LiftMen >= D.MinSiegeMen));
            pr.Fact(Q, double.IsFinite(lost.SeaDays)
                ? $"{ProvinceName(lost.Province)}: no land route within {ProspectMaxMarchDays:F0} days through land we may enter, and the ships carry only {t.LiftMen:N0} men"
                : $"{ProvinceName(lost.Province)}: no land route within {ProspectMaxMarchDays:F0} days through land we may enter, and no sea route from a port of ours",
                double.NaN, FactSource.Rule);
        }
        else pr.Fact(Q, $"March from {ProvinceName(muster)}: {t.RouteDays:F0} days to the farthest objective{(t.OverSea ? " (by sea)" : "")}", t.RouteDays, FactSource.Rule);
        if (t.Bottleneck >= 0)
            pr.Fact(Q, $"The narrowest point, {ProvinceName(t.Bottleneck)}, feeds {t.BottleneckFeeds:N0} men now (foraged, carted from our land next door, carried); {t.MusterMen:N0} would set out",
                t.BottleneckFeeds, FactSource.Rule);
        pr.Fact(Q, "Food by sea on the route and at home is not read (those lookups are cached by the day): coastal points may feed more; at home the army is taken to be fed",
            double.NaN, FactSource.NotModelled);

        // The men: every army joined at the muster (the AI need not join them), marching through the steps with the
        // build's monthly losses (camp disease, exposure, hunger above what the land feeds, desertion), then besieging
        // each objective in turn. A siege advances only while the besiegers number min_siege_men, and an army on land it
        // does not control receives no reinforcements: an army that falls below that number stops taking the fort.
        double setOut = t.OverSea ? Math.Min(t.MusterMen, t.LiftMen) : t.MusterMen;
        double ability = Math.Max(0.1, 1 + CountryMod(c, ModKeys.SiegeAbility));
        // Armies by source: the host sets out when the lords have mustered, and their men go home at the end of their term.
        double lordsOut = Math.Min(t.LordsMen, setOut);
        double start = State.Day + (lordsOut > 0 ? t.LordsMusterDays : 0);
        double leave = lordsOut > 0 ? start + t.TermDays : double.PositiveInfinity;
        t.LordsLeaveDays = leave - State.Day;
        var fed = ProspectSieges(pr, marches, setOut, ability, desertFactor, hunger: true, lordsOut, start, leave);
        t.OperableMen = fed.Arrival;
        double siegeTotal = 0;
        foreach (var pp in pr.Provinces)
        {
            int p = pp.Province;
            int fort = FortLevel(p);
            double required = D.SiegeBaseDays + fort * D.SiegeDaysPerFortLevel;
            pp.SiegeDaysMin = ProspectSiegeDays(0.8 * required, ability, pp.StoreDays);
            pp.SiegeDaysMax = ProspectSiegeDays(1.2 * required, ability, pp.StoreDays);
            siegeTotal += pp.SiegeDays;
            pr.Fact(Q, $"{ProvinceName(p)}: fort level {fort}, stores for {pp.StoreDays:F0} days: a siege of {pp.SiegeDaysMin:F0}–{pp.SiegeDaysMax:F0} days; "
                       + $"{pp.ArrivalMen:N0} men arrive{(pp.SiegeHeld ? $", {pp.MenAfterSiege:N0} remain when it falls" : $" and fall below {D.MinSiegeMen:N0} after {pp.SiegeDays:F0} days, before it falls")}",
                pp.SiegeDays, FactSource.Rule);
        }
        if (!noRoute && !fed.Held && lordsOut > 0 && ProspectSieges(pr, marches, setOut, ability, desertFactor, hunger: true, lordsOut, start).Held)
        {
            // Kept in the field, the lords' men would see the forts fall: their term is what stops the campaign.
            t.Limits.Add(TakeLimit.TermEnds);
            pr.Fact(Q, $"The lords' {lordsOut:N0} men go home after {t.TermDays:F0} days of service, before the forts fall: the rest are too few to finish (kept for pay, they would hold)",
                t.TermDays, FactSource.Rule);
            ProspectSieges(pr, marches, setOut, ability, desertFactor, hunger: true, lordsOut, start, leave); // the provinces' figures as forecast
        }
        else if (!noRoute && !fed.Held)
        {
            var unfed = ProspectSieges(pr, marches, setOut, ability, desertFactor, hunger: false, lordsOut, start, leave);
            ProspectSieges(pr, marches, setOut, ability, desertFactor, hunger: true, lordsOut, start, leave); // the provinces' figures as forecast
            t.Limits.Add(unfed.Held ? TakeLimit.RouteCannotFeed : TakeLimit.TooFewMen);
            pr.Fact(Q, unfed.Held
                    ? $"Hunger on the way and at the objective brings the army below {D.MinSiegeMen:N0} men before the forts fall (fed, they would hold)"
                    : $"{setOut:N0} men set out: too few to bear the ordinary losses of the march and the siege and stay at {D.MinSiegeMen:N0} until the forts fall",
                setOut, FactSource.Rule);
        }
        if (SeaOn && pr.Provinces.Any(pp => IsPort(pp.Province)))
            pr.Fact(Q, "A port supplied by sea does not starve in a siege: not read (its relief lookup is cached by the day)", double.NaN, FactSource.NotModelled);
        pr.Fact(Q, "Sieges are forecast one after another, each begun with the men that arrive: losses in one siege and reinforcement between them are not carried over",
            double.NaN, FactSource.NotModelled);

        // Relief: the other side's armies within two months' march of the objective, and the regiments it can raise if
        // its capital is that near.
        ProspectSearch(pr.Provinces.Select(pp => pp.Province).ToArray(), ProspectReliefDays, messenger: false, null);
        foreach (var a in State.Armies)
            if (!a.Removed && a.Fleet == 0 && theirs.Contains(a.Owner) && double.IsFinite(ProspectDistance(a.Location))) t.ReliefMen += a.Men;
        int theirCap = State.Countries[n].Capital;
        if (theirCap >= 0 && double.IsFinite(ProspectDistance(theirCap))) t.ReliefMen += theirRaiseMen;
        pr.Fact(Q, $"Relief: {t.ReliefMen:N0} men of the other side within {ProspectReliefDays:F0} days' march of the objective (with what it can raise)", t.ReliefMen, FactSource.TrueState);
        if (!noRoute)
        {
            if (t.TheirStrength > ProspectRaidRatio * t.OurStrength)
            {
                t.Limits.Add(TakeLimit.Outmatched);
                pr.Fact(Q, $"Our armies will raid, not besiege: {CountryName(n)} is {t.TheirStrength / Math.Max(1, t.OurStrength):F1}× as strong (armies by morale and half the reserve; AiCampaign.Outmatched raids above {ProspectRaidRatio}×)",
                    t.TheirStrength / Math.Max(1, t.OurStrength), FactSource.Rule);
            }
            else if (t.OperableMen < t.ReliefMen)
            {
                t.Limits.Add(TakeLimit.Outmatched);
                pr.Fact(Q, $"Outmatched at the objective: {t.ReliefMen:N0} can come to its relief, {t.OperableMen:N0} of ours arrive", t.OperableMen / Math.Max(1, t.ReliefMen), FactSource.Rule);
            }
        }

        t.SiegeDays = siegeTotal;
        t.CampaignDays = t.RouteDays + siegeTotal + (lordsOut > 0 ? t.LordsMusterDays : 0);
        t.PeaceDays = t.CampaignDays + ProspectHoldMonths * 30;
        pr.Fact(Q, $"The present peace rule asks for the aim after holding it {ProspectHoldMonths:F0} months: peace at the earliest {t.PeaceDays / 30:F0} months from now",
            t.PeaceDays / 30, FactSource.Rule);

        // The season at the objective: armies go to winter quarters (and a siege left is lost) at the AI's threshold.
        t.SeasonDaysLeft = ProspectSeasonDays(pr.Provinces[0].Province);
        pr.Fact(Q, $"{t.SeasonDaysLeft:F0} days of campaigning season left at {ProvinceName(pr.Provinces[0].Province)}; the march and sieges take {t.CampaignDays:F0}",
            t.SeasonDaysLeft, FactSource.Rule);
        if (ClimateOn) pr.Fact(Q, "The year's weather (climate over time) is not forecast: the season is the usual one", double.NaN, FactSource.NotModelled);
        pr.Fact(Q, "Local people guiding, provisioning or obstructing the army: no such system", double.NaN, FactSource.NotModelled);
    }

    double ArmyMen(int c)
    {
        double m = 0;
        foreach (var a in State.Armies) if (a.Owner == c && !a.Removed) m += a.Men;
        return m;
    }

    /// <summary>
    /// The regiments a crown's budget keeps at war, as the AI sizes its army (<c>AiMilitaryBudget</c> at war, capped as
    /// in <c>Ai.Recruit</c> by manpower and by the food of the realm), what caps it, the budget and a regiment's upkeep.
    /// </summary>
    (int Regiments, string Cap, double Budget, double Upkeep) ProspectWarRegiments(int c)
    {
        var country = State.Countries[c];
        double upkeep = D.RegimentUpkeep * Math.Max(0.1, 1 + CountryMod(c, ModKeys.ArmyMaintenance));
        double income = Math.Max(0, country.LastIncome);
        double other = Math.Max(0, country.LastExpenses - ArmyUpkeep(c));
        double free = income - other;
        double credit = ProspectCredit(c);
        double creditLeft = Math.Clamp(credit / Math.Max(1, D.AiMaxDebtYears * 12 * income), 0, 1);
        double budget = Math.Max(Math.Max(0, free), D.AiMilitaryShareWar * income * creditLeft)
                        + (Math.Max(0, country.Treasury) + credit) / Math.Max(1, D.AiWarMonths);
        int byBudget = (int)(budget / upkeep);
        int byMen = (int)(country.MaxManpower / D.RegimentSize * 1.2) + 1;
        int byFood = (int)(RealmSupply(c) / D.RegimentSize);
        int regs = Math.Min(byBudget, Math.Min(byMen, byFood));
        string cap = regs == byBudget ? "the war budget" : regs == byMen ? "manpower" : "the food of the realm";
        regs = Math.Max(budget >= 0.75 * upkeep ? 1 : 0, regs);
        return (regs, cap, budget, upkeep);
    }

    /// <summary>Cheap credit the AI would still use (Finance.AiCredit): up to its prudent limit on debt.</summary>
    double ProspectCredit(int c) =>
        Math.Max(0, Math.Min(CreditAvailable(c, D.AiMaxBorrowRate), D.AiMaxDebtYears * 12 * Math.Max(1, State.Countries[c].LastIncome) - TotalDebt(c)));

    /// <summary>
    /// Strength as <c>Strength</c> counts it (men by morale, half the reserve), computed fresh (Strength is cached for
    /// the day), after raising <paramref name="raise"/> regiments from the reserve at recruits' morale.
    /// </summary>
    double ProspectStrength(int c, int raise)
    {
        var country = State.Countries[c];
        double s = 0;
        foreach (var a in State.Armies)
            if (a.Owner == c && !a.Removed) s += a.Men * (0.5 + 0.5 * Math.Min(1, a.Morale / Math.Max(0.1, MaxMorale(a))));
        double men = raise * D.RegimentSize;
        s += men * (0.5 + 0.5 * Math.Min(1, D.RecruitMorale));
        return s + Math.Max(0, country.Manpower - men) * 0.5;
    }

    /// <summary>Where the army gathers: the capital if it is ours and held, else the largest army, else any province we hold.</summary>
    int ProspectMuster(int c)
    {
        var country = State.Countries[c];
        if (country.Capital >= 0 && SuppliesAsFriend(country.Capital, c)) return country.Capital;
        Army? big = null;
        foreach (var a in State.Armies) if (a.Owner == c && !a.Removed && a.Fleet == 0 && (big == null || a.Men > big.Men)) big = a;
        if (big != null) return big.Location;
        foreach (int p in ProvincesOf(c)) if (SuppliesAsFriend(p, c)) return p;
        return ProvincesOf(c).Count > 0 ? ProvincesOf(c)[0] : -1;
    }

    /// <summary>Men the realm's ships could carry in one arrest, within its budget for seamen (AiSea.SeaLiftMen).</summary>
    double ProspectLiftMen(int c)
    {
        if (!SeaOn) return 0;
        var country = State.Countries[c];
        double wage = MarinerWage / D.TonsPerMariner;
        double budget = D.AiFleetIncomeShare * Math.Max(1, country.LastIncome) + Math.Max(0, country.Treasury) / D.AiFleetTreasuryMonths;
        return Math.Min(RealmShipping(c) * D.ArrestMaxShare, budget / Math.Max(1e-9, wage)) / D.TonsPerSoldier;
    }

    /// <summary>
    /// Men a month a province feeds an army of <paramref name="c"/> that does not hold it, as <c>Supply</c> counts it
    /// (foraged, carted from c's land next door, carried), without the sea (Supply's sea term reads a day-cached reach).
    /// </summary>
    double ProspectFeeds(int p, int c)
    {
        EnsureCampaignTables();
        double land = LandSupply(p, friendly: false);
        double nb = 0;
        foreach (int q in Map.Provinces[p].Neighbors)
        {
            if (Map.Provinces[q].Sea || !SuppliesAsFriend(q, c)) continue;
            nb += TotalPop(q) * 1000 * D.SupplyNeighborPerHead * (1 - State.Provinces[q].Devastation * D.SupplyDevastationLoss);
        }
        nb *= SeasonStores(p, State.Day);
        return D.SupplyBaseMen + land + nb;
    }

    /// <summary>Days to take a fort needing <paramref name="required"/> days of progress, hunger hastening it after the stores.</summary>
    double ProspectSiegeDays(double required, double ability, double storeDays)
    {
        double progress = 0;
        int d = 0;
        while (progress < required && d < 3650)
        {
            d++;
            progress += ability;
            double over = d - 1 - storeDays;
            if (over > 0) progress += D.SiegeStarvation * Math.Min(1, over / Math.Max(1, D.SiegeStarvationRampDays));
        }
        return d;
    }

    /// <summary>
    /// Marches the men through each objective's steps and besieges it (in the order named, each from the men that
    /// arrive), filling the provinces' arrival, siege days and men left. <paramref name="hunger"/> false: as if every
    /// step fed the army (the counterfactual that separates hunger from too few men). Returns the fewest men arriving
    /// and whether every siege is carried through.
    /// </summary>
    (double Arrival, bool Held) ProspectSieges(ConquestProspect pr, List<(int Province, double Days, double Feeds, bool Home)>[] marches,
                                               double setOut, double ability, double desertFactor, bool hunger,
                                               double lordsMen = 0, double start = -1, double leaveDay = double.PositiveInfinity)
    {
        double minArrival = double.PositiveInfinity;
        bool held = true;
        if (start < 0) start = State.Day;
        for (int i = 0; i < pr.Provinces.Count; i++)
        {
            var pp = pr.Provinces[i];
            // The lords' men march and suffer with the rest, and go home when their term ends (armies by source).
            double lordShare = setOut > 0 ? Math.Clamp(lordsMen / setOut, 0, 1) : 0;
            double men = setOut, day = start;
            foreach (var (q, days, feeds, home) in marches[i])
            {
                double r = ProspectAttrition(q, men, new Date((int)day).Month - 1, 0, siege: false, home, hunger ? feeds : double.PositiveInfinity, desertFactor);
                men *= Math.Exp(-r * days / 30);
                day += days;
                if (day >= leaveDay && lordShare > 0) { men *= 1 - lordShare; lordShare = 0; }
            }
            if (!double.IsFinite(pp.RouteDays)) day = start + (double.IsFinite(pp.SeaDays) ? pp.SeaDays : 0);
            int p = pp.Province;
            int fort = FortLevel(p);
            pp.StoreDays = (D.SiegeStoreDays + fort * D.SiegeStoreDaysPerFortLevel) * SeasonStores(p, (int)day) * (1 - 0.3 * State.Provinces[p].Devastation);
            double required = D.SiegeBaseDays + fort * D.SiegeDaysPerFortLevel;
            double progress = 0;
            int d = 0;
            bool fell = false;
            pp.ArrivalMen = men;
            while (d < 3650)
            {
                d++;
                if (men < D.MinSiegeMen) break;
                progress += ability;
                double over = d - 1 - pp.StoreDays;
                if (over > 0) progress += D.SiegeStarvation * Math.Min(1, over / Math.Max(1, D.SiegeStarvationRampDays));
                if (progress >= required) { fell = true; break; }
                double r = ProspectAttrition(p, men, new Date((int)day + d).Month - 1, d, siege: true, home: false, hunger ? pp.Feeds : double.PositiveInfinity, desertFactor);
                men -= men * r / 30;
                if (day + d >= leaveDay && lordShare > 0) { men *= 1 - lordShare; lordShare = 0; }
            }
            pp.SiegeDays = fell ? d : ProspectSiegeDays(required, ability, pp.StoreDays);
            pp.SiegeHeld = fell;
            pp.MenAfterSiege = men;
            if (pp.ArrivalMen < minArrival) minArrival = pp.ArrivalMen;
            held &= fell;
        }
        return (double.IsFinite(minArrival) ? minArrival : 0, held);
    }

    /// <summary>
    /// The build's monthly loss rate for an army of <paramref name="men"/> at <paramref name="p"/> in a calendar month
    /// (<c>Campaign.Attrition</c>): camp disease by size, heat and a fouled camp, exposure to winter, hunger above what
    /// the land feeds, desertion by morale; capped at attrition_max. Paid armies (an unpaid one deserts more).
    /// </summary>
    double ProspectAttrition(int p, double men, int month0, int campDays, bool siege, bool home, double feeds, double desertFactor)
    {
        EnsureCampaignTables();
        int t = Map.Provinces[p].TerrainIndex;
        int m = southern[p] ? (month0 + 6) % 12 : month0;
        double size = Math.Pow(Math.Max(1, men) / D.AttritionDiseaseRefMen, D.AttritionDiseaseSizeExp);
        double heat = Table(D.CampaignHeatByMonth, m) * Math.Clamp(1.3 - coldness[p], 0.3, 1.3) * (1 + terrDisease[t]);
        double fouling = home && !siege ? 1 : 1 + Math.Min(D.AttritionCampFoulingMax, campDays / Math.Max(1, D.AttritionCampFoulingDays));
        double disease = D.AttritionDisease * size * (1 + D.AttritionHeatDisease * heat) * fouling;
        if (siege) disease *= D.AttritionSiegeDisease;
        else if (home) disease *= D.AttritionHomeDisease;
        double exposure = D.AttritionExposure * ProspectWinter(p, month0);
        if (siege) exposure *= D.AttritionSiegeExposure;
        else if (home) exposure *= D.AttritionHomeExposure;
        double excess = double.IsFinite(feeds) && feeds > 0 ? Math.Max(0, men / feeds - 1) : 0;
        double hunger = home ? 0 : D.AttritionHunger * Math.Min(excess, D.AttritionHungerMaxExcess);
        double desertion = D.AttritionDesertion * (home ? D.AttritionHomeDesertion : 1) * desertFactor;
        return Math.Min(D.AttritionMax, disease + exposure + hunger + desertion);
    }

    /// <summary>Winter severity at a province in a calendar month (0..11), as <c>SeasonWinter</c> reckons it in that month.</summary>
    double ProspectWinter(int p, int month0)
    {
        EnsureCampaignTables();
        if (CampaignClimate) return climWinter[p * 12 + month0];
        int m = southern[p] ? (month0 + 6) % 12 : month0;
        return Math.Clamp(Table(D.CampaignWinterByMonth, m) * (0.15 + 1.1 * coldness[p] + terrWinter[Map.Provinces[p].TerrainIndex]), 0, 1);
    }

    /// <summary>Days from today until winter sends the armies at <paramref name="p"/> into quarters (365: no winter there).</summary>
    double ProspectSeasonDays(int p)
    {
        var date = Date;
        int m0 = date.Month - 1;
        if (ProspectWinter(p, m0) >= ProspectWinterPause) return 0;
        double days = Date.MonthLengths[m0] - date.Day + 1;
        for (int k = 1; k < 12; k++)
        {
            int m = (m0 + k) % 12;
            if (ProspectWinter(p, m) >= ProspectWinterPause) return days;
            days += Date.MonthLengths[m];
        }
        return 365;
    }

    /// <summary>
    /// Dijkstra from <paramref name="sources"/> over the prospect's own buffers: an army's march over land
    /// (<paramref name="messenger"/> false: NeighborDays, no sea, no impassable land, only where <paramref name="allowed"/>)
    /// or a messenger's days as the grip search counts them (land and sea, any owner).
    /// </summary>
    void ProspectSearch(IReadOnlyList<int> sources, double maxDays, bool messenger, Func<int, bool>? allowed)
    {
        int n = Map.Count;
        if (prDist.Length != n) { prDist = new double[n]; prPrev = new int[n]; prSeen = new int[n]; prDone = new int[n]; }
        prGen++;
        prQueue.Clear();
        foreach (int s in sources)
        {
            if (s < 0 || s >= n || (prSeen[s] == prGen && prDist[s] <= 0)) continue;
            prSeen[s] = prGen; prDist[s] = 0; prPrev[s] = -1;
            prQueue.Enqueue(s, 0);
        }
        var r = RR;
        while (prQueue.TryDequeue(out int cur, out double d))
        {
            if (prDone[cur] == prGen || d > prDist[cur]) continue;
            prDone[cur] = prGen;
            var pd = Map.Provinces[cur];
            for (int k = 0; k < pd.Neighbors.Length; k++)
            {
                int nb = pd.Neighbors[k];
                if (prDone[nb] == prGen) continue;
                var nd = Map.Provinces[nb];
                double step;
                if (messenger)
                {
                    bool seaHop = pd.Sea || nd.Sea;
                    step = pd.NeighborDays[k] * r.GripSpeedFactor * (seaHop ? r.GripSeaFactor : 1);
                    if (!pd.Sea && nd.Sea) step += r.GripEmbarkDays;
                }
                else
                {
                    if (nd.Sea || nd.Impassable) continue;
                    step = pd.NeighborDays[k];
                }
                if (allowed != null && !allowed(nb)) continue;
                double next = d + step;
                if (next > maxDays) continue;
                if (prSeen[nb] != prGen || next < prDist[nb])
                {
                    prSeen[nb] = prGen; prDist[nb] = next; prPrev[nb] = cur;
                    prQueue.Enqueue(nb, next);
                }
            }
        }
    }

    double ProspectDistance(int p) => p >= 0 && p < prDone.Length && prDone[p] == prGen ? prDist[p] : double.PositiveInfinity;

    // ------------------------------------------------------------------ 2. can it be kept?

    void ProspectKeep(ConquestProspect pr)
    {
        var k = pr.Keep;
        int c = pr.Taker, n = pr.Target;
        const string Q = "keep";
        var taker = State.Countries[c];
        var set = new HashSet<int>(pr.Objective);
        var rt = RealmType(c);
        double owed = ProspectOwed(c);
        int takerCulture = taker.PrimaryCulture, takerReligion = taker.Religion;
        var governor = Governor(c);

        // The taker's crown grip from its seats, in messenger days as the grip search counts them.
        ProspectSearch(CrownSeats(c), RR.GripMaxDays, messenger: true, null);
        var lordsOver = new HashSet<int>();
        var culturalClaimants = new HashSet<int>();
        foreach (var pp in pr.Provinces)
        {
            int p = pp.Province;
            var ps = State.Provinces[p];
            pp.TakerDays = ProspectDistance(p);
            var l = ps.Holder >= 0 ? State.Realm.Lords[ps.Holder] : null;
            pp.Lord = l?.Id ?? -1;
            var (share, grip, comes, crushed) = ProspectSettle(p, c, set, pp.TakerDays, owed, governor);
            pp.LordComesOver = comes;
            pp.Grip = grip;
            pp.CrownShare = share;
            if (pp.LordComesOver)
            {
                var house = HouseById(l!.House);
                k.ThroughLords++;
                if (lordsOver.Add(l.Id))
                {
                    var lost = l.Privileges.Except(rt.Privileges).ToList();
                    pr.Fact(Q, $"{LordName(l)} comes over with its land (its seat is ceded): it owes {owed:P1} of its take at {l.Compliance:P0} compliance (its present compliance carried over)"
                               + (lost.Count > 0 ? $"; on coming under our crown it loses the privileges our custom lacks ({string.Join(", ", lost.Select(PrivilegeName))}) and holds by the {rt.Name} custom" : ""),
                        pp.CrownShare, FactSource.Rule);
                    double terms = -10 + (house != null && house.Culture != takerCulture ? RR.OtherCulture : RR.SameCulture)
                                   + (house != null && house.Religion != takerReligion ? RR.OtherReligion : 0);
                    pr.Fact(Q, $"Its loyalty to us starts from what the change sets: conquered (−10), {(house?.Culture == takerCulture ? "our culture" : "another culture")}"
                               + $"{(house != null && house.Religion != takerReligion ? ", another religion" : "")}: {terms:+0;-0} before the ruler, strength and distance terms (not forecast)",
                        terms, FactSource.NotModelled);
                }
            }
            else
            {
                k.Domain++;
                string was = l == null ? "the crown's domain" : crushed ? $"{LordName(l)}, confiscated" : $"{LordName(l)}, whose seat stays with {CountryName(n)}";
                pr.Fact(Q, $"{ProvinceName(p)} (now {was}) becomes our domain: grip {pp.Grip:P0} at {(double.IsFinite(pp.TakerDays) ? $"{pp.TakerDays:F0} days" : "beyond reach")} from our seats",
                    pp.Grip, FactSource.Rule);
            }
            pp.Fort = (int)Math.Round(Math.Max(0, ProspectProvinceMod(p, c, ModKeys.FortLevel)));
            pp.GarrisonedLevels = Math.Max(0, pp.Fort - (int)Math.Round(TerrainOf(p).Modifiers.GetValueOrDefault(ModKeys.FortLevel)));
            pp.Holding = pp.GarrisonedLevels * D.GarrisonPerFortLevel;
            if (!pp.LordComesOver)
                foreach (var id in ps.Buildings)
                    if (Data.Buildings.TryGet(id, out var bd)) pp.Holding += bd.Upkeep;
            // Claimants after the transfer: the old owner (a lost claim for lost_claim_years, added below), realms next
            // door whose people are the province's majority culture (a cultural claim on the new owner, if its culture
            // differs), and realms holding a claim on it already: land they lost within lost_claim_years, or a recorded
            // claim (read from the cessions and claim records themselves: the claims lookup is cached by the day).
            int major = ProspectMajorityCulture(p);
            foreach (int q in Map.Provinces[p].Neighbors)
            {
                int o = State.Provinces[q].Owner;
                if (o < 0 || o == c || Map.Provinces[q].Sea || pp.Claimants.Contains(o)) continue;
                if (o == n) continue;
                if (major >= 0 && State.Countries[o].PrimaryCulture == major && takerCulture != major) { pp.Claimants.Add(o); culturalClaimants.Add(o); }
            }
        }
        int claimFrom = State.Day - D.LostClaimYears * 365;
        void Claim(int province, int who)
        {
            if (who < 0 || who == c || who == n || who >= State.Countries.Count || !State.Countries[who].Alive) return;
            foreach (var pp in pr.Provinces)
                if (pp.Province == province && !pp.Claimants.Contains(who)) pp.Claimants.Add(who);
        }
        foreach (var cs in Dip.Cessions)
            if (cs.Day >= claimFrom && set.Contains(cs.Province)) Claim(cs.Province, cs.From);
        if (Dip.ProvinceClaims != null)
            foreach (var rc in Dip.ProvinceClaims)
                if (rc.Day >= claimFrom && set.Contains(rc.Province)) Claim(rc.Province, rc.Claimant);
        k.LordsComingOver = lordsOver.Count;

        // The old owner after the loss.
        int theirLeft = ProvincesOf(n).Count(p => !set.Contains(p));
        k.TargetSurvives = theirLeft > 0;
        double lostManpower = pr.Objective.Sum(p => ManpowerOf(p));
        var tc = State.Countries[n];
        k.TargetMenAfter = ArmyMen(n) + Math.Max(0, tc.Manpower * (1 - lostManpower / Math.Max(1, tc.MaxManpower)));
        k.TakerMen = ArmyMen(c) + State.Countries[c].Manpower;
        if (k.TargetSurvives)
            foreach (var pp in pr.Provinces) pp.Claimants.Insert(0, n);
        var claimants = pr.Provinces.SelectMany(pp => pp.Claimants).Distinct().ToList();
        k.Claimants = claimants.Count;
        if (k.TargetSurvives)
            pr.Fact(Q, $"{CountryName(n)} survives with {theirLeft} provinces, about {k.TargetMenAfter:N0} men (armies and reserve) against our {k.TakerMen:N0}, and a claim on the land for {D.LostClaimYears} years",
                k.TargetMenAfter, FactSource.TrueState);
        else pr.Fact(Q, $"{CountryName(n)} would be annexed whole: no old owner remains to reclaim it", double.NaN, FactSource.Rule);
        foreach (int x in claimants.Where(x => x != n))
            pr.Fact(Q, culturalClaimants.Contains(x)
                    ? $"{CountryName(x)} would hold a cultural claim (its people are the majority there)"
                    : $"{CountryName(x)} holds a claim on the land already (land it lost, or a recorded claim)", double.NaN, FactSource.Rule);
        if (pr.Provinces.Any(pp => pp.GarrisonedLevels > 0))
            pr.Fact(Q, $"Forts to garrison: {pr.Provinces.Sum(pp => pp.GarrisonedLevels)} levels above what the land gives", pr.Provinces.Sum(pp => pp.GarrisonedLevels), FactSource.Rule);
        pr.Fact(Q, "Towns and the church do not hold land in this build: the only holders are lords and the crown", double.NaN, FactSource.NotModelled);
        pr.Fact(Q, "Local resistance other than lords and the old owner (risings of the people, a rival local court): no such system", double.NaN, FactSource.NotModelled);

        double receipts = pr.Provinces.Sum(pp => pp.Receipts);
        if (receipts <= 1e-6)
        {
            k.Verdict = ProspectVerdict.No;
            k.Binding = KeepLimit.NoCollector;
            pr.Fact(Q, "Nobody would collect for us: the land lies beyond our grip and no lord comes over", 0, FactSource.Rule);
        }
        else if (k.TargetSurvives && k.TargetMenAfter > k.TakerMen)
        {
            k.Verdict = ProspectVerdict.Doubtful;
            k.Binding = KeepLimit.Contested;
        }
        else k.Verdict = ProspectVerdict.Yes;
    }

    /// <summary>The share of a lord's take owed to the taker's crown under the taker's realm type and its default privileges.</summary>
    double ProspectOwed(int c)
    {
        var rt = RealmType(c);
        double owed = rt.OwedShare;
        foreach (var pid in rt.Privileges)
            if (Data.Privileges.TryGet(pid, out var pdef)) owed *= pdef.OwedFactor;
        return Math.Clamp(owed, 0, 1);
    }

    /// <summary>
    /// What a treaty cession of <paramref name="objective"/> does with province <paramref name="p"/> (SyncHoldings): its
    /// lord comes over if its seat is ceded and it did not turn against the taker (a rising or defection from it: then
    /// confiscated); otherwise the land becomes the taker's domain at <paramref name="takerDays"/> from the taker's seats.
    /// Returns the share of output reaching the taker's crown, the holder's grip, and whether the lord comes over.
    /// </summary>
    (double Share, double Grip, bool ComesOver, bool Crushed) ProspectSettle(int p, int c, ISet<int> objective, double takerDays, double owed, Character? governor)
    {
        var ps = State.Provinces[p];
        var taker = State.Countries[c];
        var l = ps.Holder >= 0 ? State.Realm.Lords[ps.Holder] : null;
        bool crushed = l != null && (RealmOf(l.Realm).RebelFrom == c || l.DefectedFrom == c);
        bool comes = l != null && l.Alive && objective.Contains(l.Seat) && !crushed;
        double factor = Math.Max(0, 1 + ProspectProvinceMod(p, c, ModKeys.TaxEfficiency));
        if (comes)
        {
            var house = HouseById(l!.House);
            double grip = ProspectGrip(p, ps.GripDays, house?.Culture ?? taker.PrimaryCulture, house?.Religion ?? taker.Religion, RealmType(c).Privileges, null);
            double lordTake = Math.Clamp(D.RentShare * grip * factor, 0, 1);
            return (lordTake * owed * l.Compliance, grip, true, crushed);
        }
        double g = ProspectGrip(p, takerDays, taker.PrimaryCulture, taker.Religion, null, governor);
        return (Math.Clamp((D.RentShare * DomainYield(c) * g + D.TaxShare * g) * factor, 0, 1), g, false, crushed);
    }

    /// <summary>
    /// Of <paramref name="candidates"/> (provinces of one realm), the one whose cession alone would bring the taker's
    /// crown the most a month after grip and the holders' shares (-1 if none brings anything). For the shadow log's sweep.
    /// </summary>
    public int ProspectBestProvince(int taker, IReadOnlyList<int> candidates)
    {
        ProspectSearch(CrownSeats(taker), RR.GripMaxDays, messenger: true, null);
        double owed = ProspectOwed(taker);
        var governor = Governor(taker);
        int best = -1; double bestV = 0;
        var one = new HashSet<int>();
        foreach (int p in candidates)
        {
            one.Clear(); one.Add(p);
            double v = ProvinceOutput(p) * ProspectSettle(p, taker, one, ProspectDistance(p), owed, governor).Share;
            if (v > bestV || (v == bestV && best >= 0 && p < best)) { bestV = v; best = p; }
        }
        return best;
    }

    /// <summary>
    /// A province modifier as if <paramref name="owner"/> held and controlled the province (terrain, buildings, the
    /// owner's country-wide modifiers, ruined creditors): <c>ProvinceMod</c> for another owner, without the capital,
    /// occupation and siege terms.
    /// </summary>
    double ProspectProvinceMod(int p, int owner, string key)
    {
        var sum = new ModSum(key, null);
        var terrain = TerrainOf(p);
        sum.Add(terrain.Name, terrain.Modifiers);
        foreach (var id in State.Provinces[p].Buildings)
            if (Data.Buildings.TryGet(id, out var bd)) sum.Add(bd.Name, bd.Modifiers);
        CountryModSources(owner, ref sum);
        FinanceProvinceMods(p, ref sum);
        return sum.Total;
    }

    /// <summary>
    /// Grip a holder would have (as <c>Grip</c> reckons it): distance from its seat, castles and courts, its privileges,
    /// the governor's governance (for a crown), and people of another culture or religion than the holder's.
    /// </summary>
    double ProspectGrip(int p, double days, int culture, int religion, IReadOnlyList<string>? privileges, Character? governor)
    {
        var r = RR;
        double g = GripFromDays(double.IsFinite(days) ? days : r.GripMaxDays);
        double mod = 0;
        foreach (var id in State.Provinces[p].Buildings)
            if (r.GripBuildings.TryGetValue(id, out var v)) mod += v;
        if (privileges != null)
            foreach (var pid in privileges)
                if (Data.Privileges.TryGet(pid, out var pdef)) mod += pdef.Grip;
        if (governor != null && r.GripGovernancePerPoint != 0)
            mod += (SkillOf(governor, Skill.Governance) - CR.Generation.SkillMean) * r.GripGovernancePerPoint;
        double total = 0, fc = 0, fr = 0;
        foreach (var gr in State.Provinces[p].Pops)
        {
            total += gr.Size;
            if (gr.Culture != culture) fc += gr.Size;
            if (gr.Religion != religion) fr += gr.Size;
        }
        if (total > 0) mod += fc / total * r.GripForeignCulture + fr / total * r.GripForeignReligion;
        return Math.Clamp(g * (1 + mod), 0, 1);
    }

    int ProspectMajorityCulture(int p)
    {
        int best = -1; double bestSize = -1;
        var pops = State.Provinces[p].Pops;
        foreach (var g in pops)
        {
            if (g.Culture < 0) continue;
            double s = 0;
            foreach (var h in pops) if (h.Culture == g.Culture) s += h.Size;
            if (s > bestSize || (s == bestSize && g.Culture < best)) { bestSize = s; best = g.Culture; }
        }
        return best;
    }

    // ------------------------------------------------------------------ the treasury and 3. is it worth it?

    /// <summary>
    /// Projects the crown's treasury month by month for ten years: its present income and expenses, plus the war
    /// (recruits, the extra regiments' upkeep, war garrisons, the lords' war rate of dues) until the forecast peace, then
    /// the land (receipts less garrisons, buildings and the shares of revenue the build spends on administration and on
    /// an establishment that follows revenue). Shortfalls are borrowed from willing lenders up to the AI's prudent limit;
    /// the month that is not enough, or a loan falls due that its lender will not renew and the treasury cannot repay, is
    /// the first failure (forced loans or arrears: <c>InFinancialStraits</c>, when the AI disbands and seeks peace).
    /// </summary>
    void ProspectMoneyAndWorth(ConquestProspect pr, bool territorial)
    {
        var t = pr.Take;
        var w = pr.Worth;
        int c = pr.Taker;
        var country = State.Countries[c];
        var rt = RealmType(c);
        const string Q = "worth";

        // The lords' war rate: raised without asking where the realm type needs no consent, else granted when the
        // lords' loyalty (weighted by their people, as recorded at their last reckoning) reaches consent_loyalty.
        t.WarRateNeedsConsent = rt.WarTaxConsent;
        t.Consent = ConsentScore(c);
        t.WarRateGranted = !rt.WarTaxConsent || t.Consent >= RR.ConsentLoyalty;
        double dues = 0;
        if (!RealmOf(c).WarRate && rt.OwedShare > 0)
            foreach (int id in LordsOf(c))
                foreach (int p in HoldingsOf(id))
                    dues += ProvinceOutput(p) * Split(p).Crown * (rt.WarOwedShare / rt.OwedShare - 1);
        t.WarRateDues = dues;
        if (LordsOf(c).Count > 0)
            pr.Fact("take", rt.WarTaxConsent
                    ? $"The lords {(t.WarRateGranted ? "would grant" : "would refuse")} the war rate of dues ({dues:F1} gold a month more): their loyalty {t.Consent:F0}, they grant it from {RR.ConsentLoyalty:F0}"
                    : $"The {rt.Name} crown raises the war rate of dues without consent ({dues:F1} gold a month more)",
                dues, FactSource.Own);

        double upkeep = D.RegimentUpkeep * Math.Max(0.1, 1 + CountryMod(c, ModKeys.ArmyMaintenance));
        if (ArmiesOn)
        {
            // Stage 2: recruits arrayed are paid in cash (Ai.Recruit), less the scutage the lords pay in; the forces to
            // come cost their pay a month, the lords' wages only for their term.
            w.Recruitment = t.ArrayMore / D.RegimentSize * D.RegimentCost - t.ScutageGold;
            double wages = t.LordsPaid ? t.LordsMen * SourceRate(Compositions.Retinue) / 1000 : 0;
            double paidShare = Math.Min(1, t.TermDays / Math.Max(1, t.PeaceDays));
            w.ExtraUpkeep = t.ForcesCost - wages * (1 - paidShare);
        }
        else
        {
            w.Recruitment = t.NewRegiments * D.RegimentCost;
            w.ExtraUpkeep = t.NewRegiments * upkeep;
        }
        w.WarGarrison = GarrisonCost(c) * Math.Max(0, D.GarrisonWarFactor - 1);
        w.WarMonths = Math.Max(1, Math.Ceiling(t.PeaceDays / 30));
        if (territorial)
        {
            w.PopulationValue = pr.Provinces.Sum(pp => pp.PopulationValue);
            w.GrossOutput = pr.Provinces.Sum(pp => pp.Output);
            w.ReceiptsNow = pr.Provinces.Sum(pp => pp.ReceiptsNow);
            w.Receipts = pr.Provinces.Sum(pp => pp.Receipts);
            double outLand = pr.Provinces.Where(pp => double.IsFinite(pp.LandInUse)).Sum(pp => pp.Output);
            if (outLand > 0) w.LandInUse = pr.Provinces.Where(pp => double.IsFinite(pp.LandInUse)).Sum(pp => pp.Output * pp.LandInUse) / outLand;
            w.Garrison = pr.Provinces.Sum(pp => pp.GarrisonedLevels) * D.GarrisonPerFortLevel;
            w.Buildings = pr.Provinces.Sum(pp => pp.Holding) - w.Garrison;
            w.AdminShare = D.AdministrationShare;
            w.EstablishmentShare = D.CourtShare + D.PatronageShare;
        }

        var best = BestOffer(c, voluntaryOnly: true);
        t.BorrowRate = Math.Min(D.MaxRate, (best?.Rate ?? D.MaxRate) + (AtWarAny(c) ? 0 : D.WarPremium));
        var noWar = ProspectTreasury(c, null, 0);
        var withRate = ProspectTreasury(c, pr, t.WarRateDues);
        var withoutRate = ProspectTreasury(c, pr, 0);
        var used = t.WarRateGranted ? withRate : withoutRate;
        t.FailureMonth = used.Fail;
        t.FailureCause = used.Cause;
        t.FailureMonthNoWarRate = withoutRate.Fail;
        t.NewDebt = used.DebtAtPeace;
        w.LordsPay = t.WarRateGranted ? t.WarRateDues : 0;
        // Net of what the crown's books would do anyway (interest on what it would borrow without the war).
        w.FirstYear = used.Year1 - noWar.Year1;
        w.FiveYears = used.Year5 - noWar.Year5;
        w.TenYears = used.Year10 - noWar.Year10;

        pr.Fact("take", $"Treasury {country.Treasury:F0}, income {country.LastIncome:F1} and expenses {country.LastExpenses:F1} a month, debt {TotalDebt(c):F0}; prudent credit {ProspectCredit(c):F0} at {t.BorrowRate:P0}",
            country.Treasury, FactSource.Own);
        string When(int m) => m < 0 ? $"not within {ProspectHorizonMonths / 12} years" : $"in month {m} ({new Date(State.Day + m * 30).ToShort()})";
        pr.Fact("take", $"The treasury fails {When(used.Fail)}{(used.Fail >= 0 ? $" ({used.Cause})" : "")}; without the war {When(noWar.Fail)}; the forecast peace is in month {w.WarMonths:F0}",
            used.Fail, FactSource.Own);
        pr.Fact("take", "Enemy occupation of our own land and the revenue it would cost: not forecast", double.NaN, FactSource.NotModelled);
        if (territorial)
        {
            pr.Fact(Q, $"Receipts {w.Receipts:F2} gold a month to our crown, from output {w.GrossOutput:F1} (the present AI values it at {w.PopulationValue:F0}, its people); {pr.Target switch { _ => CountryName(pr.Target) }}'s crown takes {w.ReceiptsNow:F2} now",
                w.Receipts, FactSource.TrueState);
            if (double.IsFinite(w.LandInUse))
                pr.Fact(Q, $"The land in use there: {w.LandInUse:P0} of the holdings of 1337 (arable by quality and pasture){(pr.Provinces.Any(pp => pp.Deserted > 0.005) ? $", {pr.Provinces.Where(pp => double.IsFinite(pp.Deserted)).Max(pp => pp.Deserted):P0} of the village sites deserted at most" : "")}: "
                           + "the output and the receipts are drawn from it; whether it grows back or shrinks after the transfer is not forecast (it is held where it is)",
                    w.LandInUse, FactSource.TrueState);
            pr.Fact(Q, $"Holding: garrisons {w.Garrison:F2} and the domain's buildings {w.Buildings:F2} a month; of the new revenue the build spends {w.AdminShare:P0} on administration at once and {w.EstablishmentShare:P0} on the court and annuities as the establishment follows it ({D.EstablishmentRiseMonths:F0} months)",
                w.Garrison + w.Buildings, FactSource.Rule);
            pr.Fact(Q, $"The campaign: {w.Recruitment:F0} for recruits{(ArmiesOn && t.ScutageGold > 0 ? $" (less {t.ScutageGold:F0} of scutage)" : "")}, {w.ExtraUpkeep:F2} a month for the {(ArmiesOn ? "forces to come" : "extra regiments")} and {w.WarGarrison:F2} for war garrisons over about {w.WarMonths:F0} months; borrowed by the peace {t.NewDebt:F0} at {t.BorrowRate:P0}",
                w.Recruitment + (w.ExtraUpkeep + w.WarGarrison) * w.WarMonths, FactSource.Rule);
            if (w.LordsPay > 0)
                pr.Fact(Q, $"The lords pay {w.LordsPay:F2} a month more in war-rate dues while the war lasts (their cost, the crown's income)", w.LordsPay, FactSource.Own);
            pr.Fact(Q, $"Net to the crown: first year {w.FirstYear:F0}, five years {w.FiveYears:F0}, ten years {w.TenYears:F0} (undiscounted; interest on new debt included, principal not repaid)",
                w.TenYears, FactSource.Rule);
            pr.Fact(Q, "Customs, tolls and trade from the land, plunder, land for followers, and strategic changes (routes, warning, denial): not counted", double.NaN, FactSource.NotModelled);
            pr.Fact(Q, "Harvest arrears and other terms other systems add to the split of the take: not applied", double.NaN, FactSource.NotModelled);
        }
    }

    /// <summary>One run of the treasury projection: the failure month and cause, the debt at the peace, the marginal net at 1, 5 and 10 years.</summary>
    readonly record struct ProspectBooks(int Fail, string Cause, double DebtAtPeace, double Year1, double Year5, double Year10);

    /// <summary>
    /// The crown's treasury, month by month for ten years, with the conquest of <paramref name="pr"/> (null: no war)
    /// and the lords' war rate worth <paramref name="warRateDues"/> a month during the war.
    /// </summary>
    ProspectBooks ProspectTreasury(int c, ConquestProspect? pr, double warRateDues)
    {
        var country = State.Countries[c];
        var w = pr?.Worth;
        double cash = country.Treasury;
        // When the treasury runs dry the crown borrows from any willing lender (EmergencyBorrow), not only within the
        // AI's prudent limit; when they are exhausted it takes forced loans.
        double credit = CreditAvailable(c, D.MaxRate);
        double rate = pr?.Take.BorrowRate ?? Math.Min(D.MaxRate, BestOffer(c, voluntaryOnly: true)?.Rate ?? D.MaxRate);
        double baseNet = country.LastIncome - country.LastExpenses;
        double reserve = Math.Max(0, country.LastExpenses);
        double warMonths = w?.WarMonths ?? 0;
        // Loans that fall due within the horizon and that their lenders would not renew.
        var due = new List<(int Month, double Principal)>();
        foreach (var l in country.Finance.Loans)
        {
            int m = Math.Max(1, (int)Math.Ceiling((l.Due - State.Day) / 30.0));
            if (m <= ProspectHorizonMonths && !LenderWillRenew(c, l)) due.Add((m, l.Principal));
        }
        double debt = 0, cum = 0, y1 = 0, y5 = 0, y10 = 0, debtAtPeace = 0;
        int fail = -1;
        string cause = "";
        for (int m = 1; m <= ProspectHorizonMonths; m++)
        {
            // The conquest's own flows (the worth is reckoned as if the land is taken on the forecast day of peace).
            double marginal = 0;
            if (w != null)
            {
                if (m == 1) marginal -= w.Recruitment;
                if (m <= warMonths) marginal += warRateDues - w.ExtraUpkeep - w.WarGarrison;
                else if (w.Receipts > 0)
                {
                    double since = m - warMonths;
                    double shares = w.AdminShare + w.EstablishmentShare * (1 - Math.Exp(-since / Math.Max(1, D.EstablishmentRiseMonths)));
                    marginal += w.Receipts * (1 - shares) - w.Garrison - w.Buildings;
                }
            }
            marginal -= debt * rate / 12;
            cum += marginal;
            if (m == 12) y1 = cum;
            if (m == 60) y5 = cum;
            if (m == 120) y10 = cum;
            cash += baseNet + marginal;
            foreach (var (dm, principal) in due)
            {
                if (dm != m) continue;
                if (cash - reserve >= principal) cash -= principal;
                else if (fail < 0) { fail = m; cause = $"a loan of {principal:F0} falls due and its lender will not renew it"; }
            }
            if (cash < 0)
            {
                double take = Math.Min(-cash, credit);
                credit -= take;
                debt += take;
                cash += take;
                if (cash < -1e-6)
                {
                    if (fail < 0) { fail = m; cause = "willing lenders are exhausted: forced loans"; }
                    debt += -cash;
                    cash = 0;
                }
            }
            if (m <= warMonths) debtAtPeace = debt;
        }
        return new ProspectBooks(fail, cause, debtAtPeace, y1, y5, y10);
    }

    void ProspectTakeVerdict(ConquestProspect pr)
    {
        var t = pr.Take;
        int peace = (int)pr.Worth.WarMonths;
        bool failsWith = t.FailureMonth >= 0 && t.FailureMonth <= peace;
        bool failsWithRate = !t.WarRateGranted && t.WarRateDues > 0 && t.FailureMonthNoWarRate >= 0 && t.FailureMonthNoWarRate <= peace
                             && !(ProspectWithRateFails(pr, peace));
        if (failsWith)
        {
            if (!t.WarRateGranted && failsWithRate) t.Limits.Add(TakeLimit.NoBacking);
            else t.Limits.Add(TakeLimit.NoMoney);
        }
        if (t.CampaignDays > t.SeasonDaysLeft) t.Limits.Add(TakeLimit.SecondSeason);
        // Every limit but a second season blocks the campaign; the first in the order checked binds.
        var order = new[] { TakeLimit.NoRoute, TakeLimit.TooFewMen, TakeLimit.TermEnds, TakeLimit.RouteCannotFeed, TakeLimit.Outmatched, TakeLimit.NoMoney, TakeLimit.NoBacking, TakeLimit.SecondSeason };
        t.Limits.Sort((a, b) => Array.IndexOf(order, a).CompareTo(Array.IndexOf(order, b)));
        t.Binding = t.Limits.Count > 0 ? t.Limits[0] : TakeLimit.None;
        bool marginal = t.ReliefMen > 0 && t.OperableMen < ProspectBattleRatio * t.ReliefMen;
        t.Verdict = t.Binding is TakeLimit.None ? (marginal ? ProspectVerdict.Doubtful : ProspectVerdict.Yes)
                  : t.Binding == TakeLimit.SecondSeason ? ProspectVerdict.Doubtful : ProspectVerdict.No;
        if (marginal && t.Binding is TakeLimit.None or TakeLimit.SecondSeason)
            pr.Fact("take", $"Our {t.OperableMen:N0} men against {t.ReliefMen:N0} that can come to the relief: the armies seek battle only at {ProspectBattleRatio}× (Ai.Operational)",
                t.OperableMen / Math.Max(1, t.ReliefMen), FactSource.Rule);
    }

    /// <summary>Whether the treasury would fail before the peace even with the war rate (so the lords' refusal is not the cause).</summary>
    bool ProspectWithRateFails(ConquestProspect pr, int peace)
    {
        var books = ProspectTreasury(pr.Taker, pr, pr.Take.WarRateDues);
        return books.Fail >= 0 && books.Fail <= peace;
    }

    void ProspectWorthVerdict(ConquestProspect pr)
    {
        var w = pr.Worth;
        if (w.TenYears <= 0) { w.Verdict = ProspectVerdict.No; w.Binding = WorthLimit.NeverPays; }
        else if (w.FirstYear < 0 && pr.Take.Limits.Contains(TakeLimit.NoMoney) | pr.Take.Limits.Contains(TakeLimit.NoBacking))
        { w.Verdict = ProspectVerdict.Doubtful; w.Binding = WorthLimit.FirstYearGap; }
        else w.Verdict = ProspectVerdict.Yes;
    }
}
