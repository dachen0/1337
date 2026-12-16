# The sea: fleets, transport, sea supply, blockade, raids, piracy and naval battle (PLAN.md §5.6)

Status: design (RD2). Research: `docs/research/sea.md`. Builds on campaigning (`sim/Systems/Campaign.cs`), armies by
source, the realm (compliance), jobs (burgher output) and G1 (harbours).

## Goal

Crowns had almost no navies. They arrested merchant ships, which emptied the ports, hired galleys by the month and kept
a few royal ships. Fleets carried armies at a real capacity, in season, after weeks waiting for wind. Nobody owned a
sea, and fleets met mostly at ports. Raids, piracy and blockade cost trade. Nothing is scripted (pillar 7), and the
crown commands only what it holds or pays for (§5.1).

## Model

**Ports and shipping.**
- A port is a coastal province (`ProvinceDef.Coastal`; 767 of 3,515) with a harbour. Until G1 merges, use burghers
  ≥ `port_min_burghers` instead.
- `Shipping` (tons) moves toward burghers (k) × 100 × harbour at 5% of the gap a year. The 100 is [calc] from England:
  about 70,000 t and 700,000 burghers.
- Wrecks, capture and fire remove tons. Mariners = tons ÷ 3.3.

**Fleets are assembled.** A `Fleet` is a list of ship lots, each with a kind and a source.
- **Arrested.** `ArrestShipsCmd(country, musterPort, tons)` draws from the realm's ports, nearest first.
  - Ships arrive after 30 days plus their sailing time, so a great arrest takes 1–3 months. The research says 2–9
    months; raise `arrest_notice_days` if runs come out too fast.
  - Yield is × crown grip, or × the lord's compliance in a lord's port.
  - From the day of arrest the crown pays mariners 3d a day, about 0.0032 gold per ton-month. Owners are unpaid;
    paying them per ton is a later reform.
  - While the ships are held, the home port's sea trade falls by the held share, and a burgher satisfaction term grows
    with the months held.
  - `ReleaseShipsCmd` sends the lots home.
- **Royal.** `BuildShipCmd` in a crown port.
  - A cog costs 14 gold and takes 12 months. A galley costs 6 gold and takes 6 months, and needs an `arsenal`.
  - Laid up, a ship costs 1% of its value a month and takes 30 days to recommission: the Clos des Galées had "no
    permanent crews."
