namespace Sim;

/// <summary>
/// One class's terms of the real wage in a province (production, design §14 P1d: the decomposition of the wage after
/// the pandemic). The welfare ratio wages computes is kept ÷ size ÷ basket; this splits it into the class's land hands
/// a head, the food a land hand makes, what a ration of it is worth in baskets, the other work's income a head, and
/// the share it keeps. Counting only: reads what Division and the jobs already hold.
/// </summary>
public readonly record struct ClassWageTerms(
    double Size, double LandHands, double OtherHands, double Unemployed,
    double LandMade, double OtherMade, double LandFood, double Kept, double Basket, double FoodPrice,
    double CropHands, double CropArea, double CropDays, double CropCustom, double CropNet);

public sealed partial class Simulation
{
    /// <summary>
    /// The class's (default the peasants') terms of the real wage in province <paramref name="p"/> this month: its size,
    /// its hands on the land (food slots) and off it, what each makes (gold, as wages' division counts it, after the
    /// province's efficiency), the food its land hands make (rations a year at the land factor and know-how), what it
    /// keeps, the basket and the food price; with production on, the province's crop classes (hands, area, days worked
    /// and at custom, net food).
    /// </summary>
    public ClassWageTerms WageTerms(int p, int cls = -1)
    {
        if (!WagesOn || Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) return default;
        if (cls < 0) cls = PeasantClass;
        if (cls < 0) return default;
        var d = Division(p);
        var j = Jobs(p);
        Span<double> sat = stackalloc double[Data.PopClasses.Count];
        SatisfactionFactors(p, sat);
        double lf = LandFactorOf(p, j);
        double landHands = 0, otherHands = 0, landMade = 0, otherMade = 0, landFood = 0;
        foreach (var f in j.Fills)
        {
            if (f.Class != cls) continue;
            var slot = j.Slots[f.Slot];
            double v = f.Workers * SlotValue(p, slot, lf) * OutputSat(p, slot, sat[f.Class]);
            if (slot.Origin == JobOrigin.Land)
            {
                landMade += v; landHands += f.Workers;
                if (slot.Food > 0) landFood += f.Workers * slot.Food * lf * TechniqueJobFactor(p, slot);
            }
            else { otherMade += v; otherHands += f.Workers; }
        }
        // As the division: scaled to what the class made after the province's efficiency (and the town's margins).
        double raw = landMade + otherMade;
        if (raw > 1e-12) { double k = d.Made[cls] / raw; landMade *= k; otherMade = d.Made[cls] - landMade; }
        double size = d.Size[cls];
        double unemployed = Math.Max(0, size - landHands - otherHands);
        double ch = 0, ca = 0, cd = 0, cc = 0, cn = 0;
        if (ProductionCropsOn)
            foreach (var c in CropClasses(p))
            {
                ch += c.Hands; ca += c.Area; cd += c.LabourDays; cc += c.Worth * c.Sown * c.Days; cn += c.Net;
            }
        return new ClassWageTerms(size, landHands, otherHands, unemployed, landMade, otherMade, landFood, d.Kept[cls], d.Basket,
            State.Provinces[p].FoodPrice, ch, ca, cd, cc, cn);
    }
}

/// <summary>
/// Stage P1d: hands by what a hand returns (design §14 P1d). The land's hands (the crop and herding jobs' filled) are
/// one pool: a share herds the grass (<see cref="ProductionState.HerdShare"/>), the rest work the crops and the wild.
/// Each year the share moves a part of the gap (custom's drag, production_hands_drag) toward where a crop hand's and a
/// herding hand's last addition return as much against what each returned in 1337: 1337's allocation is custom, and
/// shows what is not modelled (the calendar, risk, the wool not yet priced); a change in what a use returns moves hands,
/// as after a plague the emptied grass did. Limits: the land each use has (settlement's), the beasts (the grass's food
/// follows the herd). Between the land and other work the jobs' fill stands (design §14 P1d: measured, a move there by
/// the same rule kept hands on the land).
/// </summary>
public sealed partial class Simulation
{
    bool ProductionHandsOn => ProductionCropsOn && D.ProductionHands && !D.ProductionSettlementExtension;

