using Sim.State;

namespace Sim;

// RULE (Business.cs): systems, not scripts. These kinds put the succession system's own questions to a realm: the
// lords' demand before a rising (Succession.State.Demand, AnswerDemandCmd) and a pretender's request for backing, at a
// contest or in a war for the throne (BackClaimantCmd). The reasons and the AI's rule are the succession system's
// (SuccessionRisings.cs: DemandReasons, DemandValue, AiYields; BackingValue, AiBacks).

/// <summary>
/// The lords of the realm, about to rise, put their demand to the crown (<see cref="Simulation.RiseOrDemand"/>): redress
/// of grievances, a council, the crown for a claimant, or leave for an edge of the realm. Yielding grants it without a
/// battle; refusing (or silence) sends them to arms. Payload: the demand's id. Asker: the lord who leads them.
/// </summary>
public sealed class LordsDemandKind : BusinessKind
{
    public const string Key = "lords_demand";
    public override string Id => Key;
    public override string Name => "Demands of the lords";
    public override byte Importance => Sim.State.Importance.Major;
    public override int LapseOption => 1;

    static readonly IReadOnlyDictionary<string, double> temperament = new Dictionary<string, double>
    {
        // An ambitious officer would rather fight than bind the crown; an honourable one keeps faith with old grievances.
        ["ambition"] = -8, ["honour"] = 4,
    };

    public LordsDemandKind()
    {
        Option("yield", OptionRole.Yes, "Yield to them", (s, it) => new Command[] { new AnswerDemandCmd(it.To, it.Int(0), true) });
        Option("refuse", OptionRole.No, "Refuse: let them rise", (s, it) => new Command[] { new AnswerDemandCmd(it.To, it.Int(0), false) });
        Text("title", "{0}");
        Text("title_gone", "A demand of the lords");
        Text("body_crown", "{0}, with {1} of the realm's strength, will rise unless {2} gives up the crown to {3}. Refused, they rise in arms for him.");
        Text("body_council", "{0}, with {1} of the realm's strength, will rise unless the king governs with a council of the lords for {2} years.");
        Text("body_independence", "{0}, with {1} of the realm's strength, ask leave to go from the realm with their lands. Refused, they rise for their independence.");
        Text("body_liberties", "{0}, with {1} of the realm's strength, ask redress of their grievances: privileges and a charter for every lord who rose. Refused, they rise; crushed, their houses are attainted.");
    }

    public static Demand? Of(Simulation s, BusinessItem it) => s.State.Succession.Demands.Find(d => d.Id == it.Int(0));

    public override int AnswerDays(Simulation s, BusinessItem it) => Of(s, it) is { } d ? Math.Max(1, d.Until - s.State.Day) : s.SR.DemandAnswerDays;
    public override Severity Severity(Simulation s, BusinessItem it) => Sim.State.Severity.Urgent;
    public override Office Office => Office.Chancellor;
    public override IReadOnlyDictionary<string, double> Temperament => temperament;
    public override int Province(Simulation s, BusinessItem it) => Of(s, it) is { } d && s.LordById(d.Leader) is { } l ? l.Seat : -1;

    public override string? Invalid(Simulation s, BusinessItem it) => Of(s, it) is { } d ? s.DemandInvalid(d) : "The demand was withdrawn";

    public override BText Title(Simulation s, BusinessItem it) => Of(s, it) is { } d ? T("title", s.DemandTitle(d)) : T("title_gone");

    public override BText Body(Simulation s, BusinessItem it)
    {
        if (Of(s, it) is not { } d) return T("title_gone");
        string who = s.LordById(d.Leader) is { } l ? s.LordName(l) : "The lords";
        if (d.Rebels.Count > 1) who += $" and {d.Rebels.Count - 1} other lord{(d.Rebels.Count > 2 ? "s" : "")}";
        string share = Breakdown.Num(d.Share * 100, 0) + "%";
        return d.Aim switch
        {
            RisingAim.Crown when s.Ch(d.Claimant) is { } c => T("body_crown", who, share, s.RulerName(d.Realm), s.FullName(c)),
            RisingAim.Crown => T("body_council", who, share, s.SR.CouncilYears.ToString()),
            RisingAim.Independence => T("body_independence", who, share),
            _ => T("body_liberties", who, share),
        };
    }