- **Hired galleys.** Squadrons are offered like hired companies by realms with an arsenal.
  - 3.9 gold per galley-month (Doria's 900 florins), 3 months minimum, paid by a `FleetPay` event.
  - Unpaid squadrons go home and raise piracy on the way.
- **Service.** A town charter makes a port's first 15 days free (later).

**Ship kinds** (`data/common/ships`):
- `cog`: 80 t, height 1.3.
- `galley`: crew 200 with 30 marines. It carries 200 men on legs of 2 days or less, holds water for 7 days, and gets
  +30% in calm or shallow water.

**Embark, sail, land.**
- Capacity is cog tons ÷ `tons_per_soldier` (4, horses included) plus the galley allowance.
- `EmbarkCmd` loads 2,000 men a day × harbour. The army eats the port's supply while it waits. After 14 days aboard
  its camp disease doubles.
- `MoveFleetCmd` paths over sea zones at 75 km a day, and each day it moves with `sail_chance[month]` (0.85 summer,
  0.4 winter).
- At sea a fleet loses `storm_loss[month]` of its hulls (0.0005 a day in summer, 0.006 in winter; galleys × 3).
- Galleys more than 7 days from a port lose 3% of their crew a day.
- `DisembarkCmd` takes 3 days in a port and 6 on a beach, and defenders get a landing bonus.

**Control of the sea is a contest.**
- Each sea zone keeps its two strongest presences: the fighting strength of patrolling, blockading or troop-carrying
  fleets, with a memory that halves every 15 days.
- A leader with at least 2× the rival's presence (and at least `min_command`) **commands** the zone. Command blocks the
  enemy's sea supply and resupply through the zone and suppresses piracy. It fades once the fleets leave.
- **Contact.** Hostile fleets in the same zone meet each day with chance 0.05, × 3 if the searcher patrols, × 3 in a
  strait. Sailing into a port that holds enemy ships always means battle (Sluys, La Rochelle).

**Naval battle** takes the shape of `BattleRound` (dice, casualties, morale) and is usually over in a day.
- Strength = fighters (marines, soldiers aboard, 0.3 × mariners) × kind factor × commander.
- The side that breaks loses `clamp(0.3 + 0.6 × margin, 0.3, 1)` of its hulls, mostly captured as prize lots.
- Of the men on lost ships, half die and a quarter are taken (ransom hook). Embarked soldiers share their ships' fate.
- The winner loses about 3% of its hulls.

**Sea supply.** `FriendlySea` becomes `SeaSupplyRoute(p, country)`: an unblockaded friendly port within 10 days by sea,
through zones the enemy does not command. The amount `SupplySeaMen × (1 − 0.6 × winter)` stays.

**Blockade.**
- A besieged port is resupplied, and does not starve, while its controller has a sea route to it.
- A blockading fleet needs at least 1.5× the defender's presence next door. Its efficiency is e = min(1, ratio ÷ 3) ×
  (0.5 + 0.5 × cog share) × (1 − 0.5 × winter).
- Each month a relief gets in with chance 1 − e and resets the garrison's stores.
- Galley-only blockades lapse more than 2 days from base, and in winter. (Calais took in 1,000 tons until a fort
  closed the harbour.)

**Raids.** A fleet set to Raid lands its fighters for 1–3 days.
- It applies the existing raid devastation and plunder.
- It burns 0.2 of the port's shipping a day and lowers burgher satisfaction.
- The holder gains a grievance against the crown.
- It re-embarks when an army approaches.

**Piracy** per zone moves monthly toward:

```
0.05
+ 0.15 per war among countries with ports on the zone (cap 0.3)
+ a pulse from unpaid or discharged seamen (decays over a year)
+ 0.1 × the share of the coast under weak grip
− patrol presence
```

Sea trade is × (1 − 0.3 × Piracy), and crossing transports run a small risk.

## UI

- **Fleet panel:** lots by source, capacity, embarked armies, days held, cost breakdown, water, storm risk, stance.
- **Province panel, port section:** shipping, held, piracy, blockade.
- **Map mode "Sea":** zone leader, contested zones, piracy.
- **Dialogs:** arrest (showing the trade cost per port), hire galleys, build ship.

## AI

**Monthly.**
- Plan an expedition when a war enemy has no land route, or the sea route takes under half the land days.
  - Use the own port near the army with the most shipping.
  - Arrest the army's tons plus 20%, only if 3 months' wages stay under 25% of income.
  - Sail from March to August.
- Release arrested ships once the army is ashore.
- Hire or commission galleys to patrol after raids or when enemy fleets are near.
- Raid when `Outmatched()` on land.
- Blockade a besieged port that is being resupplied.
- Lay up ships in winter.

**Daily.** Route troop fleets around commanded zones, and water the galleys.

## Calibration targets

- 12,000 men need about 48,000 t (about 600 ships), 1–3 months to assemble, and about 170 gold a month, around 40% of an
  English-sized war revenue.
- A great arrest takes 50–80% of a realm's tonnage. Constant arrest wears tonnage down 5–10% a year.
- At least 90% of crossings meet no enemy. About one fleet battle per decade of naval war.
- Losers lose 30–100% of their hulls (median about 70%); winners lose 0–25%.
- Summer crossings lose under 1% to weather; a winter at sea loses a third to a half.
- An undefended coast facing galleys suffers 2–8 raids a year.
- War cuts a route's sea trade 50–90% in the worst years (Bordeaux −80%).

## Implementation notes

**State.**
- `GameState`: `List<Fleet> Fleets`, `NextFleetId`, `SeaZoneState[] SeaZones` (dense sea index built at load),
  `List<GalleyOffer> GalleyOffers`.
- `Fleet`: `Id`, `Owner`, `Location`, `Path`, `MoveProgress`, `List<ShipLot> Lots`, `List<int> Embarked`, `FleetStance
  Stance` (Transport, Patrol, Blockade, Raid), `Target`, `Morale`, `DaysFromWater`, `Commander`.
- `ShipLot`: `Kind`, `Source` (Arrested, Royal, Hired, Prize), `From`, `Hulls`, `Tons`, `Mariners`, `Since`.
- `SeaZoneState`: `Leader`, `LeaderPresence`, `Rival`, `RivalPresence`, `Piracy`, `SeamenPulse`.
- `ProvinceState`: `Shipping`, `ShippingHeld`. `Army`: `Fleet = -1`.
- `EventKind`: `FleetPay = 600`, `ArrestArrives = 601`.
- `data/common/defines/02_sea.json`. Bump `GameState.Version`.

**Changes to existing code.**
- Add `Run("fleets", DailyFleets)` after "movement" and `Run("sea", MonthlySea)` monthly.
- Embarked armies:
  - the `ArmiesAt` index skips them, so battles and sieges ignore them;
  - `MoveArmies`, `ReinforceArmies` and `DoMove` refuse them;
  - `DailyCampaign` gives them shipboard attrition and no foraging.
- `FriendlySea` becomes `SeaSupplyRoute`. `SiegeStarvation` returns 0 while the port is resupplied. Raids reuse
  `AddDevastation`.
- Extract `Disease.PortLinks` into a shared, cached `SeaRoutes` for fleets and disease.
- Add `SeaNeighbors(c)` for `Ai.ConsiderWar`. The fleet AI goes in a new `AiSea.cs`.
- Economy seams, as with `DevastationOutputFactor`: `SeaTradeFactor(p)` = (1 − held share) × (1 − piracy loss) ×
  (1 − e), and `SeaSatisfaction(p)`.
- Commands, appended: `ArrestShipsCmd`, `ReleaseShipsCmd`, `BuildShipCmd`, `HireGalleysCmd`, `MoveFleetCmd`,
  `EmbarkCmd`, `DisembarkCmd`, `SetFleetStanceCmd`, `MergeFleetsCmd`.

**Keeping it cheap.** Fleets number in the tens. Presence and contact are computed only where fleets are. Piracy and
shipping update monthly (456 zones, about 767 ports). Routes are cached Dijkstra over at most 1,223 nodes, with command
checked at query time. Target: under 0.05 ms a day.

**Tests.**
1. Capacity refusals name the shortfall.
2. The nearest ports arrive first; home trade falls by the held share and recovers on release.
3. Storm losses are at least 5× higher in January than in July over 1,000 seeded crossings; galleys out of water lose
   crew.
4. Sea supply disappears when the enemy commands the zone between.
5. A resupplied siege does not starve, a cog blockade starves it, and a galley blockade far from base lapses.
6. Naval battles are deterministic, the loser loses 30–100%, prizes transfer, and embarked men die with their
   transports.
7. Piracy rises in war and after unpaid galleys leave, and falls with patrols.
8. Save and reload mid-voyage gives the same hash.
9. On a two-island map the AI lands an army within 12 months.

## Version 1 and later

Version 1 is everything above. Later:
- letters of marque and reprisals;
- trade convoys (mude, wine fleets) with escort levies, after markets (RD3);
- paying owners per ton;
- town service and leagues (the Hanse);
- lords' ships;
- carracks and guns;
- timber;
- ransom of crews;
- delays for orders and news (RD5);
- rivers.

## Open questions

- Sea zones average 250 km across. Should G1 flag straits, or should zones be split?
- `tons_per_soldier` blends horses in. Should RD4's troop types replace it?
- Should arrests in lords' and towns' ports go through compliance or through objectives?
- Should each port have a mix of ship sizes? Merchants built small ships to dodge arrest.
- Should prizes go to the crown or the captors?
- Should galley cost vary by realm type, since crews were free, levied or unfree?

## As built

Code: `sim/State/Sea.cs` (state), `sim/Data/SeaDefines.cs` (defines, ship kinds, validation), `sim/Systems/Sea.cs`
(ports, shipping, command, supply, blockade, piracy, wages, indexes), `SeaFleets.cs` (commands, the daily fleet step,
landing, raids), `SeaBattle.cs` (contact and naval battle), `AiSea.cs` (the AI), `sim/Stats/SeaCollector.cs`
(plausibility), `tools/Cli/SeaReport.cs` (`run --sea`). Data: `common/ships/00_ships.json`,
`common/defines/03_sea.json`, the `arsenal` in `common/buildings/10_sea.json`. Front end: `game/src/Map/FleetLayer.cs`,
`game/src/UI/FleetPanel.cs`, `game/src/UI/SeaUi.cs`, all joined through the UI registry in `SeaUi.Register`: the
`Sea` map mode (ports by shipping, held ships and blockade; command and piracy at sea drawn by the fleet layer), the
`fleets` map layer (tokens, courses, clicks and right-click orders), the `fleet` panel (`--panel=fleet:<id|largest|demo|port>`),
the `port` section (ports and sea zones; arrest, hire, build), the `aboard` army section and the `sea` alerts (port
blockaded, enemy landing, raiders). Tests: `sim.tests/SeaTests.cs`.

**Switch.** `sea_enabled` (default true). Off, `GameState.Sea` stays null and is not saved, no system runs, commands
are refused, and every hook returns what it did before (`SeaSupplyRoute` falls back to `FriendlySea`, armies cross
only the map's straits), so games without the sea hash exactly as before. `SaveGame.FormatVersion` is unchanged.

**Shipping comes from the markets.** A port's merchant tonnage moves towards its sea loads (`port_loads_per_pop` × people
plus the filled jobs that carry by sea × their loads, the figure `Markets.cs` counts) × `tons_per_sea_load`. So the
ships the crown arrests are the ships that carry its trade, and one hook, `SeaCapacityFactor(port)` = (1 − held share)
× (1 − piracy loss) × (1 − blockade), multiplies the port's sea capacity at the one place `Markets.cs` computes it. It
is read from state that changes only with arrests, releases, monthly piracy and the daily blockade map, so it is cheap.
`tons_per_sea_load` is 250, which gives about 25 tons per thousand people world-wide against England's 15: the game's
armies are about 2.7 times the research's share of population (`war.army_share_war`), and shipping is scaled so that
a great arrest lifts an army of the game's size in the same proportion (a third to a half of the realm's ships for a
few thousand men). New games start with shipping at its target and draw no random numbers, so the 48 months of trade
`NewGame` plays first see no fleets, arrests or piracy events.

