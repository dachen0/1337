# north_america gazetteer, 1 January 1337: notes

America north of the Mesoamerican farming frontier: northern Mexico and Baja California, the Southwest, California,
the Great Basin and the Plateau, the Northwest Coast, the Plains, the Mississippi valley and the South-East with
Florida and the Keys, the North-East and the Great Lakes, the subarctic and the Arctic, Alaska with the Aleutians,
St Lawrence Island and the Pribilofs, Greenland (the Norse settlements and the Thule Inuit) and Bermuda. Hawaii is
oceania's, Iceland the west region's, Chukotka the northeast region's. Schema: `docs/design/earth.md` (Stage 2,
Stage 3 and the additions of 17 December 2026) and `docs/design/orders.md`.

Nobody here kept a written record in 1337 except the Norse of Greenland. Archaeology (with radiocarbon and
tree-ring dates), and accounts written from 1528 on, carry the weight. Every polity's `strength` says which. Most of
the land belonged to peoples without states, recorded as `"owner": null, "people": "<name>"`.

## Counts

| file | records |
|---|---|
| `polities_1337.json` | 24 polities (all `circle`, all with an "(unrecorded)" ruler) |
| `places_1337.json` | 1,376 places: 75 towns, 1,301 rural anchors; 71 owned (11 by NOR), 1,305 of peoples without states; 7 uninhabited (pop 0); 364 ports |
| `lordships_1337.json` | 3 (the Greenlanders' community and the bishopric of Garðar under NOR; Emerald under NTZ) |
| `regions_1337.json` | 193 regions, 2,944 thousand people; 32 works |
| `wars_1337.json` | 5 records: 4 `tributary` (Greenland to NOR; the south Florida towns and Lake Okeechobee to the Calusa; the Casas Grandes uplands to Paquimé), 1 `trade` (the Norse and the Thule) |
| `cultures.json` | 136 (`siberian_yupik` shared with the northeast region and `pame` with the mesoamerica branch, each with the same id, name, group and colour) |
| `religions.json` | 20 (`catholic` shared) |
| `resources_1337.json` | 53 deposits (33 worked, 20 unknown and unworked), 25 goods, 193 crop records (one per region), 217 money records (one per polity, one per region) |

About 359 people names are used on places. They are the names of the 16th- to 18th-c. peoples, with "ancestors"
added where archaeology links them (for example "Powhatan ancestors"), or archaeological names where it does not
("Initial Coalescent villagers", "Oneota", "Fort Ancient").

**Tags:** MVL, ETW, SPI, ANG, KCD, LBN, CSP, HWI, MRY, LKJ, BTC, RDL, SBN, HLW, IRN, MUL, TCR, NTZ, WVL, BTM, CLS,
CSG, PGR, CGR. Two were changed when I checked them: Mulberry is MUL (MLB is in india), and **Paquimé is CSG**
(PQM is the Poqomam on the mesoamerica branch). None clashes with any region on `main` or with the polities on the
mesoamerica and south_america branches. The oceania branch has no file yet. NOR (Norway) is the centre region's
polity. Its Greenland places and lordships are here, and NOR is not redefined.

## How to read the sources

Every `source` or `sources` entry carries one of four marks:

- **[read]**: a page I read during this work, nearly all Wikipedia articles (Cahokia, Moundville, Etowah, Spiro,
  Angel, Kincaid, Lake Jackson, Bottle Creek, Town Creek, Castalian Springs, Hiwassee Island, Winterville, Battle
  Mound, Plaquemine culture, Emerald, Anna, Calusa, Paquimé, Hohokam, Casa Grande, Pueblo Grande, Crow Creek, Fremont,
  Southern Athabaskan, Iroquois, Wampum, Chumash, Thule, Dorset, the Norse settlements, Bishop of Garðar, Population
  history of the Indigenous peoples of the Americas), plus the abstract of Milner and Chaplin (2010).
- **[second hand]**: a work cited through another (Kroeber 1925, Cook 1976, Fontaneda, Ívarr Bárðarson, Le Page du
  Pratz).
- **[memory]**: a standard work I know but did not reopen (the Handbook of North American Indians volumes, Hudson,
  Anderson, Knight and Steponaitis, King, Whalen and Minnis, Seaver, Gulløv, Snow, Sauer).
- **estimate**: my own figure. All regional population splits and all fighting strengths are estimates.

17 of the 24 polities cite at least one source I read. In `places_1337.json`, 19 notes rest on a page I read and
70 town populations are marked "population a guess". Coordinates were set from the site literature and then checked
against Natural Earth 10 m land and minor islands. Thirteen small islands lie off the 0.1° grid but within 3 km of
Natural Earth land.

## Extent and the line with mesoamerica

The mesoamerica gazetteer drew the frontier (its NOTES: "Extent and the lines with the neighbours"), and I follow
it. Theirs: the Tahue of Culiacán (the line at about 25.2°N on the Mocorito); the Sierra Madre Occidental with the
Cora, Huichol and Caxcan inside; Los Altos; the Lerma from La Piedad to Acámbaro; Querétaro and the Sierra Gorda
(Pame); Río Verde; and the Huasteca to the Guayalejo and the Sierra de Tamaulipas at about 23°N. Mine: the Sinaloa,
Fuerte, Mayo and Yaqui farmers, Sonora and Chihuahua, the Tepehuán, Acaxee and Xixime, the Zacateco, Guachichil and
Guamare plateau (with the Bajío north of the Lerma), Coahuila, Nuevo León and Tamaulipas north of the Huasteca, all
of Baja California, Florida and the Keys, and Bermuda. The Revillagigedo are theirs (they hold Socorro). The
Bahamas, Cuba and the Caribbean are theirs.

**My border anchors**: Mocorito, Guasave (Sinaloa delta), Badiraguato, Tamazula, San Dimas (Xixime), Mezquital
(Southern Tepehuán), Nombre de Dios (Durango), Chalchihuites (Alta Vista), Zacatecas (Zacateco), Aguascalientes,
Lagos (Los Altos), León (Bajío), Irapuato (Bajío), San Miguel (Guamare and Pame), Tunal Grande (San Luis Potosí),
Ciudad del Maíz (Pame north, with their `pame` culture), Ocampo caves, Sierra de Tamaulipas, and Soto la Marina mouth.
Facing Cuba and the Bahamas: Key West, Upper Keys, Dry Tortugas, Tequesta (Miami river).

## Population: the range in the literature and the figure used

Estimates for America north of Mexico at contact run from 0.9 million (Kroeber) to 18 million (Dobyns 1983). Others:
Ubelaker 1.2–2.6M, Snow 3.44M, Denevan 3.79M, Milner 3.8M, Thornton 7M; all [read] in the Wikipedia table.
Dobyns's figures rest on assumed epidemic losses before any observer and are widely rejected (Henige, Snow). Milner
and Chaplin (2010) [read, abstract] model the East at 0.5–2.6M about 1500 and the continent north of Mesoamerica at
1.2–6.1M. Their preferred band for the East, 0.8–1.6M, I have [second hand].

**Figure used: about 2.94 million**, of which 0.40M is northern Mexico (outside most of the series above) and 4,000
is Greenland. The other 2.54M sit inside Milner and Chaplin's range, above Ubelaker and below Thornton. 1337 is not
1500. The central Mississippi valley and the Ohio confluence ("the Vacant Quarter") still held towns that were empty
by 1450, while the North-East and the Plains villages grew after 1337. So I set the East (1.5M) at the top of Milner
and Chaplin's preferred band, not in the middle. The figure is a world setting: changing the area totals (comment
lines in `regions_1337.json`) changes nothing else.

