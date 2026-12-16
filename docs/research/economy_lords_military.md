# Economy, lords and military: sourced numbers for tuning (c. 1300–1450)

Scope: values for ECONOMY, LORDS (grip, obligation, compliance) and MILITARY. England is by far the best documented
realm, so it is the reference, and other realms are given relative to it. "Verified" means I read the figure in
the cited source. "Memory" means I could not check it; treat it as provisional. Money: pounds sterling
(£1 = 20s = 240d); "pounds of 1340" works for England. A daily rate in pence ÷ 8 = £ per 30-day month.

## Parameters for the game

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| output_per_head_pre_plague | 1.0 (0.083/month) | 0.8–1.2 | £/person/yr | England 1300: GDP £4.7m, pop. 4.73m (Broadberry 2010, T16, T18) | high |
| output_per_head_post_plague | 1.6 | 1.4–1.8 | £/person/yr, nominal | 1381: GDP £4.1m, pop. 2.5m (same) | medium |
| real_output_per_head_gain_1348_1400 | +50% | +40–60% | | Broadberry WP T24, $803→$1,303 (1990$); later revised down (memory) | medium |
| output_per_head_italy_vs_england | 2.0× | 1.6–2.2× | ratio, c.1300 | Malanima via Broadberry WP T24 ($1,644 vs $739) | medium |
| output_per_head_france_vs_england | 1.1× | 0.9–1.2× | ratio | Ridolfi: ~$900 c.1314 (search summary only) | low |
| households: peasant / landowner / non-agrarian | 0.81 / 0.02 / 0.17 | | share | Campbell 2008, T17 (England and Wales 1290) | medium |
| urban_share | 0.15 England; 0.07 Scotland, Ireland | 0.09–0.15 | share of pop. | Campbell 2008, T16 | medium |
| sector_output_1381 | agri 0.455, ind. 0.288, serv. 0.257 | | share of GDP | Broadberry et al. 2015, p. 344 | high |
| landowner_income_share | 0.16 | 0.12–0.20 | share of GDP | Campbell 2008, T17 | medium |
| rent_share (rents, dues, demesne profit) | 0.16 | 0.12–0.25 | share of local output | derived from the row above | low |
| tithe_share | 0.08 | 0.06–0.10 | share of farm output | nominal 1/10; under-assessed (Campbell T2) | medium |
| crown_tax_share_peace | 0.02 | 0.01–0.025 | share of GDP | derived (§2) | medium |
| crown_tax_share_war | 0.04 | 0.03–0.05; 0.06 with loans | share of GDP | derived (§2) | medium |
| lay_subsidy_grant | 38,000 | 32,000–37,500 net | £ per fifteenth and tenth | quota fixed 1334 (Ormrod 2011, App. 1) | high |
| customs_england_1351_76 | 70,000 | 40,000–113,000 | £/yr | Ormrod 2011, App. 4 | high |
| tax_yield_vs_assessment | 0.90 | 0.65–0.98 | ratio | §5 | medium |
| ottoman_dirlik_share_revenue | 0.50 | 0.37–0.50 | share of revenue | Barkan 1527–28 via Tekgül 2016 | high |
| field_army_peak_share_pop | 0.007 | 0.005–0.010 | share of pop. | Calais 1347 32,000/4.8m; 1415 11,500/2.1m | medium |
| field_army_normal_share_pop | 0.002 | 0.001–0.003 | share of pop. | 4,000–10,000 per expedition | medium |
| pay_earl / banneret / knight | 80 / 48 / 24 | | d/day (£10 / 6 / 3 per month) | Prestwich 1983; earl from a secondary source | high (earl medium) |
| pay_man_at_arms | 12 | | d/day (£1.5/month) | Prestwich 1983 | high |
| pay_mounted_archer, hobelar | 6 | | d/day (£0.75/month) | Prestwich 1983 | high |
| pay_foot_archer | 3 | 2–3 | d/day (£0.375/month) | Prestwich 1983 | high |
| pay_arrayed_or_welsh_foot | 2 | | d/day (£0.25/month) | memory | medium |
| regard_bonus_men_at_arms | +50% | | of wage, from 1345 | Ayton 1998 (date); rate from memory | low |
| regiment_cost_indentured | 1,100 | 1,000–1,250 | £/month per 1,000 men | derived: 1/3 men-at-arms, 2/3 mounted archers | medium |
| regiment_cost_arrayed_foot | 300 | 250–400 | £/month per 1,000 men | derived | medium |
| feudal_service_days | 40 | | days/yr | custom; the 1341 plan was costed in 40-day blocks | high |
| expedition_length_days | 90 | 40–120; sieges to 330 | days | §3 | medium |
| contract_length_days | 150 | 120–180 (to 365) | days | Florence 4–6 months; 1415 up to 12 | high |
| retinue_earl / duke | 300 / 1,000 | 100–400 / 600–1,000 | men | Prestwich 1983; Clarence 1415 | high |
| household_share_men_at_arms | 0.5 (≈850 men) | 0.4–0.6 | share of an English army | Ayton 1998; Prestwich 1983 | high |
| free_company_size | 1,500 | 300–5,000 | men | memory (Fowler) | low |
| ordonnance_army_1445 | 9,000 | | men (1,500 lances × 6) | Musée de l'Armée | high |
| janissaries | <1,000 (1400); 7,841 (1484) | | men | Wikipedia (Nicolle; Ágoston 2014) | medium |
| timariot_sipahis_1527 | 37,521 (70–80k with retainers) | | men | Barkan via Tekgül 2016 | high |
| siege_attrition | 0.15 | 0.10–0.50 | share lost per month in a bad siege | Calais, Harfleur | low |
| noble_line_extinction | 0.011 | 0.010–0.012 | per house per year (≈25% per 25 yrs) | McFarlane (secondary) | medium |
| army_march_speed | 19 | 16–24 on marching days | km per calendar day | 1355 chevauchée | medium |
| messenger_speed | 35 | 32–40; relays 160 | km/day | Hu 2017 | medium |
| cart_speed | 20 | 15–30 | km/day | memory | low |
| castle_cost_major | 15,000 | 8,000–25,000 | £ (with town walls) | Edward I's Welsh castles (Taylor) | high |
| castle_build_years | 5 | 4–7 (core) | years | Conwy 1283–87 | high |
| castle_peak_workforce | 2,600 | | men (£270/week) | Beaumaris 1295 | high |
| parish_church_cost | 107 (160 marks) | | £, 3–4 years | Catterick 1412 | medium |
| mill_cost | 15 | 10–40 | £ | memory (Holt, Langdon) | low |

