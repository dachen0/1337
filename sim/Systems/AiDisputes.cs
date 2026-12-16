using Sim.State;

namespace Sim;

/// <summary>
/// The AI's choices about standing disputes (docs/design/diplomacy.md §1), kept apart from where its wish for war
/// comes from. Each decision takes a <c>desire</c> for war in the dispute (1 = the odds this ruler needs to fight;
/// more is keener), computed in one place, <see cref="Simulation.DisputeDesire"/>:
/// <list type="bullet">
/// <item><see cref="OpenDispute"/>: at a stalemate, keep the quarrel open under a truce, or make peace.</item>
/// <item><see cref="DecideDispute"/>: in a suspended war, wait, break the truce, resume the war when it has run
/// out, renew it, or settle by treaty.</item>
/// </list>
/// </summary>
public sealed partial class Ai
{
    public enum DisputeChoice { Wait, BreakTruce, Resume, Renew, Settle }

    /// <summary>
    /// At a stalemate, should this leader keep the quarrel open under a truce (true) rather than make peace? Only a
    /// standing cause (a claim, homage, independence, claimed land; never a rising) is kept open, once the war has
    /// been fought a year (a war once suspended is a standing dispute: no wait), and only by a ruler with some wish
    /// to take it up again.
    /// </summary>
    bool OpenDispute(Country c, War w, double desire)
    {
        if (!s.StandingCause(w) || !Simulation.IsLeader(w, c.Id)) return false;
        if (St.Day - w.PhaseStart < D.AiDisputeMinMonths * 30 && w.Truces == 0) return false;
        if (desire < D.AiDisputeKeepDesire) return false;
        return s.Rng.Chance(D.AiDisputeTruceChance);
    }

    /// <summary>
    /// A leader's choice in a suspended war. During the truce: break it if keen (more readily under a ruler who did
    /// not swear it, or with twice the odds needed). Once it has run out: resume in the campaigning season if keen;
    /// else, once every half-year, renew the truce (less readily the longer the quarrel has rested) or settle.
    /// </summary>
    DisputeChoice DecideDispute(Country c, War w, double desire)
    {
        bool able = s.CanResume(c.Id, w);
        if (St.Day < w.TruceUntil)
        {
            if (!able || desire < 1) return DisputeChoice.Wait;
            int sworn = w.Attacker == c.Id ? w.TruceRulerAttacker : w.TruceRulerDefender;
            double chance = D.AiTruceBreachChance * (c.Ruler != sworn ? 3 : 1) * (desire >= 2 ? 2 : 1);
            return s.Rng.Chance(chance) ? DisputeChoice.BreakTruce : DisputeChoice.Wait;
        }
        double season = c.Capital >= 0 ? s.WarSeason(c.Capital) : 1;
        if (able && desire >= 1 && s.Rng.Chance(D.AiResumeChance * season)) return DisputeChoice.Resume;
        int last = Math.Max(w.LastOfferAttacker, w.LastOfferDefender);
        if (St.Day - Math.Max(last, w.TruceUntil) < 180) return DisputeChoice.Wait;
        double rested = (St.Day - w.LastFought) / 365.0;
        if (s.Rng.Chance(D.AiRenewChance * Math.Max(0, 1 - rested / D.DisputeLapseYears))) return DisputeChoice.Renew;
        return s.Rng.Chance(D.AiSettleChance) ? DisputeChoice.Settle : DisputeChoice.Wait;
    }

    /// <summary>A war that goes nowhere: a truce that keeps a standing quarrel open (<see cref="OpenDispute"/>), or a white peace.</summary>
    void Stalemate(Country c, War w)
    {
        if (OpenDispute(c, w, s.DisputeDesire(c.Id, w)) && s.Execute(new OfferTruceCmd(c.Id, w.Id, D.DisputeTruceYears)).Ok)
            return;
        s.Execute(new OfferPeaceCmd(c.Id, w.Id, c.Id, Array.Empty<int>(), 0));
    }

    /// <summary>A suspended war, monthly: juniors drift out by separate peaces; leaders act on <see cref="DecideDispute"/>.</summary>
    void HandleDispute(Country c, War w)
    {
        int enemy = Simulation.Enemy(w, c.Id);
        if (!Simulation.IsLeader(w, c.Id))
        {
            if (s.Rng.Chance(D.AiJuniorDisputeLeaveChance))
                s.Execute(new OfferPeaceCmd(c.Id, w.Id, c.Id, Array.Empty<int>(), 0, To: enemy));
            return;
        }
        var choice = DecideDispute(c, w, s.DisputeDesire(c.Id, w));
        if (choice is DisputeChoice.Renew or DisputeChoice.Settle)
        {
            if (w.Attacker == c.Id) w.LastOfferAttacker = St.Day; else w.LastOfferDefender = St.Day;
        }
        switch (choice)
        {
            case DisputeChoice.BreakTruce:
            case DisputeChoice.Resume:
                s.Execute(new ResumeWarCmd(c.Id, w.Id));
                break;
            case DisputeChoice.Renew:
                if (!s.Execute(new OfferTruceCmd(c.Id, w.Id, D.DisputeRenewYears)).Ok && s.Rng.Chance(D.AiSettleChance))
                    s.Execute(new OfferPeaceCmd(c.Id, w.Id, c.Id, Array.Empty<int>(), 0));
                break;
            case DisputeChoice.Settle:
                s.Execute(new OfferPeaceCmd(c.Id, w.Id, c.Id, Array.Empty<int>(), 0));
                break;
        }
    }
}
