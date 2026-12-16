# Bureaucratic empires, 1337–1737: research for the bureaucracy design

Status: research for `docs/design/bureaucracy.md` (D-B). Web search was not available; numbers were checked by fetching
pages by direct URL (English, Chinese and Korean Wikipedia) in this session. Tags on every number: **S** read in the
cited page in this session; **C** calculated here from S numbers (or from S and U, said so); **U** from memory, not
checked in this session. Confidence: h, m, l. Wikipedia figures before 1800 are reconstructions; S means "the page
reports it", not that it is proven. Pages are cited by title (WP = en.wikipedia.org/wiki/<title>; zhWP, koWP).

## 0. Where these realms are on the game's map

Stage 1 of the earth world covers 25°W–75°E, 10°N–72°N (`docs/design/earth.md`, `worlds/earth/README.md`). Its
gazetteer has four regions: west, centre, east and south. **`east` is Poland, Lithuania, the Rus, the Golden Horde,
Hungary, the Balkans, Byzantium and the Caucasus**, not East Asia. The 319 gazetteer polities hold 138.3 million people
(141.7 million with unassigned land) between Iceland and the Indus [S, `history/polities.json`; C]. There is no Yuan,
Goryeo, Đại Việt or Japan in the data. China and Japan exist only as the off-map shore `china_japan` in
`ventures.md`. So everything below calibrates a stage-2 world and the fictional one. On the present map the
mechanisms touch realms that used parts of the machine: Byzantium (gazetteer: "salaried governors (kephalai)" and a
tax system [S]), the Mamluks (the cadastral *rawk* of 1313–25 [S, gazetteer]), Delhi (iqta assignments at will [S,
gazetteer]), Venice, the Italian podestà, French baillis and Castilian corregidores (§1.6).

## Parameters at a glance

| Parameter | Value | Range | Unit | Basis | Conf. |
|---|---|---|---|---|---|
| ranked civil officials per 1,000 people, China | 0.1 | 0.08–0.25 | per 1,000 | Ming 5,400–24,000 for 65–150 M; Qing ~20,000 for 150–225 M (§1.1) [C from S, U] | m |
| same, Đại Việt 1471 | 1.4 | 1–1.5 | per 1,000 | 5,300 officials, 3.7 M in 1490 (§1.1) [C] | m |
| clerks and runners per 1,000 | 2.5 | 0.7–5 | per 1,000 | Hucker ≥ 100,000 (Ming); ~500 per county of 100–200k (§1.1) [C] | m |
| people per county magistrate | 45,000 → 170,000 | 40k–200k | people | Ming 1393 ~1,385 counties; Qing 1,300 counties, 1750 (§1.2) [C] | m |
| magistrate's term in one post | 3 | 2–3 | years | WP Zhixian, Government of the Qing dynasty (§1.3) [S] | h |
| official's legal salary against real income | ×10–100 | – | ratio | zhWP 养廉银 (§1.4) [S] | m |
| meltage and customary surcharge on the land tax | 0.2 | 0.1–0.5 | share of quota | 1706, 1709 cases (§1.4) [S, C] | m |
| metropolitan graduates per triennial exam | 240–280 | 100–400 | men | Ming 24,536 in 89 exams; Qing 238.8 a sitting (§1.5) [C, S] | h |
| licentiates per head | 1/300 (1600) | 1/1,000–1/300 | – | WP Imperial examination (§1.5) [S] | m |
| provincial exam pass rate | 0.01 | 0.01–0.05 | – | WP Imperial examination (§1.5) [S] | m |
| registered ÷ real population, 200 years without a true recount | 0.4 | 0.3–0.5 | – | Ming 60 M registered, 150–175 M real c. 1600 (§3.2) [C] | m |
| central formal revenue per head, Qing | 0.21 | 0.2–0.24 | taels | 40.8 M taels (1725), 45.1 M (1753) (§3.6) [C] | m |
| same in silver | 8 | 7–9 | g | 1 tael ≈ 37.3 g [U h] | m |
| nominal revenue growth while population doubles, 1725–1812 | +13% | – | – | WP Economy of the Qing dynasty (§3.6) [S, C] | h |
| grain tribute to the capital | 4 M shi | – | a year | zhWP 漕运; WP Grand Canal (§3.5) [S] | h |
| men to run the tribute fleet | 121,500 | – | men | 11,775 barges, mid-15th c. (§3.5) [S] | m |
| state granary stock, Qing peak | 2.2–3.3 Mt | – | grain | WP Ever-normal granary (§5.1) [S] | m |
| same per head | 0.05–0.08 | – | years' food | [C, 75 kg a shi U] | l |
| garrison present ÷ rolls, Ming 16th c. | 0.28 | 0.02–0.3 | – | 845,000 of 3 M (§5.4) [S, C] | m |
| eunuchs, founding → fall | 100–400 → 100,000 | – | – | WP Government of the Ming dynasty (§6.4) [S] | m |
| from first great rising to the fall of a house | 17 | 15–20 | years | 1351–68, 1627–44 (§6.6) [S, C] | m |
| piracy under a sea ban | 13 | – | raids a year | 601 raids in Jiajing's reign, 1522–66 (§7.3) [S, C] | m |
| tribute missions, small close vassal | 2 | 0.3–4 | a year | Ryukyu 57 in 1372–98; Joseon 1 per 3 years under limits (§7.1) [S, C] | m |

## 1. Officials

### 1.1 How many

