using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Production stage P1b (docs/design/production.md §14 P1b; research P§1.11–1.12): what carries a household from one
/// harvest to the next, and somewhere for arable to go.
///
/// Buffers (production_buffers): the stores at the evidence's size and loss (Harvest.cs reads <see cref="StoreBase"/>,
/// <see cref="StoreSpoilageBase"/>); at sowing, seed short of the reserve comes from the farming households' own grain
/// above their famine line, then is advanced from the place's stores and grain and recorded as owed in kind to the
/// province's holder (else the crown); the herd, a stock of livestock units that its land carries, which grows back
/// when below it, is slaughtered when the year's feed fails, and in famine is eaten down to a breeding core before the
/// seed is (wealth §3.4's chain: kind, then stock, then seed and land).
///
/// Pastoral (production_pastoral): the province's grass is farmed by its grass system (common/farming kind "grass") on
/// the days of its herders (production_herding_jobs and the livestock goods jobs), by the crops' own function; the herd
/// scales its food. Settlement's abandonment reads the days worked against custom (idle arable, below the floor, goes to
/// grass), its grazing reads the herd, and the holders put arable to grass where a hectare of grass returns more than
/// the last hectare of arable. The herd's goods (wool, hides, horses bred) are data until stage P5 puts them on the
/// markets: until then the choice counts only the food each use puts in the stock.
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Stage P1b's buffers on (production_buffers with production_crops; never with the extension).</summary>
    public bool ProductionBuffersOn => ProductionCropsOn && D.ProductionBuffers && !D.ProductionSettlementExtension;

    /// <summary>Stage P1b's pastoral use on (production_pastoral with production_crops; never with the extension).</summary>
    public bool ProductionPastoralOn => ProductionCropsOn && D.ProductionPastoral && !D.ProductionSettlementExtension;

    /// <summary>Room in store without granaries, a share of a year's need (Harvest.cs StoreCapacity).</summary>
    internal double StoreBase => ProductionBuffersOn ? D.ProductionStoreBase : D.FoodStoreBase;

    /// <summary>Share of the stores lost a year before buildings (Harvest.cs StoreSpoilage).</summary>
    internal double StoreSpoilageBase => ProductionBuffersOn ? D.ProductionStoreSpoilage : D.FoodSpoilage;

    /// <summary>Optional record of harvests and sowings for statistics (not state; null: nothing is recorded).</summary>
    public ProductionLog? ProdLog;

    // ------------------------------------------------------------------ the herd

    /// <summary>Thousands of livestock units in the province's herd (0 with buffers off).</summary>
    public double Herd(int p) => ProductionBuffersOn && Prod.Herd.Length > p ? Prod.Herd[p] : 0;

    /// <summary>Sizes the herd's arrays (a game saved before P1b): every herd at what its land carries.</summary>
    void EnsureHerd()
    {
        var pr = Prod;
        int n = Map.Count;
        if (pr.Herd.Length == n && pr.Herd0.Length == n) return;
        pr.Herd = new double[n];
        pr.Herd0 = new double[n];
        for (int p = 0; p < n; p++)
            if (!Map.Provinces[p].Sea) pr.Herd[p] = pr.Herd0[p] = HerdNormal(p, out _);
        prodStamp++;
    }

    // The herd's and the rents' crop years take lists of their own: they are read from inside the land factor's (wages
    // ask for it while jobs are filled), and a shared list would be cleared under a caller still filling it.

    /// <summary>
    /// The herd the province's land carries in a normal year (thousand livestock units): each crop class's farm beasts
    /// (its area × the system's stock × climate fit) and the grass its herders can graze (what the days of the herding
    /// jobs' places, filled or not, work at the floor × the grass system's stock × fit: the pasture's capacity, not this
    /// month's herders, so a month's shuffle of hands neither breeds nor kills beasts). <paramref name="increase"/>: the
    /// herd's growth a year, weighted.
    /// </summary>
    public double HerdNormal(int p, out double increase)
    {
        increase = 0;
        if (!ProductionCropsOn || Map.Provinces[p].Sea) return 0;
        if (!HoldsBeasts(p)) { increase = 0.15; return 0; } // P1c: a people without grazing beasts keeps none (ProductionCrops.cs)
        double h = 0, inc = 0;
        foreach (var c in CropYear(p, false, new List<CropClass>(4)))
        {
            double x = c.Area * c.System.Stock * c.Climate;
            h += x; inc += x * c.System.Increase;
        }
        if (GrassClass(p, false, withHerd: false, capacity: true) is { } g)
        {
            double x = g.Workable * g.System.Stock * g.Climate;
            h += x; inc += x * g.System.Increase;
        }
        increase = h > 1e-12 ? inc / h : 0.15;
        return h;
    }

    /// <summary>The herd against what its land carries (1 = full), at most 1: the grass's food follows it.</summary>
    internal double HerdFactor(int p)
    {
        if (!ProductionBuffersOn || Prod.Herd.Length <= p) return 1;
        double n = HerdNormal(p, out _);
        return n > 1e-12 ? Math.Clamp(Prod.Herd[p] / n, 0, 1) : 1;
    }

    /// <summary>
    /// The herd's year (at the harvest, after the crop is in): the year's feed is what the land carries × the year on
    /// grass (the grass system's weather sensitivity on the harvest's yield factor). A herd above it is slaughtered down to
    /// it, and the meat goes into the food in hand (the beasts that cannot be wintered); one below it grows back by the
    /// herd's increase (from at least a twentieth of what the land carries, bought in from neighbours). A short year kills at
    /// most production_herd_loss_max of the herd (the rest live thin).
    /// </summary>
    internal void HerdYear(int p)
    {
        if (!ProductionBuffersOn) return;
        EnsureHerd();
        var pr = Prod;
        var ps = State.Provinces[p];
        double normal = HerdNormal(p, out double inc);
        var gs = GrassSystemOf(p);
        double wg = gs?.Weather ?? 0.5;
        double feed = Math.Max(0, 1 + wg * (ps.HarvestFactor - 1));
        double h = pr.Herd[p], cap = Math.Max(normal * feed, Math.Min(h, normal) * (1 - D.ProductionHerdLossMax));
        double killed = 0, born = 0;
        if (h > cap)
        {
            killed = h - cap;
            pr.Herd[p] = cap;
            double food = killed * D.ProductionSlaughterRations;
            ps.Food += food;
            if (FoodAcct is { } fa) fa.Slaughtered[p] += food; // counting only (FoodAccount.cs)
        }
        else
        {
            born = Math.Min(cap - h, inc * Math.Max(h, 0.05 * normal));
            pr.Herd[p] = h + born;
        }
        if (FoodAcct is { } fa2) { fa2.HerdKilled[p] += killed; fa2.HerdBorn[p] += born; }
        prodStamp++;
        ProdLog?.Herd(p, Date.Year, normal, h, killed, born);
    }

    /// <summary>
    /// The famine's reserves, month by month (ConsumeFood, after the larder's share): where the month's eating would
    /// leave the households below production_seed_eaten_below, the households with beasts slaughter them down to the
    /// breeding core (production_herd_keep of what the land carries), then the farming households eat the seed reserve
    /// (<see cref="EatSeed"/>). Returns the rations eaten from both.
    /// </summary>
    internal double FamineReserves(int p, double eat, double pop)
    {
        double meat = EatHerd(p, eat, pop);
        return meat + EatSeed(p, eat + meat, pop);
    }

    double EatHerd(int p, double eat, double pop)
    {
        if (!ProductionBuffersOn || Prod.Herd.Length <= p) return 0;
        double h = Prod.Herd[p];
        if (h <= 1e-12 || D.ProductionSlaughterRations <= 0) return 0;
        double want = (D.ProductionSeedEatenBelow * pop / 12.0 - eat) * LandShare(p);
        if (want <= 0) return 0;
        double keep = D.ProductionHerdKeep * HerdNormal(p, out _);
        double take = Math.Min(want, Math.Max(0, h - keep) * D.ProductionSlaughterRations);
        if (take <= 0) return 0;
        double units = take / D.ProductionSlaughterRations;
        Prod.Herd[p] = h - units;
        prodStamp++;
        if (FoodAcct is { } fa) { fa.SlaughterEaten[p] += take; fa.Eaten[p] += take; fa.HerdKilled[p] += units; } // counting only (FoodAccount.cs)
        return take;
    }

    /// <summary>The households on the land (crop and herding hands) against all the hands at work: who holds the beasts.</summary>
    double LandShare(int p)
    {
        var j = Jobs(p);
        double land = 0, all = 0;
        for (int i = 0; i < j.Slots.Length; i++)
        {
            all += j.Filled[i];
            if (CropSlot(p, j.Slots[i]) || HerdSlot(p, j.Slots[i])) land += j.Filled[i];
        }
        return all > 1e-9 ? land / all : 1;
    }

    // ------------------------------------------------------------------ sowing: the chain, and seed advanced as a claim

    /// <summary>
    /// Seed short of the reserve at sowing, with buffers (wealth §3.4's chain, P§1.11): first the farming households' own
    /// grain above their famine line; then the place's stores and grain above the province's famine line, advanced and
    /// owed in kind to the province's holder (else the crown). Returns what was found; the rest lies unsown.
    /// </summary>
    internal double SeedChain(int p, double shortBy)
    {
        var ps = State.Provinces[p];
        var pr = Prod;
        int months = MonthsToHarvest(p, Date.Month);
        double pop = TotalPop(p), farm = FarmShare(p);
        double ownKeep = D.ProductionSeedEatenBelow * pop * farm * months / 12.0;
        double own = Math.Min(shortBy, Math.Max(0, Math.Max(0, ps.Food) * farm - ownKeep));
        if (own > 0) { ps.Food -= own; pr.Seed[p] += own; }
        double keep = D.ProductionSeedEatenBelow * pop * months / 12.0;
        double adv = Math.Min(shortBy - own, Math.Max(0, Math.Max(0, ps.Stores) + Math.Max(0, ps.Food) - keep));
        if (adv > 0)
        {
            double fromStores = Math.Min(adv, Math.Max(0, ps.Stores));
            ps.Stores -= fromStores;
            ps.Food -= adv - fromStores;
            pr.Seed[p] += adv;
            RecordAdvance(p, adv);
        }
        else adv = 0;
        if (FoodAcct is { } fa) { fa.SeedTaken[p] += own + adv; fa.SeedAdvanced[p] += adv; } // counting only (FoodAccount.cs)
        ProdLog?.Sow(p, Date.Year, own, adv);
        return own + adv;
    }

    /// <summary>Adds seed advanced to the province's record with its creditor (the holder, else the owner's crown).</summary>
    void RecordAdvance(int p, double rations)
    {
        var ps = State.Provinces[p];
        int lord = ps.Holder, country = ps.Owner;
        var list = Prod.Advances;
        foreach (var a in list)
            if (a.Province == p && a.Lord == lord && a.Country == country)
            {
                a.Rations += rations; a.Last = rations; a.Day = State.Day;
                return;
            }
        list.Add(new SeedAdvance { Province = p, Lord = lord, Country = country, Rations = rations, Last = rations, First = State.Day, Day = State.Day });
    }

    /// <summary>Thousands of rations of seed the province's farming households owe for seed advanced (0 with buffers off).</summary>
    public double SeedOwed(int p)
    {
        if (!ProductionBuffersOn) return 0;
        double x = 0;
        foreach (var a in Prod.Advances) if (a.Province == p) x += a.Rations;
        return x;
    }

    /// <summary>The province's seed advances, oldest first (for the panel and wealth).</summary>
    public IEnumerable<SeedAdvance> SeedAdvances(int p) =>
        ProductionBuffersOn ? Prod.Advances.Where(a => a.Province == p) : Enumerable.Empty<SeedAdvance>();

    // ------------------------------------------------------------------ grass

    /// <summary>The province's grass system (null with pastoral off or none defined).</summary>
    public FarmingSystemDef? GrassSystemOf(int p)
    {
        if (Map.Provinces[p].Sea) return null;
        EnsureFarming();
        int g = farmGrass![p];
        return g >= 0 ? Data.FarmingSystems[g] : null;
    }

    /// <summary>Is the slot herding (with pastoral on): a land food job named in production_herding_jobs, or a livestock goods job with food?</summary>
    bool HerdSlot(int p, in JobSlot slot) =>
        ProductionPastoralOn && slot.Origin == JobOrigin.Land && slot.Food > 0 && (PastureSlot(p, slot) || D.ProductionHerdingJobs.Contains(slot.Source)) && HoldsBeasts(p);

    /// <summary>
    /// The province's grass as a class of its grass system (pastoral on): its area settlement's pasture, its days the
    /// herders', its output by the crops' function (below the floor the rest lies ungrazed), the food scaled by the
    /// herd against what the land carries. Null with pastoral off or no grass. <paramref name="capacity"/>: with the
    /// herding jobs' places all filled (the herd's normal).
    /// </summary>
    public CropClass? GrassClass(int p, bool actual, bool withHerd = true, bool capacity = false, double handsAt = -1)
    {
        if (!ProductionPastoralOn || Map.Provinces[p].Sea) return null;
        var sys = GrassSystemOf(p);
        double area = Sett.Pasture[p];
        if (sys == null || area <= 1e-12) return null;
        bool nomads = Herders(p); // P1c: a people with beasts and no crop its land allows herds with its crop jobs' hands too
        var j = Jobs(p);
        double hands = 0, tw = 0;
        for (int i = 0; i < j.Slots.Length; i++)
        {
            var slot = j.Slots[i];
            double x = capacity ? slot.Count : j.Filled[i];
            if (!(HerdSlot(p, slot) || nomads && CropSlot(p, slot)) || x <= 0) continue;
            hands += x;
            tw += x * TechniqueJobFactor(p, slot);
        }
        double tech = hands > 1e-12 ? tw / hands : 1;
        if (!capacity && handsAt >= 0) hands = handsAt; // stage P1d (ProductionHands.cs)
        else if (!capacity && HandsSplit(p)) hands = PooledLandHands(p) * Prod.HerdShare[p];
        var c = new CropClass
        {
            Water = -2, System = sys, Area = area, Worth = area, Sown = 1, Level = sys.Level, Technique = tech,
            Hands = hands, LabourDays = hands * D.ProductionDaysAHand * ProductionHealth(p),
        };
        c.Climate = ClimateFit(p, sys);
        c.Weather = actual ? CropWeather(p, sys) : 1;
        EvaluateCrop(c);
        if (withHerd)
        {
            double f = HerdFactor(p);
            c.Gross *= f; c.Net = c.Gross; c.Seed = c.Feed = 0;
        }
        return c;
    }

    /// <summary>Food from the province's grass this year (thousands of rations; 0 with pastoral off).</summary>
    double GrassFood(int p, bool actual) => GrassClass(p, actual) is { } g ? g.Net : 0;

    // ------------------------------------------------------------------ plough or grass: what the last hectare returns

    /// <summary>What a class's last hectare adds a year at its days (rations a hectare of normal land): the land's share on the curve.</summary>
    static double MarginalHectare(CropClass c)
    {
        if (c.U <= 0 || c.U < c.Floor) return 0; // below the floor more land lies idle: it adds nothing
        double a = c.System.Alpha;
        double g = c.U > c.Ceiling ? Math.Pow(c.Ceiling, a) : (1 - a) * Math.Pow(c.U, a);
        return c.Level * c.Climate * c.Soil * c.Technique * g;
    }

    /// <summary>
    /// The arable's last hectare (rations a year, a normal year): its quality × what it adds on the curve, less the seed
    /// it needs (where it is worked at all), weighted over the classes by area.
    /// </summary>
    public double ArableRent(int p)
    {
        if (!ProductionCropsOn) return 0;
        double q = LandQualityAt(p, Sett.Arable[p]), r = 0, area = 0;
        foreach (var c in CropYear(p, false, new List<CropClass>(4)))
        {
            double m = MarginalHectare(c);
            double rent = m > 0 ? q * m - c.System.Seed * c.Level * c.Climate : 0;
            r += c.Area * rent; area += c.Area;
        }
        return area > 1e-12 ? r / area : 0;
    }

    /// <summary>The grass's last hectare (rations of meat and dairy a year, a normal year, at the herd's strength).</summary>
    public double GrassRent(int p) => GrassClass(p, false) is { } g ? MarginalHectare(g) * HerdFactor(p) : 0;

    /// <summary>Kha of arable the days cannot work at the floor (they lie idle: settlement's abandonment reads it).</summary>
    public double IdleArable(int p)
    {
        double idle = 0;
        foreach (var c in CropYear(p, false, new List<CropClass>(4))) idle += Math.Max(0, c.Area - c.Workable);
        return idle;
    }

    /// <summary>
    /// The arable the holders aim at with pastoral on (settlement's target): what the crop days work at custom (days
    /// against custom 1; land worse than the last hectare at custom is not ploughed), within the ploughable land; where a
    /// hectare of grass returns more than the arable's last, no more than the arable there is.
    /// </summary>
    double PastoralTargetArable(int p, Breakdown? b)
    {
        var s = Sett;
        double worth = 0;
        foreach (var c in CropYear(p, false, new List<CropClass>(4))) if (c.Days > 0) worth += c.LabourDays / c.Days;
        double lo = 0, hi = Math.Max(s.Ploughable[p], s.Arable[p]);
        if (QualityArable(p, hi) <= worth) lo = hi;
        else
            for (int it = 0; it < 50; it++)
            {
                double mid = 0.5 * (lo + hi);
                if (QualityArable(p, mid) < worth) lo = mid; else hi = mid;
            }
        double t = Math.Min(lo, s.Ploughable[p]);
        b?.Base("What the crop days work at custom", t);
        double ra = ArableRent(p), rg = GrassRent(p);
        b?.Note($"The arable's last hectare {Breakdown.Num(ra, 2)} rations a year; a hectare of grass {Breakdown.Num(rg, 3)}");
        if (rg > ra && t > s.Arable[p]) { t = s.Arable[p]; b?.Note("Grass returns more: no more ploughing"); }
        if (t < s.Arable[p] && t < s.Ploughable[p]) b?.Note("Below the arable: the days do not reach custom on all of it (it is worked thinner, or idle below the floor)");
        return t;
    }

    /// <summary>Kha of arable the holders put to grass this year (pastoral on): settlement_convert_max of it where a hectare of grass returns more than the arable's last.</summary>
    internal double PastoralConversion(int p, double arable) =>
        GrassRent(p) > ArableRent(p) ? D.SettlementConvertMax * arable : 0;

    /// <summary>
    /// Grazing against 1337 (pastoral on; settlement's step 2): the herd against the start's, over the grass against
    /// the start's. Below settlement_ungrazed the grass goes to scrub.
    /// </summary>
    internal double HerdGrazing(int p, double pasture)
    {
        if (!ProductionBuffersOn) return double.NaN;
        EnsureHerd();
        double h0 = Prod.Herd0[p], pa0 = Sett.Pasture0[p];
        if (h0 <= 1e-9 || pasture <= 1e-9 || pa0 <= 1e-9) return 1;
        return Prod.Herd[p] / h0 * (pa0 / pasture);
    }
}

