# Battles, sieges, capture and ransom: sourced numbers for tuning (c. 1300–1500)

Scope: values for `docs/design/battles.md` and `docs/design/ransom.md`. **[unverified]** marks figures from memory
or a search snippet. **[calc]** marks my own arithmetic or tallies. The web-search budget ran out partway through,
so the monographs named in the brief (Rogers, DeVries, Curry, Ayton and Preston, Contamine, Purton, Bachrach,
Ágoston, Imber) are used only through pages that cite them. I read the relevant chapters of Ambühl's PhD thesis
(ransom assessment, crown rights, conclusion), a review of his book, Jones on ransom brokerage, and the footnotes
of Broome on John II's ransom. Money: 1 mark = £⅔; écus and saluts of
the 1420s–40s = 3s 4d (Jones); game money is 1 gold = £35.

## Parameters for the game

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| major_battles_per_war_year | 0.15 | 0.1–0.4 | battles with >5,000 a side, per year of active war | Hundred Years War tally (§1) [calc] | low |
| sieges_per_battle | 15 | 10–30 | in campaigns of conquest | Henry V 1417–22; Normandy 1449–50 [calc] | low |
| battles_from_relief / from_interception | 0.4 / 0.3 | – | share of major battles | 16 battles (§1) [calc] | low |
| attacker_loses_vs_prepared_position | 0.65 | 0.5–0.8 | share of such battles | 8 of 12 (§3) [calc] | medium-low |
| winner_losses | 0.02 | 0.003–0.10 | share of men killed | table §4 [calc] | medium |
| loser_losses (killed + captured) | 0.40 | 0.10–0.80 | share of men | table §4 [calc] | medium |
| loser_captured | 0.05 | 0.005–0.25 | share of men | Poitiers 16–27%, Agincourt 5–18%, Verneuil 1% | medium |
| battle_duration | 1 | melee 0.75–3 h; Grunwald ~10 h | days | §4 | high |
| ruler_defeated_in_person: killed / captured | 0.38 / 0.23 | 0.2–0.4 | per ruler on the losing side | 13 cases (§5) [calc] | low |
| siege_length: small place / strong town / great city | days–4 weeks / 1 month / 6 months | – / 0.5–2 / 5–11 months | – | Normandy 1449–50; Harfleur 1415; Rouen, Meaux, Calais | medium |
| siege_end_shares | terms 0.6, storm 0.12, treachery 0.06, relief 0.07, abandoned 0.15 | ±0.1 each | – | 18 sieges [calc], adjusted for small places | low |
| relief_deadline | 3 | 0.5–5 | weeks from agreement to surrender | Harfleur, Rouen | medium |
| garrison: castle / town / great city | 30 / 300 / 3,000 | 10–60 / 100–400 / 2,000–4,000 | men | Caister, Harfleur, Limoges, Rouen, Caen | medium |
| besiegers_per_defender | 10 | 5–25 | ratio | Limoges 23:1; Constantinople ~10:1 | medium |
| castles_england | >1,500 | – | ever built | Licence to crenellate | medium |
| castle_cost_great | 15,000 | 8,000–25,000 | £ (≈430 gold), 4–7 years | Welsh castles (`economy_lords_military.md`) | high |
| siege_speedup_by_guns_1450_vs_1370 | 2–3× | 1–5× | mid-level places | §8 [calc] | low |
| gun_dates | first 1326; common 1350; bombards 1380–1430; trains 1440s; bastions 1500–1540s | – | – | §8 | medium |
| ransom_scale (Poitiers) | counts, bishops £2,000–8,000; barons £500–2,000; knights, esquires £50–500; varlets ≤£50 | – | £ | Bériac-Lainé and Given-Wilson via Ambühl | high |
| ransom_lesser_soldier | <20 | 4–50 | £ | Ambühl ch. 5 | high |
| ransom_to_income | 1–3 | 1–6; outliers ~50 | × annual income | Bonet, Christine, Contamine; Jones | medium |
| ransom_costs (*les marz*, upkeep, exchange) | 0.25 | 0.2–0.3; up to 0.65 | share added | Ambühl; Jones | medium |
| captor's lord / crown share | ⅓ / ⅑ | – | of the captor's winnings (England) | review of Ambühl | high |
| king's_ransom_to_revenue | 2–3 | 2–10 | × crown annual revenue | Richard I; John II [calc] | medium |
| king's_ransom paid before release / ever | 0.33 / 0.5 | 0.33–0.67 / 0.35–0.7 | share | John II, Nevers, James I [calc] | medium-low |
| captivity_elite | months (most); 4–25 years (held for policy) | – | – | §9–10 | high |
| patis_reach | 160 | – | parishes ransomed by Brest (1384), within ~25 km | Epoch article | low |

