using System.Text.Json;
using System.Text.Json.Nodes;

namespace Sim.Data;

/// <summary>
/// Rules of the structures layer (common/structures/*.json, merged by top-level key like defines): the four pressures
/// and where they act, the war appetite and consent that replace national temperaments, personalness and the interim
/// institutions, leaders from movements (docs/design/structures.md). Defaults equal the base game's file, where every
/// number has its source.
/// </summary>
public sealed class StructuresRules
{
    // ---------------------------------------------------------------- pressures (§1)
    /// <summary>Share of the gap to this year's value each pressure closes on 1 January.</summary>
    public double Smoothing = 0.4;

    // Land, M (per province)
    public double WantWeight = 0.6;
    /// <summary>Welfare ratio (until wages: rations per head) at which want vanishes.</summary>
    public double WantRatio = 1.2;
    public double LandlessWeight = 0.4;
    public double DearthWeight = 0.3;
    /// <summary>Food price above normal (1) that counts as full dearth.</summary>
    public double DearthSpan = 2;
    public double FrustrationWeight = 0.8;
    public double BurdenWeight = 0.5;
    /// <summary>Rise of the holders' take (share of output) over its mean that counts as a full burden.</summary>
    public double BurdenSpan = 0.1;
    /// <summary>Years of the slow means (expected welfare, burden, a lord's income).</summary>
    public double MeanYears = 20;
    /// <summary>Years over which a lord's recent income is averaged (the squeeze compares it with the slow mean).</summary>
    public double RecentYears = 3;

    // Elite, E (per realm and lord)
    public double SqueezeWeight = 1.0;
    public double CrowdingWeight = 0.7;
    /// <summary>Aspirants per place above 1 that count as full crowding.</summary>
    public double CrowdingSpan = 2;
    /// <summary>Untracked gentry (the nobles class, in people) counted as one aspirant each this many.</summary>
    public double GentryPerAspirant = 50;
    /// <summary>Places a lordship gives untracked gentry (manors, stewardships, household posts), per lordship.</summary>
    public double GentryPlacesPerLord = 20;
    public double RivalryWeight = 0.5;
    /// <summary>Loyalty below which a lord counts as a rival of the crown (an active grievance).</summary>
    public double RivalryLoyalty = -15;

    // Fiscal, F (per realm)
    public double DebtWeight = 1.0;
    /// <summary>Years of ordinary revenue owed that count as full debt pressure.</summary>
    public double DebtSpan = 4;
    public double InterestWeight = 1.0;
    /// <summary>Interest as a share of ordinary revenue that counts as full pressure.</summary>
    public double InterestSpan = 0.5;
    public double DeficitWeight = 0.5;
    public double ErosionWeight = 0.5;
    public double ErosionYears = 30;

    // Trade, T (per market, then per realm by the value of its markets' trade)
    public double SlumpWeight = 1.0;
    public double SlumpYears = 10;
    public double TollsWeight = 0.6;
    public double TollsSpan = 0.1;
    public double WarTradeWeight = 1.0;
    public double ExactionsWeight = 0.6;

    // ---------------------------------------------------------------- where pressures act (§2)
    /// <summary>Loyalty: "Squeezed" per unit of a lord's squeeze.</summary>
    public double LoyaltySqueezed = -15;
    /// <summary>Loyalty: "No place for my sons" per unprovided adult son, down to the cap.</summary>
    public double LoyaltyUnprovidedSon = -3;
    public double LoyaltyUnprovidedCap = -12;
    /// <summary>Loyalty: "The king's favour has dried up" per unit of fiscal pressure.</summary>
    public double LoyaltyFavourDried = -7;
    /// <summary>War backing: "Plunder, ransom and pay" per unit of squeeze; "Lands for younger sons" per son, to the cap.</summary>
    public double BackingPlunder = 25;
    public double BackingYoungerSon = 4;
    public double BackingYoungerCap = 12;
    /// <summary>Willingness for peace: "The realm is tired" = this × the shortfall of support below a majority × 2.</summary>
    public double PeaceTired = 40;
    /// <summary>Months of war over which "The realm is tired" grows to its full weight.</summary>
    public double TiredMonths = 24;
    /// <summary>Loyalty memory of lords who opposed a war the crown declared anyway, at full opposition (stance −50).</summary>
    public double AgainstWillMemory = -6;
    /// <summary>Loyalty memory, once a year, of squeezed lords whose crown will not fight while they want war.</summary>
    public double WillNotFightMemory = -3;
    /// <summary>Share of the lords' weight that must want war, and years of peace, before "The king will not fight".</summary>
    public double WillNotFightShare = 0.6;
    public double WillNotFightYears = 3;

