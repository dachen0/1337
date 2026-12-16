using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Utility-based AI. Strategic decisions (war, peace, budget) run about once a month per country,
/// spread over the days so no single day is heavy. Army orders run every few days.
/// It only acts through <see cref="Simulation.Execute"/>, exactly like the player.
/// </summary>
public sealed partial class Ai
{
    readonly Simulation s;

    public Ai(Simulation sim) { s = sim; }

    GameState St => s.State;
    Defines D => s.D;

    public void DailyUpdate()
    {
        int day = St.Day;
        foreach (var c in St.Countries)
        {
            if (!c.Alive || s.IsPlayer(c.Id)) continue;
            if ((day + c.Id * 7) % 30 == 0) Strategic(c);
        }
        foreach (var a in St.Armies.ToArray())
        {
            if (a.Removed || s.IsPlayer(a.Owner) || a.Retreating || s.InBattle(a)) continue;
            bool idle = a.Path.Count == 0;
            if ((idle && (day + a.Id) % 3 == 0) || (day + a.Id) % 10 == 0) Operational(a);
        }
    }

    // ------------------------------------------------------------------ strategy

    void Strategic(Country c)
    {
        foreach (var w in s.WarsOf(c.Id)) HandlePeace(c, w);
        if (!c.Alive) return;
        Famine(c);
        s.AiFinance(c);
        Build(c);
        s.AiConsiderQuarantine(c.Id);
        s.AiConsiderTrade(c.Id); // markets: duties, staples, embargoes (MarketsPolicy.cs)
        Recruit(c);
        ConsiderWar(c);
    }

    public double Power(int c)
    {
        double p = 0;
        foreach (var a in St.Armies)
            if (a.Owner == c) p += a.Men * (0.5 + 0.5 * Math.Min(1, a.Morale / Math.Max(0.1, s.MaxMorale(a))));
        return p + St.Countries[c].Manpower * 0.5;
    }

    void ConsiderWar(Country c)
    {
        if (s.WarsOf(c.Id).Count > 0 || s.InFinancialStraits(c.Id)) return;
        if (St.Day - c.LastPeaceDay < D.AiWarCooldownMonths * 30) return;
        if (St.Day - Date.Parse(s.Data.Scenario.StartDate).Days < D.AiGraceMonths * 30) return;
        if (!s.Rng.Chance(D.AiWarChance * c.Aggressiveness)) return;

        double mine = Power(c.Id);
        int best = -1; double bestScore = 0;
        foreach (int n in s.NeighborCountries(c.Id))
        {
            if (s.CannotDeclareWar(c.Id, n) != null) continue;
            double theirs = Power(n) / (1 + 0.5 * s.WarsOf(n).Count);
            double ratio = mine / Math.Max(500, theirs);
            if (ratio < D.AiWarRatio / c.Aggressiveness) continue;
            double score = ratio * Math.Sqrt(s.CountryValue(n));
            if (score > bestScore) { bestScore = score; best = n; }
        }
        if (best >= 0) s.Execute(new DeclareWarCmd(c.Id, best));
    }