- **Ming.** "The core of the Censorate consisted of 110 Investigative Censors"; officials numbered "10,000 to 15,000",
  a sentence the page also reads as "decreased to only 5,400 at the beginning of the dynasty"; military officers
  "from 16,489 in 1392 to 100,000 in the early 17th century"; lesser functionaries "at least four times" the officials,
  "more than 100,000" by one estimate (Hucker) [S m, WP Government of the Ming dynasty]. Hucker counts about 24,000
  civil officials in the late Ming [U m]. Jinshi alive at any time: "approximately 2000 to 4000", about one in 10,000
  adult males [S m, WP Ming dynasty]. Per 1,000 people: 0.08 (5,400 for 65 M) to 0.16 (24,000 for 150 M) ranked
  officials; 0.7 clerks (100,000 for 150 M) [C].
- **Qing.** For the 18 provinces: 8 viceroys, 18 governors, 19 finance and 18 judicial commissioners, 92 circuit
  intendants, 185 prefects, "These 2,000 officials formed the ... principal officials"; "3,138 accessory officials";
  1,554 magistrates [S m, WP Government of the Qing dynasty; the counts are late-dynasty]. About 20,000 civil and
  7,000 military ranked posts [U m, Chang Chung-li]. Per 1,000 at 200 M: about 0.1 [C].
- **County staff.** A county of 100,000–200,000 had lesser staff (clerks, secretaries, runners, examiners, jailers)
  that "might be some 500 people" [S m, WP Zhixian]: 2.5–5 per 1,000 [C]. Runners' pay bought "only one meal" a day;
  they lived on fees [S m, WP Yamen]. Reed counts thousands of runners in 19th-century Ba county [U m].
- **Đại Việt.** In 1471 "more than 5,300 officials", half at court and half in the provinces; 13 provinces (dao);
  8,000 villages in the 1490 census, which counted 3.7 million people [S m, WP Lê Thánh Tông]. 1.4 per 1,000 [C]: ten
  times China's density.
- **Joseon.** 8 provinces from 1413; "about 330" local magistracies (gun, hyeon, mok, bu), magistrates ranked from
  jong-2 (governors) to jong-6 (hyeon-gam); local hereditary clerks (ajeon) staffed six offices under each [S m, koWP
  조선의 행정 구역]. At 5–10 M people [U l], 15,000–30,000 per magistrate [C l].
- **Europe, for comparison** (`state.md`): officials per 1,000 in France 0.25 (1515), 1.1 (1573), 2.0–2.3 (1665);
  English fiscal staff 0.5 (1690). The Chinese empire ran on about a tenth of France's ranked officials per head,
  with an unsalaried sub-bureaucracy as large as France's whole office corps [C].

### 1.2 Levels and the lowest unit

- **Ming.** "two metropolitan areas and thirteen provinces"; "a total of 1,385 counties" (another source: 159
  prefectures, 240 subprefectures, 1,144 counties); a county held "approximately 40,000 inhabitants"; courier stations
  "every 60–80 li" [S m, WP Government of the Ming dynasty]. 60.5 M registered in 1393 over 1,385 counties: 43,700 a
  county [C].
- **Qing.** 18 provinces, later 22 [S m]; a county system "遍及1300多个县" (more than 1,300 counties) [S m, zhWP
  常平仓]. "The number of counties remained roughly the same, with populations that could grow to perhaps 200,000"
  [S m, WP Zhixian]. 225 M (1750) over 1,300: 173,000 a county [C].
- **Below the county** no official served. Communities did the work: the *lijia* of 110 households (ten head
  households rotating yearly as *lizhang* over ten years, a hundred in ten *jia*), set up in the Yangzi basin in 1371
  and empire-wide in 1381 [S h, WP Hongwu Emperor; zhWP 黄册]; tax captains (*liangzhang*) abolished in 1382 and
  restored three years later [S m]. The *baojia* (10 households a *jia*, 100 a *bao* in the Ming; 10, 100, 1,000 in
  the Qing) for watch and mutual responsibility: Ming rules of 1548, optional; the Qing system was "on the whole
  ineffective" and "remained a formality" (Ju Dongzu) [S m, WP Baojia system].

### 1.3 Terms, rotation and avoidance

