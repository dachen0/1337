using Sim.Data;
using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Armies by source (docs/design/armies.md): who the men in the field are (crown, household, lords, companies), how
/// many of what the lords owe they send, how long contingents serve, how long companies' contracts run, the pay per
/// man, and the free companies at large. Reads the muster counters and the armies; never changes the state.
/// </summary>
public sealed class ArmiesCollector : StatsCollector
{
    ArmyCounters start = new();
    double crownMen, householdMen, lordMen, companyMen;
    double maaHousehold, maaAll;
    double paySum, paidMen;
    double freeMenSum, popSum;
    int samples;

    public override void Start(Simulation sim)
    {
        var s = sim.State.Musters?.Stats ?? new ArmyCounters(); // armies by source off: nothing to count
        start = new ArmyCounters
        {
            Summons = s.Summons, Answers = s.Answers, Refusals = s.Refusals, PaidSummons = s.PaidSummons, PaidAnswers = s.PaidAnswers,
            UnpaidTermsServed = s.UnpaidTermsServed, MenOwed = s.MenOwed, MenSent = s.MenSent, ContingentsHome = s.ContingentsHome,
            ServiceDaysSum = s.ServiceDaysSum, UnpaidDaysSum = s.UnpaidDaysSum, PaidDaysSum = s.PaidDaysSum, PaidContingents = s.PaidContingents,
            CompaniesHired = s.CompaniesHired, CompaniesDeserted = s.CompaniesDeserted, CompaniesTurned = s.CompaniesTurned,
            CompaniesBroken = s.CompaniesBroken, CompaniesBoughtOff = s.CompaniesBoughtOff, CompaniesFormed = s.CompaniesFormed,
            CompaniesDissolved = s.CompaniesDissolved, CompaniesStanding = s.CompaniesStanding, ContractDaysSum = s.ContractDaysSum,
            ContractsEnded = s.ContractsEnded, UnpaidPlunderMonths = s.UnpaidPlunderMonths,
        };
    }

    public override void Month(Simulation sim)
    {
        var st = sim.State;
        var r = sim.Data.Armies;
        double maaShare(string comp) =>
            r.Compositions.TryGetValue(comp, out var c) && c.TryGetValue("men_at_arms", out var v) ? v / Math.Max(1e-9, c.Values.Sum()) : 0;
        double hMaa = maaShare(Compositions.Household), retMaa = maaShare(Compositions.Retinue), coMaa = maaShare(Compositions.Company);
        foreach (var a in st.Armies)
        {
            double pay = sim.ArmyPay(a);
            if (pay > 0) { paySum += pay; paidMen += a.Men; }
            if (!sim.AtWarAny(a.Owner)) continue;
            switch (a.Source)
            {
                case ArmySource.Household: householdMen += a.Men; maaHousehold += a.Men * hMaa; maaAll += a.Men * hMaa; break;
                case ArmySource.Lord:
                    lordMen += a.Men;
                    if (sim.ContingentOf(a) is { } k && k.Raised > 0) maaAll += a.Men * retMaa * k.FromRetinue / k.Raised;
                    break;
                case ArmySource.Company: companyMen += a.Men; maaAll += a.Men * coMaa; break;
                default: crownMen += a.Men; break;
            }
        }
        double pop = 0;
        foreach (var ps in st.Provinces) foreach (var g in ps.Pops) pop += g.Size * 1000;
        double free = 0;
        if (st.Musters != null) foreach (var co in st.Musters.Companies) if (co.Employer < 0) free += co.Men;
        freeMenSum += free;
        popSum += pop;
        samples++;
        if (sim.Date.Month == 1) Point("armies.free_company_men", sim.Date.Year, free);
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        var s = sim.State.Musters?.Stats ?? new ArmyCounters();
        double all = crownMen + householdMen + lordMen + companyMen;
        string mix = all > 0 ? $"men in the field at war: crown arrayed {crownMen / all:P0}, household {householdMen / all:P0}, lords {lordMen / all:P0}, companies {companyMen / all:P0}" : "no one at war";
        r.Set("armies.crown_share", all > 0 ? (crownMen + householdMen) / all : null, mix);
        r.Set("armies.lords_share", all > 0 ? lordMen / all : null, mix);
        r.Set("armies.company_share", all > 0 ? companyMen / all : null, mix);
        r.Set("armies.household_share", maaAll > 0 ? maaHousehold / maaAll : null, "men-at-arms of the household over all men-at-arms of realms at war (by the compositions in common/armies)");

        int summons = s.Summons - start.Summons, answers = s.Answers - start.Answers;
        int paidSummons = s.PaidSummons - start.PaidSummons, paidAnswers = s.PaidAnswers - start.PaidAnswers;
        r.Set("realm.levy_compliance", paidSummons > 0 ? (double)paidAnswers / paidSummons : null,
            $"{paidAnswers} of {paidSummons} lords summoned with pay answered; unpaid and paid together {answers} of {summons}");
        double owed = s.MenOwed - start.MenOwed, sent = s.MenSent - start.MenSent;
        r.Set("armies.turnout", owed > 0 ? sent / owed : null, $"{sent:N0} men sent of {owed:N0} owed in {summons} summonses");
        int terms = s.UnpaidTermsServed - start.UnpaidTermsServed;
        r.Set("armies.unpaid_service_days", terms > 0 ? (s.UnpaidDaysSum - start.UnpaidDaysSum) / terms : null,
            $"{terms} contingents that served their unpaid term to its end (household realms' custom is longer)");
        int paid = s.PaidContingents - start.PaidContingents;
        r.Set("armies.expedition_days", paid > 0 ? (s.PaidDaysSum - start.PaidDaysSum) / paid : null,
            $"{paid} paid contingents, muster to march home");
        int home = s.ContingentsHome - start.ContingentsHome;
        r.Set("armies.service_days", home > 0 ? (s.ServiceDaysSum - start.ServiceDaysSum) / home : null, $"{home} contingents, paid and unpaid");
        int contracts = s.ContractsEnded - start.ContractsEnded;
        r.Set("armies.company_contract_days", contracts > 0 ? (s.ContractDaysSum - start.ContractDaysSum) / contracts : null,
            $"{contracts} contracts ended (renewed, run out, deserted or gone over); {s.CompaniesHired - start.CompaniesHired} hires");
        r.Set("armies.pay_per_1000", paidMen > 0 ? paySum / paidMen * 1000 : null, "gold a month per 1,000 men in the crown's pay, all paid armies");
        r.Set("armies.free_company_men_per_100k", popSum > 0 ? freeMenSum / popSum * 100000 : null,
            $"companies formed {s.CompaniesFormed - start.CompaniesFormed}, dissolved {s.CompaniesDissolved - start.CompaniesDissolved}, broken {s.CompaniesBroken - start.CompaniesBroken}, " +
            $"bought off {s.CompaniesBoughtOff - start.CompaniesBoughtOff}, went over {s.CompaniesTurned - start.CompaniesTurned}, deserted {s.CompaniesDeserted - start.CompaniesDeserted}, " +
            $"taken into a household {s.CompaniesStanding - start.CompaniesStanding}; {s.UnpaidPlunderMonths - start.UnpaidPlunderMonths} unpaid months of plunder");
    }
}
