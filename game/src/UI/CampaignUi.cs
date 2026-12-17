using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Campaigning in the UI (docs/design/campaigning.md): supply and attrition lines for the army panel,
/// devastation and supply rows for the province panel, and the Supply and Devastation map modes.
/// </summary>
public static class CampaignUi
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "Supply", Label = "Supply", Group = MapGroups.War, Order = 80, Depends = MapDeps.Economy,
            Tip = "Food for armies. With an army selected: how well each province would feed it (red: hungry, green: fed). Otherwise: men each province's land feeds a month.",
            RepaintKey = s => RepaintKey(s, Main.I.SelectedArmy),
            Color = (x, p) => SupplyColor(x.Sim, p, x.Army),
            Legend = x => x.Army != null
                ? new LegendSpec
                {
                    Title = $"Food for {x.Army.Name}", Gradient = Ui.Gradient, Low = "half its needs", High = "twice over",
                    Note = "Where it would stand, after the armies already there.",
                    Swatches = { (new Color(0.55f, 0.53f, 0.50f), "closed to it") },
                }
                : LegendSpec.Scale("Men the land feeds a month", t => Ui.Gradient(t), "none", "5,000 or more",
                    "On a square-root scale. Select an army to see how each province would feed it."),
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Devastation", Label = "Devastation", Group = MapGroups.War, Order = 90, Depends = MapDeps.Economy,
            Tip = "Land stripped by foraging, raids, sieges and battles; it recovers over years.",
            RepaintKey = s => RepaintKey(s, Main.I.SelectedArmy),
            Color = (x, p) => DevastationColor(x.Sim, p),
            Legend = _ => LegendSpec.Scale("Devastation", Ravaged, "untouched", "stripped", "It recovers over years."),
        });
        r.Section(new SectionSpec
        {
            Id = "campaign", Tab = Tabs.Military, Order = 230, Separator = false,
            Build = (body, x) => AddProvinceRows(body, x.Sim, x.Id, x.Player),
        });
    }

    // ------------------------------------------------------------------ army panel

    /// <summary>"Food for 3.2k, 4.1k men here" with the breakdown, coloured by how well the army is fed.</summary>
    public static (string Text, string Tip, Color Color) Supply(Simulation sim, Army a)
    {
        var b = new Breakdown();
        var sup = sim.Supply(a, b);
        string where = sup.Friendly && !sim.AtWarAny(a.Owner) ? "in our realm" : "here";
        string text = $"Supply: food for {Ui.K(sup.Capacity)} a month, {Ui.K(sup.Load)} men {where}";
        string tip = b.Format("Men fed per month", sup.Capacity, 0) +
                     $"\n\nEating: {sup.Load:N0} men ({sup.Ratio * 100:F0}% of the food)." +
                     "\nAbove 100% the armies here go hungry: men die and desert, morale falls, and the land is stripped." +
                     "\nFood follows the harvest: most in late summer and autumn, least in late winter and spring.";
        var color = sup.Ratio <= 1 ? Ui.Good : sup.Ratio <= 1.5 ? Ui.Gold : Ui.Bad;
        return (text, tip, color);
    }

    /// <summary>"Attrition: -1.2% (-140 men) a month" with the breakdown by cause.</summary>
    public static (string Text, string Tip, Color Color) Attrition(Simulation sim, Army a)
    {
        var b = new Breakdown();
        var r = sim.Attrition(a, b);
        double rate = Math.Min(sim.D.AttritionMax, r.Total);
        string text = $"Attrition: -{Ui.F(rate * 100, 1)}% (-{Ui.K(a.Men * rate)} men) a month";
        string tip = b.Format("Men lost per month", rate * 100, 2, "%") +
                     $"\n\nSome of the deserters and sick make their way home and rejoin the manpower pool." +
                     $"\nMarch speed here: {sim.MarchKmPerDay(a):F0} km a day.";
        var speed = new Breakdown();
        double f = sim.MarchSpeed(a, speed);
        tip += "\n" + speed.Format("Speed", f * 100, 0, "%");
        var color = rate < 0.03 ? Ui.TextColor : rate < 0.08 ? Ui.Gold : Ui.Bad;
        return (text, tip, color);
    }

    public static string StanceTip(ArmyStance s) => s == ArmyStance.Raid
        ? "Raiding (chevauchée): the army moves slowly, burns and plunders hostile land it passes and lives off it. " +
          "Devastation cuts the enemy's food and output for years. Click to march normally."
        : "Marching normally. Click to raid: move slowly, burn and plunder hostile land for gold, and live off it.";

    // ------------------------------------------------------------------ province panel

    public static void AddProvinceRows(VBoxContainer body, Simulation sim, int p, int player)
    {
        var ps = sim.State.Provinces[p];
        double dev = ps.Devastation;
        bool own = ps.Owner >= 0 && ps.Owner == ps.Controller;
        double bought = sim.LandSupply(p, true), foraged = sim.LandSupply(p, false);
        string supplyTip =
            $"Men this province's land can feed for a month now:\n  bought by its owner's troops: {bought:N0}\n  foraged by an enemy: {foraged:N0}" +
            $"\nSeason ×{sim.SeasonFood(p):F2} (fullest after the harvest on 1 {(global::Sim.Date.MonthNames[sim.HarvestMonth(p) - 1])}, leanest before it)." +
            $"\nArmies of its owner also get food carted from neighbouring provinces, and at war from across the realm; " +
            "a held port on the sea next to it brings food by ship.";
        var row = Ui.Row(12,
            Ui.Text($"Supply: {Ui.K(own ? bought : foraged)} men", 13, null, supplyTip),
            Ui.Text(dev >= 0.005 ? $"Devastation: {Ui.Pct(dev)}" : "Not devastated", 13, dev >= 0.3 ? Ui.Bad : dev >= 0.05 ? Ui.Gold : Ui.Dim,
                $"Devastation {Ui.Pct(dev)}: land stripped by foraging, raids, sieges and battles." +
                $"\nCuts the food armies find here by {Ui.Pct(dev * sim.D.SupplyDevastationLoss)} and output by {Ui.Pct(dev * sim.D.DevastationOutputLoss)}." +
                "\nRecovers over years (about 3% a month)."),
            Ui.Text(Season(sim, p), 13, Ui.Dim,
                $"Latitude {sim.Latitude(p):F0}°. Winter here now: {Ui.Pct(sim.SeasonWinter(p))}; mud {Ui.Pct(sim.SeasonMud(p))}; heat {Ui.Pct(sim.SeasonHeat(p))}." +
                "\nWinter slows marches and kills men camped in the field; heat breeds camp disease."));
        body.AddChild(row);
    }

    static readonly string[] Seasons = { "Winter", "Winter", "Spring", "Spring", "Spring", "Summer", "Summer", "Summer", "Autumn", "Autumn", "Autumn", "Winter" };

    /// <summary>Season here (reversed south of the equator) and how much food it leaves in barns and fields.</summary>
    static string Season(Simulation sim, int p)
    {
        int m = (sim.Date.Month - 1 + (sim.Latitude(p) < 0 ? 6 : 0)) % 12;
        return $"{Seasons[m]}, food ×{sim.SeasonFood(p):F2}";
    }

    // ------------------------------------------------------------------ map modes

    static readonly Color Unowned = new(0.80f, 0.76f, 0.64f);

    /// <summary>
    /// Supply: with an army selected, how well each province would feed it (red hungry .. green fed);
    /// otherwise the men each province's land feeds per month (own troops at home, foragers abroad).
    /// </summary>
    public static Color SupplyColor(Simulation s, int p, Army? army)
    {
        var ps = s.State.Provinces[p];
        if (army != null)
        {
            if (!s.CanEnter(army.Owner, p)) return new Color(0.55f, 0.53f, 0.50f);
            // Already eating here, or (at peace) already quartered on the realm that feeds this province too.
            bool counted = army.Location == p || (!s.AtWarAny(army.Owner) && s.SuppliesAsFriend(army.Location, army.Owner) && s.SuppliesAsFriend(p, army.Owner));
            var sup = s.Supply(p, army.Owner, counted ? 0 : army.Men,
                army.Stance == ArmyStance.Raid && s.IsHostileTo(army.Owner, p));
            return Ui.Gradient(Math.Clamp((sup.Capacity / Math.Max(1, sup.Load) - 0.5) / 1.5, 0, 1));
        }
        if (ps.Owner < 0) return Unowned;
        double men = s.LandSupply(p, ps.Owner == ps.Controller);
        return Ui.Gradient(Math.Sqrt(Math.Clamp(men / 5000, 0, 1)));
    }

    /// <summary>Devastation: pale untouched land shading to burnt brown.</summary>
    public static Color DevastationColor(Simulation s, int p)
    {
        double d = s.State.Provinces[p].Devastation;
        var clean = new Color(0.86f, 0.84f, 0.74f);
        var burnt = new Color(0.36f, 0.16f, 0.10f);
        if (d < 0.005) return s.State.Provinces[p].Owner < 0 ? Unowned : clean;
        return Ravaged(d);
    }

    /// <summary>Untouched (0) through scorched orange to burnt (1).</summary>
    static Color Ravaged(double d)
    {
        var clean = new Color(0.86f, 0.84f, 0.74f);
        var burnt = new Color(0.36f, 0.16f, 0.10f);
        return clean.Lerp(new Color(0.85f, 0.55f, 0.25f), (float)Math.Min(1, d / 0.3)).Lerp(burnt, (float)Math.Clamp((d - 0.3) / 0.7, 0, 1));
    }

    /// <summary>Repaint key for the campaign modes: the week, the selected army and its size.</summary>
    public static long RepaintKey(Simulation s, int selectedArmy)
    {
        var a = selectedArmy >= 0 ? s.FindArmy(selectedArmy) : null;
        return ((long)(s.State.Day / 5) << 20) ^ ((long)selectedArmy << 8) ^ (a == null ? 0 : (long)a.Location * 31 + (long)(a.Men / 500)) ^ s.OwnershipVersion;
    }
}
