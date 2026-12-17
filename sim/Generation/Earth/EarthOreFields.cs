using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Sim.Generation.Earth;

/// <summary>
/// Ore fields for an earth world (docs/design/money.md §6) from the world's "ore_fields" inputs (world.json earthgen),
/// in order: files of fields in the money agent's format, and "resources" for the gazetteer regions' deposits of gold
/// and silver (their resources_1337.json). The first field with an id wins, and a field lying within 100 km of an
/// earlier input's field of the same metal is left out (one deposit described twice). A field given by "at":
/// [lon, lat] is resolved to the nearest passable land province and written with "province"; so is one given by
/// "place" or "province" in a file of another world (the stage-1 earth's, whose names and ids are of its own map), by
/// that province's coordinates; one given by "place" or "province" in this world's own files passes through. Writes
/// common/ore_fields/00_fields.json (read by MoneyMines).
/// </summary>
public static class EarthOreFields
{
    /// <summary>The "ore_fields" entry that stands for the gazetteer regions' deposits.</summary>
    public const string ResourcesInput = "resources";
    const double SameDepositKm = 100;

    public static byte[]? Build(IReadOnlyList<string> inputs, string worldDir, List<EarthProvinceInfo> infos, IReadOnlyList<Sim.Map.ProvinceDef> defs,
        List<string> report, IReadOnlyDictionary<string, JsonObject>? resources = null)
    {
        var fields = new JsonObject();
        var placed = new List<(int Input, string Metal, double Lon, double Lat, string Id)>();
        for (int k = 0; k < inputs.Count; k++)
        {
            var path = inputs[k];
            JsonObject obj;
            (string World, Dictionary<string, (double, double)> ByName, Dictionary<int, (double, double)> ById)? other = null;
            if (path == ResourcesInput) obj = FromDeposits(resources, report);
            else
            {
                if (!File.Exists(path)) { report.Add($"ore fields: {path} not present (skipped)"); continue; }
                var node = JsonNode.Parse(File.ReadAllText(path), null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                if (node is not JsonObject o) throw new InvalidDataException($"{path}: expected an object of fields");
                obj = o;
                other = OtherWorldMap(path, worldDir);
            }
            foreach (var (id, f) in obj)
            {
                if (fields.ContainsKey(id) || f is not JsonObject field) continue;
                var copy = (JsonObject)field.DeepClone();
                (double Lon, double Lat)? at = null;
                if (copy["at"] is JsonArray a && a.Count == 2) at = (a[0]!.GetValue<double>(), a[1]!.GetValue<double>());
                else if (other != null)
                {
                    if (copy["place"] is JsonValue nv && nv.TryGetValue<string>(out var nm) && other.Value.ByName.TryGetValue(nm, out var c1)) at = c1;
                    else if (copy["place"] == null && copy["province"] is JsonValue pv && pv.TryGetValue<int>(out int pid) && other.Value.ById.TryGetValue(pid, out var c2)) at = c2;
                    else { report.Add($"ore field {id}: its place is not a land province of {other.Value.World}'s map (skipped)"); continue; }
                }
                string metal = copy["metal"]?.GetValue<string>() ?? "";
                if (at is var (lon, lat))
                {
                    var twin = placed.FirstOrDefault(q => q.Input != k && q.Metal == metal && EarthGrid.GreatCircleKm(lon, lat, q.Lon, q.Lat) < SameDepositKm);
                    if (twin.Metal != null)
                    {
                        // A deposit from a resources file has stylised tonnages: a hand-written field on it lends its own.
                        bool lend = inputs[twin.Input] == ResourcesInput && path != ResourcesInput && fields[twin.Id] is JsonObject tf;
                        if (lend)
                        {
                            var target = (JsonObject)fields[twin.Id]!;
                            foreach (var key in new[] { "peak_t", "shallow_t", "deep_t", "copper_t", "low_grade_t", "extracted_t" })
                                if (copy[key] != null && (key != "extracted_t" || target["known"]?.GetValue<bool>() != false)) target[key] = copy[key]!.DeepClone();
                            if (target["known"]?.GetValue<bool>() == false && copy["prior"] != null) target["prior"] = copy["prior"]!.DeepClone();
                            target["source"] = target["source"]!.GetValue<string>().Replace("tonnages stylised by earthgen [estimate]", $"tonnages from {id}: {copy["source"]?.GetValue<string>() ?? ""}");
                        }
                        report.Add(string.Create(CultureInfo.InvariantCulture,
                            $"ore field {id}: within {SameDepositKm:F0} km of {twin.Id}, an earlier input's {metal} field (left out{(lend ? "; its tonnages given to " + twin.Id : "")})"));
                        continue;
                    }
                    int best = -1; double bd = double.MaxValue;
                    foreach (var p in infos)
                    {
                        if (p.Sea || p.Lake || p.Waste) continue;
                        double d = EarthGrid.GreatCircleKm(lon, lat, p.Lon, p.Lat);
                        if (d < bd) { bd = d; best = p.Id; }
                    }
                    copy.Remove("at");
                    copy.Remove("place");
                    copy["province"] = best;
                    placed.Add((k, metal, lon, lat, id));
                    report.Add(string.Create(CultureInfo.InvariantCulture,
                        $"ore field {id}: ({lon}, {lat}) -> province {best} {defs[best].Name}, {bd:F0} km from its label point"));
                }
                fields[id] = copy;
            }
        }
        if (fields.Count == 0) return null;
        return Write(fields);
    }

    /// <summary>Fields from the gazetteer regions' deposits of gold and silver. The resources file gives where, whether
    /// worked and whether known, not how much: the tonnages are stylised by metal and state [estimate], to be replaced
    /// when a region writes them. "known": false deposits (nobody had found them) are present and unknown, with a
    /// prospecting prior.</summary>
    static JsonObject FromDeposits(IReadOnlyDictionary<string, JsonObject>? resources, List<string> report)
    {
        var o = new JsonObject();
        if (resources == null) return o;
        foreach (var (region, res) in resources.OrderBy(r => r.Key, StringComparer.Ordinal))
        {
            if (res["deposits"] is not JsonArray deps) continue;
            foreach (var d in deps.OfType<JsonObject>())
            {
                string kind = d["kind"]?.GetValue<string>() ?? "";
                if (kind is not ("gold" or "silver")) continue;
                if (d["lat"] is not JsonValue la || d["lon"] is not JsonValue lo) { report.Add($"ore fields: a {region} deposit without lat/lon (skipped)"); continue; }
                string name = d["name"]?.GetValue<string>() ?? "deposit";
                bool known = d["known"] is JsonValue kv && kv.TryGetValue<bool>(out bool kb) ? kb : true;
                string worked = d["worked"] is JsonValue wv ? (wv.TryGetValue<bool>(out bool wb) ? (wb ? "yes" : "no") : "unknown") : "unknown";
                bool silver = kind == "silver";
                // worked: tired workings with output; unworked or unknown: more left in the ground, little taken.
                double[] peak = silver ? (worked == "yes" ? [1, 4] : [2, 8]) : (worked == "yes" ? [0.05, 0.3] : [0.1, 0.5]);
                double[] shallow = silver ? [30, 120] : [3, 15], deep = silver ? [30, 120] : [5, 30], low = silver ? [30, 120] : [3, 15];
                double[] taken = !known ? [0, 0] : worked == "yes" ? (silver ? [20, 150] : [2, 15]) : (silver ? [0, 20] : [0, 3]);
                var f = new JsonObject
                {
                    ["name"] = name,
                    ["at"] = new JsonArray(lo.GetValue<double>(), la.GetValue<double>()),
                    ["metal"] = kind,
                    ["known"] = known,
                };
                if (!known) f["prior"] = 0.3;
                f["peak_t"] = new JsonArray(peak[0], peak[1]);
                f["shallow_t"] = new JsonArray(shallow[0], shallow[1]);
                f["deep_t"] = new JsonArray(deep[0], deep[1]);
                f["copper_t"] = new JsonArray(0, 0);
                f["low_grade_t"] = new JsonArray(low[0], low[1]);
                f["extracted_t"] = new JsonArray(taken[0], taken[1]);
                f["source"] = $"src/{region}/resources_1337.json: {name} (worked: {worked}; {(d["source"]?.GetValue<string>() ?? "no source")}); tonnages stylised by earthgen [estimate]";
                o[region + "_" + Slug(name)] = f;
            }
        }
        return o;
    }

    static string Slug(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsAsciiLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            else if (sb.Length > 0 && sb[^1] != '_') sb.Append('_');
        }
        return sb.ToString().Trim('_');
    }

