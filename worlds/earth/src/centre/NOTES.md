# Centre gazetteer, 1 January 1337: notes

Region: the Empire north of the Alps (the electorates, the larger principalities, the bishoprics and the free cities),
the Swiss and the Habsburg–Swiss borderlands, Savoy, the Low Countries without Flanders, Lorraine and Bar, the Bohemian
crown with Silesia and Lusatia, Italy with Corsica, Sardinia, Sicily and Malta, Denmark, Sweden with Finland, Norway,
Teutonic Prussia, Livonia and Danish Estonia. Agent E2b. The files follow `docs/design/earth.md`. Every file is a JSON
array; `//` comment lines appear only at the top.

| File | Count |
|---|---|
| polities_1337.json | 116 polities (19 fixed tags + 97 others) |
| places_1337.json | 1,998 places (170 cities, 1,053 towns, 112 castles, 663 rural anchors; 272 ports) |
| lordships_1337.json | 187 lordships (98 lay, 59 town, 28 church, 2 Order) |
| regions_1337.json | 189 regions |
| wars_1337.json | 26 wars, truces, alliances, vassalages and disputes |
| cultures.json / religions.json | 81 cultures / 5 religions |

## Overlap with the west and east gazetteers

The west and east files were already written when this one was finished, and their regions overlap this brief. To keep
one version of each place, the overlapping parts are **left to them** and are not in these files:

- **West** has the County of Burgundy, the Dauphiné (with Faucigny), Valentinois, Provence, Nice, Avignon and the
  Comtat, and Orkney, Shetland, the Faroes and Iceland. So this file has no DAU polity and no places there. Savoy,
  Geneva, Vaud, the Valais, Bresse and Bugey, the Swiss, Neuchâtel and Montbéliard are here.
- **East** has Venetian Dalmatia (as VEN), Ragusa (as its own RAG) and Kuyavia and Dobrzyń (as TEU). So they are not
  here. Venetian Istria, Trieste, Prussia, Pomerelia and Livonia are here.
- **One disagreement**, since settled: west made La Côte-Saint-André (and the Viennois around Voiron) Dauphinois. These
  were Savoyard castellanies until the Treaty of Paris (1355); the west file now has La Côte-Saint-André as SAV.
- My dropped versions are kept outside the repo and can be supplied if the assembler prefers this agent's Arelat.

Other regions' polities are named only by fixed tags: BUR (Orbe in the Jura, 1 place), ARA (Aragonese Sardinia, 15
places), and in wars POL, LIT, NOV and FRA (the homage for the Barrois mouvant).

## Schema details and extensions

- `polities`: `empire` (true for 90 members of the Empire, including imperial Italy and the Livonian bishops; false for
  the papal lands, Naples, Sicily, Venice, Scandinavia, the Teutonic Order and the Silesian duchies). `ruler.born_approx`,
  `ruler.title`, `ruler.notes`; `ruler.office: true` with `born: null` for collective heads (Venice's doge is a person;
  the Genoese captains, the Florentine priors, Siena's Nine, Bern, Lübeck, Cologne, Erfurt, Metz, Strasbourg and the
  Forest cantons are offices). DEN has `interregnum: true`.
- `places`: `pop_guess: true` on every population (all are estimates; the big cities follow Ginatempo & Sandri and
  Bairoch et al.). `drop_order` on 700 places (see below). Jewish communities are `minorities` with religion `jewish`
  and culture `ashkenazi` (Empire) or `italian_jewish` (Italy, Sicily), share 0.03 unless stated.
- `lordships`: `realm` always equals the `owner` of every place tagged with it. `head.uncertain: true` marks 9 heads
  whose name or birth we could not confirm. `head.office: true` marks councils and collective heads.
- `regions`: `area_group` ties each region to a total in the table below.
- `wars_1337.json` uses the shape the west gazetteer proposed: `{id, type, name, since, until?, attackers/defenders |
  parties | overlord/vassal | claimant/target, status_1337?, notes, sources}`; a lordship can stand for a side as
  `{"lordship": id}`.

## Place density: 2,000 places, with a drop order to 1,300

