# Marriage, households and age, 1337–1737: research for the family system

Status: research for `docs/design/family.md` (D-F). Web search was not available. Key facts were checked by fetching
pages and papers by direct URL in this session. Tags on every number:
- **S**: read in the cited source in this session.
- **C**: calculated here from S numbers.
- **U**: from memory, not checked in this session.
- **P**: from an earlier research file in this repository, which gives the source. Its tag there applies.

Confidence: h, m, l.

This file extends `demography_and_succession.md` and does not repeat it. That file covers the elite: mortality by
age, marital fertility by age, Florentine and Tuscan marriage ages, and widowhood. Figures already in
`early_modern_economy_and_world.md` and `wages_rents_risings.md` are cited as P.

Sources read (all S):
- **Clark**, *A Farewell to Alms*, chapters 4–5. Draft PDFs at
  https://faculty.econ.ucdavis.edu/faculty/gclark/Farewell%20to%20Alms/.
- **D&O**: Dennison and Ogilvie, "Does the European Marriage Pattern explain economic growth?", CESifo WP 4244
  (2013), https://www.ifo.de/DocDL/cesifo1_wp4244.pdf. It assembles 4,705 observations from 39 countries.
- **B&DZ**: Barbiera and Dalla-Zuanna, "Demographic systems of medieval Italy (6th–15th century AD)", *Population
  and Development Review* 2024 (open text).
- **V&V**: Voigtländer and Voth, "How the West 'invented' fertility restriction", UPF WP 1264,
  https://econ-papers.upf.edu/papers/1264.pdf.
- **E&O**: Edwards and Ogilvie, *Oxford Economic Papers* 2021 (ORA text).
- **Bailey 2024**: Bailey et al., "Girl power?", *JMEMS* 2024,
  https://ueaeprints.uea.ac.uk/id/eprint/97764/1/JMEMS_Girl_Power.pdf.
- **G&O**: Guinnane and Ogilvie, "Institutions and demographic responses to shocks: Württemberg 1634–1870", Yale
  EGC DP 962, https://ageconsearch.umn.edu/record/5977/files/dp080962.pdf.
- **S&W**: Sharp and Weisdorf, KU WP 07-20.
- **M&S**: Møller and Sharp, KU WP 08-16.
- **Klemp**: Klemp, KU WP 11-20.
- **Kurosu et al.**: Kurosu, Tsuya and Hamano, Keio 1999,
  https://koara.lib.keio.ac.jp/xoonips/modules/xoonips/download.php?koara_id=AA00260492-19990001-0013.
- **Hayami 1980**: same repository.
- **Munro's tables**: https://www.economics.utoronto.ca/munro5/14POPERMTables.doc.
- **Lee 1974**, *Demography* 11:563, abstract.
- **OWID**: "Child mortality in the past".

Wikipedia pages are named where used.

## Parameters at a glance

| Parameter | Value | Range | Unit | Basis | Conf. |
|---|---|---|---|---|---|
| women's mean age at first marriage, north-west and central Europe, 17th–18th c. | 26 | 24.3–28.5 | years | D&O T1; Clark T4.2 (§1) | h |
| same, eastern Europe and Russia | 20 | 17.5–22.7 | years | D&O T1 | h |
| same, Mediterranean, 17th–18th c. | 23 | 21.8–25.2 | years | D&O T1 | m |
| same, Europe 10th–15th c. (grand mean) | 18.8 | 15.5–19.3 | years | D&O, few observations | l |
| same, China c. 1800 | 19 | 17.5–22 | years | Lee and Wang via Clark; V&V | m |
| same, Japan, 18th–19th c. | 22 | 14.7–24.9 by village | years | Kurosu et al.; P (Broadberry) | m |
| husband older than wife | NW 2–3, Mediterranean 7–15, east 2–3 | | years | §1 | m |
| women never married (at 45–50) | NW 12 (5–29); east 2 (0.8–7.7) | | % | D&O T2 | h |
| men never married at 30 | England, Norway, Sweden 45; China 22 | | % | V&V | m |
| married share of women 15–49 | west ≈ 50; east and medieval England ≈ 70 | | % | Wikipedia, WEMP | m |
| complex (multi-couple) households | NW 9–16; east 45–63 | | % of households | D&O T3 | h |
| marital fertility, births to a woman married 20–44 | England 7.6, Scandinavia 7.7, Germany 8.6, France 9.1, China 5.0, Japan 5.2; Hutterite maximum 10.6 | | births | Clark T4.1 | h |
| crude birth rate | NW 27–35; early-marriage Europe 45–55; China ≈ 35; Japan ≈ 36 | | per 1,000 | Clark; B&DZ | m |
| infant mortality (first year) | England 0.17; France 0.21; Japan 0.25; London 0.30 | | share of births | Clark T5.2 | m |
| survival to 15 | England 0.69; France and Sweden 0.5–0.6; medieval Pistoia 0.44 | | share | Clark; OWID | m |
| e0 | England 35–38; France 28; China 26–28; Japan 33; London 23; medieval Italy 20–29 | | years | Clark; B&DZ | m |
| marriages against a grain-price shock, 4-year cumulative elasticity | England −0.11; France −0.61; Wildberg (Württemberg) −0.78 | | | Weir via G&O; G&O | m |
| marriages against the real wage | 1.4 (England 1541–1700); ≈ 0 after 1700 | | elasticity | Kelly via S&W | m |
| births against the real wage | 0.12–0.26 | | elasticity | Klemp; Lee and Anderson via Klemp | m |
| women 20–24 in life-cycle service | 33–51 | | % | Hajnal 1982 via V&V | m |
| pastoral share and marriage age | +0.15 pastoral share → +0.6–1.2 years | | | V&V | m |
| religious celibates, England 1530s | 12,000; one adult man in fifty | | | Bernard 2011 via Wikipedia | m |
| religious celibates, Tibet (20th c.) | 12% of men, 2% of women | | | Wikipedia, Tibetan Buddhism | m |
| widows among women at 30/40/50 | Florence 3/10/24 | without remarriage at e0 20: 21/43/65 | % | B&DZ | m |
| London births per death, 1580–1650 | 0.87 | | | Clark | m |
| e0 at which late marriage still replaces generations | 30–35 | | years | B&DZ | m |

