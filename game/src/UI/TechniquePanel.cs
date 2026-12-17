using System.Text;
using Godot;
using Sim;
using Sim.Data;

namespace Game;

/// <summary>
/// Know-how of a realm (PLAN.md §5.7): each practice's depth in the realm (its own workshops) and what it can use
/// (made or bought), its trend with the reasons, the frontier, the advances recognised and those within reach, and
/// for the player the crown's levers with their cost, effect and who they anger. Opened from the top bar.
/// Automation: "-- --technique" opens it for the player; "--practice=gunnery" picks the practice of the map mode.
/// </summary>
public partial class TechniquePanel : PanelContainer, IHudPanel
{
    /// <summary>Practice shown by the know-how map mode.</summary>
    public static int MapPractice;

    VBoxContainer body = null!;
    int country = -1;
    (int Country, int Version, int Economy, int Month, int Player) builtFor = (-2, -1, -1, -1, -2);

    public override void _Ready()
    {
        AnchorLeft = 1; AnchorRight = 1; AnchorTop = 0; AnchorBottom = 1;
        OffsetLeft = -8 - 600; OffsetRight = -8; OffsetTop = 56; OffsetBottom = -112;
        GrowHorizontal = GrowDirection.Begin;
        body = Ui.Column(4);
        body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        margin.AddThemeConstantOverride("margin_right", 12);
        margin.AddChild(body);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(margin);
        AddChild(scroll);
        Visible = false;
        foreach (var a in OS.GetCmdlineUserArgs())
            if (a.StartsWith("--practice=")) PickFromArg = a["--practice=".Length..];
    }

    /// <summary>Practice id given on the command line, applied once the data is loaded.</summary>
    public static string? PickFromArg;

    public void Show(int c, bool toggle = false)
    {
        if (toggle && Visible && country == c) { Close(); return; }
        country = c;
        Visible = c >= 0;
        if (Visible) Main.I.Hud.Characters.Close();
        builtFor = (-2, -1, -1, -1, -2);
        Main.I.Hud.MarkDirty();
    }

    public void Close()
    {
        Visible = false;
        country = -1;
    }

    public void Refresh()
    {
        var main = Main.I;
        if (main.InMenu) { Visible = false; return; }
        var sim = main.Sim;
        ApplyPickArg(sim);
        if (!Visible) return;
        if (country < 0 || country >= sim.State.Countries.Count || !sim.State.Countries[country].Alive) { Close(); return; }
        var key = (country, sim.TechniqueVersion, sim.EconomyVersion, sim.State.Day / 30, main.Player);
        if (key == builtFor) return;
        builtFor = key;
        Ui.Clear(body);
        Build(sim, country, main.Player);
    }

    internal static void ApplyPickArg(Simulation sim)
    {
        if (PickFromArg == null) return;
        int k = sim.Data.Practices.IndexOf(PickFromArg);
        if (k >= 0) MapPractice = k;
        PickFromArg = null;
    }

    // ------------------------------------------------------------------ the realm

