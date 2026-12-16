# Review: centre gazetteer for 1 January 1337

Files reviewed: `worlds/earth/src/centre/` (polities, places, lordships, regions, wars, cultures, religions, NOTES.md),
checked against the west, east and south gazetteers. December 2026.

## Verdict

The centre gazetteer is sound at the level that matters most: every one of its 113 sovereign rulers is the person
reigning on 1 January 1337, the hard Wittelsbach, Luxembourg, Habsburg, Danish and Italian cases are handled
correctly, the coordinates are good and the area totals sit inside the literature's ranges. Its errors were in the
second rank: four small realms folded under the wrong prince (Cambrai, Neuchâtel, Montbéliard, Chiny), wrong or
anachronistic heads for about a dozen lordships, kin who were dead or not yet born, two places duplicated with the
neighbours, Genoa and Malta badly sized, and a few anachronistic titles. I fixed what I could prove; what remains open
is mostly a lesser lord whose name no source I could reach gives, or a pledge whose date the sources do not settle.

## Method

- **Polities.** All 113 polities were read: ruler, regnal number, house, birth, spouse, children, kin, capital,
  overlord, empire flag, strength and notes. The doubtful ones were fetched from Wikipedia (en, de, fr, it, cs, pl,
  sv, da) by direct URL; web search was not available.
- **Places.** All 2,000 places were listed by owner and read for owner, lordship, culture and name. Coordinates were
  compared by name with Natural Earth's populated places: 262 matched, all within 12 km (the rest have no Natural Earth
  namesake; the largest 200 and every capital and seat were read by eye).
- **Lordships.** All 188 were read. The 90 heads marked uncertain were checked in three batches against Wikipedia
  lists and family articles (German counts; churchmen and Scandinavia; Italy).
- **Wars, populations, neighbours.** Every war and tie was read. Region densities were computed from the land area of
  each region's nearest-place cells (Natural Earth 1:50m land, all four regions' places as seeds). Places within 25 km
  of another region's place were compared, and tags compared across all four gazetteers.
- **Validation.** A validator in the session scratchpad (not in the repository) re-implements the NOTES checks:
  every owner, lordship, region, culture, religion, minority, capital, seat, overlord and war party resolves; each
  capital belongs to its polity and each seat carries its own lordship; each lordship's realm is the owner of its
  places; no id, place name or coordinate pair is defined twice; only schema keys are used. It reports 0 errors after
  the changes.

## Findings: fixed