The working set had 2,853 places. Nearest-place assignment draws five maps at once (owner, lordship, region, culture,
religion), and the Empire and northern Italy are the most fragmented map in Europe, so the brief's 900–1,300 cannot
hold every border. We pruned greedily:

- **Kept always** (970): polity capitals, lordship seats, cities, towns of 2,000 or more, ports with a population, and
  every place with a note.
- The rest were removed one at a time, cheapest first. A removal's cost is the land area (0.05° grid, weighted by
  cos latitude) whose nearest place would then differ from the full set's nearest place in owner (weight 1), lordship
  (0.5), region (0.4), culture (0.4) or religion (0.6), plus a penalty for land more than 60 km from a place. The west
  and east places were fixed neighbours, so borders with them count too. No region was allowed below three places.
- About 250 places cost nothing to remove. At **2,000** places, 1.2% of the centre's land changes owner against the
  full set. Going to 1,300 would put 6.3% of the land under the wrong owner.
- So the file keeps 2,000. The 700 places with `drop_order` 1–700 are the next to go, in that order: dropping
  `drop_order ≤ n` gives the best 2,000 − n set that this method found.

Coverage: no land in the region is more than 120 km from a place except the Kainuu and North Karelian wilderness
(64–65°N, 27–31°E, nearest to the east's NOV places or ours) and the high fells of Swedish Lapland. These were not
farmed in 1337. Two places fall in the coarse land mask's water (Stavoren on the Zuiderzee shore; Kuopio among lakes);
both are on land.

## Polity or lordship: the calls

- **The Empire is not a polity.** Louis IV is BAV (Upper Bavaria) with the imperial title. His excommunication and the
  papal refusal to recognise him are in `wars` (`louis_vs_papacy`). The emperor's own direct holdings are BAV lordships:
  the free and imperial cities that are not polities, the Alsatian bailiwick (the later Decapolis), Toul, Verdun,
  Solothurn and St Gallen (Besançon is in the west file).
- **Free and imperial cities.** Cologne, Lübeck, Erfurt, Metz, Strasbourg, Bern and Zürich are polities. Large cities
  are their own town lordships (Regensburg, Augsburg, Ulm, Konstanz, Nuremberg, Frankfurt, Aachen, Dortmund, Goslar,
  Hamburg, Bremen and others). The small Swabian, Franconian, Middle Rhine, Wetterau and Thuringian imperial cities are
  **grouped** into seven league lordships (`upper_swabian_cities`, `neckar_cities`, `ries_cities`, `franconian_cities`,
  `rhine_cities`, `wetterau_cities`, `thuringian_cities`). This follows the city leagues of the 1330s (the Swabian
  league of 1331) and keeps the lordship count inside 100–200.
- **Folded counts.** Counts and lords without their own polity are lordships under the neighbouring prince:
  Württemberg's neighbours (Hohenberg, Fürstenberg, Montfort, Werdenberg) under AUS, Hohenlohe under WRZ, Katzenelnbogen
  under MAI, Sponheim and Zweibrücken under PAL, Lippe under PAD, Ravensberg under OSN, Hoya and Verden under BRE,
  Schaumburg under MIN, Arnsberg and Soest under KOL, Loon, Chiny and Stavelot under LIE, Heinsberg under
  JUL, the Vögte of Weida, Gera and Plauen under MEI, Saarbrücken under LOR, Gruyère and Vaud under SAV, and others. A
  further ~100 small lordships (minor counts, abbeys, commanderies) were folded into their prince with no lordship.
  These are judgement calls on grain, not claims of subjection.
- **Bohemian crown.** BOH holds Bohemia, Moravia, the Egerland (pledged 1322), Upper Lusatia, Wrocław (since 1335) and
  Glatz directly. Moravia's royal towns are the lordship `moravia` of Charles, margrave since 1334. Legnica (LEG), Opole (OPO) and Opava (OPA) are polities with `overlord: BOH`. The smaller vassal
  duchies (Żagań with Ścinawa, Oleśnica, Ziębice, Cieszyn with Oświęcim, Bytom) are BOH lordships. Świdnica (SWI) and
  Jawor (JAW) were still outside the crown and are independent. Henry of Jawor's exchange for Głogów comes later in 1337.
- **Brandenburg** is the Wittelsbach Louis V's. Lower Lusatia is counted with it (its pledges in these years are
  uncertain). Saxe-Wittenberg (SAX) holds the
  disputed electoral vote.
