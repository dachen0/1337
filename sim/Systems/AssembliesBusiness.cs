using Sim.State;

namespace Sim;

// The assembly's questions to the crown, adopted by the realm's business (docs/design/business.md): an estate's
// petition (one item per petition) and the estates' answer to the crown's ask when it comes with conditions (one item
// per session, answering all its petitions at once). Both are thin handlers over the assembly's own records and
// commands (AnswerPetitionCmd, AnswerAllPetitionsCmd); the AI's rule is AiGrantsPetition in either case.

/// <summary>An estate's petition, tied to the grant or not (Assemblies, <c>OnAssemblyDecides</c>). Payload: petition id.</summary>
public sealed class EstatePetitionKind : BusinessKind
{
    public const string Key = "estate_petition";
    public override string Id => Key;
    public override string Name => "Petitions of the estates";
    public override Office Office => Office.Chancellor;
    public override int LapseOption => 1; // unanswered, a petition is refused (and remembered)

    static readonly IReadOnlyDictionary<string, double> temperament = new Dictionary<string, double>
    {
        // A just man hears the estates' grievances; an ambitious one keeps the crown's hands free; a greedy one wants the money.
        ["justice"] = 6, ["ambition"] = -5, ["greed"] = 3,
    };

    public EstatePetitionKind()
    {
        Option("grant", OptionRole.Yes, "Grant the petition", (s, it) => new Command[] { new AnswerPetitionCmd(it.To, it.Int(0), true) });
        Option("refuse", OptionRole.No, "Refuse it", (s, it) => new Command[] { new AnswerPetitionCmd(it.To, it.Int(0), false) });
        Text("title", "{0} petition: {1}");
        Text("title_gone", "A petition of {0}");
        Text("body_condition", "{0} ask, as a condition of their grant: {1} ({2}). Granted, it adds {3}% of the ask, about {4} gold reaching the treasury.");
        Text("body", "{0} ask: {1} ({2}). Granted, it disposes them to the next ask.");
    }

    public static Petition? P(Simulation s, BusinessItem it) => s.FindPetition(it.Int(0));

    public override int AnswerDays(Simulation s, BusinessItem it) => P(s, it) is { } p ? Math.Max(1, p.Lapses - s.State.Day) : 1;
    public override Severity Severity(Simulation s, BusinessItem it) => P(s, it) is { Condition: true } ? Sim.State.Severity.Important : Sim.State.Severity.Notice;
    public override IReadOnlyDictionary<string, double> Temperament => temperament;

    public override string? Invalid(Simulation s, BusinessItem it)
    {
        var p = P(s, it);
        if (p == null) return "The petition is no more";
        if (p.Status != PetitionStatus.Open) return "The petition has been answered";
        return null;
    }

    public override BText Title(Simulation s, BusinessItem it) =>
        P(s, it) is { } p ? T("title", s.PetitionersName(p), s.ConcessionName(p.Concession)) : T("title_gone", s.ActorName(it.From));

    public override BText Body(Simulation s, BusinessItem it)
    {
        var p = P(s, it);
        if (p == null) return T("title_gone", s.ActorName(it.From));
        string cost = s.Data.Assemblies.Concessions.TryGet(p.Concession, out var cd) ? cd.Cost : "";
        if (!p.Condition) return T("body", s.PetitionersName(p), s.ConcessionName(p.Concession), cost);
        return T("body_condition", s.PetitionersName(p), s.ConcessionName(p.Concession), cost,
            Breakdown.Num(p.Gain * 100, 0), Breakdown.Num(s.PetitionGold(p), 0));
    }

    public override void Reasons(Simulation s, BusinessItem it, Breakdown b)
    {
        if (P(s, it) is { } p) foreach (var l in s.PetitionBreakdown(p).Lines) b.Lines.Add(l);
    }

    public override double Interest(Simulation s, BusinessItem it, Breakdown? b) => P(s, it) is { } p ? s.PetitionValue(p, b) : -1;

    /// <summary>The AI's own rule (<see cref="Simulation.AiGrantsPetition"/>), the same whether or not the item is queued.</summary>
    public override int ChooseForAi(Simulation s, BusinessItem it) => P(s, it) is { } p && s.AiGrantsPetition(p) ? Yes : No;

