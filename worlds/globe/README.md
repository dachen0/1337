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
`geo_season_by_place`, on in this world's defines), the climate's yearly step and `Settlement.LandKha`; since 17
December also the harvest (the weather rolled when `AgriculturalYearTurns(month)`, its noise sampled at
`MapData.PlaneXY(p)`), disease's season line (`SeasonShiftMonths(p)`), the climate grid (its kernel and nodes wrap
round `EastKmSpan`) and the geography generator (blur, slope, distance transform and borders cross the seam).
`SeasonAt` turns the southern rows only where `geo_season_by_place` is on: the generated world, whose rows have
latitudes but whose calendar is one, keeps the calendar everywhere. Still reading the hemisphere without the
define: `SeaFleets.cs` `MonthIndex` (owner: sea) shifts any zone with a negative latitude, which the generated
world's southern rows have. Distances stay in units of `campaign_km_per_pixel` (1.6 km), so march speeds and the
like keep their meaning although this map's pixels are larger.

The front end draws the map over three widths and keeps the camera within one (`game/src/Map/MapWrap.cs`):
picking, labels, rivers, trade lines, fleets and army routes cross the seam.

## Climate on the whole Earth

The geography's climate classes were built for stage 1 (the western Old World) and read wrongly elsewhere until
18 December: north China "mediterranean" with 18% of its rain in summer, the Congo basin and south China's rice
lands "steppe" at some 700 mm, double-crop rice at its climate floor in 419 of its 512 provinces. Three causes, all
in the inputs rather than the classification's thresholds:

- The generator's wind and rain bands took each row's latitude as linear between the map's top and bottom. On
  Miller's projection that put 40° N at 27° N and the equator at 6° S. A map that wraps now takes the projection's
  latitude (`GeographyGenerator.LatOfY`).