    public override void Reasons(Simulation s, BusinessItem it, Breakdown b)
    {
        if (Of(s, it) is { } d) s.DemandReasons(d, b);
    }

    /// <summary>The AI crown's weighing (<see cref="Simulation.DemandValue"/>): it yields above zero.</summary>
    public override double Interest(Simulation s, BusinessItem it, Breakdown? b) => Of(s, it) is { } d ? s.DemandValue(it.To, d, b) : -1;

    public override int ChooseForAi(Simulation s, BusinessItem it) => Of(s, it) is { } d && s.AiYields(it.To, d) ? Yes : No;

    public override CommandPreview? Explain(Simulation s, BusinessItem it, Command c)
    {
        if (c is not AnswerDemandCmd a) return null;
        if (Of(s, it) is not { } d) return new CommandPreview(c, a.Yield ? "Yield" : "Refuse", null, "The demand was withdrawn");
        string text = !a.Yield ? "Refuse: they rise in arms" : d.Aim switch
        {
            RisingAim.Crown when s.Ch(d.Claimant) is { } cl => $"Give up the crown to {s.NameOf(cl)}",
            RisingAim.Crown => "Govern with a council of the lords",
            RisingAim.Independence => "Let their lands go",
            _ => "Grant them redress",
        };
        return new CommandPreview(c, text, s.DemandPreview(d, a.Yield), s.CannotAnswerDemand(it.To, d.Id));
    }

    public override void Notes(Simulation s, BusinessItem it, int option, Breakdown b)
    {
        if (option == No) b.Note("Unanswered by its day, the lords take silence for a refusal and rise");
    }
}

/// <summary>
/// A pretender to another crown asks the realm to back him: in a contest for that crown (the lords lean to a backed
/// candidate) or in his war for it (backing him, the realm joins the war). Payload: claimant, crown, war (or -1),
/// contest (or -1). Asker: the claimant.
/// </summary>
public sealed class ClaimantBackingKind : BusinessKind
{
    public const string Key = "claimant_backing";
    public override string Id => Key;
    public override string Name => "Pretenders seeking backing";
    public override byte Importance => Sim.State.Importance.Notable;
    public override int LapseOption => 1;

    static readonly IReadOnlyDictionary<string, double> temperament = new Dictionary<string, double>
    {
        // An ambitious man likes a pretender in his debt; a pious one keeps out of another anointed king's quarrel.
        ["ambition"] = 8, ["piety"] = -4,
    };

    public ClaimantBackingKind()
    {
        Option("back", OptionRole.Yes, "Back his claim", (s, it) => new Command[] { new BackClaimantCmd(it.To, it.Int(0), it.Int(1)) });
        Option("decline", OptionRole.No, "Decline", (s, it) => Array.Empty<Command>());
        Text("title", "{0} asks us to back his claim to {1}");
        Text("body_war", "{0} fights a war for the crown of {1}. He asks for our gold and our arms: backing him, we join his war against {2}.");
        Text("body_contest", "The succession of {1} is contested and the lords decide on {2}. {0} asks for our backing: lords lean to a candidate with a foreign ruler behind him.");
    }

    static Character? Claimant(Simulation s, BusinessItem it) => s.Ch(it.Int(0));

    public override int AnswerDays(Simulation s, BusinessItem it)
    {
        if (it.Int(3) >= 0 && s.State.Succession.Contests.Find(c => c.Id == it.Int(3)) is { } ct) return Math.Max(1, ct.Decides - s.State.Day);
        return s.D.ProposalExpiryDays;
    }
    public override Severity Severity(Simulation s, BusinessItem it) => Sim.State.Severity.Notice;
    public override Office Office => Office.Chancellor;
    public override IReadOnlyDictionary<string, double> Temperament => temperament;
    public override int War(Simulation s, BusinessItem it) => it.Int(2);
    public override int[] Countries(Simulation s, BusinessItem it) => new[] { it.To, it.Int(1) };

