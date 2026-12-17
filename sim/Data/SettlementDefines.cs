namespace Sim.Data;

/// <summary>A terrain's land at the start, as shares of the province's area (settlement, docs/design/settlement.md §1).</summary>
public sealed class LandUseDef
{
    public double Arable, Pasture, Scrub, Wood, Waste;
    /// <summary>Share of the area that can be ploughed at all (the most arable the province can hold without works).</summary>
    public double Ploughable;
}

/// <summary>
/// Land and settlement (sim/Systems/Settlement.cs, docs/design/settlement.md). Values and sources:
/// data/common/defines/05_settlement.json, docs/research/land_and_settlement.md.
/// </summary>
public sealed partial class Defines
{
    /// <summary>Off: no land stocks; wages keep their own land in use (land_clearing) and food margin; saves as before.</summary>
    public bool SettlementEnabled = true;
    /// <summary>Land use at the start by terrain id (terrains not listed: all waste).</summary>
    public Dictionary<string, LandUseDef> SettlementLandUse = new();
    /// <summary>Month of the yearly step (after the harvest, when the next year's sowing is decided).</summary>
    public int SettlementMonth = 9;

    // --- Neglect (§3) ---
    /// <summary>Arable is held down to this many hands per holding against 1337 (longer fallows, doubled holdings).</summary>
    public double SettlementMinHands = 0.5;
    /// <summary>Share of the untenanted arable that goes to grass each year.</summary>
    public double SettlementNeglect = 0.4;
    /// <summary>Pasture grazed by fewer hands than this against 1337 is left ungrazed ...</summary>
    public double SettlementUngrazed = 0.3;
    /// <summary>... and that share of the ungrazed part becomes scrub each year.</summary>
    public double SettlementScrubbing = 0.0667;
    /// <summary>Share of the scrub above its 1337 extent that becomes wood each year.</summary>
    public double SettlementWooding = 0.025;

    // --- Holdings (§2) ---
    /// <summary>Hands a hectare of pasture needs against a hectare of arable: holdings in use = arable (by quality) + this × pasture.</summary>
    public double SettlementPastureHands = 0.2;
    /// <summary>Goods whose land work is pasture (design §2: livestock, wool and horses); the rest of the land's work is arable.</summary>
    public List<string> SettlementPastureGoods = new() { "livestock", "wool", "horses" };
    /// <summary>Quality of the last land ploughed: q = 1 − this × (arable / ploughable)².</summary>
    public double SettlementQualityFall = 0.5;

    // --- Choosing the use (§4) ---
    /// <summary>Holders' target arable: × (real wage / start)^this ...</summary>
    public double SettlementWageElasticity = -0.6;
    /// <summary>... × (food price / pastoral price)^this.</summary>
    public double SettlementPriceElasticity = 0.5;
    /// <summary>Guards on the product (Π): the target stays within these multiples of the 1337 arable.</summary>
    public double SettlementTargetMin = 0.5, SettlementTargetMax = 1.5;
    /// <summary>The market good whose price stands for the pastoral price (wool), against food.</summary>
    public string SettlementPastoralGood = "wool";
    /// <summary>Weight of this year's food price in the price the holders reckon with (the rest is last year's reckoning).</summary>
    public double SettlementPriceMemory = 0.3;
    /// <summary>Holders turn at most this share of the arable to grass a year, vacant holdings only.</summary>
    public double SettlementConvertMax = 0.03;
    /// <summary>Labour-days a hectare to bring back grass, scrub and wood to the plough.</summary>
    public double SettlementDaysGrass = 6, SettlementDaysScrub = 35, SettlementDaysWood = 110;
    /// <summary>Days a year the unemployed and (slack season) the underemployed give to clearing.</summary>
    public double SettlementIdleDays = 250, SettlementSlackDays = 60;
    /// <summary>A stage is cleared while this many years of the new land's yield pay its days at the day wage.</summary>
    public double SettlementPayoffYears = 10;
    /// <summary>At most this share of the province's area is cleared a year (faster needs settlers: v2).</summary>
    public double SettlementPaceMax = 0.01;

