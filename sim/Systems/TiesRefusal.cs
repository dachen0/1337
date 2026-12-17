using Sim.State;

namespace Sim;

// A refusal that can happen (orders.md "As built: refusal at an opening"; research in docs/research/other_orders.md §9).
// In the record tributaries stopped paying when their overlord could not come soon, not when its strength had faded for
// good: Moscow from 1374 while the Horde was split between khans and Mamai ruled through puppets (punished 1378, 1380,
// and 1382 by the khan who reunited it); Vlad of Wallachia while Mehmed II was away at Trebizond in 1461 and with
// Hungary's backing (punished 1462); Moldavia's homage to Poland in 1387 while Hungary's crown was contested; Melaka's
// tribute to the Ming "for protection from the constant threat of Siamese attack" (Siam attacked in 1446 and 1456 and was
// beaten off); Ifat under a new ruler (punished at once, 1332, by an emperor whose court moved with his army). With
// tie_openings_enabled (and realm ties on):
//  - Busy elsewhere: the overlord's free strength is what its wars leave free (the share of its side's strength its
//    enemies' strength takes), not a flat tie_war_free.
//  - An opening opens the question: the overlord at war elsewhere, its throne contested, a minor on it, a protector of
//    the subject at war with it, with war motives' window (war_occasion_months, IsOpening). The subject weighs its sum at
//    the next due after such an opening begins, not only once a year.
//  - Cover: a third power that would stand by the subject against its overlord (an ally, a guarantor, another overlord,
//    or the overlord's enemy in a war) takes from the fear of punishment its free strength against the overlord's, times
//    its reach to the subject. A subject that refuses under a rival's cover asks that rival for a tie of gifts.
//  - Punishment later: an overlord busy at the refusal punishes when it is free, while the refusal is followed (3 years).
//  - The punished row counts refusals of an overlord whose pull at peace (all its strength free, no new-ruler or contest
//    factor) is above 0.5: a strong overlord refused at an opening. The momentary pull at an opening is low by design.

public sealed partial class Simulation
{
    /// <summary>Openings and cover are on (tie_openings_enabled, with realm ties on).</summary>
    public bool TieOpeningsOn => RealmTiesOn && D.TieOpeningsEnabled;

    /// <summary>
    /// The share of <paramref name="c"/>'s strength its wars take: in each war, its enemies' strength over its own side's,
    /// summed over its wars, at most 1. (Off: 1 − tie_war_free while at war.)
    /// </summary>
    public double TieCommitted(int c)
    {
        if (!TieOpeningsOn) return AtWarAny(c) ? 1 - D.TieWarFree : 0;
        double share = 0;
        foreach (var w in WarsOf(c))
        {
            int side = SideOf(w, c);
            if (side == 0) continue;
            double ours = 0, theirs = 0;
            foreach (int x in w.Attackers) if (side > 0) ours += Strength(x); else theirs += Strength(x);
            foreach (int x in w.Defenders) if (side < 0) ours += Strength(x); else theirs += Strength(x);
            share += ours > 0 ? Math.Min(1, theirs / ours) : 1;
        }
        return Math.Min(1, share);
    }

    /// <summary>The pull of <paramref name="overlord"/> at peace: all its strength free and no new-ruler or contest factor
    /// (the punished row's "strong overlord").</summary>
    public double TiePullAtPeace(int overlord, int subject, int people, double days)
    {
        double them = subject >= 0 ? Strength(subject) : TiePeopleMen(people);
        double st = Math.Min(1, Strength(overlord) / Math.Max(1, them) / Math.Max(1e-9, D.TieFullStrength));
        return TieReach(days) * st * Math.Max(0, 1 + Standing(overlord) / 200);
    }

    /// <summary>
    /// The openings a country subject has against its overlord today, as war motives names them (design §2.1): the
    /// overlord at war elsewhere or risen against, its throne contested, a minor on it, a protector of the subject at war
    /// with it. Only those still within war_occasion_months (IsOpening). The overlord's death is the renewal's (OpenTie).
    /// </summary>
    public List<WarOccasion> TieOpenings(Tie t)
    {
        var list = new List<WarOccasion>();
        int s = t.Subject, o = t.Overlord;
        if (s < 0 || !State.Countries[o].Alive) return list;
        void Add(WarOccasionKind k, int since)
        {
            var x = new WarOccasion(k, s, o, since, WarSponsor.Crown, Array.Empty<int>());
            if (IsOpening(x, State.Day)) list.Add(x);
        }
        int elsewhere = -1, protector = -1;
        foreach (var w in WarsOf(o))
        {
            if (SideOf(w, s) != 0) continue;
            elsewhere = Math.Max(elsewhere, w.StartDay);
            foreach (int e in SideOf(w, o) > 0 ? w.Defenders : w.Attackers)
                if (TieProtects(e, s, o)) { protector = Math.Max(protector, w.StartDay); break; }
        }
        if (elsewhere >= 0) Add(WarOccasionKind.AtWarElsewhere, elsewhere);
        if (protector >= 0) Add(WarOccasionKind.AllyCalled, protector);
        var oc = State.Countries[o];
        if (TieContested(o))
        {
            int since = -1;
            foreach (var x in Sx.Contests) if (x.Realm == o && x.Outcome == ContestOutcome.Open) since = Math.Max(since, x.Opened);
            foreach (var w in WarsOf(o)) if (w.Aim == WarAimKind.Throne && w.Defender == o) since = Math.Max(since, w.StartDay);
            foreach (var rs in Sx.Risings) if (rs.Crown == o && rs.Outcome == 0 && rs.Aim == RisingAim.Crown) since = Math.Max(since, rs.Day);
            Add(WarOccasionKind.ContestedThrone, since);
        }
        if (oc.Minority && oc.Reigns.Count > 0) Add(WarOccasionKind.Minority, oc.Reigns[^1].Start);
        return list;
    }

