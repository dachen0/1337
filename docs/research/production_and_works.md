# Production and works, 1337–1737: research for the production function (PLAN.md §5.15)

Scope: what decides each term of the production function in `docs/design/production.md`: how much land yields and how
that changes as more hands work it, by farming system across the whole Earth; what works (water, terraces, mills,
granaries, roads, harbours) cost, who built and kept them, and how fast they failed; soil as a state; how many
hands worked and how many days; draught animals and tools; what the cultivator kept and how that moved effort and
investment; culture as data; and the other lines of work as inputs and outputs. It builds on and does not repeat
`land_and_settlement.md` (land stocks, reclamation, desertion), `wages_rents_risings.md` (the division of output,
Clark's elasticity), `harvests.md` (weather and yield variance), `woodland_and_fuel.md` (charcoal and iron),
`trade.md` (carriage), `wealth_and_enterprise.md` (holders and payments), `steppe_and_household_states.md` §A1
(pastoral economy) and `marriage_and_households.md` §5 (inheritance and holdings).

**Markers.** [R] read (the relevant pages of the work itself; downloaded texts are under
`out/tmp/production-design/dl/`); [S] second hand (abstract, review, encyclopedia, search snippet, or another author
quoting the work); [N] not read: from memory or from another of the project's research notes, to be checked before
a number is pinned. [calc] is my arithmetic. Confidence h/m/l where it matters.

**Units.** The game's food unit is the *ration*, one person's food for a year at subsistence (normal ration 1.3). I
take a ration as about 1,500 kcal a day, 0.55 million kcal a year [calc]: Broadberry et al. put the English need
from main crops and animal food at about 1,500 kcal a head a day, and their supply estimates (1,381 in the 1300s,
2,042 in the 1380s, 1,823 in the 1450s; Table 19 [R]) then read as 0.92, 1.36 and 1.22 rations, which matches the
game's famine at 1.0 and normal at 1.3. At about 2,700 kcal a kilogram of wheat after a fifth is lost in milling, a
ration is about 200 kg of grain, about 7.5 bushels of wheat [calc]. A hectare is 2.47 acres; a Chinese *mu* is about
0.0614 ha; a Mughal *bigha* (Ilahi) about 0.22 ha [S].

**The whole Earth.** The evidence is thick for England, thinner for the Low Countries, Italy, Egypt, the Yangzi
delta and Japan, and thin for India, the Ottoman lands, sub-Saharan Africa and the Americas. §9 says which regional
values are placeholders.

---

## Summary: what the evidence decides

| # | Finding | Term it decides | Source | Conf. |
|---|---|---|---|---|
| 1 | England 1300: 36% of arable fallow; wheat 8.0 bushels an acre net of seed (1300s), *falling* to 6.5 by the 1450s while arable a head rose half, then 15.7 by the 1690s | Output a hectare falls when fewer hands work each hectare (a falling-rate curve, not a fixed yield); technique moves the level later | Broadberry, Campbell, Klein, Overton & van Leeuwen 2010 [R] | h |
| 2 | Farm labour scaled mainly with output, not with area: doubling yields 1300–1850 raised output a worker only 20%; threshing rates no higher in 1850 than in the Middle Ages | The curve is written in output per day, and a system's customary days a hectare are a datum | Clark ch. 12 [R] | m |
| 3 | Yangzi delta output a hectare about 9× England's and output a day worked about 90% of England's (1620–1820); wet rice about 10 days a *mu* (≈ 160 days a hectare a crop) against about 7 for winter wheat | Systems differ in days a hectare (5–10×) and in how slowly output a day falls as hands rise; the response's curvature and ceiling are per system | Allen 2009 [S]; Huang [S]; Buck via Wang, Guo & Deng [R] | m |
| 4 | Buck's China (1929–33): farm 1.69 ha, two adult men and one draught animal; grain 1,013 kg/ha in the wheat zone, 2,490 in the rice zone (3,680 double-cropped) | Sourced level parameters for dry grain and wet rice in Asia; draught per hectare by system | Wang, Guo & Deng 2023 [R] | m |
| 5 | Medieval Egypt kept its interconnecting (*sultani*) works with about 120,000 corvée labourers; upkeep of Upper Egypt's basins ≈ 14 m³ of earth a hectare a year at 1–1.5 m³ a man-day; canals silt 0.5–1.5 m a year; upkeep ≈ a quarter of the revenue of the land assigned; after the plague the village (*baladi*) works were neglected and the system decayed | Works as stocks with condition, upkeep in labour-days, fast decay without it, and two owners (state and village) | Borsch 2014 [R] | h |
| 6 | Low Countries: dykes and drainage were paid by the landholders and local water boards, the prince rarely (1497: 100 of 1,600 pounds groot); investment fell with the 14th-century crisis of smallholding; armies flooded land on purpose | Owners and payers of works are local bodies as often as states; war breaks works by intent | Soens [R in part]; Soens 2011 [S] | m |
| 7 | Wittfogel: hydraulic works make despotism. Critics: villages and temples built and kept many systems (Sri Lanka, Bali); a cross-country test finds irrigation dependence lowers democracy, through elite control of land and water rather than Wittfogel's bureaucracy | The builder is whoever stands to gain and can deliver; no rule that works need a state; their control is a source of power | Bentzen, Kaarsen & Wingender 2017 [S]; Leach, Lansing [N] | m |
| 8 | England c. 1300 had about 10,000 mills grinding about 80% of grain; manorial mills about 40% south of the Humber; a fulling mill did a cloth in a day against three to five by foot (×3.3) | Mills are buildings with owners, capacity and a toll; mechanised steps are capacity per worker | Langdon [S]; Munro [R] | m |
| 9 | Freight per ton-mile c. 1700: road 1.2 s, old rivers 0.12 s (a tenth), new river navigations 0.41 s, coast 0.017 s a nautical mile; medieval land : river : sea ≈ 8 : 4 : 1; Grand Canal 12× the sea route | Carriage is a line of work whose cost per tonne-km is set by mode and by the state of roads and waterways (works) | Bogart [R]; Masschaele via `trade.md`; Li & van Zanden [R] | h |
| 10 | Late medieval nitrogen was the binding nutrient; legumes gave about half the later rise in yields; the soil's nitrogen stock moves slowly | Soil is a yearly state with drivers (fallow, legumes, manure, flood silt), not a fixed quality | Allen 2008 [S]; Broadberry T4 [R] | m |
| 11 | One storm (the Magdalene flood, July 1342) caused over a third of the soil erosion of 1,500 years in central Germany; some villages lost half their arable | Erosion is an event on cleared slopes, not a smooth drift; it removes arable | Bork et al. [S] | m |
| 12 | Days worked: English famuli 316 (1300) to 352 (1400); labourers' implied year 257 (1560s) to 295 (1730s); casual labourers 150–165; Japan 310–330 from 1700; a Yangzi farm hand 345 | Days a year are a state by place, class and custom, between about 150 and 350; not one number | Claridge et al. [R]; Clark [R]; Humphries & Weisdorf 2019 [S]; Kumon 2020 [R]; Li & van Zanden [R] | h |
| 13 | Women's day wages 0.5–0.7 of men's; women reaped, made hay and sheared; plough societies used less female field labour than hoe societies | Participation by sex is data by system and custom; the plough lowers women's field work | Humphries & Weisdorf 2015 [R in part]; Alesina, Giuliano & Nunn 2013 [S]; Boserup 1970 [N] | m |
| 14 | An ox team ploughed about ½ acre a day; peasant draught density about ¾ of the demesnes'; the murrain of 1319–20 killed about 62% of bovines in England and Wales; in central Japan oxen and horses fell 68% (1670s–1820s) while people rose 25% | Draught is a stock that substitutes for days on some tasks; losing it raises the days a hectare needs | Claridge et al. [R]; Wrigley via Broadberry [R]; Slavin 2012 [S]; Kumon [R] | m |
| 15 | Owned plots were 16–23% more productive than share-cropped plots of the same household; but mezzadria spread fast (Pistoia leases 5.6% → 66.7%, 1300–1425) because the landlord supplied capital and shared risk | The share kept at the margin changes inputs (days, manure, upkeep), not output directly; who supplies stock matters as much as the share | Shaban 1987 [S]; Munro after Herlihy [R]; Cheung, Stiglitz [N] | m |
| 16 | Customary labour services were less productive than hired labour; lords replaced them | Labour dues enter as days at an effort below hired days | Stone 1997 [S] | m |
| 17 | Broadcloth: 30–35 people, two weeks at the loom and a week besides; 8 carders and 8 spinners a weaver; spinning and preparation two thirds of manufacturing labour cost; raw materials 65–80% of the wholesale price | Cloth as a recipe: wool + days by step, capacity from looms and mills | Munro [R] | h |
| 18 | Iron: 2–2.4 t of charcoal a ton of pig, 20–50 t of wood a ton of bar; an 18th-century furnace made about 360 t a year | Iron as a recipe with wood as the binding input | `woodland_and_fuel.md` §3 | m |

---

## 1. Yields and labour by farming system (question a)

### 1.1 North-west European dry grain with fallow: England as the measured case

- **Land in crop and fallow** (Broadberry et al. 2010, Table 1 [R]): 1300 sown 7.40 million acres, fallow 4.13 (36%),
  arable 11.52; 1450 arable 7.64, fallow 3.09 (40%); 1700 arable 9.70, fallow 1.94 (20%). Fallow is a share of arable
  that the system dictates and technique (legumes, convertible husbandry) lowers.
- **Yields per acre net of seed, gross of tithe** (Table 2 [R], bushels an acre): wheat 8.54 (1270s), 7.99 (1300s),
  6.91 (1350s), 6.75 (1400s), 6.52 (1450s), 8.98 (1550s), 11.43 (1600s), 12.93 (1650s), 15.68 (1690s). Rye 13.3,
  10.5, 8.1, 9.3, 11.2; barley 10.5, 9.6, 7.5, 8.6, 7.1; oats 6.6, 6.1, 5.4, 7.1, 7.0 (same decades, to the 1450s).
  Yields fell after 1348 while land a head rose by half: fewer hands an acre, less manure per acre, worse land given
  up first (`settlement.md` As built reads the same table) [R h].
- **Livestock** (Table 4 [R]): livestock units a hundred acres of arable 44 (1270s), 51 (1300s), 56–58 (1350–1450),
  38–41 (1550–1700). The pastoral share of farm output rose from 47% to 70% after the plague (Table 9, via
  `settlement.md`).
- **Losses** (Table 19 [R]): storage 10% (Overton & Campbell 1996); milling 20% for wheat and rye, 22% barley, 44%
  oats; brewing 70%. Kilocalories a head a day from domestic arable and animal food: 1,381 (1300s), 1,334 (1310s),
  2,042 (1380s), 1,823 (1450s), 1,943 (1690s).
- **Peasant and demesne.** Non-demesne yields about 11% higher than the demesnes' (Stone 2006, via Broadberry [R]);
  peasant draught density about ¾ of the demesne's (Wrigley 2006, via Broadberry [R]).
- **Labour.** Clark's lecture notes (ch. 12 [R]): threshing rates c. 1800–50 in bushels a day were 6.8 (northern
  United States), 4.2 (Britain), 3.0 (Hungary), 2.6 (Mecklenburg), 2.2 (Bohemia, Prussia, Poland); medieval
  threshing rates were no lower than 1850's; labour needs scale mainly with output, so doubling yields from 1300 to
  1850 raised output a worker only about 20%. Claridge, Delabastita & Gibbs (2025 [R]): an ox team ploughed about
  ½ acre a day (Langdon 1986); fields were ploughed twice, fallow more; ploughmen were 41% of famuli in 1300.
