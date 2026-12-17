using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// One province's output divided between those who work, the holder, the church and the crown, in gold a month
/// (docs/design/wages.md §2). Labour + Holder + Crown + Tithe = Output. <see cref="Holder"/> is what the lord keeps
/// after its dues to the crown, or on the crown's own land what its bailiffs and stewards keep; <see cref="Crown"/> is
/// the crown's rent, taxes, dues and fines. Rent, Servile, Dues, Tax and Withheld say what the take is made of.
/// </summary>
public sealed class WageDivision
{
    public int Province;
    public double Output, LandOutput, Labour, Holder, Crown, Tithe;
    /// <summary>The holder's take (before the crown's share of it): free rent, the servile premium and dues on other work.</summary>
    public double Rent, Servile, Dues;
    /// <summary>Crown taxes (crown land), wages held back by a wage law (to holder and crown) and the crown's fines from them.</summary>
    public double Tax, Withheld, Fines;
    /// <summary>Extraordinary taxes (assemblies' grants and levies, Assemblies.cs) paid out of what the classes keep; part of <see cref="Crown"/>.</summary>
    public double Grant;
    /// <summary>Hands per holding and the land factor (output per hand against a full holding).</summary>
    public double X = 1, LandFactor = 1;
    public double Grip;
    /// <summary>Per class: thousands of people, what they make (gold a month), and what they keep after rent, tithe, tax and withheld wages.</summary>
    public double[] Size = Array.Empty<double>(), Made = Array.Empty<double>(), Kept = Array.Empty<double>();
    /// <summary>Per class: wages held back from the class by the wage law.</summary>
    public double[] HeldBack = Array.Empty<double>();
    /// <summary>Per class: the welfare ratio (income per head against the bare-bones basket at local prices).</summary>
    public double[] Welfare = Array.Empty<double>();
    /// <summary>The bare-bones basket a head a month at local prices, and its price index (1 = normal).</summary>
    public double Basket, PriceIndex = 1;
}

