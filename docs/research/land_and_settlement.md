# Land and settlement, 1337–1737: numbers for tuning

Research notes for `docs/design/settlement.md`. "Read" means I read the figure in the cited page this session.
**[unverified]** marks a figure from memory or a second-hand summary that I could not check (the web-search budget ran
out after one search, so most book figures could not be re-checked). **[calc]** marks my own arithmetic. The climate
statistics come from the Met Office's Central England Temperature series (HadCET), downloaded this session.

## Parameters for the game

| parameter | suggested | plausible range | unit | source | conf. |
|---|---|---|---|---|---|
| arable per head, NW Europe c. 1300 | 1.0 | 0.8–1.2 | ha | England 4.3–5.1 M ha for 4.5–5.5 M people (Campbell; Broadberry et al.) [unverified] [calc] | medium |
| arable per head, England 1450 / 1600 / 1750 | 1.8 / 1.05 / 0.8 | ±25% | ha | same sources [unverified] [calc] | low |
| woodland, England c. 1350 | 7% | 6–10% | of land | Rackham (Domesday c. 15%) [unverified] | medium |
| forest c. 1300: France / Germany / Poland / Muscovite forest zone | 25 / 30 / 40 / 65% | ±10 points | of land | Williams 2003; KK10 [unverified] | low |
| forest regrowth, central Europe 1350–1450 | +5 points | +2 to +8 | of land | KK10, pollen [unverified] | low |
| world cropland / pasture, 1700 | 293 / 145 | 220–367 / 79–175 | Mha | HYDE 3.2. Read | medium |
| settlements deserted after 1350, Germany | 23% | 20–26% | of c. 170,000 | Abel [unverified]; "at least 40,000" (de.wikipedia). Read | medium |
| regional quotients, Germany | uplands 40–70%; marsh, Alpine foreland < 10% | | | Pohlendt 1950 [unverified] | low |
| deserted villages, England | 2,263 listed; > 3,000 estimated | 2,000–3,500 | sites | Beresford & Hurst [unverified]; Wikipedia. Read | medium |
| farms deserted: Norway / Sweden / Denmark | 60 / 25 / 15% | 40–80 / 15–40 / 10–20% | | Sandnes & Salvesen [unverified]; Norway's people −60% (read) | medium |
| reversion: tilled → grass; ungrazed grass → scrub; scrub → closed wood | 1–3; 10–20; 40–80 | | years | succession ecology; Rackham [unverified] | medium |
| labour to bring back a hectare: ley; scrub; wood; gravity drainage; pumped lake | 5–10; 20–50; 75–150; 100–250; 200–600 | ×0.5–2 | days | §2 [unverified] [calc] | low |
| settlers' free years (east) | 5 field, 10–16 forest | 1–20 | years | Bartlett; Higounet [unverified] | medium |
| locator's reward | 1 hide in 6–10, ⅓ of court fines, mill or inn | | | same [unverified] | medium |
| village foundations, a large colonised region at peak | 90 | 50–120 | per decade | Prussia, Silesia [unverified] [calc] | low |
| reclamation, Holland 1590–1640 | 1,500 | 1,000–2,000 | ha/yr | de Vries & van der Woude [unverified] | medium |
| Mesta transhumant flock | 2.5 M (16th c.); 1.6 M (1603–33); ×2 by 1780 | 1.7–3.5 M | sheep | García Sanz via Wikipedia. Read | medium |
| English exports: wool; cloth | 30–40k sacks c. 1300, < 10k by 1450; 120k+ cloths by 1540s | | per year | Carus-Wilson & Coleman [unverified] | medium |
| labour per ha, pasture against arable | 0.2 | 0.1–0.3 | ratio | [calc] [unverified] | low |
| Thirty Years' War, Germany | −15–20% overall; −50–70% worst; refill 50–70 yr | | | Wilson [unverified]; ">50%" read | medium |
| parish turnover | 50–60% in 10–12 years | | people | Laslett [unverified] | medium |
| distance of most moves | < 20–30 | 10–40 | km | Clark; Souden; Moch [unverified] | medium |
| urban natural deficit | −0.5%/yr (10–50k); −1% (> 100k) | −0.2 to −1.5% | | de Vries; Wrigley [unverified] | medium |
| London's net inflow, 1650–1750 | 8,000 | 6–10,000 | per year | Wrigley 1967 [unverified] | medium |
| urban share (towns ≥ 10k), Europe | 5.6% 1500; 7.6% 1600; 9.2% 1700; 9.5% 1750 | | | de Vries 1984 [unverified] | high |
| CET annual mean: SD; lag-1; SD of decade means; SD of 30-yr means | 0.64; 0.22; 0.32; 0.18 | 1660–1779: 0.65; 0.39; 0.43; 0.26 | °C | HadCET 1660–1899 [calc] | high |
| CET summer: same four | 0.80; 0.10; 0.31; 0.18 | | °C | HadCET [calc] | high |
| generator, annual mean | white 0.55 + AR(1) ρ 0.75 σ 0.30 + AR(1) ρ 0.98 σ 0.15 + volcanic | | °C | fitted [calc] | medium |
| volcanic shocks | 3 per century, 0.3–1.0 °C, decaying 1, 0.5, 0.2 | 2–4 | | fit; Luterbacher 2016: mean 0.5 °C summer cooling, years 1–2 (read) | medium |
| coldest decade in a run | −0.8 | −0.6 to −1.0 | °C vs mean | generator [calc]; CET 1690s −0.95 [calc] | medium |
| cultivation limit per °C | 150 | 120–200 | m | lapse 6.5 °C/km [calc] | high |
| growing season per °C | 23 oceanic; 10–12 continental | | days | [calc] | medium |
| warmth sum (> 5 °C) lost per °C at the margin | 15% | 13–19% | | [calc]; Parry [unverified] | medium |
| central European winters vs 1961–90, 16th/17th/18th c. | −0.9 / −1.2 / −0.9 | ±0.7 | °C | Pfister & Wanner via Wikipedia. Read | medium |
| wheat yield, England | 10–12 bu/acre c. 1300; 16–20 c. 1700 | | | Allen; Overton [unverified] | medium |
| food per ha against wheat with fallow | maize ×2; potato ×3–4 | ×1.5–2.5; ×2–5 | | [calc] [unverified] | low |
| fuel wood per head (north); coppice yield | 1–2 t; 2–4 t/ha/yr | | dry | Warde; Rackham [unverified] | low |

