namespace Sim.Stats;

/// <summary>
/// Output per head, sector shares, workers outside farming, urban and landowner shares of the population, the
/// crown's revenue as a share of its realm's output (in peace and in war), treasuries against revenue, buildings.
/// A full pass over the provinces every <see cref="StatsSettings.EconomySampleMonths"/> months (it costs about as
/// much as the simulation's own monthly economy, so not every month).
/// </summary>
public sealed class EconomyCollector : StatsCollector
{
    int months;
    int samples;
    double outputSum, popSum, workersSum, nonFarmWorkersSum, unemployedSum, urbanSum, landownerSum;
    bool urbanRecord;
    // Sectors by index (0 = unclassified); job name → sector index, filled as jobs are met.
    readonly List<string> sectors = new() { "unclassified" };
    readonly Dictionary<string, int> sectorOfJob = new(StringComparer.Ordinal);
    double[] sectorOutput = new double[1];
    int landSector, farmSector;
    readonly SortedSet<string> unclassifiedJobs = new(StringComparer.Ordinal);
    // Crown revenue and the output of the realm it comes from, summed over country-samples at peace and at war.
    double peaceIncome, peaceOutput, warIncome, warOutput;
    int peaceSamples, warSamples;
    double treasurySum, revenueYearSum;
    int debtCountries, countrySamples;
    // The deepest debt of one crown, in years of its own revenue, and whose and when.
    double worstDebt;
    string worstDebtNote = "no crown was in debt at a sample";
    double affordableSum;
    int affordableSamples;
    double[] countryOutput = Array.Empty<double>();
    int startBuildings, landProvinces;
    readonly SortedDictionary<string, int> buildingsEnd = new(StringComparer.Ordinal);
    bool[] urban = Array.Empty<bool>(), landowner = Array.Empty<bool>();

