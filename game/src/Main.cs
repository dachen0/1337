using System.Globalization;
using Godot;
using Sim;
using Sim.Data;
using Sim.State;

namespace Game;

/// <summary>
/// Owns the simulation and connects it to the map, the interface and input.
/// The simulation is advanced here, on the main thread, between frames.
/// </summary>
public partial class Main : Node
{
    public static Main I { get; private set; } = null!;

    public GameData Data = null!;

    /// <summary>
    /// The running simulation. At top speed it advances on a worker thread while the frame renders
    /// (see "pipelining" below); reading it through this property first waits for that work to stop,
    /// so the rest of the game can treat it as single-threaded.
    /// </summary>
    public Simulation Sim
    {
        get { JoinWorker(); return sim; }
        private set { JoinWorker(); sim = value; }
    }
    Simulation sim = null!;
    public MapView Map = null!;
    public MapCamera Camera = null!;
    public MapOverlay Overlay = null!;
    public Hud Hud = null!;
    public DebugConsole DevConsole = null!;

    public List<ModInfo> AvailableMods = new();
    public List<string> EnabledMods = new();

    public bool InMenu = true;
    public int MenuCountry = -1;
    public int Player => InMenu ? -1 : Sim.State.PlayerCountry;
    public int SelectedProvince = -1;
    public int SelectedArmy = -1;
    /// <summary>The fleet shown in the fleet panel (the sea), or -1.</summary>
    public int SelectedFleet = -1;
    public int HoverProvince = -1;
    public int ModalCount;

    public bool Paused = true;
    public int Speed = 2;
    static readonly double[] SecondsPerDay = { 0.8, 0.4, 0.18, 0.07, 0 };
    double dayTimer;

    readonly Dictionary<string, string> args = new();
    readonly HashSet<int> shownOffers = new();
    int toastSerial;
    bool gameOverShown;

    // Mouse dragging.
    Vector2 pressPos;
    bool leftDown, dragging;

    /// <summary>The world being played (--world), or null for the default fictional world.</summary>
    public WorldInfo? World;

    // Automated runs (screenshots for testing).
    int autoFrames = -1;
    string? screenshotPath;

    /// <summary>Country the map's diplomacy mode is drawn for.</summary>
    public int FocusCountry =>
        Player >= 0 ? Player
        : InMenu ? MenuCountry
        : SelectedProvince >= 0 ? Sim.State.Provinces[SelectedProvince].Owner
        : -1;