## 1. Output and its division

**GDP.** Broadberry, Campbell, Klein, Overton and van Leeuwen, *English Economic Growth, 1270–1700* (CAGE WP 21,
2010, https://warwick.ac.uk/fac/soc/economics/research/centres/cage/manage/publications/21.2010_broadberry_complete.pdf):
- Table 18, nominal GDP: £4.7m (1300), £4.1m (1381), £3.4m (1500).
- Table 16, population: 4.75m (1290), 4.81m (1348), 2.60m (1351), 2.50m (1377), 2.08m (1400), 1.90m (1450).
- Table 17: real GDP per head grew 0.73% a year from the 1340s to the 1400s.

Their 2010 draft (https://gcoe.ier.hit-u.ac.jp/english/events/PDF/BritishGDPLongRun.pdf, Table 24) gives England
$739 (1300), $803 (1348) and $1,303 (1400) in 1990 dollars, and Italy $1,644 (1300). From memory, the 2015 book
revised England to about $755, $777 and $1,090. Campbell (below) prefers 4.3m people and £3.6m GDP for England and
Wales in 1290.

**Society.** Campbell, "Benchmarking medieval economic development", *EcHR* 61 (2008)
(https://pureadmin.qub.ac.uk/ws/files/1641214/Benchmarking_paper.pdf), Table 17, for about 982,000 households:
- Landowners (lords, gentry, beneficed clergy): 2% of households, £26 each, 16% of GDP.
- Substantial tenants and yardlanders: 16%, £5–10 each.
- Smallholders: 25%, £3 each.
- Cottagers, labourers and the poor: 39%, £2 each.
- Townspeople, craftsmen and minor clergy: 14%; miners, soldiers, sailors and fishermen: 3%.

Table 16: 15% of England lived in towns (9% in towns of 2,000+), with 5.3 regular clergy per 1,000 people.
Broadberry et al. (2015, p. 344, via Broadberry 2024, Table 7,
https://ora.ox.ac.uk/objects/uuid:7492273c-857d-45b4-9702-3716fca15418/files/rj9602229v): output in 1381 was 45.5%
agriculture, 28.8% industry and 25.7% services, and 40% of the labour force already worked outside agriculture.

**The take.** Tithe was nominally a tenth of crops and young stock. The 1291 *Taxatio* valued England's
spiritualities at only £128,372, and receipts ran about a third below assessments (Campbell, Table 2 and its
notes). Landowners' 16% of GDP is the best aggregate for the seigneurial take. The common claim that rent, tithe
and tax took a third to a half of a villein's crop (Postan, Dyer) is from memory.

## 2. Crown finance

**England.** Ormrod, *Edward III* (Yale 2011), Appendices 1 and 4 (I read an unofficial online copy of the
appendices):
- **Lay subsidy:** a fifteenth and tenth was frozen at about £38,000 assessed from 1334, and netted £32,000–37,500
  per grant.
- **Other levies:** wool taxes raised £73,000 (1338) and £131,200 (1341). The ninth of 1340 was expected to raise
  £100,000 and raised £65,000.
- **Customs:** £8,000–31,000 a year in 1326–36, then £40,000–113,000 a year in 1351–76 (mean £71,000), once the wool
  subsidy became near-permanent.

The 1290 fifteenth, the largest medieval lay tax, raised £116,347 in England (Campbell 2008, note 4). Brayson
(Leeds thesis 2014, https://etheses.whiterose.ac.uk/id/eprint/4989/) adds £10,000–15,000 a year from tonnage and
poundage after the 1370s, and puts "ordinary" charges at about £50,000 a year in the 1420s.

My shares of GDP, assuming ordinary revenue from domain and justice of £20,000–30,000 (an estimate):
- Peace before 1337: about 1–1.5%.
- Peace in the 1360s (customs £67,000 plus ordinary revenue): 2–2.5% of a GDP of about £4.2m.
- War, 1337–41: lay and wool taxes averaged £74,000 a year; with customs, clerical tenths and ordinary revenue the
  total was about £180,000–200,000, or 4% of GDP. Loans from the Bardi and Peruzzi, later defaulted on, pushed
  spending to about 5–6%.

The plan's "2–3% in peace, 4–6% in war" is at the top of the range for the 1300s. Lay subsidies needed
Parliament's consent; customs became de facto permanent in the 1360s. The assessment frozen in 1334 ignored the
Black Death: only assessed wealth could be taxed. A planned 40-day army of 1341 (about 13,000 soldiers and 12,000
sailors) was costed at about £25,000 (Prestwich 1983).

**France.** Henneman, *Royal Taxation in Fourteenth-Century France, 1322–1356* (1971), pp. 1–21
(https://api.pageplace.de/preview/DT0400.9781400869435_A26060899/preview-9781400869435_A26060899.pdf):
- Before 1356, taxes were temporary war expedients, domain revenue was "inadequate", and loans were often
  disguised taxes.
- A year's war subsidy was about 300,000 l.t.: the mercenaries for one minor siege in 1339 cost 30,000 l.t.,
  "about 10%" of it.
- In 1328 royal fiscal officers could not act in the apanages (Alençon, Artois, Bourbon, Évreux) or the great fiefs
  (Blois, Brittany, Burgundy, Flanders-Nevers, Guyenne).
- About three dozen bailliages and sénéchaussées ran the rest.

Taxes became regular after John II's capture. His ransom was 3,000,000 écus. The aides of 1360 (12d per livre on
sales, about 5%), the gabelle and the fouage of 1363 are from memory. Radding, *Traditio* 32 (1976), puts Charles V's
revenue at about 1,650,000 l.t., with Normandy giving 400,000–450,000
(https://cambridge.org/core/journals/traditio/article/royal-tax-revenues-in-later-fourteenth-century-france/65A07DE3C2BE49D97C1230A1BCEC2CA6).
I found no French GDP in money, so I give no share.

**Ottomans.** Barkan's budget of 1527–28, via Tekgül, *JESHO* 59 (2016)
(https://repository.bilkent.edu.tr/server/api/core/bitstreams/58bacaa3-e976-4f53-9580-c4dd57af30e0/content):
49.8% of tax revenue came from lands assigned to dirlik holders (timars, zeamets, officials' hasses), 39.9% from
crown lands, and 10.3% from pious foundations. Including Egypt, the crown's share was 51% and the dirlik share 37%.
A sipahi's timar could pass to his son only under conditions.

**Poland.** The Privilege of Koszyce (1374) exempted nobles from all taxes except 2 grosze per łan, and from
castle-building (https://en.wikipedia.org/wiki/Privilege_of_Koszyce). Popular sources credit the salt mines with
up to a third of royal revenue (low confidence).

## 3. Military

**Pay.** Prestwich, "English armies in the early stages of the Hundred Years War: a scheme in 1341", *BIHR* 56
(1983) (https://deremilitari.org/wp-content/uploads/2014/08/prestwich1.pdf), gives a banneret 4s, a knight 2s, a
man-at-arms 1s, an armed man 6d and an archer 3d a day; "six pence a day was the normal wage of a mounted archer or
hobelar". Pay for men-at-arms was doubled in 1338–40, and a "regard" bonus was added from 1345 (Ayton). For
comparison, a labourer earned 1.5–2d a day before the plague and 3–4d after (memory), and a royal messenger 3–4½d
(Hu 2017). In France, Philip VI's scale was banneret 20 sous tournois, knight bachelor 10, mounted squire 6 and
foot sergeant 1. The higher *grands gages* (30 / 15 / 7½ / 2) were often paid (Henneman, p. 20).

**Size and composition.** The Calais siege army grew from about 10,000 at the 1346 landing to a peak of about
32,000 in 1347 (Ormrod 1990; Sumption). It shrank to perhaps 5,000 over the winter through dysentery and desertion
(https://en.wikipedia.org/wiki/Siege_of_Calais_(1346%E2%80%931347)). Ayton, "Edward III and the English
aristocracy" (1998, https://deremilitari.org/?p=1349):
- About 1,400 men-at-arms and 2,500 archers went to the Low Countries in 1338.
- In 1338 about 60% of the men-at-arms were in the king's household division and 25% in earls' retinues; in
  Brittany in 1342–43 the shares were about 40% and 45%.

The household gave 895 men-at-arms in the 1341 plan, against about 800 in 1298 and 850 in 1300. Earls' retinues
in 1341 had 50–200 men-at-arms, plus similar numbers of armed men and archers. In 1415 Clarence brought 980 men and
Arundel about 400, and at least 2,300 men-at-arms and 9,000 archers landed in all (Curry, via
https://en.wikipedia.org/wiki/Siege_of_Harfleur). France in 1445 had 15 companies of 100 lances of 6 men (4 of
them combatants), about 9,000 men paid in peace and war out of a permanent taille
(https://www.musee-armee.fr/ExpoChevaliersBombardes/time-of-refom.html). Their pay is not verified. Ottoman
figures for 1527 are in the table; Janissary numbers come from https://en.wikipedia.org/wiki/Janissary.

**Service.** Customary unpaid service was 40 days. The last feudal summons actually used was in 1327; Richard II's
of 1385, sent to 56 tenants-in-chief, caused uproar and was replaced by paid contracts. That army of about 14,000
spent under two weeks in Scotland (https://en.wikipedia.org/wiki/English_invasion_of_Scotland_(1385)).

**Italy.** Caferro, *Millars* 43 (2017)
(https://www.e-revistes.uji.es/index.php/millars/article/download/3265/2689/12596):
- Florence's code of 1337 allowed contracts of 4–6 months, paid at the start of each month.
- Captains were rehired for 10–20 years on these short contracts: 55–73% of the captains of 1351–76 had served
  Florence before.
- The three-man lance arrived with English captains in 1369.

Companies without an employer extorted money: Siena suffered 37 raids between 1342 and 1399, and in 1375 paid
Hawkwood 30,500 florins to leave, nearly twice that with gifts
(https://www.medievalists.net/2022/04/the-costs-of-war-siena-and-john-hawkwood/). The size and pay of the free
companies after 1360 are from memory (Fowler).

**Losses.** At Harfleur in 1415, 1,330 men were invalided home and 1,200 were left as a garrison. Recorded deaths
(36) are disputed against contemporary claims of thousands, so fewer than 9,000 of about 11,500 reached Agincourt.
Disease, desertion and garrisons took far more men than battle, and winners lost few men in battle.

## 4. Lords' behaviour

- **Refusal (1297):** Norfolk and Hereford refused to serve in Gascony while the king went to Flanders, which forced
  the Confirmation of the Charters (well known; not re-checked).
- **Turnout in a popular, paid war:** every able-bodied earl fought in France at least once in 1338–43. Of 60
  untitled peers summoned in 1337–39, about half were dead, old or needed on the Scottish border, and most of the
  rest served (Ayton). That implies levy compliance of about 0.6–0.8 of available lords.
- **Private war:** Firnhaber-Baker counts nearly 100 seigneurial wars in Languedoc and Auvergne between 1250 and
  1400, despite royal bans issued over a century
  (https://www.medievalists.net/2009/11/27/from-god%e2%80%99s-peace-to-the-king%e2%80%99s-order-late-medieval-limitations-on-non-royal-warfare/).
  In the Empire the Fehde stayed legal until 1495 (memory).
- **Risings (my count):** England had 4–5 armed noble crises in the 1300s (1321–22, 1326–27, 1387–88, 1399) and
  8–10 in the 1400s (1400, 1403, 1405, 1408, 1415, then 1455–87). France had Navarre (1354–64), the
  Armagnac–Burgundian war (1407–35), the Praguerie (1440) and the Public Weal (1465). Castile had the civil war of
  1366–69 and noble leagues in the 1440s–60s. Changes of side included Brittany, Burgundy at Arras in 1435 and the
  Gascon appeals of 1368–69. Taken together: a major armed crisis every 10–25 years.
- **Extinction:** about a quarter of noble lines died out in the male line every 25 years (McFarlane, 1973, via a
  secondary source). Escheats fed the domain.
- **Buying loyalty:** land, annuities, offices and marriages. Edward III created six earls in 1337, each endowed
  with about 1,000 marks a year (memory).

## 5. Grip and administration

- **Speeds:** a routine royal messenger rode 20–25 miles (32–40 km) a day; relay riders in 1482 carried letters
  200 miles in two days (Hu, *Messengers in Later Medieval England*, St Andrews 2017,
  https://research-repository.st-andrews.ac.uk/bitstream/handle/10023/11066/JiazhuHuMPhilThesis.pdf). The 1355
  chevauchée of 5,000–6,000 men covered about 675 miles in 58 days, about 19 km per calendar day
  (https://en.wikipedia.org/wiki/Black_Prince%27s_chevauch%C3%A9e_of_1355).
- **Distance:** the tax of 1290–91 yielded about 7d a head in England, at least 8d in newly conquered and castled
  Wales, and about 2d in Ireland (3.5d for the English lordship alone; my arithmetic with Campbell's populations).
  Irish government revenue fell about 40% between 1291 and 1303–06 and collapsed after 1294, when the crown's
  attention and its bankers failed (Campbell 2008, figure 1). French apanages and great fiefs lay outside royal
  fiscal reach in 1328.
- **Collection:** lay subsidies yielded 83–98% of their assessment and the newly assessed ninth of 1340 only 65%;
  clerical receipts ran about a third below assessment.

## 6. Construction

Edward I's Welsh castles cost at least £80,000 between 1277 and 1304, all paid by the crown (Taylor, via
https://en.wikipedia.org/wiki/Castles_and_Town_Walls_of_King_Edward_in_Gwynedd and
https://en.wikipedia.org/wiki/Beaumaris_Castle):
- Conwy castle and walls: about £15,000 (1283–87).
- Caernarfon castle and walls: £15,500 by 1300 and £20,000–25,000 by 1330, still unfinished.
- Harlech: £8,190.
- Beaumaris: £11,000 by 1300 and £15,000 by 1330, never completed. In 1295 about 1,800 workmen, 450 masons and 375
  quarriers worked there, and wages ran about £270 a week.

Towns paid for their own walls with licensed tolls called murage (memory). At Catterick in 1412 a mason contracted
to build the parish church for 160 marks (£107), supplying the labour, in three years plus one for the parapets;
the patrons were a widow and her son (https://en.wikipedia.org/wiki/Church_of_St_Anne,_Catterick; the price is from
a county record office blog seen only in search). England had about 10,000 mills in 1300, built by lords (a review
of Langdon).

## Modelling notes

1. **Keep three flows apart.**
   - Seigneurial take: `rent_share` ≈ 0.16 of output × the holder's grip.
   - Tithe: ≈ 0.08, paid to the church.
   - Public tax: the crown's 1–2.5% of output in peace and 3–5% in war.

   On a lord's land, set the owed share to about 0.10 of the lord's take in peace, which gives 1.6% of output. Raise
   it to about 0.25 in war only with consent (England: Parliament; Poland after 1374: almost never). Without this
   split, a crown with a large domain will be far richer than any medieval crown.
2. **Taxes hit the assessed base.** Store `assessed_base` per province and change it only by a survey decision
   (England froze its assessment from 1334 into the 1400s). After a plague the quota stays, so the burden per head
   rises and feeds unrest (1381).
3. **War budget check.** A 1,000-man indentured regiment costs about £1,100 a month.
   - One fifteenth and tenth pays about 10 regiments for 3 months.
   - A peacetime year's revenue (about £100,000 in the 1360s) pays about 7–8 regiments for a year.
   - Armies of 30,000 last weeks and need loans.

   If the simulated crown can afford much more than this, the numbers are off.
4. **Grip.** In the realm curve `1/(1+(days/half_days)^k)`, measure days at 35 km a day. A province 10–15 days away
   over sea or rough road should yield 0.3–0.5 of a core province (Ireland against England), and less when the
   crown is at war elsewhere. Castles and officials should bring a conquest close to core yields within 5–10 years
   (Wales).
5. **Levies.** Unpaid service ends at 40 days. Compliance should be low for unpaid service abroad (1297) and 0.6–0.8
   for a paid, popular war. In England after about 1340 the crown pays most contingents, which is why command shifts
   there first.
6. **Companies.** Pay monthly in advance on contracts of 4–6 months, with frequent rehiring. Unpaid or unemployed
   companies extort or raid (Siena paid 37 times in 57 years). Armies peak in summer and melt in autumn.
7. **Attrition.** A bad siege loses 10–50% a month (Calais in winter, Harfleur). An army on the move with supplies
   loses a few percent a month (my estimate). Battle losses are small for the winner and heavy for the loser.
8. **Starting crowns.**
   - Strong: Ottoman-like. About 40–50% of revenue central, grants revocable, small but growing household infantry.
   - Medium: England-like. Taxes with consent, customs, a household of about half the men-at-arms, contract armies.
   - Domain-rich but tax-poor: France in 1337. No permanent taxes until 1360, nine apanages and great fiefs beyond
     fiscal reach, private war tolerated.
   - Weakest: Poland after 1374 and the Empire.
   - Rich but mercenary: Italian cities, with about twice England's output per head.
9. **Escheat.** About 1.1% of houses fail each year, so a realm of 30 lords sees one extinction every 3 years. That
   gives the crown slow, unscripted domain growth.

**Unverified, use with care:**
- French army sizes in 1340, and the pay of the 1445 ordonnance lances.
- Condotta pay rates and the size of the free companies.
- The earl's, duke's and regard rates of pay.
- Mill and cart figures.
- The share of a villein's crop taken in rent, tithe and tax.
- Polish salt revenue and each realm's domain share.