**Differences from the design above.**
- State lives in `GameState.Sea` (`SeaState`: fleets, ports, zones, offers, builds), not on provinces; `Army.Fleet` is
  0 ashore (fleet ids start at 1) and not written when 0. No event kinds are used: ships arrive by a day on each lot,
  and wages are paid monthly in `MonthlySea` through `CountryExpenses` (`FleetExpenses`).
- Arrest notice is 45 days drawn between 28 and 72, plus sailing; with the wait for a wind a great fleet gathers in
  about three months. `ArrestShipsCmd` has an `Armed` flag (a quarter of a soldier a ton as marines, paid as seamen)
  for blockades, patrols and raids.
- `ArrestCompliance(country, port)` is 1 until the realm's compliance lands; lords' and towns' ports arrest like the
  crown's.
- Contact is much rarer than the design's 0.05 a day: 0.004 a day × zone smallness × 3 in a strait × 3 if one side
  seeks battle (patrol or blockade) × 2 near a port or a landing × 0.5 when a weaker fleet not seeking battle keeps away.
  At 0.05 the AI's patrols and raiders met many times a year. Fleets in port fight only if the other side seeks battle.
- Naval battle: each side's strength × U(0.7, 1.3) (× 1.2 in port); within 8% it is a drawn day with small losses on
  both sides; otherwise the design's loser and winner losses, 75% of the loser's lost ships taken as `Prize` lots, the
  men aboard lost ships half killed and a quarter taken, morale and war score. The commander is not used yet.