## 1. Land use and wood

England c. 1300 ploughed 10.5–12.5 million acres (4.3–5.1 M ha) for 4.5–5.5 million people **[unverified]**. Wheat at
10–12 bushels an acre with a third fallow feeds 1.2–1.6 people per arable hectare before ale and fodder, so 1 ha a head
is a full countryside **[calc]**. By 1450 arable had fallen a fifth to a quarter while people halved; by 1600 it was
back near its old extent; by 1750 better yields fed a head on 0.8 ha **[unverified]**. Woods covered about 7% of England
but perhaps 25% of France, 30% of Germany, 40% of Poland and two-thirds of the Muscovite forest zone **[unverified]**.
KK10 (Kaplan et al. 2009) allocates forest by population and land quality, so its regrowth after 1350 and renewed
clearance after 1500 are partly built in; pollen agrees in direction. HYDE 3.2 (read): 293 Mha of cropland and 145 Mha
of pasture in the world of 1700.

Wood shortage came locally and at known dates: Venice reserved the Montello oaks for the Arsenal in 1471; English
firewood and charcoal rose faster than other prices c. 1540–1640 and London turned to sea-coal (Nef's "timber crisis";
Hammersley showed ironmasters kept their coppices) **[unverified]**; Colbert's forest ordinance (1669) answered a naval
timber shortage; Holland burned peat and imported Baltic and Norwegian timber. A charcoal furnace and forge needed
thousands of acres of coppice, so iron went to the woods (Sweden, the Urals) **[unverified]**.

## 2. Expansion

**East.** German-law settlement founded perhaps 1,200–1,500 villages in Silesia (1200–1350) and about 1,400 villages and
93 towns in Teutonic Prussia (1280–1410) **[unverified]**: 80–110 villages a decade at the peak **[calc]**. A locator
laid out the village in hides (c. 17–24 ha) and took one hide in six to ten free, the hereditary mayoralty with a third
of the court fines, and often the mill or inn. Settlers held by hereditary tenure at fixed rents, with one to five free
years on old fields and ten to sixteen on forest **[unverified; Bartlett, Higounet]**. Wikipedia (read): settlers were
chosen for "manpower and agricultural and technical know-how", were partly exempt from tax at first, settlement
slowed after 1300, and "in the 14th century only a few new settlements" were founded. Iberian crowns resettled by charter (cartas pueblas);
after 1570 about 12,500 northern families were planted in some 260 emptied villages of Granada **[unverified]**.

