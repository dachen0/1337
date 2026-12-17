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
`geo_season_by_place`, on in this world's defines) and the climate's yearly step. Still reading pixels or the
calendar, with their owners: `Harvest.cs` 225 and 306-307 and `HarvestCollector.cs` 57 (settlement),
`Disease.cs` 101 and 259 (disease), `ClimateGrid` (climate: its grid does not wrap; the kernel's east-west
distance should be taken round `EastKmSpan`), `GeographyGenerator` (geography: blur, slope, river graph and
distance transform stop at the seam). Distances stay in units of `campaign_km_per_pixel` (1.6 km), so march
speeds and the like keep their meaning although this map's pixels are larger.

The front end draws the map over three widths and keeps the camera within one (`game/src/Map/MapWrap.cs`):
picking, labels, rivers, trade lines, fleets and army routes cross the seam.

## Who lives where

The gazetteers that have landed in `worlds/earth/src/` (read in place) place their polities, towns and
populations as on stage 1. Land no gazetteer place reaches takes the nearest placeholder area of
`src/placeholders_1337.json`: a cited regional total for 1337 with its range, a culture and a religion, and the
gazetteer folder that replaces it (the area is ignored once that folder exists). Its land becomes tribal
placeholder realms of about 30 provinces (`placeholder_realm_provinces`), named "<area> (placeholder): <capital>"
and listed in `history/placeholders.json`. Owner tags no landed gazetteer defines (YUA before `china` lands)
leave their land to the placeholders, with a warning in `history/report.txt`.

## Crops, animals, seas and ores

- `src/map/crops.json`: staple, animals and the goods the terrain rules may not pick, by zone; written per
  province to `map/earth_provinces.json` (`staple`, `animals`). The Americas have no horses, cattle, sheep, wine
  or iron goods; the Andes keep llamas (`livestock`) and alpaca `wool`; Australia and the Pacific have no metals.
  Irrigation, terraces and other works are not here: they are the gazetteers' `works` field.
- `map/sea_climate.json` (`earthgen geography`): each sea zone's wind (from, strength) and current (towards,
  knots) in January and July, and whether a monsoon reverses it. No system reads it yet.
- `src/ore_fields_1337.json`: ore fields with coordinates, resolved to provinces by `earthgen history` into
  `common/ore_fields/00_fields.json` after the money agent's earth file.

## Rebuilding

```sh
dotnet run --project tools/Cli -c Release -- earthgen map --world globe        # fetch, prepare, generate (about 8 GB, 80 s)
dotnet run --project tools/Cli -c Release -- earthgen history --world globe
dotnet run --project tools/Cli -c Release -- earthgen geography --world globe
```

The geodata cache defaults to `$OUT/tmp/geodata` (the main checkout's `out/tmp/geodata` when `$OUT` is unset);
this world's prepared layers are `base_globe` and its heights `etopo2022_60s_globe` there. `--provinces N` sets
the number of land provinces for one build (world.json: `land_provinces`).