## 1. Marriage regimes by region

**The pattern and its line.** The west European marriage pattern (Wikipedia, "Western European marriage pattern",
read; Hajnal 1965) has four features:
- late marriage for women, mid-to-late twenties;
- many never marrying;
- nuclear households set up at marriage (neolocal);
- life-cycle service before marriage.

Its eastern edge is Hajnal's line from Trieste to St Petersburg [U h].

The page gives:
- **Netherlands**, late 1400s to the Second World War: women about 27 and men about 30, at times 30 and 32; 25–30%
  never married [S m].
- **Amsterdam**, late 1400s to the 1660s: brides 23.5–25 [S m].
- **Canterbury**, 1619–60: median brides 22y9m and grooms 25y6m; means 24 and nearly 28 [S m].
- **Yorkshire**, 14th–15th centuries: most brides 18–22; urban brides early-to-mid 20s [S l].
- **Florence**: 97% of women married by 25 [S m].
- **Sweden**: about 20 in 1620–90, when 70% of women 15–50 were married; about 27 by the late 18th century [S m].
- **Married share of women 15–49**: about half in the west; about 70% in the east and in medieval England [S m].
- **Early 20th century**: women 20–24 married, 25% in the west against over 75% in the east [S h].

The page also says the theory is now "routinely criticised" and cites Szołtysek (2012) for diversity in
Poland-Lithuania [S m].

**Dennison and Ogilvie's compilation** (D&O, Tables 1–3) is the best single quantitative source.

*Women's mean age at first marriage, whole period [S h]:*

| Region | Countries and mean age |
|---|---|
| North and centre | Denmark 28.5, Iceland 28.0, Switzerland 27.0, Austria 26.8, Netherlands 26.6, Norway 26.6, Sweden 26.4, Belgium 26.4, Germany 26.3, Scotland 26.0, Finland 25.5, England 25.3, Bohemia 25.2 |
| France | north 25.4, centre 24.2, south 22.8 |
| Iberia | Portugal 25.2; Spain north 24.5, whole 23.3, south 22.1, centre 21.8 |
| Ireland | 24.3 |
| Italy | north 23.6, south 21.9 |
| East and south-east | Estonia 22.7, Poland 22.1, Greece 22.1, Ukraine 21.0, Slovakia 20.8, Bosnia 20.5, Hungary 20.4, Romania 20.3, Croatia 20.0, Bulgaria 19.7, Serbia 19.3, Russia 19.2 |

*By century [S m]:*
- Germany: 24.0 (16th), 25.1 (17th), 26.1 (18th).
- England: 24.8 (16th).
- France north: 15.5 (10th–15th, few observations), 21.6 (16th).
- France south: 18.1 (10th–15th).
- Italy north: 19.3 (10th–15th), 22.6 (17th), 24.9 (18th).
- Italy south: 19.5 (16th), 21.2 (17th).
- Russia: 17.5 (18th).
- Grand mean: 18.8 (10th–15th), 21.8 (16th), 24.8 (17th), 24.7 (18th).

*Women never married, % (Table 2) [S h]:*

| Region | Countries and share |
|---|---|
| Alpine and north | Austria 28.8 (38 in the 18th century), Iceland 25, Belgium 20.9, Switzerland 20.3, Scotland 18.8, Ireland 15.9, Bohemia 14.7, Norway 14.6, Sweden 12.1, England 12.0, Netherlands 11.8, Denmark 11.2, Germany 9.8 |
| South | Portugal 18.4, France south 13.0, Italy south 12.5, Italy north 12.1, Spain 11.9, France 11.8 |
| East | Poland 10.3, Russia 7.7, Greece 5.7, Hungary 4.3, Romania 2.9, Croatia 2.0, Ukraine 2.0, Serbia 1.3, Bulgaria 0.8 |

England's figure is 7.8 in the 16th century and 15.2 in the 17th [S h]. D&O cite Wrigley and Schofield for 5% among
those born about 1570 and 14–22% for cohorts from 1591 into the 17th century [S m].

*Complex households, % (Table 3) [S h]:*

| Region | Countries and share |
|---|---|
| North-west and centre | Germany 9.1, Bohemia 9.4, Netherlands 11.5, Scotland 11.7, France north 12.3, Ireland 12.8, England 15.4, Belgium 15.6, Austria 20.2, Sweden 27, Iceland 28.6, Norway 33, Finland 47.5 |
| South | Spain south 4.7, Greece 16.1, Italy south 20.2, France south 32.2, Spain north 34.1, Italy north 39.2 |
| East | Poland 29.1, Slovakia 40.5, Serbia 43.9, Estonia 45.9, Latvia 49.7, Croatia 50, Hungary 50.5, Belarus 53.5, Russia 63.4 |

D&O's thresholds for the pattern: women's age over 23, celibacy over 10%, complex households under 10% [S h]. The
regions do not line up neatly [S m]:
- Southern Italy married early into nuclear households.
- Northern and central Italy married later into complex sharecropping (mezzadria) households.
- Norway, Finland and Sweden combined late marriage with many complex households.

Their main finding is that the most extreme pattern (Germany, Austria, Switzerland) went with stagnation, not growth
[S m].

**Clark's comparison** (Table 4.2, about 1700–1800) [S h]:

| | Women's age at marriage | Births per married woman | Never married, % | TFR |
|---|---|---|---|---|
| Belgium | 24.9 | 6.8 | | 6.2 |
| France | 25.3 | 6.5 | 10 | 5.8 |
| Germany | 26.6 | 5.6 | | 5.1 |
| England | 25.2 | 5.4 | 12 | 4.9 |
| Netherlands | 26.5 | 5.4 | | 4.9 |
| Scandinavia | 26.1 | 5.1 | 14 | 4.5 |

A TFR of 4.9 means a birth rate of about 32 per 1,000; Belgium and France about 40 [S m]. Other features [S m]:
- illegitimacy 3–4%;
- the pattern avoided a third to a half of potential births (Flinn).

**England over time** (P, Wrigley et al. 1997, in `early_modern_economy_and_world.md`; Munro's tables [S m]):
- Women 24.0–26.3 and men 25.3–29.3 by decade across 1590–1839.
- Colyton women: 27.0 (1560–99), 30.0 (1647–59), 30.7 (1700–19), 26.3 (1750–69), 23.3 (1825–37).
- Clark: women's age 23.4 in 1800–50 against nearly 26 in the 17th century; 7% never married by then [S h].
- English testators of 1620–40 [S m]:

  | | Testators' age at marriage | Wives' age | Never married | Births |
  |---|---|---|---|---|
  | poorer | 27.5 | 25.0 | 9% | 4.2 |
  | richer | 27.4 | 23.6 | 5% | 5.8 |

The national mean moved only about 1.5 years in 150 years while celibacy rose from about 5% to 15–20% and fell
back. In England celibacy carried much of the adjustment [C m].

**Mediterranean.** The Mediterranean pattern had young brides, older grooms and frequent complex households:
- **Tuscany 1427**: women 18, men about 27 (P).
- **Florence 1250–1350**: women 15, men 30 (B&DZ [S m]).
- **Farfa about 820**: women 21, men 25 [S l].
- **Florentine Catasto of 1427**: almost everyone married. Unmarried at 47–52 were 0.45% of men and 0.50% of women
  [S m].
- **Italy 1370–1470**: ages *rose* by 4–5 years, to about 20 for women and 25 for men in the 15th century [S m].
- **The Monte delle doti** (Florence 1425) was a public dowry fund that answered post-plague dowry inflation
  (Wikipedia, Monte delle doti) [S m].

The age gap of 7–15 years makes young widows common and makes the remarriage rule matter (§3).

**Eastern Europe and Russia.**
- Universal, early marriage into complex households: D&O Russia 19.2 (17.5 in the 18th century), celibacy 7.7%,
  complex households 63.4% [S h].
- Wikipedia, "Serfdom in Russia": the legal minimum was 13 for girls and 15 for boys, raised to 16 and 18 after
  1830; peasant women married around 19; before 1812 landlords barred marriage off the estate [S m].
- The 1678 census counted 950,000 households for 10.5–11.5 million people, 11–12 per *registered* household [S m].
  That is a fiscal unit, not a co-resident one [C].
- Czap's Mishino estate: mean household size about 8–9 [U m].
- Szołtysek finds western-type late marriage in parts of the Polish-Lithuanian Commonwealth, so the line is a
  gradient [S via Wikipedia, m].

**The Islamic world.**
- Quantitative ages are thin.
- Wikipedia (Islamic marital jurisprudence; Divorce in Islam) [S m]:
  - khul' (divorce initiated by the wife) was the main form of divorce in Mamluk Egypt and the Ottoman Balkans;
  - polygyny was a small minority among Ottomans;
  - girls married before 14 were more often orphans.
- The mahr (dower) is paid to the bride [S h].
- Roman Egypt is the nearest measured analogue (Clark [S m]):
  - women married at about 17.5;
  - births 40–44 per 1,000;
  - divorced and widowed women rarely remarried, which cut TFR from about 8 to 6.
- Mamluk Cairo had frequent divorce and remarriage (Rapoport 2005) [U m].
- Ottoman Anatolian brides about 15–20 [U l].

**India.**
- Women about 13 at marriage (P, Broadberry 2013 T9). Cohabitation began later, after the *gauna* [U m].
- Manu forbade widow remarriage and approved child brides (Wikipedia, Women in Hinduism) [S m]. The rule bound upper
  castes; lower castes often allowed it [U m].
- Widowhood cut Indian female fertility by 16% in 1901 (Coale, via B&DZ) [S m].
- Households were joint (Mitakshara coparcenary) [U m].

**China.**
- Lee and Wang (via Clark) [S m]:
  - women married at 19 and 99% married;
  - men at 21, and about 84% married.
- V&V [S m]:
  - women unmarried at 30: 4% in Beijing, 1% in Liaoning;
  - Qing noblewomen married at 15.5–19 in the 17th century and 22 by 1840;
  - early 20th century: women 17.5, men 21–22;
  - about 22% of men unmarried at 30 in 1800, against 45% in England, Norway and Sweden.
- Broadberry: women 18.6 (P).
- Female infanticide made brides scarce: about 20% of men never found one (Clark) [S m].
- Households: the joint household was the ideal and stem households were common. Brothers divided the property at
  the father's death (*fenjia*) [U h].
- Mean household about 5–6 [U m].

**Japan.**
- Kurosu, Tsuya and Hamano 1999 [S m]:

  | Place | Women | Men |
  |---|---|---|
  | all villages (range) | 14–25 | 17–28 |
  | Shimomoriya and Niita (north-east), 1716–1870 | 16.7 (natives 14.7) | 20.8 |
  | Nishijo (centre), 1793–1869 | 22.5 | 28.8 |
  | Nomo (south-west fishing village) | 24.9 | |

  - Ages rose from the north-east to the south-west, "another Fossa Magna".
  - 94–99% had married by 50.
  - Remarriage was common everywhere; divorce was more common in the north-east.
- Service away from home (*hōkō*) raised the age: in Nishijo, daughters of landless households married at 23.2
  against 19.4 for landlords' daughters (Hayami 1980) [S m].
- Return from service [S m]:
  - north-east: about 90% returned;
  - Nishijo: about 50% of men and about 15% of women.
- Households were stem households (*ie*), in which one heir, usually the eldest son, inherits (Wikipedia, Ie) [S h].
- Mean household about 4.5–5 [U m].

**The steppe.**
- Bride-price (*kalym*) was paid in livestock (Wikipedia, Bride price) [S m].
- The levirate married a widow to her husband's brother (Wikipedia, Levirate marriage). The page cites work by Ruth
  Mace linking it to lower population growth [S l].
- Polygyny among the elite [U h].
- The household was a tent of a nuclear or stem family inside a camp (*ail*) [U m].
- No marriage ages were found. Early marriage is presumed [U l].

**When the north-western pattern appears: the debate.**
- Hajnal (1965) dated the pattern to about the 16th century; by 1982 he traced it perhaps four centuries further back
  (E&O) [S m].
- Smith argues for a medieval origin; Goldberg finds that urban women married later but rural women did not [S m].
- Hatcher, Razi, Bailey, Mate and Benedictow hold that marriage was early until after 1500 [S m]:
  - high mortality required it;
  - the Black Death made earlier marriage possible.
- E&O: there is no consensus that the pattern arose after the Black Death [S m].
- Bailey 2024 [S m]:
  - finds no evidence of more female servants after 1350, nor of the pattern before 1550;
  - by 1600: women about 25, about 15% never married, about half of young women single servants;
  - before the plague, at Weston (Bennett), poor and landless serfs married late or not at all, so want, not
    opportunity, delayed their marriages;
  - three scenarios: a transition in the 1350s–1450s, one in 1450–1550, or fluctuation over 1250–1550.
  - The pattern by 1450 together with plague-era mortality would have made population "plummet".
- V&V argue the opposite: the post-plague pastoral shift created female service and so the pattern (§2) [S m].
- B&DZ supply the constraint that settles part of the debate:
  - At e0 about 20, late marriage cannot replace generations unless women marry at 20 or earlier and young widows
    remarry.
  - At e0 30–35, the following is viable: women marrying at 20–25, husbands 3–5 years older, 10% or more never
    marrying, and half of young widows not remarrying [S m].

So the pattern is a response that high mortality forbids and lower mortality permits. Its full form is visible in the
16th century [C m].

## 2. How nuptiality answered conditions

**Elasticities and lags.**
- S&W:
  - The crude marriage rate against the wheat price is about −0.5 in England until the late 1600s. Then marriage
    becomes exogenous to prices, and the link turns positive in the 19th century [S m].
  - They cite Kelly (2007): marriages against the real wage 1.4 in 1541–1700, using weather as the instrument, and
    insignificant in 1701–1800 [S m].
- Klemp: births against the wage 0.26, against the price +0.036; Lee and Anderson (2002) give 0.123–0.14 [S m].
- M&S: the preventive check through marriages is strongly significant in England in 1560–1760; the positive check is
  weak [S m].
- Clark: there is no decade-level link between the birth rate and income in England 1540–1800 [S m].
- G&O (Table 3), four-year cumulative elasticities of marriages to a rye-price shock:

  | Place | 1634–88 | 1689–1795 | 1796–1870 |
  |---|---|---|---|
  | Wildberg | −0.18 | −0.70, significant from year 1 | +0.13 |
  | Ebhausen | −0.20 | −0.23 | ≈ 0 |

  [S m]. "A ten percent increase in grain prices reduces marriages by nearly 7 percent after four years" [S m].
- They compare Weir (1984), 1740–89: France −0.608, England −0.113 [S m]. Württemberg's preventive check was the
  strongest. In Wildberg and Ebhausen, community councils refused marriage to anyone who could not show a living:
  - land to inherit;
  - a guild mastership;
  - "a niche".
- Marriage restrictions became state law after 1800 (*politische Ehekonsens*), were eased from 1862 and were
  abolished in 1870. Mass emigration followed [S h].
- Württemberg, other elasticities [S m]:
  - fertility to prices: −0.1 to −0.23 over four years;
  - mortality to prices in 1689–1795: +0.44 to +0.98, significant in years 1–2.
- Lags:
  - marriages answer in the year of the shock and the next two;
  - births follow a year later;
  - by year four most of the effect is in [C from the G&O tables, m].

**The post-plague "golden age".**
- English real wages rose by half or more and up to double from the 1340s to the 1440s [U h].
- V&V: southern Europe regained its pre-1350 population by the 1500s, England not until the 17th or 18th century
  [S m].
- The earlier research (P, `early_modern_economy_and_world.md`, calculated from its table) gives the 1340 level
  regained:

  | Region | Regained about |
  |---|---|
  | Low Countries | 1450–1500 |
  | Spain | 1500–50 |
  | Germany | 1550–1600 |
  | Italy and France | 1600 |
  | England | 1630 |

  So recovery took 100–150 years at the fastest and 250–280 at the slowest [C m].
- B&DZ: Italy's population stagnated from the 14th to the 16th century because plague recurred, not because of
  marriage [S m].
- Statures were higher when population was low [S m].
- The obvious prediction, that high wages and vacant holdings bring early marriage and quick regrowth, fails
  in England. Two readings compete:
  1. Recurrent plague, often worst among the young, kept mortality high, and marriage was early but not early enough
     (Hatcher, Razi, Bailey) [S m].
  2. Pastoral conversion raised demand for female servants and delayed marriage (V&V):
     - the pastoral share rose from 47% to 70% between the 1270s and the 1450s;
     - grain acreage fell 15%;
     - livestock rose by up to 90%;
     - one SD more pastoral land in 1290 meant a 10–15% larger drop in taxpayers between 1377 and 1381;
     - pastoral farming raised marriage age by more than four years;
     - each +0.15 of pastoral share meant 0.6–1.2 years later marriage [S m].
- Bailey's evidence that servants were mostly male in 1379–81 weakens (2) [S m].
- In Italy ages rose after the plague because dowries inflated and patrilineal strategies tightened. Florence's dowry
  fund (1425) and the Innocenti foundling hospital's dowries (1445) belong to this (Wikipedia, Ospedale degli
  Innocenti) [S m].
