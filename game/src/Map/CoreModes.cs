using Godot;
using Sim;

namespace Game;

/// <summary>
/// The oldest map modes: political, terrain, population, culture, religion, goods, economy, diplomacy and harvest.
/// The systems' own modes are registered in their UI files (CampaignUi, DiseasePanel, GeoUi, TradeUi).
/// </summary>
public static class CoreModes
{
    static Color Unowned => MapView.Unowned;

    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "Political", Label = "Political", Group = MapGroups.Political, Order = 0,
            Tip = "Who owns what. Stripes show occupation.",
            Color = (x, p) => x.Sim.State.Provinces[p].Owner is var o && o >= 0 ? Ui.Rgb(x.Sim.C(o).Color) : Unowned,
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Terrain", Label = "Terrain", Group = MapGroups.Land, Order = 10,
            Tip = "Terrain types.",
            Color = (x, p) => Ui.Rgb(x.Sim.TerrainOf(p).Rgb),
            Legend = x => Defs("Terrain", x.Sim.Data.Terrains.All.Select(t => (t.Rgb, t.Name))),
        });
        double popMax = 1;
        r.MapMode(new MapModeSpec
        {
            Id = "Population", Label = "Population", Group = MapGroups.People, Order = 20, Depends = MapDeps.Economy,
            Tip = "Population size.",
            Prepare = x => popMax = Percentile95(x.Sim, x.Sim.TotalPop),
            Color = (x, p) => Ui.Gradient(Math.Sqrt(x.Sim.TotalPop(p) / popMax)),
            Legend = _ => LegendSpec.Scale("People in each province", Ui.Gradient, "none", $"{Ui.K(popMax)} or more",
                "On a square-root scale; the most peopled twentieth share the deepest green."),
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Culture", Label = "Culture", Group = MapGroups.People, Order = 30, Depends = MapDeps.Economy,
            Tip = "Largest culture in each province.",
            Color = (x, p) => x.Sim.MajorityOf(p).Item1 is var cul && cul >= 0 ? Ui.Rgb(x.Sim.Data.Cultures[cul].Rgb) : Unowned,
            Legend = x => Largest(x.Sim, "Largest cultures", p => x.Sim.MajorityOf(p).Item1, i => (x.Sim.Data.Cultures[i].Rgb, x.Sim.Data.Cultures[i].Name)),
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Religion", Label = "Religion", Group = MapGroups.People, Order = 40, Depends = MapDeps.Economy,
            Tip = "Largest religion in each province.",
            Color = (x, p) => x.Sim.MajorityOf(p).Item2 is var rel && rel >= 0 ? Ui.Rgb(x.Sim.Data.Religions[rel].Rgb) : Unowned,
            Legend = x => Largest(x.Sim, "Religions", p => x.Sim.MajorityOf(p).Item2, i => (x.Sim.Data.Religions[i].Rgb, x.Sim.Data.Religions[i].Name)),
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Goods", Label = "Goods", Group = MapGroups.Economy, Order = 50,
            Tip = "Trade goods produced.",
            Color = (x, p) => x.Sim.GoodsOf(p) is { } g ? Ui.Rgb(g.Rgb) : Unowned,
            Legend = x => Defs("Trade goods", x.Sim.Data.Goods.All.Select(g => (g.Rgb, g.Name))),
        });
        double revenueMax = 1;
        r.MapMode(new MapModeSpec
        {
            Id = "Economy", Label = "Economy", Group = MapGroups.Economy, Order = 60, Depends = MapDeps.Economy,
            Tip = "Monthly income each province gives its owner.",
            Prepare = x => revenueMax = Percentile95(x.Sim, p => x.Sim.CrownRevenue(p)),
            Color = (x, p) => x.Sim.State.Provinces[p].Owner >= 0 ? Ui.Gradient(Math.Sqrt(x.Sim.CrownRevenue(p) / revenueMax)) : Unowned,
            Legend = _ => LegendSpec.Scale("Income to the owner a month", Ui.Gradient, "none", $"{Ui.F(revenueMax, 1)} or more",
                "On a square-root scale. What the crown takes after its lords' share."),
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Diplomacy", Label = "Diplomacy", Group = MapGroups.Political, Order = 70, Depends = MapDeps.Economy,
            Tip = "Relations of your (or the selected) country: green own and subjects, blue allies, light blue guarantees, " +
                  "purple overlord, teal fighting beside us, red at war, orange truce, pink land we claim; others shaded by their opinion of us.",
            Prepare = PrepareDiplomacy,
            Color = DiplomacyColor,
            Legend = DiplomacyLegend,
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Harvest", Label = "Harvest", Group = MapGroups.Land, Order = 110, Depends = MapDeps.Economy,
            Tip = "This year's harvest against a normal year: red poor, yellow normal, green good. Dark red: famine.",
            Color = HarvestColor,
            Legend = x =>
            {
                var l = LegendSpec.Scale("This year's harvest", t => Ui.Gradient(t), "60% or less", "140% or more", "Against a normal year.");
                l.Swatches.Add((Famine, "famine"));
                return l;
            },
        });
    }

    /// <summary>Gradient modes are scaled to the current world, so the colours stay informative as it grows.</summary>
    public static double Percentile95(Simulation s, Func<int, double> value)
    {
        var map = s.Map;
        var values = new List<double>(map.Count);
        for (int p = 0; p < map.Count; p++)
            if (!map.Provinces[p].Sea && s.State.Provinces[p].Owner >= 0) values.Add(value(p));
        if (values.Count == 0) return 1;
        values.Sort();
        return Math.Max(1e-6, values[(int)(values.Count * 0.95)]);
    }

    /// <summary>This year's harvest against normal; famine overrides it.</summary>
    static Color HarvestColor(MapContext x, int p)
    {
        var s = x.Sim;
        var ps = s.State.Provinces[p];
        if (ps.Owner < 0 || s.TotalPop(p) <= 0) return Unowned;
        if (ps.Hunger >= s.D.FamineThreshold) return Famine;
        return Ui.Gradient((ps.HarvestFactor - 0.6) / 0.8);
    }

    static readonly Color Famine = new(0.42f, 0.08f, 0.14f);

    /// <summary>A key per definition (terrain, goods), in data order.</summary>
    static LegendSpec Defs(string title, IEnumerable<(uint Rgb, string Name)> defs) =>
        LegendSpec.Keys(title, defs.Select(d => (Ui.Rgb(d.Rgb), d.Name)).ToArray());

    /// <summary>The cultures or religions that are the largest in the most people's provinces, up to twelve.</summary>
    static LegendSpec Largest(Simulation s, string title, Func<int, int> of, Func<int, (uint Rgb, string Name)> def)
    {
        var people = new Dictionary<int, double>();
        for (int p = 0; p < s.Map.Count; p++)
        {
            if (s.Map.Provinces[p].Sea) continue;
            int i = of(p);
            if (i >= 0) people[i] = people.GetValueOrDefault(i) + s.TotalPop(p);
        }
        var top = people.OrderByDescending(kv => kv.Value).ToList();
        var l = LegendSpec.Keys(title, top.Take(12).Select(kv => { var d = def(kv.Key); return (Ui.Rgb(d.Rgb), d.Name); }).ToArray());
        l.Note = "The largest in each province" + (top.Count > 12 ? $"; {top.Count - 12} more on the map." : ".");
        return l;
    }

    // ------------------------------------------------------------------ diplomacy

    static readonly Color Own = new(0.35f, 0.70f, 0.38f), Subject = new(0.58f, 0.80f, 0.50f), Overlord = new(0.60f, 0.45f, 0.75f),
        Enemy = new(0.85f, 0.30f, 0.25f), Beside = new(0.30f, 0.68f, 0.72f), Ally = new(0.32f, 0.50f, 0.86f),
        Guarantee = new(0.58f, 0.72f, 0.92f), Truce = new(0.92f, 0.68f, 0.30f), Claim = new(0.88f, 0.45f, 0.62f);

    static LegendSpec? DiplomacyLegend(MapContext x)
    {
        if (x.Focus < 0) return null;
        var l = LegendSpec.Keys($"Relations of {x.Sim.CountryName(x.Focus)}",
            (Own, "own lands"), (Subject, "subjects"), (Overlord, "overlord"), (Ally, "allies"), (Guarantee, "guarantees"),
            (Beside, "fighting beside us"), (Enemy, "at war"), (Truce, "truce"), (Own.Lerp(Claim, 0.7f), "land we claim"),
            (Neutral(60, true), "others: friendly"), (Neutral(-60, true), "others: hostile"));
        return l;
    }

    static Color[] relationColor = Array.Empty<Color>();
    static bool[] dynasticClaim = Array.Empty<bool>();

    /// <summary>One colour per country for the focus country's relations, worked out once per repaint.</summary>
    static void PrepareDiplomacy(MapContext x)
    {
        var s = x.Sim;
        int focus = x.Focus;
        var focusNeighbors = focus >= 0 ? new HashSet<int>(s.NeighborCountries(focus)) : new HashSet<int>();
        int n = s.State.Countries.Count;
        relationColor = new Color[n];
        dynasticClaim = new bool[n];
        if (focus < 0) return;
        for (int c = 0; c < n; c++)
        {
            if (!s.State.Countries[c].Alive) continue;
            dynasticClaim[c] = c != focus && s.DynasticClaim(focus, c) != null;
            relationColor[c] =
                c == focus ? Own
                : s.OverlordOf(c) == focus ? Subject
                : s.OverlordOf(focus) == c ? Overlord
                : s.AtWar(focus, c) ? Enemy
                : s.SameSide(focus, c) ? Beside
                : s.Allied(focus, c) ? Ally
                : s.GuaranteeBy(focus, c) != null || s.GuaranteeBy(c, focus) != null ? Guarantee
                : s.TruceBetween(focus, c) != null ? Truce
                : Neutral(s.Opinion(c, focus), focusNeighbors.Contains(c));
        }
    }

    /// <summary>Grey, tinted a little toward green or red by the country's opinion of the focus country.</summary>
    static Color Neutral(double opinion, bool neighbour)
    {
        var grey = neighbour ? new Color(0.72f, 0.69f, 0.62f) : new Color(0.80f, 0.77f, 0.70f);
        float t = (float)Math.Clamp(Math.Abs(opinion) / 100, 0, 1) * 0.45f;
        return grey.Lerp(opinion >= 0 ? new Color(0.55f, 0.75f, 0.50f) : new Color(0.80f, 0.50f, 0.45f), t);
    }

    static Color DiplomacyColor(MapContext x, int p)
    {
        var s = x.Sim;
        int owner = s.State.Provinces[p].Owner, focus = x.Focus;
        if (focus < 0 || owner < 0 || owner >= relationColor.Length) return new Color(0.78f, 0.75f, 0.68f);
        var col = relationColor[owner];
        // Land the focus country claims, unless it is already at war over it.
        if (owner != focus && !s.AtWar(focus, owner) && (dynasticClaim[owner] || s.LostClaim(focus, p) || s.RecordedClaim(focus, p) || s.CulturalClaims(focus).Contains(p)))
            return col.Lerp(Claim, 0.7f);
        return col;
    }
}
