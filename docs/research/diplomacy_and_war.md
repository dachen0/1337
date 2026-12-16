# Diplomacy and war, c. 1300–1500: rates, sizes and patterns

Research notes for calibrating war, peace, truces, alliances and dynastic diplomacy. Figures were checked in the sources listed unless marked **[unverified]** (from memory, a search snippet or a secondary summary I could not open). **[calc]** marks my own arithmetic or tabulation. I tabulated Peter Brecke's Conflict Catalog myself (Europe = Brecke regions 3 and 4 for 1400–1499; his separate pre-1400 European file for 1300–1399). The scripts are not kept. Revenue figures for comparison come from `economy_lords_military.md`.

## Parameters for the game

| parameter | suggested value | plausible range | unit | source | conf. |
|---|---|---|---|---|---|
| `interstate_war_starts_europe` | 2.0 | 1.2–2.5 | new interstate conflicts per year, all Europe | Brecke 1400s: 206 in 100 yrs; 1300s file: 132 [calc] | medium |
| `wars_per_decade_major` | 2.0 | 1.2–5 | interstate conflicts entered per state per decade | Brecke 1400s, 10 major powers [calc] | medium |
| `wars_per_decade_minor` | 0.4 | 0.1–0.9 | same | Brecke 1400s [calc] | medium-low |
| `share_years_at_war_major` | 0.65 | 0.5–0.9 | share of years with any war | Wood & Baltzly 1916; Brecke [calc] | medium |
| `share_years_at_war_minor` | 0.15 | 0.05–0.35 | same | Brecke [calc] | medium-low |
| `war_length` (end year − start year) | 0: 0.34, 1: 0.20, 2–4: 0.26, 5–9: 0.12, 10+: 0.09 | mean 3.1, median 1 | share of interstate conflicts | Brecke 1400s, n = 206 [calc] | medium |
| `campaign_start_apr_sep` | 0.69 | 0.6–0.8 | share of conflicts starting April–September | Brecke 1400–1599, n = 108 with month [calc] | medium |
| `peace_outcome` (major wars) | status quo 0.30, territory 0.45, payment 0.25, dynastic or marriage clause 0.25 | ±0.10 each; outcomes overlap | share of war endings | my tabulation of 38 wars, 1337–1500 [calc][unverified] | low |
| `status_quo_share_all_conflicts` | 0.6 | 0.45–0.7 | share | inference: most conflicts are one-year episodes [calc] | low |
| `territory_transferred` | 1–3 provinces (≈5–15% of loser) | up to ⅓ (Brétigny) | per war with a transfer | tabulation [calc] | low |
| `state_absorbed_per_major_war` | 0.10 | 0.05–0.15 | probability | tabulation [calc] | low |
| `truce_initial_term` | 2 | 0.75–5; long truces 10–28 | years | HYW truces, Holt 1283, Lodi | medium |
| `truce_breach_hazard` | 0.08 | 0.05–0.15 | per truce-year | 7 breaches in ≈77 truce-years, 10 truces [calc] | low |
| `truce_renewal_at_expiry` | 0.7 | 0.5–0.9 | probability | Truce of Calais renewed about 7 times, then lapsed [calc] | low |
| `subsidy_paid_share` | 0.4 | 0.2–0.75 | share of promised alliance money actually paid | Edward III's allies 1337–39 (Sumption) | medium-low |
| `royal_marriage_ruling_house` | 0.85 | 0.65–1.0 | share of kings' marriages to ruling houses | 27 of 31 marriages, England, France, Castile 1327–1500 [calc][unverified] | medium-low |
| `betrothal_age` / `bride_handover_age` | 0–12 / 12 | betrothal 3–12 typical | years | Skorka 2025 | medium |
| `dowry_great_house` | 0.3 | 0.1–0.6 | × giver's annual revenue | Isabella of Valois [calc] | low |
| `kinship_war_effect` | −0.095 | −0.05 to −0.12 | change in annual war probability, connected vs disconnected rival pair | Benzell & Cooke 2021 | medium |
| `rival_pair_war_freq` / `other_pair` | 0.24 / 0.04 | 0.15–0.29 / 0.02–0.08 | share of years at war, great-power pairs 1495–1918 | Benzell & Cooke, App. Table 11 | high (later period) |
| `succession_war_share` | 0.11 of conflicts, 0.18 of conflict-years | 0.07–0.25 | share | Brecke 1400s labels [calc] | medium |
| `deposition_per_reign` | 0.16 primogeniture, 0.49 elective, 0.57 agnatic seniority | – | share of monarchs | Kokkonen & Sundell 2014, Table 1 | high |
| `ransom_noble` | 1.0 | 0.5–2 | × captive's annual income | chivalric norm (Ambühl, via Green) | medium |
| `ransom_split` | superior ⅓, crown ⅑, upkeep ⅕ of ransom | – | shares | Ambühl, via Green | medium-high |
| `ransom_king` | 1.5 | 1–2 (≈5 for John II against English revenue) | × captive state's annual revenue | John II [calc] | medium |
| `ransom_king_paid_share` | 0.3 | 0.15–0.45 | share actually paid, over ~10 years | John II, David II, James I [calc] | medium |
| `polities_europe` | 200 (1300), 263 (1490) | 200–500 | independent units | van Zanden via Dincecco & Onorato; Abramson via Cederman et al. | medium |
| `polity_death_rate` | 0.003 | 0.002–0.005 | per independent polity per year | list for 1337–1500 [calc] | low |
| `envoy_speed` | 35–50; relays 150 | 30–60 | km/day | Reyerson via Dincecco & Onorato; Kittler 2025; economy doc | medium |
| `negotiation_time` | truce 1–2 months; ratified peace or league 5–12 months | 1 week–2 years | time | Tours 1444, Acre 1283, Lodi 1454–55 | low-medium |

