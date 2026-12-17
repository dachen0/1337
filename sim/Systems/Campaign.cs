using Sim.State;

namespace Sim;

/// <summary>Men fed in a province per month (capacity) against the men standing there (load).</summary>
public readonly record struct SupplyInfo(double Capacity, double Load, double Local, double Convoy, double Sea, bool Friendly)
{
    /// <summary>Food that does not come off this province's land (convoys, ships, carried).</summary>
    public double Brought => Capacity - Local;
    /// <summary>Load over capacity; above 1 the armies here go hungry.</summary>
    public double Ratio => Load / Math.Max(1, Capacity);
    public double Excess => Math.Max(0, Ratio - 1);
}

/// <summary>Monthly loss rates of an army (shares of its men), by cause.</summary>
public readonly record struct AttritionRates(double Disease, double Exposure, double Hunger, double Desertion)
{
    public double Total => Disease + Exposure + Hunger + Desertion;
}

/// <summary>Session counters for headless calibration (not saved).</summary>
public sealed class CampaignStats
{
    public double AttritionDead, AttritionDeserted, BattleLosses, Plunder;
    public double Disease, Exposure, Hunger, Desertion;
}

/// <summary>
/// Campaigning (docs/design/campaigning.md): seasons, supply, attrition, devastation and raiding.
/// Every effect is a rate applied to the state each day; nothing is scripted.
/// </summary>
public sealed partial class Simulation
{
    public readonly CampaignStats CampaignStats = new();
    /// <summary>Bumped monthly when devastation has been updated (for map repaints).</summary>
    public int CampaignVersion;

    // ------------------------------------------------------------------ seasons

    // Climate comes from Geography.cs. With geo_campaign_climate (and a geography file) the tables below are filled
    // from the climate layer; otherwise from the map rows, as before (RowLatitude, RowColdness).
    double[] coldness = Array.Empty<double>();
    bool[] southern = Array.Empty<bool>();
    double[] terrSupply = Array.Empty<double>(), terrWinter = Array.Empty<double>(),
             terrDisease = Array.Empty<double>(), terrFrost = Array.Empty<double>();
    // Climate mode only, per province × month (Jan..Dec): winter severity with high ground, food in barns, food armies
    // find; and the deserts off the rivers, where the fields hold nothing in any season.
    double[] climWinter = Array.Empty<double>(), climStores = Array.Empty<double>(), climFood = Array.Empty<double>();
    bool[] barren = Array.Empty<bool>();

    void EnsureCampaignTables()
    {
        if (coldness.Length == Map.Count) return;
        bool climate = CampaignClimate;
        var cold = new double[Map.Count];
        var south = new bool[Map.Count];
        for (int p = 0; p < Map.Count; p++)
        {
            south[p] = (climate ? Latitude(p) : RowLatitude(p)) < 0;
            cold[p] = climate ? Coldness(p) : RowColdness(p);
        }
        int nt = Data.Terrains.Count;
        terrSupply = new double[nt]; terrWinter = new double[nt]; terrDisease = new double[nt]; terrFrost = new double[nt];
        var winterTable = climate ? D.GeoTerrainWinter : D.CampaignTerrainWinter;
        for (int t = 0; t < nt; t++)
        {
            string id = Data.Terrains[t].Id;
            terrSupply[t] = D.CampaignTerrainSupply.TryGetValue(id, out var v) ? v : 1;
            terrWinter[t] = winterTable.TryGetValue(id, out v) ? v : 0;
            terrDisease[t] = D.CampaignTerrainDisease.TryGetValue(id, out v) ? v : 0;
            terrFrost[t] = D.CampaignTerrainFrost.TryGetValue(id, out v) ? v : 0;
        }
        southern = south;
        if (climate)
        {
            climWinter = new double[Map.Count * 12];
            climStores = new double[Map.Count * 12];
            climFood = new double[Map.Count * 12];
            barren = new bool[Map.Count];
            for (int p = 0; p < Map.Count; p++)
            {
                double high = terrWinter[Map.Provinces[p].TerrainIndex];
                // The food table is written for a harvest in harvest_month: turn it to this province's harvest (without
                // geo_harvest_climate, half a year later south of the equator, as without the climate layer).
                int shift = HarvestClimate ? HarvestMonth(p) - D.HarvestMonth : south[p] ? 6 : 0;
                bool desert = barren[p] = ClimateOf(p) == "desert" && !Irrigated(p);
                for (int m = 0; m < 12; m++)
                {
                    climWinter[p * 12 + m] = WinterSeverity(p, m + 1, high);
                    double t = D.CampaignFoodByMonth.Length == 12 ? D.CampaignFoodByMonth[((m - shift) % 12 + 12) % 12] : 1;
                    double stores = Math.Max(0.15, 1 + (t - 1) * (0.5 + cold[p]));
                    climStores[p * 12 + m] = stores;
                    climFood[p * 12 + m] = desert ? D.GeoDesertForage : stores;
                }
            }
        }
        coldness = cold;
    }

