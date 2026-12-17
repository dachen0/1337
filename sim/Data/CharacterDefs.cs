using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Sim.State;

namespace Sim.Data;

/// <summary>
/// A character trait (common/traits). Effects as a ruler go through the modifier system with the source
/// "Ruler: &lt;name&gt;"; effects as a commander apply to the battles the character leads.
/// </summary>
public sealed class TraitDef : Def
{
    public string Description = "";
    /// <summary>personality (picked at majority), congenital (at birth), health (caught during life), injury (from battle).</summary>
    public string Kind = "personality";
    /// <summary>Country modifiers while the character rules as an adult.</summary>
    public Dictionary<string, double> Ruler = new();
    /// <summary>Battle modifiers while the character commands: combat_ability, army_morale.</summary>
    public Dictionary<string, double> Commander = new();
    /// <summary>Added to the character's skills (governance, leadership, statecraft).</summary>
    public Dictionary<string, int> Skills = new();
    /// <summary>Weights for later AI: ambition, greed, honour, piety (-1..1).</summary>
    public Dictionary<string, double> Personality = new();
    /// <summary>Multiplier on the yearly death hazard.</summary>
    public double Mortality = 1;
    /// <summary>Multiplier on the yearly chance of a birth (either spouse).</summary>
    public double Fertility = 1;
    /// <summary>Chance to be born with the trait.</summary>
    public double BirthChance;
    /// <summary>Weight when personality traits are picked at majority (0: never picked).</summary>
    public double AdultWeight;
    /// <summary>Yearly chance to gain the trait from <see cref="MinAge"/> on.</summary>
    public double YearlyChance;
    public int MinAge;
    /// <summary>Yearly chance to lose the trait again (0: permanent).</summary>
    public double RecoveryChance;
    /// <summary>The character cannot command armies.</summary>
    public bool PreventsCommand;
    /// <summary>Traits that cannot be held together with this one.</summary>
    public List<string> Opposites = new();

    [JsonIgnore] public int[] SkillBonus = new int[Skill.Count];

    public static readonly string[] Kinds = { "personality", "congenital", "health", "injury" };
    public static readonly string[] PersonalityKeys = { "ambition", "greed", "honour", "piety" };
    public static readonly string[] CommanderKeys = { ModKeys.CombatAbility, ModKeys.ArmyMorale };
}

/// <summary>One step of an age table: <see cref="Rate"/> applies from <see cref="Age"/> until the next step.</summary>
public sealed class AgeRate
{
    public int Age;
    public double Rate;
}

public sealed class MortalityTables
{
    /// <summary>Annual probability of dying at each age (life-table q), for men.</summary>
    public List<AgeRate> Male = new();
    public List<AgeRate> Female = new();
}

public sealed class MarriageRules
{
    /// <summary>First marriages happen at an age spread evenly over [min, max] (when a partner is found).</summary>
    public int MaleMinAge = 19, MaleMaxAge = 23, FemaleMinAge = 15, FemaleMaxAge = 17;
    /// <summary>Yearly chance to marry for those still single after the max age.</summary>
    public double LateChance = 0.25;
    /// <summary>Oldest age at which anyone still marries for the first time.</summary>
    public int MaleLastAge = 50, FemaleLastAge = 35;
    /// <summary>
    /// Chance that a widow or widower under the age limit ever remarries (rolled when the spouse dies; the wedding
    /// follows at the next birthday). Widowers without a son remarry more readily.
    /// </summary>
    public double RemarryMale = 0.5, RemarryMaleNoSon = 0.8, RemarryFemale = 0.35;
    public int RemarryMaleMaxAge = 60, RemarryFemaleMaxAge = 45;
    /// <summary>Preferred age gap (husband older), in years.</summary>
    public int PreferredGap = 5;
    /// <summary>
    /// Men whose branch split from the house head's line more than this many generations up no longer marry in
    /// the model (the record stops following distant cadet branches).
    /// </summary>
    public int CadetGenerations = 3;
    /// <summary>Chance that a younger son who did not enter the church ever marries.</summary>
    public double YoungerSonMarries = 0.55;
    /// <summary>A husband may be at most this many years younger, or this many years older, than his wife.</summary>
    public int MaxYoungerHusband = 5, MaxOlderHusband = 25;
}

