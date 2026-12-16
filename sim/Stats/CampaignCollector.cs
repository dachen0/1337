namespace Sim.Stats;

/// <summary>
/// Campaigning (docs/design/campaigning.md, docs/research/campaigning.md), the same measures as the CLI's
/// <c>run --campaign</c> and <c>campaign-probe</c>: monthly loss rates of armies by situation (at home or abroad,
/// at peace or at war), in hostile land in summer and winter, above supply and in sieges, from the simulation's own
/// <c>Simulation.Attrition</c>; men lost to attrition against men lost in battle, from
/// <see cref="Simulation.CampaignStats"/>; field armies (men outside their own land) against the population of countries
/// at war; how much of the land is devastated and how long a devastated province takes to recover.
/// </summary>
public sealed class CampaignCollector : StatsCollector
{
    static readonly string[] Situations = { "own_peace", "own_war", "abroad_peace", "abroad_war" };
    readonly double[] sitMen = new double[4], sitLoss = new double[4], sitHunger = new double[4];
    double summerMen, summerLoss, winterMen, winterLoss, hungryMen, hungryLoss, siegeMen, siegeLoss;
    double coldSummerMen, coldSummerLoss, coldWinterMen, coldWinterLoss;
    readonly List<double> siegeRates = new();
    double fieldMen, warPop;
    readonly List<double> fieldShares = new();
    double[] popBy = Array.Empty<double>(), fieldBy = Array.Empty<double>();
    double devSum, devastatedSum;
    int months, landCount;
    // Recovery: the month a province's devastation was last at 0.5 or more (-1 when not devastated).
    int[] highMonth = Array.Empty<int>();
    readonly List<double> recoveries = new();
    double dead0, deserted0, battle0, disease0, exposure0, hunger0, desertion0, plunder0;
    int startDay;

    public override void Start(Simulation sim)
    {
        startDay = sim.State.Day;
        var s = sim.CampaignStats;
        dead0 = s.AttritionDead; deserted0 = s.AttritionDeserted; battle0 = s.BattleLosses;
        disease0 = s.Disease; exposure0 = s.Exposure; hunger0 = s.Hunger; desertion0 = s.Desertion; plunder0 = s.Plunder;
        highMonth = new int[sim.Map.Count];
        Array.Fill(highMonth, -1);
        for (int p = 0; p < sim.Map.Count; p++) if (!sim.Map.Provinces[p].Sea) landCount++;
    }