    // --- Food (the harvest seam) ---
    /// <summary>Food a head grown follows arable a head against 1337 with this elasticity (never below the normal ration).</summary>
    public double SettlementFoodElasticity = 0.6;
    /// <summary>Guard: at most this much above the normal ration.</summary>
    public double SettlementFoodMarginMax = 1.0;

    // --- Villages (§11) ---
    /// <summary>Thousand hectares of arable a village tills in 1337.</summary>
    public double SettlementVillageKha = 0.4;
    /// <summary>Villages grow as hands per holding fall: size × (hands per holding)^this.</summary>
    public double SettlementVillageSize = -0.25;
}

public sealed partial class GameData
{
    /// <summary>Settlement's defines (common/defines/05_settlement.json): land use by terrain and the rates.</summary>
    void ValidateSettlement(List<string> errors)
    {
        var d = Defines;
        void Need(bool ok, string what) { if (!ok) errors.Add("common/defines (settlement): " + what); }
        foreach (var (id, u) in d.SettlementLandUse)
        {
            if (Terrains.IndexOf(id) < 0) { errors.Add($"common/defines (settlement): settlement_land_use names unknown terrain '{id}'"); continue; }
            double[] v = { u.Arable, u.Pasture, u.Scrub, u.Wood, u.Waste, u.Ploughable };
            Need(v.All(x => x >= 0 && x <= 1 && double.IsFinite(x)), $"settlement_land_use '{id}': shares must be between 0 and 1");
            Need(Math.Abs(u.Arable + u.Pasture + u.Scrub + u.Wood + u.Waste - 1) < 1e-6, $"settlement_land_use '{id}': arable, pasture, scrub, wood and waste must sum to 1");
            Need(u.Ploughable >= u.Arable, $"settlement_land_use '{id}': ploughable must be at least arable");
        }
        Need(d.SettlementMonth is >= 1 and <= 12, "settlement_month must be 1 to 12");
        foreach (var g in d.SettlementPastureGoods) Need(Goods.IndexOf(g) >= 0, $"settlement_pasture_goods names unknown good '{g}'");
        Need(d.SettlementMinHands > 0 && d.SettlementUngrazed > 0, "settlement_min_hands and settlement_ungrazed must be above zero");
        foreach (var (name, v) in new[] { ("settlement_neglect", d.SettlementNeglect), ("settlement_scrubbing", d.SettlementScrubbing),
                     ("settlement_wooding", d.SettlementWooding), ("settlement_pasture_hands", d.SettlementPastureHands),
                     ("settlement_quality_fall", d.SettlementQualityFall), ("settlement_price_memory", d.SettlementPriceMemory),
                     ("settlement_convert_max", d.SettlementConvertMax), ("settlement_pace_max", d.SettlementPaceMax) })
            Need(v >= 0 && v <= 1, $"{name} must be between 0 and 1");
        Need(d.SettlementTargetMin > 0 && d.SettlementTargetMax >= d.SettlementTargetMin, "need 0 < settlement_target_min <= settlement_target_max");
        Need(d.SettlementDaysGrass > 0 && d.SettlementDaysScrub > 0 && d.SettlementDaysWood > 0, "clearing days must be above zero");
        Need(d.SettlementIdleDays >= 0 && d.SettlementSlackDays >= 0 && d.SettlementPayoffYears >= 0, "idle, slack days and pay-off years must be zero or more");
        Need(d.SettlementFoodElasticity >= 0 && d.SettlementFoodMarginMax >= 0, "settlement_food_elasticity and settlement_food_margin_max must be zero or more");
        Need(d.SettlementVillageKha > 0, "settlement_village_kha must be above zero");
    }
}
