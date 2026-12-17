using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Armies by source in the realm's business (docs/design/business.md, docs/design/armies.md): the questions the lords
/// and the companies put to the crown are the muster requests (<see cref="MusterRequest"/>, Musters.cs), answered by
/// <see cref="AnswerMusterCmd"/>. One kind per request kind; the item's first int is the request id. The AI's own rules
/// (AiWouldRetain, AiRenewCompany in Companies.cs) are its choice when routed.
/// </summary>
public abstract class MusterBusinessKind : BusinessKind
{
    public const string TermEnding = "contingent_term", Refusal = "lord_refusal", Arrears = "company_arrears",
        Offer = "company_offer", ContractEnding = "company_contract";

    /// <summary>The business kind of a request kind.</summary>
    public static string KeyOf(MusterRequestKind k) => k switch
    {
        MusterRequestKind.TermEnding => TermEnding,
        MusterRequestKind.Refusal => Refusal,
        MusterRequestKind.Arrears => Arrears,
        MusterRequestKind.Offer => Offer,
        _ => ContractEnding,
    };

    protected MusterBusinessKind(string yes, string no)
    {
        Option("yes", OptionRole.Yes, yes, (s, it) => new Command[] { new AnswerMusterCmd(it.To, it.Int(0), true) });
        Option("no", OptionRole.No, no, (s, it) => new Command[] { new AnswerMusterCmd(it.To, it.Int(0), false) });
        Text("title", "{0}");
        Text("body", "{0} If we do not answer: {1}.");
    }

    /// <summary>Silence is the request's default (they go home, the refusal stands, nothing is paid, the contract runs out).</summary>
    public override int LapseOption => 1;
    public override int AnswerDays(Simulation s, BusinessItem it) => 20;
    public override Office Office => Office.Marshal;
    protected abstract string IfSilent { get; }

    public static MusterRequest? Of(Simulation s, BusinessItem it) => s.State.Musters?.Requests.Find(r => r.Id == it.Int(0) && r.Country == it.To);

    public override string? Invalid(Simulation s, BusinessItem it) =>
        Of(s, it) is not { } r ? "It no longer stands" : s.DescribeRequest(r).Accept.Length == 0 ? "It no longer stands" : null;
    public override BText Title(Simulation s, BusinessItem it) => T("title", Of(s, it) is { } r ? s.DescribeRequest(r).Title : "A question of the musters");
    public override BText Body(Simulation s, BusinessItem it)
    {
        if (Of(s, it) is not { } r) return T("title", "It no longer stands");
        var (title, accept, refuse, _) = s.DescribeRequest(r);
        return T("body", $"{title}. We may answer: {accept}; or: {refuse}.", IfSilent);
    }
    public override void Reasons(Simulation s, BusinessItem it, Breakdown b)
    {
        if (Of(s, it) is { } r) b.Lines.AddRange(s.DescribeRequest(r).Why.Lines);
    }
    public override int War(Simulation s, BusinessItem it) => Of(s, it)?.War ?? -1;
    public override double? Cost(Simulation s, BusinessItem it, int option, Breakdown? b) =>
        option == Yes && Of(s, it) is { } r ? r.Cost : 0;
    public override bool HasCost => true;
    public override double Interest(Simulation s, BusinessItem it, Breakdown? b) => Of(s, it) is { } r ? s.MusterInterest(r, b) : -1;
}

public sealed class ContingentTermKind : MusterBusinessKind
{
    public override string Id => TermEnding;
    public override string Name => "Contingents' terms ending";
    protected override string IfSilent => "they go home when their term ends";
    public ContingentTermKind() : base("Keep them for pay", "Let them go home") { }
    public override Severity Severity(Simulation s, BusinessItem it) => Sim.State.Severity.Important;
}

public sealed class LordRefusalKind : MusterBusinessKind
{
    public override string Id => Refusal;
    public override string Name => "Lords refusing the summons";
    protected override string IfSilent => "the refusal stands";
    public LordRefusalKind() : base("Offer it wages", "Accept the refusal") { }
}

public sealed class CompanyArrearsKind : MusterBusinessKind
{
    public override string Id => Arrears;
    public override string Name => "Companies' arrears";
    protected override string IfSilent => "nothing is paid, and an unpaid company plunders, goes over to the enemy or leaves";
    public override Office Office => Office.Treasurer;
    public CompanyArrearsKind() : base("Pay the arrears", "Refuse") { }
    public override Severity Severity(Simulation s, BusinessItem it) => Sim.State.Severity.Urgent;
}

public sealed class CompanyOfferKind : MusterBusinessKind
{
    public override string Id => Offer;
    public override string Name => "Companies offering service";
    protected override string IfSilent => "the offer is declined";
    public CompanyOfferKind() : base("Hire the company", "Decline") { }
}

public sealed class CompanyContractKind : MusterBusinessKind
{
    public override string Id => ContractEnding;
    public override string Name => "Companies' contracts ending";
    protected override string IfSilent => "the contract runs out and the company is released";
    public override Office Office => Office.Treasurer;
    public CompanyContractKind() : base("Renew the contract", "Release the company") { }
}

