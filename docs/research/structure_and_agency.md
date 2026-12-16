# Structure and agency: how much people mattered, and what decided instead (1300–1750)

Evidence for pillar 8 and `docs/design/structures.md`. The design note and `docs/reviews/great_man_audit.md` cite this
note as R§n.

Conventions:
- **[read]**: read at the URL given (by me or a research helper).
- **[2nd]**: quoted in a source that was read.
- **[unverified]**: from memory or a snippet.
- **[calc]**: my arithmetic.

The web-search allowance ran out early. Sources were reached by direct URL, so paywalled books (Stone, Aylmer,
Brewer, Findley, Mousnier) are second-hand or marked.

## Parameters for the game

| parameter | suggested value | plausible range | unit | source | conf. |
|---|---|---|---|---|---|
| ruler_effect_territory | +0.16 | +0.11 (OLS) to +0.18 | log territory change per reign, per SD of ruler ability, unconstrained | Ottinger & Voigtländer 2025 (IV) | medium-high |
| ruler_effect_towns | +0.14 | +0.10 to +0.16 | log urban population change per reign, per SD | same | medium |
| ruler_effect_constrained | ≈ 0 | −0.07 to +0.05 | net effect under parliamentary constraint | same, Table 5 [calc] | medium |
| leader_growth_effect | 2.1 autocracy, 0 democracy | 1.0–2.1 | pp growth a year per SD of leader | Jones & Olken 2005 | high (post-1945) |
| hereditary_growth_effect | +1.0 weak constraints, 0 strong | | pp a year | Besley & Reynal-Querol 2017 | medium |
| personalness π | 1 personal; 0.05–0.2 constrained | 0–1 | multiplier on ruler effects | [calc] from the rows above | medium |
| deposed_share_by_law | 16% / 49% / 57% | | primogeniture / elective / agnatic seniority, 1000–1800 | Kokkonen & Sundell 2014 via `demography_and_succession.md` | medium |
| reign_length_1300s | West ≈ 21.6, Islamic world 11.3 | | years | Blaydes & Chaney 2013 [calc] | medium |
| monarchs_violent_death | 0.22 (murder 0.15) | | share of 1,513 monarchs | Eisner 2011 | high |
| numbers_effect_battle | +2 | +1.5 to +3 | pp of win chance per +10% men at ≈2:1 | Rotte & Schmidt 2002 | medium |
| numbers_alone_accuracy | 0.54 | | share of battles called right | Arsht 2019 | low |
| leadership_coded_effect | +46 (upper bound, hindsight) | +10 to +46 | pp of win chance | Rotte & Schmidt | low |
| morale / intelligence / logistics | +26 / +25 / +20 | | pp of win chance | same | low-medium |
| commander_sd_effect (target) | +7 | +5 to +10 | pp of win chance per SD at even odds | [calc] | low |
| top_commander | 0.39 (Napoleon); most ≈ 0 | | wins above replacement per battle | Arsht 2019 | low |
| psi_form | MMP × EMP × SFD, equal weights | exponents vary when fitted | | Goldstone 1991; Turchin et al. 2017 | medium (form), low (weights) |
| instability_by_phase | 0.6 growth, 3.8 decline | 0.47–0.80; 2.4–6.7 | events per decade | Turchin 2009 | medium |
| secular_cycle | 200–300, bursts every ~50 | 40–60 | years | Turchin 2005, 2011 | medium |
| lay_landlords_england_1310 | 11,250 households, ≈1.3% of people | | | Campbell 2005 [calc] | high |
| elite_incomes_1310 | earl 1,600; baron 260; knight 40; gentry 15 | | £ a year | same | high |
| elite_1436 | 2,184 laymen at £20+, 51 peers at ≈£768 | | | Gray 1934 (bands [unverified]) | medium |
| peers_england | 57 (1558), 55 (1603), 126 (1628), 121 (1641) | | | Stone [unverified] | medium-low |
| gentle_share_1688 | 2.8%; lord/labourer income 187 | | | King [calc] | high |
| french_officers | 4,041 (1515), 19,400+ (1573), ≈40,000 (1665) | | | Mousnier via Pollack; Nagle [2nd] | medium |
| bayeux_noble_families | 178 (1523), 253 (1598), 252 (1667) | | | Wood via Constant | high |
| janissaries | 7,841 (1484), 37,627 (1609), 67,729 (1699) | | | Ágoston [2nd] | medium-high |
| grand_vizier_turnover | 14 in 1648–56 (≈7 months each) | | | [calc] | medium |
| great_power_war_years | 0.95 / 0.94 / 0.78 | | share of years, 1500s / 1600s / 1700s | Tilly via Gennaioli & Voth [2nd] | medium |
| fiscal_centralisation_gain | +37% revenue level; 1.76% vs 0.82% growth a year | | per head | Dincecco 2011 | medium |
| richer_side_battle_odds | 1.0 (1500–1650), 1.9 (1750–1800) | | odds ratio | Gennaioli & Voth 2015 | medium |
| sejm_failure | 35% passed nothing (21% by veto) | | of ≈150 sejms 1573–1763 | Jędruch [2nd, calc] | medium |
| rising_leader_life | 8–10 | 1–30 | days from acclamation to death | 1381, 1450, 1647 [calc] | medium |

