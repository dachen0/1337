# South America gazetteer, 1 January 1337: notes

Region `south_america`: the continent south and east of the Isthmus of Panama (Colombia from the Darién gap), with
Aruba, Curaçao, Bonaire, Margarita, Cubagua and the islands off Venezuela, the Galápagos and the Falklands
(uninhabited), Tierra del Fuego, and the South Atlantic islands as uninhabited places. Trinidad and Tobago, given to
this region in its brief, were already on `main` in the mesoamerica gazetteer when this one was finished, and are left
there (see the open points). Schema:
`docs/design/earth.md` (with the stage 2 additions of 17 December 2026), `orders.md`, `production.md`.

Nothing written survives from 1337 anywhere in South America. What we know comes from three kinds of evidence, and
every record says which it rests on:

- Spanish and Portuguese accounts of the 16th century (the conquest narratives, the visitas, Cieza de León,
  Sarmiento, Cabello Valboa, the anonymous Trujillo history, Simón and Castellanos for the Muisca, Léry, Thevet and
  Staden for the Tupi coast), describing the world of 1500-1570, two centuries later;
- dynastic traditions recorded in that century (the Chimú, Inca and Muisca lists), which cannot be dated to a year;
- archaeology, which dates phases to a century or two and almost never names anyone.

Source marks: **[read]** a page or paper read for this work (December 2026); **[second hand]** a work known through
a summary, abstract or encyclopaedia article that was read; **[memory]** from general knowledge of the literature,
not checked here; **estimate** our own figure.

## Counts

| File | Records |
|---|---|
| polities_1337.json | 54 polities (16 `circle`, 1 `theocracy`, 37 `tribal`: five changed by the reconciliation, see its section); no ruler named; 8 rulers given as a `body` |
| places_1337.json | 1,633 places: 72 towns and cities, 1,561 rural anchors, 20 uninhabited islands and rocks (pop 0) |
| (people) | 374 peoples named on places; 1,287 places of peoples outside every realm, 10 of peoples inside a realm who answered to no one |
| lordships_1337.json | 6 (three under Chimor, two under Ychsma including the temple of Pachacamac, one under Chincha) |
| regions_1337.json | 216 regions in 24 sections; 50 works |
| wars_1337.json | 21 records: 9 endemic raiding, 5 tributary ties (3 of gifts to the oracle of Pachacamac, 2 levies on peoples), 3 alliances, 2 disputes, 1 war, 1 trade; 8 have a people without a tag as one side |
| cultures.json, religions.json | 148 cultures, 8 religions (ids prefixed `sa_`) |
| resources_1337.json | 53 deposits (9 not known in 1337), 28 goods, 216 crop records (one per region), 62 money records (one per polity and 8 regions) |

## Populations

**Total used: 16.91 million** (16,910 thousand), against a literature that runs from about 6 to over 50 million for
the continent at contact (1492-1530) and has no estimate at all for 1337.