public sealed class ChurchRules
{
    /// <summary>Age at which younger children are given to the church (or not).</summary>
    public int DecisionAge = 12;
    /// <summary>Share of sons with a living elder brother who enter the church.</summary>
    public double YoungerSonShare = 0.30;
    /// <summary>Share of daughters with a living elder sister who enter the church.</summary>
    public double YoungerDaughterShare = 0.15;
    /// <summary>
    /// Large houses place more children in the church: above this many living members the shares grow by
    /// <see cref="Crowding"/> per house-size multiple (keeps the tracked population bounded).
    /// </summary>
    public int HouseSize = 24;
    public double Crowding = 1.0;
    public double MaxShare = 0.9;
}

public sealed class SkillDef
{
    public string Name = "";
    public string Description = "";
    /// <summary>Country modifiers per point above (or below) the average, for an adult ruler or a regent.</summary>
    public Dictionary<string, double> RulerPerPoint = new();
    /// <summary>Battle modifiers per point above (or below) the average, for a commander.</summary>
    public Dictionary<string, double> CommanderPerPoint = new();
}

public sealed class SuccessionRules
{
    /// <summary>How many generations up the line of succession looks for collateral heirs (4: third cousins).</summary>
    public int MaxGenerations = 4;
    /// <summary>How many steps through the family tree the nearest-kin search goes.</summary>
    public int KinSearchDepth = 10;
    /// <summary>Chance of each law for countries the scenario does not set (male_preference, agnatic, elective).</summary>
    public Dictionary<string, double> LawWeights = new() { ["male_preference"] = 0.6, ["agnatic"] = 0.25, ["elective"] = 0.15 };
    /// <summary>Electors' preference for the ruling house, in skill points.</summary>
    public double ElectiveHouseBonus = 2;
    /// <summary>Elective score for the strongest house of the realm's lords (scaled by its strength against the strongest).</summary>
    public double ElectivePower = 3;
    /// <summary>Elective score per standard deviation of statecraft (electors' bargaining, not ability).</summary>
    public double ElectiveStatecraft = 0.5;
}

public sealed class CommanderRules
{
    public int MaxAge = 65;
    /// <summary>Share of its men a side loses in a full pitched battle; smaller fights scale the risks below down.</summary>
    public double PitchedBattleLosses = 0.3;
    /// <summary>Chance a commander is killed when his side loses a battle, wins it, or his army is destroyed.</summary>
    public double DeathLoser = 0.08, DeathWinner = 0.02, DeathRouted = 0.25;
    /// <summary>Chance a surviving commander is wounded when his side loses or wins.</summary>
    public double WoundLoser = 0.15, WoundWinner = 0.06;
    /// <summary>Share of wounds that maim.</summary>
    public double MaimShare = 0.25;
    public string WoundTrait = "wounded";
    public string MaimTrait = "maimed";
}

public sealed class GenerationRules
{
    /// <summary>Years of family history simulated before the start date, so houses begin with grown family trees.</summary>
    public int PrehistoryYears = 60;
    /// <summary>Age range of the ruler who founds a generated house.</summary>
    public int FounderMinAge = 20, FounderMaxAge = 45;
    /// <summary>Skills: mean, spread and the weight of the parents' average.</summary>
    public double SkillMean = 5, SkillSpread = 2, SkillHeritability = 0.3;
    public int SkillMax = 10;
    /// <summary>Chance that a son is named after a grandfather or his father, a daughter after a grandmother or her mother.</summary>
    public double FamilyNameChance = 0.6;
}

