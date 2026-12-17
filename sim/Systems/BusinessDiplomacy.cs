using Sim.State;

namespace Sim;

// RULE (Business.cs): systems, not scripts. This kind only puts diplomacy's own offer records to the realm; every
// answer is AnswerProposalCmd, and the reasons are diplomacy's (Disputes.cs).

/// <summary>
/// An AI ruler's proposal to the player (Disputes.cs, <c>Propose</c>): an alliance, a request for a guarantee, a truce
/// inside a war or its renewal. The record is diplomacy's <see cref="Proposal"/>: its validity
/// (<see cref="Simulation.ProposalInvalid"/>), the offerer's reasons (<see cref="Simulation.ProposalReasons"/>) and the
/// AI's choice (<see cref="Simulation.AiAcceptsProposal"/>). Payload: proposal id, its kind, the war (or -1).
/// </summary>
public sealed class ProposalOfferKind : BusinessKind
{
    public const string Key = "proposal";
    public override string Id => Key;
    public override string Name => "Proposals";
    public override byte Importance => Sim.State.Importance.Notable;
    public override int LapseOption => 1;

    public ProposalOfferKind()
    {
        Option("accept", OptionRole.Yes, "Accept", (s, it) => new Command[] { new AnswerProposalCmd(it.To, it.Int(0), true) });
        Option("refuse", OptionRole.No, "Refuse", (s, it) => new Command[] { new AnswerProposalCmd(it.To, it.Int(0), false) });
        Text("title", "{0} {1}");
        Text("title_gone", "An offer from {0}");
        Text("body_alliance", "{0} asks us to swear {1}: each would come to the other's defence{2}.");
        Text("body_guarantee", "{0} asks us to guarantee its lands: if it is attacked, it may call us to its defence.");
        Text("body_truce", "{0} offers a truce of {1} years in {2}: the fighting would stop until {3}, the cause of the war unsettled.");
        Text("body_renewal", "{0} offers to renew the truce in {1} for {2} years, until {3}; otherwise either side may take up arms when it runs out.");
    }

    public static Proposal? Of(Simulation s, BusinessItem it)
    {
        foreach (var p in s.State.Diplomacy.Proposals) if (p.Id == it.Int(0)) return p;
        return null;
    }

    static bool InWar(BusinessItem it) => (ProposalKind)it.Int(1) is ProposalKind.Truce or ProposalKind.Renewal;

    /// <summary>Until the proposal lapses (<see cref="Proposal.Until"/>), as diplomacy counts it.</summary>
    public override int AnswerDays(Simulation s, BusinessItem it) => Of(s, it) is { } p ? Math.Max(1, p.Until - s.State.Day) : s.D.ProposalExpiryDays;
    public override Severity Severity(Simulation s, BusinessItem it) => InWar(it) ? Sim.State.Severity.Important : Sim.State.Severity.Notice;
    /// <summary>A truce's war is being fought; a renewal's is suspended (not in the wars list), so it is not named as one.</summary>
    public override int War(Simulation s, BusinessItem it) => (ProposalKind)it.Int(1) == ProposalKind.Truce ? it.Int(2) : -1;
    public override IEnumerable<(int Country, double Weight)> Kin(Simulation s, BusinessItem it) => new[] { (it.From.Id, 10.0) };

    public override string? Invalid(Simulation s, BusinessItem it) => Of(s, it) is { } p ? s.ProposalInvalid(p) : "The offer no longer stands";

    public override BText Title(Simulation s, BusinessItem it) =>
        Of(s, it) is { } p ? T("title", s.CountryName(p.From), s.ProposalText(p)) : T("title_gone", s.ActorName(it.From));

    public override BText Body(Simulation s, BusinessItem it)
    {
        var p = Of(s, it);
        string from = s.ActorName(it.From);
        if (p == null) return T("title_gone", from);
        string war = s.FindDispute(p.WarId)?.Name ?? "the war";
        string until = new Date(s.State.Day + p.Years * 365).ToString();
        return p.Kind switch
        {
            ProposalKind.Alliance => T("body_alliance", from, p.Alliance == AllianceKind.Full ? "a full alliance" : "a defensive alliance",
                p.Alliance == AllianceKind.Full ? ", and either may call the other into the wars it starts" : ""),
            ProposalKind.GuaranteeRequest => T("body_guarantee", from),
            ProposalKind.Truce => T("body_truce", from, p.Years.ToString(), war, until),
            _ => T("body_renewal", from, war, p.Years.ToString(), until),
        };
    }

