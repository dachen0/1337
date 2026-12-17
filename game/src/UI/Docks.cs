using Godot;

namespace Game;

/// <summary>
/// The dock manager: the left dock holds the selection (province or army), the right dock one panel (country,
/// character, market, chronicle, ledger). Opening a panel in an occupied dock closes the one there; the manager
/// places the occupants between the top bar (and alerts) and the bars at the bottom, so panels never overlap; Esc
/// closes the newest. Panels only open and close themselves (their PanelSpec's IsOpen and Close); the manager
/// notices. A docked panel the HUD made (Create) without IsOpen or Close is open while its node is visible, and
/// closes by hiding it, so a module that only sets Dock gets the rule too.
/// </summary>
public sealed class Docks
{
    const float Margin = 8;

    readonly Dictionary<Dock, PanelSpec?> occupant = new() { [Dock.Left] = null, [Dock.Right] = null };
    /// <summary>Open docked panels, oldest first (Esc closes the last).</summary>
    readonly List<PanelSpec> opened = new();
    readonly Dictionary<Control, Rect2> placed = new();

    /// <summary>Space taken at the top (top bar, alerts) and at the bottom of each side.</summary>
    public float Top = 56, BottomLeft = 205, BottomRight = 52;

    public PanelSpec? Occupant(Dock d) => occupant.GetValueOrDefault(d);

    /// <summary>Notices panels that opened or closed since the last frame, and places the occupants.</summary>
    public void Update(Vector2 viewport)
    {
        foreach (var spec in UiRegistry.I.Panels)
        {
            if (spec.Dock is not (Dock.Left or Dock.Right) || (spec.IsOpen == null && spec.Node == null)) continue;
            bool open = SafeIsOpen(spec); // false for a lazily made panel not made yet
            var cur = occupant[spec.Dock];
            if (open && cur != spec)
            {
                if (cur != null && SafeIsOpen(cur)) CloseOf(cur);
                occupant[spec.Dock] = spec;
                opened.Remove(spec);
                opened.Add(spec);
                if (cur != null) opened.Remove(cur);
            }
            else if (!open && cur == spec)
            {
                occupant[spec.Dock] = null;
                opened.Remove(spec);
            }
        }
        var left = occupant[Dock.Left];
        float leftEnd = Margin;
        if (left?.Node is { } ln && ln.Visible)
        {
            Place(ln, Margin, left.Width, left.FitHeight, BottomLeft, viewport);
            leftEnd = Margin + left.Width;
        }
        var right = occupant[Dock.Right];
        if (right?.Node is { } rn && rn.Visible)
        {
            float room = viewport.X - leftEnd - 2 * Margin;
            Place(rn, viewport.X - Margin, right.Width > 0 ? Math.Min(right.Width, room) : room, right.FitHeight, BottomRight, viewport, fromRight: true);
        }
    }

    static bool SafeIsOpen(PanelSpec p)
    {
        try
        {
            if (p.IsOpen != null) return p.IsOpen();
            return p.Node is { } n && GodotObject.IsInstanceValid(n) && n.Visible;
        }
        catch (Exception) { return false; }
    }

    static void CloseOf(PanelSpec p)
    {
        if (p.Close != null) p.Close();
        else if (p.Node is { } n && GodotObject.IsInstanceValid(n)) n.Visible = false;
    }

    /// <summary>Places a panel from x (its left edge, or its right edge if fromRight: then a panel whose content needs
    /// more room grows leftwards, staying on the screen).</summary>
    void Place(Control c, float x, float width, bool fitHeight, float bottom, Vector2 viewport, bool fromRight = false)
    {
        var rect = new Rect2(fromRight ? x - width : x, Top, width, fitHeight ? 0 : viewport.Y - Top - bottom);
        if (placed.TryGetValue(c, out var was) && was == rect) return;
        placed[c] = rect;
        c.AnchorLeft = c.AnchorRight = c.AnchorTop = c.AnchorBottom = 0;
        c.GrowHorizontal = fromRight ? Control.GrowDirection.Begin : Control.GrowDirection.End;
        c.GrowVertical = Control.GrowDirection.End;
        c.OffsetLeft = rect.Position.X;
        c.OffsetRight = rect.End.X;
        c.OffsetTop = rect.Position.Y;
        c.OffsetBottom = fitHeight ? rect.Position.Y : rect.End.Y;
        if (fitHeight) c.Size = new Vector2(rect.Size.X, 0); // as tall as its content
    }

    /// <summary>Esc: closes the newest open docked panel that Esc closes. False if none.</summary>
    public bool CloseNewest()
    {
        for (int i = opened.Count - 1; i >= 0; i--)
        {
            var p = opened[i];
            if (!p.EscCloses || (p.Close == null && p.Node == null) || !SafeIsOpen(p)) continue;
            CloseOf(p);
            return true;
        }
        return false;
    }
}
