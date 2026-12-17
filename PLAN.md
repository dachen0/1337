# Project 1337 — Ruling through others

> A real-time-with-pause grand strategy game spanning 1337 to 1737. See §6 for the original MVP milestones,
> [a peace negotiated through the court](docs/design/court.md) and [why a ruler would take a place](docs/design/conquest.md)
> for the proposed next experiments.

---

## 0. Summary

- **What:** A real-time-with-pause grand strategy game. You are the ruler of one country on a map split into
  many provinces, over centuries. For most of the game the crown commands little directly: lords raise the
  armies, own most of the economy and decide whether to follow you to war. You rule by bargaining, rewarding
  and slowly building a state that can give orders.
- **How:** Keep the **pure simulation core** (plain C#, deterministic, runs headless, unit-tested) separate
  from the **presentation layer** (Godot 4: map rendering, UI, input). Put all content in data files.
- **Design test.** Who stands to gain, who can actually deliver, what have they heard and what else could they
  do? If a rule changes someone's behaviour, we should be able to answer those questions for them.
- **Biggest risk.** Scope. Prove one whole bargain, from an offer to the first payment or breach, before
  extending the same machinery to other kinds of business.

---

## 1. Vision and pillars

1. **The powerless sovereign.** You play a ruler whose power is borrowed. At the start the
   crown commands only its own lands, troops and hired companies. Lords decide whether there is a war, whether
   they join and how they fight; they build the castles and own most of the economy; and the crown's laws reach
   only as far as lords enforce them. The arc of a campaign is whether the crown buys, builds or bargains its
   way to command, shares power, or loses it. Conquest changes who the lords answer to, not who the lords are.
   How weak a ruler is depends on the realm and the date, not on a switch called absolutism (see the nuances
   in §5.1). See D9–D11, §5.1 and §5.2.
2. **Setting and start date.** Earth in 1337 and a generated world for comparison (§6, Phase 6c).
3. **Campaign length.** About four centuries. The same rules must explain how power can grow or disperse (§5.9).
4. **Explainability.** Every number in the UI can be hovered to see where it comes from (§3.5). For a report,
   show the source, date and uncertainty. A councillor's estimate can be understandable and wrong (§7).
5. **Rule through others.** Fixed pillar: *until the crown
   builds the means to command, the player asks, bargains and rewards instead of ordering, and every refusal
   comes with its reasons.*
6. **History before fun.** Fixed pillar: *when historical realism and fun conflict, realism wins.* A ruler
   has only the power that rulers of that realm and time had, even when that frustrates the player. Playtests
   check that the player can see why things happen (pillar 4) and that the results are plausible (§9), not
   whether they are enjoyable.
7. **Systems, not scripts.** Fixed pillar: *what happens comes out of rules acting on the state (people, land,
   money, disease, loyalty, distance), not out of event chains, missions or scripted historical events.* Data
   defines rules and rates, not storylines. History calibrates the rates (how often lords defected, how fast
   plague spread, how long kings lived); it does not decide that a particular thing happens in a particular
   year. A player's or a lord's choices are decisions with costs and reasons, not branches of a story.
8. **Structures first; people at the joints.** Fixed pillar: *what happens is decided mainly by slow, shared
   things (numbers of people and how much land they have, who owns what, prices and wages, accumulated practice,
   distance, the interests of groups), not by the will or talent of great men.* A ruler, a general or an
   inventor matters through the position they hold, and at moments when the structure is in balance: a death
   without an heir, a minority, a lost battle. **How much one person matters is itself a variable**: it is large
   where rule is personal and small where offices, records, assemblies and standing forces carry on regardless,
   so it shrinks in some realms over the four centuries and not in others. The player is not a great man either:
   the player speaks for a crown across generations, and works by shifting structures (who holds what, what is
   chartered, funded, taxed and tolerated) and by choosing at the joints. See §5.8.

---

## 2. Decisions to make first

| #  | Decision | Recommendation | Why / trade-off |
|----|----------|----------------|-----------------|
| D1 | Engine and language | **Godot 4 (.NET build) + C#** | Godot's UI system copes with the genre's many panels, tables and tooltips. C# is fast enough for the sim if it is written data-oriented. You already have the .NET 8 SDK; Godot is a free download. *Alternative:* Rust + Bevy (you have Rust): faster, but the UI tooling is much weaker and the engine API still changes often. *Alternative:* TypeScript + WebGL: easy to share, lower performance ceiling. |
| D2 | Setting | **Earth in 1337 and a generated world.** | Run the same rules on both to separate the effects of starting conditions from the effects of a rule. |
| D3 | Map scale | Prototype ~200 provinces → MVP region 300–800 → full game 3,000–10,000 | Subdividing a holding on the map should leave its rights, resources and diplomatic consequences intact. |
| D4 | Multiplayer | **No multiplayer in v1, but keep the sim deterministic** | Lockstep multiplayer needs bit-exact determinism, which in practice means **fixed-point math** in the sim. If multiplayer is "maybe someday", use a `Fixed` number type from day one, because it is very hard to retrofit. If it is "never", `double` plus same-machine determinism tests is enough. |
| D5 | Population model | **Pop groups + jobs.** Pop groups per location, keyed by (class, culture, religion). The land and the buildings on it offer jobs for particular classes, pops fill those jobs, and output comes from filled jobs, not from headcount. | The deepest option: unemployment, labour shortages and class conflict come out of the rules instead of being scripted. It is also the heaviest system in the game, so build it in steps: jobs at fixed prices first (Phase 3), wages and building ownership with the estates (Phase 6), market prices last (Phase 7). Keep groups aggregated (5–20 per location) and job matching simple (the best-paying jobs fill first; no individual workers). |
| D6 | Art direction | **Stylized 2D "paper map"** (parchment, ink borders, painted terrain) | A solo developer can make it and it looks distinctive. A realistic 3D terrain globe is a large art and tech investment. |
| D7 | Modding | **Yes, data-driven from day one** | It costs almost nothing early and enforces a clean content/code split. |
| D8 | Team | Solo? Contract an artist or composer later? | This changes how much of the art and audio budget is placeholder. |
| D9 | Who builds and who fights | **Every building has an owner: the Crown (the player), a lord (D10), the church or a town.** The player builds only on crown land. Owners keep their buildings' profits and reinvest them through the same `BuildBuilding` command. **Armies are assembled, not recruited:** lords' levies and retinues, companies hired under contract, and troops from the crown's own lands. A **standing army** is a later reform that needs money and state capacity. **Castles** belong to whoever built them: privileges decide whether lords may build them, and the crown can license, seize or demolish them. The player steers the rest with taxes, laws, charters, privileges and patronage. | Matches the period: the state took a small share of output (in England roughly 2–3% of national income in peacetime and 4–6% in war before 1688, about 9% by the 1710s) and spent most of it on war, debt and patronage, not on building. Lords, the church, towns, merchants and peasants did most of the building, and lords' men and hired contractors did much of the fighting; state-paid standing armies mostly date from the later 1600s. It also stops the player micromanaging every mill and castle. Indirect control will frustrate some players, which is accepted (pillar 6), but the levers must be visible (pillar 4). The crown's share can grow or shrink over the campaign (§5.1). Use your own names for the estates and levers (§11). |
| D10 | Local authority | **Represent whoever can deliver or withhold resources.** A lord has holdings, a house, culture, religion, treasury, retinue, castles and privileges. In other arrangements the key party may be a town, a household or a body of officials (§5.9). | Keep minor gentry aggregated. Give a person or group a separate decision when it controls something at stake. A change of ruler can leave local power intact. |
| D11 | What the player commands | **Only what the crown holds or pays for:** crown lands, crown troops, hired companies, and later a standing army and royal officials. Everything else is asked for: lords' backing for a war, their contingents and how they fight, consent to new taxes, and enforcement of laws on their lands. Command is bought over the campaign as the state grows (§5.1). | Matches the period: in much of Europe lords expected a say in war and taxes, limited their service, fought private wars and led their own contingents. Some players will find this frustrating; that is accepted (pillar 6). The player still needs ways to persuade (grant, pay, marry, appoint, threaten), and lords' decisions must be readable, with warnings before refusals (pillar 4). Prototype it early (Phase 4b). Vary it by realm (nuances in §5.1): some rulers, such as the Ottoman sultan with household troops and centrally assigned land grants, start much stronger. |

---

## 3. Technical architecture

### 3.1 Repository layout

```
/sim            C# class library: the whole game simulation. NO Godot references.
/sim.tests      xUnit: unit tests + determinism + long headless soak runs
/game           Godot project: map rendering, UI, input, audio. References /sim.
/tools          Python scripts: map pipeline (bitmap → adjacency/centroids/etc.), data validators
/data           Moddable content: map images, provinces, countries, goods, buildings, laws, events
/docs           Design docs per system (one short doc per system before building it)
```

### 3.2 Simulation and presentation split

- The **sim** owns all game state and changes it only by processing **commands** (`DeclareWar`,
  `MoveArmy`, `BuildBuilding`…) at tick boundaries. The player and the AI send the **same commands**.
  This gives you AI/player symmetry, replays, easy debugging and a path to multiplayer.
- The **view** reads the state and listens to **sim events** (`BattleEnded`, `ProvinceOwnerChanged`)
  to update the map and UI. It never changes sim state directly.
- The sim runs on the main thread at first, but keep it pure so it can move to a worker thread later.

### 3.3 Time and ticks

- One **daily tick** handles movement, battles, sieges and construction progress.
- A **monthly pulse** handles the economy, pop growth and AI strategy. Spread the AI across days
  (`countryId % 30`) so no single day is heavy.
- A **yearly pulse** handles slow things such as tech spread and demographics.
- Five speeds plus pause. Speed sets ticks per second, and the top speed runs as fast as the CPU allows.

### 3.4 Data model

- Store entities as **integer IDs into flat arrays** (`Location[]`, `Country[]`, `Lord[]`, `Army[]`, `PopGroup[]`, `Building[]`),
  not as object graphs. This is cache-friendly and makes save/load easy.
- No Godot `Node` per province. The map is one mesh and one shader (§4).
- Iterate in a **stable order** (no `Dictionary` iteration in sim logic) and use **one seeded RNG**
  per sim. This is required for determinism.

### 3.5 Modifiers and explanations

Keep accounts of money, people, rights and commitments in the systems that own them. A lord withholding
dues changes what the treasury receives. Charging the crown again through a country-wide penalty would count
the loss twice. Use modifiers for changes to a rate, such as the effect of terrain on travel time.

- **Modifier types**: id, additive or multiplicative, display format (`+10%`, `+0.5`).
- **Sources**: building, law, ruler trait, terrain, event, estate privilege…
- **Scopes**: country, location (and later character, army).
- Totals are cached and recalculated when something marks them dirty.
- **Each computed value can return its breakdown.** The UI tooltips need this
  (the "explainability" pillar).

### 3.6 Content and scripting

- Content goes in text data files (YAML or JSON5; pick one). Load it all at startup and run a
  **validator** that checks references, so a typo in a building id fails loudly.
- **No event chains** (pillar 7). Things that happen (a death, a revolt, an outbreak, a refusal) are outcomes of
  systems with rates and reasons, scheduled on the simulation's event queue. **Decisions** are actions with
  conditions, costs and effects that anyone can take (player, AI ruler, lord) through the command interface;
  define them in data with a small fixed set of conditions and effects implemented in C#. Grow that into a
  mini-DSL only when the content needs it.

### 3.7 Save and load

- Build it in **Phase 2**, not at the end. Serialize the sim state only (the view rebuilds itself).
- Put a version number in the save format from the first save.

### 3.8 Modules, declared access and a checked schedule (owner's direction, 17 December; measured and designed: `docs/design/architecture.md`; stage 0 in force)

The owner's direction: with complexity up, a central store and scheduler in which each unit of work declares the
state it depends on, a graph built from the declarations and asserted free of circular dependencies (the harvest
relies on the weather, which is a source), and modules in general so the code does not bloat.

**What the measurement found** (a Roslyn analyser over every step, checked against a run-time recorder that found
no saved-state change the analyser had missed; `tools/Deps`, tables in `docs/design/architecture_graph/`):

- **Each tick is one cycle.** A day's 16 steps form one strongly connected set of 15, a month's 36 one of 35, a
  year's 42 one of 40, and it holds counting quantities only. The economy and war are feedback loops. The
  hand-written order is what cuts the cycle, at 96 places a day and 650 a year where a step reads what a later
  step writes: a lag nobody wrote down (56 of 61 on a month's first day have no comment). So the order cannot be
  derived from reads and writes; the coordinator's first answer to the owner was wrong on this.
- **Cascades reach everything.** A death, a command, a war, a peace, an annexation, a succession or an item of
  business runs inline and reaches about 1,000 of 1,708 saved fields; 23 of 66 steps and handlers reach one.
  Locks by declared access would lock everything until cascades are deferred.
- **The coupling is in the one class.** One partial class in 247 files holds 189 caches, 226 scratch buffers and
  228 stamps, none saved; 12 lazy initialisers write saved state from up to 45 steps; 27 switches' off-branches sit
  in other systems' files; coin is held twice when the ledger is on.
- **Weather is a source for its physics** and sits in the cycle only because its records read harvests and people.
- **A column store is not where the time is:** field layout is 1 ms of a 42 ms pass on the globe; checking each
  access against a declaration doubles a loop's cost, checking once a step costs nothing.

**The design adopted:**

- **The order is declared as data and checked at start,** not derived: a step that reads what a later step writes
  declares the lag ("reads last month's prices"); two steps that write one module's state are ordered; the ordering
  is acyclic. Lags are declared at module grain. The schedule is built once when modules load and used from then
  on.
- **A module** is a class that owns its state types and exposes queries and commands; the analyser holds the
  boundary now, separate assemblies later for leaves. A switch is a module present or absent, and its off-behaviour
  lives behind its own interface, not in fourteen other files.
- **Cascades become commands applied at fixed sync points,** one at a time, deaths first. Each changes results and
  is its own approved re-pin. Only then do access sets on queued events (the part that works like Solana) pay.
- **The store stays today's object tables, under three rules:** one writer per group of fields; every field saved
  or declared derived; caches invalidated by module versions. Lazy initialisers move to start and load.
- **Conservation:** transfer interfaces and a residual test for each conserved family (coin today; grain, people,
  beasts and land to follow), the money rule made general.
- **Random draws keyed** by seed, module, purpose, entity and day: new code now, old code one module at a time in
  re-pin windows.
- **Parallelism** where each worker writes its own row and reads neighbours' last values, in fixed chunks.
- **Deleted, not only wrapped:** the second copy of coin, one of the two growth models, the lazy initialisers, most
  stamps, duplicate helpers, the off-mods of systems that become permanent.

**Stages.** 0, done: the analyser and a lock on every step's access (`deps check`, 28 seconds, run before every
merge; a new cross-system read or write, lag, cascade or random stream fails until recorded). 1: the schedule as a
table with declarations and the start-up checks, same calls in the same order. 2: climate as the first module.
3: declared derived values and a save-and-load lockstep test per module. 4: money as the first hub, after the
wealth branches merge, then markets. 5: the rest, leaves first. Stages 0 to 5 move no hash. 6: the changes of
results, each approved on its own (cascades deferred, keyed streams for old code, parallel steps, deletions).
A module is never moved while another branch edits its files.

**Stages 1 and 2 as built (17 December, evening; no hash moved).** The tick is a table, `sim/Schedule.cs`: a line
a step (name, phase, module, what runs it, any stated before or after) and a line an event kind. Before the first
tick a plan is built once and checked: every step and handler declared once; stated orders agree with the list;
two writers of one module ordered by data or by a stated constraint; every lag declared and every declared lag
real. What each step reads, writes and draws is measured by the analyser and written to a generated file, with the
owners' words on each lag kept by hand. Climate is the first module: what it reads of the game is one block of
forwarders, its step is split in three, and its save-and-load lockstep test is the pattern the next module
copies. Of 1,070 lags at module grain 301 are read and meant, one is suspect (a lapsed peace mission closes a
month late) and one unknown (armies at sea read yesterday's command of the zone); the rest wait for their owners,
who now word the lags their steps read as part of each stage. On the owner's question whether a step should carry
its own declaration in code and lock what it names, the recommendation is not yet: measured access changes
whenever a callee does, so a hand-written declaration would be edited by every branch in the one file all of them
touch, and mods are data only; splitting the generated file by module gives the same locality. The owner may
overrule. Next: climate first in the month (the one change of result so far, a re-pin), then stage 3 on the
modules no branch is in.

**The owner's decisions, with the coordinator's defaults until overruled:** declared and checked order (yes);
lags at module grain reviewed at merges (yes); cascades deferred after stage 4 (yes, re-pins); keyed streams for
new code now (yes); no column store (agreed); which of each pair of competing models stays (ledger or treasury
arithmetic, family or the net growth rate, bands or the market's own coin) decided when each system's last stage
merges.

---

## 4. Map: pipeline and rendering

**Source data**
- `provinces.png`: each province has a unique flat RGB color (no anti-aliasing).
- `provinces.yaml`: color → id, name, terrain, climate, resource, etc.
- Optional: heightmap, terrain/biome texture, rivers layer, sea zones in the same bitmap.

**Preprocessing (`/tools`, Python)**
- Check that every color is defined, every definition is used, and there are no stray pixels.
- Compute **adjacency** (including straits and sea crossings), **centroids**, pixel area, bounding
  boxes, and coastal flags.
- Export a compact **province ID texture** (index encoded in RG channels) plus a binary/JSON graph file.

**Rendering (Godot shader)**
- Sample the ID texture (nearest filtering) → province index → look up the color in a small
  **palette texture** (one texel per province).
- **Changing map mode = rewriting the palette texture**, which is cheap at any map size. Planned map
  modes: political, terrain, economy, culture, religion, diplomatic, grip (§5.2).
- **Borders:** compare neighbouring texels' IDs (and owners) in the shader. Smoother borders (via a
  distance field) can come later as polish.
- **Selection and hover:** pass the province id as a shader uniform.
- **Picking:** on click, convert screen → map pixel, then read the ID from the CPU-side copy. No physics needed.
- Later: terrain at close zoom and flat political colors at far zoom, country name labels curved to
  fit their territory, fog of war, unit tokens at centroids.

**Content tooling:** drawing thousands of provinces by hand is slow. Use the test map until the
systems are solid. Use public-domain geography (e.g. Natural Earth coastlines/rivers) as a base and
draw your own province borders on top. Never use another game's map files.

---

## 5. Game systems: MVP and later

| System | MVP (playable loop) | Later depth |
|--------|---------------------|-------------|
| **Geography** | Provinces, terrain, adjacency, sea zones | Location → province → area → region hierarchy, rivers, straits, climate/winter |
| **Countries** | Owner, capital, treasury, manpower, color | Government types, laws, ruler and heir characters, dynasties |
| **Economy** | Output from filled jobs at fixed goods prices, taxes as a share of output, army upkeep, buildings | Building ownership and estate investment (D9), wages, **goods and markets** (supply/demand prices), trade routes, building chains, inflation/loans |
| **Population** | Pop groups (class/culture/religion) with growth; **jobs v1**: land and building jobs per class, unemployment | Wages and living standards, needs, satisfaction, migration toward jobs, assimilation/conversion |
| **Authority** | – | **Grip** (§5.2): how firmly each location's holder runs it, spreading from the holder's seats and slowed by terrain; it scales what the holder collects and raises there, and lords' compliance decides what reaches the crown. Unrest, rebels; laws reach lords' lands only as far as lords enforce them (D11) |
| **Social classes** | – | Estates with power, satisfaction and their own treasuries; estates own and build buildings (D9); privileges as trade-offs. The nobility is made of individual lords (D10); the church and towns stay aggregated |
| **Lords** | – | Lords as entities (D10): holdings, privileges, loyalty, levies, castles, defection, conquest that keeps local lords (§5.1) |
| **Military** | Recruit armies, move (A* on the province graph), battles (dice + modifiers), sieges, occupation | Unit types, generals, attrition, supply, navies and naval combat; lords' levies and retinues, hired companies, a standing army as a reform (D9); lords' contingents take objectives, not orders (D11) |
| **War and peace** | Declare war, war score, peace treaty (take provinces, pay gold) | Before war, distinguish whether an objective can be taken, kept and made worthwhile; compare annexation with tribute, access, client rule and raids (§5.11). At peace, each party compares the terms it can secure with another season or a truce, and local holders decide what they will deliver (§5.10). |
| **Diplomacy** | – | Claims, marriages, trade, homage and guarantees give particular parties a stake. Allies have to agree on an aim and what each will contribute (§5.10). |
| **Religion and culture** | Tag on each location (for map modes) | Tolerance, conversion, cultural acceptance, religious events |
| **Progress** | – | Tech/advancements, innovations spreading geographically |
| **Narrative** | – | No scripted events or missions (pillar 7). Stories come from the systems: successions, feuds, revolts, plague, bankruptcy. Decisions are open actions with costs and reasons |
| **Society** | – | Who owns land, extends credit, holds office and consents to taxation changes through grants, debts, inheritance and repeated practice (§5.8). |
| **AI** | Recruit, declare war on weaker neighbours, move armies, sue for peace, balance the budget | Rulers set priorities. Councillors propose terms, bargain within instructions and answer for the result. The same rules govern every court (§7). |
| **Characters** | Rulers, heirs, families and houses; birth, marriage, death at period rates; succession by law; regency; skills and traits with visible effects; commanders (§5.3) | Lords' heads and their families (D10), marriages as diplomacy, claims and pretenders, education, court offices |
| **Disease** | – | Epidemics that spread between places along routes and with armies, endemic disease, plague recurrences that hit the young; deaths fall on pops and characters (§5.4) |
| **Campaigning** | – | Supply, attrition, desertion and camp disease, seasons and winter, devastation from foraging and raids (§5.5) |

### 5.1 Crown and lords (design sketch)

Historical baseline: until the late 1600s most rulers governed through local lords. The game stresses how
little a ruler could command (pillars 5 and 6), with these nuances:

- **It varies by realm.** The weak sovereign fits France, the Empire, Poland-Lithuania and much of the Latin
  West. England's crown was relatively strong for the West but still had to bargain with Parliament for money.
  The Ottoman sultan started far stronger, with household troops and land grants that were his to assign and
  not hereditary in principle. Machiavelli drew this contrast himself (*The Prince*, ch. 4): the King of France
  among barons who have their own subjects, the sultan among servants.
- **Rulers had real rights but little reach.** War and peace, justice, coinage and appointments were royal
  rights in principle. What rulers lacked was the means to carry them out without the lords, towns and local
  officials who did the work.
- **Control grew by degrees, long before absolutism.** Crowns bought command one piece at a time: armies
  raised by contract (England in the 1300s), standing paid companies (France from 1445), royal officials and
  royal castles.
- **Absolutism co-opted lords rather than removing them.** Nobles became officers, officials and courtiers and
  kept their local power: French colonels often owned their regiments, and Prussian landowners became officers
  while keeping their serfs.
- **The trend ran both ways.** Poland-Lithuania's magnates grew stronger, the German princes won the right to
  make foreign alliances in 1648, and Ottoman provincial notables gained power in the 1700s.

**Start from local government, not a country template.** In the historical world, every land province resolves a
dated starting arrangement for possession, dues and taxes, courts, consent, forts and service, religious jurisdiction
and market privileges. Most records cover a historical region or lordship and apply to its provinces; a province
override handles a palatinate, chartered town, bishopric, march, governorate or other exception. Country-level realm
types are fallbacks for facts the research has not yet supplied and for generated worlds, not the source of an
England-like, France-like or Ottoman-like bonus.

The history data materialises the ordinary systems at new game: named lords and office bodies, collection rows,
assemblies, courts, privileges, garrisons and obligations. It does not leave a saved `LocalGovernmentType`. Each
record carries its date, sources and confidence, and the generator reports how many provinces use a researched local
record, an inferred regional record or a realm default. Unknown detail remains visibly inferred instead of acquiring
false precision.

- **Holdings.** Every location is held by the crown (its domain) or by a lord. The holder owns most buildings
  there, collects local dues and raises troops there. The crown gets what the lord's privileges oblige them to pay,
  as far as the lord complies (§5.2).
- **Privileges** are per lord, with country-wide defaults set by laws: raise troops, build castles, collect
  taxes, hold courts, mint coin, conduct their own diplomacy. Granting one buys loyalty; revoking one costs
  loyalty and may provoke a revolt.
- **Loyalty** summarises a relationship. For each demand, ask what the lord owes, what it would cost to
  comply and who could enforce or improve the terms. A lord may remit dues faithfully, refuse service
  overseas and defend a neighbour's succession claim, all in the same year (§7).
- **Betrayal.** A disloyal lord can refuse the levy, hold back in battle, open a castle's gates, defect to an
  invader with their lands, back a pretender or revolt. Each is an event with reasons, and the player gets
  warning signs first.
- **A change of liege.** A lord whose seat changes hands may submit on terms, resist or flee. Confirming the
  holder preserves local collection and may concede rights the crown wanted. Replacing the holder requires
  someone who can take over and a way to meet their costs. Keep a record of whose rights were displaced (§5.10).
- **Conquest is not incorporation.** A peace can change a title's holder or liege without changing its local
  holders, courts, assembly, collectors, register, privileges, debts, church settlement or military obligations.
  Those continue until a term or a later bargain changes each one. Military occupation alone supplies none of them.
- **War needs backing.** Declaring war is a proposal to the realm. Each lord scores it (gain, plunder,
  grievances against the target, distance, risk), and their support decides how many contingents come and how
  soon. Some realms also need an assembly's consent. The crown can go to war without backing, but then only
  with its own troops and hired companies.
- **Lords make their own wars.** Lords raid and feud with neighbours, foreign or domestic. The crown can stop
  them, ignore them or join in, and a border lord's raid can drag the whole realm into war.
- **Objectives, not orders.** The player commands crown troops and hired companies directly. Lords'
  contingents are given objectives (besiege this, defend that, raid there) with incentives such as land,
  plunder or pay, and each lord decides whether to follow, pursue its own goal or go home. Service is limited:
  contingents leave when their time is up unless paid to stay. Every regiment records its source, so a lord who
  defects takes their men along.
- **Hired companies** are paid monthly and desert, plunder or change sides when unpaid.
- **Policy reach.** Laws apply on crown land as far as the crown's grip reaches (§5.2), and only partly on
  lords' lands, depending on their loyalty and privileges. In some realms new taxes need an assembly's
  consent, bought with privileges.
- **Homage.** Specify the lands and obligations covered. A ruler can owe service for a duchy while retaining
  an independent crown. Tribute, investiture, succession, consent to taxation and the right to make alliances can
  each have different terms. Ceremonial hierarchy or tribute alone does not make a crown a vassal (§5.9).
- **Crown tools for centralising:** grow the domain (a house dies out, lands confiscated after a revolt,
  purchase, marriage), royal officials, courts and royal castles (which extend crown grip, §5.2), contracts
  with captains, crown-paid troops, a standing army, licensing or demolishing castles, and drawing lords into
  the officer corps and the court. Each step moves something from asking to ordering, and costs lords' goodwill.
- **Scale:** lords stay coarse (roughly 5–40 per country), and their AI runs monthly and staggered (§3.3).

### 5.2 Grip: how firmly places are held (design sketch)

How much a ruler gets from a place depends on two separate questions, and the game keeps them apart:

1. **How firmly does the holder run the place?** Geography and local conditions decide this: **grip**.
2. **How much does the holder pass up to the crown?** The relationship decides this: **obligation** and
   **compliance**.

Delegating to a local lord was one answer to the first question: a ruler could not run a valley weeks away, so a
lord who lived there did, and kept most of what it yielded. Modelling only loyalty would lose that, and with it a
choice at the centre of the hook: rule a place directly or grant it to a lord.

- **Grip** is a value from 0 to 1 per location and belongs to whoever holds it: the crown, a lord, and later a
  town or the church. It spreads from the holder's **seats**: a lord's castle or residence; the crown's capital,
  royal castles and officials' seats. The cost of the way there uses terrain `movement_cost`; rivers, roads and
  sea links make it cheaper later. Local modifiers then apply: a castle in the location, unrest, war damage, and
  whether the holder shares the people's culture and religion. A lord with compact lands has strong grip. A
  magnate with scattered lands, or the crown in a distant province, has weak grip.
- **Obligation** is what a lord owes, set by privileges: a share of dues, a levy, castle service. **Compliance**
  is how much of it they actually deliver.
- **Who gets what.** On crown land the crown collects `output × crown grip`. On a lord's land the lord collects
  `output × lord grip`; the crown gets `output × lord grip × owed share × compliance`, and the rest goes to the
  lord's treasury (D9). Troops follow the same pattern, with the levy in place of dues.
- **Dues and levies comply differently.** Compliance with dues follows loyalty and privileges and is fairly
  steady. Compliance with the levy follows the war-backing score (§5.1), because lords judged each war on its
  merits: feudal service often had limits on length and on service abroad, and in 1297 the earls of Norfolk and
  Hereford refused to serve in Gascony.
- **Rule directly or grant.** A location's tooltip shows both: what the crown gets holding it and what it would
  get through a given lord (dues, levy, loyalty from the grant). A distant conquest held directly yields little
  because crown grip there is weak; granted, it yields a smaller share of a larger take, plus troops and
  goodwill.
- **Royal officials** are not holders: land under an office is crown land, and the officials are a body
  (appointed, salaried, not hereditary) whose seats extend crown grip and who keep a part of what they collect.
  What they keep depends on oversight (which falls with courier days from the court), on their terms and on rules
  that keep them from their home ground; a few great offices are held by named persons (`state.md`,
  `bureaucracy.md`). They comply better than lords but cost money and can be corrupt. Officials and royal castles
  are how the crown's own grip grows: centralising means building crown capacity, not only keeping lords loyal.
- **Distance from the crown to a lord's seat** affects the lord's loyalty and how fast the crown can enforce or
  punish, not the lord's own grip. If both loyalty and the crown's take fall with distance, border lords are hit
  twice. Decide whether that is intended (border lords were often semi-independent) and tune it in observer
  games.
- **Grip drives more than money and troops:** unrest and revolt risk, how fully a law applies (policy reach,
  §5.1), construction speed, conversion and assimilation, banditry, and how quickly a conquest is really held.
- **Later inputs:** seasons and winter, roads, surveys (only assessed wealth can be taxed), and how far the
  local economy runs on coin.
- **Implementation.** Search outward from each holder's seats over the adjacency graph, capped at a distance,
  monthly and only when something changed; 5–40 lords per country with 1–3 seats each keeps it cheap. Call it
  `Grip` in code, not control: `ProvinceState.Controller` already means military occupation. It adds one
  multiplier and one split step to the existing tax, production and manpower functions, and each step shows in
  the breakdown tooltip.

### 5.3 Characters (design: `docs/design/characters.md`)

Rulers, heirs, lords' heads and their families are people with birth dates, spouses, children, skills and traits.
They die at the rates of the period's elite (a life table by age and sex, maternal deaths, violent deaths in
battle), marry within their religion, and pass on crowns and lordships by each realm's law. Houses die out in the
male line at historical rates, which drives escheat, contested successions and new dynasties without any script.
Younger children may enter the church, which keeps the number of tracked people bounded. Life events run on the
simulation's event queue (a character is visited on its birthday), so thousands of characters cost little.

The three skills are a placeholder. §5.12 and `docs/design/persons.md` say what replaces them: one hidden aptitude,
knowledge by field gained from a person's career, ties that store facts, and a second, light tier of persons.

### 5.4 Disease (round one built; round two built 17 December, its findings below)

Plague, and the endemic diseases of camps and towns, are systems: an outbreak has a state per place (susceptible,
infected, recovered shares of the population), spreads along land routes, sea links and with armies, and is
seasonal. A great pandemic arrives from outside the known world with a small yearly chance, so its date is not
fixed but it is likely within the first decades (the Black Death reached Europe in 1347; the rates, not the date,
come from history). Recurrences hit those born since the last wave (the 1361 "children's plague"). Deaths fall on
pop groups and characters (the elite died less often than the poor), leaving labour shortages that the jobs economy
feels. Only infected places are simulated, on the event queue.

**What the account found** (`docs/reviews/population_diagnosis.md`). Over 400 years the world does not recover: the
generated world falls to under a fifth of its 1337 people and western Europe on the Earth map to a tenth or less,
where history shows a trough about a century after the first wave and 1.2 to 1.4 times the 1337 numbers by 1737. A
population account that counts every change by cause, and six runs with one switch changed each, put the causes in
this order. No single one closes the gap, so none is to be tuned to the population figure; each is fitted to its
own evidence and the population is read afterwards.

1. **The plague never tapers** (80–96% of counted deaths). Three causes, each a system of its own:
   - *Who can catch it* is refilled by a fixed waning of immunity, so 82–95% of people are susceptible again at each
     later outbreak. It should be refilled by births and newcomers, which is what makes a recurrence a children's
     plague and makes its toll fall where few have been born since the last one.
   - *How hard it strikes* follows the terrain's settled density, fixed at the start, so an emptied country suffers
     as a full one does. It should follow how many live there now and how they live: crowding, poverty, towns.
   - *Where it comes from again* is a constant rate from the map's edge. It should follow contact with the places
     where the disease persists (reservoirs, and the ports that trade with them), and meet quarantine, lazarettos and
     cordons as practices (§5.7) that ports and then states adopt at a cost to their trade. History's count of
     outbreaks collapses after about 1670; the simulation's does not.
2. **Births do not answer to anything** (2.4 per 1,000 a year at any density, against 7 to 9 in England's ordinary
   years). Wages that rise when land per hand rises, then marriage and births that answer to wages and holdings
   (wages and rents, then family, §5.6 and §5.9).
3. **An empty land starves as often as a full one.** Land in use that answers to people, and a wider margin over
   need where land is plentiful (land and settlement; harvests).
4. **Towns neither kill nor draw** (no urban penalty, no migration: towns, with wages).
5. **Food that would pay to carry does not come** (markets and the sea carrying in volume).
6. **War kills almost no one** (armies by source and campaigning carrying war's toll to the people).

Each round reports the same account and the same one-switch runs, so that what a mechanism is worth is measured
and not assumed.

**Round two as built (17 December; `docs/design/disease.md`).** The three causes under item 1 are systems now: who can
catch it is refilled by births and newcomers, how hard it strikes follows who lives there now, and it returns by
contact with the places where it persists and meets quarantine as a practice. On one seed of the generated world
the people stand at half their 1337 number a century on (a quarter without the round) and still fall to under a
third by 1737. What is left, by the round's own evidence: later plague still takes 6 to 7 per 1,000 a year against
about 2.5, and the intervals between returns are not reproduced, because a province is too coarse a unit for an
outbreak (towns and villages within it: land and settlement's next stage); controls are barely adopted; and items 2
to 6 above are untouched by it. Next in the chain, in order: what output is made of (§5.15, stage P1 under way),
household formation answering to land and wages (family), then towns. On the whole Earth one more: ships must carry
sickness only where ships sail (under way), or an ocean is no barrier.

**Ships and roads as built (17 December).** Sickness now crosses water only where sea trade goes, and overland it
travels the routes that loads take, arriving after the days on the road. Nothing crossed an ocean. But on the whole
Earth the pandemic starts on the steppe and does not leave Central Asia in thirty years, and the measurement says
why: a struck province throws sickness across a border nearly every year, and the receiving province refuses it,
because its crowding is its people divided by its whole area. In desert and steppe people live in oases and towns.
So the coarse unit named above is now the next step in its own right: town and country within a province, each
with its own people and crowding, roads and ships arriving at the town (under way).

**Town and country as built (17 December, on; save format 16).** A province is two parts for an outbreak, the town
at a town's crowding and the country over the land its people use. The pandemic now leaves the steppe: on the
whole Earth it arrives in January 1346 and in two years reaches four fifths of the provinces, killing 143 million,
39% of the land's people, towns harder than country; on the generated world the rows out of range are 73 with it
and 73 without. What it shows is that the old refusal by thin country was the only brake. The sweep is three times
too fast (eight kilometres a day overland against one to four), returns come every seven to twelve years in every
century, the long-run rate is three times the evidence, and it strikes India, South-East Asia and Africa south of
the Sahara as hard as Europe, which the sources do not support. These are one fault: the sickness passes from
person to person limited only by who is left to catch it. This one had carriers. Next (under way): what carries a
disease as data on it, a carrier's stock by part of a province that follows stores and housing, has a season by
climate and travels with named loads; who adopted quarantine and why the model's courts do not. No fitted number
is to be re-fitted to the dates.

**The carrier as built (17 December, off; save format 17; mod `disease_carrier_on`).** A disease's data may name a
carrier: a stock in each town and countryside that what feeds it caps, that grows and stops with the month's
temperature of the place (Krauer and others 2021), dies of its own sickness, recovers over about a decade (Keeling
and Gilligan 2000) and travels with named loads; people catch the sickness from the carriers of their part of a
province and not from one another. On the globe it does what the crowd could not: the sweep takes years, not
months, Africa south of the Sahara and South-East Asia are nearly spared, and the first wave takes a fifth of the
world's people where it took two fifths. It is off because of what four seeds of the generated world show with it
on: the first wave never reaches half the people and kills a quarter of those it does, 14% in all against the 35
to 60% of the evidence; a place's wave is over in under three months; the sickness is back every three to six
years; and seventeen measures that stood within the evidence leave it, the wages and rents after the plague among
them. China and India are still struck as Europe is, and eight of its values have no source. Read as systems, not
as numbers to move, this points at four things, which the next stage (under way) is to measure before it builds:
the stock is counted for a place where the household that lives over its own grain is the unit, so a village
meets fewer carriers than a city; spread among the carriers takes no account of how many are left, so a spent
stock carries a new epizootic at once, where a threshold of density would give the years between returns without
a gate; one carrier is doing the work of two routes that the literature keeps apart, a rodent stock that is slow
and persists, and a vector that lives on people (Dean and others 2018), fast, whose numbers follow clothing worn
day and night, cold, crowding and want, which may be the reason of climate and dress that spares hot lowlands,
with the lungs as a third route in the cold; and a wave ends when the weather closes with the stock unspent. A
burden of vermin on people would be one state shared by every disease that uses it, camp fever among them, and
fed by armies, sieges and dearth, which is where war and famine would meet disease by mechanism.

**The window as a season, and seeds that take (17 December, evening; still off).** Stage 7 measured before it
built. One of the four readings fell: the stock is spent when a local wave ends, so the quick returns are not a
stock left over. Two things were built behind the carrier's switch: the temperature window read as a season of
the place's own year, and an introduction that takes with probability 1 − 1/R where it lands, so that most seeds
into a place below threshold die out. With both, the toll among those reached is 26 to 29% (towns 45 to 48%, the
country 25 to 27%), a local wave lasts 5.8 months, the front moves 5.1 km a day, returns come every 15 to 17
years and the long-run toll is 4.6 to 4.8 per thousand a year against about 2.5; 155 rows stand within the
evidence against 167 with it off, so it stays off. What fails is the next stage's work (under way): a wave ends
in autumn and nothing resumes in spring, where the record has epidemics of two seasons with a winter lull;
villages are struck too lightly against the manorial evidence of a third to a half; and an epidemic cannot last
longer in a larger town without a structure within the place. *Coordinator's addition:* sickness should travel
with what is carried and in its measure. Carriage between markets is being built from what carries (§5.15), and
grain is the cargo that carries the rodent and its flea. One record of traffic on a link (what moved, in what,
when), written by carriage and by the states' grain flows and read by disease, by news and by war, would replace
the three separate notions of a link that disease, the markets and the known world now keep.

### 5.5 Campaigning (sketch)

Disease and desertion killed more soldiers than battle did. Each place can feed a number of men that depends on its
people and the season; armies above it, in enemy land or in winter lose men to hunger, disease and desertion, and
leave the place devastated (lower output for months or years). Raiding is a deliberate way to make war (the
chevauchée): devastation hurts the enemy's revenue and its lords' loyalty. Contingents and unpaid companies desert
faster. Sieges in winter are costly.

### 5.6 Realism expansion: the systems that make the period (sketches)

The game runs about 400 years, from 1337 to c. 1737, so every system must hold from the late-medieval world to the
early-modern one (research for 1500–1737 is under way). Added while building, under pillars 6 and 7. Each is a system with rates taken from research
(`docs/research/`), a design note (`docs/design/`) and a row in the plausibility report (`docs/plausibility.md`).
None has scripted events. The test for each: does it produce the period's patterns on its own, at about the
historical rate, in a headless run?

**The chain to watch.** The best check that the systems fit together is the half-century after the plague, which
must happen without a script: plague kills a third or more (§5.4) → labour is scarce → wages rise and rents fall
(wages and rents below) → lords' incomes are squeezed and the crown's tax base shrinks while war costs do not
(crown finance) → lords and crown try to hold wages down and tax by head, with assemblies' consent or without
(assemblies) → risings where the squeeze, a lost war and a new tax meet (popular risings). If a run shows this
arc in some realms and not in others, for reasons the tooltips can name, the simulation is doing its job.

| System | What it models | Depends on | Status |
|---|---|---|---|
| **Harvests, food and famine** | Yearly weather correlated over regions; yields, stores, food prices that rise faster than the shortfall, famine deaths, relief by trade | jobs | merged; climate from the geography layers |
| **Crown finance** | The household and court as standing costs; loans priced by creditworthiness; default that ruins lenders; debasement with its later price | jobs | merged |
| **Diplomacy with reasons** | Opinion with named terms, alliances that may not be honoured, war aims, truces, peace by terms, claims by blood; coalitions as an outcome | characters | merged; round two building (standing disputes with truces inside long wars) |
| **Wages, rents and the land–labour ratio** (jobs v2) | Output divided between workers, landholder, church and crown by how scarce land and labour are; wage laws, serfdom and flight; living standards drive satisfaction and births | jobs, harvests | design `wages.md`; building |
| **Orders and news travel** | The court is a place and the ruler a person in it. Orders reach armies and lords, and news reaches the player, at the speed of a rider or a ship. Distant armies act on standing instructions. Applies to the AI too | characters, realm | design `orders_news.md`; built after armies by source |
| **Contested succession and civil war** | Claims with strength; lords back claimants by interest; minors and weak kings invite usurpers; depositions; pretenders abroad as tools of rivals | realm, armies by source | design `succession_wars.md`; building, with the aims of lords' risings (liberties, the crown, independence from the edge) |
| **Capture and ransom** | Nobles are taken rather than killed where they can pay; a captured king costs years of revenue and forces taxes; ransom shapes battle behaviour | characters, finance | design `ransom.md`; built after battles |
| **The church** | Bishops and abbeys as landholders that do not inherit: who appoints them (crown, chapter, pope) is contested; tithe; clerical taxes by consent; interdict; schism as rival obediences | realm | design `church.md`; building |
| **Towns and leagues** | Towns as holders with charters: liberties trade revenue for loyalty and credit; leagues of towns make war and blockade; towns as population sinks | realm, finance | design `towns.md`; building |
| **Assemblies and consent** | War taxes need a grant; assemblies bargain (conditions, redress); frequent meetings build tax capacity over generations | realm, finance | design `assemblies.md`; building |
| **Popular risings** | Unrest per place with named causes (tax, wage laws, dearth, devastation, lost wars, debasement); risings spread to neighbours, raise bands, and are put down or bought off | wages, harvests | design `risings.md`; building |
| **The sea** | Fleets from arrested merchant ships and galleys; transport capacity; sea supply; blockade, piracy and coastal raids; naval battle | campaigning, diplomacy | design `sea.md`, building |
| **Markets and trade** | Goods with supply, demand and stocks per market; carriage costs by land, river and sea; tolls and staples; merchants as burghers' jobs | harvests | merged (two rounds: prices that answer the harvest; speed and trade volume still open) |
| **Battle and siege detail** | Troop types and their match-ups, ground, the rout as the killing time; sieges by storm, starvation, mine or treachery; gunpowder arriving slowly | campaigning | design `battles.md`, building |
| **Geography layers** | Climate by latitude and height, rivers (movement, trade, town sites), harbours, passes; added as data over the existing provinces | – | merged (rivers, passes, harbours, climate) |
| **Movements of belief** | Heresy and reform spread through towns, universities and courts like an epidemic of ideas; rulers tolerate, co-opt or burn; conversion and assimilation at slow rates | church, towns | design `belief.md`; built after the church and know-how |
| **Know-how** (tech progression, §5.7) | Practices whose depth in each place grows by doing, feeds other practices and moves with people; products are bought before the skill takes root; named advances are thresholds, not inventions; side effects run through the other systems | jobs | design `technique.md`; built, being merged |
| **Chronicle and ledger** | The game writes down what the systems did (a chronicle per realm, graphs over time), so the story is visible without scripts | – | merged |

### 5.7 Know-how: tech progression as practice, not inventions (design: `docs/design/technique.md`)

There is no tech tree, no research points, and no single invention that appears in one town and spreads outwards.
The cannon shows why that picture is wrong: guns were a curiosity in many places from the 1320s, were bought
and hired with their gunners long before most realms could make them, improved in small steps over 150 years
(hooped iron bombards, corned powder, cast bronze, trunnions and carriages, iron shot) in many workshops at once,
and drew on bell founding, mining and powder making, each of which they changed in turn. So the unit of progress
here is a **practice**, and what improves is its **depth** in each place.

- **Practices** are bodies of working knowledge: founding, ironworking, powder and gunnery, shipbuilding,
  navigation, mining, milling and machines, cloth, building and fortification, husbandry, book-keeping and
  credit, letters and learning, administration, medicine. Each place has a depth in each, carried by its
  practitioners (a part of its craftsmen, sailors, miners, clerks). At the start of 1337 depths differ by region
  as they did (cloth in Flanders and Tuscany, mining in the Ore Mountains, ships in the Italian ports and the
  Hanse).
- **Depth grows by doing.** Work done in a practice deepens it, with diminishing returns: war and sieges
  exercise gunnery and founding, sea trade exercises shipbuilding, building exercises masonry, a busy chancery
  exercises administration. Places that specialise pull ahead. Scarce labour (after a plague) rewards machines,
  so milling and mechanics deepen faster where wages are high.
- **Practices feed each other.** Founding serves bells and guns alike; mining, pumps and bellows share
  mechanics; print needs metal punches, presses, paper and ink before it can happen at all. How far one practice
  can go in a place is capped by the depth of those it leans on, so advances come from **combinations** that are
  locally ripe and in demand, often in several places in the same generation.
- **Using is not making.** The products travel faster than the skill: guns, ships, clocks and books are bought,
  and masters are hired, well before the know-how takes root. What an army or fleet is equipped with depends on
  what its paymaster can make or buy and afford. The know-how itself moves with people: apprentices, journeymen,
  hired masters, refugees and the expelled, and by imitation between neighbours and enemies. Catching up to a
  neighbour is much easier than pushing the frontier.
- **Depth can be lost** when practitioners die, flee or lose their market (plague, sack, expulsion, a guild
  closed against newcomers, a ruler's ban).
- **Side effects are the point.** Deeper practice changes the systems it touches rather than adding a bonus:
  guns need copper, tin, saltpetre and charcoal (mines, forests, royal powder works), cost what only crowns and
  great towns can pay (crown finance), and make old walls worthless, which shifts power from lords to whoever
  owns a siege train (grip, loyalty) until fortification answers at ruinous cost. Print multiplies books, which
  deepens letters, speeds administration and news, and carries heresy. Better ships cut carriage costs and move
  the trade routes. Over four centuries this is how the powerless sovereign of 1337 can become, in some realms and
  not others, the fiscal-military state of 1737.
- **Named advances** (corned powder, movable type, the full-rigged ship, the angle bastion, double entry, the
  flintlock) are recognised when a place's practices cross the thresholds that make them possible. They unlock new
  buildings, jobs, troop types and ships there, and are written in the chronicle. They are descriptions of where
  a place has got to, so they can arise independently, at different dates in different games.
- **What a ruler can do**: buy abroad, hire and settle foreign masters, found a university or an arsenal, grant
  privileges and patents, break or back a guild, forbid a practice, tolerate or expel the minorities who carry
  one. Lords and towns do the same. Every action shows its expected effect and whom it angers.
- **What the player sees**: a map mode for any practice (depth by place, and where masters are moving), each
  place's and realm's practices with reasons for their growth or decline, the capabilities they give (what your
  arsenals can cast, what your yards can build, what you must buy), and the chronicle.
- **Calibration**: against the measured histories of real practices over 1337–1737 (gunnery and siege
  outcomes, print output by town and decade, ship sizes and freight costs, mine output, mill counts, literacy,
  army size against population), in headless runs over several seeds.

### 5.8 Structures first: what follows from pillar 8 (design: `docs/design/structures.md`)

Strategy games usually make the country a single will with a talented or untalented head, and progress a list of
discoveries. That is easy to build and it is the great-man view of history. This game takes the other view where
the evidence supports it, and keeps people where they did matter.

- **Pressures, with reasons.** Each realm and region carries a few slow measures that the player can see and that
  drive behaviour: people against land (and so wages, rents and food prices); the nobility's numbers against the
  incomes and offices available to them; the crown's obligations against its revenue; the towns' trade against
  the tolls and wars that choke it. Trouble is the sum of these, not a dice roll: when wages fall, younger sons
  multiply and the crown cannot pay, lords turn on each other and on the crown, and risings find leaders.
- **Groups act on interests.** Lords, towns, clergy and peasants respond first to what a choice does to their
  income, security and standing; temperament only colours it. A war is fought when enough of those who must
  pay and fight expect to gain, which is why a squeezed nobility is warlike. The realm's "character" (warlike,
  mercantile) is never a number on the country: it comes out of who holds power in it.
- **The weight of a person.** A ruler's ability changes outcomes in proportion to how personal the rule is.
  Where administration is shallow, the king's competence, absence or madness is felt everywhere; where offices
  and assemblies are deep, it is damped. The same holds for a commander against the pay, supply and cohesion of
  the army, and for a master against the depth of a practice. People matter most as occupants of positions:
  whether there is an adult heir is worth more than how clever he is.
- **Institutions are practices.** Administration, justice, assemblies, public credit and standing forces are not
  reforms to be enacted. They deepen by use (§5.7): a parliament becomes hard to ignore because kings kept needing
  it for war taxes; a standing army appears where war lasted so long that keeping companies was cheaper than
  disbanding them. Named institutions are recognised when the practice is deep enough, and can decay.
- **Capacity is local and divisible.** A crown can command an army while provincial estates collect its taxes,
  hear appeals while local lords police the roads, or keep separate laws and customs borders under one ruler.
  Registers, collectors, courts and consent do not spread across a newly drawn border. There is no single
  centralisation level and no modern unitary state waiting at the end of a progress bar.
- **Leaders come from movements.** A heresy, a rising or a faction that has grown produces its spokesmen; removing
  one delays it, and another appears if the pressure remains.
- **Chance is real and bounded.** Plague, harvests, deaths and battles are rolled, and structure decides how far
  each roll carries.

What this changes in what is already built: country-level AI temperaments go; rulers' skills stop being flat
bonuses to the realm and act through the court, the lords and the offices, scaled by how personal the rule is;
commanders weigh less than pay, supply and cohesion; crown building gives way to owners investing for profit
(D9); and the interface gains a view of each realm's pressures.

### 5.9 More structures the period needs (sketches; research and design under way)

Found while writing the real 1337 start and stretching the span to 1737: things the first list (§5.6) cannot
express. Same rules: rates from research, no scripts, a design note and plausibility rows each.

| System | What it models | Why it cannot wait | Status |
|---|---|---|---|
| **Titles across realms, unions and composite monarchies** | A title is a thing a person holds, with its own law of inheritance and its own place in a hierarchy. One person may hold several: a king can be another king's vassal for a duchy; two crowns can share a head without sharing laws, assemblies or armies; inheritance joins and splits them | The war that opens the game is a king of England who is duke of Aquitaine under the king of France. Sweden and Norway share a king in 1337; the Crown of Aragon is several realms; the Habsburg, Kalmar, Polish–Lithuanian and British unions all lie ahead | design `titles.md`; built after succession |
| **Steppe and household states** | Herds, pasture and mobility as an economy; raid and tribute as revenue; the horde that splits on succession. Rule by revocable grants and a slave household (iqta, timar, mamluks, devshirme), where office is not inherited and the centre is strong until the household turns on it | Half of the stage-1 map is ruled this way (the Horde, the Mamluks, the Ottomans, the Ilkhanate's heirs, Delhi). Modelling them as European kingdoms with other names would be wrong in every number | design `hordes_households.md`; building (first version) |
| **Law, justice and order** | Who judges whom: royal, lordly, church and town courts competing for cases; justice as income and as the crown's reach; appeals; private war and feud where no court holds; banditry; lawyers as a rising group | Courts are how crowns actually grew between 1337 and 1737, and the main thing a lord's subjects wanted from a king | design `justice.md`; building (first version) |
| **Land and settlement** | Cultivated land as something that grows and shrinks: clearance, drainage, colonisation and new towns when people press on land; deserted villages, forest regrowth and conversion to pasture when they do not. Migration between regions. A slow climate drift over the yearly weather | Four centuries change the map of where people live. The post-plague chain (§5.6) needs abandonment and sheep, and later growth needs reclamation | design `settlement.md`; built after wages; climate over time building |
| **Money and bullion** | The stock of coin per market; mines, mints and the drain of silver eastward; a price level that falls in a bullion famine and rises with new silver; debasement as a tax on creditors and rent-takers | The bullion famine of the 15th century and the price revolution of the 16th both follow from the same stock-and-flow model; without it prices only move with harvests | design `money.md`; first version built on `agent/money`; extended by §5.14 (one ledger, mines as the only source of coin) |
| **How states grow** | Capacity as six things each held by someone (registers, collectors, consent, commissions, creditors, standing companies); the chain from taxpayer to treasury with each hand's share; offices sold, farmed or salaried; the war ratchet and where it fails; the nobility's stake in the state; how much the ruler weighs, by who holds each function | Without it 1737 is 1337 with larger numbers. The divergence between tax states, venal monarchies, noble republics, farmed empires and composite monarchies is the period's main political story; it must come from bargains priced at each crown's own borrowing rate, not from reforms that fire | design `state.md` |
| **Ventures and the known world** | Who knows of what, how well and as of when (rumour, report, itinerary, chart; by region, sea zone and route; held by courts and trading communities, carried by people; learned by going, talking at shared markets, hiring pilots, buying, capturing and print; lost when not sailed or not written). Within regular contact a court's picture is as old as its couriers; beyond it news comes only when someone returns. A venture is an investment with named funders paid through the ledger, sailed leg by leg on the map's winds and currents, that brings back goods and knowledge or does not come back. Forced trade in people as flows with their dead; posts and colonies through frontiers, settlement and production | From the 1440s the ocean routes remake prices, customs, crowns' revenue and the Levant trade, and money's price revolution and drain east need a source and a sink. Who reaches the Cape or crosses the ocean, and whether anyone does, must come from reasons and practices, not dates | design `known_world.md` (stages KW0–KW5), `ventures.md` (revised 17 December); the shadow and the stage where orders need knowledge are built, both off |
| **Culture and language** | Languages with relatives and a distance between them, a written standard or none, and a few customs other systems read. Each class's speech pulled by the domains it lives in (home, marriage, market, church, courts of law, the ruler's court, letters); bilingualism as the slow middle step; shift by generations, reversible, held back by faith, endogamy, own law, quarters and the cost of switching; migration, towns and settlers carrying speech; chanceries and print making standards; the cost of ruling across a language line until clerks learn the tongue | The flat 1% a year assimilation to the owner's culture turns any province over in a few generations. In the period nobles changed speech within one to six generations while peasants kept theirs for centuries; conquerors more often took their subjects' tongue or kept apart than spread their own; standards and learned chanceries shaped how cheaply a realm was run | design `culture.md` |
| **Bureaucratic empires** | Rule by salaried, examined, rotating officials over a registered peasantry: a gentry whose cooperation collection needs, registers that go stale, fixed quotas, granaries as a duty; decay and recovery from mechanisms, never a clock; the tribute order and sea bans | the state, realm, harvests | design `bureaucracy.md` (officials as a body with oversight; clerks; the gentry as a body per region; registers and quotas that decay from visible causes; public stores; investiture on ties; sea bans); built after the state's first stage |
| **Woodland, fuel and materials** | A second material constraint beside food: one stock of wood per province drawn on by hearths, iron, salt, building and ships; fuel in the cost of living; peat and coal as practices; ship timber and naval stores as strategic trade; forest rights as a grievance | settlement, markets, know-how | design `woodland.md` (a yearly wood account per province; fuel, coal, timber and naval stores as goods moved by water; coal replacing wood use by use; ship oak that takes a century); built after settlement and the markets' speed work |
| **Marriage, households and age** | Marriage regimes as customs: where people marry late and many never marry, births answer wages and the chance of a holding, so the population brakes before famine; age bands for the echo of an epidemic and the supply of servants and soldiers; inheritance customs split holdings or send the young away | wages, settlement, culture | design `family.md` (nine marriage regimes as customs; marriage age and celibacy answer wages, places and policy; a ring of ten five-year cohorts per province). **Stage 1 built (17 December, off):** eighteen regimes for every culture of three worlds, births and deaths by age in place of one growth rate, the marriage boom after a crisis, vacated holdings bringing earlier marriage. Off because nobles grow 26 to 35 per thousand a year with nothing to move a child out of its class: stage 2 is how a class's place passes and where the others go. **Stage 2 built (17 December, evening, off):** a class's place passes by the regime's rule (to every son, to those who can live to it, to the heir alone) and the rest go to the church, to arms and service, to the town or down; nobles are 2.5% where stage 1 gave 7.7%, and those without work 1.1%. Still off: thirteen tests of other systems steer through the old growth rate, four start rows are out of range, burghers grow at the start, and a poor noble has no land to work. Stage 3 (under way) gives each its mechanism (the endemic burden of crowded places read from the town record; nobles who till where every child inherits) and asks the question the chain exists for: does the population find its trough a century after the first wave and recover by 1737 |
| **Other orders of rule** | What the 1337 map needs beyond lords, hordes, households and officials: graded and overlapping overlordship, rule counted in people where land is plentiful, taxation in labour and goods, succession by lineage and rotation, the moving court | realm, diplomacy, settlement, ventures | design `orders.md` (ties graded gifts, tribute, service; rule counted in men; labour and stores; lineage succession). **Ties built (17 December, off):** one record for gifts, tribute and service in coin, goods or labour, renewed or lapsing at a ruler's death; the globe's records read as graded ties (the Yuan's gift-givers hold); a frontier post must pay better than a tie with the same people (7 posts by 1340 against 152). **Item 2 built (17 December, evening, off):** the log of ended ties, a tie as a term of peace, succession by lineage and rotation, refusal at an opening (punished in half the cases). Lineage contests arise in 5 to 14% of successions against the 50 to 90% of the record, because a court tracks few eligible men and no lords sit among the electors: it waits for persons' light tier. The peoples' ties are demanded and refused every year when the wealth bands are on (cause not yet found; not on wealth's side) |

### 5.10 What a peace actually buys (proposal)

A ruler takes the town that collects tolls on a river. Four questions now matter.

1. **Who will collect?** The local lord will recognise the new ruler if the crown confirms the existing
   exemptions. The treasurer's brother wants the office. The crown can insist on its own collector if it can
   pay, protect and supervise one. Each arrangement leaves a different share of the tolls in the treasury.
2. **What must give elsewhere?** Paying the collector's escort can leave too little for a debt due next month.
   A distant lord who collects locally and remits on time may cost almost nothing to keep. A disputed town
   next door can ruin a solvent crown. Charge only the actual obligations and losses (§5.2).
3. **Who abroad has a reason to act?** A town upriver needs passage, an heir wants the lordship restored,
   and a rival port profits from diverted trade. One seeks an exemption, one seeks allies, one may finance
   the new ruler. Closing the river can provoke a league even if the border never moves.
4. **What would settle it?** The exemption can split the league while the heir's claim survives. The crown
   may accept lower dues now to reopen trade, or take tribute and leave the lordship where it is. Compare
   each party's alternatives to determine which terms last.

The plan drops overextension as a general penalty and replaces aggressive expansion with responses to
specific losses and risks. The current build still counts recent cessions in diplomatic threat and prices
peace in war score. See [the court design](docs/design/court.md) for how to test each replacement separately.

### 5.11 Why conquer this place? (proposal)

A border is not an invitation to annex. Before proposing a war, distinguish three questions.

1. **Can it be taken?** Use the forces that will actually serve, the route's narrowest supply point, sea lift,
   forts, relief forces, the campaigning season, service expiry and the treasury's first failure date. Terrain
   changes these facts. It does not supply a generic conquest-resistance modifier.
2. **Can it be kept?** Identify who controls the dues, forts, justice, troops and routes. Ask which holders will
   submit, what they require and which hostile forces or outside patrons remain. Taking a capital does not bind
   clans, towns or lords whom its ruler could never command.
3. **Is the intended result worth it to those paying?** Compare the crown's receipts after grip and concessions,
   followers' land and plunder, trade and concrete security gains with debt, garrisons, officials, subsidies,
   foregone projects and injured interests. Keep first-year cash separate from a ten-year return.

Evaluate an **objective paired with a settlement**, not a province in isolation. The finite first menu is raid and
withdraw, payment or access, install or confirm a local ruler, a ruler-mediated bundle of recognition, tribute,
service and other accepted clauses, annex through existing holders, and direct administration. A mountain valley may
be impossible to occupy directly yet willing to guard a pass for
pay. A rich island is worthless to an army the fleet cannot carry. A poor march may justify its cost if holding its
fort measurably changes the route to the capital. Religion affects the people who legitimise, finance, resist or
deliver a settlement; there is no blanket wrong-faith penalty or holy-war bonus.

A claimant, border holder, merchant body, clergy, soldiers or the ruler brings a proposal and whatever support it
can assemble. The treasurer, troop providers and affected local powers answer from their own obligations and reports.
The ruler may pursue a losing war with resources the crown controls, but the game names the constraint and applies
the consequence. AI courts compare a few live prospects with doing nothing and with cheaper non-territorial terms.
Power increases the available choices; it is not itself a desire for war.

**A victorious peace changes sovereignty before government.** The old holders, law, assembly, tax register,
collectors, offices, debts, church settlement and military customs survive unless the agreement changes a named one.
Confirming them can produce revenue and peace quickly while leaving most power local. Replacing them creates vacancies,
lost accounts, hostile claimants and a garrison problem. Crown ownership therefore has no automatic yield advantage.

Direct administration is a bundle of later projects: obtain consent or override it, survey, staff offices, establish
accounts and courts, secure forts and roads, settle religious and legal guarantees, and make the new chain work through
at least one succession. Each takes its own time, money and cooperation. There is no integration percentage or passive
"core" timer. The interface derives consolidation from which institutions actually function for the new ruler.

Occupation has no maturity timer either. Years count only through staffed offices, closed accounts, remittances,
heard cases, locally supplied garrisons and other practices that actually occurred. They can instead record subsidy,
private extraction, lost routes, failed relief armies and the growth of a rival local government. A twenty-year
occupation can therefore end in evacuation and recognition rather than becoming cheaper by elapsed time.

Devolution is a durable strategy, not failed centralisation. A crown can leave a local dynasty, assembly, governor,
tax farmer or religious jurisdiction in place because their delivery costs less than replacing them. Fiscal or military
pressure can also reverse earlier consolidation by selling offices, farming taxes, granting a governorship or restoring
privileges. By 1737 some realms may have central treasuries and standing forces, but even these can govern locally
through estates, office-holders and corporate bodies. Other realms remain composite by a workable bargain rather than
waiting to become modern states.

**Local government persists because it is the current bargain, not because history protects it.** For each proposed
reform, compare the working arrangement with a named replacement. The crown values the extra net receipts, security,
justice and military command after surveys, salaries, compensation, garrisons, lost revenue during transition and its
own borrowing cost. Each affected lord, town, clergy, office body, creditor and population group values the change to
its income, burden, land, safety, law, faith, access to office and protection. Existing custom makes promises credible
and coordinates compliance; it is not a flat “traditional government” loyalty bonus.

This normally favours staying put: the old collector already knows the base, the court is used, local people know what
they owe, and replacement begins with expense and uncertainty. It can also make reform locally popular. Subjects may
prefer a salaried collector to a predatory farmer, royal appeal to a lord's court, equal assessment to an arbitrary
levy, or a garrison that actually protects them. People without a formal veto respond through payment, concealment,
flight, petition, service, riot or a rising rather than a province-wide opinion score. The player may force a reform,
but must supply the officials and coercion and bear the named consequences.

Calibrate those rules against contrasts, not one exemplary empire: Wales and Scotland under the same crown; Mughal
accommodation of Rajput rulers and zamindars against the long Deccan war; Qing–Ming chieftain rule against bureaucratic
replacement; Siberian tribute against Muscovy's dismantling of Novgorod; and Portuguese port networks against
territorial occupation. Foreign reaction gets the same treatment: Cambrai, the northern coalition of 1700 and the
Spanish succession test whether concrete claims, routes, trade and inheritance can produce and dissolve coalitions
without an aggressive-expansion score. See the [comparative cases](docs/research/conquest_and_incorporation_cases.md).

Start by logging this forecast beside the current AI without changing its decision. Then replace the current
population-based target value, add one alternative settlement, and follow predicted receipts and holding costs into
actual performance and succession. Keep war score and current threat as controls until the replacements outperform
them. See the [conquest design](docs/design/conquest.md) for the ledger, UI, migration and falsification cases.

### 5.12 What a person brings: aptitude, knowledge and ties (design: `docs/design/persons.md`)

Today a character has three skills drawn at birth (governance, leadership, statecraft) that act as bonuses. That is
the genre's usual device and the great-man view in small: talent as a number that adds to a realm. The owner's idea
was to replace it with "IQ, EQ, a knowledge vector by field and a relationships graph". The research
(`docs/research/persons_and_networks.md`) supports three of the four and moves the fourth.

1. **One hidden aptitude.** It sets how fast a person learns and, a little, how noisy their judgment is. It never
   adds to anything a realm produces. General ability predicts performance mostly through the job knowledge it
   helps a person acquire: in Hunter's path model ability leads to knowledge (.80 in civilian and .63 in military
   samples) with only a small direct effect on the work itself, and overall validity is about .5, or .3 on later
   corrections (Schmidt and Hunter 1998; Sackett et al. 2022). It is partly inherited (twin estimates run from .4
   in childhood to .66 by seventeen).
2. **No second number for reading people.** "EQ" as an inborn score does not hold up: measured as an ability it
   adds almost nothing beyond general ability and personality (Joseph and Newman 2010; O'Boyle et al. 2011), and its
   link with leadership falls from .59 to .12 once the two are rated by different people (Harms and Credé 2010).
   What the idea is used for is real and lives in two other places. A courtier read a particular lord well because
   he knew him and his house, so accuracy about a person is a property of the **tie** to that person. And
   temperament (shrewd, trusting, timid) stays in **traits**, which colour choices.
3. **Knowledge by field.** Four fields that systems read today, `war`, `law`, `accounts` and `letters`, plus the
   languages a person speaks and the places they know. A field is added when a system reads it (the sea with
   ventures, trade with merchants as actors). Knowledge of a court is derived from places and ties. It is gained
   by doing: the household or school that raised a person, offices held, campaigns served, years lived somewhere.
   It grows at a rate set by aptitude toward the depth of practice where it is exercised (§5.7), so nobody learns
   gunnery where no one casts guns and a master's knowledge ages as practice moves on. It fades steeply for a few
   years without use and then holds at a floor that rises with years of use (Bahrick 1984). There is no transfer
   between fields. When a person moves, their knowledge moves with them. A councillor's estimate is as good as their
   knowledge of the field and the place, and can be confidently wrong outside it (pillar 4, §7).
4. **Ties are facts, not an opinion score.** A graph between persons and bodies. A tie stores its basis, since
   when, the last contact, favours each way and promises kept and broken (the court's commitments, `court.md`).
   Kinship, homage, office and debt are read from the systems that own them, never copied. Ties decide who hears
   what and how soon, who vouches for whom, who is offered an office and who can call on men or money that are not
   their own. Power lay as much in position between families as in any one person's talent (Padgett and Ansell
   1993; Kettering 1986; their exact counts could not be checked).

What follows from it:

- **It answers the design test directly.** "Who can actually deliver" is holdings and ties. "What have they heard" is
  knowledge and the reports that reach them through ties.
- **It keeps pillar 8.** Every person term acts inside a decision (an error, a delay, a cost, who is asked or
  offered) and is scaled by how personal the rule is (§5.8). A gifted king with no knowledge of accounts and no
  treasurer he can trust does badly; an ordinary one who inherits a working exchequer and his father's clients does
  well. A leader's own contribution to how a reign went cannot be told from zero for most leaders (Easterly and
  Pennings 2020), and the model should reproduce that.
- **Aptitude is never shown; reputation is never stored.** Knowledge is shown as the record it comes from. What
  another court thinks of a person is computed from what that court has heard, with a source and an age, and may be
  wrong.
- **Upbringing and appointment become decisions.** Where an heir is fostered, who tutors him and whether he is sent
  on campaign or to a law school changes what he knows and whom he knows at twenty. So does a regency.
- **Migration.** Stage 0 records careers, which the game does not yet keep, and computes aptitude and knowledge
  beside the present skills without changing any result. Ties come next, also in shadow. Then each use of a skill
  (elective choice, regents, commanders, the loyalty and finance terms that structures route through personalness)
  moves to the fact it stands for. The three skills go when nothing reads them.

**How many persons.** As many as the simulation can carry, in two tiers.

- *Who is at the top.* It differs by region and must be set that way. The legal nobility was under half a percent
  in Sweden, 1 to 3 percent in England, France and most of the west (Gregory King, 1688: lords and gentry 2.8% of
  persons), about 4.5 percent of men in Hungary, 6 to 15 percent in Poland and northern Castile, and the samurai
  about 6 percent in Japan. Large nobilities were mostly poor. The holders a ruler bargained with one by one were a
  few dozen to a few hundred families per realm. Around the nobility stand the clergy of rank, the ruling families
  and substantial merchants of the towns, and office- or degree-holders. On the stage-1 map (142 million) the broad
  elite with its families is a few million people. Today the game tracks about 10,000.
- *Two tiers.* A **full person** holds something at stake and decides about it (D10). A **light person** belongs
  to the broad elite: an individual with an aptitude, knowledge and a few ties, but with no events or choices of
  their own, and with name and temperament drawn from their id when needed. Light persons are the pool that
  marriages, offices, loans, juries, garrisons, councils, followings and risings draw on. A light person who
  acquires a stake (inherits, buys land, is appointed, takes command, marries an heiress) is promoted. A full person
  who loses everything is demoted, not pruned: a landless house keeps its claim and its grudges. The generated
  outsider spouse and the rules that stop following cadets and daughters who marry out go.
- *Measured cost.* A light person is 85 bytes in memory and about 23 in a compressed save. One yearly pass in id
  order costs about 60 nanoseconds a person-year on one core and 10 on eight, with the same state hash on one, four
  and eight threads: four million persons add 1.5 to 8.5 percent to a simulated year. A full character today costs
  at least 5 microseconds a year. Memory and save size bind, not time. The budget is about four million light
  persons; on the Old World map a world setting keeps every household that holds something and samples the rest.
- *Not on the GPU.* The yearly round for a million light persons is a fraction of a millisecond per simulated day
  on one core, less than a round trip to the graphics card. The work is sparse and branching (matching partners,
  creating children, editing ties), which is what a GPU is bad at. The simulation must give the same result on
  every machine and run without a graphics card (tests, the CLI); GPU arithmetic differs between vendors and
  drivers, and a second implementation that must agree bit for bit is a permanent cost. The time goes to decisions
  (the AI is over a third of a tick), campaigns and markets. What pays is the CPU's cores by region with a
  fixed-order merge, and fixed-width CPU vectors on dense per-province arrays.
- *Families die out; new ones rise from just below.* About a quarter of English baronial families failed in the
  male line in each 25 years (McFarlane 1973), and about half of Forez's noble families in a century (Perroy 1962).
  Estates and names passed mostly to cousins and daughters' husbands. New men came from just below the elite
  (office, law, finance, war, town merchants): a fifth to a third of great landowners over sixty years in England
  (Stone and Stone 1984), about a quarter of the nobility in a century where office ennobled (France), almost none
  where the order was closed (Poland). Status persisted at 0.7 to 0.9 between generations (Clark 2014). So the
  routes (heiress, purchase, grant, office, examination, recruitment) and their prices are realm data. With the
  broad tier tracked, most replacement needs no invention: the family that marries the heiress or buys the manor
  already exists. A pop group supplies a new household only for a named vacancy, and loses those people. No one is
  created from nothing, and no quota keeps the number of houses constant.
- *What the succession build found, and who owns it.* Ruling lines fail too often (44% within 25 years): that
  measures the head's own male line, so the tier helps only by letting the valves that keep the record small (sons
  pushed into the church, younger sons' marriages, the cadet cutoff) return to the period's rates; the rest is
  demography (`family.md`). Attainted houses are extinct before a restoration can be weighed: fixed by demotion
  instead of pruning. A claimant of royal blood has no following: he needs ties (this design) and land (apanages,
  `titles.md`).

Research: `docs/research/persons_and_networks.md` (its last section lists what could not be verified). Design, build
stages, tests and plausibility rows: `docs/design/persons.md`.

### 5.13 Where a realm ends: lines, marches and open country (design: `docs/design/frontiers.md`)

The map gives every realm an edge drawn with the same line. The owner's idea was that dense country has demarcated
borders, thin hinterland does not, hinterland is held by outposts and officials, and holding it is a poor investment
made for the sake of power projection. The research (`docs/research/frontiers_and_borders.md`, 22 cases) keeps the
core of it and corrects two parts.

Nothing stores a border type and nothing sums a frontier score. Whether an edge is a recorded line, a customary edge,
a march or open country is a label derived for the map from other state.

1. **Density does not draw lines; four conditions do.** Density supplies things to quarrel over and sets how finely
   a line is marked. A line was drawn where both sides kept registers and courts, where the neighbour was of a kind
   that quarrelled over land (or over people), where one party gained from a line and asked for it (the Porte wanted
   one with the Habsburgs from 1568; Vienna refused), and where the parties knew how to survey. Rich contested land
   was often shared instead: split revenues between Frankish and Muslim lords, Hungary as a condominium, a neutral
   pasture strip on the Granada frontier. Some thin land did get lines: Russia and the Qing drew one at Nerchinsk and
   Kyakhta (1689–1727) to settle whose the tribute-paying peoples were, and the Debatable Land was divided in 1552 to
   police it. In settled country boundaries were known village by village, and France and Spain still divided the
   Cerdanya in 1659–60 by listing villages, with stones only in 1868 (Sahlins 1989). Lines between whole realms
   became the European norm only in the 1740s–60s; Utrecht (1713) still allocated lists of places. **The 1337 map
   should carry almost no recorded realm lines.**
2. **A boundary record has a form.** Listed (places named: York 1237, Cerdanya 1660), described (Melno 1422,
   Nerchinsk 1689), walked (the Ottoman–Venetian lines from 1479, Karlowitz, Kyakhta) or judged (the frontier judges'
   sentence of 1417). Disputes are court business (§5.10): the side that would gain proposes a commission; without
   surveying know-how it can only list places, enclaves included. Sharing the revenue is a possible outcome.
3. **Claims are kept apart from ownership.** A claim is a record that lists places, so splitting a province changes
   nothing (D3). Claims can overlap and can be empty. Ownerless land stays ownerless, and no ownership lapses or
   matures with time.
4. **In open country, control is presence, and a post is a thing someone holds and pays for.** Fort, watch, pass
   guard, desert water fort, customs house, tribute post with hostages, mission, official's seat. A post has men, a
   source, a payer, stores and arrears; its supply is costed by carriage distance; its reach is the distance its
   patrols cover (in Siam, sovereignty ended where the guards' patrols turned back: Thongchai 1994). Beyond it people
   pay when visited, pay two lords, or pay none, and move away when the demand rises (Scott 2009).
5. **A post's account has two columns, and the game computes both.**
   - *Money.* Usually negative, and paid by the core behind it in one of four ways: transfers from the centre (Qing
     Xinjiang about 845,000 taels a year around 1795, with local commercial revenue under 17% of it: Millward 1998);
     other provinces' estates (Inner Austria for the Croatian border from 1578: Pálffy); lords under contract (the
     English wardens of the march at £3,000 a year in peace and £12,000 in war, 1388); land and exemptions instead
     of coin. But some frontiers paid: customs were over three quarters of the Estado da Índia's income, Siberian
     fur ran a surplus at 7–10% of Muscovy's state income, and Ottoman Buda's own revenue covered 88–98% of its
     garrisons in peace and 17% in the long war. So "bad return" is an outcome to compute, not an assumption.
   - *Position.* "Power projection" is replaced by the period's own reasons, each found by re-running existing
     previews with and without the post: captives and losses to raids (a recorded Crimean raid took about 1,450
     people; open Poland–Lithuania took 65% of recorded raids and fortified Russia 24%: Charnysh and Lall); warning
     days; the rival's route to the capital and our own campaign reach (§5.11); defence saved elsewhere (Qianlong's
     argument for Xinjiang); a client ruler kept; income protected elsewhere (the presidios and the mines); and
     places a later commission would award to whoever held them. Honour is the only reason left to character.
   The treasurer reads the first column and the marshal the second (§5.10). Posts worked together with payments to
   raiders and tribes (Muscovy paid Crimea until 1700 while it built its lines), and retreat is a live option.
6. **The edge moves with people, in both directions, and protection can come first.** When numbers press on land,
   settlers follow protection into the march, disputes multiply, and posts move forward or become towns. But the
   Belgorod line was built through empty land, and 28,378 servicemen and settlers had followed by 1674: a post can
   create the density. After a plague or a lost war marginal land is left, posts are withdrawn and a line lapses
   into a zone. The causes are global (climate, plague), regional (a steppe neighbour, a rival power) and local (a
   pass, a mine).
7. **Raids across open country are ordinary business; under a border-peace clause they are handled by procedure.**
   No raid-size threshold. On the Castile–Granada frontier the raiders' trail was followed for ten days, the
   community where it ended had fifty days to answer and paid, and a lost captive was valued at 40 doblas.
   Skirmishing went on under Habsburg–Ottoman treaties anyway.
8. **Steppe and farmland meet at an economic limit, not a wall.** The frontier between farming and pastoral land sits
   where the return on farming falls below its cost of defence and transport (Lattimore 1940); walls and garrison
   lines were expensive choices made after trade and tribute arrangements failed (Waldron 1990); frontiers were zones
   of exchange as much as of defence (Whittaker 1994). The hordes, markets and campaign systems should produce that
   limit.

What it replaces: one owner with full rights up to a line; the flat garrison cost with its cap and realm-wide war
factor; entry rules in open country; shelter from raids read from fort level alone; any colonisation timer. On the
map, a drawn line only where a record exists, a lighter line for a customary edge, a fading wash for a march and
nothing where no one rules; a presence map mode; a post's account on hover.

First build stage: a shadow that changes no state. It computes each realm's reach by channel, every edge's class and
its exposure to dispute, and compares them with about thirty edges of 1337 whose class the research establishes. It is
wrong if dense edges with courts on both sides (Flanders–France, the Rhine) come out open, if steppe or
Ottoman–Iranian edges come out recorded, or if exposure tracks the number of provinces instead of people and output.
Paired tests: raising density moves only exposure; removing a fortress moves only the reach of force; splitting a
province changes nothing; the same march with and without a fort (raid losses, warning days, campaign reach, the
post's account).

Research: `docs/research/frontiers_and_borders.md` (it lists what could not be verified: among others whether a
Granada truce was in force on 1 January 1337, the form of Alcañices, and several treaties known only from
encyclopedia summaries). Design, data, build order and calibration targets: `docs/design/frontiers.md`.

**Where it stands (17 December).** Stage 0 (the shadow of reach by channel) and stage 1 (claims and ownerless land)
are built. Unheld country can become held in one way only: a realm next door sends paid men who build for a season,
and the province passes to it with a claim of possession and a post whose men are paid each month; a claim on
unheld land is a record and takes nothing. Each court, and the player, sees a founding account before deciding. On
the whole Earth the account founds in 77 of 360 unheld provinces in 25 years, nearly all in the first three and
most in Africa, and nowhere in Siberia. The rush is wrong and says why: for herders and hunters the account counts
a settled domain's rent and tax, where what such peoples yielded was tribute through a tie. Ties are being built;
posts and their money (stage 2) follow.

### 5.14 A closed economy: money, wealth and prices (owner's direction; design: `docs/design/money.md`, `docs/design/wealth.md`)

The owner's direction of 16 December, in three statements:

- **Money has clear sources and endpoints.** New coin is struck only from bullion mined from the ground. Every other
  movement of money is a payment between holders, worked out by the economy.
- **Pops and characters hold wealth, and families inherit it.** Guilds, businesses and the period's other economic
  bodies exist as holders and actors.
- **Every good and service has a price.** Speed comes second: build it, measure it, then optimise.

Today the game does not meet any of the three, and the money account (`docs/reviews/money_account.md`,
`run --moneyaccount`) measures by how much. For every gold struck from mined silver the code makes about 70 from
nothing on the generated world and about 120 on Earth: 13 to 14 percent of output every year. Four fifths of it is
the lords' income from their lands; then the crown's domain revenue, customs, dues, and loans whose lenders are
never debited. About nine tenths is paid to no one within the year (households, retinues, army pay, patronage,
administration). The rest piles up: lords' chests grow about eightfold in fifty years and on Earth reach 2.6 times
all the coin in the markets in thirty, and the chests of fallen realms stay frozen in the state. Only crown
treasuries, lords' chests and markets hold a balance; pops, the church, towns, lenders, soldiers, builders and
carriers are named and hold nothing. The first version of money (`docs/design/money.md`) is closed inside the
markets (its only outside flows are coin struck, worn and drained), but treasuries and chests sit outside it.
What follows closes the rest.

**Where it stands (17 December).** The ledger is built (`ledger_enabled`, off): coin by holder and metal, every
payment from coin that exists, dues in coin and kind, coinless markets on the whole Earth. With it on the books
close: nothing is made from nothing or paid to no one. It stays off because it exposes the next gap: lords keep
what is left of each half-year, hold two thirds of the world's metal within thirty years, and prices fall by about
70 percent. The saving was there before as bare numbers. The cure is not a rule on hoards but the spending that
history shows (households, wages, building, plate, alms) paid to holders who exist: pop wealth by holding band,
under way.

**Pop wealth, first stage, as built (17 December; `wealth_bands`, off; `docs/design/wealth.md` §20).** Eight bands
a province by holding, each with coin, grain, arrears and village loans; dues met in coin, then kind, then labour,
then debt; lords' spending paid to named bands and markets. The books still close. The hoard does not go: with a
household that takes a fixed 0.6 of income the lords still end with four fifths of the metal, and prices fall to
about a third in a century. The accounts show a class that spent nine tenths and was short of cash, because a
household grew to its income and rank. So the next step is what drives that spending (living to one's estate,
plate as metal held, endowment and alms, building for show), not a larger share; dowries and inheritance follow
with family. Three more gaps it showed: burghers own no stock or houses, so the country is sixteen times richer
than the towns; metal paid into markets that use no coin stays there, for want of traders who buy with metal by
weight; and a dearth brings almost no borrowing, for want of seed and bread on credit (production's stores). A run
of a century also found metal leaving the ledger's books on one seed, a fault in the ledger itself, being fixed.

**Living to one's estate as built (17 December; under `wealth_bands`, off).** A lord's household follows his income
and rank, plate is metal held, alms and bequests go to named bands and the church, building for show pays
builders; traders carry metal by weight out of markets that use no coin. Prices now end a century at 0.70 of the
start where they fell to a third, and the lords hold about a quarter of the metal in chests and a fifth as plate
where they held four fifths. Plate melts only by need, so what unlocks it is the next stage: dowries, inheritance
and the land market, with family.

**Merchants, firms and guilds as built (17 December, evening; `wealth_merchants`, `wealth_guilds`, off).** The
burghers' band holds capital and stock and finances a market town's trade; named firms with a seat, branches and
deposits open where capital gathers; guilds hold a chest, take dues and sit on the town's council. With merchants
the rural to urban wealth ratio comes inside the evidence (22.4 to 0.28). Four of the five named firms failed
right after the first wave in every run: an artefact (a firm's goods were a share of the town's stock, so they
halved with nothing sold), removed in the credit stage now under way, where a firm owns its goods at cost and
what a crown owes is a claim a named lender holds. That stage's first runs (not yet on its last version) have
Naples default on its own finances within five years of the start and England not while it owes the firms, with
the Bardi and Peruzzi failing of Naples in some seeds and absorbing the loss in others: failure from the
borrower's books, not from a date. Raised rents were traced too:
the peasants' coin is back to parity within two years through the holders' spending; what stays lower is what
they keep of their crop, and their number.

**A question for the owner: paper money.** The Yuan's markets are short of coin (the cap cuts 0.3 to 0.8 of a
month's grain purchases at Dadu and Fuzhou) because the model's money is metal and theirs was the chao. The rule
that new coin comes only from mined bullion stands. A note is not coin: it is a claim on its issuer that passes as
money where the issuer takes it for taxes, and it loses value when more is issued than taxes take back or the
issuer's writ fails (the chao after 1350). The same account gives the bill of exchange and a bank's book money.
It is being designed inside credit, as a liability created with its matching claim so that the ledger still
closes, and will not be built before the owner agrees.

**One ledger.**

1. *Every coin is in someone's hands.* A pop group's, a person's or a family's, a lord's, a crown's treasury, a
   church's, a town's, a guild's, a firm's, a lender's, or on the road. A payment names its payer, its payee and its
   cause (pillar 4). Nothing is paid to nowhere and nothing is received from nowhere.
2. *Sources.* A mine yields bullion and a mint strikes it; that is the only new coin. On the whole Earth (Phase
   6c) every mine is on the map: West African and Zimbabwean gold, Japanese and later Andean and Mexican silver
   are worked by the people there and move by trade, tribute and plunder. Only a cut-down test world may declare
   an edge node as data, and it is then a named holder in the ledger.
   Debasement strikes more coins from the same metal: it moves wealth from creditors and rent-takers to the mint's
   owner and makes none. The coin already in the world in 1337 is the opening stock, estimated from sources.
3. *Endpoints.* Wear and loss; hoards never recovered; plate and ornament, which return when melted. The drain
   east is not an endpoint: it is silver moving to markets in India and China where it buys more, and it stays
   in the ledger there.
4. *Credit is not coin.* A loan moves the lender's coin to the borrower. A bill of exchange or a banker's book
   transfer is a claim between two holders that nets to zero. Credit lets the same coin do more work and fails when
   a debtor defaults: the game opens in 1337 with the Florentine companies lending to a king at war.
5. *Coin was not everywhere, and goods are kept in the same way.* Much of the economy of 1337 paid in labour and in
   kind, and the ledger carries those payments too, by place and class; how far a place uses coin changes with
   towns, trade and the stock of coin itself. The rule is the same for goods as for coin: nothing appears from
   nowhere and nothing vanishes. A good is made by named land and labour, and ends by being eaten, worn out,
   spoiled or lost. A payment in kind moves goods from one holder's stock to another's.
6. *The invariants.* Each month, coin now equals coin before, plus coin struck from mined bullion, minus wear and
   loss (a test world with edge nodes adds what crossed them); and each good's stock reconciles with what was
   made, moved, used and spoiled. The checks run with the other invariants (§9). A **money account** and a
   **goods account** report every flow by cause, as the population and food accounts do (§5.4).

**Wealth.**

- *What is held:* coin; land and rights over it; buildings, tools and animals; stocks of goods and ships; claims
  (loans made, rents bought, offices); less debts.
- *Most wealth is land and buildings,* not coin: real estate was 41 to 75 percent of taxable wealth in German
  towns and more in the country, and coin 3 to 7 percent of wealth (England held £0.6 to 2.4 million of coin
  against an output of about £4 million a year). Opening balance sheets are set to that.
- *Pop groups* hold wealth by class and place, split into **holding bands** (peasants: landless, smallholders,
  full holders; burghers: wage-workers, masters, merchants), because the slide of smallholders into the landless
  is the main named cause of rising inequality and needs somewhere to happen. A band's wealth grows when what it
  keeps (wages, §5.6) exceeds what it spends, and it is what a famine, a forced loan, a ransom or a sack takes.
  It decides who can stock a holding, pay an entry fine, buy a freedom, or survive a bad year. Draught animals
  and tools are band stock (production reads them, §5.15).
- *Short of what is owed,* a payer goes down a fixed chain of named transfers: pay in kind if the payee takes
  it, fall into arrears (a claim), borrow from neighbours, sell stock, sell land, flee. Village credit was
  everywhere (up to two thirds of households in a year) and clustered in bad harvests.
- *Labour is a means of payment* beside coin and kind, and commutation ran both ways: England moved from labour
  services to money, Poland and Bohemia from money rents to three or four days' labour a week.
- *Persons and families* hold estates (§5.12). Inheritance follows the custom of the place and class: one heir or
  division among heirs, dower and dowry, entail, and what the lord and the church take at a death. Wealth carried
  between generations is why standing persisted and what the routes into the elite cost; the light tier of persons
  holds it too. A lordship's chest and the holding family's estate are two holders: fiefs passed by the law of
  fiefs and movables by family custom.
- *The distribution is a result to check,* not a setting: the share of the richest tenth and hundredth by region
  and century, against the tax records. Its causes are flows the game has: forced sales in crises, taxes that pay
  interest to public creditors, war contracts, putting-out, inheritance custom. Inequality fell for about a
  century after the plague and rose from about 1450 to 1800; no constant may tune it.

**Bodies.**

- *Guilds.* Historians disagree on what guilds were for (training and quality, or advantage for their members);
  the game models what they did and lets the effects follow: limits and fees on entry, apprenticeship (how know-how
  passes, §5.7), rules on price and quality, a common chest, seats in a town's government (towns, §5.6).
- *Businesses.* The period's forms, each with owners, capital, a line of work, profits paid out and the ability to
  fail: the partnership for one voyage, the standing company with branches, ships and mines owned by shares, the
  workshop and the merchant who puts out work, the demesne run as an enterprise, the banker who takes deposits, and
  later the chartered joint-stock company and the public bank. The form sets who is liable: in a holding of
  partnerships a failure stops at the branch.
- *Credit multiplies coin very little at first.* Before about 1680 most credit was personal and settled in coin;
  the multiplier starts near one and grows only where deposit banks, public banks and funded debt exist.
- *Others:* fairs and staples, a town's or a crown's funded debt, the church as a corporate holder, hospitals and
  confraternities, commons.

**Prices.** Every good and service is priced where it changes hands: goods at markets (built for some goods:
extended to all); labour (wages: built); land (rent: built; the sale price of land follows rent and the going rate of
interest); money (interest: built for crown loans, extended to all lending); carriage and freight (today a cost:
becomes a service sold by carriers and shipowners); soldiers' hire (armies by source); building work; the fees of
law, letters and office. Where coin is not used the price is in kind.

**Order of work.** (1) The money account on the present code: how much coin is made from nothing and paid to no one
today. (2) Money v1 merged and the purse closed: treasuries, lords, church, towns and lenders inside the ledger.
(3) Pop groups' wealth by holding band, payments for goods through markets, arrears and village credit (claims
come here, because the shortfall chain needs them). (4) Persons' and families' wealth, and inheritance.
(5) Guilds, firms, deposits, bills and funded debt. (6) Every good and service priced. A performance pass follows each stage's
measurement, not before.

**Tests.** Strike nothing for fifty years: prices fall, and where coin grows scarce payments go back to kind. Let a
king hoard: prices fall in his realm and nowhere else at first. Open a mine: prices rise first near it. Default on
a banker: his depositors lose and credit shrinks along his branches. Let one king default on a great firm: it
survives; let several debtors fail together and its depositors run: it falls (Hunt on the Bardi and Peruzzi).
Run a market in the Americas for fifty years: it holds no coin, and cacao and cloth pass as payment. Give one
family a windfall: the difference
shows in the next generation's marriages and offices and nowhere before. Total coin always reconciles.

Sources (status in `docs/research/wealth_and_enterprise.md`): Alfani's wealth series, Epstein on guilds, de
Roover on banks and bills and Munro on interest and usury were read; Mayhew's coin stock is confirmed through
Ball's table; Ogilvie on guilds, Hunt on the Florentine companies and Flynn and Giráldez on silver's flow east
are at second hand; Spufford and Day on the bullion famine are not yet read. Outside Europe most values are
placeholders, listed in the design's §11. **Two metals** (decided 16 December on both
agents' recommendation): every balance and transfer names its metal, gold or silver, from the start; prices and
the money of account stay in silver, and the ratio between them is local. One metal can produce the drain of
silver east but not the flow of gold west or the ratios' later convergence. Europe's ratio was about 12 to 1
(Munro); that China's was about half of that in the sixteenth century is at second hand (Flynn and Giráldez), and
the fourteenth-century ratios for India and China are not verified: they are data, marked as such.

### 5.15 What output is made of: land, works, hands and technique (owner's direction; design: `docs/design/production.md`)

The owner's direction of 16 December: "economy output should depend on buildings, land, and infrastructure. for
example, peasants that grow crops scale to a certain point based on infrastructure (canals, irrigation), climate,
fertility, technology, available land, taxes, age and gender demographics, culture, etc."

Today output is filled jobs times a fixed output per job (jobs v1), with a correction for land per hand (wages),
the year's weather (harvests) and, soon, land in use (settlement). The pieces the direction names exist as
separate designs: works in `settlement.md` §6, practices in `technique.md`, the age pyramid in `family.md`,
climate in `climate_change.md`. Nothing joins them. This section is the join, and it is the supply side of
§5.14: what is made is a quantity of goods that enters a stock, not gold.

**One production function for each line of work, with every argument a named thing the player can find on the
map.** No multiplier without an owner, no composite "development" number (pillar 4).

For crops, per province and year:

- *Land:* area in use by class (settlement, §5.6), each class with its soil, slope and water.
- *Water and season:* rain and growing season from the climate and the year's weather, or water brought by
  works. Water is the limit in dry country and the works that bring it set the ceiling there.
- *Soil:* fertility as a state that cropping runs down and rest, manure, flood silt and legumes restore.
- *Works (infrastructure):* irrigation (canals, tanks, qanats, wheels), drainage and dykes, terraces, mills,
  granaries, roads, bridges and harbours. Each is a stock with a builder, an owner, a cost in labour and goods,
  upkeep, a condition and a way of failing. Owners were of many kinds and mostly not states: Egypt's dykes had
  two (the sultan's and the villages'), Flanders' were paid for by the landholders through their water boards.
  Neglect shows fast (an uncleared canal silts half a metre to a metre and a half a year). Works raise the ceiling (more land watered, a second crop, less lost
  in store, grain that can reach a market); they do not multiply output without limit, and unkept works decay.
- *Hands:* effective labour from the age and sex structure (family, §5.6), the custom of who does which work,
  days worked in the year (what the lord's labour dues and holy days take), and health (a hungry or sick
  population works less).
- *Draught and tools:* oxen, horses and buffalo, ploughs and iron, held as the household's stock (wealth, §5.14)
  and lost in war, murrain and distress sales.
- *Technique:* the practices known and in use there (§5.7): rotations, crops, seed, the heavy plough, wet rice.
- *What the cultivator keeps:* effort and investment answer to the share kept at the margin and to security of
  tenure: a share rent, a fixed rent, labour dues and a head tax differ in what they do to the last hour worked
  and to who will dig a ditch. Taxes and dues enter here, as incentives acting on days and manure supplied and on
  upkeep, never as a percentage off output (share land yielded 16 to 23 percent less, through fewer inputs;
  where the landlord supplied the stock, as in mezzadria, the gap closed).
- *Culture:* staple and diet (rice, wheat, millet, maize; what is not eaten or drunk, what is brewed), days of
  rest and the length of the work year (150 to 350 days), women's field work, household form and inheritance (how
  holdings divide). Each is a data field on a people with one named channel into the function, with sources;
  never a bonus for a culture.

The shape, as the research found it. There is one functional form, and its curvature, ceiling, level and customary
days of work a hectare are data for each farming system: no single curve fits the world. The lower Yangzi made
about nine times England's output a hectare at about nine tenths of its output a day (Allen), which a curve that
flattens as early as dry grain's cannot give. Dry grain bends early (doubling the days on full land adds about a
quarter), wet rice late (about three eighths, with a ceiling near three times custom), shifting cultivation and
herding hardly respond to more hands at all. So:

