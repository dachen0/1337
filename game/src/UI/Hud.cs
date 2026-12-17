using Godot;

namespace Game;

/// <summary>
/// Root of the in-game interface: the top bar, the registered panels (<see cref="UiRegistry.Panels"/>), the map-mode
/// bar and its pickers, the message log, the start menu, toasts and modals. Panels refresh at most a few times per
/// second. New panels register themselves in their own files (docs/agents/ui_guide.md); nothing here names them
/// except the three older panels other code reaches directly.
/// </summary>
public partial class Hud : Control
{
    TopBar top = null!;
    /// <summary>The alerts under the top bar (AlertStrip.cs).</summary>
    public AlertStrip Alerts = null!;
    public ProvincePanel Province = null!;
    public CharacterPanel Characters = null!;
    public CountryPanel Country = null!;
    /// <summary>The old name of the diplomacy panel, now the country panel's Diplomacy tab: <c>Hud.Diplomacy.Show(c)</c> still works.</summary>
    public CountryPanel Diplomacy => Country;
    /// <summary>Places the left and right docks' panels; Esc closes the newest (Docks.cs).</summary>
    public readonly Docks Docks = new();
    MapModeBar modes = null!;
    public MapModeBar Modes => modes;
    MessageLog log = null!;
    MapLegend legend = null!;
    MainMenuPanel menu = null!;
    PanelContainer toastBox = null!;
    Label toastLabel = null!;
    double toastTime;
    readonly List<Control> modals = new();
    readonly List<IHudPanel> refreshed = new();
    /// <summary>Automation flags of registered panels (and --panel=id:arg) still to open once the game runs.</summary>
    readonly List<(PanelSpec Spec, string Arg)> pendingOpen = new();
    double refreshTimer;
    bool dirty = true;

    public bool HasModal => modals.Count > 0;
    public MainMenuPanel Menu => menu;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Theme = Ui.BuildTheme();

        top = new TopBar();
        AddChild(top);
        Alerts = new AlertStrip();
        AddChild(Alerts);
        foreach (var spec in UiRegistry.I.Panels)
        {
            if (spec.Create == null) continue;
            var node = spec.Create();
            spec.Node = node;
            AddChild(node);
            if (node is IHudPanel h) refreshed.Add(h);
        }
        Province = (ProvincePanel)UiRegistry.I.FindPanel("province")!.Node!;
        Characters = (CharacterPanel)UiRegistry.I.FindPanel("characters")!.Node!;
        Country = (CountryPanel)UiRegistry.I.FindPanel("country")!.Node!;
        modes = new MapModeBar();
        AddChild(modes);
        log = new MessageLog();
        AddChild(log);
        legend = new MapLegend();
        AddChild(legend);
        foreach (var m in UiRegistry.I.MapModes)
            if (m.Picker != null) AddChild(m.Picker()); // e.g. the trade good (TradeUi.cs)
        menu = new MainMenuPanel();
        AddChild(menu);