## 1. How much rulers and commanders mattered

**1.1 Leaders and growth.** Jones and Olken (2005) used 57 natural or accidental deaths of leaders in office
(1945–2000).
- A 1 SD better leader adds at least **1.47 pp** of growth a year.
- About **2.1 pp** in autocracies; **nothing detectable** in democracies.
- Within autocracies, nothing where parties exist.
- Growth changes after such deaths but not in one direction.
- Their 2009 paper: successful assassinations of autocrats moved regimes, "small sources of randomness can have a
  pronounced effect on history".

[read] https://www.kellogg.northwestern.edu/faculty/jones-ben/htm/LeadersPaper.pdf ; [abstract]
https://www.aeaweb.org/articles?id=10.1257/mac.1.2.55

**1.2 European monarchs.** Ottinger and Voigtländer, "History's Masters" (*Econometrica* 2025): 339 monarchs of 13
states, c. 1000–1800. Ability is Woods's 1913 coding, instrumented by inbreeding (1 SD more inbreeding, −0.31 SD
ability).
- **Per SD of ability:** **+0.8 SD** state performance, **+16% territory**, **+14% urban population** per reign, and
  about +0.2 pp a year of income growth.
- **Mechanism.** Able rulers improved finance, commerce, law and order, fought fewer wars and won more battles.
- **Constraint.** Where parliaments constrained the ruler the effect disappears: interactions of −0.18 and −0.22
  against main effects of 0.14–0.16 [calc net ≈ 0]. The interaction's first stage is weak (F 5.3), but the reduced
  form agrees.

[read] https://www.anderson.ucla.edu/faculty_pages/nico.v/Research/Historys_Masters_WP.pdf

**1.3 Hereditary rule and succession.**
- **Besley and Reynal-Querol (2017).** A hereditary leader adds 1.03 pp of growth where executive constraints are
  weak and nothing where they are strong.
  [read] https://researchonline.lse.ac.uk/id/eprint/69615/1/Besley_Logic%20of%20hereditary%20rule_2017.pdf
- **Kokkonen and Sundell (2014).** 961 monarchs, 1000–1800.

  | succession law | mean reign | deposed |
  |---|---|---|
  | primogeniture | 21.6 years | 16% |
  | elective | 12.4 | 49% |
  | agnatic seniority | 9.1 | 57% |

  These are as recorded in `demography_and_succession.md`; here only the abstract was read.
  https://www.cambridge.org/core/product/identifier/S000305541400015X/type/journal_article
- **Kokkonen and Sundell (2020).** Monarchs' natural deaths "substantially increased" civil-war risk, less under
  primogeniture [abstract]. https://api.crossref.org/works/10.1177/0010414019852712
- **Eisner (2011).** 22% of 1,513 monarchs died violently and 15% were murdered, about 1% a reign-year [calc]; the
  risk fell over time [abstract]. https://academic.oup.com/bjc/article/51/3/556/351221
- **Blaydes and Chaney (2013).** Reigns in the 1300s: about 21.6 years in the West against 11.3 in the Islamic world,
  which they tie to feudal constraints. [read] via https://blaydes.people.stanford.edu/articles

A ruler's ability is worth about a sixth more territory per reign, almost only where rule is unconstrained. The
position matters as much: an adult heir under primogeniture cuts deposition risk threefold.

