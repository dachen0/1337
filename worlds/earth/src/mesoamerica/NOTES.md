# Mesoamerica gazetteer: notes

Region `mesoamerica`, written for 1 January 1337 to `docs/design/earth.md` (Stage 2 and Stage 3) and the stage-2 names
of `docs/design/orders.md`. Files: `polities_1337.json`, `places_1337.json`, `lordships_1337.json`,
`regions_1337.json` (with `works`), `wars_1337.json`, `cultures.json`, `religions.json`, `resources_1337.json`.

## Extent and the lines with the neighbours

- **North (with `north_america`).** The edge of settled farming, the Chichimec frontier, drawn as follows: on the
  Pacific side the Tahue of the Culiacán valley are the last farmers taken (the line runs at about 25.2°N, the
  Mocorito; the Sinaloa, Fuerte, Mayo and Yaqui farmers and Baja California are `north_america`'s); then along the
  Sierra Madre Occidental (the Cora and Huichol and the Caxcan valleys inside; the Tepehuan and Zacatecos outside),
  across Los Altos of Jalisco (Teocaltiche), along the Lerma from La Piedad to Acámbaro (the Bajío north of the river
  is Chichimec range), round Querétaro and the Sierra Gorda (the Pame inside, as a people), to Río Verde and the
  Huasteca, whose northern edge is the Guayalejo and the Sierra de Tamaulipas at about 23°N.
  Border anchors on my side: Cosalá, Mesa del Nayar, Cohamiata, Bolaños, Tlaltenango, Teocaltiche, La Piedad,
  Pénjamo, Puruándiro, Yuririapúndaro, Acámbaro, Andamaxei (Querétaro), Río Verde, Tamasopo, Tancasneque, Aldama
  (Tamaulipas). Florida and the Keys, Bermuda and Baja California are left to `north_america`.
- **South (with `south_america`).** The Panama-Colombia line: Obaldía on the Caribbean side and Jaqué on the Pacific
  are my last anchors; Urabá, the Atrato and the Chocó are `south_america`'s. In the islands I take Trinidad and
  Tobago and all of the Lesser Antilles (Cedros, facing the Orinoco, is a border anchor); Aruba, Curaçao, Bonaire,
  Margarita and Cubagua are left to `south_america`, as is the mainland coast.
- **Seaward**: the uninhabited Pacific islands (Revillagigedo, Clipperton, Cocos, the Islas Marías) and western
  Caribbean islands (the Caymans, Swan, Navassa, San Andrés and Providencia, Aves, the Alacranes reef) are here as
  places with nobody on them.

## Counts

90 polities, 921 places (6 cities, 150 towns, 765 rural anchors, 15 of them uninhabited islands: Clarión added by the reconciliation), 16 lordships,
161 regions in 19 areas, 91 peoples without a realm (by the `people` name on places), 14 war and tie records, 96
cultures, 7 religions, 27 works, and in `resources_1337.json` 43 deposits, 36 goods, 161 crop records (one per region)
and 251 money records (one per polity and one per region). Population 10.97 million.

## How it was written, and what rests on what

No writing of the region survives from 1337. Everything rests on the native annals as written down after the
conquest (Chimalpahin, the Anales de Cuauhtitlan, Alva Ixtlilxochitl, the Historia Tolteca-Chichimeca, the
Relación de Michoacán, the Popol Vuh and the Annals of the Kaqchikels, the Mixtec codices, the Books of Chilam Balam
and Landa), on the Spanish accounts of 1492-1550 read back, and on archaeology. Their dates for the fourteenth
century disagree by decades; where they disagree each record says so and says which was used.

Every record carries its sources with a marking:
- **read**: pages fetched and read in this work (December 2026), all on en.wikipedia.org unless noted:
  Azcapotzalco, Tenochtitlan (founding and the Tlatelolca split), Culhuacan (altepetl) and its ruler list
  (unsourced on the page), Texcoco (altepetl), Xaltocan, Chalco (altepetl), Tlaxcala (pre-Columbian state) and
  Tepeticpac, Huejotzingo, Tariácuri and the Tarascan state, Mayapan, the K'iche' kingdom of Q'umarkaj (with its
  generational table of rulers), Kaqchikel and Iximche, Zaculeu, Topoxté, the Itza, Zaachila, Kalinago, Taíno,
  chinampa, the Denevan (1992) table of contact populations; McCaa (1997) on the Mexican population debate;
  Morehart (2012) on Xaltocan's raised fields (abstract); Fernandes et al. (2021) on Caribbean ancient DNA
  (summary); Lovell and Lutz (1995) on Guatemala (summary only: the scanned PDF could not be read).
