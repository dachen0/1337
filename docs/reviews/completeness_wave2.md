# Completeness and player experience, wave 2

Reviewer: agent `review-g`, branch `agent/review-g` cut from `realism` at 3721425. Played through the Godot front end
by automation flags and screenshots, cross-checked against the CLI and two small probe programs.

## Verdict

The game runs, saves, loads and does not leak, every command the simulation offers can be reached somewhere in the
UI, and the finance, diplomacy and market tooltips explain their numbers well. It is not yet playable as a game, for three
reasons. First, every realm starts unable to pay its army: 162 of 162 fictional realms and 311 of 320 earth realms start
in deficit, and nothing tells the player. Second, the decisions that need the player (calls to arms, failing loans, a
succession, a starving army) go by as one log line or a 3.5-second toast, so at speed 4 or 5 the player misses them
and loses allies and money without knowing. Third, there is no realm view: the realm's policies are spread over
province and market panels, the top bar overflows, and fifteen map modes, a 2,000-pixel province panel and overlapping
side panels leave no room for the systems still to come.

## How I played

- Builds: `dotnet build game/Project1337.csproj`, Godot 4.8 mono, `--rendering-method forward_plus`, 1600×900.
- Runs (91 Godot runs; screenshots in `$SCRATCH/shots/`, where `$SCRATCH` is
  `/tmp/claude-1000/s/441966475706/scratchpad`; each finding gives the flags, so every screen can be made again):
  - large realm, fictional world: Vaexedesh (VAE, 87 provinces), seed 1;
  - small realm, fictional world: Beth (BET, 7 provinces), seed 1, including a war against Wetran;
  - earth world: England (ENG, 115 provinces) and France (FRA), seed 1.
- Flags added on this branch (commit c928789, `game/src/Main.cs` only): `--tip=x,y` hovers a point inside the game
  (the real pointer does not move), so Godot opens that control's tooltip, and prints the tooltip text to the log;
  `--panel-scroll=px` scrolls the province panel; `--clicks=a|b|c` sends click groups 20 frames apart, and
  `--clicks-at=N` sends the last group N frames before the screenshot so the game can run after the clicks; the run
  summary now prints working-set and managed memory.
- Behind the screen: `run --years 20 --seed 1 --chronicle ... --country VAE --war-list`; a probe that counts the
  messages a player would see (`$SCRATCH/probe/Program.cs`); a probe that measures every realm's starting budget
  (`$SCRATCH/probe2/Program.cs`).

## Findings, worst first

Severity: **breaks play** (a player cannot reasonably go on, or loses without being told why), **weakens it**,
**polish**. Hours are for one person who knows the code.

### 1. Every realm starts bankrupt, and the game does not say so (breaks play)

- **Claim.** The start armies were sized when 1,000 men cost 0.2 gold a month; `regiment_upkeep` is now 7.0
  (0.2 → 1.0 in 57fecbe, → 7.0 in the crown-finance merge 53836f9). The start setup was not resized. A new player's first month is a deficit
  that empties the treasury in about three months, then automatic borrowing at 16–25%, then forced loans at 15%,
  compounding without limit. Nothing explains this: the toast says "Press Space to start time".