**Drainage.** Holland's peat was colonised 1000–1300 on fixed strips in free tenure; drained peat shrank and sank, so
bread grain gave way to cattle after c. 1350–1450, and peat digging opened lakes **[unverified; TeBrake, van Bavel,
Hoppenbrouwers]**. The lake drainages followed dear grain and cheap Amsterdam capital: Beemster 1608–12, Purmer 1622,
Wijdewormer 1626, Heerhugowaard 1631, Schermer 1635 (read). Beemster, about 7,100 ha pumped by 40–50 windmills, cost
about 1.5 million guilders: c. 200 guilders, or 200–250 labourer-days, a hectare **[unverified] [calc]**. Reclamation ran
at 1,000–2,000 ha a year in 1590–1640 and fell to a few hundred after 1665, when grain fell **[unverified; de Vries &
van der Woude]**: investment followed returns. The Fens' Great Level (1,300 km², read) was drained by royal contractors
in the 1630s and by Vermuyden in the 1650s for "Adventurers" who took about 95,000 acres **[unverified]**; fenmen
sabotaged the works, the peat shrank, and "by the end of the 17th century, the land was under water once again"
(read). Venice organised landowners' drainage consortia from 1556; Ferrara's great drainage of 1564–80 was partly undone
by subsidence and the Po's diversion **[unverified]**.

**Re-expansion.** Norway's people tripled in 150 years from the 1500s and the deserted farms were re-occupied (read).
After 1699 Hungary drew about 150,000 German settlers (1686–1829, over 100,000 in 1740–90), recruited by crown and by
nobles whose lands war had emptied, given boats and freedom of language and religion; settlements burned in 1737–39 were
re-founded (read): 10,000–30,000 a decade **[calc]**. Muscovy's Belgorod line (1635–53) opened the black-earth steppe to
servicemen-farmers, fugitive serfs and Cossacks; Polish magnates in Ukraine offered settlements 15–30 years free of dues
**[unverified]**. Prussia resettled its plague-emptied east after 1711, with about 15,000 Salzburg Protestants in 1732
**[unverified]**.

## 3. Contraction

**Germany.** Abel counted about 40,000 deserted among some 170,000 settlements **[unverified]**; Born (Erdkunde) notes
the quotient counts temporary desertions too (snippet read). Quotients exceed 40% in Hesse, Thuringia, the Lower Saxon
uplands, the Altmark and the Uckermark, locally 60–70%, and stay under 10% in the north-western marshes and the Alpine
foreland **[unverified; Pohlendt]**. Fields were abandoned more widely than villages, and many lie under forest (Solling,
Spessart); abandoned arable became "extensive pasture or litter meadow" or wood (de.wikipedia, read).

**England.** Beresford and Hurst listed 2,263 sites **[unverified]**; Wikipedia (read) gives "more than 3,000", mostly
deserted in the 15th century, "hundreds" by enclosure for sheep. The first plague emptied few: heirs and the landless
took vacant holdings within a year or two (Razi); desertion built up with recurrences and lords' conversion of untenanted
land, peaking 1450–1520 in the Midlands **[unverified; Dyer]**. Wool exports fell from 30–40,000 sacks a year to under
10,000 as cloth exports passed 100,000 cloths **[unverified]**. Tillage acts (1489, 1515; a 2,400-sheep cap in 1533)
tried to stop conversion (read). Wordie: 45% of England enclosed by 1500, 71% by 1700 **[unverified]**.

**North.** Norway lost about 60% of its people (read) and perhaps 60% of its farms, most inland and upland
**[unverified]**. Iceland's grain growing ended; Greenland's Western Settlement was empty by c. 1350 and the last record
of the Eastern is a 1408 wedding (read).

**Sheep.** The Mesta's flocks averaged 2.5 million in the 16th century, fell to 1.6 million in 1603–33 and roughly
doubled 1708–80 (read). Naples ran the same transhumance through the Dogana of Foggia from 1447 **[unverified]**.

**War.** The Thirty Years' War cost Germany 15–20% **[unverified]**, "more than 50%" in parts (read); numbers returned
c. 1700–1720. Eastern Normandy and the Île-de-France lost half or more in the Hundred Years' War and refilled c. 1450–1520
as lords re-let land cheaply to incomers **[unverified; Bois, Fourquin]**. In Anatolia the Celali years (1595–1610)
halved Amasya and Kayseri and cut Harput's taxpayers by 90% (read); White ties the "Great Flight" to the 1590s drought
and hard winters, after which nomads grazed abandoned fields **[unverified]**. Valencia lost 116,000 Moriscos, a third
of its people; lords who raised rents on those left deterred new tenants (read).

