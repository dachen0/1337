using System.Text.Json;

namespace Sim.Generation.Earth;

/// <summary>
/// The earth map's projection. Stage 1 (worlds/earth): an equidistant conic on a sphere (true distances along meridians; along parallels
/// exact at the two standard parallels and within about 5% between 25° and 65° N), cut to a frame. Same formulas as
/// tools/earthgen/proj.py, which writes the parameters into the prepared layers' meta.json and map/projection.json.
/// Pixel (0, 0) is the north-west corner; pixel centres are at integer + 0.5. The whole globe (worlds/globe): Miller's
/// cylindrical projection, which wraps east to west (<see cref="Wraps"/>): x = R (lon - lon0), y = 1.25 R ln tan(π/4 +
/// 0.4 lat); the seam is the meridian lon0 - 180. Its scale varies with latitude (<see cref="KmPerPxAt"/>,
/// <see cref="Km2PerPxAt"/>); <see cref="KmPerPx"/> is the scale on the equator there.
/// </summary>
public sealed class EarthGrid
{
    public const double RadiusKm = 6371.0;
    public double Lon0, Lat1, Lat2, KmPerPx, XMin, YMax;
    public int Width, Height;
    public double West, East, South, North;
    /// <summary>Miller cylindrical (the whole globe); false: the equidistant conic of stage 1.</summary>
    public bool Miller;
    /// <summary>The map wraps east to west: column 0 follows column Width - 1.</summary>
    public bool Wraps => Miller;
    /// <summary>The scale varies over the map enough that pixel counts and pixel distances must be converted by row.</summary>
    public bool VariableScale => Miller;
    readonly double n, g;

    EarthGrid(double lon0, double kmPerPx, double xMin, double yMax, int width, int height, double west, double east, double south, double north)
    {
        Miller = true;
        Lon0 = lon0; KmPerPx = kmPerPx; XMin = xMin; YMax = yMax; Width = width; Height = height;
        West = west; East = east; South = south; North = north;
    }

    public EarthGrid(double lon0, double lat1, double lat2, double kmPerPx, double xMin, double yMax, int width, int height,
                     double west, double east, double south, double north)
    {
        Lon0 = lon0; Lat1 = lat1; Lat2 = lat2; KmPerPx = kmPerPx; XMin = xMin; YMax = yMax; Width = width; Height = height;
        West = west; East = east; South = south; North = north;
        double f1 = Lat1 * Math.PI / 180, f2 = Lat2 * Math.PI / 180;
        n = (Math.Cos(f1) - Math.Cos(f2)) / (f2 - f1);
        g = Math.Cos(f1) / n + f1;
    }

    public static EarthGrid FromJson(JsonElement e)
    {
        var x = e.GetProperty("extent");
        if (e.TryGetProperty("projection", out var pj) && pj.GetString() == "miller_cylindrical")
            return new EarthGrid(e.GetProperty("lon0").GetDouble(), e.GetProperty("km_per_pixel").GetDouble(), e.GetProperty("x_min_km").GetDouble(),
                e.GetProperty("y_max_km").GetDouble(), e.GetProperty("width").GetInt32(), e.GetProperty("height").GetInt32(),
                x.GetProperty("west").GetDouble(), x.GetProperty("east").GetDouble(), x.GetProperty("south").GetDouble(), x.GetProperty("north").GetDouble());
        return new EarthGrid(e.GetProperty("lon0").GetDouble(), e.GetProperty("lat1").GetDouble(), e.GetProperty("lat2").GetDouble(),
            e.GetProperty("km_per_pixel").GetDouble(), e.GetProperty("x_min_km").GetDouble(), e.GetProperty("y_max_km").GetDouble(),
            e.GetProperty("width").GetInt32(), e.GetProperty("height").GetInt32(),
            x.GetProperty("west").GetDouble(), x.GetProperty("east").GetDouble(), x.GetProperty("south").GetDouble(), x.GetProperty("north").GetDouble());
    }

    public (double X, double Y) ToPx(double lon, double lat)
    {
        if (Miller)
        {
            double dm = ((lon - Lon0 + 180) % 360 + 360) % 360 - 180;
            double xm = RadiusKm * dm * Math.PI / 180, ym = 1.25 * RadiusKm * Math.Log(Math.Tan(Math.PI / 4 + 0.4 * lat * Math.PI / 180));
            return ((xm - XMin) / KmPerPx, (YMax - ym) / KmPerPx);
        }
        double d = ((lon - Lon0 + 180) % 360 + 360) % 360 - 180;
        double rho = RadiusKm * (g - lat * Math.PI / 180);
        double th = n * d * Math.PI / 180;
        double X = rho * Math.Sin(th), Y = -rho * Math.Cos(th);
        return ((X - XMin) / KmPerPx, (YMax - Y) / KmPerPx);
    }

    public (double Lon, double Lat) ToLonLat(double px, double py)
    {
        if (Miller)
        {
            double xm = XMin + px * KmPerPx, ym = YMax - py * KmPerPx;
            double lon = ((Lon0 + xm / RadiusKm * 180 / Math.PI + 180) % 360 + 360) % 360 - 180;
            return (lon, (2.5 * Math.Atan(Math.Exp(0.8 * ym / RadiusKm)) - 0.625 * Math.PI) * 180 / Math.PI);
        }
        double X = XMin + px * KmPerPx, Y = YMax - py * KmPerPx;
        double rho = Math.Sqrt(X * X + Y * Y);
        double th = Math.Atan2(X, -Y);
        return (Lon0 + th / n * 180 / Math.PI, (g - rho / RadiusKm) * 180 / Math.PI);
    }

    /// <summary>Kilometres of ground a pixel spans at a latitude, east-west and north-south.</summary>
    public (double EastWest, double NorthSouth) KmPerPxAt(double lat)
    {
        if (!Miller) return (KmPerPx, KmPerPx);
        double f = lat * Math.PI / 180;
        return (KmPerPx * Math.Cos(f), KmPerPx * Math.Cos(0.8 * f));
    }

    /// <summary>Square kilometres of ground in one pixel at a latitude (the conic of stage 1: its nominal scale squared).</summary>
    public double Km2PerPxAt(double lat)
    {
        var (a, b) = KmPerPxAt(lat);
        return a * b;
    }

    /// <summary>Linear kilometres per pixel at a latitude for distances measured in pixels (the geometric mean of
    /// the two directions).</summary>
    public double LinearKmPerPxAt(double lat) => Miller ? Math.Sqrt(Km2PerPxAt(lat)) : KmPerPx;

    /// <summary>Scale along the parallel at a latitude (1 = true).</summary>
    public double ParallelScale(double lat)
    {
        if (Miller) return 1 / Math.Cos(lat * Math.PI / 180);
        double f = lat * Math.PI / 180;
        return n * (g - f) / Math.Cos(f);
    }

    public bool InsideExtent(double lon, double lat) => lon >= West && lon <= East && lat >= South && lat <= North;

    public static double GreatCircleKm(double lon1, double lat1, double lon2, double lat2)
    {
        double r = Math.PI / 180;
        double dl = (lat2 - lat1) * r, dn = (lon2 - lon1) * r;
        double a = Math.Sin(dl / 2) * Math.Sin(dl / 2) + Math.Cos(lat1 * r) * Math.Cos(lat2 * r) * Math.Sin(dn / 2) * Math.Sin(dn / 2);
        return 2 * RadiusKm * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }
}
