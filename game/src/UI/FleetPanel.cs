using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The selected fleet (docs/design/sea.md): where it is and what it does, its lots of ships by where they came from, what
/// it carries and costs, the soldiers aboard; for our own fleets the orders: sail, embark, land, stance, release.
/// </summary>
public partial class FleetPanel : PanelContainer, IHudPanel
{
    /// <summary>The panel the HUD made (registered in SeaUi.cs).</summary>
    public static FleetPanel? Instance { get; private set; }

    VBoxContainer body = null!;
    string signature = "";
    double lastBuild;

    public override void _Ready()
    {
        Instance = this;
        AnchorLeft = 0.5f; AnchorRight = 0.5f; AnchorTop = 1; AnchorBottom = 1;
        OffsetLeft = -300; OffsetRight = 300; OffsetTop = -120; OffsetBottom = -56;
        GrowVertical = GrowDirection.Begin;
        GrowHorizontal = GrowDirection.Both;
        body = Ui.Column(4);
        AddChild(body);
        Visible = false;
    }

    public void Refresh()
    {
        var main = Main.I;
        var sim = main.Sim;
        var f = SeaUi.SelectedFleet >= 0 && !main.InMenu && sim.SeaOn ? sim.FindFleet(SeaUi.SelectedFleet) : null;
        Visible = f != null;
        if (f == null) { signature = ""; return; }
        int player = main.Player;
        string sig = $"{f.Id}|{sim.FleetVersion}|{sim.State.Day}|{SeaUi.Pending}|{SeaUi.PendingFleet}|{player}|{(int)(sim.C(Math.Max(0, player)).Treasury / 5)}";
        double now = Time.GetTicksMsec() / 1000.0;
        // Rebuild when something shown changed, but not more than about once a second while the game runs, so tooltips stay open.
        if (sig == signature || (now - lastBuild < 1.0 && !main.Paused && sig.Split('|')[0] == signature.Split('|')[0])) return;
        signature = sig;
        lastBuild = now;
        Build(sim, f, player);
        OffsetTop = OffsetBottom - 40; // shrink to the content; it grows upwards to fit
    }

    /// <summary>Rebuild on the next refresh (after an order, whose effect may not change the fleet's version).</summary>
    public void Invalidate() => signature = "";

