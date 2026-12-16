using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Sim.State;

namespace Sim.Data;

/// <summary>
/// A kind of assembly (common/assemblies "kinds"): who sits, how their answers combine, who collects, how deep the
/// practice starts. A realm type names its kind (common/realm_types "assembly"); a realm type with none has no
/// assembly (household realms).
/// </summary>
public sealed class AssemblyKindDef : Def
{
    public string Description = "";
    /// <summary>Estates seated, with their share of the vote on a lay grant (lords, knights, clergy, towns, commons).</summary>
    public Dictionary<string, double> Estates = new();
    /// <summary>What each estate is called in this assembly (defaults: Lords, Knights and gentry, Clergy, Towns, Commons).</summary>
    public Dictionary<string, string> EstateNames = new();
    /// <summary>How the estates' answers combine: "weighted" (by vote share), "majority" (the middle estate), "all" (each must agree: the least).</summary>
    public string Rule = "weighted";
    /// <summary>The clergy grant their own tenths apart from the lay grant (convocation sitting as an estate).</summary>
    public bool ClergyTenths = true;
    /// <summary>Who collects a grant: "estates" (the assembly's own receivers), "crown" (royal receivers), "lords" (each lord on its lands).</summary>
    public string Collector = "crown";
    /// <summary>Depth of the practice at the start (0..1).</summary>
    public double Depth = 0.25;
    /// <summary>Stance points every member starts from: the custom of the realm.</summary>
    public double Custom;
    /// <summary>Pop classes exempt from lay taxes (Castile: nobles and clergy), and whether the lords' own incomes are.</summary>
    public List<string> Exempt = new();
    public bool LordsExempt;
    /// <summary>The crown may buy grants with lasting privileges for the lords (elective realms: Koszyce 1374).</summary>
    public bool PrivilegeSales;
    /// <summary>Days of notice in the writs (Magna Carta c. 14: forty).</summary>
    public int NoticeDays = 40;
    /// <summary>Days a session sits: the shortest, plus days per grievance heard, up to the longest.</summary>
    public int SittingDaysMin = 20, SittingDaysMax = 40;
    /// <summary>Months over which a grant is collected.</summary>
    public int CollectionMonths = 9;

    [JsonIgnore] public double[] Votes = new double[5];
    [JsonIgnore] public bool[] ExemptClass = Array.Empty<bool>();

    /// <summary>The estate's seats in the lay vote (0: not seated; the clergy may still vote their own tenths).</summary>
    public double Seats(Estate e) => Votes[(int)e];
}

/// <summary>A form of tax (common/assemblies "forms"): which classes pay it and on what.</summary>
public sealed class TaxFormDef : Def
{
    public string Description = "";
    /// <summary>"output": a share of each paying class's output (movables, a tenth); "heads": so much a head (a poll tax).</summary>
    public string Base = "output";
    /// <summary>Relative rate by pop class; "lords" is the lords' own income.</summary>
    public Dictionary<string, double> Classes = new();
    /// <summary>A clerical tenth: voted by the clergy as their own grant.</summary>
    public bool Clerical;
    /// <summary>How hard it is felt (satisfaction), against a tax on movables.</summary>
    public double Felt = 1;

    [JsonIgnore] public bool PerHead;
    /// <summary>Rate by pop class index, then the lords' slot (index = number of classes).</summary>
    [JsonIgnore] public double[] Weights = Array.Empty<double>();
}

/// <summary>
/// What the crown can grant the estates (common/assemblies "concessions"). <see cref="Effect"/> is what the code does:
/// "promise" (kept for <see cref="Years"/>; broken by the actions in <see cref="BrokenBy"/>), "audit" (the estates'
/// own treasurers collect and account for the grant, spent only on the war), "appropriation" (spent only on the
/// war), "retrench" (the household is cut now), "repay_forced" (the grant first repays forced loans), "privilege"
/// (every lord gains <see cref="Privilege"/>).
/// </summary>
public sealed class ConcessionDef : Def
{
    public string Description = "";
    public string Effect = "promise";
    /// <summary>Grievances it redresses.</summary>
    public List<string> Answers = new();
    /// <summary>Estates that value it in itself, and by how much (stance points).</summary>
    public List<string> Estates = new();
    public double Value;
    /// <summary>How long a promise lasts.</summary>
    public double Years;
    /// <summary>For a promise: what breaks it ("debase", "confiscate", "summon", "levy").</summary>
    public List<string> BrokenBy = new();
    /// <summary>For "privilege": the privilege every lord receives.</summary>
    public string Privilege = "";
    /// <summary>The estates petition for it only from this depth (audit and the like are demands of a practised assembly).</summary>
    public double MinDepth;
    /// <summary>The crown AI's estimate of what it costs, in months of revenue.</summary>
    public double AiCost;
    /// <summary>What granting it costs, in words (tooltips).</summary>
    public string Cost = "";

