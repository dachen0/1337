# Battle and siege detail (PLAN.md §5.6)

Status: design (RD4). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/battle_siege_ransom.md`.
Builds on `Military.cs`, `Campaign.cs`, `armies.md` and commanders (`characters.md`). Capture is in `ransom.md`.

## Goal

Rare, decisive, one-day battles (the winner loses about 2%, the loser about 40%, mostly in the rout), where posture
and ground outweigh numbers; common sieges and raids (10–30 sieges a battle) that end in several ways; gunpowder that
spreads slowly. No scripts.

## Model

### Troop types and composition

Six types, with coefficients in `common/troop_types`. The values are starting points for tuning.

| type | examples | missile | shock | steady | armour (damage taken) | pursuit | escape |
|---|---|---|---|---|---|---|---|
| `men_at_arms` | knights, lances, armoured sipahis | 0 | 3.0 mounted / 1.5 on foot | 1.5 | 0.4 | 1.0 | 0.6 |
| `light_horse` | hobelars, jinetes, akıncı, Tatars | 0.3 | 1.0 | 0.5 | 1.0 | 2.5 | 0.8 |
| `archers` | longbow, crossbow, janissaries | 1.0 | 0.4 | 0.6 | 0.8 | 0.3 | 0.3 |
| `pike` | Swiss, Scots spears, Flemish militia | 0 | 1.5 | 2.0 (×1.5 vs horse) | 0.8 | 0.2 | 0.2 |
| `foot` | levies, militia, azaps | 0.2 | 0.5 | 0.4 | 1.2 | 0.3 | 0.3 |
| `guns` | field guns | 2.0 × GunLevel² | 0 | 0.3 | 1.0 | 0 | 0 |

An army carries a **mix**: the share of its men in each type. It is set at raising from `common/troop_mixes`, by
realm type, source and date (interpolated), and weighted by men on merge and split. Examples:

| source | men-at-arms | light horse | archers | foot |
|---|---|---|---|---|
| England-like crown and indentures, 1340 → 1415 | 0.35 → 0.2 | – | 0.55 → 0.75 | 0.1 → 0.05 |
| France-like lords; ordonnance companies after 1445 | 0.6; 0.35 | –; 0.3 | 0.15; 0.35 | 0.25; – |
| Ottoman-like household realms (archers = janissaries) | 0.3 | 0.35 | 0.1 | 0.25 |
| Hired companies | 0.5 | 0.1 | 0.4 | – |

Fragmented realms and towns field more foot and pike; Swiss-like cultures are 0.8 pike; Hussite-like armies can take
the `Fortified` posture anywhere (wagon forts).

### Whether a battle happens

Hostile armies in one province open a **standoff**, not a fight. Each day each side chooses **Attack**, **Hold**
(offer battle; after a day it is `Prepared`, with stakes and pits), **Withdraw**, or **Shelter** (a small force joins
the garrison of its own fortress there and must be besieged).

A battle starts only when one side attacks and the other holds, or when a withdrawing side is caught. The daily
catch chance is `clamp(0.15 + 0.5 × (pursuer's − fleeing side's light-horse share) + 0.25 if raiding or laden +
0.3 if over 10k men, 0.05, 0.9)`, and 1 if the fleeing side is cornered. A caught side fights in the `March`
posture. Two holding sides share the same supply, so hunger, an expiring term of service or a relief deadline forces
a choice, as at Agincourt and at Calais in 1347.

### Phases: one day, rout last

`BattleRound` becomes `BattleDay`, which runs 4 rounds. Rounds 1–2 count missiles only, rounds 3–4 add shock, and a
side breaks when its morale reaches zero.

A side's effective strength is `Σ_type men × (missile × M + shock × S)` × combat ability. M and S depend on:

- **The enemy's mix.** Damage taken is multiplied by the target's armour. Mounted shock is halved against pike and
  prepared archers, and doubled against foot in the `March` posture.
- **Posture.** `Prepared`: missile ×1.5, shock received ×0.6 (mounted ×0.4). `Fortified` (siege lines, wagons, gun
  park): shock received ×0.3, guns ×2. `March`: missile ×0.5, steadiness ×0.6.
- **Ground.** The terrain `defence` as now, plus a new terrain `cavalry` factor (forest 0.6, marsh 0.5, hills 0.7)
  and ×(1 − 0.4 × `SeasonMud`) on mounted shock.

The existing casualty and morale formulas take effective strengths in place of men. Morale damage is raised so that
about 90% of battles break on day 1. Unbroken sides may fight a second day or disengage (a draw).

**Rout.** The loser loses `R = 0.2 × (0.5 + winner's men-weighted pursuit) × barrier × dusk`, capped at 0.6: about
0.19 against an English-type army, 0.36 against an Ottoman-type one [calc]. `barrier` is 1.5 with a river or lake
behind the loser (geography layer G1); `dusk` is 0.6 for a break in the last round. R falls on the types in
proportion to `1 − escape`. Of routed men-at-arms, 30% are taken rather than killed (about 5% of the loser's men,
as in the research). None are taken under no quarter: a pike or militia army, or a `merciless` commander. Lesser
prisoners are aggregates (`ransom.md`).

**Commanders.** Each point of leadership above 5 also adds 0.1 to the `Prepared` bonus, cuts rout losses by 5% and
narrows the error in judging the odds. `rash` and `cautious` move the attack threshold. A commander killed or taken
in the shock rounds costs his side 30% of its morale (Talbot).

### Sieges

Fort levels run 0–4 (`FortLevel`, as now). A level-0 province passes to an occupier after 2 days with no siege. A
besieged place has:

- a **garrison** paid by its holder: castle 30, town 300, great city 3,000 men;
- **Breach** (0–1): `+= (mine_rate + guns × GunLevel × gun_breach) / wall_strength[level]` a day;
- **stores** (`SiegeStoreDays`, as now).

Each day the siege can end in one of six ways:

- **Terms.** Resolve combines relief prospects (friendly field armies within 20 days against the besiegers), stores,
  breach, the holder's loyalty and the townsmen's satisfaction. When it is low, the garrison offers to surrender on
  `TermsDay = today + 21` (7 when starving). If its side wins a battle there first, the terms lapse; otherwise the
  garrison marches out with its goods. This is the main source of relief battles.
- **Storm** (`AssaultCmd`). Success chance is `breach × min(1, besiegers / (8 × garrison))`, plus 0.05–0.1 for an
  escalade at level 1. A failed assault costs 5–15% of the assaulting men, a successful one 3–5%. After a storm,
  30–60% of the garrison is killed and the rest taken. A place that refused terms is **sacked**: plunder worth 3–6
  months of output, devastation +0.4, population −2 to −5%, and falls in satisfaction and loyalty.
- **Treachery**: a daily hazard of `0.0005 × (1 + holder's disloyalty + townsmen's dissatisfaction)`. **Starvation**:
  once stores are gone, resolve collapses (terms, or surrender at discretion). **Relief** and **abandonment**.

`SiegeProgress` stays for display (expected days left). Targets without guns: level 1 in 1–4 weeks, level 2 in 1–3
months, level 3 in 4–11 months; ends: terms 0.6, storm 0.12, treachery 0.06, relief 0.07, abandoned 0.15. The
current 20 + 60 days per level is too slow for level 1.

### Fortifications

Levels are buildings, built by lords with their own treasuries (D9): `walls` (level 1, 60 gold, 2 years), `towers`
(+170 gold, 3 years, Harlech) and `great_castle` (+250 gold, 5 years, Conwy); level 4 comes only from the scenario.
Garrisons cost about £0.5 per man a month (200 men ≈ 3 gold). The current `fortress` (80 gold for +2) is about 3× too
cheap.

### Gunpowder

`Country.GunLevel` (0–1) changes yearly by `dG = r × (1 − G) × (seed + mean of neighbours' G) × burgher output
share`. Tune `r` so the median country reaches about 0.1 by 1350, 0.4 by 1420 and 0.8 by 1460, with leaders about 25
years ahead. No dates are in the code; this is a stand-in for the later knowledge system.

`BuyGunsCmd` buys great guns (5 gold each plus 3 a month, **placeholder**). They slow the march (×0.8), drive the
breach, and in the field count by `GunLevel²`, mattering from the 1440s. A full train should cut level 2–3 sieges
2–3× from 1370 to 1450. `bastions` (GunLevel ≥ 0.9) doubles `wall_strength` against guns.

## UI

Standoff panel (mixes, posture, ground, odds with breakdown, catch chance); battle report by phase; siege panel
(garrison, stores, breach, resolve breakdown, terms countdown, assault chance); map badge for places on terms.

## AI

- **Fight or not.** Attack when `P(win) × stake − (1 − P) × loss` beats waiting. `P` is a logistic of the log
  strength ratio, with noise that narrows with leadership.
  - The stake rises for relieving a place on terms, defending the capital, a hungry army or an expiring service.
  - The loss rises when the ruler commands (capture risk) and for cautious realms and traits.
  - Against a prepared enemy this needs about 2:1, or about 1.3:1 for a rash commander. Withdraw when `P` < 0.35.
- **Relief.** Relieve a place on terms when `P` ≥ 0.45, and always for the capital.
- **Sieges.** Accept terms. Assault when the breach is at least 0.6 and the besiegers outnumber the garrison 8 to 1,
  or a relief army is near. Abandon when the expected days left exceed the supply, pay or service, or winter comes.
- **Guns.** Buy guns when GunLevel ≥ 0.3 and the enemy holds level-2 places.

## Calibration targets (headless, four seeds)

Major battles 0.1–0.4 per war-year per pair; at least 10 sieges a battle. Median losses: winners 2–5%, losers 30–50%,
at least 60% of it in the rout; at least 85% of battles last a day. Attackers of prepared positions lose 55–75%.
Siege lengths and end shares as above, cut 2–3× by guns. Attrition still kills more than battle.

## Implementation notes

**State to add.**
- `Army`: `double[] Mix`, `ArmyPosture Posture`, `int HoldDays`, `int Guns`, `BattleIntent Intent`.
- `Battle`: `BattlePhase Phase`, `int StandoffDays`, `double CapturedAttacker`, `double CapturedDefender`,
  `double RoutAttacker`, `double RoutDefender`.
- `ProvinceState`: `double Garrison`, `double Breach`, `int TermsDay = -1`, `int TermsBy = -1`, `int SackedDay`.
- `Country.GunLevel`.
- Data: `common/troop_types`, `common/troop_mixes`, `defines/02_battle.json`, terrain `cavalry`.
- Bump the save version; old armies get their realm's default mix when loaded.

**Functions to change.**
- `ProcessBattles` and `StartBattle` open the standoff; `BattleRound` becomes `BattleDay` (phases, rout, captures).
- `Retreat` is used after a rout; a new `Withdraw` handles an unbeaten march away.
- `ProcessSieges` becomes `SiegeDay` (hazards, terms, assault), plus a new `Sack`.
- `CommanderFates` becomes `BattleFates` (`ransom.md`).
- `CreateArmy`, `DoRecruit`, `DoMerge` and `DoSplit` handle the mix; `Ai.Operational` adds standoffs, relief and
  assaults.
- New commands: `SetPostureCmd`, `AssaultCmd`, `AcceptTermsCmd`, `BuyGunsCmd`.

**Performance.** Standoff choices run only where enemies share a province, siege hazards only for besieged places,
and gun diffusion once a year. This is small against the current 0.5 ms a day of AI.

**Tests.** A prepared 6,000 beats 15,000 mounted attackers in at least 60% of 200 seeds; pike beat horse; a caught
army loses more. The battle targets above hold over many seeded battles. A harness of 500 sieges per level matches
the siege targets, and guns shorten them. A relief won before `TermsDay` voids the terms; a sack applies plunder,
devastation and captures. Determinism, save/load, and a 100-year run within the targets.

## Open questions

Mix shares or typed regiments? Lesser castles as a per-province count of strongholds (slower occupation, a base for
patis)? Is a sack the commander's choice, and does no quarter follow religion (Nicopolis) or only traits? Naval relief
(`sea.md`) and river barriers (G1). What a gun train cost (DeVries).
