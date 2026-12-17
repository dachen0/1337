using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Sim.Data;

/// <summary>
/// A kind of realm (common/realm_types): the starting values that make crowns differ (PLAN.md §5.1), e.g. a
/// fragmented realm of strong lords and a small domain, or a household realm whose grants return to the crown.
/// </summary>
public sealed class RealmTypeDef : Def
{
    public string Description = "";
    /// <summary>Share of the realm's people the crown keeps as its own domain at the start (grown from the capital).</summary>
    public double DomainShare = 0.15;
    /// <summary>Share of the rent of crown land that reaches the crown (-1: the rules' <c>domain_yield</c>).</summary>
    public double DomainYield = -1;
    /// <summary>Average number of provinces of a lordship at the start (sizes vary around it).</summary>
    public double ProvincesPerLord = 3;
    public int MaxLords = 40;
    /// <summary>Spread of lordship sizes: 0 all alike, 1 a few great magnates and many small lords.</summary>
    public double SizeSpread = 0.5;
    /// <summary>Share of a lord's take owed to the crown in peace, and at war (when the war rate applies).</summary>
    public double OwedShare = 0.10;
    public double WarOwedShare = 0.25;
    /// <summary>The war rate needs the lords' consent (an assembly); otherwise it applies whenever the realm is at war.</summary>
    public bool WarTaxConsent = true;
    /// <summary>Lordships pass to the holder's heir; if false, they return to the crown when the holder dies.</summary>
    public bool Hereditary = true;
    /// <summary>Days of unpaid service a lord owes with its levy (for the armies system).</summary>
    public int LevyServiceDays = 40;
    /// <summary>Loyalty every lord starts from in this kind of realm.</summary>
    public double BaseLoyalty = 10;
    /// <summary>Dues compliance of a lord with loyalty 0.</summary>
    public double BaseCompliance = 0.8;
    /// <summary>Privileges every lord holds at the start.</summary>
    public List<string> Privileges = new();
    /// <summary>Weight when realm types are drawn for countries.</summary>
    public double Weight = 1;
    /// <summary>Wages (Wages.cs): share of the land held in villeinage at the start.</summary>
    public double Serfdom = 0.4;
    /// <summary>Wages: lords may bind peasants to the soil where the crown's grip is weak.</summary>
    public bool BindPeasants;
}

/// <summary>A right a lord can hold (common/privileges). Granting one buys loyalty; revoking one costs more.</summary>
public sealed class PrivilegeDef : Def
{
    public string Description = "";
    /// <summary>Loyalty while the lord holds it.</summary>
    public double Loyalty = 5;
    /// <summary>Multiplier on the share of its take the lord owes the crown (0.5: half the dues).</summary>
    public double OwedFactor = 1;
    /// <summary>Added to the lord's dues compliance.</summary>
    public double Compliance;
    /// <summary>Added (as a share) to the lord's grip on its lands.</summary>
    public double Grip;
    /// <summary>Added (as a share) to what the lord spends on its retinue.</summary>
    public double Retinue;
    /// <summary>Lets the lord build buildings that raise the fort level (castles).</summary>
    public bool Castles;
}

/// <summary>
/// Rules of the realm layer (common/realm/*.json, merged by top-level key like defines). Defaults equal the base
/// game's file. Sources for the numbers are in that file and in docs/design/realm.md.
/// </summary>
public sealed class RealmRules
{
    // ---------------------------------------------------------------- grip
    /// <summary>Grip from distance: 1 / (1 + (days / half_days)^exponent), days by messenger from the nearest seat.</summary>
    public double GripHalfDays = 10;
    public double GripExponent = 2;
    /// <summary>Messenger days per day of army march (armies 19 km a day, messengers 35 km a day).</summary>
    public double GripSpeedFactor = 0.54;
    /// <summary>Multiplier on days at sea, and days lost embarking (land to sea).</summary>
    public double GripSeaFactor = 1.0;
    public double GripEmbarkDays = 2;
    /// <summary>The search stops here; places further away get the grip of this distance.</summary>
    public double GripMaxDays = 60;
    /// <summary>Grip added by buildings in the province (castles), as a share.</summary>
    public Dictionary<string, double> GripBuildings = new();
    /// <summary>Grip change when all the people are of another culture / religion than the holder (scaled by their share).</summary>
    public double GripForeignCulture = -0.2;
    public double GripForeignReligion = -0.2;
    /// <summary>Grip change while the province is besieged.</summary>
    public double GripSiege = -0.5;
    /// <summary>Crown grip per point of the ruler's (or regent's) governance above or below the mean.</summary>
    public double GripGovernancePerPoint = 0.02;
    /// <summary>Building that makes a province a crown seat (a royal castle).</summary>
    public string RoyalCastle = "royal_castle";
    /// <summary>A royal castle must be at least this many days from the crown's other seats.</summary>
    public double RoyalCastleMinDays = 6;

