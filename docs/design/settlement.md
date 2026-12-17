# Land and settlement (PLAN.md §5.9)

Status: v1 built (agent/settlement, December 2026; see "As built" at the end); v2 and v3 design. Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/land_and_settlement.md`. Builds on
jobs v1, harvests, geography (built, off by default), wages (design), markets, campaigning and disease. Feeds risings,
technique (husbandry and drainage are practices), belief (refugees) and the sea (timber).

## Goal

Without scripts:
1. After a plague of a third or more, arable shrinks 10–30% in a century, mostly at the margin.
2. Villages empty faster than fields: 15–30% in a German-like region, 40–70% in poor uplands.
3. Flocks grow where wool sells, and woods regrow.
4. Under renewed pressure, grass is ploughed first, then scrub, then wood; marsh is drained when grain pays for it.
5. Emptied land refills in 30–100 years, and towns grow only by inflow.
6. Climate wanders with its measured variance, and cold decades lower the cultivation limit, with no dates.

## Model

### 1. Land stocks

**Stocks.** Each land province's area A (kha) splits into five stocks: **arable**, **pasture**, **scrub** (reverting
land), **wood** and **waste** (heath, moor, marsh, rock, desert).

**Ploughable land.** P = A × terrain `ploughable` × climate share (§9), plus land made by works (§6). Only works can
use waste marked `drainable` or `irrigable`.

**Start values.** Terrain `land_use` gives the starting shares as arable/pasture/scrub/wood/waste:
- farmland: .55/.22/.05/.10/.08, ploughable .85;
- forest: .15/.10/.07/.63/.05, ploughable .60;
- marsh: .47 drainable waste.

For the real world, `arable` and `forest` in `regions_1337.json` override the shares (England: 35% arable, 7% wood).

### 2. Jobs from land (changes to jobs.md and wages.md)

`land_jobs` gain a `land` key, and slot counts follow the land in use.
- **Kinds.** Fields, grain and wine are arable; livestock, wool and horses are pasture; wood and furs are wood. Mines,
  salt and fish have no key.
- **Herds.** A new pasture job, **Herds**, on every terrain, taken out of Fields: Herds = Fields × 0.2·pasture /
  (arable + 0.2·pasture). Day 1 is therefore unchanged.
- **Slots.** Slots of kind k = density_k × land_k, with the density fixed at the start (`Land0`). Arable turned to
  pasture loses four-fifths of its jobs.
- **Wages.** In wages.md, K becomes these slots and `LandKept` goes (its irrigation rule stays until works replace it
  in v2). `LandFactor`, rent and serfdom stay.
- **Capacity.** `PopCapacity` is × (0.8·arable/arable₀ + 0.2·pasture/pasture₀).

### 3. Neglect (yearly)

Let x_k be the filled share of slots of kind k.
- **Arable** holds down to `arable_min_hands` 0.5 (longer fallows, doubled holdings). The untenanted part is U = arable
  × max(0, 1 − x_A/0.5), and 40% of U becomes pasture each year.
- **Pasture** left ungrazed (x_P < 0.3) becomes scrub at 1/15 a year.
- **Scrub** becomes wood at 1/40 a year.
- **Wood** cut beyond its yield becomes scrub.

So a 40% plague (x ≈ 0.6) untenants little, and the recurrences that push x below 0.5 empty the margin.

### 4. Choosing the use (yearly)

**Target.** a* = a₀ × Π, capped by P and by what the hands can till, L_A/(0.5·d_A), where
Π = (real wage / start)^−0.6 × (food price / pastoral price)^0.5 × climate (§9) × husbandry (§10).
Each factor shows as a tooltip line. A wage of ×1.6 gives a* ≈ 0.75 a₀, England's loss by 1450 **[calc]**.

**Contraction.** Holders turn up to 3% of arable a year into pasture.
- Untenanted land goes first.
- Tenanted land goes only under a lord's **Enclose** policy (grip ≥ 0.6, pasture rent ≥ 1.3 × arable rent). The
  displaced lose work and migrate, and risings gain an "Enclosure" cause.
- A crown **Tillage law** forbids this as far as grip × compliance reach, at a cost in lords' loyalty.

**With production's pastoral use (P1b, `production_pastoral`; `docs/design/production.md` §14 P1b).** Four steps
read production instead of the 1337-relative rules above:
- *Neglect* reads u: the arable the crop days cannot work at the floor of their curve lies idle, and 40% of it a year
  goes to grass (`IdleArable`), in place of hands a holding against `arable_min_hands`.
- *Grazing* reads the herd: grass goes to scrub when the herd against 1337's, over the pasture against 1337's, falls
  below `settlement_ungrazed`, in place of the hands against 1337's.
- *The target* is the arable the crop days work at custom, within the ploughable land, in place of the wage and price
  elasticities; where a hectare of grass returns more than the arable's last, no more is ploughed.
- *Contraction* turns up to 3% of the arable a year to grass where the last hectare of grass returns more than the last
  of arable, both in rations a year at the place's own days, the arable's seed off (`PastoralConversion`): no rule
  says scarce hands move land to grass; the two curves do. With grass counted as food alone (its wool and hides wait
  for P5), its last hectare rarely beats the arable's: land goes to grass mostly as idle arable.

**Expansion.** The cheapest stage comes first: grass at 6 labour-days a ha, scrub at 35, wood at 110.
- **Labour** comes from idle peasants (the unemployed, plus 60 days a year from the underemployed) and from settlers.
- **Pay-off.** A stage is cleared while 10 years of a new kha's value (d_A × fields output × q × food price × climate)
  exceed its days × the day wage.
- **Quality.** The next land is poorer: q = 1 − 0.5·(a/P)².
- **Pace.** More than 1% of A a year needs settler terms or colonists.

### 5. Who decides and pays

| actor | does | pays | gains / risks |
|---|---|---|---|
| households | clear, drop land, move | labour | land, food |
| lords | convert vacant holdings; enclose; settler terms; reserve woods | rent forgone, unrest | flock rents, settlers |
| towns, investors | drain and irrigate by charter | gold | new rents; sabotage |
| crowns | tillage law; colonies; charters; works in household states | gold, loyalty | tax base, manpower |

**Settler terms.** `SetSettlerTermsCmd(holder, province, freeYears 0–16)` is the holder's counterpart of wages.md's
Welcome settlers: the crown's command remits tax, and these terms remit rent. Newcomers pay no rent for the term, and
Access (§8) becomes 1 + 0.05 × free years × vacant share.

**Colonies.** `PlantColonyCmd(country, province, households, source)` costs about a year of a household's output per
household. Colonists clear at half the days.

### 6. Works (v2)

**State.** `WorkState` holds the kind (dyke, drain, canal, terraces), area, condition (0..1) and owner. `common/works`
gives each kind its costs and hazard.

**Building.** `CharterWorksCmd` turns drainable or irrigable waste into pasture or arable. The cost falls with the
depth of the drainage practice, so hired Dutch masters bring the practice with them.

**Upkeep.** Supply = min(1, hands/need) × (1 − devastation) × order, where order is 0.5 under a rising or below 0.4
grip.
- A shortfall costs condition 0.1 × the shortfall a year; full upkeep restores 0.05.
- Yields are × (0.5 + 0.5·condition).

**Failure.** The chance is hazard × (1 + 9·(1 − condition)²) a year, drawn against seeded storms, floods or the Nile.
- A failure sends the land to waste or pasture.
- Repair costs half the build.
- A kept sea dyke fails about once a century, a neglected one within 10–30 years.

Egypt's decline after a plague is upkeep left unpaid.

### 7. Wood (v2)

Supply is 2.5 t/ha a year. Demand is fuel (1.2 t a head at 10 °C, plus 0.1 t per °C colder), charcoal, building and
ships. `WoodPrice` = (demand/supply)^0.5, kept within 0.5–4.
- Overcutting turns wood into scrub.
- Iron output is × min(1, wood / charcoal need), because charcoal does not travel.
- Ships cost × `WoodPrice`.
- A holder's **Reserve** stops clearing and overcutting.

### 8. Migration (extends wages.md §6)

wages.md's flow between neighbours stays: 0.03·size·mobility·max(0, ln(V_q/V_p) − 0.15), halved across borders, with
outflow capped at 5%. This design adds:
- **Attraction.** V = WR × employment × Safety × Freedom × Access.
  - Safety = (1 − 0.6·devastation)(1 − 0.5·hunger)(1 − 0.3·front line).
  - Freedom = 1 − 0.3·serfdom.
- **Affinity** multiplies the flow:
  - culture: the same 1, the same group 0.6, other 0.3;
  - religion: the same 1, tolerated 0.6, persecuted 0.1;
  - a settlement law: inflow × 0.7.
- **Towns** draw from provinces within 10 days, weighted e^(−days/3), to fill burgher jobs. `urban_mortality` is −0.5%
  a year above 10,000 people and −1% above 100,000.
- **Refugees.** Expulsion, persecution, devastation > 0.6 or hunger > 0.5 start a `RefugeeFlow`.
  - It goes to destinations within 60 days, scored by affinity × welcome × e^(−days/20).
  - It arrives over months through `AddPops`, carrying culture, religion and crafts (practice depth).
  - Those who fled war go home when it heals.

### 9. Climate

**Generator.** About 60 nodes, 1,000 km apart, each draw two anomalies a year:
- **Temperature:** T = d + c + v.
  - d: AR(1), ρ 0.75, σ 0.30 °C.
  - c: AR(1), ρ 0.98, σ 0.15 °C.
  - v: volcanic. A 0.03 chance a year, U(0.3, 1) °C, decaying 1, 0.5, 0.2.
- **Moisture:** M (in SDs of rain) is AR(1) at ρ 0.6 and σ 0.3, plus AR(1) at ρ 0.98 and σ 0.2.

The yearly noise stays in the harvest's weather. Draws come from `State.Rng`, correlated over 2,000 km (T) and 700 km
(M). Provinces interpolate four nodes. `climate_base_offset` (−0.5 °C) turns geography's modern means into the
period's. This matches HadCET at 1, 10 and 30 years, and a run's coldest decade sits about 0.8 °C below its mean.

**Effects.**
- **Yields.** `YieldFactor` gains a "Climate" line, × (1 + s_T·T + s_M·M).
  - s_T = d ln(warmth sum)/dT, from `Temp` and `TempRange`: 0.13–0.19 at the cold margin, about 0 in the south.
  - s_M = 0.1 × `RainfallVariability`/0.2 in dry lands.
- **Cultivation limit.** The height where the season drops below 150 days moves 154 m per °C. P's climate share is the
  land below it, read from a new geography field, `ElevDeciles`, or interpolated between `Elev` and `ElevMax`. Arable
  above the limit yields half, so §4 drops it.
- **Crops.** Wine is × clamp((season − 190)/30, 0, 1). Herds take half of s_T.
- **Hard winters** freeze rivers and northern seas and kill olives.

### 10. Husbandry and soil

The husbandry practice (technique) raises Π and yields. `Fertility` (0.8–1.2) falls under arable with little grass and
recovers under grass.

### 11. Villages on the map

`Villages` = tilled arable / village size.
- **Size** comes from region data (0.3–0.5 kha in north-west Europe), × x^(−0.25), because survivors take over empty
  holdings. That is why villages empty faster than arable shrinks.
- **Losses** become `Deserted`.
- **Gains** refill deserted sites before new villages are founded.
- **Placement** is seeded by province id, best ground first, with ruins for the deserted.
- **Shapes** of provinces never change.

## UI

- **Province panel "Land":** stocks against P, the a* breakdown, villages, works, wood, migration by reason, settler
  terms.
- **Map modes:** land use, forest, change since 1337, villages and ruins, decade climate, cultivation limit, migration.
- **Ledger:** arable per head, forest, temperature.
- **Orders** preview their cost and whom they anger.

## AI

- **Lords** enclose when pasture rent > 1.3 × arable, grip ≥ 0.6 and unrest < 40. They offer terms when over 15% of
  holdings are vacant, and reserve woods when they own yards or furnaces.
- **Crowns** pass tillage laws when enclosure leaves over 3% unemployed, plant colonies that repay within 20 years, and
  keep up works first in household states.
- **Investors** drain when rent / cost > interest + 3%.

Every choice lists its reasons.

## Calibration targets

| target | value |
|---|---|
| day 1 | land slots, output and crown income unchanged |
| arable after a 35–50% plague with recurrences | > −5% at 10 years; −10 to −30% at 50–100 |
| deserted villages, 150 years on | German-like 15–30%; uplands 40–70%; rich lowlands < 10%; Norway-like 40–60% |
| wood after a plague | +2 to +8 points of land in a century |
| a wool exporter's pasture | +20–50% in a century |
| refill after a 50% war loss | 50–80 years |
| reclamation, Holland-like | 1–2 kha a year while grain is dear; < 0.3 after |
| towns | a 400k town needs 1.5–2.5% inflow a year; urban share (≥ 10k) 5–6% in 1500 → 9–10% in 1750 |
| movement across province borders | 0.3–1% a year in normal times |
| climate | annual SD 0.6–0.7 °C; lag-1 0.15–0.4; decade SD 0.28–0.43; 30-year SD 0.17–0.26; coldest decade −0.6 to −1.0 |
| failures in short-season provinces, coldest decade | ×2–3 |

## Smallest useful first version

v1 is §1–4, temperature from §9, and §11, behind `settlement_enabled` and `climate_drift`. It uses labour but no gold;
until wages are built, output per worker stands in for the wage.

The post-plague chain then plays out like this:
1. Plague lowers x. Wages rise, and grain is cheap against wool.
2. a* falls, and lords put vacant holdings to grass.
3. Recurrences untenant the margin. Villages empty and ruins appear.
4. Ungrazed grass turns to scrub, then wood, and the forest map greens over 50–100 years.
5. Herds employ fewer people at better pay.
6. As numbers recover, idle hands and cheaper labour lift a*. Grass, scrub and wood are ploughed back in turn, each at
   higher cost.

v2 adds works, wood, refugees and town catchments, so drainage follows dear grain. v3 adds moisture, irrigation and
seasonal labour.

## Implementation notes

**State** (appended, saved):
- `ProvinceState`: `Arable`, `Pasture`, `Scrub`, `Wood`, `Waste`, `Land0[3]`, `LandStamp`, `Villages`, `Deserted`,
  `Founded`, `ClimT`, `ClimM`, `Fertility`, `SettlerYears`, `SettlerUntil`.
- `GameState.Climate`: `TDec[]`, `TSlow[]`, `MDec[]`, `MSlow[]`, volcanoes. In v2 also `Works` (sorted by id) and
  `Refugees`.
- `Lord`: `Enclose`, `Reserve`.
- `Country`: `TillageLaw`, `SettlementLaw`.

**Data:**
- terrain: `land_use`, `ploughable`, `drainable`, `irrigable`;
- land jobs: `land`;
- the Herds job;
- `common/works`;
- defines `settlement_*` and `climate_*`;
- `ProvinceGeo.ElevDeciles`, written by `geogen`.

**Code:**
- New `Settlement.cs`: `YearlySettlement` (September), `LandScale`, `TargetArable(p, Breakdown?)`.
- New `Climate.cs`: `YearlyClimate` (in the harvest month, before `RollWeather`), `ClimateYield`, `CultivationShare`.
- `Jobs.cs`: `Match` scales land slots, and `IsCurrent` compares `LandStamp`, so each province's jobs are rebuilt once
  a year.
- `Harvest.cs`: `YieldFactor`.
- `Economy.cs`: `PopCapacity`, `urban_mortality`.
- `Wages.cs`: K, V, catchments.
- Commands: `SetSettlerTermsCmd`, `PlantColonyCmd`, `CharterWorksCmd`, `SetTillageLawCmd`, `SetLandPolicyCmd`.

**Cost.** About 50 operations per province a year, 0.25 M on 5,000 provinces. On top come 60 climate nodes, 20k
interpolation weights, and 300 towns × 50 sources from the market paths. The total is under 2 ms a year, in a fixed
order.

**Tests:**
1. Stocks sum to A and none goes negative.
2. Day 1 is identical, and the hash is unchanged with both defines off.
3. Neglect half-lives hold.
4. The plague arc (`--cull 0.45` plus a recurrence) is on target at 60 and 120 years.
5. Clearing goes grass, then scrub, then wood, and stops when it does not pay.
6. A tillage law blocks enclosure.
7. A neglected dyke fails within 30 years in 90% of seeds.
8. Climate statistics are within their bands over 4 seeds × 400 years.
9. The cultivation limit moves 154 ± 5 m per °C.
10. Migration conserves people.
11. Save and load gives the same hash.
12. The performance budget holds.

## As built (agent/settlement, v1, December 2026)

**Where.** State `sim/State/Settlement.cs` (`SettlementState`: per province, kha, `Arable`, `Pasture`, `Scrub`, `Wood`,
`Waste`, `Ploughable`, the 1337 values, `Villages`, `Deserted`, the households' `FoodTarget`, the holders' price
reckoning `Dear`/`Dear0`, and last year's flows `Neglected`, `Converted`, `Cleared`, `Days`); null and unsaved with
`settlement_enabled` false, so a game without it hashes as before (test `HashUnchangedWithSettlementOff`, pinned on
main at 12bc3ed, save format 10). Rules `sim/Systems/Settlement.cs`; defines `data/common/defines/05_settlement.json` (every number with its
source) and `sim/Data/SettlementDefines.cs` (with their checks); rows `data/plausibility/55_settlement.json` and
`sim/Stats/SettlementCollector.cs`; CLI: the land account in `run --popaccount` (`tools/Cli/LandAccountReport.cs`:
famine, want and food eaten by how full the land is and by land a head, land in use against people by decade,
deserted sites by region and terrain, `<popaccount>_land.csv`); UI `game/src/UI/SettlementUi.cs` (map mode "Arable
since 1337", province section "Land" in Food and health); mod `mods/settlement_off`; tests `sim.tests/SettlementTests.cs`.
Settlement needs wages: with `wages_enabled` false it is off whatever its switch says.

**Hooks in shared files** (one line each): `GameState.Settlement`; `Simulation.cs` runs `MonthlySettlement` after the
wages (it acts in `settlement_month`, September); `Invariants.cs` calls `CheckSettlementInvariants` (stocks sum to
the area, none negative, arable within the ploughable land, the food target within its guard); `GameData.cs` calls
`ValidateSettlement`; `StatsCollector.cs` lists the collector. In wages: `SettleWages` ends with `InitSettlement`;
`YearlyLand` skips its own clearing (`land_clearing`) while settlement is on; `LandFactorAt` reads the land curve
(below); the subsistence fill reads the food target. In jobs: `ProvinceJobs.FoodTarget`, set by `Match` and checked
by `IsCurrent`, so a cached match is never stale (public to read, for the jobs test). In the harvest: `Gather` takes
the land's food from `LandFood`. Tests: the switch is in `WorldFixture.LaterOff` (the golden hashes run with it
off); `JobsTests` reads the province's food target for the subsistence rule; `WagesTests` checks the curve past its
ceiling with settlement on and wages' floor with it off. (`CampaignTests.MoreSoldiersDieOfAttritionThanInBattle`,
skipped on main since armies by source, fell 6% short on its seed 11 with settlement on; seed 13 leads on and off.)

**The year (September, every land province).**
1. *Neglect.* x_A = hands per arable holding against 1337 = (peasants / arable) / (1337's). Arable beyond what
   `settlement_min_hands` 0.5 can work is untenanted, U = arable × max(0, 1 − x_A/0.5), and 40% of U goes to grass.
2. *Ungrazed grass.* Pasture grazed by under 0.3 of the 1337 hands a hectare of pasture goes to scrub at 1/15 a year;
   scrub above its 1337 extent goes to wood at 1/40 a year. The 1337 scrub is held by grazing and cutting (wood is v2).
3. *The holders.* Target a* = arable₀ × (peasants' two-year welfare ratio against 1337)^−0.6 × husbandry (1; the hook
   for technique), within 0.5–1.5 of 1337 and the ploughable land; every factor is a tooltip line. Holders put the
   untenanted holdings left after neglect to grass toward a*, at most 3% of the arable a year. Tenanted land is never
   taken: survivors and heirs take up vacant holdings down to half the hands (Razi), and enclosure is v2.
4. *Reclamation.* Where a* is above the arable: grass, then scrub, then wood are ploughed back at 6, 35 and 110
   labour-days a hectare, with the days of the unemployed peasants (250 a year) and of the slack season of hands
   beyond one per 1337 holding (60 a year). These days are taken from no job's output: the unemployed hold no job,
   and the slack season is outside the working year the job fill counts; the days spent are recorded (`Days`) and
   shown. A stage is cleared while ten years of the land's share of a new hectare's yield (by its quality) repay its
   days at the day wage: the ratio is 10 × (1−α)/α × (land workers a kha) × quality × 250 / days a hectare, since the
   output a hand cancels; at most 1% of the province's area a year; never past wages' land kept of 1 (the terrain's
   land jobs are the most holdings in this version).
5. *Wages' land kept* moves in proportion to the holdings in use, arable by quality plus pasture at a fifth of the
   hands: H = arable₀ × Q(arable)/Q(arable₀) + 0.2 × pasture, Q(a) = a − 0.5·a³/(3P²) (the worst land is given up
   first and ploughed last). Wages' irrigation decay still multiplies land kept without moving the stocks (works, v2).
6. *Villages* = arable / (0.4 kha × min(x_A, 1)^−0.25); a fall adds deserted sites, a rise refills them first.
7. *The food target* for the coming year (below).
Land is conserved: every move takes area from one named stock and adds it to another; waste never changes in v1.

**The production function of land (the harvest seam).** With settlement on, food from land is computed in one
function, `LandFood(p)`, whose arguments are each a line of the harvest's breakdown: per land class (arable, and
pasture where the province's land good is livestock, wool or horses) the area in use and what it is worth in 1337's
land, the hands on it, the rations a hand grows on a full holding (the class's soil and season as in 1337: the
terrain's land jobs), the year's weather (grain takes the full swing, beasts half; the year's yield carries husbandry's harvest effect and
devastation, as the harvest's own yield does); then the response to hands per holding over all the land in use;
technique: know-how's factor on each land job (`TechniqueJobFactor`, 1 with know-how off), the one jobs' `SlotValue`
applies to the value of the same work, so food and value agree; and works (none yet). Wages' subsistence fill still
counts rations a hand without that factor, so where practices raise land work the households grow a few per cent
over their target. Its result is the
quantity that enters the province's food stock, so the food account still closes (test
`FoodAccountClosesWithSettlementOn`: world net trade less transit 0 within 1e-6 of what was eaten). Buildings' food
jobs (fishing fleets) are counted as before.

**One curve of diminishing returns.** `LandCurve(x)`: a holding's output against a full one at x hands per holding is
x^α (α = 0.3, wages' `land_labour_elasticity`, from Clark's rents and wages after the Black Death), a falling rate, up
to a ceiling at x = 0.6^(1/(α−1)) ≈ 2.07 where more hands add nothing, and below x ≈ 0.27 each hand works no more land
(output a hand at most ×2.5). The ends are wages' own bounds (`land_factor_min`, `land_factor_max`). With settlement
on, wages' `LandFactorAt(x)` is `LandCurve(x)/x`, so rent, the division, the market value of land work and the food
all read the same curve, not two stacked: between the ends it is exactly wages' `clamp(x^(α−1), 0.6, 2.5)`; beyond the
ceiling the old floor let output grow 0.6 a hand without end, the curve does not. Doubling the hands on full land
raises output ×2^0.3 = 1.23 (test `HandsOnGivenLandRiseAtAFallingRateUpToACeiling`). Low confidence on the ceiling:
it sits where wages put the Malthusian floor; no series of output against hands on fixed land was found.

**Food a hand follows land a hand.** The households' food target replaces wages' flat `food_margin`: the subsistence
fill grows for the normal ration × (arable a head against a full holding's)^0.6, never less, at most ×2. A full
holding's arable a head is 1337's divided by wages' hands per holding in 1337 (`Full0`: 1 where the land was full,
less where it was to spare), so a province with land to spare in 1337 grows a margin from the first September as it
did under wages' margin (the first run without this left Earth's thinly settled provinces at the bare ration and
raised hunger there). The target is set each September for the year ahead; until the first, wages' margin holds.
Evidence (Broadberry, Campbell, Klein, Overton & van Leeuwen 2010, CAGE WP 21.2010, Tables 1, 16, 19) [calc]: England's arable a head rose
×1.52, ×1.57, ×1.62 against 1300 in the 1380s, 1420s, 1450s, and food a head (kilocalories from arable and animal
food) ×1.48, ×1.27, ×1.32: an elasticity of 0.58–0.70. Yields per acre fell meanwhile (wheat 7.99 bushels net in the
1300s, 6.52 in the 1450s, Table 2): fewer hands an acre, which the curve gives (an acre ×0.81 at half the hands,
×0.87 at England's 1450 arable a head); the first land given up was the worst, which the quality weighting gives (a
few per cent). So the margin over need widens
through more land a head worked by fewer hands, not through better average yields. Pastoral output rose from 47% to
70% of farm output (Table 9): pasture holdings at a fifth of the hands enter H; wool as a good and a Herds job are v2.

**Departures from the design, and why.**
- *No new land jobs (§2).* Slots still come from terrain land jobs; the land in use reaches wages through
  `LandKept`, as the brief asked, and the stocks are the area behind it. Herds, slots by land kind and `PopCapacity`
  by land are v2: they need the jobs model to take slots from land.
- *Tenancy by hands per arable holding against 1337*, from the peasants' numbers, not the filled share of slots: the
  subsistence fill moves hands off the fields as soon as land a head rises, so a fill-based x_A would untenant land
  the households still hold.
- *The grain-against-wool term of a\* is off* (`settlement_price_elasticity` 0): the harvest's price compares food in
  hand with the normal ration, so the larger ration households grow on land to spare reads as a glut, and grain
  against wool fell to a fifth of its start within ten years of a plague in the test world, counting land a head a
  second time. It returns when food is priced against what households want (production, PLAN §5.15).
- *The holders' price reckoning* is a running mean (weight 0.3 a year) against the first September's ratio, so place
  and season do not move a* on day 1.
- *Climate (§9)* is not built here: climate over time is its own system (`Climate.cs`); its cultivation limit would
  enter `TargetArable` and the ploughable land beside the husbandry hook.
- *Regions' arable and forest* from the Earth gazetteers are not read yet: both worlds start from the terrain shares
  (farmland, forest and marsh are the design's; the rest are stand-ins between them, low confidence).

- *Below wages' `land_kept_min` (0.2)* land kept stops falling while the stocks go on shrinking, so in a province
  emptied to under a fifth of its holdings the slots overstate the land in use (seen only in the 400-year run).
- *Wages' irrigation decay* still lowers land kept in irrigated provinces on top of the holdings given up there; the
  two are stacked until works (v2) move the decay into the stocks (`wages.irrigated_output_ratio` 0.32 off, 0.24 on).

**Seams for others.**
- *Armies* (devastation, foraging, chevauchée): `LeaveArable(p, share)` moves a share of the arable to grass (fields
  left unsown) and wages' land kept with it; it is ploughed back at the grass rate when hands return. Nothing calls
  it yet; campaigning's devastation still cuts the year's yield in `YieldFactor`.
- *Know-how (technique)*: `LandFood` reads know-how's factor on each land job (above). `SettlementHusbandry(p, b)`
  (1) multiplies the holders' target; the reclamation pay-off needs no technique term, since output a hand and the
  day wage both carry it.
- *Works (§6, v2)*: the constant `works` in `LandFood`, and the ploughable land (`Ploughable`) that drainage and
  irrigation would raise; wages' irrigation decay stays until then.
- *Hands from the age and sex structure (family)*: `LandFood`'s hands are the filled land jobs and tenancy reads the
  peasants' numbers; effective labour would replace both.
- *What the cultivator keeps (incentives)*: would enter the food target and the reclamation pay-off (the day wage
  against the land's share), not as a cut of output.
- *Towns and migration*: settlement reads the peasants where they are; wages' migration and the draw to towns move
  them; town catchments are v2. Markets carrying food read the province's food as before.

**Measured (December 2026).** Release CLI, `run --harvest --popaccount --foodaccount`: generated seeds 1–4 for 100
years, seed 5 for 400, Earth seed 1 for 100; settlement on, and off by `settlement_enabled` false in the data (same
code); plausibility over 4 seeds on and off (outputs in `out/tmp/settlement/`, not kept).
- *Population path: the same on and off; the pandemic sets it.* Generated world in 1437 ×0.24–0.30 of 1337 on,
  ×0.24–0.32 off (the pandemic's arrival year is a draw and differs between the two: seed 3 1346 on, 1377 off); Earth
  ×0.30 on, ×0.31 off; seed 5 after 400 years ×0.05 both. The great plague is 90–95% of the deaths counted, −11 to
  −19 per 1,000 a year in the first century against natural increase +2 to +6; `disease.pop_trough_ratio` 0.26 on,
  0.28 off, against 0.35–0.65. Settlement neither causes nor cures this.
- *Hunger deaths per 1,000 a year by century:* generated 0.46–0.61 on, 0.46–0.57 off (first century); Earth 1.26 on,
  1.24 off; seed 5 on 0.41, 0.54, 0.54, 1.00 and off 0.46, 0.47, 0.59, 0.89 by century. The first on-run, before the
  food target took 1337's land to spare into account, had Earth at 1.52.
- *Famine and food by how full the province is* (share of person-months in famine; rations eaten a head a year),
  seed 1: below 0.4 of 1337's people 0.26% and 1.92 on, 0.24% and 1.80 off; 0.4–0.6 0.44% and 1.88 on, 0.44% and
  1.75 off; 0.8–1.0 2.07% and 1.37 on, 1.79% and 1.37 off; 1.0–1.2 0.89% and 1.34 on, 0.75% and 1.34 off. Earth: below
  0.6, 0.68–1.54% on against 0.84–1.86% off; 0.8–1.0, 3.8% on against 3.4% off. Food a head follows land a head where
  land is to spare; near 1337's numbers the two are the same within noise.
- *Land in use against people* (generated, years after the pandemic took hold): +10, people ×0.54–0.58, arable
  ×0.91–0.95; +25, ×0.46–0.50 and ×0.75–0.80; +50, ×0.32–0.37 and ×0.53–0.60; +75, ×0.26–0.28 and ×0.41–0.45.
  Arable a head ×1.6–1.7 throughout, England's ×1.52–1.62 (Broadberry et al. Tables 1, 16). Earth: people ×0.30,
  arable ×0.75 in 1437 (Europe's regions ×0.22–0.44, the rest of the map ×0.88). Seed 5: arable ×0.07 by 1737 with
  people ×0.05; wood 70% of the land (from 29%).
- *Rows* (`55_settlement.json`, mean of 4 seeds): `settle.food_head_50y` 1.37, in range; `settle.arable_10y` 0.92
  (0.95–1.02), `settle.arable_60y` 0.51 (0.70–0.90) and `settle.wood_points` +8.8 (+2 to +8) out, because people at
  50–70 years are ×0.29–0.35 against England's 0.42: arable a head matches England's, the people do not (owner:
  disease). `settle.deserted_end` 65% (10–30%) out twice over: the people (as above), and the village rule, which
  turns every hectare given up into lost sites; at England's 1450 arable (×0.67) and people (×0.42) it gives about 40%
  deserted against England's ~20% (owner: this design, v2: villages that shrink without emptying).
- *Deserted sites by terrain are inverted* against the design (rich lowlands < 10%, uplands 40–70%): seed 1, farmland
  81% and plains 75%, hills 36%, mountains 27%. They follow where people died: farmland ×0.14 and plains ×0.18 of
  1337's people, hills ×0.45, mountains ×0.57 (Earth: Low Countries ×0.11, France ×0.13, Scandinavia ×0.49). The
  pandemic's transmission rises with settled density; nothing draws survivors from the uplands to vacant lowland
  holdings yet (migration toward land, §8, v2).
- *Without the pandemic* (`--cull 0.5`, the plague's arrival chance 0, seed 1): people grew +4.5 per 1,000 a year to
  ×0.68 of 1337 in 1437; arable fell to ×0.83 within 30 years (where migration and the cull left under half the
  hands) and stayed there; ploughing back began in the 1390s (50–125 kha a year in the world) as hands per holding
  rose; deserted sites 24%. Refill after a 50% loss (design 50–80 years) is not reached in the century: it needs
  natural increase of +9 to +14 per 1,000 (owner: family and population).
- *Holders' clearing* before the pandemic, while people grew: 0.6–0.95 Mha a year in the generated world, 0.9–2.2
  Mha on Earth; it stops within a few years of the pandemic.
- *Plausibility, on against off* (same code, 4 seeds): outside settlement's own rows, 150 in range on and 152 off; most
  changes are seed noise (war, sea, succession). Systematic: real wages lower and nearer their ranges on
  (`wages.real_wage_10y` 1.60 against 1.70, `wages.irrigated_real_wage_30y` 1.54 against 1.83, `chain.rent_ratio` 0.58
  against 0.46); lords' income lower on (`wages.lord_income_low` 0.33 against 0.40, `chain.lord_income_ratio` 0.41
  against 0.45); irrigated output lower (above); and a poor year's price rise smaller (`harvest.price_rise_poor_year`
  21.7% against 27.5%, range 50–100%), since households grow a larger margin on land to spare.
- *Cost:* the settlement step averages 0.3 ms a month (about 3.5 ms in September; 71 ms in a 20-year run of 32 s);
  the harvest and wages show no difference beyond timing noise.

**Open, for others.**
- *Area.* The land stocks take their area from `LandKha(p)` (`sim/Systems/Settlement.cs`): the province's pixels ×
  `km_per_pixel`² × 0.1 kha. On Earth's projected map pixels are not equal areas; this is the one line to change when
  the map's true-area accessor lands on main.
- *Harvest season.* `Harvest.cs:228` rolls the weather in `harvest_month` (August) everywhere, and `Harvest.cs:309–310`
  sample the weather noise at the province's pixel centre (`CenterX`, `CenterY`); both wait for the map's geography
  function of place and date and its true-position accessor (not cheap to fix bit-identically here). Settlement's own
  step runs in `settlement_month` (September) everywhere, which in the southern hemisphere and the monsoon lands is not
  the end of the harvest; it should follow the same function.

**For production (P1, `docs/design/production.md` §1, §14).** What would make the extension harder than it looks:
- *One x per province.* `LandFood` reads wages' land factor at the pooled hands per holding (`LandFilled /
  (LandSlots × LandKept)`) over arable and pasture together; per-class intensity u_c needs hands by class, which the
  job fill does not give (pasture holdings enter at a fifth of the hands only through `LandKept`).
- *Land kept is not only the stocks.* `LandKept` moves by the holdings' ratio but is clamped at wages'
  `land_kept_min` and still multiplied by wages' irrigation decay; P1's reproduction test must take its holdings
  from `LandKept`, not from the stocks, or it will differ in irrigated and emptied provinces.
- *Per-slot rations.* Each land job's `slot.Food` (Fields, Clearings, Terraces, Pastures ...) and its weather share
  set the level today; a class's level y_s has to be the filled-weighted mean of those to reproduce `LandFood`.
- *Technique is already a factor per land job* (`TechniqueJobFactor`); P1's T_c must equal it, or the test runs with
  know-how off.
- *α appears in two places:* the curve (wages' `land_labour_elasticity`) and the reclamation pay-off
  ((1−α)/α); both must read α_s together.
- *The food target* (`FoodTargetFor`) is relative to 1337 (`Full0`, `Arable0`, `People0`); P1 keeps it, but it stays
  in hands-against-1337 terms until hands become days.
- *Water classes.* The split would go in `SettlementState` (four arable arrays whose sum is `Arable`, appended, a
  format bump), seeded in `InitSettlement` from `Irrigated(p)` and the terrace and oasis land jobs; neglect (step 1)
  and the holders (step 3) take land from each class in proportion, reclamation (step 4) adds to rain-fed;
  `QualityArable` and `Ploughable` would be per class; `LandFood` loops classes; wages' irrigation decay becomes the
  irrigated-to-rain-fed move (works); the invariants check the four sum to the arable.

## Open questions

- Should the climate mean drift colder, or is the base offset enough? The offset is recommended.
- Stage 1 has no Americas. Should maize and potato come from an off-map Atlantic node after 1500, or wait for stage 2?
- Village sizes need gazetteer data.
- Should meadow be split from grazing?
- Is works upkeep paid from rent or in corvée?
- Markets need wood as a good of its own.
