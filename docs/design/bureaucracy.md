# Bureaucratic rule: officials, examinations, gentry, registers and the tribute order (design D-B)

Status: design, 16 December 2026. No code. Research: `docs/research/bureaucratic_empires.md` (cited below as R§n).
Builds on `realm.md` (holders, grip, split), `state.md` (rows, hands, bodies, surveys), `hordes_households.md`
(registers, offices on terms, rotation), `harvests.md`, `money.md`, `risings.md`, `succession_wars.md`, `titles.md`,
`sea.md`, `culture.md`, `structures.md`. Event kinds 2100–2199.

## 0. Where this applies

The stage-1 earth map (25°W–75°E) has no East Asia. Stage 2 (`earth.md`, "Stage 2") adds the china, northeast and
seasia gazetteers, which will use `realm_type` `bureaucratic`. Until then the design serves three cases with the same
code: realms on today's map that have part of the machine (section "Realms on the stage-1 map"), the generated
world, and stage 2. Nothing below names a dynasty, a date or a country; China, Korea and Vietnam are calibration.

## Goal

A way of ruling, not a country: a realm collects through salaried officials who are appointed for short terms away
from home, recruited largely by examination, and who sit on top of communities that register and collect
themselves, with a landed and lettered class between them whose cooperation the whole machine needs. Any realm can
grow toward it (buy out lords, put officials in their place, count and measure) or fall away from it (officials
captured, offices turned into inheritances, grants to princes and conquerors). Its strength (a large realm taxed
cheaply and fed in famine) and its decay (registers that see half the people, quotas fixed while people multiply,
hollow garrisons, a court that grows) come from mechanisms the player can see and fight, never from a clock. The
same code serves Byzantium's governors, the Mamluk bureaux and Delhi's revenue ministry today, and the Yuan,
Goryeo and Đại Việt in stage 2.

## What it changes for play

**A feudal king's month** is about people: lords' loyalty, summons and homage, marriages, the levy, and what the
domain and the lords' dues bring. **A bureaucratic ruler's month** has almost no lords. Its questions are about
numbers and the people who keep them: which region to count or measure next and whether the gentry there will bear
it; how much to ask, and whether to promise never to ask more; how long officials stay and whether they may serve
near home; whom the examinations admit and from which regions; how full the granaries are and when to open them;
what to cut at court; whether the coast is open; which neighbours to invest and what to give them. Its danger is not
a great lord's revolt but hollow figures: a register that sees half the households, garrisons at a third of their
rolls, a take per head that falls as people multiply, and the famine year that shows whether the state still feeds
its people. The threats come late and together: a breach of the river, an unpaid frontier, a dear harvest, a rising
that finds the county seats empty.

**A neighbour sees** a very large realm that takes little per head and much in total; an offer of investiture with
trade and gifts attached; a coast that may be closed to private ships; a frontier that pays (markets, gifts) or
fights. It does not see the garrisons' real strength until it tests them.

**Growing toward it**: a feudal or household realm that forfeits or buys out lordships (`titles.md`, the realm's
patronage), builds office seats, collects through salaried bodies on terms (`state.md`), keeps a learned language and
holds examinations, raises its bureaucratic share *b* step by step. **Falling away**: officials captured by long terms
and local ties become heritable (§3); princes and conquerors take appanages (§15); commands entrench. The realm type
is only where a realm starts.

## Model

### 1. Bureaucratic rule in `state.md`'s terms

A province is **under office rule** when it is crown land (`Holder` −1) and its region's land and direct rows are
collected by a salaried body on a term or at pleasure. The chain for such a row (`state.md` §2) gains two hands:

taxpayers → **community heads** (`state.md`'s community quota hand: σ 0.95, keep 0.03 plus growth above quota) →
**clerks and runners** (new hand, keep *k*c, §3) → the **office body** (`state.md`'s salaried body, keep *k*o, §3) →
**grantee** where a region's households are granted as an appanage → treasury.

N = G·(1 − *k*h)(1 − *k*c)(1 − *k*o) − P, as in `state.md`. In quota mode (§6) the treasury's N is fixed and G follows
from it.

The **bureaucratic share** *b* of a realm is the share of its land and direct gross G collected by salaried bodies on
terms or at pleasure on crown land. The label is derived, never stored: *b* ≥ 0.6 "ruled by officials", 0.3–0.6
"officials and lords", below that nothing.

What is new against `state.md` and `realm.md`: oversight as the way distance acts (§2); terms, avoidance and capture
(§3); the clerks' hand (§3); examinations as recruitment (§4); the gentry as a class whose cooperation collection
needs (§5); a household register beside the land register, and both going stale (§6); quotas (§6); commuting service
to money (§7); the court (§8); granaries and relief as a duty (§9); works (§10); grain tribute (§11); hereditary
soldiers and corps (§12); investiture, missions, sea policy and border markets (§14).

**Realm type `bureaucratic`** (starting values only): `domain_share` 0.97 (crown land except listed lordships, no
generated lords), `domain_yield` 0.02 (state and office land: the crown is not the landlord), `hereditary` false,
`levy_service_days` 30 (service from registered households [S, R§3.1]), `base_compliance` 0.6, `privileges`: the
gentry's exemption from service. New fields for all realm types: `relief_duty` (bureaucratic 1.0, feudal and household
0.5, horde and tribal 0.2: how much "Left us to starve" weighs, §9) and the starting values of §3–§4 (term,
avoidance, exams), which the gazetteer's `bureaucracy` block overrides. Until this design is built, a gazetteer
polity of type `bureaucratic` starts as `household`, with a note in the start log (coordinator's decision in
`orders.md`); "First version" says what the first version must replace in that fallback.

**Where rent goes.** On crown land `realm.md`'s split gives the crown Rent × Yield × Grip; in a bureaucratic realm the
crown is not the landlord. A Split hook sets Yield to the realm type's 0.02 and the rest of the rent is paid to the
region's landlords: the gentry for the elite land share L (§5), the cultivating peasants for the rest. This needs a
landlord route in `wages.md`'s Division (`LandlordOf(province)`), which today pays rent to the holder.

### 2. Seats and oversight (the holder decision)

**Decision: officials are not holders.** Office seats are crown seats, and the officials are `state.md` bodies.

- An **office seat** (new building `office_seat`, beside `royal_castle` in `buildings/10_realm.json`) makes its
  province a seat of the crown, so grip spreads from it as from the capital (`RealmGrip.CrownSeats` checks either
  building). The gazetteer's `office` places start with it; a new one costs 60 gold and 12 months, upkeep 0.3 a month
  (a prefect's hall and staff) against the royal castle's 300 gold, 48 months, 0.5. A realm with seats in every
  region has high grip everywhere.
- Distance therefore acts through **oversight** O of the centre over its own agents, per (realm, region):
  O_d = 1 / (1 + (d / 40)²), d = courier days from the capital to the region's seat (`orders_news.md`); a realm with a
  relay post (state.md's administration depth ≥ 0.5 and post stations paid for, §8) counts d at half.
  O = O_d + (1 − O_d)·c, where c is the censorate's strength (0 to 0.4: censors' gages bought as a budget line, 0.4 at
  about one censor per million people [C from R§1.1's 110 investigating censors]) plus 0.2 in a region while a
  `state.md` commission sits there.
- Values [C]: at 37 days (Hangzhou from Dadu) O_d = 0.54; at 66 days (Guangzhou) 0.27; Daulatabad from Delhi (31 days)
  0.62, Madurai (66 days) 0.27; Thessalonike from Constantinople (14 days) 0.89; Rome from Avignon (26 days) 0.70.
- O scales the officials' and clerks' keeps (§3), the drift of registers (§6), embezzlement from granaries (§9) and
  the growth of exemptions (§5). This is the principal–agent finding (Sng 2014 [U m], R§8): a large realm cannot watch
  its far agents, who squeeze, so its centre gets less per head and asks less.

Why not holders, as PLAN §5.2 suggests ("Royal officials are a kind of holder: appointed, salaried and not
hereditary... their seats extend crown grip")? A county magistrate is a rotating stranger whose behaviour is his
body's, not a person's; a holder per county would add over a thousand holders for one realm (all of `realm.md`'s
earth today has about 760 lords), each with loyalty and income that mean nothing for a man who leaves in three
years; and `state.md` already chose bodies for officers. The PLAN line is met in substance: the seats extend grip;
the officials are appointed, salaried and not hereditary, as bodies. The coordinator may amend §5.2 to point here.

### 3. Office bodies: terms, avoidance, capture and the clerks

New fields on `state.md`'s Body: `TermYears` T, `Avoidance` V (0 none, 0.4 home county, 0.7 home province, 1 home
province and kin), `Capture` κ (0–1), `Quality` q (§4).

- **Capture.** Target κ* = clamp(0.1 + 0.5·(1 − V) + 0.4·min(1, T/9), 0, 1); κ moves a fifth of the gap a year. Strict
  avoidance with three-year terms gives 0.23; a podestà (V 1, a year) 0.14; Byzantine *kephalai* (V 0.2, two years)
  0.59; a divan of local families with no rotation 1.0. A captured body sides with the gentry: register drift and the
  survey's hidden share rise by ×(1 + κ) (§6), the body's compliance falls by 0.3κ ("Officials of the place"), and the
  gentry's cooperation rises by 15κ ("Our own magistrates", §5): capture is a bargain the gentry like.
- **Capture into inheritance.** A region whose body has stayed at κ ≥ 0.9 for 15 years and which holds a household
  or local lord with at least a fifth of the region's power becomes a hereditary lordship at the next `BureauYear`
  unless the crown rotates the body or sends a commission ("The office has become an inheritance"). This is
  `hordes_households.md` B7's rule, applied to offices. It turns the Injuids' path into a mechanism.
- **Dependence on clerks.** Familiarity φ = min(1, tenure/2)·(1 − 0.7F), where tenure is the mean years in post (T/2
  under rotation) and F the language friction between the official's culture and the region's (`culture.md`).
  Dependence D = 1 − φ. The clerks' keep is *k*c = 0.04 + 0.16·(1 − O)·(0.5 + 0.5D): 0.04 when watched, 0.12–0.15 for a
  stranger far from the capital. Clerks are locals living on fees [S, R§1.1]; their keep is income for the region's
  burghers and, for half of it, the gentry.
- **The officials' keep.** *k*o = 0.02 + max(0, Lv − W) + 0.25·(1 − A)·(1 − O), where A is `state.md`'s accounts,
  Lv = 0.08 of G is what an office costs to live and run (secretaries, staff, entertaining) [guess], and W is the
  salary actually paid as a share of G (Ming salaries "the thinnest in history" [S]: W ≈ 0.01; with Qing *yanglian*
  W ≈ 0.08 [C from R§1.4]). Near the capital with fair salaries *k*o ≈ 0.04; far away on thin salaries ≈ 0.2. Together
  with the heads' and clerks' keeps, taxpayers pay 1.2–1.6 times what reaches the treasury, as in R§1.4 [C].
- **Short terms and works.** Officials' effort on works and granaries (§9, §10) is max(min(1, T/10), O):
  `hordes_households.md` B3's investment term, with audits (oversight) able to stand in for long tenure.
- **The trade-off the player makes.** Long terms and no avoidance cut the clerks' keep and raise the officials'
  familiarity, but capture the body; short terms with avoidance keep the body loyal and leave it in its clerks'
  hands. Nothing is free: the levers are `SetTermsCmd(country, years, avoidance)` and the censorate (§2).
- `RegularizeSurchargesCmd(country, rate)`: the customary surcharges become a legal levy of up to 0.2 of the quota,
  paid to the treasury, which pays salaries W from it (the 1723–24 reform, R§1.4). The officials' shortfall term
  falls, N rises by what used to leak, body compliance +0.1; bodies get a one-time grievance "Our customary fees
  taken"; the officials' class loses income.
- `GaituCmd(country, lordship)`: a native or appanage lordship becomes office rule. Cannot without control of its
  seat and a regiment within 10 days ("No troops to hold the chief's country"). The lordship's people get unrest
  "Our chief removed" 30, decaying over 10 years; the chief's kin are claimants for a rising.

### 4. Examinations and recruitment

Per realm: exam state (held, suspended, none), interval (3 years), top places per sitting, provincial places per
region (a quota table), licentiate places per county. Per region: counts of licentiates, provincial graduates and
top graduates; deaths and age remove 1/30 of each a year.

- **A sitting** (`ExamCycle`, one event per realm per interval) adds licentiates (places × counties, capped by
  candidates, 0.1 of the region's gentry households and 0.01 of its other households above subsistence), provincial
  graduates (the region's quota) and top graduates (shared by the provincial graduates' numbers or by a regional
  quota table). The realm's ranked posts (counties and region offices from the data, plus central posts) open at
  1/25 a year and are filled from top graduates, then provincial graduates, then other routes.
- **Routes and quality.** Each body's quality q is the mix of its officials' routes: exam 1.0, recommendation 0.8,
  clerk promotion 0.7, protection 0.7, descent (posts reserved for a group) 0.6, inner court 0.6, purchase 0.5 (data).
  q acts on census and survey quality (§6), embezzlement and relief (§9), and compliance (+0.2·(q − 0.7)).
- **The gentry's stake.** Cooperation term "Our sons can rise": +20 × min(1.5, the region's places per gentry
  household ÷ the realm's) − 10; suspending the examinations adds the memory "The examinations stopped" (−15, half-life
  10 years). Regional quotas buy regions: equal quotas for very unequal groups (the Yuan's four groups, R§1.5) leave
  the largest group's gentry cold.
- **One written language.** Degree-holders raise `culture.md`'s clerk coverage K of the realm's learned language in
  their region: K += min(1, 300 × degree-holders per head). At one licentiate per 300 people (R§1.5, 1600) collection
  loses nothing to dialects; at one per 3,000, a tenth.
- **Crowding.** Degree-holders without posts against ranked posts feed `structures.md`'s Crowding (norm 10, R§1.5
  gives about 20 in 1600 [C]); unplaced degree-holders count as minor gentry for the leaders of movements.
- **Purchase.** `SellDegreesCmd(country, price)` sells titles and studentships: money now, a rising purchase share,
  quality down, crowding up, exam gentry "Degrees for sale" −5.
- `ExamQuotaCmd(country, table)`, `HoldExamsCmd`, `SuspendExamsCmd`. A sitting costs little (examiners and halls,
  about 0.5% of a year's revenue [guess]); suspending saves little and costs much: it is what a conquest elite does
  when it fears the examined.

### 5. The gentry

A body per (realm, region), not holders: households (share of all), land share L (`elite_land_share`), exempt
share E (land outside the assessment by privilege; the region's sum of `state.md`'s per-province `Exempt`),
degree-holders (§4), cooperation C (0–100 from named terms, base 50) and standing memories. It is the region's
`nobles` pop class in office-ruled provinces (the generator puts nobles at 1.2–1.5% of people; Chang counts about
1.3% gentry with their families [U m, R§2]). Its income is L's rent (§1) plus the share of the hands' keeps that the
region's elite takes (κ of the officials' keep, half the clerks').

**Cooperation terms** (each a Breakdown line): "Our sons can rise" (§4); "Privileges kept" +10 to +15 with E;
"Our land measured" (memory after a survey, −3 to −25 by the rise of their assessment); "Our own magistrates" +15κ;
"The county cannot protect us" −20 with bands or devastation in the region; "Fed in the famine" +10 and "Left us to
starve" −15 (memories, half-life 20 years); "Degrees stripped" −20 (memory, half-life 15 years); "Foreign masters"
− the culture distance between the ruling house and the region × (1 − the region's share of posts held by its own
graduates); "Service turned to silver" −10 (§7); "No places for our sons" − Crowding.

**What C does.**
1. Hiding: register drift ×(1.5 − C/100) (§6).
2. Arrears: in a short year a share (1 − C/100) of the shortfall is withheld as arrears rather than paid.
3. Relief: gentry granaries and kitchens add relief worth 0.2 × C/100 of the realm's own (§9).
4. Order: when bands form in the region and C ≥ 50, the gentry raise militia (0.5% of the people × C/100) that fights
   them; below 30, some lead or join the band (`structures.md`'s leaders).
5. Contest: in a war for the throne the region's gentry are voters (§15).

**Growth of exemption.** ΔE = 0.01·(1 − E)·ρb·(1 − O)·(0.5 + 0.5κ) a year, where ρb = min(2, the burden on
registered land ÷ 0.1 of output): peasants commend land to exempt names when the registered pay much, the centre is
far and officials are captured [mechanism S qualitative, R§2; rate guess]. Distress sales in famine move land to the
gentry: ΔL = 0.02 × the hungry share × (1 − L).

**Reclaimed by** `state.md`'s `SurveyCmd` (E back to the lawful exemption of degree-holders) and by
`DisciplineCmd(country, region)`: the arrears case of 1662 (R§2) as a lever. Arrears holders are stripped of degrees;
60% of arrears are paid; E −0.05; "Degrees stripped" −20; if C falls below 20 the region's gentry back the next
rising.

### 6. Registers and quotas

**Two registers.** Land: `state.md`'s Assessed and Seen per province. People: the share of each province's people
on no state register, `ProvinceState.Unregistered` u (one field shared with `orders.md`, whose `Unbound` men it is;
see "Shared records"). A region's seen share of households is Sh = 1 − the people-weighted mean of u over its
provinces; registered households Hr = Sh·H are derived, not stored. Three things move u: counts (below), growth
(each year u = 1 − (1 − u)·P_last/P_now: the newborn and the newcomers are on no register until the next count), and
`orders.md`'s flight to refuges and return from them.

- **Land drift.** Assessed falls by f = 0.002 + 0.004·(1 − O)·(1 + κ)·(1.5 − C/100) a year, and new land is not
  registered until a survey. With f = 0.004 and 0.2% reclamation the seen share is 0.52 after 110 years [C], the
  Ming order of magnitude (R§2, U l).
- **Household counts** happen at a census, scheduled every `census_years` (10 for the type) or by `CensusCmd`. A
  count sets u ← u·(1 − Qc) in each province of the region (that is, Hr += Qc·(H − Hr)), with Qc = 0.3·O·q·(1 − h), where h is the share of the household's
  burden levied per head or per household (service and poll tax) rather than on land. People hide when counting costs
  them; the counters copy when they gain by it. Between counts the register stands still while people multiply.
  Steady state Sh ≈ Qc / (Qc + growth over the interval) [C]. Checks against R§3.2 [C]: a Ming-like realm (O 0.6, q
  0.8, h 0.7, 0.5% growth, ten-year counts) settles at 0.46 (Ming 0.42 by 1550); with the head levy frozen and
  merged into land (h → 0, O 0.7, q 0.9) at 0.79 (Qing 1700–50: 0.79); with yearly counts, about 0.95 (Qing 1791).
- **What u does.** The unregistered owe no state due, service or levy anywhere (`orders.md`'s split takes rent and
  levies on 1 − u). In office-ruled provinces most of them are not in the hills but hidden on landlords' land: there
  the rent of the elite land share L (§1) is still paid to the gentry on the whole province, and only the state's
  take is on 1 − u. Service and household levies fall on registered households only, so each pays more as Sh falls,
  which raises h's bite: a feedback. Conscription and military households draw on registered households. Relief
  reaches the registered first (§9).
- **Quota mode.** A row may be in quota mode (`state.md` row field `Quota`): the treasury is owed Q a year in money
  or grain whatever the base. Taxpayers then pay G = Q / Π(1 − k), spread over assessed land: the effective rate on
  assessed land is r = G / (output × Seen). Above r = 0.3 the excess becomes arrears; the registered get unrest
  "Taxed beyond bearing" 30·ln(r/0.15) when r > 0.15. As people and land grow, r falls if Seen holds (light tax, a
  shrinking share for the state); it rises if Seen falls faster.
- `FreezeQuotaCmd(country)`: quotas fixed at the present take with a public promise ("The taxes never raised"):
  unrest −5 in every region, gentry +5, and a later raise counts double. `SetQuotaCmd(country, region, Q)`: risings'
  "New tax" 25·ln(Q′/Q), doubled if a promise is broken ("The promise broken"). `SurchargeCmd(country, amount,
  years)`: a fixed war levy per unit of assessed land, which falls at 1/Seen on those still registered (late Ming
  levies on land, R§6.6).
- `CensusCmd(country, region)`: one year, a fifth of a month of the region's revenue; result at `CensusDone`. It
  is the same count as `orders.md`'s `RegisterMenCmd`, which adds, in realms that count men, the transfer of men to
  the crown when the count is done: one command path, one event.
  `state.md`'s `SurveyCmd` in an office-ruled region hides L·(1 − C/100)·(1 + κ) (capped 0.9) and gives the gentry "Our
  land measured"; where C < 30 the survey adds unrest "Measured and taxed" 20 × the assessed rise, so a survey can
  start a rising, as the Yuan survey of 1314 is said to have [U m].

### 7. Commuting service to money

Registered households owe service days (30 a year for the type [S, R§3.1]) through their heads: labour for works,
transport and local offices, unpaid, and a rich field for keeps. `CommuteServiceCmd(country, region)` turns service
and levies in kind into one payment on land (the Single Whip; Korea's *Daedongbeop* in rice, R§3.7).

- Cannot when the region's money depth μ (`money.md`) is below 0.4 ("Too little coin in the region") or the land's
  Seen is below 0.6 ("The land register is too stale to tax by").
- h falls toward 0 in the region, so later counts improve (§6); the clerks' keep −0.04 and the heads' keep to 0.02;
  the gentry lose part of their exemption ("Service turned to silver" −10), which is why landowners opposed it.
- Works and transport must now be paid in money at market wages.
- The tax is now in coin: when coin is scarce, `money.md`'s "Dues in strong money" 50·max(0, ρ − 1) applies to the
  region's taxpayers. This is how silver's arrival and its failure in the 1630s (R§4) reach the countryside.
- The AI commutes one region at a time; the Korean reform took a century to cover the south (R§3.7).

### 8. The court

- **Inner court.** Eunuchs (count) grow 2% a year while the privy purse allows, faster when used.
  `InnerCommissionCmd(country, region, task)` sends palace agents to levy mines or commerce or to inspect: a new row in
  the region with σ 0.9 and keep 0.3, paid into the ruler's privy purse; O +0.2 there for three years; but body
  compliance −0.1 across the realm ("Eunuchs over us"), gentry −10 and unrest "Palace tax-men" 20 in the region. A
  ruler who distrusts his officials gets money and eyes and loses his officials.
- **The ruling house.** Stipended members grow with the house (2–3% a year [U m]) on stipends fixed by rank (data);
  their cost is a budget line that grows until cut (R§6.4: by the 1560s the clan's stipends exceeded the grain sent to
  the capital [U m]).
- **Post stations.** The relay post (§2) is a budget line: stations × upkeep.
- `CutCourtCmd(country, item, share)`: clan stipends (the princes' grievance makes them claimants' voters in
  `succession_wars.md`), eunuchs (palace anger: a small chance of a palace coup, a succession event), post stations (O
  falls; dismissed couriers join bands, as Li Zicheng did, R§6.3), garrison pay (§12). Every cut saves money and
  costs a group.
- Factions are not modelled as parties; the great offices (≤ 8 characters, `state.md`) carry the ministers who matter.

### 9. Granaries and relief

**Public stores** are one record shared with `orders.md` (see "Shared records"): `ProvinceState.PublicStore`, tonnes of
grain held for the crown in a province, with capacity 0.05 of the province's grain output plus 2,000 t a level of the
`storehouses` building (`orders.md`'s numbers; the `granary` building of `harvests.md` stays the private stores'). A
region's granary is the sum of its provinces' public stores, run as one by the region's office body, with a target set
by policy (the type's default: 0.05 of a year's grain a head; the 18th-century peak was 0.05–0.08, R§5.1 [C l]).
Purchases go to the seat's stores first. Whoever is entitled under `orders.md` §3 draws on the same stores, in its
order: armies in or within three days of the province, the court, labourers on works (§10), resettled people, relief.

- **Each harvest month**: buy when the region's food price is below 0.9 of normal and the stock under target (at most
  5% of the region's harvest, from the treasury, which raises the local price); sell up to a third of the stock at 0.9
  of the market price when the price is above 1.3 of normal. In the hungry months lend seed and food at an interest of
  10–20% a half-year, repaid at harvest, with losses in bad years (R§5.1).
- **Losses.** Spoilage by crop, as data: `orders.md`'s 0.3 a year for maize and tubers, 0.1 for wheat, millet and
  rice turned over by the buying and selling above [guess]. Embezzlement (`PublicStoreReported` against
  `PublicStore`): the reported stock exceeds the real by
  a gap growing 0.03·(1 − O)·(1.5 − q) of the stock a year, found when a commission visits or a new official arrives
  (a rotated body audits with probability 0.5V a year); a found gap is written off and the body loses compliance.
- **Forced loans.** The policy `ForcedLoans` lends regardless of need: the interest becomes a levy, unrest "Forced
  grain loans" 15, and the stock turns into paper (Korea's *hwangok*, R§5.1).
- `ReliefCmd(country, region, level)`: free release, tax remission (`state.md`'s `AbateCmd`), grain bought elsewhere
  (`harvests.md`'s `BuyGrainCmd`) and carried. What arrives is level × q × (0.5 + 0.5Sh) × (1 − *k*c): clerks skim relief
  too, and the unregistered are fed last. Rations rise and famine deaths fall through `harvests.md`.
- **The duty.** When a region's famine deaths pass 1% in a year and the realm had grain or treasure and gave
  less than half, the region gets "Left us to starve" (unrest +20 × relief_duty, gentry −15 × relief_duty); when it
  gave, "Fed in the famine" (unrest −10, gentry +10). Both are standing memories with a 20-year half-life. In a
  bureaucratic realm relief is expected; in a feudal one, half as much.

### 10. Works

Regions with `works` keep them at a condition W (0–1). Upkeep (service days or money, from data) holds W; without it
W falls 0.03 a year. Each harvest month a work breaches with p = 0.5·(1 − W)²·wet, where wet is the region's
wetness from `harvests.md`'s climate. A breach multiplies the harvest by 0.3 in the work's provinces and 0.7
downstream (data lists both), kills 1–5% of the flooded people, adds risings' "Devastation", and cuts a canal for a
year (§11). `RepairWorksCmd(work)` needs the data's labour (a great breach about 150,000 men, R§5.2) for months:
drafted from registered households (unrest "Drafted for the river" 40 × men ÷ registered adult men) or hired. The
river workers of 1351 are the pattern: repairs that are needed can light the rising (R§6.6). Course shifts are later.

### 11. Grain tribute

Regions with `grain_tribute` send grain each year to the capital or the frontier as a forced food flow (`harvests.md`
and markets' flows): it leaves the source region's market and arrives in the capital's. The cost per unit delivered
is data by route (canal about 1–2 times the grain's value, sea 0.5–1, land 3–7, R§3.5), paid in service or money,
with a transport corps of one man per 33 *shi* a year [C, R§3.5] whose pay is a budget line and whose arrears make them
a body that can desert or rise. A breach (§10), rebels on the route or piracy at sea (loss = 0.3 × `sea.md`'s Piracy
of the cargo) cut the flow, and the capital's food price shows it within a season.

### 12. Soldiers

- **Hereditary soldier households** per region: rolls and men present, supported by colony land. They count as
  standing forces in `Finance` at (1 − colony share) of normal upkeep. The present share falls by 0.01 × (1 +
  arrears) + 0.01 × the officers' capture a year (officers take colony land and use soldiers as tenants);
  `MusterCmd(country, region)` restores it to 0.6 at a cost and angers the officers. R§5.4: three million on the rolls,
  845,000 present, 2% in some provinces by 1587.
- **Conquest corps** (`hordes_households.md` B4): a hereditary corps garrisoned in walled quarters at office seats,
  on a stipend pool fixed in money at the conquest; the corps grows 1.5% a year and the stipend per member falls, and
  with it compliance and fighting value over a century. `CorpsLandCmd` settles them on land (cheaper, weaker) or the
  treasury raises the pool.
- Frontier walls and markets: §14.

### 13. Decay and recovery

No clock. Ten slow variables, each visible with its Breakdown on the empire-health view, each with a remedy that
costs someone. They feed `structures.md`'s pressures (F fiscal, M land and food, E elites) and through Ψ the general
crisis signal that already exists. Nothing fires because a dynasty is old.

| Slow variable | Moves by | Remedy | Who the remedy angers | Feeds |
|---|---|---|---|---|
| Registers (Sh, land Seen) | growth, hiding, copied counts (§6) | census, survey, commuting | gentry; a survey can start a rising | burden on the registered (M), revenue (F) |
| Exempt and elite land (E, L) | commendation, distress sales, capture (§5) | survey, discipline | gentry | F; burden concentration |
| Fixed quotas | growth of people and prices (§6) | raise quotas, surcharges | everyone: "New tax", "The promise broken" | F |
| Officials' keeps and capture | distance, thin salaries, long terms (§3) | rotation, censors, salaries | officials | F; registers |
| Hollow garrisons | arrears, officers' capture (§12) | muster, pay, hire | officers, treasury | frontier risk; bands take seats (§15) |
| The court | clan growth, eunuch use (§8) | cut the court | clan, palace | F; compliance |
| Money | silver supply, paper issue (`money.md`) | (money levers) | creditors or taxpayers | burden in coin |
| Harvests and climate | weather (`harvests.md`) | granaries, relief (§9) | treasury | M; memories |
| Rivers and canals | decay without upkeep (§10) | upkeep, repair | the drafted | floods, the capital's food |
| Crowding | degrees outrun posts (§4) | fewer places, more posts | aspirants | E; leaders |

**Recovery** comes from the same variables. A war that kills and scatters people and gentry leaves land abandoned:
the gap between registered and real shrinks because the real falls; a weakened gentry hides less from a survey (the
hidden share is their power share); a new house counts and measures from scratch and sets quotas at a fresh level,
fills granaries and garrisons from its army. There is no new-dynasty bonus. A house that does the same reforms
without falling (a survey, regularised surcharges, frozen and merged head levies) recovers in place, and pays for it
in gentry anger and in the reformer's fall from favour (R§3.7: Zhang Juzheng was disgraced after his death).

### 14. The tribute order

**Investiture is not a grade of tie.** It is a flag and a few fields on `orders.md`'s `Tie` (grade `Gifts` or
`Tribute`, or the liege's `Service`): `Invests` (true when the overlord's patent makes the subject's ruler lawful),
`Hostages` (character ids at the overlord's court), `Marriages` (count of brides from the overlord's house), `Deposed`
(years), `OverlordOffices` (offices the overlord keeps inside the subject, as text in v1), `TradeCap` (the licensed
trade, §14 below). Missions are the tie's own payments at `EveryMonths` (`orders.md`'s `TieDue`); the overlord's gifts
are the tie's `Return`. No event of this design is needed for them.

- **The vassal gets**: a claim term "Invested by <overlord>" +15 in `succession_wars.md`, and against an uninvested
  rival "Not invested" −10 while the overlord's standing is high (the other face of `orders.md`'s `Name` in the
  subject's sum); a licensed trade link to the overlord's market, capped by `TradeCap` (missions × cargo, data), which
  is the only legal trade when the overlord bans the sea; gifts worth 1.5 times the tribute as the tie's `Return`
  (data `gift_ratio`; R§7.1: "worth more than the tribute itself"); the tie's call on the overlord when attacked
  (`orders.md`).
- **The overlord gets**: the tie's standing (`orders.md`); a vote in the vassal's succession contest (weight 0.3 × its
  power share); a quiet frontier; and, with hostages, the power to replace the ruler: `DeposeVassalCmd(tie)` installs
  a hostage heir or other kin, costing standing unless the vassal missed payments or rebelled (the Yuan deposed Goryeo
  kings seven times, R§7.1). Its costs are the `Return`, receptions per mission and the call to defend.
- The vassal pays when trade, gifts and legitimacy are worth more than the mission: this is `orders.md`'s subject's sum,
  with `Return` and `Name` already in it and the trade link's yearly value added. A missed payment is `orders.md`'s
  arrears and grievance. Hostage heirs use `culture.md`'s `HeirsAtCourtCmd` (their culture drifts toward the
  overlord's). Brides go through the marriage design.
- The usurper's problem follows: an overlord may refuse investiture to a usurper, which keeps "Usurper" −20 on him and
  gives the overlord a cause (R§7.1: Hồ Quý Ly's usurpation and the Ming invasion).
- On the stage-1 map the khan's patents to Rus princes and the Mamluk sultan's diplomas for Mecca and Medina are
  ties with `Invests` set.

**Sea policy.** `SeaPolicyCmd(country, level)`: open; licensed (trade only through ports with a trade office,
customs collected); missions only; ban; clearance (the coast emptied 15–25 km inland, R§7.2).

- Legal sea trade through the realm's markets: 1, 0.9, mission links only, 0, 0.
- Of the forbidden trade, a share s is stopped and the rest smuggled, with `money.md`'s ban formula s = e·c/(c + gap):
  e = 0.5 × grip × compliance on the coast (1 under clearance), c = 0.03 (0.5 under clearance), gap = the trade's
  margin. A trade with a margin of 1 (silk for silver) is 1–2% stopped by a ban and about a third by a clearance [C]:
  bans move trade outside the customs, they do not end it.
- **Piracy**: `sea.md`'s target in the realm's coastal zones gains "Smugglers armed" +0.25 × (smuggled ÷ the former
  legal trade), capped at 0.2; lifting the ban removes the term, so piracy falls back at `sea.md`'s rate, to be tuned so
  the term halves in about two years (R§7.3: 601 raids under Jiajing, negligible soon after 1567). Clearance also
  devastates the emptied coast.
- Why a realm bans: a rebel regime or hostile fleet on its coast, pirates, or bullion (`money.md`'s export ban). The
  cost is customs and coastal livelihoods.

**Border markets.** `BorderMarketCmd(country, horde, open|close)`: a market link at a frontier place, horses for tea,
cloth and grain. The realm buys cavalry horses at a premium; the horde's trade gain is added to its peace value in
`hordes_households.md`'s tribute-or-raid sums, so closing a market raises the chance of raids (R§5.5: Altan Khan
"wanted to trade horses"; peace and markets in 1571 after his investiture as a prince). Investing a khan is a
`Gifts` tie with `Invests` over a horde; refusing a marriage or trade gives the horde a grievance (Tumu, R§5.5).

### 15. Rebellion, conquest and the conqueror's choice

- **Bands take seats.** `risings.md`'s bands cannot besiege forts. A band may take an office seat whose fort level is
  at most 1 when its men exceed three times the garrison present there (§12), seizing the seat's public stores and
  its share of the treasury. A band holding three seats for six months becomes a **rebel regime**: a new country with the band's
  leader as ruler, realm type bureaucratic, the claim "Usurper" −20 with terms for its cause ("Rose against famine"),
  and the aim `Throne` in `succession_wars.md`. It collects through the bodies it captured: rebels who hold county
  seats rule with the same clerks.
- **Bodies and gentry choose.** In a contest for the throne each region's office body and gentry are voters in
  `succession_wars.md`'s choice, weighted by the region's share of the realm's gross: utility for a side is its power
  near the region, the gentry's cooperation toward it ("Fed in the famine" by that side, "Our sons can rise" under it)
  and the claim. The house falls when the capital falls or the share against it reaches 0.7 (the deposition rule).
  Most great risings fail because the gentry's militia and the bodies stay with a house that still feeds and pays.
- **The conqueror's choice.** A horde or foreign realm that takes office-ruled regions chooses, by `state.md`'s AI
  yardstick over ten years: (1) **keep the machine**: bodies that submit keep their posts (compliance −0.2 for ten years),
  registers and quotas kept, a conquest corps at the seats, reserved posts (descent route) and paired posts, the
  examinations kept or resumed with quotas; (2) **grant appanages**: regions to the conquering elite as lordships, the
  horde's own way, with revenue to the elite and registers left to decay; (3) **discipline the gentry** (broad
  `DisciplineCmd`). Option 1 usually wins because the machine pays more than grants (Yelü Chucai's argument, R§6.7),
  and the "Foreign masters" term makes it costly until the examinations open posts to the conquered.

### 16. Where the other orders of East Asia sit

- **Japan** (ASH, YOS): `feudal`, drifting to `fragmented` as the *shugo* gain autonomy; the court is a title whose
  appointment of the shogun is a legitimacy term (as the caliph's for sultans), not a government. The later Tokugawa
  order is feudal with a salaried retainer bureaucracy inside each domain (long terms, no avoidance, loyal by status)
  and lords' families held at the capital as a standing hostage rule; its small domains with high oversight are why
  it took more per head than the Qing (R§3.6 [U m]).
- **Đại Việt**: under the Trần, bureaucratic in form with princes' estates as hereditary lordships; a later house that
  forfeits the estates rises toward *b* 1 (the Lê of the 1470s had 1.4 officials per 1,000, R§1.1); a powerless
  emperor beside lords who rule through offices is a household realm with a puppet ruler (`succession_wars.md`).
- **Goryeo**: bureaucratic with κ high (great families held both office and estates; the avoidance law "often not
  well observed", R§1.3), an invested vassal of the Yuan with hostage heirs, Yuan brides and depositions.
- **The Ottomans and Mughals** (later): `hordes_households.md` already carries their rotation and registers; their
  measured registers and survey cycles use §6 unchanged.

## Realms on the stage-1 map that have part of this order

Bureaucratic rule is a degree, not a type. Every quantity of the model (§1) lives on a realm's office bodies and
regions, so the same code runs for a realm that has one piece of the machine and for one that has all of it. The
realm type only sets starting values; the label shown is derived from the bureaucratic share *b* (the share of the
realm's direct and land revenue collected by salaried bodies on terms, §1). Five stage-1 realms have enough of the
machine to matter now, and the investiture form (§14) applies to ties already in the gazetteer.

| Realm (tag, type) | What it has (gazetteer and R§1.6) | How the model applies | Starting values |
|---|---|---|---|
| Byzantium (BYZ, household) | salaried district governors (*kephalai*), a cadastre kept by census inspectors (*praktika*, *apographeis*), tax farming; *pronoia* grants on registered peasants, heritable since the 1270s [U h]; magnates' estates (Kantakouzenos) | crown provinces collected by an office body (term 1–3 years, avoidance weak because *kephalai* were often local magnates); *pronoia* as state's grantee hand on the direct channel; the great magnates stay lordships; registers fairly fresh; no exams, no granary duty | *b* ≈ 0.4; avoidance 0.2; register age 15 years [guess]; exam none; oversight high (a small realm) |
| Mamluks (MAM, household) | bureaux (*diwan*) staffed by hereditary civil scribes; the cadastral survey (*rawk*) of 1313–25; revocable *iqta* assignments; the sultan's grain stores and price policy in Cairo [U m]; the Abbasid caliph in Cairo invests the sultan [U h] | the iqta share is `hordes_households` B1 (unchanged); the bureaux are the clerks' hand (§3) with high capture through scribal families; the register starts fresh (*rawk* 12–24 years old); a public granary in the Cairo region (§9); investiture from the caliph is a legitimacy term (§14) | *b* ≈ 0.3; register age 15 years, assessed share 0.9; exam none; recruitment by family ("protection") |
| The Ilkhanate's heirs (JAL horde; INJ household; CHO, MUZ, KRT) | the Persian *divan* (vizier, accountants) and Ghazan's fixed district assessments of 1295–1304 [U h]; in 1337 the emirs' households hold the posts, and the Injuids turned the crown estates they managed into their own [S, gazetteer] | the divan is an office body with long terms and no avoidance, so capture is near 1 (§3); Ghazan's assessments are a fixed quota about 35 years old (§6); a captured office in a strong household's hands becomes a hereditary lordship after 15 years (§3, the rule of `hordes_households` B7) | *b* ≈ 0.2; capture 0.8; quota fixed, register age 35 years; exam none |
| Delhi (DEL, household) | revenue ministry and measured assessment in the Doab (Alauddin Khalji, up to half the produce) [U h]; governorships and *iqta* given and recalled at will; recalled governors rebel [S, gazetteer]; state granaries and price control at Delhi [U h]; token copper money 1329–32 [U h]; famine of 1335–37 [S, gazetteer] | rotation is `hordes_households` B3; oversight falls steeply with distance (§2), which makes the far governorships (Daulatabad, Ma'bar, Bengal) squeeze and rebel; granary duty and relief in the Delhi region (§9); the token money belongs to `money.md` | *b* ≈ 0.4 near Delhi, falling with distance; register age 20 years in the Doab [guess]; exam none |
| Papal States (PAP, theocracy) | the Apostolic Camera's salaried collectors in every church province of Latin Christendom; provincial rectors appointed from Avignon for short terms, often foreigners [U h]; staff recruited by university degrees in law | the collectors are a salaried body on the church channel inside other realms (`church.md`); the rectors are an office body over the Papal States' crown land with strong avoidance and low oversight (Avignon is far); degrees in law count as the learned route (§4) without quotas | *b* ≈ 0.3; avoidance 0.8; oversight from Avignon |

The same two body fields (term, avoidance) give Venice's rectors (16–32 months, strangers to the town [U m]), the
Italian podestà (a year, a foreigner [S]), French baillis and Castilian corregidores (short terms, an audit on
leaving [U h]) their place, through `state.md`'s bodies, without anything else from this design. Investiture already
exists on the map under other names: the khan's patent (*yarlyk*) for Moscow and Tver, which "the khan could transfer
... at will" (gazetteer, `trib_mos`); the Mamluk sultan's diplomas for the sharifs of Mecca and the emirs of Medina
(gazetteer); the caliph's investiture of sultans. These are `orders.md` ties (grade `gifts` or `tribute`, or the
liege's `service`) carrying the investiture fields of §14; the gazetteer's `tie` text maps onto them.

## What a gazetteer must record for a bureaucratic realm

For the china, northeast and seasia gazetteers (and any realm that starts with `realm_type` `bureaucratic`). All new
fields are optional and additive to the schema in `earth.md`; each carries a `source` or the word `guess`, as
populations do. Where a field is missing the assembler fills it from the polity's block or from the realm type's
defaults (listed last). Units: households, people and grain as numbers (not thousands) unless the name says `_k`;
grain in *shi* (1 shi ≈ 60–75 kg [U m]; say which measure in the source).

**1. Regions are units of appointment.** In a bureaucratic realm a region (`regions_1337.json`) should be one or more
whole units at the level above the county (Yuan *lu* or *fu*; Goryeo *mok* and the *do*; Đại Việt *lộ*), never
part of one: revenue rows, registers, quotas, gentry and granaries are kept per region (`state.md` keeps rows per
gazetteer region). New region fields:

- `"unit": { "level": "lu|fu|zhou|mok|do|lo|...", "seat": "<place name>", "province": "<name of the level above>" }`:
  the office the region stands for, the seat its officials sit in, and the branch secretariat or province it answers
  to.
- `"counties"`: county-level offices in the region; `"counties_staffed"`: how many had a resident appointed
  magistrate (in Goryeo most counties had none and were run from a neighbouring county [U m]).
- `"households_registered"` and `"register_year"`: households on the state's last register and the year of that count
  (Yuan: the 1290 census, by *lu* in the geography treatise of the *Yuanshi* [U m]). With the real population
  (`population_k`) this sets the start of the one shared count of people the state cannot see (`Unregistered`, §6
  and "Shared records"): 1 − registered households × household size (5 [U m], or the source's) ÷ population. `orders.md`'s
  `unbound_share` and places' `people` (hill and forest folk) are part of the same count and set its floor; give both
  where both are known.
- `"land_registered"` and `"survey_year"`: registered land and the year of the last survey, with the unit (*qing*,
  *gyeol*, *mau*), if known.
- `"quota"`: `{ "grain_shi": n, "cash": n, "cash_unit": "<money of account>", "year": n }`: what the region owed the
  state each year. If only a realm total is known, give it on the polity and leave regions blank.
- `"exempt_share"`: share of cultivated land paying no land tax, or a token one: temple and monastery estates,
  princes' and nobles' grants, office land, privileged households. 0–1.
- `"elite_land_share"`: share of land owned by the local elite (official, degree-holding and great landlord families;
  in Goryeo the great families' estates, *nongjang*), whether taxed or not. 0–1.
- `"degree_holders"`: living holders of examination degrees, if known.
- `"granary_shi"`: grain in state granaries in the region (0 if none known to exist). It starts the region's public
  stores (`PublicStore`, the one store record shared with `orders.md`), placed at the places with `storehouses`.
- `"military_households"`: registered hereditary soldier households; `"garrison_present"`: soldiers actually under arms
  there (a guess is acceptable and expected).
- `"works"`: `[{ "name": "<dyke, canal, irrigation system>", "state": "good|neglected|broken", "notes" }]`: river and
  canal works the region keeps (Yellow River dykes, sections of the Grand Canal, the Red River dykes).
- `"grain_tribute_shi"`: grain the region sends to the capital or the frontier each year, and `"tribute_route":
  "canal|sea|river|road"`.

**2. Places carry offices.** New place fields (`places_1337.json`):

- `"office": "capital|province|region|county"`: the place is the seat of an appointed office at that level (record
  the highest). Office seats extend the crown's grip as royal castles do (§2), so every region's `unit.seat` and,
  where the sources allow, every county seat should be a place.
- `"storehouses": n` (`orders.md`'s field; `1` where a state granary is known to have stood and nothing more):
  levels of the `storehouses` building that holds public stores; `"garrison": "<kind>"` for a standing garrison (Yuan: `mongol`,
  `tanma`, `han_army`, `newly_submitted`); `"trade_office": true` for a licensed sea-trade superintendency (Yuan
  *shibosi* ports [U m]); `"exam_hall": true` where provincial examinations were held.

**3. Lordships are only what stood outside the offices.** In a bureaucratic realm the assembler generates no lords;
every province is crown land except listed lordships. List only:

- `"kind": "appanage"`: a prince's or noble's grant of the revenue of named households or land, collected by the
  state's officials and paid over (Yuan *touxia* and the five-household silk grants [U h]). Add `"households"` and
  `"share"` (the share of their tax paid to the grantee). The grantee does not govern; it is a grantee hand in the
  revenue chain (§1).
- `"kind": "native"`: a hereditary chief ruling his own people under the realm's seal and title (Yuan native offices
  in Yunnan, Huguang and Sichuan [U h]). Add `"seal_from"` and `"owes"`. These can later be converted to office rule
  (§3, `GaituCmd`).
- `"kind": "command"`: a princely governorship or regional military command with its own troops, appointed but
  entrenched (a prince ruling Yunnan for the throne [U h]).
- Ordinary `"lay"` hereditary lordships where princes or great families held land with private troops (the Trần
  princes' estates in Đại Việt [U h]).

**4. The polity's machine.** An optional `"bureaucracy"` block on the polity (`polities_1337.json`):

- `"great_offices"`: up to eight named holders, `[{ "office": "<title>", "name", "born", "since" }]` (the chancellor or
  councillors, the head of the censorate, the chief eunuch if he mattered). These become `state.md`'s great offices.
- `"officials"`: ranked civil officials in the realm; `"clerks"`: clerks and runners, if any figure exists.
- `"term_years"`: the usual term in one post; `"avoidance": "none|home_county|home_province|kin"`: the rule that kept
  officials from their home ground (Goryeo's *sangpije* barred kin from serving together [S, R§1.3]).
- `"exams": { "status": "held|suspended|none", "since", "every_years", "per_sitting", "quotas": { "<group or
  region>": n }, "notes" }`. For 1337 note what was in force: the Yuan examinations, held since 1315 with equal
  quotas for four descent groups [S, R§1.5], were abolished by the chancellor Bayan in 1335 and restored in 1340 [U
  h]; Đại Việt examined on a seven-year cycle [S]; Goryeo held them [U h].
- `"recruitment"`: shares of serving officials by route, summing to 1: `exam`, `clerk` (promotion from the clerical
  service, the main Yuan route [U h]), `protection` (sons of officials), `recommendation`, `purchase`, `inner`
  (eunuchs and the ruler's household), `descent` (posts reserved for a descent group, such as the Yuan's
  *darughachi* [U h]). A guess is better than nothing.
- `"court": { "eunuchs": n, "princes": n, "notes" }`: the inner court and the ruling house's stipended members.
- `"revenue"`: a year's total with its parts if known: `{ "grain_shi", "cash", "cash_unit", "salt_share", "year",
  "source" }`.
- `"money"`: the paper note or coin in use, the year it was issued, and its value against face in 1337 if known.
- `"grain_tribute"`: grain moved to the capital each year and by which route (Yuan sea shipments [U m]).
- `"sea_policy": "open|licensed|missions_only|ban"`: what private overseas trade was allowed in 1337.
- `"granaries"`, `"garrisons"`: realm totals where regional figures are missing; garrisons as `{ "<kind>": {
  "rolls": n, "present": n } }`.
- `"frontier_markets"`: neighbours with whom licensed border markets ran (horses, tea, cloth).

**5. Ties of investiture.** Investiture is not a grade of tie. It is a record of `orders.md`'s schema in
`wars_1337.json` (type `tributary` with grade `gifts` or `tribute`, or `vassalage` for the liege's `service`) that also
carries `"form": "investiture"` when the overlord's patent made the ruler lawful (Yuan and Goryeo; Yuan and Đại Việt;
also the stage-1 cases above). The investiture fields go on the same record:

- `"missions"`: how often missions went (`"1 per 3 years"`, or a number a year; the same as `orders.md`'s `every`,
  give either); `"sent"` (`orders.md`'s field): what a mission or a year carried (horses, cloth, gold, silver, people:
  Goryeo's 1385 tribute is the model entry [S, R§7.1]); `"received"`: gifts, titles, the calendar, licences to trade.
- `"hostages"`: persons living at the overlord's court (heirs, princes serving in the guard); `"marriages"`: brides
  from the overlord's house married into the vassal's (eight Yuan princesses married Goryeo kings [S]);
  `"deposed"`: years in which the overlord removed the vassal's ruler (Goryeo: 1298, 1313, 1321, 1330, 1332 [S]).
- `"overlord_offices"`: offices the overlord kept inside the vassal (the Yuan's Branch Secretariat for the Eastern
  Campaign in Goryeo, headed by the Goryeo king; the Ssangseong commandery in the north-east, held by the Yuan until
  1356 [U h]).
- `"trade"`: what trade the tie licensed. A polity with more than one overlord has one record per overlord
  (`orders.md`).

**6. Defaults when the sources are silent** (realm type `bureaucratic`): registered households 0.6 of real at a
register 50 years old [C, R§3.2]; exempt share 0.15; elite land share 0.3 [guess]; term 3 years; avoidance
`home_province`; exams `held`, every 3 years, about 0.5 top degrees a year per million people [C, R§1.5: Ming
0.6–0.9, Qing 0.3–0.7, Yuan 0.25]; recruitment
0.5 exam, 0.3 clerk, 0.2 protection; granary 0.05 *shi* a head [guess, R§5.1 gives 0.13–0.2 at an 18th-century
peak]; military households 0.1 of households with 0.3 present [guess, R§5.4]; sea policy `licensed`; no works.

**Values for the fixed tags in 1337 that the model depends on most** (for the gazetteer agents to confirm or
correct; tags as in the research):

| Tag | Realm type | Most important to record |
|---|---|---|
| YUA | bureaucratic | the 1290 register against real numbers by region; the 1335–40 abolition of the examinations; appanages and temple estates as exempt land; the sea grain shipments; the paper money; the native offices of the south-west; the descent-group quotas and reserved posts |
| GRY | bureaucratic | the investiture tie with the Yuan and its depositions, hostage princes and marriages; the great families' estates as elite land; counties without resident magistrates; the Yuan's offices inside Goryeo |
| DAI | bureaucratic | the princes' estates as hereditary lordships; the seven-year examination; the senior emperor beside the reigning one; the tie with the Yuan |
| ASH, YOS | feudal | not bureaucratic: the *shugo* as lordships, the two courts; the shogunate's own offices are great offices only |

## UI

- **Offices** (in `state.md`'s state panel): per region the office body's term, avoidance, capture, quality and
  oversight, each with its Breakdown; posts filled by route; the chain view gains the heads', clerks' and officials'
  hands with their keeps, so the player sees where a tael is lost between village and treasury.
- **Examinations**: next sitting, places by region and group, degree-holders per head by region, crowding, the
  regional quota table; commands to hold, suspend, set quotas, sell degrees.
- **Gentry**: per region cooperation with its terms and memories, elite and exempt land; commands for census, survey
  and discipline beside the expected anger and the chance of a rising.
- **Empire health**: the ten slow variables of §13 as rows with a ten-year trend, each opening its Breakdown, with a
  warning when one crosses its threshold ("Registers: 58 years since a true count; 0.47 of households seen").
- **Map modes**: households seen (1 − u), oversight, gentry cooperation, public stores against need (months of
  grain), works condition, garrisons present against rolls, the tribute order (ties with `Invests`, payments due and
  missed, hostages), sea policy on coasts, border markets.
- **Annals**: censuses with their counts, surveys, sittings with pass lists by region, famines relieved or not,
  breaches, depositions, bans lifted.
- **A neighbour's view** shows size, standing, revenue per head as an estimate, ties, sea policy and border markets.
  Garrison strength shows as "unknown" until tested in war (spies are later).

## AI

Every lever is valued with `state.md`'s yardstick: revenue gained against cost, discounted at the realm's own marginal
borrowing rate.

- **Census** when a region's register is over 30 years old or Sh < 0.7, and its gentry's cooperation is at least 40.
- **Survey** when land Seen < 0.6 and fiscal pressure F is high, preferring regions whose gentry are weak or
  cooperative; never in a famine year or in two neighbouring regions at once.
- **Quotas**: raise when F is high and unrest low; freeze when unrest is high across many regions, or as a new house's
  promise; surcharges only at war.
- **Examinations**: always held when *b* ≥ 0.3 and the realm has a learned language; extra regional places where
  cooperation is lowest; sell degrees only when F is high and the borrowing rate is above 20%.
- **Terms**: three years with avoidance of the home province unless the clerks' keep exceeds the officials' by half,
  then longer terms; a censorate when the far regions' keeps exceed 0.15.
- **Commute service** where μ ≥ 0.4 and land Seen ≥ 0.6, one region per ten years.
- **Granaries**: hold the target where the budget allows; relieve whenever a region's famine deaths would pass 1% and
  stores or treasure exist; repair works when condition falls below 0.7.
- **Court**: cut clan stipends when the clan costs over 10% of revenue; inner commissions only when bodies'
  compliance is below 0.4.
- **Sea and frontier**: ban the sea when a rebel regime or hostile fleet holds coast within ten days, lift it when not;
  open a border market when the horde's expected raids cost more than the market.
- **Ties**: a vassal seeks investiture when its ruler is a usurper, a minor or contested, or when the trade link is
  worth more than the missions; an overlord deposes only with a hostage heir and a missed payment or rebellion.
- **Conquest**: the choice of §15.

## Calibration targets

Rows for `data/plausibility/55_bureaucracy.json` (group "Bureaucracy"). Most need stage 2 or a test realm: a generated
`bureaucratic` realm of 60 million people, 150 regions, the capital 70 courier days from the farthest seat, run for 300
years (`needs: "bureau_test_realm"`). Rows marked stage 1 run on today's map.

| id | Target | Range | Unit | Source | Needs |
|---|---|---|---|---|---|
| `bureau.officials_per_1000` | 0.12 | 0.08–0.25 | ranked officials per 1,000 | R§1.1 (Ming, Qing) | test realm |
| `bureau.small_realm_officials` | 1.4 | 1–2 | per 1,000 in a realm of 3–5 M | R§1.1 (Đại Việt 1471) | stage 2 |
| `bureau.clerks_per_1000` | 2 | 0.7–5 | clerks and runners per 1,000 | R§1.1 | test realm |
| `bureau.people_per_magistrate_start` | 45,000 | 35,000–60,000 | people per county at founding | R§1.2 (Ming 1393) | test realm |
| `bureau.people_per_magistrate_late` | 150,000 | 100,000–200,000 | after 300 years of growth | R§1.2 (Qing 1750) | test realm |
| `bureau.top_degrees_rate` | 0.5 | 0.25–0.9 | top degrees a year per million people | R§1.5 | test realm |
| `bureau.degree_holders_per_head` | 1/500 | 1/1,000–1/300 | after 150 years | R§1.5 | test realm |
| `bureau.registered_fresh` | 0.9 | 0.85–0.95 | households seen at a founder's count | R§3.2 (0.93 in 1393) | test realm |
| `bureau.registered_household_levies` | 0.45 | 0.3–0.55 | seen after 150 years of household levies | R§3.2 (0.42 by 1550) | test realm |
| `bureau.registered_land_levies` | 0.8 | 0.7–0.95 | seen 50 years after head levies merged into land | R§3.2 (0.79, 1700–50) | test realm |
| `bureau.revenue_flat` | 0.15 | 0–0.4 | nominal revenue growth while people double, quotas frozen | R§3.3 (+13%) | test realm |
| `bureau.revenue_days` | 2.5 | 2–4 | days of an unskilled wage a head | R§3.6 [C, U] | test realm |
| `bureau.revenue_share_output` | 0.05 | 0.03–0.10 | central revenue ÷ output | R§3.6 [U m] | test realm |
| `bureau.burden_over_treasury` | 1.3 | 1.1–1.6 | paid by taxpayers ÷ reaching the treasury | R§1.4 [C] | test realm |
| `bureau.far_keep` | 2 | 1.5–3 | keeps in the farthest third of regions ÷ nearest third | R§8 (Sng) [U m] | test realm; stage 1 (Delhi) |
| `bureau.public_store_per_head` | 0.05 | 0.03–0.1 | years of grain a head at peak | R§5.1 [C l] | test realm |
| `bureau.relief_deaths` | 0.5 | 0.3–0.7 | famine deaths with relief ÷ without, same seed | guess | test realm |
| `bureau.garrison_present_late` | 0.3 | 0.1–0.4 | present ÷ rolls 150 years after founding, no musters | R§5.4 (0.28) | test realm |
| `bureau.eunuchs_late` | 0.5 | 0.1–1 | eunuchs per 1,000 people after 250 years | R§6.4 (0.67 in 1644) [C] | test realm |
| `bureau.piracy_ban` | 0.25 | 0.15–0.3 | coastal piracy under a ban on a high-margin trade | R§7.3; `sea.md` scale | test realm |
| `bureau.piracy_lifted` | 2 | 1–5 | years for the smugglers' term to halve after lifting | R§7.2 | test realm |
| `bureau.rising_to_fall` | 17 | 10–25 | years from the first rising of 100,000 to the fall, where a house falls | R§6.6 | test realm, 10 seeds |
| `bureau.risings_fail` | 0.8 | 0.6–0.95 | share of risings of 100,000 that fail | R§6.6 [U m] | test realm, 10 seeds |
| `bureau.house_years` | 250 | 90–500 | median life of a ruling house under this order | R§6 (Yuan 97, Ming 276, Qing 268, Joseon 518) | test realm, 10 seeds |
| `bureau.mamluk_register` | 0.9 | 0.8–1 | MAM's land Seen in 1340 | R§1.6, gazetteer (*rawk*) | stage 1 |
| `bureau.delhi_far_revolts` | 3 | 1–6 | governors' revolts in DEL's regions beyond 40 courier days, 1337–60 | gazetteer (Bengal 1338, Ma'bar 1335, the Deccan 1347) [U h] | stage 1 |

## Implementation notes

**Shared records with `orders.md`** (coordinator's decision 1 there). This design is likely built first, so it
defines them; `orders.md` reads and writes the same fields.

- `ProvinceState.Unregistered` (float, 0–1): the share of the province's people on no state register. It is
  `orders.md`'s `Unbound`. Written by this design's counts and growth (§6) and by `orders.md`'s flight and return;
  read by both splits (rent and levies on 1 − u in `orders.md`; the state's take on 1 − u here) and by raids and
  captives. Started from the gazetteer (§6 of the gazetteer section) or the realm type's default (0.05 outside
  bureaucratic realms [guess]).
- `ProvinceState.PublicStore` and `PublicStoreReported` (float, tonnes of grain-equivalent): the crown's stores in the
  province, `orders.md`'s `Store`. Capacity derived (0.05 of the province's grain output plus 2,000 t per level of
  `storehouses`); filled by purchase (§9), goods dues and ties paid in goods (`orders.md`); drawn by armies within three
  days, the court, works, resettlement and relief, in `orders.md`'s order. The region-level policy lives in
  `BureauRegion`.
- `CensusDone = 2102` (A = country, B = region, −1 for the realm): the one census event. `orders.md`'s
  `RegisterMenCmd` is `CensusCmd` plus its transfer of men, and its own `CensusDone` (2403) is then not needed.
- Investiture fields on `orders.md`'s `Tie` (§14): `Invests`, `Hostages`, `Marriages`, `Deposed`, `OverlordOffices`,
  `TradeCap`. If this design is built before the tie record exists, they go on the record that carries ties at that
  time and move with it (coordinator's decision 3 in `orders.md`).

**State.**
- `sim/State/Bureaucracy.cs`: `BureauState` per country (`TermYears`, `Avoidance`, `ExamState`, `ExamInterval`,
  `NextExam`, `TopPlaces`, `Routes[]`, `Censorate`, `SeaPolicy`, `Eunuchs`, `Clan`, `QuotaFrozen`, `PostStations`);
  `BureauRegion` per (country, region) (`Oversight`, `Capture`, `Quality`, `CensusYear`, `StoreTarget`, `LoanOut`,
  `ForcedLoans`, `Licentiates`, `Graduates`, `TopDegrees`, `Gentry { Cooperation, Exempt, LandShare, Memories[] }`,
  `MilitaryRolls`, `MilitaryPresent`, `Works[]`); `BorderMarket { Country, Horde, Place, Since }`. `state.md`'s Body
  gains `TermYears`, `Avoidance`, `Capture`, `Quality`; its row gains `Quota` and the hand kinds `Heads` and `Clerks`.
- Save format: new classes; the coordinator bumps `SaveGame.FormatVersion` at the merge.

**Systems** (new files, as `implement_brief.md` asks):
- `sim/Systems/Bureaucracy.cs`: the yearly pass (oversight, capture, keeps, drift, growth of u and E, capture into
  inheritance), quota mode in `state.md`'s chain, the Split hook for landlords' rent.
- `sim/Systems/Examinations.cs`, `sim/Systems/Gentry.cs`, `sim/Systems/PublicStores.cs` (harvest-month buying, selling,
  loans, audits, relief), `sim/Systems/Works.cs` (v2), `sim/Systems/Tribute.cs` (investiture terms, sea policy, border
  markets).
- `sim/Commands/BureauCommands.cs`: `SetTermsCmd`, `CensusCmd`, `FreezeQuotaCmd`, `SetQuotaCmd`, `SurchargeCmd`,
  `RegularizeSurchargesCmd`, `DisciplineCmd`, `HoldExamsCmd`, `SuspendExamsCmd`, `ExamQuotaCmd`, `SellDegreesCmd`,
  `CommuteServiceCmd`, `InnerCommissionCmd`, `CutCourtCmd`, `ReliefCmd`, `SetStoreTargetCmd`, `RepairWorksCmd`,
  `MusterCmd`, `CorpsLandCmd`, `GaituCmd`, `DeposeVassalCmd`, `SeaPolicyCmd`, `BorderMarketCmd`; each with `Cannot…`
  reasons.
- `sim/Stats/BureaucracyCollector.cs` for the harness rows.

**Data.** `realm_types/00_realm_types.json` gains `bureaucratic` and the field `relief_duty`; `buildings/10_realm.json`
gains `office_seat`; `data/common/bureaucracy/00_routes.json` (route qualities), `01_sea_policies.json`,
`02_defaults.json` (gazetteer defaults of the gazetteer section, item 6); `defines` `06_bureaucracy.json` (every
constant above: the 40-day half-distance, capture and keep coefficients, drift rates, Qc, thresholds, memories'
weights and half-lives); `data/plausibility/55_bureaucracy.json`.

**Hooks touched.** `realm.md`: `CrownSeats` accepts `office_seat`; a Split hook (Yield, landlords' rent) and a
Division route in `wages.md` (`LandlordOf(province)`). `state.md`: hand kinds, quota mode, survey's hidden share,
body fields. `harvests.md`: harvest-month stores, relief food, breaches on HarvestFactor. Markets: forced grain
flows, tie trade links, border links. `money.md`: μ for commuting, ρ on coin taxes. `risings.md`: the new unrest terms
(Taxed beyond bearing, Measured and taxed, Forced grain loans, Palace tax-men, Drafted for the river, Our chief
removed, Left us to starve, Fed in the famine), bands taking seats, rebel regimes. `succession_wars.md`: claim terms,
bodies and gentry as voters, the overlord's vote. `structures.md`: Crowding, F, leaders. `culture.md`: K from
degree-holders. `sea.md`: the smugglers' term. `hordes_households.md`: B3, B4, B7, border markets in the raid sum.
`orders_news.md`: courier days. `orders.md`: the shared records above.

**Event kinds** (block 2100–2199): `ExamCycle = 2100` (A = country), `BureauYear = 2101` (A = country; one a year per
country, staggered by id across the months), `CensusDone = 2102` (A = country, B = region). `state.md`'s `SurveyDone`
serves surveys. Ties' payments are `orders.md`'s `TieDue`. 2103–2199 free.

**Cost.** The yearly pass touches each province of a realm with office rule once (u's growth, land drift: about 20
operations) and each region once (about 200): on stage 2 with about 15,000 provinces and 1,000 regions, about 0.5
million operations a year, under 0.01 ms a month amortised. Stores act per region in its harvest month; examinations
every three years per realm; oversight is recomputed only when a capital or a seat changes, from cached courier days.
Office seats add sources to the existing multi-source grip search, which costs the same, and the grip signature cache
holds because seats rarely change. Nothing runs per province per day. Where the sim is already slow: markets cost
about 4.5 ms a month (8.7 on earth) against a 1 ms budget (REGISTRY); grain tribute, tie trade links and border
markets must be entries in the markets' existing flow and link lists, a handful per realm, with no pass of their own.

**Tests.** Idealised register runs settle where §6 says (household levies 0.4–0.5; land levies 0.75–0.85); the four
capture cases of §3; quota mode on a falling Seen raises r and makes arrears above 0.3; examination counts per million
within the harness range, and suspending them lowers cooperation; relief cuts famine deaths against the same seed
without it; a ban raises the smugglers' term and lifting it halves the term in about two years; an invested ruler
carries the claim term and a deposition installs the hostage; a `bureaucratic` gazetteer polity starts with no
generated lords and grip of at least 0.8 at its office seats; two runs give the same hash; save and load round-trip
the new state.

## First version and later

**What the first version must replace in the household fallback.** Until it lands, a `bureaucratic` gazetteer polity
starts as `household`. That gives it `domain_share` 0.5 grown out from the capital with up to 40 generated lords
holding the rest, `domain_yield` 0.38 (the crown as landlord of half the realm), and grip only from the capital and
royal castles. For a realm 70 courier days across this means about a fifth of output taken near the capital and
almost nothing beyond 20 days, where the domain's grip falls under 0.2 and distant domain revolts [C from `realm.md`'s
grip]; R§3.6 asks for about 5% of output everywhere, collected by officials, with almost no lords. The first version
replaces: (1) the realm type values (no generated lords, Yield 0.02, rent to landlords through the Division route);
(2) office seats from the gazetteer's `office` places as crown seats; (3) the reading of the gazetteer's
`bureaucracy` block, region fields and lordships of kind `appanage`, `native` and `command`, with stores into
`PublicStore` and registers into `Unregistered`; (4) the start-log note, which it removes.

**v1** (useful on stage 1, needed before stage 2 loads): the above; office bodies with term, avoidance, capture,
quality and oversight; the heads' and clerks' hands and the officials' keep; the shared records and the census;
quota mode, freezing, raising and surcharges; the gentry body with its terms and the survey's link to it; examinations
as counts with quotas, K and crowding; public stores and relief with their memories; the investiture fields and
claim terms on ties (stage 1's patents and diplomas use them); the harness rows on the test realm and stage 1.

**v2**: commuting service; grain tribute; works and breaches; soldier households and conquest corps; the court and
its cuts; regularised surcharges and sold degrees; rebel regimes from bands and the bodies' choice; the conqueror's
choice; capture into inheritance; `GaituCmd`.

**v3**: sea policy and smuggling; border markets; deposition; tie trade links. Paper money through `money.md`.

**Then** the stage-2 import and calibration against East Asia.

## Honest limits

- No officials below the great offices as people; no factions as parties; no careers.
- No content of learning: the examinations are counts, quotas and their effects.
- Lineages, their estates and their schools are folded into the elite land share and cooperation.
- The Mandate of Heaven is not an idea in the model, only standing memories, claim terms and the bodies' choice.
- No detail inside a region: counties are counts; registers and stores are per province only where they must be.
- Corruption is aggregate keeps; no cases as events except the discipline lever.
- Military colonies' farming is a discount on upkeep, not a land system.
- Registers measure people; they do not change how many there are.
- The gentry is one body per region: degree-holders and great landlords without degrees are not told apart beyond
  the count of degrees.
- The figures for China are from Wikipedia pages and memory of the standard works (research, "Not verified"); the
  harness ranges are wide for that reason.

## Open questions (with recommendations)

1. **Officials as holders (PLAN §5.2) or bodies with oversight?** Recommend bodies, with office seats as crown seats
   through an `office_seat` building (§2); the coordinator to amend PLAN §5.2's line.
2. **Realm type as starting values only, label derived from *b*?** Recommend yes.
3. **Gentry as a body per region on the `nobles` class, not lords?** Recommend yes.
4. **Clerks as their own hand rather than folded into the officials' keep?** Recommend yes: rotation trades one
   against the other, which is the design's central choice.
5. **Oversight's half-distance 40 courier days, halved by a relay post?** Recommend yes, calibrated first on stage 1
   with Delhi's far governorships (`bureau.delhi_far_revolts`).
6. **Quota mode as a property of a `state.md` row rather than a new channel?** Recommend yes.
7. **One census event for both designs (`CensusDone` 2102), `orders.md`'s 2403 released?** Recommend yes.
8. **`Unregistered` as the name of the shared field (`orders.md` calls it `Unbound`)?** Recommend `Unregistered`:
   it fits households hidden on a landlord's land as well as hill folk; `orders.md` renames when it is built.
9. **Public stores per province with region-level policy, rather than a region record?** Recommend per province, as
   `orders.md` needs for armies within three days; the region runs them as one.
10. **Exams as counts, not characters?** Recommend yes.
11. **River course shifts?** Later; v1 and v2 have breaches only.
12. **Paper money?** Later, in `money.md`; the gazetteer records the note in use so the start can show it.
13. **Offer `bureaucratic` to the fictional world's generator?** Recommend weight 0 until v2: without works, grain
    tribute and soldiers the order is half drawn.
14. **East Asian calibration?** Waits for stage 2; v1 calibrates on the test realm and on stage 1's partial cases.

## Decisions (coordinator, 16 December 2026)

1. **Officials are bodies with oversight, not holders.** PLAN §5.2 is amended to say so; office seats extend crown
   grip through the `office_seat` building. This agrees with the state design's decision (officers as bodies, up to
   eight great offices as characters).
2. **Realm type gives starting values only**; the label a player sees is derived from *b*. Yes.
3. **The gentry are a body per region on the `nobles` class**, not lords. Yes.
4. **Clerks are their own hand** in the chain of collection. Yes.
5. **Oversight's half-distance is 40 courier days, halved by a relay post**, calibrated first on stage 1 with Delhi's
   far governorships. Yes; the orders-and-news work supplies courier days when it lands, and until then the realm's
   messenger days from the nearest crown seat stand in.
6. **Quota mode is a property of a row of the state's collection chain.** Yes.
7. **One census event for both designs: `CensusDone` (2102).** The other-orders design's 2403 is released.
8. **The shared field is `Unregistered`** on the province; the other-orders design reads it as its unbound men.
9. **Public stores are per province with region-level policy.** Yes; the harvest system's stores are private stocks
   and stay separate: a public store is the crown's grain, bought, taxed in kind or carried in.
10. **Examinations are counts**, not characters; great offices are the only persons.
11. **River course shifts** wait; breaches only at first.
12. **Paper money** belongs to the money design's later stage; the gazetteer records the note in use.
13. **The fictional world's generator gives `bureaucratic` weight 0** until the second version.
14. **East Asian calibration waits for stage 2 of the map**; the first version calibrates on a test realm and on
    stage 1's partial cases (Byzantium, the Mamluk bureaux, the Ilkhanate's heirs, Delhi, the papal curia).

Event kinds: 2100–2199. Build order: after the state's first stage (the collection chain, registers) and assemblies
(what consent is where there is no assembly); public stores can be built with it or by the other-orders work,
whichever comes first.