## 1. Battles are rare; sieges and raids are the war

Rogers ("The Vegetian 'Science of Warfare'", *JMMH* 1, 2002; abstract only) accepts that full battles were rare and
sieges typical, but argues that this was not incompetence. Morillo's reply puts foraging and pillage at the centre.
My tally of the Hundred Years War **[calc; list from memory]** gives about 25 field actions in about 60 years of
active war. About 11 were large: Crécy, Neville's Cross, Poitiers, Nájera, Agincourt, Baugé, Cravant, Verneuil,
Patay, Formigny and Castillon. Against these stand hundreds of sieges and a great chevauchée every two or three
years in 1339–80. Philip VI declined battle in 1339–40, and at Calais in 1347 he saw the entrenched besiegers and
withdrew. Henry V fought once in 1415–22 and took dozens of places by siege.

**How battles started [calc]:** of 16 battles, about 6 came from relieving a siege (Auray, Verneuil, Castillon,
Nicopolis, Patay, Formigny) and about 5 from catching a marching army (Crécy, Poitiers, Agincourt, Patay, Neville's
Cross). The rest were invasions met head-on.

## 2. Armies by realm: composition

- **England.** Crécy (Ayton): 2,500 men-at-arms, 5,000 longbowmen, 3,000 hobelars and 3,500 spearmen. In 1338 the
  ratio was 1,400 men-at-arms to 2,500 archers; in 1415 it was 2,300 to 9,000. At Agincourt five-sixths were archers.
- **France.** Crécy: about 8,000 mounted men-at-arms, 2–6,000 Genoese crossbowmen and commons. Poitiers: 10–12,000
  men-at-arms (mostly dismounted), 2,000 crossbowmen and 2,000 foot. Agincourt: 10,000 men-at-arms and 4–5,000 foot.
  From 1445 the crown kept 15 companies of 100 lances (9,000 men), with the francs-archers from 1448.
- **Castile.** At Aljubarrota: 15,000 foot, 6,000 lances, 8,000 crossbowmen and 2,000 French cavalry. Portugal had
  4,000 foot, 1,700 lances, 800 crossbowmen and 200 English archers.
- **Ottomans.** Janissaries were under 1,000 in 1400 and 7,841 in 1484 (Ágoston), about a tenth of the army. Timariot
  sipahis numbered about 40,000 (Nicolle). At Kosovo there were at most 2,000 janissaries and 8,500 cavalry among
  27–40,000.
- **Hussites.** A wagon carried 18–21 men: 4–8 crossbowmen, 2 handgunners, 6–8 pike or flail men, and shield-bearers
  and drivers. The wagons were copied by Hunyadi and in Poland, and lost at Lipany (1434) when the Taborites charged
  out of them.
- **Others.** Swiss armies were almost all pike and halberd foot. The Teutonic Order had about 270 brethren in an
  army of 11–27,000 at Grunwald.

## 3. Match-ups, ground and who attacks

Dismounted men-at-arms with archers on chosen ground beat mounted charges and frontal assaults: Crécy, Poitiers,
Aljubarrota (ditches, pits and caltrops on a hill), and Agincourt (narrow ploughed ground in deep mud). The same
armies lost when caught unready (Patay), taken in the flank (Formigny), or attacking a fortified gun camp
(Castillon). Pikes beat cavalry from the front (Laupen, Sempach, Murten). Ottoman armies set a fortified janissary
centre between mobile cavalry wings and broke Western charges that outran their foot (Nicopolis, Varna).
**Tally [calc]:** in 12 attacks on prepared positions, the attacker lost 8 (Crécy, Neville's Cross, Poitiers,
Aljubarrota, Nicopolis, Agincourt, Varna, Castillon) and won 4 (Grunwald, Formigny, Murten, and Nájera by a flank
march).

