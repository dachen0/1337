using Sim.State;

namespace Sim;

// Why wars begin, stage 1 (docs/design/war_motives.md §2.1, §5 stage 1): the occasions for war a court has, read from
// the state as it stands. Nothing here is stored: an occasion is what the state says now (a death and its date in the
// reigns, a claim in the cessions or the claims, a wrong in the grievances, a truce and its end, a war elsewhere), so a
// loaded game lists exactly what the game it was saved from would. No random draws, no writes.

/// <summary>What gives a court an occasion for war (design §2.1). Kinds with no detector in this build are listed so
/// that the list says what is missing.</summary>
public enum WarOccasionKind : byte
{
    /// <summary>The target's ruler died within war_occasion_months: a new reign (R§1.2, Kokkonen and Sundell).</summary>
    Succession = 0,
    /// <summary>A minor holds the target's throne and a regent or a council governs (standing while it lasts).</summary>
    Minority = 1,
    /// <summary>The target's throne is contested: a contest open in its succession, or a war for its throne.</summary>
    ContestedThrone = 2,
    /// <summary>Our ruler stands in the line of the target's crown or holds a recorded claim to it.</summary>
    ThroneClaim = 3,
    /// <summary>Land we lost in a peace within lost_claim_years, held by the target.</summary>
    LostLand = 4,
    /// <summary>A recorded claim of ours (the claims of the record) on land the target holds.</summary>
    RecordedClaim = 5,
    /// <summary>Land next to ours whose people are mostly of our culture, held by a realm of another: the nineteenth
    /// century's cause, listed so that it can be counted; by the coordinator's default on design §8 question 7 it is a
    /// want of the people and lords across the border, not a right, and needs an occasion of the period to be taken up.</summary>
    CulturalMajority = 6,
    /// <summary>A wrong to avenge: a truce broken with us, an unjust war on us, a payment promised and not made.</summary>
    Wrong = 7,
    /// <summary>A tie broken: homage renounced or tribute unpaid.</summary>
    TieBroken = 8,
    /// <summary>Raids suffered on the border. No detector: raids happen only inside wars in this build (design §3).</summary>
    Raided = 9,
    /// <summary>The lords' petition: the realm's war party holds at least will_not_fight_share of the lords' strength
    /// (Interests.YearlyWarParty), the lords back a war on this target by that share, and among them is a lord with a want
    /// of his own (rents squeezed, sons without land).</summary>
    LordsPetition = 10,
    /// <summary>Men idle: free companies standing in our land, or companies in our pay at peace.</summary>
    IdleMen = 11,
    /// <summary>The target embargoes goods going from our markets.</summary>
    TradeRefused = 12,
    /// <summary>The target is at war with another realm or risen against within war_occasion_months.</summary>
    AtWarElsewhere = 13,
    /// <summary>A truce with the target runs out within the council's months, or ran out within war_occasion_months, with
    /// a claim or a wrong of ours against it standing.</summary>
    TruceEnding = 14,
    /// <summary>A full ally of ours is at war with the target and we are not in that war.</summary>
    AllyCalled = 15,
    /// <summary>The target gained land within war_occasion_months in which we have a stake (court step 4: we gave it up,
    /// lost it before, claim it, or guarantee the giver).</summary>
    NeighbourGrew = 16,
    /// <summary>A holy war preached or a standing licence (the Order's Reisen). No detector: it waits for the church as an
    /// actor (coordinator's default on design §8 question 6).</summary>
    HolyWar = 17,
}

/// <summary>Who stands behind an occasion: whose stake it is.</summary>
public enum WarSponsor : byte { Crown = 0, Lords = 1, House = 2, Marshal = 3, Towns = 4, Ally = 5 }

/// <summary>
/// One occasion on a court's list: its kind, the court, the target (-1: none, as for idle men), the day the change that
/// made it happened or, for a standing occasion, the day it began to hold as the state records it (WarCouncil.cs
/// StandingSince; -1: no date in the state), its sponsor, and the provinces it names (claims).
/// </summary>
public sealed record WarOccasion(WarOccasionKind Kind, int Country, int Target, int Since, WarSponsor Sponsor, int[] Provinces)
{
    /// <summary>A claim or a wrong of the period: what the present justification reads, without the cultural majority.</summary>
    public bool OfThePeriod => Kind != WarOccasionKind.CulturalMajority;
}

public sealed partial class Simulation
{
    /// <summary>The kinds the detectors can find in this build (Raided and HolyWar have none).</summary>
    public static bool Detected(WarOccasionKind k) => k is not (WarOccasionKind.Raided or WarOccasionKind.HolyWar);

