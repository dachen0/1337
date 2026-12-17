using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Production stage P1c (docs/design/production.md §14 P1c; research P§1.13): crops held by peoples. A province's farming
/// systems are those its climate and land allow among what its people hold (common/crops: the staples, the plough, the
/// early-ripening rice, the grazing beasts); what is held in 1337 comes from the world's crops records (the gazetteers);
/// crops pass between peoples by contact where the system they open out-yields what is grown, slowly. A people that holds
/// no crop its land allows forages its land (the forage system), and every coast is fished (the fish system): both by
/// the crop jobs' hands, in proportion to what each gives at custom (hands by what a day returns is the next stage).
/// </summary>
public sealed partial class Simulation
{
    /// <summary>Observer for tests and the CLI: a province came to hold a crop (province, crop index, year).</summary>
    public Action<int, int, int>? CropTakenUp;

    ulong[] cropsFill = Array.Empty<ulong>();

    /// <summary>
    /// What the province's people held in 1337: its crops record's (CropDefs.cs); a province the world's records leave out
    /// takes what its land neighbours' records give (any of them); a world without records holds production_crops_default.
    /// No crops defined: everything (no condition).
    /// </summary>
    public ulong CropsAtStart(int p)
    {
        if (Data.CropDefs.Count == 0) return ulong.MaxValue;
        if (!Data.CropsFromWorld) return Data.CropsDefaultMask;
        if (Data.CropsHeld1337.TryGetValue(p, out var m)) return m;
        if (cropsFill.Length != Map.Count)
        {
            var f = new ulong[Map.Count];
            for (int q = 0; q < f.Length; q++)
            {
                if (Map.Provinces[q].Sea || Data.CropsHeld1337.ContainsKey(q)) continue;
                foreach (int r in Map.Provinces[q].Neighbors)
                    if (Data.CropsHeld1337.TryGetValue(r, out var x)) f[q] |= x;
            }
            cropsFill = f;
        }
        return cropsFill[p];
    }

    /// <summary>What the province's people hold now: the crops whose share of its farms is production_crop_held or more (production on), else 1337's.</summary>
    public ulong HeldMask(int p)
    {
        if (State.Production is not { } pr || pr.CropShare.Length == 0 || Data.CropDefs.Count == 0) return CropsAtStart(p);
        if (!ReferenceEquals(heldFor, pr.CropShare))
        {
            int n = Map.Count, nc = Math.Min(64, Data.CropDefs.Count);
            var cache = new ulong[n];
            double t = D.ProductionCropHeld;
            for (int q = 0; q < n; q++)
            {
                ulong m = 0;
                for (int c = 0; c < nc; c++)
                    if (pr.CropShare[q * nc + c] >= t) m |= 1UL << c;
                cache[q] = m;
            }
            heldCache = cache;
            heldFor = pr.CropShare;
        }
        return heldCache[p];
    }

    double[]? heldFor;                 // the shares the cache was made from (a new array every year)
    ulong[] heldCache = Array.Empty<ulong>();

    /// <summary>Sets a province's share of a crop (tests, the console) and assigns its systems again.</summary>
    internal void SetCropShare(int p, int crop, double share)
    {
        EnsureCropShares();
        int nc = Math.Min(64, Data.CropDefs.Count);
        var sh = (double[])Prod.CropShare.Clone();
        sh[p * nc + crop] = share;
        Prod.CropShare = sh;
        EnsureFarming();
        AssignFarming(p);
        prodStamp++;
    }

    /// <summary>Does the province's people hold the crop (by id)?</summary>
    public bool HoldsCrop(int p, string id)
    {
        int c = Data.CropDefs.IndexOf(id);
        return c < 0 ? Data.CropDefs.Count == 0 : c < 64 && (HeldMask(p) & (1UL << c)) != 0;
    }

    /// <summary>Does the province hold grazing beasts (common/crops kind "beasts")? None defined: yes.</summary>
    internal bool HoldsBeasts(int p)
    {
        if (beastsMask == ulong.MaxValue)
        {
            ulong m = 0;
            foreach (var c in Data.CropDefs.All) if (c.Kind == "beasts" && c.Index < 64) m |= 1UL << c.Index;
            beastsMask = m;
        }
        return beastsMask == 0 || (HeldMask(p) & beastsMask) != 0;
    }

