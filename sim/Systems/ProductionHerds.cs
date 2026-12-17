using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Production stage P5a (docs/design/production.md §14 P5a; research P§1.14; switch production_herds, with
/// production_crops, production_buffers and production_pastoral): the herd as a stock of beasts by kind
/// (common/beasts), the capital of the households that hold it.
///
/// - Kinds held: the province's crops record's animals in 1337 (a quarter where it says "few"), its land neighbours'
///   where it has none, the "default" kinds on a world without records; the draught oxen only where the plough is held.
/// - What the land carries (P1b's livestock units: the arable's farm beasts, the grass's): the grass's in proportion to
///   the pasture against 1337's (the custom density). The draught kinds are sized by the arable's need (common/farming
///   draught_head, oxen a hectare sown), the rest of the units divided among the kinds held by their weights.
/// - The year (at the harvest): each kind dies (death), is born (birth, as the herders' care and the year's feed allow),
///   and what the year's feed cannot carry is slaughtered; the feed is the worse of the grass's year and the winter's
///   (hay from the grass, straw, stubble and fodder from the crop, by the arable's share of the herd): a short harvest
///   kills beasts. The normal offtake's meat and milk are the grass's food; the rest of the kill goes into the food in
///   hand. A dead or slaughtered beast gives its hide; the sheep are shorn.
/// - The grass's food: 1337's, × the herd on the grass against 1337's × the herders' care a beast against 1337's to
///   production_herd_care_elasticity (the herd is the capital; another herder adds little).
/// - Draught: the draught kinds' work against the arable's need sets how much of the draught tasks teams cover (τ); the
///   rest are done by hand at draught_hand times the days (design §1.3), so the customary days a hectare rise and u
///   falls: the same hands work less land as well.
/// - Famine: the hungry kill their beasts in slaughter_order (small stock first, the team last) down to the breeding
///   core; after, the herd is restocked by its births (sheep and pigs fast, cattle and camels slow).
/// - Goods: wool and the horses bred are sold through the province's own goods job (its output × the herd's against
///   1337's: <see cref="HerdGoodsFactor"/>, read by Jobs.SlotValue and the markets' supply), so the sale is the job's and
///   the money rule holds; hides and dung are counted (<see cref="HerdLog"/>) for the recipes and the soil stage.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Stage P5a on (production_herds with crops, buffers and pastoral, and beasts defined).</summary>
    public bool ProductionHerdsOn => ProductionBuffersOn && ProductionPastoralOn && D.ProductionHerds && Data.Beasts.Count > 0;

    /// <summary>The herds by kind are set up (the switch on and the arrays sized).</summary>
    bool HerdsReady => ProductionHerdsOn && State.Production is { } pr && pr.Beasts.Length == Map.Count * Data.Beasts.Count && pr.HerdBase.Length == Map.Count * 6;

    /// <summary>Optional record of the herds' flows (not state; null: nothing is recorded).</summary>
    public HerdLog? HerdAcct;

    /// <summary>The beasts were changed from outside the year's steps (a test, a murrain): what reads them is reckoned again.</summary>
    internal void HerdsChanged() => prodStamp++;

    /// <summary>Thousands of head of a kind in the province (0 with herds off).</summary>
    public double Beasts(int p, int kind) => HerdsReady ? Prod.Beasts[p * Data.Beasts.Count + kind] : 0;

    // ------------------------------------------------------------------ kinds held

    double[][]? beastWeights;

    /// <summary>Each kind's weight in the province's herd (0: not held): its record's, its neighbours', or the defaults.</summary>
    double[] BeastWeights(int p)
    {
        int n = Map.Count, k = Data.Beasts.Count;
        if (beastWeights == null || beastWeights.Length != n)
        {
            var w = new double[n][];
            var def = new double[k];
            foreach (var b in Data.Beasts.All) def[b.Index] = b.Default ? 1 : 0;
            int plough = Data.CropDefs.IndexOf("plough");
            for (int q = 0; q < n; q++)
            {
                if (Map.Provinces[q].Sea) { w[q] = new double[k]; continue; }
                if (!Data.CropsFromWorld) { w[q] = (double[])def.Clone(); continue; }
                if (Data.BeastsHeld1337.TryGetValue(q, out var r)) { w[q] = r; continue; }
                var f = new double[k];
                foreach (int nb in Map.Provinces[q].Neighbors)
                    if (Data.BeastsHeld1337.TryGetValue(nb, out var x))
                        for (int i = 0; i < k; i++) f[i] = Math.Max(f[i], x[i]);
                w[q] = f;
            }
            // A province whose people hold grazing beasts (P1c, held or spread) but whose record names none of the kinds: the defaults.
            for (int q = 0; q < n; q++)
                if (!Map.Provinces[q].Sea && w[q].All(x => x <= 0)) w[q] = (double[])def.Clone();
            beastWeights = w;
        }
        return beastWeights[p];
    }

    // ------------------------------------------------------------------ what the land carries, by kind

    /// <summary>
    /// The livestock units the province's land carries in a normal year (thousands): the arable's farm beasts (each crop
    /// class's area × its system's stock × fit) and the grass's (with herds: 1337's × the pasture against 1337's; before,
    /// P1b's: what the herding places work at the floor). <paramref name="increase"/>: P1b's weighted increase.
    /// </summary>
    double HerdCarry(int p, out double arable, out double grass, out double increase)
    {
        arable = grass = increase = 0;
        if (!ProductionCropsOn || Map.Provinces[p].Sea) return 0;
        if (!HoldsBeasts(p)) { increase = 0.15; return 0; } // P1c: a people without grazing beasts keeps none (ProductionCrops.cs)
        double inc = 0;
        foreach (var c in CropYear(p, false, new List<CropClass>(4)))
        {
            double x = c.Area * c.System.Stock * c.Climate;
            arable += x; inc += x * c.System.Increase;
        }
        if (HerdsReady && Prod.HerdBase[p * 6 + 2] > 1e-12 && Sett.Pasture0[p] > 1e-12)
        {
            grass = Prod.HerdBase[p * 6 + 2] * Sett.Pasture[p] / Sett.Pasture0[p];
            inc += grass * (GrassSystemOf(p)?.Increase ?? 0.15);
        }
        else if (GrassClass(p, false, withHerd: false, capacity: true) is { } g)
        {
            grass = g.Workable * g.System.Stock * g.Climate;
            inc += grass * g.System.Increase;
        }
        double h = arable + grass;
        increase = h > 1e-12 ? inc / h : 0.15;
        return h;
    }

    /// <summary>
    /// The arable's need of draught (thousands of oxen): each crop class's area × its system's draught_head, × the share
    /// sown this year unless <paramref name="custom"/> (what the herd is kept for: the whole arable sown at custom).
    /// </summary>
    double DraughtNeed(int p, List<CropClass>? classes = null, bool custom = true)
    {
        double need = 0;
        foreach (var c in classes ?? CropYear(p, false, new List<CropClass>(4))) need += c.Area * (custom ? 1 : c.Sown) * c.System.DraughtHead;
        return need;
    }

    /// <summary>
    /// Head of each kind the province's land carries in a normal year (thousands): the draught kinds held sized by the
    /// arable's need (oxen two to one over horses where both are held: their draught_weight), within
    /// production_draught_lu_max of the arable's units; the rest of the arable's units and the grass's divided among the
    /// kinds held by their crop and grass weights (a pig does not graze). A kind reared from another (the ox from the
    /// cattle) has enough of that kind on the farms to replace its deaths three times over (bred_share of their births;
    /// a team broken by a bad winter or a famine is made good in a few years, not only its normal deaths), taken from
    /// the other kinds' farm units. <paramref name="onGrass"/> (if sized): each kind's share on the grass
    /// (the herders'), the rest on the farms (the crop households').
    /// </summary>
    void HerdTargets(int p, Span<double> target, Span<double> onGrass = default)
    {
        target.Clear();
        onGrass.Clear();
        double total = HerdCarry(p, out double arable, out double grass, out _);
        if (total <= 1e-12) return;
        var w = BeastWeights(p);
        var kinds = Data.Beasts.All;
        double need = DraughtNeed(p), a = 0;
        foreach (var b in kinds) if (b.Draught > 0) a += w[b.Index] * b.DraughtWeight * b.Draught;
        double draughtLu = 0;
        if (need > 0 && a > 1e-12)
        {
            foreach (var b in kinds)
                if (b.Draught > 0 && w[b.Index] > 0) { target[b.Index] = need * w[b.Index] * b.DraughtWeight / a; draughtLu += target[b.Index] * b.Lu; }
            double cap = D.ProductionDraughtLuMax * arable;
            if (draughtLu > cap)
            {
                double f = cap / draughtLu;
                foreach (var b in kinds) target[b.Index] *= f;
                draughtLu = cap;
            }
        }
        double ra = Math.Max(0, arable - draughtLu), wc = 0, wg = 0;
        foreach (var b in kinds) { wc += w[b.Index] * b.WeightCrop; if (b.Grazes) wg += w[b.Index] * b.WeightGrass; }
        int k = kinds.Count;
        Span<double> farm = stackalloc double[k], onG = stackalloc double[k]; // livestock units on the farms and on the grass
        foreach (var b in kinds)
        {
            if (wc > 1e-12) farm[b.Index] = ra * w[b.Index] * b.WeightCrop / wc;
            if (wg > 1e-12 && b.Grazes) onG[b.Index] = grass * w[b.Index] * b.WeightGrass / wg;
        }
        // The breeding stock of a kind reared from another: enough of it to replace the reared kind's deaths three times
        // over [calc: at 60% of their target after a bad year, the cows' calves still replace the team's deaths]. England
        // c. 1300 held about two non-working cattle to each working beast (Broadberry et al. 2010 T4 and Figure 2 [R]).
        foreach (var b in kinds)
        {
            int s = b.BredIndex;
            if (s < 0 || w[s] <= 0 || target[b.Index] <= 0) continue;
            var src = Data.Beasts[s];
            if (src.Birth <= 0) continue;
            double want = target[b.Index] * b.Death * 3 / (b.BredShare * src.Birth) * src.Lu - farm[s] - onG[s];
            if (want <= 1e-12) continue;
            double others = 0;
            foreach (var o in kinds) if (o.Index != s && o.Index != b.Index) others += farm[o.Index];
            double take = Math.Min(want, others);
            if (take <= 1e-12) continue;
            foreach (var o in kinds) if (o.Index != s && o.Index != b.Index) farm[o.Index] = Math.Max(0, farm[o.Index] * (1 - take / others));
            farm[s] += take;
        }
        foreach (var b in kinds)
        {
            double lu = farm[b.Index], lg = onG[b.Index];
            double all = target[b.Index] * b.Lu + lu + lg;
            if (onGrass.Length > b.Index) onGrass[b.Index] = all > 1e-12 ? lg / all : 0;
            target[b.Index] += (lu + lg) / b.Lu;
        }
        // Units no kind held takes (only draught kinds held, or no grazer for the grass): the draught kinds carry them.
        double left = (wc > 1e-12 ? 0 : ra) + (wg > 1e-12 ? 0 : grass);
        if (left > 1e-12 && draughtLu > 1e-12)
            foreach (var b in kinds)
                if (b.Draught > 0 && target[b.Index] > 0) target[b.Index] *= 1 + left / draughtLu;
    }

    /// <summary>A kind's head never below nothing (a subtraction's rounding at the edge of zero, of the order of 1e-40).</summary>
    void ClampBeasts(int p)
    {
        var b = Prod.Beasts;
        int k = Data.Beasts.Count;
        for (int i = p * k; i < (p + 1) * k; i++) if (!(b[i] >= 0)) b[i] = 0;
    }

    /// <summary>The herd's livestock units (thousands) from its beasts.</summary>
    double HerdLu(int p)
    {
        var pr = Prod;
        int k = Data.Beasts.Count;
        double lu = 0;
        foreach (var b in Data.Beasts.All) lu += pr.Beasts[p * k + b.Index] * b.Lu;
        return lu;
    }

    /// <summary>The draught work held against the year's need (the arable sown; 1 = covered; uncapped).</summary>
    double DraughtCover(int p, List<CropClass>? classes = null)
    {
        double need = DraughtNeed(p, classes, custom: false);
        if (need <= 1e-12) return 1;
        var pr = Prod;
        int k = Data.Beasts.Count;
        double work = 0;
        foreach (var b in Data.Beasts.All) if (b.Draught > 0) work += pr.Beasts[p * k + b.Index] * b.Draught;
        return work / need;
    }

    /// <summary>
    /// The customary days a hectare against 1337's for the draught cover (design §1.3): the system's draught tasks
    /// (draught_share of its days) done by teams where the cover reaches, by hand at draught_hand times the days where it
    /// does not; against 1337's cover. 1 with herds off or no draught tasks.
    /// </summary>
    internal double DraughtDaysFactor(int p, FarmingSystemDef sys, double cover)
    {
        if (!HerdsReady || sys.DraughtShare <= 0 || sys.DraughtHead <= 0) return 1;
        double s = sys.DraughtShare, m = sys.DraughtHand, t = Math.Clamp(cover, 0, 1), t0 = Math.Clamp(Prod.HerdBase[p * 6 + 3], 0, 1);
        double now = (1 - s) + s * (t + (1 - t) * m), then = (1 - s) + s * (t0 + (1 - t0) * m);
        return then > 1e-12 ? now / then : 1;
    }

    /// <summary>
    /// Sets the herds by kind (the start, or a game saved without them): what each kind's share of what the land carries
    /// would be, scaled to the herd as it stands; and the grass's base at 1337 (its food and days, what it carries, the
    /// draught cover).
    /// </summary>
    void EnsureHerds()
    {
        if (!ProductionHerdsOn || State.Production == null) return;
        var pr = Prod;
        int n = Map.Count, k = Data.Beasts.Count;
        if (pr.Beasts.Length == n * k && pr.Beasts0.Length == n * k && pr.HerdBase.Length == n * 6) return;
        EnsureHerd();
        var hb = new double[n * 6];
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            // What the grass carried in 1337 is what its keepers kept: the area the herders' days work at the least care
            // a hectare (the system's floor) at its stock, not the area the herding places would work were they all
            // filled. Where grass is plentiful and people few (the pampas, the Somali plain, the Kolyma) the keepers bind.
            if (GrassClass(p, false, withHerd: false) is { } g)
            {
                hb[p * 6] = g.Gross; hb[p * 6 + 1] = g.LabourDays;
                hb[p * 6 + 2] = g.Workable * g.System.Stock * g.Climate;
            }
        }
        var b = new double[n * k];
        Span<double> t = stackalloc double[k];
        pr.HerdBase = hb;
        pr.Beasts = b; // sized: the targets below read the grass's base
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            HerdTargets(p, t);
            double lu = 0;
            for (int i = 0; i < k; i++) lu += t[i] * Data.Beasts[i].Lu;
            double scale = lu > 1e-12 ? Math.Min(pr.Herd[p], lu) / lu : 0; // P1b's herd, at most what the keepers keep
            for (int i = 0; i < k; i++) b[p * k + i] = Math.Max(0, t[i] * scale);
            hb[p * 6 + 3] = Math.Min(1, DraughtCover(p));
            hb[p * 6 + 4] = GrainPrice(p); hb[p * 6 + 5] = WoolPrice(p);
        }
        pr.Beasts0 = (double[])b.Clone();
        for (int p = 0; p < n; p++) if (!Map.Provinces[p].Sea) pr.Herd[p] = HerdLu(p);
        prodStamp++;
    }

    // ------------------------------------------------------------------ the grass's food with the herd as its capital

    /// <summary>The herd's livestock units on the grass: its units × the grass's share of what the land carries.</summary>
    double GrassLu(int p)
    {
        double total = HerdCarry(p, out _, out double grass, out _);
        return total > 1e-12 ? HerdLu(p) * grass / total : 0;
    }

    /// <summary>
    /// The grass's gross with herds (thousands of rations): 1337's × the herd on the grass against 1337's × the care a
    /// beast against 1337's (the herders' days a unit) to the elasticity, at most production_herd_care_max. A grass
    /// that had no food in 1337 yields as its system's custom a unit (P1b's below the floor). Sets the class's U to the care.
    /// </summary>
    void HerdGrassFood(int p, CropClass c)
    {
        var hb = Prod.HerdBase;
        double g0 = hb[p * 6], d0 = hb[p * 6 + 1], l0 = hb[p * 6 + 2], lu = GrassLu(p), days = c.LabourDays;
        var sys = c.System;
        double perLu, daysLu;
        if (g0 > 1e-12 && d0 > 1e-12 && l0 > 1e-12) { perLu = g0 / l0; daysLu = d0 / l0; }
        else
        {
            double floor = Math.Pow(sys.FloorOutput, 1 / (sys.Alpha - 1));
            perLu = sys.Stock > 0 ? sys.Level * sys.FloorOutput * floor / sys.Stock : 0;
            daysLu = sys.Stock > 0 && c.Climate > 0 ? floor * sys.Days / (sys.Stock * c.Climate) : 0;
        }
        double care = lu > 1e-12 && daysLu > 1e-12 ? days / (lu * daysLu) : 0;
        c.U = care;
        c.Gross = lu * perLu * Math.Pow(Math.Min(care, D.ProductionHerdCareMax), D.ProductionHerdCareElasticity) * c.Weather;
        c.Net = c.Gross; c.Seed = c.Feed = 0;
    }

    /// <summary>
    /// The grass's last hectare with herds (rations of grain a year, a normal year; settlement's conversion reads it
    /// against the arable's): what a hectare more of grass carries at 1337's density × a unit's food at 1337's care, its
    /// wool valued at wool's price against grain's (each against 1337's), the land's share of it (1 − the care elasticity).
    /// </summary>
    double HerdGrassRent(int p)
    {
        var hb = Prod.HerdBase;
        double g0 = hb[p * 6], pa0 = Sett.Pasture0[p];
        if (g0 <= 1e-12 || pa0 <= 1e-12) return 0;
        return (1 - D.ProductionHerdCareElasticity) * g0 / pa0 * HerdValueFactor(p);
    }

    /// <summary>
    /// What a ration of the grass's food is worth with its wool, in rations of grain, against 1337: 1 + the wool's value
    /// against the food's (from the kinds held) × wool's price against grain's (against 1337's).
    /// </summary>
    internal double HerdValueFactor(int p)
    {
        double w = HerdWoolShare(p);
        if (w <= 0 || w >= 1) return 1;
        var hb = Prod.HerdBase;
        double pf0 = hb[p * 6 + 4], pw0 = hb[p * 6 + 5];
        double rel = pf0 > 1e-12 && pw0 > 1e-12 ? WoolPrice(p) / pw0 / (GrainPrice(p) / pf0) : 1;
        return 1 + w / (1 - w) * rel;
    }

    /// <summary>The herders' care a beast against 1337's (1 at the start; 0 without herds or herders).</summary>
    internal double HerdCare(int p) => HerdsReady && GrassClass(p, false) is { } g ? g.U : 0;

    // ------------------------------------------------------------------ the year

    /// <summary>
    /// The herds' year at the harvest (in place of P1b's HerdYear with herds on): see the class summary. Records the
    /// livestock units born and gone (died or killed) in the food account, and the kinds' flows in <see cref="HerdAcct"/>.
    /// </summary>
    void HerdsYear(int p)
    {
        EnsureHerds();
        var pr = Prod;
        var ps = State.Provinces[p];
        int k = Data.Beasts.Count;
        Span<double> t = stackalloc double[k], onGrass = stackalloc double[k];
        HerdTargets(p, t, onGrass);
        double total = HerdCarry(p, out double arable, out _, out _);
        var gs = GrassSystemOf(p);
        double wg = gs?.Weather ?? 0.5, hf = ps.HarvestFactor;
        double fg = Math.Max(0, 1 + wg * (hf - 1));
        double cropShare = total > 1e-12 ? arable / total : 0;
        // The worst season: the grass's year, or the winter's (hay from the grass; straw, stubble and fodder from the crop).
        double feed = Math.Max(0, fg + cropShare * Math.Min(0, hf - fg));
        // The herders' care a beast against 1337's on the grass (where no one herded in 1337 the households' custom did:
        // full); the farms' beasts are the crop households' and fully cared for.
        double grassCare = Prod.HerdBase[p * 6 + 1] > 1e-12 ? Math.Pow(Math.Clamp(HerdCare(p), 0, 1), D.ProductionHerdCareElasticity) : 1;
        double bornLu = 0, goneLu = 0, meat = 0;
        var log = HerdAcct;
        Span<double> young = stackalloc double[k]; // each kind's births this year (a kind bred from another takes its young)
        Span<double> kill = stackalloc double[k], held = stackalloc double[k], dead = stackalloc double[k], care = stackalloc double[k];
        foreach (var b in Data.Beasts.All)
        {
            int i = p * k + b.Index;
            double h = pr.Beasts[i];
            if (h <= 1e-12 && t[b.Index] <= 1e-12) continue;
            double careBirth = onGrass[b.Index] * grassCare + (1 - onGrass[b.Index]);
            double died = b.Death * h;
            double born;
            int src = b.BredIndex;
            if (src >= 0 && pr.Beasts[p * k + src] > 1e-9)
            {
                // Reared from the other kind's young of the year (the ox from the cattle's steers), up to what the year's feed carries.
                born = Math.Min(Math.Max(0, t[b.Index] * Math.Min(1, feed) - (h - died)), b.BredShare * young[src]);
                born = Math.Min(born, pr.Beasts[p * k + src]);
                pr.Beasts[p * k + src] -= born;
                young[src] -= born;
                bornLu -= born * Data.Beasts[src].Lu; // they were counted born to the other kind
                log?.Rear(p, src, b.Index, born);
            }
            else
            {
                // Births from what is held (restocking a kind wiped out takes a twentieth of its target bought in from neighbours, as P1b).
                born = b.Birth * Math.Max(h, h <= 1e-9 ? 0.05 * t[b.Index] : 0) * careBirth * Math.Min(1, feed);
                log?.Born1(p, b.Index, born);
            }
            young[b.Index] = born;
            // Beyond what the land carries in a good year (its target × the feed, the target in a bad one) the beasts are sold or killed.
            double h1 = h - died + born;
            double killed = Math.Max(0, h1 - t[b.Index] * Math.Max(1, feed));
            pr.Beasts[i] = h1 - killed;
            kill[b.Index] = killed; held[b.Index] = h; dead[b.Index] = died; care[b.Index] = careBirth;
            bornLu += born * b.Lu;
        }
        // A bad year: what the feed cannot carry is killed in slaughter order (the small stock first, the team last), each
        // kind no lower than 1 − production_herd_loss_max of what it held (or of its target, if below).
        if (feed < 1)
        {
            double excess = 0;
            foreach (var b in Data.Beasts.All) excess += (pr.Beasts[p * k + b.Index] - t[b.Index] * feed) * b.Lu;
            foreach (var b in Data.Beasts.All.OrderBy(b => b.SlaughterOrder).ThenBy(b => b.Index))
            {
                if (excess <= 1e-12) break;
                int i = p * k + b.Index;
                double floor = Math.Min(held[b.Index], t[b.Index]) * (1 - D.ProductionHerdLossMax);
                double x = Math.Min(Math.Max(0, pr.Beasts[i] - floor), excess / b.Lu);
                if (x <= 0) continue;
                pr.Beasts[i] -= x; kill[b.Index] += x; excess -= x * b.Lu;
            }
        }
        foreach (var b in Data.Beasts.All)
        {
            double h = held[b.Index], killed = kill[b.Index], died = dead[b.Index];
            if (h <= 1e-12 && killed <= 0 && died <= 0) continue;
            // The normal offtake (what a full herd at a normal year leaves) is the grass's and the farms' food already; the rest goes into the food in hand.
            double normal = Math.Max(0, (b.Birth * care[b.Index] - b.Death) * Math.Min(h, t[b.Index]));
            double extra = Math.Max(0, killed - normal);
            meat += extra * b.Carcass;
            goneLu += (died + killed) * b.Lu;
            log?.Year(p, b.Index, 0, died, killed, extra * b.Carcass, (died + killed) * b.Hide, h * b.Wool);
        }
        if (meat > 0)
        {
            ps.Food += meat;
            if (FoodAcct is { } fa) fa.Slaughtered[p] += meat; // counting only (FoodAccount.cs)
        }
        ClampBeasts(p);
        pr.Herd[p] = HerdLu(p);
        if (FoodAcct is { } fa2) { fa2.HerdBorn[p] += bornLu; fa2.HerdKilled[p] += goneLu; } // killed or died: gone from the herd
        prodStamp++;
        ProdLog?.Herd(p, Date.Year, total, pr.Herd[p], goneLu, bornLu);
    }

    /// <summary>
    /// The hungry kill their beasts for food (FamineReserves with herds on): kinds in slaughter_order, each down to
    /// production_herd_keep of what the land carries of it (the breeding core; the team last). Returns rations eaten.
    /// </summary>
    double EatHerds(int p, double want)
    {
        EnsureHerds();
        var pr = Prod;
        int k = Data.Beasts.Count;
        Span<double> t = stackalloc double[k];
        HerdTargets(p, t);
        double eaten = 0, goneLu = 0;
        foreach (var b in Data.Beasts.All.Where(b => b.Carcass > 0).OrderBy(b => b.SlaughterOrder).ThenBy(b => b.Index))
        {
            if (want - eaten <= 1e-12) break;
            int i = p * k + b.Index;
            double spare = Math.Max(0, pr.Beasts[i] - D.ProductionHerdKeep * t[b.Index]);
            if (spare <= 0) continue;
            double head = Math.Min(spare, (want - eaten) / b.Carcass);
            pr.Beasts[i] -= head;
            eaten += head * b.Carcass;
            goneLu += head * b.Lu;
            HerdAcct?.Eaten(p, b.Index, head, head * b.Carcass, head * b.Hide);
        }
        if (eaten <= 0) return 0;
        ClampBeasts(p);
        pr.Herd[p] = HerdLu(p);
        prodStamp++;
        if (FoodAcct is { } fa) { fa.SlaughterEaten[p] += eaten; fa.Eaten[p] += eaten; fa.HerdKilled[p] += goneLu; } // counting only (FoodAccount.cs)
        return eaten;
    }

    /// <summary>
    /// A murrain (the seam for a disease of beasts, not called by the game yet): <paramref name="share"/> of the
    /// province's beasts of a group (common/beasts group: bovine, ovine...) die. Their hides are counted; the herd's units
    /// and the food account move with them. Returns the thousands of head lost.
    /// </summary>
    internal double StrikeBeasts(int p, string group, double share)
    {
        if (!HerdsReady || share <= 0) return 0;
        var pr = Prod;
        int k = Data.Beasts.Count;
        double dead = 0, lu = 0;
        foreach (var b in Data.Beasts.All)
        {
            if (b.Group != group) continue;
            int i = p * k + b.Index;
            double x = pr.Beasts[i] * Math.Min(1, share);
            pr.Beasts[i] -= x;
            dead += x; lu += x * b.Lu;
            HerdAcct?.Year(p, b.Index, 0, x, 0, 0, x * b.Hide, 0);
        }
        ClampBeasts(p);
        pr.Herd[p] = HerdLu(p);
        if (FoodAcct is { } fa) fa.HerdKilled[p] += lu;
        prodStamp++;
        return dead;
    }

    // ------------------------------------------------------------------ goods, value, dung, bands

    /// <summary>
    /// The province's goods job's output against 1337's where it sells what the herd yields (wool: the fleeces of the
    /// kinds held against 1337's; horses: the horses held): read by Jobs.SlotValue and the markets' supply, so the herd's
    /// goods are sold by the job that sold them (the money rule). 1 with herds off or for any other job.
    /// </summary>
    internal double HerdGoodsFactor(int p, in JobSlot slot)
    {
        if (!HerdsReady || slot.Food > 0 || slot.Origin != JobOrigin.Land || !PastureSlot(p, slot)) return 1;
        var g = GoodsOf(p);
        if (g == null) return 1;
        var pr = Prod;
        int k = Data.Beasts.Count;
        double now = 0, then = 0;
        foreach (var b in Data.Beasts.All)
        {
            double w = g.Id == "wool" ? b.Wool : g.Id == "horses" && b.Id == "horses" ? 1 : 0;
            if (w <= 0) continue;
            now += pr.Beasts[p * k + b.Index] * w; then += pr.Beasts0[p * k + b.Index] * w;
        }
        return then > 1e-12 ? now / then : 1;
    }

    /// <summary>Wool's share of what the province's herd yields a year at 1337's (its kinds' value_wool against all their value).</summary>
    internal double HerdWoolShare(int p)
    {
        if (!HerdsReady) return D.ProductionGrassWoolShare;
        var pr = Prod;
        int k = Data.Beasts.Count;
        double wool = 0, all = 0;
        foreach (var b in Data.Beasts.All)
        {
            double h = pr.Beasts0[p * k + b.Index];
            wool += h * b.ValueWool; all += h * (b.ValueWool + b.ValueFood);
        }
        return all > 1e-12 ? wool / all : D.ProductionGrassWoolShare;
    }

    /// <summary>
    /// What the herd would add next year by its births beyond its deaths, kept where it is below what its land carries
    /// (thousands of rations at its carcass): the restocking a herding hand's care makes (the herd as capital).
    /// Only the grass's share of each kind counts: the herders' care makes it (the farms' beasts are the crop households').
    /// <paramref name="targets"/>: the kinds' targets and their shares on the grass, 2 × kinds, if the caller has them
    /// (<see cref="HerdTargetsOf"/>).
    /// </summary>
    internal double HerdRestock(int p, double careRel, double[]? targets = null)
    {
        if (!HerdsReady) return 0;
        var pr = Prod;
        int k = Data.Beasts.Count;
        var t = targets ?? HerdTargetsOf(p);
        double c = Math.Pow(Math.Clamp(careRel, 0, 1), D.ProductionHerdCareElasticity), v = 0;
        foreach (var b in Data.Beasts.All)
        {
            double h = pr.Beasts[p * k + b.Index], room = t[b.Index] - h, g = t[k + b.Index];
            if (room <= 0 || g <= 0) continue;
            v += g * Math.Min(room, Math.Max(0, b.Birth * c - b.Death) * h) * b.Carcass;
        }
        return v;
    }

    /// <summary>The kinds' targets (thousands of head) and each one's share on the grass: an array of 2 × kinds.</summary>
    internal double[] HerdTargetsOf(int p)
    {
        int k = Data.Beasts.Count;
        var a = new double[2 * k];
        HerdTargets(p, a.AsSpan(0, k), a.AsSpan(k, k));
        return a;
    }

    /// <summary>What the province's land carries this year, in thousands of livestock units (the kinds' targets; a read-out).</summary>
    public double HerdTargetLu(int p)
    {
        if (!HerdsReady) return 0;
        var t = HerdTargetsOf(p);
        double lu = 0;
        foreach (var b in Data.Beasts.All) lu += t[b.Index] * b.Lu;
        return lu;
    }

    /// <summary>The province's beasts on the grass (its herders' charge), thousands of livestock units: each kind's head × its share on the grass.</summary>
    public double HerdOnGrassLu(int p)
    {
        if (!HerdsReady) return 0;
        var t = HerdTargetsOf(p);
        int k = Data.Beasts.Count;
        double lu = 0;
        foreach (var b in Data.Beasts.All) lu += Prod.Beasts[p * k + b.Index] * b.Lu * t[k + b.Index];
        return lu;
    }

    /// <summary>Tonnes of dung a year from the province's beasts (thousands), and the arable's share of it (the soil stage reads it).</summary>
    public double Dung(int p, out double onArable)
    {
        onArable = 0;
        if (!HerdsReady) return 0;
        var pr = Prod;
        int k = Data.Beasts.Count;
        double d = 0;
        foreach (var b in Data.Beasts.All) d += pr.Beasts[p * k + b.Index] * b.Dung;
        double total = HerdCarry(p, out double arable, out _, out _);
        onArable = total > 1e-12 ? d * arable / total : 0;
        return d;
    }

    /// <summary>
    /// The livestock units a holding band of the province holds (wealth_bands on): the peasants' bands by their land
    /// (design §14 P5a: a read-out; the bands' own stock is wealth's to wire). 0 with herds or the bands off.
    /// </summary>
    public double BeastsOfBand(int p, int band)
    {
        if (!HerdsReady || !WealthOn || band is < 0 or > 2 || State.Money?.Wealth is not { } w || w.Holdings.Length <= p * WealthState.Bands + 2) return 0;
        double sum = 0;
        for (int b = 0; b <= 2; b++) sum += w.Holdings[p * WealthState.Bands + b];
        return sum > 1e-12 ? Prod.Herd[p] * w.Holdings[p * WealthState.Bands + band] / sum : 0;
    }
}

