# Movements of belief, 1300–1740: sourced numbers for tuning

Research for `docs/design/belief.md`.

**Conventions.**
- **read**: the figure was on a page opened for this note.
- **[unverified]**: from memory, or second-hand without a page.
- **[calc]**: my own arithmetic.
- **via WP**: a Wikipedia page that names its historian. These are secondary.

**Limits.** Web search was exhausted early in this session, so only known URLs could be fetched. Publisher sites
(OUP, SAGE, NBER, Iranica, TDV) refused fetches, so the economics papers were read as working papers.

## Parameters

| parameter | suggested value | plausible range | unit | source | conf. |
|---|---|---|---|---|---|
| reformed_cities_hre | 0.24 / 0.55 / 0.56 | 0.55–0.77 by 1600 | share of cities, 1530 / 1560 / 1600 | Rubin (187 cities); Cantoni (249 cities, 77%) | high |
| reformed_territories_hre | 0.20 / 0.36 / 0.52 / 0.63 | | cumulative share of 64 territories, 1532 / 1538 / 1555 / 1600 | Cantoni, Table 5 [calc] | high |
| free_cities_reformed | 0.77 | | share (50 of 65) | Ozment, via Becker–Pfaff–Rubin | medium |
| adoption_logistic_k | 0.05 | 0.045–0.065 | per year, 1520s–1555 | [calc] from the rows above | medium |
| distance_effect | −0.12 | −0.10 to −0.15 | Δ P(adopt) per 100 km from the origin | Cantoni; Becker & Woessmann −0.095 | high |
| neighbour_effect | 0.86 | 0.5–2.0 | Δ P(adopt next period) per unit share of reformed neighbours | Cantoni, Table 6 | high |
| press_effect | +0.11 (1530) / +0.20 (1600) | IV ≥ +0.29 | Δ P(Protestant): press by 1500 | Rubin | high |
| print_competition | +0.06 to +0.09 | IV 0.17–0.34 | per +1 SD log Protestant pamphlets, 1518–21 | Dittmar & Seabold | high |
| bishop_seat | −0.2 | −0.17 to −0.53 | Δ P(adopt) | Rubin; Cantoni | high |
| self_governing_city | +0.3 | +0.29 to +0.33 | Δ P(adopt) | Rubin | high |
| old_local_university | −0.2 | −0.15 to −0.33 | Δ P(adopt) | Rubin; Cantoni | medium |
| territory_size | −0.24 | | Δ P(adopt) per +1 SD of tax assessment | Cantoni | high |
| monasteries_closed | 0.76 | 0.32–0.96 | share closed by 1600 where the lord reformed | Cantoni–Dittmar–Yuchtman, Table II, median [calc] | high |
| seized_income_vs_revenue | 0.15–0.20 | | share of state revenue | Hesse 1/7; Sweden ~1/5 | medium |
| church_land_before | 0.30 | 0.20–0.37 | share of farmland | Württemberg 1/3; Ruppin 26%; Sweden 1/5; `church_towns_estates.md` | medium |
| hussite_church_loss | 0.8 | | share of church estates lost, Bohemia | cs.wikipedia | medium |
| peasants_war_deaths | 0.025–0.03 | | share of the people in the insurgent areas | de.wikipedia | medium |
| exec_per_case | 0.02 | 0.017–0.038 | inquisition cases ending in execution | Spain, Rome, Portugal (via WP) | high |
| heresy_exec_peak | 10–25 | 1–40 | per million people a year, new current | England 1555–58 [calc]; Low Countries [unverified] | medium |
| witch_executions | 50,000 | 40,000–60,000 | Europe, c. 1400–1775 | Levack, via WP | medium |
| pogrom_cold_shock | +0.012 | +0.01 to +0.015 | Δ P(persecution) per −1 SD growing season, on a base of ~0.02 | Anderson, Johnson & Koyama | high |
| morisco_expelled | 0.04 | | share of Spain (Valencia 0.33) | Lapeyre, via WP | high |
| huguenots_who_left | 0.20–0.25 | | share after 1685 | Musée protestant [calc] | medium |
| thirty_years_loss | 0.33–0.40 | 0–0.6 by region | population loss, Empire | Franz and Parker, via Outram and WP | medium |
| war_deaths_by_battle | 0.03 | ≤ 0.05 | share of deaths, 1618–48 | Outram | high |
| conversion_logistic_k | 0.03 | 0.009–0.07 | per year | Bulliet [unverified] [calc]; Bosnia [calc] | medium |
| rumelia_muslim_1530 | 0.19 | | share of households | Barkan [unverified] | medium |
| coerced_conversion_span | 100 | 80–200 | years to a majority (Iran 1501 → c. 1600) | Roy, via WP | medium |
| book_growth | 0.01 | | per year, long run | Buringh & van Zanden | high |

