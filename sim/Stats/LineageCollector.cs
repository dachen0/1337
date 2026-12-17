using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Lineage succession (docs/design/orders.md "Calibration targets"; data/plausibility/45_orders.json): the share of
/// successions in lineage realms with lords contested (a contest before the lords, or a rising for the crown, from a
/// month before to a year after the accession; contests open only where there are lords) and the mean reign
/// (reign-years in the run over reigns ended in it). Reads the state only.
/// </summary>
public sealed class LineageCollector : StatsCollector
{
    static readonly string[] Ids = { "lineage.contested", "lineage.reign" };
    int startDay;
    readonly HashSet<int> contestsSeen = new();
    readonly List<(int Realm, int Day)> fights = new();
    // Accessions in lineage realms seen at the month after (realm, day), and whether the realm had lords then: contests
    // (Succession.OnSucceeded) open only where lords can choose.
    readonly List<(int Realm, int Day, bool Lords)> accessions = new();
    int lastMonth;
    readonly int[] rivals = new int[4], rivalsWithLords = new int[4];

    public override void Start(Simulation sim) => startDay = lastMonth = sim.State.Day;

    public override void Month(Simulation sim)
    {
        if (!sim.LineageOn) return;
        foreach (var x in sim.State.Succession.Contests)
            if (sim.State.Countries[x.Realm].Succession == SuccessionLaw.Lineage && contestsSeen.Add(x.Id)) fights.Add((x.Realm, x.Opened));
        foreach (var x in sim.State.Succession.Past)
            if (x.Opened > startDay && sim.State.Countries[x.Realm].Succession == SuccessionLaw.Lineage && contestsSeen.Add(x.Id)) fights.Add((x.Realm, x.Opened));
        foreach (var rs in sim.State.Succession.Risings)
            if (rs.Aim == RisingAim.Crown && rs.Crown >= 0 && rs.Crown < sim.State.Countries.Count && sim.State.Countries[rs.Crown].Succession == SuccessionLaw.Lineage
                && rs.Day > startDay && !fights.Contains((rs.Crown, rs.Day)))
                fights.Add((rs.Crown, rs.Day));
        foreach (var c in sim.State.Countries)
        {
            if (c.Succession != SuccessionLaw.Lineage) continue;
            bool lords = c.Alive && sim.LordsOf(c.Id).Count > 0;
            for (int i = c.Reigns.Count - 1; i >= 0 && c.Reigns[i].Start > lastMonth; i--)
            {
                if (c.Reigns[i].How is Simulation.HowRising or "Independence") continue; // a rising's leader: no succession
                accessions.Add((c.Id, c.Reigns[i].Start, lords));
                // The eligible men (other than the one crowned) still living a month after, and the runner-up's claim
                // against the first's: the room a contest has.
                if (i > 0 && sim.Ch(c.Reigns[i - 1].Ruler) is { } dead)
                {
                    var l = sim.LineageCandidates(c.Id, dead, 16);
                    int others = l.Count(x => x.C.Id != c.Reigns[i].Ruler);
                    rivals[Math.Min(3, others)]++;
                    if (lords) rivalsWithLords[Math.Min(3, others)]++;
                }
            }
        }
        lastMonth = sim.State.Day;
    }

    bool Fought(int realm, int day) => fights.Exists(f => f.Realm == realm && f.Day >= day - 30 && f.Day <= day + 365);

    /// <summary>Accessions and contested ones in lineage realms (all, and where the realm had lords), reign-years and
    /// reigns ended since the start.</summary>
    public (int Successions, int Contested, int WithLords, int ContestedWithLords, double ReignYears, int Ended) Measure(Simulation sim)
    {
        int succ = accessions.Count, contested = 0, withLords = 0, contestedLords = 0, ended = 0;
        foreach (var (realm, day, lords) in accessions)
        {
            bool f = Fought(realm, day);
            if (f) contested++;
            if (lords) { withLords++; if (f) contestedLords++; }
        }
        double years = 0;
        foreach (var c in sim.State.Countries)
        {
            if (c.Succession != SuccessionLaw.Lineage) continue;
            foreach (var r in c.Reigns)
            {
                int from = Math.Max(r.Start, startDay), to = r.End >= 0 ? r.End : sim.State.Day;
                if (to > from) years += (to - from) / 365.0;
                if (r.End >= startDay) ended++;
            }
        }
        return (succ, contested, withLords, contestedLords, years, ended);
    }

