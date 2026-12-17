using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Land and settlement, first version (docs/design/settlement.md §1–4 and §11; numbers in data/common/defines/
/// 05_settlement.json and docs/research/land_and_settlement.md).
///
/// Every land province's area is held in five stocks (arable, pasture, scrub, wood, waste) that always sum to its area.
/// Once a year, after the harvest, the people there move land between them: arable beyond what half the 1337 hands per
/// holding can work is untenanted and goes to grass; grass nobody grazes goes to scrub, and new scrub to wood; holders
/// put vacant holdings to grass when wages are dear against grain; and where hands press on the land, the idle and
/// the slack season plough grass, scrub and wood back, cheapest first, at a cost in labour-days, while it pays. The
/// land in use reaches the economy through two seams only:
/// - <b>wages</b>: the holdings in use (arable by quality plus pasture at a fifth of the hands) scale
///   <see cref="WagesState.LandKept"/>, so hands per holding, the land factor and rent read them;
/// - <b>the harvest</b>: households grow food for the normal ration × (arable a head against 1337)^0.6
///   (<see cref="SettlementFoodTarget"/>, read by the subsistence fill in Wages.cs), in place of wages' flat margin.
/// Food itself still comes only from filled land jobs × yield × the land factor (Harvest.cs), so the food account is
/// unchanged in kind. Settlement needs wages; with settlement_enabled off the state is null and nothing changes.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Settlement is on (settlement_enabled, with wages) and the game has its state.</summary>
    public bool SettlementOn => D.SettlementEnabled && WagesOn && State.Settlement != null;

    SettlementState Sett => State.Settlement!;

    /// <summary>
    /// The province's land in thousands of hectares: its pixels at the map's scale. The one place settlement reads area:
    /// on a projected world map (Earth) pixels are not equal areas, and this should read the province's true area once
    /// the map offers it (the whole-Earth map's accessor).
    /// </summary>
    public double LandKha(int p) => Map.Provinces[p].Sea ? 0 : Map.AreaUnits(p) * Map.KmPerPixel * Map.KmPerPixel * 0.1;

    /// <summary>Thousands of the land's workers (peasants; everyone if there is no such class).</summary>
    double LandHands(int p)
    {
        int pc = PeasantClass;
        double h = 0;
        foreach (var g in State.Provinces[p].Pops)
            if (pc < 0 || g.Class == pc) h += g.Size;
        return h;
    }

    /// <summary>
    /// At a new game, after wages have settled (called from SettleWages): the stocks from the terrain's land use, and what
    /// the province held in 1337. Nothing else changes on day 1.
    /// </summary>
    void InitSettlement()
    {
        if (!D.SettlementEnabled || !WagesOn) return;
        int n = Map.Count;
        double[] A() => new double[n];
        var s = State.Settlement = new SettlementState
        {
            Arable = A(), Pasture = A(), Scrub = A(), Wood = A(), Waste = A(), Ploughable = A(), Arable0 = A(), Pasture0 = A(),
            Scrub0 = A(), Hands0 = A(), People0 = A(), Full0 = A(), Villages = A(), Deserted = A(), FoodTarget = A(), Dear = A(), Dear0 = A(),
            Neglected = A(), Converted = A(), Cleared = A(), Days = A(),
        };
        Array.Fill(s.FoodTarget, 1.0);
        Array.Fill(s.Dear, 1.0);
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            double area = LandKha(p);
            var u = D.SettlementLandUse.GetValueOrDefault(TerrainOf(p).Id);
            if (u != null)
            {
                s.Arable[p] = area * u.Arable;
                s.Pasture[p] = area * u.Pasture;
                s.Scrub[p] = area * u.Scrub;
                s.Wood[p] = area * u.Wood;
                s.Ploughable[p] = area * u.Ploughable;
            }
            s.Waste[p] = area - s.Arable[p] - s.Pasture[p] - s.Scrub[p] - s.Wood[p];
            s.Arable0[p] = s.Arable[p];
            s.Pasture0[p] = s.Pasture[p];
            s.Scrub0[p] = s.Scrub[p];
            s.Hands0[p] = LandHands(p);
            s.People0[p] = TotalPop(p);
            s.Full0[p] = Math.Clamp(LandPerHand(p), 1e-3, 1);
            s.Villages[p] = s.Arable[p] / D.SettlementVillageKha;
        }
        InitProduction(); // production (Production.cs): farming systems, the arable by water, the land in use in 1337
    }

    // ------------------------------------------------------------------ holdings and quality

    /// <summary>Quality of the last hectare ploughed when <paramref name="a"/> kha are: 1 − f·(a/P)².</summary>
    double LandQualityAt(int p, double a)
    {
        double pl = Sett.Ploughable[p];
        return pl > 1e-9 ? 1 - D.SettlementQualityFall * Math.Min(1, a / pl) * Math.Min(1, a / pl) : 1;
    }

    /// <summary>Arable weighted by quality, best land first: ∫₀ᵃ q = a − f·a³/(3P²).</summary>
    double QualityArable(int p, double a)
    {
        double pl = Sett.Ploughable[p];
        return pl > 1e-9 ? a - D.SettlementQualityFall * a * a * a / (3 * pl * pl) : a;
    }

    /// <summary>
    /// Holdings in use, in kha of 1337 arable: arable by quality (scaled so that 1337's counts as its area) plus pasture at
    /// a fifth of the hands a hectare. Wages' land kept moves in proportion to it.
    /// </summary>
    double Holdings(int p, double arable, double pasture)
    {
        var s = Sett;
        double q0 = QualityArable(p, s.Arable0[p]);
        double a = q0 > 1e-12 ? s.Arable0[p] * QualityArable(p, arable) / q0 : arable;
        return a + D.SettlementPastureHands * pasture;
    }

    double Holdings0(int p) => Sett.Arable0[p] + D.SettlementPastureHands * Sett.Pasture0[p];

    /// <summary>
    /// Hands per arable holding against 1337 (1 = as full as then; the design's x_A): the land's workers against the
    /// arable in use, each as a share of 1337's. Tenancy, the holders' vacant land, the hands pressing to clear and the
    /// size of villages read it.
    /// </summary>
    public double ArableHands(int p) => SettlementOn ? ArableHandsAt(p, LandHands(p), Sett.Arable[p]) : 1;

    double ArableHandsAt(int p, double hands, double arable)
    {
        double h0 = Sett.Hands0[p], a0 = Sett.Arable0[p];
        if (h0 <= 1e-6 || arable <= 1e-9 || a0 <= 1e-9) return 1;
        return hands / arable / (h0 / a0);
    }

    // ------------------------------------------------------------------ the holders' target

    /// <summary>
    /// The arable the holders aim at (kha): 1337's × (real wage / start)^−0.6 × (food price / wool price)^0.5 × climate ×
    /// husbandry, within settlement_target_min..max of 1337 and the ploughable land. Every factor is a line of
    /// <paramref name="b"/>.
    /// </summary>
    public double TargetArable(int p, Breakdown? b = null)
    {
        if (!SettlementOn) return 0;
        if (ProductionPastoralOn) return PastoralTargetArable(p, b); // production P1b (ProductionBuffers.cs): what the crop days work at custom
        var s = Sett;
        double a0 = s.Arable0[p];
        b?.Base("Arable in 1337", a0);
        int pc = PeasantClass;
        double l0 = pc >= 0 ? Wg.Living0[p] : 0, l = pc >= 0 ? LivingStandard(p, pc) : 0;
        double wage = l0 > 0 && l > 0 ? l / l0 : 1;
        double fw = Math.Pow(wage, D.SettlementWageElasticity);
        b?.Pct($"Wages ×{Breakdown.Num(wage, 2)} of 1337: hands are dear, grass needs fewer", fw - 1);
        double fp = Math.Pow(Math.Max(1e-3, s.Dear[p]), D.SettlementPriceElasticity);
        b?.Pct($"Grain against wool ×{Breakdown.Num(s.Dear[p], 2)} of normal", fp - 1);
        double fh = SettlementHusbandry(p, b);
        double pi = fw * fp * fh, piC = Math.Clamp(pi, D.SettlementTargetMin, D.SettlementTargetMax);
        if (piC != pi) b?.Note($"Held within ×{Breakdown.Num(D.SettlementTargetMin, 1)}–{Breakdown.Num(D.SettlementTargetMax, 1)} of 1337");
        double t = a0 * piC;
        if (t > s.Ploughable[p]) { t = s.Ploughable[p]; b?.Note($"No more than the ploughable land, {Breakdown.Num(t, 0)} kha"); }
        return t;
    }

    /// <summary>
    /// Hook for know-how (technique): a husbandry practice that raises yields raises the target arable (design §10).
    /// 1 until technique supplies a factor; climate's cultivation limit (§9) would enter here the same way.
    /// </summary>
    double SettlementHusbandry(int p, Breakdown? b) => 1;

    // ------------------------------------------------------------------ the production function of land

    /// <summary>
    /// Output of a holding against a full one (1337's hands) at <paramref name="x"/> hands per holding: x^α, a falling
    /// rate (α = land_labour_elasticity, Clark's rents and wages after the Black Death, wages research §3), up to a
    /// ceiling where more hands add nothing, and below a floor of hands where each hand works at most so much land and
    /// the rest lies idle. The ends are wages' own bounds on output per hand (land_factor_min, land_factor_max), so with
    /// settlement on wages' land factor is this curve per hand, g(x)/x: one statement of diminishing returns, read by
    /// the food below and by wages' rent and land output alike. Between the ends it is the same as with settlement off;
    /// beyond the ceiling the old rule let output grow 0.6 a hand without end.
    /// </summary>
    public double LandCurve(double x)
    {
        if (x <= 0) return 0;
        double a = D.LandLabourElasticity, lo = LandHandsFloor, hi = LandHandsCeiling;
        if (x < lo) return x * D.LandFactorMax;
        return Math.Pow(Math.Min(x, hi), a);
    }

    /// <summary>Hands per holding below which a hand works no more land (output per hand at land_factor_max).</summary>
    public double LandHandsFloor => Math.Pow(D.LandFactorMax, 1 / (D.LandLabourElasticity - 1));

    /// <summary>Hands per holding beyond which more hands add nothing (where output per hand reached land_factor_min).</summary>
    public double LandHandsCeiling => Math.Pow(D.LandFactorMin, 1 / (D.LandLabourElasticity - 1));

    /// <summary>Is the province's land goods job pasture work (its good is livestock, wool or horses)?</summary>
    bool PastureSlot(int p, in JobSlot slot) =>
        slot.Origin == JobOrigin.Land && GoodsOf(p) is { } g && slot.Source == g.Name && D.SettlementPastureGoods.Contains(g.Id);

    /// <summary>
    /// Food from the province's land in a year (thousands of rations), settlement on: the one production function of
    /// land, its arguments each a line of <paramref name="b"/>. Per land class (arable, pasture): the area in use and
    /// what it is worth in 1337's land (the worst is ploughed last), the hands on it, the rations a hand grows on a full
    /// holding (the class's soil and season as in 1337), the year's weather (grain takes its full swing, beasts half);
    /// then the curve for hands per holding on all the land in use (<see cref="LandCurve"/>), technique and works.
    /// Called by the harvest (Gather) in place of the land lines; what it returns is the food that enters the stock.
    /// </summary>
    double LandFood(int p, bool actual, Breakdown? b)
    {
        var s = Sett;
        var j = Jobs(p);
        double y = State.Provinces[p].HarvestFactor;
        double kept = Wg.LandKept[p], k = j.LandSlots * kept, x = k > 1e-9 ? j.LandFilled / k : 1;
        double perHand = LandFactorOf(p, j); // = LandCurve(x) / x (Wages.LandFactorAt)
        const double works = 1; // hook: works (settlement.md §6, v2; production §4)
        double handsA = 0, handsP = 0, normA = 0, normP = 0, foodA = 0, foodP = 0, techA = 0, techP = 0;
        for (int i = 0; i < j.Slots.Length; i++)
        {
            var slot = j.Slots[i];
            if (slot.Origin != JobOrigin.Land || slot.Food <= 0 || j.Filled[i] <= 0) continue;
            double w = actual ? Math.Max(0, 1 + slot.Weather * (y - 1)) : 1;
            // Technique: know-how's factor on this land job (1 with know-how off), the same one jobs' SlotValue applies to
            // its value, so the food in the stock and the value of the work agree.
            double technique = TechniqueJobFactor(p, slot);
            double hands = j.Filled[i], norm = hands * slot.Food, v = norm * w * perHand * technique * works;
            if (PastureSlot(p, slot)) { handsP += hands; normP += norm; foodP += v; techP += norm * technique; }
            else { handsA += hands; normA += norm; foodA += v; techA += norm * technique; }
        }
        if (b != null)
        {
            double a = s.Arable[p], a0 = s.Arable0[p], q0 = QualityArable(p, a0), worth = q0 > 1e-12 ? a0 * QualityArable(p, a) / q0 : a;
            b.Note($"Arable in use {Breakdown.Num(a, 0)} kha (×{Breakdown.Num(a0 > 0 ? a / a0 : 1, 2)} of 1337), worth {Breakdown.Num(worth, 0)} kha of 1337's land; " +
                   $"pasture {Breakdown.Num(s.Pasture[p], 0)} kha at {Breakdown.Num(D.SettlementPastureHands, 1)} of the hands a hectare");
            b.Note($"Holdings in use {Breakdown.Num(k, 1)}k ({Breakdown.Num(kept * 100, 0)}% of the land's jobs), hands on the land {Breakdown.Num(j.LandFilled, 1)}k: " +
                   $"{Breakdown.Num(x, 2)} a holding");
            b.Note($"Output per hand ×{Breakdown.Num(perHand, 2)} of a full holding's: falling as hands crowd the land, nothing more beyond " +
                   $"{Breakdown.Num(LandHandsCeiling, 2)} a holding");
            string Lines(double norm, double tech, double food) =>
                (norm > 0 ? $", technique ×{Breakdown.Num(tech / norm, 2)}" : "") +
                (actual && tech > 0 ? $", the year ×{Breakdown.Num(food / Math.Max(1e-12, tech * perHand * works), 2)}" : "");
            if (handsA > 0) b.Base($"Arable: {Breakdown.Num(handsA, 1)}k hands × {Breakdown.Num(normA / handsA, 2)} rations a hand on a full holding{Lines(normA, techA, foodA)}", foodA);
            if (handsP > 0) b.Base($"Pasture: {Breakdown.Num(handsP, 1)}k hands × {Breakdown.Num(normP / handsP, 2)} rations a hand on a full holding{Lines(normP, techP, foodP)}", foodP);
            b.Note("Technique: know-how's practices on the land's jobs (Know-how); the year: weather, with husbandry's harvest " +
                   "effect and devastation as in the yield; works: none yet");
        }
        return foodA + foodP;
    }

    // ------------------------------------------------------------------ the harvest seam

    /// <summary>
    /// The ration households grow for, against the normal (the subsistence fill, Wages.cs): (arable a head against
    /// 1337)^settlement_food_elasticity, between 1 and 1 + settlement_food_margin_max. 0 while settlement is off (the
    /// fill then uses wages' food_margin). Set once a year after the harvest.
    /// </summary>
    internal double SettlementFoodTarget(int p) => SettlementOn ? Sett.FoodTarget[p] : 0;

    /// <summary>Arable a head against 1337 (1 = as in 1337; see <see cref="FoodTargetFor"/> for land a head against a full holding's).</summary>
    public double ArablePerHead(int p)
    {
        if (!SettlementOn) return 1;
        var s = Sett;
        double pop = TotalPop(p);
        if (s.People0[p] <= 1e-6 || s.Arable0[p] <= 1e-9 || pop <= 1e-6) return 1;
        return s.Arable[p] / pop / (s.Arable0[p] / s.People0[p]);
    }

    /// <summary>
    /// The households' food target: (arable a head against a full holding's)^elasticity, where a full holding's is 1337's
    /// divided by 1337's hands per holding (wages; 1 where the land was full, less where it was to spare, so land to spare
    /// in 1337 already shows).
    /// </summary>
    double FoodTargetFor(int p, Breakdown? b = null)
    {
        double f0 = Sett.Full0[p] > 0 ? Sett.Full0[p] : 1, r = ArablePerHead(p) / f0;
        double t = Math.Clamp(Math.Pow(Math.Max(r, 1e-6), D.SettlementFoodElasticity), 1, 1 + D.SettlementFoodMarginMax);
        b?.Base($"Arable a head ×{Breakdown.Num(r, 2)} of a full holding's (×{Breakdown.Num(ArablePerHead(p), 2)} of 1337's, " +
                $"{Breakdown.Num(f0, 2)} hands a holding then), ^{Breakdown.Num(D.SettlementFoodElasticity, 1)}", t);
        return t;
    }

    // ------------------------------------------------------------------ the yearly step

    void MonthlySettlement()
    {
        if (!SettlementOn || Date.Month != D.SettlementMonth) return;
        for (int p = 0; p < Map.Count; p++)
            if (!Map.Provinces[p].Sea) YearlySettlement(p);
        CropSpreadYear(); // production P1c (ProductionCrops.cs): crops pass between peoples (off: returns at once)
        HandsYear(); // production P1d (ProductionHands.cs): hands toward what a hand returns (off: returns at once)
    }

    void YearlySettlement(int p)
    {
        var s = Sett;
        double area = LandKha(p);
        s.Neglected[p] = s.Converted[p] = s.Cleared[p] = s.Days[p] = 0;
        UpdateDear(p);
        if (area <= 0 || s.Arable0[p] + s.Pasture0[p] <= 0) { s.FoodTarget[p] = FoodTargetFor(p); return; }
        double a = s.Arable[p], pa = s.Pasture[p], sc = s.Scrub[p], wd = s.Wood[p];
        double hands = LandHands(p), k1 = Holdings(p, a, pa);

        // 1. Neglect: arable beyond what half the 1337 hands per holding can work is untenanted; 40% of it goes to grass.
        //    With production's pastoral use (P1b): the arable the crop days cannot work at the floor of their curve, idle.
        bool pastoral = ProductionPastoralOn;
        double h = ArableHandsAt(p, hands, a);
        double neglect = pastoral ? Math.Min(a, IdleArable(p)) * D.SettlementNeglect : a * Math.Max(0, 1 - h / D.SettlementMinHands) * D.SettlementNeglect;
        a -= neglect; pa += neglect;
        // 2. Grass grazed by too few hands goes to scrub (with production's herd, P1b: by too few beasts); 3. scrub beyond
        //    its 1337 extent goes to wood.
        double herdGraze = pastoral ? HerdGrazing(p, pa) : double.NaN;
        double graze = !double.IsNaN(herdGraze) ? herdGraze
            : s.Hands0[p] > 1e-6 && pa > 1e-9 && s.Pasture0[p] > 1e-9 ? hands / s.Hands0[p] * (s.Pasture0[p] / pa) : 1;
        double scrubbed = pa * Math.Max(0, 1 - graze / D.SettlementUngrazed) * D.SettlementScrubbing;
        pa -= scrubbed; sc += scrubbed;
        double wooded = Math.Max(0, sc - s.Scrub0[p]) * D.SettlementWooding;
        sc -= wooded; wd += wooded;

        // 4. The holders put the holdings still untenanted to grass, toward their target, at most 3% of the arable a year
        //    (tenanted land only by enclosure, v2: survivors and heirs take up vacant holdings down to half the hands).
        //    With production's pastoral use (P1b): where a hectare of grass returns more than the arable's last.
        double target = TargetArable(p);
        h = ArableHandsAt(p, hands, a);
        double convert = 0;
        if (pastoral) convert = Math.Min(a, PastoralConversion(p, a));
        else if (a > target) convert = Math.Max(0, Math.Min(Math.Min(D.SettlementConvertMax * a, a - target), a * Math.Max(0, 1 - h / D.SettlementMinHands)));
        a -= convert; pa += convert;

        // 5. Where hands press on the land and the target is above the arable: plough grass, then scrub, then wood back,
        //    with the days of the unemployed and the slack season of hands beyond the 1337 holdings, while it pays.
        double cleared = 0, days = 0;
        double want = Math.Min(target, s.Ploughable[p]) - a;
        if (want > 1e-9)
        {
            int pc = PeasantClass;
            var j = Jobs(p);
            double idle = pc >= 0 ? j.Unemployed(pc) : 0;
            double under = hands * Math.Max(0, 1 - 1 / Math.Max(h, 1e-6));
            double budget = idle * D.SettlementIdleDays + under * D.SettlementSlackDays; // thousands of labour-days
            double pace = D.SettlementPaceMax * area;
            // Wages' land kept may not pass 1 (the terrain's land jobs are the most holdings in this version).
            double kept = Wg.LandKept[p], room = kept > 0 ? k1 / kept - Holdings(p, a, pa) : 0;
            double perKha = j.LandFilled / Math.Max(1e-9, k1); // land workers per kha of holdings
            double alpha = D.LandLabourElasticity;
            for (int stage = 0; stage < 3 && want > 1e-9 && budget > 1e-9 && pace > 1e-9 && room > 1e-9; stage++)
            {
                double dpha = stage == 0 ? D.SettlementDaysGrass : stage == 1 ? D.SettlementDaysScrub : D.SettlementDaysWood;
                double stock = stage == 0 ? pa : stage == 1 ? sc : wd;
                // Ten years of the land's share of a new hectare's yield, by its quality and the price of grain, against its
                // days at the day wage (output per hand cancels: see the design's As built).
                double pays = D.SettlementPayoffYears * (1 - alpha) / alpha * perKha * LandQualityAt(p, a) * s.Dear[p] * D.SettlementIdleDays / dpha;
                if (pays < 1) break;
                double gainPerKha = Holdings(p, a + 1e-3, pa - (stage == 0 ? 1e-3 : 0)) - Holdings(p, a, pa);
                double x = Math.Min(Math.Min(want, stock), Math.Min(budget / dpha, pace));
                if (gainPerKha > 1e-12) x = Math.Min(x, room * 1e-3 / gainPerKha);
                if (x <= 1e-9) continue;
                a += x;
                if (stage == 0) pa -= x; else if (stage == 1) sc -= x; else wd -= x;
                want -= x; budget -= x * dpha; pace -= x; cleared += x; days += x * dpha;
                room = k1 / kept - Holdings(p, a, pa);
            }
        }

        s.Arable[p] = a; s.Pasture[p] = Math.Max(0, pa); s.Scrub[p] = Math.Max(0, sc); s.Wood[p] = wd;
        s.Neglected[p] = neglect; s.Converted[p] = convert; s.Cleared[p] = cleared; s.Days[p] = days;
        ReconcileWaterClasses(p); // production (Production.cs): the arable's water classes follow it

        // The wages seam: land kept moves with the holdings in use.
        double k2 = Holdings(p, s.Arable[p], s.Pasture[p]);
        if (k1 > 1e-9) Wg.LandKept[p] = Math.Clamp(Wg.LandKept[p] * k2 / k1, D.LandKeptMin, 1);

        // Villages: tilled arable / village size, the size growing as hands per holding fall; losses are deserted sites.
        double hh = Math.Min(1, ArableHandsAt(p, hands, s.Arable[p]));
        double v = s.Arable[p] / (D.SettlementVillageKha * Math.Pow(Math.Max(hh, 1e-3), D.SettlementVillageSize));
        double dv = v - s.Villages[p];
        if (dv < 0) s.Deserted[p] -= dv;
        else s.Deserted[p] = Math.Max(0, s.Deserted[p] - dv);
        s.Villages[p] = v;

        s.FoodTarget[p] = FoodTargetFor(p);
    }

    /// <summary>The holders' running reckoning of grain against wool (1 = as at the first yearly step).</summary>
    void UpdateDear(int p)
    {
        var s = Sett;
        double food = State.Provinces[p].FoodPrice, wool = 1;
        int m = MarketOf(p), g = State.Markets != null ? Data.MarketGoods.IndexOf(D.SettlementPastoralGood) : -1;
        if (m >= 0 && g >= 0 && Market(m) is { } mk && g < mk.Price.Length && mk.Price[g] > 0) wool = mk.Price[g];
        double r = food > 0 && wool > 0 ? food / wool : 1;
        if (s.Dear0[p] <= 0) { s.Dear0[p] = r; return; } // the first step sets the normal (prices differ by season and place)
        s.Dear[p] = (1 - D.SettlementPriceMemory) * s.Dear[p] + D.SettlementPriceMemory * r / s.Dear0[p];
    }

    // ------------------------------------------------------------------ seams for others

    /// <summary>
    /// Seam for armies (devastation, foraging): fields left unsown. Moves <paramref name="share"/> of the province's
    /// arable to grass, and wages' land kept with it; reclamation ploughs it back at the grass rate when hands return.
    /// Returns the kha moved. Nothing calls it yet.
    /// </summary>
    public double LeaveArable(int p, double share)
    {
        if (!SettlementOn || Map.Provinces[p].Sea || share <= 0) return 0;
        var s = Sett;
        double k1 = Holdings(p, s.Arable[p], s.Pasture[p]);
        double x = s.Arable[p] * Math.Min(1, share);
        s.Arable[p] -= x;
        s.Pasture[p] += x;
        ReconcileWaterClasses(p); // production (Production.cs)
        if (k1 > 1e-9) Wg.LandKept[p] = Math.Clamp(Wg.LandKept[p] * Holdings(p, s.Arable[p], s.Pasture[p]) / k1, D.LandKeptMin, 1);
        return x;
    }

    // ------------------------------------------------------------------ explanations and checks

    /// <summary>Why the households grow what they grow (for the panel): the food target with its line.</summary>
    public double FoodTargetExplained(int p, Breakdown b) => SettlementOn ? FoodTargetFor(p, b) : 1;

    /// <summary>Desertion: deserted sites against all village sites (0 while settlement is off).</summary>
    public double DesertedShare(int p)
    {
        if (!SettlementOn) return 0;
        double all = Sett.Villages[p] + Sett.Deserted[p];
        return all > 1e-9 ? Sett.Deserted[p] / all : 0;
    }

    void CheckSettlementInvariants(Action<string> bad)
    {
        var s = State.Settlement;
        if (s == null) return;
        int n = Map.Count;
        foreach (var (name, a) in new[] { ("Arable", s.Arable), ("Pasture", s.Pasture), ("Scrub", s.Scrub), ("Wood", s.Wood), ("Waste", s.Waste),
                     ("Ploughable", s.Ploughable), ("Villages", s.Villages), ("Deserted", s.Deserted), ("FoodTarget", s.FoodTarget), ("Dear", s.Dear) })
            if (a.Length != n) { bad($"settlement: {name} has {a.Length} entries for {n} provinces"); return; }
        for (int p = 0; p < n; p++)
        {
            double area = LandKha(p), sum = s.Arable[p] + s.Pasture[p] + s.Scrub[p] + s.Wood[p] + s.Waste[p];
            if (Math.Abs(sum - area) > 1e-6 * Math.Max(1, area)) bad($"settlement: province {p}'s land stocks sum to {sum} kha, its area is {area}");
            if (s.Arable[p] < 0 || s.Pasture[p] < 0 || s.Scrub[p] < 0 || s.Wood[p] < 0 || s.Waste[p] < -1e-9 || !double.IsFinite(sum))
                bad($"settlement: province {p} has a negative or broken land stock");
            if (s.Arable[p] > s.Ploughable[p] + 1e-9 && s.Arable[p] > s.Arable0[p] + 1e-9) bad($"settlement: province {p} ploughs {s.Arable[p]} kha of {s.Ploughable[p]} ploughable");
            if (s.Villages[p] < 0 || s.Deserted[p] < 0) bad($"settlement: province {p} has negative villages");
            if (s.FoodTarget[p] < 1 - 1e-12 || s.FoodTarget[p] > 1 + D.SettlementFoodMarginMax + 1e-12) bad($"settlement: food target {s.FoodTarget[p]} in province {p}");
        }
    }
}
