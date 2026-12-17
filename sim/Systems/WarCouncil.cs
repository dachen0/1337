using Sim.State;

namespace Sim;

// Why wars begin: the court's council in shadow (docs/design/war_motives.md §2.1, §5 stage 1 and stage 2 part 1). Once
// a season each court lists its occasions; at peace and under no overlord it weighs a target when an occasion against
// it is new since its last council: an opening, or a standing occasion that began to hold (a claim by blood from the
// later of the two reigns, a claim from the cession that put the land in the target's hands, the lords' petition from
// the first 1 January its war party held its share in the present years of peace). Each is weighed once, when it comes:
// no yearly sweep. Every day it reads is in the state, so a loaded game holds the same councils and weighs the same
// targets.

public sealed partial class Simulation
{
    int gameStartDay = int.MinValue;

    /// <summary>The scenario's first day (the data's start date).</summary>
    public int GameStartDay => gameStartDay != int.MinValue ? gameStartDay : gameStartDay = Date.Parse(Data.Scenario.StartDate).Days;

    /// <summary>The lords' answers already reckoned at today's councils, by court, target, aim and objective.</summary>
    readonly Dictionary<(int C, int N, WarAimKind Aim, string Objective), (List<PartyStake> Lords, double Support, double CrownShare)> councilLords = new();
    int councilLordsDay = -1;
    /// <summary>The councils are sitting (after the day's last system): the lords' answers may be kept for the day.</summary>
    bool warCouncilSitting;

    /// <summary>
    /// After the day's last system: the courts whose council falls today (once every war_council_months, staggered by
    /// id) list their occasions; those at peace and under no overlord weigh each target with an occasion that is new
    /// since the last council (its day within the period, the game's first day for what held at the start).
    /// </summary>
    void WarShadowDay()
    {
        int period = Math.Max(1, D.WarCouncilMonths) * 30;
        int n = State.Countries.Count;
        warCouncilSitting = true;
        try
        {
            for (int c = 0; c < n; c++)
            {
                if ((State.Day + c) % period != 0 || !State.Countries[c].Alive) continue;
                var council = new WarShadowCouncil { Day = State.Day, Country = c, AtWar = WarsOf(c).Count > 0, Subject = OverlordOf(c) >= 0 };
                council.Occasions.AddRange(OccasionsOf(c));
                if (!council.AtWar && !council.Subject)
                {
                    var weighed = new List<(int Target, WarAimKind Aim, int[] Provinces)>();
                    foreach (var o in council.Occasions)
                    {
                        if (o.Target < 0 || !Detected(o.Kind) || !IsNew(o, period)) continue;
                        if (CannotDeclareWar(c, o.Target) != null) continue;
                        var (aim, provinces) = AimFor(c, o);
                        if (weighed.Exists(x => x.Target == o.Target && x.Aim == aim && x.Provinces.AsSpan().SequenceEqual(provinces))) continue;
                        weighed.Add((o.Target, aim, provinces));
                        council.Weighed.Add(WeighWar(c, o.Target, aim, provinces, explain: false));
                    }
                }
                WarStakes?.Council(council);
            }
        }
        finally { warCouncilSitting = false; }
    }

    /// <summary>An occasion new since the last council: its day (the game's first day for what held at the start)
    /// within the council period.</summary>
    public bool IsNew(WarOccasion o, int period) => o.Since >= 0 && State.Day - Math.Max(o.Since, GameStartDay) < period;

    /// <summary>The aim an occasion names: its claimed provinces (the nearest and richest first), else the aim a ruler
    /// would name against the target (<see cref="SuggestAim"/>, no random choice).</summary>
    public (WarAimKind Aim, int[] Provinces) AimFor(int c, WarOccasion o)
    {
        if (o.Provinces.Length > 0)
            return (WarAimKind.Claim, o.Provinces.OrderByDescending(p => BordersCountry(p, c)).ThenByDescending(ProvinceValue).ThenBy(p => p)
                .Take(D.MaxAimProvinces).ToArray());
        return SuggestAim(c, o.Target);
    }

    /// <summary>The lords' answers kept for the day at the councils (not inside the AI's day, where the state still
    /// moves): null when not sitting or not yet reckoned.</summary>
    bool CouncilLords(int c, int n, WarAimKind aim, int[] objective, WarWeighing w)
    {
        if (!warCouncilSitting) return false;
        if (councilLordsDay != State.Day) { councilLords.Clear(); councilLordsDay = State.Day; }
        if (!councilLords.TryGetValue((c, n, aim, string.Join(",", objective)), out var kept)) return false;
        w.Lords.AddRange(kept.Lords);
        w.Support = kept.Support;
        w.CrownShare = kept.CrownShare;
        return true;
    }

    void KeepCouncilLords(int c, int n, WarAimKind aim, int[] objective, WarWeighing w)
    {
        if (!warCouncilSitting) return;
        councilLords[(c, n, aim, string.Join(",", objective))] = (w.Lords.ToList(), w.Support, w.CrownShare);
    }

    /// <summary>The day a standing occasion began to hold, read from the state: a claim by blood from the later of the
    /// two rulers' accessions; a claim on land from the latest cession that put any of its provinces in the target's
    /// hands (the game's first day if none); the lords' petition from the 1 January on which the war party, reckoned
    /// yearly, first held its share in the present run of years at peace (<c>WarPartyYears</c>).</summary>
    int StandingSince(WarOccasionKind kind, int c, int n, int[] provinces)
    {
        switch (kind)
        {
            case WarOccasionKind.ThroneClaim:
                var a = State.Countries[c].Reigns;
                var b = State.Countries[n].Reigns;
                return Math.Max(a.Count > 0 ? a[^1].Start : GameStartDay, b.Count > 0 ? b[^1].Start : GameStartDay);
            case WarOccasionKind.RecordedClaim or WarOccasionKind.CulturalMajority:
                int day = GameStartDay;
                var cs = Dip.Cessions;
                for (int i = cs.Count - 1; i >= 0; i--)
                    if (cs[i].To == n && Array.IndexOf(provinces, cs[i].Province) >= 0) { day = Math.Max(day, cs[i].Day); break; }
                return day;
            case WarOccasionKind.LordsPetition:
                // The war party is reckoned on 1 January; WarPartyYears counts the years at peace it has held the share.
                int years = StructuresIfAny(c)?.WarPartyYears ?? 0;
                return State.Day / 365 * 365 - Math.Max(0, years - 1) * 365;
            default:
                return -1;
        }
    }
}