    /// <summary>The pooled split applies: a share of the land's hands herds the grass by what a hand returns.</summary>
    bool HandsSplit(int p) =>
        ProductionHandsOn && ProductionPastoralOn && State.Production is { } pr && pr.HerdShare.Length == Map.Count && pr.HerdShare[p] >= 0;

    /// <summary>Thousands of hands in the province's crop and herding jobs.</summary>
    double PooledLandHands(int p)
    {
        var j = Jobs(p);
        double h = 0;
        for (int i = 0; i < j.Slots.Length; i++)
            if (CropSlot(p, j.Slots[i]) || HerdSlot(p, j.Slots[i])) h += j.Filled[i];
        return h;
    }

    double HerdSlotHands(int p)
    {
        var j = Jobs(p);
        double h = 0;
        for (int i = 0; i < j.Slots.Length; i++)
            if (HerdSlot(p, j.Slots[i])) h += j.Filled[i];
        return h;
    }

    /// <summary>Whether the province's land hands can split between crops and grass: a crop class, a grass system with grass, beasts.</summary>
    bool SplitApplies(int p) =>
        ProductionPastoralOn && !Map.Provinces[p].Sea && State.Provinces[p].Pops.Count > 0 && GrassSystemOf(p) != null &&
        Sett.Pasture[p] > 1e-9 && HoldsBeasts(p) && HasCropClass(p) && !Herders(p);

    readonly List<CropClass> hdCrops = new(4), hdWild = new(2);

    /// <summary>Normal-year food (thousands of rations) of the crops and the wild with <paramref name="hands"/> crop hands.</summary>
    double CropFoodAt(int p, double hands)
    {
        double f = 0;
        var crops = CropYear(p, false, hdCrops, out double h, out double d, out double n, out double t, Math.Max(0, hands));
        foreach (var c in crops) f += c.Net;
        foreach (var c in WildYear(p, false, h, d, n, t, hdWild)) f += c.Net;
        return f;
    }

    /// <summary>Normal-year food of the grass (with the herd) with <paramref name="hands"/> herding hands.</summary>
    double GrassFoodAt(int p, double hands) => GrassClass(p, false, handsAt: Math.Max(0, hands)) is { } g ? g.Net : 0;

    /// <summary>Rations a year the last thousand hands add (a difference over a hundredth of the pool).</summary>
    static double Marginal(Func<double, double> food, double at, double step) =>
        (food(at + step) - food(Math.Max(0, at - step))) / (at + step - Math.Max(0, at - step));

    /// <summary>
    /// The marginal returns: a crop hand and a herding hand (rations a year a thousand), at the pool split by g. With
    /// herds by kind (stage P5a, ProductionHerds.cs) a herding hand's is in money against 1337 (grain's price
    /// <paramref name="pf"/> and wool's <paramref name="pw"/> against 1337's): the grass's food at grain's price and its
    /// wool at wool's (the kinds' wool share), and the beasts its care adds to a herd below what its land carries (the
    /// herd as capital, at their carcass: the store). At 1337's prices and herd it is the food's alone.
    /// </summary>
    internal (double Crop, double Herd) HandReturns(int p, double pool, double g, double pf = 1, double pw = 1)
    {
        double step = Math.Max(1e-4, 0.01 * pool);
        double rc = Marginal(h => CropFoodAt(p, h), pool * (1 - g), step);
        double rg;
        if (HerdsReady)
        {
            double w = HerdWoolShare(p), v = (1 - w) * pf + w * pw;
            var t = HerdTargetsOf(p);
            rg = Marginal(h => GrassClass(p, false, handsAt: Math.Max(0, h)) is { } c ? c.Net * v + (1 - w) * pf * HerdRestock(p, c.U, t) : 0, pool * g, step);
        }
        else rg = Marginal(h => GrassFoodAt(p, h), pool * g, step);
        return (rc, rg);
    }

