# West gazetteer, 1 January 1337: notes

Region: the British Isles, Man and the Hebrides; Orkney, Shetland, the Faroes and Iceland; France with its great fiefs;
Flanders; the Arelat (County of Burgundy, Dauphiné, Valentinois, Provence, Avignon and the Comtat); Iberia; the Canaries.
Agent E2a. The files follow `docs/design/earth.md`. Every file is a JSON array; `//` comment lines appear only at the top.

| File | Count |
|---|---|
| polities_1337.json | 38 polities (12 fixed tags + BAL, ISL, 15 Gaelic Irish, DAU, VLT, 7 Canary islands) |
| places_1337.json | 1,869 places (114 cities, 1,058 towns, 180 castles, 517 rural anchors; 273 ports) |
| lordships_1337.json | 106 lordships |
| regions_1337.json | 122 regions |
| wars_1337.json | 19 wars, truces, alliances, overlordships, disputes and claims |
| cultures.json / religions.json | 39 cultures / 4 religions |

## Schema details and extensions

- `polities`: `empire: true` on DAU and VLT (imperial principalities, as earth.md describes). Unknown birth years are
  `null` (Gaelic chiefs, the Canary chiefs, some bishops and masters). Legitimate children are in `children`; illegitimate
  children (Alfonso XI's sons by Leonor de Guzmán) are in `kin` with the relation stated.
- `lordships`: `head` may carry `female: true` and `heir`. Collective heads (the Flemish towns, Barcelona, the Cinque
  Ports, unnamed masters) have `born: null`. A lordship's `realm` always equals the `owner` of every place tagged with it.
- `wars_1337.json`: earth.md leaves this file's shape open, so this one is proposed: `{id, type, name, since, until?,
  attackers/defenders | parties | overlord/vassal | claimant/target, status_1337?, notes, sources?}`. Types are war,
  rebellion, truce, alliance, vassalage, homage_dispute, claim, embargo, dispute and endemic_raiding. A lordship can
  stand for a side as `{"lordship": id}`.
- Other regions' polities are referred to only by fixed tags: NOR (Orkney, Shetland, Faroes, Iceland), NAP (Provence,
  Nice, Avignon), PAP (the Comtat) and MAR (the Marinid ports and Ronda).

## Place density (above the 600–900 aim, on purpose)

1,869 places, about twice the aim. The median distance from a place to its nearest neighbour is 18 km, and the largest
gaps are across the sea or the Icelandic interior. The extra places are there because nearest-place assignment draws
**five** maps at once: owner, lordship (106 of them), region (122), culture and religion. A pruning test removed every
place whose six nearest neighbours within 70 km share all five values and that has a same-valued neighbour within 40 km.
Only about 75 places (4%) qualified, so the rest each pin down some border. If the assembler needs fewer places, drop
rural anchors and towns under 2k that are not lordship seats or polity capitals and whose neighbours all share their
values. The test showed this costs little.

## Polity or lordship: the calls

- **Fixed-tag fiefs as polities with an overlord.** BRT, BUR and FLA have `overlord: "FRA"`. MAJ has `overlord: "ARA"`:
  homage was owed under the 1279 treaty, but James III had not yet done it to Peter IV (see wars). BAL has
  `overlord: "ENG"`.
- **Gascony (duchy of Aquitaine) and Ponthieu** are lordships of FRA whose **head is Edward III, King of England**, with
  autonomy 0.95 and 0.8. Edward held them by liege homage, and the confiscation of 24 May 1337 has not yet happened.
  English Gascony in 1337 is the Bordelais, Bazadais, Landes, Chalosse, Labourd, Soule and Bayonne. The Agenais, La Réole
  and Saintes have been French since the war of Saint-Sardos (1324–25). Albret (Nérac, Tartas, Labrit) is its own lordship,
  a FRA vassal adhering to Edward. Béarn goes with Foix (lordship `foix`): it was held of the duke of Aquitaine, but Gaston II
  acted as a sovereign.
- **French fiefs held by other polities' rulers** stay FRA places with the ruler as lordship head, on the same principle:
  - Évreux, Mortain and Longueville: Philip of Évreux, King of Navarre.
  - Angoulême: Joan II of Navarre.
  - Montpellier and the Carladès: James III of Majorca.
  - Artois: Joan III, Countess of Burgundy and Artois, Odo IV's wife.
  - Nevers and Rethel: Louis of Flanders.
  - Montfort-l'Amaury: John of Montfort.
  - The Honour of Richmond in England works the same way: an ENG lordship headed by John III of Brittany.
- **The County of Burgundy (Franche-Comté)** is imperial but held by Odo IV and Joan III, so its places are BUR. It has
  two lordships: `county_burgundy` and `chalon_arlay` (the rebel barons of 1336–37). **Besançon**, a free imperial city
  under its archbishop, is put with BUR for simplicity.
- **Provence and Nice** are NAP places: Robert of Naples was Count of Provence. **Avignon** is NAP too, as it belonged to
  the count until the pope bought it in 1348; its note records the curia. **The Comtat Venaissin** (Carpentras, Cavaillon,
  L'Isle, Valréas, Vaison) is PAP. **Orange**, a principality of the Baux and an imperial fief, is given to NAP/Provence
  for simplicity.
- **Dauphiné (DAU)** is a polity outside the kingdom. **Valentinois-Diois (VLT)** is a separate small polity: Crest, Die,
  Valence (the bishop's city, contested) and Montélimar. **Vienne**, the archbishop's imperial city, is given to DAU.
  **Faucigny** (Bonneville, Sallanches) was the Dauphin's and is DAU, inside Savoy's sphere.
- **Scotland** is split three ways, following the position at the end of 1336:
  - **ENG**: the counties ceded by Balliol in June 1334 (Berwickshire, Teviotdale with Liddesdale, Selkirk, Peebles,
    Dumfriesshire, Lothian). Dunbar is the exception: the Earl of March held it for David II.
  - **BAL**: Edward Balliol's polity, under English protection. It holds the English-garrisoned castles north of the Forth
    and in Clydesdale (Perth, Stirling, Kinclaven, Bothwell) and Fife (Cupar, St Andrews, Falkland, Leuchars, Dunfermline,
    Kirkcaldy; lordship `fife`), with Galloway. Murray took most of these in February–March 1337.
  - **SCO**: everything else. The capital is given as **Dumbarton**, since David II was in exile at Château Gaillard
    (noted at Les Andelys) and Scone and Perth were Balliol's.
- **The Lordship of the Isles (ISL)** is a polity, not a Scottish lordship. John of Islay made his own treaty with Balliol
  (12 September 1336) and styled himself dominus insularum. It holds Islay, Jura, Colonsay, Mull, Tiree, Morvern,
  Ardnamurchan, Knapdale and Kintyre. Skye and Lewis are lordship `ross`, and the Uists, Barra and Moidart are `garmoran`.
- **Ireland.** The English lordship is ENG, with lordships for the earldoms (Ulster in crown custody, Desmond, Ormond,
  Kildare) and liberties (Trim, Kilkenny, Wexford under `pembroke`, Carlow under `norfolk`).
  - **The Connacht Burkes** (Clanricarde, Mayo) are ENG lordships with autonomy 0.9. After 1333 they took the murdered
    earl's lands and ignored Dublin, but they made no separate foreign policy.
  - **Gaelic polities.** Fifteen Gaelic kingdoms and lordships are polities (tribal, tanistry), with the larger septs as
    their own polities. Folded in:
    - Annaly (O'Farrell) goes into BRE.
    - Upper Ossory (MacGillapatrick) goes into OMR.
    - Fir Cell and Delvin Eathra go into OFA.
    - O'Byrne and O'Toole are one polity, OBR.
    - The O'Kennedys go into ELY.
    - Westmeath (O'Melaghlin) and Iveagh (Magennis) go into the ENG lordship of Trim and the earldom of Ulster.
    - Iar Connacht (O'Flaherty) goes into Clanricarde.
  - **Castles and towns.** Armagh and Derry are TYR. Sligo, Ballymote and Roscommon are CON (the royal castle of Roscommon
    stood isolated in O'Connor country). Athlone stays an ENG royal castle.
- **Man** is an ENG lordship (William Montagu, who took it from the Scots in 1333). **The Channel Islands** are ENG crown
  land.
- **Orkney** (NOR, lordship `orkney`: the Norwegian earldom of Malise of Strathearn), **Shetland**, **the Faroes** and
  **Iceland** (NOR, no lordship) are included so that the British and North Atlantic islands do not fall to a distant
  place. The centre region (Norway) may list them too, so the assembler should de-duplicate.
- **Iberia.**
  - **Marinid ports.** Algeciras, Gibraltar (taken 1333), Ronda, Marbella and their districts are MAR. Including Jimena,
    Estepona, Setenil and Zahara as Marinid rather than Nasrid is a judgement.
  - **Castilian magnates.** Juan Manuel (`villena`) and the Laras (`lara`, `biscay`) are CAS lordships whose
    rebellions are in the wars file.
  - **Tortosa** has no lordship: Peter IV seized the marquisate of his half-brother Ferdinand in 1336.
  - **Navarre** includes Lower Navarre (Saint-Jean-Pied-de-Port, Saint-Palais) and the Sonsierra (Laguardia, Viana,
    Los Arcos).
  - **Valencia and Murcia.** Orihuela, Elche, Alicante, Ayora and Ademuz are Valencian (ARA). Requena, Molina and Moya
    are Castilian.
- **The Canaries** are seven tribal polities, one per island (LAN, FUE, GCA, TFE, GOM, LPA, HIE). Each island was a
  separate society, and no ruler of 1337 is recorded. Malocello's stay on Lanzarote had ended by about 1335. **Madeira and
  the Azores** were uninhabited (settled from the 1420s), so they have no places; the map pipeline should treat them as
  empty or waste.
- **Left to other regions.** Sardinia (Aragonese Cagliari and Sassari, the Judicate of Arborea) is left to the centre
  region, which should own the Aragonese parts as ARA. Lorraine, Bar east of the Meuse, Toul, Verdun, Metz, Hainaut,
  Cambrai, Savoy and Bresse are also left to centre. On my side, anchors run 10–30 km inside every border with them.
  Bar-le-Duc (Barrois mouvant, a French fief) is mine.

## Other judgement calls (places)

- **Northern France.**
  - Walloon Flanders (Lille, Douai, Orchies) and Tournai are royal French.
  - Imperial Flanders (Aalst, Geraardsbergen, Ninove, the Waasland, the Four Ambachten) is FLA, with its imperial status
    noted on the places.
  - Calais is put in the county of Artois. This is uncertain; it may have belonged to the county of Boulogne.
- **Southern France.**
  - Bigorre (Tarbes, Lourdes, Bagnères) is royal: it had been in the king's hands since 1302 and was disputed with
    Edward III.
  - The Charolais is tagged to Armagnac, through John I's wife Béatrice de Clermont.
  - The Dombes (Trévoux) is in the Beaujeu lordship, though it was held of the Empire.
  - Fenouillèdes (Saint-Paul, Puilaurens, Peyrepertuse) is French, by the 1258 treaty of Corbeil.
  - Oléron, Condom, Aire-sur-l'Adour, Coutras and Monségur have uncertain allegiance in 1337. Each is given to one side
    with a note.
- **Iberia.**
  - Alcalá la Real, Castillo de Locubín, Priego, Rute and Huéscar are Granadan in 1337.
  - Alcaudete, Olvera, Teba, Cañete la Real and Tarifa are Castilian.
  - Leonor de Guzmán's lordships (Medina-Sidonia, Cabra, Lucena): the grant dates are uncertain.
  - Caravaca, Jerez de los Caballeros and Fregenal are crown land. Caravaca went to Santiago only in 1344.
- **Majority cultures.**
  - Mudéjar majorities are set as the culture and religion of some rural anchors: Vall d'Uixó, Chelva, Vall de Guadalest,
    Elda, Ricote and Ricla. Elsewhere Mudéjar communities appear as `minorities`.
  - Jewish minorities appear in the Iberian towns and in Provence and the Comtat. Royal France, England and Gascony had
    expelled their Jews (1290, 1306, 1322), so their places carry none.
  - Guérande and the Guérande peninsula are Breton-speaking, as they were then.
  - The Lower Breton line runs from about Saint-Brieuc to Vannes.

## Populations

Region totals (thousands) are scaled to the sources named in each region's `source` field:

| Country | Population (thousands) |
|---|---|
| England | 4,651 |
| Wales | 300 |
| Scotland | 800 |
| Ireland | 900 |
| France in its 1328 borders, with Flanders, Brittany, Burgundy and Guyenne | 16,998 |
| Franche-Comté, Dauphiné, Provence and the Comtat | 1,145 |
| Castile | 3,200 |
| Portugal | 1,000 |
| Peninsular Crown of Aragon | 980 |
| Majorca | 205 |
| Navarre | 170 |
| Granada | 350 |
| Marinid Iberia | 40 |
| Canaries | 60 |
| Man, Channel Islands, Orkney, Shetland, Iceland and the Faroes | 110 |
| **Iberia without the Canaries** | **5,945** |

- **How the totals were split.** Inside each country, regions are shared by county poll-tax weights (England, 1377
  returns), by hearth density and area (France), or by area and settlement (elsewhere).
- **Urban share** is my estimate, raised where the listed towns of 2,000 and over imply more. Such regions say so in
  their `source`.
- **Town populations** are 1330s estimates where one exists (Paris c. 200k, Ghent c. 60k, Granada c. 50k, Bruges c. 45k,
  Barcelona c. 40k, Rouen c. 40k, London c. 80k, Montpellier c. 35k, Toulouse c. 35k). Everything else is marked
  "pop guess" in the place's `notes`. English towns are roughly 1.8 × their 1377 poll-tax payers. All Scottish, Irish and
  Gaelic figures are guesses.

## People: what was checked and what is uncertain

Checked against reference works (Wikipedia and its sources, December 2026):
- the birth dates and children of Edward III (including William of Hatfield, born December 1336, died early 1337),
  Philippa (c. 1310–1315), Joan II of Navarre's children, James III of Majorca (son James, c. 1336), Alfonso XI's
  legitimate and illegitimate children, Peter IV (married Maria of Navarre in July 1338), Odo IV's son Philip (b. 1323),
  and Yusuf I (no children until 1339);
- Henry O'Neill (king of Tír Eoghain 1325–45), Conchobar Ó Domhnaill (1333–42), Muirchertach Ó Briain (1317–43),
  Toirdhealbhach Ó Conchobhair (1324–50), Ualgarg Ó Ruairc (1316–46), Seoan Mac Mathghamhna (1331–42), Ruaidhrí Ó Cellaigh
  (c. 1332–39) and Domhnall mac Airt MacMurrough (1323–38);
- John I of Comminges (1336–39), Roger-Bernard of Périgord (1336–68), the masters of Alcántara (Ruy Pérez Ponce 1335–37),
  the siege of Lerma (from June 1336) and the Castilian–Portuguese war of 1336–39.

Uncertain:
- **Ireland.** The king of East Breifne (Maol Sheachlainn Ó Raghallaigh is a guess), the Maguire king (Ruaidhrí), the chiefs
  of the midland septs (left unnamed), and most Gaelic birth years (`null`).
- **France.** Guy I of Blois's, Raoul of Brienne's, Guy VII of Forez's, Henry IV of Bar's and Bernard-Ezi of Albret's birth
  years (approximate). Aymar V of Valentinois (identity and dates). The bishop of Mende's name. Who held the viscounty of
  Limoges (John III or Joan of Penthièvre).
- **Iberia.** The names of the masters of the Portuguese orders and the archbishop of Santiago (left generic).
- **Scotland.** Whether Duncan of Fife was back on the Bruce side by the end of 1336. Edward Balliol's whereabouts (capital
  given as Perth).
- **John Pulteney's** birth year (approximate).
- **Philip of Navarre's** birth year (c. 1333, other sources 1336).
- **The Leinster king's** reign dates.

## Sources

- **England, France and Scotland.**
  - J. Sumption, *The Hundred Years War I: Trial by Battle* (1990).
  - W. M. Ormrod, *Edward III* (2011).
  - M. Prestwich, *Plantagenet England 1225–1360* (2005).
  - R. Cazelles, *La société politique et la crise de la royauté sous Philippe de Valois* (1958).
  - J. Favier, *La guerre de Cent Ans* (1980).
  - M. Vale, *The Angevin Legacy and the Hundred Years War* (1990).
  - R. Nicholson, *Edward III and the Scots* (1965) and *Scotland: the Later Middle Ages* (1974).
  - M. Penman, *David II* (2004).
  - A. Beam, *The Balliol Dynasty* (2008).
  - R. A. McDonald, *The Kingdom of the Isles* (1997).
- **Ireland.**
  - A. Cosgrove (ed.), *A New History of Ireland II* (1987).
  - *Dictionary of Irish Biography*.
  - the king lists in Wikipedia's articles on the Irish kingdoms.
- **Low Countries.**
  - D. Nicholas, *Medieval Flanders* (1992).
  - W. Prevenier and W. Blockmans, *The Burgundian Netherlands* (1986).
- **Iberia.**
  - J. N. Hillgarth, *The Spanish Kingdoms 1250–1516* (1976).
  - J. F. O'Callaghan, *The Gibraltar Crusade* (2011).
  - T. N. Bisson, *The Medieval Crown of Aragon* (1986).
  - D. Abulafia, *A Mediterranean Emporium* (1994).
  - L. P. Harvey, *Islamic Spain 1250–1500* (1990).
  - A. H. de Oliveira Marques, *História de Portugal*.
  - B. Leroy, *La Navarre au Moyen Âge* (1984).
- **Population.**
  - Broadberry, Campbell, Klein, Overton and van Leeuwen, *British Economic Growth 1270–1870* (2015).
  - the 1377 poll-tax returns (C. Fenwick ed.).
  - F. Lot (1929) and J. Dupâquier (ed., 1988) on the 1328 *État des paroisses et des feux*.
  - É. Baratier, *La démographie provençale* (1961).
  - M. A. Ladero Quesada on Castile and Granada.
  - R. R. Davies, *The Age of Conquest* (1991).
- **Coordinates** are those of the real places, from general geographic knowledge. No dataset or game file was copied.

Web checking was limited: the shared web-search budget ran out early in the session, and the remaining checks were made by
fetching reference pages directly.

## Validation

`validate.py` (kept outside the repository) strips the comment lines and parses every file. It checks:
- unique tags, place names, lordship, region, culture and religion ids;
- that every `owner`, `lordship`, `region`, `culture`, `religion`, minority, polity `capital`, lordship `seat`, overlord and
  war party resolves;
- that each capital belongs to its polity, and each seat carries its own lordship;
- that each lordship's realm equals the owner of its places;
- that every polity, lordship and region has at least one place;
- that all coordinates fall inside 25°W–75°E, 10°N–72°N.

Summary of the last run:

```
files parse: polities 38, places 1869, lordships 106, regions 122, wars 19, cultures 39, religions 4
errors: 0
warnings: 0
places by kind: {'city': 114, 'town': 1058, 'rural': 517, 'castle': 180} | ports: 273
population (thousands) by country, from regions_1337.json:
  England: 4651 | Wales: 300 | Scotland: 800 | Ireland: 900
  France (1328 kingdom incl. Flanders, Brittany): 16998
  Franche-Comté, Dauphiné, Provence, Comtat: 1145
  Crown of Castile: 3200 | Portugal: 1000 | Crown of Aragon (peninsular): 980 | Kingdom of Majorca: 205
  Navarre: 170 | Granada: 350 | Marinid Iberia: 40 | Canaries: 60
  Man, Channel Is., Orkney-Shetland, Iceland, Faroes: 110
  Iberia (excl. Canaries): 5945 | all regions: 30909