    /// <summary>The offerer's reasons, as diplomacy gives them.</summary>
    public override void Reasons(Simulation s, BusinessItem it, Breakdown b)
    {
        if (Of(s, it) is { } p) b.Lines.AddRange(s.ProposalReasons(p).Lines);
    }

    /// <summary>
    /// Our side of it, by the rule an AI ruler in our place follows (<see cref="Simulation.AiAcceptsProposal"/>): an
    /// ally's or a protégé's worth against what we require; in a war, our willingness to stop against our war score.
    /// </summary>
    public override double Interest(Simulation s, BusinessItem it, Breakdown? b)
    {
        var p = Of(s, it);
        if (p == null || s.ProposalInvalid(p) != null) return -1;
        switch (p.Kind)
        {
            case ProposalKind.Alliance:
            {
                double v = s.AllianceAcceptance(p.To, p.From, p.Alliance, b);
                b?.Add("What we require of an ally", -s.D.AllianceAcceptThreshold);
                return v - s.D.AllianceAcceptThreshold;
            }
            case ProposalKind.GuaranteeRequest:
            {
                double v = s.GuaranteeAcceptance(p.To, p.From, b);
                b?.Add("What we require to stand surety for them", -s.D.AllianceAcceptThreshold);
                return v - s.D.AllianceAcceptThreshold;
            }
            case ProposalKind.Truce:
            {
                var w = s.FindDispute(p.WarId)!;
                double will = s.Willingness(p.To, w, b);
                double ws = s.WarScore(w, p.To);
                b?.Add("A truce settles nothing: easier to agree", s.D.TruceEase + s.D.PeaceAcceptSlack);
                b?.Add("Our war score: what we would stop short of", -ws);
                return will + s.D.TruceEase + s.D.PeaceAcceptSlack - ws;
            }
            default:
            {
                var w = s.FindDispute(p.WarId)!;
                bool fight = s.WantsToResume(p.To, w);
                b?.Note(fight ? "We mean to take up arms again when the truce runs out" : "We have no wish to fight again");
                return fight ? -1 : 1;
            }
        }
    }

    public override int ChooseForAi(Simulation s, BusinessItem it) => Of(s, it) is { } p && s.AiAcceptsProposal(p) ? Yes : No;

    public override CommandPreview? Explain(Simulation s, BusinessItem it, Command c)
    {
        if (c is not AnswerProposalCmd a) return null;
        var p = Of(s, it);
        if (p == null) return new CommandPreview(c, a.Accept ? "Accept" : "Refuse", null, "The offer no longer stands");
        string from = s.CountryName(p.From);
        var b = new Breakdown();
        if (!a.Accept)
        {
            b.Add($"{from}'s grievance against us (rebuffed)", -5);
            return new CommandPreview(c, $"Decline {from}'s proposal", b);
        }
        string war = s.FindDispute(p.WarId)?.Name ?? "the war";
        string text;
        switch (p.Kind)
        {
            case ProposalKind.Alliance:
                text = $"Ally with {from} ({(p.Alliance == AllianceKind.Full ? "a full" : "a defensive")} alliance)";
                b.Note($"If {from} is attacked, it may call us to arms; and we it");
                if (p.Alliance == AllianceKind.Full) b.Note("Either may call the other into the wars it starts");
                b.Note("The alliance binds the two rulers: it lapses when either dies");
                break;
            case ProposalKind.GuaranteeRequest:
                text = $"Guarantee the lands of {from}";
                b.Note($"If {from} is attacked, it may call us to its defence; refusing then costs trust");
                break;
            case ProposalKind.Truce:
                text = $"A truce of {p.Years} years in {war}";
                b.Note($"The fighting stops and the armies go home until {new Date(s.State.Day + p.Years * 365)}");
                b.Note($"The war stays open: its scores are kept at {Breakdown.Num(s.D.DisputeScoreKept * 100, 0)}%");
                break;
            default:
                text = $"Renew the truce in {war} for {p.Years} years";
                b.Note($"No fighting until {new Date(s.State.Day + p.Years * 365)}; the war stays open");
                break;
        }
        return new CommandPreview(c, text, b, s.ProposalInvalid(p));
    }

    public override void Notes(Simulation s, BusinessItem it, int option, Breakdown b)
    {
        if (option == No) b.Note("Unanswered, it lapses as a refusal");
    }
}