    ulong beastsMask = ulong.MaxValue;

    /// <summary>The shares at the start (a new game, or a game saved before P1c): 1 for what was held in 1337, else 0.</summary>
    void EnsureCropShares()
    {
        var pr = Prod;
        int n = Map.Count, nc = Math.Min(64, Data.CropDefs.Count);
        if (nc == 0 || pr.CropShare.Length == n * nc) return;
        var sh = new double[n * nc];
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            ulong m = CropsAtStart(p);
            for (int c = 0; c < nc; c++) if ((m & (1UL << c)) != 0) sh[p * nc + c] = 1;
        }
        pr.CropShare = sh;
    }

    /// <summary>
    /// Crops pass between peoples (yearly, at settlement's month; production_crop_spread): for each crop a province lacks,
    /// its share of farms grows by rate × min(1, contact + share) × (1 − share) × min(1, gain), where contact is its land
    /// neighbours' mean share, the best share among the ports of its seas and the best in its realm (weighted), and gain
    /// is how much more a hectare of the system it would open yields than what the class grows now (no gain: not taken
    /// up). At production_crop_held it is held and the province's systems are assigned again. Beasts are taken up where
    /// there is grass to graze; what does not spread (the plough) stays where it was. Every province moves on last
    /// year's shares, so the order of provinces does not matter.
    /// </summary>
    internal void CropSpreadYear()
    {
        if (!ProductionCropsOn || !D.ProductionCropSpread || Data.CropDefs.Count == 0) return;
        EnsureCropShares();
        EnsureFarming();
        int n = Map.Count, nc = Math.Min(64, Data.CropDefs.Count), nCountries = State.Countries.Count;
        var sh = Prod.CropShare;
        var spreads = new bool[nc];
        bool any = false;
        for (int c = 0; c < nc; c++) { spreads[c] = Data.CropDefs[c].Spreads; any |= spreads[c]; }
        if (!any) return;
        // The best share by sea zone and by realm.
        var zoneBest = new Dictionary<int, double[]>();
        var realmBest = new double[Math.Max(1, nCountries) * nc];
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
            int owner = State.Provinces[p].Owner;
            var zones = CoastZones(p);
            for (int c = 0; c < nc; c++)
            {
                double v = sh[p * nc + c];
                if (v <= 0) continue;
                if (owner >= 0 && owner < nCountries) realmBest[owner * nc + c] = Math.Max(realmBest[owner * nc + c], v);
                foreach (int z in zones)
                {
                    if (!zoneBest.TryGetValue(z, out var zb)) zoneBest[z] = zb = new double[nc];
                    zb[c] = Math.Max(zb[c], v);
                }
            }
        }
        var next = (double[])sh.Clone();
        var changed = new List<int>();
        Span<int> w1 = stackalloc int[4];
        double rate = D.ProductionCropRate, heldAt = D.ProductionCropHeld;
        for (int p = 0; p < n; p++)
        {
            if (Map.Provinces[p].Sea || State.Provinces[p].Pops.Count == 0) continue;
            ulong held = HeldMask(p);
            int owner = State.Provinces[p].Owner;
            var nb = Map.Provinces[p].Neighbors;
            var zones = CoastZones(p);
            bool reassign = false;
            for (int c = 0; c < nc; c++)
            {
                double s0 = sh[p * nc + c];
                if (!spreads[c] || s0 >= 1) continue;
                double land = 0; int nl = 0;
                foreach (int q in nb)
                {
                    if (Map.Provinces[q].Sea) continue;
                    land += sh[q * nc + c]; nl++;
                }
                double contact = (nl > 0 ? land / nl : 0) * D.ProductionCropLand;
                double sea = 0;
                foreach (int z in zones) if (zoneBest.TryGetValue(z, out var zb)) sea = Math.Max(sea, zb[c]);
                contact += sea * D.ProductionCropSea;
                if (owner >= 0 && owner < nCountries) contact += realmBest[owner * nc + c] * D.ProductionCropRealm;
                if (contact + s0 <= 0) continue;
                double gain = s0 >= heldAt ? 1 : CropGain(p, c, held, w1);
                if (gain <= 0) continue;
                double s1 = Math.Min(1, s0 + rate * Math.Min(1, contact + s0) * (1 - s0) * Math.Min(1, gain));
                next[p * nc + c] = s1;
                if (s0 < heldAt && s1 >= heldAt) { reassign = true; CropTakenUp?.Invoke(p, c, Date.Year); }
            }
            if (reassign) changed.Add(p);
        }
        Prod.CropShare = next;
        foreach (int p in changed) AssignFarming(p);
        if (changed.Count > 0) prodStamp++;
    }

    /// <summary>
    /// What taking up a crop would gain here: the most, over the water classes the province farms, by which a hectare of
    /// the system the crop opens out-yields the class's system now (level × climate fit, less one); beasts: 1 where there
    /// is grass to graze. 0: it opens nothing better.
    /// </summary>
    double CropGain(int p, int c, ulong held, Span<int> w1)
    {
        var def = Data.CropDefs[c];
        if (def.Kind == "beasts") return Sett.Pasture[p] > 1e-9 ? 1 : 0;
        FirstSystems(p, held | (1UL << c), w1);
        double best = 0;
        for (int w = 0; w < 4; w++)
        {
            int cur = farmByWater![p * 4 + w];
            bool farmed = ClassArray(w) is { } a && a[p] > 1e-9;
            if (!farmed || w1[w] < 0 || w1[w] == cur) continue;
            var sys = Data.FarmingSystems[w1[w]];
            if (SystemHeld(sys, held) && FarmMatches(sys, p, held)) continue; // open already without it
            double now = cur >= 0 && Data.FarmingSystems[cur].Kind == "crop" ? NormalYield(p, cur) : 0;
            double then = NormalYield(p, w1[w]);
            double g = now > 1e-12 ? then / now - 1 : then > 0 ? 1 : 0;
            best = Math.Max(best, g);
        }
        return best;
    }

    // ------------------------------------------------------------------ the wild: foraging and fishing

    double[] coastKm = Array.Empty<double>();

    /// <summary>
    /// Km of the province's coast: its drawn border with the sea; for an island drawn larger than its true area (a carved
    /// island's disc), at most production_fish_shore times the circumference of a round island of that area.
    /// </summary>
    public double CoastKm(int p)
    {
        if (coastKm.Length != Map.Count)
        {
            var k = new double[Map.Count];
            var border = BorderKm();
            for (int q = 0; q < k.Length; q++)
            {
                if (Map.Provinces[q].Sea) continue;
                var nb = Map.Provinces[q].Neighbors;
                double km = 0;
                for (int i = 0; i < nb.Length && i < border[q].Length; i++) if (Map.Provinces[nb[i]].Sea) km += border[q][i];
                if (km > 0 && Map.TrueAreaKm2 != null && Map.TrueAreaKm2[q] > 0 && Map.TrueAreaKm2[q] < Map.Provinces[q].Area * Map.KmPerPixel * Map.KmPerPixel)
                    km = Math.Min(km, D.ProductionFishShore * 2 * Math.Sqrt(Math.PI * Map.TrueAreaKm2[q]));
                k[q] = km;
            }
            coastKm = k;
        }
        return coastKm[p];
    }

    /// <summary>Kha of the province's fishing ground: its coast × production_fish_belt_km (km² / 10), reef coasts weighted by production_fish_reef.</summary>
    public double FishGround(int p)
    {
        double km = CoastKm(p);
        if (km <= 0) return 0;
        double reef = Math.Abs(Latitude(p)) <= D.ProductionFishReefLat ? D.ProductionFishReef : 1;
        return km * D.ProductionFishBeltKm * 0.1 * reef;
    }

    /// <summary>
    /// Kha the province's people forage with the crop jobs' hands (and the herding jobs', which are crop jobs where no
    /// grazing beasts are held): a people without a crop its land allows, all its land but the grazed grass; none for
    /// herders, whose hands herd (<see cref="Herders"/>).
    /// </summary>
    public double ForageRange(int p)
    {
        if (!ProductionCropsOn || Map.Provinces[p].Sea || farmForage < 0 || HasCropClass(p)) return 0;
        bool beasts = HoldsBeasts(p);
        if (beasts && ProductionPastoralOn && GrassSystemOf(p) != null) return 0; // herders (Herders)
        return Math.Max(0, LandKha(p) - (beasts ? Sett.Pasture[p] : 0)); // without beasts the grass is hunted too
    }

    /// <summary>A people of herders (pastoral on): grazing beasts and grass to graze, and no crop its land allows; its crop jobs' hands herd the grass.</summary>
    internal bool Herders(int p) =>
        ProductionPastoralOn && !Map.Provinces[p].Sea && !HasCropClass(p) && HoldsBeasts(p) && GrassSystemOf(p) != null && Sett.Pasture[p] > 1e-12;

    /// <summary>Does the province farm any arable by a crop system (a class with land whose system is a crop's)?</summary>
    bool HasCropClass(int p)
    {
        EnsureFarming();
        for (int w = 0; w < 4; w++)
        {
            int s = farmByWater![p * 4 + w];
            if (s >= 0 && Data.FarmingSystems[s].Kind == "crop" && ClassArray(w) is { } a && a[p] > 1e-12) return true;
        }
        return false;
    }

    readonly List<CropClass> wildScratch = new();

    FarmingSystemDef? FishSystem => farmSorted.FirstOrDefault(s => s.Kind == "fish");

    /// <summary>The normal output of the wild the crop jobs' hands work (their range and the fishing ground): CropYear shares their days by it.</summary>
    double WildNorm(int p)
    {
        if (D.ProductionSettlementExtension) return 0;
        double range = ForageRange(p), ground = FishGround(p), v = 0;
        if (range > 1e-12) { var f = Data.FarmingSystems[farmForage]; v += range * f.Level * ClimateFit(p, f); }
        if (ground > 1e-12 && FishSystem is { } fs) v += ground * fs.Level * ClimateFit(p, fs);
        return v;
    }

    /// <summary>
    /// The wild's classes this year (or a normal one): the forage range and the fishing ground, each by its system on the
    /// crops' curve. The crop jobs' days go to them in proportion to their normal output against the crops'
    /// (<paramref name="cropNorm"/>, from CropYear): the seam of part 2, hands by what a day returns.
    /// </summary>
    internal List<CropClass> WildYear(int p, bool actual, double cropHands, double cropDays, double cropNorm, double tech, List<CropClass> into)
    {
        into.Clear();
        if (!ProductionCropsOn || Map.Provinces[p].Sea || D.ProductionSettlementExtension) return into;
        EnsureFarming();
        double range = ForageRange(p), ground = FishGround(p);
        var forage = farmForage >= 0 ? Data.FarmingSystems[farmForage] : null;
        var fish = FishSystem;
        double fn = forage != null && range > 1e-12 ? range * forage.Level * ClimateFit(p, forage) : 0;
        double sn = fish != null && ground > 1e-12 ? ground * fish.Level * ClimateFit(p, fish) : 0;
        if (fn + sn <= 0) return into;
        double total = cropNorm + fn + sn;
        double share = total > 1e-12 ? (fn + sn) / total : 0;
        double wildHands = cropHands * share, wildDays = cropDays * share;
        void Add(FarmingSystemDef sys, double area, double hands, double days, int water)
        {
            var c = new CropClass { Water = water, System = sys, Area = area, Worth = area, Sown = 1, Level = sys.Level, Technique = tech };
            c.Climate = ClimateFit(p, sys);
            c.Hands = hands;
            c.LabourDays = days;
            c.Weather = actual ? CropWeather(p, sys) : 1;
            EvaluateCrop(c);
            c.Seed = c.Feed = 0; c.SeedNeed = 0; c.Net = c.Gross;
            into.Add(c);
        }
        double fs = fn / (fn + sn);
        if (fn > 0) Add(forage!, range, wildHands * fs, wildDays * fs, -3);
        if (sn > 0) Add(fish!, ground, wildHands * (1 - fs), wildDays * (1 - fs), -4);
        return into;
    }

    /// <summary>The wild's food this year or in a normal one (thousands of rations).</summary>
    public double WildFood(int p, bool actual)
    {
        double f = 0;
        foreach (var c in WildClasses(p, actual)) f += c.Net;
        return f;
    }

    /// <summary>The wild's classes (a new list; see <see cref="WildYear"/>).</summary>
    public List<CropClass> WildClasses(int p, bool actual = false)
    {
        CropYear(p, actual, new List<CropClass>(4), out var hands, out var days, out var norm, out var tech);
        return WildYear(p, actual, hands, days, norm, tech, new List<CropClass>(2));
    }
}
