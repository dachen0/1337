# Long-run population, 1337–1737: decline, trough and recovery

Status: research for the population and disease systems and for the diagnosis of the 400-year run. Web search was
not available. Sources were fetched by direct URL in this session (list in §5). Tags on every number:
- **S**: read in the cited source in this session.
- **C**: calculated here from S numbers (or from S and P numbers together).
- **U**: from memory, not checked in this session.
- **P**: from an earlier research file in this repository, which gives the source. Its tag there applies.

Confidence: h, m, l.

This file does not repeat `epidemics.md` (spread, seasonality, the first wave's toll, recurrence parameters for
1340–1500) or `early_modern_economy_and_world.md` (levels by country 1340–1740, wages, welfare ratios, cities,
marriage ages). Both are cited as P. `marriage_and_households.md` is cited as P for marriage and fertility.

Short names used below:
- **W-S/GIP**: Wrigley, Davies, Oeppen and Schofield 1997, quinquennial results of generalised inverse projection
  for England 1541–1871, as tabulated in Munro's population tables (Table 1). This is the revised form of Wrigley and
  Schofield 1981.
- **BCKOvL**: Broadberry, Campbell, Klein, Overton and van Leeuwen; their England series 1086–1700 as given on
  Wikipedia, "Demography of England" (cited there as Broadberry et al. 2010 with Wrigley and Schofield 1981).
- **V&V**: Voigtländer and Voth, "The Three Horsemen of Riches", draft of June 2012 (UPF WP 1115), read in full.
- **A&M**: Alfani and Murphy, "Plague and lethal epidemics in the pre-industrial world", *JEH* 2017, read on
  cambridge.org.
- **Clark**: Clark, *A Farewell to Alms*, draft chapters 2 and 5.
- **Allen data**: Allen's building-labourer workbook 1264–1913 (GPIH), the series behind Allen 2001. Real wages
  below are decade means computed here (C) from the workbook's "real wage" columns.
- **WP**: Wikipedia; the page is named each time.

## 1. Vital rates and targets at a glance

Ratios are population divided by the level just before the Black Death (1340s). "West" means Europe without
Russia, the Ottoman Balkans and (mostly) Poland-Lithuania: de Vries's four regions.

