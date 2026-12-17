using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Sim.Data;

/// <summary>Know-how switch (data/common/defines/04_know_how.json).</summary>
public sealed partial class Defines
{
    /// <summary>Practices, advances and their effects (Technique.cs). Off: behaviour and saves exactly as without them.</summary>
    public bool KnowHowEnabled = true;
    /// <summary>Disease round two as a whole (docs/design/disease.md): false switches all five of its stages off.</summary>
    public bool DiseaseRoundTwoEnabled = true;
    /// <summary>Ships carry sickness along the sailings the simulation knows, not along every coast in range (DiseaseSailing.cs).</summary>
    public bool DiseaseSailedLinksEnabled = true;
    /// <summary>Overland loads carry sickness along the roads they take, not only to the neighbouring province (DiseaseTrodden.cs).</summary>
    public bool DiseaseTroddenLinksEnabled = true;
    public bool DiseaseTownCountryEnabled = true;
    public bool DiseaseCarrierEnabled = false;
}

/// <summary>
/// A practice (common/practices): a body of working knowledge such as founding, gunnery, cloth or book-keeping.
/// Every province has a depth in every practice, carried by its practitioners. Depth grows by doing (the activity
/// below), is capped by the practices it leans on, is learned from deeper places in contact (catching up), moves
/// with masters, and is lost when practitioners die, flee or go idle (docs/design/technique.md). There are no
/// dates in here: history calibrates the rates.
/// </summary>
public sealed class PracticeDef : Def
{
    public string Description = "";
    /// <summary>Grouping for the interface: arms, ships, metals, machines, crafts, farming, finance, learning, state, health.</summary>
    public string Field = "";
    /// <summary>Pop class whose people carry the practice (guilds, grievances, who is angered by a ban).</summary>
    public string Practitioners = "burghers";
    /// <summary>What exercises the practice in a province; the terms are summed (units are the practice's own).</summary>
    public List<ActivityTerm> Activity = new();
    /// <summary>Raw activity at which doing runs at half its full rate (activity / (activity + half)).</summary>
    public double ActivityHalf = 1;
    /// <summary>Depth at which the practice's effects are zero: about the typical depth of 1337, so the start keeps its calibration.</summary>
    public double Base = 1;
    /// <summary>Depth that is never lost: what everybody around knows.</summary>
    public double Floor = 0;
    /// <summary>Depth a year gained by full activity at depth 0 (learning by doing, pushing the frontier).</summary>
    public double Doing = 0.04;
    /// <summary>Diminishing returns: doing is multiplied by 1 / (1 + depth / diminish).</summary>
    public double Diminish = 4;
    /// <summary>Labour-saving practice: doing and catching up are multiplied by (wage index)^this. 0: wages do not matter.</summary>
    public double LabourSaving = 0;
    /// <summary>The practices this one leans on: its depth can exceed each of theirs by at most the value given.</summary>
    public Dictionary<string, double> LeansOn = new();
    /// <summary>Share of the gap to deeper places in contact closed per year at full absorption and contact weight 1.</summary>
    public double CatchUp = 0.05;
    /// <summary>Largest gap that counts when catching up (a far deeper place teaches no faster than a moderately deeper one).</summary>
    public double MaxGap = 2.5;
    /// <summary>Contact weights by route.</summary>
    public PracticeRoutes Routes = new();
    /// <summary>Products travel faster than skill: the depth a place can use is the best depth within trade reach minus this.</summary>
    public double ImportGap = 1;
    /// <summary>Share of depth above the floor lost per year where the practice is idle (scaled by 1 - activity).</summary>
    public double Forget = 0.01;
    /// <summary>Share of depth above the floor lost per unit share of the population lost suddenly (plague, famine).</summary>
    public double Fragility = 0.3;
    /// <summary>How hard guilds resist the practice going deeper (0..1): doing and catching up × (1 - this × guild strength).</summary>
    public double GuildResistance = 0;
    /// <summary>Spontaneous moves of masters and journeymen per year over the whole map.</summary>
    public double Masters = 4;
    /// <summary>Depth at the start of 1337.</summary>
    public PracticeStart Start = new();
    /// <summary>What depth does: modifiers through the existing systems, scaled continuously by depth.</summary>
    public List<PracticeEffect> Effects = new();
    /// <summary>The crown can buy the practice's products abroad (guns and gunners) for its armies, or null.</summary>
    public PracticeBuy? Buy;
    /// <summary>Pop class pleased when a ruler forbids the practice (scribes and ulama against print), or null.</summary>
    public string? BanPleases;

