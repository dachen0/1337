using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sim.Generation.Earth;

/// <summary>
/// Placeholder peoples for land whose gazetteer region has not landed (worlds/globe/src/placeholders_1337.json):
/// broad areas, each with anchor points, a population total for 1337 with its range and source, and a culture and
/// religion. An area is active until the gazetteer folder it names (<see cref="Area.ReplacedBy"/>) exists; land no
/// gazetteer place reaches takes the nearest active area's anchor within reach. Such land becomes tribal
/// placeholder realms (tags Q..), listed by area in history/placeholders.json so a later gazetteer replaces them.
/// </summary>
public sealed class EarthPlaceholders
{
    public sealed class Area
    {
        public string Id = "";
        public string Name = "";
        /// <summary>The gazetteer region folder that replaces this area when it lands.</summary>
        public string ReplacedBy = "";
        public double PopulationK;
        public double[] RangeK = Array.Empty<double>();
        public double UrbanShare;
        public string Source = "";
        public string Culture = "";
        public string Religion = "";
        /// <summary>Farthest a province may lie from one of the anchors and still take this area (km).</summary>
        public double ReachKm = 1500;
        public double[][] Anchors = Array.Empty<double[]>();
        [JsonIgnore] public string RegionId => "ph_" + Id;
    }

    public List<GzNamed> Cultures = new();
    public List<GzNamed> Religions = new();
    public List<Area> Areas = new();

    static readonly JsonSerializerOptions Opts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        IncludeFields = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        PropertyNameCaseInsensitive = true,
    };

    public static EarthPlaceholders? Load(string path)
    {
        if (!File.Exists(path)) return null;
        try { return JsonSerializer.Deserialize<EarthPlaceholders>(File.ReadAllText(path), Opts); }
        catch (JsonException e) { throw new InvalidDataException($"{path}: {e.Message}", e); }
    }

    /// <summary>The areas whose gazetteer has not landed.</summary>
    public List<Area> Active(Gazetteer gz) => Areas.Where(a => !gz.Regions.Contains(a.ReplacedBy)).ToList();
}
