using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// The AI at sea (docs/design/sea.md, "AI"). Fleets are gathered only for a purpose and let go afterwards: to carry an
/// army across water when the enemy cannot be reached by land, to blockade a port our army besieges while ships keep
/// it fed, and to raid with hired galleys when outmatched on land. Expeditions sail only in the campaigning months;
/// armies are never left aboard (at peace or when the plan fails the fleet puts them ashore in a port of ours).
/// Realms without a port never use the sea. Everything goes through commands, as for the player.
/// </summary>
public sealed partial class Ai
{
    readonly HashSet<int> seaPlanned = new();

    /// <summary>Armies the AI's fleets are waiting for or carrying: the land AI leaves them alone.</summary>
    void MarkSeaArmies()
    {
        seaPlanned.Clear();
        if (!s.SeaOn) return;
        foreach (var f in St.Sea!.Fleets)
            if (!f.Removed && f.PlanArmy >= 0 && f.Plan is FleetPlan.Gather or FleetPlan.Sail or FleetPlan.Home) seaPlanned.Add(f.PlanArmy);
    }

    /// <summary>Monthly, with the rest of the strategy: release what is idle, then plan an expedition, a blockade or a raid.</summary>
    void SeaStrategy(Country c)
    {
        if (!s.SeaOn || s.IsPlayer(c.Id)) return;
        var wars = s.WarsOf(c.Id);
        foreach (var f in s.FleetsOf(c.Id).ToList())
        {
            if (f.Plan == FleetPlan.None && f.Embarked.Count == 0 && f.Landing < 0 && f.Stance != FleetStance.LaidUp)
                s.Execute(new ReleaseShipsCmd(c.Id, f.Id));
        }
        if (wars.Count == 0) return;
        T("ai.sea", () =>
        {
            PlanPatrol(c);
            PlanBlockade(c);
            PlanExpedition(c, wars);
            PlanRaid(c);
        });
    }

    /// <summary>Daily: moves each AI fleet's plan on a step.</summary>
    void DriveFleets()
    {
        if (!s.SeaOn || St.Sea!.Fleets.Count == 0) return;
        foreach (var f in St.Sea.Fleets.ToList())
        {
            if (f.Removed || s.IsPlayer(f.Owner) || !St.Countries[f.Owner].Alive) continue;
            switch (f.Plan)
            {
                case FleetPlan.Gather: DriveGather(f); break;
                case FleetPlan.Sail: DriveSail(f); break;
                case FleetPlan.Home: DriveHome(f); break;
                case FleetPlan.Blockade: DriveBlockade(f); break;
                case FleetPlan.Raid: DriveRaid(f); break;
                case FleetPlan.Patrol: DrivePatrol(f); break;
                default:
                    if (f.Embarked.Count > 0) GoHome(f);
                    break;
            }
        }
    }

    // ------------------------------------------------------------------ expeditions

    bool CampaigningMonth(int c)
    {
        int m = SailMonth(c);
        return m >= D.AiSailFirstMonth && m <= D.AiSailLastMonth;
    }

    /// <summary>The month as the sailing season reckons it for a realm: the calendar month, or with geo_season_by_place
    /// the season month at its capital (Geography.SeasonAt: six months on south of the equator).</summary>
    int SailMonth(int c)
    {
        int cap = D.GeoSeasonByPlace ? St.Countries[c].Capital : -1;
        return cap >= 0 ? s.SeasonAt(cap, St.Day).Month : s.Date.Month;
    }

    /// <summary>
    /// When no enemy can be reached by land from where our armies stand (or our own land across water is held by the
    /// enemy), carry our best army to the enemy coast that is most worth taking, mustering ships in the port nearest
    /// to it. One expedition at a time; the seamen's wages must fit the budget.
    /// </summary>
    /// <summary>
    /// Gold a month the AI will spend on seamen's wages for an expedition: a share of its income, and a sixth of its
    /// treasury (the 1346 fleet was paid from loans and war taxes as much as from the year's revenue).
    /// </summary>
    double SeaBudget(Country c) => D.AiFleetIncomeShare * Math.Max(1, c.LastIncome) + Math.Max(0, c.Treasury) / D.AiFleetTreasuryMonths;

    /// <summary>Men the realm could carry across water in one arrest: its free shipping, within the budget for seamen.</summary>
    double SeaLiftMen(Country c)
    {
        double wage = s.MarinerWage / D.TonsPerMariner;
        return Math.Min(s.RealmShipping(c.Id) * D.ArrestMaxShare, SeaBudget(c) / Math.Max(1e-9, wage)) / D.TonsPerSoldier;
    }