## 1. War frequency and length

**Long series.** Wood and Baltzly (1916) counted war years per half-century, counting the first and last year of each war as half a year. England: 1300–50 39.5/50, 1350–1400 25.5, 1400–50 38, 1450–1500 19 (65% of years in the 14th century, 57% in the 15th). France: 18, 25, 35.5 and 17 (43% and 52.5%). Spain was at war in 76% of years in 1450–1500. All nations averaged 48% war years over 1450–1900. They note that the Hundred Years' War had so many breaks that about 40% of its years were peaceful. Levy's catalogue of great-power wars (via Tilly, Table 3.1) has 34 wars in the 16th century, with such a war under way in 95% of years. Tilly prints an average duration of 1.6 years, which seems too short for Levy's list **[unverified]**.

**Brecke, Europe** [calc]. In the 1400s, 304 conflicts with ≥32 deaths began: 206 interstate and 98 internal (3.0 per year in all). The 1300s file has 267, half of them internal, but is plainly less complete. Interstate conflicts entered per decade, 1400s: Ottomans 4.9, Muscovy 4.0, Hungary 2.6, Emperor/Austria 2.4, Venice 2.1, Lithuania 2.1, France 2.0, Poland 1.7, Milan 1.6, England 1.3, Castile 1.2. Minor states: Florence 1.1, Genoa 0.9, Scotland 0.6, Bosnia 0.5, Portugal 0.3, Savoy 0.3, Brittany 0.2. Share of years with any conflict, counted the same way: Ottomans 0.88, England 0.84, Venice 0.77, Hungary 0.71, France 0.67, Muscovy 0.67, Castile 0.61, Milan 0.55, Denmark 0.55, Naples 0.41, Aragon 0.31, Scotland 0.09, Portugal 0.06. Three quarters (227/304) had only two actors.

**Length.** Of the 206 interstate conflicts of the 1400s, 34% ended in the calendar year they began and 20% in the next year. A further 26% lasted 2–4 years, 12% 5–9 years and 9% ten years or more. The mean (end year − start year) is 3.1; the median is 1 [calc]. In the 1300s file, 56% ended in their first year.

