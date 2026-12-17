using System.Text.Json.Serialization;
using Sim.Map;

namespace Sim.Data;

/// <summary>
/// Family stage 1 (sim/Systems/Family.cs, docs/design/family.md). Values and sources: data/common/defines/07_family.json,
/// data/common/marriage_regimes, docs/research/marriage_and_households.md.
/// </summary>
public sealed partial class Defines
{
    /// <summary>Stage 1 on: ages, marriage, births and deaths replace the one net growth rate. Off: nothing saved, nothing moves.</summary>
    public bool FamilyEnabled = false;
    /// <summary>The reference schedule (design §4): first year, then a year at 1–4, 5–14, 15–24, 25–44, 45–49, 50 and over.</summary>
    public double FamilyInfant = 0.165, FamilyChild = 0.025, FamilyYoung = 0.007, FamilyYouth = 0.010, FamilyAdult = 0.018,
        FamilyMiddle = 0.035, FamilyOld = 0.06;
    /// <summary>Household form → [years of age at marriage, share never marrying] per unit of the squeeze.</summary>
    public Dictionary<string, double[]> FamilyFlex = new();
    public double FamilyWantSqueezeMax = 0.7, FamilyDeathsFree = 0.7, FamilyHerding = 2.0, FamilyDearBread = 0.3;
    public double FamilyAgeMin = 14, FamilyAgeMax = 32, FamilySingleMin = 0.005, FamilySingleMax = 0.40, FamilyNobleYears = -3;
    public double FamilyWidowed = 0.12, FamilyWidowedRemarriage = 0.8, FamilyMarryUp = 0.2, FamilyMarryDown = 0.05, FamilyAdultMemory = 0.1;
    public double FamilyHungerBirths = 0.6, FamilyNobleFertility = 1.15, FamilyNobleMortality = 0.85;
    public double FamilyWantElasticity = 0.3, FamilyWantMin = 0.8, FamilyWantMax = 1.6;
    /// <summary>Natural increase (with the pop_growth modifiers) each province's place factor is solved for on day 1.</summary>
    public double FamilyStartGrowth = 0.003;
    public double FamilyPlaceMin = 0.3, FamilyPlaceMax = 4.0;
    /// <summary>Famine deaths' weights per head for the bands 0–4, 5–14, 15–44, 45+.</summary>
    public double[] FamilyFamineProfile = { 2.5, 0.6, 0.5, 1.5 };
    /// <summary>By religion id (absent: 1): × widows' remarriage; share of the clergy who may marry.</summary>
    public Dictionary<string, double> FamilyWidowRemarriage = new(), FamilyClergyMarry = new();
    /// <summary>The regime of a culture no regime's rules place.</summary>
    /// <summary>The chronicle's marriage boom: a realm's weddings above this × its mean of the five years before.</summary>
    public double FamilyBoom = 1.6;
    public string FamilyRegimeFallback = "northwest";

    /// <summary>Stage 2 (FamilyMoves.cs): places and moves between classes, the church's vocations, towns' graveyard, men
    /// missing, migrants' ages. Under family_enabled; off, stage 1 as it was.</summary>
    public bool FamilyMovesEnabled = false;
    /// <summary>A year's share of a class's young without a place of their class who leave it: nobles by the regime's rule of
    /// passing (heir, nobly, all), the other classes alike.</summary>
    public double FamilyLeaveHeir = 1.0, FamilyLeaveNobly = 0.3, FamilyLeaveAll = 0.05, FamilyLeaveOther = 0.3;
    /// <summary>By class id: the classes leavers go to, in order (each takes its open places, the last the rest).</summary>
    public Dictionary<string, List<string>> FamilyRoutes = new();
    /// <summary>Vocations: at most this share of the unmarried young a year, weighted a head by class id (absent: 1).</summary>
    public double FamilyVocationMax = 0.02;
    public Dictionary<string, double> FamilyVocationWeight = new();
    /// <summary>Burghers' death level × this (towns' graveyard).</summary>
    public double FamilyTownMortality = 1.2;
    /// <summary>The share of men missing fades by this a year as the cohorts age out of 15–44.</summary>
    public double FamilyMenFade = 1.0 / 30;
    /// <summary>Migrants' weights a head by band (0–4, 5–14, 15–24, 25–44, 45+).</summary>
    public double[] FamilyMigrantAges = { 0.4, 0.6, 2.5, 1.2, 0.3 };
}

/// <summary>Where a regime is a culture's (any block; a block's conditions all hold). Read on the culture's home province.</summary>
public sealed class RegimeWhere
{
    public List<string> Cultures = new(), Religions = new(), Climates = new();
    public double? LatMin, LatMax, LonMin, LonMax;
    /// <summary>Only on a map without coordinates (the fictional world, read by its climates).</summary>
    public bool NoCoordinates;
}