    void PlanExpedition(Country c, List<War> wars)
    {
        // Ships take one to two months to gather: plan early enough to sail within the campaigning months.
        if (!CampaigningMonth(c.Id) || SailMonth(c.Id) > D.AiSailLastMonth - 2) return;
        foreach (var f in s.FleetsOf(c.Id))
            if (f.Plan is FleetPlan.Gather or FleetPlan.Sail or FleetPlan.Home) return;
        int cid = c.Id;
        // Where our armies can march (within two months, by the access they have): from the capital and our armies.
        var reach = new HashSet<int>();
        var froms = new List<int>();
        if (c.Capital >= 0) froms.Add(c.Capital);
        foreach (var a in St.Armies)
            if (a.Owner == cid && a.Fleet == 0 && froms.Count < 4 && !froms.Contains(a.Location)) froms.Add(a.Location);
        foreach (int from in froms)
            foreach (int p in s.Search(cid, from, 60)) reach.Add(p);
        bool landWar = false;
        var cands = new List<(double Score, int P)>();
        foreach (var w in wars)
        {
            int side = Simulation.SideOf(w, cid);
            foreach (int e in side > 0 ? w.Defenders : w.Attackers)
            {
                foreach (int p in s.ProvincesOf(e))
                {
                    if (!s.CanBesiege(cid, p) && !s.CanEnter(cid, p)) continue;
                    if (reach.Contains(p)) { landWar = true; continue; }
                    if (!s.Map.Provinces[p].Coastal || s.Map.Provinces[p].Impassable) continue;
                    if (s.KnownRefusalAt(cid, p, KnownPurpose.Sail) != null) continue; // known world (KW1): a pilot of that coast
                    double v = s.ProvinceValue(p) * (w.AimProvinces.Contains(p) && side > 0 ? 3 : 1) / (1 + s.FortLevel(p));
                    cands.Add((v, p));
                }
            }
        }
        // Our own land out of reach held by the enemy is worth three times as much.
        foreach (int p in s.ProvincesOf(cid))
        {
            int ctl = St.Provinces[p].Controller;
            if (ctl == cid || ctl < 0 || !s.AtWar(cid, ctl) || !s.Map.Provinces[p].Coastal) continue;
            if (reach.Contains(p)) { landWar = true; continue; }
            cands.Add((3 * s.ProvinceValue(p), p));
        }
        if (cands.Count == 0) return;
        // With an enemy to fight by land, go by sea only for a war aim (half as eagerly).
        if (landWar)
        {
            cands.RemoveAll(x => !wars.Any(w => w.AimProvinces.Contains(x.P) && Simulation.SideOf(w, cid) > 0));
            if (cands.Count == 0 || !s.Rng.Chance(0.5)) return;
        }
        // No expedition while an enemy army stands on our ground within reach.
        foreach (var o in St.Armies)
            if (o.Fleet == 0 && s.AtWar(cid, o.Owner) && St.Provinces[o.Location].Owner == cid && reach.Contains(o.Location)) return;

        // The army: our biggest idle one at home.
        Army? army = null;
        foreach (var a in St.Armies)
        {
            if (a.Owner != cid || a.Fleet > 0 || a.Retreating || s.InBattle(a) || seaPlanned.Contains(a.Id)) continue;
            if (St.Provinces[a.Location].SiegeBy == cid) continue;
            if (army == null || a.Men > army.Men) army = a;
        }
        if (army == null || army.Men < D.MinSiegeMen) return;

        // The target and the muster: the best coast by value over days at sea from a port the army can reach.
        var reached = s.Search(cid, army.Location, 40);
        var ports = new List<(int P, double Days)>();
        foreach (int p in reached)
            if (s.IsPort(p) && St.Provinces[p].Owner == cid && St.Provinces[p].Controller == cid) ports.Add((p, s.Distance(p)));
        if (ports.Count == 0) return;
        // Men the realm's free shipping (and the budget for seamen) could carry at most.
        double wage = s.MarinerWage / D.TonsPerMariner; // gold a month per ton arrested
        double budget = SeaBudget(c);
        double liftMen = Math.Min(army.Men, SeaLiftMen(c));
        if (liftMen < D.MinSiegeMen) return;
        int bestT = -1, bestM = -1; double best = 0;
        foreach (var (v, t) in cands.OrderByDescending(x => x.Score).ThenBy(x => x.P).Take(8))
        {
            double enemy = s.EnemyMenAt(cid, t);
            foreach (int q in s.Map.Provinces[t].Neighbors) if (!s.Map.Provinces[q].Sea) enemy += 0.5 * s.EnemyMenAt(cid, q);
            if (liftMen < 1.3 * enemy) continue;
            foreach (var (m, landDays) in ports)
            {
                double sea = s.SeaDaysBetween(m, t);
                if (double.IsPositiveInfinity(sea) || sea > 3 * D.SeaNeighbourDays) continue;
                double score = v / (1 + (landDays + sea) / 10);
                if (score > best) { best = score; bestT = t; bestM = m; }
            }
        }
        if (bestT < 0) return;

        // Ships: enough for the army with a margin, within what the ports hold and what the treasury can pay.
        double canTons = s.ArrestableTons(cid, bestM);
        double maxTons = Math.Min(canTons, budget / Math.Max(1e-9, wage));
        double needTons = army.Men * D.TonsPerSoldier * D.AiArrestMargin;
        if (maxTons < needTons && maxTons >= army.Men * D.TonsPerSoldier) needTons = maxTons; // no margin to spare
        else if (maxTons < needTons)
        {
            // Send what can be carried: split off the rest of the army (it stays at home).
            int fit = (int)Math.Floor(maxTons / D.TonsPerSoldier / D.RegimentSize);
            if (fit * D.RegimentSize < D.MinSiegeMen || fit < 1 || fit >= army.Regiments) return;
            if (!s.Execute(new SplitArmyCmd(cid, army.Id, army.Regiments - fit)).Ok) return;
            needTons = Math.Min(maxTons, army.Men * D.TonsPerSoldier * D.AiArrestMargin);
        }
        if (c.Treasury < 3 * needTons * wage) return;
        if (!s.Execute(new ArrestShipsCmd(cid, bestM, needTons)).Ok) return;
        var fleet = s.FleetsOf(cid).Where(f => f.Port == bestM && f.Plan == FleetPlan.None && f.Stance == FleetStance.Transport)
                     .OrderByDescending(f => f.Id).FirstOrDefault();
        if (fleet == null) return;
        fleet.Plan = FleetPlan.Gather;
        fleet.PlanArmy = army.Id;
        fleet.PlanPort = bestM;
        fleet.PlanTarget = bestT;
        fleet.PlanDay = St.Day;
        seaPlanned.Add(army.Id);
        if (army.Location != bestM) s.Execute(new MoveArmyCmd(cid, army.Id, bestM));
    }

