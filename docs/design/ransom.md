# Capture and ransom (PLAN.md §5.6)

Status: design (RD4). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/battle_siege_ransom.md`.
Builds on characters (commanders, regency, succession), `battles.md`, crown finance (loans), assemblies (consent)
and the realm (lords' heads, loyalty).

## Goal

Men who can pay are taken rather than killed. Captivity is a state of a character. A captured king costs two or
three years of revenue, forces taxes, loans and hostages, and leaves a regency at home. A captor may hold a
dangerous prisoner for decades. Ransoms are income for captors, their lords and the crown, and garrisons ransom
whole districts. No scripts.

## Model

### Who is taken

`BattleFates` replaces `CommanderFates`. Every tracked character with an army rolls once after the battle: the
commander now, lords' heads leading contingents later, and a ruler who is present.

| case | killed | captured |
|---|---|---|
| losing side, decisive defeat (lost ≥30%) | 0.25 | 0.25 |
| losing side, army destroyed | 0.35 | 0.35 |
| losing side, lesser defeat | 0.25 × loss share ÷ 0.3 | 0.25 × loss share ÷ 0.3 |
| winning side | 0.02 | 0.01 |

- Under no quarter (a pike or militia winner, or a `merciless` commander), every capture becomes a death.
- Across a religious divide, only lords and above are kept (Nicopolis).
- At a siege, the garrison commander is killed 0.3 and taken 0.6 after a storm, taken after surrender at
  discretion, and free under terms.

This is near the research's 38% killed and 23% taken for rulers beaten in person, a sample biased toward disasters.
If the violent share of noble deaths passes the characters target (about 28%), lower the background violence
hazard.

**Lesser prisoners** are aggregates: `Battle.Captured*` × a value per head. That is about 4 gold (£150) for a
man-at-arms (scale £50–500) and 0.3 gold (£10) for others. It is paid to the winners over 6–24 months and drained
from the losers' lords and treasury.

### Captivity as a state

A `Captivity` record holds the prisoner, the holder country, the captor, the place he is held, the day taken, the
demand, the amount paid, the next instalment, any hostages, and a status: Held, Paroled, Released on terms, Freed,
Died or Executed. A prisoner cannot command, keeps his place in the succession, and dies at the life-table rate
plus 0.02 a year. Hostages given by the captive's side are captivities of kind Hostage. They stay until the ransom
is paid; James I's died in England.

### Demand and payment

The captor sets the demand with `SetRansomCmd`. The AI default, plus 25% for keep (*les marz*):

| prisoner | demand |
|---|---|
| ruler | 2.5 × crown annual revenue (2–3) |
| heir or prince | 0.3–1 × crown revenue |
| lord's head | 2 × the lord's annual income (1–5), and at least 140 gold for a great lord |
| captain without lands | 3–15 gold |

Rank counts more than income. The captive's side may counter-offer (`PayRansomCmd`). The AI accepts 60–80% after a
year, or at once if the war is over. The regent, or the lord's heir, raises the money in these ways:

- **The treasury.**
- **A ransom aid.** Realm types with the customary aid for the lord's body take it from lords and towns without
  consent; elsewhere it needs an assembly's grant. It lowers satisfaction.
- **Loans** from the crown-finance system.
- **Hostages** for the balance, after a down payment of at least a third (John II a third, Nevers 0.375). The rest is
  paid over 4–10 years.
- **An exchange** (Talbot for Xaintrailles).
- **Land in the peace.** `EvaluatePeace` values a release at the demand (Brétigny).

The chance of missing an instalment rises with `instalment ÷ revenue`. Tune it so rulers' ransoms end 35–70% paid.
On a default the hostages stay.

### While a ruler is captive

The adult heir governs as regent, or `PickRegent` chooses; the realm gets the regency modifiers plus "King in enemy
hands" (tax efficiency −0.05). Lords take a loyalty term "King in captivity" (−10), and rivals may move
(`succession_wars.md`). The aid feeds unrest through satisfaction (Scotland 1363, France 1358, unscripted). The
captor's war score gains +15. Death in captivity leads to the normal succession.

### Refusal and long captivity

A yearly review (`CaptivityReview`) applies these rules:

- While still at war with the prisoner's realm, the AI captor names no price for a ruler, heir, prince or commander
  with leadership of 7 or more (Henry V and Orléans; Charles V and Grailly).
- After the peace, the captor sets terms.

Targets: lords go free within months to two years; princes held for policy 7–25 years; kings 1–18 years.

### Shares and the crown's right

The realm type's `ransom_law` sets the shares:

- **`thirds`** (England-like): the captor's lord takes ⅓ and the crown ⅑.
- **`free`** (France-like): the captor keeps everything.
- **`sultan`**: great prisoners go to the ruler.

`BuyPrisonerCmd` lets the crown take a great prisoner from a lord's captor for compensation (AI: 30–50% of the
demand). Taking him without paying creates a grievance (Cornwall's prisoner Vendôme).

### Ransoming districts (patis)

A side holding a fortified province may levy patis on adjacent hostile provinces (`LevyPatisCmd`). A paying
province gives the holder 0.15 of its output a month and is spared that holder's raids and foraging; its owner loses
that much tax, its people lose satisfaction, and it goes on paying through truces (Brest). A province whose owner
can contest the garrison refuses, and is then raided. Unemployed companies demand a buy-off
(`BuyOffCmd`); the owner pays and the company leaves for 12 months (Siena paid 37 times).

## UI

Captivity in the character panel; a "The king is a prisoner" banner with payment options; a captor's dialog
(demand, refuse, sell to the crown, exchange); patis in the province panel.

## AI

- **Captor.** Sets the demand by formula, refuses great prisoners in wartime, and sells lords' prisoners to the
  crown for at least 40% of the demand.
- **Captive's realm.** Pays the third when the treasury, an aid and loans allow. Offers hostages: younger sons first,
  then the heirs of the least loyal lords. Stops paying when the burden exceeds 25% of revenue.
- **Patis.** Garrisons levy where the owner cannot contest. Owners pay when raids would cost more.

## Calibration targets

Rulers beaten in person: 20–35% killed, 20–35% taken. About 0.2 rulers captured per realm per century
**[unverified]**. Rulers' demands 2–3× revenue, 35–70% paid. Lesser ransoms after a great victory worth 0.5–2 years
of the winner's crown revenue. A garrison on patis costs its crown little.

## Implementation notes

**State.** `GameState.Captivities`, `NextCaptivityId`; `Captivity { Id, Prisoner, Kind, Holder, Captor, Lord,
Province, Day, Demand, Paid, NextDue, Instalment, Hostages, Status, Refused }`; `Country.RegencyReason` (None,
Minority, Captivity; keep `Minority` for old saves); `DeathCause.Executed = 6` (appended); `ProvinceState.PatisTo`,
`PatisRate`; `EventKind.RansomDue = 302`, `CaptivityReview = 303`; `DemographyStats.Captures`.

**Functions.** `CommanderFates` → `BattleFates`; `CannotCommand` ("is a prisoner"); `RulerModifiers` and
`PickRegent` (captivity regency, which `ComeOfAge` must not end); `Kill` closes the record; `EvaluatePeace` and
`ApplyPeace` (release term); `SiegeDay` and `Sack` capture garrisons; `Forage` skips patis payers; the monthly
economy pays aggregated ransoms. Commands: `SetRansomCmd`, `PayRansomCmd`, `BuyPrisonerCmd`, `LevyPatisCmd`,
`BuyOffCmd`.

**Performance.** A few dozen records on the event queue; patis monthly where set.

**Tests.** Capture rates over seeded battles; demand scales with revenue; regency starts on capture and ends on
release; death in captivity leads to succession; hostages stay on default; shares add up; patis stop raids and move
money; determinism and save/load.

## Open questions

Should lesser prisoners form a pool the crown can buy (Edward III)? Can lords depose a captive king (RD5)? Do
hostages die faster? Ottoman enslavement of commoners. Sterling values of the écu and the franc.
