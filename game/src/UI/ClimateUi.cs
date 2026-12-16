using Godot;
using Sim;
using Sim.Data;

namespace Game;

/// <summary>
/// Climate over time in the UI (docs/design/climate_change.md): the Climate map mode's views of this year (warmer or
/// colder than normal, wetter or drier), the bar that picks them, and the weather line of the province panel.
/// </summary>
public static class ClimateUi
{
    public enum View { Normal, Warmth, Rain }

    /// <summary>What the Climate map mode shows: the normal climate, or this year's anomaly.</summary>
    public static View Shown = View.Normal;

    static readonly Color Pale = new(0.93f, 0.90f, 0.80f);

    static Color Diverging(double x, Color low, Color high)
    {
        float t = (float)Math.Clamp(x, -1, 1);
        return t < 0 ? Pale.Lerp(low, -t) : Pale.Lerp(high, t);
    }

    public static Color MapColor(Simulation s, int p)
    {
        if (Shown == View.Normal || !s.ClimateOn || s.State.Climate == null || s.Map.Provinces[p].Sea) return GeoUi.ClimateColor(s, p);
        if (Shown == View.Warmth)
            // This month's temperature against normal: blue colder, red warmer (full at 2 °C).
            return Diverging(s.SeasonAnomaly(p, s.Date.Month).Temp / 2, new Color(0.25f, 0.42f, 0.78f), new Color(0.80f, 0.30f, 0.20f));
        // Rain of the growing season (or the flood, for irrigated valleys): ochre drier, blue-green wetter (full at 1.5 SD).
        double f = s.FloodIndex(p);
        double wet = double.IsNaN(f) ? s.ClimateWetness(p) : f;
        return Diverging(wet / 1.5, new Color(0.72f, 0.50f, 0.22f), new Color(0.20f, 0.52f, 0.60f));
    }

    /// <summary>One line for the world: the summer at 50° and any dust veil.</summary>
    public static string WorldLine(Simulation s)
    {
        var st = s.State.Climate;
        if (st == null) return "";
        var g = s.ClimateGridInfo!;
        double sum = 0;
        int n = 0;
        for (int k = 0; k < g.Count; k++)
            if (g.NodeLand[k] && Math.Abs(g.NodeLat[k]) is >= 40 and <= 60) { sum += ClimateModel.NodeSummer(st, g, k, s.D); n++; }
        string line = n > 0 ? $"Summers at 40–60°: {Ui.Signed(sum / n, 1)} °C against normal" : "";
        double veil = ClimateModel.VeilCooling(st, 55, s.D) - ClimateModel.VeilCooling(new Sim.State.ClimateState(), 55, s.D);
        if (veil <= -0.2) line += $" · a dust veil ({Ui.Signed(veil, 1)} °C)";
        double monsoon = s.ClimateMonsoon();
        if (Math.Abs(monsoon) >= 1) line += monsoon < 0 ? " · the monsoon is weak" : " · the monsoon is strong";
        return line;
    }

    /// <summary>The weather line of the province panel's harvest section: the cause in a few words, the parts in the tooltip.</summary>
    public static Control? WeatherRow(Simulation sim, int p)
    {
        var cause = sim.ClimateCause(p);
        if (cause == null) return null;
        double dy = sim.ClimateYieldChange(p);
        var b = new Breakdown();
        sim.ClimateBreakdown(p, b);
        double t = sim.ClimateSummer(p), decade = sim.ClimateDecadeTemp(p);
        string tip = b.Format("This year's climate: change of yield", dy, 2) +
                     $"\n\nSummer {Ui.Signed(t, 1)} °C against normal; this decade {Ui.Signed(decade, 1)} °C; winter {Ui.Signed(sim.ClimateWinterTemp(p), 1)} °C." +
                     $"\nGrowing season this year: {Ui.F(sim.GrowingSeasonThisYear(p), 0)} days above 5 °C (normal {Ui.F(sim.GrowingSeasonDays(p), 0)})." +
                     "\n\nThe climate moves whole regions together: cold decades, runs of wet or dry years, the dust veils of great eruptions. " +
                     "Each province's own weather comes on top.";
        return Ui.Text(cause, 0, dy <= -0.05 ? Ui.Bad : dy >= 0.05 ? Ui.Good : null, tip, 300);
    }
}

/// <summary>Picks what the Climate map mode shows: the normal climate or this year's warmth or rain. Visible only in that mode.</summary>
public partial class ClimateBar : PanelContainer
{
    readonly List<Button> buttons = new();
    Label? world;
    bool built;
    int seenYear = -1, seenMonth = -1;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.KeepSize, 8);
        GrowHorizontal = GrowDirection.Begin;
        GrowVertical = GrowDirection.Begin;
        Visible = false;
        // Automation (screenshots): --climate-view=normal|warmth|rain.
        foreach (var arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--climate-view="))
                ClimateUi.Shown = arg["--climate-view=".Length..] switch { "warmth" => ClimateUi.View.Warmth, "rain" => ClimateUi.View.Rain, _ => ClimateUi.View.Normal };
    }

    void Build()
    {
        built = true;
        var box = new VBoxContainer();
        var row = Ui.Row(4, Ui.Text("Show:", 13, Ui.Dim));
        AddButton(row, "Normal climate", ClimateUi.View.Normal, "The climate of each province in a normal year");
        AddButton(row, "Warmth this year", ClimateUi.View.Warmth, "This month against normal: blue colder, red warmer (full colour at 2 °C)");
        AddButton(row, "Rain this year", ClimateUi.View.Rain,
            "This year's growing-season rain against normal: ochre drier, blue-green wetter (full colour at 1.5 standard deviations). Irrigated valleys show their river's flood.");
        box.AddChild(row);
        world = Ui.Text("", 13, Ui.Dim);
        box.AddChild(world);
        AddChild(box);
    }

    void AddButton(HBoxContainer row, string label, ClimateUi.View view, string tip)
    {
        var b = Ui.Btn(label, () => { ClimateUi.Shown = view; Main.I.Map.MarkDirty(); Refresh(); }, tip);
        b.ToggleMode = true;
        b.SetMeta("view", (int)view);
        buttons.Add(b);
        row.AddChild(b);
    }

    public override void _Process(double delta)
    {
        var main = Main.I;
        var sim = main.Sim;
        bool show = !main.InMenu && main.Map.Mode == MapMode.Climate && sim != null && sim.ClimateOn && sim.State.Climate != null;
        if (show && !built) Build();
        if (show)
        {
            // A new climate year (or month, for the warmth view): repaint.
            int year = sim!.State.Climate!.Years, month = sim.Date.Month;
            if (year != seenYear || (ClimateUi.Shown == ClimateUi.View.Warmth && month != seenMonth))
            {
                seenYear = year;
                seenMonth = month;
                if (ClimateUi.Shown != ClimateUi.View.Normal) main.Map.MarkDirty();
                if (world != null) world.Text = ClimateUi.WorldLine(sim);
                Refresh();
            }
        }
        if (Visible != show) { Visible = show; Refresh(); }
    }

    void Refresh()
    {
        foreach (var b in buttons) b.SetPressedNoSignal((int)b.GetMeta("view") == (int)ClimateUi.Shown);
        ResetSize();
        var vp = GetViewportRect().Size;
        Position = new Vector2(vp.X - Size.X - 8, vp.Y - Size.Y - 54);
    }
}
