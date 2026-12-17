using System.Text;
using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// The realm (docs/design/realm.md): the crown's domain and grip, and the lords with their loyalty, dues, men and
/// privileges. For the player's own realm, the crown's commands: grant or revoke privileges, gifts, confiscation.
/// The Realm tab of the country panel (CountryPanel.cs); opened from the top bar (R), a holder in the province
/// panel, or "-- --dialog=realm".
/// </summary>
public static class RealmPanel
{
    /// <summary>The lord whose details are open (its holdings lit on the map), or -1.</summary>
    public static int Selected = -1;

    [UiModule]
    static void Register(UiRegistry r)
    {
        // The top-bar button and key open the country panel on this tab.
        r.Panel(new PanelSpec
        {
            Id = "realm", Title = "Realm", Dock = Dock.Right, Order = 35,
            // "--panel=realm[:<tag or id>[:<lord id>]]": a realm, the player's by default, with a lord's details open.
            Open = arg =>
            {
                var parts = arg.Split(':');
                Open(UiArgs.Country(parts[0]), parts.Length > 1 && int.TryParse(parts[1], out int lord) ? lord : -1);
            },
            Toggle = () => { if (Main.I.Player >= 0) CountryPanel.I.Open(Main.I.Player, Tabs.Realm, toggle: true); },
            Key = Key.R, Button = TopBarSlot.Left, ButtonText = "Realm",
            Tip = "Your lords: their loyalty, dues and men, and the crown's commands (R).",
            ButtonLabel = (sim, pc) =>
            {
                var lords = sim.LordsOf(pc);
                int restive = lords.Count(id => sim.State.Realm.Lords[id].Loyalty < 0);
                return restive > 0 ? $"Realm ({restive} restive)" : "Realm";
            },
            ButtonTip = (sim, pc) =>
            {
                var lords = sim.LordsOf(pc);
                int restive = lords.Count(id => sim.State.Realm.Lords[id].Loyalty < 0);
                return $"{CountrySections.Plural(lords.Count, "lord", "lords")}, {restive} of them restive (loyalty below 0): their loyalty, dues and men, and the crown's commands (R).";
            },
        });
        r.Section(new SectionSpec
        {
            Id = "realm", Host = SectionHost.Country, Tab = Tabs.Realm, Order = 100,
            Visible = x => x.Sim.C(x.Id).Alive,
            Signature = x => HashCode.Combine(x.Sim.RealmVersion, Selected, x.Sim.State.Day / 30, x.Player),
            Build = (body, x) => Build(body, x.Sim, x.Id),
        });
    }

    /// <summary>Shows a country's realm, with one lord's details open (or none: -1).</summary>
    public static void Open(int countryId, int lordId = -1)
    {
        if (countryId < 0) return;
        CountryPanel.I.Open(countryId, Tabs.Realm);
        Selected = lordId;
        Highlight();
        CountryPanel.I.ForceRefresh();
    }

    static void Select(int lordId)
    {
        Selected = Selected == lordId ? -1 : lordId;
        Highlight();
        CountryPanel.I.ForceRefresh();
    }

    static void Highlight()
    {
        var sim = Main.I.Sim;
        Main.I.Map.SetHighlight(Selected >= 0 ? sim.HoldingsOf(Selected).ToArray() : Array.Empty<int>());
    }