    /// <summary>Index 0..11 into the month tables, shifted by half a year south of the equator.</summary>
    int SeasonMonth(int p, int day)
    {
        EnsureCampaignTables();
        int m = new Date(day).Month - 1;
        return southern[p] ? (m + 6) % 12 : m;
    }

    static double Table(double[] t, int m) => t.Length == 12 ? t[m] : 0;

    /// <summary>Food in barns and fields relative to an average month: high after the harvest, lowest in spring.</summary>
    public double SeasonFood(int p) => SeasonFood(p, State.Day);

    /// <summary>
    /// Food an army can buy or forage relative to an average month: high after the harvest, lowest before the next.
    /// With the climate layer the year turns on the province's own harvest month, swings more where winters are
    /// hard, and a desert without a river has nothing in its fields at any season (geo_desert_forage).
    /// </summary>
    public double SeasonFood(int p, int day)
    {
        EnsureCampaignTables();
        if (CampaignClimate) return climFood[p * 12 + new Date(day).Month - 1];
        double t = D.CampaignFoodByMonth.Length == 12 ? D.CampaignFoodByMonth[SeasonMonth(p, day)] : 1;
        return Math.Max(0.15, 1 + (t - 1) * (0.5 + coldness[p]));
    }

    /// <summary>Food in barns relative to an average month (fuller after the harvest): what a garrison lays in.</summary>
    public double SeasonStores(int p, int day)
    {
        EnsureCampaignTables();
        return CampaignClimate ? climStores[p * 12 + new Date(day).Month - 1] : SeasonFood(p, day);
    }

    /// <summary>Food in the leanest month (<paramref name="leanFood"/> is the lowest of campaign_food_by_month).</summary>
    double LeanFood(int p, double leanFood)
    {
        if (CampaignClimate && barren[p]) return D.GeoDesertForage;
        return Math.Max(0.15, 1 + (leanFood - 1) * (0.5 + coldness[p]));
    }

    /// <summary>
    /// 0..1: how hard winter is here now (snow, cold, wet, short days). From the month's temperature with the
    /// climate layer (long in the far north, none in the tropics), worse on high ground; else from the map row.
    /// </summary>
    public double SeasonWinter(int p)
    {
        EnsureCampaignTables();
        if (CampaignClimate) return ClimateOn ? ClimateSeasonWinter(p, terrWinter[Map.Provinces[p].TerrainIndex]) : climWinter[p * 12 + Date.Month - 1];
        double t = Table(D.CampaignWinterByMonth, SeasonMonth(p, State.Day));
        return Math.Clamp(t * (0.15 + 1.1 * coldness[p] + terrWinter[Map.Provinces[p].TerrainIndex]), 0, 1);
    }

    /// <summary>0..1.3: summer heat, which breeds camp disease; stronger where winters are mild.</summary>
    public double SeasonHeat(int p)
    {
        EnsureCampaignTables();
        return Table(D.CampaignHeatByMonth, SeasonMonth(p, State.Day)) * Math.Clamp(1.3 - coldness[p], 0.3, 1.3);
    }