| Row | Quantity | Value (central) | Range | Basis | Tag | Conf. |
|---|---|---|---|---|---|---|
| a1 | CBR, England, ordinary quinquennia 1541–1641 | 33.4 per 1,000 | 30.2–37.9 | W-S/GIP, 16 quinquennia with CDR < 28 | C | h |
| a2 | CDR, England, same | 24.4 per 1,000 | 21.6–26.8 | same | C | h |
| a3 | CBR / CDR, England, ordinary quinquennia 1541–1751 | 32.3 / 25.1 | 25.7–37.9 / 21.6–27.9 | same, 27 quinquennia | C | h |
| a4 | CBR / CDR, England, all quinquennia by half-century | 34.0/26.2 (1541–1600); 31.6/25.4 (1601–50); 29.2/28.4 (1651–1700); 31.9/28.4 (1701–50) | | same | C | h |
| a5 | CDR in England's crisis quinquennia | 40.2 (1556–60); 37.0 (1726–30); 28.7–32.1 (1656–85) | | same | S | h |
| a6 | CBR / CDR, France, 17th–18th c. | 38–42 / 32–38 | e0 28 (1750–89) | P (unverified there); Clark T5.1 for e0 | U, S | l |
| a7 | CBR / CDR, Italy | 38–42 / 32–38 (early modern); medieval CBR 45–55 | e0 medieval Pistoia 29 | P (B&DZ via `marriage_and_households.md`); Clark T5.1 | U, P | l |
| a8 | CBR = CDR in a pre-plague steady state (V&V's calibration) | 30 per 1,000 each | | Anderson and Lee 2002 via V&V | S | m |
| b1 | Natural increase, England, ordinary quinquennia 1541–1641 | 9.1 per 1,000 (0.9%/yr) | intrinsic growth 0.6–1.4%/yr | W-S/GIP | C | h |
| b2 | Natural increase, England, all quinquennia 1541–1751 | 4.7 per 1,000 | −10 to +12 | same | C | h |
| b3 | Actual growth, England 1450–1541 (far below capacity) | 0.44%/yr | 0.30%/yr 1450–90 to 0.98%/yr 1522–41 | BCKOvL: 1.90m (1450), 2.14m (1490), 2.35m (1522), 2.83m (1541) | C | m |
| b4 | Actual growth, England 1541–1601 | 0.64%/yr (0.79%/yr 1561–1601) | 0.85%/yr 1541–56 | W-S/GIP: 2.83m → 4.16m; includes net emigration | C | h |
| b5 | Actual growth, England 1601–56 / 1656–86 / 1686–1741 | 0.47 / −0.23 / 0.23 %/yr | | W-S/GIP | C | h |
| b6 | Growth, France 1457–1560 / 1457–1600 | 0.38 / 0.42 %/yr (0.56%/yr 1457–1500) | 0.5–0.6%/yr is the common memory figure (U) | French WP "Histoire démographique de la France" (Dupâquier 1988): 11.0 m (1457), 14.0 (1500), 16.2 (1560), 20.0 (1600) | C | m |
| b7 | Biological ceiling: British North America | 3.1%/yr 1700–70 (all sources of growth) | 3.2%/yr 1650–1700 and 1700–40 | WP, "Demographic history of the United States": 250,888 (1700), 2,148,076 (1770) | C | h |
| b8 | Same, natural increase only (New England) | births > 3%/yr, deaths < 1%/yr | foreign-born rarely over 10% | same page | S | m |
| c1 | West (de Vries area), ratio to 1340 | 1400 ≈ 0.65; 1450 ≈ 0.63; 1500 0.81; 1550 0.93; 1600 1.04; 1650 0.99; 1700 1.11; 1737 1.24 | ±0.1 on every value; 1400–50 ±0.1 | de Vries via Munro T2 (60.9, 69.9, 77.9, 74.5, 83.5, 97.1 m in 1500–1750) over an assumed 1340 base of 75 m (Gottfried's 75 m for Christian Europe, WP "Black Death"); 1400–50 built from country figures in row e | C (base U-ish) | m from 1500; l before |
| c2 | Europe with Russia and the east, ratio to 1340 | 1400 0.70; 1450 ≈ 0.75; 1500 0.91; 1550 ≈ 1.05; 1600 1.20; 1650 ≈ 1.20; 1700 1.28; 1737 1.44 | | Biraben's Europe series as reproduced by Livi-Bacci: 74 (1340), 52 (1400), 67 (1500), 89 (1600), 95 (1700), 111 (1750) m | U (C for ratios) | l |
| c3 | Old Europe-wide table (Urlanis 1941, 1914 borders) | 1300 78.7; 1350 70.7; 1400 78.1; 1450 83.0; 1500 90.7 m | | WP, "Medieval demography" | S | l (it shows almost no plague loss; do not use as a target) |
| d1 | Trough, England | 1450: 1.90 m, 0.40 of 1348 (4.81 m) | 0.40–0.43 over 1400–1450 | BCKOvL | S, C | h |
| d2 | Trough, west | about 1420–1460, at 0.55–0.70 of 1340 (France 0.54 in 1457; England 0.40 in 1450) | | country rows below; WP "Late Middle Ages": about half "of what it had been before the calamities" | C, S | l–m |
| d3 | Trough, all Europe | about 1400–1420, at 0.70–0.75 of 1340 | | Biraben via Livi-Bacci | U | l |
| d4 | Regional spread of the first wave | Mediterranean 75–80%; Germany and England "closer to 20%" (Daileader); England 1348–51 −46% (BCKOvL: 4.81 → 2.60 m); the two England figures conflict, and the BCKOvL one fits `epidemics.md` (40–60%) | 30–60% overall | WP "Black Death"; WP "Demography of England" | S, C | m |
| e | Recovery by region | see the table below | | | | |
| f | Plague returns and tolls | see the table below | | | | |
| g1 | London births per death, 1580–1650 | 0.87 | | Clark ch. 5 | S | m |
| g2 | London's natural decrease without migrants | −0.5%/yr | | Clark ch. 5 | S | m |
| g3 | Migrants London needed, 1600–1700 | ≈ 1.6% of its people a year; about 6,000 a year at 400,000 | 4,000–8,000 | growth 1.08%/yr (187k → 550k, P) + 0.5%/yr decrease | C | m |
| g4 | Urban vs rural mortality | towns 1.5–1.8 × rural death rates; rural e0 about 50% above urban | | Clark and Cummins 2009 and Woods 2003 via V&V; V&V calibrate 1.5 | S | m |
| g5 | London e0 | 27–28 (1580–1799); 23 (1750–99); infant mortality 30% | England 35–40 | Landers via V&V; Clark T5.1 | S | m |
| h1 | Real wage rise after the plague, London labourers | ×1.75–1.8 (1340s → 1420s–1490s) | ×1.25 by the 1370s, ×1.42 by the 1380s | Allen data | C | h |
| h2 | Same, Florence/Milan labourers | ×1.63 (1320–49 → 1350–79); ×1.85 by the 1360s | | Allen data | C | m (thin series) |
| h3 | Fall back, London | peak 1490s; −36% by the 1590s (still ×1.15 the 1340s); the 15th-century level regained only in the 1730s–40s | | Allen data | C | h |
| h4 | Fall back, elsewhere | Valencia, Vienna, Strasbourg, Paris lost 45–60% between their 15th-century peak and 1590–1640; Florence and Milan back near the pre-plague level by the 1550s | | Allen data | C | h |

### 1e. Recovery by region

Ratio of population to the level just before the Black Death; "regained" is the year the pre-plague level was
first reached again.

| Region | Pre-plague base | 1500 | 1600 | 1700 | Regained | Tag | Conf. | Notes |
|---|---|---|---|---|---|---|---|---|
| England | 4.81 m (1348) | 0.46 | 0.85–0.87 | 1.08 | about 1625–30 (4.76 m in 1626, 4.93 m in 1631) | C from S (BCKOvL, W-S/GIP) | h | trough 1450 at 0.40; fell again 1656–86 |
| Italy | 12.5 m c. 1300 (Clark T2.1: north 7.75, south 4.75) | 0.78 | 1.05 | 1.06 | about 1580–1600; lost again 1630 and 1656 | C from S and P | m | 11.0 m (1550) and 12.0 m (1680) in Munro T9 |
| France | 20.2 m (1345; 15–17 m in the kingdom's own borders) | 0.69 | 0.99 | 1.04 | about 1600 | C from S (French WP, Dupâquier: 15 m 1350, 12 m 1400, 11 m 1457, 14 m 1500, 20 m 1600, 21 m 1700) | m | trough 1457 at 0.54 (0.65 on a 17 m base); the English WP table (16.6 m in 1400, 19.7 m in 1457) conflicts and is not used |
| Low Countries | about 0.9 m | about 1.05 | about 1.65 | about 2.1 | about 1450–1500 | P | l | |
| Spain | 5.5–6 m | about 1.15–1.25 | about 1.4 | about 1.5 | before 1500 | P; Urlanis gives Iberia 6 → 5 → 8.5 m (1300, 1350, 1500) (S) | l | Castile peaked about 1590; Spain "scarcely budged" 1596–1696 (WP, Seville) |
| Germany | 12–14 m | about 0.9 | 1.2–1.4 | 1.1–1.2 | about 1500–50; lost 1618–48; regained again 1700–50 | P; WP "Thirty Years' War" | l | the German lands fell from 18–20 m (1600) to 11–13 m (1650) per WP |
| Egypt | 4–8 m (U) | 0.5–0.9 | 0.6–1.0 | 0.6–0.9 | not before 1800 | Maddison 4.0, 5.0, 4.5 m (1500, 1600, 1700) via WP (S); base U | l | Cairo was half its 1347 size in the 18th century (WP, Black Death) |
| China | 120 m (1351, modern estimate) | 0.92 | 1.33 | 1.33 | about 1515 (C, interpolated) | C from WP "Population history of China" | l | base uncertain: 75 m for 1290 in the same table; 65 m in 1393; fell 1600–50 (160 → 140 m) and regained by 1700 |
| West (de Vries area) | about 75 m | 0.81 | 1.04 | 1.11 | about 1580–1600 | row c1 | l–m | WP pages say "about 1500" and "the 16th century" |

### 1f. Plague returns: frequency and toll

| Item | Value | Source | Tag | Conf. |
|---|---|---|---|---|
| Plague somewhere in Europe | every year 1346–1671 | Biraben via Hays 1998, WP "Second plague pandemic" | S | m |
| Same, 1400–1600 | every year except 1445 | Schiferl 1983, same page | S | m |
| Biraben's count of outbreaks (places struck) per decade, Europe | 1340s ≈ 280; 1350s ≈ 160; 1360s ≈ 210; 1370s–1440s 120–160; 1450s–90s 200–250; 1500s ≈ 340; 1520s ≈ 440; 1530s–60s 220–310; 1570s ≈ 360; 1580s ≈ 500; 1590s–1600s ≈ 440; 1610s ≈ 160; 1620s ≈ 580; 1630s 705 (the peak); 1640s ≈ 325; 1650s ≈ 285; 1660s ≈ 340; 1670s–80s ≈ 90; 1690s ≈ 30; 1700s–10s 80–115; after 1720 ≈ 40 | read off V&V Fig. 2 (from Biraben 1975); only the 705 is in the text | S (±20) | m |
| England | 30 plague outbreaks 1351–1485 | Clark ch. 5; also P (Routt) | S | h |
| England, toll of returns | 1361–62 10–20%; 1369 10–15%; later about 5%, rarely over 10% | P (`epidemics.md`, Routt 2008) | P | m |
| Italy | an outbreak in 68% of years 1348–1600; 18 epidemics in the 43 years 1533–75; Venice 22 outbreaks 1361–1528 | WP "Second plague pandemic" (Pullan 2006 for Venice) | S | m |
| Paris | 22 epidemics 1348–1596; nearly one year in three in the 16th–17th c. | Clark (Cipolla); WP (Harding 2002) | S | m |
| Russia | once every 5–6 years 1350–1490 | WP (Byrne 2004) | S | l |
| Egypt | struck 58 times 1347–1517 (one year in three) | WP "Black Death in the Middle East" (Harrison 2000) | S, C | l |
| Ottoman lands | plague somewhere almost every year 1500–1850; Constantinople 64 plague years in the 18th c. | WP (Byrne 2008) | S | m |
| Northern Italy 1629–31 | 35%, about 2 m (revised up from 20–25%) | Alfani 2013 via A&M | S | m |
| Kingdom of Naples 1656–57 | 43%, about 1.25 m (revised up from 20–30%) | A&M | S | m |
| Italy, whole 17th c. | 3.5–4 m victims | A&M fn. 4 | S | m |
| Spain | 1596–1602: 600–700 k, a little under 8%; 1647–52: about 500 k, nearly 5% of under 10 m; 1676–85: over 250 k; century about 1.25 m | WP "Great Plague of Seville"; A&M | S | m |
| France | 1628–31 almost 1 m (or about 750 k in 1628–32); at least 2 m in 1600–70; whole 17th c. 2.2 m+ | WP "Second plague pandemic" and "Black Death" (both citing Parker 2001); A&M | S | m |
| Italy, first half of the 17th c. | about 1.7 m | Beloch via WP "Black Death" | S | m |
| Egypt and Cairo | more than 50 epidemics in Cairo within 150 years of 1347 | WP "Black Death" | S | l |
| England | whole 17th c. about 450 k; 1665–66 about 200 k nationally (Gumble), about 4% of 5.2 m | A&M; WP "Great Plague of London"; C | S, C | m |
| Dutch Republic | 17th c. up to about 600 k | A&M | S | l |
| Struck cities, 17th c. | Verona 61%, Parma 50%, Milan 46%, Venice 33%, Bologna 24%, Florence 12% (1630); Naples over 50%, Genoa 60%, Rome 19% (or 8%) (1656); Seville with its districts 25% (1649); London about 23% (1665; Clark: perhaps 16%); Marseille 40–55% (1720); York at least 25% (1604) | WP pages (Hays 2005); A&M; Clark | S | m |
| How the toll changed | 14th c. returns 10–20% nationally, then about 5%; 16th c. plagues "largely urban events"; the worst 17th c. plagues (Italy 1630, 1656) were again Black-Death-like, 35–43% of whole regions; elsewhere in the 17th c. national tolls 4–8% with 25–60% in the struck city | Routt (P); A&M; WP | S, P | m |
| Last western plagues | London last death 1679; Netherlands 1663–64; Italy 1656–57; Austria and Germany 1670s–80s (Vienna 1679 about 76 k); Baltic and Sweden 1709–13 (Prussia about 300 k); Marseille 1720–22 (the last major one); Messina 1743 | WP; Clark | S | m |

## 2. Sources the project named from memory: verified or not

**Hajnal 1965.** J. Hajnal, "European marriage patterns in perspective", in D. V. Glass and D. E. C. Eversley (eds),
*Population in History*, London: Arnold, 1965, pp. 101–143. Finding: west of a line from Trieste to St Petersburg,
women married late (mid-twenties for both sexes) and many never married; about half of women aged 15–50 were married
at any time in the west against about 70% in the east (S, WP "Hajnal line"). The page gives 20–30% of women never
marrying; the assembled data in Dennison and Ogilvie give 12% (5–29) north-west and 2% east (P). The reference and the
line are verified through Wikipedia; the chapter was not read. Note that the page says the theory "has been routinely
criticised" since the early 2000s for underusing east European data. Conf. m.

**Wrigley and Schofield 1981.** E. A. Wrigley and R. S. Schofield, *The Population History of England 1541–1871: A
Reconstruction*, London: Arnold, 1981; revised by Wrigley, Davies, Oeppen and Schofield, *English Population History
from Family Reconstitution 1580–1837*, Cambridge 1997. The 1997 quinquennial series (population, e0, intrinsic growth,
CBR, CDR) was read in Munro's Table 1 (S) and gives rows a and b above: CBR 34 falling to 29 and back to 32, CDR 24–28
outside crises, growth 0.6–1.4%/yr in the 16th century and below zero in 1656–86. The 1981 book itself, its
preventive-check argument (nuptiality following real wages with a lag of several decades) and its real-wage series
were not read; the lag claim stays U. Kelly's elasticity of marriages to real wages, 1.4 in 1541–1700 (P), is
consistent with it. Partly verified.

**Allen 2001.** R. C. Allen, "The great divergence in European wages and prices from the Middle Ages to the First World
War", *Explorations in Economic History* 38 (2001): 411–447. The paper was not reached (Nuffield site 403; the IISH
copy redirects to a dataset page). His labourer workbook (GPIH) was read and gives rows h1–h4 (C). V&V (S) summarise
the paper: real-wage gains for craftsmen after the Black Death were kept only in north-western Europe; Italy and
Spain stagnated or declined after 1500. Partly verified (data yes, text no).

**Abel.** W. Abel, *Agrarkrisen und Agrarkonjunktur* (1935; English *Agricultural Fluctuations in Europe*, 1980) and
*Die Wüstungen des ausgehenden Mittelalters* (3rd ed. 1976). The finding usually cited: Germany had about 170,000
settlements before 1350 and lost about 40,000 by 1450, about 23% (S for the numbers, from WP "Black Death", which does
not name Abel; C for the share). German WP "Wüstung" names Abel's books and the causes (plague, agrarian crisis,
falling grain prices, poor soils, concentration into larger villages, war) but gives no figures. The attribution of
the 170,000/40,000 figures to Abel is U. Not verified.

**de Vries 1984.** J. de Vries, *European Urbanization 1500–1800*, London: Methuen, 1984. His population table by
region (S, Munro T2; north-west, central, Mediterranean, east: 60.9 m in 1500, 77.9 m in 1600, 83.5 m in 1700) is
used for row c1. The urban shares in towns of 10,000+ (Europe 5.6% → 7.6% → 9.2% in 1500, 1600, 1700) are P (via
Broadberry and Gupta). V&V (S) take pre-1300 urbanisation as 2–3% and 8% in the mid-17th century from de Vries. The
book itself and its "towns as sinks" argument were not read. Partly verified.

**Slack 1985.** P. Slack, *The Impact of Plague in Tudor and Stuart England*, London: Routledge and Kegan Paul, 1985.
The reference is verified (A&M's bibliography). His findings were not read. From memory (U): plague struck English
towns repeatedly until 1665, the larger the town the more often; national tolls were small but town tolls 20–30%;
he credits the end of plague in England partly to quarantine at the ports and the shutting-up of houses. WP (S) gives
the London bills' tolls (1593 15,003; 1603 33,347; 1625 41,313; 1636 about 10,000; 1665 68,596 recorded, about
100,000 estimated) and the 40-day shutting-up of infected houses. Not verified.

**Alfani 2013.** G. Alfani, "Plague in seventeenth-century Europe and the decline of Italy: an epidemiological
hypothesis", *European Review of Economic History* 17 (2013): 408–430. Not read. Its main numbers are reported by A&M
(S): northern Italy lost 35% (about 2 m) in 1629–31 and the Kingdom of Naples 43% (about 1.25 m) in 1656–57, against
earlier estimates of 20–25% and 20–30%; the 17th-century plagues hit the south of Europe harder and "helped shift some
of the formerly most-advanced economies to a lower development path". Alfani and Percoco 2019 (S, via WP) find long
damage to Italian city sizes and urbanisation. Verified at second hand.

**Voigtländer and Voth 2013.** N. Voigtländer and H.-J. Voth, "The three horsemen of riches: plague, war, and
urbanization in early modern Europe", *Review of Economic Studies* 80 (2013): 774–811. Read (2012 draft, S).
Mechanism: the Black Death raised wages; by Engel's law the new income went to town goods; towns, war (financed by
taxes that rose with income) and trade raised death rates; so the death schedule slopes upward over a range of
income, and Europe moved to a second, high-income steady state instead of returning. Numbers: pre-plague birth and
death rates 3.0% each; death-rate elasticity to income −0.55 and birth-rate elasticity 1.41 (Kelly); town death rates
1.5 × rural; added deaths in the 17th-century high state 0.15% from towns, 0.75% from war, 0.25% from trade (about
1% on a base of 3%); war raised national death rates 40–100% while it lasted; the share of Europeans touched by war
rose from about 12% in 1500 to about 50% near 1700; urbanisation 2.2% → 8% and income 1.08 → 1.34 × subsistence
(+25%); the Holy Roman Empire lost 5–6 m of 15 m in 1618–48; France lost 20% in the late-16th-century civil wars;
military deaths added only 2–3 per 1,000 in Sweden 1620–1719. Verified.

