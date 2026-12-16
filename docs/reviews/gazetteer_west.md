# Review: west gazetteer for 1 January 1337

Files reviewed: `worlds/earth/src/west/` (polities, places, lordships, regions, wars, cultures, religions, NOTES.md),
checked against the centre, south and east gazetteers. December 2026.

## Verdict

The west gazetteer is careful and mostly right. All 38 rulers are the ones reigning on the day, the contested
places of 1337 have the right owners, the coordinates are accurate, and the population totals sit inside the accepted
ranges. Its errors are in second-rank lordship heads, a few place names that did not exist yet, and two overlaps with
the centre gazetteer. I fixed what I could prove. What remains open is a coordination matter between regions or a
point the sources do not settle.

## Method

- **Rulers and ties.** Every polity's ruler, birth year, spouse, children, heir, capital and overlord was read and
  checked from knowledge. The doubtful ones were fetched from Wikipedia (en, fr, es, ca, pt).
- **Places.** All 1,869 places were listed by region and read for owner, lordship, culture and name. The coordinates of
  173 key places (the largest towns, every capital and most seats) were compared with reference coordinates: the largest
  error is 1.3 km and the median 0.4 km.
- **Lordships.** All 106 lordships were read: head, kind, hereditary flag and the places tagged to them.
- **Wars and populations.** Every war, truce and tie was read. Region totals were compared with the literature.
- **Neighbours.** Places within 15 km of each other across regions were compared, and tags compared across all four
  gazetteers.
- **Validation.** A validator (kept in the session scratchpad, not in the repository) checks:
  - that every owner, lordship, region, culture, religion, minority, capital, seat, overlord and war party resolves;
  - that each capital belongs to its polity and each seat carries its own lordship;
  - that each lordship's realm equals the owner of its places;
  - that every polity, lordship and region has a place;
  - that ids are unique and the keys are those of the schema.

## Findings: fixed

