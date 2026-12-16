# Church, towns and estates: sourced numbers for tuning (c. 1300–1500)

Scope: the church as a landholder and taxpayer, towns and revolts, and representative assemblies. Conventions as in
`economy_lords_military.md`: **read** means I read the figure on the cited page; **snippet** means I saw it only in
a search-result summary, so it is weaker; **[unverified]** is from memory; **[calc]** is my arithmetic. Money:
£1 = 20s = 240d; l.t. = livres tournois; mrs = maravedís. My web-search allowance ran out before parts 9 and 11
were covered, so those parts rely more on memory and are marked.

## Parameters

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| church_land_share_england | 0.25 | 0.20–0.33 | share of land | monastic land 20–30% in 1535 (snippet); Taxatio ≈ 28% of landowner income [calc] | medium |
| church_land_share_denmark | 0.37 | 0.35–0.40 | share of land | Erslev, still accepted (snippet) | medium |
| church_land_share_norway / sweden | 0.40 / 0.21 | 0.30–0.45 / 0.15–0.25 | share of land | unsourced web pages **[unverified]** | low |
| church_land_share_tuscany_1427 | 0.25 | | share of land | Florentine catasto (snippet citing Dameron 2005) | medium |
| church_land_share_france_empire_iberia | 0.20 | 0.10–0.30 | share of land | no source found **[unverified]** | low |
| ecclesiastical_principalities_empire | 53 | | count, c. 1520 | Wikipedia, Prince-bishop (read) | medium |
| clergy_share_population | 0.012 | 0.010–0.020 | share | regulars 0.53% (Campbell T16) + seculars ≈ 0.6% [calc] | low |
| priest_ordinations_england | 2,000 | | per year, pre-1348; 1/5 regular | Cambridge chapter (snippet) | medium |
| benefices_england | 9,500 | 9,000–10,000 | count | same | medium |
| bishop_income_rich / mid / poor | 4,000 / 2,600 / 1,200 | | £/yr, c. 1300 | Winchester / Canterbury / Worcester (snippet) | medium |
| church_assessed_income_england_1291 | 210,000 | spiritualities alone 128,372 | £/yr | Taxatio (snippet; Campbell) | medium |
| clerical_tenth_yield_england | 16,000 | 15,000–17,000 | £ per tenth, both provinces | Ormrod, *Edward III*, App. 2 (read) | high |
| clerical_tenths_per_year_england | 0.46 | 0.2 peace – 1.5 war years | tenths/yr | 23 tenths 1327–77 [calc] | high |
| clerical_tenth_vs_lay_fifteenth | 0.42 | | ratio of yields | £16,000 / £38,000 [calc] | medium |
| papal_income_avignon | 225,000 | 200,000–250,000 | florins/yr | Schaff (read) | medium |
| annates_rate | 0.5 | | share of first year's income | Schaff (read) | medium |
| papal_tax_shared_with_king | 0.5 | 0.5–1.0 | share of a papal tenth | 1330: the king took half; France got whole tenths (read) | high |
| peters_pence_england | 199 | | £/yr, fixed (299 marks) | encyclopedia.com (snippet) | high |
| french_clerical_tenth | 257,000 | | l.t., net, 1289 | *History of the Crusades* (snippet) | low |
| jews_share_population_france_1306 | 0.006 | 0.004–0.010 | share | 100,000 (to 150,000) in 15–20m (Mechoulan, Jordan; read) | medium |
| jewish_tallage_share_royal_revenue | 0.02 | | share | 15,000 / 700,000–900,000 l.t. [calc] | medium |
| expulsion_windfall_france_1306 | 140,000 | 140,000–2,000,000 | l.t. | Mechoulan lower bound; Jordan upper (read) | medium |
| plague_pogrom_share | 0.73 | | share of towns with Jews, 14th c. | Voigtländer & Voth (read) | medium |
| expelled_spain_1492 | 45,000 | 40,000–200,000 | people | Kamen (snippet); Wikipedia range | medium |
| devshirme_rate | 1 boy per 40 households | levy every 3–7 years | | Wikipedia (read) | medium |
| teutonic_campaigns | 2.9 | | per year, 1305–1409 | 300 campaigns (read) [calc] | medium |
| late_crusade_army | 16,000 | 10,000–20,000 | men | Nicopolis 1396 (Nicolle); Varna 1444 c. 20,000 (read) | medium |
| urban_share_italy_centre_north | 0.214 / 0.176 / 0.210 | | 1300 / 1400 / 1500, towns > 5,000 | Federico & Malanima 2004 (read) | high |
| urban_share_europe | 0.095 | 0.07–0.11 | c. 1300 | snippet; 10.7% for W. Europe in 1500 (snippet) | low |
| urban_share_england | 0.15 (0.09 in towns > 2,000) | | 1290 | Campbell 2008, T16 | medium |
| largest_city_1300 | Paris 228,000 | 80,000–280,000 | people | Chandler 1987 (read) | medium |
| hanse_towns | 70 active, about 200 at peak | 70–200 | count | Wikipedia (read) | medium |
| revolt_rate_cohn | 4.9 | | incidents/yr, Italy + France + Flanders | 1,112 in 1200–1425 (read) [calc] | medium |
| real_wage_gain_after_plague | ×2.0 labourers, ×1.65 craftsmen | | 1346–50 → 1386–90 | Munro 2004, Table 2 (read) | high |
| statute_wage_cap | 3 / 1.5 | | d/day, craftsman / labourer | Statute of Labourers 1351 (read) | high |
| parliaments_per_decade_england | 8.4 (1330–1449); 3.6 (1450–99) | 3–13 | count | Wikipedia list [calc] | high |
| cortes_per_decade_castile | 5 | 4–7 | count | Henry III: 8 in 16 years (read) | high |
| grant_share_of_request | 0.45–0.83 | | share | Castile 1406–07 and 1408 (read) | high |
| noble_tax_poland_after_1374 | 2 groszy per łan | | per year | Koszyce (read) | high |
| bohemia_pop_loss_1400_1526 | 0.45 | 0.35–0.55 | share | 2.8–3.37m → 1.5–1.85m (read) [calc] | low (not all war) |