- **Denmark** has no king. DEN carries Valdemar (b. c.1320, later Valdemar IV, then in Bavaria) as heir with no power.
  His elder brother Otto, a prisoner at Segeberg, is kin. Almost every Danish place is in one of two pawn lordships at
  autonomy 0.95: `jutland_pawn` (Jutland and Funen, Gerhard III of Holstein-Rendsburg) and `zealand_pawn` (Zealand,
  Lolland and Falster, John III of Holstein-Plön). Schleswig (SLE, Valdemar V) is a Danish fief. **Scania and Blekinge are
  SWE** (since 1332). **Halland** is a DEN lordship under Ingeborg, King Magnus's mother, for her Porse sons (uncertain).
  Danish Estonia is DEN: the city of Reval plus the Harria-Vironia knighthood.
- **Sweden and Norway** are separate polities (SWE, NOR) with the same ruler, Magnus Eriksson. Jämtland and Härjedalen
  are NOR, and Bohuslän is NOR. Gotland's farmers and Visby are separate SWE lordships. Sami lands are SWE or NOR rural
  anchors, Sami culture and `uralic_pagan` religion. Oulu and the Savo wilds are SWE but contested under the Nöteborg
  line.
- **The Teutonic Order** (TEU) holds Prussia and Pomerelia (Bütow bought 1329). Kuyavia and Dobrzyń are TEU in the east
  file. The Prussian bishoprics (Ermland vacant, Kulm, Pomesania, Samland) and the big Hanse towns are lordships. The
  Livonian Order (LIV, `overlord: TEU`) holds Riga city (since 1330) and Courland. The archbishop of Riga (RIG) and the
  bishops of Dorpat (DRP) and Ösel-Wiek (OSL) are imperial princes.
- **Italy.**
  - Signorie are `household` realms with agnatic succession. Communes are `republic`.
  - Mastino II (VER) holds Verona, Vicenza, Padua (Marsilio da Carrara as lordship), Treviso, Feltre, Belluno, Brescia,
    Parma and Lucca with Pescia and the Lunigiana coast.
  - Azzone Visconti (MIL) holds Milan, Bergamo, Como, Lodi, Crema, Cremona, Vercelli, Piacenza and Borgo San Donnino.
    Novara is Giovanni Visconti's lordship. Bellinzona and Locarno belong to the Rusca.
  - Pavia is the Beccaria's (PAV). Reggio is Gonzaga (MAN, since 1335). Modena and Ferrara are Este (FER, a papal vicar
    for Ferrara).
  - Asti, Alessandria, Tortona, Cuneo, Alba and Mondovì are Angevin (NAP). This is uncertain for Alessandria and Tortona.
    Prato is also NAP, an Angevin lordship until 1351.
  - Piedmont of the Savoy-Achaea (James, b. 1315) is a SAV lordship.
  - The Papal States (PAP) are a frame for signori: the Alidosi, the Manfredi, the Varano, the Trinci, the Monaldeschi,
    the prefects of Vico, Mercenario of Fermo, Rome's commune and the Orsini, Colonna and Caetani barons. Bologna (BOL,
    a commune after the legate's expulsion in 1334; the Pepoli take it in 1337), Perugia (PER), Rimini (RIM), Ravenna
    (RAV), Forlì (FOR) and Urbino (URB) are polities.
  - Arezzo (ARZ) is the Tarlati's until the sale to Florence on 7 March 1337.
  - Genoa (GEN) holds Corsica (coastal fortresses; the interior lords are a lordship) and the Doria's Sardinian towns. Its
    Guelf exiles hold Monaco.
  - Sardinia: Cagliari, Sassari and Iglesias are ARA; Arborea is ARB with `overlord: ARA`.
  - Sicily (SIC) is Frederick III's, who dies on 25 June 1337. The duke of Randazzo and the baronial clans are lordships.

## Uncertainties

