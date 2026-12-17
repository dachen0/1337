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
    /// <summary>True latitude and longitude of the province's label point, for worlds drawn from real geography
    /// (written by earthgen). Either every province has them or none; without them latitude comes from the map row.</summary>
    public double? Lat;
    public double? Lon;

    [JsonIgnore] public int TerrainIndex = -1;
    [JsonIgnore] public int GoodsIndex = -1;
    [JsonIgnore] public uint Rgb;
    [JsonIgnore] public int Area;
    /// <summary>Point well inside the province (furthest from its border): used for tokens and labels.</summary>
    [JsonIgnore] public int CenterX, CenterY;
    [JsonIgnore] public int MinX, MinY, MaxX, MaxY;
    [JsonIgnore] public bool Coastal;
    /// <summary>Land no army can enter (terrain "impassable": wastelands on the earth map).</summary>
    [JsonIgnore] public bool Impassable;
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
    /// <summary>Every province has a true latitude and longitude (provinces.json lat/lon): latitude and distances
    /// come from them instead of map rows and pixels.</summary>
    public bool HasCoordinates;
    /// <summary>Map scale used to turn great-circle kilometres back into pixel units (defines campaign_km_per_pixel).</summary>
    public double KmPerPixel = 1.6;
    /// <summary>The map wraps east to west (the whole globe): column 0 follows the last column; adjacency crosses the
    /// seam, and no province spans it. From map/projection.json's "wraps".</summary>
    public bool WrapsX;
    public double MinMovementCost = 1;
    /// <summary>Identity of the province bitmap: a hash of its decoded content (size and pixels), so that it does not
    /// depend on how the PNG was compressed. Compression differs between builds of the .NET runtime (the bundled
    /// zlib-ng against a system zlib), and a hash of the file bytes made generated worlds, and every state hash
    /// taken from them, differ from one machine to the next.</summary>
    public string Hash = "";
    /// <summary>Hash of the PNG file's bytes: what <see cref="Hash"/> was before, kept so that saves and geography
    /// files that recorded it are still recognised.</summary>
    public string FileHash = "";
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

    /// <summary>Distance between two province centres in map pixels; on maps with true coordinates, the great-circle
    /// distance in kilometres divided by <see cref="KmPerPixel"/> (the projection's own scale varies by a few percent).</summary>
    public double CenterDistance(int a, int b)
    {
        if (HasCoordinates) return GreatCircleKm(a, b) / KmPerPixel;
        double dx = Provinces[a].CenterX - Provinces[b].CenterX, dy = Provinces[a].CenterY - Provinces[b].CenterY;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>Great-circle distance between two province centres (needs <see cref="HasCoordinates"/>).</summary>
    public double GreatCircleKm(int a, int b) =>
        GreatCircleKm(Provinces[a].Lat!.Value, Provinces[a].Lon!.Value, Provinces[b].Lat!.Value, Provinces[b].Lon!.Value);

    /// <summary>Great-circle distance in km between two points given in degrees.</summary>
    public static double GreatCircleKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double r = Math.PI / 180;
        double la1 = lat1 * r, la2 = lat2 * r, dl = (lon2 - lon1) * r;
        double h = Math.Sin((la2 - la1) / 2) * Math.Sin((la2 - la1) / 2) + Math.Cos(la1) * Math.Cos(la2) * Math.Sin(dl / 2) * Math.Sin(dl / 2);
        return 2 * 6371.0 * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }
}
