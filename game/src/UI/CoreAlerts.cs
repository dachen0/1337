using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The alerts the play-through review asked for that no system file raises itself: the treasury (empty, running
/// out, debts in arrears, troops unpaid), lords about to rise, truces ending, armies hungry. Calls to arms are
/// DiplomacyPanel.cs's, blockades and landings SeaUi.cs's. Each opens the panel that answers it.
/// </summary>
public static class CoreAlerts
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.Alerts(new AlertSource { Id = "treasury", Label = "Treasury and debts", Order = 20, Collect = Treasury });
        r.Alerts(new AlertSource { Id = "lords", Label = "Lords about to rise", Order = 30, Collect = Lords });
        r.Alerts(new AlertSource { Id = "armies", Label = "Hungry or unpaid armies", Order = 40, Collect = Armies });
        r.Alerts(new AlertSource { Id = "truces", Label = "Truces ending", Order = 60, Collect = Truces });
    }

    static UiTarget Finance => UiTarget.OpenPanel("country", ":" + Tabs.Finance);

    static IEnumerable<Alert> Treasury(Simulation sim, int pc)
    {
        var c = sim.C(pc);
        double net = c.LastIncome - c.LastExpenses;
        int arrears = c.Finance.Loans.Count(l => l.Arrears > 0);
        if (arrears > 0)
            yield return new Alert($"Debts in arrears ({arrears})", Severity.Urgent)
            {
                Key = "arrears", Jump = Finance,
                Tip = $"{CountrySections.Plural(arrears, "loan is", "loans are")} past due and unpaid: each costs {Ui.F(sim.D.ArrearsPenalty * 100, 0)} more points " +
                      "of interest, and lenders remember. Repay, or borrow elsewhere, in the treasury.",
            };
        if (sim.TroopsUnpaid(pc))
            yield return new Alert("Troops unpaid", Severity.Urgent)
            {
                Key = "unpaid", Jump = Finance,
                Tip = "The crown has squeezed more forced loans from its subjects than they can give: wages go unpaid, and unpaid armies lose morale and desert.",
            };
        if (c.Treasury < 0)
            yield return new Alert("Treasury empty", Severity.Urgent)
            {
                Key = "empty", Jump = Finance,
                Tip = $"{Ui.F(c.Treasury, 0)} gold: the crown lives on forced loans. Cut the army or the household, or borrow.",
            };
        else if (net < 0 && c.Treasury / -net < 6)
            yield return new Alert($"Gold for {Ui.F(Math.Max(0, c.Treasury / -net), 0)} months", Severity.Warning)
            {
                Key = "running-out", Jump = Finance,
                Tip = $"We spend {Ui.F(-net, 1)} gold a month more than we take in, and have {Ui.F(c.Treasury, 0)}: army upkeep is {Ui.F(sim.ArmyUpkeep(pc), 1)}, " +
                      $"income {Ui.F(c.LastIncome, 1)}. Disband regiments, retrench, or borrow before the treasury is empty.",
            };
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

    static IEnumerable<Alert> Armies(Simulation sim, int pc)
    {
        foreach (var a in sim.ArmiesOf(pc))
        {
            var sup = sim.Supply(a);
            if (sup.Ratio <= 1.05) continue;
            yield return new Alert($"{a.Name} hungry", sup.Ratio > 1.5 ? Severity.Urgent : Severity.Warning)
            {
                Key = $"hungry:{a.Id}", Jump = UiTarget.Army(a.Id),
                Tip = $"{Ui.K(sup.Load)} men in {sim.ProvinceName(a.Location)} eat {Ui.F(sup.Ratio * 100, 0)}% of the food the land and convoys give ({Ui.K(sup.Capacity)} a month): " +
                      "men die and desert, morale falls, and the land is stripped. Move to richer or friendly land, split the army, or wait for the harvest.",
            };
        }
    }

    static IEnumerable<Alert> Truces(Simulation sim, int pc)
    {
        int day = sim.State.Day;
        foreach (var t in sim.State.Truces.Where(t => (t.A == pc || t.B == pc) && t.Until - day <= 90 && t.Until >= day).OrderBy(t => t.Until))
        {
            int other = t.A == pc ? t.B : t.A;
            yield return new Alert($"Truce with {sim.CountryName(other)}: {t.Until - day} days", Severity.Info)
            {
                Key = $"truce:{other}", Jump = UiTarget.OpenPanel("country", $"{sim.C(other).Tag}:{Tabs.Diplomacy}"),
                Tip = $"Our truce with {sim.CountryName(other)} ends on {new Date(t.Until).ToShort()}: after that either may declare war without breaking it.",
            };
        }
    }
}