**Campbell 2016.** B. M. S. Campbell, *The Great Transition: Climate, Disease and Society in the Late-Medieval World*,
Cambridge 2016. Reference verified (A&M). Content not read. From memory (U): England's population peaked about 1290–
1315 at 4.5–5 m, the 1315–22 famines and cattle plague cut it before 1348, and the Wolf solar minimum and the Black
Death combined into a regime change. Not verified.

**Broadberry et al. 2015.** S. Broadberry, B. M. S. Campbell, A. Klein, M. Overton and B. van Leeuwen, *British
Economic Growth 1270–1870*, Cambridge 2015 (working paper 2010, "English economic growth, 1270–1700"). The book and
the working paper were not reached (Warwick URL 404). Their England population series is reproduced on WP
"Demography of England" (S): 4.81 m (1348), 2.60 m (1351), 2.50 m (1377), 2.08 m (1400), 2.02 m (1430), 1.90 m
(1450), 2.14 m (1490), 2.35 m (1522), 2.83 m (1541), 4.11 m (1600), 5.31 m (1650), 5.20 m (1700). Verified at
second hand. V&V (S) cite Broadberry, Campbell and van Leeuwen 2011: British output per head rose by about a third
after 1350 and stayed there.

**Benedictow 2004.** O. J. Benedictow, *The Black Death 1346–1353: The Complete History*, Woodbridge: Boydell, 2004.
Reference verified (A&M). His estimate of about 60% mortality for Europe (S, WP "Black Death" and A&M) is verified at
second hand. His figures for later waves were not found (U). Others on the same page (S): Gottfried 23.84 m dead of
about 75 m (31%) from papal counts; Daileader 45–50%. Clark (S) uses 30–50%.

