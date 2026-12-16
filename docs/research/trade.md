# Markets and trade, c. 1300–1500: numbers for tuning

Research notes for the markets design (`docs/design/markets.md`). "Read" means I read the figure in the cited text.
**[unverified]** marks a figure from memory or a second-hand summary I could not check. **[calc]** marks my own
arithmetic. England is the reference because its customs accounts are the best long series; Flanders, Italy and the
Hanse give the contrasts. Money: £1 = 20s = 240d; the game's 1 gold = £35 of 1340.

## Parameters for the game

| parameter | suggested value | plausible range | unit | source | conf. |
|---|---|---|---|---|---|
| carriage cost land : river : sea | 8 : 4 : 1 | 6–10 : 3–5 : 1 | per ton-km | Masschaele 1993 via Langdon & Claridge 2011. Read | high |
| grain by water | 1.4% of value per 10 miles | | | Masschaele (book) via Clark's review. Read | medium |
| grain by cart | 0.17% of value per km = 3.3% per day's march (19 km) | 0.1–0.25%/km | | [calc] from the two rows above; Slavin, barley 0.19d/qr/mile by cart vs 0.086d by boat [unverified] | medium |
| distance at which carting doubles grain's price | ~575 km | 300–600 km in England; less with tolls, mountains, war | km | [calc] | medium |
| cart cost in money | ~0.9d per ton-mile | 0.7–1.5d | | [calc] at 6s/qr and ~0.22 t/qr [unverified]; "a penny a ton per mile" (Nicholson via Webb) [unverified] | low |
| sea freight, Bordeaux → England | 10s–20s per tun (≈12–24% of London retail) | | per tun (~1 t) | Sargent 1918. Read; share [calc] at 4d/gallon, 252 gallons | high |
| carriage as a share of cloth's value | 1.6% Ghent–Paris (270 km, 1292); 8.8% Caen–Florence overland (1,300 km); Bruges–Barcelona 1398: 15% by sea, 22% by land | | | Munro 2000. Read | high |
| value per ton relative to grain | wine ~2, wool 20–30, broadcloth ~50, pepper 150–300 | | ratio | [calc] (wool £4–7 per 165 kg sack; broadcloth <£2 per ~29 kg; grain 6s per ~0.22 t quarter); wine and pepper prices [unverified] | medium |
| local market toll | ≤1% of value | 0.5–2% | ad valorem | Masschaele via Clark. Read | medium |
| Rhine toll stations | 62 (end 14th c.) | 19 (1200), 44 (1300); Bingen–Koblenz "66% of value" mid-1400s (doubtful) | count | de.wikipedia "Rheinzoll". Read | medium |
| English wool export duty | 6s 8d per sack (1275: 5% of price); 40s (1338); 46s 8d (1342; aliens 50s); 50s + Calais levy (1369) | 32–54% of the domestic price 1336–1420; aliens up to 74–146% | per sack of 364 lb | Munro WP 303, Table 14. Read | high |
| English customs yield | £71,000 a year (mean 1351–76): ≈ 2 lay subsidies, ~1.7% of GDP [calc] | £40–113k; £8–31k in 1326–36 | £/yr | Ormrod, via `economy_lords_military.md` | high |
| English wool exports | 32,000–39,000 sacks (1301–10) | 5,400 (1436–40) to 33,600 (1331–35) | sacks/yr | Munro WP 303, Table 1 (Carus-Wilson & Coleman). Read | high |
| English cloth exports | 1,900 (1351–55) → 39,500 (1391–95) → 56,500 (1441–45) | 29,000 (1461–65) | broadcloths/yr | same. Read | high |
| England's dutiable exports, 1289–90 | £282,000 | | £/yr | Campbell 2008, Table 10. Read | high |
| exports against output | 6–8% of GDP | 5–10% | share | [calc]: £282k / £3.6–4.7m | medium |
| Gascon wine shipped from Bordeaux | ~100,000 tuns (1305–09); 74,000 (1335–36) → 16,600 (1336–37); rarely >20,000 after 1400 | | tuns/yr | James 1951 via secondary summaries [unverified] | low |
| price dispersion, wheat across European markets | CV ≈ 0.5 (c. 1450) | 0.49–0.56; 0.28 by c. 1600; 0.07 in the 1870s | CV | Federico, Schulze & Volckart 2021. Read | high |
| Venetian Flanders galley voyages | 24 in 1332–1400; 86 in the 1400s; none in war years | | voyages | Munro 2000 (after Lane). Read | high |
| western goods sold in the Levant | 35–40% of the value of Asian goods bought; the rest in bullion | | share | Munro 2000. Read | medium |
| commenda | investor ¾, traveller ¼ of profit; colleganza: capital ⅔ / ⅓, profit halved | | | Wikipedia "Commenda". Read | high |
| marine insurance premium | 3–5% in the Mediterranean; 8–15% to Flanders; more in war | 2–20% | of insured value | [unverified] | low |
| Champagne fairs' tax yield | 8,383 l.t. (1296) → 1,152 l.t. (1340–41) | | l.t./yr | Edwards & Ogilvie 2012 via Wikipedia. Read | medium |
| rural people per townsman | ~5.7 (England, 15% urban) | 2–3 in Flanders and Tuscany | | [calc] from Campbell 2008; Flanders/Tuscany [unverified] | medium |
| London's supply radius | firewood 18–20 km by land; charcoal >40 km; grain via the Thames (~100 km), coastwise only in dearth | | | Galloway 1999. Read | high |
| bullion famines | c. 1395–1415 and c. 1440–64 (worst 1457–64) | | years | Day 1978, Spufford 1988 via Wikipedia. Read | medium |
| English price level (PBH, 1451–75 = 100) | 92 (1301–05), 162 (1316–20), 132 (1351–55), 146 (1366–70), 106 (1391–95), 93 (1441–45) | | index | Munro WP 303, Table 14. Read | high |

