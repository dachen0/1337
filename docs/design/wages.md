# Wages, rents and the land–labour ratio (jobs v2; PLAN.md D5, §5.6)

Status: built (agent/wages, December 2026; see "As built" at the end). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/wages_rents_risings.md`. Builds on
jobs v1, harvests (`FoodPrice`, `Gather`), the realm (holder, grip, owed share, compliance) and disease. Feeds
`risings.md`.

## Goal

Divide each province's output between workers, landholder, church and crown, and let the division move with the
scarcity of land and labour and with the institutions that pin it down. With no script, a plague that kills a third
must:
1. raise output per worker and wages, with real wages lagging while prices stay high;
2. leave rents sticky, then let them fall;
3. squeeze lords, who try wage laws and servile reaction;
4. raise unrest (PLAN.md §5.6).

Where collective coercion meets land that needs many hands, the same shock must leave wages flat and output falling
(Mamluk Egypt).

## Model

### 1. Land per hand

For each province:
- K = land job slots × `LandKept`;
- L = filled land jobs;
- x = L / K, the hands per holding.

Matching stays sorted on base outputs, so there is no loop. Land output is multiplied by
`LandFactor = clamp(x^(α−1), 1, land_factor_max)`, with α = `land_labour_elasticity` = 0.3. At x = 0.5 a worker yields
×1.62 and an acre ×0.81 [calc], as Clark's rents (−22%) and wages (+64%) require.

The harvest's `Gather` uses the same factor in place of `food_land_abundance`. Its subsistence fill uses last month's
factor (`ProvinceState.LandFactor`). Fewer hands grow the bread, and the rest go to goods, pasture and crafts. Grain
prices ease without collapsing (London wheat was 57d a quarter in the 1340s and 58d in the 1440s).

### 2. Division (`Division(p)`, cached per province per month)

Y_L is land output; Y_O is everything else.

| Flow | Formula | To |
|---|---|---|
| Tithe T | 0.08·Y_L (`tithe_share`) | church; until it exists, the clergy pops |
| Rent R | g·(h·Y_L + δ·Y_O) | holder |
| Tax X | v1 `tax_share` rule, until finance and assemblies replace it | crown |
| Withheld H | §5 | holder; fines to the crown |
| Labour W_c | class fills − its part of T, R, X − H_c | workers |

Terms:
- h = s·(1 + S·`servile_premium`·policy);
- s = `RentShare`, the free rent share (state);
- S = `Serfdom`;
- premium = 1.0 (villein land paid about twice the free rate);
- δ = `dues_share` 0.04 (mills, tolls, courts);
- g = grip. Rent beyond grip stays with the tenants.

Tax and tithe fall on classes by output, a head tax per head. ΣW + R + T + X = Y.

England-like start (s = 0.143, S = 0.4): the holder takes 0.20 of land output, about 0.11 of all output; tithe takes
0.037, the crown 0.02, and labour keeps about 0.83 [calc]. This matches Campbell's 14% for lords and tithe together.

### 3. Rent is sticky

Each year, s moves toward s* = `free_rent_share` × min(1, x)^0.2 × (1 + 0.5·u), where u is the unemployed share of
rent-payers (the landless bid up entry fines). It closes 5% of the gap a year falling and 10% rising. At x = 0.5,
rent per holding ends about 30% lower and labour income per worker about 68% higher, before prices [calc].

### 4. Serfdom: a premium and a tether

`Serfdom` (0..1) starts by realm type and region: England-like 0.4, Mamluk-like 0.8.

- **Binds:** mobility = 1 − 0.7·S·g.
- **Erodes** yearly: S −= 0.1·S·σ·policy, where σ = max(0, 1 − x/0.95). It halves in about 20 years at x = 0.6
  (Bailey), and does not move while land is full.
- **Grows** only under a lord's Bind policy: +0.02·(1 − S) a year. Bind needs the realm type's `bind_peasants`
  privilege and crown grip at the lord's seat below 0.4. The east re-enserfs because its realms allow it.

`ManorPolicy` (per lord; the crown's for its domain):

| Policy | Premium | Erosion |
|---|---|---|
| Custom | ×1 | ×1 |
| Reaction | ×1.3 | ×0.5 |
| Commute (freedom sold) | ×0.5 | ×3 |

The servile burden shows as a line and feeds risings and migration.

### 5. Wage laws

- `SetWageLawCmd(country, level)`: 0 repeals, 1 proclaims, 2 adds justices. A lord may proclaim one on its own lands.
- At enactment each province stores `WageCap`: income per worker at the commons' `Expected` standard × (1 +
  `wage_law_allowance`). England 0; France ⅓ [unverified].
- Enforcement e = {0.25, 0.5}[level] × grip × compliance × 0.95^(years in force). Lords comply; towns at 0.5. The last
  factor is the justices learning to look away (Cohn).
- Withheld: H = e × 0.45 (the hired share) × max(0, income − cap) × workers. 10% of H goes to the crown as fines.
- Justices cost gold per province. Lords' loyalty is +5 while the law stands and −5 on repeal.
- The alternative, **Welcome settlers** (Florence after 1363), remits newcomers' tax for 5 years.

### 6. Living standards

- **Welfare ratio.** WR = labour income per head / (`subsistence_cost` × (0.7·FoodPrice + 0.3)). England-like peasants
  start at 1.4 [calc from Allen].
- **Expectation.** `PopGroup.Expected` drifts toward WR by 5% a year.
- **Satisfaction.**
  - "Living standard": 0.25·ln(WR / Expected), within ±0.15.
  - "Want": −0.4·(1 − WR) below 1.
- **Growth.**
  - Births: +0.004·ln(WR / 1.4), within ±0.005. Small, because recurrences and later pastoral marriage kept England
    flat.
  - Chronic want: −0.01·(1 − WR).
- **Migration** (yearly, neighbours). Flow = 0.03·size·mobility·max(0, ln(V_q / V_p) − 0.15), with V = WR × employment
  share. Halved across borders; outflow capped at 5% a year. Outflow from serf land is logged as `Flight`.
- **Towns.** Vacant burgher jobs turn nearby peasants into burghers, at up to 2% a year.
- **Irrigation** (`ProvinceDef.Irrigated`). `LandKept` falls 2% a year while x < 0.7 and recovers 1% above 0.9. Land
  never becomes plentiful there.

### 7. The lords' squeeze

Squeeze = 1 − rent / `Lord.IncomeAvg` (a 20-year average). Squeezed lords:
- pick a policy;
- back wars more (plunder, ransom, pay);
- hold it against a crown that will not pass a wage law (a loyalty term).

## UI

Province panel "Who gets the output":
- A stacked bar (labour by class, rent, dues, tithe, tax, withheld), each part with a breakdown.
- Lines such as "0.62 hands per holding: ×1.40 per worker", "Rent 15% of farm output, falling toward 13%" and
  "Servile dues: 6% of the harvest".
- Real wage against expectation; serfdom, its trend and flight.

Elsewhere:
- Map modes for real wages, rent and serfdom.
- The ledger graphs real-wage and rent indices per realm.
- The wage-law dialog previews caps, the sums withheld, fines, unrest and lords' loyalty.

## AI

- **Crown:** enacts a wage law when labour income is more than 25% above `Expected` and lords are squeezed or
  disloyal; repeals it above 15 unrest points; prefers Welcome settlers on a domain short of hands.
- **Lord**, monthly:
  - Reaction if squeeze > 0.15, grip ≥ 0.6 and unrest < 40;
  - Commute if flight > 2% a year, unrest ≥ 50 or S < 0.15;
  - Bind if allowed and squeezed;
  - otherwise Custom.

Each choice lists its reasons.

## Calibration targets

| Target | Value | Source |
|---|---|---|
| Start flows | holder 0.11, tithe 0.035, crown 0.02, labour 0.83 | Campbell 2005 |
| Real income per worker after a 35–45% plague | −15% to +45% at 10 years; +50–100% at 25; +100–150% at 50–100 | Clark, Munro, Allen |
| Rent per holding | ±5% for 10–20 years, then −20 to −30% by 50 | Clark |
| Lords' income | −20 to −45% within a century | [calc] |
| Output per head | +30–60% by 50 years | Broadberry |
| Serfdom | 0.4 → under 0.1 in 40–70 years of scarcity | Bailey |
| Wage law with justices | holds back 30–50% of hired workers' rise for 10–15 years | Putnam, Clark |
| Egypt-like | real wage flat or falling at 30 years; output −30 to −60% in a century | Borsch |
| Welfare ratio (bare bones) | 1.2–1.6 at start, 2–3 after a plague | Allen [calc] |

## Implementation notes

**State** (appended, saved):

| Where | Fields |
|---|---|
| `ProvinceState` | `RentShare`, `Serfdom`, `WageCap`, `LandFactor`, `LandKept` (= 1), `Flight` |
| `PopGroup` | `Expected` |
| `Country` | `WageLaw`, `WageLawDay`, `WelcomeSettlersUntil` |
| `Lord` | `ManorPolicy`, `IncomeAvg`, `WageLaw` |

**Data:**
- `pop_classes`: `pays_rent`, `wage_earner`.
- `realm_types`: `serfdom`, `bind_peasants`.
- Defines: the keys above. `rent_share` becomes `free_rent_share`.

**Code:**
- New `sim/Systems/Wages.cs`: `LandFactor`, `Division(p, Breakdown?)`, `LabourIncome`, `WelfareRatio`, and
  `YearlyWages()` (rent, serfdom, irrigation, migration, towns).
- `Jobs.cs`:
  - `Match` records land slots and fills;
  - `Output` applies `LandFactor`;
  - `CrownShare` and the realm's holder take read `Division`. On the domain the crown gets R + X; on lord land the
    lord gets R and the crown X + R × owed × compliance.
- `Harvest.cs`: `Gather` and the subsistence fill use `LandFactor`.
- `Economy.cs`: the new satisfaction and growth lines; `Expected` drift; the `YearlyWages` call; `AddPops` merges
  `Expected`.
- Commands: `SetWageLawCmd`, `SetManorPolicyCmd`, `WelcomeSettlersCmd`.

**Cost.** `Division` reuses the jobs cache, once per province a month. Yearly passes are O(provinces + edges), about
4k + 24k. Breakdowns are built only on hover.

**Tests:**
1. ΣW + R + T + X = Y everywhere.
2. `LandFactor` at full land, at half, and at its cap.
3. Plague arc (40% dead, S = 0): `RentShare` within 2% after a year; at 30 years, rent per holding −15 to −35% and
   real income +40 to +110%.
4. Serfdom: no erosion at full land; half-life 15–40 years at x = 0.6.
5. Wage law: cap, fines and cost; repeal restores incomes.
6. Egypt case: real income within ±20% at 30 years, and K falls.
7. Migration conserves people and follows the gradient.
8. Determinism, save/load, and breakdowns that sum.

## Open questions

- Labourers gained more than tenants. Should peasants be split into two classes?
- Did fertility rise with wages, or fall with the pastoral shift?
- Should fewer days worked cut output per head?
- Where do withheld wages and tithe go before the church and towns exist?
- The second serfdom also needs grain-export prices (markets).

## As built (agent/wages, December 2026)

**Where.** State `sim/State/Wages.cs` (`WagesState`, null and unsaved with `wages_enabled` false, so a game without
wages hashes as before); rules `sim/Systems/Wages.cs` (land factor, division, the realm-split hook, accessors),
`WagesYear.cs` (the month and the year, migration, towns), `WagesPolicy.cs` (commands, lords' manor policies, AI,
loyalty hook, invariants); defines `data/common/defines/04_wages.json` (every number with its source); rows
`data/plausibility/50_wages.json` and `sim/Stats/WagesCollector.cs`; CLI `wages` (`tools/Cli/WagesReport.cs`: the arc
after the plague and a population account by cause, region and decade); UI `game/src/UI/WagesUi.cs` (map modes Real
wages, Rents, Serfdom; province section "Who gets the output"; country section "Labour").

**One division.** Each month every province's terms are worked out once (`MonthTerms`): free rent, servile dues, dues
on other work and wages held back, each as a share of output, stored in the state. The realm's split reads them in
its `[RealmHook(Split, 200)]` step (`WagesSplit`), so the holder's and the crown's takes and the division the panels
show are the same numbers; `Division(p)` returns labour by class, holder, crown and tithe, which add up to output,
each with a breakdown.

**Departures from the design, and why.**
- *Land factor* `clamp(x^(α−1), 0.6, 2.5)`, not `clamp(…, 1, 2.5)`: over-full land yields less a hand (the Malthusian
  check), and land in use grows 2% of the gap a year while over-full (assarts).
- *The subsistence fill counts rations, not hands*, and takes the food jobs that feed most a hand first, to the normal
  ration plus `food_margin` (0.25, ramped in where land is to spare); other work comes before more grain. A quota in
  hands let pasture (0.85 rations a hand) use up the farmers the fields (3.0) needed, and provinces with land to
  spare starved in ordinary years.
- *Engel demand* (not in the design): the rent-paying classes' population jobs (crafts, carting, cottage work) grow
  with their two-year welfare ratio against the start, elasticity 1, at most ×2.5. Food a head is fixed and surplus
  food is worth nothing at the margin (price elasticity 1 above the ration), so without it the freed hands grow grain
  nobody buys and output a head does not rise.
- *Rent*: target = `free_rent_share` (0.2, not 0.143: the realm's take at the start would otherwise fall by a third
  against Campbell's 16% to landowners) × land output a holding × (1 + 0.5 × unemployed share); no `min(1, x)^0.2`
  term, since output a holding already falls with x; rises as slowly as it falls (5% of the gap a year), since a
  faster rise ratchets rents up on dear years.
- *Living standards*: births follow a two-year average of the welfare ratio (`living_monthly` 0.04) against the
  class's own ratio at the start, 0.006 × ln at most ±0.005 (elasticity 0.12–0.26 × 33 per 1,000; England's birth
  rate 28–38); the design's 0.004 against a fixed 1.4 made poor provinces shrink from the first day. No deaths term:
  one fitted to the population curve was removed. Chronic want (0.01 × (1 − WR)) has no source and is family's to
  replace. "Want" in satisfaction is −0.1, not −0.4: satisfaction moves output, so a large term fed on itself.
- *Towns*: vacant burgher jobs draw up to 0.5% of a province's peasants a year (Wrigley 1967: London's 8,000 a year
  ≈ 0.15% of England), not 2%.
- *Migration and towns in the population account*: each move between provinces is counted with
  `PopAccount.Migrated(from, to, k)`, the town draw as a change of class (`AccountMove`), groups left too small through
  `RemoveTinyPops`; the births and want terms are inside the growth rule, so they land in the account's natural
  increase (`LivingGrowthTerms(p, g)` splits them; the CLI `wages` report shows them apart).

**Open questions, answered.**
1. *Two peasant classes?* Not split. Labourers' larger gain shows only through the wage law (the hired share, 0.45,
   is what a cap holds back). A split needs holdings of different sizes (settlement) and households that hire
   (family); until then it would double the pop groups for one row.
2. *Fertility with wages or against the pastoral shift?* With wages, at the measured elasticity, as a bridge: the
   pastoral shift works through later marriage of servants in husbandry (Voigtländer and Voth), which is family's
   (`family.md` §9 replaces this term).
3. *Fewer days worked?* Not built. The welfare ratio assumes the same days a year throughout; annual earnings rose
   less than day wages (Hatcher; Humphries and Weisdorf 2019), so real income at 10–25 years is if anything too high.
4. *Withheld wages and tithe:* withheld wages go to the holder (the crown's stewards on the domain), a tenth as fines
   to the crown; the tithe (8% of land output) is income of the clergy pops until the church collects it through
   `TitheShare(p)`.
5. *Second serfdom and grain prices:* binding follows the lords' squeeze where the realm type allows it and the
   crown's grip at the lord's seat is weak; the grain-export price that made demesne farming pay in the east is not
   wired (markets and wages, later).

**Accessors for other systems.** `LandPerHand(p)`, `LandFactor(p)`, `RealWage(p)` and `WelfareRatio(p, cls)`,
`ExpectedWelfare`, `LivingStandard(p, cls)`, `RentPerHolding(p)`, `LordIncomeTrend(lordId)` and `Squeeze(lordId)`,
`TitheShare(p)`, `Serfdom(p)`, `ServileBurden(p)`, `WageCapOf(p)`, `WithheldShareOfIncome(p)`, `FlightOf(p)`,
`Division(p)`, `LivingGrowthTerms(p, g)`; settlement may write `WagesState.LandKept`.

**For disease and family.** The living standard to read is `LivingStandard(p, cls)`: the welfare ratio of a class in
a province (what it keeps against the bare-bones basket at local prices), averaged over about two years; the
month's value is `WelfareRatio(p, cls)`, and both live in `WagesState.Living` / `Welfare` (province × classes + class).
A pop group reads its class's value in its province. 1 is the bare-bones line; England-like peasants start near 1.4.

**Calibration, December 2026** (4 seeds, 100 years, against the same code with `wages_enabled` false). In range:
output a head after the plague ×1.40 (1.35–1.65; ×0.96 without wages), real wages ×1.8 (1.6–2.5), the start's
division (labour 0.83, holder 0.12, crown 0.016, tithe 0.037), welfare 1.37 at the start and 2.3 after, serfdom
0.36 → 0.04 in 60 years, famine after the plague ×0.41 of before (0–0.6; ×0.81 without). Out of range, with the
system that owns the cause: the population rows (disease's recurrences at 10–20 per 1,000 a year after the first
wave against births of about 5; its town term raised by a larger burgher share; family; settlement); rents and the
lords' income fall too far (the land keeps emptying; prices fall at once, with no money stock per head to hold them
up: money); real wages rise too soon at 10 years (the same price lag); non-farm workers 0.51 and agriculture's
share 0.36 (food a head is fixed in the harvest's prices, so all extra income goes to crafts and carriage: wages
with harvests); the Egypt-like rows (collective extraction that holds the assessed total is not modelled: wages);
the wage law holds back 0.26 (0.3–0.5).
