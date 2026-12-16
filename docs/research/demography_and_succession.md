# Demography and succession of the late-medieval elite (c. 1300–1500)

Research notes for tuning the character system. Figures were checked against the sources listed unless marked **[unverified]** (from memory or a second-hand summary). **[calc]** marks my own arithmetic or tabulation. The mortality vectors are a **model** fitted to the few hard data points in §1; no published life table for the medieval elite exists.

Age bands: `0, 1–4, 5–14, 15–24, 25–34, 35–44, 45–54, 55–64, 65–74, 75+`.

## Parameters for the game

| parameter | suggested value | plausible range | unit | source(s) | conf. |
|---|---|---|---|---|---|
| `mortality_male_nonviolent` | 0.22, 0.045, 0.012, 0.013, 0.018, 0.022, 0.030, 0.050, 0.090, 0.19 | each ±25% | annual P(death) by band (band 0 = P(die before age 1)) | fitted to Hollingsworth 1957 and Cummins 2014 [calc] | medium |
| `mortality_female_nonmaternal` | 0.20, 0.043, 0.012, 0.012, 0.016, 0.020, 0.027, 0.045, 0.085, 0.18 | each ±25% | same | same [calc] | medium |
| `violent_hazard_male_high` (great magnates at war, 1337–1480) | 0, 0, 0, 0.012, 0.026, 0.026, 0.020, 0.010, 0.003, 0 | – | annual P | gives 44% of male deaths 15+ violent, e20 = 21.5 (Hollingsworth: 46%, 21.7) [calc] | medium |
| `violent_hazard_male_typical` (European nobility, pre-1550) | 0, 0, 0, 0.007, 0.014, 0.014, 0.011, 0.006, 0.002, 0 | 0.5×–2× | annual P | gives 28% violent; Cummins: ~30% of noble men died in battle before 1550 [calc] | medium |
| `violent_share_adult_male_deaths` | 0.30 (Europe), 0.46 (English dukes) | 0.25–0.46 before 1480; <0.05 after 1550 | share of deaths at 15+ | Hollingsworth 1957; Cummins 2014 | high (trend), medium (level) |
| `p_die_before_1` / `_before_5` / `_before_15` | 0.21 / 0.34 / 0.41 | 0.18–0.30 / 0.30–0.40 / 0.38–0.46 | probability | Hollingsworth l5 = 0.64 and l20 = 0.54 for men; deaths under 10 under-recorded | medium-low |
| `maternal_death_per_birth` | 0.013 | 0.008–0.022 | probability per birth | Podd 2020 (6 to 10 deaths in ~446 births [calc]); Florence 1424–30: 14.4‰ | medium |
| `marital_fertility_by_age` | 15–19: 0.30; 20–24: 0.47; 25–29: 0.44; 30–34: 0.38; 35–39: 0.28; 40–44: 0.12; 45–49: 0.02 | ±20% | annual P(live birth), fecund married woman | shape from the Coale–Trussell natural-fertility standard **[unverified]**, scaled so that a first marriage averages 4.4–5.1 births [calc] | medium-low |
| `p_couple_sterile` | 0.13 | 0.10–0.15 | probability per marriage | Harris (13%, 1450–1550) and Hollingsworth (14%, 1550–74), both cited in Podd 2020 n.27 | medium |
| `age_first_marriage_female` | 16 (cohabitation from about 15; mean first birth at 20) | 12–20 | years | Podd 2020 (first birth at 20); Florence 1427: 18 | medium-low |
| `age_first_marriage_male_heir` | 21 | 16–28 | years | Hollingsworth: husbands 5.3 years older | medium-low |
| `age_first_marriage_male_italian_patriciate` | 30 (wife 18) | 27–32 | years | Herlihy & Klapisch-Zuber, catasto of 1427 | medium |
| `share_children_unmarried_church` | sons 0.30, daughters 0.15 (Germany: about 0.5 of all children unmarried) | 0.1–0.5 | share | van Steensel 2012; Hurwich 1998 (via van Steensel) | low |
| `widow_remarriage_share` | 0.35 | 0.3–0.5 | P(ever remarries) | Nesle family: 35% (Hajdu 1980, second-hand) | low |
| `male_line_extinction_per_25y` (noble house) | 0.25 | 0.20–0.30 | probability | McFarlane 1973; Zeeland 1431–1535 | high |
| `p_no_son_heir_at_death` | 0.28 before 1348; 0.43 from 1350 to 1400 | 0.28–0.45 | share of landholders | Russell 1948 (IPMs), via Fildes 2009 | medium-high |
| `mean_reign_years` | 22 (primogeniture), 12 (elective) | 17–26 | years | 87 reigns 1305–1495 [calc]; Kokkonen & Sundell 2014 | high |
| `p_minor_at_accession` (under 15) | 0.24 | 0.2–0.3 | per accession | [calc]; Scotland 4/8, England 4/10 | high |
| `p_reign_ends_violently` (murder, battle, accident, deposition) | 0.23 | 0.15–0.30 | per reign | [calc]; Eisner 2011: 22% (600–1800) | high |
| `regicide_rate` | 0.005 | 0.002–0.011 | per ruler-year | [calc] about 10 murders in about 1,900 ruler-years, 1305–1500; Eisner 2011 (1.1/100 in the 11th c., 0.19/100 in the 18th) | medium |
| `p_accession_new_house` / `_via_woman` | 0.25 / 0.18 | – | per accession | [calc] | medium |
| `black_death_mortality_elite` / `_general` | 0.24 / 0.45 | 0.2–0.3 / 0.35–0.6 | share dying 1347–51 | Russell via Routt 2008; Benedictow 2004 (about 60%, via Cummins) | medium |
| `plague_recurrence_mortality_general` | 1361: 0.15; 1369: 0.12; later: 0.05–0.10 | – | share dying | Routt 2008 | medium |
| `plague_year_elite_mortality_multiplier` | 1.75 | 1.5–2 | × normal annual mortality | Cummins 2014 | medium |
| `plague_female_odds_ratio` (elite) | 1.2 | 1.16–1.26 | odds ratio | Cummins 2014, Table 6 | medium |
| `plague_outbreak_interval_region` | 10 | 5–15 | years between major outbreaks | Routt 2008 (England: 30 plague years, 1351–1485) | medium |