    // ---------------------------------------------------------------- the war appetite (§4, replaces Aggressiveness)
    /// <summary>Chance multiplier of a realm with no pressure at all (the monthly roll is ai_war_chance × appetite).</summary>
    public double AppetiteBase = 1.05;
    /// <summary>Per unit of elite pressure (squeezed, crowded, rival lords): "lords want land and plunder".</summary>
    public double AppetiteElite = 1.0;
    /// <summary>Per unit of mean land pressure (hungry people make soldiers and want land).</summary>
    public double AppetiteLand = 0.5;
    /// <summary>Per unit of fiscal pressure (a crown in debt cannot pay for a war).</summary>
    public double AppetiteFiscal = -0.6;
    /// <summary>Odds wanted before a war = 1 + ratio_fiscal·F − ratio_elite·E (bounded by ratio_min, ratio_max).</summary>
    public double RatioFiscal = 0.5, RatioElite = 1;
    /// <summary>Per unit of the lords' war party above one half (by weight): lords who want war press the crown.</summary>
    public double AppetiteWarParty = 0.6;
    /// <summary>Per unit of trade pressure from war (towns that lose trade to wars want peace).</summary>
    public double AppetiteTrade = -0.3;
    public double AppetiteMin = 0.25, AppetiteMax = 2.5;
    /// <summary>Power ratio needed = ai_war_ratio × clamp(1 + F − E, min, max).</summary>
    public double RatioMin = 0.6, RatioMax = 1.6;
    /// <summary>Appetite from which a realm makes wars without a claim (bare conquest), and enters offensive alliances.</summary>
    public double UnjustAppetite = 1.2;
    /// <summary>Weighted support among those who must agree that a war needs (informal consent: lords by weight).</summary>
    public double ConsentNeeded = 0.5;
    /// <summary>A crown whose own share of the realm's power is at least this may go to war against its lords' will.</summary>
    public double CrownAlone = 0.6;
    /// <summary>The crown's choice of target weighs its lords' stances by λ = 1 − its power share, times this.</summary>
    public double LordsPull = 1.0;
    /// <summary>A ruler's traits colour the crown's stance on war by up to this share (× personalness).</summary>
    public double TraitColour = 0.25;

    // ---------------------------------------------------------------- building (replaces Builder)
    /// <summary>The crown builds when a project's yearly return beats its marginal borrowing rate × this.</summary>
    public double BuildHurdle = 0.5;
    /// <summary>Chance a month that the crown's officers weigh projects at all (the business of a household).</summary>
    public double BuildConsider = 0.6;
    /// <summary>Yearly return per gold a crown without debts asks of a building (the old AI's 0.0005 a month).</summary>
    public double BuildFloor = 0.006;

    // ---------------------------------------------------------------- personalness and institutions (§5, §6)
    public double PersonalnessMin = 0.05;
    /// <summary>Statecraft: the king's handling of a lord at full presence, loyalty per z (6·π·z).</summary>
    public double HandlingPerZ = 6;
    /// <summary>Presence: lords within this many messenger days of the court count fully; beyond the far limit, presence_far.</summary>
    public double PresenceNearDays = 7, PresenceFarDays = 20, PresenceFar = 0.3;
    /// <summary>Deepening by use: d += growth·u·(1 − d) − decay·d·(1 − u), yearly.</summary>
    public double DepthGrowth = 0.08;
    /// <summary>Yearly decay of each institution while unused.</summary>
    public Dictionary<string, double> DepthDecay = new();
    /// <summary>Named thresholds of each institution (depth → name).</summary>
    public Dictionary<string, Dictionary<string, double>> Thresholds = new();
    /// <summary>Administration's use: the share of the domain's rent a household crown's salaried stewards deliver (full use).</summary>
    public double SalariedYield = 0.38;
    /// <summary>Administration's use is capped here until know-how (the administration practice) exists.</summary>
    public double AdministrationUseCap = 0.08;
    /// <summary>Justice's use: the building that is a royal court, and use per share of provinces with one.</summary>
    public string RoyalCourt = "courthouse";
    public double JusticeUseScale = 0.5;
    /// <summary>Use of the standing forces: crown men kept in peace per 1,000 people that count as full use.</summary>
    public double StandingPer1000 = 2;
    /// <summary>Use of the assembly: requests for consent per decade that count as full use.</summary>
    public double AssemblyAsksPerDecade = 5;

