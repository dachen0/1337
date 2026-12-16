# Law, justice and order (PLAN.md §5.9; pillars 5, 7, 8)

Status: design (RD8). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/law_and_justice.md`.

Builds on:
- the realm (`Holder`, grip, privileges, loyalty, `ConfiscateCmd`);
- risings (unrest) and wages (`dues_share`);
- armies (companies), harvests (`Hunger`) and campaigning (`Devastation`);
- titles and orders and news (`Country.Court`).

Event kinds 1400–1499.

## Goal

Who judges a place is state, and it is worth something:
- court profits;
- a hold over the men of the place;
- for the crown, reach into lands where it collects nothing.

Royal justice is a practice. It deepens where cases are heard, decays in neglect and war, and pulls cases and income
from lords, who resent it, while their subjects welcome it.

Where no court holds there is disorder, and feud between lords. Charters wrung from a crown bind its heirs. Nothing is
scripted.

## Beside grip, not inside it

Grip is how firmly the *holder* runs a place, recomputed monthly from distance. Justice is a separate layer because:
1. its holder can differ from the land's: the crown judges felonies on a lord's manor;
2. royal justice reaches where the crown has no grip at all, which is how crowns got past their domain;
3. it moves over decades, not months;
4. the player must see it and choose it separately.

It touches grip at one point: a court seat adds to its holder's grip, as `courthouse` already does.

## Model

### 1. Who judges here

Each province has:
- `HighJustice`: crown, holder, church or town. This holder judges felonies and keeps forfeitures.
  - The crown holds it in `parliamentary` and `household` realms.
  - The holder holds it where the lord has `high_justice`.
  - Church and town holders come with RD10.
- Low justice (the manor court), which stays with the holder, or the town where it is chartered.
- `RoyalJustice`, R (0..1): how far royal courts actually hear cases here (in household realms, the kadi courts).
- Church courts take 0.15 of cases in Latin Christendom.

### 2. Royal justice as a practice

Yearly (`JusticeYear`, staggered), R moves toward the target R* = Sessions × (1 − Shield), using
Reach(d, h) = 1/(1 + (d/h)²) with days measured as in grip.

- **Sessions** is the larger of:
  - Reach(d, 8) from the nearest court seat: the capital, the court's location, or a `courthouse`;
  - circuits: Reach(d, 15) from the capital × 0.3 / 0.6 / 0.8 for `Circuits` 0 (household justice), 1 (justices on
    circuit, baillis) or 2 (plus justices of the peace).
- Justices of the peace are local lords' men: level 2's extra counts × (0.5 + 0.5 × the lords' mean loyalty / 100).
- **Shield** is the sum of the holder's privileges, capped at 0.9: `immunity` 0.5, `high_justice` 0.2,
  `non_appellando` 0.8.
- **Movement.**
  - R rises by 0.03 × (1 + appeals heard / 5) of the gap a year (60% of the gap in about 30 years).
  - It falls by 0.06 a year when above target, and loses 25% a year under occupation.
  - Devastation slows the rise by × (1 − 0.3 × Devastation).
- **Cost.** Circuits cost 0.05 / 0.08 gold a month per province reached (low confidence).
- **Start.**

| Realm | Starting R |
|---|---|
| England-like | core 0.6, north 0.35 |
| France | Paris basin 0.5, Languedoc 0.35, great fiefs 0.1 |
| Castile | 0.3 |
| Aragon | 0.4 |
| Empire | 0.05 |
| Ottoman | towns 0.5, hills 0.2 |

### 3. What holding justice yields

- **Court profits.** P = 0.008 × output, of which a quarter is high justice and three quarters low. It is carved out
  of wages' `dues_share` (0.04 → 0.032).
  - The royal share is s = R × (1 − Shield) on a lord's land, and 1 on the domain.
  - The crown takes s of the high part and 0.25 × s of the low part, and keeps 0.4 of that; fees pay the rest.
  - At s = 0.5 the crown nets about 0.07% of output, a few percent of peace revenue, as in England [calc].
- **Hold over the men.**
  - The lord's grip gains +0.05 × (1 − s), replacing `high_justice`'s flat +0.05.
  - Crown policy reach on lords' land is max(crown grip, 0.7 × R).
  - The dues compliance target gains +0.1 × R.
  - A rebel lord's levy is × (1 − 0.4 × R).
- **Subjects.** Satisfaction +0.05 × R for peasants and burghers. The risings "Courts" term becomes −5 × R.
- **Lords' resentment.** A loyalty term, "Royal courts take our cases": −40 × max(0, s̄ − `CustomJustice`).
  - s̄ is the lord's output-weighted royal share.
  - Custom drifts toward s̄ by 1/30 a year.

### 4. Disorder

`Disorder`, D (0..1), moves monthly 1/6 of the way toward D*, the sum of:

| Term | Value |
|---|---|
| Justice gap | (1 − E) × (0.15 + 0.6 × SelfHelp), where E = 1 − (1 − R)(1 − 0.5 × holder grip) |
| Terrain | mountains +0.12; hills, forest, marsh +0.06 |
| March | +0.08 next to another realm; ×2 at war with it |
| Idle soldiers | +0.3 × min(1, idle men within 3 days ÷ 1% of the people): unemployed companies, men discharged in the last 2 years |
| Dearth, devastation | +0.3 × Hunger; +0.2 × Devastation |
| Feud (v2) | +0.15 |
| Garrison, castle | −0.05; −0.03 |

**SelfHelp** (0..1) is the custom of settling wrongs by force.
- It starts by culture: Italy 0.8, Corsica 0.9, Scotland and Frisia 0.7, Germany and Scandinavia 0.6, France and
  Iberia 0.5, England 0.3, tribes 0.8.
- It falls 0.004 × R a year and rises 0.01 a year while D > 0.5.
- It is why Italy's dense courts coexisted with the highest homicide.

**Costs.**
- production efficiency −0.25 × D;
- satisfaction −0.15 × D;
- unrest +15 × D ("Lawlessness");
- carriage costs × (1 + 0.5 × D).

The harness reads H = 3 + 70 × D homicides per 100,000.

**Bandits (v2).** Where D > 0.6 for a year, bandits form an army of 0.3% of the people (at most 2,000) and raid like a
rising band.

### 5. Feud and private war (v2)

A `Feud` is between two lords of one realm.

- **Causes:**
  - land granted that a neighbour's house held within 50 years;
  - a disputed escheat;
  - kin killed;
  - neighbours who both keep large retinues.
- **Start**, in `LordThink`. The monthly chance is 0.01 × cause × (1 − R̄)² × SelfHelp × (1 + ambition) × (1 − the
  crown's share of strength). It doubles under the `private_war` privilege, which fragmented and feudal realms hold at
  the start.
- **Course.** Retinues raid each other's land (devastation +0.05) and may kill or take kin (`ransom.md`).
- **End.** Arbitration, exhaustion, or the head's death; the heir carries on with chance 0.5 × SelfHelp.

| Crown answer | Effect |
|---|---|
| Ban | Free. Obeyed if loyalty > 0 and the crown is stronger; otherwise defied: all lords −2, and the defier gives cause for confiscation |
| Arbitrate | Chance 0.3 + 0.5 × R + statecraft; the loser −10, the winner +5; ends in a composition (gold or a province) |
| License | The feud goes on; lords with `private_war` +2 |
| Take a side | Crown troops join; the winner +15; the loser gives cause, and his kin remember |
| Safeguard | An attack on the protected party becomes defiance of the crown |

### 6. Leagues of peace (v3, with towns)

**Formation.** A `League` forms where mean D > 0.4 for 5 years over at least 3 adjacent provinces with towns, and crown
R there is below 0.3. Towns and small lords join.

**What it does.** Members pay 2% of their take. It keeps a force, lowers D by 0.1 in member provinces, and arbitrates
its members' feuds.

**Crown choices.**
- **Lead** it: R +0.02 a year in its provinces (the Santa Hermandad).
- **Ban** it: members −10, and war if the league is strong.
- Ignore it.

### 7. Pardons, forfeiture, attainder

- **`PardonForServiceCmd`**: crown recruits +5%; D +0.03 realm-wide for as long as it lasts plus 2 years.
- **`GeneralPardonCmd`**: the crown gains 12 months of its justice income; D +0.05 for 2 years.
- **Forfeiture** adds causes to `ConfiscateCmd`: defying a ban, refusing a summons, and **attainder** of all rebel
  lords at once where an assembly sits.
- **Disposal.** The crown chooses:
  - **keep** the land (other lords −3);
  - **regrant** it;
  - **sell** it (5 years of its take);
  - later, **restore** it to the heir (that house +20, all lords +2).
- The house keeps a claim for 50 years. The AI restores after 10 quiet years: two thirds of English attainders were
  reversed.

### 8. Charters: law as a limit (v2)

A `Charter` records its name ("Charter of {place}", or from the scenario: the Great Charter, the Privilegio General),
the granting ruler, its terms, `Confirmations` and `Breaches`. It is granted as the price of something: a rising's
demand, rebel lords, an assembly's war tax, a claimant's backers, or a regency.

| Term | Binds the crown | While kept |
|---|---|---|
| Consent to aids | war taxes need the assembly | lords +3; interest −0.5 point (hypothesis) |
| Judgment by peers | confiscation only with cause | lords +3 |
| Privileges confirmed | no revocation | lords +3 |
| Judge of the realm | complaints against officers are heard; no punishment of a lord without him | lords +3 |
| Resistance clause | – | if broken: revolt needs 15 fewer loyalty points for 5 years |

- **Breaking** a term is done through a confirm dialog. It costs every lord −(10 + Confirmations), at most −30, and
  adds town unrest +10.
- **Confirmation.** Each new ruler confirms (+3) or refuses (−10).
- **Revocation** is possible only after winning a revolt the charter caused.

### 9. Appeals

- **Inside a realm.** Subjects appeal against Reaction, Bind, new dues or D > 0.4, with a yearly chance of
  0.2 × grievance × R.
  - **Hearing** an appeal raises R there by 0.02 and costs the lord −3 (−8 if he holds immunity).
  - Hearing appeals is how R grows into lords' land.
- **Across homage** (`titles.md`). When a fief's holder is another ruler, appeals go to the overlord.
  - A heard appeal summons the vassal ruler.
  - If he appears, the overlord's R there rises by 0.05.
  - If he refuses, the overlord may confiscate the fief: a war cause, "Confiscation of a fief".

### 10. Household states and tribes

- **Household realms.** Kadis judge everywhere for the crown. There are no lords' courts, no encroachment term and no
  feud.
  - Grant holders take the low part of court profits but do not judge.
  - Sessions spread from the capital and provincial seats (h = 20).
- **`HoldGrievanceCourtCmd`** raises grant holders' compliance by 0.05 for a year.
- **A weak crown loses cases.** Grant holders take cases: s falls 0.02 a year (the Mamluk chamberlains after 1350).
- **Tribal provinces.** R is capped at 0.2 and SelfHelp is 0.8, but blood money halves the justice gap.

## UI

- **Map modes.** **Justice** (hue: who holds high justice; shade: R) and **Disorder**.
- **Province panel.** Who judges here, R with its breakdown, the split of court profits, and disorder with its
  breakdown.
- **Realm panel, Cases tab.** Feuds, appeals, lords summoned and pardons asked, with previews of gold, loyalty, R and
  disorder. Each command a charter forbids says "Breaks the Charter of X: all lords −N".

## AI

- Raise circuits where 20 years of gain (compliance, profits, disorder) exceed the cost.
- Hear appeals unless the lord is needed for a war.
- Ban feuds when stronger; arbitrate at statecraft ≥ 6; otherwise back the more loyal party.
- Pardon for service only at war and short of men.
- Confirm charters unless one bars a planned confiscation.

## Calibration targets (headless, 4 seeds)

| Target | Value | Source |
|---|---|---|
| Homicide index | England 21 → 6 → 2 (1325, 1625, 1725); Italy 72 → 39 → 17 (1375, 1625, 1725); Netherlands 59 → 8 (1425, 1625) | Eisner |
| Order of decline | north-west first; Italy and the islands last | Eisner |
| Justice income | crown 2–8% of peace revenue; lords 3–12% of their income | research §2 |
| R | England-like core above 0.7 by 1450; the Empire below 0.3 while lords keep `non_appellando` | research §3 |
| Private wars | about 0.7 a year in a Languedoc-sized region; under 0.2 a year in an England-like realm except under a minor or mad king; under 0.1 a year where R̄ > 0.7 and the crown has standing troops | research §5 |
| Forfeiture | about two thirds of forfeited houses restored within 40 years | Lander |
| Appeals across homage | one crisis per 15–30 years while the tie lasts | Gascony |

## Implementation notes

**State** (appended, saved):

| Where | Fields |
|---|---|
| `ProvinceState` | `HighJustice` (byte), `RoyalJustice`, `Disorder`, `SelfHelp` |
| `Lord` | `CustomJustice`, `AppealsHeard` |
| `Country` | `Circuits`, `Discharged`, `PardonForService`, `Charters` (v2) |
| `GameState` | `Justice`: `Feuds`, `Forfeitures`, `Leagues` |
| Data | `common/justice/00_justice.json`; culture `self_help`; privileges `private_war`, `non_appellando` |

Event kinds: 1400 `JusticeYear`, 1401 `FeudStep`, 1402 `AppealDue`.

**Code.**
- New `sim/Systems/Justice.cs` and `Disorder.cs`.
- `RealmGrip.Grip`: the lord's-court line.
- `RealmGrip.Split`: court-profit lines.
- `RealmLoyalty.Loyalty`: the encroachment term; `TargetCompliance`: +0.1 × R.
- `Economy.SatisfactionTarget`: lines for royal justice and disorder.
- The `Jobs` production-efficiency sum: a disorder line.
- Risings' `Unrest`: the courts term.
- `RevoltOdds`: the levy factor.
- New commands: `SetCircuitsCmd`, `HearAppealCmd`, `FeudAnswerCmd`, the pardon commands and
  `DisposeForfeitureCmd`.

**What existing code becomes.**
- `courthouse` becomes "Royal court", a court seat. Its `tax_efficiency 0.3` goes, because that effect now comes
  through compliance and profits. Its grip bonus stays.
- The crown may build one on a lord's land (that lord −5).
- `Controller` (occupation) stops court profits and cuts R.

**Cost on 5,000 provinces.**
- R is updated yearly, after a multi-source search from at most 10 seats per country, run beside grip's search.
- Disorder is updated monthly: about 10 cached terms, about 50,000 operations.
- Feuds are checked only for neighbouring lords, on their think days.

**Tests.**
1. Breakdowns sum to R, D and loyalty.
2. R rises with circuits and falls under occupation.
3. Court profits are conserved between lord and crown.
4. The encroachment term fades as custom drifts.
5. D rises with idle soldiers and dearth.
6. No feud starts where R̄ > 0.9.
7. A banned feud by a loyal, weaker lord ends.
8. A charter blocks its command; breaking it hits every lord.
9. Determinism, and save and load.

## First version

Parts 1–4:
- `HighJustice`;
- R with circuits and seats;
- court profits and the royal share;
- the encroachment term;
- disorder with its costs;
- the two map modes;
- the courthouse change.

That alone shows why a crown wants courts, what lords lose, and where the land is lawless. The rest follows:
- parts 5–7 with lord AI;
- part 8 with assemblies;
- part 9 with titles;
- part 10 with `hordes_households.md`.

## Open questions

- Should disorder be split by class: lords' violence and peasants' theft?
- Does SelfHelp need causes beyond R (confession, print, the duel)?
- Keep the charters' interest effect? The evidence is for city-state debt.
- Do church courts and benefit of clergy wait for RD10?
- Should lawyers be a class that grows with R?
- Are appeals across homage the same mechanism as titles' vassal states, or a separate one?
