# Geography layers: climate, rivers, harbours, passes, town sites

Scope: the numbers behind `sim/Generation/GeographyGenerator.cs` (the `geogen` command), the helpers in
`sim/Systems/Geography.cs` and `data/common/defines/02_geography.json` (design: `docs/design/geography.md`).

This was written with almost no web access: the session's search budget was spent before this note. Two pages were
read (Wikipedia on the Köppen classification and on Blanchetaque); everything else is from memory of standard
textbooks and papers, named so it can be checked. Nothing is rated high.

Confidence:
- **med**: read on a secondary page during this work.
- **std**: a textbook rule of thumb, widely repeated (still from memory here).
- **derived**: my arithmetic or fit on the figures above.
- **UNVERIFIED**: from memory of a specific source, or a design assumption. Check before calibrating on it.

## Climate

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| map latitude | 70° N at the top row to 70° S at the bottom, linear in y | – | – | `campaign_lat_top/bottom` (the campaign seasons use the same rule) | design |
| sea-level annual mean temperature | 27 − 0.0068·lat² °C | – | °C | fit to zonal means: ~27 at the equator, ~13 at 45°, ~3 at 60°, ~−6 at 70° | derived |
| maritime / continental shift (|lat| > 35°) | +0.1 / −0.15 °C per degree beyond 35° | – | °C | fit: Edinburgh 8.5, Moscow 5.8, Novosibirsk ~2 °C at 55° | derived |
| annual range (warmest − coldest month) | 1 + |lat|·(0.13 + 0.5·continentality) | – | °C | fit: equator 1–2, Brest/Edinburgh ~11, Moscow ~26 | derived |
| lapse rate | 6.5 | 5–9.8 | °C per km | ICAO standard atmosphere; moist adiabatic ~5, dry 9.8 | std |
| water vapour scale height | 2,200 | 1,800–2,500 | m | half the column's vapour lies below ~1.5 km; e-folding ~2 km | std |
| zonal rain over the sea | 2,300 (0°), 1,000 (20°), 750 (30°), 1,050 (45–50°), 450 (70°) | – | mm/yr | shape of the zonal-mean precipitation curve (ITCZ, subtropical highs, storm tracks); values rounded | std |
| seasonal shift of the bands | 6 | 5–10 | ° latitude | the ITCZ moves ~5–10° between solstices; Mediterranean summers fall under the subtropical high | std |
| prevailing winds | trades (from E, 0–30°), westerlies (30–60°), polar easterlies | – | – | three-cell circulation | std |
| inland decay of sea moisture | 2,500 | 1,500–5,000 | km | Europe: ~800 mm on the Atlantic coast, ~600 at Moscow, ~450 on the lower Volga | derived |
| windward rain on a 2–3 km range | 2–3× lowland | – | – | e.g. western Norway, the western Alps against the Po plain | std |
| cold currents (Canaries, Benguela, Humboldt) | sea moisture ×0.3 at 18–32° off west coasts | – | – | coastal deserts at those latitudes (Namib, Atacama, Sahara coast) | derived |
| warm currents (Gulf Stream, Kuroshio) | sea moisture ×1.45 off east coasts | – | – | humid east coasts at 25–35° (S China ~1,200–1,600 mm) | derived |
| dry climates (B) | P < 20·T + 280 (≥70% of rain in summer), + 140 (30–70%), + 0 (<30%); desert below half | – | mm | Köppen as given on Wikipedia, citing Kottek et al. 2006 and Peel et al. 2007 | med |
| tropical (A) | coldest month ≥ 18 °C | – | – | same | med |
| C / D | coldest month above / below −3 °C (0 °C in some versions) | – | – | same; −3 °C kept here | med |
| tundra (E) | warmest month < 10 °C | – | – | same | med |
| Mediterranean (Cs) | driest summer month < 40 mm and < 1/3 of the wettest winter month | – | – | same; approximated with half-year totals: summer < 0.45 × winter and < 60 mm a month | med/derived |
| subarctic (Dfc) vs continental (Dfb) | fewer than 4 months above 10 °C | – | – | same | med |
| growing season | days with mean above 5 °C | – | days | the thermal growing season used in agronomy | std |
| potential evapotranspiration | 330 + 42·T, at least 150 | – | mm/yr | rough fit to Thornthwaite: ~750 mm at 10 °C, ~1,400 at 25 °C | derived |
| runoff | Fu's form of the Budyko curve, w = 2.2 | w 2.0–2.8 | – | Fu (1981); Zhang et al. (2004) fit w ~2.6 on average | UNVERIFIED |
| check: runoff | London ~170 mm, Thames basin observed ~210 mm (65 m³/s from ~10,000 km²) | – | mm/yr | derived | derived |
| rainfall variability | CV = 0.2 + 0.25·ln(800 / P), 0.1–0.6 | – | – | Conrad (1941)-type curves: ~0.15–0.2 above 800 mm, 0.3–0.4 at 300 mm, 0.5+ in deserts | UNVERIFIED |