- **Evidence.**
  - `$SCRATCH/probe2`: fictional world, 162 of 162 realms start in deficit, 128 would empty the treasury within six
    months (median 3.5 months), army upkeep alone exceeds income in 152. Earth: 311 of 320 in deficit (median 5.5
    months), army upkeep above income in 118. England and France are among the few that start in surplus.
  - VAE at start: income 43.2, expenses 143.6, of which army 119.0 (`g_03_vae_gold_tip.png`, flags
    `--seed=1 --play=VAE --tip=340,21 --frames=150`). Beth: income 9.3, army 14.0 of 21.2 (`g_07_bet_start.png`).
  - A player who does nothing: VAE debt 1,084 after 13 months (`g_05_vae_d400_fin.png`), 7,108 after four years
    (`g_06_vae_d1500.png`), 69,817 by 1350 at −1,022 a month (`g_26_vae_chronicle.png`), 199,815 after twenty years with
    expenses of 2,665 a month, nearly all interest, against an income of 38 (probe). Beth: 28,191 by 1357 (`g_15_bet_d7300.png`).
  - The AI does what the player is not told to do: the CLI chronicle of VAE (seed 1) says "1.0k men under arms (−94%)"
    in 1337; the CLI shows 162 armies at the start and 30 in 1347.
  - There is no floor. `TroopsUnpaid` (`sim/Systems/Finance.cs:986`) has no caller; unpaid-troop desertion in
    `Campaign.cs:387` and the "In debt" modifier in `Economy.cs:65` test `Treasury < 0`, which can no longer happen
    (the treasury borrows instead). So forced loans pay for any army for ever: the passive VAE still has 17,000 men
    after twenty years, while the AI-played VAE ends with 1,000 (probe). It is an exploit as well as a trap.
- **Fix.** (a) At new game, trim each realm's start regiments to what its budget carries (the AI's own target), or
  rescale `setup.json` armies (2 h, sim/data, not front end). (b) Wire `TroopsUnpaid` into desertion and morale, and
  cap forced loans (2 h, finance owner). (c) Front end: a "months of treasury left" warning in the top bar and an alert
  when it is under six; the army panel and top bar show upkeep as a share of income (1 h).

### 2. Calls to arms expire unseen at speed 4 and 5; the alliance ends and trust is lost (breaks play)

- **Claim.** A call to arms to the player is a log line and a toast ("Answer in the diplomacy panel within 30 days").
  The game does not pause (`Main.CheckEvents` pauses only on messages containing "declared war" and on peace offers;
  the worker's `NeedsAttention` likewise). After 30 days the call is refused for the player ("no answer came",
  `Diplomacy.cs:767`), costing trust and ending the bond.
- **Evidence.** Speeds are 0.8, 0.4, 0.18, 0.07 seconds a day and unbounded (`Main.cs:49`); measured speed 5 is about
  150 days a second on the fictional world and 105 on earth (`g_13_bet_run5`, `g_39_eng_run5`). The call lapses at the
  first monthly pass after day 30, i.e. 30–60 days: 0.2–0.4 s at speed 5, 2–4 s at speed 4. The toast lasts 3.5 s and
  the next toast replaces it. The AI-played Beth received 3 calls in 20 years (probe).
- **Fix.** Treat a call like a peace offer: pause and open a modal with the war, the enemy, the excuse options and the
  trust cost; add calls to `NeedsAttention`. Replace the "declared war" text match by message kinds or a flag on the
  message (2 h, `Main.cs`, `Dialogs.cs` or a new `CallDialog.cs`).

### 3. No realm view; the realm's policies are hidden in province and market panels (weakens it, close to breaking)

- **Claim.** PLAN §8 lists a country panel among the MVP screens. There is none. Realm-wide decisions are placed where
  a player would not look: grain export ban and tax remission in every province's food section
  (`ProvincePanel.cs:473-481`), port quarantine only in coastal provinces' disease section (`DiseasePanel.cs:71-84`),
  duties, staples and embargoes inside the market panel of one's own market towns (`MarketPanel.cs:146-189`). Realm
  totals have no home: revenue by province (the top bar's income breakdown is one line, "Crown's share of output", and
  says "select a province"), manpower by province, army upkeep against income, stores and famine across the realm.
  The diplomacy panel has no list of realms; a foreign court is reached only by clicking its land.
