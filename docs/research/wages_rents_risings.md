# Wages, rents, the land–labour ratio and popular risings: sourced numbers (c. 1300–1500)

Scope: how output was divided between workers, landholders, the church and the crown, how that changed after the
Black Death, and the popular risings of the period. England is again the best-documented case. Italy, the Low
Countries, Spain and Egypt are given where data exist.

Conventions:
- **[unverified]**: I could not read the figure in a source myself. It comes from memory, a search snippet or a
  summary.
- **[calc]**: my own arithmetic.
- **[WP]**: Wikipedia, used as a last resort, citing the scholars named.
- Money: pence (d), shillings (s) and pounds sterling; 1 gold = £35 of 1340 (`economy_lords_military.md`).
- The shared web-search budget ran out during this work. The gaps are listed at the end.

## Parameters for the game

| parameter | suggested value | plausible range | unit | source | conf. |
|---|---|---|---|---|---|
| farm_output_shares_pre_plague | wages 0.50, land 0.34, capital 0.16 | | share of farm output, England 1300–49 | Clark, "Microbes and Markets" | medium (model-based) |
| seigneurial_income_share_1300 | 0.14 (0.11 without tithe) | 0.11–0.16 | share of national income | Campbell 2005 via Munro | high |
| landlord_income_by_source | demesne 0.30, rents 0.37, lordship 0.13, tithe 0.20 | | share of landlord income c.1310 | Campbell 2005 via Munro | high |
| villein_land_share | 0.40 | 0.30–0.45 | share of land on lay manors, England 1300–49 | Campbell 2005 | high |
| villein_rent_premium | 1.0 (villein land pays about 2× free land per acre) | 0.6–1.2 | extra rent on unfree land | [calc] from Campbell: 57% of rent value on 40% of land | medium |
| holder_rent_share (game `free_rent_share`) | 0.143 free, 0.20 average with 40% villein land | 0.12–0.25 | share of land output | [calc] from the four rows above | medium |
| dues_share (mills, tolls, courts) | 0.04 | 0.02–0.06 | share of non-farm output | [calc]: lordship 13% of £0.54m ≈ 1.8% of national income | low |
| tithe_share | 0.08 | 0.06–0.10 | share of farm output | `economy_lords_military.md`; tithes 2.8% of national income [calc] | medium |
| real_wage_gain_by_1400 | +100% | +60–150% | farm and building labourers, 1340s → 1400s | Clark 05-40: 51→107; Munro: 41.8→85.9 | high |
| real_wage_gain_by_1450 | +140% | +60–170% | 1340s → 1450s | Clark 05-40: 51→126; Clark black1: +64% for the 15th century | high (the spread is real) |
| real_wage_first_decade | 0 to +45% | −16% to +47% | 1340s → 1350s | building labourers −16% (Munro), farm +47% (Clark) | high |
| nominal_wage_rise_1350s | +80% farm, +13–20% building | | 1340s → 1350s | Clark 1.46→2.65d; Allen 1.75→1.98d | high |
| wheat_price_path | 57 → 90 → 59 → 58 | | d per quarter, London, 1340s / 1360s / 1380s / 1440s | Allen's London spreadsheet [calc] | medium-high |
| rent_per_acre_change | −22% | −15 to −35% | leased land, 1300–49 → 1400–49, nominal and real | Clark, "Microbes and Markets", Table 5 | high (small sample) |
| rent_lag_years | 10–25 | | years before rents fall | Clark: 9.5d (1340–48), 9.4d (1349–59), 10.9d (1380s) | medium |
| land_price | 10 → 20 | | years' purchase, c.1300 → c.1375–1450 | Clark: rent-charge return 10% → 5% | medium |
| lord_income_fall | −20% by 1353; −20 to −45% by 1450 | | landlords' income | EH.net (summarised); [calc] | low |
| serfdom_collapse | tenure gone by c.1380; status by c.1400–1420 | | England | Bailey 2014 (review) | high |
| serf_erosion_rate | 3–4% of the level a year | 2–6% | under labour scarcity | [calc]: 0.4 → under 0.1 in 40–60 years | medium |
| wage_cap_england | craftsman 3d, labourer 1.5d (1346–47 level) | | d/day, summer, without food | Statute of 1351 (Munro) | high |
| wage_law_hold | about 0.3–0.5 of the market rise, for about 10 years | | share of the gap held back | [calc] from Clark and Munro | medium |
| wage_law_fines | over £10,000 in 1352–54 against tax of £114,767 | | £ | Putnam 1908 | high |
| days_worked | 150–165 | 120–250 | days a year | Humphries & Weisdorf 2019 | medium |
| welfare_ratio_labourer | 0.8 → 1.5 | | respectability ratio, London 1325–49 → 1425–49 | Allen spreadsheets [calc] | high |
| bare_bones_per_respectability | 2.6 | 2.2–3.0 | ratio of basket costs | Allen 2001; Allen et al. 2011 [calc] | medium |
| output_per_worker_gain | +60–70% at half the labour per acre | +40–90% | farm output per worker | [calc] from Clark (rents −22%, wages +64%); threshing 5.1 → 7.0 bushels a day | medium |
| egypt_real_wage | −80% (Borsch); first up, then down (Pamuk & Shatzmiller) | −80% to +20% | wheat wage, after 1348 | EH.net and AJISS reviews; P&S 2014 | medium |
| egypt_farm_output | −51% to −77% | | 1315 → 1517 | Borsch, recomputed by Munro | medium |
| pastoral_share | 0.47 → 0.70 | | share of farm value added, 1270s → 1450s | Voigtländer & Voth | high |
| marriage_age_response | +0.6–1.2 years per +0.15 pastoral share | | women's age at first marriage | Voigtländer & Voth | high |
| revolt_rate_before | 3.2 | 2.7–3.2 | revolts a year, Italy, France and Flanders, 1200–1348 | Cohn via Tribune [calc] | medium |
| revolt_rate_after | 8 (10 in 1354–83) | | revolts a year, 1348–1425 | Cohn via Tribune | medium |
| rural_rising_duration | 2–7 | days to 10 weeks | weeks | Jacquerie, 1381, Cade | high |
| based_rising_duration | 0.5–5 | | years (a town base or minor nobles leading) | Transylvania, Irmandiños, Flanders, remences | medium |
| spread_speed | about 10 | 5–20 | km per day | 1381, Jacquerie [calc] | medium |
| rebel_loss_in_defeat | 0.2 | 0.1–0.8 | share of the band killed | Cassel 3,185 of 15,000+ [calc]; Roosebeke 27,500 [WP] | medium |
| concession_revoked | most, within 3–16 weeks | | | 1381 (18 days), Cade, Transylvania, Cabochiens | medium |
| poll_tax_evasion | −34% | | taxpayers 1377 → 1381 | Voigtländer & Voth: 1,355,201 → 896,481 | high |