| Area | Range in the literature (at contact unless said) | Used for 1337 | Why |
|---|---|---|---|
| Peru, coast and highlands | 3.3-14.2M (Cook 1981, preferred 9M); Rowe 6M for the whole empire; Smith 12M; Dobyns 30M; Koch et al. 2019 put the Inca territory at 4.1-43.8M, likely about 20M [read] | 5.1M | Cook's 9M less about 40%: the Inca century added state terraces, colonists and peace; the Late Intermediate had hillfort warfare (Arkush) |
| Bolivia (highlands) | 0.3-1.5M (Koch 2019 [read]); Lupaca 63,000 in 1567 after losses [memory] | 1.0M | middle of the range, less the Inca growth |
| Bolivian lowlands (Mojos, Chiquitos, Chané) | no estimate; Mojos at contact perhaps 0.35M (Denevan 1966) [memory] | 0.5M | the Casarabe towns still stood; Mojos raised fields in use |
| Ecuador | 0.3-1.5M (Koch); 1.6M for c. 1520 (Newson 1995) [memory] | 0.98M | lower than Newson for the century before the Inca |
| Colombia | about 3M (0.85-5M, Koch [read]); Muisca 0.3-2M (Langebaek low; Villamarín, Friede high) [memory] | 1.93M (Muisca 0.55M) | settlement surveys favour the lower Muisca figures |
| Venezuela | 0.6-1.5M (Koch [read]) | 0.63M | the low end: most of Venezuela is llanos and forest |
| Guianas and Amapá | none published before the 17th century | 0.2M | forest densities 0.1-0.5 a km²; coastal raised fields |
| Amazonia (main river, western rivers, southern rivers) | 1-2M (Meggers), 3.2M (Hemming), 5.1-5.6M (Denevan 1976, 1992; Newson), 8-20M from the extent of the dark earths (Clement et al. 2015); Koch summarises 1-20M [read] | 3.7M | lower middle: dense floodplain chiefdoms on the bluffs (Denevan's model), 0.1-0.3 a km² in the interfluves |
| Atlantic coast and Brazilian interior | Hemming about 2.4M for all Brazil at 1500 [memory]; Denevan about 1M for the coast and planalto | 1.45M | Tupinambá villages of 500-3,000 at intervals of a few leagues (Léry, Thevet) [memory] |
| Paraguay, Chaco, Plata, Uruguay | 0.285-1.1M (Koch [read]) | 0.45M | Guarani of Paraguay most of it |
| North-west Argentina, Cuyo, Córdoba | 0.3-1.5M within the Inca reach, 0.3-0.5M for the rest of Argentina (Koch [read]) | 0.42M | walled valley towns; the Inca's growth to come |
| Chile | 0.3-1.5M (Koch [read]); Mapuche at the conquest 0.5-1.5M (Bengoa, Silva) [second hand] | 0.89M | 0.6M Mapuche and Huilliche, 0.2M Picunche, the rest north and south |
| Patagonia, Pampas, Tierra del Fuego | hunter densities 0.01-0.05 a km²; Selk'nam 3,500-4,000 and Yaghan about 3,000 in the 19th century [memory] | 72,000 | estimate |

For comparison: Denevan (1992) gives 15.7M for the Andes and 8.6M for lowland South America at 1492 [second hand];
our 1337 figures are about two-thirds of his Andes and three-quarters of his lowlands. Koch et al. (2019) give 60.5M
for the hemisphere (interquartile 44.8-78.2M) [read].

How the figures are held: every regional figure in `regions_1337.json` is a share of its section's total (the
section comment gives the total), and towns' own populations are in `places_1337.json` only as the town's
inhabitants. Changing a section's total means changing its regions' figures; nothing is baked into places. The Peru
and Charcas regions were drafted at two-thirds of the chosen level and scaled by 1.5 in the generator (rounded to 5
thousand); the scaled numbers are what the file holds. `urban_share` is computed from the towns listed.

The uninhabited islands are one region, `sa_empty_islands`, with `population_k` 0 (see the schema points below).

## What stood in 1337: judgement calls

- **Chimor** (tag CMR) held the north coast from the Jequetepeque (conquered about 1320, Farfán its seat) through
  Chicama, Moche, Virú and Chao to Santa. **Casma** (CSM; El Purgatorio, conquered about 1350) and the **Lambayeque**
  lords at Túcume (LMB; Late Sicán, conquered 1360-1400) were still independent. Dates from Moore and Mackey (2008)
  through es.wikipedia (read). The Nepeña is given to Casma, the Zaña to Lambayeque (our call). Chan Chan is taken at
  30,000 (estimates run from 30,000 to over 100,000), at the low end because several compounds are later.
- **Pachacamac** is the seat of **Ychsma** (YCH), a diarchy of two halves; the oracle's priests are a church lordship
  inside it, and three ties of gifts (Huarco, Chincha, Chancay) stand for the oracle's reach, all marked uncertain.
- **Chincha** (CHN) is a rich lordship of farmers, fishers and merchants (the 30,000 household heads of the 1570s
  Aviso describe a later Chincha; its specialisation is taken as already old).
- **The highlands**: Cuismanco (Cajamarca), Huamachuco, the Chachapoya (a council of town lords), Huaylas, Yaro,
  the Wanka (on the eve of Wanka II: hilltop towns, Tunanmarca 1280-1425), Yauyos, the Chanka (two halves on
  ridge-tops since about 1000), Canas, Canchis, Collagua, Colla, Lupaca, Pacajes, Killaka, Charka and Qaraqara are
  polities where a lordship over many communities is remembered; the many smaller lordships (Tarma, Huamanga, Lucanas,
  Aymaraes, Paruro, Carangas, Cochabamba, Yampara, Chicha and others) are peoples on places, which become tribal
  polities by the design's density rule.
