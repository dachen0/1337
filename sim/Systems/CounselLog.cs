using Sim.State;

namespace Sim;

/// <summary>
/// The shadow ledger of the councillors' advice on peace offers (Counsel.cs; docs/design/court_experiment.md): for
/// each offer, what the treasurer and the chancellor expected, the answer given, and what followed on the course
/// actually taken (cash when the payment fell due, who held the land a day later, the crown's share of it the first
/// month, and the receiver's receipts from it after 1, 5 and 10 years). It lives beside the simulation, never in its
/// state: nothing here is saved or hashed, and turning it on changes no outcome. Tools call <see cref="Observe"/> after
/// each tick to follow the outcomes.
/// </summary>
public sealed class CounselLog
{
    public readonly List<CounselEntry> Entries = new();
    readonly Dictionary<int, CounselEntry> byOffer = new();
    public static readonly int[] Years = { 1, 5, 10 };

    /// <summary>Called when an offer reaches its receiver (Commands.DoOfferPeace), before anyone answers.</summary>
    public CounselEntry Offered(Simulation s, War w, int from, int receiver, PeaceTerms t)
    {
        var e = new CounselEntry { Advice = s.AdvisePeace(receiver, w, from, t) };
        var f = s.State.Countries[receiver];
        e.TreasuryThen = f.Treasury;
        e.IncomeThen = f.LastIncome;
        e.DebtThen = s.TotalDebt(receiver);
        if (e.Advice.Treasurer.DueLoan >= 0) e.PrincipalThen = e.Advice.Treasurer.Principal;
        e.ArrearsThen = f.Finance.Loans.Sum(l => l.Arrears);
        Entries.Add(e);
        return e;
    }

    /// <summary>The offer waits in the receiver's business (the player or an AI court routed through it).</summary>
    public void Pending(CounselEntry e, int offerId) { e.OfferId = offerId; e.ViaBusiness = true; byOffer[offerId] = e; }

    public void Answered(Simulation s, CounselEntry e, bool accepted, string reason)
    {
        e.Accepted = accepted;
        e.AnsweredDay = s.State.Day;
        e.Reason = reason;
    }

    /// <summary>An answer to an offer waiting in the business (Commands.DoRespond).</summary>
    public void Answered(Simulation s, int offerId, bool accepted, string reason)
    {
        if (byOffer.Remove(offerId, out var e)) Answered(s, e, accepted, reason);
    }

    /// <summary>Follows the outcomes: call after each tick.</summary>
    public void Observe(Simulation s)
    {
        int day = s.State.Day;
        bool month = new Date(day).IsFirstOfMonth;
        foreach (var e in Entries)
        {
            if (e.Accepted == null)
            {
                // An offer in the business that is no longer there was withdrawn (the war ended, the offer went stale).
                if (e.ViaBusiness && !e.Withdrawn && !s.State.Offers.Any(o => o.Id == e.OfferId)) { e.Withdrawn = true; byOffer.Remove(e.OfferId); }
                continue;
            }
            if (day <= e.AnsweredDay) continue;
            var a = e.Advice;
            int r = a.Receiver;
            if (!e.LandChecked && e.Accepted == true)
            {
                e.LandChecked = true;
                foreach (var lf in AllLand(a))
                {
                    var ps = s.State.Provinces[lf.Province];
                    e.Land.Add(new LandOutcome { Province = lf.Province, Owner = ps.Owner, Holder = ps.Holder, HolderMatch = ps.Owner == lf.Recipient && ps.Holder == lf.HolderAfter,
                        Privileges = ps.Holder >= 0 ? s.State.Realm.Lords[ps.Holder].Privileges.ToList() : new List<string>() });
                }
            }
            if (month)
            {
                if (e.Accepted == true && !e.FirstMonthDone)
                {
                    e.FirstMonthDone = true;
                    foreach (var o in e.Land)
                    {
                        var sp = s.Split(o.Province);
                        o.ShareFirstMonth = sp.Crown;
                        o.CrownFirstMonth = s.CrownRevenue(o.Province);
                        o.GripFirstMonth = sp.Grip;
                    }
                }
                if (e.Months < Years[^1] * 12)
                {
                    e.Months++;
                    foreach (var lf in AllLand(a))
                        if (s.State.Provinces[lf.Province].Owner == r) e.Receipts += s.CrownRevenue(lf.Province);
                }
            }
            if (e.Cash == null && a.Treasurer.NoAdvice == null && day >= a.Treasurer.Horizon)
            {
                var c = s.State.Countries[r];
                var loan = c.Finance.Loans.FirstOrDefault(l => l.Id == a.Treasurer.DueLoan);
                double repaid = a.Treasurer.DueLoan < 0 ? 0 : loan == null ? e.PrincipalThen : Math.Max(0, e.PrincipalThen - loan.Principal);
                double debtNow = s.TotalDebt(r);
                e.Borrowed = Math.Max(0, debtNow - (e.DebtThen - repaid));
                e.Cash = c.Treasury + repaid - e.Borrowed;
                e.Repaid = a.Treasurer.DueLoan < 0 ? null : loan == null || loan.Principal <= 0.01;
                e.Settlement = a.Treasurer.DueLoan < 0 ? "no payment due" : e.Repaid == true ? "repaid"
                    : c.Finance.Loans.Sum(l => l.Arrears) > e.ArrearsThen ? "in arrears" : "renewed or partly repaid";
            }
            for (int i = 0; i < Years.Length; i++)
                if (e.ReceiptsAt[i] == null && day >= e.AnsweredDay + Years[i] * 365)
                {
                    e.ReceiptsAt[i] = e.Receipts;
                    e.TreasuryAt[i] = s.State.Countries[r].Treasury;
                    e.HeldAt[i] = AllLand(a).Count(lf => s.State.Provinces[lf.Province].Owner == r);
                    if (i == 0)
                        foreach (var o in e.Land)
                        {
                            var ps = s.State.Provinces[o.Province];
                            o.OwnerYear = ps.Owner; o.HolderYear = ps.Holder; o.CrownYear = s.CrownRevenue(o.Province);
                            var lf = AllLand(a).First(x => x.Province == o.Province);
                            o.VarianceYear = s.ExplainVariance(lf.Province, lf.Recipient, lf.HolderAfter, lf.Output, lf.GripAfter, lf.OwedAfter, lf.ComplianceAfter, lf.ShareAfter);
                        }
                }
        }
    }