## 1. Real wages before and after 1348

**England.** Clark's farm wage series (UC Davis WP 05-40, the working paper of *EHR* 2007; Table 1)
(https://repec.dss.ucdavis.edu/files/L71LS9GZM8M3dbFqAwNMpP9h/05-40.pdf):
- Day wage: 1.46d (1340s), 2.65d (1350s), 3.04d (1370s), 3.44d (1400s), 3.82d (1450s).
- Real wage (1860s = 100): 51, 75, 84, 107, 126.
- Wages rose 101% by 1350, fell back about 14% in 1351–52 (the Statute), and touched a low of 29 in 1316.
- His best population estimate: 4.86m (1340s), 3.37m (1350s), 2.83m (1400s), 2.40m (1450s).

Munro, "Before and after the Black Death" (MPRA 15748, Table 2; Phelps Brown–Hopkins series; 1451–75 = 100)
(https://mpra.ub.uni-muenchen.de/15748/1/MPRA_paper_15748.pdf):

| Period | Craftsman (d) | Labourer (d) | Price index | Real wage, craftsman | Real wage, labourer |
|---|---|---|---|---|---|
| 1341–45 | 3.0 | 1.5 | 90 | 55.8 | 41.8 |
| 1351–55 | 3.6 | 1.8 | 132 | 46.5 | 34.9 |
| 1361–65 | 5.0 | 3.0 | 147 | 57.1 | 51.4 |
| 1376–80 | 5.0 | 3.0 | 111 | 77.3 | 69.5 |
| 1406–10 | 5.8 | 3.8 | 111 | 87.6 | 85.9 |

London paid craftsmen 7–7½d in 1381 and 8½d by 1441. Many Winchester manors stayed at 4d until 1410–25.

Allen's London spreadsheet (https://www.nuffield.ox.ac.uk/media/2139/london.xls) gives a farm labourer's day wage of
1.96d (1340s), 2.85d (1350s), 3.35d (1380s) and 3.53d (1400s) [calc, decade means].

Clark's second paper (http://faculty.econ.ucdavis.edu/faculty/gclark/papers/black1.pdf) has a different deflator and
puts the 15th-century real farm wage only 64% above the pre-plague level. Read the range +60–150% as real uncertainty.

**Italy, Low Countries, Spain.** Allen's welfare ratios for labourers, using the respectability basket and 250 days
of work [calc, 25-year means] (https://www.nuffield.ox.ac.uk/media/2138/labourersxls.xls and
https://www.nuffield.ox.ac.uk/media/2136/craftweb.xls):

| Period | London | Florence | Antwerp | Valencia |
|---|---|---|---|---|
| 1325–49 | 0.83 | 0.60 | – | – |
| 1350–74 | 0.78 | 1.16 | – | – |
| 1375–99 | 1.25 | 1.20 | – | – |
| 1425–49 | 1.48 | 1.48 | 1.39 | 1.46 |
| 1475–99 | 1.52 | 1.13 | 1.29 | 1.30 |

- Florence's nominal labourer wage rose 137% straight after the plague (2.19 to 5.19 g of silver a day), so its gain
  came at once, where London's waited for the 1370s.
- Allen writes that before the plague labourers in London and Florence earned only about three-quarters of the
  poverty line (https://www.nuffield.ox.ac.uk/media/2150/allen-greatdiv.pdf).
- Antwerp and Valencia have almost no data before 1400.
- Castile was a "high land–labour ratio frontier economy" whose growth stalled with the plague and resumed from the
  1390s (Álvarez-Nogal & Prados de la Escosura, abstract only,
  https://ideas.repec.org/a/bla/ehsrev/v66y2013i1p1-37.html).

**Egypt: why wages did not rise.**
- Borsch (*The Black Death in Egypt and England*, 2005), as Munro reviews it
  (https://eh.net/book_reviews/the-black-death-in-egypt-and-england-a-comparative-study/):
  - Real wheat wages fell about 80% in Egypt and rose 102% for English building craftsmen.
  - Rents were "stable or rising".
  - Agricultural output fell 58% in grain between the cadastral surveys of 1315 and 1517; Munro recomputes the fall
    as 51–77%.
- Burke's review (https://ajis.org/index.php/ajiss/article/download/1518/787/2299) quotes Borsch:
  - Egypt "lost roughly half its total population".
  - Many Mamluk landholders "had never even seen their estates".
  - Emirs kept the irrigation tax instead of maintaining the canals.
  - "Where English landowners failed… Egyptian landholders triumphed brilliantly."
- The mechanism has three parts:
  - The landholders were a collective, urban, absentee military class with short, non-hereditary grants. They could
    coerce, and had no long-term stake.
  - Irrigation needed labour to maintain, so fewer hands meant less land, not more land per hand.
  - Bedouin overran the damaged systems.
- Pamuk & Shatzmiller (*J. Econ. Hist.* 2014,
  https://www.cambridge.org/core/product/3A99790607F69D1D7802907D21455A54/core-reader, summarised) are milder:
  - Survivors' wages rose at first, then "declined somewhat in the second half of the fourteenth century".
  - Unskilled wages over 700–1500 bought 3.5 to more than 10 kg of wheat a day, against subsistence at 3.2–3.7 kg.
  - Their figures are bare-bones ratios, mostly 1.3–2.
- For Istanbul (Özmucur & Pamuk) I read only the abstract: no levels.

## 2. Prices: why the gain came late

- Wheat in London [calc, decade means from Allen]: 57d a quarter (1340s), 78d (1350s), 90d (1360s), 77d (1370s), 59d
  (1380s), 58d (1440s).
- Clark's grain cost-of-living component: 8.6 (1340s), 11.7 (1350s), 12.3 (1370s), 8.5 (1380s).
- High prices to about 1375, then cheap bread while nominal wages held: the "price scissors".
- A day's wage bought about 7.9 kg of wheat for a farm labourer in the 1340s, 8.3 in the 1350s, 12.7 in the 1380s and
  15.8 in the 1440s [calc; 1 bushel ≈ 27 kg].
- Grain prices did not collapse, because land went to pasture and diets improved:
  - grain acreage fell about 15% and livestock rose by up to 90%;
  - the share of calories from meat and fish rose from 7% (1256) to 26% (1424) (Dyer, via Voigtländer & Voth,
    https://econ-papers.upf.edu/papers/1264.pdf).

## 3. Rents, land values and lords' incomes

Clark's leases (black1.pdf, Table 5; 52 manors):

| | 1300s | 1340–48 | 1349–59 | 1380s | 1400s | 1420s | 1450s | 1470s |
|---|---|---|---|---|---|---|---|---|
| All land (d per acre) | 10.4 | 9.5 | 9.4 | 10.9 | 8.9 | 7.8 | 8.1 | 6.2 |
| Real rent index | 1.04 | 1.06 | 0.74 | 1.09 | 0.77 | 0.76 | 0.89 | 0.65 |

- Rent fell about 22% from 1300–49 to 1400–49, and meadow 57% [calc]. Clark: "surprisingly small".
- His model with no gain in efficiency predicts real wages +40% and rents −40%. The actual outcome (wages +64%, rents
  −22%) implies output per acre fell little and output per worker rose a lot: threshing rose from 5.1 to 7.0 bushels
  a day (05-40).
- Entry fines are not in the series. The rent-charge return halved from about 10% to 5% (land from about 10 to 20
  years' purchase).
- Campbell, *P&P* 188 (2005), via Munro's handout (https://www.economics.utoronto.ca/munro5/EngLordsPeasants.pdf):
  - landlords' income c.1310 was £541,350, held by 20,593 households;
  - 14% of national income in 1300 (£0.54m of £3.85m);
  - by source: demesne 30%, rents 37%, lordship 13%, tithe 20%;
  - villein land was 40% of land on lay manors but 57% of rent value.
- The EH.net encyclopedia (https://eh.net/encyclopedia/the-economic-impact-of-the-black-death/, summarised) says
  lords' income fell 20% in 1347–53.
- Demesnes were widely leased c.1380–1420 **[unverified]**.

## 4. Lords' responses: reaction, commutation, the second serfdom

- **England.** Bailey, *The Decline of Serfdom* (2014; review https://scholarworks.iu.edu/journals/index.php/tmr/article/view/18732):
  - serfdom collapsed "as a system of land tenure by c. 1380";
  - personal servility was "largely a spent force by the beginning of the fifteenth century";
  - "many landlords were making major changes by the early 1350s";
  - his 2021 book finds "no compelling evidence for a widespread and sustained seigniorial reaction", with villein
    holdings turned into leaseholds **[unverified: search snippet]**.
- **The Brenner debate** (*P&P* 70, 1976; replies in 78–79; https://en.wikipedia.org/wiki/Brenner_debate [WP]): the
  same shock gave freedom in the west and bondage in the east because of class power. Eastern lords had strong
  privileges, weak crowns and grain-export markets.
- **The east** [WP]:
  - Poland: Statutes of Piotrków 1496 limited peasants' movement; 1521 removed their appeal to royal courts; labour
    rent rose from under 3 weeks a year to 1–2 days a week by the 16th century
    (https://en.wikipedia.org/wiki/Serfdom_in_Poland).
  - Hungary: the Tripartitum followed the rising of 1514; the phrase "perpetual servitude" is **[unverified]**.
- **Catalonia.** The remences' "evil customs" were redeemable at 60 sous a household by the Sentence of Guadalupe of
  1486, after wars in 1462–72 and 1484–85 (https://en.wikipedia.org/wiki/War_of_the_Remences [WP]). It is a rare
  concession that lasted.
- **Ottoman lands.** Çift-resmi dues were fixed and sticky in nominal terms **[unverified]**.

## 5. Wage laws and how far they held

**England.**
- The Ordinance (1349) and Statute (1351) fixed wages at the 1346–47 level: craftsmen 3d (freemasons 4d), their
  labourers 1½d (Munro).
- London's own ordinance of 1350 allowed 6d in summer and 5d in winter.
- The caps were raised only in 1444, to 5½d.

**Enforcement** (Putnam 1908, https://archive.org/stream/enforcementofsta00putn/enforcementofsta00putn_djvu.txt):
- 671 commissioners were appointed in 1349–59.
- Fines were usually 3d–5s.
- Penalties of over £10,000 were imposed in 1352–54. They were paid into a lay subsidy of £114,767, cutting it by
  "only about 6%".
- In 2 of 68 districts penalties equalled half the tax; Colchester's were 3.2 times its tenth [calc].
- About 800 men were presented in Essex in 1389 (Ritchie, via Munro).
- Effect: building wages stayed near the cap through the 1350s (labourers 1.8d against 1.5d). Farm wages ran 77%
  over it (2.65d). By the 1360s both had doubled. A rough reading is that the law held back a third to a half of the
  rise for about a decade [calc].

**Elsewhere.**
- Cohn (*EcHR* 2007; his summary at
  https://ehs.org.uk/after-the-black-death-labour-legislation-and-attitudes-towards-labour-in-late-medieval-western-europe/):
  - the Île-de-France, Aragon and Siena abandoned their laws "almost immediately";
  - Florence dropped its *contra laboratores* decrees after the plague of 1363 and offered tax exemptions to attract
    labourers;
  - nominal wages "may have trebled through the 1370s", while prices rose faster.
- Castile set wages and hours by season in the Ordenamiento de menestrales (Cortes of Valladolid, 1351)
  (https://es.wikipedia.org/wiki/Cortes_de_Valladolid_de_1351 [WP]).
- France's cap of a third above the pre-plague level (1351) **[unverified]**.

## 6. Living standards, days worked and marriage

- **Baskets** (Allen 2001, Table 3; Allen et al. 2011, https://www.nuffield.ox.ac.uk/Users/Allen/fiveauthor%20chines.pdf):
  - The respectability basket per adult per year is 182 kg bread, 52 l pulses, 26 kg meat, 182 l beer and more.
  - The bare-bones basket is 155 kg oats, 20 kg beans, 5 kg meat and 3 kg butter.
  - The welfare ratio is the day wage × 250 ÷ (3.15 × basket cost).
  - The bare-bones basket cost about 0.38 of the respectability basket at London prices c.1750 [calc]. So London's
    pre-plague labourer at 0.8 respectability was about 2.1 on bare bones at 250 days, and about 1.4 at 165 days
    [calc].
- **Days worked** (Humphries & Weisdorf, *EJ* 2019, https://academic.oup.com/ej/article/129/623/2867/5374821, summarised):
  - fewer than 150–165 days a year;
  - before the plague, 4 days of casual work a week matched a servant's annual pay; after it, 2–3 days did;
  - the post-plague "golden age" is smaller in annual incomes than in day wages;
  - annual servants were about 46% of male workers.
- **Marriage** (Voigtländer & Voth):
  - the European marriage pattern avoided 25–40% of potential births;
  - medieval Lincolnshire women married at about 20, against 25 in early modern England;
  - the pastoral share of farm value added rose from 0.47 to 0.70 (1270s to 1450s);
  - each +0.15 of pastoral share meant women married 0.6–1.2 years later (servants in husbandry);
  - so higher wages after 1348 did **not** simply raise fertility: pastoral regions married later.
- Razi's Halesowen and Poos's Essex are **[unverified]**.

## 7. The division of output, before and after [calc]

| Flow | England c.1300–40 | England c.1400–50 | Basis |
|---|---|---|---|
| Landholders (rent, demesne, lordship) | 0.11 | 0.07–0.09 | Campbell; lords' income −20 to −45% against GDP −13% (Broadberry: £4.7m → £4.1m) |
| Tithe | 0.03 | 0.025–0.03 | Campbell: tithes 20% of £0.54m |
| Crown | 0.01–0.015 in peace; 0.04 in war | 0.02–0.025 in peace; about 0.04 in 1377–81 | `economy_lords_military.md` |
| Labour and peasant income (with peasants' own land and stock) | about 0.84 | about 0.86–0.88 | residual |

- Within farming, Clark's factor shares are 0.50 / 0.34 / 0.16 (labour / land / capital). Lords collected about 0.20 of
  farm output; freeholders and customary tenants kept the rest of the land's economic rent.
- Dyer's claim that rent, tithe and tax took a third to a half of a villein's crop is **[unverified]**.

## 8. Popular risings

**Counts.** Cohn, *Lust for Liberty* (2006), found 1,112 revolts in Italy, France and Flanders, 1200–1425 (reviews:
https://scholarworks.iu.edu/journals/index.php/tmr/article/view/16295 and
https://www.cambridge.org/core/product/9390D3A0EF15D14856ADC453BB064AD8/core-reader).
- Rates (https://tribunemag.co.uk/2020/08/how-the-black-death-changed-the-world, quoting Cohn):
  - 470 revolts in 1200–1348 ("2.7 a year"; 3.2 by my arithmetic);
  - 621 in 1348–1425 (8 a year);
  - 300 in 1354–83 (10 a year).
- Wage revolts were few and became fewer after the plague. Rebels were "a middling crowd". The word "liberty" in
  revolts rose fivefold after 1348 **[unverified: publisher's summary]**.
- No breakdown by region or grievance was readable.
- **England** (Cohn 2013, https://assets.cambridge.org/97811070/27800/excerpt/9781107027800_excerpt.pdf):
  - fewer urban revolts than on the Continent;
  - leaders were often barons, mayors and clergy;
  - revolts clustered under "transitional and weak kingship" or with the king away at war;
  - rebels blamed evil advisers, not the king;
  - royal courts served as a safety valve;
  - Wales rose 12 times in 1212–1409.

**Cases.**

| Rising | Trigger | Size, spread | Duration | End and reprisal | Concession |
|---|---|---|---|---|---|
| Flemish coast 1323–28 [WP] | taxes, the count's officers | whole districts; over 15,000 at Cassel | 5 years | Cassel 1328: 3,185 Flemish dead by royal inventory, 17 French knights; rebels' lands confiscated (a third to the count and Robert of Cassel) | none |
| Jacquerie 1358 | Poitiers 1356 and the nobles' failure to defend; the Paris crisis | Île-de-France, Picardy, Vexin, parts of Normandy and Champagne; "thousands, perhaps tens of thousands" | 28 May to about 10 June, attacks to end of June | Mello and Meaux 10 June; "counter-Jacquerie" against whole villages; about 20,000 dead is Froissart's claim, doubted | plenary remission, August 1358 |
| Ciompi 1378 [WP] | wool workers barred from guilds (about 14,000 workers; 200 eligible) | one city | 22 June to 31 August; regime to 1382 | defeat; guild dissolved | 3 new guilds, lasting 3.5 years |
| England 1381 [WP] | poll taxes: 4d (1377), graded (1379), 12d (1380); the March 1381 commissions; the Statute | about 10 counties; Kent and Essex bands of a few thousand each | 30 May to late June | Tyler killed 15 June; at least 1,500 executed or killed by November | Mile End charters 14 June, revoked 2 July; no poll tax again |
| Harelle and Maillotins 1382 [WP] | war taxes, abolished 1380, reimposed January 1382 | Rouen, then Paris, then Amiens, Dieppe, Caen, Orléans and Reims | Rouen 3 days | army in Rouen 29 March: 12 executed, 100,000-franc fine, charter lost | none until 1387 |
| Tuchins 1378–84 [WP] | war taxes in Languedoc (Le Puy, Béziers) | many towns and countryside | 6 years | Béziers: 41 hanged and 4 beheaded; crushed by Berry 1384 | none |
| Ghent 1379–85 [WP] | the count's demands; urban rivalry | 30,000–40,000 at Roosebeke (Sumption) | 6 years | Roosebeke 1382: 27,500 Flemish dead against 100 French (doubtful) | Peace of Tournai 1385 |
| Cabochiens 1413 [WP] | Burgundian faction; reform | Paris butchers | 27 April to early August | several hundred tried | reform ordinance 22 May, revoked 5 September |
| Transylvania 1437–38 [WP] | debasement 1432, then tithe arrears demanded in good coin (15–22% of a holding [calc]) | 5,000–6,000 armed | 7–8 months | Kolozsvár starved out; 9 leaders executed | tithe halved, free movement (6 July); cut back in October |
| Cade 1450 [WP] | losses in France; corrupt councillors | 5,000+; gentry among the leaders | June to July | Cade killed 12 July | pardons voided |
| Irmandiños 1467–69 [WP] | harvests, plague, lords' abuses | 80,000 (later testimony); 130 castles destroyed | 2 years | crushed by a noble coalition; leaders executed | none; the crown later banned rebuilding the castles |
| Şeyh Bedreddin 1416 [WP] | Ottoman interregnum; dispossessed sipahis | 6,000 at Karaburun | months | about 2,000 executed with Börklüce | none |

**Jacquerie in detail** (Firnhaber-Baker, *Speculum* 2020,
https://bpb-us-w2.wpmucdn.com/voices.uchicago.edu/dist/a/3080/files/2021/03/Firnhaber-Baker_SocialConstitJq.pdf;
reviews https://h-france.net/vol24reviews/vol24_no7_Bjerke.pdf and
https://deremilitari.org/2022/07/justine-firnhaber-baker-the-jacquerie-of-1358-a-french-peasants-revolt-reviewer-sean-mcglynn/):
- Damage: more than 100 noble houses and fortresses; at least two dozen nobles killed.
- Evidence: 498 named rebels and 51 whole communities.
- Captains were richer and more often officials than their followers: 19.5% officers against 6.2%, and 7.3%
  clerics against 1.8%.
- Fewer than 15% of rebels attacked their own village. Targets lay 15–20 km away.
- A remission cost up to 100 days' pay.
- McGlynn: the crisis "lasted just a fortnight".

**Cairo.** Grain riots took place in 1394 and 1412. In 1412 coin reforms left bread scarce; the sultan sent soldiers
and had stores burned (Shoshan 1980, via HiSCoD,
https://www.unicaen.fr/hiscod/fr/egypte/conflits_sociaux47.xml/ead/HISCOD_20113fr.pdf). No count was read.

**Patterns [calc from the above].**
- **Triggers:**
  - a new or reimposed tax, especially by head;
  - debasement followed by demands in good coin;
  - a lost battle that discredits the lords;
  - dearth;
  - exclusion from guild government.
- **Opportunity:** weak, minor or captive kings.
- **Duration:**
  - rural risings: weeks;
  - urban riots: days, with reprisal within a month;
  - with a town or minor nobles behind them: months to years.
- **Spread:** about 10 km a day (Canterbury to Blackheath, 75 km, in 2 days; Essex on 30 May to North Walsham in Norfolk on
  25–26 June).
- **Outcomes:**
  - most risings were crushed or faded;
  - concessions made under duress were revoked within weeks;
  - the grievance itself often lapsed;
  - punishment fell on a few leaders plus fines, except after battles and in "counter-Jacqueries".

## 9. Modelling notes

1. **Model land per hand, not only headcount.** Output per farm worker should rise about 60–70% when hands per acre
   halve. Land output then falls only 15–20% (an elasticity of land output to labour of about 0.3), as Clark's rents and wages require.
2. **Rent is sticky.** For 10–25 years rents barely moved (1349–59 equal to 1340–48), then fell 20–30%. Lords lost
   more through servile dues that could no longer be enforced than through market rents.
3. **Serfdom is a premium plus a tether.** Villein land paid about twice the free rate. Its value collapsed once
   tenants had somewhere to go, over about 30–50 years in England. Where lords coerced collectively and land needed
   hands (Egypt), it held and the economy shrank.
4. **Wage laws delay; they do not stop.** They held back a third to a half of the rise for about a decade, raised
   modest fines, and fed the grievances of 1381. Most continental laws were dropped quickly, and Florence switched
   to attracting labour with tax breaks.
5. **Real wages lag nominal ones** by about 25 years, because prices stayed high to about 1375. Let prices come from
   the harvest model rather than fixing them.
6. **Risings need a spark and an opening**, not misery alone. The rate rose 2.5–3 times after 1348, peaked
   1354–83, and was lower under strong crowns with working courts (England).

## Not verified (search budget exhausted)

- Cohn's breakdown by region and grievance.
- Shoshan's count of Cairo riots.
- The French ordinance of 1351, and the laws of Aragon (1350) and Portugal (1349) in detail.
- Shares of serfs in France and Castile (behetrías), and towns' "year and a day" rule.
- Dyer's villein burden; Halesowen and Redgrave land markets; vacant holdings; the dates of demesne leasing.
- Razi and Poos on marriage; Istanbul wage levels; Ottoman çift-resmi rates.
