# Why wars began, 1300–1750, and the kinds of organised violence

Research for [docs/design/war_motives.md](../design/war_motives.md): what made courts, lords, towns, peoples and
claimants take up arms, by region and kind of polity, and what restrained them. It reuses the project's earlier notes
where they already hold the evidence (cited by file), and adds what they lacked: catalogues of issues, the effect of a
ruler's death, private war and feud, wars for people, trade refused, and the theory of why bargains fail.

**How each claim is marked.**
- **[read]**: I read the passage (page or table given where the source has them).
- **[abstract]**: I read only the abstract, the publisher's description, a review or an encyclopaedia summary.
- **[second hand]**: another author or a project note reports it. The note named read the source; I did not.
- **[not read]**: I name the work from general knowledge of the literature and did not check it this time. No figure
  is given from such a source.
- **[calc]**: my own tabulation, with the script under `out/tmp/war_motives/scripts/` (scratch, not kept in the repo).

Sources are listed in §10, and what I could not get in §9.

## 0. In brief

1. **A ruler's death invited attack.** In Europe, 1000–1799, interstate war began in 11–15% of the years in which a
   monarch died a natural death, against 6.5–8.7% in other years. The rise came from neighbours attacking the new
   reign, not from the heir attacking (Kokkonen & Sundell 2017, Table 4 and pp. 32–33) [read]. Wars come when one
   side's position is in doubt, and the doubt is something the simulation already has: successions, minorities and
   regencies.
2. **Much violence was not declared by crowns.** Catalogues of wars miss most of it. One French region had nearly a
   hundred seigneurial wars in 150 years. The Crimean khans ran six to fifteen raids a decade. Japanese sea-lords made
   529 raids on Korea in 1223–1392. In the world's gazetteers for 1 January 1337 there were 21 endemic raiding
   frontiers and 6 rebellions beside 17 wars (§1.4). Lords, captains, frontier men and khans began this violence for
   their own gain. A crown more often licensed, bought off, joined or punished it than began it.
3. **What war was for differed by where wealth lay.** Where land was dear and people many (Latin Europe, China), wars
   were for land, claims and offices. Where people were scarce (South-east Asia, much of Africa, the Americas), wars
   were for people: "people were more important than land" (Reid 1982) [read]. On the steppe they were for stock,
   captives, and tribute and trade extorted without taking land (Barfield, via project notes). One rule cannot fit
   all three. What a raid or war yields has to come from what the land and its people hold.
4. **Trade refused, and tribute refused, start raids and punitive expeditions.** A Ming official said in 1577: "when
   there are markets and tribute, there is no war" (via Jagchid & Symons) [abstract]. The horse markets after 1571
   "greatly reduced the Mongol threat" [second hand]. In 1337, Đại Việt marched on Ngưu Hống, which had refused
   tribute since 1329 (gazetteer). The trigger is the breaking of a tie that already exists.
5. **Those who gained from war were not those who paid.** Captains gained ransoms, plunder, wages and offices.
   Princes gained glory and land at a low political cost. Peasants and taxpayers paid (McFarlane; Hoffman's review;
   N. Wright) [abstract]. Credit let a ruler start a war before the money was raised. When the lenders stopped, the
   money stopped, and armies mutinied (Drelichman & Voth [abstract]; the Flanders mutinies [second hand]). A rule
   that asks only "is the realm stronger?" misses who in the realm wants the war.
6. **Attackers won only slightly more than half the great-power wars of the 16th to 18th centuries** (Wang & Ray
   1994) [abstract]. Courts often began wars they would not win. Blainey, and Fearon's private information, explain
   this as optimism: each side reads its strength from what it knows. Whether the simulation's 3-in-10 wars begun
   against the forecast are this or a fault depends on what the court knew (§8.3).

## 1. Counts and issues: what the catalogues show and leave out

### 1.1 Brecke's Conflict Catalog, 1400–1749

The catalogue lists conflicts with at least 32 deaths (the threshold as `diplomacy_and_war.md` gives it). It began
from Evan Luard's start date of 1400, and Brecke calls it "an unfinished product" that may grow by 20% (Brecke,
*Notes*, 2012) [read]. In the 1999 paper he judges it "quite complete" for Western and Eastern Europe, North Africa,
and West, Central, East and South Africa (p. 7). After the list of regions he warns of a strong Eurocentric bias
before 1800 in the nine compilations it started from [read]. A
conflict is internal when its name has sub-national actors in parentheses and no hyphen between sovereign sides
(*Notes*) [read]. The initiator is listed first "whenever possible" (*Notes*) [read].

Conflicts begun, by region and period, with the share that were internal [calc, 1,907 conflicts]:

| region | 1400–99 | 1500–99 | 1600–99 | 1700–49 | internal share (by period) |
|---|---|---|---|---|---|
| Western Europe | 175 | 139 | 131 | 25 | 0.46, 0.50, 0.52, 0.36 |
| Eastern Europe | 129 | 109 | 107 | 23 | 0.13, 0.19, 0.36, 0.39 |
| East Asia | 162 | 202 | 40 | 15 | 0.73, 0.85, 0.30, 0.40 |
| North Africa | 13 | 22 | 40 | 16 | 0.08, 0.18, 0.12, 0.25 |
| West and Central Africa | 13 | 12 | 35 | 20 | 0.00, 0.00, 0.03, 0.05 |
| East and South Africa | 11 | 49 | 62 | 8 | 0.09, 0.04, 0.06, 0.12 |
| Central Asia | 12 | 15 | 51 | 23 | 0.17, 0.00, 0.06, 0.00 |
| South Asia | 11 | 19 | 16 | 15 | 0.18, 0.05, 0.06, 0.20 |
| South-east Asia | 16 | 14 | 21 | 4 | 0.00, 0.00, 0.05, 0.25 |
| Middle East | 7 | 30 | 8 | 10 | – |
| the Americas | 3 | 38 | 22 | 14 | – |
| **all** | **552** | **649** | **533** | **173** | **0.41, 0.42, 0.25, 0.24** |

