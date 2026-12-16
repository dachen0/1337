using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Markets in the UI (docs/design/markets.md): the Trade map mode's colours (markets and hinterlands, or one good's
/// price against the world), the market lines of the province panel, and the good picked for the map.
/// </summary>
public static class TradeUi
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "Trade", Label = "Trade", Group = MapGroups.Economy, Order = 140, Depends = MapDeps.Economy,
            Tip = "Markets and their hinterlands, and last month's trade between them (thicker lines for more value). Pick a good above to see its price against the world.",
            Color = (x, p) => MapColor(x.Sim, p),
            Legend = x => Legend(x.Sim),
            Picker = () => new TradeBar(),
        });
        r.MapLayer(new MapLayerSpec { Id = "trade", Create = () => new TradeLayer() });
        r.Section(new SectionSpec
        {
            Id = "market", Tab = Tabs.Economy, Order = 400,
            Build = (body, x) => AddProvinceRows(body, x.Sim, x.Id, x.Player),
        });
    }

    /// <summary>The market good the Trade map mode shows, or -1 for markets and their hinterlands.</summary>
    public static int Good = -1;

    static readonly Color NoData = new(0.80f, 0.76f, 0.64f);

    // World mean price per good, recomputed when the economy changes.
    static int meanVersion = -1;
    static double[] meanPrice = Array.Empty<double>();

    /// <summary>Demand-weighted mean price of each good across markets (the map's "world mean").</summary>
    public static double MeanPrice(Simulation s, int g)
    {
        var ms = s.State.Markets;
        if (ms == null) return 1;
        if (meanVersion != s.EconomyVersion || meanPrice.Length != s.Data.MarketGoods.Count)
        {
            meanVersion = s.EconomyVersion;
            meanPrice = new double[s.Data.MarketGoods.Count];
            for (int k = 0; k < meanPrice.Length; k++)
            {
                double w = 0, sum = 0;
                foreach (var mk in ms.List) { w += mk.Demand[k]; sum += mk.Demand[k] * mk.Price[k]; }
                meanPrice[k] = w > 0 ? sum / w : 1;
            }
        }
        return meanPrice[g];
    }

    /// <summary>A pastel colour per market, so hinterlands read as patches; the town a shade darker.</summary>
    public static Color MarketColor(int m, bool town)
    {
        float hue = (m * 0.618034f) % 1f;
        float sat = 0.16f + 0.07f * (m % 3);
        float val = 0.84f + 0.05f * ((m / 3) % 2);
        var c = Color.FromHsv(hue, sat, val);
        return town ? c.Darkened(0.28f) : c;
    }

    /// <summary>Cheap (blue) through the world mean (pale) to dear (red), on a log scale: half to double.</summary>
    public static Color PriceColor(double ratio)
    {
        float x = (float)Math.Clamp(Math.Log2(Math.Max(1e-3, ratio)), -1, 1);
        var cheap = new Color(0.27f, 0.50f, 0.78f);
        var mid = new Color(0.93f, 0.89f, 0.74f);
        var dear = new Color(0.80f, 0.27f, 0.22f);
        return x < 0 ? mid.Lerp(cheap, -x) : mid.Lerp(dear, x);
    }

    public static Color MapColor(Simulation s, int p)
    {
        int m = s.MarketOf(p);
        var mk = s.Market(m);
        if (mk == null || s.TotalPop(p) <= 0 && mk.Town != p) return NoData;
        if (Good < 0 || Good >= s.Data.MarketGoods.Count) return MarketColor(m, mk.Town == p);
        var c = PriceColor(mk.Price[Good] / Math.Max(1e-6, MeanPrice(s, Good)));
        return mk.Town == p ? c.Darkened(0.18f) : c;
    }

    static LegendSpec? Legend(Simulation s)
    {
        if (!s.MarketsOn) return null;
        if (Good >= 0 && Good < s.Data.MarketGoods.Count)
            return LegendSpec.Scale($"{s.Data.MarketGoods[Good].Name}: price against the world mean", t => PriceColor(Math.Pow(2, 2 * t - 1)),
                "half", "double", "The market town a shade darker; lines are last month's trade in it.");
        return new LegendSpec
        {
            Title = "Markets and last month's trade",
            Note = "Each patch is a market town (darker) and its hinterland; lines thicker for more value.",
            Swatches = { (TradeLayer.Road, "by road"), (TradeLayer.River, "by river"), (TradeLayer.Sea, "by sea") },
        };
    }

    public static string MapTip(Simulation s) => Good < 0
        ? "Markets: each patch is a town and its hinterland (the town is darker). Lines are last month's trade between markets, " +
          "thicker for more value: brown by road, teal by river, blue by sea."
        : $"{s.Data.MarketGoods[Good].Name}: price in each market against the world mean (×{Ui.F(MeanPrice(s, Good), 2)} of the base price): " +
          "blue cheap, pale average, red dear. Lines are last month's trade in it.";

    // ------------------------------------------------------------------ province panel

    /// <summary>Market, days to town, farm-gate and food prices; a button opens the market.</summary>
    public static void AddProvinceRows(VBoxContainer body, Simulation sim, int p, int player)
    {
        if (!sim.MarketsOn || sim.Map.Provinces[p].Sea) return;
        int m = sim.MarketOf(p);
        var mk = sim.Market(m);
        if (mk == null) return;
        string town = sim.ProvinceName(mk.Town);
        body.AddChild(Ui.Row(6, Ui.Header("Market"), Ui.Spacer(),
            Ui.Btn($"Market of {town}", () => MarketPanel.Open(m), "Prices, stocks and trade of this market" + (sim.MarketCountry(m) == player && player >= 0 ? ", and our duties" : ""))));
        string where = mk.Town == p ? "This is the market town" : $"{Ui.F(sim.DaysToMarket(p), 1)} days of carting to {town}";
        body.AddChild(Ui.Text($"{where} · {sim.ProvincesOfMarket(m).Count} provinces" + (sim.PortOf(m) >= 0 ? $" · port {sim.ProvinceName(sim.PortOf(m))}" : ""),
            13, Ui.Dim, sim.ProvinceMarketTip(p), 360));
        var goods = sim.GoodsOf(p);
        int fg = sim.FoodGood;
        if (goods != null && goods.TradeIndex >= 0 && goods.TradeIndex != fg)
        {
            int g = goods.TradeIndex;
            var b = new Breakdown();
            double gate = sim.FarmGatePrice(p, g, b);
            body.AddChild(Ui.Text($"{goods.Name} sells here at ×{Ui.F(gate, 2)} (×{Ui.F(mk.Price[g], 2)} in {town})", 13, gate < 0.9 ? Ui.Bad : gate > 1.1 ? Ui.Good : null,
                b.Format($"{goods.Name} price here (×base {Ui.F(goods.Price, 2)})", gate, 2) + "\n\n" + sim.MarketPriceTip(m, g), 360));
        }
        if (fg >= 0)
            body.AddChild(Ui.Text($"Food in the market ×{Ui.F(mk.Price[fg], 2)} · here ×{Ui.F(sim.FoodPrice(p), 2)}", 13, null, sim.MarketPriceTip(m, fg), 360));
        if (mk.Town == p && (mk.Margin > 0 || mk.Tolls > 0))
            body.AddChild(Ui.Text($"Merchants' margins {Ui.F(mk.Margin, 2)} · tolls {Ui.F(mk.Tolls, 2)} gold a month", 13, null,
                "Margins: what merchants earn buying where goods are cheap and selling here (part of this province's output).\n" +
                $"Tolls: {Ui.F(mk.Toll * 100, 1)}% on goods leaving the market, paid to whoever holds the town.", 360));
    }
}

