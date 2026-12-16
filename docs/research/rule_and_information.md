# Rule at a distance and contested rule: sourced numbers (c. 1300–1500)

Research for RD5 (`docs/design/orders_news.md`, `docs/design/succession_wars.md`).

"Read" = seen on the cited page; **[unverified]** = snippet or memory; **[calc]** = my arithmetic; "Wikipedia" =
a pointer to the scholars it cites.

Map scale [calc]: at 1.6 km per pixel, the median land province is 5,100 km², about 72 km across.

## Parameters

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| **A. Information and rule** | | | | | |
| `courier_km_per_day` (routine royal messenger) | 35 | 32–40 | km/day | Hu 2017 (Hill: 20–25 mi) | high |
| `express_km_per_day` (one rider, urgent) | 66 | 55–120 | km/day | Boyer via Hall 2026; Mortimer | medium |
| `relay_km_per_day` (barid, ulak, 1482 posts) | 160 | 100–245 | km/day | Hu; Karaduman; Çerçi | medium |
| merchant letters, effective (straight line, waits included) | 28 | 22–37 | km/day | Datini metadata [calc] | high |
| `rumour_speed` (merchant news ÷ courier) | 0.8 | 0.6–1.0 | ratio | [calc] | medium |
| slowest ÷ mean letter time on one route | 2.5 | 1.5–4 | ratio | Datini [calc] | medium |
| winter delay, land letters | ×1.25 | 1.15–1.32 | time | Datini [calc] | medium |
| `ship_km_per_day` (dispatch voyage) | 60 | 40–80 | km/day | 1514 galley; 1355 fleet [calc] | medium |
| `port_wait_days` | 3 | 0–14 | days | 1346 fleet | low |
| `sea_winter_factor` | 2 | 1.3–3 | ×time | Venetian bailo's letters | medium |
| `court_km_per_day` (household with baggage) | 24 | 19–32 | km/day | Hall 2026 (Edward III) | high |
| court moves per year | 62 | 60–220 | moves | Hall (English kings 1199–1547) | medium |
| `court_men` | 500 | 425–600 | people | Given-Wilson, Carpenter via Hall | medium |
| messenger's pay | 4½ | 2–6 | pence/day | Hu | high |
| express courier, Venice–Constantinople | 20–40 | 10–40 | ducats/run | Palazzo; Kittler | medium |
| `summons_notice_days` | 40 | 40–60 | days | Magna Carta c. 14 | high |
| decision to landing, an expedition | 4 | 3.5–5 | months | 1345, 1346, 1355, 1415 [calc] | medium |
| lieutenant's tenure | 2.5 | 1.3–6 | years | Wikipedia lists [calc] | medium |
| appointment to arrival in post | 3 | 2–23 | months | 1345, 1361, 1447 | medium |
| local governor's tenure | 1.5 | 1–7 | years | Breton sénéchaux; Teke; corregidores | medium |
| **B. Contested rule** | | | | | |
| reigns ending in deposition: primogeniture / election / agnatic seniority | 0.16 / 0.49 / 0.57 | lower in an alternative coding: 0.08 / 0.21 / 0.43 | share | Kokkonen & Sundell 2014 | high |
| domestic deposition or murder, primogeniture / other | 0.007 / 0.028 | | per ruler-year | K&S 2017 | high |
| civil-war onset, ordinary year, primogeniture / other | 0.024 / 0.037 | | per realm-year | K&S 2017 | high |
| civil-war onset at a natural death, primogeniture / other | 0.051 / 0.177 | | per succession | K&S 2017 | high |
| same, primogeniture with / without a living son | 0.032 / 0.084 | | per succession | K&S 2017 | high |
| deposition hazard: predecessor deposed / succeeded by a son | ×1.8 / ×0.20 | | hazard ratio | K&S 2014 | high |
| depositions, usurpations and domestic regicides | 1.4 | 0–3.5 | per realm-century | event list [calc] | medium |
| civil wars over the crown | 1.75 | 0.5–4 | per realm-century | event list [calc] | medium |
| successions followed by war within 3 years | 0.12 | 0.095–0.15 | share | K&S; event list [calc] | medium |
| civil war length | median 4, mean 5.9 | 0.1–24 | years | event list [calc] | medium |
| wars ended by a claimant's death / by a settlement | 0.27 / 0.29 | 0.14–0.86 / — | share | event list [calc] | medium |
| `regicide_rate` | 0.005 | 0.002–0.011 | per ruler-year | earlier research; Eisner | medium |
| attainders later reversed (England 1453–1509) | 0.66 | 0.33–0.99 | share | Sommerville via Wikipedia [calc] | medium |
| minor kings deposed or killed as minors | 0.12 | | share | about 26 cases [unverified][calc] | low |
| minorities with a civil or regency war | 0.35 | | share | same | low |
| female successions contested by force | 0.7 | | share | about 14 cases [unverified][calc] | low |

