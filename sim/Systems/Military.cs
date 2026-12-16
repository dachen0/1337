using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Armies: movement, pathfinding, battles, sieges, recovery.</summary>
public sealed partial class Simulation
{
    public double MaxMorale(Army a) => D.BaseMorale * Math.Max(0.1, 1 + CountryMod(a.Owner, ModKeys.ArmyMorale));
    public double MaxMorale(int country) => D.BaseMorale * Math.Max(0.1, 1 + CountryMod(country, ModKeys.ArmyMorale));
    public int FortLevel(int p) => (int)Math.Round(Math.Max(0, ProvinceMod(p, ModKeys.FortLevel)));

    public Battle? BattleAt(int p)
    {
        foreach (var b in State.Battles) if (b.Province == p) return b;
        return null;
    }

    public bool InBattle(Army a)
    {
        if (a.Retreating) return false;
        var b = BattleAt(a.Location);
        return b != null && (b.Attacker == a.Owner || b.Defender == a.Owner);
    }

    /// <summary>Military access rule: own or occupied land, enemies at war, or unowned land.</summary>
    public bool CanEnter(int country, int p)
    {
        if (Map.Provinces[p].Sea || Map.Provinces[p].Impassable) return false;
        var ps = State.Provinces[p];
        if (ps.Owner < 0 || ps.Owner == country || ps.Controller == country) return true;
        return AtWar(country, ps.Owner) || AtWar(country, ps.Controller);
    }

    public bool HasEnemyArmy(int country, int p)
    {
        foreach (var a in ArmiesAt(p))
            if (!a.Retreating && AtWar(country, a.Owner)) return true;
        return false;
    }

    public double EnemyMenAt(int country, int p)
    {
        double m = 0;
        foreach (var a in ArmiesAt(p))
            if (!a.Retreating && AtWar(country, a.Owner)) m += a.Men;
        return m;
    }

    public Army CreateArmy(int owner, int location, int regiments, double moraleFraction)
    {
        var c = State.Countries[owner];
        c.ArmyCounter++;
        var a = new Army
        {
            Id = State.NextArmyId++,
            Owner = owner,
            Name = $"{Ordinal(c.ArmyCounter)} Army",
            Location = location,
            Regiments = regiments,
            Men = regiments * D.RegimentSize,
        };
        a.Morale = MaxMorale(a) * moraleFraction;
        State.Armies.Add(a);
        ArmiesChanged();
        return a;
    }

    public void RemoveArmy(Army a)
    {
        a.Removed = true;
        State.Armies.Remove(a);
        ArmiesChanged();
    }

    void RemoveDeadArmies()
    {
        for (int i = State.Armies.Count - 1; i >= 0; i--)
        {
            var a = State.Armies[i];
            if (a.Men < D.MinArmyMen)
            {
                a.Removed = true;
                State.Armies.RemoveAt(i);
                ArmiesChanged();
            }
        }
    }

    // ------------------------------------------------------------------ pathfinding

    double[] pfDist = Array.Empty<double>();
    int[] pfPrev = Array.Empty<int>();
    int[] pfSeen = Array.Empty<int>();
    int[] pfDone = Array.Empty<int>();
    int pfGen;
    readonly PriorityQueue<int, double> pfQueue = new();

    void PfBegin()
    {
        if (pfDist.Length != Map.Count)
        {
            pfDist = new double[Map.Count];
            pfPrev = new int[Map.Count];
            pfSeen = new int[Map.Count];
            pfDone = new int[Map.Count];
        }
        pfGen++;
        pfQueue.Clear();
    }

    double Heuristic(int a, int b) => Map.CenterDistance(a, b) / D.MovePixelsPerDay * Map.MinMovementCost;

    /// <summary>Fastest march route (A*), excluding the start, or null if the target cannot be reached.</summary>
    public List<int>? FindPath(int country, int from, int to)
    {
        if (from == to) return new List<int>();
        if (!CanEnter(country, to)) return null;
        PfBegin();
        pfSeen[from] = pfGen; pfDist[from] = 0; pfPrev[from] = -1;
        pfQueue.Enqueue(from, Heuristic(from, to));
        while (pfQueue.TryDequeue(out int cur, out _))
        {
            if (pfDone[cur] == pfGen) continue;
            pfDone[cur] = pfGen;
            if (cur == to) break;
            var pd = Map.Provinces[cur];
            for (int k = 0; k < pd.Neighbors.Length; k++)
            {
                int nb = pd.Neighbors[k];
                if (pfDone[nb] == pfGen || !CanEnter(country, nb)) continue;
                double nd = pfDist[cur] + pd.NeighborDays[k];
                if (pfSeen[nb] != pfGen || nd < pfDist[nb])
                {
                    pfSeen[nb] = pfGen; pfDist[nb] = nd; pfPrev[nb] = cur;
                    pfQueue.Enqueue(nb, nd + Heuristic(nb, to));
                }
            }
        }
        if (pfDone[to] != pfGen) return null;
        return Reconstruct(from, to);
    }