**Pauses.** Of the conflicts whose start month is known, 69% began between April and September (n = 108, 1400–1599; 50% if starts were spread evenly) [calc]. Long wars came in episodes. For England, Wood and Baltzly split the Anglo-French war of 1337–1453 into 13 episodes of 1–16 years (median 3) [calc], separated by truces (§3). Fighting often went on in outlying theatres during a truce: Brittany and Gascony during the Truce of Calais, 1347–55. A war-year is therefore not a campaign-year. Brecke codes 1415–44 as one conflict, while Wood and Baltzly split the war at the truces. That coding choice explains most of the gap between their figures for England.

## 2. How wars ended

There is no outcome dataset before 1490. Cederman et al. (2023) find, for 1490–1790, that "a large majority" of territorial gains from war were written into peace treaties. Peaceful gains (marriage, inheritance, purchase) were smaller and came with autonomy clauses. France gained "somewhat more" territory peacefully than through war in 1490–1790. Small states died mostly in wartime; large states died more often in peacetime, through dynastic unions.

**My tabulation** of 38 major wars or war phases, 1337–1500, compiled from standard accounts and not checked one by one **[calc][unverified]**:
- About 45% ended with a transfer of territory, de jure or de facto. Examples: Brétigny 1360 (a third of western France), Zadar 1358 (Dalmatia), Ferrara 1428 (Bergamo, Brescia), Thorn 1466 (Royal Prussia), Constantinople 1479 (Negroponte and Albanian towns), Bagnolo 1484 (Polesine), the Muscovite–Lithuanian peace of 1494, and the French conquest of Normandy and Gascony in 1449–53 without a treaty.
- About 25% included a payment: a ransom (1357, 1360), an indemnity (Thorn 1411), a pension (Picquigny 1475) or tribute (Venice to the Ottomans in 1479; Granada's parias to Castile).
- About 25% had a dynastic or marriage clause: Almazán 1375, Troyes 1420, Tours 1444, Alcáçovas 1479, Arras 1482, Lithuania–Muscovy 1494.
- About 30% returned to the status quo: the Anglo-Scottish truces, the Pazzi War, the Italian War of 1494–98.

Whole states were absorbed in about 10% of these wars: Byzantium, Novgorod, Granada, and Brittany (by marriage after defeat). Transfers were usually one to three provinces and rarely more than a third of the loser's land. Most of Brecke's one-season conflicts probably ended with no change (an inference, not counted).

**Consolidation.** Of about 45 cases in which a polity of game size lost its independence between 1337 and 1500, about 22 were conquests: Balkan and Anatolian states (Hamid and Germiyan excepted), Novgorod, Tver, Padua, Verona, Aquileia, Granada. About 14 were inheritance, marriage or bequest: Flanders 1384, Sicily 1409, Brabant 1430, Provence 1481, Tyrol 1363, Germiyan 1429, Poland–Lithuania 1386, Kalmar 1397, Castile–Aragon 1479. About 6 were purchases or pledges: Dauphiné 1349, Montpellier 1349, Hamid 1374, Pisa 1405, Luxembourg 1443, Roussillon 1462. About 4 were mixed: Hainaut–Holland 1433, Burgundy 1477, Brittany 1491, Cyprus 1489 **[calc][unverified]**. In the Latin west, legal routes outnumber conquest by about 2.5 to 1. In the Balkans, Anatolia and Russia, conquest dominates.

## 3. Truces and treaties

Peace treaties were rare; serial truces were the normal instrument. Verified cases:
- **Esplechin**, September 1340: broke down within a year.
- **Malestroit**, 19 January 1343, to run to 29 September 1346 and brokered by two cardinals: Edward renounced it on 15 June 1345, after 2.4 years.
- **Calais**, 28 September 1347, initially 9 months: extended about seven times. Fighting continued in Gascony and Brittany, the French cancelled it in May 1353 and renewed it in July, and it lapsed on 24 June 1355 (7.7 years in all). It is not clear whether it lapsed when Philip VI died, because he had agreed it on his personal authority.
- **Leulinghem**, effective 18 July 1389 for 3 years: extended in 1395 by 5 years and in 1396 by 19 more (to 1416). It held until the Scottish invasion and the French landing of 1403, 13–14 years.
- **Tours**, 28 May 1444, about 2 years: extended to 1449, then collapsed (Fougères, March 1449 **[unverified]**), after 4.8 years.
- **Mamluk–Acre, 1283**: set for "ten years, ten months, ten days and ten hours", abrogated by Qalawun in 1290 after 7 years (Holt). Islamic law capped a truce at ten years **[unverified]**.
- **Szeged, 1444**: a 10-year truce, renounced within weeks at the urging of the papal legate. Varna followed on 10 November (search summaries, secondary).
- **Italic League**: concluded 30 August 1454 and proclaimed 2 March 1455, for 25 years with mutual defence. Its members fought each other in 1478–80 and 1482–84, and it failed in 1494.
- **Anglo-Scottish**: a 14-year truce of 1369 ran to its expiry in February 1384, and open war followed **[unverified]**. York, 1464: 15 years.
- **Bordeaux**, 1357: 2 years, expired **[unverified]**.

[calc]: Leaving out York 1464 (outcome not checked), 7 of these 10 truces were broken before expiry, after 0.1–23 years (median about 5). That is 7 breaches in about 77 truce-years, or 0.09 per year. The sample is biased towards truces that are famous because they failed. Long truces (10 years or more) were mostly breached after 7–23 years, but Szeged lasted only weeks. The usual triggers were a change of ruler, a local captain seizing a town (Guînes 1352, Fougères 1449), a third party (the Scots in 1403), or a papal annulment of an oath.

## 4. Alliances

There is no medieval alliance dataset. Long-lived alliances existed: Franco-Scottish from 1295, Anglo-Portuguese from 1386, Franco-Castilian from 1368 **[unverified]**. Their performance can be measured in one well-documented case, Edward III's coalition of 1337–40 (Sumption, *Trial by Battle*, read in an online copy). Edward promised his allies over £200,000, about two years of English peacetime revenue [calc]. Of the 400,000 florins owed to Emperor Louis, "less than a tenth" had been paid by 1338 and a fifth after Niederwerth. Brabant had received up to three quarters of £33,333 by January 1339. In theory the allies owed 7,000 armoured men. In 1339 Brabant arrived late with about 1,200, the Emperor and Brabant did not march into France, and William of Hainault changed sides with 400–500 men. The coalition fell apart after the truce of 1340, and Edward came home bankrupt. Payments to an ally bought only partial and late service. Allies with their own interest at stake delivered, such as the Trastámara fleet that owed its throne to France **[unverified]**. Alliances usually ended with a change of ruler or a better offer: Burgundy left England at Arras in 1435, 15 years after Troyes.

## 5. Dynastic diplomacy

**Marriages.** Of 31 marriages of English, French and Castilian kings, 1327–1500, 27 (87%) were to royal or princely ruling houses. The exceptions were domestic matches: Bohun, Woodville, Neville, Juana Manuel **[calc][unverified]**. In the Angevin contracts of Hungary (Skorka 2025), Ladislas was involved at 3 and betrothed to the 8-year-old Anna in 1327. Louis was betrothed at 12 in 1338. Girls were handed over at 12, the age of consent. A papal dispensation was needed because the children were great-grandchildren of Rudolf I. Dowries were 10,000 marks (≈35,000–40,000 florins) with a 15,000-mark morning gift, secured on the queens' estates. Ladislas died at 4, and the treaty had said beforehand that a failed match should not harm the alliance.

**Dowries.** Isabella of Valois (1396) brought 800,000 francs: 300,000 at marriage and the rest at 100,000 a year, alongside the 28-year truce. That is about half of Charles V's revenue of about 1.65 million l.t. [calc]. Bianca Maria Sforza's dowry was 400,000 ducats (1494) **[unverified]**.

**Kinship and war** (Benzell & Cooke 2021, 1495–1918). A pair of rulers losing its last family connection after their children had married raised the annual probability of war between them by 9.5 percentage points. Kinship ties tripled and explain "nearly half" of the decline in war. 62% of pairs of states had rulers with some blood connection, rising from 14% in the first year observed, but only 17% shared a grandparent. Ties were aimed at high-risk pairs, so the raw correlation is near zero. Years at war, by pair: France–Spain 0.29, France–Austria 0.25, England–France 0.24, England–Spain 0.16, Austria–Spain 0.05 (Habsburg cousins).

**Succession.** Monarchs were deposed in 16% of reigns under primogeniture, 49% under election and 57% under agnatic seniority. Mean reigns were 21.6, 12.4 and 9.1 years (Kokkonen & Sundell 2014). Natural deaths of monarchs "substantially increased the risk of civil war"; primogeniture reduced it (Kokkonen & Sundell, *CPS*, via abstract). In Brecke's 1400s list, conflicts labelled as succession or dynastic make up 7% of conflicts and 12% of conflict-years. Adding wars over inheritance claims (Hundred Years' War, Burgundian succession, Castile 1475–79, Brittany, Naples 1494) raises this to 11% and 18% [calc].