public sealed partial class Simulation
{
    /// <summary>
    /// The realm's own weighing of a muster question (what its AI decides by, and an officer starts from): keep a
    /// contingent as the AI would, renew a contract as the AI would, hire a company its budget bears; the AI accepts
    /// refusals and does not pay arrears ahead of its troops' pay.
    /// </summary>
    public double MusterInterest(MusterRequest r, Breakdown? b)
    {
        int c = r.Country;
        var country = State.Countries[c];
        double room = AiMilitaryBudget(country) - ArmyUpkeep(c);
        switch (r.Kind)
        {
            case MusterRequestKind.TermEnding when ContingentById(r.Subject) is { } k && ArmyById(k.ArmyId) is { } a:
            {
                bool keep = AiWouldRetain(k, a);
                b?.Add($"The war budget left after the army's pay ({room:F1} gold a month) against their pay ({ArmyPayIfPaid(a):F1})", room - ArmyPayIfPaid(a));
                b?.Note(keep ? "A siege well along, or a war going our way: worth their wages" : "Neither a siege well along nor a war going our way");
                return keep ? 1 : -1;
            }
            case MusterRequestKind.ContractEnding when CompanyById(r.Subject) is { } co:
            {
                bool renew = AiRenewCompany(co);
                b?.Note(renew ? "At war, and the budget bears the army" : AtWarAny(c) ? "The army costs more than the budget bears" : "At peace: no need of hired men");
                return renew ? 1 : -1;
            }
            case MusterRequestKind.Offer when CompanyById(r.Subject) is { } co2:
                b?.Add($"The war budget left after the army's pay, against the company's price ({CompanyPrice(co2):F1})", room - CompanyPrice(co2));
                return AtWarAny(c) ? room - CompanyPrice(co2) : -1;
            case MusterRequestKind.Arrears:
                b?.Note("The crown pays its troops from its revenue as it can; arrears paid ahead leave less for the rest");
                return -1;
            default:
                b?.Note("The lords were summoned on the terms the crown chose");
                return -1;
        }
    }
}

/// <summary>
/// The forces that would actually serve a realm in a war on a target, by source, and what they would cost: read-only,
/// for war councils and the conquest-prospect log (agent/prospect). Lords answer as they would be summoned (with
/// wages if the realm's AI would offer them, or the player's choice); terms are the realm's custom or the paid term.
/// </summary>
public sealed record ServingForces(
    bool Paid,
    double Household,
    double Arrayed,
    double ArrayMore,
    IReadOnlyList<LordAnswer> Lords,
    double LordsMen,
    int LordsMusterDays,
    int TermDays,
    double CompaniesMen,
    double CompaniesPrice,
    double MonthlyCost,
    double MonthlyBudget);

public sealed partial class Simulation
{
    public ServingForces ForcesFor(int realm, int target)
    {
        var country = State.Countries[realm];
        bool paid = IsPlayer(realm) ? MusterOf(realm).PayContingents : AiWouldPayLords(realm);
        var (aim, provinces) = SuggestAim(realm, target);
        var answers = LordsOf(realm).Count > 0 ? Answers(ProposedView(realm, target, aim, provinces, paid), false) : new List<LordAnswer>();
        double household = 0, arrayed = 0;
        foreach (var a in State.Armies)
            if (a.Owner == realm && a.Fleet == 0)
            {
                if (a.Source == ArmySource.Household) household += a.Men;
                else if (a.Source == ArmySource.Crown) arrayed += a.Men;
            }
        var coming = answers.Where(x => !x.Refuses && !x.Scutage && !x.Serving && !x.SeatLost && x.Men >= AMR.ContingentMinMen).ToList();
        double lordsMen = coming.Sum(x => x.Men);
        double wages = paid ? lordsMen * SourceRate(Compositions.Retinue) / 1000 : 0;
        double budget = AiMilitaryBudget(country);
        double room = Math.Max(0, budget - ArmyUpkeep(realm) - CommittedWages(realm) - wages);
        // Companies within reach that the room left would pay, nearest first.
        double coMen = 0, coPrice = 0;
        foreach (var co in Mu.Companies.Where(x => x.Employer < 0).OrderBy(x => CompanyReach(x, realm).Days).ThenBy(x => x.Id))
        {
            var (days, p) = CompanyReach(co, realm);
            double price = CompanyPrice(co);
            if (p < 0 || days > AMR.HireReachDays || coPrice + price > room) continue;
            coMen += co.Men;
            coPrice += price;
        }
        double arrayRate = SourceRate(Compositions.Arrayed);
        double arrayMore = Math.Max(0, Math.Min(country.Manpower, (room - coPrice) / Math.Max(1e-9, arrayRate) * 1000));
        int term = paid ? AMR.PaidTermDays : RealmType(realm).LevyServiceDays;
        double cost = ArmyUpkeep(realm) + wages + coPrice + arrayMore * arrayRate / 1000;
        return new ServingForces(paid, household, arrayed, arrayMore, answers, lordsMen,
            coming.Count > 0 ? coming.Max(x => x.Days) : 0, term, coMen, coPrice, cost, budget);
    }
}