/// <summary>
/// Demography and character rules (common/characters/*.json, merged by top-level key like defines).
/// Defaults here equal the base game's file.
/// </summary>
public sealed class CharacterRules
{
    /// <summary>Age of majority: rulers younger than this have a regent; adults can command and marry.</summary>
    public int MajorityAge = 16;
    public MortalityTables Mortality = new();
    /// <summary>Annual probability that a layman dies violently (feuds, tournaments, executions), by age; battles are separate.</summary>
    public List<AgeRate> ViolenceMale = new();
    /// <summary>Annual probability that a ruler is murdered.</summary>
    public double Regicide = 0.005;
    /// <summary>Probability that a mother dies in childbirth, per birth.</summary>
    public double MaternalDeath = 0.013;
    /// <summary>Probability that a marriage stays childless (a sterile couple).</summary>
    public double SterileCouple = 0.13;
    /// <summary>Marital fertility: yearly chance of a live birth by the wife's age.</summary>
    public List<AgeRate> Fertility = new();
    public double MaleBirthShare = 0.512;
    public int MinBirthIntervalDays = 330;
    /// <summary>A child can be born this many days after its father's death.</summary>
    public int PosthumousBirthDays = 280;
    public MarriageRules Marriage = new();
    public ChurchRules Church = new();
    public Dictionary<string, SkillDef> Skills = new();
    /// <summary>Personality traits picked at majority.</summary>
    public int PersonalityTraits = 2;
    /// <summary>Country modifiers while a minor rules.</summary>
    public Dictionary<string, double> Regency = new();
    public SuccessionRules Succession = new();
    public CommanderRules Commanders = new();
    public GenerationRules Generation = new();

    [JsonIgnore] public SkillDef[] SkillList = Array.Empty<SkillDef>();

    public double MortalityAt(bool female, int age) => Lookup(female ? Mortality.Female : Mortality.Male, age);
    public double ViolenceAt(int age) => Lookup(ViolenceMale, age);
    public double FertilityAt(int age) => Lookup(Fertility, age);

    static double Lookup(List<AgeRate> table, int age)
    {
        double r = 0;
        foreach (var s in table)
        {
            if (s.Age > age) break;
            r = s.Rate;
        }
        return r;
    }
}

// ---------------------------------------------------------------------- scenario (history/characters.json)

/// <summary>
/// Optional history/characters.json: houses, characters and rulers a scenario or mod defines explicitly.
/// Countries it does not give a ruler get a generated house.
/// </summary>
public sealed class CharacterScenario
{
    public Dictionary<string, HouseSetup> Houses = new();
    public Dictionary<string, CharacterSetup> Characters = new();
    /// <summary>By country tag.</summary>
    public Dictionary<string, RealmSetup> Countries = new();
}

public sealed class HouseSetup
{
    public string Name = "";
    public string Culture = "";
    public string Religion = "";
    /// <summary>Tag of the realm the house belongs to.</summary>
    public string Country = "";
}

public sealed class CharacterSetup
{
    public string Name = "";
    public string? House;
    public bool Female;
    public string Birth = "";
    public string? Death;
    public string? Father;
    public string? Mother;
    public string? Spouse;
    /// <summary>Defaults to the house's culture and religion.</summary>
    public string? Culture;
    public string? Religion;
    /// <summary>Tag of the realm the character lives in; defaults to the house's.</summary>
    public string? Country;
    public Dictionary<string, int> Skills = new();
    public List<string> Traits = new();
    public bool Church;
}

public sealed class RealmSetup
{
    /// <summary>Character id (in this file) of the ruler at the start date.</summary>
    public string? Ruler;
    /// <summary>male_preference, agnatic or elective.</summary>
    public string? Succession;
    /// <summary>
    /// Generate the ruling house as for any country, then put the named ruler in the place of the generated one: the
    /// ruler's house takes the generated house (renamed), the ruler becomes the generated ruler's child (or sibling)
    /// where the ages allow, and the generated ruler dies just before the start. The rest of the court stays generated.
    /// </summary>
    public bool GeneratedCourt;
    /// <summary>The ruler's regnal number at the start (e.g. 3 for Edward III); counted from the realm's reigns if absent.</summary>
    public int? Regnal;
    /// <summary>Rulers of each name before the start (see Country.RegnalBefore); the scenario ruler is not counted.</summary>
    public Dictionary<string, int>? RegnalBefore;
    /// <summary>The gazetteer's own word for the succession (lineage, rotation, tanistry, designation...), when it is not
    /// one of the game's laws as written (Lineage.cs reads it with lineage_enabled).</summary>
    public string? Recorded;
    /// <summary>The gazetteer's lineage object (docs/design/orders.md §4), as written.</summary>
    public LineageSetup? Lineage;
}