- The argument of the curve is **days worked against the system's custom** (about 40 a hectare for dry grain, about
  160 a crop for wet rice), not hands against 1337. Part of the work scales with the crop and not the area, so a
  practice that doubles yields raises output a day by only a fifth or so once hands come to the land.
- Most of the difference between places is **the system and its water**, not density. Malthus and Boserup both
  hold in one model if a denser people can change to a more intensive system at a cost in days and works.
- **Works change the area in each water class** (rain-fed, irrigated, paddy, terraced) and the system that can be
  farmed on it; a work in poor condition serves less area; no work multiplies yields. The river and canal works of
  the bureaucracy design are this same model.
- **Weather, climate, soil and technique move the level;** draught and tools shorten the days a hectare needs.
- A full country gains little from more people and much from a canal, an empty one the reverse, and a plague, a
  war or a century of neglect each lower output by a different, visible route. Seed and feed come off before
  anything is eaten or sold (eaten seed shrinks next year's sowing), and a barn loses about a tenth a year.

Other lines of work follow the same rule with their own arguments: herding (pasture, herds, water, range),
mining (ore fields, depth of practice, drainage works, timber and labour: money, §5.14), crafts (workshops and
tools, skilled hands, materials bought from stocks that exist, and buyers), carriage and trade (roads, rivers,
ports, animals and ships, and goods to move), building (hands, materials, masters).

**Buildings and works are capital with owners** (D9): they are built out of labour and goods that exist, by
someone who expects a return (a lord's mill, a monastery's drainage, a village's tank, a crown's canal, a town's
harbour), kept up or neglected for reasons, and destroyed by named events. The great hydraulic systems (the
Nile, Mesopotamia, the Yellow River dykes and the Grand Canal, the Khmer reservoirs, the valley of Mexico, the
Andean terraces) are starting data in the gazetteers (Phase 6c), and their upkeep is a standing charge on
whoever rules there.

**Later: war on the things output is made of** (owner's direction; only after the stocks above exist and are
right). Today devastation is one number from 0 to 1 on a province that foraging and raiding raise and that
scales output (§5.5). When land, works, herds, stores, buildings and households' wealth are stocks, war acts on
them by name and the number goes:

- *Foraging* takes food and fodder from the stores and herds that are there, feeds the army with it, and leaves
  the country that much poorer; what an army cannot find it cannot eat.
- *The chevauchée* is a decision to burn and drive off: barns, mills, standing crops, plough teams and villages
  are destroyed or carried away as plunder, the lord's rents fall the next year, and people flee to walls.
- *The sack of a town* destroys buildings and stocks, kills and scatters people, and moves wealth to the men who
  took it. It happens by order, or without one when a commander cannot hold unpaid mercenaries or irregulars
  (the sources of men and their pay: armies by source), so control of one's own troops is a cost and a risk.
- *Works neglected or cut in war* (dykes, canals, terraces) fail by their own rules and take years to restore.

Recovery is then not a timer: it is rebuilding with labour and goods, restocking herds, and people coming back.

**Order of work** (stages P1 to P6 in the design). (1) Crops by farming system: quantities of goods from land,
water, days and technique, on the land stocks that settlement builds; it replaces the fixed food per job and makes
wages' land factor a ratio read from production. (2) Soil as a yearly state. (3) Works as stocks with owners,
upkeep and failure; they may come before pop wealth if their days come out of the slack season and are counted.
(4) Hands from the age and sex structure (needs family's first stage). (5) Draught and tools from the bands'
stock, and incentives from tenure and taxes (after wealth's first stage). (6) The other lines of work as recipes
with named limits: capacity, days, inputs, buyers. Each stage behind a switch, measured, then optimised.

**Tests.** With dry grain and 1337's days, production gives exactly what settlement gave. Double the hands on
full land: output rises by about a quarter in dry grain, by more in wet rice, and by nothing past the ceiling. Take
the same share of hands from a dry-grain and a rice province: output a day rises more in the first. Eat the seed
after a harvest at half: next year's sown area shrinks. Dig a canal in dry country: the watered area rises and
people follow. Shift the burden of upkeep onto villages that have lost their people: canals silt within years and
the land goes back to waste (Egypt after the plague). Kill a third of the adults and no children: output a head
falls, where killing a third of every age leaves it higher. Put land under a share rent: days and manure on it
fall and it yields a tenth to a quarter less; give the tenant the landlord's stock and the gap closes; a fixed
rent does neither. Take the oxen: the same people on the same land grow less the next year.

Sources (status in `docs/research/production_and_works.md`): Broadberry and others on English output, Clark on
labour inputs, Borsch on Egypt's irrigation after the Black Death, Buck's survey of Chinese farms, Li and van
Zanden on the Yangzi, Kumon, Munro and Bogart were read; Allen's comparison of England and the Yangzi, Shaban on
share tenancy, Langdon on draught animals and Bentzen and others on who controlled irrigation are at second hand;
Bray, Elvin, Stiglitz, Cheung and Chayanov were not read. Yields for the Mediterranean, India, Africa, the
Americas, terraces and qanats are placeholders, marked in the design; the ceiling itself has no series behind it
and is a parameter to test.

**Where it stands (17 December).** Stage P1, crops by farming system, is built behind a switch, off: twelve systems
as data (levels, days of work a hectare, returns to hands), output from land, days worked, climate and technique.
It reproduces the right orders of size (doubling hands gives ×1.23 in dry grain and ×1.37 in rice; yields a hectare
fall 14% after the plague; England's arable is 5.5 million hectares against about 4.7) and it makes the plausibility
rows worse, for two reasons that are missing systems: nothing carries a household from a bad harvest to the next
(seed is a fixed claim on a harvest that moves with the weather, and the hungry eat it), and arable has nothing to
retreat into when hands are scarce (no pastoral use). Both are being built (stores, seed advanced as a claim, stock
slaughtered; grass against plough by returns), with systems for herders, foragers and dry millet that the
gazetteers found missing. A third of its numbers are still placeholders from memory, marked.

**Stores and herds as built (17 December, later; still off).** Stores sized by the evidence (a twentieth of a
year's need: McCloskey and Nash), seed advanced as a claim in kind on a named creditor, a herd in livestock units
that is eaten before the seed, grass systems on the herders' days. Famine after the plague against before and
arable sixty years on are back in range; carry-over is 0.65 months against about 0.6. It stays off (80 rows out of
range against 74 with it off; England's ration 1.48 against 0.9 to 1.4), and names two causes that are the next
stage: jobs are filled in a fixed order with pasture last, so grass feeds fewer after the plague where it should
feed more, and the wage 25 years on rises to 1.21 against 1.5 to 2; and grass is counted as food only, so land
never turns to grass by rent. Next, in order: crops held by peoples and passing by contact (which is also how
maize and cassava will cross the ocean); a household's days going where a day returns most, with custom's drag;
herds as stock by kind whose wool, hides, meat, dairy and draught are priced on the markets. One more gap is the
markets' and not production's: a poor year raises the price of grain by a fifth where the evidence has a half to
double, with stores already as small as the sources say.

**Crops by peoples and hands by return as built (17 December, later; still off).** A farming system needs its
crops as well as its climate, and peoples hold crops (agreement with the gazetteers 5,812 of 7,884). Hands
divided between plough and herd by what a hand returns (`production_hands`, off) start in the evidence's
direction and end against it: grass feeds more eleven years after the plague and less after thirty, and famine
after against before goes from 0.55 to 0.72, because most grass is worked below its floor and a herd's worth as
the bad year's store is not in a hand's return. The wage 25 years on is 1.23 with production against 1.55
without, and the decomposition names four terms with four cures: food a land hand (days moved to grass, valued at
market), the order jobs are filled in, a wage rule that reads income a head and not a day's hire (a market for
hired days, from family's households), and rents that fall while the share kept does not. The price in a poor year
is damped first by a price curve flat above 1.3 rations when a normal year sits at 1.17. Next (under way): herds
as a stock by kind, their products sold at their price, draught as ploughing days, feed by season; then what
makes the price of grain (uses beyond bread, stocks carried and released, the cost of carriage), not a steeper
curve.

**Herds as built (17 December, later still; off, `production_herds`).** Ten kinds of beast by province, each with
births and deaths, a carcass, a fleece, a hide, draught and dung. The land's carrying sets the herd and the year's
feed, the worse of the grass's year and the winter's hay and straw, decides what is born, sold and killed. A team
lost raises the days a hectare needs. The hungry eat pigs and sheep first and the team last. A herding hand's
return counts the herd it rebuilds, the herd being both capital and the bad year's store. With that the land goes
to grass after the plague and stays: famine after against before is 0.32 where crops alone gave 0.51 (evidence
under 0.6), and livestock a head doubles as England's did (Campbell). It stays off for three things it shows.
The wage 25 years on falls further, to 1.17 against 1.5 to 2, with more hands on the land, where grass in history
needed a fraction of the plough's hands (being examined: herders a beast against the manorial accounts). Famine
before the plague is worse, the herd being eaten in the crowded years; whether that is a start out of balance or
the spiral of 1315 to 1322 (beasts eaten, teams short, harvests smaller) is being measured. And a kind with
plentiful grass has no bound: 102 million llamas on the globe. **What the beasts make possible, to build on them
(coordinator's additions, each to be researched before it is designed):**
- *A murrain* is a disease whose hosts are beasts (the seam exists). The cattle plague of 1319 to 1320 killed
  about three fifths of England's bovines (Newfield; Slavin), and the wet years of 1315 to 1317 brought sheep
  murrain. Weather, then sickness of beasts, then teams and dung, then harvests and wool for export: a chain
  through four systems with no event in it. It belongs to the disease system once its routes are settled (§5.4).
- *Carriage.* Pack and cart beasts are what a caravan and a road's traffic are made of: camels for the desert
  roads, oxen and horses for carts, mules for mountains. The cost of carrying goods overland, which the markets
  now take from distance and terrain alone, should come from the beasts a region keeps and their feed on the way.
- *War.* Mounts, remounts and baggage are herds: a steppe host is its horses a man, a chevauchée needs remounts,
  a siege train needs oxen, and an army eats and takes the beasts of the country it crosses (the future work on
  devastation, as directed, has its object here). Armies by source should draw horses from where they are bred.
- *Wealth.* Beasts are the chief movable wealth of most households and peoples (bridewealth, tribute in head,
  raiding for stock): the bands' ownership, ties paid in beasts, and raids as ventures all want this stock.

**The price of grain as built (17 December, evening; `production_grain`, off).** Demand is bread (inelastic) plus
the uses beyond it (ale, the beasts' grain, a better diet; elastic); within a market grain moves each month
toward one town price, each province inside its band of carriage; holders carry a cheap harvest toward the next.
The rise in a poor year goes from 0.33 to 0.47 against Clark's 0.59 for England, a province's price follows its
own harvest less (−0.37 to −0.22; Clark about 0), the trap in which a failed crop left no seed for ten to twenty
years is gone, and the real wage 25 years after the first wave reaches 1.32 on the generated world and 1.45 on
Earth (evidence 1.5 to 2). Carry-over is a third of a month against Clark's one to one and a half, the carry
being too dear at a constant 10% interest and 10% loss: the rate belongs to credit. The herds at the start are
now bounded by the herders who keep them (llamas on the globe 102.6 to 50.7 million). Found and next: continental
dry-grain provinces begin at 0.86 rations in their own normal year, the first link of the chain the population
diagnosis names; and the price between markets is still the old curve.

**What feeds a great town, measured (17 December, evening; `docs/research/towns_grain.md`).** With the town
record on or off the great towns emptied within five years (Paris's province 369 to 205 thousand, Cairo's 498 to
235). Taken apart town by town before anything was built:
1. By default grain did not move inside a market at all: the harvest routes carried 3 to 12% of what Paris, Delhi
   and Cairo wanted, under a cap with no source. With the grain switch these towns eat.
2. Between markets the volume a link may carry was a share of the people at its ends, where it should be what
   boats, beasts and ships can lift in the season. Built (`towns_carriage`, off): Paris, Cairo, Hangzhou and
   London then hold hunger under 0.04, and a lost sea link raises the price within a season. Where no beast
   carries, porters must (Mesoamerica, the Andes); the sea in winter is a share that still sails, not a closure.
3. With carriage that works the country's famine deaths rise by a third, because the model's grain is one pool
   that the price can draw to the bone. In the record what left a village was held by others than those who ate
   (rent in kind, tithe, the demesne, the larger tenants: 30 to 40% of the crop by value in southern England,
   about half under sharecropping). So the harvest is to be split into the household's keep and the marketable
   part by tenure, a household that runs short buying back; this is also where a famine beside full granaries
   comes from.
4. The geography knows navigable water by discharge alone: the Thames at London does not count, and Hangzhou and
   Dadu have no water. A world rebuild (under way) records where boats went, tidal reaches, and canals as works
   with dates.
5. A fed town still empties, because the model has no account of what a town lives by: two thirds to three
   quarters of the burghers of the thirty largest towns have no work at the start.

*Coordinator's addition, now designed (`towns_work`, `docs/design/towns_work.md`):* a town's work rests on income
drawn from outside it (the rents, tithes and taxes spent at a seat, a court, goods made for sale elsewhere,
carriage and exchange) and on the trades that serve its own people, which scale with that income. A town that
loses its court or its trade then loses its people within a generation, and one that gains them fills. The start
lacks the seats that spent in the great towns (branch governments, lords' town houses, sees, customs houses),
most of all in China, and gets them as data with sources. *A lesson kept:* the great towns, the workless
burghers, the 0.86 rations and the firms' goods were each a start out of balance, seen only when someone asked
why a later number was wrong. A report of each system's drift over the first one, five and ten years with
disease off is queued, so that the start is checked as a state the systems would hold.

**Where the population chain stands (17 December, evening).** With family as the demography the generated world
still ends four centuries at a third of its people and Earth at four fifths, with natural increase of 9 to 12 per
thousand a year after the first century, above England's. What holds the people down is no longer births, land or
bread: the later plague takes 9 to 10 per thousand a year in every century, about twice the evidence, and it does
so with family off as well. So the returns of the sickness (§5.4: where it comes from, what carries it across a
winter, how often it comes back) are now the first link, and the start's balance in grain the second.

---

## 6. Roadmap

Rough sizes assume **one developer, part-time**. Treat them as orders of magnitude, not commitments.

### Phase 0: Setup (days)
- Make decisions D1–D8. Write the pillars (§1).
- Set up the repo layout (§3.1), the Godot .NET project, the sim library and the test project, and get it building.
- Hand-draw a ~200-province test map (two small continents, some sea, a few lakes).
- **Done when:** `dotnet test` passes, and the Godot project opens and runs an empty scene.

### Phase 1: Map prototype (2–4 weeks)
- Map preprocessing script, ID texture, palette shader, borders, pan/zoom camera, hover and click picking.
- Two map modes (political, terrain) using placeholder data.
- Stress test: a generated 5,000-province map.
- **Done when:** clicking a province shows its name and owner, map modes switch instantly, and the
  5k-province map holds 60 fps.

### Phase 2: Simulation skeleton (2–4 weeks)
- Data loading and validation, entity arrays, tick loop with date/speed/pause, command queue,
  sim events, modifier system, **save/load**, seeded RNG.
- A headless runner: `sim run --years 100 --seed 42`.
- **Determinism test:** two runs with the same seed give the same state hash (runs in CI).
- **Done when:** the date advances in the UI, you can save and reload mid-game, and the determinism test passes.

### Phase 3: Economy v1 (3–5 weeks)
- Pop groups and growth. **Jobs v1:** each location offers land jobs from its terrain and resource, buildings add
  jobs for given classes, pops fill the best jobs open to them, and the rest are unemployed. Output comes from
  filled jobs at fixed goods prices, taxes are a share of output, and the budget runs monthly. No wages yet.
- UI: top bar (date, speed, treasury, manpower), province panel, country panel, **tooltip breakdowns**.
- **Done when:** a country's treasury rises and falls for reasons you can trace in tooltips, and a new
  building only pays off if the location has the workers to staff it.

### Phase 4: War and AI v1, the MVP (6–10 weeks)
- Armies, recruitment, pathfinding, battles, sieges, occupation, war declaration, war score, peace treaty UI.
  Recruitment can stay direct for the MVP, but every regiment records its source (crown, lord or company) so
  levies can replace it in Phase 6.
- AI v1 using the same commands as the player.
- Main menu, country selection, save/load menu.
- **Done when:** you can start as any country, conquer neighbours, lose to AI that fights back, and run
  a 100-year observer game without crashes. **This is the first real playtest.**

### Phase 4b: Hook prototype (3–5 weeks)
- Characters (§5.3) first: lords need heads, heirs and houses that die out.
- A rough version of D11, because the hook depends on it: 3–8 lords per country holding locations, loyalty
  with reasons, wars that need backing, and contingents that take objectives and go home when their service ends.
  Designs: `docs/design/realm.md`, `docs/design/armies.md`.
- **Done when:** observer runs show lords backing, refusing, defecting and going home in ways that fit the
  period (§9), and a player can tell from the tooltips why each lord did what it did. Judge it by plausibility,
  not fun (pillar 6): if it doesn't hold up against the history, rework the model.

### Phase 5: Diplomacy (4–6 weeks)
- Claims, disputes, truces, marriages, guarantees, alliances and calls to arms. A league needs a shared
  aim and members willing to contribute. Members can seek separate terms.
- Show whose interests are at stake, what a court has heard, and which concession could change its answer (§5.10).
- Log conquest prospects beside current declarations: purpose, campaign bottleneck, likely settlement, receipts,
  holding requirements and cheaper alternatives. Do not change the war decision until the forecast is calibrated (§5.11).

### Phase 6: Depth layer A: people and authority (10–16 weeks)
- Replace the Earth start's generic local proxies with the historical governance ledger: resolve every province's
  holder and channel-specific arrangement from title, region and jurisdiction records; materialise towns, church
  lands, orders and governorates in their own systems; publish read/inferred/fallback coverage. Generated worlds keep
  realm-type grammar.
- Lords in full (D10, D11, §5.1), building on the Phase 4b prototype: holdings, privileges, loyalty with
  reasons, levies and hired companies, castles, private wars, policy reach, defection, conquest that keeps
  local lords, homage with specific rights and duties.
- Estates and privileges. Building ownership (D9): lords, the church and towns take their buildings' profits
  and build new ones through the same commands as the player. Wages and living standards feed satisfaction.
- Grip spreading from each holder's seats, with the crown's share set by obligation and compliance (§5.2);
  royal officials as holders. Unrest and rebels, migration; grip, culture and religion map modes.
- Disease (§5.4) and campaigning (§5.5): epidemics, supply and attrition, seasons, devastation.
- **Done when:** a 100-year observer game shows realms centralising, fragmenting and changing hands, and
  every defection or revolt can be traced to its reasons in tooltips.

### Phase 6b: Realism expansion (§5.6)
- In order of dependency: harvests, finance, diplomacy, geography layers and the chronicle first (independent);
  then armies by source, wages and rents, the church, towns and assemblies on top of the realm; then contested
  succession, ransom, risings, the sea and battle detail; orders and news last, because it changes how every
  other system is commanded.
- Each lands with research, a design note, plausibility rows and tests. **Done when:** the plausibility report
  is green on high-confidence rows over four seeds and the post-plague chain (§5.6) shows up unscripted.

### Phase 6c: The real world in 1337 (design: `docs/design/earth.md`)
- A second world beside the fictional one: real coasts, relief, rivers and climate from public-domain geodata,
  provinces generated by our own code, and a historical start (polities, rulers and houses, great lordships,
  cultures, religions, populations, wars) written as a gazetteer by latitude and longitude. **The world is the
  whole Earth** (owner's direction, 16 December), so nothing is "off the map": no system may use the map's edge as
  a source or a sink. Build order: the western Old World (built: Iceland to the Indus, the Sahel to the Arctic),
  the rest of the Old World, the Americas and Oceania. **Where it stands (17 December):** the whole globe is a
  world of its own (`--world globe`, to take the name `earth` when the ids are swapped), rebuilt from all
  fourteen gazetteers: 18,496 provinces wrapping east to west, 2,194 countries and peoples, 391.8 million people,
  none left unplaced (341 million in the gazetteers' realms, 42 million in 1,381 tribal polities, 6 million on
  unheld land); small islands are provinces of their own. Its climates are corrected against stations (70 of 87
  in the right class) and its seas carry monsoons, currents and ice as data. It costs about half a minute a
  simulated year, the courts' decisions the largest share (being profiled). What a court lacks is knowledge of
  far places, not map: each realm has a known world that grows by people who went and came back (design:
  `docs/design/known_world.md`; stages KW0–KW5; the shadow and the second stage are built, off: under it a
  court can declare on, embargo or send to only those it has a report or an itinerary of. Measured, no war is
  refused, since the courts' candidates are neighbours; what goes is the alliance with a realm known by rumour,
  180 of them in twenty years on the globe, and what still acts at a distance is trade, which is the markets' and
  unfiltered). What the rebuilt globe showed: sea links that counted zones reached 3,500 km of open ocean, so who
  sails where now comes from the ship, the wind, the season and a way home (**sea passages, built 17 December, on
  where a world has sea climate**; `docs/design/sea_passages.md`): a people's sea tradition is data (how close to
  the wind, how many days from land, how it finds its way), a passage is sailed leg by leg in the month's winds
  and must have a way back within the season, and the 51 passages of 1337 that the research names are all met,
  from the monsoon crossings to the Greenland run, with no ocean crossed that was not. Sea links fall from 22,353
  to 2,857 and sea trade from 42% to 21% of trade between markets; 135 markets lose their only sea link. Next
  there: a tradition as practice that improves by use and passes between peoples who meet (§5.7), which with
  ventures and the known world is how an ocean crossing becomes possible without a date. And farming systems
  followed climate alone, so rice grew wherever it rained enough: a system needs crops that its people hold
  (§5.15, built, off).
- What the whole Earth asks of the rules: crops, animals and diseases as data on places and peoples, carried only
  by people; seasons by true latitude; winds and currents as sea data; ventures (§5.9) revised from records
  beyond the map's edge to attempts on real seas and shores.
- **Done when:** `--world earth` loads, validates and runs 400 years, and an independent review of the borders
  and rulers against a historical atlas finds no gross errors. And nothing in the opening of the oceans is tied to a
  year: a run with the calendar shifted by a century ends on the same state, and across 20 seeds of 400 years the
  long-run report shows when, if ever, the Atlantic, the Cape route and the Pacific return were opened, by whom
  and why.

### Phase 7: Depth layer B: economy and narrative (8–12 weeks)
- Goods and markets with prices (wages and building profits now follow them), trade between markets, technology/innovation spread,
  decisions with conditions, costs and effects (no event chains, pillar 7).

### Phase 8: Content (open-ended)
- Refine the historical map, countries, characters and starting ties. Compare headless runs on both maps
  for durable expansion, fragmentation, economic collapse and recovery.

### Phase 9: Polish and release
- UI/UX overhaul, terrain art, map labels, audio and music, tutorial, performance profiling, modding docs,
  store page.

**The MVP (Phases 0–4) is several months of part-time work. The full list is years.** Re-check
scope after every phase.

---

## 7. AI approach

**One set of rules for every court.** The player supplies the crown's priorities and decisions. Elsewhere
a small C# planner does that job. Each office, lord or body decides for itself when its information, rights
or resources matter. Only the people involved in a question need to deliberate. A court costs nothing in
model tokens, including in a 400-year observer run.

- **Initiative.** A creditor calls in a debt, a town petitions to reopen trade, a lord offers service for a
  grant. A councillor can bring the ruler a proposal that serves their own house. Offices and assets give
  people options. Temperament colours how they choose among them (§5.8).
- **Authority.** The crown can act in person within its rights (D11), name a delegate, set a limit and
  reserve a decision. A chancellor can promise only what the mandate covers. The lord who must deliver can
  still refuse. Use the same command checks for a player, AI ruler and delegate.
- **Knowledge.** Give each decision maker dated reports and the commitments they know of. Local action
  continues under standing instructions while dispatches travel. Explain the advice from those reports.
  Keep hidden interests and the true state available for observer diagnostics.
- **Choice.** Compare a few feasible offers with doing nothing or continuing the present course. Use the
  actor's own interests (§5.8), binding consents, available funds and due dates. Save the bargains made.
  Their performance changes who will extend credit, serve or trust the envoy next time.
- **War.** Review a war when a claim, threat, petition or opportunity supplies a concrete objective and sponsor.
  Compare whether each objective can be taken, kept and paid for under several forms of rule. Geography limits
  the campaign, institutions determine delivery, and the ledger identifies who gains and pays (§5.11).
- **Time.** Keep daily operations local and cheap. Stagger strategic reviews, and reconsider a live question
  when a relevant report, offer, succession or deadline arrives. Only the player's court needs dialogue and
  detailed presentation. [Court design and cost comparison](docs/design/court.md).

---

## 8. UI plan

This genre is largely UI. Budget for it from the start.

- **MVP screens:** top bar, province panel, country panel, army panel, war/peace dialog, map-mode bar,
  notifications/outliner, main menu, country select, save/load.
- **The realm's business** shows the proposal, competing advice, authority to sign, when a reply is due and
  who will carry it out. Keep the original estimate alongside what was delivered. A standing instruction
  handles routine cases. Bring exceptions back to the ruler.
- **The war council** shows the purpose, promised forces, route and season bottleneck, first cash failure,
  intended settlement, first-year and ten-year flows, supporters and opponents, and what could change their advice.
- **The settlement view** keeps occupation, sovereignty and government separate. For each acquired region it shows
  who holds the forts, collects each due, keeps the register, judges, consents, supplies troops and guarantees local
  law, plus the time, cost and opposition to changing that arrangement. It never shows an integration percentage.
- **The local-government view** uses the same rows in 1337 and after a conquest: current holder and delivery chain,
  the dated source of starting facts, later acts that changed them, current net receipts and burdens, and previews of
  who gains, loses, supports or can obstruct each targeted reform.
- **Nested tooltips** show the terms of an agreement separately from the court's forecast of compliance.
- Build a small set of reusable widgets early: stat row with breakdown tooltip, sortable table,
  icon+value, modal dialog. Every panel then becomes a composition of these.
- Write UI theme constants (fonts, colors, spacing) in one place so the art pass later is a reskin,
  not a rewrite.

---

## 9. Testing and tooling

- **Unit tests** for formulas (combat, income, pop growth, modifier stacking).
- **Determinism test** (Phase 2 onward). Save during negotiations and resume to the same outcome.
- **Paired tests.** Keep borders fixed and change a toll. Keep the toll fixed and change the title. Give a
  councillor kin on one side, then remove their authority. Check which decisions change and why (§5.10).
- **Person tests.** Give a king a comrade from a shared campaign, then remove the campaign: only that lord's term
  changes. Swap a gifted ruler for an ordinary one under personal and under institutional rule: the difference
  shrinks as offices deepen. Run with persons on and off: everything outside them hashes the same until a consumer
  is moved (§5.12).
- **Conquest tests.** Change one route, local ally, fleet, fort, privilege, creditor or religious policy at a time.
  Check that feasibility, delivery or return changes for the named reason, while splitting the same land into more
  provinces changes nothing (§5.11).
- **Consolidation tests.** A transfer preserves every institution not named in its terms. Direct seizure initially
  produces less regular revenue and more enforcement work than confirmed local rule; only staffed, funded projects can
  reverse that result. Tax collection can devolve while military command centralises, and both survive save/load.
- **Soak test:** a headless 200–400 year AI-only run on every significant change. Fail on
  exceptions and on invariant violations (negative pops, provinces without an owner…).
- **Divergences are diagnosed, not patched.** When a run departs from the record, do not turn a constant until the
  number fits or add a rule whose purpose is the missing outcome. Decompose the aggregate by cause, place and
  decade; ask what is missing or mis-set at each scale (the household and holding, the region's markets, routes and
  disease pool, the world's bullion, climate and long trades); name the mechanism history gives, with its source;
  change the mechanism in the system that owns it. A composite problem (a population that never recovers, a map
  that never moves, a state that never grows) may need several systems before the progression looks reasonable at
  all, and a row left out of range is better than one brought into range by a compensating error. The first
  full-span run and its diagnosis: `docs/reviews/long_run_400y.md`.
- **Stats dump:** the headless runner writes yearly CSVs (country sizes, treasuries, wars) so you
  can chart balance over time.
- **Historical plausibility runs:** observer games checked against the period: how often lords change sides
  or refuse the levy, how long armies stay in the field, whether and how fast crowns centralise, how often realms
  fragment, and whether strong and weak crowns stay different (§5.1). Tune toward the history.
- **In-game debug console:** commands such as `own <province> <country>`, `money 1000`, `observe`, and `tick 365`.

---

## 10. Risks and mitigations

| Risk | Mitigation |
|------|------------|
| Scope creep (the main risk) | Each phase ends with something playable. "Later" columns stay later. Re-scope at every phase end. |
| UI takes far longer than expected | Reusable widgets, placeholder art, theme constants (§8). |
| AI is weak or does stupid things | Same command API as the player; observer mode; reasons logging; start AI work in Phase 4, not at the end. |
| Performance collapses as depth grows | Data-oriented arrays, staggered AI, aggregated pops, profile each phase against the 5k-province stress map. |
| Determinism breaks silently | Hash test in CI from Phase 2; ban `Dictionary` iteration and `DateTime.Now`/unseeded RNG inside `/sim`. |
| Map content is a slog | Fictional test map until systems are solid; a validator script; draw over public-domain geography. |
| Conquests accumulate too easily or the map stagnates | Trace campaign bottlenecks, settlement form, receipts, holding costs, obligations, reversals and survival through succession. Compare both worlds and several seeds. Investigate which interests and bargains made growth possible or impossible (§§5.10–5.11). |
| The jobs economy is hard to balance and hard for the AI to read | Build it in steps (D5). Log employment, wages and estate investment in the yearly CSVs. Give the AI simple signals (unfilled jobs, unemployed pops, profit per building) instead of making it model the whole economy. |
| Lords make the realm hard to read, or betrayal feels arbitrary | Loyalty always shows its breakdown; warning signs come before a defection; the player has visible levers (grants, patronage, marriages, offices). Tune in observer games. |
| The simulation drifts from history (lords too obedient, crowns centralising too fast or all the same way) | Realism is the test (pillar 6). Check observer runs against the period (§9) and the reading list, and tune toward the history, not toward comfort. |

---

## 11. Staying original

Game mechanics in a genre are fair to build on. The specific expression of another game is not.

- **Do:** use real history (it's public domain), common genre conventions (provinces, real-time with
  pause, map modes, estates as a historical concept), and your own names, art, UI and data.
- **Don't:** use Paradox's names or branding ("Europa Universalis", their logos), extract or copy their
  map/province files, icons, art, music, text or data tables, or copy their UI layout pixel for pixel.
- Do not blindly copy mechanics. Reason about mechanics that would help reach our goals instead. This also helps with the "hook" in §1.

---

## 12. Next steps

Test the court and diplomacy proposal (§5.10, §7) in four steps.

1. Separate starting claims from actual transfers. Check the opening diplomatic assessments on Earth.
2. Show two councillors' advice on one existing peace offer alongside the current decision. Check the
   estimates against subsequent receipts and costs without changing the simulation.
3. Give the envoy a limited mandate and let a local holder bargain. Follow the settlement to its first
   payment. Apply the same rules to AI courts, then test how affected outsiders respond.
4. Compare the new decisions with the old ones on both maps before retiring the shortcuts. See the
   [experiment and acceptance tests](docs/design/court.md).
5. In parallel, log one [conquest prospect](docs/design/conquest.md) beside every current war target. First replace
   gross population with controllable receipts and campaign bottlenecks; add alternative forms of rule only after
   the shadow forecast explains the cases the current decision misses.

**Where these stand (17 December; `docs/design/court_experiment.md` §1–4, `docs/design/conquest_shadow.md`).** All
five are built and measured; nothing has been retired on the strength of them yet.

- *Steps 1–3* are merged; commitments sit behind a switch, off (mod `court_on`).
- *Step 4, the comparison.* Counting a cession as a threat only for those with a stake in it (who gave the land
  up, lost it before, claims it or guarantees the giver) takes the threat's growth term from a quarter of all
  pairs of courts to one in a hundred, and halves the alliances formed. A holder settled over his head is
  aggrieved and about half leave. Half of the payments promised for a term are broken, probably because the
  instalment is not among the expenses the budget reads. So the new reading explains what the shortcut missed, and
  moves diplomacy a long way: it stays off until alliances and guarantees have a historical anchor to be measured
  against. The common fear can leave opinion now.
- *Step 5, prospects.* The forecast of "can it be taken" reads the forces that would come by source and the money
  to pay them; "is it worth it" reads controllable receipts and land in use. On paired runs, three in ten wars the
  present decision starts are ones the forecast calls untakeable, and they take land a third of the time against
  two thirds for the rest; three in four take land that never pays the crown within ten years. Letting the AI
  read the forecast is built behind a switch, off, because wars on the generated world are already under the
  historical band and what makes courts seek war (claims, succession, plunder, tribute) has not been examined.
- *What follows from them:* finance counts a promise as an obligation; ties and tribute as the alternative form
  of rule for peoples a court does not possess (under way: `orders.md`, first item); the routes the forecast
  misses on Earth (allies' sea lift, passage); the other side's numbers read from reports, not the true state
  (the known world, `known_world.md`).
- *Why wars begin (17 December, later; `docs/research/war_motives.md`, `docs/design/war_motives.md`).* Examined.
  Today a court goes to war by a monthly chance once set to match a count of wars, with every motive a multiplier
  on a draw that happens anyway; two thirds of the generated world's wars are justified by a cultural majority
  across a border, which is the nineteenth century's cause, and tribute is never an aim. The evidence asks for
  something else: wars open on occasions (a ruler's death roughly doubles the chance that neighbours attack:
  Kokkonen and Sundell 2017), most violence is below war and begun by lords and peoples, not crowns, what is
  taken depends on where wealth lies (land and office, people, stock), broken ties start raids, and those who
  gain are not those who pay. So the design gives each party inside a realm its own stake, lets the court weigh
  them on an occasion, makes raids, feuds and tribute and punitive expeditions ventures that crowns license, buy
  off, join or punish, and ends with the chance deleted. Seven stages, each in shadow first. **The first is built
  (17 December, a shadow, off):** stakes and occasions are logged beside the present decision. It found that a
  fifth to a quarter of the courts' wars on the real maps open on no occasion at all; that a ruler's death raises
  attacks by 1.29, under the evidence's doubling; that the forecast's "can be taken" is right in about seven
  cases of ten; and that the stake as first built would begin eight to twelve times today's wars, because it
  counts the war rate as income and defeat as free. **The second stage's first part is built (17 December,
  evening; still a shadow):** the stake reads the record of the AI's own wars (the chance by the target's size,
  what peaces took, what wars cost on the books), and its go's now win as often as it expects (66% of 70) and
  are 0.7 to 1.7 times today's declarations a world-year where they were eight to twelve. But fragmented and
  parliamentary realms still begin three times too many, and two terms are missing: what lords and estates will
  turn out and grant for this war, and what a lost war costs the ruler himself, which the simulation leaves free
  (risings follow 5.8% of lost wars and 12.2% of won ones). The second part (under way) lets a war begin on an
  occasion by those whose consent it needs, with the monthly chance gone; asks the estates about a war not yet
  begun; and treats defeat as facts in each lord's tie to the ruler (a call answered that ended in loss, ransom
  or land gone) that weigh on his next answer, on a rival claimant's hearing and on the next grant, with no score
  of legitimacy. Devastation and the mounted raid stop at a
  designed seam, as directed. Coordinator's defaults on its open questions, the owner may overrule: a cultural
  majority stops being a justification and becomes a want that needs an occasion; lords begin ventures by their
  own will under any crown; a court ruined by stale reports is the simulation working, provided the player could
  see the reports' age; feud comes before the justice design with a minimal ban and license; holy war waits for
  the church.

---

## 13. Reading list

See [READING_LIST.md](READING_LIST.md).