- **Internal war was the larger part in the best-recorded places.** About half of Western Europe's conflicts were
  internal. In China, 1400–1649, 232 of about 310 conflicts were internal: provincial and minority risings. Most of
  the rest were "China–Japanese pirates" and "China–Tartars" on the coast and frontier [calc].
- **The low internal shares outside Europe and China are a gap in the record.** They do not show internal peace.
  Brecke's sources for Africa and South Asia name wars between rulers and rarely name risings.
- **Length.** Of interstate conflicts, 50% ended within the year they began, and 14% lasted five years or more. Of
  internal conflicts, 61% ended within the year, and 10% lasted five years or more [calc].
- **Deaths.** Among conflicts with a recorded death toll, internal conflicts account for about 9.2 M dead and
  interstate conflicts for about 10.3 M [calc; 171 and 282 conflicts, 1400–1749]. Rebellion and civil war killed on
  the scale of interstate war.
- **Names do not say why a war began.** Few names say "succession", "raid" or "revolt", so this catalogue cannot
  sort wars by motive. The project's earlier reading of the labels put succession and inheritance wars at 11% of
  European conflicts and 18% of conflict-years in the 1400s (`diplomacy_and_war.md`) [second hand].
- **Rates per state** (`diplomacy_and_war.md`, Brecke 1400s, regions 3–4) [second hand]. Interstate conflicts entered
  per decade ran from 4.9 (Ottomans) to 1.2 (Castile) among the majors, and 0.2–1.1 for the minors. Of conflicts
  with a known month, 69% began April–September.

### 1.2 The effect of a monarch's death

Kokkonen & Sundell (2017), "The King is Dead: Political Succession and War in Europe, 1000–1799" [read]. They pooled
five compilations: Phillips & Axelrod, Kohn, Dupuy & Dupuy, Luard and Clodfelter (p. 21).

| | civil war onset, no death | civil war onset, death | interstate onset, no death | interstate onset, death |
|---|---|---|---|---|
| primogeniture (8,388 / 294 country-years) | 2.3% | 5.1% | 6.5% | 11.2% |
| other orders (4,735 / 159) | 3.2% | 17.7% | 8.7% | 14.6% |

Table 4, p. 29 [read].

- **Interstate war.** A natural death raised the risk of interstate war onset from 7.3% to 12.1% in their models
  (p. 32). Primogeniture did not moderate this effect, though it did moderate civil war.
- **Who attacked.** "The effect is primarily driven by the fact that countries were being attacked in the wake of
  successions." A death did not significantly raise the risk that the country attacked others (pp. 32–33). The
  authors add that it is often hard to say who was the aggressor.
- **Sons.** Without primogeniture, civil war broke out in 14.1% of death years when the monarch left a living son,
  and in 21.9% when he did not. Under primogeniture the figures were 3.2% and 8.4% (Table 7) [read].
- **Age and size.** The chance that a monarch attacked peaked at about age 35. Larger countries both attacked and
  were attacked more (p. 33) [read].
- **The catalogues disagree.** Levy found that only two thirds of the wars in Sorokin's list are in Wright's, and the
  reverse (via Kokkonen & Sundell, pp. 21–22) [second hand].

**What it means here.** A new reign, a minor or a contested heir is an opening that others take: neighbours,
claimants and lords. The new ruler is not the one who starts the war. In Fearon's terms (§8.1), the doubt about the
new ruler is private information: courts outside cannot know what the new ruler will hold to.

### 1.3 Issues: Luard, Holsti and those who used them

- **Luard (1986)** [not read]. He covers 1400–1984 and names dynastic competition, royal succession, territory,
  religion, trade and domestic conflict among the issues (Mitchell & Prins 1999, pp. 170–171) [second hand]. The
  claim that he made 1400–1559 an "age of dynasties" comes to me only from lecture slides [second hand, weak].
  Kokkonen & Sundell cite him for the view that succession wars disappeared as dynasticism lost importance. They
  note that this ignores the elective monarchies of the earlier period (p. 3) [read]. I did not see his tables.
- **Holsti (1991)** [not read].
  - **Coverage.** He codes 177 wars and interventions from 1648 under 22 issues (Zacher 2001, Table 1 note;
    publisher) [second hand].
  - **Territory.** It was the commonest single issue in every period, though its share fell over time (Mitchell &
    Prins, p. 171) [second hand]. Wars over "nation-state creation" grew in importance across time, to over half the
    wars of 1945–89 (same page) [second hand]. I infer that nation was a small issue in 1648–1814; the share for those
    periods was not seen. Of his 119 interstate wars of 1648–1945, Zacher classes 93 as territorial.
    Territory changed hands after 79% of the territorial wars of 1648–1712 and 80% of those of 1713–1814: 0.23–0.24
    redistributions a year (Zacher, Table 1) [read].
  - **Dynastic claims.** A search snippet gives dynastic or succession claims as a primary issue in 14% of the wars
    of 1648–1714, falling to 9% in 1715–1814 and 3% in 1815–1914 (Holsti p. 308, Table 12.2). It also gives the
    remark that dynastic claims were never a sufficient condition for war [second hand, unverified]. Both fit
    Kokkonen & Sundell. A claim made a pretext, and the occasion came from weakness elsewhere.
- **A lecture summary of 1648–1789** (Slantchev, after Holsti and Black) [read].
  - "Most transfers occurred peacefully as a result of marriage, death, exchange, or voluntary accession."
  - "Most rulers were also mostly concerned with preserving what they already possessed."
  - Monarchs "were loath to surrender claims", so exchanges of land mostly came after a conquest.
  - Religion "functioned more as an enabler than a cause" after 1648 (pp. 9–11).
- **Levy (1983)** (`early_modern_state_and_war.md`, via Tilly, Table 3.1) [second hand]. Great-power wars numbered
  34, 29 and 17 in the 16th, 17th and 18th centuries. One was under way in 95%, 94% and 78% of years.