    void HandlePeace(Country c, War w)
    {
        int enemy = Simulation.Enemy(w, c.Id);
        int lastOffer = w.Attacker == c.Id ? w.LastOfferAttacker : w.LastOfferDefender;
        if (St.Day - lastOffer < D.AiPeaceCooldownDays) return;
        double ws = s.WarScore(w, c.Id);
        double months = (St.Day - w.StartDay) / 30.0;
        bool enemyIsPlayer = s.IsPlayer(enemy);

        if (ws >= 20 || (ws >= 8 && months >= 18))
        {
            // Winning: take what the war score allows, starting with occupied land next to ours.
            double budget = ws + (enemyIsPlayer ? 0 : s.Willingness(enemy, w));
            var demand = new List<int>();
            var candidates = s.ProvincesOf(enemy)
                .OrderByDescending(p => St.Provinces[p].Controller == c.Id)
                .ThenByDescending(p => s.Map.Provinces[p].Neighbors.Any(n => St.Provinces[n].Owner == c.Id))
                .ThenByDescending(s.ProvinceValue)
                .ToList();
            double cost = 0;
            foreach (int p in candidates)
            {
                demand.Add(p);
                double next = s.PeaceCost(w, c.Id, demand, 0);
                if (next > budget) { demand.RemoveAt(demand.Count - 1); continue; }
                cost = next;
            }
            double gold = 0;
            double treasury = Math.Max(0, St.Countries[enemy].Treasury);
            if (budget - cost > 3 && treasury > 1)
            {
                double perPoint = Math.Max(1, St.Countries[enemy].LastIncome) * D.PeaceGoldMonths / 100;
                gold = Math.Floor(Math.Min(treasury, (budget - cost) * perPoint));
            }
            if (demand.Count > 0 || gold > 0)
                s.Execute(new OfferPeaceCmd(c.Id, w.Id, c.Id, demand.ToArray(), gold));
            else if (months >= 36)
                s.Execute(new OfferPeaceCmd(c.Id, w.Id, c.Id, Array.Empty<int>(), 0));
            return;
        }

        if (enemyIsPlayer && (ws <= -25 || (ws <= -10 && months >= 24)))
        {
            // Losing to the player: offer the land they already hold.
            var give = new List<int>();
            foreach (int p in s.ProvincesOf(c.Id).Where(p => St.Provinces[p].Controller == enemy).OrderBy(s.ProvinceValue))
            {
                give.Add(p);
                if (s.PeaceCost(w, enemy, give, 0) > -ws) { give.RemoveAt(give.Count - 1); break; }
            }
            if (give.Count == s.ProvincesOf(c.Id).Count) give.RemoveAt(give.Count - 1);
            s.Execute(new OfferPeaceCmd(c.Id, w.Id, enemy, give.ToArray(), 0));
            return;
        }

        if (months >= 48 && Math.Abs(ws) < 15)
            s.Execute(new OfferPeaceCmd(c.Id, w.Id, c.Id, Array.Empty<int>(), 0));
    }

    void Build(Country c)
    {
        bool atWar = s.AtWarAny(c.Id);
        double reserve = 20 + Math.Max(0, c.LastIncome) * (atWar ? 8 : 3);
        if (c.Treasury < reserve || !s.Rng.Chance(Math.Min(1, 0.6 * c.Builder))) return;
        // Richer countries start several projects at once instead of hoarding gold.
        int projects = 1 + (int)Math.Min(4, (c.Treasury - reserve) / 150);
        // Score every option once; a project only rules out its own province and spends gold.
        var options = new List<(double Score, int P, BuildingDef B)>();
        foreach (int p in s.ProvincesOf(c.Id))
        {
            double revenue = double.NaN, room = 0;
            foreach (var b in s.Data.Buildings.All)
            {
                if (s.CannotBuild(c.Id, p, b, checkMoney: false) != null) continue;
                double cost = s.BuildCost(c.Id, b);
                if (c.Treasury - cost < reserve * 0.5) continue;
                if (double.IsNaN(revenue))
                {
                    revenue = s.CrownRevenue(p);
                    var jobs = s.Jobs(p);
                    // More people are only worth much where there is work for them.
                    room = Math.Clamp(jobs.Vacant / Math.Max(0.1, s.TotalPop(p)) * 5, 0.1, 1.0);
                }
                double score = BuildingValue(c, p, b, revenue, room) / cost;
                if (score > 0.0005) options.Add((score, p, b));
            }
        }
        for (int i = 0; i < projects; i++)
        {
            int best = -1;
            for (int k = 0; k < options.Count; k++)
            {
                var (score, p, b) = options[k];
                if (best >= 0 && score <= options[best].Score) continue;
                if (s.CannotBuild(c.Id, p, b) != null || c.Treasury - s.BuildCost(c.Id, b) < reserve * 0.5) continue;
                best = k;
            }
            if (best < 0) return;
            s.Execute(new BuildCmd(c.Id, options[best].P, options[best].B.Id));
        }
    }

