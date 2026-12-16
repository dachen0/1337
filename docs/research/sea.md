# The sea: fleets, transport, supply, blockade, piracy, raids and naval battle (c. 1300–1500)

Scope: numbers for `docs/design/sea.md`. England and France in the Channel are the best documented, so they are the
reference for the north. Venice, Genoa, the Ottomans and the Mamluks are the reference for the Mediterranean.

Legend:
- "Read" means the figure was read on the cited page during this research. Many of those pages are Wikipedia or
  Cambridge Core chapter summaries; the scholar they quote is named.
- **[unverified]** means the figure is from memory or a search snippet only.
- **[calc]** is my arithmetic on read figures.

Money:
- £1 = 20s = 240d. A daily rate in pence ÷ 8 = £ per 30-day month.
- 1 gold = £35 of 1340 (`pounds_per_gold`).
- I take a florin or ducat as about 3s sterling c. 1340 **[unverified]**.

## Parameters for the game

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| ships_arrested_major_expedition | 750 | 400–850 | ships | 1338: 403; 1342: 675; 1346: 747; Calais siege 853 in all (Ayton & Lambert, Table 2; Lambert 2011) | high |
| mariners_major_expedition | 16,000 | 6,000–24,000 | men | 1338: 13,346; 1346: 15,917; 1359: 6,149; Calais 24,000 (same) | high |
| avg_arrested_ship_tons | 80 | 88 (1338) → 38–40 (1359–70) | tuns burden | 2,214 ships, 176,170 t (Ayton & Lambert); decline (Cushway ch. 9) | high |
| crew_per_ship | 24 | 14–33 | men | 25 before 1348, 23 after (Ayton & Lambert, Table 9) | high |
| tons_per_mariner | 3.3 | 3–4 | t/man | "kingdom-wide ratio 3.3:1"; the direction is inferred | medium |
| tons_per_soldier (with horses) | 4 | 3–6 | t/man | Sumption: 4–6 t; 1346 ≈ 4.2 [calc] | medium |
| ships_per_1000_soldiers | 50 | 45–55 | ships | 1346: 747/14,000; 1359: 446/10,000; 1415: 650/12,000 [calc] | medium |
| horses_per_ship (north) | 15 | 8–32 | horses | English records 8–20; 1303 crossings 10–32 (Wikipedia, citing Hewitt, Prestwich) | medium |
| horses_per_transport (Mediterranean) | 25 | 15–30; usciere 100 | horses | taride (Wikipedia, citing Pryor) | medium |
| time_to_requisition_fleet | 3 | 2–9 | months | Ayton & Lambert | high |
| embark_wait_for_wind | 3 | 1–8 | weeks | 1346: about 8 weeks late; 1345: 5 weeks aboard; 1340: postponed | medium |
| landing_time | 6 | 3–6 | days | 1346 (Hyland, via Wikipedia) | medium |
| mariner_wage | 3 | master 6, boy 1.5; +6d/week regard from the 1370s | d/day | Ayton & Lambert | high |
| owner_compensation | 0 before 1380; 3s 4d | 2s from 1385 | per ton per quarter | Ayton & Lambert; Clowes | high |
| merchant_ship_value | 500 | 470 with cargo | £ | Sumption; Morton (1321 claim) | medium |
| cinque_ports_service | 57 ships × 21 men × 15 days, free | rarely called after 1320 | – | Lambert; Ayton & Lambert | high |
| royal_ships_usable_england | 25 | 3 (1337) – 32 (1417) | ships | Cushway ("25–30 by tradition"); Friel; Sumption | high |
| royal_great_ship_cost | 3,800 | – | £ (Grace Dieu, 1,400 t, 1416–18) | Mary Rose Trust; Friel | medium |
| galley_build (1294) | about 200; launch in about 25 weeks | – | £; weeks | Friel, Gresham (cost [calc] from the £40 resale) | low |
| galley_crew | 200 | 176–226 | men | Genoese law 176 with 12 crossbowmen (Dotson); Venice 1492: 226 (181 oarsmen, 26 crossbowmen) (Anichenko) | high |
| galley_soldiers_long_ops | 30 | 25–40 | men | Sumption; Castilian 40 marines (Sherborne) | medium |
| galley_troops_short_hop | 200 per galley, 100 per galliot | – | men | Morton | medium |
| galley_water_days | 7 | 4–21 rationed | days | Dotson 2001 | high |
| galley_days_between_landfalls | 3–4 | – | days | Dotson 2001; Morton ("each night the galleys make for the land") | high |
| galley_operational_limit | 21 | – | days | Sumption | medium |
| sea_speed_avg | 75 | 40–100 | km/day | galleys (Dotson); ships about the same over long distances (same) | medium |
| sailing_season | Apr–Oct | to early Nov | months | Mirea (via Medievalists); Pryor ch. 4 summary | medium |
| genoese_galley_hire | 900 | – | florins/galley/month, 210 men, 25 crossbowmen, 3 months minimum | Doria contract, 1337 (Morton 2014) | high |
| genoese_galley_hire_sterling | 135 (3.9 gold) | 120–150 | £/galley/month | [calc] at 3s a florin | low |
| venetian_crossbowman_pay | 6 | – | ducats/month (1492) | Anichenko | high |
| venetian_oarsman_pay | 8–9 merchant; 12 war | – | lire/month c.1500 | Wikipedia "Venetian navy" (Lane 1973) | medium |
| french_royal_galleys | 20 + 5 galliots (1336) | 3–25 | galleys | Morton; Cushway ch. 12 (3 left after Sluys) | medium |
| venetian_war_fleet | 25–30 | peace 10; large fleets 40–50 | galleys | Crowley (HistoryNet); Dotson | medium |
| arsenal_reserve / workforce | 25–100 / 2,000 | – | galleys / men | Crowley (citing Lane, Davis); 100 is a 16th-c. figure | low |
| muda_size | 4–5 | 2–8 | galleys per convoy | Museo Galileo; Tognetti | medium |
| great_galley_cargo | 250 (15th c.) | 80 (c.1300) – 250 | t | Anichenko (citing Lane); it.wikipedia "Galea grossa" | medium |
| galley_life | 10–20 | – | years | Beirut galleys of 1499 were 11–20 (Anichenko) | medium |
| naval_battle_rate | 1 | 0.8–1.5 | per decade of naval war | about 10 named actions 1338–1427 [calc] | low |
| loser_ship_loss | 0.7 | 0.3–1.0 | share of fleet | Sluys, Winchelsea, La Rochelle, Sapienza, Gallipoli [calc] | medium |
| winner_ship_loss | 0.03 | 0–0.25 | share | the same battles; Bosporus 1352 is the exception | medium |
| raid_force | 4–12 | up to 55 galleys in theatre | galleys | Southampton 1338 (Morton) | medium |
| raids_per_bad_year | 5 | 2–8 | towns raided per year | 1338–40, 1377 lists [calc] | low |
| calais_blockade_close | 7 | – | months after the siege began | Sumption 1990 and Lambert (via Wikipedia) | medium |
| wine_exports_war_drop | −80% | −75 to −95% | Bordeaux tuns/yr | 74,053 (1335–36) → 16,577 (1336–37) | medium |
| convoy_levy | 2s | 6d–3s 4d | per tun | Sargent 1918; Gascon Rolls | high |
| insurance_peace | 2–3% | Florentine 3–4% | of cargo value | Tognetti | high |
| armed_ship_freight_premium | +25% | – | freight rate | Catalan 1275–1330 (Munro, citing Dufourcq) | medium |
| land_vs_sea_cost_bulk | 20 | 10–30 | × per ton-km | Munro; Unger [calc] | low |
| land_vs_sea_cost_cloth | 4 | 3–5 | × per ton-km | Melis 1398 (via Munro) [calc] | low |
| fleet_month_cost_1346 | 6,000 (170 gold) | 5,000–9,000 | £/month | 15,917 × about 3d [calc] | medium |

