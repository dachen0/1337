# Popular risings (PLAN.md §5.6)

Status: design. Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/wages_rents_risings.md` §8. Builds on
wages (servile burden, wage law, welfare ratio), harvests, campaigning (`Devastation`), finance (taxes, debasement),
the realm (holder, grip, loyalty), armies and characters (minority, captivity).

## Goal

Risings come from conditions, not dates:
- a province's **unrest** is a sum of named causes;
- above a threshold a rising may break out;
- it spreads where neighbours share the grievance and raises a band;
- holders and crown suppress, grant or pardon;
- the outcome leaves lasting marks.

History calibrates the rates: Cohn's revolts went from 3 a year to 8–10 after 1348; rural risings lasted weeks; most
were crushed or faded; grants under duress were usually revoked.

## Model

### 1. Unrest (0–100, per province, monthly)

Each term is a tooltip line; the sum is clamped.

| Cause | Points | Evidence |
|---|---|---|
| Discontent | 60 × max(0, 0.55 − satisfaction of the commons) | satisfaction already holds culture, religion, unemployment, hunger, living standard |
| New tax | 25 × max(0, ln(tax per head / 5-year average)); ×1.5 for a head tax | 1377–81, France 1382 |
| Wage law | 100 × wages withheld / income | 1351–81 |
| Servile dues | 100 × servile burden / income × (0.25 + labour scarcity) | 1381, remences |
| Lord's reaction | +10 under Reaction; +15 if Bind raised serfdom within 10 years | |
| Debasement | 50 × silver removed in the last 5 years | Transylvania 1437, Cairo 1412 |
| Excluded guilds | 25 × burgher share, where guilds have no voice (towns design) | Ciompi |
| Devastation | 30 × `Devastation` | |
| Failed defence | +15 if enemies ravaged or held this province or a neighbour in the last year while the realm lost battles | Poitiers 1356 → 1358 |
| Weak crown | +10 minority; +15 ruler captive; +5 ruler abroad at war | Cohn: weak kingship |
| Rising next door | +20 next to a rising; +10 realm-wide for 2 years after a grant | Rouen → Paris 1382 |
| Anger | memory; decays 5% a year | broken promises, massacres |
| Fear | −memory; decays 15% a year | reprisals |
| Garrison | −10 with the holder's troops present; −5 for a castle | |
| Courts | −5 × crown grip | English courts as a safety valve |

Examples [calc]:
- **England 1380:** head tax at twice the usual burden (26), wage law (10), servile dues (5), minority (10), raids
  (5), discontent (5). That is 61, realm-wide.
- **France 1358:** devastation (15), failed defence (15), captive king (15), war taxes (10), discontent (5). That is
  60.

### 2. Outbreak

- Where U ≥ 50, the monthly chance is 0.01 × ((U − 50)/10)², capped at 0.25. That is 1% at 60, 4% at 70 and 9% at 80.
- Rolls go in province order on the state RNG, only for provinces over the threshold.
- The rising's **demands** are its top grantable causes: the tax, the wage law, servile dues, reaction, the coin, the
  guilds.

### 3. What a rising is

`Rising`: id, origin, realm risen against, member provinces (sorted), start day, demands and grants (flags), band,
commune flag, status, and tallies (peak men, killed, executed, manors burned).

- **Dues refused.** Members pay no rent, tithe or tax (`Division` returns 0 for those flows).
- **Band.** An `Army` with `Rising = id`.
  - It is owned by the realm it rose against but is hostile to it and its allies.
  - Men = members' population × (2% + 1% per 10 points above 50), at most 8%. The 1381 county bands were a few
    thousand each.
  - Rural bands fight at half morale and half damage; town militias at 0.8.
  - Bands cannot besiege forts, but they enter towns whose burghers have risen.
- **Commune.** Where burghers are at least 30% of a member province's people, the rising takes the town's government.
  Communes last months or years (Ghent 1379–85, the Ciompi 1378–82).

### 4. Course (`EventKind.RisingStep`, every 2 days)

- **Spread.** Each neighbour joins with chance 1 − exp(−0.3 × max(0, (U_q + 20 − 50)/20)), halved across borders:
  about 10 km a day. Realm-wide causes such as a tax let a rising run far; local causes such as devastation keep it
  local.
- **Action.**
  - **Lordly causes:** the band marches on the holder's seat nearby (rebels struck 15–20 km from home). It plunders
    `plunder_months` of the holder's rent, may damage a building, burns the court rolls (serfdom −0.15), and may kill
    members of the holder's house who are present.
  - **Crown causes:** the band marches on the capital if it is within 10 days, and presents its demands there.
  - **Urban causes:** it seizes the town hall.
- **Dispersal.** 30% of the men a month: ×2 in harvest months, ×0.5 while marching, ×0.1 in a commune, +30% after a
  lost battle.
- **End.**
  - Faded: the band is under 200 men and no member is over the threshold.
  - Crushed: the band is destroyed.
  - Granted: the demands are met.

### 5. Answers

The player answers for the crown and its domain; the lord AI answers on its lands; the crown may intervene anywhere.
Commands: `AnswerRisingCmd`, `ReprisalCmd`, `RevokeGrantCmd`.

**Suppress:** with ordinary troops. Lords back it readily. After a victory, choose the reprisal:

| Reprisal | Effect |
|---|---|
| Mercy | Fear +10, Anger +5 |
| Hang the leaders | dozens executed; Fear +25, Anger +10 |
| Harsh (the counter-Jacquerie) | 1–3% of members' commons killed; devastation +0.3; a fine of a year's rent; Fear +40, Anger +30; serfdom +0.05 where Bind is allowed (Hungary 1514) |

**Grant** demands. Each removes its cause:
- abolish the tax (levying it again within 20 years counts as a broken promise);
- repeal the wage law;
- free the villeins (serfdom −0.3);
- remit a year's tax;
- restore the coin;
- admit the guilds.

A full grant disperses the band at 50% a week. Effects: Anger −10; realm-wide contagion +10 for 2 years (it worked);
lords who lose serfs or rent −10 loyalty.

**Revoke**, within 2 years, once the band has gone: the imposition returns, with Anger +30 in member provinces and +10
realm-wide. The charters of 1381 lasted 18 days.

**Pardon** (general remission): dispersal ×2, Anger −10, and remission fees to the crown (a Jacquerie pardon cost up to
100 days' pay).

**Wait:** bands melt at the harvest, but spread meanwhile.

**Lords' loyalty:** +5 when the crown helps clear their lands; −10 if their manors burn for more than 30 days with no
help.

### 6. Lasting effects

A rising leaves behind:
- Fear and Anger;
- lower serfdom (records burned, villeins freed);
- banned taxes;
- deaths and devastation;
- fines;
- plundered lords and slain nobles;
- chronicle entries.

Nothing schedules a sequel; later risings come from the same sums.

## UI

- **Province panel:** unrest with its breakdown, the monthly chance, and a warning from 40.
- **Map mode:** unrest, with risings outlined.
- **Rising panel:** members, band, demands with the cost of granting each, and answer buttons that preview unrest,
  revenue and lords' loyalty.
- **Messages:** outbreak, spread, arrival at the capital, end.

## AI

The holder or crown scores each answer and shows its reasons:
- **Suppress:** troops nearby against the band's strength and distance, and the devastation it causes.
- **Grant:** each demand's cost (10 years of revenue, lords' loyalty) against the dues lost while the rising lasts and
  the risk that it spreads.
- **Revoke:** when the grant is valuable and Fear is high.
- **Reprisal:** by traits and the lords' demands.

Rulers avoid head taxes while unrest is high.

## Calibration targets (plausibility harness)

| Target | Value | Source |
|---|---|---|
| All risings | about 0.1 per million people a year before a great plague; 0.25–0.35 in the 50 years after | Cohn [calc; population unverified] |
| Major risings (≥ 3 provinces or 5,000 men) | 1–3 per large realm per century; after plagues and in war-tax crises; fewer under strong crowns | case list |
| Duration | one rural province: days to 2 weeks; several: 2–7 weeks; communes: months to years | 1358, 1381, Ghent |
| Spread and size | about 10 km a day; peak band 2–8% of members | 1381, Jacquerie |
| Endings | most crushed or faded within 2 months; grants mostly revoked within weeks | 1381, Cade; Guadalupe 1486 the exception |
| Battles | rebels lose 10–30% of the band; winners few | Cassel: 3,185 against 17 knights |
| Executions | dozens per rising, up to about 1,500 | 1381 |

## Implementation notes

**State** (appended, saved):

| Where | Fields |
|---|---|
| `ProvinceState` | `Unrest`, `Fear`, `Anger`, `TaxPerHeadAvg`, `Rising` (−1), `LastRisingDay` |
| `GameState` | `Risings`, `NextRisingId`, `RisingHistory` (compact records for the chronicle and the harness) |
| `Army` | `Rising` (−1) |
| `Country` | `BannedTaxes` (kind, until) |

Event kind 700: `RisingStep` (A = rising id). Check the registry for collisions.

**Code:**
- New `sim/Systems/Unrest.cs`: `Unrest(p, Breakdown?)`; `MonthlyUnrest()` computes unrest, decays memories and rolls
  outbreaks.
- New `sim/Systems/Risings.cs`: start, step, answers, reprisals, band AI.
- `Military.cs`: a `Hostile(a, b)` test replaces `AtWar(owner, owner)` in battles and province checks; rebel combat
  quality; no sieges by bands.
- `Wages.Division`: dues are refused in rising provinces.
- Realm: the loyalty terms above, and lords' answers in `LordThink`.

**Cost.** Unrest is computed monthly from cached values, about 4k provinces × 15 terms. Rolls happen only over the
threshold. The few active risings step every 2 days and look only at border neighbours.

**Tests:**
1. Breakdown lines sum to the unrest value.
2. No outbreak below 50 in 10,000 province-months; about 9% a month at a forced 80.
3. Spread reaches only neighbours over the threshold, and is halved across borders.
4. Members pay no dues until the end.
5. Dispersal doubles at harvest; a commune persists.
6. A grant removes its cause and ends the rising; re-levying a banned tax adds Anger.
7. Reprisals apply the table above.
8. Determinism; save/load mid-rising.

## Open questions

- Should unrest be per class? Town and country rose separately, and sometimes together.
- Captains as characters (gentry, clergy, officials) who can be pardoned or executed?
- When does a disloyal lord or pretender take over a rising (Navarre 1358, Cade 1450, Bedreddin 1416)?
- Heresy and leagues of towns will add causes later.
- Is revoking a grant costly enough to stop the player farming grants?
