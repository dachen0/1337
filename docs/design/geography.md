# Geography layers (PLAN.md §5.6)

Status: built. Research: `docs/research/geography.md`.

## Why

Real geography shaped everything in the period: rivers carried trade and sited towns, passes and river crossings
channelled armies, harbours made ports, climate set harvests and campaigning seasons. The generated world had
provinces with a terrain and a trade good and nothing else. This adds climate, rivers, harbours, relief, passes and
town sites as **data laid over the existing provinces**, without changing the map, and exposes them to other systems
through a few helpers. Every consumer is behind a define that is off by default, so the world's calibration only
moves when a system owner switches it on.

## Making the data: `geogen`

```sh
dotnet run -c Release --project tools/Cli -- geogen [--seed 1337] [--mods a,b] [--out file.json] [--preview p.png]
```

Reads `map/provinces.png`, `map/provinces.json`, `map/heightmap.png` and the defines (map scale and the latitudes of
the map edges, `campaign_km_per_pixel`, `campaign_lat_top`, `campaign_lat_bottom`), writes `map/geography.json`
(about 1.4 MB, one province per line) and checks it loads. Deterministic for a given map and seed; about 2 seconds.
`--preview` draws a small picture (climate colours, rivers, passes in red, good harbours in black). Flow thresholds
and the range rule can be changed with `--minor-flow`, `--navigable-flow`, `--great-flow`, `--range-min-climb`,
`--range-min-col`.

Pipeline, all on the heightmap's grid (3,072 × 1,536 cells of 3.2 km):

1. **Height**: bytes to metres (4,500 × t^1.6 above the coastline byte 100), lightly smoothed.
2. **Climate** on a 25 km grid, twice (warm and cold half-year, the wind and rain belts moved 6° towards the summer
   pole): zonal rain and prevailing wind by latitude; sea moisture carried inland along the wind, decaying with
   distance and capped by how much vapour air holds at the cell's height (what the cap removes falls as windward
   rain, so the lee of a range is dry); cool sea air off subtropical west coasts, warm moist air off east coasts;
   continentality from a second, weaker tracer. Temperature from latitude, continentality and a 6.5 °C/km lapse rate
   at the province's settled height (30th percentile of its cells). Rain is nudged towards the existing terrain
   (deserts dry, forests not). Climate class by simplified Köppen rules.
3. **Rivers**: priority-flood fills basins (water crosses them at lake level, spreading along smooth noise so the
   channels wind); Rho8 picks each cell's strictly lower neighbour; flow accumulates runoff (rain minus
   evapotranspiration by the Budyko curve). Cells with ≥ 20 m³/s are rivers: class 1 minor, 2 navigable (≥ 60),
   3 great (≥ 600). Streams under ~20 km are dropped. Lines run between junctions, smoothed (Chaikin) and simplified.
4. **Per province**: relief, climate, the largest river and where it goes next, mouths, confluences, harbour
   quality (shelter, river mouth, depth, exposure), adjacent seas, town site score.
5. **Per border**: navigable rivers on it (a *crossing* when the river runs along it for a stretch), range crossings
   (col and climb) and passes (the lowest col within 150 km).

The world it makes (seed 1337): 3,630 river lines (~200,000 km), 289 navigable rivers reaching the sea (51 great),
1,272 provinces on a navigable river, 850 river-border crossings, 93 range crossings of which 46 are passes, 127 good
harbours of 767 coastal provinces; climates by land province: tropical 16%, savanna 16%, desert 6%, steppe 16%,
Mediterranean 3%, humid subtropical 13%, oceanic 18%, continental 2%, subarctic 6%, tundra 6%.

**The earth world** (`earthgen geography`) runs the same generator with true latitude per row and five hooks in
`GeoGenOptions`, all null for the fictional world (its output is unchanged byte for byte): `LatitudeAt`;
`RainAdjust` (rain pulled towards the real land cover); and, from `sim/Generation/Earth/EarthClimate.cs`,
`SummerShareAdjust`, `ContinentalityAdjust` and `TempAdjust`, applied per province and to each heightmap cell of
it (so runoff and the rivers see the same climate). The two half-year wind runs cannot make the summer drought of
the Mediterranean and of Iran and Turan, the monsoon front or the difference between the Atlantic and an enclosed
sea, and the zonal temperature is several degrees too cold in the hot dry lands and the tropics. `EarthClimate`
derives these from the map alone on a 12.8 km grid: water bodies (Mediterranean, Black Sea, inland seas cut off from
the ocean at straits), fetch over land from the ocean along the westerlies (ranges slow it), distance to the
Mediterranean and to the ocean on the west, which way the nearest sea lies; then a summer-drought belt (to ~46° N
by the Mediterranean, ~44° N on the Atlantic coast, 40.5° N inland, 42–43.5° N across inner Asia), the summer share
(0.40 on the Atlantic fringe to 0.68 deep inland, 0.10–0.22 under the drought, 0.92 under the monsoon),
continentality and a temperature anomaly fitted on reference stations (`docs/research/geography.md`). Land
provinces: Mediterranean 15%, humid subtropical 4%, oceanic 24%, continental 13% (before: 2%, 2%, 38%, 12%);
by people Mediterranean 19%, oceanic 38%, continental 11%.