**Personal unions.** Of about 15 unions formed in 1337–1500, about 10 dissolved, most at the death of the shared ruler: Poland–Hungary 1382 and 1444, Austria–Bohemia–Hungary 1439 and 1457, Aragon–Naples 1458. Poland–Lithuania, Aragon–Sicily and Castile–Aragon lasted **[calc][unverified]**.

## 6. Casus belli and legitimacy

Aquinas (*ST* II-II q.40 a.1) required the authority of the sovereign, a just cause ("a just war ... avenges wrongs", such as refusing amends) and right intention. In practice a cause meant a claim: inheritance, a wrong to be redressed, or feudal law. The Hundred Years' War opened with a legal forfeiture. Philip VI confiscated Gascony and Ponthieu in 1337, citing the harbouring of Robert of Artois, a vassal. Edward, who had done homage in 1329, answered by taking the title King of France in 1340 (Flemish towns had proclaimed him in 1337). Peter IV took Majorca in 1343–44 through a feudal forfeiture process **[unverified]**. The papacy mediated (cardinals brokered Malestroit and Calais), dispensed marriages, and could annul oaths (Szeged). Fighting without a cause cost consent to taxes, which required "evident necessity", and cost allies **[unverified as a measured effect]**.

## 7. Ransom and prisoners