    /// <summary>
    /// Every occasion for war <paramref name="c"/> has today: against each realm it may consider (its land and sea
    /// neighbours, as the present AI's <c>WarCandidates</c>, and the enemies of its full allies), and the occasions with
    /// no target (men idle). Reads the state only. Between days (the council) the day's lookups may be filled; inside the
    /// AI's day use <see cref="OccasionsAgainst"/> with <c>inDay</c>.
    /// </summary>
    public List<WarOccasion> OccasionsOf(int c)
    {
        var list = new List<WarOccasion>();
        if (c < 0 || c >= State.Countries.Count || !State.Countries[c].Alive) return list;
        var targets = new SortedSet<int>();
        foreach (int n in WarCandidates(c)) targets.Add(n);
        foreach (var al in Dip.Alliances)
        {
            if (al.Kind != AllianceKind.Full) continue;
            int ally = al.A == c ? al.B : al.B == c ? al.A : -1;
            if (ally < 0) continue;
            foreach (var w in WarsOf(ally))
            {
                if (SideOf(w, c) != 0) continue;
                foreach (int e in SideOf(w, ally) == 1 ? w.Defenders : w.Attackers) targets.Add(e);
            }
        }
        targets.Remove(c);
        // The lords' petition needs a lord with a want of his own: none, and no target is weighed for it.
        bool want = false;
        if (StructuresIfAny(c) is { } cs && cs.WarParty >= STR.WillNotFightShare)
            foreach (int id in LordsOf(c))
            {
                var l = State.Realm.Lords[id];
                if (LordSqueeze(l) >= 0.05 || UnprovidedSons(l) > 0) { want = true; break; }
            }
        foreach (int n in targets) OccasionsAgainst(c, n, list, inDay: false, lordsWant: want);
        IdleMenOf(c, list);
        return list;
    }

