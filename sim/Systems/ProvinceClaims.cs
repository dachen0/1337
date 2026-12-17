using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Territorial claims recorded in diplomacy (<see cref="ProvinceClaim"/>; docs/design/court.md, "Separate a claim from a
/// transfer"; notes in docs/design/court_experiment.md). A world's opening claims used to be written as cessions dated
/// the day before the start, so that each counted as land the claimant had lost; Relations.cs then also counted every
/// one as a recent acquisition of the holder, and the threat of growth rose for every holder of a disputed province
/// (on Earth, seed 1: 19 claims, 35 such records, 550 of 3,258 opening threat assessments raised). A claim now has a
/// record of its own: it gives the claimant the same claim (war aims, justification, peace costs, opinion) and gives
/// the holder no acquisition. Only <see cref="TransferProvince"/> records a cession, so only an actual transfer
/// counts as a gain, and the loser's claim on land lost in a peace comes from that cession as before.
/// <para>Claims to crowns are another matter (agent/succession: SuccessionState.Claims); these are claims to provinces.</para>
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Records a claim (a no-op for a claimant that holds the province or a repeat of the same claimant, province and origin).</summary>
    internal void RecordClaim(int claimant, int province, int holder, ClaimOrigin origin, int since = -1)
    {
        if (claimant < 0 || province < 0 || province >= State.Provinces.Length || claimant == holder) return;
        var list = Dip.ProvinceClaims ??= new List<ProvinceClaim>();
        foreach (var c in list)
            if (c.Claimant == claimant && c.Province == province && c.Origin == origin) return;
        list.Add(new ProvinceClaim { Province = province, Claimant = claimant, Holder = holder, Day = State.Day, Since = since, Origin = origin });
        conquestDay = -1;
        DiplomacyVersion++;
    }

    /// <summary>Does a hold a recorded claim on p (within <see cref="Defines.LostClaimYears"/> of its record, and not hold p now)?</summary>
    public bool RecordedClaim(int a, int p)
    {
        if (a < 0 || p < 0 || State.Provinces[p].Owner == a) return false;
        EnsureHistory();
        return a < recordedClaims.Length && recordedClaims[a].Contains(p);
    }

    /// <summary>The recorded claims on a province, oldest first (for the claim's provenance in the interface).</summary>
    public IEnumerable<ProvinceClaim> RecordedClaimsOn(int p)
    {
        if (Dip.ProvinceClaims == null) yield break;
        int from = State.Day - D.LostClaimYears * 365;
        foreach (var c in Dip.ProvinceClaims)
            if (c.Province == p && c.Day >= from) yield return c;
    }

    /// <summary>"recorded in the world's history at the start (a dispute since 1330)".</summary>
    public string ClaimProvenance(ProvinceClaim c) => c.Origin switch
    {
        ClaimOrigin.StartHistory => $"recorded in the world's history at the start{(c.Since >= 0 ? $" (a dispute since {new Date(c.Since).Year})" : "")}",
        ClaimOrigin.Possession => PossessionProvenance(c), // frontiers stage 1 (Founding.cs)
        _ => "recorded",
    };

    /// <summary>Called from EnsureHistory (Relations.cs): the provinces each country holds a live recorded claim on.</summary>
    void FillRecordedClaims(List<int>[] into, int claimFrom)
    {
        if (Dip.ProvinceClaims == null) return;
        foreach (var c in Dip.ProvinceClaims)
            if (c.Day >= claimFrom && c.Claimant >= 0 && c.Claimant < into.Length && !into[c.Claimant].Contains(c.Province))
                into[c.Claimant].Add(c.Province);
    }

    /// <summary>Yearly (YearlyDiplomacy): claims older than <see cref="Defines.LostClaimYears"/> are forgotten.</summary>
    void PruneRecordedClaims()
    {
        if (Dip.ProvinceClaims == null) return;
        int keep = State.Day - D.LostClaimYears * 365;
        if (Dip.ProvinceClaims.RemoveAll(c => c.Day < keep) > 0) conquestDay = -1;
    }

    /// <summary>
    /// Saves made before claims had a record of their own hold each opening claim as a cession dated the day before the
    /// world's start date (StartHistory wrote no origin). On load such a cession, if its two realms are a claimant and
    /// holder named in the world's history/diplomacy.json claims, becomes a recorded claim (origin StartHistory, dated
    /// the start, with the file's "since"): the claimant keeps its claim and the holder loses the acquisition it never
    /// made. Every other cession is a real transfer and stays. The saved threat assessment of the month stands until the
    /// first of the next month. Returns the number of records moved. No real transfer can carry that date: the game
    /// begins on the start date.
    /// </summary>
    public int MigrateStartClaims()
    {
        var claims = Data.StartDiplomacy.Claims;
        if (claims.Count == 0 || Dip.Cessions.Count == 0) return 0;
        if (HistorySetupData.SafeDay(Data.Scenario.StartDate) is not int start) return 0;
        var since = new Dictionary<(string, string), int>();
        foreach (var c in claims)
            since.TryAdd((c.Claimant, c.Holder), HistorySetupData.SafeDay(c.Since) ?? -1);
        int moved = 0;
        for (int i = 0; i < Dip.Cessions.Count; i++)
        {
            var c = Dip.Cessions[i];
            if (c.Day != start - 1 || c.From < 0 || c.To < 0 || c.From >= State.Countries.Count || c.To >= State.Countries.Count) continue;
            if (!since.TryGetValue((State.Countries[c.From].Tag, State.Countries[c.To].Tag), out int s)) continue;
            var list = Dip.ProvinceClaims ??= new List<ProvinceClaim>();
            if (!list.Any(x => x.Claimant == c.From && x.Province == c.Province && x.Origin == ClaimOrigin.StartHistory))
                list.Add(new ProvinceClaim { Province = c.Province, Claimant = c.From, Holder = c.To, Day = start, Since = s, Origin = ClaimOrigin.StartHistory });
            Dip.Cessions.RemoveAt(i--);
            moved++;
        }
        if (moved > 0) conquestDay = -1;
        return moved;
    }
}
