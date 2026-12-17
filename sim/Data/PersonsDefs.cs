using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Sim.State;

namespace Sim.Data;

/// <summary>
/// Rules of persons (docs/design/persons.md): aptitude, knowledge by field, languages, places, the career record and
/// ties, from common/persons/*.json (merged by top-level key, so a mod can override one block). Rates are yearly.
/// Every number carries its source in the data file.
/// </summary>
public sealed class PersonsRules
{
    /// <summary>Persons on: careers are recorded and knowledge computed (stage 0). Nothing reads them yet.</summary>
    public bool Enabled;
    /// <summary>
    /// Ties between persons formed, kept and inherited (stage 1; needs <see cref="Enabled"/>). Nothing reads them yet.
    /// Key <c>person_ties_enabled</c>, so that it cannot be taken for the realm's ties of homage and tribute
    /// (<c>realm_ties_enabled</c>, common/defines); the old key <c>ties_enabled</c> is still read from a file that sets
    /// it (<see cref="PersonsData.OldKeys"/>), for one version.
    /// </summary>
    [JsonPropertyName("person_ties_enabled")]
    public bool TiesEnabled;
    public AptitudeRules Aptitude = new();
    /// <summary>Per field id (war, law, accounts, letters).</summary>
    public Dictionary<string, FieldRules> Fields = new();
    public LanguageRules Languages = new();
    public PlaceRules Places = new();
    /// <summary>Use of each field in a full year of a kind of spell (0..1 per field): reign, regency, office_chancellor,
    /// office_treasurer, office_marshal, command, campaign, lordship, church, upbringing_court, upbringing_household, upbringing_home.</summary>
    public Dictionary<string, Dictionary<string, double>> Uses = new();
    public UpbringingRules Upbringing = new();
    public CareerRules Career = new();
    public StartRules Start = new();
    public TieRules Ties = new();

    /// <summary>Fields in <see cref="KnowledgeField"/> order (filled on load).</summary>
    [JsonIgnore] public FieldRules[] FieldList = Array.Empty<FieldRules>();
    /// <summary>Uses by spell id in <see cref="KnowledgeField"/> order (filled on load); missing ids use nothing.</summary>
    [JsonIgnore] public Dictionary<string, double[]> UseList = new();

    public double[] Use(string id) => UseList.TryGetValue(id, out var u) ? u : Zero;
    static readonly double[] Zero = new double[KnowledgeField.Count];
}

public sealed class AptitudeRules
{
    /// <summary>Regression of a child's aptitude on the midparent (narrow heritability).</summary>
    public double Heritability = 0.5;
    /// <summary>Aptitude lost per point (percent) of the coefficient of inbreeding.</summary>
    public double InbreedingPerPoint = 0.06;
    /// <summary>Generations of the pedigree searched for common ancestors (from the child).</summary>
    public int InbreedingGenerations = 5;
    /// <summary>λ: learning rate × (1 + λ·a).</summary>
    public double Learning = 0.35;
    /// <summary>μ: spread of a judgment × (1 − μ·a) (no consumer yet).</summary>
    public double Judgment = 0.08;
    /// <summary>|a| is clamped to this where it acts.</summary>
    public double Clamp = 2.5;
    /// <summary>The congenital traits that are tails of aptitude: added to a at birth.</summary>
    public Dictionary<string, double> Traits = new();
    /// <summary>For characters who existed before persons began (§11.1): a = this × the mean of the inborn skills' z.</summary>
    public double FromSkills = 0.5;
}

public sealed class FieldRules
{
    /// <summary>τ: years of full use that take a novice to 63% of the depth.</summary>
    public double Tau = 5;
    /// <summary>δ: yearly loss of the part above the floor in a year of disuse.</summary>
    public double Forget = 0.25;
    /// <summary>Floor F = min(floor_max, floor_base + floor_per_year × years of use), as a share of the peak.</summary>
    public double FloorBase = 0.5, FloorPerYear = 0.03, FloorMax = 0.8;
    /// <summary>The know-how practice whose depth caps learning and divides competence (technique.md); read when know-how
    /// is merged. Until then every depth is 1 (persons.md §2.2's fallback).</summary>
    public string Practice = "";
}

public sealed class LanguageRules
{
    public double Tau = 4;
    public double Forget = 0.25;
    public double FloorBase = 0.5, FloorPerYear = 0.03, FloorMax = 0.8;
    public int Max = 4;
    /// <summary>Gained only above this level counts as spoken in the panel (a working command).</summary>
    public double Shown = 0.2;
}