- **second hand**: works known through other works or search summaries (Durán on the Mexica tribute; Schroeder on
  Chimalpahin's Chalco; Hosler (1994) on west Mexican metallurgy and the axe-monies; Cortés on tin pieces near Taxco;
  Las Casas on Taíno irrigation; Oviedo on Nicarao cacao money; Drewett on Barbados; the Caguana dating).
- **memory**: general knowledge of standard works not consulted here (Sanders, Parsons and Santley 1979; Gibson 1964;
  Carrasco 1999; Lockhart 1992; Spores 1967; Kowalewski et al. 2009; Carmack 1981; Roys 1957; Scholes and Roys 1948;
  Smith 2008; Newson 1987; Rouse 1992; Livi Bacci 2003; Gerhard's guides). These are flagged `[memory]`.
- **estimate**: every population figure for 1337, every town size (`population a guess` in the place's notes), the
  shares of men, labour and goods on the polities (`crown_men`, `labour`, `in_kind`), autonomy of lordships, extents
  of works where marked.

## Population

There is no estimate for 1337 in the literature; there are contact-era estimates, and archaeology that says how
the fourteenth century compares with 1519.

- **Range at contact (c. 1492-1520), for this region's lands**: Kroeber (1939) about 3.5M (Mexico 3.2M with the
  north, Central America 0.1M, the Caribbean 0.2M); Rosenblat about 5.6M; Sanders about 11-12M for central Mexico
  alone; Whitmore 16.8M for central Mexico; Denevan (1992) 25.8M (Mexico 17.2M, Central America 5.6M, Caribbean
  3.0M); Cook and Borah 25.2M for central Mexico alone and up to 8M for Hispaniola; Dobyns higher. McCaa (1997)
  holds central Mexico at no less than 4-5M and probably double. For the Caribbean the ancient-DNA estimate of
  Fernandes et al. (2021), 10,000-50,000 for Hispaniola and Puerto Rico together, is far below every documentary one.
- **1337 against 1519**: the Basin of Mexico surveys (Sanders, Parsons and Santley) show the Early Aztec phase (to
  about 1350) as a low and most of the growth after it; the Morelos, Puebla and Toluca surveys show the same,
  less steep. Yucatán was at Mayapan's height. The Guatemalan highlands grew with the K'iche' expansion after 1400.
  For the Isthmus and the islands there is no reason to think the fourteenth century very different from 1492.
- **Figure used: 10.97M.** Basin of Mexico 0.30M; the rest of central and southern Mexico 5.69M (about 0.45 of a
  contact figure near 12M for Cook and Borah's central Mexico, plus the west at 0.71M); Yucatán 0.78M; Belize and
  the Petén 0.14M; Chiapas and Soconusco 0.44M; Guatemala 1.04M; El Salvador 0.39M; Honduras 0.59M; Nicaragua 0.47M;
  Costa Rica 0.29M; Panama 0.40M; the Antilles and the Bahamas 0.46M. The figure sits between the low (Rosenblat,
  Zambardino) and the middle (Sanders, Whitmore) contact readings scaled back, which is where the archaeology of the
  fourteenth-century low puts it; the high counts (Cook and Borah, Dobyns) are not followed. The Caribbean figure
  (0.46M) follows Livi Bacci's 200,000-300,000 for Hispaniola with the other islands in proportion, against the
  genetic estimate's far lower one; it is a world setting and is the first figure to change if the owner wants the
  low reading.
- Each area's total is a comment line in `regions_1337.json` (`// <area>: N thousand`); the validator checks that
  the regions sum to it.
- **Towns**: no count of any town survives from before 1519. Town sizes are guesses from site areas and the weight
  of each city in the chronicles: Cholula 25,000 (perhaps the largest city of the day), Mayapan 15,000
  (from the archaeology: 10,000-12,000 within the wall), Azcapotzalco and Huexotzinco 14,000, Cempoala 12,000,
  Tututepec 10,000, Tenochtitlan with Tlatelolco 9,000 (a dozen years after the founding). `urban_share` counts towns
  of 2,000 and more.

## Judgement calls on what stood on 1 January 1337

**The Basin of Mexico.**
- Azcapotzalco is the rising power of the west shore under Acolnahuacatl (1302-1366 by Chimalpahin; to 1371 by
  others); Tezozomoc, his son and the empire-builder, is recorded as kin. Tlacopan is counted inside Azcapotzalco's
  place; Coyoacan is a lordship of it.
- **The Mexica** are a polity (`MXC`, tribal, elective) under Tenoch, the leader of the founding (the dates of his
  rule are c. 1325-1375 with deaths given as 1350, 1367 or 1375; birth unknown), paying Azcapotzalco a tribute of
  lake produce for the land (Durán). The tie is `tributary` (grade tribute), not service: Mexica service in
  Tepanec wars is reported from Acamapichtli's reign in the 1370s.
- **Tlatelolco had not yet split.** The annals put the Tlatelolca departure in the year 1 Calli, which is 1337 in
  the usual correlation; the Mexica year began in February or later in every correlation, so on 1 January the
  Tlatelolca were still among the Mexica. Tlatelolco is inside the Tenochtitlan place (2 km apart) and its note says
  so. Its first tlatoani, Cuacuapitzahuac, a son of Tezozomoc, is installed some decades later [memory].
- Culhuacan under Achitometl (II), reigning 1336-1347 by an unsourced list on Wikipedia; enmity with the Mexica since
  the sacrifice at Tizaapan (c. 1323) is a `dispute`.
- **The Acolhua**: Coatlinchan is still a seat, and Quinatzin is moving the Acolhua capital to Tetzcoco about this
  date (Alva Ixtlilxochitl; "in or about 1337" on the Tetzcoco page): two polities and a `dispute`, uncertain.
- Xaltocan (Otomí) is still strong and at war with Cuauhtitlan (`endemic_raiding`, uncertain); its raised fields are
  in use (Morehart).
- Chalco is one polity of four parts, ruled from Chalco Atenco with a council of the parts' lords
  (`ruler.body: council`); the four parts are lordships.
- Xochimilco, Cuitlahuac, Mixquic, Teotihuacan, Otompan and Cuauhtitlan are altepetl of their own; their rulers in
  1337 are unrecorded.

**Puebla-Tlaxcala and the rest of central Mexico.** Huexotzinco is the strongest power of the valley. Tlaxcala is
Tepeticpac alone, founded in 1331 by Zapata y Mendoza's reckoning (others: 1260-80, c. 1310, 1348-71) under
Culhuatecuhtli Quanex; the other three cabeceras are later. Cholula is a `theocracy` ruled by the two high priests,
the Aquiach and the Tlalquiach (`ruler.body: college`). Tollantzinco, Metztitlan, Xilotepec, Matlatzinco
(Calixtlahuaca), Xocotitlan, Malinalco and the Morelos city-states are altepetl; Tlachinollan (Tlapa), the Cohuixca
lordships, Chilapa and the Yopes in Guerrero; Tula is a minor town.

**Michoacán.** There is no Tarascan state in 1337. Tariácuri's Uacúsecha hold Pátzcuaro (his first seat, c. 1325
by one reckoning; his reign is also put at 1350-1390 and the record says so); Curínguaro and the island lordship of
Xarácuaro are separate polities; the rest of the Purépecha are lordships recorded as a people. Tzintzuntzan and
Ihuatzio are lake towns, not yet capitals.

**The west.** Colima (El Chanal), Tonallan, Aztatlán, Chametla and Culiacán are lordships with seats; the Sayula,
Autlán, Etzatlán, Coca-Tecuexe and Nayarit valley lordships are recorded as peoples, since none can be named or
bounded. Copper working is in full swing (Hosler's second period).

**Oaxaca.** Mixtec kingdoms (Tilantongo, Teozacoalco, Jaltepec, Yanhuitlan, Teposcolula, Tlaxiaco, Achiutla,
Coixtlahuaca, Huajuapan, Acatlán, Tututepec, and Cuilapan in the Valley) are polities; their rulers in 1337 are not
identified with confidence from the codices and are `(unrecorded)`. Zaachila is the Valley Zapotec royal seat (its
founding is put as late as 1399 by one theory; it is taken as flourishing in 1337), with Mitla and Miahuatlan as
separate lordships. Tehuantepec is not yet Zapotec: the Zapotec conquest of the Isthmus from the Huave is of the fifteenth century [memory].

**The Maya.**
- **Mayapan** heads the league of the north under the Cocom, with the provincial lords living in the city and a
  council (`ruler.body: council`; Landa's account). The provinces later known as Maní (Xiu), Ah Canul, Ceh Pech,
  Chakan, Ah Kin Chel, Hocabá, Cupul, Cochuah and Ecab are lordships of it; Champotón (Chakanputun), Chetumal and
  Cozumel are polities of their own (Cozumel with a `gifts` tie, uncertain); Ah Kin Pech (Campeche) and Uaymil are
  recorded as peoples.
- **The Petén lakes**: the Itza dynasty of Nojpetén known in 1697 traced its arrival to the fifteenth century (as the
  Itza page has it); the lake towns were occupied before (Topoxté reoccupied c. 1100, abandoned c. 1450). Topoxté is a
  polity; the other lake towns are a people ("Itza and Petén lake towns") speaking Itzaj.
- **The highlands**: the K'iche' confederacy at Pismachi' (before Q'umarkaj, c. 1400), ruled by the ajpop of the
  Kaweq lineage in the fifth generation, K'oqaib' (c. 1325-1350 in the generational table); the Kaqchikel live among
  them as a lordship (seat Chiavar, Chichicastenango) until 1470. The Tz'utujil (allies, uncertain), Rabinal
  (tributary, uncertain), the Mam of Zaculeu (with Xelaju as a lordship) and the Poqomam are polities; Q'eqchi',
  Ixil, Q'anjob'al, Ch'orti' and Xinca are peoples.
- Chiapas: the Chiapanec and Zinacantan are polities (raiding each other, uncertain); the Soconusco cacao towns, each
  under its own lord, are a people.

**Central America.** The Pipil of Cuzcatlan and Itzcuintepec and the trading town of Naco are polities; the Lenca,
Ch'orti', Tolupan, Pech, Matagalpa, Sumu, Miskito ancestors, Rama, and all the chiefdoms of Costa Rica and Panama
(Huetar, Votos, Talamanca, Diquís, Gran Chiriquí, Veragua, Gran Coclé, Cueva) are peoples: their paramounts of the
sixteenth century cannot be carried back two hundred years. **The Nicarao** (arrived c. 1300 by the Ometepe period
dating) are a people on the Rivas isthmus among the Chorotega; the Chorotega chiefdom of Nicoya is a polity.

**The Caribbean.** The five cacicazgos of Hispaniola named in 1492-1500 (Maguá, Marién, Maguana, Jaragua, Higüey)
and the chiefdom centred on Caguana in Borikén are taken back as polities: the ball-court centres of the Chican
Ostionoid (Caguana built c. 1270) show chiefdoms of this rank in place by 1337; their bounds are those of 1492 and
their paramounts unknown. The Ciguayo of Samaná, Cuba, Jamaica, the Lucayans, the Virgin Islands and the Lesser
Antilles are peoples. The Kalinago (Cayo pottery) are only in Grenada and Saint Vincent, from about 1250, beside the
older Troumassoid peoples ("Igneri"); Barbados is inhabited (Suazan Troumassoid to c. 1400). The Guanahatabey of the
far west of Cuba are foragers.

**Nobody is dropped (17 December rule).** Every people above, thick or thin, is on places with its numbers in the
regional totals; the thin ones (the Pame of the Sierra Gorda, the Guanahatabey, the Votos, the forest Sumu and Rama,
the Darién Cueva) are unheld country with their people, not waste. The only waste in the region is the uninhabited
islands.

## Ties, wars and records against peoples

14 records: the Mexica's tribute to Azcapotzalco; disputes Mexica-Culhuacan, Tetzcoco-Coatlinchan,
Pátzcuaro-Curínguaro; raiding Xaltocan-Cuauhtitlan and Chiapan-Zinacantan; alliances Zaachila-Cuilapan and
K'iche'-Tz'utujil; Rabinal's tribute and Cozumel's gifts; three trade records (the canoe route round Yucatán, highland
obsidian and Pacific cacao, the Aztatlán route); and one record against a people without a tag, the Pame raids on the
Otomí frontier (`"people": "Pame"`, `"region": "mes_sierra_gorda"`, with Xilotepec). No polity owes service as a
vassal on the day, so there is no `vassalage` record and no `overlord`. Mayapan's provinces are lordships, not ties.

## Works

27 works, all with place, kind, state, built, owner, note and sources:
- **Drainage** (chinampas and raised fields): Xochimilco (c. 2,500 ha), Cuitlahuac-Mixquic, the Chalco lake,
  Tenochtitlan's house chinampas (a few hundred ha), Xaltocan's raised fields, all good; the Zacapu ciénega
  (neglected since the malpaís towns emptied about 1250); the Belize wetland raised fields (broken since the Classic).
- **Irrigation**: the Teotihuacan springs, the Morelos barranca canals (Yautepec, Cuauhnahuac), the Tehuacán valley,
  Atlixco, the Valley of Oaxaca piedmont, the Cuicatlán cañada, Cempoala's canals, and Taíno ditches at Azua.
- **Terraces**: the lama-bordo of the Nochixtlán valley and Tilantongo, the metepantli of Tlaxcala, the Pátzcuaro
  basin (most of these later).
- **Reservoir**: the Purrón dam, broken since the Classic.
- **Walls**: Mayapan (9.1 km), Tulum, Tepexi el Viejo (dating uncertain).
- **Roads**: the sacbeob Cobá-Yaxuná (100 km) and Izamal-Aké (neglected, Classic); Guayabo's causeways.
- **Not yet built** (absence is data): the causeways of Tenochtitlan (Tepeyac, Iztapalapa, Tlacopan), the Chapultepec
  aqueduct (1418 or later), Nezahualcoyotl's dyke across Lake Texcoco (1449), the great continuous chinampa zone of
  the southern lakes (fifteenth century under the Mexica), the Tarascan state's terraces and the Tetzcotzinco
  waterworks. These are works the AI may build.

`drainage` and `road` are kinds from `production.md` §4.2 that the earth.md list (`dyke, canal, irrigation, tank,
terraces, reservoir, harbour, wall`) lacks; chinampas need `drainage` (marsh into the drained class), and the sacbeob
and causeways are roads.

## For money and production

- **Money**: no coin anywhere. Cacao beans for small sums and quachtli (standard cotton mantles) for larger in all of
  Mesoamerica; thin copper axe-monies in the west and Oaxaca (Hosler's second period, after about 1200); red shell and
  jade beads and copper bells among the Maya; cacao on the Pacific side of Nicaragua and Nicoya (Oviedo, at contact).
  Lower Central America and the islands had no money: barter and gifts, with gold, guanín and pearls as prestige
  goods. The quills of gold dust and the T-shaped copper and tin pieces are reported only for the sixteenth century.
  New means ids used: `cacao`, `cloth`, `copper_axes`, `red_shell_beads`, `jade_beads`, `copper_bells`.
- **Mines**: gold placers worked (the Mixtec coast, the Balsas, the Guayape in Honduras, Veragua, the Diquís, the
  Cibao); copper worked in the Balsas depression (Inguarán, Churumuco); tin at Taxco of unknown age; **no silver ore
  worked or known**: the great fields of Taxco, Pachuca-Real del Monte, Sultepec, Temascaltepec, Zacualpan,
  Tlalpujahua, Zimapán and Tegucigalpa are on the map `worked: false, known: false` (Zacatecas and Guanajuato are
  north of the frontier and `north_america`'s). El Cobre in Cuba is unworked and unknown. No iron is smelted.
- **Obsidian** is the region's tool-stone and a deposit kind (`obsidian`) of its own: ten sources worked, from the
  Sierra de las Navajas to Ixtepeque. Salt from the Yucatán north coast (the largest), the Texcoco shore, Cuyutlán,
  Sayula, Zapotitlán, Sacapulas, Nueve Cerros and San Mateo Ixtatán.
- **Crops and animals**: maize, beans, squash and chili everywhere in the maize zone; amaranth, chia and maguey in
  the highlands; cacao and cotton in the hot lands; manioc and sweet potato in the Maya lowlands, the Isthmus and the
  islands (manioc the Taíno staple, on mounded conucos); peach palm in Lower Central America. Animals: the turkey and
  the dog; stingless bees in Yucatán; the Muscovy duck in Lower Central America; only the dog in the islands. No
  draught animal, plough, wheel for carriage or iron tool; no Old World crop or animal.
- **Farming systems** (`production.md` §2): `maize_beans` for the maize zone, `chinampa` for Xochimilco and the
  Mexica islands, `shifting_cultivation` for the Caribbean-slope forests and the thin lowland forests, and
  `root_and_banana` for the Antilles (manioc and sweet potato; there were no bananas or plantains, and the note says
  so).

## Open points for the neighbours

- **`north_america`**: the frontier line and border anchors above; the turquoise of the Southwest that reached the
  west Mexican and Aztatlán trade (no turquoise source is in this region); the Sinaloa and Fuerte farmers north of
  the Mocorito; Florida's Calusa and Tequesta facing the Bahamas and Cuba; Bermuda (uninhabited) and Baja
  California are yours.
- **`south_america`**: the Darién line (Obaldía, Jaqué); the Urabá and Sinú goldsmiths whose tumbaga reached the
  Isthmus and, as guanín, the islands; the Orinoco and Paria coast facing Trinidad (Cedros); the mainland homeland of
  the Kalinago; Aruba, Curaçao, Bonaire, Margarita and Cubagua.

## For the map

- The current map does not cover the Americas: `earthgen history` reads this region without error, and reports every
  place and region off the map (see "Validation").
- **Lake Texcoco**: the historic outline of the Basin's lakes is in Natural Earth's `ne_10m_lakes_historic`, which the
  map pipeline (`tools/earthgen/prepare.py`) uses only for the Aral Sea and Lake Chad. The Basin of Mexico in 1337
  should have its lakes, with Tenochtitlan, Xaltocan, Cuitlahuac and Xico as islands (land) in them.
- Small islands below the 0.05° land mask (Saba, Saint Barthélemy, Virgin Gorda, Grand Turk, Bimini, Ragged Island,
  the Corn Islands, Navassa, Aves, Redonda, Sombrero, Swan, San Andrés, Clipperton) are places at their true
  positions; the map at its resolution may not have them.

## What the schema could not express

- **Many small lordships recorded as a people.** The Huastec, Totonac, Purépecha (outside Pátzcuaro), southern Mixtec,
  Chinantec, Mazatec, Sierra Zapotec, Coca-Tecuexe and Soconusco lordships each had a lord of their own, but none can
  be named, bounded or counted for 1337. They are `"owner": null` with a `people` name. The assembler's rule will
  make them `tribal` polities where dense, which misdescribes them: they were many petty lordships with tribute,
  nobles and commoners. A "petty lordships" (or "unconsolidated altepetl") kind of unheld country would fit.
- **Ruling couples and paired rulers.** The Mixtec yuhuitayu was a lord and a lady of two ñuu ruling together; the
  K'iche' had an ajpop with an ajpop k'amha (co-ruler and heir); Tlaxcala later had four rulers. `ruler.body` fits a
  council or a college (used for Chalco, Mayapan and Cholula) but not a couple; `senior` and `regent` do not fit
  either.
- **Composite altepetl.** Chalco's four parts are lordships under one polity with a council; Chimalpahin's Chalco was
  closer to a confederacy of equals.
- **Shrine reach.** Cholula, Cozumel's Ix Chel and the Sacred Cenote of Chichén Itzá drew pilgrims and gifts from far
  outside their rule; there is no field for a shrine's reach.
- **Uninhabited islands** are places with `"owner": null`, `"people": "(none: uninhabited)"`, `"uninhabited": true`
  and pop 0; their culture and religion are the nearest people's, for the map only. The schema has no field for this.
- **Work kinds** `drainage` and `road`, and deposit kinds `obsidian` and `mercury`, are beyond the earth.md lists (see
  above).
- **Dates** in the native calendars: several records give a year range or a "c." where the annals disagree, as text.

## Validation

- `validate.py` (scratch, `out/tmp/mesoamerica_work/`): JSON with `//` comment lines; required fields; tags (three
  capital letters, unique against `main` and every gazetteer worktree in progress); culture and religion ids;
  capitals and lordship seats are places of the right owner; every polity owns a place; every region has a place;
  area totals equal the sums of their regions; region names do not clash with other regions'; places at least 5 km
  apart and no name shared with another region; places and deposits on the 0.05° land mask from Natural Earth
  10m land and minor islands (only the small islands listed above are off it); Natural Earth name check (no real
  mismatch: the 15 hits are qualifiers in brackets); ties and wars refer to known tags or a people with a region;
  works kinds and states; resources (one crop record per region, one money record per polity and per region, no Old
  World crop or animal, farming ids from production.md §2). Coverage, over this region's land only (south of the
  frontier line, without Florida, Baja and Colombia, with Trinidad, Tobago and Grenada): largest distance from any
  land cell to a place 109 km (the Jardines de la Reina cays south of Cuba); none over 120 km. Result: OK, no errors.
- `dotnet run -c Release --project tools/Cli -- earthgen history --world earth` ran in the worktree: it reads all
  eleven regions including this one ("599 polities, 16384 places ... 1682 population regions"), loads the world, and
  reports this region's polities, places, regions and lordships as off the map (the map has no Americas yet); the
  three tributary ties are left out for the same reason. It rewrote files under `worlds/earth/history` and
  `worlds/earth/common`, which were restored with `git checkout`.

## Reconciliation (December 2026)

Changes made by the reconciliation pass over all thirteen gazetteers (the full list, with what needs code and the
owner, is `worlds/earth/src/RECONCILE.md`). Shared cultures and religions now carry `"home"`: the region whose
people or adherents were most of them, whose definition every other copy repeats word for word.

- `"order"` (earth.md, 17 December) is now on the places of the peoples this file's notes call petty lordships or
  chiefdoms: `lordships` on 142 places (the Huastec, Totonac, Sierra Norte, Coatzacualco, Purépecha, Cohuixca, west
  Mexican, southern Mixtec, Sierra Zapotec, Chinantec, Mazatec and Cuicatec lordships, and the cacao towns of
  Xoconochco), `chiefdoms` on 69 (the Lenca, the chiefdoms of Costa Rica and Panama, and Borikén's Taíno).
- Clarión added beside Socorro as an uninhabited island (18.36 N, 114.73 W: Wikipedia, Clarion Island [read,
  December 2026]: no sign of prehistoric human activity), at the north_america author's request: 15 uninhabited
  islands, 921 places.
- The Pitch Lake (La Brea, Trinidad) added to `deposits` as bitumen, `worked: "unknown"`: the south_america author
  dropped it with their Trinidad. Source: Wikipedia, Pitch Lake [read, December 2026] (Raleigh caulked his ships with
  it in 1595; Amerindian artefacts in the pitch).
- Trinidad and Tobago: this file's 20 thousand and Arawakan Tobago stand; south_america's withdrawn reading had 30 and 3
  thousand and a Carib Tobago. A judgement call between ranges, kept as written.
- Farming id `maize_and_beans` renamed `maize_beans` (production's list, `data/common/farming/00_systems.json` on
  `agent/production`).
- CLN and AZT are fixed tags (earth.md): north_america's new `paquime_aztatlan` trade record names them.
- `pame` is this file's (north_america's copy gains `home`).
- Types: the altepetl as `circle` is kept. It fits orders.md's test (a core holding men through the calpolli, offices
  in the lord's gift, dues in labour and goods); MXC and YOP as `tribal` are argued here and kept.
- The trade records gained `contact`, `carriers` (Chontal Maya), `ports` and `vessels` from their own notes.