## 1. Dissent before print

**Lollards** (https://en.wikipedia.org/wiki/Lollardy, read; Hudson not reached).
- Heresy became a burning offence in 1401.
- The carriers were craftsmen; Waugh: "little appeal to the upper classes".
- After Oldcastle's rising (1414) a small underground lasted a century:
  - 45 cases in Lincoln in 1506–07;
  - 41 abjurations and 5 burnings in Kent in 1511;
  - about 310 people in London in 1510–32.

**Hussites** (https://en.wikipedia.org/wiki/Hussite_Wars; https://cs.wikipedia.org/wiki/Husitská_revoluce, read).
- Hus was burned in 1415, and 452 nobles sealed the protest.
- The defenestration came four years later, in 1419.
- Five crusades in 1420–31 failed.
- Utraquists were about 70% of Bohemia; Silesia and Lusatia stayed Catholic.
- The church lost about 80% of its estates, and 30–40% of all land changed hands, mostly to the high nobility
  (Catholics too).
- The Czech lands fell from 2.8–3.4m (1400) to 1.5–1.85m (1526).

**Why a state formed in Bohemia and not in England.** Bohemia had:
- noble protection from the first;
- a university turned Czech by the Kutná Hora decree (1409) [unverified detail];
- a German-held hierarchy;
- a weak king who then died;
- church land whose seizure bound the lords.

England had none of these after 1414.

**Other currents** (all via WP):
- Waldensians survived three centuries in Alpine valleys and joined the Reformed in 1532. In 1686 about 2,000 were
  killed and 8,000 imprisoned (https://en.wikipedia.org/wiki/Waldensians).
- Windesheim (approved 1395) had 86 houses of canons and 16 of nuns. The Brethren of the Common Life had about 100
  houses, one of which turned Lutheran. This devotio moderna is a revival that never broke away
  (https://en.wikipedia.org/wiki/Congregation_of_Windesheim).
- Flagellants were condemned on 20 October 1349
  (https://en.wikipedia.org/wiki/Flagellant). They crossed from Austria to Flanders in about five months, about
  7 km a day [unverified dates; calc].
- Fraticelli: nothing quantitative was found.

## 2. Anticlericalism, schism, lost authority

From `church_towns_estates.md`:
- the church held 20–37% of land;
- Avignon took 200,000–250,000 florins a year;
- annates were half a first year's income.

The German grievances grew from 12 (Frankfurt, 1456) to 102 (Worms, 1521)
(https://de.wikipedia.org/wiki/Gravamina_der_deutschen_Nation, read). They complained of annates, reservations for
curial favourites, indulgences as revenue, and money drained to Rome.

Albrecht of Mainz borrowed 30,000 florins for his pallium and kept half of the indulgence proceeds to repay it
(Schaff, https://www.ccel.org/ccel/schaff/hcc7.ii.iii.ii.html, read).

The Schism (1378–1417) split obediences along alliances (https://en.wikipedia.org/wiki/Western_Schism). No measured
effect on revenue was found.

## 3. The Reformation as diffusion

**Rubin** (https://mpra.ub.uni-muenchen.de/31267/1/MPRA_paper_31267.pdf, read), 187 Empire cities:
- 23.5% Protestant by 1530, 54.5% by 1560 and 55.6% by 1600: fast for a generation, then frozen.
- Average marginal effects:
  - independent city +0.29 to +0.33;
  - bishop's seat −0.17 to −0.22;
  - navigable water +0.12 to +0.16;
  - a press by 1500: +0.11 in 1530 and +0.20 to +0.23 later; at least +0.29 with distance to Mainz as the
    instrument.

**Cantoni** (https://econ-papers.upf.edu/papers/1265.pdf, read), 64 territories adopting by:

| | 1532 | 1538 | 1548 | 1555 | 1600 | never |
|---|---|---|---|---|---|---|
| territories (cumulative) | 13 | 23 | 30 | 33 | 40 | 24 |
| mean km from Wittenberg | 194 | 210 | 336 | 324 | 250 | 353 |

Cantoni's effects on the chance of adopting:
- −0.12 to −0.15 per 100 km;
- reformed neighbours +0.86 per unit share, strongest in 1533–38;
- −0.24 per SD of size;
- an ecclesiastical lord −0.53;
- an old university −0.20 to −0.33.

**Dittmar and Seabold** (https://cep.lse.ac.uk/pubs/download/dp1600.pdf, read):
- 34% of 191 cities passed a church ordinance by 1555, flat after the 1540s.
- One SD more Protestant pamphlets in 1518–21 added 6–9 points.
- One more printer cut book prices by 25%.

**Other studies:**
- The Becker–Pfaff–Rubin survey
  (https://warwick.ac.uk/fac/soc/economics/research/centres/cage/manage/publications/260-2016_becker.pdf, read):
  - 50 of 65 free cities adopted;
  - Kim and Pfaff (457 towns): students at Wittenberg or Basel +, at Cologne or Louvain −, aristocratic patrons +.
    Their sizes could not be read;
  - autonomy +, saints' shrines −.
- So a university matters by **which side it serves**: an old one deters at home, a reforming one exports students.
- Logistic fits: k ≈ 0.045 a year for cities (1530–60) and 0.064 for territories (1532–55) [calc].
- Ekelund, Hébert and Tollison's church-as-monopolist thesis
  (https://ideas.repec.org/a/ucp/jpolec/v110y2002i3p646-671.html, abstract) says entry succeeds where feudal rents
  decay. Its test is not significant.

**Print** (https://en.wikipedia.org/wiki/Printing_press; https://en.wikipedia.org/wiki/Propaganda_during_the_Reformation):
- Luther: about 300,000 copies in 1518–20, and 3,183 printings in his lifetime.
- About 4,000 German pamphlet titles by 1530.
- The Twelve Articles: 25,000 copies in two months.
- Urban literacy was 5–10%, so texts were read aloud.

## 4. Church land: the fiscal temptation

**Cantoni, Dittmar and Yuchtman**
(https://researchonline.lse.ac.uk/id/eprint/91319/1/Dittmar_Religious-competition.pdf, read), 3,094 monasteries:
- Under reformed lords more than two thirds had closed by 1600. Closures by territory: Electoral Saxony 92%,
  Pomerania 94%, Hesse 76%, Brandenburg 74%, Württemberg 67%, Baden 32%.
- Hesse: the landgrave took 40% of monastic wealth, a seventh of state revenue.
- Württemberg: the church's third of the farmland was the duke's by 1535, worth 40,000 guilders a year.
- Ruppin: the ruler's share of land went from 21% to 39%.
- Afterwards secular building outpaced church building by about 2:1, and graduates' church jobs fell 12 points.

**England** (https://en.wikipedia.org/wiki/Dissolution_of_the_monasteries):
- About 900 houses with 12,000 religious, holding a quarter of the landed wealth.
- About £150,000 a year came to the crown, less £50,000 in pensions.
- Property worth £90,000 a year was sold by 1547, mostly to nobles and gentry. So about 60% was sold within a decade,
  which bound the buyers to the change [calc].

**Sweden** (https://sv.wikipedia.org/wiki/Gustav_Vasas_reduktion): 13,700–14,000 church farms were taken, an eighth of
the tax units, raising crown income by about a fifth.

**Denmark, 1536:** the bishops were arrested and their estates seized.

## 5. Radicals and their suppression

**The Peasants' War, 1524–26** (https://de.wikipedia.org/wiki/Deutscher_Bauernkrieg, read):
- About 300,000 rebels in bands of 7,000–20,000, and about 1,000 castles and monasteries damaged.
- 70,000–100,000 dead, 2.5–3% of the insurgent areas.
- Most fighting was over in 15 months.
- Princes of both confessions crushed it.

**Anabaptists** (https://de.wikipedia.org/wiki/T%C3%A4ufer;
https://en.wikipedia.org/wiki/M%C3%BCnster_rebellion):
- About 1,000 named martyrs, probably twice that in fact.
- Münster (1534–35) cost about 3,000 dead.
- An apocalyptic, egalitarian current is persecuted by every authority and survives only as quietist separatism.

## 6. The Catholic response

- **Trent** met in three periods, 1545–63 (https://en.wikipedia.org/wiki/Council_of_Trent).
- **Jesuits** (https://en.wikipedia.org/wiki/Society_of_Jesus): 74 colleges approved by 1556, of which about 35 were
  working [unverified]. About 372 by 1615 and 669 by 1749 [unverified]. That is roughly 6 new a year from 1556 to
  1615 [calc].
- **The Index** of 1559 banned all works of about 550 authors.
- **Poland, c. 1570** (Urban, via https://en.wikipedia.org/wiki/Reformation_in_Poland):
  - Protestants were half the magnates, a quarter of the nobles and townsmen, and a twentieth of the peasants, with
    over 700 congregations;
  - few were left among the senators by 1650 [unverified];
  - the Arians were expelled in 1658.
- **Bohemia after 1620** (https://en.wikipedia.org/wiki/Bohemian_Revolt):
  - the estates had been almost all Protestant;
  - 27 leaders were executed in 1621, and only Catholicism was allowed from 1624;
  - 150,000–200,000 emigrated and half the land changed hands [unverified].
- **Pattern:** reconversion takes the nobility first (confiscation, office, exile), then schools the next
  generation. It takes one to two generations.

## 7. Confessional war, settlements and toleration in practice

**France** (https://en.wikipedia.org/wiki/French_Wars_of_Religion; https://en.wikipedia.org/wiki/Huguenots):
- About 2m Calvinists in 1562 (about 10%), including more than half the nobility.
- Eight or nine wars in 1562–98, with 2–4m dead of violence, famine and disease.
- St Bartholomew's killed 5,000–10,000 in all.
- Under Nantes the Huguenots shrank to 7–8% by 1600 and 0.8–0.9m by 1685.

**Nantes and the revocation** (https://en.wikipedia.org/wiki/Edict_of_Nantes;
https://museeprotestant.org/en/notice/the-huguenot-refuge/):
- Nantes (1598) gave 150 places of refuge (paid at 180,000 écus a year) and worship where it existed in 1597.
- The arms were gone by 1629, and the revocation followed 56 years later (1685).
- 160,000–200,000 left: 70,000 to the Dutch Republic, 40,000–50,000 to England, about 20,000 settled in
  Switzerland, and 20,000 went to Brandenburg.
- Hornung (https://www.aeaweb.org/articles?id=10.1257/aer.104.1.84, abstract) finds lasting productivity gains in
  Prussian textile works.

**The Empire.**
- Augsburg (1555) let each prince choose between Lutheran and Catholic, with a right to emigrate and the
  ecclesiastical reservation (https://en.wikipedia.org/wiki/Peace_of_Augsburg).
- The Palatinate changed official faith five times from 1556 to 1685.
- Westphalia fixed 1624 as the normative year.
- In practice (Kaplan not reached): 240 Palatine churches were shared from 1698, then split 5:2 in 1705; Alsace had
  about 50 shared churches (https://de.wikipedia.org/wiki/Simultankirche). Dutch Catholics worshipped in clandestine
  churches under rules on visibility.
- England in 1676 had about 4% Nonconformists and 0.5% Catholics [calc from the Compton census ratios,
  https://en.wikipedia.org/wiki/Compton_Census].

**The Thirty Years' War** (Outram, https://eprints.whiterose.ac.uk/385/1/outramq1.pdf, read in full):
- Losses of 33% in towns and 40% in the countryside (Franz); Parker has 18–20m falling to 11–13m.
- Mecklenburg, Pomerania and Württemberg lost about half; Bohemia lost 27% (Wilson, via WP).
- Local death returns: plague 64%, hunger 12%, military action 3%.

**Ottoman pressure.** Iyigun (https://ideas.repec.org/a/oup/qjecon/v123y2008i4p1465-1494..html, abstract): Ottoman
pressure lowered Protestant–Catholic clashes, and each Ottoman engagement more than halved the length of
intra-European wars.

## 8. Persecution and expulsion

**Inquisitions** (via WP: https://en.wikipedia.org/wiki/Spanish_Inquisition,
https://en.wikipedia.org/wiki/Roman_Inquisition, https://en.wikipedia.org/wiki/Portuguese_Inquisition):
- Spain, 1540–1700: 44,674 cases, 826 executed in person (1.85%). About 2,000 were executed before 1530 (Kamen),
  then about 1,000 in 1530–1630 (Monter).
- Rome: 51,000–75,000 cases and about 1,250 death sentences.
- Portugal: 31,457 sentenced and 1,183 burned.

**Heresy executions.**
- England burned 280–287 in 1555–58, mostly artisans of the southeast
  (https://en.wikipedia.org/wiki/Marian_persecutions): about 25 per million a year [calc].
- Monter counts about 3,000 heresy executions in Europe in 1520–65, 1,300 of them in the Low Countries
  [unverified].
- Spain after 1540 ran at about 0.7 per million a year [calc].

**Witch trials.**
- Leeson and Russ (https://ideas.repec.org/a/wly/econjl/v128y2018i613p2066-2105.html, abstract): 43,000 tried in 21
  countries; trials follow confessional competition more than weather or income.
- About 100,000 prosecuted and 40,000–60,000 executed, 75–85% of them women, peaking 1560–1630
  (https://en.wikipedia.org/wiki/Witch_trials_in_the_early_modern_period).
- Southwest Germany, 1561–1670: 3,229 executed, 2,527 of them in Catholic lands.
- Scotland: about 4,000 accused in 1563–1736 (https://witches.hca.ed.ac.uk/), about 4 per 1,000 [calc].

**Jews and Moriscos.**
- Anderson, Johnson and Koyama (https://academic.oup.com/ej/article/127/602/924/5069222, abstract): 1,366
  persecutions in 936 cities, 1100–1800. A cold shock raised the risk by 1–1.5 points on a base of about 2%, most in
  weak states.
- Spain 1492: of about 300,000 of Jewish origin, more than 200,000 were already converts, and 40,000–100,000 left
  (https://en.wikipedia.org/wiki/Alhambra_Decree).
- Moriscos, 1609–14 (https://en.wikipedia.org/wiki/Expulsion_of_the_Moriscos): 275,000–300,000 left, 33% of
  Valencia, where 116,000 were shipped in three months.
- Granada's Alpujarras revolt (1568–71) grew from 4,000 to 25,000; about 80,000 were then deported.
- Chaney and Hornbeck (EJ 2016) find a slow recovery in the emptied districts [unverified summary].

## 9. Conversion over generations

**Bulliet's Iran** [unverified table]: 2.5% by c. 762, 16% by 820, 50% by 875, 84% by 930, near all by c. 1009. That
gives k ≈ 0.03 a year [calc]. WP has "80% or more" by about 950 (https://en.wikipedia.org/wiki/Islam_in_Iran). Other
lands lag by 50–100 years; Egypt's Muslim majority may only date from the 14th century [unverified].

**Ottoman lands.**
- Anatolia still had a Christian majority about 1121 (Vryonis, via https://en.wikipedia.org/wiki/Turkification), and
  was about 92% Muslim by the 1520s [unverified].
- Rumelia: about 19% Muslim households in 1520–35 [unverified].
- Bosnia: about 0.9% (1468) to 46% (c. 1530) [unverified], then two thirds by 1624
  (https://en.wikipedia.org/wiki/Sanjak_of_Bosnia). That is k ≈ 0.07, then 0.009 [calc]: about 60 fast years, then a
  plateau. Poorer villages converted more, to escape the poll tax (Kukić and Arslantaş, in `church_towns_estates.md`).
- Balkans: about 35–39% Muslim by the 1830s.

**Ireland** (https://en.wikipedia.org/wiki/Reformation_in_Ireland):
- About 90% spoke Irish, and the Irish Old Testament came only in 1680–85.
- Priests were trained abroad, and reform came with conquest.
- Catholic land fell to 14% by 1703 and 5% by 1780, but the people stayed about three quarters Catholic
  [unverified].
- Dispossession without conversion.

**Granada:** still mostly Morisco in 1568, 70 years after forced baptism.

## 10. Islam: orders, rival states, revivals

**The Safaviyya** (https://en.wikipedia.org/wiki/Safavid_order; https://en.wikipedia.org/wiki/Ismail_I, read):
- A Sunni Sufi order under Safi al-Din (1301–34), with a headship that was hereditary for two centuries.
- It turned militant and ghulat under Junayd and Haydar (1447–88), both killed in battle.
- 7,000 Qizilbash of seven Turkmen tribes gathered in 1500 and beat an army about four times larger. Tabriz fell in
  1501, and Ismail claimed to be the Mahdi.
- From order to state took 200 years; from the militant turn, 54.
- Shi'ism was imposed by decree, with perhaps 20,000 killed at Tabriz and about 4,000 of a rival order in Fars.
  Scholars were brought from Jabal Amil.
- A majority by about 1600 (https://en.wikipedia.org/wiki/Safavid_conversion_of_Iran_to_Shia_Islam).

**The Ottoman answer** (https://en.wikipedia.org/wiki/Ottoman_persecution_of_Alevis;
https://tr.wikipedia.org/wiki/Kalender_Çelebi_İsyanı):
- Qizilbash were deported to the Morea.
- Şahkulu (1511) killed the grand vizier.
- Selim I's "over 40,000" killed in 1514 rests on one narrative source.
- Kalender Çelebi (1526–27) peaked near 30,000 and ended when the Dulkadir sipahis got their timars back.
- Ebussuud's fatwas made the Qizilbash heretics. Sunnitisation from the 1530s ordered village mosques [unverified
  detail].

**Kadızadelis** (Zilfi, via https://en.wikipedia.org/wiki/Kadizadeli):
- Istanbul mosque preachers from about 1630, against Sufi rites, coffee and tobacco, patronised by Murad IV.
- Their leaders were exiled in 1656, and the movement faded after 1683.

**Messianic movements.** All ended or went underground once the leader was taken:
- Bedreddin (1416): about 6,000 at Karaburun and about 2,000 executed, in an interregnum
  (https://en.wikipedia.org/wiki/Sheikh_Bedreddin);
- Sabbatai Zevi (1665–66): converted under arrest, followed by about 300 families;
- the Mahdavis and the Nuqtavis [details unverified].

**Mamluks** (https://en.wikipedia.org/wiki/Ibn_Taymiyya; https://en.wikipedia.org/wiki/Copts): Ibn Taymiyya was
jailed five times for doctrine. Riots and anti-dhimmi decrees (1301, 1321, 1354) drove Copts to convert, and their
majority was gone after the 14th century.

**Orders and the state.** The Bektashis served as the Janissaries' order and spread Islam in Albania
(https://en.wikipedia.org/wiki/Bektashi_Order). Dervish lodges settled frontier land (Barkan) [unverified].

## 11. Literacy and books

Buringh and van Zanden (https://www.iisg.nl/bibliometrics/books500-1800.pdf, read): printed books per 1,000 people a
year.

| | 1454–1500 | 1501–50 | 1551–1600 | 1601–50 | 1651–1700 | 1701–50 |
|---|---|---|---|---|---|---|
| Germany | 4 | 21 | 43 | 54 | 79 | 100 |
| Netherlands | 8 | 14 | 34 | 139 | 259 | 391 |
| Britain | 2 | 15 | 27 | 80 | 192 | 168 |
| France | 3 | 30 | 34 | 52 | 70 | 59 |
| Italy | 7 | 21 | 51 | 42 | 56 | 48 |
| Spain | 1 | 4 | 4 | 9 | 14 | 19 |
| Poland | 0 | 0 | 1 | 6 | 6 | 10 |

Literacy, % (late 15th century / 17th century / 18th century), same source:

| | late 15th | 17th | 18th |
|---|---|---|---|
| Britain | 5 | 53 | 54 |
| Germany | 9 | 31 | 38 |
| Netherlands | 17 | 53 | 85 |
| France | 6 | 29 | 29 |
| Italy | 15 | 23 | 23 |
| Spain | 3 | 5 | 8 |
| Sweden | 1 | 23 | 48 |
| Poland | 0 | 3 | 5 |

Becker and Woessmann (https://docs.iza.org/dp2886.pdf, read): Protestant Prussian counties had literacy 10–19
points higher in 1871.

## 12. Loyalty and legitimacy

- **Nexon** (https://press.princeton.edu/books/paperback/9780691137933/the-struggle-for-power-in-early-modern-europe,
  read): religious movements made "crosscutting networks" that defeated rulers' divide-and-rule bargains in
  composite states. Revolt came where faith fused with local privilege (my reading [unverified]).
- **Johnson and Koyama** (https://eh.net/book_reviews/persecution-and-toleration-the-long-road-to-religious-freedom/,
  read): weak states rule by identity and grant revocable toleration; state capacity brings general rules.
- No quantitative study of rulers who changed faith and faced revolt was found. Cases: Henry IV (1593), Bohemia
  (1619), England (1688).

## 13. Patterns for the model [calc]

1. Before print, a current spreads at walking pace within a language, and survives persecution only underground or
   in refuges.
2. Dissent makes a state where nobles protect it, a university carries it, the hierarchy is foreign and church land
   is there to take.
3. With print, adoption runs at k ≈ 0.05 a year for 30–40 years, then settlements freeze the map. Change after that
   comes by converting nobles, schools, exile and expulsion, over one to two generations.
4. Adoption closes about three quarters of monasteries, and the income is worth a seventh to a fifth of state
   revenue.
5. Persecution executes about 2% of those tried: 10–40 per million a year while a current is new, under 1 later.
6. Confessional war kills mostly through disease and hunger.
7. Conversion under a ruling faith is logistic with k ≈ 0.01–0.07. It is fast where taxes and office reward it,
   near zero where the minority keeps its own clergy and a grievance over land, and about a century under coercion.

## Not verified

- Hudson's tallies; Šmahel and Fudge on Tábor.
- Monter's totals; Jesuit counts after 1556.
- Kim and Pfaff's effect sizes; Kaplan's text.
- Barkan's and Bulliet's tables.
- Bohemian emigration after 1620; Irish population shares.
- Hornung's and Chaney and Hornbeck's coefficients.
- Territories that changed confession after 1555.
