using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// One market in full (docs/design/markets.md): per good the price against the base, stock in months, what is made,
/// wanted, bought in and sent away (each price with its tooltip of reasons), the largest trades with the gap, carriage,
/// tolls and duties behind them, and, for the player's own market, duties, staples, the town's toll and embargoes.
/// Docked right (Docks.cs); time runs while it is open, and it follows the month.
/// </summary>
public static class MarketPanel
{
    static int shown = -1;
    static PanelContainer? frame;
    static VBoxContainer? body;
    static ScrollContainer? scroller;
    internal static int BuiltMonth = -1;

    static bool IsOpen => frame != null && GodotObject.IsInstanceValid(frame) && frame.Visible;

    [UiModule]
    static void Register(UiRegistry r) => r.Panel(new PanelSpec
    {
        // "--panel=market[:<market id>]": by default the market of the selected province, or of the player's capital.
        Id = "market", Title = "Market", Dock = Dock.Right, Order = 110, Width = 760,
        IsOpen = () => IsOpen, Close = Close,
        Open = arg =>
        {
            var main = Main.I;
            int p = main.SelectedProvince >= 0 ? main.SelectedProvince : main.Player >= 0 ? main.Sim.C(main.Player).Capital : -1;
            int m = int.TryParse(arg, out int n) ? n : p >= 0 ? main.Sim.MarketOf(p) : -1;
            if (m >= 0) Open(m);
        },
    });

    /// <summary>Scrolls to the policy section (automation: --open-market=policy).</summary>
    public static void ScrollToEnd()
    {
        if (scroller != null) scroller.ScrollVertical = 100000;
    }

    public static void Open(int market)
    {
        var sim = Main.I.Sim;
        if (sim.Market(market) == null) return;
        shown = market;
        if (frame == null || !GodotObject.IsInstanceValid(frame))
        {
            frame = new MarketFrame();
            var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            body = Ui.Column(6);
            body.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            scroll.AddChild(body);
            scroller = scroll;
            frame.AddChild(scroll);
            Main.I.Hud.AddChild(frame);
            UiRegistry.I.FindPanel("market")!.Node = frame;
        }
        frame.Visible = true;
        Build();
        scroller!.ScrollVertical = 0;
        Main.I.Hud.MarkDirty();
    }

    static void Close()
    {
        shown = -1;
        if (frame != null && GodotObject.IsInstanceValid(frame)) frame.Visible = false;
    }


    /// <summary>Runs a policy command and rebuilds the panel with the new numbers.</summary>
    static void Do(Command cmd)
    {
        Main.I.Do(cmd);
        Build();
    }