**1.4 Commanders.**
- **Rotte and Schmidt** (625 engagements, 1600–1973). At the mean force ratio of 2.16, 10% more men adds about
  **2 pp** to the win chance. Coded leadership adds +46 pp, morale +26, intelligence +25, logistics +20 and surprise
  +14; technology and posture are not significant. The codings were made knowing the result, which inflates
  leadership most. [read] https://docs.iza.org/dp491.pdf
- **Arsht (2019),** hobbyist, from Wikipedia data. Strength alone calls 54% of battles. Napoleon is worth 0.39 wins
  above replacement per battle; Caesar 7.4 in 17 battles; most generals ≈ 0.
  [read] https://github.com/ethanarsht/military_rankings
- **Helmbold** calls the force ratio "an inferior and untrustworthy predictor" [2nd]. Dupuy's effectiveness values and
  Biddle's "force employment" are [unverified].

Battles are noisy, numbers matter modestly, and morale, supply and intelligence (mostly pay, food and scouting) weigh
as much as the man. Commanders' value is concentrated in a rare few. Target: +1 SD ≈ +5–10 pp at even odds [calc].

## 2. Structural-demographic theory

**2.1 Goldstone (1991).** ψ = mass mobilisation × elite mobilisation × state fiscal distress, multiplied with equal
weights.
- Mass: real wages, urban growth, youth share.
- Elite: university entries, mobility.
- Fiscal: revenue lagging prices.
- **England.** ψ low before 1600, peaking around 1640 (the 1630s in a 1993 letter), minimal by the 1680s.
- **Ottomans.** The Celali revolts follow half a century of population growth; none in 1450–1550 or 1660–1760, when
  growth was "almost nil".
- **Critiques.** Stone: "fuzzy and unreliable" data, enrolments a poor proxy, Spain defaulted without revolution.
  Kuran: fitted after the event [2nd].
- [read] https://www.nybooks.com/articles/1992/06/11/the-revolution-over-the-revolution/ ;
  https://www.nybooks.com/articles/1993/04/22/the-stress-revolution/ ;
  https://journalpub.escholarship.org/cliodynamics/article/38253/galley/28792/download

**2.2 Turchin and Nefedov, *Secular Cycles* (2009).**
- **Phases.** Expansion; stagflation (land dear, labour cheap, elites multiplying, elite incomes and state revenue
  stalling); crisis; depression.
- **Length.** 200–300 years, with instability in bursts about 50 years apart.
- **Instability events per decade, growth phase against decline phase:**

| cycle | growth | decline |
|---|---|---|
| Plantagenet | 0.78 (1151–1315) | 2.53 (1316–1485) |
| Tudor–Stuart | 0.47 (1486–1640) | 2.44 (1641–1730) |
| Capetian | 0.80 (1216–1315) | 3.26 (1316–1450) |
| Valois | 0.75 (1451–1570) | 6.67 (1571–1660) |
| seven cycles | 0.6 | 3.8 |

- **Turchin's later ψ:**
  - MMP = (1/relative wage) × urban share × share aged 20–29;
  - EMP = (1/relative elite income) × elites per post;
  - SFD = debt/GDP × distrust.
  - A UK fit (1960–2015) weighted the masses most, with exponents 3, 0.5 and 0.2.
- **Own test.** On England 1450–1800 the model explains 85% of the variance in instability, and 0.41–0.92 out of
  sample.
- **Critiques.**
  - Kitsikopoulos: rough data; the post-plague yields are wrong (Campbell: 10.5 → 11.9 bushels).
  - Turchin concedes that exogenous shocks drove the medieval cycle.
  - Phases are dated after the fact, and nobody outside the school has replicated the tests.
- [read] https://cdn.sanity.io/files/h96r8f9p/ds_1/fab23a4d13ee09e25913ee21d0fce981f1fcc85f.pdf ;
  https://eh.net/book_reviews/secular-cycles/ ; https://escholarship.org/uc/item/72g2v469

**2.3 Elite numbers.**
- **England c. 1310:** 13 earls (£1,600 a year), 114 barons (£260), 925 knights (£40) and 8,500 lesser gentry (£15).
  That is 11,250 lay landlord households, about 1.3% of 4.25 million people [calc].
  [read] https://www.economics.utoronto.ca/munro5/EngLordsPeasants.pdf