- **Post-crisis marriage booms**: after 1348–50, marriages in Italian and English series doubled or tripled for one
  to three years as widows and widowers remarried and heirs married into vacant holdings [U m].

**Life-cycle service.**
- Hajnal (1982, via V&V), women 20–24 in service [S m]:

  | Country | Women 20–24 in service |
  |---|---|
  | Denmark | 51% |
  | Iceland | 44% |
  | England | 40% |
  | Holland | 36% |
  | Norway (both sexes) | 33% |

- Kussmaul (via V&V): up to half of English boys and girls aged 15–25 were servants [S m].
- 65% of servants married just before or just after their last contract [S m].
- One English bride in seven was pregnant at marriage [S m].
- Annual servants were about 46% of male workers (Humphries and Weisdorf, P).
- Bailey 2024 [S m]:
  - Servants were as much male as female: 68% of the servants in the 1379/1381 poll taxes were male in Essex and 57%
    in South Erpingham.
  - By 1600 about half of young women were single servants.
- Service is a north-western and Japanese institution. It was rare where the young married into their parents'
  household [C m].

**A holding or a workshop as the condition of marrying.** Where households were set up at marriage, a couple needed
a living: a holding, a cottage with common rights, a mastership or steady wages. Three mechanisms, each attested:
1. **Inheritance or tenancy.**
   - Heirs married when the holder died or retired.
   - A daughter married when her dowry was ready.
   - Weston before the plague: the landless married late or never (Bennett, via Bailey [S m]).
