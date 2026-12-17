using Sim.Data;
using Sim.State;

namespace Sim.Tests;

/// <summary>
/// Disease round two (docs/design/disease.md "Round two"). Each stage has a switch in
/// <c>common/disease_defines</c>, a test that turning it off leaves the state hash exactly as it was before the
/// stage existed, and a paired test for the cause it claims (PLAN.md §9: change one thing, see what changes and
/// why).
/// </summary>
[Collection("world")]
public class DiseaseRoundTwoTests
{
    readonly WorldFixture w;

    public DiseaseRoundTwoTests(WorldFixture fixture) { w = fixture; }

    const string Plague = "great_plague";

    static void Run(Simulation sim, int days)
    {
        for (int i = 0; i < days; i++) sim.Tick();
    }

    static MemoryDataSource WithDiseaseDefines(IDataSource src, string json) => WorldFixture.WithDiseaseDefines(src, json);

    /// <summary>Everything round two adds, switched off: the build should then behave exactly as realism did.</summary>
    const string RoundTwoOff = WorldFixture.RoundTwoOff;

    static int BusyProvince(Simulation sim) =>
        Enumerable.Range(0, sim.Map.Count)
            .Where(p => !sim.Map.Provinces[p].Sea && sim.Map.Provinces[p].Neighbors.Count(n => !sim.Map.Provinces[n].Sea) >= 3)
            .OrderByDescending(p => sim.TotalPop(p)).ThenBy(p => p).First();

    // ------------------------------------------------------------------ the switch

    /// <summary>
    /// With round two off the state hash is realism's, to the character: the same two golden hashes that
    /// <see cref="MarketsTests.HashUnchangedWithMarketsOff"/> pinned before this branch existed (same world, same
    /// seed 3, same pinned format version), so no new hash was taken to prove this.
    /// </summary>
    [Fact]
    public void HashUnchangedWithRoundTwoOff()
    {
        var data = w.DataNoMarketsNoWagesNoRoundTwo;
        Assert.False(data.DiseaseDefines.CohortImmunity);
        Assert.False(data.DiseaseDefines.PresentNumbers);
        Assert.False(data.DiseaseDefines.ContactReturn);
        var sim = Simulation.NewGame(data, 3);
        sim.State.Version = 5;
        // Main's own values for this setup (MarketsTests.HashUnchangedWithMarketsOff), retaken once when structures landed
        // (no off position): with round two off, the state is the code before it.
        Assert.Equal("37055E6071839298", SaveGame.StateHash(sim.State));
        Run(sim, 400);
        Assert.Equal("7F85D7DC8D2A06F4", SaveGame.StateHash(sim.State));
        // Four hundred days is before the pandemic arrives, so nobody is immune yet and the two rules cannot part
        // company here — which is why those golden hashes did not have to be retaken for this stage at all. The
        // switch is pinned over a whole game by a 400-year run with it off, whose state hash must equal the one the
        // branch point printed (reported in docs/design/disease.md "Round two"; see also the stage's own tests
        // below, which do reach an outbreak).
        Assert.All(sim.Data.Diseases.All.Select((_, d) => sim.DiseaseStateOf(d)), ds => Assert.All(ds.Immune, v => Assert.Equal(0, v)));
    }

    /// <summary>With the switch off, immunity still halves on the clock in the data (round one's rule).</summary>
    [Fact]
    public void ClockReturnsWithTheSwitchOff()
    {
        var data = GameData.Load(WithDiseaseDefines(w.Source, RoundTwoOff));
        var sim = Simulation.NewGame(data, 11);
        int d = data.Diseases.IndexOf(Plague);
        double half = data.Diseases[d].ImmunityHalfLifeYears;
        var ds = sim.DiseaseStateOf(d);
        var land = Enumerable.Range(0, sim.Map.Count).Where(q => !sim.Map.Provinces[q].Sea && sim.TotalPop(q) > 1).ToArray();
        foreach (int q in land) ds.Immune[q] = sim.TotalPop(q) * 0.5;
        var before = land.ToDictionary(q => q, q => ds.Immune[q]);
        Run(sim, 365);
        // Only the clock acts on the stock, except where an outbreak struck in the meantime and added to it: the
        // middle province of the map stands within a few per cent of a year's share of a halving.
        var ratios = land.Select(q => ds.Immune[q] / before[q]).OrderBy(x => x).ToArray();
        Assert.InRange(ratios[ratios.Length / 2], Math.Pow(0.5, 1 / half) - 0.02, Math.Pow(0.5, 1 / half) + 0.02);
    }