| What | Where | Was | Now | Confidence | Source |
|---|---|---|---|---|---|
| Lord of Douglas | lordships `douglas` | Sir William Douglas, Lord of Liddesdale (b. 1300), with the note "the young head of the house, William, was in France" | Hugh Douglas "the Dull", Lord of Douglas (b. 1294), lord from 1333 until he resigned to his nephew William in 1342. Liddesdale is named as the house's war leader | certain | en.wikipedia *Hugh Douglas, Lord of Douglas* |
| Viscount of Cardona | lordships `cardona` | Hug I (b. 1307) | Hug II (b. 15 Oct 1328), viscount from 1334, a boy in 1337 | certain | ca.wikipedia *Vescomtat de Cardona*, *Hug II de Cardona* |
| Master of Montesa | lordships `montesa` | Arnau de Soler (master 1319–27) | Pere de Thous, master 1327–74 | certain | es.wikipedia *Orden de Montesa* (list of masters) |
| Archbishop of Santiago | lordships `compostela` | unnamed | Juan Fernández de Limia (archbishop 1330–38) | likely | es.wikipedia *Anexo:Arzobispos de Santiago de Compostela* |
| Order of Christ | lordships `order_christ` | seat Tomar; master unnamed | seat Castro Marim, its headquarters 1319–56, as the file's own note said; master Estêvão Gonçalves Leitão (1335–44) | certain (seat), likely (master) | pt.wikipedia *Ordem de Cristo* |
| Master of Avis | lordships `avis` | unnamed | Gonçalo Vasques (1336–41) | likely | pt.wikipedia *Ordem de Avis* |
| Anachronistic name | places | King's Lynn | Bishop's Lynn (Lynn Episcopi; King's Lynn from 1537) | certain | en.wikipedia *King's Lynn* |
| Anachronistic name | places | Ciudad Real | Villa Real (city and renamed in 1420) | certain | es.wikipedia *Ciudad Real* |
| Anachronistic name | places | Sos del Rey Católico | Sos (suffix after Ferdinand II's birth, 1452) | certain | es.wikipedia *Sos del Rey Católico* |
| Anachronistic name | places | Alcalá la Real (Granadan in 1337) | Qal'at Banī Sa'īd ("la Real" given by Alfonso XI after taking it on 15 Aug 1341) | certain | es.wikipedia *Alcalá la Real* |
| Anachronistic name | places | Bailieborough | Killycolly (Coill an Chollaigh; the planter town was founded c. 1610) | certain | en.wikipedia *Bailieborough* |
| Count of Valentinois | polities `VLT` | born null; "identity from memory and uncertain" | Aymar V confirmed (count 1329–39), born 1271 | likely | fr.wikipedia *Liste des comtes de Valentinois* |
| Fife castles in 1337 | lordships `fife` note; polities `BAL` strength | all of Balliol's castles north of the Forth "fell to Murray in February–March 1337" | Murray took Kinclaven, Falkland, Leuchars, St Andrews and Bothwell; Perth, Stirling and Cupar held out (Perth fell in 1339, Stirling in 1342) | likely | Nicholson, *Edward III and the Scots*; Bower |
| Lara as Portugal's ally | wars `castile_portugal_war` | `lordship_allies_of_attackers`: villena, lara | villena only. Juan Núñez had made peace at Lerma in late 1336 and been made alférez, as the file itself said in three other places | likely | es.wikipedia *Juan Núñez III de Lara*; the file's own lara, kin and status notes |
| Calais | places `Calais` note | "held by the counts of Artois (uncertain)" | Owner kept. The note now cites the evidence: Edward III in 1347 confirmed the town charter granted by a Countess of Artois | likely | en.wikipedia *Calais* |

NOTES.md has a new section, "Review corrections (December 2026)", that lists these changes.

## Findings: checked and confirmed (no change)

- **England.** Edward III, his children and William of Hatfield (born at Hatfield in December 1336, buried in February
  1337) are right. So are Gascony and Ponthieu as French fiefs under Edward's liege homage (1329/1331), with the
  confiscation of 24 May 1337 not yet made.
- **Scotland.**
  - David II in exile at Château Gaillard, Balliol as a client king under English homage, and the counties ceded in
    1334 under English rule are right.
  - Berwick, Edinburgh, Roxburgh, Peebles, Dumfries and Lochmaben are English. Dunbar is held for David II. Perth,
    Stirling, Bothwell and the Fife castles are held for Balliol.
  - John of Islay's indenture of 12 September 1336 is right.
- **Ireland.** The Gaelic kings are confirmed against the king lists:
  - Énrí Ó Néill; Conchobar Ó Domhnaill; Ruaidhrí Mág Uidhir (d. 1338).
  - Ualgarg Ó Ruairc; Toirdhealbhach Ó Conchobhair; Muirchertach Ó Briain; Cormac Mac Cárthaigh.
  - Domhnall mac Airt MacMurrough (1323–38).
- **France.**
  - Philip VI's family is right.
  - Joan II and Philip of Évreux were in Navarre from April 1336 to October 1337. Joan held Angoulême from March 1336
    until 1349.
  - Clermont-en-Beauvaisis was back with the Bourbons by 1331. Albert Lordet was bishop of Mende (1331–61). Gaston II
    of Foix (b. 1308) is right.
  - Lyon and Tournai are royal; Montpellier and Montpelliéret are right; Avignon is Provençal and the Comtat papal.
- **Iberia.**
  - The Truce of Fez (26 Feb 1334, four years) carried no tribute from Granada, so the file's "no tribute" is right.
  - Juan Manuel was still in revolt (he escaped Garcimuñoz on 30 July 1336 and held out to 1338).
  - Gibraltar, Algeciras and Ronda are Marinid; Tarifa, Olvera and Teba Castilian; Antequera, Priego and
    Alcalá/Qal'at Banī Sa'īd Granadan. Ceuta is Marinid in the south gazetteer.
- **Coordinates.** No place among the 173 key places compared is more than 1.3 km off.
- **Populations.** The region totals match the literature:

  | Area | Population (thousands) | Literature |
  |---|---|---|
  | England | 4,651 | 4.5–5.5M |
  | France in its 1337 borders, with Flanders, Brittany and Burgundy | 16,998 | low end of 16–20M |
  | Iberia without the Canaries | 5,945 | 5–6.5M |
  | Wales | 300 | |
  | Scotland | 800 | high end |
  | Ireland | 900 | |

  - Densities are sane: England about 36/km², France about 40, Flanders about 75, Castile about 10, Ireland and
    Scotland about 10–11.
  - The named city sizes are in line with the literature: Paris 200k, London 80k, Ghent 60k, Bruges 45k, Granada 50k,
    Seville 30k, Barcelona 40k, Valencia 25k, Lisbon 35k, Dublin 10k.

## Findings: open

| What | Where | Problem | Confidence | Suggested action |
|---|---|---|---|---|
| County of Bar defined twice | west lordship `bar` (FRA) and centre polity `BAR` | Bar-le-Duc, Ligny-en-Barrois, Gondrecourt and Clermont-en-Argonne are in both files, within 0.5 km. The assembler keeps centre's copies, so west's `bar` lordship is left with no places, and the Barrois mouvant's liege homage to France (since 1301) appears nowhere | certain (the conflict) | Coordinator: keep centre's BAR polity and add a vassalage entry for the Barrois mouvant under FRA, then drop west's four places and the `bar` lordship; or the reverse |
| Vaucouleurs | centre (LOR) and west (FRA) | Defined twice. Centre's copy wins in assembly. Vaucouleurs was acquired by Philip VI from the Joinville lords in 1335 and declared inalienable from the crown in 1365, so west's FRA is the better call. fr.wikipedia mentions only the 1365 union | likely | Centre should drop its Vaucouleurs or make it FRA |
| Tag collisions | west TYR, BRE, FER, THO | Collide with centre's Tyrol, Bremen and Ferrara and east's Thopia. The assembler renames the west tags (for example to TYRW), so the same tag does not mean the same polity everywhere | certain | Allowed by earth.md. Better to rename the west tags (for example TIR, BRF, FMN, TMD) at the next regeneration. Not done here, to keep ids stable |
| Centre gives Odo IV lands he did not hold | centre places Montbéliard, Héricourt, Neuchâtel, Le Landeron, Val-de-Travers, Orbe (BUR) | Montbéliard was Henry of Montfaucon's county and Neuchâtel Count Louis's. Orbe was Chalon's. None was the duke's or the countess's | likely | Centre: own polities, or a note |
| Cambrai | centre (HAI, lordship `cambrai`) | Cambrai was an imperial prince-bishopric, not part of Hainaut | likely | Centre |
| Duncan IV of Fife's side | lordships `fife` (realm BAL) | He crowned Balliol in 1332 but fought on the Bruce side at Halidon Hill in 1333. His allegiance at the end of 1336 is not established. The castles were English-garrisoned for Balliol either way | open | Keep. Recheck against Nicholson or Penman |
| King of East Breifne | polities `EBR` | Maol Sheachlainn (attested 1328) against Giolla Íosa or Risteard Ó Raghallaigh: the king lists are inconsistent | open | Keep, as flagged |
| Unnamed heads | Santiago (Portugal), Amposta, the midland septs, the Canary chiefs | Not found in the pages that could be fetched | open | Keep as generic |
| English second-rank town populations | places in England | Set at about 1.8 × the 1377 poll-tax payers. A pre-plague figure is usually about 1.5 × for children and evasion times 1.5–2 × for plague losses, so Canterbury, Newcastle, Colchester and Gloucester may be 30–50% low. Region totals are unaffected | likely | Raise the "pop guess" towns if the generator cares about town size |
| Gascon border allegiance | places Oléron, Condom, Aire-sur-l'Adour, Coutras, Monségur | As flagged by the author | open | Keep |
| Leonor de Guzmán's grants | places Medina-Sidonia, Cabra, Lucena | Grant dates uncertain | open | Keep |
| Minor name forms | places Molina de Aragón, Olivenza, Priego de Córdoba, Castillo de Locubín, the "de la Frontera" towns | Later or foreign forms: Olivença was Portuguese, and "de Aragón" and "de Córdoba" are modern suffixes. Harmless | likely | Optional |
| Canary polities | places Taoro, Gáldar and Telde | The nine menceyatos of Tenerife and the two guanartemes of Gran Canaria are known from 15th-century sources; their 1337 shape is unknown | open | Keep |
| Kinclaven | places | Taken by Murray in late 1336 or early 1337, depending on the account | open | Keep |
| Navarre's language | places Pamplona basin | Probably Basque-speaking in 1337, but given Romance `navarrese` | open | Optional |

## Counts before and after

| | Before | After |
|---|---|---|
| Polities / places / lordships / regions / wars | 38 / 1,869 / 106 / 122 / 19 | unchanged |
| Cultures / religions | 39 / 4 | unchanged |
| Places by kind (city, town, castle, rural; ports) | 114, 1,058, 180, 517; 273 | unchanged |
| Region population total (thousands) | 30,909 | unchanged |
| Validator errors | 0 | 0 |
| Entries changed | none | 5 place names and 1 place note; 7 lordships (6 heads, 1 seat, 1 note); 2 polities (VLT birth year and strength, BAL strength); 1 war |
| Cross-region duplicates | 5 places (Bar ×4, Vaucouleurs) | unchanged (open) |

No id, tag, region, capital or seat name used elsewhere was changed. The renamed places are neither capitals nor seats,
and no other file under `worlds/earth/src` refers to them. The generated `map/provinces.json` still names a province
"Ciudad Real" until the map is rebuilt.

## What I could not check

- **Search.** Web search was unavailable, so checks were limited to pages that could be fetched by URL. Several pages
  returned 404:
  - Duncan IV of Fife's later career;
  - the Portuguese masters of Santiago;
  - the battle of Tudején, so the end of the Navarre–Castile war of 1335 was not confirmed. The file has no entry for
    it, which is right if peace was made in 1336.
- **Gaelic birth years.** These are null and stay so.
- **Small towns.** Populations of towns under 5,000 are the author's guesses. I judged only their order of magnitude.
- **Places in the English-held Scottish lowlands and Clydesdale.** Their status on the day was checked against general
  accounts, not against garrison rolls.
- **Region splits.** Region population splits below country level follow the author's weights. I checked only the
  totals and densities.
