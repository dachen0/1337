using System.Text;
using Sim;
using Sim.State;

/// <summary>Headless calibration numbers for campaigning (docs/design/campaigning.md).</summary>
sealed class CampaignReport
{
    readonly Simulation sim;
    double lastDead, lastDeserted, lastBattle, lastPlunder, lastDisease, lastExposure, lastHunger, lastDesertion;
    int samples;
    double sumAllShare, sumFieldShare, sumLargestShare, sumDev, sumDevastated, maxDev;
    int fieldSamples;
    readonly List<double> fieldShares = new();

    public CampaignReport(Simulation sim) { this.sim = sim; }

    /// <summary>Monthly sample of army sizes against population and of devastation.</summary>
    public void Sample()
    {
        var st = sim.State;
        double pop = 0;
        foreach (var ps in st.Provinces) foreach (var g in ps.Pops) pop += g.Size;
        double men = st.Armies.Sum(a => a.Men);
        sumAllShare += men / Math.Max(1, pop * 1000);
        foreach (var c in st.Countries)
        {
            if (!c.Alive || !sim.AtWarAny(c.Id)) continue;
            double cpop = sim.ProvincesOf(c.Id).Sum(p => sim.TotalPop(p)) * 1000;
            if (cpop <= 0) continue;
            // Field army: men standing outside the country's own controlled land, i.e. on campaign.
            double field = 0, largest = 0;
            foreach (var a in sim.ArmiesOf(c.Id))
            {
                if (!sim.SuppliesAsFriend(a.Location, c.Id)) field += a.Men;
                largest = Math.Max(largest, a.Men);
            }
            sumFieldShare += field / cpop;
            sumLargestShare += largest / cpop;
            fieldShares.Add(field / cpop);
            fieldSamples++;
        }
        double dev = 0; int land = 0, devastated = 0;
        for (int p = 0; p < st.Provinces.Length; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            land++;
            double d = st.Provinces[p].Devastation;
            dev += d;
            if (d >= 0.3) devastated++;
            maxDev = Math.Max(maxDev, d);
        }
        sumDev += dev / Math.Max(1, land);
        foreach (var a in st.Armies)
        {
            var r = sim.Attrition(a);
            int k = (sim.SuppliesAsFriend(a.Location, a.Owner) ? 0 : 2) + (sim.AtWarAny(a.Owner) ? 1 : 0);
            bySituation[k, 0] += a.Men;
            bySituation[k, 1] += a.Men * r.Total;
            bySituation[k, 2] += a.Men * r.Hunger;
            if (sim.Supply(a).Ratio > 1) bySituation[k, 3] += a.Men;
            if (k != 3) continue;
            int season = ((sim.Date.Month + (sim.Latitude(a.Location) < 0 ? 6 : 0)) % 12) / 3; // 0 Dec-Feb (north) .. 3 Sep-Nov
            for (int run = 0; run < 2; run++)
            {
                var t = run == 0 ? bySeason : bySeasonRun;
                t[season, 0] += a.Men; t[season, 1] += a.Men * r.Total; t[season, 2] += a.Men * r.Exposure; t[season, 3] += a.Men * r.Disease;
            }
        }
        sumDevastated += devastated;
        samples++;
    }

    /// <summary>Men-months, losses, hunger losses and men above supply, by home/away and peace/war.</summary>
    readonly double[,] bySituation = new double[4, 4];
    /// <summary>Abroad at war, by the local season (winter, spring, summer, autumn): men-months, all losses, winter exposure, disease.</summary>
    readonly double[,] bySeason = new double[4, 4], bySeasonRun = new double[4, 4];

    static string Seasons(double[,] t)
    {
        string[] names = { "winter", "spring", "summer", "autumn" };
        var parts = new List<string>();
        for (int s = 0; s < 4; s++)
        {
            double mm = t[s, 0];
            if (mm < 1000) continue;
            parts.Add($"{names[s]} {t[s, 1] / mm * 100:F1}% (exposure {t[s, 2] / mm * 100:F1}%, disease {t[s, 3] / mm * 100:F1}%)");
        }
        return string.Join("; ", parts);
    }

    /// <summary>The whole run's monthly loss rates abroad at war by season.</summary>
    public void Summary() => Console.WriteLine("Campaign summary: monthly loss rate abroad at war by local season: " + Seasons(bySeasonRun));