- Water: galleys drink at any coast not held by an enemy, not only at friendly ports.
- Landings: an opposed landing sets the army's morale × `landing_morale`; the defenders get no separate bonus.
- Raids devastate `raid_devastation_daily` × the raiders' strength share a day (the land raid's rate is a month's),
  burn shipping, cost burghers' satisfaction and give war score.
- The AI raids not only when outmatched on land: a realm at war tries a raid a month with chance `ai_raid_chance`
  (always when outmatched), with hired galleys if any are on offer, else with 1,500 tons of armed ships of its own.
  It patrols against enemy fleets that blockade, raid or carry troops near its ports, and against a great enemy fleet
  gathering in port (holding its own coast's zone, not the enemy's port), but not against patrols, which would call
  each other out. It blockades a port it besieges only after half the garrison's stores are gone and only while ships
  feed it, and releases every idle fleet; it does not lay ships up for the winter.
- The AI's budget for an expedition's wages is `ai_fleet_income_share` of its monthly income plus its treasury over
  `ai_fleet_treasury_months` (6), rather than a quarter of income: with the realm's lords taking their share, crowns'
  monthly income alone no longer paid for a crossing.
- Wars across water: `Ai.ConsiderWar` also looks at `SeaNeighbours` (ports within `sea_neighbour_days`), counting at
  most `ai_sea_lift_factor` arrests' worth of its army against them and scoring the war × `ai_sea_war_factor`.
