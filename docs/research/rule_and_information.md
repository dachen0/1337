# Rule at a distance and contested rule: sourced numbers (c. 1300–1500)

Research for RD5: `docs/design/orders_news.md` and `docs/design/succession_wars.md`.

**How to read the marks:**
- "Read" means the figure was seen on the cited page during this research.
- **[unverified]** means a search snippet or memory.
- **[calc]** means my own arithmetic.
- "(Wikipedia, citing X)" means Wikipedia used as a pointer to X, which itself was not checked.

**Map scale for conversions** [calc]: from `provinces.png` at 1.6 km per pixel, the median land province is 5,100
km², about 72 km across. A courier at 35 km a day crosses one in about 2 days.

## Parameters

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| **A. Information and rule** | | | | | |
| `courier_km_per_day` (routine royal messenger) | 35 | 32–40 | km/day | Hu 2017 (Hill: 20–25 mi) | high |
| `express_km_per_day` (urgent news, one rider) | 66 | 55–120 | km/day | Boyer 1951 via Hall 2026 (41 mi mean, 52 max); Edward I's death 75 mi/day | medium |
| `relay_km_per_day` (barid, ulak, 1482 posts) | 160 | 100–245 | km/day | Hu; Karaduman 2024; Çerçi | medium |
| merchant letters, effective speed (straight line, waits included) | 28 | 22–37 | km/day | Datini metadata [calc] | high |
| `rumour_speed` (merchant news ÷ courier) | 0.8 | 0.6–1.0 | ratio | [calc] 28/35 | medium |
| spread of letter times (slowest ÷ mean on one route) | 2.5 | 1.5–4 | ratio | Datini (London→Florence mean 55, range 10–134) | medium |
| winter delay on land letters | ×1.25 | 1.15–1.32 | time | Datini Dec–Feb vs Jun–Aug [calc] | medium |
| `ship_km_per_day` (dispatch voyage incl. calls) | 60 | 40–80 | km/day | galley Constantinople→Venice 41 d (1514); Plymouth→Bordeaux 11 d (1355) [calc] | medium |
| `port_wait_days` (wind, passage) | 3 | 0–14 | days | 1346 fleet held about 2 weeks | low |
| `sea_winter_factor` | 2 | 1.3–3 | ×time | bailo's letters 30 d, in winter 40–90 d | medium |
| `court_km_per_day` (household with baggage) | 24 | 19–32 | km/day | Hall 2026: Edward III 15 mi with, 24 without | high |
| court moves per year | 62 | 60–220 | moves | Hall (English kings 1199–1547; John 220; Edward III 94→116) | medium |
| `court_men` (household on the road) | 500 | 425–600 | people | Given-Wilson, Carpenter via Hall | medium |
| messenger's pay | 4½ | 2–6 | pence/day | Hu | high |
| express courier, Venice–Constantinople | 20–40 | 10–40 | ducats a run | Palazzo (1514); Kittler (1535) | medium |
| `summons_notice_days` | 40 | 40–60 | days | Magna Carta c. 14 | high |
| decision to landing for an expedition | 4 | 3.5–5 | months | 1345, 1346, 1355, 1415 [calc] | medium |
| lieutenant's tenure | 2.5 | 1.3–6 | years | Ireland, Gascony, Sicily, Crete [calc] | medium |
| appointment to arrival in post | 3 | 2–23 | months | Lionel 1361, Derby 1345, York 1447–49 | medium |
| local governor's tenure | 1.5 | 1–7 | years | Breton sénéchaux; Teke sanjak-beys; corregidores | medium |
| **B. Contested rule** | | | | | |
| reigns ending in deposition, primogeniture | 0.16 | 0.08–0.16 | share | Kokkonen & Sundell 2014, T1 | high |
| same, elective / agnatic seniority | 0.49 / 0.57 | 0.21–0.57 | share | same | high |
| deposed or murdered by domestic actors | 0.007 / 0.028 | | per ruler-year (primog. / other) | K&S 2017, T1 | high |
| civil-war onset, ordinary year | 0.024 / 0.037 | | per realm-year | same | high |
| civil-war onset in year of a natural death | 0.051 / 0.177 | | per succession | K&S 2017, T4 | high |
| same, primogeniture with / without a living son | 0.032 / 0.084 | | per succession | K&S 2017, T7 | high |
| deposition hazard if predecessor was deposed | ×1.8 | | hazard ratio | K&S 2014 | high |
| deposition hazard if succeeded by a son | ×0.20 | | hazard ratio | K&S 2014 | high |
| depositions, usurpations, domestic regicides | 1.4 | 0–3.5 | per realm-century | event list, 16 realms [calc] | medium |
| civil wars over the crown | 1.75 | 0.5–4 | per realm-century | event list [calc] | medium |
| successions followed by war within 3 years | 0.12 | 0.095–0.15 | share | K&S [calc]; event list [calc] | medium |
| civil-war length | median 4, mean 5.9 | 0.1–24 | years | event list [calc] | medium |
| wars ended by a claimant's or king's death | 0.27 | 0.14–0.86 | share | event list [calc] | medium |
| wars ended by compromise, marriage or partition | 0.29 | | share | event list [calc] | medium |
| `regicide_rate` | 0.005 | 0.002–0.011 | per ruler-year | existing research; Eisner 2011 | medium |
| attainders later reversed (England 1453–1509) | 0.66 | 0.33–0.99 | share | Sommerville via Wikipedia [calc] | medium |
| minor kings deposed or killed while minors | 0.12 | | share | list of about 26 [unverified][calc] | low |
| minorities with a civil or regency war | 0.35 | | share | same | low |
| female successions contested by force | 0.7 | | share | about 14 cases [unverified][calc] | low |