/// <summary>A gazetteer's <c>lineage</c> object: descent, the base ancestor, depth, electors, houses and turn.</summary>
public sealed class LineageSetup
{
    public string? Descent;
    public string? Ancestor;
    public int? Depth;
    public string? Electors;
    public List<string>? Council;
    public List<string>? Houses;
    public string? Turn;
    public string? Heir;
    public int? Eligible;
    public bool? Confined;
}

/// <summary>Loading and validation of character content (traits are a normal registry in <see cref="GameData"/>).</summary>
public static class CharacterData
{
    public static readonly string[] LawIds = { "male_preference", "agnatic", "elective" };

    public static SuccessionLaw ParseLaw(string id) => (SuccessionLaw)Array.IndexOf(LawIds, id);
    public static string LawId(SuccessionLaw law) => LawIds[(int)law];

    public static string LawName(SuccessionLaw law) => law switch
    {
        SuccessionLaw.Agnatic => "Agnatic primogeniture",
        SuccessionLaw.Elective => "Elective monarchy",
        SuccessionLaw.Lineage => "Succession in the lineage",
        _ => "Male-preference primogeniture",
    };

    public static string LawExplanation(SuccessionLaw law) => law switch
    {
        SuccessionLaw.Agnatic =>
            "The eldest son inherits, then his line; then the ruler's brothers and their lines, and so on. " +
            "Women can neither inherit nor pass on a claim. If no man of the male line is left, the nearest kin takes the crown.",
        SuccessionLaw.Elective =>
            "On the ruler's death the great men of the realm elect an adult layman of the ruling house or of another house " +
            "of the realm, favouring the ruling house and the able. If nobody can be elected, the nearest kin succeeds.",
        SuccessionLaw.Lineage =>
            "Every grown man of the lineage within a few generations of its ancestor has a right: brothers and cousins as well " +
            "as sons. The kin, a council or the overlord choose among them, the nearest and most senior first, and the " +
            "crown may turn among the branches. A rival with a near claim needs no other cause to contest the choice.",
        _ =>
            "The eldest son inherits, then his line; daughters come after all their brothers. " +
            "Then the ruler's siblings and their lines, in the same order. Minors inherit and rule under a regent.",
    };

    public static CharacterRules LoadRules(IDataSource src, List<string> errors)
    {
        var merged = new JsonObject();
        foreach (var file in src.List("common/characters", ".json"))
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
        try { return merged.Deserialize<CharacterRules>(Json.Data) ?? new CharacterRules(); }
        catch (JsonException e) { errors.Add($"common/characters: {e.Message}"); return new CharacterRules(); }
    }

    public static CharacterScenario LoadScenario(IDataSource src, List<string> errors)
    {
        const string path = "history/characters.json";
        if (!src.Exists(path)) return new CharacterScenario();
        try { return JsonSerializer.Deserialize<CharacterScenario>(src.ReadText(path), Json.Data) ?? new(); }
        catch (JsonException e) { errors.Add($"{src.Origin(path)}: {e.Message}"); return new CharacterScenario(); }
    }

