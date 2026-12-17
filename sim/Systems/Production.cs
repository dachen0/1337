using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>One land class of a province in a year: the crop function's arguments and what comes off (design §1, §12).</summary>
public sealed class CropClass
{
    /// <summary>Water class index (GameData.FarmingWaterClasses: rain-fed, irrigated, paddy, terraced; -1: settlement's holdings, the extension).</summary>
    public int Water;
    public FarmingSystemDef System = null!;
    /// <summary>Kha of the class in use, what they are worth in the system's normal land, and the share sown this year.</summary>
    public double Area, Worth, Sown;
    /// <summary>Level (rations a hectare at custom), climate fit, soil, technique, the year's weather.</summary>
    public double Level, Climate, Soil = 1, Technique, Weather = 1;
    /// <summary>Customary days a hectare (with the crop-days term and the draught cover) and the crop-days factor alone.</summary>
    public double Days, CropDaysFactor = 1;
    /// <summary>The customary days against 1337's for the draught cover (stage P5a, ProductionHerds.cs; 1 without herds).</summary>
    public double DraughtDays = 1;
    /// <summary>Thousands of hands, thousand labour-days worked, days against custom, the curve's factor, its floor and ceiling.</summary>
    public double Hands, LabourDays, U, Curve, Floor, Ceiling;
    /// <summary>Thousands of rations: gross, fed to draught animals, seed reserved for next year, into the food stock.</summary>
    public double Gross, Feed, Seed, Net;
    /// <summary>Thousands of rations of seed the next sowing needs (the area the hands can work, at the system's seed a hectare).</summary>
    public double SeedNeed;
    /// <summary>Kha the days can work at the floor: the rest of the class lies idle (design §1.2; settlement's abandonment reads it).</summary>
    public double Workable;

    /// <summary>Gross rations a hectare of the class.</summary>
    public double YieldPerHa => Area > 1e-12 ? Gross / Area : 0;
    /// <summary>Gross rations a day worked.</summary>
    public double OutputPerDay => LabourDays > 1e-12 ? Gross / LabourDays : 0;
}

