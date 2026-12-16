# Diplomacy: sides, alliances, truces, aims and peace (c. 1337–1500)

Scope: the numbers behind `sim/Systems/Diplomacy.cs`, `sim/Systems/Relations.cs`, the war and peace parts of
`sim/Systems/Ai.cs` and the diplomacy block of `data/common/defines/00_defines.json`. The rates and shapes come
from R3, `docs/research/diplomacy_and_war.md` (Brecke's conflict catalogue tabulated for the 1400s, Wood and
Baltzly, Benzell and Cooke, Kokkonen and Sundell, a tabulation of 38 wars). That file is the main source.
I added a brief web pass on alliance reliability and on the truces and ransoms of the Hundred Years' War.
Most game parameters are design values tuned until the AI-only runs match R3's shapes; the table says which.

Confidence:
- **med**: read in a secondary source, or R3 rates them medium.
- **low**: R3 rates them low, or a single case.
- **tuned**: a design value set by calibration against the measures in the last section, not by a source.
- **UNVERIFIED**: from memory, or a design assumption with no source.

## How the model works

- **Wars have sides.** A war has a list of attackers and a list of defenders, and the first country on each list
  leads its side. Allies join through calls to arms. A junior member can make a separate peace and leave, while the
  war goes on. The war ends when a side is empty or the two leaders make peace. Battles, sieges and occupation
  work for anyone on a side, and occupied land returns to its owner's side when a co-belligerent retakes it.
- **The war score is battles plus aim plus occupation**, from the attackers' point of view (−100 to 100). Battles
  give 1.5 points per thousand men the losers lost, 1 to 10 a battle, 40 at most. Holding the war aim adds
  1.5 points a month after a 12-month grace period, up to 25. If the attackers hold none of their aim, the
  defenders gain 0.5 a month, up to 10. Occupation counts by province value, with allies' land at half weight.
- **Peace terms cost war score.** Each province is priced at its share of the giver's realm plus 15, at 1.5 times
  if unoccupied or outside the aim, at 0.8 times if claimed. Tribute, homage and humiliation have their own prices.
  A side accepts terms that cost no more than its war score plus its willingness. Willingness grows with time,
  exhaustion, debt and lost battles; it shrinks while the side still has the strength to fight and in a young war.
  A realm overrun with its capital taken is willing to give everything at half price (debellatio).
- **Opinion is a sum of named reasons:** faith, culture, borders, alliance, guarantee, homage, war, family ties
  (at most 25), trust, claims, threat, common fear and recent grievances. Each line shows in the tooltips.
- **Trust and standing.** Trust is the country's word: breaking a truce, refusing a call or renouncing homage
  costs it, and it recovers 2 a year. Standing is its name for just dealing: unjust wars and broken truces cost it,
  victories and humiliating others raise it. Both are reasons in other rulers' opinions and in call answers.
- **Claims** come from land lost in the last 50 years, majority culture, and a ruler's dynastic claim on another
  throne. A war needs a claim, a grievance or a guarantee to be just. An unjust war costs 10 standing, raises
  the threat others see, and counts against the allies' answers to an offensive call.
- **Alliances** are defensive or full and are made between rulers. They lapse when either ruler dies unless
  renewed, and refusing a call breaks them. Guarantees promise defence without an alliance. Homage makes a subject,
  with service in war owed both ways.
- **Calls to arms** go out when a war starts. Each called country answers within 30 days, on a logistic chance
  from a score of named reasons (bond, opinions, trust, odds, distance, other wars, money, regency, justice,
  shared threat). Truces, alliances with the enemy, and homage to it are excuses that cost nothing.
- **Threat** is a neighbour's (or a neighbour's neighbour's, at half) size beyond 1.5 times one's own, its
  conquests over 30 years and its unjust wars. Threats are assessed monthly and stored in the save. A shared fear
  draws rulers together; that is how coalitions form, without a separate coalition mechanic.
- **Truces** last 5 years after a peace with terms and 3 after a white peace. Breaking one costs 30 trust and
  15 standing, and the AI treats a war under truce as five times less attractive.
- **The AI** goes to war against neighbours it outmatches (counting the allies it expects on both sides). It
  prefers claims, chooses an aim to fit its odds and makes peace when the terms fit the war score. There is no mana.

