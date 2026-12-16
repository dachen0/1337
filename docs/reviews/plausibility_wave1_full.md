# Plausibility after wave 1, every merged system measured

Four AI-only games (seeds 1–4) of 100 years from 1337 on `agent/harness` merged with `realism` (geography layers,
the wave-1 code review fixes, the chronicle and ledger), measured by the extended harness: collectors for
epidemics, harvests, campaigning and the post-plague economy, war targets from
`docs/research/diplomacy_and_war.md`, population split around the pandemic. 163 targets: 50 ok, 25 low, 16 high,
18 not measured (down from 29), 54 information only. The generated report follows the reading; its JSON is
`plausibility_wave1_full.json` (for `--compare`). The comparison at the top of the report is with the run behind
`plausibility_after_wave1.md` (its hashes): the games differ because geography, the review fixes and the
chronicle merged since.

## What is furthest from history, in order

1. **Armies are ten times too large, in peace as in war.** Men under arms are 3.3% of the people in peace (at most
   0.1%: no standing armies before 1445), 2.8% at war (0.1–0.3%), a realm's peak 5.2% (0.5–1%); field armies 0.66%
   (0.1–0.4%); battle deaths 0.40 per 1,000 a year (at most 0.2). Cause: `regiment_upkeep` is 0.2 gold a month per
   1,000 men (`data/common/defines/00_defines.json`) against about 31 in the research (£1,100 a month at £35 a
   gold), so a crown's revenue would keep 443 men per 1,000 people in the field (`econ.men_affordable_per_1000`,
   target 2–5). `Ai.Recruit` sizes the army as income × `ai_military_share` (0.3, 0.55 at war) / upkeep, which is
   never the limit: manpower (`MaxManpower` / 1,000 × 1.2) and food (`FedRegiments`) are, and it disbands in peace
   only above fed × 1.25 + 1, so the armies stand all the time.
2. **Crowns hoard gold, and a few drown in debt.** Treasuries hold 16 years of revenue (at most 1), from 0.45 in
   1337 to about 40 by the 1410s (series). Cause: the same cheap upkeep, plus nothing else to spend on: building
   levels off at about 3.7 per province from the 1380s (barracks in 93% of land provinces, temples 92%,
   courthouses 98%), and `Ai.Recruit`'s spare-gold rule (share + min(0.4, (treasury − 300) / 3000)) is capped by
   manpower. At the other end, `debt_interest` is 1% a month, compounding, with no default: a rump crown whose
   interest outruns its income never recovers. In seed 3 one owes 1.69 million gold against 6 a year of revenue by
   1436 (`econ.worst_debt_years`, new), enough to turn that seed's total treasury negative and pull the series'
   last point down to 3.7. Crown finance (loans, defaults) is where both should close.