    /// <summary>Per realm type: starting depths and who must agree (consent rules).</summary>
    public Dictionary<string, RealmStructure> RealmTypes = new();

    // ---------------------------------------------------------------- leaders from movements (§7)
    /// <summary>Monthly chance a leaderless movement throws up a leader, × strength / threshold × (1 + organisation).</summary>
    public double LeaderEmergence = 0.3;
    /// <summary>Backgrounds of leaders by the base of the movement, as shares.</summary>
    public Dictionary<string, Dictionary<string, double>> LeaderBackgrounds = new();
    /// <summary>Per background: traits it favours (each rolled with its chance) and skill shifts.</summary>
    public Dictionary<string, LeaderBackground> Backgrounds = new();
}

/// <summary>A realm type's institutions at the start and who must agree to what.</summary>
public sealed class RealmStructure
{
    /// <summary>Starting depths by institution id (administration, assembly, justice, credit, standing).</summary>
    public Dictionary<string, double> Depths = new();
    /// <summary>Whose agreement a war needs: "lords" (informal, by weight) or "none" (the crown decides).</summary>
    public string WarConsent = "lords";
    /// <summary>Extraordinary taxes (the war rate) need consent: the assembly's depth then constrains the ruler.</summary>
    public bool TaxConsent = true;
}

/// <summary>Where a movement's leader comes from: the traits that fit it and how its skills lean.</summary>
public sealed class LeaderBackground
{
    public string Name = "";
    /// <summary>Trait id → chance the leader has it.</summary>
    public Dictionary<string, double> Traits = new();
    /// <summary>Skill id → points added to the drawn skill.</summary>
    public Dictionary<string, int> Skills = new();
}

public static class StructuresData
{
    /// <summary>Institutions with an interim depth (until know-how and assemblies own them).</summary>
    public static readonly string[] Institutions = { "administration", "assembly", "justice", "credit", "standing" };

    public static StructuresRules LoadRules(IDataSource src, List<string> errors)
    {
        var merged = new JsonObject();
        foreach (var file in src.List("common/structures", ".json"))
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
        try { return merged.Deserialize<StructuresRules>(Json.Data) ?? new StructuresRules(); }
        catch (JsonException e) { errors.Add($"common/structures: {e.Message}"); return new StructuresRules(); }
    }

