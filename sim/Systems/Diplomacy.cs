using Sim.State;

namespace Sim;

/// <summary>War declarations, war score and peace treaties.</summary>
public sealed partial class Simulation
{
    public double ProvinceValue(int p) => TotalPop(p) + 1;

    public double CountryValue(int c)
    {
        double v = 0;
        foreach (int p in ProvincesOf(c)) v += ProvinceValue(p);
        return v;
    }

    /// <summary>Percentage of the victim's land (by value) that the occupier controls.</summary>
    public double OccupationScore(int occupier, int victim)
    {
        double total = 0, occ = 0;
        foreach (int p in ProvincesOf(victim))
        {
            double v = ProvinceValue(p);
            total += v;
            if (State.Provinces[p].Controller == occupier) occ += v;
        }
        return total > 0 ? 100 * occ / total : 0;
    }

    /// <summary>War score from one side's point of view, -100..100.</summary>
    public double WarScore(War w, int side, Breakdown? b = null)
    {
        int other = Enemy(w, side);
        double mine = OccupationScore(side, other);
        double theirs = OccupationScore(other, side);
        double battles = Math.Clamp(w.BattleScore, -D.MaxBattleScore, D.MaxBattleScore) * (side == w.Attacker ? 1 : -1);
        b?.Add("Enemy land we occupy", mine);
        b?.Add("Our land they occupy", -theirs);
        b?.Add("Battles", battles);
        return Math.Clamp(mine - theirs + battles, -100, 100);
    }

    public string? CannotDeclareWar(int attacker, int target)
    {
        if (attacker == target) return "Cannot declare war on yourself";
        if (target < 0 || target >= State.Countries.Count || !State.Countries[target].Alive) return "No such country";
        if (!State.Countries[attacker].Alive) return "Your country no longer exists";
        if (AtWar(attacker, target)) return "Already at war";
        var t = TruceBetween(attacker, target);
        if (t != null) return $"Truce until {new Date(t.Until).ToShort()}";
        return null;
    }

    void DeclareWar(int attacker, int target)
    {
        var a = State.Countries[attacker];
        var d = State.Countries[target];
        var w = new War
        {
            Id = State.NextWarId++,
            Attacker = attacker,
            Defender = target,
            StartDay = State.Day,
            Name = $"{a.Name}-{d.Name} War",
        };
        State.Wars.Add(w);
        WarsChanged();
        Post(MessageKind.War, $"{a.Name} declared war on {d.Name}!", attacker, target);
    }

    /// <summary>
    /// Cost of a peace deal in war-score points. Ceding a province costs its share of the giver's total
    /// value; provinces the beneficiary has not occupied cost more. Gold costs relative to the giver's income.
    /// </summary>
    public double PeaceCost(War w, int beneficiary, IReadOnlyList<int> provinces, double gold, Breakdown? b = null)
    {
        int giver = Enemy(w, beneficiary);
        double total = Math.Max(1, CountryValue(giver));
        double cost = 0;
        foreach (int p in provinces)
        {
            double v = 100 * ProvinceValue(p) / total;
            if (State.Provinces[p].Controller != beneficiary) v *= D.UnoccupiedProvinceCostFactor;
            cost += v;
            b?.Add(ProvinceName(p), v);
        }
        if (gold > 0)
        {
            double income = Math.Max(1, State.Countries[giver].LastIncome);
            double v = 100 * gold / (income * D.PeaceGoldMonths);
            cost += v;
            b?.Add($"{gold:F0} gold", v);
        }
        return cost;
    }

    /// <summary>How many war-score points beyond the current score a side will concede, e.g. after a long war.</summary>
    public double Willingness(int c, War w, Breakdown? b = null)
    {
        double months = (State.Day - w.StartDay) / 30.0;
        double v = Math.Clamp((months - 12) * D.WillingnessPerMonth, 0, D.MaxWillingness);
        if (v > 0) b?.Add("Length of the war", v);
        var country = State.Countries[c];
        if (country.Treasury < 0) { v += 10; b?.Add("In debt", 10); }
        bool hasArmy = false;
        foreach (var a in State.Armies) if (a.Owner == c) { hasArmy = true; break; }
        if (!hasArmy) { v += 20; b?.Add("No army in the field", 20); }
        int other = Enemy(w, c);
        if (OccupationScore(other, c) >= 99.9) { v += 100; b?.Add("Completely occupied", 100); }
        return v;
    }

    /// <summary>Would this (AI) receiver accept the deal? The reason is shown to the player.</summary>
    public bool EvaluatePeace(int receiver, War w, int beneficiary, IReadOnlyList<int> provinces, double gold, out string reason)
    {
        double cost = PeaceCost(w, beneficiary, provinces, gold);
        double wsBen = WarScore(w, beneficiary);
        double will = Willingness(receiver, w);
        if (receiver != beneficiary)
        {
            double limit = wsBen + will;
            bool ok = cost <= limit + 0.001;
            reason = $"Deal costs {cost:F0}%; they accept up to {limit:F0}% (war score {wsBen:+0;-0;0}%, willingness {will:F0}%).";
            return ok;
        }
        double wsRecv = wsBen;
        bool accept = cost + 10 + will >= wsRecv;
        reason = $"Deal is worth {cost:F0}% to them; with war score {wsRecv:+0;-0;0}% they want at least {Math.Max(0, wsRecv - 10 - will):F0}%.";
        return accept;
    }

