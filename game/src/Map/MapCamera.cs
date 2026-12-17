using Godot;

namespace Game;

/// <summary>Pan (WASD, arrows, drag) and zoom (wheel, towards the cursor) over the map.</summary>
public partial class MapCamera : Camera2D
{
    public Vector2 MapSize = new(1000, 500);
    public float MinZoom = 0.1f, MaxZoom = 5f;
    const float KeyPanSpeed = 900f;

    /// <summary>Screen pixels along the left edge covered by a panel (the new-game menu): fitting and clamping keep the
    /// map in the rest of the screen. Zero in play. A view fitted to the old inset is fitted again to the new one.</summary>
    public float LeftInset
    {
        get => leftInset;
        set
        {
            bool fitted = Math.Abs(Zoom.X - MinZoom) < 1e-5f;
            leftInset = value;
            if (fitted) { Fit(); return; }
            MinZoom = FitZoom();
            if (Zoom.X < MinZoom) Zoom = new Vector2(MinZoom, MinZoom);
            ClampToMap();
        }
    }
    float leftInset;

    float FitZoom()
    {
        var vs = GetViewportRect().Size;
        return Math.Min((vs.X - leftInset) / MapSize.X, vs.Y / MapSize.Y);
    }

    public void Fit()
    {
        float z = FitZoom();
        MinZoom = z;
        Zoom = new Vector2(z, z);
        Position = MapSize / 2 - new Vector2(leftInset / 2 / z, 0);
    }

    public void ZoomAt(Vector2 screen, float factor)
    {
        var vs = GetViewportRect().Size;
        float z0 = Zoom.X;
        float z1 = Math.Clamp(z0 * factor, MinZoom, MaxZoom);
        var worldUnderCursor = Position + (screen - vs / 2) / z0;
        Position = worldUnderCursor - (screen - vs / 2) / z1;
        Zoom = new Vector2(z1, z1);
        ClampToMap();
    }

    public void Pan(Vector2 screenDelta)
    {
        Position -= screenDelta / Zoom.X;
        ClampToMap();
    }

    public void FocusOn(Vector2 world, float zoom = -1)
    {
        Position = world;
        if (zoom > 0) Zoom = new Vector2(Math.Clamp(zoom, MinZoom, MaxZoom), Math.Clamp(zoom, MinZoom, MaxZoom));
        ClampToMap();
    }

    public override void _Process(double delta)
    {
        if (GetViewport().GuiGetFocusOwner() is LineEdit) return;
        var dir = Vector2.Zero;
        if (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left)) dir.X -= 1;
        if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right)) dir.X += 1;
        if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up)) dir.Y -= 1;
        if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down)) dir.Y += 1;
        if (dir == Vector2.Zero) return;
        Position += dir.Normalized() * KeyPanSpeed * (float)delta / Zoom.X;
        ClampToMap();
    }

    /// <summary>Keeps the view over the map; centres it on an axis where the whole map fits on screen. On a map that
    /// wraps (<see cref="MapWrap"/>) x is not clamped but kept within [0, width) by whole map widths: the map is drawn
    /// either side of the seam, so the jump does not show.</summary>
    void ClampToMap()
    {
        var vs = GetViewportRect().Size;
        float shift = leftInset / 2 / Zoom.X; // from the screen's centre to the centre of the part left uncovered
        var half = new Vector2(vs.X - leftInset, vs.Y) / 2 / Zoom.X;
        float x = MapWrap.On ? ((Position.X + shift) % MapSize.X + MapSize.X) % MapSize.X
            : MapSize.X <= half.X * 2 ? MapSize.X / 2 : Math.Clamp(Position.X + shift, half.X, MapSize.X - half.X);
        float y = MapSize.Y <= half.Y * 2 ? MapSize.Y / 2 : Math.Clamp(Position.Y, half.Y, MapSize.Y - half.Y);
        Position = new Vector2(x - shift, y);
    }
}