| area | thousands | km² (Voronoi of the places) | per km² | basis |
|---|---|---|---|---|
| Greenland | 4 | 0.50M | 0.008 | Norse 2,400 (Eastern 2,000, Western 400; the peaks were 4,000–5,000 and 1,000 [read]); Thule 1,600 (estimate) |
| Arctic Canada | 10 | 2.30M | 0.004 | half the 19th-c. Inuit (estimate) |
| Alaska | 70 | 1.40M | 0.05 | 60,000–80,000 at Russian contact [memory] |
| Subarctic | 60 | 5.63M | 0.011 | the low side of the Handbook vol. 6 figures [memory] |
| Northwest Coast | 175 | 0.50M | 0.35 | Boyd, Handbook vol. 7: about 180,000–200,000 [memory] |
| Plateau | 70 | 0.62M | 0.11 | Boyd and Walker, vol. 12: 75,000 [memory], less the Klamath and Modoc counted with California |
| California | 305 | 0.38M | 0.81 | Cook 310,000 (Kroeber 133,000) [second hand], with the Klamath and Modoc (5,000) |
| Great Basin | 40 | 0.96M | 0.04 | Leland, vol. 11 [memory] |
| Southwest (US) | 200 | 0.64M | 0.31 | peak about 1300, then a fall by a third or more by 1450 (Hill, Clark, Doelle and Lyons 2004) [second hand]; my figure |
| Northern Mexico | 400 | 1.24M | 0.32 | Sauer (1935): about half a million at contact [memory] |
| Plains | 110 | 2.64M | 0.04 | estimate |
| Midwest and Ohio | 300 | 1.70M | 0.18 | share of the East's 1.5M |
| South-East and Florida | 900 | 1.25M | 0.72 | share of the East's 1.5M |
| North-East | 300 | 0.91M | 0.33 | share of the East's 1.5M |

