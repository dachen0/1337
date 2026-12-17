namespace Sim.Data;

public sealed partial class Defines
{
    /// <summary>
    /// Court step 3 (sim/Systems/Commitments.cs; docs/design/court.md "Let the decision bind"): a lord whose seat a peace
    /// moves may offer to remit his dues to the new crown if it confirms a privilege he holds; envoys carry a mandate;
    /// the first collection is recorded against the promise. Off: no state, no draws, and every game hashes as before.
    /// </summary>
    public bool CourtCommitments = false;
}