- **The Inca** (QSQ, Cuzco) are one small kingdom among several: Ayarmaca (AYR, Maras) and Pinahua (PNH,
  Chokepukio) are their equals; Bauer and Covey argue for a centralised Cuzco state between 1000 and 1400 [second hand],
  so Cuzco is a `circle` with labour dues, but nothing yet foretells the empire. The dynastic lists put Capac Yupanqui
  or Inca Roca about 1337 (Cabello Valboa's dates give Inca Roca 1306-1356); no name is given because none of the
  kings before Viracocha can be dated or shown to be historical.
- **Titicaca**: pukaras multiply after about 1300 (Arkush); the Colla (QOL) and Lupaca (LPC) are lordships of
  hillfort federations, not the kingdoms of the 15th-century traditions. Tiwanaku's raised fields are mostly out of use
  (Binford, Kolata), with some kept by communities (Erickson): `neglected`, condition 0.2.
- **Porco and Potosí**: no mining before the Inca at Porco (Van Buren and Cohen, abstract read); the Cerro Rico was
  unknown until 1545. Both `worked: false, known: false`.
- **Ecuador**: Manteño league (MTO, four-town lordships under paramounts, a council), Huancavilca, Puná, Cañari,
  Puruhá, Caranqui-Cayambe and Pasto are polities; Quito is a market of small lordships, not a capital (Salomon); the
  Guayas basin's Milagro-Quevedo people (the Chono) are a people with their raised fields and axe-monies.
- **Colombia**: five Muisca chiefdoms (Guatavita, Bacatá, Hunza, Iraca of Sugamuxi, Tundama), a century before the
  zipazgo of Bacatá (Meicuchuca c. 1450 is the first zipa remembered) and the zacazgo of Hunza; Iraca is a theocracy
  with the rotation of the colonial accounts (turn a placeholder). Guane, Tairona (a council of chiefs and priests),
  Zenú (the drained fields of the San Jorge long abandoned, c. AD 1000) and Quimbaya are polities; the Cauca,
  Antioquia, Magdalena, Pacific and Caribbean peoples are peoples.
- **Venezuela**: the Caquetío (CQT) under their diao; the Barinas mound and causeway builders, the Valencia lake
  people and the Timoto-Cuica are peoples (dense, so tribal by rule).
- **Lowlands**: the Tapajó (TPA) at Santarém (c. 1000-1550), the Marajoara (MRJ) in decline (dated 400-1300 by Schaan
  1997, to contact by Schaan 2000: kept as a polity in its late phase), the Casarabe (CSB) in their last century (ends
  c. 1400), and the upper Xingu plaza towns (KHK, Kuhikugu) growing to their peak after 1400. Every other lowland
  people, including the dense floodplain chiefdoms of the Solimões and the confluence, the Mojo raised-field builders
  and the Tupinambá, Tupiniquim, Potiguara, Caeté and Guarani of the coasts and rivers, is recorded as a people: no
  source names a paramount for them in 1337.
- **Tupi-Guarani on the coast**: dates on the Atlantic coast mostly after AD 900 (some from AD 130-560); the coast from
  Rio Grande do Norte to the Lagoa dos Patos is given to Tupi and Guarani peoples, the Goitacá and Tremembé keeping
  their stretches.
- **The south**: Omaguaca (HUM, Pucará de Tilcara) and Calchaquí (CLC, Quilmes) are polities of the Regional
  Developments; the Diaguita of Chile, the Huarpe, the Picunche and the Mapuche are peoples (the Mapuche dense enough
  to be tribal by rule). The Chiriguano (Guarani) migration to the Andean foothills is later; the Chané hold them.
- **Thin peoples** (earth.md, 17 December: nobody is dropped): the Fuegians, Tehuelche, Pampa hunters, Chono,
  Kawésqar, Aimoré, the Chaco peoples and the interfluve foragers are peoples on rural anchors with their numbers in the
  regional totals: unheld country with its people, not waste. Waste is only the uninhabited islands.
- **Tags** CHM, CUZ, CLL and TPJ were the natural choices but are held on the mesoamerica branch; Chimor is CMR,
  Cuzco QSQ (Qosqo), Colla QOL (Qolla), Tapajó TPA.

## Rulers

No ruler of 1337 is named. The Chimú king list (Taycanamo, Guacricaur, Ñancenpinco, seven unnamed, Minchançaman)
cannot be fixed to the year: Rowe put Ñancenpinco near 1370 by counting back, and the archaeology puts the conquest of
the Jequetepeque, which Calancha gives to a Chimú captain called Pacatnamú, about 1320. The Inca list before Viracocha, the
Naymlap legend of Lambayeque and the Muisca zaques before Michuá are traditions without dates. Every ruler is
`"(unrecorded)"` with the title in `regnal`. Rulers given as a `body` (with `members`): Ychsma and Lupaca, Pacajes,
Collagua and the Chanka (the lords of two halves, `college`), the Chachapoya, Tairona and Manteño (`council`).

## Ties and wars

All but the Chimor-Casma frontier rest on 16th-century accounts read backwards and are marked `uncertain`. Records
against a people without a tag (8): Collique against the Canta over the Quives coca fields; Cuzco's levy on the Masca
and Chillque and its marriage alliance with the Huayllacan; the Chanka against the Quichua of Abancay; the Killaka's
levy on the Uru; Puná against Tumbes; the Panche raids on Bacatá; the Caquetío against the Jirajara. Tupi warfare, the
Mapuche and the Chaco peoples' raiding are between peoples without tags and cannot be written as records.

## Works (50 in regions_1337.json)

Good: the Moche and Chicama canals and Chan Chan's wells and sunken gardens; the Lambayeque complex with its intervalley
canals; the Jequetepeque, Casma, Chancay, Rímac, Lurín, Chincha, Ica and Osmore canals; the Nasca puquios; terraces of
Churajón, Chachapoyas, Huaylas, the Lima sierra, Cuzco, the Colca, Mollo, Mérida, Tairona, Coctaca and the Calchaquí;
the ridged fields of Cayambe and the Guayas; the Manteño albarradas; the Wanka walls; the Belterra ponds; the
confluence villages' ditches; the upper Xingu ditches and roads; the Mojos raised fields; the Casarabe causeways and
reservoirs; the Baures fish weirs; the raised fields of Suriname and French Guiana; the Barinas causeways; the Valencia
mounds; the delta and Uruguay cerritos; the southern planalto's pit-house villages; the Huarpe and Atacama canals.
Neglected: the Titicaca raised fields (Colla and Lupaca shores), the Sabana de Bogotá's ridged fields, the Marajó
mounds and fish ponds, the Acre enclosures. Broken: the La Cumbre intervalley canal (Ortloff: abandoned before
completion; Huckleberry: it may have reached the Quebrada del Oso; taken as not delivering in 1337) and the Zenú
drained fields of the San Jorge (abandoned by about AD 1000).

Raised fields have no kind of their own in production.md §4.2; they are written `"kind": "dyke"` (drainage of flooded
land) with `"form": "raised fields ..."`, and the Chan Chan sunken fields `"kind": "irrigation"` with a `form`.

## Money and production

No coin anywhere. The Andean economies ran on labour dues and stores, with little or no market: the money record of
every Andean polity says so. Exceptions with something like money: the Sicán naipes (bundled arsenical copper blanks)
in Lambayeque; the copper axe-monies of the Ecuadorian coast and the Guayas (Manteño, Milagro-Quevedo); Chincha's
copper and Spondylus; the beads (chaquira), cloth, coca and salt of the northern Ecuadorian markets and their
mindaláes (Salomon); the cotton mantas, small gold pieces and salt loaves of the Muisca markets. Spondylus was the
Andes' most valued offering and a near-money on the coast. Lowland peoples: no money.

Crops and animals are one record a region. No wheat, barley, rice, sugar cane, banana, horse, cattle, sheep, pig, goat
or chicken; no iron. The llama and alpaca are the only domestic animals larger than a dog and the only pack animals;
no animal drew a plough (the Andean foot plough and the hoe). Llamas are given to the coast valleys of Peru, the
Andes from the Cañari and Puruhá south, north-west Argentina, Córdoba, the Atacama and Chile (the Mapuche chilihueque);
not to Colombia, not to the Pasto, Caranqui and Quito basins (their pre-Inca presence that far north is uncertain).
Guinea pig in the Andes and Chile; Muscovy duck from the coast of Peru through the lowlands; the dog everywhere.

Farming systems: `irrigated_valley` (Peruvian and Chilean coast valleys and oases, Cuyo), `andean_potato_maize`
(the sierra, altiplano, Muisca and Ecuadorian basins, Mérida, Calchaquí and Humahuaca), `maize_beans` (northern
Colombia, Venezuela, the Ecuadorian coast, the Chané foothills, the Mapuche and the piedmont of Tucumán and Córdoba),
`root_and_banana` (manioc on the Amazon floodplain and dark earths, the Mojos and Casarabe raised fields, the Guiana
coast; no banana), `shifting_cultivation` (forest, cerrado, Tupi and Guarani swidden). Foragers and fishers (the
Pampas, Patagonia, the far south, the Chaco Austral, the Aimoré, Goitacá, Charrúa and the delta) have no `farming`.

Deposits known in 1337 and worked: the gold of Colombia (Buriticá, Remedios, the Nechí, Marmato, Almaguer,
Barbacoas, the Chocó) and of Carabaya; Muzo and Chivor emeralds; the salt of Zipaquirá, Nemocón, Maras, the Cerro de
la Sal, Uyuni, Huacho and Santa Elena; Chuquicamata copper; the Batán Grande smelters; the tin of the Oruro-Potosí
cordillera; Huancavelica cinnabar; obsidian; Spondylus; the Cubagua pearls; guano; bitumen (Pariñas, Maracaibo). Not known in 1337: Potosí,
Porco, Cerro de Pasco, Oruro, Castrovirreyna, the gold of Minas Gerais and Cuiabá, the Diamantina diamonds and Carajás
iron. Platinum of the Esmeraldas-Tumaco coast is known (the grains come up in the pan) but no longer worked: the La
Tolita-Tumaco sintering ended by about AD 400.

## Names

Peoples are named as the 16th-century writers or their modern ethnographers name them: Cieza de León and the visitas
for the Andes; Rostworowski for the central coast lordships; Salomon and Newson for Ecuador; Simón, Castellanos and
the Muisca literature for the eastern cordillera; Reichel-Dolmatoff for Colombia; Cruxent and Rouse and the Welser
accounts for Venezuela; Carvajal's account of Orellana (1542) for the Machiparo, Aparia and Omagua; Heriarte (1662)
for the Tapajó; Léry, Thevet and Staden for the Tupi coast; Métraux and the Handbook of South American Indians (Steward,
1946-50) for the lowlands, the Chaco, the Pampas and the far south [memory]. Names of later groups (Shipibo, Asháninka,
Wichí, Ayoreo, Kaingang) are used for their ancestors where the archaeology places the ancestors there, and the
culture's name says so where it matters. Place names are modern names of the same sites unless the old name is known
(Chan Chan, Túcume, Pachacamac, Bacatá, Hunza, Sugamuxi, Teyuna, Todariquiba, Calamarí, Cumucurapo, Upaon-Açu,
Piratininga, Carioca, Mapocho).

## Sources by area

- General: N. Koch, C. Brierley, M. Maslin, S. Lewis, 'Earth system impacts of the European arrival and Great Dying in
  the Americas after 1492', Quaternary Science Reviews 207 (2019), tables of regional estimates [read]; W. Denevan
  (ed.), The Native Population of the Americas in 1492 (1976, 2nd ed. 1992) [second hand]; W. Denevan, Cultivated
  Landscapes of Native Amazonia and the Andes (2001) [memory]; J. Steward (ed.), Handbook of South American Indians
  (1946-50) [memory]; H. Silverman and W. Isbell (eds), Handbook of South American Archaeology (2008) [memory].
- North coast: es.wikipedia Cultura chimú (read); Rowe 1948 and the Trujillo king list (second hand); Moore and
  Mackey 2008 (second hand); Shimada on Sicán (second hand); Vogel on Casma (second hand); Ortloff 1982 and
  Huckleberry 2017 on La Cumbre (abstracts read).
- Central and south coast: es.wikipedia Cultura ychsma and Cultura chincha (read); Rostworowski (memory); Marcus on
  Cerro Azul (memory); Goldstein and Magilligan on the Osmore floods (second hand).
- Highlands: Bauer and Covey 2002, Covey 2006 (abstracts read); Bauer 1992 (memory); Bauer and Kellett 2010 (abstract
  read); UMARP on the Wanka (second hand); Arkush 2008, 2011 (abstracts read); Murra 1968, Platt et al. 2006 (memory);
  Van Buren and Cohen on Porco (abstract read).
- Ecuador: en.wikipedia Manteño-Huancavilca culture (read); Salomon 1986, Newson 1995 (memory).
- Colombia and Venezuela: en.wikipedia Muisca Confederation (read); en.wikipedia Tairona and Ciudad Perdida (search
  summaries read); Langebaek, Reichel-Dolmatoff, Plazas and Falchetti, Cruxent and Rouse (memory).
- Lowlands: Prümers et al., Nature 606 (2022) on Casarabe (abstract read); Schaan on Marajó (abstracts read); Gomes on
  Santarém (summaries read); Heckenberger on the upper Xingu (summaries read); the Tupiguarani chronology in PMC10270611
  (read); Erickson on the Baures (memory); Rostain on the Guiana coast (memory).
- South: Tarragó on the Regional Developments (memory); Bengoa and Silva on the Mapuche (second hand); Borrero and
  Martinic on Patagonia (memory).

## Open points for neighbouring regions

- **mesoamerica** (branch `agent/gaz-mesoamerica`, not yet on main when this was written): the Darién line. My last
  anchors are Acandí and Santa María (Darién) on the Gulf of Urabá, Unguía and Riosucio on the Atrato, and Juradó on
  the Pacific; theirs are Obaldía and Jaqué. **Trinidad and Tobago**: my brief gave them to `south_america`, and I
  wrote them (regions `sa_trinidad`, 30 thousand, Lokono and Nepoio, and `sa_tobago`, 3 thousand, Carib), but the
  mesoamerica gazetteer reached `main` first with `mes_trinidad` (20 thousand, anchors at Port of Spain, San Fernando,
  Arima, Mayaro, Cedros, Toco and Tobago). To avoid counting the islands twice I took mine out; the Pitch Lake's
  bitumen (worked for caulking) goes with them. If the coordinator wants them here, the records are kept in the
  author's scratch. Aruba, Curaçao, Bonaire, Margarita and Cubagua are mine in both readings. Mesoamerica holds the
  tags CHM, CUZ, CLL and TPJ (so mine are CMR, QSQ, QOL, TPA). Culture links: their Cueva are kin of my Urabá and
  Darién chiefdoms (`sa_uraba`); their Kalinago of the Windward Islands have their mainland kin in my Kari'na
  (`sa_karina`); their Trinidad Arawak are kin of my Lokono (`sa_lokono`).
- **oceania**: Easter Island is not in this file. No Polynesian contact with South America in 1337 is written (the
  sweet potato's passage to Polynesia is older; the Chilean chicken bones of El Arenal are disputed), and no chickens
  are given.
- **antarctica**: South Georgia and the South Sandwich Islands are written here as uninhabited places.
- **Cocos Island** (Costa Rica) is left to mesoamerica and excluded from my coverage check.

## What the schema could not express

- A region with nobody in it: `sa_empty_islands` has `population_k` 0, but the assembler skips regions with
  population 0 or less and lets their provinces keep the model's density (minimum 0.2 thousand), so the Galápagos and
  the Falklands would be peopled. Places carry `"uninhabited": true` (a field of ours) with pop 0 and no people; the
  assembler should read it, or a region with population 0 should mean empty provinces.
- Raised fields, sunken fields and fish weirs have no work kind (written as `dyke` and `irrigation` with `form`).
- Ties of worship: the gifts sent to the oracle of Pachacamac are written as `tributary` with grade `gifts`, though they
  bound no one politically; there is no tie type for an oracle's or temple's reach across realms.
- The Andean "vertical archipelago": lords of the altiplano (Lupaca, Pacajes) held colonies in the coast valleys and the
  yungas among other peoples (Moquegua, Sama, the Yungas of La Paz). They are written as peoples on places
  (`"people"` with `"share"`) in the colony's region; the schema has no field for a polity's enclaves held through
  colonists.
- Wars between peoples without tags (Tupi feuding, Mapuche, the Chaco raiders) cannot be written: a record needs at
  least one tag.
- Dual rulers as `body: "college"` give two members, but not which half was senior (the upper half's lord was, in the
  Lupaca and Ychsma cases).
- The `people` field on places is not read by the assembler yet; peoples dense enough to be tribal polities by the
  design's rule (the Mapuche, the Barinas and Valencia mound-builders, the Tupinambá, the Solimões chiefdoms, many
  Andean lordships) appear only as peoples until it is.
- Farming: there is no system for foragers (the Pampas, Patagonia, the far south); those crop records have no
  `farming`. `maize_beans` is used for rain-fed maize outside Mesoamerica (the Mapuche, northern Colombia) and
  `root_and_banana` for manioc without bananas.
- Llama caravans and the coast-sierra exchange of goods (salt, wool, chuño, maize, coca, cebil) have no record type
  beyond `goods`.
- Roads and storehouses have no work kind in the gazetteer's list (production.md §4.2 has `road` and `granary`, the
  gazetteer field does not). Not written: the Chimú coast road (the later Inca coast road follows it), the old Wari
  roads of the sierra, partly still walked, and the storerooms of the Chan Chan compounds and of the lords' platforms
  at Túcume and Pachacamac. The Tairona paths and the upper Xingu and Casarabe causeways are written with the terraces
  and earthworks they belong to. The Inca road system and the Inca storehouses (qollqa) are of the next century.