/// <summary>Picks the good the Trade map mode shows; visible only in that mode, above the map mode bar.</summary>
public partial class TradeBar : PanelContainer
{
    readonly List<Button> buttons = new();
    bool built;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.KeepSize, 8);
        GrowHorizontal = GrowDirection.Begin;
        GrowVertical = GrowDirection.Begin;
        Position -= new Vector2(0, 46);
        Visible = false;
        // Automation (screenshots): --trade-good=<id> picks the good; --open-market opens the selected province's market.
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            if (arg.StartsWith("--trade-good=")) pendingGood = arg["--trade-good=".Length..];
            if (arg.StartsWith("--open-market")) { pendingOpen = 5; scrollToPolicy = arg.EndsWith("=policy"); }
        }
    }

    string? pendingGood;
    int pendingOpen = -1;
    bool scrollToPolicy;

    void Build(Simulation sim)
    {
        built = true;
        var row = Ui.Row(4, Ui.Text("Show:", 13, Ui.Dim));
        AddButton(row, "Markets", -1, "Markets and their hinterlands, and all trade between them");
        for (int g = 0; g < sim.Data.MarketGoods.Count; g++)
        {
            var def = sim.Data.MarketGoods[g];
            AddButton(row, def.Name, g, $"{def.Name}: price in each market against the world mean, and its trade.\n{def.Description}");
        }
        AddChild(row);
        if (pendingGood != null) { TradeUi.Good = sim.Data.MarketGoods.IndexOf(pendingGood); pendingGood = null; Main.I.Map.MarkDirty(); }
    }

    void AddButton(HBoxContainer row, string label, int good, string tip)
    {
        var b = Ui.Btn(label, () => { TradeUi.Good = good; Main.I.Map.MarkDirty(); Refresh(); }, tip);
        b.ToggleMode = true;
        b.SetMeta("good", good);
        buttons.Add(b);
        row.AddChild(b);
    }

    public override void _Process(double delta)
    {
        var main = Main.I;
        if (pendingOpen > 0 && --pendingOpen == 0 && main.Sim != null && main.SelectedProvince >= 0) MarketPanel.Open(main.Sim.MarketOf(main.SelectedProvince));
        if (pendingOpen <= 0 && pendingOpen > -4 && scrollToPolicy && --pendingOpen == -3) MarketPanel.ScrollToEnd();
        bool show = !main.InMenu && main.Map.Is(MapMode.Trade) && main.Sim != null && main.Sim.MarketsOn;
        if (show && !built) Build(main.Sim!);
        if (Visible != show) { Visible = show; Refresh(); }
    }

    void Refresh()
    {
        foreach (var b in buttons) b.SetPressedNoSignal((int)b.GetMeta("good") == TradeUi.Good);
        ResetSize();
        var vp = GetViewportRect().Size;
        Position = new Vector2(vp.X - Size.X - 8, vp.Y - Size.Y - 54);
    }
}
