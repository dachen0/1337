using Sim.State;

namespace Sim.Stats;

/// <summary>
/// Demography of the characters (life table, child and maternal deaths, violence, sons), reigns (length, minors,
/// violent ends, regicide, new houses) and house extinction per 25 years, in the male line of the head and of the
/// whole house (the same measures as the CLI <c>run</c> command, from <see cref="DemographySummary"/>).
/// </summary>
public sealed class CharacterCollector : StatsCollector
{
    int startYear;
    List<int> housesAtWindowStart = new();
    List<(int House, int Head)> headsAtWindowStart = new();
    int windowHouses, windowHousesLost, windowHeads, windowHeadsFailed, windows;
    int livingStart;
    DemographyStats deaths0 = new();

    // Reigns: how many of each country's reigns have been seen ending.
    int[] reignsCounted = Array.Empty<int>();
    int reignsEnded, reignsEndedViolently, reignsDeposed, reignsDeposedByLords, reignsEndedUnknown;
    double rulerYears;

    public override void Start(Simulation sim)
    {
        startYear = sim.Date.Year;
        housesAtWindowStart = sim.HousesWithLivingMen();
        headsAtWindowStart = sim.HouseHeads();
        livingStart = Living(sim);
        var d = sim.State.Demography;
        deaths0 = new DemographyStats
        {
            ChildDeaths = d.ChildDeaths, AdultNaturalDeaths = d.AdultNaturalDeaths, ChildbirthDeaths = d.ChildbirthDeaths,
            BattleDeaths = d.BattleDeaths, ViolentDeaths = d.ViolentDeaths, Murders = d.Murders, EpidemicDeaths = d.EpidemicDeaths,
        };
        Point("char.living", startYear, livingStart);
        reignsCounted = new int[sim.State.Countries.Count];
        for (int c = 0; c < reignsCounted.Length; c++) reignsCounted[c] = CompletedPrefix(sim.State.Countries[c]);
    }

    static int Living(Simulation sim)
    {
        int n = 0;
        foreach (var c in sim.State.Characters) if (c.Alive) n++;
        return n;
    }

    /// <summary>Number of leading reigns that have ended (reigns end in order).</summary>
    static int CompletedPrefix(Country c)
    {
        int i = 0;
        while (i < c.Reigns.Count && c.Reigns[i].End >= 0) i++;
        return i;
    }

    public override void Month(Simulation sim)
    {
        var countries = sim.State.Countries;
        if (reignsCounted.Length < countries.Count) Array.Resize(ref reignsCounted, countries.Count);
        foreach (var c in countries)
        {
            if (c.Alive && c.Ruler >= 0) rulerYears += 1 / 12.0;
            for (int i = reignsCounted[c.Id]; i < c.Reigns.Count && c.Reigns[i].End >= 0; i++)
            {
                var reign = c.Reigns[i];
                reignsCounted[c.Id] = i + 1;
                // A rising's leader is not yet a ruler: his "reign" ends when the rising does (Succession.cs).
                if (reign.How == Simulation.HowRising) continue;
                reignsEnded++;
                // Within a month of the end the ruler is not yet pruned (pruning is yearly and keeps people with heirs).
                var ruler = sim.Ch(reign.Ruler);
                if (reign.Ended == ReignEnd.Deposed) { reignsEndedViolently++; if (c.Alive) reignsDeposedByLords++; else reignsDeposed++; }
                else if (ruler == null || ruler.Alive) reignsEndedUnknown++;
                else if (ruler.Cause is DeathCause.Battle or DeathCause.Violence or DeathCause.Murder) reignsEndedViolently++;
            }
        }
    }

    public override void Year(Simulation sim)
    {
        int year = sim.Date.Year;
        Point("char.living", year, Living(sim));
        if (year == startYear || (year - startYear) % 25 != 0) return;
        var now = sim.HousesWithLivingMen();
        // Lords' houses are followed only in part (RealmRecord.cs: cadets leave the record), so they would seem to die
        // out; their extinction is measured as realm.escheats_per_house_year instead.
        int lost = 0, houses = 0;
        foreach (int h in housesAtWindowStart)
        {
            if (sim.RecordTrimmed(h)) continue;
            houses++;
            if (now.BinarySearch(h) < 0) lost++;
        }
        int failed = 0, heads = 0;
        foreach (var (house, head) in headsAtWindowStart)
        {
            if (sim.RecordTrimmed(house)) continue;
            heads++;
            if (!sim.HeadedByLineOf(house, head)) failed++;
        }
        windows++;
        windowHouses += houses;
        windowHousesLost += lost;
        windowHeads += heads;
        windowHeadsFailed += failed;
        Point("char.house_extinct_25y", year, Ratio(lost, houses));
        Point("char.line_failed_25y", year, Ratio(failed, heads));
        housesAtWindowStart = now;
        headsAtWindowStart = sim.HouseHeads();
    }