    List<int> Reconstruct(int from, int to)
    {
        var path = new List<int>();
        for (int p = to; p != from && p >= 0; p = pfPrev[p]) path.Add(p);
        path.Reverse();
        return path;
    }

    /// <summary>
    /// Dijkstra from a province over land the country may enter, up to maxDays.
    /// Returns provinces in order of distance. Use <see cref="Distance"/> and <see cref="PathFromSearch"/>
    /// on the result before starting another search.
    /// </summary>
    public List<int> Search(int country, int from, double maxDays, bool ignoreAccess = false)
    {
        PfBegin();
        var reached = new List<int>();
        pfSeen[from] = pfGen; pfDist[from] = 0; pfPrev[from] = -1;
        pfQueue.Enqueue(from, 0);
        while (pfQueue.TryDequeue(out int cur, out _))
        {
            if (pfDone[cur] == pfGen) continue;
            pfDone[cur] = pfGen;
            reached.Add(cur);
            var pd = Map.Provinces[cur];
            for (int k = 0; k < pd.Neighbors.Length; k++)
            {
                int nb = pd.Neighbors[k];
                if (pfDone[nb] == pfGen || Map.Provinces[nb].Sea) continue;
                if (!ignoreAccess && !CanEnter(country, nb)) continue;
                double nd = pfDist[cur] + pd.NeighborDays[k];
                if (nd > maxDays) continue;
                if (pfSeen[nb] != pfGen || nd < pfDist[nb])
                {
                    pfSeen[nb] = pfGen; pfDist[nb] = nd; pfPrev[nb] = cur;
                    pfQueue.Enqueue(nb, nd);
                }
            }
        }
        return reached;
    }

    public double Distance(int p) => pfDone[p] == pfGen ? pfDist[p] : double.PositiveInfinity;
    public List<int> PathFromSearch(int from, int to) => Reconstruct(from, to);

    // ------------------------------------------------------------------ movement

    void MoveArmies()
    {
        foreach (var a in State.Armies)
        {
            if (a.Path.Count == 0 || InBattle(a)) continue;
            int next = a.Path[0];
            if (!a.Retreating && !CanEnter(a.Owner, next))
            {
                a.Path.Clear();
                a.MoveProgress = 0;
                continue;
            }
            a.MoveProgress += (a.Retreating ? D.RetreatSpeed : 1.0) * MarchSpeed(a);
            if (a.MoveProgress >= Map.EdgeDays(a.Location, next))
            {
                a.MoveProgress = 0;
                a.Location = next;
                a.Path.RemoveAt(0);
                if (a.Path.Count == 0) a.Retreating = false;
                ArmiesChanged();
            }
        }
    }

    void DailyArmyRecovery()
    {
        foreach (var a in State.Armies)
        {
            if (a.Retreating || InBattle(a)) continue;
            double max = MaxMorale(a);
            if (a.Morale < max) a.Morale = Math.Min(max, a.Morale + max * D.MoraleRecoveryDaily);
            else if (a.Morale > max) a.Morale = max;
        }
    }

    void ReinforceArmies()
    {
        foreach (var a in State.Armies)
        {
            if (a.Retreating || InBattle(a)) continue;
            var ps = State.Provinces[a.Location];
            if (ps.Controller != a.Owner) continue;
            var c = State.Countries[a.Owner];
            double need = a.Regiments * D.RegimentSize - a.Men;
            if (need <= 0) continue;
            double amount = Math.Min(Math.Min(need, a.Regiments * D.RegimentSize * D.ReinforceMonthly), c.Manpower);
            if (amount <= 0) continue;
            a.Men += amount;
            c.Manpower -= amount;
        }
    }

    // ------------------------------------------------------------------ battles

    void ProcessBattles()
    {
        // Start battles where enemies meet.
        foreach (var a in State.Armies)
        {
            if (a.Retreating || BattleAt(a.Location) != null) continue;
            foreach (var o in ArmiesAt(a.Location))
            {
                if (o == a || o.Retreating || !AtWar(a.Owner, o.Owner)) continue;
                StartBattle(a.Location, a.Owner, o.Owner);
                break;
            }
        }
        foreach (var b in State.Battles.ToArray()) BattleRound(b);
    }

    void StartBattle(int p, int countryA, int countryB)
    {
        int controller = State.Provinces[p].Controller;
        int defender = controller == countryB ? countryB : controller == countryA ? countryA : Math.Min(countryA, countryB);
        int attacker = defender == countryA ? countryB : countryA;
        var b = new Battle { Id = State.NextBattleId++, Province = p, Attacker = attacker, Defender = defender, StartDay = State.Day };
        b.StartMenAttacker = SideMen(p, attacker);
        b.StartMenDefender = SideMen(p, defender);
        State.Battles.Add(b);
        foreach (var a in ArmiesAt(p))
            if (!a.Retreating && (a.Owner == attacker || a.Owner == defender)) { a.Path.Clear(); a.MoveProgress = 0; }
        ArmyVersion++;
    }

