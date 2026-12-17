using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Fleets on the map (docs/design/sea.md), a map layer registered in SeaUi.cs: a ship token in the owner's colour at the
/// fleet's sea zone, or just off the coast of the port it lies in; the hulls beside it, a red pennant and the men when
/// it carries soldiers; a dashed line along the course when it sails. In the Sea map mode also a ring at each commanded
/// zone in the commander's colour, and the piracy where it is above the usual. Drawn in map coordinates with sizes
/// scaled by the zoom (constant on screen), in every map mode while the sea is on, and redrawn only when the fleets, the
/// selection, the mode or the zoom change. It also takes the map clicks that concern fleets (before Main sees them):
/// a click on a token selects the fleet, a click while an order waits gives it, a right-click sends our selected fleet.
/// </summary>
public partial class FleetLayer : Node2D
{
    int seenVersion = -1, seenSelected = -2, seenPlayer = -2, seenDay = -1;
    float seenZoom = -1;
    string seenMode = "";
    Simulation? seenSim;

    // A left press this layer took (on a token, or while an order waits): its place, and whether it became a drag.
    bool pressed, dragged;
    Vector2 pressAt;

    /// <summary>Token centres (map coordinates) and fleet ids, as last drawn, for clicks.</summary>
    readonly List<(Vector2 At, int Id)> tokens = new();
    /// <summary>Per port: where its coast meets the sea towards its harbour zone, the way out, and the room to that zone's middle.</summary>
    readonly Dictionary<int, (Vector2 Coast, Vector2 Dir, float Room)> anchorages = new();

    float seenCameraX;
    const float Radius = 10; // screen pixels
    static readonly Color Ink = new(0.10f, 0.08f, 0.06f);
    static readonly Color Paper = new(0.96f, 0.93f, 0.85f);
    static readonly Color Pennant = new(0.86f, 0.18f, 0.14f);

    public override void _Process(double delta)
    {
        var main = Main.I;
        var sim = main.Sim;
        SeaUi.Watch();
        bool on = !main.InMenu && sim != null && sim.SeaOn;
        if (Visible != on) { Visible = on; QueueRedraw(); }
        if (!on) { tokens.Clear(); return; }
        float zoom = main.Camera.Zoom.X;
        // Soldiers aboard sicken daily, command fades: follow the days too, but no more than every few days.
        bool daysChanged = sim!.State.Day - seenDay >= 5 || sim.State.Day < seenDay;
        if (sim.FleetVersion != seenVersion || SeaUi.SelectedFleet != seenSelected || main.Player != seenPlayer || daysChanged
            || main.Map.ModeId != seenMode || !ReferenceEquals(sim, seenSim) || Math.Abs(zoom - seenZoom) > 0.05f * seenZoom
            || (MapWrap.On && Math.Abs(main.Camera.Position.X - seenCameraX) > MapWrap.Width / 8))
        {
            if (!ReferenceEquals(sim, seenSim)) anchorages.Clear();
            seenVersion = sim.FleetVersion;
            seenSelected = SeaUi.SelectedFleet;
            seenPlayer = main.Player;
            seenDay = sim.State.Day;
            seenMode = main.Map.ModeId;
            seenZoom = zoom;
            seenCameraX = main.Camera.Position.X; // a map that wraps: tokens stand at their copy nearest the camera
            seenSim = sim;
            QueueRedraw();
        }
    }

    // ------------------------------------------------------------------ clicks

    Vector2 ToMap(Vector2 screen) => GetGlobalTransformWithCanvas().AffineInverse() * screen;

    int ProvinceAt(Vector2 screen)
    {
        var w = ToMap(screen);
        var map = Main.I.Sim.Map;
        return map.ProvinceAtWrapped(w.X, w.Y);
    }

