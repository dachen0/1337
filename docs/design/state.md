# How states grow: capacity held by someone (PLAN.md §5.8, §5.9; pillars 5, 7, 8)

Status: design (D-S). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/early_modern_state_and_war.md`
(cited State §n, table A or B), `crown_finance.md`, `church_towns_estates.md`, `law_and_justice.md`,
`steppe_and_household_states.md`, `unions_and_titles.md`, `structure_and_agency.md` (R§n), `rule_and_information.md`.
Builds on the realm, crown finance (`sim/Systems/Finance.cs`), assemblies, justice, armies, church, towns, titles,
hordes and households, structures, wages, risings, money, markets, orders and news, and know-how (PLAN.md §5.7).
In code the system is `Collection` and `Offices`, never `State`, which already means the game state.

Numbers: **read** = read in a source for this work or marked read in the research cited; **[calc]** = my arithmetic;
**[unverified]** = recalled or second-hand. Unmarked constants in formulas are tuning defaults, not history.

## Goal

The crowns of 1337 live off domain, customs and dues, war grants, service and loans. By 1737 some tax a tenth of output
yearly through their own officers, keep forces in peace and borrow at 3–5%; others have sold or farmed their taxes,
been starved by noble assemblies, or rule realms that each pay what their estates allow. This design says how the
pieces already designed add up to that, with no script, date or assigned road:
1. Capacity is six things (knowing, collecting, consenting, commanding, borrowing, keeping force), each **held by
   someone** whose interest then binds the crown.
2. Growth is a sequence of **bargains**, cash now against cost later, weighed at the crown's own borrowing rate, so
   most crowns choose what is cheap now (§2.5, AI). War forces new revenue; some of it stays (§3).
3. For every tax the player reads the chain from taxpayer to treasury and what each hand keeps (§0, UI).
4. Capacity is **spatial and non-transferable by conquest**. A title may change hands while its registers, collectors,
   assemblies, courts and creditors remain. The new crown must bargain with that chain or build a replacement locally.

## The 1337 start is a local ledger

The Earth scenario must not create local government from one country-wide archetype. Every land province resolves a
dated bundle of facts, but the bundle is not a runtime `GovernmentType`. It initialises the systems that own those
facts and then disappears:

| channel | the starting fact | runtime owner |
|---|---|---|
| possession | crown land, lay lordship, town, church, order, clan, governor or community | `Holder`, lordships, towns, church, orders |
| revenue | due or tax, register, collector, purse, exemptions, pledge and required consent | `Collection`, offices, assemblies, finance |
| justice | applicable law, first court, appeal and immunity | justice, privileges, constituent title |
| force | fort holder, garrison, levy or troop obligation, command and service limit | realm, armies, forts |
| religion | protected institution, property, jurisdiction and appointment right | belief and church |
| market | toll, mint, customs boundary, staple or access privilege | markets, money, towns |

Author the history in layers because a province is too small for some institutions and too large for others:

1. a constituent title or realm supplies a documented default;
2. a historical fiscal, legal or administrative region overrides the channels it actually governed;
3. a named jurisdiction or province overrides only its exceptions.

Thus a bishopric can replace the holder and court without inventing a separate customs system, while a chartered port
can retain the surrounding lord's land law but use its own collector and militia. Every province resolves every
channel, but identical regional facts are stored once. In the fictional world the realm type supplies all defaults.

The source files are `worlds/earth/src/*/governance_1337.json`, compiled to
`worlds/earth/history/governance.json`. A record has `id`, `as_of`, `regions` or `provinces`, optional `holder`, the
channels it overrides, guarantees, `sources` and a confidence of `read`, `inferred` or `fallback`. It may refer to an
entry in the existing `lordships_1337.json`. Validation rejects contradictory holders or references and reports
coverage by confidence and channel. A realm type may fill an unresolved field, but the report names that fallback.

The current Earth loader already seeds historical realm types, crown provinces and great lordships. It currently
turns church lands, towns, orders and non-hereditary governorates into generic lords and does not execute their
`kind`, `hereditary` or `autonomy` as local government. That is an interim representation, not the target. Migrate
each kind to its owning system as those systems land; do not add more behaviour to the flattened proxy.

## Model

### 0. The chain from taxpayer to treasury

Revenue comes through **rows**, one per (realm, channel, region). Channels are data:

| channel | base | who pays (wages' `Division`) |
|---|---|---|
| domain | rent of crown land (the realm's crown take) | tenants |
| dues | lords' owed share × compliance (`realm.md`) | lords |
| direct | assessed taxable output, hearths or heads (§1.1) | peasants and burghers, less the exempt |
| customs | duties on flows crossing the border (`markets.md` `ExportDuty`, `ImportDuty`) | merchants |
| excise | sales of salt, drink, meat and cloth in market towns (`markets.md`) | town consumers |
| church | clerical tenths (`church.md`) | clergy |

Each row has one **collector** and up to two other hands: a **community** apportioning a quota (parish or town) and
**creditors** paid at source (pledges, §1.5). Monthly, gross paid by taxpayers G = rate × base × Seen × σ (σ is the
collector's squeeze); each hand keeps k of what reaches it; pledges P are paid next; the treasury gets
N = G·Π(1 − k) − P. Salaries and gages are charges shown beside the row. Share reaching the treasury q = (N + P)/G.

**On conquest, preserve the chain.** Reassign the row to the transferred or constituent title, not automatically to
the victor's ordinary treasury. Its register, consent, collector, office body, farm, pledge, exemptions, arrears and
custom remain. A submitting collector can remit under the settlement. A hostile one can withhold or flee. Replacing
one creates a new body with salaries, a local seat and the learning ramp in §2.4. The victor's administration practice
caps what its officials know how to do, but it does not create accounts or trained agents in a new region.

| collector | σ | keeps k | cash now | accounts | p (§5) | forms |
|---|---|---|---|---|---|---|
| lord (dues) | 1 | 1 − owed × compliance (realm) | – | none | via loyalty | the lord |
| community quota | 0.95 | 0.03, plus growth above the quota | – | the quota only | 0.2 | town, parish |
| estates' receivers | 1 | 0.40 − 0.35·d (assemblies §5) | – | to the estates | 0.1 | the assembly |
| farmer | 1.10 (lease ≤ 3 y), 1.05 (≤ 9 y), 1.0 (life) | G − price (§2.3) | advance | bids reveal yield | 0.3 | farmers' company, notables |
| venal body | 1.03 | fee share f + withheld (1 − c_v) | sale price | 0.3 | 0.15 | officers' body |
| salaried body | 1 | 0.02 + 0.25·(1 − A); salaries 0.03 of G | – | 1 | 1 at pleasure, 0.7 for a term | officials |
| grantee (register) | 1 | all, owing riders (`hordes_households.md` B1) | – | the register | 0.5 | grantee body |

c_v = 0.97 − 0.2·F, with F the realm's fiscal pressure (`structures.md` §1); A is administration depth (§1.2).

[calc] A channel grossing 100 a year at F = 0.3: a 6-year farm pays 82 on 105 paid, about 76 after interest on the
advance the crown lives on; venal receivers with f = 0.10 pay 84 on 103 and paid the crown for their offices; salaried
officers pay 78 at A = 0.3, 85 at 0.6 and 89 at 0.75 on 100. Salaried collection pays only where administration is
already deep: Ertman's timing (R§3) in a line.

What hands keep is income for the holders' class in the region (farmers and venal officers: burghers or nobles by
data; officials: burghers), so wages' ΣW + R + T + X = Y holds with X = Σ G by payer. Risings' "New tax" reads G per
head, so a farmer's squeeze raises unrest where the treasury sees nothing of it.

### 1. Six capacities

| capacity | state | grows by | decays by | held by | costs |
|---|---|---|---|---|---|
| Knowing | `Assessed`, `Exempt` per province; presence at markets | surveys, accounts, bids | prices and output leaving a frozen register | who made the register | survey; lords' grievance |
| Collecting | collector per row; bodies' fee shares, compliance; A | years in use; conversion | sales of offices; F; occupation | lords, farmers, officers, estates | salaries, gages, fees |
| Consenting | per row `Consent`, `CustomYears` | grants; perpetuation; custom | lapse; levying without consent | the assembly | concessions |
| Commanding | crown reach; commissions | royal justice R; commissioners | grip; governors rooting | commissioners, governors | salaries; lords' grievance |
| Borrowing | loans, annuities, pledges; Credit depth | repayment on time; funding; guarantees | default; mortgaged rows | creditors | interest |
| Keeping force | companies kept in peace, and who owns them | long wars; keeping cheaper than disbanding | peace and F | colonels, corps, communities | pay |

**1.1 Knowing.** Direct taxes fall on a register: each province has `Assessed` (taxable output in money of the
survey's year) and `Exempt` (privileged share); Seen = Assessed·ρ / Taxable, with ρ from `money.md`.
- `SurveyCmd(country, region)` takes (1 + 2·(1 − A)) × (1 + courier days / 20) years, costs a month of the region's
  direct tax each year, and sets Assessed = Taxable × (0.5 + 0.4·A − 0.3·hide), where hide is the power share of the
  region's lords who are exempt or aggrieved. Each lord gets "Our lands surveyed", −3 to −10 by his assessed rise over
  his income. Where the estates apportion a frozen quota (England's 1334 fifteenth and tenth, the 1692 land tax:
  State §6), the register is theirs and only a grant moves it.
- **Accounts.** Rows collected by salaried bodies close 3% of the Assessed–Taxable gap a year; farms with three or more
  bidders reveal the expected yield; venal bodies and lords reveal nothing.
- **Presence.** Indirect channels need no register: Seen = the collector's grip at the market town (1 where the town
  collects for itself). The excise suits small, urban, compact realms and fails in large rural ones (State §8.2, §8.6).
- **Overassessment** (Seen > 1, after a plague or sack) becomes arrears and a risings term "Assessed beyond our means"
  (15 × (Seen − 1)) until an `AbateCmd` (a survey that can only lower). **Exemption is sold, not given**: by realm data
  and capitulations (Koszyce 1374: nobles' land tax 2 groszy a łan, read); an exempt office removes 10 people's output.

**1.2 Collecting.** The chain (§0) and offices (§2). A is `structures.md` §6's administration practice; this design
defines its use, as `assemblies.md` did for the assembly: u = Σ N·w / Σ N over rows, w = salaried 1, venal 0.6,
estates 0.5, community 0.4, farmer 0.3, grantee 0.2, lord 0. A is capped by the capital's administration and
book-keeping practices (§5.7). Where the crown appoints bishops, benefices pay its clerks (`church.md` §8).

**1.3 Consenting.** Each row has `Consent`: Ordinary (domain, dues, customs for life), Granted (until a date,
`assemblies.md`), Perpetual (granted without term, or kept where no consent is needed) or Imposed (yield × 0.5 and the
assembly's penalties). After 20 `CustomYears` a tax is custom and members' Burden term for it is halved.

**1.4 Commanding.** Crown reach = max(crown grip, 0.7·R, commission), extending `justice.md` §3. A **commission** is an
office at pleasure (intendant, corregidor, sanjak-bey, `orders_news.md`'s lieutenant): presence 0.5 + 0.3·A in its
region, bodies' compliance +0.1 and accounts 0.6, a salary of 20 unskilled yearly wages; lords "A commissioner over
us" −3, venal bodies "Commissioners override our offices" −5 (governors served about 1.5 years, lieutenants 2.5; read,
rule_and_information A8). A **governorship** given to a great lord costs no salary but after 15 years in one house is
heritable in practice (`hordes_households.md` B7's rule, applied to every realm type).

**1.5 Borrowing.** Finance's loans stay. Added:
- **Annuities**: perpetual loans secured on a row, guaranteed or not by an assembly or a town. `LoanRate` lines:
  "Secured on the excise of X (cover 1.8)" −0.01·(cover − 1), at most −0.02; "Guaranteed by the estates" −0.04·d
  (assemblies §7); "Our lenders sit in the estates (40% of the weight)" −0.03 × that share; "Sold on the exchange"
  −0.01·Credit where a bank town lies in the realm; "Farmers and officers stand between us and the revenue" +0.03 ×
  the row's farmed and venal share. Floor 2.5%.
- **Pledges** pay a share of a row to a creditor at source (Castile: 0.65 of regular revenue to juros by 1543, read,
  Elliott via Tilly). **Anticipations** spend advances on farm leases not yet begun.
- Office sales and life farms are borrowing never repaid (§2), shown on the debt screen at their capital. Credit
  depth's use (structures §6) is debt serviced on time; a funded national debt (0.7) needs assembly depth ≥ 0.6 or a
  merchant regime whose lenders govern (`towns.md` §4).

**1.6 Keeping force.** Companies kept over winter feed structures' standing-forces depth. Held as **proprietary** (a
colonel paid per man on paper keeps the gap, effective 0.6 of paper, State B, low), **regie** (crown commissaries pay
and feed: 0.85; needs A ≥ 0.5), **allotted** (communities keep a soldier: Sweden from 1682, four farms a soldier, State
§3; needs a register) or **corps** (households B4). A company is kept while its yearly cost is below: chance of war in
5 years × (raising cost + months lost) + arrears owed on discharge + idle soldiers' disorder (`justice.md` §4). Peace
strength is 0.4 of war (State: war 2–3× peace); "the trigger was always a long war" (State §3).

### 2. Offices as things held

**2.1 What an office is.** Great offices (chancellor, treasurer, chief minister, constable, governor, farmer-general;
at most 8 a realm) are held by characters. Others are **bodies** of untracked holders per (function, region), as for
grantees: `{Function, Tenure, Holders, Capital, Gages, FeeShare, Compliance, Grievance, HolderClass}`. Functions:
collect, account, judge, command, army, court; tenures: pleasure, term, life, venal, heritable. A body is an interest
group (`structures.md` §3) weighted by its capital and the revenue passing through it.

**2.2 Sale.** `SellOfficesCmd` creates offices adding Δf to a body's fee share (and gages if offered), at
P = Y·ΔI·(1 + 0.5·E): ΔI is the new yearly income; Y = 1 / the realm's town rentes rate (`towns.md` §4: 4–12.5%, so
8–25 years' purchase); E is noble crowding, since offices are places for sons and confer rank. The buyer lends at his
safest rate because he holds the collateral in his own hands, so each sale costs the crown about 1/Y plus exemptions,
6–9% [calc], against 15–25% for a prince's loan (`crown_finance.md`). Each sale is cheap; the sum hollows collection:
- the fee share climbs (France: 4,041 officers in 1515, 19,400 in 1573, about 40,000 in 1665, R table, medium; 51,000
  venal offices before 1789, read, WP Venality) and holders leave the base (`Exempt`);
- compliance falls 0.1 once f > 0.25; sales above half the office market (2 × the towns' lending capacity) in a decade
  cut Y in proportion. Sales brought a quarter to a half of French ordinary revenue in the 1620s–30s [unverified,
  Bonney]; a Paris councillor's seat cost 100,000 livres in 1665 (read, law_and_justice §3).
- **Heredity** (`SellHeredityCmd`): the body pays 1/60 of its capital a year (the paulette, 1604, read WP); capital
  ×1.25, and the crown can no longer refill vacancies.
- **Redeem** (`RedeemOfficesCmd`): repay the capital; fees, gages and exemptions end. It pays only when the crown can
  borrow below the sale's effective rate: cheap credit redeems, dear credit sells.
- **Abolish** without repaying: a default on the body (default memory +0.5; body grievance −5 × capital / its yearly
  income, at most −60; every body's compliance −0.1 for 10 years). A body with a town or court behind it may rise, as
  the office-holders did in the Fronde (1648, State §7).
- **Registration** (v2): a judging body whose capital exceeds a year's revenue must register new taxes and offices in
  its area (an `Interests.Agreement`), or the crown overrides it at a loyalty cost. Venality makes its own veto player.

**2.3 Farms.** `FarmCmd(country, row, years)` auctions a row among the realm's farmers (merchants and bankers with
capital, notables, a farmers' company once one holds several rows). Bid = E[G]·(1 − 0.10 − m), margin m = 0.12,
+0.05 at war, +0.05 × default memory, +0.05 with fewer than three bidders (margins 10–20%, State §6 [unverified]). The
farmer advances a quarter to a full year's price at his rate (10–25% on advances, State B [unverified]). A lease ends
on `FarmLeaseEnds`; `ResumeFarmCmd` ends it early by paying the farmer's expected profit for the rest. A **life farm**
(the malikâne, from 1695, read WP) sells the row for 2–8 years' profit down (Genç [unverified]) and a fixed rent; after
20 years in one hand it raises a notable (B7). Iltizam contracts were usually yearly (read, WP). The Ferme générale
(from 1680; one lease from 1726) ran six-year leases with 40 farmers, about 700 central staff and 25,000 agents, and
brought more than half of royal revenue by 1789 (read, WP).

**2.4 Salaried collection.** Officers at pleasure or for a term earn about 2.5 unskilled yearly wages [unverified]:
one per 2,000 people for direct taxes, one per 1,000 townspeople for excise [calc from Brewer's 2,524 fiscal staff
for about 5.2m people in 1690, unverified]. No cash now; yield ×(0.7 + 0.3·min(1, years/5)) while collectors learn,
and the leak falls as A deepens with use (§1.2): dearer now, cheaper later. England ended its customs farm in 1671
and set up an excise board about 1683 (read, WP), after a century of customs accounts.

**2.5 Drift under fiscal pressure.** Ranked by cash now against cost later at a prince's 15–25%: farm advances and
anticipations, office sales, life farms, pledges, debasement and forced loans (finance), domain sales; each pushes the
chain toward hands that keep more. At 3–5%: annuities on a perpetual tax, then redemption and resumption. Dear credit
hollows collection, hollow collection keeps credit dear, and cheap credit pays for the reforms that keep it cheap.
Which side a realm is on depends on who lends to it and on what security. Farms end with their lease; offices do not.

### 3. The war ratchet and its limits

War burden W = war spending / ordinary net revenue (Ordinary and Perpetual rows). War opens extraordinary means in the
AI's order: grants or imposed taxes, loans, farm advances, office sales, debasement. At the peace each meets its fate:
- **Grants** end at their term, or become **perpetual**: members gain "It pays the debt we hold" +12 × creditors'
  share of the weight × debt service / grant, "Our own receivers collect it" +3, and "A tax for ever frees the king
  from us" −4·d. France's taille became permanent in 1439 and the general estates lapsed (read, church_towns_estates
  §10); England's excise was granted in part for ever in 1660 [unverified] and extended after 1689 to fund the debt.
- **Debt** must be serviced: if ordinary net < establishment + kept companies + interest, F rises and the crown must
  perpetuate a tax, fund the debt on one, sell, farm or default.
- **Companies** stay when keeping beats disbanding (§1.6); **offices** sold stay; finance's establishment rises with
  revenue within 2 years and falls over 10, a ratchet already built.

Nothing says "keep"; persistence is the sum. Karaman and Pamuk fit revenue per head as 0.55 × last decade's level +
2.9 days per unit of war pressure (read, State B); the same regression on simulated realms should give 0.4–0.7. In long
peace grants lapse, the register ages, depths decay (structures δ) and companies are paid off when F rises.

**Where the ratchet fails**, each from a mechanism:
1. **The nobility holds the purse and pays nothing.** The assembly is the nobles', its rule turns to unanimity, and
   the tax falls on their peasants; wages' `Division` takes tax before rent, so members count it as lost rent ("Taxes
   our tenants": − burden on their land / their income). Grants fail, each election sells exemption, and magnates
   fight wars with men the crown does not pay, so no war leaves a tax. Poland: 53 of about 150 sejms in 1573–1763
   passed nothing (State B, medium); the quarter army had a quarter of crown-land income, about 2,500 horse (read, WP).
2. **Default.** Credit depth halves and default memory closes lenders: no funded debt for a generation, so the next
   war is paid with offices and farms.
3. **Mortgaged revenue.** Once pledges and anticipations exceed 0.6 of a row's net, new war is paid only by new hands.
   A **chamber of justice** (`ChamberOfJusticeCmd`) makes farmers and financiers disgorge half to a full year of
   profits [unverified], as a default on them (France 1661, 1716; State §2 [unverified]).
4. **A rising.** A new tax where land pressure M is high raises risings' "New tax" (×1.5 for a head tax); a rising's
   demand bans it for 20 years (`risings.md`).
5. **The periphery refuses.** In a composite realm the core pays; asking the others to share raises "Our money spent
   abroad" and "Our liberties broken" (`titles.md`) toward secession (Catalonia and Portugal, 1640; State §7).

### 4. The bargain with the nobility

A state grows by taking from lords their share of collection (dues turned into a tax the crown's men collect), their
courts (justice's encroachment), private war (feud bans), castles (licensing) and their place in war (contingents
replaced by standing companies). It keeps them only if it offers more inside: commissions, pensions (finance's
patronage), offices, court places, exemptions, and confirmation of their lordship over peasants (wages'
`bind_peasants`; Brandenburg's Landtag of 1652–53, State §6 [unverified]). For each lord, yearly:
- **Stake** S = (pensions + commissions' pay + gages and fees of offices held + court places + value of exemptions)
  / income. **Losses** L = (collection, justice income and levy pay taken by the crown in 30 years) / income, with
  `Custom` drifting toward L by 1/30 a year, as in justice's "Royal courts take our cases".
- Loyalty: "In the crown's service" +40·S (at most +20); "What the crown has taken" −40·max(0, L − custom). A revolt's
  expected cost adds S × income × 20 years × the chance it fails. Crowding (E) counts offices and commissions as places.

The realm panel shows the elite's account: "The nobility draws 31% of its income from the crown's service and has lost
12% to it." A strong state is one where the first exceeds the second among the lords who hold power. Later costs:
pensions, gages, a narrower base, and a nobility that captures the offices and claims them as property.

### 5. The weight of the ruler

`structures.md` sets π = (1 − C)(1 − 0.5·A). This design makes it particular to each function, by who holds it:
- **Revenue.** π_rev = π × Σ (N/ΣN)·p over rows (p from §0); governance multiplies net revenue by (1 + 0.06·π_rev·z)
  (structures §5's line with π_rev for π). Revenue through venal bodies, farms and estates barely feels the king, good
  or bad: the offices carry on without him and without obeying him.
- **Justice**: π_j = π × (1 − J), J = clamp((justice depth − 0.4)/0.3), as judges with life or bought seats decide
  regardless. **War**: traits colour the AI's war weights ±25%·π; a standing regiment's cohesion uses authority 0.8.
- **Minorities**: regency alienation (`succession_wars.md`) × π × (1 − share of N through hands with p < 0.5).
  England's minority council of 1422–37 held; France's regency of 1715–23 changed little (R§4).
- **Ministers and favourites.** The ruler names great office-holders (`AppointCmd`). In each skill channel the skill
  used is (1 − m)·ruler + m·minister, m = 0.3 + 0.5·A: a minister carries more where offices carry his orders. A
  minister at pleasure falls with his master unless A ≥ 0.6. A favourite (below great-lord rank) gives lords "A
  favourite rules" −8·(1 − authority) and succession's "Favourites" vulnerability. Where π is high ministers churn
  with faction (14 grand viziers in 1648–56, R table [calc]).
- **Calibration.** Structures' slope of log territory per reign on z (0.12–0.18 at π ≥ 0.8, under 0.05 at π ≤ 0.3);
  where π_rev ≤ 0.08, z = ±2 moves revenue under 1%.

### 6. Different roads from the same mechanisms

No realm is assigned a road. In the Earth scenario the local ledger supplies the starting chains and practices. Realm
types supply fallbacks and generated-world starts; the columns below are derived summaries, not packages assigned to
countries (depths illustrative):

| at the start | England-like | France-like | Poland-like | Ottoman-like | Venice/Holland-like | Castile–Aragon-like |
|---|---|---|---|---|---|---|
| consent to direct tax | parliament | general and provincial estates | the nobles' assembly | none | a council of its creditors | Cortes (towns only) / Corts (all) |
| assembly depth | 0.45 | 0.25 | 0.3 | – | 0.8 | 0.35 / 0.55 |
| direct tax collected by | estates' commissioners, frozen quota | royal receivers for a term | lords | officials, grantees | town officers | towns by quota |
| domain share of revenue | about a third (1500, State §1) | high | high, then granted away | khass about half (1527, read) | small | about a third [unverified] |
| office market | small: gentry serve unpaid | large | small | moderate (life farms later) | large | large |
| courier days to the far border | 6–10 | 10–15 | 15–25 | 20–40 | 2–5 | 10–20 |
| war exposure | abroad; long wars late | at home; long wars early | frontier raids by magnates | constant | at sea, for trade | Granada, then the union's wars |
| noble exemption | none | from the taille | from the start, growing | – | – | in Castile |

1. **Parliament-backed tax state.** Wars abroad need grants; the estates' own commissioners collect, so each grant
   deepens the assembly (assemblies §7); customs accounts deepen A once the farm ends. When long wars come late, with A
   deep, a bank town at home and creditors in the assembly, debt funded on a perpetual excise collected by salaried
   officers is at once the cheapest money: rates fall toward 3%, revenue reaches 7–9 days a head (read, State A, B).
   Tends here: compactness, a sea frontier, early grants collected by the estates, long wars late.
2. **Venal monarchy, dear credit.** Long wars at home before A is deep make office sales and farms the cheapest money;
   a perpetual tax ends the need to ask and the general estates lapse (below 0.15). Officers and farmers stand between
   taxpayer and treasury, so credit stays dear (6–7% in 1740 against Britain's 3%, State B [unverified]) and defaults
   fall on intermediaries. Revenue rises to 5–9 days, but a third to a half never reaches the treasury. Tends here:
   early war pressure, great size, a rich office market, a large domain.
3. **Noble republic.** Elections sell exemption; the assembly becomes the nobles' with a veto; their peasants pay rent
   instead of tax; magnates fight the wars. The crown stays under a day a head (State A). Tends here: an elective
   crown, serfdom growing with grain exports (wages), wars not fought at the crown's cost.
4. **Household empire whose grants become farms.** The register is the strength (in 1527 the sultan disposed of about
   0.85 of the take [calc, research B4]). Paid corps and guns raise cash pressure; vacated grants are farmed yearly,
   then for life; surveys stop and knowing decays; farmers become notables (B7, whose farms this design generalises).
   The centre stays at 2–3 days a head (State A). Tends here: great size, cash needs beyond the register, a weak centre.
5. **Merchant republic.** The regime is its creditors: annuities at 3–5% ("1 million florins at only 3 percent in two
   days", read via Tilly), an excise collected by town officers, 15–25 days a head (State A [unverified]), hired
   armies. Limits: size (the contado taxed half again as hard, `towns.md` §8) and popular regimes that stop paying.
6. **Composite monarchy taxed unequally.** Each title keeps its assembly, register and chain (`titles.md`; assemblies
   §8); one ruler asks where consent is cheapest. Castile, where only towns vote and nobles are exempt, pays; Aragon's
   Corts refuse. Bankers lend on the core's taxes and silver; the core defaults; demands that the others share bring
   risings, secession or incorporation by force. Tends here: inheritance joining realms with different assemblies.

A seventh road follows from the same rules: late war pressure, estates that grant a long tax for confirmed lordship and
lapse, salaried commissaries and cantons: Prussia-like, 15–18 days a head on low wages (State §1 [calc]).

### What the other systems must expose

| system | must expose | this design adds |
|---|---|---|
| realm | `Holder`, grip, owed share, compliance, lord income, loyalty terms | dues as a row; stake and losses; governors rooting |
| finance (built) | `LoanRate` breakdown, `Loan`, `AnnualRevenue`, `Establishment`, repudiation | annuities, pledges, anticipations; gages, salaries and commissions replace `AdministrationCost` (a flat 12% of revenue) |
| assemblies | grants, `Perpetual`, `Collector`, concessions, depth | perpetuation terms; concessions "our own receivers", "no sale of offices", "a survey"; grievance "Offices sold to men who pay nothing" |
| justice | R, court profits, justice depth | J for π_j; judging bodies as venal bodies; commissions in reach |
| armies | each company's source | peace establishment and its holding |
| church, towns | tenths, benefices; rentes rate, `TownCapacity`, regime | tenths as a row; benefices as clerks' pay; the office market's Y; towns as quota collectors and guarantors |
| titles | one Country per crown title, `TransferCmd` | one chain per member; the union AI asks where consent is cheapest |
| hordes and households | register shares, B7 cash pressure | grantee rows; farms and life farms in every realm |
| structures | depths, π, F, E, `Interests` | use u for administration and credit; venality's use = offices sold; π per function |
| wages, risings, money, markets | `Division`'s X; "New tax"; ρ; duties and town sales | X = Σ G by payer; G per head with squeeze; frozen assessments lose with prices; customs and excise bases |
| know-how (§5.7, not yet designed) | depth of administration, book-keeping and credit | caps on A and Credit; recognised advances: excise, funded debt, public bank, standing army |

## State, data and commands

| where | fields (appended; bump `SaveGame.FormatVersion`) |
|---|---|
| `Country` | `Rows` (`Collection { Channel, Region, Title, Fund, Collector, Body, Rate, Consent, GrantUntil, CustomYears, Pledged, LastGross, LastNet }`), `GreatOffices` (≤ 8: `{ Kind, Holder, Tenure, Since }`), `PeaceEstablishment` |
| `GameState.Offices` | `Bodies` (§2.1 plus `Id, Country, Region, Since`), `Farms` (`{ Id, Country, Row, Farmer, Price, Advance, Ends, Life }`), `Proposals` |
| `ProvinceState` | `Assessed`, `AssessedYear`, `Exempt` |
| `Loan`; `Lord` | `Perpetual`, `SecuredOn`, `Guarantor`; `Stake`, `Losses`, `CustomLosses` |

**Data:** `common/state/channels.json` (base and payers), `collectors.json` (σ, k, accounts, p, w, holder class),
`offices.json` (functions, tenures, exempt flag), `defines/04_state.json`, `plausibility/50_state.json`, and the Earth
history ledger above. Realm-type fields for starting collector, register holder, exemptions, consent and office market
are fallbacks and the generated-world grammar. Typical fallbacks are: **parliamentary**, direct by estates'
commissioners on a frozen quota and customs farmed; **feudal**, aids by royal receivers for a term and customs farmed;
**household**, domain through officials and yearly farms plus grantees; **republic**, city officers and quotas on the
contado; **fragmented/theocracy**, local office or holder; **horde/tribal**, tribute. A historical record overrides
only the channels it names.

**Commands** (player and AI alike, each previewed): `FarmCmd`, `ResumeFarmCmd`; `SellOfficesCmd`, `SellHeredityCmd`,
`RedeemOfficesCmd`, `AbolishOfficesCmd`; `SetCollectorCmd(country, row, kind)`; `AppointCmd`, `DismissCmd`;
`SurveyCmd` (shared with households), `AbateCmd`; `SetTaxRateCmd`, `ImposeTaxCmd` (asking goes through assemblies'
`SummonAssemblyCmd` with the new concessions); `FundDebtCmd(country, loans, row, guarantor)`, `PledgeCmd`,
`ChamberOfJusticeCmd`; `SetPeaceEstablishmentCmd(country, companies, holding)`; `GrantPensionCmd`, `GrantCommissionCmd`.

## UI: the state screen

Opened from the treasury:
- **Chain.** Each row from taxpayers to treasury: "Normandy, direct tax: paid 1,000 → parish collectors 30 → receivers
  (venal; 1,240 holders, capital 9,800) 103 → held back by receivers 45 → rentes at source 310 → Treasury 512 (51%)."
  Each hand opens its breakdown and holder. Totals by channel and region; revenue per head in days of a labourer's wage
  and as a share of output; "why our revenue is what it is" as rate × base × Seen × σ × hands.
- **Offices.** Bodies and great offices: holders, tenure, capital, income, compliance, grievance, cost of redeeming.
- **Capacities.** The six, with depth, a 50-year sparkline, holder, warnings ("Register 61 years old: Seen 0.62").
- **Reforms.** Every command as a preview: cash now, net revenue year by year for 20 years, value at our borrowing
  rate, and whom it angers with their lines ("Receivers of Normandy −14: offices redeemed below their price").
- **Local government.** Selecting a province shows the resolved holders for possession, collection, consent, justice,
  force, religion and market rights, with the dated source and confidence of each starting fact. After 1337 it shows
  the act, bargain or succession that last changed each channel, not an obsolete historical label.
- **Proposals** arise from the state and lapse; there is no tree. The treasurer proposes the best-value reform he can
  see (skill widens his list); estates offer a grant on conditions; creditors a loan for a pledge or a farm; officers'
  bodies a sum for heredity or "no new creations"; farmers a bid with an advance; colonels regiments on proprietary
  terms; towns a quota for a charter. Each has an expiry, a preview and reasons.
- **The elite's account** (§4) and **the road**, a derived label with reasons ("Toward a venal monarchy: 58% of taxes
  through bought offices and farms; the general estates not summoned for 41 years"). Map modes: collector, Seen,
  revenue per head.

## AI

- **One rule, including doing nothing.** The crown values an option as cash now + Σ future change in net revenue,
  security, justice and command discounted at r, minus transition and political cost, over 30 years. The current
  arrangement is an explicit option with no installation cost. Each actor's `Interests.Utility`, in months of its
  income and weighted by the power or delivery it controls, names changes to income, burden, security, land, law,
  faith, office access and protection. Population groups without a vote affect expected receipts and enforcement
  through satisfaction, payment, concealment, flight, service and unrest. r is the crown's marginal borrowing rate:
  the best voluntary offer, or the forced-loan rate when credit is closed. Traits colour close choices, not facts.
- **Triggers.** F > 0.5: §2.5's cash-now options in order; war: §3's means in order; peace with F < 0.3: reforms of
  positive value (resume farms at lease end, redeem offices when annuities are cheaper, survey when Seen < 0.6,
  perpetuate a tax to fund debt, keep or pay off companies). Households' B7 thresholds become cases of this rule; a
  union asks where the political cost per gold is lowest; other actors act through proposals on the same sums.
- **Newly acquired regions.** Compare confirming the old chain, farming it, appointing a local commission and building
  salaried collection. Price the years with little revenue, the garrison and every displaced holder. Under dear credit
  or weak reach, confirmation or a farm usually wins. A later crown can revisit the choice; no path is irreversible.
- **Reform can attract local support.** A town may back salaried collection against a farmer, peasants an appeal court
  against arbitrary lordly justice, clergy a settlement that secures their property, or lesser nobles access to new
  offices. Their support can provide accounts, credit, staff, information or force and lower the transition cost. Do
  not assume that the incumbent intermediary speaks for everyone who lives under it.
- **Why most choose what is cheap now.** A perpetual 1 a year is worth 1/r: 5 at 20%, 25 at 4%. Converting a farmed
  row to salaried collection at A = 0.6 gains about 0.09 of G a year (85 against 76, §0) after a 5-year ramp costing
  about 0.75 of a year's G: at 20% it is worth 0.09/0.2 × 1.2⁻⁵ ≈ 0.18 and is refused; at 4%, 0.09/0.04 × 1.04⁻⁵ ≈
  1.85 and is taken [calc]. Crowns in the finance runs borrow at 15–19% on average (read, `crown_finance.md`), so most
  reform pays too late for them; only crowns with cheap credit or deep administration take it.

## Calibration targets

Central revenue per head in days of an urban unskilled wage (State table A; England read inputs [calc]; others
[unverified] unless marked):

| realm like | 1350 | 1450 | 1500 | 1550 | 1600 | 1650 | 1700 | 1737 | conf. |
|---|---|---|---|---|---|---|---|---|---|
| England–Britain (tax state) | 2.2 | 1.2 | 2.5 | ~2 | 2.7 | 5.5 | 7.5 | 9.1 | high inputs |
| France (venal) | – | – | 2–3 | – | ~5 (Tilly, read) | ~5 | 5–6 | 8–9 | low–medium |
| Castile (composite core) | – | – | ~4 | ~5 | 6–8 | falling | 3–4 | 4–5 | low |
| Dutch Republic, Venice (merchant) | – | – | 5–8 (Venice) | – | ~10 | 15–25 | 18–28 | ~20 | low |
| Ottoman (household) | – | – | 3–4 (7 with grants) | 3 | 2–3 | 2–3 | ~2 | 2–3 | low–medium |
| Poland-Lithuania (noble republic) | – | – | – | – | <1 | <1 | <1 | <1 | medium (order) |
| Brandenburg-Prussia (coercive) | – | – | – | – | – | 2–4 | 10–13 | 15–18 | low |

| target | value | source |
|---|---|---|
| Revenue as a share of output | crowns of 1337: 1–2.5% in peace, 3–5% in war; England 1.4–3% before 1640, 4–5.4% in 1650–1700, 7% in 1710–40; Dutch 10–15%; France 5–8%; Ottoman centre under 5% | `realm.md`; BoE (read); rest State §1 [unverified] |
| Share of gross reaching the treasury | salaried 0.85–0.95; venal and farmed 0.5–0.67 | State §6 [unverified] |
| Household central share of the take | 0.4–0.55 (1527: 0.51) | Barkan via research B2 (read) |
| Interest on public debt | 1350–1450: princes 15–40%, towns 5–12.5%; 1550: juros 5–7%, asientos 10–20%, rentes 8.33%; 1650: Dutch 4–5%; 1700: England 6–8%, Dutch 3–4%; 1737: Britain 3%, Dutch 2.5–3%, France 6–7% | towns: Munro (read); princes [unverified]; Britain BoE A31 (read); the Bank of England's 1694 loan, £1.2m at 8% (read, WP); rest State B [unverified] |
| Officials per 1,000 people | 1350: 0.1–0.5; France 0.25 (1515), 1.1 (1573), 2.0–2.3 (1665); England–Britain fiscal staff 0.5 (1690), 0.9 (1782); Ferme générale 0.9 (1789); Ottoman civil 0.08 (late 1700s) | [calc] from R table (Mousnier, medium), Brewer [unverified], WP (read), Quataert via State |
| Revenue from sale of offices | venal realms 0.25–0.5 of ordinary revenue in their worst decades; tax states about 0 | Bonney [unverified] |
| Standing forces per 1,000 in peace | 1350: 0.1–0.3 [calc]; France 0.5 (1610), 3.6 (1660s), 7.9 (1680s, paper); Prussia about 32 (1740); Dutch about 24 (1700); Poland about 2 (1717); janissaries about 3 (1699) | [calc] from State B (Lynn, van Nimwegen, Dwyer: medium) |
| Debt service as a share of revenue | England 1430s–40s 5–40%; Castile 1543: 0.65 pledged; Britain 0.56 of spending (1720), 0.27 (1740); household and noble realms about 0 | Brayson (read); Tilly (read); BoE A27 [calc] |
| Persistence of war revenue | 0.4–0.7 per decade | Karaman and Pamuk 0.55 (read) |
| Roads in 1737 | Of about 16 large realms of Europe and the Near East: tax state 2, venal 4, coercive bureaucracy 4, noble republic 1–2, farmed empire 2, merchant republic 2, composite and unequal 2 (overlapping). In 8 seeds of 400 years, among realms over 1m people: every road in at least half the seeds, none above half the realms, tax states 5–20% | [calc, low] on Ertman's classes; judgement |

The road label is derived, never stored or used by a rule: tax state (≥ 6 days, salaried weight ≥ 0.5, annuities
≤ 5%, assembly ≥ 0.6); venal monarchy (venal and farmed ≥ 0.5 of G, assembly < 0.15 or none, ≥ 3 days); coercive
bureaucracy (salaried ≥ 0.5, assembly < 0.15, peace force ≥ 10 per 1,000); noble republic (< 1.5 days, exempt base
≥ 0.5, assembly ≥ 0.3); farmed empire (household type, farmed and heritable ≥ 0.5 of the register); merchant republic
(republic, excise ≥ 0.3 of N, rate ≤ 5%); composite and unequal (members' revenue per head differs 3× or more);
otherwise personal monarchy.

## Implementation plan

Each stage stands alone. Event kinds: the block **1900–1999** (granted; 1700–1799 went to the realm's business); four are needed now: `StateYear = 1900`
(A = country, staggered: bodies, depth uses, stake, proposals), `FarmLeaseEnds = 1701` (A = farm, B = token),
`SurveyDone = 1702` (A = country, B = region), `ProposalExpires = 1703` (A = proposal).

0. **History ledger and validator** (S–M, incremental). Add the layered source format, compiler, overlap checks and
   coverage report. It has no saved gameplay type. The realm importer can immediately use possession and tenure;
   each later system consumes its channel when implemented. A missing system leaves the researched source record
   available for that migration rather than flattening the fact into a modifier.
1. **The chain** (M). Rows, the seven collectors, bodies and farms; sell, heredity, redeem, abolish; farm, resume; the
   breakdown; gages, salaries and commissions replace `AdministrationCost`; the Chain and Offices tabs. Until the realm
   lands, domain and direct rows replace `Jobs.CrownShare`'s domain rent and `tax_share`. Files: new
   `sim/State/Offices.cs`, `sim/Systems/Collection.cs`, `sim/Systems/Offices.cs`; hooks in `Jobs.cs`, `Finance.cs`,
   `Economy.cs`; the data; `game/src/UI/StatePanel.cs`; `tools/Cli/StateReport.cs`. Events 1900–1901. Cost: about
   4,000 rows monthly from cached bases, bodies yearly: under 0.3 ms a month. Needs markets (built) and a stub for
   granted taxes (today's war rate). Gives: revenue explained hand by hand; crowns under pressure selling and farming.
2. **Knowing** (S–M). Registers, surveys, abatement, accounts, presence, ρ; event 1702. Needs the realm for hiding
   lords and money for ρ (hide = 0 and finance's `Prices` until then). Gives: the squeeze of frozen quotas after plague.
3. **Credit** (M). Annuities, pledges, anticipations, guarantees, `FundDebtCmd`, chambers of justice, office capital as
   debt. Needs assemblies for guarantees (towns only until then). Gives: the gap between 3% and 10%.
4. **Consent and the ratchet** (M). `Consent`, custom, perpetuation, `ImposeTaxCmd`, W, persistence. Needs assemblies
   (RD10) where consent is required; realms without one work first.
5. **Keeping force** (M). Peace establishment, holdings, keep or disband. Needs armies by source.
6. **The bargain** (S). Stake, losses, terms, revolt cost, offices in crowding. Needs the realm's lords and E.
7. **The ruler, the AI and the roads** (M). π per function, great offices, the AI's rule, proposals (event 1703), the
   road label, chronicle lines, `plausibility/50_state.json`. Needs structures' institutions (its migration step 6).

## Tests

1. Conservation: G = Σ keeps + P + N on every row; `Division`'s X = Σ G by payer; breakdowns sum.
2. Farms: no bid above E[G]·0.78; three bidders outbid one; resumption pays the remaining expected profit.
3. Offices: selling then redeeming at the same Y leaves the treasury down only by gages and fees paid meanwhile;
   abolition raises default memory; heredity collects 1/60 a year.
4. Leak order: at A = 0.2 salaried yields less than a farm's price; at A = 0.8 more than a venal body with f = 0.10.
5. AI: at r = 20% and F > 0.5 a crown sells offices; at r = 4% in peace it resumes farms and redeems.
6. Knowing: a survey gives Seen 0.5–0.9; after a 40% plague Seen > 1.3, arrears appear, abatement clears them.
7. Ratchet: a 10-year war at W = 2 without consent leaves 30–60% of the wartime rise 10 years after peace; with an
   assembly that will not perpetuate and no debt, under 20%.
8. Ruler: all revenue venal at π = 0.5, z = ±2 moves revenue under 1%; all through stewards at π = 1, ±12%.
9. Determinism; save and load mid-lease and mid-survey.
10. History resolution: every Earth land province resolves each starting channel; overlaps are deterministic; the
    coverage report distinguishes read, inferred and fallback facts.
11. No history modifier: two provinces with identical live holders, rights, groups and routes behave identically even
    if one started from a researched record and the other from a fallback.
12. Reform response: replacing a predatory farmer with affordable salaried collectors can gain burgher or peasant
    support; removing a popular local court can lose it. The result follows named interests, not a reform tag.
13. Fiscal temptation: a higher steady-state gross does not cause reform when its discounted net gain is below the
    survey, compensation, salary, garrison and disruption costs; lowering one named cost can reverse the decision.

## Open questions

1. **Rows per region, not province?** Recommend yes (671 gazetteer regions on earth); provinces keep `Assessed`,
   `AssessedYear`, `Exempt` and references to the applicable local holders. History still resolves every province so a
   jurisdictional exception can split or replace a region row at new game.
2. **May this design define the use u of administration and credit depth** (§1.2, §1.5), as assemblies defined the
   assembly's? Recommend yes; `structures.md` then points here.
3. **Is the AI's discount rate its own marginal borrowing rate?** Recommend yes: it is the one mechanism that makes
   farms and offices the cheap choice under dear credit, and reform the cheap choice under cheap credit.
4. **Untracked bodies, characters only for at most 8 great offices a realm?** Recommend yes (pillar 8; cost).
5. **Where do hands' keeps go?** Recommend the holders' pop class in the region, or a great office-holder's or
   notable's treasury, so the division identity holds. **Registration by judging bodies**: yes, after stage 7.
6. **Harness unit.** Recommend days of the unskilled burgher wage from jobs, replaced by wages v2's wage when it lands.
7. **Governors rooting in every realm type** (B7's 15 years). Recommend yes, with distance and a weak centre as in B7.
8. **Exemption per office and the recheck list.** Recommend 10 people's output as an unverified placeholder; add the
   1660 excise, Brewer's staff series and Bonney's share of office sales to the recheck list before calibration.

## Decisions (coordinator, 16 December 2026)

- **Event kinds:** 1900–1999. Renumber the four named above from 1900.
- **The AI's yardstick (decision 1): confirmed.** Every option is weighed at the realm's own marginal borrowing
  rate from crown finance, so dear credit leads to sold offices and farmed taxes and cheap credit to reform. The
  rate must be the one `Finance.cs` already quotes to that realm, not a second estimate.
- **What deepens administration and credit (decision 2): confirmed, with one constraint.** Depth is not a new
  variable. `administration`, `letters` and `credit` are practices in the know-how system (built on
  `agent/technique`; `PracticeDepth(country, practice)`), which deepen by doing. This design supplies the doing:
  collection weighted by which hand collects (salaried and estates' receivers count in full, venal bodies in part,
  farmers and lords hardly), sittings of assemblies, and debt serviced on time. The same rule as in
  `assemblies.md`.
- **Granularity (decision 3): confirmed.** Collection is tracked per realm, tax and region; officers are untracked
  bodies with a size, a capital and an interest; at most eight great offices per realm are held by named
  characters. No officer below that is a character.
- **Order of building.** Stage 1 (offices and the collection chain) follows the realm, assemblies and the
  structures work, and replaces the flat grip factor on crown tax. The wording for proposals reaching the player
  goes through the realm's business (`docs/design/business.md`), not a panel of buttons.