## Validation

`validate.py` (in the author's scratch, `out/tmp/south_america_work/`) checks the schema of all eight files, the
references between them (owners, lordships, seats, capitals, regions, cultures, religions, people named in war
records, deposit holders, goods' places), tags and ids against every region on main and against the mesoamerica
branch, unique place names, region names against other regions, section sums against the stated totals, urban
shares against the towns, works' kinds and states, the absence of Old World crops and animals and of coin, one crop
record per region and one money record per polity, coordinates on a 0.1° land mask from Natural Earth (10 m land and
minor islands, less lakes), and coverage: every land cell whose nearest place is ours (mesoamerica's places counted
for the border) within 120 km of a place where that place's region is settled and 300 km where it is forest, desert,
plains or ice. It runs clean (0 errors); its
warnings are coastal places within 0.1° of the mask and small islands the mask lacks.

## Reconciliation (December 2026)

Changes made by the reconciliation pass over all thirteen gazetteers (the full list, with what needs code and the
owner, is `worlds/earth/src/RECONCILE.md`). Shared cultures and religions now carry `"home"`: the region whose
people or adherents were most of them, whose definition every other copy repeats word for word.

- Places renamed so that lookups by name do not take them for the west region's lordship seats (the assembler
  resolves a seat to the first place of that name in folder order, and this folder sorts before west): "Barcelona"
  (Neverí mouth) is now "Neverí mouth (Barcelona)", and "Barcelos" (Rio Negro) is "Barcelos (Rio Negro)".
- Realm type `tribal` → `circle` for GTV, BCT, HNZ, TDM (the four Muisca chiefdoms; Iraca stays a theocracy) and CQT
  (the Caquetío). This file's own header says `tribal` means "no one bound the whole", and orders.md says the same;
  these polities' strength lines say one chief (the Muisca cacique, the Caquetío diao) took tribute in cloth and gold
  and labour for his fields from the whole chiefdom, which is `circle`, as north_america's Mississippian paramounts
  and mesoamerica's altepetl are. The Andean hillfort federations, the Chachapoya, the Chanka, the Tairona and the
  others whose lines say no one bound the whole stay `tribal`. 16 circle, 37 tribal, 1 theocracy.
- `"order"` (earth.md, 17 December) is now on the places of the peoples this file calls lords or lordships: `lordships`
  on 81 places (the smaller Andean lordships the notes name, Tarma, Huamanga, Lucanas, Aymaraes, Paruro, Carangas,
  Cochabamba, Yampara and Chicha, and every people named for its lords: Tumbes, Supe, Nasca, Camaná, Churajón,
  Conchucos, Quito, Panzaleo, Popayán and the Cauca), `chiefdoms` on 14 (Urabá and Darién, the Amazon confluence).
- Farming ids renamed to production's list: `andean_potato_and_maize` → `andean_potato_maize`, `maize_and_beans` →
  `maize_beans`.
- The Pitch Lake's bitumen, dropped with this file's Trinidad, is now in mesoamerica's deposits.
- `sa_chincha_manteno_trade` gained `carriers` and `vessels` from its own notes. `sa_cuzco_ayarmaca` is a war with
  `parties` and no sides, so the assembler leaves it out: the author should give sides or make it a dispute.
