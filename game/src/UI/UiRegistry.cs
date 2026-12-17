using System.Reflection;
using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Marks a system's <c>static void Register(UiRegistry r)</c>. Every such method in the game assembly is called once at
/// start-up, so a system's own UI file adds its map modes, panel sections, panels and alerts without editing a shared
/// file (docs/agents/ui_guide.md).
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class UiModuleAttribute : Attribute { }

/// <summary>
/// What the HUD is made of: map modes, sections of the province and country panels, panels and dialogs, alert
/// sources. Plain data plus delegates, filled by the <see cref="UiModuleAttribute"/> methods; the HUD, the map and the
/// mode bar only iterate it.
/// </summary>
public sealed class UiRegistry
{
    static UiRegistry? instance;

    /// <summary>The registry, built on first use.</summary>
    public static UiRegistry I => instance ??= Discover();

    public readonly List<MapModeSpec> MapModes = new();
    public readonly List<MapLayerSpec> MapLayers = new();
    public readonly List<SectionSpec> Sections = new();
    public readonly List<PanelSpec> Panels = new();
    public readonly List<AlertSource> AlertSources = new();

    // ------------------------------------------------------------------ registration

    public void MapMode(MapModeSpec m) => Add(MapModes, m, x => x.Id, "map mode");
    public void MapLayer(MapLayerSpec l) => Add(MapLayers, l, x => x.Id, "map layer");
    public void Section(SectionSpec s) => Add(Sections, s, x => x.Host + "/" + x.Id, "section");
    public void Panel(PanelSpec p) => Add(Panels, p, x => x.Id, "panel");
    public void Alerts(AlertSource a) => Add(AlertSources, a, x => x.Id, "alert source");

    static void Add<T>(List<T> list, T item, Func<T, string> key, string what)
    {
        string id = key(item);
        if (list.Any(x => string.Equals(key(x), id, StringComparison.OrdinalIgnoreCase)))
        {
            GD.PushError($"UI registry: a second {what} '{id}' was ignored");
            return;
        }
        list.Add(item);
    }

    /// <summary>Calls every [UiModule] method of this assembly, in the order of their types' names, then sorts each list by Order.</summary>
    static UiRegistry Discover()
    {
        var r = new UiRegistry();
        var methods = typeof(UiRegistry).Assembly.GetTypes()
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            .Where(m => m.GetCustomAttribute<UiModuleAttribute>() != null);
        foreach (var m in methods)
        {
            var ps = m.GetParameters();
            if (ps.Length != 1 || ps[0].ParameterType != typeof(UiRegistry))
            {
                GD.PushError($"UI registry: [UiModule] {m.DeclaringType?.Name}.{m.Name} must take one UiRegistry");
                continue;
            }
            m.Invoke(null, new object[] { r });
        }
        // Stable sorts: equal orders keep registration order.
        Sort(r.MapModes, x => x.Order);
        Sort(r.MapLayers, x => x.Order);
        Sort(r.Sections, x => x.Order);
        Sort(r.Panels, x => x.Order);
        Sort(r.AlertSources, x => x.Order);
        return r;
    }

    static void Sort<T>(List<T> list, Func<T, int> order)
    {
        var sorted = list.Select((x, i) => (x, i)).OrderBy(t => order(t.x)).ThenBy(t => t.i).Select(t => t.x).ToList();
        list.Clear();
        list.AddRange(sorted);
    }

    // ------------------------------------------------------------------ lookups

