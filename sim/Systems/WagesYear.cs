using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Wages over time (docs/design/wages.md §3–§7): the monthly land factor and living standards, and once a year (in
/// January) rents, serfdom, land in use, expectations, migration, towns and the lords' manors.
/// </summary>
public sealed partial class Simulation
{
    // ------------------------------------------------------------------ the month

    void MonthlyWages()
    {
        if (!WagesOn) return;
        EnsureWagesLists();
        if (Date.Month == 1) Run("  wages_year", YearlyWages);
        Run("  wages_month", MonthWages);
    }

    void MonthWages()
    {
        var w = Wg;
        int nc = Data.PopClasses.Count;
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            // The land factor the subsistence fill reckons with (Jobs.cs), moved only in steps of fill_factor_step: each
            // move makes every cached match of the province stale.
            double lf = State.Provinces[p].Pops.Count == 0 ? 1 : LandFactor(p);
            if (Math.Abs(lf - w.LandFactor[p]) > D.FillFactorStep * w.LandFactor[p]) w.LandFactor[p] = lf;
            // The commons' demand for crafts and services, likewise in steps.
            double dm = State.Provinces[p].Pops.Count == 0 ? 1 : DemandTarget(p);
            if (Math.Abs(dm - w.Demand[p]) > D.FillFactorStep * w.Demand[p]) w.Demand[p] = dm;
            // This month's terms and welfare ratios; the welfare ratio over the last two years or so, for births and want.
            MonthTerms(p, monthDivision);
            WealthDivision(p, monthDivision); // wealth W1 (Wealth.cs): the bands' income statement
            for (int c = 0; c < nc; c++)
            {
                int i = p * nc + c;
                double now = w.Welfare[i], l = w.Living[i];
                if (now <= 0) continue;
                w.Living[i] = l <= 0 ? now : l + (now - l) * D.LivingMonthly;
            }
        }
    }

    readonly WageDivision monthDivision = new();

    // ------------------------------------------------------------------ living standards (Economy.cs calls these)

    /// <summary>The welfare ratio of a class over the last two years or so (births, deaths and want follow it).</summary>
    public double LivingStandard(int p, int cls)
    {
        if (!WagesOn) return 0;
        int i = p * Data.PopClasses.Count + cls;
        return Wg.Living[i] > 0 ? Wg.Living[i] : Wg.Welfare[i];
    }

    /// <summary>Satisfaction from living standards: what people get against what they expect, and want below the bare-bones line.</summary>
    double WagesSatisfaction(int p, PopGroup g, Breakdown? b)
    {
        if (!WagesOn || p < 0) return 0;
        int c = g.Class, i = p * Data.PopClasses.Count + c;
        double wr = Wg.Welfare[i], exp = Wg.Expected[i];
        if (wr <= 0) return 0;
        double v = 0;
        if (exp > 0)
        {
            double ls = Math.Clamp(D.LivingStandardSatisfaction * Math.Log(wr / exp), -D.LivingStandardCap, D.LivingStandardCap);
            if (Math.Abs(ls) > 1e-4)
            {
                v += ls;
                b?.Pct($"Living standard {Breakdown.Num(wr, 2)} against {Breakdown.Num(exp, 2)} expected", ls);
            }
        }
        double lv = LivingStandard(p, c);
        if (lv < 1 && D.WantSatisfaction != 0)
        {
            double want = D.WantSatisfaction * (1 - lv);
            v += want;
            b?.Pct($"Want: {Breakdown.Num(lv, 2)} of the bare-bones basket", want);
        }
        return v;
    }

    /// <summary>Yearly growth from living standards: births move with the welfare ratio; chronic want kills.</summary>
    double WagesGrowth(int p, PopGroup g, Breakdown? b)
    {
        if (!WagesOn) return 0;
        var (births, want) = LivingGrowthTerms(p, g);
        double wr = LivingStandard(p, g.Class);
        if (Math.Abs(births) > 1e-6) b?.Add($"Living standard {Breakdown.Num(wr, 2)}: {(births > 0 ? "more" : "fewer")} births", births);
        if (want != 0) b?.Add($"Chronic want ({Breakdown.Num(wr, 2)} of the bare-bones basket)", want);
        return births + want;
    }

    /// <summary>
    /// The two yearly growth terms living standards add to a pop group (wages_enabled): births that follow the
    /// two-year welfare ratio, and deaths from chronic want below the bare-bones line (negative). For the population
    /// account in reports; both are zero with wages off.
    /// </summary>
    public (double Births, double Want) LivingGrowthTerms(int p, PopGroup g)
    {
        if (!WagesOn || p < 0) return (0, 0);
        double wr = LivingStandard(p, g.Class);
        if (wr <= 0) return (0, 0);
        // Against the class's own standard at the start (the 1337 population is in balance with it), or the reference
        // where there was none (a class new to the province).
        int i = p * Data.PopClasses.Count + g.Class;
        double start = i < Wg.Start.Length && Wg.Start[i] > 0 ? Wg.Start[i] : D.WelfareReference;
        double births = Math.Clamp(D.WelfareBirths * Math.Log(wr / start), -D.WelfareBirthsCap, D.WelfareBirthsCap);
        double want = wr < 1 ? -D.WantDeaths * (1 - wr) : 0;
        return (births, want);
    }

    /// <summary>
    /// For reports only (the CLI's population account), never state: called with (from, to, thousands) for each move
    /// of people between provinces that wages makes.
    /// </summary>
    public Action<int, int, double>? WagesMigrated;

    // ------------------------------------------------------------------ the year

    void YearlyWages()
    {
        int n = Map.Count, nc = Data.PopClasses.Count;
        var w = Wg;
        var div = new WageDivision();
        // One division per province at the start of the year: every yearly rule reads the same picture.
        var wr = new double[n * nc];
        var employed = new double[n * nc];
        var x = new double[n];
        for (int p = 0; p < n; p++)
        {
            x[p] = 1;
            if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
            Divide(p, div, null);
            x[p] = div.X;
            var j = Jobs(p);
            for (int c = 0; c < nc; c++)
            {
                wr[p * nc + c] = div.Welfare[c];
                employed[p * nc + c] = j.ClassSize[c] > 0 ? j.Employed[c] / j.ClassSize[c] : 1;
            }
            YearlyRent(p, x[p]);
            YearlySerfdom(p, x[p]);
            YearlyLand(p);
            // Expectations drift toward what people get.
            for (int c = 0; c < nc; c++)
            {
                int i = p * nc + c;
                if (div.Size[c] <= 0) continue;
                double e = w.Expected[i];
                w.Expected[i] = e <= 0 ? div.Welfare[c] : e + (div.Welfare[c] - e) * D.ExpectedDrift;
            }
        }
        Migrate(wr, employed);
        DrawToTowns();
        YearlyLords();
        WagesLedger(wr);
        EconomyVersion++;
    }

    static readonly bool wagesLedgerKeys = RegisterWagesLedger();

    static bool RegisterWagesLedger()
    {
        LedgerInfo.Register("real_wage", "Real wages", LedgerUnit.Number, "Economy", "What the realm's peasants keep against a bare-bones basket at local prices (the welfare ratio), in January.");
        LedgerInfo.Register("rent", "Rent a holding", LedgerUnit.Number, "Economy", "The customary rent of a holding in the realm (gold a month per thousand holdings), in January.");
        LedgerInfo.Register("serfdom", "Serfdom", LedgerUnit.Share, "Realm", "Share of the realm's land held in villeinage, in January.");
        LedgerInfo.Register("migrants", "Migrants", LedgerUnit.Thousands, "Economy", "Thousands who moved out of the realm's provinces to better wages during the year.", true);
        return true;
    }

    /// <summary>The realm's real wage, rent and serfdom for the ledger (from the year's first division).</summary>
    void WagesLedger(double[] wr)
    {
        int nc = Data.PopClasses.Count, pc = PeasantClass, n = State.Countries.Count;
        if (pc < 0) return;
        var real = new double[n]; var people = new double[n]; var rent = new double[n]; var holdings = new double[n]; var serf = new double[n];
        for (int p = 0; p < Map.Count; p++)
        {
            var ps = State.Provinces[p];
            int c = ps.Owner;
            if (c < 0 || Map.Provinces[p].Sea || ps.Pops.Count == 0) continue;
            var j = Jobs(p);
            double size = j.ClassSize[pc], k = KeptSlots(p), pop = TotalPop(p);
            real[c] += wr[p * nc + pc] * size;
            people[c] += size;
            rent[c] += Wg.Rent[p] * k;
            holdings[c] += k;
            serf[c] += Wg.Serfdom[p] * pop;
        }
        for (int c = 0; c < n; c++)
        {
            if (!State.Countries[c].Alive || people[c] <= 0) continue;
            Ledger.Set("real_wage", real[c] / people[c], c);
            if (holdings[c] > 0) Ledger.Set("rent", rent[c] / holdings[c], c);
            double pop = 0;
            foreach (int p in ProvincesOf(c)) pop += TotalPop(p);
            if (pop > 0) Ledger.Set("serfdom", serf[c] / pop, c);
        }
    }

    /// <summary>Hands per holding below which the land bears less rent, and the unemployed who bid it up.</summary>
    double RentTarget(int p, double x, Breakdown? b = null)
    {
        double k = KeptSlots(p);
        if (k <= 0) return 0;
        double perHolding = LandOutputRaw(p) / k;
        double s = D.FreeRentShare;
        b?.Base($"Free rent: {Breakdown.Num(s * 100, 0)}% of what a holding makes ({Breakdown.Num(perHolding, 2)})", s * perHolding);
        double f = Math.Pow(Math.Clamp(x, 0, 1), D.RentLandExponent);
        if (f < 1) b?.Pct($"Holdings going begging ({Breakdown.Num(x, 2)} hands per holding)", f - 1);
        var j = Jobs(p);
        double u = 0, size = 0;
        for (int c = 0; c < j.ClassSize.Length; c++)
            if (Data.PopClasses[c].PaysRent) { u += j.Unemployed(c); size += j.ClassSize[c]; }
        double share = size > 0 ? u / size : 0;
        double bid = 1 + D.RentUnemployed * share;
        if (bid > 1) b?.Pct($"Landless bidding for holdings ({Breakdown.Num(share * 100, 0)}% without work)", bid - 1);
        return s * perHolding * f * bid;
    }

    /// <summary>The customary rent moves toward what the land bears: slowly down, faster up.</summary>
    void YearlyRent(int p, double x)
    {
        var w = Wg;
        double target = RentTarget(p, x);
        double r = w.Rent[p];
        if (r <= 0) { w.Rent[p] = target; return; }
        w.Rent[p] = r + (target - r) * (target < r ? D.RentFallRate : D.RentRiseRate);
    }

    /// <summary>
    /// Where peasants can leave, serfdom erodes while land is plentiful; under a lord who binds them it grows. Exit
    /// options: towns near, a holder whose grip is weak, rival holders next door.
    /// </summary>
    void YearlySerfdom(int p, double x)
    {
        var w = Wg;
        double s = w.Serfdom[p];
        var policy = PolicyAt(p);
        if (policy == ManorPolicy.Bind && CanBind(p) == null)
        {
            double grow = D.SerfBindGrowth * (1 - s);
            w.Serfdom[p] = Math.Min(1, s + grow);
            if (grow > 1e-4) w.BoundYear[p] = Date.Year;
            return;
        }
        if (s <= 0) return;
        double sigma = Math.Max(0, 1 - x / D.SerfScarcityX);
        if (sigma <= 0) return;
        double fall = D.SerfErosion * s * sigma * PolicyErosion(policy) * ExitOptions(p);
        w.Serfdom[p] = Math.Max(0, s - fall);
    }

    /// <summary>How easily a villein can go elsewhere (1 = as usual), with its reasons.</summary>
    public double ExitOptions(int p, Breakdown? b = null)
    {
        var ps = State.Provinces[p];
        double v = 1;
        b?.Base("Where a villein can go", 1);
        // Towns near: the burgher share here and next door against the world's.
        double pop = TotalPop(p), town = 0;
        int burghers = Data.PopClasses.IndexOf(D.MarketTownClass);
        bool urban = UrbanOn; // towns (Urban.cs): the town record's people against the world's urban share
        if (urban) town = UrbanPeople(p);
        else foreach (var g in ps.Pops) if (g.Class == burghers) town += g.Size;
        int rivals = 0;
        foreach (int q in Map.Provinces[p].Neighbors)
        {
            if (Map.Provinces[q].Sea) continue;
            var qs = State.Provinces[q];
            double qp = TotalPop(q);
            pop += qp;
            if (urban) town += UrbanPeople(q);
            else foreach (var g in qs.Pops) if (g.Class == burghers) town += g.Size;
            if (qs.Owner != ps.Owner || qs.Holder != ps.Holder) rivals++;
        }
        double share = pop > 0 ? town / pop : 0;
        double t = D.SerfExitTowns * (share / Math.Max(1e-6, urban ? UrbanWorldShare : D.WorldTownShare) - 1);
        t = Math.Clamp(t, -0.5, 1.5);
        v += t;
        if (Math.Abs(t) > 0.005) b?.Add($"Towns near ({Breakdown.Num(share * 100, 0)}% {(urban ? "townspeople" : "burghers")})", t);
        double g0 = Grip(p);
        double gr = D.SerfExitGrip * (0.5 - g0);
        v += gr;
        if (Math.Abs(gr) > 0.005) b?.Add($"The holder's grip ({Breakdown.Num(g0 * 100, 0)}%)", gr);
        double rv = D.SerfExitRivals * rivals;
        v += rv;
        if (rv > 0) b?.Add($"{rivals} neighbouring lands under other holders, competing for tenants", rv);
        return Math.Clamp(v, D.SerfExitMin, D.SerfExitMax);
    }

    /// <summary>Why the holder of a province cannot bind its peasants, or null if it can.</summary>
    public string? CanBind(int p)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) return "No owner";
        var rt = RealmType(ps.Owner);
        if (!rt.BindPeasants) return $"A {rt.Name.ToLowerInvariant()} does not let lords bind peasants to the soil";
        if (ps.Holder < 0) return "The crown does not bind the peasants of its own domain";
        var l = State.Realm.Lords[ps.Holder];
        double g = CrownGripAt(l.Seat);
        if (g >= D.SerfBindGripMax) return $"The crown's grip at the lord's seat ({Breakdown.Num(g * 100, 0)}%) is too strong";
        return null;
    }

    /// <summary>The crown's grip at a province, as if it were domain (from its seats).</summary>
    double CrownGripAt(int p)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) return 0;
        var l = ps.Holder >= 0 ? State.Realm.Lords[ps.Holder] : null;
        double days = l != null ? l.CapitalDays : ps.GripDays;
        return GripFromDays(days);
    }

    /// <summary>Land in use: irrigation decays without hands; over-full land is cleared and settled.</summary>
    void YearlyLand(int p)
    {
        var w = Wg;
        var j = Jobs(p);
        if (j.LandSlots <= 0) return;
        double kept = w.LandKept[p], x = LandPerHand(p);
        if (WagesIrrigated(p) && !ProductionCropsOn) // production moves irrigated land to rain-fed itself (Production.cs)
        {
            if (x < D.IrrigationDecayBelow) kept *= 1 - D.IrrigationDecay;
            else if (x > D.IrrigationRecoverAbove) kept = Math.Min(1, kept * (1 + D.IrrigationRecovery));
        }
        double want = Math.Min(1, j.LandFilled / j.LandSlots);
        if (want > kept && !SettlementOn) kept += (want - kept) * D.LandClearing; // settlement clears land itself (Settlement.cs)
        w.LandKept[p] = Math.Clamp(kept, D.LandKeptMin, 1);
    }

    // ------------------------------------------------------------------ migration

    /// <summary>
    /// People move between neighbouring provinces toward better living (welfare × employment), as far as serfdom and
    /// the holder's grip let them; halved across borders, at most 5% of a province's class a year. Outflow from serf
    /// land is flight. Flows are computed from the start-of-year picture and then applied, so order does not matter.
    /// </summary>
    void Migrate(double[] wr, double[] employed)
    {
        int n = Map.Count, nc = Data.PopClasses.Count;
        var w = Wg;
        Array.Clear(w.Flight);
        var mobility = new double[n];
        var pull = new double[n];
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            var ps = State.Provinces[p];
            mobility[p] = Math.Clamp(1 - D.SerfTether * w.Serfdom[p] * Grip(p), 0, 1);
            pull[p] = ps.Owner >= 0 && CountryWagesOf(ps.Owner).WelcomeSettlersUntil > State.Day ? 1 + D.WelcomeSettlersPull : 1;
        }
        var moves = new List<(int From, int To, int Cls, double Size)>();
        var outflow = new double[n * nc];
        for (int c = 0; c < nc; c++)
        {
            if (!Data.PopClasses[c].PaysRent) continue;
            for (int p = 0; p < n; p++)
            {
                if (Map.Provinces[p].Sea) continue;
                var ps = State.Provinces[p];
                if (ps.Owner < 0 || ps.Controller != ps.Owner) continue;
                double size = 0;
                foreach (var g in ps.Pops) if (g.Class == c) size += g.Size;
                if (size < 0.01) continue;
                double vp = wr[p * nc + c] * employed[p * nc + c];
                if (vp <= 0) continue;
                foreach (int q in Map.Provinces[p].Neighbors)
                {
                    if (Map.Provinces[q].Sea) continue;
                    var qs = State.Provinces[q];
                    if (qs.Owner < 0 || qs.Controller != qs.Owner || qs.Pops.Count == 0) continue;
                    double vq = wr[q * nc + c] * employed[q * nc + c] * pull[q];
                    if (vq <= 0) continue;
                    double gap = Math.Log(vq / vp) - D.MigrationThreshold;
                    if (gap <= 0) continue;
                    double flow = D.MigrationRate * size * mobility[p] * gap;
                    if (qs.Owner != ps.Owner) flow *= D.MigrationBorder;
                    if (flow <= 1e-6) continue;
                    moves.Add((p, q, c, flow));
                    outflow[p * nc + c] += flow;
                }
            }
        }
        // Cap the outflow of each province's class, then move people group by group.
        foreach (var (from, to, c, flow) in moves)
        {
            var ps = State.Provinces[from];
            double size = 0;
            foreach (var g in ps.Pops) if (g.Class == c) size += g.Size;
            double total = outflow[from * nc + c];
            double cap = D.MigrationOutflowMax * size;
            double f = total > cap && total > 0 ? flow * cap / total : flow;
            if (f <= 1e-6 || size <= 0) continue;
            double moved = MovePeople(from, to, c, f / size);
            MoveImmunity(from, to, moved); // epidemics: the movers carry their immunity, newcomers arrive susceptible (DiseaseCohort.cs)
            FamilyMove(from, to, moved); // family stage 2 (FamilyMoves.cs): the movers take their ages; nothing while off
            WagesMigrated?.Invoke(from, to, moved);
            PopAccount?.Migrated(from, to, moved); // the population account (PopulationAccount.cs), counting only
            w.Flight[from] += f * w.Serfdom[from];
            if (State.Provinces[from].Owner >= 0) Ledger.Track("migrants", f, State.Provinces[from].Owner);
        }
    }

    /// <summary>Moves a share of a province's class to another province, group by group; expectations merge by size.</summary>
    double MovePeople(int from, int to, int cls, double share)
    {
        var src = State.Provinces[from];
        var dst = State.Provinces[to];
        int nc = Data.PopClasses.Count;
        double moved = 0, before = 0;
        foreach (var g in dst.Pops) if (g.Class == cls) before += g.Size;
        var groups = new List<(int Cul, int Rel, double Size, double Sat)>();
        foreach (var g in src.Pops)
        {
            if (g.Class != cls) continue;
            double m = g.Size * share;
            if (m <= 0) continue;
            g.Size -= m;
            moved += m;
            groups.Add((g.Culture, g.Religion, m, g.Satisfaction));
        }
        foreach (var x in groups) AddPops(dst, cls, x.Cul, x.Rel, x.Size, x.Sat);
        RemoveTinyPops(src, from);
        var w = Wg;
        double eFrom = w.Expected[from * nc + cls], eTo = w.Expected[to * nc + cls];
        if (before + moved > 0) w.Expected[to * nc + cls] = eTo <= 0 ? eFrom : (eTo * before + eFrom * moved) / (before + moved);
        return moved;
    }

    /// <summary>Vacant burgher jobs turn peasants of the province into burghers, up to town_draw of the peasants a year.</summary>
    void DrawToTowns()
    {
        int burghers = Data.PopClasses.IndexOf(D.MarketTownClass), peasants = PeasantClass;
        if (burghers < 0 || peasants < 0 || D.TownDraw <= 0) return;
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            var ps = State.Provinces[p];
            if (ps.Owner < 0 || ps.Pops.Count == 0) continue;
            var j = Jobs(p);
            double vacant = 0;
            for (int s = 0; s < j.Slots.Length; s++)
                if (j.Slots[s].Class == burghers) vacant += j.Slots[s].Count - j.Filled[s];
            double size = j.ClassSize[peasants];
            if (vacant <= 1e-6 || size <= 0) continue;
            double m = Math.Min(vacant, D.TownDraw * size);
            var groups = new List<(int Cul, int Rel, double Size, double Sat)>();
            foreach (var g in ps.Pops)
            {
                if (g.Class != peasants) continue;
                double take = g.Size * m / size;
                FamilyLeaveSingle(g, take); // family stage 2 (FamilyMoves.cs): the young leave unmarried (Sharlin); nothing while off
                g.Size -= take;
                groups.Add((g.Culture, g.Religion, take, g.Satisfaction));
            }
            foreach (var x in groups) { FamilyArriveSingle(ps, burghers, x.Cul, x.Rel, x.Size); AddPops(ps, burghers, x.Cul, x.Rel, x.Size, x.Sat); }
            AccountMove(2, p, m); // a change of class inside the province (population account)
            RemoveTinyPops(ps, p);
        }
    }
}