/// <summary>
/// Production, stage P1: crops by farming system (docs/design/production.md §1–§3, §14 P1; switch production_crops). Each
/// province's arable is split by water (settlement's stocks); each class is farmed by a farming system (data, assigned
/// from geography and the world's farming map); its output is the system's level × climate × soil × technique × the
/// year × a curve on the days worked a hectare against the system's custom (absolute, not against 1337). The seed for
/// the next sowing is reserved from the harvest (the hungry eat it first), feed comes off, and the rest enters the food
/// stock in the harvest's Gather. Wages read the derived land factor (output a hand against the land jobs' reference),
/// so every reader of land output reads the same number as the food stock.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Production stage P1 on (production_crops, with settlement and wages): crops by farming system.</summary>
    public bool ProductionCropsOn => D.ProductionCrops && SettlementOn && State.Production != null;

    ProductionState Prod => State.Production!;

    /// <summary>Thousands of rations of seed held for the next sowing (0 with production off).</summary>
    public double SeedStock(int p) => State.Production is { } pr && p < pr.Seed.Length ? pr.Seed[p] : 0;

    // ------------------------------------------------------------------ assignment (derived from geography, data and what is held; never saved)

    int[]? farmMain;          // per province: system index of the province's main class (1337's, or what an adopted crop opened)
    int[]? farmByWater;       // per province × 4: the system farming each water class
    double[]? farmFit;        // per province × systems: climate fit (NaN until asked)
    int[]? farmGrass;         // per province: system index of its grass (the first grass system whose "where" matches; -1: none)
    FarmingSystemDef[] farmSorted = Array.Empty<FarmingSystemDef>();
    int farmForage = -1;      // the forage system (a people without crops its land allows), -1: none defined

    void EnsureFarming()
    {
        int n = Map.Count, ns = Data.FarmingSystems.Count;
        if (farmMain != null && farmMain.Length == n) return;
        farmSorted = Data.FarmingSystems.All.OrderBy(s => s.Order).ThenBy(s => s.Index).ToArray();
        farmForage = farmSorted.FirstOrDefault(s => s.Kind == "forage" && s.Where.Count == 0)?.Index ?? -1;
        farmMain = new int[n];
        farmByWater = new int[n * 4];
        farmGrass = new int[n];
        farmFit = new double[n * ns];
        Array.Fill(farmFit, double.NaN);
        for (int p = 0; p < n; p++) AssignFarming(p);
    }

    /// <summary>
    /// The province's systems (design §2, §14 P1c): for each water class the first system in order whose "where" matches
    /// and whose crops its people hold; the world's farming map over it for the start. With crops taken up since 1337
    /// (ProductionCrops.cs), the system they open replaces a class's where it out-yields it (a hectare's normal yield). A
    /// class with no system its people hold takes the first of its water they do, else the forage system. A pure
    /// function of the map, the data and what is held, so a loaded game rebuilds it.
    /// </summary>
    void AssignFarming(int p)
    {
        var main = farmMain!; var byWater = farmByWater!;
        main[p] = -1; farmGrass![p] = -1;
        for (int w = 0; w < 4; w++) byWater[p * 4 + w] = -1;
        if (Map.Provinces[p].Sea) return;
        ulong start = CropsAtStart(p), held = HeldMask(p);
        Span<int> w0 = stackalloc int[4], w1 = stackalloc int[4];
        int m0 = FirstSystems(p, start, w0);
        if (Data.FarmingOverride.TryGetValue(p, out var o))
        {
            m0 = o;
            w0[WaterIndex(Data.FarmingSystems[o])] = o;
        }
        if (held != start)
        {
            // What is held now: a class keeps its 1337 system while its people hold what it names; the system a crop taken
            // up opens replaces it where it out-yields it (and where the old one is no longer held: tests and lost crops).
            FirstSystems(p, held, w1);
            for (int w = 0; w < 4; w++)
            {
                bool still = w0[w] >= 0 && SystemHeld(Data.FarmingSystems[w0[w]], held) && (w0[w] == o && Data.FarmingOverride.ContainsKey(p) || FarmMatches(Data.FarmingSystems[w0[w]], p, held));
                if (!still) w0[w] = w1[w];
                else if (w1[w] >= 0 && w1[w] != w0[w] && NormalYield(p, w1[w]) > NormalYield(p, w0[w])) w0[w] = w1[w];
            }
            int mw = m0 >= 0 ? WaterIndex(Data.FarmingSystems[m0]) : 0;
            m0 = w0[mw];
            for (int w = 0; w < 4 && m0 < 0; w++) m0 = w0[w];
        }
        for (int w = 0; w < 4; w++)
        {
            if (w0[w] < 0)
            {
                // A class with no matching system (it arises only by works, P3, or a map override): the first of its water
                // its people hold, else the forage system (a people without crops), else the first of its water.
                foreach (var s in farmSorted)
                    if (s.Kind == "crop" && WaterIndex(s) == w && SystemHeld(s, held)) { w0[w] = s.Index; break; }
                if (w0[w] < 0) w0[w] = farmForage >= 0 ? farmForage : farmSorted.FirstOrDefault(s => s.Kind == "crop" && WaterIndex(s) == w)?.Index ?? -1;
            }
            byWater[p * 4 + w] = w0[w];
        }
        if (m0 < 0) m0 = w0[0];
        main[p] = m0;
        foreach (var s in farmSorted)
            if (s.Kind == "grass" && !s.OverrideOnly && SystemHeld(s, held) && FarmMatches(s, p, held)) { farmGrass[p] = s.Index; break; }
    }

    /// <summary>The first system in order of each water class whose conditions match with <paramref name="held"/>; returns the first of all (-1: none).</summary>
    int FirstSystems(int p, ulong held, Span<int> byWater)
    {
        byWater.Fill(-1);
        int first = -1;
        foreach (var s in farmSorted)
        {
            if (s.OverrideOnly || s.Kind != "crop" || !SystemHeld(s, held) || !FarmMatches(s, p, held)) continue;
            if (first < 0) first = s.Index;
            int w = WaterIndex(s);
            if (byWater[w] < 0) byWater[w] = s.Index;
        }
        return first;
    }

    /// <summary>A hectare's normal yield of a system here (level × climate fit): what adoption and the assignment compare.</summary>
    double NormalYield(int p, int s) => Data.FarmingSystems[s].Level * ClimateFit(p, Data.FarmingSystems[s]);

    /// <summary>Does a people holding <paramref name="held"/> hold what the system names (any of its crops, all it needs)?</summary>
    static bool SystemHeld(FarmingSystemDef s, ulong held) =>
        (s.CropsMask == 0 || (held & s.CropsMask) != 0) && (held & s.NeedsMask) == s.NeedsMask;

    static int WaterIndex(FarmingSystemDef s) => Math.Max(0, Array.IndexOf(GameData.FarmingWaterClasses.ToArray(), s.Water));

    /// <summary>Does the system's "where" match the province's geography and what its people hold now? (Any block; no blocks: always.)</summary>
    public bool FarmMatches(FarmingSystemDef s, int p) => FarmMatches(s, p, HeldMask(p));

    /// <summary>Does the system's "where" match the province's geography, its people holding <paramref name="held"/>? A pure function of the map, the data and the mask.</summary>
    public bool FarmMatches(FarmingSystemDef s, int p, ulong held)
    {
        if (s.Where.Count == 0) return true;
        foreach (var w in s.Where)
        {
            if (w.CropsMask != 0 && (held & w.CropsMask) == 0 || (held & w.NeedsMask) != w.NeedsMask || (held & w.WithoutMask) != 0) continue;
            var g = Geo(p);
            if (w.Climates.Count > 0 && (g == null || !w.Climates.Contains(g.Climate))) continue;
            double rain = Rainfall(p), season = GrowingSeasonDays(p);
            if (g == null && (w.RainMin > 0 || w.SeasonMin > 0 || w.SummerRainMin > 0 || w.RiverMin > 0 || w.ElevMin > 0 || w.RoughMin > 0 || w.GddMin > 0)) continue;
            if (rain < w.RainMin || rain > w.RainMax || season < w.SeasonMin) continue;
            if (g != null && (g.SummerRain < w.SummerRainMin || g.River < w.RiverMin || g.Elev < w.ElevMin || g.Rough < w.RoughMin)) continue;
            if (w.GddMin > 0 && DegreeDays(g!) < w.GddMin) continue;
            if (Math.Abs(Latitude(p)) > w.LatAbsMax) continue;
            if (w.LonMin != null || w.LonMax != null)
            {
                if (!Map.HasCoordinates || Map.Provinces[p].Lon is not { } lon) continue;
                if (lon < (w.LonMin ?? -180) || lon > (w.LonMax ?? 180)) continue;
            }
            if (w.Irrigated is { } irr && irr != Irrigated(p)) continue;
            return true;
        }
        return false;
    }

    /// <summary>Growing degree-days above 10 °C a year: the monthly means a cosine about the yearly mean with half the yearly range.</summary>
    public static double DegreeDays(Sim.Map.ProvinceGeo g, double baseC = 10)
    {
        double sum = 0, a = g.TempRange / 2;
        for (int m = 0; m < 12; m++)
        {
            double t = g.Temp + a * Math.Cos(2 * Math.PI * (m + 0.5) / 12);
            if (t > baseC) sum += (t - baseC) * 365.0 / 12;
        }
        return sum;
    }

    /// <summary>The farming system of the province's land of a water class (0 rain-fed, 1 irrigated, 2 paddy, 3 terraced).</summary>
    public FarmingSystemDef FarmingSystemOf(int p, int water)
    {
        EnsureFarming();
        return Data.FarmingSystems[farmByWater![p * 4 + water]];
    }

    /// <summary>The system the rules alone give the province with what its people held in 1337 (the first match in order, the world's farming map aside).</summary>
    public FarmingSystemDef FarmingFromGeography(int p)
    {
        EnsureFarming();
        ulong held = CropsAtStart(p);
        foreach (var s in farmSorted)
            if (!s.OverrideOnly && s.Kind == "crop" && SystemHeld(s, held) && FarmMatches(s, p, held)) return s;
        return farmForage >= 0 ? Data.FarmingSystems[farmForage] : MainFarmingSystem(p);
    }

    /// <summary>The system of the province's land in 1337 (its geography's first match, or the world's farming map).</summary>
    public FarmingSystemDef MainFarmingSystem(int p)
    {
        EnsureFarming();
        return Data.FarmingSystems[farmMain![p]];
    }

    /// <summary>Climate fit K of the province to the system: growing season and rain against the system's ramps, above its floor (design §1.1).</summary>
    public double ClimateFit(int p, FarmingSystemDef s, Breakdown? b = null)
    {
        EnsureFarming();
        int i = p * Data.FarmingSystems.Count + s.Index;
        if (b == null && !double.IsNaN(farmFit![i])) return farmFit[i];
        static double Ramp(double x, double lo, double full) => full <= lo ? (x >= lo ? 1 : 0) : Math.Clamp((x - lo) / (full - lo), 0, 1);
        bool geo = Geo(p) != null;
        double season = geo ? Ramp(GrowingSeasonDays(p), s.SeasonMin, s.SeasonFull) : 1;
        double rain = !geo ? 1 : s.RiverWaters && RiverClass(p) >= 2 ? 1 : Ramp(Rainfall(p), s.RainMin, s.RainFull);
        double k = s.FitFloor + (1 - s.FitFloor) * season * rain;
        if (b != null)
        {
            b.Base("Climate fit", k);
            if (season < 1) b.Note($"Growing season {Breakdown.Num(GrowingSeasonDays(p), 0)} days (full at {Breakdown.Num(s.SeasonFull, 0)}): ×{Breakdown.Num(season, 2)}");
            if (rain < 1) b.Note($"Rain {Breakdown.Num(Rainfall(p), 0)} mm (full at {Breakdown.Num(s.RainFull, 0)}): ×{Breakdown.Num(rain, 2)}");
        }
        farmFit![i] = k;
        return k;
    }

    // ------------------------------------------------------------------ the land's classes (settlement's arable, split by water)

    double[]? ClassArray(int water)
    {
        var s = Sett;
        return water switch { 0 => s.RainFed, 1 => s.Irrigated, 2 => s.Paddy, _ => s.Terraced };
    }

    /// <summary>Kha of the province's arable in a water class (0 rain-fed, 1 irrigated, 2 paddy, 3 terraced).</summary>
    public double ClassArable(int p, int water) => ProductionCropsOn && ClassArray(water) is { } a ? a[p] : 0;

    /// <summary>
    /// Keeps the water classes summing to settlement's arable after it moved (hook at the end of settlement's yearly step
    /// and of LeaveArable): neglect, conversion and fields left take from every class alike; reclamation adds rain-fed land.
    /// </summary>
    internal void ReconcileWaterClasses(int p)
    {
        if (!ProductionCropsOn) return;
        prodStamp++;
        double sum = 0;
        for (int w = 0; w < 4; w++) sum += ClassArray(w)![p];
        double a = Sett.Arable[p], d = a - sum;
        if (Math.Abs(d) <= 1e-12 * Math.Max(1, a)) return;
        if (d > 0) { Sett.RainFed![p] += d; return; }
        double f = sum > 1e-12 ? a / sum : 0;
        for (int w = 0; w < 4; w++) ClassArray(w)![p] *= f;
    }

    // ------------------------------------------------------------------ hands

    /// <summary>Is the slot crop work (a land food job that is neither pasture goods nor herding or hunting)?</summary>
    bool CropSlot(int p, in JobSlot slot) =>
        slot.Origin == JobOrigin.Land && slot.Food > 0 &&
        (!PastureSlot(p, slot) && !D.ProductionNotCrops.Contains(slot.Source) || NoBeastsToHerd(p, slot));

    /// <summary>A herding job where the people hold no grazing beasts (P1c, ProductionCrops.cs): its hands work the crops (or forage).</summary>
    bool NoBeastsToHerd(int p, in JobSlot slot) => D.ProductionHerdingJobs.Contains(slot.Source) && !PastureSlot(p, slot) && !HoldsBeasts(p);

    /// <summary>Health: days worked against whole at the province's running ration (design §3.1).</summary>
    public double ProductionHealth(int p)
    {
        if (!ProductionCropsOn || D.ProductionSettlementExtension) return 1;
        double r = Prod.Ration[p];
        if (r >= D.ProductionHealthFull) return 1;
        if (r <= D.ProductionHealthLow) return D.ProductionHealthMin;
        return D.ProductionHealthMin + (1 - D.ProductionHealthMin) * (r - D.ProductionHealthLow) / (D.ProductionHealthFull - D.ProductionHealthLow);
    }

    // ------------------------------------------------------------------ the crop function

    /// <summary>The curve (design §1.2): u × floor output below the floor, u^α up to the ceiling, flat beyond.</summary>
    public static double CropCurve(double u, double alpha, double floorOutput, double floor, double ceiling) =>
        u <= 0 ? 0 : u < floor ? u * floorOutput : Math.Pow(Math.Min(u, ceiling), alpha);

    /// <summary>The year's weather for a system's land: the river's flood for irrigated land (where a river brings it), else the local year.</summary>
    double CropWeather(int p, FarmingSystemDef s)
    {
        int src = s.Flood && HarvestClimate ? FloodSource(p) : p;
        double y = YieldFactorFrom(p, src, null);
        return Math.Max(0, 1 + s.Weather * (y - 1));
    }

    readonly List<CropClass> cropScratch = new();

    /// <summary>
    /// The crop function for one class (design §1.2–§1.4), from its arguments (system, area and worth, share sown, level,
    /// climate, soil, technique, the year, days worked): the customary days with the crop-days term, days against
    /// custom, the curve, gross, feed, and the seed the next sowing of the land the days can work needs. The seed
    /// reserve itself is the province's (what it holds and how short the harvest is).
    /// </summary>
    public static void EvaluateCrop(CropClass c)
    {
        var sys = c.System;
        c.CropDaysFactor = (1 - sys.CropDays) + sys.CropDays * c.Climate * c.Soil * c.Technique;
        c.Days = sys.Days * c.CropDaysFactor * c.DraughtDays;
        c.Floor = Math.Pow(sys.FloorOutput, 1 / (sys.Alpha - 1));
        c.Ceiling = sys.Ceiling;
        double worked = c.Worth * c.Sown;
        c.U = worked > 1e-12 && c.Days > 0 ? c.LabourDays / (worked * c.Days) : 0;
        c.Curve = CropCurve(c.U, sys.Alpha, sys.FloorOutput, c.Floor, c.Ceiling);
        c.Gross = worked * c.Level * c.Climate * c.Soil * c.Technique * c.Weather * c.Curve;
        c.Feed = sys.Feed * c.Gross;
        // Next year's seed: the area the days can work (at most the class; below the floor the rest lies idle).
        double quality = c.Area > 1e-12 ? c.Worth / c.Area : 1;
        double workable = c.Days > 0 ? Math.Min(c.Area, c.LabourDays / (c.Floor * c.Days * Math.Max(quality, 1e-6))) : c.Area;
        c.Workable = workable;
        c.SeedNeed = workable * sys.Seed * sys.Level * c.Climate;
        c.Seed = Math.Min(c.SeedNeed, Math.Max(0, c.Gross - c.Feed));
        c.Net = c.Gross - c.Feed - c.Seed;
    }

    /// <summary>
    /// The province's crop classes this year (or in a normal one): each with its arguments and what comes off. With
    /// <paramref name="actual"/> the year's weather; the seed reserve is what the next sowing needs, at most the gross
    /// less feed. Non-crop land food (herding, hunting) is not here: see <see cref="ProductionLandFood"/>.
    /// </summary>
    public List<CropClass> CropClasses(int p, bool actual = false) => CropYear(p, actual, new List<CropClass>());

    List<CropClass> CropYear(int p, bool actual, List<CropClass> into) => CropYear(p, actual, into, out _, out _, out _, out _);

    /// <summary>
    /// The crop classes, with the crop jobs' hands, their days, the classes' normal output (area × quality × level ×
    /// fit) and the technique: what the wild (ProductionCrops.cs WildYear) takes its share of the days against. The
    /// crops' days are the crop jobs' less the wild's share (foraging, fishing: in proportion to normal output).
    /// </summary>
    List<CropClass> CropYear(int p, bool actual, List<CropClass> into, out double hands, out double days, out double norm, out double tech, double handsAt = -1)
    {
        into.Clear();
        hands = days = norm = 0; tech = 1;
        if (!ProductionCropsOn || Map.Provinces[p].Sea) return into;
        var j = Jobs(p);
        if (D.ProductionSettlementExtension) { ExtensionYear(p, j, actual, into); return into; }

        // Hands on crop work, and know-how's factor on their jobs (hands-weighted: the level's technique).
        double tw = 0, cnt = 0, tc = 0;
        for (int i = 0; i < j.Slots.Length; i++)
        {
            var slot = j.Slots[i];
            if (!CropSlot(p, slot)) continue;
            double t = TechniqueJobFactor(p, slot);
            hands += j.Filled[i]; tw += j.Filled[i] * t;
            cnt += slot.Count; tc += slot.Count * t;
        }
        tech = hands > 1e-12 ? tw / hands : cnt > 0 ? tc / cnt : 1;
        // Stage P1d (ProductionHands.cs): the land's hands go to the crops and the grass by what a hand returns.
        if (handsAt >= 0) hands = handsAt;
        else if (HandsSplit(p)) hands = PooledLandHands(p) * (1 - Prod.HerdShare[p]);
        days = hands * D.ProductionDaysAHand * ProductionHealth(p);
        var s = Sett;
        double arable = s.Arable[p];
        double quality = arable > 1e-12 ? QualityArable(p, arable) / arable : 1;
        double sown = Prod.Sown[p];
        // Days go where the land gives most: each class's share in proportion to its normal output (one class mostly),
        // the wild's (foraging, fishing) taken first in proportion to theirs (stage P1c).
        for (int w = 0; w < 4; w++)
        {
            double a = ClassArray(w)![p];
            if (a <= 1e-12) continue;
            var sys = FarmingSystemOf(p, w);
            if (sys.Kind != "crop") continue; // a people without crops its land allows: the arable is foraged (the wild)
            norm += a * quality * sys.Level * ClimateFit(p, sys);
        }
        double wild = WildNorm(p);
        double cropShare = norm + wild > 1e-12 ? norm / (norm + wild) : 0;
        double cropDays = days * cropShare, cropHands = hands * cropShare;
        for (int w = 0; w < 4; w++)
        {
            double a = ClassArray(w)![p];
            if (a <= 1e-12) continue;
            var sys = FarmingSystemOf(p, w);
            if (sys.Kind != "crop") continue;
            var c = new CropClass { Water = w, System = sys, Area = a, Worth = a * quality, Sown = sown, Level = sys.Level, Technique = tech };
            c.Climate = ClimateFit(p, sys);
            double share = norm > 1e-12 ? a * quality * sys.Level * c.Climate / norm : 0;
            c.Hands = cropHands * share;
            c.LabourDays = cropDays * share;
            c.Weather = actual ? CropWeather(p, sys) : 1;
            into.Add(c);
        }
        // Stage P5a (ProductionHerds.cs): the draught kinds' work against the classes' need sets their customary days.
        double cover = HerdsReady ? DraughtCover(p, into) : 1;
        foreach (var c in into)
        {
            c.DraughtDays = DraughtDaysFactor(p, c.System, cover);
            EvaluateCrop(c);
        }
        // The seed reserve: what the next sowing needs beyond the seed still held, from the gross less feed, best class first.
        double held = actual ? Prod.Seed[p] : 0, need = 0;
        foreach (var c in into) need += c.SeedNeed;
        double want = Math.Max(0, need - held);
        foreach (var c in into)
        {
            double give = need > 1e-12 ? want * c.SeedNeed / need : 0;
            c.Seed = Math.Min(Math.Max(0, c.Gross - c.Feed), give);
            c.Net = c.Gross - c.Feed - c.Seed;
        }
        return into;
    }

    /// <summary>
    /// The extension (design §14 P1, production_settlement_extension): one dry-grain class per province carrying
    /// settlement's holdings (wages' land jobs × land kept), its level the full holding's output from the land jobs (with
    /// their weather and technique), its customary days 1337's (days a full holding), on wages' curve; no seed, feed or
    /// health. The crop function then gives settlement's LandFood: settlement's curve is its special case.
    /// </summary>
    void ExtensionYear(int p, ProvinceJobs j, bool actual, List<CropClass> into)
    {
        double y = State.Provinces[p].HarvestFactor, food = 0, foodHands = 0;
        for (int i = 0; i < j.Slots.Length; i++)
        {
            var slot = j.Slots[i];
            if (slot.Origin != JobOrigin.Land || slot.Food <= 0 || j.Filled[i] <= 0) continue;
            double w = actual ? Math.Max(0, 1 + slot.Weather * (y - 1)) : 1;
            foodHands += j.Filled[i];
            food += j.Filled[i] * slot.Food * w * TechniqueJobFactor(p, slot);
        }
        double hands = j.LandFilled; // settlement's hands a holding count every land job's hands
        if (foodHands <= 0 || hands <= 0) return;
        var sys = Data.FarmingSystems.TryGet("dry_grain_northwest", out var nw) ? nw : MainFarmingSystem(p);
        double holdings = j.LandSlots * Wg.LandKept[p], d = D.ProductionDaysAHand;
        var c = new CropClass { Water = -1, System = sys, Area = holdings, Worth = holdings, Sown = 1, Climate = 1, Technique = 1, Weather = 1 };
        c.Level = food / hands;   // a full holding's output (weather and technique in): a "hectare" is a holding, one hand works it
        c.Days = d;               // 1337's days a holding
        c.Hands = hands;
        c.LabourDays = hands * d;
        c.Floor = LandHandsFloor; c.Ceiling = LandHandsCeiling;
        c.U = holdings > 1e-9 ? c.LabourDays / (c.Worth * c.Days) : 1;
        c.Curve = CropCurve(c.U, D.LandLabourElasticity, D.LandFactorMax, c.Floor, c.Ceiling);
        c.Gross = c.Worth * c.Level * c.Curve;
        c.Net = c.Gross;
        into.Add(c);
    }

    /// <summary>
    /// Food from the province's land in a year (thousands of rations), production_crops on: the crops' net (gross less
    /// feed and the seed reserve) and herding and hunting as settlement's. Called by the harvest's Gather in place of
    /// settlement's LandFood.
    /// </summary>
    internal double ProductionLandFood(int p, bool actual, Breakdown? b)
    {
        var classes = CropYear(p, actual, cropScratch, out double ch, out double cd, out double cn, out double ct);
        double net = 0;
        foreach (var c in classes) net += c.Net;
        var wild = WildYear(p, actual, ch, cd, cn, ct, wildScratch); // stage P1c (ProductionCrops.cs): foraging and fishing
        foreach (var c in wild) net += c.Net;
        var grass = GrassClass(p, actual); // stage P1b (ProductionBuffers.cs): the herders' food from the grass
        double other = OtherLandFood(p, actual, out double otherHands, out double otherNorm);
        if (b != null) ExplainCrops(p, classes, grass, other, otherHands, otherNorm, actual, b, wild);
        return net + (grass?.Net ?? 0) + other;
    }

    /// <summary>Settlement's LandFood on the same state (the extension test compares the two).</summary>
    internal double SettlementLandFood(int p, bool actual) => LandFood(p, actual, null);

    /// <summary>Herding and hunting (land food jobs that are not crops): settlement's rule, on hands a holding against 1337.</summary>
    double OtherLandFood(int p, bool actual, out double hands, out double norm)
    {
        hands = norm = 0;
        if (D.ProductionSettlementExtension) return 0; // the extension's one class carries all the land's food jobs
        var j = Jobs(p);
        double y = State.Provinces[p].HarvestFactor, kept = Wg.LandKept[p], k = j.LandSlots * kept;
        double x = k > 1e-9 ? j.LandFilled / k : 1, perHand = x > 0 ? LandCurve(x) / x : D.LandFactorMax, v = 0;
        for (int i = 0; i < j.Slots.Length; i++)
        {
            var slot = j.Slots[i];
            if (slot.Origin != JobOrigin.Land || slot.Food <= 0 || j.Filled[i] <= 0 || CropSlot(p, slot) || HerdSlot(p, slot)) continue;
            double w = actual ? Math.Max(0, 1 + slot.Weather * (y - 1)) : 1;
            hands += j.Filled[i];
            norm += j.Filled[i] * slot.Food;
            v += j.Filled[i] * slot.Food * w * perHand * TechniqueJobFactor(p, slot);
        }
        return v;
    }

    // ------------------------------------------------------------------ what wages read: the derived land factor

    long prodStamp;
    ProvinceJobs?[] lfJobs = Array.Empty<ProvinceJobs?>();
    long[] lfStamp = Array.Empty<long>();
    double[] lfKept = Array.Empty<double>(), lfValue = Array.Empty<double>(), lfTech = Array.Empty<double>();
    long[] lfDepth = Array.Empty<long>();
    readonly List<CropClass> lfScratch = new(), lfWild = new();

    /// <summary>
    /// The land factor wages, jobs and markets read with production on (design §1.5): the land's food in a normal year
    /// (crops net of seed and feed, herding and hunting as settlement's) against the land food jobs' reference (hands ×
    /// rations a hand × technique), so the value of the land's work is the food it puts in the stock. With no hands on
    /// the land, what the first hands would get (the floor of the curve).
    /// </summary>
    double ProductionLandFactor(int p, ProvinceJobs j)
    {
        int n = Map.Count;
        if (lfJobs.Length != n) { lfJobs = new ProvinceJobs?[n]; lfStamp = new long[n]; lfKept = new double[n]; lfValue = new double[n]; lfDepth = new long[n]; lfTech = new double[n]; }
        double kept = Wg.LandKept[p];
        long depth = khDepthStamp * 1_000_003L + OwnershipVersion;
        // Know-how's factors on the land jobs themselves: one province's depths can move (masters arriving, its own
        // losses) without know-how's global stamp (Technique.cs DepthChanged), so the key reads them (cached there).
        double tech = 0;
        for (int i = 0; i < j.Slots.Length; i++)
            if (j.Slots[i].Origin == JobOrigin.Land) tech += (i + 1) * TechniqueJobFactor(p, j.Slots[i]);
        if (ReferenceEquals(lfJobs[p], j) && lfStamp[p] == prodStamp && lfKept[p] == kept && lfDepth[p] == depth && lfTech[p] == tech) return lfValue[p];
        double f = ComputeLandFactor(p, j);
        lfJobs[p] = j; lfStamp[p] = prodStamp; lfKept[p] = kept; lfDepth[p] = depth; lfTech[p] = tech; lfValue[p] = f;
        return f;
    }

    double ComputeLandFactor(int p, ProvinceJobs j)
    {
        double refFood = 0, landHands = 0;
        for (int i = 0; i < j.Slots.Length; i++)
        {
            var slot = j.Slots[i];
            if (slot.Origin != JobOrigin.Land || slot.Food <= 0) continue;
            refFood += j.Filled[i] * slot.Food * TechniqueJobFactor(p, slot);
            landHands += j.Filled[i];
        }
        if (landHands <= 1e-9) return D.LandFactorMax; // no hands yet: the first work the land at the floor
        double food = 0;
        var crops = CropYear(p, false, lfScratch, out double ch, out double cd, out double cn, out double ct);
        foreach (var c in crops) food += c.Net;
        foreach (var c in WildYear(p, false, ch, cd, cn, ct, lfWild)) food += c.Net; // stage P1c: foraging and fishing
        food += GrassFood(p, false); // stage P1b: the herders' (ProductionBuffers.cs)
        food += OtherLandFood(p, false, out _, out _);
        return refFood > 1e-12 ? Math.Max(0, food / refFood) : 1;
    }

    /// <summary>
    /// The factor that stands in for a job's satisfaction factor (output_satisfaction_base + satisfaction) on its output:
    /// with production on, land output takes neither satisfaction nor the province's production_efficiency (design §1.5:
    /// days worked and technique's practices stand in their place); devastation stays. Callers apply the province's
    /// efficiency after (Jobs.Output, wages' division, markets), so a land job's factor is devastation ÷ that efficiency.
    /// Off, or off the land: the satisfaction factor itself.
    /// </summary>
    internal double OutputSat(int p, in JobSlot slot, double sat)
    {
        if (slot.Origin != JobOrigin.Land || !ProductionCropsOn) return sat;
        double eff = OutputEfficiency(p);
        return eff > 1e-9 ? DevastationOutputFactor(p) / eff : 0;
    }

    // ------------------------------------------------------------------ the year: harvest, seed, sowing, health, water

    /// <summary>At the harvest (GatherHarvest, after Gather): the seed reserve kept from the crop, and the account's flows.</summary>
    internal void ProductionHarvest(int p)
    {
        if (!ProductionCropsOn) return;
        double gross = 0, seed = 0, feed = 0;
        foreach (var c in CropYear(p, true, cropScratch)) { gross += c.Gross; seed += c.Seed; feed += c.Feed; }
        if (ProdLog is { } log)
        {
            double normal = 0;
            foreach (var c in CropYear(p, false, cropScratch)) normal += c.Gross;
            var ps = State.Provinces[p];
            log.Crop(p, Date.Year, MainSystemNow(p).Id, ps.HarvestFactor, FoodNeed(p), Math.Max(0, ps.Stores) + Math.Max(0, ps.Food), gross, seed, normal);
        }
        Prod.Seed[p] += seed;
        prodStamp++;
        if (FoodAcct is { } fa) { fa.Gross[p] += gross; fa.SeedKept[p] += seed; fa.Fed[p] += feed; } // counting only (FoodAccount.cs)
        HerdYear(p); // stage P1b (ProductionBuffers.cs): the herd's increase, or its slaughter when the feed fails
    }

    /// <summary>
    /// The month's eating (ConsumeFood, after the larder's share): where it would leave the households below
    /// production_seed_eaten_below rations, the farming households, who hold the seed, eat their share of the shortfall
    /// from it, month by month as the hunger bites (design §1.4: "seed and grain first", and in famine it goes; the
    /// province's other people, a town's above all, do not eat the farms' seed). Returns the seed eaten (thousands of rations).
    /// </summary>
    internal double EatSeed(int p, double eat, double pop)
    {
        if (!ProductionCropsOn) return 0;
        double seed = Prod.Seed[p];
        if (seed <= 0) return 0;
        double want = (D.ProductionSeedEatenBelow * pop / 12.0 - eat) * FarmShare(p);
        if (want <= 0) return 0;
        double take = Math.Min(want, seed);
        Prod.Seed[p] = seed - take;
        if (FoodAcct is { } fa) { fa.SeedEaten[p] += take; fa.Eaten[p] += take; } // counting only (FoodAccount.cs)
        return take;
    }

    /// <summary>The farming households' share of the province's people: crop hands against all the hands at work.</summary>
    double FarmShare(int p)
    {
        var j = Jobs(p);
        double crop = 0, all = 0;
        for (int i = 0; i < j.Slots.Length; i++)
        {
            all += j.Filled[i];
            if (CropSlot(p, j.Slots[i])) crop += j.Filled[i];
        }
        return all > 1e-9 ? crop / all : 1;
    }

    /// <summary>The month of the province's sowing: its harvest month plus its main class's sowing lag.</summary>
    public int SowingMonth(int p) => (HarvestMonth(p) - 1 + MainSystemNow(p).SowingLag) % 12 + 1;

    FarmingSystemDef MainSystemNow(int p)
    {
        if (!ProductionCropsOn) return MainFarmingSystem(p);
        int best = 0;
        double most = -1;
        for (int w = 0; w < 4; w++)
        {
            double a = ClassArray(w)![p];
            if (a > most) { most = a; best = w; }
        }
        return most > 0 ? FarmingSystemOf(p, best) : MainFarmingSystem(p);
    }

    /// <summary>Seed the next sowing needs (thousands of rations): the area the hands can work, at each system's seed a hectare.</summary>
    double SeedNeed(int p)
    {
        double need = 0;
        foreach (var c in CropYear(p, false, cropScratch)) need += c.SeedNeed;
        return need;
    }

    /// <summary>The month's step (after settlement): sowing, the running ration, and once a year the water's moves.</summary>
    void MonthlyProduction()
    {
        if (!ProductionCropsOn) return;
        prodStamp++;
        if (ProductionBuffersOn) EnsureHerd();
        var pr = Prod;
        int month = Date.Month;
        for (int p = 0; p < Map.Count; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            var ps = State.Provinces[p];
            pr.Ration[p] += D.ProductionHealthMemory * (ps.Ration - pr.Ration[p]);
            if (month == SowingMonth(p)) Sow(p);
            if (month == D.SettlementMonth) YearlyWater(p);
        }
        prodStamp++;
    }

    /// <summary>
    /// Sowing: the seed held sows the area the hands can work; where the reserve is short, grain from the stores and
    /// then from the food in hand makes it up as far as the province keeps the famine line to the harvest
    /// (production_seed_eaten_below: below it the seed is eaten, above it grain is sown; wealth §3.4, "seed and grain
    /// first"); the rest lies unsown (design §1.4: the area sown is the seed held over the seed a hectare).
    /// </summary>
    void Sow(int p)
    {
        var pr = Prod;
        var ps = State.Provinces[p];
        double arable = Sett.Arable[p];
        pr.Sown[p] = 1; // reckon the need on the whole arable
        prodStamp++;
        double need = 0, area = 0;
        foreach (var c in CropYear(p, false, cropScratch))
        {
            need += c.SeedNeed;
            area += c.System.Seed > 0 && c.Level * c.Climate > 0 ? c.SeedNeed / (c.System.Seed * c.Level * c.Climate) : c.Area;
        }
        double shortBy = need - pr.Seed[p];
        if (shortBy > 0 && ProductionBuffersOn) SeedChain(p, shortBy); // stage P1b: own grain, then advanced (ProductionBuffers.cs)
        else if (shortBy > 0)
        {
            double keep = D.ProductionSeedEatenBelow * TotalPop(p) * MonthsToHarvest(p, Date.Month) / 12.0;
            double take = Math.Min(shortBy, Math.Max(0, Math.Max(0, ps.Stores) + Math.Max(0, ps.Food) - keep));
            if (take > 0)
            {
                double fromStores = Math.Min(take, ps.Stores);
                ps.Stores -= fromStores;
                ps.Food -= take - fromStores;
                pr.Seed[p] += take;
                if (FoodAcct is { } fa) fa.SeedTaken[p] += take; // counting only (FoodAccount.cs)
            }
        }
        double used = Math.Min(pr.Seed[p], need);
        double share = need > 1e-12 ? used / need : 1;
        pr.Sown[p] = arable > 1e-12 ? Math.Clamp(share * area / arable, 0, 1) : 1;
        pr.Seed[p] -= used;
        prodStamp++;
        if (FoodAcct is { } fa2) fa2.SeedSown[p] += used; // counting only (FoodAccount.cs)
    }

    /// <summary>
    /// Irrigated land without its hands (design §1.6, wages' irrigation rates): where the days on it fall below
    /// irrigation_decay_below of custom, irrigation_decay of it a year goes back to rain-fed; where they are above
    /// irrigation_recover_above and a river or an oasis waters the province, irrigation_recovery of the rain-fed land a
    /// year is watered again. Replaces wages' cut of land kept on irrigated provinces.
    /// </summary>
    void YearlyWater(int p)
    {
        var s = Sett;
        double irr = s.Irrigated![p], rf = s.RainFed![p];
        if (irr <= 1e-12 && rf <= 1e-12) return;
        double u = 1;
        foreach (var c in CropYear(p, false, cropScratch)) if (c.Water == 1) u = c.U;
        if (irr > 1e-12 && u < D.IrrigationDecayBelow)
        {
            double x = irr * D.IrrigationDecay;
            s.Irrigated[p] -= x; s.RainFed[p] += x;
        }
        else if (rf > 1e-12 && u > D.IrrigationRecoverAbove && FarmingSystemOf(p, 1) is { } sys && FarmMatches(sys, p) && irr > 1e-12)
        {
            double x = rf * D.IrrigationRecovery;
            s.RainFed[p] -= x; s.Irrigated[p] += x;
        }
        prodStamp++;
    }

    // ------------------------------------------------------------------ the start

    /// <summary>
    /// At a new game (hook at the end of InitSettlement): the state, each province's arable in the class of its farming
    /// system, and the land in use in 1337: what the province's hands work at their system's customary days a hectare,
    /// within the terrain's arable. Settlement's shares of each terrain's area stand in for the 1337 arable and overstate
    /// it where people were few (England's provinces 9.0 M ha against Broadberry's 4.66; the test world about 16 ha a
    /// head); land beyond what 1337's days worked is rough grazing, which reclamation can plough again. The fill is then
    /// settled on the crops' land factor and wages' references taken again, so day one has no jump.
    /// </summary>
    void InitProduction()
    {
        if (!D.ProductionCrops || !SettlementOn) return;
        int n = Map.Count;
        double[] A() => new double[n];
        State.Production = new ProductionState { Seed = A(), Sown = A(), Ration = A() }; // the herd: EnsureHerd below
        var s = Sett;
        s.RainFed = A(); s.Irrigated = A(); s.Paddy = A(); s.Terraced = A();
        EnsureCropShares(); // stage P1c (ProductionCrops.cs): what each people held in 1337
        EnsureFarming();
        var pr = Prod;
        for (int p = 0; p < n; p++)
        {
            pr.Sown[p] = 1;
            pr.Ration[p] = State.Provinces[p].Ration;
            if (Map.Provinces[p].Sea) continue;
            ClassArray(WaterIndex(MainFarmingSystem(p)))![p] = s.Arable[p];
        }
        prodStamp++;
        if (!D.ProductionSettlementExtension) SettleCropLand();
        // The seed for a sowing that falls before the first harvest is in hand.
        int start = Date.Month;
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
            int toSow = ((SowingMonth(p) - start) % 12 + 12) % 12, toHarvest = ((HarvestMonth(p) - start) % 12 + 12) % 12;
            if (toSow < toHarvest || toHarvest == 0 && toSow > 0) pr.Seed[p] = SeedNeed(p);
        }
        prodStamp++;
        if (ProductionBuffersOn) EnsureHerd(); // stage P1b: every herd at what its land carries (before the grass's food reads it)
        EnsureHerds(); // stage P5a (ProductionHerds.cs): the herd by kind, and the grass's base at 1337
        for (int p = 0; p < n; p++)
            if (!Map.Provinces[p].Sea && State.Provinces[p].Pops.Count > 0)
                State.Provinces[p].NormalHarvest = State.Provinces[p].Harvested = Gather(p, false, null);
        EnsureHands(); // stage P1d (ProductionHands.cs): the hands as the fill has them, and 1337's returns
    }

    /// <summary>
    /// The land in use in 1337 (see InitProduction), with the fill settled on it: what the province's crop hands work at
    /// their system's custom; where every crop job is taken and the people are still short of the food they grow for,
    /// more land worked less intensely (days against custom below 1, down to the floor), within the terrain's arable.
    /// </summary>
    void SettleCropLand()
    {
        int n = Map.Count;
        var s = Sett;
        var w = Wg;
        var terrain = (double[])s.Arable.Clone();
        var spread = new double[n]; // land beyond custom: hectares a custom hectare (1 = at custom)
        Array.Fill(spread, 1.0);
        var spreadCap = new double[n]; // lowered where the worse land added takes a hectare's yield below the evidence
        Array.Fill(spreadCap, double.PositiveInfinity);
        for (int round = 0; round < 60; round++)
        {
            bool moved = false;
            for (int p = 0; p < n; p++)
            {
                if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
                var j = Jobs(p);
                // Short of food with every crop job taken: spread the hands over more land (G ∝ land^(1 − α) at given days).
                double open = 0, cropHands = 0;
                for (int i = 0; i < j.Slots.Length; i++)
                    if (CropSlot(p, j.Slots[i])) { open += j.Slots[i].Count - j.Filled[i]; cropHands += j.Filled[i]; }
                double need = TotalPop(p) * D.FoodNormalRation * (j.FoodTarget > 0 ? j.FoodTarget : 1), food = Gather(p, false, null);
                var sys = FarmingSystemOf(p, WaterIndex(MainFarmingSystem(p)));
                // At most to the floor (more land adds nothing there), and not below the system's evidence for a hectare's
                // yield (level × climate × spread^−α ≥ level_range[0], at the system's own husbandry; the worse land the
                // spread ploughs lowers it further, spreadCap): beyond that the people are short.
                double maxSpread = Math.Min(spreadCap[p], Math.Pow(sys.FloorOutput, 1 / (1 - sys.Alpha)));
                if (sys.LevelRange.Length == 2 && sys.LevelRange[0] > 0)
                    maxSpread = Math.Min(maxSpread, Math.Max(1, Math.Pow(sys.Level * ClimateFit(p, sys) / sys.LevelRange[0], 1 / sys.Alpha)));
                if (sys.Kind == "crop" && cropHands > 0 && open <= 1e-9 * Math.Max(1, cropHands) && food > 1e-9 && food < need * (1 - 1e-3))
                {
                    double f = Math.Pow(need / food, 1 / (1 - sys.Alpha));
                    double next = Math.Min(maxSpread, spread[p] * Math.Min(f, 2));
                    if (next > spread[p] * (1 + 1e-4)) { spread[p] = next; moved = true; }
                }
                SetCropLandFromHands(p, terrain[p], spread[p]);
                if (spread[p] > 1 && sys.LevelRange.Length == 2 && sys.LevelRange[0] > 0)
                {
                    double y = RangeYield(p, sys);
                    if (y > 0 && y < sys.LevelRange[0] * (1 - 1e-6))
                    {
                        spreadCap[p] = spread[p] = Math.Max(1, spread[p] * Math.Pow(y / sys.LevelRange[0], 1 / sys.Alpha));
                        SetCropLandFromHands(p, terrain[p], spread[p]);
                        moved = true;
                    }
                }
                double lf = ProductionLandFactor(p, Jobs(p));
                if (Math.Abs(lf - w.LandFactor[p]) > D.FillFactorStep * w.LandFactor[p]) { w.LandFactor[p] = lf; moved = true; }
            }
            if (!moved) break;
        }
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            if (State.Provinces[p].Pops.Count > 0) SetCropLandFromHands(p, terrain[p], spread[p]);
            double spare = terrain[p] - s.Arable[p];
            s.Pasture[p] += spare;
            s.Arable0[p] = s.Arable[p];
            s.Pasture0[p] = s.Pasture[p];
            s.Villages[p] = s.Arable[p] / D.SettlementVillageKha;
            var j = Jobs(p);
            w.LandKept[p] = j.LandSlots > 0 && j.LandFilled > 0 ? Math.Clamp(j.LandFilled / j.LandSlots, D.LandKeptMin, 1) : 1;
            s.Full0[p] = Math.Clamp(LandPerHand(p), 1e-3, 1);
        }
        prodStamp++;
        SettleWagesRounds(); // wages' references (rents, living standards at the start) on the settled fill
    }

    /// <summary>
    /// Sets the province's arable to what its crop hands work at custom (u = 1) times <paramref name="spread"/> (more land
    /// worked less intensely where food is short and every crop job taken), within <paramref name="cap"/> kha.
    /// </summary>
    void SetCropLandFromHands(int p, double cap, double spread = 1)
    {
        var s = Sett;
        int main = WaterIndex(MainFarmingSystem(p));
        var sys = FarmingSystemOf(p, main);
        var j = Jobs(p);
        double hands = 0;
        for (int i = 0; i < j.Slots.Length; i++)
            if (CropSlot(p, j.Slots[i])) hands += j.Filled[i];
        double tech = CropTechnique(p, j), k = ClimateFit(p, sys);
        double custom = sys.Days * ((1 - sys.CropDays) + sys.CropDays * k * tech);
        double worth = spread * hands * D.ProductionDaysAHand * ProductionHealth(p) / custom; // kha of normal land the days work
        // Invert the quality integral: the arable whose worth is that, within the cap.
        double lo = 0, hi = cap;
        if (QualityArable(p, cap) <= worth) lo = cap;
        else
            for (int it = 0; it < 60; it++)
            {
                double mid = 0.5 * (lo + hi);
                if (QualityArable(p, mid) < worth) lo = mid; else hi = mid;
            }
        double a = sys.Kind == "crop" ? Math.Min(cap, lo) : 0; // foragers and herders plough nothing (P1c)
        for (int wi = 0; wi < 4; wi++) ClassArray(wi)![p] = 0;
        ClassArray(main)![p] = a;
        s.Arable[p] = a;
        prodStamp++;
    }

    /// <summary>
    /// A class's yield a hectare in a normal year at the system's own husbandry (technique 1): what its level_range is the
    /// evidence for. Know-how moves the yield away from it over time (a practice that doubles the level, §14 P1).
    /// </summary>
    public static double RangeYield(CropClass c) => c.Technique > 1e-12 ? c.YieldPerHa / c.Technique : c.YieldPerHa;

    double RangeYield(int p, FarmingSystemDef sys)
    {
        foreach (var c in CropYear(p, false, cropScratch)) if (c.System == sys) return RangeYield(c);
        return 0;
    }

    /// <summary>Know-how's factor on the province's crop jobs, weighted by their hands (by their jobs with none filled).</summary>
    double CropTechnique(int p, ProvinceJobs j)
    {
        double hands = 0, tw = 0, cnt = 0, tc = 0;
        for (int i = 0; i < j.Slots.Length; i++)
        {
            var slot = j.Slots[i];
            if (!CropSlot(p, slot)) continue;
            double t = TechniqueJobFactor(p, slot);
            hands += j.Filled[i]; tw += j.Filled[i] * t;
            cnt += slot.Count; tc += slot.Count * t;
        }
        return hands > 1e-12 ? tw / hands : cnt > 0 ? tc / cnt : 1;
    }

    // ------------------------------------------------------------------ explanations and checks

    void ExplainCrops(int p, List<CropClass> classes, CropClass? grass, double other, double otherHands, double otherNorm, bool actual, Breakdown b, List<CropClass>? wild = null)
    {
        string[] waters = { "rain-fed", "irrigated", "paddy", "terraced" };
        foreach (var c in classes)
        {
            string what = c.Water < 0 ? "Holdings (settlement's, the extension)" : $"Arable, {waters[c.Water]} ({c.System.Name})";
            b.Base($"{what}: gross {Breakdown.Num(c.Gross, 1)}k − seed {Breakdown.Num(c.Seed, 1)}k − feed {Breakdown.Num(c.Feed, 1)}k", c.Net);
            b.Note($"  {Breakdown.Num(c.Area, 1)} kha in use, worth {Breakdown.Num(c.Worth, 1)} kha of normal land, {Breakdown.Num(c.Sown * 100, 0)}% sown");
            b.Note($"  Level {Breakdown.Num(c.Level, 2)} rations a hectare: climate ×{Breakdown.Num(c.Climate, 2)}, soil ×{Breakdown.Num(c.Soil, 2)}, technique ×{Breakdown.Num(c.Technique, 2)}");
            b.Note($"  Customary days {Breakdown.Num(c.Days, 0)} a hectare ({Breakdown.Num(c.System.Days, 0)} × crop days {Breakdown.Num(c.CropDaysFactor, 2)})");
            b.Note($"  Days worked {Breakdown.Num(c.LabourDays / 1000, 2)} million: {Breakdown.Num(c.Hands, 1)}k hands × {Breakdown.Num(D.ProductionDaysAHand, 0)} days × health {Breakdown.Num(ProductionHealth(p), 2)}");
            b.Note($"  Intensity {Breakdown.Num(c.U, 2)} of custom: ×{Breakdown.Num(c.Curve, 2)} on the curve (floor {Breakdown.Num(c.Floor, 2)}, ceiling {Breakdown.Num(c.Ceiling, 2)})");
            if (actual) b.Note($"  The year ×{Breakdown.Num(c.Weather, 2)}{(c.System.Flood && HarvestClimate && FloodSource(p) != p ? " (the flood)" : "")}");
            b.Note($"  {Breakdown.Num(c.YieldPerHa, 2)} rations a hectare, {Breakdown.Num(c.OutputPerDay, 3)} a day worked");
        }
        if (grass != null && grass.Net > 0)
        {
            b.Base($"Grass ({grass.System.Name}): meat and dairy", grass.Net);
            b.Note($"  {Breakdown.Num(grass.Area, 1)} kha of grass, {Breakdown.Num(grass.Workable, 1)} kha grazed: {Breakdown.Num(grass.Hands, 1)}k herders × " +
                   $"{Breakdown.Num(D.ProductionDaysAHand, 0)} days at {Breakdown.Num(grass.Days, 1)} a hectare, intensity {Breakdown.Num(grass.U, 2)} of custom");
            if (ProductionBuffersOn) b.Note($"  The herd {Breakdown.Num(Herd(p), 1)}k livestock units, ×{Breakdown.Num(HerdFactor(p), 2)} of what the land carries");
        }
        foreach (var c in wild ?? new List<CropClass>())
        {
            b.Base($"{(c.System.Kind == "fish" ? "Fishing" : "Foraging")} ({c.System.Name})", c.Net);
            b.Note($"  {Breakdown.Num(c.Area, 1)} kha of {(c.System.Kind == "fish" ? "inshore water and reef" : "land ranged")}: {Breakdown.Num(c.Hands, 1)}k hands, intensity {Breakdown.Num(c.U, 2)} of custom, {Breakdown.Num(c.OutputPerDay, 3)} rations a day");
        }
        if (otherHands > 0)
            b.Base($"{(ProductionPastoralOn ? "Hunting" : "Herding and hunting")}: {Breakdown.Num(otherHands, 1)}k hands × {Breakdown.Num(otherNorm / otherHands, 2)} rations a hand on a full holding (as settlement)", other);
    }

    /// <summary>Production's invariants (Simulation.CheckInvariants): the water classes sum to the arable, stocks are finite and not negative.</summary>
    void CheckProductionInvariants(Action<string> bad)
    {
        if (!ProductionCropsOn) return;
        var s = Sett;
        var pr = Prod;
        int n = Map.Count;
        if (pr.Seed.Length != n || pr.Sown.Length != n || pr.Ration.Length != n) { bad("production: state arrays have the wrong length"); return; }
        for (int p = 0; p < n; p++)
        {
            double sum = s.RainFed![p] + s.Irrigated![p] + s.Paddy![p] + s.Terraced![p];
            if (Math.Abs(sum - s.Arable[p]) > 1e-6 * Math.Max(1, s.Arable[p])) bad($"production: province {p}'s water classes sum to {sum} kha, its arable is {s.Arable[p]}");
            if (!(pr.Seed[p] >= 0) || !double.IsFinite(pr.Seed[p])) bad($"production: seed {pr.Seed[p]} in province {p}");
            if (!(pr.Sown[p] >= 0 && pr.Sown[p] <= 1)) bad($"production: sown share {pr.Sown[p]} in province {p}");
            for (int w = 0; w < 4; w++) if (ClassArray(w)![p] < -1e-9) bad($"production: negative water class in province {p}");
            if (ProductionBuffersOn && pr.Herd.Length == n && (!(pr.Herd[p] >= 0) || !double.IsFinite(pr.Herd[p]))) bad($"production: herd {pr.Herd[p]} in province {p}");
            if (HerdsReady)
                for (int i = 0; i < Data.Beasts.Count; i++)
                    if (!(pr.Beasts[p * Data.Beasts.Count + i] >= 0) || !double.IsFinite(pr.Beasts[p * Data.Beasts.Count + i]))
                        bad($"production: {Data.Beasts[i].Id} {pr.Beasts[p * Data.Beasts.Count + i]} in province {p}");
        }
        if (ProductionBuffersOn)
            foreach (var a in pr.Advances)
                if (a.Province < 0 || a.Province >= n || !(a.Rations >= 0) || !double.IsFinite(a.Rations)) bad($"production: seed advance of {a.Rations} in province {a.Province}");
    }
}