Within each area, I shared the total among the regions by the density of known sites and of the 16th–18th-c.
peoples. Those shares are mine. The towns are small: Paquimé (2,500) and Etowah (2,000) are the only places of 2,000
or more, so `urban_share` is 0 except in `nam_mx_paquime` (0.18) and `nam_se_etowah` (0.07).

## Polities: what the evidence shows, and why these and not others

The brief's test is rule over others: tribute, labour or tax. North of Mexico, only archaeology can show it. The
signs I took as enough are: a paramount town with platform mounds and a plaza; smaller single-mound centres in the
same valley; elite graves with regalia; and works (mounds, palisades, canals) beyond what one village could build.
Each polity is a `circle` (a paramount town ruling the valley's villages through their own heads). Each ruler is
"(unrecorded)" with a `title`, and `in_kind` is 1.0.

| tag | polity | capital | places | the day |
|---|---|---|---|---|
| MVL | Moundville | Moundville | 3 | after 1300 a necropolis and elite seat; still paramount of the Black Warrior valley |
| ETW | Etowah | Etowah | 5 | Wilbanks phase, at its peak 1325–1375 |
| SPI | Spiro | Spiro | 2 | ceremonial and burial centre of the Arkansas valley (Norman to Spiro phase) |
| ANG | Angel | Angel | 3 | palisaded town on the Ohio |
| KCD | Kincaid | Kincaid | 3 | palisaded town; the Great Salt Spring within its reach (inference) |
| LBN | Lilbourn | Lilbourn | 2 | Cairo Lowland mound town |
| CSP | Castalian Springs | Castalian Springs | 2 | near its end (c. 1100–1350) |
| HWI | Hiwassee Island | Hiwassee Island | 2 | Dallas phase begins |
| MRY | Mount Royal | Mount Royal | 1 | St Johns II paramount |
| LKJ | Lake Jackson | Lake Jackson | 6 | Fort Walton capital, ancestor of Apalachee |
| BTC | Bottle Creek | Bottle Creek | 3 | Pensacola culture centre |
| RDL | Rood's Landing | Rood's Landing | 3 | lower Chattahoochee |
| SBN | Oconee (Shoulderbone) | Shoulderbone | 3 | the seat among the Oconee centres is a guess |
| HLW | Hollywood (middle Savannah) | Hollywood mound | 1 | Hollywood phase (c. 1250–1350), near its end |
| IRN | Irene | Irene | 1 | Savannah mouth |
| MUL | Mulberry (Wateree) | Mulberry | 1 | the later Cofitachequi's valley |
| TCR | Town Creek | Town Creek | 1 | Pee Dee centre |
| NTZ | Natchez Bluffs | Anna | 3 | Anna giving way to Emerald (Emerald a lordship) |
| WVL | Winterville | Winterville | 1 | Plaquemine centre of the southern Yazoo |
| BTM | Battle Mound | Battle Mound | 1 | Red River Caddo |
| CLS | Calusa | Mound Key | 3 | fishing chiefdom; its tribute is known from the 1560s |
| CSG | Paquimé | Paquimé (Casas Grandes) | 3 | Medio period at its height |
| PGR | The Salt River canal communities | Pueblo Grande | 4 | Hohokam canal communities of both banks (`body: council`) |
| CGR | Casa Grande (middle Gila) | Casa Grande | 3 | Hohokam canal communities of the middle Gila (`body: council`) |

**Succession.** For the Mississippian and Florida chiefdoms I wrote `lineage` with `descent: uterine, electors: kin`
(Calusa and Paquimé: `any`). This is **projection**: it comes from the Natchez, Creek, Chickasaw, Cherokee and
Timucua of the 16th–18th c. (Hudson), and every record says so. Archaeology shows hereditary rank, not the rule that
passed it on.

**Hohokam.** The canal system was the unit of rule: labour to clean and rebuild main canals 20 m wide had to be
called across many villages. Pueblo Grande, Mesa Grande and Casa Grande sat on platform mounds at the canal heads.
Each polity has a council (`body: council`, members unrecorded), following Abbott's reading. Whether one house headed
each canal is unknown. The Salt's two banks (Pueblo Grande on Canal System 2, Mesa Grande on Canal System 1) are
**one polity, PGR**. They drew on one river and their canal heads lay 12 km apart. I first wrote them as two (PGR
and MSG), but the whole-Earth map's Phoenix province holds both and Casa Grande too, so only one could be a
country. That they answered to one council is my judgement, not a finding. Casa Grande (CGR) also holds Casa
Blanca, a Classic platform-mound village on the Gila in the Gila Bend province, so it has a province of its own.
Its capital lies in PGR's province, so the assembler reports that and uses Casa Blanca's province.

**Not made polities (peoples):**

- **Cahokia.** By 1337 it had shrunk to scattered farmsteads round a burial ground. The pages I read give "abandoned
  by 1350" in the text and "by 1400" in the table. It has no ruler on record and no sign of rule over others. It is a
  small place (300 people) of the American Bottom Mississippians.
- **The Pueblos.** Each town governed itself; nothing shows rule above the town. They are peoples by language group
  (Hopi, Zuni, Keres, Tewa, Tiwa, Towa, Tano, Piro), with town populations.
- **The Iroquois League.** Most date it to about 1450. Mann and Fields argue for 1142 from an eclipse [read]. I take
  the majority view: in 1337 the Five Nations' ancestors lived in palisaded villages of the Oak Hill and Chance
  phases, with no league and no state.
- **The Northwest Coast.** Ranked houses with chiefs, commoners and slaves, but no rule above the village or house
  group. They are peoples, and dense enough (0.35/km²) that the assembler's tribal rule may make some of them
  `tribal` polities.
- **Coosa, Apalachee, Ocute, Cofitachequi, Chicaza** are 16th-c. names. Where a 1337 centre is their ancestor, the
  polity carries the archaeological name and the note gives the later one.

## Judgement calls that matter for play

1. **The Western Settlement stands on the day.** Ívarr Bárðarson found it empty some time after 1341 [second hand],
   and the insect evidence at Gården under Sandet puts the end in the 1350s–60s [read]. I record 400 people (from a
   peak of about 1,000), failing.
2. **Garðar's bishop is Árni** (1315 to about 1348) [read]. After him the bishops lived in Norway.
3. **The Thule are in Greenland and the Dorset almost gone.** The Thule crossed Smith Sound in the 13th c. and reached
   Disko and Norðrsetur, where the Norse hunted. The Dorset (Tuniit) ended about 1300, with dates as late as about
   1350 in places [read]. I keep one Tuniit remnant at Diana Bay (Ungava), marked with "?". The Sadlermiut are not
   Dorset (2012 genetics) [read].
4. **No Athabaskans in the Southwest.** Their arrival is dated anywhere from the 11th to the 16th c. on thin
   evidence [read]. I place none in 1337. Dinétah is an empty anchor with that note.
5. **The Hohokam canals still run.** The great floods that broke the canal heads came in the mid- and late 14th c.
   [read]. On the day the Civano-phase system is whole.
6. **Paquimé is at its height.** The revised dates put the Medio period at about 1200–1450; Di Peso dated a burning
   to about 1340 [read]. The town is CSG, with 2,500 inside.
7. **Crow Creek is before the day.** Zimmerman dates the massacre to about 1325; the Wikipedia page says "mid-14th
   century" [read]. I treat the village as destroyed (its ditch is a `broken` work). The Initial Coalescent villages
   of the Big Bend remain.
8. **Natchez Bluffs.** The Anna phase ends about 1350 and Emerald's begins [read]. Anna is the capital and Emerald a
   lordship (kind `lay`; the loader rejects other kinds) of the same polity.
9. **Moundville after 1300**: the residents had left, but the elite stayed and the valley's dead were brought to it
   [read]. I keep it as a polity with a small town (1,000).
10. **Spiro**: the same pattern. Residents left about 1250, and the mound centre was the seat and burial ground of
    its rulers until about 1450 [read].
11. **Beans came late to the East.** They were common in the South-East and Midwest by the 14th c. and in the
    North-East only from about 1300 (Hart and others) [second hand]. The crop notes say so.
12. **No farming north of** the St Lawrence at Stadacona, Lake Simcoe, the Red River at Lockport (maize there is
    dated about 1400 and not shown for 1337) and the upper Missouri (the Hidatsa ancestors).

## Ties (`wars_1337.json`)

- `greenland_skattr`: NOR over the Norse Greenlanders (`people`, `lordship: nor_greenland`, `region:
  nam_gl_eystri`), tribute since 1261: the king's tax and fines in kind and the royal trade from Bergen [read]. The
  places are NOR's already; the record carries the terms. It names no vassal tag, so EarthHistory makes no pair from
  it.
- `nordrsetur_thule`: trade between NOR and the Thule Inuit (`people`, `region: nam_gl_disko`), uncertain. The
  evidence is Norse iron, copper, chain mail and wool in Thule sites from Ellesmere to Disko, and the Kingittorsuaq
  runestone. No fighting is recorded before 1379.
- `calusa_tribute`, `calusa_mayaimi`: the Calusa over the Tequesta and Glades peoples and the Belle Glade people of
  Lake Okeechobee. This is from the 1560s accounts, inferred for 1337.
- `paquime_hinterland`: Paquimé over the Medio-period villages of the uplands (Whalen and Minnis), inferred.

**Left out for want of a tag on either side** (see "What the schema could not express"): the Crow Creek massacre;
the Norris Farms 36 dead (Oneota against the last Spoon River Mississippians, about 1300); the Northwest Coast's slave
raids; the Plains–Pueblo trade at Pecos, Gran Quivira, Taos and Picuris (bison meat and hides and Alibates flint for
maize, cloth and turquoise).

## Works (`regions_1337.json`, `works`)

32 works. **Canals**: the Salt River's Canal Systems 1 and 2 (some 500 km of main canal in all, perhaps
10,000–20,000 ha served; an estimate), the Casa Grande canal, and the Pine Island canoe canal. **Reservoirs and
terraces**: Paquimé's water system; the trincheras check dams of the Casas Grandes uplands; Cerro de Trincheras;
the Chama gravel-mulch fields; the Oneota ridged fields at La Crosse; the Michigan garden beds. The last three are
recorded as `terraces`, the nearest kind. **Walls**: the palisades of Etowah, Angel, Kincaid, Lilbourn, Towosahgy,
Town Creek, Shoulderbone, Arzberger and the Mohawk villages, all `good`. Moundville, Cahokia and Crow Creek are
`broken`. **Weirs** (kind `weir`, as seasia uses it): the Comox fish traps, the Babine and Klamath salmon weirs, and
the Lake Cahuilla fish traps. **Irrigation**: the hay-field channels at Garðar and Brattahlíð. **Out of use**
(`broken`): the Chaco roads and the Mesa Verde reservoirs. Work states follow the other regions' usage (`good`,
`neglected`, `broken`).