    List<Army> Side(int p, int country)
    {
        var l = new List<Army>();
        foreach (var a in ArmiesAt(p)) if (a.Owner == country && !a.Retreating && !a.Removed) l.Add(a);
        return l;
    }

    double SideMen(int p, int country)
    {
        double m = 0;
        foreach (var a in ArmiesAt(p)) if (a.Owner == country && !a.Retreating) m += a.Men;
        return m;
    }

    static double SideMorale(List<Army> side)
    {
        double men = 0, m = 0;
        foreach (var a in side) { men += a.Men; m += a.Morale * a.Men; }
        return men > 0 ? m / men : 0;
    }

    void BattleRound(Battle b)
    {
        var att = Side(b.Province, b.Attacker);
        var def = Side(b.Province, b.Defender);
        if (att.Count == 0 || def.Count == 0 || !AtWar(b.Attacker, b.Defender))
        {
            State.Battles.Remove(b);
            ArmyVersion++;
            return;
        }
        foreach (var a in att) { a.Path.Clear(); a.MoveProgress = 0; }
        foreach (var a in def) { a.Path.Clear(); a.MoveProgress = 0; }

        double menA = att.Sum(a => a.Men), menD = def.Sum(a => a.Men);
        double defence = Math.Max(0, ProvinceMod(b.Province, ModKeys.Defence));
        // Modifiers below -100% must not turn casualties into reinforcements (floor as for MaxMorale, so battles still end).
        double combatA = Math.Max(0.1, 1 + CountryMod(b.Attacker, ModKeys.CombatAbility) + SideCommanderBonus(att, ModKeys.CombatAbility));
        double combatD = Math.Max(0.1, 1 + CountryMod(b.Defender, ModKeys.CombatAbility) + SideCommanderBonus(def, ModKeys.CombatAbility));
        // A commander's steadiness (army_morale) reduces the morale his side loses.
        double steadyA = Math.Max(0.5, 1 + SideCommanderBonus(att, ModKeys.ArmyMorale));
        double steadyD = Math.Max(0.5, 1 + SideCommanderBonus(def, ModKeys.ArmyMorale));
        double diceA = Rng.Dice(6) / 3.5, diceD = Rng.Dice(6) / 3.5;

        double casToD = menA * D.CasualtyRate * diceA * combatA / (1 + defence);
        double casToA = menD * D.CasualtyRate * diceD * combatD;
        double moraleToD = D.MoraleDamage * Math.Clamp(menA / menD, 0.2, 5) * diceA * combatA / (1 + defence) / steadyD;
        double moraleToA = D.MoraleDamage * Math.Clamp(menD / menA, 0.2, 5) * diceD * combatD / steadyA;
        // A much larger side cannot kill more men than the other has; each army loses in proportion to its men.
        casToD = Math.Min(casToD, menD);
        casToA = Math.Min(casToA, menA);

        foreach (var a in def) { a.Men = Math.Max(0, a.Men - casToD * a.Men / menD); a.Morale = Math.Max(0, a.Morale - moraleToD); }
        foreach (var a in att) { a.Men = Math.Max(0, a.Men - casToA * a.Men / menA); a.Morale = Math.Max(0, a.Morale - moraleToA); }
        b.LossesDefender += casToD;
        b.LossesAttacker += casToA;
        b.Days++;
        CampaignBattleRound(b.Province, casToA + casToD);

        double mA = SideMorale(att), mD = SideMorale(def);
        double nA = att.Sum(a => a.Men), nD = def.Sum(a => a.Men);
        bool attLost = mA <= 0.01 || nA < D.MinArmyMen;
        bool defLost = mD <= 0.01 || nD < D.MinArmyMen;
        if (!attLost && !defLost) return;
        if (attLost && defLost)
        {
            // Both broke: the side with relatively more left standing holds the field.
            if (mA / MaxMorale(b.Attacker) >= mD / MaxMorale(b.Defender)) attLost = false; else defLost = false;
        }
        int winner = attLost ? b.Defender : b.Attacker;
        int loser = attLost ? b.Attacker : b.Defender;
        var losers = attLost ? att : def;
        double pursuit = 0;
        foreach (var a in losers)
        {
            double extra = a.Men * D.PursuitLosses;
            a.Men -= extra;
            pursuit += extra;
            a.Morale = 0;
        }
        if (attLost) b.LossesAttacker += pursuit; else b.LossesDefender += pursuit;
        CampaignStats.BattleLosses += pursuit;
        double loserLosses = attLost ? b.LossesAttacker : b.LossesDefender;
        double winnerLosses = attLost ? b.LossesDefender : b.LossesAttacker;

        var war = WarBetween(b.Attacker, b.Defender);
        if (war != null)
        {
            double gain = Math.Clamp(loserLosses / 1000.0 * D.BattleScorePerThousand, 1, D.MaxBattleScoreGain);
            war.BattleScore += winner == war.Attacker ? gain : -gain;
            war.BattleScore = Math.Clamp(war.BattleScore, -D.MaxBattleScore, D.MaxBattleScore);
        }
        Post(MessageKind.War,
            $"Battle of {ProvinceName(b.Province)}: {CountryName(winner)} defeated {CountryName(loser)} " +
            $"(losses {loserLosses / 1000:F1}k vs {winnerLosses / 1000:F1}k).",
            winner, loser);
        ChronicleBattle(b, winner, att, def);
        State.Battles.Remove(b);
        double startW = attLost ? b.StartMenDefender : b.StartMenAttacker, startL = attLost ? b.StartMenAttacker : b.StartMenDefender;
        CommanderFates(attLost ? def : att, winnerLosses / Math.Max(1, startW), losers, loserLosses / Math.Max(1, startL));
        foreach (var a in losers) if (a.Men >= D.MinArmyMen) Retreat(a); else RemoveArmy(a);
        ArmiesChanged();
    }