- **China.** "The maximum tenure for officials was nine years, and their superiors evaluated their abilities every three
  years"; clerks "graded every nine years" [S m, WP Government of the Ming dynasty]. Qing officials "were commonly
  rotated every three years under the law of avoidance" [S m, WP Government of the Qing dynasty]. Magistrates "were
  generally limited to two or three years in one post"; the Ming tightened the bar on serving in one's home district
  [S m, WP Zhixian]; "imperial law forbade a person from taking government office in his native province" [S m, WP
  Yamen]. Qing rule: not within 500 li of home, nor under a kinsman [U m]. The magistrate came as a stranger, often
  without the local speech, and depended on clerks and hired private secretaries ("many of them unassigned degree
  holders") [S m, WP Zhixian].
- **Korea.** *Sangpije*: officials barred from serving with kin in the same or a supervising office, and from regions
  of special local ties; enacted 1092, "often not well observed" in Goryeo; strict in Joseon, covering relatives to
  four degrees (paternal, maternal, wife's), often applied more widely [S m, koWP 상피제]. Joseon magistrates served
  1,800 days (900 where the magistrate had no family with him) [U m].
- **Ottomans** (`state.md`, research A8): governors about 1.5 years, lieutenants 2.5 [S via `state.md`].

### 1.4 Salaries against takings

- Ming salaries were "最薄" (the thinnest in history) [S m, zhWP 俸禄], "nominally in rice, according to their rank" [S
  m, WP Government of the Ming dynasty]; paid partly in paper money that lost 97–99% of its value (§4) [C]. Rank 1a 87
  shi a month, 7a 7.5, 9b 5 [U m].
- Qing: a magistrate's salary 3 taels a month [S m, zhWP 养廉银] (45 taels a year is the usual figure [U m]).
  *Yanglian* ("nourishing integrity") allowances from 1723 were "本薪的十倍到百倍" (ten to a hundred times the base
  salary); governor-general 10,000–20,000 taels, governor 10,000–15,000, finance commissioner 5,000–9,000 [S m,
  late-Qing figures].
- What they took before: in 1706 the Shanxi governor was impeached for demanding "每兩索火耗銀二錢" (2 qian a tael, 20%)
  in meltage and keeping over 400,000 taels; provincial deficits of 1715–22 came to 9.13 M taels and 2.42 M shi of
  grain [S m, zhWP 耗羨歸公]. "A 10% magistrate surcharge was sanctioned in 1709, with instances of 50%" [S m, WP
  Government of the Qing dynasty]. Yongzheng made the meltage a fixed legal levy (Shanxi 1723, empire 1724) paying
  provincial costs and *yanglian* [S m, zhWP 耗羨歸公]. Taxpayers paid perhaps 1.1–1.5 times the quota [C from S].

### 1.5 The examinations

- **Totals.** Yuan: 16 exams, 1,136 jinshi; Ming: 89 exams, 24,536 jinshi (another count: 90 palace exams, 24,874); Qing:
  112 exams, 26,622 (another count 26,747 in 1644–1905, "an average of 238.8 jinshi degrees conferred per examination")
  [S h, WP Imperial examination]. Per year: Yuan about 21 [S], Ming 89, Qing about 102 [C].
- **Pass rates.** "success to failure for the provincial exam was about 1:100"; "For every shengyuan in the country, only
  one in three thousand would ever become a jinshi"; late 19th century "a 1% passing rate among the two or three million
  annual applicants" [S m].
- **Licentiates.** "around 1600 ... roughly 500,000 shengyuan in a population of 150 million, that is, one per 300
  people" [S m, WP Imperial examination]; "about 100,000 shengyuan" by the 16th century [S m, WP Ming dynasty]: the two
  pages disagree by five. Mid-19th century about one per 1,000 [S m].
- **Who passed.** Metropolitan graduates "from families with a history of providing officials rose from 14% in the
  early Ming to roughly 60% in the late Ming" [S m]. Ho Ping-ti found about half of Ming–Qing jinshi from families
  with no degree in three generations [U m]. Preparation took decades; only landowning or merchant households could
  pay for it [U h].
- **Quotas.** Yuan from 1315: "A quota of 300 persons was fixed for provincial examinations with 75 persons from each
  group" (Mongols, Semu, northern Han, southerners), metropolitan 100, 25 a group; "only 28 Han Chinese from South
  China" among the 300 [S h]. Ming north–south–centre quota for jinshi 35:55:10 from 1425–27 [U h]. Qing: "a 4:6
  Manchu to Han quota" at the palace exam until 1655; bannermen 4:2:4 Manchu, Mongol, Han; provincial quotas per
  province and licentiate quotas per county school [S m; per-county quotas U h]. Korea: higher literary exam 33 chosen
  of 240, later 50; lower exams 100 each of 600; first-stage regional quotas (Gyeongsang 30, Hwanghae 10) [S m, WP
  Gwageo].
- **Korea and Vietnam.** Joseon: 14,620 passed the literary exam (another count 14,606 on 744 occasions); 163 regular
  triennial exams against 581 irregular ones; any non-slave could sit in law, the *yangban* in practice; sons of
  concubines excluded [S m]. Goryeo: about 6,000 composition and 450 classics passers [S m]. Đại Việt: Trần held 14
  exams in 175 years on a seven-year cycle; 2,896 doctoral graduates in 1076–1919 (the page gives 1911), 501 of them
  under Lê Thánh Tông [S m, WP Trần dynasty; WP Lê Thánh Tông].
- **Other routes.** Ming sale of studentships (*jiansheng*) from 1450, after Tumu [U m]; Qing sale (*juanna*) heavy from
  the 1670s war and in the 19th century [U m; S for the 19th]. Protection (*yin*): sons of high officials entered at low
  rank [U h]. Joseon sold blank appointment letters (*gongmyeongcheop*) after the 16th-century wars; status could be
  bought "by paying for a procuration for a lower government post or a jokbo" [S m, WP Yangban]. Eunuchs (§6.4);
  banners (§5.4); Yuan *darughachi* and Semu officials by appointment [U h].

### 1.6 The same devices in the West (not a Chinese peculiarity)

- The Italian **podestà**: "a man of foreign birth", hired to stay outside local faction, term "only about a year",
  "confined in a luxury palace" away from local families [S m, WP Podestà]; audited at the end of term (sindacato) [U h].
- French **baillis**: "a paid official sent out by the government, with no local power network" [S m, WP Bailli]. Louis
  IX's ordinance of 1254 forbade them to buy land, marry or place kin in their district and made them stay 40 days
  after leaving office to answer complaints [U h]. Castile's **corregidores** (from 1348, general under the Catholic
  Monarchs) faced a *residencia* at the end of a short term [U h]. Venice rotated its rectors every 16–32 months [U m].
- So rotation, avoidance and audit are a family of devices against capture by local society; China, Korea and Vietnam
  pushed them furthest and paired them with examinations.

## 2. The gentry

- **What they were.** Degree-holders and their households: tax and service privileges, landlords living on rents,
  brokers between county and village [S m, WP Gentry (China), qualitative]. Chang Chung-li counts about 1.1 M gentry
  before 1850 (1.3% of the population with families), a quarter by purchase [U m]. The figures in §1.5 give 0.3% of
  people licentiates in 1600 [C].
- **Indispensable, not commanded.** The magistrate's lesser staff were locals on fees; private secretaries were often
  unplaced degree-holders [S m]. Gentry ran charity granaries, relief, schools, dikes and militias [U h]. They brokered
  taxes for others (*baolan*), a source of arrears [U m].
- **Exemptions.** Degree-holders were exempt from labour service and from part of the surcharges; peasants commended
  land to them, registering it under exempt names (*guiji*) [U h]. The *yangban* "often were exempt from laws including
  those relating to taxes" [S m, WP Yangban]. In Daegu household registers the share of households styled *yangban* rose
  from about 9% (1690) to about 70% (1858) [U m, Shikata; beyond 1737].
- **Lineage estates.** Corporate lineage land (ancestral halls, charitable estates) grew from the 16th century,
  especially in the south-east [U h]; no number was found.
- **Discipline.** In 1662 the Qing punished "一萬三千五百一十七人" (13,517) degree-holders and students of four Jiangnan
  prefectures for tax arrears ("抗糧"), stripping degrees; a degree-holder was dismissed over an arrear of one
  thousandth of a tael; during the 1673–81 war dismissed gentry could buy back their status [S m, zhWP 奏销案].
- **How much land escaped.** Registered land in the Ming fell from about 8.5 M qing (1393) to 4–6 M (1502) and was
  partly recovered by the 1581 survey [U l]. In the late Ming clerks "毀棄殆盡" (destroyed nearly all) the fish-scale
  registers; the Qing recompiled them in 1647 and 1663 [S m, zhWP 鱼鳞图册]. Korea: powerful families' estates under
  Yuan domination ended in the 1391 *gwajeon* law [S m, koWP 과전법 for the law; the estates U h].

## 3. Revenue

### 3.1 Land tax and service

- Ming standards: "Taxes were set at one-tenth of the harvest and one-thirtieth of the value of sales"; "taxpayers
  were required to perform 30 days of labour service annually" [S m, WP Economy of the Ming dynasty]; yet "Taxes were
  intended to be about 3% of the harvest" [S m, WP Hongwu Emperor]. The two are reconciled if the tenth is the
  nominal standard and 3% the actual quota on real output [inference]. Heavy local variation: the Suzhou–Songjiang
  quotas were many times others' [U h; zhWP 漕运 gives Suzhou 697,000 shi of tribute grain alone, S].
- Total grain tax c. 1393 "2950万石" (29.5 M shi) [S m, zhWP 漕运].
- Korea: *gwajeon* (1391) officials took one-tenth, 30 *du* of a *gyeol*'s 300; Sejong raised the yield standard to 400
  *du* and cut the rate to 1/20 [S m, koWP 과전법].

### 3.2 Registers and how fast they went stale

- **Ming households.** Yellow Registers from 1381, recompiled every ten years (27 compilations), in four copies (ministry,
  province, prefecture, county) with "four pillars" accounts of each household's land [S h, zhWP 黄册]. Registered:
  59.87 M (1381), 56.77 M (1391), 60.55 M (1393), 66.6 M (1400), 60.1 M (1500), 60.7 M (1550); modern estimates 65 M
  (1393), 81–90 M (1400), 110 M (1500), 145 M (1550), 160–231 M (1600) [S m, WP Population history of China; WP Ming
  dynasty]. After 1393 official figures "ranged between 51 and 62 million, while the population was in fact
  increasing"; families underreported to escape duties [S m, Brook]. Registered ÷ real: 0.93 (1393), 0.55 (1500), 0.42
  (1550) [C]. A register recompiled every decade still went stale: the recounts copied the old figures [inference
  from S].
- **Ming land.** Fish-scale land registers completed nationwide in 1387 [S m, zhWP 鱼鳞图册]. After the Single Whip
  moved taxes onto land, the Yellow Registers "became increasingly inaccurate" and the land registers became the
  basis [S m, zhWP 黄册].
- **Qing.** Registered 123 M (1650), 126 M (1700), 177 M (1750), 303 M (1791) against estimates 140, 160, 225, 303 M [S m,
  WP Population history of China]: registered ÷ real 0.79 (1700–50) and about 1 by 1791, once the poll tax was frozen and
  then merged into land, so counting people no longer cost them [C; the causal link is U m].
- **Joseon.** Registered population far below real (registers counted taxpaying households) [U m]; no figures fetched.

### 3.3 Quotas fixed at a founder's level

- The Ming fixed county quotas in the founder's time; registered population and quotas stayed flat for two centuries
  (§3.2) [S, inference].
- In 1712 the Kangxi emperor froze the poll quota at 3,350,000 taels "on top of the land tax" [S m, WP Economy of the
  Qing dynasty]; he "froze the land tax and corvée", which "preserved tax rates in perpetuity and hindered later fiscal
  reform" [S m, WP Kangxi Emperor]. Under Yongzheng the poll quota was merged into the land tax [U h].
- Result: formal revenue 32.14 M taels (1685), 40.84 M (1725), 45.11 M (1753), 46.14 M (1812), 41.25 M (1841); land
  and poll tax about 30 M throughout; "the population roughly doubled ... while revenue barely rose" [S h, WP Economy of
  the Qing dynasty]. Revenue +13% (1725–1812) against people +95% [C].

### 3.4 Salt and other monopolies

- Ming *kaizhong*: merchants delivered grain to frontier garrisons for salt certificates, "almost immediately after the
  founding"; certificates were sold on and hoarded; saltern households owed "a little more than 3,000 catties"; two-thirds
  of Lianghuai salt was contraband by an official estimate [S m, WP Salt in Chinese history]. Grain deliveries were
  commuted to silver in 1492 [U m].
- Qing: "some 200 Yangzhou merchants" held the coastal salt rights; Lianghuai employed about 369,000 people [S m]. Salt
  brought about a tenth to an eighth of Qing revenue (5–7 M taels) [U m]. Yuan: salt was the largest cash revenue,
  perhaps half or more [U m].
- Tea for horses: state tea–horse exchange from the Song, Ming control of tea sales by region [S l, WP Tea Horse Road;
  rates and volumes not found].

### 3.5 Grain tribute and the canal

- Ming tribute grain "每年漕粮运量保持在400万石上下" (about 4 M shi a year) out of the 29.5 M shi grain tax [S h, zhWP
  漕运]: 14% [C]. The Jining magistrate protested "transporting 4,000,000 dan ... a year" [S m, WP Grand Canal].
- Means: "121,500 soldiers and officers were needed simply to operate the 11,775 government grain barges in the
  mid-15th century"; "47,004 full-time laborers" to maintain the canal (Gu Yanwu); "165,000 laborers" dredged it in
  1411–15 [S m, WP Grand Canal]. Per barge 340 shi a year; per soldier 33 [C].
- Cost: "Transporting grain to Nanjing cost three to four times the grain's price, and six to seven times for
  supplies to the northern border army" [S m, WP Hongwu Emperor]. Canal carriage cost 30–40% less than land and sea
  70–80% less (Qiu Jun) [S m, zhWP 漕运]. The Yuan carried most tribute grain by sea and built 3,000 grain boats; the
  Ming stopped sea carriage in 1415 [S m]. Yuan sea shipments reached about 3.3 M shi (1329) [U m].
- Qing: about 4 M shi a year before 1840 [S m]. The Yellow River broke the canal in 1855 [S h].

### 3.6 What reached the centre; totals

- Zhang Juzheng's reserves (c. 1582): ministry of revenue 6 M taels, court of the imperial stud 4 M, Nanjing 2.5 M;
  grain near the capital for nine years [S m, WP Zhang Juzheng]. The Taicang treasury received about 2–4 M taels a year
  in the 16th century, a small part of a total revenue of perhaps 25–35 M taels-equivalent, most of it assigned at
  source to garrisons, princes, the canal and local costs [U m, Ray Huang].
- Qing treasury balances: 14.9 M taels (1668), 27.4 M (1692), about 50 M (1702–09), 32.6 M (1721) [S m, WP Kangxi
  Emperor]; "about 60 million taels in 1730" (the page calls it income; it is probably the balance); 33.95 M at the end
  of 1735; military budget "roughly 10 million taels annually" [S m, WP Yongzheng Emperor]. About a fifth of the land tax
  was retained locally (*cunliu*) [U m].
- Per head: 40.84 M taels in 1725 for about 170–190 M people is 0.21–0.24 taels, 8–9 g of silver; 45.11 M in 1753 for
  about 220 M is 0.2 taels, 7.6 g [C, tael 37.3 g U h]. The earlier research (`early_modern_economy_and_world.md` §7)
  gives Qing 7 g, Mughals 8–10 g, the Ottoman centre 6–9 g, England 15 g rising to 92 g in the 17th century, the Dutch
  76–211 g. In days of an unskilled wage the Qing took about 2–3 days a head [C, wage U l], against England's 7.5 (1700)
  and 9.1 (1737) and the Ottoman 2–3 (`state.md`). As a share of output: Qing land tax about 5% (1753) falling to 2% by
  1908 (Wang Yeh-chien) [U m].
- Tokugawa Japan's domains took far more per head than the Qing (Sng and Moriguchi) [U m]; the kokudaka was 26 M koku in
  1650, about 40% of it taken [S via `early_modern_economy_and_world.md`].

### 3.7 Service converted to silver

- "As early as 1436, land tax payments in the southern provinces were converted from rice to silver"; "From the late
  16th century onwards, almost all taxes and levies formerly collected in kind were paid in silver" [S h, WP Economy of
  the Ming dynasty]. The Single Whip, "first instituted ... in the early 16th century" and "promulgated throughout the
  empire in 1580", merged "land and poll taxes" and "labour obligations" into one silver payment set by population and
  land; it "reduced the costs of tax collection, while also increasing the tax base", but where silver was scarce it
  was "harder for farmers to deliver" [S h, WP Single whip law]. Zhang Juzheng asked provinces to demand "only one-third of
  the previous labor demands"; the nationwide field survey ran 1581–82 [S m].
