using Sim.State;

namespace Sim;

/// <summary>The succession system's ledger series and invariants.</summary>
public sealed partial class Simulation
{
    static readonly bool successionLedgerKeys = RegisterSuccessionLedger();

    static bool RegisterSuccessionLedger()
    {
        LedgerInfo.Register("depositions", "Depositions", LedgerUnit.Count, "Realm", "Rulers deposed (by the lords, a rising or a war for the throne) during the year.", true);
        LedgerInfo.Register("succession_gifts", "Gifts for the succession", LedgerUnit.Gold, "Crown", "Gold given to the lords to swear to the heir during the year.", true);
        return true;
    }

    /// <summary>
    /// The succession system's part of <see cref="CheckInvariants"/>: records name living countries and existing
    /// characters, at most one open contest per realm, every open rising has its rebel country at war with (or
    /// followed by) its crown, captives are alive, ids are unique.
    /// </summary>
    void CheckSuccessionInvariants(Action<string> bad)
    {
        _ = successionLedgerKeys;
        int n = State.Countries.Count;
        bool Country(int c) => c >= 0 && c < n;
        var seen = new HashSet<int>();
        foreach (var cl in Sx.Claims)
        {
            if (!seen.Add(cl.Id)) bad($"claim {cl.Id}: id used twice");
            if (!Country(cl.Realm)) bad($"claim {cl.Id}: realm {cl.Realm} out of range");
            if (cl.Claimant < 0) bad($"claim {cl.Id}: no claimant");
            if (cl.Backer >= n) bad($"claim {cl.Id}: backer {cl.Backer} out of range");
        }
        var open = new HashSet<int>();
        foreach (var ct in Sx.Contests)
        {
            if (ct.Outcome != ContestOutcome.Open) bad($"contest {ct.Id}: decided but still open");
            if (!Country(ct.Realm)) { bad($"contest {ct.Id}: realm {ct.Realm} out of range"); continue; }
            if (!open.Add(ct.Realm)) bad($"contest {ct.Id}: a second open contest for {CountryName(ct.Realm)}");
            if (ct.Candidates.Count < 2) bad($"contest {ct.Id}: fewer than two candidates");
            if (ct.Decides < ct.Opened) bad($"contest {ct.Id}: decides before it opened");
        }
        foreach (var rs in Sx.Risings)
        {
            if (rs.Outcome != 0) continue;
            if (!Country(rs.Country) || !Country(rs.Crown)) { bad($"rising of {rs.Country} against {rs.Crown}: out of range"); continue; }
            var faction = State.Countries[rs.Country];
            if (!faction.Alive) continue; // closed at the crown's next monthly reckoning
            if (RealmOf(rs.Country).RebelFrom != rs.Crown) bad($"rising of {faction.Name}: its realm record names another crown");
            if (rs.Aim == RisingAim.Crown && rs.Claimant >= 0 && faction.Ruler != rs.Claimant && !rs.ClaimantDied)
                bad($"rising of {faction.Name}: its claimant {rs.Claimant} does not rule it");
        }
        foreach (var d in Sx.Demands)
        {
            if (!Country(d.Realm)) bad($"demand {d.Id}: realm out of range");
            if (d.Rebels.Count == 0 || d.Rebels[0] != d.Leader) bad($"demand {d.Id}: its leader is not its first rebel");
        }
        seen.Clear();
        foreach (var cp in Sx.Captives)
        {
            if (!seen.Add(cp.Character)) bad($"captive {cp.Character}: held twice");
            var c = Ch(cp.Character);
            if (c == null || !c.Alive) bad($"captive {cp.Character}: dead or unknown");
        }
        foreach (var x in Sx.Countries)
            if (x.FemaleRule is < 0 or > 2) bad($"female rule {x.FemaleRule} out of range");
        if (Sx.Countries.Count > n) bad($"succession records for {Sx.Countries.Count} countries, but there are {n}");
    }
}
