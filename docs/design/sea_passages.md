# Sea passages: who sails where

Status: stage 1 built (17 December), behind `sea_passages_enabled` (on; it takes effect only where the world has sea
data, `map/sea_climate.json`: the globe and stage-1 Earth; the generated world keeps the zone count). Research:
`docs/research/sea_passages.md`. Code: `sim/Systems/SeaPassages.cs`, `sim/Data/SeaPassageData.cs`,
`sim/Data/SeaPassageDefines.cs`, `data/common/sea_traditions/00_traditions.json`, `data/common/defines/08_sea_passages.json`;
the check `sim/Systems/SeaPassageChecks.cs` with `worlds/earth/src/sea_passages_1337.json`; the CLI
`p1337 sea-passages stats | check | trade | port | reach | steps` (`tools/Cli/SeaPassagesReport.cs`); the mod
`sea_passages_off`.

## 1. The rule

**No link exists because two zones are near; it exists because someone's ships can go and come back.**

A passage between two ports is open to a seafaring tradition if:

1. **The ship.** The tradition is held by a people at either port (§3), and the port's harbour is good enough for its
   ships (`min_harbour`: the junk, cog and round ship need shelter).
2. **The month.** In some month of its season (`months`) its ships can sail from one port to the other within its
   voyage days (`voyage_days`), by that month's wind and current in each zone. A step from one zone to the next takes
   the distance between their centres over the speed made good: the tradition's km a day with the wind fair, on the
   beam, or foul (interpolated by the angle between the heading and the wind), drawn towards its speed in variable
   airs by how steady the wind is (the sea data's strength, read as steadiness: 0.75 trades, 0.8 westerlies, 0.85–1.0
   monsoon peaks and the roaring forties), plus the current along the heading (half of it for coasting craft, which
   keep inshore of the stream). A step the ship cannot make (under a quarter of its calm speed) is closed.
3. **Water.** Never more than its days at sea (`days_at_sea`) since water. A zone off a coast that gives water (rain
   at least `sea_passage_water_rain_mm` a year, a river, or a town; not a desert shore of herders) starts the count
   again; along a shore that gives water at both ends the ship waters as it goes; between two such shores only the
   water between them counts.
4. **The pilots' art.** Never longer out of reach of land than its pilots go (`offshore_days`; none for the knarr, the
   sewn ship, the junk, the jong, the voyaging canoe and the proa). A zone's shore is split into sides, stretches of
   land a boat can follow or see across (land neighbours, or shores at most `sea_passage_sight_km` apart); a zone with
   two sides is a crossing (the Timor Sea between Timor and the Kimberley), and a ship that comes in by one side and
   leaves by another has crossed the gap between them out of reach of land. A step between zones whose shores are
   farther apart than sight is open water over the gap; a step into a zone that touches no land is open sea, counted
   until the ship is off a coast again.
5. **Ice and gales.** A zone is closed in a month when its ice cover is over `sea_passage_ice_closed`, or its wind is
   stronger than the tradition's `max_wind` (the south-west monsoon's height closes the Malabar coast to the sewn
   ships; the roaring forties close everything).
6. **A way home.** The same tradition can sail back, leaving in the month of arrival or any later one, and be home
   within the year (`sea_passage_year_days`). The months may differ (out on the north-east monsoon, home on the
   south-west); the wait at the far port counts.
7. **A port.** Both ports have people at the start, and a shore the ships can use (§3).
8. **Knowing.** The port's people know the far port: the seam for the known world, `PassageKnown(port, farPort)`
   in `SeaPassages.cs`, true for now (§5).

## 2. From passages to the markets' sea links

`Simulation.BuildNet` (`Markets.cs`) forms the markets' links. With sea passages on:

- **Ports need people.** A market's port is its best harbour among its provinces with people at the start
  (`PassagePeopled`); a market with none has no port and no sea link.
- **Links are runs.** For each market's port and each tradition held there, one search finds every zone and side its
  ships reach in one run out (and from which they reach it home), the best month each, within the voyage days
  (`LegsFrom`, cached by tradition and port for the game: it reads only the map, the sea data, the traditions and the
  start). Two markets are linked where the run reaches the far port out and home, and the far end passes §1.7–8. The
  link's days are the mean of the best month out and the best month home; its km the distance sailed.
