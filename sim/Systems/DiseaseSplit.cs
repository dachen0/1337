using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// A province's people for an outbreak in two parts, town and country (docs/design/disease.md "Town and country";
/// research docs/research/epidemics.md "Town and country").
///
/// The diagnosis it answers: sickness arrives along the roads and the ships at a town, and the receiving province
/// refused it, because its threshold divided its people by the whole province. In steppe and desert, and to a degree
/// everywhere, people do not live spread over a province. They live in a town and its oasis or valley, in villages on
/// the ploughed land, or in camps on the grass. So a province has two parts here, each with its own people, immune and
/// sick and its own crowding:
///
/// - the town: the trading class's people (burghers; <c>trade_classes</c>), at what a town is (town_density_per_km2),
/// - the country: everyone else, over the land they actually use (settlement's arable and pasture, in kha). Villagers
///   on ploughed land are crowded; herders over grass are thin, and stay thin: a sickness of this kind did not sustain
///   itself among dispersed camps.
///
/// Contact within a province is close between the two (a share of each townsman's contacts is with the country:
/// market days), balanced so that the contacts one side gives the other receives. Between provinces, the roads and
/// ships (and a traveller from a town) arrive at the town; neighbour contact from the country joins country to country.
///
/// It is one structure with round two's: the province's immune stock stays <see cref="DiseaseState.Immune"/>, and the
/// town's part of it is <see cref="DiseaseState.TownImmune"/> (the country's is the rest); the sick are two stocks in
/// the outbreak. Everything outside this file reads the whole-province numbers, which are kept.
///
/// What it does not do: grow towns, move people between town and country, or give towns a death rate of their own.
/// Those are the towns' and the family designs'. A part's people come from the pop classes as they are.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>The split is on: its own switch, with the stages it stands on (cohort immunity, present numbers).</summary>
    bool SplitOn
    {
        get
        {
            var dd = Data.DiseaseDefines;
            return dd.TownCountry && dd.PresentNumbers && dd.CohortImmunity;
        }
    }

    /// <summary>Thousands of people living as townspeople: the trading classes' pops, or the town record's people
    /// where towns are on (Urban.cs).</summary>
    public double TownPeople(int p)
    {
        if (UrbanOn) return UrbanPeople(p);
        if (tradeWeight.Length != Data.PopClasses.Count) EnsureDiseases();
        double t = 0;
        foreach (var g in State.Provinces[p].Pops)
            if (tradeWeight[g.Class] > 0) t += g.Size;
        return t;
    }

    /// <summary>
    /// With the town record on (Urban.cs): the part's dead from each pop by its people in that part (the class's town
    /// share, or the rest) and the class's mortality, at most 95% of the pop's people in the part.
    /// </summary>
    double KillUrbanPart(Outbreak o, int p, double dead, int part)
    {
        var pops = State.Provinces[p].Pops;
        var cm = classMortality[o.Disease];
        double In(PopGroup g) { double s = UrbanClassShare(p, g.Class); return g.Size * (part == 1 ? s : 1 - s); }
        double w = 0;
        foreach (var g in pops) w += In(g) * cm[g.Class];
        if (w <= 0) return 0;
        double k = dead / w, total = 0;
        if (o.DeathsByClass.Length < cm.Length) o.DeathsByClass = Resized(o.DeathsByClass, cm.Length, 0.0);
        foreach (var g in pops)
        {
            double inPart = In(g);
            if (inPart <= 0) continue;
            double x = Math.Min(inPart * 0.95, inPart * cm[g.Class] * k);
            g.Size -= x;
            o.DeathsByClass[g.Class] += x;
            total += x;
        }
        PopAccount?.AddDisease(o.Disease, p, -total);
        if (FamilyOn) FamilyEpidemicKill(o, p, total);
        return total;
    }

    /// <summary>Smallest town (thousands) that is a part of its own; below it everyone is country.</summary>
    const double MinTown = 0.05;

    /// <summary>The land the country's people use, in km2: arable and pasture where settlement is on, else a share of the area.</summary>
    double CountryKm2(int p)
    {
        double area = Map.AreaKm2(p);
        double used = SettlementOn
            ? (Sett.Arable[p] + Sett.Pasture[p]) * 10.0
            : area * Data.DiseaseDefines.CountryUsedShare;
        return Math.Max(used, area * 0.05);
    }

    /// <summary>People per km2 of used land in the reference province (the one the density rule's reference people describe).</summary>
    double ReferenceUsedDensity(DiseaseDef def)
    {
        var dd = Data.DiseaseDefines;
        double reference = dd.DensityReferencePeople > 0 ? dd.DensityReferencePeople : def.ReferenceCapacity * def.ReferenceCrowding;
        double meanKm2 = Math.Max(1, Map.MeanLandArea * Map.KmPerPixel * Map.KmPerPixel);
        return Math.Max(1e-6, reference * 1000 / (meanKm2 * Math.Clamp(dd.CountryUsedShare, 0.05, 1)));
    }

    /// <summary>
    /// Transmission multipliers for the town and for the country, from their own crowding and the province's want.
    /// Both go through the same density rule as the whole province did (exponent, bounds).
    /// </summary>
    public (double Town, double Country) PartFactors(DiseaseDef def, int p, double nCountry)
    {
        var dd = Data.DiseaseDefines;
        double reference = ReferenceUsedDensity(def);
        double want = 1 + dd.PovertyTransmission * Math.Clamp(Want(p), 0, 1);
        // towns (Urban.cs): the record's derived density (town_density_fixed_km2 above zero holds it, for comparison)
        double townDensity = !UrbanOn ? dd.TownDensityPerKm2 : D.TownDensityFixedKm2 > 0 ? D.TownDensityFixedKm2 : UrbanDensityKm2(p);
        double fT = Math.Clamp(Math.Pow(Math.Max(1e-6, townDensity / reference), def.DensityExponent), def.DensityMin, def.DensityMax);
        double dC = nCountry * 1000 / CountryKm2(p);
        double fC = Math.Clamp(Math.Pow(Math.Max(1e-6, dC / reference), def.DensityExponent), def.DensityMin, def.DensityMax);
        return (fT * want, fC * want);
    }

    /// <summary>The town's and the country's immune stock (thousands), the town's capped by its people.</summary>
    (double Town, double Country) PartImmune(DiseaseState ds, int p, double nT, double nC)
    {
        double all = Math.Min(nT + nC, ds.Immune[p]);
        double t = ds.TownImmune != null ? ds.TownImmune[p] : 0;
        // Immunity that came by another road (people who moved in, a test or a mod setting the stock) and does not fit in
        // the country part is the town's.
        t = Math.Min(Math.Min(Math.Max(t, all - nC), nT), all);
        double c = Math.Min(nC, all - t);
        return (t, Math.Max(0, c));
    }

    /// <summary>A diagnostic reading of one province for tools: the two parts' people, immune, sick and crowding now.</summary>
    public (double TownPeople, double CountryPeople, double TownImmune, double CountryImmune, double TownSick, double CountrySick, double TownFactor, double CountryFactor)
        PartsNow(int disease, int p)
    {
        EnsureDiseases();
        double n = TotalPop(p), nT = TownPeople(p);
        if (nT < MinTown) nT = 0;
        double nC = n - nT;
        var ds = Epi.Diseases[disease];
        var (iT, iC) = PartImmune(ds, p, nT, nC);
        var o = outbreakAt[disease][p];
        var (fT, fC) = PartFactors(Data.Diseases[disease], p, nC);
        return (nT, nC, iT, iC, o?.Split?.TownSick ?? 0, o?.Split?.CountrySick ?? 0, fT, fC);
    }

    /// <summary>One step of an outbreak with two parts. Returns false if it has ended.</summary>
    bool StepSplit(Outbreak o, DiseaseDef def)
    {
        var sp = o.Split!;
        int p = o.Province;
        var ds = Epi.Diseases[o.Disease];
        var dd = Data.DiseaseDefines;
        double n = TotalPop(p);
        if (n < 0.001) { EndOutbreak(o); return false; }
        double nT = TownPeople(p);
        if (nT < MinTown) nT = 0;
        double nC = n - nT;
        double dt = def.StepDays;

        var (immT, immC) = PartImmune(ds, p, nT, nC);
        double sickT = Math.Min(sp.TownSick, nT), sickC = Math.Min(sp.CountrySick, nC);
        double iT = nT > 0 ? sickT / nT : 0, iC = nC > 0 ? sickC / nC : 0;
        double sT = nT > 0 ? Math.Max(0, 1 - iT - immT / nT) : 0;
        double sC = nC > 0 ? Math.Max(0, 1 - iC - immC / nC) : 0;

        double m = nT > 0 ? Math.Clamp(dd.TownCountryContact, 0, 1) : 0;
        double mC = nC > 0 ? Math.Min(1, m * nT / nC) : 0;
        double forceT, forceC;
        if (sp.Carried && ds.CarrierTown != null && ds.CarrierCountry != null)
        {
            // Carried (DiseaseCarrier.cs): people are infected by infected carriers of their own part; infected people bring
            // infected carriers (to their own part, and across it by the market's contacts); the weather sets the pace.
            double window = CarrierWindow(def, p);
            var (kT, kC) = CarrierFeed(def, p, nT);
            double want = 1 + dd.PovertyTransmission * Math.Clamp(Want(p), 0, 1);
            double mixT = (1 - m) * iT + m * iC, mixC = (1 - mC) * iC + mC * iT;
            if (def.CarrierStructured)
            {
                // Households: the front advances in each part; burnt households' stock is spent.
                var (aT, fT2, spT) = nT > 0 ? StepHouseholds(def, window, nT, kT, sp.TownQ, sp.TownF, dt) : (0.0, 1.0, 0.0);
                var (aC, fC2, spC) = StepHouseholds(def, window, nC, kC, sp.CountryQ, sp.CountryF, dt);
                forceT = def.CarrierExposure * want * (sp.TownQ + aT) / 2;
                forceC = def.CarrierExposure * want * (sp.CountryQ + aC) / 2;
                sp.TownQ = aT; sp.TownF = fT2; sp.CountryQ = aC; sp.CountryF = fC2;
                ds.CarrierTown[p] = Math.Max(0, ds.CarrierTown[p] - spT * kT);
                ds.CarrierCountry[p] = Math.Max(0, ds.CarrierCountry[p] - spC * kC);
            }
            else
            {
                var (qT, cT) = StepCarrierPart(def, window, sp.TownQ, Math.Min(ds.CarrierTown[p], kT), mixT, dt);
                var (qC, cC) = StepCarrierPart(def, window, sp.CountryQ, Math.Min(ds.CarrierCountry[p], kC), mixC, dt);
                forceT = def.CarrierExposure * want * (sp.TownQ + qT) / 2;
                forceC = def.CarrierExposure * want * (sp.CountryQ + qC) / 2;
                sp.TownQ = qT; sp.CountryQ = qC;
                ds.CarrierTown[p] = cT; ds.CarrierCountry[p] = cC;
            }
            var (rT, rC) = PeopleRouteForce(def, p, nC, mixT, mixC);
            forceT += rT; forceC += rC;
        }
        else
        {
            var (fT, fC) = PartFactors(def, p, nC);
            double season = def.Transmission * Season(def, p, State.Day);
            forceT = season * fT * ((1 - m) * iT + m * iC);
            forceC = season * fC * ((1 - mC) * iC + mC * iT);
        }
        double newT = sT * (1 - Math.Exp(-forceT * dt)) * nT;
        double newC = sC * (1 - Math.Exp(-forceC * dt)) * nC;
        double rate = 1 - Math.Exp(-dt / def.DaysInfectious);
        double remT = sickT * rate, remC = sickC * rate;
        double cfr = Fatality(def, n, landCap[p]);

        double deadT = KillPops(o, p, remT * cfr, 1);
        double deadC = KillPops(o, p, remC * cfr, 2);
        // A part with no one in it left to die (no town pops) cannot lose any: its sick recover.
        ds.Immune[p] += (remT + remC) * (1 - cfr);
        if (ds.TownImmune != null) ds.TownImmune[p] += remT * (1 - cfr);

        sp.TownSick = Math.Max(0, sickT + newT - remT);
        sp.CountrySick = Math.Max(0, sickC + newC - remC);
        double dead = deadT + deadC;
        double n2 = Math.Max(1e-9, n - dead);
        o.Infected = Math.Max(0, (sp.TownSick + sp.CountrySick) / n2);
        if (o.Infected > o.PeakInfected) { o.PeakInfected = o.Infected; o.PeakDay = State.Day; }
        double nT2 = Math.Max(1e-9, nT - deadT), nC2 = Math.Max(1e-9, nC - deadC);
        if (nT > 0) sp.TownPeak = Math.Max(sp.TownPeak, sp.TownSick / nT2);
        sp.CountryPeak = Math.Max(sp.CountryPeak, sp.CountrySick / nC2);
        o.Cases += newT + newC;
        sp.TownCases += newT; sp.CountryCases += newC;
        o.Deaths += dead;
        sp.TownDeaths += deadT; sp.CountryDeaths += deadC;
        ds.LastToll[p] = o.Pop0 > 0 ? o.Deaths / o.Pop0 : 0;
        AddWaveDeaths(o, def, dead);
        diseaseChanged = true;

        SpreadSplit(o, def, sp, nT2, nC2, dt);

        // A carried outbreak is not over while the carrier is still infected: the weeks before the people fall ill are its first.
        if ((sp.TownSick + sp.CountrySick) * 1000 < def.ExtinctionPeople && (!sp.Carried || sp.TownQ + sp.CountryQ < 1e-3))
        {
            EndOutbreak(o);
            return false;
        }
        return true;
    }

    /// <summary>Seeds neighbours, roads, ports and armies from an outbreak in two parts.</summary>
    void SpreadSplit(Outbreak o, DiseaseDef def, OutbreakSplit sp, double nT, double nC, double dt)
    {
        int p = o.Province, d = o.Disease;
        var pd = Map.Provinces[p];
        var at = outbreakAt[d];
        double townShare = nT > 1e-6 ? sp.TownSick / nT : 0;

        // Overland by neighbours: country to country, and the traders' contacts town to town.
        if (def.LandSpread > 0 && (sp.TownSick > 0 || sp.CountrySick > 0))
        {
            double exportC = def.LandSpread * sp.CountrySick * dt;
            double exportT = def.LandSpread * sp.TownSick * def.TradeContactWeight * dt;
            for (int k = 0; k < pd.Neighbors.Length; k++)
            {
                int nb = pd.Neighbors[k];
                if (Map.Provinces[nb].Sea || at[nb] != null) continue;
                double days = pd.NeighborDays[k];
                if (exportC > 0 && DRng.Chance(1 - Math.Exp(-exportC / days))) { if (Seed(d, nb, OutbreakRoute.Land, p, def.SeedPeople, false) != null) continue; }
                if (exportT > 0 && DRng.Chance(1 - Math.Exp(-exportT / days))) Seed(d, nb, OutbreakRoute.Land, p, def.SeedPeople, false, true);
            }
        }

        // The roads and the ships leave from the town.
        // A carried disease with cargo leaves with the named loads whether or not anyone aboard is sick: the share of the
        // town's households with the carrier active, times the weight of the cargoes that carry it.
        double cargoShare = def.CarrierCargo && sp.Carried ? sp.TownQ * Math.Max(def.CarrierBy.GetValueOrDefault("grain"), 0) : 0;
        double leaveShare = Math.Max(townShare, cargoShare);
        if (dd_TroddenOn(def) && leaveShare > 0) SendTravellers(p, d, def, leaveShare, dt);
        if (def.SeaSpread > 0 && pd.Coastal && leaveShare > 0)
        {
            int voyages = Poisson(def.SeaSpread * leaveShare * nT * dt);
            for (int v = 0; v < voyages; v++) SendShip(p, d, def);
        }

        // Armies camped in the province catch it from whoever is sick.
        double share = o.Infected;
        if (def.ArmyCatch > 0 && share > 0)
        {
            var here = ArmiesAt(p);
            if (here.Count > 0)
            {
                double chance = 1 - Math.Exp(-def.ArmyCatch * share * dt);
                foreach (var a in here)
                    if (FindArmyInfection(a.Id, d) < 0 && DRng.Chance(chance)) InfectArmy(a, d, def);
            }
        }
    }

    /// <summary>For tools: introductions the gate was asked about and those it let take hold (not saved; not forced ones).</summary>
    public long SeedsTried, SeedsTaken;

    bool dd_TroddenOn(DiseaseDef def) => Data.DiseaseDefines.TroddenLinks && def.LandTraffic > 0;

    /// <summary>
    /// The two parts of a new outbreak. A traveller, a ship or a caravan arrives in the town (when the province has one);
    /// a neighbour's country contact and an army reach the country. Returns null when the part cannot take it (the gate:
    /// susceptible share x transmission x season x that part's crowding x days infectious must reach one half).
    /// </summary>
    OutbreakSplit? SplitSeed(DiseaseDef def, DiseaseState ds, int d, int p, double n, double people, bool atTown, bool force, out double i0)
    {
        i0 = 0;
        // Made when the first outbreak with two parts begins, so that a new game's state, and its start hash, are as they were.
        if (ds.TownImmune == null || ds.TownImmune.Length != ds.Immune.Length) ds.TownImmune = new double[ds.Immune.Length];
        double nT = TownPeople(p);
        if (nT < MinTown) nT = 0;
        double nC = n - nT;
        var (immT, immC) = PartImmune(ds, p, nT, nC);
        bool inTown = atTown && nT > 0;
        double np = inTown ? nT : nC;
        if (np <= 0) return null;
        double ip = Math.Min(0.5, people / 1000.0 / np);
        double sp = Math.Max(0, 1 - ip - (inTown ? immT : immC) / np);
        double q0 = 0;
        bool carried = CarrierOn(def);
        if (carried)
        {
            if (!CarrierSeedAllowed(def, ds, p, inTown, nT, force, out q0))
            {
                // The stock route does not start it here; a route among people may (the cold places, DiseaseCarrier.cs).
                EnsureCarrierStocks(def, ds);
                if (!PeopleRouteSeeds(def, p, nC, inTown, sp)) return null;
                q0 = 0;
            }
        }
        else
        {
            var (fT, fC) = PartFactors(def, p, nC);
            if (!force)
            {
                double r = sp * def.Transmission * Season(def, p, State.Day) * (inTown ? fT : fC) * def.DaysInfectious;
                SeedsTried++;
                if (def.SeedTakesByR && Data.DiseaseDefines.Carrier) { if (r <= 1 || !DRng.Chance(1 - 1 / r)) return null; }
                else if (r < 0.5) return null;
                SeedsTaken++;
            }
        }
        var s = new OutbreakSplit
        {
            Carried = carried, TownQ = inTown ? q0 : 0, CountryQ = inTown ? 0 : q0,
            TownF = carried && def.CarrierStructured && inTown ? q0 : 0, CountryF = carried && def.CarrierStructured && !inTown ? q0 : 0,
            TownPop0 = nT, CountryPop0 = nC,
            TownS0 = nT > 0 ? Math.Max(0, 1 - immT / nT) : 0, CountryS0 = nC > 0 ? Math.Max(0, 1 - immC / nC) : 0,
        };
        double sick = ip * np;
        if (inTown) { s.TownSick = sick; s.TownPeak = ip; } else { s.CountrySick = sick; s.CountryPeak = ip; }
        i0 = sick / n;
        return s;
    }
}
