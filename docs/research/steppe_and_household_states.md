# Steppe polities and household states: research for `hordes_households.md` (RD7, PLAN.md §5.9)

Web search was exhausted, so pages were fetched by direct URL (mostly Wikipedia, which cites Ágoston, Subtelny,
Davies, Khodarkovsky, Worringer and Athar Ali). A figure followed by a URL was read on that page. Figures attributed
to a book with no URL are from memory and marked **[unverified]**; my arithmetic is marked **[calc]**. Money uses the
project unit, 1 gold = £35 of 1340. I take £1 ≈ 300 g of fine silver, so 1 gold ≈ 10.5 kg of silver ≈ 250 ducats or
dinars **[calc, unverified weights]**.

## Parameters

| parameter | suggested value | plausible range | unit | source | confidence |
|---|---|---|---|---|---|
| `herd_per_person` | 15 | 10–25 | sheep units (horse 7, cow 6, camel 5) per person, a quarter of food from grain | [calc] A1 | low |
| `steppe_density` | 1.0 | 0.3–2 | people per km² | Mongolia 1918 ≈ 0.4 [unverified, calc] | medium-low |
| `pasture_density` steppe / mountain / desert | 18 / 8 / 3 | 10–30 / 4–12 / 1–5 | sheep units per km² | [calc, unverified] | low |
| `herd_growth` | 0.3 | 0.15–0.35 | yearly logistic rate, net of normal offtake | [unverified] | low |
| `dzud_interval` | 10 | 7–15 | years between severe die-offs | Mongolia 1944–2024 [calc] | medium (modern) |
| `dzud_loss` | 0.2 regional, 0.5+ local | 0.1–0.3; 0.3–1 | share of stock | Dzud page | medium |
| `grain_share_pastoral` | 0.25 | 0.15–0.4 | share of herders' food from farms | Khazanov [unverified] | low |
| `mobilisable_pastoral` | 0.2 | 0.12–0.25 | share of people who can ride to war (farmers: 0.01–0.03) | 1206 decimal army [unverified, calc] | medium |
| `horses_per_rider` | 3 | 2–5 | horses | Mongol military page | medium |
| `raid_speed` | 40 | 30–60 | km a day (settled armies about 19) | [unverified] | low |
| `vykhod` | 6,000 | 5,000–7,000 (1380–1472), ~1,000 after 1480 | rubles a year, all Rus; ≈100 gold [calc] | Golden Horde page | medium |
| `crimean_raids_per_decade` | 6 → 15 | 6.3 (1450–1586), 14.6 (1600–47) | recorded raids | Subtelny [calc] | medium |
| `captives_per_raid` | 3,000 | 300–40,000 | people | Subtelny, Davies | medium |
| `captives_1500_1700` | 2 M | 1.5–3 M | Poland-Lithuania and Muscovy | raids and Crimean pages | medium |
| `caffa_sales` | 20,000 | 10,000–30,000 | slaves a year, 1570s | İnalcık 1979 | medium |
| `captive_price` | 0.1 | 0.05–0.3 | gold a head (15–20 gold pieces in a 1605–18 glut) | Nogai page [calc] | low |
| `slaves_to_egypt` | 2,000 | 1,000–3,000 | a year, mostly boys | Black Sea trade page | medium-low |
| `khans_1359_1381` | 27 | 24–28 | Golden Horde khans in 23 years, at least 8 killed | list of khans [calc] | medium |
| `unified_steppe_span` | 100 | 80–130 | years before a lasting split | [calc] A3 | medium |
| Russian lines | Great Abatis 1566; Belgorod 1635–54 (800 km, 27 forts); Izium 1679–80; Ukrainian 1731–42 | – | – | Abatis and Belgorod pages | medium |
| `mamluks_royal` | 4,000 → 10,000 (1293) → 2,000 (1316) | 2,000–12,000 | men | Mamluk Sultanate page | medium |
| `mamluk_price` | 0.4 | 0.15–0.6 | gold a boy (40–150 dinars); 8–10 years' training | Ayalon [unverified, calc] | low |
| `rawk_1315` | sultan 10, army 14 | – | of Egypt's 24 qirats | Sato [unverified] | medium-low |
| `mamluk_reign` / violent end | 5.4 / 0.73 | 0.65–0.8 | mean years per sultan / share deposed, killed or lost | [calc, dates unverified] | medium |
| Ottoman revenue 1527–28 | crown 0.51, assigned 0.37, waqf 0.12 | assigned 0.37–0.50 | share of revenue | Barkan via Tekgül | high |
| timar classes | < 20,000; zeamet to 100,000; has above | – | akçe a year | Timar page | high |
| `cebelu_per` | 3,000 | 3,000–5,000 | akçe per armed retainer | Sipahi page | medium |
| janissaries | <1,000 (1400); 6,000 (1475); 8,407 (1530); 13,599 (1574); 37,627 (1609); ≈50,000 (1670) [calc]; 67,729 (1699) | – | paper strength | Ágoston via the Janissary page | high |
| janissary pay | 3 | 2–8 | akçe a day at entry (3–6 akçe ≈ 0.08–0.15 gold a year) [calc] | Janissary page | medium |
| devshirme | every 3–7 years, 1 boy per 40 households, ended 1638–1703 | 1,000–3,000 boys a year [unverified] | – | Devshirme page | medium |
| `malikane_muaccele` | 4 | 2–8 | years of profit paid down for a life farm (1695) | Genç [unverified] | low |
| Mughal jagir / khalisa | 0.8 / 0.05–0.25 | – | share of assessed revenue; jagirs moved every 2–4 years | Mansabdar page | medium |