## 1. Mortality of nobility and royalty

**Hard anchors.** For legitimate children of British kings, queens, dukes and duchesses born 1330–1479, life expectancy at birth was 24.0 (men) and 32.9 (women), and at age 20 a further 21.7 and 31.1 years. 46% of deaths of men aged 15+ were violent; without them, men and women at 20 had about the same expectation (T. H. Hollingsworth, "A demographic study of the British ducal families", *Population Studies* 11, 1957, pp. 8, 10, 14, as quoted at purplemotes.net). Clark's Table 6.2 (G. Clark, *A Farewell to Alms*, 2007, citing Hollingsworth) gives the violent share of deaths as 26% for births 1330–1479 (apparently of all male deaths), 11% for 1480–1679 and 7% for 1680–1729, with male e20 of 21.7, 26.3 and 30.0. Survivors per 100 males were 64 at age 5 and 54 at 20 (Hollingsworth p. 11, second-hand); my check reproduces e0 ≈ 24 from these [calc].

**Caveat.** Hollingsworth's ducal data under-record deaths under age 10 (P. David, S. R. Johansson & A. Pozzi, Oxford Discussion Paper 83, 2010), so true infant mortality was probably at least the 0.20–0.22 used here.

**Europe-wide adults.** Among 121,524 nobles surviving to 20 (born 800–1800), about 30% of men died in battle before 1550 and under 5% after. Mean age at death over 20 rose from about 50 to 54–55 around 1400. Kings died about 3 years younger than untitled members of the genealogies (N. Cummins, LSE WP 209, 2014; *J. Econ. Hist.* 77, 2017).

**My model** [calc]. The vectors reproduce the anchors: men with high violence e0 23.5 / e20 21.5; men without violence e20 31.7; women with maternal deaths e20 30.7. With "typical" violence, male e20 is 25.4 and 28% of deaths at 15+ are violent. The vectors are long-run averages including plague years; if epidemics are modelled as events, scale the background by about 0.9.

**Maternal mortality.** Among 102 aristocratic Englishwomen (c. 1236–1503) there were 6 certain and 4 doubtful maternal deaths in about 446 births, i.e. 13–22 per 1,000 [calc]; 5.9% of the women certainly died in childbirth, and mean age at first pregnancy was 20 (R. Podd, *Continuity and Change* 35, 2020, abstract and notes). Florence 1424–30: 14.4 per 1,000, with childbirth causing about one in five deaths of married women (Podd n.19; florenceasitwas.wlu.edu). The pre-industrial English average was about 1.2% (A. Reid, Campop blog, 2024). My simulation gives 5.6–6.7% of first marriages ending in a maternal death, close to Podd [calc].

