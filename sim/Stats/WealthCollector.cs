namespace Sim.Stats;

/// <summary>
/// Wealth W1, the holding bands (docs/design/wealth.md §15 W1; rows in data/plausibility/60_wealth.json): coin against
/// wealth, the peasants' coin a head against the burghers' where both live, rural against urban wealth a head, the
/// peasants in debt, village loans in dearth years against others, land sold after a dearth against other years, debt
/// against the debtors' income, and the lords' share of the world's metal. Yearly on 1 January; "not measured" while
/// wealth_bands is off.
/// </summary>
public sealed class WealthCollector : StatsCollector
{
    static readonly string[] Ids =
    {
        "wealth.coin_share", "wealth.peasant_vs_burgher_coin", "wealth.rural_urban", "wealth.peasants_in_debt",
        "wealth.loans_dearth", "wealth.land_sold_dearth", "wealth.land_sold_any", "wealth.debt_to_income", "wealth.lords_metal_share", "wealth.plate_metal_share", "wealth.lords_income_spent",
    };

    int years;
    double coinShareSum, peasantBurgherSum, ruralUrbanSum, inDebtSum, debtIncomeSum, lordsSum, plateSum;
    int peasantBurgherN, ruralUrbanN, debtIncomeN;
    double loansDearth, loansOther, landDearth, landOther, landAll;
    int dearthYears, otherYears;

    /// <summary>A harvest this far below the normal makes a province's year a dearth (HarvestFactor).</summary>
    const double Dearth = 0.85;

    /// <summary>Each province's harvest factor at the last count: the harvest that fed the year now closing (eaten from autumn to the next harvest), so its loans and sales are set against it.</summary>
    double[]? fedBy;