    public override void Start(Simulation sim)
    {
        var s = Ctx.Settings;
        landSector = SectorIndex(s.LandSector);
        farmSector = SectorIndex(s.FarmSector);
        int nc = sim.Data.PopClasses.Count;
        urban = new bool[nc];
        landowner = new bool[nc];
        for (int c = 0; c < nc; c++)
        {
            urban[c] = s.UrbanClasses.Contains(sim.Data.PopClasses[c].Id);
            landowner[c] = s.LandownerClasses.Contains(sim.Data.PopClasses[c].Id);
        }
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            landProvinces++;
            startBuildings += sim.State.Provinces[p].Buildings.Count;
        }
        Sample(sim);
    }

    public override void Month(Simulation sim)
    {
        // Sample at the end of each period (from a 1 January start: 1 December; 1 June and 1 December for 6), not on
        // 1 January: the yearly population update runs after the monthly economy and invalidates every province's
        // jobs cache, so a sample then would pay for rebuilding all of them.
        months++;
        int n = Math.Max(1, Ctx.Settings.EconomySampleMonths);
        if (months % n == n - 1) Sample(sim);
    }

    public override void Year(Simulation sim)
    {
        // Yearly series from the latest sample (1 December), labelled with the new year.
        int year = sim.Date.Year;
        foreach (var (id, v) in lastSeries) Point(id, year, v);
    }

    void Sample(Simulation sim)
    {
        var st = sim.State;
        var s = Ctx.Settings;
        if (countryOutput.Length != st.Countries.Count) countryOutput = new double[st.Countries.Count];
        Array.Clear(countryOutput);
        double output = 0, pop = 0, workers = 0, nonFarm = 0, unemployed = 0, urbanPop = 0, landownerPop = 0;
        int buildings = 0;
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            var ps = st.Provinces[p];
            buildings += ps.Buildings.Count;
            if (ps.Pops.Count == 0) continue;
            bool record = urbanRecord = sim.UrbanOn; // towns (Urban.cs): the town record's people, not the urban classes
            foreach (var g in ps.Pops)
            {
                pop += g.Size;
                if (!record && urban[g.Class]) urbanPop += g.Size;
                if (landowner[g.Class]) landownerPop += g.Size;
            }
            if (record) urbanPop += sim.UrbanPeople(p);
            double o = sim.ProvinceOutput(p);
            output += o;
            if (ps.Owner >= 0 && ps.Owner < countryOutput.Length) countryOutput[ps.Owner] += o;

            var j = sim.Jobs(p);
            unemployed += j.TotalUnemployed;
            var slotOut = sim.SlotOutput(p, j);
            double raw = 0;
            foreach (var v in slotOut) raw += v;
            double scale = raw > 0 ? o / raw : 0; // production efficiency applies to the whole province
            for (int k = 0; k < j.Slots.Length; k++)
            {
                int sector = SectorOf(j.Slots[k]);
                sectorOutput[sector] += slotOut[k] * scale;
                double filled = k < j.Filled.Length ? j.Filled[k] : 0;
                workers += filled;
                if (sector != farmSector) nonFarm += filled;
            }
        }
        samples++;
        outputSum += output;
        popSum += pop;
        workersSum += workers;
        nonFarmWorkersSum += nonFarm;
        unemployedSum += unemployed;
        urbanSum += urbanPop;
        landownerSum += landownerPop;

        // The research's war budget check: men a year's crown revenue keeps in the field for a year, at the
        // simulation's own upkeep per man (ArmyUpkeep, with its modifiers), per 1,000 people.
        double upkeep = 0, men = 0;
        foreach (var c in st.Countries) if (c.Alive) upkeep += sim.ArmyUpkeep(c.Id);
        foreach (var a in st.Armies) if (!sim.ArmiesOn || sim.ArmyPay(a) > 0) men += a.Men; // armies by source: men the crown pays (not lords' unpaid service)
        double income = 0;
        foreach (var c in st.Countries)
        {
            if (!c.Alive) continue;
            income += c.LastIncome;
            countrySamples++;
            double owed = sim.TotalDebt(c.Id);
            if (owed > sim.D.MinLoan)
            {
                debtCountries++;
                double years = owed / Math.Max(1, 12 * sim.CreditRevenue(c.Id));
                if (years > worstDebt)
                {
                    worstDebt = years;
                    worstDebtNote = $"{sim.CountryName(c.Id)} in {sim.Date.Year}: {owed:F0} gold owed against {12 * sim.CreditRevenue(c.Id):F0} a year of revenue";
                }
            }
            double co = countryOutput[c.Id];
            if (co <= 0) continue;
            if (sim.AtWarAny(c.Id)) { warIncome += c.LastIncome; warOutput += co; warSamples++; }
            else { peaceIncome += c.LastIncome; peaceOutput += co; peaceSamples++; }
            treasurySum += c.Treasury;
            revenueYearSum += 12 * c.LastIncome;
        }

        if (upkeep > 0 && men > 0 && pop > 0)
        {
            affordableSum += income / (upkeep / men) / (pop * 1000) * 1000;
            affordableSamples++;
        }

        double treasury = 0;
        foreach (var c in st.Countries) if (c.Alive) treasury += c.Treasury;
        lastSeries["econ.output_per_head"] = PerHead(sim, output, pop);
        lastSeries["econ.output_total"] = output;
        lastSeries["econ.crown_revenue"] = income;
        lastSeries["econ.pop_millions"] = pop / 1000;
        lastSeries["econ.crown_share"] = Ratio(income, output);
        lastSeries["econ.treasury_years"] = Ratio(treasury, 12 * income);
        lastSeries["econ.buildings_per_province"] = Ratio(buildings, landProvinces);
        lastSeries["econ.nonfarm_workers"] = Ratio(nonFarm, workers);
        lastSeries["econ.unemployment"] = Ratio(unemployed, pop);
        if (months == 0) Year(sim); // the start
    }

    readonly SortedDictionary<string, double> lastSeries = new(StringComparer.Ordinal);

    static double PerHead(Simulation sim, double outputPerMonth, double popThousands) =>
        popThousands > 0 ? outputPerMonth * 12 * sim.D.PoundsPerGold / (popThousands * 1000) : double.NaN;

    int SectorIndex(string sector)
    {
        int i = sectors.IndexOf(sector);
        if (i >= 0) return i;
        sectors.Add(sector);
        Array.Resize(ref sectorOutput, sectors.Count);
        return sectors.Count - 1;
    }

    int SectorOf(in JobSlot slot)
    {
        if (slot.Origin == JobOrigin.Land) return landSector;
        if (sectorOfJob.TryGetValue(slot.Source, out int i)) return i;
        var s = Ctx.Settings;
        if (s.JobSectors.TryGetValue(slot.Source, out var sec) || s.JobSectors.TryGetValue(slot.OriginId, out sec)) i = SectorIndex(sec);
        else { i = 0; unclassifiedJobs.Add(slot.Source); }
        sectorOfJob[slot.Source] = i;
        return i;
    }

    public override void Finish(Simulation sim, StatsResult result)
    {
        result.Set("econ.output_per_head", PerHead(sim, outputSum / Math.Max(1, samples), popSum / Math.Max(1, samples)),
            $"{samples} samples, every {Ctx.Settings.EconomySampleMonths} months");
        double total = 0;
        foreach (var v in sectorOutput) total += v;
        foreach (var sector in new[] { "agriculture", "industry", "services", "unclassified" })
            result.Set($"econ.sector.{sector}", total > 0 && sectors.IndexOf(sector) is int k and >= 0 ? sectorOutput[k] / total : total > 0 ? 0 : null);
        for (int k = 0; k < sectors.Count; k++)
            if (sectors[k] is not ("agriculture" or "industry" or "services" or "unclassified"))
                result.Set($"econ.sector.{sectors[k]}", total > 0 ? sectorOutput[k] / total : null);
        if (unclassifiedJobs.Count > 0)
            result.Metrics["econ.sector.unclassified"].Note = "jobs without a sector in settings.job_sectors: " + string.Join(", ", unclassifiedJobs);
        result.Set("econ.nonfarm_workers", Ratio(nonFarmWorkersSum, workersSum));
        result.Set("econ.unemployment", Ratio(unemployedSum, popSum));
        result.Set("econ.urban_share", Ratio(urbanSum, popSum), urbanRecord ? "the town record's people (towns_enabled)" : "classes: " + string.Join(", ", Ctx.Settings.UrbanClasses));
        result.Set("econ.landowner_share", Ratio(landownerSum, popSum), "classes: " + string.Join(", ", Ctx.Settings.LandownerClasses));
        result.Set("econ.crown_share_peace", Ratio(peaceIncome, peaceOutput), $"{peaceSamples} country-samples at peace");
        if (warSamples > 0) result.Set("econ.crown_share_war", Ratio(warIncome, warOutput), $"{warSamples} country-samples at war");
        else result.Set("econ.crown_share_war", null, "no country was at war when sampled");
        result.Set("econ.treasury_years", Ratio(treasurySum, revenueYearSum), "sum of treasuries / sum of yearly crown revenue, mean of samples");
        result.Set("econ.men_affordable_per_1000", affordableSamples > 0 ? affordableSum / affordableSamples : null,
            "all crowns' monthly revenue / upkeep of a man for a month (ArmyUpkeep / men), per 1,000 people");
        result.Set("econ.debt_share", Ratio(debtCountries, countrySamples), "share of country-samples with a negative treasury");
        result.Set("econ.worst_debt_years", worstDebt, worstDebtNote);

        int buildings = 0;
        buildingsEnd.Clear();
        for (int p = 0; p < sim.Map.Count; p++)
        {
            if (sim.Map.Provinces[p].Sea) continue;
            foreach (var b in sim.State.Provinces[p].Buildings)
            {
                buildings++;
                buildingsEnd[b] = buildingsEnd.GetValueOrDefault(b) + 1;
            }
        }
        result.Set("econ.buildings_per_province", Ratio(buildings, landProvinces), $"{startBuildings} at the start, {buildings} at the end");
        foreach (var (b, n) in buildingsEnd)
            result.Set($"econ.buildings.{b}", Ratio(n, landProvinces), "share of land provinces with one at the end");
    }
}
