using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Family, stage 1 (docs/design/family.md; research docs/research/marriage_and_households.md): ages, marriage, births
/// and deaths, behind family_enabled.
///
/// Each province keeps its people by birth cohort (FamilyState.Ages: a ring of ten five-year cohorts and the older).
/// Each pop group keeps the married share of its women 15–44 (PopGroup.Married) and this year's births and ordinary
/// deaths a head (PopGroup.Births, Deaths). Once a year (1 January, after YearlyPopulation) the pass ages the ring,
/// takes the year's births into it, and sets each group's marriage target from its regime (common/marriage_regimes)
/// and a squeeze (want, places, deaths that free holdings, herding, dear bread), moves the married share toward it,
/// and sets births (women 15–44 × married × the regime's fertility) and deaths (the reference schedule by age × the
/// group's level: the place, want and class). The monthly pass grows each group by births − deaths + its pop_growth
/// modifiers, with the famine deaths as before; it no longer reads PopGrowthRate, the capacity or unemployment.
///
/// Crises tell the ring who died: epidemics (Disease.KillPops: those born since the province's previous outbreak have
/// no immunity, the older are immune as the disease's own immune stock says) and famine (a profile by age). Each kill
/// widows the married. Manpower follows the share aged 15–44 against the start's.
///
/// Every province starts in balance: its place factor (the endemic disease environment, the one number set by
/// calibration, design §4) is solved so that its natural increase on day 1 is family_start_growth, with its ages the
/// stable population of that rate.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Family stage 1 on (family_enabled) and the game has its state (a game begun with it).</summary>
    public bool FamilyOn => D.FamilyEnabled && State.Family != null;

    FamilyState Fam => State.Family!;

    const int FamSlots = FamilyState.Slots, FamOlder = FamilyState.Older;
    /// <summary>The ages the player sees: 0–4, 5–14, 15–24, 25–44, 45 and over.</summary>
    public static readonly string[] AgeBandNames = { "0–4", "5–14", "15–24", "25–44", "45+" };
    static readonly double[] BandEdges = { 0, 5, 15, 25, 45, double.PositiveInfinity };
    /// <summary>The oldest age the life tables reach (the open interval beyond it is closed by the 50+ rate).</summary>
    const int MaxAge = 100;

    // ------------------------------------------------------------------ the schedule and the ring's geometry

    /// <summary>The reference death rate a year at age <paramref name="a"/> (years; the first year is the infant rate's business).</summary>
    double Hazard(double a) =>
        a < 5 ? D.FamilyChild : a < 15 ? D.FamilyYoung : a < 25 ? D.FamilyYouth : a < 45 ? D.FamilyAdult : a < 50 ? D.FamilyMiddle : D.FamilyOld;

    /// <summary>The mean of the reference schedule over ages (lo, hi]; hi infinite: the 50+ rate beyond 50.</summary>
    double MeanHazard(double lo, double hi)
    {
        if (double.IsPositiveInfinity(hi)) hi = Math.Max(lo, 50) + 30;
        if (hi <= lo) return Hazard(lo);
        ReadOnlySpan<double> edges = stackalloc double[] { 5, 15, 25, 45, 50 };
        double sum = 0, a = lo;
        foreach (var e in edges)
        {
            if (e <= a) continue;
            double b = Math.Min(e, hi);
            sum += (b - a) * Hazard(a);
            a = b;
            if (a >= hi) break;
        }
        if (a < hi) sum += (hi - a) * Hazard(a);
        return sum / (hi - lo);
    }

    // Per (year mod 5, ring cohort): the schedule's mean over the cohort's ages, and the famine profile's weight a head.
    // Functions of the defines alone; built on first use, never saved.
    double[]? cohortHazard, famineWeight;

    double CohortHazard(int i, int r)
    {
        if (cohortHazard == null)
        {
            var t = new double[5 * FamSlots];
            for (int rr = 0; rr < 5; rr++)
                for (int ii = 0; ii < FamSlots; ii++) { var (lo, hi) = CohortAges(ii, rr); t[rr * FamSlots + ii] = MeanHazard(lo, hi); }
            cohortHazard = t;
        }
        return cohortHazard[r * FamSlots + i];
    }

    double FamineWeight(int i, int r)
    {
        if (famineWeight == null)
        {
            var t = new double[5 * FamSlots];
            var prof = D.FamilyFamineProfile;
            ReadOnlySpan<double> edges = stackalloc double[] { 0, 5, 15, 45, double.PositiveInfinity };
            for (int rr = 0; rr < 5; rr++)
                for (int ii = 0; ii < FamSlots; ii++)
                {
                    var (lo, hi) = CohortAges(ii, rr);
                    double v = 0;
                    for (int b = 0; b < 4; b++) v += Within(lo, hi, edges[b], edges[b + 1]) * prof[b];
                    t[rr * FamSlots + ii] = v;
                }
            famineWeight = t;
        }
        return famineWeight[r * FamSlots + i];
    }

    /// <summary>Infant mortality (first year) at level m with the regime's nursing: 1 − (1 − q0)^(m × nursing).</summary>
    double InfantMortality(double m, double nursing) => 1 - Math.Pow(1 - D.FamilyInfant, Math.Max(0, m * nursing));

    /// <summary>Ages (lo, hi] of ring cohort i (0 newest … 9 oldest; 10 the older) on 1 January of a year with year mod 5 = r.</summary>
    static (double Lo, double Hi) CohortAges(int i, int r) =>
        i == 0 ? (0, r) : i < FamSlots - 1 ? (r + 5 * i - 5, r + 5 * i) : (r + 45, double.PositiveInfinity);

    /// <summary>The slot of ring cohort i when the newest cohort is period k.</summary>
    static int SlotOf(int i, int k) => i == FamOlder ? FamOlder : ((k - i) % 10 + 10) % 10;

    static int FloorDiv5(int y) => y >= 0 ? y / 5 : -((-y + 4) / 5);
    static int Mod5(int y) => ((y % 5) + 5) % 5;

    /// <summary>Share of cohort (lo, hi] aged within [a, b) (people spread evenly over the cohort's ages; the older all at its lower end and above).</summary>
    static double Within(double lo, double hi, double a, double b)
    {
        if (double.IsPositiveInfinity(hi)) return lo >= a && lo < b ? 1 : 0;
        if (hi <= lo) return lo >= a && lo < b ? 1 : 0;
        double o = Math.Min(hi, b) - Math.Max(lo, a);
        return o > 0 ? o / (hi - lo) : 0;
    }

    // ------------------------------------------------------------------ read-outs (pure functions of the state)

    /// <summary>Thousands of the province's people in the five bands (0–4, 5–14, 15–24, 25–44, 45+), from the ring.</summary>
    public double[] AgeBands(int p)
    {
        var bands = new double[5];
        if (!FamilyOn) return bands;
        var f = Fam;
        int r = Mod5(f.Year), k = FloorDiv5(f.Year);
        for (int i = 0; i < FamSlots; i++)
        {
            double n = f.Ages[p * FamSlots + SlotOf(i, k)];
            if (n <= 0) continue;
            var (lo, hi) = CohortAges(i, r);
            for (int b = 0; b < 5; b++) bands[b] += n * Within(lo, hi, BandEdges[b], BandEdges[b + 1]);
        }
        return bands;
    }

    /// <summary>Share of the province's people aged 15–44 (from the ring; 0 if it holds nobody).</summary>
    public double ShareFighting(int p)
    {
        var b = AgeBands(p);
        double all = b.Sum();
        return all > 0 ? (b[2] + b[3]) / all : 0;
    }

    /// <summary>Thousands of men aged 15–44 (half the people of those ages: the sexes are equal halves in stage 1).</summary>
    public double MenOfFightingAge(int p)
    {
        if (!FamilyOn) return 0;
        return 0.5 * ShareFighting(p) * TotalPop(p);
    }

    /// <summary>Manpower × this: the share aged 15–44 now against the start's (1 with family off or no record).</summary>
    public double FamilyManpowerFactor(int p)
    {
        if (!FamilyOn) return 1;
        double s0 = Fam.Share0[p];
        return (s0 > 0 ? ShareFighting(p) / s0 : 1) * MenAtHome(p); // stage 2: less the men missing
    }

    /// <summary>The group's marriage regime.</summary>
    public MarriageRegimeDef RegimeOf(PopGroup g)
    {
        var map = State.Family?.RegimeOf;
        int i = map != null && g.Culture >= 0 && g.Culture < map.Length ? map[g.Culture] : -1;
        if (i < 0 || i >= Data.MarriageRegimes.Count) i = Math.Max(0, Data.MarriageRegimes.IndexOf(D.FamilyRegimeFallback));
        return Data.MarriageRegimes[i];
    }

    /// <summary>The regime of a culture (by index), or null without family.</summary>
    public MarriageRegimeDef? RegimeOfCulture(int culture)
    {
        if (!FamilyOn || Data.MarriageRegimes.Count == 0) return null;
        return RegimeOf(new PopGroup { Culture = culture });
    }

    /// <summary>Life expectancy at birth and at 20 in a normal year at level m (the reference schedule × m).</summary>
    public (double E0, double E20) LifeExpectancy(double m, double nursing = 1)
    {
        Span<double> l = stackalloc double[MaxAge + 2];
        LifeTable(m, nursing, l);
        double e0 = 0, e20 = 0;
        for (int a = 0; a <= MaxAge; a++)
        {
            double L = (l[a] + l[a + 1]) / 2;
            e0 += L;
            if (a >= 20) e20 += L;
        }
        // The open interval beyond MaxAge: survivors at the 50+ rate.
        e0 += l[MaxAge + 1] / (D.FamilyOld * m);
        e20 += l[MaxAge + 1] / (D.FamilyOld * m);
        return (e0, l[20] > 0 ? e20 / l[20] : 0);
    }

    /// <summary>Survivors to exact age a (l[0] = 1) at level m: the infant rate in the first year, the schedule after.</summary>
    void LifeTable(double m, double nursing, Span<double> l)
    {
        l[0] = 1;
        l[1] = 1 - InfantMortality(m, nursing);
        for (int a = 1; a < l.Length - 1; a++) l[a + 1] = l[a] * (1 - Math.Min(1, Hazard(a) * m));
    }

    // ------------------------------------------------------------------ the squeeze and the targets (design §3c–d)

    /// <summary>The welfare ratio the family reads for a class (wages' two-year living standard; the regime's standard without wages).</summary>
    double FamilyWelfare(int p, int cls, MarriageRegimeDef r)
    {
        if (FamilyWelfareOverride != null) return FamilyWelfareOverride(p, cls);
        double wr = WagesOn ? LivingStandard(p, cls) : 0;
        return wr > 0 ? wr : r.Standard;
    }

    /// <summary>
    /// Share of the class's places that are vacant: for the land's workers with settlement, the holdings below 1337's
    /// hands (1 − hands per holding against 1337); otherwise the class's own unfilled job slots against its slots.
    /// </summary>
    double VacantShare(int p, int cls, ProvinceJobs jobs)
    {
        if (cls == PeasantClass && SettlementOn) return Math.Clamp(1 - ArableHands(p), 0, 1);
        double slots = 0, open = 0;
        for (int s = 0; s < jobs.Slots.Length; s++)
        {
            if (jobs.Slots[s].Class != cls) continue;
            slots += jobs.Slots[s].Count;
            open += Math.Max(0, jobs.Slots[s].Count - (s < jobs.Filled.Length ? jobs.Filled[s] : 0));
        }
        return slots > 0 ? Math.Clamp(open / slots, 0, 1) : 0;
    }

    /// <summary>The pastoral share of the province's farmed land (pasture against arable and pasture) and its 1337 value.</summary>
    (double Now, double Start) PastoralShare(int p)
    {
        if (!SettlementOn) return (0, 0);
        var s = State.Settlement!;
        double a = s.Arable[p] + s.Pasture[p], a0 = s.Arable0[p] + s.Pasture0[p];
        return (a > 1e-9 ? s.Pasture[p] / a : 0, a0 > 1e-9 ? s.Pasture0[p] / a0 : 0);
    }

    /// <summary>
    /// The squeeze on setting up house (design §3c): above 0 harder than the regime's reference, below 0 easier. Each
    /// term a line of <paramref name="b"/>. <paramref name="adultDeaths"/>: the province's running adult death rate;
    /// <paramref name="priceLast"/>: last year's mean ln(food price).
    /// </summary>
    double Squeeze(int p, PopGroup g, MarriageRegimeDef r, ProvinceJobs jobs, double adultDeaths, double priceLast, Breakdown? b)
    {
        double wr = FamilyWelfare(p, g.Class, r);
        double cap = D.FamilyWantSqueezeMax;
        double want = Math.Clamp(Math.Log(r.Standard / Math.Max(1e-6, wr)), -cap, cap);
        b?.Add($"Want: living standard {Breakdown.Num(wr, 2)} against the {Breakdown.Num(r.Standard, 1)} a couple sets up house on", want);
        double u = jobs.UnemployedShare(g.Class), v = VacantShare(p, g.Class, jobs);
        double places = Math.Clamp(u - v, -1, 1);
        if (b != null && (u > 0 || v > 0)) b.Add($"Places: {Breakdown.Num(u * 100, 0)}% without work, {Breakdown.Num(v * 100, 0)}% of places vacant", places);
        double ratio = Math.Max(1e-6, adultDeaths / D.FamilyAdult);
        double deaths = -D.FamilyDeathsFree * Math.Log(ratio);
        b?.Add($"Death frees holdings: adults die at {Breakdown.Num(adultDeaths * 1000, 1)} per 1,000 (reference {Breakdown.Num(D.FamilyAdult * 1000, 0)})", deaths);
        var (past, past0) = PastoralShare(p);
        double herding = D.FamilyHerding * (r.Service / 0.45) * (past - past0);
        if (b != null && Math.Abs(herding) > 1e-4) b.Add($"Herding keeps girls in service: pasture {Breakdown.Num(past * 100, 0)}% of the land (1337: {Breakdown.Num(past0 * 100, 0)}%)", herding);
        double dear = D.FamilyDearBread * priceLast;
        if (b != null && Math.Abs(dear) > 1e-4) b.Add($"Dear bread: last year's food price ×{Breakdown.Num(Math.Exp(priceLast), 2)}", dear);
        return want + places + deaths + herding + dear;
    }

    /// <summary>
    /// The targets a squeeze gives (design §3d): age at first marriage A*, share never marrying c*, widowed share v* and
    /// married share of women 15–44 M*. The widowed share is the lasting one of the province's ordinary adult death
    /// rate (<paramref name="background"/>, 15–49, crises left out): a crisis widows at once through the kill, and the
    /// widowed then remarry toward this target. (The design's v* read the adult death rate with crises in, which
    /// counted a crisis's widows twice, once at the kill and again as a target held up for a decade.)
    /// </summary>
    (double Age, double Single, double Widowed, double Married) Targets(PopGroup g, MarriageRegimeDef r, double s, double background, Breakdown? b = null, double men = 1, double premium = 1)
    {
        bool noble = g.Class == NobleClass;
        double age = r.Age0 + r.AgeFlex * s + (noble ? D.FamilyNobleYears * premium : 0);
        double ageC = Math.Clamp(age, D.FamilyAgeMin, D.FamilyAgeMax);
        double single = Math.Clamp(r.Single0 + r.SingleFlex * s, D.FamilySingleMin, D.FamilySingleMax);
        double rem = r.Remarriage * (g.Religion >= 0 && g.Religion < Data.WidowRemarriageOf.Length ? Data.WidowRemarriageOf[g.Religion] : 1);
        double widowed = Math.Clamp(D.FamilyWidowed * (background / D.FamilyAdult) * (1 - D.FamilyWidowedRemarriage * rem), 0, 0.9);
        double clergy = g.Class == ClergyClass && g.Religion >= 0 && g.Religion < Data.ClergyMarryOf.Length ? Data.ClergyMarryOf[g.Religion] : 1;
        double married = (1 - single) * Math.Clamp((45 - ageC) / 30, 0, 1) * (1 - widowed) * clergy * men;
        if (b != null)
        {
            if (noble) b.Note($"Nobles marry {Breakdown.Num(-D.FamilyNobleYears * premium, 1)} years younger" + (premium < 1 ? $" (those with a place, {Breakdown.Num(premium * 100, 0)}%: stage 2)" : ""));
            if (ageC != age) b.Note($"Age held within {Breakdown.Num(D.FamilyAgeMin, 0)}–{Breakdown.Num(D.FamilyAgeMax, 0)}");
            b.Note($"Widowed {Breakdown.Num(widowed * 100, 0)}% (remarriage {Breakdown.Num(rem, 2)})");
            if (clergy < 1) b.Note($"Clergy who may marry: {Breakdown.Num(clergy * 100, 0)}%");
            if (men < 1) b.Note($"Men 15–44 missing (battles): {Breakdown.Num((1 - men) * 100, 1)}%");
        }
        return (ageC, single, widowed, married);
    }

    /// <summary>The group's level m (× the reference schedule): place × want × class × the mortality modifier.</summary>
    double FamilyLevel(int p, PopGroup g, MarriageRegimeDef r, double place, double modFactor, Breakdown? b = null)
    {
        double wr = FamilyWelfare(p, g.Class, r);
        double want = Math.Clamp(Math.Pow(Math.Max(1e-6, wr / r.Standard), -D.FamilyWantElasticity), D.FamilyWantMin, D.FamilyWantMax);
        double cls = g.Class == NobleClass ? 1 + (D.FamilyNobleMortality - 1) * NoblePremium(p, g) : TownFactor(g);
        b?.Base("Place (the endemic disease environment, set at the start)", place);
        b?.Pct($"Want: living standard {Breakdown.Num(wr, 2)} against {Breakdown.Num(r.Standard, 1)}", want - 1);
        if (cls != 1) b?.Pct(g.Class == NobleClass ? "Nobles" : "Towns' graveyard (stage 2)", cls - 1);
        if (modFactor != 1) b?.Pct("Modifiers", modFactor - 1);
        return place * want * cls * modFactor;
    }

    double MortalityModFactor(int p, Breakdown? b = null) => Math.Max(0.1, 1 + ProvinceMod(p, ModKeys.Mortality, b));

    // ------------------------------------------------------------------ the province's shape

    /// <summary>The shape the yearly pass reads: women 15–44 a head, the schedule's crude death rate at level 1, the adult (15–49) share.</summary>
    readonly struct Shape
    {
        public readonly double W, Crude, People;
        public Shape(double w, double crude, double people) { W = w; Crude = crude; People = people; }
    }

    Shape ReadShape(ReadOnlySpan<double> ring, int r, int k)
    {
        double all = 0, fight = 0, crude = 0;
        for (int i = 0; i < FamSlots; i++)
        {
            double n = ring[SlotOf(i, k)];
            if (n <= 0) continue;
            var (lo, hi) = CohortAges(i, r);
            all += n;
            fight += n * Within(lo, hi, 15, 45);
            crude += n * CohortHazard(i, r);
        }
        return all > 0 ? new Shape(0.5 * fight / all, crude / all, all) : new Shape(0, 0, 0);
    }

    /// <summary>
    /// The stable population at level m, infant nursing and growth r a year, poured into the ring for a 1 January of a
    /// year with year mod 5 = <paramref name="r5"/> and newest period k; scaled to <paramref name="total"/> thousands.
    /// </summary>
    void StableRing(double m, double nursing, double growth, int r5, int k, double total, Span<double> ring)
    {
        Span<double> l = stackalloc double[MaxAge + 2];
        LifeTable(m, nursing, l);
        Span<double> dens = stackalloc double[MaxAge + 1];
        double g = Math.Max(-0.05, Math.Min(0.05, growth)), sum = 0;
        for (int a = 0; a <= MaxAge; a++) { dens[a] = Math.Pow(1 + g, -(a + 0.5)) * (l[a] + l[a + 1]) / 2; sum += dens[a]; }
        ring.Clear();
        for (int i = 0; i < FamSlots; i++)
        {
            var (lo, hi) = CohortAges(i, r5);
            double n = 0;
            int top = double.IsPositiveInfinity(hi) ? MaxAge + 1 : (int)Math.Ceiling(hi);
            for (int a = (int)Math.Floor(lo); a < top && a <= MaxAge; a++)
            {
                double o = Math.Min(a + 1, hi) - Math.Max(a, lo);
                if (o > 0) n += dens[a] * o;
            }
            ring[SlotOf(i, k)] += n;
        }
        double s = 0;
        foreach (var x in ring) s += x;
        if (s > 0) for (int i = 0; i < ring.Length; i++) ring[i] *= total / s;
    }

    /// <summary>The adult (15–49) background death rate of a ring at level m.</summary>
    double AdultRate(ReadOnlySpan<double> ring, int r, int k, double m)
    {
        double people = 0, dead = 0;
        for (int i = 0; i < FamSlots; i++)
        {
            double n = ring[SlotOf(i, k)];
            if (n <= 0) continue;
            var (lo, hi) = CohortAges(i, r);
            double w = Within(lo, hi, 15, 50);
            if (w <= 0) continue;
            // The adult part of the cohort at the adult part's own rate.
            double a = Math.Max(lo, 15), z = double.IsPositiveInfinity(hi) ? 50 : Math.Min(hi, 50);
            people += n * w;
            dead += n * w * Math.Min(1, MeanHazard(a, Math.Max(a, z)) * m);
        }
        return people > 0 ? dead / people : D.FamilyAdult * m;
    }

    // ------------------------------------------------------------------ a new game

    /// <summary>
    /// At a new game, after wages and settlement have settled (NewGame, after SettleWages): each culture's regime from
    /// its home, and each province's ages, place factor, married shares and rates (design "New game").
    /// </summary>
    void InitFamily()
    {
        if (!D.FamilyEnabled || Data.MarriageRegimes.Count == 0) return;
        int n = Map.Count;
        double[] A() => new double[n];
        var f = State.Family = new FamilyState
        {
            Ages = new double[n * FamSlots], Year = Date.Year, AdultDeaths = A(), Place = A(), Level = A(), Infant = A(),
            BirthHunger = A(), PriceLast = A(), HungerYear = A(), PriceYear = A(), Newborn = A(), CrisisYoung = A(), CrisisAdult = A(), Share0 = A(),
        };
        Array.Fill(f.BirthHunger, 1.0);
        if (D.FamilyMovesEnabled) { f.MenShort = A(); f.LeftClass = new double[n * Data.PopClasses.Count]; } // stage 2 (FamilyMoves.cs)
        f.RegimeOf = ResolveRegimes(out _);
        double placeSum = 0, placeW = 0;
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea || TotalPop(p) <= 0) continue;
            CalibrateProvince(p);
            placeSum += f.Place[p] * TotalPop(p);
            placeW += TotalPop(p);
        }
        // Provinces empty at the start take their peopled neighbours' place (or the world's), for whoever settles them.
        double world = placeW > 0 ? placeSum / placeW : 1;
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea || f.Place[p] > 0) continue;
            double s = 0; int c = 0;
            foreach (int q in Map.Provinces[p].Neighbors)
                if (!Map.Provinces[q].Sea && TotalPop(q) > 0 && f.Place[q] > 0) { s += f.Place[q]; c++; }
            f.Place[p] = c > 0 ? s / c : world;
            f.Level[p] = f.Place[p];
            f.AdultDeaths[p] = D.FamilyAdult * f.Place[p];
            f.Infant[p] = InfantMortality(f.Place[p], 1);
        }
    }

    /// <summary>
    /// Each culture's regime (by index), from its home: the province holding most of it now, its main religion, and
    /// the home's climate and coordinates (common/marriage_regimes, the header). <paramref name="byClimate"/>: how many
    /// were placed only by their home's climate, or took the fallback.
    /// </summary>
    public int[] ResolveRegimes(out (int ByClimate, int Fallback) unplaced)
    {
        int nc = Data.Cultures.Count, nr = Data.Religions.Count;
        var home = new int[nc];
        var homeSize = new double[nc];
        Array.Fill(home, -1);
        var rel = new double[nc * Math.Max(1, nr)];
        for (int p = 0; p < Map.Count; p++)
        {
            var pops = State.Provinces[p].Pops;
            if (pops.Count == 0) continue;
            // People of each culture in this province (a handful of groups: a linear pass per culture present).
            for (int i = 0; i < pops.Count; i++)
            {
                int c = pops[i].Culture;
                if (c < 0 || c >= nc) continue;
                if (pops[i].Religion >= 0 && pops[i].Religion < nr) rel[c * nr + pops[i].Religion] += pops[i].Size;
                bool first = true;
                for (int j = 0; j < i; j++) if (pops[j].Culture == c) { first = false; break; }
                if (!first) continue;
                double s = 0;
                foreach (var g in pops) if (g.Culture == c) s += g.Size;
                if (s > homeSize[c]) { homeSize[c] = s; home[c] = p; }
            }
        }
        var order = Data.MarriageRegimes.All.OrderBy(r => r.Order).ThenBy(r => r.Index).ToArray();
        int fallback = Math.Max(0, Data.MarriageRegimes.IndexOf(D.FamilyRegimeFallback));
        var result = new int[nc];
        int byClimate = 0, fell = 0;
        for (int c = 0; c < nc; c++)
        {
            int religion = -1; double best = 0;
            for (int r = 0; r < nr; r++) if (rel[c * nr + r] > best) { best = rel[c * nr + r]; religion = r; }
            int found = -1;
            foreach (var reg in order)
                if (reg.Where.Any(w => RegimeMatches(w, c, religion, home[c], false))) { found = reg.Index; break; }
            if (found < 0)
                foreach (var reg in order)
                    if (reg.Where.Any(w => w.NoCoordinates && RegimeMatches(w, c, religion, home[c], true))) { found = reg.Index; byClimate++; break; }
            if (found < 0) { found = fallback; fell++; }
            result[c] = found;
        }
        unplaced = (byClimate, fell);
        return result;
    }

    bool RegimeMatches(RegimeWhere w, int culture, int religion, int home, bool climateOnly)
    {
        bool coords = Map.HasCoordinates;
        if (w.NoCoordinates && coords && !climateOnly) return false;
        if (w.Cultures.Count > 0 && !w.Cultures.Contains(Data.Cultures[culture].Id)) return false;
        if (w.Religions.Count > 0 && (religion < 0 || !w.Religions.Contains(Data.Religions[religion].Id))) return false;
        if (w.Climates.Count > 0 && (home < 0 || Geo(home) is not { } geo || !w.Climates.Contains(geo.Climate))) return false;
        if (w.LatMin != null || w.LatMax != null || w.LonMin != null || w.LonMax != null)
        {
            if (!coords || home < 0 || Map.Provinces[home].Lat is not double lat || Map.Provinces[home].Lon is not double lon) return false;
            if (lat < (w.LatMin ?? -90) || lat > (w.LatMax ?? 90) || lon < (w.LonMin ?? -180) || lon > (w.LonMax ?? 180)) return false;
        }
        return true;
    }

    /// <summary>
    /// Solves the province's place factor so that its natural increase on day 1 (its pop_growth modifiers included) is
    /// family_start_growth, with its ages the stable population of that rate, and sets its state from the solution.
    /// </summary>
    void CalibrateProvince(int p)
    {
        var f = Fam;
        var pops = State.Provinces[p].Pops;
        var jobs = Jobs(p);
        double total = TotalPop(p);
        double growthMod = ProvinceMod(p, ModKeys.PopGrowth);
        double modFactor = MortalityModFactor(p);
        int y = f.Year, r5 = Mod5(y), k = FloorDiv5(y);
        int ng = pops.Count;
        // What does not depend on the place: each group's regime, its level at place 1, the squeeze less its deaths term.
        var reg = new MarriageRegimeDef[ng];
        var k1 = new double[ng];
        var sRest = new double[ng];
        double nursing = 0;
        for (int i = 0; i < ng; i++)
        {
            var g = pops[i];
            reg[i] = RegimeOf(g);
            k1[i] = FamilyLevel(p, g, reg[i], 1, modFactor);
            sRest[i] = Squeeze(p, g, reg[i], jobs, D.FamilyAdult, 0, null); // with adult deaths at the reference: its deaths term is 0
            nursing += g.Size * reg[i].Nursing;
        }
        nursing /= Math.Max(1e-12, total);
        double kBar = 0;
        for (int i = 0; i < ng; i++) kBar += pops[i].Size * k1[i];
        kBar /= Math.Max(1e-12, total);
        double target = D.FamilyStartGrowth, shapeGrowth = target - growthMod;
        Span<double> ring = stackalloc double[FamSlots];

        double Natural(double place, Span<double> ringOut, out double adult)
        {
            StableRing(place * kBar, nursing, shapeGrowth, r5, k, total, ringOut);
            var sh = ReadShape(ringOut, r5, k);
            adult = AdultRate(ringOut, r5, k, place * kBar);
            double deathsTerm = -D.FamilyDeathsFree * Math.Log(Math.Max(1e-6, adult / D.FamilyAdult));
            double net = 0;
            for (int i = 0; i < ng; i++)
            {
                var g = pops[i];
                var t = Targets(g, reg[i], sRest[i] + deathsTerm, adult);
                double m = place * k1[i];
                double births = BirthsOf(g, reg[i], sh.W, t.Married, 1);
                double deaths = sh.Crude * m + births * InfantMortality(m, reg[i].Nursing);
                net += g.Size * (births - deaths);
            }
            return net / Math.Max(1e-12, total) + growthMod;
        }

        double lo = Math.Log(D.FamilyPlaceMin), hi = Math.Log(D.FamilyPlaceMax);
        double place;
        if (Natural(Math.Exp(lo), ring, out _) <= target) place = Math.Exp(lo);
        else if (Natural(Math.Exp(hi), ring, out _) >= target) place = Math.Exp(hi);
        else
        {
            for (int it = 0; it < 40 && hi - lo > 1e-7; it++)
            {
                double mid = (lo + hi) / 2;
                if (Natural(Math.Exp(mid), ring, out _) > target) lo = mid; else hi = mid;
            }
            place = Math.Exp((lo + hi) / 2);
        }
        Natural(place, ring, out double adultRate);
        for (int s = 0; s < FamSlots; s++) f.Ages[p * FamSlots + s] = ring[s];
        f.Place[p] = place;
        f.Level[p] = place * kBar; // the level the calibration's ages were made with (SetRates sets each year's)
        f.AdultDeaths[p] = adultRate;
        f.BirthHunger[p] = 1;
        f.Share0[p] = ShareFighting(p);
        SetRates(p, initial: true);
    }

    /// <summary>Births a head of a group: women 15–44 a head × married × fertility × hunger × (1 − culling) × class.</summary>
    double BirthsOf(PopGroup g, MarriageRegimeDef r, double w, double married, double hunger, Breakdown? b = null, double premium = 1)
    {
        double cls = g.Class == NobleClass ? 1 + (D.FamilyNobleFertility - 1) * premium : 1;
        b?.Base($"Women 15–44 {Breakdown.Num(w * 100, 1)}% of the people, {Breakdown.Num(married * 100, 0)}% of them married, {Breakdown.Num(r.Fertility, 2)} births each a year", w * married * r.Fertility);
        if (hunger < 1) b?.Pct("Last year's hunger", hunger - 1);
        if (r.Culling > 0) b?.Pct("Infanticide and abandonment", -r.Culling);
        if (cls != 1) b?.Pct("Nobles", cls - 1);
        return w * married * r.Fertility * hunger * (1 - r.Culling) * cls;
    }

    // ------------------------------------------------------------------ the yearly pass (design §3)

    /// <summary>1 January, first of the yearly updates (so the ledger's marriages close with the old year): ages the ring, takes the year's births in, sets the year's rates.</summary>
    void YearlyFamily()
    {
        if (FamilyOn) FamilyPass(Date.Year);
    }

    /// <summary>The yearly pass that opens <paramref name="year"/>; returns the marriages of the year closed (thousands).</summary>
    double FamilyPass(int year)
    {
        var f = Fam;
        int closing = f.Year;
        if (year <= closing) return 0;
        int rOld = Mod5(closing), kOld = FloorDiv5(closing), kNew = FloorDiv5(year);
        int n = Map.Count;
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            var ring = f.Ages.AsSpan(p * FamSlots, FamSlots);
            double total = TotalPop(p);
            // a. Close last year: the ages' ordinary deaths at last year's level, the year's births, a new period.
            double m = f.Level[p] > 0 ? f.Level[p] : f.Place[p];
            double adultPeople = 0, adultDead = 0;
            for (int i = 0; i < FamSlots; i++)
            {
                int s = SlotOf(i, kOld);
                double c = ring[s];
                if (c <= 0) continue;
                var (lo, hi) = CohortAges(i, rOld);
                double dead = c * Math.Min(1, CohortHazard(i, rOld) * m);
                double w = Within(lo, hi, 15, 50);
                if (w > 0)
                {
                    double a = Math.Max(lo, 15), z = double.IsPositiveInfinity(hi) ? 50 : Math.Min(hi, 50);
                    adultPeople += c * w;
                    adultDead += c * w * Math.Min(1, MeanHazard(a, Math.Max(a, z)) * m);
                }
                ring[s] = c - dead;
            }
            ring[SlotOf(0, kOld)] += f.Newborn[p];
            for (int kk = kOld + 1; kk <= kNew && kk <= kOld + 10; kk++)
            {
                int s = SlotOf(0, kk);
                ring[FamOlder] += ring[s];
                ring[s] = 0;
            }
            double sum = 0;
            foreach (var x in ring) sum += x;
            if (total <= 0) { ring.Clear(); f.Newborn[p] = f.CrisisYoung[p] = f.CrisisAdult[p] = f.HungerYear[p] = f.PriceYear[p] = 0; continue; }
            if (sum > 1e-12) { double scale = total / sum; for (int i = 0; i < FamSlots; i++) ring[i] *= scale; }
            else StableRing(m, 1, 0, Mod5(year), kNew, total, ring); // people where the ring held none (settled from empty)
            // The adult death rate with its ten-year memory: the year's ordinary and crisis deaths at 15–49.
            if (adultPeople > 1e-12)
            {
                double rate = (adultDead + f.CrisisAdult[p]) / adultPeople;
                f.AdultDeaths[p] += D.FamilyAdultMemory * (Math.Min(1, rate) - f.AdultDeaths[p]);
            }
            // Last year's hunger and prices.
            f.BirthHunger[p] = Math.Clamp(1 - D.FamilyHungerBirths * f.HungerYear[p] / 12, 0, 1);
            f.PriceLast[p] = f.PriceYear[p] / 12;
            f.HungerYear[p] = f.PriceYear[p] = f.Newborn[p] = f.CrisisYoung[p] = f.CrisisAdult[p] = 0;
        }
        f.Year = year;
        if (FamilyMovesOn) FamilyMoves(); // stage 2 (FamilyMoves.cs): men missing, leavers by route, vocations
        double marriages = 0;
        var byRealm = new double[State.Countries.Count];
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
            double m = SetRates(p, initial: false);
            marriages += m;
            if (State.Provinces[p].Owner >= 0) byRealm[State.Provinces[p].Owner] += m;
        }
        ChronicleMarriageBooms(year - 1, byRealm);
        return marriages;
    }

    /// <summary>
    /// The chronicle's marriage booms (design, ledger and chronicle): a realm whose weddings of the year just closed
    /// are more than family_boom × its mean of the five years before (the ledger's rows), as after a great mortality.
    /// </summary>
    void ChronicleMarriageBooms(int closed, double[] byRealm)
    {
        if (!Chronicle.Started) return;
        for (int c = 0; c < byRealm.Length; c++)
        {
            if (byRealm[c] <= 0 || !State.Countries[c].Alive) continue;
            double sum = 0; int years = 0;
            for (int y = closed - 5; y < closed; y++)
            {
                float v = Ledger.Value("marriages", y, c);
                if (float.IsNaN(v)) continue;
                sum += v; years++;
            }
            if (years < 5 || sum <= 0 || byRealm[c] <= D.FamilyBoom * sum / years) continue;
            Record("marriage_boom", Importance.Minor,
                $"In {CountryName(c)} there were {byRealm[c] / (sum / years):F1} times the usual weddings in {closed}, as widows and widowers remarried and heirs took up empty holdings.",
                new[] { c }, tone: 1);
        }
    }

    // ------------------------------------------------------------------ the laboratory (tests only)

    /// <summary>
    /// Tests: a living standard (province, class → welfare ratio) read in place of wages', or null (the game's).
    /// Not saved; never set in a game.
    /// </summary>
    internal Func<int, int, double>? FamilyWelfareOverride;

    /// <summary>
    /// Tests: one year of family alone, the rest of the world held still and no crises. Every group grows by its
    /// births less its deaths (the modifiers and hunger left out), its surviving infants join the ring, and the pass
    /// opens the next year. Returns the year's marriages (thousands).
    /// </summary>
    internal double FamilyLabYear()
    {
        var f = Fam;
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            double born = 0;
            foreach (var g in State.Provinces[p].Pops)
            {
                born += g.Size * g.Births;
                g.Size *= 1 + g.Births - g.Deaths;
            }
            f.Newborn[p] += born * (1 - f.Infant[p]);
        }
        return FamilyPass(f.Year + 1);
    }

    /// <summary>Tests: every culture under one regime, and every province calibrated again as at a new game.</summary>
    internal void FamilyRecalibrate(string regime)
    {
        var f = Fam;
        int r = Data.MarriageRegimes.IndexOf(regime);
        if (r < 0) throw new ArgumentException($"no marriage regime '{regime}'");
        Array.Fill(f.RegimeOf, r);
        for (int p = 0; p < Map.Count; p++)
            if (!Map.Provinces[p].Sea && TotalPop(p) > 0) CalibrateProvince(p);
    }

    /// <summary>Tests: an epidemic's dead by age (as Disease.KillPops tells it), already taken from the groups.</summary>
    internal void FamilyLabEpidemic(Outbreak o, int p, double dead) => FamilyEpidemicKill(o, p, dead);

    /// <summary>
    /// Steps c–f of the pass for one province: each group's squeeze and targets, its married share moved toward the
    /// target (set to it at the start, and for a group with no rates yet), its births and deaths; the province's level
    /// and infant mortality. Marriages are counted in the ledger.
    /// </summary>
    double SetRates(int p, bool initial)
    {
        var f = Fam;
        var ps = State.Provinces[p];
        var pops = ps.Pops;
        int r5 = Mod5(f.Year), k = FloorDiv5(f.Year);
        var ring = f.Ages.AsSpan(p * FamSlots, FamSlots);
        var sh = ReadShape(ring, r5, k);
        var jobs = Jobs(p);
        double modFactor = MortalityModFactor(p), place = f.Place[p], adult = f.AdultDeaths[p], hunger = f.BirthHunger[p];
        double background = AdultRate(ring, r5, k, f.Level[p] > 0 ? f.Level[p] : place);
        double levelSum = 0, size = 0, infantSum = 0, birthSum = 0, marriages = 0;
        foreach (var g in pops)
        {
            var r = RegimeOf(g);
            double s = Squeeze(p, g, r, jobs, adult, f.PriceLast[p], null);
            double premium = NoblePremium(p, g);
            var t = Targets(g, r, s, background, null, MenAtHome(p), premium);
            double before = g.Married;
            if (initial || (g.Births == 0 && g.Deaths == 0)) g.Married = t.Married;
            else if (t.Married > g.Married) g.Married += D.FamilyMarryUp * (t.Married - g.Married);
            else g.Married -= Math.Min(g.Married - t.Married, D.FamilyMarryDown * g.Married);
            g.Married = Math.Clamp(g.Married, 0, 1);
            double m = FamilyLevel(p, g, r, place, modFactor);
            double imr = InfantMortality(m, r.Nursing);
            g.Births = BirthsOf(g, r, sh.W, g.Married, hunger, null, premium);
            g.Deaths = sh.Crude * m + g.Births * imr;
            levelSum += g.Size * m;
            size += g.Size;
            infantSum += g.Size * g.Births * imr;
            birthSum += g.Size * g.Births;
            if (!initial)
            {
                // First marriages replace those ageing out (a thirtieth of the married a year), remarriages the widowed,
                // and a rise in the married share is that many more weddings.
                double rem = r.Remarriage * (g.Religion >= 0 && g.Religion < Data.WidowRemarriageOf.Length ? Data.WidowRemarriageOf[g.Religion] : 1);
                marriages += sh.W * g.Size * (g.Married / 30 + g.Married * background * rem + Math.Max(0, g.Married - before));
            }
        }
        f.Level[p] = size > 0 ? levelSum / size : place;
        f.Infant[p] = birthSum > 0 ? infantSum / birthSum : InfantMortality(f.Level[p], 1);
        if (!initial && ps.Owner >= 0 && marriages > 0) Ledger.Track("marriages", marriages, ps.Owner);
        return marriages;
    }

    // ------------------------------------------------------------------ the monthly pass (Economy.MonthlyPopulation)

    /// <summary>A group's yearly growth with family on: births − ordinary deaths + the pop_growth modifiers − famine deaths.</summary>
    double FamilyRate(PopGroup g, double growthMod, double hunger) => g.Births - g.Deaths + growthMod - FamineDeathRate(g, hunger);

    /// <summary>
    /// After a province's groups have grown this month: the year's running sums (hunger, food price, births surviving
    /// their first year), the famine's dead spread by age (<paramref name="famineDead"/>, thousands), and the ledger's
    /// births and deaths.
    /// </summary>
    void FamilyMonth(int p, double famineDead)
    {
        var f = Fam;
        var ps = State.Provinces[p];
        f.HungerYear[p] += ps.Hunger;
        if (ps.FoodPrice > 0) f.PriceYear[p] += Math.Log(ps.FoodPrice);
        double births = 0, deaths = 0;
        foreach (var g in ps.Pops) { births += g.Size * g.Births / 12; deaths += g.Size * g.Deaths / 12; }
        f.Newborn[p] += births * (1 - f.Infant[p]);
        if (famineDead > 0)
        {
            Span<double> w = stackalloc double[FamSlots];
            int r = Mod5(f.Year), k = FloorDiv5(f.Year);
            for (int i = 0; i < FamSlots; i++) w[SlotOf(i, k)] = FamineWeight(i, r);
            FamilyKill(p, famineDead, w);
        }
        if (ps.Owner >= 0 && births > 0)
        {
            Ledger.Track("births", births, ps.Owner);
            Ledger.Track("ordinary_deaths", deaths, ps.Owner);
            Ledger.Track("infant_deaths", births * f.Infant[p], ps.Owner);
        }
    }

    // ------------------------------------------------------------------ crises by age (design §5)

    /// <summary>
    /// Spreads <paramref name="dead"/> thousands (already taken from the groups) across the province's ring by weights a
    /// head per slot, and widows the married: each group's married share × (1 − adults killed ÷ adults).
    /// </summary>
    void FamilyKill(int p, double dead, ReadOnlySpan<double> weight)
    {
        var f = Fam;
        var ring = f.Ages.AsSpan(p * FamSlots, FamSlots);
        int r = Mod5(f.Year), k = FloorDiv5(f.Year);
        double wsum = 0;
        for (int s = 0; s < FamSlots; s++) wsum += Math.Max(0, ring[s]) * weight[s];
        if (wsum <= 0 || dead <= 0) return;
        double adults = 0, adultsKilled = 0;
        for (int i = 0; i < FamSlots; i++)
        {
            int s = SlotOf(i, k);
            double c = ring[s];
            if (c <= 0) continue;
            double x = Math.Min(0.95 * c, dead * c * weight[s] / wsum);
            var (lo, hi) = CohortAges(i, r);
            double young = Within(lo, hi, 0, 15), adult = Within(lo, hi, 15, 50);
            f.CrisisYoung[p] += x * young;
            f.CrisisAdult[p] += x * adult;
            adults += c * adult;
            adultsKilled += x * adult;
            ring[s] = c - x;
        }
        if (adults <= 0 || adultsKilled <= 0) return;
        double keep = Math.Clamp(1 - adultsKilled / adults, 0, 1);
        foreach (var g in State.Provinces[p].Pops) g.Married *= keep;
    }

    /// <summary>
    /// Disease.KillPops's hook: the epidemic's dead by age. Those born since the province's previous outbreak of the
    /// disease have no immunity (weight 1); the older are susceptible as far as the disease's immune stock leaves them
    /// (1 − immune ÷ the older). With a ten-year interval the dead are mostly children: the children's plague, without
    /// a rule of its own (design §5).
    /// </summary>
    void FamilyEpidemicKill(Outbreak o, int p, double dead)
    {
        if (dead <= 0) return;
        var f = Fam;
        var ring = f.Ages.AsSpan(p * FamSlots, FamSlots);
        int r = Mod5(f.Year), k = FloorDiv5(f.Year);
        // Years since the previous outbreak, from the day this one started; −1: none before, so nobody is immune by age.
        double since = o.PriorYears < 0 ? double.PositiveInfinity : o.PriorYears + (State.Day - o.StartDay) / 365.0;
        Span<double> young = stackalloc double[FamSlots];
        double older = 0;
        for (int i = 0; i < FamSlots; i++)
        {
            int s = SlotOf(i, k);
            var (lo, hi) = CohortAges(i, r);
            young[s] = double.IsPositiveInfinity(since) ? 1 : Within(lo, hi, 0, since);
            older += Math.Max(0, ring[s]) * (1 - young[s]);
        }
        var imm = Epi.Diseases[o.Disease].Immune;
        double immune = p < imm.Length ? imm[p] : 0;
        double susceptible = older > 0 ? 1 - Math.Min(1, immune / older) : 1;
        Span<double> w = stackalloc double[FamSlots];
        for (int s = 0; s < FamSlots; s++) w[s] = young[s] + (1 - young[s]) * susceptible;
        FamilyKill(p, dead, w);
    }

    /// <summary>Seed's hook: years since the province's previous outbreak of the disease (−1 if none), read before it is overwritten.</summary>
    double FamilyPriorYears(int lastStart) => lastStart == NeverDay ? -1 : Math.Min(1000, Math.Max(0, (State.Day - lastStart) / 365.0));

    /// <summary>
    /// The death rate a year of the people who could be immune to a disease: those old enough to have lived through
    /// the province's last outbreak of it (all the people if it never struck), at the province's level (disease's
    /// StepImmunity reads it in place of its flat ordinary_death_rate).
    /// </summary>
    public double FamilyImmuneDeathRate(int disease, int p)
    {
        var f = Fam;
        double since = YearsSinceOutbreak(disease, p);
        int r = Mod5(f.Year), k = FloorDiv5(f.Year);
        double people = 0, dead = 0;
        for (int i = 0; i < FamSlots; i++)
        {
            double c = f.Ages[p * FamSlots + SlotOf(i, k)];
            if (c <= 0) continue;
            var (lo, hi) = CohortAges(i, r);
            double w = since < 0 || lo >= since ? 1 : 1 - Within(lo, hi, 0, since);
            if (w <= 0) continue;
            people += c * w;
            dead += c * w * (w >= 1 ? CohortHazard(i, r) : MeanHazard(since, Math.Max(since, hi)));
        }
        double m = f.Level[p] > 0 ? f.Level[p] : 1;
        return people > 0 ? Math.Min(1, dead / people * m) : Data.DiseaseDefines.OrdinaryDeathRate;
    }

    /// <summary>
    /// One line for validate: each regime's share of the people at the start, the cultures placed only by their home's
    /// climate or by the fallback, and the place factors the calibration found (people-weighted 10th, 50th and 90th
    /// percentiles, and the provinces held at a bound).
    /// </summary>
    public string FamilySummary()
    {
        if (!FamilyOn) return "Family: off";
        var f = Fam;
        var people = new double[Data.MarriageRegimes.Count];
        int nc = Data.PopClasses.Count;
        var classNet = new double[nc];
        var classSize = new double[nc];
        var places = new List<(double Place, double People)>();
        int atBound = 0;
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            foreach (var g in State.Provinces[p].Pops)
            {
                people[RegimeOf(g).Index] += g.Size;
                classNet[g.Class] += g.Size * (g.Births - g.Deaths);
                classSize[g.Class] += g.Size;
            }
            double n = TotalPop(p);
            if (n <= 0) continue;
            places.Add((f.Place[p], n));
            if (f.Place[p] <= D.FamilyPlaceMin * 1.0001 || f.Place[p] >= D.FamilyPlaceMax * 0.9999) atBound++;
        }
        double all = people.Sum();
        var shares = Enumerable.Range(0, people.Length).Where(i => people[i] > 0).OrderByDescending(i => people[i])
            .Select(i => $"{Data.MarriageRegimes[i].Id} {people[i] / all * 100:F1}%");
        places.Sort((a, b) => a.Place.CompareTo(b.Place));
        double total = places.Sum(x => x.People);
        double Quantile(double q)
        {
            double run = 0;
            foreach (var (pl, n) in places) { run += n; if (run >= q * total) return pl; }
            return places.Count > 0 ? places[^1].Place : 0;
        }
        ResolveRegimes(out var unplaced);
        return $"Family: regimes by people {string.Join(", ", shares)}; cultures placed by climate only {unplaced.ByClimate}, by the fallback {unplaced.Fallback}; " +
               $"place factor p10/p50/p90 {Quantile(0.1):F2}/{Quantile(0.5):F2}/{Quantile(0.9):F2}, {atBound} provinces at a bound; " +
               "births less deaths by class per 1,000: " + string.Join(", ", Enumerable.Range(0, nc).Where(c => classSize[c] > 0)
                   .Select(c => $"{Data.PopClasses[c].Id} {classNet[c] / classSize[c] * 1000:+0.0;-0.0}"));
    }

    // ------------------------------------------------------------------ explanations (the province section)

    /// <summary>
    /// A group's marriage: women's age at first marriage, the share never marrying and the married share's target, with
    /// the squeeze's terms as lines of <paramref name="b"/> (in years of age).
    /// </summary>
    public (double Age, double Single, double Target) ExplainMarriage(int p, PopGroup g, Breakdown b)
    {
        if (!FamilyOn) return (0, 0, 0);
        var f = Fam;
        var r = RegimeOf(g);
        var sq = new Breakdown();
        double s = Squeeze(p, g, r, Jobs(p), f.AdultDeaths[p], f.PriceLast[p], sq);
        b.Base($"{r.Name} custom ({r.Household} households{(r.Placeholder ? "; placeholder numbers" : "")})", r.Age0);
        foreach (var l in sq.Lines)
            if (l.Kind == Breakdown.Kind.Add) b.Add(l.Label, l.Value * r.AgeFlex);
        var ring = f.Ages.AsSpan(p * FamSlots, FamSlots);
        var t = Targets(g, r, s, AdultRate(ring, Mod5(f.Year), FloorDiv5(f.Year), f.Level[p] > 0 ? f.Level[p] : f.Place[p]), b, MenAtHome(p), NoblePremium(p, g));
        b.Note($"Squeeze {Breakdown.Signed(s, 2)}: × {Breakdown.Num(r.AgeFlex, 1)} years of age and {Breakdown.Num(r.SingleFlex * 100, 0)} points never marrying each");
        return (t.Age, t.Single, t.Married);
    }

    /// <summary>A group's marriage targets as ExplainMarriage gives them, without the explanation (for statistics).</summary>
    public (double Age, double Single, double Target) MarriageTargets(int p, PopGroup g)
    {
        if (!FamilyOn) return (0, 0, 0);
        var f = Fam;
        var r = RegimeOf(g);
        double s = Squeeze(p, g, r, Jobs(p), f.AdultDeaths[p], f.PriceLast[p], null);
        var ring = f.Ages.AsSpan(p * FamSlots, FamSlots);
        var t = Targets(g, r, s, AdultRate(ring, Mod5(f.Year), FloorDiv5(f.Year), f.Level[p] > 0 ? f.Level[p] : f.Place[p]), null, MenAtHome(p), NoblePremium(p, g));
        return (t.Age, t.Single, t.Married);
    }

    /// <summary>A group's births a head this year, explained.</summary>
    public double ExplainBirths(int p, PopGroup g, Breakdown b)
    {
        if (!FamilyOn) return 0;
        var f = Fam;
        var sh = ReadShape(f.Ages.AsSpan(p * FamSlots, FamSlots), Mod5(f.Year), FloorDiv5(f.Year));
        double v = BirthsOf(g, RegimeOf(g), sh.W, g.Married, f.BirthHunger[p], b, NoblePremium(p, g));
        b.Note("Set on 1 January; the married share moves toward its target over the years");
        return v;
    }

    /// <summary>A group's ordinary deaths a head this year, explained: the schedule by age × its level, and the infants.</summary>
    public double ExplainDeaths(int p, PopGroup g, Breakdown b)
    {
        if (!FamilyOn) return 0;
        var f = Fam;
        var r = RegimeOf(g);
        var sh = ReadShape(f.Ages.AsSpan(p * FamSlots, FamSlots), Mod5(f.Year), FloorDiv5(f.Year));
        var lb = new Breakdown();
        double m = FamilyLevel(p, g, r, f.Place[p], MortalityModFactor(p), lb);
        double imr = InfantMortality(m, r.Nursing);
        b.Add($"Deaths by age: the reference schedule ({Breakdown.Num(sh.Crude * 1000, 1)} per 1,000 for these ages) × level {Breakdown.Num(m, 2)}", sh.Crude * m);
        b.Add($"Infants: {Breakdown.Num(imr * 1000, 0)} of 1,000 born die in their first year (nursing ×{Breakdown.Num(r.Nursing, 2)})", g.Births * imr);
        foreach (var l in lb.Lines) b.Note($"Level: {l.Label} {(l.Kind == Breakdown.Kind.Percent ? Breakdown.SignedPct(l.Value) : Breakdown.Num(l.Value, 2))}");
        var (e0, e20) = LifeExpectancy(m, r.Nursing);
        b.Note($"Life expectancy in a normal year: {Breakdown.Num(e0, 0)} at birth, {Breakdown.Num(e20, 0)} more at 20");
        return sh.Crude * m + g.Births * imr;
    }

    /// <summary>PopGrowthRate with family on: births less deaths, the pop_growth modifiers and this month's hunger.</summary>
    double ExplainFamilyGrowth(int p, PopGroup g, Breakdown? b)
    {
        double mod = ProvinceMod(p, ModKeys.PopGrowth);
        double hunger = State.Provinces[p].Hunger, famine = FamineDeathRate(g, hunger);
        b?.Add("Births", g.Births);
        b?.Add("Deaths (ordinary, with infants)", -g.Deaths);
        if (mod != 0) b?.Add("Modifiers", mod);
        if (famine > 0) b?.Add($"Hunger {hunger * 100:F0}%: deaths", -famine);
        b?.Note("Births and deaths: the family system (marriage, ages), set each 1 January");
        return g.Births - g.Deaths + mod - famine;
    }

    // ------------------------------------------------------------------ the population account (PopulationAccount.cs)

    /// <summary>One month of a group's change with family on, by cause: births (and those hunger cost), deaths, war, other modifiers, famine.</summary>
    void AccountFamily(PopulationAccount a, int p, PopGroup g, double growthMod, double hunger)
    {
        double mth = g.Size / 12.0;
        double hf = Fam.BirthHunger[p];
        double born = g.Births, full = hf > 1e-9 ? born / hf : born;
        double war = WarGrowthMod(p);
        a.Add(PopFlow.Births, p, full * mth);
        a.Add(PopFlow.FamineBirths, p, (born - full) * mth);
        a.Add(PopFlow.Deaths, p, -g.Deaths * mth);
        a.Add(PopFlow.War, p, war * mth);
        a.Add(PopFlow.Natural, p, (growthMod - war) * mth);
        a.Add(PopFlow.FamineDeaths, p, -FamineDeathRate(g, hunger) * mth);
    }

    // ------------------------------------------------------------------ invariants

    void CheckFamilyInvariants(Action<string> bad)
    {
        if (!FamilyOn) return;
        var f = Fam;
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            string where = $"province {p} ({ProvinceName(p)})";
            double sum = 0;
            for (int s = 0; s < FamSlots; s++)
            {
                double v = f.Ages[p * FamSlots + s];
                if (!double.IsFinite(v) || v < -1e-9) bad($"{where}: ages slot {s} = {v}");
                sum += v;
            }
            // The ring is set to the people at each pass; between passes the groups grow month by month and migrants
            // come and go, so only a gross mismatch is a fault (a ring left empty under people is filled at the pass).
            double total = TotalPop(p);
            if (total > 1e-3 && sum > 0 && (sum > 4 * total || sum < total / 4)) bad($"{where}: ages sum to {sum}, people {total}");
            if (!(f.AdultDeaths[p] >= 0 && f.AdultDeaths[p] <= 1) || !(f.Place[p] > 0) || !(f.Infant[p] >= 0 && f.Infant[p] < 1) || !(f.BirthHunger[p] >= 0 && f.BirthHunger[p] <= 1))
                bad($"{where}: adult deaths {f.AdultDeaths[p]}, place {f.Place[p]}, infant {f.Infant[p]}, hunger factor {f.BirthHunger[p]}");
            foreach (var g in State.Provinces[p].Pops)
                if (!(g.Married >= 0 && g.Married <= 1) || !(g.Births >= 0 && g.Births < 0.2) || !(g.Deaths >= 0 && g.Deaths <= 1))
                    bad($"{where}: group married {g.Married}, births {g.Births}, deaths {g.Deaths}");
        }
    }
}
