using Godot;
using Sim;

namespace Game;

/// <summary>
/// Wealth W1 in the HUD (docs/design/wealth.md §15 W1; first version): the province panel's "Wealth by band" (Economy
/// tab, under money): each holding band's people, coin, grain, land and debts, a bar of who holds the province's
/// wealth, and last year's dues by how they were paid (coin, kind, labour, owed), loans and land sold. Shown while
/// wealth_bands is on (mod wealth_bands_on).
/// </summary>
public static class WealthUi
{
    static readonly Color[] BandColors =
    {
        new(0.55f, 0.50f, 0.42f), new(0.70f, 0.64f, 0.40f), new(0.48f, 0.64f, 0.30f),
        new(0.45f, 0.55f, 0.70f), new(0.32f, 0.48f, 0.78f), new(0.22f, 0.32f, 0.62f),
        new(0.56f, 0.36f, 0.71f), new(0.88f, 0.78f, 0.42f),
    };

    [UiModule]
    static void Register(UiRegistry r)
    {
        r.Section(new SectionSpec
        {
            Id = "wealth", Tab = Tabs.Economy, Order = 415,
            Visible = x => x.Sim.WealthOn && !x.Sim.Map.Provinces[x.Id].Sea && x.Sim.State.Provinces[x.Id].Pops.Count > 0,
            Build = (body, x) => ProvinceRows(body, x.Sim, x.Id),
        });
    }

