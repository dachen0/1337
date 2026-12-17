using Sim.State;

namespace Sim;

/// <summary>
/// Towns, stage 1: the town record (docs/design/towns_record.md; research docs/research/towns_provisioning.md;
/// data/common/defines/09_towns.json, switch towns_enabled, off).
///
/// Five readers each had their own town: disease's trading people at a fitted density, markets' burghers, wages' 7% of
/// the world, know-how's burghers and the statistics' burghers. This is one record they all read when it is on: for
/// every land province, the town as a part of it with its own people (a share of each class), its built area and so
/// its density, what fed it last year and what was spent in it.
///
/// - **Its people.** The trading classes live there by their trade; at a seat (a living realm's capital, a living
///   lord's seat) the court's and the lords' households do; the church follows the lay people; and the servants,
///   porters and the poor are a share of the migrant class that is the record's own. That share moves each year
///   toward the people the residing households' servants' wages keep at the seat's price of a living, less the town's
///   own trading people without work (they take that work first), and less as the province went hungry (the poor
///   leave first).
///   So a town grows where food reaches and money is spent and shrinks when either fails, and a capital is large
///   because the realm's rent and tax are spent in it.
/// - **What bounds it.** Not the land: with the record on, the land's capacity crowds the country's people only
///   (Economy.cs). The town's people are bounded by what bounds a town: hunger when food does not reach, want of work
///   when money is not spent, and the migrants' share.
/// - **Its area and density.** The start's towns stand at the area that European towns of their size had about 1300
///   (Cesaretti et al. 2016: hectares = 0.119 × people^0.714); a town's area grows toward it when its people outgrow it
///   and never shrinks, so a town emptied by plague is less crowded until it refills. Disease reads the density
///   instead of its fitted 10,000 a km².
/// - **What fed it** (an account, no grain moves here): its own country's surplus over the country's needs, the state's
///   flows (UrbanProvision.cs), and the rest (the market and stores, or hunger).
///
/// Off, nothing is saved and every reader reads what it read before (TownsTests).
/// </summary>
public sealed partial class Simulation
{
    /// <summary>The town record is on (towns_enabled, and the record exists).</summary>
    public bool UrbanOn => D.TownsEnabled && State.Urban != null;

    UrbanState UR => State.Urban!;

    // Each class's role, from the defines (not saved).
    double[] urbanTrade = Array.Empty<double>(), urbanSeat = Array.Empty<double>();
    bool[] urbanFollow = Array.Empty<bool>();
    int urbanMigrant = -1;

    void EnsureUrbanClasses()
    {
        int nc = Data.PopClasses.Count;
        if (urbanTrade.Length == nc) return;
        urbanTrade = new double[nc];
        urbanSeat = new double[nc];
        urbanFollow = new bool[nc];
        foreach (var (id, v) in D.TownClasses) { int c = Data.PopClasses.IndexOf(id); if (c >= 0) urbanTrade[c] = v; }
        foreach (var (id, v) in D.TownSeatClasses) { int c = Data.PopClasses.IndexOf(id); if (c >= 0) urbanSeat[c] = v; }
        foreach (var id in D.TownFollowClasses) { int c = Data.PopClasses.IndexOf(id); if (c >= 0) urbanFollow[c] = true; }
        urbanMigrant = Data.PopClasses.IndexOf(D.TownMigrantClass);
    }

    // ------------------------------------------------------------------ read-outs

    /// <summary>Thousands of people living in the province's town now.</summary>
    public double UrbanPeople(int p)
    {
        var sh = UR.Share;
        int nc = Data.PopClasses.Count, i0 = p * nc;
        double t = 0;
        foreach (var g in State.Provinces[p].Pops) t += g.Size * sh[i0 + g.Class];
        return t;
    }

    /// <summary>Thousands of people living in the province's country (everyone not in its town).</summary>
    public double UrbanCountryPeople(int p) => Math.Max(0, TotalPop(p) - UrbanPeople(p));

    /// <summary>The town's built area, hectares.</summary>
    public double UrbanAreaHa(int p) => UR.AreaHa[p];

    /// <summary>People a km² within the town: its people over its built area (derived; disease reads it).</summary>
    public double UrbanDensityKm2(int p)
    {
        double a = UR.AreaHa[p];
        return a > 0 ? UrbanPeople(p) * 1000 / (a / 100) : 0;
    }

    /// <summary>The province has a town: at least town_min_k thousand people in it.</summary>
    public bool UrbanIsTown(int p) => UrbanOn && UrbanPeople(p) >= D.TownMinK;

    /// <summary>Share of the people of the provinces who live in towns of at least <paramref name="minK"/> thousand.</summary>
    public double UrbanShareOf(IEnumerable<int> provinces, double minK)
    {
        double t = 0, n = 0;
        foreach (int p in provinces)
        {
            if (Map.Provinces[p].Sea) continue;
            double tp = UrbanPeople(p);
            n += TotalPop(p);
            if (tp >= minK) t += tp;
        }
        return n > 0 ? t / n : 0;
    }