    public override void Finish(Simulation sim, StatsResult r)
    {
        var d = sim.Demography();
        var s = d.S;
        r.Set("char.male_e0", d.MaleE0);
        r.Set("char.male_e20", d.MaleE20);
        r.Set("char.female_e0", d.FemaleE0);
        r.Set("char.female_e20", d.FemaleE20);
        r.Set("char.die_before_5", d.DieBefore5);
        r.Set("char.die_before_1", d.DieBefore1);
        r.Set("char.violent_share_adult_male", s.AdultMaleDeaths > 0 ? d.AdultMaleViolentShare : null, $"n={s.AdultMaleDeaths} men dying at 15+");
        r.Set("char.maternal_deaths_per_birth", Ratio(s.ChildbirthDeaths, s.Births), $"{s.ChildbirthDeaths} in {s.Births} births");
        r.Set("char.sonless_share", s.MarriedMenDied > 0 ? d.SonlessShare : null, $"married men dying at 20+ without a son who reached 20, n={s.MarriedMenDied}");
        r.Set("char.mean_reign", s.Successions > 0 ? d.MeanReign : null, $"ruler-years / reigns ended; {s.Successions} successions");
        r.Set("char.accession_under15", s.Successions > 0 ? d.Under15Share : null, $"n={s.Successions}");
        r.Set("char.accession_new_house", s.Successions > 0 ? d.HouseChangeShare : null);
        r.Set("char.accession_female", s.Successions > 0 ? d.FemaleShare : null);
        int known = reignsEnded - reignsEndedUnknown;
        r.Set("char.reign_ends_violently", known > 0 ? (double)reignsEndedViolently / known : null,
            $"battle, violence, murder or deposition ({reignsDeposedByLords} deposed in their realm, {reignsDeposed} when the realm was annexed); {known} reigns ended" +
            (reignsEndedUnknown > 0 ? $", {reignsEndedUnknown} unknown" : ""));
        r.Set("char.regicide_rate", Ratio(s.Murders, rulerYears), $"{s.Murders} murders in {rulerYears:F0} ruler-years");
        if (windows > 0)
        {
            r.Set("char.house_extinct_25y", Ratio(windowHousesLost, windowHouses), $"{windowHousesLost} of {windowHouses} in {windows} window(s) of 25 years");
            r.Set("char.line_failed_25y", Ratio(windowHeadsFailed, windowHeads), $"{windowHeadsFailed} of {windowHeads} in {windows} window(s) of 25 years");
        }
        else
        {
            r.Set("char.house_extinct_25y", null, "run shorter than 25 years");
            r.Set("char.line_failed_25y", null, "run shorter than 25 years");
        }
        // Deaths by cause in the run, as shares of all deaths.
        var causes = new (string Id, int N)[]
        {
            ("natural", s.ChildDeaths - deaths0.ChildDeaths + s.AdultNaturalDeaths - deaths0.AdultNaturalDeaths),
            ("childbirth", s.ChildbirthDeaths - deaths0.ChildbirthDeaths),
            ("battle", s.BattleDeaths - deaths0.BattleDeaths),
            ("violence", s.ViolentDeaths - deaths0.ViolentDeaths),
            ("murder", s.Murders - deaths0.Murders),
            ("epidemic", s.EpidemicDeaths - deaths0.EpidemicDeaths),
        };
        int all = causes.Sum(c => c.N);
        foreach (var (id, n) in causes) r.Set($"char.death_cause.{id}", all > 0 ? (double)n / all : null, $"{n} of {all} deaths in the run");
        int living = Living(sim);
        r.Set("char.living", living, $"{livingStart} at the start");
        r.Set("char.living_growth", Ratio(living, livingStart), "living at the end / at the start");
        r.Set("char.kept", d.Kept, "characters in the state, living and dead");
    }
}