    /// <summary>A map mode by id, case-insensitive (the <c>--mode=</c> flag), or by its place in the old <see cref="Game.MapMode"/> enum.</summary>
    public MapModeSpec? FindMode(string id)
    {
        if (int.TryParse(id, out int n) && Enum.IsDefined(typeof(MapMode), n)) id = ((MapMode)n).ToString();
        return MapModes.FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public MapModeSpec? ModeForKey(Key k) => k == Key.None ? null : MapModes.FirstOrDefault(m => m.Hotkey == k);

    public PanelSpec? FindPanel(string id) => Panels.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>The sections of a host (and tab, if given) in display order.</summary>
    public IEnumerable<SectionSpec> SectionsOf(SectionHost host, string? tab = null, string view = "") =>
        Sections.Where(s => s.Host == host && (tab == null || s.Tab == tab) && (host != SectionHost.View || s.View == view));

    /// <summary>Opens a registered panel (as <c>--panel=id:arg</c> does). False if there is none.</summary>
    public bool Open(string id, string arg = "")
    {
        var p = FindPanel(id);
        if (p?.Open == null) return false;
        p.Open(arg);
        return true;
    }
}

/// <summary>Arguments of <c>--panel=id:arg</c> and <see cref="PanelSpec.Open"/>.</summary>
public static class UiArgs
{
    /// <summary>A country by tag or id; "" or unknown: the player's (or -1 when observing).</summary>
    public static int Country(string arg)
    {
        var sim = Main.I.Sim;
        if (int.TryParse(arg, out int id) && id >= 0 && id < sim.State.Countries.Count) return id;
        var c = arg.Length > 0 ? sim.State.Countries.FirstOrDefault(x => x.Tag.Equals(arg, StringComparison.OrdinalIgnoreCase)) : null;
        return c?.Id ?? Main.I.Player;
    }
}

// ====================================================================== map modes

/// <summary>Groups of the map-mode bar, in its order (F1 to F6); a new string makes a new group after these.</summary>
public static class MapGroups
{
    public const string Political = "Political", Land = "Land", People = "People", Economy = "Economy", War = "War", Realm = "Realm";
    /// <summary>An older name: its modes are in People.</summary>
    public const string Health = People;
    public static readonly string[] Order = { Political, Land, People, Economy, War, Realm };
}

/// <summary>What, besides ownership, diplomacy and the focus country (which repaint every mode), repaints a map mode.</summary>
[Flags]
public enum MapDeps
{
    None = 0,
    /// <summary>Sim.EconomyVersion: the monthly economy (population, output, prices, harvests, trade).</summary>
    Economy = 1,
    /// <summary>Sim.CharacterVersion: births, deaths, successions.</summary>
    Characters = 2,
}

/// <summary>What a map mode's colour function may read besides the simulation.</summary>
public sealed class MapContext
{
    public Simulation Sim = null!;
    /// <summary>The country relation modes are drawn for: the player, the menu's pick, or the selected province's owner.</summary>
    public int Focus = -1;
    public int Player = -1;
    public int SelectedProvince = -1;
    /// <summary>The selected army, or null.</summary>
    public Army? Army;
}

/// <summary>
/// One map mode. <see cref="Color"/> is called for every land province when the map repaints (sea is drawn as water);
/// <see cref="Prepare"/> once before, for scales and tables. The map repaints when ownership, diplomacy or the focus
/// country change, when <see cref="Depends"/> says, and when <see cref="RepaintKey"/> changes.
/// </summary>
public sealed class MapModeSpec
{
    /// <summary>Unique id; also the <c>--mode=</c> name (any case).</summary>
    public required string Id;
    /// <summary>A topic of the in-game help: the legend shows a "?" that opens it (when a "help" panel is registered).</summary>
    public string HelpTopic = "";
    public required string Label;
    public string Group = MapGroups.Political;
    /// <summary>Place in the bar (and in its group).</summary>
    public int Order;
    /// <summary>Tooltip of its button.</summary>
    public string Tip = "";
    /// <summary>Key that selects it (Key.None for none).</summary>
    public Key Hotkey = Key.None;
    /// <summary>Colour of a land province.</summary>
    public required Func<MapContext, int, Color> Color;
    /// <summary>Called once per repaint before the colours (percentile scales, per-country tables).</summary>
    public Action<MapContext>? Prepare;
    public MapDeps Depends = MapDeps.None;
    /// <summary>Anything else that should repaint the mode when it changes (the selected army, a version counter, a picked good).</summary>
    public Func<Simulation, long>? RepaintKey;
    /// <summary>While time runs, repaint for a changed <see cref="RepaintKey"/> at most once in this many days (0: at once).</summary>
    public int RepaintEveryDays;
    /// <summary>The legend, from the same numbers as the colours (drawn by the map-mode bar).</summary>
    public Func<MapContext, LegendSpec?>? Legend;
    /// <summary>A sub-choice shown above the bar while the mode is on (the trade good, a practice). Made once.</summary>
    public Func<Control>? Picker;
}

/// <summary>A key to a map mode: a gradient with its ends in units, or named swatches, or both.</summary>
public sealed class LegendSpec
{
    public string Title = "";
    /// <summary>Colour at 0..1 for a gradient; null for swatches only.</summary>
    public Func<double, Color>? Gradient;
    public string Low = "", High = "";
    public readonly List<(Color Color, string Label)> Swatches = new();
    public string Note = "";

    public static LegendSpec Scale(string title, Func<double, Color> gradient, string low, string high, string note = "") =>
        new() { Title = title, Gradient = gradient, Low = low, High = high, Note = note };