    /// <summary>0..1: rain and mud on the roads.</summary>
    public double SeasonMud(int p) => Table(D.CampaignMudByMonth, SeasonMonth(p, State.Day));

    /// <summary>
    /// Multiplier on an army's daily march progress: mud and snow slow it, frost firms up marshes, raiders
    /// spread out to burn and loot. NeighborDays assume good summer roads (about 19 km a day).
    /// </summary>
    public double MarchSpeed(Army a, Breakdown? b = null)
    {
        EnsureCampaignTables();
        int p = a.Location;
        double w = SeasonWinter(p), mud = SeasonMud(p), frost = terrFrost[Map.Provinces[p].TerrainIndex];
        double mudLoss = D.CampaignMudSlow * mud * (1 - w);
        double snowLoss = D.CampaignSnowSlow * w;
        double frostGain = frost * w;
        double f = Math.Clamp(1 - mudLoss - snowLoss + frostGain, D.CampaignMinSpeed, 1.3);
        b?.Base("Good roads", 1);
        if (mudLoss > 0.005) b?.Pct("Mud", -mudLoss);
        if (snowLoss > 0.005) b?.Pct("Snow and cold", -snowLoss);
        if (frostGain > 0.005) b?.Pct("Frozen ground", frostGain);
        if (a.Stance == ArmyStance.Raid && !a.Retreating)
        {
            b?.Pct("Raiding", D.CampaignRaidSpeed - 1);
            f *= D.CampaignRaidSpeed;
        }
        return f;
    }

    /// <summary>March speed in km per day, for display.</summary>
    public double MarchKmPerDay(Army a) =>
        D.MovePixelsPerDay * D.CampaignKmPerPixel * MarchSpeed(a) / Math.Max(0.1, TerrainOf(a.Location).MovementCost);

    // ------------------------------------------------------------------ supply

    /// <summary>Own land under own control: food is bought, and carted in from neighbouring districts.</summary>
    public bool SuppliesAsFriend(int p, int country)
    {
        var ps = State.Provinces[p];
        return ps.Owner == country && ps.Controller == country;
    }

    /// <summary>Men standing in a province (all armies; enemies eat the same land).</summary>
    public double MenAt(int p)
    {
        double m = 0;
        foreach (var a in ArmiesAt(p)) if (!a.Removed) m += a.Men;
        return m;
    }

    /// <summary>Some sea zone next to the province has a port the country controls, so food can come by ship.</summary>
    public bool FriendlySea(int p, int country)
    {
        var pd = Map.Provinces[p];
        if (!pd.Coastal) return false;
        if (State.Provinces[p].Controller == country) return true;
        foreach (int s in pd.Neighbors)
        {
            if (!Map.Provinces[s].Sea) continue;
            foreach (int q in Map.Provinces[s].Neighbors)
                if (q != p && !Map.Provinces[q].Sea && State.Provinces[q].Controller == country) return true;
        }
        return false;
    }