/// <summary>A marriage regime (common/marriage_regimes; design §1): how a couple sets up house and bears and rears children.</summary>
public sealed class MarriageRegimeDef : Def
{
    /// <summary>nuclear, stem or joint: whether a couple needs a place of its own (sets the flexes from family_flex).</summary>
    public string Household = "nuclear";
    /// <summary>How noble status passes (stage 2): heir (to the heir alone), nobly (to those who live nobly), all (to every
    /// child). Sets the rate at which nobles without a noble place leave the class.</summary>
    public string NoblePassing = "nobly";
    /// <summary>Overrides of the household's flexes (years a unit of squeeze; share never marrying a unit of squeeze).</summary>
    public double? FlexAge, FlexSingle;
    public double Age0 = 25, Single0 = 0.1, Standard = 1.0, Service, Remarriage = 0.5, Fertility = 0.3, Nursing = 1.0, Culling;
    /// <summary>Resolution order: the first regime (lowest) one of whose blocks matches a culture's home is its.</summary>
    public int Order;
    /// <summary>Numbers that are assumptions, not research (shown as such).</summary>
    public bool Placeholder;
    public List<RegimeWhere> Where = new();
    /// <summary>Every number's source and confidence.</summary>
    public Dictionary<string, string> Sources = new();
    [JsonIgnore] public double AgeFlex, SingleFlex;
}

public sealed partial class GameData
{
    /// <summary>Marriage regimes (common/marriage_regimes) and the family defines (07_family.json).</summary>
    public readonly Registry<MarriageRegimeDef> MarriageRegimes = new("marriage regime");
    /// <summary>Per religion index: × widows' remarriage, and the share of the clergy who may marry.</summary>
    public double[] WidowRemarriageOf = Array.Empty<double>(), ClergyMarryOf = Array.Empty<double>();
    public static readonly string[] HouseholdForms = { "nuclear", "stem", "joint" };
    public static readonly string[] NoblePassings = { "heir", "nobly", "all" };
    /// <summary>Stage 2, by class index: the classes leavers go to, in order; vocation weights a head.</summary>
    public int[][] FamilyRoutesOf = Array.Empty<int[]>();
    public double[] FamilyVocationOf = Array.Empty<double>();

