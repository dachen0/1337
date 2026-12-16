using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>Fleet orders that wait for a click on the map: where to sail, land, blockade or raid.</summary>
public enum SeaOrder { None, Sail, Land, Blockade, Raid }

/// <summary>
/// The sea in the UI (docs/design/sea.md), joined through the UI registry: the Sea map mode (ports by shipping, held
/// share and blockade; command and piracy drawn on the sea by <see cref="FleetLayer"/>), the fleet tokens, the fleet
/// panel, the port and sea zone section of the province panel (shipping, arrest, hired galleys, royal ships, command,
/// piracy, storms), the army panel's line for an army aboard, alerts, and fleet orders given by clicking the map.
/// </summary>
public static class SeaUi
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "Sea", Label = "Sea", Group = MapGroups.War, Order = 170, Depends = MapDeps.Economy,
            Tip = "The sea: rings on the water in the colour of the realm that commands each zone, and the piracy where it is rife. " +
                  "Ports teal by the shipping their merchants own, amber as the crown holds their ships, red when blockaded.",
            RepaintKey = s => s.FleetVersion, RepaintEveryDays = 5,
            Color = (x, p) => MapColor(x.Sim, p),
            Legend = x => Legend(x.Sim),
        });
        r.MapLayer(new MapLayerSpec { Id = "fleets", Order = 100, Create = () => new FleetLayer() });
        r.Panel(new PanelSpec
        {
            Id = "fleet", Title = "Fleet", Dock = Dock.BottomCentre, Order = 25, PlayerOnly = false,
            Create = () => new FleetPanel(),
            // "--panel=fleet:<id>", ":largest" (the player's, or the world's, largest fleet), ":demo" (a fleet arrested and
            // loaded at the biggest port, a second one sailing to it), ":port" (the biggest port selected).
            Open = OpenArg,
            IsOpen = () => SelectedFleet >= 0,
            Close = () => SelectFleet(-1, true),
            Flag = "fleet",
        });
        r.Section(new SectionSpec
        {
            Id = "port", Tab = Tabs.Trade, Order = 410, OnLand = true, OnSea = true,
            Visible = x => x.Sim.SeaOn && (x.Sea || x.Sim.IsPort(x.Id)),
            Build = (body, x) =>
            {
                if (x.Sea) AddZoneRows(body, x.Sim, x.Id, x.Player);
                else AddPortRows(body, x.Sim, x.Id, x.Player);
            },
            Signature = x => x.Sim.SeaOn ? x.Sim.FleetVersion * 2L + (ArmArrest ? 1 : 0) + 4L * (long)(x.Sim.BlockadeEfficiency(x.Id) * 20) : 0,
        });
        r.Section(new SectionSpec
        {
            Id = "aboard", Host = SectionHost.Army, Order = 50, Separator = false,
            Visible = x => x.Sim.FindArmy(x.Id) is { Fleet: > 0 },
            Build = (body, x) =>
            {
                var a = x.Sim.FindArmy(x.Id);
                if (a == null || x.Sim.FleetOf(a) is not { } f) return;
                body.AddChild(Ui.Row(6, Ui.Text($"Aboard the {f.Name}: {Where(x.Sim, f)}", 13, Ui.Gold, null, 400), Ui.Spacer(),
                    Ui.Btn("Fleet", () => SelectFleet(f.Id), "Open the fleet carrying the army.")));
            },
            Signature = x => x.Sim.SeaOn ? x.Sim.FleetVersion : 0,
        });
        r.Alerts(new AlertSource
        {
            Id = "sea", Label = "Blockades and landings",
            Collect = Alerts,
        });
    }

    // ------------------------------------------------------------------ the selected fleet

    /// <summary>The fleet shown in the fleet panel, or -1.</summary>
    public static int SelectedFleet { get; private set; } = -1;
    static int seenArmy = -1, seenProvince = -1;

    /// <summary>Opens the fleet panel (-1 closes it). From a list in the province panel the province stays selected.</summary>
    public static void SelectFleet(int id, bool keepProvince = false)
    {
        var main = Main.I;
        CancelOrder();
        if (id >= 0 && !keepProvince) main.SelectProvince(-1); // also clears the army
        else if (id >= 0 && main.SelectedArmy >= 0) main.SelectArmy(-1);
        SelectedFleet = id;
        seenArmy = main.SelectedArmy;
        seenProvince = main.SelectedProvince;
        FleetPanel.Instance?.Invalidate();
        main.Hud.MarkDirty();
    }

    /// <summary>
    /// Every frame (from the fleet layer): the fleet panel closes when its fleet is gone, the game is left, or the player
    /// selects an army or another province (Main knows nothing of fleets).
    /// </summary>
    public static void Watch()
    {
        var main = Main.I;
        if (SelectedFleet >= 0)
        {
            var sim = main.Sim;
            bool gone = main.InMenu || sim == null || !sim.SeaOn || sim.FindFleet(SelectedFleet) == null;
            bool other = (main.SelectedArmy >= 0 && main.SelectedArmy != seenArmy) || (main.SelectedProvince >= 0 && main.SelectedProvince != seenProvince);
            if (gone || other)
            {
                SelectedFleet = -1;
                CancelOrder();
                main.Hud.MarkDirty();
            }
        }
        seenArmy = main.SelectedArmy;
        seenProvince = main.SelectedProvince;
    }

    // ------------------------------------------------------------------ orders by map click

    /// <summary>The order waiting for a click on the map, and the fleet it is for.</summary>
    public static SeaOrder Pending { get; private set; }
    public static int PendingFleet { get; private set; } = -1;

    /// <summary>Arrests from the port section take armed ships (marines aboard, more wages).</summary>
    public static bool ArmArrest;

    public static void BeginOrder(SeaOrder order, int fleet)
    {
        Pending = order;
        PendingFleet = fleet;
        FleetPanel.Instance?.Invalidate();
        Main.I.Hud.MarkDirty();
    }

    public static void CancelOrder()
    {
        if (Pending == SeaOrder.None) return;
        Pending = SeaOrder.None;
        PendingFleet = -1;
        FleetPanel.Instance?.Invalidate();
        Main.I.Hud.MarkDirty();
    }

    public static string OrderHint(SeaOrder o) => o switch
    {
        SeaOrder.Sail => "Click a sea zone, or a coastal province to sail off it (a friendly port: put into it). Esc cancels.",
        SeaOrder.Land => "Click a province on the fleet's coast to put the soldiers ashore. Esc cancels.",
        SeaOrder.Blockade => "Click a port an enemy holds: the fleet sails to lie off it. Esc cancels.",
        SeaOrder.Raid => "Click an enemy coast to burn and plunder: the fleet sails there. Esc cancels.",
        _ => "",
    };

    /// <summary>A left click on the map while an order waits: gives it (true), or false when no order is waiting.</summary>
    public static bool MapClick(int p)
    {
        if (Pending == SeaOrder.None) return false;
        var order = Pending;
        int id = PendingFleet;
        CancelOrder();
        var main = Main.I;
        var sim = main.Sim;
        var f = sim.FindFleet(id);
        int player = main.Player;
        if (f == null || f.Owner != player || p < 0) return true;
        switch (order)
        {
            case SeaOrder.Sail:
                Order(new MoveFleetCmd(player, id, p));
                break;
            case SeaOrder.Land:
                Order(new DisembarkCmd(player, id, p));
                break;
            case SeaOrder.Blockade:
            case SeaOrder.Raid:
                StanceAndSail(sim, f, order == SeaOrder.Blockade ? FleetStance.Blockade : FleetStance.Raid, p);
                break;
        }
        return true;
    }

    /// <summary>Blockade or raid a place: set the stance, and sail to lie off it if the fleet is not there already.</summary>
    public static void StanceAndSail(Simulation sim, Fleet f, FleetStance stance, int p)
    {
        var main = Main.I;
        int player = main.Player;
        var zones = p >= 0 && !sim.Map.Provinces[p].Sea ? sim.CoastZones(p) : Array.Empty<int>();
        if (zones.Count == 0) { main.Hud.Toast(stance == FleetStance.Blockade ? "Blockade a port an enemy holds" : "Raid an enemy coast", true); return; }
        bool there = sim.FleetTouches(f, p) && f.Port < 0 && f.Path.Count == 0;
        if (!there)
        {
            var why = sim.CannotMoveFleet(player, f.Id, zones[0]);
            if (why != null) { main.Hud.Toast(why, true); return; }
        }
        if (!Order(new SetFleetStanceCmd(player, f.Id, stance, p)).Ok) return;
        if (!there) Order(new MoveFleetCmd(player, f.Id, zones[0]));
    }

    /// <summary>Runs a command; failures are shown by Main.Do, successes with a text as a toast.</summary>
    public static CommandResult Order(Command cmd)
    {
        var main = Main.I;
        var r = main.Do(cmd);
        if (r.Ok && !string.IsNullOrEmpty(r.Text)) main.Hud.Toast(r.Text);
        FleetPanel.Instance?.Invalidate();
        return r;
    }

    // ------------------------------------------------------------------ words

    public static string SourceName(ShipSource s) => s switch
    {
        ShipSource.Arrested => "Arrested",
        ShipSource.Royal => "Royal",
        ShipSource.Hired => "Hired",
        ShipSource.Prize => "Prize",
        _ => s.ToString(),
    };

    public static string SourceTip(ShipSource s) => s switch
    {
        ShipSource.Arrested => "Merchant ships taken into the crown's service from our ports. The owners are not paid and their trade stops while they are held; the crown pays the seamen.",
        ShipSource.Royal => "The crown's own ships, built in its ports. Laid up in a port of ours they cost only a small keep.",
        ShipSource.Hired => "A galley squadron hired by the month from a maritime town, for at least a few months.",
        ShipSource.Prize => "Ships taken in battle. The crown crews them, and sells them to its merchants when it lets them go.",
        _ => "",
    };

    public static string StanceName(FleetStance s) => s switch
    {
        FleetStance.Transport => "Transport",
        FleetStance.Patrol => "Patrol",
        FleetStance.Blockade => "Blockade",
        FleetStance.Raid => "Raid",
        FleetStance.LaidUp => "Laid up",
        _ => s.ToString(),
    };

    public static string StanceTip(FleetStance s) => s switch
    {
        FleetStance.Transport => "Transport: carries armies and avoids battle. Counts towards command of the sea only with soldiers aboard.",
        FleetStance.Patrol => "Patrol: holds its sea zone, seeks out enemy fleets and keeps the pirates down.",
        FleetStance.Blockade => "Blockade: lies off an enemy port to stop ships getting in or out (needs 1.5 times the defenders' strength there).",
        FleetStance.Raid => "Raid: puts its fighting men ashore on an enemy coast for a few days to burn and plunder.",
        FleetStance.LaidUp => "Laid up: royal ships in a port of ours, without crews, for a small keep. Thirty days to make ready again.",
        _ => "",
    };

    public static string PlanText(Simulation sim, Fleet f) => f.Plan switch
    {
        FleetPlan.Gather => "gathering ships and an army" + (f.PlanTarget >= 0 ? $" for {sim.ProvinceName(f.PlanTarget)}" : ""),
        FleetPlan.Sail => "carrying an army" + (f.PlanTarget >= 0 ? $" to {sim.ProvinceName(f.PlanTarget)}" : ""),
        FleetPlan.Home => "going home",
        FleetPlan.Blockade => "blockading" + (f.PlanTarget >= 0 ? $" {sim.ProvinceName(f.PlanTarget)}" : ""),
        FleetPlan.Raid => "raiding enemy coasts",
        FleetPlan.Patrol => "patrolling",
        _ => "",
    };

    /// <summary>Where the fleet is and what it is doing, in one sentence.</summary>
    public static string Where(Simulation sim, Fleet f)
    {
        string zone = sim.ProvinceName(f.Location);
        int day = sim.State.Day;
        if (f.Landing >= 0)
            return $"Putting soldiers ashore at {sim.ProvinceName(f.Landing)}, done by {new Date(f.LandingDone).ToShort()}.";
        if (f.Stance == FleetStance.Raid && f.Target >= 0 && f.Path.Count == 0 && f.Port < 0 && f.RaidUntil >= day)
            return $"Raiding {sim.ProvinceName(f.Target)} from the {zone}.";
        if (f.Path.Count > 0)
        {
            int last = f.Path[^1];
            string dest = f.DestPort >= 0 ? sim.ProvinceName(f.DestPort) : sim.ProvinceName(last);
            double days = sim.SeaDaysBetween(f.Location, f.DestPort >= 0 ? f.DestPort : last);
            string eta = double.IsInfinity(days) ? "" : $", about {Math.Max(1, Math.Round(days)):F0} days with fair winds";
            if (f.Port >= 0) return $"In {sim.ProvinceName(f.Port)}, waiting for a fair wind to sail for {dest}{eta}.";
            return $"Sailing through the {zone} for {dest}{eta}.";
        }
        if (f.DestPort >= 0 && f.DestPort != f.Port) return $"Putting into {sim.ProvinceName(f.DestPort)}.";
        if (f.Port >= 0) return $"In the port of {sim.ProvinceName(f.Port)}, on the {zone}.";
        if (f.Stance == FleetStance.Blockade && f.Target >= 0) return $"Lying off {sim.ProvinceName(f.Target)} in the {zone}.";
        return $"At sea in the {zone}.";
    }

    public static string FleetLabel(Simulation sim, Fleet f) =>
        $"{f.Name}: {sim.FleetHulls(f)} ships" + (f.Embarked.Count > 0 ? $", {Ui.K(sim.EmbarkedMen(f))} soldiers aboard" : "");

    /// <summary>A button with the owner's colour that opens the fleet panel.</summary>
    public static Control FleetButton(Simulation sim, Fleet f, bool keepProvince, string? suffix = null)
    {
        int id = f.Id;
        var b = Ui.Btn(FleetLabel(sim, f) + (suffix ?? ""), () => SelectFleet(id, keepProvince), Where(sim, f));
        b.AddThemeFontSizeOverride("font_size", 13);
        return Ui.Row(6, Ui.Swatch(Ui.Rgb(sim.C(f.Owner).Color)), b);
    }

    static GridContainer Grid(int columns, params Control[] cells)
    {
        var g = new GridContainer { Columns = columns };
        g.AddThemeConstantOverride("h_separation", 12);
        g.AddThemeConstantOverride("v_separation", 3);
        foreach (var c in cells) g.AddChild(c);
        return g;
    }

    /// <summary>A breakdown in fractions shown as percentages (piracy).</summary>
    static string PctFormat(Breakdown b, string title, double total)
    {
        var pct = new Breakdown();
        foreach (var l in b.Lines) pct.Lines.Add(l.Kind is Breakdown.Kind.Base or Breakdown.Kind.Add ? l with { Value = l.Value * 100 } : l);
        return pct.Format(title, total * 100, 0, "%");
    }

    public static string PiracyTip(Simulation sim, int zone)
    {
        var b = new Breakdown();
        double v = sim.PiracyOf(zone, b);
        return PctFormat(b, $"Piracy in the {sim.ProvinceName(zone)}", v) +
               "\n\nThe share of passing ships that pirates and privateers trouble. Above the usual level it cuts the sea trade of the coast's ports, " +
               "and transports without fighting men lose ships to it unless their own side commands the zone.";
    }

    // ------------------------------------------------------------------ province panel: ports

    /// <summary>The port section: shipping, sea trade, blockade, piracy, fleets in port; for our own port arrest, hire and build.</summary>
    public static void AddPortRows(VBoxContainer body, Simulation sim, int p, int player)
    {
        if (!sim.SeaOn || sim.Map.Provinces[p].Sea || !sim.IsPort(p)) return;
        var main = Main.I;
        var ps = sim.State.Provinces[p];
        var zones = sim.CoastZones(p);
        int zone = zones.Count > 0 ? zones[0] : -1;
        body.AddChild(Ui.Row(6, Ui.Header("Port"), Ui.Spacer(),
            Ui.Text(zone >= 0 ? $"on the {sim.ProvinceName(zone)}" : "", 13, Ui.Dim, zones.Count > 1 ? "Also opens on: " + string.Join(", ", zones.Skip(1).Select(sim.ProvinceName)) : null)));

        double shipping = sim.Shipping(p), free = sim.ShippingAvailable(p), held = sim.ShippingArrested(p);
        var capB = new Breakdown();
        double cap = sim.SeaCapacityFactor(p, capB);
        double blockade = sim.BlockadeEfficiency(p);
        var cells = new List<Control>
        {
            Ui.Text("Harbour"), Ui.Text(Ui.Pct(sim.Harbour(p)), 0, null,
                "Harbour quality: how well ships lie and load here. A better harbour embarks soldiers faster and grows more shipping."),
            Ui.Text("Shipping"), Ui.Text($"{shipping:N0} tons", 0, null,
                $"Tons of shipping the port's merchants own, held by the crown or not (about {shipping / Math.Max(1, sim.D.ArrestShipTons):N0} ships of {sim.D.ArrestShipTons:N0} tons).\n" +
                $"Normal for its trade: {sim.ShippingTarget(p):N0} tons; it moves towards that by {Ui.Pct(sim.D.ShippingGrowthYearly)} of the gap a year."),
            Ui.Text("Free to trade"), Ui.Text($"{free:N0} tons", 0, null, "Ships at their owners' business: the sea trade's carriers, and what the crown could still arrest."),
            Ui.Text("Held by the crown"), Ui.Text(held > 0.5 ? $"{held:N0} tons ({Ui.Pct(held / Math.Max(1, shipping))})" : "none", 0, held > 0.5 ? Ui.Bad : Ui.Dim,
                "Ships arrested into crown fleets. Their trade is lost while they are away, the burghers grow restless, and the ships wear out."),
            Ui.Text("Sea trade"), Ui.Text(Ui.Pct(cap), 0, cap < 0.9 ? Ui.Bad : null,
                capB.Format("Sea carrying capacity", cap, 2) + "\n\nThe share of the port's normal sea carrying the markets can use now."),
            Ui.Text("Blockade"), BlockadeLabel(sim, p, zones, blockade),
        };
        if (zone >= 0)
        {
            double pir = sim.ZoneState(zone).Piracy;
            cells.Add(Ui.Text("Piracy"));
            cells.Add(Ui.Text($"{Ui.Pct(pir)} in the {sim.ProvinceName(zone)}", 0, pir > sim.D.PiracyBase + 0.05 ? Ui.Bad : null, PiracyTip(sim, zone)));
        }
        double depth = sim.ShipbuildingDepth(p);
        cells.Add(Ui.Text("Shipbuilding"));
        cells.Add(Ui.Text(Ui.Pct(depth), 0, null,
            "How deep the port's shipbuilding runs: an arsenal gives the full depth; otherwise the harbour and the number of burghers.\n" +
            "Deeper yards build royal ships faster (a shallow yard takes up to half as long again). Galleys need an arsenal."));
        body.AddChild(Grid(2, cells.ToArray()));

        // Fleets in port, and lying off it.
        var fleets = sim.State.Sea!.Fleets.Where(f => !f.Removed && (f.Port == p || f.Port < 0 && f.Path.Count == 0 && zones.Contains(f.Location) && f.Target == p)).ToList();
        foreach (var f in fleets)
            body.AddChild(FleetButton(sim, f, true, f.Port == p ? "" : " (off the port)"));

        bool ours = player >= 0 && ps.Owner == player && ps.Controller == player;
        if (!ours) return;
        AddArrestRows(body, sim, p, player);
        AddHireRows(body, sim, p, player);
        AddBuildRows(body, sim, p, player);
    }

    static Label BlockadeLabel(Simulation sim, int p, IReadOnlyList<int> zones, double e)
    {
        if (e <= 0) return Ui.Text("none", 0, Ui.Dim, "No enemy fleet lies off the port.");
        string tip = "";
        double best = -1;
        foreach (int z in zones)
        {
            var b = new Breakdown();
            double v = sim.BlockadeOf(p, z, b);
            if (v > best) { best = v; tip = b.Format($"Blockade from the {sim.ProvinceName(z)}", v, 2); }
        }
        return Ui.Text($"blockaded ({Ui.Pct(e)} closed)", 0, Ui.Bad,
            tip + "\n\nA blockade stops the port's sea trade, and relief for a besieged garrison gets in each month only with chance 1 - this.");
    }

    static void AddArrestRows(VBoxContainer body, Simulation sim, int p, int player)
    {
        var main = Main.I;
        body.AddChild(Ui.Row(6, Ui.Text("Arrest ships here", 14, Ui.Gold), Ui.Spacer(),
            Check("Armed for war", ArmArrest, on => { ArmArrest = on; main.Hud.Province.ForceRefresh(); },
                $"Put {sim.D.ArmedMarinesPerTon:F2} fighting men a ton aboard: the fleet can fight and patrol, at more wages.")));
        double max = sim.ArrestableTons(player, p);
        int ports = sim.ArrestablePorts(player, p).Count;
        body.AddChild(Ui.Text(max >= 1
                ? $"Up to {max:N0} tons could be taken from {ports} of our ports and gathered here, arriving over the next weeks."
                : "None of our ports has ships free to arrest.", 13, Ui.Dim, width: 360));
        var row = Ui.Row(6);
        var amounts = new List<double> { 2000, 5000, 10000 }.Where(t => t < max * 0.95).ToList();
        foreach (double t in amounts) row.AddChild(ArrestButton(sim, p, player, t, $"{t:N0}", max));
        if (max >= 1) row.AddChild(ArrestButton(sim, p, player, Math.Floor(max), amounts.Count > 0 ? $"All ({max:N0})" : $"{max:N0} tons", max));
        if (row.GetChildCount() > 0) body.AddChild(row);
    }

    static Button ArrestButton(Simulation sim, int p, int player, double tons, string label, double max)
    {
        var why = sim.CannotArrest(player, p, tons);
        double wages = tons / sim.D.TonsPerMariner * sim.MarinerWage + (ArmArrest ? tons * sim.D.ArmedMarinesPerTon * sim.MarinerWage : 0);
        string tip = why ?? $"Arrest {tons:N0} tons{(ArmArrest ? ", armed for war" : "")}: about {tons / Math.Max(1, sim.D.ArrestShipTons):N0} ships and {tons / sim.D.TonsPerMariner:N0} seamen" +
            (ArmArrest ? $" with {tons * sim.D.ArmedMarinesPerTon:N0} fighting men" : "") + ".\n" +
            $"Wages about {wages:F1} gold a month. They carry about {tons / sim.D.TonsPerSoldier:N0} soldiers.\n" +
            $"Nearer ports' ships come first (at most {Ui.Pct(sim.D.ArrestMaxShare)} of each port's); the word takes weeks to spread, so the last arrive later.\n" +
            "The merchants lose the trade of the ships while the crown holds them.";
        return Ui.Btn(label, () => Order(new ArrestShipsCmd(Main.I.Player, p, tons, ArmArrest)), tip, why != null);
    }

    static CheckBox Check(string text, bool on, Action<bool> changed, string tip)
    {
        var c = new CheckBox { Text = text, ButtonPressed = on, FocusMode = Control.FocusModeEnum.None, TooltipText = tip };
        c.AddThemeFontSizeOverride("font_size", 13);
        c.Toggled += v => changed(v);
        return c;
    }

    static void AddHireRows(VBoxContainer body, Simulation sim, int p, int player)
    {
        var offers = sim.State.Sea!.Offers.Where(o => o.HiredBy < 0)
            .Select(o => (Offer: o, Days: sim.SeaDaysBetween(o.Port, p)))
            .Where(x => !double.IsInfinity(x.Days))
            .OrderBy(x => x.Days).ThenBy(x => x.Offer.Id).Take(6).ToList();
        body.AddChild(Ui.Text("Hire galleys", 14, Ui.Gold));
        if (offers.Count == 0) { body.AddChild(Ui.Text("No galley squadron for hire can reach this port.", 13, Ui.Dim)); return; }
        var galley = sim.Data.Ships.All.FirstOrDefault(k => k.Hire);
        foreach (var (o, days) in offers)
        {
            var why = sim.CannotHire(player, o.Id, p);
            int owner = sim.State.Provinces[o.Port].Owner;
            string tip = $"{o.Galleys} galleys of {sim.ProvinceName(o.Port)} ({sim.CountryName(owner)}): {o.Monthly:F1} gold a galley a month, " +
                         $"{o.Galleys * o.Monthly:F1} a month for the squadron, for at least {sim.D.GalleyHireMinMonths} months.\n" +
                         (galley != null ? $"{o.Galleys * galley.Crew:N0} rowers and seamen, {o.Galleys * galley.Marines:N0} crossbowmen; they carry {o.Galleys * galley.TroopsShort:N0} soldiers " +
                                           $"on legs of {sim.D.GalleyShortLegDays:F0} days or less, {o.Galleys * galley.TroopsLong:N0} on longer ones.\n" : "") +
                         $"About {Math.Max(1, Math.Round(days)):F0} days' rowing to here." + (why != null ? $"\n\n{why}" : "");
            int id = o.Id;
            body.AddChild(Ui.Row(6,
                Ui.Text($"{o.Galleys} galleys of {sim.ProvinceName(o.Port)}, {o.Monthly:F1} gold a galley a month", 13, why != null ? Ui.Dim : null, tip),
                Ui.Spacer(),
                Ui.Btn("Hire", () => Order(new HireGalleysCmd(Main.I.Player, id, p)), tip, why != null)));
        }
    }

    static void AddBuildRows(VBoxContainer body, Simulation sim, int p, int player)
    {
        body.AddChild(Ui.Text("Build royal ships", 14, Ui.Gold));
        double depth = sim.ShipbuildingDepth(p);
        foreach (var k in sim.Data.Ships.All)
        {
            int months = (int)Math.Ceiling(k.BuildMonths * (1.5 - 0.5 * depth));
            string what = k.Tons > 0 ? $"{k.Tons:N0} tons, {k.Crew:N0} crew" : $"{k.Crew:N0} crew, {k.Marines:N0} marines";
            string tip = $"{k.Name}: {what}; {k.Cost:F0} gold a hull, ready in {months} months here.\n" +
                         $"Royal ships belong to the crown: they cost their crews' wages at sea, and a small keep laid up in port." +
                         (k.Needs != null ? $"\nNeeds {(sim.Data.Buildings.TryGet(k.Needs, out var nb) ? nb.Name : k.Needs)} in the port." : "");
            var row = Ui.Row(6, Ui.Text($"{k.Name} ({k.Cost:F0} gold, {months} months)", 13, null, tip), Ui.Spacer());
            foreach (int n in new[] { 1, 5 })
            {
                var why = sim.CannotBuildShip(player, p, k.Id, n);
                string id = k.Id;
                int hulls = n;
                row.AddChild(Ui.Btn(n == 1 ? "Build 1" : $"{n}", () => Order(new BuildShipCmd(Main.I.Player, p, id, hulls)),
                    why ?? $"Lay down {n} {k.Name.ToLowerInvariant()}{(n > 1 ? "s" : "")} for {k.Cost * n:F0} gold.", why != null));
            }
            body.AddChild(row);
        }
        foreach (var b in sim.State.Sea!.Builds.Where(b => b.Port == p && b.Country == player))
        {
            string name = sim.Data.Ships.TryGet(b.Kind, out var k) ? k.Name.ToLowerInvariant() : b.Kind;
            body.AddChild(Ui.Text($"On the stocks: {b.Hulls} {name}{(b.Hulls > 1 ? "s" : "")}, ready by {new Date(b.Done).ToShort()}", 13, Ui.Gold));
        }
    }

    // ------------------------------------------------------------------ province panel: sea zones

    /// <summary>A sea zone: who commands it, piracy, storms and winds, its ports and the fleets in it.</summary>
    public static void AddZoneRows(VBoxContainer body, Simulation sim, int zone, int player)
    {
        body.AddChild(Ui.Text("Sea zone", 15, Ui.Dim));
        int c = sim.CommandOf(zone);
        var zs = sim.ZoneState(zone);
        string cmdTip = sim.CommandText(zone) +
                        "\n\nCommand of the sea goes to the strongest presence of patrolling, blockading and troop-carrying fleets, if it is at least " +
                        $"{sim.D.MinCommand:N0} and {sim.D.CommandRatio:F0} times the rival's; it fades once the fleets leave. " +
                        "An enemy in command cuts sea supply and closes straits.";
        if (c >= 0)
            body.AddChild(Ui.Row(6, Ui.Text("Commanded by", 14), Ui.Swatch(Ui.Rgb(sim.C(c).Color)), Ui.Text(sim.CountryName(c), 14, c == player ? Ui.Good : null, cmdTip)));
        else
            body.AddChild(Ui.Text(zs.Leader >= 0 ? $"Not commanded: {sim.CountryName(zs.Leader)} is strongest here" : "Not commanded: no fleet has been here lately", 14, null, cmdTip, 360));
        double storm = sim.StormChance(zone), sail = sim.SailChance(zone);
        body.AddChild(Grid(2,
            Ui.Text("Piracy"), Ui.Text(Ui.Pct(zs.Piracy), 0, zs.Piracy > sim.D.PiracyBase + 0.05 ? Ui.Bad : null, PiracyTip(sim, zone)),
            Ui.Text("Storms"), Ui.Text($"{Ui.F(storm * 100, 1)}% a day", 0, storm >= 0.03 ? Ui.Bad : null,
                $"Chance of a storm on any day this month in the {sim.ProvinceName(zone)} (more in winter, on the open ocean and in high latitudes).\n" +
                $"A storm sinks {Ui.Pct(sim.D.StormLossMin)} to {Ui.Pct(sim.D.StormLossMax)} of a fleet's ships, galleys three times as many, and the soldiers aboard them."),
            Ui.Text("Fair winds"), Ui.Text($"{Ui.Pct(sail)} of days", 0, null,
                "Chance that sailing ships at sea here make way on a given day this month; galleys row whatever the wind.")));
        var ports = sim.ZoneCoast(zone).Where(sim.IsPort).ToList();
        if (ports.Count > 0)
            body.AddChild(Ui.Text("Ports: " + string.Join(", ", ports.Take(10).Select(sim.ProvinceName)) + (ports.Count > 10 ? $" and {ports.Count - 10} more" : ""), 13, Ui.Dim, width: 360));
        var fleets = sim.State.Sea!.Fleets.Where(f => !f.Removed && f.Location == zone).ToList();
        if (fleets.Count == 0) return;
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header("Fleets"));
        foreach (var f in fleets) body.AddChild(FleetButton(sim, f, true, f.Port >= 0 ? $" (in {sim.ProvinceName(f.Port)})" : ""));
    }

    // ------------------------------------------------------------------ the Sea map mode

    static readonly Color Inland = new(0.76f, 0.74f, 0.69f);
    static readonly Color Coast = new(0.84f, 0.81f, 0.72f);
    static readonly Color PortPale = new(0.70f, 0.80f, 0.80f);
    static readonly Color PortDeep = new(0.16f, 0.44f, 0.52f);
    static readonly Color HeldColor = new(0.90f, 0.60f, 0.22f);
    static readonly Color BlockadedColor = new(0.82f, 0.20f, 0.16f);
    /// <summary>Piracy on the water (drawn by the fleet layer): from faint to a dark rust as it rises above the usual.</summary>
    public static readonly Color PirateColor = new(0.45f, 0.12f, 0.08f);

    static int refVersion = -1;
    static double refShipping = 1;

    /// <summary>Shipping of the 95th-percentile port, so the ports' shades stay informative as trade grows.</summary>
    static double ReferenceShipping(Simulation s)
    {
        if (refVersion == s.EconomyVersion) return refShipping;
        refVersion = s.EconomyVersion;
        var v = s.State.Sea!.Ports.Select(x => x.Shipping).Where(x => x > 0).OrderBy(x => x).ToList();
        refShipping = v.Count > 0 ? Math.Max(1, v[(int)(v.Count * 0.95)]) : 1;
        return refShipping;
    }

    static Color PortShade(double t) => PortPale.Lerp(PortDeep, (float)Math.Clamp(t, 0, 1));

    /// <summary>Piracy above the usual level as 0..1 (0.3 above it is the darkest).</summary>
    public static float PiracyLevel(Simulation s, double piracy) => (float)Math.Clamp((piracy - s.D.PiracyBase) / 0.3, 0, 1);

    /// <summary>Land in the Sea mode: ports teal by their shipping, amber as the crown holds their ships, red when blockaded; other coast sand, inland grey.</summary>
    public static Color MapColor(Simulation s, int p)
    {
        var pd = s.Map.Provinces[p];
        if (!s.SeaOn || !s.IsPort(p)) return pd.Coastal ? Coast : Inland;
        if (s.PortBlockaded(p)) return BlockadedColor;
        double ship = s.Shipping(p);
        var port = PortShade(Math.Sqrt(ship / ReferenceShipping(s)));
        double held = ship > 0 ? s.ShippingArrested(p) / ship : 0;
        if (held > 0.02) port = port.Lerp(HeldColor, (float)Math.Clamp(0.3 + held, 0, 1));
        return port;
    }

    static LegendSpec? Legend(Simulation s)
    {
        if (!s.SeaOn) return null;
        double top = ReferenceShipping(s);
        var l = LegendSpec.Scale("Ports: shipping owned", t => PortShade(Math.Sqrt(t)), "none", $"{top:N0} tons",
            "Rings on the water: the realm commanding the zone. Rust lettering: pirates above the usual.");
        l.Swatches.Add((HeldColor, "ships held by the crown"));
        l.Swatches.Add((BlockadedColor, "blockaded"));
        l.Swatches.Add((Coast, "coast without a port"));
        return l;
    }

    // ------------------------------------------------------------------ alerts

    /// <summary>Our ports blockaded, enemies landing or raiding on our coasts.</summary>
    static IEnumerable<Alert> Alerts(Simulation sim, int pc)
    {
        if (!sim.SeaOn || pc < 0) yield break;
        foreach (int p in sim.ProvincesOf(pc))
        {
            if (!sim.IsPort(p) || sim.State.Provinces[p].Controller != pc || !sim.PortBlockaded(p)) continue;
            yield return new Alert($"{sim.ProvinceName(p)} is blockaded ({Ui.Pct(sim.BlockadeEfficiency(p))} closed)", Severity.Warning)
            {
                Key = $"blockade:{p}", Jump = UiTarget.Province(p),
                Tip = "An enemy fleet lies off the port: its sea trade stops, and a besieged garrison gets relief only now and then. " +
                      "Drive it off with armed ships of our own.",
            };
        }
        int day = sim.State.Day;
        foreach (var f in sim.State.Sea!.Fleets)
        {
            if (f.Removed || !sim.AtWar(f.Owner, pc)) continue;
            if (f.Landing >= 0 && Ours(sim, f.Landing, pc))
                yield return new Alert($"{sim.CountryName(f.Owner)} is landing {Ui.K(sim.EmbarkedMen(f))} men at {sim.ProvinceName(f.Landing)}", Severity.Urgent)
                {
                    Key = $"landing:{f.Id}:{f.Landing}", PauseByDefault = true, Jump = UiTarget.Province(f.Landing),
                    Tip = $"The {f.Name} is putting soldiers ashore; they are on land by {new Date(f.LandingDone).ToShort()}.",
                };
            else if (f.Stance == FleetStance.Raid && f.Target >= 0 && f.RaidUntil >= day && f.Path.Count == 0 && Ours(sim, f.Target, pc))
                yield return new Alert($"Raiders of {sim.CountryName(f.Owner)} are burning {sim.ProvinceName(f.Target)}", Severity.Warning)
                {
                    Key = $"raid:{f.Id}:{f.Target}", Jump = UiTarget.Province(f.Target),
                    Tip = $"Men of the {f.Name} are ashore for a few days, plundering and burning ships in port. An army coming up drives them off.",
                };
        }
    }

    static bool Ours(Simulation sim, int p, int pc) => sim.State.Provinces[p].Owner == pc || sim.State.Provinces[p].Controller == pc;

    // ------------------------------------------------------------------ opening the panel (and automation)

    /// <summary>
    /// The fleet panel's argument: a fleet id; "largest" (the player's largest fleet, observing the world's, with the
    /// camera on it); "demo" (ships arrested at the biggest port arrive at once, a regiment goes aboard, a second fleet
    /// sails to join, the camera on the port); "port" (the biggest port selected); "" the player's first fleet.
    /// </summary>
    static void OpenArg(string arg)
    {
        var main = Main.I;
        var sim = main.Sim;
        if (sim == null || !sim.SeaOn) { GD.PushWarning("--panel=fleet: the sea is off"); return; }
        if (int.TryParse(arg, out int id)) { if (sim.FindFleet(id) != null) SelectFleet(id); return; }
        switch (arg)
        {
            case "demo": Demo(sim, false); return;
            case "port": Demo(sim, true); return;
        }
        var f = sim.State.Sea!.Fleets.Where(x => !x.Removed && (main.Player < 0 || x.Owner == main.Player))
            .OrderByDescending(x => arg == "largest" && x.Embarked.Count > 0).ThenByDescending(x => arg == "largest" ? sim.FleetHulls(x, true) : 0).ThenBy(x => x.Id)
            .FirstOrDefault();
        if (f == null) { GD.PushWarning("--panel=fleet: no fleet"); return; }
        var z = sim.Map.Provinces[f.Location];
        main.Camera.FocusOn(new Vector2(z.CenterX, z.CenterY + 130 / main.Camera.Zoom.X));
        SelectFleet(f.Id);
    }

    /// <summary>The demo (and "port"): the played realm's biggest port, or that of the realm with the most shipping.</summary>
    static void Demo(Simulation sim, bool portOnly)
    {
        var main = Main.I;
        int c = main.Player;
        if (c < 0 || sim.RealmShipping(c) < 1)
        {
            // Observing, or playing a realm without ships: take the realm with the most shipping.
            c = sim.State.Countries.Where(x => x.Alive).OrderByDescending(x => sim.RealmShipping(x.Id)).ThenBy(x => x.Id).First().Id;
            if (main.Player >= 0)
            {
                bool paused = main.Paused;
                main.PlayAs(c);
                main.Paused = paused; // "--run" still runs
            }
        }
        var ports = sim.ProvincesOf(c).Where(p => sim.IsPort(p) && sim.State.Provinces[p].Controller == c).OrderByDescending(sim.Shipping).ThenBy(p => p).ToList();
        if (ports.Count == 0) { GD.PushWarning($"--panel=fleet: {sim.CountryName(c)} has no port"); return; }
        int port = ports[0];
        // The port a little above the middle of the screen, clear of the fleet panel (or right of the province panel).
        var pd = sim.Map.Provinces[port];
        main.Camera.FocusOn(new Vector2(pd.CenterX, pd.CenterY) + new Vector2(portOnly ? -150 : 0, portOnly ? 0 : 130) / main.Camera.Zoom.X);
        if (portOnly) { main.SelectProvince(port); return; }
        var f = DemoFleet(sim, c, port, Math.Min(6000, Math.Floor(sim.ArrestableTons(c, port))));
        if (f == null) return;
        // An army aboard: one standing at the port, or a fresh regiment.
        var a = sim.ArmiesOf(c).FirstOrDefault(x => x.Fleet == 0 && x.Location == port && x.Men <= sim.FleetCapacity(f))
                ?? sim.CreateArmy(c, port, 1, 1.0);
        var r = sim.Execute(new EmbarkCmd(c, f.Id, a.Id));
        if (!r.Ok) GD.PushWarning($"--panel=fleet:demo: embark failed: {r.Text}");
        // A second fleet from another port, sailing to join the first: shows a course on the map.
        int other = ports.Skip(1).FirstOrDefault(p => !sim.CoastZones(p).Contains(f.Location) && !double.IsInfinity(sim.SeaDaysBetween(p, port)), -1);
        if (other >= 0 && DemoFleet(sim, c, other, Math.Min(2000, Math.Floor(sim.ArrestableTons(c, other)))) is { } g)
            sim.Execute(new MoveFleetCmd(c, g.Id, port));
        SelectFleet(f.Id);
    }

    /// <summary>Arrests ships at the port for a new fleet and has every lot arrive today.</summary>
    static Fleet? DemoFleet(Simulation sim, int c, int port, double tons)
    {
        var r = sim.Execute(new ArrestShipsCmd(c, port, tons));
        if (!r.Ok) { GD.PushWarning($"--panel=fleet:demo: arrest at {sim.ProvinceName(port)} failed: {r.Text}"); return null; }
        var f = sim.FleetsOf(c).Where(x => x.Port == port).OrderByDescending(x => x.Id).First();
        foreach (var l in f.Lots) l.Arrives = sim.State.Day;
        f.BusyUntil = sim.State.Day;
        sim.FleetVersion++;
        return f;
    }
}
