using Sim.Data;
using Sim.State;

namespace Sim;

public enum OutbreakPhase { Started, Ended }

/// <summary>
/// Epidemics (docs/design/disease.md). Each disease is a set of rates in data; outbreaks run an SIR model per
/// province, with seasonality, density and crowding, and spread to land neighbours, by ship between ports
/// and with armies. Deaths come off pop groups by class. Only infected places and infected armies cost
/// anything: the daily pass walks the list of active outbreaks, and each one updates every few days.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Bumped whenever outbreaks or immunity change (map mode and panels refresh on it).</summary>
    public int DiseaseVersion;

    /// <summary>Optional hook for statistics (the CLI): called when an outbreak starts and when it ends.</summary>
    public Action<Outbreak, OutbreakPhase>? OutbreakObserver;

    EpidemicState Epi => State.Epidemics;

    // Caches derived from the data and the map (not saved; rebuilt on first use).
    bool diseaseReady;
    Outbreak?[][] outbreakAt = Array.Empty<Outbreak?[]>();
    CountryWave?[][] waveAt = Array.Empty<CountryWave?[]>();
    double[] tradeWeight = Array.Empty<double>();
    double[][] classMortality = Array.Empty<double[]>();
    double[] warmth = Array.Empty<double>();
    double[] areaNorm = Array.Empty<double>();
    /// <summary>Thousands the land can hold by terrain and size (static; buildings and modifiers left out).</summary>
    double[] landCap = Array.Empty<double>();
    /// <summary>[disease][province] settlement-density multiplier (static).</summary>
    double[][] settledFactor = Array.Empty<double[]>();
    PortLink[]?[] portLinks = Array.Empty<PortLink[]?>();
    int[] edgePorts = Array.Empty<int>(), allPorts = Array.Empty<int>(), allLand = Array.Empty<int>();
    /// <summary>Per disease with arrival_sites "regions": the passable land provinces inside each origin region.</summary>
    int[][]?[] regionSites = Array.Empty<int[][]?>();
    bool diseaseChanged;

    /// <summary>A port reachable by ship: days at sea, and the cumulative pick weight up to and including it.</summary>
    readonly struct PortLink
    {
        public readonly int Province;
        public readonly float Days;
        public readonly double Cumulative;
        public PortLink(int province, float days, double cumulative) { Province = province; Days = days; Cumulative = cumulative; }
    }

    const int NeverDay = int.MinValue / 2;

    // ------------------------------------------------------------------ setup

    /// <summary>
    /// The stream the epidemics draw from: their own when round two's <c>own_random_stream</c> is on, so that the
    /// year the pandemic arrives does not move when another system is switched on or off (three agents measured
    /// that confounding before it was fixed); otherwise the game's shared stream, exactly as before.
    /// </summary>
    Rng DRng => Data.DiseaseDefines.OwnRandomStream && Epi.Own != null ? Epi.Own.Stream : State.Rng;

    /// <summary>
    /// A draw that depends on the game's seed, the disease and the year and on nothing else at all — not on the
    /// state, not on how many times anything has drawn. This is what makes the year a pandemic arrives the same in
    /// both arms of an experiment: with the shared stream it moved by decades (10.6 against 26.1 years, measured).
    /// With the switch off it is the shared stream, as before.
    /// </summary>
    Rng ArrivalRng(int disease)
    {
        int year = State.Day / 365;
        ulong k = Epi.Own!.Seed ^ ((ulong)disease * 0x9E3779B97F4A7C15UL) ^ ((ulong)(uint)year * 0xBF58476D1CE4E5B9UL);
        return new Rng(k);
    }

    /// <summary>Sizes the saved per-disease arrays to the data and the map, and builds the caches.</summary>
    void EnsureDiseases()
    {
        if (diseaseReady) return;
        // A game begun before round two, or a state built by hand: make the stream from the game's own stream
        // without drawing from it (as Persons.cs and the climate do). A new game seeds it in NewGame instead,
        // from the seed itself, where nothing has drawn yet.
        if (Data.DiseaseDefines.OwnRandomStream && Epi.Own == null)
        {
            ulong s0 = new Rng(State.Rng.State ^ 0x00D15EA5E1337UL).NextU64();
            Epi.Own = new DiseaseRandom { Seed = s0, Stream = new Rng(s0) };
        }
        var defs = Data.Diseases;
        int n = Map.Count;
        while (Epi.Diseases.Count < defs.Count) Epi.Diseases.Add(new DiseaseState());
        for (int d = 0; d < defs.Count; d++)
        {
            var ds = Epi.Diseases[d];
            ds.Id = defs[d].Id;
            if (ds.Immune.Length != n) ds.Immune = Resized(ds.Immune, n, 0.0);
            if (ds.TownImmune != null && ds.TownImmune.Length != n) ds.TownImmune = Resized(ds.TownImmune, n, 0.0);
            if (ds.LastToll.Length != n) ds.LastToll = Resized(ds.LastToll, n, 0.0);
            if (ds.LastSeverity.Length != n) ds.LastSeverity = Resized(ds.LastSeverity, n, 0.0);
            if (ds.LastStart.Length != n) ds.LastStart = Resized(ds.LastStart, n, NeverDay);
            if (defs[d].Endemic) ds.Established = true;
        }

        int classes = Data.PopClasses.Count;
        tradeWeight = new double[classes];
        foreach (var (id, w) in Data.DiseaseDefines.TradeClasses)
        {
            int c = Data.PopClasses.IndexOf(id);
            if (c >= 0) tradeWeight[c] = w;
        }
        classMortality = new double[defs.Count][];
        for (int d = 0; d < defs.Count; d++)
        {
            var m = new double[classes];
            for (int c = 0; c < classes; c++)
                m[c] = defs[d].ClassMortality.TryGetValue(Data.PopClasses[c].Id, out var v) ? v : 1.0;
            classMortality[d] = m;
        }

        warmth = new double[n];
        areaNorm = new double[n];
        landCap = new double[n];
        var edgeSea = new bool[n];
        var ports = new List<int>();
        var edge = new List<int>();
        var land = new List<int>();
        for (int p = 0; p < n; p++)
        {
            var pd = Map.Provinces[p];
            // Same climate rule as the world generator: warmest in the middle of the map.
            warmth[p] = Map.HasCoordinates ? 1 - Math.Abs(pd.Lat!.Value) / 90 : 1 - Math.Abs(pd.CenterY / (double)Math.Max(1, Map.Height) - 0.5) * 2;
            areaNorm[p] = Math.Clamp(Map.AreaUnits(p) / Map.MeanLandArea, 0.4, 2.5);
            landCap[p] = pd.Sea || pd.TerrainIndex < 0 ? 0 : Data.Terrains[pd.TerrainIndex].PopCapacity * areaNorm[p];
            if (pd.Sea && (pd.MinX <= 0 || pd.MinY <= 0 || pd.MaxX >= Map.Width - 1 || pd.MaxY >= Map.Height - 1)) edgeSea[p] = true;
        }
        for (int p = 0; p < n; p++)
        {
            var pd = Map.Provinces[p];
            if (pd.Sea) continue;
            land.Add(p);
            if (!pd.Coastal) continue;
            ports.Add(p);
            foreach (int nb in pd.Neighbors)
                if (edgeSea[nb]) { edge.Add(p); break; }
        }
        allLand = land.ToArray();
        allPorts = ports.ToArray();
        edgePorts = edge.Count > 0 ? edge.ToArray() : allPorts;
        regionSites = new int[][]?[defs.Count];
        for (int d = 0; d < defs.Count; d++)
            if (defs[d].ArrivalSites == "regions" && Map.HasCoordinates)
                regionSites[d] = defs[d].ArrivalRegions.Select(r => land.Where(p => !Map.Provinces[p].Impassable &&
                    Sim.Map.MapData.GreatCircleKm(Map.Provinces[p].Lat!.Value, Map.Provinces[p].Lon!.Value, r.Lat, r.Lon) <= r.RadiusKm).ToArray()).ToArray();
        portLinks = new PortLink[]?[n];
        settledFactor = new double[defs.Count][];
        for (int d = 0; d < defs.Count; d++)
        {
            var f = settledFactor[d] = new double[n];
            for (int p = 0; p < n; p++)
                f[p] = Math.Pow(Math.Max(1e-6, landCap[p] / areaNorm[p] / defs[d].ReferenceCapacity), defs[d].DensityExponent);
        }

        outbreakAt = new Outbreak?[defs.Count][];
        for (int d = 0; d < defs.Count; d++) outbreakAt[d] = new Outbreak?[n];
        foreach (var o in Epi.Active)
            if (o.Disease < defs.Count) outbreakAt[o.Disease][o.Province] = o;
        waveAt = new CountryWave?[defs.Count][];
        for (int d = 0; d < defs.Count; d++) waveAt[d] = new CountryWave?[State.Countries.Count];
        foreach (var w in Epi.Waves)
            if (w.Disease < defs.Count && w.Country < State.Countries.Count) waveAt[w.Disease][w.Country] = w;
        diseaseReady = true;
    }

    static T[] Resized<T>(T[] a, int n, T fill)
    {
        var r = new T[n];
        Array.Fill(r, fill);
        Array.Copy(a, r, Math.Min(a.Length, n));
        return r;
    }

    // ------------------------------------------------------------------ queries (UI, characters, stats)

    public DiseaseState DiseaseStateOf(int disease)
    {
        EnsureDiseases();
        return Epi.Diseases[disease];
    }

    public Outbreak? OutbreakAt(int disease, int province)
    {
        if (Data.Diseases.Count == 0) return null;
        EnsureDiseases();
        return outbreakAt[disease][province];
    }

    /// <summary>Share of the province's people immune to a disease.</summary>
    public double ImmuneShare(int disease, int province)
    {
        if (Data.Diseases.Count == 0) return 0;
        EnsureDiseases();
        double n = TotalPop(province);
        return n > 0 ? Math.Min(1, Epi.Diseases[disease].Immune[province] / n) : 0;
    }

    /// <summary>
    /// Multiplier on a character's annual mortality for living in a province (docs/research/demography_and_succession.md:
    /// noble deaths 1.5-2x normal in plague years). It applies for a year from the day an outbreak started there,
    /// so a once-a-year mortality roll (on the birthday) catches each local wave exactly once; it is scaled by the
    /// share of people who were not yet immune, so later waves count for less.
    /// </summary>
    public double CharacterMortalityFactor(int province) => CharacterMortalityFactor(province, false);

    public double CharacterMortalityFactor(int province, bool female)
    {
        if (Data.Diseases.Count == 0 || province < 0 || province >= Map.Count) return 1;
        EnsureDiseases();
        double f = 1;
        for (int d = 0; d < Data.Diseases.Count; d++)
        {
            var def = Data.Diseases[d];
            var ds = Epi.Diseases[d];
            int since = State.Day - ds.LastStart[province];
            if (since < 0 || since >= 365 || ds.LastSeverity[province] <= 0) continue;
            double m = 1 + (def.CharacterMortalityFactor - 1) * ds.LastSeverity[province];
            if (female) m *= def.CharacterFemaleFactor;
            f *= m;
        }
        return f;
    }

    /// <summary>
    /// Chance that a character living in this province dies of an epidemic in the coming year: nonzero for a year
    /// after a local outbreak starts, scaled by the share of people who were not yet immune.
    /// </summary>
    public double CharacterEpidemicDeathChance(int province, bool female)
    {
        if (Data.Diseases.Count == 0 || province < 0 || province >= Map.Count) return 0;
        EnsureDiseases();
        double survive = 1;
        for (int d = 0; d < Data.Diseases.Count; d++)
        {
            var def = Data.Diseases[d];
            if (def.CharacterDeathChance <= 0) continue;
            var ds = Epi.Diseases[d];
            int since = State.Day - ds.LastStart[province];
            if (since < 0 || since >= 365 || ds.LastSeverity[province] <= 0) continue;
            double q = def.CharacterDeathChance * Math.Pow(ds.LastSeverity[province], def.CharacterSeverityPower);
            if (female) q *= def.CharacterFemaleFactor;
            survive *= 1 - Math.Clamp(q, 0, 1);
        }
        return 1 - survive;
    }

    /// <summary>Trading pops in thousands (weighted by disease_defines trade_classes).</summary>
    public double TradePop(int p)
    {
        if (tradeWeight.Length != Data.PopClasses.Count) EnsureDiseases();
        double t = 0;
        foreach (var g in State.Provinces[p].Pops) t += g.Size * tradeWeight[g.Class];
        return t;
    }

    /// <summary>Transmission per infectious person per day in a province now, with its breakdown.</summary>
    public double Transmission(int disease, int p, Breakdown? b = null)
    {
        EnsureDiseases();
        var def = Data.Diseases[disease];
        double n = TotalPop(p);
        double season = Season(def, p, State.Day);
        b?.Base("Base", def.Transmission);
        b?.Pct($"Season ({Date.MonthNames[Date.Month - 1]})", season - 1);
        double density = DensityFactor(def, disease, p, n, TradePop(p), b);
        return def.Transmission * season * density;
    }

    /// <summary>Share of cases that die in a province, with its breakdown.</summary>
    public double CaseFatality(int disease, int p, Breakdown? b = null)
    {
        EnsureDiseases();
        return Fatality(Data.Diseases[disease], TotalPop(p), landCap[p], b);
    }

    // ------------------------------------------------------------------ rates

    /// <summary>Seasonal multiplier: the monthly table, read later in the year in warm places (their peak comes earlier).</summary>
    // Southern provinces run six months on where geo_season_by_place is on (the globe); SeasonShiftMonths is 0 elsewhere.
    double Season(DiseaseDef def, int p, int day)
    {
        if (def.SeasonWindowC.Count >= 5 && Data.DiseaseDefines.Carrier)
            return WindowOf(def.SeasonWindowC, def.Transmission * def.DaysInfectious, p, new Date(day).Month, true);
        var t = def.Seasonality;
        double m = (day % 365) / 365.0 * 12 - 0.5 + SeasonShiftMonths(p) + def.SeasonShiftWarmMonths * warmth[p];
        m %= 12;
        if (m < 0) m += 12;
        int a = (int)m;
        double f = m - a;
        return t[a % 12] * (1 - f) + t[(a + 1) % 12] * f;
    }

    /// <summary>
    /// Transmission multiplier for how densely the land is settled (its capacity per area by terrain), how full it
    /// is now (population / capacity) and how much of it is town (trading pops).
    /// </summary>
    double DensityFactor(DiseaseDef def, int d, int p, double n, double trade, Breakdown? b = null)
    {
        // Round two, stage 2: the people living there now, not the terrain's capacity (DiseasePlace.cs).
        if (Data.DiseaseDefines.PresentNumbers) return PresentDensityFactor(def, p, n, trade, b);
        double fs = settledFactor[d][p];
        double cap = landCap[p];
        double crowd = Math.Max(1e-6, cap > 0 ? n / cap / def.ReferenceCrowding : 1);
        double fc = def.CrowdingExponent == 0 ? 1 : Math.Pow(crowd, def.CrowdingExponent);
        double f = Math.Clamp(fs * fc, def.DensityMin, def.DensityMax);
        double tradeShare = n > 0 ? trade / n : 0;
        double town = Math.Max(0.2, 1 + def.TownTransmission * (tradeShare - def.ReferenceTradeShare));
        if (b != null)
        {
            b.Pct($"Settlement ({Breakdown.Num(landCap[p] / areaNorm[p], 0)}k per province of average size)", fs - 1);
            b.Pct($"Crowding ({Breakdown.Num(crowd * def.ReferenceCrowding * 100, 0)}% of the land's capacity)", fc - 1);
            if (f != fs * fc) b.Note($"Density effect capped at {Breakdown.Num(f, 2)}x");
            b.Pct($"Towns ({Breakdown.Num(tradeShare * 100, 0)}% traders)", town - 1);
        }
        return f * town;
    }

    double Fatality(DiseaseDef def, double n, double cap, Breakdown? b = null)
    {
        double crowd = cap > 0 ? Math.Min(1.5, n / cap) : 1;
        double mult = 1 + def.CrowdingFatality * (crowd - 0.5);
        b?.Base("Base", def.CaseFatality);
        b?.Pct($"Crowding ({Breakdown.Num(crowd * 100, 0)}% of capacity)", mult - 1);
        return Math.Clamp(def.CaseFatality * mult, 0, 1);
    }

    // ------------------------------------------------------------------ daily pass

    void DailyDisease()
    {
        if (Data.Diseases.Count == 0) return;
        EnsureDiseases();
        var date = Date;
        if (date.IsFirstOfYear) YearlyDisease();
        if (date.IsFirstOfMonth) MonthlyDisease();

        var active = Epi.Active;
        int count = active.Count;
        bool ended = false;
        for (int k = 0; k < count; k++)
        {
            var o = active[k];
            var def = Data.Diseases[o.Disease];
            if ((State.Day + o.Province) % def.StepDays != 0) continue;
            if (!StepOutbreak(o, def)) ended = true;
        }
        if (ended) active.RemoveAll(o => o.Infected <= 0);
        if (Epi.Armies.Count > 0) StepArmyInfections();
        if (diseaseChanged) { DiseaseVersion++; diseaseChanged = false; }
    }

    /// <summary>Advances one outbreak by its step. Returns false if it has ended.</summary>
    bool StepOutbreak(Outbreak o, DiseaseDef def)
    {
        if (o.Split != null) return StepSplit(o, def);
        int p = o.Province;
        var ds = Epi.Diseases[o.Disease];
        double n = TotalPop(p);
        if (n < 0.001) { EndOutbreak(o); return false; }

        double dt = def.StepDays;
        double i = o.Infected;
        double s = Math.Max(0, 1 - i - Math.Min(1, ds.Immune[p] / n));
        double trade = TradePop(p);
        double beta = def.Transmission * Season(def, p, State.Day) * DensityFactor(def, o.Disease, p, n, trade);
        double newInf = s * (1 - Math.Exp(-beta * i * dt));
        double removed = i * (1 - Math.Exp(-dt / def.DaysInfectious));
        double cfr = Fatality(def, n, landCap[p]);

        double dead = KillPops(o, p, removed * cfr * n);
        ds.Immune[p] += removed * (1 - cfr) * n;
        double infectedK = i * n;
        double n2 = Math.Max(1e-9, n - dead);
        o.Infected = Math.Max(0, (i + newInf - removed) * n / n2);
        if (o.Infected > o.PeakInfected) { o.PeakInfected = o.Infected; o.PeakDay = State.Day; }
        o.Cases += newInf * n;
        o.Deaths += dead;
        ds.LastToll[p] = o.Pop0 > 0 ? o.Deaths / o.Pop0 : 0;
        AddWaveDeaths(o, def, dead);
        diseaseChanged = true;

        Spread(o, def, infectedK, i, dt, n2, trade * n2 / n);

        if (o.Infected * n2 * 1000 < def.ExtinctionPeople)
        {
            EndOutbreak(o);
            return false;
        }
        return true;
    }

    /// <summary>Removes the dead from the province's pop groups, weighted by class. Returns thousands removed.</summary>
    double KillPops(Outbreak o, int p, double dead, int part = 0)
    {
        if (dead <= 0) return 0;
        if (part != 0 && UrbanOn) return KillUrbanPart(o, p, dead, part); // towns (Urban.cs): the town's people are the record's
        var pops = State.Provinces[p].Pops;
        var cm = classMortality[o.Disease];
        // part: 0 all of them, 1 the town's (trading classes), 2 the country's (DiseaseSplit.cs).
        bool Takes(PopGroup g) => part == 0 || (tradeWeight[g.Class] > 0) == (part == 1);
        double w = 0;
        foreach (var g in pops) if (Takes(g)) w += g.Size * cm[g.Class];
        if (w <= 0) return 0;
        double k = dead / w, total = 0;
        if (o.DeathsByClass.Length < cm.Length) o.DeathsByClass = Resized(o.DeathsByClass, cm.Length, 0.0);
        foreach (var g in pops)
        {
            if (!Takes(g)) continue;
            double x = Math.Min(g.Size * 0.95, g.Size * cm[g.Class] * k);
            g.Size -= x;
            o.DeathsByClass[g.Class] += x;
            total += x;
        }
        PopAccount?.AddDisease(o.Disease, p, -total);
        if (FamilyOn) FamilyEpidemicKill(o, p, total); // family (Family.cs): the dead by age
        return total;
    }

    /// <summary>Seeds neighbours, ports and armies. <paramref name="n"/> and <paramref name="trade"/>: people and trading pops now.</summary>
    void Spread(Outbreak o, DiseaseDef def, double infectedK, double infectedShare, double dt, double n, double trade)
    {
        int p = o.Province, d = o.Disease;
        var pd = Map.Provinces[p];
        var at = outbreakAt[d];

        // Overland: travellers, carters, pilgrims. Trading pops travel more.
        if (def.LandSpread > 0 && infectedK > 0)
        {
            double contact = n > 0 ? 1 + (def.TradeContactWeight - 1) * trade / n : 1;
            double export = def.LandSpread * infectedK * contact * dt;
            for (int k = 0; k < pd.Neighbors.Length; k++)
            {
                int nb = pd.Neighbors[k];
                if (Map.Provinces[nb].Sea || at[nb] != null) continue;
                double lam = export / pd.NeighborDays[k];
                if (DRng.Chance(1 - Math.Exp(-lam))) Seed(d, nb, OutbreakRoute.Land, p, def.SeedPeople, false);
            }
        }

        // Overland traffic: parties on the roads that loaded routes lay through the province (DiseaseTrodden.cs).
        if (Data.DiseaseDefines.TroddenLinks && def.LandTraffic > 0 && infectedShare > 0) SendTravellers(p, d, def, infectedShare, dt);

        // By sea: ships leave from ports in proportion to their trade, and some carry the disease.
        if (def.SeaSpread > 0 && pd.Coastal && infectedShare > 0)
        {
            double ships = def.SeaSpread * infectedShare * trade * dt;
            int voyages = Poisson(ships);
            for (int v = 0; v < voyages; v++) SendShip(p, d, def);
        }

        // Armies camped in the province catch it.
        if (def.ArmyCatch > 0 && infectedShare > 0)
        {
            var here = ArmiesAt(p);
            if (here.Count > 0)
            {
                double chance = 1 - Math.Exp(-def.ArmyCatch * infectedShare * dt);
                foreach (var a in here)
                    if (FindArmyInfection(a.Id, d) < 0 && DRng.Chance(chance)) InfectArmy(a, d, def);
            }
        }
    }

    int Poisson(double mean)
    {
        if (mean <= 0) return 0;
        if (mean > 30) return (int)Math.Round(mean + Math.Sqrt(mean) * DRng.Gaussian());
        double l = Math.Exp(-mean), prod = DRng.NextDouble();
        int k = 0;
        while (prod > l) { k++; prod *= DRng.NextDouble(); }
        return k;
    }

    // ------------------------------------------------------------------ outbreaks

    /// <summary>
    /// Starts an outbreak, unless the province already has one or (when not forced) the disease cannot take hold
    /// there now (too few susceptible people, or the wrong season).
    /// </summary>
    Outbreak? Seed(int d, int p, OutbreakRoute route, int source, double people, bool force, bool atTown = false)
    {
        var pd = Map.Provinces[p];
        if (pd.Sea || outbreakAt[d][p] != null) return null;
        double n = TotalPop(p);
        if (n < 0.01) return null;
        var def = Data.Diseases[d];
        var ds = Epi.Diseases[d];
        double i0 = Math.Min(0.5, people / 1000.0 / n);
        double s = Math.Max(0, 1 - i0 - Math.Min(1, ds.Immune[p] / n));
        OutbreakSplit? split = null;
        if (SplitOn)
        {
            // Two parts: the town or the country takes it, by its own crowding and its own susceptible (DiseaseSplit.cs).
            split = SplitSeed(def, ds, d, p, n, people, atTown, force, out i0);
            if (split == null) return null;
            s = Math.Max(0, 1 - i0 - Math.Min(1, ds.Immune[p] / n));
        }
        else if (!force)
        {
            double r = s * def.Transmission * Season(def, p, State.Day) * DensityFactor(def, d, p, n, TradePop(p)) * def.DaysInfectious;
            if (r < 0.5) return null;
        }
        var ps = State.Provinces[p];
        var o = new Outbreak
        {
            Province = p, Disease = d, Country = ps.Owner, StartDay = State.Day, Route = route, Source = source,
            Infected = i0, PeakInfected = i0, PeakDay = State.Day, Pop0 = n, S0 = s,
            DeathsByClass = new double[Data.PopClasses.Count], Split = split,
        };
        Epi.Active.Add(o);
        outbreakAt[d][p] = o;
        if (FamilyOn) o.PriorYears = FamilyPriorYears(ds.LastStart[p]); // family (Family.cs): who was born since the last one
        ds.LastStart[p] = State.Day;
        ds.LastToll[p] = 0;
        ds.LastSeverity[p] = s;
        if (route is OutbreakRoute.Land or OutbreakRoute.Sea or OutbreakRoute.Army) ds.Established = true;
        if (ds.FirstArrivalDay < 0) { ds.FirstArrivalDay = State.Day; ds.FirstArrivalProvince = p; }

        if (o.Country >= 0)
        {
            var w = FindWave(o.Country, d);
            if (w == null)
            {
                w = new CountryWave { Country = o.Country, Disease = d, StartDay = State.Day, Pop0 = CountryPopulation(o.Country) };
                AddWave(w);
            }
            w.ActiveOutbreaks++;
            w.Provinces++;
        }
        diseaseChanged = true;
        OutbreakObserver?.Invoke(o, OutbreakPhase.Started);
        return o;
    }

    void EndOutbreak(Outbreak o)
    {
        var ds = Epi.Diseases[o.Disease];
        int p = o.Province;
        o.Infected = 0;
        outbreakAt[o.Disease][p] = null;
        // A seed that fizzled out did not make it a plague year for the people living there.
        if (o.Pop0 > 0 && o.Deaths / o.Pop0 < 0.005) ds.LastSeverity[p] = 0;
        var w = o.Country >= 0 ? FindWave(o.Country, o.Disease) : null;
        if (w != null && --w.ActiveOutbreaks <= 0)
        {
            RemoveWave(w);
            if (w.Announced) AnnounceToll(w);
        }
        diseaseChanged = true;
        OutbreakObserver?.Invoke(o, OutbreakPhase.Ended);
    }

    CountryWave? FindWave(int country, int disease)
    {
        var at = waveAt[disease];
        return country < at.Length ? at[country] : null;
    }

    void AddWave(CountryWave w)
    {
        Epi.Waves.Add(w);
        var at = waveAt[w.Disease];
        if (w.Country >= at.Length) waveAt[w.Disease] = at = Resized(at, State.Countries.Count, (CountryWave?)null);
        at[w.Country] = w;
    }

    void RemoveWave(CountryWave w)
    {
        Epi.Waves.Remove(w);
        waveAt[w.Disease][w.Country] = null;
    }

    void AddWaveDeaths(Outbreak o, DiseaseDef def, double dead)
    {
        if (o.Country < 0) return;
        var w = FindWave(o.Country, o.Disease);
        if (w == null) return;
        w.Deaths += dead;
        Ledger.Track("epidemic_deaths", dead, o.Country);
        if (w.Announced || w.Deaths < def.MessageMinDeaths) return;
        w.Announced = true;
        var ds = Epi.Diseases[o.Disease];
        int i = ds.Reached.BinarySearch(w.Country);
        bool first = i < 0;
        if (first) ds.Reached.Insert(~i, w.Country);
        string text = first
            ? $"The {def.Name} has reached {CountryName(w.Country)}: it is killing people in {ProvinceName(o.Province)}."
            : $"The {def.Name} has returned to {CountryName(w.Country)}, in {ProvinceName(o.Province)}.";
        Post(IsPlayer(w.Country) ? MessageKind.Major : MessageKind.Bad, text, w.Country);
        // Endemic diseases come and go without a line in the annals; a pandemic's arrival is one of the events of a reign.
        ChronicleTag("plague", def.Endemic ? Importance.Minor : first ? Importance.Major : Importance.Notable, new[] { o.Province });
    }

    void AnnounceToll(CountryWave w)
    {
        var def = Data.Diseases[w.Disease];
        double share = w.Pop0 > 0 ? w.Deaths / w.Pop0 : 0;
        string months = Math.Max(1, (State.Day - w.StartDay + 15) / 30) + " months";
        Post(MessageKind.Bad, $"The {def.Name} has left {CountryName(w.Country)} after {months}: " +
                              $"{FormatPeople(w.Deaths)} dead in {w.Provinces} provinces, {share * 100:F1}% of the people.", w.Country);
        ChronicleTag("plague", share >= 0.1 ? Importance.Great : share >= 0.03 ? Importance.Major : Importance.Minor);
    }

    static string FormatPeople(double thousands) =>
        thousands >= 1000 ? $"{thousands / 1000:F2} million" : thousands >= 1 ? $"{thousands:F1} thousand" : $"{thousands * 1000:F0}";

    /// <summary>Starts an outbreak now, whatever the season (debugging, tests, scenarios).</summary>
    public Outbreak? StartOutbreak(string diseaseId, int province, double people = 0)
    {
        EnsureDiseases();
        int d = Data.Diseases.IndexOf(diseaseId);
        if (d < 0 || province < 0 || province >= Map.Count) return null;
        var def = Data.Diseases[d];
        var o = Seed(d, province, OutbreakRoute.Outside, -1, people > 0 ? people : def.ArrivalPeople, true, true);
        if (o != null) DiseaseVersion++;
        return o;
    }

    // ------------------------------------------------------------------ ships

    void SendShip(int from, int d, DiseaseDef def)
    {
        var links = ShipLinks(from);
        if (links.Length == 0) return;
        double r = DRng.NextDouble() * links[^1].Cumulative;
        int lo = 0, hi = links.Length - 1;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            if (links[mid].Cumulative > r) hi = mid; else lo = mid + 1;
        }
        var pick = links[lo];
        // The disease may burn out among the crew before the ship makes port.
        if (!DRng.Chance(Math.Exp(-pick.Days / Math.Max(0.1, def.VoyageSurvivalDays)))) return;
        Schedule(State.Day + Math.Max(1, (int)Math.Ceiling(pick.Days)), EventKind.DiseaseVoyage, pick.Province, d + 256 * from);
    }

    void OnDiseaseVoyage(in ScheduledEvent e)
    {
        if (Data.Diseases.Count == 0) return;
        EnsureDiseases();
        int d = e.B & 255, from = e.B >> 8, p = e.A;
        if (d >= Data.Diseases.Count || p < 0 || p >= Map.Count || outbreakAt[d][p] != null) return;
        // Round two, stage 4: how well the controls are enforced where they are ordered (DiseaseControls.cs).
        if (ControlsStop(p)) return;
        Seed(d, p, OutbreakRoute.Sea, from, Data.Diseases[d].SeedPeople, false, true);
    }

    double[] seaDist = Array.Empty<double>(), portDist = Array.Empty<double>();
    int[] seaSeen = Array.Empty<int>(), portSeen = Array.Empty<int>();
    int seaGen;

    /// <summary>
    /// Coastal provinces reachable by ship from a port within max_voyage_days (shortest route over sea zones), in id
    /// order. Ships pick among them with weight exp(-days / voyage_decay_days) x the size of the port's land (its
    /// capacity from terrain and area), so big ports near by draw most of the traffic. Static: built once per port.
    /// </summary>
    PortLink[] PortLinks(int from)
    {
        var cached = portLinks[from];
        if (cached != null) return cached;
        int n = Map.Count;
        if (seaDist.Length != n) { seaDist = new double[n]; portDist = new double[n]; seaSeen = new int[n]; portSeen = new int[n]; }
        seaGen++;
        var dd = Data.DiseaseDefines;
        double scale = dd.KmPerPixel / dd.ShipKmPerDay, max = dd.MaxVoyageDays;
        var queue = new PriorityQueue<int, double>();
        var reached = new List<int>();
        foreach (int z in Map.Provinces[from].Neighbors)
        {
            if (!Map.Provinces[z].Sea) continue;
            double d0 = Map.CenterDistance(from, z) * scale;
            if (d0 > max || (seaSeen[z] == seaGen && seaDist[z] <= d0)) continue;
            seaSeen[z] = seaGen; seaDist[z] = d0;
            queue.Enqueue(z, d0);
        }
        while (queue.TryDequeue(out int z, out double dz))
        {
            if (seaDist[z] < dz) continue;
            foreach (int v in Map.Provinces[z].Neighbors)
            {
                double nd = dz + Map.CenterDistance(z, v) * scale;
                if (nd > max) continue;
                if (Map.Provinces[v].Sea)
                {
                    if (seaSeen[v] == seaGen && seaDist[v] <= nd) continue;
                    seaSeen[v] = seaGen; seaDist[v] = nd;
                    queue.Enqueue(v, nd);
                }
                else if (v != from)
                {
                    if (portSeen[v] != seaGen) { portSeen[v] = seaGen; portDist[v] = nd; reached.Add(v); }
                    else if (nd < portDist[v]) portDist[v] = nd;
                }
            }
        }
        reached.Sort();
        double decay = Math.Max(0.1, dd.VoyageDecayDays), cum = 0;
        var links = new PortLink[reached.Count];
        for (int k = 0; k < links.Length; k++)
        {
            int p = reached[k];
            double size = Data.Terrains[Map.Provinces[p].TerrainIndex].PopCapacity * areaNorm[p];
            cum += Math.Exp(-portDist[p] / decay) * Math.Max(0.1, size);
            links[k] = new PortLink(p, (float)portDist[p], cum);
        }
        portLinks[from] = links;
        return links;
    }

    // ------------------------------------------------------------------ armies

    int FindArmyInfection(int armyId, int disease)
    {
        var list = Epi.Armies;
        int lo = 0, hi = list.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            var x = list[mid];
            int c = x.ArmyId != armyId ? x.ArmyId.CompareTo(armyId) : x.Disease.CompareTo(disease);
            if (c == 0) return mid;
            if (c < 0) lo = mid + 1; else hi = mid - 1;
        }
        return ~lo;
    }

    void InfectArmy(Army a, int d, DiseaseDef def)
    {
        int i = FindArmyInfection(a.Id, d);
        if (i >= 0) return;
        Epi.Armies.Insert(~i, new ArmyInfection { ArmyId = a.Id, Disease = d, Until = State.Day + def.ArmyCarryDays });
        diseaseChanged = true;
    }

    /// <summary>Armies are created with rising ids and never reordered, so the list is sorted; fall back to a scan if not.</summary>
    Army? FindArmySorted(int id)
    {
        var list = State.Armies;
        int lo = 0, hi = list.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            int c = list[mid].Id.CompareTo(id);
            if (c == 0) return list[mid];
            if (c < 0) lo = mid + 1; else hi = mid - 1;
        }
        return FindArmy(id);
    }

    void StepArmyInfections()
    {
        var list = Epi.Armies;
        bool removed = false;
        for (int k = 0; k < list.Count; k++)
        {
            var inf = list[k];
            var def = Data.Diseases[inf.Disease];
            var a = FindArmySorted(inf.ArmyId);
            if (a == null || a.Removed || State.Day >= inf.Until) { inf.Until = int.MinValue; removed = true; continue; }
            if ((State.Day + inf.ArmyId) % def.StepDays != 0) continue;
            double lost = a.Men * (1 - Math.Exp(-def.ArmyDailyMortality * def.StepDays));
            a.Men -= lost;
            inf.MenLost += lost;
            int p = a.Location;
            if (def.ArmySeed > 0 && !Map.Provinces[p].Sea && outbreakAt[inf.Disease][p] == null)
            {
                double lam = def.ArmySeed * a.Men / 1000.0 * def.StepDays;
                if (DRng.Chance(1 - Math.Exp(-lam))) Seed(inf.Disease, p, OutbreakRoute.Army, -1, def.SeedPeople, false);
            }
        }
        if (removed) { list.RemoveAll(x => x.Until == int.MinValue); diseaseChanged = true; }
    }

    /// <summary>Diseases an army carries now (for the UI).</summary>
    public IEnumerable<ArmyInfection> InfectionsOf(int armyId)
    {
        foreach (var x in Epi.Armies)
            if (x.ArmyId == armyId) yield return x;
    }

    // ------------------------------------------------------------------ monthly and yearly

    void MonthlyDisease()
    {
        // Who can catch it again: round two's cohort, or round one's clock (DiseaseCohort.cs).
        for (int d = 0; d < Data.Diseases.Count; d++) { StepImmunity(d); StepCarrierStocks(d); }
        diseaseChanged = true;
        ChargeQuarantine();
    }

    void YearlyDisease()
    {
        for (int d = 0; d < Data.Diseases.Count; d++)
        {
            var def = Data.Diseases[d];
            var ds = Epi.Diseases[d];
            if (!ds.Established && def.ArrivalChanceYearly > 0)
            {
                // Both draws from the derived stream, so the day the pandemic arrives is the same in both arms of
                // an experiment. Where it lands still follows the world's own trade (ArrivalSite).
                var ar = Data.DiseaseDefines.OwnRandomStream && Epi.Own != null ? ArrivalRng(d) : State.Rng;
                if (ar.Chance(def.ArrivalChanceYearly))
                {
                    // Off, the draws keep their old order (the site first, then the day) so the shared stream is as it was.
                    bool own = ReferenceEquals(ar, State.Rng) == false;
                    int day = own ? State.Day + ar.Next(365) : 0;
                    int site = ArrivalSite(d);
                    if (!own) day = State.Day + ar.Next(365);
                    if (site >= 0) Schedule(day, EventKind.DiseaseIntroduction, d + 256 * (int)OutbreakRoute.Outside, site);
                }
            }
            // Round two, stage 3: it comes back from the places it continued in, by contact (DiseaseReturn.cs).
            if (ds.Established && YearlyReturn(d)) continue;
            if (ds.Established && def.ReservoirPerYear > 0)
            {
                int k = Poisson(def.ReservoirPerYear);
                for (int j = 0; j < k; j++)
                {
                    // Endemic diseases flare up anywhere people crowd together; plague comes back by trade from
                    // beyond the map or from places it has struck before (rats and fleas).
                    int site = def.Endemic ? PickSite(allLand, false)
                        : DRng.Chance(0.5) ? ArrivalSite(d)
                        : PickStruckBefore(d);
                    if (site >= 0) Schedule(State.Day + DRng.Next(365), EventKind.DiseaseIntroduction, d + 256 * (int)OutbreakRoute.Reservoir, site);
                }
            }
        }
    }

    /// <summary>Where an introduction from beyond the map lands: the disease's arrival sites; for "regions", an origin
    /// region by weight, then one of its provinces by population (reservoirs lie among the herds, not in ports).</summary>
    int ArrivalSite(int d)
    {
        var def = Data.Diseases[d];
        if (def.ArrivalSites == "regions" && regionSites[d] is { } regions)
        {
            double total = 0;
            for (int r = 0; r < regions.Length; r++) if (regions[r].Length > 0) total += Math.Max(0, def.ArrivalRegions[r].Weight);
            if (total > 0)
            {
                double x = DRng.NextDouble() * total;
                for (int r = 0; r < regions.Length; r++)
                {
                    if (regions[r].Length == 0) continue;
                    x -= Math.Max(0, def.ArrivalRegions[r].Weight);
                    if (x < 0 || r == regions.Length - 1) return PickSite(regions[r], false);
                }
            }
        }
        return PickSite(def.ArrivalSites == "anywhere" ? allLand : def.ArrivalSites == "ports" ? allPorts : edgePorts, true);
    }

    /// <summary>Weighted pick: by trading pops (ports) or by population.</summary>
    int PickSite(int[] candidates, bool byTrade)
    {
        if (candidates.Length == 0) return -1;
        double total = 0;
        foreach (int p in candidates) total += (byTrade ? TradePop(p) : TotalPop(p)) + 0.001;
        double r = DRng.NextDouble() * total;
        foreach (int p in candidates)
        {
            r -= (byTrade ? TradePop(p) : TotalPop(p)) + 0.001;
            if (r < 0) return p;
        }
        return candidates[^1];
    }

    int PickStruckBefore(int d)
    {
        var last = Epi.Diseases[d].LastStart;
        double total = 0;
        foreach (int p in allLand) if (last[p] != NeverDay) total += TotalPop(p) + 0.001;
        if (total <= 0) return PickSite(edgePorts, true);
        double r = DRng.NextDouble() * total;
        foreach (int p in allLand)
        {
            if (last[p] == NeverDay) continue;
            r -= TotalPop(p) + 0.001;
            if (r < 0) return p;
        }
        return -1;
    }

    void OnDiseaseIntroduction(in ScheduledEvent e)
    {
        if (Data.Diseases.Count == 0) return;
        EnsureDiseases();
        int d = e.A & 255, p = e.B;
        var route = (OutbreakRoute)(e.A >> 8);
        if (d >= Data.Diseases.Count || p < 0 || p >= Map.Count) return;
        var def = Data.Diseases[d];
        var ds = Epi.Diseases[d];
        bool firstEver = ds.FirstArrivalDay < 0;
        if (route == OutbreakRoute.Outside && Map.Provinces[p].Coastal && ControlsStop(p)) return;
        // A ship that brings it from outside takes hold where it lands: whether it could have in that month and at that
        // harbour depended on the season and on the trade there, which moves with whatever else is switched on, and the
        // year the pandemic arrives must not (own_random_stream). The outbreak's course is the model's, as before.
        bool landsForSure = route == OutbreakRoute.Outside && Data.DiseaseDefines.OwnRandomStream && Epi.Own != null;
        var o = Seed(d, p, route, -1, route == OutbreakRoute.Outside ? def.ArrivalPeople : def.SeedPeople, landsForSure, true);
        if (o != null && firstEver && !def.Endemic)
            Post(MessageKind.Major, $"A ship from beyond the known world has brought the {def.Name} to {ProvinceName(p)}" +
                                    (o.Country >= 0 ? $" in {CountryName(o.Country)}." : "."), o.Country >= 0 ? new[] { o.Country } : Array.Empty<int>());
        if (o != null && firstEver && !def.Endemic) ChronicleTag("plague", Importance.Great, new[] { p });
    }

    // ------------------------------------------------------------------ quarantine

    public bool IsQuarantined(int country) => Epi.Quarantine.BinarySearch(country) >= 0;

    /// <summary>Monthly cost of quarantining a country's ports.</summary>
    public double QuarantineCost(int country)
    {
        int ports = 0;
        foreach (int p in ProvincesOf(country)) if (Map.Provinces[p].Coastal) ports++;
        return ports * Data.DiseaseDefines.QuarantineCostPerPort;
    }

    public string? CannotQuarantine(int c, bool on)
    {
        if (c < 0 || c >= State.Countries.Count || !State.Countries[c].Alive) return "Invalid country";
        if (on && QuarantineCost(c) <= 0) return "No ports to close";
        if (on && State.Countries[c].Treasury < QuarantineCost(c)) return $"Not enough gold (need {QuarantineCost(c):F1} a month)";
        return null;
    }

    CommandResult DoSetQuarantine(SetQuarantineCmd q)
    {
        int i = Epi.Quarantine.BinarySearch(q.Country);
        if (q.On == i >= 0) return CommandResult.Done();
        var why = CannotQuarantine(q.Country, q.On);
        if (why != null) return CommandResult.Fail(why);
        if (q.On) Epi.Quarantine.Insert(~i, q.Country);
        else Epi.Quarantine.RemoveAt(i);
        DiseaseVersion++;
        return CommandResult.Done(q.On ? "Ports quarantined" : "Quarantine lifted");
    }

    /// <summary>Whether an epidemic (not an endemic disease) is running in a port that ships from one of the
    /// country's ports reach within <paramref name="maxDays"/>, or in one of its own ports.</summary>
    public bool SeaThreat(int c, double maxDays)
    {
        if (Data.Diseases.Count == 0) return false;
        EnsureDiseases();
        foreach (int p in ProvincesOf(c))
        {
            if (!Map.Provinces[p].Coastal) continue;
            for (int d = 0; d < Data.Diseases.Count; d++)
            {
                if (Data.Diseases[d].Endemic || Epi.Active.Count == 0) continue;
                var at = outbreakAt[d];
                if (at[p] != null) return true;
                foreach (var l in ShipLinks(p))
                    if (l.Days <= maxDays && at[l.Province] != null) return true;
            }
        }
        return false;
    }

    /// <summary>AI: quarantine the ports while an epidemic is a short sail away, if the country can afford it.</summary>
    public void AiConsiderQuarantine(int c)
    {
        // Round two, stage 4: the cost is the guards' gold and the customs given up while the ships are held
        // (DiseaseControls.cs). A realm that lives by its harbours pays far more for closing them than one that
        // does not, which is the trade-off the decision is supposed to be about.
        double cost = QuarantineCost(c) + ControlCustomsForgone(c);
        bool on = IsQuarantined(c);
        if (cost <= 0 && !on) return;
        var country = State.Countries[c];
        var dd = Data.DiseaseDefines;
        bool affordable = cost <= dd.QuarantineAiMaxIncomeShare * Math.Max(0, country.LastIncome) && country.Treasury >= (on ? 0 : 3 * cost);
        bool want = affordable && SeaThreat(c, dd.QuarantineThreatDays);
        if (want != on) Execute(new SetQuarantineCmd(c, want));
    }

    void ChargeQuarantine()
    {
        for (int k = Epi.Quarantine.Count - 1; k >= 0; k--)
        {
            int c = Epi.Quarantine[k];
            if (c < 0 || c >= State.Countries.Count || !State.Countries[c].Alive) { Epi.Quarantine.RemoveAt(k); continue; }
            Pay(Holder.Crown(c), CapitalMarket(c), MoneyCause.Quarantine, QuarantineCost(c)); // the ledger (MoneyLedger*.cs): off, as before
            // Round two, stage 4: a month of holding ships and guarding a line is a month of learning how
            // (DiseaseControls.cs).
            LearnControls(c);
        }
    }
}
