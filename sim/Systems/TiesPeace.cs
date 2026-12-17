using Sim.State;

namespace Sim;

// A peace's tie term (PeaceTerms.Tie; orders.md §1 "Grades move ... by peace terms (a new term Tie {grade, due}
// generalises Homage and TributeYears)"). The record's side: how the term is checked, named, costed for the giver's
// acceptance, and applied. Which term a court asks, and what it is worth to it, is war motives' (WarStakes.cs), read
// from the log (TiesLog.cs). With realm ties off the term falls back to what the game had: homage for service, years of
// tribute at the term's share for tribute and gifts.

public sealed partial class Simulation
{
    /// <summary>The share and end of the next service tie sworn (TieSworn), set while a peace's term swears homage.</summary>
    (double Share, int Until)? tieSwornAs;

    /// <summary>Why a tie term cannot be part of this peace, or null.</summary>
    string? CannotTieTerm(int giver, PeaceTerms t, TieTerm tie)
    {
        if (!double.IsFinite(tie.Share) || tie.Share <= 0 || tie.Share > 1) return "A tie's due is a share of the payer's income, above 0 and at most 1";
        if (tie.Years < 0 || tie.Years > D.MaxTributeYears * 10) return $"A tie's term runs for 0 (no end) to {D.MaxTributeYears * 10} years";
        if (!Enum.IsDefined(tie.Grade)) return "No such grade";
        if (tie.Grade == TieGrade.Service)
        {
            if (t.Homage) return "Homage and a tie of service are the same term";
            if (OverlordOf(t.Beneficiary) == giver || SubjectsOf(giver).Count > 0) return "Homage is not possible between these two";
            if (t.Provinces.Count == ProvincesOf(giver).Count) return "Cannot take homage and every province";
        }
        else
        {
            if (t.TributeYears > 0) return "Years of tribute and a tie of tribute are the same term";
            if (t.Provinces.Count == ProvincesOf(giver).Count) return "Cannot take a tie and every province";
        }
        return null;
    }

    /// <summary>"tribute of a tenth of its income for 10 years from Jolof".</summary>
    string TieTermName(TieTerm tie, int giver) =>
        $"{GradeName(tie.Grade)} of {Breakdown.Num(100 * tie.Share, 0)}% of its income{(tie.Years > 0 ? $" for {tie.Years} years" : "")} from {CountryName(giver)}";

    /// <summary>
    /// What the term costs the giver, in the peace's war-score points (PeaceCost): service as homage does (homage_cost by
    /// the two realms' sizes) and, for a share above homage's, the excess as tribute; tribute and gifts as years of
    /// tribute do (tribute_cost_factor), at the term's share, over its years or max_tribute_years when it has no end.
    /// </summary>
    double TieTermCost(int giver, int ben, TieTerm tie)
    {
        double years = tie.Years > 0 ? tie.Years : D.MaxTributeYears;
        double Tribute(double share) => 100 * years * 12 * share / D.PeaceGoldMonths * D.TributeCostFactor;
        if (tie.Grade != TieGrade.Service) return Tribute(tie.Share);
        double v = D.HomageCost * Math.Clamp(SideValue(giver) / SideValue(ben), 0.25, 2);
        return v + Tribute(Math.Max(0, tie.Share - D.HomageShare));
    }

    /// <summary>
    /// Applies the term (ApplyPeace). With realm ties on: the tie, of origin Peace, ending after its years (service through
    /// SwearHomage, so the homage's other effects hold). Off: service is homage; tribute and gifts are years of tribute at
    /// the term's share of the giver's income (max_tribute_years when the term has none).
    /// </summary>
    internal void ApplyTieTerm(int giver, int ben, TieTerm tie)
    {
        int until = tie.Years > 0 ? State.Day + tie.Years * 365 : -1;
        if (tie.Grade == TieGrade.Service)
        {
            tieSwornAs = (tie.Share, until);
            SwearHomage(ben, giver);
            tieSwornAs = null;
            return;
        }
        if (RealmTiesOn)
        {
            MakeTie(ben, giver, -1, tie.Grade, tie.Share, tie.Grade == TieGrade.Gifts ? 12 : 1, TieOrigin.Peace, until: until);
            return;
        }
        int years = tie.Years > 0 ? tie.Years : D.MaxTributeYears;
        Dip.Tributes.Add(new TributeDue
        {
            Payer = giver, Receiver = ben, Monthly = tie.Share * Math.Max(1, State.Countries[giver].LastIncome), Until = State.Day + years * 365,
        });
    }
}