- Stranded armies (a province lost at peace with no land route home) are moved to the capital, or any province the
  realm controls, when the sea is on.
- `Disease.PortLinks` was not merged with the sea routes; the two still compute their own.

**Interfaces for the other systems.** All on `Simulation`:
- Markets: `SeaCapacityFactor(port, Breakdown?)` (the one hook), `SeaLoads(port)`, `ShippingTarget(port)`.
- Battles and sieges: `PortBlockaded(p)`, `BlockadeEfficiency(p)`, `BlockadeOf(p, zone, b)`, `SeaResupply(p)` (a
  besieged port its controller still feeds by sea), `LastSeaRelief(p)` (day of the last relief through a blockade;
  `SiegeStarvation` counts the garrison's stores from the later of the siege's start and this), `SeaSupplyRoute(p, c)`
  and `StraitClosed(c, a, b)`. A naval battle is in `SeaBattle.cs` and shares nothing with `BattleRound`.
- Know-how: `ShipbuildingDepth(port)` (interim: 1 with an arsenal, else harbour × min(1, burghers ÷ 2k), at most 0.9)
  scales royal ships' build time and gates galleys.
- Armies by source and the realm: `ArrestCompliance(country, port)` (interim 1), `ShippingAvailable(p)`,
  `ShippingArrested(p)`, `RealmShipping(c)`, `FleetExpenses(c, b)`, `SeaSatisfaction(p, class, b)`.
- Armies aboard: `Army.Fleet`, `FleetOf(army)`, `ArmiesAboard(fleet)`; `ArmiesAt` skips them, so battles, sieges,
  reinforcement and campaign supply ignore them.

**Calibration** (100 years, seeds 1-4, `plausibility`, `data/plausibility/50_sea.json`, after the realm merged): tons a
man landed 4.8 (target 3-6), ships per 1,000 men 61 (40-75), months from arrest to sailing 2.7 (1.5-9), an expedition
fleet's wages 76% of its crown's monthly revenue (15-80%; 33% before the realm cut crowns' income, the rest now comes
from the treasury), a great arrest 40% of the realm's ships (25-85%), the beaten fleet loses 54% of its ships (30-100%),
80% of them taken (50-95%), the winner 5% (0-15%), storms 0.6% of ships a week at sea in summer and 2.5% in winter
(ratio 4.6), 99% of landings unopposed (85-100%), a landing in 38% of wars across water (25-90%), and 3.9 naval battles
per decade of naval war (0.5-5; 0-3 battles a seed, so noisy). About 20 landings in enemy land, 110 raids and 110
arrests a century per seed, and 3 wars across water a decade.

**Performance.** 0.037 ms a simulated day for the sea on the 3,971-province map (30 years, `run --profile`): the AI's
sea strategy 0.024, the monthly sea 0.010 (0.29 ms a month), the daily fleet step 0.002 and the AI's fleet driving
0.001.

**Left for later.** Everything under "Version 1 and later"; lords' and towns' compliance in arrests; the commander in
naval battle; laying ships up for the winter; merging the disease's port links with the sea routes; galley blockades
lapsing away from base are in, but not the fort that closes a harbour.
