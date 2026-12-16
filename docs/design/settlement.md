# Land and settlement (PLAN.md §5.9)

Status: design (RD9). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/land_and_settlement.md`. Builds on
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

## Open questions

- Should the climate mean drift colder, or is the base offset enough? The offset is recommended.
- Stage 1 has no Americas. Should maize and potato come from an off-map Atlantic node after 1500, or wait for stage 2?
- Village sizes need gazetteer data.
- Should meadow be split from grazing?
- Is works upkeep paid from rent or in corvée?
- Markets need wood as a good of its own.
