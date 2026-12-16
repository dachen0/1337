# Adding UI: map modes, panel sections, country tabs, panels, alerts

**Rule: new UI goes in its own file** (`game/src/UI/<System>Ui.cs` or `<System>Panel.cs`) and joins the HUD through
`game/src/UI/UiRegistry.cs`. Do not edit `Hud.cs`, `TopBar.cs`, `MapModeBar.cs`, `MapView.cs`, `ProvincePanel.cs`,
`CountryPanel.cs`, `Docks.cs` or `Main.cs` to add a mode, section, tab, panel, key or flag. A file joins by one
method, found at start-up by its attribute:

`[UiModule] static void Register(UiRegistry r) { r.MapMode(...); r.Section(...); r.Panel(...); r.Alerts(...); }`

Shared widgets are in `Widgets.cs`: `Widgets.Grid`, `StatRow` (label, value, breakdown tooltip), `Header`, `Link`,
`ProvinceLink`, `CountryLink`, `CharacterLink`, `Tabs`, and `SortableTable`. Every number gets a tooltip that says why.

## 1. A map mode with a legend (`DiseasePanel.cs`)

`Color` runs per land province on each repaint (`Prepare` once before, for scales). The map repaints on ownership,
diplomacy and focus, plus `Depends` and changes of `RepaintKey`. The mode joins a group of the bar (`MapGroups`:
Political, Land, People, Economy, War, Realm; F1-F6 pick a group, again for the next mode; a new string makes a new
group). `Tip` shows on hover; `Legend` is drawn bottom left: build it from the same function as the colours.

```csharp
r.MapMode(new MapModeSpec
{
    Id = "Disease", Label = "Disease", Group = MapGroups.People, Order = 100, Depends = MapDeps.Economy,
    Tip = "Epidemics: red where an outbreak is running, darker the more people are sick.",
    RepaintKey = s => s.DiseaseVersion, RepaintEveryDays = 3,
    Color = (x, p) => MapColor(x.Sim, p),
    Legend = x => LegendSpec.Scale("Sick", Shade, "none", "a third"),   // Shade(double 0..1) is what MapColor uses
});
```

`--mode=Disease` opens it. A sub-choice is `Picker = () => new MyBar()` (`TradeBar`); lines are `r.MapLayer(...)`.

## 2. A province section in a tab (`TradeUi.cs`)

`Build` fills the column it gets; an empty column is not shown; the host draws the rule above it (`Separator = false`
joins the section before). Tabs (`Tabs`): Overview (terrain 100, economy 200, owner 1000), People (pops 500, jobs
700), Economy (buildings 350, market 400), Holders (holder 210), Food and health (geography 110, food 300, disease
600), Military (siege 220, campaign 230, recruiting 900). A new string makes a new tab. A section is rebuilt only when
its `Signature` changes (else the month and the sim's versions), so its tooltips stay open while time runs.

```csharp
r.Section(new SectionSpec
{
    Id = "market", Tab = Tabs.Economy, Order = 400,
    Visible = x => x.Sim.MarketsOn,                       // optional
    Build = (body, x) => AddProvinceRows(body, x.Sim, x.Id, x.Player),
    Signature = x => x.Sim.EconomyVersion,                // optional
});
```

`--panel=province::economy` opens the capital on that tab (a prefix is enough).

## 3. A country tab (`CountrySections.cs`, `RealmPanel.cs`)

The country panel shows any realm (`x.Id`; `x.Player` is who looks): tabs Overview, Realm, Finance, Diplomacy,
Military, then any tab a `SectionHost.Country` section names. Commands go through `Main.I.Do(cmd)`; the open tab is
rebuilt after each. Other hosts: `SectionHost.Army` (army panel, `x.Id` the army), `SectionHost.DeclareWar`.

```csharp
r.Section(new SectionSpec
{
    Id = "church", Host = SectionHost.Country, Tab = "Church", Order = 100,   // a new tab after Military
    Visible = x => x.Sim.C(x.Id).Alive,
    Build = (body, x) => { body.AddChild(Widgets.Header("Bishoprics")); /* ... */ },
    Signature = x => x.Sim.State.Day / 30,                // or your system's version counter
});
```

`--panel=country:<tag>:<tab>` opens it (`--panel=country::church` for the player).

## 4. A panel with a top-bar button (`ChronicleUi.cs`)

`Create` makes a node the HUD hosts (refreshed if it implements `IHudPanel`); a dialog has only `Open`. `Key`,
`Flag` (`--chronicle=entries`) and `--panel=<id>:<arg>` come free; `ButtonLabel` and `ButtonTip` update the button.
Buttons that do not fit the bar go in its "More" menu, in order. Docks: `Dock.Left` (the selection: province, army)
and `Dock.Right` (country, character, market, chronicle, ledger) hold one panel each; opening one closes the one
there, `Docks.cs` places it (`Width`; 0 takes the room left) and Esc closes the newest. `Dock.Modal` is for dialogs
(`Main.I.Hud.OpenModal`). A button that only opens a country tab: `Toggle = () => CountryPanel.I.Open(pc, "Church", toggle: true)`.

```csharp
r.Panel(new PanelSpec
{
    Id = "chronicle", Title = "Chronicle", Dock = Dock.Right, Order = 60, Width = 700, PlayerOnly = false,
    Open = how => Chronicle.Open(how),
    IsOpen = () => ChronicleOpen, Close = () => chronicle!.Visible = false, Toggle = ToggleChronicle,
    Key = Key.C, Flag = "chronicle", Button = TopBarSlot.Right, ButtonText = "Chronicle",
    Tip = "The annals of your realm and of the world, and every recorded happening. (C)",
});
```

## 5. An alert that opens a panel (`DiplomacyPanel.cs`)

Shown in the strip under the top bar (`AlertStrip.cs`), collected when a day passes or after a command. `Text` is a
short label (no icon), `Tip` says why and what to do, `Jump` is where a click leads (`UiTarget.Province(p)`,
`.Country(c)`, `.Army(a)`, `.Character(c)`, `.War(w)`, `.OpenPanel(id, arg)`, e.g. `OpenPanel("country", ":Finance")`
or `OpenPanel("realm", "VAE:12")`). `Key` is a stable identity (a right-click puts it aside until its text changes).
Order: sources with `Order = 0` first (the inbox), then urgent, warning, info. More examples: `CoreAlerts.cs`.

```csharp
r.Alerts(new AlertSource
{
    Id = "calls", Label = "Calls to arms",
    Collect = (sim, pc) => sim.State.Diplomacy.Calls.Where(c => c.Called == pc).Select(c => new Alert(
        $"{sim.CountryName(c.Caller)} calls us to the {sim.FindWar(c.WarId)?.Name ?? "war"}", Severity.Urgent)
    {
        Key = $"call:{c.WarId}", PauseByDefault = true, Jump = UiTarget.OpenPanel("diplomacy"),
    }),
});
```

## Proof

Build (`dotnet build game/Project1337.csproj`), take screenshots at both sizes with your mode or panel open, and look
at them with the Read tool; Godot's output must have no `ERROR` (a section that throws shows its error in the panel):

`$GODOT --rendering-method forward_plus --resolution 1280x720 --path game -- --seed=1 --play=VAE --days=30
--mode=disease --flyout=people --panel=country::finance --screenshot=$SCRATCH/shots/x.png --frames=60`; also
`--world=earth --play=ENG`, `--tip=x,y` with `--frames=150` (prints that tooltip), `--clicks=x,y|x,y`. Duplicate ids
are refused with an error in the output.
