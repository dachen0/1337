using Godot;
using Sim;

namespace Game;

/// <summary>
/// Know-how in the UI (docs/design/technique.md), joined through the registry: the Know-how panel (top-bar button,
/// key K, "--technique" or "--panel=technique[:tag]"), the Know-how map mode (one practice's depth, picked above the
/// map-mode bar; "--mode=technique --practice=gunnery"), and the province panel's know-how lines.
/// </summary>
public static class TechniqueUi
{
    public const string ModeId = "Technique";

    /// <summary>The HUD's know-how panel.</summary>
    public static TechniquePanel Panel => (TechniquePanel)UiRegistry.I.FindPanel("technique")!.Node!;

    static double frontier = 1;
    static int frontierPractice = -1;
    static long frontierVersion = -1;

    /// <summary>The frontier of the practice the map shows, taken again when the practice or the depths change (the
    /// picker can change the practice between a repaint's preparation and its legend).</summary>
    static double Frontier(Simulation sim)
    {
        int k = Practice(sim);
        if (k < 0) return 1;
        if (k != frontierPractice || sim.TechniqueVersion != frontierVersion)
        {
            frontier = sim.PracticeFrontier(k).Depth;
            frontierPractice = k;
            frontierVersion = sim.TechniqueVersion;
        }
        return frontier;
    }

    [UiModule]
    static void Register(UiRegistry r)
    {
        r.Panel(new PanelSpec
        {
            Id = "technique", Title = "Know-how", Dock = Dock.Right, Order = 45,
            Create = () => new TechniquePanel(),
            // "--panel=technique[:<tag or id>]": a realm's know-how, the player's by default.
            Open = arg => Panel.Show(UiArgs.Country(arg)),
            IsOpen = () => Panel.Visible,
            Close = () => Panel.Close(),
            Toggle = () => { if (Main.I.Player >= 0) Panel.Show(Main.I.Player, toggle: true); },
            Key = Key.K, Flag = "technique", Button = TopBarSlot.Left, ButtonText = "Know-how",
            Tip = "Your realm's practices, advances and what the crown can do about them (K).",
            ButtonTip = (sim, pc) => sim.KnowHowOn ? "Your realm's practices, advances and what the crown can do about them (K)."
                                                   : "Know-how is switched off in this game (know_how_enabled).",
        });
        r.MapMode(new MapModeSpec
        {
            Id = ModeId, Label = "Know-how", Group = MapGroups.Economy, Order = 170,
            Tip = "Depth of a practice (choose which above): pale where it is little known, dark near the frontier.",
            RepaintKey = s => s.TechniqueVersion * 256L + TechniquePanel.MapPractice,
            Prepare = x => Frontier(x.Sim),
            Color = (x, p) => x.Sim.Data.Practices.Count == 0 ? new Color(0.62f, 0.60f, 0.55f) : TechniquePanel.MapColor(x.Sim, p, Frontier(x.Sim)),
            Legend = x =>
            {
                int k = Practice(x.Sim);
                if (k < 0) return null;
                var def = x.Sim.Data.Practices[k];
                return LegendSpec.Scale($"{def.Name}: depth", TechniquePanel.Gradient, $"{def.Floor:0.0} (the floor)",
                    $"{Frontier(x.Sim):0.00} (the frontier)", "1 is an ordinary place in 1337.");
            },
            Picker = () => new PracticePicker(),
        });
        r.Section(new SectionSpec
        {
            Id = "know-how", Tab = Tabs.People, Order = 750,
            Visible = x => x.Sim.KnowHowOn,
            Build = (body, x) => TechniquePanel.AddProvince(body, x.Sim, x.Id),
            Signature = x => x.Sim.TechniqueVersion * 256L + TechniquePanel.MapPractice,
        });
    }

    static int Practice(Simulation sim) =>
        sim.Data.Practices.Count == 0 ? -1 : Math.Clamp(TechniquePanel.MapPractice, 0, sim.Data.Practices.Count - 1);
}