| What | Where | Was | Now | Confidence | Source |
|---|---|---|---|---|---|
| Anachronism in the emperor's means | polities `BAV` strength | "his sons' gains (Brandenburg 1323, Holland-Hainaut through his wife)" | Brandenburg only; Holland-Hainaut comes to the Wittelsbachs in 1345 | certain | general (Margaret inherits in 1345) |
| Cambrai | lordship `cambrai` under HAI | folded under Hainaut; bishop "Guy IV of Ventadour" | new church polity `CAM`, Prince-Bishopric of Cambrai (Cambrai, Le Cateau); bishop William of Auxonne (1336–42). Guy of Ventadour held the see only 1342–49 | certain (bishop), likely (polity) | fr.wikipedia *Liste des évêques de Cambrai* |
| Neuchâtel | lordship `neuchatel` under BUR | head Louis (count only from 1343) | new polity `NEU`, County of Neuchâtel, Rudolf IV "Rollin" (b. 1274, lord 1288, count 1296–1343), heir Louis (b. 1305). The Chalon-Arlay held its suzerainty of the Empire (1288), not of the Free County, and John II of Chalon-Arlay was leading the Comté barons against Odo IV in 1336–37 | certain (count), likely (polity) | de.wikipedia *Liste der Herrscher von Neuenburg*; fr.wikipedia *Rodolphe IV de Neuchâtel* |
| Montbéliard | lordship `montbeliard` under BUR | head Henry of Montfaucon | new polity `MBL`, County of Montbéliard, an imperial county; count Othenin "the Mad" (1322–38) under the guardianship of his uncle Hugh of Chalon; Henry of Montfaucon (his sister's husband) invested only on 23 January 1339 | likely | fr.wikipedia *Liste des comtes de Montbéliard*, *Othenin de Montbéliard* |
| Orbe | places | BUR, "Chalon-Arlay lordship" | still BUR, with the note corrected: the Montfaucon held it in 1337 (the Chalon later), barons of the Free County; a Burgundian enclave in Vaud, so it stays with BUR | likely | fr.wikipedia *Orbe (Vaud)* |
| County of Chiny | places Chiny, Montmédy, Virton | owned by BOH (Luxembourg) | new lordship `chiny` under LIE beside Loon, head Dietrich of Heinsberg, count of Loon and Chiny 1336–61; Chiny was sold to Luxembourg only on 16 June 1364 | certain (holder), likely (realm) | en.wikipedia *County of Chiny* |
| Barrois mouvant | wars | no tie | new `barrois_mouvant` vassalage, FRA over BAR since the Treaty of Bruges (4 June 1301), for Bar-le-Duc and the lands west of the Meuse; Henry IV is count since November 1336 | certain | general (Treaty of Bruges 1301); en.wikipedia *County of Bar* |
| Duplicate place | places Vaucouleurs (LOR, rural) | duplicated the west's Vaucouleurs (FRA town, bought by Philip VI in 1335), and the loader would have kept the centre's LOR copy | dropped from the centre | likely | fr.wikipedia *Vaucouleurs (Meuse)* (crown domain; formal union 1365) |
| Duplicate place | places Polangen (LIV, rural) | duplicated the east's Palanga (LIT), and the loader would have kept the centre's Order copy | dropped: the Palanga coast was Samogitian until Melno (1422) | likely | east gazetteer; general |
| Halle | places | BRB | HAI: Halle was a Hainaut town on the Brabant border | likely | en.wikipedia *Halle, Belgium* |
| Locarno | places | MIL, no lordship | in the Rusca lordship with Bellinzona, as the file's own notes say | certain | file's notes |
| Margrave of Moravia | lordships | none; Charles appears only as a child of John | new lordship `moravia` under BOH (seat Brno), head Charles of Luxembourg, margrave since 1334; Olomouc city (royal) moved out of the bishop's lordship | likely | general (Charles made margrave of Moravia in 1334; Olomouc a royal town) |
| Genoa | places Genova, region `genovesato` | 60k | 90k (about 100k c. 1300 in the usual estimates, less after the civil war of 1317–31); region 190k → 220k | likely | general (Chandler; Hohenberg and Lees: Genoa about 100,000 c. 1300) |
| Malta | region `malta` | 35k | 12k: 316 km² of land; Abbate's report of 1240/41 counts 1,119 families; about 20,000 when the Knights came in 1530 | likely | en.wikipedia *History of Malta* |
| Anachronistic titles | regions `guelders`, `bar` | "Duchy of Guelders", "Duchy of Bar, Toul and Verdun" | County (Guelders a duchy from 1339, Bar from 1354) | certain | general |
| Count of Geneva | polities `GVA` | Amadeus III b. c.1300; son Aymon b. c.1325 | b. 29 March 1311; married Mahaut in 1334, so Aymon b. c.1335 | certain | en.wikipedia *Amadeus III, Count of Geneva* |
| Gorizia | polities `GOR` kin | "Albert II of Gorizia, uncle and guardian" among the living | removed: he died in 1327; strength text corrected | certain | de.wikipedia *Albert II. (Görz)* |
| Lorraine | polities `LOR` kin | mother "Isabella of Austria, b. 1302" | Elisabeth (Isabella) of Austria, b. c.1285 (d. 1353) | certain | en.wikipedia *Elisabeth of Austria, Duchess of Lorraine* |
| Sweden | polities `SWE` kin | Porse half-brothers b. 1320 and 1322 | b. c.1328 and c.1329: Knut Porse married Ingeborg on 21 June 1327 | certain | sv.wikipedia *Knut Porse* |
| Oldenburg | polities `OLD` kin | Konrad I "cousin and co-count" | half-brother and co-count (from 1324) | certain | de.wikipedia *Liste der Grafen von Oldenburg* |
| Randazzo | lordship `randazzo` head note | John "also Duke of Athens and Neopatras" | only after his brother William died in August 1338 | certain | general |
| Česká Lípa | lordship `wartenberg` | Henry the Younger of Lipá (Ronovci, "Lipá and Wartenberg") | Hynek Berka of Dubá (b. 1297), who bought Lipá after Henry of Lipá left for Moravia in 1319; renamed "Berka of Dubá at Česká Lípa", id kept | likely | cs.wikipedia *Česká Lípa*, *Hynek Berka z Dubé* |
| Bishop of Verden | lordship `verden` | John of Zesterfleth (bishop 1381–88) | John Hake (John of Göttingen), 1331–41 | certain | de.wikipedia *Johannes Hake* |
| Bishop of Roskilde | lordship `roskilde_bishop` | unnamed | John (Jens) Nyborg, 1330–44 | certain | da.wikipedia *Roskildes bisperække* |
| Bishop of Courland | lordship `courland_bishop` | unnamed | John (1332–53), a priest of the Order | likely | en.wikipedia *Bishopric of Courland* |
| Bishop of Naumburg | lordship `naumburg` | Withego II | Withego I of Ostrau (1335–48) | certain | de.wikipedia *Withego I. von Ostrau* |
| Bishops of Pomesania, Samland | lordships | Berthold; John Clare | Berthold of Riesenburg (1331–46); John I of Clare (1320–44) | certain | de.wikipedia lists of bishops |
| Ermland vacancy | lordship `ermland` | Hermann of Prague "provided in 1338" | provided 4 December 1337 | certain | de.wikipedia *Hermann von Prag* |
| Trent vacancy | lordship `trent` note | "died in 1336 ... provided in 1338" | Henry of Metz d. 9 October 1336; Nicholas of Brno approved 3 July 1338 | certain | it.wikipedia *Enrico di Metz* |
| Volterra | lordship `volterra` | Belforti lordship under Ottaviano Belforti | a commune split between Belforti and Allegretti (town lordship, office head); Ottaviano ruled only 1340–48 | likely | it.wikipedia *Volterra* |
| Caetani, Osilo | lordships `caetani`, `malaspina_sardinia` | unnamed | Nicola Caetani (b. c.1312, lord of Sermoneta and count of Fondi 1336–48); Giovanni Malaspina (d. 1342) | likely | it.wikipedia *Caetani*, *Contea di Fondi*, *Osilo* |
| Lordship heads, names and births | lordships | see the scratchpad list | Lippo II Alidosi; Gentile II da Varano; Ugolino I Trinci; Ranieri II Casali; Tommaso III Sanseverino (b. c.1310); Bertrand III of Baux (b. 1295); births of Mercenario da Monteverde (c.1275), Ermanno Monaldeschi (c.1260), Francesco I Ventimiglia (1280), Guido Orsini (1305), Ricciardo Manfredi (c.1285), Ulrich III of Hradec (c.1299), Peter III of Gruyère (1279) | certain or likely | it., cs., fr.wikipedia articles on each |
| Count of Schaunberg | lordship `schaunberg` | Ulrich (b. c.1305) | Henry V (count 1327–53/57); Ulrich I was his son, born c.1330 | likely | de.wikipedia *Burg Julbach* (family list), *Ulrich I. von Schaunberg* |
| Count of Hohenberg | lordship `hohenberg` | Rudolf | Hugo (d. 1354) with his brother Henry; Rudolf I died 11 January 1336 | likely | de.wikipedia *Stammliste des Hauses Hohenberg* |
| Count of Fürstenberg | lordship `furstenberg` | Henry IV (b. c.1300) | Henry II (b. c.1276, count 1303), who dies 14 December 1337 | certain | de.wikipedia *Heinrich II. (Fürstenberg)* |
| Count of Katzenelnbogen | lordship `katzenelnbogen` | William (b. c.1300) | William II (b. 1315, count 1332–85); William I died 18 November 1331 | certain | de.wikipedia *Wilhelm II. (Katzenelnbogen)* |
| Count of Weimar-Orlamünde | lordship `orlamunde` | Henry of Orlamünde | Frederick I "the Elder" (b. 1304); the Henry line held Orlamünde, not Weimar | likely | de.wikipedia *Stammliste der Askanier* |
| Count of Schwerin | lordship `schwerin_county` | Otto I (Wittenburg from 1328, Schwerin only from 1344) | Henry III (count 1307–44) | certain | de.wikipedia *Heinrich III. (Schwerin)*, *Grafschaft Schwerin* |
| German counts' births and numbers | 22 lordships | approximate births, no regnal numbers | Otto V of Ortenburg (b. 1282); Louis VI of Oettingen (c.1270); Walram II of Zweibrücken (c.1298); John I of Saarbrücken (c.1260); Simon I of Lippe (c.1261); Bernard of Ravensberg (c.1268); Burchard V of Mansfeld (c.1278); Ernest I of Grubenhagen (c.1297); Diethelm V of Toggenburg (killed at Grynau 21 September 1337); Henry XI of Weida (b. 1289); Henry I of Nassau-Siegen; William of Arnsberg (c.1277); John III of Werle (c.1298); the rest confirmed as written | certain or likely | de., en., nl.wikipedia articles on each count |
| Monaco | lordship `monaco` note | "uncertain for 1337" | Charles Grimaldi, holding since 12 September 1331 | likely | en.wikipedia *Charles I, Lord of Monaco* |
| Uncertain marks | lordships | 90 heads marked uncertain | 9: the other 81 were confirmed or corrected and their marks cleared | | the three batches above |

## Findings: checked and confirmed (no change)

- **The emperor and the Wittelsbachs.** Louis IV (b. 1282) rules Upper Bavaria, excommunicated since 1324; Henry XIV
  alone in Lower Bavaria since Otto IV died in 1334; Rudolf II, Rupert I and Rupert II jointly in the Palatinate and the
  Upper Palatinate under the Treaty of Pavia; Louis V in Brandenburg since 1323. Children and births are right.
- **The Luxembourgs.** John (b. 1296) with Beatrice of Bourbon; Wenceslaus born 25 February 1337 is correctly left out;
  Baldwin of Trier; Henry of Jawor still outside the crown on the day (the Wrocław agreement giving him Głogów for his
  Lusatian towns is of 4 January 1337); Görlitz Bohemian since 1329; Głogów royal since 1331.
- **The Habsburgs and Tyrol.** Albert II and Otto jointly, Carinthia and Carniola since 1335, the Peace of Enns
  (9 October 1336) leaving Tyrol to Margaret and John Henry.
- **The Low Countries.** William I of Hainaut (III of Holland) alive on the day (d. 7 June 1337); Guelders still a
  county; Jülich a margraviate since August 1336; Philip III of Namur (d. September 1337); Adolph of La Marck at Liège;
  Jan van Diest at Utrecht.
- **Lorraine, Bar, Savoy, Geneva.** Raoul of Lorraine; Henry IV of Bar (count since late 1336); Aymon of Savoy; all
  counties, not duchies.
- **The Swiss.** Lucerne with the Forest cantons since 1332; Zürich under Brun since June 1336 and outside the league;
  Bern its own polity.
- **Scandinavia and the Baltic.** The interregnum and the two Holstein pawns; Scania and Blekinge Swedish since 1332;
  Magnus ruling both kingdoms; Valdemar V in Schleswig; Danish Estonia; Dietrich of Altenburg and Eberhard of Monheim;
  the archbishop of Riga and the bishops of Dorpat and Ösel; Archbishops Peder Jensen of Lund and Pål Bårdsson of
  Nidaros.
- **Italy.** Robert of Naples; Frederick III of Sicily alive (d. 25 June 1337); Benedict XII at Avignon; Francesco
  Dandolo; Raffaele Doria and Galeotto Spinola as captains in Genoa before Boccanegra; Azzone Visconti with Piacenza
  since 15 December 1336 (Brescia only in October–November 1337); Mastino II at his height; Luigi Gonzaga; Obizzo III
  d'Este with Modena (1336); Bologna a commune before the Pepoli (August 1337); Arezzo still the Tarlati's until
  7 March 1337; the Beccaria in Pavia (Musso Beccaria, d. 1341); Ricciardo Manfredi at Faenza.
- **Wars.** The Scaliger war is correctly Venice and Florence only on the day (Azzone, the Este and the Gonzaga join
  after Mastino's attack on Venice in April 1337); the papal–imperial dispute, the Danish interregnum, the Order against
  Lithuania (John of Bohemia's winter Reise of 1336–37) and the Order–Poland truce after Visegrád are all right.
- **Coordinates.** No capital or large place is more than a few km off.
- **Totals.** Germany 12.6 million (literature 10–14), Italy 11.8 million (10–12.5), Scandinavia 2.15 million (about
  2), Bohemia and Moravia 2.25 million, the Low Countries without Flanders 2.3 million. Densities run from under
  1/km² in Lapland to 60–80/km² in Brabant, Lombardy and Tuscany, which is plausible.

## Findings: open

| What | Where | Now | Why open | Confidence it is wrong |
|---|---|---|---|---|
| Racibórz on the day | places Racibórz, Rybnik, Pszczyna (OPA) | Nicholas II of Opava | Lesek died in 1336; Wikipedia gives Nicholas's grant as 1336 (cs infobox) or 1337 (en, cs lead). If after 1 January, the duchy was a reverted crown fief (BOH) on the day | open |
| Halland | lordship `halland` (DEN) | Ingeborg for her Porse sons | Halland was split at the Ätran and changed hands often; who held each half on the day is not in the sources I reached | open |
| Lower Lusatia | places (BRA) | Brandenburg | pledges to Meissen in these years are not settled | open |
| Belfort | places (AUS) | Habsburg | Joan of Montbéliard, widow of Ulrich III of Ferrette, held it until 1349/50 | likely wrong in detail, acceptable as Ferrette inheritance |
| Lauenburg and Łeba | places (TEU and POW) | split between the Order and Wolgast | the Order's acquisition is dated 1310 by one source and 1341 by others | open |
| Folded small lords | WUR, FLO, PAL and others | e.g. Tübingen (Württemberg only 1342), Balingen (1403), Geislingen, Heidenheim and Blaubeuren (Helfenstein), San Gimignano (Florentine 1353), Volterra (1361), Cortona (1411) | the file folds small counts and communes into a neighbour by policy (NOTES); the place notes say so where it matters | policy, not error |
| Telč | places (hradec) | Lords of Hradec | they acquired Telč only in 1339 | likely wrong, minor |
| Viterbo | lordship `vico` | the prefects of Vico | Viterbo had a Guelf regime until Giovanni di Vico took it in April 1338; noted on the lordship | likely wrong in detail |
| Sciacca | lordship `peralta` | Raymond of Peralta | he went back to Catalonia in 1335 and received Caltabellotta only in 1338 | open |
| Sicily's population | regions `sicily_*` | 1,050k | Bresc and Epstein suggest about 0.8–0.85 million before the plague; the file's Italian total is within range, so the excess may belong elsewhere | likely high |
| Ösel-Wiek | polity `OSL` | Bishop Jacob II (1322–37) | his death date in 1337 is not given anywhere I could reach | open |
| Orsini head | lordship `orsini` | Bertoldo Orsini b. c.1270 | the Bertoldo of that age died in 1319; the senator Bertoldo (c.1295–1353) held no lordship at Bracciano | likely wrong, no replacement found |
| Remaining uncertain heads | lordships `orlamunde_plassenburg`, `guidi`, `orsini`, `fieschi`, `corsican_signori`, `doria_sardinia`, `ruffo_catanzaro`, `celano`, `peralta` | marked uncertain | no source reachable by direct URL names them (for Plassenburg, Otto "the Rich" may still have been alive) | open |

## Neighbours

- **Tags.** The centre's TYR, BRE, MEC and FER collide with the west's Irish TYR, BRE, FER and the south's MEC
  (Mecca); the assembler keeps the centre's (first region by folder name) and renames the others. No neighbour uses
  these tags for the centre's polities. Every fixed centre tag (SAV, NAP, PAP, NOR, TEU, VEN, GEN, AUS, SWE, BOH, SIC,
  LIV) means the same polity in the other files.
- **Places within 5 km.** After the two drops above, one pair remains: Hodonín (BOH, centre) and Holíč (HUN, east) are
  two real towns 4.8 km apart across the Morava. The loader treats places within 5 km in different regions as one and
  will drop the east's Holíč. The coordinates are right; the fix belongs to the loader's threshold or the east file.
- **Bar.** The west has removed its duplicate Bar lordship and places (Bar-le-Duc, Ligny, Gondrecourt,
  Clermont-en-Argonne as FRA); the centre's BAR stands, with the new homage tie to FRA.
- **Wars counted twice.** The east file has its own versions of four centre entries: `poland_bohemia_trencin`
  (centre `bohemia_poland_visegrad`), `poland_order_truce` (`teutonic_vs_poland`), `teutonic_lithuanian_war`
  (`teutonic_vs_lithuania`) and `novgorod_sweden_peace` (`sweden_novgorod`). The game does not read wars yet; the
  assembler should keep one of each.
- **Vaucouleurs's date.** The west's note says Philip VI bought it in 1335; fr.wikipedia dates the union with the
  crown domain to Charles V in 1365. Either way it was not Lorraine's, so the centre copy is gone.

## Counts before and after

| | Before | After |
|---|---|---|
| Polities | 113 | 116 (+CAM, NEU, MBL) |
| Places | 2,000 (665 rural) | 1,998 (663 rural; −Vaucouleurs, −Polangen) |
| Lordships | 188 (98 lay, 59 town, 29 church, 2 order) | 187 (98 lay, 59 town, 28 church, 2 order): −cambrai, −neuchatel, −montbeliard, +chiny, +moravia |
| Regions | 189 | 189 |
| Wars and ties | 25 | 26 (+barrois_mouvant) |
| Lordship heads marked uncertain | 90 | 9 |
| Population | 36,550k (Italy 11,800k) | 36,557k (Italy 11,807k) |
| Validator errors | 0 | 0 |

## What I could not check

- Treccani, the Historisches Lexikon der Schweiz and most non-Wikipedia sites did not load or were not tried; Italian
  and Swiss lordship heads rest on Wikipedia alone.
- Populations of the small towns (about 1,000 of them are guesses by the author) were not checked one by one; only the
  largest 170 were read against the literature.
- The cultures of individual rural anchors and the Jewish minority shares were read for sense but not checked against
  sources.
- Owners of the 700 places with a drop order were read by region but not each verified.
- Wikipedia figures for medieval city sizes vary widely (Leuven 45,000, Siena up to 120,000); I changed only Genoa,
  where the file was far below every estimate.