    static void Build(VBoxContainer body, Simulation sim, int country)
    {
        var main = Main.I;
        var c = sim.C(country);
        var rt = sim.RealmType(country);
        var cr = sim.RealmOf(country);
        bool mine = main.Player == country;
        var lords = sim.LordsOf(country).Select(id => sim.State.Realm.Lords[id]).OrderByDescending(l => sim.LordStrength(l.Id)).ToList();

        body.AddChild(Ui.Text($"{rt.Name}: {rt.Description}", 13, Ui.Dim, width: 480));

        // The crown's side.
        double crownIncome = 0, dues = 0;
        foreach (int p in sim.ProvincesOf(country))
        {
            var split = sim.Split(p);
            double v = sim.ProvinceOutput(p) * split.Crown;
            if (sim.State.Provinces[p].Holder >= 0) dues += v; else crownIncome += v;
        }
        double crownStrength = sim.CrownStrength(country), lordStrength = lords.Sum(l => sim.LordStrength(l.Id));
        string consent = !rt.WarTaxConsent ? "The crown raises the war rate of dues without asking."
            : $"The lords must consent to the war rate of dues (owed {Ui.Pct(rt.WarOwedShare)} instead of {Ui.Pct(rt.OwedShare)}); " +
              $"they agree while their mean loyalty, weighted by their people, is at least {Ui.F(sim.RR.ConsentLoyalty, 0)} (now {Ui.F(sim.ConsentScore(country), 0)}).";
        body.AddChild(Grid(2,
            Ui.Text("Crown domain"), Ui.Text($"{Ui.Pct(sim.DomainShare(country))} of the people, {sim.ProvincesOf(country).Count(p => sim.State.Provinces[p].Holder < 0)} provinces", 0, null,
                "Land the crown holds itself, run by its own officers from its seats (the capital and royal castles)."),
            Ui.Text("From the domain"), Ui.Text($"{Ui.F(crownIncome, 1)} / month", 0, null, "Rents and taxes from the crown's own land, as far as its grip reaches."),
            Ui.Text("Lords' dues"), Ui.Text($"{Ui.F(dues, 1)} / month", 0, null,
                $"What the lords pay of what they owe: {Ui.Pct(rt.OwedShare)} of their take in peace" + (cr.WarRate ? $", {Ui.Pct(rt.WarOwedShare)} now (war rate)." : ".")),
            Ui.Text("War rate"), sim.AssemblyOf(country) is { } asm // assemblies (AssemblyUi.cs): grants replace the war rate
                ? Ui.Text($"Grants of the {sim.KindOf(asm).Name}", 0, null, "War taxes are granted by the assembly (G); the lords owe the peace rate.")
                : Ui.Text(cr.WarRate ? "Collected" : "Not collected", 0, cr.WarRate ? Ui.Good : null, consent),
            Ui.Text("Crown's levy"), Ui.Text($"{Ui.K(cr.Levy)} men", 0, null, "Men of the domain times the crown's grip there: what the crown can raise itself."),
            Ui.Text("Strength"), Ui.Text($"crown {Ui.K(crownStrength)} · lords {Ui.K(lordStrength)}", 0, null,
                "The crown's armies and levy against the lords' retinues and levies. Lords weigh it before defying the crown, and it makes them more loyal.")));
        if (cr.RebelFrom >= 0)
            body.AddChild(Ui.Text($"Born of a rising against {sim.CountryName(cr.RebelFrom)}.", 13, Ui.Dim));

        // The lords.
        body.AddChild(new HSeparator());
        body.AddChild(Ui.Header($"Lords ({lords.Count})"));
        if (lords.Count == 0) body.AddChild(Ui.Text("No lords: the crown holds all its land.", 13, Ui.Dim));
        var cells = new List<Control> { Ui.Text("House", 12, Ui.Dim), Ui.Text("Lands", 12, Ui.Dim), Ui.Text("Loyalty", 12, Ui.Dim), Ui.Text("Dues", 12, Ui.Dim), Ui.Text("Men", 12, Ui.Dim) };
        foreach (var l in lords)
        {
            int id = l.Id;
            var lb = new Breakdown();
            double loyalty = sim.Loyalty(l, lb);
            var head = sim.LordHead(l);
            var btn = Ui.Btn(sim.HouseName(l.House), () => Select(id),
                $"{sim.LordName(l)}" + (head != null ? $"\nHead: {sim.NameOf(head)}, {sim.AgeOf(head)}" : "") + "\nClick for details and actions.");
            btn.ToggleMode = true;
            btn.SetPressedNoSignal(Selected == id);
            btn.Alignment = HorizontalAlignment.Left;
            btn.CustomMinimumSize = new Vector2(130, 0);
            cells.Add(btn);
            cells.Add(Ui.Text($"{sim.HoldingsOf(id).Count}", 13, null, string.Join(", ", sim.HoldingsOf(id).Select(sim.ProvinceName))));
            cells.Add(Ui.Text(Ui.F(loyalty, 0), 13, LoyaltyColor(sim, loyalty), lb.Format("Loyalty", loyalty, 0)));
            var cb = new Breakdown();
            double target = sim.TargetCompliance(l, loyalty, cb);
            cells.Add(Ui.Text(Ui.Pct(l.Compliance), 13, Ui.Gradient(l.Compliance),
                $"Pays {Ui.Pct(l.Compliance)} of the dues it owes ({Ui.F(sim.LordDues(id), 2)} gold a month), moving towards {Ui.Pct(target)}.\n" +
                cb.Format("Target", target).Split('\n', 2)[^1]));
            cells.Add(Ui.Text(Ui.K(sim.LordStrength(id)), 13, null,
                $"Retinue {Ui.K(l.Retinue)} men; levy {Ui.K(l.Levy)} men (manpower × grip), of whom about {Ui.Pct(sim.RR.LevyTurnout)} would turn out."));
        }
        if (lords.Count > 0) body.AddChild(Grid(5, cells.ToArray()));

        var sel = lords.FirstOrDefault(l => l.Id == Selected);
        if (sel != null) BuildLord(body, sim, sel, mine);
    }

