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