2. **Guild and community permission.**
   - Württemberg's councils (G&O [S h]).
   - Guild rules that kept journeymen single until mastership [U h].
3. **Lords' control.**
   - Merchet fines on serf marriages in England [U h].
   - Russian landlords barring marriage off the estate before 1812 [S m]. They also pressed early marriage because
     dues were levied on couples (*tiaglo*) [U m].

## 3. Fertility within marriage, and the other brakes

**Marital fertility.** Clark Table 4.1, births per married woman per year, by age [S h]:

| | 20–24 | 25–29 | 30–34 | 35–39 | 40–44 | Total 20–44 |
|---|---|---|---|---|---|---|
| Hutterites (maximum) | .55 | .50 | .45 | .41 | .22 | 10.6 |
| England | .43 | .39 | .32 | .24 | .15 | 7.6 |
| France, Belgium | | | | | | 9.1 |
| Germany | | | | | | 8.6 |
| Scandinavia | | | | | | 7.7 |

Other marital-fertility facts:
- North-west Europe: 8.3 for 20–44 [S h].
- China 5.0 and Japan 5.2; their rates at 20–24 were only .24–.29 [S h].
- Last birth at about 34 in China against nearly 40 in Europe [S m].
- Marital fertility by the elite's age is in `demography_and_succession.md` (P).
- **England, 1580–1800**: birth rate 28–38 per 1,000 and death rate 22–30 (P); 27 in the 1650s with TFR 3.6
  (Clark) [S m].

**Birth intervals and breastfeeding.**
- Lactational amenorrhoea lasts as long as suckling is intense. Exclusive breastfeeding protects for about six months
  (failure under 2%), and longer with declining reliability (Wikipedia, Lactational amenorrhea) [S h].
- Natural fertility (Henry) varies mainly through the interval between births (Wikipedia, Natural fertility) [S h].
- Typical intervals [U m]:
  - 24–30 months where mothers breastfed for a year or more;
  - 30–36 months or more where they nursed for two to three years (East Asia, much of India);
  - 15–20 months where infants were not breastfed (parts of Bavaria and Flanders) or were sent to wet nurses
    (French towns).
- Not breastfeeding roughly doubled infant mortality: Bavarian infant mortality was 30–40% [U m].
- So long nursing cuts births and infant deaths together [C m].

**Infanticide, exposure and abandonment.**
- Liaoning: female infanticide took 20–25% of girls, more when grain was dear (Lee and Campbell, via Clark) [S m].
- Japan: *mabiki* ("thinning") (Wikipedia, Infanticide) [S m].
- Late-medieval European sex ratios suggest some hidden infanticide (same page) [S l].
- Foundlings:
  - Paris foundlings died at about 50% in infancy, worse in the hospitals [S m];
  - Florence's Innocenti opened in 1445 [S h];
  - abandonment reached 10–30% of baptisms in some 18th-century Italian, Spanish and French towns [U m].
- **Adoption.** Japanese households adopted adult heirs, often a son-in-law (*mukoyōshi*), so the stem household
  continued without a natural son [U h]. Adoption kept households going but did not add births.

**Widow celibacy and remarriage** (B&DZ [S m]):
- Widows among all women:

  | | At 30 | At 40 | At 50 |
  |---|---|---|---|
  | Florence | 3% | 10% | 24% |
  | Legnago | 4% | 13% | 24% |
  | Without remarriage, at e0 20 | 21% | 43% | 65% |

  "Determined by the high propensity to remarry".
- Where widows did not remarry, fertility fell: by about a quarter in Roman Egypt [S m] and by 16% in Hindu India in
  1901 [S m].