- `EarthClimate` applied the stage-1 summer drought (south of 40.5° N; south of 42° N "across the dry interior of
  Asia") at every longitude, put the monsoon's edge at 33° N east of the Indus and at 19° N everywhere else, took
  every southern latitude for the tropics, and measured with the campaign's 1.6 km a pixel. On the globe the stage-1
  drought holds only in the western Old World north of the equator. Elsewhere summer drought belongs to west coasts
  facing 2,000 km or more of open ocean, between 26° and 42° N or 37° S (California, central Chile, the Cape,
  south-western Australia). The summer rains run to an edge set by longitude in each hemisphere (Manchuria at 44° N,
  the Mexican monsoon at 26-28° N, the Highveld at 28° S), and near the equator they fall in two seasons. The
  westerlies blow in both hemispheres, from open ocean only (not the Yellow Sea or the Sea of Japan). The east sides
  of the northern continents are colder by up to 3.5 °C and have a wider yearly range, by up to 6 °C
  (`GeoGenOptions.RangeAdjust`). The tropics' inland heat is the dry tropics'. Every desert outside the monsoon has
  hot summers. Cells take their true size from the projection, and Hudson Bay, the Bering Sea, the Sea of Okhotsk
  and the Southern Ocean freeze.
- The land cover's rain (forest 750 mm) was read off Europe at about 10 °C. On the globe forest and grassland
  scale with the warmth they must outlast (1.25 × PET over PET at 10 °C). The raster's dark green is "boreal" in
  the tropics too, and counts there as forest. A monsoon floor (about 1,300 mm by India's coasts, 1,900 by south
  China's, less inland and northwards, less again on desert and scrub) holds over South and East Asia from 10° S.

Measured on the committed globe map (before the rebuild), before → after: 87 stations of known Köppen class, 38 → 70
right. Geography's farming system agrees with the gazetteers' in 801 → 933 of 3,407 provinces (all 3,870 once
`maize_beans` is read: 1,264 → 1,393). Double-crop rice's mean climate fit went from 0.71 → 0.95, with provinces at
the floor 419 → 37.
What still disagrees is mostly the farming rules, not the climate: wet rice has no longitude bound (639 central
African provinces with 1,400 mm of summer rain take it), the override-only systems (`wet_rice_double` 512,
`root_and_banana` 395) can never be chosen by geography, and the north China plain and the Zambian plateau are
Köppen's Cwa (no class in the rules gives them dry grain or millet). The stage-1 world's geography is unchanged byte
for byte (every globe rule is behind `MapData.WrapsX`).

## Islands below the grain

The map's grain (`land_provinces`, some 9,000 km² a province on average) would leave out every island smaller than a
few hundred km² and the people on them. With `"island_provinces": true` (earthgen map, `CarveIslands`) each such
island or group gets a province of its own:

- an island is any gazetteer place whose land (within 12 pixels) is a piece too small to seed a province, or which
  stands on no land at all (the Pacific's atolls Natural Earth lacks); places of one population region and one
  holder within 300 km are one group, places on one islet one group, and an entry of `src/map/islands.json` (or a
  gazetteer folder's `islands_1337.json`, same fields) joins the places within its `radius_km` and gives the group's
  name and true area with a source. A place may give its island's area itself (`island_km2`). `"near_shore": true`
  marks an island beside a shore (Tenochtitlan in the historic Lake Texcoco, world.json `historic_lakes`);
- its footprint is the islet's pixels plus a disc of 2.5 pixels (about 9 km) round each place over water that
  touches no other land, so it can be seen and clicked and borders the sea zone it lies in (a port);
- its area is the true one: `provinces.json` `area_km2`, which `MapLoader` puts in `TrueAreaKm2` (refused on a map
  without a projection), so `AreaKm2`, `AreaUnits` and `MeanLandArea` read the island, not the disc;
- uninhabited stepping stones (Bermuda, the Azores, Madeira, the Canaries' empty rocks, Cape Verde, St Helena,
  Ascension, the Mascarenes, Kerguelen and the like, and gazetteer places with `"uninhabited": true`) are drawn the
  same way, or recorded where the map has them already, and have nobody (`map/islands.json`; the history leaves
  them without owner or people).

What the footprint changes: distances are great circles between label points and do not move; the island gains
a border with its sea zone (adjacency, `Coastal`), whose length `NeighborBorderKm` counts by the footprint's
perimeter (only the sea reads island borders; `FrontierShadow` reads land borders). Readers of a province's
pixels in the sim are the loader, the generators, the start's "has pixels" check (`GameData`) and disease's test
of sea zones at the map's edge; `IslandProvinceTests` holds that no other system reads them. The front end draws
and labels the footprint. Capacity reads the true area through `Jobs.AreaFactor`, whose floor
(`area_factor_min`, 0.4 of a mean province) gives every island the same capacity: an island's own capacity (its
sea, its trade) is a rule for the production design.

As built on 18 December (all 14 gazetteers): 493 islands carved (383 inhabited, 110 uninhabited), 14 uninhabited
islands recorded where the map had them, 233 places in the sea standing on the islands drawn for them. 15 of the
carved have no area yet (Clarión, the Bonins, Minami-Torishima and twelve of Oceania's: each named in
`map/report.txt`). Oceania's places give theirs with `island_km2` (292 filled from its NOTES tables). The map grew
from 18,140 to 18,496 provinces.

## Assembly rules (`"globe_rules"`, `"split_shared_provinces"`)

Rules the stage-1 world does not use (it would change); each prints its line in `history/report.txt` or
`map/report.txt`:

- a polity or population region whose places win no province cuts the province where they weigh most (earthgen
  map, `SplitShared`): each pixel goes to its nearest place, the claimant's or the others', where both parts keep
  a sixteenth of the smallest province (Upolu's Atua and Tuamasaga, the Irish lordships, the Basin of Mexico's
  city-states, the eastern highlands of New Guinea);
- a population region still without a province takes one where its places lie if the holder region keeps
  another, else is counted in the provinces its places lie in ("shares"): nobody is dropped;
- a capital lying in a province another polity's places win takes it for its polity if the other keeps a province
  and has not its own capital there;
- a lordship outweighed wherever its places lie (by the crown's or another lordship's places: Garðar by the
  Greenlanders' community) takes the province where its own places weigh most, its seat's first, if the one it
  takes from keeps a province;
- a people ruled by petty lords (its places' `"order": "lordships"`) is a polity to each town, of the place's
  `realm_type` (else `circle`), "The lords of <town>", instead of one tribal polity (79 polities, 2.7 million
  people, in Mesoamerica and the Andes);
- the reconciliation's rules (`worlds/earth/src/RECONCILE.md`, "Needs code"): a culture or religion defined in
  several regions is its home region's copy (else, where the copies differ, the copy of the region with most of
  its people); `stage1_corrections_1337.json` is applied (Delhi's capital, Almaliq, Daulatabad, the two lineages,
  Ethiopia's court, the three quarters); a lordship's seat is looked up in its own places, its realm's and its
  region's before any other; a side that names a people is that people's largest polity; a lord's war or exiles'
  (Genoa's, Zürich's, Juan Manuel's, the Comtois) is printed and kept as a record, since the start has no form for
  it;
- every record of the wars files, trade, quarters, contacts and travellers included, goes to `history/records.json`
  with its countries, its lordships and their realms, the peoples it names with their polities and provinces, and
  its places' provinces; `history/province_regions.json` gives each land province's gazetteer folder and
  population region (for the known world's horizons, known_world.md §9.1);
- `history/regions.json` (both worlds) lists each gazetteer region with the provinces this build gives it, after
  the rules above, and the history step ends by rebuilding `history/known_world.json` (`KnownWorldBuild.Write`),
  which its wipe of `history/` would otherwise delete. On the globe, 2,203 regions hold 15,542 of 16,055 passable
  provinces; placeholder areas are left to the sim's own grouping;
- near duplicates between gazetteers keep the place of the region that defines its owner, else the earlier-landed
  region's (`LandedAfterStageOne`), and each is printed with its coordinates and distance.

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
(as built on 16 December 0.4 million in 15 regions: islands below the map's grain, such as the Maldives, the
Laccadives, Malta, Oki, Iki and parts of the Ryukyus, and regions whose land another region's places decide, such as
Hoàng Giang; with the island provinces and the assembly rules above, none). As built on 18 December: 391.8
million, 341.4 in gazetteer realms, 41.5 in 1,381 tribal polities of 1,284 peoples, 2.7 in 79 petty lordships,
5.6 in unheld country (517 peoples, 1,426 provinces), 0.6 in 53 placeholder realms; not placed, none; 2,194
countries. Ruler and polity fields nothing reads yet (`body`, `members`, `regent`, `custody`, `senior`, `titular`)
are kept in `history/polities.json`; records against a people are kept in `history/records.json`.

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
  knots) in January and July, and whether a monsoon reverses it; from `src/map/seas.json` (sources in the file):
  the wind of each month (`months`; the monsoon seas' months by hand, the turn of each monsoon included; elsewhere
  the belts moved with the thermal equator), the currents the belts' rule gets wrong (the Mozambique Channel, the
  East African Coastal and Madagascar currents, the Agulhas), the share of sailing closed by ice in each month
  (`ice`: the Baltic's gulfs, the White Sea, Hudson Bay, the Greenland and Iceland drift ice, Okhotsk, the Bering
  Sea), and each zone's named sea or ocean (`basin`). `map/harbours.json`: 71 ports of 1337 with their shelter
  (1 an open roadstead, 2 a harbour with limits, 3 a fine natural harbour), each at its province and sea zone. No
  system reads either yet. For the sea system
  (`Sea.cs`, `SeaFleets.cs`, owner: sea) to read it: a loader beside `SailingRoutes`; the zone's wind for the day
  (January's and July's, blended by the zone's season, `SeasonAt`); in `SailChance`/`DepartChance` the share of the
  wind that serves the course to the next zone (from the zones' positions) in place of the month table, and in a
  leg's days the current along it; a monsoon zone's crossing open only with the wind behind it. Its open-ocean
  storm flag (`Sea.cs` 108) is the map's open edge, which on this map is only the top and bottom rows: it should
  become a zone's distance from land or its area. The months by hemisphere are there already (`MonthIndex`).
  Done 17 December: `Sea.cs`'s open-ocean flag on this map is a zone 300 km or more from any coast
  (`open_ocean_km`, by the zones' centres through the seas) or one at the open edge; the regional maps keep the edge
  rule.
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
  population region's `crops` record in the region's `resources_1337.json`, else its crop zone. Production reads it
  (`production_crops`, docs/design/production.md §14 P1c): its staples and animals are the crops its people hold at
  the start, and its system overrides the rules' first match.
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