- **Days a hectare [calc m].** From tasks: two ploughings at about 4 person-days an acre each (ploughman and driver,
  ½ acre a day), harrowing and sowing about 2, reaping and binding about 4, threshing a gross 10–11 bushels at 3–4
  a day about 3, carting and weeding about 2: about 18–20 person-days an acre sown, 45–50 a hectare sown, 35–45 a
  hectare of arable with a third fallow. From the aggregate: 11.5 million acres of arable and about 0.75 million
  arable workers [calc from 4.75 million people, ~60% of labour in farming, two thirds of it arable] give 6 ha a
  worker, 40–50 days a hectare at 250–300 days. The two agree: **35–50 labour-days a hectare of arable a year** for
  NW European dry grain c. 1300.
- **Output a day [calc l].** England 1300 delivered about 0.92 rations a head from domestic farming to about
  4.75 million people with about a million farm workers: about 4.4 rations a farm worker a year, 0.015–0.018 rations
  a day worked, after seed, feed, storage, milling and brewing. Gross of those losses, wheat land gave about
  1.7 rations a hectare of arable [calc from 8 bushels net, a third fallow]. Jobs v1's 3.0 rations a worker a year
  is in the same order.
- **Yield ratios.** Slicher van Bath (1963) [N]: NW Europe 7–10 by the 18th century, the Mediterranean 6–7, Germany
  and Scandinavia 4–5, eastern Europe about 4; medieval England about 4. Broadberry's net 8 and seed of about 2.5
  bushels an acre [N] give a gross ratio of about 4.2 [calc]. **Critics:** Brandon (1972) [S]: the ratio "can deceive
  as much as it informs" because seeding rates varied; a ratio is output per seed, not per hectare or per day. A
  survey of Catalan and English documents found ratios of 1:3 to 1:10, thinly documented [S]. Jarrett (2019) [S]
  argues the low early medieval ratios are a cliché. **Use:** the design carries yield per hectare and seed per
  hectare separately; a ratio is derived for display and calibration only.
- **Debate on diminishing returns.** Gunderson (1977) [S] tests the "common case" that late medieval NW Europe was
  held in check by diminishing returns and notes Harvey's and Hatcher's challenges; I read only the opening. The
  post-1348 fall in yields with fewer hands (row 1) is evidence for a falling rate; Clark's rents and wages give the
  elasticity 0.3 (`wages_rents_risings.md` [R there]).

### 1.2 Mediterranean dry farming

- Two-field rotation (half fallow) of winter wheat and barley, with olives and vines on slopes (Munro, Italy lecture
  [R]); Sicily among the most productive regions in average years [S]; carbon-isotope work on Iberian grain finds
  durum wheat and barley yields high from the Neolithic to the Middle Ages, within the range of the few written
  figures (Araus et al. 1999 [S]). Slicher van Bath's ratio 6–7 [N].
- **Days a hectare [calc l]:** half the arable fallow, lighter ploughs (the ard), so about 25–40 days a hectare of
  arable; no measured series found.
- **Irrigated islands inside it.** Lombardy: almost 100 km of navigable canals with locks built 1439–75 south of
  Milan under the Visconti and Sforza, feeding irrigation ditches for reclaimed land; rice, mulberries and fodder
  crops spread (Munro [R]). Valencia and Murcia *huertas* [N].
- **Tenure.** Mezzadria (half the harvest to the landlord, who supplied seed, trees, tools and often oxen) rose from
  5.6% of Pistoia's leases (1301–25) to 45.7% (1326–50) and 66.7% (1401–25) (Herlihy 1967 via Munro [R]); it spread
  with capital-heavy farming (vines, olives, livestock, mulberries) and in southern France south of the Loire.

### 1.3 Irrigated valleys

- **Egypt (basin irrigation).** The Nile flood filled earth-walled basins; works were *baladi* (inside a village,
  kept by the village) or *sultani* (the interconnecting dykes and canals, under a provincial inspector of dykes,
  *kashif al-jusur*, appointed yearly, and the governor) (Borsch 2014 [R]). Upkeep: 120,000 labourers (50,000 in
  Upper, 70,000 in Lower Egypt) on the sultani works each year (al-Suyuti, al-Maqrizi, Ibn Iyas); in the 19th
  century 91,000–165,000 men for 100–152 days moved 21–29 million m³; Upper Egypt needed 14.3 m³ a hectare a year
  (dykes 5.5, canals 8.7; Barois) at 1–1.5 m³ a man-day: **about 10–14 man-days a hectare a year of works upkeep on
  top of farming** [calc h]. Canals silted 0.5–1.5 m a year. Upkeep was about a quarter of the revenue of the
  land assigned (*iqta*). The Jisr Shibin dyke (early 1300s) cost 60,000 dinars, 12,000 men and three months; one
  breach took 100 men and 50 oxen five months. Willcocks counted about 350–400 adult men a village liable to corvée.
  Rural Egypt lost over 40% of its people 1347–1517; the elite raised rents, used coerced corvée in place of
  wages and diverted irrigation taxes; al-Qalqashandi (early 1400s) wrote that baladi works were neglected and
  sultani upkeep had become trivial. Borsch argues the system's decay held Egypt's recovery back, against England,
  where landlords could not hold rents up [R h]. Yields a feddan [N]; the flood index is already in the game
  (`FloodIndex`).
- **Mesopotamia.** Jacobsen & Adams (1958) [S]: salinisation from irrigation without drainage cut yields and moved
  crops from wheat to barley over centuries; Powell (1985) [S] doubts the scale and notes leaching and fallow as
  remedies. The Sawad's decline after the 10th century is debated between salt, neglect of canals in war and
  fiscal breakdown [N].
- **Persia, qanats.** Gravity tunnels from an aquifer to the surface, tens of kilometres long, built over years by
  skilled diggers (*muqanni*) and unskilled labour, cheap to run but needing their shafts cleared because flatter
  galleries silt faster (UNEP report and others [S]). Beaumont (1968, 1971) has the discharge and command areas
  [not found]. No build cost in days found [gap].
- **Indus and Ganges.** Mughal revenue (Akbar, 1570s–80s) set crop rates (*dasturs*) from ten-year averages of
  yields and prices by *pargana*, taking about a third in kind or cash (Ain-i Akbari, via secondary sources [S]);
  Moosvi compares Ain yields with late-19th-century official estimates for the Delhi–Agra region [S: abstract only];
  the Ain's decreed yields may exceed real ones [S]. Canals: the Western Yamuna canal restored under Shah Jahan [N];
  wells with Persian wheels in the Punjab [N]. Bengal's wet rice and its high yields [N].

### 1.4 Wet rice

- **China.** Buck's survey (1929–33) via Wang, Guo & Deng (2023, LSE WP 359 [R]): average farm 1.69 ha with about two
  adult-male equivalents and one draught animal; grain kg/ha 1,013 in the wheat zone and 2,490 in the rice zone
  (Yangzi rice–wheat 1,914; rice–tea 2,664; double-cropped rice 3,680; south-west rice 3,731); spring wheat 456.
  Draught animals 0.45–0.73 a hectare (south-west rice 2.25). Smaller farms had higher yields a hectare (the inverse
  farm-size relation).
- **Yangzi delta.** Li & van Zanden (2012 draft [R]): rice in Hua-Lou about 3 *shi* a mu in normal years before 1820,
  1.7 in the bad years 1823–29; a long-term farm hand worked 345 days a year; a woman's day weaving cotton earned
  about ¾ of a man's day in farming. Allen (2009 [S]): output a hectare about nine times England's and output a day
  about 90% of England's, 1620–1820. Huang [S]: wet rice about 10 days a mu (Buck; Jiang Gao 1834), winter wheat 7;
  cotton grown, spun and woven 160–180 days a mu. In hectares: **rice about 160 days a hectare a crop; a double crop
  with winter wheat 250–330** [calc m]. At 3 shi of husked rice (≈ 75–80 kg a shi [N]) a mu, rice alone gives about
  3,700–3,900 kg a hectare, about 25 rations [calc l]; Buck's 2,490 kg (husked or not unstated) about 8–11 rations.
- **The involution debate.** Geertz (Java, 1963) [N] and Huang (Yangzi, 1990) [N]: more labour poured into rice and
  cotton at falling returns a day (involution). Critics: Allen 2009 [S] finds output a day near England's; Pomeranz
  2000 [N]; Ma & Peng (2021, CEPR DP 16614 [R abstract]) argue that what looks like involution was side employment
  filling slack seasons, a Boserupian path. White on Java [N]. For the design the point both sides accept is that
  wet rice keeps absorbing days a hectare with only a slow fall in output a day: its curve bends late and its
  ceiling (days a hectare where a day adds nothing) is high.
- **Elvin's "high-level equilibrium trap"** (1973) [N]: Chinese farming reached a ceiling of yields with the
  available technique, leaving little surplus for invention. Perkins (1969) [N]: China's grain output 1368–1968 grew
  about half from area and half from yields, the yields mainly from more labour, double cropping and fertiliser.
  Bray (1986) [N]: rice economies are "skill-oriented", raising output by more labour and skill on small farms, not by
  larger farms and machines.