    // ---------------------------------------------------------------- setup
    /// <summary>Realms with fewer provinces than this have no lords.</summary>
    public int MinProvincesForLords = 3;
    /// <summary>Share of countries that take the realm type of their culture (the rest are drawn by weight).</summary>
    public double RegionalTypeShare = 0.7;

    // ---------------------------------------------------------------- lords' money
    /// <summary>Share of a lord's income its household, fees and hospitality consume each month.</summary>
    public double HouseholdShare = 0.6;
    /// <summary>Share of income spent on keeping a retinue, and what a retinue man costs a month (£1 = 1/35 gold).</summary>
    public double RetinueShare = 0.15;
    public double RetinueCostPerMan = 0.03;
    /// <summary>Share of the gap to the target retinue closed each month.</summary>
    public double RetinueGrowth = 0.1;
    /// <summary>Months of income a lord keeps in reserve before building (more at war).</summary>
    public double ReserveMonths = 12;
    public double ReserveMonthsWar = 24;
    /// <summary>Lords build only what pays for itself (in their own take) within this many years.</summary>
    public double BuildPaybackYears = 25;

    // ---------------------------------------------------------------- loyalty (points, -100..100)
    public double LoyaltyStatecraftPerPoint = 2;
    /// <summary>Loyalty from the way the ruler came to the throne (reign "how"), for the first years of the reign.</summary>
    public Dictionary<string, double> Legitimacy = new();
    public double LegitimacyYears = 10;
    public double LoyaltyRegency = -10;
    /// <summary>Loyalty from the ruler's traits (by trait id).</summary>
    public Dictionary<string, double> RulerTraits = new();
    /// <summary>Loyalty per unit of personality match between lord and ruler (ambition, greed, honour, piety).</summary>
    public double PersonalityMatch = 8;
    /// <summary>Loyalty per unit of the lord's ambition (negative: ambitious lords want more).</summary>
    public double LordAmbition = -10;
    /// <summary>Loyalty per doubling of the crown's strength over the lord's, capped.</summary>
    public double StrengthPerDoubling = 3;
    /// <summary>Ratio of crown to lord strength at which the term is zero.</summary>
    public double StrengthReference = 12;
    public double StrengthCap = 15;
    public double SameCulture = 5, OtherCulture = -10, OtherReligion = -20;
    /// <summary>Loyalty per day of travel from the capital to the seat, capped.</summary>
    public double DistancePerDay = -0.4;
    public double DistanceCap = -15;
    public double KinOfRuler = 12;
    public double MarriedToRulingHouse = 6;
    public double HeadAbroad = -25;
    public double HeadMinor = -5;
    /// <summary>Memories halve in this many years.</summary>
    public double MemoryHalfLifeYears = 8;
    /// <summary>Loyalty lost each month the crown leaves the lord's lands occupied in a war, up to the cap.</summary>
    public double AbandonedPerMonth = -3;
    public double AbandonedCap = -30;

    // ---------------------------------------------------------------- dues compliance
    public double CompliancePerLoyalty = 0.004;
    /// <summary>Share of the gap to the target compliance closed each month (compliance is steady).</summary>
    public double ComplianceDrift = 0.08;
    /// <summary>Weighted mean loyalty of the lords needed to consent to the war rate.</summary>
    public double ConsentLoyalty = 5;

