using System.Globalization;
using Godot;
using Sim.State;

namespace Game;

/// <summary>
/// A line chart of ledger series over years, drawn with the canvas: a recessive grid with round-number ticks, one
/// 2px line per realm ending in a ringed dot, the world as a dashed reference line, names at the line ends when few
/// lines end well apart, and a crosshair that snaps to the nearest year and lists every line's value there.
/// Holds copies of the figures, so drawing never touches the simulation.
/// </summary>
public partial class LedgerChart : Control
{
    public sealed class Line
    {
        public string Name = "";
        public Color Color;
        public float[] Values = Array.Empty<float>();
        /// <summary>Drawn dashed and dim, as a reference (the world beside realms).</summary>
        public bool Reference;
        /// <summary>Your realm: a slightly heavier line.</summary>
        public bool Yours;
    }

    int[] years = Array.Empty<int>();
    List<Line> lines = new();
    LedgerUnit unit;
    string empty = "";
    int hover = -1;
    Vector2 mouse = new(-1, -1), laidOut;

    const int FontSize = 12;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public LedgerChart()
    {
        MouseFilter = MouseFilterEnum.Pass;
        ClipContents = true;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
    }

    public void SetData(int[] years, List<Line> lines, LedgerUnit unit, string emptyText)
    {
        this.years = years;
        this.lines = lines;
        this.unit = unit;
        empty = emptyText;
        hover = -1;
        mouse = new Vector2(-1, -1); // recomputed next frame against the new figures
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        var m = Main.I.MousePosition - GetGlobalRect().Position;
        if (m == mouse && Size == laidOut) return;
        mouse = m;
        laidOut = Size;
        int h = HoverIndex(Frame());
        if (h != hover) { hover = h; QueueRedraw(); }
    }

    // ------------------------------------------------------------------ layout

    readonly struct Geometry
    {
        public readonly Rect2 Plot;
        public readonly int Y0, Y1;
        public readonly double Lo, Hi, Step;
        public readonly bool EndLabels;
        /// <summary>The largest tick, which sets the axis's one style (k or M).</summary>
        public readonly double Top;

        public Geometry(Rect2 plot, int y0, int y1, double lo, double hi, double step, bool endLabels, double top)
        {
            Plot = plot; Y0 = y0; Y1 = y1; Lo = lo; Hi = hi; Step = step; EndLabels = endLabels; Top = top;
        }

        public float X(int year) => Y1 == Y0 ? Plot.Position.X + Plot.Size.X / 2 : Plot.Position.X + (float)(year - Y0) / (Y1 - Y0) * Plot.Size.X;
        public float Y(double v) => Plot.End.Y - (float)((v - Lo) / (Hi - Lo)) * Plot.Size.Y;
    }

    bool HasData => years.Length > 0 && lines.Any(l => l.Values.Any(v => !float.IsNaN(v)));

