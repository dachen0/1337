using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Assemblies and consent (docs/design/assemblies.md §10): sittings per decade by realm type in war and peace, how the
/// estates answer, grants against ordinary revenue, the extraordinary share of war spending, collection efficiency,
/// and the drift of the practice over the run for realms that grant often and realms that do not. Reads stored values
/// only (never a forecast or a loyalty, which refresh caches).
/// </summary>
public sealed class AssembliesCollector : StatsCollector
{
    static readonly string[] Types = { "parliamentary", "feudal", "fragmented" };
    readonly double[] warMonths = new double[3], peaceMonths = new double[3], warSittings = new double[3], peaceSittings = new double[3];
    readonly Dictionary<int, int> sittingsSeen = new();
    readonly Dictionary<int, (double Depth, int Grants, int Day)> atStart = new();
    readonly HashSet<int> counted = new();
    int asks, full, part, refused;
    double grantedShare, grantYears, grantYearsN;
    double warGrantNet, warSpending, net, gross;
    double realmMonths;
    int startDay;
    int leviesStart;

    static int TypeIndex(Simulation sim, int c)
    {
        var t = sim.RealmOf(c).Type;
        for (int i = 0; i < Types.Length; i++) if (Types[i] == t) return i;
        return -1;
    }

    public override void Start(Simulation sim)
    {
        startDay = sim.State.Day;
        if (sim.State.Assemblies == null) return;
        foreach (var a in sim.State.Assemblies.Assemblies)
        {
            sittingsSeen[a.Id] = a.Sittings;
            if (sim.AssemblyOf(a.Country) == a) atStart[a.Id] = (a.Depth, a.Grants, sim.State.Day);
        }
        foreach (var s in sim.State.Assemblies.Sessions) if (s.Status is SessionStatus.Closed or SessionStatus.Cancelled) counted.Add(s.Id);
        leviesStart = sim.State.Assemblies.Levies;
    }

    public override void Month(Simulation sim)
    {
        var w = sim.State.Assemblies;
        if (w == null) return;
        foreach (var a in w.Assemblies)
        {
            if (!sim.State.Countries[a.Country].Alive || sim.AssemblyOf(a.Country) != a) continue;
            if (!atStart.ContainsKey(a.Id)) atStart[a.Id] = (a.Depth, a.Grants, sim.State.Day);
            int c = a.Country;
            bool war = sim.AtWarAny(c);
            int t = TypeIndex(sim, c);
            sittingsSeen.TryGetValue(a.Id, out int seen);
            int d = a.Sittings - seen;
            sittingsSeen[a.Id] = a.Sittings;
            realmMonths++;
            if (t >= 0)
            {
                if (war) { warMonths[t]++; warSittings[t] += d; }
                else { peaceMonths[t]++; peaceSittings[t] += d; }
            }
            double extra = 0;
            foreach (var g in sim.GrantsBeingCollected(c))
            {
                if (g.Consent) { net += g.LastNet; gross += g.LastGross; }
                if (!g.Perpetual) extra += g.LastNet;
            }
            if (war)
            {
                warGrantNet += extra;
                warSpending += Math.Max(0, sim.State.Countries[c].LastExpenses);
            }
        }
        foreach (var s in w.Sessions)
        {
            if (s.Status != SessionStatus.Closed || !counted.Add(s.Id) || s.Ask.Subsidies <= 0) continue;
            asks++;
            if (s.Granted <= 0) refused++;
            else if (s.Granted >= 1 - 1e-9) full++;
            else part++;
            grantedShare += s.Granted;
            var country = sim.State.Countries[s.Country];
            double ordinary = Math.Max(1, country.LastIncome - sim.ExtraordinaryIncome(s.Country));
            var g = sim.FindGrant(s.Grant);
            if (g != null && !g.Perpetual)
            {
                grantYears += g.Amount / (12 * ordinary);
                grantYearsN++;
            }
        }
    }

