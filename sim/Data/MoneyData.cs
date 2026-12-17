using System.Text.Json.Serialization;

namespace Sim.Data;

/// <summary>Defines of money and bullion (data/common/defines/05_money.json; docs/design/money.md).</summary>
public sealed partial class Defines
{
    /// <summary>Coin per market, a price level over the markets' relative prices, mines, the drain and the purse. Needs markets.</summary>
    public bool MoneyEnabled = true;
    /// <summary>Silver in one gold (kg): £35 of 1340 at 1.44 g a penny [calc; the penny's weight unverified].</summary>
    public double SilverKgPerGold = 11.2;
    /// <summary>Gold counts as this many times its weight in silver.</summary>
    public double GoldSilverRatio = 11;
    /// <summary>Months over which the price level closes the gap to coin against trade (ln P moves 1/this of the gap a month).</summary>
    public double MoneyLevelMonths = 12;
    public double MoneyLevelMin = 0.2;
    public double MoneyLevelMax = 8;
    /// <summary>Monetization μ = clamp(base + burghers × burgher share + serfdom × serfdom share, min, max).</summary>
    public double MonetizationBase = 0.35;
    public double MonetizationBurghers = 2.0;
    public double MonetizationSerfdom = -0.3;
    public double MonetizationMin = 0.15;
    public double MonetizationMax = 0.95;
    /// <summary>A market pays out at most this share of its coin a month beyond what it takes in; imports beyond it are cut.</summary>
    public double CoinPayShare = 0.05;
    /// <summary>Bullion carried between linked markets: the share of the gap beyond the threshold closed a month, and the threshold in log points (base and per day on the way).</summary>
    public double BullionCarryRate = 0.3, BullionCarryBase = 0.015, BullionCarryPerDay = 0.0005;
    /// <summary>At most this share of a market's coin carried out a month over all its links.</summary>
    public double BullionCarryCap = 0.2;
    /// <summary>Coin worn, lost and buried each year.</summary>
    public double CoinWear = 0.003;
    /// <summary>Of the silver struck, the mint holder's fee (the rest of the 5% charge is the mint's costs).</summary>
    public double MintFee = 0.02;
    /// <summary>Share of foreign coin arriving in a realm's markets that is reminted there.</summary>
    public double MintForeignShare = 0.2;
    /// <summary>The holder's share of the silver mined (the regale).</summary>
    public double MiningRegale = 0.1;
    /// <summary>Each debasement step within debase_repeat_years of another yields this factor less (those caught once keep their silver).</summary>
    public double DebaseRepeatFactor = 0.6;
    public double DebaseRepeatYears = 5;
    /// <summary>Of the silver a debasement takes, this share leaves in good coin for foreign markets over gresham_months.</summary>
    public double GreshamShare = 0.3;
    public int GreshamMonths = 12;
    /// <summary>The AI skips a debasement that yields less than this many months of its income.</summary>
    public double AiDebaseMinMonths = 2;
    /// <summary>Price level history kept per market and realm (years).</summary>
    public int MoneyHistoryYears = 40;
    /// <summary>A realm's prices (in its money) reaching each further multiple of this against 1337 are chronicled.</summary>
    public double MoneyChronicleStep = 1.5;
    /// <summary>A realm's mint counts as idle in a year it strikes under this share of its usual silver.</summary>
    public double MintIdleShare = 0.25;

    // --- Mines ---
    /// <summary>The building that works a known ore field (only where one is known).</summary>
    public string MineBuilding = "silver_mine";
    /// <summary>Mining depth at which each ore class can be worked: shallow, deep (drainage), copper (saiger), low-grade (amalgamation).</summary>
    public List<double> MineDepthNeeded = new() { 0, 0.35, 0.55, 0.75 };
    /// <summary>Mining depth until the know-how system supplies PracticeDepth(c, "mining").</summary>
    public double MiningDepthInterim = 0.4;
    /// <summary>Yearly chance a hidden field is found: base × prior × (1/P)² × (1 + depth) × (1 + effort × known fields in its market).</summary>
    public double ProspectBase = 0.01;
    public double ProspectEffort = 0.5;
    /// <summary>Fields rolled on a world that lists none of its own (the generated world).</summary>
    public OreGeneration OreGeneration = new();

    // --- The ledger (docs/design/money.md "The ledger") ---
    /// <summary>Every holder's coin by metal, moved only by transfers between named holders (needs money_enabled).</summary>
    public bool LedgerEnabled;
    /// <summary>A banking house holds as coin its lending capital (Finance's), at most this share of its market's coin.</summary>
    public double LenderCoinCap = 0.5;
    /// <summary>Gold's price in silver (the ratio) is kept within these bounds.</summary>
    public double GoldRatioMin = 4, GoldRatioMax = 20;
    /// <summary>The opening ratio and gold's share of coin by value where no region of <see cref="MetalRegions"/> applies.</summary>
    public MetalRegion MetalDefault = new() { Id = "default", Ratio = 11, GoldShare = 0.3 };
    /// <summary>Opening ratios and gold shares by region (worlds with coordinates): the first whose box holds the market town.</summary>
    public List<MetalRegion> MetalRegions = new();
}