rough population by owner (region population shared by place weight 1+pop):
  FRA 14408, ENG 5767, CAS 3200, BRT 1202, POR 1000, ARA 980, BUR 942, FLA 766, SCO 449, NAP 437, GRA 350, DAU 278,
  MAJ 205, NAV 170, BAL 134, VLT 82, NOR 77, THO 47, DSM 42, MAR 40, CON 32, ISL 30, TYR 29, PAP 28, ...
largest nearest-neighbour gaps (km): Eivissa 115, Kirkjubæjarklaustur 114, Vatnsfjörður 100, Echedo 82, ...
median nearest-neighbour distance (km): 17.9
```

(The FRA figure in the rough by-owner split includes English Gascony and Ponthieu, which are FRA lordships. ENG includes
Wales, the ceded Scottish counties and the Irish colony.)

## Coordinator's corrections

- La Côte-Saint-André is owned by SAV, not DAU: it was Savoyard until the exchange of 1355 (raised by the centre
  gazetteer). The Voiron area has no named place here; the assembler's border check should list it if anchors there
  disagree with the centre's Savoyard places.

## Review corrections (December 2026)

An adversarial review (`docs/reviews/gazetteer_west.md`) changed the following. Ids, tags and counts are unchanged.
- Lordship heads: Douglas is Hugh Douglas, Lord of Douglas 1333-42 (not William Douglas of Liddesdale); Cardona is
  Hug II (b. 1328, viscount from 1334), not Hug I; Montesa is Pere de Thous (master 1327-74), not Arnau de Soler.
  Named where they were blank: Juan Fernández de Limia (archbishop of Santiago 1330-38), Estêvão Gonçalves Leitão
  (Order of Christ 1335-44) and Gonçalo Vasques (Avis 1336-41). The Order of Christ's seat is Castro Marim, its
  headquarters until 1356.
- Place names that did not exist yet: King's Lynn is Bishop's Lynn (renamed 1537), Ciudad Real is Villa Real (1420),
  Sos del Rey Católico is Sos (1452), Alcalá la Real is Qal'at Banī Sa'īd (named by Alfonso XI in 1341), and
  Bailieborough is Killycolly (planter town c. 1610).
- Aymar V of Valentinois is confirmed (count 1329-39, b. 1271). Cupar held out against Murray in 1337 (fife, BAL).
  Lara is no longer a lordship ally of Portugal (Juan Núñez made peace at Lerma in late 1336). Calais under Artois is
  supported by its charter, which had been granted by a Countess of Artois.
- Left for the coordinator: centre also defines Bar-le-Duc, Ligny, Gondrecourt and Clermont-en-Argonne (as polity BAR)
  and Vaucouleurs (as LOR); the assembler keeps centre's copies. West's TYR, BRE, FER and THO collide with centre's
  Tyrol, Bremen and Ferrara and east's Thopia, and will be renamed by the assembler.
- The County of Bar is left to the centre file, where it is the polity BAR (its count held Bar-le-Duc and the
  Barrois mouvant of the King of France by homage since 1301, and the rest of the Empire). The `bar` lordship and its
  four places (Bar-le-Duc, Clermont-en-Argonne, Ligny-en-Barrois, Gondrecourt) were removed here to end the
  duplicate; the homage to France is a tie in the centre's file. Vaucouleurs stays French (bought by Philip VI in
  1335).