public sealed class PlaceRules
{
    /// <summary>Side of a region, km: a cell of the map by the province's centre, independent of how provinces are drawn.</summary>
    public double RegionKm = 400;
    public double GainResident = 0.2, GainCampaign = 0.1, LossAbsent = 0.05, Floor = 0.3;
    public int Max = 6;
}

public sealed class UpbringingRules
{
    /// <summary>Age from which a child's upbringing is recorded (to majority).</summary>
    public int FromAge = 7;
    /// <summary>Girls take no war from any host (pages and squires were boys).</summary>
    public bool GirlsNoWar = true;
}

public sealed class CareerRules
{
    /// <summary>Spells kept for a living person: beyond this, the oldest closed battles and sieges, then the oldest closed spells, are dropped.</summary>
    public int MaxSpells = 48;
    /// <summary>Spells kept when a person dies (the last ones).</summary>
    public int DeadKeep = 5;
}

/// <summary>Knowledge of characters who existed before persons began (§11.1).</summary>
public sealed class StartRules
{
    /// <summary>war from leadership, accounts from governance: L = base + per_point × (skill − pivot), clamped to 0..1.</summary>
    public double SkillBase = 0.1, SkillPerPoint = 0.1, SkillPivot = 3;
    /// <summary>law and letters by rank and age: rulers and regents, heads of houses (lords), other members, outsiders.</summary>
    public double LettersRuler = 0.5, LettersHead = 0.35, LettersMember = 0.3, LettersOther = 0.2;
    public double LawRuler = 0.3, LawHead = 0.2, LawMember = 0.1, LawOther = 0.05;
    /// <summary>Clerics: letters and law (canon) of a life in the Church.</summary>
    public double LettersChurch = 0.7, LawChurch = 0.4;
    /// <summary>Home region known at this level.</summary>
    public double HomePlace = 0.8;
}

public sealed class TieRules
{
    /// <summary>Years without contact after which a tie of each kind lapses (0: never while both live).</summary>
    public Dictionary<string, double> Lapse = new();
    /// <summary>Enmity's weight halves every this many years (it is dropped after three half-lives with no new wrong).</summary>
    public double EnmityHalfLife = 30;
    /// <summary>Inherited Service and Patron ties lapse after this many years unless the heir renews them with a favour.</summary>
    public double InheritedYears = 5;
    public int Cap = 32, CapGreat = 48;
    /// <summary>Most commanders on one side of a battle who form comrade ties with each other (k(k−1)/2 ties).</summary>
    public int BattleMax = 10;
}

public static class PersonsData
{
    /// <summary>
    /// Keys renamed, read under their old name from a file that has not changed yet (a mod written before), for one
    /// version: <c>ties_enabled</c> became <c>person_ties_enabled</c> (architecture stage 2). A file that sets both: the
    /// new key wins. Remove the entry at save format 19.
    /// </summary>
    public static readonly Dictionary<string, string> OldKeys = new() { ["ties_enabled"] = "person_ties_enabled" };