- **Japan.** Kumon (2020, CIRJE F-1154 [R]): peasants worked 310–330 days a year from about 1700, the longest work
  year recorded before industry; in one region of central Japan oxen and horses fell 68% between the 1670s and
  1820s while people rose 25%: labour replaced draught. Hayami's "industrious revolution" (1967; English 2015) [S]:
  labour-intensive farming after the 17th-century population rise. Kumon reads it as poverty, not a taste for new
  goods (against de Vries). Saito 2010 [S] links it to Chayanov's labour–consumer balance.

### 1.5 Millet, sorghum and hoe farming

- Sahel and savanna millet and sorghum, upland rice in West Africa, ensete in Ethiopia, yams in the forest; hoe
  rather than plough south of Ethiopia [N]. Boserup (1970) [N]: female farming systems where land was abundant and
  the hoe used; Alesina, Giuliano & Nunn (2013 [S]): societies descended from plough users have less equal gender
  norms today; the ethnographic atlas supports the plough's lower use of female labour in field work. Yields and
  days a hectare: no historical series found [gap]; modern traditional millet yields of 400–800 kg/ha [N].

### 1.6 Shifting cultivation

- Laos upland rice swiddens [S]: fields averaged 1.22 ha with 8.8 years of fallow; weeding took 67 man-days a
  hectare, 46% of all labour, so **about 145 man-days a cropped hectare** [calc], or about 15 a hectare of the land in
  the cycle. Mertz (2002) [S] and a Malaysian–Indonesian study [S]: fallow length is a weak predictor of yields.
  Sweet potato gave far more calories a hectare than upland rice [S].
- **Boserup (1965)** [N]: forest fallow → bush fallow → short fallow → annual cropping → multicropping as density
  rises; each step raises output a hectare and the days a unit of output, so people intensify only when pressed.
  **Malthus** [N]: density presses on a fixed technique until checks. **Both in one function:** the level and the
  ceiling a system allows are fixed (Malthus's case); a denser population can switch to a more intensive system that
  needs more days a unit of output (Boserup's case). Evidence for the second in this period: England's convertible
  husbandry and the Low Countries' fodder crops after 1500; Japan's labour-intensive turn (Kumon); the
  Yangzi's double cropping.

### 1.7 The Americas

- **Basin of Mexico.** Chinampas (raised beds in the lake) gave several harvests a year; claims of up to seven are a
  modern review's [S]. A test of Sanders, Parsons & Santley's maize yields against the Santa María Asunción codex
  confirms their yields and maize eaten a head if seed is included, and revises household size down [S]. Offner
  (1980) [S] finds tribute-field yields "curiously low" in five towns. Robertson (1983) [S]: high yields a hectare
  without large subsidies. Nezahualcoyotl's dyke (1440s) separated fresh from salt water [N].
- **Andes.** Terraces, raised fields round Titicaca, potatoes freeze-dried as *chuño* for storage, llama caravans
  [N: Denevan, Treacy, Erickson; no figures read]. Inca state stores (*qollqa*) [N].
- **Food a hectare [from `land_and_settlement.md`, calc]:** maize about twice and potato three to four times the food
  a hectare of wheat with fallow. Seed ratios: maize 1:100 or more, potato about a tenth of the crop kept as seed [N].
- **Manioc** in the lowlands: high calories a hectare, stores in the ground, low protein [N].

### 1.8 Pastoral

- The project's steppe research (`steppe_and_household_states.md` §A1 [calc, unverified]): about 15 sheep units a
  person with a quarter of food from grain; about 1 person a km² of steppe (0.3–2); 18, 8 and 3 sheep units a km² on
  steppe, mountain and desert pasture; herd growth about 0.3 a year net of normal offtake, so a herd that loses 40%
  takes about six years to recover.
- Dahl & Hjort (1976) [S] set a minimum herd to support a household and show trade of milk and animals for grain
  lowers it; their per-person figure I could not read [gap]. FAO's pastoralism monograph [R] gives no densities.
- Herding takes few hands a herd; output is limited by grass, water and the herd (the capital), not by labour. A
  herding family's labour response is near flat beyond a few herders a flock.

### 1.9 How output responds to hands on given land

What the evidence supports, by system:
- **Dry grain (NW Europe).** Elasticity of output to labour about 0.3 (Clark's rents and wages after the plague;
  `wages_rents_risings.md`); yields fell 15–20% when hands an acre fell by about a third (England 1300s–1450s:
  row 1). Under a power curve at α = 0.3 a third fewer hands lower output a hectare by 11% [calc]; the rest is manure
  and quality (fewer beasts an acre of arable in some places; worse land given up first). m.
- **Wet rice.** Output a hectare about 9× England's with output a day about 0.9× (Allen) means days a hectare about
  10×. With a power curve at α = 0.3 and the same level, ten times the days give only twice the output; so most of
  the gap is a different system (water, double cropping, fertiliser, transplanting), not the same curve pushed
  further. Within the rice system the curve still bends: Buck's farms show output a farm rising almost in proportion
  to labourers (elasticity 0.97) but output a labourer falling (−0.67 with land held) (Wang, Guo & Deng [R]: their
  regression; the two need care in reading) [m–l]. Recommended α for wet rice 0.4–0.5 and a ceiling at two to three
  times the customary days [calc l].
- **Shifting and pastoral.** Output is bounded by land in the cycle and by herds; extra hands add little (α 0.1–0.2)
  until the system changes [N, l].
- **The ceiling.** No series of output against hands on fixed land was found for any system. The settlement build
  placed it at about 2.07 times 1337's hands a holding, where wages put the Malthusian floor [l]. The ceiling is a
  parameter to test, not a finding.
- **Boserup against Malthus:** both hold in one model if a system has a fixed curve and a denser population may move
  to a more intensive system at higher days a unit of output (§1.6). The switch is a choice by holders and must be
  costed in days and works, not granted by density.

### 1.10 Seed, feed and store loss

- **Seed.** England: about 2.5 bushels of wheat an acre [N], a quarter of the gross at a ratio of 4; rye and oats
  heavier [N]. Rice: transplanted seed a small share (1:20–1:50) [N]. Maize under 1%; potatoes about a tenth [N].
- **Feed.** Oats largely fed to horses; draught oxen grazed and ate hay and straw; the demesnes fed oats to horses in
  proportion to their number [N via Campbell]. Feed is a use of the harvest that grows with the draught stock.
- **Store loss.** 10% a year (England; Overton & Campbell [R via Broadberry]); the game's `food_spoilage` 0.2 a year
  is double; Qing granary rules allowed losses and turned stocks over (Will & Wong 1991) [N].
- **Milling and brewing.** 20–44% of grain lost in milling (oats most), 70% in brewing (Broadberry T19 [R]).

### 1.11 What carries a household from one harvest to the next (stage P1b)

The question: when a harvest fails, what stands between the household and the famine line, and what does using it
cost the next year? Six things, in roughly the order the evidence ranks them.

- **Grain carried over: little, and rarely.** McCloskey & Nash (1984) [R]: on the Winchester bishopric's manors "the
  usual case was no carryover at all" (in 1220 six manors of seventeen had any old grain, in 1236 three of
  eighteen); at Crawley 170 usable years 1208–1448 mention old wheat nine times, under 2% of the wheat grown; bonanzas
  came only after runs of good years (1223: old grain 57% of the crop on fifteen manors). Monastic barns were not
  evidence of big stores, because seed "was at medieval yields fully a quarter of the crop" and barns were built for
  the best harvest. The decisive test is famine: with harvests at a standard deviation of 35% and starvation at half
  of normal consumption, a carry-over of 20–50% gives waiting times between famines of 30 to 476 years, against the
  10–15 observed; so carry-over was "probably closer to 5 percent or less, except after a spectacularly good year".
  Storage cost explains it: rot "probably not more than 10 percent" a year, plus interest, against a seasonal price
  rise that paid for about that much. By spring 1316 "the old stocks became completely exhausted" (Lucas, quoted
  there); Winchester's net yields in 1315 and 1316 were about 45% of 1314's. [R h]
- **Who held the stock.** The lord's barn sold rather than lent: famine prices in 1316–17 "delivered bumper profits to
  many a demesne producer who still had surpluses to sell" (Campbell, book excerpt [S]). Ó Gráda (2005) [R]: a large
  farm near Paris sold *more* of its grain early in the famine year 1693/94 than in normal years; seasonal price rises
  in the famines 1693/94 and 1708/9 far exceeded the normal (Finland: about 10% from September to June in normal
  years, two to three times that in 1867/68), which he reads as stocks exhausted, not hoarded. The tithe barn held a
  tenth of the sheaves and the town's stores were bought in the market (Italian *abbondanza*) [N, not read]. **For the
  build:** a store of about 0.05 of a year's need with a tenth lost a year, held where the harvest is (the province),
  the granary building adding to it; no actor holds back grain against the price (that is wealth's market).
- **China, Korea, Egypt, India: the state's granary.** Qing ever-normal granaries held 2.2–3.3 Mt, 5–8% of a year's
  grain at the peak (`bureaucratic_empires.md` §5.1 [S]); magistrates bought cheap, sold below the market when dear and
  lent seed and food in spring, repaid after the harvest; community (*shecang*) and charity granaries were the
  gentry's (Will & Wong, *Nourish the People*, through that note and search results [S]; the open copy could not be
  fetched here). Zhili 1743–44: about 1.6 M people relieved for eight months (Will [S via that note]). Korea's
  *hwangok* lent at 20% for six months, later 10%, and after the wars of the 1590s–1630s turned into loans forced on
  people "regardless of need" [S via that note]. Mamluk Cairo: relief by the sultan and the amirs was charity, not a
  reserve, and the sultans and high amirs gained from the high prices (Levanoni, after Sabra 2000 [S]); grain riots
  (Shoshan 1980 [S]). Mughal India: famines in the north, Bengal and the south (five in 1573–95 [S]); rulers opened
  grain stores and remitted revenue in some famines (Wikipedia, Famine in India [S]); village storage pits (Habib [N,
  not found]). **For the build:** the granary is a building that raises the province's store (crown, town or lord as
  its owner), and the advance of seed is recorded against the province's holder; a state that relieves is the realm's
  decision (not built here).