**Monks** (a non-violent elite benchmark): life expectancy "plunged precipitously" in the later fifteenth century (J. Hatcher, A. Piper & D. Stone, *EcHR* 59, 2006, abstract); about 25–30 years at age 25 **[unverified]**.

URLs: https://www.purplemotes.net/2015/08/23/medieval-life-expectancy-gender-difference/ ; https://faculty.econ.ucdavis.edu/faculty/gclark/Farewell%20to%20Alms/FTA-chapter6-a.pdf ; https://economics.yale.edu/sites/default/files/cummins2014.pdf ; https://www.nuff.ox.ac.uk/Economics/History/Paper83/djp83.pdf ; https://www.cambridge.org/core/journals/continuity-and-change/article/reconsidering-maternal-mortality-in-medieval-england-aristocratic-englishwomen-c-12361503/60D88E212AE18AD1B755C7906C5EC668 ; https://www.campop.geog.cam.ac.uk/blog/2024/09/19/childbirth-in-the-past/ ; https://florenceasitwas.wlu.edu/culture/childbirth ; https://ehs.org.uk/article/monastic-mortality-durham-priory-1395-15291/

## 2. Epidemics

- **1347–51.** Mortality was 23.6% among the king's tenants-in-chief, 40–45% among the clergy, and over 60% in some recent whole-population estimates (D. Routt, "The Economic Impact of the Black Death", EH.Net, 2008). Noble genealogies show no population-scale losses; each plague year raised noble deaths to 1.5–2× normal, with women (odds ratio 1.16–1.26) and older people more at risk. The noble mortality index exceeds 2× in 1349, 1361 and 1369, and 1.5× in 1375 and 1471 (Cummins 2014). The only reigning king to die of the Black Death was Alfonso XI of Castile (1350).
- **Recurrences** killed perhaps 10–20% in 1361–62, 10–15% in 1369, and 5% to rarely over 10% thereafter. England had 30 plague years in 1351–1485; in the fifteenth century Perugia was struck 19 times, Hamburg, Cologne and Nuremberg at least 10 times each (Routt 2008).
- **Age profile.** Eyewitnesses everywhere reported that the young died disproportionately in 1361–62, the "children's plague" (Routt). In Siena's Dominican burials children were under 9% of plague dead in 1348 but 88.5% in 1383 (S. K. Cohn, *AHR* 107, 2002, as excerpted). A common explanation, not proven, is that adult survivors of earlier waves were immune.
- **Variation.** Poland and parts of Bohemia were reportedly lightly hit in 1348–50 **[unverified]**.

URLs: https://eh.net/encyclopedia/the-economic-impact-of-the-black-death/ ; https://pages.uoregon.edu/dluebke/WesternCiv102/ChildMortalitySiena1348-1400.html

## 3. Marriage and fertility

- **Age at marriage.** Ducal husbands were 5.3 years older than their wives at first marriage (Hollingsworth p. 14). Tuscany 1427: women 18, men about 27 (about 30 in Florence city); Florence 1250–1350: 15 and 30; in central and northern Italy ages rose 4–5 years between 1370 and 1470 (I. Barbiera & G. Dalla-Zuanna, *Population and Development Review*, 2024, citing Herlihy & Klapisch-Zuber). Elite women married earlier than commoners, who in the pre-plague Lincolnshire Fenland married at 24 (women) and 27.4 (men) (Hallam 1985, via Barbiera). Canon-law minimums were 12 (girls) and 14 (boys); child betrothals were common (Lionel of Clarence at four; *Lords and Lordship in the British Isles*, ch. 5).
- **Fertility.** Podd's women record about 4.4 births each (lowered by early deaths and under-recording); 13–14% of marriages were childless. My simulation gives 4.4–5.1 births per first marriage, and 39–44% of first marriages produce no son reaching 20 [calc]. That matches the 38% of Zeeland noblemen who died without a male heir and Russell's 28–43% of landholders without sons. Wet-nursing shortened elite birth intervals to roughly 18–24 months **[unverified]**.
- **Celibacy and the Church.** In Florence 1427, under 0.5% of laymen and laywomen were unmarried at 47–52. At least 83% of Zeeland nobles married; of 29 who did not, 6 were clerics. In the German high nobility only about half of sons and daughters married (J. Hurwich, *J. Interdisciplinary Hist.* 29, 1998, p. 175; K.-H. Spieß, *Familie und Verwandtschaft im deutschen Hochadel*, 1993). In Poitou 77% of eldest sons married against 39% of younger sons (Hajdu, second-hand).
- **Remarriage.** 35% of Nesle widows (1100–1300) remarried; widowhood averaged 19.5 years (Hajdu 1980, second-hand). In Florence only 3%, 10% and 24% of women were widows at 30, 40 and 50, far below the no-remarriage expectation, so remarriage was frequent; widowers remarried readily (Barbiera & Dalla-Zuanna).