    void Build(Simulation sim, int c, int player)
    {
        var cs = sim.C(c);
        bool mine = c == player;
        body.AddChild(Ui.Row(8, Ui.Swatch(Ui.Rgb(cs.Color)), Ui.Text($"Know-how of {cs.Name}", 18, Ui.Gold), Ui.Spacer(), Ui.Btn(" x ", Close, "Close")));
        body.AddChild(Ui.Text("Depth is how well a practice is known: 1 is an ordinary place in 1337. It grows where the work is done, " +
                              "is learned from deeper neighbours and ports, and is lost where people die or the work stops.", 13, Ui.Dim, null, 570));

        // Practice table.
        var grid = new GridContainer { Columns = mine ? 7 : 6 };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 2);
        foreach (var h in new[] { "Practice", "Realm", "Best place", "Per decade", "Frontier", "Map" })
            grid.AddChild(Ui.Text(h, 13, Ui.Dim, HeaderTip(h)));
        if (mine) grid.AddChild(Ui.Text("Crown", 13, Ui.Dim, "Hire masters for your capital, grant a patent there, or forbid the practice."));
        int cap = cs.Capital;
        for (int k = 0; k < sim.Data.Practices.Count; k++)
        {
            var def = sim.Data.Practices[k];
            double realm = sim.RealmDepth(c, k);
            var (best, at) = sim.RealmBest(c, k);
            var (front, fat) = sim.PracticeFrontier(k);
            var rb = new Breakdown();
            double rate = at >= 0 ? sim.DepthChange(k, at, rb) : 0;
            bool banned = sim.IsBanned(c, k);
            grid.AddChild(Ui.Text(def.Name + (banned ? " (forbidden)" : ""), 14, banned ? Ui.Bad : null, PracticeTip(sim, k), 0));
            grid.AddChild(Ui.Text(Ui.F(realm, 2), 14, null,
                $"Average over the realm, weighted by land: {Ui.F(realm, 2)}.\nWhat the realm can use (made here or bought from neighbours and ports): {Ui.F(sim.RealmDepth(c, k, use: true), 2)}."));
            grid.AddChild(Ui.Text(at >= 0 ? $"{Ui.F(best, 2)} {Short(sim.ProvinceName(at))}" : "-", 14, null,
                at >= 0 ? WhyTip(sim, k, at, rate, rb) : null));
            grid.AddChild(Ui.Text(Ui.Signed(rate * 10, 2), 14, rate > 0.001 ? Ui.Good : rate < -0.001 ? Ui.Bad : Ui.Dim,
                at >= 0 ? WhyTip(sim, k, at, rate, rb) : null));
            string frontTip = fat >= 0
                ? $"Deepest anywhere: {Ui.F(front, 2)} in {sim.ProvinceName(fat)} ({OwnerName(sim, fat)}).\n" +
                  (front - best > 0.3 ? $"Your best is {Ui.F(front - best, 2)} behind. Catching up with a deeper neighbour is much faster than pushing the frontier." : "Your best place is at or near the frontier.")
                : "";
            grid.AddChild(Ui.Text(Ui.F(front, 2), 14, front - best > 0.6 ? Ui.Bad : null, frontTip));
            int kk = k;
            var mapBtn = Ui.Btn(MapPractice == k ? "shown" : "show", () => ShowOnMap(kk), $"Show {def.Name.ToLowerInvariant()} on the map.");
            grid.AddChild(mapBtn);
            if (mine) grid.AddChild(Levers(sim, c, k, cap));
        }
        body.AddChild(grid);

