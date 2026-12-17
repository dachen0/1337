using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Ties between rulers (docs/design/orders.md "Calibration targets"; data/plausibility/45_orders.json): the due as a share
/// of the payer's income and the service share of far ties, sampled each year; a ring's people still tied twenty years
/// after its overlord's death, heir contested or not; refusals under a strong pull punished by war within three years.
/// Reads the state only.
/// </summary>
public sealed class TiesCollector : StatsCollector
{
    static readonly string[] Ids = { "ties.due_share", "ties.far_service", "ties.after_founder_secure", "ties.after_founder", "ties.punished", "ties.plural_balkans" };

    readonly List<double> dueShares = new();
    int far, farService;
    readonly List<double> keptSecure = new(), keptContested = new();
    readonly HashSet<(int, int)> measured = new();

    public override void Month(Simulation sim)
    {
        var ts = sim.State.Diplomacy.Ties;
        if (ts == null) return;
        foreach (var c in ts.Circles)
        {
            if (sim.State.Day - c.Day < 20 * 365 || !measured.Add((c.Overlord, c.Day))) continue;
            double k = sim.TieCircleKept(c);
            if (double.IsNaN(k)) continue;
            (c.Contested ? keptContested : keptSecure).Add(k);
        }
    }

    public override void Year(Simulation sim)
    {
        var ts = sim.State.Diplomacy.Ties;
        if (ts == null) return;
        foreach (var t in ts.List)
        {
            if (t.Subject < 0 || t.Open) continue;
            dueShares.Add(t.Grade == TieGrade.Gifts ? t.Share * (1 - sim.D.TieReturnShare) : t.Share);
            if (t.Days >= 50) { far++; if (t.Grade == TieGrade.Service) farService++; }
        }
    }

    /// <summary>The two rings rows as measured so far (the CLI's <c>run --ties</c>): the mean share kept 20 years after an
    /// overlord's death, heir secure and contested, and how many rings each.</summary>
    public (double Secure, int SecureRings, double Contested, int ContestedRings) Rings() =>
        (keptSecure.Count > 0 ? keptSecure.Average() : double.NaN, keptSecure.Count, keptContested.Count > 0 ? keptContested.Average() : double.NaN, keptContested.Count);

    public override void Finish(Simulation sim, StatsResult r)
    {
        var ts = sim.State.Diplomacy.Ties;
        if (ts == null || !sim.RealmTiesOn)
        {
            foreach (var id in Ids) r.NotMeasured(id, "ties are off (realm_ties_enabled)");
            return;
        }
        r.Set("ties.due_share", dueShares.Count > 0 ? dueShares.Average() : null, $"{dueShares.Count} tie-years");
        r.Set("ties.far_service", far > 0 ? (double)farService / far : null, $"{farService} of {far} tie-years at 50+ courier days");
        r.Set("ties.after_founder_secure", keptSecure.Count > 0 ? keptSecure.Average() : null, $"{keptSecure.Count} rings followed 20 years");
        r.Set("ties.after_founder", keptContested.Count > 0 ? keptContested.Average() : null, $"{keptContested.Count} rings of a contested heir followed 20 years");
        r.Set("ties.punished", ts.RefusalsCounted > 0 ? (double)ts.RefusalsPunished / ts.RefusalsCounted : null, $"{ts.RefusalsPunished} of {ts.RefusalsCounted} refusals");
        r.NotMeasured("ties.plural_balkans", "needs the Balkans and the Danube (the earth worlds), not the generated world");
    }
}