    /// <summary>The day the latest opening against the tie's overlord began (-1: none open).</summary>
    int TieOpeningSince(Tie t)
    {
        if (!TieOpeningsOn || t.Subject < 0) return -1;
        int since = -1;
        foreach (var x in TieOpenings(t)) since = Math.Max(since, x.Since);
        return since;
    }

    /// <summary>Would <paramref name="r"/> stand by <paramref name="s"/> against <paramref name="o"/>: its ally, its
    /// guarantor, or another overlord it is tied to?</summary>
    bool TieProtects(int r, int s, int o)
    {
        if (r == s || r == o || r < 0) return false;
        if (AllianceBetween(r, s) != null) return true;
        foreach (var g in Dip.Guarantees) if (g.Guarantor == r && g.Protected == s) return true;
        foreach (var t in TiesOwedBy(s)) if (t.Overlord == r && !t.Open) return true;
        return false;
    }

    /// <summary>
    /// Cover (with openings on): the best third power that would stand by the subject against its overlord (an ally, a
    /// guarantor, another overlord of the subject, or a realm at war with the overlord): its free strength over the
    /// overlord's, at most 1, times its reach to the subject. The fear of punishment is taken down by this share.
    /// </summary>
    double TieCover(int overlord, int subject, out int from)
    {
        from = -1;
        if (!TieOpeningsOn || subject < 0) return 0;
        var cands = new SortedSet<int>();
        foreach (var al in Dip.Alliances) if (al.A == subject || al.B == subject) cands.Add(al.A == subject ? al.B : al.A);
        foreach (var g in Dip.Guarantees) if (g.Protected == subject) cands.Add(g.Guarantor);
        foreach (var t in TiesOwedBy(subject)) if (!t.Open) cands.Add(t.Overlord);
        foreach (var w in WarsOf(overlord)) foreach (int e in SideOf(w, overlord) > 0 ? w.Defenders : w.Attackers) cands.Add(e);
        cands.Remove(overlord); cands.Remove(subject);
        double oFree = Math.Max(1, TieFreeStrength(overlord)), best = 0;
        foreach (int r in cands)
        {
            if (r < 0 || r >= State.Countries.Count || !State.Countries[r].Alive || AtWar(r, subject)) continue;
            double c = Math.Min(1, TieFreeStrength(r) / oFree) * TieReach(TieDaysFrom(r, subject, -1));
            if (c > best) { best = c; from = r; }
        }
        return best;
    }

    /// <summary>
    /// A subject that refused under a rival's cover asks that rival for a tie of gifts (Melaka's tribute to the Ming,
    /// Moldavia's homage to Poland): made when the rival is not already its overlord, the due is worth sending, and the
    /// subject's sum for it holds.
    /// </summary>
    void TieSeekProtector(int subject, int rival, int refused)
    {
        if (!TieOpeningsOn || rival < 0 || rival == refused || !State.Countries[rival].Alive || !State.Countries[subject].Alive || AtWar(rival, subject)) return;
        foreach (var t in TiesOwedBy(subject)) if (t.Overlord == rival) return;
        double share = TiePeaceShare(TieGrade.Gifts);
        var s = TieSubjectSum(rival, subject, -1, TieGrade.Gifts, share);
        if (!s.Keeps || s.Due < D.TieMinDue) return;
        var made = MakeTie(rival, subject, -1, TieGrade.Gifts, share, 12, TieOrigin.Protection);
        if (made != null) TieS!.Counts.MadeForProtection++;
    }

    /// <summary>A battle won (Military.cs): its day for each winning country (the new-ruler rule's "until he wins a
    /// battle", orders.md §1; the Aztec ruler's first campaign, a khan's first raid).</summary>
    internal void TieBattleWon(int[] winners)
    {
        if (TieS is not { } ts) return;
        foreach (int c in winners) if (c >= 0) ts.Victories[c] = State.Day;
    }

    /// <summary>Has <paramref name="c"/> won a battle since <paramref name="day"/>?</summary>
    public bool TieWonSince(int c, int day) => TieS is { } ts && ts.Victories.TryGetValue(c, out int d) && d >= day;

    /// <summary>
    /// Refusals followed (monthly): an overlord that could not punish at the refusal (busy, or not yet free to declare)
    /// punishes when it can, while the refusal is followed, if the subject is not tied to it again and its side still says so.
    /// </summary>
    void TiePunishLater()
    {
        if (!TieOpeningsOn) return;
        var ts = TieS!;
        foreach (var r in ts.Refusals.ToList())
        {
            if (IsPlayer(r.Overlord) || !State.Countries[r.Overlord].Alive || !State.Countries[r.Subject].Alive || AtWarAny(r.Overlord)) continue;
            if (AtWar(r.Overlord, r.Subject)) continue;
            bool tied = false;
            foreach (var t in TiesOwedBy(r.Subject)) if (t.Overlord == r.Overlord) { tied = true; break; }
            if (tied) continue;
            var s = TieSubjectSum(r.Overlord, r.Subject, -1, r.Grade, r.Share > 0 ? r.Share : TiePeaceShare(r.Grade));
            if (TiePunish(r.Overlord, r.Subject, r.Grade, s, TieOverlordSide(r.Overlord, s))) ts.Counts.PunishedLater++;
        }
    }
}