    public static void Validate(GameData g, List<string> errors)
    {
        var r = g.Structures;
        const string rules = "common/structures";
        void Share(string what, double v)
        {
            if (!(v >= 0 && v <= 1)) errors.Add($"{rules}: {what}: must be between 0 and 1 (got {v})");
        }
        void Positive(string what, double v)
        {
            if (!(v > 0) || !double.IsFinite(v)) errors.Add($"{rules}: {what}: must be more than 0 (got {v})");
        }
        Share("smoothing", r.Smoothing);
        foreach (var (n, v) in new[] { ("want_weight", r.WantWeight), ("landless_weight", r.LandlessWeight), ("dearth_weight", r.DearthWeight),
                     ("frustration_weight", r.FrustrationWeight), ("burden_weight", r.BurdenWeight), ("squeeze_weight", r.SqueezeWeight),
                     ("crowding_weight", r.CrowdingWeight), ("rivalry_weight", r.RivalryWeight), ("debt_weight", r.DebtWeight),
                     ("interest_weight", r.InterestWeight), ("deficit_weight", r.DeficitWeight), ("erosion_weight", r.ErosionWeight),
                     ("slump_weight", r.SlumpWeight), ("tolls_weight", r.TollsWeight), ("war_trade_weight", r.WarTradeWeight),
                     ("exactions_weight", r.ExactionsWeight), ("consent_needed", r.ConsentNeeded), ("crown_alone", r.CrownAlone),
                     ("presence_far", r.PresenceFar), ("will_not_fight_share", r.WillNotFightShare), ("build_consider", r.BuildConsider) })
            Share(n, v);
        foreach (var (n, v) in new[] { ("want_ratio", r.WantRatio), ("dearth_span", r.DearthSpan), ("burden_span", r.BurdenSpan),
                     ("mean_years", r.MeanYears), ("crowding_span", r.CrowdingSpan), ("gentry_per_aspirant", r.GentryPerAspirant),
                     ("debt_span", r.DebtSpan), ("interest_span", r.InterestSpan), ("erosion_years", r.ErosionYears),
                     ("slump_years", r.SlumpYears), ("tolls_span", r.TollsSpan), ("appetite_max", r.AppetiteMax),
                     ("ratio_max", r.RatioMax), ("standing_per1000", r.StandingPer1000), ("assembly_asks_per_decade", r.AssemblyAsksPerDecade),
                     ("presence_far_days", r.PresenceFarDays), ("depth_growth", r.DepthGrowth), ("tired_months", r.TiredMonths) })
            Positive(n, v);
        if (r.RecentYears < 1 || r.MeanYears < 1 || r.SlumpYears < 1 || r.ErosionYears < 1)
            errors.Add($"{rules}: recent_years, mean_years, slump_years and erosion_years must be at least 1");
        if (r.AppetiteMin < 0 || r.AppetiteMin > r.AppetiteMax) errors.Add($"{rules}: appetite_min must be between 0 and appetite_max");
        if (r.RatioMin <= 0 || r.RatioMin > r.RatioMax) errors.Add($"{rules}: ratio_min must be between 0 and ratio_max");
        if (r.PresenceNearDays < 0 || r.PresenceNearDays >= r.PresenceFarDays) errors.Add($"{rules}: presence_near_days must be below presence_far_days");
        if (g.Buildings.IndexOf(r.RoyalCourt) < 0) errors.Add($"{rules}: royal_court: unknown building '{r.RoyalCourt}'");
        Positive("salaried_yield", r.SalariedYield);
        Share("administration_use_cap", r.AdministrationUseCap);
        Share("justice_use_scale", r.JusticeUseScale);
        if (!(r.PersonalnessMin > 0 && r.PersonalnessMin < 1)) errors.Add($"{rules}: personalness_min must be between 0 and 1");
        foreach (var i in Institutions)
            if (!r.DepthDecay.ContainsKey(i)) errors.Add($"{rules}: depth_decay: missing '{i}'");
        foreach (var (i, v) in r.DepthDecay)
        {
            if (Array.IndexOf(Institutions, i) < 0) errors.Add($"{rules}: depth_decay: unknown institution '{i}' (known: {string.Join(", ", Institutions)})");
            Share($"depth_decay {i}", v);
        }
        foreach (var (i, t) in r.Thresholds)
        {
            if (Array.IndexOf(Institutions, i) < 0) errors.Add($"{rules}: thresholds: unknown institution '{i}'");
            foreach (var (name, v) in t) Share($"thresholds {i} '{name}'", v);
        }
        foreach (var (id, rs) in r.RealmTypes)
        {
            if (g.RealmTypes.IndexOf(id) < 0) errors.Add($"{rules}: realm_types: unknown realm type '{id}'");
            foreach (var (i, v) in rs.Depths)
            {
                if (Array.IndexOf(Institutions, i) < 0) errors.Add($"{rules}: realm_types {id}: unknown institution '{i}'");
                Share($"realm_types {id} depth {i}", v);
            }
            if (rs.WarConsent is not ("lords" or "none")) errors.Add($"{rules}: realm_types {id}: war_consent must be \"lords\" or \"none\"");
        }
        foreach (var (kind, shares) in r.LeaderBackgrounds)
        {
            if (shares.Count == 0 || shares.Values.Sum() <= 0) errors.Add($"{rules}: leader_backgrounds {kind}: needs positive shares");
            foreach (var bg in shares.Keys)
                if (!r.Backgrounds.ContainsKey(bg)) errors.Add($"{rules}: leader_backgrounds {kind}: unknown background '{bg}'");
        }
        foreach (var (id, bg) in r.Backgrounds)
        {
            foreach (var (t, ch) in bg.Traits)
            {
                if (g.Traits.IndexOf(t) < 0) errors.Add($"{rules}: backgrounds {id}: unknown trait '{t}'");
                Share($"backgrounds {id} trait {t}", ch);
            }
            foreach (var s in bg.Skills.Keys)
                if (Sim.State.Skill.IndexOf(s) < 0) errors.Add($"{rules}: backgrounds {id}: unknown skill '{s}'");
        }
    }
}
