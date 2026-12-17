using Sim.State;

namespace Sim.Stats;

/// <summary>
/// The realm (docs/design/realm.md): grip at a distance, the landholders' and the crown's shares of output by realm
/// type, armed crises (revolts and defections) per realm-century, escheats per lordship-year and how risings end.
/// Reads stored values and the day-cached grip and split only (never <c>Loyalty</c>, which refreshes a cache).
/// </summary>
public sealed class RealmCollector : StatsCollector
{
    // Large realms (at least LargeLords lords at the start): their crises and the years they lived.
    const int LargeLords = 8;
    readonly List<int> large = new();
    readonly Dictionary<int, (int Revolts, int Defections)> crisesAtStart = new();
    double largeMonths;
    int[] typeOf = Array.Empty<int>();

    // Counters at the start (every country) and lordship-months.
    long escheatsAtStart, defectionsAtStart, revoltsAtStart;
    double lordMonths, countryMonths;

    // Yearly samples.
    double distantGrip, distantN, seatGrip, seatN;
    double landTake, crownAll, outputAll;
    readonly double[] typeCrown = new double[8], typeLord = new double[8], typeOutput = new double[8];
    double householdCrown, householdLord;
    double firstShare = double.NaN, lastShare = double.NaN;
    int samples;

    public override void Start(Simulation sim)
    {
        var st = sim.State;
        foreach (var c in st.Countries)
        {
            if (!c.Alive) continue;
            var cr = sim.RealmOf(c.Id);
            if (sim.LordsOf(c.Id).Count >= LargeLords)
            {
                large.Add(c.Id);
                crisesAtStart[c.Id] = (cr.Revolts, cr.Defections);
            }
        }
        (escheatsAtStart, defectionsAtStart, revoltsAtStart) = Totals(sim);
        Sample(sim);
    }

    public override void Month(Simulation sim)
    {
        foreach (var l in sim.State.Realm.Lords) if (l.Alive) lordMonths++;
        foreach (int c in large) if (sim.State.Countries[c].Alive) largeMonths++;
        foreach (var c in sim.State.Countries) if (c.Alive) countryMonths++;
    }

    public override void Year(Simulation sim) => Sample(sim);

    void Sample(Simulation sim)
    {
        var st = sim.State;
        var types = sim.Data.RealmTypes.All;
        if (typeOf.Length < st.Countries.Count) typeOf = new int[st.Countries.Count + 32];
        for (int c = 0; c < st.Countries.Count; c++)
        {
            var id = sim.RealmOf(c).Type;
            typeOf[c] = -1;
            for (int t = 0; t < types.Count && t < typeCrown.Length; t++) if (types[t].Id == id) typeOf[c] = t;
        }
        double crown = 0, output = 0;
        for (int p = 0; p < st.Provinces.Length; p++)
        {
            var ps = st.Provinces[p];
            if (ps.Owner < 0 || sim.Map.Provinces[p].Sea) continue;
            double o = sim.ProvinceOutput(p);
            var split = sim.Split(p);
            output += o;
            crown += o * split.Crown;
            outputAll += o;
            crownAll += o * split.Crown;
            landTake += o * (ps.Holder >= 0 ? split.Take : split.Crown);
            int t = typeOf[ps.Owner];
            if (t >= 0)
            {
                typeCrown[t] += o * split.Crown;
                typeLord[t] += o * split.Lord;
                typeOutput[t] += o;
                if (types[t].Id == "household") { householdCrown += o * split.Crown; householdLord += o * split.Lord; }
            }
            if (ps.Controller != ps.Owner) continue;
            if (ps.GripDays >= 10 && ps.GripDays < 15) { distantGrip += sim.Grip(p); distantN++; }
            else if (ps.GripSeat == p) { seatGrip += sim.Grip(p); seatN++; }
        }
        double share = Ratio(crown, output);
        if (samples == 0) firstShare = share;
        lastShare = share;
        samples++;
        Point("realm.crown_share", sim.Date.Year, share);
        int lords = 0;
        foreach (var l in st.Realm.Lords) if (l.Alive) lords++;
        Point("realm.lords", sim.Date.Year, lords);
    }

