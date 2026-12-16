using Godot;
using Sim;
using Sim.Data;
using Sim.State;

namespace Game;

/// <summary>Modal dialogs: peace negotiation, AI offers, war confirmation, pause menu, save/load, mods, game over.</summary>
public static class Dialogs
{
    static PanelContainer Frame(int width, params Control[] content)
    {
        var p = new PanelContainer { CustomMinimumSize = new Vector2(width, 0) };
        p.AddChild(Ui.Column(8, content));
        return p;
    }

    static Hud Hud => Main.I.Hud;

    public static void ConfirmWar(int target)
    {
        var sim = Main.I.Sim;
        var c = sim.C(target);
        Hud.OpenModal(Frame(420,
            Ui.Header($"Declare war on {c.Name}?"),
            Ui.Text($"They have {Ui.K(sim.ArmiesOf(target).Sum(a => a.Men))} men under arms and {Ui.K(c.Manpower)} manpower in reserve. " +
                    $"After peace there is a {sim.D.TruceYears}-year truce.", 14, null, width: 400),
            Ui.Row(8, Ui.Spacer(),
                Ui.Btn("Declare war", () => { Hud.CloseModal(); Main.I.Do(new DeclareWarCmd(Main.I.Player, target)); }),
                Ui.Btn("Cancel", Hud.CloseModal))));
    }

    // ------------------------------------------------------------------ peace

    public static void OpenPeace(int warId)
    {
        var main = Main.I;
        var sim = main.Sim;
        var war = sim.FindWar(warId);
        if (war == null) return;
        int player = main.Player;
        int enemy = Simulation.Enemy(war, player);
        bool demand = sim.WarScore(war, player) >= 0;
        var selected = new HashSet<int>();
        double gold = 0;

        var list = Ui.Column(2);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(460, 260), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(list);
        var goldBox = new SpinBox { MinValue = 0, Step = 1, CustomMinimumSize = new Vector2(120, 0) };
        var costLabel = Ui.Text("", 14);
        var verdict = Ui.Text("", 14, null, null, 460);
        var wsBreak = new Breakdown();
        double ws = sim.WarScore(war, player, wsBreak);
        var demandBtn = Ui.Btn("We demand", () => { }, "Ask them to give you provinces and gold.");
        var concedeBtn = Ui.Btn("We concede", () => { }, "Offer them your provinces and gold to end the war.");
        demandBtn.ToggleMode = concedeBtn.ToggleMode = true;

        int Beneficiary() => demand ? player : enemy;
        int Giver() => demand ? enemy : player;

        void Update()
        {
            var provs = selected.ToList();
            var cost = sim.PeaceCost(war, Beneficiary(), provs, gold);
            bool ok = sim.EvaluatePeace(enemy, war, Beneficiary(), provs, gold, out var reason);
            costLabel.Text = $"Total cost: {Ui.F(cost, 1)}% of war score";
            verdict.Text = (ok ? "They will accept. " : "They will refuse. ") + reason;
            verdict.AddThemeColorOverride("font_color", ok ? Ui.Good : Ui.Bad);
            main.Map.SetHighlight(selected);
        }

        void Rebuild()
        {
            selected.Clear();
            gold = 0;
            demandBtn.SetPressedNoSignal(demand);
            concedeBtn.SetPressedNoSignal(!demand);
            Ui.Clear(list);
            int giver = Giver();
            goldBox.MaxValue = Math.Max(0, Math.Floor(sim.C(giver).Treasury));
            goldBox.SetValueNoSignal(0);
            var provinces = sim.ProvincesOf(giver)
                .OrderByDescending(p => sim.State.Provinces[p].Controller == Beneficiary())
                .ThenByDescending(sim.ProvinceValue).ToList();
            foreach (int p in provinces)
            {
                double single = sim.PeaceCost(war, Beneficiary(), new[] { p }, 0);
                bool occupied = sim.State.Provinces[p].Controller == Beneficiary();
                var cb = new CheckBox { Text = $"{sim.ProvinceName(p)}  {Ui.F(single, 1)}%{(occupied ? "  (occupied)" : "")}", FocusMode = Control.FocusModeEnum.None };
                if (sim.C(giver).Capital == p) cb.Text += "  capital";
                int province = p;
                cb.Toggled += on => { if (on) selected.Add(province); else selected.Remove(province); Update(); };
                list.AddChild(cb);
            }
            Update();
        }

        demandBtn.Pressed += () => { demand = true; Rebuild(); };
        concedeBtn.Pressed += () => { demand = false; Rebuild(); };
        goldBox.ValueChanged += v => { gold = v; Update(); };

        void Send(bool white)
        {
            var provs = white ? Array.Empty<int>() : selected.ToArray();
            double g = white ? 0 : gold;
            int ben = white ? player : Beneficiary();
            Hud.CloseModal();
            var r = main.Do(new OfferPeaceCmd(player, war.Id, ben, provs, g));
            if (r.Ok) Hud.Toast(r.Text);
        }

        Hud.OpenModal(Frame(500,
            Ui.Row(8, Ui.Header($"Peace with {sim.CountryName(enemy)}"), Ui.Spacer(),
                Ui.Text($"War score {Ui.Signed(ws, 0)}%", 15, ws >= 0 ? Ui.Good : Ui.Bad, wsBreak.Format("War score", ws, 0, "%"))),
            Ui.Row(6, demandBtn, concedeBtn),
            Ui.Text("Provinces to hand over (occupied land is cheaper):", 13, Ui.Dim),
            scroll,
            Ui.Row(8, Ui.Text("Gold:"), goldBox, Ui.Spacer(), costLabel),
            verdict,
            Ui.Row(8, Ui.Btn("White peace", () => Send(true), "End the war with no changes."), Ui.Spacer(),
                Ui.Btn("Send offer", () => Send(false)), Ui.Btn("Cancel", Hud.CloseModal))));
        Rebuild();
    }