## Part A: information and rule

### A1. Riders, posts and merchant letters

- **English royal messengers** (Hu, *Messengers in Later Medieval England*, St Andrews MPhil 2017, read):
  - **Staff:** Edward I had 17 mounted messengers and 28 foot runners in 1303–04. Edward III's 1347 ordinance
    set 20; in practice there were about 21 mounted and more than 30 on foot. Edward IV cut them to 4.
  - **Pay:** 3d a day by about 1300, 4½d under late Edward III, 6d in war.
  - **Speed:** a routine ride was 20–25 miles a day (citing Hill, *The King's Messengers*, p. 108).
  - **Relays:** in 1482 relay riders posted every 20 miles carried letters "200 miles within two days".
  - URL: https://research-repository.st-andrews.ac.uk/bitstream/handle/10023/11066/JiazhuHuMPhilThesis.pdf
- **Hill's own figures:** 30–35 miles a day, and 45–60 when riding at night **[unverified]**.
- **Bursts:** Mortimer (secondary, read) gives these.
  - News of Edward I's death (7 July 1307, Burgh by Sands) reached London on 11 July, about 75 miles a day.
  - The messenger Faukes rode London to Avignon in 1343 in 7½ days, about 97 miles a day including the
    crossing.
  - In 1482 relays carried the Berwick news at 170 miles a day.
  - URL: https://slightlyintrepid.blogspot.com/2023/02/life-in-faster-lane.html
- **Who travelled how fast** (Hall, "Travel Speed over the Longue Durée", *ERHE* 2026, read). Boyer (1951)
  measured 45 journeys in 14th-century France:
  - people carrying news or on urgent errands: 41 miles a day (12 journeys);
  - individuals and small groups: 33;
  - others: 28;
  - elites with an entourage: 26.
  - Most journeys ran at 20–30 miles a day.
  - URL: https://gwern.net/doc/technology/2026-hall.pdf
- **Merchant letters, Datini archive 1382–1414.** Times from written to received [calc] are from the route
  metadata of the Datini project (https://github.com/docuracy/datini, `routes.geojson`; checked myself), with
  straight-line distances [calc]:

  | Route | Letters timed | Mean days | Range (days) | Effective km/day |
  |---|---|---|---|---|
  | Venice → Florence | 2,055 | 7.0 | 0–160 | 29 |
  | Rome → Florence | 387 | 9.0 | 0–35 | 26 |
  | Avignon → Barcelona | 1,681 | 11.4 | 0–160 | 31 |
  | Paris → Avignon | 23 | 16.1 | 8–26 | 36 |
  | Avignon → Florence | 2,108 | 23.1 | 0–164 | 22 |
  | Bruges → Barcelona | 993 | 29.2 | 0–156 | 38 |
  | Bruges → Florence | 177 | 34.4 | 4–62 | 30 |
  | Venice → Barcelona | 1,381 | 40.3 | 1–162 | 23 |
  | London → Florence | 123 | 55.0 | 10–134 | 22 |

  Winter (Dec–Feb) against summer (Jun–Aug), mean days: London→Florence 57.1 against 45.1; Bruges→Florence 36.3
  against 31.3; Barcelona→Pisa 32.4 against 24.6. Ordinary news therefore moved at about the speed of a royal
  messenger once waiting for the next courier is counted, with a long tail.
- **Uzzano's merchant handbook (c. 1442):** Bruges–Barcelona normally took 19–20 days. Spufford, *Handbook of
  Medieval Exchange*, via https://memdb.libraries.rutgers.edu/about-spufford-currency (read). The full Florence
  table (Paris 20–22, London 25–30) is **[unverified]**.
- **Venice (Braudel and Sardella, c. 1500):** normal letter times from Venice were 24 days to London and 43 to
  Lisbon, per J. H. Elliott's review of Braudel, read:
  https://www.nybooks.com/articles/1973/05/03/mediterranean-mysteries/. Its "eight days to Cairo" is surely an
  error. Sardella's full table was not reached.
- **Mamluk barid.**
  - Cairo citadel to Damascus took 4 days (7 before Baybars). From Cairo: Alexandria 1 day, Aleppo 5 (4 in an
    emergency).
  - Relay stations stood about every 25 km, on about 3,000 km of road. Provincial reports came twice a week.
  - Source: Karaduman 2024, citing al-Maqrizi and al-Qalqashandi:
    https://dergipark.org.tr/en/download/article-file/3618302 (read).
  - Çerçi gives Damascus–Cairo about 800 km in 3–4 days (about 200 km a day [calc]). He says the post collapsed
    early in the 15th century: https://dergipark.org.tr/en/download/article-file/30723 (read).
  - In 1300 the pigeon post had 1,900 birds, and beacons brought news of a Mongol raid to Cairo in 8 hours (Lunde,
    *Aramco World* 1976, a popular source, read).
- **Ottoman ulak** (Çerçi, undated handbook figures, read): couriers changing horses every 20–24 km rode
  Istanbul–Erzurum (1,224 km) in 5 days, about 245 km a day [calc]. Foot runners covered Istanbul–Edirne in 2
  days. No 15th-century series was found.
- **Cost:**
  - In the 14th century a Ragusa–Constantinople return trip took up to 30 days and paid 20–24 perperi, about
    10–12 ducats. In 1535 a run paid 20 ducats in summer and 25 in winter. Kittler, *Historical Journal* 2025:
    https://www.cambridge.org/core/product/084ECC49975A2AE8E47EA1D92EEA7954/core-reader (read).
  - In 1514 a courier was paid 40 ducats for a single Constantinople–Venice run (Palazzo, read).
  - The papal college of couriers numbered about 50 until the later 14th century, after which the popes used
    Italian merchant companies for distant mail. Schwarz 2005: https://books.openedition.org/efr/1226 (read).

### A2. By sea

- **England to Gascony:** the 1355 fleet sailed 9 September and reached Bordeaux 20 September (11 days). In 1346
  the fleet lay about two weeks off the Isle of Wight waiting for a wind, said to be the normal length of the whole
  Bordeaux voyage, then crossed to Normandy in a day (Wikipedia, citing Sumption and Rogers; read).
- **Constantinople to Venice:** a galley took 41 days in 1514 and reached Corfu in 20. The bailo's letters
  normally took about 30 days, and 40–90 in winter. Palazzo, via
  https://brewminate.com/the-venetian-news-network-in-the-early-sixteenth-century/ (read).
- **Venetian galley convoys:** the Alexandria convoy took about 3 months for the round trip, and the Flanders
  convoy about 8 (museum pages, read).

### A3. How long news of events took

| Event | News arrived | Delay | Source (read unless marked) |
|---|---|---|---|
| Edward II dies, Berkeley, 21 Sep 1327 | Edward III told 23 Sep | 2 d | Wikipedia |
| Edward I dies near Carlisle, 7 Jul 1307 | London 11 Jul | 4 d | Mortimer |
| John XXII elected, Lyon, 7 Aug 1316 | Bardi merchant tells Edward II at York 17 Aug; official letters 27 Sep | 10 d; 51 d [calc] | Jusserand, https://www.gutenberg.org/ebooks/58530.txt.utf-8 |
| Crécy, 26 Aug 1346 | Formal report to Parliament 13 Sep | 18 d [calc] | Wikipedia |
| Towton, 29 Mar 1461 | Newsletter dated 4 Apr | 6 d | Wikipedia |
| Bosworth, 22 Aug 1485 | York council memorandum 23 Aug | 1 d | Wikipedia |
| Agincourt, 25 Oct 1415 | London 29 Oct | 4 d | **[unverified]** |
| Nicopolis, 25 Sep 1396 | Rumours in Paris early Dec; Venice 16 Dec; herald in Paris 25 Dec | 67–91 d [calc] | Wikipedia, citing Tuchman |
| Constantinople falls, 29 May 1453 | Read in the Venetian Senate 29 Jun | 31 d | Bisaha, https://www.vassar.edu/sites/default/files/2026-04/Bisaha-Reactions-to-the-Fall-of-Constantinople.doc |
| Chaldiran, 23 Aug 1514 | Venice via Ragusa | 69 d | Palazzo |

Inside a realm, news took 1–18 days. Between courts across Europe it took 1–3 months. Unofficial merchant news
often beat the official letter (1316: by 41 days [calc]).

### A4. Rumours and false news

These are recurrent, not rare.
- In Paris in 1396, people spreading rumours about Nicopolis were jailed in the Châtelet.
- In 1514 Rome recorded a battle "that probably never took place", and false reports of an Ottoman retreat ran for
  three months (Palazzo).
- Dead kings were reported alive:
  - Edward II's supposed survival was used to trap the Earl of Kent, executed 19 March 1330.
  - A pretender called "William the Welshman" appeared in 1338.
  - A false Richard II was kept at Stirling until 1419, and Richard was reburied in 1413 partly to end the rumours
    (Wikipedia, read).
- No rate of false reports per event was found.

### A5. Itinerant kings and fixed capitals

- **Moves per year** (Hall, "Itinerant Kings", working paper 2026,
  https://jacobrhall.github.io/assets/documents/Hall_JMP_ItinerantKings.pdf; read by an assistant, the PDF too
  large for me to fetch):
  - English kings 1199–1547 averaged 62 moves a year; John about 220.
  - Edward III made 94 a year under Mortimer's regency and 116 in his first years of personal rule.
  - Henry III spent 44% of his minority at Westminster but 26% in 1228–34.
- **Size and speed:**
  - The household was 425 staff, with an entourage of at least 500.
  - It travelled with 10–20 carts (12 in 1285–86).
  - Edward II's stables in 1323 had 85 grooms and 32 carters (Baker 2021,
    https://medievalwarhorse.exeter.ac.uk/?p=448).
  - With the baggage Edward III averaged 15 miles a day (maximum 47); without it, 24 (maximum 83). Hall 2026, read.
- **Fixed institutions:**
  - England: the Exchequer and Common Pleas sat at Westminster; Chancery left the court by about 1280; King's
    Bench settled in 1318. Kings themselves kept moving until Henry VIII.
  - French kings stayed itinerant until the Bourbons (Hall).
  - Charles IV, the Catholic Monarchs and Alfonso V were not found **[unverified]**.
  - Charles V (emperor) spent about a quarter of his reign on the road (Wikipedia, citing Parker).

### A6. Chanceries and local officials

- **Chancery output:**
  - English chancery wax rose from about 3 lb a week in the late 1220s to over 30 lb by the late 1260s, per
    Carpenter reporting Clanchy (read).
  - John XXII's common letters number about 64,000 for 1316–34, roughly 3,500 a year **[calc; the total is
    unverified]**.
  - There were about 38,000 English pardons in the 14th century **[unverified]**.
- **Brittany's ducal sénéchaux, c. 1230–1306:**
  - Of 79, 40 are attested for a single year; of 31 with known origins, 15 came from outside the district.
  - Pay was £20–50. *Aux origines de l'État breton*, ch. IX: https://books.openedition.org/pur/298341 (read).
- **Royal baillis and enquêteurs:** France had 29 royal baillis and sénéchaux in 1285 **[unverified]**.
  Louis IX's 1254 ordinance kept officials in their district for 40 days after leaving office, to answer
  complaints **[unverified]**.
- **English sheriffs:** annual from 1258 (Wikipedia). The general eyre lapsed after 1294 **[unverified]**.
- **Ottoman sanjak of Teke:**
  - 36 sanjak-beys in 1502–1601, and 23 in 1557–93 (about 1.6 years each [calc]). Armağan 2011:
    https://dergipark.org.tr/tr/download/article-file/649028 (read).
  - A timariot lost his grant after 7 years without service (Wikipedia).
- **Castilian corregidores:**
  - By law they served one year plus one; in practice many served long (Diago Hernando, read).
  - There were about 82–84 permanent posts by 1500–16 (Spanish Wikipedia).

### A7. Commanders and their instructions

- **An indenture:** Sir Thomas Tunstall's, 29 April 1415, for 6 men-at-arms and 18 archers for a year. Pay was 12d
  and 6d a day in France. Half the first quarter was paid at sealing, and the second quarter was secured by
  pledged jewels. The king took a third of gains and the great prisoners. Chapman's translation:
  https://blog.soton.ac.uk/humanitiesresearch/?p=333 (read).
- **Standing instructions were broad:**
  - Henry of Grosmont, lieutenant in Aquitaine from 13 March 1345, was told "if there is war, do the best you can".
    He won Bergerac and Auberoche on his own judgement.
  - The Black Prince sailed in 1355 with plenipotentiary powers.
  - Source: Wikipedia, citing Sumption, Rogers and Gribit; read.
- **Distant commanders decided operations; the court decided whether to fight at all.**

### A8. Lieutenants and viceroys

Mean tenures (Wikipedia lists, read; [calc]):

| Office | Period | Appointments | Mean tenure (years) |
|---|---|---|---|
| Chief governors of Ireland | 1340–1447 | 56 | 1.9 |
| Seneschals of Gascony | 1302–30 | 23 | 1.3 |
| Seneschals of Gascony | 1331–1453 | 29 | 4.2 |
| Viceroys of Sicily | 1416–43 | 12 | 2.25 |
| Viceroys of Sicily | 1443–1517 | 12 | 6.2 |
| Dukes of Crete | 1344–62 | 10 | 1.7 |

- Turnover was fast in crises and long once a man was trusted.
- **Slow to take up post:**
  - Lionel was appointed to Ireland on 1 July 1361 and landed in September.
  - Richard of York was appointed on 30 July 1447 and left in June 1449.
- **Unpaid:** in 1440 York was promised £20,000 a year in France; the crown owed him £38,666 by the mid-1440s.

### A9. Summons and lead times

- **Notice:** Magna Carta c. 14 required at least 40 days' notice of a summons
  (https://avalon.law.yale.edu/medieval/magna.asp, read).
- **Parliament** sat on average 47 days a year, with none in 69 of the 214 years 1295–1509 (Van Zanden et al.,
  via Hall).
- **Expeditions**, from decision to landing [calc]:
  - 1415: indentures sealed 29 April, muster set for 1 July, landing 13 August (106 days).
  - 1346: the fleet was first called for 1 March, then postponed twice; the king landed 12 July (4.3 months).
  - 1345: Derby was appointed in March and reached Bordeaux on 9 August.
  - 1355: the council decided in April and the fleet sailed 9 September.
  - 1526 (Ottoman, a later benchmark): Suleiman left Istanbul on 16 April and fought at Mohács on 29 August.
  - Sources: Wikipedia and Medieval Soldier, read.

## Part B: contested rule

### B1. Rates

- **Kokkonen and Sundell 2014** ("Delivering Stability", *APSR* 108; https://gup.ub.gu.se/file/135245, read).
  961 monarchs, 1000–1800:
  - Deposed: 16% under primogeniture, 49% under election, 57% under agnatic seniority. Their "deposed" includes
    murder by domestic actors and death in civil war.
  - Mean tenure: 21.6, 12.4 and 9.1 years.
  - Hazard ratios: a predecessor who was deposed, 1.8; being succeeded by a son, 0.20; a parliament, 0.50.
- **Kokkonen and Sundell 2017** ("The King is Dead", QoG WP 2017:9;
  https://www.gu.se/sites/default/files/2020-05/2017_9_Kokkonen_Sundell.pdf; checked myself in the text). 28
  states, 13,575 country-years:
  - Rulers were deposed or murdered in 1.4% of years (0.7% under primogeniture, 2.8% otherwise).
  - A civil war began in 2.9% of years and was under way in 16%.
  - In the year of a natural death, a civil war began in 5.1% of cases under primogeniture and 17.7% otherwise. The
    model gives a rise from 2.7% to 6.3% and 14.9%.
  - With primogeniture, 3.2% with a living son and 8.4% without; otherwise 14.1% and 21.9%.
  - Pooled, 9.5% of natural-death successions started a civil war that year [calc].
- **Eisner 2011** ("Killing Kings", *BJC* 51; abstract and press release read,
  https://www.cam.ac.uk/research/news/killing-kings):
  - 1,513 monarchs: 22% died violently and 15% were murdered.
  - Murder ran at 1.1 per 100 ruler-years in the 11th century and 0.19 in the 18th.
  - Murdering a predecessor raised the next ruler's risk.

### B2. Events 1300–1500

Sixteen realms, about 173 reigns and 31.5 realm-centuries [calc]. The list was compiled from standard dates,
partly from memory **[unverified where not linked]**; the counts are ±20% by coding choice.

**Depositions, usurpations and domestic regicides (43):**

| Realm | Count | Cases |
|---|---|---|
| England | 7 | 1327, 1399, 1461, 1470, 1471, 1483, 1485 |
| Sweden | 7 | 1318, 1364, 1389, Karl Knutsson ×3 |
| Byzantium | 6 | 1328, 1341–47, 1354, 1376, 1379, 1390 |
| Hungary | 4 | 1385–86, 1386, 1440, 1490 |
| Bohemia | 4 | 1306, 1310, 1402, 1419 |
| Denmark | 3 | 1326, 1329, 1439 |
| Scotland | 3 | 1332, 1437, 1488 |
| Ottomans | 3 | Süleyman 1411, Musa 1413, Mustafa 1422 |
| Naples | 2 | 1382, 1386 |
| Empire | 2 | 1308 murder; 1400 deposition |
| Castile | 1 | 1369 |
| Portugal | 1 | 1385 |
| France, Aragon, Navarre, Poland | 0 | |

- That is 0.25 per reign and 1.4 per realm-century, about 1.4% a year, which matches Kokkonen and Sundell's 1.4%.
- The realms fall into two clusters: France, Iberia and Poland at 0–0.5 per century; England, Sweden and Byzantium
  at about 3–3.5.

**Civil wars over the crown (55),** for example:
- Castile 1366–69, 1465–68, 1475–79
- Portugal 1383–85
- Aragon 1410–12 (Caspe), 1462–72
- Navarre 1451–55
- Scotland 1332–56
- Naples 1380–82, 1386–99, 1435–42
- Hungary 1301–10, 1440–44
- Empire 1314–25
- Byzantium 1321–28, 1341–47, 1352–57
- Ottomans 1402–13, 1481
- France 1411–35
- England 1459–64, 1469–71, 1483–85
- the Golden Horde's "Great Troubles", at least 24 khans in 1360–80 (an outlier, excluded from the rates)

That gives 1.75 per realm-century, and about 15% of successions followed by war within 3 years [calc].

### B3. What made a king vulnerable

- **Measured:** a deposed predecessor; no son; no primogeniture; older age at accession (K&S).
- **Qualitative:**
  - Favourites: Gaveston, the Despensers, de Vere, Álvaro de Luna (executed 1453).
  - Madness: Charles VI from 1392.
  - Defeat, captivity and tax demands.
  - Doubtful paternity: the rebels' charge against Henry IV of Castile over Juana.
  - A rival with royal blood and lands: Bolingbroke 1399, York 1460.
  - Kings who were adult, had sons and won wars were rarely touched.

### B4. Who backed claimants

- **Castile 1366–69:** England, Navarre, Portugal and Granada backed Pedro, who promised lands at Libourne and
  then defaulted. France and Aragon backed Henry, with Du Guesclin's companies. Henry then bought the magnates with
  about 50 grants of lordships and new titles (the *mercedes enriqueñas*; Spanish Wikipedia, read).
- **Warbeck:**
  - Charles VIII sheltered him until Étaples (1492).
  - Maximilian took him up in 1493.
  - Margaret of Burgundy paid for the landing at Deal in 1495.
  - James IV gave him a wife and an invasion in 1496.
- **Cem:** the Knights received 40,000 ducats a year from Bayezid II, and the Pope later 40,000–45,000
  (Wikipedia, read).
- **Naples:** Urban VI gave the kingdom to Charles of Durazzo.
- **Portugal 1385:** about 600 English troops.
- **Pattern:** a pretender was a cheap weapon against a rival. Backers paid in shelter and a few hundred or
  thousand men, and lords joined for land and office.

### B5. How the wars ended and how long they took

Of the 55 wars [calc]:
- **Length:** a mean of 5.9 years and a median of 4. 16% lasted a year or less, and 15% lasted 12 years or more.
- **A claimant or king killed:** 27%. This was England's pattern (6 of 7) and the Ottomans' (3 of 5), but only 14%
  elsewhere.
- **Settlement, joint rule, partition or marriage:** 29%. Examples: Caspe 1412, joint kingship 1325, Olomouc 1479,
  Alcáçovas 1479, the Kantakouzenos–Palaiologos marriage 1347, Tudor–York 1486, Jadwiga–Jogaila 1386.
- **A rival's natural death:** 5%.
- **Military decision with the loser exiled or captured:** the rest.

### B6. Losers' lands

- Henry VI reversed all 21 attainders, Edward IV 86 of 120 and Richard III 99 of 100. Henry VII attainted 138 and
  reversed only 46, "some conditional" (https://en.wikipedia.org/wiki/Attainder, citing Sommerville; read).
- Total: 252 of 379 reversed, 66% [calc].
- Henry VII's parliaments attainted 28, 28, 8, 1, 24 and 51 (Lander, *Historical Journal* 4, 1961, first page
  read).
- **Pattern:** forfeiture was the usual first step and restoration usual within a generation, except under a
  suspicious new dynasty.

### B7. Regencies and the fate of minors

Of about 26 minor accessions 1300–1500 **[unverified list]**:
- 3 were deposed or killed as minors: Edward V, Valdemar III and Wenceslaus III [calc].
- About 9 saw a civil or regency war during the minority.
- About 85% survived to rule.
- Examples: the Byzantine war of 1341–47 was a regency war; Portugal's Alfarrobeira (1449) killed the former
  regent; France 1392–1435 grew out of rival regencies for a mad king.

### B8. Female succession and invented rules

- **France:** the assembly of February 1317 declared that "women do not succeed". In 1328 a woman could not
  transmit a right she did not have. Salic law was first cited by Richard Lescot in 1358 (Wikipedia, read).
- **Women crowned "king":** Mary of Hungary (1382, deposed 1385–86) and Jadwiga of Poland (1384, after the
  Koszyce privileges).
- **Heiresses who lost:** Beatriz in Portugal 1383–85; Juana in Castile 1475–79; Charlotte in Cyprus in the 1460s.
- **Rough rate:** of about 14 female successions or claims, about 10 were contested by force **[unverified]
  [calc]**.

## Gaps

- Braudel's full Sardella table.
- Hill's London–Bordeaux and London–Dublin times.
- Renouard on papal mail.
- Silverstein on the barid.
- 15th-century Ottoman courier times.
- Charles IV's and the Catholic Monarchs' itineraries.
- Chancery letters a year.
- Kadi and tahrir intervals.
- Eisner's per-century table.
- Lander's grand totals.
- Effect sizes for minor and female heirs (Acharya and Lee; Dube and Harish).

## Modelling notes

1. **Couriers.** 35 km a day routine, about 66 km a day express, 150–250 km a day on a relay post. Merchant news
   is about 0.8 of courier speed, with a long tail (slowest about 2.5 × mean). Winter costs about 25% on land and
   about 2× at sea.
2. **The court** moves at about 24 km a day. An active king moves 60–120 times a year.
3. **Successions.** Use primogeniture against other laws, and a living son, as the main switches. Targets: about
   5% of successions start a war under primogeniture with a son, 8% without, 15–22% otherwise. Deposition is
   about 0.7% a year under primogeniture and 2.8% otherwise. Raise the risk after a deposition (×1.8).
4. **Civil wars.** Median 4 years. About a quarter end with a claimant's death; about 30% by settlement or
   marriage.
5. **Attainders.** About two thirds reversed within a generation; fewer under a new, insecure dynasty.