- Korea's *Daedongbeop* turned local tribute in kind (and the middlemen who paid it at a profit, *bangnap*) into rice
  by land: 16 *mal* a *gyeol* in Gyeonggi in 1608, later 12 *du*; Gangwon 1623, Chungcheong 1651, Jeolla 1658, Gyeongsang
  1677, Hwanghae 1708: a century to cover the south. "Large landowning yangban and landlords opposed it because their tax
  burden rose sharply"; licensed purveyors (*gongin*) bought the court's goods with the rice [S m, koWP 대동법].

## 4. Money

- **Yuan paper.** The silver-standard note of October 1260; Külüg Khan replaced coin with paper; the Zhizheng note of
  1350 was fiat and "widely rejected"; Ibn Battuta saw paper accepted only in place of silver [S m, WP Jiaochao; WP Yuan
  dynasty]. The Zhiyuan note of 1287 exchanged at 1:5 for the old [U h].
- **Ming paper.** Issued from 1375; "By 1425, paper money was worth only between one-fortieth and one-seventieth of its
  value" [S m, WP Economy of the Ming dynasty]; another page says about 0.014% of face [S l, WP Haijin]. Paid salaries
  in it shrank with it (§1.4).
- **Copper and silver.** "One liang of silver was equivalent to 1,000 copper coins" [S m]. Minting cost rose from
  0.9–0.98 to 1.35 liang per 1,000 coins in 1577–81; the Jiangxi mint struck 5% of its plan [S m, WP Zhang Juzheng].