    /// <summary>
    /// Men a province can feed per month for a country's armies, and the men eating there now
    /// (plus <paramref name="extraMen"/> for an army that is not there yet).
    /// </summary>
    public SupplyInfo Supply(int p, int country, double extraMen = 0, bool raiding = false, Breakdown? b = null)
    {
        EnsureCampaignTables();
        var ps = State.Provinces[p];
        bool friendly = SuppliesAsFriend(p, country);
        if (friendly && !AtWarAny(country))
        {
            // At peace the troops are billeted in towns and castles all over the realm and buy their food
            // there, so the whole realm's surplus feeds all of them; where the banner stands does not matter.
            EnsureRealmPool();
            double pool = realmCap[country], quartered = realmLoad[country] + extraMen;
            b?.Base("Bought across our realm (at peace, quartered)", pool);
            b?.Note($"{realmLoad[country]:N0} men are quartered in our land");
            return new SupplyInfo(pool, quartered, pool, 0, 0, true);
        }
        double food = SeasonFood(p);
        double terr = terrSupply[Map.Provinces[p].TerrainIndex];
        double dev = 1 - ps.Devastation * D.SupplyDevastationLoss;
        double pop = TotalPop(p) * 1000;
        double land, local;
        if (friendly)
        {
            land = pop * D.SupplyFriendlyPerHead * food * terr * dev;
            b?.Base($"Bought locally ({pop / 1000:F1}k people)", land);
        }
        else
        {
            land = pop * D.SupplyForagePerHead * food * terr * dev;
            if (raiding) land *= D.SupplyRaidForage;
            b?.Base($"Foraged ({pop / 1000:F1}k people)", land);
            if (raiding) b?.Note($"Raiding: everything is taken (×{D.SupplyRaidForage:F1})");
        }
        // Convoys from our own provinces next door: purveyance at home, a supply line across the border.
        double nb = 0;
        foreach (int n in Map.Provinces[p].Neighbors)
        {
            if (Map.Provinces[n].Sea || !SuppliesAsFriend(n, country)) continue;
            nb += TotalPop(n) * 1000 * D.SupplyNeighborPerHead * (1 - State.Provinces[n].Devastation * D.SupplyDevastationLoss);
        }
        nb *= SeasonStores(p, State.Day); // carted from barns: a desert's empty fields do not empty its neighbours'
        if (nb > 0) b?.Add("Carted from our neighbouring provinces", nb);
        if (friendly)
        {
            // At war the crown's purveyors buy and requisition across the realm for armies in its own land.
            EnsureRealmPool();
            double here = MenAt(p) + extraMen;
            double purvey = D.SupplyPurveyance * realmCap[country] * Math.Min(1, here / Math.Max(1, realmLoad[country] + extraMen));
            if (purvey > 0) b?.Add("Purveyance from across our realm", purvey);
            nb += purvey;
        }
        local = land;
        land += nb;
        b?.Note($"Season ×{food:F2}, terrain ×{terr:F2}" + (ps.Devastation > 0.005 ? $", devastation ×{dev:F2}" : ""));
        double sea = SeaSupplyRoute(p, country) ? D.SupplySeaMen * (1 - 0.6 * SeasonWinter(p)) : 0; // Sea.cs: a sea route no enemy commands
        if (sea > 0) b?.Add("By sea", sea);
        b?.Add("Carried and grazed", D.SupplyBaseMen);
        double cap = D.SupplyBaseMen + land + sea;
        return new SupplyInfo(cap, MenAt(p) + extraMen, local, nb, sea, friendly);
    }

    /// <summary>
    /// Men this province's own land feeds per month now, bought by its owner's troops or foraged by an
    /// enemy (no convoys, ships or pools). For maps and panels.
    /// </summary>
    public double LandSupply(int p, bool friendly)
    {
        EnsureCampaignTables();
        return TotalPop(p) * 1000 * (friendly ? D.SupplyFriendlyPerHead : D.SupplyForagePerHead) * SeasonFood(p)
               * terrSupply[Map.Provinces[p].TerrainIndex] * (1 - State.Provinces[p].Devastation * D.SupplyDevastationLoss);
    }

    /// <summary>
    /// Men the country's own land can feed through the lean months with its armies quartered across it
    /// (local purchases only: carting food around does not make more of it).
    /// </summary>
    public double RealmSupply(int country, bool lean = true)
    {
        EnsureCampaignTables();
        double leanFood = 1;
        foreach (double v in D.CampaignFoodByMonth) leanFood = Math.Min(leanFood, v);
        double men = 0;
        foreach (int p in ProvincesOf(country))
            if (SuppliesAsFriend(p, country)) men += RealmShare(p, lean ? LeanFood(p, leanFood) : SeasonFood(p));
        return men;
    }

    double RealmShare(int p, double food) =>
        TotalPop(p) * 1000 * D.SupplyFriendlyPerHead * food * terrSupply[Map.Provinces[p].TerrainIndex]
        * (1 - State.Provinces[p].Devastation * D.SupplyDevastationLoss);