- **England 1436** (Gray 1934). 2,184 laymen had £20 or more, 51 of them peers at about £768 [bands unverified].
  - Men of knightly income: about 933, as in 1310, while population had halved and rents had fallen
    (`wages_rents_risings.md`). Elite numbers per head doubled: the squeeze behind the 1450s.
  - Citing Bois, Turchin argues the French war had absorbed England's surplus elite until 1450.
- **Stone** [unverified]. Peers 57 (1558) → 126 (1628). James I dubbed about 906 knights in 1603; baronetcies were
  sold from 1611 for £1,095.
- **Gregory King, 1688.** 160 lords at £2,800 a family; titled and gentle families 16,586, 2.8% of the population;
  a lord's income 187 times a labourer's [calc]. [read] https://www.york.ac.uk/depts/maths/histstat/king.htm
- **France.**
  - Royal officers: 4,041 (1515), over 19,400 (1573), about 40,000 (1665); Colbert's 46,047 is [unverified].
  - Bayeux noble families: 178, 253 and 252 in 1523, 1598 and 1667, of which 43–70% were new nobles. In 1667, 10%
    of claimants were false (38% in Brittany).
  - [read] https://ora.ox.ac.uk/objects/uuid:225316fd-9240-443f-b00f-ec6208171630 ;
    https://books.openedition.org/msha/11474 ; https://fr.wikipedia.org/wiki/Vénalité_des_offices_en_France
- **Younger sons.** No verified shares by career (Thirsk 1969 is the source to read).

**For the game.**
- Disorder followed the ratio of aspirants to incomes and places, by two routes:
  - the 1400s: constant numbers and falling rents (a **squeeze**);
  - 1540–1640: rising incomes outrun by more aspirants and the sale of honours and offices (**crowding**).
- The theory's mechanism is usable; its after-the-fact dates are not, so the game uses rates, not dates.

## 3. Class structure and institutions as causes

**Brenner** (*Past & Present* 70, 1976).
- **The argument.** The same plague freed western tenants and re-enserfed the east because of the balance of class
  power: strong western village communities, weak eastern ones under lords who had led the settlement. The grain
  trade hardened serfdom.
- **Replies.** Population was never "omnipotent" (Postan and Hatcher). Plague is underrated (Le Roy Ladurie). The
  contrast is overdrawn (Croot and Parker; Wunder on strong east-Elbian communities).
- **Polish labour services.** 1–2 man-days a week per holding in the 1500s, up to 8 by the 1700s [2nd, Davies].
- [read] https://en.wikipedia.org/wiki/Brenner_debate

**Tilly (1990).**
- **Three paths:**
  - coercion-intensive: Brandenburg, Russia, with Poland and Hungary as noble-dominated extremes;
  - capital-intensive: Genoa, Dubrovnik, the Dutch Republic;
  - capitalised coercion: France, England, which proved "more effective in war" from the 1600s.
- **Numbers.** Over 500 state-like units around 1500. Great powers at war in 95%, 94% and 78% of years in the 1500s,
  1600s and 1700s [2nd].
- [read] https://media.wiley.com/product_data/excerpt/87/15578636/1557863687-8.pdf

**Braudel.** Three times: the environment, almost motionless; *conjonctures* of economies and states; and events,
"the time of surfaces and deceptive effects" [read, Wikipedia: Longue durée]. The game's pressures are conjonctures,
and its deaths and battles are events.

**Ertman (1997).**
- **Causes.** Local government after state formation, whether sustained war pressure began before or after about 1450,
  and strong assemblies.
- **Outcomes:**
  - patrimonial absolutism: France, Spain, Portugal, Savoy, Tuscany, Naples;
  - bureaucratic absolutism: German states, Denmark after 1660;
  - bureaucratic constitutionalism: Britain, Sweden;
  - patrimonial constitutionalism: Hungary, Poland.
- [read] https://assets.cambridge.org/97805214/84275/excerpt/9780521484275_excerpt.pdf
- **Mechanism** (my reading, [unverified]). Early war pressure built offices from what was available (farming, sale);
  late pressure built trained bureaucracies.
- **For the game.** When war pressure arrives, relative to the depth of administrative practice (§5.7), decides what
  kind of office a crown builds.