/// <summary>
/// Wages, rents and the land–labour ratio, jobs v2 (docs/design/wages.md; numbers in docs/research/wages_rents_risings.md).
///
/// Land output per hand rises as hands per holding fall (<see cref="LandFactor(int)"/>), so a plague raises output per
/// worker and lowers output per acre. Each province's output is divided between workers, holder, church and crown
/// (<see cref="Division(int, Breakdown?)"/>): the holder's rent (a customary rent per holding that is sticky, a servile
/// premium where land is held in villeinage, dues on other work) goes to the realm's split (<see cref="WagesSplit"/>),
/// which shares it between lord and crown; the tithe goes to the church; the rest is labour's. What people keep against
/// the price of a bare-bones basket is the welfare ratio, which drives satisfaction, births, deaths and migration.
/// Once a year rents move, serfdom erodes or hardens, irrigation decays without hands, people move to better wages and
/// lords choose how to run their manors (WagesPolicy.cs).
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Wages are on (wages_enabled) and the game has their state.</summary>
    public bool WagesOn => D.WagesEnabled && State.Wages != null;

    WagesState Wg => State.Wages!;

    int PeasantClass => peasantClass >= -1 ? peasantClass : peasantClass = Data.PopClasses.IndexOf("peasants");
    int peasantClass = -2;
    int ClergyClass => clergyClass >= -1 ? clergyClass : clergyClass = Data.PopClasses.IndexOf("clergy");
    int clergyClass = -2;

    // ------------------------------------------------------------------ start

    /// <summary>
    /// Wages at a new game (wages on): the land in use is what the people of 1337 fill (the land is full), serfdom by
    /// realm type and region, the customary rent from the free rent share, and the standard people expect from what
    /// they get. Called after the harvest and the markets are set up.
    /// </summary>
    void InitWages()
    {
        if (!D.WagesEnabled) return;
        int n = Map.Count, nc = Data.PopClasses.Count;
        var w = State.Wages = new WagesState
        {
            Rent = new double[n], Serfdom = new double[n], WageCap = new double[n], LandFactor = new double[n],
            LandKept = new double[n], Flight = new double[n], Expected = new double[n * nc], Living = new double[n * nc],
            BoundYear = new int[n], RentShare = new double[n], ServileShare = new double[n], DuesShare = new double[n],
            HeldShare = new double[n], Welfare = new double[n * nc], Demand = new double[n], Living0 = new double[n], Start = new double[n * nc],
        };
        Array.Fill(w.Demand, 1.0);
        Array.Fill(w.LandFactor, 1.0);
        Array.Fill(w.LandKept, 1.0);
        Array.Fill(w.BoundYear, -1);
        // Matches made before wages existed (the harvest's and the markets' set-up) used jobs v1's fill; a fresh game must
        // equal one loaded from its save, whose caches are all made with wages on.
        jobCache = null;
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            var j = Jobs(p);
            w.LandKept[p] = j.LandSlots > 0 && j.LandFilled > 0 ? Math.Clamp(j.LandFilled / j.LandSlots, D.LandKeptMin, 1) : 1;
            w.Serfdom[p] = StartSerfdom(p);
        }
        EnsureWagesLists();
        // The harvest was set up before: count its food again with the land factor (1 everywhere at the start).
        for (int p = 0; p < n; p++)
            if (!Map.Provinces[p].Sea && State.Provinces[p].Pops.Count > 0)
                State.Provinces[p].NormalHarvest = State.Provinces[p].Harvested = Gather(p, false, null);
    }

    /// <summary>
    /// After satisfaction has settled (NewGame): the customary rent is the free rent share of what a holding makes, and
    /// people expect what they then get. Twice, since what they keep moves their satisfaction, and that their output.
    /// </summary>
    void SettleWages()
    {
        if (!WagesOn) return;
        SettleWagesRounds();
        InitSettlement(); // settlement (Settlement.cs): land stocks, on the settled economy; needs wages
    }

    /// <summary>Wages' references at the start (rents, living standards, satisfaction) on the economy as it stands.</summary>
    void SettleWagesRounds()
    {
        int n = Map.Count, nc = Data.PopClasses.Count;
        var w = Wg;
        var div = new WageDivision();
        for (int round = 0; round < 2; round++)
        {
            for (int p = 0; p < n; p++)
            {
                if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
                double k = KeptSlots(p);
                if (k > 0) w.Rent[p] = D.FreeRentShare * LandOutputRaw(p) / k;
                MonthTerms(p, div);
                for (int c = 0; c < nc; c++) w.Expected[p * nc + c] = w.Living[p * nc + c] = w.Start[p * nc + c] = w.Welfare[p * nc + c];
                if (PeasantClass >= 0) w.Living0[p] = w.Welfare[p * nc + PeasantClass];
            }
            for (int p = 0; p < n; p++)
                foreach (var g in State.Provinces[p].Pops)
                    g.Satisfaction = SatisfactionTarget(p, g);
        }
    }

    /// <summary>Serfdom at the start: the realm type's, less where towns are large, more on irrigated land.</summary>
    double StartSerfdom(int p, Breakdown? b = null)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) return 0;
        var rt = RealmType(ps.Owner);
        double s = rt.Serfdom;
        b?.Base($"{rt.Name}: land held in villeinage", s);
        double pop = TotalPop(p), town = 0;
        int burghers = Data.PopClasses.IndexOf(D.MarketTownClass);
        foreach (var g in ps.Pops) if (g.Class == burghers) town += g.Size;
        double share = pop > 0 ? town / pop : 0;
        double f = Math.Clamp(1 - D.SerfTownFactor * share, 0, 1);
        if (f < 1) { s *= f; b?.Pct($"Towns ({Breakdown.Num(share * 100, 0)}% burghers): town air makes free", f - 1); }
        if (WagesIrrigated(p) && D.SerfIrrigated != 0) { s += D.SerfIrrigated; b?.Add("Irrigated land: canals need many hands, kept by force", D.SerfIrrigated); }
        return Math.Clamp(s, 0, 1);
    }

    /// <summary>Per-country and per-lord lists grow with the countries and lords.</summary>
    void EnsureWagesLists()
    {
        var w = Wg;
        while (w.Countries.Count < State.Countries.Count) w.Countries.Add(new CountryWages());
        while (w.Lords.Count < State.Realm.Lords.Count) w.Lords.Add(new LordWages());
    }

    // Read paths must not add entries (that would change the state a reader sees): a country or lord added since the
    // last monthly pass reads as the defaults below, which nothing may change.
    static readonly CountryWages NoCountryWages = new();
    static readonly LordWages NoLordWages = new();

    CountryWages CountryWagesOf(int c) => c >= 0 && c < Wg.Countries.Count ? Wg.Countries[c] : NoCountryWages;

    LordWages LordWagesOf(int lord) => lord >= 0 && lord < Wg.Lords.Count ? Wg.Lords[lord] : NoLordWages;

    // ------------------------------------------------------------------ land per hand

    /// <summary>Land job slots in use as holdings (thousands): the land's slots × the share kept.</summary>
    double KeptSlots(int p) => Jobs(p).LandSlots * (WagesOn ? Wg.LandKept[p] : 1);

    /// <summary>
    /// Hands per holding, x: filled land jobs against the land in use. 1 when the land is as full as in 1337; 0.6 after a
    /// plague that killed 40%. For structures and settlement.
    /// </summary>
    public double LandPerHand(int p)
    {
        if (!WagesOn) return 1;
        var j = Jobs(p);
        double k = j.LandSlots * Wg.LandKept[p];
        return k > 1e-9 ? j.LandFilled / k : 1;
    }

    /// <summary>Output per hand on the land against a full holding: x^(α−1), within land_factor_min and land_factor_max.</summary>
    public double LandFactor(int p) => WagesOn ? LandFactorOf(p, Jobs(p)) : 1;

    double LandFactorOf(int p, ProvinceJobs j)
    {
        if (!WagesOn) return 1;
        if (ProductionCropsOn) return ProductionLandFactor(p, j); // production (Production.cs): the crops' land factor, derived
        double kept = Wg.LandKept[p];
        if (j.FactorKept == kept) return j.Factor;
        double k = j.LandSlots * kept;
        double f = k > 1e-9 ? LandFactorAt(j.LandFilled / k) : 1;
        j.Factor = f;
        j.FactorKept = kept;
        return f;
    }

    /// <summary>The land factor at x hands per holding.</summary>
    public double LandFactorAt(double x) =>
        x == 1 ? 1 : SettlementOn ? LandCurve(x) / x : Math.Clamp(Math.Pow(Math.Max(x, 1e-6), D.LandLabourElasticity - 1), D.LandFactorMin, D.LandFactorMax);

    /// <summary>For the subsistence fill (Jobs.cs): last month's land factor, so the fill does not chase itself.</summary>
    /// <summary>The commons' demand for crafts and services against the start: population jobs are multiplied by it (1 with wages off).</summary>
    public double DemandOf(int p) => WagesOn ? Wg.Demand[p] : 1;

    /// <summary>
    /// The demand the commons' living standard calls for: (two-year welfare ratio / the start's)^engel_elasticity,
    /// at least 1, at most demand_max. Richer peasants buy cloth, ale, carting and the smith's work (Engel's law; Dyer
    /// 2005 on the commons' spending after the Black Death).
    /// </summary>
    public double DemandTarget(int p, Breakdown? b = null)
    {
        if (!WagesOn) return 1;
        int pc = PeasantClass;
        if (pc < 0) return 1;
        double l0 = Wg.Living0[p] > 0 ? Wg.Living0[p] : D.WelfareReference, l = LivingStandard(p, pc);
        if (l <= 0) return 1;
        double v = Math.Clamp(Math.Pow(l / l0, D.EngelElasticity), 1, D.DemandMax);
        b?.Base($"Peasants' living standard {Breakdown.Num(l, 2)} against {Breakdown.Num(l0, 2)} at the start", v);
        return v;
    }

    /// <summary>Last month's land factor: what the subsistence fill reckons a farmer grows (1 with wages off).</summary>
    public double FillFactor(int p) => WagesOn ? Wg.LandFactor[p] : 1;

    /// <summary>
    /// The subsistence fill with wages on (Jobs.cs, step 0): each class's people take its food jobs, those that feed most
    /// a hand first (the bread before the beasts), until the province's people are fed at the normal ration with the
    /// margin where land is to spare (food_margin: seed, fodder, ale and the store against a bad year). Counted in
    /// rations, not hands, so a pasture that feeds few a hand does not use up the farmers the fields need.
    /// </summary>
    void SubsistenceFill(ProvinceJobs j, Span<double> open, Span<double> left, double pop)
    {
        double ff = j.FillFactor;
        // Settlement on: the ration households grow for follows arable a head (Settlement.cs); else the flat margin.
        double rations = pop * D.FoodNormalRation * (j.FoodTarget > 0 ? j.FoodTarget : 1 + D.FoodMargin * Math.Clamp((ff - 1) * 4, 0, 1));
        int n = j.Slots.Length;
        Span<int> order = stackalloc int[n];
        int m = 0;
        for (int s = 0; s < n; s++) if (j.Slots[s].Food > 0) order[m++] = s;
        double Per(int s) => j.Slots[s].Food * (j.Slots[s].Origin == JobOrigin.Land ? ff : 1);
        // Stable insertion sort, most food a hand first (a handful of slots).
        for (int a = 1; a < m; a++)
        {
            int x = order[a], b = a - 1;
            while (b >= 0 && Per(order[b]) < Per(x)) { order[b + 1] = order[b]; b--; }
            order[b + 1] = x;
        }
        for (int c = 0; c < left.Length && rations > 1e-12; c++)
            for (int i = 0; i < m && rations > 1e-12 && left[c] > 0; i++)
            {
                int s = order[i];
                if (j.Slots[s].Class != c || open[s] <= 0) continue;
                double per = Per(s);
                if (per <= 0) continue;
                double take = Math.Min(Math.Min(open[s], left[c]), rations / per);
                open[s] -= take;
                left[c] -= take;
                rations -= take * per;
                j.Employed[c] += take;
                j.Fills.Add(new JobFill(s, c, take));
            }
    }

    /// <summary>Irrigated land for wages: only with the harvest's climate on (geo_harvest_climate), as for the harvest.</summary>
    bool WagesIrrigated(int p) => HarvestClimate && Irrigated(p);

    /// <summary>Land output (gold a month, before production efficiency) of the province's filled land jobs.</summary>
    double LandOutputRaw(int p)
    {
        var j = Jobs(p);
        Span<double> sat = stackalloc double[j.ClassSize.Length];
        SatisfactionFactors(p, sat);
        double lf = LandFactorOf(p, j), v = 0;
        foreach (var f in j.Fills)
            if (j.Slots[f.Slot].Origin == JobOrigin.Land) v += f.Workers * SlotValue(p, j.Slots[f.Slot], lf) * OutputSat(p, j.Slots[f.Slot], sat[f.Class]);
        return v;
    }

    // ------------------------------------------------------------------ the division

    /// <summary>The division of the province's output this month, with every share explained in <paramref name="b"/>.</summary>
    public WageDivision Division(int p, Breakdown? b = null)
    {
        var d = new WageDivision();
        Divide(p, d, b);
        return d;
    }

    /// <summary>Share of the province's output paid as tithe (the church takes it over through this).</summary>
    public double TitheShare(int p)
    {
        if (!WagesOn) return 0;
        var (land, _, _, total) = ClassOutputs(p, null);
        return total > 0 ? D.TitheShare * land / total : 0;
    }

    double[] coLand = Array.Empty<double>(), coOther = Array.Empty<double>();

    /// <summary>
    /// What each class makes on the land and off it (gold a month before production efficiency, into coLand and
    /// coOther), the totals, and the rent-paying classes' land and other output.
    /// </summary>
    (double Land, double RentLand, double RentOther, double Total) ClassOutputs(int p, double[]? sizes)
    {
        int nc = Data.PopClasses.Count;
        if (coLand.Length != nc) { coLand = new double[nc]; coOther = new double[nc]; }
        Array.Clear(coLand); Array.Clear(coOther);
        var j = Jobs(p);
        Span<double> sat = stackalloc double[nc];
        SatisfactionFactors(p, sat);
        double lf = LandFactorOf(p, j);
        foreach (var f in j.Fills)
        {
            var slot = j.Slots[f.Slot];
            double v = f.Workers * SlotValue(p, slot, lf) * OutputSat(p, slot, sat[f.Class]); // production: no satisfaction or efficiency on land output
            if (slot.Origin == JobOrigin.Land) coLand[f.Class] += v; else coOther[f.Class] += v;
        }
        // Merchants' margins in a market town are the burghers' (Markets.cs).
        if (MarketsOn)
        {
            int town = Data.PopClasses.IndexOf(D.MarketTownClass);
            if (town >= 0) coOther[town] += MarketTradeOutput(p, null);
        }
        if (sizes != null) j.ClassSize.CopyTo(sizes, 0);
        double land = 0, total = 0, rl = 0, ro = 0;
        for (int c = 0; c < nc; c++)
        {
            land += coLand[c];
            total += coLand[c] + coOther[c];
            if (Data.PopClasses[c].PaysRent) { rl += coLand[c]; ro += coOther[c]; }
        }
        coSums = (land, rl, ro, total);
        coProvince = p;
        return coSums;
    }

    /// <summary>The holder's rent before grip, as a share of raw output, and its parts (gold a month, raw).</summary>
    (double Share, double Free, double Servile, double Dues) RentTerms(int p, double rentLand, double rentOther, double total)
    {
        if (total <= 0) return default;
        var w = Wg;
        double k = KeptSlots(p);
        double free = w.Rent[p] * k;
        double premium = w.Serfdom[p] * D.ServilePremium * PolicyPremium(PolicyAt(p));
        double servile = free * premium;
        double cap = D.RentShareMax * rentLand;
        if (free + servile > cap)
        {
            double f = cap / (free + servile);
            free *= f; servile *= f;
        }
        double dues = D.DuesShare * rentOther;
        return ((free + servile + dues) / total, free, servile, dues);
    }

    /// <summary>The manor policy that applies in a province: its lord's, or on the domain its crown's.</summary>
    public ManorPolicy PolicyAt(int p)
    {
        if (!WagesOn) return ManorPolicy.Custom;
        var ps = State.Provinces[p];
        if (ps.Holder >= 0) return LordWagesOf(ps.Holder).Policy;
        return ps.Owner >= 0 ? CountryWagesOf(ps.Owner).Policy : ManorPolicy.Custom;
    }

    double PolicyPremium(ManorPolicy m) => m switch
    {
        ManorPolicy.Reaction => D.ReactionPremium,
        ManorPolicy.Commute => D.CommutePremium,
        ManorPolicy.Bind => D.BindPremium,
        _ => 1,
    };

    double PolicyErosion(ManorPolicy m) => m switch
    {
        ManorPolicy.Reaction => D.ReactionErosion,
        ManorPolicy.Commute => D.CommuteErosion,
        ManorPolicy.Bind => D.BindErosion,
        _ => 1,
    };

    public static string PolicyName(ManorPolicy m) => m switch
    {
        ManorPolicy.Reaction => "Seigneurial reaction",
        ManorPolicy.Commute => "Commuting services",
        ManorPolicy.Bind => "Binding to the soil",
        _ => "The custom of the manor",
    };

    /// <summary>Scratch: the final split terms of the last province the wages hook saw (not state).</summary>
    SplitTerms lastTerms;
    bool lastTermsSet;

    /// <summary>
    /// The month's terms of a province (MonthlyWages, and at the start): the rent, servile dues and dues as shares of
    /// output, then the wages a wage law holds back at the realm's final terms, then the division and its welfare
    /// ratios. Stored, so that the realm's split, which runs many times a day, only reads them.
    /// </summary>
    void MonthTerms(int p, WageDivision d)
    {
        var w = Wg;
        int nc = Data.PopClasses.Count;
        w.RentShare[p] = w.ServileShare[p] = w.DuesShare[p] = w.HeldShare[p] = 0;
        for (int c = 0; c < nc; c++) w.Welfare[p * nc + c] = 0;
        var ps = State.Provinces[p];
        if (Map.Provinces[p].Sea || ps.Pops.Count == 0) return;
        var (_, rl, ro, total) = ClassOutputs(p, null);
        if (total > 0)
        {
            var rent = RentTerms(p, rl, ro, total);
            w.RentShare[p] = rent.Free / total;
            w.ServileShare[p] = rent.Servile / total;
            w.DuesShare[p] = rent.Dues / total;
            if (w.WageCap[p] > 0)
            {
                lastTermsSet = false;
                Split(p, null, null, null);
                if (lastTermsSet && lastTerms.Province == p) w.HeldShare[p] = WithheldShare(p, lastTerms, total);
            }
        }
        Divide(p, d, null, outputsReady: true);
        for (int c = 0; c < nc; c++) w.Welfare[p * nc + c] = d.Size[c] > 0 ? d.Welfare[c] : 0;
    }

    /// <summary>
    /// The realm's split, wages' step (docs/design/realm.md, extension points): the holder's rent is the customary
    /// rent of the land with its servile premium and the dues on other work (instead of a flat share of everything);
    /// wages held back by a wage law go to the holder, a tenth of them as fines to the crown; a crown that welcomes
    /// settlers gives up part of its domain's taxes. Runs after the harvest's step, so it sees the final grip, taxes
    /// and arrears.
    /// </summary>
    [RealmHook(RealmHookKind.Split, order: 200)]
    void WagesSplit(ref SplitTerms t, Breakdown? crown, Breakdown? lord)
    {
        if (!WagesOn) return;
        int p = t.Province;
        var w = Wg;
        t.Rent = w.RentShare[p] + w.ServileShare[p] + w.DuesShare[p];
        if (crown != null || lord != null)
        {
            string label = $"Rent this month {Breakdown.Num(100 * t.Rent, 1)}% of output: the customary rent {Breakdown.Num(100 * w.RentShare[p], 1)}%" +
                           (w.ServileShare[p] > 0 ? $", servile dues {Breakdown.Num(100 * w.ServileShare[p], 1)}%" : "") +
                           $", dues on other work {Breakdown.Num(100 * w.DuesShare[p], 1)}% (Wages)";
            crown?.Note(label);
            lord?.Note(label);
        }
        var ps = State.Provinces[p];
        if (t.Holder < 0 && ps.Owner >= 0 && t.Tax > 0 && CountryWagesOf(ps.Owner).WelcomeSettlersUntil > State.Day)
        {
            t.Tax *= 1 - D.WelcomeSettlersCost;
            crown?.Note($"Welcome settlers: crown taxes {Breakdown.Num(D.WelcomeSettlersCost * 100, 0)}% lower while newcomers pay none");
        }
        double held = w.HeldShare[p];
        if (held > 0)
        {
            double factor = Math.Max(1e-6, 1 + t.Efficiency);
            double fines = held * D.WageLawFines, rest = held - fines;
            if (t.Holder >= 0)
            {
                t.LordExtra += rest / factor;
                t.CrownExtra += fines / factor;
                if (lord != null) InsertBase(lord, "Wages held back by the wage law", rest / factor);
            }
            else t.CrownExtra += (fines + rest * t.Yield) / factor;
            if (crown != null) InsertBase(crown, "Fines under the wage law" + (t.Holder < 0 ? " and wages held back on our land" : ""),
                (t.Holder >= 0 ? fines : fines + rest * t.Yield) / factor);
        }
        lastTerms = t;
        lastTermsSet = true;
    }

    // ------------------------------------------------------------------ wage laws: what is held back

    /// <summary>How hard the wage law is enforced in a province now (0..1), with its reasons.</summary>
    public double WageLawEnforcement(int p, Breakdown? b = null)
    {
        if (!WagesOn) return 0;
        var ps = State.Provinces[p];
        if (ps.Owner < 0 || ps.Controller != ps.Owner || Wg.WageCap[p] <= 0) { b?.Note("No wage law here"); return 0; }
        var cw = CountryWagesOf(ps.Owner);
        int level = cw.WageLaw;
        string who = "the crown's";
        if (level <= 0 && ps.Holder >= 0 && LordWagesOf(ps.Holder).WageLaw) { level = 1; who = "the lord's"; }
        if (level <= 0) { b?.Note("No wage law here"); return 0; }
        var en = D.WageLawEnforcement;
        double e = en.Count == 0 ? 0 : en[Math.Clamp(level - 1, 0, en.Count - 1)];
        b?.Base(level >= 2 ? $"Wage law with justices ({who})" : $"Wage law proclaimed ({who})", e);
        double g = Grip(p);
        e *= g;
        b?.Note($"× grip {Breakdown.Num(g * 100, 0)}%");
        if (ps.Holder >= 0)
        {
            double comp = State.Realm.Lords[ps.Holder].Compliance;
            e *= comp;
            b?.Note($"× the lord's compliance {Breakdown.Num(comp * 100, 0)}%");
        }
        int since = cw.WageLaw > 0 && cw.WageLawDay >= 0 ? cw.WageLawDay : State.Day;
        double years = Math.Max(0, (State.Day - since) / 365.0);
        double decay = Math.Pow(D.WageLawDecay, years);
        if (decay < 1) { e *= decay; b?.Note($"× {Breakdown.Num(decay, 2)} after {Breakdown.Num(years, 0)} years in force (justices look away)"); }
        return Math.Clamp(e, 0, 1);
    }

    /// <summary>Wages held back by the wage law, as a share of raw output (uses coLand/coOther from ClassOutputs).</summary>
    double WithheldShare(int p, in SplitTerms t, double total)
    {
        if (total <= 0 || Wg.WageCap[p] <= 0) return 0;
        double e = WageLawEnforcement(p);
        if (e <= 0) return 0;
        int nc = Data.PopClasses.Count;
        var j = Jobs(p);
        double basket = BasketCost(p);
        double take = Math.Max(0, (t.Rent * t.Grip + t.Tax * t.Grip) * (1 + t.Efficiency));
        double held = 0;
        int town = Data.PopClasses.IndexOf(D.MarketTownClass);
        for (int c = 0; c < nc; c++)
        {
            if (!Data.PopClasses[c].WageEarner || j.ClassSize[c] <= 0) continue;
            double made = coLand[c] + coOther[c];
            double kept = made * (1 - take) - D.TitheShare * coLand[c];
            double cap = CapPerHead(p, c, basket) * j.ClassSize[c];
            if (kept <= cap) continue;
            double ec = c == town ? e * D.TownEnforcement : e;
            held += ec * D.HiredShare * (kept - cap);
        }
        return held / total;
    }

    /// <summary>Most a head of the class may earn a month under the wage law: the commons' standard at enactment, kept in proportion between classes.</summary>
    double CapPerHead(int p, int c, double basket)
    {
        int nc = Data.PopClasses.Count, pc = PeasantClass;
        double rel = 1;
        if (pc >= 0 && c != pc)
        {
            double ep = Wg.Expected[p * nc + pc], ec = Wg.Expected[p * nc + c];
            if (ep > 0 && ec > 0) rel = ec / ep;
        }
        return Wg.WageCap[p] * rel * basket;
    }

    // ------------------------------------------------------------------ prices and the basket

    /// <summary>The bare-bones basket a head a month at the province's prices (food at the local price, the rest at its market's).</summary>
    public double BasketCost(int p) => D.SubsistenceCost * PriceIndex(p);

    /// <summary>Consumer price index of the commons: food at the local price, other goods at the market's prices weighted by the peasants' wants.</summary>
    public double PriceIndex(int p)
    {
        double food = State.Provinces[p].FoodPrice;
        double other = 1;
        if (MarketsOn)
        {
            var mk = Market(MarketOf(p));
            int pc = PeasantClass;
            if (mk != null && pc >= 0)
            {
                double sw = 0, sp = 0;
                foreach (var (id, v) in Data.PopClasses[pc].Demand)
                {
                    int g = Data.MarketGoods.IndexOf(id);
                    if (g < 0 || v <= 0 || g >= mk.Price.Length) continue;
                    sw += v; sp += v * mk.Price[g];
                }
                if (sw > 0) other = sp / sw;
            }
        }
        return D.BasketFood * food + (1 - D.BasketFood) * other;
    }

    // ------------------------------------------------------------------ dividing a province's output

    /// <summary>The province's output against the sum of its jobs' (production efficiency and devastation), as in Jobs.Output.</summary>
    double OutputEfficiency(int p)
    {
        double eff = ProvinceMod(p, ModKeys.ProductionEfficiency, null);
        double waste = DevastationOutputFactor(p) - 1;
        if (waste < 0) eff += waste;
        return 1 + eff;
    }

    // Scratch for Divide (not state; Divide is not re-entered from the realm's split).
    double[] dvMade = Array.Empty<double>(), dvLand = Array.Empty<double>(), dvRent = Array.Empty<double>();
    (double Land, double RentLand, double RentOther, double Total) coSums;
    int coProvince = -1;

    /// <summary>
    /// Fills <paramref name="d"/> with the province's division; explains it in <paramref name="b"/> if given. With
    /// <paramref name="outputsReady"/> the class outputs of the last ClassOutputs call for this province are used.
    /// </summary>
    void Divide(int p, WageDivision d, Breakdown? b, bool outputsReady = false)
    {
        int nc = Data.PopClasses.Count;
        if (d.Size.Length != nc)
        {
            d.Size = new double[nc]; d.Made = new double[nc]; d.Kept = new double[nc]; d.HeldBack = new double[nc]; d.Welfare = new double[nc];
        }
        d.Province = p;
        Array.Clear(d.Made); Array.Clear(d.Kept); Array.Clear(d.HeldBack); Array.Clear(d.Welfare);
        d.Output = d.LandOutput = d.Labour = d.Holder = d.Crown = d.Tithe = d.Rent = d.Servile = d.Dues = d.Tax = d.Withheld = d.Fines = d.Grant = 0;
        d.X = LandPerHand(p);
        d.LandFactor = LandFactor(p);
        d.PriceIndex = PriceIndex(p);
        d.Basket = D.SubsistenceCost * d.PriceIndex;
        var ps = State.Provinces[p];
        if (!outputsReady || coProvince != p) ClassOutputs(p, null);
        Jobs(p).ClassSize.CopyTo(d.Size, 0);
        var (land, rl, ro, total) = coSums;
        double y = Math.Max(0, total * OutputEfficiency(p));
        d.Output = y;
        if (y <= 0 || total <= 0) { b?.Note("Nothing is made here"); return; }
        double scale = y / total;
        if (dvMade.Length != nc) { dvMade = new double[nc]; dvLand = new double[nc]; dvRent = new double[nc]; }
        var made = dvMade;
        for (int c = 0; c < nc; c++) made[c] = (coLand[c] + coOther[c]) * scale;
        var landBy = dvLand;
        for (int c = 0; c < nc; c++) landBy[c] = coLand[c] * scale;
        d.LandOutput = land * scale;
        var ws = Wg;
        var rent = (Share: ws.RentShare[p] + ws.ServileShare[p] + ws.DuesShare[p], Free: ws.RentShare[p] * total,
            Servile: ws.ServileShare[p] * total, Dues: ws.DuesShare[p] * total);
        // The realm's split, with our hook; then read back its final terms.
        lastTermsSet = false;
        var sp = Split(p, null, null, null);
        var t = lastTerms;
        bool have = lastTermsSet && t.Province == p;
        double factor = have ? Math.Max(0, 1 + t.Efficiency) : 1;
        double grip = have ? t.Grip : sp.Grip;
        d.Grip = grip;
        double stewards = 0;
        if (ps.Holder < 0 && have && ps.Controller == ps.Owner && ps.Owner >= 0)
            stewards = Math.Clamp(t.Rent * (1 - t.Yield) * grip * factor, 0, 1);
        d.Crown = sp.Crown * y;
        d.Holder = (ps.Holder >= 0 ? sp.Lord : stewards) * y;
        double rentTaken = have ? Math.Clamp(t.Rent * grip * factor, 0, 1) * y : 0;
        double taxTaken = have && ps.Holder < 0 ? Math.Clamp(t.Tax * grip * factor, 0, 1) * y : 0;
        double taken = d.Holder + d.Crown;
        double heldTaken = Math.Max(0, taken - rentTaken - taxTaken);
        if (rent.Share > 0)
        {
            double r = rentTaken / (rent.Share * total);
            d.Rent = rent.Free * r; d.Servile = rent.Servile * r; d.Dues = rent.Dues * r;
        }
        d.Tax = taxTaken;
        d.Withheld = heldTaken;
        d.Fines = heldTaken * D.WageLawFines;
        d.Tithe = D.TitheShare * d.LandOutput;
        if (d.Tithe > y - taken) d.Tithe = Math.Max(0, y - taken);
        d.Labour = y - taken - d.Tithe;
        // Who pays what: rent on the rent-payers' land and other work, tax by output, tithe on the land, withheld wages
        // from the wage-earners above the cap; scaled so that the classes' shares add up to what was taken.
        var wRent = dvRent;
        Array.Clear(wRent);
        double sumRent = 0, sumTax = 0, sumHeld = 0;
        double landRentRate = rl > 0 ? (rent.Free + rent.Servile) / rl : 0;
        for (int c = 0; c < nc; c++)
        {
            if (!Data.PopClasses[c].PaysRent) continue;
            wRent[c] = landRentRate * coLand[c] + D.DuesShare * coOther[c];
            sumRent += wRent[c];
        }
        for (int c = 0; c < nc; c++) sumTax += made[c];
        // Withheld wages per class (as in WithheldShare, at the final terms).
        double basket = d.Basket;
        if (heldTaken > 0)
        {
            double takeShare = y > 0 ? (rentTaken + taxTaken) / y : 0;
            double e = WageLawEnforcement(p);
            int town = Data.PopClasses.IndexOf(D.MarketTownClass);
            for (int c = 0; c < nc; c++)
            {
                if (!Data.PopClasses[c].WageEarner || d.Size[c] <= 0) continue;
                double kept = made[c] * (1 - takeShare) - D.TitheShare * landBy[c];
                double cap = CapPerHead(p, c, basket) * d.Size[c];
                if (kept <= cap) continue;
                d.HeldBack[c] = (c == town ? e * D.TownEnforcement : e) * D.HiredShare * (kept - cap);
                sumHeld += d.HeldBack[c];
            }
            if (sumHeld > 0) for (int c = 0; c < nc; c++) d.HeldBack[c] *= heldTaken / sumHeld;
        }
        double landSum = d.LandOutput;
        for (int c = 0; c < nc; c++)
        {
            double rc = sumRent > 0 ? rentTaken * wRent[c] / sumRent : 0;
            double xc = sumTax > 0 ? taxTaken * made[c] / sumTax : 0;
            double tc = landSum > 0 ? d.Tithe * landBy[c] / landSum : 0;
            d.Made[c] = made[c];
            d.Kept[c] = made[c] - rc - xc - tc - d.HeldBack[c];
        }
        // Extraordinary taxes (Assemblies.cs) come out of what each class keeps, gross of what the collectors keep, and go
        // to the crown: a grant lowers the payers' living standard here, not through a separate penalty.
        for (int c = 0; c < nc; c++)
        {
            double g = Math.Min(Math.Max(0, d.Kept[c]), GrantTakenFrom(p, c, made[c], d.Size[c]));
            if (g <= 0) continue;
            d.Kept[c] -= g;
            d.Grant += g;
        }
        d.Labour -= d.Grant;
        d.Crown += d.Grant;
        // The parish clergy live on the tithe until the church holds it.
        int clergy = ClergyClass;
        for (int c = 0; c < nc; c++)
        {
            double income = d.Kept[c] + (c == clergy ? d.Tithe : 0);
            d.Welfare[c] = d.Size[c] > 1e-9 && basket > 0 ? Math.Max(0, income) / d.Size[c] / basket : 0;
        }
        if (b != null) ExplainDivision(p, d, b);
    }

    void ExplainDivision(int p, WageDivision d, Breakdown b)
    {
        double y = d.Output;
        string Pct(double v) => Breakdown.Num(y > 0 ? 100 * v / y : 0, 1) + "%";
        for (int c = 0; c < d.Kept.Length; c++)
            if (d.Size[c] > 0 && d.Made[c] > 0)
                b.Base($"{Data.PopClasses[c].Name}: what they keep ({Pct(d.Kept[c])})", d.Kept[c]);
        if (d.Rent > 0) b.Base($"Rent to the holder ({Pct(d.Rent)})", d.Rent);
        if (d.Servile > 0) b.Base($"Servile dues ({Pct(d.Servile)}; villein land {Breakdown.Num(Serfdom(p) * 100, 0)}%)", d.Servile);
        if (d.Dues > 0) b.Base($"Dues on mills, tolls and courts ({Pct(d.Dues)})", d.Dues);
        if (d.Tax > 0) b.Base($"Crown taxes ({Pct(d.Tax)})", d.Tax);
        if (d.Grant > 0) b.Base($"Extraordinary taxes: grants and levies ({Pct(d.Grant)})", d.Grant);
        if (d.Withheld > 0) b.Base($"Wages held back by the wage law ({Pct(d.Withheld)})", d.Withheld);
        if (d.Tithe > 0) b.Base($"Tithe to the church ({Pct(d.Tithe)})", d.Tithe);
        b.Note($"Of the take, the holder keeps {Breakdown.Num(d.Holder, 2)} and the crown gets {Breakdown.Num(d.Crown, 2)} " +
               $"(grip {Breakdown.Num(d.Grip * 100, 0)}%; rent beyond grip stays with the tenants)");
        b.Note($"{Breakdown.Num(d.X, 2)} hands per holding: land output per hand ×{Breakdown.Num(d.LandFactor, 2)}");
    }

    // ------------------------------------------------------------------ accessors for other systems

    /// <summary>Share of the land held in villeinage, 0..1.</summary>
    public double Serfdom(int p) => WagesOn ? Wg.Serfdom[p] : 0;

    /// <summary>Thousands who fled serf land in the province last year.</summary>
    public double FlightOf(int p) => WagesOn ? Wg.Flight[p] : 0;

    /// <summary>The wage cap stored at enactment (a welfare ratio), 0 for none.</summary>
    public double WageCapOf(int p) => WagesOn ? Wg.WageCap[p] : 0;

    /// <summary>The customary free rent of a holding (gold a month per thousand holdings).</summary>
    public double RentPerHolding(int p) => WagesOn ? Wg.Rent[p] : 0;

    /// <summary>Welfare ratio of a class (default the peasants): income per head against the bare-bones basket.</summary>
    public double WelfareRatio(int p, int cls = -1)
    {
        if (!WagesOn) return D.WelfareReference;
        if (cls < 0) cls = PeasantClass;
        var d = Division(p);
        return cls >= 0 && cls < d.Welfare.Length ? d.Welfare[cls] : 0;
    }

    /// <summary>The peasants' real income a head a month: what they keep, deflated by the province's price index.</summary>
    public double RealWage(int p)
    {
        if (!WagesOn) return 0;
        var d = Division(p);
        int pc = PeasantClass;
        return pc >= 0 && d.Size[pc] > 0 && d.PriceIndex > 0 ? d.Kept[pc] / d.Size[pc] / d.PriceIndex : 0;
    }

    /// <summary>The standard (welfare ratio) a class has come to expect in a province.</summary>
    public double ExpectedWelfare(int p, int cls = -1)
    {
        if (!WagesOn) return D.WelfareReference;
        if (cls < 0) cls = PeasantClass;
        return cls >= 0 ? Wg.Expected[p * Data.PopClasses.Count + cls] : 0;
    }

    /// <summary>Wages held back by a wage law, as a share of what the province's workers would keep (risings).</summary>
    public double WithheldShareOfIncome(int p)
    {
        if (!WagesOn) return 0;
        var d = Division(p);
        double labour = d.Labour + d.Withheld;
        return labour > 0 ? d.Withheld / labour : 0;
    }

    /// <summary>The servile dues as a share of what the commons make (risings).</summary>
    public double ServileBurden(int p)
    {
        if (!WagesOn) return 0;
        var d = Division(p);
        double made = 0;
        for (int c = 0; c < d.Made.Length; c++) if (Data.PopClasses[c].PaysRent) made += d.Made[c];
        return made > 0 ? d.Servile / made : 0;
    }

    /// <summary>A lord's income against its twenty-year average (1 = as usual; 0.7 = squeezed by 30%).</summary>
    public double LordIncomeTrend(int lordId)
    {
        if (!WagesOn) return 1;
        var l = LordById(lordId);
        if (l == null) return 1;
        double avg = LordWagesOf(lordId).IncomeAvg;
        return avg > 0 ? l.LastIncome / avg : 1;
    }

    /// <summary>How squeezed a lord is: 1 − income / its twenty-year average, at least 0.</summary>
    public double Squeeze(int lordId) => Math.Max(0, 1 - LordIncomeTrend(lordId));
}
