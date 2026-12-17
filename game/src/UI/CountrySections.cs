using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The country panel's own sections (CountryPanel.cs): Overview (who rules, the land and people, the output and the
/// crown's share of it, the realm-wide policies), Finance (the budget against income, debts, credit and coin, and
/// income by province) and Military (wars, armies, men and their upkeep). Diplomacy is DiplomacyPanel.cs, the
/// Realm tab RealmPanel.cs.
/// </summary>
public static class CountrySections
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        static SectionSpec S(string id, string tab, int order, Action<VBoxContainer, SectionContext> build,
            Func<SectionContext, bool>? visible = null, bool separator = true) => new()
        {
            Id = id, Host = SectionHost.Country, Tab = tab, Order = order, Build = build, Separator = separator,
            Visible = x => x.Sim.C(x.Id).Alive && (visible?.Invoke(x) ?? true),
        };
        r.Section(S("summary", Tabs.Overview, 100, Summary, separator: false));
        r.Section(S("policies", Tabs.Overview, 500, Policies, x => x.Player == x.Id));
        r.Section(S("budget", Tabs.Finance, 100, Budget, separator: false));
        r.Section(S("income", Tabs.Finance, 200, IncomeByProvince));
        r.Section(S("wars", Tabs.Military, 100, Wars, separator: false));
        r.Section(S("armies", Tabs.Military, 200, Armies));
    }

    public static string Plural(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";

    /// <summary>The output of a country's provinces and what of it reaches the crown, a month.</summary>
    public static (double Output, double Crown) OutputAndCrown(Simulation sim, int c, Breakdown? b = null)
    {
        double output = 0;
        foreach (int p in sim.ProvincesOf(c)) output += sim.ProvinceOutput(p);
        return (output, sim.CountryIncome(c, b));
    }

    // ------------------------------------------------------------------ overview

    static void Summary(VBoxContainer body, SectionContext x)
    {
        var sim = x.Sim;
        int id = x.Id;
        var c = sim.C(id);
        var g = Widgets.Grid(2);
        var ruler = sim.RulerOf(id);
        if (ruler != null)
        {
            g.AddChild(Ui.Text("Ruler"));
            g.AddChild(Widgets.CharacterLink(sim, ruler, $"{sim.FullName(ruler)}, {sim.AgeOf(ruler)}"));
            if (c.Minority)
            {
                g.AddChild(Ui.Text("Regency"));
                var regent = c.Regent >= 0 ? sim.Ch(c.Regent) : null;
                g.AddChild(regent != null ? Widgets.CharacterLink(sim, regent) : Ui.Text("a council", 13, Ui.Dim));
            }
            var (heir, how) = sim.HeirOf(id);
            g.AddChild(Ui.Text("Heir"));
            g.AddChild(heir != null ? Widgets.CharacterLink(sim, heir) : Ui.Text("none", 13, Ui.Bad, how.Length > 0 ? how : "No heir: the succession is open."));
        }
        var rt = sim.RealmType(id);
        Widgets.StatRow(g, "Realm", rt.Name, rt.Description);
        var ps = sim.ProvincesOf(id);
        int occupied = ps.Count(p => sim.State.Provinces[p].Controller != id);
        Widgets.StatRow(g, "Land", Plural(ps.Count, "province", "provinces") + (occupied > 0 ? $", {occupied} occupied" : ""),
            occupied > 0 ? "Occupied provinces yield the crown nothing." : "Provinces the crown owns.", occupied > 0 ? Ui.Bad : null);
        double pop = sim.CountryPopulation(id);
        Widgets.StatRow(g, "People", $"{Ui.K(pop * 1000)} souls",
            $"Culture {sim.Data.Cultures[c.PrimaryCulture].Name}, religion {sim.Data.Religions[c.Religion].Name}.");
        var ib = new Breakdown();
        var (output, crown) = OutputAndCrown(sim, id, ib);
        Widgets.StatRow(g, "Output", $"{Ui.F(output, 0)} gold a month",
            "What the people of its provinces produce in a month, at local prices. Hover a province's output for its breakdown.");
        Widgets.StatRow(g, "The crown", $"{Ui.F(crown, 0)} of {Ui.F(output, 0)} ({Ui.F(100 * crown / Math.Max(0.01, output), 1)}%)",
            ib.Format("The crown's income a month", crown));
        double net = sim.LastNet(id);
        Widgets.StatRow(g, "Treasury", $"{Ui.F(c.Treasury, 0)} gold ({Ui.Signed(net, 1)} last month)", FinanceDialog.BudgetTooltip(sim, id), net < 0 ? Ui.Bad : null);
        Widgets.StatRow(g, "Men", $"{Ui.K(c.Manpower)} of {Ui.K(c.MaxManpower)} to recruit",
            $"Recovers {Ui.K(c.MaxManpower / Math.Max(1, sim.D.ManpowerRecoveryMonths))} a month.\n\n" + FinanceDialog.ManpowerTooltip(sim, id));
        body.AddChild(g);
    }

    /// <summary>Realm-wide policies the player sets (grain); other systems add theirs as Overview sections.</summary>
    static void Policies(VBoxContainer body, SectionContext x)
    {
        var sim = x.Sim;
        int player = x.Player;
        var c = sim.C(player);
        var d = sim.D;
        body.AddChild(Widgets.Header("Policies"));
        var row = new HFlowContainer();
        row.AddThemeConstantOverride("h_separation", 6);
        row.AddChild(Ui.Btn(c.GrainExportBan ? "Allow grain exports" : "Ban grain exports",
            () => Main.I.Do(new SetGrainPolicyCmd(player, GrainPolicy.ExportBan, !c.GrainExportBan)),
            (c.GrainExportBan ? "Grain exports are banned. " : "") + Simulation.GrainPolicyEffect(GrainPolicy.ExportBan)));
        row.AddChild(Ui.Btn(c.RemitTaxes ? "Collect taxes in famine" : "Remit taxes in famine",
            () => Main.I.Do(new SetGrainPolicyCmd(player, GrainPolicy.RemitTaxes, !c.RemitTaxes)),
            (c.RemitTaxes ? "Taxes are remitted in provinces in famine. " : "") + Simulation.GrainPolicyEffect(GrainPolicy.RemitTaxes) +
            $"\nSatisfaction there {Breakdown.SignedPct(d.RemitTaxesSatisfaction)}; crown taxes there {Breakdown.SignedPct(-1)}."));
        body.AddChild(row);
    }

    // ------------------------------------------------------------------ finance

    static void Budget(VBoxContainer body, SectionContext x)
    {
        var sim = x.Sim;
        int id = x.Id;
        var c = sim.C(id);
        var inc = new Breakdown();
        double income = sim.CountryIncome(id, inc);
        var exp = new Breakdown();
        double expenses = sim.CountryExpenses(id, exp);
        double net = sim.LastNet(id); // last month's, as the top bar shows it
        body.AddChild(Widgets.Header($"Treasury: {Ui.F(c.Treasury, 0)} gold"));
        var g = Widgets.Grid(2);
        Widgets.StatRow(g, "Last month", $"{Ui.Signed(net, 1)} (income {Ui.F(c.LastIncome, 1)}, expenses {Ui.F(c.LastExpenses, 1)})",
            FinanceDialog.BudgetTooltip(sim, id), net >= 0 ? Ui.Good : Ui.Bad);
        Widgets.StatRow(g, "As of today", $"{Ui.Signed(income - expenses, 1)} a month",
            "This month's income and expenses at present rates: the lines below.", income >= expenses ? null : Ui.Bad);
        var mb = new Breakdown();
        double months = sim.MonthsOfTreasury(id, mb);
        if (!double.IsPositiveInfinity(months))
            Widgets.StatRow(g, "Lasts", c.Treasury > 0 ? $"{Ui.F(months, 1)} months at last month's balance" : "empty",
                mb.Format("Treasury", c.Treasury, 0, " gold") + "\n\nThen the crown must borrow.", Ui.Bad);
        var ub = new Breakdown();
        double share = sim.UpkeepShare(id, ub);
        double upkeep = sim.ArmyUpkeep(id);
        Widgets.StatRow(g, "Army upkeep", $"{Ui.F(upkeep, 2)} ({(double.IsFinite(share) ? Ui.Pct(share) : "all")} of income)",
            ub.Format("Army upkeep", upkeep), share > 0.5 ? Ui.Bad : null);
        body.AddChild(g);

        // The budget's lines: income against expenses, each with its reasons.
        var cols = Ui.Row(24, Lines("Income", income, inc, Ui.Good), Lines("Expenses", expenses, exp, Ui.Bad));
        body.AddChild(cols);

        double debt = sim.TotalDebt(id);
        var ib = new Breakdown();
        double interest = sim.MonthlyInterest(id, ib);
        body.AddChild(Ui.Text(debt > 0 ? $"Debts {Ui.F(debt, 0)} gold, interest {Ui.F(interest, 2)} a month" : "No debts", 13,
            c.Finance.Loans.Any(l => l.Arrears > 0 || l.Lender == LenderKind.Forced) ? Ui.Bad : null, FinanceDialog.DebtSummary(sim, id)));
        if (sim.InArrears(id)) body.AddChild(Ui.Text(FinanceDialog.ArrearsSummary(sim, id), 13, Ui.Bad, null, 480));
        string credit = FinanceDialog.CreditLine(sim, id);
        body.AddChild(Ui.Text(credit, 13, credit.Contains("no willing lender") ? Ui.Bad : null, null, 480));
        body.AddChild(Ui.Text(FinanceDialog.CoinSummary(sim, id), 13, Ui.Dim, null, 480));
        if (x.Player == id)
        {
            var open = Ui.Btn("Treasury: loans, coinage, household...", FinanceDialog.Open, "Borrow and repay, debase or restore the coin, retrench or give largesse.");
            open.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            body.AddChild(open);
        }
    }

    static VBoxContainer Lines(string title, double total, Breakdown b, Color color)
    {
        var col = Ui.Column(2);
        col.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        col.AddChild(Ui.Row(6, Ui.Text(title, 13, Ui.Gold), Ui.Spacer(), Ui.Text(Ui.F(total, 2), 13, color, b.Format(title + " a month", total))));
        foreach (var l in b.Lines.Where(l => l.Kind is Breakdown.Kind.Add or Breakdown.Kind.Base && Math.Abs(l.Value) >= 0.005))
        {
            var name = Ui.Text(l.Label, 12, Ui.Dim, l.Label);
            name.ClipText = true;
            name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            name.CustomMinimumSize = new Vector2(120, 0);
            col.AddChild(Ui.Row(6, name, Ui.Text(Ui.F(l.Value, 2), 12)));
        }
        return col;
    }

    static readonly SortableTable incomeTable = new(2,
        new SortableTable.Column("Province", 130, false), new SortableTable.Column("Output", 60, Tip: "What the province produces a month"),
        new SortableTable.Column("Crown", 60, Tip: "What reaches the crown a month: rents and taxes of its own land, or the lord's dues"),
        new SortableTable.Column("Share", 50, Tip: "The crown's share of the output"), new SortableTable.Column("Held by", 100, false));

    static void IncomeByProvince(VBoxContainer body, SectionContext x)
    {
        var sim = x.Sim;
        int id = x.Id;
        body.AddChild(Widgets.Header("Income by province", Ui.Text("click a column to sort", 12, Ui.Dim)));
        var rows = new List<SortableTable.Cell[]>();
        foreach (int p in sim.ProvincesOf(id))
        {
            double output = sim.ProvinceOutput(p);
            var cb = new Breakdown();
            double crown = sim.CrownRevenue(p, cb);
            var ps = sim.State.Provinces[p];
            string holder = ps.Holder >= 0 && ps.Holder < sim.State.Realm.Lords.Count ? sim.HouseName(sim.State.Realm.Lords[ps.Holder].House) : "the crown";
            rows.Add(new SortableTable.Cell[]
            {
                new(sim.ProvinceName(p), 0, "Show on the map", null, UiTarget.Province(p)),
                new(Ui.F(output, 1), output),
                new(Ui.F(crown, 2), crown, cb.Format("Crown revenue", crown)),
                new(output > 0 ? Ui.Pct(crown / output) : "-", output > 0 ? crown / output : 0),
                new(holder, 0, ps.Holder >= 0 ? "A lord holds it and owes dues" : "The crown's own land", ps.Holder >= 0 ? Ui.Dim : null),
            });
        }
        var holderBox = Ui.Column(2);
        incomeTable.Fill(holderBox, rows, "No provinces");
        body.AddChild(holderBox);
    }

    // ------------------------------------------------------------------ military

    static void Wars(VBoxContainer body, SectionContext x)
    {
        var sim = x.Sim;
        int id = x.Id, player = x.Player;
        var wars = sim.WarsOf(id);
        var disputes = sim.DisputesOf(id);
        body.AddChild(Widgets.Header(wars.Count + disputes.Count == 0 ? "At peace" : $"Wars ({wars.Count + disputes.Count})"));
        foreach (var w in disputes)
        {
            // A war suspended by a truce: its aims stay open.
            bool attacker = Simulation.SideOf(w, id) > 0;
            int warId = w.Id;
            body.AddChild(Ui.Row(6,
                Ui.Text($"{w.Name}: {sim.WarStatusText(w)}", 13, Ui.Gold,
                    $"{sim.CountryName(w.Attacker)} fights {sim.AimText(w)}. Declared {new Date(w.StartDay).ToShort()}; {w.Truces} truce(s), {w.Breaches} broken.", 340),
                Ui.Spacer(), Ui.Btn("War...", () => DisputeUi.Open(warId), "The war's history, its truces and what can be done.")));
            body.AddChild(Ui.Row(6, Ui.Text("Against", 12, Ui.Dim), WarDialogs.Countries(sim, Simulation.SideList(w, !attacker), 12)));
        }
        foreach (var w in wars)
        {
            var wb = new Breakdown();
            double ws = sim.WarScore(w, id, wb);
            bool attacker = Simulation.SideOf(w, id) > 0;
            body.AddChild(Ui.Text($"{w.Name}: war score {Ui.Signed(ws, 0)}%", 13, ws >= 0 ? Ui.Good : Ui.Bad,
                wb.Format("War score", ws, 0, "%") + $"\n\n{sim.CountryName(w.Attacker)} fights {sim.AimText(w)}." +
                (w.Justified ? "" : " An unjust war.") + $"\nSince {new Date(w.StartDay).ToShort()}."));
            var friends = Simulation.SideList(w, attacker).Where(c => c != id).ToList();
            if (friends.Count > 0) body.AddChild(Ui.Row(6, Ui.Text("With", 12, Ui.Dim), WarDialogs.Countries(sim, friends, 12)));
            body.AddChild(Ui.Row(6, Ui.Text("Against", 12, Ui.Dim), WarDialogs.Countries(sim, Simulation.SideList(w, !attacker), 12)));
            int warId = w.Id;
            var row = Ui.Row(6, Ui.Btn("War...", () => DisputeUi.Open(warId), "The war's history and what can be done."));
            if (player >= 0 && Simulation.SideOf(w, player) != 0 && (id == player || sim.AtWar(player, id)))
                row.AddChild(Ui.Btn("Negotiate peace...", () => WarDialogs.Peace(warId)));
            body.AddChild(row);
        }
    }

    static readonly SortableTable armyTable = new(2,
        new SortableTable.Column("Army", 120, false), new SortableTable.Column("Regiments"), new SortableTable.Column("Men", 50),
        new SortableTable.Column("Morale", 50), new SortableTable.Column("Where", 100, false));

    static void Armies(VBoxContainer body, SectionContext x)
    {
        var sim = x.Sim;
        int id = x.Id;
        var c = sim.C(id);
        var list = sim.ArmiesOf(id).ToList();
        body.AddChild(Widgets.Header($"Armies: {Plural(list.Count, "army", "armies")}, {Plural(list.Sum(a => a.Regiments), "regiment", "regiments")}, {Ui.K(list.Sum(a => a.Men))} men"));
        var g = Widgets.Grid(2);
        Widgets.StatRow(g, "Upkeep", $"{Ui.F(sim.ArmyUpkeep(id), 2)} gold a month, against {Ui.F(c.LastIncome, 1)} income", "Upkeep of the regiments under arms.");
        Widgets.StatRow(g, "Men to recruit", $"{Ui.K(c.Manpower)} of {Ui.K(c.MaxManpower)}",
            $"Recovers {Ui.K(c.MaxManpower / Math.Max(1, sim.D.ManpowerRecoveryMonths))} a month." + (c.Stragglers > 1 ? $"\n{Ui.K(c.Stragglers)} stragglers on their way home." : ""));
        body.AddChild(g);
        var rows = list.Select(a => new SortableTable.Cell[]
        {
            new(a.Name, 0, id == x.Player ? "Select it" : "Show it", null, UiTarget.Army(a.Id)),
            new($"{a.Regiments}", a.Regiments),
            new(Ui.K(a.Men), a.Men),
            new(Ui.Pct(a.Morale / Math.Max(0.01, sim.MaxMorale(a))), a.Morale / Math.Max(0.01, sim.MaxMorale(a))),
            new(sim.ProvinceName(a.Location), 0, "Show on the map", null, UiTarget.Province(a.Location)),
        }).ToList();
        var box = Ui.Column(2);
        armyTable.Fill(box, rows, "No armies in the field. Recruit in a province you own.");
        body.AddChild(box);
    }
}
