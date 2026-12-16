# The sea: fleets, transport, supply, blockade, piracy, raids and naval battle (c. 1300–1500)

Scope: numbers for `docs/design/sea.md`. England and France in the Channel are the reference for the north; Venice,
Genoa, the Ottomans and the Mamluks for the Mediterranean.

Legend:
- "Read" means the figure was read on the cited page during this research. Many such pages are Wikipedia or Cambridge
  Core chapter summaries; the scholar they quote is named.
- **[unverified]** means memory or a search snippet only.
- **[calc]** is my arithmetic.

Money: £1 = 240d; a daily rate in pence ÷ 8 = £ per month. 1 gold = £35 of 1340. A florin or ducat is taken as
about 3s sterling c. 1340 **[unverified]**.

## Parameters for the game

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| ships_arrested_major_expedition | 750 | 400–850 | ships | 1338: 403; 1342: 675; 1346: 747; Calais 853 (Ayton & Lambert T2; Lambert 2011) | high |
| mariners_major_expedition | 16,000 | 6,000–24,000 | men | 1346: 15,917; 1359: 6,149; Calais 24,000 (same) | high |
| avg_arrested_ship_tons | 80 | 88 (1338) → 38–40 (1359–70) | tuns | 2,214 ships, 176,170 t (Ayton & Lambert); Cushway ch. 9 | high |
| crew_per_ship / tons_per_mariner | 24 / 3.3 | 14–33 / 3–4 | men / t | Ayton & Lambert T9; the ratio's direction is inferred | medium |
| tons_per_soldier (with horses) | 4 | 3–6 | t | Sumption 4–6; 1346 ≈ 4.2 [calc] | medium |
| ships_per_1000_soldiers | 50 | 45–55 | ships | 1346, 1359, 1415 [calc] | medium |
| horses_per_ship | 15 (north); 25 (taride) | 8–32; usciere 100 | horses | Wikipedia "Medieval horse transports" (Hewitt, Pryor) | medium |
| time_to_requisition | 3 | 2–9 | months | Ayton & Lambert | high |
| wait_for_wind_at_muster | 3 | 1–8 | weeks | 1340, 1345, 1346 | medium |
| landing_time | 6 | 3–6 | days | 1346 (Hyland) | medium |
| mariner_wage | 3 (master 6, boy 1.5) | +6d/week regard from the 1370s | d/day | Ayton & Lambert | high |
| owner_compensation | 0 before 1380; then 3s 4d | 2s from 1385 [unverified] | per ton per quarter | Ayton & Lambert; Clowes | high |
| merchant_ship_value | 500 | 470 with cargo | £ | Sumption; Morton | medium |
| cinque_ports_service | 57 ships × 21 men × 15 days, free | rarely called after 1320 | – | Lambert | high |
| royal_ships_usable (England) | 25 | 3 (1337) – 32 (1417) | ships | Cushway; Friel; Sumption | high |
| great_ship_cost | 3,800 | – | £ (Grace Dieu, 1,400 t, 1416–18) | Mary Rose Trust | medium |
| galley_build | 200; about 25 weeks | – | £; time | 1294 galleys (Friel) [calc from resale] | low |
| galley_crew | 200 | 176–226 | men | Genoese law 176; Venice 1492: 226 | high |
| galley_soldiers | 30 (long ops); 200 (Channel hop) | 25–40 | men | Sumption; Morton | medium |
| galley_water / landfall | 7 / 3–4 | 4–21 | days | Dotson 2001 | high |
| sea_speed_avg | 75 | 40–100 | km/day | Dotson (galleys; ships similar) | medium |
| sailing_season | Apr–Oct | to early Nov | months | Mirea; Pryor | medium |
| genoese_galley_hire | 900 fl (≈ £135, 3.9 gold) | – | per galley-month, 210 men | Doria 1337 (Morton) [£: calc] | high (fl) |
| venetian_pay | crossbowman 6 ducats; oarsman 8–12 lire | – | per month | Anichenko; Lane via Wikipedia | medium |
| french_royal_galleys | 20 + 5 galliots (1336) | 3–25 | galleys | Morton; Cushway | medium |
| venetian_galleys_in_service | 10 peace; 25–30 war | 40–50 big fleets | galleys | Crowley; Dotson | medium |
| muda_size / great_galley_cargo | 4–5 / 250 | 2–8 / 80–250 | galleys / t | Museo Galileo; Anichenko | medium |
| galley_life | 10–20 | – | years | Anichenko | medium |
| naval_battle_rate | 1 | 0.8–1.5 | per decade of naval war | about 10 actions 1338–1427 [calc] | low |
| loser_ship_loss / winner | 0.7 / 0.03 | 0.3–1.0 / 0–0.25 | share of fleet | 6 battles [calc] | medium |
| raid_force | 4–12 | up to 55 in theatre | galleys | Southampton 1338 (Morton) | medium |
| raids_per_bad_year | 5 | 2–8 | towns raided | 1338–40, 1377 [calc] | low |
| wine_exports_war_drop | −80% | −75 to −95% | Bordeaux tuns | 1335–37 series | medium |
| convoy_levy | 2s | 6d–3s 4d | per tun | Sargent; Gascon Rolls | high |
| insurance_peace / arming premium | 2–3% / +25% freight | – | – | Tognetti; Munro | medium |
| land_vs_sea_cost | 20 (bulk); 4 (cloth) | 10–30; 3–5 | × per ton-km | Munro, Unger, Melis [calc] | low |
| fleet_month_cost_1346 | £6,000 (170 gold) | 5,000–9,000 | per month | 15,917 × 3d [calc] | medium |