    /// <summary>The ships are coming in and the army marching to the port: embark when there is room; give up late in the year.</summary>
    void DriveGather(Fleet f)
    {
        var army = s.FindArmy(f.PlanArmy);
        int c = f.Owner;
        bool war = TargetStillWanted(f);
        bool late = SailMonth(c) > D.AiSailLastMonth + 1 || St.Day - f.PlanDay > 180;
        if (army == null || army.Removed || !war || late) { EndPlan(f); return; }
        if (army.Fleet > 0) { f.Plan = FleetPlan.Sail; return; }
        if (army.Location != f.PlanPort)
        {
            if (army.Path.Count == 0 && !army.Retreating && !s.InBattle(army) && !s.Execute(new MoveArmyCmd(c, army.Id, f.PlanPort)).Ok) EndPlan(f);
            return;
        }
        if (f.Port != f.PlanPort || St.Day < f.BusyUntil) return;
        double room = s.FleetCapacity(f);
        bool allIn = f.Lots.All(l => l.Arrives <= St.Day);
        if (army.Men > room + 1)
        {
            if (!allIn) return;
            // Fewer ships came than were asked for: leave behind what does not fit.
            int fit = (int)Math.Floor(room / D.RegimentSize);
            if (fit * D.RegimentSize < D.MinSiegeMen || fit < 1) { EndPlan(f); return; }
            if (fit < army.Regiments && !s.Execute(new SplitArmyCmd(c, army.Id, army.Regiments - fit)).Ok) { EndPlan(f); return; }
            if (army.Men > room + 1) return;
        }
        if (s.Execute(new EmbarkCmd(c, f.Id, army.Id)).Ok) f.Plan = FleetPlan.Sail;
    }