    public static PersonsRules LoadRules(IDataSource src, List<string> errors)
    {
        var merged = new JsonObject();
        foreach (var file in src.List("common/persons", ".json"))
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
                    string key = OldKeys.TryGetValue(kv.Key, out var now) && !obj.ContainsKey(now) ? now : kv.Key;
                    if (key != kv.Key || !OldKeys.ContainsKey(kv.Key)) merged[key] = kv.Value?.DeepClone();
                }
            }
            catch (JsonException e) { errors.Add($"{src.Origin(file)}: {e.Message}"); }
        }
        PersonsRules r;
        try { r = merged.Deserialize<PersonsRules>(Json.Data) ?? new PersonsRules(); }
        catch (JsonException e) { errors.Add($"common/persons: {e.Message}"); return new PersonsRules(); }
        r.FieldList = new FieldRules[KnowledgeField.Count];
        for (int f = 0; f < KnowledgeField.Count; f++)
            r.FieldList[f] = r.Fields.TryGetValue(KnowledgeField.Ids[f], out var fr) ? fr : new FieldRules();
        foreach (var (id, mix) in r.Uses)
        {
            var u = new double[KnowledgeField.Count];
            foreach (var (field, share) in mix)
            {
                int i = KnowledgeField.IndexOf(field);
                if (i < 0) errors.Add($"common/persons: uses.{id} names unknown field '{field}' (fields: {string.Join(", ", KnowledgeField.Ids)})");
                else u[i] = share;
            }
            r.UseList[id] = u;
        }
        return r;
    }

    /// <summary>Use ids the simulation reads (any other is an error, so a typo in a mod fails loudly).</summary>
    public static readonly string[] UseIds =
    {
        "reign", "regency", "office_chancellor", "office_treasurer", "office_marshal", "command", "campaign", "lordship", "church",
        "upbringing_court", "upbringing_household", "upbringing_home",
    };

    public static readonly string[] TieKindIds = { "upbringing", "companion", "service", "patron", "comrade", "godparent", "acquaintance", "enmity" };

    public static void Validate(GameData g, List<string> errors)
    {
        var r = g.Persons;
        const string at = "common/persons";
        void Share(string what, double v) { if (!(v >= 0 && v <= 1)) errors.Add($"{at}: {what} must be between 0 and 1 (got {v})"); }
        foreach (var id in r.Fields.Keys)
            if (KnowledgeField.IndexOf(id) < 0) errors.Add($"{at}: fields names unknown field '{id}' (fields: {string.Join(", ", KnowledgeField.Ids)})");
        for (int f = 0; f < KnowledgeField.Count; f++)
        {
            var fr = r.FieldList[f];
            string name = $"fields.{KnowledgeField.Ids[f]}";
            if (!(fr.Tau > 0)) errors.Add($"{at}: {name}.tau must be positive");
            Share($"{name}.forget", fr.Forget);
            Share($"{name}.floor_base", fr.FloorBase);
            Share($"{name}.floor_max", fr.FloorMax);
            if (fr.FloorPerYear < 0) errors.Add($"{at}: {name}.floor_per_year must not be negative");
        }
        foreach (var (id, u) in r.UseList)
        {
            if (Array.IndexOf(UseIds, id) < 0) errors.Add($"{at}: uses names unknown spell use '{id}' (uses: {string.Join(", ", UseIds)})");
            for (int f = 0; f < u.Length; f++) Share($"uses.{id}.{KnowledgeField.Ids[f]}", u[f]);
        }
        var a = r.Aptitude;
        if (!(a.Heritability >= 0 && a.Heritability < Math.Sqrt(2))) errors.Add($"{at}: aptitude.heritability must be in [0, 1.41)");
        if (a.InbreedingPerPoint < 0) errors.Add($"{at}: aptitude.inbreeding_per_point must not be negative");
        if (a.InbreedingGenerations < 2 || a.InbreedingGenerations > 8) errors.Add($"{at}: aptitude.inbreeding_generations must be 2..8");
        if (!(a.Clamp > 0) || a.Learning < 0 || a.Learning * a.Clamp >= 1) errors.Add($"{at}: aptitude.learning × aptitude.clamp must be in [0, 1) (learning never stops or reverses)");
        foreach (var t in a.Traits.Keys)
            if (!g.Traits.TryGet(t, out _)) errors.Add($"{at}: aptitude.traits names unknown trait '{t}'");
        var l = r.Languages;
        if (!(l.Tau > 0) || l.Max < 1 || l.Max > 8) errors.Add($"{at}: languages need tau > 0 and max 1..8");
        Share("languages.forget", l.Forget);
        var p = r.Places;
        if (!(p.RegionKm >= 50) || p.Max < 1 || p.Max > 16) errors.Add($"{at}: places need region_km ≥ 50 and max 1..16");
        Share("places.gain_resident", p.GainResident);
        Share("places.gain_campaign", p.GainCampaign);
        Share("places.loss_absent", p.LossAbsent);
        Share("places.floor", p.Floor);
        if (r.Upbringing.FromAge < 0 || r.Upbringing.FromAge >= g.Characters.MajorityAge) errors.Add($"{at}: upbringing.from_age must be below the majority age");
        if (r.Career.MaxSpells < 8 || r.Career.DeadKeep < 1 || r.Career.DeadKeep > r.Career.MaxSpells) errors.Add($"{at}: career needs max_spells ≥ 8 and 1 ≤ dead_keep ≤ max_spells");
        var t2 = r.Ties;
        foreach (var (k, v) in t2.Lapse)
        {
            if (Array.IndexOf(TieKindIds, k) < 0) errors.Add($"{at}: ties.lapse names unknown kind '{k}' (kinds: {string.Join(", ", TieKindIds)})");
            if (v < 0) errors.Add($"{at}: ties.lapse.{k} must not be negative");
        }
        if (t2.Cap < 4 || t2.CapGreat < t2.Cap) errors.Add($"{at}: ties need cap ≥ 4 and cap_great ≥ cap");
        if (t2.BattleMax < 2) errors.Add($"{at}: ties.battle_max must be at least 2");
        if (!(t2.EnmityHalfLife > 0) || t2.InheritedYears < 0) errors.Add($"{at}: ties need enmity_half_life > 0 and inherited_years ≥ 0");
        if (r.TiesEnabled && !r.Enabled) errors.Add($"{at}: person_ties_enabled needs enabled");
    }
}
