using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The Trade map mode's lines (docs/design/markets.md): last month's trade along each link between markets, from
/// town to town (by sea through the two ports), thicker for more value, with an arrowhead at the middle pointing the
/// way the goods went; dots on the market towns sized by their trade. Drawn in map coordinates with widths scaled by
/// the zoom, and redrawn only when the month's trade, the good shown or the zoom changes.
/// </summary>
public partial class TradeLayer : Node2D
{
    int seenVersion = -1, seenGood = -2;
    float seenZoom = -1;
    Simulation? seenSim;

    const int MaxLines = 220;
    internal static readonly Color Road = new(0.45f, 0.28f, 0.13f, 0.85f);
    internal static readonly Color River = new(0.16f, 0.50f, 0.52f, 0.85f);
    internal static readonly Color Sea = new(0.16f, 0.30f, 0.62f, 0.80f);
    static readonly Color Ink = new(0.14f, 0.11f, 0.09f, 0.85f); // one good's trade over its price colours

    public override void _Process(double delta)
    {
        var main = Main.I;
        var sim = main.Sim;
        bool on = !main.InMenu && main.Map.Is(MapMode.Trade) && sim != null && sim.MarketsOn;
        if (Visible != on) { Visible = on; QueueRedraw(); }
        if (!on) return;
        float zoom = main.Camera.Zoom.X;
        if (sim!.EconomyVersion != seenVersion || TradeUi.Good != seenGood || !ReferenceEquals(sim, seenSim) || Math.Abs(zoom - seenZoom) > 0.05f * seenZoom)
        {
            seenVersion = sim.EconomyVersion;
            seenGood = TradeUi.Good;
            seenZoom = zoom;
            seenSim = sim;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var main = Main.I;
        var sim = main.Sim;
        if (!Visible || sim?.State.Markets == null) return;
        long perf = Perf.Start();
        var ms = sim.State.Markets;
        var links = sim.MarketLinks;
        var map = sim.Map;
        float px = 1f / Math.Max(0.05f, main.Camera.Zoom.X); // one screen pixel in map units
        int good = TradeUi.Good;
        Vector2 At(int p) => new(map.Provinces[p].CenterX, map.Provinces[p].CenterY);

        // Value per link and direction.
        var value = new double[links.Count * 2];
        foreach (var f in ms.Flows)
        {
            if (good >= 0 && f.Good != good) continue;
            if (f.Link >= links.Count) continue;
            value[f.Link * 2 + (f.From == links[f.Link].A ? 0 : 1)] += f.Value;
        }
        var townTrade = new double[ms.List.Count];
        // The busiest links only (at most max_lines, each at least 3% of the busiest), so the map stays readable.
        var order = Enumerable.Range(0, links.Count).Where(li => value[li * 2] + value[li * 2 + 1] > 0)
            .OrderByDescending(li => value[li * 2] + value[li * 2 + 1]).ThenBy(li => li).Take(MaxLines).ToList();
        double top = order.Count > 0 ? value[order[0] * 2] + value[order[0] * 2 + 1] : 1;
        foreach (int li in order)
        {
            var l = links[li];
            double both = value[li * 2] + value[li * 2 + 1];
            if (both < top * 0.03) break;
            townTrade[l.A] += both;
            townTrade[l.B] += both;
            var pts = new List<Vector2> { At(ms.List[l.A].Town) };
            if (l.Mode == LinkMode.Sea)
            {
                if (l.PortA >= 0 && l.PortA != ms.List[l.A].Town) pts.Add(At(l.PortA));
                if (l.PortB >= 0 && l.PortB != ms.List[l.B].Town) pts.Add(At(l.PortB));
            }
            pts.Add(At(ms.List[l.B].Town));
            // The larger direction sets the arrow; the line's width shows both directions together.
            bool forward = value[li * 2] >= value[li * 2 + 1];
            if (!forward) pts.Reverse();
            float width = (float)(0.8 + 4.5 * Math.Sqrt(both / top)) * px;
            var color = good >= 0 ? Ink : l.Mode switch
            {
                LinkMode.Sea => Sea,
                LinkMode.River => River,
                _ => Road,
            };
            color.A = l.Mode == LinkMode.Sea ? 0.6f : 0.85f;
            var arr = MapWrap.Unwrap(pts.ToArray()); // across the seam, not across the map
            var (lo, hi) = MapWrap.XRange(arr);
            foreach (float dx in MapWrap.CopyOffsets(lo, hi))
            {
                DrawSetTransform(new Vector2(dx, 0));
                if (l.Mode != LinkMode.Sea) DrawPolyline(arr, new Color(0, 0, 0, 0.3f), width + 1.5f * px, true);
                DrawPolyline(arr, color, width, true);
                Arrow(arr, color, width, px);
            }
        }
        DrawSetTransform(Vector2.Zero);
        // Market towns: a dot sized by trade; ports get a ring.
        double maxTown = Math.Max(1e-9, townTrade.Max());
        for (int m = 0; m < ms.List.Count; m++)
        {
            var c0 = At(ms.List[m].Town);
            float r = (float)(2.5 + 4.5 * Math.Sqrt(townTrade[m] / maxTown)) * px;
            foreach (float dx in MapWrap.CopyOffsets(c0.X))
            {
                var c = c0 + new Vector2(dx, 0);
                DrawCircle(c, r + 1.5f * px, new Color(0.08f, 0.06f, 0.05f, 0.9f));
                DrawCircle(c, r, good >= 0 ? TradeUi.PriceColor(ms.List[m].Price[good] / Math.Max(1e-6, TradeUi.MeanPrice(sim, good))) : Ui.Gold);
                if (sim.PortOf(m) >= 0) DrawArc(c, r + 3 * px, 0, Mathf.Tau, 20, Sea, 1.5f * px, true);
            }
        }
        Perf.End("trade.draw", perf);
    }

    /// <summary>An arrowhead at the middle of the polyline, pointing along it.</summary>
    void Arrow(Vector2[] pts, Color color, float width, float px)
    {
        float total = 0;
        for (int i = 1; i < pts.Length; i++) total += pts[i].DistanceTo(pts[i - 1]);
        float half = total / 2, run = 0;
        for (int i = 1; i < pts.Length; i++)
        {
            float seg = pts[i].DistanceTo(pts[i - 1]);
            if (run + seg >= half && seg > 0)
            {
                var dir = (pts[i] - pts[i - 1]) / seg;
                var tip = pts[i - 1] + dir * (half - run) + dir * (4 * px + width);
                var side = new Vector2(-dir.Y, dir.X) * (3 * px + width);
                var back = tip - dir * (7 * px + 1.5f * width);
                DrawColoredPolygon(new[] { tip, back + side, back - side }, color.Lightened(0.15f));
                return;
            }
            run += seg;
        }
    }
}
