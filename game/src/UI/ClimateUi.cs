using Godot;
using Sim;
using Sim.Data;

namespace Game;

/// <summary>
/// Climate over time in the UI (docs/design/climate_change.md): the "This year" map mode (warmer or colder than
/// normal, wetter or drier), the bar that picks which, and the weather line of the province panel's food section.
/// </summary>
public static class ClimateUi
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "Weather", Label = "This year", Group = MapGroups.Land, Order = 125,
            Tip = "This year's weather against the normal climate (climate over time): warmth (blue colder, red warmer) or rain " +
                  "(ochre drier, blue-green wetter; irrigated valleys show their river's flood). Pick which above.",
            Color = (x, p) => MapColor(x.Sim, p),
            RepaintKey = s => s.State.Climate == null ? 0 : s.State.Climate.Years * 32L + (Shown == View.Warmth ? s.Date.Month : 0) + 13 * (int)Shown,
            Legend = x => Shown == View.Warmth
                ? LegendSpec.Scale("Warmth against normal", t => Diverging(2 * t - 1, Cold, Warm), "−2 °C", "+2 °C", "This month: the winter's anomaly in winter, the summer's in summer.")
                : LegendSpec.Scale("Rain against normal", t => Diverging(2 * t - 1, Dry, Wet), "−1.5 SD", "+1.5 SD", "The growing season's rain, in standard deviations; irrigated valleys: the flood."),
            Picker = () => new ClimateBar(),
        });
        r.Section(new SectionSpec
        {
            // The harvest's cause, continuing the food section.
            Id = "weather", Tab = Tabs.Land, Order = 301, Separator = false,
            Visible = x => x.Sim.Climate.On && x.Sim.State.Climate != null && x.Sim.TotalPop(x.Id) > 0,
            Build = (body, x) => { if (WeatherRow(x.Sim, x.Id) is { } row) body.AddChild(Ui.Row(6, Ui.Text("Weather"), row)); },
        });
    }

    public enum View { Warmth, Rain }

    /// <summary>What the "This year" map mode shows.</summary>
    public static View Shown = View.Warmth;

    static readonly Color Cold = new(0.25f, 0.42f, 0.78f), Warm = new(0.80f, 0.30f, 0.20f);
    static readonly Color Dry = new(0.72f, 0.50f, 0.22f), Wet = new(0.20f, 0.52f, 0.60f);

    static readonly Color Pale = new(0.93f, 0.90f, 0.80f);

    static Color Diverging(double x, Color low, Color high)
    {
        float t = (float)Math.Clamp(x, -1, 1);
        return t < 0 ? Pale.Lerp(low, -t) : Pale.Lerp(high, t);
    }

    public static Color MapColor(Simulation s, int p)
    {
        if (!s.Climate.On || s.State.Climate == null) return GeoUi.ClimateColor(s, p);
        if (Shown == View.Warmth)
            // This month's temperature against normal: blue colder, red warmer (full at 2 °C).
            return Diverging(s.Climate.SeasonAnomaly(p, s.Date.Month).Temp / 2, Cold, Warm);
        // Rain of the growing season (or the flood, for irrigated valleys): ochre drier, blue-green wetter (full at 1.5 SD).
        double f = s.Climate.FloodIndex(p);
        double wet = double.IsNaN(f) ? s.Climate.Wetness(p) : f;
        return Diverging(wet / 1.5, Dry, Wet);
    }

    /// <summary>One line for the world: the summer at 50° and any dust veil.</summary>
    public static string WorldLine(Simulation s)
    {
        var st = s.State.Climate;
        if (st == null) return "";
        var g = s.Climate.Grid!;
        double sum = 0;
        int n = 0;
        for (int k = 0; k < g.Count; k++)
            if (g.NodeLand[k] && Math.Abs(g.NodeLat[k]) is >= 40 and <= 60) { sum += ClimateModel.NodeSummer(st, g, k, s.D); n++; }
        string line = n > 0 ? $"Summers at 40–60°: {Ui.Signed(sum / n, 1)} °C against normal" : "";
        double veil = ClimateModel.VeilCooling(st, 55, s.D) - ClimateModel.VeilCooling(new Sim.State.ClimateState(), 55, s.D);
        if (veil <= -0.2) line += $" · a dust veil ({Ui.Signed(veil, 1)} °C)";
        double monsoon = s.Climate.Monsoon();
        if (Math.Abs(monsoon) >= 1) line += monsoon < 0 ? " · the monsoon is weak" : " · the monsoon is strong";
        return line;
    }

    /// <summary>The weather line of the province panel's harvest section: the cause in a few words, the parts in the tooltip.</summary>
    public static Control? WeatherRow(Simulation sim, int p)
    {
        var cause = sim.Climate.Cause(p);
        if (cause == null) return null;
        // The line stands beside the last harvest: say which harvest this weather falls on (Harvest.cs WeatherHarvest).
        int which = sim.WeatherHarvest(p);
        string month = global::Sim.Date.MonthNames[sim.HarvestMonth(p) - 1];
        if (which < 0)
            return Ui.Text("Normal (the game began after that harvest)", 0, null,
                $"The harvest above came in before the game began, and the start takes its year as normal.\n" +
                $"The weather of the climate's present year here: {cause}. The next harvest, in {month}, takes the next year's weather.", 300);
        double dy = sim.Climate.YieldChange(p);
        var b = new Breakdown();
        sim.Climate.YieldBreakdown(p, b);
        double t = sim.Climate.Summer(p), decade = sim.Climate.DecadeTemp(p);
        string tip = b.Format("This year's climate: change of yield", dy, 2) +
                     $"\n\nSummer {Ui.Signed(t, 1)} °C against normal; this decade {Ui.Signed(decade, 1)} °C; winter {Ui.Signed(sim.Climate.WinterTemp(p), 1)} °C." +
                     $"\nGrowing season this year: {Ui.F(sim.Climate.GrowingSeasonThisYear(p), 0)} days above 5 °C (normal {Ui.F(sim.GrowingSeasonDays(p), 0)})." +
                     "\n\nThe climate moves whole regions together: cold decades, runs of wet or dry years, the dust veils of great eruptions. " +
                     "Each province's own weather comes on top.";
        if (which > 0) tip = $"This weather falls on the coming harvest, in {month}, not on the one above.\n\n" + tip;
        return Ui.Text(which > 0 ? $"{cause} (for the {month} harvest)" : cause, 0, dy <= -0.05 ? Ui.Bad : dy >= 0.05 ? Ui.Good : null, tip, 300);
    }
}