    static void ProvinceRows(VBoxContainer body, Simulation sim, int p)
    {
        body.AddChild(Ui.Header("Wealth by band"));
        var bands = sim.BandsOf(p);
        var wealth = new double[bands.Length];
        double all = 0;
        for (int b = 0; b < bands.Length; b++)
        {
            var (c, g, l) = sim.BandWealth(p, b);
            all += wealth[b] = c + g + l;
        }
        if (all > 0)
        {
            var bar = new HBoxContainer
            {
                CustomMinimumSize = new Vector2(340, 14), MouseFilter = Control.MouseFilterEnum.Stop,
                TooltipText = $"Who holds the province's {Ui.F(all, 0)} gold of coin, grain and land (land at its net rent ÷ " +
                              $"{Ui.Pct(sim.D.LandSecureRate)}, the secure rate). The lord's and the crown's chests are not here.",
            };
            bar.AddThemeConstantOverride("separation", 0);
            for (int b = 0; b < bands.Length; b++)
                if (wealth[b] > all * 0.002)
                    bar.AddChild(new ColorRect
                    {
                        Color = BandColors[b], CustomMinimumSize = new Vector2(1, 14), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                        SizeFlagsStretchRatio = (float)(wealth[b] / all), MouseFilter = Control.MouseFilterEnum.Pass,
                    });
            body.AddChild(bar);
        }

        var cells = new List<Control>
        {
            Ui.Text("Band", 12, Ui.Dim), Ui.Text("People", 12, Ui.Dim), Ui.Text("Coin a head", 12, Ui.Dim),
            Ui.Text("Grain", 12, Ui.Dim), Ui.Text("Land", 12, Ui.Dim), Ui.Text("Owes", 12, Ui.Dim),
        };
        foreach (var v in bands)
        {
            if (v.People <= 1e-6 && v.Coin <= 1e-9) continue;
            var (_, g, l) = sim.BandWealth(p, v.Band);
            double perHead = v.People > 1e-9 ? v.Coin / v.People : 0; // gold a thousand people: × kg of silver a gold = g a head
            string tip = $"{Capital(v.Name)}: {Ui.F(v.People, 1)} thousand people" +
                         (v.Holdings > 0 ? $", {Ui.Pct(v.Holdings)} of their class's land or stock" : "") + ".\n" +
                         $"Makes {Ui.F(v.Gross, 2)} gold a month and keeps {Ui.F(v.Kept, 2)} after rent, tithe and tax; " +
                         $"wants to spend {Ui.F(v.Want, 2)} (its class's expected standard).\n" +
                         $"Coin {Ui.F(v.Coin, 2)} gold, grain {Ui.F(g, 2)}, land {Ui.F(l, 1)}; owes {Ui.F(v.Debt, 2)} in arrears and loans" +
                         (sim.MerchantsOn && v.Band is >= 3 and <= 5 && sim.BurgherCapital(p, v.Band) is { Total: > 0 } k
                             ? $"\nOf the land column, its capital: stock in trade {Ui.F(k.Stock, 1)}, shop and tools {Ui.F(k.Shop, 1)}, house {Ui.F(k.House, 1)}." : "") +
                         (sim.GuildsOn && v.Band is 3 or 4 && sim.GuildOfTown(p) is >= 0 and var gi && sim.GuildAt(gi) is { } gs
                             ? $"\nThe town's guild ({sim.Data.Defines.GuildCustoms[gs.Custom].Name}): a journeyman pays {Ui.F(sim.GuildFeeAHead(gi), 3)} gold to become a master" +
                               (gs.Relief > 0 ? $", eased for {gs.Relief} more years after a plague" : "") + $"; the guild {(gs.Council ? "holds" : "does not hold")} the council; its chest {Ui.F(sim.GuildChest(gi), 1)} gold." : "") +
                         (v.Lent > 0 ? $", is owed {Ui.F(v.Lent, 2)} in village loans." : ".");
            cells.Add(Ui.Row(3, Ui.Swatch(BandColors[v.Band], 10), Ui.Text(Capital(v.Name), 0, null, tip)));
            cells.Add(Ui.Text($"{Ui.F(v.People, 1)}k"));
            cells.Add(Ui.Text($"{Ui.F(perHead * sim.D.SilverKgPerGold, 1)} g", 0, null, "Coin a head in grams of silver (its gold at 1337 prices at the silver it was worth)."));
            cells.Add(Ui.Text(Ui.F(g, 1)));
            cells.Add(Ui.Text(l > 0 ? Ui.F(l, 0) : "–"));
            cells.Add(Ui.Text(v.Debt > 1e-6 ? Ui.F(v.Debt, 2) : "–", 0, v.Debt > Math.Max(0.5, v.Gross * 3) ? Ui.Bad : null));
        }
        body.AddChild(ProvinceSections.Grid(6, cells.ToArray()));

        // Last year's dues by how they were paid, credit and land.
        double Y(int k) => sim.WealthCount(p, k, lastYear: true);
        double coin = Y(WealthCounter.DuesCoin), kind = Y(WealthCounter.DuesKind), labour = Y(WealthCounter.DuesLabour), owed = Y(WealthCounter.ArrearsAdded);
        double dues = coin + kind + labour + owed;
        var lines = new List<Control>();
        lines.Add(Ui.Text("Dues last year"));
        lines.Add(Ui.Text(dues > 0 ? $"{Ui.Pct(coin / dues)} coin, {Ui.Pct(kind / dues)} kind, {Ui.Pct(labour / dues)} labour, {Ui.Pct(owed / dues)} owed" : "none", 0, null,
            $"Rent, servile dues, the crown's taxes and grants and the tithe, {Ui.F(dues, 1)} gold: in coin at the market's monetization, " +
            $"the servile part as {Ui.F(Y(WealthCounter.LabourDays), 1)} thousand days on the demesne, the rest in grain; what a band could not pay " +
            $"is owed, met from the next crop or at the next rent day by a village loan ({Ui.F(Y(WealthCounter.ArrearsPaid), 1)} met)."));
        lines.Add(Ui.Text("Credit"));
        lines.Add(Ui.Text($"{Ui.F(Y(WealthCounter.LoansMade), 2)} lent, {Ui.F(Y(WealthCounter.LoansRepaid), 2)} repaid, {Ui.F(Y(WealthCounter.WrittenOff), 2)} written off", 0, null,
            $"Village loans from the bands with coin above their reserve ({Ui.F(sim.D.BandReserveMonths, 0)} months of their purchases): the band above, " +
            $"the merchants, the clergy, at {Ui.Pct(sim.D.VillageLoanRate)} a year. Debts unpaid {Ui.F(sim.D.DebtToleranceMonths, 0)} months are met by selling land; " +
            "twice as long, the holder takes land for its arrears and the rest is written off."));
        double sold = Y(WealthCounter.LandShareSold);
        lines.Add(Ui.Text("Land"));
        lines.Add(Ui.Text(sold > 0 ? $"{Ui.Pct(sold)} of the peasants' land sold or surrendered" : "none sold", 0, sold > 0.05 ? Ui.Bad : null,
            $"The yearly land market: price {Ui.F(sim.PeasantLandPrice(p), 0)} gold for the whole peasant land (its net rent ÷ {Ui.Pct(sim.D.LandSecureRate)}). " +
            $"Let to the full holders: {Ui.Pct(sim.LeasedShare(p, 0))} owned by merchants, {Ui.Pct(sim.LeasedShare(p, 1))} by the holder. " +
            $"{Ui.F(Y(WealthCounter.PeopleDown), 1)} thousand people moved down a band."));
        body.AddChild(ProvinceSections.Grid(2, lines.ToArray()));
    }

    static string Capital(string s) => s.Length > 0 ? char.ToUpperInvariant(s[0]) + s[1..] : s;
}
