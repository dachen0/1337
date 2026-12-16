# Harvests, grain prices and famine, c. 1270–1480: numbers for tuning

Research notes for `sim/Systems/Harvest.cs` (design: `docs/design/harvests.md`). "Read" means I read the figure in
the cited text. **[unverified]** marks a figure taken from memory or from a second-hand summary that I could not check.
**[calc]** marks my own arithmetic. England is the reference: its manorial accounts give the only long annual yield
series for the period.

## Parameters for the game

| parameter (defines key) | game value | plausible range | source | conf. |
|---|---|---|---|---|
| `harvest_variability` (CV of a province's yield, one standard deviation) | 0.20 × terrain (0.9–1.4) × cold (up to 1.4) | 0.18–0.23 | Campbell & Ó Gráda 2011, Table 4: CV of gross yields, England 1268–1480, wheat 0.205, barley 0.181, oats 0.185 (HP-filtered). Read | high |
| (mixed grains vary less than wheat alone) | food from several jobs and goods with `weather` < 1 | mixed ~18% less than wheat | same: unfiltered wheat SD 22.6 vs mixed cereals 17.8. Read | medium |
| `harvest_skew` (failures deeper than bumper years) | 0.15 | 0.1–0.3 | same: worst years at 40–55% of trend (1316, 1350); best years rarely above +40%. Read; skew value [calc] | medium |
| `harvest_min` / `harvest_max` | 0.1 / 1.6 | | worst net yields ~0.5 of trend for a whole country; a single province can do worse [calc] | low |
| a third or more below normal | 7.7–8.3% of province-years in the game | ~1 year in 10 | design target; Campbell & Ó Gráda: back-to-back 10% shortfalls in net W-B-O about 1 in 15 years; ≥20% back-to-back once in 3–4 decades; a 1315–17-scale disaster once in 200 years. Read | medium |
| `weather_persistence` (AR(1) of the weather) | 0.25 | 0.15–0.35 | Bekar 2019 (JEH 79(4)): a failed harvest raised the chance of another failure by 20–30%. Read (abstract) | medium |
| weather scales and weights (`weather_large_scale` 1500 px, `weather_regional_scale` 400 px, weights 0.7 / 0.55 / 0.35) | regional (≈950 km cells) CV 0.14; world CV 0.01 | | Campbell 2009 / 2010: bad years struck NW Europe together (1315–17, 1437–8) but rarely all of Europe. Map scale ≈1.6 km/px [calc from 12 px/day and ~19 km/day march] | low |
| `food_price_elasticity` (below the normal ration) | 0.4 | 0.3–0.8 | Gregory King / Davenant law (1/10 short → +3/10 price; 2/10 → +8/10; 3/10 → +16/10; 5/10 → +45/10) fits P ≈ (1−d)^−2.5, i.e. elasticity −0.4 [calc]. Campbell & Ó Gráda Table 2 (net yields 1268–1480): wheat −0.79 (OLS) / −0.64 (ECM), barley −0.45 / −0.37, oats −0.33 / −0.29; Davenant −0.40. Read | high |
| `food_surplus_elasticity` (above the normal ration) | 1.0 | 0.5–1.5 | surplus goes to ale, fodder and better bread, so prices fall less steeply than they rise; game choice, not measured. [unverified] | low |
| `food_price_max` | 5.0 | 3–5 | Campbell 2009: grain prices >50% above average in 20 of 600 years, >75% in 6, >100% in 3 (1316, 1317, 1439); 1316 +130%. Lorraine wheat +320% in 1316 (Wikipedia, Great Famine) [unverified]. Local prices can go higher than national averages | medium |
| `food_normal_ration`, `hunger_start`, `hunger_full` | 1.3 / 1.0 / 0.5 rations per head a year (1 ration = subsistence) | | a normal year leaves ~30% over bare subsistence for ale, fodder, seed loss and waste [calc]; Broadberry et al. 2015: kcal per head c. 1300 modest, Harris et al. ~1,670 kcal c. 1380 [unverified] | low |
| `famine_mortality` (extra deaths a year at full hunger, × class vulnerability × hunger²) | 0.15 | 0.1–0.25 | Campbell 2009: famine losses rarely exceeded 10% of the population unless disease joined in; Halesowen and some manors 10–15% in 1315–17 (Read). Ypres 1316 ~10% (Van Werveke via a secondary source) vs ~5.5% Bruges, which had sea-borne grain [unverified]. Southern England 10–15%, N. France ~10% (Wikipedia) [unverified] | medium |
| `famine_vulnerability` | peasants 1.0, burghers 1.2, clergy 0.4, nobles 0.15 | | townsfolk buy their bread and die first (Ypres vs countryside); lords and monasteries eat their own stores. Ordering only; values are a game choice | low |
| `famine_fertility` | −0.02 a year at full hunger | −0.01 to −0.04 | births fall in famine years (common finding; no medieval series read) [unverified] | low |
| `famine_satisfaction`, `food_price_satisfaction`, `famine_arrears` | −0.5, −0.1 per ×1 of price, 0.5 | | dearth and unrest; arrears of rents in bad years (e.g. Winchester estates) [unverified]; game choice | low |
| `food_store_base` / granary `food_storage` | 0.08 / +0.15 of a year's need | 0–0.25 | Campbell & Ó Gráda assume carry-over stocks negligible (after Persson): households hold little from one year to the next. Read | medium |
| `food_spoilage` / granary `food_spoilage` | 0.2 a year / −50% | 0.1–0.3 | storage losses and cost: McCloskey & Nash 1984 (via Ó Gráda 2005); the Sept→June seasonal rise in normal years ~10% (Finland, Ó Gráda 2005). Read | low |
| `food_trade_land_cost` (per day's march) | 0.025 of the price | 0.02–0.06 | Munro 1999: overland carriage could double bulk grain prices over 50–70 km [unverified; secondary summary]; Masschaele 1993 (EHR 46) argues road carriage was cheaper than that [unverified]; Slavin: malted barley 0.086 d by boat vs 0.19 d by cart per mile [unverified, via a review] | low |
| `food_trade_sea_base`, `_per_zone`, `_range` | 0.08 + 0.03 per sea zone, up to 2 zones | | sea carriage several times cheaper than land per mile (Slavin above); Bruges fared better than Ypres in 1316 because it could import by sea [unverified] | low |
| `food_trade_land_capacity` / `_sea_capacity` | 0.12 / 0.3 of the smaller end's yearly need | | game choice: limits how far trade can relieve a regional failure | low |
| `food_trade_border_cost` | 0.08 | 0.03–0.15 | tolls, customs, export licences; game choice | low |
| `grain_gold_per_ration` | 6 gold per 1,000 rations | | £0.2–0.3 a ration (~3/4 quarter of wheat at 5–6 s/qr, early 14th c.) [unverified]; set so a grain purchase costs about what the province's farm output is worth | low |

## Calibration (headless, `run --years 50 --harvest`, seeds 1–3, 1337–1387)

| measure | target | game |
|---|---|---|
| CV of a province's yield | 0.15–0.25 | 0.21 |
| CV of the mean yield of ~950 km cells | lower than local | 0.14 |
| CV of world yield | small | 0.01 |
| harvest a third or more below normal | about once a decade | once every 12–13 years per province |
| food price in a province with yield 2/3–0.8 | +50–100% | +38–40% (after trade and stores) |
| food price with yield below 2/3 | 2–3× | 2.1× |
| food price above ×2 | rare | 5% of province-years |
| famine (hunger ≥ 0.25) | | 2.2–2.4% of province-years |
| deaths in the worst famine year of a province | 5–10% (bad famine), 10–15% (worst towns) | 14% |
| famine deaths in all | | 0.75–1.1 M in 50 years (≈0.05% a year) |
| population, 50 years | roughly stable before plague | 32.1 M → 33.2–33.6 M (+0.1%/yr; 36.8 M without harvests) |
| after a 40% fall in population (`--cull 0.4`) | famines rarer | famine 0.7% of province-years (from 2.3%), mean price ×0.7 |
| output per head | £1.0–1.3 | £1.06 → £1.20 |
| crown income at start | ~2,700 g/month | 2,688 |

Price swings in a poor year are below the lower end of the target because trade and stores already spread a local
shortfall; the targets are national price series, which smooth less than a province does. A wider gap would need
dearer carriage or less trade capacity.

## Sources

- Campbell, B. M. S. and Ó Gráda, C. (2011), "Harvest shortfalls, grain prices, and famines in preindustrial England",
  *Journal of Economic History* 71(4): 859–886. Read in the 2010 working-paper version (Tables 2 and 4, text on
  back-to-back failures).
- Campbell, B. M. S. (2009), "Four famines and a pestilence: harvest, price, and wage variations in England,
  13th to 19th centuries", in *Agrarhistoria på många sätt* (Stockholm). Read.
- Bekar, C. (2019), "The persistence of harvest shocks in medieval England", *Journal of Economic History* 79(4).
  Abstract read.
- Ó Gráda, C. (2005), "Markets and famines in pre-industrial Europe", *Journal of Interdisciplinary History* 36(2). Read.
- Gregory King / Charles Davenant price law (1699), as tabulated in Campbell & Ó Gráda 2011.
- Jordan, W. C. (1996), *The Great Famine* — not read; Ypres and Bruges figures come via secondary summaries. [unverified]
- Munro (1999), Masschaele (1993), Slavin — transport costs, via secondary summaries only. [unverified]