    public override void Notes(Simulation s, BusinessItem it, int option, Breakdown b)
    {
        if (P(s, it) is not { } p) return;
        if (option == Yes && s.Data.Assemblies.Concessions.TryGet(p.Concession, out var cd)) b.Note($"The crown binds itself: {cd.Description}");
        if (option == No) b.Note("A grievance: \"Our petitions were refused\", remembered at the next ask");
    }

    public override CommandPreview? Explain(Simulation s, BusinessItem it, Command c) =>
        c is AnswerPetitionCmd a ? s.ExplainPetitionAnswer(a) : null;
}

/// <summary>
/// The estates' answer to the crown's ask, granting part now and more on conditions (Assemblies, <c>OnAssemblyDecides</c>).
/// Payload: session id. Raised after the petitions themselves, only while some still wait.
/// </summary>
public sealed class GrantAnswerKind : BusinessKind
{
    public const string Key = "grant_answer";
    public override string Id => Key;
    public override string Name => "The estates' answers to an ask";
    public override Office Office => Office.Treasurer;
    public override byte Importance => Sim.State.Importance.Notable;
    public override int LapseOption => 1;

    public GrantAnswerKind()
    {
        Option("grant_all", OptionRole.Yes, "Grant their conditions", (s, it) => new Command[] { new AnswerAllPetitionsCmd(it.To, true) });
        Option("refuse_all", OptionRole.No, "Refuse them and take what is granted", (s, it) => new Command[] { new AnswerAllPetitionsCmd(it.To, false) });
        Option("as_advised", OptionRole.Other, "Grant those worth their price", (s, it) => s.AdvisedPetitionAnswers(it.Int(0)));
        Text("title", "The {0} answers the crown's ask");
        Text("title_gone", "An answer of the estates");
        Text("body", "{0}. Waiting on the crown's answer: {1}.");
    }

    public static AssemblySession? S(Simulation s, BusinessItem it) => s.FindSession(it.Int(0));

    public override int AnswerDays(Simulation s, BusinessItem it) =>
        S(s, it) is { } se && s.PetitionsOf(se).Where(p => p.Status == PetitionStatus.Open).Select(p => p.Lapses).DefaultIfEmpty(s.State.Day + 1).Min() is int l
            ? Math.Max(1, l - s.State.Day) : 1;
    public override Severity Severity(Simulation s, BusinessItem it) => Sim.State.Severity.Important;
    public override int War(Simulation s, BusinessItem it) => S(s, it)?.War ?? -1;

    public override string? Invalid(Simulation s, BusinessItem it)
    {
        var se = S(s, it);
        if (se == null || se.Status != SessionStatus.Answered) return "The session is over";
        if (!s.PetitionsOf(se).Any(p => p.Status == PetitionStatus.Open)) return "Every petition has been answered";
        return null;
    }

    public override BText Title(Simulation s, BusinessItem it) =>
        S(s, it) is { } se ? T("title", s.AssemblyName(s.State.Assemblies!.Assemblies[se.Assembly])) : T("title_gone");

    public override BText Body(Simulation s, BusinessItem it)
    {
        var se = S(s, it);
        if (se == null) return T("title_gone");
        var open = s.PetitionsOf(se).Where(p => p.Status == PetitionStatus.Open).Select(p => s.ConcessionName(p.Concession).ToLowerInvariant());
        return T("body", s.SessionAnswerText(se), string.Join("; ", open));
    }

    public override void Reasons(Simulation s, BusinessItem it, Breakdown b)
    {
        if (S(s, it) is not { } se) return;
        foreach (var e in se.Estates.Where(e => e.Vote > 0))
        {
            b.Note($"{e.Name} ({Breakdown.Num(e.Vote * 100, 0)}% of the vote): {Breakdown.Num(e.Share * 100, 0)}%, {Breakdown.Num(e.ShareWithPetitions * 100, 0)}% with their petitions");
            foreach (var r in e.Reasons.Take(3)) b.Add("  " + r.Label, r.Value);
        }
    }