- **A port on the way.** A link A–B is left out where some port C, nearer to both, makes A–C–B within
  `sea_passage_call_detour` (1.2) of A–B: the ship calls there, and the markets trade through it.

The check (`SeaPassage(from, to)`) runs the passage itself month by month with waiting, watering and the way home
(the label search `Voyage`), and is what `sea-passages check` and the test read. A passage the check finds open is
usually also a link or a chain of links; a link is a passage in one run.

Changed in `Markets.cs`: `BuildNet` only, two lines (the port loop's `PassagePeopled`, and the sea block calling
`SeaLinksFromPassages` when `SeaPassagesOn`). The zone-count block is unchanged and still runs where passages are off.

## 3. Who sails: traditions held by peoples

- **Twenty traditions** (`data/common/sea_traditions`): the Mediterranean galley and round ship, the cog, the knarr,
  the galleys of the Isles, the sewn ship, the junk, the ships of Korea and Japan, the jong, the outrigger canoe, the
  Polynesian voyaging canoe, the island canoe (Hawaii, Aotearoa, Rapa Nui: cut off), the Micronesian proa, the Maya
  canoe, the Antillean canoe, the balsa raft, the skin boat, the Ainu boat, the north-west coast canoe, and boats of
  the coast (the default, held by every people at a port that holds none of the others, except a few with none at
  sea). Their figures, with the evidence and the estimates marked, are in the research note.
- **Held by peoples.** A province's peoples hold the traditions listed for their culture, where the culture is at
  least `sea_passage_culture_share` of its people or of its burghers (the Genoese of Caffa) at the start.