- **Spring crops and mixed sowings.** Winchester's reeves sowed wheat, barley and oats; oat yields ran against wheat's
  and barley's, so the portfolio swung less: in 1409 wheat alone would have raised the yield's coefficient of
  variation from 13.2% to 19.4% (Salter 2023, LSE blog [S]). Drage (barley and oats) and maslin (wheat and rye) were
  sown for the same reason [N: not found in what I read]. **For the build:** this is inside each system's weather
  weight (north-west dry grain's swing is the portfolio's); a re-sowing in spring after a failed winter crop is not
  built.
- **Beasts eaten or sold.** In 1315–17 draught animals were slaughtered and seed grain eaten; the cattle murrain of
  1319–20 then took about 62% of bovines (Wikipedia, Great Famine; Slavin 2012 [S]). A herd is a store that walks: it
  is killed when the grass fails (no hay for the winter) and when people go hungry, down to the beasts they cannot
  farm without; the steppe's herd grows about 0.3 a year net and takes about six years to recover from a 40% loss
  (`steppe_and_household_states.md` §A1 [calc, unverified]). **For the build:** the farm's herd (livestock units, from
  Broadberry T4/T9: 51 units a hundred acres of arable in 1300, about 1.24 a head [R]) is killed into food when its
  feed falls short and in famine down to half its normal (the plough teams and breeding stock [N l]); it grows back at
  a system's increase.
- **Seed: kept, eaten, borrowed or advanced.** Seed a hectare does not fall with the crop, so a bad year's seed is a
  larger share of a smaller harvest: at 45% of normal the quarter becomes more than half [calc]. Credit rose in
  dearths and was often in grain: at West Halton 9 of 11 recorded loans were in grain or malt, 6 of them made in poor
  harvests (1311, 1315, 1318, 1332–3); up to two-thirds of village households were in credit at once c. 1377, mostly
  between peers (Briggs, via `wealth_and_enterprise.md` [S]). The mezzadria landlord supplied the seed and stock
  (Munro [R]). Lords advancing seed to tenants (Dyer) and the French *prêt de semence* I could not find [N]. The
  Chinese granary's spring loan of seed was repaid in kind after the harvest; the Korean loan cost 10–20% for six
  months [S]. **What it cost the next year:** Bekar (2019, JEH, abstract [S]) finds harvest shocks persisted, a failed
  harvest raising the chance of the next failing by 20–30%, through "varying supplies of seed corn and other harvest
  inputs" as peasants balanced consumption against stores and sowing; Campbell & Ó Gráda (2011) [S]: the worst famines
  were back-to-back shortfalls. **For the build:** the seed the farms lack at sowing comes first from their own food
  above the famine line, then from the province's stores and food above it, recorded as owed in kind by the province
  to its holder (or the crown); what still lacks is not sown (thinner sowing), and the crop next year is smaller
  whatever the weather. The claim is a quantity, not credit: wealth (§3.4 of its design) settles it and sets any
  interest.
- **Gleaning, famine foods and flight.** Gleaning was the poor's right after the reaping [N]; the poor ate grass in
  Mamluk famines (popular account [S]); in spring 1316 deaths in Ypres rose sharply (Lucas, via McCloskey & Nash [R]),
  the town drawing the hungry from the country [N]. **For the build:** these are the famine line's and migration's
  (harvests and settlement), not new stocks.

### 1.12 Somewhere for arable to go: grass (stage P1b)

- **England after 1348.** Arable fell from 11.52 to 7.64 M acres (1300–1450; Broadberry T1 [R]) while livestock units
  a hundred acres of arable rose from 51 to 56–58 (T4 [R]) and the pastoral share of farm output from 47% to 70%
  (T9 [R]). Campbell's demesnes cut their sown acres and kept more sheep (*English Seigniorial Agriculture* [N]); the
  deserted villages of the Midlands became sheep walks (Dyer [N]; `land_and_settlement.md`). The cause on every
  reading is the price of labour against the price of wool, meat and grain: grass needs far fewer hands a hectare.
- **What grass returns to a day and a hectare [calc l].** A shepherd keeps about 350 sheep on some 140 ha of down for
  about 300 days: about 6 rations a year in mutton and ewe's milk (0.04 a hectare, 2 days a hectare, 0.02 a day); a
  cow on 1.5 ha gives about 550 litres of milk and some beef, about 0.75 rations for 45 days of milking and care (0.5
  a hectare, 30 days a hectare, 0.017 a day). Dry grain gives 2.0 rations a hectare gross for 40 days (0.05 a day at
  custom, falling with more days, 0 below the floor). So at 1337's hands a hectare grain wins by the hectare and the
  day; when hands fall below the curve's floor the last hectare of grain returns nothing while grass, needing a
  twentieth of the days, still returns its level. Wool, hides and horses go to markets (P5); here grass is its food.
- **Transhumance and the steppe.** Castile's Mesta moved some millions of sheep between summer and winter grazing
  [N]; the Alps and Pyrenees moved herds up the mountain in summer [N]. On the steppe about 15 sheep units a person
  (a quarter of food from grain), 18 units a km² of steppe and 3 of desert, about a person a km² (`steppe_and_household
  _states.md` §A1 [calc, unverified]); a herding household of two or three workers moves about 100 units over some
  500 hectares the year round (1.5 days a hectare) [calc l]. Drought and the *dzud* winter swing the herd more than
  a harvest [N].
- **The choice, as built.** A hectare goes to grass when the rent of the last hectare of grass (rations a hectare at
  the margin, less nothing for seed) exceeds the last hectare of grain's (less its seed), both read at the province's
  own days and the local price; arable worked below the floor is the first to go. No rule says scarce hands move land
  to grass: the curve does.

