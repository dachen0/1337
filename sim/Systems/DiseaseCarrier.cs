using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// A disease with a carrier (docs/design/disease.md "The carrier"; research docs/research/epidemics.md "The carrier").
///
/// Until now every disease passed from person to person within a crowd, limited by who was left to catch it. The sources
/// do not say that of the second plague pandemic: whatever carried it (rats and their fleas, or human fleas and lice: Dean
/// et al. 2018 fit the second to nine European outbreaks, and R0 of 1.5 to 1.9; Keeling and Gilligan 2000 keep it in rat
/// populations with human epidemics about every decade), it moved at 1 to 4 km a day in 1347 where the third pandemic's
/// rat plague moved 12 to 15 km a year, it grew and stopped with the weather (growth positive between 11.7 and 21.5
/// degrees C, best at 17.3, none observed below 4 or above 26: Krauer, Viljugrein and Dean 2021), and a place struck once
/// was safe until what carried it had recovered.
///
/// So here a disease may have a carrier: a stock in each part of a province, a share of a full stock that what feeds it
/// can hold (the town's housing, the country's stored grain: ploughed land). The carrier is infected by its own, by the
/// infected people who bring it, and by the loads that carry it; the weather of the place and month sets how fast
/// (the window); infected carriers die within days and take the stock down, which recovers at its own rate; and
/// people are infected by infected carriers, not by one another. The epidemic therefore builds for weeks after an
/// arrival, stops when the carrier is gone or the weather turns, and cannot return until the stock has recovered.
///
/// Diseases with no carrier in the data (carrier_r0 0) do not touch any of this.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>The disease is held by a carrier: its data names one, the switch is on and the split is.</summary>
    bool CarrierOn(DiseaseDef def) => def.CarrierR0 > 0 && Data.DiseaseDefines.Carrier && SplitOn;

    /// <summary>Per good, how much of a load of it carries the carrier by road (named kinds of load; "people" adds to all).</summary>
    double[]? CarrierLoadWeights()
    {
        var defs = Data.Diseases;
        for (int d = 0; d < defs.Count; d++)
        {
            if (!CarrierOn(defs[d])) continue;
            var w = new double[Data.Goods.Count];
            double people = defs[d].CarrierBy.GetValueOrDefault("people");
            for (int g = 0; g < w.Length; g++) w[g] = people + defs[d].CarrierBy.GetValueOrDefault(Data.Goods[g].Id);
            return w;
        }
        return null;
    }

    /// <summary>
    /// The weather's say on the carrier's growth, 0..1 (1 at the best temperature): the month's mean temperature of the
    /// place (this year's anomaly with the climate on) against the window. Growth is exactly one at the window's second
    /// and fourth values, so the multiplier there is 1 / R0. A stock grows as R0 times the window while it is under what feeds it, and a part's force on people is that stock (what feeds it sets how large).
    /// </summary>
    public double CarrierWindow(DiseaseDef def, int p) => CarrierWindow(def, p, Date.Month, true);

    /// <summary>The window of a given month; <paramref name="anomaly"/> false reads the normal temperature (for tools).</summary>
    public double CarrierWindow(DiseaseDef def, int p, int month, bool anomaly) => WindowOf(def.CarrierWindowC, def.CarrierR0, p, month, anomaly);

    /// <summary>A five-value window read at the month's temperature (1 if the list is empty or the R0 is not above 0).</summary>
    double WindowOf(List<double> w, double r0, int p, int month, bool anomaly)
    {
        if (w.Count < 5 || r0 <= 0) return 1;
        double t = MonthTemp(p, month) + (anomaly ? SeasonAnomaly(p, month).Temp : 0);
        double edge = 1 / r0;
        if (t <= w[0] || t >= w[4]) return 0;
        if (t < w[1]) return edge * (t - w[0]) / Math.Max(1e-9, w[1] - w[0]);
        if (t < w[2]) return edge + (1 - edge) * (t - w[1]) / Math.Max(1e-9, w[2] - w[1]);
        if (t < w[3]) return 1 - (1 - edge) * (t - w[2]) / Math.Max(1e-9, w[3] - w[2]);
        return edge * (w[4] - t) / Math.Max(1e-9, w[4] - w[3]);
    }

    /// <summary>What the town's housing and the country's stored grain can feed, as a share of a full stock.</summary>
    (double Town, double Country) CarrierFeed(DiseaseDef def, int p, double townPeople)
    {
        if (def.CarrierPerHousehold)
        {
            // Per household: a town household is housed and stores, whatever the town's size; a country household stores grain
            // by the share of its farmland that is under the plough (herders and foragers have little).
            double kt = townPeople >= MinTown ? 1 : 0, kc = 1;
            if (SettlementOn)
            {
                double ar = Sett.Arable[p], pa = Sett.Pasture[p];
                kc = ar + pa > 0 ? ar / (ar + pa) : 0;
            }
            return (kt, kc);
        }
        double kT = townPeople > 0 ? Math.Clamp(townPeople / Math.Max(1e-6, def.CarrierTownFeedPeople), 0, 1) : 0;
        double kC = 1;
        if (SettlementOn)
        {
            double area = Math.Max(1e-6, Map.AreaKm2(p));
            kC = Math.Clamp(Sett.Arable[p] * 10.0 / area / Math.Max(1e-6, def.CarrierCountryFeedArable), 0, 1);
        }
        return (kT, kC);
    }

    /// <summary>A diagnostic reading for tools: what a province's town and country can feed now, and the town's people.</summary>
    public (double Town, double Country, double TownPeople) CarrierFeedNow(int disease, int p)
    {
        double t = TownPeople(p);
        var (kT, kC) = CarrierFeed(Data.Diseases[disease], p, t);
        return (kT, kC, t);
    }

    /// <summary>For tools: the window of a disease that takes its season from one (season_window_c), 1 where it has none.</summary>
    public double SeasonWindowNow(DiseaseDef def, int p, int month, bool anomaly) =>
        def.SeasonWindowC.Count >= 5 ? WindowOf(def.SeasonWindowC, def.Transmission * def.DaysInfectious, p, month, anomaly) : 1;

    /// <summary>For tools: the stock now in a province's town and country (0 before any carried outbreak) and the ploughed share of its land.</summary>
    public (double Town, double Country, double Ploughed) CarrierStockNow(int disease, int p)
    {
        var ds = Epi.Diseases[disease];
        double t = ds.CarrierTown != null && p < ds.CarrierTown.Length ? ds.CarrierTown[p] : 0;
        double c = ds.CarrierCountry != null && p < ds.CarrierCountry.Length ? ds.CarrierCountry[p] : 0;
        double pl = SettlementOn ? Sett.Arable[p] * 10.0 / Math.Max(1e-6, Map.AreaKm2(p)) : 0;
        return (t, c, pl);
    }

    /// <summary>The stocks, made when a carried outbreak first begins (so a new game's state is as it was): full where fed.</summary>
    void EnsureCarrierStocks(DiseaseDef def, DiseaseState ds)
    {
        int n = Map.Count;
        if (ds.CarrierTown != null && ds.CarrierTown.Length == n && ds.CarrierCountry != null && ds.CarrierCountry.Length == n) return;
        ds.CarrierTown = new double[n];
        ds.CarrierCountry = new double[n];
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            var (kT, kC) = CarrierFeed(def, p, TownPeople(p));
            ds.CarrierTown[p] = kT;
            ds.CarrierCountry[p] = kC;
        }
    }

    /// <summary>A month of recovery of every stock towards what feeds it (and down to it where the feed has fallen).</summary>
    void StepCarrierStocks(int d)
    {
        var def = Data.Diseases[d];
        var ds = Epi.Diseases[d];
        if (!CarrierOn(def) || ds.CarrierTown == null || ds.CarrierCountry == null) return;
        double rate = 1 - Math.Exp(-1.0 / (12 * Math.Max(0.1, def.CarrierRecoveryYears)));
        for (int p = 0; p < ds.CarrierTown.Length; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            // A stock does not recover while its outbreak is still in the place: it recovers after.
            if (OutbreakAt(d, p) != null) continue;
            var (kT, kC) = CarrierFeed(def, p, TownPeople(p));
            double t = ds.CarrierTown[p], c = ds.CarrierCountry[p];
            ds.CarrierTown[p] = t > kT ? kT : t + (kT - t) * rate;
            ds.CarrierCountry[p] = c > kC ? kC : c + (kC - c) * rate;
        }
    }

    /// <summary>One step of a part's carriers: infected ones grow by their own and die within days (taking the stock down).</summary>
    (double Q, double C) StepCarrierPart(DiseaseDef def, double window, double q, double c, double fromPeople, double dt)
    {
        double tau = Math.Max(0.5, def.CarrierDays);
        double rate = c <= 0 ? -1 / tau
            : def.CarrierDensityDependent ? (def.CarrierR0 * window * Math.Max(0, c - q) - 1) / tau
            : def.CarrierR0 / tau * window * Math.Max(0, 1 - q / c) - 1 / tau;
        double qn = q * Math.Exp(rate * dt) + def.CarrierFromPeople * fromPeople * dt;
        qn = Math.Min(qn, c);
        double died = (q + qn) / 2 * dt / tau;
        double cn = Math.Max(0, c - died);
        return (Math.Min(qn, cn), cn);
    }

    /// <summary>The two parts of a carried outbreak at its start: the gate is the carrier's (growth of one or more).</summary>
    bool CarrierSeedAllowed(DiseaseDef def, DiseaseState ds, int p, bool inTown, double nT, bool force, out double q0)
    {
        q0 = 0;
        EnsureCarrierStocks(def, ds);
        double c = inTown ? ds.CarrierTown![p] : ds.CarrierCountry![p];
        if (def.CarrierStructured)
        {
            if (!force && def.CarrierR0 * CarrierWindow(def, p) * c < 1) return false;
            double h = Math.Max(1, (inTown ? nT : Math.Max(0, TotalPop(p) - nT)) * 1000 / def.CarrierHouseholdPeople);
            q0 = 1 / h;   // one household
            return true;
        }
        if (def.CarrierDensityDependent) { if (!force && def.CarrierR0 * CarrierWindow(def, p) * c < 1) return false; }
        else if (!force && (def.CarrierR0 * CarrierWindow(def, p) < 1 || c < 0.02)) return false;
        q0 = Math.Min(def.CarrierSeed, c);
        return true;
    }

    /// <summary>
    /// A part as its households (carrier_structured). The epizootic invades households as a front: with R of the carrier at a
    /// household (R0 x window x stock) above one it advances one household spacing per (R - 1) generations, so the share
    /// invaded grows as the front's area; an invaded household burns out after one generation (carrier_days) and its stock is
    /// spent. Returns the active share, the invaded share, and the share burnt out this step. With the window shut
    /// (R under one) the active households wait: nothing advances and nothing burns out (an assumption with no source: it
    /// is what lets a town's epidemic stop for the winter and go on in spring from its own carriers).
    /// </summary>
    (double A, double F, double Spent) StepHouseholds(DiseaseDef def, double window, double peopleThousands, double feed, double a, double f, double dt)
    {
        double h = Math.Max(1, peopleThousands * 1000 / def.CarrierHouseholdPeople);
        double gen = Math.Max(0.5, def.CarrierDays);
        double r = def.CarrierR0 * window * feed;
        bool open = r >= 1;
        double fn = f;
        if (open && f < 1)
        {
            double v = (r - 1) / gen;   // household spacings a day
            fn = Math.Min(1, f + 2 * Math.Sqrt(Math.PI * Math.Max(f, 1 / h) / h) * v * dt);
        }
        double decay = open ? 1 - Math.Exp(-dt / gen) : 0;
        double spent = a * decay;
        return (Math.Max(0, a + (fn - f) - spent), fn, spent);
    }

    /// <summary>The force on a part's people from the routes that run among people (not gated by the carrier's window).</summary>
    (double Town, double Country) PeopleRouteForce(DiseaseDef def, int p, double nC, double iMixT, double iMixC)
    {
        if (def.PeopleRoutes.Count == 0) return (0, 0);
        var (fT, fC) = PartFactors(def, p, nC);
        double t = 0, c = 0;
        foreach (var r in def.PeopleRoutes)
        {
            double w = WindowOf(r.WindowC, r.R0, p, Date.Month, true);
            double b = r.R0 / Math.Max(0.5, def.DaysInfectious) * w;
            t += b * fT * iMixT; c += b * fC * iMixC;
        }
        return (t, c);
    }

    /// <summary>Whether a route among people alone could start an outbreak in a part: its R at the part's crowding and the susceptible share, one or more.</summary>
    bool PeopleRouteSeeds(DiseaseDef def, int p, double nC, bool inTown, double sp)
    {
        if (def.PeopleRoutes.Count == 0) return false;
        var (fT, fC) = PartFactors(def, p, nC);
        foreach (var r in def.PeopleRoutes)
            if (r.R0 * WindowOf(r.WindowC, r.R0, p, Date.Month, true) * (inTown ? fT : fC) * sp >= 1) return true;
        return false;
    }
}
