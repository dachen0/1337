# Titles across realms, unions and composite monarchies, 1300–1750: rates and mechanisms

For `docs/design/titles.md` (PLAN.md §5.9). Web search was unavailable; pages were fetched by direct URL (mostly
Wikipedia), the rest is from my knowledge. **[unverified]**: not checked in a page I opened. **[calc]**: my own
tabulation. The union table (§2) is my compilation: dates checked against
https://en.wikipedia.org/wiki/Personal_union where it gives them; the coding of formation and ending is my judgement.

## Parameters

| parameter | suggested value | plausible range | unit | source | conf. |
|---|---|---|---|---|---|
| `union_formation_rate` | 1.4 | 0.7–1.6 | new unions of crowns or great principalities per decade, Latin Europe | 60 unions 1300–1740 (§2) [calc] | medium-low |
| `union_formed_by` | marriage or a woman's line 0.35; conquest, treaty, purchase or grant 0.28; election 0.23; male-line inheritance 0.13 | ±0.1 each | share | §2 [calc] | medium-low |
| `union_broken_in_first_reign` | 0.40 | 0.3–0.5 | share | 23 of 57 [calc] | medium |
| `union_life` | median 31 among ended; 28% ≤10 years, 26% >100 | bimodal | years | 47 ended by 1750 [calc] | medium |
| `union_end` | different heirs at a death 0.32; division by will or treaty 0.17; war 0.17; integration 0.17; revolt 0.09; other 0.09 | ±0.08 each | share of ended unions | §2 [calc] | medium-low |
| `absent_realm_rising_rate` | 1.5 | 0.4–4 | general risings per century in a realm whose ruler lives elsewhere | 23 in about 1,570 realm-years (§4) [calc][unverified count] | low |
| `rising_secession_success` | 0.17 | 0.1–0.3 | share of those risings ending in lasting separation | 4 of 23 [calc] | low |
| `crushed_rising_curtails_liberties` | 0.5 | 0.3–0.7 | share followed within 10 years by loss of the realm's privileges | 7 of 14 (§8) [calc][unverified] | low |
| `homage_renewal_interval` | 10 | 5–20 | years between homages for Aquitaine | 7 homages 1259–1329 [calc] | medium |
| `homage_disputed_share` | 0.5 | 0.3–0.6 | share of renewals late or contested in form | 4 of 7 [calc][unverified] | low |
| `confiscation_interval_hostile` | 19 | 10–30 | years between confiscations of a fief held by a rival king | Aquitaine 1294, 1324, 1337, 1369 [calc] | medium |
| `homage_term` | 365 | 40–730 | days to do homage after a change of lord or vassal | custom [unverified] | low |
| `partition_interval` | 50 | 30–80 | years between partitions in a house with partible custom | §6 [calc][unverified] | low |
| `partitioned_line_reunion` | 50–110 | 20–200 | years until a partitioned line died out and its land returned | §6 [calc] | low |
| `lieutenant_tenure` | 3 | 1.3–6 | years | `rule_and_information.md` §A8 | medium |
| `ruler_visits_to_absent_realm` | 0–2 | 0–3 | visits per reign | James VI/I 1 in 22 years; Philip II none to Portugal after 1583 | medium |
| `foreign_heir_on_conditions` | 0.85 | 0.7–1.0 | share of accessions by an heir ruling elsewhere, in realms with estates, made on written conditions | 12 of 14 (§7) [calc][unverified] | low |
| `cross_realm_fiefs_1337` | ≥8 | – | crowns holding land of another crown, the Empire or the pope | §5 [calc] | medium |

## 1. Framing

