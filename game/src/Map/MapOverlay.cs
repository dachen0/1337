using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Screen-space layer over the map: army tokens, marching routes, battles, sieges and the hover label.
/// Drawn in screen pixels so it stays readable at every zoom level.
/// </summary>
public partial class MapOverlay : Node2D
{
    public readonly List<(Rect2 Rect, int ArmyId)> Hits = new();
    readonly MarkerThinning thinning = new();

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        long perf = Perf.Start();
        try { DrawOverlay(); } finally { Perf.End("overlay.draw", perf); }
    }

    void DrawOverlay()
    {
        Hits.Clear();
        var main = Main.I;
        var sim = main.Sim;
        if (sim == null || main.Map == null) return;
        var map = sim.Map;
        var font = ThemeDB.FallbackFont;
        var view = GetViewportRect().Grow(60);
        Vector2 Screen(int p) => main.Map.WorldToScreen(new Vector2(map.Provinces[p].CenterX, map.Provinces[p].CenterY));
        float t = (float)Time.GetTicksMsec() / 1000f;

        // Route of the selected army.
        var sel = main.SelectedArmy >= 0 ? sim.FindArmy(main.SelectedArmy) : null;
        if (sel != null && sel.Path.Count > 0)
        {
            var pts = new List<Vector2> { Screen(sel.Location) };
            foreach (int p in sel.Path) pts.Add(Screen(p));
            var routeColor = sel.Retreating ? new Color(0.9f, 0.4f, 0.3f, 0.9f) : new Color(1f, 0.9f, 0.5f, 0.95f);
            DrawPolyline(pts.ToArray(), new Color(0, 0, 0, 0.5f), 5, true);
            DrawPolyline(pts.ToArray(), routeColor, 2.5f, true);
            DrawCircle(pts[^1], 6, routeColor);
        }

        // Sieges.
        for (int p = 0; p < sim.State.Provinces.Length; p++)
        {
            var ps = sim.State.Provinces[p];
            if (ps.SiegeBy < 0 || ps.SiegeRequired <= 0) continue;
            var c = Screen(p);
            if (!view.HasPoint(c)) continue;
            float frac = (float)Math.Clamp(ps.SiegeProgress / ps.SiegeRequired, 0, 1);
            var r = new Rect2(c.X - 22, c.Y - 34, 44, 6);
            DrawRect(r.Grow(1), new Color(0, 0, 0, 0.7f));
            DrawRect(new Rect2(r.Position, new Vector2(r.Size.X * frac, r.Size.Y)), Ui.Rgb(sim.C(ps.SiegeBy).Color).Lightened(0.15f));
        }

        // Battles.
        foreach (var b in sim.State.Battles)
        {
            var c = Screen(b.Province) + new Vector2(0, -40);
            if (!view.HasPoint(c)) continue;
            float pulse = 13 + 2 * Mathf.Sin(t * 6);
            DrawCircle(c, pulse, new Color(0.75f, 0.12f, 0.08f, 0.9f));
            DrawLine(c + new Vector2(-7, -7), c + new Vector2(7, 7), Colors.White, 2.5f);
            DrawLine(c + new Vector2(7, -7), c + new Vector2(-7, 7), Colors.White, 2.5f);
        }

        // Army tokens, stacked per province. Zoomed out, armies that do not concern the player
        // shrink to small markers so the map stays readable, and those of realms too small on screen are left out.
        var byProvince = new Dictionary<int, int>();
        bool compactZoom = main.Camera.Zoom.X < 0.5f;
        if (!main.InMenu) thinning.Begin(sim, main.Camera.Zoom.X, main.Player, main.SelectedProvince, main.SelectedArmy);
        foreach (var a in sim.State.Armies)
        {
            if (main.InMenu) break;
            if (a.Fleet > 0) continue; // aboard a fleet: shown with the fleet (FleetLayer)
            if (!thinning.Shows(a)) continue;
            var c = Screen(a.Location);
            bool mineOrEnemy = main.Player >= 0 && (a.Owner == main.Player || sim.AtWar(main.Player, a.Owner));
            if (compactZoom && !mineOrEnemy && a.Id != main.SelectedArmy)
            {
                if (!view.HasPoint(c)) continue;
                var m = new Rect2(c.X - 4, c.Y - 4, 8, 8);
                DrawRect(m.Grow(1), sim.State.Battles.Any(b => b.Province == a.Location) ? Ui.Bad : new Color(0.1f, 0.08f, 0.06f));
                DrawRect(m, Ui.Rgb(sim.C(a.Owner).Color));
                Hits.Add((m.Grow(3), a.Id));
                continue;
            }
            int stack = byProvince.GetValueOrDefault(a.Location);
            byProvince[a.Location] = stack + 1;
            if (!view.HasPoint(c)) continue;
            var r = new Rect2(c.X - 27, c.Y - 11 + stack * 24, 54, 20);
            bool mine = a.Owner == main.Player;
            bool enemy = main.Player >= 0 && sim.AtWar(main.Player, a.Owner);
            var border = a.Id == main.SelectedArmy ? Colors.White
                : enemy ? new Color(0.95f, 0.3f, 0.25f)
                : mine ? Ui.Gold
                : new Color(0.15f, 0.12f, 0.1f);
            DrawRect(r.Grow(a.Id == main.SelectedArmy ? 2 : 1), border);
            DrawRect(r, new Color(0.12f, 0.10f, 0.08f, 0.94f));
            DrawRect(new Rect2(r.Position + new Vector2(2, 2), new Vector2(9, 16)), Ui.Rgb(sim.C(a.Owner).Color));
            DrawString(font, new Vector2(r.Position.X + 14, r.Position.Y + 15), Ui.K(a.Men), HorizontalAlignment.Left, -1, 13,
                a.Retreating ? new Color(0.9f, 0.6f, 0.5f) : Ui.TextColor);
            float morale = (float)Math.Clamp(a.Morale / Math.Max(0.01, sim.MaxMorale(a)), 0, 1);
            DrawRect(new Rect2(r.Position.X, r.End.Y, r.Size.X, 3), new Color(0, 0, 0, 0.7f));
            DrawRect(new Rect2(r.Position.X, r.End.Y, r.Size.X * morale, 3), new Color(0.45f, 0.85f, 0.35f));
            Hits.Add((r, a.Id));
        }

        // Hover label.
        int hp = main.HoverProvince;
        if (hp >= 0)
        {
            var ps = sim.State.Provinces[hp];
            var pd = map.Provinces[hp];
            string line1 = pd.Name;
            string line2 = pd.Sea ? (sim.SeaOn && sim.CommandOf(hp) >= 0 ? $"Sea zone, commanded by {sim.CountryName(sim.CommandOf(hp))}" : "Sea zone")
                : ps.Owner < 0 ? "Unowned"
                : ps.Controller != ps.Owner ? $"{sim.CountryName(ps.Owner)} (occupied by {sim.CountryName(ps.Controller)})"
                : sim.CountryName(ps.Owner);
            var mouse = main.MousePosition + new Vector2(18, 18);
            float w = Math.Max(font.GetStringSize(line1, HorizontalAlignment.Left, -1, 15).X, font.GetStringSize(line2, HorizontalAlignment.Left, -1, 13).X) + 16;
            var box = new Rect2(mouse, new Vector2(w, 42));
            DrawRect(box, new Color(0.08f, 0.07f, 0.06f, 0.9f));
            DrawRect(box, Ui.BorderColor, false, 1);
            DrawString(font, mouse + new Vector2(8, 18), line1, HorizontalAlignment.Left, -1, 15, Ui.Gold);
            DrawString(font, mouse + new Vector2(8, 35), line2, HorizontalAlignment.Left, -1, 13, Ui.TextColor);
        }
    }
}
