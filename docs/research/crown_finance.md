# Crown finance, 1300–1450: what the numbers say

Research for P2 (crown finance). It covers ordinary costs, borrowing, default and debasement. Money is in game gold: 1 gold is about £35 of 1340 (PLAN.md).

Confidence:
- **V**: verified against a source read for this note.
- **U**: unverified. It is reported second-hand, or recalled and not checked.
- **E**: our estimate, made by combining the other figures.

## What a crown's money went to

Most medieval crown revenue was spent before any war began:
- **The household and wardrobe**: food, stables, the chamber, wages.
- **Fees and annuities**: pensions granted to nobles, retainers and servants, usually charged on particular revenues.
- **Administration**: the exchequer, chancery, justices, sheriffs and collectors. Much of it was paid in fees taken at source.
- **Garrisons**: castles and the marches. For England these were Calais, Berwick, Ireland and Gascony.

War was paid for by extraordinary grants (subsidies and aids) and by borrowing against them. Crowns at peace seldom built up treasure. When they did (Charles V of France, Henry VII), contemporaries remarked on it.

| Item | Value | Range | Source | Conf. |
|---|---|---|---|---|
| English ordinary charges, 1422–52 | £40–60k a year against about £65k gross ordinary revenue | 60–95% of revenue | Brayson, PhD thesis, York 2013 (etheses.whiterose.ac.uk/id/eprint/4989) | V |
| English budget, 1433 | net revenue about £35k; deficit above £21k a year | — | Cromwell's 1433 statement, summarised at kinghenryvi.com/1433 | V |
| Household and wardrobe, early 15th c. | about £18k, rising above £37k | 25–50% of ordinary revenue | Brayson (as above) | U |
| Annuities, Henry IV | about £24k plus £8k | 30–45% of ordinary revenue | Brayson (as above) | U |
| Calais garrison | about £12k a year | 15–20% of ordinary revenue | Brayson (as above) | U |
| Peacetime crown take as a share of output | about 1–2.5% | — | economy_lords_military.md | U |

## Borrowing

Lenders fell into three groups:
- **The realm's own towns and merchants.** They lent through corporations, staple merchants and assignments on customs.
- **Italian banking houses.** Their capital ran to hundreds of thousands of florins; they lent against customs and wool.
- **Forced loans**, from subjects, the clergy and the Jews.

The towns of Italy and the Low Countries funded themselves cheaply with long-term rentes. Princes paid far more, for short terms.

| Item | Value | Range | Source | Conf. |
|---|---|---|---|---|
| Venice Monte Vecchio | 5% | 4% from 1382 | Munro, "Rentes" (Handbook of Key Global Financial Markets, 2013) | V |
| Venetian prestiti, market price in the 1381 crisis | 18–24% of par | — | Munro RSA 2012 slides | U |
| Genoa public debt | 10% → 7% → 5.25% | — | Munro 2013 | V |
| Florence Monte Comune | 5% nominal | — | Munro 2013 | V |
| Flemish and Brabant heritable rentes | 10–12.5% → 6.25% | — | Munro 2013 | V |
| Life rentes (Low Countries) | 8–12.5% | — | Munro 2013 | V |
| Barcelona censals and violaris | 7.14% and 14.29% | — | Munro 2013 | V |
| Princes' short-term loans | 15–40% or more | up to 150% after the Ricciardi fell (1294) | secondary summaries | U |
| English crown debt, 1433 | £164k (≈2.5 years of revenue) | — | kinghenryvi.com/1433 | U |
| English crown debt, 1449 | £372k (≈6 years) | — | Brayson | V |
| Edward I's debts at death, 1307 | about £200k | — | Brayson (background) | V |
| English debt service | £3.4–25.6k a year | 5–40% of revenue | Brayson | V |
| Bardi and Peruzzi lending to Edward III | Villani: 900k and 600k florins (≈£135k and £90k) | Hunt: much less | Hunt, JEH 1990 | V |
| Pawning the Great Crown, 1339 | 25k florins | — | secondary | U |

## Default

Formal repudiation was rare. A crown more often suspended payment, reassigned revenues or paid in part. The lenders failed:
- Edward III stopped paying the Bardi and Peruzzi in 1339–40, and both houses failed in 1343–46 (Peruzzi 1343, Bardi 1346).
- The Riccardi of Lucca had failed in 1294 for the same reason, under Edward I.
- Philip IV expelled the Jews in 1306 (about 200k l.t. confiscated) and the Lombards, and suppressed the Templars.

Where a lender failed, its city and trade suffered for years. Over 1294–1350, a great crown defaulted on its main lenders about once every 50–100 years (E).

## Debasement

The mint charged the bullion merchant a fee for coining: brassage plus seigniorage, normally 4–7% (Munro, WP 456, V). A debasement mints more coins from the same silver, so the crown's share rises for a time, until prices adjust.

| Item | Value | Range | Source | Conf. |
|---|---|---|---|---|
| Seigniorage as a share of French royal revenue | ≤5% normally | 50–70% at the peaks of 1299, 1327 and 1349 | Rolnick, Velde and Weber (summarised) | U |
| Philip IV, gros tournois | fineness cut by about 25% (1295–1303) | — | secondary | V |
| Gros tournois, 1266–1361 | lost about 31% of its silver | — | secondary | U |
| Frequency in France | dozens of mutations, 1337–1360; restoration with the franc (1360) and again in the 1360s | — | secondary | U |
| Effects | Prices follow within months to a year. Customary rents stay fixed in money for decades, so their real value falls. Restoring a strong coin was deflationary and unpopular with debtors. | — | Munro WP 456 | V (qualitative) |

## Parameters used (data/common/defines/01_finance.json)