    public void Report()
    {
        var s = sim.CampaignStats;
        double dead = s.AttritionDead - lastDead, deserted = s.AttritionDeserted - lastDeserted, battle = s.BattleLosses - lastBattle;
        double attr = dead + deserted;
        Console.WriteLine($"  campaign: attrition {attr / 1000:F0}k (dead {dead / 1000:F0}k, deserted {deserted / 1000:F0}k; " +
                          $"disease {(s.Disease - lastDisease) / 1000:F0}k, winter {(s.Exposure - lastExposure) / 1000:F0}k, " +
                          $"hunger {(s.Hunger - lastHunger) / 1000:F0}k, desertion {(s.Desertion - lastDesertion) / 1000:F0}k) " +
                          $"vs battle {battle / 1000:F0}k  => attrition/battle {attr / Math.Max(1, battle):F2}; plunder {s.Plunder - lastPlunder:F0}g");
        if (samples > 0)
        {
            fieldShares.Sort();
            string median = fieldShares.Count > 0 ? $"{fieldShares[fieldShares.Count / 2] * 100:F2}%" : "-";
            string p90 = fieldShares.Count > 0 ? $"{fieldShares[(int)(fieldShares.Count * 0.9)] * 100:F2}%" : "-";
            Console.WriteLine($"  campaign: all armies {sumAllShare / samples * 100:F2}% of pop; at war: field army mean " +
                              $"{(fieldSamples > 0 ? sumFieldShare / fieldSamples * 100 : 0):F2}% (median {median}, p90 {p90}), largest army " +
                              $"{(fieldSamples > 0 ? sumLargestShare / fieldSamples * 100 : 0):F2}% of the country's pop; devastation mean " +
                              $"{sumDev / samples:F3}, provinces >=0.3: {sumDevastated / samples:F0}, max {maxDev:F2}");
        }
        string[] names = { "own land, peace", "own land, war", "abroad, peace", "abroad, war" };
        var parts = new List<string>();
        for (int k = 0; k < 4; k++)
        {
            double mm = bySituation[k, 0];
            if (mm < 1000) continue;
            parts.Add($"{names[k]} {bySituation[k, 1] / mm * 100:F1}% (hunger {bySituation[k, 2] / mm * 100:F1}%, {bySituation[k, 3] / mm * 100:F0}% of men above supply)");
        }
        Console.WriteLine("  campaign: monthly loss rate by situation: " + string.Join("; ", parts));
        Console.WriteLine("  campaign: abroad at war by local season: " + Seasons(bySeason));
        Array.Clear(bySituation);
        Array.Clear(bySeason);
        lastDead = s.AttritionDead; lastDeserted = s.AttritionDeserted; lastBattle = s.BattleLosses; lastPlunder = s.Plunder;
        lastDisease = s.Disease; lastExposure = s.Exposure; lastHunger = s.Hunger; lastDesertion = s.Desertion;
        samples = 0; fieldSamples = 0; sumAllShare = sumFieldShare = sumLargestShare = sumDev = sumDevastated = maxDev = 0;
        fieldShares.Clear();
    }