    // ---------------------------------------------------------------- defection and revolt
    /// <summary>A lord whose lands are mostly occupied may defect below this loyalty; monthly chance per point below.</summary>
    public double DefectLoyalty = 0;
    public double DefectChancePerPoint = 0.01;
    public double DefectMaxChance = 0.4;
    /// <summary>Lords below this loyalty may revolt, joined by lords below <see cref="LikeMindedLoyalty"/>.</summary>
    public double RevoltLoyalty = -15;
    public double LikeMindedLoyalty = -5;
    /// <summary>Lords from this loyalty stand by the crown against a revolt (those between sit it out).</summary>
    public double LoyalLoyalty = 10;
    /// <summary>The rebels' strength must reach this share of the loyalists' (the crown's own and loyal lords').</summary>
    public double RevoltPowerRatio = 0.4;
    /// <summary>A rebel at peace that was at least this far ahead in the war (and lost no land) is independent; otherwise it submits on terms.</summary>
    public double RevoltIndependenceScore = 45;
    /// <summary>
    /// A rising can leave the realm only from its edge: its seat must lie at least this many messenger days from the
    /// crown's nearest seat (half as many where the rebels' culture is not the crown's). Nearer, a rising that wins
    /// has beaten its king, not left him: it takes terms.
    /// </summary>
    public double RevoltIndependenceDays = 14;
    /// <summary>...and it must hold less than this share of the realm's land: a rising of most of the realm is the realm.</summary>
    public double RevoltIndependenceMaxShare = 0.4;
    /// <summary>A rising whose host is gone collapses once the crown is this far ahead in war score (or at once if its seat falls).</summary>
    public double RevoltCollapseScore = 20;
    /// <summary>Years after which a rising ends as its war stands (independence, terms or attainder).</summary>
    public double RevoltMaxYears = 3;
    /// <summary>War score a rising needs at its end to win terms; below it the house is attainted.</summary>
    public double RevoltTermsScore = 25;
    /// <summary>Loyalty every lord remembers at the start ("Swore fealty to the crown"), fading like any memory.</summary>
    public double StartFealty = 8;
    /// <summary>Days a lord's loyalty must stay below revolt_loyalty before it may rise.</summary>
    public int RevoltGrievanceDays = 365;
    /// <summary>Loyalty each lord remembers when the crown keeps fallen lands while its domain is beyond the realm's custom.</summary>
    public double KeptLandsMemory = -3;
    /// <summary>Loyalty a house that submitted on terms remembers (it won something, and lost the fight).</summary>
    public double RevoltTerms = 10;
    /// <summary>Monthly chance of rising, per point of loyalty below the threshold, and its cap.</summary>
    public double RevoltChancePerPoint = 0.008;
    public double RevoltMaxChance = 0.15;
    /// <summary>Share of a levy pool that turns out for a revolt or for the crown.</summary>
    public double LevyTurnout = 0.5;
    /// <summary>Weight of the crown's armies in the field against levies when comparing strength.</summary>
    public double ArmyWeight = 0.1;