## 1. Raising fleets: arrest, service, royal ships, hire

**England arrested merchant ships.** The Kent ports study is Ayton & Lambert, *Archaeologia Cantiana* 134
(https://www.kentarchaeology.org.uk/journal/134/maritime-community-war-and-peace-kentish-ports-ships-and-mariners-1320-1400).
- Its Table 2 gives 1338: 403 ships, 13,346 mariners, 78 ports; 1342: 675 / 10,420; 1346: 747 / 15,917 / 84 ports;
  1347: 107 / 6,529; 1359: 446 / 6,149; 1373: 430 / 2,500; 1377: 250 / 4,500; 1386: 216 / 6,580.
- It records 2,214 unique ships with a combined 176,170 t, an average of 79.5 t.
- "Normally it would take between two to nine months to requisition a large fleet."
- Wages were 6d a day for masters, 3d for mariners and 1½d for boys, plus a 6d-a-week *regard* by the 1370s.
- "Until 1380 the crown did not pay shipowners."
- The authors argue that wages paid in port made requisition "not entirely detrimental."

Cushway, *Edward III and the War at Sea*, chs. 9 and 17
(https://cambridge.org/core/books/edward-iii-and-the-war-at-sea/merchant-shipping-in-english-fleets/CDB2531E371FC30FBC859F42CAE81C31):
- Average size fell from 88 tuns (1338) to 38–40 (1359, 1370), because merchants built smaller ships "primarily to
  avoid service in royal fleets."
- Edward used "almost every ship in the kingdom" for Calais and in 1359.

Sumption's essay (https://engelsbergideas.com/essays/how-seapower-shaped-the-hundred-years-war/):
- Requisitioned ships fell from 255 (1369) to 218, 194, 188, 155 and 123 (1380), with average capacity falling from
  about 70 to 55 tons.
- English sealift fell from 14,000 men (1346) to 4,000–5,000 mounted men and then under 2,000 (1380).
- Persistent requisitioning "destroyed the profitability of the English carrying trade and inhibited investment."
- Great Yarmouth had 90 "great ships" of 100–300 t in 1333 and 24 by 1347. That is a net loss of about 9% a year
  under constant requisition **[calc]**.
- Parliament complained in 1380 of arrests "before they were needed," which led to 3s 4d per ton per quarter for
  owners (Clowes, https://en.wikisource.org/wiki/Page:Royalnavyhistory01clow.djvu/327). The rate was cut to 2s in
  1385 **[unverified, snippet]**.

**The Cinque Ports** owed 57 ships × 21 men × 15 days free (Lambert,
https://www.cambridge.org/core/books/military-communities-in-late-medieval-england/naval-service-and-the-cinque-ports-13221453/5B41C3FAF124D5B1475A62B395D8E0B5).
After 1320 this was rarely called on and crews were paid wages instead.

**Royal ships.**
- Edward III owned 3 ships able to fight in 1337 (Sumption). Over 100 vessels were called king's ships in 1327–77,
  but about 25 were usable in any year (Cushway,
  https://cambridge.org/core/books/edward-iii-and-the-war-at-sea/kings-navy/5197658DDD3F6D929A5AD779848AA64E).
- Runyan counts 1,291 ship entries for 1337–60, 98% of them private (https://deremilitari.org/?p=2101).
- Henry V inherited 2 ships and had 32 by November 1417. Nineteen were sold or given away within three years of 1422
  (Friel,
  https://www.winchesterheritageopendays.org/s/The-Life-and-Death-of-Henry-Vs-Navy-in-Hampshire-Season-7.pdf).
- The Grace Dieu (about 1,400 t) cost about £3,800 (https://maryrose.org/the-grace-dieu-of-henry-v/).
- Edward I's 1294 galleys: 20 were ordered and at least 9 built; the York galley was launched in about week 25 with
  more than 240 workers (https://www.gresham.ac.uk/node/12706).

**France.**
- The Clos des Galées at Rouen dated from 1292–94. By 1336 France had 20 galleys and 5 galliots, with about 30
  galley-houses. The Clos was "never more than a flotilla": its ships were unseaworthy without notice and had no
  permanent crews (Morton, quoting French scholarship).
- Doria's contract of 25 October 1337: "900 gold florins per galley per month" for 20 galleys of 210 men each,
  25 of them crossbowmen, for at least three months; Grimaldi brought another 20 (Morton, *Southampton LHF Journal*
  23, 2014,
  https://plimsoll.southampton.gov.uk/SOTON_Documents/local_history_forum/Local_History_Forum_Journal/LHF_Journal_23_Autumn_2014_p_3-56_French_Raid_on_Southampton_1338.pdf).
- The Genoese crews mutinied over pay in 1339 (Sumption, via https://en.wikipedia.org/wiki/Battle_of_Sluys).
- At Sluys the French fleet had over 19,000 crew but only 150 men-at-arms and 500 crossbowmen.
- Castile's 1350 fleet was hired for 20,000 florins (Sumption, via https://en.wikipedia.org/wiki/Battle_of_Winchelsea).
- An English contract galley fleet cost £9,500 in 1371 (Sumption essay).

**The Mediterranean.**
- Venice kept about 10 galleys on guard in peace and 25–30 in war (Crowley,
  https://www.historynet.com/arsenal-venice-worlds-first-weapons-factory.htm). Fleets of 40–50 galleys were common
  (Dotson, https://deremilitari.org/?p=1705).
- The 1321 *Ordo galearum armatarum* let the state requisition its merchant galleys. In 1499 the captain-general took
  all the great galleys for war (Anichenko, https://hrcak.srce.hr/file/34952).
- Genoa armed private galleys in war: its 1346 Chios fleet of 29 galleys was repaid in shares of the maona
  (https://en.wikipedia.org/wiki/Maona_of_Chios_and_Phocaea). The 1295 fleet of 165 galleys and 35,000 men was a
  one-off (Dotson).
- Ottoman fleets: 140 ships including 40 galleys, carrying 18,000 foot and 700 horse, against Otranto in 1480
  (https://en.wikipedia.org/wiki/Ottoman_invasion_of_Otranto). At Zonchio in 1499 the fleet was 260 vessels, 60 of
  them light galleys (https://en.wikipedia.org/wiki/Battle_of_Zonchio). Azap oarsmen were levied at about one man
  per 20–30 households, a 16th-century rule (https://en.wikipedia.org/wiki/Azap).
- Mamluk fleets were episodic: 4–5 ships against Cyprus in 1424, 40 in 1425, 100 in 1426
  (https://en.wikipedia.org/wiki/Battle_of_Khirokitia), and 85 at Rhodes in 1444.
- The Hanse: the towns sent 48 ships (27 cogs) with 2,240 armed men in 1362, and 37 ships with 2,000 men in 1368
  (https://de.wikipedia.org/wiki/Frieden_von_Stralsund). Peace-keeping ships cost Lübeck and Stralsund over 10,000
  pounds in one year (https://de.wikipedia.org/wiki/Vitalienbrüder).

## 2. Ships, transport and embarkation

- **Cogs:** the Bremen cog (about 1380) is 23–24 m long and carried 90–130 t
  (https://en.wikipedia.org/wiki/Bremen_cog).
- **Great galleys** carried 80 t c. 1300 and 250 t in the 15th century; a convoy was 2–8 galleys.
- **Ratios:** 1346 used 747 ships of about 80 t (≈ 59,000 t) for about 14,000 men, or 4.2 t and 0.05 ships per
  soldier **[calc]**. Sumption says each man needed "between four and six tons… depending on the length of the
  passage."
- **1415:** about 650 ships carried 12,000 men (Lambert,
  https://www.southampton.ac.uk/history/news/2015/07/28-henry-v-agincourt-fleet-smaller-than-previously-believed.page),
  again about 50 ships per 1,000 men **[calc]**.
- **Horses:** northern ships took 8–20, or 10–32 on short crossings; taride took 15–30
  (https://en.wikipedia.org/wiki/Medieval_horse_transports). So 100 horses need about 5–10 ships **[calc]**.
- **Venice in 1202** had 450 transports and 50 galleys ready for a planned 33,500 men and 4,500 horses, after a year
  of preparation (https://en.wikipedia.org/wiki/Fourth_Crusade).
- **Delays:** in 1346 the muster slipped from 1 March to 15 May and the fleet sailed about 11 July
  (https://en.wikipedia.org/wiki/Crécy_campaign). In 1345 men and horses spent five weeks aboard; Derby's 151 ships
  sheltered at Falmouth for weeks (https://en.wikipedia.org/wiki/Hundred_Years%27_War,_1345%E2%80%931347). Unloading,
  organising and foraging after the 1346 landing took 6 days.
- **Storms:** 25 ships were wrecked with Arundel in December 1379 (Clowes p. 327). A Venetian fleet that wintered in
  the Crimea in 1296 lost nearly half its ships (Mirea, https://www.medievalists.net/2025/03/black-sea-winter/).
  The Ottomans lost almost a third of their 1499 fleet, mostly to weather.

## 3. Speed, season and galley endurance

- Dotson: "A galley could, on average, make about 75 kilometers per day." Galleys "rarely remained at sea for more
  than three or four days." Water lasted about a week, or almost three weeks on short rations. He finds "surprisingly
  little difference in the average performance of ships and galleys over long distances."
- Dotson again: continuous blockade "was outside the technical capacity of galley fleets."
- Sumption: galleys could carry about 30 soldiers and stay operational about three weeks.
- Morton: "Each night the galleys make for the land, whereas the sailing ships keep to the main."
- Season: medieval rules ran from April to October, into early November. Genoese statutes banned Black Sea sailing in
  winter (Mirea). Commercial shipping avoided winter, naval war was "normally suspended," and the season lengthened
  from the 13th to the 15th century (Pryor, ch. 4 summary,
  https://www.cambridge.org/core/books/geography-technology-and-war/navigation-the-routes-and-their-implications/62CBFE8056B989F19A2B2F5D294B2764).
- Mude timings: the Flanders galleys left in March or April and took about 8 months for the round trip. The
  Alexandria galleys left in late August and returned in November
  (https://mostre.museogalileo.it/framauro/en/historical-context/venice-in-the-era-of-fra-mauro/the-trade-routes.html).
- England nonetheless sent fleets in winter (1374–75, 1378–79).

## 4. Carriage by sea against land

Munro, *Low Countries' export trade* (1999, https://mpra.ub.uni-muenchen.de/10924/1/MPRA_paper_10924.pdf):
- The textbook view is that overland carriage "could effectively double commodity prices for bulk goods within
  50–70 km."
- In 1398, Wervik cloth from Bruges to Barcelona cost 15% of its price by sea and 22% by land (Melis).
- Shipping Danzig grain to Bruges was about 50% of the landed price c. 1400 (Unger, p. 169).

My arithmetic:
- Doubling the price of grain takes about 60 km by land but about 1,500 km by sea, so land costs 20–30× sea per
  ton-km for bulk goods **[calc]**.
- For valuable cloth, where the sea route was about 2.5× the land distance, the ratio is only about 4× **[calc]**.
- Bordeaux–England wine freight of 10s–£1 a tun over about 1,000 km (Sargent, BHO) gives 0.12–0.24d per ton-km
  **[calc]**.
- Kohn's figures (via https://1632.org/1632tech/transportation-cost-faq/: +0.4% of value per mile overland for grain
  in 1321, +10% for Gascon wine to England) fit a ratio of about 10–30.

## 5. Naval battle

- **Sluys 1340:** the French had 202–213 ships (6 galleys, 7 royal ships, 22 barges, 167 merchantmen), chained
  together in harbour. 166 were captured and 24 sunk or burnt. The English attacked in threes (two archer ships to
  one of men-at-arms), grappled and boarded. Deaths are a chronicle figure: 16,000–20,000 French against 400–600
  English (Rodger, Sumption, Cushway via https://en.wikipedia.org/wiki/Battle_of_Sluys).
- **Winchelsea 1350:** about 50 English ships against 40–47 Castilian. 14–26 were captured; the English lost at least
  2. The fight was decided by grappling and boarding, with crossbows from taller hulls.
- **La Rochelle 1372:** 12–22 Castilian galleys against about 20 English ships. The English fleet was lost after the
  ebb grounded it and fire did the rest. About 800 died, about 160 were taken, and a pay chest of £12,000 (or
  £20,000) was lost (Sherborne, Sumption via https://en.wikipedia.org/wiki/Battle_of_La_Rochelle).
- **Venice and Genoa:** at the Bosporus in 1352 it was 60–64 galleys against 89–90, with losses of 16 against 23.
  At Sapienza in 1354, 35 Genoese took all 36 Venetian galleys, killed about 4,000 and captured 5,400. At Chioggia
  in 1380 the Genoese surrendered 4,000 men and 17 galleys after a blockade (Nicol; Lane via Wikipedia).
- **Gallipoli 1416:** 10 Venetian galleys against 32 Ottoman. Venice captured 6 galleys and 9 galliots and took
  1,100 prisoners, for 12 dead of its own; it was decided by boarding the flagship.
- **Zonchio 1499:** decided by grappling and fire.
- **Pattern:** naval battles happened where fleets were tied to a harbour or a blockade. Sumption: they "generally
  came about as a result of attempts to break into or out of a blockaded port," and fleets "hardly ever succeeded"
  in intercepting each other.
- **Losses:** losers lost 30–100% of their ships, mostly captured and not sunk. Winners lost a few percent
  **[calc]**.

## 6. Blockade, raids, piracy, convoys

**Blockade.**
- At Calais in 1346–47, over 1,000 tons got in during March and April 1347. The English closed the harbour only
  after building a fort on the sand spit in late April. Relief convoys failed from May to July, and the town fell on
  3 August, 11 months into the siege (Sumption; Lambert via
  https://en.wikipedia.org/wiki/Siege_of_Calais_(1346%E2%80%931347)).
- Chioggia fell to a blockade by land and sea.

**Raids.**
- In 1338 France had about 55 galleys and 11,000 men in the Channel. The Southampton raid of October 1338 was by
  4–12 galleys by Morton's reconstruction (50 in the chronicles). It burnt the suburbs and ships and lasted about a
  day. The 1339 attempt was driven off.
- Portsmouth was burnt in March 1338 except its church and hospital (Morton).
- In 1377 Rye, Lewes, Folkestone, Portsmouth, Dartmouth and Plymouth were burnt, and the Isle of Wight paid 1,000
  marks (Clowes p. 321).
- At Winchelsea, 385 of 802 plots were waste by 1366 (https://en.wikipedia.org/wiki/Winchelsea).
- English counter-raids: at Boulogne in 1340, 18 galleys and 24 ships were destroyed; more than 100 Norman ships
  were taken or burnt in 1346.
- Sumption: raids "achieved little of real strategic value."

**Piracy.**
- Genoa had about 750–800 reprisal cases between 1200 and 1410; grants were restricted after 1350 (Tai,
  http://webdoc.sub.gwdg.de/ebook/p/2005/history_cooperative/www.historycooperative.org/proceedings/seascapes/tai.html).
- Arming merchant ships raised freight by 25%, and Sicilian freight rates doubled over the 14th century (Munro).
- Southampton's 1321 claim was £8,000 for 17 ships, or £470 each.
- In 1387 Arundel took 68 ships with 8,000–9,000 tuns of wine
  (https://en.wikipedia.org/wiki/Battle_of_Margate).
- The Victual Brothers numbered 1,500–2,000 men in the 1390s.
- Wenyngton's 1449 capture of about 100 Bay-fleet ships **[unverified]**.
- Wartime insurance rates **[unverified]**.

**Convoys.**
- Bordeaux wine exports: 102,724 tuns (1308–09), 74,053 (1335–36), 16,577 (1336–37), 5,923 in 74 ships (1348–49),
  and a peak of 43,869 in the 1360s
  (https://janeanson.com/pirates-plague-and-pillaging-anglo-bordeaux-wine-trade-in-the-middle-ages, a popular page
  matching James's series).
- Convoy levies were 12d per sack and 6d per tun in 1340 and 2s per tun in 1347, 1360 and 1371–72. In 1350 the levy
  bought "no protection" and the Commons asked for refunds (Sargent, https://www.british-history.ac.uk/node/26126;
  https://gasconrolls.org/edition/calendars/C61_62/document.html).
- Venetian Flanders galleys made only 24 voyages from 1332 to 1400 (35% of years) and none in the war years (Munro,
  citing Tenenti and Vivanti).
- Insurance on the mude was 2–3% (Tognetti,
  https://iris.unica.it/retrieve/e2f56ed5-453c-3eaf-e053-3a05fe0a5d97/Tognetti-Galeras%20estatales.pdf).

## 7. What a fleet cost against revenue

All rows below are **[calc]**:
- The 1346 fleet: 15,917 mariners at about 3d a day is about £200 a day, or £6,000 a month (170 gold). Owners were
  not yet paid.
- At 1380 rates, 59,000 t would add 3s 4d per ton per quarter, about £3,300 a month.
- England's war revenue was about £180,000–200,000 a year (`economy_lords_military.md`), or about £15,500 a month.
  A full 1346-scale arrest therefore cost about 40% of it while held, which is why fleets were released soon after
  landing.
- The planned army of 1341 (13,000 soldiers and 12,000 sailors for 40 days, £25,000) puts sailors at about a quarter
  of an expedition's cost.
- Twenty hired Genoese galleys cost about £2,700 a month (77 gold), the price of about 2.5 indentured regiments.

## Gaps

These figures were not found and are needed:
- Galley build cost in the 14th century.
- Ottoman and Mamluk costs.
- Hanse and English loss claims for piracy.
- Wartime insurance premiums.
- Tons per horse.
- Embarkation rate per port per day.
- A measured rate of shipwreck per voyage.

The design treats these as tunable and low-confidence.