    public override void Year(Simulation sim)
    {
        if (!sim.WealthOn) return;
        years++;
        int n = sim.Map.Count;
        double coin = 0, wealth = 0, peasantPeople = 0, peasantsInDebt = 0, debt = 0, debtorIncome = 0;
        double ruralW = 0, ruralP = 0, urbanW = 0, urbanP = 0;
        var towns = new HashSet<int>(sim.State.Money!.Markets.Select(m => m.Town));
        for (int p = 0; p < n; p++)
        {
            fedBy ??= Enumerable.Repeat(1.0, n).ToArray();
            bool dearth = fedBy[p] < Dearth;
            fedBy[p] = sim.State.Provinces[p].HarvestFactor;
            if (sim.Map.Provinces[p].Sea || sim.State.Provinces[p].Pops.Count == 0) continue;
            double pc = 0, pp = 0, bc = 0, bp = 0;
            for (int b = 0; b < Sim.State.WealthState.Bands; b++)
            {
                var (c, g, l) = sim.BandWealth(p, b);
                double people = sim.BandPeople(p, b), d = sim.BandDebt(p, b);
                coin += c;
                wealth += c + g + l;
                if (b < 3) { pc += c; pp += people; ruralW += c + g + l; ruralP += people; peasantPeople += people; if (d > 1e-9) peasantsInDebt += people; }
                else if (b < 6) { bc += c; bp += people; urbanW += c + g + l; urbanP += people; }
                if (d > 1e-9) { debt += d; debtorIncome += 12 * sim.BandGross(p, b); }
            }
            if (towns.Contains(p) && pp > 0 && bp > 0 && bc > 0) { peasantBurgherSum += pc / pp / (bc / bp); peasantBurgherN++; }
            // Last year's loans and land sales (the year just closed), by whether the harvest that fed it was a dearth.
            double loans = sim.WealthCount(p, Sim.WealthCounter.LoansMade, lastYear: true);
            double land = sim.WealthCount(p, Sim.WealthCounter.LandShareSold, lastYear: true);
            landAll += land;
            if (dearth) { loansDearth += loans; landDearth += land; dearthYears++; }
            else { loansOther += loans; landOther += land; otherYears++; }
        }
        if (wealth > 0) coinShareSum += coin / wealth;
        if (ruralP > 0 && urbanP > 0 && urbanW > 0) { ruralUrbanSum += ruralW / ruralP / (urbanW / urbanP); ruralUrbanN++; }
        if (peasantPeople > 0) inDebtSum += peasantsInDebt / peasantPeople;
        if (debtorIncome > 0) { debtIncomeSum += debt / debtorIncome; debtIncomeN++; }
        var lg = sim.State.Money!.Ledger!;
        double all = 0;
        foreach (var a in new[] { lg.Crown, lg.Lord, lg.Market, lg.Lender, lg.Pops ?? Array.Empty<double>(), lg.Plate ?? Array.Empty<double>() }) all += a.Sum();
        all += lg.Companies.Sum(c => c.Silver + c.Gold);
        if (all > 0) { lordsSum += lg.Lord.Sum() / all; plateSum += (lg.Plate?.Sum() ?? 0) / all; }
        Point("wealth.coin_share", sim.Date.Year - 1, wealth > 0 ? coin / wealth : 0);
        Point("wealth.lords_metal_share", sim.Date.Year - 1, all > 0 ? lg.Lord.Sum() / all : 0);
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        if (!sim.WealthOn || years == 0)
        {
            foreach (var id in Ids) r.NotMeasured(id, "wealth W1 is off (wealth_bands) or the run is under a year");
            return;
        }
        r.Set("wealth.coin_share", coinShareSum / years, "the bands' coin against their coin, grain and land, yearly mean");
        r.Set("wealth.peasant_vs_burgher_coin", peasantBurgherN > 0 ? peasantBurgherSum / peasantBurgherN : null, $"market towns, province-years {peasantBurgherN}");
        r.Set("wealth.rural_urban", ruralUrbanN > 0 ? ruralUrbanSum / ruralUrbanN : null, "peasants' wealth a head against burghers', yearly mean");
        r.Set("wealth.peasants_in_debt", inDebtSum / years, "share of the peasants in a band that owes, yearly mean");
        double ld = dearthYears > 0 ? loansDearth / dearthYears : 0, lo = otherYears > 0 ? loansOther / otherYears : 0;
        r.Set("wealth.loans_dearth", lo > 0 ? ld / lo : null, $"village loans a province-year: {ld:F3} in {dearthYears} dearth years, {lo:F3} in {otherYears} others");
        double sd = dearthYears > 0 ? landDearth / dearthYears : 0, so = otherYears > 0 ? landOther / otherYears : 0;
        r.Set("wealth.land_sold_dearth", so > 0 ? sd / so : null, $"peasant land sold a province-year: {sd:F5} after a dearth, {so:F5} otherwise");
        r.Set("wealth.land_sold_any", landAll, $"{years} years: provinces' worth of peasant land sold or surrendered");
        r.Set("wealth.debt_to_income", debtIncomeN > 0 ? debtIncomeSum / debtIncomeN : null, "the bands' debts against a year of the debtors' gross income, yearly mean");
        r.Set("wealth.lords_metal_share", lordsSum / years, "lords' chests against all metal in the ledger, yearly mean");
        r.Set("wealth.plate_metal_share", plateSum / years, "lords' plate against all metal in the ledger, yearly mean");
        double inc = sim.LordFlowTotal(LordFlow.Income), spent = 0;
        foreach (int k in new[] { LordFlow.Household, LordFlow.Retinue, LordFlow.Upkeep, LordFlow.Alms, LordFlow.Show, LordFlow.Goldsmith, LordFlow.Bequests }) spent += sim.LordFlowTotal(k);
        r.Set("wealth.lords_income_spent", inc > 0 ? spent / inc : null, inc > 0
            ? $"of {inc:F0} income: " + string.Join(", ", Enumerable.Range(1, LordFlow.Count - 1).Select(k => $"{LordFlow.Names[k]} {sim.LordFlowTotal(k) / inc * 100:F1}%"))
            : "lords living to their estate is off");
    }
}