    /// <summary>
    /// The occasions <paramref name="c"/> has against <paramref name="n"/>, added to <paramref name="into"/>. With
    /// <paramref name="inDay"/> (called from inside the AI's decision): only lookups the AI has already made for this
    /// pair today, or none cached for the day (a crown's claim by blood is reckoned afresh, not through the day's cache),
    /// and the lords' answers as the weighing has just reckoned them (<paramref name="weighed"/>). Without
    /// <paramref name="lordsWant"/> (no lord of the court has a want of his own: <see cref="OccasionsOf"/>) the lords'
    /// petition is not looked for.
    /// </summary>
    public void OccasionsAgainst(int c, int n, List<WarOccasion> into, bool inDay, WarWeighing? weighed = null, bool lordsWant = true)
    {
        if (n < 0 || n >= State.Countries.Count || n == c) return;
        var tc = State.Countries[n];
        if (!tc.Alive) return;
        int now = State.Day, window = D.WarOccasionMonths * 30;

        // The target's throne: a death, a minor, a contest (R§1.2).
        if (tc.Reigns.Count >= 2)
        {
            var reign = tc.Reigns[^1];
            var before = tc.Reigns[^2];
            if (before.Ended == ReignEnd.Death && now - reign.Start <= window)
                into.Add(new WarOccasion(WarOccasionKind.Succession, c, n, reign.Start, WarSponsor.Crown, Array.Empty<int>()));
        }
        if (tc.Minority)
            into.Add(new WarOccasion(WarOccasionKind.Minority, c, n, tc.Reigns.Count > 0 ? tc.Reigns[^1].Start : -1, WarSponsor.Crown, Array.Empty<int>()));
        int contested = -1;
        if (State.Succession != null)
            foreach (var x in Sx.Contests) if (x.Realm == n) { contested = x.Opened; break; }
        if (contested < 0)
            foreach (var w in WarsOf(n))
                if (w.Aim == WarAimKind.Throne && w.Defender == n) { contested = w.StartDay; break; }
        if (contested >= 0) into.Add(new WarOccasion(WarOccasionKind.ContestedThrone, c, n, contested, WarSponsor.Crown, Array.Empty<int>()));

        // Claims: by blood to the crown, lost land, the record's claims, and the cultural majority (listed apart).
        if (ThroneClaimAfresh(c, n, inDay))
            into.Add(new WarOccasion(WarOccasionKind.ThroneClaim, c, n, StandingSince(WarOccasionKind.ThroneClaim, c, n, Array.Empty<int>()), WarSponsor.House, Array.Empty<int>()));
        EnsureHistory();
        List<int>? lost = null, recorded = null, cultural = null;
        var cul = CulturalClaims(c);
        foreach (int p in ProvincesOf(n))
        {
            if (c < lostClaims.Length && lostClaims[c].Contains(p)) (lost ??= new()).Add(p);
            else if (c < recordedClaims.Length && recordedClaims[c].Contains(p)) (recorded ??= new()).Add(p);
            else if (cul.Contains(p)) (cultural ??= new()).Add(p);
        }
        if (lost != null) into.Add(new WarOccasion(WarOccasionKind.LostLand, c, n, LastCession(c, n, lost), WarSponsor.Crown, lost.ToArray()));
        if (recorded != null)
        {
            var ps = recorded.ToArray();
            into.Add(new WarOccasion(WarOccasionKind.RecordedClaim, c, n, StandingSince(WarOccasionKind.RecordedClaim, c, n, ps), WarSponsor.Crown, ps));
        }
        if (cultural != null)
        {
            var ps = cultural.ToArray();
            into.Add(new WarOccasion(WarOccasionKind.CulturalMajority, c, n, StandingSince(WarOccasionKind.CulturalMajority, c, n, ps), WarSponsor.Crown, ps));
        }

        // Wrongs and broken ties: the grievances the present justification reads (at -10 or worse).
        int wrong = -1, tie = -1;
        foreach (int i in GrievancesFrom(c))
        {
            var g = Dip.Grievances[i];
            if (g.Against != n || GrievanceNow(g) > -10) continue;
            switch (g.Kind)
            {
                case GrievanceKind.BrokeTruceWithUs or GrievanceKind.UnjustWarOnUs or GrievanceKind.BrokePayment:
                    wrong = Math.Max(wrong, g.Day); break;
                case GrievanceKind.RenouncedHomage or GrievanceKind.UnpaidTribute:
                    tie = Math.Max(tie, g.Day); break;
            }
        }
        if (wrong >= 0) into.Add(new WarOccasion(WarOccasionKind.Wrong, c, n, wrong, WarSponsor.Crown, Array.Empty<int>()));
        if (tie >= 0) into.Add(new WarOccasion(WarOccasionKind.TieBroken, c, n, tie, WarSponsor.Crown, Array.Empty<int>()));

        // The lords' petition: a lord with a want of his own (his rents squeezed, or sons without land: the lords
        // YearlyWarParty marks as remembering that the king will not fight) backs a war on this target, in a realm whose
        // war party (reckoned on 1 January) holds will_not_fight_share of the lords' strength and whose lords back this
        // war by that share now (on a war view built afresh).
        if (lordsWant && LordsOf(c).Count > 0 && StructuresIfAny(c) is { } cs && cs.WarParty >= STR.WillNotFightShare)
        {
            var lw = weighed ?? LordsAfresh(c, n);
            if (lw.Support >= STR.WillNotFightShare && lw.Lords.Exists(Petitions))
                into.Add(new WarOccasion(WarOccasionKind.LordsPetition, c, n, StandingSince(WarOccasionKind.LordsPetition, c, n, Array.Empty<int>()), WarSponsor.Lords, Array.Empty<int>()));
        }

        // Trade refused: the target's embargo on goods to our markets.
        if (tc.Trade is { } tt)
            foreach (var e in tt.Embargoes)
                if (e.Target == c) { into.Add(new WarOccasion(WarOccasionKind.TradeRefused, c, n, e.Since, WarSponsor.Towns, Array.Empty<int>())); break; }

        // The target at war elsewhere, or risen against, within the window (an opening: R§1.2).
        int elsewhere = -1;
        foreach (var w in WarsOf(n))
        {
            if (SideOf(w, c) != 0 || w.StartDay >= now && inDay) continue;
            if (now - w.StartDay <= window) elsewhere = Math.Max(elsewhere, w.StartDay);
        }
        if (elsewhere >= 0) into.Add(new WarOccasion(WarOccasionKind.AtWarElsewhere, c, n, elsewhere, WarSponsor.Crown, Array.Empty<int>()));

        // A truce running out with the quarrel unsettled.
        foreach (var t in State.Truces)
        {
            if (t.WarId >= 0 || !(t.A == c && t.B == n || t.A == n && t.B == c)) continue;
            if (t.Until > now + D.WarCouncilMonths * 30 || now - t.Until > window) continue;
            bool quarrel = lost != null || recorded != null || wrong >= 0 || tie >= 0 || into.Exists(o => o.Target == n && o.Kind == WarOccasionKind.ThroneClaim);
            if (quarrel) into.Add(new WarOccasion(WarOccasionKind.TruceEnding, c, n, t.Until, WarSponsor.Crown, Array.Empty<int>()));
            break;
        }

        // An ally's war: a full ally at war with the target, we not in it.
        foreach (var w in WarsOf(n))
        {
            if (SideOf(w, c) != 0) continue;
            var other = SideOf(w, n) == 1 ? w.Defenders : w.Attackers;
            int since = -1;
            foreach (int x in other)
                if (AllianceBetween(c, x) is { Kind: AllianceKind.Full }) { since = w.StartDay; break; }
            if (since >= 0) { into.Add(new WarOccasion(WarOccasionKind.AllyCalled, c, n, since, WarSponsor.Ally, Array.Empty<int>())); break; }
        }

        // The target grew by land in which we have a stake (court step 4's reading; its list is rebuilt when a cession
        // is added, so reading it inside the day is safe).
        if (RecentCessionsTo(n) is { } gained)
        {
            int grew = -1;
            foreach (var x in gained)
                if (now - x.Day <= window && StakeIn(c, x) != null) grew = Math.Max(grew, x.Day);
            if (grew >= 0) into.Add(new WarOccasion(WarOccasionKind.NeighbourGrew, c, n, grew, WarSponsor.Crown, Array.Empty<int>()));
        }
    }