**Biraben 1975–76.** J.-N. Biraben, *Les hommes et la peste en France et dans les pays européens et méditerranéens*,
2 vols, Paris/The Hague: Mouton, 1975–76. Reference verified (A&M; V&V). Two of his results are verified at second
hand: plague somewhere in Europe every year 1346–1671 (WP via Hays) and the count of outbreaks per decade, peaking
at 705 in 1630–40 (V&V and their Fig. 2, read off for row f). His long-run Europe totals (via Livi-Bacci) are U.

**Clark 2007.** G. Clark, *A Farewell to Alms: A Brief Economic History of the World*, Princeton 2007. Chapters 2 and
5 read (S). The model: births rise with income, deaths fall with it, income falls with population; any shift in the
death schedule (plague, towns, war) changes income, not population, in the long run, and taxes or waste cost nothing
in the long run. Numbers used here: London 0.87 births per death 1580–1650, −0.5%/yr without migrants; 30 English
plague outbreaks 1351–1485; Paris 22 epidemics 1348–1596; e0 England 38 (1550–99), London 23 (1750–99); between
1300 and 1800 every listed society averaged close to 2.0 surviving children per woman (Table 2.1: England 5.8 m →
8.7 m; France 17 → 27.2 m; northern Italy 7.75 → 10.2 m and southern Italy 4.75 → 7.9 m, so Italy 12.5 → 18.1 m, C).
Note that Clark's 5.8 m for England c. 1300 is above BCKOvL's 4.7–4.8 m. Verified.