    static IEnumerable<LandForecast> AllLand(PeaceCounsel a) =>
        a.Chancellor.NoAdvice == null ? a.Chancellor.Land.Concat(a.Chancellor.Separated) : Enumerable.Empty<LandForecast>();
}

/// <summary>One offer: the advice, the answer and what followed.</summary>
public sealed class CounselEntry
{
    public PeaceCounsel Advice = new();
    public int OfferId = -1;
    public bool ViaBusiness;
    public bool? Accepted;
    public int AnsweredDay = -1;
    public string Reason = "";
    public bool Withdrawn;
    public double TreasuryThen, IncomeThen, DebtThen, PrincipalThen;
    public int ArrearsThen;

    /// <summary>The course taken: accept, or refuse and fight on.</summary>
    public CounselPath Taken => Accepted == true ? CounselPath.Accept : CounselPath.Continue;

    // The treasurer's horizon.
    /// <summary>Cash in hand when the payment fell due: the treasury after that month's accounts, plus what was repaid on
    /// the loan, less anything borrowed since (null until then).</summary>
    public double? Cash;
    public double Borrowed;
    public bool? Repaid;
    public string Settlement = "";

    // The land.
    public bool LandChecked, FirstMonthDone;
    public readonly List<LandOutcome> Land = new();
    public int Months;
    /// <summary>The receiver's crown receipts from the land in the terms (and lands separated from a ceded seat), summed monthly.</summary>
    public double Receipts;
    public readonly double?[] ReceiptsAt = new double?[3], TreasuryAt = new double?[3];
    public readonly int?[] HeldAt = new int?[3];

    /// <summary>The receipts the chancellor's figures imply for the course taken, a month: on accepting, what the receiver
    /// gains under the predicted holders (nothing from land it gives); on refusing, what it takes from the land now.</summary>
    public double ForecastReceipts
    {
        get
        {
            var ch = Advice.Chancellor;
            if (ch.NoAdvice != null) return double.NaN;
            int r = Advice.Receiver;
            double v = 0;
            foreach (var lf in ch.Land.Concat(ch.Separated))
                v += Taken == CounselPath.Accept ? (lf.Recipient == r ? lf.CrownAfter : 0) : (lf.Owner == r ? lf.CrownNow : 0);
            return v;
        }
    }
}

/// <summary>A province after an accepted peace: who holds it a day later, and what reached the crown the first month.</summary>
public sealed class LandOutcome
{
    public int Province, Owner, Holder;
    public bool HolderMatch;
    public List<string> Privileges = new();
    public double ShareFirstMonth = double.NaN, CrownFirstMonth = double.NaN, GripFirstMonth = double.NaN;
    /// <summary>A year after the answer: owner, holder and gold a month to the owner's crown (-2: not yet).</summary>
    public int OwnerYear = -2, HolderYear = -2;
    public double CrownYear = double.NaN;
    /// <summary>A year after the answer: the recipient's gold a month from it less the chancellor's forecast, by cause
    /// (Simulation.ExplainVariance; the forecast assumed land kept in the domain stays there).</summary>
    public List<VarianceLine> VarianceYear = new();
}
