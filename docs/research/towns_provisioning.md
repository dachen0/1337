# Towns: what bounds them, what they live on, how many, how dense, who fills them

Research for towns stage 1 (`docs/design/towns_record.md`). Five questions: how far a town drew its grain, fuel and
meat, and what states did where the market could not; what a town lives on; how many towns and how large; how dense
within the walls; and the town's deaths over births and where its people came from.

**Marks.** Every claim carries one:

- **[read]**: I read the passage itself (the article's or chapter's text, or the excerpt named).
- **[abstract]**: I read only the abstract or the publisher's summary.
- **[second hand]**: through another work, an encyclopedia, a search engine's summary of a page I could not open, or
  this project's earlier research (whose own marks are given where they matter). Treat these as leads, not as
  findings.
- **[calc]**: my arithmetic on the figures beside it.

No figure here is invented. Where nothing was found the section says so; the design's parameters that rest on no
source are marked there as guesses.

## 1. Provisioning: how far, by what, and where the state stepped in

### London about 1300 (the market's case)

Galloway, "Metropolitan market networks: London's economic hinterland in the later Middle Ages", *Transactions of
the London and Middlesex Archaeological Society* 50 (1999), 91–97, summarising the *Feeding the City* project
(Campbell, Galloway, Keene and Murphy, *A Medieval Capital and its Grain Supply*, 1993) [read, the article's text]:

- London c. 1300: estimates "now fall in the range of 60,000-100,000" (Keene; Nightingale), against an older
  40,000–45,000. In 1377 London was three to four times York or Bristol and eight to nine times Colchester and
  Canterbury, the largest towns within 120 km.
- Distance and crop: near London demesnes grew bulky, low-value oats; further out, wheat. The Thames linked the wheat
  of Oxfordshire and Berkshire through Henley; Faversham did the same for Kent. This is the von Thünen pattern the
  authors name.
- Fuel: "Overland carriage of firewood appears to have been economically viable over distances of up to 18 or 20km
  in the early 14th century, but somewhat less after the Black Death as wages and carriage costs rose steeply"
  (Galloway, Keene and Murphy 1996). Firewood was stockpiled at Kingston and Ham and brought down the Thames in large
  river boats. Charcoal, worth more for its bulk, came by packhorse from more than 40 km.
- Grain: the cornmongers' area was "considerably more extensive" than the woodmongers' and normally centred on the
  Thames valley and estuary. In years of scarcity it reached coastwise "sometimes as far as the Humber or beyond";
  East Anglia became a routine source only after 1600 (Fisher 1935).
- How: "Free commercial exchange was however the means by which the great bulk of the capital's supplies were
  acquired. London had to provide for itself without the extensive political control over a rural contado enjoyed
  by the cities of Italy". London's share of English overseas trade was about 35% in 1300 and 1400, 68% in 1500 and
  85% in 1540 (Keene 1989).
- A search summary of Keene's work gives London's need as about 10% of the grain grown in its region [second hand].

Transport costs. This project's `geography.md` gives river carriage as 0.2–0.5 of road per km and grain carted 10–20 km
against 100+ km by water, after Masschaele (1993) and Campbell et al. (1993). Both rows are marked UNVERIFIED there
[second hand]. Masschaele's own conclusion, as another paper reports it, is that medieval road haulage was relatively
cheap [second hand]. For Ming China, Qiu Jun says canal carriage cost 30–40% less than land and sea 70–80% less, and
carrying grain to Nanjing cost "three to four times the grain's price" (`bureaucratic_empires.md` §3.5) [second hand].

### The states' flows (where the market could not)

- **The Yuan, Dadu.** In 1329, 3.34M *shi* of sea grain arrived at Zhigu (*Yuanshi* ch. 93, read by the China
  gazetteer's author). Zhexi, Jiangdong and Zhedong sent 80% of their quota by sea (2.37M); the Jiangxi and Huguang
  river regions sent half of theirs (0.55M); the rest was bought grain (*hedi*) (`worlds/earth/src/china/NOTES.md`)
  [second hand]. The gazetteer records the flows region by region (`grain_tribute_shi`, `tribute_route`) and the last
  leg's works. Zhigu (Haijin) is where the sea grain was transshipped; the Bai river carried it to the Tongzhou
  granaries and Guo Shoujing's Tonghui canal (1291–93) carried it on to Dadu, with 22 state granaries in the city. The
  Huitong and Jizhou sections of the Grand Canal were shallow and neglected, "which is why the grain goes by sea"
  (same notes) [second hand]. An encyclopedia gives the yearly sea shipments of 1324–29 as 266–465 million pounds
  [second hand]. Zhu Qing and Zhang Xuan ran the sea shipments from the lower Yangzi until their execution in 1303
  [second hand]. The Ming kept about 4M *shi* a year by canal, run by 121,500 soldiers on 11,775 barges in the
  mid-15th century (`bureaucratic_empires.md` §3.5) [second hand].
- **Goryeo, Gaegyeong.** Grain went to the capital by sea or river through the coastal tax granaries (*joun-chang*).
  The northeast gazetteer records 145,200 *shi* by sea, river and road (`northeast/NOTES.md`) [second hand].
- **Constantinople, 14th century.** The Roman state's supply had given way to merchants. Pachymeres complained that
  the Black Sea grain trade had been left to the Genoese since Michael VIII, and the Genoese of Pera stored Black Sea
  wheat and sold it dear (Balard, OpenEdition). In the last year of the civil war the Genoese stopped supplying
  corn. In 1348 Galata's revenue was put at nearly seven times Constantinople's. All [second hand]. The Ottoman
  provisioning order (Thrace, the Black Sea coasts, the Danube lands, Egypt and parts of Anatolia "obliged to earmark
  a large part of their surplus production in grains, sheep, cattle" for the capital) begins in the 16th century
  (McGowan, via an encyclopedia) [second hand]. It is after this game's start.
- **Cairo.** Grain reached Cairo by boat from Upper and Lower Egypt when the Nile rose, and the amount followed the
  previous year's flood (a Chicago study of Cairo's wheat market, through a search summary) [second hand]. No figure
  for the sultan's granaries or the city's yearly grain was found.
- **Tenochtitlan.** The city was founded in the 1320s. Its tribute empire comes after 1428, so it is not part of a
  1337 start [second hand, dates from general reference]. Estimates for 1519 run from 75,000–95,000 (Jiménez
  Martínez 2022) to 200,000–300,000 (popular sources), and one survey gives 212,500 people on 13.5 km² [all second
  hand]. Nothing on the chinampas' yields or the Codex Mendoza's maize was read.
- **The annona's descendants.** Nothing beyond the above was read.

### What this gives the model

A town is fed first by its own country, then by the market's reach (cheap by water, dear by road: London's grain came
by the Thames and the coast, its firewood from 20 km by cart), and in a few realms by a state flow that is recorded in
the start data (the Yuan's and Goryeo's, region by region). Where the market alone fed a capital (London), the
capital's reach in dear years widened coastwise. Where a state fed it, the flow ran through named works that could
fail.

## 2. What a town lives on

- **Consumer and producer towns.** Bairoch's sample of 1,450 towns in 14th-century Europe, as Jedwab, Johnson and
  Koyama retell it ("Medieval cities through the lens of urban economics", *Regional Science and Urban Economics*,
  2021) [read, their text; Bairoch second hand], falls into three groups. 60% were small towns of 2,000–6,000 with
  "highly local functions" (churches, a market, artisans serving the neighbouring countryside). About 300–330 were
  regional centres of 4,000–12,000 with walls, commerce and bishops' sees. About 210 were large cities over
  8,000–12,000: commercial (the Italian states, the Hanse), industrial (Low Countries textiles) and administrative
  (national and regional capitals).
- **Capitals.** Ringrose on Madrid: the capital's provisioning demands strained the agriculture of the Castilian
  interior and let Madrid dominate the market for farm goods over a wide area (a review in *The Journal of San Diego
  History*, 1984) [second hand]. His 1973 article argues that Madrid's growth undermined the town–country relations
  of 16th-century Castile [abstract]. No figure was read.
- **Rents spent in town.** Bairoch's view, in one summary, is that cities long served as places where rents were
  spent and goods distributed before industry [second hand]. Wrigley treats the urban share as a measure of how much
  food a countryside can spare: farm productivity limited town size, and town demand raised farm productivity
  (*The Path to Sustained Growth*, through a search summary; his 1985 *JIH* article "Urban growth and agricultural
  change" was not read) [second hand].
- **London.** London was supplied by free commercial exchange, its merchants' credit reached the whole of England, and
  its primacy grew in the 15th century (Galloway, above) [read].
- **In this project.** Wealth W1 already pays the lords' households, alms, building for show and goldsmiths' work to
  named bands at the seat (`sim/Systems/WealthLords.cs`). The crown's household, administration, patronage and
  justices are paid at the capital's market (`MoneyLedgerBooks.cs`). The record reads these; it does not pay them
  again.

## 3. How many and how large

| region | share urban | threshold | date | mark | note |
|---|---|---|---|---|---|
| Europe (east boundary St Petersburg–Trieste) | 9.6% / 12.4% / 15.0% | ≥ 5,000 | 1500 / 1700 / 1800 | [read] de Vries, *Life, Death, and Migration in the Early Modern City* (CUP), ch. 1 n. 2, after Bairoch, Batou and Chèvre 1988 | |
| Europe | 5.6% / 7.6% / 9.2% / 9.5% | ≥ 10,000 | 1500 / 1600 / 1700 / 1750 | [second hand] de Vries 1984 via `land_and_settlement.md` (unverified there) | |
| Italy centre-north | 21.4% / 17.6% / 21.0% | ≥ 5,000 | 1300 / 1400 / 1500 | [second hand] Federico and Malanima 2004, read by `church_towns_estates.md`'s author | |
| Italy | 15–16% | | medieval peak | [read] Jedwab et al. 2021 | |
| Europe, 2,000+ | about 11% at Rome's peak (200 CE); "rates above 10% are, in general, characteristic of more developed pre-industrial societies" | ≥ 2,000 | 200 | [read] Jedwab et al., after Bairoch 1988 | |
| Middle East and North Africa | many large cities before 1000; total urban population above Europe's until about 1000, slightly falling after 1100 | ≥ 10,000 | 800–1500 | [read] Jedwab et al., after Bosker, Buringh and van Zanden 2013 | the "urban centre of gravity" moved to Europe [abstract, Bosker et al.] |
| China | high in the Song "also by international standards", remaining so until the late Ming; the Qing fell from 11–12% to 7% by the late 18th century | not stated in the abstract | 1100–1900 | [abstract] Xu, van Leeuwen and van Zanden 2018 | Rozman's (1973) estimate of about 5% for the Song [second hand] |
| China | national 5.1% (1843), 6.0% (1893); 6.9% in three regions (1843) | Skinner's central places | 19th century | [second hand] Skinner 1977 | |
| Japan | about 10% in places over 10,000; 12% (Sekiyama 1957); 5–7% in cities over 100,000 | | c. 1700 | [second hand] Hanley 1987 n., Gordon, *Cambridge History of Japan* | Edo about one million; 570,361 commoners in 1678 |
| India (Mughal) | about 15% (Habib); 7% assumed in a study of Shahjahanabad | | 1600 | [second hand] | |
| the Sahel, the Andes, Mesoamerica in 1337 | not found | | | | |

**The gazetteers.** Each region of `worlds/earth/src/*/regions_1337.json` carries an `urban_share`. Most are "the
listed towns' people over the region's", from the places' populations (often `pop_guess`). The Earth and globe starts
use them: burghers are placed from the places' people and grown to the region's share (`EarthHistory.cs`).
Comparisons against them therefore measure the model against its own start data. The literature rows above are the
independent check.

**Hierarchy.** A few large cities and many small towns (Bairoch's 60% small towns, above). Florence reached 95,000 and
Venice 110,000 by 1300 [read, Jedwab et al.]. London was three to four times the next English towns in 1377 [read,
Galloway]. Of the European cities over 20,000 in 1800, 93% existed by 1300 [read, Jedwab et al.].

## 4. Density within the walls

- Cesaretti, Lobo, Bettencourt, Ortman and Smith, "Population-area relationship for medieval European cities", *PLOS
  ONE* 11 (2016) [read, the article through a page fetch]: 173 settlements c. 1300 in England, France and Belgium,
  Germany and northern Italy. Settled area = a · N^β with β = 0.714 (95% CI 0.662–0.766) and ln a = −2.125 (a ≈ 0.119
  ha). Regional prefactors are 0.05–0.12 and regional exponents 0.72–0.79. "Larger cities were denser on average";
  "cities whose spatial expansion was restricted by walls were generally much denser". Bristol: 55 ha walled, 130 ha
  with suburbs. Populations come from Campbell (England) and Malanima (Italy).
- What the fit gives [calc]:

| people | area (ha) | people a ha | a km² |
|---|---|---|---|
| 2,000 | 27 | 74 | 7,400 |
| 5,000 | 52 | 96 | 9,600 |
| 10,000 | 86 | 117 | 11,700 |
| 50,000 | 271 | 185 | 18,500 |
| 100,000 | 444 | 225 | 22,500 |
| 500,000 | 1,400 | 357 | 35,700 (beyond the sample's sizes) |

  Disease's fitted `town_density_per_km2` = 10,000 is the fit's town of about 6,000 people [calc].
- Tenochtitlan in 1519: 212,500 on 13.5 km², 157 a ha (one survey) [second hand].
- **What set density:** walls (above), and space inside them used ever more intensely as commerce grew, against
  suburbs and segregation (Cesaretti et al. [read]). Housing was a small part of budgets (5–10%, Allen 2001, via Jedwab
  et al. [read; Allen second hand]), and building beyond the walls (the *faubourg*) took the overflow (Pirenne, via
  Jedwab et al.).
- Built area changes slowly: a town that lost half its people to plague kept its houses. The design uses this: the
  area follows people up, never down, so a town emptied by plague is less crowded until it refills.

## 5. The town's deaths, its births, and where its people came from

For the family design's author, who builds the sink. This design does not.

- **The urban graveyard.** For many cities the totals of baptisms and burials "usually reveal substantial surpluses
  of deaths" (de Vries, *Life, Death, and Migration*, ch. 1) [read]. Nicholas: "Preindustrial populations have
  extremely high death rates—as much as 6 per cent even in normal years. Cities thus can grow only if immigration
  compensates for or exceeds natural losses". By his estimate a quarter to a half of the people of most growing
  medieval cities were migrants from the immediate surroundings, often freed serfs (via Jedwab et al.) [read; Nicholas
  second hand].
- **Sharlin's reconsideration** (*Past and Present* 79, 1978), as de Vries sets it out [read]: a settled population
  with burgher rights and guild places had about replacement fertility and mortality. Beside it lived a "temporary"
  population of migrants, "primarily of servants, apprentices, casual laborers, and the like who could seldom marry
  in the city". They added deaths but almost no births. So the excess of deaths was a matter of who lived in the town,
  not of an endemic urban health crisis. Many historians think he overstated it (Woods, *Encyclopedia of Population*)
  [read]. Paris and London had birth deficits and needed rural migrants; York's baptisms exceeded its burials in the
  later 16th century (Woods) [read].
- **Growth rates.** Bairoch's cities over 2,000 grew 0.6% a year on average in 800–1500, "mostly driven by
  migration"; during the Industrial Revolution 3.2% (Jedwab et al.) [read]. Serfdom restricted peasants' moves, and
  towns and guilds limited newcomers except when needed (Ogilvie, via Jedwab et al.) [read; second hand behind it].
- **Rates in this project's earlier research:** urban natural deficit −0.5% a year (towns of 10–50k), −1% (over 100k),
  and London's net inflow of 8,000 a year in 1650–1750 (Wrigley 1967) (`land_and_settlement.md`, both UNVERIFIED
  there) [second hand].
- **For the family record:** the town's people by class (who can marry: burghers; who seldom could: servants and the
  poor), the share of migrants, and the town's size are on the record (design §2). The sink (deaths over births by
  class in town, and the draw on the country) is family stage 2's.

## Gaps

- Campbell et al. 1993's distances and shares: not read (the book). Only Galloway's summary was.
- Wrigley 1967 and 1985, Ringrose 1983, Bairoch 1988, de Vries 1984 and Malanima: not read beyond what is marked.
- Cairo's, Constantinople's and Delhi's grain in the 1330s: no figures.
- Servants' share of town people (the Florentine *catasto*, Herlihy and Klapisch-Zuber): not found. The design keeps
  servants and the poor as what the residing households' servants' wages can keep (wealth's household_wages_share,
  18% from Alice de Bryene's accounts; towns_record.md §3), not as a share.
- The Sahel, the Andes and Mesoamerica in 1337: no urban share found. The gazetteers' own shares stand alone there.

## Sources

- Galloway, J. A., "Metropolitan market networks", *LAMAS* 50 (1999): https://archaeologydataservice.ac.uk/catalogue/adsdata/arch-4072-1/dissemination/pdf/LAMAS_Vol50_91-97_MetropolitanMarketNetworksLondonEconomicHinterlandLaterMiddleAges.pdf
- Jedwab, Johnson and Koyama, "Medieval cities through the lens of urban economics", *RSUE* (2021): https://markkoyama.github.io/Papers/Medieval_cities.pdf
- de Vries, *Life, Death, and Migration in the Early Modern City* (CUP), excerpt: https://assets.cambridge.org/97810096/41517/excerpt/9781009641517_excerpt.pdf
- Cesaretti et al., *PLOS ONE* 11 (2016): https://pmc.ncbi.nlm.nih.gov/articles/PMC5051806
- Woods, "Cities, Demographic History of", *Encyclopedia of Population*: https://www.encyclopedia.com/social-sciences/encyclopedias-almanacs-transcripts-and-maps/cities-demographic-history
- Bosker, Buringh and van Zanden, *REStat* 95 (2013), abstract: https://ideas.repec.org/a/tpr/restat/v95y2013i4p1418-1437.html
- Xu, van Leeuwen and van Zanden, *Frontiers of Economics in China* 13 (2018), abstract: https://ideas.repec.org/a/fec/journl/v13y2018i3p322-368.html
- Feeding the City project page: https://archives.history.ac.uk/ihrcms/cmh/projects/research/feeding-the-city.html
- Ringrose review: https://sandiegohistory.org/?p=2525; Ringrose 1973 abstract: https://econpapers.repec.org/RePEc:cup:jechis:v:33:y:1973:i:04:p:761-791_07
- Balard on the Italians' supply of eastern cities: https://books.openedition.org/momeditions/10224
- Ottoman economy (McGowan): https://en.wikipedia.org/wiki/Economic_history_of_the_Ottoman_Empire
- Tenochtitlan 1519 (Jiménez Martínez): https://dialnet.unirioja.es/descarga/articulo/8205553.pdf
- Japan (Hanley 1987): https://gwern.net/doc/japan/history/1987-hanley.pdf
- Mughal urbanisation: https://www.cambridge.org/core/journals/modern-asian-studies/article/urban-economy-in-premodern-muslim-india-shahjahanabad-16391739/0CF09546BBBADF02D7A4DF18EDF1731C
- This project: `worlds/earth/src/china/NOTES.md`, `worlds/earth/src/northeast/NOTES.md`, `docs/research/bureaucratic_empires.md` §3.5,
  `docs/research/geography.md`, `docs/research/land_and_settlement.md`, `docs/research/church_towns_estates.md`.
