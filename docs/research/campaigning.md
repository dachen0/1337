# Campaigning: supply, attrition, seasons, devastation (c. 1300–1450)

Scope: the numbers behind `sim/Systems/Campaign.cs` and `data/common/defines/01_campaign.json`
(design: `docs/design/campaigning.md`). This was a brief web pass. Almost every figure is second-hand (Wikipedia
citing Sumption, Curry, Ayton and Rogers; Bret Devereaux's ACOUP logistics series citing Engels, Roth and others;
the H.G.W. Davie blog citing Clausewitz and Kankrin). I could not open the specialist works (Hewitt 1966, Prestwich
1967, Perjés 1970, Ayton 1994, Bois 1984, Denifle), so nothing is rated high.

Confidence:
- **med**: read on a secondary page.
- **snip**: from a search snippet only.
- **derived**: my arithmetic on sourced figures.
- **UNVERIFIED**: from memory, or a design assumption.

## Parameters

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| soldier's food | 1.25 | 1.0–1.4 | kg/man/day | ACOUP logistics I (Roth, Polybius, Army of Flanders); Engels 1978: 3 lb grain | med |
| 14th-c. combatant ration | bread 1.04 kg, meat 107 g, wine 0.4 l | – | per day | trade-routes blog (source not shown, perhaps Contamine) | snip |
| horse grain | 4.5 (grazing) / 9 (none) | 4.5–10 | kg/horse/day | ACOUP I; Engels (10 lb grain + 10 lb forage) | med |
| horses per man, English mounted armies | 2.5–3 | 1–4 by rank | horses/man | 1355: ~15,000 horses for 5–6,000 men; 1373: 30,000 for ~11,000 (Wikipedia) | med/derived |
| peasant grain eaten | ~200 | 150–250 | kg/person/yr | derived from Dyer, *Standards of Living* (1989): ~80% of 11,000 kcal per family of 5 from grain | snip/derived |
| food on hand after the harvest | ~270 | 270–350 | person-days per inhabitant | ACOUP logistics II | med |
| stocks by late autumn | ~50% | – | of post-harvest | ACOUP II | med |
| share a moving army can extract | 5–15% | – | of local food | ACOUP II | med |
| marketed share of grain (England c. 1300) | ~25% | 20–40% | of output | memory (Campbell-type estimates) | UNVERIFIED |
| Kankrin capacity | 18 inh./km² → 16,000 troops per 225 km² | 3–53 inh./km² | short stay | Davie blog after Kankrin and Clausewitz | med |
| campaign season | muster Jun–Jul, field Jul–Oct, grass from May, harvest Aug | – | months | general knowledge | UNVERIFIED |
| great raids timed after harvest | 1355 Oct–Dec; Reims Oct 1359 | – | dates | Wikipedia | med |
| winter siege without resupply | abandoned (Reims, ~6 weeks, "weather and bad quarters") | – | – | Wikipedia, Reims campaign | med |
| winter siege with resupply | Calais 1346–47 (by sea); Rouen 1418–19; Meaux 1421–22 | – | – | Wikipedia | med |
| Calais army in winter vs summer | ~5,000 vs 32,000 peak | – | men | Wikipedia, citing Sumption | med |
| Harfleur 1415, 35 days | 1,330 invalided + 36 dead (records) to ~5,000 lost (chronicles) of ~11,300 | 12–40% | of strength | Curry via Wikipedia; Sumption; Monstrelet | med |
| Meaux 1421–22, 7 months | 1 in 16 besiegers died | ~0.9 | %/month deaths | Wikipedia (uncited sentence) | low |
| Gaunt's 1373 chevauchée, ~4.5 months | ~1/3 of ~9,000 died of cold, disease, hunger; half the horses | ~7 | %/month | Wikipedia | med/derived |
| Black Prince 1355 | 975–1,100 km in 59 days, ~500 villages destroyed | 16.5–18.6 | km/day incl. halts | Wikipedia; Madden (snippet) | med |
| Crécy 1346 | St-Vaast 12 Jul → Crécy 26 Aug; swath 64 km wide | 10–15 | km/day (route length mine) | Wikipedia (Ayton, Rogers, Sumption) | med/UNVERIFIED |
| Gaunt 1373 speed | ~11 | – | km/day, ending in rain and mud | Wikipedia; derived | med/derived |
| army march speed (base) | 19 | 16–24 | km per calendar day | `economy_lords_military.md` (1355) | med |
| war-tax value of burned towns, 1355 | ~400,000 écus/yr | – | – | Wikipedia | med |
| tax remission after a raid | 7 | – | years (Avignonet 1355) | Wikipedia | med |
| recovery of burned villages | 5–10 years; decades where people were lost | – | – | design assumption; Bois: eastern Normandy fell ~70% 1347–1442 | UNVERIFIED |

