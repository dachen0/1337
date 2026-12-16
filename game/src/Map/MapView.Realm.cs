using Godot;
using Sim;

namespace Game;

/// <summary>The realm's map modes: Grip (how firmly each province's holder runs it) and Holders (domain and lordships).</summary>
public partial class MapView
{
    Color RealmColor(Simulation s, int p)
    {
        var ps = s.State.Provinces[p];
        if (ps.Owner < 0) return Unowned;
        if (Mode == MapMode.Grip) return Ui.Gradient(s.Grip(p));
        var baseColor = Ui.Rgb(s.C(ps.Owner).Color);
        if (ps.Holder < 0)
            return ps.GripSeat == p ? baseColor.Darkened(0.25f) : baseColor;
        // Each lordship a distinct shade of its country's colour; its seat darker.
        uint h = (uint)(ps.Holder + 1) * 2654435761u;
        float shift = ((h >> 8) % 1000) / 1000f;
        var shade = Color.FromHsv((baseColor.H + (shift - 0.5f) * 0.16f + 1f) % 1f,
            Mathf.Clamp(baseColor.S * (0.45f + 0.5f * ((h >> 18) % 100) / 100f), 0.1f, 1f),
            Mathf.Clamp(baseColor.V * (0.75f + 0.45f * ((h >> 4) % 100) / 100f), 0.25f, 1f));
        var lord = s.HolderOf(p);
        return lord != null && lord.Seat == p ? shade.Darkened(0.3f) : shade;
    }
}
