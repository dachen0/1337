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
                main.WorldOfSave(f.FullName, h, out _, out string worldName);
                label = $"{h.Player}, {h.Date}  [{worldName}]" + (h.Mods.Count > 0 ? $"  [mods: {string.Join(", ", h.Mods)}]" : "  [no mods]");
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