    /// <summary>For a file inside another world's folder, that world's land provinces by name (unique names only) and
    /// by id, with their coordinates; null for this world's own files or a world without coordinates.</summary>
    static (string World, Dictionary<string, (double, double)> ByName, Dictionary<int, (double, double)> ById)? OtherWorldMap(string path, string worldDir)
    {
        string self = Path.GetFullPath(worldDir).TrimEnd(Path.DirectorySeparatorChar);
        for (var dir = Path.GetDirectoryName(Path.GetFullPath(path)); dir != null; dir = Path.GetDirectoryName(dir))
        {
            if (!File.Exists(Path.Combine(dir, "world.json"))) continue;
            if (string.Equals(dir.TrimEnd(Path.DirectorySeparatorChar), self, StringComparison.Ordinal)) return null;
            var file = Path.Combine(dir, "map", "provinces.json");
            if (!File.Exists(file)) return null;
            var defs = JsonSerializer.Deserialize<List<Sim.Map.ProvinceDef>>(File.ReadAllText(file), Json.Data) ?? new();
            var byName = new Dictionary<string, (double, double)>(StringComparer.Ordinal);
            var dup = new HashSet<string>(StringComparer.Ordinal);
            var byId = new Dictionary<int, (double, double)>();
            foreach (var d in defs)
            {
                if (d.Sea || d.Lat == null || d.Lon == null) continue;
                byId[d.Id] = (d.Lon.Value, d.Lat.Value);
                if (!byName.TryAdd(d.Name, (d.Lon.Value, d.Lat.Value))) dup.Add(d.Name);
            }
            foreach (var n in dup) byName.Remove(n);
            return byId.Count == 0 ? null : (Path.GetFileName(dir), byName, byId);
        }
        return null;
    }

    static byte[] Write(JsonObject fields)
    {
        var sb = new StringBuilder();
        sb.Append("// Generated by earthgen history from the world's ore_fields inputs (world.json): do not edit; edit the inputs.\n");
        sb.Append(fields.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        sb.Append('\n');
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}