    public override void Month(Simulation sim)
    {
        months++;
        var st = sim.State;
        int month = sim.Date.Month;
        int nc = st.Countries.Count;
        if (popBy.Length != nc) { popBy = new double[nc]; fieldBy = new double[nc]; }
        Array.Clear(popBy);
        Array.Clear(fieldBy);

        double dev = 0;
        int devastated = 0;
        for (int p = 0; p < st.Provinces.Length; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            var ps = st.Provinces[p];
            if (ps.Owner >= 0 && ps.Owner < nc) foreach (var g in ps.Pops) popBy[ps.Owner] += g.Size * 1000;
            double d = ps.Devastation;
            dev += d;
            if (d >= 0.3) devastated++;
            if (d >= 0.5) highMonth[p] = months;
            else if (d < 0.05 && highMonth[p] >= 0)
            {
                recoveries.Add((months - highMonth[p]) / 12.0);
                highMonth[p] = -1;
            }
        }
        devSum += dev / Math.Max(1, landCount);
        devastatedSum += (double)devastated / Math.Max(1, landCount);
        Point("campaign.devastated_share", sim.Date.Year, (double)devastated / Math.Max(1, landCount));

        foreach (var a in st.Armies)
        {
            if (a.Removed || a.Men <= 0 || a.Owner < 0 || a.Owner >= nc) continue;
            var r = sim.Attrition(a);
            double men = a.Men;
            bool home = sim.SuppliesAsFriend(a.Location, a.Owner);
            bool war = sim.AtWarAny(a.Owner);
            int k = (home ? 0 : 2) + (war ? 1 : 0);
            sitMen[k] += men; sitLoss[k] += men * r.Total; sitHunger[k] += men * r.Hunger;
            if (!home && war) fieldBy[a.Owner] += men;
            var ps = st.Provinces[a.Location];
            bool siege = ps.SiegeBy == a.Owner && a.Path.Count == 0;
            if (siege)
            {
                if (men >= 1000) siegeRates.Add(r.Total);
                siegeMen += men; siegeLoss += men * r.Total;
                continue;
            }
            if (!sim.IsHostileTo(a.Owner, a.Location)) continue;
            if (r.Hunger > 0) { hungryMen += men; hungryLoss += men * r.Total; }
            // Seasons turn round south of the map's equator.
            int m = sim.Latitude(a.Location) < 0 ? (month + 5) % 12 + 1 : month;
            double fed = r.Total - r.Hunger;
            // The winter target comes from campaigns in northern Europe: the ratio compares only lands with a real
            // winter (a month hard enough to stop a campaign), or a warm map would hide the effect. Any army of a
            // thousand men counts: exposure depends little on an army's size.
            if (men >= 1000 && sim.WinterMonths(a.Location) >= 1)
            {
                if (m is 6 or 7 or 8) { coldSummerMen += men; coldSummerLoss += men * fed; }
                else if (sim.WinterSeverity(a.Location, month) >= 0.35) { coldWinterMen += men; coldWinterLoss += men * fed; }
            }
            if (men < 5000 || men > 20000) continue;
            if (m is 6 or 7 or 8) { summerMen += men; summerLoss += men * fed; }
            else if (m is 12 or 1 or 2) { winterMen += men; winterLoss += men * fed; }
        }
        foreach (var c in st.Countries)
        {
            if (!c.Alive || !sim.AtWarAny(c.Id) || popBy[c.Id] <= 0) continue;
            fieldMen += fieldBy[c.Id];
            warPop += popBy[c.Id];
            fieldShares.Add(fieldBy[c.Id] / popBy[c.Id]);
        }
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        if (months == 0) return;
        r.Set("campaign.attrition_summer_hostile", summerMen > 0 ? summerLoss / summerMen : null,
            $"armies of 5,000–20,000 men in hostile land, June–August, not besieging, losses other than hunger; {summerMen / 1000:F0}k man-months");
        r.Set("campaign.attrition_winter_hostile", winterMen > 0 ? winterLoss / winterMen : null,
            $"the same in December–February; {winterMen / 1000:F0}k man-months");
        r.Set("campaign.winter_to_summer",
            coldSummerMen > 0 && coldWinterMen > 0 && coldSummerLoss > 0 ? coldWinterLoss / coldWinterMen / (coldSummerLoss / coldSummerMen) : null,
            $"lands with a hard winter month only: hard months against June–August; {coldWinterMen / 1000:F0}k and {coldSummerMen / 1000:F0}k man-months");
        r.Set("campaign.attrition_hungry", hungryMen > 0 ? hungryLoss / hungryMen : null, $"armies above supply in hostile land, all causes; {hungryMen / 1000:F0}k man-months");
        siegeRates.Sort();
        r.Set("campaign.siege_attrition", siegeRates.Count >= 10 ? siegeRates[Math.Min(siegeRates.Count - 1, (int)(0.9 * siegeRates.Count))] : null,
            $"90th percentile of {siegeRates.Count} monthly samples of besieging armies of 1,000+ men; men-weighted mean {(siegeMen > 0 ? siegeLoss / siegeMen : 0):P1}");
        for (int k = 0; k < 4; k++)
            r.Set($"campaign.loss_rate.{Situations[k]}", sitMen[k] > 0 ? sitLoss[k] / sitMen[k] : null,
                $"monthly losses, men-weighted; hunger {(sitMen[k] > 0 ? sitHunger[k] / sitMen[k] : 0):P1}; {sitMen[k] / months / 1000:F0}k men on average");

        fieldShares.Sort();
        r.Set("campaign.field_army_share", Ratio(fieldMen, warPop),
            $"men outside their own land / people, countries at war (monthly); median country {(fieldShares.Count > 0 ? fieldShares[fieldShares.Count / 2] : 0):P2}, " +
            $"90th percentile {(fieldShares.Count > 0 ? fieldShares[(int)(0.9 * fieldShares.Count)] : 0):P2}");
        r.Set("campaign.devastation_mean", devSum / months, "mean devastation of land provinces, monthly samples");
        r.Set("campaign.devastated_share", devastatedSum / months, "share of land provinces at devastation 0.3 or more, monthly samples");
        int unfinished = highMonth.Count(m => m >= 0);
        recoveries.Sort();
        r.Set("campaign.devastation_recovery_years", recoveries.Count >= 5 ? recoveries.Average() : null,
            $"from the last month at devastation 0.5+ to below 0.05 (output within 4%): {recoveries.Count} recoveries, median " +
            $"{(recoveries.Count > 0 ? recoveries[recoveries.Count / 2] : 0):F1} years; {unfinished} province(s) not recovered at the end");

        var s = sim.CampaignStats;
        double dead = s.AttritionDead - dead0, deserted = s.AttritionDeserted - deserted0, battle = s.BattleLosses - battle0;
        double attrition = dead + deserted;
        r.Set("campaign.attrition_dead_to_battle", battle > 0 ? dead / battle : null,
            $"{dead / 1000:F0}k died of disease, exposure and hunger, {deserted / 1000:F0}k went home, {battle / 1000:F0}k lost in battle");
        r.Set("campaign.deserted_share", Ratio(deserted, attrition), "share of attrition losses who went home (stragglers) rather than died");
        double causes = (s.Disease - disease0) + (s.Exposure - exposure0) + (s.Hunger - hunger0) + (s.Desertion - desertion0);
        r.Set("campaign.loss_cause.disease", Ratio(s.Disease - disease0, causes), "share of attrition losses");
        r.Set("campaign.loss_cause.exposure", Ratio(s.Exposure - exposure0, causes), "share of attrition losses");
        r.Set("campaign.loss_cause.hunger", Ratio(s.Hunger - hunger0, causes), "share of attrition losses");
        r.Set("campaign.loss_cause.desertion", Ratio(s.Desertion - desertion0, causes), "share of attrition losses");
        double years = (sim.State.Day - startDay) / 365.0;
        r.Set("campaign.plunder_per_year", years > 0 ? (s.Plunder - plunder0) / years : null, "gold taken by raiders a year, all countries");
    }
}