    void Build(Simulation sim, Fleet f, int player)
    {
        Ui.Clear(body);
        var main = Main.I;
        bool mine = player >= 0 && f.Owner == player;
        int day = sim.State.Day;

        body.AddChild(Ui.Row(8, Ui.Swatch(Ui.Rgb(sim.C(f.Owner).Color), 16), Ui.Text($"{f.Name}", 16, Ui.Gold),
            Ui.Text(mine || f.Name.Contains(sim.CountryName(f.Owner)) ? "" : $"of {sim.CountryName(f.Owner)}", 14, Ui.Dim), Ui.Spacer(),
            Ui.Btn(" x ", () => SeaUi.SelectFleet(-1, true), "Close (Esc)")));
        string stance = SeaUi.StanceName(f.Stance) + (f.Target >= 0 && f.Stance is FleetStance.Blockade or FleetStance.Raid ? $" {sim.ProvinceName(f.Target)}" : "");
        string plan = f.Plan != FleetPlan.None ? $" · plan: {SeaUi.PlanText(sim, f)}" : "";
        body.AddChild(Ui.Text(SeaUi.Where(sim, f), 13, null, null, 580));
        body.AddChild(Ui.Text($"Stance: {stance}{plan}" + (f.BusyUntil > day && f.Landing < 0 ? $" · not ready to sail before {new Date(f.BusyUntil).ToShort()}" : ""),
            13, Ui.Dim, SeaUi.StanceTip(f.Stance) + (f.BusyUntil > day ? "\n\nLoading soldiers, gathering ships or making ready keeps the fleet in port until then." : ""), 580));

        // Totals.
        int hulls = sim.FleetHulls(f);
        double tons = sim.FleetTons(f), men = sim.EmbarkedMen(f);
        double capShort = sim.FleetCapacity(f), capLong = sim.FleetCapacity(f, true);
        double monthly = sim.FleetMonthly(f), strength = sim.FleetStrength(f), risk = sim.StormRisk(f);
        var cost = new Breakdown();
        foreach (var l in f.Lots) cost.Add($"{SeaUi.SourceName(l.Source)} {KindName(sim, l).ToLowerInvariant()}s" + (l.From >= 0 ? $" of {sim.ProvinceName(l.From)}" : ""), sim.LotMonthly(f, l));
        string capTip = $"Soldiers the ships that have arrived can carry: {sim.D.TonsPerSoldier:F0} tons a man with his horse and stores, " +
                        $"and galleys' soldiers besides (a full load only on legs of {sim.D.GalleyShortLegDays:F0} days or less).\n" +
                        $"Short legs: {capShort:N0} men. Long voyages: {capLong:N0} men.";
        double seamen = f.Lots.Sum(l => l.Mariners), marines = f.Lots.Sum(l => l.Marines);
        body.AddChild(Grid(4,
            Ui.Text("Ships", 13, Ui.Dim), Ui.Text($"{hulls} ({tons:N0} tons)", 13, null, $"{hulls} ships at hand, {seamen:N0} seamen and {marines:N0} fighting men in all lots."),
            Ui.Text("Carries", 13, Ui.Dim), Ui.Text($"{capShort:N0} men" + (capLong < capShort - 1 ? $" ({capLong:N0} far)" : ""), 13, null, capTip),
            Ui.Text("Strength", 13, Ui.Dim), Ui.Text($"{strength:N0}", 13, null,
                $"Fighting strength: fighting men and {Ui.Pct(sim.D.MarinerFight)} of the seamen by their ships' fighting value, plus soldiers aboard, by morale.\nMorale {Ui.Pct(f.Morale)}."),
            Ui.Text("Aboard", 13, Ui.Dim), Ui.Text(men > 0 ? $"{men:N0} soldiers" : "no soldiers", 13, men > capShort + 1 ? Ui.Bad : men > 0 ? null : Ui.Dim, capTip),
            Ui.Text("Cost", 13, Ui.Dim), Ui.Text($"{Ui.F(monthly, 1)} gold a month", 13, null, cost.Format("Gold a month", monthly, 1) +
                $"\n\nSeamen are paid {Ui.F(sim.MarinerWage * 1000, 2)} gold a month a thousand; hired galleys {Ui.F(sim.GalleyHireMonthly, 1)} a galley."),
            Ui.Text("Storms", 13, Ui.Dim), Ui.Text($"{Ui.F(risk * 100, 2)}% of ships a day", 13, risk > 0.002 ? Ui.Bad : null,
                $"Ships a storm-season day at sea here is expected to cost: a storm comes on {Ui.F(sim.StormChance(f.Location) * 100, 1)}% of days in the {sim.ProvinceName(f.Location)} this month " +
                "and sinks a share of the ships (galleys more).")));

        // Lots by source.
        var cells = new List<Control>();
        foreach (var h in new[] { "Lot", "Ships", "From", "Hulls", "Tons", "Seamen", "Marines", "Gold/mo", "Ready" }) cells.Add(Ui.Text(h, 12, Ui.Dim));
        ShipSource? lastSource = null;
        foreach (var l in f.Lots.OrderBy(l => l.Source).ThenBy(l => l.Arrives).ThenBy(l => l.From))
        {
            bool ready = l.Arrives <= day;
            var color = ready ? (Color?)null : Ui.Dim;
            string tip = SeaUi.SourceTip(l.Source) + (ready ? "" : $"\n\nStill on their way: they should reach the fleet by {new Date(l.Arrives).ToShort()} (paid from the day of the arrest).");
            cells.Add(Ui.Text(lastSource == l.Source ? "" : SeaUi.SourceName(l.Source), 13, lastSource == l.Source ? null : Ui.Gold, tip));
            lastSource = l.Source;
            cells.Add(Ui.Text(KindName(sim, l), 13, color, tip));
            cells.Add(Ui.Text(l.From >= 0 ? sim.ProvinceName(l.From) : "-", 13, color, tip));
            cells.Add(Ui.Text(l.Hulls.ToString(), 13, color, tip));
            cells.Add(Ui.Text(l.Tons >= 1 ? $"{l.Tons:N0}" : "-", 13, color, tip));
            cells.Add(Ui.Text($"{l.Mariners:N0}", 13, color, tip));
            cells.Add(Ui.Text(l.Marines >= 1 ? $"{l.Marines:N0}" : "-", 13, color, tip));
            cells.Add(Ui.Text(Ui.F(sim.LotMonthly(f, l), 1), 13, color, tip));
            cells.Add(Ui.Text(ready ? "yes" : new Date(l.Arrives).ToShort(), 13, ready ? Ui.Good : Ui.Gold, tip));
        }
        body.AddChild(Grid(9, cells.ToArray()));
        var coming = f.Lots.Where(l => l.Arrives > day).ToList();
        if (coming.Count > 0)
            body.AddChild(Ui.Text($"{coming.Sum(l => l.Hulls)} ships ({coming.Sum(l => l.Tons):N0} tons) are still on their way; the last should arrive by " +
                                  $"{new Date(coming.Max(l => l.Arrives)).ToShort()}.", 13, Ui.Gold, null, 580));

        // Soldiers aboard and landing.
        var aboard = sim.ArmiesAboard(f);
        if (aboard.Count > 0)
        {
            string tip = $"Soldiers aboard fall sick faster after {sim.D.AboardDiseaseDays} days cooped up, and share their ships' fate in storms and battles.";
            var row = Ui.Row(6, Ui.Text("Aboard:", 13, null, tip));
            foreach (var a in aboard)
            {
                int armyId = a.Id;
                row.AddChild(Ui.Btn($"{a.Name} ({a.Men:N0} men)", () => main.SelectArmy(armyId), "Open the army. " + tip));
            }
            body.AddChild(row);
        }
        if (f.Landing >= 0)
            body.AddChild(Ui.Text($"Landing at {sim.ProvinceName(f.Landing)}: ashore by {new Date(f.LandingDone).ToShort()}.", 13, Ui.Gold));

        if (!mine) return;
        AddOrders(sim, f, player);
    }