    // Per-day pool of each country's own land and the men quartered on it. Rebuilt on the first use of a day,
    // which happens at the same point of the tick in a continued and a reloaded game, so it stays deterministic.
    double[] realmCap = Array.Empty<double>(), realmLoad = Array.Empty<double>(), realmShare = Array.Empty<double>();
    int realmDay = int.MinValue;

    void EnsureRealmPool()
    {
        if (realmDay == State.Day && realmCap.Length == State.Countries.Count) return;
        realmDay = State.Day;
        int n = State.Countries.Count;
        if (realmCap.Length != n) { realmCap = new double[n]; realmLoad = new double[n]; }
        Array.Clear(realmCap);
        Array.Clear(realmLoad);
        // Each province's share in parallel (it reads the province only), then summed by realm in province order, as the
        // one loop did (Parallelism.cs).
        EnsureCampaignTables();
        int np = State.Provinces.Length;
        if (realmShare.Length != np) realmShare = new double[np];
        var shares = realmShare;
        ParallelChunks(np, (lo, hi) =>
        {
            for (int p = lo; p < hi; p++)
            {
                var ps = State.Provinces[p];
                if (ps.Owner >= 0 && ps.Owner == ps.Controller) shares[p] = RealmShare(p, SeasonFood(p));
            }
        });
        for (int p = 0; p < np; p++)
        {
            var ps = State.Provinces[p];
            if (ps.Owner >= 0 && ps.Owner == ps.Controller) realmCap[ps.Owner] += shares[p];
        }
        foreach (var a in State.Armies)
            if (!a.Removed && a.Fleet == 0 && SuppliesAsFriend(a.Location, a.Owner)) realmLoad[a.Owner] += a.Men;
    }

    public SupplyInfo Supply(Army a, Breakdown? b = null)
    {
        bool here = false;
        foreach (var o in ArmiesAt(a.Location)) if (o == a) { here = true; break; }
        return Supply(a.Location, a.Owner, here ? 0 : a.Men, a.Stance == ArmyStance.Raid && !a.Retreating && IsHostileTo(a.Owner, a.Location), b);
    }

    /// <summary>The province belongs to, or is held by, an enemy of the country.</summary>
    public bool IsHostileTo(int country, int p)
    {
        var ps = State.Provinces[p];
        return AtWar(country, ps.Owner) || AtWar(country, ps.Controller);
    }

    // ------------------------------------------------------------------ attrition

    /// <summary>
    /// Monthly loss rates for an army where it stands: camp disease (size, heat, a fouled camp, sieges),
    /// winter exposure, hunger above the supply capacity, and desertion (more when unpaid or demoralised).
    /// In its own land an army is quartered and loses much less.
    /// </summary>
    public AttritionRates Attrition(Army a, Breakdown? b = null) => Attrition(a, Supply(a), b);

