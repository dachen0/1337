# Campaigning: supply, attrition, seasons, devastation (PLAN.md §5.5)

Status: wave 1b. Owner: see `docs/agents/REGISTRY.md`. Research: `docs/research/economy_lords_military.md`
(march speeds, expedition lengths, siege attrition, army size against population) plus the agent's own reading on
supply (rations, foraging capacity), seasonal campaigning and the chevauchée.

## Goal

In this period hunger, disease and desertion killed more soldiers than battle did, and armies shaped the land
they passed through. The game should make that a system: an army's size is limited by what the land can feed;
winter, enemy land and long sieges cost men; foraging and raiding devastate places for months or years; and a
deliberate raid (chevauchée) is a way to make war by hurting the enemy's revenue and its lords' loyalty.
No scripts (pillar 7).

## Model

- **Seasons**: the month and the province's latitude (map y; the north is colder) and terrain give a season factor
  for food (harvest in late summer, lean in late winter and spring), movement (mud and snow slow marches; frozen
  ground can speed some), and disease (camp disease in summer heat, exposure in winter).
- **Supply capacity** per province: men it can feed per month, from its population and food output (jobs economy
  output when merged; for now population × a define), season, devastation, and whether it is friendly (bought
  food, markets) or hostile (foraged, which devastates). Coastal provinces next to a friendly sea zone get extra
  supply by sea. Several armies in one province share the capacity.
- **Attrition**: daily losses for armies above the capacity in proportion to the excess, plus a base camp-disease
  rate (dysentery, "camp fever") that rises with army size, summer heat and sieges; winter in the field costs more.
  Losses come off men; part of them are deserters who go home (returning to the owner's manpower slowly) rather
  than dead. Morale falls with hunger.
- **Devastation** per province (0..1): rises when armies forage there (more for hostile armies, most for
  deliberate raids) and with sieges and battles; decays over years. It lowers supply capacity, output and
  satisfaction (expose `double Devastation(int province)` for the jobs economy to apply), and when the jobs
  economy is merged it should reduce production through that seam. Show it on the map and in the province panel.
- **Raiding**: an army stance `Raid` (command, also used by the AI) that moves slowly, devastates the provinces it
  passes, takes plunder (gold for the owner from the province's wealth), and lowers the target country's income.
  Occupation and sieges continue as now.
- **Sieges**: attrition for besiegers is higher (camp disease), especially in winter; the defender's supply runs
  down with time (starvation shortens sieges). Calibrate with the research (a bad siege loses 10–50% a month).
- **Movement**: season affects march speed (research: about 19 km per calendar day for an army on campaign;
  slower in mud and snow).

## UI

Army panel: supply (needed vs available here), attrition per month with a breakdown, stance (normal, raid).
Map mode "Supply" (capacity for the selected army's size or per 1,000 men) and devastation shading. Province
panel: devastation and supply capacity.

## AI

The AI keeps armies within supply where it can, avoids winter campaigns unless close to victory, raids when it
cannot win battles, and splits large armies.

## Calibration targets (headless runs)

- A 10,000-man army in hostile land in summer loses about 1–3% a month to disease and desertion without battle;
  in winter or above supply several times more; a long siege loses 10–30% a month at worst.
- Field armies stay around 0.2–0.7% of a country's population (research); bigger ones starve.
- Devastated provinces lose a large part of output for one or two years and recover within about 5–10.
- Over a long run, more soldiers die from attrition than in battle.
