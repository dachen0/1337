# The earth world

The real world on 1 January 1337, stage 1: the western Old World from 25° W to 75° E and 10° N to 72° N (Iceland to
the Indus, the Sahel and Ethiopia to the Arctic). Design: `docs/design/earth.md`.

Play it with `--world earth`:

```
dotnet run -c Release --project tools/Cli -- validate --world earth
dotnet run -c Release --project tools/Cli -- run --world earth --years 20
$GODOT --path game -- --world=earth
```

A world folder holds `world.json` (name, start date, and the `data/` folders it replaces: `map`, `history`,
`common/cultures`, `common/religions`); everything else (`common/terrain`, `common/defines`, ...) adds to or
overrides `data/common` file by file and key by key. Mods load on top of the world.

## Layout

| Path | What | Made by |
|---|---|---|
| `src/<west\|centre\|east\|south>/` | the gazetteer: polities, places, lordships, regions, wars of 1337, cultures, religions, NOTES.md | research (hand-written) |
| `src/map/` | map inputs: straits, water overrides, density anchors, desert roads, optional goods/terrain/names overrides | hand-written |
| `map/provinces.png`, `provinces.json` | province map; each province has `lat`/`lon` of its label point | `earthgen map` |
| `map/adjacencies.json` | straits (Bosporus, Dardanelles, Øresund, the Belts, Messina, Bonifacio, Kerch, Gibraltar, Bab-el-Mandeb; not the Channel) | `earthgen map` |
| `map/heightmap.png` | half-resolution heights (sea 0–100 by depth, land 101–255 as the geography layers decode it, 5,500 m at 255) | `earthgen map` |
| `map/projection.json` | the projection and frame (see below) | `earthgen map` |
| `map/earth_provinces.json` | per province: lat, lon, area, waste, landmass, modelled density, river class, coast, elevation, roughness, land-cover shares | `earthgen map` |
| `map/geography.json` | climate, rivers, harbours, passes, town sites (the shared geography format) | `earthgen geography` |
| `history/setup.json`, `characters.json` | countries, provinces' pops, armies; rulers, spouses, children, houses | `earthgen history` |
| `history/polities.json` | realm facts the game does not read yet: overlord, realm type, imperial membership, regnal name, strength | `earthgen history` |
| `history/lordships.json` | great fiefs: realm, seat (and its province), kind, house, head (given name, birth year), `head_rules` (the tag whose ruler is the head, e.g. ENG for Gascony), autonomy, provinces inside the realm | `earthgen history` |
| `history/realms.json` | per country: realm type from the gazetteer, provinces of royal places that start in the domain, the domain's share where `src/domains_1337.json` gives one | `earthgen history` |
| `history/diplomacy.json` | wars, homages, tributes, alliances, truces and claims live on 1 January 1337 | `earthgen history` |
| `history/report.txt` | coverage, gaps, tag renames, duplicate places, realms against regional totals | `earthgen history` |
| `common/cultures`, `common/religions` | from the gazetteer, plus `unassigned` for land no place reaches | `earthgen history` |
| `common/terrain/10_wasteland.json` | the impassable wasteland terrain | hand-written |
| `common/terrain/90_earth_capacity.json` | base terrains with capacity and land jobs scaled to hold the real population | `earthgen history` |
| `common/defines/50_earth.json` | define overrides (row latitudes; the scale is the fictional world's 1.6 km/px) | hand-written |

At a new game each lordship becomes a lord of the realm system (`sim/Systems/StartHistory.cs`): its house founded
before the start so it grows a family, then named as the gazetteer has it; a head who rules another realm (Gascony,
Ponthieu: Edward III) holds it through his own house. The crown's domain grows from the capital over the land the
lordships leave, with the royal places; the realm system cuts the rest into lordships of its own. Church lands,
towns, Orders and leagues are ordinary lords until their systems exist: each is one call in `PlanHistoryLordships`.
`polities.json` is not loaded by the game; it keeps what the gazetteer says for the titles work.

## Rebuilding

```
dotnet run -c Release --project tools/Cli -- earthgen [map|history|geography] [--geodata <cache>]
```

Without a step it runs all three. `map` needs the geodata cache (default `~/.cache/earthgen`, or `--geodata`, or
`$EARTHGEN_GEODATA`); when the prepared layers are missing (or with `--prepare`) it runs, with `python3` (numpy,
Pillow):

```
python3 -I tools/earthgen/fetch.py <cache>                  # download Natural Earth and ETOPO 2022 (about 300 MB)
python3 -I tools/earthgen/prepare.py worlds/earth <cache>   # project and rasterise into <cache>/base (about 10 s)
python3 -I tools/earthgen/stats.py worlds/earth <cache>     # province counts and median areas by present-day area
```

The downloaded data are never committed; the generated files are, so the game runs without them. `history` and
`geography` need only the committed map. The generator is deterministic for a given seed and inputs; options:
`--seed`, `--provinces` (land provinces to aim for), `--seas`, `--density-exponent`.

## How the map is made

- **Projection.** Equidistant conic on a sphere (R 6,371 km), central meridian 25° E, standard parallels 28° N and
  62° N: true along every meridian, and along parallels to within 4% between 22° N and 66° N (scale 1.119 at 10° N,
  1.043 at 20°, 0.991 at 30°, 0.962 at 40°, 0.956 at 45°, 0.957 at 50°, 0.967 at 55°, 0.988 at 60°, 1.025 at
  65°, 1.126 at 72°). 1.6 km per pixel, 6,100 × 4,364 pixels, cut 4,880 km either side of the central meridian and
  from 72.4° N to 9.6° N along it. Land in the frame outside the extent is wasteland unless a gazetteer place is
  near. Provinces store their true latitude and longitude: seasons, harvest cold, disease warmth and every distance
  (great circle) use them.
- **Density.** People per km² modelled from land cover (Natural Earth I), latitude, height and roughness, rivers
  (in arid land the river valleys carry the people), coasts and places; calibrated to rough 1330s figures at
  anchor points (`src/map/density.json`), then to the gazetteer's regional populations near their places.
- **Provinces.** Seeds sampled along a Hilbert curve with intensity ∝ density^0.65 (bounded to 650–90,000 km²),
  grown over land with costs that make borders follow rivers (non-arid) and ridges, two Lloyd relaxations. Land
  where the model expects almost nobody (and ice, and land outside the extent) becomes large impassable wastelands;
  desert roads in `src/map/routes.json` stay passable. Lakes over 460 km² are water (one zone each below
  100,000 km²); sea zones grow with distance from land.
- **Terrain** from roughness, height, land cover and latitude; **goods** by terrain and latitude rules with an
  override table (`src/map/goods.json`, optional); **names** from the largest gazetteer place, else the largest
  Natural Earth place (modern names can be mapped or dropped in `src/map/names.json`), else a geographic region or
  "<nearest place> <kind of country>".

## How history is assembled

Every gazetteer region folder under `src/` is read (missing ones are fine). Tags fixed by the design belong to their
region; other colliding tags are renamed and reported. Places within 5 km of a place from another region are one
place (the region that defines the owner's tag wins). A province takes owner, culture, religion, region and
lordship from its largest place, else from the place deciding the nearest province overland (no sea crossings, no
wastelands) within 160 km (350 km where fewer than 2 people live per km²). Populations follow the density model,
scaled to each region's `population_k` with its towns placed where they stand; classes: nobles 1.2%, clergy 1.5%,
burghers the urban share (at least 3%). Land no place reaches is split into placeholder realms (tags `Q..`, culture
and religion `unassigned`), so the world runs with any amount of gazetteer. Rulers, spouses and children become
`characters.json` (succession: `ottoman` → agnatic; `tanistry` and `republic` → elective).