## For money and production

- **No metal was smelted.** Native copper (Keweenaw, Isle Royale, the Coppermine, Chitina) and the Cape York
  meteoric iron were hammered cold. Galena was a pigment and mica a regalia stone. The Norse imported their iron.
- **Unknown and unworked**: the Mother Lode, Comstock, Klondike, Nome, Juneau, Black Hills, Leadville, Butte, Bisbee,
  Tombstone, Coeur d'Alene, Sudbury, Mesabi, Dahlonega, and Zacatecas, Guanajuato, Parral, Santa Eulalia, Batopilas
  and Mapimí silver. Zacatecas and Guanajuato lie north of the frontier and are mine, as mesoamerica's notes say.
- **Money**: there is no coin anywhere in the region. Southern and central California used Olivella shell beads,
  counted on strings (the Chumash bead-makers of Limuw) [read]. North-west California, the coast and The Dalles used
  dentalium. The Norse reckoned in ells of wadmal and paid their dues in walrus ivory. Everywhere else is "no money".
  Wampum is 17th-c. [read].
- **Crops and animals**: maize, beans and squash with sunflower and the old Eastern crops (`maize_beans`, 90
  regions); canal maize and cotton for the Hohokam and Paquimé (`irrigated_valley`, 3 regions). The only domestic
  animals are the dog, the turkey in the Southwest and Paquimé, and the scarlet macaw bred at Paquimé. The Norse kept
  cattle, sheep, goats and a few horses. The 102 forager regions and the Norse pastoral regions have no `farming`
  value, because no production system fits them.