- **Elliott**, "A Europe of composite monarchies", *Past & Present* 137 (1992), 48–71
  (https://doi.org/10.1093/past/137.1.48; not opened), after the jurist Solórzano Pereira, distinguishes two unions.
  In an **accessory** union the new land takes the old one's laws (the Indies into Castile, Wales into England). In
  a union **aeque principaliter** each part keeps its laws and is ruled "as if the king who holds them all together
  were king only of each one of them" (wording **[unverified]**). The second kind was cheap and durable because it
  guaranteed local elites (https://en.wikipedia.org/wiki/Composite_monarchy).
- **Koenigsberger** coined "composite state" (1975), separating states joined across sea (Spain) from contiguous ones
  (Poland–Lithuania) (same page). His 1978 article (*Theory and Society* 5:191–217) uses Fortescue's terms:
  **dominium regale** (the king makes law and taxes alone) and **dominium politicum et regale** (he needs consent). A
  composite ruler was regale at best in his core realm and politicum et regale elsewhere, and the great revolts were
  in composite states (from memory **[unverified]**).
- For the game: the unit of inheritance is the title, not the state.

## 2. Unions formed 1300–1740

The table covers kingdoms and principalities with their own estates or law that came to share a head. Unions formed
before 1300 are left out: Aragon–Catalonia, Aragon–Valencia, Hungary–Croatia, England–Aquitaine, Naples–Provence and
France–Navarre (1284–1328). In the "formed" column, M is marriage or a woman's line, E election, I male-line
inheritance and C conquest, treaty, purchase or grant. The "1st?" column says whether the union survived its first
shared ruler; "joined" means still joined in 1750.

| union | years | formed | ended | 1st? |
|---|---|---|---|---|
| Bohemia–Poland | 1300–06 | E | line extinct | no |
| Bohemia–Luxembourg | 1313–53 | M | division | yes |
| Sweden–Norway | 1319–55 | M+E | division | no |
| Aragon–Sardinia | 1324–1714 | C | war | yes |
| Aragon–Majorca | 1344–1715 | C (forfeiture) | integration | yes |
| Bavaria–Holland | 1345–53 | M | partition | no |
| France–Dauphiné | 1349–c.1457 | C (sale) | integration [unverified] | yes |
| Poland–Hungary | 1370–82 | M | different heirs | no |
| Bohemia–Brandenburg | 1373–78 | C | division | no |
| Denmark–Norway | 1380– | M | joined | yes |
| Hungary–Naples | 1385–86 | C | murdered | no |
| Poland–Lithuania | 1386–1401 | M | division | no |
| Kalmar (Sweden) | 1389–1523 | C+E | revolt | yes |
| Aragon–Sicily | 1409–1713 | I | war | yes |
| Hungary–Bohemia | 1419–39 | I | different elections | yes |
| England–France | 1422–53 | C | war | no |
| Poland–Hungary | 1440–44 | E | killed | no |
| Aragon–Naples | 1442–58 | C | division | no |
| Poland–Lithuania | 1447–92 | E | different elections | yes |
| Sweden–Norway | 1449–50 | E | treaty | no |
| Austria–Hungary–Bohemia | 1453–57 | I | different elections | no |
| Aragon–Navarre | 1458–79 | M | different heirs | no |
| Denmark–Schleswig–Holstein | 1460– | E | joined | yes |
| Castile–Aragon | 1479–1504 | M | different heirs | no |
| France–Provence | 1481–87 | C (bequest) | integration | – |
| Burgundy–Flanders | 1384–1477 | M | different laws | yes |
| Lorraine–Bar | 1483–1737 | M | treaty | yes |
| Hungary–Bohemia | 1490–1526 | E | merged (Habsburg) | yes |
| France–Brittany | 1491–1532 | M | integration | yes |
| France–Milan | 1499–1525 | C | war | yes |
| Poland–Lithuania | 1501–69 | E | integration | yes |
| Spain–Naples | 1504–1714 | C | war | yes |
| Spain (Castile–Aragon) | 1516–1716 | M | integration | yes |
| Spain–Netherlands | 1516–1714 | M | war | yes |
| Spain–Austria | 1519–21 | I | division | no |
| Spain–Empire | 1519–56 | E | division | no |
| Jülich–Cleves–Berg | 1521–1609 | M | rival heirs | yes |
| Austria–Bohemia–Hungary | 1526– | E | joined | yes |
| Mantua–Montferrat | 1536–1708 | M | forfeiture | yes |
| Spain–Milan | 1540–1714 | C | war | yes |
| England–Spain | 1554–58 | M | no child | no |
| France–Scotland | 1559–60 | M | death | no |
| France–Poland | 1574–75 | E | throne vacated | no |
| Spain–Portugal | 1580–1640 | I+C | revolt | yes |
| France–Navarre | 1589–1620 | I | integration | yes |
| Poland–Sweden | 1592–99 | I+E | deposed | no |
| England–Scotland | 1603–1707 | M | integration | yes |
| Brandenburg–Cleves | 1614– | M | joined | yes |
| Brandenburg–Prussia | 1618– | M | joined | yes |
| Sweden–Pomerania | 1648– | C | joined | yes |
| Sweden–Zweibrücken | 1681–1718 | I | different laws | yes |
| England–Dutch Republic | 1689–1702 | E | death | no |
| Saxony–Poland | 1697–1763 | E | (gap 1706–09) | yes |
| Prussia–Neuchâtel | 1707– | E | joined | yes |
| Savoy–Sicily/Sardinia | 1713– | C | joined | yes |
| Hanover–Britain | 1714–1837 | M | different laws | yes |
| Austria–Naples | 1714–35 | C | war | no |
| Austria–Netherlands, –Milan | 1714– | C | joined | – |
| Sweden–Hesse-Kassel | 1730–51 | M | different heirs | no |

[calc]: 60 unions in 440 years, 1.4 a decade (14, 16, 16, 7 per century, then 7 in 1700–40, mostly the treaty
transfers of 1713–14); `diplomacy_and_war.md` §5 found about 15 in 1337–1500. Marriage is the engine. The life is
bimodal: 40% broke within the first shared reign; of the 47 that ended, 28% lasted 10 years or less and 26% more than
100 (median 31). Survivors of the first succession ended by integration (7) or war (6) more than by revolt (2). Most
"different heirs" endings were a difference of law or a separate choice by estates: Navarre 1328 (women admitted),
Poland 1382, the separate elections of 1439 and 1457, Burgundy 1477 (male-only apanage), Zweibrücken 1718 and Hanover
1837 (Salic).

## 3. What was shared and what was not

Shared: the ruler, his court, foreign policy. Separate: treasury, assembly, law, church, offices and usually the
army. Customs and coin were shared only after formal integration.

- **Crown of Aragon:** each realm its own Corts, law and Generalitat; joint Corts at Monzón; a viceroy per realm
  after 1479 (https://en.wikipedia.org/wiki/Crown_of_Aragon). The king opened the Corts in person **[unverified]**.
- **Kalmar:** one monarch; each kingdom its law and council (https://en.wikipedia.org/wiki/Kalmar_Union).
- **Portugal (Tomar 1581):** own law, currency and government; offices reserved to Portuguese; a viceroy in Lisbon
  and a Council of Portugal in Madrid (1582). The pledges were "on the whole respected", but Castilians in posts were
  resented (https://en.wikipedia.org/wiki/Iberian_Union).
- **Poland–Lithuania after Lublin:** shared monarch, Sejm, foreign policy and złoty; separate army, treasury, laws
  and administration (https://en.wikipedia.org/wiki/Union_of_Lublin).
- **England–Scotland 1603–1707:** separate parliaments, churches and law; talks of 1604 failed on trade and
  naturalisation (https://en.wikipedia.org/wiki/Union_of_the_Crowns).
- **Hanover–Britain:** only the monarch shared; Hanover's own treasury and council
  (https://en.wikipedia.org/wiki/Personal_union_of_Great_Britain_and_Hanover). The Act of Settlement (1701) barred
  war for "dominions … which do not belong to the Crown of England" without Parliament, the foreign-born from office,
  and the king from leaving the realm (repealed 1716) (https://en.wikipedia.org/wiki/Act_of_Settlement_1701).

## 4. Absent rulers and what absence cost

**Means.** Lieutenants: Alfonso V ruled from Naples while his wife Maria and brother John governed Iberia
(https://en.wikipedia.org/wiki/Alfonso_V_of_Aragon); he did not return after 1432 **[unverified]**. Councils per realm
at court: Spain's territorial councils (Aragon, Italy 1556, Portugal 1582, Flanders, Indies 1524) beside State, War
and Finance (https://en.wikipedia.org/wiki/Polysynodial_System). Letters: James VI promised in 1603 to return every
three years and came once, in 1617 (Union of the Crowns page). Tenures: `rule_and_information.md` §A8.

**Risings and their stated grievances.**
- **Sweden 1434:** the union's wars with the Hanse and Holstein stopped iron exports while taxes went on; government
  centralised in Denmark; a lawless bailiff unpunished (https://en.wikipedia.org/wiki/Engelbrekt_rebellion). Own king
  or regent 1448–57 and 1464–1520, for good from 1523 (Kalmar page).
- **Sweden 1594–99:** a Catholic king living in Poland, Catholic-leaning governors, the Riksdag forbidden to meet
  without him; deposed in 1599 (https://en.wikipedia.org/wiki/Sigismund_III_Vasa).
- **Catalonia 1640:** the Union of Arms (1626), Corts of 1626 and 1632 broken off without a grant, soldiers quartered
  on peasants; Corpus de Sang 7 June 1640; Louis XIII count of Barcelona 1641–52
  (https://en.wikipedia.org/wiki/Reapers%27_War).
- **Portugal 1640:** taxes on merchants, Castilians in posts, colonies left to the Dutch; revolt 1 December 1640,
  recognised 1668 (https://en.wikipedia.org/wiki/Portuguese_Restoration_War).
- **Bohemia 1618:** the Letter of Majesty threatened; the absent king's Catholic regents thrown from the window on
  23 May; after White Mountain the elective crown abolished (https://en.wikipedia.org/wiki/Bohemian_Revolt).
- **Scotland 1637–38:** canons and a Prayer Book imposed from London; the Covenant (February 1638); victory at Ripon
  (https://en.wikipedia.org/wiki/Bishops%27_Wars).

**Rate [calc][unverified count].** 23 risings in about 1,570 realm-years, about 1.5 a century, ranging from one in 25
years (Sweden) to one in 150 (Sicily):

| realm | years | risings |
|---|---|---|
| Sweden | 1397–1523 | 5 |
| Portugal | 1580–1640 | 2 |
| Catalonia | 1479–1714 | 2 |
| Aragon | 1479–1707 | 2 |
| Scotland | 1603–1707 | 1 |
| Bohemia | 1526–1618 | 2 |
| Royal Hungary | 1526–1711 | 5 |
| Netherlands | 1555–81 | 1 |
| Naples | 1504–1714 | 1 |
| Sicily | 1409–1713 | 2 |

Four ended in lasting separation (Sweden, Portugal, the northern Netherlands; Catalonia only 1641–52). The grievances
repeat: the ruler's other wars (trade cut, men and money demanded), outsiders in office, assemblies bypassed, religion
imposed, soldiers quartered. Absence alone was not enough: Scotland stayed quiet for 34 years.

## 5. Homage between kings

**Liege homage** bound a man with several lords to serve one against all others. For Aquitaine it meant answering
summonses, accepting appeals from the duchy's courts to the Parlement of Paris, and not aiding the king's enemies.
- **1259.** By the Treaty of Paris Henry III kept Aquitaine as Louis IX's liege man and "peer of France", subject to
  the Parlement's appeals, with the promises renewed about every ten years
  (https://en.wikipedia.org/wiki/Treaty_of_Paris_(1259)).
- **1294.** The Parlement indicted Edward I in January. A secret deal for a 40-day token surrender of the strongholds
  was broken, and forfeiture was declared on 19 May. Edward renounced his homage on 24 June and war followed. The
  duchy was restored on homage on 20 May 1303 (https://en.wikipedia.org/wiki/Gascon_War).
- **1323–24.** The Parlement backed a royal bastide at Saint-Sardos, which a Gascon lord burnt. The seneschal failed
  to appear, and the duchy was declared forfeit in 1324. It ended in a truce and homage by the king's son in 1325
  (https://en.wikipedia.org/wiki/War_of_Saint-Sardos).
- **1329–31.** Edward III did homage at Amiens on 6 June 1329, worded so as "to cause more disputes"
  (https://en.wikipedia.org/wiki/Philip_VI_of_France). It was simple homage, and letters of 30 March 1331 conceded it
  was liege **[unverified]**.
- **1337.** On 24 May 1337 Philip VI declared Aquitaine (with Ponthieu) forfeit "for disobedience", citing Edward's
  shelter of Robert of Artois (Philip VI page). The Flemish towns acknowledged Edward as king of France, so they could
  fight Philip without breaking their oaths
  (https://en.wikipedia.org/wiki/Hundred_Years%27_War_(1337%E2%80%931360)).
- **1360.** At Brétigny the lands were to be held "free and clear, without doing homage", and Edward renounced the
  crown (https://en.wikipedia.org/wiki/Treaty_of_Br%C3%A9tigny). The renunciations were never exchanged
  **[unverified]**.
- **1368–69.** The Black Prince's taxes drove Gascons to "the King of France as their feudal overlord". He refused the
  summons to Paris, and war resumed in 1369
  (https://en.wikipedia.org/wiki/Hundred_Years%27_War_(1369%E2%80%931389)). The appellants were Armagnac and Albret
  **[unverified]**.

**Rates [calc].** Seven homages in 1259–1329 (1259, 1273, 1286, 1308, 1320, 1325, 1329) make about one per decade.
Four were late or contested: 1273 with reservations, 1320 four years late, 1324 not done, 1329 late and disputed
**[unverified details]**. There were four confiscations in 75 years, each followed by war within weeks.

The overlord's tools: summons, appeal, confiscation. The vassal's: delay, dispute of the form, renunciation, and a
claim to the overlord's own crown.

**1 January 1337 [calc]:** at least eight crowns held land of another crown, the Empire or the pope. England
(Aquitaine, Ponthieu of France); Navarre (the queen's husband Philip held Évreux of France, and the couple Angoulême,
Mortain and Longueville, taken for Champagne in 1328: https://en.wikipedia.org/wiki/Joan_II_of_Navarre); Naples
(Provence of the Empire, Naples of the pope); Bohemia (Luxembourg, both imperial); Majorca (of Aragon, with
Montpellier of France); Aragon (Sardinia of the pope); Edward Balliol (Scotland of Edward III); Masovia (of Bohemia).

**Later:** the dukes of Burgundy held of France and the Empire; Philip the Good was personally exempted from homage
(Arras 1435), and France gave up sovereignty over Flanders and Artois (Cambrai 1529)
(https://en.wikipedia.org/wiki/Burgundian_State). At Ribe (1460) the estates of Schleswig (a Danish fief) and
Holstein (imperial) elected Christian I of Denmark, who became his own vassal, on condition the lands stay "ungedelt"
and with a right of revolt (https://en.wikipedia.org/wiki/Treaty_of_Ribe). Prussia was a Polish fief of the elector of
Brandenburg 1618–57 (https://en.wikipedia.org/wiki/Brandenburg-Prussia).

**The Empire** used the same relation with weak routine duties and a strong last resort. The Golden Bull (1356) made
electorates indivisible and the election a majority of seven, one of them the king of Bohemia
(https://en.wikipedia.org/wiki/Golden_Bull_of_1356). Princes were sovereign in fact, but the emperor confiscated when
he had the force (the Palatinate 1621; Mantua 1708 **[unverified]**), and escheated fiefs returned to the liege
(Burgundy's duchy 1477, Milan 1535 **[unverified]**).

## 6. Inheritance by title, and partition

**One death, two laws, two heirs.** France excluded women (1316–17; the Estates-General on 2 February 1317) and claims
through women (1328). Navarre admitted women, and in May 1328 its assembly declared the crown Joan's "by right of
succession and inheritance" (Joan II page). The same happened when Hanover (1837) and Zweibrücken (1718) were Salic
and their partner crowns were not. Alfonso V left conquered Naples to his bastard Ferrante (1458).

**Partible inheritance** in German houses: Wettin divided 1382, 1445 and at Leipzig 1485 ("I cut, you choose"), and
the Ernestines split again after losing the electorate in 1547 (https://en.wikipedia.org/wiki/Treaty_of_Leipzig).
Bavaria divided 1255 and into four in 1392, reunited 1503–06 with primogeniture by decree in 1506
(https://en.wikipedia.org/wiki/Duchy_of_Bavaria; 1349 and 1353 **[unverified]**). Habsburg lines split at Neuberg
(1379), reunited 1490 (https://en.wikipedia.org/wiki/Treaty_of_Neuberg). Hesse split among four sons in 1567;
Rheinfels (1583) and Marburg (1604) died out and their lands returned to the others
(https://en.wikipedia.org/wiki/Landgraviate_of_Hesse). [calc][unverified] A partible house divided about every 50
years, roughly every second succession; a line died out within 50–110 years, so the number of lines stayed bounded.
Primogeniture came by decree: electorates 1356; Brandenburg 1473, Württemberg 1495, Bavaria 1506, the Habsburg lands
1621 (dates **[unverified]**).

## 7. Pacts, estates and elections

**Inheritance pacts (Erbverbrüderung):** each house named the other heir if its line died out. Hesse–Wettin (1373,
Brandenburg joined 1457); Jülich-Berg–Cleves (1496, executed 1511); Henneberg–Ernestine (1554, executed 1583). The
estates tried to shape them (https://de.wikipedia.org/wiki/Erbverbrüderung). Jülich (1609) had rival claimants and
was partitioned at Xanten (1614).

**A foreign heir on conditions** [calc][unverified]: of 14 accessions by an heir already ruling elsewhere, only
England 1603 and Naples 1442 (conquest) had none. The others: Navarre 1329 (the couple to renounce when their heir
reached 21: Joan II page), Bohemia 1310–11, Poland 1355 and 1374, Schleswig-Holstein 1460, Aragon 1518–19, Bohemia
and Hungary 1526, Brittany 1532, Portugal 1581, Sweden 1594, Prussia 1618 (Polish consent), Britain (Act of
Settlement).

**Capitulations.** Imposed by the imperial electors from 1519 and accumulating (Franz II's ran to 314 pages); a
perpetual one (1711) was never ratified; chapters bound prince-bishops; Danish ones reserved offices to natives
(https://de.wikipedia.org/wiki/Wahlkapitulation). Poland's Henrician Articles (1573) bound every king (election, a Sejm
every two years, no tax, war or levy without it, 16 resident senators, a right to refuse obedience), and the pacta
conventa each king personally (https://en.wikipedia.org/wiki/Henrician_Articles).

## 8. Integration: why some unions merged, most did not, and some broke

- **Lublin 1569:** Lithuania losing to Muscovy; the king annexed its southern provinces to the Crown; the Lithuanians
  accepted a federal union (Lublin page).
- **Britain 1707:** Darien, the Act of Security (1704) threatening a separate succession, the Alien Act (1705). Terms:
  one parliament (45 MPs, 16 peers), common customs and coin, Scots law and Kirk kept, a £398,085 "Equivalent";
  passed 110–69 (https://en.wikipedia.org/wiki/Acts_of_Union_1707).
- **Nueva Planta 1707–16:** Aragon and Valencia (1707), Majorca (1715), Catalonia (1716) lost Corts, most fueros and
  internal customs for "sedition"; Catalan private law kept (https://en.wikipedia.org/wiki/Nueva_Planta_decrees).
- **Bohemia 1627** (hereditary crown after the crushed revolt); **Hungary 1687** (election and the right of
  resistance given up after Buda's reconquest **[unverified]**), then female succession accepted by Croatia (1712) and
  Hungary (1722–23) (https://en.wikipedia.org/wiki/Pragmatic_Sanction_of_1713).
- **Brandenburg–Prussia:** common machinery grew around the army: the estates conceded it in 1653; domain chambers
  per land (1652–80), a central finance chamber (1689), the General War Commissariat (1689–1712); Prussian privileges
  confirmed in 1663 "not to interfere with the Elector's sovereignty" (Brandenburg-Prussia page).
- **France:** Provence (1487), Brittany (1532) and Navarre (1620) incorporated with their estates kept.

Three routes: (1) **force after a crushed rising**: liberties were curtailed after 7 of 14 crushed risings (Norway
1537, Aragon 1592, Bohemia 1627, Hungary 1673, Messina 1678, Aragon and Valencia 1707, Catalonia 1716; not after
Catalonia 1652, Naples 1648, the southern Netherlands 1585, Hungary 1606, 1622, 1681, 1711) [calc][unverified];
(2) **a bargain the smaller elite needed**: protection, markets, guaranteed privileges; (3) **common institutions
growing by use**, mostly around war finance. Most unions never merged because they ended first at a death with
different heirs, or because separate institutions were the price of the elites' consent. Breaks came from differing
laws, lost wars, and the neglected realm's rising when the ruler's other wars cost it trade, men or money.

## Gaps

Elliott and Koenigsberger not opened; the 1331 letters, the 1368–69 appellants and the Bavarian partitions of 1349
and 1353 unverified. The homage-dispute rate rests on one case. The union and rising counts are my codings; another
coder would move a few cases between "division" and "different heirs". Partition intervals need a tabulation of German
princely houses (Europäische Stammtafeln).