- **Imported silver.** Japan exported 33–49 t a year (1560–1600), Manila sent 77–94 t a year to China in the early
  1600s (`early_modern_economy_and_world.md`); "Mexico and Peru produced about 80%" of 1500–1800 silver "with 30% of it
  eventually ending up in China" [S m, WP Haijin]. The squeeze of the 1630s: "the isolationist policy of Sakoku in Japan
  in the 1630s", "the 1634–1636 decrease in the Spanish shipment of silver to Manila" and debased copper "greatly
  increased the price of silver" [S m, WP Single whip law]. Atwell's thesis that this caused the Ming fall is contested
  [U h].

## 5. Order and relief

### 5.1 Granaries

- Qing state granaries held "a total of 2.2–3.3 million tonnes of grain", the largest system in the world [S m, WP
  Ever-normal granary]; at 75 kg a shi [U m] that is 29–44 M shi, 0.13–0.2 shi a head at 200–225 M, 10–16 kg: 5–8% of a
  year's grain [C l]. A late figure: "Granary reserve: 18,250,000 shih" [S l, WP Government of the Qing dynasty, date
  not given]. Kangxi built the nationwide system over "1300多个县"; the Ming never had one [S m, zhWP 常平仓]. Will and Wong
  put 18th-century civil granary stocks at 30–48 M shi, highest in the 1740s–90s, and found many in deficit on audit [U
  m]. Hongwu's preparedness granaries (*yubeicang*) decayed in the 15th century [U m].