## Peoples without states: density

All 1,305 unowned places carry a people, with their numbers in the regional totals. By area, the densities run from
0.004/km² (Arctic Canada) to 0.81/km² (California). By the 0.5/km² test of earth.md, the assembler's `tribal` rule
will catch California, the South-East's dense valleys (the St Johns, Tampa Bay, the central Mississippi valley) and
parts of the Northwest Coast. The Arctic, the subarctic, the Great Basin and the high Plains stay **unheld country
with its people** (17 December rule). Peoples who were raided, taxed or hired (the Glades peoples by the Calusa, the
Medio-period villagers by Paquimé, the Thule by the Norse at Norðrsetur) carry records.

**Waste (nobody lived there)**: the Greenland ice cap and the south-east Greenland coast (probably not reached by
the Thule before the 15th c.); the western Queen Elizabeth Islands, the Sverdrup Islands, Axel Heiberg and north Banks Island;
the high-Arctic ice caps. **Uninhabited islands recorded as places** (pop 0, `"uninhabited": true` as mesoamerica
writes it): the Pribilofs (St Paul, St George), St Matthew, the Dry Tortugas, Sable Island, Isla Guadalupe and
Bermuda.

## Open points between regions

- **NOR (centre)**: the 11 Greenland places and two lordships are NOR's. The coordinator's brief said Iceland was in
  the centre region; it is in the **west** region (`isl_iceland`, culture `icelandic`, group `norse`). My
  `greenland_norse` culture is also in group `norse`.