    [JsonIgnore] public int PractitionerClass = -1;
    [JsonIgnore] public int BanPleasesClass = -1;
    /// <summary>Resolved LeansOn: (practice index, lead).</summary>
    [JsonIgnore] public (int Practice, double Lead)[] Supports = Array.Empty<(int, double)>();
}

/// <summary>
/// One source of activity for a practice. <see cref="Kind"/> is one of: class (thousands of a pop class), jobs
/// (thousands of workers in job slots named in <see cref="Jobs"/>, in goods jobs of <see cref="Goods"/>, or in food
/// jobs if <see cref="Food"/>), buildings (number of the listed buildings, or of all if none listed), war (at the
/// capital of a realm at war: thousands of its men under arms, plus 2 per siege it is pressing), armies (thousands of
/// men in armies raised here; twice at war), sieges (1 while besieged here), income (at the capital: the crown's
/// monthly income in gold), debt (at the capital: the crown's debt in hundreds of gold), epidemic (thousands dead
/// here in an epidemic in the last ten years), pop (thousands of people).
/// </summary>
public sealed class ActivityTerm
{
    public string Kind = "class";
    public string? Class;
    public List<string> Jobs = new();
    public List<string> Goods = new();
    public bool Food;
    public List<string> Buildings = new();
    /// <summary>Only counts in coastal provinces.</summary>
    public bool Coastal;
    public double Weight = 1;

    public static readonly string[] Kinds = { "class", "jobs", "buildings", "war", "armies", "sieges", "income", "debt", "epidemic", "pop" };
    [JsonIgnore] public int ClassIndex = -1;
    [JsonIgnore] public int[] GoodsIndex = Array.Empty<int>();
    /// <summary>Index of <see cref="Kind"/> in <see cref="Kinds"/>.</summary>
    [JsonIgnore] public int KindId = -1;
}

/// <summary>Contact weights of the routes by which a practice is learned from deeper places.</summary>
public sealed class PracticeRoutes
{
    /// <summary>Land neighbours (per 1 / days of travel between their centres).</summary>
    public double Land = 1;
    /// <summary>Ports on the same and nearby seas (scaled by shipping).</summary>
    public double Sea = 1;
    /// <summary>The best place in the same realm (the court hires and moves its masters).</summary>
    public double Court = 0.5;
    /// <summary>The best place among people of the same culture (language: books, letters, apprentices).</summary>
    public double Culture = 0.2;
    /// <summary>The best place of an enemy at war (captured guns, deserters, imitation).</summary>
    public double War = 0;
}

/// <summary>
/// Depth at the start: level + activity × (activity share 0..1 at the start) + bumps around a few regional centres
/// (picked by start activity), smoothed over neighbours, then limited by the practices it leans on.
/// </summary>
public sealed class PracticeStart
{
    public double Level = 0.6;
    public double Activity = 1.0;
    public int Centres = 3;
    public double RadiusKm = 600;
    public double Bump = 0.8;
    public int Smooth = 2;
    /// <summary>Random scatter per province (uniform, ± this).</summary>
    public double Noise = 0.1;
    /// <summary>If above zero, depths are shifted so that the people-weighted mean in 1337 is this.</summary>
    public double Mean = 1.0;
}

/// <summary>
/// An effect of depth: <see cref="PerDepth"/> × (depth − base), clamped to [min, max]. Key is a modifier key
/// (<see cref="ModKeys"/>) or "job_output", which raises the output of the job slots matched by <see cref="Jobs"/>
/// (slot names), <see cref="Goods"/> (the province's goods job) or <see cref="Class"/>.
/// Scope: province (the depth there), realm (capacity-weighted mean over the realm), court (the capital), or army
/// (per army: the paymaster's capability, or where the men were raised).
/// </summary>
public sealed class PracticeEffect
{
    public string Key = "";
    public string Scope = "province";
    /// <summary>make (the skill of the people here) or use (what they can buy: max of making and the best within reach minus the import gap).</summary>
    public string Depth = "make";
    public double PerDepth;
    /// <summary>Depth at which the effect is zero; defaults to the practice's base.</summary>
    public double? Base;
    public double Min = -10;
    public double Max = 10;
    public List<string> Jobs = new();
    public List<string> Goods = new();
    public string? Class;
    /// <summary>For army scope: paymaster (what the crown can make in its realm or buy and afford) or raised (where the men came from).</summary>
    public string Army = "paymaster";