- How they worked: magistrates bought when grain was cheap and sold below the market when it was dear; lent seed and
  food in spring [S m, zhWP 常平仓]. Community (*shecang*) and charity (*yicang*) granaries under gentry management [U h].
- **Korea's *hwangok*.** Stock 4,155,401 *seok* in 1417; interest 20% for six months early, 10% later; after the
  16th–17th century wars it turned from relief into lending at interest to fund the state, loans "forced on people
  regardless of need", the worst of the "three administrations" abuses [S m, koWP 환곡]. At 5–6 M people [U l] the 1417
  stock was about 0.7 *seok* a head [C l].
- **Relief as the test.** Will's study of the 1743–44 Zhili drought: about 1.6 M people relieved for eight months [U m].
  The Ming in the 1630s–40s could not relieve: the Kaifeng flood of 1642 killed "over 300,000 of the city's 378,000"
  [S m, WP Li Zicheng]; an epidemic from 1633 left one area "90%" dead by 1642 [S l, WP Ming dynasty].

### 5.2 Floods and river works

- "By the winter of 1395, a total of 40,987 dams and drainage canals had been constructed" [S m, WP Hongwu Emperor].
- In summer 1344 the Yellow River shifted, bringing drought and famine to the Huai valley; the 1351 works on the river
  and canal mobilised labour "numbering 150,000 in total"; the Red Turbans rose the same year [S h, WP Red Turban
  Rebellions]. The 1566 Nanyang canal was dug "to escape" Yellow River floods; an official foresaw in 1447 that the
  canal was "a throat that could be easily strangled" [S m, WP Grand Canal]. Qing river conservancy took several
  million taels a year by the late 18th century [U m].

### 5.3 Registration and mutual responsibility

- *Lijia* and *baojia* (§1.2). The *lijia* collected, registered and rotated service; it decayed when the Single Whip
  taxed land instead of households [S m, zhWP 黄册]. Joseon identity tags (*hopae*) were often evaded [U m].

### 5.4 Garrisons and military households

- Ming: military households "about 20 percent of households in the early Ming period", each owing "one man" [S m, WP
  Weisuo]; hereditary soldiers had 50 *mu* of colony land; 326 guards and 65 battalions in 1393 [S m, WP Hongwu
  Emperor]; 1,198,442 soldiers in 1392, a peak of 3,150,000 on the rolls in the 1440s, "over four million" at the end [S
  m, WP Government of the Ming dynasty]. Decline "from 1450 to 1550": "official registers listed three million hereditary
  soldiers ... the actual number of troops was around 845,000, and of that only about 30,000 cavalry"; "by 1587, some
  province's actual army strengths could hit a mere 2% of nominal strength"; "By the 1570s, the Ming army had largely
  transitioned to a mercenary force" [S m, WP Weisuo]. 1392: 18 soldiers per 1,000 people; 16th c.: 5.6 actual [C].
- Coast: "74 coastal garrisons" "notionally manned by 110,000" [S m, WP Haijin].
- **Banners.** About "two million people" in the banner system in 1644; Han bannermen 75% in 1648, Manchus 16%; half
  in Beijing and "some eighteen garrisons" in the provinces; by the 1730s the system supported "1.5 million men, women
  and children"; against the Three Feudatories "400,000 Green Standard Army soldiers" and "150,000 Bannermen" [S m, WP
  Eight Banners]. Banners about 200,000 men and the Green Standard about 600,000 in the 18th century [U m]: 4 per 1,000
  [C]. Banner stipends were fixed while banner households multiplied, and garrison bannermen became poor [S, qualitative].

### 5.5 The northern frontier and horses

- The Tumu crisis (1449): about 2,000 Mongols came yearly to border markets in the late 1440s; the Ming refused a
  marriage and gave "only a fifth of the goods" requested; "Only 20,000 Mongols" beat an army "often estimated to be
  around half a million" (probably far fewer) and took the emperor [S m, WP Tumu Crisis].
- Altan Khan raided "In 1529, 1530 and 1542", besieged Beijing in 1550 "and wanted to trade horses"; the court refused
  until 1571, when he was named Shunyi prince and peace followed [S m, WP Altan Khan]. Horse markets opened at Datong and
  other passes after 1571 [U h]; numbers traded not found.
- Cost: the nine border garrisons took about 2.8 M taels a year in the late Wanli period (censor Hao Jin) [S m, zhWP 三餉].

## 6. The dynastic cycle as mechanisms

### 6.1 Stale registers and exempt land
§2, §3.2: registered people flat at 51–62 M for two centuries while real numbers tripled; land registers destroyed by
the clerks who kept them; surveys (1581) recovered some and made the surveyor hated [S, U as marked].

### 6.2 Fixed quotas against growth
§3.3: revenue +13% while people doubled (1725–1812); the frozen poll quota of 1712 [S].