- **northeast**: `siberian_yupik` is shared (same definition). St Lawrence Island, the Diomede on the American side
  and all of Alaska are mine; Chukotka is theirs.
- **mesoamerica**: the frontier is theirs, and my anchors are listed above. `pame` is shared (their definition).
  Paquimé's shell, copper bells and macaws tie it to the west Mexican (Aztatlán) trade; a `trade` record between CSG
  and AZT can be added once both are on `main`. Clarión (Revillagigedo) is on no list: Socorro is theirs, and
  Clarión would sit best with it.
- **oceania**: Hawaii is theirs. Nothing of mine lies west of the Aleutians (Attu at 173.2°E).

## Problems found in neighbours' files (not edited)

- `siberian_shamanism` has two definitions on `main`: "Siberian shamanism", #8a7d5a (northeast), and "Tungus,
  Yukaghir and Yeniseian shamanism", #7a6a4a (china, inner_asia). I avoided the id and gave St Lawrence Island
  `inuit_traditional`.

## What the schema could not express

- **A war or raid between two peoples without tags** (Crow Creek, Norris Farms, Northwest Coast slave raids, the
  Plains–Pueblo trade). A record needs a tag on one side. A `"peoples": [..]` form would carry them.
- **Uninhabited places**: `"uninhabited": true` and `"people": "(none: uninhabited)"` follow the mesoamerica
  convention; earth.md has no field for it. Bermuda has culture and religion `null`, since no people lived near; the
  loader accepts this.