    [JsonIgnore] public int[] AnswerIndex = Array.Empty<int>();
    [JsonIgnore] public bool[] EstateMask = new bool[5];
}

/// <summary>Something the estates complain of (common/assemblies "grievances"): whom it touches, how big, how long it lasts.</summary>
public sealed class GrievanceDef : Def
{
    public string Description = "";
    public List<string> Estates = new();
    /// <summary>Stance points against a grant, per unit of the grievance.</summary>
    public double Size = 1;
    /// <summary>Once its cause has gone, it halves over this many years.</summary>
    public double HalfLifeYears = 4;

    [JsonIgnore] public bool[] EstateMask = new bool[5];
}

/// <summary>Numbers of the assemblies system (common/assemblies "rules"). Sources in the data file.</summary>
public sealed class AssemblyRules
{
    /// <summary>False: no assemblies, no grants; the realm's war rate of dues as before (saves and hashes unchanged).</summary>
    public bool Enabled = true;

    // ---------------------------------------------------------------- the ask
    /// <summary>A standard subsidy: this share of a year's output of the realm at its last assessment.</summary>
    public double SubsidyShare = 0.008;
    /// <summary>A clerical tenth: this share of the clergy's yearly income.</summary>
    public double TenthShare = 0.1;
    public double MaxSubsidies = 6, MaxTenths = 3;
    /// <summary>A perpetual grant is this many subsidies a year, for ever.</summary>
    public double PerpetualSubsidies = 0.5;

    // ---------------------------------------------------------------- stances (points; share = logistic(points / scale))
    public double StanceScale = 3;
    public double RefuseBelow = 0.25, FullAbove = 0.9;
    /// <summary>Conditions: petitions are tied to the grant when granting them would add at least this share.</summary>
    public double ConditionGain = 0.05;
    public double NecessityInvaded = 6, NecessityAttacked = 4, NecessityOwnLands = 2, NecessityNoWar = -3, NecessityDebts = 1, NecessityAlly = 1;
    public double JustCause = 1, UnjustWar = -2, OtherReligionEnemy = 1, TradeWar = -1;
    /// <summary>A lord's backing of the war (−100..100) counts this much, up to the cap either way.</summary>
    public double BackingScale = 0.1, BackingCap = 6;
    public double KnightsWar = 1;
    public double FatiguePerGrant = -1, FatigueYears = 3;
    public double FailurePerLoss = -1, FailureCap = -5, FailureScore = 10;
    public double LoyaltyDivisor = 30;
    public double ContentmentScale = 6;
    public double StandingDivisor = 10;
    public double BurdenWeight = 1;
    /// <summary>Structures §4: acceptance −0.3·M̄ (in logits); M̄ from hunger and dear food until pressures exist.</summary>
    public double HardTimes = 0.3;
    public double EstatesCollect = 1;
    public double PerpetualPerDepth = -4;
    public double GrievanceDepthFactor = 1;
    public double RefusedPetitions = -2;
    public double MinorityStanding = -1;

    // ---------------------------------------------------------------- the session
    public double DistantDays = 20, DistantWeight = 0.5;
    /// <summary>Riding days per messenger day (members ride 24 km a day, messengers 35).</summary>
    public double RidingPerMessengerDay = 1.46;
    /// <summary>The session opens when this share of the weight can be there.</summary>
    public double Attendance = 0.8;
    public int SittingDaysPerGrievance = 4;
    /// <summary>The court's hospitality while the assembly sits: this share of a month's revenue per day.</summary>
    public double HospitalityPerDay = 0.004;
    /// <summary>Petitions not answered within this many days lapse (refused).</summary>
    public int PetitionDays = 60;