    /// <summary>Aboard: sail for the target once loaded; on arrival land there, or on a quieter shore of the same sea.</summary>
    void DriveSail(Fleet f)
    {
        var army = s.FindArmy(f.PlanArmy);
        int c = f.Owner;
        if (army == null || army.Removed || army.Fleet != f.Id)
        {
            // Landed (or lost): let the ships go.
            if (f.Embarked.Count == 0 && f.Landing < 0) EndPlan(f);
            return;
        }
        if (f.Landing >= 0 || St.Day < f.BusyUntil) return;
        if (!TargetStillWanted(f)) { GoHome(f); return; }
        int t = f.PlanTarget;
        if (f.Path.Count > 0 || (f.DestPort >= 0 && f.Port != f.DestPort)) return;
        if (!s.FleetTouches(f, t))
        {
            if (!s.Execute(new MoveFleetCmd(c, f.Id, t)).Ok) GoHome(f);
            return;
        }
        int land = LandingPlace(f, army, t);
        if (land < 0 || !s.Execute(new DisembarkCmd(c, f.Id, land)).Ok) GoHome(f);
    }

    /// <summary>Where to put the army ashore off the target: the target unless it is held in strength, else a weaker shore on the same sea.</summary>
    int LandingPlace(Fleet f, Army army, int t)
    {
        int c = f.Owner;
        double Opp(int p) => s.EnemyMenAt(c, p);
        if (s.CanEnter(c, t) && Opp(t) < 0.7 * army.Men) return t;
        int best = -1; double bestOpp = double.MaxValue;
        foreach (int z in s.CoastZones(t))
        {
            if (z != f.Location) continue;
            foreach (int p in s.ZoneCoast(z))
            {
                if (!s.CanEnter(c, p) || s.Map.Provinces[p].Impassable) continue;
                double o = Opp(p);
                if (o < bestOpp || (o == bestOpp && p < best)) { bestOpp = o; best = p; }
            }
        }
        return best >= 0 && bestOpp < 0.7 * army.Men ? best : -1;
    }

    /// <summary>The expedition's target is still an enemy's (or ours, held by an enemy) and we are at war.</summary>
    bool TargetStillWanted(Fleet f)
    {
        int t = f.PlanTarget;
        if (t < 0 || s.WarsOf(f.Owner).Count == 0) return false;
        var ps = St.Provinces[t];
        return s.IsHostileTo(f.Owner, t) || (ps.Controller >= 0 && s.AtWar(f.Owner, ps.Controller));
    }

    /// <summary>Takes the soldiers aboard back to the nearest port of ours and puts them ashore there.</summary>
    void GoHome(Fleet f)
    {
        int c = f.Owner;
        int home = HomePort(f);
        f.Plan = FleetPlan.Home;
        f.PlanPort = home;
        if (home < 0) return;
        if (!s.FleetTouches(f, home)) s.Execute(new MoveFleetCmd(c, f.Id, home));
    }

    int HomePort(Fleet f)
    {
        int c = f.Owner, best = -1;
        double bestDays = double.PositiveInfinity;
        if (f.PlanPort >= 0 && St.Provinces[f.PlanPort].Controller == c) return f.PlanPort;
        foreach (int p in s.ProvincesOf(c))
        {
            if (!s.IsPort(p) || St.Provinces[p].Controller != c) continue;
            double d = s.SeaDaysBetween(f.Location, p);
            if (d < bestDays) { bestDays = d; best = p; }
        }
        return best;
    }

    void DriveHome(Fleet f)
    {
        int c = f.Owner;
        if (f.Landing >= 0 || St.Day < f.BusyUntil) return;
        if (f.Embarked.Count == 0) { EndPlan(f); return; }
        int home = f.PlanPort;
        if (home < 0 || St.Provinces[home].Controller != c) { home = HomePort(f); f.PlanPort = home; }
        if (home < 0) return; // nowhere to go: stay at sea (the stranded rule takes the army home at peace)
        if (f.Path.Count > 0 || (f.DestPort >= 0 && f.Port != f.DestPort)) return;
        if (!s.FleetTouches(f, home)) { s.Execute(new MoveFleetCmd(c, f.Id, home)); return; }
        s.Execute(new DisembarkCmd(c, f.Id, home));
    }