        AddArmsSupply(sim, c, mine);
        if (mine) AddCrownPolicies(sim, c);
        AddAdvances(sim, c);
        AddComing(sim, c);
        AddMasters(sim, c);
    }

    static string HeaderTip(string h) => h switch
    {
        "Realm" => "Average depth over the realm's provinces.",
        "Best place" => "The deepest province the realm owns: the best workshop the crown can employ.",
        "Per decade" => "Change in the best place over the next ten years at the present rate. Hover for the reasons.",
        "Frontier" => "The deepest place in the known world.",
        _ => "",
    };

    static string Short(string s) => s.Length > 13 ? s[..12] + "." : s;

    static string OwnerName(Simulation sim, int p)
    {
        int o = sim.State.Provinces[p].Owner;
        return o >= 0 ? sim.CountryName(o) : "nobody";
    }

    static void ShowOnMap(int k)
    {
        MapPractice = k;
        Main.I.SetMapMode(TechniqueUi.ModeId);
        Main.I.Map.MarkDirty();
    }

    /// <summary>The breakdown of a practice's yearly change in a province, its activity and what holds it back.</summary>
    public static string WhyTip(Simulation sim, int k, int p, double rate, Breakdown rb)
    {
        var def = sim.Data.Practices[k];
        var ab = new Breakdown();
        double act = sim.PracticeActivity(k, p, ab);
        var sb = new StringBuilder();
        sb.AppendLine($"{def.Name} in {sim.ProvinceName(p)}: depth {Ui.F(sim.Depth(k, p), 2)}");
        sb.AppendLine(rb.Format("Change per year", rate, 3));
        sb.AppendLine();
        sb.Append(ab.Format("Activity (work done in the practice)", act, 2));
        return sb.ToString();
    }

    static string PracticeTip(Simulation sim, int k)
    {
        var def = sim.Data.Practices[k];
        var sb = new StringBuilder();
        sb.AppendLine(def.Description);
        if (def.Supports.Length > 0)
            sb.AppendLine("Leans on: " + string.Join(", ", def.Supports.Select(s => $"{sim.Data.Practices[s.Practice].Name} (can be at most {Ui.F(s.Lead, 1)} ahead of it)")));
        if (def.LabourSaving > 0) sb.AppendLine("Saves labour: grows faster where wages are high.");
        sb.AppendLine("Effects:");
        foreach (var e in def.Effects) sb.AppendLine("  " + EffectText(sim, e));
        if (def.Buy != null) sb.AppendLine($"  {def.Buy.Label} can be bought abroad for the army ({Ui.F(def.Buy.CostPerRegiment, 2)} gold per regiment a month per depth behind).");
        var adv = sim.Data.Advances.All.Where(a => a.Needs.Any(n => n.Practice == k)).Select(a => a.Name).ToList();
        if (adv.Count > 0) sb.Append("Advances: " + string.Join(", ", adv));
        return sb.ToString().TrimEnd();
    }

    static string EffectText(Simulation sim, PracticeEffect e)
    {
        string what = e.Key == PracticeEffect.JobOutput
            ? "Output of " + (e.Jobs.Count > 0 ? string.Join(", ", e.Jobs) : e.Goods.Count > 0 ? string.Join(", ", e.Goods) : e.Class ?? "all jobs")
            : e.Key.Replace('_', ' ');
        string where = e.Scope switch
        {
            "realm" => " (realm average)",
            "court" => " (at the capital)",
            "army" => e.Army == "raised" ? " (where the army was raised)" : " (what its paymaster can make or buy)",
            _ => " (in the province)",
        };
        double per = e.PerDepth;
        string pct = Math.Abs(per) < 1 ? $"{Ui.Signed(per * 100, 0)}% per depth" : $"{Ui.Signed(per, 2)} per depth";
        return $"{char.ToUpperInvariant(what[0])}{what[1..]}{where}: {pct} above {Ui.F(e.BaseDepth, 1)}";
    }

    Control Levers(Simulation sim, int c, int k, int cap)
    {
        var def = sim.Data.Practices[k];
        var pd = sim.Data.PracticeDefines;
        var row = Ui.Row(2);
        int kk = k;
        // Hire masters for the capital.
        var (from, gap, cost, why) = cap >= 0 ? sim.HireOffer(c, k, cap) : (-1, 0, 0, "No capital");
        string hireTip = why ?? $"Hire masters of {def.Name.ToLowerInvariant()} from {sim.ProvinceName(from)} (depth {Ui.F(sim.Depth(k, from), 2)}) to settle in {sim.ProvinceName(cap)}.\n" +
                         $"Cost: {Ui.F(cost, 0)} gold. They raise the depth there by up to {Ui.F(pd.HireShare * gap, 2)} on arrival, and their example spreads.\n" +
                         $"Angers: the burghers of {sim.ProvinceName(cap)} ({Ui.F(pd.HireGrievance * 100, 0)} satisfaction for {pd.HireGrievanceYears} years).\nOnce a year at most.";
        row.AddChild(Ui.Btn("Hire", () => Main.I.Do(new HireMastersCmd(c, def.Id, cap)), hireTip, why != null));
        // Patent at the capital.
        bool patent = sim.RealmHasPatent(c, k);
        string patentTip = patent ? "A patent in this practice is in force." :
            $"Grant a {pd.PatentYears}-year monopoly in {def.Name.ToLowerInvariant()} to {sim.ProvinceName(cap)}: the work there deepens {Ui.F(pd.PatentDoing, 1)}x as fast, " +
            $"masters are drawn to it, but the rest of the realm learns from it only {Ui.Pct(pd.PatentSpread)} as fast.\n" +
            $"Angers: the realm's burghers ({Ui.F(pd.PatentGrievance * 100, 0)} satisfaction while it lasts).";
        row.AddChild(Ui.Btn("Patent", () => Main.I.Do(new GrantPatentCmd(c, def.Id, cap)), patentTip, patent || cap < 0));
        // Ban.
        bool banned = sim.IsBanned(c, k);
        string pleased = def.BanPleasesClass >= 0 ? $"\nPleases: {sim.Data.PopClasses[def.BanPleasesClass].Name} ({Ui.Signed(pd.BanPleases * 100, 0)} satisfaction)." : "";
        string banTip = banned ? "Lift the ban: the practitioners may work again." :
            $"Forbid {def.Name.ToLowerInvariant()}: it is lost at {Ui.F(pd.BanLoss, 2)} depth a year, masters leave for other realms and nobody comes to teach it.\n" +
            $"Angers: its practitioners ({Ui.F(pd.BanAngers * 100, 0)} satisfaction).{pleased}";
        row.AddChild(Ui.Btn(banned ? "Allow" : "Ban", () => Main.I.Do(new BanPracticeCmd(c, def.Id, !banned)), banTip));
        return row;
    }

    // ------------------------------------------------------------------ arms, policy, advances, masters

    void AddArmsSupply(Simulation sim, int c, bool mine)
    {
        var buyable = Enumerable.Range(0, sim.Data.Practices.Count).Where(k => sim.Data.Practices[k].Buy != null).ToList();
        if (buyable.Count == 0) return;
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Arms for the armies"));
        foreach (int k in buyable)
        {
            var def = sim.Data.Practices[k];
            var pb = new Breakdown();
            double pay = sim.PaymasterDepth(c, k, pb);
            bool buying = sim.IsBuying(c, k);
            double gap = sim.BuyGap(c, k);
            var (use, via) = sim.RealmBest(c, k, use: true);
            string tip = pb.Format($"{def.Buy!.Label}: what our armies are equipped with", pay) +
                         $"\n\nThe best to be had through our ports and borders: {Ui.F(use, 2)}" + (via >= 0 ? $" (via {sim.ProvinceName(via)})" : "") + ".\n" +
                         $"Buying abroad costs {Ui.F(def.Buy.CostPerRegiment, 2)} gold per regiment a month for each depth our workshops lag" +
                         (gap > 0 ? $" (now {Ui.F(gap, 2)} behind)." : ".") + "\nNo one sells to a crown in debt. Buying does not teach our own workshops.";
            var line = Ui.Row(8, Ui.Text($"{def.Buy.Label}: depth {Ui.F(pay, 2)}" + (buying ? " (buying abroad)" : ""), 14, null, tip));
            if (mine)
            {
                int kk = k;
                line.AddChild(Ui.Spacer());
                line.AddChild(Ui.Btn(buying ? "Stop buying" : "Buy abroad", () => Main.I.Do(new BuyAbroadCmd(c, def.Id, !buying)), tip));
            }
            body.AddChild(line);
        }
    }

    void AddCrownPolicies(Simulation sim, int c)
    {
        var pd = sim.Data.PracticeDefines;
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Guilds and minorities"));
        int g = sim.GuildPolicy(c);
        string backTip = $"Confirm the guilds' privileges: masters keep their secrets, so crafts are forgotten {Ui.Pct(pd.BackGuildForget)} as fast, " +
                         $"but the guilds resist new ways ({Ui.F(pd.BackGuildResistance, 1)}x resistance).\nPleases: burghers ({Ui.Signed(pd.BackGuildSatisfaction * 100, 0)} satisfaction).";
        string breakTip = $"Override the guilds: anyone may practise a craft. New ways meet {Ui.Pct(pd.BreakGuildResistance)} of the resistance, " +
                          $"but trade secrets scatter and are forgotten {Ui.F(pd.BreakGuildForget, 1)}x as fast.\nAngers: burghers ({Ui.F(pd.BreakGuildSatisfaction * 100, 0)} satisfaction).";
        body.AddChild(Ui.Row(6, Ui.Text("Guilds:", 14),
            Toggle("Back them", g > 0, () => Main.I.Do(new GuildPolicyCmd(c, 1)), backTip),
            Toggle("Leave them be", g == 0, () => Main.I.Do(new GuildPolicyCmd(c, 0)), "The guilds keep their customary rights; the crown neither confirms nor breaks them."),
            Toggle("Break them", g < 0, () => Main.I.Do(new GuildPolicyCmd(c, -1)), breakTip)));

        // Minorities that could be expelled, with what they carry.
        int stateReligion = sim.C(c).Religion;
        var byReligion = new double[sim.Data.Religions.Count];
        foreach (int p in sim.ProvincesOf(c))
            foreach (var grp in sim.State.Provinces[p].Pops)
                if (grp.Religion != stateReligion && grp.Religion >= 0) byReligion[grp.Religion] += grp.Size;
        for (int r = 0; r < byReligion.Length; r++)
        {
            if (byReligion[r] < 0.5) continue;
            int rr = r;
            string name = sim.Data.Religions[r].Name;
            string tip = $"Expel the {Ui.K(byReligion[r] * 1000)} people of the {name} faith. About half settle across the nearest border, preferring a realm of their faith,\n" +
                         "and their masters take their crafts with them: what they knew is lost here and gained there.\n" +
                         $"Pleases: clergy ({Ui.Signed(pd.BanPleases * 100, 0)}). Angers: burghers ({Ui.F(pd.BanAngers * 100, 0)}), for ten years.";
            body.AddChild(Ui.Row(6, Ui.Text($"{name}: {Ui.K(byReligion[r] * 1000)} people", 14, null, tip), Ui.Spacer(),
                Ui.Btn("Expel", () => ConfirmExpel(c, rr, name, byReligion[rr]), tip)));
        }
    }

    static Button Toggle(string text, bool on, Action press, string tip)
    {
        var b = Ui.Btn(text, press, tip);
        b.ToggleMode = true;
        b.SetPressedNoSignal(on);
        return b;
    }

    static void ConfirmExpel(int c, int religion, string name, double size)
    {
        var hud = Main.I.Hud;
        var frame = new PanelContainer { CustomMinimumSize = new Vector2(420, 0) };
        frame.AddChild(Ui.Column(8,
            Ui.Header($"Expel the {name}?"),
            Ui.Text($"{Ui.K(size * 1000)} people will be driven out, and their crafts with them. This cannot be undone.", 14, null, null, 400),
            Ui.Row(8, Ui.Spacer(),
                Ui.Btn("Expel them", () => { hud.CloseModal(); Main.I.Do(new ExpelCmd(c, religion)); }),
                Ui.Btn("Cancel", hud.CloseModal))));
        hud.OpenModal(frame);
    }

    void AddAdvances(Simulation sim, int c)
    {
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Advances practised in the realm"));
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 10);
        int n = 0;
        for (int a = 0; a < sim.Data.Advances.Count; a++)
        {
            var st = sim.State.KnowHow.Advances[a];
            int i = st.Realms.BinarySearch(c);
            if (i < 0) continue;
            double share = sim.AdvanceShare(c, a);
            var def = sim.Data.Advances[a];
            string tip = $"{def.Description}\nPractised where {Needs(sim, def)}.\n" +
                         $"Here since {new Date(st.RealmDays[i]).Year}; {Ui.Pct(share)} of the realm's people live where it is practised." +
                         (st.FirstDay >= 0 && st.FirstProvince >= 0 ? $"\nFirst seen anywhere in {new Date(st.FirstDay).Year}, in {sim.ProvinceName(st.FirstProvince)}." : "") +
                         (def.Unlocks.Count > 0 ? $"\nAllows: {string.Join(", ", def.Unlocks.Select(b => sim.Data.Buildings.TryGet(b, out var bd) ? bd.Name : b))}." : "");
            flow.AddChild(Ui.Text($"{def.Name} {Ui.Pct(share)}", 13, share >= sim.Data.PracticeDefines.CommonShare ? Ui.Good : null, tip));
            n++;
        }
        if (n == 0) flow.AddChild(Ui.Text("None yet.", 13, Ui.Dim));
        body.AddChild(flow);
    }

    static string Needs(Simulation sim, AdvanceDef def) =>
        string.Join(", ", def.Needs.Select(x => $"{sim.Data.Practices[x.Practice].Name.ToLowerInvariant()} reaches {Ui.F(x.Depth, 2)}")) +
        (def.Coastal ? " on the coast" : "") + (def.Town > 0 ? $", in one of the largest towns (the first {Ui.F(def.Town * 100, 0)}% of provinces by townspeople)" : "");

    void AddComing(Simulation sim, int c)
    {
        // The advances not yet practised that the realm's best-placed province is nearest to.
        var near = new List<(double Short, int Advance, int Province)>();
        var provinces = sim.ProvincesOf(c);
        for (int a = 0; a < sim.Data.Advances.Count; a++)
        {
            if (sim.State.KnowHow.Advances[a].Realms.BinarySearch(c) >= 0) continue;
            double best = double.MaxValue; int at = -1;
            foreach (int p in provinces)
            {
                if (!sim.AdvanceApplies(a, p)) continue;
                double s = sim.AdvanceShortfall(a, p);
                if (s < best) { best = s; at = p; }
            }
            if (at >= 0) near.Add((best, a, at));
        }
        if (near.Count == 0) return;
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Within reach"));
        foreach (var (shortfall, a, p) in near.OrderBy(x => x.Short).ThenBy(x => x.Advance).Take(5))
        {
            var def = sim.Data.Advances[a];
            var lacking = def.Needs.Where(x => sim.Depth(x.Practice, p) < x.Depth)
                .Select(x => $"{sim.Data.Practices[x.Practice].Name.ToLowerInvariant()} {Ui.F(sim.Depth(x.Practice, p), 2)} of {Ui.F(x.Depth, 2)}")
                .Concat(def.Town > 0 && sim.KnowHowTown(p) >= def.Town ? new[] { $"a larger town (among the first {Ui.F(def.Town * 100, 0)}%)" } : Array.Empty<string>());
            var st = sim.State.KnowHow.Advances[a];
            string elsewhere = st.FirstDay >= 0 ? $"Already practised in {st.Realms.Count} realms, first in {new Date(st.FirstDay).Year}." : "Not yet practised anywhere.";
            body.AddChild(Ui.Text($"{def.Name}: {sim.ProvinceName(p)} needs " + string.Join(", ", lacking), 13, null,
                $"{def.Description}\nPractised where {Needs(sim, def)}.\n{elsewhere}", 570));
        }
    }

    void AddMasters(Simulation sim, int c)
    {
        var road = sim.MastersOnTheRoad();
        int coming = 0, leaving = 0;
        var lines = new StringBuilder();
        foreach (var (from, to, k, route, day) in road)
        {
            bool inbound = sim.State.Provinces[to].Owner == c, outbound = sim.State.Provinces[from].Owner == c && !inbound;
            if (!inbound && !outbound) continue;
            if (inbound) coming++; else leaving++;
            if (coming + leaving <= 12)
                lines.AppendLine($"{sim.Data.Practices[k].Name}: {sim.ProvinceName(from)} to {sim.ProvinceName(to)} ({RouteName(route)}), arriving {new Date(day).ToShort()}");
        }
        if (coming + leaving == 0) return;
        body.AddChild(Ui.Text($"Masters on the road: {coming} coming, {leaving} leaving", 13, Ui.Dim, lines.ToString().TrimEnd()));
    }

    static string RouteName(KnowRoute r) => r switch
    {
        KnowRoute.Hired => "hired",
        KnowRoute.Refugees => "fleeing",
        _ => "seeking work",
    };

    // ------------------------------------------------------------------ map mode and province lines

    static readonly Color Little = new(0.90f, 0.86f, 0.74f);
    static readonly Color Deep = new(0.12f, 0.30f, 0.45f);
    static readonly Color Empty = new(0.62f, 0.60f, 0.55f);

    /// <summary>Colour for the know-how map mode: pale where the chosen practice is shallow, dark blue near the frontier.</summary>
    public static Color MapColor(Simulation sim, int p, double frontier)
    {
        if (sim.State.Provinces[p].Pops.Count == 0) return Empty;
        int k = Math.Clamp(MapPractice, 0, sim.Data.Practices.Count - 1);
        double floor = sim.Data.Practices[k].Floor;
        double t = frontier > floor ? (sim.Depth(k, p) - floor) / (frontier - floor) : 0;
        return Gradient(t);
    }

    /// <summary>The map mode's scale: 0 at the practice's floor, 1 at the frontier.</summary>
    public static Color Gradient(double t) => Little.Lerp(Deep, (float)Math.Clamp(t * t, 0, 1));

    /// <summary>The know-how lines of the province panel: the selected practice (in its map mode) or the three this
    /// place is best at against the frontier, and the advances practised here.</summary>
    public static void AddProvince(VBoxContainer body, Simulation sim, int p)
    {
        if (sim.Data.Practices.Count == 0 || sim.State.Provinces[p].Pops.Count == 0) return;
        body.AddChild(Ui.Header("Know-how"));
        IEnumerable<int> show = Main.I.Map.ModeId == TechniqueUi.ModeId
            ? new[] { Math.Clamp(MapPractice, 0, sim.Data.Practices.Count - 1) }
            : Enumerable.Range(0, sim.Data.Practices.Count).OrderByDescending(k => sim.Depth(k, p) / Math.Max(0.1, sim.PracticeFrontier(k).Depth)).ThenBy(k => k).Take(3);
        foreach (int k in show)
        {
            var rb = new Breakdown();
            double rate = sim.DepthChange(k, p, rb);
            var (front, _) = sim.PracticeFrontier(k);
            body.AddChild(Ui.Text($"{sim.Data.Practices[k].Name}: {Ui.F(sim.Depth(k, p), 2)} ({Ui.Signed(rate * 10, 2)} a decade; frontier {Ui.F(front, 2)})",
                13, null, WhyTip(sim, k, p, rate, rb), 360));
        }
        var here = Enumerable.Range(0, sim.Data.Advances.Count).Where(a => sim.HasAdvance(a, p)).Select(a => sim.Data.Advances[a].Name).ToList();
        body.AddChild(Ui.Text(here.Count > 0 ? "Practised here: " + string.Join(", ", here) : "No named advances practised here.", 13, Ui.Dim, null, 360));
        int owner = sim.State.Provinces[p].Owner;
        if (owner >= 0)
            body.AddChild(Ui.Btn($"Know-how of {sim.CountryName(owner)}", () => TechniqueUi.Panel.Show(owner, toggle: true)));
    }
}