## 4. Losses: the rout is the killing time

| battle | winner: men; losses | loser: men; killed | loser captured | length |
|---|---|---|---|---|
| Crécy 1346 | ~14,000; 40–300 | 2–3× larger; 1,542 noble men-at-arms counted, commons unknown | very few (no quarter) | evening to midnight |
| Neville's Cross 1346 | 6–7,000; light | 12,000; 1,000–3,000 | <100 | afternoon, pursuit into night |
| Poitiers 1356 | ~6,000; ~40 men-at-arms + foot | 14–16,000; 2,500 men-at-arms + 700–3,300 commons | 2–3,000 men-at-arms + 500–800 | 3+ hours |
| Aljubarrota 1385 | 6,600; <1,000 | 31,000; 4–5,000 + 5,000 afterwards | killed | ~1 hour |
| Nicopolis 1396 | ~15,000 | ~16,000; most killed or taken | 300–3,000 executed | 1 day |
| Ankara 1402 | ~140,000; 15–40,000 | 85–120,000; 40–50,000 (inflated?) | Sultan taken | 1 day |
| Grunwald 1410 | 16–39,000; light | 11–27,000; 203–211 of 270 brethren | several thousand | ~10 hours |
| Agincourt 1415 | 6–9,000; 112–600 | 12–15,000; ~6,000 | 700–2,200 | ~3 hours |
| Verneuil 1424 | ?; 1,600 (Wavrin) or "very few" | 14–16,000; 6,000–7,262 | 200 | 45 minutes of melee |
| Castillon 1453 | 8–10,000; ~100 | 5–10,000; 4,000 killed or taken | – | over 1 hour |
| Murten 1476 | ~25,000; 410 | 12–20,000; 6,000–10,000 | few [unverified] | – |

Winners lost 0.3–10% (median about 2%), losers 10–80% (median about 40%) **[calc]**. Most of the losers' dead fell
after the break, at a press or a barrier: the pile-up at Agincourt, the ditches at Verneuil, the creeks at
Aljubarrota, the river at Nájera, the lake at Murten. At Crécy the English mounted at dawn and pursued for miles.
Only 1,427 Teutonic soldiers returned to Marienburg. Kosovo, where both armies were wrecked and both rulers died,
is the rare mutual slaughter.

## 5. Commanders and nobles in battle

- **Crécy:** a king, nine princes, ten counts, a duke, an archbishop and a bishop were killed.
- **Poitiers:** the constable, a marshal and the Duke of Bourbon were killed; the king, his son, the archbishop of
  Sens and a marshal were taken.
- **Agincourt:** three French dukes, nine counts and the constable were killed, and two dukes and four counts taken;
  the English lost the Duke of York and the Earl of Suffolk.
- **Neville's Cross:** two earls were killed; the king and four earls were taken; over 50 barons were killed or taken.
- **Verneuil:** two earls and a count were killed, and the Duke of Alençon taken.
- **Grunwald:** the Grand Master, Grand Marshal and Grand Komtur were killed.

Of 13 rulers on a losing side in person (partly from memory **[unverified]**), 5 were killed (John of Bohemia, Lazar,
Władysław III, Charles the Bold at Nancy, Richard III), 3 captured (David II, John II, Bayezid I) and 5 escaped
(Philip VI, Sigismund, John I of Castile, and Charles the Bold twice in 1476). That gives 38% killed and 23% captured
**[calc]**, biased toward famous disasters.

## 6. Sieges: length, endings, garrisons, sack

- **Terms with a relief deadline.** Harfleur (1415, 35 days) agreed to surrender if not relieved by 23 September. Its
  knights were paroled to raise their ransoms, and townsmen who swore allegiance stayed. Rouen (1418–19) agreed on
  New Year's Eve to surrender on 19 January, after a blockade of nearly six months. It gave 80 hostages and 300,000
  crowns, and of its 20,000 people more than 12,000 poor had been expelled into the ditch.
- **Failed relief.** At Calais (1346–47, 11 months) Philip VI came with 15–20,000 men, saw more than 50,000 entrenched
  English and Flemings, and withdrew. The town fell three days later and its people were expelled.