    /// <summary>The plan is over: the ships go home (an army still aboard is first landed).</summary>
    void EndPlan(Fleet f)
    {
        if (f.Embarked.Count > 0) { GoHome(f); return; }
        if (f.Landing >= 0) return;
        f.Plan = FleetPlan.None;
        f.PlanArmy = -1;
        s.Execute(new ReleaseShipsCmd(f.Owner, f.Id));
    }

    // ------------------------------------------------------------------ blockade

    /// <summary>Our army besieges an enemy port that ships keep fed: arrest a squadron nearby to close it.</summary>
    void PlanBlockade(Country c)
    {
        int cid = c.Id;
        if (s.FleetsOf(cid).Any(f => f.Plan == FleetPlan.Blockade)) return;
        foreach (int p in s.SiegesBy(cid))
        {
            // Only once the garrison's own stores would be running low: then the ships are what keeps it.
            if (!s.IsPort(p) || St.Day - St.Provinces[p].SiegeStartDay < 0.5 * s.SiegeStoreDays(p) || !s.SeaResupply(p)) continue;
            // The nearest port of ours within a few days' sail.
            int best = -1; double bestDays = 4;
            foreach (int q in s.ProvincesOf(cid))
            {
                if (!s.IsPort(q) || St.Provinces[q].Controller != cid) continue;
                double d = s.SeaDaysBetween(q, p);
                if (d < bestDays) { bestDays = d; best = q; }
            }
            if (best < 0) continue;
            double tons = Math.Min(s.ArrestableTons(cid, best), D.AiBlockadeTons);
            double monthly = tons * (1 / D.TonsPerMariner + D.ArmedMarinesPerTon) * s.MarinerWage;
            if (tons < D.AiBlockadeTons * 0.4 || monthly > 0.3 * D.AiFleetIncomeShare * Math.Max(1, c.LastIncome)) continue;
            if (!s.Execute(new ArrestShipsCmd(cid, best, tons, Armed: true)).Ok) return;
            var fleet = s.FleetsOf(cid).Where(f => f.Port == best && f.Plan == FleetPlan.None).OrderByDescending(f => f.Id).FirstOrDefault();
            if (fleet == null) return;
            fleet.Plan = FleetPlan.Blockade;
            fleet.PlanTarget = p;
            fleet.PlanPort = best;
            fleet.PlanDay = St.Day;
            return;
        }
    }

    void DriveBlockade(Fleet f)
    {
        int c = f.Owner, p = f.PlanTarget;
        var ps = St.Provinces[p];
        bool still = ps.SiegeBy == c || (ps.Controller >= 0 && s.AtWar(c, ps.Controller) && St.Day - f.PlanDay < 90);
        if (!still || St.Day - f.PlanDay > 365) { EndPlan(f); return; }
        if (St.Day < f.BusyUntil || f.Lots.Any(l => l.Arrives > St.Day)) return;
        if (f.Stance != FleetStance.Blockade && !s.Execute(new SetFleetStanceCmd(c, f.Id, FleetStance.Blockade, p)).Ok) { EndPlan(f); return; }
        if (f.Path.Count == 0 && (!s.FleetTouches(f, p) || f.Port >= 0))
        {
            var zones = s.CoastZones(p);
            if (zones.Count > 0) s.Execute(new MoveFleetCmd(c, f.Id, zones[0]));
        }
    }

    // ------------------------------------------------------------------ patrols

