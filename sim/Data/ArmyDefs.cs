using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Sim.Data;

/// <summary>A kind of fighting man as the paymasters counted him: his daily wage and the troop type he fights as.</summary>
public sealed class KindOfMan
{
    public string Name = "";
    /// <summary>Pay in gold a month per 1,000 men (research: a daily rate in pence ÷ 8 = £ a month; 1 gold = £35).</summary>
    public double Pay;
    /// <summary>The troop type (common/troop_types) these men fight as, for the battle model.</summary>
    public string Type = "";
}

/// <summary>
/// Rules of armies by source (common/armies/*.json, merged by top-level key like defines): pay by kind of man, what
/// each source brings, lords' service and backing, objectives, companies and the AI. Sources are in the data file and
/// in docs/design/armies.md.
/// </summary>
public sealed class ArmyRules
{
    // ---------------------------------------------------------------- pay and composition
    public Dictionary<string, KindOfMan> Kinds = new();
    /// <summary>What each source brings: shares of men by kind (household, arrayed, retinue, levy, company).</summary>
    public Dictionary<string, Dictionary<string, double>> Compositions = new();
    /// <summary>A company's price over its men's wages (the captain's margin and the regard).</summary>
    public double CompanyPremium = 1.1;

    // ---------------------------------------------------------------- crown troops
    /// <summary>Share of the domain's levy (men × grip) the crown can array for paid service: its manpower pool.</summary>
    /// <summary>Months of the crown's peacetime army budget its household is sized to at the start.</summary>
    public double StartHouseholdBudget = 1.0;

    // ---------------------------------------------------------------- lords' service
    /// <summary>Share of its retinue and of its levy (men × grip) a lord owes when summoned.</summary>
    public double ServiceRetinueShare = 0.5;
    public double ServiceLevyShare = 0.04;
    /// <summary>Contingents smaller than this are not raised: the lord pays scutage (their wages for the term) instead.</summary>
    public double ContingentMinMen = 25;
    /// <summary>A rising lord brings its whole retinue and this many times the levy share it owes (its own cause).</summary>
    /// <summary>Days of a paid summons, and of each extension paid to keep a contingent.</summary>
    public int PaidTermDays = 90;
    public int ExtensionDays = 30;
    /// <summary>Days before the men are at the lord's seat: a base, per messenger day from the court, and for reluctance.</summary>
    public double MusterBaseDays = 5;
    public double MusterDaysPerDay = 1.0;
    public double MusterReluctanceDays = 14;
    /// <summary>Days before a term ends that the crown is asked whether to keep the contingent.</summary>
    public int TermWarningDays = 10;

    // ---------------------------------------------------------------- backing (points; turnout from refuse to full)
    public double BackingLoyalty = 0.5;
    public double BackingDefence = 10;
    public double BackingJust = 5;
    public double BackingUnjust = -10;
    public double BackingPaid = 12;
    public double BackingUnpaidAbroad = -12;
    public double BackingGainPerProvince = 3;
    public double BackingGainCap = 15;
    public double GainDays = 12;
    public double BackingAimNear = 8;
    public double BackingPlunderWeight = 4;
    public double BackingPlunderCap = 10;
    public double BackingDistanceFreeDays = 8;
    public double BackingDistancePerDay = -0.6;
    public double BackingDistanceCap = -20;
    public double BackingRiskPerDoubling = -6;
    public double BackingRiskCap = 15;
    public double BackingOnOurLands = 20;
    public double BackingOtherReligion = 10;
    public double BackingEnemyOurCulture = -15;
    public double BackingBorder = 6;
    public double BackingAlreadyServed = -15;
    public Dictionary<string, double> BackingTraits = new();
    public double BackingRefuse = -10;
    public double BackingFull = 25;
    /// <summary>Share of the contingent a lord keeps at home while another enemy borders its lands.</summary>
    public double ThreatenedKeepHome = 0.5;
    /// <summary>Realm types whose crown needs this mean backing (weighted by service owed) to summon its lords at all.</summary>
    public Dictionary<string, double> ConsentRealmTypes = new();
    /// <summary>Without consent, only lords backing the war at least this much come (volunteers).</summary>
    public double VolunteerBacking = 20;

    // ---------------------------------------------------------------- objectives
    public double ObjectiveFollow = 0;
    public double ObjectiveGoHome = -15;
    public double ObjectiveDistanceFreeDays = 10;
    public double ObjectiveDistancePerDay = -0.5;
    public double ObjectiveDanger = -15;
    public double IncentivePay = 12;
    public double IncentiveLand = 15;
    public double IncentiveLandFar = 6;
    public double IncentivePlunder = 8;
    /// <summary>The crown's share of what a lord's men plunder (the "thirds of war"), unless plunder is the incentive.</summary>
    public double CrownPlunderShare = 0.33;
    /// <summary>Days between a lord's decisions about its objective.</summary>
    public int DecideDays = 10;

