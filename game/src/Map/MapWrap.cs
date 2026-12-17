using Godot;

namespace Game;

/// <summary>
/// The whole globe wraps east to west (<see cref="Sim.Map.MapData.WrapsX"/>, worlds/globe). The camera keeps its x
/// within [0, W) by whole map widths (<see cref="MapCamera"/>), so the view, at most one map wide, lies within
/// [-W/2, 3W/2]. The map sprite is drawn over [-W, 2W]; world-space layers draw each item a second time one map
/// width over, on the side the view can reach: an item west of the middle again at +W, one east of it again at -W
/// (<see cref="CopyOffsets(float, float)"/>). Screen-space layers place each point at its copy nearest the camera
/// (<see cref="NearCamera"/>). On maps that do not wrap every call here is the identity.
/// </summary>
public static class MapWrap
{
    /// <summary>The map's width in pixels when it wraps; 0 when it does not.</summary>
    public static float Width;
    public static bool On => Width > 0;

    static readonly float[] None = { 0f };
    static readonly float[] East = { 0f, 0f }, West = { 0f, 0f }, Both = { 0f, 0f, 0f };

    /// <summary>Where to draw an item spanning <paramref name="minX"/>..<paramref name="maxX"/> (map pixels): at 0 and at
    /// the copy the view can reach (both copies for an item across the middle).</summary>
    public static float[] CopyOffsets(float minX, float maxX)
    {
        if (!On) return None;
        float w = Width, mid = w / 2;
        if (minX < mid && maxX >= mid) { Both[1] = w; Both[2] = -w; return Both; }
        if (minX < mid) { East[1] = w; return East; }
        West[1] = -w;
        return West;
    }

    public static float[] CopyOffsets(float x) => CopyOffsets(x, x);

    /// <summary>A polyline's points moved by whole map widths so that each lies within half a width of the one
    /// before: a line across the seam crosses it instead of the whole map. In place; returns the array.</summary>
    public static Vector2[] Unwrap(Vector2[] pts)
    {
        if (!On) return pts;
        for (int i = 1; i < pts.Length; i++) pts[i].X = Near(pts[i].X, pts[i - 1].X);
        return pts;
    }

    /// <summary><paramref name="x"/> moved by whole map widths to within half a width of <paramref name="near"/>.</summary>
    public static float Near(float x, float near)
    {
        if (!On) return x;
        while (x - near > Width / 2) x -= Width;
        while (near - x > Width / 2) x += Width;
        return x;
    }

    /// <summary>A map point at its copy nearest the camera (for layers drawn in screen pixels).</summary>
    public static Vector2 NearCamera(Vector2 world) =>
        On && Main.I?.Camera != null ? new Vector2(Near(world.X, Main.I.Camera.Position.X), world.Y) : world;

    /// <summary>The bounds in x of a set of points.</summary>
    public static (float Min, float Max) XRange(Vector2[] pts)
    {
        float lo = float.MaxValue, hi = float.MinValue;
        foreach (var p in pts) { lo = Math.Min(lo, p.X); hi = Math.Max(hi, p.X); }
        return (lo, hi);
    }
}
