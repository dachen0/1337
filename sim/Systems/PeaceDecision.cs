using Sim.State;

namespace Sim;

/// <summary>A receiver's weighing of terms of peace: the interest in points of war score (at or above zero it would
/// accept, the officers' and the panel's figure), the AI's answer, and the reason shown to the sender.</summary>
public readonly record struct PeaceWeighing(double Interest, bool Accept, string Reason);

public sealed partial class Simulation
{
    /// <summary>
    /// One weighing of an offer of peace for every way a court answers it (court step 3, docs/design/court.md): the AI's
    /// direct answer (<see cref="EvaluatePeace"/>), an AI court through the queue (<see cref="PeaceOfferKind.ChooseForAi"/>),
    /// a delegated officer and the player's view of the item (<see cref="PeaceOfferKind.Interest"/>), and a receiver that
    /// waited for a grantor's reply to its holders (Commitments.cs). What the receiver gains or gives (in war score), its
    /// willingness to end the war, the ease of a separate peace for a leader, the room for a bargain, against what its
    /// war score lets it hope for; homage owed already to another rules it out.
    /// </summary>
    public PeaceWeighing WeighPeace(int receiver, War w, int other, PeaceTerms t, Breakdown? b = null)
    {
        int giver = t.Beneficiary == receiver ? other : receiver;
        double cost = PeaceCost(w, giver, t);
        double ws = WarScore(w, receiver);
        double will = Willingness(receiver, w);
        bool separate = !IsFullPeace(w, receiver, other);
        double ease = separate && IsLeader(w, receiver) ? D.SeparatePeaceEase : 0;
        double value = t.Beneficiary == receiver ? cost : -cost;
        bool ok = value + will + ease + D.PeaceAcceptSlack >= ws - 0.001;
        string reason = t.Beneficiary == receiver
            ? $"The deal is worth {cost:F0}% to them; with war score {ws:+0;-0;0}% they want at least {Math.Max(0, ws - will - ease - D.PeaceAcceptSlack):F0}%."
            : $"The deal costs them {cost:F0}%; they accept up to {Math.Max(0, will + ease + D.PeaceAcceptSlack - ws):F0}% " +
              $"(war score {ws:+0;-0;0}%, willingness {will:F0}%{(ease > 0 ? $", rid of one enemy {ease:F0}%" : "")}).";
        b?.Add(t.Beneficiary == receiver ? "What we gain, in war score" : "What we give, in war score", value);
        b?.Add("Our willingness to end the war", will);
        if (ease > 0) b?.Add("Rid of one enemy", ease);
        b?.Add("Room for a bargain", D.PeaceAcceptSlack);
        b?.Add("Our war score: what we could still hope for", -ws);
        double v = value + will + ease + D.PeaceAcceptSlack - ws + 0.001;
        if (t.Homage && OverlordOf(giver) >= 0 && OverlordOf(giver) != t.Beneficiary)
        {
            ok = false;
            reason = "They already owe homage to another.";
            b?.Add("Homage is already owed to another", -1000);
            v -= 1000;
        }
        return new PeaceWeighing(v, ok, reason);
    }
}