From Ambühl (2013) as reviewed by Green: chivalric writers held that a ransom "should approximate to a prisoner's annual income". An earl rarely went free for "less than £5,000". The captor owed a third to his superior, and a third of that went to the crown. Upkeep ran to about a fifth of the ransom, and the crown could buy any prisoner for up to 10,000 francs. Men were taken repeatedly: John More 7 times, Jean de Rousselet 14. Commanders issued orders against breaking ranks to chase ransoms.

**Kings.**
- **John II** (Poitiers 1356): 4 million écus (London, 1359), cut to 3 million at Brétigny. At least about 1.29 million was paid (the first million plus ≥291,200 crowns of the second; *Camden 3rd ser.* 37, 1926) [calc: ≈43%]. Taking an écu as about 1 l.t. and 3 million écus as about £500,000 **[unverified conversions]**, the ransom equals about 1.8 years of French revenue, or about 5 years of English peacetime revenue (about £100,000) [calc].
- **David II**: 100,000 marks (£66,667) at 10,000 marks a year. Two instalments were paid, the first on time and the second late; the rest was renegotiated in 1365 at 6,000 marks a year (PoMS). The burden drove a Scottish debasement (Madden 1975).
- **James I** (released 1424): 60,000 marks less 10,000 for Joan Beaufort's dowry. England received about 9,000 marks (≈18%) [calc] (Madden).
- **Charles of Orléans**: held 25 years and freed in 1440 for 80,000 saluts plus 140,000 crowns (Wikipedia, secondary).
- **Du Guesclin**: 100,000 francs (secondary).

## 8. State survival