    void AddOrders(Simulation sim, Fleet f, int player)
    {
        body.AddChild(new HSeparator());
        int id = f.Id;
        bool laidUp = f.Stance == FleetStance.LaidUp;
        string? sailWhy = f.Landing >= 0 ? "The fleet is putting troops ashore" : laidUp ? "The ships are laid up: commission them first" : null;
        string? landWhy = f.Embarked.Count == 0 ? "No soldiers aboard" : f.Landing >= 0 ? "Already landing" : f.Path.Count > 0 ? "The fleet is under way" : null;
        string? releaseWhy = f.Embarked.Count > 0 ? "Put the soldiers ashore first" : f.Landing >= 0 ? "The fleet is landing troops" : null;
        var pending = SeaUi.PendingFleet == id ? SeaUi.Pending : SeaOrder.None;
        body.AddChild(Ui.Row(6,
            OrderButton("Sail to...", SeaOrder.Sail, id, pending, sailWhy, "Choose a sea zone or a coastal province on the map (or right-click it)."),
            OrderButton("Land at...", SeaOrder.Land, id, pending, landWhy, "Choose a province on the fleet's coast to put the soldiers ashore: a few days in a friendly port, longer on a beach."),
            Ui.Btn("Release", () => SeaUi.Order(new ReleaseShipsCmd(Main.I.Player, id)),
                releaseWhy ?? "Let the ships go: arrested ships go home to trade, hired galleys' contracts end (paying what is left of the first months), " +
                "prizes are sold to our merchants, and royal ships are laid up if the fleet lies in a port of ours.", releaseWhy != null),
            Ui.Spacer()));

        // Stance.
        var stances = Ui.Row(4, Ui.Text("Stance:", 13, Ui.Dim));
        stances.AddChild(StanceButton(sim, f, FleetStance.Transport, laidUp ? "Commission" : "Transport"));
        stances.AddChild(StanceButton(sim, f, FleetStance.Patrol, "Patrol"));
        stances.AddChild(OrderButton("Blockade...", SeaOrder.Blockade, id, pending, laidUp ? "The ships are laid up" : null, SeaUi.StanceTip(FleetStance.Blockade), f.Stance == FleetStance.Blockade));
        stances.AddChild(OrderButton("Raid...", SeaOrder.Raid, id, pending, laidUp ? "The ships are laid up" : null, SeaUi.StanceTip(FleetStance.Raid), f.Stance == FleetStance.Raid));
        if (!laidUp) stances.AddChild(StanceButton(sim, f, FleetStance.LaidUp, "Lay up"));
        body.AddChild(stances);

        if (pending != SeaOrder.None)
        {
            body.AddChild(Ui.Text(SeaUi.OrderHint(pending), 13, Ui.Gold, null, 580));
            AddQuickTargets(sim, f, pending, player);
        }

        // Armies that could go aboard here.
        var candidates = sim.ArmiesOf(player).Where(a => a.Fleet == 0 && sim.FleetTouches(f, a.Location)).ToList();
        if (candidates.Count > 0)
        {
            var row = Ui.Row(6, Ui.Text("Embark:", 13, Ui.Dim));
            foreach (var a in candidates.Take(4))
            {
                var why = sim.CannotEmbark(player, id, a.Id);
                int armyId = a.Id;
                row.AddChild(Ui.Btn($"{a.Name} ({Ui.K(a.Men)})", () => SeaUi.Order(new EmbarkCmd(Main.I.Player, id, armyId)),
                    why ?? $"Put the {a.Name} ({a.Men:N0} men) aboard in {sim.ProvinceName(a.Location)}. Loading takes days, faster in a good harbour.", why != null));
            }
            body.AddChild(row);
        }
        else if (f.Embarked.Count == 0 && !laidUp)
            body.AddChild(Ui.Text("No army of ours stands on this fleet's coast to go aboard.", 13, Ui.Dim));

        // Other fleets of ours lying with it.
        foreach (var o in sim.FleetsOf(player).Where(o => o.Id != id && o.Location == f.Location && o.Port == f.Port).Take(3).ToList())
        {
            int other = o.Id;
            body.AddChild(Ui.Btn($"Merge in the {o.Name} ({sim.FleetHulls(o, true)} ships)", () => SeaUi.Order(new MergeFleetsCmd(Main.I.Player, id, other)),
                "Join the other fleet's ships and soldiers to this one."));
        }
    }

