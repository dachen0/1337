# Adding UI: map modes, panel sections, panels, alerts

**Rule: new UI goes in its own file** (`game/src/UI/<System>Ui.cs` or `<System>Panel.cs`) and joins the HUD through
`game/src/UI/UiRegistry.cs`. Do not edit `Hud.cs`, `TopBar.cs`, `MapModeBar.cs`, `MapView.cs`, `ProvincePanel.cs` or
`Main.cs` to add a mode, section, panel, key or flag. A file joins by one method, found at start-up by its attribute:

`[UiModule] static void Register(UiRegistry r) { r.MapMode(...); r.Section(...); r.Panel(...); r.Alerts(...); }`

**Map mode** (`DiseasePanel.cs`). `Color` is called per land province on each repaint (`Prepare` once before, for
scales). The map repaints on ownership, diplomacy and focus changes, plus `Depends` and changes of `RepaintKey`. The
id is also `--mode=<id>`; groups are in `MapGroups`; give it a `Legend` built from the same numbers as the colours.

```csharp
r.MapMode(new MapModeSpec
{
    Id = "Disease", Label = "Disease", Group = MapGroups.Health, Order = 100, Depends = MapDeps.Economy,
    Tip = "Epidemics: red where an outbreak is running, darker the more people are sick; ...",
    RepaintKey = s => s.DiseaseVersion, RepaintEveryDays = 3,
    Color = (x, p) => MapColor(x.Sim, p),
});
```

A sub-choice is `Picker = () => new MyBar()` (see `TradeBar`); map lines are `r.MapLayer(new MapLayerSpec {...})`.

**Province or country section** (`TradeUi.cs`). `Build` adds controls to the column it gets; an empty column is not
shown, and the host draws the rule above it (`Separator = false` continues the section before). Pick a tab from
`Tabs` (a new string makes a new tab after the panel's own) and an `Order` among the core ones: Overview (terrain 100,
economy 200, owner 1000), People (pops 500, jobs 700), Economy (buildings 350, market 400), Holders (holder 210), Food
and health (geography 110, food 300, disease 600), Military (siege 220, campaign 230, recruiting 900). Other hosts: `SectionHost.Country` (the country panel, `x.Id` the country: tabs Overview, Realm,
Finance, Diplomacy, Military; see `CountrySections.cs`), `SectionHost.Army` (army panel, `x.Id` the army) and
`SectionHost.DeclareWar` (declare-war dialog, `x.Id` the target). Each section is rebuilt only when its `Signature`
changes (else the host's default: the month and the sim's versions), so tooltips stay open.

```csharp
r.Section(new SectionSpec
{
    Id = "market", Tab = Tabs.Economy, Order = 400,
    Visible = x => x.Sim.MarketsOn,                       // optional
    Build = (body, x) => AddProvinceRows(body, x.Sim, x.Id, x.Player),
    Signature = x => x.Sim.EconomyVersion,                // optional: rebuild when this changes
});
```

**Panel with a top-bar button** (`ChronicleUi.cs`). `Create` makes a node the HUD hosts (refreshed if it implements
`IHudPanel`); a dialog has only `Open`. `Key`, `Flag` (`--chronicle=entries`) and `--panel=<id>:<arg>` come free;
`ButtonLabel` and `ButtonTip` update the button (a count, a warning). Docks: `Dock.Left` (the selection: province,
army) and `Dock.Right` (country, character, market, chronicle, ledger) hold one panel each; opening one closes the one
there, `Docks.cs` places it (give `Width`; 0 takes the room left) and Esc closes the newest. `Dock.Modal` is for
dialogs (`Main.I.Hud.OpenModal`).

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

**Alert source** (`DiplomacyPanel.cs`). Collected for the player when the HUD refreshes; `Key` is a stable identity,
`Jump` where a click leads (`UiTarget.Province(p)`, `.Country(c)`, `.Army(a)`, `.Character(c)`, `.War(w)`,
`.OpenPanel(id, arg)`; `target.Go()` follows it).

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

**Proof.** Build (`dotnet build game/Project1337.csproj`), then take a screenshot with your mode or panel open and look
at it with the Read tool; Godot's output must have no `ERROR` (a section that throws shows its error in the panel):

`$GODOT --rendering-method forward_plus --path game -- --seed=1 --play=VAE --days=30 --mode=disease --panel=chronicle:entries
--select=capital --panel-scroll=600 --screenshot=$SCRATCH/shots/x.png --frames=60`; also `--world=earth`, `--tip=x,y`
(prints that tooltip), `--clicks=x,y|x,y`. Duplicate ids are refused with an error in the output.