- **Work kinds**: `weir` (fish), and ridged fields and gravel-mulch fields recorded as `terraces`. `road` for the
  Chaco roads.
- **Farming systems**: nothing on the list fits Norse hay-and-byre farming or foragers. Eastern maize is put under
  "Maize and beans (milpa)", and canal maize under "Irrigated valley" (whose listed crops are wheat and barley).
- **Lordship kinds**: the loader accepts only lay, church, town, order and league. Emerald, a native chief under the
  paramount, is `lay`.
- **New ids used**: money means `shell_beads`, `dentalium`, `walrus_ivory`; deposit kinds `meteoric_iron`,
  `turquoise`, `obsidian`, `flint`, `pipestone`, `whetstone`, `mica`, `soapstone`, `lead`.

## Validator and loader

`validate.py` (scratch, `out/tmp/north_america_work/`) checks:

- the JSON with `//` comment lines, and required fields;
- tags (three capitals) and culture and religion ids against every region on `main` and against the mesoamerica and
  south_america branches' files (oceania has none), and shared definitions for sameness;
- polity, place, lordship, region, war, work, deposit, good, crop and money references;
- `people` records' regions;
- section sums in `regions_1337.json` (each area's comment line equals its regions' sum; total 2,944);
- places closer than 5 km to one another or to another region's places, and place names used elsewhere;
- every place on Natural Earth land (grid, then within 3 km of a coastline for small islands);
- no Old World crops or animals outside the Norse regions, no coin;
- coverage. In settled land (east of 97°W and south of 46°N) no cell is over 120 km from a place; elsewhere none is
  over 300 km. The largest gap is 289 km, in the Ungava interior. Excluded from this check are other regions' land
  (Chukotka, Iceland, Hawaii, the Revillagigedo, the Caribbean, and Mesoamerica south of the line) and the waste
  listed above.

It runs clean (0 errors). The remaining warnings are deposits more than 60 km from a place (Obsidian Cliff, Butte,
Bisbee and others, in empty country) and Natural Earth name matches, all of them same-name towns elsewhere.

