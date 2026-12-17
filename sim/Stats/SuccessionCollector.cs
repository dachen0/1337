using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Contested successions, depositions and wars for the throne (docs/design/succession_wars.md, "Calibration
/// targets"): how many successions were contested, settled without a war or fought over; depositions and domestic
/// murders per ruler-year by law; throne wars per realm-century, their length and how they ended; the fate of the
/// deposed; minorities; risings by aim. Counts realms with lords only (where the lords choose). Reads the system's
/// counters (<see cref="SuccessionStats"/>) against their values at the start.
/// </summary>
public sealed class SuccessionCollector : StatsCollector
{
    SuccessionStats start = new();
    int throneDaysAtStart;
    double primoRulerMonths, otherRulerMonths, realmMonths;

    public override void Start(Simulation sim)
    {
        var s = sim.State.Succession.Stats;
        // The list of war lengths is shared by the copy: it is read from its count at the start.
        start = s.Copy();
        throneDaysAtStart = s.ThroneWarDays.Count;
    }

    public override void Month(Simulation sim)
    {
        foreach (var c in sim.State.Countries)
        {
            if (!c.Alive || c.Ruler < 0 || sim.RealmOf(c.Id).RebelFrom >= 0 || sim.LordsOf(c.Id).Count == 0) continue;
            realmMonths++;
            if (sim.Primo(c.Id)) primoRulerMonths++; else otherRulerMonths++;
        }
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        var s = sim.State.Succession.Stats;
        var a = start;
        if (sim.State.Realm.Lords.Count == 0)
        {
            foreach (var id in new[] { "succ.contested_share", "succ.civil_war_primo", "succ.civil_war_other", "succ.depositions_primo",
                         "succ.depositions_other", "succ.depositions_per_realm_century", "succ.throne_wars_per_realm_century" })
                r.NotMeasured(id, "no lords in this game");
            return;
        }
        int succ = s.Successions - a.Successions, contested = s.Contested - a.Contested;
        int settled = s.ContestsSettled - a.ContestsSettled, wars = s.ContestsWar - a.ContestsWar;
        string contests = $"{succ} successions in realms with lords, {contested} contested: {s.ContestsHeirAccepted - a.ContestsHeirAccepted} heir accepted, " +
                          $"{s.ContestsRivalChosen - a.ContestsRivalChosen} rival chosen, {s.ContestsSubmitted - a.ContestsSubmitted} losers submitted, {wars} wars";
        r.Set("succ.contested_share", Share(contested, succ), contests);
        r.Set("succ.settled_without_war_share", Share(settled, contested), contests);
        int primo = s.PrimoSuccessions - a.PrimoSuccessions, other = s.OtherSuccessions - a.OtherSuccessions;
        r.Set("succ.civil_war_primo", Share(s.PrimoWars - a.PrimoWars, primo), $"{s.PrimoWars - a.PrimoWars} wars in {primo} successions under primogeniture");
        r.Set("succ.civil_war_other", Share(s.OtherWars - a.OtherWars, other), $"{s.OtherWars - a.OtherWars} wars in {other} successions under other laws");
        int fem = s.FemaleSuccessions - a.FemaleSuccessions;
        r.Set("succ.female_contested_share", Share(s.FemaleContested - a.FemaleContested, fem), $"{s.FemaleContested - a.FemaleContested} of {fem} heiresses contested");

        double py = primoRulerMonths / 12, oy = otherRulerMonths / 12;
        int dp = s.DepositionsPrimo - a.DepositionsPrimo + s.RulersMurderedPrimo - a.RulersMurderedPrimo;
        int dox = s.DepositionsOther - a.DepositionsOther + s.RulersMurderedOther - a.RulersMurderedOther;
        r.Set("succ.depositions_primo", py > 0 ? dp / py : null, $"{s.DepositionsPrimo - a.DepositionsPrimo} depositions and {s.RulersMurderedPrimo - a.RulersMurderedPrimo} murders in {py:F0} ruler-years");
        r.Set("succ.depositions_other", oy > 0 ? dox / oy : null, $"{s.DepositionsOther - a.DepositionsOther} depositions and {s.RulersMurderedOther - a.RulersMurderedOther} murders in {oy:F0} ruler-years");
        double centuries = realmMonths / 1200;
        int dep = s.Depositions - a.Depositions;
        r.Set("succ.depositions_per_realm_century", centuries > 0 ? dep / centuries : null,
            $"{dep} depositions ({s.DepositionsWithoutWar - a.DepositionsWithoutWar} without a war) in {centuries:F1} realm-centuries");
        int tw = s.ThroneWars - a.ThroneWars;
        r.Set("succ.throne_wars_per_realm_century", centuries > 0 ? tw / centuries : null, $"{tw} wars for the throne ({wars} from contested successions)");

        var days = s.ThroneWarDays.Skip(throneDaysAtStart).Select(d => d / 365.0).OrderBy(x => x).ToList();
        int ended = s.ThroneWarsEnded - a.ThroneWarsEnded;
        r.Set("succ.throne_war_median_years", days.Count > 0 ? days[days.Count / 2] : null, $"n={days.Count}");
        r.Set("succ.throne_war_mean_years", days.Count > 0 ? days.Average() : null, $"n={days.Count}");
        r.Set("succ.throne_war_claimant_died_share", Share(s.ThroneWarsClaimantDied - a.ThroneWarsClaimantDied, ended), $"{ended} wars for the throne ended");
        r.Set("succ.throne_war_settled_share", Share(s.ThroneWarsSettled - a.ThroneWarsSettled, ended), $"{s.CompromiseHeirs - a.CompromiseHeirs} claimants made heir");

        int prison = s.DeposedPrison - a.DeposedPrison, exile = s.DeposedExile - a.DeposedExile, killed = s.DeposedKilled - a.DeposedKilled;
        int fates = prison + exile + killed, died = s.DeposedDiedCaptive - a.DeposedDiedCaptive, murdered = s.CaptivesMurdered - a.CaptivesMurdered;
        r.Set("succ.deposed_died_share", Share(killed + died, fates),
            $"{fates} deposed: {prison} imprisoned, {exile} exiled, {killed} killed; {died} of them died in prison ({murdered} captives in all, with children set aside and claimants taken)");

        int minors = s.Minorities - a.Minorities;
        r.Set("succ.minors_usurped_share", Share(s.MinoritiesUsurped - a.MinoritiesUsurped, minors), $"{minors} minorities begun");
        r.Set("succ.minorities_with_war_share", Share(s.MinoritiesWithWar - a.MinoritiesWithWar, minors), $"{minors} minorities begun");

        int risings = s.AimLiberties - a.AimLiberties + s.AimCrown - a.AimCrown + s.AimIndependence - a.AimIndependence;
        string aims = $"{risings} risings: {s.AimLiberties - a.AimLiberties} for redress, {s.AimCrown - a.AimCrown} for the crown, {s.AimIndependence - a.AimIndependence} for independence; " +
                      $"{s.DemandsYielded - a.DemandsYielded} demands yielded ({s.DemandsDeposed - a.DemandsDeposed} the crown, {s.DemandsCouncil - a.DemandsCouncil} a council, " +
                      $"{s.DemandsRedress - a.DemandsRedress} redress, {s.DemandsLeave - a.DemandsLeave} leave to go), {s.DemandsRefused - a.DemandsRefused} refused";
        r.Set("succ.rising_aim_crown_share", Share(s.AimCrown - a.AimCrown, risings), aims);
        r.Set("succ.rising_aim_independence_share", Share(s.AimIndependence - a.AimIndependence, risings), aims);
        int demands = s.DemandsYielded - a.DemandsYielded + s.DemandsRefused - a.DemandsRefused;
        r.Set("succ.demands_yielded_share", Share(s.DemandsYielded - a.DemandsYielded, demands), aims);
        int att = s.Attainders - a.Attainders;
        r.Set("succ.attainders_reversed_share", Share(s.Restorations - a.Restorations, att), $"{att} houses attainted, {s.Executions - a.Executions} leaders executed");
    }

    static double? Share(int n, int d) => d > 0 ? (double)n / d : null;
}