- **Storm and sack.** Limoges (1370) had 140 men against about 3,200 and fell to a storm within about a week; modern
  estimates put the dead at about 300 civilians ("perhaps a sixth", Sumption) and 60 of the garrison, with 200 taken.
  Constantinople (1453) fell to a storm after 53 days, followed by a three-day sack in which about 4,000 were killed
  and 30,000 enslaved. Henry V held surrendering garrisons "at the king's mercy" and executed some (Ambühl).
- **The gun era.** In Normandy in 1449–50 about 20 named places fell in 12 months. Coutances and Saint-Lô fell in days,
  Harfleur, Honfleur and Valognes in about a month, Caen in three weeks and Cherbourg in a month. Townsmen opened
  Rouen, and Mortain was stormed. The English had only 5–6,000 men in Normandy.
- **End shares [calc].** Of 18 documented sieges, 8 ended in terms, 4 in storm, 1 in relief (Orléans), 3 were abandoned
  (Tournai 1340, Aiguillon 1346, Reims 1360) and 1 ended when townsmen opened the gates (Rouen 1449). Small places,
  under-recorded, mostly yielded on terms in days.
- **Besiegers' losses.** At Harfleur 1,330–1,700 were sent home sick out of 11,300. At Meaux about 1% died a month
  (`campaigning.md`).

## 7. Fortifications: numbers and costs

England has over 1,500 castles; 460 surviving licences to crenellate cover about 500 sites, for fees of a mark or
less. There are 1,470 recorded murage grants across England, France, Scotland and Wales, levied at under 1% of
goods. That is about one castle per 90 km² of England over the whole period **[calc]**. Germany's 20–25,000 castle
sites are **[unverified]**. Conwy with its walls cost about £15,000 and Harlech £8,190, over 4–7 years. Caister
(1432–46) held two months in 1469 with about 30 men. Siena "bankrupted itself" on bastions in 1544.

## 8. Gunpowder, 1326–1500 and after

- **1326–50.** Florence ordered metal *canones* in 1326. The 1338 raid on Southampton brought one gun with 3 lb of
  powder. Guns were at Crécy and Calais, and Petrarch called them common c. 1350.
- **1380–1450.** Gun loops appear in 1380–85. Henry V's 12 great guns took Harfleur in 1415, long bombards appear
  c. 1430, and Mons Meg (1449) fired 180 kg shot.
- **1450s.** Up to 300 guns stood at Castillon. At Constantinople Orban's gun fired once every three hours, beside
  dozens of large and about 500 small guns. Wheeled carriages with trunnions spread late in the century.
- **After 1500.** Bastion forts spread from Italy in the 1530s–40s (Pisa 1500, Padua 1509), and sieges lengthened
  again (Parker).

**Speed-up [calc]:** Caen fell in about 17 days in 1417 **[unverified]** and in three weeks in 1450, but Cherbourg
took about 5 months in 1418 **[unverified]** and one month in 1450. Guns roughly halved or thirded the sieges of
mid-sized places between about 1380 and 1450; small garrisons and no hope of relief mattered as much. I found no
sourced cost for an artillery train.

## 9. Capture and ransom

- **"A year's income" is weak.** Ambühl (ch. 5) shows that Keen and Bossuat's rule rests on one remark of Monluc.
  Bonet and Christine de Pizan asked only that a ransom not disinherit the family, and Contamine says writers capped
  it at five or six years' income. An earl rarely went free for under £5,000, and Rempston paid £3,000 on an assessed
  income of £60 (Jones). Rank, office and reputation set the price.
- **Scale.** At Agincourt knights cost £56–666, and 58 of 129 contracted prisoners under £50. Garrison soldiers
  averaged under £20, with *les marz* adding 20–30%. The top: Suffolk £20,000, Vendôme £22,000, Bourbon £28,600,
  Orléans £44,000, René of Anjou £88,000.
- **Commoners.** The war drew commoners into ransoming at standard prices, but massacres went on (Ambühl). There was
  no quarter at Crécy. At Neville's Cross only Scots who could pay were spared. Prisoners were killed at Aljubarrota
  and Agincourt (at most a few hundred, Keegan), and at Nicopolis 300–3,000 were executed and those under 20 enslaved.