- In England about a quarter to a third of 16th-century marriages were remarriages for one partner, fewer later
  [U m].

**Religious celibacy.**
- England in the late 1530s [S m] (Wikipedia, Dissolution of the monasteries, citing Bernard 2011):
  - nearly 900 houses holding "some 12,000 people": 4,000 monks, 3,000 canons, 3,000 friars and 2,000 nuns;
  - "one adult man in fifty was in religious orders".
- Secular clergy roughly doubled the clerical total [U m].
- Women in houses were about 0.4% of adult women [C from 2,000 nuns and the page's 500,000 adult men, assuming as many adult women, l].
- Tibetan Buddhism: monks were 12% of men and nuns 2% of women in the 20th century (Wikipedia) [S m].
- Italian patrician daughters [U m]:
  - In Venice and Milan, half or more of patrician daughters entered convents in the 16th–17th centuries, because
    dowries had inflated.
  - Florence's convents held perhaps a tenth of the city's women about 1550.
- Spain's 1591 and 1797 censuses counted clergy and religious at 1–1.5% of the population [U m].
- Monks' e20 in England in 1440–1540 was 27, lower than that of lay tenants (Clark Table 5.3) [S m].
- Religious celibacy was large only among elites and in a few societies. Its demographic weight was in the marriage
  market of the propertied, not in national birth rates, except in Tibet [C m].

## 4. Mortality by age, and the shape of the population

**Life tables.** Clark Table 5.2 [S m]:

| | e0 | e20 | Infant mortality, % | Dead before 15, % |
|---|---|---|---|---|
| Pistoia, medieval | 29 | 25 | 21 | 56 |
| England 1550–99 | 38 | 33 | 18 | 30 |
| England 1650–99 | 35 | 31 | 18 | 32 |
| England 1750–99 | 38 | 34 | 17 | 30 |
| France 1750–89 | 28 | – | 21 | – |
| Anhui 1300–1880 | 28 | 33 | – | – |
| Beijing 1644–1739 | 26 | 30 | – | – |
| Liaoning | 26 | 35 | – | – |
| Rural Japan 1776–1815 | 33 | 37 | 25 | 50 |
| London 1750–99 | 23 | – | 30 | – |

Further numbers:
- England's infant mortality was 169 per 1,000 in 1580–1649 [S h].
- 69% of English children reached 15 [S h].
- OWID (Volk and Atkinson) [S m]:
  - across historical populations about 27% died in the first year and about half before 15;
  - Sweden 1750–80: 40% died before 15;
  - France 1600–1700: 40–50%.
- Clark, adult e20 (Table 5.3) [S m]:

  | Group | e20 |
  |---|---|
  | English tenants 1300–48 (Razi) | 28 |
  | English tenants 1350–1400 | 32 |
  | monks 1440–1540 | 27 |
  | testators 1600–40 | 35 |
  | Liaoning 1792–1867 | 35 |

- Medieval Italy: e0 about 20 with high adult mortality and births about 50 per 1,000 (B&DZ) [S m].
- **Wealth.** Testators' e25 was 33.5 for those worth £500 or more against 27.2 for those worth £25 or less [S m].

**Maternal deaths.** About 10–15 per 1,000 births in 17th-century England, a lifetime risk of 5–7% for a woman
with six births (Schofield 1986) [U m].

**Town and country.**
- London 1580–1650: 0.87 births per death, "without migration the population would have declined by a half percent
  every year" [S h].
- London's e0 in the late 18th century was 23, and 30% of infants died in their first year [S h].
- Ipswich, Colchester and Bury St Edmunds against their countryside [S m]:
  - "life expectancy at age 25" was 50.3 in the towns against 56.2 in the country (Clark gives these as ages at
    death);
  - 64% against 67% of children survived to the father's will;
  - "the lower reproduction rate of those in the towns owed mainly to differences in fertility": town fathers had
    4.3 children against 5.1 in the country.
- In London, parish wealth explains 62% of the variation in infant mortality [S m].

**Age structure** (B&DZ Table, shares in % [S m]):

| Population | 0–12.5 | 12.5–22.5 | Older | Births per 1,000 | TFR | Women's age at marriage |
|---|---|---|---|---|---|---|
| Upper Provence 813 | 34 | 22 | 44 | 51 | – | 21 |
| Legnago 1430 | 37 | 21 | 42 | 55 | 7.5 | 21.1 |
| Tuscany 1427 | 32 | 15 | 53 | 47 | – | 18 |
| England 1696 | 27 | 17 | 56 | 32 (e0 34.1) | 4.5 | 26 |
| France 1740 | 28 | 18 | 54 | 40 (e0 24.7) | 5.5 | 26 |

- Coale–Demeny West stationary populations at e0 20, 30 and 40 [S m]:

  | e0 | Under 12.5 | Births per 1,000 | TFR |
  |---|---|---|---|
  | 20 | 31% | 50 | 6.5 |
  | 30 | 26% | 33 | 4.4 |
  | 40 | 23% | 25 | 3.4 |

- Domesday (1086): 37.5% were under 15 [S l].
- Tuscany's small 12.5–22.5 band in 1427 (born about 1405–15) is probably the dent left by the plague of 1400 and the outbreaks of the 1410s–20s, which struck these cohorts as children [C l; plague years U].

**The dent and its echo.**
- A crisis that kills all ages alike leaves the shape of the population unchanged. Dents come from three sources:
  - mortality that strikes by age: children's plagues, famine among the young and old, war among young men;
  - lost births during and just after the crisis;
  - the boom of marriages and births after it.
- The 1361 *pestis secunda* was remembered as the children's plague (*mortalité des enfants*), because those born
  since 1348 had no immunity [U h].
- Lee 1974: "When cohort fertility depends on relative cohort size, or when period fertility depends on labor force
  size, fluctuations of forty or more years replace the traditional 'echo' or generation-length cycle" [S h].
  - Where marriage answers places, as in north-west Europe, the echo is damped and smeared into long waves.
  - Where marriage is universal it is a generation-length echo.
- Echo spacing and decay:
  - The echo arrives one generation later, at the mean age of mothers at childbirth: about 31–32 with late marriage
    and about 27–28 with early marriage [C m].
  - The spread of mothers' ages, a standard deviation of about 6–7 years, halves the echo's amplitude each generation
    [C l].
  - A dent is visible in the age pyramid for about 60–80 years, as long as the dented cohort lives. Its echo is
    hard to see after the second generation [C m].

## 5. Inheritance customs and their effects

**Impartible and partible.**
- German custom (de.wikipedia, Realteilung; Anerbenrecht) [S m]:
  - **Realteilung** (partible inheritance) held south and west of a line Aachen–Bonn–Marburg–Erfurt: the Palatinate,
    Hesse, Franconia, Baden, Württemberg, Thuringia and the Rhine province.
  - In Altwürttemberg sons and daughters divided equally.
  - Hesse passed holdings over about 5 ha undivided.
  - **Anerbenrecht** (impartible inheritance) arose in the late High Middle Ages, after holdings had been divided
    down to sixteenth-farms.
  - Under Anerbenrecht, heirs who did not inherit were paid out below the farm's value. They became farmhands,
    craftsmen, seafarers, emigrants or settlers.
  - Junior right (the youngest son inherits) held in Pfronten, Ravensberg (1669) and the Wesermarsch.
- England and Wales (Wikipedia, Gavelkind) [S h]:
  - Kent's gavelkind divided land equally among sons, gave the widow half and let a tenant convey at 15.
  - Welsh *cyfran* divided land equally among all sons, illegitimate ones included.
  - Primogeniture came in with Norman feudal tenure.
  - Peasant customs varied by manor, and some used Borough English (the youngest son inherits) [U h].
- Elsewhere:
  - Islamic law fixes shares for all heirs, a daughter getting half a son's share. That divides holdings, and
    endowments (*waqf*) were partly a way round it [U h].
  - China: brothers divided equally [U h].
  - Japan: the stem household's single heir [S h].
  - Russia: the commune redistributed land by household labour strength (later centuries) [U h].
  - India: the joint coparcenary [U m].

**Fragmentation.**
- In the Neckar district in 1933, 84% of holdings were under 5 ha and 45% under 2 ha. Their holders lived from
  side-occupations as weavers and day labourers (de.wikipedia, Realteilung) [S m].
- Partible inheritance lets the young marry on fractions of holdings, so the land holds more households, each with
  less land. It feeds rural industry rather than emigration [U m, Habakkuk 1955].
- A study for Baden-Württemberg found no clear link between the inheritance rule and emigration (de.wikipedia)
  [S m]. The out-migration effect is therefore weak or depends on other conditions [C m].

**Younger sons and the outlets.**
- Under impartible inheritance, the young who did not inherit went:
  - into service;
  - to towns;
  - into armies and the church;
  - to colonies.
- See the Anerbenrecht list above [S m] and the characters design for elite younger children (P).
- **Elites.** Primogeniture made younger sons available to the church and war, and the dowry made daughters a cost:
  - Italian patrician convents [U m];
  - the Florentine dowry fund [S m].

**Dowry and bride-price.**
- Dowry: in Europe and among Hindu upper castes, the bride's family pays [U h]. Dowry inflation after the plague in
  Italy delayed men's marriage and filled convents [S m for the fund; U for convents].
- Bride-price: on the steppe the groom's family pays [S m]; also in parts of Africa and South-east Asia [U h].
  Bride-price delays the marriage of poor men; it encourages polygyny where wealth is unequal [U m].
- The Islamic mahr is the bride's own property [S h].

**Effect on household formation.**
- Impartible inheritance with neolocal marriage gives a stem-like succession:
  - the heir marries when he takes over;
  - siblings leave or stay single;
  - Austrian and Swiss celibacy of 20–29% is the extreme case (D&O) [S h; the link is C m].
- Partible inheritance with neolocal marriage gives many small households and earlier marriage.
- Joint households (Russia, Balkans, China, India) marry everyone young inside the household and divide it later.

## 6. Towns

**Natural decrease.**
- London 1580–1650: 0.87 births per death, −0.5% a year without migrants [S h].
- The earlier research gives, both [U]:
  - urban natural decrease of about −0.5% a year in towns of 10–50k and about −1% above 100k (P,
    `land_and_settlement.md`);
  - about 1% a year immigration needed (P, `church_towns_estates.md`).
- Sharlin (1978) argued that much of the urban deficit was an artefact. Temporary migrants (servants, journeymen)
  died in town but married and had children elsewhere or late. Native townspeople roughly replaced themselves
  [U m].
- Clark's testators show town fertility mattered more than mortality [S m].
- A medieval survey (St Petersburg University, 2019) [S l]: cities depended on "a constant influx of people" because
  of low birth and high death rates.

**Migrants needed.**
- London took about 8,000 net migrants a year in 1650–1750, about 2% of its population (Wrigley 1967, P [U]).
- Wrigley's estimate: one adult English person in six lived in London at some time [U m].
- Settlement's calibration asks for 1.5–2.5% a year for a 400k town (P).

**Where they came from and how far.**
- Most moves were short. Parishes turned over 50–60% of their people in 10–12 years, and most moves were under
  20–30 km (P, `land_and_settlement.md`).
- London's apprentices came from all of England in the 16th century, with a median distance of 100+ miles. They came
  increasingly from the home counties by 1700 [U m].
- Women migrated younger and shorter as servants, so north-west European towns had more women than men, about 80–90
  men per 100 women [U m].
- Mediterranean towns, with less female service, were more balanced or male-heavy [U l].

## 7. What a simulation can honestly quantify

**Well grounded:**
- regional women's ages at marriage and celibacy shares in Europe (D&O, 4,705 observations);
- England's vital rates;
- the marital fertility schedule;
- e0, infant mortality and survival to 15 in a dozen populations;
- London's natural decrease;
- the four-year price elasticities of marriage for England, France and Württemberg;
- life-cycle service in north-west Europe.

**Roughly grounded:**
- ages at marriage in China, Japan and India;
- the post-plague recovery times;
- the size of religious houses;
- fragmentation under partible inheritance;
- town catchments.

**Guesses that must stay visible:**
- ages at marriage and household size on the steppe and in the Islamic world;
- remarriage rates outside Europe;
- the strength of the pastoral-service channel, which Bailey disputes;
- how far mortality falls as wages rise outside crises.

**What cannot be modelled honestly:**
- individual households;
- couples' strategies;
- deliberate fertility control within marriage before the 18th century (Henry's natural fertility holds);
- the moral economy of illegitimacy;
- the sex ratio below the regional level.

## Patterns for the model

1. **Marriage is the brake in the north-west, mortality elsewhere.**
   - Under neolocal custom, a couple needs a place. The married share of young women answers wages and vacant places
     within one to four years, by up to 0.6–0.8 of a price shock where communities policed marriage.
   - Under joint households it barely answers. Mortality, infanticide and famine do the work.
2. **Mortality permits late marriage.**
   - At e0 about 20 every regime marries women young and remarries widows.
   - At e0 30–35 late marriage and 10–25% celibacy are viable.
   - With England's life table scaled up or down and the fertilities of §3 [C, family.md §4]:
     - early marriage at TFR 6.5–7 stands still only at e0 of about 18–20;
     - the north-western pattern at TFR 4–4.8 stands still at e0 of about 25–31.
   - High adult mortality also frees holdings. A model in which marriage age answers vacant places and recent adult
     deaths reproduces both readings of the debate without dates:
     - early marriage in the plague centuries;
     - the full north-western pattern once plague recedes and land fills.
3. **Celibacy moves more than age.** In England the mean age moved about 1.5 years in 150 years while celibacy moved
   from 5% to 15–20% and back.
4. **Births per head follow three numbers.** The married share of women 15–44 times marital fertility times the
   share of women 15–44 reproduces regional birth rates:
   - north-west: 0.22 × 0.5 × 0.30 ≈ 33 per 1,000;
   - early marriage: 0.21 × 0.75 × 0.31 ≈ 49;
   - China: 0.21 × 0.75 × 0.20 ≈ 32 before infanticide [C m].
5. **Age matters at three points:**
   - infants and small children, where most deaths fall;
   - 15–29, the servants, recruits, migrants and the marrying;
   - the old.

   Dents come from age-selective crises and from booms. The echo is damped within two generations. Where marriage
   answers places, the echo is smeared into long waves (Lee).
6. **Recurrent plague strikes the young** because older survivors are immune. This needs immunity from the disease
   system, not a separate rule.
7. **Inheritance decides who leaves.**
   - Impartible: one heir per holding. The rest serve, stay single or leave.
   - Partible: holdings split, more marry, more stay, and holdings fragment until side-employment carries them.
   - The emigration effect is weak in the evidence.
8. **Towns are sinks partly through lower fertility.** Late marriage, single servants and the temporary young count
   as much as death. A town of 400k needs about 2% a year of migrants, mostly young, mostly from within a few days'
   travel, with women from closer by.
9. **Religious celibacy matters in the marriage market of elites and in Tibet.** Elsewhere it is a few per cent of
   adults.

## Not verified

- **Household sizes:**
  - England 4.75 (Laslett);
  - Mishino 8–9 (Czap);
  - Florence about 3.8 urban, 5+ rural;
  - China 5–6;
  - Japan 4.5–5.
- **Ages at marriage outside the sources read:**
  - Ottoman and Mamluk ages and remarriage (Rapoport);
  - Indian cohabitation age (*gauna*);
  - steppe marriage ages and household forms;
  - lower-caste widow remarriage.
- **Marriage booms and plague history:**
  - post-1348 marriage booms "doubling or tripling";
  - the 1361 "children's plague" naming and its age pattern.
- **Breastfeeding and abandonment:**
  - birth intervals by breastfeeding regime;
  - Bavarian infant mortality 30–40%;
  - foundling shares of 10–30% of baptisms.
- **Religious celibacy and remarriage in Europe:**
  - secular clergy doubling the English religious total;
  - Venetian and Milanese convent shares;
  - Florence's nuns about 1550;
  - Spanish clergy in 1591 and 1797;
  - English remarriage shares (a quarter to a third of marriages).
- **Maternal mortality** of 10–15 per 1,000 births (Schofield).
- **Towns:**
  - Sharlin's migration hypothesis and its critics;
  - London's 8,000 migrants a year;
  - the 10–50k and 100k+ urban deficits;
  - the apprentices' distances;
  - urban sex ratios;
  - one adult in six living in London.
- **Lords, guilds and inheritance:**
  - merchet;
  - the Russian *tiaglo* incentive;
  - guild celibacy rules;
  - Borough English;
  - Islamic, Chinese, Russian and Indian inheritance rules as summarised;
  - Habakkuk's thesis.
- **Not read directly:** Kelly (2007), Weir (1984), Hajnal (1982), Kussmaul and Lee and Wang. They were read only as
  cited by S&W, G&O, V&V and Clark.
- **Calculations of low confidence:** the echo's spacing and halving per generation.
- **Hajnal's line** from Trieste to St Petersburg.