/// <summary>A region's coin at the opening: gold's price in silver and gold's share of the coin by value, each marked verified or not.</summary>
public sealed class MetalRegion
{
    public string Id = "";
    public string Name = "";
    /// <summary>Latitude and longitude bounds [min, max] of the box (degrees).</summary>
    public List<double> Lat = new() { -90, 90 }, Lon = new() { -180, 180 };
    public double Ratio = 11;
    public string RatioStatus = "unverified";
    public double GoldShare = 0.3;
    public string GoldShareStatus = "unverified";
    /// <summary>Whether its markets used coin in 1337 (false: coinless, docs/design/money.md L9: they open with no coin,
    /// pay their dues in kind, settle their trade in goods and keep no price level of their own). Read with the ledger only.</summary>
    public bool CoinUse = true;
    /// <summary>Where coin is not used: the share of exchange paid in metal by weight (silver ingots, gold dust), which
    /// gives such a market a price level of its metal and lets trade carry metal to and from it (wealth W3,
    /// wealth_merchants; docs/design/wealth.md §9.4). 0: metal is no means of payment there, only a good.</summary>
    public double WeightMu;
    public string Source = "";
}

/// <summary>How ore fields are rolled for a world without a list of its own.</summary>
public sealed class OreGeneration
{
    /// <summary>Weight of a province by its trade good and its terrain (both multiply; 0 rules it out).</summary>
    public Dictionary<string, double> Goods = new();
    public Dictionary<string, double> Terrain = new();
    /// <summary>Fields known at the start, and hidden fields to be found.</summary>
    public int Known = 5;
    public int Hidden = 12;
    /// <summary>All known fields together yield this share of the world's starting coin a year at full manning.</summary>
    public double KnownOutputShare = 0.013;
    /// <summary>A hidden field's peak, as a share of the world's starting coin a year (min, max).</summary>
    public List<double> HiddenOutputShare = new() { 0.001, 0.004 };
    /// <summary>Years of peak output in each class: shallow, deep, copper, low-grade (min, max), and already taken out.</summary>
    public List<double> ShallowYears = new() { 15, 30 };
    public List<double> DeepYears = new() { 30, 60 };
    public List<double> CopperYears = new() { 40, 100 };
    public List<double> LowGradeYears = new() { 60, 150 };
    public List<double> ExtractedYears = new() { 0, 20 };
}

/// <summary>
/// An ore field of a world (common/ore_fields): where it is, its metal, and tonnes in four classes as ranges rolled per
/// seed. Worlds that list fields use them; others roll fields from defines' ore_generation.
/// </summary>
public sealed class OreFieldDef : Def
{
    /// <summary>The province by id, or by name in <see cref="Place"/> (unique on the map).</summary>
    public int Province = -1;
    public string? Place;
    /// <summary>"silver" or "gold" (counted as silver at gold_silver_ratio).</summary>
    public string Metal = "silver";
    /// <summary>Known and worked at the start; otherwise prospectors must find it (chance by prior).</summary>
    public bool Known = true;
    public double Prior = 1;
    /// <summary>Tonnes a year at full manning on fresh ore.</summary>
    public List<double> PeakT = new() { 1, 1 };
    /// <summary>Tonnes in the ground by class (min, max): shallow, deep, in copper ores, low-grade; and taken out before the start.</summary>
    public List<double> ShallowT = new() { 0, 0 };
    public List<double> DeepT = new() { 0, 0 };
    public List<double> CopperT = new() { 0, 0 };
    public List<double> LowGradeT = new() { 0, 0 };
    public List<double> ExtractedT = new() { 0, 0 };
    public string Source = "";
    [JsonIgnore] public int ResolvedProvince = -1;
}