- **Births.** Birth years of most counts, bishops and Italian signori are approximate (`born_approx`), and 9 lordship
  heads are still marked uncertain after the review (it settled 81 of 90): the Plassenburg Otto of Orlamünde, the
  Guidi, the Roman Orsini, the Fieschi, the Corsican lords, the Sardinian Doria, Ruffo of Catanzaro, Celano and
  Peralta's Sciacca.
- **Who held what on the day:**
  - Feltre and Belluno (Scaliger until Charles of Luxembourg took them in 1337).
  - Pirna (Bohemian pledge?) and Belfort (Ferrette inheritance; held by Joan of Montbéliard until 1349/50).
  - Mechelen (Flemish-Brabant condominium).
  - The Monaco garrison, the Trent see (vacant 1336–38) and the Ermland see (vacant).
  - Alessandria and Tortona (Angevin or independent).
  - The Halland regency.
- **Recent change.** Several places changed hands during 1337. Their notes give the date, and the owner is the one on
  1 January: Padua (3 August), Brescia (October), Broni and Piacenza, Arezzo (March), Bologna (Pepoli, August), Kuyavia's
  Bydgoszcz (east).
- **Populations.** City sizes are estimates. Florence's ~95k follows Villani's 1338 figures. Milan (100k?) and Venice
  (110k?) are the largest. Many small-town figures are guesses. The region totals are allocations (see below) and carry
  the uncertainty of the area totals: about ±20% for Germany, Bohemia and Scandinavia, and more for Livonia.

## Population (thousands, 1 January 1337)

Each region's population is the sum of its places' populations plus a rural part. The rural part is a density class
(people/km²) times the land area of the region's nearest-place cells, scaled so that each area matches a total from
the literature. Urban share is the place population over the total.

| Area | Population | Urban share | Basis |
|---|---|---|---|
| Germany (without Silesia and Prussia) | 12,610 | 10% | Abel c.14m for Germany incl. Silesia and Prussia; Russell, McEvedy & Jones lower |
| Low Countries (without Flanders) | 2,300 | 16% | Brabant hearths 1374/1437 (Blockmans), later counts projected back |
| Lorraine and Bar | 550 | 13% | our estimate |
| Austria and the eastern Alps | 2,000 | 7% | McEvedy & Jones |
| Switzerland | 650 | 14% | Bickel 1947 |
| Savoy, Geneva and Bresse | 450 | 4% | our estimate |
| Bohemia | 1,600 | 9% | Čechura, Klápště: 1.5–2m |
| Moravia | 650 | 8% | same |
| Silesia | 755 | 14% | Kuhn; Gieysztor's 1.75m for Polish lands incl. Silesia (1320) |
| Upper Lusatia | 140 | 15% | our estimate |
| Italy with Corsica, Malta and Venetian Istria | 11,807 | 18% | Malanima: 12.5m in 1300, lower after the famines |
| Denmark with Scania, Halland, Blekinge, Schleswig | 1,050 | 6% | Benedictow |
| Sweden with Finland and Gotland | 700 | 5% | Benedictow, Myrdal |
| Norway (mainland) | 400 | 5% | Benedictow, Sandnes |
| Teutonic Prussia with Pomerelia | 450 | 14% | Boockmann |
| Livonia and Estonia | 445 | 6% | very uncertain |
| **Total** | **36,557** | | |

Germany within the 1914 borders (Germany + Silesia + Prussia) is 13.8 million in these files.

## Sources

General: *Lexikon des Mittelalters*; Schwennicke, *Europäische Stammtafeln*; NDB/ADB; *Dizionario Biografico degli
Italiani*; Spindler (ed.), *Handbuch der bayerischen Geschichte* II; *Historisches Lexikon der Schweiz*; Villani,
*Nuova Cronica*; Boockmann, *Der Deutsche Orden*; Urban, *The Teutonic Knights*; Rowell, *Lithuania Ascending*; Backman,
*The Decline and Fall of Medieval Sicily*; Lane, *Venice*; Epstein, *Genoa and the Genoese*; Casula, *La Sardegna
aragonese*; Dollinger, *The German Hansa*; Hoensch, *Die Luxemburger*. Population: Russell (1958), McEvedy & Jones
(1978), Abel (1978), Malanima (2005), Ginatempo & Sandri (1990), Bairoch, Batou & Chèvre (1988), Benedictow (2004).
Coordinates are of the real places, from memory and checked against the Natural Earth land mask. No game's province or
tag list was used.