    /// <summary>An enemy fleet blockades, raids or carries troops within a few days of our ports: arrest armed ships to fight it.</summary>
    void PlanPatrol(Country c)
    {
        int cid = c.Id;
        if (s.FleetsOf(cid).Any(f => f.Plan == FleetPlan.Patrol)) return;
        if (!CampaigningMonth(cid)) return;
        Fleet? threat = null; int port = -1; double bestDays = D.AiPatrolDays;
        foreach (var e in St.Sea!.Fleets)
        {
            if (e.Removed || !s.AtWar(cid, e.Owner) || e.Stance == FleetStance.LaidUp) continue;
            // A fleet out to blockade or raid, one with troops aboard, or a great fleet gathering in port (the French
            // knew of the English musters for months, and met them at Sluys). Patrols guarding their own coast are no
            // threat to answer, or each side's patrol would call out the other's.
            bool menace = e.Stance is FleetStance.Blockade or FleetStance.Raid || e.Embarked.Count > 0
                          || (e.Stance == FleetStance.Transport && e.Plan != FleetPlan.Patrol && s.FleetTons(e, all: true) >= D.AiSeaWarMinTons);
            if (!menace) continue;
            foreach (int p in s.ProvincesOf(cid))
            {
                if (!s.IsPort(p) || St.Provinces[p].Controller != cid) continue;
                double d = s.SeaDaysBetween(p, e.Location);
                if (d < bestDays || (d == bestDays && threat != null && e.Id < threat.Id)) { bestDays = d; threat = e; port = p; }
            }
        }
        if (threat == null) return;
        double perTon = (D.ArmedMarinesPerTon + D.MarinerFight / D.TonsPerMariner) * (s.Data.Ships.Count > 0 ? s.Data.Ships[0].Fight : 1);
        // Strength against what the enemy has asked for (its ships still on their way count), within what we can raise.
        double theirs = Math.Max(s.FleetStrength(threat), s.FleetTons(threat, all: true) * D.MarinerFight / D.TonsPerMariner);
        double tons = D.AiPatrolRatio * theirs / Math.Max(0.01, perTon);
        double can = s.ArrestableTons(cid, port);
        tons = Math.Min(tons, can);
        if (tons * perTon < D.MinCommand) return;
        double monthly = tons * (1 / D.TonsPerMariner + D.ArmedMarinesPerTon) * s.MarinerWage;
        if (monthly > D.AiFleetIncomeShare * Math.Max(1, c.LastIncome) || c.Treasury < 2 * monthly) return;
        if (!s.Execute(new ArrestShipsCmd(cid, port, tons, Armed: true)).Ok) return;
        var fleet = s.FleetsOf(cid).Where(f => f.Port == port && f.Plan == FleetPlan.None).OrderByDescending(f => f.Id).FirstOrDefault();
        if (fleet == null) return;
        fleet.Plan = FleetPlan.Patrol;
        // Against a fleet at sea, where it was seen; against one gathering in its port, our own coast's zone nearest it.
        fleet.PlanTarget = threat.Port < 0 ? threat.Location
            : s.CoastZones(port).OrderBy(z => s.SeaDaysBetween(z, threat.Location)).ThenBy(z => z).FirstOrDefault(threat.Location);
        fleet.PlanPort = port;
        fleet.PlanDay = St.Day;
    }

    /// <summary>Once the ships are in, cruise where the enemy was seen, seeking battle; go home after three months or at peace.</summary>
    void DrivePatrol(Fleet f)
    {
        int c = f.Owner;
        if (s.WarsOf(c).Count == 0 || St.Day - f.PlanDay > 150) { EndPlan(f); return; }
        if (St.Day < f.BusyUntil || f.Lots.Any(l => l.Arrives > St.Day)) return;
        if (f.Stance != FleetStance.Patrol) s.Execute(new SetFleetStanceCmd(c, f.Id, FleetStance.Patrol));
        if (f.Path.Count > 0) return;
        // Follow the nearest enemy fleet at sea within reach, else hold the zone where it was seen (or off our coast).
        int goal = f.PlanTarget;
        double best = 2 * D.AiPatrolDays;
        foreach (var e in St.Sea!.Fleets)
        {
            if (e.Removed || e.Port >= 0 || !s.AtWar(c, e.Owner)) continue;
            double d = s.SeaDaysBetween(f.Location, e.Location);
            if (d < best) { best = d; goal = e.Location; }
        }
        if (goal >= 0 && (goal != f.Location || f.Port >= 0)) s.Execute(new MoveFleetCmd(c, f.Id, goal));
    }

    // ------------------------------------------------------------------ raids