        toastLabel = Ui.Text("", 15);
        toastBox = new PanelContainer { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        toastBox.AddChild(toastLabel);
        AddChild(toastBox);

        // Automation: "--<flag>[=value]" of a panel, and "--panel=<id>[:arg]" for any panel.
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            var s = a.TrimStart('-');
            int eq = s.IndexOf('=');
            string key = eq > 0 ? s[..eq] : s, value = eq > 0 ? s[(eq + 1)..] : "";
            if (key == "panel")
            {
                int colon = value.IndexOf(':');
                var spec = UiRegistry.I.FindPanel(colon < 0 ? value : value[..colon]);
                if (spec != null) pendingOpen.Add((spec, colon < 0 ? "" : value[(colon + 1)..]));
                else GD.PushWarning($"--panel: no panel '{value}'");
                continue;
            }
            foreach (var spec in UiRegistry.I.Panels)
                if (spec.Flag == key) pendingOpen.Add((spec, value));
        }
    }

    public void MarkDirty() => dirty = true;

    public void ShowMode(bool inMenu)
    {
        menu.Visible = inMenu;
        Main.I.Camera.LeftInset = inMenu ? MainMenuPanel.Width + 16 : 0;
        top.Visible = !inMenu;
        log.Visible = !inMenu;
        if (inMenu) legend.Visible = false;
        MarkDirty();
    }

    public override void _Process(double delta)
    {
        BusinessUi.RunDemoOnce(); // --business-demo without --business
        BusinessUi.Watch();        // the pause rules for business and alerts, every frame
        if (pendingOpen.Count > 0 && Main.I.Sim != null && !Main.I.InMenu)
        {
            foreach (var (spec, arg) in pendingOpen) spec.Open?.Invoke(arg);
            pendingOpen.Clear();
        }
        if (Main.I.Sim != null && !Main.I.InMenu)
        {
            // The alerts sit under the top bar; the docks start below both.
            float below = top.Size.Y + 4;
            if (Alerts.Position != new Vector2(8, below)) Alerts.Position = new Vector2(8, below);
            Docks.Top = Alerts.Visible ? below + Alerts.Size.Y + 6 : top.Size.Y + 14;
            // The legend sits above the news (room kept for its five lines); the left dock ends above both.
            var view = GetViewportRect().Size;
            float logTop = view.Y - 8 - Math.Max(log.Size.Y, 118);
            if (legend.Visible)
            {
                var at = new Vector2(8, logTop - legend.Size.Y - 6);
                if (legend.Position != at) legend.Position = at;
            }
            float bottomLeft = view.Y - (legend.Visible ? legend.Position.Y : logTop) + 8;
            if (Math.Abs(bottomLeft - Docks.BottomLeft) > 0.5f)
            {
                Docks.BottomLeft = bottomLeft;
                Province.Fit();
            }
            Docks.Update(view);
        }
        refreshTimer -= delta;
        if (dirty && refreshTimer <= 0)
        {
            dirty = false;
            refreshTimer = 0.15;
            if (Main.I.Sim == null) return;
            long perf = Perf.Start();
            top.Refresh();
            Alerts.Refresh();
            foreach (var p in refreshed) p.Refresh();
            log.Refresh();
            legend.Refresh();
            menu.Refresh();
            modes.Refresh();
            Perf.End("hud.refresh", perf);
        }
        if (toastBox.Visible)
        {
            toastTime -= delta;
            if (Math.Abs(toastBox.Position.Y - (Docks.Top + 2)) > 0.5f) toastBox.Position = new Vector2(toastBox.Position.X, Docks.Top + 2); // below the strip
            toastBox.Modulate = new Color(1, 1, 1, (float)Math.Clamp(toastTime, 0, 1));
            if (toastTime <= 0) toastBox.Visible = false;
        }
    }

    /// <summary>A key of a registered panel (C, L, ...): toggles it. False if no panel has that key.</summary>
    public bool HandlePanelKey(Key k)
    {
        if (k == Key.None) return false;
        var spec = UiRegistry.I.Panels.FirstOrDefault(p => p.Key == k);
        if (spec == null) return false;
        spec.DoToggle();
        MarkDirty();
        return true;
    }

    /// <summary>Esc: closes the newest docked panel, else every other open panel that Esc closes. False if none was open.</summary>
    public bool CloseEscPanels()
    {
        bool any = Docks.CloseNewest();
        if (!any)
            foreach (var p in UiRegistry.I.Panels)
            {
                if (p.Dock is Dock.Left or Dock.Right || !p.EscCloses || p.Close == null || p.IsOpen?.Invoke() != true) continue;
                p.Close();
                any = true;
            }
        if (any) MarkDirty();
        return any;
    }

    public void Toast(string text, bool bad = false)
    {
        toastLabel.Text = text;
        toastLabel.AddThemeColorOverride("font_color", bad ? Ui.Bad : Ui.TextColor);
        toastBox.Visible = true;
        toastTime = 3.5;
        toastBox.ResetSize();
        toastBox.Position = new Vector2((GetViewportRect().Size.X - toastBox.Size.X) / 2, Docks.Top + 2);
    }

    /// <summary>Shows content centred over a dimmed screen. The game pauses while any modal is open.</summary>
    public void OpenModal(Control content)
    {
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        center.MouseFilter = MouseFilterEnum.Ignore;
        center.AddChild(content);
        dim.AddChild(center);
        AddChild(dim);
        modals.Add(dim);
        Main.I.ModalCount = modals.Count;
    }

    public void CloseModal()
    {
        if (modals.Count == 0) return;
        var m = modals[^1];
        modals.RemoveAt(modals.Count - 1);
        m.QueueFree();
        Main.I.ModalCount = modals.Count;
        Main.I.Map.SetHighlight(Array.Empty<int>());
        MarkDirty();
    }

    public void CloseAllModals()
    {
        while (modals.Count > 0) CloseModal();
    }
}
