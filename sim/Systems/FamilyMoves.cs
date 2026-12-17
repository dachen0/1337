using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Family stage 2 (docs/design/family.md "Stage 2: places and moves"; research docs/research/class_membership.md):
/// a class's young stay in it only where there is a place of the class for them, under the regime's rule of passing;
/// the rest leave by the class's routes into the places other classes have open, and the last route takes the rest.
/// The church fills its open places by vocation from every class's unmarried young. Burghers die more (towns'
/// graveyard). A realm's battle losses leave its men 15–44 short (fewer marriages, less manpower). Migrants between
/// provinces carry young ages. Runs inside the yearly pass (Family.cs), after the ring closes and before the rates.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Stage 2 on: family on, family_moves_enabled, and the state for it (old saves: off).</summary>
    public bool FamilyMovesOn => FamilyOn && D.FamilyMovesEnabled && Fam.MenShort != null;

    /// <summary>The share of the men 15–44 at home (1 − missing); 1 with stage 2 off.</summary>
    public double MenAtHome(int p) => FamilyMovesOn && p < Fam.MenShort!.Length ? 1 - Fam.MenShort[p] : 1;

    /// <summary>Burghers' death level × the towns' factor (stage 2); 1 otherwise.</summary>
    double TownFactor(PopGroup g) => FamilyMovesOn && g.Class == TownClass ? D.FamilyTownMortality : 1;

    /// <summary>
    /// Stage 2: the share of a noble group's people who hold a noble place (manors), which carries the class's demographic
    /// advantages (earlier marriage, fertility, survival): wealth, not status, set them (C§2: Clark and Hamilton). 1 for
    /// other classes and with stage 2 off.
    /// </summary>
    double NoblePremium(int p, PopGroup g) => g.Class == NobleClass && FamilyMovesOn ? 1 - Jobs(p).UnemployedShare(NobleClass) : 1;

    /// <summary>A year's share of a group's young without a place of their class who leave it.</summary>
    double LeaveRate(PopGroup g)
    {
        if (g.Class != NobleClass) return D.FamilyLeaveOther;
        return RegimeOf(g).NoblePassing switch { "heir" => D.FamilyLeaveHeir, "all" => D.FamilyLeaveAll, _ => D.FamilyLeaveNobly };
    }

    /// <summary>The share of the province's people aged 15–29, from the ring.</summary>
    double YoungShare(int p)
    {
        var f = Fam;
        int r = Mod5(f.Year), k = FloorDiv5(f.Year);
        double all = 0, young = 0;
        for (int i = 0; i < FamSlots; i++)
        {
            double c = f.Ages[p * FamSlots + SlotOf(i, k)];
            if (c <= 0) continue;
            var (lo, hi) = CohortAges(i, r);
            all += c;
            young += c * Within(lo, hi, 15, 30);
        }
        return all > 0 ? young / all : 0;
    }

    /// <summary>The open places of a class in a province: its job slots less those filled.</summary>
    static double OpenPlaces(ProvinceJobs jobs, int cls)
    {
        double open = 0;
        for (int s = 0; s < jobs.Slots.Length; s++)
            if (jobs.Slots[s].Class == cls) open += Math.Max(0, jobs.Slots[s].Count - (s < jobs.Filled.Length ? jobs.Filled[s] : 0));
        return open;
    }

    /// <summary>The yearly moves (from the pass, after the ring closes): men missing, leavers by route, vocations.</summary>
    void FamilyMoves()
    {
        var f = Fam;
        int nc = Data.PopClasses.Count;
        var left = f.LeftClass!;
        Array.Clear(left);
        MenMissing();
        var open = new double[nc];
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            var ps = State.Provinces[p];
            if (ps.Pops.Count == 0) continue;
            var jobs = Jobs(p);
            double young = YoungShare(p);
            if (young <= 0) continue;
            for (int c = 0; c < nc; c++) open[c] = OpenPlaces(jobs, c);
            // 1. Leavers: each class's young without a place of their class, at the group's rate.
            var movers = new List<(PopGroup G, double M)>();
            foreach (var g in ps.Pops)
            {
                double u = jobs.UnemployedShare(g.Class);
                if (u <= 0 || g.Size <= 0) continue;
                double m = g.Size * u * young * LeaveRate(g);
                m = Math.Min(m, g.Size * (1 - g.Married) * 0.9); // the unmarried leave; never the whole group
                if (m <= 1e-9) continue;
                movers.Add((g, m));
            }
            // 2. Routes: each takes the open places of its class, first come; the last route takes the rest (down to
            // labour), except for peasants, who have no class below and wait for a place where they are.
            foreach (var (g, m) in movers)
            {
                var routes = Data.FamilyRoutesOf[g.Class];
                double rest = m;
                for (int i = 0; i < routes.Length && rest > 1e-9; i++)
                {
                    int d = routes[i];
                    bool last = i == routes.Length - 1 && g.Class != PeasantClass;
                    double take = last ? rest : Math.Min(rest, open[d]);
                    if (take <= 1e-9) continue;
                    take = MoveYoung(p, g, d, take);
                    open[d] = Math.Max(0, open[d] - take);
                    rest -= take;
                }
            }
            // 3. Vocations: the church's places still open, from every class's unmarried young.
            int clergy = ClergyClass;
            if (clergy >= 0 && D.FamilyVocationMax > 0)
            {
                double vacant = OpenPlaces(Jobs(p), clergy);
                if (vacant > 1e-9)
                {
                    double supply = 0, cap = 0;
                    foreach (var g in ps.Pops)
                    {
                        if (g.Class == clergy) continue;
                        double y = g.Size * young * (1 - g.Married);
                        cap += y * D.FamilyVocationMax;
                        supply += y * Data.FamilyVocationOf[g.Class];
                    }
                    double recruits = Math.Min(vacant, cap);
                    if (recruits > 1e-9 && supply > 0)
                        foreach (var g in ps.Pops.ToList())
                        {
                            if (g.Class == clergy) continue;
                            double take = recruits * g.Size * young * (1 - g.Married) * Data.FamilyVocationOf[g.Class] / supply;
                            take = Math.Min(take, g.Size * (1 - g.Married) * 0.9);
                            if (take > 1e-9) MoveYoung(p, g, clergy, take);
                        }
                }
            }
            RemoveTinyPops(ps, p);
        }
    }

    /// <summary>Moves <paramref name="m"/> thousand unmarried young of a group to another class of the province (same culture
    /// and religion): the group's married share rises, the receiving group's falls.</summary>
    double MoveYoung(int p, PopGroup g, int toClass, double m)
    {
        var ps = State.Provinces[p];
        m = Math.Min(m, g.Size);
        PopGroup? dst = null;
        foreach (var x in ps.Pops) if (x.Class == toClass && x.Culture == g.Culture && x.Religion == g.Religion) { dst = x; break; }
        // Nobody moves who would be dropped as a group of less than one person (RemoveTinyPops), here or there.
        if (g.Size - m < 0.001 || (dst == null && m < 0.001)) return 0;
        double marriedMass = g.Married * g.Size;
        g.Size -= m;
        g.Married = g.Size > 1e-12 ? Math.Clamp(marriedMass / g.Size, 0, 1) : 0;
        double dstMarried = dst != null ? dst.Married * dst.Size : 0;
        AddPops(ps, toClass, g.Culture, g.Religion, m, g.Satisfaction);
        foreach (var x in ps.Pops)
            if (x.Class == toClass && x.Culture == g.Culture && x.Religion == g.Religion)
            {
                x.Married = x.Size > 1e-12 ? Math.Clamp(dstMarried / x.Size, 0, 1) : 0;
                if (dst == null) { x.Births = g.Births; x.Deaths = g.Deaths; } // until the rates are set, later in this pass
                break;
            }
        Fam.LeftClass![p * Data.PopClasses.Count + g.Class] += m;
        AccountMove(2, p, m); // a change of class inside the province (population account)
        if (ps.Owner >= 0) Ledger.Track("class_moves", m, ps.Owner);
        return m;
    }

    /// <summary>Wages' draw to towns, before <paramref name="take"/> thousand leave group <paramref name="g"/>: they go
    /// unmarried, so the married share of those who stay rises (C§4, Sharlin: the town's migrants were young and single).</summary>
    internal void FamilyLeaveSingle(PopGroup g, double take)
    {
        if (!FamilyMovesOn || take <= 0 || g.Size - take <= 1e-12) return;
        g.Married = Math.Clamp(g.Married * g.Size / (g.Size - take), 0, 1);
    }

    /// <summary>Wages' draw to towns, before <paramref name="size"/> thousand join the province's group of the class,
    /// culture and religion: they arrive unmarried, so its married share falls. A new group takes its class's share.</summary>
    internal void FamilyArriveSingle(ProvinceState ps, int cls, int culture, int religion, double size)
    {
        if (!FamilyMovesOn || size <= 0) return;
        foreach (var g in ps.Pops)
            if (g.Class == cls && g.Culture == culture && g.Religion == religion)
            {
                g.Married = g.Size + size > 1e-12 ? g.Married * g.Size / (g.Size + size) : 0;
                return;
            }
    }

    /// <summary>Men missing: last year's share fades; the realm's battle losses of the closing year (the ledger's open
    /// year, men) are spread over its provinces' men 15–44 as one share.</summary>
    void MenMissing()
    {
        var f = Fam;
        var ms = f.MenShort!;
        for (int p = 0; p < ms.Length; p++) ms[p] *= 1 - D.FamilyMenFade;
        if (!Ledger.Open.TryGetValue("battle_losses", out var o)) return;
        int nCountries = State.Countries.Count;
        var men = new double[nCountries];
        for (int p = 0; p < Map.Count; p++)
        {
            int owner = State.Provinces[p].Owner;
            if (owner < 0 || owner >= nCountries || Map.Provinces[p].Sea) continue;
            men[owner] += ShareFighting(p) * TotalPop(p) * 1000 * 0.5;
        }
        for (int p = 0; p < Map.Count; p++)
        {
            int owner = State.Provinces[p].Owner;
            if (owner < 0 || owner >= nCountries || men[owner] <= 0 || owner + 1 >= o.Values.Length) continue;
            double lost = o.Values[owner + 1];
            if (lost > 0) ms[p] = Math.Min(0.5, ms[p] + lost / men[owner]);
        }
    }

    /// <summary>
    /// Family.Move (wages' migration hook): <paramref name="moved"/> thousand people left <paramref name="from"/> for
    /// <paramref name="to"/>. They take ages from the source ring by the migrants' weights a head, and bring them.
    /// </summary>
    internal void FamilyMove(int from, int to, double moved)
    {
        if (!FamilyMovesOn || moved <= 0) return;
        var f = Fam;
        int r = Mod5(f.Year), k = FloorDiv5(f.Year);
        var src = f.Ages.AsSpan(from * FamSlots, FamSlots);
        var dst = f.Ages.AsSpan(to * FamSlots, FamSlots);
        Span<double> w = stackalloc double[FamSlots];
        ReadOnlySpan<double> edges = stackalloc double[] { 0, 5, 15, 25, 45, double.PositiveInfinity };
        var mig = D.FamilyMigrantAges;
        double wsum = 0;
        for (int i = 0; i < FamSlots; i++)
        {
            int s = SlotOf(i, k);
            var (lo, hi) = CohortAges(i, r);
            double v = 0;
            for (int b = 0; b < 5; b++) v += Within(lo, hi, edges[b], edges[b + 1]) * mig[b];
            w[s] = v;
            wsum += Math.Max(0, src[s]) * v;
        }
        if (wsum <= 0) return;
        for (int s = 0; s < FamSlots; s++)
        {
            double x = Math.Min(0.95 * Math.Max(0, src[s]), moved * Math.Max(0, src[s]) * w[s] / wsum);
            src[s] -= x;
            dst[s] += x;
        }
    }

    /// <summary>Tests: the year's moves alone (men missing, leavers, vocations), without the rest of the pass.</summary>
    internal void FamilyLabMoves() => FamilyMoves();

    /// <summary>The province section's moves line: last year's leavers from each class, thousands.</summary>
    public double LeftClassLastYear(int p, int cls) =>
        FamilyMovesOn && Fam.LeftClass is { } l && p * Data.PopClasses.Count + cls < l.Length ? l[p * Data.PopClasses.Count + cls] : 0;
}