    /// <summary>Outmatched at war with galleys for hire and gold to pay them: raid the enemy's coast nearest our ports.</summary>
    void PlanRaid(Country c)
    {
        int cid = c.Id;
        var wars = s.WarsOf(cid);
        if (s.FleetsOf(cid).Any(f => f.Plan == FleetPlan.Raid)) return;
        if (!CampaigningMonth(cid)) return;
        // The side outmatched on land raids whenever it can; others now and then (Morley burned Boulogne in 1340).
        if (!Outmatched(cid, wars) && !s.Rng.Chance(D.AiRaidChance)) return;
        int muster = -1;
        foreach (int p in s.ProvincesOf(cid))
            if (s.IsPort(p) && St.Provinces[p].Controller == cid && (muster < 0 || s.ShippingAvailable(p) > s.ShippingAvailable(muster))) muster = p;
        if (muster < 0) return;
        // A target within a week's sail.
        int target = -1; double bestV = 0;
        foreach (var w in wars)
        {
            int side = Simulation.SideOf(w, cid);
            foreach (int e in side > 0 ? w.Defenders : w.Attackers)
            {
                foreach (int p in s.FacingCoast(e, cid, 4))
                {
                    if (St.Day - LastRaided(p) < 90) continue;
                    if (s.KnownRefusalAt(cid, p, KnownPurpose.Sail) != null) continue; // known world (KW1): a pilot of that coast
                    double v = s.ProvinceValue(p) / (1 + s.SeaDaysBetween(muster, p));
                    if (v > bestV && s.SeaDaysBetween(muster, p) <= 7) { bestV = v; target = p; }
                }
            }
        }
        if (target < 0) return;
        GalleyOffer? offer = null;
        foreach (var o in St.Sea!.Offers)
        {
            if (o.HiredBy >= 0 || s.CannotHire(cid, o.Id, muster) != null) continue;
            if (o.Galleys * o.Monthly > 0.5 * D.AiFleetIncomeShare * Math.Max(1, c.LastIncome)) continue;
            if (offer == null || s.SeaDaysBetween(o.Port, muster) < s.SeaDaysBetween(offer.Port, muster)) offer = o;
        }
        Fleet? fleet = null;
        if (offer != null && s.Execute(new HireGalleysCmd(cid, offer.Id, muster)).Ok)
            fleet = s.FleetsOf(cid).Where(f => f.Plan == FleetPlan.None && f.Lots.Any(l => l.Offer == offer.Id)).FirstOrDefault();
        else
        {
            // No galleys to be had: armed ships of our own ports.
            double tons = Math.Min(D.AiRaidTons, s.ArrestableTons(cid, muster));
            double monthly = tons * (1 / D.TonsPerMariner + D.ArmedMarinesPerTon) * s.MarinerWage;
            if (tons < 0.5 * D.AiRaidTons || monthly > 0.5 * D.AiFleetIncomeShare * Math.Max(1, c.LastIncome) || c.Treasury < 3 * monthly) return;
            if (!s.Execute(new ArrestShipsCmd(cid, muster, tons, Armed: true)).Ok) return;
            fleet = s.FleetsOf(cid).Where(f => f.Plan == FleetPlan.None).OrderByDescending(f => f.Id).FirstOrDefault();
        }
        if (fleet == null) return;
        fleet.Plan = FleetPlan.Raid;
        fleet.PlanTarget = target;
        fleet.PlanPort = muster;
        fleet.PlanDay = St.Day;
    }

    void DriveRaid(Fleet f)
    {
        int c = f.Owner;
        if (s.WarsOf(c).Count == 0 || St.Day - f.PlanDay > 120 || SailMonth(c) > D.AiSailLastMonth + 1) { EndPlan(f); return; }
        if (f.Stance == FleetStance.Raid && f.Target >= 0) return; // raiding now
        if (f.Path.Count > 0 || (f.DestPort >= 0 && f.Port != f.DestPort)) return;
        if (St.Day < f.BusyUntil || f.Lots.Any(l => l.Arrives > St.Day)) return; // the ships are still coming in
        int t = f.PlanTarget;
        if (t < 0 || !s.IsHostileTo(c, t))
        {
            // The last raid is over: pick the next coast, or go home.
            t = -1;
            foreach (var w in s.WarsOf(c))
                foreach (int e in Simulation.SideOf(w, c) > 0 ? w.Defenders : w.Attackers)
                    foreach (int p in s.FacingCoast(e, c, 3))
                        if (t < 0 && s.IsHostileTo(c, p) && St.Day - LastRaided(p) > 90 && s.KnownRefusalAt(c, p, KnownPurpose.Sail) == null) t = p;
            if (t < 0) { EndPlan(f); return; }
            f.PlanTarget = t;
        }
        if (!s.FleetTouches(f, t) || f.Port >= 0)
        {
            var zones = s.CoastZones(t);
            if (zones.Count == 0) { EndPlan(f); return; }
            if (f.Location != zones[0] || f.Port >= 0) s.Execute(new MoveFleetCmd(c, f.Id, zones[0]));
            return;
        }
        if (St.Day - LastRaided(t) < 90) { f.PlanTarget = -1; return; }
        s.Execute(new SetFleetStanceCmd(c, f.Id, FleetStance.Raid, t));
    }

    int LastRaided(int p) => s.LastRaided(p);
}