/// <summary>Picks the practice shown by the know-how map mode; visible only in that mode, above the map mode bar.</summary>
public partial class PracticePicker : PanelContainer
{
    OptionButton pick = null!;
    Label legend = null!;
    int seenData = -1;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.KeepSize, 8);
        GrowHorizontal = GrowDirection.Begin;
        GrowVertical = GrowDirection.Begin;
        OffsetBottom = -52;
        pick = new OptionButton { FocusMode = FocusModeEnum.None };
        pick.ItemSelected += i => { TechniquePanel.MapPractice = (int)i; Main.I.Map.MarkDirty(); Main.I.Hud.MarkDirty(); };
        legend = Ui.Text("", 13, Ui.Dim);
        AddChild(Ui.Column(4, Ui.Row(6, Ui.Text("Practice:", 14), pick), legend));
        Visible = false;
    }

    (int Version, int Practice, int Month) shown = (-1, -1, -1);

    public override void _Process(double delta)
    {
        var main = Main.I;
        bool show = !main.InMenu && main.Sim != null && main.Map.ModeId == TechniqueUi.ModeId;
        if (Visible != show) { Visible = show; shown = (-1, -1, -1); }
        if (!show) return;
        TechniquePanel.ApplyPickArg(main.Sim!);
        var key = (main.Sim!.TechniqueVersion, TechniquePanel.MapPractice, main.Sim.State.Day / 30);
        if (key == shown) return;
        shown = key;
        Refresh();
    }

    void Refresh()
    {
        var main = Main.I;
        var sim = main.Sim;
        if (seenData != sim.Data.Practices.Count)
        {
            pick.Clear();
            for (int k = 0; k < sim.Data.Practices.Count; k++) pick.AddItem(sim.Data.Practices[k].Name, k);
            seenData = sim.Data.Practices.Count;
        }
        int sel = Math.Clamp(TechniquePanel.MapPractice, 0, Math.Max(0, sim.Data.Practices.Count - 1));
        if (pick.Selected != sel) pick.Select(sel);
        if (sim.Data.Practices.Count == 0) return;
        var (front, at) = sim.PracticeFrontier(sel);
        int moving = sim.MastersOnTheRoad().Count(m => m.Practice == sel);
        legend.Text = $"Pale: little known. Dark: near the frontier ({Ui.F(front, 2)}{(at >= 0 ? ", " + sim.ProvinceName(at) : "")}).  Masters on the road: {moving}";
        legend.TooltipText = sim.Data.Practices[sel].Description;
        legend.MouseFilter = MouseFilterEnum.Pass;
    }
}