    Geometry Frame()
    {
        var font = GetThemeDefaultFont();
        double lo = double.MaxValue, hi = double.MinValue;
        foreach (var l in lines)
            foreach (var v in l.Values)
                if (!float.IsNaN(v)) { lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
        if (lo > hi) { lo = 0; hi = 1; }
        // Magnitudes from zero unless that would flatten the story.
        if (lo >= 0 && lo <= 0.6 * hi) lo = 0;
        if (unit == LedgerUnit.Share && lo >= 0 && hi <= 1 && lo <= 0.4) { lo = 0; }
        double range = hi - lo;
        if (range <= 0) range = Math.Abs(hi) > 0 ? Math.Abs(hi) * 0.2 : 1;
        double step = Nice(range / 5);
        double tLo = Math.Floor(lo / step) * step, tHi = Math.Ceiling(hi / step) * step;
        if (tHi - tLo < step * 0.5) tHi = tLo + step;

        float labelW = 0;
        double top = Math.Max(Math.Abs(tLo), Math.Abs(tHi));
        for (double t = tLo; t <= tHi + step * 0.01; t += step)
            labelW = Math.Max(labelW, font.GetStringSize(Tick(t, step, top), HorizontalAlignment.Left, -1, FontSize).X);

        bool endLabels = false;
        float right = 14;
        var ends = Ends();
        if (ends.Count > 0 && ends.Count <= 4)
        {
            float probeH = Size.Y - 34;
            var ys = ends.Select(e => (float)(probeH - (e.Value - tLo) / (tHi - tLo) * probeH)).OrderBy(y => y).ToList();
            endLabels = true;
            for (int i = 1; i < ys.Count; i++) if (ys[i] - ys[i - 1] < 16) endLabels = false;
            if (endLabels)
                right = 14 + ends.Max(e => font.GetStringSize(e.Line.Name, HorizontalAlignment.Left, -1, FontSize).X) + 8;
        }
        var plot = new Rect2(labelW + 14, 10, Math.Max(10, Size.X - labelW - 14 - right), Math.Max(10, Size.Y - 10 - 26));
        int y0 = years.Length > 0 ? years[0] : 0, y1 = years.Length > 0 ? years[^1] : 0;
        return new Geometry(plot, y0, y1, tLo, tHi, step, endLabels, top);
    }

    /// <summary>The lines that reach the last year, with their last value: where end labels go.</summary>
    List<(Line Line, float Value)> Ends()
    {
        var list = new List<(Line, float)>();
        if (years.Length == 0) return list;
        foreach (var l in lines)
            if (l.Values.Length == years.Length && !float.IsNaN(l.Values[^1])) list.Add((l, l.Values[^1]));
        return list;
    }

    int HoverIndex(Geometry g)
    {
        if (years.Length == 0 || !HasData) return -1;
        var p = g.Plot;
        if (mouse.X < p.Position.X - 12 || mouse.X > p.End.X + 12 || mouse.Y < p.Position.Y - 4 || mouse.Y > p.End.Y + 4) return -1;
        int best = -1;
        float dist = float.MaxValue;
        for (int i = 0; i < years.Length; i++)
        {
            float d = Math.Abs(g.X(years[i]) - mouse.X);
            if (d < dist) { dist = d; best = i; }
        }
        return best;
    }

    /// <summary>A value for a column or readout: like the ledger's, but small amounts of gold keep one decimal, so a column lines up.</summary>
    public static string Format(LedgerUnit unit, double v)
    {
        if (!double.IsNaN(v) && unit is LedgerUnit.Gold or LedgerUnit.GoldPerMonth or LedgerUnit.Number && Math.Abs(v) < 100)
            return v.ToString("0.0", Inv);
        return LedgerInfo.Format(unit, v);
    }

    static double Nice(double x)
    {
        if (x <= 0 || double.IsNaN(x)) return 1;
        double e = Math.Pow(10, Math.Floor(Math.Log10(x)));
        double f = x / e;
        double n = f <= 1 ? 1 : f <= 2 ? 2 : f <= 2.5 ? 2.5 : f <= 5 ? 5 : 10;
        return n * e;
    }

    /// <summary>An axis label: one style for the whole axis, decimals only as the step needs.</summary>
    string Tick(double v, double step, double axisTop)
    {
        if (Math.Abs(v) < step * 1e-6) return unit == LedgerUnit.Share ? "0%" : "0";
        double scale = unit == LedgerUnit.Thousands ? 1000 : 1;
        if (unit == LedgerUnit.Share)
            return (v * 100).ToString(step * 100 >= 1 ? "0" : "0.0", Inv) + "%";
        double x = v * scale, s = step * scale;
        double top = axisTop * scale;
        string suffix = "";
        double div = 1;
        if (top >= 1e6) { suffix = "M"; div = 1e6; }
        else if (top >= 1e4) { suffix = "k"; div = 1e3; }
        double sd = s / div;
        string fmt = sd >= 1 ? "0" : sd >= 0.1 ? "0.0" : "0.00";
        string text = (x / div).ToString(fmt, Inv) + suffix;
        return text.StartsWith('-') ? "−" + text[1..] : text;
    }

    // ------------------------------------------------------------------ drawing

    public override void _Draw()
    {
        var font = GetThemeDefaultFont();
        if (!HasData)
        {
            var size = font.GetStringSize(empty, HorizontalAlignment.Center, -1, 14);
            DrawString(font, new Vector2((Size.X - size.X) / 2, Size.Y / 2), empty, HorizontalAlignment.Left, -1, 14, Ui.Dim);
            return;
        }
        var g = Frame();
        var p = g.Plot;

        // Grid and y labels.
        for (double t = g.Lo; t <= g.Hi + g.Step * 0.01; t += g.Step)
        {
            float y = Mathf.Round(g.Y(t)) + 0.5f;
            DrawLine(new Vector2(p.Position.X, y), new Vector2(p.End.X, y), Math.Abs(t) < g.Step * 1e-6 ? ChronicleUi.Grid.Lightened(0.15f) : ChronicleUi.Grid, 1);
            string s = Tick(t, g.Step, g.Top);
            var w = font.GetStringSize(s, HorizontalAlignment.Left, -1, FontSize).X;
            DrawString(font, new Vector2(p.Position.X - 8 - w, y + 4), s, HorizontalAlignment.Left, -1, FontSize, Ui.Dim);
        }

        // Year ticks.
        int span = Math.Max(1, g.Y1 - g.Y0);
        int stepYears = new[] { 1, 2, 5, 10, 20, 25, 50, 100, 200, 250, 500 }.First(s => span / s <= Math.Max(2, (int)(p.Size.X / 90)) || s == 500);
        for (int y = (g.Y0 + stepYears - 1) / stepYears * stepYears; y <= g.Y1; y += stepYears)
        {
            float x = Mathf.Round(g.X(y)) + 0.5f;
            DrawLine(new Vector2(x, p.End.Y), new Vector2(x, p.End.Y + 4), ChronicleUi.Grid.Lightened(0.15f), 1);
            string s = y.ToString(Inv);
            var w = font.GetStringSize(s, HorizontalAlignment.Left, -1, FontSize).X;
            float lx = Math.Clamp(x - w / 2, 0, Size.X - w);
            DrawString(font, new Vector2(lx, p.End.Y + 18), s, HorizontalAlignment.Left, -1, FontSize, Ui.Dim);
        }
        if (g.Y1 == g.Y0)
        {
            string s = g.Y0.ToString(Inv);
            var w = font.GetStringSize(s, HorizontalAlignment.Left, -1, FontSize).X;
            DrawString(font, new Vector2(g.X(g.Y0) - w / 2, p.End.Y + 18), s, HorizontalAlignment.Left, -1, FontSize, Ui.Dim);
        }

        // Reference lines under the realms.
        foreach (var l in lines.Where(l => l.Reference)) DrawSeries(g, l);
        foreach (var l in lines.Where(l => !l.Reference && !l.Yours)) DrawSeries(g, l);
        foreach (var l in lines.Where(l => !l.Reference && l.Yours)) DrawSeries(g, l);

        // Names at the line ends.
        if (g.EndLabels)
            foreach (var (l, v) in Ends())
                DrawString(font, new Vector2(p.End.X + 10, g.Y(v) + 4), l.Name, HorizontalAlignment.Left, -1, FontSize, l.Reference ? Ui.Dim : Ui.TextColor);

        if (hover >= 0) DrawHover(g, font);
    }

    void DrawSeries(Geometry g, Line l)
    {
        var run = new List<Vector2>();
        Vector2? last = null;
        void Flush()
        {
            if (run.Count >= 2)
            {
                if (l.Reference)
                    for (int i = 1; i < run.Count; i++) DrawDashedLine(run[i - 1], run[i], l.Color, 1.5f, 6, true, true);
                else DrawPolyline(run.ToArray(), l.Color, l.Yours ? 3f : 2f, true);
            }
            else if (run.Count == 1) DrawCircle(run[0], 2.5f, l.Color, true, -1, true);
            run.Clear();
        }
        for (int i = 0; i < years.Length && i < l.Values.Length; i++)
        {
            float v = l.Values[i];
            if (float.IsNaN(v)) { Flush(); continue; }
            var pt = new Vector2(g.X(years[i]), g.Y(v));
            run.Add(pt);
            last = pt;
        }
        Flush();
        if (last is { } end && !l.Reference)
        {
            DrawCircle(end, 6, ChronicleUi.Surface, true, -1, true);
            DrawCircle(end, 4, l.Color, true, -1, true);
        }
    }

    void DrawHover(Geometry g, Font font)
    {
        var p = g.Plot;
        float x = Mathf.Round(g.X(years[hover])) + 0.5f;
        DrawLine(new Vector2(x, p.Position.Y), new Vector2(x, p.End.Y), new Color(Ui.TextColor, 0.35f), 1);
        var rows = new List<(Line Line, float Value)>();
        foreach (var l in lines)
        {
            if (hover >= l.Values.Length || float.IsNaN(l.Values[hover])) continue;
            float v = l.Values[hover];
            rows.Add((l, v));
            var pt = new Vector2(x, g.Y(v));
            DrawCircle(pt, 6, ChronicleUi.Surface, true, -1, true);
            DrawCircle(pt, 4, l.Color, true, -1, true);
        }
        rows.Sort((a, b) => b.Value.CompareTo(a.Value));

        // The readout: the year, then every line's value (value first, then the name).
        const int pad = 10, lineH = 19, size = 13;
        string title = years[hover].ToString(Inv);
        float valueW = rows.Count == 0 ? 0 : rows.Max(r => font.GetStringSize(Format(unit, r.Value), HorizontalAlignment.Left, -1, size).X);
        float nameW = rows.Count == 0 ? 0 : rows.Max(r => font.GetStringSize(r.Line.Name, HorizontalAlignment.Left, -1, size).X);
        float w = Math.Max(font.GetStringSize(title, HorizontalAlignment.Left, -1, size).X, 18 + valueW + 10 + nameW) + 2 * pad;
        float h = pad * 2 + lineH * (rows.Count + 1) - 4;
        float bx = x + 14;
        if (bx + w > Size.X - 2) bx = x - 14 - w;
        float by = Math.Clamp(mouse.Y - h / 2, 2, Math.Max(2, Size.Y - h - 2));
        var box = new Rect2(bx, by, w, h);
        DrawRect(box, new Color(0.07f, 0.06f, 0.05f, 0.96f));
        DrawRect(box, Ui.BorderColor, false, 1);
        float ty = by + pad + 13;
        DrawString(font, new Vector2(bx + pad, ty), title, HorizontalAlignment.Left, -1, size, Ui.Gold);
        foreach (var (l, v) in rows)
        {
            ty += lineH;
            if (l.Reference) DrawDashedLine(new Vector2(bx + pad, ty - 5), new Vector2(bx + pad + 12, ty - 5), l.Color, 2, 3);
            else DrawLine(new Vector2(bx + pad, ty - 5), new Vector2(bx + pad + 12, ty - 5), l.Color, 3);
            string vs = Format(unit, v);
            float vw = font.GetStringSize(vs, HorizontalAlignment.Left, -1, size).X;
            DrawString(font, new Vector2(bx + pad + 18 + valueW - vw, ty), vs, HorizontalAlignment.Left, -1, size, Ui.TextColor);
            DrawString(font, new Vector2(bx + pad + 18 + valueW + 10, ty), l.Name, HorizontalAlignment.Left, -1, size, Ui.Dim);
        }
    }
}