## Part A: information and rule

### A1. Riders, posts and merchant letters

**English royal messengers.** Hu, *Messengers in Later Medieval England* (St Andrews MPhil 2017), read:
https://research-repository.st-andrews.ac.uk/bitstream/handle/10023/11066/JiazhuHuMPhilThesis.pdf
- Edward I had 17 mounted messengers and 28 foot runners (1303–04); Edward III about 21 and 30+; Edward IV 4.
- Pay rose from 3d a day (c. 1300) to 4½d, and 6d in war.
- Routine pace 20–25 miles a day (citing Hill, *The King's Messengers*, p. 108). Hill's 30–35 miles, 45–60 at
  night, is **[unverified]**.
- In 1482, relays every 20 miles carried letters "200 miles within two days".

**Bursts.** Mortimer, read: https://slightlyintrepid.blogspot.com/2023/02/life-in-faster-lane.html
- News of Edward I's death went from Burgh by Sands to London in 4 days (about 75 miles a day).
- Faukes rode London–Avignon in 7½ days in 1343, about 97 miles a day.

**Travel speed by kind of traveller.** Hall, "Travel Speed over the Longue Durée", *ERHE* 2026, read in the text:
https://gwern.net/doc/technology/2026-hall.pdf. It summarises Boyer (1951) on 14th-century France:
- news and errands: 41 miles a day;
- individuals: 33;
- elites with an entourage: 26;
- most journeys: 20–30.

**Merchant letters, Datini archive 1382–1414.** Mean days from writing to receipt, checked myself in the project's
`routes.geojson` (https://github.com/docuracy/datini), with straight-line km per day [calc]:

| Route | Letters timed | Mean days | Range (days) | km/day [calc] |
|---|---|---|---|---|
| Venice → Florence | 2,055 | 7.0 | 0–160 | 29 |
| Avignon → Barcelona | 1,681 | 11.4 | 0–160 | 31 |
| Avignon → Florence | 2,108 | 23.1 | 0–164 | 22 |
| Bruges → Barcelona | 993 | 29.2 | 0–156 | 38 |
| Bruges → Florence | 177 | 34.4 | 4–62 | 30 |
| London → Florence | 123 | 55.0 | 10–134 | 22 |

- Winter against summer: London→Florence 57 against 45 days; Barcelona→Pisa 32 against 25.
- Ordinary news moved at about a messenger's pace once waiting for the next courier is counted, with a long tail.
- Uzzano (c. 1442) gives Bruges–Barcelona 19–20 days (Spufford, read:
  https://memdb.libraries.rutgers.edu/about-spufford-currency).
- Braudel's Sardella figures (c. 1500): normal letters from Venice took 24 days to London and 43 to Lisbon (J. H.
  Elliott's review, read: https://www.nybooks.com/articles/1973/05/03/mediterranean-mysteries/).

**Mamluk barid.** Karaduman 2024, citing al-Maqrizi and al-Qalqashandi, read:
https://dergipark.org.tr/en/download/article-file/3618302
- Cairo–Damascus took 4 days (7 before Baybars); Cairo–Aleppo 5, or 4 in an emergency.
- Relay stations stood about every 25 km on about 3,000 km of road.
- Çerçi (https://dergipark.org.tr/en/download/article-file/30723, read) gives about 200 km a day [calc], and says
  the barid collapsed early in the 15th century.
- In 1300 the pigeon post had 1,900 birds (Lunde, *Aramco World* 1976, popular).

**Ottoman ulak.** Çerçi, undated handbook figures: Istanbul–Erzurum, 1,224 km in 5 days (about 245 km a day
[calc]), with horses changed every 20–24 km. There is no 15th-century series.

**Cost.**
- In the 14th century a Ragusa–Constantinople return trip took up to 30 days and paid 10–12 ducats; in 1535, 20
  ducats a run in summer and 25 in winter (Kittler, *Historical Journal* 2025, read:
  https://www.cambridge.org/core/product/084ECC49975A2AE8E47EA1D92EEA7954/core-reader).
- In 1514 a single Constantinople–Venice run cost 40 ducats (Palazzo).
- The papal couriers numbered about 50 until the later 14th century, after which merchant companies carried
  distant papal mail (Schwarz 2005, read: https://books.openedition.org/efr/1226).

### A2. By sea

- **England to Gascony:**
  - The 1355 fleet took 11 days to Bordeaux.
  - In 1346 the fleet waited about two weeks for a wind off the Isle of Wight, "the normal length of the whole
    Bordeaux voyage" (Wikipedia, citing Sumption and Rogers).
- **Constantinople to Venice** (Palazzo, read:
  https://brewminate.com/the-venetian-news-network-in-the-early-sixteenth-century/):
  - A galley took 41 days in 1514.
  - The bailo's letters took about 30 days, and 40–90 in winter.

### A3. How long news took

| Event | Arrival | Delay |
|---|---|---|
| Edward II dies, 21 Sep 1327 | Edward III told 23 Sep | 2 d (Wikipedia) |
| Edward I dies, 7 Jul 1307 | London 11 Jul | 4 d (Mortimer) |
| Crécy, 26 Aug 1346 | formal report to Parliament 13 Sep | 18 d [calc] (Wikipedia) |
| Towton, 29 Mar 1461 | newsletter 4 Apr | 6 d (Wikipedia) |
| Bosworth, 22 Aug 1485 | York memorandum 23 Aug | 1 d (Wikipedia) |
| Agincourt, 25 Oct 1415 | London 29 Oct | 4 d **[unverified]** |
| John XXII elected, Lyon, 7 Aug 1316 | merchant to Edward II at York 17 Aug; official letter 27 Sep | 10 / 51 d [calc] |
| Nicopolis, 25 Sep 1396 | Paris rumours early Dec; Venice 16 Dec; herald 25 Dec | 67–91 d [calc] (Wikipedia, citing Tuchman) |
| Constantinople falls, 29 May 1453 | Venetian Senate 29 Jun | 31 d |
| Chaldiran, 23 Aug 1514 | Venice | 69 d (Palazzo) |

Sources: the 1316 row is Jusserand (https://www.gutenberg.org/ebooks/58530.txt.utf-8). The 1453 row is Bisaha
(https://www.vassar.edu/sites/default/files/2026-04/Bisaha-Reactions-to-the-Fall-of-Constantinople.doc).

Within a realm news took 1–18 days, and between courts 1–3 months. Merchant news often beat the official letter.

### A4. Rumours

- Parisians spreading Nicopolis rumours were jailed in 1396.
- In 1514 Rome recorded a battle "that probably never took place", and false reports of an Ottoman retreat ran for
  months (Palazzo).
- Dead kings were reported alive, and the rumour was used. Edward II's supposed survival trapped the Earl of Kent
  (executed 1330). A false Richard II was kept in Scotland until 1419, and Henry V reburied Richard in 1413 partly
  to end the rumour (Wikipedia).
- No rate of false reports was found.

### A5. Itinerant kings and fixed capitals

Hall, "Itinerant Kings" (working paper 2026), read by an assistant:
https://jacobrhall.github.io/assets/documents/Hall_JMP_ItinerantKings.pdf
- **Moves:** English kings 1199–1547 averaged 62 moves a year; John about 220. Edward III made 94 a year under
  Mortimer's regency and 116 in early personal rule.
- **The household:** about 425 staff and an entourage of at least 500, with 10–20 carts.
- **Speed:** Edward III averaged 15 miles a day with the baggage (maximum 47) and 24 without (Hall 2026, read).
- **Fixed institutions:** the Exchequer and Common Pleas were fixed at Westminster; Chancery left the court by
  about 1280; King's Bench settled in 1318. The king kept moving until Henry VIII. French kings stayed itinerant
  until the Bourbons.
- Itineraries of Charles IV and the Catholic Monarchs were not reached.

### A6. Chanceries and local officials

- **Chancery output:**
  - English chancery wax rose from about 3 to over 30 lb a week between the 1220s and the 1260s (Carpenter,
    reporting Clanchy; read).
  - John XXII's common letters ran to about 64,000 in 18 years, about 3,500 a year **[calc; total unverified]**.
- **Breton ducal sénéchaux, c. 1230–1306:**
  - 40 of 79 are attested for a single year.
  - Half of those whose origin is known came from outside their district.
  - Pay was £20–50 (https://books.openedition.org/pur/298341, read).
- **French royal baillis:** 29 in 1285 **[unverified]**. The 1254 ordinance kept them in their district for 40
  days after leaving office to answer complaints **[unverified]**.
- **Teke sanjak-beys:** 23 in 1557–93, about 1.6 years each [calc] (Armağan 2011, read:
  https://dergipark.org.tr/tr/download/article-file/649028).
- **Castilian corregidores:** by law one year plus one; in practice often longer (Diago Hernando, read).

### A7. Commanders and instructions

- **An indenture:** Tunstall's, 29 April 1415, for a year's service, paid quarterly with half the first quarter in
  advance. It set pay at 12d and 6d a day, gave the king a third of gains and his great prisoners, and pledged
  jewels as security (https://blog.soton.ac.uk/humanitiesresearch/?p=333, read).
- **Broad instructions:** Grosmont, lieutenant in Aquitaine in 1345, was told "if there is war, do the best you
  can", and he won Bergerac and Auberoche on his own judgement. The Black Prince sailed in 1355 with
  plenipotentiary powers (Wikipedia, citing Sumption, Rogers and Gribit).
- The court decided whether to make war. The commander on the spot decided the operations.

### A8. Lieutenants

Mean tenures from Wikipedia lists [calc]:
- Ireland's chief governors: 1.9 years (56, 1340–1447).
- Seneschals of Gascony: 1.3 years before 1330, then 4.2.
- Sicily's viceroys: 2.25 years (1416–43), then 6.2.
- Dukes of Crete: 1.7 years (1344–62).

Turnover rose in crises and lengthened once a man was trusted.

Lieutenants were slow to take up post. Lionel was appointed on 1 July 1361 and landed in September. York was
appointed in July 1447 and left in June 1449. They were also badly paid: the crown owed York £38,666 by the
mid-1440s.

### A9. Summons and lead times

- Magna Carta c. 14 set at least 40 days' notice (https://avalon.law.yale.edu/medieval/magna.asp, read).
- Parliament sat about 47 days a year on average, and not at all in 69 of the 214 years 1295–1509 (Van Zanden,
  via Hall).
- From decision to landing [calc]:
  - 1415: indentures on 29 April, landing on 13 August, 106 days later.
  - 1346: the fleet was first summoned for 1 March; landing on 12 July.
  - 1345: appointment in March, Bordeaux on 9 August.
  - 1355: decision in April, sailing on 9 September.

## Part B: contested rule

### B1. Rates

**Kokkonen and Sundell 2014.** *APSR* 108, read: https://gup.ub.gu.se/file/135245
- 961 monarchs, 1000–1800.
- "Deposed" (which includes domestic murder and death in civil war): 16% under primogeniture, 49% under election,
  57% under agnatic seniority.
- Mean tenures: 21.6, 12.4 and 9.1 years.

**Kokkonen and Sundell 2017,** QoG WP 2017:9, checked in the text:
https://www.gu.se/sites/default/files/2020-05/2017_9_Kokkonen_Sundell.pdf
- A ruler was deposed or murdered in 1.4% of years.
- A civil war began in 2.9% of years and was under way in 16%.
- In the year of a natural death, civil war began in 5.1% of cases under primogeniture and 17.7% otherwise. A son
  mattered as much as the law.
- Pooled, 9.5% of such successions started a war in that year [calc].

**Eisner 2011:** abstract and press release read (https://www.cam.ac.uk/research/news/killing-kings).
- 1,513 monarchs.
- 22% died violently and 15% were murdered.
- Murders ran at 1.1 per 100 ruler-years in the 11th century and 0.19 in the 18th.

### B2. Events 1300–1500

Sixteen realms, about 173 reigns and 31.5 realm-centuries [calc]. Dates are standard, partly from memory
**[unverified where not linked]**, and counts are ±20% depending on coding.

**Depositions, usurpations and domestic regicides: 43.** England 7 (1327, 1399, 1461, 1470, 1471, 1483, 1485),
Sweden 7, Byzantium 6, Hungary 4, Bohemia 4, Denmark 3, Scotland 3, Ottomans 3, Naples 2, Empire 2 (1308, 1400),
Castile 1 (1369), Portugal 1; France, Aragon, Navarre and Poland 0. That is 1.4% a year, matching Kokkonen and
Sundell. Two clusters: France, Iberia and Poland at 0–0.5 per century; England, Sweden and Byzantium at about 3.

**Civil wars over the crown: 55,** for example Castile 1366–69 and 1475–79, Portugal 1383–85, Aragon 1410–12,
Scotland 1332–56, Naples 1380–82 and 1435–42, Hungary 1301–10 and 1440–44, the Empire 1314–25, Byzantium 1321–28
and 1341–47, the Ottomans 1402–13, France 1411–35, and England 1459–71 and 1483–85. The Golden Horde (at least 24
khans in 1360–80) is an outlier and left out.

### B3. What made a king vulnerable

Measured (K&S): a deposed predecessor, no son, no primogeniture, older age at accession. Qualitative: favourites
(Gaveston, the Despensers, de Vere, Álvaro de Luna), madness (Charles VI), defeat and captivity, tax demands,
doubtful paternity (Juana of Castile), and a rival with royal blood and lands (1399, 1460). An adult king with sons
who won his wars was rarely touched.

### B4. Who backed claimants

- **Castile 1366–69:** England, Navarre and Portugal backed Pedro, who promised lands and defaulted; France and
  Aragon backed Henry. Henry bought the magnates with about 50 grants and new titles (Spanish Wikipedia, read).
- **Warbeck:** sheltered in turn by Charles VIII, Maximilian, Margaret of Burgundy (who paid for the 1495 landing)
  and James IV (a wife and a 1496 invasion).
- **Cem:** his custodians took 40,000–45,000 ducats a year from Bayezid II (Wikipedia).
- **Pattern:** a pretender was a cheap weapon against a rival.

### B5. Endings and durations

Of the 55 wars [calc]:
- **Length:** mean 5.9 years, median 4. 16% lasted a year or less, and 15% lasted 12 years or more.
- **A claimant or king killed:** 27%. This was England's pattern (6 of 7) and the Ottomans' (3 of 5), against 14%
  elsewhere.
- **Settlement, joint rule, partition or marriage:** 29% (Caspe 1412, joint kingship 1325, 1347, Tudor–York 1486,
  Jadwiga–Jogaila 1386).
- **A rival's natural death:** 5%.
- **The rest:** military decision and exile.

### B6. Losers' lands

- "Henry VI reversed all 21 attainders, Edward IV 86 of 120, and Richard III 99 of 100". Henry VII "attainted 138
  men, of whom he reversed only 46" (https://en.wikipedia.org/wiki/Attainder, citing Sommerville; read).
- Overall, 66% were reversed [calc].
- Forfeiture came first and restoration usually within a generation, except under an insecure new dynasty.

### B7. Minors and regencies

Of about 26 minor accessions **[unverified list]** [calc]:
- 3 were deposed or killed as minors: Edward V, Valdemar III, Wenceslaus III.
- About 9 saw a civil or regency war: Byzantium 1341–47; Alfarrobeira in 1449, which killed the former regent;
  France's rival regencies for a mad king from 1392.
- About 85% survived to rule.

### B8. Women and invented rules

- **France** (Wikipedia):
  - An assembly of 1317 declared that "women do not succeed".
  - In 1328 a woman could not transmit what she did not have.
  - Salic law was first cited in 1358, by Richard Lescot.
- **Women crowned "king":** Mary of Hungary (1382, deposed 1385) and Jadwiga (1384, after the Koszyce privileges).
- **Heiresses who lost:** Beatriz (1383–85) and Juana (1475–79).
- **Rough rate:** about 10 of 14 female successions or claims were contested by force **[unverified][calc]**.

## Gaps

Not reached: Sardella's full table, Hill's London–Bordeaux and London–Dublin times, Renouard, Silverstein,
15th-century Ottoman courier times, the itineraries of Charles IV and the Catholic Monarchs, chancery letters a
year, kadi terms, Eisner's per-century table, Lander's totals. Not found: effect sizes for minor and female heirs.
