using Sim.State;

namespace Sim;

// The log of ended ties (docs/design/orders.md "As built: the log of ended ties"). Each tie keeps the record of its
// present grade (Tie.GradeSince ... MenSent); when it ends, or is renewed at a lower grade, the record is closed into
// TiesState.Ended. The read-outs answer war motives' question (docs/design/war_motives.md, stage 2 and 4): for a tie of
// this grade, at this distance, between realms of this relative strength, how long does it last and what share of its
// due does it pay? They read the state only: no random draws, no writes but a cache that is not saved and is rebuilt
// from the saved log.

public sealed partial class Simulation
{
    static readonly IReadOnlyList<EndedTie> NoEndedTies = Array.Empty<EndedTie>();

    /// <summary>Every ended tie (and every grade renewed lower), in the order they ended; empty while realm ties are off.</summary>
    public IReadOnlyList<EndedTie> EndedTies => TieS?.Ended ?? NoEndedTies;

    /// <summary>The ties of <paramref name="overlord"/> (-1: anyone's) ended on or after <paramref name="day"/>, oldest first.
    /// Those with Why Refused, Lapsed, NotRenewed or Renounced are a broken tie: an occasion for the overlord.</summary>
    public IEnumerable<EndedTie> TiesEndedSince(int overlord, int day)
    {
        var list = EndedTies;
        int i = list.Count;
        while (i > 0 && list[i - 1].Ended >= day) i--;
        for (; i < list.Count; i++)
            if (overlord < 0 || list[i].Overlord == overlord) yield return list[i];
    }

    /// <summary>Did the subject break the tie (refused, left unpaid, not renewed, renounced), rather than lose it to war,
    /// a term run out, a third party or its overlord's own hand?</summary>
    public static bool TieBroken(TieEndReason why) => why is TieEndReason.Refused or TieEndReason.Lapsed or TieEndReason.NotRenewed or TieEndReason.Renounced;

    /// <summary>The payer's strength over the overlord's: the men each can keep in the field (Strength); a people's, the
    /// men it could put up. 0 when the overlord has none to count.</summary>
    public double TieStrengthRatio(int payer, int overlord, int people = -1)
    {
        if (overlord < 0 || overlord >= State.Countries.Count) return 0;
        double them = payer >= 0 ? Strength(payer) : people >= 0 ? TiePeopleMen(people) : 0;
        double us = Strength(overlord);
        return us > 0 ? them / us : them > 0 ? 1e6 : 0;
    }

    /// <summary>The due a year a tie of <paramref name="grade"/> would set on <paramref name="subject"/> at today's income,
    /// at the share a peace asks (homage_share for service, tribute_share for tribute, tie_gifts_share of that for gifts).</summary>
    public double TieDueFor(int overlord, int subject, TieGrade grade) => TiePeaceShare(grade) * TieIncome(subject, -1);

    /// <summary>The share of the payer's income a peace asks for a tie of this grade.</summary>
    public double TiePeaceShare(TieGrade grade) => grade switch
    {
        TieGrade.Service => D.HomageShare,
        TieGrade.Gifts => D.TributeShare * D.TieGiftsShare,
        _ => D.TributeShare,
    };

    // ------------------------------------------------------------------ the record of a grade

    /// <summary>Begins the record of a tie's present grade: today, the courier days and (when the day's strengths are
    /// already reckoned) the strength ratio.</summary>
    void BeginTieRecord(Tie t)
    {
        t.GradeSince = State.Day;
        t.StartDays = t.Days >= 0 ? t.Days : TieDaysStored(TieDaysFrom(t.Overlord, t.Subject, t.People));
        t.StartStrength = -1;
        t.LifeDue = t.LifePaid = 0;
        t.CallsAnswered = t.CallsRefused = 0;
        t.MenSent = 0;
        TieNoteStrength(t);
    }

    /// <summary>
    /// Records the strength ratio of a grade's record if it has none yet and the day's strengths are already reckoned
    /// (Relations.EnsurePower). The log never reckons them itself: a first reckoning fixes everyone's strengths for the
    /// day, so a record that did so would change the game. Asked at the making, at each due and renewal (the subject's sum
    /// reckons them) and monthly; at the latest, the first weighing within a year.
    /// </summary>
    void TieNoteStrength(Tie t)
    {
        if (t.StartStrength >= 0 || powerDay != State.Day || strengthCache.Length != State.Countries.Count) return;
        t.StartStrength = TieStrengthRatio(t.Subject, t.Overlord, t.People);
    }

    /// <summary>Closes the record of a tie's present grade into the log.</summary>
    void CloseTieRecord(Tie t, TieEndReason why)
    {
        var ts = TieS;
        if (ts == null) return;
        ts.Ended.Add(new EndedTie
        {
            TieId = t.Id, Overlord = t.Overlord, Subject = t.Subject, People = t.People, Grade = t.Grade, Origin = t.Origin,
            Payment = t.Payment, Share = t.Share, Days = t.StartDays, Strength = t.StartStrength,
            Made = t.GradeSince >= 0 ? t.GradeSince : t.Since, Ended = State.Day, Why = why,
            Paid = t.LifePaid, Due = t.LifeDue, CallsAnswered = t.CallsAnswered, CallsRefused = t.CallsRefused, MenSent = t.MenSent,
        });
    }

    // ------------------------------------------------------------------ calls to arms (Diplomacy.AnswerCall)

    /// <summary>What a refused call ends the service tie as (read and cleared by TieHomageEnded).</summary>
    (int Overlord, int Subject, TieEndReason Why)? tieEndPending;