    /// <summary>Sets the split from the fill as it stands, and 1337's returns (at the start, or a game saved before P1d).</summary>
    void EnsureHands()
    {
        if (!ProductionHandsOn) return;
        var pr = Prod;
        int n = Map.Count;
        if (pr.HerdShare.Length == n) return;
        var share = new double[n];
        var r0 = new double[n * 4];
        Array.Fill(share, -1.0);
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
            double pool = PooledLandHands(p);
            double g = SplitApplies(p) && pool > 1e-9 ? Math.Clamp(HerdSlotHands(p) / pool, 0, 1) : -1;
            share[p] = g;
            SetReturns0(p, r0, pool, Math.Max(0, g));
        }
        pr.HerdShare = share; pr.Return0 = r0;
    }

    void SetReturns0(int p, double[] r0, double pool, double g)
    {
        r0[p * 4 + 2] = GrainPrice(p); r0[p * 4 + 3] = WoolPrice(p);
        if (pool <= 1e-9) { r0[p * 4] = r0[p * 4 + 1] = 0; return; }
        var (rc, rg) = HandReturns(p, pool, g);
        r0[p * 4] = rc; r0[p * 4 + 1] = rg;
    }

    /// <summary>The price of the province's food over about a year (the running ration's), so one harvest's weather does not move hands.</summary>
    double GrainPrice(int p) => PriceAtRation(Prod.Ration[p] > 0 ? Prod.Ration[p] : D.FoodNormalRation);

    /// <summary>Wool's price in the province's market (1 with markets off or no wool traded).</summary>
    double WoolPrice(int p)
    {
        if (!MarketsOn) return 1;
        int g = Data.MarketGoods.IndexOf("wool");
        return g >= 0 && Market(MarketOf(p)) is { } mk && g < mk.Price.Length && mk.Price[g] > 0 ? mk.Price[g] : 1;
    }

    /// <summary>
    /// The year's move of hands (settlement's month, after the crops' spread): per province, the herd's share of the
    /// land's hands a share of the gap (production_hands_drag) toward where a crop hand's and a herding hand's last
    /// returns stand alike against 1337's.
    /// </summary>
    internal void HandsYear()
    {
        if (!ProductionHandsOn || State.Production == null) return;
        EnsureHands();
        var pr = Prod;
        int n = Map.Count;
        double drag = D.ProductionHandsDrag;
        var share = (double[])pr.HerdShare.Clone();
        var r0 = pr.Return0;
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
            double pool = PooledLandHands(p);
            if (pool <= 1e-9) continue;
            if (!SplitApplies(p)) { share[p] = -1; continue; }
            if (share[p] < 0)
            {
                share[p] = Math.Clamp(HerdSlotHands(p) / pool, 0, 1); // the grass newly here: from the jobs as they are
                if (r0[p * 4] <= 0 || r0[p * 4 + 1] <= 0) SetReturns0(p, r0, pool, share[p]);
                continue;
            }
            double rc0 = r0[p * 4], rg0 = r0[p * 4 + 1];
            if (rc0 <= 1e-12 || rg0 <= 1e-12) continue;
            // In money against 1337: the crops' at grain's price, the grass's a share in wool at its market's price and the
            // rest (meat, milk) at grain's (P5 will price each of the herd's goods).
            double pf = r0[p * 4 + 2] > 0 ? GrainPrice(p) / r0[p * 4 + 2] : 1, pw = r0[p * 4 + 3] > 0 ? WoolPrice(p) / r0[p * 4 + 3] : 1;
            double wool = D.ProductionGrassWoolShare;
            bool herds = HerdsReady; // stage P5a: the herding hand's return carries the prices itself (HandReturns)
            double vc = pf, vg = herds ? 1 : wool * pw + (1 - wool) * pf;
            double Gap(double g) { var (rc, rg) = herds ? HandReturns(p, pool, g, pf, pw) : HandReturns(p, pool, g); return rc * vc / rc0 - rg * vg / rg0; } // rises with g
            double lo = 0, hi = 1, target;
            if (Gap(lo) >= 0) target = 0;
            else if (Gap(hi) <= 0) target = 1;
            else
            {
                for (int it = 0; it < 16; it++) { double mid = 0.5 * (lo + hi); if (Gap(mid) < 0) lo = mid; else hi = mid; }
                target = 0.5 * (lo + hi);
            }
            share[p] += drag * (target - share[p]);
        }
        pr.HerdShare = share;
        prodStamp++;
    }
}
