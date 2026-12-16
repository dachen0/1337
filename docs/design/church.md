# The church: sees, tithe, clerical taxes and the papacy (PLAN.md §5.6)

Status: design (RD10). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/church_towns_estates.md` part A
(§1–§6). Builds on the realm, characters (`CharacterFlags.Church`), wages (`Division`), finance, `assemblies.md` and
`structures.md`. Feeds `belief.md`.

## Goal

The church holds a fifth to a third of the land through men who cannot leave it to sons. Each prelate's death opens a
vacancy, and whoever fills it decides whose man holds that land, its levy and its assembly seat. The clergy pay the
crown by consent; the pope sells appointments and justice, and his censures wear with use. Avignon's French leaning,
a schism and a king's eye on church land come out of who holds the seat, who sits in the college and who pays.

## Model

### 1. Church land and income

`ProvinceState.ChurchLand` (0..1) starts by region: England 0.25, Denmark 0.37, Tuscany 0.25; Norway 0.40, Sweden
0.21, France, the Empire and Iberia 0.20 **[unverified]** (§1). Each province lies in a **diocese** whose **see** is a
holder. In `Division` (wages.md) the see receives R × ChurchLand (the lay holder keeps the rest) and 0.35 of the
tithe; the parish clergy (clergy pops) keep 0.65 **[unverified]**. A see spends, as named lines, on its household,
alms, the pope (§4), the crown (§3) and land (§7).

### 2. Sees: holders that do not inherit

A see (later also a great abbey) is a `Lord` with `Kind = See`, `House = −1` and a Church-flagged `Head`. A rich see
has £1,200–4,000 a year (34–114 gold), level with an earl (§1). It holds its church-land share in its diocese; where
it is also territorial lord (the Empire's 53 prince-bishoprics, Durham) it is `ProvinceState.Holder` too, with grip,
levy and courts. Sees are coarse, one per 3–6 provinces.

**Vacancy.** When the head dies the see is `Vacant` and `VacancyDecides` is scheduled. Its income goes to the crown
where the realm has `regalia`, else to the pope; it raises no levy and casts no vote.

**The contest.** Three levers, each a named strength:

| Lever | Strength |
|---|---|
| Royal nomination | `appointment.crown` × crown grip at the see × (1 + papal opinion of the crown / 100) |
| Chapter election | `appointment.chapter` × (1 − crown grip) + weight of the strongest local lord |
| Papal provision | `appointment.pope` × papal authority × (1 − the realm's statute against provisions) |

Starting weights (§3): England- and France-like crown 0.7, chapter 0.2, pope 0.1; the Empire chapter 0.6. Candidates:
a royal clerk, a churchman of the local house, a curialist. The winner is drawn by strength after
30–180 days, unless the crown pays the curia to provide its man: provision was the route and the king's man the usual
result (§3). Every provision pays the pope annates, half a year's income (§2).

**Stakes.** The prelate's loyalty carries "Named by the king" (+15), "Provided by the pope" (−5), "Kinsman of Lord X"
(half his house's loyalty) or "Former royal clerk" (+10); a bishop may serve as chancellor at no cost. The
levy, assembly vote and any electoral vote follow him. Commands: `NominateCmd`, `PayForProvisionCmd`, `KeepVacantCmd`
(the crown keeps the income; clergy loyalty and papal opinion fall monthly).

### 3. Clerical taxation

A **tenth** is 0.1 of church income as assessed at the start (the 1291 *Taxatio* stayed frozen), 0.85 collected (§2).
Consent follows `clergy_consent`: `convocation` (England-like: the prelates' estate, `assemblies.md`); `pope`
(France-like: the pope grants tenths to the king and keeps half at opinion 0, nothing at +50; §2); or `ruler`
(Orthodox, household realms). A tenth the pope keeps feeds belief's "Foreign head".

### 4. The papacy as an actor

`GameState.Papacy`: the pope (an elected Church character), the **seat** (Avignon in 1337), a treasury, **authority**
(0..1), the **college** (cardinals with nation and birth) and an **opinion** of each Latin realm. The pope rules PAP.

**Revenue**, per realm: annates and servitia, Peter's pence (England £199), its share of tenths, and curia fees for
dispensations and appeals (church income × `curia_fee_rate` × authority). Target 200,000–250,000 florins a year,
about 860–1,100 gold [calc at 3s a florin, **unverified**], less than one English lay subsidy (§2).

**Leaning without a script.** Opinion sums named terms: "Power near the seat" (troops and grip within 10 days of it,
against everyone's), "Our men in the college", "The pope is one of ours", "Pays the camera", "Defends (attacks) the
Papal States", "Restricts provisions" (−). Each pope creates about 1.5 cardinals a year, three times as likely from his
own nation; cardinals die by the life table; a conclave needs two thirds. So a French pope at Avignon makes a French
college that elects French popes. The **seat** moves when another scores 25% higher on security, Papal States revenue
collected, and a constant pull of Rome.

### 5. Weapons, their price and their wear

| Weapon | On the target | Cost to the pope |
|---|---|---|
| Excommunication | lords' loyalty "Our lord is excommunicate" −10 × force; claimants +15; enemies gain a war aim | that realm's remittances stop |
| Interdict | its trade with obedient realms ×0.5 (goods seized); its bankers at the curia ruined | the same; statutes against provisions |
| Release from oaths | defection and revolt chances ×2 for lords below loyalty 0 | authority −0.05 if the ruler lasts 5 years |
| Crusade | volunteers, and tenths for the kings who take the cross | keeps 0–50% of the tenths |

Force = authority × (1 − the crown's appointment share) × 0.7^(censures on the target in 20 years). Authority falls
0.03 per ignored censure and 0.3 in a schism, and recovers 1% a year. An interdict works through trade, not piety;
lifting it is a peace term (Florence 1376–78, §4).

### 6. Schism and councils (v2)

A conclave at a seat whose nation differs from the college majority (Rome 1378) splits when a losing third has a
realm of its nation able to protect it. Realms choose an obedience by their ally's choice, against their enemy's, and
by each pope's concessions (a divided papacy sells cheaply, so appointments drift to crowns). After 10 years a
**council** ends the schism if realms with two thirds of Latin church income attend, else adds a pope (Pisa 1409);
crowns may then cut annates and provisions (Bourges 1438).

### 7. Mortmain and the fiscal temptation

Church land grows yearly by 0.0005 × (1 − ChurchLand) × (1 + 5 × last decade's plague deaths) × licence factor (none
1, licensed 0.3, forbidden 0.05) **[unverified]**; licences sell for a year's value. Land that never dies costs lords
reliefs and wardships: above 0.3 the assembly gains the grievance "The church is too rich". **The sum** stays on the
church panel: the sees' rent and tithe a year, their sale value at 20 years' purchase **[unverified]**, and what tenths
take now. In war the crown may sequester alien priories; `belief.md` prices seizing the rest.

### 8. Benefices, courts, orders, other faiths

- **Benefices**, about 2 per 1,000 people (England 9,500; §1): the crown's patronage share pays its clerks, so that
  many royal officials cost no salary; papal provisions of foreigners shrink it (Provisors 1351).
- **Church courts** take marriage, wills and clerks' crimes from royal courts; sanctuary shelters fugitives
  (`justice.md`).
- **Military orders** (TEU, LIV, KNI): realm type `theocracy`, an elected master, grants that are not hereditary,
  brothers from other realms' houses, guests for about 3 campaigns a year until the pagan neighbour converts (§5),
  and commanderies abroad remitting a third of their income **[unverified]**, which hosts can seize.
- **Orthodox:** sees and monasteries hold land alike, but the ruler appoints with a synod, taxes them at will and may
  depose a patriarch.
- **Islamic:** `ChurchLand` is inalienable waqf; the ulema are judges paid from it. Rulers confiscate it when short,
  and elites endow more where confiscation is common.

## UI

Church panel (sees, appointers, income and where it goes, the sum); papacy panel (seat, college, our opinion
breakdown, censures); vacancy dialog (levers, candidates, chances, price of a provision); church-land map mode.

## AI

The crown buys provisions to rich sees, keeps sees vacant when short, asks tenths in war, and restricts provisions
when the pope favours its enemy. The pope censures attacks on the Papal States, his friends or
church land, weighing lost remittances, and mediates between Latin realms. Prelates act as lords.

## Calibration targets

| Target | Value | Source |
|---|---|---|
| Church income at start | ≈ 4.5% of output; ≈ 28% of landholders' income | §1 [calc] |
| Clerical tenth | ≈ 0.42 of a lay subsidy; 0.46 a year over 50 years, up to 3 in a war year | §2 |
| Appointments | crown's man in ≈ 70% of English- and French-like vacancies; chapter ≈ 60% in the Empire | §3 |
| Papal income; pope's share of tenths | 200,000–250,000 florins a year; 0–50% | §2 |
| Interdicts on major powers | 3–5 a century in all | §4 |
| Schism obedience | most realms follow their main ally or oppose their enemy | §4 |
| Orders; crusades | ≈ 3 campaigns a year while the neighbour is pagan; armies of 10,000–20,000 | §5, §6 |

## Implementation notes

**State** (append; bump the save version): `ProvinceState.ChurchLand`, `Diocese`; `Lord.Kind`
(`HolderKind : byte { Lay, See, Abbey, Order, Town }`), `Vacant`, `VacantSince`, `Appointer`, `Assessed`;
`Country.Benefices`, `ProvisorsLaw`, `MortmainLaw`, `Obedience`; `GameState.Papacy` (`Pope`, `Seat`, `Treasury`,
`Authority`, `College`, `Censures`; `Rival` in v2). **Data:** `realm_types` gains `appointment`, `regalia`,
`clergy_consent`, `mortmain`; gazetteer lordships of kind `church` become sees holding provinces;
`common/defines/church.json`. **Events** (1300–1329): `VacancyDecides = 1300`, `PapalThink = 1301`,
`Conclave = 1302`, `CensureReview = 1303`.

**Code:** `Wages.Division`; realm (a head's death vacates a see); finance (tenths, remittances); markets (interdict);
belief (pressure terms).

**Cost** on 5,000 provinces: about 800 sees staggered monthly like lords, a yearly mortmain pass, 60 realms scored
by the pope monthly: under 0.2 ms a month.

**Tests:** flows sum to output; regalia; contest shares within 3 points over 1,000 draws; a tenth yields 0.085 of
assessed income; censure wear; a French pope at a French-reached seat keeps a French college for 50 years;
determinism; save and load.

## First version and later

**v1:** church land in `Division`; sees with vacancies and the contest; tenths; the pope with seat, opinion and
revenue; excommunication and interdict; the sum. **Later:** college and seat moves, schism and councils, crusades,
orders, abbeys, benefices, Orthodox and Islamic variants.

## Open questions

- Sees from the gazetteer (needs E2) or generated at the largest towns?
- PAP's ruler is the pope and `Papacy` holds the spiritual side: agreed?
- The tithe split, mortmain rates and years' purchase need sources.
- Which crown does a see in a composite realm answer to (`titles.md`)?

## Decisions (coordinator, 16 December 2026)

- **Sees.** From the gazetteer where it names them (prince-bishoprics and great abbeys are already lordships there);
  otherwise generated: one see per region, seated at its largest town. The fictional world generates all of them.
- **The pope.** The pope is the ruler of the Papal States polity, and `Papacy` is a separate spiritual actor attached
  to the same character. The seat is a place and need not be in the Papal States (Avignon in 1337).
- **Composite realms.** A see answers to the crown of the title its seat lies in (`titles.md`), not to the person who
  wears several crowns.
- **The tithe split, mortmain rates and years' purchase** stay as placeholders, marked unverified in the defines.