    /// <summary>
    /// Grain policies (Harvest.cs): ban exports while a tenth of our people are in famine and lift the ban once none
    /// are; buy grain from abroad for the hungriest province when there is gold to spare.
    /// </summary>
    void Famine(Country c)
    {
        double pop = 0, hungry = 0;
        int worst = -1; double worstHunger = 0;
        foreach (int p in s.ProvincesOf(c.Id))
        {
            double n = s.TotalPop(p);
            pop += n;
            double h = St.Provinces[p].Hunger;
            if (h < D.FamineThreshold) continue;
            hungry += n;
            if (h > worstHunger && St.Provinces[p].Controller == c.Id) { worstHunger = h; worst = p; }
        }
        double share = pop > 0 ? hungry / pop : 0;
        if (!c.GrainExportBan && share >= 0.1) s.Execute(new SetGrainPolicyCmd(c.Id, GrainPolicy.ExportBan, true));
        else if (c.GrainExportBan && share == 0) s.Execute(new SetGrainPolicyCmd(c.Id, GrainPolicy.ExportBan, false));
        if (worst < 0) return;
        double reserve = 20 + Math.Max(0, c.LastIncome) * (s.AtWarAny(c.Id) ? 8 : 3);
        double spare = c.Treasury - reserve;
        double cost = s.GrainImportCost(worst);
        double rations = Math.Min(s.FoodShortfall(worst), spare * 0.5 / cost);
        if (rations * 1000 >= 100) s.Execute(new BuyGrainCmd(c.Id, worst, rations));
    }

    /// <summary>
    /// Rough monthly gold value of a building in a province: the change in crown revenue from its jobs (filled by the
    /// workers there now) and its tax and production modifiers, minus upkeep, plus guesses for indirect effects.
    /// A building nobody can staff is worth only its indirect effects.
    /// </summary>
    double BuildingValue(Country c, int p, BuildingDef b, double revenue, double room)
    {
        double v = -b.Upkeep;
        if (b.Jobs.Count > 0 || b.Modifiers.ContainsKey(ModKeys.TaxEfficiency) || b.Modifiers.ContainsKey(ModKeys.ProductionEfficiency))
            v += s.ExpectedEffect(p, b).RevenueChange;
        if (b.FoodStorage > 0 || b.FoodSpoilage < 0)
        {
            // Stores matter where harvests swing and the province cannot feed itself: a rough guess at avoided arrears and deaths.
            var ps = St.Provinces[p];
            double need = s.FoodNeed(p);
            double deficit = need > 0 ? Math.Clamp(1 - ps.NormalHarvest / need, 0, 1) : 0;
            v += revenue * (b.FoodStorage - 0.05 * b.FoodSpoilage) * (s.YieldVariability(p) + deficit + ps.Hunger);
        }
        foreach (var (key, amount) in b.Modifiers)
        {
            v += key switch
            {
                ModKeys.Manpower => s.ManpowerOf(p) * amount * (c.Manpower < c.MaxManpower * 0.5 ? 0.0008 : 0.0003),
                ModKeys.PopGrowth => revenue * amount * 20 * room,
                ModKeys.PopCapacity => revenue * amount * 0.4 * room,
                ModKeys.Satisfaction => revenue * amount * 0.8,
                ModKeys.Conversion or ModKeys.Assimilation => revenue * amount * 5 * ForeignShare(c, p),
                ModKeys.FortLevel => IsBorder(c.Id, p) ? 0.15 * amount * (c.Aggressiveness < 1 ? 1.5 : 1.0) : 0,
                _ => 0,
            };
        }
        return v;
    }

