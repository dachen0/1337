# Technique: practices, thresholds, diffusion and gradual improvement (1337–c. 1737)

Research notes for the knowledge and technique system (PLAN §5.7, `docs/design/technique.md`). The model has no
tech tree. Each place has a continuous **depth** in each **practice** (founding, ironworking, powder and gunnery,
shipbuilding, navigation, mining, milling and machines, cloth, building and fortification, husbandry, book-keeping
and credit, letters and learning, administration, medicine). Depth grows by doing and moves with people. Named
advances (corned powder, movable type, the angle bastion, double entry, the flintlock) are **thresholds**: they are
recognised when practices are deep enough, and they can be crossed in several places independently.

Figures were checked against the sources listed unless marked **[unverified]** (from memory or a second-hand
summary). **[calc]** marks my own arithmetic. **[fit]** marks a suggested model value with no direct historical
counterpart. "via Wikipedia" means I read a Wikipedia summary of the scholarly work named, not the work itself.
Web search was unavailable for this note, so sources were opened directly by URL. Read in full: Boerner &
Severgnini 2015 (clocks), Hoffman 2011 (military prices) and Munro's textile lecture notes. Literacy and yield
series come from Our World in Data.

## 1. Parameters

| parameter | value | range | unit | source | confidence |
|---|---|---|---|---|---|
| Places printing, 10 / 25–30 / 50 yrs after Mainz (c. 1450) | ~3 / 110 (1480) / 236–270 (1500); Italy 77 (1500), 151 (1600) | – | towns | Febvre & Martin; Braudel; ISTC; Borsa (via Wikipedia); 1460 **[unverified]** | high (1480, 1500) |
| Printed copies to 1500; in the 16th c. | 20 M (28,107 editions); 150–200 M | 8–20 M | copies | Buringh & van Zanden 2009; Wagner (via Wikipedia) | medium |
| Book output growth, medieval and early modern average | ~1 | – | %/yr | Buringh & van Zanden 2009 (abstract) | high |
| Hand-press output c. 1600 | 1,500–3,600 | – | impressions per press per day | Pollak; Wolf (via Wikipedia) | medium |
| Press productivity gain, 1450s to late 1500s | 3–4× | – | – | Pollak (via Wikipedia) | medium |
| Book price fall, 1450–1500 | −2/3 | −50 to −85% | – | **[unverified]**, Buringh & van Zanden as reported second-hand | low |
| Growth effect of an early press | cities with presses by 1500 grew 60% faster, 1500–1600 | – | – | Dittmar 2011 (abstract) | high |
| Public clocks by 1450 (115 yrs after Milan 1336) | 182 of 931 cities, 20% | Spain 3%, England 20%, France 36%, Italy 39%, Switzerland 90% | share of cities over 5,000 | Boerner & Severgnini 2015, Table 1 | high |
| Growth effect of an early clock | +30 | – | pp city growth, 1500–1700 | Boerner & Severgnini 2015 | medium |
| Universities by 1300 / 1350 / 1400 / 1450 / 1500; share of 621 cities with one, 1300 / 1400 / 1500 / 1600 / 1700 | 19 / 29 / 40 / 52 / 75; 4 / 7 / 10 / 13 / 14% | some failed | count; % | List of medieval universities (Wikipedia) [calc]; Boerner & Severgnini 2015, Table A1 | medium-high |
| Literacy, Western Europe, 1475 / 1550 / 1650 / 1750 | 12 / 18 / 25 / 31 | England 5→54; Netherlands 17→85; Spain 3→8; Poland 0→5 | % adults | Buringh & van Zanden 2009 (OWID series) | medium |
| Military total factor productivity growth, mature goods | 0.3–0.8 (French artillery 1463–1785: 0.6–0.7; gunpowder: France 0.3, England 0.8); rest of the economy ≤0.1, English agriculture 0.2–0.3 | 0.1 (French muskets) – 1.6 | %/yr | Hoffman 2011, Tables 1–2 | high |
| Same, in a new technique's early decades | English artillery 1382–1439: 1.4–2.4; Frankfurt handguns 1399–1431: 3.0 | – | %/yr | Hoffman 2011 | high |
| Successful fire per infantryman, 1600 / 1700 / 1750 | 0.2 / 0.67 / 2.0 (10×, 1.5%/yr) | – | shots per minute | Hoffman 2011, Table 3, after Lynn | medium |
| Firearms in infantry | Black Army (1458–90) 1 in 4; Poland 27% (1496) → 83% (1500); Western Europe ~10% c. 1500; 0.4 handguns per infantryman (1620) → 1.0 (1700) | – | share | Arquebus (Wikipedia: Ágoston, Arnold, Chase); Hoffman 2011 after Lynn | medium |
| Arquebus vs pike kit | ~1 ducat vs 3¼ ducats (pike, helmet, breastplate); training weeks vs years for the bow | – | – | Arquebus (Wikipedia) | medium |
| Cast-iron vs bronze cannon | 25–33% of the cost per kg; 1/3–2/3 per equivalent gun | – | – | Hoffman 2011, after Cipolla | high |
| Siege length, walls without guns | Calais 1346–47: 11 months; Rouen 1418–19: ~6 months (starvation) | 1–12 | months | **[unverified]** | medium |
| Siege length, high walls against bombards | Mordano 1494: 2–3 days; Fivizzano: 3 days; Normandy retaken Jun 1449 – Aug 1450 (Rouen Oct, Harfleur Dec, Caen Jun, Cherbourg Aug) | days to 5 weeks **[unverified]** | – | Italian War 1494–98; Battle of Formigny (Wikipedia) | medium |
| Siege length, trace italienne | Siena 1554–55: 15 months; Haarlem 1572–73: 7 months; Ostend 1601–04: 3 years | 2–36 | months | **[unverified]**; Parker's thesis that sieges lengthened is contested (Lynn) | low-medium |
| Bastion cost | Siena bankrupted itself in 1544; Amsterdam 22 bastions for 11 M florins | modern walls 2–5× the cost per km of medieval walls **[unverified]** | – | Bastion fort (Wikipedia) | low |
| Army size as share of population | France 40k (1470s) to 340–380k (1690s); Sweden 45k / 70k / 100k (1630s–1700s); Russia 45k / 92k / 170k | France 0.3% → 1.7–1.9% of ~15 M and ~20 M people [calc] | – | Parker 1976; Lynn (via Wikipedia); 1470s figures **[unverified]** | medium |
| Fulling mill vs foot fulling | 3.3× labour productivity (70% cost saving). Foot fulling: 2 journeymen plus a master, 3–5 days a cloth. Fulling and tentering 5% of pre-finishing cost with mills, 20% by foot | – | – | Munro, lecture 8 | high |
| Broadloom output | 2 weavers make 20–25 broadcloths (24 × 1.75 yd) a year; a weaver kept ~8 carders/combers and ~8 spinners busy | – | – | Munro, lecture 8 | high |
| Spinning wheel vs spindle | ~3× ("perhaps 200-fold" in Munro's notes, which I read as +200%; Wikipedia says >10×) | 2–10× | output per spinner | Munro; Spinning wheel (Wikipedia) | low |
| Central European silver, 1460–1530 | ×5 | 3–5× | output | Nef (via Wikipedia, Liquation) | medium |
| Blast furnace output | 100–300 (16th–17th c.); ~360 (18th c.) | – | t pig iron per furnace per yr | 18th c.: Blast furnace (Wikipedia); 16th–17th c. **[unverified]** | low |
| Weald iron | ~180 furnace or forge sites over 1490–1800; over 9,000 t bar iron a year in the 1590s; a furnace needs woodland within ~5 km (landscape 1/4–1/3 wooded) | – | – | Wealden iron industry (Wikipedia: Hodgkinson; Cleere & Crossley) | medium |
| Ship size | caravel <20 t (early), up to 30 t (Biscay 1307), 50–60 t (15th-c. average); Santa María ~150 t; Portuguese carracks often >1,000 t displacement | – | t | Caravel; Carrack (Wikipedia) | medium |
| Tons per crew member | galley ~1; cog or carrack 5–10; fluyt ~20 | – | t/man | **[unverified]** (Unger; Lucassen & Unger) | low |
| Fluyt vs rival hulls (c. 1600) | ~2× cargo, fewer crew, ~1/2 the building cost; Dutch fleet 568,000 t in 1670, half of Europe's | – | – | Boxer; de Vries; Blanning (via Wikipedia) | medium |
| Shipping productivity growth, 1600–1784 | ~0.45 | 0.3–0.6 | %/yr | North 1968 **[unverified]** | low |
| Compass and charts | winter sailing let Venice send 2 convoys a year where 1 went before | 1.5–2× | ship-voyages per year | Lane 1963 **[unverified]** | low |
| English wheat yield, 1305 / 1355 / 1455 / 1555 / 1655 / 1755 | 0.52 / 0.43 / 0.34 / 0.67 / 0.91 / 1.05 | ≈ 8 → 16 bu/acre [calc] | t/ha (unit presumed) | OWID long-run UK cereal series (likely Broadberry et al. 2015) | medium |
| Drainage mill efficiency | ×3 from Stevin's improvements (patent 1586); Beemster drained 1605–12 by windmills (~7,100 ha **[unverified]**) | – | – | Windpump; Beemster (Wikipedia) | medium |
| Interest on public debt | Italian cities 5–7% c. 1400 vs 10–20% for monarchs; Dutch 6–8% (1600) → 4% (1655) → 2.5–3%; England 8–10% (1690s) → 3% (1750s) | – | %/yr | Homer & Sylla; Epstein 2000 **[unverified]** | low |
| State revenue per head | England and the Dutch Republic 5–10× the Ottoman level by 1700–1780 | – | – | Karaman & Pamuk 2010 (abstract confirms Ottoman lag; multiple **[unverified]**) | low |
| Quarantine | 30 days (Ragusa 1377), 40 days (Venice 1448); effect not measured | – | – | Quarantine (Wikipedia) | high (dates) |
| Variolation vs natural smallpox (Boston 1721) | 6 deaths in 300 (2%) vs ~1,000 in 6,000 (17%) | 1–2% vs 14–30% | case fatality | Variolation (Wikipedia) | medium |
| Spectacles | "more than doubled" the working life of fine craftsmen | – | – | Landes 1998 **[unverified]**; Petrarch needed glasses only at 60 (via Wikipedia) | low |
| Mills in England | 6,082 (Domesday, 1086); 10,000–15,000 c. 1300; fall of 20–40% after 1348 | – | count | Langdon **[unverified]** | low |

## 2. Thresholds and their spread

"First" means the earliest recorded crossing of the threshold. Several crossings within a generation are common.

| technique (threshold) | first crossed; parallel cases; state in 1337 | spread after 10 / 25 / 50 / 100 yrs | routes | what slowed it |
|---|---|---|---|---|
| Guns, then bombards and siege trains | Florence and the Milemete manuscript 1326, Turin 1327, Cividale 1331, Elche 1331 (Nasrid): Italy, England, Iberia and the Islamic world within a few years. **1337: a novelty in a few arsenals** | 10: Italian and English arsenals. 25: Crécy and Calais (1346–47). 50: Mamluks (1360s–70s), Dalmatian bombards, Russia (1382). 100: everywhere; decisive in sieges from the 1420s–50s **[unverified]** | war, hired gunners, towns' arsenals | saltpetre (imported until German towns learned to make it, c. 1400: Hoffman); metal and founding skill |
| Corned powder | c. 1420s **[unverified]** (Wikipedia says "by mid-16th c.") | general by c. 1480–1500 **[unverified]** | gunners | danger of bursting older guns |
| Handgun → arquebus (serpentine 1411, matchlock c. 1475) | Europe 1411; Ottoman by 1425 | 50–90: Black Army 1/4 of infantry; Poland 83% shot (1500); decisive at Cerignola (1503). 130–165: Japan 1543, 3,000 shots at Nagashino 1575 **[unverified]** | war between neighbours; Portuguese traders | weather and misfires; elite cavalry (Mamluks, Persia) |
| Flintlock and socket bayonet | flintlock c. 1610 **[unverified]**; bayonet replaces the pike 1690s–1700s | handguns per infantryman 0.4 (1620) → 1.0 (1700) | war; the French army as model | stocks of matchlocks; cost |
| Full plate | coat of plates by 1337; full harness c. 1400–20 in Milan and southern Germany **[unverified]** | export from Milan and Nuremberg/Augsburg; leg armour dropped c. 1600–50 | trade in harness | cost; guns |
| Pike block | Courtrai 1302, Bannockburn 1314, Laupen 1339 (independent) | Swiss supremacy 1476–1515; Landsknechte from the 1480s; Spain by 1500 | mercenary hire | needs drill and cohesion (town or valley militia) |
| Angle bastion (trace italienne) | Italy c. 1500 (Pisa 1500, Padua 1509 held); Yedikule 1458 a precursor | out of Italy 1530s–40s; Berwick 1558 **[unverified]**; Russia and the Ottomans in the 17th c. | Italian engineers hired abroad | cost (Siena 1544); old walls |
| Caravel; carrack; full-rigged ship | caravel: Iberian fishing craft, 13th c.; carrack: 14th–15th c. (Genoa, Iberia); three masts c. 1400–50 **[unverified]** | Atlantic voyages from the 1430s–40s; Low Countries carrack 1485 | ports, captured and bought ships | yard skill; capital |
| Fluyt; ship of the line | Hoorn, late 16th c. (c. 1595 **[unverified]**); line tactics in the 1650s **[unverified]** | the English copied the fluyt only after capturing Dutch hulls in the 1650s–70s | prizes, Dutch yards | warship-convertible design rules |
| Compass and portolan charts | Carta Pisana c. 1275–1300; Genoa, Venice, Majorca. **Common in the Mediterranean in 1337** | 32 directions from c. 1450; Portugal from the Majorcan school | pilots, chart-makers | a compass may have reached some Mediterranean sailors only in the mid-14th c. (Nicolai via Wikipedia) |
| Movable-type press | Mainz c. 1450; Waldfoghel's "artificial writing" in Avignon 1444–46 and the Haarlem (Coster) claim; Korea 1377/1434 independently (all **[unverified]** except Korea 1434) | see §1. First presses abroad nearly all German-run: Subiaco 1465, Paris 1470, Segovia 1472, Buda 1472, Kraków 1473, Westminster 1476 | Rhine and Alpine trade; German masters; the sack of Mainz (1462) **[unverified]** | Arabic script for Muslims until 1727–29; Muscovy 1553–64 and confined; Denmark held it to Copenhagen |
| Paper mill | Xàtiva 1282 (Burns); Italy late 13th c. (Fabriano claims unproven). **1337: Iberia and Italy only** | Nuremberg 1390; Basel 1453; Silesia/Kraków 1490–91; Hertford c. 1495 (failed); Dartford 1588; Dordrecht 1586; Moscow before 1576 | rivers, rag supply, Italian then German masters | imported paper was cheap; Germany ~50 mills by 1500, ~190 by the late 1500s; England ~100 by 1690 |
| Public mechanical clock; pendulum | Dunstable 1283 (proposed), Milan 1336; Paris 1362. **1337: a handful** | 1350: a few (northern Italy, England, Rhineland). 1350–70: France, Netherlands. 1370–1450 boom; 20% of cities by 1450. Pendulum: Huygens 1656 | few experts, distance from first adopters, universities, rivers (coast negative) | scarce clockmakers; prestige, not commerce, drove adoption before 1450 (Dohrn-van Rossum) |
| Blast furnace | Lapphyttan (Sweden), Märkische Sauerland and Durstel, 12th–13th c. (several places). **1337: scattered and small** | Namur 15th c. → France mid-15th c. → Weald 1490 → many after 1530–40 → outside the Weald 1550s → Russia (Tula) 1637 | iron-working districts; migrant workers from Bray | charcoal; demand (cannon drove France) |
| Water fulling mill | Italy late 10th c.; Normandy c. 1086. **1337: dominant in England, resisted in Flemish luxury cloth** | Low Countries' cheaper cloth took it up again in the 16th c. | millwrights | guilds: harms fine cloth (Munro) |
| Spinning wheel; broadloom | wheel c. 1280 with carding; broadloom late 13th c. **Both present in 1337** | flyer (Saxony wheel) later 15th c.; treadle 1533 | domestic, rural | weft only (weak yarn); distaff kept in France until the mid-18th c. |
| Drainage windmill | Holland, early 15th c. **[unverified]** | lake-draining boom 1590–1640 (Beemster 1612) | Dutch engineers (Leeghwater, Vermuyden in England 1620s–50s **[unverified]**) | capital; risk of dike breach (the Beemster refilled in 1610) |
| Convertible husbandry; clover and turnips | Flanders 14th–15th c. **[unverified]**; England 16th c. onwards | Norfolk four-course 18th c. | landlords, printed manuals | soils; common fields |
| Saiger (liquation) and mine pumps | Nuremberg 1453 | 5 plants, then Germany, Poland and the Italian Alps within ~15 years; England (Mines Royal, Keswick) 1568 with German miners **[unverified]**; Japan 1591 | Nuremberg capital, German miners | lead supply; flooded mines (pumps) |
| Double entry | Farolfi ledger 1299–1300; Genoa 1340 **[unverified]**. **1337: Tuscany and Genoa** | Venice 14th c.; Lyon and Antwerp fairs 15th c.; Pacioli printed 1494; northern Europe 16th–18th c. | merchant apprenticeship, Italian branches, print | small firms had no need |
| Bill of exchange | Italian firms, late 13th c. **Common among Italians in 1337** | Bruges, London, Avignon, Geneva and Lyon fairs (15th c.); endorsement at Antwerp c. 1600 **[unverified]** | branches of Italian houses | church usury rules; trust |
| Public debt; public banks | Venice 1262, Florence's monte 1345 **[unverified]**; banks: Barcelona 1401, Genoa 1407, Venice 1587, Amsterdam 1609, Hamburg 1619, Sweden 1668, England 1694 **[unverified]** | spread mostly within city republics until the 1600s | republics and court councillors | monarchs' default risk |
| Joint-stock company | Muscovy Company 1555; East India Company 1600; VOC 1602 **[unverified]** | Danish 1616, French 1664 | court charters | — |
| University | 19 by 1300 (Bologna, Paris, Oxford…) | 29 by 1350; 40 by 1400; 75 by 1500 (Prague 1348, Kraków 1364, Vienna 1365, Uppsala 1477) | princely foundations, schisms | papal licence; cost |
| Quarantine and health boards | Reggio 1374, Ragusa 1377 (30 days) | Venice lazaretto 1403/1423, 40 days 1448; Genoa 1467; Marseille 1476/1526; England 1710; Ottomans 1838 | Mediterranean ports | trade losses |
| Spectacles | Pisa c. 1286–90. **Common in Italy in 1337** (Venetian guild rules 1301; spectacle-makers' guild 1320) | north of the Alps by 1403; Strasbourg shop 1466; concave lenses mid-15th c. | glass trade | — |
| Newcomen engine | Tipton 1712 | over 100 engines by Newcomen's death (1729 **[unverified]**); Passy 1726; Hungary, Sweden, Belgium and Spain in small numbers | Savery patent holders (to 1733) | needs cheap coal |
| Variolation | Constantinople practice; London and Boston 1721 | France after 1752; Russia 1768–69 | courts, physicians | fear; it can spread smallpox |

## 3. Gradual improvement and the gap between import and local manufacture

- **Learning by doing is measurable.** Frankfurt handguns (1399–1431) fell in cost at 3.0% a year and English
  artillery (1382–1439) at 1.4–2.4%. Mature military goods fell at 0.3–0.8% a year for three centuries, against
  about 0.1% elsewhere (Hoffman 2011). Price series start after the fastest early learning, so these are lower
  bounds.
- **Use long precedes manufacture.** England had guns at Crécy (1346) but cast its first iron gun only in 1543. The
  Weald's furnace came from Namur by way of Bray. Muscovy had guns by 1382, an Italian-founded cannon yard in 1475
  and a native master (Chokhov, 1586) a century later **[unverified]**. The Ottomans hired Orban in 1452 after
  Constantinople could not pay him. Cyrillic books came from Kraków (1491) and Venice for 60 years before Moscow
  printed **[unverified]**. England bought paper for about 250 years before a mill lasted (1588). Typical lag [calc,
  from these cases]: **50–200 years** to native manufacture, **10–30** once masters are hired.
- **People carry know-how.** German printers abroad, German miners in England, Edward III's Flemish weavers
  (1331–37) and Lyon's silk privileges (1536) are examples **[unverified]**. Persia fielded 12,000 arquebusiers
  within ten years of its 1514 defeat.
- **Within a place adoption is fast; across places it is slow.** Poland's army went from 27% to 83% shot in four
  years. Print took 30 years to reach ~110 towns, and clocks took 115 years to reach 20% of cities.

## 4. Labour scarcity, guilds, rulers, loss

- **Black Death and labour saving.** Herlihy argued that dear labour after 1348 pushed labour-saving technique
  (print, guns, smaller crews), and Allen ties invention to high wages and cheap energy, mainly in the 18th c.
  **[unverified]**. For: fulling mills dominated English cloth by the 14th c. (Munro), and print came in a
  high-wage century. Against: most labour-saving techniques predate 1348 (fulling mill, wheel, clock, guns,
  spectacles, double entry). English wheat yields fell from 0.52 (1305) to 0.34 t/ha (1455), so scarce labour
  lowered intensity rather than mechanising farming. Flemish drapers refused mills on quality grounds whatever
  wages did. Verdict: a moderate push (×1.2–1.5 [fit]), not a trigger.
- **Guilds.** Low Countries luxury drapery refused fulling mills, the gig mill was "strenuously resisted even in
  England", and wheel-spun yarn was barred from warps (Munro). The ribbon loom was banned at Leiden (1623) and in
  the Empire (1685, 1719) **[unverified, via Marx citing Lancellotti]**. Scribes and ulama opposed Ottoman print
  (Faroqhi via Wikipedia). Against this, Epstein (1998) holds that guilds existed to pass on skills through
  apprenticeship and journeymen's travel, and that they led innovation while rural putting-out copied. De la
  Croix, Doepke & Mokyr (2018) argue that apprenticeship outside the family spread know-how faster than clans did
  **[unverified]**.
- **Rulers.** Mehmed II paid Orban, who cast his great gun in three months; 60 oxen dragged it. Henry VIII hired
  French and Italian founders, and the Mines Royal (1568) brought in Augsburg's Höchstetter **[unverified]**. The
  Ottomans kept Arabic-script print from Muslims until the 18th c. because it threatened the religious legitimacy
  that rulers relied on (Coşgel, Miceli & Rubin 2012). Murano (1291) confined glassmakers on pain of death, yet the
  monopoly failed by the late 16th c. as monarchs lured workers away.
- **Loss.** Central European mines flooded and slumped c. 1350–1450 until pumps and the saiger process revived
  them, and mills decayed after 1348 (Langdon) **[unverified]**. Sacks and expulsions moved skills as well as
  destroying them: Lucca's silk workers after 1314, Mainz's printers after 1462, Antwerp's workers to Holland after
  1585, Moriscos 1609, Huguenots 1685 **[unverified]**. Literacy fell from 25% to 13% in Belgium (1650–1750) and
  from 17% to 12% in the Netherlands (1475–1550) (OWID). Depth can halve in a generation.

## 5. Implications for the model

- **Depth growth by doing.** Use a progress ratio of **0.80–0.85 per doubling of cumulative practice**. The cost fall
  per year is 1 − PR^(1/T), where T is the doubling time in years [calc]. PR 0.8 with T = 7 gives 3%/yr, Hoffman's
  Frankfurt case. PR 0.85 with T = 15 gives 1.1%/yr. PR 0.9 with T = 25 gives 0.4%/yr. So young practices improve
  at 1.5–3%/yr while busy, mature ones at 0.3–0.8%, and idle ones at about 0.1%. War is the busiest teacher
  (military productivity growth 3–8× the civil rate [calc]).
- **Catch-up versus the frontier.** Frontier thresholds take **50–100 years** from first trials: serpentine 1411 to
  matchlock 1475, flintlock c. 1610 to standard issue 1700, bastion precursors 1458 to the full system c. 1530.
  With contact and hired masters, catching up takes **5–30 years**: Persia after 1514, Poland 1496–1500, Japan
  1543–75, Venice as a print capital within ~15 years of 1469 **[unverified]**. Suggested catch-up multiplier
  **4×** (range 3–10),
  scaled by the gap to the neighbour.
- **Channel weights (relative transmission per contact-year) [fit].** Enemies in war ×3–5 for arms (Persia, Poland,
  the Ottomans). Hired masters ×3 for founding, printing, mining and glass. Same court or realm ×2 for
  administration and credit. Sea routes ×1.5 for ships, navigation and credit, but coastal position predicted clock
  adoption negatively (Boerner & Severgnini). Overland neighbours ×1. Shared language ×2 for letters, once print
  exists.
- **Place S-curves.** Within a place, 10%→90% adoption takes **10–30 years** once masters arrive. Across places, use
  per-technique classes. Cheap and portable (print, spectacles, the bill of exchange): 10%→50% of eligible towns in
  30–50 years. Capital-heavy (clock, blast furnace, fulling, drainage): 100–150 years. Institutional (universities,
  public banks, quarantine): 150–300 years, mostly copied by type of polity.
- **Invention predictors.** City size, a university and a river (Boerner & Severgnini), deep prerequisite crafts
  (goldsmithing, presses and paper for type; astronomical instruments for clocks), steady war spending (Hoffman's
  tournament), and a scarce factor (labour after plagues; silver before 1460). Independent crossings should be
  allowed within about 30 years where prerequisites are deep in several places (guns, blast furnace, quarantine,
  pikes).
- **Imports first.** Buying the product (guns, books, paper, ships, clocks) should come decades before local depth.
  Use buying as a weak teacher (×0.2 of doing [fit]) and hired masters as a strong one.
- **Loss.** Use a depth half-life of **30–60 years** when a practice is not exercised [fit]. Depth drops at once with
  practitioner deaths in plague (30–50% of masters) and with expulsions, in which case depth moves to the
  destination. Practices most at risk: mining (flooding), printing under bans, glass and silk secrets, fine cloth,
  quarantine (lapses).

## Sources

Read:
- L. Boerner & B. Severgnini, "Time for Growth", LSE Economic History WP 222/2015:
  https://www.lse.ac.uk/Economic-History/Assets/Documents/WorkingPapers/Economic-History/2015/WP222.pdf
- P. T. Hoffman, "Prices, the military revolution, and western Europe's comparative advantage in violence",
  *EHR* 64 S1 (2011): https://www.hss.caltech.edu/documents/4541/Hoffman-Prices-the-Military-Revo.pdf
- J. Munro, ECO 301 lecture 8, textiles: https://www.economics.utoronto.ca/munro5/08clothm.pdf
- Abstracts (IDEAS): Dittmar, *QJE* 2011 https://ideas.repec.org/a/oup/qjecon/v126y2011i3p1133-1172.html ;
  Buringh & van Zanden, *JEH* 2009 https://ideas.repec.org/a/cup/jechis/v69y2009i02p409-445_00.html ;
  Epstein, *JEH* 1998 https://ideas.repec.org/a/cup/jechis/v58y1998i03p684-713_02.html ;
  Coşgel, Miceli & Rubin, *JCE* 2012 https://ideas.repec.org/a/eee/jcecon/v40y2012i3p357-371.html ;
  Karaman & Pamuk, *JEH* 2010 https://ideas.repec.org/a/cup/jechis/v70y2010i03p593-629_00.html
- Our World in Data: https://ourworldindata.org/grapher/cross-country-literacy-rates.csv (literacy, Buringh & van
  Zanden); https://ourworldindata.org/grapher/cereal-yields-uk.csv (UK yields)
- Wikipedia (summaries of cited scholarship), at https://en.wikipedia.org/wiki/ followed by:
  Global_spread_of_the_printing_press, Printing_press, Turret_clock, Bastion_fort, Military_revolution, Cannon,
  Arquebus, Blast_furnace, Wealden_iron_industry, Fulling, Spinning_wheel, Glasses, Carrack, Caravel, Fluyt,
  Paper_mill, Liquation, Quarantine, Windpump, Beemster, Convertible_husbandry, Double-entry_bookkeeping,
  Murano_glass, Orbán_(ironmaster), Italian_War_of_1494–1498, Battle_of_Formigny, List_of_medieval_universities,
  Portolan_chart, Newcomen_atmospheric_engine, Variolation

Not opened, cited from memory or second-hand **[unverified]**: Herlihy 1997; Allen 2003, 2009; Epstein 2000 and
2004; de la Croix, Doepke & Mokyr 2018 (*QJE*); Rubin 2017; Cipolla 1965, 1967; Dohrn-van Rossum 1996 (via
Boerner & Severgnini); DeVries & Smith 2012; Rogers 1995; Parker 1976, 1988; Lynn 1997; Unger 1980; Lucassen &
Unger 2011; Lane 1963; North 1968; Menard 1991; Langdon 1986, 2004; White 1962 with Sawyer & Hilton 1963; Mokyr
1990; Landes 1998; Homer & Sylla; Hall 1997.