- **Shares.** The captor's superior took ⅓ and the crown ⅑ (England). English kings could claim leading prisoners for
  "reasonable compensation": Edward III paid Burghersh £5,000 for Ventadour, and may have lost money on Poitiers.
  The French crown was thought able to buy any prisoner for 10,000 francs.
- **Raising the money.** Pledges and sureties, merchants buying the obligations, exchanges (Talbot for Xaintrailles),
  aids on tenants, alms and crown grants; Talbot's £9,000 grant never arrived. Moleyns paid £6,000 plus £3,870 in
  costs.
- **Captivity.** Rempston was held 7 years, Beaufort 17 (1421–38), Orléans 25 (Henry V's will forbade release).
  George Neville's ransom was never fully paid.

## 10. Kings' ransoms

| captive | held | ransom | against revenue | paid |
|---|---|---|---|---|
| Richard I, 1192 | 13 months | 150,000 marks (£100,000) | "two to three times" annual income | sent before release; a quarter of movables taxed, church plate, scutage |
| David II, 1346 | 11 years | 100,000 marks at 10,000 a year | – | about two instalments; impossible by 1363 |
| John II, 1356 | 4 years; went back in 1364 | 3m écus, freed after 1m; 83 (or 40) hostages | ~£500,000 **[calc; rate unverified]**; ~2× Charles V's revenue | the first million plus at least 291,200 (Broome) |
| Bayezid I, 1402 | died in captivity | none | – | 11 years of civil war |
| James I, 1406 | 18 years | £40,000 less 10,000 marks | – | £12,000 of a £26,000 tax went to England (36% **[calc]**); stopped 1429; at least 15 hostages died |
| John of Nevers, 1396 | ~9 months | 200,000 florins, 75,000 down | – | 27 years to settle |

## 11. Patis and ransomed regions

*Appatis* were protection money paid quarterly in coin and kind by the parishes around a garrison. In return the
garrison did not seize goods or people, but a paying parish became a lawful target for the other side
**[snippet]**. Brest ransomed 160 parishes by 1384, within about 25 km, twice a year and even in truces. The
districts of Bécherel, Vannes and Ploërmel raised £10,000 in 1359–60, and the crown spent £3,500 a year on Brest in
1378–89 (Epoch, citing Fowler, Jones, Hewitt, Sumption). Siena paid free companies 37 times in 1342–99. I did not
read Contamine's "Lever l'impôt en terre de guerre: rançons, appatis".

## Sources read

Ambühl's thesis: https://research-repository.st-andrews.ac.uk/bitstream/handle/10023/757/RemyAmbuhlPhDthesis.pdf ;
his excerpt: https://assets.cambridge.org/97811070/10949/excerpt/9781107010949_excerpt.pdf ;
the review: https://reviews.history.ac.uk/review/1465/print ;
Jones: https://books.openedition.org/irhis/1147 ;
Broome: https://cambridge.org/core/journals/camden-third-series/article/ransom-of-john-ii-king-of-france-136070/575820E63B8548383621A94276568F08 ;
Musée de l'Armée: https://www.musee-armee.fr/ExpoChevaliersBombardes/time-of-refom.html ;
Epoch: https://www.epoch-magazine.com/post/pirates-and-politics-in-english-barbicans .
Wikipedia (https://en.wikipedia.org/wiki/…, citing the historians named): the battles of Crécy, Poitiers, Agincourt,
Verneuil, Nicopolis, Grunwald, Aljubarrota, Castillon, Ankara, Varna, Kosovo, Nájera, Neville's Cross and Morat; the
sieges of Harfleur, Rouen (1418–19), Calais (1346–47) and Limoges; the Fall of Constantinople; the Normandy campaign
of 1449–50; Ransom of John II; Richard I; David II; James I; Charles I of Orléans; Bombard; History of cannon; Star
fort; Wagon fort; Janissary; Licence to crenellate; Murage.

## Could not verify

- Siege-end shares and the sieges-per-battle ratio; Purton or Bachrach would give a real sample.
- Castle numbers outside England, artillery costs, powder prices (DeVries).
- David II's total paid, the value of John II's écu, and Du Guesclin's ransom after Nájera. The review says he set it
  himself and Charles V paid it; the 100,000 francs often quoted is **[unverified]**.
- The 13 rulers' fates, the 1417–18 siege dates and the battle list are from memory.
