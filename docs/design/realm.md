# The realm: lords, holdings, grip and loyalty (PLAN.md D9–D11, §5.1, §5.2, Phase 4b and the core of Phase 6)

Status: wave 2. Owner: see `docs/agents/REGISTRY.md`. Builds on characters (houses, heads, succession) and jobs
(province output, the `CrownShare` seam).

## Goal

The crown rules through others. Each country is a crown domain plus lordships held by houses of lords. What the
crown gets from a place depends on **grip** (how firmly the holder runs it) and on **obligation × compliance**
(what the lord owes and actually delivers). Lords have **loyalty with reasons**; they inherit, die out, defect and
revolt. Realms differ: some crowns start strong and some weak, by data, not by a global rule. Every number has a
breakdown, and nothing is scripted (pillar 7): defections and revolts are outcomes of loyalty, power and opportunity.

## Entities

- **Lord** (a lordship held by a house): id, house, realm (country), seat province, treasury, retinue (men kept
  at the seat), privileges, grievances (decaying memory of injuries, each with a reason and a size), rebel flag.
  The person is the house's head (a character); when the head dies the house's heir inherits the lordship
  (characters' succession within the house). If the house dies out the lands **escheat** to the crown.
- **Holder** of a province: `ProvinceState.Holder` = lord id, or -1 for the crown's domain. Holdings are
  contiguous where possible. Buildings in a lord's province belong to the lord (D9): the lord builds there with its
  own treasury; the player builds only on crown land.
- **Realm type** (data, `common/realm_types`): starting values that make realms differ (§5.1 nuances), e.g.
  `fragmented` (Empire-like: many strong lords, small domain, elective crown), `feudal` (France-like),
  `parliamentary` (England-like: stronger crown, but new taxes need an assembly), `household` (Ottoman-like:
  large domain, crown troops, grants that return to the crown on the holder's death, i.e. not hereditary).
  Fields: domain share, lord count range, default privileges and obligations, hereditary grants, levy service days,
  whether war or new taxes need consent, base loyalty. The world generator or new-game code assigns a type per
  country (by culture region, with variety).

## Grip (§5.2)

- Per province, for its holder, 0..1. Computed per country (monthly via `EventKind.GripRecompute`, and when
  holdings change) by a multi-source shortest-path search from the holder's **seats** (crown: capital and royal
  castles; lord: seat) over the province graph using travel days. Grip falls with distance
  (`grip = 1 / (1 + (days / half_days)^k)`-style curve, parameters in defines; calibrate with the research travel
  speeds). Local modifiers through the modifier system: castle in the province, holder shares the people's culture
  and religion, occupation (0 while occupied), war damage.
- Do not call it control: `ProvinceState.Controller` means military occupation.

## Who gets what

Replace jobs' `CrownShare` seam:
- Holder's take = output × `defines.rent_share` (seigneurial rents and dues, from research) × grip.
- Crown land: the crown gets the whole take.
- Lord land: the crown gets take × owed share × dues compliance; the lord's treasury gets the rest.
- Manpower the same way: levy potential = men × grip. Crown land feeds the crown's pool (crown troops); lord land
  feeds the lord's levy pool, which reaches the crown only through contingents (see `armies.md`).
- Tooltips show both paths for a domain province: what the crown gets holding it directly, and what it would get by
  granting it to a given lord.

## Loyalty (with breakdown)

A lord's loyalty (−100..100) is a sum of named terms, each shown in the tooltip: realm type base; the ruler's
legitimacy (rightful heir, usurper, minor with regent), skills and traits (and how they suit the lord's
personality); the crown's strength relative to the lord's; privileges held (+) and grievances (−, decaying);
shared culture and religion; distance from the capital; kinship and marriage with the ruling house; how the crown
served the lord in war (defended its lands or left them to be occupied); gifts and offices.
Compliance with dues follows loyalty and privileges and is steady.

## Behaviour (lord AI, monthly via `EventKind.LordThink`, staggered)

- Spend: build in its own holdings, keep a retinue, hoard for war.
- **Defect**: when at war, a lord whose seat or most of whose lands are occupied by the enemy and whose loyalty is
  low may switch liege with its lands (the enemy gains the provinces and the lord).
- **Revolt**: when loyalty is very low and the lord (with like-minded lords) is strong enough relative to the crown,
  it rebels: its holdings secede as a new country at war with the crown. If the rebels win the peace they stay
  independent; if crushed, their lands are confiscated into the domain (and other lords notice).
- Private war and raids on neighbours come later.

## Crown actions (commands, available to player and AI ruler)

Grant a domain province to a lord (loyalty up; the crown now gets dues and troops through it), confiscate (needs
cause, e.g. rebellion; otherwise all lords' loyalty falls), grant or revoke a privilege, gift gold, build a royal
castle (a new crown seat that extends grip). Each shows its expected effects before confirming.

## UI

Province panel: holder, grip with breakdown, the split of the take. A realm panel listing the lords: house, head,
holdings, loyalty (breakdown), levy, treasury, privileges, with actions. Map mode **grip** (and a holders mode
colouring each lordship). Messages for escheat, defection, revolt, inheritance.

## Plausibility checks (headless runs)

Per 100 years: houses dying out and lands escheating (compare with the research's extinction rates); defections and
revolts per realm type; domain share over time (does centralisation happen, and only sometimes?); strong and weak
realms staying different.

## Calibration anchors (from `docs/research/economy_lords_military.md` and `demography_and_succession.md`)

- Landowners' share of output about 0.16 (rents, dues, demesne profit), tithe about 0.08 on farm output. Keep rent,
  tithe and the crown's public tax as separate flows.
- What a lord owes the crown in peace: about 0.10 of the lord's take, so the crown gets about 1.6% of output
  through its lords; crown revenue about 1–2.5% of output in peace and 3–5% in war (6% with loans). War taxes
  above the peacetime level need consent where the realm type requires it (an assembly), and they fall on a
  frozen assessed base that changes only when the crown orders a survey.
- Grip: a place 10–15 days away (by sea) should yield about 0.3–0.5 of a core province (England 7d per head,
  conquered Wales 8d, Ireland 2–3.5d in 1290–91).
- Ottoman-like realms: about half of revenue goes to grant holders (timars), about 40% to the crown.
- House extinction in the male line about 1.1% per house per year (25% per 25 years), so lands steadily escheat.
- Starting crowns, strong to weak: household (Ottoman-like), parliamentary (England-like), feudal (France-like:
  rich in land, few taxes), city republics (rich, rely on hired troops), fragmented (Empire- and Poland-like).


## As implemented (agent/realm)

Code: `sim/Systems/Realm*.cs` (setup and lord AI, grip and split, loyalty, conflict, crown commands, stats),
`sim/State/Realm.cs`, `sim/Data/RealmDefs.cs`; data in `common/realm_types`, `common/privileges`,
`common/realm/00_realm.json` (every rule, with sources) and the royal castle in `common/buildings/10_realm.json`.
Front end: `RealmPanel.cs`, `ProvincePanel.Realm.cs`, `MapView.Realm.cs` (modes Grip F9, Holders F10).

- **Start.** Realm types are drawn per culture (70% of a culture's countries share its type). The domain grows from
  the capital by travel days until it has the type's share of the people (raised for small countries); the rest is
  cut into lordships of about `provinces_per_lord` (3–5) by seeds at the farthest points and grown by days, so
  holdings are contiguous. 778 lords at the start (0 in countries under 3 provinces, up to 30–40 in the largest).
  Each lord is a house of its seat's culture and religion, founded with the character generator.
- **Grip** = 1 / (1 + (days / 10)²) from the holder's nearest seat (crown: capital and royal castles; lord: its
  seat), with modifiers (fortress, courthouse, foreign culture or religion, siege, governor's statecraft,
  privileges). One multi-source search per country a month on the event queue, skipped while seats and holdings
  are unchanged. Calibrated: seat 1.00, 0–5 days 0.91, 5–10 days 0.69, 10–15 days 0.42, 15–20 days 0.25.
- **Split.** Crown land: rent × 0.65 (demesne yield after bailiffs) × grip, plus tax × grip. Lord land: the lord
  takes rent × grip; the crown gets owed × compliance of that. No crown tax on lord land (deviation: the tax hook
  stays for a future "survey" command). `CrownShare` in Jobs.cs now calls `RealmCrownShare`.
- **Loyalty** terms: realm type, the ruler (legitimacy, regency, statecraft, traits), temperaments, ambition,
  minority, the head living abroad, the crown's strength against the lord's (log ratio, capped ±15), privileges,
  memories (half-life 8 years), culture, religion, distance, kinship and marriage. Compliance drifts to a target
  set by loyalty. Lords reckon income and levy every third month; they spend on household, retinue and buildings,
  and hoard the rest.
- **Conflict.** A lord whose seat is taken (or half its lands occupied) remembers being left to the enemy and may
  defect with its lands. Below −20 loyalty a lord rises if the rebels (it and lords below −5) have at least 0.4 of
  the strength of the crown and lords at +10 or more. The rising is a new country at war with its crown; it is
  crushed (annexed: lands confiscated), ends on terms (the house returns as a lord with a privilege), or wins
  independence (ahead by 25 war score and no land lost).
- **Inheritance.** The head's heir inherits; a house with no lay male head escheats. Household realms return the
  grant at every death and the crown regrants it, usually to the heir. Only the head and his eldest son marry in a
  lord's house, so houses stay small (8–10 living each).

Calibration (100 years, seed 1, `run --years 100`):

| | fragmented | feudal | parliamentary | household | world |
|---|---|---|---|---|---|
| crown % of output, 1337 → 1437 | 2.4 → 3.1 | 3.0 → 5.1 | 3.4 → 4.9 | 4.3 → 6.6 | 3.18 → 4.89 |
| lords % of output, 1337 → 1437 | 12.9 → 16.7 | 11.4 → 14.0 | 10.5 → 13.9 | 9.4 → 11.0 | 11.1 → 13.9 |
| domain share of people | 11 → 15% | 14 → 24% | 13 → 17% | 28 → 37% | |
| loyalty mean / p10 / p90, 1337 | −4 / −25 / 15 | −8 / −23 / 8 | −3 / −18 / 11 | −3 / −24 / 18 | |
| loyalty mean / p10 / p90, 1437 | 12 / −6 / 28 | 12 / −4 / 30 | 8 / −6 / 22 | 15 / −9 / 42 | |
| per century: escheats (returns) | 161 | 201 | 127 | 117 (609) | 606 |
| defections, revolts (terms/won) | 45, 20 (14/6) | 83, 22 (17/3) | 50, 14 (14/0) | 36, 9 (6/3) | 214, 65 |

Crown income starts at 2,611 gold a month (baseline 2,707). It grows faster than output because domains grow
(escheats outrun grants) and loyalty rises as crowns build armies: crown revenue reaches 4.9% of output, above the
research's 1–2.5% in peace. Half of all revolts come in the first 25 years (start loyalty is drawn low).
Characters: 9,637 living at the start (6,182 in lords' houses), 19,009 after 100 years (baseline 2,249 → 4,966).
Performance (100 years): realm_lords 6.6 s, realm_crowns 2.3 s, realm_sync 0.9 s; with the extra characters the
run takes 42–49 s against 23 s before.