**Livi-Bacci.** M. Livi-Bacci, *A Concise History of World Population* (several editions) and *The Population of
Europe* (2000). Not read. From memory (U): Europe (with Russia) 74 m in 1340, 52 m in 1400, 67 m in 1500, 89 m in
1600, 95 m in 1700, 111 m in 1750 (Biraben's figures); pre-industrial European CBR 35–40 and CDR a little lower.
These feed row c2 at confidence l.

## 3. Mechanisms history gives for decline, trough and recovery

**Wages and land per hand.** The Black Death roughly halved the people on the same land. London labourers' real wages
rose by a quarter by the 1370s and by 75–80% by the 1420s (C, Allen data); English farm wages rose ×2.5 from c. 1340
to 1450 (P, Clark 2005). The rise came slowly, not at once: the first two decades after 1348 show little gain in
London (4.0–3.8 in the 1350s–60s against 4.6 in the 1340s), as prices rose and labour laws bit (C). Wages fell back as
population grew after 1500: London −36% from the 1490s to the 1590s, Valencia, Vienna and Strasbourg −45–60% (C).
V&V and Clark (S) both argue that in the north-west the gain was not fully lost: output per head stayed about a third
above the pre-plague level (Broadberry et al. via V&V). In the Malthusian frame the length of the high-wage period is
set by how slowly population recovered: England stayed at 0.40–0.45 of its 1348 level for a century (S).

**Marriage answering to wages and holdings.** West of the Hajnal line, marriage waited on a holding or savings, so
nuptiality tracked real wages (Kelly's elasticity 1.4 in 1541–1700, P). English women's first-marriage age stayed at
25–26 in 1590–1739 (P); at Colyton it rose to 30.0 in 1647–59 and 30.7 in 1700–19 (S, Munro T7). The never-married
share of English women rose from under 10% to nearly 20% by the mid-17th century (S, WP "Western European marriage
pattern", Cressy). This is the brake that kept England's growth at 0.2–0.5%/yr after 1650 while CBR fell from 34 to
28–29 (S, W-S/GIP). Whether the post-plague generation married younger is disputed: WP cites Hanawalt and others for
earlier marriage after 1348 (S, no numbers); De Moor and van Zanden argue the pattern hardened in the North Sea area
after the plague (P, U there). East of the line, marriage was near-universal and early (P), so births do not brake.

**Abandonment of marginal land and later reclamation.** England has more than 3,000 deserted medieval villages (S, WP
"Deserted medieval village"); most were deserted during the 15th century, not in 1348–50, often as arable turned to
pasture (S, same page). The pastoral share of English farm output rose from 40% (1270s) to 62% (1450s) and fell back
to 36% (1650s) (P, Broadberry). Germany lost about 40,000 of 170,000 settlements by 1450 (S, WP "Black Death"); the
causes include plague, the agrarian crisis of low grain prices, poor soils and the drawing of people into larger
villages and towns (S, German WP "Wüstung"). In Spain upwards of 25% of villages were abandoned (S, WP "Medieval
demography"). In Egypt the irrigation works were not maintained and fell apart, and southern Egypt's countryside
was largely emptied; Syria's fields were described as almost abandoned in the 15th century (S, WP "Black Death in the
Middle East"). Reclamation followed population after 1500; German WP says lost sites were rarely resettled on the old
spot (S).

**Towns as sinks.** Towns did not reproduce themselves: London had 0.87 births per death in 1580–1650 and would have
shrunk 0.5% a year without migrants (S, Clark); urban death rates were 1.5–1.8 times rural (S, V&V). In Clark's
English wills, testators in towns left fewer surviving children than in the countryside, and life expectancy at 25
was 50.3 in towns against 56.2 in the country (S). London still grew about 1.1%/yr in 1600–1700 (C from P), so it took
about 1.6% of its size a year in migrants (C). After a plague, towns refilled fast: London's burials were back at the
1663 level by 1667 and hearth-tax numbers had recovered within a couple of years (S, WP "Great Plague of London").
Marseille took until 1765 to regain its 1720 population (S, WP). Florence did not regain its 1338 size
(110–120,000) until the 19th century (S, WP "Black Death"). V&V (S) make towns one of three "horsemen" that held
death rates up and so held incomes up.

**The disease pool.** Later plague was smaller and patchier. In Avignon the second, third and fourth waves made ever
fewer ill: two-thirds in 1348, one in twenty in 1382 (S, WP "Black Death", Chalmel de Vinario); by the 1380s plague
"predominantly affected children" (S). National tolls fell from 10–20% to about 5% (P). Sixteenth-century plagues were
"largely urban events"; in Milan in 1523, 42% of victims came from 4 of 60 parishes, the poorest and most crowded
(S, A&M). Yet the 17th century saw the most outbreaks (Biraben's count peaks in the 1630s, S) and two plagues as deadly
as the first in northern Italy and Naples (S, A&M). On the end of plague in the west there is no settled answer
(S, A&M: "still far from solving the mystery"). Candidates listed on WP (Appleby 1980, S): immunity, nutrition,
housing and brick, the brown rat, quarantine, rat resistance. A&M (S): controls between states were effective; Cipolla's
doubt about general quarantines is now seen as too simple. Provence in 1720 built a dry-stone plague wall 2 m high
with guard posts and made any contact with Marseille a capital crime (S, WP); Marseille's lazaret held suspect ships
50–60 days (S). Clark (S) instead points to cleanliness and fewer rats near people. The virulence did not fall: 78%
of the infected died in Marseille in 1721 (S, Clark). Children's diseases (smallpox, measles) rose as plague fell;
smallpox killed 20–35% of cases in settled populations (S, A&M).

**Food moving between regions.** In 1696–97 Sweden fed its central and northern counties from Scania's surplus and
"several hundred thousand barrels" of Baltic grain (S, WP "Great Famine of 1695–1697"); Finland, cut off, lost about a
third of its people (150,000 of 500,000) (S). Ships through the Sound rose to 4,900–5,600 a year by the 1580s–90s (P);
Baltic grain fed Holland, which is why the Dutch could be 30% urban (P, de Vries). The Mediterranean drew on Sicily,
Apulia and the Black Sea (U). Where grain could come by sea, harvest failure killed fewer.

**War and devastation.** The German lands of the Empire lost about 40%, from 18–20 m (1600) to 11–13 m (1650); nearly
half of the loss came in 1630–35; the pre-war level returned only about 1750 (S, WP "Thirty Years' War"). Bohemia and
Moravia lost about 27% (2.95 → 2.15 m); Mecklenburg, Pomerania and Württemberg nearly 50%; the north-west hardly
anything (S, same page). Local returns attribute civilian deaths to plague 64%, starvation 12%, dysentery 5%, typhus 4%
and military action 3% (S); Franz's figures also count emigration and missing births (S). Military deaths were
1.3–1.8 m, two to three disease deaths per battle death (S). V&V give 5–6 m lost of 15 m (S). German real wages rose
about 40% between 1603 and 1652 (S, WP), the war's own small Black Death.

**Climate.** The 1690s were the coldest point of the Little Ice Age, with growing seasons up to two months shorter in
bad years (S, WP "Great Famine of 1695–1697"). France 1693–94, Norway 1695–96 and Sweden 1696–97 each lost about 10%;
Estonia a fifth; Finland a third (S, WP "Little Ice Age", Ewan and Nugent). France lost about 600,000 in 1709–10 (P).
The 1590s brought dearth across Europe (P, `climate_change.md`); England's CDR rose only to about 25 then (S,
W-S/GIP), but Castile's plague of 1596–1602 killed about 8% (S). The general rule in the data: famine years kill
5–10% in a region once or twice a century, and pull births down for a few years; plague years in a struck city kill
far more.

## 4. Not verified

- The text of Wrigley and Schofield 1981; the size and lag of the preventive check (nuptiality following real wages
  by several decades).
- The text of Allen 2001 (only his data were used).
- Abel's figures and their attribution; the 170,000 → 130,000 German settlements come from WP without a named author.
- de Vries 1984's text on towns as sinks; Wrigley's 1967 estimate of 8,000 migrants a year into London and one adult
  in six living there at some time (U).
- Slack 1985 (only the reference); his view of quarantine and the 1665 end.
- Alfani 2013's own text (only A&M's report of it).
- Campbell 2016 (only the reference).
- Broadberry et al. 2015 and the 2010 working paper (only their series as reproduced on WP).
- Benedictow's figures for later waves.
- Biraben's long-run Europe totals and Livi-Bacci's tables; row c2 rests on memory.
- The French figures rest on one Wikipedia table (French WP, citing Dupâquier 1988 and Insee/Ined); the same page's
  text says France "stayed stable around 16.6 million" in 1357–1453, and the English WP table gives 19.7 m in 1457.
  Dupâquier's book was not read.
- CBR and CDR for France and Italy (rows a6, a7).
- Malanima's Italian and European series (paolomalanima.it did not answer).
- Egypt's pre-plague population; the Mamluk recovery.
- China's pre-plague base (the WP table's 120 m for 1351 against 75 m for 1290).
- The Mediterranean grain trade's size.
- The 1590s famine tolls outside Castile.
- Pre-1541 English birth and death rates.

## 5. Sources

Read in this session (S):
- Munro, population tables (Wrigley et al. 1997 Table 1; de Vries Table 2; England and France 1681–1821; Colyton
  marriage ages; population by country 1550–1900): https://www.economics.utoronto.ca/munro5/14POPERMTables.doc
- Voigtländer, N. and Voth, H.-J. (2013), "The three horsemen of riches: plague, war, and urbanization in early
  modern Europe", *Review of Economic Studies* 80: 774–811; draft of June 2012 at
  https://econ-papers.upf.edu/papers/1115.pdf
- Alfani, G. and Murphy, T. E. (2017), "Plague and lethal epidemics in the pre-industrial world", *Journal of
  Economic History* 77(1): 314–343, https://www.cambridge.org/core/product/identifier/S0022050717000092/type/journal_article
- Clark, G. (2007), *A Farewell to Alms*, draft chapters 2 and 5:
  https://faculty.econ.ucdavis.edu/faculty/gclark/Farewell%20to%20Alms/FTA-chapter2.pdf and
  https://faculty.econ.ucdavis.edu/faculty/gclark/Farewell%20to%20Alms/FTA-chapter5-a.pdf
- Allen, R. C., building labourers 1264–1913 (nominal wages, CPI, real wages, welfare ratios), GPIH:
  https://gpih.ucdavis.edu/files/Allen_European_labourers_1264-1913.xlsx
- Wikipedia pages: https://en.wikipedia.org/wiki/Medieval_demography ;
  https://en.wikipedia.org/wiki/Demography_of_England ; https://en.wikipedia.org/wiki/Second_plague_pandemic ;
  https://en.wikipedia.org/wiki/Black_Death ; https://en.wikipedia.org/wiki/Hajnal_line ;
  https://en.wikipedia.org/wiki/Western_European_marriage_pattern ;
  https://en.wikipedia.org/wiki/Estimates_of_historical_world_population ;
  https://en.wikipedia.org/wiki/Thirty_Years%27_War ; https://en.wikipedia.org/wiki/Deserted_medieval_village ;
  https://en.wikipedia.org/wiki/Italian_plague_of_1629%E2%80%931631 ; https://en.wikipedia.org/wiki/Bills_of_mortality ;
  https://en.wikipedia.org/wiki/Great_Plague_of_London ; https://en.wikipedia.org/wiki/John_Graunt ;
  https://en.wikipedia.org/wiki/Black_Death_in_the_Middle_East ;
  https://en.wikipedia.org/wiki/Population_history_of_China ; https://en.wikipedia.org/wiki/Demographic_history_of_France ;
  https://en.wikipedia.org/wiki/Naples_Plague ; https://en.wikipedia.org/wiki/Great_Plague_of_Seville ;
  https://en.wikipedia.org/wiki/Great_Plague_of_Marseille ;
  https://en.wikipedia.org/wiki/Demographic_history_of_the_United_States ;
  https://en.wikipedia.org/wiki/Crisis_of_the_late_Middle_Ages ; https://en.wikipedia.org/wiki/Demographics_of_Europe ;
  https://en.wikipedia.org/wiki/Late_Middle_Ages ; https://en.wikipedia.org/wiki/Great_Famine_of_1695%E2%80%931697 ;
  https://en.wikipedia.org/wiki/Little_Ice_Age ; https://de.wikipedia.org/wiki/W%C3%BCstung ;
  https://fr.wikipedia.org/wiki/Histoire_d%C3%A9mographique_de_la_France ;
  https://fr.wikipedia.org/wiki/D%C3%A9mographie_de_la_France (no pre-1800 data) ;
  https://en.wikipedia.org/wiki/Demographics_of_Italy (no pre-1861 data)

Tried and failed: Wikipedia "Urban penalty" and "Urban graveyard effect" (404), "Demographics of the Ming dynasty"
(404), "Historical population of China" (404); https://www.nuffield.ox.ac.uk/users/allen/ (403); the IISH copy of
Allen's paper (redirects to a dataset page); Broadberry's working-paper pages at warwick.ac.uk (404);
https://www.paolomalanima.it/ (no answer).

Named but not read (references only): Hajnal 1965; Wrigley and Schofield 1981; Allen 2001; Abel 1935/1980 and 1976;
de Vries 1984; Slack 1985; Alfani 2013; Campbell 2016; Broadberry et al. 2015; Benedictow 2004; Biraben 1975–76;
Livi-Bacci 1992/2000. Full references are in §2.