## File format: `map/geography.json`

```jsonc
{
  "version": 1,
  "source": { "seed": 1337, "provinces": "<hash of provinces.png>", "heightmap": "<hash>" },
  "provinces": {
    "3167": { "lat": -42.1, "temp": 15.4, "temp_range": 8.3, "rain": 700, "summer_rain": 0.35, "season": 365,
              "climate": "oceanic", "elev": 42, "elev_max": 107, "rough": 1.1,
              "river": 3, "river_flow": 3693.2, "river_down": 3869, "mouth": true, "confluence": false,
              "harbour": 0.93, "harbour_sea": 3869, "harbour_at": [4415, 2431], "seas": [3869],
              "town": 0.85, "town_at": [4417, 2431], "town_why": ["mouth", "harbour", "river", "crossing", "fertile"] },
    ...
  },
  "borders": [ { "a": 15, "b": 40, "climb": 373, "col": 1133, "pass": true, "at": [3531, 225] },
               { "a": 101, "b": 140, "river": 2, "crossing": true }, ... ],
  "rivers":  [ { "class": 2, "flow": 61.2, "flow_end": 75.0, "mouth": 3700, "points": [x0, y0, x1, y1, ...] }, ... ]
}
```

- **provinces** (keyed by id; any may be left out): `lat` (° N), `temp` (annual mean °C), `temp_range` (warmest −
  coldest month), `rain` (mm/yr), `summer_rain` (share in the warm half-year), `season` (days above 5 °C), `climate`
  (`tropical`, `savanna`, `desert`, `steppe`, `mediterranean`, `subtropical`, `oceanic`, `continental`,
  `subarctic`, `tundra`, `sea`); land only: `elev`, `elev_max` (m), `rough` (mean slope m/km), `river` (0–3),
  `river_flow` (m³/s where it leaves), `river_down` (the neighbour, or the sea zone at the mouth, the largest river
  flows into), `mouth` (a navigable river reaches the sea here), `confluence`, `harbour` (0–1), `harbour_sea`,
  `harbour_at`, `seas` (adjacent sea zones), `town` (0–1), `town_at`, `town_why` (`mouth`, `harbour`, `confluence`,
  `river`, `crossing`, `pass`, `fertile`).
- **borders** (land neighbours only): `river` (largest navigable river on the border), `crossing` (it runs along the
  border, so moving across means crossing it), `climb` (m above the higher valley floor), `col` (m), `pass`, `at`.
- **rivers**: drawing lines in map pixels from upstream to downstream, with class and flow at both ends; `mouth` is
  the sea zone for lines that reach the sea. Lines that do not end in the sea end on another line.

**Loading** (`sim/Map/Geography.cs`, called from `MapLoader`): `MapData.Geography` (a `GeographyData`) or null when
the file is absent. Validation lists every problem with the file's origin: unknown climate ids, out-of-range numbers,
`river_down`/`harbour_sea`/`seas` that are not neighbours, borders between non-neighbours or with the sea, bad river
lines, river links that loop. Unknown keys are errors (as in all data). If `source.provinces` is set and does not
match the loaded `provinces.png`, the file is ignored and `MapData.GeographyNote` says why (`validate` prints it):
a mod that redraws the map without new geography gets none, not wrong data. Mods replace the file by shipping
`map/geography.json` (run `geogen --mods my_mod --out mods/my_mod/map/geography.json`).

## Helpers for other systems (`sim/Systems/Geography.cs`)

Data accessors (always on; neutral values without the file):

| helper | returns |
|---|---|
| `Geo(p)` | the `ProvinceGeo` record, or null |
| `RiverClass(p)` | 0 none, 1 minor, 2 navigable, 3 great |
| `RiverLink(p)` | next province downstream on a navigable river (class ≥ `geo_navigable_class`), or the sea zone at its mouth; −1 if none. Chains always end at a sea zone |
| `HarbourQuality(p)`, `HarbourSea(p)` | 0..1 (≥ 0.65 good); the sea zone it opens on |
| `Rainfall(p)`, `GrowingSeasonDays(p)`, `RainfallVariability(p)` | mm/yr; days above 5 °C (365 without data); CV of annual rain implied by its mean |
| climate accessors | see "As built: one climate" below |
| `Map.Geography.Border(a, b)` | the `BorderGeo` (river, crossing, climb, col, pass) or null |

Consumers, each off in `Defines.cs` and switched on in `data/common/defines/02_geography.json` once calibrated:

| define | effect | tests |
|---|---|---|
| `geo_river_crossings` | days across a border formed by a river + `geo_river_crossing_days[class]` (0, 0, 1, 2) | `RiverCrossingsAndPassesChangeTravelDays` |
| `geo_mountain_passes` | days across a pass × `geo_pass_factor` (0.8); across a range elsewhere × `geo_ridge_factor` (1.5). Never below the A* bound | same |
| `geo_river_carriage` | `CarriageCost(a, b)` (km of land carriage) × `geo_carriage_downstream` (0.2) or `geo_carriage_upstream` (0.4) along river links; plain km when off | `RiverCarriageIsCheapAlongNavigableLinks` |
| `geo_harvest_climate` | harvests by climate: yield swing × `HarvestSensitivity(p)`, harvest month per province, irrigated valleys follow the flood upstream (on since calibration; docs/design/harvests.md) | `ClimateTests`, `HarvestSensitivityFollowsRainAndSeason` |
| `geo_campaign_climate` | campaign winter, cold and food seasons from the same layer (on since calibration; docs/design/campaigning.md) | `CampaignWinterFollowsTheClimate` |

