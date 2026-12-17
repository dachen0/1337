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

    /// <summary>Wealth W3 part 1 (wealth_merchants): the merchants' share of the bands' income and the firms' deposits against their capital.</summary>
    static readonly string[] MerchantIds = { "wealth.merchants_income_share", "wealth.deposits_to_capital", "wealth.guild_masters_share" };
    double guildSum;
    int guildYears;
    double merchantsSum, depositsSum;
    int merchantYears, depositYears;

    int years;
    double coinShareSum, ruralUrbanSum, inDebtSum, debtIncomeSum, lordsSum, plateSum;
    int ruralUrbanN, debtIncomeN;
    /// <summary>Peasants' coin a head against burghers' by market-town year (infinite where the burghers hold none): the
    /// median is read, since a town whose burghers hold almost nothing makes the mean any size.</summary>
    readonly List<double> peasantBurgher = new();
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
        double coin = 0, wealth = 0, peasantPeople = 0, peasantsInDebt = 0, debt = 0, debtorIncome = 0, grossAll = 0, grossMerchants = 0;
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
                if (sim.MerchantsOn) { double gr = Math.Max(0, sim.BandGross(p, b)); grossAll += gr; if (b == 5) grossMerchants += gr; }
                var (c, g, l) = sim.BandWealth(p, b);
                double people = sim.BandPeople(p, b), d = sim.BandDebt(p, b);
                coin += c;
                wealth += c + g + l;
                if (b < 3) { pc += c; pp += people; ruralW += c + g + l; ruralP += people; peasantPeople += people; if (d > 1e-9) peasantsInDebt += people; }
                else if (b < 6) { bc += c; bp += people; urbanW += c + g + l; urbanP += people; }
                if (d > 1e-9) { debt += d; debtorIncome += 12 * sim.BandGross(p, b); }
            }
            if (towns.Contains(p) && pp > 0 && bp > 0 && pc + bc > 0) peasantBurgher.Add(bc > 0 ? pc / pp / (bc / bp) : double.PositiveInfinity);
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
        if (sim.MerchantsOn && grossAll > 0)
        {
            // The named firms' share of the margin is the merchants' income as well (WealthFirms.cs).
            double firms = sim.FirmsMarginMonth();
            merchantsSum += (grossMerchants + firms) / (grossAll + firms);
            merchantYears++;
            double cap = 0, dep = 0;
            for (int i = 0; i < sim.FirmCount; i++) { cap += sim.FirmAt(i)!.Capital; dep += sim.FirmDeposits(i); }
            if (cap > 0) { depositsSum += dep / cap; depositYears++; }
        }
        if (sim.GuildsOn && sim.GuildMasters() is { All: > 0 } gm) { guildSum += gm.Guild / gm.All; guildYears++; }
        var lg = sim.State.Money!.Ledger!;
        double all = 0;
        foreach (var a in new[] { lg.Crown, lg.Lord, lg.Market, lg.Lender, lg.Pops ?? Array.Empty<double>(), lg.Plate ?? Array.Empty<double>(), lg.Firm ?? Array.Empty<double>(), lg.Guild ?? Array.Empty<double>() }) all += a.Sum();
        all += lg.Companies.Sum(c => c.Silver + c.Gold);
        if (all > 0) { lordsSum += lg.Lord.Sum() / all; plateSum += (lg.Plate?.Sum() ?? 0) / all; }
        Point("wealth.coin_share", sim.Date.Year - 1, wealth > 0 ? coin / wealth : 0);
        Point("wealth.lords_metal_share", sim.Date.Year - 1, all > 0 ? lg.Lord.Sum() / all : 0);
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        if (!sim.WealthOn || years == 0)
        {
            foreach (var id in Ids.Concat(MerchantIds)) r.NotMeasured(id, "wealth W1 is off (wealth_bands) or the run is under a year");
            return;
        }
        if (merchantYears > 0) r.Set("wealth.merchants_income_share", merchantsSum / merchantYears, "the merchants' band's gross and the firms' margin against all the bands' gross and the firms', yearly mean");
        else r.NotMeasured("wealth.merchants_income_share", "wealth W3 part 1 is off (wealth_merchants)");
        if (guildYears > 0) r.Set("wealth.guild_masters_share", guildSum / guildYears, "masters in guild towns against masters in all market towns, yearly mean");
        else r.NotMeasured("wealth.guild_masters_share", "wealth W3 part 2 is off (wealth_guilds)");
        if (depositYears > 0) r.Set("wealth.deposits_to_capital", depositsSum / depositYears, "the named firms' deposits against their capital, yearly mean");
        else r.NotMeasured("wealth.deposits_to_capital", sim.MerchantsOn ? "no named firm in this world" : "wealth W3 part 1 is off (wealth_merchants)");
        r.Set("wealth.coin_share", coinShareSum / years, "the bands' coin against their coin, grain and land, yearly mean");
        if (peasantBurgher.Count > 0)
        {
            var sorted = peasantBurgher.OrderBy(x => x).ToList();
            int n = sorted.Count;
            double median = n % 2 == 1 ? sorted[n / 2] : (sorted[n / 2 - 1] + sorted[n / 2]) / 2;
            r.Set("wealth.peasant_vs_burgher_coin", double.IsFinite(median) ? median : null,
                $"median of {n} market-town years; {sorted.Count(x => x > 1) / (double)n:P1} above 1, {sorted.Count(double.IsInfinity) / (double)n:P1} with burghers holding no coin");
        }
        else r.Set("wealth.peasant_vs_burgher_coin", null, "no market-town years");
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
        double inc = sim.LordFlowTotal(LordFlow.Income);
        r.Set("wealth.lords_income_spent", inc > 0 ? 1 - sim.LordFlowTotal(LordFlow.Saved) / inc : null, inc > 0
            ? $"realised: 1 - saved/income; of {inc:F0} income, planned: " + string.Join(", ", Enumerable.Range(1, LordFlow.Count - 1).Select(k => $"{LordFlow.Names[k]} {sim.LordFlowTotal(k) / inc * 100:F1}%"))
            : "lords living to their estate is off");
    }
}