    public string? CannotOfferPeace(int sender, War w, int beneficiary, IReadOnlyList<int> provinces, double gold)
    {
        if (w.Attacker != sender && w.Defender != sender) return "Not your war";
        if (beneficiary != w.Attacker && beneficiary != w.Defender) return "Beneficiary is not in the war";
        if (provinces == null) return "No list of provinces";
        int giver = Enemy(w, beneficiary);
        foreach (int p in provinces)
            if (p < 0 || p >= State.Provinces.Length || State.Provinces[p].Owner != giver)
                return $"{(p >= 0 && p < Map.Count ? ProvinceName(p) : "?")} does not belong to {CountryName(giver)}";
        if (!double.IsFinite(gold) || gold < 0) return "Gold must be positive";
        if (gold > Math.Max(0, State.Countries[giver].Treasury) + 0.001) return $"{CountryName(giver)} only has {Math.Max(0, State.Countries[giver].Treasury):F0} gold";
        if (provinces.Distinct().Count() != provinces.Count) return "Province listed twice";
        return null;
    }

    void ApplyPeace(War w, int beneficiary, IReadOnlyList<int> provinces, double gold)
    {
        int giver = Enemy(w, beneficiary);
        var ben = State.Countries[beneficiary];
        var giv = State.Countries[giver];
        foreach (int p in provinces) SetOwner(p, beneficiary);
        if (gold > 0) { giv.Treasury -= gold; ben.Treasury += gold; }

        State.Wars.Remove(w);
        WarsChanged();
        State.Battles.RemoveAll(b => (b.Attacker == giver && b.Defender == beneficiary) || (b.Attacker == beneficiary && b.Defender == giver));
        State.Offers.RemoveAll(o => o.WarId == w.Id);
        State.Truces.Add(new Truce { A = beneficiary, B = giver, Until = State.Day + D.TruceYears * 365 });
        ben.LastPeaceDay = State.Day;
        giv.LastPeaceDay = State.Day;

        // Occupations between the two end.
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            var ps = State.Provinces[p];
            if (ps.Controller != ps.Owner && !AtWar(ps.Controller, ps.Owner)) SetController(p, ps.Owner);
        }

        string terms = provinces.Count == 0 && gold <= 0 ? "a white peace"
            : string.Join(", ", new[]
            {
                provinces.Count > 0 ? $"{provinces.Count} province{(provinces.Count == 1 ? "" : "s")}" : null,
                gold > 0 ? $"{gold:F0} gold" : null,
            }.Where(s => s != null)) + $" to {ben.Name}";
        Post(MessageKind.Peace, $"Peace between {ben.Name} and {giv.Name}: {terms}.", beneficiary, giver);

        if (provinces.Contains(giv.Capital)) MoveCapital(giver);
        if (ProvincesOf(giver).Count == 0) Annex(giver, beneficiary);
        RelocateStrandedArmies(beneficiary);
        RelocateStrandedArmies(giver);
    }

    void MoveCapital(int c)
    {
        var country = State.Countries[c];
        int best = -1; double bestPop = -1;
        foreach (int p in ProvincesOf(c))
        {
            double pop = TotalPop(p);
            if (pop > bestPop) { bestPop = pop; best = p; }
        }
        country.Capital = best;
        if (best >= 0) Post(MessageKind.Info, $"{country.Name} moved its capital to {ProvinceName(best)}.", c);
    }

    void Annex(int c, int by, bool announce = true)
    {
        var country = State.Countries[c];
        country.Alive = false;
        country.AnnexedBy = by;
        foreach (var a in State.Armies.Where(a => a.Owner == c).ToList()) RemoveArmy(a);
        foreach (var w in WarsOf(c)) State.Wars.Remove(w);
        WarsChanged();
        State.Battles.RemoveAll(b => b.Attacker == c || b.Defender == c);
        State.Truces.RemoveAll(t => t.A == c || t.B == c);
        State.Offers.RemoveAll(o => o.From == c || o.To == c);
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            var ps = State.Provinces[p];
            if (ps.Controller == c) SetController(p, ps.Owner);
            if (ps.SiegeBy == c) { ps.SiegeBy = -1; ps.SiegeProgress = 0; }
        }
        if (announce) Post(MessageKind.Major, $"{country.Name} has been annexed by {CountryName(by)}.", c, by);
    }

    /// <summary>After a peace, armies standing where they may no longer be walk home instantly.</summary>
    void RelocateStrandedArmies(int c)
    {
        foreach (var a in State.Armies.Where(a => a.Owner == c).ToList())
        {
            if (CanEnter(c, a.Location)) continue;
            var reached = Search(c, a.Location, 10000, ignoreAccess: true);
            int target = -1;
            foreach (int p in reached)
                if (State.Provinces[p].Owner == c && State.Provinces[p].Controller == c) { target = p; break; }
            if (target < 0) { RemoveArmy(a); continue; }
            a.Location = target;
            a.Path.Clear();
            a.MoveProgress = 0;
            a.Retreating = false;
        }
        ArmiesChanged();
    }
}
