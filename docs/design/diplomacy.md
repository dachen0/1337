# Diplomacy: wars as standing disputes, what a victory takes, offers to the player

Status: design for diplomacy round 2. Owner: agent/diplomacy. Code: `sim/Systems/Diplomacy.cs`, `Relations.cs`,
`Disputes.cs`, the war and peace parts of `Ai.cs`. Research: `docs/research/diplomacy.md` (parameters and
calibration) and `docs/research/diplomacy_and_war.md` (R3: Brecke's catalogue, the truces of the Hundred Years' War).
`docs/research/rule_and_information.md` §B5 gives the lengths of civil wars (median 4 years, 15% lasting 12 or more).

## 1. Standing disputes

**Why.** Wars in the game end when their war score pays for terms, or in a white peace. Nothing holds a quarrel open,
so no war lasts ten years (0.4% against 9%), great powers are at war in 23% of years (target 50–90%), and truces
are almost never broken (0.0001 per truce-year against 0.05–0.15). In the period, "peace treaties were rare; serial
truces were the normal instrument" (R3 §3). The Hundred Years' War was one dispute with 13 armed episodes of 1–16
years (Wood and Baltzly), and Brecke codes 1415–44 as one conflict.

**Model.** A war is the armed phase of a dispute over its stated aims: the claim, the homage refused, the border,
the succession. The aims come from the claims, cessions, homage and dynastic ties the systems already produce;
nothing is scripted.
- **Truce inside a war.** A stalemate between the leaders may end in a truce instead of a peace. The war is
  *suspended*: it leaves `State.Wars` for `Diplomacy.Suspended`, so battles, sieges, campaigning, finance and markets
  see peace. Occupied land returns to its owner, armies go home and trade resumes. The aims and sides stay on the
  books, and the war score is halved (`dispute_score_kept`). Every attacker–defender pair holds a truce tagged with
  the war's id.
- **Which wars suspend.** Only a *standing cause* is worth keeping open: a just war fought over a claim, over
  homage, over independence, or for land the attacker claims. A bare conquest or a raid ends in a white peace as
  before. That keeps R3's one-season status-quo conflicts (about 60% of all) alongside the long disputes.
- **Truce terms.** The first truce runs `dispute_truce_years` (2; R3: 0.75–5, Calais 9 months, Malestroit 3.7
  years, Tours 2). A renewal runs `dispute_renew_years` (3; Leulinghem 3, then 5, then 19).
- **At expiry** either leader may:
  - *resume* the war with no new cause and no standing cost;
  - *renew* the truce, if both agree (R3: renewed with probability 0.7 when neither expects to gain);
  - *settle* by treaty: any peace, including a separate peace with a junior member, works on a suspended war.
- **Breach.** Resuming before the truce runs out breaks it, costing the usual 30 trust and 15 standing. The AI's
  monthly hazard of breaking rises with a new ruler since the truce was sworn and with a shift in strength in its
  favour (R3 §3: changes of ruler, local captains, third parties). It is tuned to 0.05–0.15 per truce-year (R3: 7
  breaches in about 77 truce-years, a sample biased towards failures).
- **Lapse.** A dispute nobody presses lapses `dispute_lapse_years` (25, a generation) after its last fighting. For
  the record it ends when its last truce ran out.
- **One war for the record.** A resumed dispute keeps its id, name, sides and history (declared, truce, renewed,
  broken, resumed, separate peace, joined, ended), and the war panel shows the whole history. For the harness, a
  dispute is one war from declaration to final end, and a year under a truce inside a war counts as a year of war,
  as Brecke codes it.
- **Cost.** A monthly pass over the suspended wars; AI decisions only for leaders, at the strategic update.

## 2. What a victory takes

R3 §2: absorption in about 10% of major wars; transfers of 1–3 provinces, rarely more than a third of the loser.
The battle and siege rebuild (agent/battles) owns how war score is won. This part only decides what it buys:
- **A province per so much war score.** A province costs `province_war_score` (12) times its value against the
  realm's mean province value (0.5–2), not a share of the giver's realm. That share made every province of a small
  realm dear and every province of a large one cheap. Unheld land, and land beyond the aim, still cost more.
- **A small realm whole.** It can be taken at peace when it has `annex_max_provinces` (8) or fewer provinces and the
  winner's war score pays for all of them, at half price if it is overrun with its capital.
- **Homage is the usual fate of a beaten small neighbour.** A winner facing a realm under `homage_value_ratio`
  (0.35) of its own value asks for homage whatever the war aim, and adds land if the score allows.
- **Homage becomes absorption.** After `homage_absorb_years` (20) a subject much smaller than its overlord may be
  absorbed: by the AI with a small yearly chance (higher in a minority or a new reign), by the player through the
  panel.
- **Tribute replaces gold** when the loser's treasury cannot pay what the score allows.

## 3. Offers to the player, chains of allies, the record

- **Pending offers.** AI rulers propose alliances, ask for guarantees, and offer truces and renewals to the player
  as entries in `Diplomacy.Proposals`. They are answered in the diplomacy panel and expire after 60 days. A message
  announces each one; nothing pauses the game.
- **Chains of allies.** A country that joins a war calls its own allies, at depth 1 (and theirs at depth 2), with a
  falling chance (`call_depth_penalty` per step). Refusing a chained call costs nothing: the bond was not to the
  war's leader.
- **Chronicle.** Truce, renewal, breach, resumption and lapse entries are tagged (`truce`, `truce_renewed`,
  `truce_broken`, `war_resumed`, `dispute_lapsed`). Peace and truce entries name every party on each side.
- **Invariants.** A suspended war is not in `State.Wars`; its sides are living and distinct; its leaders' truce
  points to it.