    /// <summary>
    /// Runs before Main's (it is deeper in the tree). A left press on a token or while an order waits is taken whole
    /// (press, drag and release), so Main neither selects the province under it nor starts a drag of its own; a drag
    /// begun here still pans the map.
    /// </summary>
    public override void _UnhandledInput(InputEvent e)
    {
        var main = Main.I;
        if (!Visible || main.InMenu || main.ModalCount > 0 || main.Sim == null)
        {
            pressed = false;
            return;
        }
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } mb:
                if (mb.Pressed)
                {
                    if (SeaUi.Pending == SeaOrder.None && FleetAt(ToMap(mb.Position)) < 0) return;
                    pressed = true;
                    dragged = false;
                    pressAt = mb.Position;
                    GetViewport().SetInputAsHandled();
                    return;
                }
                if (!pressed) return;
                pressed = false;
                GetViewport().SetInputAsHandled();
                if (dragged) return;
                if (SeaUi.MapClick(ProvinceAt(mb.Position))) return; // a fleet order waiting for its place
                int id = FleetAt(ToMap(mb.Position));
                if (id >= 0) SeaUi.SelectFleet(id);
                return;
            case InputEventMouseMotion mm when pressed:
                if (dragged || (mm.Position - pressAt).Length() > 6)
                {
                    dragged = true;
                    main.Camera.Pan(mm.Relative);
                    GetViewport().SetInputAsHandled();
                }
                return;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } rb:
            {
                // Our selected fleet sails for the sea zone or coast clicked (an army selected keeps the right-click).
                if (SeaUi.SelectedFleet < 0 || main.SelectedArmy >= 0) return;
                var f = main.Sim.FindFleet(SeaUi.SelectedFleet);
                if (f == null || f.Owner != main.Player) return;
                GetViewport().SetInputAsHandled();
                SeaUi.CancelOrder();
                int target = ProvinceAt(rb.Position);
                if (target >= 0) SeaUi.Order(new MoveFleetCmd(main.Player, f.Id, target));
                return;
            }
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }:
                // Esc first drops a waiting order; the next closes the panel (Main, through the registry).
                if (SeaUi.Pending == SeaOrder.None) return;
                SeaUi.CancelOrder();
                GetViewport().SetInputAsHandled();
                return;
        }
    }

    /// <summary>The fleet whose token is under the map point, or -1.</summary>
    public int FleetAt(Vector2 mapPos)
    {
        if (!Visible) return -1;
        float r = (Radius + 3) / Math.Max(0.05f, Main.I.Camera.Zoom.X);
        for (int i = tokens.Count - 1; i >= 0; i--)
            if (tokens[i].At.DistanceTo(mapPos) <= r) return tokens[i].Id;
        return -1;
    }

    Vector2 Centre(Simulation sim, int p) => new(sim.Map.Provinces[p].CenterX, sim.Map.Provinces[p].CenterY);

    /// <summary>
    /// Where a fleet lying in a port shows: the first sea on the line from the port's centre to its harbour zone's middle,
    /// then out to sea by the token's size on screen (so it stands off the coast, clear of the port's army tokens).
    /// </summary>
    Vector2 Anchorage(Simulation sim, int port, float px)
    {
        if (!anchorages.TryGetValue(port, out var an))
        {
            var map = sim.Map;
            var zones = sim.CoastZones(port);
            Vector2 a = Centre(sim, port), b = zones.Count > 0 ? Centre(sim, zones[0]) : a;
            b.X = MapWrap.Near(b.X, a.X); // the zone across the seam
            float len = a.DistanceTo(b);
            var dir = len > 0 ? (b - a) / len : Vector2.Zero;
            an = (a.Lerp(b, 0.5f), dir, len * 0.5f);
            int steps = Math.Max(1, (int)(len / 1.5f));
            for (int i = 0; i <= steps; i++)
            {
                var q = a.Lerp(b, (float)i / steps);
                int id = map.ProvinceAtWrapped(q.X, q.Y);
                if (id < 0 || !map.Provinces[id].Sea) continue;
                an = (q, dir, len * (1 - (float)i / steps));
                break;
            }
            anchorages[port] = an;
        }
        return an.Coast + an.Dir * Math.Min(an.Room * 0.8f, (Radius + 6) * px);
    }

    public override void _Draw()
    {
        tokens.Clear();
        var main = Main.I;
        var sim = main.Sim;
        if (!Visible || sim?.State.Sea == null) return;
        long perf = Perf.Start();
        float px = 1f / Math.Max(0.05f, main.Camera.Zoom.X); // one screen pixel in map units
        var font = ThemeDB.FallbackFont;
        bool labels = main.Camera.Zoom.X >= 0.3f;

        // Places first: fleets in one port or zone stand side by side.
        var placed = new List<(Fleet F, Vector2 At)>();
        var labelLeft = new HashSet<int>(); // fleets in a port facing west: labels on the sea side, away from the port's army tokens
        var slots = new Dictionary<long, int>();
        foreach (var f in sim.State.Sea.Fleets)
        {
            if (f.Removed || f.Lots.Count == 0) continue;
            long key = f.Port >= 0 ? (1L << 40) | (uint)f.Port : f.Location;
            int k = slots.GetValueOrDefault(key);
            slots[key] = k + 1;
            var at = MapWrap.NearCamera(f.Port >= 0 ? Anchorage(sim, f.Port, px) : Centre(sim, f.Location));
            if (f.Port >= 0 && anchorages[f.Port].Dir.X < -0.3f) labelLeft.Add(f.Id);
            at += new Vector2((labelLeft.Contains(f.Id) ? -1 : 1) * (k % 4) * 2.4f * Radius * px, (k / 4) * 2.4f * Radius * px);
            placed.Add((f, at));
        }

        if (main.Map.ModeId == "Sea") DrawCommand(sim, px, font);

        // Courses under the tokens.
        foreach (var (f, at) in placed)
        {
            if (f.Path.Count == 0 && (f.DestPort < 0 || f.DestPort == f.Port)) continue;
            var pts = new List<Vector2> { at };
            foreach (int z in f.Path) pts.Add(Centre(sim, z));
            if (f.DestPort >= 0) pts.Add(Anchorage(sim, f.DestPort, px));
            if (pts.Count < 2) continue;
            var col = Ui.Rgb(sim.C(f.Owner).Color).Lightened(0.25f);
            bool sel = f.Id == SeaUi.SelectedFleet;
            var arr = MapWrap.Unwrap(pts.ToArray());
            DrawPolyline(arr, new Color(0, 0, 0, 0.45f), (sel ? 4.5f : 3.5f) * px, true);
            for (int i = 1; i < arr.Length; i++)
                DrawDashedLine(arr[i - 1], arr[i], sel ? Colors.White : col, (sel ? 2.2f : 1.6f) * px, 6 * px, true, true);
            DrawCircle(arr[^1], 3.5f * px, new Color(0, 0, 0, 0.6f));
            DrawCircle(arr[^1], 2.5f * px, sel ? Colors.White : col);
        }

        // Tokens, drawn in screen-pixel units around each centre.
        int selectedIndex = -1;
        for (int i = 0; i < placed.Count; i++)
        {
            if (placed[i].F.Id == SeaUi.SelectedFleet) { selectedIndex = i; continue; }
            DrawToken(sim, placed[i].F, placed[i].At, px, font, labels, labelLeft.Contains(placed[i].F.Id));
        }
        if (selectedIndex >= 0) DrawToken(sim, placed[selectedIndex].F, placed[selectedIndex].At, px, font, true, labelLeft.Contains(SeaUi.SelectedFleet)); // on top
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        foreach (var (f, at) in placed) if (f.Id != SeaUi.SelectedFleet) tokens.Add((at, f.Id));
        if (selectedIndex >= 0) tokens.Add((placed[selectedIndex].At, placed[selectedIndex].F.Id));
        Perf.End("fleets.draw", perf);
    }

    /// <summary>The Sea mode on the water: a ring in the commander's colour at each commanded zone, piracy above the usual in rust.</summary>
    void DrawCommand(Simulation sim, float px, Font font)
    {
        for (int z = 0; z < sim.SeaZoneCount; z++)
        {
            int zp = sim.ZoneProvince(z);
            var at = MapWrap.NearCamera(Centre(sim, zp));
            int c = sim.CommandOf(zp);
            if (c >= 0)
            {
                var col = Ui.Rgb(sim.C(c).Color);
                DrawCircle(at, 26 * px, new Color(col, 0.42f));
                DrawArc(at, 26 * px, 0, Mathf.Tau, 48, new Color(0, 0, 0, 0.5f), 5 * px, true);
                DrawArc(at, 26 * px, 0, Mathf.Tau, 48, col, 3 * px, true);
            }
            float pir = SeaUi.PiracyLevel(sim, sim.ZoneState(zp).Piracy);
            if (pir < 0.1f) continue;
            string text = $"Pirates {Ui.Pct(sim.ZoneState(zp).Piracy)}";
            DrawSetTransform(at + new Vector2(0, 40 * px), 0, new Vector2(px, px));
            float w = font.GetStringSize(text, HorizontalAlignment.Left, -1, 12).X;
            var pos = new Vector2(-w / 2, 4);
            DrawStringOutline(font, pos, text, HorizontalAlignment.Left, -1, 12, 4, new Color(0.95f, 0.92f, 0.85f, 0.8f));
            DrawString(font, pos, text, HorizontalAlignment.Left, -1, 12, new Color(SeaUi.PirateColor, 0.55f + 0.45f * pir));
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
    }

    void DrawToken(Simulation sim, Fleet f, Vector2 at, float px, Font font, bool labels, bool left)
    {
        var main = Main.I;
        DrawSetTransform(at, 0, new Vector2(px, px));
        var owner = Ui.Rgb(sim.C(f.Owner).Color);
        bool selected = f.Id == SeaUi.SelectedFleet;
        bool mine = main.Player >= 0 && f.Owner == main.Player;
        bool enemy = main.Player >= 0 && sim.AtWar(main.Player, f.Owner);
        var ring = selected ? Colors.White : enemy ? new Color(0.95f, 0.3f, 0.25f) : mine ? Ui.Gold : Ink;
        DrawCircle(Vector2.Zero, Radius + (selected ? 2.5f : 1.5f), ring);
        DrawCircle(Vector2.Zero, Radius, owner);
        // A cog: hull, mast and square sail, in ink or paper, whichever stands out on the owner's colour.
        float lum = 0.299f * owner.R + 0.587f * owner.G + 0.114f * owner.B;
        var glyph = lum > 0.55f ? Ink : Paper;
        DrawColoredPolygon(new[] { new Vector2(-7.5f, 2f), new Vector2(7.5f, 2f), new Vector2(5f, 6f), new Vector2(-5f, 6f) }, glyph);
        DrawLine(new Vector2(0, 2f), new Vector2(0, -7.5f), glyph, 1.4f);
        DrawColoredPolygon(new[] { new Vector2(-4.8f, -6.5f), new Vector2(4.8f, -6.5f), new Vector2(5.6f, -3f), new Vector2(4.8f, 0.6f), new Vector2(-4.8f, 0.6f), new Vector2(-4f, -3f) }, glyph);
        if (f.Stance == FleetStance.LaidUp) DrawLine(new Vector2(-6, -6), new Vector2(6, 6), new Color(0, 0, 0, 0.6f), 1.5f);
        bool troops = f.Embarked.Count > 0;
        if (troops)
        {
            // A red pennant at the masthead.
            DrawColoredPolygon(new[] { new Vector2(3, -Radius - 7), new Vector2(13, -Radius - 3.5f), new Vector2(3, -Radius) }, Pennant);
            DrawLine(new Vector2(3, -Radius - 8), new Vector2(3, -Radius + 1), Ink, 1.2f);
        }
        if (!labels && !mine && !selected) return;
        // The hulls, and the soldiers aboard in red, beside the token (on the sea side for ports facing west).
        string hulls = sim.FleetHulls(f).ToString();
        string men = troops ? Ui.K(sim.EmbarkedMen(f)) : "";
        float wh = font.GetStringSize(hulls, HorizontalAlignment.Left, -1, 12).X;
        float wm = troops ? font.GetStringSize(men, HorizontalAlignment.Left, -1, 12).X + 4 : 0;
        var pos = new Vector2(left ? -Radius - 4 - wh - wm : Radius + 4, 4.5f);
        DrawStringOutline(font, pos, hulls, HorizontalAlignment.Left, -1, 12, 4, new Color(0, 0, 0, 0.85f));
        DrawString(font, pos, hulls, HorizontalAlignment.Left, -1, 12, Paper);
        if (!troops) return;
        var pos2 = pos + new Vector2(wh + 4, 0);
        DrawStringOutline(font, pos2, men, HorizontalAlignment.Left, -1, 12, 4, new Color(0, 0, 0, 0.85f));
        DrawString(font, pos2, men, HorizontalAlignment.Left, -1, 12, new Color(1f, 0.62f, 0.55f));
    }
}