    public static void Validate(GameData g, List<string> errors)
    {
        var r = g.Characters;
        void CheckMods(string what, Dictionary<string, double> mods)
        {
            foreach (var k in mods.Keys)
                if (!ModKeys.All.Contains(k))
                    errors.Add($"{what}: unknown modifier '{k}'. Known: {string.Join(", ", ModKeys.All.Order())}");
        }
        void CheckCommander(string what, Dictionary<string, double> mods)
        {
            foreach (var k in mods.Keys)
                if (!TraitDef.CommanderKeys.Contains(k))
                    errors.Add($"{what}: '{k}' has no effect on a commander. Known: {string.Join(", ", TraitDef.CommanderKeys)}");
        }
        void CheckChance(string what, double v)
        {
            if (!(v >= 0 && v <= 1)) errors.Add($"{what}: must be a probability between 0 and 1 (got {v})");
        }
        void CheckTable(string what, List<AgeRate> t)
        {
            if (t.Count == 0) { errors.Add($"{what}: the table is empty"); return; }
            if (t[0].Age != 0) errors.Add($"{what}: the first step must be at age 0");
            for (int i = 0; i < t.Count; i++)
            {
                CheckChance($"{what} at age {t[i].Age}", t[i].Rate);
                if (i > 0 && t[i].Age <= t[i - 1].Age) errors.Add($"{what}: ages must increase (age {t[i].Age} after {t[i - 1].Age})");
            }
        }

        // Traits.
        foreach (var t in g.Traits.All)
        {
            string who = $"trait '{t.Id}'";
            if (!TraitDef.Kinds.Contains(t.Kind)) errors.Add($"{who}: unknown kind '{t.Kind}'. Known: {string.Join(", ", TraitDef.Kinds)}");
            CheckMods($"{who} ruler", t.Ruler);
            CheckCommander($"{who} commander", t.Commander);
            t.SkillBonus = new int[Skill.Count];
            foreach (var (k, v) in t.Skills)
            {
                int i = Skill.IndexOf(k);
                if (i < 0) errors.Add($"{who}: unknown skill '{k}'. Known: {string.Join(", ", Skill.Ids)}");
                else t.SkillBonus[i] = v;
            }
            foreach (var k in t.Personality.Keys)
                if (!TraitDef.PersonalityKeys.Contains(k))
                    errors.Add($"{who}: unknown personality weight '{k}'. Known: {string.Join(", ", TraitDef.PersonalityKeys)}");
            if (t.Mortality < 0) errors.Add($"{who}: mortality must not be negative");
            if (t.Fertility < 0) errors.Add($"{who}: fertility must not be negative");
            CheckChance($"{who} birth_chance", t.BirthChance);
            CheckChance($"{who} yearly_chance", t.YearlyChance);
            CheckChance($"{who} recovery_chance", t.RecoveryChance);
            if (t.AdultWeight < 0) errors.Add($"{who}: adult_weight must not be negative");
            foreach (var o in t.Opposites)
                if (g.Traits.IndexOf(o) < 0) errors.Add($"{who}: unknown opposite trait '{o}'");
        }

        // Rules.
        const string rules = "common/characters";
        CheckTable($"{rules}: mortality.male", r.Mortality.Male);
        CheckTable($"{rules}: mortality.female", r.Mortality.Female);
        CheckTable($"{rules}: fertility", r.Fertility);
        CheckTable($"{rules}: violence_male", r.ViolenceMale);
        CheckChance($"{rules}: regicide", r.Regicide);
        CheckChance($"{rules}: sterile_couple", r.SterileCouple);
        CheckChance($"{rules}: maternal_death", r.MaternalDeath);
        CheckChance($"{rules}: male_birth_share", r.MaleBirthShare);
        if (r.MajorityAge < 1) errors.Add($"{rules}: majority_age must be at least 1");
        var m = r.Marriage;
        if (m.MaleMinAge > m.MaleMaxAge || m.FemaleMinAge > m.FemaleMaxAge) errors.Add($"{rules}: marriage min ages must not exceed max ages");
        if (m.MaleMinAge < 1 || m.FemaleMinAge < 1) errors.Add($"{rules}: marriage ages must be positive");
        CheckChance($"{rules}: marriage.late_chance", m.LateChance);
        CheckChance($"{rules}: marriage.younger_son_marries", m.YoungerSonMarries);
        if (m.CadetGenerations < 1) errors.Add($"{rules}: marriage.cadet_generations must be at least 1");
        CheckChance($"{rules}: marriage.remarry_male", m.RemarryMale);
        CheckChance($"{rules}: marriage.remarry_male_no_son", m.RemarryMaleNoSon);
        CheckChance($"{rules}: marriage.remarry_female", m.RemarryFemale);
        CheckChance($"{rules}: church.younger_son_share", r.Church.YoungerSonShare);
        CheckChance($"{rules}: church.younger_daughter_share", r.Church.YoungerDaughterShare);
        CheckChance($"{rules}: church.max_share", r.Church.MaxShare);
        CheckChance($"{rules}: commanders.pitched_battle_losses", r.Commanders.PitchedBattleLosses);
        if (r.Church.HouseSize < 1) errors.Add($"{rules}: church.house_size must be at least 1");
        r.SkillList = new SkillDef[Skill.Count];
        foreach (var (k, s) in r.Skills)
        {
            int i = Skill.IndexOf(k);
            if (i < 0) { errors.Add($"{rules}: unknown skill '{k}'. Skills are fixed by the code: {string.Join(", ", Skill.Ids)}"); continue; }
            r.SkillList[i] = s;
            if (string.IsNullOrEmpty(s.Name)) s.Name = GameData.Humanize(k);
            CheckMods($"{rules}: skill '{k}' ruler_per_point", s.RulerPerPoint);
            CheckCommander($"{rules}: skill '{k}' commander_per_point", s.CommanderPerPoint);
        }
        for (int i = 0; i < Skill.Count; i++) r.SkillList[i] ??= new SkillDef { Name = GameData.Humanize(Skill.Ids[i]) };
        CheckMods($"{rules}: regency", r.Regency);
        foreach (var (k, v) in r.Succession.LawWeights)
        {
            if (!LawIds.Contains(k)) errors.Add($"{rules}: succession.law_weights: unknown law '{k}'. Known: {string.Join(", ", LawIds)}");
            if (v < 0) errors.Add($"{rules}: succession.law_weights: '{k}' must not be negative");
        }
        if (r.Succession.LawWeights.Values.Sum() <= 0) errors.Add($"{rules}: succession.law_weights: at least one law needs a positive weight");
        var c = r.Commanders;
        foreach (var (k, v) in new[] { ("death_loser", c.DeathLoser), ("death_winner", c.DeathWinner), ("death_routed", c.DeathRouted),
                                       ("wound_loser", c.WoundLoser), ("wound_winner", c.WoundWinner), ("maim_share", c.MaimShare) })
            CheckChance($"{rules}: commanders.{k}", v);
        if (g.Traits.IndexOf(c.WoundTrait) < 0) errors.Add($"{rules}: commanders.wound_trait: unknown trait '{c.WoundTrait}'");
        if (g.Traits.IndexOf(c.MaimTrait) < 0) errors.Add($"{rules}: commanders.maim_trait: unknown trait '{c.MaimTrait}'");
        var gen = r.Generation;
        if (gen.FounderMinAge < r.MajorityAge || gen.FounderMinAge > gen.FounderMaxAge)
            errors.Add($"{rules}: generation founder ages must be adult and min <= max");
        if (gen.PrehistoryYears < 0) errors.Add($"{rules}: generation.prehistory_years must not be negative");

        ValidateScenario(g, errors);
    }