/// <summary>
/// A record of harvests and sowings for the production statistics (ProductionCollector): not state, set
/// <see cref="Simulation.ProdLog"/> to collect. Per province and year: the harvest's yield, the carry-over at it, the
/// crop and its seed, the herd; at sowing, seed from the households' own grain and advanced.
/// </summary>
public sealed class ProductionLog
{
    public sealed class Harvest
    {
        public int Province, Year;
        public double Yield, Need, CarryOver, Gross, SeedKept, Normal, Herd, HerdNormal, Killed, Born, Own, Advanced;
        public string System = "";
    }

    public readonly List<Harvest> Harvests = new();
    readonly Dictionary<(int, int), Harvest> byKey = new();

    Harvest At(int p, int year)
    {
        if (!byKey.TryGetValue((p, year), out var h)) { h = new Harvest { Province = p, Year = year }; byKey[(p, year)] = h; Harvests.Add(h); }
        return h;
    }

    internal void Crop(int p, int year, string system, double yield, double need, double carry, double gross, double seed, double normal)
    {
        var h = At(p, year);
        h.System = system; h.Yield = yield; h.Need = need; h.CarryOver = carry; h.Gross = gross; h.SeedKept = seed; h.Normal = normal;
    }

    internal void Herd(int p, int year, double normal, double herd, double killed, double born)
    {
        var h = At(p, year);
        h.HerdNormal = normal; h.Herd = herd; h.Killed = killed; h.Born = born;
    }

    internal void Sow(int p, int year, double own, double advanced)
    {
        var h = At(p, year);
        h.Own += own; h.Advanced += advanced;
    }
}