### Earth corrections (`EarthClimate`)

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| summer-drought line, inland | 40.5 | – | ° N | Köppen maps (Peel et al. 2007): Cs/BSk reaches ~40° in inner Anatolia and Iberia's Meseta | derived |
| … by the Mediterranean / Atlantic coast | +5.5 (e-fold 200 km from the sea) / +3.8 (600 km) | – | ° | Cs to Marseille–Rome–Thessalonica (43–46° with the Rhône, Po kept out) and to Porto–Santiago (42–43°) | derived |
| … across inner Asia (east of ~40° E) | 42–43.5 | – | ° N | Tashkent, Samarkand, Bukhara: spring rain maxima, dry summers | derived |
| summer share, no drought | 0.40 coast → 0.68 deep inland (e-fold 1,300 km of westerly fetch) | – | – | London/Brest ~0.45, Warsaw ~0.6, Kazan/Moscow ~0.6–0.65 | derived |
| summer share, full drought | 0.10 coast → 0.22 inland | – | – | Lisbon, Rome, Athens: 5–15% of the year in Apr–Sep; Konya, Tehran ~20–25% | derived |
| monsoon front | 19° N (Africa, Arabia) to 22, 27, 31, 33° N at 64, 67, 71, 75° E; share 0.92 | – | – | Sahel and Sindh/Punjab rains in Jul–Sep | derived |
| continentality | westerly fetch: 0.2 on the open coast to ~0.6 at 1,000 km; ≥ hot-summer value in the drought lands | – | – | annual range: Brest ~10, Warsaw ~22, Kyiv ~25, Moscow ~28 °C | derived |
| temperature anomaly | 0.5 per degree north of 53° (Gulf Stream air), up to 1.5–4.3 in hot dry lands (more for desert cover and height), up to 6.5 in the tropics inland, −0.9 on the Pontic steppe | – | °C | least squares on ~90 station normals (1961–90); raw RMS error 3.4 → 1.5 °C, bias −2.3 → −0.6 | derived |

Checks (nearest province): Seville, Lisbon, Rome, Athens, Smyrna, Tunis, Algiers, Aleppo Mediterranean; London,
Paris, Bruges, Bordeaux, Bergen oceanic; Kraków, Warsaw, Kyiv, Moscow continental; Cairo, Baghdad desert.

The terrain already on the map was drawn from random moisture noise, not physics. To keep the two consistent the
generator multiplies rain by a smoothed terrain factor (desert ×0.3, marsh ×1.3, forest ×1.15, plains ×0.9,
tundra ×0.85), caps desert provinces below half the Köppen dry line and keeps forest provinces just above it.

## Rivers

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| drawn (minor, fordable) | mean flow ≥ 20 | – | m³/s | design: rivers worth a line at this map scale | design |
| navigable (class 2) | ≥ 60 | 30–100 | m³/s | the Thames (~65 m³/s at London) carried heavy trade and was navigable to Oxford/Henley; the Severn (~100) to Shrewsbury; small rivers with flash locks carried boats further up | UNVERIFIED |
| great river (class 3) | ≥ 600 | – | m³/s | Seine ~560 at the mouth, Loire ~840, Elbe ~870, Vistula ~1,080, Rhine ~2,300, Danube ~6,500 | std |
| flow | runoff (mm) × area (km²) / 31,557.6 | – | m³/s | unit conversion | derived |
| land cell | 3.2 km (heightmap pixel = 2 map pixels at 1.6 km) | – | km | `campaign_km_per_pixel` | design |
| routing | priority-flood depression filling (Barnes, Lehman & Mulla 2014), then Rho8 directions (Fairfield & Leymarie 1991) | – | – | standard hydrology algorithms | std |

Check against Europe: the generated world has 289 navigable rivers that reach the sea and 51 great ones over about
18 million km² of land (1.8 times Europe, with a wet tropical belt Europe lacks). Europe has roughly ten rivers
above 600 m³/s.