    /// <summary>Sends a beaten army to the nearest safe province it owns. Destroys it if there is none.</summary>
    void Retreat(Army a)
    {
        var reached = Search(a.Owner, a.Location, 90);
        int target = -1;
        foreach (int p in reached)
        {
            if (p == a.Location) continue;
            var ps = State.Provinces[p];
            if (ps.Owner == a.Owner && ps.Controller == a.Owner && !HasEnemyArmy(a.Owner, p)) { target = p; break; }
        }
        if (target < 0)
            foreach (int p in reached)
                if (p != a.Location && !HasEnemyArmy(a.Owner, p)) { target = p; break; }
        if (target < 0)
        {
            Post(MessageKind.War, $"{CountryName(a.Owner)}'s {a.Name} was destroyed with nowhere to retreat.", a.Owner);
            RemoveArmy(a);
            return;
        }
        a.Path = PathFromSearch(a.Location, target);
        a.MoveProgress = 0;
        a.Retreating = true;
    }

    // ------------------------------------------------------------------ sieges

    void ProcessSieges()
    {
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            var ps = State.Provinces[p];
            var here = ArmiesAt(p);
            if (here.Count == 0)
            {
                if (ps.SiegeBy >= 0) { ps.SiegeBy = -1; ps.SiegeProgress = 0; }
                continue;
            }
            if (ps.Controller < 0 || BattleAt(p) != null) continue;

            int besieger = -1; double best = 0;
            foreach (var a in here)
            {
                if (a.Retreating || a.Path.Count > 0) continue;
                int c = a.Owner;
                if (!AtWar(c, ps.Controller)) continue;
                if (ps.Owner != c && !AtWar(c, ps.Owner)) continue;
                double men = SideMen(p, c);
                if (men > best) { best = men; besieger = c; }
            }
            if (besieger < 0)
            {
                if (ps.SiegeBy >= 0) { ps.SiegeBy = -1; ps.SiegeProgress = 0; }
                continue;
            }
            if (ps.SiegeBy != besieger)
            {
                ps.SiegeBy = besieger;
                ps.SiegeProgress = 0;
                ps.SiegeRequired = (D.SiegeBaseDays + FortLevel(p) * D.SiegeDaysPerFortLevel) * Rng.Range(0.8, 1.2);
                ps.SiegeStartDay = State.Day;
            }
            if (best < D.MinSiegeMen) continue;
            ps.SiegeProgress += Math.Max(0.1, 1 + CountryMod(besieger, ModKeys.SiegeAbility));
            ps.SiegeProgress += SiegeStarvation(p);
            if (ps.SiegeProgress < ps.SiegeRequired) continue;

            int previous = ps.Controller;
            SetController(p, besieger);
            if (ps.Owner == besieger)
                Post(MessageKind.Good, $"{CountryName(besieger)} liberated {ProvinceName(p)}.", besieger, previous);
            else
                Post(MessageKind.War, $"{CountryName(besieger)} occupied {ProvinceName(p)} ({CountryName(ps.Owner)}).", besieger, ps.Owner);
        }
    }

    /// <summary>Hands back control of provinces held by countries no longer at war with the owner.</summary>
    void FixStrayControl()
    {
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            var ps = State.Provinces[p];
            if (ps.Controller != ps.Owner && !AtWar(ps.Controller, ps.Owner)) SetController(p, ps.Owner);
        }
    }
}