    // ---------------------------------------------------------------- companies
    public double CompanyStartShare = 0.00015;
    public double CompanyMen = 1500;
    public double CompanyMenSpread = 0.5;
    /// <summary>World scale: company sizes × (mean people per land province, thousands / this), clamped.</summary>
    public double CompanyReferencePop = 50;
    public double CompanyScaleMin = 0.1, CompanyScaleMax = 1.5;
    public double CompanyMinMen = 40;
    public int ContractDays = 150;
    public double HireReachDays = 40;
    public double CompanyIdleDecay = 0.03;
    public double CompanyRoamRavage = 0.5;
    public double CompanyExtort = 0.25;
    public double CompanyUnpaidDesertion = 0.08;
    public int CompanyGraceMonths = 1;
    public int CompanyPlunderAfter = 2;
    public int CompanyTurnAfter = 2;
    public int CompanyLeaveAfter = 3;
    public double CompanyLeaveChance = 0.3;
    public double CompanyUnpaidPlunder = 0.5;
    public double BreakRatio = 1.5;
    public double BreakLoss = 0.5;
    public double BuyOffMonths = 3;
    public double BuyOffYears = 5;
    public double BuyOffDays = 25;
    public double VeteranShare = 0.15;
    public double VeteranWarMonths = 24;
    public double FormWarMonths = 12;
    public double FormChance = 0.03;
    /// <summary>Interim depth of practice in administration (0..1) until the know-how system: PracticeDepth(country, "administration").</summary>
    public double AdministrationDepthInterim = 0.3;
    /// <summary>Companies kept in peace: this share of the peacetime army budget × administration depth.</summary>
    public double StandingBudgetShare = 1.0;
    /// <summary>A company in one crown's pay this long without a break, with this depth of administration, is taken into the household.</summary>
    public double StandingYears = 5;
    public double StandingMinDepth = 0.3;

    // ---------------------------------------------------------------- AI
    public double AiMinBacking = -15;
    public double AiBackingWarWeight = 40;
    public double AiRetainProgress = 0.5;
    public int AiRetainDays = 120;
    public int AiResummonDays = 150;
    public double AiPayContingentsBudget = 0.5;
    public double AiBuyOffDevastation = 0.15;
    public double PotentialTurnout = 0.6;

    [JsonIgnore] public double[] CompositionPay = Array.Empty<double>();
    [JsonIgnore] public Dictionary<string, double> PayOf = new();
}

/// <summary>Names of the compositions every source uses.</summary>
public static class Compositions
{
    public const string Household = "household", Arrayed = "arrayed", Retinue = "retinue", Levy = "levy", Company = "company";
    public static readonly string[] All = { Household, Arrayed, Retinue, Levy, Company };
}

/// <summary>Loading and validation of armies by source.</summary>
public static class ArmyData
{
    public static ArmyRules LoadRules(IDataSource src, List<string> errors)
    {
        var merged = new JsonObject();
        foreach (var file in src.List("common/armies", ".json"))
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
        try { return merged.Deserialize<ArmyRules>(Json.Data) ?? new ArmyRules(); }
        catch (JsonException e) { errors.Add($"common/armies: {e.Message}"); return new ArmyRules(); }
    }

