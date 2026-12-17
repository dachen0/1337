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
            Id = "Political", Label = "Political", Group = MapGroups.Realm, Order = 0, Hotkey = Key.F1,
            Tip = "Who owns what (F1). Stripes show occupation.",
            Color = (x, p) => x.Sim.State.Provinces[p].Owner is var o && o >= 0 ? Ui.Rgb(x.Sim.C(o).Color) : Unowned,
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Terrain", Label = "Terrain", Group = MapGroups.Land, Order = 10, Hotkey = Key.F2,
            Tip = "Terrain types (F2).",
            Color = (x, p) => Ui.Rgb(x.Sim.TerrainOf(p).Rgb),
        });
        double popMax = 1;
        r.MapMode(new MapModeSpec
        {
            Id = "Population", Label = "Population", Group = MapGroups.People, Order = 20, Hotkey = Key.F3, Depends = MapDeps.Economy,
            Tip = "Population size (F3).",
            Prepare = x => popMax = Percentile95(x.Sim, x.Sim.TotalPop),
            Color = (x, p) => Ui.Gradient(Math.Sqrt(x.Sim.TotalPop(p) / popMax)),
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Culture", Label = "Culture", Group = MapGroups.People, Order = 30, Hotkey = Key.F4, Depends = MapDeps.Economy,
            Tip = "Largest culture in each province (F4).",
            Color = (x, p) => x.Sim.MajorityOf(p).Item1 is var cul && cul >= 0 ? Ui.Rgb(x.Sim.Data.Cultures[cul].Rgb) : Unowned,
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Religion", Label = "Religion", Group = MapGroups.People, Order = 40, Hotkey = Key.F5, Depends = MapDeps.Economy,
            Tip = "Largest religion in each province (F5).",
            Color = (x, p) => x.Sim.MajorityOf(p).Item2 is var rel && rel >= 0 ? Ui.Rgb(x.Sim.Data.Religions[rel].Rgb) : Unowned,
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Goods", Label = "Goods", Group = MapGroups.Economy, Order = 50, Hotkey = Key.F6,
            Tip = "Trade goods produced (F6).",
            Color = (x, p) => x.Sim.GoodsOf(p) is { } g ? Ui.Rgb(g.Rgb) : Unowned,
        });
        double revenueMax = 1;
        r.MapMode(new MapModeSpec
        {
            Id = "Economy", Label = "Economy", Group = MapGroups.Economy, Order = 60, Hotkey = Key.F7, Depends = MapDeps.Economy,
            Tip = "Monthly income each province gives its owner (F7).",
            Prepare = x => revenueMax = Percentile95(x.Sim, p => x.Sim.CrownRevenue(p)),
            Color = (x, p) => x.Sim.State.Provinces[p].Owner >= 0 ? Ui.Gradient(Math.Sqrt(x.Sim.CrownRevenue(p) / revenueMax)) : Unowned,
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Diplomacy", Label = "Diplomacy", Group = MapGroups.Realm, Order = 70, Hotkey = Key.F8, Depends = MapDeps.Economy,
            Tip = "Relations of your (or the selected) country (F8): green own and subjects, blue allies, light blue guarantees, " +
                  "purple overlord, teal fighting beside us, red at war, orange truce, pink land we claim; others shaded by their opinion of us.",
            Prepare = PrepareDiplomacy,
            Color = DiplomacyColor,
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Harvest", Label = "Harvest", Group = MapGroups.Land, Order = 110, Depends = MapDeps.Economy,
            Tip = "This year's harvest against a normal year: red poor, yellow normal, green good. Dark red: famine.",
            Color = HarvestColor,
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
        if (ps.Hunger >= s.D.FamineThreshold) return new Color(0.42f, 0.08f, 0.14f);
        return Ui.Gradient((ps.HarvestFactor - 0.6) / 0.8);
    }

    // ------------------------------------------------------------------ diplomacy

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
                c == focus ? new Color(0.35f, 0.70f, 0.38f)
                : s.OverlordOf(c) == focus ? new Color(0.58f, 0.80f, 0.50f)
                : s.OverlordOf(focus) == c ? new Color(0.60f, 0.45f, 0.75f)
                : s.AtWar(focus, c) ? new Color(0.85f, 0.30f, 0.25f)
                : s.SameSide(focus, c) ? new Color(0.30f, 0.68f, 0.72f)
                : s.Allied(focus, c) ? new Color(0.32f, 0.50f, 0.86f)
                : s.GuaranteeBy(focus, c) != null || s.GuaranteeBy(c, focus) != null ? new Color(0.58f, 0.72f, 0.92f)
                : s.TruceBetween(focus, c) != null ? new Color(0.92f, 0.68f, 0.30f)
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
            return col.Lerp(new Color(0.88f, 0.45f, 0.62f), 0.7f);
        return col;
    }
}