    // ---------------------------------------------------------------- collection
    public double EfficiencyBase = 0.6, EfficiencyDepth = 0.35;
    /// <summary>Taxing without consent: share of the yield that comes in ([unverified] placeholder).</summary>
    public double WithoutConsentYield = 0.5;
    public double WithoutConsentLoyalty = -10, WithoutConsentDepthFactor = 2;
    public double WithoutConsentFelt = 1.5;
    public double WithoutConsentGrievance = 3;
    public double BrokenPromiseLoyalty = -15;
    /// <summary>Satisfaction lost per unit of a class's income taken in a year, and the most a class can lose.</summary>
    public double TaxSatisfaction = 2, TaxSatisfactionCap = 0.25;

    // ---------------------------------------------------------------- depth
    public double DepthGain = 0.08, DepthDecay = 0.04;
    public double UsePerDecade = 5;
    public double UseEstates = 1, UseCrown = 0.5, UseLords = 0.3, UseNoGrant = 0.1, UseLevy = -1;
    public double RegularDepth = 0.3, PurseDepth = 0.6, LapsedDepth = 0.15, ReassessDepth = 0.5;

    // ---------------------------------------------------------------- credit
    public double GuaranteeDiscount = 0.04;
    public double RefusalPremium = 0.02, RefusalPremiumYears = 2;
    public double LevyPremium = 0.03, LevyPremiumYears = 3;

    // ---------------------------------------------------------------- the crown AI
    public double AiChestMonths = 6;
    public double AiDebtYears = 2, AiDebtInterestShare = 0.2, AiPeaceAskYears = 3;
    public int AiMinMonthsBetween = 4;
    public double AiPerpetualWarMonths = 60, AiPerpetualDepth = 0.35;
    public double AiLevyDepth = 0.3;
    public double AiRepeatAfterRefusalMonths = 12;

    // ---------------------------------------------------------------- the record
    /// <summary>Sessions kept per assembly with every member's vote; older ones keep only the estates' answers.</summary>
    public int KeepVotes = 2;
    /// <summary>Sessions, grants and petitions kept per assembly once over.</summary>
    public int KeepSessions = 12, KeepGrants = 12, KeepPetitions = 24;
}

/// <summary>Everything in common/assemblies.</summary>
public sealed class AssemblyContent
{
    public AssemblyRules Rules = new();
    public readonly Registry<AssemblyKindDef> Kinds = new("assembly kind");
    public readonly Registry<TaxFormDef> Forms = new("tax form");
    public readonly Registry<ConcessionDef> Concessions = new("concession");
    public readonly Registry<GrievanceDef> Grievances = new("grievance");
}

/// <summary>Loading and validation of common/assemblies (sections merged by key across files and mods).</summary>
public static class AssemblyData
{
    public static readonly string[] EstateIds = { "lords", "knights", "clergy", "towns", "commons" };
    public static readonly string[] EstateDefaultNames = { "Lords", "Knights and gentry", "Clergy", "Towns", "Commons" };
    /// <summary>Grievances the code raises by id.</summary>
    public static readonly string[] RequiredGrievances =
        { "bad_coin", "forced_loans", "costly_household", "seized_lands", "wasted_grant", "heavy_burden", "taxed_without_consent", "broken_promise", "refused_petition" };
    public static readonly string[] Effects = { "promise", "audit", "appropriation", "retrench", "repay_forced", "privilege" };
    public static readonly string[] Breaks = { "debase", "confiscate", "summon", "levy" };

    public static int EstateIndex(string id) => Array.IndexOf(EstateIds, id);

    public static AssemblyContent Load(IDataSource src, List<string> errors)
    {
        var sections = new Dictionary<string, JsonObject>
        {
            ["rules"] = new(), ["kinds"] = new(), ["forms"] = new(), ["concessions"] = new(), ["grievances"] = new(),
        };
        foreach (var file in src.List("common/assemblies", ".json"))
        {
            try
            {
                if (JsonNode.Parse(src.ReadText(file), documentOptions: Json.Doc) is not JsonObject obj)
                {
                    errors.Add($"{src.Origin(file)}: expected a JSON object");
                    continue;
                }
                foreach (var kv in obj)
                {
                    if (!sections.TryGetValue(kv.Key, out var sec))
                    {
                        errors.Add($"{src.Origin(file)}: unknown section '{kv.Key}' (known: {string.Join(", ", sections.Keys)})");
                        continue;
                    }
                    if (kv.Value is not JsonObject part) { errors.Add($"{src.Origin(file)}: '{kv.Key}' must be an object"); continue; }
                    foreach (var e in part) sec[e.Key] = e.Value?.DeepClone();
                }
            }
            catch (JsonException e) { errors.Add($"{src.Origin(file)}: {e.Message}"); }
        }
        var content = new AssemblyContent();
        try { content.Rules = sections["rules"].Deserialize<AssemblyRules>(Json.Data) ?? new AssemblyRules(); }
        catch (JsonException e) { errors.Add($"common/assemblies rules: {e.Message}"); }
        Fill(sections["kinds"], content.Kinds, errors);
        Fill(sections["forms"], content.Forms, errors);
        Fill(sections["concessions"], content.Concessions, errors);
        Fill(sections["grievances"], content.Grievances, errors);
        return content;
    }

