# Orders and news: the court as a place, couriers and standing instructions (PLAN.md §5.6)

Status: design (RD5). Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/rule_and_information.md` §A.
Builds on characters, campaigning (seasons), the realm (seats, grip, loyalty terms) and armies by source. Last in
the Phase 6b order, because it changes how every other system is commanded.

## Goal

The ruler is a person in a place. Orders leave the court at the speed of a rider or a ship. News comes back the
same way. A distant army acts on its last instructions and its commander's judgement, and a distant place is seen as
it was when the last report left it. Kings governed by being seen, so where the court stands matters. The AI obeys
the same rules, and every delay is a travel time on the map.

## Model

### The court

- `Country.Court` is the province where the ruler is: the capital at the start. Commands leave from there and news
  arrives there.
- **The king with his army.** A ruler who commands an army carries the court with him. Orders to that army are
  immediate and orders home are slow, which is why kings going abroad left a keeper of the realm (lieutenants,
  below).
- **Moving the court** (`MoveCourtCmd`): the household travels at `court_km_per_day` (about 25 km a day).
- **Presence** (needs the realm):
  - The court counts as a crown seat for grip once it has stayed `court_settle_days` (7), fading over
    `court_fade_days` (60) after it leaves.
  - A lord whose seat is within `visit_days` (2) of a settled court gets "The king came to us (1342)",
    +`visit_loyalty` (10), fading over 5 years.
  - Five years into a reign, a lord never visited gets "Has not seen the king", up to −`neglect_loyalty` (8),
    larger with distance.
  - The household of `court_men` (about 500) eats where it stays, and long stays breed grievance (purveyance).
- **The capital** holds the treasury and archive: while the court is there, tax collection gets
  `capital_admin_bonus` (+5%). Stay where the machinery is, or ride out to be seen.

### Which commands travel

| Class | Commands | Version |
|---|---|---|
| At once | declare war; loans and budget; hiring or building in the court's province; anything aimed within `instant_days` (1 courier day) | v1 |
| To the target | army orders (`MoveArmy`, `SetStance`, `Split`, `Merge`, `Disband`, `AssignCommander`; the new commander also travels); `Recruit` in a province (a commission of array) | v1 |
| To the target | `Build` elsewhere; grants and confiscations (the writ, and the sheriff who enforces it); summons and objectives to lords; appointments (the appointee travels) | v2 |
| Both ways | diplomacy: an envoy carries the offer and brings back the answer | v2 |

### Delay

`CourierDays(country, province)` is a Dijkstra search from the court over land provinces and sea zones.
- **Land edge:** `NeighborDays × army_km_per_day / courier_km_per_day` (19/35 ≈ 0.54).
  - Season: half the army's mud and snow loss.
  - Enemy-controlled land: × `courier_hostile` (2).
  - Relay posts: realms with relays (Mamluk- and Ottoman-like types; a later reform elsewhere) ride
    `relay_km_per_day` (about 150) on their own land.
- **Sea:** boarding costs `port_wait_days` (2 in summer, 6 in winter). Sea edges cost
  `CenterDistance × km_per_pixel / ship_km_per_day` (about 60 a day, as in the disease system), ×
  `sea_winter_factor` (2) in the closed season.
- **Arrival:** today + `ceil(days)` to the target's province when sent, + 1 for an army on the move.
- **Express:** an option per order, about twice routine speed for `express_cost` per 100 km.
- **Scale:** a land province is about 72 km across. A courier crosses one in about 2 days and an army in about 4.
  An England-sized realm (about 30 provinces) is 5–10 courier days end to end.

### Standing instructions and discretion

Every army has an `Instruction`. Its commander carries it out on the spot, at once, with true local information:
he is there, and the ruler is not.
- **Hold** (default for player armies away from the court): stay. Fight attackers judged weaker, and fall back from
  stronger ones toward the nearest own fortress or the court.
- **March** (what a move order becomes): go there, then Hold.
- **Free hand** in an area (anchor and radius in days; default for AI armies): the existing AI operational logic,
  limited to the area.
- v2: Defend area, Raid area, Besiege.

**Judgement.** The commander sees the odds as `true ratio × exp(ε)`, with σ = `judgement_sigma × (10 −
leadership) / 5`. Bold and timid traits move his threshold for battle. Lords' contingents also weigh loyalty
("objectives, not orders", `armies.md`).

**Failed orders.** An order that arrives and cannot be carried out falls back to Hold and sends a report home.

### News

- Every message carries an **origin province**. The player learns of it on `Known = Day + CourierDays(player,
  origin)`.
  - Own commanders' and officials' reports ride at courier speed.
  - Foreign news comes with merchants at `rumour_speed` (0.7 of courier speed).
  - News of the court itself is immediate.
- Own armies **report** after a battle, a siege's end, arrival, or a failed order, and weekly.
- **The map** draws armies more than `fog_days` (3) from the court at their last reported position, with the
  report's age ("12d"). Own armies show a ghost of their estimated position along the ordered route.
- v2: occupation as of the last report.
- v2 **rumours**: with a small chance per battle or death, the first report is wrong (wrong winner, a death that did
  not happen) and a later report corrects it, at the research's rate.

### Lieutenants (v2)

`AppointLieutenantCmd(country, character, anchor, radiusDays)` makes a character a second court for an area.
- Orders inside the area start from him.
- He runs crown troops there with a free hand, under a policy the crown sets (defend, take a target, keep the
  peace), and summons the area's lords.
- His seat extends crown grip, and lords there take a term from him ("The lieutenant is my kinsman" or "my rival").
- He costs `lieutenant_pay`.
- Long tenure builds an affinity, and a lieutenant with a claim is a claimant (`succession_wars.md`).
- A **keeper of the realm** holds the home provinces while the king is abroad.
- Appointing or recalling one travels like any order.

## UI

- Top bar: "Court at Winchester", with a button to move it; the map marks the court.
- Ordering a distant army previews "Courier: 9 days (by sea from Portsmouth)".
- A pending order shows as a dashed line from the court, with a letter icon and its arrival date.
- Army panel: orders in transit, the standing instruction (a selector), "Last report 5 days ago".
- Message log: "12 May (news 23 May) ...", sorted by arrival. Optional pause when major news arrives.
- Map mode **Reach** (courier days from the court) beside the grip mode. Province tooltip: "Orders reach here in 7
  days; last report 9 days ago".

## AI

- The AI uses the same `Execute`, so its direct orders to distant armies travel too. The operational layer becomes
  the **commander's discretion**: it runs on the spot for armies on Free hand or Hold. The monthly strategic layer
  sets instructions (theatre anchor, radius, objective), and those travel.
- **No thrashing:**
  - An army has at most one instruction in transit.
  - The AI sends a new one only after a war, a peace or a lost battle, and only if the new objective beats the
    current one by `ai_retarget_margin` (25%).
  - Arriving orders older than the last one executed (`Army.OrderSeq`) are dropped.
- **Knowledge:** in v1 the strategic layer reads the true state, a known advantage. In v2 it uses only events
  `Known` from its own court.
- **The court:** in war the AI ruler joins the main army if he is a good commander (leadership 6 or more, healthy).
  In peace he tours low-loyalty lords within 10 days. Otherwise he stays at the capital. In v2 the AI appoints
  lieutenants beyond `lieutenant_days` (20) or across the sea.

## Scaling the effect

- Setting `orders_news`: **Off** (today's behaviour, for tests), **Orders only**, or **Orders and news** (default).
- `courier_speed_scale` (0.5–2) multiplies all speeds.
- Pause on major news.
- Console: `reach <country>`, `orders`.

## Minimal first version (v1)

1. `Country.Court`, the ruler moving with his army, `MoveCourtCmd`.
2. The courier field over land and sea, with seasons and hostile land.
3. Army commands travel: orders in transit are saved, and the arrival event runs today's `Do*` functions, falling
   back to Hold on failure.
4. The Hold and Free hand instructions. Player armies away from the court default to Hold.
5. Messages carry an origin and a known day. The log, toasts and auto-pause use the known day.
6. Other countries' armies beyond `fog_days` are drawn at their last report. Own armies stay exact, with the
   report's age shown.

Later: presence (v1b, once the realm merges), lieutenants, envoys, lords' summons, the AI knowledge filter,
relays, rumours.

## Calibration targets

From research §A, checked with `reach` dumps and headless runs:
- **Order times:**
  - capital to the edge of an England-sized realm: 5–12 days;
  - to a Gascony-like province over sea: 10–20;
  - to an Ireland-like one: 7–14;
  - Rome-like to London-like: about 30.
- **News:** a battle is known at its own court in 3–14 days and at distant courts in 3–8 weeks. Relay realms get
  official news 3–4 times faster.
- **Anti-thrash:** at most 1 instruction in transit per AI army on average, and fewer than 10% of orders
  superseded before arrival.

## Implementation notes

**State** (append-only; bump the save version):
- `Country`: `Court`, `CourtPath` (`List<int>`), `CourtProgress`, `CourtSince`.
- `Army`:
  - `Instruction` (`ArmyInstruction : byte { FreeHand, Hold, March }`), `InstructionAnchor`, `InstructionRadius`;
  - `OrderSeq` (the last executed);
  - `Reports`: a ring of at most 16 `ArmyReport { Day, Province, Men }`, appended on entering a province or
    fighting.
- `GameState`: `List<PendingOrder> Orders` and `NextOrderId`, with
  `PendingOrder { Id, Seq, Country, Command Cmd, Sent, Arrives, From, Army }`. Saving the command needs
  `[JsonPolymorphic]` and `[JsonDerivedType]` on `Command`.
- `Message` gains `Origin` and `Known`; it stays view-only and unsaved.
- Defines go in `common/defines/02_orders.json`. `EventKind.OrderArrives` (A = order id) needs a new block; claim it
  in the registry (5xx is disease).

**Functions to change:**
- `Commands.cs`:
  - `Execute(cmd)` computes `OrderDelay(cmd)`. With a delay it stores a `PendingOrder` and schedules
    `OrderArrives`; otherwise it calls `ExecuteNow(cmd)`, which is today's switch.
  - The AI's operational layer calls `ExecuteNow` for armies whose instruction allows discretion.
- `Simulation.Dispatch`: `OnOrderArrives(id)` drops stale orders, runs the rest, and reports failures.
- `Simulation.Tick`: `Run("court", MoveCourts)`, for courts on the road only.
- `Military.MoveArmies`: append reports; move the court with a ruler-led army.
- `Characters.Crown`: the court resets to the capital. An heir from abroad must travel there first.
- `Simulation.Post(kind, text, origin, countries)` computes `Known` from the player's field. `Main.CheckEvents`,
  `Main.NeedsAttention` and `MessageLog.Refresh` filter on it.
- `Ai.DailyUpdate`: `Operational` also runs player armies on Free hand; add Hold; strategic instructions with
  hysteresis.
- `MapOverlay` draws tokens from reports; `ArmyPanel` shows orders, the instruction and the report's age.
- Realm, after the merge: `GripRecompute` adds the settled court as a seat, and loyalty gets the visit terms.

**Deterministic and cheap:**
- The courier field is a derived, unsaved cache: one `float[]` per country, keyed by (court, month, war version)
  and computed lazily.
- Dijkstra is capped at `courier_max_days` (90), and its distances do not depend on how ties are broken.
- About 0.3 ms per field over about 4,000 nodes. v1 needs only the player's field and those of countries sending
  distant orders.
- Orders arrive through the event queue in (day, seq) order.
- Messages never touch the state, so observer hashes are unchanged.

**Tests:**
- An order to an army at the court runs at once. A distant one runs exactly on the computed day, and not before.
- Two orders run in sending order, and the later wins.
- A sea route beats a long land detour, and winter slows it.
- A ruler-led army carries the court.
- Orders in transit survive save and load with the same hash. Seeded runs match.
- A Hold army retreats from a stronger enemy.
- A message stays hidden, and auto-pause waits, until the known day.
- With `orders_news` Off, results equal a delay of zero.

## Open questions

- Own armies late on the map (realistic) or exact (playable)? Proposal: exact within `fog_days`, last report
  beyond.
- The AI knowledge filter in v1? Fairer, but a field per country.
- Couriers intercepted in enemy land, with captured letters revealing plans.
- Lords hearing news late: their reaction to a royal defeat could wait for news to reach their seat.
- Two courts at once: a queen or keeper at home while the king campaigns abroad.
