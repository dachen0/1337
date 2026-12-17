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
  whether war or new taxes need consent, base loyalty. Generated worlds assign a type per country. In the Earth
  scenario it is a fallback and a summary: the historical local-government ledger in `state.md` supplies named
  holders and channel-specific arrangements wherever research exists.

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
personality), each × the weight of the person π and statecraft also × the lord's presence at court
(`structures.md` §5); the crown's strength relative to the lord's; privileges held (+) and grievances (−, decaying);
shared culture and religion; distance from the capital; kinship and marriage with the ruling house; how the crown
served the lord in war (defended its lands or left them to be occupied); gifts and offices.
Compliance with dues follows loyalty and privileges and is steady.

## Behaviour (lord AI, twice a year via `EventKind.LordThink`, staggered; war monthly)

- Spend: build in its own holdings, keep a retinue, hoard for war.
- **Defect**: when at war, a lord whose seat or most of whose lands are occupied by the enemy and whose loyalty is
  low may switch liege with its lands (the enemy gains the provinces and the lord).
- **Revolt**: when loyalty is very low and the lord (with like-minded lords) is strong enough relative to the crown,
  it rebels: its holdings secede as a new country at war with the crown. If the rebels win the peace they stay
  independent; if crushed, the house is attainted and its lands forfeit (and other lords notice).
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

Code: `sim/Systems/Realm*.cs` (setup and lord AI, grip and split, loyalty, conflict, crown commands, the record of
lords' houses, hooks, stats), `sim/State/Realm.cs`, `sim/Data/RealmDefs.cs`; data in `common/realm_types`,
`common/privileges`, `common/realm/00_realm.json` (every rule, with sources) and the royal castle in
`common/buildings/10_realm.json`. Front end: `RealmPanel.cs`, `ProvincePanel.Realm.cs`, `MapView.Realm.cs` (modes
Grip F9, Holders F10). Harness: `sim/Stats/RealmCollector.cs`, targets in `data/plausibility/40_realm.json`.

- **Start.** Realm types are drawn per culture (70% of a culture's countries share its type). The domain grows from
  the capital by travel days until it has the type's share of the people (raised for small countries); the rest is
  cut into lordships of about `provinces_per_lord` (3–5) by seeds at the farthest points and grown by days, so
  holdings are contiguous. About 760 lords at the start (none in countries under 3 provinces, up to 30–40 in the
  largest). Each lord is a house of its seat's culture and religion, founded with the character generator. Every
  lord starts with the memory "Swore fealty to the crown" (`start_fealty`, +8, fading like any memory) while the
  crowns muster. The domain's share of the people at the start is the realm's custom (`CustomDomain`).
- **Earth start gap.** `history/lordships.json` already supplies named lay lordships, towns, bishoprics, orders and
  governorates, and `history/realms.json` supplies known crown provinces and realm defaults. `StartHistory.cs`
  currently turns every one into the generic `Lord` proxy; `kind`, local autonomy and non-hereditary tenure mostly
  survive only as notes. As towns, church, orders, justice and collection become executable, import each historical
  record into those systems and let `history/governance.json` override channel by channel. Keep the generic lord only
  as a compatibility fallback. Never turn the history record itself into a permanent gameplay bonus.
- **Grip** = 1 / (1 + (days / 10)²) from the holder's nearest seat (crown: capital and royal castles; lord: its
  seat), with modifiers (fortress, courthouse, foreign culture or religion, siege, governor's statecraft,
  privileges). One multi-source search per country a month on the event queue, skipped while seats and holdings
  are unchanged; the days found are stored on the province (`GripDays`, `GripSeat`) and the modifiers applied
  when grip is read.
- **Split.** Crown land: rent × `domain_yield` (0.12; household 0.38) × grip, plus tax × grip. Lord land: the lord
  takes rent × grip; the crown gets owed (fragmented 0.04, feudal 0.05, parliamentary 0.065, household 0.04;
  more at war) × compliance of that. No crown tax on lord land. Harvests act through the split (`HarvestSplit`: no
  tax where a crown remits taxes in a famine, dues in arrears with hunger). `CrownShare` in Jobs.cs calls
  `RealmCrownShare`; `CountryIncome` (Economy.cs, where finance and markets add their lines) shows the crown
  land's rents and taxes and the lords' dues as two lines. The levels leave room for the markets' customs and
  tolls (about 0.5% of output) within the 1–2.5% of output a crown took in peace.
- **Loyalty** terms: realm type, the ruler (legitimacy, regency, statecraft, traits), temperaments, ambition,
  minority, the head living abroad, the crown's strength against the lord's (log ratio against
  `strength_reference` 12, capped ±15), privileges, memories (half-life 8 years), culture, religion, distance,
  kinship and marriage. Compliance drifts to a target set by loyalty.
- **Lords think twice a year** (`LordThink`, staggered by id): income (`LordIncomeNow`), levy, upkeep, loyalty,
  compliance, retinue, building, revolt. War is checked monthly with the crown (`OnRealmMonth`: grip, the crown's
  levy quarterly, war rate, abandonment and defection, risings, crown AI). The holding sync runs only on days an
  owner changes.
- **Patronage.** Lands that fall to the crown (escheats, forfeitures, confiscations, attainders, returned grants)
  go through `Patronage`: an AI crown whose domain is beyond its custom × its ruler's appetite (`ai_domain_keep`
  1.05, grasping 1.2, open-handed 1.0) grants them out again at once, to a loyal neighbouring lord of modest lands
  or to a new house; otherwise it keeps them, and if its domain is already beyond custom every lord remembers it
  (`kept_lands_memory`, −3). The monthly crown AI also grants out its least-held domain while the domain is beyond
  custom (conquests). Domains therefore stay near custom instead of growing with every escheat.