    public override string? Invalid(Simulation s, BusinessItem it)
    {
        if (Claimant(s, it) is not { Alive: true } c) return "The claimant is dead";
        int crown = it.Int(1);
        if (crown < 0 || crown >= s.State.Countries.Count || !s.State.Countries[crown].Alive) return "That crown is no more";
        if (s.State.Countries[crown].Ruler == c.Id) return "He wears the crown already";
        if (it.Int(2) >= 0 && s.FindWar(it.Int(2)) == null) return "The war for the throne is over";
        if (it.Int(3) >= 0 && !s.State.Succession.Contests.Exists(x => x.Id == it.Int(3) && x.Outcome == ContestOutcome.Open)) return "The lords have decided";
        return s.CannotBackClaimant(it.To, c.Id, crown);
    }

    public override BText Title(Simulation s, BusinessItem it) => T("title", Claimant(s, it) is { } c ? s.FullName(c) : "A pretender", s.CountryName(it.Int(1)));

    public override BText Body(Simulation s, BusinessItem it)
    {
        string who = Claimant(s, it) is { } c ? s.FullName(c) : "A pretender";
        int crown = it.Int(1);
        if (it.Int(3) >= 0)
        {
            var ct = s.State.Succession.Contests.Find(x => x.Id == it.Int(3));
            return T("body_contest", who, s.CountryName(crown), ct != null ? new Date(ct.Decides).ToString() : "soon");
        }
        return T("body_war", who, s.CountryName(crown), s.RulerName(crown));
    }

    /// <summary>His claim, term by term, and how his cause stands (the lords with him, or his war score).</summary>
    public override void Reasons(Simulation s, BusinessItem it, Breakdown b)
    {
        if (Claimant(s, it) is not { } c) return;
        int crown = it.Int(1);
        var cb = new Breakdown();
        double claim = s.ClaimStrength(crown, c, null, null, cb);
        b.Note($"His claim to {s.CountryName(crown)}: {Breakdown.Num(claim, 0)}");
        b.Lines.AddRange(cb.Lines);
        if (s.FindWar(it.Int(2)) is { } w) b.Add("His side's war score", s.WarScore(w, Simulation.SideOf(w, w.Attacker) != 0 ? w.Attacker : w.Defender));
    }

    /// <summary>The AI ruler's rule (<see cref="Simulation.BackingValue"/> against <c>backer_min</c>).</summary>
    public override double Interest(Simulation s, BusinessItem it, Breakdown? b)
    {
        if (Claimant(s, it) is not { } c) return -1;
        double v = s.BackingValue(it.To, c, it.Int(1), b);
        b?.Add("What we require to back a pretender", -s.SR.BackerMin);
        return v - s.SR.BackerMin;
    }

    public override int ChooseForAi(Simulation s, BusinessItem it) => Claimant(s, it) is { } c && s.AiBacks(it.To, c, it.Int(1)) ? Yes : No;

    public override CommandPreview? Explain(Simulation s, BusinessItem it, Command c)
    {
        if (c is not BackClaimantCmd bc) return null;
        string who = s.Ch(bc.Claimant) is { } ch ? s.NameOf(ch) : "him";
        var b = new Breakdown();
        b.Note($"His claim is recorded as backed by us; it is pressed while he lives");
        b.Add($"The lords of {s.CountryName(bc.Realm)} lean to him", s.SR.ForeignBacking);
        if (it.Int(2) >= 0) b.Note($"We join his war for the throne against {s.CountryName(bc.Realm)}");
        return new CommandPreview(c, $"Back {who}'s claim to {s.CountryName(bc.Realm)}", b, s.CannotBackClaimant(bc.Country, bc.Claimant, bc.Realm));
    }

    public override void Notes(Simulation s, BusinessItem it, int option, Breakdown b)
    {
        if (option == No) b.Note("Unanswered, he looks elsewhere");
    }
}