    public static LegendSpec Keys(string title, params (Color Color, string Label)[] items)
    {
        var l = new LegendSpec { Title = title };
        l.Swatches.AddRange(items);
        return l;
    }
}

/// <summary>A node drawn with the map (in map coordinates, above the provinces and rivers, below the labels): trade lines, sea lanes.</summary>
public sealed class MapLayerSpec
{
    public required string Id;
    public int Order;
    public required Func<Node2D> Create;
}

// ====================================================================== panel sections

/// <summary>Where a section is shown, and what its <see cref="SectionContext.Id"/> is: a province, a country, an army
/// (army panel, below attrition), or the country war would be declared on (declare-war dialog, above the buttons).</summary>
/// <summary>Where a section is shown. <see cref="View"/>: a module's own view (a war council, a settlement), named by
/// <see cref="SectionSpec.View"/>, which other modules can add sections to; the view hosts them with
/// <c>new SectionView(SectionHost.View, signature, "&lt;view id&gt;")</c>.</summary>
public enum SectionHost { Province, Country, Army, DeclareWar, View }

/// <summary>
/// Tabs of the province and country panels; a section names the one it belongs to. The panels show their own tabs
/// first, in this order, then any other tab a section names (a new string makes a new tab).
/// </summary>
public static class Tabs
{
    // Both panels.
    public const string Overview = "Overview", Military = "Military";
    // Province panel: Overview, People, Economy, Holders, Food and health, Military.
    public const string People = "People", Economy = "Economy", Holders = "Holders", Food = "Food and health";
    // Country panel: Overview, Realm, Finance, Diplomacy, Military.
    public const string Realm = "Realm", Finance = "Finance", Diplomacy = "Diplomacy";
    // Older names, so code written against them still builds; they land in these tabs.
    public const string Land = Food, Health = Food, Trade = Economy, Army = Military, Policies = Overview;

    public static readonly string[] Province = { Overview, People, Economy, Holders, Food, Military };
    public static readonly string[] Country = { Overview, Realm, Finance, Diplomacy, Military };
}

/// <summary>What a section is built for (a province, country, army or war target, by <see cref="SectionHost"/>), seen by the player.</summary>
public readonly record struct SectionContext(Simulation Sim, int Id, int Player)
{
    /// <summary>The province (province host).</summary>
    public ProvinceState Province => Sim.State.Provinces[Id];
    public bool Sea => Sim.Map.Provinces[Id].Sea;
    /// <summary>Owner of the province, or the country itself (country host).</summary>
    public int Owner(SectionHost host) => host == SectionHost.Province ? Sim.State.Provinces[Id].Owner : Id;
}

/// <summary>
/// A part of the province or country panel. <see cref="Build"/> adds controls to the column it is given (an empty
/// column is not shown); the host draws a rule above it when <see cref="Separator"/> is set.
/// </summary>
public sealed class SectionSpec
{
    /// <summary>A topic of the in-game help: the host shows a "?" at the section's top right that opens it (when a "help" panel is registered).</summary>
    public string HelpTopic = "";
    public required string Id;
    public SectionHost Host = SectionHost.Province;
    /// <summary>For <see cref="SectionHost.View"/>: the id of the view the section belongs to.</summary>
    public string View = "";
    public string Tab = Tabs.Overview;
    /// <summary>Place in the panel, top to bottom.</summary>
    public int Order;
    /// <summary>A rule above it; false when it continues the section before it.</summary>
    public bool Separator = true;
    /// <summary>Province host: shown for land provinces, sea zones, or both.</summary>
    public bool OnLand = true, OnSea;
    /// <summary>Shown only when this is true (null: always).</summary>
    public Func<SectionContext, bool>? Visible;
    public required Action<VBoxContainer, SectionContext> Build;
    /// <summary>Rebuilt when this changes (null: the panel's own signature of economy, ownership, diplomacy, armies, treasury).</summary>
    public Func<SectionContext, long>? Signature;
}

// ====================================================================== panels

/// <summary>
/// Where a panel lives. Left (the selection: province or army) and Right (country, character, market, chronicle,
/// ledger) hold one panel each: opening one replaces the one there, and the dock manager (Docks.cs) places them so
/// they never overlap. Modal: over a dimmed screen, time stops. Free: the panel places itself.
/// </summary>
public enum Dock { Left, Right, BottomCentre, Modal, Screen, Free }

/// <summary>A slot for a panel's button in the top bar.</summary>
public enum TopBarSlot { None, Left, Right }

/// <summary>A node the HUD refreshes at its pace (a few times a second, when something changed).</summary>
public interface IHudPanel
{
    void Refresh();
}

/// <summary>
/// A side panel or dialog. A panel with <see cref="Create"/> is a node the HUD makes at start and refreshes when it
/// implements <see cref="IHudPanel"/>; a dialog has only <see cref="Open"/>. A panel with a <see cref="Button"/> gets a
/// top-bar button; with a <see cref="Key"/>, a key; with a <see cref="Flag"/>, an automation flag.
/// </summary>
public sealed class PanelSpec
{
    /// <summary>Unique id; also <c>--panel=id[:arg]</c>.</summary>
    public required string Id;
    public string Title = "";
    /// <summary>A topic of the in-game help: the hosts' panels (country, province) show a "?" in their header; other panels
    /// put <c>Widgets.HelpLink(topic)</c> in theirs. Opens the "help" panel when one is registered.</summary>
    public string HelpTopic = "";
    public Dock Dock = Dock.Right;
    /// <summary>Order of creation (later draws on top) and of top-bar buttons.</summary>
    public int Order;
    /// <summary>Width in a dock (0: all the room the other dock leaves).</summary>
    public int Width = 430;
    /// <summary>In a dock, as tall as its content rather than the full height.</summary>
    public bool FitHeight;
    /// <summary>The node, made once when the HUD starts.</summary>
    public Func<Control>? Create;
    /// <summary>Opens it; the argument comes from <c>--panel=id:arg</c> or the caller ("" for the default view).</summary>
    public Action<string>? Open;
    public Func<bool>? IsOpen;
    public Action? Close;
    /// <summary>What the button and key do (default: close if open, else open).</summary>
    public Action? Toggle;
    /// <summary>Esc closes it while it is open.</summary>
    public bool EscCloses = true;
    public Key Key = Key.None;
    public TopBarSlot Button = TopBarSlot.None;
    public string ButtonText = "";
    /// <summary>The button's text now, e.g. with a count (null: <see cref="ButtonText"/>).</summary>
    public Func<Simulation, int, string>? ButtonLabel;
    public string Tip = "";
    public Func<Simulation, int, string>? ButtonTip;
    /// <summary>The button shows only while playing a country.</summary>
    public bool PlayerOnly = true;
    /// <summary>Automation: <c>--flag[=value]</c> opens it with the value once the game runs.</summary>
    public string? Flag;
    /// <summary>The node once made (panels with <see cref="Create"/>).</summary>
    public Control? Node;

