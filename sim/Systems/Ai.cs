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
        if (St.Diplomacy.Calls.Count > 0) T("ai.calls", AnswerCalls);
        foreach (var c in St.Countries)
        {
            if (!c.Alive || s.IsPlayer(c.Id)) continue;
            if ((day + c.Id * 7) % 30 != 0) continue;
            if (s.Profiler == null) { Strategic(c); continue; }
            s.ProfileCountry = c.Id; // profiling by kind of realm (Simulation.ProfileCountry)
            T("ai.strategic", () => Strategic(c));
            s.ProfileCountry = -1;
        }
        if (s.SeaOn) T("ai.fleets", () => { MarkSeaArmies(); DriveFleets(); MarkSeaArmies(); }); // AiSea.cs
        foreach (var a in St.Armies.ToArray())
        {
            if (a.Removed || s.IsPlayer(a.Owner) || a.Retreating || s.InBattle(a) || s.IsContingent(a)) continue; // lords decide for their men (Musters.cs)
            if (a.Fleet > 0 || seaPlanned.Contains(a.Id)) continue; // aboard, or waited for by a fleet (AiSea.cs)
            bool idle = a.Path.Count == 0;
            if ((idle && (day + a.Id) % 3 == 0) || (day + a.Id) % 10 == 0)
            {
                if (idle && s.ArmiesOn && HouseholdAtHomeInPeace(a)) continue; // nothing to decide (armies by source keep households at peace)
                if (s.Profiler != null) s.ProfileCountry = a.Owner;
                T("ai.operational", () => Operational(a));
                s.ProfileCountry = -1;
            }
        }
    }

    // ------------------------------------------------------------------ strategy

    void Strategic(Country c)
    {
        T("ai.peace", () => { foreach (var w in s.WarsOf(c.Id)) HandlePeace(c, w); });
        if (!c.Alive) return;
        if (St.Diplomacy.Suspended.Count > 0) T("ai.disputes", () => { foreach (var w in s.DisputesOf(c.Id)) HandleDispute(c, w); });
        T("ai.famine", () => Famine(c));
        T("ai.finance", () => s.AiFinance(c));
        T("ai.build", () => Build(c));
        T("ai.quarantine", () => s.AiConsiderQuarantine(c.Id));
        T("ai.trade_policy", () => s.AiConsiderTrade(c.Id)); // markets: duties, staples, embargoes (MarketsPolicy.cs)
        if (s.ArmiesOn) T("ai.armies", () => s.AiArmies(c.Id)); // armies by source (Companies.cs): companies, contingents' objectives
        T("ai.wages", () => s.AiConsiderWages(c.Id)); // wages: wage laws, settlers, the domain's manors (WagesPolicy.cs)
        if (s.RealmTiesOn) T("ai.ties", () => s.AiConsiderTies(c.Id)); // ties: a tie on a people without a state, before a post there (TiesStart.cs)
        T("ai.founding", () => s.AiConsiderFounding(c.Id)); // frontiers: a post in unheld country next door, once a year (Founding.cs)
        T("ai.recruit", () => Recruit(c));
        if ((St.Day / 30 + c.Id) % 3 == 0) T("ai.diplomacy", () => Diplomacy(c));
        T("ai.war", () => ConsiderWar(c));
        T("ai.sea_strategy", () => SeaStrategy(c)); // the sea (AiSea.cs): expeditions, blockades, raids; nothing for realms without a port
    }

    public double Power(int c) => s.Strength(c);

    void T(string name, Action a)
    {
        if (s.Profiler == null) { a(); return; }
        long t = System.Diagnostics.Stopwatch.GetTimestamp();
        a();
        s.Profiler(name, System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds);
    }

    // ------------------------------------------------------------------ war and peace

    /// <summary>Answers calls to arms the day after they arrive, weighing them as <see cref="Simulation.CallScore"/> explains.</summary>
    void AnswerCalls()
    {
        foreach (var call in St.Diplomacy.Calls.ToArray())
        {
            if (s.IsPlayer(call.Called) || call.Day >= St.Day || !St.Countries[call.Called].Alive) continue;
            double chance = s.CallChance(s.CallScore(call));
            s.Execute(new AnswerCallCmd(call.Called, call.WarId, s.Rng.Chance(chance)));
        }
    }

    /// <summary>
    /// War against a neighbour, chosen by what can be gained (a claim is worth far more than a bare conquest) and the
    /// odds, counting the allies each side can expect to come. How often the crown looks for one and the odds it wants
    /// come from the realm's position (<see cref="Simulation.WarAppetite"/>, <see cref="Simulation.WarRatioFactor"/>):
    /// squeezed lords, land hunger, the treasury. Where the lords must agree it asks them first
    /// (<see cref="Simulation.WhoMustAgree"/>), and their wishes pull the choice of target.
    /// </summary>
    // The mean value of a living realm, for the weight of great powers (computed once a day).
    double meanRealmValue;
    int meanRealmValueDay = -1;

    /// <summary>
    /// How much more a realm quarrels than an average one: great powers entered several times as many wars as minor
    /// ones (Brecke: 2.0 against 0.4 a decade) and rested less between them. Its value against the mean realm,
    /// 0.2 to 4.
    /// </summary>
    double Greatness(int c)
    {
        if (meanRealmValueDay != St.Day)
        {
            s.FillRealmValues(); // every realm's value for the day, in parallel; the mean is then summed in id order
            double sum = 0; int n = 0;
            foreach (var x in St.Countries) if (x.Alive) { sum += s.RealmValue(x.Id); n++; }
            meanRealmValue = sum / Math.Max(1, n);
            meanRealmValueDay = St.Day;
        }
        return Math.Clamp(s.RealmValue(c) / Math.Max(1e-9, meanRealmValue), 0.2, 4);
    }

    void ConsiderWar(Country c)
    {
        if (s.WarsOf(c.Id).Count > 0 || !s.CanAffordWar(c.Id)) return;
        double great = Greatness(c.Id);
        // Great powers rested less between wars; small realms longer.
        if (St.Day - c.LastPeaceDay < D.AiWarCooldownMonths * 30 / (great >= 1 ? great * great : great)) return;
        if (St.Day - Date.Parse(s.Data.Scenario.StartDate).Days < D.AiGraceMonths * 30) return;
        // Wars were declared for the campaigning season: seldom in winter.
        double season = c.Capital >= 0 ? s.WarSeason(c.Capital) : 1;
        // How often the crown looks for a war comes from the realm's position (pressures and the lords' interests), and
        // great powers had more quarrels than small realms (Greatness: the realm's size, not a temper).
        double appetite = s.WarAppetite(c.Id);
        if (!s.Rng.Chance(D.AiWarChance * appetite * season * great)) return;
        if (s.OverlordOf(c.Id) >= 0) return;

        double mine = s.Strength(c.Id);
        double odds = s.WarRatioFactor(c.Id);
        int best = -1; double bestScore = 0;
        WarAimKind bestAim = WarAimKind.Conquest;
        int[] bestProvinces = Array.Empty<int>();
        // Across water too, for realms with the ships to carry an army (Sea.cs; land neighbours only without the sea).
        double lift = s.SeaOn ? SeaLiftMen(c) : 0; // AiSea.cs
        var passed = D.AiWarReadsProspect ? new List<(int Target, WarAimKind Aim, int[] Provinces, double Score)>() : null; // ProspectChoice.cs
        foreach (int n in s.WarCandidates(c.Id))
        {
            bool overSea = s.SeaOn && !s.AreNeighbours(c.Id, n);
            if (overSea && lift * D.TonsPerSoldier < D.AiSeaWarMinTons) continue;
            if (s.CannotDeclareWar(c.Id, n) != null) continue;
            bool truce = s.TruceBetween(c.Id, n) != null;
            if (truce && s.Trust(c.Id) < D.TrustBase) continue;
            var (aim, provinces) = ChooseAim(c, n);
            // Over water, only the men the ships can carry count (AiSea.cs).
            var option = s.WarOptionOn(c.Id, n, aim, provinces, appetite, odds, overSea ? Math.Min(mine, D.AiSeaLiftFactor * lift) : mine);
            s.WarShadowCandidate(c.Id, n, aim, provinces, option, overSea); // why wars begin, stage 1: stakes in shadow (WarStakes.cs)
            if (option.Refusal != null) continue;
            double score = option.Score * (overSea ? D.AiSeaWarFactor : 1);
            if (score > bestScore) { bestScore = score; best = n; bestAim = aim; bestProvinces = provinces; }
            passed?.Add((n, aim, provinces, score));
            s.Prospects?.Scored(c.Id, n, score); // the shadow log of conquest prospects (Prospect.cs)
        }
        // Conquest prospects, stage 2 (off by default): the targets that passed are ranked by their prospects, and the
        // lords are asked once (their consent in WarOptionOn, their turnout in the forecast).
        if (passed != null) (best, bestAim, bestProvinces) = s.ChooseByProspect(c.Id, passed);
        // Armies by source: the lords are asked first (the same preview the player sees); a war they oppose is put off.
        else if (best >= 0 && s.ArmiesOn && D.AiLordsGate && !s.AiLordsWillFollow(c.Id, best, bestAim, bestProvinces))
        {
            s.Prospects?.PutOff(c.Id, best);
            s.WarShadowDecided(c.Id, best, bestAim, bestProvinces, putOff: true); // stakes in shadow (WarStakes.cs)
            return;
        }
        s.WarShadowDecided(c.Id, best, bestAim, bestProvinces, putOff: false); // stakes in shadow (WarStakes.cs)
        if (best >= 0) s.Execute(new DeclareWarCmd(c.Id, best, bestAim, bestProvinces));
    }

    (WarAimKind, int[]) ChooseAim(Country c, int n)
    {
        var chosen = ChooseAimFor(c, n);
        s.Prospects?.Considered(c.Id, n, chosen.Item1, chosen.Item2); // the shadow log of conquest prospects (Prospect.cs)
        return chosen;
    }

    (WarAimKind, int[]) ChooseAimFor(Country c, int n)
    {
        var claimed = s.ClaimableProvinces(c.Id, n);
        if (claimed.Count > 0 && claimed.Count == s.ProvincesOf(n).Count && claimed.Count <= D.MaxAimProvinces)
            return (WarAimKind.Claim, claimed.OrderBy(p => p).ToArray());
        if (claimed.Count > 0)
            return (WarAimKind.Claim, claimed.OrderByDescending(p => s.BordersCountry(p, c.Id)).ThenByDescending(s.ProvinceValue).ThenBy(p => p)
                .Take(D.MaxAimProvinces).ToArray());
        double ratio = s.RealmValue(n) / Math.Max(1, s.RealmValue(c.Id));
        var all = s.ProvincesOf(n);
        // A small, weak neighbour may be swallowed whole, or made to do homage.
        if (ratio < 0.25 && all.Count <= D.MaxAimProvinces && s.SubjectsOf(n).Count == 0 && s.Rng.Chance(D.AiAnnexChance))
            return (WarAimKind.Conquest, all.OrderBy(p => p).ToArray());
        if (ratio < 0.25 && s.SubjectsOf(n).Count == 0 && s.OverlordOf(n) < 0 && s.Rng.Chance(0.3))
            return (WarAimKind.Subjugation, Array.Empty<int>());
        var border = s.ProvincesOf(n).Where(p => s.BordersCountry(p, c.Id)).OrderByDescending(s.ProvinceValue).ThenBy(p => p).Take(2).ToArray();
        if (border.Length > 0) return (WarAimKind.Conquest, border);
        if (s.SeaOn && !s.AreNeighbours(c.Id, n) && s.FacingCoast(n, c.Id) is { Length: > 0 } coast) return (WarAimKind.Conquest, coast); // across water
        return (WarAimKind.Tribute, Array.Empty<int>());
    }

    void HandlePeace(Country c, War w)
    {
        if (!Simulation.IsLeader(w, c.Id)) { JuniorPeace(c, w); return; }
        int enemy = Simulation.Enemy(w, c.Id);
        int lastOffer = w.Attacker == c.Id ? w.LastOfferAttacker : w.LastOfferDefender;
        if (St.Day - lastOffer < D.AiPeaceCooldownDays) return;
        double ws = s.WarScore(w, c.Id);
        double months = (St.Day - w.PhaseStart) / 30.0;
        bool enemyIsPlayer = s.IsPlayer(enemy);

        // Envoys and peace conferences were occasional: unless the war is decided, a ruler opens talks only now and then.
        bool decided = Math.Abs(ws) >= D.AiDecisiveWarScore || s.Willingness(c.Id, w) >= 60 || s.Willingness(enemy, w) >= 60;
        // At the season's end envoys go out more readily.
        double seasonEnd = s.SeasonEnd(c.Id, w);
        if (!decided && !s.Rng.Chance(D.AiPeaceTalkChance + D.AiSeasonEndTalkChance * seasonEnd)) return;

        // Attackers fighting for land first make sure of it: they hold their aim for some months before they treat.
        bool attacker = w.Attacker == c.Id;
        bool ready = attacker && w.AimProvinces.Count > 0 ? (w.AimScore >= 6 * D.AimScoreMonthly && ws >= 20) || ws >= 40 : ws >= 20;
        // At the season's end an attacker that holds what it came for asks for it, rather than winter in the field.
        if (attacker && !ready && seasonEnd >= 0.5 && ws >= D.SeasonEndWarScore
            && w.AimProvinces.Any(p => Simulation.SideOf(w, St.Provinces[p].Controller) > 0)) ready = true;
        // A conqueror clearly winning against a small realm presses on until it holds all of it.
        if (ready && attacker && ws < 90 && months < 36 && s.ProvincesOf(enemy).Count <= D.AiAnnexMaxProvinces && (s.WarAppetite(c.Id) >= 0.8 || Greatness(c.Id) >= 2)
            && !s.WhollyOccupied(w, enemy, c.Id) && s.Strength(c.Id) > 1.5 * s.Strength(enemy))
            ready = false;
        if (!attacker && ws < 30 && ws >= 10 && months >= 12)
        {
            // Defenders who have held their own seek the status quo; reparations only after a real victory.
            s.Execute(new OfferPeaceCmd(c.Id, w.Id, c.Id, Array.Empty<int>(), 0));
            return;
        }
        if (ready || (attacker && ws >= 10 && months >= 18))
        {
            double budget = ws + (enemyIsPlayer ? 0 : s.Willingness(enemy, w));
            var t = Demand(c, w, enemy, budget);
            if (!t.IsWhite)
                s.Execute(new OfferPeaceCmd(c.Id, w.Id, c.Id, t.Provinces.ToArray(), t.Gold, t.TributeYears, t.Homage, t.Humble, Promised: t.Promised));
            else if (months >= 30)
                Stalemate(c, w);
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

        // A war that goes nowhere ends as most did, with nothing changing hands: sooner when the money or the men run
        // out, but a ruler who can still pay may fight on for years.
        if ((months >= 6 || seasonEnd > 0) && ws < 15 && (months >= 6 || Math.Abs(ws) < D.SeasonEndWarScore))
        {
            double weary = 0.05 + 0.05 * Math.Max(0, months - 12) / 12 + 0.5 * seasonEnd;
            if (!s.CanAffordWar(c.Id)) weary += 0.3;
            if (c.MaxManpower > 0 && c.Manpower < 0.3 * c.MaxManpower) weary += 0.15;
            if (ws < -10) weary += 0.1;
            // An attacker that has not taken what it came for after a year loses heart.
            if (attacker && w.AimScore < 0) weary += 0.1;
            if (s.Rng.Chance(Math.Min(0.8, weary)) || months >= 240)
            {
                // A weary winner that holds what it fought for asks for that, if the score pays (the loser cedes
                // what it has lost); otherwise a truce or a white peace.
                if (attacker && ws > 0 && w.AimProvinces.Any(p => Simulation.SideOf(w, St.Provinces[p].Controller) > 0))
                {
                    var t = Demand(c, w, enemy, ws + (enemyIsPlayer ? 0 : s.Willingness(enemy, w)));
                    if (t.Provinces.Count > 0 && s.Execute(new OfferPeaceCmd(c.Id, w.Id, c.Id, t.Provinces.ToArray(), t.Gold, t.TributeYears, t.Homage, t.Humble, Promised: t.Promised)).Ok)
                        return;
                }
                Stalemate(c, w);
            }
        }
    }

    /// <summary>
    /// What a winning leader asks for: the provinces of its war aim (or land it has a claim on, as a defender), then
    /// homage or tribute if that was the aim, then gold. It does not ask for land beyond its aim and claims.
    /// </summary>
    PeaceTerms Demand(Country c, War w, int enemy, double budget)
    {
        bool attacker = w.Attacker == c.Id;
        var t = PeaceTerms.White(c.Id);
        // A small realm is taken whole when the war score pays for all of it (half price if overrun with its capital);
        // not by rebels: they fight for their own land.
        var theirs = s.ProvincesOf(enemy);
        if (theirs.Count <= D.AiAnnexMaxProvinces && !(attacker && Simulation.IsRising(w.Aim)))
        {
            var whole = t with { Provinces = theirs.OrderBy(p => p).ToArray() };
            if (s.CannotOfferPeace(c.Id, w, enemy, whole) == null && s.PeaceCost(w, enemy, whole) <= budget) return whole;
        }
        IEnumerable<int> wanted = attacker
            ? w.AimProvinces.Where(p => St.Provinces[p].Owner == enemy)
            : s.ProvincesOf(enemy).Where(p => s.ClaimOn(c.Id, p) is ClaimKind.Lost or ClaimKind.Recorded or ClaimKind.Cultural
                                              && Simulation.SideOf(w, St.Provinces[p].Controller) == Simulation.SideOf(w, c.Id));
        var candidates = wanted
            .OrderByDescending(p => Simulation.SideOf(w, St.Provinces[p].Controller) == Simulation.SideOf(w, c.Id))
            .ThenByDescending(s.ProvinceValue).ThenBy(p => p).ToList();
        var demand = new List<int>();
        foreach (int p in candidates)
        {
            demand.Add(p);
            bool everything = demand.Count >= s.ProvincesOf(enemy).Count;
            // Only a war fought to swallow the whole realm takes its last province.
            if ((everything && !(attacker && s.ProvincesOf(enemy).All(w.AimProvinces.Contains)))
                || s.PeaceCost(w, enemy, t with { Provinces = demand.ToArray() }) > budget) demand.RemoveAt(demand.Count - 1);
        }
        // A clear winner also keeps border land it holds beyond the aim, at the price of overreaching (a few provinces at most).
        if (attacker && demand.Count > 0 && w.AimProvinces.All(p => demand.Contains(p) || St.Provinces[p].Owner != enemy))
            foreach (int p in theirs.Where(p => !demand.Contains(p) && s.BordersCountry(p, c.Id)
                                               && Simulation.SideOf(w, St.Provinces[p].Controller) == Simulation.SideOf(w, c.Id))
                         .OrderByDescending(s.ProvinceValue).ThenBy(p => p).ToList())
            {
                if (demand.Count >= D.MaxAimProvinces || demand.Count + 1 >= theirs.Count) break;
                demand.Add(p);
                if (s.PeaceCost(w, enemy, t with { Provinces = demand.ToArray() }) > budget) demand.RemoveAt(demand.Count - 1);
            }
        t = t with { Provinces = demand.ToArray() };
        if (attacker)
        {
            switch (w.Aim)
            {
                case WarAimKind.Subjugation when s.CannotOfferPeace(c.Id, w, enemy, t with { Homage = true }) == null && s.PeaceCost(w, enemy, t with { Homage = true }) <= budget:
                    t = t with { Homage = true };
                    break;
                case WarAimKind.Humble when s.PeaceCost(w, enemy, t with { Humble = true }) <= budget:
                    t = t with { Humble = true };
                    break;
                case WarAimKind.Tribute:
                    for (int years = D.MaxTributeYears; years >= 3; years--)
                        if (s.PeaceCost(w, enemy, t with { TributeYears = years }) <= budget) { t = t with { TributeYears = years }; break; }
                    break;
            }
        }
        // Homage is the usual fate of a beaten small neighbour: asked for whatever the aim, with land on top if the score allows.
        if (!t.Homage && w.Aim != WarAimKind.Independence && s.CountryValue(enemy) <= D.HomageValueRatio * s.CountryValue(c.Id) && s.OverlordOf(c.Id) < 0)
        {
            var sworn = t with { Homage = true };
            while (sworn.Provinces.Count > 0 && s.PeaceCost(w, enemy, sworn) > budget)
                sworn = sworn with { Provinces = sworn.Provinces.Take(sworn.Provinces.Count - 1).ToArray() };
            if (s.CannotOfferPeace(c.Id, w, enemy, sworn) == null && s.PeaceCost(w, enemy, sworn) <= budget) t = sworn;
        }
        // Fighting for land: without it (or the aim's other terms) there is nothing to sign yet.
        if (attacker && t.IsWhite) return t;
        // Reparations (a ransom, the costs of the war) with what the budget leaves; what the treasury cannot pay
        // now is paid as tribute over the years.
        double cost = s.PeaceCost(w, enemy, t);
        double treasury = Math.Max(0, St.Countries[enemy].Treasury);
        if (budget - cost > 3)
        {
            double perPoint = Math.Max(1, St.Countries[enemy].LastIncome) * D.PeaceGoldMonths / 100;
            double owed = (budget - cost) * perPoint;
            double gold = Math.Floor(Math.Min(treasury, owed));
            if (gold >= 1) t = t with { Gold = gold };
            // Court step 4 (CourtStep4.cs): the rest is promised for a term, unless the loser broke such a promise to us.
            if (s.PaymentPromisesOn && !s.BrokePromiseTo(enemy, c.Id))
            {
                double rest = Math.Floor(Math.Min(s.PromiseCeiling(enemy), owed - Math.Max(0, gold)));
                if (rest >= 1) t = t with { Promised = rest };
            }
            // Tribute only from a loser whose treasury cannot pay (gold and tribute both count as a payment).
            if (gold < 1 && t.Promised < 1 && budget - s.PeaceCost(w, enemy, t) > 8 && t.TributeYears == 0)
                for (int years = D.MaxTributeYears; years >= 2; years--)
                    if (s.PeaceCost(w, enemy, t with { TributeYears = years }) <= budget) { t = t with { TributeYears = years }; break; }
        }
        return t;
    }

    /// <summary>A junior ally leaves a war that costs it too much: its land overrun, a long war going badly, or a leader it dislikes.</summary>
    void JuniorPeace(Country c, War w)
    {
        if (!s.Rng.Chance(0.3)) return;
        int enemy = Simulation.Enemy(w, c.Id);
        double months = (St.Day - w.PhaseStart) / 30.0;
        double ws = s.WarScore(w, c.Id);
        double occupied = 0, total = 0;
        foreach (int p in s.ProvincesOf(c.Id))
        {
            total += s.ProvinceValue(p);
            if (s.AtWar(St.Provinces[p].Controller, c.Id)) occupied += s.ProvinceValue(p);
        }
        bool want = occupied >= 0.4 * total || (months >= 24 && ws < 5) || (months >= 12 && !s.CanAffordWar(c.Id))
                    || s.Opinion(c.Id, Simulation.Leader(w, c.Id)) < -10;
        if (want) s.Execute(new OfferPeaceCmd(c.Id, w.Id, enemy, Array.Empty<int>(), 0));
    }

    // ------------------------------------------------------------------ alliances

    /// <summary>Seeks allies against what it fears, drops allies it has come to dislike, and throws off homage when strong enough.</summary>
    void Diplomacy(Country c)
    {
        int lord = s.OverlordOf(c.Id);
        if (lord >= 0)
        {
            if (!s.RealmTiesOn && !s.AtWarAny(c.Id) && s.Strength(c.Id) > 0.8 * s.Strength(lord) && s.Rng.Chance(0.2)) // ties on: the subject weighs its sum (Ties.cs)
                s.Execute(new RenounceHomageCmd(c.Id));
            return;
        }
        var allies = s.AlliesOf(c.Id);
        if ((St.Day / 90 + c.Id) % 4 == 0)
            foreach (int a in allies)
                if (!s.SameSide(c.Id, a) && s.Opinion(c.Id, a) < -25 && s.Rng.Chance(0.3)) { s.Execute(new BreakAllianceCmd(c.Id, a)); return; }
        if (allies.Count >= D.AiMaxAlliances || s.AtWarAny(c.Id)) return;
        // Alliances are sought now and then, and for a reason: something to fear, or no friend at all.
        if ((St.Day / 90 + c.Id) % 4 != 2 || (s.Threats(c.Id).Count == 0 && allies.Count > 0)) return;
        // A quick first look (shared fears, strength, distance), then the full weighing for the few best.
        var cand = new List<(int X, double Score)>();
        foreach (int x in s.Neighbours(c.Id).Concat(s.SecondNeighbours(c.Id)))
        {
            if (s.Allied(c.Id, x) || s.OverlordOf(x) >= 0 || s.CannotProposeAlliance(c.Id, x, AllianceKind.Defensive) != null || s.KnownRefusal(c.Id, x, KnownPurpose.Envoy) != null) continue;
            double quick = s.CommonThreat(c.Id, x).Value + Math.Clamp(8 * Math.Log2(Math.Max(0.01, s.Strength(x) / Math.Max(500, s.Strength(c.Id)))), -15, 15)
                           + (s.AreNeighbours(c.Id, x) ? 0 : -10) + (St.Countries[x].Religion == c.Religion ? 15 : -20);
            cand.Add((x, quick));
        }
        int best = -1; double bestScore = D.AllianceAcceptThreshold + 5;
        foreach (var (x, _) in cand.OrderByDescending(k => k.Score).ThenBy(k => k.X).Take(4))
        {
            double want = s.AllianceAcceptance(c.Id, x, AllianceKind.Defensive);
            if (want <= bestScore) continue;
            // The player answers for itself (a proposal in the diplomacy panel); others are asked how they would.
            if (!s.IsPlayer(x) && s.AllianceAcceptance(x, c.Id, AllianceKind.Defensive) < D.AllianceAcceptThreshold) continue;
            bestScore = want; best = x;
        }
        if (best < 0)
        {
            // No ally to be had: a threatened small realm asks a much stronger neighbour to guarantee its lands.
            if (s.Threats(c.Id).Count == 0 || s.GuarantorsOf(c.Id).Count > 0) return;
            int protector = -1; double top = 0;
            foreach (int x in s.Neighbours(c.Id))
            {
                if (s.Strength(x) < 2 * s.Strength(c.Id) || s.Threat(c.Id, x) > 0 || s.Opinion(c.Id, x) < 0 || s.OverlordOf(x) >= 0) continue;
                double v = s.IsPlayer(x) ? s.Opinion(x, c.Id) + 20 : s.GuaranteeAcceptance(x, c.Id);
                if (v >= D.AllianceAcceptThreshold && v > top) { top = v; protector = x; }
            }
            if (protector >= 0) s.Execute(new RequestGuaranteeCmd(c.Id, protector));
            return;
        }
        var kind = s.WarAppetite(c.Id) > s.Data.Structures.UnjustAppetite && !s.IsPlayer(best) && s.AllianceAcceptance(best, c.Id, AllianceKind.Full) >= D.AllianceAcceptThreshold
            ? AllianceKind.Full : AllianceKind.Defensive;
        s.Execute(new ProposeAllianceCmd(c.Id, best, kind));
    }

    void Build(Country c)
    {
        bool atWar = s.AtWarAny(c.Id);
        double reserve = 20 + Math.Max(0, c.LastIncome) * (atWar ? 8 : 3);
        if (c.Treasury < reserve || !s.Rng.Chance(s.Data.Structures.BuildConsider)) return;
        // A project must earn its keep: a yearly return of at least a share of what the crown would pay to borrow.
        double hurdle = s.BuildHurdle(c.Id) / 12;
        buildThreatened = s.Threats(c.Id).Count > 0;
        // Richer countries start several projects at once instead of hoarding gold.
        int projects = 1 + (int)Math.Min(4, (c.Treasury - reserve) / 150);
        // Score every option once; a project only rules out its own province and spends gold.
        var options = new List<(double Score, int P, BuildingDef B)>();
        foreach (int p in s.ProvincesOf(c.Id))
        {
            double revenue = double.NaN, room = 0;
            foreach (var b in s.Data.Buildings.All)
            {
                if (s.IsKnowHowBuilding(b)) continue; // weighed in ConsiderKnowHow (TechniqueLevers.cs)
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
                if (score > hurdle) options.Add((score, p, b));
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

    /// <summary>Whether the realm building now fears a neighbour (forts are worth more): set by <see cref="Build"/>.</summary>
    bool buildThreatened;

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
                ModKeys.FortLevel => IsBorder(c.Id, p) ? 0.15 * amount * (buildThreatened ? 1.5 : 1.0) : 0,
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

    /// <summary>
    /// Armies by source: the crown arrays men on its domain for war, paid from what its budget leaves after the
    /// household, the companies and any lords it pays; in peace the arrayed men go home and the household (and the
    /// companies its administration can keep) is the standing force. Capped by the crown's manpower and by food.
    /// </summary>
    void Recruit(Country c)
    {
        if (!s.ArmiesOn) { RecruitToTarget(c); return; }
        bool atWar = s.AtWarAny(c.Id);
        double upkeepPerRegiment = D.RegimentUpkeep * Math.Max(0.1, 1 + s.CountryMod(c.Id, ModKeys.ArmyMaintenance));
        double budget = s.AiMilitaryBudget(c);
        double pay = s.ArmyUpkeep(c.Id);
        var crown = s.ArmiesOf(c.Id).Where(a => s.IsCrownArmy(a)).ToList();
        // The lords are summoned (and their wages promised) before the domain is arrayed: the array fills what the
        // budget leaves (Musters.cs summons on the day after a war begins; the AI decides monthly).
        if (atWar && s.LordsOf(c.Id).Count > 0 && s.WarsOf(c.Id).Any(w => !s.MusterOf(c.Id).Mustered.Contains(w.Id))) return;
        if (atWar)
        {
            // What the budget leaves after the army's pay and the wages promised to lords still mustering (Musters.cs).
            int n = (int)((budget - pay - s.CommittedWages(c.Id)) / upkeepPerRegiment);
            n = Math.Min(n, 8);
            // Food: the realm's spare supply feeds every man under arms, the lords' and companies' too (Campaign.cs).
            n = Math.Min(n, (int)((s.RealmSupply(c.Id) - s.MenUnderArms(c.Id)) / D.RegimentSize));
            n = Math.Min(n, (int)((c.Treasury - 5) / D.RegimentCost));
            n = Math.Min(n, (int)(c.Manpower / D.RegimentSize));
            if (n > 0)
            {
                int where = RecruitProvince(c);
                if (where >= 0) s.Execute(new RecruitCmd(c.Id, where, n));
            }
            else if (pay > budget * 1.3 && s.InFinancialStraits(c.Id))
            {
                var smallest = crown.Where(a => a.Source == ArmySource.Crown && !s.InBattle(a)).OrderBy(a => a.Men).ThenBy(a => a.Id).FirstOrDefault();
                if (smallest != null) s.Execute(new DisbandArmyCmd(c.Id, smallest.Id));
            }
            return;
        }
        // Peace: the arrayed men go home; the household stays unless the crown cannot pay it.
        foreach (var a in crown)
            if (a.Source == ArmySource.Crown && !s.InBattle(a)) s.Execute(new DisbandArmyCmd(c.Id, a.Id));
        // A crown that has lost its household (beaten, starved, dismissed for debt) re-forms it when its budget carries one.
        if (s.MusterOf(c.Id).KeepsHousehold && s.HouseholdOf(c.Id) == null && !s.TroopsUnpaid(c.Id) && !s.InFinancialStraits(c.Id) && s.AiHouseholdMen(c.Id) is > 0 and var keep)
            s.Execute(new KeepHouseholdCmd(c.Id, keep));
        if (pay > budget * 1.3 && s.InFinancialStraits(c.Id))
        {
            var smallest = crown.Where(a => !a.Removed && !s.InBattle(a)).OrderBy(a => a.Men).ThenBy(a => a.Id).FirstOrDefault();
            if (smallest != null) s.Execute(new DisbandArmyCmd(c.Id, smallest.Id));
        }
    }

    /// <summary>Armies by source off: how many men a crown keeps is the budget's call (FinanceArrears.cs, ArmyTarget).</summary>
    void RecruitToTarget(Country c)
    {
        // How many men a crown keeps is the budget's call (FinanceArrears.cs, ArmyTarget): what is left after the
        // ordinary charges and debts, more at war from the treasury and cheap credit; capped by manpower and food.
        int target = s.ArmyTarget(c.Id);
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
            if (s.KnownRefusalAt(a.Owner, p, KnownPurpose.March, a.Location) != null) continue; // known world (KW1): the way there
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
            if (!s.CanBesiege(a.Owner, p)) continue;
            if (winterPause && ps.Owner != a.Owner && !s.SameSide(a.Owner, ps.Owner)) continue;
            double value = s.ProvinceValue(p) * (ps.Owner == a.Owner ? 3 : s.SameSide(a.Owner, ps.Owner) ? 2 : 1) / (1 + s.FortLevel(p) * 1.5);
            foreach (var w in wars)
                if (w.AimProvinces.Contains(p) && Simulation.SideOf(w, a.Owner) > 0) { value *= 3; break; }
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

    /// <summary>A household at its capital in peace, standing normally: Operational would only keep it there.</summary>
    bool HouseholdAtHomeInPeace(Army a) =>
        a.Source == ArmySource.Household && a.Location == St.Countries[a.Owner].Capital && a.Stance == ArmyStance.Normal && s.WarsOf(a.Owner).Count == 0;

    void MergeHere(Army a)
    {
        if (a.Path.Count > 0 || s.Supply(a).Ratio > 1) return;
        foreach (var o in s.ArmiesAt(a.Location).ToArray())
        {
            if (o == a || o.Owner != a.Owner || o.Path.Count > 0 || o.Retreating || o.Removed || seaPlanned.Contains(o.Id) || s.CannotMergeSources(a, o) != null) continue;
            s.Execute(new MergeArmiesCmd(a.Owner, a.Id, o.Id));
        }
    }
}