## Parameters

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| truce after a peace with terms (`truce_years`) | 5 | 0.75–5; long truces 10–28 | years | R3 §3: initial terms 9 months (Calais 1347) to 3 years (Leulinghem 1389), extended in steps; R3 suggests 2 | med; game value long because truces are never renewed (see gaps) |
| truce after a white peace (`truce_years_white_peace`) | 3 | 1–3 | years | R3 modelling note 5 | low, tuned |
| trust lost for breaking a truce (`truce_break_trust`) | 30 | – | of 100 | design; R3 §3: breaches were common (0.08 per truce-year) yet each cost the breaker (Malestroit 1345, Szeged 1444) | UNVERIFIED |
| standing lost for breaking a truce / for an unjust war | 15 / 10 | – | of 100 | design; R3 §6: a war without cause cost consent to taxes and allies (unmeasured) | UNVERIFIED |
| AI weight on a war under truce | ×0.2 | – | score | tuned to R3's breach hazard of 0.08 per truce-year (biased upward) | tuned |
| call to arms: base score, defensive / offensive / guarantee / service / protection (`call_*_base`) | 10 / 0 / 15 / 30 / 25 | – | score | tuned so that about 70% of calls without an excuse are honoured | tuned |
| call answer curve (`call_scale`) | 12 | – | logistic scale | tuned | tuned |
| calls honoured, target | 50–75% | 27–75% | share | Leeds, Long and Mitchell 2000 (JCR 44:5): alliance commitments honoured in 74.5% of cases; Berkemeier and Fuhrmann 2018: about 50% overall; Sabrosky 1980 lower | med (modern alliances) |
| refusal of a defensive / offensive call (`refuse_*_call_trust`) | −12 / −5 trust, ends the alliance | – | of 100 | design; R3 §4: alliances ended with a better offer or a change of ruler (Burgundy at Arras 1435) | UNVERIFIED |
| alliances lapse when a ruler dies | yes | – | – | R3 §3 and §4: personal treaties lapsed with the king unless renewed (Calais 1350, possibly) | low |
| AI alliance count (`ai_max_alliances`) | 3 | – | per country | design | tuned |
| war score per thousand men lost by the loser (`battle_score_per_thousand`) | 1.5, 1–10 a battle, 40 total | – | points | design | tuned |
| aim score (`aim_score_monthly`, `max_aim_score`, grace) | 1.5 a month up to 25, after 12 months | – | points | design: holding the object of the war wins it slowly (Calais 1347, Normandy 1449–50) | tuned |
| aim failure for defenders (`aim_fail_monthly`) | 0.5 a month up to 10 | – | points | design: the status quo is the usual end (R3: 0.6 of all conflicts) | tuned |
| aim size (`max_aim_provinces`) | 3 | 1–3, up to ⅓ of the loser | provinces | R3 §2: transfers were usually 1–3 provinces | low |
| province price (`province_base_cost`) | share of the realm + 15 | – | points | tuned so that land changes hands in about half of wars | tuned |
| land beyond the aim / unoccupied / claimed (`overreach_cost_factor`, `unoccupied_province_cost_factor`, `claimed_cost_factor`) | ×1.5 / ×1.5 / ×0.8 | – | price | design | tuned |
| debellatio: realm overrun with its capital (`overrun_share`, `wholly_occupied_cost_factor`) | 75% of land by value; price ×0.5 | – | – | R3 §2 and note 4: absorption only if the capital is held and the target is small or leaderless (about 10% of major wars) | low |
| tribute (`tribute_share`, `max_tribute_years`) | 10% of income a month, up to 10 years | – | – | David II's ransom: 100,000 marks at 10,000 a year (Berwick 1357; R3 §7); R3: payments in about 25% of major wars | med |
| homage (`homage_share`, `homage_cost`) | 10% of income; 50 points | – | – | design; feudal homage of one ruler to another (Edward III to Philip VI, 1329) | UNVERIFIED |
| family ties in opinion | up to +25 | – | opinion | Benzell and Cooke 2021 (R3 §5): kinship lowered annual war probability by 9.5 points between rival pairs | med (1495–1918) |
| threat: size beyond 1.5×, conquests over 30 years, unjust wars over 20 (`threat_years`) | up to 20 + 30 + 15 | – | opinion | design (balance-of-power fear); no medieval measure | UNVERIFIED |
| claims on lost land (`lost_claim_years`) | 50 | 30–100 | years | design: the English claim to Normandy (1204) was pressed again in 1417; Calais was claimed long after 1558 | UNVERIFIED |
| AI declaration chance (`ai_war_chance`) | 0.011 | – | per country per strategic update | tuned to the war rate | tuned |
| AI odds needed (`ai_war_ratio`, ×0.4 if just, ×2 under truce) | 1.5 | – | strength ratio | tuned: near-equals fought over claims; the aggressive alone fight without a cause | tuned |
| AI unjust wars (`ai_unjust_war_factor`, `ai_unjust_war_aggressiveness`) | ×0.35, only rulers at 1.2+ aggressiveness | – | – | tuned to about 5% of wars | tuned |
| AI peace talks (`ai_peace_talk_chance`, `ai_decisive_war_score`) | 5% a strategic update; always at 50+ war score or willingness 60+ | – | – | tuned to the length bins | tuned |
| AI annexation (`ai_annex_chance`, `ai_annex_max_provinces`) | aim at the whole realm: 50% chance against a realm under a quarter of one's value with 3 provinces or fewer; take an overrun realm of 8 or fewer whole at peace | – | – | R3 §8: polity death about 0.25% per polity-year, half by conquest | low, tuned |

## Calibration against R3

AI-only runs from 1337, 100 years. The CLI figures are seed 1 (`run --years 100 --check --war-list`; length bins
from the war list, counted as end year minus start year like Brecke). The harness figures are the mean of seeds
1–4 (`plausibility --years 100`). Wave 1 is `docs/reviews/plausibility_after_wave1.md`, before diplomacy v2.