URLs: https://www.research.unipd.it/retrieve/0ce36259-85ad-44b0-b74b-bb55ccecf481/PDR2024_%20Demographic%20Systems.pdf ; https://arievansteensel.wordpress.com/wp-content/uploads/2012/10/van-steensel-jfh-2012.pdf ; https://erenow.org/postclassical/lords-and-lordship-in-the-british-isles-in-the-late-middle-ages/7.php

## 4. Dynastic survival

- **English baronage.** A quarter of baronial families died out in the direct male line every 25 years, 1300–1500 (K. B. McFarlane, *The Nobility of Later Medieval England*, 1973, pp. 172–6, 270, via Fildes). The often-quoted "16 of 136 families of 1300 still male-represented in 1500" (second-hand) fits, since 0.75⁸ ≈ 10% [calc]. Under Richard II, 13.6% of baronies became extinct in 22 years and 19.7% in 48; 80% of barons left male heirs, 7% passed through a female line and 13% left no heirs (K. Fildes, PhD thesis, Sheffield 2009, p. 103).
- **Inquisitions post mortem.** Before 1348, 72% of landholders left sons or grandsons, 10% daughters only and 18% no issue; in the later fourteenth century, 57%, 15% and 29% (J. C. Russell, *British Medieval Population*, 1948, pp. 240–2, via Fildes).
- **Zeeland.** Of 125 noble families in 1431, 34 (27%) survived to 1535 (van Steensel 2012).
- **Crowns** [calc]. From 87 reigns beginning 1305–1495 (England, France, Scotland, Castile, Aragon, Portugal, Poland, Hungary, Bohemia, Ottomans): mean reign 22.0 years (median 20), mean accession age 24. 24% of accessions were under 15 (Scotland 4/8, England 4/10, Aragon 0). 23% of reigns ended in murder, battle, fatal accident, deposition or capture. 25% of accessions brought a new house or cadet branch, 18% passed through or to a woman; elective Hungary and Bohemia changed house 4–6 times, France only to cadet branches. Across 961 monarchs (1000–1800), mean tenure was 21.6 years under primogeniture, 12.4 under election and 9.1 under agnatic seniority, with 16%, 49% and 57% deposed; 56% of primogeniture monarchs were succeeded by a son (A. Kokkonen & A. Sundell, *APSR* 108, 2014, Table 1). Of 1,513 monarchs (600–1800), 22% died violently and 15% were murdered (M. Eisner, *Brit. J. Criminology* 51, 2011).

URLs: https://etheses.whiterose.ac.uk/id/eprint/2314/2/Fildes,_Keith.pdf ; https://gup.ub.gu.se/file/135245 ; https://www.cam.ac.uk/research/news/killing-kings

## 5. Succession rules by realm (standard facts, qualitative)