    /// <summary>Places on the fleet's own coast that the waiting order could take, as buttons beside the map click.</summary>
    void AddQuickTargets(Simulation sim, Fleet f, SeaOrder order, int player)
    {
        IEnumerable<int> coast = sim.ZoneCoast(f.Location);
        List<int> targets = order switch
        {
            SeaOrder.Land => coast.Where(p => sim.CannotDisembark(player, f.Id, p) == null).ToList(),
            SeaOrder.Blockade => coast.Where(p => sim.IsPort(p) && sim.State.Provinces[p].Controller >= 0 && sim.AtWar(player, sim.State.Provinces[p].Controller)).ToList(),
            SeaOrder.Raid => coast.Where(p => sim.IsHostileTo(player, p)).ToList(),
            _ => new List<int>(),
        };
        if (targets.Count == 0) return;
        var row = Ui.Row(4, Ui.Text("Here:", 13, Ui.Dim));
        foreach (int p in targets.Take(5))
        {
            int target = p;
            row.AddChild(Ui.Btn(sim.ProvinceName(p), () => { SeaUi.BeginOrder(order, f.Id); SeaUi.MapClick(target); }));
        }
        body.AddChild(row);
    }

    static Button OrderButton(string text, SeaOrder order, int fleet, SeaOrder pending, string? why, string tip, bool current = false)
    {
        var b = Ui.Btn(text, () =>
        {
            if (SeaUi.Pending == order && SeaUi.PendingFleet == fleet) SeaUi.CancelOrder();
            else SeaUi.BeginOrder(order, fleet);
        }, why ?? tip, why != null);
        b.ToggleMode = true;
        b.SetPressedNoSignal(pending == order || current);
        return b;
    }

    static Button StanceButton(Simulation sim, Fleet f, FleetStance stance, string text)
    {
        int id = f.Id;
        var b = Ui.Btn(text, () => SeaUi.Order(new SetFleetStanceCmd(Main.I.Player, id, stance)), SeaUi.StanceTip(stance));
        b.ToggleMode = true;
        b.SetPressedNoSignal(f.Stance == stance && stance != FleetStance.LaidUp);
        return b;
    }

    static string KindName(Simulation sim, ShipLot l) => sim.KindOf(l)?.Name ?? l.Kind;

    static GridContainer Grid(int columns, params Control[] cells)
    {
        var g = new GridContainer { Columns = columns };
        g.AddThemeConstantOverride("h_separation", 12);
        g.AddThemeConstantOverride("v_separation", 2);
        foreach (var c in cells) g.AddChild(c);
        return g;
    }
}