- **Conflict.** A lord whose seat is taken (or half its lands occupied) remembers being left to the enemy and may
  defect with its lands. A lord whose loyalty has stayed below −15 for a year (`revolt_grievance_days`) rises if
  the rebels (it and lords below −5) have at least 0.4 of the strength of the crown and lords at +10 or more. The
  rising is a new country at war with its crown (`StartWar` with `WarAimKind.Independence`, no allies called; a
  lord whose head rules another realm does not rise). It ends in one of three ways:
  - attainder: its seat falls, or its host is gone and it is behind by 20, or the peace (or three years of war,
    `revolt_max_years`) finds it short of `revolt_terms_score` (+25, which holding all its own land gives) or
    having lost land. The house is attainted, its lands go to the crown and out again by patronage;
  - terms: ahead by 25 to 45; the house returns as a lord with a privilege;
  - independence: ahead by 45 (`revolt_independence_score`) with all its land and at least 3 provinces. A rising
    whose crown has been annexed submits on terms to the annexer (or, if it can stand alone, is independent).
    Rebels do not take the whole of their crown's realm in the peace (`Demand` in Ai.cs skips the
    small-realm annexation for `WarAimKind.Independence`).
  The leader of a rising is not counted as a ruler (`HowRising`) unless it wins.
- **Inheritance.** The head's heir inherits; a house with no lay male head escheats. Household realms return the
  grant at every death and the crown regrants it, usually to the heir.
- **The record** (`RealmRecord.cs`). Once a year every lord's house is trimmed to its head, his wife and children
  (not daughters married out of the record), the first heir with his family, and the next two heirs alone. Everyone
  else, and all of a house that has lost its lands, leaves the record (`CharacterFlags.LeftRecord`: not dead,
  just no longer followed; they do not marry, inherit or count). Rulers, heirs to a throne, regents and houses on
  a throne are never trimmed. Such houses (`RecordTrimmed`) are left out of the characters' extinction statistics,
  which they would bias; their extinction is measured as escheats.
- **Record keeping.** Revolts, defections and escheats are tagged in the chronicle (`ChronicleTag("revolt",
  Importance.Major, provinces)` and so on); the ledger gets yearly `crown_share`, `lords`, `lord_loyalty`,
  `domain_share` and counts of `revolts`, `defections` and `escheats`. `CheckInvariants` checks holdings against
  owners, seats, heads, capitals (never a lordship), shares and risings (`run --years 100 --check` is clean).
  Saves are format 7.
- **Patronage and loyalty.** Every grant (a regrant, a new house, a fallen land to a neighbour) leaves the grantee
  a memory ("Raised to…", "Granted…"), so patronage feeds loyalty, as finance's notes suggest; keeping fallen lands
  beyond custom costs every lord a little.

### Extension points: adding to loyalty, a lord's income and the split

