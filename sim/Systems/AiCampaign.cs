using Sim.State;

namespace Sim;

/// <summary>
/// The AI's campaigning rules (docs/design/campaigning.md): keep armies within what the land can feed,
/// split and spread them when they are too big, winter in friendly quarters unless close to winning,
/// and raid instead of besieging when the enemy is too strong to fight.
/// </summary>
public sealed partial class Ai
{
    /// <summary>War score at which an army keeps campaigning through the winter.</summary>
    const double WinterWarScore = 25;
    /// <summary>Enemy strength over ours at which an army raids instead of besieging.</summary>
    const double RaidPowerRatio = 1.3;

    /// <summary>Food left in a province for another army, after the men there and those marching in.</summary>
    double SpareSupply(int country, int p, double incoming)
    {
        var sup = s.Supply(p, country);
        return sup.Capacity - sup.Load - incoming;
    }

    /// <summary>Men of the country's armies marching to each province (by destination), excluding one army.</summary>
    List<(int Target, double Men)> Incoming(int country, Army except)
    {
        var l = new List<(int, double)>();
        foreach (var o in St.Armies)
            if (o.Owner == country && o != except && !o.Removed && o.Path.Count > 0) l.Add((o.Path[^1], o.Men));
        return l;
    }

    static double IncomingTo(List<(int Target, double Men)> l, int p)
    {
        double m = 0;
        foreach (var (t, men) in l) if (t == p) m += men;
        return m;
    }

    /// <summary>Splits an army in half when the land cannot feed it and no enemy is close enough to catch the halves.</summary>
    bool SplitIfStarving(Army a, bool enemyNear)
    {
        if (a.Regiments < 2 || enemyNear || a.Retreating) return false;
        var ps = St.Provinces[a.Location];
        if (ps.SiegeBy == a.Owner && ps.SiegeProgress > ps.SiegeRequired * 0.6) return false;
        if (s.Supply(a).Ratio < 1.4) return false;
        return s.Execute(new SplitArmyCmd(a.Owner, a.Id, a.Regiments / 2)).Ok;
    }

    /// <summary>
    /// Sends the army to the nearest own province that can feed it (peace, or winter quarters).
    /// Returns false if it already stands in one, or there is none within reach.
    /// </summary>
    bool GoToQuarters(Army a, double maxDays)
    {
        if (s.SuppliesAsFriend(a.Location, a.Owner) && s.Supply(a).Ratio <= 1) return false;
        var incoming = Incoming(a.Owner, a);
        var reached = s.Search(a.Owner, a.Location, maxDays);
        int best = -1;
        foreach (int p in reached)
        {
            if (p == a.Location || !s.SuppliesAsFriend(p, a.Owner) || s.HasEnemyArmy(a.Owner, p)) continue;
            if (SpareSupply(a.Owner, p, IncomingTo(incoming, p)) >= a.Men) { best = p; break; }
        }
        if (best < 0) return false;
        int current = a.Path.Count > 0 ? a.Path[^1] : a.Location;
        if (best != current) s.Execute(new MoveArmyCmd(a.Owner, a.Id, best));
        return true;
    }

    int[] outmatchedDay = Array.Empty<int>();
    bool[] outmatched = Array.Empty<bool>();

    /// <summary>Raid when the enemy's armies are clearly stronger than ours: hurt their land instead of fighting.</summary>
    bool Outmatched(int country, List<War> wars)
    {
        if (outmatchedDay.Length != St.Countries.Count)
        {
            outmatchedDay = Enumerable.Repeat(int.MinValue, St.Countries.Count).ToArray();
            outmatched = new bool[St.Countries.Count];
        }
        if (outmatchedDay[country] == St.Day) return outmatched[country];
        double mine = Power(country), theirs = 0;
        foreach (var w in wars) theirs += Power(Simulation.Enemy(w, country));
        outmatchedDay[country] = St.Day;
        return outmatched[country] = theirs > mine * RaidPowerRatio;
    }

    bool CloseToWinning(int country, List<War> wars)
    {
        foreach (var w in wars) if (s.WarScore(w, country) >= WinterWarScore) return true;
        return false;
    }

    void SetStance(Army a, ArmyStance stance)
    {
        if (a.Stance != stance) s.Execute(new SetStanceCmd(a.Owner, a.Id, stance));
    }

    /// <summary>How well the land at p would feed this army and the others marching there (1 = fully), for scoring targets.</summary>
    double SupplyFit(Army a, int p, double incoming)
    {
        var sup = s.Supply(p, a.Owner, (p == a.Location ? 0 : a.Men) + incoming, a.Stance == ArmyStance.Raid && s.IsHostileTo(a.Owner, p));
        double fit = Math.Min(1, sup.Capacity / Math.Max(1, sup.Load));
        return fit * fit;
    }

    /// <summary>Raid target value: people and untouched land in a hostile province nobody defends.</summary>
    double RaidValue(Army a, int p)
    {
        var ps = St.Provinces[p];
        if (ps.Owner < 0 || !s.AtWar(a.Owner, ps.Owner) || ps.Controller == a.Owner) return 0;
        double left = 1 - ps.Devastation;
        return (s.TotalPop(p) + 1) * left * left;
    }

    /// <summary>Regiments the country's own land can feed through the lean months (the AI's ceiling on recruiting).</summary>
    int FedRegiments(Country c) => (int)(s.RealmSupply(c.Id) / D.RegimentSize);

    /// <summary>
    /// Too many of our men stand here for the land to feed and another of our armies is the main one here,
    /// so this one should campaign elsewhere.
    /// </summary>
    bool Crowded(Army a)
    {
        if (s.Supply(a).Ratio <= 1.3) return false;
        foreach (var o in s.ArmiesAt(a.Location))
            if (o != a && o.Owner == a.Owner && !o.Removed && (o.Men > a.Men || (o.Men == a.Men && o.Id < a.Id))) return true;
        return false;
    }
}