/// <summary>
/// A record of the herds' flows by kind (not state; set <see cref="Simulation.HerdAcct"/> to collect): per province and
/// kind, thousands of head born, died, killed (the year's slaughter and sale) and eaten in famine; the rations of meat
/// that went into the food in hand; hides (thousands) from the dead and the slaughtered; wool shorn (tonnes).
/// </summary>
public sealed class HerdLog
{
    public readonly int Kinds;
    public readonly double[] Born, Reared, Died, Killed, FamineEaten, Meat, Hides, Wool;

    public HerdLog(int provinces, int kinds)
    {
        Kinds = kinds;
        int n = provinces * kinds;
        Born = new double[n]; Reared = new double[n]; Died = new double[n]; Killed = new double[n]; FamineEaten = new double[n];
        Meat = new double[n]; Hides = new double[n]; Wool = new double[n];
    }

    internal void Born1(int p, int k, double head) => Born[p * Kinds + k] += head;

    /// <summary>Young of kind <paramref name="from"/> reared as kind <paramref name="to"/> (out of the one, into the other).</summary>
    internal void Rear(int p, int from, int to, double head)
    {
        Reared[p * Kinds + from] -= head; Reared[p * Kinds + to] += head;
    }

    internal void Year(int p, int k, double born, double died, double killed, double meat, double hides, double wool)
    {
        int i = p * Kinds + k;
        Born[i] += born; Died[i] += died; Killed[i] += killed; Meat[i] += meat; Hides[i] += hides; Wool[i] += wool;
    }

    internal void Eaten(int p, int k, double head, double meat, double hides)
    {
        int i = p * Kinds + k;
        FamineEaten[i] += head; Meat[i] += meat; Hides[i] += hides;
    }

    /// <summary>World total of a flow by kind.</summary>
    public double Total(double[] flow, int k)
    {
        double x = 0;
        for (int i = k; i < flow.Length; i += Kinds) x += flow[i];
        return x;
    }
}