## Carriage by river and by land

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| river against road, England c. 1300 | 0.2 downstream | 0.2–0.5 | of road cost per km | Masschaele, "Transport costs in medieval England", *EcHR* 46 (1993); Campbell, Galloway, Keene & Murphy, *A Medieval Capital and its Grain Supply* (1993): water carriage a fraction of carting, sea cheaper still. Exact pence per ton-mile not re-checked | UNVERIFIED |
| upstream | 0.4 (twice downstream) | 1.5–3× downstream | of road cost | hauling by men or horses against the current; assumption | UNVERIFIED |
| Roman ratio, for scale | sea 1 : river ~5 : land ~30–60 | – | cost per mile | Diocletian's price edict as analysed by Duncan-Jones | UNVERIFIED |
| towns supplied by water | grain moved economically ~10–20 km by road but 100+ km by water | – | km | Campbell et al. 1993, London's grain hinterland | UNVERIFIED |

## River crossings

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| days lost to a great river without a bridge | 2 | 1–8 | days | 1346: Philip VI broke the Seine bridges from Rouen up; Edward III marched upriver to Poissy (7–16 Aug) and then spent 16–24 Aug finding a crossing of the Somme, at last the tidal ford of Blanchetaque, passable a few hours twice a day | med |
| a navigable river | 1 | 0.5–2 | days | bridges and ferries at most towns; armies lose a day to a crossing; assumption | UNVERIFIED |
| a minor river | 0 | – | days | fordable most of the year | design |

The game charges the extra days only where a river runs along a border (an army moving between the two provinces
must cross it). A river that flows from one province into the other costs nothing: the road follows the bank.

## Mountains and passes

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| land height from the heightmap | 4,500 × t^1.6 (t = 0 at the coast, 1 at the top byte) | – | m | design: median land ~360 m, 90th percentile ~1,400 m, 99th ~2,900 m, as in Europe | derived |
| a range crossing | col ≥ 600 m and ≥ 250 m above both valley floors (10th percentile of each province) | – | m | design | design |
| a pass | the lowest col among range crossings within 150 km | 50–150 km | km | the Alps have about ten main medieval passes over ~800 km (Mont Cenis, Great St Bernard, Simplon, St Gotthard, Septimer, Splügen, Brenner...); the Pyrenees four or five | UNVERIFIED |
| pass heights, for scale | Brenner 1,370; Mont Cenis 2,083; St Gotthard 2,106; Great St Bernard 2,469 | – | m | standard figures | std |
| travel over a pass | ×0.8 of the terrain's days | – | – | a mule road over the col; assumption | UNVERIFIED |
| across a range with no pass | ×1.5 | – | – | goat tracks or a detour; assumption | UNVERIFIED |

## Harbours

What made a good medieval harbour: shelter from the prevailing wind and the open sea (a bay, an estuary, a lee
behind islands or a spit), a river mouth for inland trade (London, Bordeaux, Rouen, Antwerp, Bruges by its channel),
water deep enough near the shore for cogs drawing 2–3 m, and no silting (Bruges lost the Zwin, Winchelsea and Rye
their harbours). Medieval ships were often beached or lightered, so depth mattered less than shelter. Sources:
general reading (Unger, *The Ship in the Medieval Economy*, 1980; Hutchinson, *Medieval Ships and Shipping*, 1994),
UNVERIFIED in detail.

The score (0..1) at each coastal water cell: 0.1 + 0.55 × shelter (24 rays of 80 km: how much of the horizon is
land, nearer counts more) + 0.25 (navigable) or 0.35 (great) river mouth within ~6 km + 0.08 × depth − 0.15 ×
onshore wind (unsheltered) − 0.08 on marsh coasts; each province keeps its best cell. Result: 127 good (≥ 0.65), 264
fair and 376 poor of 767 coastal provinces.

## Town sites

Classic site factors (urban historical geography; e.g. Pounds, *An Historical Geography of Europe*, 1990; Hohenberg
& Lees, *The Making of Urban Europe*, 1985; UNVERIFIED in detail): the lowest bridging point of a river and the
head of navigation, river mouths and estuaries, confluences, good harbours, the foot of a pass, a fertile hinterland
to feed the town, defensible sites. The score combines these as 1 − Π(1 − vᵢ) with: mouth 0.35 (+0.1 great), harbour
0.5 × quality, confluence 0.3, navigable river 0.15 (great 0.25), river border 0.08, pass 0.12, fertile lowland up
to 0.3. No consumer yet; meant for towns and markets.

## Harvest sensitivity

`HarvestSensitivity(p)` = 1 + 0.5 × (CV / 0.2 − 1) + 0.6 × clamp((200 − season) / 100, 0, 1), within 0.5–2.5,
where CV is the rainfall variability above. Dry, erratic places and short northern or upland seasons swing more,
which matches the pattern that marginal land suffered first (upland and northern England in 1315–17; the semi-arid
Mediterranean and steppe). The weights are design choices for the harvest agent to calibrate.