**Web checks.** The shared web-search budget was used up before this work began, so nothing was searched. About 25
facts were checked by fetching Wikipedia articles directly:

- Azzone Visconti's conquests and their dates
- Mastino II's holdings and children
- the Beccaria in Pavia
- Thomas II of Saluzzo
- William V of Jülich
- the Livonian master
- the archbishop of Riga and the bishops of Dorpat and Ösel
- the Ermland vacancy
- Gorizia's John Henry IV
- Henry I of Jawor and Bolko II of Świdnica
- Bolko II of Opole
- Nicholas II of Opava
- Theodore I of Montferrat
- Eric I of Saxe-Lauenburg
- Baden and Werle in 1337
- Oldenburg
- Katzenelnbogen
- Henry III of Mainz
- Halland after 1330

Everything else is from memory and is marked approximate where we were unsure.

## Validation

A script parses every file after stripping the `//` lines. It checks:

- Every owner, overlord and war party is a polity defined here or one of the external fixed tags (ARA, BUR, POL, LIT,
  NOV).
- Every lordship, region, culture and religion that is referred to is defined, and none is defined twice.
- Every capital and lordship seat is a place: a capital is owned by its polity, and a seat carries its own lordship.
- Each lordship's realm equals the owner of all its places.
- Every region has places.
- All coordinates lie within 25°W–75°E and 10°N–72°N.

Last run: **0 errors**. 116 polities, 1,998 places, 187 lordships, 189 regions, 26 wars, 81 cultures, 5 religions. The
population totals by area are as in the table above, 36,557 thousand in all. Owner maps of the nearest-place
assignment, drawn together with the west and east places, were inspected for Germany and the Low Countries, Italy, and
Scandinavia with the Baltic.

## Review corrections (December 2026)

An adversarial review (`docs/reviews/gazetteer_centre.md`) changed the following. The drop order and the method
above are unchanged; the counts above are the new ones.

- **New polities.** Cambrai (`CAM`, Bishop William of Auxonne, 1336–42) was an imperial prince-bishopric, not Hainaut's.
  Neuchâtel (`NEU`, Count Rudolf IV) and Montbéliard (`MBL`, Count Othenin under Hugh of Chalon's guardianship) were
  imperial counties, not lordships of the Free County. Their three lordships were removed. Orbe stays BUR.
- **New lordships.** `chiny` (Chiny, Montmédy, Virton) under LIE: Dietrich of Heinsberg's from 1336, sold to Luxembourg
  only in 1364. `moravia` under BOH (Charles, margrave since 1334), which now holds Olomouc city as well as the royal
  towns.
- **New tie.** `barrois_mouvant`: Bar's liege homage to France for the lands west of the Meuse (Treaty of Bruges, 1301).
- **Dropped duplicates.** Vaucouleurs (west, FRA) and Polangen (east, Palanga, LIT).
- **Owners.** Halle to Hainaut. Locarno into the Rusca lordship.
- **Populations.** Genoa 60k → 90k (`genovesato` 190k → 220k). Malta 35k → 12k.
- **Titles.** Guelders and Bar are counties in 1337 (duchies from 1339 and 1354).
- **Kin.** Albert II of Gorizia (d. 1327) removed. Amadeus III of Geneva b. 1311, his son Aymon b. c.1335. Elisabeth
  of Austria b. c.1285. The Porse half-brothers b. 1328 and 1329. Konrad I of Oldenburg is a half-brother.
- **Lordship heads.** Nine wrong heads were replaced (and three more by the new polities above):
  - Česká Lípa: Hynek Berka of Dubá (the id `wartenberg` is kept);
  - Verden: John Hake; Schaunberg: Henry V; Hohenberg: Hugo; Fürstenberg: Henry II;
  - Katzenelnbogen: William II; Weimar-Orlamünde: Frederick I; Schwerin: Henry III;
  - Volterra is a commune until 1340.

  Four unnamed heads were named: Nicola Caetani (Sermoneta), Giovanni Malaspina (Osilo), John Nyborg (Roskilde) and
  John (Courland).

  Births were corrected, and 81 uncertain marks were cleared.
