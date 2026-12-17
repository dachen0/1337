namespace Sim.Data;

public sealed partial class Defines
{
    /// <summary>
    /// Court step 3 (sim/Systems/Commitments.cs; docs/design/court.md "Let the decision bind"): a lord whose seat a peace
    /// moves may offer to remit his dues to the new crown if it confirms a privilege he holds; envoys carry a mandate;
    /// the first collection is recorded against the promise. Off: no state, no draws, and every game hashes as before.
    /// </summary>
    public bool CourtCommitments = false;

    /// <summary>
    /// Court step 4 (docs/design/court_experiment.md "4."), with commitments on: the claimant and the guarantors of the
    /// realm that gave land up read the bargain (whether its holder assented) instead of the anonymous count of recent
    /// cessions. False: the step-3 shortcut, for the side-by-side comparison.
    /// </summary>
    public bool CourtReadBargain = true;

    /// <summary>
    /// Court step 4, with commitments on: a common fear is counted once, where it is a reason (alliances and
    /// guarantees), not again through opinion (court.md: counted twice it gives the same loss twice the weight).
    /// </summary>
    public bool CourtCommonFearOnce = true;

    /// <summary>
    /// Court step 4, with commitments on: a holder settled over his head answers it. One who would not treat because he
    /// stands by his crown leaves the ceded land rather than hold it of the new crown (his lands there fall to its domain);
    /// one whose condition was refused or never answered comes over with the grievance of land and privileges taken
    /// without his assent (he pays less as his compliance follows his loyalty, and may rise); one who assented comes over
    /// on his terms, without the grievance of a conquered lord. False: every ceded lord as in step 3.
    /// </summary>
    public bool CourtHolderAnswers = true;

    /// <summary>
    /// Court step 4, with commitments on: the gold of a peace that the paying crown does not hold at the signing is
    /// promised, payable within court_payment_months in monthly shares from its treasury (the ransoms were paid in terms
    /// from the year's revenue; money moves monthly here); what is still unpaid at the term breaks the promise on the
    /// record. False: the gold is capped at the payer's treasury, as before.
    /// </summary>
    public bool CourtPaymentPromises = true;

    /// <summary>
    /// Months in which the rest of a peace's gold falls due. David II's ransom (Berwick, 1357) was 100,000 marks in ten
    /// yearly terms and John II's (Brétigny, 1360) three million écus in yearly terms after a first payment: a year is
    /// the first term of both (recalled from Penman, David II, 2004, and Sumption, Trial by Fire, 1999; pages not
    /// checked here).
    /// </summary>
    public int CourtPaymentMonths = 12;

    /// <summary>
    /// The realm's war rate of dues ends on the day its last war ends (a peace, a truce, the war's end), not at its next
    /// monthly review (up to 30 days later; found by the court's first collections and by the armies branch). False:
    /// the old lag, for the golden-hash tests.
    /// </summary>
    public bool WarRateEndsWithPeace = true;
}