    double ForeignShare(Country c, int p)
    {
        double total = 0, foreign = 0;
        foreach (var g in St.Provinces[p].Pops)
        {
            total += g.Size;
            if (g.Culture != c.PrimaryCulture || g.Religion != c.Religion) foreign += g.Size;
        }
        return total > 0 ? foreign / total : 0;
    }

    bool IsBorder(int c, int p)
    {
        foreach (int n in s.Map.Provinces[p].Neighbors)
        {
            int o = St.Provinces[n].Owner;
            if (o >= 0 && o != c) return true;
        }
        return false;
    }

    void Recruit(Country c)
    {
        bool atWar = s.AtWarAny(c.Id);
        double upkeepPerRegiment = D.RegimentUpkeep * Math.Max(0.1, 1 + s.CountryMod(c.Id, ModKeys.ArmyMaintenance));
        // How many men a crown keeps is the budget's call (Finance.cs): what is left after the ordinary charges and
        // debts, more at war from the treasury and cheap credit; capped by manpower and by the food to feed them.
        double budget = s.AiMilitaryBudget(c);
        int target = (int)(budget / upkeepPerRegiment);
        target = Math.Min(target, (int)(c.MaxManpower / D.RegimentSize * 1.2) + 1);
        target = Math.Min(target, FedRegiments(c));
        // A realm too poor to pay even one regiment keeps none (at war it stretches to three quarters of one).
        target = Math.Max(budget >= (atWar ? 0.75 : 1.0) * upkeepPerRegiment ? 1 : 0, target);
        int current = s.ArmiesOf(c.Id).Sum(a => a.Regiments);

        if (current < target)
        {
            int n = Math.Min(target - current, 4);
            n = Math.Min(n, (int)((c.Treasury - 5) / D.RegimentCost));
            n = Math.Min(n, (int)(c.Manpower / D.RegimentSize));
            if (n <= 0) return;
            int where = RecruitProvince(c);
            if (where >= 0) s.Execute(new RecruitCmd(c.Id, where, n));
        }
        else if (s.AiShouldDisband(c, current, target))
        {
            var smallest = s.ArmiesOf(c.Id).Where(a => !s.InBattle(a)).OrderBy(a => a.Men).FirstOrDefault();
            if (smallest != null) s.Execute(new DisbandArmyCmd(c.Id, smallest.Id));
        }
    }

    int RecruitProvince(Country c)
    {
        // Campaigning: raise men where they can be fed (the capital if it has room).
        if (c.Capital >= 0 && s.CannotRecruit(c.Id, c.Capital, 1) == null && SpareSupply(c.Id, c.Capital, 0) >= D.RegimentSize) return c.Capital;
        int best = -1; double bestSpare = double.MinValue;
        foreach (int p in s.ProvincesOf(c.Id))
        {
            if (s.CannotRecruit(c.Id, p, 1) != null) continue;
            double spare = SpareSupply(c.Id, p, 0);
            if (spare > bestSpare) { bestSpare = spare; best = p; }
        }
        return best;
    }

    // ------------------------------------------------------------------ armies