    public const string JobOutput = "job_output";
    public static readonly string[] Scopes = { "province", "realm", "court", "army" };
    [JsonIgnore] public int ClassIndex = -1;
    [JsonIgnore] public int[] GoodsIndex = Array.Empty<int>();
    [JsonIgnore] public double BaseDepth;
}

/// <summary>Buying a practice's products abroad for the crown's armies (guns with their gunners).</summary>
public sealed class PracticeBuy
{
    /// <summary>Gold a month per regiment per unit of depth bought above what the realm can make.</summary>
    public double CostPerRegiment = 0.02;
    public string Label = "";
}

/// <summary>
/// A named advance (common/advances): recognised in a province when its practices cross the required depths.
/// It is a description of where a place has got to, not an event with an origin: it can arise independently in
/// several places, and be lost again. It unlocks buildings there and goes in the messages.
/// </summary>
public sealed class AdvanceDef : Def
{
    public string Description = "";
    /// <summary>Practice id → depth needed.</summary>
    public Dictionary<string, double> Requires = new();
    /// <summary>Buildings that can only be built where the advance is recognised.</summary>
    public List<string> Unlocks = new();
    /// <summary>Only recognised in coastal provinces (ships, navigation).</summary>
    public bool Coastal;
    /// <summary>Only recognised in provinces with one of these goods (mines, furnaces); empty: anywhere.</summary>
    public List<string> Goods = new();
    /// <summary>Only recognised in provinces of these terrains; empty: anywhere.</summary>
    public List<string> Terrain = new();
    /// <summary>Only recognised in one of the world's larger towns: this share of the land provinces, most townspeople
    /// (burghers) first, ranked each new year; 0: anywhere. Public clocks and universities are town things.</summary>
    public double Town;
    /// <summary>What people began to do where it was first practised, for the chronicle ("fullers began to full cloth
    /// with water-driven hammers"): no inventors, no discoveries.</summary>
    public string Began = "";
    /// <summary>Calibration only (the CLI compares against it); the simulation never reads it.</summary>
    public int Historical;

    [JsonIgnore] public (int Practice, double Depth)[] Needs = Array.Empty<(int, double)>();
    [JsonIgnore] public int[] GoodsIndex = Array.Empty<int>();
    [JsonIgnore] public int[] TerrainIndex = Array.Empty<int>();
}

/// <summary>World-level parameters of know-how (common/practice_defines, merged by key like the defines).</summary>
public sealed class PracticeDefines
{
    /// <summary>Practices are stepped every this many months (staggered by practice index).</summary>
    public int StepMonths = 12;
    /// <summary>Land contact: a border between realms and between cultures multiplies it by these.</summary>
    public double BorderFactor = 0.6;
    public double CultureFactor = 0.8;
    /// <summary>Depth lost per sea zone crossed when ports learn from ports further away.</summary>
    public double SeaHopLoss = 0.4;
    public int SeaHops = 3;
    /// <summary>Absorption: catching up × (absorb_base + (1 - absorb_base) × activity share).</summary>
    public double AbsorbBase = 0.25;
    /// <summary>Wage index = (reference_crowding / (people / capacity))^wage_elasticity, clamped.</summary>
    public double ReferenceCrowding = 0.75;
    public double WageElasticity = 0.5;
    public double WageMin = 0.6, WageMax = 1.8;
    /// <summary>Thousands of burghers at which guilds are at full strength.</summary>
    public double GuildBurghers = 2.0;
    /// <summary>A province that lost at least this share of its people since the last check loses depth (fragility).</summary>
    public double PopLossThreshold = 0.02;
    /// <summary>Share of depth above the floor lost per year while a province is occupied by an enemy (sack, flight).</summary>
    public double OccupationLoss = 0.06;
    /// <summary>A practice is idle (and forgotten) only where its activity share is below this; busy places keep what they know.</summary>
    public double IdleBelow = 0.25;
    /// <summary>Masters: kilometres a day on the road; furthest move; share of the gap closed on arrival.</summary>
    public double MasterKmPerDay = 30;
    public double MasterRangeKm = 1200;
    public double MasterShare = 0.3;
    /// <summary>A province besieged, occupied, struck by an epidemic or banning the practice pushes this many times more masters out.</summary>
    public double RefugeePush = 4;
    /// <summary>Hiring masters: gold = base + per_gap × gap × (1 + km / 1000).</summary>
    public double HireBase = 15;
    public double HirePerGap = 25;
    /// <summary>Share of the gap a hired company of masters closes on arrival.</summary>
    public double HireShare = 0.5;
    /// <summary>Burghers' satisfaction in the province where foreign masters settle with privileges, and for how long.</summary>
    public double HireGrievance = -0.05;
    public int HireGrievanceYears = 10;
    /// <summary>Patents and monopolies: years, doing there ×, catching up from it in the realm ×, burghers' satisfaction in the realm.</summary>
    public int PatentYears = 10;
    public double PatentDoing = 1.5;
    public double PatentSpread = 0.5;
    public double PatentGrievance = -0.02;
    /// <summary>Guild policy: backing (+1) or breaking (-1) the guilds.</summary>
    public double BackGuildSatisfaction = 0.04;
    public double BreakGuildSatisfaction = -0.08;
    public double BackGuildResistance = 1.5;
    public double BreakGuildResistance = 0.4;
    public double BackGuildForget = 0.5;
    public double BreakGuildForget = 1.5;
    /// <summary>A forbidden practice: share of depth above the floor lost per year; satisfaction of practitioners and of those pleased.</summary>
    public double BanLoss = 0.08;
    public double BanAngers = -0.06;
    public double BanPleases = 0.03;
    /// <summary>Messages: an advance is common in a realm when this share of its people live where it is recognised.</summary>
    public double CommonShare = 0.5;
    /// <summary>A realm loses an advance only when no place in it is within this much depth of what it needs.</summary>
    public double LoseMargin = 0.15;
}