    /// <summary>The two rows as text, with each lineage realm's successions (the CLI's <c>run --lineage</c>).</summary>
    public string Text(Simulation sim)
    {
        var sb = new System.Text.StringBuilder();
        if (!sim.LineageOn) return "Lineage succession is off (lineage_enabled).";
        var (succ, contested, withLords, contestedLords, years, ended) = Measure(sim);
        int realms = sim.State.Countries.Count(c => c.Succession == SuccessionLaw.Lineage);
        sb.AppendLine($"Lineage: {realms} realms under the law; {succ} successions in the run, {contested} contested " +
                      $"({(succ > 0 ? 100.0 * contested / succ : 0):F0}%); in realms with lords {contestedLords} of {withLords} " +
                      $"({(withLords > 0 ? 100.0 * contestedLords / withLords : 0):F0}%; lineage.contested 0.5-0.9); mean reign {(ended > 0 ? years / ended : 0):F1} years " +
                      $"over {ended} reigns ended (lineage.reign 5-12).");
        sb.AppendLine($"  Other eligible men a month after an accession (0, 1, 2, 3+): all [{string.Join(", ", rivals)}], with lords [{string.Join(", ", rivalsWithLords)}].");
        var how = new Dictionary<string, int>();
        foreach (var c in sim.State.Countries)
        {
            if (c.Succession != SuccessionLaw.Lineage) continue;
            foreach (var r in c.Reigns)
                if (r.Start > startDay) how[r.How] = how.GetValueOrDefault(r.How) + 1;
        }
        if (how.Count > 0) sb.AppendLine("  How they came: " + string.Join(", ", how.OrderByDescending(x => x.Value).Select(x => $"{(x.Key == "" ? "(none)" : x.Key)} {x.Value}")));
        int lordsNow = sim.State.Countries.Count(c => c.Alive && c.Succession == SuccessionLaw.Lineage && sim.LordsOf(c.Id).Count > 0);
        sb.AppendLine($"  Lineage realms alive with lords (where a contest can open): {lordsNow} of {sim.State.Countries.Count(c => c.Alive && c.Succession == SuccessionLaw.Lineage)}.");
        foreach (var c in sim.State.Countries.Where(c => c.Succession == SuccessionLaw.Lineage && c.Reigns.Count(r => r.Start > startDay) >= 2).Take(12))
        {
            var rs = c.Reigns.Where(r => r.Start > startDay).ToList();
            int k = rs.Count(r => Fought(c.Id, r.Start));
            sb.AppendLine($"  {c.Name}: {rs.Count} successions, {k} contested; " + string.Join("; ", rs.Select(r => $"{new Date(r.Start).Year} {r.Name} ({r.How})")));
        }
        return sb.ToString().TrimEnd();
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        if (!sim.LineageOn) { foreach (var id in Ids) r.NotMeasured(id, "lineage succession is off (lineage_enabled)"); return; }
        var (succ, contested, withLords, contestedLords, years, ended) = Measure(sim);
        if (succ == 0) { foreach (var id in Ids) r.NotMeasured(id, "no lineage realm in this world (the gazetteers record them on the earth worlds)"); return; }
        r.Set("lineage.contested", withLords > 0 ? (double)contestedLords / withLords : null,
              $"{contestedLords} of {withLords} successions in lineage realms with lords ({contested} of {succ} in all)");
        r.Set("lineage.reign", ended > 0 ? years / ended : null, $"{years:F0} reign-years over {ended} reigns ended");
    }
}
