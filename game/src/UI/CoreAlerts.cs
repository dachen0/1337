using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The alerts the play-through review asked for that no other source raises: lords aggrieved or about to rise (the
/// Realm tab, with the lord open). The treasury, unpaid troops, hungry armies and truces ending are the simulation's
/// checkers (sim/Systems/Alerts.cs, shown through BusinessUi.cs); calls to arms and offers are the realm's business;
/// blockades and landings are SeaUi.cs's.
/// </summary>
public static class CoreAlerts
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.Alerts(new AlertSource { Id = "lords", Label = "Lords about to rise", Order = 30, Collect = Lords });
    }

    static IEnumerable<Alert> Lords(Simulation sim, int pc)
    {
        var rr = sim.RR;
        foreach (int id in sim.LordsOf(pc))
        {
            var l = sim.State.Realm.Lords[id];
            if (l.Loyalty >= rr.RevoltLoyalty || l.RestiveSince < 0) continue;
            int grievance = sim.State.Day - l.RestiveSince;
            var (rebels, rebel, loyal) = sim.RevoltOdds(l);
            bool strong = rebel >= rr.RevoltPowerRatio * loyal;
            bool ready = grievance >= rr.RevoltGrievanceDays && strong;
            string house = sim.HouseName(l.House);
            yield return new Alert(ready ? $"{house} may rise" : $"{house} aggrieved", ready ? Severity.Urgent : Severity.Warning)
            {
                Key = $"lord:{id}", Jump = UiTarget.OpenPanel("realm", $"{sim.C(pc).Tag}:{id}"),
                Tip = $"{sim.LordName(l)}: loyalty {Ui.F(l.Loyalty, 0)}, below {Ui.F(rr.RevoltLoyalty, 0)} for {grievance} days " +
                      $"(a lord rises only after {rr.RevoltGrievanceDays}). " +
                      (strong ? $"With {CountrySections.Plural(rebels.Count, "lord", "lords")} at its side it would be strong enough ({Ui.K(rebel)} against {Ui.K(loyal)})."
                              : $"It is not strong enough to rise yet ({Ui.K(rebel)} against {Ui.K(loyal)}).") +
                      "\nGifts and privileges raise its loyalty; the realm tab shows why it is unhappy.",
            };
        }
    }
}