    /// <summary><paramref name="c"/>'s lords' answers to a war on <paramref name="n"/> for the aim a ruler would name, on a
    /// war view built afresh (as the weighing's).</summary>
    WarWeighing LordsAfresh(int c, int n)
    {
        var (aim, provinces) = SuggestAim(c, n);
        var w = new WarWeighing { Country = c, Target = n, Aim = aim, Provinces = provinces };
        LordsOnWar(c, n, aim, provinces, w, explain: false);
        return w;
    }

    /// <summary>A lord who backs the war with a want of his own: his rents 5% or more below their average, or sons
    /// without land (as YearlyWarParty picks the lords who remember that the king will not fight).</summary>
    static bool Petitions(PartyStake l) => l.For && (l.Squeeze >= 0.05 * 12 || l.Sons > 0);

    /// <summary>
    /// An opening (design §2.1): an occasion made by a change within war_occasion_months (a death, a minority's first
    /// year, a contest, a wrong, a broken tie, a war elsewhere, a truce run out, an ally's war, a neighbour's gain, an
    /// embargo laid). The rest stand: claims, the cultural majority, the lords' petition, a minority after its first
    /// year, idle men.
    /// </summary>
    public bool IsOpening(WarOccasion o, int day) =>
        o.Since >= 0 && day - o.Since <= D.WarOccasionMonths * 30
        && o.Kind is not (WarOccasionKind.LostLand or WarOccasionKind.RecordedClaim or WarOccasionKind.CulturalMajority or WarOccasionKind.ThroneClaim
            or WarOccasionKind.LordsPetition or WarOccasionKind.IdleMen);

    /// <summary>The day of the last cession by which <paramref name="c"/> lost one of <paramref name="provinces"/> to anyone.</summary>
    int LastCession(int c, int n, List<int> provinces)
    {
        int day = -1;
        foreach (var x in Dip.Cessions)
            if (x.From == c && provinces.Contains(x.Province)) day = Math.Max(day, x.Day);
        return day;
    }

    /// <summary>
    /// <paramref name="a"/>'s claim by blood to <paramref name="b"/>'s crown, as <c>DynasticClaim</c> reads it. Inside
    /// the AI's day it is reckoned afresh (<c>ForeignClaimants</c>), so that the shadow never fills the day's cache of a
    /// crown's claimants before the game would.
    /// </summary>
    bool ThroneClaimAfresh(int a, int b, bool inDay)
    {
        if (!inDay || !SR.Enabled) return DynasticClaim(a, b) != null;
        var rb = RulerOf(b);
        if (rb == null || RulerOf(a) == null) return false;
        foreach (var (country, _) in ForeignClaimants(b, rb)) if (country == a) return true;
        return false;
    }

    /// <summary>Men idle (design §2.1): free companies standing in <paramref name="c"/>'s land, or in its pay at peace.</summary>
    void IdleMenOf(int c, List<WarOccasion> into)
    {
        if (State.Musters is not { } mu || mu.Companies.Count == 0) return;
        bool atPeace = WarsOf(c).Count == 0;
        foreach (var co in mu.Companies)
        {
            bool here = co.Employer < 0 && co.Location >= 0 && State.Provinces[co.Location].Owner == c;
            bool ours = co.Employer == c && atPeace;
            if (!here && !ours) continue;
            into.Add(new WarOccasion(WarOccasionKind.IdleMen, c, -1, ours ? co.Hired : -1, WarSponsor.Marshal, Array.Empty<int>()));
            return;
        }
    }
}
