namespace Sim.State;

// Territorial claims recorded in diplomacy (sim/Systems/ProvinceClaims.cs): a claimant's right to a province held by
// another realm, with where the record came from and when. Not a transfer: a claim is evidence of a dispute and says
// nothing about whether the holder has just expanded (docs/design/court.md, "Separate a claim from a transfer").
// Claims to crowns (succession) are another record (SuccessionState on agent/succession). Enum values are stored in
// saves: never renumber.

/// <summary>Where a recorded claim came from.</summary>
public enum ClaimOrigin : byte
{
    /// <summary>A world's start history (history/diplomacy.json, "claims"): a dispute standing at the start date.</summary>
    StartHistory = 0,
    Possession = 1, // frontiers stage 1 (Founding.cs): a post founded in unheld country, possession by occupation that nobody else need recognise
}

/// <summary>
/// A claim recorded in diplomacy: <see cref="Claimant"/> claims <see cref="Province"/>, which <see cref="Holder"/> held
/// when it was recorded. It justifies a war for the province and colours opinion like a claim on lost land, lasts
/// <c>Defines.LostClaimYears</c> from <see cref="Day"/>, and is never counted as anyone's acquisition. Land lost in a
/// peace is not recorded here: its claim comes from the <see cref="Cession"/> of the actual transfer.
/// </summary>
public sealed class ProvinceClaim
{
    public int Province;
    public int Claimant;
    /// <summary>The realm holding the province when the claim was recorded.</summary>
    public int Holder;
    /// <summary>The day the claim was recorded (for a world's opening claims, the start date). It lapses from here.</summary>
    public int Day;
    /// <summary>The day the dispute dates from, as its source gives it ("since" in history/diplomacy.json), or -1 if not given.</summary>
    public int Since = -1;
    public ClaimOrigin Origin;
}