**North, Wallis and Weingast (2009).** In natural states the political system "manipulates the economy to generate
rents that bind" the elite coalition. Violence cuts rents, so factions mostly keep the peace. Doorstep conditions:
rule of law for elites, perpetual organisations, a consolidated military.
[read] https://documents.worldbank.org/curated/en/906591468315558892/pdf/WPS4359.pdf
- **For the game.** Offices and privileges bind lords, and their value falls when the economy shrinks.

**Acemoglu, Johnson and Robinson (2005).** Europe's rise after 1500 was mostly growth in Atlantic traders. Trade
strengthened merchants only where the crown was already checked and could not monopolise it [abstract]
https://www.aeaweb.org/articles?id=10.1257/0002828054201305

**Dincecco (2009, 2011).** Fiscal centralisation (a uniform national tax) and limited government (a stable annual
power of the purse) came late:

| country | centralisation | limited government |
|---|---|---|
| England | 1066 | 1688 |
| Netherlands | 1806 | 1572; 1848 |
| France | 1790 | 1870 |
| Prussia | 1806 | 1848 |
| Spain | 1845 | 1876 |
| Austria | 1848 | 1867 |
| Sweden | 1861 | 1866 |

- Centralisation raised revenue per head about 37% in the long run; growth was 1.76% against 0.82% a year.
- England raised 7.5 g of gold per head in 1700–88, France 3.7. [read] https://gpih.ucdavis.edu/files/Dincecco_Katz.pdf
- Before 1737 almost every realm stays fragmented and personal.

**Assemblies, credit and money.**
- **Stasavage (APSR 2010).** Assemblies met more intensively in compact polities [abstract].
- **Stasavage (*States of Credit*, 2011).** City-states with merchant-run assemblies borrowed earlier and at
  "substantially lower" rates, and Siena's credit fell after the merchants were ousted in 1355 [read, EH.net review].
  A 2–4-point gap is [unverified].
- **Van Zanden, Buringh and Bosker (2012).** Parliaments declined in southern and central Europe after 1500 and
  strengthened in the Netherlands and Britain, with faster city growth [abstract].
- **Gennaioli and Voth (2015).** Great-power revenue rose from 214 to 4,400 t of silver a year (1500–1780). The
  richer side's battle odds rose from 1.0 (1500–1650) to 1.9 (1750–1800). [read] https://econ-papers.upf.edu/papers/1294.pdf

## 4. How personal rule was

**Depth of administration.**
- **France.** Officers ×5 by 1573 and ×10 by 1665, about 11 then 21 per 10,000 people [calc]. The paulette (1604)
  made offices hereditary. Intendants were permanent from 1635, abolished by the Fronde in 1648, then restored.
- **Castile.** The Royal Council of 1385 had 12 members (4 clergy, 4 towns, 4 nobles), swelled to 60 by 1442, and from
  1480 was led by 8–10 lawyers. Councils for Finance (1523), the Indies (1524) and others followed.
  [read] https://en.wikipedia.org/wiki/Council_of_Castile
- **England** [unverified]. About 100–120 chancery clerks around 1300. Chancery sealing wax rose from 3.6 to 31.9 lb a
  week between 1226 and the 1260s (Clanchy), a ninefold rise in output. Aylmer's 1,000+ offices under Charles I.
  Brewer's revenue staff: 2,524 (1690) and 8,292 (1782).
- **Ottomans.** Janissaries 7,841 (1484) → 67,729 (1699) [read, Wikipedia]. Business moved from the Imperial Council
  to the grand vizier's office (1654). Scribes, a few hundred to over 1,000 [unverified].

**Weak heads** [read, Wikipedia pages for each ruler]:
- **England, Henry VI.** The minority council of 1422–37 held without civil war. His adult breakdown (1453–54)
  brought York's protectorate, then war.
- **France, Charles VI.** Mad from 1392; dukes fought for his person, and civil war ran 1407–35.
- **France, Louis XIV.** A minority from 1643; the Fronde (1648–53) ended in the government's victory.
- **France, Orléans.** The Regency (1715–23) changed little in daily government.
- **Britain, George I.** Spent a fifth of his reign in Hanover under regency councils; Walpole led from 1721.
- **Spain, Charles II.** The monarchy was "remarkably resilient" (Storrs).
- **Ottomans.** 14 grand viziers in 1648–56 under a child sultan, then the stable Köprülü era.

**For the game.**
- Tolerance of a weak head grew with offices that were property, permanent councils and ministers answerable to an
  assembly.