    static void BuildLord(VBoxContainer body, Simulation sim, Lord l, bool mine)
    {
        var main = Main.I;
        int player = main.Player;
        body.AddChild(new HSeparator());
        var head = sim.LordHead(l);
        var title = Ui.Row(6, Ui.Header(sim.LordName(l)), Ui.Spacer());
        if (head != null) title.AddChild(Ui.Btn($"{sim.NameOf(head)}, {sim.AgeOf(head)}", () => main.Hud.Characters.Show(head.Id), "The head of the house"));
        body.AddChild(title);

        var lb = new Breakdown();
        double loyalty = sim.Loyalty(l, lb);
        body.AddChild(Ui.Text(lb.Format("Loyalty", loyalty, 0), 13, null, width: 480));
        var wb = new Breakdown();
        var war = sim.WarsOf(l.Realm).FirstOrDefault();
        if (war != null)
        {
            int enemy = Simulation.Enemy(war, l.Realm);
            double backing = sim.WarBacking(l, enemy, wb);
            body.AddChild(Ui.Text($"Backing in the war with {sim.CountryName(enemy)}: {Ui.F(backing, 0)}", 13, backing >= 0 ? Ui.Good : Ui.Bad, wb.Format("War backing", backing, 0)));
        }
        var ob = new Breakdown();
        double owed = sim.OwedShare(l, ob);
        body.AddChild(Grid(2,
            Ui.Text("Income"), Ui.Text($"{Ui.F(l.LastIncome, 2)} / month", 0, null, "The lord's share of its lands' output after dues, at the last reckoning."),
            Ui.Text("Spends"), Ui.Text($"household {Ui.F(l.LastHousehold, 2)}, retinue {Ui.F(l.LastRetinue, 2)}, buildings {Ui.F(l.LastBuilding, 2)}"),
            Ui.Text("Treasury"), Ui.Text($"{Ui.F(l.Treasury, 0)} gold", 0, l.Treasury < 0 ? Ui.Bad : null, "The lord builds when it has a reserve, keeps a retinue and hoards the rest."),
            Ui.Text("Owes"), Ui.Text($"{Ui.Pct(owed)} of its take", 0, null, ob.Format("Owed share", owed, 3)),
            Ui.Text("Seat"), Ui.Text($"{sim.ProvinceName(l.Seat)}, {Ui.F(l.CapitalDays, 0)} days from the capital")));

        // Privileges.
        body.AddChild(Ui.Text("Privileges", 14, Ui.Gold));
        foreach (var pr in sim.Data.Privileges.All)
        {
            bool has = l.Privileges.Contains(pr.Id);
            string tip = $"{pr.Name}: {pr.Description}\nLoyalty {Ui.Signed(pr.Loyalty, 0)} while held.";
            var row = Ui.Row(6, Ui.Text(pr.Name, 13, has ? Ui.TextColor : Ui.Dim, tip), Ui.Spacer());
            if (mine)
            {
                string pid = pr.Id;
                if (has)
                {
                    var why = sim.CannotRevokePrivilege(player, l.Id, pid);
                    row.AddChild(Ui.Btn("Revoke", () => main.Do(new RevokePrivilegeCmd(player, l.Id, pid)),
                        why ?? $"Take it back: the lord remembers ({Ui.Signed(pr.Loyalty * sim.RR.PrivilegeRevokeMemory, 0)}, fading).", why != null));
                }
                else
                {
                    var why = sim.CannotGrantPrivilege(player, l.Id, pid);
                    row.AddChild(Ui.Btn("Grant", () => main.Do(new GrantPrivilegeCmd(player, l.Id, pid)),
                        why ?? "Grant it: loyalty while held, at a cost to the crown's grip, dues or castles.", why != null));
                }
            }
            else if (has) row.AddChild(Ui.Text("held", 13, Ui.Dim));
            body.AddChild(row);
        }

        if (!mine) return;
        body.AddChild(Ui.Text("The crown's hand", 14, Ui.Gold));
        double gift = Math.Max(10, Math.Round(Math.Max(0.5, l.LastIncome) * 6));
        var whyGift = sim.CannotGift(player, l.Id, gift);
        var whyConf = sim.CannotConfiscate(player, l.Id, -1);
        string confTip = sim.HasCause(l)
            ? $"It withholds its dues (pays {Ui.Pct(l.Compliance)}): you have cause, and the other lords will mind little."
            : $"Without cause every lord of the realm will resent it ({Ui.Signed(sim.RR.ConfiscateWithoutCause, 0)} loyalty).";
        if (sim.WouldResist(l)) confTip += "\nIt is strong enough to resist: it would rise in revolt!";
        body.AddChild(Ui.Row(6,
            Ui.Btn($"Gift {Ui.F(gift, 0)} gold", () => main.Do(new GiftGoldCmd(player, l.Id, gift)),
                whyGift ?? $"Six months of its income: loyalty {Ui.Signed(sim.GiftGratitude(l, gift), 0)}, fading over the years.", whyGift != null),
            Ui.Btn("Confiscate all", () => main.Do(new ConfiscateCmd(player, l.Id, -1)), whyConf ?? confTip, whyConf != null)));
    }

    static Color LoyaltyColor(Simulation sim, double v) =>
        v < sim.RR.RevoltLoyalty ? Ui.Bad : v < 0 ? new Color(0.93f, 0.72f, 0.40f) : v >= sim.RR.LoyalLoyalty ? Ui.Good : Ui.TextColor;

    static GridContainer Grid(int columns, params Control[] cells) => Widgets.Grid(columns, cells);
}