- **Wright (1942) and Sorokin (1937)** [not read].

### 1.4 What the catalogues leave out

Thresholds, the sources the catalogues used, and their interest in states drop most violence below war. Some counts
from regions where someone did count:

| kind | count | place and time | source |
|---|---|---|---|
| seigneurial (private) wars | "nearly one hundred" | Languedoc and Auvergne, mid-13th c. to 1400 | Firnhaber-Baker 2014 [abstract] |
| feuds | 365 | Scotland, 1573–1625 | K. Brown via `law_and_justice.md` [second hand, unverified] |
| Crimean–Nogai raids | 86; 70 | 1450–1586; 1600–47 | Subtelny via `steppe_and_household_states.md` [second hand] |
| Tatar attacks on settlements | >2,500 on 882 places; peak 338 raids in 1500–20 | Poland–Lithuania and Muscovy | `frontiers_and_borders.md` [second hand] |
| Japanese raids on Korea | 529, almost all after 1350 | 1223–1392 | Goryeosa via the Earth gazetteer and `other_orders.md` [second hand] |
| payments of free companies by Siena | 37 | 1342–99 | `battle_siege_ransom.md` [second hand] |
| parishes paying *patis* to one garrison | 160, within ~25 km | Brest, 1384 | `battle_siege_ransom.md` [second hand] |

**The world on 1 January 1337, as the project's gazetteers record it** [calc from `worlds/earth/src/*/wars_1337.json`]:

| record | count |
|---|---|
| wars | 17 (one, the Order against Lithuania, filed in two regions; 12 become wars in the Earth scenario) |
| endemic raiding | 21 |
| rebellions | 6 |
| homage disputes | 3 |
| trade embargoes | 2 |
| tributary ties | 59 |

- **Where the wars were.** They are concentrated where sources are good: five in the centre gazetteer, four in the
  south, two in the west.
- **Where the raiding was.** It is everywhere: Tatars into Poland and Thrace, Turks in the Aegean, Gaelic Ireland,
  the Otomí and Chichimec frontier, the Andes, Fiji, the Lao hills, the Konkan coast.
- **The point.** Raiding, revolt and the paying of tribute outnumber declared wars in the world the game starts from.

## 2. Western and Central Europe

### 2.1 Succession and inheritance

- **The base rates are in §1.2:** deaths invite attack, and elective and non-primogenitary orders invite civil war.
- **Kinship lowered war** (`diplomacy_and_war.md`, Benzell & Cooke 2021) [second hand]. When a pair of rulers lost
  its last family connection, the yearly chance of war between them rose by 9.5 points. The ties were placed on the
  pairs most at risk.
- **Claims were held, sold, exchanged and pressed** (Slantchev) [read]. They were seldom given up. The project's
  earlier count found that legal routes to land (marriage, inheritance, purchase, pledge) outnumber conquest 2.5 to 1
  in the Latin West (`diplomacy_and_war.md`) [second hand].
- **A claim is a standing licence, and the occasion comes from elsewhere.** Examples in 1337 from the gazetteer:
  - the Ilkhanid succession war (Musa Khan and Togha Temür against the Jalayirids);
  - Edward III's homage dispute over Aquitaine ("no war yet" on 1 January), which became war after Philip VI's
    confiscation of the duchy in May 1337 (general knowledge, not checked here);
  - Peter IV's demand for the homage of Majorca, which ended in Peter declaring James III a contumacious vassal.

### 2.2 Lords' own wars and feud

- **Languedoc and Auvergne** (Firnhaber-Baker 2014) [abstract].
  - Judicial archives show "nearly one hundred" seigneurial wars between the mid-13th century and 1400.
  - Royal officers often "recognised elites' own power and legitimate prerogatives". Elites were often complicit with
    royal intervention, which ran through "informal processes of negotiation and settlement".
  - The appendix collects the royal ordinances on seigneurial war.
  - The crown's role was to judge, license and settle, more than to suppress. Royal bans ran "over the course of
    more than a century" without one programme (`law_and_justice.md`, her 2009 article) [second hand].
- **Franconia, 1440–1567** (Zmora 1997) [abstract].
  - Feuds were not a sign of a nobility in decline. They came from "princely state-building, and social
    stratification among the nobility".
  - Proximity to princes became "the single most decisive factor in determining the fortune of a family". The result
    was "a violent competition among the nobility over resources which were crucial to the princes".
  - From it came an elite of families on whom the princely state depended. Feud was competition for the prince's
    favour and the resources he controlled. A lord feuded to gain a place, a pledge, an office or a debt owed.
- **Feud was waged on peasants** (Algazi): burning, taking cattle and ransoming villages hurt the opponent through his
  dependants [not read; `law_and_justice.md` marks it unverified].
- **Feud as lawful self-help** (Brunner, *Land und Herrschaft*) [not read]. He treats feud as a legal procedure among
  those entitled to bear arms. The Mainz Landfriede of 1235 required written defiance three days ahead
  (`law_and_justice.md`) [second hand]. The Ewiger Landfriede of 1495 abolished the right, but feuds went on into the
  1560s (Sickingen, Grumbach) [second hand].
- **England and France** (Kaeuper 1988) [abstract]. War and justice were the state's twin tasks and pulled against
  each other in 1290–1360. France's near-collapse made royal authority more acceptable to rival factions. The English
  crown could not meet the order its own claims to keep the peace had promised, and handed over much judicial power.
  The crown's war abroad and order at home competed for the same men and money.
