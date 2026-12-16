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

    [UiModule]
    static void Register(UiRegistry r)
    {
        r.Panel(new PanelSpec { Id = "pause", Title = "Game menu", Dock = Dock.Modal, Order = 130, Open = _ => OpenPauseMenu() });
        r.Panel(new PanelSpec { Id = "load", Title = "Load game", Dock = Dock.Modal, Order = 131, Open = _ => OpenLoad() });
        r.Panel(new PanelSpec { Id = "mods", Title = "Mods", Dock = Dock.Modal, Order = 132, Open = _ => OpenMods() });
    }

    // War and peace live in WarDialogs; these names are kept for existing callers.
    public static void ConfirmWar(int target) => WarDialogs.DeclareWar(target);
    public static void OpenPeace(int warId) => WarDialogs.Peace(warId);
    /// <summary>A peace offer to the player is the realm's business: its page opens from the inbox (BusinessUi pauses by its rules), not a modal.</summary>
    public static void OpenOffer(PeaceOffer o)
    {
        if (!BusinessUi.ShowsOffer(o)) WarDialogs.Offer(o);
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