    /// <summary>An AI country proposes peace to the player.</summary>
    public static void OpenOffer(PeaceOffer o)
    {
        var main = Main.I;
        var sim = main.Sim;
        var war = sim.FindWar(o.WarId);
        if (war == null) return;
        int player = main.Player;
        bool weGain = o.Beneficiary == player;
        string what;
        if (o.Provinces.Count == 0 && o.Gold <= 0) what = "a white peace: the war ends and nothing changes hands.";
        else
        {
            var parts = new List<string>();
            if (o.Provinces.Count > 0) parts.Add(string.Join(", ", o.Provinces.Select(sim.ProvinceName)));
            if (o.Gold > 0) parts.Add($"{Ui.F(o.Gold, 0)} gold");
            what = (weGain ? "they give us " : "we give them ") + string.Join(" and ", parts) + ".";
        }
        double ws = sim.WarScore(war, player);
        main.Map.SetHighlight(o.Provinces);
        Hud.OpenModal(Frame(460,
            Ui.Header($"{sim.CountryName(o.From)} proposes peace"),
            Ui.Text($"Terms: {what}", 14, weGain ? Ui.Good : Ui.Bad, width: 440),
            Ui.Text($"Current war score: {Ui.Signed(ws, 0)}% in our favour.", 13, Ui.Dim),
            Ui.Row(8, Ui.Spacer(),
                Ui.Btn("Accept", () => { Hud.CloseModal(); main.Do(new RespondPeaceCmd(player, o.Id, true)); }),
                Ui.Btn("Refuse", () => { Hud.CloseModal(); main.Do(new RespondPeaceCmd(player, o.Id, false)); }))));
    }

    // ------------------------------------------------------------------ menus

    public static void OpenPauseMenu()
    {
        var main = Main.I;
        if (main.InMenu) return;
        Hud.OpenModal(Frame(300,
            Ui.Header("Game menu"),
            Ui.Btn("Resume", Hud.CloseModal),
            Ui.Btn("Save game", () =>
            {
                var path = main.SaveGame();
                Hud.CloseModal();
                Hud.Toast($"Saved to {System.IO.Path.GetFileName(path)}");
            }),
            Ui.Btn("Load game", OpenLoad),
            Ui.Btn("Quit to main menu", () => { Hud.CloseAllModals(); main.StartNewGame(); }),
            Ui.Btn("Quit to desktop", () => main.GetTree().Quit())));
    }

    public static void OpenLoad()
    {
        var main = Main.I;
        var col = Ui.Column(4);
        var files = Directory.Exists(Paths.SavesDir)
            ? new DirectoryInfo(Paths.SavesDir).GetFiles("*.json").OrderByDescending(f => f.LastWriteTimeUtc).Take(30).ToList()
            : new List<FileInfo>();
        if (files.Count == 0) col.AddChild(Ui.Text("No saved games yet.", 14, Ui.Dim));
        foreach (var f in files)
        {
            string label;
            try
            {
                var h = Sim.SaveGame.ReadHeader(f.FullName);
                label = $"{h.Player}, {h.Date}" + (h.Mods.Count > 0 ? $"  [mods: {string.Join(", ", h.Mods)}]" : "");
            }
            catch (Exception) { label = "(unreadable)"; }
            string path = f.FullName;
            col.AddChild(Ui.Btn($"{System.IO.Path.GetFileNameWithoutExtension(f.Name)}  -  {label}", () => { Hud.CloseAllModals(); main.LoadGame(path); }));
        }
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(560, Math.Min(400, 40 + files.Count * 34)), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(col);
        Hud.OpenModal(Frame(600, Ui.Header("Load game"), scroll, Ui.Row(8, Ui.Spacer(), Ui.Btn("Cancel", Hud.CloseModal))));
    }

