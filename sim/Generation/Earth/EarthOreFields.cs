using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Sim.Generation.Earth;

/// <summary>
/// Ore fields for an earth world (docs/design/money.md §6) from the world's "ore_fields" inputs (world.json earthgen):
/// each file an object of fields in the money agent's format; the first field with an id wins. A field given by
/// "at": [lon, lat] is resolved to the nearest passable land province and written with "province"; so is one given by
/// "place" or "province" in a file of another world (the stage-1 earth's, whose names and ids are of its own map), by
/// that province's coordinates; one given by "place" or "province" in this world's own files passes through. Writes
/// common/ore_fields/00_fields.json (read by MoneyMines).
/// </summary>
public static class EarthOreFields
{
    public static byte[]? Build(IReadOnlyList<string> inputs, string worldDir, List<EarthProvinceInfo> infos, IReadOnlyList<Sim.Map.ProvinceDef> defs,
        List<string> report)
    {
        var fields = new JsonObject();
        foreach (var path in inputs)
        {
            if (!File.Exists(path)) { report.Add($"ore fields: {path} not present (skipped)"); continue; }
            var node = JsonNode.Parse(File.ReadAllText(path), null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (node is not JsonObject obj) throw new InvalidDataException($"{path}: expected an object of fields");
            var other = OtherWorldMap(path, worldDir);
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
                if (at is var (lon, lat))
                {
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
                    report.Add(string.Create(CultureInfo.InvariantCulture,
                        $"ore field {id}: ({lon}, {lat}) -> province {best} {defs[best].Name}, {bd:F0} km from its label point"));
                }
                fields[id] = copy;
            }
        }
        if (fields.Count == 0) return null;
        return Write(fields);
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