    AttritionRates Attrition(Army a, in SupplyInfo sup, Breakdown? b)
    {
        EnsureCampaignTables();
        int p = a.Location;
        var ps = State.Provinces[p];
        bool home = SuppliesAsFriend(p, a.Owner);
        bool siege = ps.SiegeBy == a.Owner && a.Path.Count == 0;
        int t = Map.Provinces[p].TerrainIndex;

        double size = Math.Pow(Math.Max(1, a.Men) / D.AttritionDiseaseRefMen, D.AttritionDiseaseSizeExp);
        double heat = SeasonHeat(p) * (1 + terrDisease[t]);
        // A camp fouls its ground over weeks; quartered at home the men are spread over towns and villages.
        double fouling = home && !siege ? 1 : 1 + Math.Min(D.AttritionCampFoulingMax, a.CampDays / Math.Max(1, D.AttritionCampFoulingDays));
        double disease = D.AttritionDisease * size * (1 + D.AttritionHeatDisease * heat) * fouling;
        if (siege) disease *= D.AttritionSiegeDisease;
        else if (home) disease *= D.AttritionHomeDisease;

        double winter = SeasonWinter(p);
        double exposure = D.AttritionExposure * winter;
        if (siege) exposure *= D.AttritionSiegeExposure;
        else if (home) exposure *= D.AttritionHomeExposure;

        double hunger = D.AttritionHunger * Math.Min(sup.Excess, D.AttritionHungerMaxExcess);

        double desertion = D.AttritionDesertion * (home ? D.AttritionHomeDesertion : 1);
        // Pay months in arrears (Finance): the base rate trebles, and men leave at a rate that grows with the months owed.
        bool unpaid = MonthsUnpaid(a) > D.UnpaidGraceMonths;
        if (unpaid) desertion *= D.AttritionDebtDesertion;
        double max = MaxMorale(a);
        double low = 1 - Math.Clamp(max > 0 ? a.Morale / max : 1, 0, 1);
        desertion *= 1 + D.AttritionLowMoraleDesertion * low;
        double unpaidDesertion = UnpaidDesertion(a);
        desertion += unpaidDesertion;

        if (b != null)
        {
            b.Add("Camp disease", disease * 100);
            b.Note($"    size ×{size:F2}, heat ×{1 + D.AttritionHeatDisease * heat:F2}, {a.CampDays} days in camp ×{fouling:F2}" +
                   (siege ? $", siege ×{D.AttritionSiegeDisease:F1}" : home ? $", quartered at home ×{D.AttritionHomeDisease:F2}" : ""));
            if (exposure > 0.00005) b.Add("Winter exposure", exposure * 100);
            if (hunger > 0.00005) b.Add($"Hunger ({sup.Load:N0} men, food for {sup.Capacity:N0})", hunger * 100);
            b.Add("Desertion", desertion * 100);
            if (unpaid || low > 0.05)
                b.Note("    " + string.Join(", ", new[] { unpaid ? $"unpaid ×{D.AttritionDebtDesertion:F0}" : "", low > 0.05 ? $"low morale ×{1 + D.AttritionLowMoraleDesertion * low:F2}" : "",
                    unpaidDesertion > 0 ? $"pay {MonthsUnpaid(a):F1} months behind +{unpaidDesertion * 100:F1}%" : "" }.Where(s => s != "")));
        }
        return new AttritionRates(disease, exposure, hunger, desertion);
    }

    // ------------------------------------------------------------------ devastation

    /// <summary>0..1: how much of a province's land has been stripped or burned. For the economy: output and satisfaction.</summary>
    public double Devastation(int p) => State.Provinces[p].Devastation;

    /// <summary>Multiplier the jobs economy should apply to a province's output (1 = untouched).</summary>
    public double DevastationOutputFactor(int p) => Math.Max(0, 1 - State.Provinces[p].Devastation * D.DevastationOutputLoss);

    /// <summary>Additive satisfaction-target change from devastation (negative).</summary>
    public double DevastationSatisfaction(int p) => State.Provinces[p].Devastation * D.DevastationSatisfaction;

    static void AddDevastation(ProvinceState ps, double amount)
    {
        if (amount <= 0) return;
        ps.Devastation = Math.Min(1, ps.Devastation + amount * (1 - ps.Devastation));
    }

    // ------------------------------------------------------------------ daily and monthly

    void DailyCampaign()
    {
        EnsureCampaignTables();
        var armies = State.Armies;
        for (int i = 0; i < armies.Count; i++)
        {
            var a = armies[i];
            if (a.Removed || a.Fleet > 0) continue; // aboard: shipboard sickness instead (SeaFleets.cs)
            a.CampDays = a.Path.Count == 0 ? a.CampDays + 1 : 0;
            var sup = Supply(a);
            ApplyAttrition(a, sup);
            Forage(a, sup);
            UnpaidPlunder(a); // Finance: men months unpaid abroad live off the land
        }
        if (Date.IsFirstOfMonth) MonthlyCampaign();
    }

