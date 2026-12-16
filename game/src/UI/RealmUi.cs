using System.Text;
using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The realm in the HUD (docs/design/realm.md): the map modes Grip and Holders (the Realm group), and the province panel's
/// lines on the province's holder, the holder's grip on it and who gets what of its output. The realm panel itself
/// is RealmPanel.cs.
/// </summary>
public static class RealmUi
{
    [UiModule]
    static void Register(UiRegistry r)
    {
        r.MapMode(new MapModeSpec
        {
            Id = "Grip", Label = "Grip", Group = MapGroups.Realm, Order = 150, Depends = MapDeps.Economy,
            Tip = "How firmly each province's holder runs it: green firm, red loose. It falls with messenger days from the holder's seats.",
            RepaintKey = s => s.RealmVersion,
            Color = (x, p) => x.Sim.State.Provinces[p].Owner < 0 ? MapView.Unowned : Ui.Gradient(x.Sim.Grip(p)),
            Legend = _ => LegendSpec.Scale("Grip of the holder", Ui.Gradient, "loose", "firm", "It falls with messenger days from the holder's seats."),
        });
        r.MapMode(new MapModeSpec
        {
            Id = "Holders", Label = "Holders", Group = MapGroups.Realm, Order = 160, Depends = MapDeps.Economy,
            Tip = "Who holds the land: the crown's domain in its country's colour, each lord's lands in a shade of it.",
            RepaintKey = s => s.RealmVersion,
            Color = (x, p) => HoldersColor(x.Sim, p),
            Legend = _ => new LegendSpec { Title = "Holders", Note = "The crown's domain in its country's colour, each lord's lands a shade of it; seats darker." },
        });
        r.Section(new SectionSpec
        {
            Id = "holder", Tab = Tabs.Holders, Order = 210,
            Signature = x => x.Sim.RealmVersion,
            Build = (body, x) => ProvinceRows(body, x.Sim, x.Id),
        });
    }

    /// <summary>The crown's domain in its country's colour, each lordship a distinct shade of it, seats darker.</summary>
    static Color HoldersColor(Simulation s, int p)
    {
        var ps = s.State.Provinces[p];
        if (ps.Owner < 0) return MapView.Unowned;
        var baseColor = Ui.Rgb(s.C(ps.Owner).Color);
        if (ps.Holder < 0)
            return ps.GripSeat == p ? baseColor.Darkened(0.25f) : baseColor;
        uint h = (uint)(ps.Holder + 1) * 2654435761u;
        float shift = ((h >> 8) % 1000) / 1000f;
        var shade = Color.FromHsv((baseColor.H + (shift - 0.5f) * 0.16f + 1f) % 1f,
            Mathf.Clamp(baseColor.S * (0.45f + 0.5f * ((h >> 18) % 100) / 100f), 0.1f, 1f),
            Mathf.Clamp(baseColor.V * (0.75f + 0.45f * ((h >> 4) % 100) / 100f), 0.25f, 1f));
        var lord = s.HolderOf(p);
        return lord != null && lord.Seat == p ? shade.Darkened(0.3f) : shade;
    }