    // ---------------------------------------------------------------- crown actions
    /// <summary>Loyalty for a granted province, per province-share of the lord's existing lands (more for small lords), capped.</summary>
    public double GrantLoyalty = 15;
    public double GrantLoyaltyCap = 25;
    /// <summary>Loyalty a gift buys per month of the lord's income, capped.</summary>
    public double GiftLoyaltyPerMonth = 1.5;
    public double GiftLoyaltyCap = 20;
    /// <summary>Gratitude for a granted privilege: this times the privilege's own loyalty, as a memory.</summary>
    public double PrivilegeGrantMemory = 1.0;
    /// <summary>A revoked privilege leaves a grievance of this times its loyalty.</summary>
    public double PrivilegeRevokeMemory = -2.0;
    /// <summary>Grievance of every lord when the crown confiscates without cause, and with cause.</summary>
    public double ConfiscateWithoutCause = -15;
    public double ConfiscateWithCause = -3;
    /// <summary>Below this compliance a lord gives the crown cause to confiscate (withholding its dues).</summary>
    public double CauseCompliance = 0.5;
    /// <summary>Loyalty of the other lords when a revolt is crushed (they have seen the crown's strength).</summary>
    public double RevoltCrushed = 8;
    /// <summary>Loyalty of a lord who has just come over (defected) to a new liege.</summary>
    public double NewLiege = 20;
    /// <summary>The crown's AI grants domain provinces whose grip is below this.</summary>
    public double AiGrantGrip = 0.3;
    /// <summary>Monthly chance that an AI crown grants such a province.</summary>
    public double AiGrantChance = 0.03;
    /// <summary>
    /// AI crowns grant domain land when the domain holds more than this times the realm type's domain share of the
    /// people (grasping or ambitious rulers keep more, open-handed ones less), with a monthly chance.
    /// </summary>
    public double AiDomainKeep = 1.05, AiDomainKeepGrasping = 1.2, AiDomainKeepGenerous = 1.0;
    public double AiRegrantChance = 0.3;
    /// <summary>AI crowns soothe lords whose loyalty is below revolt_loyalty plus this margin...</summary>
    public double AiSootheMargin = 10;
    /// <summary>...with a gift at most every this many years, and a privilege at most every this many.</summary>
    public double AiGiftYears = 5, AiPrivilegeYears = 15;
    /// <summary>Share of the rents of its own land that reaches the crown (bailiffs and sheriffs farm them).</summary>
    public double DomainYield = 0.12;
    /// <summary>Loyalty lost each month the crown collects the war rate of dues, up to the cap (one memory per war).</summary>
    public double WarDuesPerMonth = -1, WarDuesCap = -10;
    /// <summary>In realms whose grants are not hereditary, chance the crown's AI re-grants returned land to the heir.</summary>
    public double AiRegrantHeir = 0.7;

    [JsonIgnore] public HashSet<string> GripBuildingIds = new();
}

/// <summary>Loading and validation of the realm layer's content.</summary>
public static class RealmData
{
    public static RealmRules LoadRules(IDataSource src, List<string> errors)
    {
        var merged = new JsonObject();
        foreach (var file in src.List("common/realm", ".json"))
        {
            try
            {
                if (JsonNode.Parse(src.ReadText(file), documentOptions: Json.Doc) is not JsonObject obj)
                {
                    errors.Add($"{src.Origin(file)}: expected a JSON object");
                    continue;
                }
                foreach (var kv in obj) merged[kv.Key] = kv.Value?.DeepClone();
            }
            catch (JsonException e) { errors.Add($"{src.Origin(file)}: {e.Message}"); }
        }
        try { return merged.Deserialize<RealmRules>(Json.Data) ?? new RealmRules(); }
        catch (JsonException e) { errors.Add($"common/realm: {e.Message}"); return new RealmRules(); }
    }