    // ------------------------------------------------------------------ stage 1: the pool at risk

    /// <summary>
    /// With the cohort on, the immune stock falls at the ordinary death rate and no faster: the dilution of the
    /// *share* is the population rule's work, not a clock's.
    /// </summary>
    [Fact]
    public void ImmuneStockFallsAtTheOrdinaryDeathRate()
    {
        var sim = Simulation.NewGame(w.Data, 11);
        Assert.True(sim.Data.DiseaseDefines.CohortImmunity);
        int d = sim.Data.Diseases.IndexOf(Plague);
        var ds = sim.DiseaseStateOf(d);
        // Seed every land province, so the measurement can be taken over the ones the plague never reached (an
        // outbreak adds its own survivors to the stock and would confound the rate).
        var land = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 0).ToList();
        var before = new Dictionary<int, double>();
        foreach (int p in land) before[p] = ds.Immune[p] = sim.TotalPop(p) * 0.5;
        Run(sim, 365 * 20);
        var untouched = land.Where(p => sim.YearsSinceOutbreak(d, p) < 0).ToList();
        Assert.True(untouched.Count > 20, $"only {untouched.Count} provinces went unstruck");
        double ratio = untouched.Sum(p => ds.Immune[p]) / untouched.Sum(p => before[p]);
        double expected = Math.Pow(1 - sim.Data.DiseaseDefines.OrdinaryDeathRate / 12.0, 12 * 20);
        Assert.InRange(ratio, expected * 0.95, expected * 1.02);
        // Twenty years on, a half-life of about 23 years: over half the stock is still there, against the quarter
        // that round one's ten-year clock would have left.
        Assert.InRange(ratio, 0.45, 0.70);
    }

    /// <summary>
    /// The paired test for stage 1. The same province, the same immune stock, twenty years: where the people grow
    /// fast the share at risk refills fast, and where they do not it stays protected. Nothing else differs.
    /// </summary>
    [Fact]
    public void WhereThePeopleGrowThePoolRefills()
    {
        // Measured over the provinces the plague never reached, so that growth is the only difference between the
        // two arms. Wages off in both, because with wages on people also migrate out of a province that grows too
        // fast and take their immunity with them, which is right but is a second cause.
        double Susceptible(string defines)
        {
            var data = GameData.Load(WorldFixture.WithDefines(w.Source, defines));
            var sim = Simulation.NewGame(data, 11);
            int d = data.Diseases.IndexOf(Plague);
            var ds = sim.DiseaseStateOf(d);
            var land = Enumerable.Range(0, sim.Map.Count).Where(p => !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 0).ToList();
            foreach (int p in land) ds.Immune[p] = sim.TotalPop(p) * 0.6;
            Run(sim, 365 * 20);
            var untouched = land.Where(p => sim.YearsSinceOutbreak(d, p) < 0).ToList();
            Assert.True(untouched.Count >= 10, $"only {untouched.Count} provinces went unstruck");
            return 1 - untouched.Sum(p => ds.Immune[p]) / untouched.Sum(p => sim.TotalPop(p));
        }
        double slow = Susceptible("{ \"base_pop_growth\": 0.0, \"wages_enabled\": false }");
        double fast = Susceptible("{ \"base_pop_growth\": 0.03, \"wages_enabled\": false }");
        // The stock decays at the ordinary death rate either way; what differs is the people it is divided by.
        Assert.True(fast > slow + 0.07,
            $"a fast-growing province should be markedly more susceptible twenty years on: {fast:P0} against {slow:P0}");
    }

    /// <summary>Hunger takes the immune with everyone else, so a famine does not leave a place looking more immune than it is.</summary>
    [Fact]
    public void HungerTakesTheImmuneToo()
    {
        double Immune(double famineLoss)
        {
            var data = GameData.Load(WithDiseaseDefines(w.Source, $"{{ \"immune_famine_loss\": {famineLoss} }}"));
            var sim = Simulation.NewGame(data, 11);
            int p = BusyProvince(sim);
            int d = data.Diseases.IndexOf(Plague);
            sim.DiseaseStateOf(d).Immune[p] = sim.TotalPop(p) * 0.6;
            // Keep the province hungry for ten years. Hunger is set by the harvest each month, so push it back every day.
            for (int i = 0; i < 365 * 10; i++) { sim.State.Provinces[p].Hunger = 0.3; sim.Tick(); }
            return sim.DiseaseStateOf(d).Immune[p];
        }
        Assert.True(Immune(1.0) < Immune(0.0) * 0.95,
            "with immune_famine_loss on, ten years of dearth should leave a smaller immune stock");
    }

    /// <summary>Movers carry their share of the origin's immunity, and none of it is created or lost.</summary>
    [Fact]
    public void MoveImmunityCarriesTheCohort()
    {
        var sim = Simulation.NewGame(w.Data, 11);
        int from = BusyProvince(sim);
        int to = Enumerable.Range(0, sim.Map.Count).First(p => p != from && !sim.Map.Provinces[p].Sea && sim.TotalPop(p) > 0);
        int d = sim.Data.Diseases.IndexOf(Plague);
        var imm = sim.DiseaseStateOf(d).Immune;
        double n = sim.TotalPop(from);
        imm[from] = n * 0.5;
        imm[to] = 0;
        double total = imm[from] + imm[to];
        sim.MoveImmunity(from, to, n * 0.1);
        Assert.Equal(total, imm[from] + imm[to], 6);
        Assert.True(imm[to] > 0, "the movers brought their immunity");
        // A tenth of the people carried about a tenth of the stock (the share is of the people before they left).
        Assert.InRange(imm[to] / total, 0.05, 0.15);
    }

    /// <summary>Nobody is immune in 1347, so the first wave must not move at all.</summary>
    [Fact]
    public void TheFirstWaveIsUnchanged()
    {
        double Toll(IDataSource src)
        {
            var sim = Simulation.NewGame(GameData.Load(src), 5);
            Run(sim, 155);
            int p = BusyProvince(sim);
            double pop0 = sim.TotalPop(p);
            var o = sim.StartOutbreak(Plague, p, 30);
            Assert.NotNull(o);
            Run(sim, 400);
            return (pop0 - sim.TotalPop(p)) / pop0;
        }
        // The "on" arm has the town and country split off: that is a later system that changes the first wave on purpose
        // (the town is struck harder and some country spared; DiseaseSplitTests), and this test is about round two's stages.
        double on = Toll(WorldFixture.WithDefines(w.Source, "{ \"disease_town_country_enabled\": false }"));
        double off = Toll(WithDiseaseDefines(w.Source, RoundTwoOff));
        // Not bit-identical, and not meant to be: the 400 days counted here run past the wave's end, where the two
        // immunity rules part company, and the want term bites in the first wave too (Florence 1400 began in the
        // poor periphery and never reached the rich centre). Within a per cent is "unchanged" for a toll of 53%.
        Assert.InRange(on / off, 0.98, 1.02);
    }

    // ------------------------------------------------------------------ stage 2: the place's own numbers

    /// <summary>
    /// The paired test for stage 2. The same province, the same month, the same immunity, emptied: transmission
    /// falls with the people who are there, and far enough that the plague cannot hold at all in a province at a
    /// tenth of its capacity. With the switch off, emptying it barely matters — which was round one's fault.
    /// </summary>
    [Fact]
    public void TransmissionFollowsThePeopleThereNow()
    {
        (double full, double empty) Pair(IDataSource src)
        {
            var sim = Simulation.NewGame(GameData.Load(src), 5);
            Run(sim, 155);
            int p = BusyProvince(sim);
            int d = sim.Data.Diseases.IndexOf(Plague);
            double full = sim.Transmission(d, p);
            // Take four-fifths of the people away and ask again, with nothing else touched.
            foreach (var g in sim.State.Provinces[p].Pops) g.Size *= 0.2;
            return (full, sim.Transmission(d, p));
        }
        var on = Pair(w.Source);
        var off = Pair(WithDiseaseDefines(w.Source, RoundTwoOff));
        Assert.True(on.empty < on.full * 0.6,
            $"emptying a province should cut transmission by much more than a third: {on.empty:F4} against {on.full:F4}");
        Assert.True(off.empty > off.full * 0.75,
            $"round one hardly noticed: {off.empty:F4} against {off.full:F4}");
    }

    /// <summary>
    /// An outbreak forced on an emptied province dies out instead of sweeping it: with R at the seasonal peak below
    /// one it cannot grow, which is why a thinned region stops being a plague engine. (The take-hold check is a
    /// lower bar than R &gt; 1, so a seed may still start something — it is what happens next that matters.)
    /// </summary>
    [Fact]
    public void AnEmptyProvinceCannotSustainIt()
    {
        // The carrier's own gate is tested in DiseaseCarrierTests; this is the crowd's.
        var noCarrier = GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"disease_carrier_enabled\": false }"));
        double Toll(double leave)
        {
            var sim = Simulation.NewGame(noCarrier, 5);
            Run(sim, 155);
            int p = BusyProvince(sim);
            foreach (var g in sim.State.Provinces[p].Pops) g.Size *= leave;
            double pop0 = sim.TotalPop(p);
            var o = sim.StartOutbreak(Plague, p, 30)!;
            Run(sim, 400);
            // With the town and country split the town of an emptied province still burns (a town is crowded by being a
            // town, whatever its size: a seam, docs/design/disease.md "Town and country"); what must stop is the country.
            if (o.Split != null) return o.Split.CountryDeaths / o.Split.CountryPop0;
            return (pop0 - sim.TotalPop(p)) / pop0;
        }
        double full = Toll(1.0), empty = Toll(0.08);
        Assert.True(full > 0.3, $"a full province should lose a third or more: {full:P1}");
        Assert.True(empty < 0.05, $"an emptied one should lose almost nobody: {empty:P1}");
    }

    /// <summary>
    /// Want raises transmission. With wages on it is wages' own measure — how far the people fall short of a decent
    /// living — and with wages off the harvest's hunger stands in, so a wages-off mod keeps a working term.
    /// </summary>
    [Fact]
    public void WantRaisesTransmission()
    {
        // Wages on: push the living standard down and ask again.
        var sim = Simulation.NewGame(w.Data, 5);
        Run(sim, 155);
        Assert.True(sim.WagesOn);
        int p = BusyProvince(sim), d = sim.Data.Diseases.IndexOf(Plague);
        Assert.Equal(0, sim.Want(p), 6);
        double fed = sim.Transmission(d, p);
        var wg = sim.State.Wages!;
        int cls = sim.Data.PopClasses.Count;
        for (int c = 0; c < cls; c++) wg.Living[p * cls + c] = wg.Welfare[p * cls + c] = 0.7;
        Assert.True(sim.Want(p) > 0.4, $"want {sim.Want(p):F2}");
        Assert.True(sim.Transmission(d, p) > fed * 1.1, $"{sim.Transmission(d, p):F4} against {fed:F4}");

        // Wages off: the harvest's hunger.
        var off = Simulation.NewGame(w.DataNoWages, 5);
        Run(off, 155);
        int q = BusyProvince(off);
        double ok = off.Transmission(d, q);
        off.State.Provinces[q].Hunger = 0.4;
        Assert.True(off.Transmission(d, q) > ok * 1.1, $"{off.Transmission(d, q):F4} against {ok:F4}");
    }

    // ------------------------------------------------------------------ stage 3: where it comes back from

    /// <summary>
    /// The paired test for stage 3. A place counts as a local focus only while it has a town and has held the
    /// disease within living memory: a village does not hold it, and neither does a town that has gone a century
    /// without it. Round one would have reintroduced to any province ever struck, weighted by its people.
    /// </summary>
    [Fact]
    public void OnlyTownsThatStillHoldItAreFoci()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        Run(sim, 155);
        int d = sim.Data.Diseases.IndexOf(Plague);
        Assert.Equal(0, sim.LocalFoci(d).Places);
        int p = BusyProvince(sim);
        Assert.NotNull(sim.StartOutbreak(Plague, p, 30));
        var struck = sim.LocalFoci(d);
        Assert.Equal(1, struck.Places);
        Assert.True(struck.TownPeople >= sim.Data.Diseases[d].ReservoirMinTradePeople);

        // A place with no town of its own never becomes one, however hard it is struck.
        var village = Simulation.NewGame(w.Data, 5);
        Run(village, 155);
        int q = Enumerable.Range(0, village.Map.Count)
            .First(x => !village.Map.Provinces[x].Sea && village.TotalPop(x) > 0 &&
                        village.TradePop(x) < village.Data.Diseases[d].ReservoirMinTradePeople);
        village.StartOutbreak(Plague, q, 30);
        Assert.Equal(0, village.LocalFoci(d).Places);

        // And living memory runs out: a place whose last outbreak was over a century ago is no reservoir. (Running
        // a century forward would not show it, because the plague keeps coming back and renewing the memory --
        // which is Ell's circulation, and the point of the mechanism.)
        sim.DiseaseStateOf(d).LastStart[p] = sim.State.Day - (int)(365 * 101);
        Assert.Equal(0, sim.LocalFoci(d).Places);
    }

    /// <summary>Arrivals from beyond the map land where the trade is, not where the people are.</summary>
    [Fact]
    public void ArrivalsFollowTheTrade()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        Assert.True(sim.Data.DiseaseDefines.ContactReturn);
        var def = sim.Data.Diseases[sim.Data.Diseases.IndexOf(Plague)];
        // Schmid's rate for a whole continent: one new introduction every eight or nine years.
        Assert.InRange(def.FocusFlarePerYear, 0.05, 0.3);
        Assert.Equal("edge_ports", def.ArrivalSites);
    }

    /// <summary>Years since the last outbreak is readable, and −1 where the disease has never been.</summary>
    [Fact]
    public void YearsSinceOutbreakReads()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        Run(sim, 155);
        int p = BusyProvince(sim);
        int d = sim.Data.Diseases.IndexOf(Plague);
        Assert.Equal(-1, sim.YearsSinceOutbreak(d, p));
        Assert.NotNull(sim.StartOutbreak(Plague, p, 30));
        Run(sim, 365 * 5);
        Assert.InRange(sim.YearsSinceOutbreak(d, p), 4.9, 5.1);
    }

    // ---------------------------------------------------------------- stage 4: the controls, and their cost

    /// <summary>The practice is declared in data alone, and the controls read it: no state of their own.</summary>
    [Fact]
    public void ThePlagueControlsAreAPracticeInData()
    {
        Assert.True(w.Data.Practices.IndexOf(Simulation.QuarantinePractice) >= 0);
        Assert.True(w.Data.DiseaseDefines.ControlsByPlace);
        var sim = Simulation.NewGame(w.Data, 5);
        // 1337: almost nobody has it. Ragusa's thirty days are forty years away.
        // Every other practice starts at a people-weighted mean of 1.0, the ordinary level of the time; this one at
        // a twentieth of that, in one place, because nobody has it yet.
        double most = Enumerable.Range(0, sim.Map.Count).Max(p => sim.PracticeDepthAt(p, Simulation.QuarantinePractice));
        double medicine = Enumerable.Range(0, sim.Map.Count).Max(p => sim.PracticeDepthAt(p, "medicine"));
        Assert.InRange(most, 0, 0.6);
        Assert.True(most < medicine * 0.5, $"plague controls {most:F3} against medicine {medicine:F3}");
    }

    /// <summary>A crown that does not hold a place cannot close its harbour (Liguria 1656 against Rome 1656-57).</summary>
    [Fact]
    public void ControlsNeedTheCrownsGripOnThePlace()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        Run(sim, 40);
        int p = BusyProvince(sim);
        int c = sim.State.Provinces[p].Owner;
        double held = sim.ControlStrength(c, p);
        Assert.InRange(held, 0.01, 1.0);
        // The same province in another realm's hands: the owner's controls stop nothing there.
        int other = Enumerable.Range(0, sim.State.Countries.Count).First(x => x != c && sim.State.Countries[x].Alive);
        sim.State.Provinces[p].Controller = other;
        Assert.True(sim.ControlStrength(c, p) < held,
            $"occupied {sim.ControlStrength(c, p)} against held {held}");
    }

    /// <summary>Holding ships is how the boards were learnt: a realm that keeps its controls deepens the practice at its ports.</summary>
    [Fact]
    public void HoldingShipsTeachesTheBoards()
    {
        var a = Simulation.NewGame(w.Data, 5);
        var b = Simulation.NewGame(w.Data, 5);
        Run(a, 40);
        Run(b, 40);
        int c = Enumerable.Range(0, a.State.Countries.Count)
            .Where(x => a.State.Countries[x].Alive)
            .OrderByDescending(x => a.ProvincesOf(x).Count(p => a.Map.Provinces[p].Coastal && a.Grip(p) >= 0.5))
            .First();
        int port = a.ProvincesOf(c).First(p => a.Map.Provinces[p].Coastal && a.Grip(p) >= 0.5);
        a.State.Countries[c].Treasury += 100000;
        Assert.True(a.Execute(new SetQuarantineCmd(c, true)).Ok);
        Run(a, 365 * 10);
        Run(b, 365 * 10);
        Assert.True(a.PracticeDepthAt(port, Simulation.QuarantinePractice)
                    > b.PracticeDepthAt(port, Simulation.QuarantinePractice) + 0.001,
            $"with controls {a.PracticeDepthAt(port, Simulation.QuarantinePractice):F4} " +
            $"against {b.PracticeDepthAt(port, Simulation.QuarantinePractice):F4}");
    }

    /// <summary>A ship held forty days pays no duty: the controls cost their customs while they stand.</summary>
    [Fact]
    public void TheControlsCostTheirCustoms()
    {
        var sim = Simulation.NewGame(w.Data, 5);
        Run(sim, 400);
        int c = Enumerable.Range(0, sim.State.Countries.Count)
            .Where(x => sim.State.Countries[x].Alive)
            .OrderByDescending(x => sim.CustomsIncome(x)).First();
        double free = sim.CustomsIncome(c);
        Assert.True(free > 0, "a country with customs to lose");
        Assert.Equal(1, sim.ControlTradeShare(c));
        // What it would give up is known before it is ordered: that is what the decision weighs.
        Assert.InRange(sim.ControlCustomsForgone(c), free * 0.2, free * 0.4);
        sim.State.Countries[c].Treasury += 100000;
        Assert.True(sim.Execute(new SetQuarantineCmd(c, true)).Ok);
        Assert.True(sim.CustomsIncome(c) < free * 0.999,
            $"held {sim.CustomsIncome(c)} against free {free}");
        Assert.InRange(sim.ControlCustomsForgone(c), free * 0.2, free * 0.4);
    }

    // ---------------------------------------------------------------- the epidemics' own stream

    /// <summary>
    /// The pandemic arrives in the same year whatever else is switched on: the epidemics draw from their own stream,
    /// so an experiment's two arms are not confounded by plague timing (three agents hit that before it was fixed).
    /// </summary>
    [Fact]
    public void TheArrivalDoesNotMoveWhenAnotherSystemIsSwitchedOff()
    {
        Assert.True(w.Data.DiseaseDefines.OwnRandomStream);
        var other = GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"know_how_enabled\": false }"));
        int d = w.Data.Diseases.IndexOf(Plague);
        var a = Simulation.NewGame(w.Data, 5);
        var b = Simulation.NewGame(other, 5);
        Run(a, 365 * 60);
        Run(b, 365 * 60);
        Assert.True(a.DiseaseStateOf(d).FirstArrivalDay > 0, "the plague arrived at all");
        Assert.Equal(a.DiseaseStateOf(d).FirstArrivalDay, b.DiseaseStateOf(d).FirstArrivalDay);
        // Where it lands is not pinned and should not be: the harbour is picked by the trade, and know-how changes
        // what the harbours carry. It is the timing that confounded the experiments. (It used to be asserted that the
        // two differ; that is a coincidence of one seed, and with the town and country split the two arms do land in the
        // same province, so neither is asserted.)
    }

    /// <summary>
    /// A ship from beyond the map lands where it lands (the first arrival must not move with the season or the
    /// trade); a return by contact from a place that still holds the disease does depend on who there can catch it.
    /// </summary>
    [Fact]
    public void OnlyTheArrivalFromOutsideIsSureToLand()
    {
        int d = w.Data.Diseases.IndexOf(Plague);
        Assert.True(w.Data.DiseaseDefines.OwnRandomStream);
        bool Lands(OutbreakRoute route)
        {
            var sim = Simulation.NewGame(w.Data, 5);
            int p = BusyProvince(sim);
            sim.DiseaseStateOf(d).Immune[p] = sim.TotalPop(p);   // nobody there can catch it
            sim.Schedule(sim.State.Day + 1, EventKind.DiseaseIntroduction, d + 256 * (int)route, p);
            Run(sim, 3);
            return sim.YearsSinceOutbreak(d, p) >= 0;
        }
        Assert.True(Lands(OutbreakRoute.Outside), "a ship from outside lands even where the trade and the season would have refused it");
        Assert.False(Lands(OutbreakRoute.Reservoir), "a return by contact needs people who can catch it");
    }
}