    public override void _Ready()
    {
        I = this;
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            var s = a.TrimStart('-');
            int eq = s.IndexOf('=');
            if (eq > 0) args[s[..eq]] = s[(eq + 1)..];
            else args[s] = "";
        }
        Paths.Init(args);
        ProcessPriority = -1000; // before every other node, so the simulation worker is joined first
        RenderingServer.FramePreDraw += OnFramePreDraw;
        DisplayServer.WindowSetTitle("Project 1337");
        // Automated screenshot runs must not take keyboard focus from whatever the user is doing, nor react to the
        // user's keyboard and mouse: the window exists (and may have focus) while the data loads, so keys typed then
        // arrive in the first frame, and it gets clicks under the pointer. A stray Space or a click on Pause would
        // stop time before the first day. Scripted clicks (--clicks) re-enable input while they are sent.
        if (args.ContainsKey("screenshot"))
        {
            DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.NoFocus, true);
            GetViewport().GuiDisableInput = true;
        }
        Engine.MaxFps = 144;

        Map = new MapView();
        AddChild(Map);
        Camera = new MapCamera();
        AddChild(Camera);
        Camera.MakeCurrent();
        var overlayLayer = new CanvasLayer { Layer = 1 };
        AddChild(overlayLayer);
        Overlay = new MapOverlay();
        overlayLayer.AddChild(Overlay);
        var uiLayer = new CanvasLayer { Layer = 2 };
        AddChild(uiLayer);
        Hud = new Hud();
        uiLayer.AddChild(Hud);
        DevConsole = new DebugConsole();
        Hud.AddChild(DevConsole); // inherits the HUD theme and draws above it

        AvailableMods = ModInfo.Discover(Paths.ModsDir);
        EnabledMods = args.TryGetValue("mods", out var m)
            ? m.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()
            : Paths.LoadSettings().Mods;
        if (!LoadData())
        {
            if (EnabledMods.Count == 0 || !LoadDataWithoutMods()) return;
        }
        StartNewGame();
        RunAutomation();
    }

    // ------------------------------------------------------------------ data and games

    bool LoadData()
    {
        try
        {
            var mods = new List<ModInfo>();
            foreach (var id in EnabledMods)
            {
                var mod = AvailableMods.FirstOrDefault(x => x.Id == id);
                if (mod == null) { GD.PushWarning($"Mod '{id}' is enabled but was not found in {Paths.ModsDir}"); continue; }
                mods.Add(mod);
            }
            EnabledMods = mods.Select(x => x.Id).ToList();
            var t0 = Time.GetTicksMsec();
            // --world=<id> plays a world from worlds/<id>/ (its map and history over data/common); default: the fictional one.
            World = args.TryGetValue("world", out var w) && w.Length > 0 && w != "default" ? WorldInfo.Find(Paths.Root, w) : null;
            Data = GameData.Load(new LayeredDataSource(Paths.DataDir, mods, World), EnabledMods);
            var t1 = Time.GetTicksMsec();
            Map.LoadStatic(Data);
            Camera.MapSize = new Vector2(Data.Map.Width, Data.Map.Height);
            GD.Print($"Loaded data from {Paths.DataDir}{(World != null ? $" with world {World.Id}" : "")} ({Data.Map.Count} provinces, mods: [{string.Join(", ", EnabledMods)}]) " +
                     $"in {t1 - t0} ms, map textures in {Time.GetTicksMsec() - t1} ms");
            return true;
        }
        catch (DataException e)
        {
            ShowFatal("The game data has errors", string.Join("\n", e.Errors.Take(200)) + (e.Errors.Count > 200 ? $"\n... {e.Errors.Count - 200} more" : ""));
        }
        catch (Exception e)
        {
            ShowFatal("Could not load the game data", $"Looked in {Paths.DataDir}\n\n{e}");
        }
        return false;
    }

    bool LoadDataWithoutMods()
    {
        EnabledMods = new List<string>();
        return LoadData();
    }

    void ShowFatal(string title, string text)
    {
        GD.PrintErr($"{title}:\n{text}");
        Dialogs.OpenError(title, text);
    }

    /// <summary>A fresh game in the main menu, where the player picks a country.</summary>
    public void StartNewGame()
    {
        ulong seed = args.TryGetValue("seed", out var s) ? ulong.Parse(s) : (ulong)DateTime.UtcNow.Ticks;
        Bind(Simulation.NewGame(Data, seed));
        InMenu = true;
        MenuCountry = -1;
        Paused = true;
        Camera.Fit();
        Hud.ShowMode(true);
    }

    void Bind(Simulation newSim)
    {
        Sim = newSim;
        Map.Bind(newSim);
        SelectedProvince = SelectedArmy = HoverProvince = SelectedFleet = -1;
        SeaUi.CancelOrder();
        Map.SetSelected(-1);
        Hud.Characters.Close(); // it holds a character id of the previous game
        shownOffers.Clear();
        toastSerial = newSim.MessageSerial;
        gameOverShown = false;
        Hud.MarkDirty();
    }

    public void PlayAs(int country)
    {
        if (country < 0) return;
        Sim.State.PlayerCountry = country;
        InMenu = false;
        Paused = true;
        Map.SetHighlight(Array.Empty<int>());
        Hud.ShowMode(false);
        var cap = Sim.C(country).Capital;
        if (cap >= 0) Camera.FocusOn(new Vector2(Sim.Map.Provinces[cap].CenterX, Sim.Map.Provinces[cap].CenterY), 0.9f);
        SelectProvince(cap);
        Hud.Toast($"You lead {Sim.C(country).Name}. Press Space to start time.");
    }

    public void Observe()
    {
        Sim.State.PlayerCountry = -1;
        InMenu = false;
        Map.SetHighlight(Array.Empty<int>());
        Hud.ShowMode(false);
        SelectProvince(-1);
    }

    public string SaveGame()
    {
        string who = Sim.State.PlayerCountry >= 0 ? Sim.C(Sim.State.PlayerCountry).Tag : "observer";
        string path = System.IO.Path.Combine(Paths.SavesDir, $"{who}_{Sim.Date.ToIso()}.json");
        global::Sim.SaveGame.Save(Sim, path);
        GD.Print($"Saved {path}");
        return path;
    }

    public void LoadGame(string path)
    {
        try
        {
            var header = global::Sim.SaveGame.ReadHeader(path);
            if (!header.Mods.SequenceEqual(EnabledMods) && header.Mods.All(id => AvailableMods.Any(x => x.Id == id)))
            {
                // Load the save with the mods it was made with.
                var previous = EnabledMods;
                EnabledMods = header.Mods.ToList();
                if (!LoadData()) { EnabledMods = previous; LoadData(); return; }
            }
            var sim = global::Sim.SaveGame.Load(Data, File.ReadAllText(path), out var warnings);
            Bind(sim);
            InMenu = false;
            Paused = true;
            Hud.ShowMode(false);
            int pc = sim.State.PlayerCountry;
            if (pc >= 0 && sim.C(pc).Capital >= 0)
            {
                var cap = sim.Map.Provinces[sim.C(pc).Capital];
                Camera.FocusOn(new Vector2(cap.CenterX, cap.CenterY), 0.9f);
            }
            else Camera.Fit();
            Hud.Toast(warnings.Count > 0 ? "Loaded with warnings: " + string.Join(" ", warnings) : $"Loaded {sim.Date}", warnings.Count > 0);
        }
        catch (Exception e)
        {
            Dialogs.OpenError("Could not load the saved game", e.Message);
        }
    }

    public void SetMods(List<string> mods)
    {
        EnabledMods = mods;
        Paths.SaveSettings(new Paths.SettingsData { Mods = mods });
        if (!LoadData() && !LoadDataWithoutMods()) return;
        StartNewGame();
        Hud.Toast(mods.Count == 0 ? "Playing without mods" : $"Mods enabled: {string.Join(", ", mods)}");
    }

    // ------------------------------------------------------------------ actions

    public CommandResult Do(Command cmd)
    {
        var r = Sim.Execute(cmd);
        if (!r.Ok) Hud.Toast(r.Text, true);
        Hud.MarkDirty();
        Hud.Province.ForceRefresh();
        return r;
    }

    public void TogglePause() => Paused = !Paused;

    public void ChangeSpeed(int delta)
    {
        Speed = Math.Clamp(Speed + delta, 1, SecondsPerDay.Length);
        Hud.MarkDirty();
    }

    public void SetMapMode(MapMode m)
    {
        Map.SetMode(m);
        Hud.MarkDirty();
    }

    public void SelectProvince(int p)
    {
        SelectedProvince = p;
        SelectedArmy = -1;
        SelectedFleet = -1;
        SeaUi.CancelOrder();
        Map.SetSelected(p);
        Hud.MarkDirty();
    }

    public void SelectArmy(int id)
    {
        SelectedArmy = id;
        SelectedProvince = -1;
        SelectedFleet = -1;
        SeaUi.CancelOrder();
        Map.SetSelected(-1);
        Hud.MarkDirty();
    }

    /// <summary>Opens the fleet panel (-1 closes it); from a list in the province panel the province stays selected.</summary>
    public void SelectFleet(int id, bool keepProvince = false)
    {
        SelectedFleet = id;
        SelectedArmy = -1;
        SeaUi.CancelOrder();
        if (!keepProvince)
        {
            SelectedProvince = -1;
            Map.SetSelected(-1);
        }
        Hud.MarkDirty();
    }

    void MenuPick(int province)
    {
        int owner = province >= 0 ? Sim.State.Provinces[province].Owner : -1;
        MenuCountry = owner;
        Map.SetHighlight(owner >= 0 ? Sim.ProvincesOf(owner) : Array.Empty<int>());
        Hud.MarkDirty();
    }

    // ------------------------------------------------------------------ time

    // ------------------------------------------------------------------ pipelining
    //
    // At top speed the simulation runs on a worker thread from the moment the frame's scene work is done
    // (RenderingServer.FramePreDraw) until the next frame needs the state: the first input event, or this node's
    // _Process, which runs before every other node's. Rendering, GPU sync and the vsync wait therefore overlap
    // with simulation instead of following it. Ticks still run one at a time in order, so results are identical
    // to running them on the main thread.

    Task? worker;
    volatile bool stopWorker;
    int workerTicks;
    double workerMs;
    Exception? workerError;
    bool workerStartedLastFrame;
    /// <summary>Upper bound on one batch, so a stalled frame loop (e.g. a minimised window) cannot run away.</summary>
    const double WorkerBatchMs = 100;

    void JoinWorker()
    {
        var w = worker;
        if (w == null) return;
        stopWorker = true;
        try { w.Wait(); }
        catch (AggregateException e) { workerError ??= e.InnerException ?? e; }
        worker = null;
    }

    bool WantsWorker => sim != null && !Paused && !InMenu && ModalCount == 0 && Speed == SecondsPerDay.Length && workerError == null;

    void OnFramePreDraw()
    {
        workerStartedLastFrame = false;
        if (worker != null || !WantsWorker) return;
        var s = sim;
        int pc = s.State.PlayerCountry;
        int seenMessages = s.MessageSerial;
        int seenOffers = s.State.NextOfferId;
        stopWorker = false;
        workerStartedLastFrame = true;
        worker = Task.Run(() =>
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            while (!stopWorker)
            {
                s.Tick();
                workerTicks++;
                if (NeedsAttention(s, pc, ref seenMessages, ref seenOffers)) break;
                if (System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds > WorkerBatchMs) break;
            }
            workerMs += System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        });
    }

    /// <summary>
    /// True when something happened that the player must see before time goes on (a war declared on them,
    /// a peace offer, their country's end). Runs on the worker; reads only the simulation. Tracks the last message
    /// serial and offer id seen, not list counts: the message log is trimmed and offers are removed.
    /// </summary>
    static bool NeedsAttention(Simulation s, int pc, ref int seenMessages, ref int seenOffers)
    {
        if (pc < 0) return false;
        bool stop = false;
        var msgs = s.Messages;
        for (int i = msgs.Count - 1; i >= 0 && msgs[i].Serial > seenMessages; i--)
            if (msgs[i].Kind == MessageKind.War && msgs[i].Countries.Contains(pc)) stop = true;
        seenMessages = s.MessageSerial;
        foreach (var o in s.State.Offers)
            if (o.Id >= seenOffers && o.To == pc) stop = true;
        seenOffers = s.State.NextOfferId;
        return stop || !s.C(pc).Alive;
    }

    public override void _Input(InputEvent e) => JoinWorker();

    public override void _ExitTree()
    {
        JoinWorker();
        RenderingServer.FramePreDraw -= OnFramePreDraw;
        if (args.ContainsKey("report") && sim != null) GD.Print($"Exit at {sim.Date}\n{Perf.Report()}");
    }

    public override void _Process(double delta)
    {
        JoinWorker();
        // Whether a worker ran since the last frame. Read once and cleared: when the window stops drawing (minimised,
        // hidden, screen locked) FramePreDraw no longer fires, and a flag left set would stop time for good.
        bool workerStarted = workerStartedLastFrame;
        workerStartedLastFrame = false;
        if (workerError != null)
        {
            GD.PushError($"The simulation stopped with an error: {workerError}");
            Dialogs.OpenError("The simulation stopped with an error", workerError.ToString());
            workerError = null;
            Paused = true;
        }
        if (sim == null) return;
        long perf = Perf.Start();
        UpdateHover();
        bool running = !Paused && !InMenu && ModalCount == 0;
        if (running)
        try
        {
            int ticks = 0;
            double spd = SecondsPerDay[Speed - 1];
            if (spd <= 0)
            {
                ticks = workerTicks;
                if (workerTicks > 0) Perf.Add("sim.worker_batch", workerMs, workerTicks);
                workerTicks = 0;
                workerMs = 0;
                if (ticks > 0) CheckEvents();
                else if (!workerStarted)
                {
                    // No render hook fired (e.g. headless): run a time-boxed batch here instead.
                    ulong start = Time.GetTicksUsec();
                    while (Time.GetTicksUsec() - start < 9000) { long t = Perf.Start(); Sim.Tick(); Perf.End("sim.tick", t); ticks++; if (CheckEvents()) break; }
                }
            }
            else
            {
                dayTimer += delta;
                while (dayTimer >= spd && ticks < 5)
                {
                    dayTimer -= spd;
                    Sim.Tick();
                    ticks++;
                    if (CheckEvents()) { dayTimer = 0; break; }
                }
            }
            if (ticks > 0) Hud.MarkDirty();
        }
        catch (Exception e)
        {
            // Shown and paused on the next frame, as for an error on the worker.
            workerError = e;
        }
        if (SelectedArmy >= 0 && Sim.FindArmy(SelectedArmy) == null) SelectArmy(-1);
        if (SelectedFleet >= 0 && (!Sim.SeaOn || Sim.FindFleet(SelectedFleet) == null)) SelectFleet(-1, true);
        Perf.End("main.process", perf);
        AutomationStep();
    }

    /// <summary>Reacts to things that need the player's attention. Returns true to stop ticking this frame.</summary>
    bool CheckEvents()
    {
        int pc = Sim.State.PlayerCountry;
        bool stop = false;
        foreach (var m in Sim.Messages)
        {
            if (m.Serial <= toastSerial) continue;
            if (pc >= 0 && m.Countries.Contains(pc) && m.Kind is MessageKind.War or MessageKind.Peace or MessageKind.Major)
            {
                Hud.Toast(m.Text, m.Kind == MessageKind.War);
                if (m.Kind == MessageKind.War && m.Text.Contains("declared war", StringComparison.OrdinalIgnoreCase)) { Paused = true; stop = true; }
            }
        }
        toastSerial = Sim.MessageSerial;
        if (pc < 0) return stop;
        foreach (var o in Sim.State.Offers)
        {
            if (o.To != pc || !shownOffers.Add(o.Id)) continue;
            Dialogs.OpenOffer(o);
            return true;
        }
        if (!Sim.C(pc).Alive && !gameOverShown)
        {
            gameOverShown = true;
            Paused = true;
            Dialogs.OpenGameOver();
            return true;
        }
        return stop;
    }

    // ------------------------------------------------------------------ input

    /// <summary>Mouse position to use instead of the real pointer (automated runs never move the user's mouse).</summary>
    Vector2? fakeMouse;

    public Vector2 MousePosition => fakeMouse ?? GetViewport().GetMousePosition();

    void UpdateHover()
    {
        int p = -1;
        if ((fakeMouse != null || GetViewport().GuiGetHoveredControl() == null) && ModalCount == 0)
        {
            var w = Map.ScreenToWorld(MousePosition);
            if (w.X >= 0 && w.Y >= 0 && w.X < Map.Width && w.Y < Map.Height) p = Sim.Map.ProvinceAt((int)w.X, (int)w.Y);
        }
        if (p != HoverProvince)
        {
            HoverProvince = p;
            Map.SetHover(p);
        }
    }

    int ProvinceAtScreen(Vector2 screen)
    {
        var w = Map.ScreenToWorld(screen);
        if (w.X < 0 || w.Y < 0 || w.X >= Map.Width || w.Y >= Map.Height) return -1;
        return Sim.Map.ProvinceAt((int)w.X, (int)w.Y);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Sim == null) return;
        switch (e)
        {
            case InputEventMouseButton mb:
                HandleMouseButton(mb);
                break;
            case InputEventMouseMotion mm:
                if ((mm.ButtonMask & MouseButtonMask.Middle) != 0 || (leftDown && (dragging || (mm.Position - pressPos).Length() > 6)))
                {
                    dragging = leftDown || dragging;
                    Camera.Pan(mm.Relative);
                    GetViewport().SetInputAsHandled();
                }
                break;
            case InputEventKey { Pressed: true, Echo: false } k:
                if (HandleKey(k)) GetViewport().SetInputAsHandled();
                break;
        }
    }

    void HandleMouseButton(InputEventMouseButton mb)
    {
        if (ModalCount > 0) return;
        switch (mb.ButtonIndex)
        {
            case MouseButton.WheelUp when mb.Pressed:
                Camera.ZoomAt(mb.Position, 1.15f);
                break;
            case MouseButton.WheelDown when mb.Pressed:
                Camera.ZoomAt(mb.Position, 1 / 1.15f);
                break;
            case MouseButton.Left:
                if (mb.Pressed) { leftDown = true; dragging = false; pressPos = mb.Position; break; }
                leftDown = false;
                if (dragging) { dragging = false; break; }
                LeftClick(mb.Position);
                break;
            case MouseButton.Right when mb.Pressed:
                RightClick(mb.Position);
                break;
            default:
                return;
        }
        GetViewport().SetInputAsHandled();
    }

    void LeftClick(Vector2 pos)
    {
        if (!InMenu)
        {
            if (SeaUi.MapClick(ProvinceAtScreen(pos))) return; // a fleet order waiting for its place
            for (int i = Overlay.Hits.Count - 1; i >= 0; i--)
            {
                if (!Overlay.Hits[i].Rect.HasPoint(pos)) continue;
                SelectArmy(Overlay.Hits[i].ArmyId);
                return;
            }
            int fleet = Map.Fleets.FleetAt(Map.ScreenToWorld(pos));
            if (fleet >= 0) { SelectFleet(fleet); return; }
        }
        int p = ProvinceAtScreen(pos);
        if (InMenu) { MenuPick(p); return; }
        SelectProvince(p == SelectedProvince ? -1 : p);
    }

    void RightClick(Vector2 pos)
    {
        if (!InMenu && SelectedArmy < 0 && SelectedFleet >= 0)
        {
            // The sea: our selected fleet sails for the sea zone or coast clicked.
            var f = Sim.FindFleet(SelectedFleet);
            int target = ProvinceAtScreen(pos);
            SeaUi.CancelOrder();
            if (f != null && f.Owner == Player && target >= 0) SeaUi.Order(new MoveFleetCmd(Player, f.Id, target));
            return;
        }
        if (InMenu || SelectedArmy < 0) return;
        var a = Sim.FindArmy(SelectedArmy);
        if (a == null || a.Owner != Player) return;
        int p = ProvinceAtScreen(pos);
        if (p < 0) return;
        Do(new MoveArmyCmd(Player, a.Id, p));
    }

    bool HandleKey(InputEventKey k)
    {
        switch (k.Keycode)
        {
            case Key.Quoteleft:
                DevConsole.Toggle();
                return true;
            case Key.Escape:
                if (ModalCount > 0) Hud.CloseModal();
                else if (SeaUi.Pending != SeaOrder.None) SeaUi.CancelOrder();
                else if (SelectedArmy >= 0 || SelectedProvince >= 0 || SelectedFleet >= 0) { SelectArmy(-1); SelectProvince(-1); }
                else if (!InMenu) Dialogs.OpenPauseMenu();
                return true;
        }
        if (ModalCount > 0) return false;
        switch (k.Keycode)
        {
            case Key.Space: if (!InMenu) TogglePause(); break;
            case >= Key.Key1 and <= Key.Key5: Speed = (int)(k.Keycode - Key.Key1) + 1; break;
            case >= Key.Kp1 and <= Key.Kp5: Speed = (int)(k.Keycode - Key.Kp1) + 1; break;
            case Key.Equal or Key.KpAdd or Key.Plus: ChangeSpeed(1); break;
            case Key.Minus or Key.KpSubtract: ChangeSpeed(-1); break;
            case >= Key.F1 and <= Key.F8: SetMapMode((MapMode)(k.Keycode - Key.F1)); break;
            case Key.F9: SetMapMode(MapMode.Grip); break;
            case Key.F10: SetMapMode(MapMode.Holders); break;
            case Key.R: if (!InMenu && Player >= 0) Hud.Realm.Toggle(Player); break;
            case Key.Home:
                if (Player >= 0 && Sim.C(Player).Capital >= 0)
                {
                    var cap = Sim.Map.Provinces[Sim.C(Player).Capital];
                    Camera.FocusOn(new Vector2(cap.CenterX, cap.CenterY));
                }
                break;
            default: return false;
        }
        Hud.MarkDirty();
        return true;
    }

    // ------------------------------------------------------------------ automation

    /// <summary>
    /// Command-line driven runs for testing, e.g.
    /// godot --path game -- --play=ABC --days=400 --zoom=0.8 --screenshot=/tmp/shot.png
    /// </summary>
    void RunAutomation()
    {
        if (args.TryGetValue("mode", out var mode) && Enum.TryParse<MapMode>(mode, true, out var mm)) Map.SetMode(mm);
        if (args.TryGetValue("play", out var tag))
        {
            var c = Sim.State.Countries.FirstOrDefault(x => x.Tag.Equals(tag, StringComparison.OrdinalIgnoreCase))
                    ?? (tag == "auto" ? Sim.State.Countries.OrderByDescending(x => Sim.ProvincesOf(x.Id).Count).ElementAt(10) : null);
            if (c != null) PlayAs(c.Id);
            else GD.PrintErr($"No country with tag {tag}");
        }
        else if (args.ContainsKey("observe")) Observe();
        else if (args.TryGetValue("menu-pick", out var mp)) MenuPick(int.Parse(mp));
        if (args.TryGetValue("load", out var load)) LoadGame(load);
        if (args.TryGetValue("days", out var days))
        {
            int n = int.Parse(days);
            var t0 = Time.GetTicksMsec();
            for (int i = 0; i < n; i++) Sim.Tick();
            GD.Print($"Ran {n} days in {Time.GetTicksMsec() - t0} ms, now {Sim.Date}");
            toastSerial = Sim.MessageSerial;
        }
        if (args.TryGetValue("speed", out var sp)) Speed = Math.Clamp(int.Parse(sp), 1, 5);
        if (args.ContainsKey("run")) Paused = false;
        if (args.TryGetValue("zoom", out var z)) Camera.FocusOn(Camera.Position, float.Parse(z, CultureInfo.InvariantCulture));
        if (args.TryGetValue("center", out var center))
        {
            var parts = center.Split(',');
            Camera.FocusOn(new Vector2(float.Parse(parts[0], CultureInfo.InvariantCulture), float.Parse(parts[1], CultureInfo.InvariantCulture)));
        }
        if (args.TryGetValue("focus-capital", out _) && Player >= 0)
        {
            var cap = Sim.Map.Provinces[Sim.C(Player).Capital];
            Camera.FocusOn(new Vector2(cap.CenterX, cap.CenterY));
        }
        if (args.TryGetValue("select", out var sel))
        {
            // A province id, "capital" for the played (or menu) country's capital, or "lord" for a lord's seat there; when observing,
            // the first living country's.
            int c = Player >= 0 ? Player : MenuCountry;
            if (c < 0)
                for (int i = 0; i < Sim.State.Countries.Count; i++)
                    if (Sim.State.Countries[i].Capital >= 0) { c = i; break; }
            int p = sel == "capital" ? (c >= 0 ? Sim.C(c).Capital : -1)
                : sel == "lord" ? (c >= 0 ? Sim.LordsOf(c).Select(l => Sim.State.Realm.Lords[l].Seat).FirstOrDefault(-1) : -1) // a lord's seat
                : int.TryParse(sel, out var id) ? id : -1;
            if (p >= 0 && p < Sim.Map.Count) SelectProvince(p);
            else GD.PushWarning($"--select: no province '{sel}'");
        }
        if (args.ContainsKey("select-army") && Player >= 0)
        {
            var a = Sim.ArmiesOf(Player).FirstOrDefault();
            if (a != null) SelectArmy(a.Id);
        }
        SeaAutomation();
        if (args.TryGetValue("dialog", out var dlg))
        {
            switch (dlg)
            {
                case "pause": Dialogs.OpenPauseMenu(); break;
                case "mods": Dialogs.OpenMods(); break;
                case "load": Dialogs.OpenLoad(); break;
                case "finance": FinanceDialog.Open(); break;
                case "realm":
                    // The realm of the player (or the selected province's owner), with its strongest lord open.
                    int rc = Player >= 0 ? Player : FocusCountry;
                    if (rc >= 0) Hud.Realm.Open(rc, Sim.LordsOf(rc).OrderByDescending(Sim.LordStrength).FirstOrDefault(-1));
                    break;
                case "peace":
                    var w = Player >= 0 ? Sim.WarsOf(Player).FirstOrDefault() : null;
                    if (w == null && Player >= 0)
                    {
                        var target = Sim.NeighborCountries(Player).FirstOrDefault(c => Sim.CannotDeclareWar(Player, c) == null, -1);
                        if (target >= 0) Sim.Execute(new DeclareWarCmd(Player, target));
                        for (int i = 0; i < 3; i++) Sim.Tick(); // allies answer their calls
                        w = Sim.WarsOf(Player).FirstOrDefault();
                    }
                    if (w != null) Dialogs.OpenPeace(w.Id);
                    break;
                case "declare":
                    int foe = Player >= 0 ? Sim.NeighborCountries(Player).FirstOrDefault(c => Sim.CannotDeclareWar(Player, c) == null, -1) : -1;
                    if (foe >= 0) WarDialogs.DeclareWar(foe);
                    break;
            }
        }
        if (args.TryGetValue("save-test", out var savePath))
        {
            global::Sim.SaveGame.Save(Sim, savePath);
            GD.Print($"Saved {savePath}");
        }
        if (args.TryGetValue("hover", out var hv))
        {
            var parts = hv.Split(',');
            fakeMouse = new Vector2(float.Parse(parts[0], CultureInfo.InvariantCulture), float.Parse(parts[1], CultureInfo.InvariantCulture));
        }
        if (args.ContainsKey("select-foreign") && Player >= 0)
        {
            // A province of a neighbouring country next to our border, to show the diplomacy section.
            foreach (int p in Sim.ProvincesOf(Player))
            {
                int n = Sim.Map.Provinces[p].Neighbors.FirstOrDefault(n => Sim.State.Provinces[n].Owner >= 0 && Sim.State.Provinces[n].Owner != Player, -1);
                if (n < 0) continue;
                SelectProvince(n);
                break;
            }
        }
        if (args.TryGetValue("ally", out _) && Player >= 0)
        {
            // Seek a defensive ally among the neighbours (through the normal command), for testing calls to arms.
            foreach (int n in Sim.Neighbours(Player).Concat(Sim.SecondNeighbours(Player)))
                if (Sim.Execute(new ProposeAllianceCmd(Player, n, global::Sim.State.AllianceKind.Defensive)).Ok) break;
        }
        if (args.TryGetValue("diplomacy", out var dip) && Player >= 0)
            // "--diplomacy" shows our own country, "--diplomacy=foreign" the first neighbour.
            Hud.Diplomacy.Show(dip == "foreign" ? Sim.NeighborCountries(Player).FirstOrDefault(Player) : Player);
        if (args.TryGetValue("console", out var consoleCmds))
        {
            DevConsole.Toggle();
            foreach (var cmd in consoleCmds.Split(';', StringSplitOptions.RemoveEmptyEntries)) DevConsole.RunCommand(cmd);
        }
        screenshotPath = args.GetValueOrDefault("screenshot");
        if (screenshotPath != null) autoFrames = args.TryGetValue("frames", out var f) ? int.Parse(f) : 20;
    }

    /// <summary>
    /// The sea, for screenshots: --select-port selects the biggest port of the played country (observing: of the realm with
    /// the most shipping); --sea-demo arrests ships there, has them arrive at once, puts a regiment aboard, sends a second
    /// fleet from another port to join it, and opens the fleet panel with the camera on the port. --select-fleet opens the
    /// played country's largest fleet (observing: the world's), with the camera on it.
    /// </summary>
    void SeaAutomation()
    {
        if (args.ContainsKey("select-fleet") && Sim.SeaOn)
        {
            var f = Sim.State.Sea!.Fleets.Where(x => !x.Removed && (Player < 0 || x.Owner == Player))
                .OrderByDescending(x => x.Embarked.Count > 0).ThenByDescending(x => Sim.FleetHulls(x, true)).ThenBy(x => x.Id).FirstOrDefault();
            if (f != null)
            {
                var z = Sim.Map.Provinces[f.Location];
                Camera.FocusOn(new Vector2(z.CenterX, z.CenterY + 130 / Camera.Zoom.X));
                SelectFleet(f.Id);
            }
            else GD.PushWarning("--select-fleet: no fleet");
        }
        bool demo = args.ContainsKey("sea-demo"), selectPort = args.ContainsKey("select-port");
        if (!demo && !selectPort) return;
        if (!Sim.SeaOn) { GD.PushWarning("--sea-demo/--select-port: the sea is off"); return; }
        int c = Player;
        if (c < 0 || Sim.RealmShipping(c) < 1)
        {
            // Observing, or playing a realm without ships: take the realm with the most shipping.
            c = Sim.State.Countries.Where(x => x.Alive).OrderByDescending(x => Sim.RealmShipping(x.Id)).ThenBy(x => x.Id).First().Id;
            if (Player >= 0) PlayAs(c);
        }
        var ports = Sim.ProvincesOf(c).Where(p => Sim.IsPort(p) && Sim.State.Provinces[p].Controller == c).OrderByDescending(Sim.Shipping).ThenBy(p => p).ToList();
        if (ports.Count == 0) { GD.PushWarning($"--sea-demo: {Sim.CountryName(c)} has no port"); return; }
        int port = ports[0];
        // The port a little above the middle of the screen, clear of the fleet panel.
        var pd = Sim.Map.Provinces[port];
        Camera.FocusOn(new Vector2(pd.CenterX, pd.CenterY) + new Vector2(selectPort ? -150 : 0, demo ? 130 : 0) / Camera.Zoom.X);
        if (selectPort) { SelectProvince(port); portScroll = 8; }
        if (demo)
        {
            var f = DemoFleet(c, port, Math.Min(6000, Math.Floor(Sim.ArrestableTons(c, port))));
            if (f == null) return;
            // An army aboard: one standing at the port, or a fresh regiment.
            var a = Sim.ArmiesOf(c).FirstOrDefault(x => x.Fleet == 0 && x.Location == port && x.Men <= Sim.FleetCapacity(f))
                    ?? Sim.CreateArmy(c, port, 1, 1.0);
            var r = Sim.Execute(new EmbarkCmd(c, f.Id, a.Id));
            if (!r.Ok) GD.PushWarning($"--sea-demo: embark failed: {r.Text}");
            // A second fleet from another port, sailing to join the first: shows a course on the map.
            int other = ports.Skip(1).FirstOrDefault(p => !Sim.CoastZones(p).Contains(f.Location) && !double.IsInfinity(Sim.SeaDaysBetween(p, port)), -1);
            if (other >= 0 && DemoFleet(c, other, Math.Min(2000, Math.Floor(Sim.ArrestableTons(c, other)))) is { } g)
                Sim.Execute(new MoveFleetCmd(c, g.Id, port));
            SelectFleet(f.Id, keepProvince: selectPort);
        }
        Hud.MarkDirty();
    }

    /// <summary>Frames until the province panel scrolls to its port section (--select-port), or -1.</summary>
    int portScroll = -1;

    /// <summary>Arrests ships at the port for a new fleet and has every lot arrive today.</summary>
    Fleet? DemoFleet(int c, int port, double tons)
    {
        var r = Sim.Execute(new ArrestShipsCmd(c, port, tons));
        if (!r.Ok) { GD.PushWarning($"--sea-demo: arrest at {Sim.ProvinceName(port)} failed: {r.Text}"); return null; }
        var f = Sim.FleetsOf(c).Where(x => x.Port == port).OrderByDescending(x => x.Id).First();
        foreach (var l in f.Lots) l.Arrives = Sim.State.Day;
        f.BusyUntil = Sim.State.Day;
        Sim.FleetVersion++;
        return f;
    }

    void AutomationStep()
    {
        if (portScroll > 0 && --portScroll == 0) Hud.Province.ScrollIntoView(SeaUi.PortHeader);
        if (autoFrames < 0) return;
        // "x,y[,r];x,y...|x,y..." : left (or right with r) clicks in screen pixels, sent through the normal input path.
        // Groups separated by "|" are sent 20 frames apart (so a dialog opened by one group exists for the next); the
        // last group goes 12 frames before the screenshot.
        // --clicks-at=N sends the last group N frames before the screenshot instead (to let the game run after them).
        var clickGroups = args.TryGetValue("clicks", out var allClicks) ? allClicks.Split('|') : Array.Empty<string>();
        int clickBase = args.TryGetValue("clicks-at", out var cat) ? int.Parse(cat) : 12;
        int group = clickGroups.Length - 1 - (autoFrames - clickBase) / 20;
        if (clickGroups.Length > 0 && autoFrames >= clickBase && (autoFrames - clickBase) % 20 == 0 && group >= 0 && group < clickGroups.Length)
        {
            var clicks = clickGroups[group];
            GetViewport().GuiDisableInput = false;
            foreach (var c in clicks.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = c.Split(',');
                var pos = new Vector2(float.Parse(parts[0], CultureInfo.InvariantCulture), float.Parse(parts[1], CultureInfo.InvariantCulture));
                var button = parts.Length > 2 && parts[2] == "r" ? MouseButton.Right : MouseButton.Left;
                foreach (bool pressed in new[] { true, false })
                    Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = pressed, Position = pos, GlobalPosition = pos });
                Input.FlushBufferedEvents();
            }
            GetViewport().GuiDisableInput = screenshotPath != null;
        }
        if (autoFrames == 100 && args.TryGetValue("panel-scroll", out var scrollBy) && Hud.Province.GetChildCount() > 0 && Hud.Province.GetChild(0) is ScrollContainer sc)
            sc.ScrollVertical = int.Parse(scrollBy); // scroll the province panel down by that many pixels
        if (autoFrames == 90 && args.TryGetValue("tip", out var tipAt))
        {
            // "x,y": hover that screen point inside the game (the real pointer is not moved) so Godot opens the tooltip
            // of the control there; its text is also printed at the end of the run.
            var parts = tipAt.Split(',');
            var pos = new Vector2(float.Parse(parts[0], CultureInfo.InvariantCulture), float.Parse(parts[1], CultureInfo.InvariantCulture));
            GetViewport().GuiDisableInput = false;
            GetViewport().PushInput(new InputEventMouseMotion { Position = pos, GlobalPosition = pos });
        }
        if (autoFrames-- > 0) return;
        if (args.ContainsKey("tip"))
        {
            var hovered = GetViewport().GuiGetHoveredControl();
            GD.Print($"TIP control {hovered?.GetType().Name ?? "none"} '{(hovered as Button)?.Text ?? (hovered as Label)?.Text ?? ""}':\n{hovered?.TooltipText ?? ""}\nENDTIP");
        }
        GD.Print($"FPS {Engine.GetFramesPerSecond()}, date {Sim.Date}, paused {Paused}, menu {InMenu}, modals {ModalCount}, speed {Speed}, " +
                 $"memory {System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 >> 20} MB (managed {GC.GetTotalMemory(false) >> 20} MB)\n{Perf.Report()}");
        var img = GetViewport().GetTexture().GetImage();
        img.SavePng(screenshotPath!);
        GD.Print($"Screenshot saved to {screenshotPath}");
        GetTree().Quit();
    }
}