/// <summary>Picks what the "This year" map mode shows (warmth or rain), with a line for the world; visible only in that mode.</summary>
public partial class ClimateBar : PanelContainer
{
    readonly List<Button> buttons = new();
    Label? world;
    bool built;
    int seenYear = -1;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.KeepSize, 8);
        GrowHorizontal = GrowDirection.Begin;
        GrowVertical = GrowDirection.Begin;
        Visible = false;
        // Automation (screenshots): --climate-view=warmth|rain.
        foreach (var arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--climate-view="))
                ClimateUi.Shown = arg["--climate-view=".Length..] == "rain" ? ClimateUi.View.Rain : ClimateUi.View.Warmth;
    }

    void Build()
    {
        built = true;
        var box = new VBoxContainer();
        var row = Ui.Row(4, Ui.Text("Show:", 13, Ui.Dim));
        AddButton(row, "Warmth", ClimateUi.View.Warmth, "This month against normal: blue colder, red warmer (full colour at 2 °C)");
        AddButton(row, "Rain", ClimateUi.View.Rain,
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
        bool show = !main.InMenu && sim != null && main.Map.ModeId == "Weather" && sim.Climate.On && sim.State.Climate != null;
        if (show && !built) Build();
        if (show && sim!.State.Climate!.Years != seenYear)
        {
            seenYear = sim.State.Climate.Years;
            if (world != null) world.Text = ClimateUi.WorldLine(sim);
            Refresh();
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