**Systems that remain (not built).** Norse and Scottish infield–outfield with the byre's winter hay; Ceylon's dry-zone
tank villages (a work, the tank, more than a system); tidal and mangrove rice of the Upper Guinea coast; wild sago in
New Guinea and the Moluccas; raised and ridged fields (Titicaca, the Maya lowlands); reindeer herding in the north;
offshore and river fisheries (the Baltic herring, the Nile delta's lakes, the Newfoundland banks). Inshore fishing,
the forager and the pastoral nomad are on the globe from stage P1c (§1.13).

### 1.13 Crops are held by peoples, and pass between them (stage P1c)

- **What a people does not grow it does not have.** Asian rice (*Oryza sativa*) was not grown on the African mainland
  in 1337 outside the Swahili coast's gardens: it reached Madagascar with the Austronesian settlers of the first
  millennium, and the rice of the inner Niger delta and the Upper Guinea coast is another plant, *O. glaberrima*,
  domesticated there and grown by its own system of tidal, flood and upland fields (Carney 2001, *Black Rice* [N]).
  The same climate in Zambia and in Bengal therefore carries millet and sorghum in the one and paddy in the other.
  No rule of climate gives this; a record of what each people grows does (the gazetteers' staples and animals,
  `history/crops.json`).
- **The plough is a practice, and it did not spread south.** No plough was used in Africa south of Ethiopia before the
  colonial period (Goody 1971, *Technology, Tradition and the State in Africa* [N]): the hoe, with land to spare and
  the tsetse belt against draught cattle. The plough is held where the gazetteers record a draught system or a cereal
  with cattle, oxen, buffalo or yaks (not "dwarf" cattle or "tsetse" country), and it does not pass by contact in
  the game (`spreads: false`).
- **Early-ripening rice was a practice that passed by order and by example.** The Song court distributed Champa rice
  in Fujian and the lower Yangzi in 1012; double cropping in the south followed over centuries (Ho 1956, "Early-
  ripening rice in Chinese history", *EcHR* 9: 200–218 [S]). Double-cropped paddy needs it (`early_rice`).
- **The Columbian crops: how fast.** Maize was grown in China within two or three decades of 1550 (Yunnan and Fujian
  gazetteers, 1550s–60s) and the sweet potato came from Luzon before 1594; both took two centuries to fill the hills of
  the south and west, with the eighteenth century's migrants into the uplands (Ho 1955, "The introduction of American
  food plants into China", *American Anthropologist* 57: 191–201 [R, abstract and summaries]). In Africa maize is
  first recorded about 1540 and was common on the Gold Coast by the middle of the seventeenth century, a staple of
  Asante in the eighteenth and nineteenth (McCann 2005, *Maize and Grace* [S, reviews]); in Europe the Venetian
  republic grew it in the seventeenth century. The potato was a field crop of the north European plain only after
  about 1700–50, and with it the old world's population density rose by an eighth to a quarter where the land suited
  it (Nunn & Qian 2011, *QJE* 126: 593–650 [N]). Crosby (1972, *The Columbian Exchange* [N]) for the frame: the new
  crops crossed with the ships and the empires and spread by land among peoples who saw them yield; Watson (1983,
  *Agricultural Innovation in the Early Islamic World* [N]) for the old world's own case: sorghum, rice, hard wheat,
  sugar cane and cotton moved west over three to four centuries along the caliphate's roads and courts.
- **What this gives as a rate [calc l].** Contact first, then adoption where the crop out-yields what is grown, over
  one to a few decades in a province once neighbours hold it, a front of the order of 5–20 km a year by land, faster
  where a court or an empire carries it across a sea. As built: a crop's share of a province's people moves each year
  by `production_crop_rate` (0.07) × contact × what is not yet held, contact being the mean share of its land
  neighbours (weight 1), the best of the sea zones it fronts (0.5) and the best in its realm (0.3); a province not yet
  holding it takes it up only in proportion to what the system it would open out-yields the one in use, and holds it
  above half. A province alone beside one that holds it takes 15–35 years.
- **Fishing.** A coral reef sustains about 5 t of fish a km² a year (Newton, Côté, Pilling, Jennings & Dulvy 2007,
  *Current Biology* 17: 655–658 [S]); temperate inshore water a fraction of that [N l]. A day's fishing returns a few
  thousand kcal over the search (Kelly 1995, *The Foraging Spectrum* [N]). As built: the ground is a belt 2 km off
  each km of the province's coast (an island's shore at most 1.5 times a round island's of its true area), worth 0.024
  rations a hectare, 2.5 times that on the reefs within 30° of the equator.
- **Islands.** An island's people live on what its land and its reef carry: its crops and tree crops on the land, its
  fish on the belt around it. The P1 floor `area_factor_min` held their capacity up before any fishing; it stays as
  the job model's, and the fishing ground is added to the food.
- **Foragers.** 0.05 to 2 people a km² (rich coasts and rivers the most) [N l]: the forager system's level is a
  placeholder in that range, and a forager people's fish come from the coast as anyone's.

### 1.14 Herds as a stock: beasts by kind, their year, and the herd as capital (stage P5a)

- **What England held, by kind (Broadberry, Campbell, Klein, Overton & van Leeuwen 2010, CAGE WP 21 [R], the working
  paper of the 2015 book).** T4, 1300–09: milk cattle 0.68 M, beef cattle 0.61 M, calves 0.68 M, sheep 16.14 M, swine
  0.92 M; 51.37 livestock units a hundred acres of arable (adult cattle 1.2, immature 0.8, sheep and swine 0.1: Campbell
  2000 pp. 104–107 [via R]). 1400–09: sheep 13.10 M, 57.45 units a hundred acres; 1450–59: sheep 16.24 M. Non-demesne
  cattle density a third below the demesnes'; the peasants' working animals three quarters of the demesnes' density
  (Wrigley 2006: 449, used by Broadberry et al. §II.1 [R]). Swine were the peasants' beast as much as the lords'.
- **What a head gave (ibid. T5–T6 [R]).** Shares producing: milk 90% of milk cattle, beef 15%, veal 14.1%, mutton 26% of
  sheep, pork 49% of swine, wool 90% of sheep. A year c. 1300: milk 100 gallons a cow, beef 169 lb a carcass, mutton
  22 lb, pork 64 lb, wool 1.48 lb a fleece (Britnell's benchmark 1.4). Hides and skins from every beast that died or
  was killed; hay from the non-farm horses (2.4 t a horse: Allen 2005, via ibid.).
- **What the grass earned against the plough (ibid. T9 [R], current prices).** 1270s: arable 52.9%, pastoral 47.1%
  (dairy 8.4, beef 2.7, pork 4.3, mutton 16.4, hay 0.7, wool 14.0, hides 0.7); 1350s: pastoral 63.4% (wool 14.9);
  1450s: pastoral 70.3% (wool 9.3). Wool's share of the pastoral output: 0.30, 0.24, 0.13. The relative price of
  pastoral to arable goods shows no clear medieval trend (ibid.). **Arable (T1 [R]):** 11.52 M acres in 1270 and 1300
  (7.40 M sown), 8.73 M in 1380, 7.76 M in 1420, 7.64 M in 1450. (Last round's "9.4 M in 1400" was from memory and
  wrong: about 8.2 M interpolated.)
- **Births and deaths.** Slavin (2020, "Mites and merchants", *EcHR* 73(4) [R]): sheep mortality in normal years about
  10% (wethers 6%, rams and ewes 8%, yearlings 13%, lambs 16%), bovines about 4%. Scab, 1276–80: demesne flocks fell
  by at least half (deaths about 43%, panic sales 6%, panic slaughter 1%); outbreaks of 1285–6 (38%), 1293–4 (32%),
  1313–14 (20%); the flocks were back to their 1274 level only by 1332. Cattle: calves 0.68 M to 1.29 M mature (T4),
  a calf a year from about half the cows [calc]. Andean camelids at the Quimsachata station (Puno, 2021 [S, the
  abstract]): real birth rates 20.8% (alpacas) and 22.3% (llamas) of the breeding females; mortality 6.8% and 4.8%.
  Small stock restock far faster than cattle and camels and die faster in a drought (Dahl & Hjort 1976, as summarised
  by the ODI [S]; the maximum cattle herd growth about 11% a year [S, garbled in the FAO copy]).
- **The draught team.** Oxen still outnumbered horses two to one as demesne draught at the end of the fourteenth
  century; a plough horse or ox worked a little over five years, a cart horse about seven (Langdon 1983 thesis, as
  reviewed [S]); a horse worked about half as fast again as an ox on dearer feed (Langdon 1986 [N l]). An ox team
  ploughed about half an acre a day (Langdon via Claridge et al. [R], §5). The ploughland of 120 acres for an
  eight-ox team (the carucate [N l]) gives 0.165 oxen a hectare of arable; Campbell's demesnes c. 1300 kept about nine
  working animals a hundred sown acres [N l, from memory]. Buck's China (1929–33): one draught animal a farm of 1.69
  ha, 0.45–0.73 a hectare (§1.4 [R]).
- **Murrains.** The panzootic of 1315–25 came from central Europe (Newfield 2009 [S]); in 1319–20 about 62% of the
  bovines of England and Wales died (Slavin 2012, *EcHR* 65(4), abstract [S]; 62% against 4% in a normal year,
  Slavin 2020 [R]). Recovery took a decade and more, and sped the turn to horses (Slavin 2012 [S]).
- **Winter and the worst season.** Northern herds were bounded by the hay and straw that carried them through the
  winter, not by the summer's grass [N m]; on the steppe the *dzud* (a winter of ice over the grass) killed beasts in
  numbers: Mongolia's 1999–2001 dzuds halved the national herd, which was back by 2006, mostly in goats (a Hokkaido
  University study [S, a snippet]).
- **The herd as store and capital.** Households sell or kill beasts in a bad year, but less than the textbook: in
  Burkina Faso livestock sales offset at most 30%, probably about 20%, of the income lost to drought (Fafchamps, Udry &
  Czukas 1998, *JDE* 55 [S, the abstract]); a herd too small to restock leaves the herders' life (East Africa: 4–5.5
  tropical livestock units a person to live by herding; 3.3 for agro-pastoralists in Karamoja [S]). The herd is the
  capital: output follows the beasts, and another herder adds little (§1.8).
- **Not found:** Khazanov's *Nomads and the Outside World* (the steppe's herd per person and its losses: only the
  project's own steppe note, §1.8); Slicher van Bath's stocking tables; reindeer herd rates (every reindeer value is a
  placeholder); Newfield's numbers for the continent.
- **As built (P5a, design §14).** Ten kinds (`common/beasts`) with the values above and their markers; cattle, sheep
  and pigs pinned to England c. 1300 (Broadberry T4–T9, Slavin 2020), the rest placeholders marked as such.
- **The keepers (part 2's addition, design §14 P5a).** Dyer, *Lords and Peasants* pp. 150–51 (via Munro, "The late
  medieval decline of English demesne agriculture", n. 49 [R]): one shepherd to 250–300 sheep on the Worcester manors in
  the late 1380s, 400–500 in 1449–50: at 0.1 livestock units a sheep and some 300 days, 6–12 days a unit a year.
  Claridge & Langdon 2015 (*AgHR* 63(2) [R]): of 3,748 famuli c. 1300, ploughmen 1,423 (38%), carters 427, shepherds 346
  (9%), dairymaids 192, cowherds 133. The grass_mixed system's floor (its least care) is 5.4 days a unit, its custom 20;
  the model's herders in 1337 give 7.5 (generated), 8.6 (Earth), 6.7 (globe) days a unit on the grass: in the sources'
  range, not several times it. **Camelids:** Wheeler 2012 (*J. Camelid Science* 5 [R]): the pre-conquest number cannot
  be estimated; it was larger than today's (some 3 M llamas and 3 M alpacas), and fell by up to 80–90% in the century
  after 1532. Reindeer: the Chukchi and Koryak great herds are of the 18th century; before, small transport herds
  (Krupnik 1993, *Arctic Adaptations* [N]).

### 1.15 The price of grain: uses beyond bread, one market, stocks (part 2)

- **Price on yield where nothing was carried in (Clark 2001, "Markets and economic growth: the grain market of medieval
  England", working paper; *Cliometrica* 2015 [R]).** Wheat 1208–1453, the 82 years whose previous price was at or above
  the mean of the ten before (no motive to store): lnP = 0.050 − 1.342 lnY (s.e. 0.026, 0.136; R² 0.56), price over the
  previous ten years' mean, yield over 1208–1453's: ×1.40 at 0.8 of normal, ×1.59 at 0.735, ×1.80 at 2/3. After cheap
  years prices sit below that line: the implied carry-over (Table 7) is 40% of a typical crop after a price under 0.6 of
  the decade's mean, 19% after 0.6–0.7, 12–13% after 0.7–0.9, 9% after 0.9–1.0, about 1% after a dear year.
- **Persistence (ibid. Table 6).** Lag-one autocorrelation 1208–1349: wheat yields 0.19, wheat prices 0.51, barley 0.48,
  oats 0.48, the average of grains 0.49; 1350–1499: yields 0.12, prices 0.38. Without stocks prices would follow the
  yields' autocorrelation: storage between years was always taking place.
- **One market (ibid. Tables 1–3, §3).** On 40 manors, once the national price is in, local yields move the local wheat
  price in 4 cases of 40 (doubling the yield: +2.5%); a 1% rise in the national price raises the local 0.997%. Carriage
  explains differences of about a fifth of the average price between places (overland 0.2 s a quarter per 10 miles on
  6 s; water a tenth of it), against raw differences near half that are mostly measures and quality.
- **The cost of carrying (ibid. §5).** "The price would have to be expected to be 10–15% higher next year to make
  storage profitable"; the rise within the year 12.5% (wheat and rye, before 1350); interest near 10%, storage under 5%.
  McCloskey & Nash 1984 (*AER* 74 [R]): carry-over "probably closer to 5 percent or less, except after a spectacularly
  good year", rot not more than 10% a year. Brunt & Cannon 2021 (*EHR* 75(3) [R]): 3–11% of the harvest carried in
  1750–1850, the return on carrying negative on average and risky; trade between places substitutes for stocks
  (Persson 1999 [N]).
- **The uses beyond bread (Broadberry et al. 2010 WP21 T19 [R]).** 1300/09: 2,256 kcal a head a day of arable produce net
  of seed, 1,242 after storage loss (10%), milling and brewing losses and fodder (55%); barley 60% eaten and 40% brewed
  before the Black Death, half and half after; oats to the horses (some 3.4 M bushels of 56.6 M net of seed in 1300).
  Ó Gráda 2005 (*JIH* [R]): prices rose some 10% from September to June in normal years, two- or threefold in famines.
- **Elasticities.** Campbell & Ó Gráda 2011 T2 [R]: wheat −0.64 to −0.79, barley −0.37 to −0.45, oats −0.29 to −0.33;
  Persson 1999 −0.6 [via Barquín 2005, R abstract]; Fogel's −0.2 "implausibly low" (ibid.). Clark's −1.342 (an
  elasticity of −0.75) is wheat's, and in years with nothing carried in.
- **As built (part 2, design §14).** The demand for grain is bread (hunger_start's ration at a price of 1, elasticity
  food_price_elasticity 0.4) plus the uses beyond it (food_surplus_elasticity 1.0) at the market's custom a head; one
  market, one price apart by carriage (Access: 2.5% of the price a day of carting); the market's holders carry against
  the next harvest's expected price at production_grain_interest 0.1 and the store's loss 0.1, within
  production_grain_hold_room 0.4 of a year's need (Table 7's largest carry-over). **Not found:** Fogel 1992's text; a
  medieval storage elasticity; the size of the market Clark's national price stands for in the model's markets.

---

## 2. Works (question b)

### 2.1 Irrigation and drainage

- **Egypt:** §1.3. Two owners: the village for its basins, the sultan's officers for the interconnecting works, with
  corvée as the labour; upkeep ≈ 10–14 man-days a hectare a year; silt 0.5–1.5 m a year; a quarter of the revenue
  [R h]. Neglect followed loss of people and the elite's shift of the burden.
- **Low Countries.** Soens (Dutch article [R in part]): Flemish counts rarely paid for coastal defences; local
  *wateringen* and landholders did; the prince's subsidy in 1497 was 100 of 1,600 pounds groot; in 1533–34 central
  government paid 2,083 against towns' and wateringen's 2,717. In the Eighty Years' War works were neglected and the
  late 16th century saw deliberate military inundations. Soens 2011 "Floods and money" [S]: investment fell with the
  14th-century crisis of peasant smallholding (the small holders could not pay); single storm surges caused only
  short disruptions where works were kept. Water boards [S]: from the 12th century, funded by a levy on landholders
  by area, with votes for holders of 20 ha or more; sea-front polders carried the sea dyke's upkeep.
- **Reclamation by lake drainage:** Beemster 1608–12, about 7,100 ha by 40–50 windmills for about 1.5 million
  guilders, about 200–250 labourer-days a hectare [`land_and_settlement.md`, calc, unverified]; Holland reclaimed
  1,000–2,000 ha a year 1590–1640 [same, unverified]. Reclamation labour: grass 5–10, scrub 20–50, wood 75–150 days a
  hectare; gravity drainage 100–250, pumped lakes 200–600 [same].
- **Lombardy:** §1.2; communes, dukes and large landowners built canals and drained the lower Po plain [R].
- **China.** Qing river works were the largest civil expense of the state; in principle the state's duty reached
  only the Yellow River and Grand Canal works and major banks and irrigation, the rest being local [S abstract,
  Social Science History, "Public interest and the financing of local water control in Qing China, 1750–1850"].
  There was no single conservancy: regional engineering bureaucracies kept the Yellow River and Grand Canal together
  [S]. Dodgen (1991, 2001) [S]: the Yellow River works decayed 1796–1855 with corruption, cost and silt, ending in the
  1855 course change. The Ming and Qing sacrificed Huaibei's local drainage to keep the Grand Canal supplied
  (Modern Asian Studies [S]). Tael amounts not found [gap].
- **Angkor.** Penny et al. 2018 [S]: a model of the network shows cascading failure by erosion and sedimentation after
  decades of drought followed by intense monsoons in the mid- to late 14th century; war with Ayutthaya and changes in
  religion and trade are rival or joint causes.
- **Bali and Sri Lanka** [N]: Lansing's water-temple networks coordinated irrigation without a state; Leach's Pul
  Eliya village tanks were built and kept by villagers.
- **Qanats** [S]: years to build, cheap to run, shafts cleared of silt; owners were villages, landlords and waqf
  [N]; no costs found.
- **Valley of Mexico** [N]: dykes, causeways and aqueducts built by city-states with tribute labour; after the
  conquest the Spaniards drained the lakes (the Desagüe, from 1607).

### 2.2 Terraces

- Andes, Yemen, south China, Java, the Mediterranean [N]. Build and upkeep figures not found [gap]. Terraces hold
  soil and water on slopes; when unkept they slump and erode (one of the failure modes the Magdalene flood shows on
  unterraced slopes, §3).

### 2.3 Mills

- England c. 1300: about 10,000 mills grinding about 80% of the grain; manorial mills about 40% of milling south of the
  Humber; suit of mill (tenants bound to the lord's mill) and multure (a toll in grain) [S Langdon 2004]; where peasants
  had choice, competition kept tolls low except in the north [S]. About one mill to 450–500 people [calc].
- Fulling mills from the 10th century in Italy, the 12th in England; a single fuller with a mill did a cloth in a day
  or less, against three to five days for two journeymen and a master by foot: a 3.3-fold rise in productivity, a
  70% cost saving; fulling was about 20% of pre-finishing costs by foot and about 5% by mill (Munro [R]). Often a
  grain mill converted.
- Windmills from the 1180s in NW Europe [N]; Dutch drainage mills (above).

### 2.4 Granaries

- Qing ever-normal granaries held grain against dearth and sold it in spring (Will & Wong 1991) [N]; holdings
  reached tens of millions of *shi* in the 18th century [N]. Inca *qollqa* [N]. European town granaries and princely
  stores (e.g. Nuremberg, Venice) [N]. A granary is a building whose capacity limits how much food can be carried
  over at the store-loss rate.

### 2.5 Roads, bridges, rivers, canals, harbours

- **Freight** (Bogart 2013 survey [R]): road c. 1700 about 1.2 shillings a ton-mile, packhorses about 12% dearer than
  wagons; anciently navigable rivers (Thames, Severn) 0.12 s (a tenth of road); river navigations made in the early
  1700s 0.41 s (a third: tolls and less competition); canals about a third of road by 1800; coastal coal Tyne to
  London 0.017 s a ton nautical mile in 1700 prices c. 1750. Packhorses were the better technology on bad roads and
  stayed common in the north and west; "highly trafficked roads deteriorated rapidly if there was insufficient
  maintenance". Wagon loads rose from a few tons to 6–7 by 1800.
- **Medieval England:** land : river : sea about 8 : 4 : 1 a ton-km (Masschaele 1993 via `trade.md` [R there]).
- **China:** sea freight Shanghai–Tianjin 0.20 g of silver a t-km against 2.46 by the Grand Canal (about 12×); grain
  carried by canal to Beijing cost two to three times its price (Li & van Zanden [R]).
- **Bridges, harbours:** costs not found beyond castles (Edward I's Welsh castles £8,000–25,000 each, peak 2,600 men
  at Beaumaris; `economy_lords_military.md`) [gap].

### 2.6 Who built and who owned: Wittfogel and the critics

- **Wittfogel (1957)** [N]: large-scale irrigation needs centralised management, which makes "hydraulic despotism".
- **Critics** [N unless marked]: Leach (1959) on Sri Lanka's village tanks; Hunt & Hunt (1976) and Mitchell (1973) on
  local management; Lansing (1991) on Balinese temples; Butzer (1976) on Egypt's local basins (Borsch [R] confirms a
  two-level system). Bentzen, Kaarsen & Wingender (2017 [S]) find countries more dependent on irrigation are about
  six points less democratic on polity2, through elites monopolising water and land, "which may be different from"
  Wittfogel's mechanism.
- **The pattern across cases [R where marked above]:** states built and kept the interconnecting works that served
  many places and their own revenue (Egypt's sultani works; the Yellow River and Grand Canal; Milan's canals);
  villages, temples and water boards kept local works (baladi basins, Balinese subak, Dutch polders); lords built
  mills for the toll and kept the monopoly; merchants and town capital drained lakes when grain was dear (Beemster).
  Labour came as corvée where the builder could compel it (Egypt; Qing; the Andes) and paid where it could not (the
  Low Countries; English mills and castles).

### 2.7 Neglect and failure

- Silt fills canals at 0.5–1.5 m a year (Egypt) [R]: a canal 2–4 m deep is choked in 2–8 years without clearing
  [calc]. Egyptian sultani decay over decades after 1347 [R].
- Dutch and Flemish dykes: failed in war and by deliberate inundation; storm surges did lasting damage where
  smallholders could no longer pay the levy (Soens [R/S]).
- Angkor: cascade after hydrological shocks once sedimentation had begun [S].
- Roads: rapid deterioration under traffic without upkeep (Bogart [R]).
- Project values: bureaucracy design condition loses 0.03 a year without upkeep and breach probability
  0.5(1 − W)² × wet; settlement design: a neglected sea dyke fails within 10–30 years [design values, unverified].

---

## 3. Soil (question c)

- **Nitrogen.** Allen (2008, JEH [S]): nitrogen limited yields; nitrogen-fixing crops (peas, beans, clover) explain
  about half the rise in English yields to 1800; rest cultivation, better seed and drainage the rest; soil nitrogen
  rises slowly, so yields respond over years. Campbell [N via `land_and_settlement.md`]: no general exhaustion of
  Norfolk's soils before 1348; high-yield Norfolk farming relied on legumes and intensive labour.
- **Manure and stock to land.** Livestock units a hundred acres of arable 44–58 in England 1270s–1450 and 38–41 after
  1550 (Broadberry T4 [R]); fewer animals an acre in the 13th century in the most densely settled places is the
  classic "Postan" squeeze [N]. Manure is the link between pasture and arable.
- **Fallow.** A third to a half of arable rested; fallow was grazed and ploughed; it restored moisture (the
  Mediterranean) and nitrogen slowly [N].
- **Flood silt.** The Nile and the Ganges delta renewed soil each year; Egypt's basins needed no fallow [N].
- **Salinisation.** Jacobsen & Adams [S] against Powell [S]: irrigation without drainage raised salt; leaching and
  fallow lowered it; the scale in Mesopotamia is disputed.
- **Erosion.** The Magdalene flood of July 1342 caused more than 30% of the soil erosion of the past 1,500 years in the
  studied areas of central Germany; some villages lost more than half their arable (Bork et al. [S]); extreme events
  started gully systems and delivered over half of the colluvium in the studied central European areas (Dotterweich
  & Dreibrodt [S]); gullies over 10 m deep cut arable in southern Lower Saxony, and cultivated slopes lost a mean of
  232 cm of soil over the medieval and modern periods (Bork & Bork 1987 [S]). Medieval clearing of slopes set this up.
- **Yearly rates.** I found no measured yearly rate of fertility decline or recovery. The design must take the rates
  as parameters to test: yields falling over decades where manure and fallow are cut; recovery over 5–20 years of
  rest (by analogy with Boserup's fallows and the swidden literature, [N/l]).

---

## 4. Hands (question d)

- **Days worked.** English famuli worked 316 days (1300) to 352 (1400) (Claridge et al. [R]). Annual ÷ day wages imply
  257 days (1560–99), 266, 276, 286 (1700–32), 295 (1733–36) (Clark [R]); medieval craftsmen needed at least 201 days
  for food alone. Humphries & Weisdorf (2019) [S]: casual labourers 150–165 days. Broadberry et al. (2013) [S]: 165
  (1433) → 257 → 286. Japan 310–330 from about 1700, Eastern Japan shorter than Western (Kumon [R]). Yangzi farm hand
  345 (Li & van Zanden [R]). So the work year is a state between about 150 and 350 days, by class (servant, cottar,
  holder), custom and need.
- **Holy days.** Sundays and feast days were days without work; the number of feasts in late medieval England is
  usually put at 40–50 beyond Sundays [N]; Henry VIII's 1536 injunctions cut feasts in harvest and term time [N];
  a popular figure of 27 holy days plus Sundays by 1559 [S, weak]. Hutton and Duffy have the counts [not read].
- **Industrious revolution.** De Vries (1994, 2008) [N]: households raised days worked to buy new goods. Voth (2001)
  [N]: London's work year rose 1760–1830 as holy days and "Saint Monday" fell. Critics: Allen & Weisdorf (2011) [N]
  find English farm labourers worked more from need, not taste; Kumon [R] reads Japan's long year as poverty.
- **Women and children.** Women's day wages were about 0.50–0.68 of men's (1270–1350); women reaped, bound, made
  hay, mowed and sheared; women worked as field hands for less than half the year by the mid-18th century (Burnette
  2007, via Humphries & Weisdorf 2015 [R in part]). Bardsley (1999) and Hatcher (2001) dispute whether low wages
  reflected less work done or custom [S]. Plough societies drew less on women for field work (Alesina et al. [S];
  Boserup 1970 [N]). Seclusion of women in parts of the Islamic and Hindu world lowered field work among the
  propertied [N, stereotype risk: it was class-specific]. Children herded and weeded from about 7 [N]; servants in
  husbandry, aged about 15–25, were a third to a half of hired farm labour in early modern England (Kussmaul 1981)
  [N].
- **Nutrition and capacity.** Fogel (1994) [N]: in France c. 1790 the bottom 10% lacked the energy for regular work
  and the next 10% could do under three hours of light work a day. Critics [N]: the energy requirement figures and the
  assumed distribution of calories are uncertain. England's 1,381 kcal a head in the 1300s (Broadberry [R]) is below a
  heavy worker's need; men doing field work needed 3,000–3,500 kcal [N]. A hungry province does less work.
- **Dependency.** Plague mortality was in part age-selective (the 1361 "children's plague") [N]; a plague that kills
  adults raises dependents a worker; Chayanov [S]: households with more consumers a worker work harder (the
  labour–consumer balance), within the family's cycle of 20–30 years; critics show class and access to land mattered
  too [S].

---

## 5. Draught and tools (question e)

- **Teams.** English demesnes ploughed with ox teams of four to eight, often mixed with horses; peasant ploughs were
  often shared [N]; an ox team ploughed about ½ acre a day (Langdon 1986 via Claridge et al. [R]); peasant draught
  density was about ¾ of the demesnes' (Wrigley via Broadberry [R]). Horses replaced oxen slowly: faster, dearer to
  feed (oats) (Langdon [N]).
- **China:** about one draught animal a farm of 1.69 ha; 0.45–0.73 a hectare, 2.25 in the south-west rice zone (Buck
  via Wang et al. [R]). **Japan:** oxen and horses fell 68% in a region of central Japan from the 1670s to the 1820s as
  labour replaced them (Kumon [R]). **India:** bullocks for ploughing and wells [N].
- **Without a team.** Digging by spade or hoe took several times the days of ploughing; I found no measured ratio
  [gap]. The design carries the ratio as a parameter (three to six [N, l]).
- **Murrains and war.** The panzootic of 1315–25 spread from central Europe (Newfield 2009 [S]); in England and Wales
  it killed about 62% of bovines in 1319–20 and sped the turn to horses (Slavin 2012 [S]). Armies took draught
  beasts for carts and food [N].
- **Cost.** An ox cost about 10–14 shillings in England c. 1300 [N], so a team of eight about £4–5: three years of a
  labourer's wages at 1–1½d a day [calc l]. Iron for shares, coulters, sickles and scythes was a small but cash
  expense; smiths were paid in grain [N]. Most peasants could not own a full team; they shared and hired [N].

---

## 6. Incentives (question f)

- **Share against fixed rent.** Marshall [N]: a share tenant works until the share of the marginal product equals his
  cost, so less than an owner. Cheung (1969) [N]: with contracts that specify inputs and landlords who monitor, share
  tenancy is as efficient as fixed rent. Stiglitz (1974) [N]: the share trades incentive against risk-sharing.
  Shaban (1987, ICRISAT villages [S]): output on share-cropped plots 16–23% lower than on the same household's owned
  plots, mostly from fewer inputs (labour, bullock time, fertiliser) — a Marshallian effect that monitoring did not
  remove. Mezzadria [R]: the landlord supplied capital, shared risk and monitored at low cost; it spread where
  capital mattered (vines, olives, mulberries).
- **Labour dues.** Customary week-work was less productive than hired labour; lords hired more and commuted dues
  (Stone 1997 [S]). In the east labour dues rose to three or four days a week (1520s–1680) (`wealth_and_enterprise.md`
  row 16).
- **Taxes and tax farming.** Mughal revenue took about a third of the crop (dastur) [S]; jagirs were moved every few
  years, so the holder had a short horizon and squeezed (Habib 1963) [N]; regional revisionists find more variety
  (Alam, Subrahmanyam) [N]. Ottoman land moved from timar (service grants) to tax farms (iltizam), and in 1695 to
  life farms (malikâne), lengthening the holder's horizon [N]. Qing land tax was light and fixed in quota after 1713
  [N]; Jiangnan's "one field, two owners" gave tenants a permanent, saleable surface right, and with it a reason to
  invest [N]. Byzantium: the powerful (*dynatoi*) absorbed peasant land against the 10th-century emperors' laws; the
  *allelengyon* made neighbours answer for each other's tax [N]. Egypt: the elite raised rents and used corvée
  after the plague; the villages' own works were neglected (Borsch [R]).
- **Insecurity.** War, raiding and arbitrary takings shortened horizons; investment in works stopped where returns
  were not secure (Flanders in the Eighty Years' War [R]; frontier zones [N]).
- **Corvée as a way works were built.** Egypt [R]; China (labour service for river works) [S/N]; the Inca *mit'a*
  [N]; European *Frondienst* for lords' roads and dykes [N].

---

## 7. Culture as data, not bonus (question g)

- **Staples and diet** follow land and climate first (wheat, barley, rye, rice, millet, maize, potato, manioc, dairy
  and meat on the steppe), then custom (barley beer, rice wine), then religion: pork forbidden to Muslims and Jews,
  beef avoided by Hindus (cattle kept for draught and milk) [N]. These change what land is used for and which animal
  stocks exist, not output as a bonus.
- **Inheritance and holding size.** Partible inheritance (Realteilung, south and west of Aachen–Erfurt) fragmented
  holdings and let the young marry on fractions; impartible (Anerbenrecht) kept holdings whole and sent the rest to
  service or away (`marriage_and_households.md` §5 [R there]). Holding size changes hands a holding and draught a
  holding, which the function reads.
- **Custom of work.** Holy days and rest days, seasonal migration, women's field work by system and class, the
  servant in husbandry; each has a measurable channel (days a year, participation by sex and age).
- **Evidenced against stereotype.** Evidenced: plough societies' lower female field labour (Alesina et al. [S]); Japan's
  long work year as a response to scarcity (Kumon [R]); holy days. Stereotype: "lazy" natives or "industrious"
  peoples as fixed traits; long hours appear where land a worker is small and draught dear, across cultures.

---

## 8. Other lines as inputs and outputs (question h)

- **Cloth (wool).** A broadcloth (24 × 1.75 yards) took over two weeks at the loom and about another week in other
  processes; 30–35 people for one cloth, including 2 weavers, 2 warpers, 8 carders and 8 spinners; in the 15th
  century a weaver employed about 8 carders and combers and 8 spinners; preparation, carding and spinning were two
  thirds of pre-finishing labour cost (Medici accounts); spinning was a part-time female occupation; raw materials
  were 65–80% of the wholesale price; finishing added 20%, or doubled the price for scarlets (Munro [R]). Wool a
  cloth: about 0.45 of a wool unit a cloth unit in the game (`markets.md`). The spinning wheel came in the 13th century,
  the Saxony flyer later; the workforce per cloth did not change before the 19th century (18th-century parliamentary
  inquiry, via Munro [R]).
- **Cotton.** Yangzi: growing, spinning and weaving a mu of cotton took 160–180 days (Huang [S]); a woman's weaving
  day earned ¾ of a man's farm day (Li & van Zanden [R]). India's cotton cloth [N].
- **Iron.** A Wealden furnace made about 8 tons of iron from 24 loads of charcoal: 2–2.4 t of charcoal a ton of pig;
  fining took more; 20–50 t of dry wood a ton of bar iron; a Sussex finery made no more than 50 t of bar a year; an
  18th-century furnace about 360 t (`woodland_and_fuel.md` §3, [S] there). The blast furnace spread from the 15th
  century; the bloomery made iron directly with more charcoal a ton and less output a hearth [N]. Ore travelled,
  charcoal did not.
- **Mining.** Silver and copper mines (Kutná Hora, Schwaz, Potosí) depended on drainage by adits and pumps and on
  timber; output followed the ore found and the depth reached [N; `money.md` §6 has the game's mines]. Mining labour
  and drainage costs a ton not found [gap].
- **Salt.** Lüneburg: 54 boiling huts with 216 pans round one brine well; it cleared its own forest and drew fuel from
  further away; solar salt from Atlantic and Mediterranean coasts needed no fuel (`woodland_and_fuel.md` [S there]).
- **Building.** Edward I's castles: £15,000–25,000 each, 4–7 years, peak 2,600 men at Beaumaris (Taylor, via
  `economy_lords_military.md`).
- **Carriage.** §2.5. A cart or wagon, a packhorse, a river boat and a ship carry at costs of about 8, 9, 4 and 1 a
  ton-km (medieval), or road 1, old river 0.1, river navigation 0.33, coast under 0.02 (c. 1700) [R].

---

## 9. Regions: what the evidence reaches and what is placeholder

| Region | Evidence | Placeholder |
|---|---|---|
| England, Low Countries | yields, livestock, losses, days, works owners, mills, carriage [R] | days a hectare [calc] |
| Mediterranean Europe | tenure (mezzadria), Lombard canals [R] | yields, days a hectare [N] |
| Egypt | works, corvée, upkeep, decay [R] | yields a hectare [N] |
| Mesopotamia, Persia | salinisation debate, qanats [S] | everything numeric |
| India | revenue system [S] | yields, days, works [N] |
| China | Buck's yields and draught, Yangzi rice, days, canal freight [R]; state and local works [S] | river works costs [gap] |
| Japan | work year, draught decline [R] | yields [N] |
| South-east Asia | swidden labour [S]; Angkor [S] | wet-rice Java, Bengal [N] |
| Sub-Saharan Africa | gender and hoe [S] | yields, days [gap] |
| Americas | chinampa and maize-yield debate [S] | terraces, raised fields, Andes [N] |
| Steppe | project's calc [unverified] | herds a person [gap] |

---

## 10. Where the evidence corrects PLAN.md §5.15

1. **The response to hands is per farming system.** §5.15 speaks of one curve of diminishing returns; the evidence
   gives different curvature and ceilings by system (dry grain bends early; wet rice absorbs days to a high ceiling;
   pastoral and shifting hardly respond). Allen's numbers rule out one curve with one α explaining Asia and Europe.
2. **Most of the difference between places is the system and its works, not density on one curve.** Wet rice's
   9× output a hectare is double cropping, water and fertiliser; Boserup's intensification is a change of system at
   a cost in days, not a bonus from density.
3. **Works were built and kept by many kinds of owner;** Wittfogel's state is one case of several. Neglect is fast
   (silt 0.5–1.5 m a year) and the decay of Egypt's system after the plague came from who bore the burden, not from
   loss of hands alone.
4. **Incentives act through inputs.** Shaban's sharecropping gap is fewer days and less manure on the share plot;
   mezzadria shows the landlord's capital can outweigh the share. §5.15 is right to forbid a percentage off output.
5. **Days worked vary two-fold** (150–350); labour dues are days at lower effort; nutrition limits capacity.
6. **Sources in §5.15 written from memory:** Campbell and Allen check out in direction (Broadberry et al. and Allen
   2008/2009 as above); Boserup and Malthus are as stated [N]; Bray and Elvin [N]; Borsch is confirmed and sharper
   than §5.15 says (two owners, corvée, quarter of revenue) [R]; Wittfogel's critics are real and now have a
   statistical test (Bentzen et al. [S]); Stiglitz and Cheung [N] and Shaban [S] show both sides; Chayanov [S].

---

## Not verified (search budget)

Slicher van Bath's tables; Hutton's and Duffy's holy-day counts; Fogel's lecture (blocked); Beaumont on qanats;
Dodgen's tael figures; Habib's jagir transfers; Moosvi's yield chapter (paywalled); Dahl & Hjort's minimum herd;
Denevan and Treacy on terraces and raised fields; Conklin's Hanunoo labour; Will & Wong on granaries; spade against
plough days; ox prices (Farmer); mining labour and drainage; Masschaele's own article (read through `trade.md`);
Langdon's *Mills in the Medieval Economy* (abstract only). For §1.11–1.12: Will & Wong's open copy (not fetched);
Dyer on seed advanced to tenants; the *prêt de semence*; drage and maslin as insurance; Habib on village storage;
Campbell's *English Seigniorial Agriculture* on grass after 1348; the Mesta's numbers. For §1.14: Khazanov's *Nomads and the Outside World*;
Slicher van Bath's stocking tables; Campbell 2000's working-animal densities (from memory here); reindeer herd
rates; Newfield 2009 beyond its summary; Dahl & Hjort's own tables.

---

## Sources

Read [R]:
- Broadberry, S., Campbell, B. M. S., Klein, A., Overton, M. & van Leeuwen, B. (2010) *English Economic Growth,
  1270–1700*, CAGE WP 21/2010, Tables 1, 2, 4, 5, 6, 9, 19, and §II.
- Claridge, J., Delabastita, V. & Gibbs, S. (2025) LSE Economic History WP 375 (famuli days, ploughing rates).
- Clark, G. (2001) *Econ 110A*, ch. 12 lecture notes, UC Davis (threshing, days worked, labour and output).
- Ma, Y. & Peng, J. (2021) CEPR DP 16614 (abstract: involution and seasonality).
- Wang, Guo & Deng (2023) LSE Economic History WP 359 (Buck's survey).
- Li, B. & van Zanden, J. L. (2012 draft) on the Yangzi delta (Hua-Lou yields, work year, freight).
- Borsch, S. (2014) "Plague depopulation and irrigation decay in medieval Egypt", *The Medieval Globe* 1.
- Soens, T. "Dijkenbouwers of rustverstoorders?" (Dutch; read in part).
- Humphries, J. & Weisdorf, J. (2015) CAGE WP 215 (women's wages; read in part).
- Kumon, Y. (2020) *The Labor Intensive Path*, CIRJE F-1154.
- Slavin, P. (2020) "Mites and merchants: the crisis of English wool and textile trade revisited, c. 1275–1330",
  *Economic History Review* 73(4) (sheep and bovine mortality, the scab outbreaks).
- Bogart, D. (2013) *The Transport Revolution in Industrializing Britain: a survey*.
- Munro, J. H. (2013) lecture notes "Medieval woollens" (08clothm) and "Italy and Spain: late-medieval agriculture"
  (07ItalySpainLCagri), University of Toronto.
- FAO, pastoralism monograph y2647e (no figures).
- McCloskey, D. N. & Nash, J. (1984) "Corn at interest: the extent and cost of grain storage in medieval England",
  *American Economic Review* 74(1), 174–187 (§1.11).
- Ó Gráda, C. (2005) "Markets and famines in pre-industrial Europe", *Journal of Interdisciplinary History* 36(2),
  143–166 (§1.11).
- Ho, P.-T. (1955) "The introduction of American food plants into China", *American Anthropologist* 57: 191–201
  (abstract and summaries; §1.13).
- Newton, K., Côté, I. M., Pilling, G. M., Jennings, S. & Dulvy, N. K. (2007) "Current and future sustainability of
  island coral reef fisheries", *Current Biology* 17: 655–658 (abstract; §1.13).

Second hand for §1.14 [S]: Slavin, P. (2012) "The great bovine pestilence and its economic and environmental
consequences in England and Wales, 1318–50", *EcHR* 65(4) (abstract); Newfield, T. (2009) "A cattle panzootic in
early fourteenth-century Europe", *Agricultural History Review* 57 (summary); Fafchamps, M., Udry, C. & Czukas, K.
(1998) "Drought and saving in West Africa: are livestock a buffer stock?", *JDE* 55 (abstract); Dahl, G. & Hjort, A.
(1976) *Having Herds* (ODI and FAO summaries); Langdon, J. (1983) thesis, Birmingham (a review); Quimsachata
camelid station, Puno (2021, abstract); Mongolia's dzuds (Hokkaido University study, a snippet).

Second hand for §1.13 [S]: McCann, J. C. (2005) *Maize and Grace: Africa's Encounter with a New World Crop,
1500–2000* (reviews); Ho, P.-T. (1956) "Early-ripening rice in Chinese history", *EcHR* 9: 200–218 (abstract). From
memory, not verified here [N]: Crosby (1972); Watson (1983); Goody (1971); Carney (2001); Nunn & Qian (2011); Kelly
(1995).

Second hand for §1.11–1.12 [S]: Bekar, C. T. (2019) "The persistence of harvest shocks in medieval England", *JEH*
79(4) (abstract); Campbell, B. M. S. & Ó Gráda, C. (2011) *JEH* 71(4) 859–886 (abstract); Salter, G. (2023) "Risk
management in the 14th century", LSE Economic History blog; Will, P.-E. & Wong, R. B. with Lee, J. (1991; open ed.
2020) *Nourish the People* (contents and reviews, and `bureaucratic_empires.md` §5.1); Sabra, A. (2000) *Poverty and
Charity in Medieval Islam* and Levanoni (2005, *Mamluk Studies Review*); Shoshan, B. (1980) on Cairo's grain riots;
Briggs, C. on village credit (via `wealth_and_enterprise.md`); Wikipedia, "Great Famine of 1315–1317" and "Famine in
India"; Campbell, *English Seigniorial Agriculture* (excerpt).

Second hand [S]: Allen 2008 (JEH, nitrogen) and 2009 (EcHR, Yangzi); Huang (rejoinder in *Modern China*); Penny et
al. 2018 (*Science Advances*, Angkor); Bentzen, Kaarsen & Wingender 2017 (JEEA); Langdon 2004 (*Mills*); Jacobsen &
Adams 1958; Powell 1985; Alesina, Giuliano & Nunn 2013 (QJE); Slavin 2012 (EcHR); Newfield 2009; Shaban 1987 (JPE);
Stone 1997 (EcHR); Soens 2011; Bork et al. (EGU 2008; Bork & Bork 1987); Dotterweich & Dreibrodt 2011 (PAGES); Mertz
2002; Laos swidden labour study; Araus et al. 1999; Brandon 1972 via Campbell; Jarrett 2019; Gunderson 1977;
Hayami 2015; Saito 2010; Chayanov via Harrison 1975 and encyclopedias; Ain-i Akbari via Moreland and secondary
notes; Moosvi (abstract); Offner 1980; Basin of Mexico codex test (*American Antiquity*); Qing water financing
(*Social Science History*); Huaibei (*Modern Asian Studies*); Dodgen 1991/2001 (abstracts); qanat reports (UNEP);
Dahl & Hjort 1976 (cited).

Not read [N]: Slicher van Bath 1963; Campbell 2000 (*English Seigniorial Agriculture*); Boserup 1965, 1970; Malthus;
Bray 1986; Elvin 1973; Perkins 1969; Geertz 1963; Pomeranz 2000; Wittfogel 1957; Leach 1959; Hunt & Hunt 1976;
Lansing 1991; Butzer 1976; Habib 1963; Cheung 1969; Stiglitz 1974; Marshall; Fogel 1994; de Vries 2008; Voth 2001;
Allen & Weisdorf 2011; Kussmaul 1981; Will & Wong 1991; Denevan; Treacy; Langdon 1986; Farmer (prices).
