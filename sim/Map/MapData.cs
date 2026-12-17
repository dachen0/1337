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
    /// <summary>The land's true area in km² where the map draws it larger than it is: an island below the map's grain,
    /// whose footprint is a disc that can be seen and clicked (earthgen on the globe, map/islands.json). The area
    /// accessors (<see cref="MapData.AreaKm2"/>, <see cref="MapData.AreaUnits"/>) read it in place of the pixels; only
    /// on a map with a projection (map/projection.json), whose areas are already true.</summary>
    [JsonPropertyName("area_km2")] public double? AreaKm2;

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
    /// <summary>Longitude of the seam (the map's west edge) on a map that wraps.</summary>
    public double SeamLon;
    /// <summary>On a map whose scale varies by row (Miller cylindrical, the whole globe; map/projection.json), the true
    /// size of a pixel in each row: km² (<see cref="RowKm2"/>), km east-west and km north-south. Null on maps whose
    /// pixels count alike (the fictional world, the stage-1 conic): there areas and positions stay in pixels.</summary>
    public double[]? RowKm2, RowKmEW, RowKmNS;
    /// <summary>True area of each province in km² where <see cref="RowKm2"/> is known (summed over its pixels' rows, or
    /// the province's own <see cref="ProvinceDef.AreaKm2"/> where its footprint is drawn larger than the land).</summary>
    public double[]? TrueAreaKm2;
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

    // ------------------------------------------------------------------ true area and position (docs/design/earth.md, "Frame")

    /// <summary>The province's area in km²: its true area on a map whose scale varies (the globe), else its pixel
    /// count × <see cref="KmPerPixel"/>² (as callers computed it before; bit-identical there).</summary>
    public double AreaKm2(int p) => TrueAreaKm2 != null ? TrueAreaKm2[p] : Provinces[p].Area * (KmPerPixel * KmPerPixel);

    /// <summary>The province's area in pixels of the campaign scale, for comparing provinces (<see cref="MeanLandArea"/>
    /// is its mean over passable land): the pixel count where pixels count alike, else true km² / <see cref="KmPerPixel"/>².</summary>
    public double AreaUnits(int p) => TrueAreaKm2 != null ? TrueAreaKm2[p] / (KmPerPixel * KmPerPixel) : Provinces[p].Area;

    /// <summary>Latitude of the parallel along which <see cref="EastKm"/> measures on the globe.</summary>
    public const double EastKmLat = 40;

    /// <summary>
    /// The province's position east-west in km, for fields laid out in (km east, latitude) such as the climate grid:
    /// where pixels count alike, (label pixel column + 0.5) × <paramref name="kmPerPixel"/> (bit-identical to the
    /// callers' old arithmetic); on the globe, the true longitude east of the seam measured in km along the parallel
    /// <see cref="EastKmLat"/> (true there; 0.77 of the true distance on the equator, 1.5× it at 60°). On a map that
    /// wraps the coordinate runs from 0 at the seam to <see cref="EastKmSpan"/> back at the seam.
    /// </summary>
    public double EastKm(int p, double kmPerPixel) => RowKm2 == null || !HasCoordinates
        ? (Provinces[p].CenterX + 0.5) * kmPerPixel
        : ((Provinces[p].Lon!.Value - SeamLon) % 360 + 360) % 360 * EastKmPerDegree;

    /// <summary>
    /// The province's place on a plane of <paramref name="kmPerPixel"/> pixels, for noise and other fields sampled by
    /// position: where pixels count alike, its label pixel (bit-identical to reading CenterX and CenterY); on the globe,
    /// <see cref="EastKm"/> and the true km south of the pole, each ÷ <paramref name="kmPerPixel"/>, so a field tuned
    /// in regional pixels keeps its scale and shape at every latitude (it is cut at the seam, in the Bering Strait).
    /// </summary>
    public (double X, double Y) PlaneXY(int p, double kmPerPixel) => RowKm2 == null || !HasCoordinates
        ? (Provinces[p].CenterX, Provinces[p].CenterY)
        : (EastKm(p, kmPerPixel) / kmPerPixel, (90 - Provinces[p].Lat!.Value) * (Math.PI / 180 * 6371.0) / kmPerPixel);

    /// <summary>On the globe, the length of the <see cref="EastKm"/> axis once round (0 where the map does not wrap).</summary>
    public double EastKmSpan => RowKm2 != null && WrapsX ? 360 * EastKmPerDegree : 0;

    static readonly double EastKmPerDegree = Math.PI / 180 * 6371.0 * Math.Cos(EastKmLat * Math.PI / 180);

    /// <summary>
    /// Length of each province's border with each of its <see cref="ProvinceDef.Neighbors"/> in km: 4-connected pixel
    /// edges × π/4 (the mean overcount of a randomly oriented line) × km per pixel; straits 0. Where pixels count
    /// alike, integer edge counts × <see cref="KmPerPixel"/> × π/4 (bit-identical to FrontierShadow's old count);
    /// on the globe each edge at its row's true length, and the seam's edges counted.
    /// </summary>
    public double[][] NeighborBorderKm()
    {
        int n = Count, w = Width, h = Height;
        var px = Pixels;
        if (RowKm2 == null)
        {
            var counts = new int[n][];
            for (int p = 0; p < n; p++) counts[p] = new int[Provinces[p].Neighbors.Length];
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    int i = row + x, a = px[i];
                    if (x + 1 < w && px[i + 1] != a) CountInt(a, px[i + 1]);
                    if (y + 1 < h && px[i + w] != a) CountInt(a, px[i + w]);
                }
            }
            double km = KmPerPixel * Math.PI / 4;
            var result = new double[n][];
            for (int p = 0; p < n; p++) result[p] = counts[p].Select(c => c * km).ToArray();
            return result;

            void CountInt(int a, int b)
            {
                int ka = Array.IndexOf(Provinces[a].Neighbors, b), kb = Array.IndexOf(Provinces[b].Neighbors, a);
                if (ka >= 0) counts[a][ka]++;
                if (kb >= 0) counts[b][kb]++;
            }
        }
        var len = new double[n][];
        for (int p = 0; p < n; p++) len[p] = new double[Provinces[p].Neighbors.Length];
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            // An edge between columns runs north-south (one pixel's height); between rows, east-west (the width at
            // the boundary between the two rows, taken as the mean of theirs).
            double ns = RowKmNS![y] * Math.PI / 4, ew = (y + 1 < h ? (RowKmEW![y] + RowKmEW[y + 1]) / 2 : 0) * Math.PI / 4;
            for (int x = 0; x < w; x++)
            {
                int i = row + x, a = px[i];
                int east = x + 1 < w ? px[i + 1] : WrapsX ? px[row] : a;
                if (east != a) Add(a, east, ns);
                if (y + 1 < h && px[i + w] != a) Add(a, px[i + w], ew);
            }
        }
        return len;

        void Add(int a, int b, double km)
        {
            int ka = Array.IndexOf(Provinces[a].Neighbors, b), kb = Array.IndexOf(Provinces[b].Neighbors, a);
            if (ka >= 0) len[a][ka] += km;
            if (kb >= 0) len[b][kb] += km;
        }
    }

    /// <summary>Whether the province touches an edge of the map beyond which the world goes on (open ocean off a
    /// regional map): any edge where the map does not wrap; on the globe only the top and bottom rows.</summary>
    public bool TouchesOpenEdge(ProvinceDef pd) =>
        pd.MinY <= 0 || pd.MaxY >= Height - 1 || (!WrapsX && (pd.MinX <= 0 || pd.MaxX >= Width - 1));

    /// <summary>The province under a point in map pixels (fractional), or -1 off the map; on a map that wraps, x
    /// is taken round the globe (the front end draws copies of the map either side of the seam).</summary>
    public int ProvinceAtWrapped(double x, double y)
    {
        if (WrapsX && Width > 0) x = ((x % Width) + Width) % Width;
        return x < 0 || y < 0 || x >= Width || y >= Height ? -1 : Pixels[(int)y * Width + (int)x];
    }

    /// <summary>On a map that wraps, <paramref name="x"/> moved by whole map widths to lie within half a width of
    /// <paramref name="near"/> (so a line between two points crosses the seam rather than the whole map); else x.</summary>
    public double UnwrapX(double x, double near)
    {
        if (!WrapsX || Width <= 0) return x;
        while (x - near > Width / 2.0) x -= Width;
        while (near - x > Width / 2.0) x += Width;
        return x;
    }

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