## 1. What was traded, and how much

**Wool and cloth.** English wool exports (Munro after Carus-Wilson and Coleman) peaked at 39,016 sacks a year in
1306–10 and then fell: 18,514 (1391–95), 9,385 (1431–35), about 6,400 (1456–65), while broadcloth exports rose to
56,456 (1441–45). Wool exported raw or as cloth fell from 169,000 cloth-equivalents (1306–10) to 57,000 (1461–65).
In 1290 England sent about 520 wool cargoes of about 60 sacks each (Campbell). As English wool grew dear, Ghent's
drapery tax farm fell from 186 to 6 pounds groot between 1316–20 and 1401–05 (Munro, Table 2).

Florence made 24,000–30,000 cloths a year in the late 1330s (Hoshino; Villani's 70,000–80,000 is too high) and about
30,000 in 1373 (Munro 2000).

**Wine, fish, salt, grain.** Bordeaux shipped about 100,000 tuns around 1305–09. The figure fell from 74,053 tuns in
1335–36 to 16,577 in 1336–37 as war began, and it rarely passed 20,000 after 1400 **[unverified]**. Freight to England
cost 10s–20s a tun, and wine "nearly doubled its value" between grower and English drinker (Sargent). A good
Scania season sent out 300,000 barrels of herring, and the fair gave the Danish king perhaps a third of his income
(Wikipedia). Salt came from Lüneburg and the Bay of Bourgneuf **[unverified volumes]**. Baltic grain was still
small: Polish exports were about 10,000 short tons a year in the late 1400s (Wikipedia, "Hanseatic League").
Lübeck's Pfundzoll of 1368–69 recorded 545,800 marks of trade, a third of it on the London/Hamburg route.

**Luxuries and the Levant.** Italians and Catalans sold textiles, glass, soap, paper, copper, salt, grain, oil and
fruit in the Levant worth only 35–40% of the spices and Syrian cotton they bought; bullion paid the rest (Munro).
Europe imported perhaps 1,000 t of pepper and 500 t of other spices a year around 1400 (Wake), and Venice spent
several hundred thousand ducats a year in Alexandria and Beirut (Ashtor) **[unverified]**. Alum came from Phocaea
until the Tolfa find of 1461 (Wikipedia). Black Sea slaves were one of the prizes Genoa fought Venice for; volumes
**[unverified]**.

**Against total output.** England's dutiable exports were worth about £282,000 in 1289–90 (Campbell), 6–8% of GDP
**[calc]**. Most of that value was farm output (wool, hides). Merchants' margins and carriage on it were perhaps 1–2% of
GDP **[calc, unverified margin]**. Venice's spice purchases, if about 500,000 ducats, were roughly £80,000, around 1.5%
of England's GDP alone and a fraction of a percent of Europe's **[calc on an unverified figure]**. Long-distance
trade was a thin layer on a mostly local economy, but it was concentrated in a few towns and in the crown's customs.

## 2. Carriage

Masschaele's purveyance accounts (1305–46) give per ton-mile costs of land : river : sea of roughly 8 : 4 : 1
(Langdon and Claridge). Clark's review of Masschaele's book reports water carriage at about 1.4% of wheat's value per
extra ten miles, so carting was about 2.8% per ten miles: grain's price doubles after roughly 575 km on a good English
road **[calc]**. Masschaele himself was surprised how cheap medieval road carriage was. The harvest research cites
Munro for doubling in 50–70 km **[unverified]**; that fits poor roads, packhorses and tolls, not English carts.
Galloway shows the practical limits round London: firewood paid to cart 18–20 km, charcoal over 40 km, grain came
down the Thames from Henley, and East Anglian grain came coastwise only in years of dearth.

High-value goods barely felt distance: carting luxury cloth 270 km from Ghent to Paris cost 1.6% of its value in
1292, and cheap says 1,300 km from Caen to Florence 8.8%. In the war-ridden 1390s, Bruges to Barcelona cost 15% by sea
and 22% overland (Munro 2000). War raised sea costs too: arming merchant ships raised freight by 25% or more, and
Sicilian freight rates about doubled over the 1300s.

**Integration.** Federico, Schulze and Volckart (2021; 500+ markets) find a CV of wheat prices across European
markets of about 0.5 around 1450, falling to 0.28 by 1600. Convergence began only in the late 1400s, and Britain was
always better integrated than France, the Empire and Italy (no internal customs and little war). England's legal
rule kept markets 6⅔ miles apart, and by 1250 the average village was about 5 miles from one (Clark on Masschaele).
Coastal markets shared shocks: Bruges, which could import by sea, lost about 5.5% of its people in 1316 against Ypres'
10% **[unverified]**.

## 3. Tolls, customs and staples

- **Tolls.** Local tolls were seldom over 1% of value. The Rhine's 62 tolls (1400) belonged to the three
  archbishop-electors, the Count Palatine and lesser lords; one toll could be pledged for 2,400–5,000 gulden a
  year (de.wikipedia). Many small holders, each taking a little, added up to a heavy charge on a long river.
- **English customs.** The wool duty rose from 6s 8d a sack (1275) to 46s 8d (1342) and 50s (1369), almost 50% of
  the domestic price by the 1390s (Munro). At first English growers, that is landlords, bore much of it through lower
  wool prices; their opposition led to the Calais Staple of 1363, a cartel that shifted the tax onto foreign buyers.
  Wine paid 2s a tun and a prise of 1–2 tuns a ship (Sargent).
- **Staples.** The wool staple moved between Antwerp, Saint-Omer, Bruges and English towns before Calais
  (1363–1558); 26 Staplers were incorporated with a monopoly of wool exports (Wikipedia). The 1429 Bullion and
  Partition Ordinances made Calais sales cash-only, a third in bullion, at higher fixed prices. This was meant to
  feed the mint and pay the garrison, and it struck the Flemish draperies hard (Munro).
- **The Sound and Scania.** The Sound Dues began in 1429 (795 ships in 1479); from 1567 they were 1–2% of cargo
  value and later up to two-thirds of Danish state income (Wikipedia).

## 4. Merchants, companies and risk

The Peruzzi had over 100,000 florins of capital, about 100 factors and 15 branches; they failed in 1343, the Bardi in
1345 (de Roover via Wikipedia; Hunt's case that Edward III's default was not the main cause is **[unverified]**). The
Medici bank began in 1397 with 10,000 florins and 17 staff. In 1427 it had about 25,000 florins of capital against
100,000 of papal deposits, and Rome gave 62% of branch profits in 1420–35. Its London branch closed in 1478 with
losses of 51,533 florins. A Venice–Bruges bill of 1441 earned 3 groats a ducat in four months, about 5–6%
**[calc; ducat ≈ 50–55 groats unverified]**. Companies were small, lent on deposits many times their capital, and
fell with one great debtor. Insurance began in Genoa in the mid-1300s and spread slowly (Munro).

## 5. Fairs

The six Champagne fairs ran in a yearly cycle (Lagny in January, Bar in Lent, Provins in May and September, Troyes in
summer and November), each with an entry week, cloth days, goods by weight and four days of settlement. Their tax
yield fell from 8,383 l.t. (1296) to 1,152 (1340–41). Munro blames war more than the sea route, which became regular
only in 1318. Frankfurt's fairs date from 1240 (autumn) and 1330 (spring). Geneva led in the early 1400s until France
built Lyon up by privilege: two fairs in 1420, a third and a ban on going to Geneva in 1445, a fourth in 1463; the
Medici moved there in 1466. Fairs rose and fell by princes' safe-conducts and bans, not by geography alone.

## 6. Towns and hinterlands

London had 60,000–100,000 people around 1300 and 45,000–50,000 in the later 1300s. It handled about 35% of English
overseas trade in 1300 and 1400, 68% by 1500 (Galloway). England was 15% urban (Campbell), so about 5.7 rural people
fed each townsman **[calc]**. In Flanders and Tuscany it was nearer 2–3, so they had to import: Ghent and Bruges took
grain from Artois and later the Baltic, and Villani said Florence's contado fed it for about five months a year
**[unverified]**. A market area in the game should be a town plus about 50–150 km of country, wider along water.

## 7. Money

The florin (1252) held 3.5 g of gold and was copied by about 150 mints. The English noble (1344, 6s 8d) fell from
8.97 g to 7.78 g (1351) and 7.0 g (1412). England debased only in 1351, 1411 and 1464–65; Flanders and France far more
often (Munro). The bullion famines came from the Levant drain outrunning mining: Bordeaux's mint output halved in the
1380s, Ghent stopped coining in 1392, Durham closed 1394–1412, Bruges was idle in 1402, barter and pepper stood in for
coin, and the worst years were 1457–64 (Day; Spufford; via Wikipedia). Central European silver from the 1460s eased it.

**Prices and wages.** The English price index (Phelps Brown–Hopkins) peaked in the 1316–20 famine and again in the
1360s–70s, then fell about a quarter by the 1390s. The price of a wool sack went from £5.5 (1301–05) to £4.2
(1336–40, embargo and tax), £6.4–6.6 (1371–80), £4.1 (1386–90) and £2.9 (1456–60). A master mason earned about 5d a
day in a small English town and 7d in London in the 1360s **[calc from Munro: £4.07 = 195 and 140 days' wages]**,
against about 3d before the plague **[unverified]**.

## 8. Embargo and trade war

- **England against Flanders, 1336.** Edward III banned wool exports, then made the trade a royal monopoly, to force
  the pro-French Count of Flanders into alliance. Ghent rose under Jacob van Artevelde in January 1338, the count
  fled in 1339, and in 1340 the Flemish towns recognised Edward as king of France (Munro; Wikipedia). The embargo
  worked, at a cost to England: wool exports fell from 33,646 sacks a year (1331–35) to 20,525 (1336–40) and 18,076
  (1341–45) **[calc −39% and −46%]**. The 1337 wool scheme of 30,000 sacks was to raise a £200,000 loan (Wikipedia).
- **Hanse against Bruges** (1280–82, 1307–10, 1358–60, 1388–92, 1451–57): the League moved its staple to
  Aardenburg, Dordrecht or Utrecht to force compensation and privileges. The 1358 boycott "nearly caused famines".
  The 1388–92 and 1451–57 embargoes let Dutch and English cloth take Hanse markets (Munro): an embargo leaks to
  third parties. Norway 1284 **[outcome unverified: privileges at Kalmar 1285]**. War with Denmark ended at
  Stralsund (1370) with the Hanse holding the Sound fortresses for 15 years.
- **Venice against Genoa** (1350–55, 1378–81): no galley convoys sailed in those years. Chioggia ended at Turin
  (1381) with no formal gain for either side, but Genoese shipping left the Adriatic (Munro; Wikipedia).
- **Lesson for the model:** embargoes work when the target depends on one supplier and has no substitute (Flemish
  looms on English wool). They leak through neutrals and hurt the embargoing side's own producers, and war closes
  sea routes even without a decision.

## Sources read

- Langdon & Claridge, "Transport in Medieval England", *History Compass* 9 (2011):
  https://static1.squarespace.com/static/5a4d52ff7131a5845cdd5162/t/5a503b02652dea46dba01c55/1515207426683/Claridge+Transport+Medieval+England.pdf
- Clark, review of Masschaele, *Peasants, Merchants and Markets* (EH.net):
  https://eh.net/book_reviews/peasants-merchants-and-markets-inland-trade-in-medieval-england-1150-1350/
- Ballaux & Blondé, "Road transport productivity… Brabant" (*EcHR* 2018):
  https://repository.uantwerpen.be/docman/irua/c0831b/152247.pdf
- Federico, Schulze & Volckart, "European goods market integration in the very long run" (LSE WP 277):
  https://www.lse.ac.uk/asset-library/information/wp277.pdf
- Munro, "The West European woollen industries and their struggles for international markets, c. 1000–1500"
  (2000): https://www.economics.utoronto.ca/public/workingPapers/UT-ECIPA-MUNRO-00-04.pdf
- Munro, "Flemish woollens and German commerce" (2000):
  https://www.economics.utoronto.ca/public/workingPapers/UT-ECIPA-MUNRO-00-02.pdf
- Munro, WP 303 (Hanseatic commerce in textiles; Tables 1, 2, 14):
  https://www.economics.utoronto.ca/public/workingPapers/tecipa-303.pdf
- Campbell, "Benchmarking medieval economic development", *EcHR* 61 (2008):
  https://pureadmin.qub.ac.uk/ws/files/1641214/Benchmarking_paper.pdf
- Galloway, "Metropolitan market networks", *LAMAS* 50:
  https://archaeologydataservice.ac.uk/catalogue/adsdata/arch-4072-1/dissemination/pdf/LAMAS_Vol50_91-97_MetropolitanMarketNetworksLondonEconomicHinterlandLaterMiddleAges.pdf
- Sargent, "The wine trade with Gascony" (1918): https://www.british-history.ac.uk/node/26126
- Bogart, transport revolution survey (1700 benchmarks):
  https://sites.socsci.uci.edu/~dbogart/transport_revolution_surveyjan2013.pdf
- Wikipedia: Champagne fairs, Great Bullion Famine, Peruzzi, Medici Bank, Commenda, Sound Dues, Merchants of the
  Staple, Hanseatic League, Scania Market, War of Chioggia, Hundred Years' War (1337–1360), Jacob van Artevelde,
  Francesco di Marco Datini, Tolfa, Frankfurt Trade Fair, Florin, Noble (English coin); de.wikipedia "Rheinzoll";
  fr.wikipedia "Foires de Lyon" (all at https://en.wikipedia.org/wiki/<title>, etc.).
- Also: `docs/research/economy_lords_military.md` (Ormrod customs, lay subsidies) and `docs/research/harvests.md`.

Not read, cited from memory or summaries: Masschaele 1993 itself; Campbell et al. 1993; Spufford 1988 and 2002;
Day 1978; Lopez; Lane; Dollinger; Epstein 2000; Bateman 2011; Abu-Lughod; Ashtor; Hunt 1994; Lloyd 1977; James 1951;
Wake 1979. Their claims above are flagged.