Other systems (church and towns as holders, justice, assemblies, wages, succession contests) add terms without
editing the realm's functions. Mark a method of `Simulation` (a `partial class`, in your own file) with
`[RealmHook(kind, order)]`; `RealmHooks.cs` finds every hook once by reflection and runs them after the realm's own
terms, in order of `order` and then method name (so the result never depends on file or reflection order):

| kind | signature | what it does |
|---|---|---|
| `RealmHookKind.Loyalty` | `double M(Lord l, Breakdown? b)` | loyalty points added before the clamp; write your own line to `b` |
| `RealmHookKind.LordIncome` | `double M(Lord l, Breakdown? b)` | gold a month added to (or taken from) the lord's income |
| `RealmHookKind.Split` | `void M(ref SplitTerms t, Breakdown? crown, Breakdown? lord)` | changes how a province's output is taken |

`SplitTerms` holds `Province`, `Holder` (−1 for crown land), `Grip`, `Rent`, `Yield` (share of the domain's rent
reaching the crown), `Tax` (crown land), `Efficiency` (added to 1 and scaling the take), `Owed` and `Compliance`
(lord land), and `CrownExtra`, `LordExtra` (further shares of output, scaled by efficiency). The realm then
computes, on crown land, crown = (Rent × Yield × Grip + Tax × Grip + CrownExtra) × (1 + Efficiency); on a lord's
land, take = Rent × Grip × (1 + Efficiency), crown = take × Owed × Compliance + CrownExtra × (1 + Efficiency),
lord = the rest of the take + LordExtra × (1 + Efficiency). A town or church holder is a new `Holder` meaning plus a
split hook; wages dividing output adjust `Rent`; an assembly granting a tax sets `Tax` or `CrownExtra`.

Example (a loyalty term from justice):

```csharp
public sealed partial class Simulation
{
    [RealmHook(RealmHookKind.Loyalty, order: 10)]
    double JusticeLoyalty(Lord l, Breakdown? b)
    {
        double v = /* ... */ 0;
        if (v != 0) b?.Add("Royal justice", v);
        return v;
    }
}
```

Hooks must be deterministic, must not draw from `State.Rng` or change the state, and must be cheap: loyalty and
income run twice a year for every lord (and whenever the UI shows them), the split once a month for every province
and more often for building choices. A hook with the wrong signature fails at startup with its name.

### Calibration (harness, 100 years, seeds 1–4; `data/plausibility/40_realm.json`, `sim/Stats/RealmCollector.cs`)

| row | value | target |
|---|---|---|
| crown share by realm type: fragmented, feudal, parliamentary, household | 1.3%, 1.5%, 1.8%, 4.7% | 0.5–2, 1–2.5, 1–2.5, 3–7% |
| crown lands' share of a household crown's and lords' revenue | 37% | 37–51% |
| all crown income in peace (`econ.crown_share_peace`, with the markets' customs and tolls, about 0.5 points) | 2.7% | 1–2.5% |
| drift of the crown's take, end against start | 1.26 | 0.8–1.25 |
| armed crises (risings and defections) per large realm-century | 4.1 | 4–10 |
| risings crushed, on terms, independent | 31%, 43%, 26% | 30–70, 15–50, 0–25% |
| escheats per lordship-year | 0.0085 | 0.008–0.014 |
| grip 10–15 days out, against seats | 0.43 | 0.3–0.5 |
| landholders' share of output | 14.5% | 12–20% |
| living characters at 0, 100, 200 years (`run --years 200`) | 7,402, 6,260, 5,874 | stationary with population |

The crown's take rises from 1.6% to 2.2% of output in the first decade and is then flat (2.1% at 100 years). The
first decade is settling: crowns build, compliance and grip find their levels, markets start (realism without the
realm rises 18% in the same decade). Escheats no longer accumulate in the domain: 0.9% of lordships fall in a year
and patronage grants them out. `realm.levy_compliance` is not measured yet. `econ.crown_share_war` is low (2.6%
against 3–5%): the war rate and levy should feed crown income more in war.

Performance (`run --years 100 --profile`): 62.6 s against 54.0 s for realism without the realm (+16%); realm_lords
2.7 s, realm_crowns 1.5 s, realm_sync 0.8 s, and the lords' families' character events most of the rest. 200 years:
141 s.