    static void Fill<T>(JsonObject sec, Registry<T> reg, List<string> errors) where T : Def
    {
        foreach (var kv in sec)
        {
            try
            {
                var def = kv.Value.Deserialize<T>(Json.Data);
                if (def == null) { errors.Add($"common/assemblies: {reg.Kind} '{kv.Key}': null entry"); continue; }
                if (string.IsNullOrEmpty(def.Name)) def.Name = kv.Key;
                reg.Set(kv.Key, def);
            }
            catch (Exception e) when (e is JsonException or FormatException)
            {
                errors.Add($"common/assemblies: {reg.Kind} '{kv.Key}': {e.Message}");
            }
        }
    }

    public static void Validate(GameData g, List<string> errors)
    {
        var a = g.Assemblies;
        var r = a.Rules;
        const string where = "common/assemblies";
        void Share(string what, double v) { if (!(v >= 0 && v <= 1)) errors.Add($"{where}: {what} must be between 0 and 1 (got {v})"); }
        void Positive(string what, double v) { if (!(v > 0) || !double.IsFinite(v)) errors.Add($"{where}: {what} must be more than 0 (got {v})"); }
        bool[] Mask(string who, List<string> ids)
        {
            var m = new bool[EstateIds.Length];
            foreach (var id in ids)
            {
                int i = EstateIndex(id);
                if (i < 0) errors.Add($"{who}: unknown estate '{id}' (known: {string.Join(", ", EstateIds)})");
                else m[i] = true;
            }
            return m;
        }
        Positive("rules subsidy_share", r.SubsidyShare);
        Positive("rules tenth_share", r.TenthShare);
        Positive("rules stance_scale", r.StanceScale);
        Positive("rules use_per_decade", r.UsePerDecade);
        Share("rules refuse_below", r.RefuseBelow);
        Share("rules full_above", r.FullAbove);
        Share("rules attendance", r.Attendance);
        Share("rules efficiency_base", r.EfficiencyBase);
        Share("rules without_consent_yield", r.WithoutConsentYield);
        Share("rules depth_gain", r.DepthGain);
        Share("rules depth_decay", r.DepthDecay);
        if (r.EfficiencyBase + r.EfficiencyDepth > 1) errors.Add($"{where}: efficiency_base + efficiency_depth must not exceed 1");
        if (r.MaxSubsidies <= 0 || r.MaxTenths < 0) errors.Add($"{where}: max_subsidies must be above zero and max_tenths zero or more");
        if (r.PetitionDays < 1) errors.Add($"{where}: petition_days must be at least 1");

        foreach (var k in a.Kinds.All)
        {
            string who = $"{where}: kind '{k.Id}'";
            k.Votes = new double[EstateIds.Length];
            foreach (var (id, v) in k.Estates)
            {
                int i = EstateIndex(id);
                if (i < 0) { errors.Add($"{who}: unknown estate '{id}' (known: {string.Join(", ", EstateIds)})"); continue; }
                if (!(v >= 0) || !double.IsFinite(v)) errors.Add($"{who}: estate '{id}' vote must be zero or more");
                else k.Votes[i] = v;
            }
            if (k.Votes.Sum() <= 0) errors.Add($"{who}: at least one estate must vote on lay grants");
            foreach (var id in k.EstateNames.Keys)
                if (EstateIndex(id) < 0) errors.Add($"{who}: estate_names: unknown estate '{id}'");
            if (k.Rule is not ("weighted" or "majority" or "all")) errors.Add($"{who}: rule must be weighted, majority or all (got '{k.Rule}')");
            if (k.Collector is not ("estates" or "crown" or "lords")) errors.Add($"{who}: collector must be estates, crown or lords (got '{k.Collector}')");
            Share($"kind '{k.Id}' depth", k.Depth);
            if (k.NoticeDays < 0 || k.SittingDaysMin < 1 || k.SittingDaysMax < k.SittingDaysMin) errors.Add($"{who}: need notice_days >= 0 and 1 <= sitting_days_min <= sitting_days_max");
            if (k.CollectionMonths < 1) errors.Add($"{who}: collection_months must be at least 1");
            k.ExemptClass = new bool[g.PopClasses.Count];
            foreach (var c in k.Exempt)
            {
                int i = g.PopClasses.IndexOf(c);
                if (i < 0) errors.Add($"{who}: exempt: unknown pop class '{c}'");
                else k.ExemptClass[i] = true;
            }
        }
        foreach (var f in a.Forms.All)
        {
            string who = $"{where}: form '{f.Id}'";
            if (f.Base is not ("output" or "heads")) errors.Add($"{who}: base must be output or heads (got '{f.Base}')");
            f.PerHead = f.Base == "heads";
            f.Weights = new double[g.PopClasses.Count + 1];
            foreach (var (id, v) in f.Classes)
            {
                int i = id == "lords" ? g.PopClasses.Count : g.PopClasses.IndexOf(id);
                if (i < 0) { errors.Add($"{who}: unknown pop class '{id}' (or 'lords')"); continue; }
                if (!(v >= 0) || !double.IsFinite(v)) errors.Add($"{who}: class '{id}' rate must be zero or more");
                else f.Weights[i] = v;
            }
            if (f.Weights.Sum() <= 0) errors.Add($"{who}: some class must pay it");
            if (f.Felt <= 0) errors.Add($"{who}: felt must be above zero");
            if (f.PerHead && f.Weights[g.PopClasses.Count] > 0) errors.Add($"{who}: a head tax cannot fall on the lords' income");
        }
        if (!a.Forms.All.Any(f => f.Clerical)) errors.Add($"{where}: forms: one form must be clerical (the clergy's tenth)");
        if (!a.Forms.All.Any(f => !f.Clerical)) errors.Add($"{where}: forms: at least one lay form is required");
        foreach (var id in RequiredGrievances)
            if (a.Grievances.IndexOf(id) < 0) errors.Add($"{where}: grievances: '{id}' is required (the code raises it)");
        foreach (var gr in a.Grievances.All)
        {
            gr.EstateMask = Mask($"{where}: grievance '{gr.Id}'", gr.Estates);
            Positive($"grievance '{gr.Id}' half_life_years", gr.HalfLifeYears);
        }
        foreach (var c in a.Concessions.All)
        {
            string who = $"{where}: concession '{c.Id}'";
            if (Array.IndexOf(Effects, c.Effect) < 0) errors.Add($"{who}: unknown effect '{c.Effect}' (known: {string.Join(", ", Effects)})");
            c.EstateMask = Mask(who, c.Estates);
            var idx = new List<int>();
            foreach (var gid in c.Answers)
            {
                int i = a.Grievances.IndexOf(gid);
                if (i < 0) errors.Add($"{who}: answers unknown grievance '{gid}'");
                else idx.Add(i);
            }
            c.AnswerIndex = idx.ToArray();
            foreach (var b in c.BrokenBy)
                if (Array.IndexOf(Breaks, b) < 0) errors.Add($"{who}: broken_by: unknown action '{b}' (known: {string.Join(", ", Breaks)})");
            if (c.Effect == "promise" && c.Years <= 0) errors.Add($"{who}: a promise needs years above zero");
            if (c.Effect == "privilege" && g.Privileges.IndexOf(c.Privilege) < 0) errors.Add($"{who}: unknown privilege '{c.Privilege}'");
            if (c.AiCost < 0) errors.Add($"{who}: ai_cost must be zero or more");
        }
        foreach (var t in g.RealmTypes.All)
            if (!string.IsNullOrEmpty(t.Assembly) && a.Kinds.IndexOf(t.Assembly) < 0)
                errors.Add($"realm type '{t.Id}': unknown assembly '{t.Assembly}' (known: {string.Join(", ", a.Kinds.All.Select(k => k.Id))})");
    }
}
