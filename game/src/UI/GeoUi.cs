using Godot;
using Sim;
using Sim.Map;

namespace Game;

/// <summary>
/// Geography in the UI (docs/design/geography.md): the Climate and Rainfall map modes and a few lines in the
/// province panel (climate, river, harbour, passes).
/// </summary>
public static class GeoUi
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "Climate", Label = "Climate", Group = MapGroups.Land, Order = 120,
            Tip = "Climate of each province: from tropical rainforest and desert to oceanic, continental and tundra (map/geography.json).",
            Color = (x, p) => ClimateColor(x.Sim, p),
            Legend = x => x.Sim.Map.Geography == null ? null
                : LegendSpec.Keys("Climate", Enumerable.Range(0, Climates.Names.Length).Where(i => Climates.Ids[i] != "sea")
                    .Select(i => (Ui.Rgb(Climates.Colors[i]), Climates.Names[i])).ToArray()),
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Rainfall", Label = "Rainfall", Group = MapGroups.Land, Order = 130,
            Tip = "Rain a year: ochre is parched (under 200 mm), green moist, blue very wet (over 2000 mm).",
            Color = (x, p) => RainColor(x.Sim, p),
            Legend = x => x.Sim.Map.Geography == null ? null
                : LegendSpec.Scale("Rain a year", Rain, "100 mm or less", "3000 mm or more", "On a log scale; 550 mm halfway."),
        });
        r.Section(new SectionSpec
        {
            Id = "geography", Tab = Tabs.Food, Order = 110, Separator = false,
            Build = (body, x) => AddProvinceRows(body, x.Sim, x.Id),
        });
    }

    static readonly Color NoData = new(0.80f, 0.76f, 0.64f);

    public static Color ClimateColor(Simulation s, int p)
    {
        var geo = s.Map.Geography;
        int ci = geo?.ClimateIndex[p] ?? -1;
        return ci >= 0 ? Ui.Rgb(Climates.Colors[ci]) : NoData;
    }

    /// <summary>Rainfall from parched (ochre) through green to very wet (blue), on a log scale.</summary>
    public static Color RainColor(Simulation s, int p)
    {
        var g = s.Geo(p);
        if (g == null) return NoData;
        return Rain(Math.Clamp(Math.Log(Math.Max(50, g.Rain) / 100.0) / Math.Log(30), 0, 1)); // 100 mm .. 3000 mm
    }

    static Color Rain(double v)
    {
        float t = (float)v;
        Color[] stops = { new(0.86f, 0.72f, 0.45f), new(0.85f, 0.83f, 0.52f), new(0.55f, 0.75f, 0.42f), new(0.30f, 0.62f, 0.45f), new(0.25f, 0.45f, 0.70f) };
        float f = t * (stops.Length - 1);
        int i = Math.Min(stops.Length - 2, (int)f);
        return stops[i].Lerp(stops[i + 1], f - i);
    }

    /// <summary>Climate, river and harbour lines for the province panel.</summary>
    public static void AddProvinceRows(VBoxContainer body, Simulation sim, int p)
    {
        var g = sim.Geo(p);
        if (g == null) return;
        int ci = sim.Map.Geography!.ClimateIndex[p];
        string climate = ci >= 0 ? Climates.Names[ci] : g.Climate;
        double cold = g.Temp - g.TempRange / 2, warm = g.Temp + g.TempRange / 2;
        string tip = $"Climate: {climate}\nMean temperature {Ui.F(g.Temp, 1)} °C (coldest month {Ui.F(cold, 0)} °C, warmest {Ui.F(warm, 0)} °C)" +
                     $"\nRain {g.Rain:F0} mm a year, {Ui.Pct(g.SummerRain)} of it in the warm half of the year" +
                     $"\nGrowing season {g.Season} days (mean above 5 °C)" +
                     (sim.CampaignClimate ? $"; winter {sim.WinterMonths(p)} month{(sim.WinterMonths(p) == 1 ? "" : "s")} too hard to campaign" : "") +
                     (sim.HarvestClimate ? $"; harvest on 1 {(global::Sim.Date.MonthNames[sim.HarvestMonth(p) - 1])}" : "") +
                     (sim.Irrigated(p) ? "\nIrrigated from the river: the flood upstream waters the fields" : "") +
                     $"\nLatitude {Ui.F(Math.Abs(g.Lat), 0)}° {(g.Lat >= 0 ? "N" : "S")}" +
                     (g.Elev > 0 ? $"\nHeight: mean {g.Elev} m, highest {g.ElevMax} m; slopes {Ui.F(g.Rough, 0)} m per km" : "");
        if (sim.D.GeoHarvestClimate)
        {
            var hb = new Breakdown();
            double hs = sim.HarvestSensitivity(p, hb);
            tip += "\n\n" + hb.Format("How much harvests swing with the weather", hs, 2);
        }
        body.AddChild(Ui.Text($"{climate} · {Ui.F(g.Temp, 0)} °C · {g.Rain:F0} mm · {g.Season}-day season", 13, Ui.Dim, tip));

        var parts = new List<string>();
        var tips = new List<string>();
        if (g.River > 0)
        {
            string kind = g.River switch { 3 => "Great river", 2 => "Navigable river", _ => "Minor river" };
            string down = g.RiverDown is int d ? (sim.Map.Provinces[d].Sea ? $", to the sea ({sim.Map.Provinces[d].Name})" : $", flows on to {sim.Map.Provinces[d].Name}") : "";
            parts.Add(kind + (g.Mouth ? " mouth" : "") + (g.Confluence ? ", confluence" : ""));
            tips.Add($"{kind}: about {g.RiverFlow:F0} m³/s where it leaves the province{down}." +
                     (g.River >= 2 ? "\nBoats and barges carry goods far more cheaply than carts." : "\nFordable in most seasons; small boats only."));
        }
        if (g.Harbour > 0)
        {
            string q = g.Harbour >= 0.65 ? "good" : g.Harbour >= 0.4 ? "fair" : "poor";
            parts.Add($"{q} harbour");
            tips.Add($"Harbour quality {Ui.F(g.Harbour, 2)} ({q})" + (g.HarbourSea is int hs2 ? $", on {sim.Map.Provinces[hs2].Name}" : "") +
                     ".\nSheltered bays, estuaries and river mouths make the best harbours.");
        }
        var geo = sim.Map.Geography!;
        var passes = sim.Map.Provinces[p].Neighbors.Where(n => geo.Border(p, n)?.Pass == true).ToList();
        if (passes.Count > 0)
        {
            parts.Add(passes.Count == 1 ? "pass" : $"{passes.Count} passes");
            tips.Add("Passes over the range to " + string.Join(", ", passes.Select(n => $"{sim.Map.Provinces[n].Name} (col {geo.Border(p, n)!.Col} m)")) + ".");
        }
        var crossings = sim.Map.Provinces[p].Neighbors.Count(n => geo.Border(p, n)?.Crossing == true);
        if (crossings > 0) tips.Add($"A river forms the border with {crossings} neighbour{(crossings > 1 ? "s" : "")}: armies must cross it.");
        if (parts.Count > 0)
        {
            var text = parts[0];
            if (text.Length > 0) text = char.ToUpperInvariant(text[0]) + text[1..];
            body.AddChild(Ui.Text(string.Join(" · ", new[] { text }.Concat(parts.Skip(1))), 13, Ui.Dim, string.Join("\n\n", tips), width: 360));
        }
    }
}
