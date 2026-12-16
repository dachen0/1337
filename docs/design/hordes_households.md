# Hordes and households: steppe polities and rule by revocable grants (PLAN.md §5.9)

Status: design (RD7). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/steppe_and_household_states.md`.
Builds on the realm, characters, `succession_wars.md`, `battles.md`, `campaigning.md`, jobs, wages and `ransom.md`.

## Goal

Three realms of 1337 must behave unlike France, without scripts:
- **The Golden Horde**: militarily huge and fiscally tiny, it lives on herds, tribute and captives, and splits when
  plunder fails and khans die.
- **The Mamluks**: land is a register of revocable grants, and bought soldiers make and unmake sultans.
- **The Ottomans**: the same, plus a growing paid household and open succession, strong until cash needs and weak
  sultans turn grants into farms.

## Model

| realm type | lords | land | succession | check on the ruler |
|---|---|---|---|---|
| `horde` | uluses | ranges | `Lineage` | cohesion (plunder) |
| `tribal` | tribes | ranges and towns | `Lineage` | cohesion, falling faster with settlement |
| `household` | offices and grantee bodies | the register | `Open` or `Office` | the household's pay |

None of the three needs consent for war or tax.

### A. Hordes

**A1. Herds.**
- **Class and terrain.** New pop class `herders` (manpower 200 per 1k, one man a tent; peasants 60); new terrain
  `steppe`.
- **Capacity.** Pasture terrains carry `pasture_density` (sheep units per km²): steppe 18, mountains 8, hills 6,
  desert 3. Capacity `K_p = area × density × (1 − farmed share)`, without the `AreaFactor` clamp (steppe provinces
  are 5–20 times the mean). Land job `Herds` employs `K_p / 15` workers.
- **Stock.** `ProvinceState.Herd` is capital, not a harvest.
  - Output and food scale with `min(1, Herd / (herders × 15))`.
  - Each April, `Herd += 0.3 × Herd × (1 − Herd/K_p)`, less a dzud loss that grows with winter severity from the
    harvest weather field. Tune for a regional die-off of 15–30% about once a decade; recovery from a 40% loss
    takes about 6 years.
- **Grain.** A quarter of herders' food must come from farms (bought, tributed or plundered); a shortfall brings
  hunger and raises the ulus's **Want** for raids.

**A2. Uluses and movement.**
- **Uluses.** An ulus is a `Lord` with `Kind = Ulus`: a beg's house, a seat at its winter camp, and a **range** of
  provinces tagged `Winter` or `Summer`. Its herders are its people.
- **Seasons move no pops.** A month table (winter provinces 0.8 present in November–March, summer provinces 0.7 in
  May–September) scales pasture left for armies, captives a raid finds, and where riders muster.
- **Migration.** An ulus whose range has fallen short for two years becomes a `Migration`, an army-like mover
  carrying its pops, herds and riders at 10–15 km a day; on arrival its pops join the new range.

**A3. The war band.** Troop mix `horde` (light horse 0.85, men-at-arms 0.15); riders bring three horses from the
herd, and dead horses come off it. There is no pay: service lasts until the raid ends or 90 days pass. `Supply()`
for these armies is pasture (terrain × season, less what local herds graze) plus 30 days carried, so forest, marsh
and winters away from home feed few. Speed ×2 in open country (about 40 km a day), ×0.6 when captives exceed 0.3 of
the men. Siege progress ×0.25 without captive craftsmen. Battles need one new rule: against `Fortified` with guns
(a wagon fort), light horse fire at half and cannot charge.

**A4. Raid, tribute, patents.**
- **Captives.** A raiding band in `Forage` takes `captive_rate × strength × people present × (1 − shelter)` a day,
  where shelter is 0.3 + 0.15 per fort level, plus lines. Captives leave the pops, ride as `Army.Captives` (dying
  at 0.1 a month), and at home are sold (0.1 gold each in v1), ransomed (`ransom.md`) or settled.
- **Raid value**, previewed: plunder + captives × price − riders and horses lost − catch chance × a defeat's loss.
- **Tribute** `{ Payer, Suzerain, Amount, Arrears }` is paid monthly, and may be passed on to lords without
  consent. Both sides decide on sums that the interface shows side by side:
  - **The payer** pays while `Amount < min(R × L, D + R′ × L)`: R is raids a year if it refuses (at least 0.6), L the
    loss per raid (plunder, captives × 15 years of output, devastation, lords' grievances), D the yearly cost of a
    defence that makes raids unprofitable, and R′ the raids still expected with that defence. Example: "Pay 110 gold"
    against "Refuse: 0.9 × 260 = 234" and "Defend: 70 + 0.2 × 260 = 122".
  - **The horde** accepts at least raid value × raids a year and asks 0.8 of the refusal sum. Arrears of a year
    give it a punitive goal.
- **Patents** `{ Suzerain, Group, Holder, Bid }` cover a group of tributaries (Vladimir: Moscow, Tver, Suzdal,
  Ryazan).
  - The holder collects the group's tribute, pays his bid, keeps the margin, and gains legitimacy and the khan's
    help against defaulters. Rivals may outbid, and a new khan reissues every patent.
  - The khan scores `bid × reliability − threat × (holder's share of group power)²`, so he seldom lets a prince
    pass half. A long holder grows anyway, as Moscow did.

**A5. Cohesion and fission.**
- **Cohesion** C (0..1, per horde) moves each month:
  - it rises with plunder per rider (log), victories and tribute shared out;
  - it decays toward a baseline of 0.4, which falls with the settled share (people in towns and fields);
  - a change of khan costs 0.15, or 0.25 if contested;
  - defeats and dzud cost more.
- **Ulus loyalty** adds "Cohesion" ((C − 0.5) × 80), "My share of plunder", "A puppet khan", "The khan's faith is
  not ours" and "Pastures lost".
- **Fission.** An ulus below −30 with 0.15 of the riders backs a rival claimant (a contest or civil war) or secedes
  (realm revolt) as a new horde with its range.
- **Law `Lineage`.** Candidates are the dynasty's adult men, plus `Lineage`, a count of untracked princes from which
  an ulus can draw a claimant as a new character. Uluses vote by riders, the four *qarachi* begs ×1.5. A beg with
  0.35 of the riders may enthrone a puppet and rule as regent (Mamai, Edigü).

**A6. What closes the steppe.** Buildings `abatis` and `line_fort` give shelter, +0.25 catch chance per level for
bands passing or returning, pasture denial and grip, at the cost of a yearly garrison. Guns and wagon forts win
battles, and settlement ploughs secure steppe, lowering capacity. Then the sums turn: raid value goes negative and
the payer's D drops below the tribute, so it stops paying (1480, 1700). Punitive raids fail, cohesion drops, and the
horde migrates, submits or splits.

### B. Households

**B1. The register.** Each province carries `Register { Khass, Assigned, Waqf, Farmed, Hereditary }`, shares of the
holder's take (output × rent share × grip).
- **Khass** reaches the crown through officials. **Assigned** owes riders: `take × Assigned / rider_cost`, at 0.22 gold a rider-year (3,000 akçe [calc]). They come
  when called, with no backing vote. Compliance falls with short tenure, eroded real value and a weak centre.
- **Waqf** keeps up buildings and ulema and pays founders' families; **Farmed** pays a contract price; **Hereditary**
  is the part of Assigned that no longer returns.

Assessments are frozen at the last survey (`SurveyCmd`), so after a plague holders squeeze (the wages design's
coercion). Start: Mamluks 0.40 / 0.53 / 0.07 (Khass / Assigned / Waqf), Ottomans 0.50 / 0.40 / 0.10.

**B2. Characters at the top, bodies below.**
- **Characters.** Viziers, governors and emirs of a hundred (10–40 a realm) are `Lord`s with `Kind = Office`, not
  hereditary. Each holds a governorship's revenue and command for a term, with a **household** of men, wealth and a
  patron cohort. Loyalty terms: "My next post is the sultan's to give", "Comrades of my cohort", "Rooted here".
  Mamluk emirs hold scattered shares of the Assigned pool with no seat or grip of their own: their power is their
  men in Cairo. Sons inherit no office.
- **Bodies.** Timariots, iqta-holders and the *halqa* form one **grantee body** per governorship (`Riders`,
  `Revenue`, `Tenure`, `Hereditary`, `Loyalty`): they were tens of thousands, acted together and mattered only
  together (pillar 8), and a body costs five numbers.

**B3. Rotation.** Terms default to 3 years. Short tenure raises extraction (up to +10%) and cuts investment and
recovery (× min(1, t/10)); the holder's own grip and "Rooted here" grow with tenure.

**B4. The household.**
- **Recruitment.** By purchase at the slave-market price, with 8 years as cadets; by a levy of a boy per 40
  Christian households (cheap, with unrest); or by enrolling sons and Muslims (free, but Hereditary rises and
  Discipline falls).
- **Pay** is monthly; a donative of 0.25–0.5 of a year's pay falls due at each accession.
- **Loyalty terms.** "Arrears" (−8 a month), "Donative paid", "Our patron reigns" (+30), "New men favoured" (−20),
  "Debased coin", "A rival corps raised" (−30), "A minor on the throne".
- **Kingmaking.** A corps below −40 counts its power in the capital (men × discipline), joined by any corps below 0.
  At half the armed power or more it deposes the ruler (`DeposeRuler(how: Household)`), enthrones its candidate,
  kills the ministers it blames and is owed a donative; below that it riots and is paid off. Depositions come from
  pay and faction, never from a fixed rate.

**B5. Succession by contest.**
- **`Open`** (Ottoman). Sons govern provinces and race for the capital (`succession_wars.md`). The corps vote at ×2,
  and `fratricide` (0.9) is the chance the winner kills his brothers.
- **`Office`** (Mamluk). Sons and office-holders compete by power. A son wins only while no emir has 0.4; the
  strongest emir then rules as regent and deposes him at 0.5.
- **`Seniority`** with the cage. The eldest succeeds; princes hold nothing (no civil wars, −2 to skills). The law
  arises by precedent after two choices of an uncle over a minor son.

**B6. Confiscation and endowment.**
- **Confiscation.** At death or dismissal the crown takes 0.7 of an office-holder's wealth (the ruler sets the rate).
- **Endowment.** To escape it, he endows yearly in proportion to expected confiscation × age: a building (mosque,
  madrasa, caravanserai) in a town, and land moved from Khass or Assigned to Waqf at 10 years' revenue, paid to the
  crown once and lost to it for ever.
- **Waqf** pays upkeep, the ulema, and 0.3 to his heirs: the only hereditary landed income a household state has.
  Seizing it costs legitimacy and the ulema's loyalty.

**B7. Slow failure, from pressures.**
- **Cash.** P = (corps pay + war + donatives) / (Khass + farm payments).
  - Above 1, vacated grants are farmed: a premium now, then 0.6–0.8 of the take for 1–3 years.
  - Above 1.3, life farms (*malikâne*) pay 4 years' profit at once.
  - Debasement cuts loyalty and grants' real value; below 0.6 compliance, service is commuted for cash.
- **A weak centre** (W: legitimacy, minority, recent depositions, defeats) adds 0.02 × W a year to `Hereditary`.
- **Notables.** Farms held 20 years by one interest raise a notable: a hereditary `Lord`, `Kind = Notable`, with grip
  and a militia.
- **Autonomy.** A governor or notable who has held for 15 years, with a household of 0.1 of the realm's men, more
  than 30 courier days away, while W is high, becomes an autonomous vassal (Egypt, Baghdad, Algiers) or revolts.

### C. Meeting the other systems

- **No assemblies**: plunder and pay are the checks. **Towns**: the khan's (trade tax, *tamga*), or crown and waqf
  in households, with guilds but no charters.
- **The ulema** replace the church: paid by waqf, no tithe, judges appointed by the centre, and a mufti's ruling
  strengthens a deposition.
- **Protected peoples** pay *jizya* (0.02–0.04 of output) and govern themselves. Conversion grows with the tax and
  access to office, and cuts the tax.
- **Tribes** inside household realms are `Ulus` lords on the same tribute sums. **Captives** feed ransom and the
  slave market, which feeds Mamluk purchases. A suzerain names its vassal khan (Crimea after 1475).
- **The player** as a horde chooses raids, tribute, patents, plunder shares, claimants and settlement; as a
  household, offices and terms, surveys, the corps, successions and confiscation, and in a crisis farms or
  debasement.

## UI

Horde panel (uluses with loyalty breakdowns, cohesion, claimants); tributaries with both sides' sums, patents and
bids; a raid preview; household panel (register by governorship, corps with pay, arrears and cohort, "Whom would
the household choose?"); map modes for pasture, lines, register shares and tenure; warnings such as "The
janissaries are 4 months in arrears (−32)".

## AI

Hordes raid where value per risk is highest, spare payers, punish arrears, award patents by score and migrate when
the range fails. Households pay the corps first, survey after plague and farm only when P > 1.

## Calibration targets (headless, several seeds, 1337–1537)

| check | target |
|---|---|
| Horde field force; Rus tribute | 10–20% of herders (settled realms 0.2–0.7%); 80–150 gold a year |
| Raids without lines | 6–15 a decade, about 3,000 captives each |
| Steppe polity | lasting split in 80–130 years in most seeds; some decades with 5 or more khans |
| Mamluk-like sultans | mean reign 4–8 years; 60–80% deposed or killed |
| Ottoman-like | reigns about 20 years before seniority; 40–60% deposed after |
| Household realm, year 190 | Khass 0.4–0.55, Assigned 0.35–0.5, Waqf 0.08–0.15 |
| Autonomy | one distant governorship hereditary by 1737 in most seeds |
| Lines | captives halved within 30 years; tribute ends |

## First version (v1)

**v1**: herders, steppe and dzud; the band; captives at a fixed price; tribute with both sums and one patent per
group; uluses, cohesion, secession and `Lineage`; the register without farms; offices on terms; one to three corps
with kingmaking; the `Open` and `Office` laws; confiscation and endowment.

**Later**: migration, farms and notables, the levy, the cage, lines, tribes inside households, Safavids and
Mughals.

**1337**: GOL is Özbeg with 6 uluses, cohesion 0.7 and the Rus as tributaries, Moscow holding the patent. MAM is
al-Nasir Muhammad with 2–3 cohorts. OTT is Orhan with a small register and no janissaries yet. CHA, JAL and CHO are
hordes with low cohesion.

## Implementation notes

**State** (append-only; bump the save version):
- `ProvinceState`: `Herd`, `Register`, `Season`.
- `Country`: `Cohesion`, `Lineage`, `CashPressure`, `Weakness`.
- `Lord`: `Kind` (`Lordship`, `Ulus`, `Office`, `Notable`), `TermEnds`, `HouseholdMen`, `Wealth`, `Want`.
- `GameState`: `Tributes`, `Patents`, `Corps`, `Grantees`, `Migrations`.
- `Army`: `Captives`.
- `SuccessionLaw`: `Open = 3` (unless `succession_wars.md` numbers it first), `Seniority = 4`, `Lineage = 5`,
  `Office = 6`. The gazetteer's `ottoman` maps to `Open` and `tanistry` to `Lineage`.
- Events 1600–1603 (block 1600–1699 in the registry): `CorpsPay`, `TributeDue`, `HouseholdThink`, `MigrationStep`.

**Data**: class, terrain, herd jobs, `common/realm_types`, the `horde` mix, five buildings, `defines/hordes.json`.

**Code changes**: `Jobs.Match` (herd slots by area), `SlotValue` (herd factor), `CrownShare` (the realm division
with the register split); `Harvest` (herds, dzud, grain); `Campaign.Supply`, `MarchSpeed`, `Forage` (pasture,
speed, captives); `Military` (siege multiplier); `Characters.FindHeir`/`Succeed` (new laws, confiscation at death);
`Economy` (corps pay); `Diplomacy` (tribute, patents); new `Hordes.cs` and `Households.cs`.

**Cost (5,000 provinces)**: herds yearly over about 1,500 provinces, the register in the monthly division, a few
corps per realm, uluses and offices through `LordThink`: under 0.3 ms a month.

**Tests**: dzud and recovery; tribute paid if and only if below the refusal sum, ending after a line; no patent to a
prince above half the group's power while a rival bids within 20%; zero plunder with two contested successions
splits a horde; six months' arrears with half the power deposes; an `Office` son falls at 0.5; waqf never shrinks
without seizure; determinism and save/load.

## Open questions

- Are animals a markets good in v1?
- Is one grantee body per governorship enough for scattered Mamluk iqtas?
- Should patents be titles (`titles.md`)?