`dotnet run -c Release --project tools/Cli -- earthgen history --world earth` loads the region with no data error
(534 polities, 16,837 places from 11 regions). The map has no American provinces yet, so every region of mine is
reported "has no province", the lordships "decide no province", and NTZ "is not a country of the map". I restored
the files it wrote outside this folder with `git checkout`.

`dotnet run -c Release --project tools/Cli -- earthgen history --world globe` (after merging `main`, which brought
the whole-Earth world) assembles 13 regions with no data error. North America fills 877 provinces with 2,945k people
against the regions' 2,944k (+0%). Every polity has a province of its own; CSG, NTZ and NOR are countries. What it
still reports for this region:

- `nam_bermuda` has no province. The island is too small for the map, so its record (pop 0) places nothing.
- `nor_gardar` (the bishopric) decides no province. Garðar lies in the same province as Brattahlíð, where the
  crown's lordship `nor_greenland` outweighs it.
- CGR's capital Casa Grande lies in the Phoenix province, which PGR wins. The assembler uses CGR's other province
  (Gila Bend, with Casa Blanca) and says so.

**Fitting the map.** The first globe run left 7 of my regions without a province: a province takes the region of
the heaviest places inside it, and theirs were outweighed or tied (ties go to the lower id). I did not move places to
win provinces. Where the map's provinces could not part two peoples, I joined their regions; elsewhere I added an
anchor where a people lived:

- the Tonto basin (Salado) is joined to the Salt River valley (`nam_sw_salt`, 37k), in the Phoenix province;
- Acoma is joined to the Keres region (`nam_sw_keres`, 29k), whose Rio Grande towns share a province with the
  Galisteo basin;
- the Klamath basin (Klamath and Modoc, 5k) is joined to the Pit River and Mount Shasta (`nam_ca_northeast`, 14k);
  their 5,000 now count under California rather than the Plateau;
- the Willamette, Umpqua and Rogue valleys are joined to the Oregon coast (`nam_nw_oregon_coast`, 24k);
- the hill Nisenan (Yuba, Auburn) go from the Patwin region to the Maidu (`nam_ca_maidu`, now 22k; `nam_ca_patwin`
  19k), which lets the Wintu region win the Chico province;
- Tecoripa, a Pima Bajo anchor, is added in the Sierra Madre foothills of Sonora;
- the Salt's two canal polities are joined (PGR, above), and Casa Blanca is added to CGR.

The totals by area are the same as before, apart from 5,000 moved from the Plateau to California. The resources file
now has a crop record for every region, an empty one for the two uninhabited ones (Bermuda and the Pribilofs), since
the assembler asks for one. I restored the files the run wrote outside this folder with `git checkout`.

## Reconciliation (December 2026)

Changes made by the reconciliation pass over all thirteen gazetteers (the full list, with what needs code and the
owner, is `worlds/earth/src/RECONCILE.md`). Shared cultures and religions now carry `"home"`: the region whose
people or adherents were most of them, whose definition every other copy repeats word for word.

- `paquime_aztatlan` (trade, uncertain) added between CSG and mesoamerica's CLN and AZT, as the open point asked.
  Sources: Wikipedia, Paquimé [read, December 2026] (copper bells and ornaments, marine shell beads, scarlet macaws
  bred from Mesoamerican stock); Whalen and Minnis 2001 and Kelley 2000 [memory].
- Clarión is in mesoamerica's file beside Socorro.
- Farming id `maize_and_beans` renamed `maize_beans` (production's list).
- `pame` (mesoamerica) and `siberian_yupik` (northeast) gain `home` here.
- Types: the Mississippian paramount chiefdoms as `circle` are kept. The paramount took food and labour (mound
  building) through the village heads, which is orders.md's test; the Hohokam canal communities under councils are
  the weakest fit, and are kept as written.
- `nordrsetur_thule` gained `contact` (occasional) and `carriers` (the Norse and the Thule) from its own notes.