The travel hook runs once at load (`GameData.ComputeTravelTimes` → `GeographyTravel.Apply`), so it costs nothing per
tick. With every define off, the state hash of a new game and of a run are unchanged (`HashesUnchangedWithDefinesOff`).

Intended next consumers: the harvest system (yield variance × `HarvestSensitivity`, growing season and rain as
inputs); markets and trade (shortest paths on `CarriageCost`, sea legs from `HarbourQuality`); the sea (ports and
blockade at good harbours); towns (founding and growth at high `town` scores); campaign supply (river convoys along
`RiverLink`).

## As built: one climate (harvests and campaigning)

Before, three systems had their own climate: this layer, the harvest (coldness from the map row, one harvest month
everywhere) and campaigning (its own coldness and seasons from map-row latitude). Now `Geography.cs` is the one
source; the harvest and campaign code call these accessors and keep no derivation of their own.

| accessor | returns (with the file; without it, from the map row as before) |
|---|---|
| `Latitude(p)` | degrees, south negative (`ProvinceGeo.Lat`; else `campaign_lat_*` over the map rows) |
| `ClimateOf(p)`, `ClimateName(p)` | climate class id ("oceanic", "desert", …; "" without data) and its display name |
| `MonthTemp(p, month)` | mean temperature of a month (1..12): a sine year from `Temp` and `TempRange`, coldest mid-January in the north, mid-July in the south. Without data, the zonal sea-level temperature of the row latitude (`GeographyGenerator`) |
| `Coldness(p)` | 0 mild winters .. 1 long hard ones, from the coldest month (`geo_cold_mild_c` 22.5 °C → 0, `geo_cold_hard_c` −20 °C → 1); without data the old `campaign_cold_*` rule |
| `WinterSeverity(p, month, extra)` | 0..1: how far the month is below `geo_winter_mild_c` (13 °C), over `geo_winter_span_c` (14 °C), plus `extra` (high ground) |
| `WinterMonths(p)` | months with `WinterSeverity` ≥ 0.35 (the AI's "no campaigning" threshold) |
| `Rainfall`, `GrowingSeasonDays`, `RainfallVariability` | as before; `RainCv(mm)` is the rule behind the last (CV 0.2 at 800 mm, more in drier lands, 0.1..0.6) |
| `Irrigated(p)` | desert or steppe on a river of class ≥ `geo_irrigation_class` (2) |
| `FloodSource(p)` | the head of the main stem upstream (largest `river_flow` each step); `p` itself if nothing flows in |
| `HarvestMonth(p)` | month the harvest comes in (below); `harvest_month` without the climate switch |
| `HarvestSensitivity(p, breakdown)` | multiplier on the yield swing (docs/design/harvests.md); the old map-row cold rule without the switch |
| `HarvestClimate`, `CampaignClimate` | the switch is on **and** a geography file is loaded |

The accessors read the file whenever it is there; the consumers use them only when their switch is on (else the
private `Row*` fallbacks, bit for bit the old formulas): with both switches off, or without a geography file,
the state hash of a run equals the one before this change (`HashesUnchangedWithDefinesOff`,
`WithoutGeographyTheSwitchesChangeNothing`). No new data fields were needed: temperature, range, summer rain,
growing season, rivers and climate class were already in `geography.json`, so the earth map's true latitudes and
climates flow through unchanged.

## Display

- **Rivers** (`game/src/Map/RiverLayer.cs`, `game/shaders/rivers.gdshader`): one mesh of triangle strips over the
  map in every mode; the vertex shader sets the width from the zoom (width in map pixels close up, a minimum screen
  width far out) and fades minor rivers below zoom ~0.5 and navigable ones below ~0.25. One draw call.
- **Map modes** Climate and Rainfall (`game/src/UI/GeoUi.cs`).
- **Province panel**: a climate line and a river/harbour/pass line, with tooltips.

## Known gaps

- A river that crosses the middle of a province does not slow armies moving across that province.
- No lakes are drawn; rivers cross filled basins at lake level as plain lines.
- Rain has two seasons, not twelve months; the harvest's weather is one draw a year around these means, rolled in
  `harvest_month` for every province whatever its own harvest month.
- The terrain was drawn before the climate existed; consistency is enforced only for deserts and forests.
- Earth: provinces average their climate, so a narrow coast under mountains (the south coast of the Crimea, the
  Ligurian Riviera) takes the class of its hinterland; the Levant's hills are too dry (Jerusalem reads desert, the
  land cover there is scrub); the Po plain and the Pontic steppe sit on the oceanic/subtropical/continental borders.
