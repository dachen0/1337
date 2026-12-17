using Godot;
using Sim;
using Sim.Data;

namespace Game;

/// <summary>
/// Names drawn on the map in world space: country names (sized and rotated to fit their territory,
/// shown when zoomed out) and province names (shown when zoomed in).
/// </summary>
public partial class MapLabels : Node2D
{
    public readonly record struct Item(Vector2 Pos, float Angle, int Size, string Text, Color Color, Color Outline, int OutlineSize);

    sealed partial class TextLayer : Node2D
    {
        public List<Item> Items = new();

        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            foreach (var it in Items)
            {
                float w = font.GetStringSize(it.Text, HorizontalAlignment.Left, -1, it.Size).X;
                var at = new Vector2(-w / 2, it.Size * 0.35f);
                foreach (float dx in MapWrap.CopyOffsets(it.Pos.X)) // again one map width over on a map that wraps
                {
                    DrawSetTransform(it.Pos + new Vector2(dx, 0), it.Angle, Vector2.One);
                    if (it.OutlineSize > 0) DrawStringOutline(font, at, it.Text, HorizontalAlignment.Left, -1, it.Size, it.OutlineSize, it.Outline);
                    DrawString(font, at, it.Text, HorizontalAlignment.Left, -1, it.Size, it.Color);
                }
            }
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
    }

    readonly TextLayer countries = new();
    readonly TextLayer provinces = new();

    public override void _Ready()
    {
        AddChild(provinces);
        AddChild(countries);
    }

    public override void _Process(double delta)
    {
        float z = Main.I.Camera.Zoom.X;
        countries.Modulate = new Color(1, 1, 1, Mathf.Clamp((1.15f - z) / 0.6f, 0, 1));
        provinces.Modulate = new Color(1, 1, 1, Mathf.Clamp((z - 0.9f) / 0.5f, 0, 1));
        countries.Visible = countries.Modulate.A > 0.01f;
        provinces.Visible = provinces.Modulate.A > 0.01f;
    }

    public void BuildProvinceNames(GameData data)
    {
        provinces.Items.Clear();
        foreach (var p in data.Map.Provinces)
        {
            if (p.Area < 200) continue;
            var color = p.Sea ? new Color(0.16f, 0.25f, 0.33f, 0.75f) : new Color(0.12f, 0.10f, 0.08f, 0.85f);
            provinces.Items.Add(new Item(new Vector2(p.CenterX, p.CenterY), 0, p.Sea ? 9 : 8, p.Name, color, new Color(1, 1, 1, 0.25f), 2));
        }
        provinces.QueueRedraw();
    }

    public void RebuildCountries(Simulation sim)
    {
        countries.Items.Clear();
        var font = ThemeDB.FallbackFont;
        var map = sim.Map;
        foreach (var c in sim.State.Countries)
        {
            if (!c.Alive) continue;
            var provs = sim.ProvincesOf(c.Id);
            if (provs.Count == 0) continue;
            // Area-weighted centre and principal axis of the territory.
            double wsum = 0, mx = 0, my = 0;
            float x0 = map.Provinces[provs[0]].CenterX;
            float X(int p) => MapWrap.Near(map.Provinces[p].CenterX, x0); // round the globe: x near the first province's
            foreach (int p in provs) { var pd = map.Provinces[p]; wsum += pd.Area; mx += X(p) * (double)pd.Area; my += pd.CenterY * (double)pd.Area; }
            mx /= wsum; my /= wsum;
            double sxx = 0, syy = 0, sxy = 0;
            foreach (int p in provs)
            {
                var pd = map.Provinces[p];
                double dx = X(p) - mx, dy = pd.CenterY - my;
                sxx += dx * dx * pd.Area; syy += dy * dy * pd.Area; sxy += dx * dy * pd.Area;
            }
            sxx /= wsum; syy /= wsum; sxy /= wsum;
            double angle = 0.5 * Math.Atan2(2 * sxy, sxx - syy);
            double tr = sxx + syy, det = sxx * syy - sxy * sxy;
            double l1 = tr / 2 + Math.Sqrt(Math.Max(0, tr * tr / 4 - det));
            double l2 = tr / 2 - Math.Sqrt(Math.Max(0, tr * tr / 4 - det));
            double typical = Math.Sqrt(wsum / provs.Count);
            double length = 2 * 1.7 * Math.Sqrt(l1) + typical;
            double thickness = 2 * 1.7 * Math.Sqrt(Math.Max(0, l2)) + typical;
            angle = Math.Clamp(angle, -0.7, 0.7);

            // If the centre falls outside the country (concave or split), use its nearest province instead.
            int at = map.ProvinceAtWrapped(mx, my);
            var pos = new Vector2((float)mx, (float)my);
            if (at < 0 || sim.State.Provinces[at].Owner != c.Id)
            {
                int best = provs[0]; double bd = double.MaxValue;
                foreach (int p in provs)
                {
                    double dx = X(p) - mx, dy = map.Provinces[p].CenterY - my;
                    if (dx * dx + dy * dy < bd) { bd = dx * dx + dy * dy; best = p; }
                }
                pos = new Vector2(X(best), map.Provinces[best].CenterY);
                length = typical * 1.2;
                thickness = typical;
                angle = 0;
            }
            if (MapWrap.On) pos.X = MapWrap.Near(pos.X, MapWrap.Width / 2); // back on the map
            string text = c.Name.ToUpperInvariant();
            float widthAt100 = font.GetStringSize(text, HorizontalAlignment.Left, -1, 100).X / 100f;
            int size = (int)Math.Clamp(Math.Min(length * 0.75 / widthAt100, thickness * 0.4), 7, 150);
            size = size < 16 ? size : size / 4 * 4; // fewer distinct font sizes to rasterise
            countries.Items.Add(new Item(pos, (float)angle, size, text,
                new Color(0.10f, 0.08f, 0.06f, 0.62f), new Color(1f, 0.97f, 0.9f, 0.18f), Math.Max(2, size / 12)));
        }
        countries.QueueRedraw();
    }
}