/// <summary>
/// Bullion entering or leaving the map (common/bullion): the placeholder West (a source) and East (a sink). Gates are
/// the markets it passes through: listed places, or the markets nearest an edge of the map.
/// </summary>
public sealed class BullionNodeDef : Def
{
    public bool Sink;
    public string Metal = "silver";
    public bool Open = true;
    /// <summary>"east", "west", "steady".</summary>
    public string Model = "steady";
    /// <summary>Gates: places by name, or the <see cref="GateCount"/> market towns nearest the <see cref="Edge"/> ("east", "west"), ports only if asked.</summary>
    public List<string> Places = new();
    public string? Edge;
    public int GateCount = 3;
    /// <summary>Edge gates: the <see cref="GateCount"/> busiest market towns within this share of the map's width from the edge.</summary>
    public double EdgeBand = 0.15;
    public bool PortsOnly;
    /// <summary>"steady": tonnes of the metal a year.</summary>
    public double YearlyT;
    /// <summary>"east": the share of the West's income in silver spent on eastern goods, the share of that paid in bullion,
    /// the price elasticity of eastern goods, the East's coin as a multiple of the West's at the start, and the share of
    /// the silver piled up in the East absorbed each year.</summary>
    public double SpendShare = 0.002;
    public double BullionShare = 0.6;
    public double Elasticity = 1.5;
    public double EastCoinMultiple = 20;
    public double EastAbsorb = 0.02;
    /// <summary>"west": peak landings as a share of the world's starting coin a year; years to reach the peak; years of
    /// peak output in the ground; the share lost at sea.</summary>
    public double PeakShare = 0.06;
    public double RampYears = 50;
    public double ReserveYears = 100;
    public double LossShare = 0.03;
    public string Source = "";
    [JsonIgnore] public int[] GateProvinces = Array.Empty<int>();
}

/// <summary>Checks and resolves money content: ore fields and bullion nodes against the map, and the money defines.</summary>
public static class MoneyData
{
    public static void Validate(GameData g, List<string> errors)
    {
        var d = g.Defines;
        void Need(bool ok, string what) { if (!ok) errors.Add("common/defines: " + what); }
        Need(d.SilverKgPerGold > 0, "silver_kg_per_gold must be above zero");
        Need(d.GoldSilverRatio > 0, "gold_silver_ratio must be above zero");
        Need(d.MoneyLevelMonths >= 1, "money_level_months must be at least 1");
        Need(d.MoneyLevelMin > 0 && d.MoneyLevelMax > d.MoneyLevelMin, "need 0 < money_level_min < money_level_max");
        Need(d.MonetizationMin > 0 && d.MonetizationMax >= d.MonetizationMin && d.MonetizationMax <= 1, "need 0 < monetization_min <= monetization_max <= 1");
        Need(d.CoinPayShare > 0 && d.CoinPayShare <= 1, "coin_pay_share must be in (0, 1]");
        Need(d.BullionCarryCap > 0 && d.BullionCarryCap <= 0.5, "bullion_carry_cap must be in (0, 0.5]");
        Need(d.BullionCarryRate >= 0 && d.BullionCarryRate <= 1 && d.BullionCarryBase >= 0 && d.BullionCarryPerDay >= 0, "bullion_carry_rate must be in [0, 1], bullion_carry_base and _per_day at least 0");
        Need(d.CoinWear is >= 0 and < 1, "coin_wear must be in [0, 1)");
        Need(d.MineDepthNeeded.Count == 4, "mine_depth_needed needs four values (shallow, deep, copper, low-grade)");
        Need(d.DebaseRepeatFactor is > 0 and <= 1, "debase_repeat_factor must be in (0, 1]");
        Need(d.GreshamShare is >= 0 and <= 1, "gresham_share must be in [0, 1]");
        Need(d.MoneyHistoryYears >= 1, "money_history_years must be at least 1");
        Need(d.MoneyChronicleStep > 1, "money_chronicle_step must be above 1");
        Need(d.LenderCoinCap is >= 0 and <= 1, "lender_coin_cap must be in [0, 1]");
        Need(d.GoldRatioMin > 0 && d.GoldRatioMax > d.GoldRatioMin, "need 0 < gold_ratio_min < gold_ratio_max");
        WealthDefinesCheck.Validate(d, Need); // wealth W1's defines (WealthDefines.cs)
        foreach (var r in d.MetalRegions.Append(d.MetalDefault))
        {
            string who = $"metal region '{r.Id}'";
            Need(r.Ratio >= d.GoldRatioMin && r.Ratio <= d.GoldRatioMax, $"{who}: ratio must be within gold_ratio_min and gold_ratio_max");
            Need(r.GoldShare is >= 0 and < 1, $"{who}: gold_share must be in [0, 1)");
            Need(r.Lat.Count == 2 && r.Lon.Count == 2 && r.Lat[0] <= r.Lat[1] && r.Lon[0] <= r.Lon[1], $"{who}: lat and lon must be [min, max]");
            Need(r.RatioStatus is "verified" or "unverified" or "design" && r.GoldShareStatus is "verified" or "unverified" or "design",
                $"{who}: ratio_status and gold_share_status must be \"verified\", \"unverified\" or \"design\"");
        }
        var og = d.OreGeneration;
        foreach (var (name, l) in new[] { ("hidden_output_share", og.HiddenOutputShare), ("shallow_years", og.ShallowYears), ("deep_years", og.DeepYears),
                     ("copper_years", og.CopperYears), ("low_grade_years", og.LowGradeYears), ("extracted_years", og.ExtractedYears) })
            Need(l.Count == 2 && l[0] >= 0 && l[1] >= l[0], $"ore_generation {name} must be [min, max] with 0 <= min <= max");
        foreach (var k in og.Goods.Keys) if (g.Goods.IndexOf(k) < 0) errors.Add($"common/defines ore_generation: unknown goods '{k}'");
        foreach (var k in og.Terrain.Keys) if (g.Terrains.IndexOf(k) < 0) errors.Add($"common/defines ore_generation: unknown terrain '{k}'");
        if (d.MoneyEnabled && g.Buildings.IndexOf(d.MineBuilding) < 0) errors.Add($"common/defines: mine_building '{d.MineBuilding}' is not a building");

        // Places by name: unique land provinces.
        Dictionary<string, int>? byName = null;
        int Place(string who, string name)
        {
            if (byName == null)
            {
                byName = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var p in g.Map.Provinces)
                    if (!p.Sea) byName[p.Name] = byName.ContainsKey(p.Name) ? -2 : p.Id;
            }
            if (!byName.TryGetValue(name, out int id)) { errors.Add($"{who}: no land province named '{name}'"); return -1; }
            if (id == -2) { errors.Add($"{who}: more than one province is named '{name}'; give its id"); return -1; }
            return id;
        }
        static bool Range(List<double> l) => l.Count == 2 && l[0] >= 0 && l[1] >= l[0] && double.IsFinite(l[1]);