    public override void Year(Simulation sim)
    {
        var w = sim.State.Assemblies;
        if (w == null) return;
        var sum = new double[3];
        var n = new double[3];
        foreach (var a in w.Assemblies)
        {
            if (!sim.State.Countries[a.Country].Alive || sim.AssemblyOf(a.Country) != a) continue;
            int t = TypeIndex(sim, a.Country);
            if (t < 0) continue;
            sum[t] += a.Depth;
            n[t]++;
        }
        for (int t = 0; t < 3; t++) if (n[t] > 0) Point("assembly.depth." + Types[t], sim.Date.Year, sum[t] / n[t]);
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        var w = sim.State.Assemblies;
        if (w == null)
        {
            r.Set("assembly.sittings_war.parliamentary", null, "assemblies are off");
            return;
        }
        for (int t = 0; t < 3; t++)
        {
            r.Set($"assembly.sittings_war.{Types[t]}", warMonths[t] >= 120 ? 120 * warSittings[t] / warMonths[t] : null,
                $"{warSittings[t]:F0} sittings in {warMonths[t] / 12:F0} realm-years at war");
            r.Set($"assembly.sittings_peace.{Types[t]}", peaceMonths[t] >= 120 ? 120 * peaceSittings[t] / peaceMonths[t] : null,
                $"{peaceSittings[t]:F0} sittings in {peaceMonths[t] / 12:F0} realm-years at peace");
        }
        r.Set("assembly.answer_full", asks > 0 ? (double)full / asks : null, $"{asks} lay asks answered: {full} in full, {part} in part, {refused} refused");
        r.Set("assembly.answer_refused", asks > 0 ? (double)refused / asks : null, $"{refused} of {asks}");
        r.Set("assembly.granted_share", asks > 0 ? grantedShare / asks : null, "mean share of the lay ask granted, refusals counted as 0");
        r.Set("assembly.grant_revenue_years", grantYearsN > 0 ? grantYears / grantYearsN : null, $"{grantYearsN:F0} lay grants: gold granted / a year of ordinary revenue");
        r.Set("assembly.war_spending_share", warSpending > 0 ? warGrantNet / warSpending : null, "grants collected / spending, realms with an assembly at war, monthly");
        r.Set("assembly.collection_efficiency", gross > 0 ? net / gross : null, "net reaching the treasury / gross paid, grants with consent");

        // Drift of the practice: realms that granted at least two lay grants a decade against those under one in two decades.
        double fSum = 0, fN = 0, rSum = 0, rN = 0;
        int purse = 0, lapsed = 0, alive = 0;
        foreach (var a in w.Assemblies)
        {
            if (!sim.State.Countries[a.Country].Alive || sim.AssemblyOf(a.Country) != a) continue;
            alive++;
            if (a.Stage == 3) purse++;
            if (a.Stage == 0) lapsed++;
            if (!atStart.TryGetValue(a.Id, out var s0)) continue;
            double decades = (sim.State.Day - s0.Day) / 3650.0;
            if (decades < 5) continue;
            double rate = (a.Grants - s0.Grants) / decades;
            if (rate >= 2) { fSum += a.Depth - s0.Depth; fN++; }
            else if (rate < 0.5) { rSum += a.Depth - s0.Depth; rN++; }
        }
        r.Set("assembly.depth_drift_frequent", fN > 0 ? fSum / fN : null, $"{fN:F0} assemblies granting two or more a decade over 50+ years");
        r.Set("assembly.depth_drift_rare", rN > 0 ? rSum / rN : null, $"{rN:F0} assemblies granting under one in two decades over 50+ years");
        r.Set("assembly.purse_share", alive > 0 ? (double)purse / alive : null, $"{purse} of {alive} assemblies hold the purse at the end");
        r.Set("assembly.lapsed_share", alive > 0 ? (double)lapsed / alive : null, $"{lapsed} of {alive} assemblies are no longer summoned at the end");
        double centuries = realmMonths / 1200;
        r.Set("assembly.levies_per_century", centuries > 0 ? (w.Levies - leviesStart) / centuries : null, $"{w.Levies - leviesStart} levies without consent in {realmMonths / 12:F0} realm-years");
        _ = startDay;
    }
}