    public static void Validate(GameData g, List<string> errors)
    {
        var r = g.Realm;
        const string rules = "common/realm";
        void Share(string what, double v)
        {
            if (!(v >= 0 && v <= 1)) errors.Add($"{what}: must be between 0 and 1 (got {v})");
        }
        void Positive(string what, double v)
        {
            if (!(v > 0) || !double.IsFinite(v)) errors.Add($"{what}: must be more than 0 (got {v})");
        }
        if (g.RealmTypes.Count == 0) errors.Add("common/realm_types: at least one realm type is required");
        double weights = 0;
        foreach (var t in g.RealmTypes.All)
        {
            string who = $"realm type '{t.Id}'";
            Share($"{who} domain_share", t.DomainShare);
            Share($"{who} owed_share", t.OwedShare);
            Share($"{who} war_owed_share", t.WarOwedShare);
            Share($"{who} base_compliance", t.BaseCompliance);
            Share($"{who} size_spread", t.SizeSpread);
            if (t.ProvincesPerLord < 1) errors.Add($"{who}: provinces_per_lord must be at least 1");
            if (t.MaxLords < 0) errors.Add($"{who}: max_lords must not be negative");
            if (t.Weight < 0) errors.Add($"{who}: weight must not be negative");
            if (t.LevyServiceDays < 0) errors.Add($"{who}: levy_service_days must not be negative");
            weights += t.Weight;
            foreach (var p in t.Privileges)
                if (g.Privileges.IndexOf(p) < 0) errors.Add($"{who}: unknown privilege '{p}'. Known: {string.Join(", ", g.Privileges.All.Select(x => x.Id))}");
        }
        if (g.RealmTypes.Count > 0 && weights <= 0) errors.Add("common/realm_types: at least one realm type needs a positive weight");
        foreach (var p in g.Privileges.All)
        {
            string who = $"privilege '{p.Id}'";
            if (p.OwedFactor < 0) errors.Add($"{who}: owed_factor must not be negative");
            if (p.Retinue < -1) errors.Add($"{who}: retinue must be -1 or more");
        }
        Positive($"{rules}: grip_half_days", r.GripHalfDays);
        Positive($"{rules}: grip_exponent", r.GripExponent);
        Positive($"{rules}: grip_speed_factor", r.GripSpeedFactor);
        Positive($"{rules}: grip_sea_factor", r.GripSeaFactor);
        Positive($"{rules}: grip_max_days", r.GripMaxDays);
        if (r.GripEmbarkDays < 0) errors.Add($"{rules}: grip_embark_days must not be negative");
        foreach (var (id, v) in r.GripBuildings)
        {
            if (g.Buildings.IndexOf(id) < 0) errors.Add($"{rules}: grip_buildings: unknown building '{id}'");
            if (!double.IsFinite(v)) errors.Add($"{rules}: grip_buildings: '{id}' must be a number");
        }
        r.GripBuildingIds = new HashSet<string>(r.GripBuildings.Keys);
        if (g.Buildings.IndexOf(r.RoyalCastle) < 0) errors.Add($"{rules}: royal_castle: unknown building '{r.RoyalCastle}'");
        foreach (var t in r.RulerTraits.Keys)
            if (g.Traits.IndexOf(t) < 0) errors.Add($"{rules}: ruler_traits: unknown trait '{t}'");
        Share($"{rules}: regional_type_share", r.RegionalTypeShare);
        Share($"{rules}: household_share", r.HouseholdShare);
        Share($"{rules}: retinue_share", r.RetinueShare);
        Share($"{rules}: retinue_growth", r.RetinueGrowth);
        Share($"{rules}: compliance_drift", r.ComplianceDrift);
        Share($"{rules}: levy_turnout", r.LevyTurnout);
        Share($"{rules}: ai_regrant_heir", r.AiRegrantHeir);
        Share($"{rules}: ai_grant_chance", r.AiGrantChance);
        Share($"{rules}: ai_regrant_chance", r.AiRegrantChance);
        Share($"{rules}: domain_yield", r.DomainYield);
        Positive($"{rules}: strength_reference", r.StrengthReference);
        if (r.RoyalCastleMinDays < 0) errors.Add($"{rules}: royal_castle_min_days must not be negative");
        Share($"{rules}: defect_max_chance", r.DefectMaxChance);
        Share($"{rules}: revolt_max_chance", r.RevoltMaxChance);
        Share($"{rules}: cause_compliance", r.CauseCompliance);
        if (r.HouseholdShare + r.RetinueShare > 1) errors.Add($"{rules}: household_share + retinue_share must not exceed 1");
        Positive($"{rules}: retinue_cost_per_man", r.RetinueCostPerMan);
        Positive($"{rules}: memory_half_life_years", r.MemoryHalfLifeYears);
        Positive($"{rules}: build_payback_years", r.BuildPaybackYears);
        if (r.MinProvincesForLords < 2) errors.Add($"{rules}: min_provinces_for_lords must be at least 2 (the crown keeps its capital)");
        if (r.DefectChancePerPoint < 0 || r.RevoltChancePerPoint < 0) errors.Add($"{rules}: chances per point must not be negative");
    }
}