    public static void Validate(GameData g, List<string> errors)
    {
        var r = g.Armies;
        const string rules = "common/armies";
        void Share(string what, double v) { if (!(v >= 0 && v <= 1)) errors.Add($"{rules}: {what} must be between 0 and 1 (got {v})"); }
        void Positive(string what, double v) { if (!(v > 0) || !double.IsFinite(v)) errors.Add($"{rules}: {what} must be more than 0 (got {v})"); }
        if (r.Kinds.Count == 0) errors.Add($"{rules}: kinds: at least one kind of man is required");
        r.PayOf = new Dictionary<string, double>();
        foreach (var (id, k) in r.Kinds)
        {
            Positive($"kinds.{id}.pay", k.Pay);
            r.PayOf[id] = k.Pay;
        }
        r.CompositionPay = new double[Compositions.All.Length];
        for (int i = 0; i < Compositions.All.Length; i++)
        {
            string c = Compositions.All[i];
            if (!r.Compositions.TryGetValue(c, out var shares)) { errors.Add($"{rules}: compositions: '{c}' is required"); continue; }
            double sum = 0, pay = 0;
            foreach (var (kind, v) in shares)
            {
                if (!r.Kinds.TryGetValue(kind, out var k)) { errors.Add($"{rules}: compositions.{c}: unknown kind of man '{kind}'. Known: {string.Join(", ", r.Kinds.Keys)}"); continue; }
                if (!(v >= 0) || !double.IsFinite(v)) { errors.Add($"{rules}: compositions.{c}.{kind} must be zero or more"); continue; }
                sum += v;
                pay += v * k.Pay;
            }
            if (sum <= 0) errors.Add($"{rules}: compositions.{c}: shares must add up to more than zero");
            else r.CompositionPay[i] = pay / sum;
        }
        foreach (var c in r.Compositions.Keys)
            if (Array.IndexOf(Compositions.All, c) < 0) errors.Add($"{rules}: compositions: unknown source '{c}'. Known: {string.Join(", ", Compositions.All)}");
        // Finance budgets in regiments of arrayed men: the arrayed rate must agree with regiment_upkeep (per regiment_size men).
        double arrayed = r.CompositionPay.Length > 1 ? r.CompositionPay[1] : 0;
        double financeRate = g.Defines.RegimentUpkeep * 1000.0 / Math.Max(1, g.Defines.RegimentSize);
        if (arrayed > 0 && Math.Abs(arrayed - financeRate) > 0.15 * financeRate)
            errors.Add($"{rules}: the arrayed men's pay ({arrayed:F1} gold a month per 1,000) must agree with regiment_upkeep " +
                       $"({financeRate:F1} per 1,000 at regiment_size {g.Defines.RegimentSize}) within 15%");
        Positive("company_premium", r.CompanyPremium);
        Share("service_retinue_share", r.ServiceRetinueShare);
        Share("service_levy_share", r.ServiceLevyShare);
        Share("threatened_keep_home", r.ThreatenedKeepHome);
        Share("crown_plunder_share", r.CrownPlunderShare);
        Share("company_idle_decay", r.CompanyIdleDecay);
        Share("company_unpaid_desertion", r.CompanyUnpaidDesertion);
        Share("company_leave_chance", r.CompanyLeaveChance);
        Share("break_loss", r.BreakLoss);
        Share("veteran_share", r.VeteranShare);
        Share("form_chance", r.FormChance);
        Share("administration_depth_interim", r.AdministrationDepthInterim);
        Share("standing_min_depth", r.StandingMinDepth);
        Share("ai_retain_progress", r.AiRetainProgress);
        Share("potential_turnout", r.PotentialTurnout);
        Share("company_start_share", r.CompanyStartShare);
        if (r.BackingFull <= r.BackingRefuse) errors.Add($"{rules}: backing_full must be above backing_refuse");
        if (r.PaidTermDays < 1 || r.ExtensionDays < 1 || r.ContractDays < 1 || r.DecideDays < 1) errors.Add($"{rules}: paid_term_days, extension_days, contract_days and decide_days must be at least 1");
        Positive("company_men", r.CompanyMen);
        Positive("company_reference_pop", r.CompanyReferencePop);
        Positive("company_min_men", r.CompanyMinMen);
        Positive("break_ratio", r.BreakRatio);
        if (r.CompanyScaleMin <= 0 || r.CompanyScaleMax < r.CompanyScaleMin) errors.Add($"{rules}: need 0 < company_scale_min <= company_scale_max");
        foreach (var t in r.BackingTraits.Keys)
            if (g.Traits.IndexOf(t) < 0) errors.Add($"{rules}: backing_traits: unknown trait '{t}'");
        foreach (var t in r.ConsentRealmTypes.Keys)
            if (g.RealmTypes.IndexOf(t) < 0) errors.Add($"{rules}: consent_realm_types: unknown realm type '{t}'");
    }
}

/// <summary>Armies by source on or off, and the military defines it sets (data/common/defines/05_armies.json).</summary>
public sealed partial class Defines
{
    /// <summary>Off: the crown's regiments only (start armies sized to the budget, regiments of 1,000), and saves exactly as before.</summary>
    public bool ArmiesEnabled = true;
    public int ArmiesRegimentSize = 100;
    public double ArmiesRegimentCost = 1;
    public double ArmiesRegimentUpkeep = 0.7;
    public double ArmiesMinArmyMen = 20;
    public double ArmiesMinSiegeMen = 200;

    /// <summary>Called once the defines are loaded: with armies by source on, a regiment is a hundred men.</summary>
    public void ApplyArmies()
    {
        if (!ArmiesEnabled) return;
        RegimentSize = ArmiesRegimentSize;
        RegimentCost = ArmiesRegimentCost;
        RegimentUpkeep = ArmiesRegimentUpkeep;
        MinArmyMen = ArmiesMinArmyMen;
        MinSiegeMen = ArmiesMinSiegeMen;
    }
}
