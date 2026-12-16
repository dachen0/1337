using Godot;

namespace Game;

/// <summary>
/// The map-mode buttons, one per registered mode (<see cref="MapModeSpec"/>) in order. A mode's picker (the trade
/// good) is made by the HUD and shows itself while its mode is on.
/// </summary>
public partial class MapModeBar : PanelContainer
{
    readonly List<(MapModeSpec Spec, Button Button)> buttons = new();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.KeepSize, 8);
        GrowHorizontal = GrowDirection.Begin;
        GrowVertical = GrowDirection.Begin;
        var row = Ui.Row(4);
        foreach (var spec in UiRegistry.I.MapModes)
        {
            string id = spec.Id;
            var b = Ui.Btn(spec.Label, () => Main.I.SetMapMode(id), spec.Tip);
            b.ToggleMode = true;
            b.AddThemeFontSizeOverride("font_size", 13); // fifteen modes fit beside the message log
            buttons.Add((spec, b));
            row.AddChild(b);
        }
        AddChild(row);
    }

    public void Refresh()
    {
        foreach (var (spec, b) in buttons) b.SetPressedNoSignal(Main.I.Map.ModeSpec == spec);
    }
}