## A. The church as a power

**1. Wealth.** The 1291 *Taxatio* valued English clerical income at about £210,000, £170,000 of it in the province of
Canterbury (snippet). Campbell gives spiritualities alone at £128,372, with receipts about a third below assessment
(see `economy_lords_military.md`). Against England's GDP of about £4.7m and the landowners' 16% share, assessed church
income was ≈ 4.5% of GDP and ≈ 28% of all landlord income [calc]. That fits the usual "a quarter to a third of the
land" and the secondary claim that monastic land was 20–30% of farmland in 1535 (snippet;
https://en.wikipedia.org/wiki/Valor_Ecclesiasticus has the survey but not the share). The Valor returns ran up to 15%
low (read, same page).
Denmark: Erslev put church and nobility at roughly 35–40% each at the end of the Middle Ages, with the rest crown and
peasant freehold (snippet; https://tidsskrift.dk/historisktidsskrift/article/view/56048). The Swedish 21% and the
Norwegian "nearly 40%" come from unsourced pages **[unverified]**. Florence 1427: "un quarto delle terre" belonged
to the Church (snippet citing Dameron;
https://flore.unifi.it/retrieve/e398c37c-6370-179a-e053-3705fe0a4cff/Chiesaroma.pdf). I found nothing usable for
France, Castile or the Empire. In the Empire much church land was organized as 53 ecclesiastical principalities
(https://en.wikipedia.org/wiki/Prince-bishop).

Clergy: Campbell's Table 16 gives 5.3 regular clergy per 1,000 people in England c. 1290. About 2,000 priests were
ordained a year in the early fourteenth century (one fifth regulars) for 9,000–10,000 benefices (snippet;
https://www.cambridge.org/core/product/identifier/9781782047704%23C3/type/BOOK_PART). Unbeneficed clergy "outnumbered
the beneficed by nearly two to one" in some districts (Pantin, snippet). That gives ≈ 28,000 seculars, ≈ 0.6% of
4.7m, and ≈ 1.1% clergy in all [calc]. Russell's 1944 article in *Traditio* has the standard figures, but I could
not open it. Clergy died at 40–45% in 1348–49 (`epidemics.md`), so the share fell, then partly recovered.

Bishops against magnates: Winchester had about £4,000 a year in the late thirteenth century, Canterbury £2,600, Ely
£2,550 and Worcester £1,200 (snippet;
https://www.cambridge.org/core/books/fourteenth-century-england-iii/william-wykeham-and-the-management-of-the-winchester-estate-13661404/7288B675C21EC2C02F613BE6D9F8CCA3).
Winchester was thought second only to Milan in Europe. A typical earl had £1,000–3,000 a year, and only Lancaster
(about £8,000–11,000) clearly beat the richest sees **[unverified]**. So a rich bishop ranks with an earl.

**2. Flows.** For tithe (≈ 8% of farm output) see `economy_lords_military.md`. Papal income under Clement V and John
XXII was "from 200,000 to 250,000 gold florins" a year. Annates were half the first year's income. Servitia ran from
1,200 florins (York) to 10,000 (Mainz, Trier), and the cardinals took 234,047 florins from them in 1316–23 (Schaff,
https://ccel.org/ccel/schaff/hcc6.ii.ii.viii.html; old but specific). At about 3s a florin **[unverified]**, papal
income was ≈ £34,000: less than one English lay subsidy [calc]. Peter's pence was fixed at 299 marks (£199 6s 8d), was
paid irregularly and was abolished in 1534 (snippet; https://www.catholic.com/encyclopedia/peterspence).

Royal taxation of clergy, England 1327–77 (Ormrod, *Edward III*, App. 2, read in an unofficial copy:
https://erenow.org/biographies/edward-iii-the-english-monarchs-series/14.php). Convocations granted 23 tenths in 50
years, clustered in war: three each in 1337, 1344 and 1370, two each in 1346 and 1351. A tenth of both provinces was
assessed at about £18,000–19,000 and yielded £15,000–17,000. York alone gave about £1,500–2,000. All grants together
yielded £406,600, ≈ £8,000 a year [calc], plus a special subsidy in 1371 (£42,100) and the king's half of a papal
four-year tenth in 1330 (£35,000). Thus a clerical tenth ≈ 0.42 of a lay fifteenth and tenth [calc]. Convocation, not
Parliament, consented. After 1291 the *Taxatio* assessment stayed fixed, and none was made outside it after 1335
(read; https://www.british-history.ac.uk/london-record-soc/vol13/ix-xxiv). The clerical poll taxes of 1377–81 ran
from 4d for an unbeneficed clerk to 10 marks for the archbishop (same).
In France popes simply granted kings tenths: four years in 1316, two in 1326 and six in 1333 (Schaff). The 1289 tenth
netted 256,613 l.t. (snippet, *History of the Crusades*), about a third of a royal budget of 700,000–900,000 l.t.
around 1300 (Mechoulan, below) [calc]. Pattern: a papal tenth is a royal tax with papal paperwork, and the pope keeps
0–50%.

**3. Appointments.** In the fourteenth century provision by the pope became the normal route to an English see,
whereas it had been rare in the thirteenth (snippet; https://en.wikipedia.org/wiki/Canonical_provision). In
practice the pope mostly provided the king's candidate. Edward III's 85 bishops were nearly 70% graduates (read,
Highfield, TRHS,
https://www.cambridge.org/core/journals/transactions-of-the-royal-historical-society/article/english-hierarchy-in-the-reign-of-edward-iii/3A3A0B4C7ECD5E2F1B7EC357EF8B7803),
and a large share were royal clerks **[unverified share; I would guess 40–50%]**. The Statute of Provisors (1351)
"was never systematically enforced": by then the courts already gave the king enough leverage (snippet;
https://encyclopedia.com/history/encyclopedias-almanacs-transcripts-and-maps/provisors-statute). Praemunire followed
in 1353 and 1393 **[unverified]**.
France's Pragmatic Sanction of Bourges (7 July 1438) restored election by chapters, banned annates, limited appeals
to Rome and required a general council every ten years (read; https://sourcebooks.web.fordham.edu/source/1438Pragmatic.asp).
Louis XI revoked it in 1461, restored it in 1464 and revoked it again in 1467. A concordat followed in 1472, and
Bologna replaced it in 1516 (snippet, Universalis). The Empire's Concordat of Vienna (1448) left elections to chapters
and reservations to the pope **[unverified]**.
Model: chapter election, papal provision and royal nomination are three levers, and the strongest local power
usually wins. Bishops serving as chancellor or treasurer is routine **[unverified]**.

**4. Papal authority.** The Schism split along political lines (read; https://en.wikipedia.org/wiki/Western_Schism):
- Rome: England, the Empire mostly, Hungary, Poland, Scandinavia, Flanders, the Teutonic Order, and Portugal from
  1385 (the English alliance).
- Avignon: France, Scotland, Castile, Aragon, Navarre, Savoy, Burgundy and Cyprus.
- Naples changed sides when its king changed, in 1381–82.

The rule is that a realm follows its main ally, or opposes its enemy. The Council of Pisa (1409) produced a third pope.
Constance (1414–18) issued *Haec sancta* in 1415 and ended the Schism on 11 November 1417.
Interdicts against major powers ran at about 3–5 a century **[unverified]**: Venice 1309, Louis IV from 1324,
Florence 1376–78, Venice 1483. Florence's interdict (31 March 1376) licensed seizure of Florentine goods abroad.
France ignored it, but it hurt Florentine bankers at Avignon; the war cost about 2.5m florins, and lifting the
interdict was part of the 1378 peace (snippet; https://en.wikipedia.org/wiki/War_of_the_Eight_Saints). An interdict
works through trade and allies, not through the subjects' piety.

**5. Heresy, reform and minorities.**
- *Hussites.* The Czech lands had 2.8–3.37m people c. 1400 and 1.5–1.85m by 1526 (read;
  https://en.wikipedia.org/wiki/Hussite_Wars). Five crusades came in 1420–31, and all failed. At Domažlice (1431)
  the crusaders fled before contact. Field armies were small: 6,000 Polish allies in 1431, 7,000 men on the march
  into Prussia in 1433.
- *Lipany* (30 May 1434). The radicals had about 18,000 men against 25,000 for the lords' league (snippet,
  *History of the Crusades*), or 10,700 against 14,300 by another count (snippet; Wikipedia). About 1,300 were killed
  and 700 executed.
- *How a sect became a state.* Tábor had elected captains, a common war chest and a standard war wagon. Church
  property was confiscated and fed the movement **[unverified scale]**. The Compacts of Basel (5 July 1436) conceded
  the chalice.
- *Lollards.* Burning was allowed from 1401. Of about 80 taken after Oldcastle's rising (January 1414), all but one
  were burned or hanged (snippet; https://en.wikipedia.org/wiki/Oldcastle_Revolt). Later prosecutions were small:
  310 in London diocese in 1510–32 (snippet). Waldensian inquisitions were similar in scale **[unverified]**.

Jews:
- *England 1290.* Perhaps as few as 2,000 people. Parliament then granted £116,000, "probably the highest" tax of the
  Middle Ages. Jewish debts of about £20,000 yielded only about £2,000 by 1291 (read;
  https://en.wikipedia.org/wiki/Edict_of_Expulsion).
- *France 1306.* About 100,000 people, perhaps 150,000, out of 15–20m. The annual tallage was about 15,000 l.t.,
  against an extraordinary 215,000 levied in 1294–97. Seizures brought at least 140,000 l.t.; Jordan's upper estimate
  is 1–2m. Mechoulan argues the expulsion paid better than continued taxation (read;
  https://www.economics.utoronto.ca/workingPapers/tecipa-209-1.pdf). Readmission in 1315 required two-thirds of
  recovered debts to go to the crown (same). Final expulsion came in 1394 **[unverified detail]**.
- *1348–51.* Of 320 towns with Jewish settlements in the fourteenth century, 73% saw pogroms (read; Voigtländer &
  Voth, https://blog.oup.com/?p=24611). Counts of communities destroyed range from 210 to 510 (snippet).
- *1391.* About 4,000 were killed at Seville and 2,300 of 2,500 at Valencia. The violence reached over 70 towns in
  three months, and about 100,000 converted. It started with a preacher during a royal minority (read;
  https://en.wikipedia.org/wiki/Massacre_of_1391).
- *1492.* Kamen: 40,000–50,000 left; general range 40,000–200,000 (snippet).

Pattern: expulsion comes when the tallage yield has fallen and the crown needs a lump sum; massacre comes during
epidemics, regencies and preaching campaigns.

Frontiers:
- *Baltic.* The Teutonic Order made about 300 campaigns in 1305–1409 (≈ 3 a year) against 45 Lithuanian incursions.
  Twenty "punitive expeditions" came in 1362–70, and 52 by 1382. Lithuania was baptized in 1386–87, which removed the
  Order's purpose (read; https://en.wikipedia.org/wiki/Lithuanian_Crusade).
- *Balkans.* The devshirme took one boy per 40 households, every 3–7 years; it is first recorded in 1438 (read;
  https://en.wikipedia.org/wiki/Devshirme). Conversion was slow and poverty-driven: in Bosnia, poorer villages
  converted more, plausibly to escape the regressive poll tax (read, abstract; Kukić & Arslantaş,
  https://ehs.org.uk/article/peasants-into-muslims-poverty-and-conversions-to-islam-in-ottoman-bosnia/). Barkan's
  registers of 1520–35 give Rumelia about 19% Muslim households **[unverified]**. Use ≈ 0.1–0.3% of Christian
  households converting a year, faster in Bosnia and Albania [calc from that].
- *Iberia.* Conversion was mostly forced (1391, 1492), and the converts were later policed by the Inquisition from 1478
  **[unverified date]**.

**6. Crusading after 1291.** At Nicopolis (1396) the crusaders numbered about 16,000 (Nicolle), with 11,000 from
France and Burgundy, against 15,000–20,000 Ottomans. Burgundy financed it by extracting 120,000 livres from Flanders
and a loan of 100,000 ducats. Most of the army was killed or captured, and 300–3,000 prisoners were executed (read;
https://en.wikipedia.org/wiki/Battle_of_Nicopolis). At Varna (1444) about 20,000 (Hungarians, Hunyadi's men, Poles,
Wallachians, 1,000 crusaders) faced 40,000–60,000 Ottomans. The king and the legate were killed, and the fleet's
blockade of the straits failed (read; https://en.wikipedia.org/wiki/Battle_of_Varna). Money came from crusade tenths
(Vienne in 1312: six years, mostly diverted to kings) and indulgences. Crusaders were recruited "in very large
numbers" in 1454–64 (snippet; Housley, https://academic.oup.com/book/5641). Model: a crusade is a coalition of about
15,000–20,000 men that needs a frontier king; the outcome is mostly decided by Ottoman numbers.

## B. Towns

**7. Urbanization and liberties.** Centre-north Italy had 21.4% of people in towns over 5,000 in 1300, 17.6% in 1400
and 21.0% in 1500 (read; Federico & Malanima 2004,
https://web.stanford.edu/~avner/Greif_228_2005/Federico%20and%20Malanima%202004%20EHR%201000-2000.pdf). Europe
averaged about 9.5% c. 1300, and only Flanders, Brabant and Holland matched Italy (snippet). Western Europe was 10.7% in
1500 (snippet; Acemoglu, Johnson and Robinson, https://www.nber.org/papers/w9378). England was 15% in all towns and 9%
in towns over 2,000 (Campbell). Suggested placeholders **[unverified]**: France 0.09, Iberia 0.12, Germany 0.08,
Scandinavia 0.03.
In 800 the Middle East and North Africa were about 6% urban (towns over 10,000), nearly three times Europe, and then
stagnated with large primate capitals (read; Bosker, Buringh & van Zanden 2013,
https://joeornstein.github.io/pols-4641/readings/Bosker%20et%20al.%20-%202013%20-%20From%20Baghdad%20to%20London%20Unraveling%20Urban%20Developme.pdf).

City sizes (read; https://en.wikipedia.org/wiki/List_of_largest_European_cities_in_history):

| source | year | cities |
|---|---|---|
| Chandler | 1300 | Paris 228k, Venice 110k, Constantinople 100k, Granada and Seville 90k, Milan 60k, London 45k |
| Chandler | 1400 | Paris 280k, Venice 110k, Granada 90k, Milan 80k, London 50k |
| Hohenberg & Lees | 1400 | Bruges and Milan 125k, Genoa and Granada 100k, Prague 95k, Ghent 70k |

Florence and Venice had about 100,000 each before the plague. The Paris figure is high in Chandler; scholars range
from 80,000 to 200,000 **[unverified]**.

Leagues:
- *The Hanse.* Nearly 200 settlements at the peak, 70–170 active (read; https://en.wikipedia.org/wiki/Hanseatic_League).
  Its weapon was relocating the Bruges staple and embargo: Flanders in 1358 (nearly causing famine) and 1388, and
  Novgorod in 1443–48. Its war was the Confederation of Cologne (1367–68), which sacked Copenhagen. By the Peace of
  Stralsund (1370) the towns held the Sound fortresses for 15 years. The diet met irregularly at Lübeck from 1356/58.
- *Swabian League.* It began with 14 cities in 1376, grew to 32 by 1385 and joined the Rhenish league in 1381. Count
  Eberhard beat it at Döffingen in 1388, and the Landfriede of Eger dissolved it in 1389 (snippet;
  https://en.wikipedia.org/wiki/Swabian_League_of_Cities).
- *The Golden Bull's ban.* Chapter 15 of the Golden Bull (1356) had already banned such leagues (read;
  https://en.wikipedia.org/wiki/Golden_Bull_of_1356).

Pattern: leagues win at sea and by embargo; they lose to princes in pitched battle.

**8. Revolts.** Cohn catalogued 1,112 incidents in Italy, France and Flanders in 1200–1425, ≈ 5 a year across the
three [calc]. They were mostly political, few were bread riots, and they clustered in 1378–82. Repression usually
fell on leaders, and governments often negotiated (read; review,
https://scholarworks.iu.edu/journals/index.php/tmr/article/view/16295). English towns were not quiet: Cohn's 2013
study finds urban protest under-counted (read; https://assets.cambridge.org/97811070/27800/excerpt/9781107027800_excerpt.pdf).

Cases (read, Wikipedia pages of those names):
- *Flanders 1323–28.* Triggers: bad harvest, tithes, and taxes to pay the Athis indemnity. It lasted five years and
  ended at Cassel. The towns paid "heavy fines", lost their privileges, and had their walls razed (Bruges, Ypres,
  Kortrijk).
- *Jacquerie (28 May – June 1358).* Triggers: defeat at Poitiers, the ransom, and free companies. Froissart's
  100,000 is inflated. It was crushed at Mello and Meaux within weeks. An amnesty followed on 10 August, but fines
  caused flight.
- *Ciompi 1378.* Of 14,000 wool workers, only about 200 were eligible for a guild. Triggers: taxes and forced loans in
  war. Three new guilds took in about 13,000 members; the regime was undone by 1382.
- *England 1381.* The 1377 poll tax of 4d raised £22,000, ≈ 1.32m taxpayers [calc]. The 1379 tax raised £18,600
  against £50,000 hoped for. The 1380 tax was 12d a head, aimed at £66,666. At least 1,500 were killed or executed.
  Serfdom was not abolished, but war taxation was deterred.

Typical triggers, in order: new or regressive tax, military failure, debasement and food prices **[ranking
unverified]**. A major revolt (over 1,000 men) hits a large realm about once every 20–30 years: France 1358, 1382,
1413; England 1381, 1450, 1489, 1497; Flanders about every 20 years **[unverified list]**.

**9. Wages and mortality.** From Phelps Brown–Hopkins as corrected by Munro (read, Table 2;
https://mpra.ub.uni-muenchen.de/15748/):
- Master craftsmen earned 3d a day in 1346–50, 5d from 1361 and 5.8d in 1406–10.
- Labourers earned 1.5d, then 3d, then 3.8d.
- Real wages, 1346–50 to 1386–90: labourers 36.9 → 73.2 (×2.0), craftsmen 49.1 → 81.3 (×1.65).
- The Statute of Labourers capped craftsmen at 3d and labourers at 1.5d, as in 1346, and stood until 1444 (then 5½d).
  London's own 1350 ordinance allowed 6d. Small towns reached 6d only about 1407–09.

Towns as population sinks: urban deaths exceeded births, so towns needed immigration of roughly 1%
of their population a year just to stay level **[unverified; standard "urban graveyard" view]**.

## C. Estates and assemblies

**10. Frequency and consent.**

English parliaments per decade (counted from https://en.wikipedia.org/wiki/List_of_parliaments_of_England, read):

| 1300s | 10s | 20s | 30s | 40s | 50s | 60s | 70s | 80s | 90s |
|---|---|---|---|---|---|---|---|---|---|
| 15 | 14 | 13 | ~10 | 9 | 6 | 8 | 8 | 13 | 10 |

| 1400s | 10s | 20s | 30s | 40s | 50s | 60s | 70s | 80s | 90s |
|---|---|---|---|---|---|---|---|---|---|
| 6 | 11 | 9 | 6 | 6 | 3 | 4 | 3 | 5 | 3 |

Gaps of over two years cluster after 1437, up to almost five years in 1478–83, as Yorkist and Tudor kings lived on
land, customs and benevolences. Parliament granted lay subsidies and customs. It rarely refused outright but
bargained over petitions and audit, as in 1340 and 1376 **[unverified]**.

Castile (read; González Sánchez 2017, https://revistas.uned.es/index.php/ETFIII/article/download/18410/15773):
- Enrique III held 8 Cortes in 16 years (1391–1406).
- During Juan II's minority (1406–20) about 9 meetings were held, and nearly every one was asked for money.
- 1406–07: 100.2m mrs asked for the Granada war, 45m granted (45%). 1408: 60m asked, 50m granted (83%), or all 60m by
  another chronicle. About 271m mrs in all.
- In return for the reduction the crown promised no Cortes for a year, but it then levied without consent.
- Grants were split half *monedas*, half *pedido*, and the towns quarrelled over the split.
- Portugal held 7 Cortes in 1408–18.
- Catalonia: "99%" of people had no voice (Abadal, cited there).

France (read; https://en.wikipedia.org/wiki/Estates_General_(France)): the Estates General met in 1302, 1308,
1314–26 (several), 1343, 1346, 1355–59 (when they controlled taxes and their collectors), 1363, 1369, 1380–81, 1413,
1420, 1439, 1448, 1468 and 1484. In 1484 they voted the taille for two years only, at the old level. The promise to
recall them was broken, and they did not meet again until 1560. Once the taille, aides and gabelle were permanent, the
crown dealt with provincial estates.

Elective monarchies:
- *The Empire.* The Golden Bull fixed seven electors (three archbishops), a majority of four, indivisible electoral
  lands, and no papal approval of elections (read).
- *Poland, Koszyce 1374.* Nobles paid only 2 groszy per łan, were freed from building castles, towns and bridges
  (except on the eastern frontier) and from feeding the travelling court, and were paid wages for service abroad. In
  exchange a daughter of Louis would succeed (read; https://en.wikipedia.org/wiki/Privilege_of_Koszyce). Later
  privileges (1430/33, 1454, Nihil novi 1505) continued the trade **[unverified detail]**.
- *Hungary.* Sigismund was accepted in 1387 by a league of barons; diets became regular after 1440 **[unverified]**.

Rule: every succession crisis or regency is a sale of privileges.

**11. Justice and the court.** Mostly **[unverified]**; my search allowance ran out. Royal courts (King's Bench and
Common Pleas; the Parlement of Paris on appeal) competed with seigneurial courts (petty disputes, villein land) and
church courts (marriage, wills, clergy). The crown gained ground through appeals and by making serious crime royal.
Profits of justice were a few percent of revenue: justice bought loyalty and control, not money. England's court
settled around London during the Hundred Years' War; Paris became fixed in the late fourteenth century; the Empire's
court kept moving between estates a day's ride (15–19 miles) apart (read; https://en.wikipedia.org/wiki/Itinerant_court).

## Modelling notes

1. **The church as a set of lords.** Each bishopric and great abbey is a landholder with income (£1,000–4,000 for a
   see) that cannot be inherited. Its loyalty is to the appointer: the king where he controls provisions, the pope
   where he does not. In the Empire the 53 ecclesiastical principalities are full territorial lords with troops. Put
   the church at 0.20–0.37 of land by region. On a vacancy, roll who appoints with weights from royal grip (England
   and France after 1438: king ≈ 0.7, chapter 0.2, pope 0.1; Empire: chapter ≈ 0.6, noble kin decide). A bishop can be
   chancellor (bonus to administration).
2. **Taxing the clergy.** A clerical tenth yields ≈ 0.4 of a lay subsidy, needs convocation's consent (England) or a
   papal bull (France; the pope keeps 0–50%), and is granted mostly in war years (≈ 0.5 a year over 50 years, up to 3
   in one grant). A papal tenth with nothing for the king lowers his relations with the pope.
3. **Papal standing.** With 3–5 interdicts of major powers a century across about 15 major rulers, use a base chance
   of ≈ 0.002–0.003 a year per ruler, ×10 while at war with the pope or his allies [calc]. The effect is −trade for that realm's merchants abroad and an excuse for
   enemies to attack, not unrest at home. In 1378–1417 run two (from 1409 three) popes. Realms pick a pope by alliance;
   ties go to the pope whose rival backs your enemy.
4. **Minorities.** A Jewish community pays ≈ 2% of royal revenue a year. Expulsion gives a one-off windfall of about
   10–100 years of tallage, then zero, and lowers trade a little. Raise the chance when the tallage falls and debt is
   high. In an epidemic year each town with Jews has a pogrom chance of ≈ 0.7 over the wave. Under a regency, in
   Iberia, add mass forced conversion (≈ 1/3 of the community: 100,000 converts in 1391 against perhaps 300,000 Jews
   [calc; both figures rough]).
5. **Revolt rolls.** Base: a large realm has about a 4% yearly chance of a major revolt (one per 20–30 years [calc]). Multiply by about 3 in the
   year of a new head tax or poll tax, 2 after a lost battle with the king captured or killed, 1.5 after a debasement
   or a grain price more than 1.5× normal; these stack. Urban textile towns with excluded workers (Ghent, Florence)
   double. Outcomes: crushed within 1–3 months in about 80% of cases; leaders executed; towns fined and walls razed; a
   tax cancelled in about 50% even when crushed (1381 deterred poll taxes). Long town wars (Flanders: 5 years) only
   where towns have walls and militias.
6. **Assemblies gate war taxes.** A war subsidy needs an assembly: England 1–2 a year in war, Castile about every 2
   years. The assembly grants 0.45–1.0 of the request, higher when the war is popular or defensive and lower after
   failure or a recent grant. Concessions bought: redress of petitions, audit, a promise not to meet or not to tax for
   a year (which the crown then breaks at a cost to loyalty). Once a tax is permanent (France after 1439), assemblies
   lapse and provincial estates bargain instead. Elective realms sell privileges at each succession: each capitulation
   permanently cuts the crown's tax on nobles (Poland: noble land tax to ≈ zero).
7. **Town liberties.** A charter trades crown revenue (towns pay a fixed farm, not tallage) for loyalty and for
   lending capacity. Leagues are allowed in the Empire until the Golden Bull penalty applies. The Hanse acts as a
   power with embargo (−50% trade with the target) and naval war, never field war. Town population needs net
   immigration of ≈ 1% a year to hold steady, so towns drain the countryside around them.
8. **Wages after plague.** Raise the labour price with population loss: ×2 real wage for labourers within 40 years of
   a 40–50% loss. Wage laws slow it by about a decade and raise unrest in the countryside.