| measure | R3 target | wave 1 | now | verdict |
|---|---|---|---|---|
| wars entered per country per decade | majors 2.0, minors 0.4 (harness 0.5–2.0) | 1.18 | 0.82 | ok: a world of mostly minor realms |
| wars started per year, all 162 countries | Europe 2.0 for about 200 polities (Brecke, ≥32 deaths) | 8.3 | 4.9 | high, but the game's realms are larger than Brecke's units, and the map is not Europe |
| length bins 0 / 1 / 2–4 / 5–9 / 10+ years | 0.34 / 0.20 / 0.26 / 0.12 / 0.09 | – | 0.11 / 0.27 / 0.51 / 0.11 / 0.00 | middle-heavy: too few one-season wars, no long tail |
| mean / median length | 3.1 / 1 years | 1.81 / – | 2.27 (seed 1: 2.4 / 2.0, longest 11.3) | ok for the mean |
| share of a country's time at war | majors 0.65, minors 0.15 (harness 20–70%) | 19.0% | 16.0% | slightly low for the harness, right for minors |
| no land changed hands | about 0.6 of all conflicts; 0.3 of major wars | – | 53% (white peace 38%) | ok |
| land changed per decade | harness 1–10% | 3.4% | 1.1% | ok, at the low end |
| countries surviving a century | about 75% (0.25% a polity-year; harness 60–95%) | 76.7% | 93.5% | high: too few realms die (9 in a century on seed 1) |
| largest realm's share | harness 2–12% | 2.8% | 2.6% | ok: no blobbing |
| calls to arms honoured | 50–75% (Leeds et al. 74.5%; Berkemeier and Fuhrmann 50%) | – | 71% of 413 calls with no excuse; 51 excused | ok |
| wars with allies on a side | – | 0 | 35% | – |
| unjust wars | rare (R3 §6) | – | 21 of 488 (4%) | ok |
| truces broken | 0.08 per truce-year (biased upward) | – | 0 in seed 1 (2 in another run) | low |
| separate peaces | Burgundy at Arras 1435 and the like | – | 60 | – |
| homage, tribute | payments in about 25% of major wars | – | 2 homages, no tribute in a century | low |

Performance (seed 1, 100 years, 55 s on a loaded machine): AI peace 1.9 s, AI diplomacy 1.0 s, monthly diplomacy
0.7 s, AI war 0.2 s, calls 0.03 s. About 7% of the tick in all.

**What does not match yet**
- *No long wars and too few short ones.* Peace needs the war score to pay for the terms. Wars that go nowhere
  end on weariness after 6–24 months, and nothing holds a war open for ten years (no truce inside a war, no
  episodes). R3 note 1 suggests a state of war with campaigns inside it, which would fit the long tail.
- *Truces are not renewed.* They last 5 years (3 after a white peace) instead of R3's 2 years renewed with
  a probability of 0.7. The fixed term stands in for the renewals.
- *Few realms die.* Peace takes a whole realm only when it is overrun with its capital and has 8 provinces or
  fewer. R3's half of polity deaths that came by inheritance, marriage or purchase belongs to other systems.
- *Homage and tribute are rare.* The AI asks for them only when no land is within reach.

## Sources

- R3: `docs/research/diplomacy_and_war.md`, with its sources (Brecke's Conflict Catalog for the 1400s, Wood and
  Baltzly 1916, Benzell and Cooke 2021, Kokkonen and Sundell 2014, Sumption, Ambühl via Green, Holt, Dincecco and
  Onorato, Cederman et al. 2023).
- Leeds, B. A., Long, A. G. and Mitchell, S. M. (2000), "Reevaluating Alliance Reliability: Specific Threats,
  Specific Promises", *Journal of Conflict Resolution* 44(5): 686–699. Reliability 74.5% (abstract and citing
  works, via search results).
- Berkemeier, M. and Fuhrmann, M. (2018), on alliance reliability: compliance about 50% in their data (as cited
  in search results; not read).
- Sabrosky 1980: a lower reliability, often quoted as 27% **[unverified]**.
- Truces of the Hundred Years' War: Malestroit (19 January 1343, renounced 1345), Calais (28 September 1347,
  extended until 24 June 1355), Bordeaux (23 March 1357, 2 years), Leulinghem (18 July 1389, 3 years, extended),
  the Anglo-Scottish truce of 1369 (14 years, to February 1384). Wikipedia pages and R3 §3.
- Alliances honoured: the Auld Alliance in 1346 (David II invaded England at Philip VI's request and was captured
  at Neville's Cross, 17 October 1346); the Franco-Castilian alliance of 1368 (Henry II's fleet destroyed the
  English at La Rochelle, 22 June 1372). Wikipedia and search summaries; the treaty terms of 1368 were not read.
- Ransoms: John II (4 million écus at London 1359, 3 million at Brétigny 1360) and David II (100,000 marks over
  10 years, 1357; renegotiated at 6,000 marks a year in 1365), from R3 §7.