    void LoadFamily(IDataSource src, List<string> errors)
    {
        LoadRegistry(src, "common/marriage_regimes", MarriageRegimes, errors);
        var d = Defines;
        void Need(bool ok, string what) { if (!ok) errors.Add("common/defines (family): " + what); }
        double[] sched = { d.FamilyInfant, d.FamilyChild, d.FamilyYoung, d.FamilyYouth, d.FamilyAdult, d.FamilyMiddle, d.FamilyOld };
        Need(sched.All(x => x > 0 && x < 1), "the schedule's rates (family_infant ... family_old) must be between 0 and 1");
        foreach (var f in HouseholdForms)
            Need(d.FamilyFlex.TryGetValue(f, out var v) && v.Length == 2 && v[0] >= 0 && v[1] >= 0, $"family_flex needs '{f}': [years, share], both zero or more");
        foreach (var k in d.FamilyFlex.Keys) Need(Array.IndexOf(HouseholdForms, k) >= 0, $"family_flex: unknown household form '{k}'");
        Need(d.FamilyAgeMin > 0 && d.FamilyAgeMax > d.FamilyAgeMin && d.FamilyAgeMax < 45, "need 0 < family_age_min < family_age_max < 45");
        Need(d.FamilySingleMin >= 0 && d.FamilySingleMax >= d.FamilySingleMin && d.FamilySingleMax < 1, "need 0 <= family_single_min <= family_single_max < 1");
        foreach (var (name, v) in new[] { ("family_marry_up", d.FamilyMarryUp), ("family_marry_down", d.FamilyMarryDown), ("family_adult_memory", d.FamilyAdultMemory),
                     ("family_hunger_births", d.FamilyHungerBirths), ("family_widowed", d.FamilyWidowed), ("family_widowed_remarriage", d.FamilyWidowedRemarriage) })
            Need(v >= 0 && v <= 1, $"{name} must be between 0 and 1");
        Need(d.FamilyWantMin > 0 && d.FamilyWantMax >= d.FamilyWantMin && d.FamilyWantElasticity >= 0 && d.FamilyWantSqueezeMax >= 0, "want: need 0 < family_want_min <= family_want_max, elasticity and squeeze cap zero or more");
        Need(d.FamilyPlaceMin > 0 && d.FamilyPlaceMax > d.FamilyPlaceMin, "need 0 < family_place_min < family_place_max");
        Need(Math.Abs(d.FamilyStartGrowth) < 0.05, "family_start_growth must be within ±0.05");
        Need(d.FamilyBoom > 1, "family_boom must be above 1");
        Need(d.FamilyFamineProfile.Length == 4 && d.FamilyFamineProfile.All(x => x >= 0) && d.FamilyFamineProfile.Any(x => x > 0), "family_famine_profile: four weights, zero or more, not all zero");
        Need(d.FamilyNobleFertility > 0 && d.FamilyNobleMortality > 0, "family_noble_fertility and family_noble_mortality must be above zero");
        foreach (var (name, m) in new[] { ("family_widow_remarriage", d.FamilyWidowRemarriage), ("family_clergy_marry", d.FamilyClergyMarry) })
            foreach (var (id, v) in m) Need(v >= 0 && v <= 1, $"{name} '{id}' must be between 0 and 1");
        // Ids of religions another world has are not errors here: the one data file serves every world.
        WidowRemarriageOf = Religions.All.Select(r => d.FamilyWidowRemarriage.GetValueOrDefault(r.Id, 1.0)).ToArray();
        ClergyMarryOf = Religions.All.Select(r => d.FamilyClergyMarry.GetValueOrDefault(r.Id, 1.0)).ToArray();

        foreach (var r in MarriageRegimes.All)
        {
            string at = $"common/marriage_regimes: regime '{r.Id}'";
            void Bad(bool ok, string what) { if (!ok) errors.Add($"{at}: {what}"); }
            Bad(Array.IndexOf(HouseholdForms, r.Household) >= 0, $"household must be one of {string.Join(", ", HouseholdForms)}");
            Bad(Array.IndexOf(NoblePassings, r.NoblePassing) >= 0, $"noble_passing must be one of {string.Join(", ", NoblePassings)}");
            Bad(r.Age0 > 10 && r.Age0 < 40, "age0 must be between 10 and 40");
            Bad(r.Single0 is >= 0 and < 1 && r.Service is >= 0 and <= 1 && r.Remarriage is >= 0 and <= 1 && r.Culling is >= 0 and < 1, "single0, service, remarriage and culling must be shares");
            Bad(r.Standard > 0 && r.Fertility is > 0 and < 1 && r.Nursing > 0, "standard, nursing and fertility (below 1) must be above zero");
            foreach (var w in r.Where)
            {
                foreach (var c in w.Climates) Bad(Climates.Ids.Contains(c), $"unknown climate '{c}'");
                Bad((w.LatMin ?? -90) <= (w.LatMax ?? 90) && (w.LonMin ?? -180) <= (w.LonMax ?? 180), "a where block's minimum is above its maximum");
            }
            if (!r.Placeholder)
                foreach (var n in new[] { "age0", "single0", "fertility" })
                    Bad(r.Sources.ContainsKey(n) || r.Sources.ContainsKey("all") || r.Sources.ContainsKey("rest"), $"no source for '{n}' (or a 'rest' or 'all' line, or mark the regime a placeholder)");
            var flex = d.FamilyFlex.GetValueOrDefault(r.Household) ?? new double[] { 0, 0 };
            r.AgeFlex = r.FlexAge ?? (flex.Length > 0 ? flex[0] : 0);
            r.SingleFlex = r.FlexSingle ?? (flex.Length > 1 ? flex[1] : 0);
        }
        foreach (var (name, v) in new[] { ("family_leave_heir", d.FamilyLeaveHeir), ("family_leave_nobly", d.FamilyLeaveNobly), ("family_leave_all", d.FamilyLeaveAll),
                     ("family_leave_other", d.FamilyLeaveOther), ("family_vocation_max", d.FamilyVocationMax), ("family_men_fade", d.FamilyMenFade) })
            Need(v >= 0 && v <= 1, $"{name} must be between 0 and 1");
        Need(d.FamilyTownMortality > 0, "family_town_mortality must be above zero");
        Need(d.FamilyMigrantAges.Length == 5 && d.FamilyMigrantAges.All(x => x >= 0) && d.FamilyMigrantAges.Any(x => x > 0), "family_migrant_ages: five weights, zero or more, not all zero");
        FamilyRoutesOf = new int[PopClasses.Count][];
        FamilyVocationOf = new double[PopClasses.Count];
        for (int c = 0; c < PopClasses.Count; c++)
        {
            var routes = d.FamilyRoutes.GetValueOrDefault(PopClasses[c].Id) ?? new List<string>();
            foreach (var id in routes) Need(PopClasses.IndexOf(id) >= 0 && id != PopClasses[c].Id, $"family_routes '{PopClasses[c].Id}': '{id}' is not another class");
            FamilyRoutesOf[c] = routes.Select(id => PopClasses.IndexOf(id)).Where(i => i >= 0 && i != c).ToArray();
            FamilyVocationOf[c] = d.FamilyVocationWeight.GetValueOrDefault(PopClasses[c].Id, 1.0);
        }
        foreach (var id in d.FamilyRoutes.Keys) Need(PopClasses.IndexOf(id) >= 0, $"family_routes: unknown class '{id}'");
        foreach (var (id, v) in d.FamilyVocationWeight) Need(PopClasses.IndexOf(id) >= 0 && v >= 0, $"family_vocation_weight: '{id}' must be a class, its weight zero or more");
        if (MarriageRegimes.Count > 0) Need(MarriageRegimes.IndexOf(d.FamilyRegimeFallback) >= 0, $"family_regime_fallback names unknown regime '{d.FamilyRegimeFallback}'");
        if (d.FamilyEnabled) Need(MarriageRegimes.Count > 0, "family_enabled is on and common/marriage_regimes defines no regime");
    }
}