    /// <summary>
    /// A call to arms answered (Diplomacy.AnswerCall, with ties on): a service subject answering its overlord's call counts
    /// on its tie with the men it had under arms; refusing counts too, and the homage that ends (EndHomage) ends the tie
    /// as refused.
    /// </summary>
    internal void TieCallAnswered(int caller, int called, CallKind kind, bool accept)
    {
        tieEndPending = null;
        if (TieS == null || kind != CallKind.Service) return;
        foreach (var t in TiesOwedBy(called))
        {
            if (t.Overlord != caller || t.Grade != TieGrade.Service) continue;
            if (accept) { t.CallsAnswered++; t.MenSent += MenUnderArms(called); }
            else { t.CallsRefused++; tieEndPending = (caller, called, TieEndReason.Refused); }
            return;
        }
    }

    // ------------------------------------------------------------------ the read-outs

    /// <summary>Courier-day bins: under 25, 25-50, 50-100, 100 and more (beyond the search too).</summary>
    public static int TieDaysBin(double days) => !(days >= 0) ? 3 : days < 25 ? 0 : days < 50 ? 1 : days < 100 ? 2 : 3;
    /// <summary>Strength bins (payer over overlord): under a quarter, a quarter to even, even and more; not yet known with
    /// the middle.</summary>
    public static int TieStrengthBin(double ratio) => !(ratio >= 0) ? 1 : ratio < 0.25 ? 0 : ratio < 1 ? 1 : 2;
    public static readonly string[] TieDaysBinNames = { "<25 days", "25-50 days", "50-100 days", "100+ days" };
    public static readonly string[] TieStrengthBinNames = { "<0.25", "0.25-1", "1+" };
    const int TieCells = 3 * 4 * 3;
    static int TieCell(TieGrade g, int dayBin, int strBin) => ((int)g * 4 + dayBin) * 3 + strBin;

    /// <summary>The ended log folded by cell (count, years, paid, due); derived from the saved log, not saved.</summary>
    readonly double[] tieEndedAgg = new double[TieCells * 4];
    int tieEndedFolded;

    void FoldEndedTies()
    {
        var list = EndedTies;
        if (tieEndedFolded > list.Count) { Array.Clear(tieEndedAgg); tieEndedFolded = 0; } // a different game's log
        for (; tieEndedFolded < list.Count; tieEndedFolded++)
        {
            var e = list[tieEndedFolded];
            int k = TieCell(e.Grade, TieDaysBin(e.Days), TieStrengthBin(e.Strength)) * 4;
            tieEndedAgg[k] += 1;
            tieEndedAgg[k + 1] += Math.Max(0, e.Ended - e.Made) / 365.0;
            tieEndedAgg[k + 2] += e.Paid;
            tieEndedAgg[k + 3] += e.Due;
        }
    }

    /// <summary>
    /// What the record says of a tie of <paramref name="grade"/> at <paramref name="courierDays"/> between a payer and an
    /// overlord whose strengths stand at <paramref name="strength"/> (payer over overlord): the ties ended and standing in
    /// that cell, widened to the grade alone and then to all ties until at least tie_outlook_min_ended have ended. Expected
    /// years: the years at risk (ended lives and standing ties' ages) over the number ended. Paid share: gold paid over gold
    /// due, ended and standing together. Ended 0: no record, use a default.
    /// </summary>
    public TieOutlook TieOutlookFor(TieGrade grade, double courierDays, double strength)
    {
        FoldEndedTies();
        int db = TieDaysBin(courierDays), sb = TieStrengthBin(strength);
        // Standing ties, by the same cells.
        var stand = new double[TieCells * 4];
        foreach (var t in RealmTies)
        {
            int k = TieCell(t.Grade, TieDaysBin(t.StartDays), TieStrengthBin(t.StartStrength)) * 4;
            stand[k] += 1;
            stand[k + 1] += Math.Max(0, State.Day - (t.GradeSince >= 0 ? t.GradeSince : t.Since)) / 365.0;
            stand[k + 2] += t.LifePaid;
            stand[k + 3] += t.LifeDue;
        }
        int min = Math.Max(1, D.TieOutlookMinEnded);
        TieOutlook Pool(string name, Func<int, bool> take)
        {
            double ended = 0, standing = 0, years = 0, paid = 0, due = 0;
            for (int c = 0; c < TieCells; c++)
            {
                if (!take(c)) continue;
                int k = c * 4;
                ended += tieEndedAgg[k]; standing += stand[k];
                years += tieEndedAgg[k + 1] + stand[k + 1];
                paid += tieEndedAgg[k + 2] + stand[k + 2];
                due += tieEndedAgg[k + 3] + stand[k + 3];
            }
            return new TieOutlook((int)ended, (int)standing, years, ended > 0 ? years / ended : double.PositiveInfinity, due > 1e-9 ? paid / due : double.NaN, name);
        }
        int cell = TieCell(grade, db, sb);
        var o = Pool("grade, days and strength", c => c == cell);
        if (o.Ended >= min) return o;
        o = Pool("grade", c => c / 12 == (int)grade);
        if (o.Ended >= min) return o;
        return Pool("all", _ => true);
    }

    /// <summary>The outlook as lines (the stake's breakdown and the CLI).</summary>
    public string TieOutlookLine(TieOutlook o) =>
        o.Ended == 0 ? $"no tie has ended yet ({o.Standing} standing)"
            : $"{o.Ended} ended, {o.Standing} standing ({o.Pool}): {Breakdown.Num(o.ExpectedYears, 1)} years expected, " +
              $"{(double.IsNaN(o.PaidShare) ? "nothing due yet" : Breakdown.Num(100 * o.PaidShare, 0) + "% of dues paid")}";
}