    static void ValidateScenario(GameData g, List<string> errors)
    {
        var sc = g.ScenarioCharacters;
        const string file = "history/characters.json";
        var tags = new HashSet<string>(g.Scenario.Countries.Select(x => x.Tag));
        int start;
        try { start = Date.Parse(g.Scenario.StartDate).Days; } catch (Exception) { return; }

        int? ParseDate(string what, string? s)
        {
            if (s == null) return null;
            try { return Date.Parse(s).Days; }
            catch (Exception) { errors.Add($"{file}: {what}: bad date '{s}'"); return null; }
        }

        foreach (var (id, h) in sc.Houses)
        {
            string who = $"{file}: house '{id}'";
            if (string.IsNullOrEmpty(h.Name)) h.Name = GameData.Humanize(id);
            if (g.Cultures.IndexOf(h.Culture) < 0) errors.Add($"{who}: unknown culture '{h.Culture}'");
            if (g.Religions.IndexOf(h.Religion) < 0) errors.Add($"{who}: unknown religion '{h.Religion}'");
            if (!tags.Contains(h.Country)) errors.Add($"{who}: unknown country '{h.Country}'");
        }
        var spouseClaims = new Dictionary<string, string>();
        foreach (var (id, ch) in sc.Characters)
        {
            string who = $"{file}: character '{id}'";
            if (string.IsNullOrEmpty(ch.Name)) errors.Add($"{who}: needs a name");
            HouseSetup? house = null;
            if (ch.House != null && !sc.Houses.TryGetValue(ch.House, out house)) errors.Add($"{who}: unknown house '{ch.House}'");
            if (string.IsNullOrEmpty(ch.Birth)) errors.Add($"{who}: needs a birth date");
            int? birth = string.IsNullOrEmpty(ch.Birth) ? null : ParseDate($"character '{id}' birth", ch.Birth);
            int? death = ParseDate($"character '{id}' death", ch.Death);
            if (birth > start) errors.Add($"{who}: born after the start date");
            if (death != null && birth != null && death < birth) errors.Add($"{who}: dies before being born");
            if (death > start) errors.Add($"{who}: death date after the start date (deaths during the game are simulated)");
            if (ch.Culture != null && g.Cultures.IndexOf(ch.Culture) < 0) errors.Add($"{who}: unknown culture '{ch.Culture}'");
            if (ch.Religion != null && g.Religions.IndexOf(ch.Religion) < 0) errors.Add($"{who}: unknown religion '{ch.Religion}'");
            if (ch.Culture == null && house == null) errors.Add($"{who}: needs a culture (or a house to take it from)");
            if (ch.Religion == null && house == null) errors.Add($"{who}: needs a religion (or a house to take it from)");
            if (ch.Country != null && !tags.Contains(ch.Country)) errors.Add($"{who}: unknown country '{ch.Country}'");
            if (ch.Country == null && house == null) errors.Add($"{who}: needs a country (or a house to take it from)");
            foreach (var k in ch.Skills.Keys)
                if (Skill.IndexOf(k) < 0) errors.Add($"{who}: unknown skill '{k}'. Known: {string.Join(", ", Skill.Ids)}");
            foreach (var t in ch.Traits)
                if (g.Traits.IndexOf(t) < 0) errors.Add($"{who}: unknown trait '{t}'");
            void Parent(string role, string? pid, bool female)
            {
                if (pid == null) return;
                if (!sc.Characters.TryGetValue(pid, out var p)) { errors.Add($"{who}: unknown {role} '{pid}'"); return; }
                if (p.Female != female) errors.Add($"{who}: {role} '{pid}' must be {(female ? "female" : "male")}");
                int? pb = string.IsNullOrEmpty(p.Birth) ? null : ParseDate($"character '{pid}' birth", p.Birth);
                if (pb != null && birth != null && pb >= birth) errors.Add($"{who}: born before its {role} '{pid}'");
            }
            Parent("father", ch.Father, false);
            Parent("mother", ch.Mother, true);
            if (ch.Spouse != null)
            {
                if (!sc.Characters.TryGetValue(ch.Spouse, out var s)) errors.Add($"{who}: unknown spouse '{ch.Spouse}'");
                else if (s.Female == ch.Female) errors.Add($"{who}: spouse '{ch.Spouse}' must be of the other sex");
                else if (s.Spouse != null && s.Spouse != id) errors.Add($"{who}: spouse '{ch.Spouse}' is married to '{s.Spouse}'");
                else if (spouseClaims.TryGetValue(ch.Spouse, out var other)) errors.Add($"{who}: spouse '{ch.Spouse}' is also claimed by '{other}'");
                spouseClaims.TryAdd(ch.Spouse, id);
            }
        }
        foreach (var (tag, rs) in sc.Countries)
        {
            string who = $"{file}: country '{tag}'";
            if (!tags.Contains(tag)) errors.Add($"{who}: unknown country");
            if (rs.Succession != null && !LawIds.Contains(rs.Succession))
                errors.Add($"{who}: unknown succession law '{rs.Succession}'. Known: {string.Join(", ", LawIds)}");
            if (rs.Ruler == null) continue;
            if (!sc.Characters.TryGetValue(rs.Ruler, out var ruler)) { errors.Add($"{who}: unknown ruler '{rs.Ruler}'"); continue; }
            if (ruler.Death != null) errors.Add($"{who}: ruler '{rs.Ruler}' is dead at the start date");
            if (ruler.Church) errors.Add($"{who}: ruler '{rs.Ruler}' is in the church");
        }
        var rulers = sc.Countries.Values.Where(x => x.Ruler != null).GroupBy(x => x.Ruler).Where(x => x.Count() > 1);
        foreach (var dup in rulers) errors.Add($"{file}: character '{dup.Key}' rules more than one country");
    }
}