    internal static void Build()
    {
        if (body == null || shown < 0) return;
        var sim = Main.I.Sim;
        var mk = sim.Market(shown);
        if (mk == null) { Close(); return; }
        Ui.Clear(body);
        BuiltMonth = sim.State.Day / 30;
        int m = shown, player = Main.I.Player, owner = sim.MarketCountry(m);
        bool ours = player >= 0 && owner == player;
        var provs = sim.ProvincesOfMarket(m);
        double pop = provs.Sum(p => sim.TotalPop(p));

        body.AddChild(Ui.Row(8, Ui.Text($"Market of {sim.ProvinceName(mk.Town)}", 19, Ui.Gold),
            owner >= 0 ? Ui.Swatch(Ui.Rgb(sim.C(owner).Color)) : Ui.Spacer(), Ui.Text(owner >= 0 ? sim.CountryName(owner) : "", 14),
            Ui.Spacer(), Ui.Btn(" x ", Close, "Close")));
        body.AddChild(Ui.Text($"{provs.Count} provinces, {Ui.F(pop, 0)}k people · " +
                              (sim.PortOf(m) >= 0 ? $"port {sim.ProvinceName(sim.PortOf(m))}" : "no port") +
                              $" · carriers: road {Ui.F(mk.LandUsed, 1)} of {Ui.F(mk.LandCapacity, 1)} loads, sea {Ui.F(mk.SeaUsed, 1)} of {Ui.F(mk.SeaCapacity, 1)}",
            13, Ui.Dim, "Loads: bulk × value of goods the market's merchants, carters and boats can move in a month.\n" +
                        "Marketplaces add merchants; docks and a coast add ships. Full carriers leave price gaps open.", 730));

        // Goods.
        body.AddChild(new HSeparator());
        int fg = sim.FoodGood;
        var cells = new List<Control>();
        foreach (var h in new[] { "Good", "Price", "Stock", "Made", "Wanted", "Bought in", "Sent away" })
            cells.Add(Ui.Text(h, 12, Ui.Dim));
        for (int g = 0; g < sim.Data.MarketGoods.Count; g++)
        {
            var def = sim.Data.MarketGoods[g];
            string tip = sim.MarketPriceTip(m, g);
            double price = mk.Price[g];
            cells.Add(Ui.Row(4, Ui.Swatch(Ui.Rgb(def.Rgb), 12), Ui.Text(def.Name, 14, null, def.Description)));
            cells.Add(Ui.Text($"×{Ui.F(price, 2)}", 14, price > 1.25 ? Ui.Bad : price < 0.8 ? Ui.Good : null, tip));
            if (g == fg)
            {
                double need = Math.Max(1e-9, mk.Demand[g]);
                cells.Add(Ui.Text($"{Ui.F(mk.Avail[g] / need, 1)} mo", 13, null, "Food in hand against a month's normal eating (the harvest's stocks)."));
            }
            else cells.Add(Ui.Text(mk.Demand[g] > 0 ? $"{Ui.F(mk.Stock[g] / mk.Demand[g], 1)} mo" : "-", 13, null,
                $"Stock left after this month: {Ui.F(mk.Stock[g], 1)}, against a normal {Ui.F(def.Cover, 0)} months of demand."));
            cells.Add(Ui.Text(Ui.F(mk.Supply[g], 1), 13));
            cells.Add(Ui.Text(Ui.F(mk.Demand[g], 1), 13));
            cells.Add(Ui.Text(mk.Imports[g] > 0 ? Ui.F(mk.Imports[g], 2) : "-", 13, null, Partners(sim, m, g, true)));
            cells.Add(Ui.Text(mk.Exports[g] > 0 ? Ui.F(mk.Exports[g], 2) : "-", 13, null, Partners(sim, m, g, false)));
        }
        body.AddChild(Grid(7, cells));
        body.AddChild(Ui.Text("Prices are against the base price (×1). Food in thousands of rations a month; other goods in gold at the base price.", 12, Ui.Dim, width: 730));

        // Largest trades.
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Largest trades last month"));
        var flows = sim.State.Markets!.Flows.Where(f => f.From == m || f.To == m).OrderByDescending(f => f.Value).ThenBy(f => f.Link).Take(8).ToList();
        if (flows.Count == 0) body.AddChild(Ui.Text("No trade with other markets last month.", 13, Ui.Dim));
        foreach (var f in flows)
        {
            bool outgoing = f.From == m;
            string other = sim.ProvinceName(sim.Market(outgoing ? f.To : f.From)!.Town);
            string duty = f.DutyOut + f.DutyIn > 0 ? $", duties {Ui.F((f.DutyOut + f.DutyIn) * 100, 0)}%" : "";
            body.AddChild(Ui.Text($"{(outgoing ? "→" : "←")} {sim.Data.MarketGoods[f.Good].Name} {(outgoing ? "to" : "from")} {other}: {Ui.F(f.Value, 1)} gold " +
                                  $"(×{Ui.F(f.PriceFrom, 2)} → ×{Ui.F(f.PriceTo, 2)}, carriage {Ui.F(f.Carriage, 3)}{duty})",
                13, outgoing ? null : Ui.Gold, sim.LinkFlowTip(f), 730));
        }

        // Embargoes on this market.
        var blocks = new List<string>();
        for (int g = 0; g < sim.Data.MarketGoods.Count; g++) blocks.AddRange(sim.EmbargoesOn(m, g));
        foreach (var line in blocks.Distinct().Take(6)) body.AddChild(Ui.Text(line, 13, Ui.Bad, width: 730));

        if (ours) PolicySection(sim, m, mk, player);
        else if (owner >= 0 && sim.State.Countries[owner].Trade is { Reason.Length: > 0 } t)
            body.AddChild(Ui.Text($"{sim.CountryName(owner)}'s last trade decision: {t.Reason}", 12, Ui.Dim, width: 730));
    }

    /// <summary>"Bought from Bruges 1.2, Calais 0.4" for a good's imports or exports.</summary>
    static string Partners(Simulation sim, int m, int g, bool imports)
    {
        var lines = sim.State.Markets!.Flows.Where(f => f.Good == g && (imports ? f.To == m : f.From == m)).OrderByDescending(f => f.Amount)
            .Select(f => $"{(imports ? "from" : "to")} {sim.ProvinceName(sim.Market(imports ? f.From : f.To)!.Town)}: {Ui.F(f.Amount, 2)} at ×{Ui.F(f.PriceFrom, 2)}, landed ×{Ui.F(f.Landed, 2)}")
            .ToList();
        return lines.Count == 0 ? "" : (imports ? "Bought in (arrives next month):\n" : "Sent away:\n") + string.Join("\n", lines);
    }

