using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The known world in the UI (docs/design/known_world.md §8, §16): the "Known world" map mode draws what the focus
/// court (the player, the menu's pick, or the selected province's owner) knows of each place, by grade and by the age of
/// its news; hovering a place shows why it is known: who brought it, when, through how many hands, and who held it then.
/// With the orders on (KW1), every other map mode is drawn by what the player's court knows (<see cref="Fog"/>): blank
/// where it knows nothing, faded where it has only a rumour or a report.
/// </summary>
public static class KnownWorldUi
{
    public const string ModeId = "KnownWorld";

    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = ModeId, Label = "Known world", Group = MapGroups.Political, Order = 60,
            Tip = "What the court of the focus realm knows of each place, and how well: a chart (sailed or held, in its own " +
                  "records), an itinerary (the way there: armies, fleets, envoys), a report (that it is there and roughly what: " +
                  "war, embargo, a post), a rumour, or nothing. Faded where the news is old. Hover a place for who brought the " +
                  "knowledge and when.",
            Color = (x, p) => MapColor(x.Sim, x.Focus, p),
            RepaintKey = s => ((long)(s.State.KnownWorld?.Passes ?? -1) << 32) + s.OwnerVersion,
            Legend = x => Legend(x.Sim, x.Focus),
        });
        r.MapLayer(new MapLayerSpec { Id = "known_world", Order = 200, Create = () => new KnownWorldLayer() });
    }

    internal static readonly Color Nothing = new(0.27f, 0.25f, 0.23f), Rumour = new(0.70f, 0.62f, 0.50f),
        Report = new(0.90f, 0.74f, 0.38f), Itinerary = new(0.55f, 0.74f, 0.47f), Chart = new(0.20f, 0.52f, 0.46f),
        Faded = new(0.58f, 0.56f, 0.52f), Off = new(0.80f, 0.76f, 0.64f);

    /// <summary>News older than this many years is drawn at its faintest.</summary>
    const double OldYears = 100;

    public static Color GradeColor(KnownGrade g) => g switch
    {
        KnownGrade.Chart => Chart, KnownGrade.Itinerary => Itinerary, KnownGrade.Report => Report, KnownGrade.Rumour => Rumour, _ => Nothing,
    };

    static Color MapColor(Simulation s, int court, int p)
    {
        if (!s.KnownWorldOn || court < 0) return Off;
        var ps = s.State.Provinces[p];
        if (ps.Owner == court) return Ui.Rgb(s.C(court).Color);
        var g = s.Knows(court, p);
        if (g == KnownGrade.Unknown) return Nothing;
        var v = s.KnownViewOf(court);
        if (s.GradeAt(v, p) < g) return GradeColor(g); // known through a tie: current
        // The age of the news of the unit the grade comes from (the coast's sea zone, where the coast is known from it).
        var units = s.KnownUnits;
        int u = units.UnitOf[p];
        if (v.Grade[u] < g)
            foreach (int q in s.Map.Provinces[p].Neighbors)
                if (s.Map.Provinces[q].Sea && v.Grade[units.UnitOf[q]] == g) { u = units.UnitOf[q]; break; }
        int age = v.Via[u] == KnownVia.Contact ? 0 : Math.Max(0, s.KnownMonth - v.AsOf[u]);
        float fade = (float)Math.Clamp(age / 12.0 / OldYears, 0, 1) * 0.6f;
        return GradeColor(g).Lerp(Faded, fade);
    }

    static readonly Color Blank = new(0.36f, 0.33f, 0.29f);

    /// <summary>
    /// The player's map drawn by grade (KW1, with the orders on; not in this mode, which draws it already): where its
    /// court knows nothing the parchment is blank, a rumour or a report fades the colour, an itinerary or a chart shows
    /// it as it is.
    /// </summary>
    public static Color Fog(MapContext x, MapModeSpec spec, int p, Color c)
    {
        var s = x.Sim;
        if (!s.KnownOrdersOn || x.Player < 0 || spec.Id == ModeId) return c;
        return s.Knows(x.Player, p) switch
        {
            KnownGrade.Unknown => Blank,
            KnownGrade.Rumour => c.Lerp(Faded, 0.7f),
            KnownGrade.Report => c.Lerp(Faded, 0.4f),
            _ => c,
        };
    }

    static LegendSpec Legend(Simulation s, int court)
    {
        if (!s.KnownWorldOn)
        {
            var off = LegendSpec.Keys("Known world (off)", (Off, "everyone knows everything"));
            off.Note = "The known world is off in this game (the known_world_on mod turns it on for a new game).";
            return off;
        }
        if (court < 0)
        {
            var none = LegendSpec.Keys("Known world", (Off, "no court chosen"));
            none.Note = "Select a province, or play a realm, to see what its court knows.";
            return none;
        }
        var l = LegendSpec.Keys($"Known to {s.CountryName(court)}", (Ui.Rgb(s.C(court).Color), "its own land"), (Chart, "chart"),
            (Itinerary, "itinerary"), (Report, "report"), (Rumour, "rumour"), (Nothing, "nothing"));
        var v = s.KnownViewOf(court);
        int known = 0;
        for (int u = 0; u < s.KnownUnits.Land; u++) if (v.Grade[u] >= KnownGrade.Report) known++;
        l.Note = $"Chart: sailed or held, in its own records. Itinerary: the way there. Report: that it is there and what. Rumour: " +
                 $"a name. Fainter where the news is older (faintest at {OldYears:F0} years). It knows {known} of {s.KnownUnits.Land} " +
                 $"lands at report or better. Hover a place for who brought the news." +
                 (s.KnownOrdersOn ? " Its orders need it: a report to declare war or name an embargo, an itinerary to send an envoy, an army or a fleet." : "");
        return l;
    }
}