## 1. Raising fleets

**English arrests.** Source: Ayton & Lambert, *Archaeologia Cantiana* 134
(https://www.kentarchaeology.org.uk/journal/134/maritime-community-war-and-peace-kentish-ports-ships-and-mariners-1320-1400).
- Table 2 lists each fleet's ships, mariners and ports: 1346 drew 747 ships and 15,917 men from 84 ports.
- "Normally it would take between two to nine months to requisition a large fleet."
- Wages were 6d, 3d and 1½d a day. "Until 1380 the crown did not pay shipowners." The authors argue wages made
  requisition "not entirely detrimental."

Cushway
(https://cambridge.org/core/books/edward-iii-and-the-war-at-sea/merchant-shipping-in-english-fleets/CDB2531E371FC30FBC859F42CAE81C31):
- Edward used "almost every ship in the kingdom."
- Average size fell from 88 to 38–40 tuns because merchants built smaller ships "primarily to avoid service in royal
  fleets."

Sumption (https://engelsbergideas.com/essays/how-seapower-shaped-the-hundred-years-war/):
- Requisitions fell from 255 ships (1369) to 123 (1380). Average size fell from 70 to 55 t.
- Sealift fell from 14,000 men (1346) to under 2,000 (1380).
- Requisition "destroyed the profitability of the English carrying trade."
- Great Yarmouth had 90 great ships in 1333 and 24 in 1347, a net loss of about 9% a year **[calc]**.

Parliament complained in 1380 of arrests "before they were needed," which brought the first payment to owners
(Clowes, https://en.wikisource.org/wiki/Page:Royalnavyhistory01clow.djvu/327).

**Service and royal ships.**
- The Cinque Ports' free 15-day service had lapsed into paid service by the 1320s (Lambert,
  https://www.cambridge.org/core/books/military-communities-in-late-medieval-england/naval-service-and-the-cinque-ports-13221453/5B41C3FAF124D5B1475A62B395D8E0B5).
- Edward III had 3 fighting ships in 1337. Over 100 ships were called king's ships in 1327–77, but about 25 were
  usable in any year (Cushway,
  https://cambridge.org/core/books/edward-iii-and-the-war-at-sea/kings-navy/5197658DDD3F6D929A5AD779848AA64E).
- Of 1,291 ship entries for 1337–60, 98% were private (Runyan, https://deremilitari.org/?p=2101).
- Henry V had 2 ships at his accession and 32 by 1417. Nineteen were sold within three years of his death (Friel,
  https://www.winchesterheritageopendays.org/s/The-Life-and-Death-of-Henry-Vs-Navy-in-Hampshire-Season-7.pdf).

**France and hired galleys.**
- The Clos des Galées at Rouen (from 1292–94) held 20 galleys and 5 galliots in 1336. It was "never more than a
  flotilla," with ships "unseaworthy without advance warning" and no permanent crews.
- In 1337 Doria hired out 20 galleys at "900 gold florins per galley per month," each with 210 men and 25
  crossbowmen, for at least three months (Morton, 2014,
  https://plimsoll.southampton.gov.uk/SOTON_Documents/local_history_forum/Local_History_Forum_Journal/LHF_Journal_23_Autumn_2014_p_3-56_French_Raid_on_Southampton_1338.pdf).
- The Genoese mutinied over pay in 1339. At Sluys the French fleet had over 19,000 crew but 150 men-at-arms and 500
  crossbowmen (Sumption, via https://en.wikipedia.org/wiki/Battle_of_Sluys).

**The Mediterranean and the Hanse.**
- Venice:
  - About 10 galleys were on guard in peace and 25–30 in war (Crowley,
    https://www.historynet.com/arsenal-venice-worlds-first-weapons-factory.htm).
  - Fleets of 40–50 galleys were common (Dotson, https://deremilitari.org/?p=1705).
  - From 1321 the state could requisition its merchant galleys, and in 1499 it took all of them (Anichenko,
    https://hrcak.srce.hr/file/34952).
- Genoa armed private galleys and repaid the 1346 Chios fleet of 29 galleys with shares in the maona
  (https://en.wikipedia.org/wiki/Maona_of_Chios_and_Phocaea).
- The Ottomans sent 140 ships, including 40 galleys, with 18,000 foot and 700 horse to Otranto in 1480. Their 1499
  fleet was 260 vessels (https://en.wikipedia.org/wiki/Battle_of_Zonchio).
- The Mamluks sent 4–5 ships against Cyprus in 1424, 40 in 1425 and 100 in 1426
  (https://en.wikipedia.org/wiki/Battle_of_Khirokitia).
- The Hanse towns sent 48 ships with 2,240 men in 1362 and 37 ships with 2,000 men in 1368
  (https://de.wikipedia.org/wiki/Frieden_von_Stralsund).

## 2. Transport, speed and season

**Ratios.**
- 1346: about 59,000 t (747 ships of about 80 t) carried about 14,000 men, or 4.2 t per soldier **[calc]**.
- Sumption: each man needed "between four and six tons… depending on the length of the passage."
- 1415: about 650 ships carried 12,000 men (Lambert,
  https://www.southampton.ac.uk/history/news/2015/07/28-henry-v-agincourt-fleet-smaller-than-previously-believed.page).
- Northern ships carried 8–32 horses and taride 15–30
  (https://en.wikipedia.org/wiki/Medieval_horse_transports), so 100 horses need 5–10 ships **[calc]**.

**Delays.**
- In 1346 the muster slipped from 1 March to 15 May; the fleet sailed about 11 July and needed 6 days to land
  (https://en.wikipedia.org/wiki/Crécy_campaign).
- In 1345 men and horses waited five weeks aboard.

**Storms.**
- 25 ships were lost with Arundel in December 1379.
- A Venetian fleet that wintered in the Crimea in 1296 lost nearly half its ships (Mirea,
  https://www.medievalists.net/2025/03/black-sea-winter/).
- The Ottomans lost almost a third of their 1499 fleet, mostly to weather.

**Speed and endurance.** Dotson:
- "A galley could, on average, make about 75 kilometers per day."
- Galleys "rarely remained at sea for more than three or four days," with water for about a week.
- There was "surprisingly little difference in the average performance of ships and galleys over long distances."
- Continuous blockade "was outside the technical capacity of galley fleets."

Sumption: a galley carried about 30 soldiers and could stay operational about three weeks.

**Season.**
- The legal season ran from April to October, into early November (Mirea).
- Commercial shipping avoided winter, and naval war was "normally suspended"; the season lengthened between the 13th
  and 15th centuries (Pryor, ch. 4 summary,
  https://www.cambridge.org/core/books/geography-technology-and-war/navigation-the-routes-and-their-implications/62CBFE8056B989F19A2B2F5D294B2764).
- England nonetheless sent fleets in the winters of 1374–75 and 1378–79.

## 3. Sea against land

Munro (https://mpra.ub.uni-muenchen.de/10924/1/MPRA_paper_10924.pdf):
- Overland carriage "could effectively double commodity prices for bulk goods within 50–70 km."
- Shipping Danzig grain to Bruges cost about 50% of its landed price (Unger).
- Cloth from Bruges to Barcelona cost 15% of its price by sea and 22% by land (Melis, 1398).

My arithmetic gives land 20–30× sea per ton-km for bulk and about 4× for cloth **[calc]**. Wine freight from
Bordeaux, 10s–£1 a tun (Sargent, https://www.british-history.ac.uk/node/26126), is about 0.1–0.25d per ton-km
**[calc]**.

## 4. Naval battle

- **Sluys 1340:** about 213 French ships, chained together in harbour; 166 were captured and 24 sunk. The English
  attacked with archer ships flanking ships of men-at-arms. The deaths, 16,000–20,000 against 400–600, are a
  chronicle figure (Rodger, Sumption, Cushway via Wikipedia).
- **Winchelsea 1350:** about 50 English ships against 40–47 Castilian; 14–26 Castilian ships were taken.
- **La Rochelle 1372:** 12–22 Castilian galleys destroyed about 20 English ships, grounded on the ebb and burned;
  about 800 died and a £12,000 pay chest was lost (Sherborne via https://en.wikipedia.org/wiki/Battle_of_La_Rochelle).
- **Sapienza 1354:** 35 Genoese galleys took all 36 Venetian ones, with 4,000 killed and 5,400 captured.
- **Chioggia 1380:** the Genoese surrendered 4,000 men and 17 galleys after a blockade.
- **Gallipoli 1416:** 10 Venetian galleys took 15 of 32 Ottoman vessels for 12 dead.
- All were decided by boarding, grappling and fire.
- Sumption: battles "generally came about as a result of attempts to break into or out of a blockaded port," and
  fleets "hardly ever succeeded" in intercepting each other.

## 5. Blockade, raids, piracy, convoys

**Calais 1346–47.** Over 1,000 tons got in during March and April 1347. The harbour was shut only after the English
built a fort on the spit in late April. Relief convoys failed from May to July, and the town fell on 3 August
(https://en.wikipedia.org/wiki/Siege_of_Calais_(1346%E2%80%931347)).

**Raids.**
- Southampton, October 1338: 4–12 galleys by Morton's count (50 in the chronicles). They burnt the suburbs and the
  ships in about a day. A second attempt in 1339 was driven off.
- Portsmouth was burnt in March 1338.
- In 1377 six towns were burnt and the Isle of Wight paid 1,000 marks (Clowes,
  https://en.wikisource.org/wiki/Page:Royalnavyhistory01clow.djvu/321).
- At Winchelsea, 385 of 802 plots were waste by 1366.
- English raids answered: 18 galleys and 24 ships destroyed at Boulogne in 1340, and over 100 Norman ships taken or
  burnt in 1346.
- Sumption: raids "achieved little of real strategic value."

**Piracy.**
- Genoa recorded 750–800 reprisal cases between 1200 and 1410 (Tai,
  http://webdoc.sub.gwdg.de/ebook/p/2005/history_cooperative/www.historycooperative.org/proceedings/seascapes/tai.html).
- Arming merchant ships added 25% to freight (Munro).
- Southampton claimed £470 for each ship burnt in 1321.
- In 1387 Arundel took 68 ships carrying 8,000–9,000 tuns of wine.
- The Victual Brothers were 1,500–2,000 strong in the 1390s.
- Wartime insurance premiums **[unverified]**.

**Convoys and trade.**
- Bordeaux wine exports, in tuns: 102,724 (1308–09), 74,053 (1335–36), 16,577 (1336–37), 5,923 in 74 ships (1348–49)
  (https://janeanson.com/pirates-plague-and-pillaging-anglo-bordeaux-wine-trade-in-the-middle-ages, which matches
  James's series).
- The convoy levy was 2s a tun. In 1350 it bought "no protection" (Sargent).
- Venetian Flanders galleys sailed in only 35% of years from 1332 to 1400, and in none of the war years (Munro).
- Insurance on the mude was 2–3% (Tognetti,
  https://iris.unica.it/retrieve/e2f56ed5-453c-3eaf-e053-3a05fe0a5d97/Tognetti-Galeras%20estatales.pdf).

## 6. A fleet-month against revenue

All rows are **[calc]**:
- The 1346 fleet cost about £6,000 a month in wages (170 gold): 15,917 men at about 3d a day.
- England's war revenue was about £15,500 a month (`economy_lords_military.md`), so a full arrest cost about 40% of
  it while held. That is why fleets went home soon after landing.
- The 1380 owners' rate would add about £3,300 a month on 59,000 t.
- Twenty Genoese galleys cost about £2,700 a month (77 gold), or about 2.5 indentured regiments.
- In the planned army of 1341 (£25,000 for 40 days), sailors were about a quarter of the cost.

## Gaps

Not found: galley build cost after 1300, Ottoman and Mamluk costs, piracy loss claims, wartime insurance, tons per
horse, embarkation per day, and a measured rate of shipwreck per voyage. Treat these as tunable.
