using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// The crown AI's use of its assembly (docs/design/assemblies.md, AI): ask when the war chest runs low or debts weigh,
/// for what it needs, in the form and with the concessions that bring most for their cost; answer the petitions the
/// same way; ask for a tax for ever when a long war meets a shallow assembly; levy without consent when broke and the
/// assembly will not or cannot help. Every choice goes through the same commands and forecast the player uses.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Monthly for each AI crown with an assembly.</summary>
    void AiAssembly(Assembly a)
    {
        int c = a.Country;
        if (a.Session >= 0) return;
        if (!AtWarAny(c) && State.Countries[c].Finance.Loans.Count == 0) return;
        using var cache = ClassCache();
        var country = State.Countries[c];
        if (a.LastAsk >= 0 && State.Day - a.LastAsk < AR.AiMinMonthsBetween * 30) return;
        if (a.LastRefusal >= 0 && State.Day - a.LastRefusal < AR.AiRepeatAfterRefusalMonths * 30 && !AskSituation(c).Invaded) return;

        double ordinary = Math.Max(1, country.LastIncome - ExtraordinaryIncome(c));
        bool war = AtWarAny(c);
        double need = 0;
        AskPurpose why = AskPurpose.None;
        if (war)
        {
            // Monthly war deficit against ordinary revenue; what the grants already granted will still bring.
            double deficit = Math.Max(0, country.LastExpenses - ordinary);
            double coming = 0;
            foreach (var g in GrantsBeingCollected(c))
                if (!g.Ended) coming += g.Perpetual ? 0 : g.LastNet * Math.Max(0, g.Months - g.MonthsDone);
            double chest = Math.Max(0, country.Treasury) + coming;
            if (deficit <= 0 || chest >= AR.AiChestMonths * deficit) { if (!AiPerpetual(a)) AiLevy(a, 0); return; }
            need = 2 * AR.AiChestMonths * deficit - chest;
            why = AskSituation(c).Purpose;
        }
        else
        {
            double debt = TotalDebt(c);
            if (debt > AR.AiDebtYears * 12 * ordinary && MonthlyInterest(c) > AR.AiDebtInterestShare * ordinary
                && (a.LastAsk < 0 || State.Day - a.LastAsk > AR.AiPeaceAskYears * 365))
            {
                need = debt;
                why = AskPurpose.Debts;
            }
        }
        if (need <= 0) return;
        // An assembly no longer summoned is not summoned unless the realm is invaded: the crown taxes by its own authority.
        if (a.Stage == 0 && !AskSituation(c).Invaded) { if (war) AiLevy(a, need, true); return; }
        // A promise not to ask for a year holds unless the realm is invaded.
        if (PromisesBrokenBy(c, "summon").Any() && !AskSituation(c).Invaded) return;
        if (AiPerpetual(a)) return;

        var ask = AiBestAsk(a, need, out var forecast);
        if (ask == null || forecast == null || forecast.ExpectedGold < 0.05 * need) { AiLevy(a, need); return; }
        var cmd = new SummonAssemblyCmd(c, ask.Subsidies, ask.Tenths, ask.Form, false, ask.Concessions.ToArray());
        if (!Execute(cmd).Ok) AiLevy(a, need);
        _ = why;
    }

    /// <summary>
    /// The ask that brings the most net of its concessions' cost: subsidies enough for the need (or half of it, if the
    /// whole would be refused), in the lay form that brings most, the clergy's tenth where they vote it, then
    /// concessions added greedily while each adds more gold than its cost in months of revenue.
    /// </summary>
    Ask? AiBestAsk(Assembly a, double need, out AskForecast? best)
    {
        best = null;
        int c = a.Country;
        var sit = AskSituation(c);
        var members = Members(a, sit);
        double ordinary = Math.Max(1, State.Countries[c].LastIncome - ExtraordinaryIncome(c));
        var k = KindOf(a);
        Ask? bestAsk = null;
        double bestValue = double.MinValue;
        double effGuess = Math.Max(0.3, CollectionEfficiency(a, new Ask()));
        int wanted = (int)Math.Clamp(Math.Ceiling(need / Math.Max(1, a.Quota * effGuess)), 1, AR.MaxSubsidies);
        double Value(Ask ask, AskForecast f)
        {
            double cost = ask.Concessions.Sum(id => Data.Assemblies.Concessions.TryGet(id, out var cd) ? cd.AiCost : 0) * ordinary;
            double felt = Data.Assemblies.Forms.TryGet(ask.Form, out var fd) ? fd.Felt : 1;
            return Math.Min(f.ExpectedGold, need * 1.25) - cost - (felt - 1) * 0.1 * f.ExpectedGold;
        }
        foreach (var form in Data.Assemblies.Forms.All)
        {
            if (form.Clerical) continue;
            foreach (int n in new[] { wanted, Math.Max(1, (wanted + 1) / 2) }.Distinct())
            {
                var ask = new Ask { Subsidies = n, Form = form.Id, Tenths = k.ClergyTenths ? Math.Min(AR.MaxTenths, 1) : 0 };
                var f = Forecast(a, ask, sit, members, false);
                double v = Value(ask, f);
                if (v > bestValue + 1e-9) { bestValue = v; bestAsk = ask; best = f; }
            }
        }
        if (bestAsk == null || best == null) return null;
        foreach (var cd in Data.Assemblies.Concessions.All.OrderBy(x => x.AiCost).ThenBy(x => x.Id, StringComparer.Ordinal))
        {
            if (!ConcessionAllowed(a, cd)) continue;
            var trial = new Ask { Subsidies = bestAsk.Subsidies, Form = bestAsk.Form, Tenths = bestAsk.Tenths, Concessions = new List<string>(bestAsk.Concessions) { cd.Id } };
            var tf = Forecast(a, trial, sit, members, false);
            double v = Value(trial, tf);
            if (v > bestValue + 1e-9) { bestValue = v; bestAsk = trial; best = tf; }
        }
        return bestAsk;
    }

    /// <summary>The AI crown answers the petitions: grants each whose gain in gold is worth its cost in months of revenue.</summary>
    void AiAnswerPetitions(Assembly a, AssemblySession s)
    {
        int c = a.Country;
        double ordinary = Math.Max(1, State.Countries[c].LastIncome - ExtraordinaryIncome(c));
        double eff = CollectionEfficiency(a, s.Ask);
        foreach (var p in PetitionsOf(s).Where(p => p.Status == PetitionStatus.Open).OrderBy(p => p.Id).ToList())
        {
            double cost = Data.Assemblies.Concessions.TryGet(p.Concession, out var cd) ? cd.AiCost : 1;
            // A refusal leaves a grievance that makes the next grant dearer: worth ai_refusal_cost months of revenue.
            bool grant = p.Gain * s.AskedGold * eff + AR.AiRefusalCost * ordinary > cost * ordinary && CannotAnswerPetition(new AnswerPetitionCmd(c, p.Id, true)) == null;
            AnswerPetition(a, s, p, grant);
        }
    }

    /// <summary>
    /// A tax for ever: asked by a crown at war five years in the last ten, invaded or attacked, whose assembly is
    /// shallow and does not collect its own grants (France 1439). True if it summoned.
    /// </summary>
    bool AiPerpetual(Assembly a)
    {
        int c = a.Country;
        if (a.Perpetual >= 0 || a.Session >= 0 || a.Depth >= AR.AiPerpetualDepth || a.Collector == Collector.Estates) return false;
        if (a.WarMonths < AR.AiPerpetualWarMonths) return false;
        var sit = AskSituation(c);
        if (sit.Purpose != AskPurpose.Defence) return false;
        var form = Data.Assemblies.Forms.All.FirstOrDefault(f => !f.Clerical);
        if (form == null) return false;
        var ask = new Ask { Subsidies = AR.PerpetualSubsidies, Form = form.Id, Perpetual = true };
        var f = ForecastAsk(c, ask, false);
        if (f == null || f.Answer is AssemblyAnswer.Refused) return false;
        return Execute(new SummonAssemblyCmd(c, ask.Subsidies, 0, ask.Form, true)).Ok;
    }

    /// <summary>
    /// Taxing without consent: only a crown at war whose assembly is shallow and either no longer summoned, or has just
    /// refused it while the crown is in financial straits; never against its own promise unless invaded; not again
    /// within three years.
    /// </summary>
    void AiLevy(Assembly a, double need, bool lapsed = false)
    {
        int c = a.Country;
        if (!AtWarAny(c) || a.Depth >= AR.AiLevyDepth) return;
        if (!lapsed && !InFinancialStraits(c)) return;
        bool refused = a.LastRefusal >= 0 && State.Day - a.LastRefusal < 365;
        if (!refused && !lapsed) return;
        if (a.LastLevy >= 0 && State.Day - a.LastLevy < 3 * 365) return;
        if (PromisesBrokenBy(c, "levy").Any() && !AskSituation(c).Invaded) return;
        double eff = Math.Max(0.2, CollectionEfficiency(a, new Ask()) * AR.WithoutConsentYield);
        double n = Math.Clamp(Math.Ceiling(Math.Max(need, 1) / Math.Max(1, a.Quota * eff)), 1, Math.Min(3, AR.MaxSubsidies));
        Execute(new LevyWithoutConsentCmd(c, n, "movables"));
    }
}