/// <summary>Loading and validation of practices and advances (called from <see cref="GameData.Load"/>).</summary>
public static class PracticeData
{
    public static PracticeDefines LoadDefines(IDataSource src, List<string> errors)
    {
        var merged = new JsonObject();
        foreach (var file in src.List("common/practice_defines", ".json"))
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
        try { return merged.Deserialize<PracticeDefines>(Json.Data) ?? new PracticeDefines(); }
        catch (JsonException e) { errors.Add($"common/practice_defines: {e.Message}"); return new PracticeDefines(); }
    }

    public static void Validate(GameData g, List<string> errors)
    {
        int Class(string who, string? id)
        {
            if (id == null) return -1;
            int i = g.PopClasses.IndexOf(id);
            if (i < 0) errors.Add($"{who}: unknown pop class '{id}'");
            return i;
        }
        int[] GoodsList(string who, List<string> ids)
        {
            var r = new int[ids.Count];
            for (int i = 0; i < ids.Count; i++)
            {
                r[i] = g.Goods.IndexOf(ids[i]);
                if (r[i] < 0) errors.Add($"{who}: unknown goods '{ids[i]}'");
            }
            return r;
        }
        foreach (var d in g.Practices.All)
        {
            string who = $"practice '{d.Id}'";
            d.PractitionerClass = Class(who + " practitioners", d.Practitioners);
            d.BanPleasesClass = Class(who + " ban_pleases", d.BanPleases);
            var sup = new List<(int, double)>();
            foreach (var (id, lead) in d.LeansOn)
            {
                int k = g.Practices.IndexOf(id);
                if (k < 0) errors.Add($"{who}: leans_on unknown practice '{id}'");
                else if (k == d.Index) errors.Add($"{who}: cannot lean on itself");
                else sup.Add((k, lead));
                if (lead < 0 || !double.IsFinite(lead)) errors.Add($"{who}: leans_on '{id}' must be zero or more");
            }
            d.Supports = sup.ToArray();
            foreach (var t in d.Activity)
            {
                string tw = $"{who} activity '{t.Kind}'";
                t.KindId = Array.IndexOf(ActivityTerm.Kinds, t.Kind);
                if (t.KindId < 0) errors.Add($"{tw}: kind must be one of {string.Join(", ", ActivityTerm.Kinds)}");
                if (t.Kind == "class" && t.Class == null) errors.Add($"{tw}: needs a class");
                t.ClassIndex = Class(tw, t.Class);
                t.GoodsIndex = GoodsList(tw, t.Goods);
                foreach (var b in t.Buildings)
                    if (g.Buildings.IndexOf(b) < 0) errors.Add($"{tw}: unknown building '{b}'");
                if (!double.IsFinite(t.Weight)) errors.Add($"{tw}: weight must be a number");
            }
            if (d.ActivityHalf <= 0) errors.Add($"{who}: activity_half must be above zero");
            if (d.Diminish <= 0) errors.Add($"{who}: diminish must be above zero");
            foreach (var (name, v) in new[] { ("doing", d.Doing), ("catch_up", d.CatchUp), ("forget", d.Forget), ("fragility", d.Fragility),
                         ("masters", d.Masters), ("max_gap", d.MaxGap), ("import_gap", d.ImportGap) })
                if (v < 0 || !double.IsFinite(v)) errors.Add($"{who}: {name} must be zero or more");
            if (d.GuildResistance is < 0 or > 1) errors.Add($"{who}: guild_resistance must be between 0 and 1");
            foreach (var e in d.Effects)
            {
                string ew = $"{who} effect '{e.Key}'";
                if (e.Key != PracticeEffect.JobOutput && !ModKeys.All.Contains(e.Key))
                    errors.Add($"{ew}: unknown key. Known: job_output, {string.Join(", ", ModKeys.All.Order())}");
                if (Array.IndexOf(PracticeEffect.Scopes, e.Scope) < 0) errors.Add($"{ew}: scope must be one of {string.Join(", ", PracticeEffect.Scopes)}");
                if (e.Depth is not ("make" or "use")) errors.Add($"{ew}: depth must be make or use");
                if (e.Army is not ("paymaster" or "raised")) errors.Add($"{ew}: army must be paymaster or raised");
                if (e.Key == PracticeEffect.JobOutput && e.Scope != "province") errors.Add($"{ew}: job_output works at province scope only");
                if (e.Scope == "army" && e.Key is not (ModKeys.CombatAbility or ModKeys.SiegeAbility or ModKeys.ArmyMorale))
                    errors.Add($"{ew}: army scope works for combat_ability, siege_ability and army_morale");
                if (e.Min > e.Max) errors.Add($"{ew}: min is above max");
                e.ClassIndex = Class(ew, e.Class);
                e.GoodsIndex = GoodsList(ew, e.Goods);
                e.BaseDepth = e.Base ?? d.Base;
            }
            if (d.Buy != null && d.Buy.CostPerRegiment < 0) errors.Add($"{who}: buy cost_per_regiment must be zero or more");
        }
        if (g.Practices.Count > 64) errors.Add("common/practices: at most 64 practices");
        // Cycles in leans_on are allowed (practices feed each other): caps are read from the depths before a step.
        foreach (var a in g.Advances.All)
        {
            string who = $"advance '{a.Id}'";
            if (a.Requires.Count == 0) errors.Add($"{who}: requires at least one practice");
            var needs = new List<(int, double)>();
            foreach (var (id, depth) in a.Requires)
            {
                int k = g.Practices.IndexOf(id);
                if (k < 0) errors.Add($"{who}: requires unknown practice '{id}'");
                else needs.Add((k, depth));
            }
            a.Needs = needs.ToArray();
            foreach (var b in a.Unlocks)
                if (g.Buildings.IndexOf(b) < 0) errors.Add($"{who}: unlocks unknown building '{b}'");
            a.GoodsIndex = GoodsList(who, a.Goods);
            a.TerrainIndex = a.Terrain.Select(t =>
            {
                int i = g.Terrains.IndexOf(t);
                if (i < 0) errors.Add($"{who}: unknown terrain '{t}'");
                return i;
            }).ToArray();
        }
        var pd = g.PracticeDefines;
        if (pd.StepMonths is < 1 or > 12) errors.Add("common/practice_defines: step_months must be 1..12");
        if (pd.WageMin <= 0 || pd.WageMax < pd.WageMin) errors.Add("common/practice_defines: need 0 < wage_min <= wage_max");
        if (pd.ReferenceCrowding <= 0 || pd.GuildBurghers <= 0 || pd.MasterKmPerDay <= 0)
            errors.Add("common/practice_defines: reference_crowding, guild_burghers and master_km_per_day must be above zero");
        if (pd.MasterShare is < 0 or > 1 || pd.HireShare is < 0 or > 1) errors.Add("common/practice_defines: master_share and hire_share must be 0..1");
    }
}