- **Evidence.** `g_02_vae_start.png`, `mont_panel.png`, `g_28_vae_market.png`; tooltip `tip_t_man.txt` (realm
  manpower "Recovers 74 per month. Mostly comes from peasants", no breakdown), `tip_t_army.txt` ("1 armies. Upkeep
  14.00 gold per month", no comparison with income).
- **Fix.** A realm panel with tabs: Overview (income by province, sorted; army and upkeep against income; months of
  treasury; manpower by province), Policies (grain, quarantine, duties, staples, embargoes, tolls: realm-wide, with the
  existing commands), Diplomacy (the present panel as a tab, plus a sortable list of realms) (8 h; see the HUD proposal).

### 4. The top bar overflows at 1600 px and pushes Menu, Ledger and Chronicle off the screen (weakens it)

- **Evidence.** Earth, England in 1348: the heir "Edward of Woodstock, Earl of Chester I, 18" leaves "Chron" at the
  right edge (`g_19_eng_d4300.png`, `mont_eng_*.png`). Fictional VAE with debt: "Gold 0 (−1022.2) Debt 69817" leaves
  "Me" (`g_26_vae_chronicle.png`). "Diplomacy (2 calls to arms)" lengthens it further. Only Esc still reaches the menu.
- **Fix.** Fixed-width cells with ellipsis for the realm and ruler names, debt as a second line or in the tooltip,
  the right-hand buttons anchored right with priority (1 h, `Hud.cs` TopBar).

### 5. Pace and feedback: the log carries little, says it too fast, and decisions do not stop time (weakens it)

- **Numbers** (probe, 20 years, seed 1; "log" is what `MessageLog` would show the player):
  - AI-played VAE: 97 lines (0.4 a month), 14 toasts, 2 automatic pauses, no call to arms. Most lines are building
    completions and family events.
  - AI-played Beth: 75 lines (0.3 a month), 3 calls to arms.
  - AI-played England on earth: 430 lines (1.8 a month, up to 7 in a month), mostly "Courthouse completed in …"; no
    war in twenty years from 1337.
  - Passive VAE (a player who does nothing): 654 lines, of which 563 are "We could not repay…" and "The treasury ran
    dry…" (86%).
- **Real time per game month:** 24 s at speed 1, 12 s, 5.5 s, 2.1 s, and 0.2–0.3 s at speed 5. At speed 5 the
  five-line log turns over in about a second, a toast lives 3.5 s.
- **What is missed.** No alert, pause or persistent marker for: a loan falling due (only "could not repay" after the
  fact), a truce ending (removed silently, `Diplomacy.cs:762`), an army going hungry (only "has melted away" once it is
  gone, `Campaign.cs:465`), the heir's death or a change of heir, the ruler's death and accession (one log line each;
  `g_19`), the capital occupied (`g_52_bet_war3.png`: three of Beth's seven provinces fell without a pause), an
  epidemic reaching the realm. Log lines are not clickable; the chronicle's Entries tab is the only history and it
  files finance as untagged "News" (`g_42_chron_entries.png`).
- **Also.** The player's own declaration of war pauses the game on the next tick (it matches "declared war"): after
  declaring, Play has to be pressed twice (`g_51_bet_war2.png`, `g_52_bet_war3.png`).
- **Fix.** An alerts strip (an outliner) under the top bar: persistent, clickable, grouped items (offer, call to
  arms, treasury under six months, loan due within three months, army hungry, truce ending, succession, province
  occupied), each with its own pause rule the player can switch (4 h). Collapse repeated finance lines into one alert
  with a count (1 h).

### 6. The province panel is one 2,000-pixel scroll (weakens it)

- **Claim.** Twelve sections in one column: header, geography, economy, campaign row, harvest and food (with two
  realm policies), market, pops, disease (with a realm policy), jobs, buildings, military, the owner's diplomacy. At
  900 px the panel shows 640 px; Build and Recruit sit about 1,600 px down. It is rebuilt about once a second while the
  game runs, so a long breakdown closes before it can be read at speed.
- **Evidence.** `mont_panel.png` (scrolled 500, 1,000, 1,600 px), `ProvincePanel.cs:44`.
- **Fix.** Tabs (see the HUD proposal), and rebuild only the sections whose inputs changed (4 h).

### 7. Side panels overlap and Esc does not close them (weakens it)

- **Evidence.** The chronicle opens over the diplomacy panel and over half the army panel, and cuts the toast
  (`g_53_overlap.png`). The character and diplomacy panels share a slot through ad-hoc code in `DiplomacyPanel.Refresh`.
  Esc closes modals, the selection, the chronicle and the ledger, but not the diplomacy or character panel; with
  nothing selected it opens the game menu instead (`Main.HandleKey`, `ChronicleUi.cs:325`).
- **Fix.** One right dock with a single occupant (newest wins, Esc closes it), one bottom-centre dock (3 h).

### 8. Map modes: no legends, half have no key, and the bar is full (weakens it)

- **Evidence.** Fifteen buttons fill the bar from x = 500 to 1590 ("fifteen modes fit beside the message log",
  `Hud.cs:271`); F1–F8 reach the first eight, the other seven have no key (`Main.cs:622`; README lists F1–F8). No mode
  draws a legend: colours are explained only in the button tooltip. Grip, holders, know-how, belief and the sea will
  each want a mode (`mont_eng_1.png`, `mont_eng_2.png`, `mont_eng_3.png`, `mont_vae.png`).
- **Fix.** Grouped modes with a legend (see the HUD proposal) (4 h).

### 9. The earth world's first screen undermines it (weakens it)

- The menu says "A fictional world, 1 January 1337. 320 countries, 5321 provinces" (`g_16_earth_menu.png`;
  hard-coded in `Dialogs.cs` `MainMenuPanel.Build`).
- Regnal numbers count only rulers since the start: Edward III is "Edward I, 25", Philip VI "Philip I, 44", and the
  Black Prince becomes "Edward of Woodstock, Earl of Chester I" because a title is part of his name
  (`g_17_eng_start.png`, `g_18_fra_start.png`, `g_19_eng_d4300.png`; `Characters.cs:739-746`,
  `worlds/earth/history/characters.json` has no regnal field).
- England's own diplomacy panel in 1337 reads "No alliances, truces or bonds" and nothing else (`g_55_eng_dipl.png`);
  the AI-played England fought no war in twenty years (probe). The gazetteer's wars are not read yet (registry), but for the player 1337 opens on
  nothing.
- Paris starts with 331.3k people on room for 117.6k and 51% employed, London 131k on 117.6k and 71% (red on the
  first screen, `g_18`, `g_17`).
- Hundreds of one-regiment armies labelled "998" or "999" cover the Empire and Ireland (`g_19`, `g_39_eng_run5.png`);
  country labels there are unreadable at any zoom that shows them.
- Saves do not record the world. Loading an earth save in the fictional world fails with "Save has 5321 provinces but
  the loaded map has 3971" (`g_36_wrongworld.png`), and the load list does not say which world a save belongs to.
- **Fix.** World name in the menu and the save header, and a world check before loading (1 h); a regnal number
  field in the gazetteer and names without titles (1 h plus data); aggregate army tokens per province and hide small
  ones below a zoom (3 h).

### 10. The hook does not come across (weakens it)

- **Claim.** In the first hour the player recruits, builds, declares war and moves armies by direct order, and the
  armies obey at once. The one strong sign of borrowed power is buried in a tooltip: "Output of our 87 provinces:
  1594.2 gold; 2.7% of it reaches the crown" (`g_03`). The other signs (lenders who refuse, a household that grows to
  fit revenue, calls to arms that bind) are real but appear only as failures. Meanwhile the top bar says "Manpower
  752k / 752k" for France, as if the king could raise that many (`g_18`).
- See "The hook" below for the smallest change.

### 11. The chronicle and ledger cannot explain the debt spiral after the fact (weakens it)

- **Evidence.** The VAE annals for 1339–1350 mention famines and births but not one loan, forced loan or arrears
  while debt grew to 69,817 (`g_26_vae_chronicle.png`); finance messages appear in Entries as kind "News"
  (`g_42_chron_entries.png`; no `ChronicleTag` in `Finance.cs`). The ledger has Crown income, Crown expenses and
  Treasury but no debt or interest series, and its Treasury description still reads "Gold in the treasury at the year's
  end (negative: debt)" (`sim/State/Ledger.cs:269`), which finance made untrue (`g_27_vae_ledger.png`).
- **Fix.** Tag finance messages, add debt, interest and forced-loan series, one annal sentence a year on the crown's
  debts (3 h; `Finance.cs`, `Ledger.cs`; the panels need no change).

### 12. Explainability gaps among the numbers a player relies on (weakens it)

See the table under "Explainability"; the misses are realm manpower, army strength and upkeep against income, the food
price's actual inputs, plague risk, population growth's unnamed "Modifiers: +0.20%", output's satisfaction line, and
prices pinned at the ×5.00 cap without saying so (2 h front end for the realm totals; 2 h in the systems'
breakdowns).

### 13. War and peace dialogs: small errors that cost trust in the numbers (polish)

- "War score: 0% … Our land they hold: +-0%" (`tip_t_ws.txt`).
- Willingness mixes points of view: "Our armies can still fight: −13" and "No army in the field: +20" in one list
  (`tip_t_verdict.txt`).
- "We demand" with nothing selected: "They will refuse. The deal costs them 0%; they accept up to 0%" while "White
  peace" is a separate button (`g_11_bet_peace.png`).
- The AI's offer reads "Current war score: −44% in our favour" and has no breakdown, no reasons and no counter-offer
  (`g_52_bet_war3.png`).
- (2 h, `WarDialogs.cs`, two strings in `Diplomacy.cs`.)

### 14. Small dead or wrong controls (polish)

- "Buy grain from abroad (0g)" disabled with "Not enough gold (need 0)" (VAE at day 90, `g_t_grain.png` and its log,
  flags `--seed=1 --play=VAE --days=90 --frames=150 --tip=198,588`).
- The top bar's net "(−116.3)" and the finance dialog's "(−118.82 a month)" for the same thing (last month against
  now); the dialog's header figure is clipped by its scrollbar (`g_05_vae_d400_fin.png`).
- "1 armies"; "Credit: no willing lender; only forced loans" at day 0 although the towns lend at the first shortfall
  (`g_03`, `g_04`).
- The message log empties on load (messages are not saved) (`g_35_loadclick.png`).
- Fictional data: a "Forest · Furs (price 2.40)" province in "Tropical rainforest, 24 °C, 1960 mm" (`g_38`).
- (1 h.)

### 15. Stability is good (no action needed beyond two hitches)

- No error or warning in the output of 91 runs (`grep ERROR|Exception|WARNING` over `$SCRATCH/shots/g_*.log`).
- Memory is flat over 50 years: fictional 687 MB → 565 MB working set (managed 84 → 70 MB), earth 707 → 633 MB
  (managed 120 → 126 MB) (`g_46`–`g_49` logs). Fifty years take 76 s (fictional) and 126 s (earth) in the debug build.
- Speed 5: 81–91 fps, about 150 game days a second on the fictional world and 105 on earth. Hitches (worst single
  frame, `Perf.Report` in the `g_13`, `g_14`, `g_39` logs): `main.process` 37 ms (60 on earth), `hud.refresh` 42–44 ms
  (65 on earth) when panels rebuild, `overlay.draw` 42 ms on earth; the worker's monthly batch takes up to 148–166 ms,
  off the main thread. Felt as a stutter once a month at speed 5; not worth work before the HUD changes.
- Save from the menu, load from the menu, and two new games in one session all work (`g_34_saveload.png`,
  `g_35_loadclick.png`, `g_38_newgame_twice.png`; saves written under a scratch `XDG_DATA_HOME`). Saves are JSON: 8.4 MB
  for Beth in its first year, 9.8 MB for VAE after 13.7 years, 15 MB for England after 11.8 years.

## Explainability: seventeen numbers

"Sums" means the lines add up to the total shown (checked by hand from the tooltip text the `--tip` flag printed).

| # | Number | Where | Breakdown? | Sums? | Names causes? | Notes |
|---|--------|-------|------------|-------|---------------|-------|
| 1 | Crown income | top bar gold | yes | yes (43.20) | no | one line, "Crown's share of output"; no list by province |
| 2 | Crown revenue of a province | province panel | yes | yes (10% × 1.14 = 11.5%; 55.08 × 11.5% = 6.33 vs 6.31, rounding) | yes | domain rent, taxes, capital, ruler |
| 3 | Each expense | finance dialog | yes | yes (court 14.32 × 0.94 = 13.46; interest 18.41 over six loans) | yes | army upkeep has no per-army lines |
| 4 | Satisfaction | province panel | no (points to pop rows) | – | at pop level | pop rows have a "Target" breakdown |
| 5 | Food price | province panel | formula only | – | no | King's law and examples, not this province's ration, stores and trade |
| 6 | Manpower | top bar | no | – | no | "Mostly comes from peasants" |
| 7 | Army strength and upkeep | army panel, top bar, declare-war dialog | no | – | no | no upkeep in the army panel |
| 8 | Supply | army panel | yes | – | yes | |
| 9 | Attrition | army panel | yes | – | yes | with march speed |
| 10 | War score | peace dialog, panels | yes | yes | yes | "+-0%" |
| 11 | Opinion | diplomacy panel | yes | yes (15 + 10 − 7 + 8 = 26) | yes | |
| 12 | Peace acceptance | peace dialog | yes | yes (−20 − 13 + 20 = −13) | yes | mixed points of view |
| 13 | Loan interest | finance dialog | yes | yes (15.0 + 6.2 − 0.8 = 20.4) | yes | |
| 14 | Plague risk | – | no | – | no | only "Epidemic near" beside the coastal quarantine button; breakdowns appear once an outbreak runs |
| 15 | Harvest forecast | province panel | yes | yes | yes | weather this year, swing, normal harvest |
| 16 | Market price | market panel | yes | yes (0 + 4.64 − 0.30 = 4.34) | yes | does not say the ×5.00 is the cap |
| 17 | Trade flow | market panel | yes | yes | yes | gap, toll, carriage, margin, incidence of duty |

Also: province output sums (49.16 × 1.12 = 55.06 vs 55.08) but lists "Output per worker grows with satisfaction:
×1.32" as if it were a further multiplier when it is already in the job lines; population growth shows
"Modifiers: +0.20%" without naming them.

## Simulation features with no UI (or no findable UI)

- A realm overview: income by province, manpower by province, upkeep against income, months of treasury left, stores
  and famine across the realm.
- Debt over time (no ledger series), forced-loan capacity, the date the next loan falls due (only in the finance
  dialog's list).
- Alerts for: loan due, truce ending, army going hungry, heir changed, ruler died, province occupied, epidemic
  arriving.
- Calls to arms as a decision (they exist only as a top-bar label and a section of one's own diplomacy panel).
- Plague risk or forecast before an outbreak.
- A list of all realms to open diplomacy with (only through the map).
- Realm-wide trade policy (duties, staples, embargoes) outside a market town's panel; customs income as a realm figure.
- The world a save was made in; the regnal number of a ruler before 1337.
- Finance in the chronicle (untagged), attrition and sacks in the annals (registry follow-up).
- AI proposals to the player other than peace (alliances: the AI never proposes to the player, `Ai.cs:326`).

## UI with no working feature behind it

- Ledger "Treasury … (negative: debt)": the treasury no longer goes negative.
- "Buy grain from abroad (0g)": a button that can never be used.
- F-keys for modes 9–15: none, while the bar shows them as peers of F1–F8.
- The menu subtitle "A fictional world" on earth.
- README: "Hover any number in the top bar … for a breakdown" (manpower and army have none).
- Behind the UI, implied but dead: unpaid troops (`TroopsUnpaid` never called; `Campaign.cs:387` and
  `Economy.cs:65`/`:342` test a negative treasury that cannot occur).
- The start armies in `data/history/setup.json` and `worlds/earth/history/setup.json`: left over from the old upkeep.

## The hook

With lords and grip not built, the crown already is weak in the numbers: 2.4% (England) to 2.7% (Vaexedesh) of
output reaches it, lenders refuse it or charge 16–25%, and in most realms its army costs more than its revenue. None of that is on
screen until it goes wrong, and the controls the player sees (Recruit, Build, Declare war, right-click to march) are
those of an absolute ruler.

**Smallest change that makes it come across (about 3 hours, front end only):**

1. Top bar: replace "Gold 286 (−100.4)" by "Crown 43 of 1,594 a month (2.7%)" with the treasury beside it, and the
   tooltip naming who keeps the rest (landholders' rents, the church, the towns: the shares already in `CrownShare`).
2. On the first unpause, a one-screen "State of the crown": what the crown holds (domain provinces), what it pays for
   (the army at 275% of revenue, the household), who will lend and at what rate, and the three things it can do about
   it (send men home, retrench, borrow). It turns finding 1 from a trap into the opening decision.

When the realm lands, the same screen gains "who holds the rest" (lords and their grip), and the Recruit button
becomes "Hire a company / Ask the lords".

## The next eight hours (front end)

Do the sim-side prerequisites in parallel with these; they belong to their systems' owners: trim start armies to the
budget (finding 1a, 2 h), wire unpaid troops and cap forced loans (1b, 2 h), tag finance in the chronicle and add debt
series (11, 3 h), regnal numbers in the earth gazetteer (9).

Order and ownership (no two pieces edit the same file):

| # | Piece | Hours | Files |
|---|-------|-------|-------|
| 0 | Split `Hud.cs` into `TopBar.cs`, `MapModeBar.cs`, `MessageLog.cs`; add `UiRegistry.cs` with empty registries for panels, province sections, map modes and alert sources (shape below). Done first, by one person, before the rest start. | 0.75 | `Hud.cs`, new `TopBar.cs`, `MapModeBar.cs`, `MessageLog.cs`, `UiRegistry.cs` |
| 1 | Alerts and pause rules: alert strip, pause on calls to arms, calls in `NeedsAttention`, message-kind pauses instead of the "declared war" match, no pause on one's own declaration, collapsed finance lines. | 1.5 | new `Alerts.cs`, new `CallDialog.cs`, `Main.cs` (`CheckEvents`, `NeedsAttention` only) |
| 2 | Top bar: fixed cells with ellipsis, debt to the tooltip, "Crown 43 of 1,594 (2.7%)", months of treasury, a Realm button. | 0.75 | `TopBar.cs` |
| 3 | Realm panel, read-only first: income by province (sorted, clickable), army and upkeep against income, manpower by province, months of treasury, stores and famine; then the realm policies (grain, quarantine) as buttons using the existing commands. | 2 | new `RealmPanel.cs` (registers itself) |
| 4 | Province panel tabs: Overview, People and work, Land and food, Trade, Military, Diplomacy; each existing section becomes a registered section; rebuild per section. | 1.5 | `ProvincePanel.cs`, `CampaignUi.cs`, `TradeUi.cs`, `DiseasePanel.cs`, `GeoUi.cs` |
| 5 | Map modes in groups with a legend; F1–F7 open groups; modes register a colour, a legend and a repaint key. | 1.5 | `MapModeBar.cs`, `MapView.cs` (the switch becomes a registry lookup), new `MapLegend.cs` |

Next after these: the dock manager and Esc (3 h: new `Docks.cs`, `DiplomacyPanel.cs`, `CharacterPanel.cs`,
`ChronicleUi.cs`), earth menu and save labels (1 h: `Dialogs.cs`), army-token aggregation (3 h: `MapOverlay.cs`),
war-dialog strings (2 h: `WarDialogs.cs`).

## Proposal: a HUD that new systems can join without editing Hud.cs, MapView.cs and ProvincePanel.cs

Today every system edits the same four places: the `MapMode` enum and the `ProvinceColor` switch and the repaint
conditions in `MapView.cs`, the `Modes` array in `Hud.cs`, a call in `ProvincePanel.Build`, and a button in the top
bar. 28 commits on `realism` have touched `MapView.cs`, `Hud.cs` or `ProvincePanel.cs`, nearly one per merge. The shape below turns each of them into a
registry that a system's own UI file fills.

**One registry file (`UiRegistry.cs`), four kinds of entry, all plain data plus delegates:**

- `MapModeSpec { Id, Group, Label, Key?, Tip, Color(sim, p, ctx), Legend(sim, ctx) → LegendSpec, Depends (which
  version counters repaint it: Economy, Ownership, Diplomacy, Disease, Campaign, Day/n), Overlay? (a Node2D layer such
  as trade lines or rivers), Picker? (a sub-choice such as the trade good) }`.
- `SectionSpec { Id, Host (Province or Country), Tab, Order, Visible(sim, id, player), Build(container, sim, id,
  player), Signature(sim, id) }` for the sections of the province and country panels.
- `PanelSpec { Id, Title, Dock (Right, Left, BottomCentre, Modal), Key?, TopBarButton?, Badge(sim, player) → string?,
  Open(context) }` for the chronicle, ledger, finance, realm, characters, later realm/lords, know-how, belief, the sea.
- `AlertSource { Id, Collect(sim, player) → alerts { Text, Severity, PauseByDefault, Jump (province, country,
  army, panel) } }`.

**How a system joins:** it ships one file (`GripUi.cs`, `KnowHowUi.cs`) with a static `Register(UiRegistry r)`; the
HUD finds these by an attribute (`[UiModule]`) at start-up, so adding a system touches no shared file.

**The host:**

- `Hud.cs` builds four docks and a top bar and then only iterates registries:
  - left: province or army;
  - right: one occupant at a time (diplomacy, characters, chronicle, realm, later lords), newest wins, Esc closes it;
  - bottom centre: army or battle;
  - modal: offers, calls, finance, markets.
  The dock manager owns positions, so panels stop computing their own offsets and stop overlapping.
- **Province panel:** a fixed header (name, owner, occupation, siege) and a tab strip: Overview, People and work,
  Land and food, Trade, Military, Holders (for the realm), Diplomacy (foreign owner). Each tab is the ordered list of
  registered sections for that tab. A section is rebuilt only when its `Signature` changes, which also fixes the
  closing tooltips. Today's twelve sections map onto five tabs; the realm, the church, towns, justice and settlement add
  sections without touching `ProvincePanel.cs`.
- **Country panel** (new, one for any realm, the player's own with actions): tabs Overview, Finance (today's
  dialog), Diplomacy (today's panel), Army, Policies, Realm (lords and grip when they land), Ideas (know-how, belief).
  It opens from the top-bar name, from any country link and from the map.
- **Map modes in groups:**
  - Realm: political, diplomacy, later grip and holders;
  - People: population, culture, religion, later belief;
  - Land: terrain, climate, rainfall, harvest;
  - Economy: goods, economy, trade, later know-how;
  - War: supply, devastation, later sea zones;
  - Health: disease.

  The bar shows six or seven group buttons; clicking one opens its modes and remembers the last used; F1–F7 select
  groups and repeated presses cycle. A legend box above the bar draws the `LegendSpec` (a gradient with the scale's ends
  in units, or swatches with names), produced by the same code as the colours so they cannot disagree.
- **Widgets** in one place (`Widgets.cs`), so the art pass is a reskin:
  - `StatRow(label, value, Breakdown)`;
  - `SortableTable`;
  - links to a province, country, character or army;
  - `Section(title, collapsible)`;
  - `Tabs`;
  - `LegendSpec` rendering;
  - theme constants (already partly in `Ui.cs`).

**Migration:** each existing mode and section is wrapped as it is (no behaviour change), in the same commit that
introduces its registry; the enum `MapMode` stays as a list of ids for automation flags (`--mode=`).