/// <summary>Under the hover label, while the "Known world" mode is on: why the focus court knows the place under the
/// pointer (KnownReason). Drawn in screen space on the overlay's canvas layer.</summary>
public partial class KnownWorldLayer : Node2D
{
    readonly ReasonBox box = new();

    public override void _Ready()
    {
        var layer = new CanvasLayer { Layer = 1 };
        AddChild(layer);
        layer.AddChild(box);
    }

    public override void _Process(double delta)
    {
        var main = Main.I;
        var sim = main.Sim;
        bool on = !main.InMenu && sim != null && sim.KnownWorldOn && main.Map.ModeId == KnownWorldUi.ModeId && main.HoverProvince >= 0 && main.FocusCountry >= 0;
        box.Show(on ? sim : null, on ? main.FocusCountry : -1, on ? main.HoverProvince : -1, main.MousePosition);
    }

    partial class ReasonBox : Node2D
    {
        List<string> lines = new();
        int court = -1, province = -1, passes = -1;
        Vector2 at;

        public void Show(Simulation? sim, int c, int p, Vector2 mouse)
        {
            if (sim == null) { if (lines.Count > 0) { lines = new(); QueueRedraw(); } return; }
            int ps = sim.State.KnownWorld!.Passes;
            if (c != court || p != province || ps != passes)
            {
                court = c; province = p; passes = ps;
                lines = sim.KnownReason(c, p);
                QueueRedraw();
            }
            if (mouse != at) { at = mouse; QueueRedraw(); }
        }

        public override void _Draw()
        {
            if (lines.Count == 0) return;
            var font = ThemeDB.FallbackFont;
            const int size = 13, lineH = 17;
            float w = 0;
            foreach (var l in lines) w = Math.Max(w, font.GetStringSize(l, HorizontalAlignment.Left, -1, size).X);
            var pos = at + new Vector2(18, 18 + 42 + 4); // under the standard two-line label (MapOverlay)
            var box = new Rect2(pos, new Vector2(w + 16, lines.Count * lineH + 10));
            var vp = GetViewportRect().Size;
            if (box.End.X > vp.X) box.Position = new Vector2(Math.Max(0, vp.X - box.Size.X), box.Position.Y);
            if (box.End.Y > vp.Y) box.Position = new Vector2(box.Position.X, Math.Max(0, at.Y - 22 - box.Size.Y));
            DrawRect(box, new Color(0.08f, 0.07f, 0.06f, 0.92f));
            DrawRect(box, Ui.BorderColor, false, 1);
            for (int i = 0; i < lines.Count; i++)
                DrawString(font, box.Position + new Vector2(8, 18 + i * lineH), lines[i], HorizontalAlignment.Left, -1, size, i == 0 ? Ui.Gold : Ui.TextColor);
        }
    }
}
