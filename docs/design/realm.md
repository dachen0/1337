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

