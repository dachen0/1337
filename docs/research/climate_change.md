# Climate over time, 1250–1850: numbers for the model

Research notes for `sim/Systems/Climate.cs` (design: `docs/design/climate_change.md`). **Read** means I read the figure
on the cited page (Wikipedia pages fetched by URL in December 2026). **[unverified]** marks a figure from memory or a
second-hand summary that I could not check (Nature and PNAS pages would not load). **[calc]** marks my own arithmetic.
Temperature statistics of the Central England Temperature series (HadCET) come from `docs/research/land_and_settlement.md`.

The rule for the game: no dates. The record below gives the *statistics* the seeded processes must match (how often,
how large, how long, over how wide an area), never a year in which something happens.

## Parameters for the game

| parameter (defines key) | game value | plausible range | source | conf. |
|---|---|---|---|---|
| summer anomaly at a place: SD, lag-1 | `climate_summer_sd` 0.55 + decadal + slow + veils → SD 0.64, lag-1 0.18 | SD 0.6–0.8, lag-1 0.1–0.25 | HadCET 1660–1899: annual means SD 0.64 °C, lag-1 0.22; summers SD 0.80, lag-1 0.10 [calc, land_and_settlement.md] | high |
| decadal anomaly: SD, persistence, extent | `climate_decade_sd` 0.30, `_persistence` 0.75, correlation lengths 1,800 km × 14° | SD of decade means 0.28–0.43 | HadCET: SD of decade means 0.32, of 30-year means 0.18 [calc]. Cold decades are regional: Luterbacher et al. 2016 (European summers) put the 1450s cold in the north-east and the 1690s in the centre and south [unverified]. "A globally synchronous cold period has all but been dismissed" (Wikipedia, Little Ice Age). Read | medium |
| century-scale wander | `climate_slow_sd` 0.15, `_persistence` 0.98 (e-folding 50 years), zero mean | 0.1–0.3 | NH cooling of the Little Ice Age under 1 °C (IPCC TAR, via Wikipedia); solar forcing small, about 0.3 °C; NH temperatures in the Maunder Minimum not significantly colder than the previous 80 years (Wikipedia, Maunder Minimum). Read. So the wander is small and the decades and eruptions carry the cold spells | medium |
| coldest decade of a century at a place | emerges: −0.4 °C in 100-year runs, −0.6 to −0.7 in 400 | −0.6 to −1.0 | Central European winters −1.2 ± 0.69 °C in the 17th c., −0.9 in the 18th; summers −0.2 (16th–17th c.) and a further −0.6 after 1675 (Wikipedia, Little Ice Age, citing Pfister). Read | medium |
| winters: SD, memory | `climate_winter_sd` 1.2 (+0.8 of the decade) | SD 1.2–1.5, lag-1 ~0 | HadCET winters SD 1.36, lag-1 −0.03 [calc]. The NAO sets mild wet winters in the north against cold dry ones, with storms and rain shifted south (Wikipedia, North Atlantic oscillation; no numbers). Read | medium |
| great frosts | `climate_frost` −3.0 °C (about 2.5 SD at a place) | 2–3 a century in a region | coldest CET winters 1683–84, 1694–95, 1708–09, 1739–40 (Wikipedia, Maunder Minimum; Little Ice Age); the severe winters of 1770–72 attributed to the NAO. Read; frequency [calc] | low |
| moisture patterns: scale, seesaw, persistence | correlation 1,500 km × 8°, seesaw 0.8, 40% of variance persisting at 0.5 | runs of 2–3 wet years | 1314–16 was the fifth-wettest three-year interval in Europe 1300–2012; the 1315–17 failure covered northern Europe, bounded by the Alps and the Pyrenees (Wikipedia, Great Famine of 1315–1317). Read | medium |
| a wet summer is a cool one | `climate_wet_cold` 0.5 | 0.3–0.6 | cloud cover: wet summers are cool (general; 1315–17, 1590s, 1690s were both). [unverified] value | low |
| eruptions: rate and sizes | `climate_eruptions_per_century` 7 of ≥ 5 Tg S, Pareto tail 1.7, cap 80 | | eVolv2k (Toohey & Sigl 2017) stratospheric sulphur, Tg: 1257 Samalas ~59; 1286 ~15; 1458 ~33; 1600 Huaynaputina ~19; 1641 ~18; 1695 ~15; 1783 Laki ~21 (high-latitude); 1809 ~19; 1815 Tambora ~28 [unverified]. Counts 1250–1850 [calc]: about 2.7 a century of ≥ 9 Tg, 1.5 of ≥ 15, 0.7 of ≥ 20; a Pareto tail of 1.7 from 5 Tg fits them | medium |
| eruptions: cooling | `climate_eruption_cooling` 0.112 °C per Tg^(2/3) at 50–60° (0.8 °C for 19 Tg) | | Huaynaputina: NH summer −0.8 °C in 1601, the coldest in 600 years (Wikipedia, Huaynaputina). Samalas: −0.7 °C in 1258, −1.2 °C in 1259 by one reconstruction, −0.46 °C NH summer by another; cooling for 4–5 years (Wikipedia, 1257 Samalas eruption). 1452/53: ~11 Mt sulphur, a third of Tambora; tree rings narrow 1453–57; Swedish grain tithes fell to nothing (Wikipedia, 1452/1453 mystery eruption). Volcanic winters table: Samalas −1.3 K (1258–60), 1453 −1.2 K, Tambora/1809 −1.7 K, Pinatubo −0.5, Krakatoa −0.3 (Wikipedia, Volcanic winter). Read; the 2/3 power (aerosol saturation) is the usual scaling [unverified] | medium |
| eruptions: duration | `climate_eruption_decay` 1.0, 0.6, 0.25 | 2–3 summers | aerosol e-folding about one year (Wikipedia, Volcanic winter). Read. Samalas 4–5 years is the longest case | medium |
| eruptions: where | cooling at the equator 0.4 of 50–60°; 70% tropical (both hemispheres), the rest one hemisphere (0.2 in the other) | | high latitudes and continents cool most (general); Laki 1783 was hot in Europe's summer, then three cold winters (Wikipedia, Laki). Read | low |
| eruptions: winters | `climate_eruption_winter` 0.3 | 0–0.5 | the first winter after a tropical eruption is often mild in Europe (1257–58 was warm: Wikipedia, Samalas). Read | low |
| eruptions: monsoons and floods | `climate_eruption_monsoon` 0.2 SD per Tg^(2/3) (1.4 SD for 19 Tg) | | Samalas weakened the Indian monsoon; 1602 drought on the Tibetan plateau (Wikipedia, Huaynaputina); Laki: Sahel rain down 1–3 mm a day, the Nile low, Egypt lost about a sixth of its people in 1784 (Wikipedia, Laki). Read. Manning et al. 2017: eruptions suppress the Nile's summer flood [unverified] | medium |
| flood failure | `climate_flood_fail` −0.75 SD (23% of years) | 20–28% | Nilometer 622–999: "on average, 28% of the years saw an inundation that fell short of expectations"; 14 cubits sufficient, 16 abundant (Wikipedia, Nilometer). Read | medium |
| harvests: cold margin | `climate_yield_cold` 0.18 a °C where the season is under 140 days (fading to 0 at 260) | 0.10–0.20 | at the cold margin 1 °C removes 13–19% of the warmth sum and 10–23 days of season [calc, land_and_settlement.md]. 1690s: the season up to two months shorter in Finland and Sweden; Finland lost a third of its people 1695–97 (Wikipedia, Great Famine of 1695–1697). Read | medium |
| harvests: mild land | `climate_yield_mild` 0.06 a °C where the warmest month is under 22 °C | 0.03–0.08 | cool summers hurt grain in north-west Europe (1590s, 1690s); game value [unverified] | low |
| harvests: drought | `climate_yield_dry` 0.15 a SD of rain where rain is scant; half that in summer-rain lands | 0.1–0.25 | semi-arid rain-fed grain: yields swing with the rains; Indian famines follow monsoon failures. Game value [unverified] | low |
| harvests: wet rot | `climate_yield_wet` 0.09 a SD of wetness where summers are cool | 0.05–0.12 | 1315–17: wet springs and summers, three failed harvests; prices doubled; 10–25% died in towns (Wikipedia, Great Famine of 1315–1317). Read; value [calc: a 2–3 SD wet summer and −1 °C take a quarter to a third off] | low |
| harvests: irrigated valleys | `climate_yield_flood` 0.15 a SD of flood | | Egypt's famines follow low floods (1201–02 very low, Wikipedia, Nilometer). Read; value [unverified] | low |

## The pattern the calibration aims at

- A bad year shared by most of a continent about once in 15–25 years; runs of two or three failed years in one region
  once or twice a century (1315–17, 1437–38, 1527–29, 1590s, 1649–52, 1693–97; Wikipedia pages above, Campbell 2010
  [unverified]).
- One or two eruptions a century with a continent-wide harvest effect (1258–59, 1453–57, 1601–03, 1641–43, 1695–97,
  1783–84, 1816).
- Cold decades cost marginal land (short seasons) two to three times what they cost good land (settlement design §9).
- No trend: the Little Ice Age is a run of cold decades and eruptions, not a slope; Miller et al. 2012 tie its onset to
  four large eruptions in fifty years and a pulse in 1430–55 (Wikipedia, Little Ice Age). Read. A game may or may not
  draw such a cluster.

## Not verified

The eVolv2k sizes, the size^(2/3) scaling, Sigl et al. 2015 (15 of the 16 coldest summers 500 BC–AD 1000 followed
eruptions), Manning et al. 2017 on the Nile, Parker's *Global Crisis* on 1641, Campbell's *Great Transition* on the Wolf
minimum and the Dantean anomaly, and the HadCET statistics (computed in an earlier note) are from memory or second-hand.