    /// <summary>The province's holder, grip and split of output, and the crown's grant or confiscation.</summary>
    static void ProvinceRows(VBoxContainer body, Simulation sim, int p)
    {
        var ps = sim.State.Provinces[p];
        if (ps.Owner < 0) return;
        var main = Main.I;
        int player = main.Player;
        var lord = sim.HolderOf(p);
        double output = sim.ProvinceOutput(p);
        var crownB = new Breakdown();
        var lordB = new Breakdown();
        var split = sim.Split(p, crownB, lordB);
        var gripB = new Breakdown();
        double grip = sim.Grip(p, gripB);

        Control holder;
        if (lord == null)
            holder = Ui.Text(ps.GripSeat == p ? "Crown domain (a seat of the crown)" : "Crown domain", 14, Ui.Gold,
                "The crown holds this land itself: it takes the rents (as far as its officers' grip reaches) and its taxes.");
        else
        {
            var head = sim.LordHead(lord);
            holder = Ui.Btn($"House {sim.HouseName(lord.House)}" + (head != null ? $": {sim.NameOf(head)}, {sim.AgeOf(head)}" : ""),
                () => RealmPanel.Open(lord.Realm, lord.Id),
                $"{sim.LordName(lord)} holds {sim.HoldingsOf(lord.Id).Count} province(s) of {sim.CountryName(lord.Realm)}" +
                (lord.Seat == p ? " and sits here." : $"; its seat is {sim.ProvinceName(lord.Seat)}.") +
                $"\nLoyalty {Ui.F(lord.Loyalty, 0)}, dues paid {Ui.Pct(lord.Compliance)}. Click for the realm's lords.");
        }
        body.AddChild(Ui.Row(6, Ui.Text("Held by", 13, Ui.Dim), holder));

        string gripTip = gripB.Format("Grip", grip) +
                         $"\n\nHow firmly the holder runs the province: rents, taxes and men reach it in this share." +
                         $"\nGrip falls with messenger days from the holder's nearest seat (half at {Ui.F(sim.RR.GripHalfDays, 0)} days).";
        string takeTip = $"Of {Ui.F(output, 2)} gold of output a month, {Ui.Pct(split.Take)} is taken as rent{(lord == null ? " and taxes" : "")}.";
        var cells = new List<Control>
        {
            Ui.Text("Grip"), Ui.Text($"{Ui.Pct(grip)} ({Ui.F(ps.GripDays, 0)} days from {(ps.GripSeat >= 0 ? sim.ProvinceName(ps.GripSeat) : "any seat")})", 0, Ui.Gradient(grip), gripTip),
            Ui.Text("To the crown"), Ui.Text($"{Ui.F(output * split.Crown, 2)} / month ({Ui.F(split.Crown * 100, 1)}%)", 0, null,
                crownB.Format("Crown's share of output", split.Crown, 4) + "\n\n" + takeTip),
        };
        if (lord != null)
        {
            cells.Add(Ui.Text("To the lord"));
            cells.Add(Ui.Text($"{Ui.F(output * split.Lord, 2)} / month ({Ui.F(split.Lord * 100, 1)}%)", 0, null,
                lordB.Format($"House {sim.HouseName(lord.House)}'s share of output", split.Lord, 4) + "\n\n" + takeTip +
                $"\nThe lord owes the crown {Ui.Pct(split.Owed)} of its take and pays {Ui.Pct(split.Compliance)} of what it owes."));
            var levy = sim.ManpowerOf(p) * grip;
            cells.Add(Ui.Text("Lord's levy"));
            cells.Add(Ui.Text($"{Ui.K(levy)} men", 0, null, "Men the lord could raise here: the province's manpower times its grip. " +
                                                             "They reach the crown only if the lord sends them."));
        }
        else if (sim.RealmOf(ps.Owner) is var cr && sim.LordsOf(ps.Owner).Count > 0)
        {
            // What the crown would get if it granted the province to a neighbouring lord.
            var nb = sim.Map.Provinces[p].Neighbors.Select(n => sim.HolderOf(n)).FirstOrDefault(l => l != null && l.Realm == ps.Owner);
            if (nb != null)
            {
                var owed = sim.OwedShare(nb);
                double lordGrip = sim.GripFromDays(Math.Max(0, ps.GripDays));
                cells.Add(Ui.Text("If granted", 13, Ui.Dim));
                cells.Add(Ui.Text($"about {Ui.F(output * sim.D.RentShare * lordGrip * owed * nb.Compliance, 2)} / month in dues", 13, Ui.Dim,
                    $"Granted to House {sim.HouseName(nb.House)} (a neighbour), the crown would get dues instead of rents and taxes: about " +
                    $"rent {Ui.Pct(sim.D.RentShare)} × the lord's grip × owed {Ui.Pct(owed)} × compliance {Ui.Pct(nb.Compliance)} of the output, " +
                    "and the lord's gratitude. The lord would raise its men here."));
            }
        }
        body.AddChild(ProvinceSections.Grid(2, cells.ToArray()));

        // Crown actions on the province.
        if (player < 0 || ps.Owner != player) return;
        if (lord == null)
        {
            var why = sim.CannotGrant(player, p, -1);
            var row = Ui.Row(6, Ui.Btn("Grant to a new house", () => main.Do(new GrantProvinceCmd(player, p, -1)),
                why ?? "Raise a new house to hold this province as its lordship. It will be grateful, take most of the rents and owe you dues.", why != null));
            var neighbour = sim.Map.Provinces[p].Neighbors.Select(n => sim.HolderOf(n)).Where(l => l != null && l.Realm == player).Distinct()
                .OrderByDescending(l => l!.Loyalty).FirstOrDefault();
            if (neighbour != null && why == null)
                row.AddChild(Ui.Btn($"to House {sim.HouseName(neighbour.House)}", () => main.Do(new GrantProvinceCmd(player, p, neighbour.Id)),
                    $"Grant to {sim.LordName(neighbour)} (loyalty {Ui.F(neighbour.Loyalty, 0)}): loyalty {Ui.Signed(sim.GrantGratitude(neighbour, p), 0)}."));
            body.AddChild(row);
        }
        else
        {
            var why = sim.CannotConfiscate(player, lord.Id, p);
            bool cause = sim.HasCause(lord);
            string tip = cause
                ? $"House {sim.HouseName(lord.House)} withholds its dues (pays {Ui.Pct(lord.Compliance)}): you have cause. The other lords will mind little ({Ui.Signed(sim.RR.ConfiscateWithCause, 0)})."
                : $"Without cause: every lord of the realm will resent it ({Ui.Signed(sim.RR.ConfiscateWithoutCause, 0)} loyalty), House {sim.HouseName(lord.House)} most of all.";
            if (sim.HoldingsOf(lord.Id).Count == 1 && sim.WouldResist(lord)) tip += "\nIt would rather rise in revolt than give up its last land!";
            body.AddChild(Ui.Btn("Confiscate this province", () => main.Do(new ConfiscateCmd(player, lord.Id, p)), why ?? tip, why != null));
        }
    }
}