- **Lordships and exiles in 1337** (gazetteer).
  - Rudolf Brun's Zürich fought the exiled councillors backed by Habsburg-Laufenburg.
  - The Guelf exiles held Monaco against Ghibelline Genoa.
  - The Comtois barons rose against Odo IV, and Philip VI arbitrated in 1337.
  - Juan Manuel renounced his vassalage and held his towns against Alfonso XI. His daughter Constanza, betrothed to
    the heir of Portugal, was held by Alfonso at Toro. Afonso IV of Portugal invaded in 1336 to force Alfonso XI to
    lift the siege of Lerma, held by the rebel Juan Núñez de Lara. The war ended by papal and French mediation at
    Seville in 1339 (gazetteer, after O'Callaghan 2011 and the *Crónica de Alfonso XI*).
  - So a lord's revolt, a marriage held hostage and a foreign crown made one war, and the church and a third crown
    ended it.

### 2.3 War as the nobility's business: who gained and who paid

- **Ransom** (`battle_siege_ransom.md`) [second hand].
  - A ransom ran 1–3 times the captive's yearly income.
  - At Poitiers, ransoms ran from £2,000–8,000 for counts and bishops down to £50–500 for knights and esquires.
  - A king's ransom came to 2–3 times his crown's yearly revenue, and a third to a half of it was ever paid.
- **Fastolf** (McFarlane 1957) [abstract]. A captain in France from 1415 to 1439, he made large sums there, brought
  them home and invested them in land. When Bedford ordered a prisoner of his released without ransom, Fastolf
  claimed compensation (*Denis Sauvage v. Sir John Fastolf*, Camden Fourth Series) [abstract]. McFarlane's general
  view that war paid part of the English nobility is [not read] here.
- **Patis.** Garrisons ransomed whole districts. Brest took *patis* from 160 parishes twice a year, even in truces
  (`battle_siege_ransom.md`) [second hand].
- **The peasants' side** (N. Wright 1998) [abstract]. The book studies soldiers and peasants in 1337–1453 from royal
  chancery remissions, and shows "the many ways that French peasants had to oppose or resist the violence of social
  elites". Contamine, Allmand, Sumption and Hewitt were [not read] here. Their figures in the project come through
  `battle_siege_ransom.md` and `economy_lords_military.md`.
- **Frontier careerists** (Lattimore, via `frontiers_and_borders.md`) [second hand]. "Ambitious political and
  military careerists ... who see opportunities for themselves across the border" form "a nexus of border interests
  which resents and works against the central interest".
- **The rulers' side** (Hoffman 2015, review) [abstract]. In his tournament model, frequent war needs a high value
  for the victor's prize, and "the political cost of attempting to win the prize must have been fairly low".
  Merchants helped pay. The prince gains and others pay: the cost does not fall on the one who decides.
- **"The ruling classes liked war"** (Black 1998, Michael Howard's review) [abstract]. Howard sums up Black's
  18th-century evidence that way, and credits him with finding passion, greed and inertia in the archives, with
  statesmen's ignorance and guesswork. Black gives no single cause.

**Who gained, who paid.**
- **Gained:** captains and men-at-arms (ransom, plunder, wages, offices, land granted), the prince (land, claims made
  good, glory), lenders (interest, offices, farms of revenue), and frontier men (plunder, stock, posts).
- **Paid:** peasants (patis, burning, requisition), taxpayers and towns (aids, loans), and sometimes the nobles who
  lost, with ransoms that ruined families.
- **Exposed on both sides:** the crown's own revenue, which war raised by grants and wasted by devastation.

### 2.4 Towns and trade wars

- **The Danish–Hanseatic war, 1361–70** [abstract: Wikipedia].
  - Valdemar IV took Visby in 1361 and the Hanseatic towns declared war, then accepted a truce in 1365.
  - The Confederation of Cologne (19 November 1367) joined Hanseatic towns with towns of Holland and Zeeland. It
    allied with Danish nobles displeased with Valdemar and broke the truce.
  - At the Peace of Stralsund (24 May 1370) the League confirmed its charters, restored Visby's freedom and gained a
    veto over candidates for the Danish throne.
  - Towns made war for privileges and access, made it with a king's own disaffected nobles, and took a voice in the
    succession as their price.
- **The War of Chioggia, 1378–81** [abstract: Wikipedia]. Venice's acquisition of Tenedos (1376–77) threatened
  Genoese access to the Black Sea. Each side backed a rival Byzantine emperor. The war ended at Turin in 1381.
- **Embargo as a step before war** (gazetteer, 1336–37). England's wool embargo on Flanders brought the count's arrest
  of English merchants. The pope's ban on trade with the Mamluks was evaded under licence.
- **Lane on protection rent** [not read]. He treats violence as an industry selling protection, and the rent as the
  trader's gain from cheaper protection than his rivals had. No figure is used here.
- **Towns as war-makers.** Venice and Florence hired troops against Mastino della Scala in 1336–39 (gazetteer).
  Siena paid free companies to go away 37 times in 1342–99 (§1.4).

### 2.5 Church and crusade

- **The Teutonic Order's *Reisen* against Lithuania** (gazetteer).
  - These were yearly winter and summer raids along the Nemunas and into Samogitia, joined by guest crusaders: John
    of Bohemia and Henry XIV of Lower Bavaria in 1337.
  - Crusade worked as a standing licence to raid that drew foreign knights for honour, and the Order built forts
    behind it (Bayernburg, 1337).
- **The Holy League of 1332–33** against the Turkish sea-raiders of Aydin and Menteshe (gazetteer). The church
  organised a naval league against raiding.
- **After 1648, faith "more an enabler than a cause"** (Slantchev) [read].
  - Catholic France paid Lutheran Sweden and then fought Spain and Austria.
  - The Thirty Years War "was not Protestants against Catholics".
- **Housley on later crusading** [not read].

### 2.6 The fiscal-military turn: borrowing, bankruptcy and mutiny

- **Philip II** (Drelichman & Voth 2014) [abstract].
  - He ran debts of more than half of GDP and defaulted four times. He "never lost access to capital markets and
    could borrow again within a year or two of each default".
  - The defaults "were not signs of insolvency". Lending was held together by the bankers' power to cut off his
    "smoothing services": a syndicate of Genoese lenders.
  - A default stopped new lending for a year or two.
- **Mutiny** (`early_modern_state_and_war.md`) [second hand]. The Army of Flanders mutinied 45 times in 1572–1609.
  Castile's *juros* took 65% of revenue by 1543.
- **Tilly, Parker, Glete and Bonney** [not read] this time. The project's figures from them are in
  `early_modern_state_and_war.md`.
- **What credit changed.** It let a ruler start a war before the money was raised. The end then often came when
  lenders stopped, pay fell into arrears, the army mutinied or melted, or an assembly refused a grant. How often the
  purse rather than the battlefield ended a war was not counted in anything I read.

## 3. Steppe and household states

- **Raiding was a business of captives and stock.**
  - About 2 M captives were taken from Poland–Lithuania and Muscovy in 1500–1700 (`steppe_and_household_states.md`)
    [second hand].
  - Muscovy levied a ransom tax at 15 rubles a serf in 1551–1679, and paid tribute of about 26,000 rubles a year in
    1613–50 (`frontiers_and_borders.md`, Khodarkovsky and Hellie) [second hand].
- **Peace was bought, and the buyer chose where the raids went** (`frontiers_and_borders.md`) [second hand].
  - About 1509–12 Sigismund offered the khan 15,000 ducats a year, and the khan turned his raids on Muscovy.
  - In 1598 a Muscovite envoy carried 1,000 gold pieces to buy off a campaign: 700 for the khan and 300 for two
    princes.
  - "Peace there could only be purchased."
  - A khan's raids were sold, and the price went to those who led the men as well as to the khan.
- **The outer frontier strategy** (Barfield 1989, via Temule 2016) [second hand]. Steppe empires raided China to
  extort subsidies and trade, and did not take land. Temule's critique: Ming commanders' retainers raided Mongol camps
  for profit (Ma Fang had 696 retainers), and many Mongol raids were retaliation. Raiding ran both ways and had
  sponsors on both sides.
- **Trade refused** (Jagchid & Symons 1989) [abstract]. Their thesis is that over two millennia "the essential element
  determining whether peace or war existed was trade". They quote the Ming official of 1577 on markets and tribute.
  - After the 1571 settlement with Altan Khan, the horse markets "greatly reduced the Mongol threat". Xuanfu alone
    bought more than 40,000 horses a year by 1578 (Wang & Tian 2022, via `frontiers_and_borders.md`) [second hand].
  - Altan's raid on Beijing in 1550 followed Ming refusals of trade. That is common knowledge in the literature and
    [not read] here.
- **Non-autarky** (Khazanov) [second hand, unverified in `steppe_and_household_states.md`]. Herders needed grain,
  cloth and metal from farmers, by trade, tribute or raid.
- **Tribute held the confederation together** (Di Cosmo 1999) [abstract]. He periodises Inner Asian empires by how
  they drew wealth from outside: tribute empires, trade-tribute empires, dual administration, then direct taxation.
  The khan's power rested on what he could share out, a point the project's note marks unverified.
- **Bloody tanistry** (Fletcher 1979) [not read].
  - In Turco-Mongol succession any male of the house could win the throne, so each succession was fought out. Ottoman
    fratricide "may have evolved from tanistry" [abstract: Wikipedia].
  - Such "generational conflicts were bloody and destructive, but they did not threaten the power and sovereignty of
    the dynastic whole" [abstract: AHA 2017 paper abstract on Ottoman and Mughal princes].
  - The war is the succession, and holds the realm together by choosing the strongest.
- **A campaign holds its following only while it pays.**
  - In north India's military labour market, armed men "chose the conditions of employment and abandoned employers
    who could not deliver salaries or victories" (Kolff, via a summary in ThePrint) [abstract].
  - The project's hordes design took the same idea from steppe sources: cohesion from plunder.

## 4. South and South-east Asia

- **War for people, not land** (Reid 1982, *Europe and Southeast Asia: the Military Balance*, p. 2; the Johor raja
  p. 9) [read].
  - "Wars were seldom fought for the control of any particular piece of territory ... people were more important
    than land."
  - "The physical objective of war (as distinct from status questions which often gave rise to it) was usually the
    seizure of people, to increase the subjects of the conquering king."
  - He quotes La Loubère (1693) on Siam and Pegu: "both parties will carry away whole villages into captivity".
  - The motive was status, and the object was people. "Since wars were fought to increase the available manpower,
    commanders were naturally reluctant to waste the manpower they had in bloody frontal battles."
  - Levies came through aristocrats "who themselves risked losing their most precious resource if their men were
    killed". In 1606 a Johor raja said of his nobles: "each feared to lose his slaves, which are there only wealth".
- **The mandala and deportations** (`other_orders.md`) [second hand]. Lieberman and Wolters were [not read] this time.
- **Tribute refused, then a punitive expedition** (gazetteer).
  - "Ngưu Hống has refused tribute since Minh Tông's expedition of 1329. In the second half of 1337 Hưng Hiếu vương
    marches up the Đà, defeats its forces."
  - Lao bands raided the upper valleys of Nghệ An. The campaigns of 1334 and 1335 against them "did not end them".
- **South Asia.**
  - Kolff's military labour market (§3) [abstract].
  - In the Mughal south, operations came in January–February, "immediately after the winter harvest". In 1694 a
    commander "collected tribute from the zamindars of Tanjore" (a Leiden dissertation citing Gommans) [second hand].
  - Under the Gujarat sultans tribute "was usually collected by military expeditions headed by the king in person and
    these were called mulkgiri or country-seizing circuits". Some local rulers agreed to become the sultan's
    feudatories (Bombay Gazetteer, *History of Gujarat: Musalman Period, 1297–1760*, via a search snippet)
    [abstract].
  - The yearly campaign for tribute is well attested in the literature on the Delhi sultanate, Vijayanagara and the
    Mughals: Stein, Jackson, Gommans, Eaton [not read]. No figures are given.
  - In 1337 the gazetteer has the Hoysala war on the Madurai sultanate and the revolts against Muhammad bin Tughluq.

## 5. China and its neighbours

- **Rebellion was the commonest violence in China's record.** Brecke's Chinese conflicts of 1400–1649 are three
  quarters internal (§1.1). The frontier cases are "Tartar" raids and Japanese pirates [calc].
- **Pacification through trade** (Perdue 2005, reviews) [abstract]. The Qing used trade (cloth, tea) to pacify Mongol
  khans, with "military force ... always an option when trade and the offer of incorporation ... failed". They spent
  silver on garrisons, campaigns and horses, often bought from the peoples they later conquered.
- **The Great Wall as policy, not barrier** (Waldron) [second hand, `frontiers_and_borders.md`].
- **Trade refused** is in §3.
- **Punitive expeditions.** The Ming expeditions into Mongolia (1409–24 in Brecke) and Đại Việt's march on Ngưu Hống
  (§4) punished a breach of an existing tie: tribute withheld, envoys killed, raids. They did not seek land.

## 6. Africa

- **Slaves in place of land** (Thornton 1998, as a review on Project MUSE summarises him) [second hand]. He argues
  that slavery was productive and the major form of wealth-generating property in Africa, that it took the place of
  landed property, and (p. 102) that slave raids were comparable to wars of territorial conquest.
  - Thornton and Heywood estimate that about 90% of those sold into the Atlantic trade were enslaved by other
    Africans [abstract: Wikipedia].
  - War for captives here was war for the factor of production that law let a man own.
- **Warfare tied to state-building, the slave trade and ecology** (R. Reid 2012) [abstract]. I did not reach his
  treatment of cattle raids.
- **Horses for captives** (`other_orders.md`) [second hand]. A horse bought 9–14 captives in Senegambia (Cadamosto).
  Kanem kept some neighbours unconverted to keep the supply of captives open. Lovejoy was [not read].
- **Brecke's African counts** are almost all interstate (§1.1). Raids for captives fall below his threshold or out of
  his sources.

## 7. The Americas and Oceania before contact

- **Mexica tribute war** (Hassig 1988) [second hand].
  - The Mexica state's aim was "political expansion and dominance of and exaction of tribute from other city-states"
    [abstract: Wikipedia].
  - Hassig gives four political purposes for the flower wars, the first being a demonstration of military might
    (via an Aalborg thesis) [second hand].
  - Martin (2022) argues that the need for captives "was not great enough to affect Aztec military strategy"
    [abstract]. Captives for sacrifice were a by-product of tribute war, not its aim.
- **The mourning war** (Richter 1983, WMQ 40: 528–559) [abstract]. Among the Iroquois, war "was one means of
  restoring lost population, ensuring social continuity, and dealing with death". Captives were adopted in place of
  the dead (from his 1992 book) [second hand]. A death in the family called for a raid.
- **Polynesia** (Kirch 2010) [abstract].
  - Hawaiian archaic states had "endemic conquest warfare" with a monopoly of force.
  - A critique adds that "chiefs close to power" made bids for supremacy, while chiefs far from the centre were
    "tempted to assert their independence".
  - Fijian settlement moved to fortified hilltops after about 1300 (gazetteer, Nunn).
- **The Andes** (gazetteer). Hilltop refuges (*pukaras*) multiplied in the Titicaca basin after about 1300, "a time
  of raiding and feud among the herding lordships". Most Andean frontiers in 1337 are endemic raiding, not war.

## 8. Theory, read critically

### 8.1 Fearon: why rational sides fight

Fearon (1995) [abstract]. War is costly, so both sides should prefer some bargain. "Essentially just two mechanisms
can resolve this puzzle on strictly rationalist terms":
- private information about capabilities and resolve, with the incentive to misrepresent it;
- commitment problems, where a side "may be unable credibly to commit to uphold a mutually preferable bargain".

Issue indivisibility is a third, minor mechanism in the article [not read].

- **For the design.** The simulation's courts have both conditions already.
  - **Private information.** A court knows its neighbour through reports of a certain age and grade (the known world).
  - **Commitment.** A minor, a regent, a contested heir or a court whose lords may desert cannot promise to keep a
    bargain. A rising neighbour cannot promise not to use its future strength.
  - Kokkonen & Sundell's finding that successions invite attack fits both.
- **Limits.** Fearon explains why bargaining fails between unitary states. It says nothing of who inside a state
  wants war. Where a captain gains from war and the realm pays, a bargain good for the realm is not one the captain
  prefers. That is agency, not bargaining failure, and it is the larger part of the evidence above.
- **Gartzke (1999)** [abstract]: war is "typically the consequence of variables that are unobservable ex ante, both
  to us as researchers and to the participants". No rule will predict which crisis becomes a war. A design should
  make the openings and let what each side knows decide.

### 8.2 Blainey: optimism

- **The thesis** (Blainey 1973, via reviews) [abstract]. "Wars usually end when the fighting nations agree on their
  relative strength, and wars usually begin when fighting nations disagree on their relative strength" (p. 122, as
  quoted). The things each side weighs include its expectations of what outsiders will do. Chapter 3 is "Dreams and
  Delusions of a Coming War".
- **Historical benchmark** (Wang & Ray 1994) [abstract]. Initiators of great-power wars in the 16th, 17th and 18th
  centuries "won only slightly more than half of the time". In the 19th and 20th centuries they were twice as likely
  to win as their targets. The difference is put down to help for the target and to the length of wars.

### 8.3 The 3-in-10 wars the forecast calls untakeable: optimism or fault?

The forecast reads the true state of the target and computes whether the war can be taken. The AI's decision does
not read the forecast (`ai_war_reads_prospect` is off). It reads its own odds ratio, which counts expected allies
and nothing about the route, the term of service or the money. So "begun against the forecast" today means "begun
against a better-informed estimate than the court used". That is neither Blainey's optimism nor clearly a fault yet.
It becomes one or the other only once the court has its own estimate.

**What would tell them apart:**
1. **Optimism** predicts that the gap between the court's estimate and the truth follows what the court knew. Wars
   begun against the true-state forecast should concentrate where the attacker's reports of the target are old, of
   low grade, or miss allies who joined. With the known world on, the grade and age of the attacker's knowledge of
   the target, at the moment of declaring, should be lower for those wars than for wars the forecast calls takeable.
2. **Fault** predicts no such link. Attackers with charts and fresh reports still begin hopeless wars, because the
   rule never weighs the limits that bind (route, money, term of service).
3. **The defender's side.** If both sides are optimistic, the defender should refuse early peace offers as well. Under
   a fault, the defender, reading the same truth, accepts terms early or is never troubled.
4. **The ending.** Blainey's wars end when the two sides come to agree: after battles or sieges that reveal strength.
   Wars begun by fault end by exhaustion or attrition without any battle that changes either side's view.
5. **The rate.** Initiators won slightly more than half the time in the 16th–18th centuries. The simulation's AI
   attackers win 54% of their wars on the generated world and 60% on Earth (design §P.1). So the 3 in 10
   wars begun against the forecast do not make the game's attackers lose more often than history's did. The overall
   rate cannot tell optimism from fault; only tests 1–4 can.

### 8.4 Others

- **Gat, *War in Human Civilization*** [not read]. Not used.
- **Turchin's asabiya** [not read]. It is used as mechanism only, as the brief asks: cohesion grows on a frontier
  where a group faces a different and dangerous neighbour, and decays in the secure core. The design keeps the
  mechanism (shared threat raises lords' consent to war and lowers feud) and not the cycle.
- **Black, *Why Wars Happen*** (via reviews) [abstract]. Black asks whether wars come from bellicosity in societies
  or from poor diplomacy, and finds the answer in "cultural contexts". The THE reviewer finds "no generally applicable
  rationale". The design should not look for one cause.

## 9. What I could not read

- **Luard (1986).** The archive.org copy was not reachable and no issue table could be seen. His "age of dynasties"
  share is therefore not given.
- **Holsti (1991).** The issue tables (Table 3.3, Table 12.2) were seen only in garbled search snippets. The 14%
  dynastic share is unverified.
- **Unreached books.**
  - Wright, Sorokin, Levy's own book.
  - Brunner, Algazi, the body of Zmora's book and its appendix count of Franconian feuds.
  - McFarlane's essay and Contamine, Allmand, Sumption and Hewitt beyond the project's notes.
  - Housley, Lane, Tilly, Parker, Glete and Bonney beyond the project's notes.
  - Barfield, Khazanov and Fletcher in the original.
  - Lieberman, Wolters, Stein, Jackson, Gommans and Eaton.
  - Thornton's chapter 3, Lovejoy, R. Reid's chapters.
  - Hassig and Kirch in the original.
  - Gat, Turchin and Blainey's text.
- **Unreached articles.** Fearon's full text: copies at Cambridge and the course sites returned HTML or were
  blocked. The Arizona article on Ming refusals of trade was blocked by a bot wall.
- **Not found.** Any count of tribute expeditions per year for an Indian sultanate. Any count of punitive
  expeditions. Any per-decade rate of private wars outside Languedoc, Scotland and Franconia.

## 10. Kinds of violence, 1300–1750

| kind | who wants it | what they gain | what restrains it | how it ends | how common, where, when | sources |
|---|---|---|---|---|---|---|
| **Raid** (no declaration, no siege) | frontier lords and their men; steppe chiefs; sea-lords; garrison captains; young men of a lineage | stock, captives (for ransom or sale), goods; standing with the following | the target's watch and pursuit; paid annuities that send raids elsewhere; a paramount's ban; hostages; the season | the party goes home; reprisal; a gift or annuity; a border-peace clause with judges | the commonest organised violence on every frontier: 6–15 Crimean raids a decade; 529 Japanese raids on Korea 1223–1392; 21 raiding frontiers in 1337 | §§1.4, 3, 4; Subtelny, Khodarkovsky, Barfield via project notes; gazetteer |
| **Feud and private war** | lords and knights; urban factions; exiles | a disputed right, pledge or debt; standing near the prince; revenge | the prince's peace (Landfriede); arbitration; the crown's safeguard; kin who mediate; cost to one's own peasants | arbitration, composition, peace oath; the crown takes a side or licenses | ~100 in Languedoc and Auvergne, 1250–1400; endemic in the Empire to 1495 and after; Scotland 365 in 1573–1625 [unverified] | §2.2; Firnhaber-Baker, Zmora, Kaeuper |
| **Tribute expedition** | the paramount; his captains (shares) | tribute, recognition, captives | distance and season; the cost of the army; subordinates' readiness to pay | payment and homage; or flight and a burnt country | the Gujarat sultans' *mulkgiri* circuits; the Mughal south after the harvest; Mexica expansion | §§4, 7; Bombay Gazetteer; Gommans via a dissertation; Hassig |
| **Punitive expedition** | the paramount whose tie was broken | the tie restored: tribute resumed, hostages, the offender punished; its reputation | distance; the offender's flight; cost | submission or exemplary destruction, then withdrawal; rarely annexation | after refused tribute, killed envoys, raids: Đại Việt 1337; Ming into Mongolia; Muscovy and Crimea | §§4, 5; gazetteer |
| **Succession war** | claimants and their houses; lords who back them for favour; neighbours who see an opening | the throne or a share; a client on the throne; land in the confusion | primogeniture; a recognised heir; kinship; guarantors; the cost of backing a loser | one claimant wins; partition; a client king | 11% of European conflicts in the 1400s; deaths raise interstate onset from ~7% to ~12% a year; every generation in Turco-Mongol houses | §§1.2, 2.1, 3; Kokkonen & Sundell, Fletcher |
| **War of conquest** (with or without a claim) | a crown and its lords; captains who expect grants | land and its revenue, offices to give | cost and credit; lords' consent; guarantors and third parties; kinship | treaty cession; exhaustion; bankruptcy | territory the commonest issue in 1648–1814, 79–80% of such wars moving land; most wars of Latin Europe | §§1.3, 2.6; Holsti via Zacher |
| **War for captives (people)** | kings and aristocrats of thinly peopled lands; the trade's buyers | subjects, slaves, labour for the capital | the cost of losing one's own men; flight to the forest; distance | the army returns with villages; reprisal | the main aim of war in South-east Asia; much of Africa; Iroquois mourning war | §§4, 6, 7; Reid, Thornton, Richter |
| **Trade war** | towns, merchant leagues, a ruler living by tolls | privileges, access, a staple, a rival's exclusion | the trade lost while fighting; the lenders' interest; a common enemy | treaty confirming charters; a voice in the other's succession | Hanse–Denmark 1361–70; Venice–Genoa 1378–81; embargoes before war | §2.4 |
| **Holy war** | military orders, crusaders, ghazis; churches that preach it | land, plunder and honour; indulgences; a following | treaties with the infidel; a common enemy; the cost of guest knights | seasonal; truces; never ended in principle | the Order against Lithuania yearly to 1410; ghazi fronts; Latin naval leagues | §2.5; gazetteer |
| **Rebellion and civil war** | lords, towns or peasants squeezed or excluded; claimants; exiles | redress, privileges, the throne, independence | the crown's force; the cost; arbitration; a common enemy | defeat; terms granted; a new ruler | half of Western Europe's recorded conflicts; three quarters of China's; as deadly as interstate war in the recorded tolls | §§1.1, 5; Brecke [calc] |

## Sources

Read or seen for this note (URLs as fetched in December 2026).

- Kokkonen, A. & Sundell, A. (2017), "The King is Dead: Political Succession and War in Europe, 1000–1799", QoG
  Working Paper 2017:9, https://www.gu.se/sites/default/files/2020-05/2017_9_Kokkonen_Sundell.pdf [read]
- Brecke, P., *Conflict Catalog* (18 variables), *Notes about the Conflict Catalog* (2012), and "Violent Conflicts
  1400 A.D. to the Present in Different Regions of the World" (1999),
  https://brecke.inta.gatech.edu/research/conflict [read; tabulated]
- Zacher, M. W. (2001), "The Territorial Integrity Norm", *International Organization* 55(2): 215–250, Table 1
  [read]
- Mitchell, S. M. & Prins, B. C. (1999), "Beyond Territorial Contiguity", *International Studies Quarterly* 43:
  169–183, pp. 170–171, https://www.saramitchell.org/MitchellPrins1999.pdf [read]
- Slantchev, B., "International Context and the State, 1600–1871", lecture notes, UCSD [read]
- Reid, A. (1982), *Europe and Southeast Asia: the Military Balance*, James Cook University Occasional Paper 16,
  https://nqheritage.jcu.edu.au/690/ [read]
- Firnhaber-Baker, J. (2014), *Violence and the State in Languedoc, 1250–1400*, Cambridge UP, description [abstract]
- Zmora, H. (1997), *State and Nobility in Early Modern Germany: the Knightly Feud in Franconia, 1440–1567*,
  Cambridge UP, description [abstract]
- Kaeuper, R. W. (1988), *War, Justice and Public Order*, Oxford, reviews [abstract]
- McFarlane, K. B. (1957), "The Investment of Sir John Fastolf's Profits of War", *TRHS* 5th ser. 7; Wikipedia,
  "John Fastolf" [abstract]
- Wright, N. (1998), *Knights and Peasants*, Boydell, reviews [abstract]
- Hoffman, P. T. (2015), *Why Did Europe Conquer the World?*, review at EH.net [abstract]
- Black, J. (1998), *Why Wars Happen*, reviews in *THE* and *The Spectator* (M. Howard, 18 April 1998) [abstract]
- Drelichman, M. & Voth, H.-J. (2014), *Lending to the Borrower from Hell*, publisher's description and working
  papers [abstract]
- Jagchid, S. & Symons, V. J. (1989), *Peace, War, and Trade along the Great Wall*, description [abstract]
- Di Cosmo, N. (1999), "State Formation and Periodization in Inner Asian History", *Journal of World History* 10(1):
  1–40, abstract [abstract]
- Kolff, D. H. A. (1990), *Naukar, Rajput and Sepoy*, description and ThePrint summary [abstract]
- Perdue, P. C. (2005), *China Marches West*, reviews (World History Connected; *THE*) [abstract]
- Thornton, J. (1998), *Africa and Africans in the Making of the Atlantic World*, review on Project MUSE [second hand]
- Reid, R. J. (2012), *Warfare in African History*, description [abstract]
- Richter, D. K. (1983), "War and Culture: the Iroquois Experience", *WMQ* 40(4): 528–559 [abstract]
- "A Reevaluation of the Role of War Captives in the Aztec Empire", *Latin American Antiquity* (online 2022;
  author given as Martin in the summaries I saw) [abstract]
- Kirch, P. V. (2010), *How Chiefs Became Kings*; ANU Press, *Transforming Hawai'i*, ch. 1 [abstract]
- Fearon, J. D. (1995), "Rationalist Explanations for War", *IO* 49(3): 379–414, abstract [abstract]
- Gartzke, E. (1999), "War is in the Error Term", *IO* 53(3), abstract [abstract]
- Wang, K. H. & Ray, J. L. (1994), "Beginners and Winners", *ISQ* 38(1): 139–154, abstract [abstract]
- Blainey, G. (1973), *The Causes of War*, via reviews (Kirkus; Hoover) [abstract]
- Wikipedia: Danish–Hanseatic War (1361–1370), Confederation of Cologne, Treaty of Stralsund (1370), War of
  Chioggia, Ottoman dynasty (tanistry), Slavery in Africa, Aztec warfare [abstract]
- Project notes: `diplomacy_and_war.md`, `law_and_justice.md`, `steppe_and_household_states.md`,
  `frontiers_and_borders.md`, `other_orders.md`, `early_modern_state_and_war.md`, `battle_siege_ransom.md`,
  `economy_lords_military.md`; the Earth gazetteers `worlds/earth/src/*/wars_1337.json` [second hand]
