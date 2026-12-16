# Orders and news: the court as a place, couriers and standing instructions (PLAN.md §5.6)

Status: design (RD5). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/rule_and_information.md` §A.
Builds on characters, campaigning, the realm and armies by source.

## Goal

The ruler is a person in a place. Orders and news travel at the speed of a rider or a ship. A distant army acts on
its last instructions and its commander's judgement, and a distant place is seen as it was when the last report
left it. Where the court stands matters. The AI obeys the same rules.

## Model

### The court

`Country.Court` is the province where the ruler is; at the start, the capital.

- **With the army.** A ruler who commands an army carries the court with him. Orders to that army are immediate,
  and orders home are slow.
- **Moving.** `MoveCourtCmd` moves the household of about 500 people at `court_km_per_day` = 24 (Edward III
  averaged 15 miles a day with his baggage).
- **Presence** (needs the realm):
  - A court settled for 7 days is a crown seat for grip; the effect fades over 60 days after it leaves.
  - Lords whose seats lie within 2 courier days of it get "The king came to us (1342)": +10, fading over 5 years.
  - Five years into a reign, unvisited lords get "Has not seen the king": down to −8, more with distance.
  - The household eats where it stays, and long stays breed grievances.
- **The capital.** The treasury and archive stay there, so the capital gives +5% tax collection
  (`capital_admin_bonus`) while the court is present. The choice is the period's own: stay with the machinery, or
  ride out to be seen.

### Which commands travel

| Class | Commands | Version |
|---|---|---|
| At once | declare war; loans and budget; hiring or building in the court's province; anything within 1 courier day | v1 |
| To the target | army orders: `MoveArmy`, `SetStance`, `Split`, `Merge`, `Disband`, `AssignCommander` (the commander also travels); `Recruit` | v1 |
| To the target | `Build` elsewhere; grants and confiscations; lords' summons (plus 40 days' notice); appointments (the appointee travels) | v2 |
| Both ways | diplomacy by envoy | v2 |

### Delay

`CourierDays(country, province)` is a Dijkstra search from the court over land provinces and sea zones.

- **Land edges:** `NeighborDays × 19 / 35`, for a courier riding 35 km a day (the routine 20–25 miles).
  - Winter: ×1.25.
  - Enemy-controlled land: ×2.
  - Realms with a relay post (Mamluk- and Ottoman-like types; a later reform elsewhere) ride 160 km a day on their
    own land.
- **Sea:** boarding takes 3 days (up to 14 waiting for wind). Sea edges run at 60 km a day, ×2 in winter.
- **Arrival:** `ceil(days)`, plus 1 day for an army on the move.
- **Express:** an order can go by express rider at 66 km a day, for `express_cost` per 100 km.

A courier crosses a province (about 72 km) in 2 days, and an England-sized realm in 5–10.

### Standing instructions and discretion

Every army has an `Instruction`. Its commander carries it out on the spot, at once, with true local information.

- **Hold** (default for player armies away from the court): stay, fight weaker attackers, and fall back from
  stronger ones toward a fortress or the court.
- **March** (what a move order becomes): go to the target, then Hold.
- **Free hand** within an anchor and radius (default for AI armies): the existing AI operational logic, limited to
  the area. This was the period's norm: Grosmont in 1345 was told "if there is war, do the best you can".

A commander sees the odds as `true ratio × exp(ε)`, with σ = `judgement_sigma × (10 − leadership) / 5`. Bold and
timid traits shift his threshold, and lords' contingents also weigh loyalty (`armies.md`). An order that can no
longer be carried out falls back to Hold and reports home.

### News

Every message has an origin province, and the player learns of it on `Known = Day + CourierDays(player, origin) ×
f`:
- Own commanders' and officials' reports: f = 1.
- Foreign news: f = 1/0.8. Datini letters averaged about 28 km a day once waits are counted, and they carry a
  log-normal spread (σ 0.4), since the slowest letter took about 2.5 × the mean.
- News of the court itself is immediate.

The spread comes from a hash of (day, origin, kind), never from the simulation RNG, so news cannot change the
state. Own armies report after battles, sieges, arrivals and failed orders, and weekly.

On the map, armies more than `fog_days` (3) from the court appear at their last reported position, with its age.
Own armies also show a ghost of their estimated position. Rumours come in v2: some first reports are wrong and are
corrected later (no rate was found; start at 5%).

### Lieutenants (v2)

`AppointLieutenantCmd(country, character, anchor, radiusDays)` makes a second court for an area.
- Orders there start from him. He runs crown troops on a free hand under a crown policy (defend, take a target,
  keep the peace) and summons the area's lords.
- His seat extends crown grip. Local lords take a term from him: "The lieutenant is my kinsman", or "my rival".
- His pay runs into arrears, which become a grievance (the crown owed York £38,666).
- Tenures ran 2–4 years. A long tenure builds an affinity, and a lieutenant with a claim is a claimant
  (`succession_wars.md`).
- A keeper of the realm holds the home provinces while the king is abroad.

## UI

- **Top bar:** "Court at Winchester", with a move button.
- **Ordering a distant army:** a preview ("Courier: 9 days, by sea from Portsmouth"), then a dashed line with an
  arrival date.
- **Army panel:** orders in transit, an instruction selector, "Last report 5 days ago".
- **Message log:** "12 May (news 23 May) …", sorted by arrival, with an optional pause on major news.
- **Map mode Reach:** courier days from the court.

## AI

- The AI goes through the same `Execute`, so its direct orders to distant armies travel too.
- The **operational layer** becomes the commander's discretion: it runs on the spot for armies on Free hand or
  Hold. The monthly **strategic layer** sets instructions, and those travel.
- **No thrashing:**
  - at most one instruction in transit per army;
  - a new one only after a war, a peace or a lost battle, and only if it beats the current objective by 25%;
  - orders older than the last one executed (`Army.OrderSeq`) are dropped.
- **What the AI knows:** in v1 the true state (a known advantage); in v2 only events `Known` at its court.
- **The court:** in war a capable AI ruler (leadership 6 or more) joins the main army; in peace he tours
  low-loyalty lords within 10 days.

## Scaling the effect

Setting `orders_news`: Off (today's behaviour), Orders only, or Orders and news (the default). Also
`courier_speed_scale` (0.5–2), pause on major news, and the console commands `reach` and `orders`.

## Minimal first version (v1)

1. `Country.Court`, armies led by the ruler carry the court, and `MoveCourtCmd`.
2. The courier field over land and sea.
3. Army commands travel. Orders in transit are saved, and the arrival event runs today's `Do*` functions.
4. Hold and Free hand. Player armies away from the court default to Hold.
5. Messages carry an origin and a known day, which the log, toasts and auto-pause use.
6. Other countries' armies beyond `fog_days` are drawn at their last report.

Later: presence, lieutenants, envoys, summons, the AI knowledge filter, relays, rumours.

## Calibration targets

From `reach` dumps and headless runs:
- **Order times:**
  - capital to the edge of an England-sized realm: 5–12 days;
  - Gascony-like over the sea: about 11, plus up to 14 waiting;
  - Florence-like to Rome-like: about 9;
  - London-like to Florence-like: 35–55.
- **News of a battle:** 1–18 days to its own court (Edward I's death reached London in 4) and 1–3 months to
  distant ones (Constantinople's fall reached Venice in 31). Relay realms are 3–5 times faster.
- **Anti-thrash:** at most 1 instruction in transit per AI army, and fewer than 10% of orders superseded.

## Implementation notes

**State** (append-only; bump the save version):
- `Country`: `Court`, `CourtPath`, `CourtProgress`, `CourtSince`.
- `Army`:
  - `Instruction` (`ArmyInstruction : byte { FreeHand, Hold, March }`), `InstructionAnchor`, `InstructionRadius`;
  - `OrderSeq`;
  - `Reports`: a ring of at most 16 `{ Day, Province, Men }`.
- `GameState`: `Orders` (`List<PendingOrder>`) and `NextOrderId`, with
  `PendingOrder { Id, Seq, Country, Command Cmd, Sent, Arrives, Army }`. Saving the command needs
  `[JsonPolymorphic]` and `[JsonDerivedType]` on `Command`.
- `Message`: `Origin` and `Known` (it stays view-only and unsaved).
- Defines go in `common/defines/02_orders.json`. `EventKind.OrderArrives` needs a new block, claimed in the
  registry.

**Change:**
- `Commands.cs`: `Execute` computes `OrderDelay(cmd)`. With a delay it stores a `PendingOrder` and schedules
  `OrderArrives`; otherwise it calls `ExecuteNow`, which is today's switch. Operational AI calls `ExecuteNow` for
  armies with discretion.
- `Dispatch`: `OnOrderArrives` drops stale orders and reports failures.
- `Tick`: `Run("court", MoveCourts)`.
- `Military.MoveArmies`: append reports, and move the court with a ruler-led army.
- `Characters.Crown`: the heir travels to the capital.
- `Post(kind, text, origin, countries)` sets `Known`. `Main.CheckEvents`, `NeedsAttention` and
  `MessageLog.Refresh` filter on it.
- `Ai.DailyUpdate`: run `Operational` for player armies on Free hand, add Hold, and add hysteresis.
- `MapOverlay` and `ArmyPanel`: show reports and orders.
- The realm's `GripRecompute` adds the settled court as a seat.

**Deterministic and cheap:**
- The courier field is a derived, unsaved `float[]` per country, keyed by (court, month, war version).
- It is computed lazily, with Dijkstra capped at 90 days; its distances do not depend on tie-breaking.
- About 0.3 ms per field. v1 needs only the player's field and those of countries sending distant orders.
- Orders arrive through the event queue in (day, seq) order.
- Messages never touch the state, so observer hashes do not change.

**Tests:**
- Orders: at the court they run at once; distant ones run exactly on the computed day; they arrive in sending
  order and the later wins.
- Routes: sea beats a long detour, and winter slows it.
- A ruler-led army carries the court.
- Save and load with orders in transit gives the same hash.
- A Hold army retreats from a stronger enemy.
- Messages and auto-pause wait for the known day.
- With the setting Off, results equal zero delay.

## Open questions

- Own armies on the map: late or exact? Proposal: exact within `fog_days`.
- The AI knowledge filter in v1?
- Intercepted couriers and captured letters.
- Lords hearing news late, so their reaction to a defeat waits for it to reach their seat.
- A keeper at home while the king campaigns abroad: two courts.
