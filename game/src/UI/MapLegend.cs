using Godot;

namespace Game;

/// <summary>
/// The legend of the map mode on show (<see cref="MapModeSpec.Legend"/>), bottom left above the news: a title, a
/// gradient with its two ends, swatches with names, a note. Built from the context of the map's last repaint, and
/// again with each repaint, so it says what the colours say.
/// </summary>
public partial class MapLegend : PanelContainer
{
    VBoxContainer body = null!;
    (MapModeSpec? Spec, int Repaints) builtFor;
    const int Width = 280;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        body = Ui.Column(3);
        body.CustomMinimumSize = new Vector2(Width, 0);
        AddChild(body);
        Visible = false;
    }

    public void Refresh()
    {
        var main = Main.I;
        var map = main.Map;
        if (main.Sim == null || main.InMenu) { Visible = false; return; }
        var key = (map.ModeSpec, map.Repaints);
        if (key == builtFor) return;
        builtFor = key;
        LegendSpec? legend = null;
        try { legend = map.ModeSpec.Legend?.Invoke(map.Context.Sim == null ? new MapContext { Sim = main.Sim } : map.Context); }
        catch (Exception e) { GD.PushError($"Legend of {map.ModeSpec.Id} failed: {e.Message}"); }
        Ui.Clear(body);
        if (legend == null) { Visible = false; return; }
        Build(legend);
        Visible = body.GetChildCount() > 0;
        ResetSize();
    }

    void Build(LegendSpec l)
    {
        if (l.Title.Length > 0) body.AddChild(Ui.Text(l.Title, 13, Ui.Gold));
        Widgets.AddHelp(body, Main.I.Map.ModeSpec.HelpTopic);
        if (l.Gradient != null)
        {
            var bar = new HBoxContainer();
            bar.AddThemeConstantOverride("separation", 0);
            const int steps = 32;
            for (int i = 0; i < steps; i++)
                bar.AddChild(new ColorRect { Color = l.Gradient((i + 0.5) / steps), CustomMinimumSize = new Vector2(Width / (float)steps, 12), MouseFilter = MouseFilterEnum.Ignore });
            body.AddChild(bar);
            body.AddChild(Ui.Row(4, Ui.Text(l.Low, 12, Ui.Dim), Ui.Spacer(), Ui.Text(l.High, 12, Ui.Dim)));
        }
        if (l.Swatches.Count > 0)
        {
            var grid = new GridContainer { Columns = l.Swatches.Count > 6 ? 2 : 1, MouseFilter = MouseFilterEnum.Ignore };
            grid.AddThemeConstantOverride("h_separation", 12);
            grid.AddThemeConstantOverride("v_separation", 2);
            foreach (var (color, label) in l.Swatches)
            {
                var name = Ui.Text(label, 12);
                name.ClipText = true;
                name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                name.CustomMinimumSize = new Vector2(l.Swatches.Count > 6 ? Width / 2f - 30 : Width - 24, 0);
                grid.AddChild(Ui.Row(6, Ui.Swatch(color, 12), name));
            }
            body.AddChild(grid);
        }
        if (l.Note.Length > 0) body.AddChild(Ui.Text(l.Note, 12, Ui.Dim, null, Width));
    }
}
