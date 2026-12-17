# The globe world (the whole Earth, in construction)

The real world on 1 January 1337 on one map of the whole globe that wraps east to west (`docs/design/earth.md`,
"The frame for the whole globe"). It is built beside the stage-1 world `earth` (25°W–75°E, 10–72°N), whose
start hash it leaves alone, until the ids are swapped (`earth` becomes `earth_west`, `globe` becomes `earth`).

```sh
dotnet run --project tools/Cli -c Release -- validate --world globe
dotnet run --project tools/Cli -c Release -- run --world globe --years 5 --check
godot --path game -- --world=globe --observe --screenshot=out/shots/globe.png
```

## Frame

Miller's cylindrical projection, 10,800 pixels round the equator (2′ of longitude a pixel: 3.71 km on the equator,
2.84 km at 40°, 1.27 km at 70° east-west), from 84°N to 57°S (5,366 rows; Antarctica left out). The seam, the map's
west and east edge, is the meridian 169.2°W: of the meridians near the Bering Strait it cuts least land, 11 km of
the western tip of St Lawrence Island (169.0°W cuts 28 km, the antimeridian 520 km of Chukotka). Chukotka lies at
the map's east edge, Alaska at its west edge; no province spans the seam, and the last column's provinces are
neighbours of the first column's (`map/projection.json` `"wraps": true`, read by `MapLoader`).

Why Miller: a map that wraps must be a cylinder (one pixel row is one parallel, so the last column can touch the
first). Among cylinders, for the same detail at 40°N (9 km² a pixel):

| projection | pixels | north of 60°N | shape (E-W ÷ N-S) at 0° / 20° / 40° / 50° / 60° / 70° | km² a pixel at 0° / 60° / 70° |
|---|---|---|---|---|
| Mercator (cut at 82°N) | 64.5 M | 35% | 1.00 at every latitude | 15.3 / 3.8 / 1.8 |
| **Miller** | **57.5 M** | **26%** | **1.00 / 1.02 / 1.11 / 1.19 / 1.34 / 1.63** | **13.9 / 4.6 / 2.6** |
| Gall stereographic | 55.3 M | 22% | 0.83 / 0.86 / 0.95 / 1.06 / 1.24 / 1.63 | 13.3 / 5.0 / 3.1 |
| Plate carrée | 53.4 M | 17% | 1.00 / 1.06 / 1.31 / 1.56 / 2.00 / 2.92 | 11.7 / 5.9 / 4.0 |
| Behrmann (equal area) | 51.9 M | 7% | 0.75 / 0.85 / 1.28 / 1.82 / 3.00 / 6.41 | 9.0 / 9.0 / 9.0 |

(Frames 84°N to 57°S, Mercator to 82°N; the map as built is 10,800 × 5,366 = 58.0 M pixels, 8.9 km² a pixel at
40°N.)

Miller is true in shape on the equator and within 11% of it to 40° (the tropics, where India, South-east Asia,
Africa, Mesoamerica and the Andes lie, and China and the Mediterranean), 19% too wide at 50°; it gives the empty
north a quarter of the pixels where Mercator gives it a third; and it is the familiar world map. Gall's
stereographic projection saves 4% of the pixels and is truer at 50-60°, but stretches the whole tropics 14-17%
north-south. Equal-area cylinders squash Europe flat (1.8× at 50°); conic and azimuthal projections, which serve a
region, cannot wrap. Pixels shrink towards the poles (a province of the same area has five times the pixels at
70° as on the equator): no system may read pixels as area or distance (below).

## What reads true geography

Provinces carry their label point's latitude and longitude (`map/provinces.json`), and on this projection the
loader knows each row's pixel size, so the map data give:

- `MapData.CenterDistance` (great circles, as on stage 1);
- `MapData.AreaKm2(p)` and `AreaUnits(p)` (true area; pixel count where pixels count alike), with `MeanLandArea`;
- `MapData.EastKm(p, kmPerPixel)` (a position east-west: true longitude from the seam, measured along 40°);
- `MapData.NeighborBorderKm()` (border lengths, each pixel edge at its row's true length, the seam counted);
- `MapData.TouchesOpenEdge(pd)` (the map's edge beyond which the world goes on: only the top and bottom rows here);
- `MapData.ProvinceAtWrapped(x, y)` and `UnwrapX(x, near)` (pixels round the globe);
- `Simulation.SeasonAt(p, day)` (season month by hemisphere, tropics, the rains) and `AgriculturalYearTurns(month)`.

On the regional maps each returns what its callers computed before, bit for bit (start hashes unchanged).
Callers moved to them: `Jobs.AreaFactor`, `Climate.ProvinceKm`, `ClimateCollector`, `FrontierShadow` (border
length and area), `Sea` (zone size, open edge), `GameData`'s mean land area, `AiSea`'s sailing months (behind
`geo_season_by_place`, on in this world's defines), the climate's yearly step and `Settlement.LandKha`. Still
reading pixels or the calendar, with their owners: `Harvest.cs` 228 (the weather rolled in harvest_month
everywhere: `AgriculturalYearTurns(month)`, or per province `HarvestMonth(p)`/`SeasonAt(p, day)`), 309-310 (noise
at pixel centres: `MapData.EastKm` and the province's latitude) and `HarvestCollector.cs` 57 (settlement);
`Disease.cs` 101 (`MapData.AreaUnits(p) / MeanLandArea`) and 259 (`SeasonAt(p, day).Month`) (disease); `ClimateGrid` (climate: its grid does not wrap; the kernel's east-west
distance should be taken round `EastKmSpan`), `GeographyGenerator` (geography: blur, slope, river graph and
distance transform stop at the seam). Distances stay in units of `campaign_km_per_pixel` (1.6 km), so march
speeds and the like keep their meaning although this map's pixels are larger.

The front end draws the map over three widths and keeps the camera within one (`game/src/Map/MapWrap.cs`):
picking, labels, rivers, trade lines, fleets and army routes cross the seam.

## Who lives where

The gazetteers that have landed in `worlds/earth/src/` (read in place) place their polities, towns and
populations as on stage 1. Land no gazetteer place reaches takes the nearest placeholder area of
`src/placeholders_1337.json`: a cited regional total for 1337 with its range, a culture and a religion, and the
gazetteer folder that replaces it (the area is ignored once that folder exists). Its land becomes
placeholder realms of about 30 provinces (`placeholder_realm_provinces`; with no realm type they run as feudal
courts), named "<area> (placeholder): <capital>"
and listed in `history/placeholders.json`. Owner tags no landed gazetteer defines leave their land to the
placeholders, with a warning in `history/report.txt`. As built (16 December) ten regions are in: the five of stage
1, india, seasia, china, africa_south and northeast; the placeholders hold the Americas, Australia and the
Pacific, and what the gazetteers leave between them.

A people outside every realm (places with `"owner": null` and a `"people"`) is a tribal polity where it was
denser than 0.5 a km² or a neighbour's record in `wars_1337.json` names it (`"people"`: raided, taxed, hired):
each connected piece of its land one polity of realm type `tribal`, "The <people> of <capital>". A thinner people
is unheld country: its provinces have no owner and keep its people, culture and religion (`history/report.txt`
lists each, with its numbers). Nobody is dropped: the report's "People" line splits the world's total between
gazetteer realms, tribal polities, unheld country and placeholder realms, and names the regions it could not place
(0.4 million in 15 regions: islands below the map's grain, such as the Maldives, the Laccadives, Malta, Oki, Iki
and parts of the Ryukyus, and regions whose land another region's places decide, such as Hoàng Giang). Ruler and polity
fields nothing reads yet (`body`, `members`, `regent`, `custody`, `senior`, `titular`) are kept in
`history/polities.json`; records against a people are kept in `history/wars.json`.

What unheld provinces do in the game today: their people eat (harvest, famine), are born and die, catch and pass
on plague, and trade in the market of their nearest town; they pay no tax, raise no men, build nothing, have no
wage law, neither send nor take migrants, and a mine field there is never found (prospecting needs an owner).
Armies may cross them; no rule lets a realm take them (land changes hands only by treaty, dispute or rising, and
war and raids need an owner): the frontiers design's open country is where that rule would go.

A tag in use keeps its holder (`Gazetteer.Resolve`): the five stage-1 regions settle the tags they share as they
always have (the first folder by name keeps it; THO, BAL, POW, MEC, TYR, FER and BRE of the later folders are
renamed), and a polity of a region landed later (`Gazetteer.LandedAfterStageOne`, in landing order: append a
region there when it merges) that takes a tag already held is refused: earthgen stops and names it. The stage-1
world `earth` reads only its four regions (world.json `"regions"`), so it regenerates as it was built whatever
lands beside it.

## Crops, animals, seas and ores

- `src/map/crops.json`: staple, animals and the goods the terrain rules may not pick, by zone; written per
  province to `map/earth_provinces.json` (`staple`, `animals`), and the fallback of `history/crops.json` where no
  gazetteer resources file speaks. The Americas have no horses, cattle, sheep, wine
  or iron goods; the Andes keep llamas (`livestock`) and alpaca `wool`; Australia and the Pacific have no metals.
  What the goods rules cannot say: a staple's own calendar and yield (two rice crops a year, manioc dug in any
  month, potatoes and quinoa above 3,000 m), animals as traction and carriage (llamas carry but pull no plough or
  cart), the lack of iron and horses as limits on tools and armies (the Americas have no cavalry and no iron
  weapons), and fish and coconut as staples. These wait for the production design (PLAN §5.15).
- Irrigation, terraces and other works are not here: they are the gazetteers' `works` field (India's records carry
  a `place`). To carry them the place data would need: the province each record stands in (resolved from its
  `place`, or from `at` coordinates as the ore fields are, by `earthgen history`); per province the land a work
  could water (the flood-plain and river-side share, from the heights and rivers `earthgen geography` already
  reads) and its water class (river, tank, rain); and the work's owner as a tag or lordship id.
- `map/sea_climate.json` (`earthgen geography`): each sea zone's wind (from, strength) and current (towards,
  knots) in January and July, and whether a monsoon reverses it. No system reads it yet. For the sea system
  (`Sea.cs`, `SeaFleets.cs`, owner: sea) to read it: a loader beside `SailingRoutes`; the zone's wind for the day
  (January's and July's, blended by the zone's season, `SeasonAt`); in `SailChance`/`DepartChance` the share of the
  wind that serves the course to the next zone (from the zones' positions) in place of the month table, and in a
  leg's days the current along it; a monsoon zone's crossing open only with the wind behind it. Its open-ocean
  storm flag (`Sea.cs` 108) is the map's open edge, which on this map is only the top and bottom rows: it should
  become a zone's distance from land or its area. The months by hemisphere are there already (`MonthIndex`).
- Ore fields (`common/ore_fields/00_fields.json`, written by `earthgen history` from world.json `ore_fields`, in
  order): the money agent's earth file (`worlds/earth/common/ore_fields/`; its places are the stage-1 map's
  provinces, so each is placed by that province's coordinates); then `resources`, the gold and silver deposits of
  the gazetteers' `resources_1337.json` (china, africa_south, northeast), "known": false deposits present and
  unknown with a prospecting prior, tonnages stylised by metal and by whether worked (the file gives none); then
  `src/ore_fields_1337.json`, hand-written fields with coordinates (Potosí and Zacatecas, not known in 1337; Bambuk,
  Bure; India's Kolar, Hutti and Wynad gold from its NOTES). A field within 100 km of an earlier input's field of the
  same metal is the same deposit and is left out; when the earlier one is a resources deposit, the hand field lends
  it its tonnages (Iwami, the Akan fields, the Zimbabwe plateau, Yunnan). India's copper (Khetri, Singhbhum) waits:
  money's fields are silver and gold. India's and South-East Asia's deposits are still tables in their NOTES.
- `history/crops.json` (`earthgen history`): per land province its staples, animals and farming system: its
  population region's `crops` record in the region's `resources_1337.json`, else its crop zone. Nothing reads it yet.
- `common/bullion/00_nodes.json`: no bullion nodes. The default ones stand for the world beyond a regional map's
  east and west edges; on the globe the Indies are on the map and American silver is ore fields not yet found.

## Measured (16 December, 8 cores, `run --profile --check`)

Three densities, built and run 5 years each (before India, know-how and armies by source merged):

| land provinces (passable) | countries | map build | load | 5 years | a year | days/s | memory | save |
|---|---|---|---|---|---|---|---|---|
| 10,799 (10,746) | 637 | 57 s, 8.0 GB | 3.5 s | 33.6 s | 6.7 s | 54 | 1.21 GB | 97 MB |
| **15,752 (15,693)** | **739** | **76 s, 8.0 GB** | **4.2 s** | **54.1 s** | **10.8 s** | **34** | **1.36 GB** | **120 MB** |
| 20,705 (20,650) | 848 | 54 s, 8.1 GB | 4.3 s | 72.7 s | 14.5 s | 25 | 1.68 GB | 140 MB |

The cost grows a little faster than the provinces (×1.92 provinces, ×2.16 time). 15,000 is the chosen density: it
puts 4,738 passable provinces inside the stage-1 extent (stage 1 has 4,684), so the western Old World keeps its
grain. History takes 10 s, geography 20 s; the map step needs 8 GB at any density (the 60″ ETOPO grid of the globe).
The save is JSON (120 MB, 26 MB gzipped).

25 years at 15,000 on the merged tree (India in, 751 countries, armies by source, know-how): 360.6 s (14.4 s a
year, 25 days/s), 1.87 GB, save 142 MB, every monthly check clean (before the merge: 322.6 s, 1.78 GB). Cost by
system (ms over 25 years): ai 105,385 (war 26,708, operational 26,706, diplomacy 17,240, peace 8,746, armies 7,284,
build 5,199), events 41,092, campaign 36,661, wages 23,006, monthly economy 19,036, markets 15,632, monthly
population 15,223, succession 13,310, realm lords 8,941, realm crowns 8,096, persons 6,534, harvest 5,698. The
prospect and frontier shadows run inside ai.war and ai.diplomacy.

As built on 17 December (ten gazetteer regions, money and settlement on, peoples outside every realm as tribal
polities or unheld country; 1,386 countries: 501 from the gazetteers, 678 tribal polities, 207 placeholder realms):
5 years in 107.3 s (21.5 s a year, 1.55 GB); 25 years in 397.1 s (15.9 s a year, 23 days/s, 2.15 GB, save 161 MB,
every monthly check clean; 1,386 countries fall to 1,273 and 12% of the provinces change hands). By system over 25
years (ms): ai 150,682 (operational 44,207, diplomacy 37,392, war 25,591, armies 9,578, peace 9,570), events
39,302, campaign 32,787, wages 17,850, monthly economy 16,727, succession 15,223, markets 14,630, monthly
population 12,918, realm crowns 7,677, persons 7,357; money 2,362, settlement 238. The same world with the peoples
outside every realm folded into their neighbours or into placeholder realms (800 countries) ran 5 years in 51.6 s:
the tribal polities double the cost, ai and diplomacy most (ai ×2.7 for ×1.7 countries).

What the placeholder realms cost (5 years, merged tree, the same map; `EARTHGEN_PLACEHOLDER_REALM_PROVINCES` or
world.json `placeholder_realm_provinces`):

| placeholder land | countries | 5 years | ai | events | campaign | wars started | provinces changing owner |
|---|---|---|---|---|---|---|---|
| realms of 30 provinces (367) | 751 | 53.8 s | 15.6 s | 6.6 s | 4.5 s | 127 | 267 |
| realms of 120 provinces (173) | 557 | 58.7 s | 17.1 s | 6.6 s | 5.4 s | 95 | 385 |
| no realms (8,744 provinces unowned) | 420 | 43.5 s | 12.4 s | 3.5 s | 3.4 s | 64 | 210 |

The placeholder realms cost a fifth of the run (10 s in 54), about 5.6 ms a realm a year, less than a gazetteer
country; fewer, larger realms cost more, not less (more provinces and armies per court). The count of courts is not
the cost; what they do is (they raise armies, campaign and change 2-3% of the map in five years as AI courts of
feudal kind).

## Rebuilding

```sh
dotnet run --project tools/Cli -c Release -- earthgen map --world globe        # fetch, prepare, generate (about 8 GB, 80 s)
dotnet run --project tools/Cli -c Release -- earthgen history --world globe
dotnet run --project tools/Cli -c Release -- earthgen geography --world globe
```

The geodata cache defaults to `$OUT/tmp/geodata` (the main checkout's `out/tmp/geodata` when `$OUT` is unset);
this world's prepared layers are `base_globe` and its heights `etopo2022_60s_globe` there. `--provinces N` sets
the number of land provinces for one build (world.json: `land_provinces`).
