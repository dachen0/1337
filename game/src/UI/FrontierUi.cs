using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The frontiers in the UI (docs/design/frontiers.md §9, §12 items 0 and 1). The shadow, read-only: the "Presence" map
/// mode (each realm's reach by channel, or the class of its frontiers) with a bar that picks which, and a province
/// section with the reach of each channel, its source, and the province's frontier edges with their exposure terms.
/// Claims and unheld land (stage 1): the "Unheld land" map mode, and a province section with the claims on unheld land,
/// foundings under way, the player's founding account with its button, the neighbours' accounts, and a post's men.
/// </summary>
public static class FrontierUi
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "Presence", Label = "Presence", Group = MapGroups.Realm, Order = 170,
            Tip = "How far each realm reaches, by channel (force, revenue, justice, market, religion), in messenger days from its " +
                  "seats, castles, fortresses, lords' seats, courts, markets and temples; or the class of each frontier (customary " +
                  "edge, march, open). Pick which above. A shadow: it computes and changes nothing.",
            Color = (x, p) => MapColor(x.Sim, p),
            RepaintKey = s => ((long)s.EconomyVersion << 24) + ((long)s.RealmVersion << 4) + (int)Shown,
            RepaintEveryDays = 30,
            Legend = x => Legend(x.Sim),
            Picker = () => new PresenceBar(),
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Unheld", Label = "Unheld land", Group = MapGroups.Realm, Order = 175,
            Tip = "Land nobody holds, who claims it, where a founding party is building a post, and the posts founded (in their " +
                  "holder's colour). A realm takes unheld land only by founding a post there.",
            Color = (x, p) => UnheldColor(x.Sim, p),
            RepaintKey = s => ((long)s.OwnerVersion << 32) + ((long)s.DiplomacyVersion << 8) + s.Foundings.Count,
            RepaintEveryDays = 30,
            Legend = x => UnheldLegend(),
        });
        r.Section(new SectionSpec
        {
            Id = "unheld", Tab = Tabs.Overview, Order = 150,
            Visible = x => x.Sim.Unheld(x.Id) || x.Sim.PostAt(x.Id) != null,
            Signature = x => ((long)x.Sim.OwnerVersion << 32) + ((long)x.Sim.DiplomacyVersion << 8) + x.Sim.Foundings.Count + (x.Sim.State.Day / 30 << 4),
            Build = (body, x) => UnheldRows(body, x.Sim, x.Id, x.Player),
        });
        r.Section(new SectionSpec
        {
            Id = "presence", Tab = Tabs.Holders, Order = 220,
            Signature = x => ((long)x.Sim.EconomyVersion << 24) + ((long)x.Sim.RealmVersion << 4) + x.Sim.OwnerVersion,
            Build = (body, x) => ProvinceRows(body, x.Sim, x.Id),
        });
    }

    /// <summary>What the map mode shows: a channel's reach, or the frontiers' classes.</summary>
    public enum View { Force, Revenue, Justice, Market, Religion, Edges }

    public static View Shown = View.Revenue;

    static readonly Color Paper = new(0.93f, 0.90f, 0.82f);
    static readonly Color Customary = new(0.55f, 0.70f, 0.50f), March = new(0.85f, 0.55f, 0.22f), Open = new(0.97f, 0.96f, 0.92f),
        Recorded = new(0.25f, 0.25f, 0.35f), Inland = new(0.80f, 0.78f, 0.72f);

    static ReachChannel Channel => (ReachChannel)(int)Shown;

    /// <summary>A realm's colour fading with its reach on the grip curve (1 at the source, a half at 10 days); paper where
    /// the channel does not reach (beyond its cap).</summary>
    public static Color MapColor(Simulation s, int p)
    {
        var ps = s.State.Provinces[p];
        var f = s.Frontiers();
        if (Shown == View.Edges)
        {
            var edges = f.EdgesOf.Length > p ? f.EdgesOf[p] : null;
            if (edges == null || edges.Count == 0) return ps.Owner < 0 ? MapView.Unowned : Inland;
            // The class with the most km of this province's frontier.
            var km = new double[4];
            foreach (int i in edges) km[(int)f.Edges[i].Class] += f.Edges[i].BorderKm;
            int best = 0;
            for (int c = 1; c < 4; c++) if (km[c] > km[best]) best = c;
            return ClassColor((EdgeClass)best);
        }
        if (ps.Owner < 0) return MapView.Unowned;
        double d = f.DaysOf(Channel, p);
        if (!(d <= f.CapOf(Channel, f.Input.MaxDays))) return Paper;
        return Paper.Lerp(Ui.Rgb(s.C(ps.Owner).Color), (float)s.GripFromDays(d));
    }

    static Color ClassColor(EdgeClass c) => c switch
    {
        EdgeClass.Customary => Customary, EdgeClass.March => March, EdgeClass.Open => Open, _ => Recorded,
    };

    static LegendSpec Legend(Simulation s)
    {
        var f = s.Frontiers();
        if (Shown == View.Edges)
        {
            var l = LegendSpec.Keys("Frontiers", (Customary, "customary edge"), (March, "march"), (Open, "open"), (Inland, "no frontier"));
            l.Note = "Customary: both sides collect and judge ordinarily and people live on both. March: a side reaches only by " +
                     "visits, posts or force, or is almost empty. Open: nothing reaches. No boundary record exists yet, so nothing " +
                     "is a recorded line. A province shows the class of most of its frontier; derived, never stored.";
            return l;
        }
        double cap = f.CapOf(Channel, f.Input.MaxDays);
        string note = Channel switch
        {
            ReachChannel.Force => $"From the capital's household, royal castles, fortresses (garrisons as finance prices them) and lords' retinues; patrols reach {Ui.F(cap, 1)} days.",
            ReachChannel.Revenue => $"From the crown's seats for its domain and each lord's seat for his land, as grip counts it; ordinary within {Ui.F(f.OrdinaryDays, 1)} days ({Ui.F(f.Rules.OrdinaryKm, 0)} km).",
            ReachChannel.Justice => $"The king's court at the capital and courthouses for all; bailiffs on the domain; lords' courts on their land. Ordinary within {Ui.F(f.OrdinaryDays, 1)} days.",
            ReachChannel.Market => $"From each realm's market towns, within {Ui.F(cap, 1)} days.",
            _ => "From temples; the church system is not built, so few realms have any.",
        };
        return LegendSpec.Scale($"{Simulation.ChannelName(Channel)} reach (each realm in its colour)", t => Paper.Lerp(new Color(0.35f, 0.30f, 0.25f), (float)t),
            "beyond reach", "at the source", note + " Paper: beyond reach.");
    }

    // ------------------------------------------------------------------ unheld land (stage 1)

    static readonly Color Sand = new(0.90f, 0.84f, 0.66f), Claimed = new(0.86f, 0.62f, 0.32f), Building = new(0.96f, 0.80f, 0.20f),
        Faded = new(0.78f, 0.78f, 0.76f), PostInk = new(0.30f, 0.45f, 0.30f);

    static LegendSpec UnheldLegend()
    {
        var l = LegendSpec.Keys("Unheld land", (Sand, "nobody's"), (Claimed, "nobody's, claimed"), (Building, "a post being built"),
            (Faded, "held (faded, in its holder's colour)"), (PostInk, "a post founded (its holder's colour)"));
        l.Note = "Possession arises only from a post founded there: men who set out paid, build in a season and stay. A claim on " +
                 "unheld land is a record and takes nothing.";
        return l;
    }

    static Color UnheldColor(Simulation s, int p)
    {
        var ps = s.State.Provinces[p];
        if (ps.Owner >= 0)
        {
            var own = Ui.Rgb(s.C(ps.Owner).Color);
            return s.PostAt(p) != null ? own : Faded.Lerp(own, 0.25f);
        }
        if (s.Map.Provinces[p].Impassable) return MapView.Unowned;
        if (s.FoundingAt(p) != null) return Building;
        return s.RecordedClaimsOn(p).Any() ? Claimed : Sand;
    }

    static void UnheldRows(VBoxContainer body, Simulation sim, int p, int player)
    {
        var ps = sim.State.Provinces[p];
        if (sim.PostAt(p) is { } post)
        {
            body.AddChild(Widgets.Header("Post"));
            body.AddChild(Ui.Text($"{post.Men:N0} men of {sim.CountryName(post.Holder)} since {new Date(post.Founded).Year}, paid {Ui.F(post.Men * post.PayPerMan, 2)} a month " +
                                  $"({Ui.F(post.PayPerMan * 1000, 1)} per 1,000) from the treasury.", 13, null,
                "A post founded in unheld country (frontiers stage 1). The men stay and are paid each month; stage 2 adds their " +
                "supply, health, stores and the post's account.", 360));
            foreach (var c in sim.RecordedClaimsOn(p))
                body.AddChild(Ui.Text($"Claim of {sim.CountryName(c.Claimant)}: {sim.ClaimProvenance(c)}", 13, Ui.Dim, width: 360));
            return;
        }
        body.AddChild(Widgets.Header("Unheld land"));
        body.AddChild(Ui.Text($"Nobody holds this land; {Ui.F(sim.TotalPop(p), 1)}k people live here. No one collects, levies or judges, " +
                              "and a realm takes it only by founding a post here.", 13, Ui.Dim, width: 360));
        foreach (var c in sim.RecordedClaimsOn(p))
            body.AddChild(Ui.Text($"Claimed by {sim.CountryName(c.Claimant)}: {sim.ClaimProvenance(c)}", 13, null,
                "A claim on unheld land is a record: it takes nothing and justifies no war, since nobody holds the land. It " +
                "counts against whoever founds a post here.", 360));
        if (sim.FoundingAt(p) is { } f)
        {
            body.AddChild(Ui.Text($"Men of {sim.CountryName(f.Country)} are building a post: {f.Men:N0} men from {sim.ProvinceName(f.From)}, " +
                                  $"{(sim.State.Day < f.Arrives ? $"arriving {new Date(f.Arrives)}" : "at work")}; it should stand on {new Date(f.Done)}.", 13, Ui.Gold, width: 360));
            return;
        }
        // The realms next to it, the player's first, each with its account.
        var realms = new SortedSet<int>();
        foreach (int n in sim.Map.Provinces[p].Neighbors)
            if (!sim.Map.Provinces[n].Sea && sim.State.Provinces[n].Owner >= 0) realms.Add(sim.State.Provinces[n].Owner);
        if (!sim.FrontiersOn || realms.Count == 0) return;
        if (player >= 0 && realms.Contains(player))
        {
            var a = sim.FoundingAccountFor(player, p);
            var b = sim.FoundingBreakdown(a);
            string tip = b.Format("A post here, over " + a.Horizon + " years", a.Net, 1);
            body.AddChild(Ui.Text($"Our account for a post here: {(a.Net >= 0 ? "+" : "")}{Ui.F(a.Net, 1)} gold over {a.Horizon} years " +
                                  $"(receipts {Ui.F(a.Receipts, 2)} a month, the post {Ui.F(a.PostPay, 2)} a month)", 13, a.Net > 0 ? Ui.Good : Ui.Bad, tip, 360));
            body.AddChild(Ui.Btn($"Found a post ({a.Men:N0} men, {Ui.F(a.OneOff, 1)}g now)", () => Main.I.Do(new FoundPostCmd(player, p)),
                a.Cannot ?? $"{a.Men:N0} men set out from {sim.ProvinceName(a.From)}, paid for {Ui.F(a.MarchDays, 0)} days' march and {Ui.F(a.WorkDays, 0)} days' work; " +
                             $"the land is ours when the post stands, and the men stay at {Ui.F(a.PostPay, 2)} a month.\n\n" + tip, a.Cannot != null));
        }
        var others = realms.Where(r => r != player).ToList();
        if (others.Count == 0) return;
        body.AddChild(Ui.Text("Next to it (each court founds once a year, at peace, where its account is positive):", 13, Ui.Dim, width: 360));
        var grid = Widgets.Grid(2);
        foreach (int r in others.Take(6))
        {
            var a = sim.FoundingAccountFor(r, p);
            string tip = sim.FoundingBreakdown(a).Format($"{sim.CountryName(r)}: a post here", a.Net, 1) + (a.Cannot != null ? $"\nCannot now: {a.Cannot}" : "");
            grid.AddChild(Ui.Text(sim.CountryName(r), 0, null, tip));
            grid.AddChild(Ui.Text($"{(a.Net >= 0 ? "+" : "")}{Ui.F(a.Net, 1)}", 0, a.Net > 0 && a.Cannot == null ? Ui.Gold : Ui.Dim, tip));
        }
        body.AddChild(grid);
    }

    // ------------------------------------------------------------------ the province section

    static void ProvinceRows(VBoxContainer body, Simulation sim, int p)
    {
        var f = sim.Frontiers();
        var ps = sim.State.Provinces[p];
        body.AddChild(Widgets.Header("Presence"));
        var grid = Widgets.Grid(2);
        foreach (var c in Enum.GetValues<ReachChannel>())
        {
            var b = sim.FrontierReach(f, p, c);
            double d = f.DaysOf(c, p);
            int si = f.Source[(int)c][p];
            string value = ps.Owner < 0 ? "nobody" : si < 0 || !double.IsFinite(d) ? "does not reach" : $"{Ui.F(d, 1)} days";
            Color? colour = ps.Owner < 0 || si < 0 || !(d <= f.CapOf(c, f.Input.MaxDays)) ? Ui.Dim : null;
            Widgets.StatRow(grid, Simulation.ChannelName(c), value, b.Format($"{Simulation.ChannelName(c)} reach, messenger days", double.IsFinite(d) ? d : 0, 1), colour);
        }
        body.AddChild(grid);
        var edges = f.EdgesOf.Length > p ? f.EdgesOf[p] : null;
        if (edges == null || edges.Count == 0) return;
        body.AddChild(Ui.Text("Frontier", 13, Ui.Dim));
        var eg = Widgets.Grid(2);
        foreach (int i in edges)
        {
            var e = f.Edges[i];
            var other = e.A.Province == p ? e.B : e.A;
            string who = other.Owner < 0 ? $"{sim.ProvinceName(other.Province)} (nobody's)" : $"{sim.ProvinceName(other.Province)} ({sim.C(other.Owner).Tag})";
            string terms = $"{Simulation.ClassName(e.Class)}, {Ui.F(e.BorderKm, 0)} km";
            var tip = sim.FrontierEdgeText(f, e) + "\nA shadow (frontiers stage 0): computed from today's state, never stored, read by no rule.";
            eg.AddChild(Ui.Text(who, 0, null, tip));
            eg.AddChild(Ui.Text(terms, 0, e.Class == EdgeClass.March ? Ui.Dim : null, tip));
        }
        body.AddChild(eg);
    }
}