    void ApplyAttrition(Army a, in SupplyInfo sup)
    {
        var r = Attrition(a, sup, null);
        double total = r.Total;
        if (total <= 0 || a.Men <= 0) return;
        double menBefore = a.Men;
        double scale = Math.Min(D.AttritionMax, total) / total;
        double lost = a.Men * total * scale / 30;
        double perRate = a.Men * scale / 30;
        double deserted = perRate * (r.Disease * D.DesertShareDisease + r.Exposure * D.DesertShareExposure
                                     + r.Hunger * D.DesertShareHunger + r.Desertion);
        a.Men -= lost;
        AddDeserters(a, deserted); // armies by source: a lord's deserters go home to it (Musters.cs)
        var st = CampaignStats;
        st.AttritionDead += lost - deserted;
        st.AttritionDeserted += deserted;
        st.Disease += perRate * r.Disease;
        st.Exposure += perRate * r.Exposure;
        st.Hunger += perRate * r.Hunger;
        st.Desertion += perRate * r.Desertion;
        if (r.Hunger > 0 && !InBattle(a))
            a.Morale = Math.Max(0, a.Morale - MaxMorale(a) * D.HungerMoraleDaily * Math.Min(2, r.Hunger / Math.Max(1e-9, D.AttritionHunger)));
        if (menBefore >= D.MinArmyMen && a.Men < D.MinArmyMen && IsPlayer(a.Owner))
        {
            Post(MessageKind.Bad, $"Our {a.Name} has melted away from hunger, disease and desertion in {ProvinceName(a.Location)}.", a.Owner);
            ChronicleTag("attrition", Importance.Notable, new[] { a.Location });
        }
    }

    /// <summary>Armies eat the land: hostile foraging and raids devastate it, and so do hungry armies at home.</summary>
    void Forage(Army a, in SupplyInfo sup)
    {
        int p = a.Location;
        var ps = State.Provinces[p];
        bool raiding = a.Stance == ArmyStance.Raid && !a.Retreating && IsHostileTo(a.Owner, p);
        double share = a.Men / Math.Max(1, sup.Load);
        if (sup.Friendly)
        {
            // Within capacity the army buys its food; beyond it, it requisitions.
            AddDevastation(ps, D.DevastationRequisition / 30 * Math.Min(2, sup.Excess) * share);
            return;
        }
        double fresh = Math.Max(1, TotalPop(p) * 1000 * D.SupplyForagePerHead * SeasonFood(p) * terrSupply[Map.Provinces[p].TerrainIndex]);
        double fromLand = Math.Max(0, a.Men - sup.Brought * share);
        double rate = D.DevastationForage * (ps.Controller == a.Owner ? D.DevastationOccupiedForage : 1);
        AddDevastation(ps, rate / 30 * Math.Min(3, fromLand / fresh));
        if (!raiding || ps.Owner < 0) return;
        double before = ps.Devastation;
        double strength = Math.Min(1.5, a.Men / Math.Max(1, TotalPop(p) * 1000 * D.DevastationRaidMenPerHead));
        AddDevastation(ps, D.DevastationRaid / 30 * strength);
        double plunder = (ps.Devastation - before) * TotalPop(p) * D.PlunderPerPop;
        TakePlunder(a, plunder); // armies by source: lords and companies keep their share (Musters.cs)
        CampaignStats.Plunder += plunder;
    }

    void MonthlyCampaign()
    {
        foreach (var ps in State.Provinces)
        {
            if (ps.Devastation <= 0) continue;
            ps.Devastation = Math.Max(0, ps.Devastation - ps.Devastation * D.DevastationRecovery - D.DevastationRecoveryFlat);
        }
        foreach (var c in State.Countries)
        {
            if (c.Stragglers <= 0) continue;
            double back = c.Stragglers < 1 ? c.Stragglers : c.Stragglers * D.StragglersReturnMonthly;
            c.Stragglers -= back;
            if (c.Alive) c.Manpower = Math.Min(c.MaxManpower, c.Manpower + back);
        }
        CampaignVersion++;
    }