## Game values and how they follow

**Map scale.** `NeighborDays = pixels / move_pixels_per_day (12) × terrain cost`, and an army covers about 19 km a
calendar day, so one map pixel is about 1.6 km (`campaign_km_per_pixel`, display only). A mean land province is
about 2,000 px² (≈5,100 km²) and neighbouring centres are about 50 px (≈80 km, 4–5 days) apart. At that scale the
generated world's population (mean 9,100 a province, ≈1.8/km²) is roughly a tenth of 14th-century western
densities. Supply is therefore computed **per head, not per km²**, so it stays right if the population is rescaled.

**Supply per head** (men fed per inhabitant per month, at a season factor of 1):
- **Foraging** in enemy land: 0.3 (`supply_forage_per_head`).
  - Derivation: after the harvest there are ~270 person-days of food per inhabitant. An army staying a month can
    take perhaps 15–30% of it, i.e. 40–80 person-days.
  - A soldier with his share of horses eats roughly 3 peasant rations, or 90 person-days a month. That gives
    0.45–0.9 men per inhabitant after the harvest, and 0.15–0.45 at the 5–15% a moving army extracts.
  - 0.3 × the season factor gives 0.13 in spring and 0.39 after the harvest. Staying on devastates the province,
    and devastation cuts this.
- **Buying** in own land: 0.06 (`supply_friendly_per_head`). A marketed surplus of ~25% (UNVERIFIED) of ~270
  person-days a year is ~6 person-days a month, divided by 90.
- **Convoys**: 0.02 from each neighbouring own province.
- **Purveyance** at war: half the realm's surplus for armies in their own land.

**Seasons.** Food runs from 0.45 (Mar–Apr) to 1.3 (Sep) at mid-latitudes, with a wider swing in the north. Winter,
mud and heat come from monthly tables scaled by latitude (map row; the generated world has an equator at mid-map,
so seasons reverse in the south) and terrain. Snow slows marches by up to 45%, mud by up to 30%, and frost speeds
marshes. Raiders move at 0.6×, about 11 km/day: the 1346, 1356 and 1373 chevauchées ran at 9–13 km/day against
~17 for 1355.

**Attrition** (per month, for an army that has enough food):
- **Camp disease**: 1.0% for 10,000 men, × size^0.25, × (1 + 0.5 heat), × up to 2.5 for a fouled camp, × 1.5 in a
  siege. Quartered at home it is ×0.2.
- **Winter exposure**: 6% at full winter severity in the field.
- **Desertion**: 0.5%, ×3 when unpaid (in debt) and up to ×3 at zero morale.
- **Hunger**: 15% per unit of load above capacity, capped at 3× (45%).
- **Who goes home**: 15% of disease losses, 30% of exposure, 60% of hunger and all deserters are stragglers. They
  rejoin manpower at 20% a month.
- **Calibration**:
  - Harfleur's outbreak, 12–40% in five weeks, is the worst case.
  - Meaux, about 1% a month in deaths over seven months, is the long-siege floor.
  - Gaunt's 1373 march, about 7% a month, is the average for a starving winter march.

**Devastation** (0..1):
- **Foraging**: rises 0.3 a month at full fresh capacity, ×0.5 where the forager holds the castle.
- **Requisition**: 0.15 a month per unit of excess in own land.
- **Raids**: 2.0 a month at full strength. Full strength is raiders equal to 10% of the people; 1355 burned about
  500 villages in two months.
- **Sieges**: 0.1 a month. **Battles**: 0.01 a day.
- **Recovery**: 3% a month plus 0.002 (half-life about two years).
- **Output loss**: 80% at full devastation (`DevastationOutputFactor`).

A raid to 0.8 leaves output ×0.36, ×0.57 after a year and ×0.72 after two, and is gone in about 5–6 years. The 1355
remission at Avignonet lasted seven years.

**Sieges.** The garrison's stores last (60 + 45 × fort level) days × the season factor when the siege began. After
that, starvation adds up to +100% siege progress, ramping over 60 days. This is a design assumption, checked only
against Rouen (starved out in about six months) and Calais (eleven months, the town resupplied at first).

## Open questions

- Purveyance quantities and horse fodder (Hewitt 1966).
- Garrison rations (Prestwich 1967).
- Horses per rank (Ayton 1994).
- Recovery curves (Bois 1984; the 1318 *Nova Taxatio* reductions in the north).
- Perjés 1970 on days of subsistence by population density.