| Define | Value | Basis |
|---|---|---|
| court_share + patronage_share | 0.32 + 0.20 of the establishment | Household 25–50% and annuities 30–45% of ordinary revenue, scaled down because our administration and garrisons are separate (E) |
| administration_share | 0.12 of revenue | Exchequer and justice costs, mostly fees at source (E) |
| garrison_per_fort_level | 0.25 gold a month per level of built fortification, ×2 at war | Calais at about 15–20% of revenue for a whole fortified march (E) |
| establishment rise / fall | 24 / 120 months | Households and annuities grow fast in good times and are cut only by ordinances or resumptions (E) |
| towns: base 8%, depth 0.3 × a year of burgher output | | Rentes at 6–12.5% (V) |
| bankers: base 15%, depth 8 × a year of the bank town's commerce, 8 houses | | Princes' loans at 15–40% (U); Bardi and Peruzzi capital in the hundreds of thousands of florins (V) |
| forced loans: 25%, a small share of output | | Forced loans were costly to the subject, and the crown rarely paid them back on time (E) |
| debt premium 3 points per year of revenue; war +2; default +10 fading with an 8-year half-life | | Rates of 15–40% for princes in trouble (U); credit came back within a decade after 1340s defaults (E) |
| max_debt_years 3 | | England at 2.5–6 years by the 1430s–40s, and in crisis (V/U) |
| debase_step 20%, floor 25% | | Philip IV cut the gros by 25% (V); repeated mutations in 1337–60 (U) |
| seigniorage_capture 0.25 of the silver taken, on 3 months of output in circulation | | Peaks of 50–70% of French revenue in war years (U); 1–2 years of mint profit per step at our revenue shares (E) |
| price_adjust_months 9, rent_adjust_years 20 | | Munro (qualitative) |
| regiment_upkeep 1.0 gold a month per 1,000 men (was 0.2) | | Arrayed foot about 7 and indentured retinues about 31 gold a month per 1,000 (economy_lords_military.md). Still much too cheap; see below. |

## What the simulation gives (seed 1, 100 years)

| Measure | Before | After | History |
|---|---|---|---|
| Total treasury, year 50 / 100 | 1.03M / 2.54M gold (54 years of revenue, median) | 11.3k / 12.9k (0.26 / 0.29 years; median 0.23) | Treasure rarely above a year of revenue (E) |
| Total debt, year 50 / 100 | 0 | 14.5k / 14.0k (0.33 years of world revenue) | — |
| Debt of indebted crowns | — | median 0.8 years; 90th percentile 1.6; maximum about 4 | England 2.5–6 by the 1430s–40s |
| Ordinary charges (household, court, annuities, administration, garrisons) | about 0% | 64–68% of revenue (plus army 16–20% and interest 2–6%) | England 60–95% |
| Mean loan rate | — | 16–19% | Princes 15–40%; towns 5–12% |
| Defaults (162 crowns) | 0 | 33 by year 50, 100 by year 100 (crowns of 20+ provinces: about 0.4 per century) | About one every 50–100 years for great crowns (E) |
| Debasements and restorations | 0 | 120 and 61 by year 50; 320 and 217 by year 100 | France: frequent in war, restored in peace |

## On the merged code (plausibility harness, seeds 1–4, 100 years)

`plausibility --years 100 --seeds 1,2,3,4`, after merging campaigning, epidemics and harvests. The plague and famines cut revenue by about two thirds over the century. The table compares `docs/reviews/plausibility_after_wave1.md` (before finance) with the final tuning.

| Metric | Wave 1 | Finance | Target |
|---|---|---|---|
| econ.treasury_years | 18.3 | 0.35 | 0–1 |
| war.army_share_war / peace / peak | 2.8% / 3.3% / 5.3% | 0.42% / 0.03% / 1.9% | 0.1–0.3% / ≤0.1% / 0.5–1% |
| war.battle_deaths_per_1000 | 0.44 | 0.061 | 0.01–0.2 |
| war.at_war_share | 19% | 28% | 20–70% |
| econ.output_per_head | 1.08 | 1.04 | 0.8–1.2 |
| econ.buildings_per_province | 3.86 | 2.16 | — |
| finance.ordinary_cost_share | — | 67.6% | 60–95% |
| finance.debt_years (all crowns) / median of indebted crowns | — | 0.39 / 0.75 | 0.1–1.5 / 0.3–3 |
| finance.loan_rate | — | 14.6% | 6–35% |
| finance.defaults_per_century (per realm) | — | 0.80 | 0.1–2 |
| finance.debasements_per_century (per realm) | — | 1.3 | — |
| finance.war_spending_with_loans | — | 4.4% (low) | 5–6% |

What it took:
- `regiment_upkeep` set to 7, the arrayed-foot rate. A crown now pays off men it cannot afford, the last regiment included, once its credit is gone.
- The AI's war floor fades as its credit is used up.
- The establishment falls within about 3 years, to at most 1.25× revenue.
- Forced loans cost 15%.
- The AI's own debt limit is 1 year of revenue.
- The AI defaults and debases less often per month.
- Only the 8 great banking towns make new loans.

## Gaps and unverified points

- Rates for princes' short-term loans, and the 150% figure, are unverified.
- The 1433 debt figure is unverified.
- The size of the money stock (3 months of output) is our estimate. It sets the scale of seigniorage and of the cost of restoring the coin.
- Crown revenue in the game is about 3.5–4% of output, against 1–2.5% in the sources. The realm agent owns CrownShare.
- The army is still about 1.7% of population (research: 0.2–0.7%). Regiment upkeep is still 7–30 times below the pay rates in the sources. These belong to the military and campaigning agents.