- **Merchant ships go where someone trades.** A merchant tradition (`merchant`) sails to a market whose town, or a
  market next to it by land or river within `sea_passage_town_days`, is a town (burghers at least
  `sea_passage_town_share` of the people at the start: the Neva's mouth for Novgorod), or to a people who hold a
  merchant tradition themselves. Not to the Sea of Okhotsk, Arnhem Land or the Innu.
- **The others go among their own, and to neighbours.** As far as their voyages go to ports whose people hold the
  same tradition (Tonga to Samoa, Fiji and Uvea; the Carolinians among the Carolines); to other peoples only within
  `sea_passage_stranger_days` (5) each way (the Kiwai and the Torres Strait islanders, Rennell and Guadalcanal, the
  Aleutian passes); not the Chamorro to Japan, nor the Carolinians to Australia, 20 to 30 days out.

**The seam for know-how** (`technique.md`, `Technique*.cs`): a tradition is held per province, read only through
`SeaTraditionsAt(p)` (a bit mask over `SeaTraditions`). The spread is not built. When it is, traditions become
practices that travel with people, as know-how does (a holder, a level, learnt by contact and by migrants); then
`PassageWorld.Holds` becomes saved state with a version number, and the leg cache and the market network are keyed on
it (the network is rebuilt when the version moves, as it is now when a harbour is finished). Until then everything is
fixed at the start, so a loaded game and the one that ran on sail alike.

## 4. Ice, seasons and the sea data

`map/sea_climate.json` (the globe's from its seas file; Earth's built by `earthgen seas`, from the globe's
`src/map/seas.json` onto Earth's zones, as `worlds/earth/world.json` now says) gives per zone the wind's direction and
strength by month, the current in January and July, and ice by month. The prevailing winds come from the climate
code's belts (trades, westerlies, monsoons, polar easterlies) where `seas.json` gives none; the currents from
`seas.json` only in the south-west Indian Ocean, from the belts elsewhere. The months of the table are the calendar's,
so the southern hemisphere's winds are already its own; nothing here shifts seasons. Ice closes a zone in a month
when its cover is over `sea_passage_ice_closed` (0.5): the Baltic's Gulf of Bothnia and the White Sea in winter, the
Bering Strait outside summer.

## 5. The known world

Knowing that the far port exists belongs to the known world (`Knows(court, province)`, off). It will be asked in one
place: `PassageKnown(port, farPort)` in `SeaPassages.cs`, called where a link is formed, before it is added. When the
known world is on, the ask is whether the port's sailing community (the known world's communities) has the far port at
itinerary grade; it then reads saved state, and the network must be rebuilt when that answer changes (a version on the
known world's routes). The known world itself reads the market links (`MarketLinks`) and inherits the passages
without edits. Its "Chontal Maya know the Louisiana coast" overreach (known_world.md, the 1337 check) goes: the Maya
canoe's links from Xicalango are Tixchel, Tlalixcoyan and Tamiahua, the Gulf coast of Mexico. Its 1337 check is 68 of
68 with the horizons file as before; the derivation alone meets 37 (39 before): Norway's itinerary of L'Anse aux
Meadows (the zone count's 3,000 km links from Greenland and Iceland) goes, and the horizons file gives the report the
research asks; Genoa's rumours of Gáldar and Cairo now come from the file too.

## 6. What inherits, and what does not

- **Sea trade** (`Markets*.cs`): reads `Net().Links`; inherits.
- **Disease ships** (`DiseaseSailing.cs`, `SailedLinks`): the trade sailings read the sea links and their loads;
  inherit. The coasting share (`CoastalPorts`, from the geometric search) does not: it still sends a share of a
  port's ships to every port on the same or a neighbouring zone, weighted by people (an unpeopled coast gets almost
  nothing). For its owner: `CoastalPorts` could keep to ports with people (`PassagePeopled`) and to zones the port's
  tradition can enter that month; nothing else in disease needs to change.
- **The known world** (`KnownWorld*.cs`): reads `MarketLinks`; inherits.
- **SeaFleets** (`SeaFleets.cs`): unchanged except `MonthIndex`, which now shifts the season by the hemisphere only
  under `geo_season_by_place` (`SeasonShiftMonths`). The globe has it on (no change); on the generated world and Earth
  it is off, so fleets in southern zones there now read the calendar month: the generated world's 20-year hash
  (seed 1) moves from `4FD17AA9728E9A4F` to `4B850A3F2B3CF361`; its start hash and every test pin stay.

## 7. Saving and determinism

Nothing is saved. The passage world and the leg cache read only data that does not change in a game (the map, the
sea data, the traditions, the defines, `history/setup.json`). The links are formed in `BuildNet`, which is keyed as
before (the markets' state and list, rebuilt at reform, when a harbour is finished, and after load) and reads, beyond
it, only that static frame and the land links it has just formed. `ALoadedGameSailsAsTheOneThatRanOn` saves at three
points (days 40, 370, 520) of a world with sea data and runs each on 20 days in lockstep with the one that did not
stop; `TheGlobeLoadedSailsAsTheOneThatRanOn` (slow) does the same on the globe on days 20 and 368 (after the first
new year's reform). The diagnostics `PassageWorldMs` and `PassageLinks*` are timings, not state.

## 8. Defines

| Define | Value | Meaning |
|---|---|---|
| `sea_passages_enabled` | true | the switch (takes effect only with sea data) |
| `sea_passage_culture_share` | 0.1 | a people holds its tradition at a port where it is this share of the people or of the burghers |
| `sea_passage_town_share` | 0.05 | a town: burghers at least this share of the people |
| `sea_passage_town_days` | 12 | merchant ships sail to a market with a town within this many days by land or river |
| `sea_passage_stranger_days` | 5 | the others sail to peoples not their own within this many days each way |
| `sea_passage_water_rain_mm` | 250 | a coast gives water with this much rain, a river or a town |
| `sea_passage_watering_days` | 1 | a landfall for water |
| `sea_passage_ice_closed` | 0.5 | ice cover over this closes a zone |
| `sea_passage_sight_km` | 50 | shores this close are one side; water this narrow is coasting |
| `sea_passage_inshore_current` | 0.5 | the share of the current coasting craft feel |
| `sea_passage_call_detour` | 1.2 | a link is left out where a port on the way makes it within this |
| `sea_passage_year_days` | 365 | out and home within this |

## 9. The globe before and after (17 December)

Before: the zone count (`--mods sea_passages_off`); after: passages. Seed 1, on main e53f168 merged; runs under
`out/tmp/sea_passages/m/`.

| | Zone count | Passages |
|---|---|---|
| Sea links | 22,353 | 2,857 |
| Markets with a port / with a sea link | 1,883 / 1,847 | 1,853 / 1,712 |
| Link km: median, 90%, 99%, max | 907, 1,537, 2,157, 3,553 | 186, 653, 1,529, 2,988 |
| Links over 1,000 / 2,000 / 3,000 km | 9,365 / 478 / 12 | 104 / 10 / 0 |
| Link days: median, 90%, max | 15, 26, 59 | 3, 8, 26 |
| Sea trade, 24 months | 18,717 gold a month (42.0% of trade between markets), 18,951 units | 8,576 gold a month (20.9%), 8,475 units |
| New game (CPU) | 42.2 s | 34.2 s: the passage world 96 ms, the links 2.1 s |
| 20 years `--disease` (wall, shared machine) | 626 s | 571 s (the markets' step 23.6 s → 15.3 s: fewer links) |
| Known world, 1337 check | 68 of 68 (derivation alone 39) | 68 of 68 (derivation alone 37) |
| Start hash: globe / Earth / generated | `A4FB69AF93F6C87F` / `FCDD704EED69C352` / `F523DB92398E17AB` (main's; the define off gives them exactly) | `6DC2973044BDFC5C` / `056A762A7BE4D92D` / unchanged |

The longest links now: Socotra–Kollam (sewn ship, 2,988 km, 24 days), Hobyo–Nosy Be, Iceland to Asturias, Galicia
and Cardiff (the knarr, a merchant ship, to any town within its 45 days: the known world's seam is where these would
be cut), Pahang–Lubang, Labuan–Shantou, Chuuk–Palau (the proa among its own).

**Markets left with no sea link:** 135 (29 whose port had nobody at the start). For the 106 with people, the passage
to the nearest partner they had: 41 no way out and home (boats of the coast against 300–900 km between ports; the
Arctic's ice), 25 a people not their own beyond five days, 25 no seafaring people at either end (the Saharan, Namib,
Cape and Patagonian coasts), 16 open as a passage but no link (a port on the way, or not in one run), 10 nobody to
trade with, 5 no people at the far end.

**Ship-borne pandemic reach**, the Great Plague started at Caffa on 1 January 1337 (`run --outbreak
great_plague:4053 --disease`, 20 years; with main's town-and-country disease): by sea 1,818 introductions (2,182
before), 477 first infections by sea (583), sea hops at a median 7.8 km a day (9.3); 25% of people reached after 1.2
years (0.9), 90% after 2.8 (2.7), 92% in all (92%); 169.4M dead (171.0M). The zone count carried it by sea to Iceland
(1338), Kamchatka (1339) and Guam (1340); passages did not in this run (Iceland is linked by the knarr and could be
reached; Guam's links are the proa's, to Palau and the Carolines, none to the Philippines). In neither the Americas
or Greenland. Left to the game's own draw on seed 1 the plague began in 1346 in Central Asia (Namangan with passages,
Tash Komur without) and reached 92% of people in both: by sea 934 introductions (1,062), 493 first infections by sea
(532), 25% of people after 1.1 years (0.9); the zone count carried it by sea to Western Australia (Ningaloo, 1347)
and Guam (1348), passages to neither (Oceania only by land, at Vanimo in New Guinea).

**The 1337 check:** 51 of 51 firm checks met, 8 at the edge (the research note §3; the table and reasons in
`p1337 sea-passages check --world globe`). Open: the monsoon crossings by sewn ship (Aden–Calicut 50 days out in
October, 32 home), the China Sea by junk, the Swahili coast, the Red Sea, the Maldives, Venice–Alexandria, Genoa to
Caffa, Tana and Bruges by galley (71 days out to Bruges), Lübeck–Novgorod by cog, the knarr to Bergen, Iceland and
Greenland, the Bering Strait by skin boat, Tonga to Samoa, Fiji and Uvea, the Maya round, the Antilles, Torres Strait,
Chincha–Manta by raft (24 days out, 48 home). At the edge: the Canaries open by galley from Majorca, Genoa and Lisbon;
Ecuador to West Mexico closed (no voyage recorded; taken as closed); Greenland–Markland closed as a passage; Tahiti–Hawaii,
Rarotonga–Aotearoa and Mangareva–Rapa Nui closed (the voyaging canoe's 30 days do not reach, and the far peoples hold
only their own islands' canoes). Closed: everything to Tristan, the Azores, Madeira and Bermuda (nobody there), the
Atlantic both ways, round the Cape, Greenland–Azores, the North Pacific, Australia from Timor, Makassar and Java.
One must-not pair is joined by a chain of links: Galway to Newfoundland by 21 links, the knarr to Greenland, the
Thule Inuit of Disko as neighbours of the Western Settlement, and the Thule along the Arctic by Skraeling Island to
Labrador, the road by which Norse things reached Skraeling Island; no passage crosses.

On stage-1 Earth the check meets 12 of 12 on its map (44 off it).

`--check` runs, every monthly check clean: generated 100 years `5D3C72F55BC34C79`, Earth 12 years
`B4D29FD483D42D5C`, globe 5 years `6D3122245905D528` (seed 1).

## 10. Reads and writes

Sea passages write no saved state. `BuildNet` runs at the start, after a load, when the markets reform with a change
(in January, every `market_reform_years`) and when a trade building (a harbour) is finished (`Economy.cs`).

| State (owner) | Read or write | Where | When |
|---|---|---|---|
| The map: provinces, neighbours, coordinates, areas, straits (map loader) | read | `BuildPassageWorld` | once a game (the first `BuildNet` after a start or a load) |
| The geography file: rain, rivers (`Geo`) | read | `BuildPassageWorld` (where water is) | once a game |
| Harbour quality (`HarbourQuality`, the geography file, static) | read | `FormPassageLinks` | each `BuildNet` |
| The sea data, `map/sea_climate.json` (data) | read | `LegSearch`, `Voyage` (`ZoneClosed`, `StepDays`) | one leg search per tradition and port a game (cached); `Voyage` only on demand |
| The start: `history/setup.json` pops (culture, class, size), pop classes, `market_town_class` (data) | read | `BuildPassageWorld` (holders, towns, people) | once a game |
| The traditions and defines (data) | read | everywhere | static |
| The markets: each market's town (`State.Markets.List`) | read | `TownsNear` | each `BuildNet` |
| The network being built: ports, days to town, land and river links (markets, `BuildNet`) | read | `FormPassageLinks` | each `BuildNet` |
| The network's sea links (`MarketLink`, mode sea: ends, ports, days, km, carting days) (markets) | write | `FormPassageLinks` fills `BuildNet`'s sea links | each `BuildNet` |
| The network's ports (markets) | filtered: a port needs people (`PassagePeopled`) | `BuildNet`'s port loop | each `BuildNet` |
| The network's ports and links, a province's market (markets) | read | `SeaPassage(from, to)` | on demand (the CLI, tests); never in the tick |
| `geo_season_by_place`, a zone's latitude (geography) | read | `SeaFleets.MonthIndex` (the fix in this change) | each fleet step, daily |

Its own derived caches (the passage world, the legs, timings) are not saved and read nothing that changes in a game.
Downstream, unchanged: the market flows (monthly), `DiseaseSailing.SailedLinks` (cached a day), the known world
(`MarketLinks`), the map's trade view.

## 11. Next

- **Disease** (its owner): the coasting share, §6.
- **Seasons** (their owners): `Campaign.cs` (line 59, the campaigning tables) and `Geography.cs` (237, the harvest
  month) also turn the season by latitude without `geo_season_by_place`; they are the land's own seasons, not the
  AI's sailing months, and are left as they are.
- **The known world** (its owner): `PassageKnown`, §5; and taking itineraries from links that carried goods.
- **Know-how** (its owner): the spread of traditions, §3.
- **The markets** (their owner): a sea link's carriage is still per km sailed and per port, the same for a junk and
  a canoe (`Carriage`); it could read the link's tradition (a canoe carries little, dear) and its days. A link could
  carry its season (closed in the months its tradition does not sail), which the flows would then read by month.
  `BuildNet` changed in two lines only (§2). The sea data could be built for the generated world (`earthgen seas`
  needs a sphere).
- **Map and gazetteers** (their owners): on the globe, the "Barbados" province lumps the Windward Islands with its
  centre at Barbados; "Anguilla" is centred near Guadeloupe; the Bering Strait has no Diomedes or Uelen province (the
  Vankarem province spans Chukotka); Lake Ilmen is not water; parts of the Aleutians, Karaginskiy and Zvëzdnyj are
  peopled by the placeholder culture "unassigned" (boats of the coast, not the Unangan's skin boats). On stage-1
  Earth, the Azores (Angra) and Madeira (Funchal) have people at the start; nobody lived there in 1337.