    // ------------------------------------------------------------------ hooks called from Military.cs

    /// <summary>
    /// Called once a day for each siege that progresses. The besiegers strip the countryside; once the
    /// garrison's stores (laid in at the start, fuller after the harvest) run out, hunger speeds the surrender.
    /// Returns extra siege progress for today.
    /// </summary>
    internal double SiegeStarvation(int p)
    {
        var ps = State.Provinces[p];
        AddDevastation(ps, D.DevastationSiege / 30);
        // The sea (Sea.cs): a port supplied by ship does not starve; a convoy through a blockade refills its stores.
        if (SeaOn && SeaResupply(p)) return 0;
        double over = State.Day - Math.Max(ps.SiegeStartDay, SeaOn ? LastSeaRelief(p) : int.MinValue) - SiegeStoreDays(p);
        if (over <= 0) return 0;
        return D.SiegeStarvation * Math.Min(1, over / Math.Max(1, D.SiegeStarvationRampDays));
    }

    /// <summary>Days the garrison's food lasts from the start of the current siege.</summary>
    public double SiegeStoreDays(int p)
    {
        EnsureCampaignTables();
        var ps = State.Provinces[p];
        return (D.SiegeStoreDays + FortLevel(p) * D.SiegeStoreDaysPerFortLevel) * SeasonStores(p, ps.SiegeStartDay)
               * (1 - 0.3 * ps.Devastation);
    }

    /// <summary>Called for every day of battle with that day's casualties.</summary>
    void CampaignBattleRound(int p, double losses)
    {
        CampaignStats.BattleLosses += losses;
        AddDevastation(State.Provinces[p], D.DevastationBattleDaily);
    }

    // ------------------------------------------------------------------ commands

    CommandResult DoSetStance(SetStanceCmd c)
    {
        var a = FindArmy(c.ArmyId);
        if (a == null || a.Owner != c.Country) return CommandResult.Fail("Not your army");
        if (ArmyOrderRefused(a, "raid or hold back") is { } refused) return CommandResult.Fail(refused);
        if (!Enum.IsDefined(c.Stance)) return CommandResult.Fail("Unknown stance");
        if (a.Stance == c.Stance) return CommandResult.Done();
        a.Stance = c.Stance;
        ArmyVersion++;
        return CommandResult.Done(c.Stance == ArmyStance.Raid ? $"The {a.Name} will raid enemy land." : $"The {a.Name} stops raiding.");
    }

    CommandResult DoSplit(SplitArmyCmd c)
    {
        var a = FindArmy(c.ArmyId);
        if (a == null || a.Owner != c.Country) return CommandResult.Fail("Not your army");
        if (!IsCrownArmy(a)) return CommandResult.Fail(ArmyOrderRefused(a, "split") ?? $"{a.Name} stays together under its captain");
        if (a.Retreating) return CommandResult.Fail("The army is retreating");
        if (a.Fleet > 0) return CommandResult.Fail("The army is aboard a fleet: land it first");
        if (InBattle(a)) return CommandResult.Fail("The army is in battle");
        if (c.Regiments < 1 || c.Regiments >= a.Regiments) return CommandResult.Fail("Split off between 1 and all but one of the regiments");
        double men = a.Men * c.Regiments / a.Regiments;
        var b = CreateArmy(a.Owner, a.Location, c.Regiments, 1.0);
        b.Men = men;
        b.Morale = a.Morale;
        b.Stance = a.Stance;
        b.CampDays = a.CampDays;
        // Armies by source: the part split off keeps its source and pay (a household's establishment is shared).
        b.Source = a.Source;
        b.SourceId = a.SourceId;
        b.PayRate = a.PayRate;
        if (a.Establishment > 0) { b.Establishment = a.Establishment * c.Regiments / a.Regiments; a.Establishment -= b.Establishment; }
        a.Men -= men;
        a.Regiments -= c.Regiments;
        return CommandResult.Done($"Split the {b.Name} off the {a.Name}.");
    }
}
