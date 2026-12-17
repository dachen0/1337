using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Wages in the HUD (docs/design/wages.md, UI): the map modes Real wages, Rents and Serfdom; the province panel's
/// "Who gets the output" (a bar of the division, each part explained, hands per holding, rent, serfdom and flight,
/// what the peasants keep against what they expect); and the country panel's labour policy (wage law, settlers, the
/// domain's manors), each button saying why it cannot be pressed.
/// </summary>
public static class WagesUi
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "Wages", Label = "Real wages", Group = MapGroups.Economy, Order = 150, Depends = MapDeps.Economy,
            Tip = "What the peasants keep against a bare-bones basket at local prices (the welfare ratio): red below 1, " +
                  "pale about 1.4 (the start's), green 2.8 and more. Fewer hands for the land raise it; rents, dues, tithe and wage laws lower it.",
            Color = (x, p) => WelfareColor(x.Sim, p),
            Legend = _ => LegendSpec.Scale("Peasants' welfare ratio", v => Ui.Gradient(v), "0.7", "2.8", "bare-bones baskets a head; 1.4 at the start"),
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Rents", Label = "Rents", Group = MapGroups.Economy, Order = 151, Depends = MapDeps.Economy,
            Tip = "The holder's rent and servile dues as a share of the province's output: dark where they take a quarter or more. " +
                  "Rents are customary: after a plague they hold for a decade or two, then fall.",
            Color = (x, p) => RentColor(x.Sim, p),
            Legend = _ => LegendSpec.Scale("Rent and servile dues, share of output", RentGradient, "0%", "25%"),
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Serfdom", Label = "Serfdom", Group = MapGroups.People, Order = 120, Depends = MapDeps.Economy,
            Tip = "Share of the land held in villeinage: unfree tenants owe services and fines and may not leave. It erodes where hands " +
                  "are scarce and peasants can go elsewhere (towns, weak lords, rival lords), and hardens where lords bind them.",
            Color = (x, p) => SerfColor(x.Sim, p),
            Legend = _ => LegendSpec.Scale("Land in villeinage", SerfGradient, "free", "all bound"),
        });
        r.Section(new SectionSpec
        {
            Id = "wages", Tab = Tabs.People, Order = 510,
            Visible = x => x.Sim.WagesOn && x.Province.Owner >= 0 && x.Province.Pops.Count > 0,
            Signature = x => x.Sim.EconomyVersion,
            Build = (body, x) => ProvinceRows(body, x.Sim, x.Id),
        });
        r.Section(new SectionSpec
        {
            Id = "labour", Host = SectionHost.Country, Tab = Tabs.Policies, Order = 300,
            Visible = x => x.Sim.WagesOn,
            Signature = x => x.Sim.EconomyVersion,
            Build = (body, x) => CountryRows(body, x.Sim, x.Id, x.Player),
        });
    }

    static readonly Color NoData = new(0.80f, 0.76f, 0.64f);

    static Color WelfareColor(Simulation s, int p)
    {
        if (!s.WagesOn || s.State.Provinces[p].Owner < 0 || s.TotalPop(p) <= 0) return NoData;
        double wr = s.WelfareRatio(p);
        if (wr <= 0) return NoData;
        // Log scale: 0.7 (red) .. 1.4 (pale) .. 2.8 (green).
        return Ui.Gradient(Math.Clamp((Math.Log2(wr / 1.4) + 1) / 2, 0, 1));
    }

    static Color RentGradient(double v) => new Color(0.93f, 0.89f, 0.74f).Lerp(new Color(0.45f, 0.20f, 0.12f), (float)Math.Clamp(v, 0, 1));

    static Color RentColor(Simulation s, int p)
    {
        var ws = s.State.Wages;
        if (ws == null || s.State.Provinces[p].Owner < 0 || s.TotalPop(p) <= 0) return NoData;
        return RentGradient((ws.RentShare[p] + ws.ServileShare[p]) / 0.25);
    }

    static Color SerfGradient(double v) => new Color(0.86f, 0.90f, 0.76f).Lerp(new Color(0.36f, 0.22f, 0.40f), (float)Math.Clamp(v, 0, 1));

    static Color SerfColor(Simulation s, int p) =>
        !s.WagesOn || s.State.Provinces[p].Owner < 0 || s.TotalPop(p) <= 0 ? NoData : SerfGradient(s.Serfdom(p));

    // ------------------------------------------------------------------ province panel

    static readonly (string Name, Color Color)[] Parts =
    {
        ("Workers", new Color(0.55f, 0.75f, 0.42f)), ("Rent", new Color(0.62f, 0.38f, 0.22f)), ("Servile dues", new Color(0.45f, 0.25f, 0.45f)),
        ("Dues", new Color(0.75f, 0.55f, 0.30f)), ("Crown", new Color(0.92f, 0.76f, 0.30f)), ("Held back", new Color(0.85f, 0.35f, 0.30f)),
        ("Tithe", new Color(0.70f, 0.70f, 0.78f)),
    };

    /// <summary>"Who gets the output": the division as a bar and lines, each with its reasons.</summary>
    static void ProvinceRows(VBoxContainer body, Simulation sim, int p)
    {
        var b = new Breakdown();
        var d = sim.Division(p, b);
        if (d.Output <= 0) return;
        body.AddChild(Ui.Header("Who gets the output"));
        double crownPart = d.Crown;
        // The crown's part of rent on its domain is in Crown; show workers, the holder's rent parts, crown, withheld, tithe.
        double holderRent = Math.Max(0, d.Holder - d.Withheld * (sim.State.Provinces[p].Holder >= 0 ? 1 - sim.D.WageLawFines : 0));
        double rentAll = d.Rent + d.Servile + d.Dues;
        double scale = rentAll > 0 ? holderRent / rentAll : 0;
        var values = new[] { d.Labour, d.Rent * scale, d.Servile * scale, d.Dues * scale, crownPart, d.Withheld, d.Tithe };
        string tip = b.Format("Output a month", d.Output, 2) + "\n\nThe workers' part is what the classes keep; the rest goes to the holder, the crown and the church.";
        body.AddChild(Bar(values, d.Output, tip));
        var legend = new HFlowContainer();
        legend.AddThemeConstantOverride("h_separation", 8);
        for (int i = 0; i < Parts.Length; i++)
            if (values[i] > d.Output * 0.002)
                legend.AddChild(Ui.Row(3, Ui.Swatch(Parts[i].Color, 10), Ui.Text($"{Parts[i].Name} {Ui.F(100 * values[i] / d.Output, 0)}%", 12, Ui.Dim)));
        body.AddChild(legend);

        var ws = sim.State.Wages!;
        int pc = sim.Data.PopClasses.IndexOf("peasants");
        var cells = new List<Control>();
        // Hands per holding.
        cells.Add(Ui.Text("Land"));
        cells.Add(Ui.Text($"{Ui.F(d.X, 2)} hands per holding: ×{Ui.F(d.LandFactor, 2)} a worker", 0, d.X < 0.9 ? Ui.Good : d.X > 1.05 ? Ui.Bad : null,
            $"Filled land jobs against the holdings in use ({Ui.F(100 * ws.LandKept[p], 0)}% of the land's jobs).\n" +
            $"Output a hand on the land is x^{Ui.F(sim.D.LandLabourElasticity - 1, 1)}: fewer hands each work more and better land; " +
            "more hands than holdings crowd it until new land is cleared."));
        // Rent.
        double rentShare = ws.RentShare[p] + ws.ServileShare[p];
        cells.Add(Ui.Text("Rent"));
        cells.Add(Ui.Text($"{Ui.F(100 * rentShare, 1)}% of output, {Ui.F(sim.RentPerHolding(p), 3)} a holding", 0, null,
            "The customary rent of a holding moves a twentieth of the way a year toward what the land would bear: it holds for a " +
            "decade or two after a plague, then falls." + (ws.ServileShare[p] > 0 ? $"\nServile dues on villein land: {Ui.F(100 * ws.ServileShare[p], 1)}% of output." : "")));
        // Serfdom.
        var eb = new Breakdown();
        double exit = sim.ExitOptions(p, eb);
        double flight = sim.FlightOf(p);
        string bind = sim.CanBind(p) is { } why ? $"\nLords cannot bind here: {why}." : "\nThe holder could bind its peasants to the soil.";
        cells.Add(Ui.Text("Serfdom"));
        cells.Add(Ui.Text($"{Ui.Pct(sim.Serfdom(p))} of the land in villeinage" + (flight > 0.001 ? $", {Ui.F(flight * 1000, 0)} fled last year" : ""), 0,
            sim.Serfdom(p) > 0.4 ? Ui.Bad : null,
            eb.Format("Where a villein can go", exit, 2) + "\n\nWhile hands are scarce, serfdom erodes in proportion to these exit options " +
            "and to the holder's manor policy." + bind + $"\nManors: {Simulation.PolicyName(sim.PolicyAt(p))}" + PolicyWhy(sim, p)));
        // Living standard.
        if (pc >= 0)
        {
            double wr = d.Welfare[pc], exp = sim.ExpectedWelfare(p, pc);
            cells.Add(Ui.Text("Peasants live"));
            cells.Add(Ui.Text($"{Ui.F(wr, 2)} baskets a head (expect {Ui.F(exp, 2)})", 0, wr < 1 ? Ui.Bad : wr > exp * 1.1 ? Ui.Good : null,
                $"What a peasant keeps a month against a bare-bones basket at local prices ({Ui.F(d.Basket, 2)} gold per thousand; price index ×{Ui.F(d.PriceIndex, 2)}).\n" +
                "Above what they expect they are content; below it, restless; below 1, in want (fewer births, more deaths). " +
                $"Over two years: {Ui.F(sim.LivingStandard(p, pc), 2)}. Demand for crafts and services ×{Ui.F(sim.DemandOf(p), 2)} the start's."));
        }
        // Wage law.
        double en = sim.WageLawEnforcement(p);
        if (en > 0)
        {
            var lb = new Breakdown();
            sim.WageLawEnforcement(p, lb);
            cells.Add(Ui.Text("Wage law"));
            cells.Add(Ui.Text($"holds back {Ui.F(100 * sim.WithheldShareOfIncome(p), 1)}% of wages", 0, Ui.Bad,
                lb.Format("Enforcement", en, 2) + $"\n\nWages above the cap ({Ui.F(sim.WageCapOf(p), 2)} baskets a head) are held back from hired workers " +
                $"({Ui.Pct(sim.D.HiredShare)} of the commons), in this share; the holder keeps them, the crown takes a tenth as fines."));
        }
        body.AddChild(ProvinceSections.Grid(2, cells.ToArray()));
    }

    static string PolicyWhy(Simulation sim, int p)
    {
        int h = sim.State.Provinces[p].Holder;
        if (h < 0 || sim.State.Wages == null || h >= sim.State.Wages.Lords.Count) return "";
        string why = sim.State.Wages.Lords[h].Why;
        return why.Length > 0 ? $" ({why})." : ".";
    }

    /// <summary>A stacked bar of the division.</summary>
    static Control Bar(double[] values, double total, string tip)
    {
        var bar = new HBoxContainer { CustomMinimumSize = new Vector2(340, 14), TooltipText = tip, MouseFilter = Control.MouseFilterEnum.Stop };
        bar.AddThemeConstantOverride("separation", 0);
        for (int i = 0; i < values.Length; i++)
        {
            if (values[i] <= 0 || total <= 0) continue;
            var c = new ColorRect
            {
                Color = Parts[i].Color, CustomMinimumSize = new Vector2(1, 14), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsStretchRatio = (float)(values[i] / total), MouseFilter = Control.MouseFilterEnum.Pass,
            };
            bar.AddChild(c);
        }
        return bar;
    }

    // ------------------------------------------------------------------ country panel

    /// <summary>The labour policy: wage law, settlers, the domain's manors, and the lords' squeeze.</summary>
    static void CountryRows(VBoxContainer body, Simulation sim, int c, int player)
    {
        var ws = sim.State.Wages;
        if (ws == null || c < 0 || c >= sim.State.Countries.Count) return;
        var cw = c < ws.Countries.Count ? ws.Countries[c] : new CountryWages();
        body.AddChild(Ui.Header("Labour"));
        string law = cw.WageLaw switch { 0 => "No wage law", 1 => "Wages shall be what they were (proclaimed)", _ => "Justices of labourers enforce the wage law" };
        // The lords' squeeze.
        var lords = sim.LordsOf(c);
        double squeeze = lords.Count > 0 ? lords.Average(id => sim.Squeeze(id)) : 0;
        int binding = lords.Count(id => id < ws.Lords.Count && ws.Lords[id].Policy == ManorPolicy.Bind);
        int reaction = lords.Count(id => id < ws.Lords.Count && ws.Lords[id].Policy == ManorPolicy.Reaction);
        int commuting = lords.Count(id => id < ws.Lords.Count && ws.Lords[id].Policy == ManorPolicy.Commute);
        body.AddChild(Ui.Text(law + (cw.WageLaw > 0 && sim.JusticesCost(c) > 0 && cw.WageLaw >= 2 ? $" ({Ui.F(sim.JusticesCost(c), 1)} gold a month)" : ""), 13, null,
            "A wage law caps wages at what the commons expected when it was enacted. Enforcement is the law's level times the grip " +
            "(and the lord's compliance on its lands), slackening 5% a year. Lords are grateful; the commons resent it."));
        if (lords.Count > 0)
            body.AddChild(Ui.Text($"Lords' incomes {Ui.F(100 * squeeze, 0)}% below their twenty-year average; manors: {reaction} reimposing services, " +
                                  $"{commuting} commuting, {binding} binding peasants", 13, squeeze > 0.15 ? Ui.Bad : Ui.Dim,
                "A squeezed lord reimposes services where it holds its land firmly, sells freedom where its people flee, and binds them " +
                "where the realm lets it and its grain sells abroad. Squeezed lords blame a crown that will not hold wages down."));
        if (player < 0 || c != player) return;
        var main = Main.I;
        var row = Ui.Row(6);
        foreach (var (level, text, tip) in new[]
                 {
                     (1, "Proclaim", "Proclaim that wages shall be what they were: half-heartedly enforced, free."),
                     (2, "Justices", $"Appoint justices of labourers: twice the enforcement, {Ui.F(sim.JusticesCost(c), 1)} gold a month."),
                     (0, "Repeal", "Repeal the wage law: the lords will remember it."),
                 })
        {
            var why = sim.CannotSetWageLaw(c, level);
            row.AddChild(Ui.Btn(text, () => main.Do(new SetWageLawCmd(c, level)), why ?? tip, why != null));
        }
        body.AddChild(row);
        bool settlers = cw.WelcomeSettlersUntil > sim.State.Day;
        var row2 = Ui.Row(6, Ui.Btn(settlers ? "Withdraw the offer to settlers" : "Welcome settlers",
            () => main.Do(new WelcomeSettlersCmd(c, !settlers)),
            settlers ? "Newcomers pay full taxes again." : $"Newcomers to the crown's land pay no tax for {sim.D.WelcomeSettlersYears} years: " +
                       $"crown taxes {Ui.F(sim.D.WelcomeSettlersCost * 100, 0)}% lower on the domain, and people move here more readily."));
        foreach (var m in new[] { ManorPolicy.Custom, ManorPolicy.Reaction, ManorPolicy.Commute })
        {
            bool on = cw.Policy == m;
            row2.AddChild(Ui.Btn(Simulation.PolicyName(m), () => main.Do(new SetManorPolicyCmd(c, m)),
                on ? "The domain's manors are run this way." : m switch
                {
                    ManorPolicy.Reaction => "Reimpose labour services and raise fines on the domain: more servile dues, freedom eroding more slowly, more resentment.",
                    ManorPolicy.Commute => "Commute services to money rents and lease the demesne: smaller dues, freedom sold faster.",
                    _ => "Keep the custom of the manor.",
                }, on));
        }
        body.AddChild(row2);
    }
}
