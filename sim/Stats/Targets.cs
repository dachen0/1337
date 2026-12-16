using System.Text.Json;
using System.Text.Json.Nodes;
using Sim.Data;

namespace Sim.Stats;

/// <summary>One research target for a metric (a row of data/plausibility/*.json).</summary>
public sealed class TargetDef
{
    /// <summary>Metric id reported by a collector, e.g. "econ.output_per_head".</summary>
    public string Id = "";
    /// <summary>Section of the report ("Economy", "Characters", ...).</summary>
    public string Group = "";
    public string Description = "";
    /// <summary>"share" values print as percentages; anything else prints as a number with the unit.</summary>
    public string Unit = "";
    public double? Target, Min, Max;
    public string Source = "";
    /// <summary>high, medium or low (the research's confidence; --strict fails only on high).</summary>
    public string Confidence = "low";
    /// <summary>For a metric no collector measures yet: what is needed to measure it.</summary>
    public string? Needs;
}

public enum Verdict { Ok, Low, High, NoData, NotMeasured, Info }

/// <summary>
/// The research targets: every .json file in data/plausibility/ (base data and mods), read in file-name order.
/// A row with the id of an earlier row replaces it in place; "settings" objects are merged key by key
/// (job_sectors entry by entry). So a system's agent or a mod adds its own file instead of editing 00_targets.json.
/// </summary>
public sealed class PlausibilityTargets
{
    public const string Dir = "plausibility";
    public static readonly string[] Confidences = { "high", "medium", "low" };

    public StatsSettings Settings = new();
    public List<TargetDef> Targets = new();
    public List<string> Files = new();

    sealed class FileDef
    {
        public JsonObject? Settings = null;
        public List<TargetDef> Targets = new();
    }

    public static PlausibilityTargets Load(IDataSource src, List<string> errors)
    {
        var result = new PlausibilityTargets();
        var settings = new JsonObject();
        var byId = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var file in src.List(Dir, ".json"))
        {
            result.Files.Add(src.Origin(file));
            FileDef? f;
            try { f = JsonSerializer.Deserialize<FileDef>(src.ReadText(file), Json.Data); }
            catch (JsonException e) { errors.Add($"{src.Origin(file)}: {e.Message}"); continue; }
            if (f == null) continue;
            if (f.Settings != null)
                foreach (var (key, value) in f.Settings)
                {
                    if (key == "job_sectors" && value is JsonObject add && settings[key] is JsonObject have)
                        foreach (var (job, sector) in add) have[job] = sector?.DeepClone();
                    else settings[key] = value?.DeepClone();
                }
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var t in f.Targets)
            {
                string where = $"{src.Origin(file)}: target '{t.Id}'";
                if (string.IsNullOrWhiteSpace(t.Id)) { errors.Add($"{src.Origin(file)}: a target has no id"); continue; }
                if (!seen.Add(t.Id)) errors.Add($"{where} is listed twice in the file");
                if (!Confidences.Contains(t.Confidence)) errors.Add($"{where}: confidence must be one of {string.Join(", ", Confidences)}");
                if (t.Min > t.Max) errors.Add($"{where}: min {t.Min} is above max {t.Max}");
                if (t.Target is double v && (v < t.Min || v > t.Max)) errors.Add($"{where}: target {v} is outside [{t.Min}, {t.Max}]");
                if (string.IsNullOrWhiteSpace(t.Group)) errors.Add($"{where}: no group");
                if ((t.Min != null || t.Max != null) && string.IsNullOrWhiteSpace(t.Source)) errors.Add($"{where}: a range needs a source");
                if (byId.TryGetValue(t.Id, out int i)) result.Targets[i] = t;
                else { byId[t.Id] = result.Targets.Count; result.Targets.Add(t); }
            }
        }
        try { result.Settings = settings.Deserialize<StatsSettings>(Json.Data) ?? new StatsSettings(); }
        catch (JsonException e) { errors.Add($"{Dir} settings: {e.Message}"); }
        return result;
    }

    /// <summary>
    /// Verdict for a metric's mean over seeds: inside [min, max] is ok; a metric no collector reports, or one a
    /// collector reports as not measurable in this build, is not measured; a measured metric with no value in any
    /// seed has no data; a row without a range is information only.
    /// </summary>
    public static Verdict Judge(TargetDef t, double? mean, bool reported, bool notMeasured)
    {
        if (!reported || notMeasured) return Verdict.NotMeasured;
        if (mean is not double v) return Verdict.NoData;
        if (t.Min == null && t.Max == null) return Verdict.Info;
        if (t.Min is double lo && v < lo) return Verdict.Low;
        if (t.Max is double hi && v > hi) return Verdict.High;
        return Verdict.Ok;
    }

    /// <summary>How far outside the range: relative to the nearest bound (0.5 = 50% beyond it).</summary>
    public static double? Deviation(TargetDef t, double v)
    {
        if (t.Min is double lo && v < lo) return lo != 0 ? (lo - v) / Math.Abs(lo) : null;
        if (t.Max is double hi && v > hi) return hi != 0 ? (v - hi) / Math.Abs(hi) : null;
        return 0;
    }
}