    void Operational(Army a)
    {
        var c = St.Countries[a.Owner];
        var wars = s.WarsOf(a.Owner);
        MergeHere(a);
        if (a.Removed) return;

        if (wars.Count == 0)
        {
            SetStance(a, ArmyStance.Normal);
            if (a.Path.Count == 0 && c.Capital >= 0 && a.Location != c.Capital)
                s.Execute(new MoveArmyCmd(a.Owner, a.Id, c.Capital));
            return;
        }

        // Campaigning: raid when outmatched; in winter go home unless close to winning.
        bool raid = Outmatched(a.Owner, wars);
        SetStance(a, raid ? ArmyStance.Raid : ArmyStance.Normal);
        bool winterPause = s.SeasonWinter(a.Location) >= 0.35 && !CloseToWinning(a.Owner, wars);
        var here = St.Provinces[a.Location];
        if (winterPause && !s.SuppliesAsFriend(a.Location, a.Owner)
            && !(here.SiegeBy == a.Owner && here.SiegeProgress > here.SiegeRequired * 0.6) && GoToQuarters(a, 60))
            return;

        double myMen = a.Men * (0.5 + 0.5 * Math.Min(1, a.Morale / Math.Max(0.1, s.MaxMorale(a))));
        var reached = s.Search(a.Owner, a.Location, 45);
        int bestP = -1; double bestScore = 0; bool threatened = false, enemyNear = false;
        var claimed = new HashSet<int>();
        foreach (var o in St.Armies)
            if (o.Owner == a.Owner && o != a)
                claimed.Add(o.Path.Count > 0 ? o.Path[^1] : o.Location);
        var incoming = Incoming(a.Owner, a);
        bool crowded = Crowded(a);

        foreach (int p in reached)
        {
            if (crowded && p == a.Location) continue;
            double dist = s.Distance(p);
            double enemyMen = s.EnemyMenAt(a.Owner, p);
            if (enemyMen > 0)
            {
                if (dist <= 10 && enemyMen > myMen * 0.5) enemyNear = true;
                if (myMen > enemyMen * 1.25)
                {
                    if (winterPause && St.Provinces[p].Owner != a.Owner) continue;
                    double score = enemyMen / 1000 * 3 / (1 + dist / 5);
                    if (score > bestScore) score *= Math.Sqrt(SupplyFit(a, p, IncomingTo(incoming, p)));
                    if (score > bestScore) { bestScore = score; bestP = p; }
                }
                else if (dist <= 8 && enemyMen > myMen * 1.1) threatened = true;
                continue;
            }
            if (raid)
            {
                double rv = RaidValue(a, p) * (winterPause ? 0 : 1);
                if (claimed.Contains(p) && p != a.Location) rv *= 0.2;
                double raidScore = rv / (1 + dist / 4);
                if (raidScore > bestScore) raidScore *= SupplyFit(a, p, IncomingTo(incoming, p));
                if (raidScore > bestScore) { bestScore = raidScore; bestP = p; }
                continue;
            }
            var ps = St.Provinces[p];
            if (ps.Controller < 0 || !s.AtWar(a.Owner, ps.Controller)) continue;
            if (winterPause && ps.Owner != a.Owner) continue;
            if (ps.Owner != a.Owner && !s.AtWar(a.Owner, ps.Owner)) continue;
            double value = s.ProvinceValue(p) * (ps.Owner == a.Owner ? 3 : 1) / (1 + s.FortLevel(p) * 1.5);
            if (claimed.Contains(p) && p != a.Location) value *= 0.2;
            if (a.Men < D.MinSiegeMen) value *= 0.1;
            double siegeScore = value / (1 + dist / 4);
            if (siegeScore > bestScore) siegeScore *= SupplyFit(a, p, IncomingTo(incoming, p));
            if (siegeScore > bestScore) { bestScore = siegeScore; bestP = p; }
        }

        if (threatened && bestScore < 1 && c.Capital >= 0 && a.Location != c.Capital)
        {
            s.Execute(new MoveArmyCmd(a.Owner, a.Id, c.Capital));
            return;
        }
        if (SplitIfStarving(a, enemyNear || threatened)) return;
        if (bestP < 0) { GoToQuarters(a, 45); return; }
        int currentTarget = a.Path.Count > 0 ? a.Path[^1] : a.Location;
        if (bestP != currentTarget) s.Execute(new MoveArmyCmd(a.Owner, a.Id, bestP));
    }

    void MergeHere(Army a)
    {
        if (a.Path.Count > 0 || s.Supply(a).Ratio > 1) return;
        foreach (var o in s.ArmiesAt(a.Location).ToArray())
        {
            if (o == a || o.Owner != a.Owner || o.Path.Count > 0 || o.Retreating || o.Removed) continue;
            s.Execute(new MergeArmiesCmd(a.Owner, a.Id, o.Id));
        }
    }
}