- **France.** Women excluded 1316–17 (after the posthumous John I died) and claims *through* women in 1328 (Philip VI preferred to Edward III, feeding the Hundred Years' War). "Salic law" cited only from c. 1358. Younger sons got apanages, e.g. Valois Burgundy.
- **England.** No written rule. Claims through women were accepted for land, and daughters inherited as coparceners. Edward III's entail of 1376 favoured heirs male **[unverified detail]**. The usurpations of 1399, 1461, 1483 and 1485 rested on rival genealogies; Henry VII claimed through his mother.
- **Castile.** The Siete Partidas let a daughter succeed in default of sons. Civil wars 1366–69 (Henry of Trastámara killed his half-brother Peter I) and 1475–79 (Isabella against Juana).
- **Aragon.** Women did not reign but transmitted claims. When the line died out in 1410, the Compromise of Caspe (1412) chose Ferdinand of Antequera, son of an Aragonese princess, over the male-line Count of Urgell, who rebelled in 1413.
- **Portugal.** The 1383–85 crisis excluded Beatriz (wife of John I of Castile); the Cortes chose the illegitimate John of Avis.
- **Empire.** The Golden Bull (1356) made the King of the Romans elective by majority of seven electors and imposed indivisibility and male primogeniture on the secular electorates. Other princes kept partible inheritance (Bavarian partitions 1349 and 1392, Habsburg Neuberg 1379, Wettin Leipzig 1485); Brandenburg adopted primogeniture in 1473 (Dispositio Achillea).
- **Poland.** In 1370 the crown passed to Louis of Hungary, the late king's sister's son. The Privilege of Koszyce (1374) bought acceptance of a daughter's succession; Jadwiga, crowned "king" 1384, brought Jogaila to the throne by marriage in 1386. Thereafter each heir needed election, paid for with privileges.
- **Hungary.** The Árpád line ended 1301 (civil war to 1308–10). Later accessions came through women (Mary, Sigismund, Albert) or election (Matthias 1458, aged 14; Wladislaus II 1490); the crown was disputed 1385–86 and 1440–44.
- **Ottomans.** No seniority rule: sons governed provinces and fought for the throne (Interregnum 1402–13; Mustafa 1421–22; Bayezid II against Cem 1481–82). Bayezid I killed his brother in 1389; Mehmed II's law code sanctioned fratricide.
- **Scotland.** The crown passed from the Bruces to the Stewarts through Marjorie Bruce (1371); the 1373 Act entailed it on Robert II's sons. Every king from James I to James V succeeded as a minor.
- **Italian signorie.** The Visconti shared lordship among brothers (1354) until Gian Galeazzo overthrew his uncle Bernabò (1385). Della Scala lords killed brothers in 1359 and 1381. Bastards often succeeded (Este 1441 and 1450, Ferrante of Naples 1458); Sforza took Milan in 1450 through marriage to a Visconti bastard.

## 6. Capability (qualitative)

- **Incapacity.** Charles VI's madness (first attack 1392, dozens more over 30 years) led to rival regencies, the Armagnac–Burgundian civil war and, in part, Agincourt (1415) and Troyes (1420). Henry VI's breakdown (1453–54) produced York's protectorate. Incapacity produces faction, not merely weak rule.
- **Minorities** meant council or uncle government, faction and alienation of crown resources (Richard II and 1381, Henry VI, Henry III and John II of Castile, Scotland's Livingstons, Douglases and Boyds), but did not automatically lose the realm.
- **Personal command** brought success (Edward III, Henry V, Mehmed II) and catastrophe: kings captured (John II 1356, ransom 3 million écus; David II 1346; Bayezid I 1402, then 11 years of civil war) and killed (John of Bohemia 1346, Władysław III 1444, Richard III 1485, James IV 1513).

## Modelling notes

1. **Violent death as a separate hazard**, tied to battles, sieges, post-rebellion executions, and tournaments or hunting. Calibrate to about 28–30% of adult male deaths before 1480, falling below 5% after 1550. Do not fold it into background mortality: without violence, men and women over 20 died at similar rates.
2. **Plague as a regional event** every 5–15 years: a 1.5–2× mortality year for elites, higher for women and the old, and for children in the early recurrences. If modelled this way, scale the background vectors by about 0.9.
3. **Let extinction emerge.** My simulation gives about 40% of first marriages with no adult son [calc]; with remarriage and collateral heirs, house extinction should come out near 25% per 25 years. Test for this rather than scripting it.
4. **Limit the number of characters.** Mortality removes about 45% before age 20. In addition: send about 30% of younger sons and 15% of daughters to the Church (50% in German princely houses), non-dynastic but able to hold office as bishops; drop untitled cadets from active tracking after 2–3 generations or merge them into a "lesser kin" pool; track spouses only while married.
5. **Remarriage matters for heirs.** Widowers without sons should remarry quickly; widows' remarriage should depend on dower and age.
6. **Succession rules as per-realm data**: female succession (excluded / transmits a claim / reigns), partition, election, fratricide. A minority (under 14–16) should trigger a regency with faction and revenue penalties.
