using System.Text;
using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Money in the HUD (docs/design/money.md §7): the map modes Coin (silver coin per head) and Prices (the price level
/// against the first years, in each realm's own money), the province panel's money lines (the market's level and why,
/// last month's coin flows, an ore field), the country panel's coinage lines and the mint dialog
/// (<c>--panel=mint:TAG</c>): coin, debasement forecast, mints' income. The ledger series are registered by the sim.
/// </summary>
public static class MoneyUi
{
    static Hud Hud => Main.I.Hud;

    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "Coin", Label = "Coin", Group = MapGroups.Economy, Order = 150, Depends = MapDeps.Economy,
            Tip = "Silver coin per head in each market, in grams: where mines and trade bring silver, and where the drain and the crown's taxes take it.",
            Prepare = x => PrepareCoin(x.Sim),
            Color = (x, p) => CoinColor(x.Sim, p),
            Legend = x => LegendSpec.Scale("Silver coin per head", v => CoinGradient(v), $"{Ui.F(CoinLow, 0)} g", $"{Ui.F(CoinHigh, 0)} g",
                "Each market's coin over its people (1 gold of silver = 11.2 kg)."),
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Prices", Label = "Prices", Group = MapGroups.Economy, Order = 151, Depends = MapDeps.Economy,
            Tip = "The price level against the first years, in each realm's own money: blue where prices fell, red where they rose (new silver, debasement, fewer goods to buy).",
            Color = (x, p) => x.Sim.MoneyOn && x.Sim.MarketOf(p) >= 0 && x.Sim.State.Provinces[p].Owner >= 0
                ? TradeUi.PriceColor(x.Sim.PriceLevel(p)) : new Color(0.80f, 0.76f, 0.64f),
            Legend = x => LegendSpec.Scale("Prices against the first years", v => TradeUi.PriceColor(Math.Pow(2, 2 * v - 1)), "×0.5", "×2",
                "In each realm's money: its silver prices × the fall of its coin."),
        });
        r.Section(new SectionSpec
        {
            Id = "money", Tab = Tabs.Trade, Order = 410,
            Visible = x => x.Sim.MoneyOn,
            Build = (body, x) => ProvinceRows(body, x.Sim, x.Id),
        });
        r.Section(new SectionSpec
        {
            Id = "coinage", Host = SectionHost.Country, Tab = Tabs.Finance, Order = 300,
            Build = (body, x) => CountryRows(body, x.Sim, x.Id, x.Player),
        });
        r.Panel(new PanelSpec
        {
            Id = "mint", Title = "Mint", Dock = Dock.Modal, Order = 102, PlayerOnly = false,
            Open = arg => OpenMint(arg.Length > 0 ? UiArgs.Country(arg) : Main.I.Player),
        });
    }

    // ------------------------------------------------------------------ map modes

    static int coinVersion = -1;
    static double[] coinPerHead = Array.Empty<double>();
    static double CoinLow = 10, CoinHigh = 80;

    static void PrepareCoin(Simulation s)
    {
        var mm = s.State.Money;
        if (mm == null || coinVersion == s.EconomyVersion && coinPerHead.Length == mm.Markets.Count) return;
        coinVersion = s.EconomyVersion;
        coinPerHead = new double[mm.Markets.Count];
        for (int m = 0; m < mm.Markets.Count; m++)
        {
            double pop = 0;
            foreach (int p in s.ProvincesOfMarket(m)) pop += s.TotalPop(p);
            coinPerHead[m] = pop > 0 ? mm.Markets[m].Coin * s.D.SilverKgPerGold / pop : 0; // kg per thousand = g per head
        }
    }

    /// <summary>Red (little coin) through yellow to green, on a log scale between the legend's ends.</summary>
    static Color CoinGradient(double v) => Ui.Gradient(v);

    static Color CoinColor(Simulation s, int p)
    {
        int m = s.MarketOf(p);
        if (!s.MoneyOn || m < 0 || m >= coinPerHead.Length || s.TotalPop(p) <= 0) return new Color(0.80f, 0.76f, 0.64f);
        double g = coinPerHead[m];
        double v = Math.Log(Math.Max(1e-3, g) / CoinLow) / Math.Log(CoinHigh / CoinLow);
        var c = CoinGradient(v);
        return s.Market(m)?.Town == p ? c.Darkened(0.18f) : c;
    }

    // ------------------------------------------------------------------ province panel

    static void ProvinceRows(VBoxContainer body, Simulation sim, int p)
    {
        int m = sim.MarketOf(p);
        var mm = sim.State.Money;
        if (mm == null || m < 0 || m >= mm.Markets.Count) return;
        var mk = mm.Markets[m];
        string town = sim.ProvinceName(mk.Town);
        double level = sim.PriceLevel(p);
        body.AddChild(Ui.Row(6, Ui.Header("Money"), Ui.Spacer(),
            Ui.Text($"prices ×{Ui.F(level, 2)}", 14, level > 1.1 ? Ui.Bad : level < 0.9 ? Ui.Good : null, LevelTip(sim, p, m))));
        body.AddChild(Ui.Text(sim.PriceLevelSentence(p), 13, null, LevelTip(sim, p, m), 360));
        double need = sim.D.MoneyMonths * mk.Mu * mk.Output;
        double pop = 0;
        foreach (int q in sim.ProvincesOfMarket(m)) pop += sim.TotalPop(q);
        body.AddChild(Ui.Text($"Coin in {town}: {Ui.F(mk.Coin * sim.D.SilverKgPerGold / 1000, 2)} t of silver ({Ui.F(pop > 0 ? mk.Coin * sim.D.SilverKgPerGold / pop : 0, 0)} g a head), " +
                              $"{Ui.Pct(mk.Coin / Math.Max(1e-9, need))} of what its trade needs", 13, Ui.Dim, FlowTip(sim, m), 360));
        var f = sim.FieldAt(p);
        if (f != null && f.Known)
        {
            double rich = sim.FieldRichness(f);
            body.AddChild(Ui.Text($"{f.Name}: {Ui.F(f.LastYear * sim.D.SilverKgPerGold / 1000, 2)} t of silver last year · ore in reach {Ui.Pct(rich)} left" +
                                  (f.ExhaustedYear >= 0 ? " · worked out" : ""), 13, rich < 0.2 ? Ui.Bad : Ui.Gold,
                $"Output = {Ui.F(f.Peak * sim.D.SilverKgPerGold / 1000, 2)} t a year at best × miners at work ({Ui.Pct(sim.MineManning(p))}) × ore left in reach ({Ui.Pct(rich)}).\n" +
                "Deeper seams, silver in copper and low-grade ore need more mining skill (drainage, the saiger process, amalgamation).\n" +
                (f.FoundYear >= 0 ? $"Found in {f.FoundYear}." : "Worked since before 1337."), 360));
        }
    }

    static string LevelTip(Simulation sim, int p, int m)
    {
        var sb = new StringBuilder();
        int c = sim.State.Provinces[p].Owner;
        sb.Append($"Price level here: ×{Ui.F(sim.PriceLevel(p), 3)} of the first years");
        if (c >= 0) sb.Append($" (in silver ×{Ui.F(sim.SilverPriceLevel(p), 3)} × the realm's money against silver ×{Ui.F(sim.MoneyAgainstSilver(c), 3)}: its coin's debasement, as far as prices have followed)");
        sb.Append("\n\nWhy, since the start (log points, they add up):\n");
        foreach (var cause in sim.LevelCauses(m, c).Where(x => Math.Abs(x.Log) >= 0.005))
            sb.Append($"  {Ui.Signed(cause.Log * 100, 0)}  {cause.Name}\n");
        sb.Append($"\nThe level follows the coin against what trade needs ({Ui.F(sim.D.MoneyMonths, 0)} months of the monetized output), closing a twelfth of the gap a month.");
        return sb.ToString();
    }

    static string FlowTip(Simulation sim, int m)
    {
        var mk = sim.State.Money!.Markets[m];
        var sb = new StringBuilder("Last month's coin flows (kg of silver):\n");
        double net = 0;
        for (int k = 0; k < MarketMoney.Flows; k++)
        {
            if (Math.Abs(mk.Last[k]) < 1e-6) continue;
            sb.Append($"  {Ui.Signed(mk.Last[k] * sim.D.SilverKgPerGold, 0),8}  {Simulation.CoinFlowName((CoinFlow)k)}\n");
            net += mk.Last[k];
        }
        sb.Append($"  {Ui.Signed(net * sim.D.SilverKgPerGold, 0),8}  in all");
        if (mk.Cut > 0.005) sb.Append($"\n\nMerchants bought {Ui.Pct(mk.Cut)} less than they wished: the market could not pay out more than {Ui.Pct(sim.D.CoinPayShare)} of its coin a month beyond its takings.");
        return sb.ToString();
    }

    // ------------------------------------------------------------------ country panel and mint

    static void CountryRows(VBoxContainer body, Simulation sim, int c, int player)
    {
        if (c < 0) return;
        var f = sim.C(c).Finance;
        body.AddChild(Ui.Row(6, Ui.Header("Coin and prices"), Ui.Spacer(),
            Ui.Btn("Mint", () => OpenMint(c), "The realm's coin, its mints and what a debasement would bring")));
        body.AddChild(Ui.Text($"Coin {Ui.Pct(f.Coin)} silver · prices ×{Ui.F(f.Prices, 2)}" + (sim.MoneyOn ? $" (silver ×{Ui.F(sim.RealmSilverLevel(c), 2)})" : "") +
                              $" · rents worth {Ui.Pct(sim.RealRents(c))}", 13, null, sim.MintText(c), 360));
    }

    static void OpenMint(int c)
    {
        if (c < 0) return;
        var body = Ui.Column(6);
        var frame = new PanelContainer { CustomMinimumSize = new Vector2(620, 0) };
        frame.AddChild(Ui.Column(8, body, Ui.Row(8, Ui.Spacer(), Ui.Btn("Close", Hud.CloseModal))));
        BuildMint(body, c);
        Hud.OpenModal(frame);
    }

    static void BuildMint(VBoxContainer body, int c)
    {
        Ui.Clear(body);
        var sim = Main.I.Sim;
        var country = sim.C(c);
        var f = country.Finance;
        const int W = 590;
        body.AddChild(Ui.Row(8, Ui.Swatch(Ui.Rgb(country.Color), 18), Ui.Header($"The mint of {country.Name}")));
        body.AddChild(Ui.Text(sim.MintText(c), 13, null, null, W));
        if (sim.MoneyOn)
        {
            int cap = country.Capital;
            if (cap >= 0) body.AddChild(Ui.Text("At the capital: " + sim.PriceLevelSentence(cap), 13, Ui.Dim, LevelTip(sim, cap, sim.MarketOf(cap)), W));
            var r = sim.State.Money!.Realms;
            if (c < r.Count)
            {
                var rm = r[c];
                double held = 0;
                for (int i = 0; i < rm.Markets.Length; i++) held += rm.Share[i];
                body.AddChild(Ui.Text($"The realm trades in {rm.Markets.Length} market{(rm.Markets.Length == 1 ? "" : "s")}; " +
                                      $"its mints struck {Ui.F(rm.StruckMean * sim.D.SilverKgPerGold, 0)} kg of silver in usual years.", 13, Ui.Dim, null, W));
            }
        }
        if (c == Main.I.Player)
        {
            var debase = sim.CannotDebase(c);
            var restore = sim.CannotRestore(c);
            body.AddChild(Ui.Row(8,
                Ui.Btn($"Debase ({Ui.F(sim.SeigniorageNow(c), 0)} gold)", () => { Do(c, new ChangeCoinageCmd(c, true)); BuildMint(body, c); },
                    debase ?? "Strike lighter coin: the crown gains now, prices follow within months, rents and debts lose value; good coin leaves for the neighbours.", debase != null),
                Ui.Btn(f.Coin < 1 ? $"Restore ({Ui.F(sim.RestoreCostNow(c), 0)} gold)" : "Restore", () => { Do(c, new ChangeCoinageCmd(c, false)); BuildMint(body, c); },
                    restore ?? "Recoin at the old standard: it costs the crown the silver it once took; prices fall back.", restore != null)));
        }
    }

    static void Do(int c, Command cmd)
    {
        var r = Main.I.Do(cmd);
        if (r.Text.Length > 0) Hud.Toast(r.Text, !r.Ok);
    }
}