There were "more than 200" states by 1300 (van Zanden 2009, via Dincecco & Onorato). Abramson counts 263 in 1490 and 215 in 1790, most of them tiny members of the Empire (Cederman et al.). Tilly gives about 200 in 1500 (via Cederman) and about 500 in his 1975 count **[unverified]**. Mean state size rose from about 33,000 to 71,000 km² between 1400 and 1790, but the typical state stayed small (Abramson). Dincecco & Onorato count 51 major land battles and sieges in the 1300s and 72 in the 1400s. The share of their 150 km grid cells that saw a conflict in a century was 0.15 and 0.18.

[calc] A net fall of 263 to 215 is −6% per century. For the game-sized polities of 1337, about 45 of about 130 lost independence by 1500, a hazard of about 0.2–0.3% per polity-year. About 1–2 new polities appeared per decade (Wallachia, Moldavia, the Crimean and Kazan khanates, the Swiss) **[unverified]**.

## 9. Envoys and information

A horseman covered about 50 km a day: Paris to the Mediterranean, 750 km, in 12 days (Reyerson, via Dincecco & Onorato). Couriers between Ragusa and Constantinople, about 1,200 km, took up to 30 days and waited 4–8 days for a reply (Krekić, via Kittler 2025). Venice ran a weekly courier service to Rome and paid 20–25 ducats per Constantinople run (1535). Braudel's map for about 1500, after Sardella, puts Milan and Rome about 1 week from Venice, London about 4 weeks, and Lisbon and Constantinople about 6 (read from the map). Resident embassies spread in the late 15th century. By the early 1490s Milan had residents in Spain, England, France and at the imperial court, Ferdinand had one in Rome by the 1480s, and papal nuncios were resident by 1503 (Russell 1986, via Tilly).

Negotiating took weeks to months. At Tours the truce, marriage and betrothal were agreed in 8 days (20–28 May 1444). At Acre in 1283 talks ran from April to 3 June. Lodi was agreed in April 1454, the League in August, and its proclamation came in March 1455. The Avignon peace conference opened 21 months after Malestroit and failed.

## Modelling notes

1. **War as a state, campaigns as events.** Keep a formal state of war between rivals and draw campaigns inside it, with P(campaign | year at war) ≈ 0.6 and 70% of campaigns starting April–September. Majors should then be formally at war 60–80% of years, campaign in 40–50% of years, and enter 1–3 new wars a decade, as in §1. Winter operations should be sieges only.
2. **Onset hazard.** Rival neighbours with a claim: 0.05–0.10 per year (rival pairs were at war 0.15–0.29 of years, in wars lasting about 3 years). Other neighbours: about 0.01. A living marriage tie cuts the rate by up to 0.095. Add a spike at successions, scaled to make the deposition and civil-war rates match 16% (primogeniture) and 49% (elective).
3. **Termination.** Hazard 0.35 in the first calendar year, 0.3 in the second, 0.25 in years 3–5 and 0.15 after that, which reproduces the length distribution [calc].
4. **Settlement.** Status quo 0.30 for major wars and about 0.6 for one-season wars. Otherwise transfer 1–3 provinces, weighted by occupation. Add a payment with probability 0.25 and a marriage clause with probability 0.25 (higher if there is an unmarried child of suitable age). Total absorption only if the capital is held and the target is small or leaderless, about 0.1.
5. **Truces.** Initial term 1–3 years. Breach hazard 0.08 per year, doubled on a ruler's death or a shift in strength over 1.5×, plus small "leakage" raids in border provinces. Renewal at expiry 0.7 if neither side expects to gain. A truce sworn personally lapses with the king unless renewed.
6. **Alliances.** Reliability = 0.2 + 0.4·(shared interest against the target) + 0.3·(share of subsidy paid) + 0.1·kinship, capped at 0.9. Deliver about half the promised troops, late; unpaid allies may defect. Subsidies should cost about 1–2 years of the payer's revenue to buy a coalition.
7. **Dynasty.** Betroth at 0–12, hand brides over at 12, marry at 14–16. Dowry 0.1–0.6 of the giver's revenue, paid in instalments that are often not finished. Dissolve 60–70% of personal unions when the shared ruler dies.
8. **Casus belli.** Without a claim, forfeiture or wrong, cut the war-tax yield and allied reliability by about a third and raise the papal-censure risk **[unverified magnitudes]**.
9. **Ransom.** Set ransom at income × U(0.5, 2) and a king's at 1–2× state revenue; pay 15–45% over about 10 years. Captors with ransomable enemies take prisoners rather than kill, unless ordered to keep ranks.
10. **State death.** About 0.25% per polity-year. Use conquest in the Balkans, Anatolia and Rus'; mostly inheritance, marriage or purchase in the Latin west.