/// <summary>Picks what the "Presence" map mode shows; visible only in that mode.</summary>
public partial class PresenceBar : PanelContainer
{
    readonly List<Button> buttons = new();
    bool built;

    public override void _Ready()
    {
        Visible = false;
        // Automation (screenshots): --presence=force|revenue|justice|market|religion|edges.
        foreach (var arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--presence=") && Enum.TryParse<FrontierUi.View>(arg["--presence=".Length..], true, out var v))
                FrontierUi.Shown = v;
    }

    void Build()
    {
        built = true;
        var row = Ui.Row(4, Ui.Text("Show:", 13, Ui.Dim));
        foreach (var v in Enum.GetValues<FrontierUi.View>())
        {
            string tip = v == FrontierUi.View.Edges ? "The class of each frontier: customary edge, march or open (frontiers.md §7)" : $"{v} reach in messenger days";
            var b = Ui.Btn(v.ToString(), () => { FrontierUi.Shown = v; Main.I.Map.MarkDirty(); Refresh(); }, tip);
            b.ToggleMode = true;
            b.SetMeta("view", (int)v);
            buttons.Add(b);
            row.AddChild(b);
        }
        AddChild(row);
    }

    public override void _Process(double delta)
    {
        var main = Main.I;
        bool show = !main.InMenu && main.Sim != null && main.Map.ModeId == "Presence";
        if (show && !built) Build();
        if (Visible != show) { Visible = show; Refresh(); }
    }

    void Refresh()
    {
        foreach (var b in buttons) b.SetPressedNoSignal((int)b.GetMeta("view") == (int)FrontierUi.Shown);
        ResetSize();
        var vp = GetViewportRect().Size;
        Position = new Vector2(vp.X - Size.X - 8, vp.Y - Size.Y - 54);
    }
}