        foreach (var f in g.OreFields.All)
        {
            string who = $"ore field '{f.Id}'";
            f.ResolvedProvince = f.Place != null ? Place(who, f.Place) : f.Province;
            if (f.ResolvedProvince < 0 || f.ResolvedProvince >= g.Map.Count || g.Map.Provinces[f.ResolvedProvince].Sea)
            {
                if (f.Place == null) errors.Add($"{who}: province {f.Province} is not a land province (give \"province\" or \"place\")");
            }
            if (f.Metal is not ("silver" or "gold")) errors.Add($"{who}: metal must be \"silver\" or \"gold\"");
            foreach (var (name, l) in new[] { ("peak_t", f.PeakT), ("shallow_t", f.ShallowT), ("deep_t", f.DeepT), ("copper_t", f.CopperT),
                         ("low_grade_t", f.LowGradeT), ("extracted_t", f.ExtractedT) })
                if (!Range(l)) errors.Add($"{who}: {name} must be [min, max] with 0 <= min <= max");
            if (f.Prior < 0 || !double.IsFinite(f.Prior)) errors.Add($"{who}: prior must be zero or more");
        }
        WealthDefinesCheck.ResolveFirms(d, Place, Need); // wealth W3: the named firms' places
        foreach (var n in g.BullionNodes.All)
        {
            string who = $"bullion node '{n.Id}'";
            if (n.Metal is not ("silver" or "gold")) errors.Add($"{who}: metal must be \"silver\" or \"gold\"");
            if (n.Model is not ("east" or "west" or "steady")) errors.Add($"{who}: model must be \"east\", \"west\" or \"steady\"");
            if (n.Model == "east" && !n.Sink) errors.Add($"{who}: the \"east\" model is a sink");
            if (n.Model == "west" && n.Sink) errors.Add($"{who}: the \"west\" model is a source");
            if (n.Places.Count == 0 && n.Edge is not ("east" or "west")) errors.Add($"{who}: give places or an edge (\"east\" or \"west\")");
            if (n.GateCount < 1) errors.Add($"{who}: gate_count must be at least 1");
            if (n.EdgeBand <= 0 || n.EdgeBand > 1) errors.Add($"{who}: edge_band must be in (0, 1]");
            var ids = new List<int>();
            foreach (var pl in n.Places) { int p = Place(who, pl); if (p >= 0) ids.Add(p); }
            n.GateProvinces = ids.ToArray();
            foreach (var (name, v) in new[] { ("yearly_t", n.YearlyT), ("spend_share", n.SpendShare), ("bullion_share", n.BullionShare), ("elasticity", n.Elasticity),
                         ("east_coin_multiple", n.EastCoinMultiple), ("east_absorb", n.EastAbsorb), ("peak_share", n.PeakShare), ("ramp_years", n.RampYears),
                         ("reserve_years", n.ReserveYears), ("loss_share", n.LossShare) })
                if (v < 0 || !double.IsFinite(v)) errors.Add($"{who}: {name} must be zero or more");
            if (n.BullionShare > 1 || n.LossShare > 1) errors.Add($"{who}: bullion_share and loss_share must be at most 1");
        }
    }
}
