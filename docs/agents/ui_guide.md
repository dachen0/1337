# Adding UI: map modes, panel sections, country tabs, panels, alerts

**Rule: new UI goes in its own file** (`game/src/UI/<System>Ui.cs` or `<System>Panel.cs`) and joins the HUD through
`game/src/UI/UiRegistry.cs`. Do not edit `Hud.cs`, `TopBar.cs`, `MapModeBar.cs`, `MapView.cs`, `ProvincePanel.cs`,
`CountryPanel.cs`, `Docks.cs` or `Main.cs` to add a mode, section, tab, panel, key or flag. A file joins by one
method, found at start-up by its attribute:

`[UiModule] static void Register(UiRegistry r) { r.MapMode(...); r.Section(...); r.Panel(...); r.Alerts(...); }`

Shared widgets are in `Widgets.cs`: `Widgets.Grid`, `StatRow` (label, value, breakdown tooltip), `Header`, `Link`,
`ProvinceLink`, `CountryLink`, `CharacterLink`, `Tabs`, `SortableTable`, `HelpLink` and `Opinions` (several named
opinions side by side: a council's members on one question, `Widgets.Opinion(who, verdict, colour, reasons)` each).
Every number gets a tooltip that says why.

**Help.** `SectionSpec`, `MapModeSpec` and `PanelSpec` take `HelpTopic = "<topic id>"`: the hosts draw a small "?"
that opens the "help" panel on it (`--panel=help:<topic>`) at a section's top right, in a mode's legend and in the
country and province panels' headers; another panel puts `Widgets.HelpLink(topic)` in its own header. Nothing shows
until a "help" panel is registered.

## 1. A map mode with a legend (`DiseasePanel.cs`)

`Color` runs per land province on each repaint (`Prepare` once before, for scales). The map repaints on ownership,
diplomacy and focus, plus `Depends` and changes of `RepaintKey`. The mode joins a group of the bar (`MapGroups`:
Political, Land, People, Economy, War, Realm; F1-F6 pick a group, again for the next mode; a new string makes a new
group). `Tip` shows on hover of its button. `Legend` is drawn bottom left above the news (`MapLegend.cs`), rebuilt
with each repaint from the same `MapContext` (`Prepare` has run): a gradient (`LegendSpec.Scale(title, t => colour,
low, high, note)`, `t` from 0 to 1 along the bar), keys (`LegendSpec.Keys(title, (colour, name), ...)`; more than six
go in two columns), or both (`Swatches.Add(...)` on a scale). Build it from the function the colours use, never a copy.

```csharp
r.MapMode(new MapModeSpec
{
    Id = "Disease", Label = "Disease", Group = MapGroups.People, Order = 100, Depends = MapDeps.Economy,
    Tip = "Epidemics: red where an outbreak is running, darker the more people are sick.",
    RepaintKey = s => s.DiseaseVersion, RepaintEveryDays = 3,
    Color = (x, p) => MapColor(x.Sim, p),
    Legend = x =>
    {
        var l = LegendSpec.Keys("Epidemics", (Untouched, "untouched"), (Immune, "survivors immune"));
        foreach (var d in x.Sim.Data.Diseases.All) l.Swatches.Add((Ui.Rgb(d.Rgb), d.Name));
        return l;
    },
    // a scale: Legend = _ => LegendSpec.Scale("Devastation", Ravaged, "untouched", "stripped"),   // CampaignUi.cs
});
```

`--mode=Disease` opens it, `--flyout=people` keeps its group's flyout open. A sub-choice is `Picker = () => new MyBar()`
(`TradeBar`, `ClimateBar`), drawn above the mode bar; lines are `r.MapLayer(...)`.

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
there, `Docks.cs` places it (`Width`; 0 takes the room left) and Esc closes the newest. Give `IsOpen` and `Close`;
without them a panel made by `Create` counts as open while its node is visible and closes by hiding it. Do not
anchor or position a docked panel yourself: the dock does it. `Dock.Modal` is for dialogs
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

## 5. An alert that opens a panel (`CoreAlerts.cs`)

Shown in the strip under the top bar (`AlertStrip.cs`), collected when a day passes, when business arrives, or after
a command. The first slot is the realm's business (the "business" panel's button with its count); then sources with
`Order = 0`, then urgent, warning, info. `Text` is a short label with no icon (a long one shows up to its first colon,
without asides in brackets); `Tip` says why and what to do; `Jump` is where a click leads (`UiTarget.Province(p)`,
`.Country(c)`, `.Army(a)`, `.Character(c)`, `.War(w)`, `.OpenPanel(id, arg)`, e.g. `OpenPanel("country", ":Finance")`
or `OpenPanel("realm", "VAE:12")`); `Key` is a stable identity (a right-click puts it aside until its text changes).
**Prefer a checker in the simulation** (`sim/Systems/Alerts.cs`, `AlertCheckers.All`): BusinessUi.cs shows each as a
source and the player's pause rules apply to it. A UI source is for what the sim has no checker for:

```csharp
r.Alerts(new AlertSource
{
    Id = "lords", Label = "Lords about to rise", Order = 30,
    Collect = (sim, pc) => sim.LordsOf(pc).Select(id => sim.State.Realm.Lords[id]).Where(l => l.RestiveSince >= 0)
        .Select(l => new Alert($"{sim.HouseName(l.House)} aggrieved", Severity.Warning)   // in full: CoreAlerts.Lords
        {
            Key = $"lord:{l.Id}", Jump = UiTarget.OpenPanel("realm", $"{sim.C(pc).Tag}:{l.Id}"),
            Tip = $"{sim.LordName(l)}: loyalty {Ui.F(l.Loyalty, 0)}. Gifts and privileges raise it.",
        }),
});
```

## 6. A view of its own (the realm's business, a war council, a settlement, local government)

A view is a panel: `Dock.Right` (one at a time beside the selection; `Width` up to about 760) or `Dock.Screen` /
`Dock.Modal` for one that takes the map. Others extend it through the registry, not by editing it: the view hosts
`new SectionView(SectionHost.View, signature, "council")` (one per tab, `Show(sim, subject, player, tab)`), and any
module adds to it with `r.Section(new SectionSpec { Id = "muster", Host = SectionHost.View, View = "council",
Tab = "Armies", Build = ... })`. Alerts lead to it with `UiTarget.OpenPanel("council", arg)`; its top-bar button
comes with `Button`. A report in a view shows its source, its date and how sure it is (pillar 4): who told us, when,
and whether it is hearsay, an estimate or a count.

## Proof

Build (`dotnet build game/Project1337.csproj`), take screenshots at both sizes with your mode or panel open, and look
at them with the Read tool; Godot's output must have no `ERROR` (a section that throws shows its error in the panel):

`$GODOT --rendering-method forward_plus --resolution 1280x720 --path game -- --seed=1 --play=VAE --days=30
--mode=disease --flyout=people --panel=country::finance --screenshot=$SCRATCH/shots/x.png --frames=60`; also
`--business-demo` (business and alerts to fill the strip),
`--world=earth --play=ENG`, `--tip=x,y` with `--frames=150` (prints that tooltip), `--clicks=x,y|x,y`. Duplicate ids
are refused with an error in the output.