    public static void OpenMods()
    {
        var main = Main.I;
        var chosen = new HashSet<string>(main.EnabledMods);
        var col = Ui.Column(6);
        if (main.AvailableMods.Count == 0) col.AddChild(Ui.Text($"No mods found in {Paths.ModsDir}", 14, Ui.Dim, width: 460));
        foreach (var m in main.AvailableMods)
        {
            var cb = new CheckBox { Text = $"{m.Name} {m.Version}", ButtonPressed = chosen.Contains(m.Id), FocusMode = Control.FocusModeEnum.None };
            string id = m.Id;
            cb.Toggled += on => { if (on) chosen.Add(id); else chosen.Remove(id); };
            col.AddChild(cb);
            if (m.Description.Length > 0) col.AddChild(Ui.Text("    " + m.Description, 12, Ui.Dim, width: 460));
        }
        Hud.OpenModal(Frame(500,
            Ui.Header("Mods"),
            Ui.Text("Mods are folders in mods/ that add or replace files from data/. Enabled mods load in name order.", 13, Ui.Dim, width: 480),
            col,
            Ui.Row(8, Ui.Spacer(),
                Ui.Btn("Apply and reload", () =>
                {
                    Hud.CloseAllModals();
                    main.SetMods(main.AvailableMods.Where(m => chosen.Contains(m.Id)).Select(m => m.Id).ToList());
                }),
                Ui.Btn("Cancel", Hud.CloseModal))));
    }

    public static void OpenGameOver()
    {
        var main = Main.I;
        Hud.OpenModal(Frame(420,
            Ui.Header("Your country has fallen"),
            Ui.Text("Every province has been lost. You can keep watching the world or start again.", 14, null, width: 400),
            Ui.Row(8, Ui.Spacer(),
                Ui.Btn("Keep watching", () => { Hud.CloseModal(); main.Observe(); }),
                Ui.Btn("Main menu", () => { Hud.CloseAllModals(); main.StartNewGame(); }))));
    }

    public static void OpenError(string title, string text)
    {
        var label = Ui.Text(text, 13, null, width: 720);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(740, 400) };
        scroll.AddChild(label);
        Hud.OpenModal(Frame(760, Ui.Header(title), scroll, Ui.Row(8, Ui.Spacer(), Ui.Btn("Close", Hud.CloseModal))));
    }
}

/// <summary>Start screen: pick a country on the map, observe, load, or manage mods.</summary>
public partial class MainMenuPanel : PanelContainer
{
    VBoxContainer body = null!;
    int shown = -2;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(600, 0);
        body = Ui.Column(6);
        AddChild(body);
    }

    public override void _Process(double delta)
    {
        if (Visible) Position = new Vector2(Mathf.Round((GetViewportRect().Size.X - Size.X) / 2), 14);
    }

    public void Refresh()
    {
        if (!Visible) return;
        int c = Main.I.MenuCountry;
        if (c == shown && body.GetChildCount() > 0) return;
        shown = c;
        Build(c);
    }

    void Build(int country)
    {
        Ui.Clear(body);
        var main = Main.I;
        var sim = main.Sim;
        var title = Ui.Text("PROJECT 1337", 30, Ui.Gold);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        body.AddChild(title);
        var sub = Ui.Text($"A fictional world, {sim.Date}. {sim.State.Countries.Count} countries, {sim.Map.Count} provinces." +
                          (main.EnabledMods.Count > 0 ? $"  Mods: {string.Join(", ", main.EnabledMods)}" : ""), 13, Ui.Dim);
        sub.HorizontalAlignment = HorizontalAlignment.Center;
        body.AddChild(sub);
        body.AddChild(new HSeparator());
        if (country < 0)
        {
            var hint = Ui.Text("Click a country on the map to choose it.  Scroll to zoom, drag or WASD to move.", 14);
            hint.HorizontalAlignment = HorizontalAlignment.Center;
            body.AddChild(hint);
        }
        else
        {
            var c = sim.C(country);
            var armies = sim.ArmiesOf(country).ToList();
            body.AddChild(Ui.Row(8, Ui.Spacer(), Ui.Swatch(Ui.Rgb(c.Color), 20), Ui.Text(c.Name, 22, Ui.Gold), Ui.Spacer()));
            var stats = Ui.Text($"{sim.ProvincesOf(country).Count} provinces · {Ui.F(sim.CountryPopulation(country) / 1000, 2)}M people · " +
                                $"income {Ui.F(c.LastIncome, 1)}/month · {armies.Sum(a => a.Regiments)} regiments · " +
                                $"{sim.Data.Cultures[c.PrimaryCulture].Name}, {sim.Data.Religions[c.Religion].Name}", 13);
            stats.HorizontalAlignment = HorizontalAlignment.Center;
            body.AddChild(stats);
            var neighbors = sim.NeighborCountries(country);
            var nb = Ui.Text($"Neighbours: {string.Join(", ", neighbors.Take(8).Select(sim.CountryName))}{(neighbors.Count > 8 ? ", ..." : "")}", 12, Ui.Dim);
            nb.HorizontalAlignment = HorizontalAlignment.Center;
            body.AddChild(nb);
        }
        var play = Ui.Btn(country >= 0 ? $"Play as {sim.C(country).Name}" : "Play", () => main.PlayAs(country), null, country < 0);
        body.AddChild(Ui.Row(8, Ui.Spacer(),
            play,
            Ui.Btn("Observe", main.Observe, "Let the AI play every country."),
            Ui.Btn("Load game", Dialogs.OpenLoad),
            Ui.Btn("Mods", Dialogs.OpenMods),
            Ui.Btn("Quit", () => main.GetTree().Quit()),
            Ui.Spacer()));
        ResetSize();
    }
}