**Irrigation.** In Egypt "the irrigation system was not maintained and collapsed"; Asyut's taxpayers fell from 6,000
to 116 (read). Borsch puts the cadastral value at 9.4 million dinars in 1315 and 1.8 million in 1517 **[unverified]**.
Christensen traces Iraq's and western Iran's decline over centuries (salt, river shifts, unmaintained canals) before
the Mongols **[unverified]**. Irrigated land falls in steps and returns only with whoever organises the canals.

## 4. Migration

People moved often but not far: half or more of Cogenhoe's and Clayworth's inhabitants were gone a decade later, by
death and departure; most moves were under 20–30 km; farm servants changed masters yearly within a few parishes
**[unverified; Laslett, Clark, Kussmaul, Moch]**. Across provinces 40–60 km wide that means a few tenths of a percent
to 1% a year in normal times **[calc]**.

Towns were sinks: London needed about 8,000 net immigrants a year to grow from 400,000 to 575,000 in 1650–1700, 2% of
its people a year, while deaths exceeded births **[unverified; Wrigley]**. Europe's urban share (towns over 10,000) rose
only from 5.6% (1500) to 9.5% (1750) **[unverified; de Vries]**.

Refugees went further and took skills and faith: 100,000–150,000 southern Netherlanders north after 1585 (Antwerp
halved; Leiden's new draperies) **[unverified; Briels]**; 270,000–300,000 Moriscos to the Maghreb (read); 150,000–200,000
Huguenots after 1685, 40% of northern and 25% of southern Protestants, craftsmen and merchants "a large group" (read),
to the Dutch Republic, England, Brandenburg and Switzerland; 40,000–100,000+ Jews from Spain in 1492, many to the
Ottoman Empire **[unverified]**. Seasonal migrants to Holland numbered about 30,000 a year c. 1800 **[unverified;
Lucassen]**. Refill after losing a third to a half: one to three years for England's holdings after 1349, 50–70 years
after war in France and Germany, most of a century in Valencia and Hungary.

## 5. Climate

**Phases** (read on Wikipedia): cold summers and growing ice from 1275–1300; cold 1355–70, glacier advances to the
1380s; seven cold summers in the 1450s; the Grindelwald advance 1560–1630; the coldest years from c. 1650 and a further
summer fall of 0.6 °C after 1675. Luterbacher et al. (read) find Europe's coldest decades in the 16th and 17th centuries,
the 1450s cold in the north-east and the 1690s in the centre and south. Solar minima (Wolf, Spörer, Maunder) are weak
forcings; volcanoes stronger: Kuwae, now dated 1458, Huaynaputina 1600, Parker 1641, Laki 1783 **[unverified; Sigl et
al. 2015]**.

**Variance.** HadCET annual means, 1660–1899: SD 0.64 °C, lag-1 0.22, SD of decade means 0.32 (white noise: 0.20),
of 30-year means 0.18 (white: 0.12); 1660–1779 is redder (0.65, 0.39, 0.43, 0.26). Winters: SD 1.36, lag-1 −0.03;
summers 0.80, 0.10. The 1690s averaged 8.13 °C against 9.08 **[calc]**. White noise (0.55) plus a decadal AR(1) (ρ 0.75,
σ 0.30), a slow AR(1) (ρ 0.98, σ 0.15) and volcanic pulses (3 a century, 0.3–1.0 °C over three years) gives 0.65, 0.20,
0.30, 0.20 in 300 simulated 240-year windows; summers fit with white 0.70 and decadal σ 0.25 at ρ 0.7. In 400-year runs
the coldest decade is a median 0.78 °C below the mean (10–90%: 0.62–0.99) **[calc]**. Rain has little year-to-year
memory but droughts cluster (eastern Mediterranean 1591–96; Old World Drought Atlas) **[unverified]**. Geography's
temperatures are modern; the period was perhaps 0.5 °C colder in annual mean (Pfister: winters −0.9 to −1.2, summers
−0.2 against 1961–90; read).

**Effects.** 1 °C lowers a given warmth by 150 m **[calc]**; in an oceanic year (mean 9 °C, range 13 °C) it shortens the
season above 5 °C by 23 days, in a continental one by 10–12, and at the cold margin it removes 13–19% of the warmth sum
**[calc]**. Parry found medieval fields above about 300 m in the Lammermuirs abandoned in the 17th century
**[unverified]**. Glacier equilibrium lines stood about 100 m lower (read). Northern vineyards retreated; the 1709 frost
killed Provence's olives **[unverified]**. The Baltic froze (1303, 1306–7; the Great Belt crossed in 1658) and the Thames
held frost fairs from 1608 (read). Famine clustered in cold decades: France 1693–94, Norway 1695–96, Sweden 1696–97
(about 10% each), Finland a quarter to a third (read). With the harvest system's σ of 0.26 in cold provinces, a decade
14% below normal yields raises the chance of a harvest a third short from about 10% to 23% a year **[calc]**.

## 6. Soil, husbandry and new crops

Exhaustion is disputed: Campbell found no general decline on Norfolk demesnes, but nitrogen ran down where stock was
scarce **[unverified]**. Grass rebuilt nitrogen, which convertible husbandry exploited from the 16th century; Allen
(2008) credits legumes and leys for most of England's rise from 10–12 to 16–20 bushels an acre by 1700, before turnips
and clover, which spread from Flanders after 1650 **[unverified; Overton]**. Enclosed land yielded about 20% more wheat
in 1801 (read). Slicher van Bath's yield ratios: north-west Europe 7–10, Mediterranean 6–7, Germany and Scandinavia
4–5, the east 4 **[unverified]**. Rice spread in Lombardy from the 1470s; maize in Galicia, northern Portugal and the
Veneto 1600–1650 and south-western France from the 1620s; the potato fed Ireland by 1700 **[unverified]**. Maize needs
no fallow and gives twice the calories of a wheat-fallow hectare, potatoes three to four times **[calc]**.

## 7. Notes for the model

1. Land use moves over decades: a few percent of arable converted a year, reversion over 10–80 years, refill 30–100.
2. The margin goes first (the last-cleared, highest, poorest land), and survivors gather on the best holdings, so
   villages are deserted faster than arable is lost.
3. Peasants clear with labour, lords convert vacant holdings, investors drain when grain is dear, crowns colonise with
   money and terms.
4. Works need labour and order every year, and fail slowly or all at once without them.
5. Climate: measured variance at three scales plus random volcanic shocks, with no dates.

## Sources

- HadCET seasonal means: https://www.metoffice.gov.uk/hadobs/hadcet/data/meantemp_seasonal_totals.txt (computed)
- Luterbacher et al. (2016), ERL 11: https://iopscience.iop.org/article/10.1088/1748-9326/11/2/024001 (read)
- Klein Goldewijk et al. (2017), HYDE 3.2: https://essd.copernicus.org/articles/9/927/2017/ (read)
- Wikipedia (read): https://en.wikipedia.org/wiki/Little_Ice_Age, https://en.wikipedia.org/wiki/Mesta,
  https://en.wikipedia.org/wiki/Deserted_medieval_village, https://en.wikipedia.org/wiki/Ostsiedlung,
  https://en.wikipedia.org/wiki/Celali_rebellions, https://en.wikipedia.org/wiki/Expulsion_of_the_Moriscos,
  https://en.wikipedia.org/wiki/Danube_Swabians, https://en.wikipedia.org/wiki/The_Fens,
  https://en.wikipedia.org/wiki/Huguenots, https://en.wikipedia.org/wiki/Enclosure,
  https://en.wikipedia.org/wiki/Black_Death_in_the_Middle_East, https://en.wikipedia.org/wiki/Thirty_Years%27_War,
  https://de.wikipedia.org/wiki/Spätmittelalterliche_Wüstungsperiode, https://no.wikipedia.org/wiki/Ødegård,
  https://nl.wikipedia.org/wiki/Droogmakerij
- Born, "Wüstungsschema und Wüstungsquotient": https://www.erdkunde.uni-bonn.de/article/view/1670 (snippet)
- Cited from memory, not fetched: Abel 1955, 1980; Pohlendt 1950; Beresford & Hurst 1971; Dyer; Campbell 2000, 2016;
  Broadberry et al. 2015; Bartlett 1993; Higounet 1986; Williams 2003; Kaplan et al. 2009 (QSR 28); Rackham; de Vries &
  van der Woude 1997; de Vries 1984; TeBrake 1985; van Bavel 2010; Klein 1920; García Sanz 1978; Carus-Wilson & Coleman
  1963; Wordie 1983; Allen 2008 (JEH 68); Overton 1996; Slicher van Bath 1963; Le Roy Ladurie; Pfister & Wanner 2021;
  Sigl et al. 2015 (Nature 523); Büntgen et al. 2011; PAGES 2k 2013; Cook et al. 2015; Parry 1978; White 2011; Borsch
  2005; Christensen 1993; Moon 2013; Sunderland 2004; McNeill 1964; Moch 2003; Lucassen 1987; Clark & Souden 1987;
  Wrigley 1967; Laslett 1977; Kussmaul 1981; Razi 1980; Bairoch 1988.