    public void DoToggle()
    {
        if (Toggle != null) Toggle();
        else if (IsOpen?.Invoke() == true) Close?.Invoke();
        else Open?.Invoke("");
    }
}

// ====================================================================== alerts

public enum Severity { Info, Warning, Urgent }

public enum TargetKind { None, Province, Country, Army, Character, War, Panel }

/// <summary>Something a line of text can lead to: a province, country, army, character, war or panel.</summary>
public readonly record struct UiTarget(TargetKind Kind, int Id = -1, string Panel = "")
{
    public static UiTarget Province(int p) => new(TargetKind.Province, p);
    public static UiTarget Country(int c) => new(TargetKind.Country, c);
    public static UiTarget Army(int a) => new(TargetKind.Army, a);
    public static UiTarget Character(int c) => new(TargetKind.Character, c);
    public static UiTarget War(int w) => new(TargetKind.War, w);
    public static UiTarget OpenPanel(string id, string arg = "") => new(TargetKind.Panel, -1, id + (arg.Length > 0 ? ":" + arg : ""));

    /// <summary>Shows it: selects and centres a province or army, opens a country's panel, a character, a war's peace dialog, a panel.</summary>
    public void Go()
    {
        var main = Main.I;
        if (main.Sim == null) return;
        switch (Kind)
        {
            case TargetKind.Province: ChronicleUi.JumpToProvince(Id); break;
            case TargetKind.Country: if (Id >= 0) main.Hud.Country.Open(Id); break;
            case TargetKind.Army:
                var a = main.Sim.FindArmy(Id);
                if (a == null) break;
                ChronicleUi.JumpToProvince(a.Location);
                main.SelectArmy(Id);
                break;
            case TargetKind.Character: ChronicleUi.ShowCharacter(Id); break;
            case TargetKind.War: if (main.Sim.FindWar(Id) != null) WarDialogs.Peace(Id); break;
            case TargetKind.Panel:
                int colon = Panel.IndexOf(':');
                UiRegistry.I.Open(colon < 0 ? Panel : Panel[..colon], colon < 0 ? "" : Panel[(colon + 1)..]);
                break;
        }
    }
}

/// <summary>One thing that wants the player's attention now (a call to arms, a loan falling due, a hungry army).</summary>
public sealed record Alert(string Text, Severity Severity = Severity.Warning)
{
    /// <summary>Stable identity across collections (to collapse, dismiss or pause once), e.g. "call:12".</summary>
    public string Key { get; init; } = "";
    public string Tip { get; init; } = "";
    /// <summary>Time stops when it first appears, unless the player switched that off for its source.</summary>
    public bool PauseByDefault { get; init; }
    public UiTarget Jump { get; init; }
}

/// <summary>A system's alerts for the player, collected when the HUD refreshes.</summary>
public sealed class AlertSource
{
    public required string Id;
    /// <summary>Name of the kind in settings ("Calls to arms").</summary>
    public string Label = "";
    /// <summary>Place in the alert strip: 0 is the first slot (the inbox of questions put to the player), then by
    /// severity; between equals, by Order.</summary>
    public int Order = 100;
    public required Func<Simulation, int, IEnumerable<Alert>> Collect;
}