    /// <summary>
    /// Monthly attrition of a 10,000-man army through the year in a median-population plains or farmland province
    /// near 45 degrees north, standing in someone else's land (foraging) and in its own (quartered).
    /// </summary>
    public static string Probe(Simulation sim)
    {
        var st = sim.State;
        int best = -1; double bestScore = double.MaxValue;
        var pops = new List<double>();
        for (int p = 0; p < st.Provinces.Length; p++) if (!sim.Map.Provinces[p].Sea) pops.Add(sim.TotalPop(p));
        pops.Sort();
        double median = pops[pops.Count / 2];
        for (int p = 0; p < st.Provinces.Length; p++)
        {
            var pd = sim.Map.Provinces[p];
            if (pd.Sea || pd.Coastal || (pd.Terrain != "plains" && pd.Terrain != "farmland")) continue;
            double score = Math.Abs(sim.Latitude(p) - 45) / 5 + Math.Abs(sim.TotalPop(p) - median) / median;
            if (score < bestScore) { bestScore = score; best = p; }
        }
        int owner = st.Provinces[best].Owner;
        int foreign = (owner + 1) % st.Countries.Count;
        foreach (var other in st.Armies.Where(a => a.Location == best).ToList()) sim.RemoveArmy(other);
        var sb = new StringBuilder();
        sb.AppendLine($"Probe province {sim.ProvinceName(best)}: {sim.TerrainOf(best).Name}, {sim.TotalPop(best):F1}k people " +
                      $"(median {median:F1}k), latitude {sim.Latitude(best):F0}, coldness {sim.Coldness(best):F2}");
        sb.AppendLine("A 10,000-man army in foreign land (monthly losses; 'fed' = within supply, '2x' = twice what the land feeds):");
        sb.AppendLine("month | food winter heat march | forage capacity | field fed   2x | siege 90d fed   2x | own land, quartered");
        int year = sim.Date.Year;
        double hunger2x = sim.D.AttritionHunger;
        for (int m = 1; m <= 12; m++)
        {
            st.Day = Date.Of(year, m, 15).Days;
            var a = new Army { Id = -1, Owner = foreign, Location = best, Regiments = 10, Men = 10000 };
            a.Morale = sim.MaxMorale(a);
            var r = sim.Attrition(a);
            var sup = sim.Supply(a);
            double fed = r.Total - r.Hunger;
            st.Provinces[best].SiegeBy = foreign;
            a.CampDays = 90;
            var siege = sim.Attrition(a);
            double siegeFed = siege.Total - siege.Hunger;
            st.Provinces[best].SiegeBy = -1;
            a.CampDays = 0;
            a.Owner = owner;
            var home = sim.Attrition(a);
            sb.AppendLine($"{Date.MonthNames[m - 1][..3]}   | {sim.SeasonFood(best):F2} {sim.SeasonWinter(best):F2}   {sim.SeasonHeat(best):F2} {sim.MarchSpeed(a):F2}  | " +
                          $"{sup.Capacity,8:F0} men    | {fed * 100,5:F1}% {(fed + hunger2x) * 100,5:F1}% | {siegeFed * 100,8:F1}% {(siegeFed + hunger2x) * 100,5:F1}% | " +
                          $"{(home.Total - home.Hunger) * 100,5:F1}%");
        }
        if (sim.Map.Geography != null)
        {
            // By climate class (land provinces): months a year with winter severity >= 0.35 (the AI stops campaigning),
            // the hardest month's winter, and the leanest and fullest month's food.
            var rows = new SortedDictionary<string, (int N, double Months, double MaxWinter, double Lean, double Full)>();
            var wint = new double[sim.Map.Count, 12];
            var food = new double[sim.Map.Count, 12];
            for (int m = 1; m <= 12; m++)
            {
                st.Day = Date.Of(year, m, 15).Days;
                for (int p = 0; p < sim.Map.Count; p++)
                    if (!sim.Map.Provinces[p].Sea) { wint[p, m - 1] = sim.SeasonWinter(p); food[p, m - 1] = sim.SeasonFood(p); }
            }
            for (int p = 0; p < sim.Map.Count; p++)
            {
                if (sim.Map.Provinces[p].Sea) continue;
                string key = sim.Irrigated(p) ? "irrigated" : sim.ClimateOf(p);
                double months = 0, maxW = 0, lean = double.MaxValue, full = 0;
                for (int m = 0; m < 12; m++)
                {
                    if (wint[p, m] >= 0.35) months++;
                    maxW = Math.Max(maxW, wint[p, m]);
                    lean = Math.Min(lean, food[p, m]);
                    full = Math.Max(full, food[p, m]);
                }
                var r = rows.GetValueOrDefault(key);
                rows[key] = (r.N + 1, r.Months + months, r.MaxWinter + maxW, r.Lean + lean, r.Full + full);
            }
            sb.AppendLine("By climate: winter months (severity >= 0.35), hardest winter, food in the leanest and fullest month:");
            foreach (var (k, r) in rows)
                sb.AppendLine($"  {k,-14} n={r.N,4}  winter {r.Months / r.N,4:F1} months, max {r.MaxWinter / r.N:F2}; food {r.Lean / r.N:F2}..{r.Full / r.N:F2}");
        }
        // Devastation: how a raided province recovers (output factor = 1 - devastation x output loss).
        double dev = 0.8;
        var line = new StringBuilder($"Devastation 0.80 after a raid -> output x{1 - dev * sim.D.DevastationOutputLoss:F2}; ");
        for (int month = 1; month <= 240 && dev > 0.02; month++)
        {
            dev = Math.Max(0, dev - dev * sim.D.DevastationRecovery - sim.D.DevastationRecoveryFlat);
            if (month % 12 == 0 && month <= 120) line.Append($"year {month / 12}: {dev:F2} (output x{1 - dev * sim.D.DevastationOutputLoss:F2})  ");
        }
        sb.AppendLine(line.ToString());
        return sb.ToString();
    }
}