3. **Wars are short, even across sizes, and seasonless.** No war lasts five calendar years or more (Brecke: 21%);
   49% last 2–4 years (16–36%). Major powers are at war in 29% of years (50–90%) and enter 1.05 wars a decade
   (1.2–5); minors enter 1.2 (0.1–0.9). Half the wars (48.5%) are declared April–September (60–80%); 40% end
   without land changing hands (45–70%) and 4.5% with a party annexed (5–15%). Causes in `sim/Systems/Ai.cs`:
   `HandlePeace` takes land as soon as the war score reaches 20 (or 8 after 18 months) and makes a white peace at
   48 months when the score is within ±15, so nothing outlives four years; `ConsiderWar` rolls `ai_war_chance`
   0.02 × aggressiveness a month for every country whatever its size, never while already at war, not for 36
   months after a peace (`ai_war_cooldown_months`, on top of the five-year truce), only against a target 1.5×
   weaker (`ai_war_ratio`), and with no season term. Great realms are rarely attacked and cannot fight two wars;
   small ones fight each other. Truces are always five years (`truce_years`, the top of the research's range).
4. **The economy does not answer the plague.** 45–55 years after the pandemic took hold, output per head is ×1.05
   (England ×1.5) and total output ×0.45 (×0.7), though the population follows England exactly (×0.43); 15–25
   years after, the crown's share of output is ×0.97 (×1.8). Cause: `Jobs.SlotValue` values a farm slot at
   `Harvest.FoodValue` = yield × the province's food price, and with `food_surplus_elasticity` 1.0 the price falls
   in step with the food per head, so the extra food per worker from `food_land_abundance` adds no value; other
   slots pay a fixed `slot.Output`. There are no wages or rents to rise or fall (those rows stay not measured), and
   crown revenue is a fixed share of output (`econ.crown_share` 3.3–4.0% all century) with no new tax after the
   plague (England's wool customs of the 1350s). The harness values output at game prices, nearer nominal than
   Broadberry's real series; but only the food surplus could raise real output per head, and it is small.
5. **Local food prices are too calm.** A province with a poor harvest (yield 2/3–0.8) pays 20% more for food
   (50–100%), one below 2/3 ×1.82 (×2–3). A region (950 km cell) with a poor harvest pays 45% more, nearly in range.
   Cause: `Harvest`'s trade passes (`food_trade_passes` 6, carting at 2.5% of the price a day) and stores
   (`food_store_base` 0.08) spread a local shortfall before the price is set, as `docs/research/harvests.md` noted;
   the historical series are national, so the region rows are the fairer test.
6. **The population never recovers.** From ten years after the arrival it falls 6.8% a decade (−8% to +2%, in range
   but at the bottom) and is still falling in 1437 at 0.33 of 1340 (England 0.40 at the 1450 trough;
   `disease.pop_trough_ratio` low). Cause: `Economy.PopGrowthRate` gives `base_pop_growth` 0.003 a year × room
   (1 − pop / capacity), at most +0.2% a year in an emptied land, while recurrences take 7.1% of a country every
   11 years (about −0.65% a year), both in range. England's fall levelled off after 1400; nothing here lets it.
7. **Ruling houses.** Adults die 2.7× as often in a plague year at their seat as in other years (1.5–2), yet the
   first wave takes only 17.5% of them (20–30%). Cause: `Characters.cs` (death roll) multiplies the hazard by
   `character_mortality_factor` 1.75 × severity and adds a separate `character_death_chance` 0.10 × severity; on an
   adult base of 3.3% a year the extra chance alone triples the rate, and recurrences keep making plague years.
   Still from before: accessions under 15 are 40% (20–30%, high confidence) and lines fail within 25 years in 35%
   (20–30%, high) while houses die out in only 8.3% (15–30%).
8. **Campaigning.** Devastation lifts in 4.5 years (5–10) by construction: `devastation_recovery` 3% a month plus
   0.002 (`data/common/defines/01_campaign.json`), a half-life of two years. Winter losses in hostile land are
   1.9× summer's (at least 2): exposure reaches 6% a month only at full winter severity, while summer heat adds
   half again to camp disease. Attrition otherwise fits: 1.9% a month in hostile land in summer, sieges 21% at the
   90th percentile, six soldiers dead of disease, cold and hunger for each lost in battle.
9. **Crown revenue in peace** is 3.7% of output (1–2.5%), unchanged from the last report.

In range and worth knowing: the first wave kills 37.1% of the land's people, 21.7% of nobles and 42.7% of clergy
where it strikes, crosses the map in 3.3 years, lasts 6.3 months in a place and returns every 11 years taking 7%;
yields vary by 0.23 a province (0.15 a region), a third fail about once a decade, famine kills 6.5% in a bad
province-year and is half as frequent after the plague; a peace that moves land moves 2.2 provinces; 80% of
countries survive a century; the mean war lasts 2.0 calendar years (2–4.5).

## Harness notes

- `war.attrition_to_battle` fell from 22.9 to 12.8: the war collector counted men split off into a new army (an
  AI split in the `ai` section) as men lost. It now nets them out; nothing is lost in the `ai` section.
- Timings move with machine load (other agents were running): runs today gave 512–781 simulated days a second
  with four seeds in parallel (512 in this one, the busiest). The AI is 38% of tick time, the monthly economy 19%,
  campaigning 17%; 127 MB are allocated per simulated year; the epidemics' worst year costs 0.18 ms a day (target
  0.3); the collectors add 3.3% (target 5%).
- The chronicle and ledger merge changed the state hashes but no measure: `--compare` against the run just before
  it moved nothing outside performance.
- `econ.treasury_years` is total treasury over total revenue, so one runaway debtor can swing a seed (see 2);
  read it with `econ.worst_debt_years` and `econ.debt_share`.
- Still not measured (18 rows), each with what it needs: the realm (7: grip, lords' take, levies, revolts,
  defections, escheats, household revenue), armies by source (4), crown finance (2: war spending with loans,
  defaults; its collector is on the way), wages, rents and lords' incomes after the plague (3), the terms of each
  peace (peace payments) and truces that can be broken (truce breaches: no war can be declared under a truce).

---

# Plausibility report

AI-only games from 1337.1.1, 100 years each, seeds 1, 2, 3, 4; 3971 provinces, 162 countries; mods []; targets from base: plausibility/00_targets.json, base: plausibility/10_war.json, base: plausibility/20_disease.json, base: plausibility/21_harvests.json, base: plausibility/22_campaigning.json, base: plausibility/30_after_plague.json, base: plausibility/40_realm.json, base: plausibility/90_performance.json. Run time 78 s with 4 in parallel.
Verdicts compare the mean over seeds with the accepted range; deviations are relative to the nearest bound. Generated by `p1337 plausibility` (docs/plausibility.md).

State hashes: seed 1 `3BBDC6F6DE6382FE`, seed 2 `8FD57B599F17821A`, seed 3 `45A55FB5A65248E6`, seed 4 `58B5A191964B06A3`

**Summary:** 163 targets: 50 ok, 25 low, 16 high, 0 no data, 18 not measured, 54 information only.

| Group | Targets | ok | low | high | no data | not measured | info | Reading |
|---|---|---|---|---|---|---|---|---|
| Economy | 15 | 7 | 2 | 3 | 0 | 0 | 3 | 5 out of range; worst `econ.men_affordable_per_1000` 443 against 2.00 – 5.00: high (+8769%) |
| Population | 4 | 3 | 1 | 0 | 0 | 0 | 0 | 1 out of range; worst `pop.growth_per_decade` -10.5% against -10.0% – 0%: low (−5%) |
| Characters | 24 | 10 | 4 | 3 | 0 | 0 | 7 | 7 out of range; worst `char.house_extinct_25y` 8.3% against 15.0% – 30.0%: low (−45%) |
| War | 30 | 9 | 8 | 7 | 0 | 2 | 4 | 15 out of range; worst `war.army_share_peace` 3.3% against 0% – 0.10%: high (+3150%) |
| Disease | 19 | 10 | 2 | 2 | 0 | 0 | 5 | 4 out of range; worst `disease.plague_year_elite_multiplier` 2.69 against 1.50 – 2.00: high (+35%) |
| Harvests | 19 | 7 | 3 | 0 | 0 | 0 | 9 | 3 out of range; worst `harvest.price_rise_poor_year` 19.9% against 50.0% – 100.0%: low (−60%) |
| Campaigning | 20 | 3 | 2 | 1 | 0 | 0 | 14 | 3 out of range; worst `campaign.field_army_share` 0.66% against 0.10% – 0.40%: high (+65%) |
| Post-plague economy | 9 | 0 | 3 | 0 | 0 | 3 | 3 | 3 out of range; worst `chain.crown_share_ratio` 0.97 against 1.30 – 2.50: low (−25%) |
| Realm | 7 | 0 | 0 | 0 | 0 | 7 | 0 | nothing measured yet |
| Armies | 4 | 0 | 0 | 0 | 0 | 4 | 0 | nothing measured yet |
| Finance | 2 | 0 | 0 | 0 | 0 | 2 | 0 | nothing measured yet |
| Performance | 10 | 1 | 0 | 0 | 0 | 0 | 9 | all measured targets in range |

Out of range, high confidence: `char.accession_under15` 40.1% against 20.0% – 30.0%: high (+34%); `char.line_failed_25y` 34.5% against 20.0% – 30.0%: high (+15%); `econ.sector.industry` 22.4% against 23.8% – 33.8%: low (−6%)

Out of range, medium confidence: `econ.men_affordable_per_1000` 443 against 2.00 – 5.00: high (+8769%); `war.army_share_war` 2.8% against 0.10% – 0.30%: high (+831%); `war.army_share_peak` 5.2% against 0.50% – 1.0%: high (+424%); `war.length_share.5_9` 0% against 6.0% – 18.0%: low (−100%); `war.length_share.10plus` 0% against 4.0% – 15.0%: low (−100%); `campaign.field_army_share` 0.66% against 0.10% – 0.40%: high (+65%); `econ.crown_share_peace` 3.7% against 1.0% – 2.5%: high (+47%); `char.house_extinct_25y` 8.3% against 15.0% – 30.0%: low (−45%); `war.at_war_share_major` 29.1% against 50.0% – 90.0%: low (−42%); `war.length_share.2_4` 49.4% against 16.0% – 36.0%: high (+37%); `disease.plague_year_elite_multiplier` 2.69 against 1.50 – 2.00: high (+35%); `chain.output_per_head_ratio` 1.05 against 1.35 – 1.65: low (−22%); `war.start_apr_sep` 48.5% against 60.0% – 80.0%: low (−19%); `char.violent_share_adult_male` 21.7% against 25.0% – 46.0%: low (−13%); `war.wars_per_decade_major` 1.05 against 1.20 – 5.00: low (−12%); `disease.pandemic_elite_mortality` 17.5% against 20.0% – 30.0%: low (−12%); `war.length_share.0` 21.5% against 24.0% – 56.0%: low (−10%); `char.female_e0` 26.7 against 28.0 – 36.0: low (−5%); `pop.growth_per_decade` -10.5% against -10.0% – 0%: low (−5%); `war.length_share.1` 29.1% against 12.0% – 28.0%: high (+4%); `econ.urban_share` 6.9% against 7.0% – 15.0%: low (−2%); `char.accession_new_house` 15.0% against 15.0% – 35.0%: low (−0%)

Out of range, low confidence: `war.army_share_peace` 3.3% against 0% – 0.10%: high (+3150%); `econ.treasury_years` 16.3 against 0 – 1.00: high (+1534%); `war.battle_deaths_per_1000` 0.40 against 0.01 – 0.20: high (+99%); `harvest.price_rise_poor_year` 19.9% against 50.0% – 100.0%: low (−60%); `war.wars_per_decade_minor` 1.20 against 0.10 – 0.90: high (+33%); `chain.crown_share_ratio` 0.97 against 1.30 – 2.50: low (−25%); `chain.output_ratio` 0.45 against 0.55 – 0.85: low (−18%); `war.no_territory_change` 39.6% against 45.0% – 70.0%: low (−12%); `campaign.devastation_recovery_years` 4.50 against 5.00 – 10.0: low (−10%); `harvest.price_rise_poor_year_region` 45.3% against 50.0% – 100.0%: low (−9%); `war.absorbed_share` 4.5% against 5.0% – 15.0%: low (−9%); `harvest.price_famine` 1.82 against 2.00 – 3.00: low (−9%); `char.accession_female` 19.6% against ≤ 18.0%: high (+9%); `disease.pop_trough_ratio` 0.33 against 0.35 – 0.65: low (−6%); `disease.pandemic_within_30y` 100.0% against 50.0% – 95.0%: high (+5%); `campaign.winter_to_summer` 1.90 against ≥ 2.00: low (−5%)

## Compared with plausibility_after_wave1.json

Before: 100 years, seeds 1, 2, 3, 4. The state hashes differ for 4 of 4 common seeds: the simulation changed.

- Before: 85 targets: 25 ok, 9 low, 9 high, 0 no data, 29 not measured, 13 info.
- Now: 163 targets: 50 ok, 25 low, 16 high, 0 no data, 18 not measured, 54 info.
- 16 newly measured, 0 no longer measured, 4 better, 7 worse; 79 new targets (74 measured), 1 removed (`pop.growth_first_decade`).

| Metric | Change | Before | Now | Mean before | Mean now |
|---|---|---|---|---|---|
| `war.at_war_share` | changed (target changed) | low (−5%) | info | 19.0% | 20.9% |
| `war.wars_per_country_decade` | changed (target changed) | ok | info | 1.18 | 1.18 |
| `char.accession_new_house` | closer | low (−9%) | low (−0%) | 13.6% | 15.0% |
| `econ.sector.industry` | closer | low (−8%) | low (−6%) | 22.0% | 22.4% |
| `econ.treasury_years` | closer | high (+1729%) | high (+1534%) | 18.3 | 16.3 |
| `war.battle_deaths_per_1000` | closer | high (+119%) | high (+99%) | 0.44 | 0.40 |
| `char.accession_under15` | further | high (+30%) | high (+34%) | 39.1% | 40.1% |
| `char.female_e0` | further | low (−2%) | low (−5%) | 27.3 | 26.7 |
| `char.line_failed_25y` | further | high (+10%) | high (+15%) | 32.9% | 34.5% |
| `char.violent_share_adult_male` | further | low (−7%) | low (−13%) | 23.3% | 21.7% |
| `econ.urban_share` | further | low (−0%) | low (−2%) | 7.0% | 6.9% |
| `pop.growth_per_decade` | further | low (−2%) | low (−5%) | -10.2% | -10.5% |
| `campaign.attrition_summer_hostile` | newly measured | not measured | ok | – | 0.0192 |
| `campaign.devastation_recovery_years` | newly measured | not measured | low (−10%) | – | 4.50 |
| `campaign.siege_attrition` | newly measured | not measured | ok | – | 0.21 |
| `disease.ms_per_day` | newly measured | not measured | ok | – | 0.18 |
| `disease.pandemic_crossing_years` | newly measured | not measured | ok | – | 3.31 |
| `disease.pandemic_elite_mortality` | newly measured | not measured | low (−12%) | – | 17.5% |
| `disease.pandemic_mortality` | newly measured | not measured | ok | – | 37.1% |
| `disease.pandemic_within_30y` | newly measured | not measured | high (+5%) | – | 100.0% |
| `disease.plague_year_elite_multiplier` | newly measured | not measured | high (+35%) | – | 2.69 |
| `disease.recurrence_interval` | newly measured | not measured | ok | – | 11.1 |
| `disease.recurrence_mortality` | newly measured | not measured | ok | – | 7.1% |
| `harvest.bad_per_decade` | newly measured | not measured | ok | – | 0.95 |
| `harvest.famine_mortality` | newly measured | not measured | ok | – | 6.5% |
| `harvest.price_famine` | newly measured | not measured | low (−9%) | – | 1.82 |
| `harvest.price_rise_poor_year` | newly measured | not measured | low (−60%) | – | 19.9% |
| `harvest.yield_cv` | newly measured | not measured | ok | – | 0.23 |
| `char.accession_female` | now out of range | ok | high (+9%) | 18.0% | 19.6% |

Largest changes of the mean (over 5%): `perf.harness_overhead` 1.7% → 3.3%; `perf.ms_per_day` 1.30 → 1.95; `war.attrition_to_battle` 22.9 → 12.8; `perf.days_per_second` 772 → 512; `perf.gc_gen0_per_year` 5.23 → 4.36; `econ.debt_share` 3.3% → 3.7%; `war.provinces_changed_per_decade` 3.4% → 3.0%; `econ.treasury_years` 18.3 → 16.3; `char.sonless_share` 34.3% → 38.0%; `war.mean_war_years` 1.81 → 2.00; `char.accession_new_house` 13.6% → 15.0%; `war.at_war_share` 19.0% → 20.9%.

## Economy

| Metric | Unit | Target | Range | Conf. | Seed 1 | Seed 2 | Seed 3 | Seed 4 | Mean | Verdict | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Men a crown's revenue keeps in the field, at the game's upkeep per man, per 1,000 people (the research's war budget check) (`econ.men_affordable_per_1000`) | men per 1,000 people | 3.00 | 2.00 – 5.00 | medium | 436 | 445 | 448 | 444 | 443 | **high** (+8769%) | research: economy, modelling note 3: a peacetime year's revenue (£100,000, 1360s) pays 7–8 regiments of 1,000 at £1,100 a month; England about 2.5m people [calc] |
| Crowns' savings: total treasury against a year's crown revenue (`econ.treasury_years`) | years of revenue | 0.25 | 0 – 1.00 | low | 16.9 | 19.0 | 11.8 | 17.7 | 16.3 | **high** (+1534%) | research: economy §2: crowns lived from year to year and borrowed for war (Bardi and Peruzzi 1337–41; French war taxes temporary until 1356); range is a harness estimate |
| Crown revenue as a share of its realm's output, countries at peace (`econ.crown_share_peace`) | % | 2.0% | 1.0% – 2.5% | medium | 3.6% | 3.7% | 3.7% | 3.7% | 3.7% | **high** (+47%) | Ormrod 2011 App. 1 and 4, derived: 1–1.5% before 1337, 2–2.5% in the 1360s (research: economy §2) |
| Share of output from industry and crafts (range ±5 points) (`econ.sector.industry`) | % | 28.8% | 23.8% – 33.8% | high | 23.0% | 22.1% | 21.7% | 22.8% | 22.4% | **low** (−6%) | Broadberry et al. 2015 p. 344: England 1381 |
| Urban share of the population (burghers) (`econ.urban_share`) | % | 12.0% | 7.0% – 15.0% | medium | 6.8% | 6.9% | 7.0% | 6.9% | 6.9% | **low** (−2%) | Campbell 2008 T16: England 15% (9% in towns of 2,000+), Scotland and Ireland 7% |
| Output per head per year in pounds of 1340, before the plague (after 1348 about £1.6 nominal) (`econ.output_per_head`) | £/head/yr | 1.00 | 0.80 – 1.20 | high | 1.07 | 1.08 | 1.08 | 1.08 | 1.08 | ok | Broadberry et al. 2010 T16, T18: England 1300, GDP £4.7m for 4.73m people (research: economy §1) |
| Share of output from agriculture (range ±5 points around the research value) (`econ.sector.agriculture`) | % | 45.5% | 40.5% – 50.5% | high | 48.0% | 47.6% | 47.5% | 47.9% | 47.8% | ok | Broadberry et al. 2015 p. 344: England 1381 (research: economy §1) |
| Share of output from services, trade, the church and manors (range ±5 points) (`econ.sector.services`) | % | 25.7% | 20.7% – 30.7% | high | 29.0% | 30.3% | 30.8% | 29.2% | 29.8% | ok | Broadberry et al. 2015 p. 344: England 1381 |
| Output of jobs with no sector in settings.job_sectors (a harness check: add new jobs there) (`econ.sector.unclassified`) | % | 0% | ≤ 0.50% | low | 0% | 0% | 0% | 0% | 0% | ok | harness check |
| Share of workers outside farming (`econ.nonfarm_workers`) | % | 40.0% | 30.0% – 45.0% | medium | 35.6% | 35.9% | 36.1% | 35.7% | 35.8% | ok | Broadberry et al. 2015: 40% of the labour force outside agriculture in 1381; Campbell 2008 T17: 17% non-agrarian households in 1290 |
| Landowners' share of the population (nobles) (`econ.landowner_share`) | % | 2.0% | 1.0% – 3.0% | medium | 1.8% | 1.7% | 1.7% | 1.8% | 1.8% | ok | Campbell 2008 T17: lords, gentry and beneficed clergy 2% of households (England and Wales 1290) |
| Crown revenue as a share of its realm's output, countries at war (`econ.crown_share_war`) | % | 4.0% | 3.0% – 5.0% | medium | 3.6% | 3.6% | 3.6% | 3.5% | 3.6% | ok | Ormrod 2011, derived: about 4% in 1337–41, 5–6% with loans (research: economy §2) |
| Share of crowns in debt (negative treasury), samples (`econ.debt_share`) | % | – | – | low | 4.4% | 3.5% | 3.5% | 3.7% | 3.7% | info |  |
| People without work (`econ.unemployment`) | % | – | – | low | 0.49% | 0.50% | 0.48% | 0.50% | 0.49% | info |  |
| Buildings per land province at the end (`econ.buildings_per_province`) | per province | – | – | low | 3.64 | 3.81 | 3.87 | 3.67 | 3.75 | info |  |

Notes (first seed):

- `econ.men_affordable_per_1000`: all crowns' monthly revenue / upkeep of a man for a month (ArmyUpkeep / men), per 1,000 people
- `econ.treasury_years`: sum of treasuries / sum of yearly crown revenue, mean of samples
- `econ.crown_share_peace`: 11474 country-samples at peace
- `econ.urban_share`: classes: burghers
- `econ.output_per_head`: 101 samples, every 12 months
- `econ.landowner_share`: classes: nobles
- `econ.crown_share_war`: 3107 country-samples at war
- `econ.debt_share`: share of country-samples with a negative treasury
- `econ.buildings_per_province`: 162 at the start, 12779 at the end

## Population

| Metric | Unit | Target | Range | Conf. | Seed 1 | Seed 2 | Seed 3 | Seed 4 | Mean | Verdict | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Population growth per decade over the whole run, plague included (for runs of 30+ years from 1337) (`pop.growth_per_decade`) | % | -5.0% | -10.0% – 0% | medium | -10.6% | -10.5% | -10.1% | -10.6% | -10.5% | **low** (−5%) | Broadberry et al. 2010 T16: England 4.81m (1348) to 2.08m (1400) and 1.90m (1450), about −9% a decade over 1340–1440 |
| Population growth per decade before the great pandemic reached its first province (none for a seed where it came within five years): the land was full (`pop.growth_before_pandemic`) | % | 0.20% | -2.0% – 3.0% | medium | 0.12% | -0.092% | 0.35% | 0.56% | 0.24% | ok | Broadberry et al. 2010 T16: England 4.75m (1290) to 4.81m (1348); harvest design: roughly stable before the plague |
| Population growth in the ten years from the pandemic's arrival (first wave and the first return) (`pop.growth_during_pandemic`) | % | -45.0% | -60.0% – -30.0% | low | -41.0% | -40.4% | -41.0% | -41.0% | -40.9% | ok | Broadberry et al. 2010 T16: England 4.81m (1348) to 2.60m (1351), about −46% [calc]; first-wave toll 35–60% (disease.pandemic_mortality) |
| Population growth per decade from ten years after the pandemic's arrival to the end (recurrences keep it down) (`pop.growth_after_pandemic`) | % | -3.0% | -8.0% – 2.0% | medium | -6.7% | -7.1% | -6.8% | -6.8% | -6.8% | ok | Broadberry et al. 2010 T16: England 2.60m (1351), 2.50m (1377), 2.08m (1400), 1.90m (1450): about −3% a decade 1360–1440 [calc] |

Notes (first seed):

- `pop.growth_per_decade`: 32.1M in 1337, 10.5M in 1437
- `pop.growth_before_pandemic`: 32.1M in 1337, 32.1M on 1 January 1342; the pandemic reached its first province in 11 Feb 1342
- `pop.growth_during_pandemic`: 32.1M on 1 January 1342, 18.9M in 1352
- `pop.growth_after_pandemic`: 18.9M in 1352, 10.5M in 1437

## Characters

| Metric | Unit | Target | Range | Conf. | Seed 1 | Seed 2 | Seed 3 | Seed 4 | Mean | Verdict | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Houses dying out in the male line (all branches) within 25 years (`char.house_extinct_25y`) | % | 25.0% | 15.0% – 30.0% | medium | 8.5% | 9.1% | 8.0% | 7.4% | 8.3% | **low** (−45%) | van Steensel 2012: 34 of 125 Zeeland noble families of 1431 survived to 1535, about 27% lost per 25 years [calc] |
| Accessions of rulers under 15 (`char.accession_under15`) | % | 24.0% | 20.0% – 30.0% | high | 39.7% | 43.4% | 40.1% | 37.0% | 40.1% | **high** (+34%) | 87 reigns 1305–1495 [calc]: Scotland 4/8, England 4/10 |
| Houses whose head's direct male line fails within 25 years (`char.line_failed_25y`) | % | 25.0% | 20.0% – 30.0% | high | 36.0% | 35.9% | 35.4% | 30.6% | 34.5% | **high** (+15%) | McFarlane 1973: a quarter of baronial families died out in the direct male line every 25 years, 1300–1500 |
| Violent share of the deaths of men at 15+ (battle, violence, murder) (`char.violent_share_adult_male`) | % | 30.0% | 25.0% – 46.0% | medium | 21.5% | 21.6% | 21.9% | 21.6% | 21.7% | **low** (−13%) | Cummins 2014: about 30% of noble men died in battle before 1550; Hollingsworth 1957: 46% for English dukes |
| Accessions of a woman (the research's 18% counts accessions through or to a woman, so this should be lower) (`char.accession_female`) | % | – | ≤ 18.0% | low | 22.6% | 19.5% | 17.6% | 18.8% | 19.6% | **high** (+9%) | 87 reigns 1305–1495 [calc]: 18% through or to a woman |
| Life expectancy at birth, women (`char.female_e0`) | years | 32.9 | 28.0 – 36.0 | medium | 26.3 | 26.3 | 26.9 | 27.2 | 26.7 | **low** (−5%) | Hollingsworth 1957 |
| Accessions bringing a new ruling house (range ±40%, harness) (`char.accession_new_house`) | % | 25.0% | 15.0% – 35.0% | medium | 18.4% | 14.5% | 16.0% | 11.1% | 15.0% | **low** (−0%) | 87 reigns 1305–1495 [calc] |
| Life expectancy at birth, men of ruling houses (`char.male_e0`) | years | 24.0 | 20.0 – 30.0 | medium | 23.9 | 23.8 | 24.3 | 23.8 | 23.9 | ok | Hollingsworth 1957: British ducal men born 1330–1479 (research: demography §1) |
| Further life expectancy at 20, men (`char.male_e20`) | years | 25.4 | 21.5 – 28.0 | medium | 23.7 | 23.8 | 23.6 | 23.7 | 23.7 | ok | research model with typical violence 25.4; Hollingsworth 1957 ducal men 21.7 (high violence) |
| Further life expectancy at 20, women (`char.female_e20`) | years | 31.1 | 28.0 – 34.0 | medium | 27.9 | 28.2 | 28.4 | 29.1 | 28.4 | ok | Hollingsworth 1957; research model 30.7 |
| Children dying before their first birthday (`char.die_before_1`) | % | 21.0% | 18.0% – 30.0% | low | 20.8% | 20.3% | 19.6% | 20.8% | 20.4% | ok | Hollingsworth (deaths under 10 under-recorded; David, Johansson & Pozzi 2010) |
| Children dying before 5 (`char.die_before_5`) | % | 34.0% | 30.0% – 40.0% | low | 34.4% | 34.6% | 33.7% | 34.6% | 34.4% | ok | Hollingsworth 1957: l5 = 0.64 for men |
| Mothers dying in childbirth per birth (`char.maternal_deaths_per_birth`) | per birth | 0.013 | 0.008 – 0.022 | medium | 0.0125 | 0.0142 | 0.0126 | 0.0117 | 0.0128 | ok | Podd 2020: 6–10 in about 446 births; Florence 1424–30: 14.4 per 1,000 |
| Married men dying at 20+ without a son who reached 20 (`char.sonless_share`) | % | 36.0% | 28.0% – 45.0% | medium | 36.2% | 37.3% | 40.8% | 37.4% | 38.0% | ok | Russell 1948 via Fildes 2009: 28% of landholders left no son before 1348, 43% in 1350–1400; Zeeland 38% |
| Mean length of a reign (`char.mean_reign`) | years | 22.0 | 17.0 – 26.0 | high | 22.1 | 20.5 | 21.5 | 22.3 | 21.6 | ok | 87 reigns 1305–1495 [calc]; Kokkonen & Sundell 2014: 21.6 under primogeniture, 12.4 elective |
| Reigns ending in murder, battle, violent accident or deposition (here: annexation of the realm) (`char.reign_ends_violently`) | % | 23.0% | 15.0% – 30.0% | high | 21.6% | 22.8% | 24.7% | 22.8% | 23.0% | ok | 87 reigns 1305–1495 [calc]; Eisner 2011: 22% of 1,513 monarchs 600–1800 died violently |
| Rulers murdered per ruler-year (`char.regicide_rate`) | per ruler-year | 0.005 | 0.002 – 0.011 | medium | 0.00443 | 0.00525 | 0.00465 | 0.00434 | 0.00467 | ok | [calc] about 10 murders in 1,900 ruler-years 1305–1500; Eisner 2011 |
| Living characters at the end against the start (the record should stay bounded) (`char.living_growth`) | × | – | – | low | 1.06 | 1.09 | 1.07 | 1.22 | 1.11 | info |  |
| Deaths by cause: illness, accident and old age (the life table) (`char.death_cause.natural`) | % | – | – | low | 76.6% | 76.6% | 77.6% | 77.9% | 77.2% | info |  |
| Deaths by cause: an epidemic at the realm's seat (`char.death_cause.epidemic`) | % | – | – | low | 14.9% | 14.8% | 13.9% | 13.9% | 14.4% | info |  |
| Deaths by cause: battle (`char.death_cause.battle`) | % | – | – | low | 1.1% | 1.3% | 1.5% | 1.4% | 1.3% | info |  |
| Deaths by cause: feuds, tournaments, hunting, executions (`char.death_cause.violence`) | % | – | – | low | 5.5% | 5.1% | 5.2% | 5.0% | 5.2% | info |  |
| Deaths by cause: rulers murdered (`char.death_cause.murder`) | % | – | – | low | 0.69% | 0.84% | 0.69% | 0.70% | 0.73% | info |  |
| Deaths by cause: childbirth (`char.death_cause.childbirth`) | % | – | – | low | 1.1% | 1.3% | 1.2% | 1.1% | 1.2% | info |  |

Notes (first seed):

- `char.house_extinct_25y`: 40 of 468 in 4 window(s) of 25 years
- `char.accession_under15`: n=620
- `char.line_failed_25y`: 194 of 539 in 4 window(s) of 25 years
- `char.violent_share_adult_male`: n=3081 men dying at 15+
- `char.maternal_deaths_per_birth`: 105 in 8425 births
- `char.sonless_share`: married men dying at 20+ without a son who reached 20, n=1443
- `char.mean_reign`: ruler-years / reigns ended; 620 successions
- `char.reign_ends_violently`: battle, violence, murder or deposition (32 deposed when the realm was annexed); 645 reigns ended, 7 unknown
- `char.regicide_rate`: 64 murders in 14432 ruler-years
- `char.living_growth`: living at the end / at the start
- `char.death_cause.natural`: 7143 of 9320 deaths in the run
- `char.death_cause.epidemic`: 1386 of 9320 deaths in the run
- `char.death_cause.battle`: 105 of 9320 deaths in the run
- `char.death_cause.violence`: 517 of 9320 deaths in the run
- `char.death_cause.murder`: 64 of 9320 deaths in the run
- `char.death_cause.childbirth`: 105 of 9320 deaths in the run

## War

| Metric | Unit | Target | Range | Conf. | Seed 1 | Seed 2 | Seed 3 | Seed 4 | Mean | Verdict | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Men in arms as a share of population, countries at peace (no standing armies before 1445) (`war.army_share_peace`) | % | 0.050% | 0% – 0.10% | low | 3.2% | 3.3% | 3.3% | 3.2% | 3.3% | **high** (+3150%) | research: economy §3: France's 9,000 ordonnance men of 1445 were the first standing army (about 0.1% of the people) |
| Men in arms as a share of population, countries at war (`war.army_share_war`) | % | 0.20% | 0.10% – 0.30% | medium | 2.7% | 2.8% | 2.8% | 2.8% | 2.8% | **high** (+831%) | research: economy §3, field_army_normal_share_pop: expeditions of 4,000–10,000 men |
| A country's largest army as a share of its population (median over countries of their monthly peak) (`war.army_share_peak`) | % | 0.70% | 0.50% – 1.0% | medium | 5.2% | 5.3% | 5.0% | 5.5% | 5.2% | **high** (+424%) | research: economy §3: Calais 1347 32,000 of 4.8m; 1415 11,500 of 2.1m |
| Wars lasting 5–9 years (`war.length_share.5_9`) | % | 12.0% | 6.0% – 18.0% | medium | 0% | 0% | 0% | 0% | 0% | **low** (−100%) | Brecke 1400s, n = 206 [calc]; range ±0.06, harness |
| Wars lasting ten years or more (`war.length_share.10plus`) | % | 9.0% | 4.0% – 15.0% | medium | 0% | 0% | 0% | 0% | 0% | **low** (−100%) | Brecke 1400s, n = 206 [calc]; Wood & Baltzly split the Anglo-French war into 13 episodes of 1–16 years; range harness |
| Men killed or lost in battle per year per 1,000 people (`war.battle_deaths_per_1000`) | per 1,000 people per year | 0.05 | 0.01 – 0.20 | low | 0.39 | 0.41 | 0.40 | 0.39 | 0.40 | **high** (+99%) | harness estimate: the great battles of the Hundred Years' War killed a few thousand each, perhaps 50,000–100,000 French dead in a century among 10–15m people [unverified] |
| Share of calendar years a major power spends with any war (`war.at_war_share_major`) | % | 65.0% | 50.0% – 90.0% | medium | 27.9% | 26.9% | 31.6% | 30.1% | 29.1% | **low** (−42%) | Wood & Baltzly 1916; Brecke [calc] (research: diplomacy and war §1): England 0.84, France 0.67, Castile 0.61 |
| Wars lasting 2–4 years (end year − start year) (`war.length_share.2_4`) | % | 26.0% | 16.0% – 36.0% | medium | 49.6% | 45.7% | 51.2% | 50.8% | 49.4% | **high** (+37%) | Brecke 1400s, n = 206 [calc]; range ±0.10, harness |
| Wars a minor power enters per decade (`war.wars_per_decade_minor`) | per country per decade | 0.40 | 0.10 – 0.90 | low | 1.22 | 1.15 | 1.24 | 1.18 | 1.20 | **high** (+33%) | Brecke 1400s [calc] (research: diplomacy and war §1): Florence 1.1, Scotland 0.6, Portugal 0.3, Brittany 0.2 |
| Wars declared April–September (seasons turned round south of the map's equator) (`war.start_apr_sep`) | % | 69.0% | 60.0% – 80.0% | medium | 48.2% | 50.7% | 49.0% | 46.3% | 48.5% | **low** (−19%) | Brecke 1400–1599, n = 108 with a start month [calc]; 50% if spread evenly (research: diplomacy and war §1) |
| Wars a major power enters per decade (the largest tenth of the countries by population at the start) (`war.wars_per_decade_major`) | per country per decade | 2.00 | 1.20 – 5.00 | medium | 1.00 | 0.99 | 1.18 | 1.04 | 1.05 | **low** (−12%) | Brecke 1400s, 10 major powers [calc] (research: diplomacy and war §1): Ottomans 4.9, France 2.0, England 1.3, Castile 1.2 |
| Wars ending with no land changing hands between the two parties and neither absorbed (`war.no_territory_change`) | % | 60.0% | 45.0% – 70.0% | low | 40.3% | 34.6% | 42.1% | 41.6% | 39.6% | **low** (−12%) | research: diplomacy and war §2 and status_quo_share_all_conflicts (inference: most conflicts were one-season episodes); 30% for major wars |
| Wars ending in the calendar year they began (`war.length_share.0`) | % | 34.0% | 24.0% – 56.0% | medium | 21.1% | 26.3% | 19.3% | 19.4% | 21.5% | **low** (−10%) | Brecke 1400s, n = 206 [calc]; the 1300s file has 56% (research: diplomacy and war §1); range harness |
| Wars ending with a party annexed (`war.absorbed_share`) | % | 10.0% | 5.0% – 15.0% | low | 4.2% | 5.2% | 4.5% | 4.3% | 4.5% | **low** (−9%) | research: diplomacy and war §2, state_absorbed_per_major_war: about 10% of 38 major wars (Byzantium, Novgorod, Granada, Brittany) |
| Wars ending in the next calendar year (`war.length_share.1`) | % | 20.0% | 12.0% – 28.0% | medium | 29.2% | 28.0% | 29.5% | 29.8% | 29.1% | **high** (+4%) | Brecke 1400s, n = 206 [calc]; range ±0.08, harness |
| Share of calendar years a minor power spends with any war (`war.at_war_share_minor`) | % | 15.0% | 5.0% – 35.0% | low | 31.2% | 28.2% | 31.4% | 29.5% | 30.1% | ok | Brecke [calc] (research: diplomacy and war §1): Naples 0.41, Aragon 0.31, Scotland 0.09, Portugal 0.06 |
| Mean length of a war, end year − start year (wars begun ten or more years before the end; those still going count to the end) (`war.mean_war_years`) | years | 3.10 | 2.00 – 4.50 | medium | 2.02 | 1.85 | 2.06 | 2.06 | 2.00 | ok | Brecke 1400s, 206 interstate conflicts: mean 3.1, median 1 [calc] (research: diplomacy and war §1); range harness |
| Median length of a war, end year − start year (`war.median_war_years`) | years | 1.00 | 0 – 2.00 | medium | 1.00 | 1.00 | 2.00 | 2.00 | 1.50 | ok | Brecke 1400s [calc] (research: diplomacy and war §1) |
| Land provinces changing hands in a war that moves land (`war.provinces_per_transfer`) | provinces | 2.00 | 1.00 – 3.00 | low | 2.07 | 2.15 | 2.33 | 2.13 | 2.17 | ok | research: diplomacy and war §2, territory_transferred: usually 1–3 provinces (≈5–15% of the loser), up to a third (Brétigny) |
| Term of the truce sworn at a peace (`war.truce_years`) | years | 2.00 | 0.75 – 5.00 | medium | 5.00 | 5.00 | 5.00 | 5.00 | 5.00 | ok | research: diplomacy and war §3, truce_initial_term: Calais 9 months, Malestroit 3.7 years, Tours 2; long truces 10–28 years |
| Men lost to hunger, disease and desertion against men lost in battle (from the armies' strength in each tick section) (`war.attrition_to_battle`) | × | 3.00 | ≥ 1.00 | medium | 13.3 | 12.2 | 12.9 | 12.9 | 12.8 | ok | PLAN.md §5.5; research: economy §3 (Harfleur 1415: 1,330 invalided home, far more lost than in battle); campaigning design |
| Share of land provinces changing owner per decade (`war.provinces_changed_per_decade`) | % | 5.0% | 1.0% – 10.0% | low | 3.0% | 3.1% | 3.3% | 2.8% | 3.0% | ok | harness estimate (no research rate): borders of the period moved slowly; conquest of whole realms was rare |
| Share of countries still alive after a century (scaled from the run's length) (`war.countries_survival_century`) | % | 74.0% | 61.0% – 82.0% | low | 80.2% | 78.4% | 79.0% | 82.1% | 79.9% | ok | research: diplomacy and war §8, polity_death_rate 0.003 (0.002–0.005) per polity-year: about 45 of 130 game-sized polities lost independence 1337–1500 [calc] |
| Largest realm's share of all land provinces at the end (blobbing) (`war.largest_share`) | % | 6.0% | 2.0% – 12.0% | low | 2.9% | 2.8% | 2.6% | 3.2% | 2.9% | ok | harness estimate (no research rate): empires formed slowly (review brief H); depends on the map |
| Wars a country enters per decade, all countries (`war.wars_per_country_decade`) | per country per decade | – | – | low | 1.19 | 1.13 | 1.23 | 1.16 | 1.18 | info |  |
| Share of a country's months at war, all countries (`war.at_war_share`) | % | – | – | low | 21.4% | 19.3% | 22.2% | 20.7% | 20.9% | info |  |
| Mean length of the wars begun and ended in the run, in days / 365 (`war.mean_war_days`) | years | – | – | low | 2.04 | 1.93 | 2.10 | 2.11 | 2.04 | info |  |
| All men in arms as a share of population, mean over the run (`war.army_share_mean`) | % | – | – | low | 3.1% | 3.2% | 3.2% | 3.2% | 3.2% | info |  |
| Wars ending with a payment (ransom, indemnity, pension, tribute) (`war.peace_payment_share`) | % | 25.0% | 15.0% – 35.0% | low | · | · | · | · | – | not measured | research: diplomacy and war §2, peace_outcome: about 25% of 38 major wars [calc][unverified] |
| Truces broken before they expire, per truce-year (`war.truce_breach_rate`) | per truce-year | 0.08 | 0.05 – 0.15 | low | · | · | · | · | – | not measured | research: diplomacy and war §3: 7 breaches in about 77 truce-years of 10 famous truces [calc] |

Notes (first seed):

- `war.army_share_peace`: men in the armies of countries at peace / their population
- `war.army_share_war`: men in the armies of countries at war / their population
- `war.army_share_peak`: median over 162 countries of their highest monthly share (largest 32.5 %)
- `war.length_share.5_9`: of 800 wars begun by 1427
- `war.length_share.10plus`: of 800 wars begun by 1427
- `war.battle_deaths_per_1000`: 612198 men lost in battle, 8002 more in armies destroyed after battle
- `war.at_war_share_major`: calendar years with any war / years alive, majors (1700 country-years)
- `war.length_share.2_4`: of 800 wars begun by 1427
- `war.wars_per_decade_minor`: 1548 wars entered by the other 145 over 1273 country-decades
- `war.start_apr_sep`: 414 of 859 wars begun April–September (seasons turned round south of the equator)
- `war.wars_per_decade_major`: 170 wars entered by the 17 largest countries (by population at the start) over 170 country-decades
- `war.no_territory_change`: 339 of 842 ended wars with no land changing hands between the two and neither absorbed
- `war.length_share.0`: of 800 wars begun by 1427
- `war.absorbed_share`: 35 of 842 ended wars ended with a party annexed
- `war.length_share.1`: of 800 wars begun by 1427
- `war.at_war_share_minor`: calendar years with any war / years alive, minors (12749 country-years)
- `war.mean_war_years`: end year − start year of 800 wars begun by 1427 (those still going count to the end); median 1
- `war.median_war_years`: end year − start year
- `war.provinces_per_transfer`: mean land provinces changing hands in the 500 wars with a transfer
- `war.truce_years`: mean term of the truces of 807 peace treaties
- `war.attrition_to_battle`: 8116632 men lost outside battle, 612198 in battle
- `war.provinces_changed_per_decade`: 1037 changes of owner of 3515 land provinces
- `war.countries_survival_century`: 130 of 162 alive after 100 years, scaled to a century
- `war.largest_share`: 101 of 3515 land provinces at the end (87 at the start)
- `war.wars_per_country_decade`: 859 wars begun, two parties each, over 1443 country-decades
- `war.at_war_share`: country-months at war / country-months alive
- `war.mean_war_days`: mean length in years of the wars begun and ended in the run (days / 365)
- `war.army_share_mean`: all men in armies / population, mean of months
- `war.peace_payment_share`: needs a record of each peace's terms (land, gold) from the diplomacy system
- `war.truce_breach_rate`: needs truces that can be broken (in this build no war can be declared under a truce)

## Disease

| Metric | Unit | Target | Range | Conf. | Seed 1 | Seed 2 | Seed 3 | Seed 4 | Mean | Verdict | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Adult characters' death rate in a plague year at their seat against other years (`disease.plague_year_elite_multiplier`) | × | 1.75 | 1.50 – 2.00 | medium | 2.78 | 2.65 | 2.64 | 2.69 | 2.69 | **high** (+35%) | Cummins 2014: each plague year raised noble deaths to 1.5–2× normal |
| Share of adult characters of a realm dying within two years of the first wave striking its seat (`disease.pandemic_elite_mortality`) | % | 24.0% | 20.0% – 30.0% | medium | 18.2% | 17.6% | 16.8% | 17.6% | 17.5% | **low** (−12%) | Russell via Routt 2008: 23.6% of the king's tenants-in-chief |
| Lowest population (1 January) against 1340, the run's population before the pandemic (`disease.pop_trough_ratio`) | × | 0.50 | 0.35 – 0.65 | low | 0.32 | 0.33 | 0.34 | 0.32 | 0.33 | **low** (−6%) | Broadberry et al. 2010 T16: England 4.81m (1348) to 1.90m (1450), 0.40; Europe fell less than England [unverified] |
| Share of games in which the great pandemic takes hold within 30 years (across the seeds) (`disease.pandemic_within_30y`) | % | 75.0% | 50.0% – 95.0% | low | 100.0% | 100.0% | 100.0% | 100.0% | 100.0% | **high** (+5%) | disease design: arrives within 30 years in most games, not always (calibration: 19 of 24 seeds) |
| Share of the land's people dying in the first wave of the great pandemic (`disease.pandemic_mortality`) | % | 45.0% | 35.0% – 60.0% | medium | 37.1% | 37.3% | 36.7% | 37.2% | 37.1% | ok | research: demography §2: Benedictow 2004 (about 60%), Routt 2008 |
| First-wave toll of the nobles (pops) where it struck (`disease.first_wave_toll.nobles`) | % | 24.0% | 20.0% – 30.0% | medium | 21.7% | 21.7% | 21.7% | 21.6% | 21.7% | ok | Russell via Routt 2008: 23.6% of the king's tenants-in-chief |
| First-wave toll of the clergy (pops) where it struck (`disease.first_wave_toll.clergy`) | % | 42.0% | 35.0% – 50.0% | medium | 42.8% | 42.8% | 42.6% | 42.6% | 42.7% | ok | Routt 2008: 40–45% of the clergy in 1348–49 |
| Years for the great pandemic to reach 90% of the land's people (from 1%) (`disease.pandemic_crossing_years`) | years | 4.00 | 3.00 – 5.00 | low | 3.19 | 3.08 | 3.19 | 3.77 | 3.31 | ok | disease design (1347–51) |
| Length of a local first wave, start to last case (median of outbreaks killing 1%+) (`disease.wave_months`) | months | 6.00 | 4.00 – 12.0 | low | 6.34 | 6.21 | 6.34 | 6.21 | 6.27 | ok | research: epidemics: a given area 4–6 months, larger cities often a second season (Tuchman, second-hand) [unverified] |
| Years between a country's plague waves (median; waves killing 1,000+) (`disease.recurrence_interval`) | years | 10.0 | 5.00 – 15.0 | medium | 10.6 | 11.8 | 11.0 | 11.0 | 11.1 | ok | Routt 2008: England had 30 plague years in 1351–1485 |
| Share of a country dying in a plague wave after the first (waves killing 0.5%+) (`disease.recurrence_mortality`) | % | 10.0% | 5.0% – 15.0% | medium | 6.7% | 7.3% | 7.2% | 7.3% | 7.1% | ok | Routt 2008: 10–20% in 1361–62, 10–15% in 1369, 5–10% later |
| Share dying in a country's fourth and later waves (`disease.recurrence_mortality_late`) | % | 7.0% | 3.0% – 10.0% | low | 6.1% | 6.8% | 6.4% | 6.9% | 6.6% | ok | Routt 2008: 5% to rarely over 10% after 1369 |
| Years from the pandemic's arrival to the population's lowest point (`disease.pop_trough_years`) | years | 100 | ≥ 40.0 | low | 92.0 | 91.0 | 87.0 | 95.0 | 91.2 | ok | Broadberry et al. 2010: England's trough c. 1450, about a century after 1348; recovery from the 1470s |
| Time per day spent on epidemics in the worst full year (the tick's disease section) (`disease.ms_per_day`) | ms per day | – | ≤ 0.30 | low | 0.22 | 0.15 | 0.16 | 0.19 | 0.18 | ok | disease design (performance target) |
| Years from the start until the great pandemic takes hold on land (`disease.pandemic_arrival_years`) | years | – | – | low | 5.11 | 9.96 | 13.3 | 5.59 | 8.49 | info |  |
| Share dying in the first wave where it struck (`disease.first_wave_toll_struck`) | % | – | – | low | 37.7% | 37.7% | 37.5% | 37.5% | 37.6% | info |  |
| First-wave toll of the burghers where it struck (`disease.first_wave_toll.burghers`) | % | – | – | low | 42.0% | 42.1% | 41.9% | 41.9% | 42.0% | info |  |
| First-wave toll of the peasants where it struck (`disease.first_wave_toll.peasants`) | % | – | – | low | 37.5% | 37.5% | 37.3% | 37.3% | 37.4% | info |  |
| People in provinces the first wave spared or barely touched (under 5% dead) (`disease.first_wave_spared_share`) | % | – | – | low | 19.8% | 20.1% | 20.9% | 20.2% | 20.2% | info |  |

Notes (first seed):

- `disease.plague_year_elite_multiplier`: adults' deaths per month while their seat is in a plague year (365 days from an outbreak there) 9.2% a year (941 deaths in 122802 person-months) against 3.3% otherwise
- `disease.pandemic_elite_mortality`: 253 of 1389 adults in 146 realms whose seat the first wave struck died within two years (9.1 % in the first)
- `disease.pop_trough_ratio`: lowest population on 1 January, 1434 (10.4M), against 1340 (32.2M)
- `disease.pandemic_within_30y`: Great Plague took hold in 1342 (5.1 years in)
- `disease.pandemic_mortality`: 11.91M dead in the first outbreak of 3375 provinces, of 32.1M people at the arrival
- `disease.first_wave_toll.nobles`: deaths of the class / its people where the first wave struck
- `disease.first_wave_toll.clergy`: deaths of the class / its people where the first wave struck
- `disease.pandemic_crossing_years`: 1% to 90% of the land's people at the arrival reached
- `disease.wave_months`: median start to last case of 2567 first-wave outbreaks killing 1%+; start to peak median 2.7 months
- `disease.recurrence_interval`: median of 773 intervals between a country's waves killing 1,000+ (924 waves)
- `disease.recurrence_mortality`: mean toll of 1340 country waves after the first (killing 0.5%+); second waves 9.2 %, fourth and later 6.1 %
- `disease.recurrence_mortality_late`: mean toll of 1054 fourth and later country waves
- `disease.pop_trough_years`: trough in 1434, 92 years after the arrival
- `disease.ms_per_day`: worst year 1360; mean 0.033 ms/day over the run (seeds ran in parallel)
- `disease.pandemic_arrival_years`: 11 February 1342
- `disease.first_wave_toll_struck`: deaths / people where the first wave struck
- `disease.first_wave_toll.burghers`: deaths of the class / its people where the first wave struck
- `disease.first_wave_toll.peasants`: deaths of the class / its people where the first wave struck
- `disease.first_wave_spared_share`: people in provinces losing under 5% in the first wave (or not struck)

## Harvests

| Metric | Unit | Target | Range | Conf. | Seed 1 | Seed 2 | Seed 3 | Seed 4 | Mean | Verdict | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Rise of the food price in a province whose yield was 2/3–0.8 of normal (`harvest.price_rise_poor_year`) | % | 75.0% | 50.0% – 100.0% | low | 19.3% | 20.3% | 21.9% | 18.2% | 19.9% | **low** (−60%) | harvest design; King–Davenant law (1/10 short → +3/10, 2/10 → +8/10, 3/10 → +16/10); Campbell & Ó Gráda T2 elasticities −0.3 to −0.8 |
| Rise of the food price in a region (950 km cell) whose total yield was 2/3–0.8 of normal (`harvest.price_rise_poor_year_region`) | % | 75.0% | 50.0% – 100.0% | low | 45.4% | 46.3% | 48.2% | 41.1% | 45.3% | **low** (−9%) | as above: the historical price series are national averages, closer to a region than a province |
| Food price in a province whose yield was below 2/3 of normal (`harvest.price_famine`) | × normal | 2.50 | 2.00 – 3.00 | low | 1.80 | 1.85 | 1.81 | 1.81 | 1.82 | **low** (−9%) | harvest design; King–Davenant: 3/10 short → ×2.6; Campbell 2009: 1316 +130% nationally |
| Coefficient of variation of a province's yields year on year (`harvest.yield_cv`) |  | 0.20 | 0.15 – 0.25 | medium | 0.23 | 0.23 | 0.23 | 0.23 | 0.23 | ok | Campbell & Ó Gráda 2011 T4: CV of gross yields, England 1268–1480, wheat 0.205, barley 0.181, oats 0.185 |
| CV of a region's total harvest (cells of about 950 km, roughly England's size) (`harvest.yield_cv_region`) |  | 0.18 | 0.13 – 0.23 | low | 0.15 | 0.15 | 0.15 | 0.15 | 0.15 | ok | Campbell & Ó Gráda 2011: England's series are national (Winchester and other estates), about one region; regions fail together (1315–17, 1437–8) |
| CV of the world's total harvest (`harvest.yield_cv_world`) |  | – | ≤ 0.05 | low | 0.00714 | 0.0078 | 0.00763 | 0.008 | 0.00764 | ok | Campbell 2009 / 2010: bad years struck north-west Europe together but rarely all of Europe |
| Harvests a third or more below normal, per province per decade (`harvest.bad_per_decade`) | per decade | 1.00 | 0.50 – 2.00 | low | 0.97 | 0.95 | 0.96 | 0.92 | 0.95 | ok | harvest design; Campbell & Ó Gráda 2011: worst years at 40–55% of trend (1316, 1350) |
| Region-years with the food price more than 50% above normal (`harvest.dear_region_share`) | % | 3.3% | 1.0% – 8.0% | low | 6.2% | 6.3% | 6.8% | 5.3% | 6.1% | ok | Campbell 2009: English grain prices more than 50% above average in 20 of 600 years |
| Famine frequency after the pandemic against before (famines rarer with fewer mouths) (`harvest.famine_after_to_before`) | × | 0.30 | 0 – 0.60 | low | 0.48 | 0.45 | 0.56 | 0.46 | 0.49 | ok | harvest design: famines rarer after the plague; Campbell 2009: prices above ×2 only in 1316, 1317 and 1439 [calc: two famine years in 1300–47, one in 1350–1450] |
| Share of a province's people dying in a bad famine year (90th percentile of famine province-years) (`harvest.famine_mortality`) | % | 7.5% | 5.0% – 10.0% | low | 6.4% | 6.5% | 6.7% | 6.2% | 6.5% | ok | Campbell 2009: famine losses rarely above 10% unless disease joined in; Halesowen 10–15% in 1315–17 |
| Food price by the province's yield: below 2/3 (`harvest.price_by_yield.below_0.67`) | × normal | – | – | low | 1.80 | 1.85 | 1.81 | 1.81 | 1.82 | info |  |
| Food price by the province's yield: 2/3–0.8 (`harvest.price_by_yield.0.67_0.8`) | × normal | – | – | low | 1.19 | 1.20 | 1.22 | 1.18 | 1.20 | info |  |
| Food price by the province's yield: 0.8–0.9 (`harvest.price_by_yield.0.8_0.9`) | × normal | – | – | low | 1.03 | 1.04 | 1.05 | 1.03 | 1.04 | info |  |
| Food price by the province's yield: 0.9–1.1 (`harvest.price_by_yield.0.9_1.1`) | × normal | – | – | low | 0.91 | 0.92 | 0.92 | 0.91 | 0.92 | info |  |
| Food price by the province's yield: above 1.1 (`harvest.price_by_yield.above_1.1`) | × normal | – | – | low | 0.79 | 0.80 | 0.81 | 0.79 | 0.80 | info |  |
| Province-years starting the food year in famine (hunger at the famine threshold) (`harvest.famine_share`) | % | – | – | low | 1.6% | 1.7% | 1.6% | 1.5% | 1.6% | info |  |
| The same, before the great pandemic took hold (`harvest.famine_share_before`) | % | – | – | low | 3.1% | 3.2% | 2.5% | 2.9% | 2.9% | info |  |
| The same, from five years after the pandemic took hold (`harvest.famine_share_after`) | % | – | – | low | 1.5% | 1.4% | 1.4% | 1.3% | 1.4% | info |  |
| Deaths from hunger per year per 1,000 people (`harvest.famine_deaths_per_1000`) | per 1,000 people per year | – | – | low | 0.38 | 0.43 | 0.39 | 0.39 | 0.40 | info |  |

Notes (first seed):

- `harvest.price_rise_poor_year`: people-weighted food price where the province's yield was 2/3–0.8 of normal, against 1; by yield band: below_0.67 ×1.80, 0.67_0.8 ×1.19, 0.8_0.9 ×1.03, 0.9_1.1 ×0.91, above_1.1 ×0.79
- `harvest.price_rise_poor_year_region`: food price in a region (cell) whose total yield was 2/3–0.8 of normal; by band: below_0.67 ×2.15, 0.67_0.8 ×1.45, 0.8_0.9 ×1.13, 0.9_1.1 ×0.93, above_1.1 ×0.79
- `harvest.price_famine`: people-weighted food price where the yield was below 2/3 of normal
- `harvest.yield_cv`: mean over 3515 provinces of the coefficient of variation of the yield over 100 harvests
- `harvest.yield_cv_region`: mean over 44 cells of 600 px (about 950 km) of the CV of their total harvest against normal
- `harvest.yield_cv_world`: CV of the world's total harvest against normal
- `harvest.bad_per_decade`: 34041 of 351500 province-harvests a third or more below normal
- `harvest.dear_region_share`: 274 of 4400 region-years with the food price above ×1.5
- `harvest.famine_after_to_before`: 1.50 % of province-years after against 3.10 % before
- `harvest.famine_mortality`: 90th percentile of the deaths of 5650 famine province-years; mean 2.6 %, worst 14.1 %
- `harvest.price_by_yield.below_0.67`: food price (× normal) by the province's yield
- `harvest.price_by_yield.0.67_0.8`: food price (× normal) by the province's yield
- `harvest.price_by_yield.0.8_0.9`: food price (× normal) by the province's yield
- `harvest.price_by_yield.0.9_1.1`: food price (× normal) by the province's yield
- `harvest.price_by_yield.above_1.1`: food price (× normal) by the province's yield
- `harvest.famine_share`: province-years starting the food year in famine (hunger at the famine threshold)
- `harvest.famine_share_before`: 545 of 17575 province-years before the pandemic took hold
- `harvest.famine_share_after`: 4754 of 316350 province-years from five years after it took hold
- `harvest.famine_deaths_per_1000`: 0.60M dead of hunger in 100 years

## Campaigning

| Metric | Unit | Target | Range | Conf. | Seed 1 | Seed 2 | Seed 3 | Seed 4 | Mean | Verdict | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Men outside their own land as a share of the people, countries at war (`campaign.field_army_share`) | % | 0.20% | 0.10% – 0.40% | medium | 0.71% | 0.66% | 0.62% | 0.65% | 0.66% | **high** (+65%) | research: economy §3, field_army_normal_share_pop 0.002 (0.001–0.003): expeditions of 4,000–10,000 men; peak 0.007 (Calais 1347) |
| Years for a devastated province (0.5+) to recover its output (below 0.05) (`campaign.devastation_recovery_years`) | years | 7.50 | 5.00 – 10.0 | low | 4.50 | 4.48 | 4.50 | 4.51 | 4.50 | **low** (−10%) | research: campaigning: burned villages 5–10 years [unverified, design assumption]; tax remission after the 1355 raid 7 years (Avignonet) |
| Monthly losses in hostile land, winter against summer (`campaign.winter_to_summer`) | × | 3.00 | ≥ 2.00 | low | 2.43 | 2.30 | 1.39 | 1.45 | 1.90 | **low** (−5%) | research: campaigning: winter exposure 6% a month at full severity; Gaunt's 1373 winter march about 7% a month; Calais army 5,000 in winter against 32,000 at peak |
| Monthly losses of a 5,000–20,000-man army in hostile land in summer, without battle or hunger (`campaign.attrition_summer_hostile`) | per month | 0.02 | 0.01 – 0.03 | low | 0.0185 | 0.0182 | 0.0203 | 0.0198 | 0.0192 | ok | research: campaigning: camp disease 1% a month for 10,000 men, more in heat; Meaux about 1% a month in deaths |
| Monthly losses of a besieging army in a bad siege (90th percentile of monthly samples) (`campaign.siege_attrition`) | per month | 0.15 | 0.10 – 0.50 | low | 0.16 | 0.23 | 0.26 | 0.18 | 0.21 | ok | research: economy §3, siege_attrition; Harfleur 1415: 12–40% in five weeks |
| Soldiers dead of disease, exposure and hunger against men lost in battle (`campaign.attrition_dead_to_battle`) | × | 3.00 | ≥ 1.00 | medium | 6.08 | 5.60 | 5.94 | 5.90 | 5.88 | ok | PLAN.md §5.5; Harfleur 1415 and Gaunt 1373: far more lost to disease and hunger than in battle |
| The same in winter (`campaign.attrition_winter_hostile`) | per month | – | – | low | 0.0449 | 0.0419 | 0.0283 | 0.0287 | 0.036 | info |  |
| Monthly losses of armies above supply in hostile land, all causes (`campaign.attrition_hungry`) | per month | – | – | low | 0.21 | 0.22 | 0.22 | 0.23 | 0.22 | info |  |
| Monthly losses of armies at home in peace (`campaign.loss_rate.own_peace`) | per month | – | – | low | 0.00766 | 0.00711 | 0.00703 | 0.00717 | 0.00724 | info |  |
| Monthly losses of armies at home in war (`campaign.loss_rate.own_war`) | per month | – | – | low | 0.0232 | 0.0236 | 0.0241 | 0.0197 | 0.0227 | info |  |
| Monthly losses of armies abroad in peace (`campaign.loss_rate.abroad_peace`) | per month | – | – | low | 0.0371 | 0.16 | 0.0205 | 0.0293 | 0.0628 | info |  |
| Monthly losses of armies abroad in war (`campaign.loss_rate.abroad_war`) | per month | – | – | low | 0.084 | 0.0966 | 0.10 | 0.0922 | 0.0932 | info |  |
| Share of attrition losses who went home rather than died (`campaign.deserted_share`) | % | – | – | low | 51.3% | 51.1% | 51.5% | 51.1% | 51.3% | info |  |
| Attrition losses by cause: camp disease (`campaign.loss_cause.disease`) | % | – | – | low | 19.4% | 19.9% | 18.9% | 19.8% | 19.5% | info |  |
| Attrition losses by cause: winter exposure (`campaign.loss_cause.exposure`) | % | – | – | low | 7.4% | 7.2% | 7.1% | 7.3% | 7.3% | info |  |
| Attrition losses by cause: hunger (`campaign.loss_cause.hunger`) | % | – | – | low | 67.5% | 67.3% | 68.6% | 67.2% | 67.7% | info |  |
| Attrition losses by cause: desertion (`campaign.loss_cause.desertion`) | % | – | – | low | 5.6% | 5.6% | 5.4% | 5.6% | 5.5% | info |  |
| Mean devastation of land provinces (`campaign.devastation_mean`) |  | – | – | low | 0.0397 | 0.0349 | 0.0405 | 0.0344 | 0.0374 | info |  |
| Share of land provinces devastated (0.3 or more) (`campaign.devastated_share`) | % | – | – | low | 5.4% | 4.6% | 5.4% | 4.6% | 5.0% | info |  |
| Gold taken by raiders a year, all countries (`campaign.plunder_per_year`) | gold | – | – | low | 19.7 | 17.3 | 21.7 | 16.0 | 18.7 | info |  |

Notes (first seed):

- `campaign.field_army_share`: men outside their own land / people, countries at war (monthly); median country 0.00 %, 90th percentile 2.22 %
- `campaign.devastation_recovery_years`: from the last month at devastation 0.5+ to below 0.05 (output within 4%): 4781 recoveries, median 4.4 years; 316 province(s) not recovered at the end
- `campaign.winter_to_summer`: monthly losses in hostile land, winter against summer
- `campaign.attrition_summer_hostile`: armies of 5,000–20,000 men in hostile land, June–August, not besieging, losses other than hunger; 60k man-months
- `campaign.siege_attrition`: 90th percentile of 1133 monthly samples of besieging armies of 1,000+ men; men-weighted mean 5.8 %
- `campaign.attrition_dead_to_battle`: 3721k died of disease, exposure and hunger, 3913k went home, 612k lost in battle
- `campaign.attrition_winter_hostile`: the same in December–February; 51k man-months
- `campaign.attrition_hungry`: armies above supply in hostile land, all causes; 4816k man-months
- `campaign.loss_rate.own_peace`: monthly losses, men-weighted; hunger 0.4 %; 416k men on average
- `campaign.loss_rate.own_war`: monthly losses, men-weighted; hunger 2.0 %; 57k men on average
- `campaign.loss_rate.abroad_peace`: monthly losses, men-weighted; hunger 1.8 %; 0k men on average
- `campaign.loss_rate.abroad_war`: monthly losses, men-weighted; hunger 5.8 %; 20k men on average
- `campaign.deserted_share`: share of attrition losses who went home (stragglers) rather than died
- `campaign.loss_cause.disease`: share of attrition losses
- `campaign.loss_cause.exposure`: share of attrition losses
- `campaign.loss_cause.hunger`: share of attrition losses
- `campaign.loss_cause.desertion`: share of attrition losses
- `campaign.devastation_mean`: mean devastation of land provinces, monthly samples
- `campaign.devastated_share`: share of land provinces at devastation 0.3 or more, monthly samples
- `campaign.plunder_per_year`: gold taken by raiders a year, all countries

## Post-plague economy

| Metric | Unit | Target | Range | Conf. | Seed 1 | Seed 2 | Seed 3 | Seed 4 | Mean | Verdict | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Crown revenue as a share of output 15–25 years after the pandemic against before (`chain.crown_share_ratio`) | × | 1.80 | 1.30 – 2.50 | low | 1.00 | 0.95 | 0.95 | 0.99 | 0.97 | **low** (−25%) | research: economy §2 [calc]: peace before 1337 about 1–1.5% of GDP, peace in the 1360s 2–2.5% |
| Output per head 45–55 years after the pandemic took hold against before (England: 1348 to c. 1400) (`chain.output_per_head_ratio`) | × | 1.50 | 1.35 – 1.65 | medium | 1.06 | 1.05 | 1.04 | 1.07 | 1.05 | **low** (−22%) | Broadberry et al. 2010: real GDP per head +0.73% a year 1340s–1400s (×1.49); $803 (1348) to $1,303 (1400) in the draft, $777 to $1,090 in the 2015 book |
| Total output 45–55 years after the pandemic took hold against before (`chain.output_ratio`) | × | 0.70 | 0.55 – 0.85 | low | 0.45 | 0.46 | 0.45 | 0.45 | 0.45 | **low** (−18%) | Broadberry et al. 2010: people ×0.43 (4.81m to 2.08m) times output per head ×1.5 [calc]; nominal GDP £4.7m (1300) to £4.1m (1381) |
| Output per head 15–25 years after the pandemic took hold against before (`chain.output_per_head_ratio_1360s`) | × | – | – | low | 1.02 | 1.03 | 1.02 | 1.04 | 1.03 | info |  |
| Population 45–55 years after the pandemic took hold against before (`chain.pop_ratio`) | × | – | – | low | 0.42 | 0.44 | 0.43 | 0.43 | 0.43 | info | England 0.43 (Broadberry et al. 2010 T16: 4.81m in 1348, 2.08m in 1400); see disease.pop_trough_ratio |
| Crown revenue 15–25 years after the pandemic took hold against before (England: the 1360s) (`chain.crown_revenue_ratio`) | × | – | – | low | 0.57 | 0.55 | 0.54 | 0.58 | 0.56 | info | Ormrod 2011: customs £8,000–31,000 a year 1326–36, £40,000–113,000 1351–76, once the wool subsidy became near-permanent |
| Real wages of labourers 45–55 years after the pandemic against before (`chain.real_wage_ratio`) | × | 2.00 | 1.60 – 2.50 | high | · | · | · | · | – | not measured | research: wages §1: Clark 51 → 107, Munro 41.8 → 85.9 (1340s to 1400s) |
| Rent per acre 45–55 years after the pandemic against before (`chain.rent_ratio`) | × | 0.78 | 0.65 – 0.85 | high | · | · | · | · | – | not measured | research: wages §3: Clark, rent per acre −22% from 1300–49 to 1400–49; sticky for 10–25 years |
| Lords' income 45–55 years after the pandemic against before (`chain.lord_income_ratio`) | × | 0.70 | 0.55 – 0.80 | low | · | · | · | · | – | not measured | research: wages: landlords' income −20% by 1353, −20 to −45% by 1450 (EH.net, summarised) |

Notes (first seed):

- `chain.crown_share_ratio`: mean of 11 yearly samples 1357–1367 against 6 before 1342
- `chain.output_per_head_ratio`: mean of 11 yearly samples 1387–1397 against 6 before 1342
- `chain.output_ratio`: mean of 11 yearly samples 1387–1397 against 6 before 1342
- `chain.output_per_head_ratio_1360s`: mean of 11 yearly samples 1357–1367 against 6 before 1342
- `chain.pop_ratio`: mean of 11 yearly samples 1387–1397 against 6 before 1342
- `chain.crown_revenue_ratio`: mean of 11 yearly samples 1357–1367 against 6 before 1342
- `chain.real_wage_ratio`: needs wages (docs/design/wages.md): a wage per province or job; jobs pay a fixed output per worker in this build
- `chain.rent_ratio`: needs rents: a rent per acre or holding (lords and land tenure)
- `chain.lord_income_ratio`: needs lords (realm system): income per lord

## Realm

| Metric | Unit | Target | Range | Conf. | Seed 1 | Seed 2 | Seed 3 | Seed 4 | Mean | Verdict | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Yield of a province 10–15 days from the crown's seat against a core province (`realm.grip_distant`) | × core | 0.40 | 0.30 – 0.50 | medium | · | · | · | · | – | not measured | research: economy §5 and note 4: Ireland 2–3.5d a head against England 7d (1290–91) |
| Lords' and crown domain's rents and dues as a share of output (`realm.landowner_income_share`) | % | 16.0% | 12.0% – 20.0% | medium | · | · | · | · | – | not measured | Campbell 2008 T17 |
| Share of available lords answering the levy in a paid, popular war (`realm.levy_compliance`) | % | 70.0% | 60.0% – 80.0% | medium | · | · | · | · | – | not measured | Ayton 1998 (research: economy §4) |
| Major armed crises (revolts, civil wars, defections) per realm per century (`realm.armed_crises_per_century`) | per realm per century | 6.00 | 4.00 – 10.0 | low | · | · | · | · | – | not measured | research: economy §4 (my count): a major armed crisis every 10–25 years in England, France, Castile |
| Lords changing sides in war, per realm per century (`realm.defections_per_century`) | per realm per century | – | – | low | · | · | · | · | – | not measured | research: economy §4: Brittany, Burgundy at Arras 1435, the Gascon appeals of 1368–69 (no rate) |
| Lordships escheating to the crown when the house dies out (`realm.escheats_per_house_year`) | per house per year | 0.011 | 0.01 – 0.012 | medium | · | · | · | · | – | not measured | McFarlane 1973 via research: economy, noble_line_extinction |
| Crown's share of revenue in household (Ottoman-like) realms; the rest goes to grant holders (`realm.household_crown_revenue_share`) | % | 45.0% | 37.0% – 51.0% | high | · | · | · | · | – | not measured | Barkan 1527–28 via Tekgül 2016: crown lands 40–51%, dirlik 37–50% |

Notes (first seed):

- `realm.grip_distant`: needs the realm (agent/realm): grip per province and travel days from the seat
- `realm.landowner_income_share`: needs the realm: lords' take per province
- `realm.levy_compliance`: needs the realm and armies by source: contingents raised against levy potential
- `realm.armed_crises_per_century`: needs the realm: revolts and defections
- `realm.defections_per_century`: needs the realm: defections
- `realm.escheats_per_house_year`: needs the realm: escheats
- `realm.household_crown_revenue_share`: needs the realm: realm types and lords' take

## Armies

| Metric | Unit | Target | Range | Conf. | Seed 1 | Seed 2 | Seed 3 | Seed 4 | Mean | Verdict | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Days a lord's contingent serves unpaid (`armies.unpaid_service_days`) | days | 40.0 | 40.0 – 40.0 | high | · | · | · | · | – | not measured | research: economy §3, feudal_service_days |
| Days a paid expedition stays in the field (`armies.expedition_days`) | days | 90.0 | 40.0 – 120 | medium | · | · | · | · | – | not measured | research: economy §3, expedition_length_days (sieges up to 330) |
| Length of a hired company's contract (`armies.company_contract_days`) | days | 150 | 120 – 180 | high | · | · | · | · | – | not measured | Caferro 2017: Florence 4–6 months (research: economy §3) |
| The crown's household's share of an army's men-at-arms (`armies.household_share`) | % | 50.0% | 40.0% – 60.0% | high | · | · | · | · | – | not measured | Ayton 1998; Prestwich 1983 |

Notes (first seed):

- `armies.unpaid_service_days`: needs armies by source: contingents and their terms
- `armies.expedition_days`: needs armies by source: time in the field per contingent
- `armies.company_contract_days`: needs armies by source: hired companies
- `armies.household_share`: needs armies by source: men per source

## Finance

| Metric | Unit | Target | Range | Conf. | Seed 1 | Seed 2 | Seed 3 | Seed 4 | Mean | Verdict | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Crown spending in war, loans included, as a share of output (`finance.war_spending_with_loans`) | % | 5.5% | 5.0% – 6.0% | medium | · | · | · | · | – | not measured | research: economy §2: Bardi and Peruzzi loans pushed spending to 5–6% in 1337–41 |
| Crown defaults on loans per realm per century (`finance.defaults_per_century`) | per realm per century | – | – | low | · | · | · | · | – | not measured | research: economy §2: Edward III's default on the Bardi and Peruzzi (no rate) |

Notes (first seed):

- `finance.war_spending_with_loans`: needs crown finance (agent/finance): loans and spending
- `finance.defaults_per_century`: needs crown finance: defaults

## Performance

| Metric | Unit | Target | Range | Conf. | Seed 1 | Seed 2 | Seed 3 | Seed 4 | Mean | Verdict | Source |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Time spent in the harness's collectors against time simulating (`perf.harness_overhead`) | % | – | ≤ 5.0% | low | 3.3% | 3.3% | 3.1% | 3.5% | 3.3% | ok | harness requirement (docs/plausibility.md) |
| Simulated days per second (without the harness) (`perf.days_per_second`) | days/s | – | – | low | 499 | 536 | 503 | 511 | 512 | info |  |
| Wall-clock time per simulated day (by section under Other measurements) (`perf.ms_per_day`) | ms | – | – | low | 2.01 | 1.86 | 1.99 | 1.96 | 1.95 | info |  |
| Time per day in the three most expensive tick sections (named in the note; all sections in the table below) (`perf.ms_per_day_top3`) | ms | – | – | low | 1.49 | 1.36 | 1.46 | 1.45 | 1.44 | info |  |
| Scheduled events dispatched per day (`perf.events_per_day`) | per day | – | – | low | 7.17 | 6.87 | 7.41 | 6.90 | 7.09 | info |  |
| Pending events in the queue (monthly mean) (`perf.event_queue_mean`) | events | – | – | low | 2384 | 2285 | 2469 | 2292 | 2357 | info |  |
| Pending events in the queue (largest monthly sample) (`perf.event_queue_max`) | events | – | – | low | 2538 | 2524 | 2750 | 2655 | 2617 | info |  |
| Memory allocated per simulated year (`perf.alloc_mb_per_year`) | MB | – | – | low | 129 | 125 | 127 | 128 | 127 | info |  |
| Gen-0 garbage collections per simulated year (process-wide) (`perf.gc_gen0_per_year`) | per year | – | – | low | 4.42 | 4.24 | 4.40 | 4.37 | 4.36 | info |  |
| Gen-2 garbage collections per simulated year (process-wide) (`perf.gc_gen2_per_year`) | per year | – | – | low | 0.15 | 0.12 | 0.14 | 0.13 | 0.14 | info |  |

Notes (first seed):

- `perf.harness_overhead`: 2.39 s in collectors against 73.2 s simulating
- `perf.days_per_second`: simulation only, without the harness (seeds ran in parallel)
- `perf.ms_per_day`: wall clock (seeds ran in parallel)
- `perf.ms_per_day_top3`: ai 0.773 ms (38 %), monthly_economy 0.376 ms (19 %), campaign 0.338 ms (17 %) of the profiled time
- `perf.event_queue_mean`: pending events, monthly samples
- `perf.alloc_mb_per_year`: allocated on the simulation's thread, without the harness's own 81 MB
- `perf.gc_gen0_per_year`: process-wide: includes the other seeds running in parallel
- `perf.gc_gen2_per_year`: process-wide: includes the other seeds running in parallel

Time per simulated day by tick section (mean of seeds; the three most expensive profiled sections in bold):

| Section | ms per day | Share |
|---|---|---|
| **ai** | 0.74 | 37.6% |
| **monthly_economy** | 0.38 | 19.1% |
| **campaign** | 0.32 | 16.3% |
| monthly_population | 0.20 | 10.3% |
| army_recovery | 0.047 | 2.4% |
| events | 0.0442 | 2.2% |
| sieges | 0.0392 | 2.0% |
| battles | 0.0351 | 1.8% |
| disease | 0.0321 | 1.6% |
| harvest | 0.0297 | 1.5% |
| yearly_population | 0.0281 | 1.4% |
| characters | 0.0259 | 1.3% |
| construction | 0.0155 | 0.8% |
| chronicle | 0.0113 | 0.6% |
| chronicle.ledger | 0.01 | 0.5% |
| prune_characters | 0.00711 | 0.4% |
| movement | 0.00382 | 0.2% |
| stray_control | 0.00129 | 0.1% |
| chronicle.waste | 0.000579 | 0.0% |
| chronicle.thin | 0.000523 | 0.0% |
| reinforce | 0.000419 | 0.0% |
| chronicle.observe | 4.89E-05 | 0.0% |
| unprofiled | 0 | 0.0% |

## Other measurements (no target)

| Metric | Seed 1 | Seed 2 | Seed 3 | Seed 4 | Mean | Note |
|---|---|---|---|---|---|---|
| `char.kept` | 5549 | 5120 | 5544 | 5476 | 5422 | characters in the state, living and dead |
| `char.living` | 2412 | 2272 | 2483 | 2570 | 2434 | 2286 at the start |
| `econ.buildings.barracks` | 92.7% | 93.7% | 93.6% | 93.2% | 93.3% | share of land provinces with one at the end |
| `econ.buildings.courthouse` | 98.1% | 98.2% | 98.1% | 98.4% | 98.2% | share of land provinces with one at the end |
| `econ.buildings.fortress` | 32.7% | 33.9% | 33.5% | 32.6% | 33.2% | share of land provinces with one at the end |
| `econ.buildings.granary` | 6.4% | 7.1% | 6.9% | 6.7% | 6.8% | share of land provinces with one at the end |
| `econ.buildings.harbor` | 21.4% | 21.3% | 21.4% | 21.3% | 21.3% | share of land provinces with one at the end |
| `econ.buildings.marketplace` | 21.5% | 35.2% | 41.4% | 22.9% | 30.3% | share of land provinces with one at the end |
| `econ.buildings.temple` | 90.9% | 92.1% | 92.3% | 91.5% | 91.7% | share of land provinces with one at the end |
| `econ.worst_debt_years` | 3819 | 679 | 282,192 | 1832 | 72,131 | Thioblend in 1436: -30631 gold against 8 a year of revenue |
| `perf.gc_gen1_per_year` | 4.30 | 4.15 | 4.29 | 4.26 | 4.25 | process-wide: includes the other seeds running in parallel |
| `perf.harness_overhead.CampaignCollector` | 0.68% | 0.69% | 0.66% | 0.80% | 0.71% | this collector's share of the overhead |
| `perf.harness_overhead.CharacterCollector` | 0.035% | 0.042% | 0.041% | 0.038% | 0.039% | this collector's share of the overhead |
| `perf.harness_overhead.DiseaseCollector` | 0.57% | 0.46% | 0.54% | 0.58% | 0.54% | this collector's share of the overhead |
| `perf.harness_overhead.EconomyCollector` | 0.72% | 0.73% | 0.60% | 0.85% | 0.72% | this collector's share of the overhead |
| `perf.harness_overhead.HarvestCollector` | 0.035% | 0.040% | 0.026% | 0.037% | 0.034% | this collector's share of the overhead |
| `perf.harness_overhead.PerformanceCollector` | 0.071% | 0.073% | 0.065% | 0.071% | 0.070% | this collector's share of the overhead |
| `perf.harness_overhead.PopulationCollector` | 0.035% | 0.036% | 0.034% | 0.035% | 0.035% | this collector's share of the overhead |
| `perf.harness_overhead.PostPlagueCollector` | 0.000% | 0.000% | 0.000% | 0.002% | 0.001% | this collector's share of the overhead |
| `perf.harness_overhead.WarCollector` | 1.0% | 1.0% | 1.0% | 1.00% | 1.0% | this collector's share of the overhead |
| `perf.ms_per_day.ai` | 0.77 | 0.69 | 0.75 | 0.76 | 0.74 | 36500 calls, longest 54.46 ms |
| `perf.ms_per_day.army_recovery` | 0.0462 | 0.0484 | 0.0485 | 0.0451 | 0.047 | 36500 calls, longest 41.30 ms |
| `perf.ms_per_day.battles` | 0.0345 | 0.0352 | 0.0364 | 0.0341 | 0.0351 | 36500 calls, longest 36.96 ms |
| `perf.ms_per_day.campaign` | 0.34 | 0.29 | 0.33 | 0.33 | 0.32 | 36500 calls, longest 46.39 ms |
| `perf.ms_per_day.characters` | 0.0244 | 0.0258 | 0.0262 | 0.0271 | 0.0259 | 1200 calls, longest 29.89 ms |
| `perf.ms_per_day.chronicle` | 0.0113 | 0.0106 | 0.0117 | 0.0114 | 0.0113 | 100 calls, longest 43.15 ms |
| `perf.ms_per_day.chronicle.ledger` | 0.0101 | 0.00958 | 0.01 | 0.0104 | 0.01 | 100 calls, longest 42.74 ms |
| `perf.ms_per_day.chronicle.observe` | 4.9E-05 | 4.81E-05 | 4.98E-05 | 4.87E-05 | 4.89E-05 | 100 calls, longest 0.05 ms |
| `perf.ms_per_day.chronicle.thin` | 0.000521 | 0.000501 | 0.00054 | 0.000529 | 0.000523 | 100 calls, longest 0.80 ms |
| `perf.ms_per_day.chronicle.waste` | 0.000549 | 0.000391 | 0.00103 | 0.000352 | 0.000579 | 100 calls, longest 7.67 ms |
| `perf.ms_per_day.construction` | 0.0166 | 0.0143 | 0.0153 | 0.0158 | 0.0155 | 36500 calls, longest 3.04 ms |
| `perf.ms_per_day.disease` | 0.0333 | 0.0299 | 0.0336 | 0.0317 | 0.0321 | 36500 calls, longest 34.22 ms |
| `perf.ms_per_day.events` | 0.0461 | 0.0419 | 0.0455 | 0.0433 | 0.0442 | 36500 calls, longest 30.77 ms |
| `perf.ms_per_day.harvest` | 0.0327 | 0.0308 | 0.0274 | 0.0277 | 0.0297 | 1200 calls, longest 67.29 ms |
| `perf.ms_per_day.monthly_economy` | 0.38 | 0.38 | 0.39 | 0.37 | 0.38 | 1200 calls, longest 67.92 ms |
| `perf.ms_per_day.monthly_population` | 0.20 | 0.20 | 0.21 | 0.20 | 0.20 | 1200 calls, longest 44.98 ms |
| `perf.ms_per_day.movement` | 0.00367 | 0.00346 | 0.00452 | 0.00364 | 0.00382 | 36500 calls, longest 2.02 ms |
| `perf.ms_per_day.prune_characters` | 0.00754 | 0.00798 | 0.0068 | 0.00611 | 0.00711 | 100 calls, longest 37.24 ms |
| `perf.ms_per_day.reinforce` | 0.000415 | 0.000415 | 0.000412 | 0.000432 | 0.000419 | 1200 calls, longest 0.52 ms |
| `perf.ms_per_day.sieges` | 0.0391 | 0.0359 | 0.0398 | 0.0419 | 0.0392 | 36500 calls, longest 41.52 ms |
| `perf.ms_per_day.stray_control` | 0.00134 | 0.00122 | 0.00127 | 0.00135 | 0.00129 | 1200 calls, longest 1.83 ms |
| `perf.ms_per_day.unprofiled` | 0 | 0 | 0 | 0 | 0 | tick time outside the profiled sections |
| `perf.ms_per_day.yearly_population` | 0.03 | 0.0267 | 0.0286 | 0.0272 | 0.0281 | 100 calls, longest 50.74 ms |
| `pop.growth_per_decade.burghers` | -11.6% | -11.6% | -11.1% | -11.7% | -11.5% |  |
| `pop.growth_per_decade.clergy` | -13.4% | -13.2% | -12.8% | -13.5% | -13.2% |  |
| `pop.growth_per_decade.nobles` | -9.6% | -9.4% | -9.0% | -9.6% | -9.4% |  |
| `pop.growth_per_decade.peasants` | -10.5% | -10.4% | -10.0% | -10.5% | -10.3% |  |
| `pop.share.burghers` | 6.6% | 6.6% | 6.6% | 6.6% | 6.6% | at the end of the run |
| `pop.share.clergy` | 1.4% | 1.5% | 1.5% | 1.5% | 1.5% | at the end of the run |
| `pop.share.nobles` | 1.7% | 1.7% | 1.7% | 1.7% | 1.7% | at the end of the run |
| `pop.share.peasants` | 90.3% | 90.3% | 90.2% | 90.3% | 90.3% | at the end of the run |
| `war.countries_alive_end` | 0.80 | 0.78 | 0.79 | 0.82 | 0.80 | 130 of 162 alive at the end |
| `war.largest_growth` | 1.16 | 1.11 | 1.07 | 1.30 | 1.16 | largest realm at the end / largest at the start |
| `war.men_lost_per_year.battles` | 6122 | 6869 | 7098 | 6230 | 6580 | men lost from armies in this tick section (net of armies split off) |
| `war.men_lost_per_year.campaign` | 76,341 | 78,677 | 87,015 | 75,197 | 79,307 | men lost from armies in this tick section (net of armies split off) |
| `war.men_lost_per_year.disease` | 4825 | 4795 | 4614 | 5124 | 4840 | men lost from armies in this tick section (net of armies split off) |

## Over time (mean of seeds, on 1 January)

| Series | 1337 | 1347 | 1357 | 1367 | 1377 | 1387 | 1397 | 1407 | 1417 | 1427 | 1437 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `campaign.devastated_share` | 0.99% | 5.8% | 6.6% | 5.2% | 5.2% | 4.8% | 4.7% | 3.5% | 4.2% | 3.3% | 4.0% |
| `char.house_extinct_25y` | – | – | – | – | – | 8.9% | – | – | – | – | 4.8% |
| `char.line_failed_25y` | – | – | – | – | – | 37.3% | – | – | – | – | 33.2% |
| `char.living` | 2198 | 2291 | 2242 | 2270 | 2258 | 2220 | 2266 | 2271 | 2326 | 2414 | 2434 |
| `econ.buildings_per_province` | 0.0461 | 2.29 | 3.26 | 3.54 | 3.64 | 3.68 | 3.70 | 3.71 | 3.73 | 3.74 | 3.75 |
| `econ.crown_revenue` | 2677 | 2576 | 1842 | 1677 | 1488 | 1324 | 1229 | 1111 | 1053 | 997 | 941 |
| `econ.crown_share` | 3.3% | 4.0% | 3.8% | 3.7% | 3.6% | 3.5% | 3.5% | 3.4% | 3.4% | 3.3% | 3.3% |
| `econ.nonfarm_workers` | 37.8% | 36.9% | 35.7% | 35.5% | 35.3% | 35.2% | 35.1% | 34.9% | 34.8% | 34.7% | 34.6% |
| `econ.output_per_head` | 1.06 | 1.04 | 1.06 | 1.07 | 1.09 | 1.09 | 1.09 | 1.10 | 1.11 | 1.12 | 1.12 |
| `econ.output_total` | 80,682 | 64,260 | 48,001 | 45,245 | 41,330 | 37,543 | 35,451 | 32,570 | 31,137 | 29,790 | 28,249 |
| `econ.pop_millions` | 32.1 | 25.6 | 19.0 | 17.7 | 16.0 | 14.5 | 13.6 | 12.4 | 11.8 | 11.2 | 10.6 |
| `econ.treasury_years` | 0.45 | 1.06 | 5.29 | 10.8 | 17.3 | 24.5 | 30.8 | 37.5 | 40.4 | 36.0 | 3.71 |
| `econ.unemployment` | 0.69% | 0.57% | 0.52% | 0.47% | 0.47% | 0.47% | 0.44% | 0.44% | 0.41% | 0.39% | 0.36% |
| `harvest.famine_share` | 1.1% | 1.3% | 1.00% | 1.0% | 1.4% | 1.5% | 0.54% | 0.55% | 0.74% | 1.4% | – |
| `harvest.world_yield` | 1.00 | 0.98 | 0.98 | 0.98 | 0.98 | 0.98 | 0.98 | 0.99 | 0.99 | 0.99 | – |
| `perf.event_queue` | 2247 | 2355 | 2310 | 2347 | 2332 | 2290 | 2342 | 2346 | 2397 | 2496 | 2519 |
| `pop.share.burghers` | 7.4% | 7.2% | 6.9% | 6.8% | 6.8% | 6.7% | 6.7% | 6.6% | 6.6% | 6.6% | 6.6% |
| `pop.share.clergy` | 2.0% | 1.9% | 1.8% | 1.7% | 1.7% | 1.6% | 1.6% | 1.6% | 1.5% | 1.5% | 1.5% |
| `pop.share.nobles` | 1.5% | 1.7% | 1.9% | 1.8% | 1.9% | 1.9% | 1.8% | 1.8% | 1.8% | 1.7% | 1.7% |
| `pop.share.peasants` | 89.1% | 89.2% | 89.4% | 89.6% | 89.7% | 89.8% | 89.9% | 90.0% | 90.1% | 90.2% | 90.3% |
| `pop.total_millions` | 32.1 | 25.6 | 19.0 | 17.7 | 16.0 | 14.5 | 13.6 | 12.4 | 11.8 | 11.2 | 10.6 |
| `war.army_share` | 2.4% | 3.2% | 3.2% | 3.3% | 3.3% | 3.2% | 3.2% | 3.1% | 3.0% | 2.9% | 2.8% |
| `war.at_war_share` | – | 12.5% | 18.6% | 17.9% | 20.6% | 26.1% | 29.0% | 22.2% | 22.0% | 23.0% | 20.4% |
| `war.countries_alive` | 162 | 159 | 155 | 150 | 144 | 140 | 137 | 134 | 132 | 132 | 130 |
| `war.largest_share` | 2.5% | 2.5% | 2.5% | 2.6% | 2.7% | 2.7% | 2.7% | 2.7% | 2.7% | 2.8% | 2.9% |
| `war.wars_active` | 0 | 12.2 | 17.5 | 16.5 | 17.5 | 21.0 | 22.5 | 16.8 | 15.8 | 16.2 | 15.5 |