    static (long Escheats, long Defections, long Revolts) Totals(Simulation sim)
    {
        long e = 0, d = 0, r = 0;
        for (int c = 0; c < sim.State.Countries.Count; c++)
        {
            var cr = sim.RealmOf(c);
            e += cr.Escheats;
            d += cr.Defections;
            r += cr.Revolts;
        }
        return (e, d, r);
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        if (sim.State.Realm.Lords.Count == 0)
        {
            foreach (var id in new[] { "realm.grip_distant", "realm.landowner_income_share", "realm.armed_crises_per_century",
                         "realm.defections_per_century", "realm.escheats_per_house_year", "realm.household_crown_revenue_share" })
                r.NotMeasured(id, "no lords in this game");
            return;
        }
        r.Set("realm.grip_distant", seatN > 0 && distantN > 0 ? distantGrip / distantN / (seatGrip / seatN) : null,
            $"n = {distantN / Math.Max(1, samples):F0} provinces 10–15 days from their holder's seat, against seats");
        r.Set("realm.landowner_income_share", Ratio(landTake, outputAll), "lords' take and the crown's take on its own land, over output");

        int crises = 0, defections = 0;
        foreach (int c in large)
        {
            var cr = sim.RealmOf(c);
            var (rv, df) = crisesAtStart[c];
            crises += cr.Revolts - rv + cr.Defections - df;
            defections += cr.Defections - df;
        }
        double realmCenturies = largeMonths / 1200;
        r.Set("realm.armed_crises_per_century", realmCenturies > 0 ? crises / realmCenturies : null,
            $"{large.Count} realms with {LargeLords}+ lords at the start: {crises} revolts and defections in {realmCenturies:F1} realm-centuries");
        r.Set("realm.defections_per_century", realmCenturies > 0 ? defections / realmCenturies : null, $"{defections} defections in large realms");

        var (e, d, rv2) = Totals(sim);
        double lordYears = lordMonths / 12;
        r.Set("realm.escheats_per_house_year", lordYears > 0 ? (e - escheatsAtStart) / lordYears : null,
            $"{e - escheatsAtStart} escheats in {lordYears:F0} lordship-years");
        r.Set("realm.household_crown_revenue_share", householdCrown + householdLord > 0 ? householdCrown / (householdCrown + householdLord) : null,
            "household realms: crown's take over crown's and lords' takes");

        // Crown's share by realm type, over the run (yearly samples), and its drift.
        var types = sim.Data.RealmTypes.All;
        for (int t = 0; t < types.Count && t < typeCrown.Length; t++)
            r.Set($"realm.crown_share.{types[t].Id}", typeOutput[t] > 0 ? typeCrown[t] / typeOutput[t] : null,
                $"lords take {Ratio(typeLord[t], typeOutput[t]) * 100:F1}% of output");
        r.Set("realm.crown_share_drift", samples > 1 && firstShare > 0 ? lastShare / firstShare : null,
            $"crown's share of output from its lands: {firstShare * 100:F2}% at the start, {lastShare * 100:F2}% at the end");

        // How risings ended.
        int crushed = 0, terms = 0, won = 0;
        for (int c = 0; c < sim.State.Countries.Count; c++)
        {
            var cr = sim.RealmOf(c);
            crushed += cr.RevoltsCrushed;
            terms += cr.RevoltsSettled;
            won += cr.RevoltsWon;
        }
        // Risings for the crown that won put their claimant on the throne (Succession.cs): an end of their own. Risings in
        // arms only: a demand the crown yielded to before arms came to no rising (succ.demands_yielded_share).
        int crowned = sim.State.Succession.Stats.RisingsDeposed;
        int ended = crushed + terms + won + crowned;
        string mix = $"{ended} risings ended: {crushed} crushed, {terms} on terms, {won} independent, {crowned} crowned their claimant; {rv2 - revoltsAtStart} began";
        r.Set("realm.revolts_crushed_share", ended > 0 ? (double)crushed / ended : null, mix);
        r.Set("realm.revolts_terms_share", ended > 0 ? (double)terms / ended : null, mix);
        r.Set("realm.revolts_independent_share", ended > 0 ? (double)won / ended : null, mix);
        r.Set("realm.revolts_crown_share", ended > 0 ? (double)crowned / ended : null, mix);
        r.Set("realm.defections_all_per_century", countryMonths > 0 ? (d - defectionsAtStart) / (countryMonths / 1200) : null,
            $"{d - defectionsAtStart} defections in all realms, per realm-century");
    }
}
