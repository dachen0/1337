using System.Text.Json.Serialization;

namespace Sim.Map;

/// <summary>
/// One entry of map/provinces.json. The serialised fields are content; the [JsonIgnore] ones are
/// computed from the province bitmap when the map loads.
/// </summary>
public sealed class ProvinceDef
{
    public int Id;
    public string Name = "";
    public string Color = "";
    public bool Sea;
    public string Terrain = "";
    public string? Goods;

    [JsonIgnore] public int TerrainIndex = -1;
    [JsonIgnore] public int GoodsIndex = -1;
    [JsonIgnore] public uint Rgb;
    [JsonIgnore] public int Area;
    /// <summary>Point well inside the province (furthest from its border): used for tokens and labels.</summary>
    [JsonIgnore] public int CenterX, CenterY;
    [JsonIgnore] public int MinX, MinY, MaxX, MaxY;
    [JsonIgnore] public bool Coastal;
    [JsonIgnore] public int[] Neighbors = Array.Empty<int>();
    /// <summary>Days to march from this province into Neighbors[i].</summary>
    [JsonIgnore] public float[] NeighborDays = Array.Empty<float>();
}

/// <summary>Extra connection that is not visible in the bitmap, e.g. a strait between two landmasses.</summary>
public sealed class AdjacencyDef
{
    public int From;
    public int To;
    public string Type = "strait";
}

public sealed class MapData
{
    public int Width, Height;
    /// <summary>Province index of every pixel, row-major.</summary>
    public ushort[] Pixels = Array.Empty<ushort>();
    public ProvinceDef[] Provinces = Array.Empty<ProvinceDef>();
    public List<AdjacencyDef> Straits = new();
    public double MeanLandArea = 1;
    public double MinMovementCost = 1;
    public string Hash = "";
    /// <summary>Climate, rivers, harbours, passes and town sites from the optional map/geography.json, or null.</summary>
    public GeographyData? Geography;
    /// <summary>Why the geography file was not used, if it was present but made for another map.</summary>
    public string? GeographyNote;

    public int Count => Provinces.Length;

    public int ProvinceAt(int x, int y) =>
        x < 0 || y < 0 || x >= Width || y >= Height ? -1 : Pixels[y * Width + x];

    public float EdgeDays(int from, int to)
    {
        var pd = Provinces[from];
        for (int k = 0; k < pd.Neighbors.Length; k++)
            if (pd.Neighbors[k] == to) return pd.NeighborDays[k];
        return 999f;
    }

    public bool AreNeighbors(int a, int b) => Array.IndexOf(Provinces[a].Neighbors, b) >= 0;

    public double CenterDistance(int a, int b)
    {
        double dx = Provinces[a].CenterX - Provinces[b].CenterX, dy = Provinces[a].CenterY - Provinces[b].CenterY;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