    /// <summary>The world's urban share at the last new year (all town people over all people): wages' reference.</summary>
    public double UrbanWorldShare => UR.WorldShare;

    /// <summary>Last year's food of the town by source, thousands of rations: own country, the state's flows, the rest.</summary>
    public (double Own, double Flow, double Other) UrbanFed(int p) => (UR.FedOwn[p], UR.FedFlow[p], UR.FedRest[p]);

    /// <summary>Gold a month spent at the seat by those who reside there, at the last new year.</summary>
    public double UrbanSpending(int p) => UR.Spending[p];

    /// <summary>Thousands of servants and poor the households' wages keep (the migrants' target), at the last new year.</summary>
    public double UrbanMigrantTarget(int p) => UR.MigrantTarget[p];

    /// <summary>The province's mean monthly hunger over last year, as the record read it at the new year.</summary>
    public double UrbanHungerLast(int p) => p < UR.HungerLast.Length ? UR.HungerLast[p] : 0;

    /// <summary>The share of a class's people in the province that live in the town.</summary>
    public double UrbanClassShare(int p, int cls) => UR.Share[p * Data.PopClasses.Count + cls];

    // ------------------------------------------------------------------ the start

    /// <summary>The record at the start: the shares, the area at the fit, the flows from the world's data.</summary>
    void InitUrban()
    {
        if (!D.TownsEnabled) return;
        EnsureUrbanClasses();
        int n = Map.Count, nc = Data.PopClasses.Count;
        var u = new UrbanState
        {
            Share = new double[n * nc], AreaHa = new double[n], HungerSum = new double[n],
            FedOwn = new double[n], FedFlow = new double[n], FedRest = new double[n],
            Spending = new double[n], MigrantTarget = new double[n], HungerLast = new double[n],
        };
        State.Urban = u;
        var seats = UrbanSeats();
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            SetUrbanShares(p, seats[p]);
            u.AreaHa[p] = UrbanFitArea(UrbanPeople(p));
        }
        InitProvision();
        u.WorldShare = UrbanWorldShareNow();
        UrbanSeatMoney(u.Spending, new double[n]);
    }

    /// <summary>Hectares a town of this many thousand people stood on about 1300 (Cesaretti et al. 2016).</summary>
    double UrbanFitArea(double thousands) =>
        thousands > 0 ? D.TownAreaPrefactorHa * Math.Pow(thousands * 1000, D.TownAreaExponent) : 0;

    /// <summary>Provinces that are seats now: a living realm's capital or a living lord's seat.</summary>
    bool[] UrbanSeats()
    {
        var seat = new bool[Map.Count];
        foreach (var c in State.Countries)
            if (c.Alive && c.Capital >= 0 && c.Capital < seat.Length) seat[c.Capital] = true;
        foreach (var l in State.Realm.Lords)
            if (l.End == LordEnd.None && l.Seat >= 0 && l.Seat < seat.Length) seat[l.Seat] = true;
        return seat;
    }

    /// <summary>Every class's town share but the migrants': by trade, at a seat, and the church after the lay people.</summary>
    void SetUrbanShares(int p, bool seat)
    {
        int nc = Data.PopClasses.Count, i0 = p * nc;
        var sh = UR.Share;
        for (int c = 0; c < nc; c++)
        {
            if (c == urbanMigrant || urbanFollow[c]) continue;
            sh[i0 + c] = Math.Clamp(urbanTrade[c] + (seat ? urbanSeat[c] : 0), 0, 1);
        }
        double layTown = 0, lay = 0;
        foreach (var g in State.Provinces[p].Pops)
        {
            if (urbanFollow[g.Class]) continue;
            lay += g.Size;
            layTown += g.Size * sh[i0 + g.Class];
        }
        double follow = lay > 0 ? Math.Clamp(layTown / lay, 0, 1) : 0;
        for (int c = 0; c < nc; c++) if (urbanFollow[c] && c != urbanMigrant) sh[i0 + c] = follow;
    }

    double UrbanWorldShareNow()
    {
        double t = 0, n = 0;
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            t += UrbanPeople(p);
            n += TotalPop(p);
        }
        return n > 0 ? t / n : 0;
    }

    /// <summary>
    /// Gold a month spent at each seat by those who reside there, and the part of it that is servants' wages. Spending:
    /// the realms whose capital it is (court, administration, patronage) and the lords whose seat it is (household and
    /// retinue, as last reckoned). Wages: the crown's household (its court) and the lords' households pay their servants
    /// wealth's household_wages_share (Alice de Bryene's accounts, 1419: wages 18% of the household's spending;
    /// 07_wealth.json). The rest of what the residents spend buys food from the country, and goods and work from the
    /// trading people, whom jobs already count; patronage, the retinue and the officials pay people already of the
    /// seat's classes.
    /// </summary>
    void UrbanSeatMoney(double[] spending, double[] wages)
    {
        Array.Clear(spending);
        Array.Clear(wages);
        foreach (var c in State.Countries)
        {
            if (!c.Alive || c.Capital < 0 || c.Capital >= spending.Length) continue;
            double court = CourtCost(c.Id);
            spending[c.Capital] += court + AdministrationCost(c.Id) + PatronageCost(c.Id);
            wages[c.Capital] += court * D.HouseholdWagesShare;
        }
        foreach (var l in State.Realm.Lords)
        {
            if (l.End != LordEnd.None || l.Seat < 0 || l.Seat >= spending.Length) continue;
            double household = Math.Max(0, l.LastHousehold);
            spending[l.Seat] += household + Math.Max(0, l.LastRetinue);
            wages[l.Seat] += household * D.HouseholdWagesShare;
        }
    }

    // ------------------------------------------------------------------ the month and the year

    /// <summary>Monthly: the hunger the migrants' test reads, the year's record in January, and the states' flows
    /// (UrbanProvision.cs). Runs before the harvest step, so grain delivered this month is eaten this month.</summary>
    void MonthlyUrban()
    {
        if (!UrbanOn) return;
        var u = UR;
        // Last month's hunger (the month's food was eaten after this step ran a month ago).
        for (int p = 0; p < Map.Count; p++)
            if (!Map.Provinces[p].Sea) u.HungerSum[p] += State.Provinces[p].Hunger;
        u.HungerMonths++;
        if (Date.Month == 1) YearlyUrban();
        MonthlyProvision();
    }

    /// <summary>
    /// January (the monthly step): last year's food account; the spending at each seat and the migrants it keeps; the migrants' share a
    /// step toward it; the other shares from the classes' roles and the seats now; the area toward the fit when the
    /// people outgrow it; the world's share.
    /// </summary>
    internal void YearlyUrban()
    {
        if (!UrbanOn) return;
        EnsureUrbanClasses();
        var u = UR;
        int nc = Data.PopClasses.Count;
        var seats = UrbanSeats();
        var flowIn = new double[Map.Count];
        var wages = new double[Map.Count];
        UrbanSeatMoney(u.Spending, wages);
        foreach (var f in u.Flows) if (f.To >= 0) flowIn[f.To] += f.Delivered;
        double months = Math.Max(1, u.HungerMonths);
        if (u.HungerLast.Length != Map.Count) u.HungerLast = new double[Map.Count];
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            var ps = State.Provinces[p];
            double town = UrbanPeople(p), all = TotalPop(p);
            // What the town ate last year by where it came from (an account: the province's food is one stock).
            double need = town * D.FoodNormalRation;
            double own = Math.Clamp(ps.Harvested - (all - town) * D.FoodNormalRation, 0, need);
            double flow = Math.Min(flowIn[p], need - own);
            u.FedOwn[p] = own; u.FedFlow[p] = flow; u.FedRest[p] = Math.Max(0, need - own - flow);

            double hunger = Math.Clamp(u.HungerSum[p] / months, 0, 1);
            u.HungerSum[p] = 0;
            u.HungerLast[p] = hunger;
            if (urbanMigrant >= 0)
            {
                double mig = 0;
                foreach (var g in ps.Pops) if (g.Class == urbanMigrant) mig += g.Size;
                // The people the households' wages keep at the seat's price of a living, less the town's own idle.
                double kept = wages[p] > 0 ? wages[p] / Math.Max(1e-9, BasketCost(p)) : 0;
                double idle = 0;
                if (kept > 0)
                {
                    var j = Jobs(p);
                    for (int c = 0; c < nc; c++) if (urbanTrade[c] > 0) idle += j.Unemployed(c) * urbanTrade[c];
                }
                double target = Math.Clamp(kept - idle, 0, D.TownMigrantMaxShare * mig) * (1 - hunger);
                u.MigrantTarget[p] = target;
                int i = p * nc + urbanMigrant;
                double want = mig > 0 ? target / mig : 0;
                u.Share[i] = Math.Clamp(u.Share[i] + D.TownMigrationRate * (want - u.Share[i]), 0, D.TownMigrantMaxShare);
            }
            SetUrbanShares(p, seats[p]);
            double fit = UrbanFitArea(UrbanPeople(p));
            if (fit > u.AreaHa[p]) u.AreaHa[p] += D.TownBuildingRate * (fit - u.AreaHa[p]);
        }
        u.HungerMonths = 0;
        foreach (var f in u.Flows)
        {
            f.DeliveredLast = f.Delivered; f.ShortLast = f.Short;
            f.Delivered = f.Short = 0;
        }
        u.WorldShare = UrbanWorldShareNow();
        EconomyVersion++;
    }
}