## A. Steppe polities

### A1. The pastoral economy

- **Herds per person [calc].** A person needs about 0.75 M kcal a year. A herd of 100 sheep units gives about 20
  animals a year (0.9 M kcal) and the surplus milk of about 40 ewes (2 M kcal), enough for about 4 people. That is 25
  units per person on animal food alone, or about 15 if a quarter of the food is grain. Modern Mongolia treats
  households with fewer than 100–200 head as non-viable **[unverified]**.
- **Density.** About 1 person per km² of steppe (0.3–2), against 20–40 in farmed Europe.
- **Dzud.** Severe dzuds struck Mongolia about once a decade in 1944–2024 and killed 10–25% of the national stock:
  about 7 M head in 1944, 8 M (17%) in 2009–10, and 7.1 M in 2023–24. In Uvs in 2010, 9,000 families lost all their
  animals and 33,000 lost half (https://en.wikipedia.org/wiki/Dzud). There is no medieval series. At a net growth
  of 0.3 a year, a herd that loses 40% takes about 6 years to recover [calc].
- **Non-autarky.** Grain, cloth and metal came from farmers by trade, tribute or raid (Khazanov, *Nomads and the
  Outside World*). Barfield's "outer frontier strategy" (*The Perilous Frontier*) extorted tribute and trade without
  conquest, and tribute held a steppe polity together because it was redistributed (Di Cosmo) **[unverified]**.
- **Exports.** Animals and slaves. The Nogai sent 20,000 horses to Moscow in 1555
  (https://en.wikipedia.org/wiki/Nogai_Horde).
- **Seasons** **[unverified]**. The Volga hordes wintered in the south and summered hundreds of km north. Ibn
  Battuta saw Özbeg's camp move as a town on wagons in 1332–33. Turcomans moved 20–150 km between winter and summer
  pastures in the mountains.

### A2. Tribute and raid as revenue

- **The Rus tribute.** From the 14th century the grand prince of Moscow collected the *vykhod* in place of the
  khan's *basqaqs*. It was about 5,000–7,000 rubles a year in 1380–1472 and about 1,000 after 1480. Moscow withheld
  it in 1372–82 and 1396–1408 and inflated what it took from other princes
  (https://en.wikipedia.org/wiki/Golden_Horde). That is about 100 gold a year [calc], small against output.
  Halperin and Ostrowski stress that collecting it enriched the collectors **[unverified]**.
- **Patents (yarlik).** After Tver's rising of 1327 Özbeg backed Moscow. The patent went first to Alexander of
  Suzdal, then to Ivan I. Mikhail of Tver was executed at the Horde in 1318, and Dmitry of Tver killed Yury of Moscow
  there in 1322. Church land was exempt by a yarlik of 1267 (Golden Horde page). The khans moved the patent between
  rivals who bid in tribute.
- **Raids** (https://en.wikipedia.org/wiki/Crimean%E2%80%93Nogai_slave_raids_in_Eastern_Europe):
  - 86 raids are recorded in 1450–1586 and 70 in 1600–47 (Subtelny), about 6 and 15 a decade [calc].
  - The average raid took about 3,000 captives and the largest about 30,000. 1676 took 40,000 (Davies), and claims
    for 1571 reach 150,000.
  - Poland-Lithuania lost about 20,000 people a year, up to 1 M in 1474–1694 (Baranowski), and Muscovy
    150,000–200,000 in 1600–50 (Khodarkovsky).
  - About 2 M were taken in 1500–1700 (https://en.wikipedia.org/wiki/Crimean_Khanate).
  - A third of Podolia's villages were devastated or abandoned in 1578–83.
- **Markets.** About 20,000 slaves a year were sold at Caffa in the 1570s (İnalcık). The price fell to 15–20 gold
  pieces in 1605–18 (Nogai page). About 2,000 slaves a year, mostly boys, went to Egypt in the 14th–15th centuries,
  and Caffa registered only 300 in 1472 (https://en.wikipedia.org/wiki/Black_Sea_slave_trade). Edigü forbade selling
  Horde subjects abroad, so 15th-century recruits were Circassian (Golden Horde page).
- **Paying to avoid raids.** Muscovy and Poland-Lithuania sent yearly "gifts" to the khan until 1700. Novosel'skii
  puts Muscovy's gifts and ransoms in 1613–50 at about 1 M rubles **[unverified]**, in the same years it was building
  the Belgorod line.

### A3. Cohesion and fission

- **Composition.** A horde was a set of *uluses* under begs, each with its own pastures. Four great clans, the
  *qarachi begs* (Shirin, Barin, Arghin and Qipchaq in Crimea), endorsed and checked the khan
  (Crimean Khanate page). Only Chinggisids could be khan, so strongmen ruled through puppets: Mamai, Edigü, and Timur
  as son-in-law (*güregen*) (Manz **[unverified]**).
- **Succession by fight.** Any male Chinggisid could claim. Tini Beg was killed by his brother in 1342; Berdi Beg
  probably killed his father in 1357 **[unverified]**.
- **The Great Troubles.** In 1359–81 about 27 khans reigned, often several at once in different parts, and at least
  8 were killed (https://en.wikipedia.org/wiki/List_of_khans_of_the_Golden_Horde) [calc]. Lithuania took Kiev
  (1363), and Moscow beat Mamai (1378, 1380). Tokhtamysh reunited the Horde in 1381, and Timur broke him in 1391 and
  1395.
- **Plague.** Plague reached Sarai, Urgench and Azaq by 1346, and the northern trade route had partly collapsed by
  the 1350s (Golden Horde page). Schamiloglu ties it to the troubles **[unverified]**.
- **Break-up.** Sibir (1405), the Uzbeks (1428), Kazan (1438–45), Crimea (1441–49), the Nogai (1440s), the Kazakhs
  (1458–70s), Astrakhan (1466); the Crimeans sacked Sarai in 1502 (Golden Horde page).
- **Span [calc].** Unified steppe polities lasted 80–130 years before a lasting split: the Ilkhanate 1256–1335,
  the Chagatai khanate to 1347, the Golden Horde about 1240–1359, Timur's empire 1370–1405/47, and the Turcoman
  confederations (Qara Qoyunlu 1375–1468, Aq Qoyunlu 1378–1503). This is close to Ibn Khaldun's three generations of
  40 years: cohesion (*asabiyya*) is strongest among conquering outsiders and dissolves in cities into luxury and
  faction (https://en.wikipedia.org/wiki/Asabiyyah). Turchin (*Historical Dynamics*) formalised the cycle and found
  mega-empires forming on the steppe frontier; his measured durations are **[unverified]**.

### A4. Military effect and the closing of the steppe

- **Numbers.** Every man of a tent rode: in 1206, 95 *minggans* for perhaps 0.7–1 M people, about one man in 8–10
  **[unverified, calc]**. Claims of 300,000 riders (Özbeg; the Nogai in 1551) are inflated. Real raids were
  2,000–20,000 strong (8,000 Nogai in 1594), and great campaigns, such as Moscow in 1571, 40,000–100,000 (Nogai
  page).
- **Mobility.** Three or four horses a man
  (https://en.wikipedia.org/wiki/Mongol_military_tactics_and_organization), fed on grass and the herds, so there
  were no stores and settled armies were outrun. Raiders followed watershed trails. Laden with captives on the way
  home, they could be caught.
- **What stopped them.** Forest, marsh, winter away from their own pasture, fortresses, and guns behind wagons. Guns
  and a wagon laager won at Otlukbeli (1473), Chaldiran (1514) and Marj Dabiq (1516), and the *gulyai-gorod* at
  Molodi (1572). Siege guns took Kazan (1552) **[unverified details]**.
- **Lines.** The Great Abatis was "nominally completed in 1566", with 35,000 militia a year (65,000 called up by
  another count). The army at Tula grew from 6,279 (1616) to 17,005 (1636)
  (https://en.wikipedia.org/wiki/Great_Abatis_Line). The Belgorod line (1635–54) ran about 800 km with 27 forts,
  300 km further south, and pushed raids that had reached the Oka in the 1630s hundreds of km south
  (https://ru.wikipedia.org/wiki/Белгородская_черта). Simbirsk (about 1648–54), Izium (1679–80), the Ukrainian line
  (1731–42) and Orenburg (from about 1736) followed. Settlers ploughed behind each line, so pasture shrank.
- **Kalmyks.** They came to the Volga in 1630. As settlement took their pasture, about 170,000 people with perhaps 6 M
  animals left in 1771, and about 70,000 reached Dzungaria (https://en.wikipedia.org/wiki/Kalmyk_Khanate).

## B. Household states

### B1. The Mamluk sultanate

- **Numbers.** Baybars bought about 4,000 mamluks, Qalawun 6,000–7,000, and there were about 10,000 by 1293.
  Al-Nasir Muhammad's purges cut them to 2,000 by 1316, and Barquq bought about 5,000 Circassians. At Giza in 1517
  there were about 4,000 horse and 8,000 foot (https://en.wikipedia.org/wiki/Mamluk_Sultanate). Ayalon counts 24 emirs
  of a hundred, about 40 of forty and more of ten, plus the free *halqa* **[unverified]**. Sons could not inherit
  rank (https://en.wikipedia.org/wiki/Mamluk).
- **Cohorts.** Boys of about 10–14 cost 40–150 dinars, trained for 8–10 years and were freed at graduation. Each
  sultan's purchases (*julban*) were his faction against older cohorts and dead sultans' "houses" (Ayalon, Levanoni
  **[unverified]**).
- **Iqta.** Iqtas were revenue rights in scattered villages, held by men living in Cairo, many of whom "had never
  even seen their estates" (Borsch, in `wages_rents_risings.md`). The surveys of 1298 and 1315 redistributed Egypt
  (Mamluk Sultanate page). After 1315 the sultan held 10 of 24 qirats and the army 14 (Sato **[unverified]**).
  Grants returned at death, promotion or disgrace; al-Nasir reassigned them wholesale in 1310, 1311 and 1316.
  Holders began **leasing** rights in 1337; leasing was common by 1343, and sales were taxed by 1347. Inal sold iqtas
  in 1453–61 (Mamluk Sultanate page).
- **The ruler [calc, dates from memory].** About 49 sultans reigned in 1250–1517, 5.4 years each on average, and
  about 73% were deposed, killed or lost to battle or execution. In the Burji period all five sons who succeeded
  their fathers (1421, 1438, 1453, 1461, 1496) were removed within two years, usually by the strongest emir.
- **After 1348.** Holders kept rents up by collective coercion. Real wages fell and output shrank 51–77% between 1315
  and 1517 (Borsch, in `wages_rents_risings.md`).
- **Waqf.** Emirs and sultans bought land from the treasury and endowed it, so that their families kept an income
  beyond confiscation. By 1517 endowments may have covered a quarter to a half of the land **[unverified]**.

### B2. The Ottomans

- **Revenue split, 1527–28.** 49.8% came from assignments (*dirlik*: timar, zeamet, has), 39.9% from crown land and
  10.3% from endowments. With Egypt included, the crown's share was 51% and the assignments' 37% (Barkan via Tekgül,
  https://repository.bilkent.edu.tr/server/api/core/bitstreams/58bacaa3-e976-4f53-9580-c4dd57af30e0/content).
- **The timar.** A timar yielded under 20,000 akçe a year (https://en.wikipedia.org/wiki/Timar). The holder brought
  one armed retainer (*cebelü*) at 3,040 akçe and ten at 50,762 (https://en.wikipedia.org/wiki/Sipahi). Timars were
  not hereditary: a son who served could get one, and a holder lost his grant after seven years without service.
  There were 10,000–15,000 timariots in the 1430s and a claimed 39,000 in 1475 (Worringer). After about 1600,
  inflation eroded the fixed values, service was commuted for cash, and vacated timars went to the crown's domain to
  be farmed. By the late 17th century, timars passed from father to son (Fodor).
- **The kapıkulu.** Janissaries (Ágoston's paper strengths) numbered 7,841 in 1484, 13,599 in 1574, 37,627 in 1609,
  51,047 in 1654 and 67,729 in 1699. Entry pay was 3 akçe a day (https://en.wikipedia.org/wiki/Janissary). A
  janissary cost about as much as an English foot archer, but all year [calc]. They first revolted over pay in 1449;
  each sultan paid an accession donative from 1451; they could marry from 1566. They killed Osman II in 1622 and
  deposed Ahmed III in 1730.
- **Devshirme.** Christian boys of 8–20 were taken every 3–7 years, one per 40 households, excluding only sons and
  the cities. Muslims were admitted from 1594, the levy faded by 1638–48, and a 1703 revival was resisted
  (https://en.wikipedia.org/wiki/Devshirme).
- **Succession.** Sons governed provinces and raced for the throne (1402–13, 1481–82, 1511–12), and the winner killed
  his brothers. In 1617 a brother succeeded; deposed in 1618, he was the first prince in the cage (*kafes*), and
  seniority held after 1687 (https://en.wikipedia.org/wiki/Kafes). In 1324–1603, about 13 sultans reigned about 21
  years each, with one forced abdication (1512). In 1603–1730 there were 10 sultans and 7 depositions [calc].
- **Interpretations** **[unverified]**:
  - Kunt: after 1550 governors ruled through their own households (*kapı*).
  - Barkey: the state bought off bandit leaders by making them governors.
  - Tezcan: after 1580 the janissaries and *ulema* limited the sultan.
  - Darling: tax collection was negotiated.
- **Tax farms.** *İltizam* contracts, usually for a year, spread from the 15th century
  (https://en.wikipedia.org/wiki/Iltizam). The *malikâne* (1695) was a farm for life bought with a down payment
  (https://en.wikipedia.org/wiki/Malikane) of about 2–8 years' profit (Genç **[unverified]**).
- **Autonomous provinces** **[unverified dates]**. Algiers was ruled by deys chosen by the janissaries (1671),
  Tunis by the Husaynids (1705), Tripoli by the Karamanlis (1711) and Baghdad by mamluk pashas (1747–1831). In Egypt
  the beys deposed at least 34 governors in 1688–1755 (Mamluk Sultanate page). The notables (*ayans*) grew out of
  tax farms and militias.
- **Confiscation.** Office-holders were the sultan's slaves (*kul*), so their estates could be seized (*müsadere*).
  Endowment was the escape **[unverified]**.

### B3. Delhi, the Safavids, the Mughals (outline)

- **Delhi** (https://en.wikipedia.org/wiki/Iqta%27). Alauddin rotated holders (*muqtis*), and Muhammad bin Tughluq
  (1325–51) paid troops in cash. Firuz Shah (1351–88) made assignments **hereditary**, and the sultanate broke up:
  Bengal and the Bahmanis by 1347, Jaunpur, Malwa and Gujarat by 1407, and Timur sacked Delhi in 1398 **[unverified
  dates]**.
- **The Safavids** **[unverified]**. The Qizilbash tribes made and unmade shahs (1524–36, 1576–88). Abbas I built
  corps of Caucasian slaves (*ghulams*) and musketeers and turned tribal provinces into crown land, swapping one
  kingmaker for another (*Slaves of the Shah*).
- **The Mughals.** In 1595, 1,823 mansabdars commanded at least 141,053 men. Assignments (*jagirs*) took about 80%
  of revenue and crown land 5–25%. Jagirs moved every 2–4 years (Sehwan 17 times in 1591–1634), and estates were
  escheated case by case (https://en.wikipedia.org/wiki/Mansabdar).

### B4. Strength and failure

- **Strength [calc].** In 1527 the sultan disposed of the crown's 51% outright and could reassign the timariots'
  37%: about 0.85 of the state's take. A France-like crown of 1337 had a fifth of the surplus or less, and none of it
  revocable. Karaman and Pamuk (2010) find Ottoman central revenue per head comparable with France's in the 1500s but
  falling behind after 1650 **[unverified]**.
- **Failure modes and their pressures.**
  1. Cash: salaried infantry, guns, long wars and inflation, so vacated grants were farmed, then farmed for life, and
     the farmers became notables.
  2. A weak centre (minors, depositions): sons kept grants (Firuz; late timars).
  3. Distance and a governor's own household: the governorship turned hereditary.
  4. Household factions: soldiers made rulers.

## C. Subjects and tribes

- **Protected peoples.** Christians and Jews paid a poll tax (*jizya*) in three classes (48/24/12 dirhams under
  Hanafi law **[unverified]**) and ran their own communities. Conversion cost the treasury the poll tax. Copts were
  purged from office at least nine times (Mamluk Sultanate page). The Horde exempted the Rus church from tribute.
- **Tribes** **[unverified]**. The Mamluks paid Syrian Bedouin with iqtas to guard the desert and fought Upper Egypt
  risings (1353, 1401–13). The Ottomans paid the Hajj Bedouin, left Kurdish emirates hereditary after 1515, and
  organised *yörük* nomads into units (*ocak*) of 25–30 men that each sent a few to war in turn. The Nogai declared
  themselves vassals of whoever paid (Nogai page).

## Modelling notes

1. Herds are a stock: a bad winter destroys capital, and poverty is a reason to raid.
2. Count steppe men by tents: 10–20% of the people against a kingdom's 0.2–0.7%. A horde is militarily large and
   fiscally tiny.
3. Price tribute against raiding. The payer compares it with expected losses plus the cost of defence; the horde
   with net raid profit.
4. Plunder feeds cohesion and succession spends it. Lasting splits come in 80–130 years.
5. In a household state the register is the land law: grants are revocable, scattered and rotated, and holders'
   sons are outsiders. No landed nobility forms until grants become hereditary or farms.
6. The household is a voter with arms: it made about three Mamluk sultans in four.
7. Endowment escapes confiscation and permanently takes land out of the register.

**Not verified:** Mamluk counts, prices, qirat shares and the list of sultans; timariots after 1475; devshirme
volumes; malikâne multiples; Delhi and Safavid details; herd and density figures; raid speed; the 1613–50 payments.
Next reads: Ayalon, Levanoni, Sato, Ágoston (*Guns for the Sultan*), Kołodziejczyk, Khodarkovsky, May.