    /// <summary>What the petitions the council would grant are worth, in gold (the AI's rule summed).</summary>
    public override double Interest(Simulation s, BusinessItem it, Breakdown? b)
    {
        if (S(s, it) is not { } se) return -1;
        double v = 0;
        foreach (var p in s.PetitionsOf(se).Where(p => p.Status == PetitionStatus.Open))
        {
            double x = s.PetitionValue(p, null);
            b?.Add(s.ConcessionName(p.Concession), x);
            v += x;
        }
        return v;
    }

    /// <summary>The AI answers each petition by its own rule.</summary>
    public override int ChooseForAi(Simulation s, BusinessItem it) => 2;

    public override void Notes(Simulation s, BusinessItem it, int option, Breakdown b)
    {
        if (S(s, it) is not { } se) return;
        double share = se.Share;
        foreach (var p in s.PetitionsOf(se))
        {
            bool granted = p.Status == PetitionStatus.Granted
                || p.Status == PetitionStatus.Open && (option == Yes || option == 2 && s.AiGrantsPetition(p));
            if (granted) share += p.Gain;
        }
        b.Note($"The grant: {Breakdown.Num(Math.Min(1, share) * 100, 0)}% of the ask; collection starts when the session closes");
    }

    public override CommandPreview? Explain(Simulation s, BusinessItem it, Command c) => c switch
    {
        AnswerPetitionCmd a => s.ExplainPetitionAnswer(a),
        AnswerAllPetitionsCmd a => new CommandPreview(c, a.Grant ? "Grant every petition and close the session" : "Refuse every petition and close the session",
            null, s.FindSession(it.Int(0)) is { Status: SessionStatus.Answered } ? null : "The session is over"),
        _ => null,
    };
}