- Where rule was personal, whoever held the king's person mattered more than his wits.
- The design's π = (1 − constraint)·(1 − 0.5·administration) is my reading of §1.2 and these cases [calc]. No study
  measures it directly.

## 5. Collective actors

**Assemblies and leagues** [read]:
- **Estates-General.** Voted by district or order, never by head; it met six times in 1484–1615, then not until 1789.
- **Cortes of Castile.** 17–18 voting towns, with two deputies (procuradores) chosen by each town council.
- **Polish sejm.** Unanimity: 53 of about 150 sejms passed nothing, 32 of them by veto.
- **Swiss Diet.** Envoys bound by instructions, decisions *ad referendum*, majority only for the common lordships.
  https://hls-dhs-dss.ch/de/articles/010076/
- **Hanseatic diet.** 111 meetings in 1356–1480, usually 10–12 towns; absence was fined, and the sanction was
  exclusion from trade. https://de.wikipedia.org/wiki/Hansetag
- **Swabian League (1488).** Three colleges (princes, cities, knights) and 12,000 foot.
- Grants (45–83% of what was asked in Castile) and English meetings per decade are in `church_towns_estates.md` §10.

**Towns, affinities and villages:**
- **Cologne.** The 1396 constitution had guild associations elect 36 of 49 councillors, half renewed every six months;
  it lasted to 1796. https://de.wikipedia.org/wiki/Verbundbrief
- **Affinities.** McFarlane's affinity is service exchanged for favour. Gaunt's affinity passed to Bolingbroke, so
  it followed the house, not the crown. Retainer counts are [unverified].
- **The taille.** The parish named its own collectors, jointly liable on their goods; intendants or provincial estates
  split the total. The taille fell from about 60% of royal revenue (Henri IV) to 25% (1715).
  https://fr.wikipedia.org/wiki/Taille_(impôt)

**Leaders of risings** [read, Wikipedia pages for each]:
- **1381.** Tyler was chosen about 7 June and killed on 15 June.
- **Jacquerie.** Two weeks; Cale was seized at a parley.
- **Cade, 1450.** The pardon roll named a knight, two MPs and 18 squires.
- **1525.** Elected captains; the Twelve Articles were drafted by a journeyman furrier and a preacher and printed
  25,000 times in two months; about 300,000 took part.
- **Pilgrimage of Grace, 1536.** Led by Aske, a gentry younger son; whether gentry captains were "forced" is disputed.
- **Croquants, 1637.** A nobleman took command.
- **Naples, 1647.** Masaniello was killed after 9 days; a gunsmith then proclaimed a republic.

A review of Bercé stresses that poverty and revolt did not rise together [read, Persée].

**Pattern** [my synthesis]:
- Leaders were acclaimed within days, from village notables, artisans, lower clergy and minor gentry.
- The first leader often died within days or weeks.
- A more radical successor followed, and was crushed.

## 6. Contingency

- **The White Ship (1120)** drowned Henry I's only legitimate son, and the Anarchy followed.
- **Alexander III's fall (1286)** left no surviving child; guardians, then war with England.
- **Henry V's death (1422)**, seven weeks before Charles VI, left a baby king, and the dual monarchy did not outlast
  the Burgundian alliance (1435).
- **Elizabeth's smallpox (1562)** made Parliament demand an heir "to avoid civil war".
- [read] https://en.wikipedia.org/wiki/White_Ship ; https://en.wikipedia.org/wiki/Alexander_III_of_Scotland ;
  https://en.wikipedia.org/wiki/Henry_V_of_England ; https://en.wikipedia.org/wiki/Robert_Dudley,_1st_Earl_of_Leicester

**Bounding it.**
- Each case is a death at a joint, a succession without an adult heir in a personal monarchy, not a talent shaping a
  structure.
- The measured bounds:
  - leader deaths shift growth only under unconstrained rule (§1.1);
  - natural deaths of monarchs raise civil-war risk, less under primogeniture (§1.3);
  - about 1% of reign-years ended in murder.
- The game should roll the deaths and let π, the law and the heirs decide how far each carries.

## Gaps

- Kokkonen and Sundell on child rulers.
- Ertman's tables and Stasavage's coefficients.
- Shares of younger sons by career.
- Stone's, Aylmer's, Brewer's and Findley's counts.
- Retainer numbers.
- A measured ratio of civil war after disputed against orderly successions.