## Sources read

- Dincecco & Onorato, *J. Econ. Growth* 2016: https://cris.unibo.it/retrieve/handle/11585/676232/e1dcb339-db21-7715-e053-1705fe0a6cc9/Military%20Conflict%20and%20the%20Rise%20of%20Urban%20Europe.pdf
- Brecke Conflict Catalog and notes: https://brecke.inta.gatech.edu/research/conflict (files `Conflict-Catalog-18-vars.xlsx`, `Brecke-Pre-1400-European-Conflicts.xlsx`, `Notes-about-Conflict-Catalog.pdf`)
- Wood & Baltzly, *Is War Diminishing?* (1916): https://archive.org/download/iswardiminishing00wood/iswardiminishing00wood_djvu.txt
- Tilly, *Coercion, Capital* chs 1, 3, 6: https://pages.ucsd.edu/~bslantchev/courses/ps240/06%20Domestic%20Organizations%20and%20International%20Behavior/Tilly%20-%20Coercion,%20capital%20and%20European%20states%20%5BCh%201,3,6%5D.pdf
- Cederman et al., *IO* 2023: https://www.cambridge.org/core/product/03778BD632D40115AF31D06A3F81F91D/core-reader
- Abramson, *IO* 2017: https://www.cambridge.org/core/product/BAFAD6019A07EFA5219B247131839264/core-reader
- Benzell & Cooke: https://www.aeaweb.org/research/familial-ties-network-thrones ; appendix https://www.aeaweb.org/content/file?id=14782
- Kokkonen & Sundell, *APSR* 2014: https://gup.ub.gu.se/file/135245 ; civil-war abstract: https://kenopalo.com/2020/01/31
- Green's review of Ambühl: https://reviews.history.ac.uk/review/1465/print
- John II's ransom (*Camden* 1926): https://cambridge.org/core/journals/camden-third-series/article/ransom-of-john-ii-king-of-france-136070/575820E63B8548383621A94276568F08
- Madden, Scottish crown finances (1975): https://theses.gla.ac.uk/995/1/1975maddenphd.pdf
- Treaty of Berwick: https://en.wikipedia.org/wiki/Treaty_of_Berwick_(1357) ; PoMS 1365: https://poms.ac.uk/record/source/10732
- Skorka, *HHR* 2025: https://hunghist.org/images/HHR_2025-1_Skorka.pdf
- Holt, Acre treaty: https://courses.lsa.umich.edu/israel-palestine/wp-content/uploads/sites/142/2013/12/089.-Holt-73-91.pdf
- Truces (Wikipedia, citing Sumption): https://en.wikipedia.org/wiki/Truce_of_Calais ; https://en.wikipedia.org/wiki/Truce_of_Malestroit ; https://en.wikipedia.org/wiki/Truce_of_Leulinghem ; https://en.wikipedia.org/wiki/Truce_of_Tours ; https://en.wikipedia.org/wiki/Italic_League ; https://en.wikipedia.org/wiki/Hundred_Years%27_War_(1337%E2%80%931360)
- Kittler, *Hist. J.* 2025: https://www.cambridge.org/core/product/084ECC49975A2AE8E47EA1D92EEA7954/core-reader
- Braudel's isochrone map: https://highered.mheducation.com/sites/dl/free/0076632857/314986/Speed_of_News_Traveling_to_Venice2.pdf
- Aquinas: https://www.newadvent.org/summa/3040.htm