public sealed partial class Simulation
{
    /// <summary>The estates that ask a petition, by name ("The burgesses", "The lords and the knights").</summary>
    public string PetitionersName(Petition p)
    {
        var a = AW.Assemblies[p.Assembly];
        var names = Enum.GetValues<Estate>().Where(e => (p.Estates & (1 << (int)e)) != 0).Select(e => EstateName(a, e)).ToList();
        if (names.Count == 0) return $"The {AssemblyName(a)}";
        string list = names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];
        return "The " + list.ToLowerInvariant();
    }

    public string ConcessionName(string id) => Data.Assemblies.Concessions.TryGet(id, out var cd) ? cd.Name : id;

    /// <summary>The gold a petition adds to the grant if granted, as it would reach the treasury.</summary>
    public double PetitionGold(Petition p)
    {
        var s = FindSession(p.Session);
        if (s == null || !p.Condition) return 0;
        return p.Gain * s.AskedGold * CollectionEfficiency(AW.Assemblies[p.Assembly], s.Ask);
    }

    /// <summary>
    /// The crown's interest in granting a petition, in gold: what it adds to the grant, plus the grievance a refusal would
    /// leave (ai_refusal_cost months of ordinary revenue), less what it costs (its ai_cost in months of ordinary revenue).
    /// The AI grants when this is above zero and the petition can be granted.
    /// </summary>
    public double PetitionValue(Petition p, Breakdown? b)
    {
        var s = FindSession(p.Session);
        if (s == null) return -1;
        int c = p.Country;
        double ordinary = Math.Max(1, State.Countries[c].LastIncome - ExtraordinaryIncome(c));
        double gain = p.Gain * s.AskedGold * CollectionEfficiency(AW.Assemblies[p.Assembly], s.Ask);
        double cost = Data.Assemblies.Concessions.TryGet(p.Concession, out var cd) ? cd.AiCost : 1;
        b?.Add($"Adds {Breakdown.Num(p.Gain * 100, 0)}% to the grant (gold reaching the treasury)", gain);
        b?.Add($"A refusal would leave a grievance ({Breakdown.Num(AR.AiRefusalCost, 1)} months of revenue)", AR.AiRefusalCost * ordinary);
        b?.Add($"What it costs the crown ({Breakdown.Num(cost, 1)} months of revenue): {cd?.Cost ?? ""}", -cost * ordinary);
        return gain + AR.AiRefusalCost * ordinary - cost * ordinary;
    }

    /// <summary>The AI's rule for a petition (used directly and by the business kinds).</summary>
    public bool AiGrantsPetition(Petition p) =>
        PetitionValue(p, null) > 0 && CannotAnswerPetition(new AnswerPetitionCmd(p.Country, p.Id, true)) == null;

    /// <summary>The council's answers to a session's open petitions, each by the AI's rule.</summary>
    public Command[] AdvisedPetitionAnswers(int session)
    {
        var s = FindSession(session);
        if (s == null) return Array.Empty<Command>();
        return PetitionsOf(s).Where(p => p.Status == PetitionStatus.Open).OrderBy(p => p.Id)
            .Select(p => (Command)new AnswerPetitionCmd(p.Country, p.Id, AiGrantsPetition(p))).ToArray();
    }

    public CommandPreview ExplainPetitionAnswer(AnswerPetitionCmd a)
    {
        var p = FindPetition(a.Petition);
        string name = p != null ? ConcessionName(p.Concession) : "the petition";
        var b = new Breakdown();
        if (p != null)
        {
            if (a.Grant && p.Condition) b.Add("Gold added to the grant", PetitionGold(p));
            if (!a.Grant) b.Note("The estates remember the refusal at the next ask");
        }
        string what = p != null ? name.ToLowerInvariant() : name;
        return new CommandPreview(a, a.Grant ? $"Grant the petition: {what}" : $"Refuse the petition: {what}", b, CannotAnswerPetition(a));
    }

    /// <summary>The estates' answer in a sentence (as told to the realm).</summary>
    public string SessionAnswerText(AssemblySession s)
    {
        var a = AW.Assemblies[s.Assembly];
        string name = AssemblyName(a);
        return s.Answer switch
        {
            AssemblyAnswer.Full => $"The {name} grants all the crown asked",
            AssemblyAnswer.Part => $"The {name} grants {Breakdown.Num(s.Share * 100, 0)}% of what the crown asked",
            AssemblyAnswer.Conditions => $"The {name} grants {Breakdown.Num(s.Share * 100, 0)}% of what the crown asked, and {Breakdown.Num(Math.Min(1, s.ConditionalShare) * 100, 0)}% if its petitions are granted",
            _ => $"The {name} refuses the crown's ask",
        };
    }

    /// <summary>The name of an estate as an asker (Actor kind Estate: Id = country, Sub = estate or -1 for the assembly).</summary>
    public string EstateActorName(int country, int estate)
    {
        var a = AssembliesOn ? AssemblyOf(country) : null;
        if (a == null) return "the estates";
        return estate >= 0 && estate <= (int)Estate.Commons ? $"The {EstateName(a, (Estate)estate).ToLowerInvariant()} of the {AssemblyName(a)}" : $"The {AssemblyName(a)}";
    }

    /// <summary>Puts the session's open petitions, then the answer, to the realm through its business; false if it does not take it.</summary>
    bool RaiseAssemblyBusiness(Assembly a, AssemblySession s)
    {
        int c = a.Country;
        bool any = false;
        foreach (var p in PetitionsOf(s).Where(p => p.Status == PetitionStatus.Open).OrderBy(p => p.Id).ToList())
        {
            if (!UsesBusiness(c, EstatePetitionKind.Key)) break;
            int first = Enum.GetValues<Estate>().Where(e => (p.Estates & (1 << (int)e)) != 0).Select(e => (int)e).DefaultIfEmpty(-1).First();
            RaiseBusiness(EstatePetitionKind.Key, new Actor(ActorKind.Estate, c, first), c, new[] { p.Id });
            any = true;
        }
        if (s.Status == SessionStatus.Answered && PetitionsOf(s).Any(p => p.Status == PetitionStatus.Open) && UsesBusiness(c, GrantAnswerKind.Key))
        {
            RaiseBusiness(GrantAnswerKind.Key, new Actor(ActorKind.Estate, c, -1), c, new[] { s.Id });
            any = true;
        }
        return any;
    }
}