### 6.3 Unpaid garrisons
§5.4: rolls three times the men; 1631 "Undersupplied and underpaid soldiers mutinied" [S m, WP Transition from Ming to
Qing]. Li Zicheng was a dismissed courier and soldier [S: postal service from 1626, army 1629]; courier stations fell
from 1,936 to 1,036 by 1587 [S m, WP Government of the Ming dynasty]; the 1629 cuts are [U h].

### 6.4 The court: eunuchs, princes, factions
Eunuchs: "only 100" under Hongwu, later 400; "10,000 in the 1520s"; "By 1620, there were 20,000 eunuchs on the streets
of Beijing"; in 1644 "approximately 70,000 ... in the palace and an additional 30,000 in other parts" [S m]. A eunuch,
Wang Zhen, led the Tumu campaign [S m]. Zhang Juzheng purged about fifty opponents and his family was ruined after his
death in 1582 [S m]. The imperial clan grew from a few dozen princes to tens of thousands, its stipends exceeding the
grain sent to the capital by the 1560s (Lin Run's memorial: 8.5 M shi against 4 M) [U m].

### 6.5 Silver, cold and the river
§4, §5.2. Huabei rainfall was 11–47% below average in 1632–41; eastern China was cold in 1560–1709
(`early_modern_economy_and_world.md`). Late Yuan: the 1344 river shift, plague in 1331–33 and "every year from 1356 to
1362" [S m, WP Red Turban Rebellions; the 13 M dead of 1331–33 is S l].

### 6.6 What triggered the great risings and conquests

- **Late Yuan.** 1338 Peng Yingyu's rising; 1344 the river; 1351 the works and the Red Turbans; Zhu Yuanzhang's band of
  700 (1353) became 30,000 by 1355; salt smugglers (Zhang Shicheng, who never delivered more than 15% of the rice he
  promised the court; Fang Guozhen with "over a thousand vessels"); Ming founded 12 January 1368, Khanbaliq taken in
  September [S h]. Seventeen years from the great rising to the fall [C].
- **Late Ming.** Rebellions in the northwest from the 1620s [S]; surtaxes for Liaodong from 1618: "五百二十萬" (5.2 M)
  taels, 6.6 M by 1631, plus 2.8 M for suppression (1637–40) and a proposed 7.3 M for training; "加赋出于土田，土田尽归有力之家"
  (the levy falls on land, and land belongs to the strong), but in Fujian land worth 7–8 taels a *mu* paid up to 10 in
  levies; "民越穷而寇越起" (the poorer the people, the more bandits) [S m, zhWP 三餉]. Li Zicheng had 300,000 men in April
  1644 and held Beijing about a month; the Qing took it on 6 June [S m]. Resistance to 1683, eleven Ming claimant
  regimes, about 25 M dead [S l, WP Transition from Ming to Qing].
- **How often they failed.** Most great risings failed (the Ming put down several of more than 100,000 between 1448 and
  1512) [U m]; the rebel founders of 1368 and 1644 succeeded only when famine, a broken treasury, hollow garrisons and a
  frontier war met [inference].
- **Ending in conquest.** Both falls ended with a frontier house taking over (Ming over Yuan from the south; Qing over
  Ming from the north-east, invited through the pass by a Ming general) [S].

### 6.7 How a conquering house took the machine and kept it

- **Yuan.** Kublai divided society into ranked classes with southerners last; exams only from 1313/1315 with equal
  quotas for groups of very unequal size [S h]. Yelü Chucai urged the Mongols to "tax rather than slaughter", since an
  empire "could not be ruled on horseback" [S m, WP Yelü Chucai]; his promised yield (500,000 taels, 80,000 bolts,
  400,000 shi a year) is [U m].
- **Qing.** Kept Ming officials who submitted; dyarchy: "each position in the central government had a Manchu and a Han
  Chinese"; exams from 1646 with Manchu quotas [S m; 1646 U h]; disciplined the gentry (1662, §2); banner garrisons in
  walled quarters [S m]. The Three Feudatories revolt (1673–81, "lasted eight years") [S h, WP Kangxi Emperor] was
  raised by Han generals who had been left as hereditary lords of the south and rose when the crown moved to abolish
  their fiefs [U h].

## 7. Relations with others

### 7.1 Investiture and tribute missions

- Hongwu (1372) "restricted tribute missions from Joseon and six other countries to just one every three years";
  Ryukyu, exempt, sent "57 tribute missions from 1372 to 1398" (about two a year); after 1435 mission sizes fell "from
  hundreds of people to less than a dozen" [S m, WP Tributary system of China]. Joseon sent several missions a year in
  later centuries [S m].
- What they gained: gifts and trade permits "worth more than the tribute itself" (under the Yuan the flow ran the
  other way); investiture with crown, seal and robes; the calendar; "Membership in the tributary system was a
  prerequisite for any economic exchange with China" [S m]. Ashikaga Yoshimitsu took the title "King of Japan" in 1401;
  missions stopped in 1411 and ran again 1432–1549 [S m]. About 17–19 Japanese tally-trade missions in all [U m].
- Goryeo's 1385 tribute: "five thousand horses, five hundred jin of gold, fifty thousand jin of silver and fifty thousand
  bolts" [S m]. Yi Seong-gye sought investiture in 1392 and never received it [S m].
- The suzerain's teeth: Yuan envoys deposed Goryeo kings "in 1298, 1313, 1321, 1330, 1332, 1343, and 1351"; eight Yuan
  princesses married Goryeo kings; crown princes were hostages (1241, 1259) and Goryeo princes served in the khan's
  guard from 1271; 1,500–2,000 women were sent as tribute; Goryeo broke away in 1356 [S m, WP Goryeo under Mongol rule].
  The Ming invaded Đại Việt (1406–07) after Hồ Quý Ly usurped the Trần throne [S m, WP Hồ Quý Ly].

### 7.2 Sea bans and licensed trade

- Ming ban from 1371; trade intendancies closed 1384; maritime tribute "mostly stopped" after 1500; "general abolition
  ... in 1567"; intendancies reopened 1599; Qing ban 1647, the Great Clearance of 1661–83 moved coastal people "inland
  30–50 li", unenforced after 1669 (in one county only 1,648 returned); bans lifted 1684; a southern-sea ban 1717–27; the
  Canton system from 1757 [S h, WP Haijin]. In 1659 the ban "cost Chinese merchants 7 or 8 million taels a year" [S m].

### 7.3 Piracy as the answer

- *Goryeosa*: "529 wokou raids during the 1223–1392 period", rampant from about 1350; in 1380 a hundred warships freed 334
  captives; the 1419 Korean expedition to Tsushima: 227 ships, 17,285 men [S m, WP Wokou].
- 16th century: the Jiajing reign (1522–66) "recorded 601 raids, the highest of any Ming reign"; the 1555 raiders were
  "30% ethnic Japanese and 70% others"; a 1553 memorial: 10% foreigners, 20% Ryukyuans, the rest from Fujian and Ningbo
  [S m, WP Wokou]. Piracy fell to negligible levels "only after the general abolition of the policy in 1567" [S m, WP
  Haijin]. 13 raids a year under the tightened ban [C].

### 7.4 Marriage and hostages on the steppe frontier

- The Ming refused marriage to the Oirat (1449) and the refusal fed the Tumu war [S m]. The Qing married many princesses
  into Mongol princely houses and ruled Mongolia through the Lifan Yuan [S for the office; marriages U h]. The Yuan used
  marriage and hostage princes to bind Goryeo (§7.1) [S].

## 8. What a simulation can honestly quantify

Can: officials and degree-holders per head; people per magistrate; terms; exam quotas and totals; registered against
estimated population; nominal revenue against population; granary stocks at a few dates; tribute grain tonnage and the
men moving it; garrison rolls against men present; eunuch numbers; mission frequencies; piracy counts under bans and
after; the gaps between great risings and dynastic falls. Cannot, so leave as flavour or as tuning: the real burden of
fees and surcharges on peasants (only cases); the share of land sheltered by gentry at any date; the content and
effect of Confucian learning; factional politics; how many lives relief saved; the real grain output behind the tax
ratios.

**Modelling literature.** Sng (2014, *Explorations in Economic History*): in a large empire the ruler cannot watch
distant agents, who squeeze; to keep them from provoking revolt he taxes lightly, and the problem grows with size and
population [U m]. Sng and Moriguchi (2014): Tokugawa Japan's small domains taxed more per head than the Qing for the
same reason [U m]. Ma and Rubin (2019): an absolutist ruler with weak monitoring keeps taxes low and pays officials little
so that they extract privately [U m]. Will and Wong (1991): granaries as an 18th-century state achievement that decayed
with audit failures [U m].

## Patterns for the model

1. A thin salaried crust over self-collecting communities: about 0.1 ranked officials per 1,000 people, a hundred times
   as many local clerks and runners living on fees, and village heads who collect and register in rotation.
2. Rotation and avoidance trade capture by local gentry for dependence on local clerks: the official is a stranger who
   cannot speak the dialect and leaves in three years.
3. Examinations recruit few (100 a year) from many (one licentiate in 300–1,000 people): they buy the gentry's stake in
   the state, a common written language across speech, and a pool of disappointed men.
4. The gentry is a class, not a set of lords: indispensable for collection, relief and order; exempt, and growing in
   exemption; disciplined only by costly cases and surveys.
5. Registers go stale even when recompiled, because the people who recompile them gain by copying; quotas fixed at a
   founder's level make the state's share fall as people multiply.
6. Converting service and goods to one money tax on land cuts leakage and narrows exemptions, angers landlords, takes a
   century to spread, and binds taxpayers to the price of silver.
7. Distance from the capital acts through oversight of agents, not through a holder's grip: the far provinces squeeze
   harder and pay less.
8. Decay is the sum of slow leaks (registers, exemptions, quotas, garrisons, the court, silver, rivers, cold); falls
   come when famine, a broken treasury and a frontier war meet, about 15–20 years after the first great rising.
9. Conquerors keep the machine because it pays more than grants; they add a hereditary corps, reserved posts and
   quotas, and discipline the gentry.
10. The tribute order is trade and legitimacy exchanged for ritual submission: the suzerain pays more than it gets; sea
    bans make missions the only legal trade, and piracy rises until the ban is lifted.

## Not verified

Everything tagged U, notably: Hucker's 24,000 officials; Chang Chung-li's 1.1 M gentry and their purchased share; the
500 li avoidance rule; Joseon magistrates' 1,800 days; Ming rank salaries; Ming registered land in 1393, 1502 and after
the 1581 survey; Ray Huang's Taicang receipts and total revenue; the Ming 35:55:10 exam quota; the 1450 sale of
studentships; Yuan sea shipments; Yuan and Qing salt shares; Wang Yeh-chien's tax-to-output ratios; Will and Wong's
granary stocks and the 1743–44 relief; Lin Run's memorial; the 1629 courier cuts; the tael's weight; the unskilled wage
behind "2–3 days"; the Daegu *yangban* shares; Yelü Chucai's figures; the Japanese tally-trade count; Qing–Mongol
marriages; Sng, Sng and Moriguchi, Ma and Rubin; Louis IX's 1254 ordinance, corregidores and Venetian rectors'
terms; Korean and Goryeo population. The WP pages disagree on Ming licentiates (100,000 or 500,000 around 1600), the
early-Ming official count (5,400 or 10,000–15,000), and Ming paper money's value in 1425 (1/40–1/70 or 0.014%).