    static void PolicySection(Simulation sim, int m, MarketState mk, int player)
    {
        var t = sim.TradeOf(player);
        body!.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Our trade policy"));
        double step = 0.05;
        body.AddChild(Ui.Row(6, Ui.Text($"Toll here: {Ui.F(mk.Toll * 100, 1)}%", 14, null,
                "Taken on goods leaving this market, for whoever holds the town. Higher tolls bring money but drive trade to other routes."),
            Ui.Btn(" - ", () => Do(new SetTollCmd(player, mk.Town, Math.Max(0, Math.Round(mk.Toll - 0.01, 3)))), "Lower the toll by 1 point"),
            Ui.Btn(" + ", () => Do(new SetTollCmd(player, mk.Town, Math.Min(sim.D.TollMax, Math.Round(mk.Toll + 0.01, 3)))), "Raise the toll by 1 point")));
        var cells = new List<Control>();
        foreach (var h in new[] { "Good", "Export duty", "", "", "Import duty", "", "", "Staple" }) cells.Add(Ui.Text(h, 12, Ui.Dim));
        for (int g = 0; g < sim.Data.MarketGoods.Count; g++)
        {
            var def = sim.Data.MarketGoods[g];
            int gg = g;
            cells.Add(Ui.Text(def.Name, 14));
            foreach (bool export in new[] { true, false })
            {
                double rate = export ? t.ExportDuty[g] : t.ImportDuty[g];
                cells.Add(Ui.Text($"{Ui.F(rate * 100, 0)}%", 14, rate > 0 ? Ui.Gold : null, sim.DutyTip(player, g, export)));
                cells.Add(Ui.Btn(" - ", () => Do(new SetDutyCmd(player, def.Id, export, Math.Max(0, Math.Round(rate - step, 3)))), $"Lower the {(export ? "export" : "import")} duty by 5 points", rate <= 0));
                cells.Add(Ui.Btn(" + ", () => Do(new SetDutyCmd(player, def.Id, export, Math.Min(sim.D.DutyMax, Math.Round(rate + step, 3)))), $"Raise the {(export ? "export" : "import")} duty by 5 points"));
            }
            int staple = t.Staple[g];
            if (staple == mk.Town)
                cells.Add(Ui.Btn("Lift staple", () => Do(new SetStapleCmd(player, def.Id, -1)), $"Let {def.Name.ToLowerInvariant()} leave the realm from any market again."));
            else
                cells.Add(Ui.Btn(staple >= 0 ? $"Move here (now {sim.ProvinceName(staple)})" : "Staple here", () => Do(new SetStapleCmd(player, def.Id, mk.Town)),
                    $"All {def.Name.ToLowerInvariant()} leaving the realm must pass through {sim.ProvinceName(mk.Town)}: duties are collected in full there " +
                    "(no smuggling) and its merchants keep the margin, but distant producers get less.",
                    sim.CannotSetStaple(player, def.Id, mk.Town) != null));
        }
        body.AddChild(Grid(8, cells));

        // Embargoes: the foreign countries this market trades with, and any we already embargo.
        var partners = new SortedSet<int>();
        foreach (var f in sim.State.Markets!.Flows)
        {
            if (f.From == m && f.ToCountry != player && f.ToCountry >= 0) partners.Add(f.ToCountry);
            if (f.To == m && f.FromCountry != player && f.FromCountry >= 0) partners.Add(f.FromCountry);
        }
        foreach (var e in t.Embargoes) partners.Add(e.Target);
        if (partners.Count == 0) return;
        body.AddChild(Ui.Text("Embargo (all goods from our markets):", 13, Ui.Dim));
        var row = new HFlowContainer();
        foreach (int c in partners.Take(12))
        {
            var e = t.Embargoes.Find(x => x.Target == c);
            bool on = e != null;
            row.AddChild(Ui.Btn(on ? $"Lift on {sim.CountryName(c)}" : $"Embargo {sim.CountryName(c)}",
                () => Do(new SetEmbargoCmd(player, c, "all", !on)),
                on ? $"Since {new Date(e!.Since).ToShort()}: {sim.GoodsNames(e.Goods)}." + (e.Reason.Length > 0 ? $"\n{e.Reason}" : "")
                   : $"Stop all goods going from our markets to {sim.CountryName(c)}'s. Hurts them if they depend on us, and our own sellers too; " +
                     "goods still reach them through neutral markets at extra cost."));
        }
        body.AddChild(row);
    }

    static GridContainer Grid(int columns, List<Control> cells)
    {
        var g = new GridContainer { Columns = columns };
        g.AddThemeConstantOverride("h_separation", 12);
        g.AddThemeConstantOverride("v_separation", 3);
        foreach (var c in cells) g.AddChild(c);
        return g;
    }
}

/// <summary>The market panel's docked frame; rebuilds its market when a month passes.</summary>
public partial class MarketFrame : PanelContainer
{
    public override void _Process(double delta)
    {
        if (!Visible) return;
        if (Main.I.InMenu || Main.I.Sim == null) { Visible = false; return; }
        if (Main.I.Sim.State.Day / 30 != MarketPanel.BuiltMonth) MarketPanel.Build();
    }
}
