# The early modern state and war, 1500–1740: sourced numbers

Scope: the long arc from the "powerless sovereign" of 1337 to the fiscal-military states, noble republics and
decentralising empires of 1740. Everything here is a rate, size or mechanism. It continues
`economy_lords_military.md`, `battle_siege_ransom.md`, `church_towns_estates.md` and `diplomacy_and_war.md`, which
cover 1300–1500.

Conventions:
- **[unverified]**: I could not read the figure in a source during this work. It comes from my knowledge of the
  named scholar's work. Treat it as a target to check, not as data.
- **[calc]**: my own arithmetic.
- **[WP]**: Wikipedia, citing the scholar named.
- The session's shared web-search budget was used up before this task started. I could only open sources at
  URLs I already knew. I **read**: the Bank of England's *Millennium of Macroeconomic Data* (English revenue
  1290–1689 from O'Brien & Hunt, British revenue, spending, debt and yields after 1688); Allen's silver wages for
  17 European cities; Pamuk's Istanbul wages; the online appendix of Karaman & Pamuk (*APSR* 2013); Tilly,
  *Coercion, Capital*, chs 1, 3 and 6; four EH.net reviews; and Wikipedia articles that cite Parker, Lynn, Ágoston,
  van Nimwegen and others. I could **not** open the full text of Karaman & Pamuk 2010, Dincecco, Stasavage,
  Drelichman & Voth, Brewer, Glete, Lynn, Doyle, Collins, Swart, 't Hart or Murphey. The European State Finance
  Database site is dead; its English series survives inside the Bank of England workbook.
- "Days" means days of an urban unskilled building labourer's wage (Allen; Pamuk for Istanbul). This is the unit
  Karaman & Pamuk use. With England's national average wage, the number of days is about 2–2.5× higher (§1).

## Parameter table

### A. Revenue per head, in days of an urban unskilled wage

| state | 1340 | 1450 | 1500 | 1550 | 1600 | 1650 | 1700 | 1740 | source | conf. |
|---|---|---|---|---|---|---|---|---|---|---|
| England / Britain | 2.2 (taxes) | 1.2 (taxes) | 2.5 | ~2 taxes; ~5 with land sales | 2.7 | 5.5 | 7.5 | 9.1 | [calc] BoE A26/A27/A2 + Allen London | high inputs, medium conversion |
| France | – | – | ~2–3 | – | ~5 (Tilly: "about 50 hours") | ~5 | 5–6 | 8–9 | Tilly 1990 p. 74 for 1600; others [calc] from recalled totals [unverified] | low–medium |
| Castile / Spain | – | – | ~4 (1504) | ~5 | 6–8 | falling (vellón) | 3–4 | 4–5 | [calc] Elliott via Tilly for 1504; rest [unverified] | low |
| Dutch Republic | – | – | – | – | ~10 | 15–25 | 18–28 | ~20 | [unverified], Fritschy and 't Hart as recalled | low |
| Ottoman (central treasury) | – | – | 3–4 (7 with timars, 1527) | 3 | 2–3 | 2–3 | ~2 | 2–3 | [calc]; Istanbul wage read (GPIH); revenue [unverified] | low–medium |
| Brandenburg-Prussia | – | – | – | – | – | 2–4 | 10–13 | 15–18 | [calc] from Körner totals as recalled [unverified] | low |
| Habsburg monarchy | – | – | – | – | – | ~3 | ~4 | 5–6 | [unverified] Bérenger, Dickson | low |
| Russia | – | – | – | – | – | 1–2 | 2–3 | 4–5 | [unverified] Kahan, Anisimov | low |
| Poland-Lithuania | – | – | – | – | <1 | <1 | <1 | <1 | [unverified] Filipczak-Kocur, Stone | medium (order) |
| Venice | – | – | 5–8 | – | ~8 | – | 8–10 | – | [unverified] Pezzolo | low |

### B. Other parameters

| parameter | value | range | unit | source | conf. |
|---|---|---|---|---|---|
| eng_revenue_share_gdp | 1.9 (1340, taxes), 1.4 (1450, taxes), 2.9 (1500), 5.0 (1550), 2.4 (1600), 5.4 (1650), 4.4 (1689), ~5 (1700), 7.0 (1710, 1740) | | % of GDP | BoE A26 (9-year averages); after 1689 [calc] with BoE GDP | high |
| eng_revenue_per_head | 6, 5, 9, –, 16, 49, 81, 100 | | g silver (1340…1740) | [calc] | medium-high |
| revenue_persistence | 0.53–0.56 | 0.43–0.56 | coefficient on last decade's revenue per head | Karaman & Pamuk 2013, appendix tables 9–11 | high (as fitted) |
| war_pressure_effect | +2.6 to +3.5 days per unit (short run); about +6.5 in the long run | | per unit of war pressure (below) | same; long run [calc] = 2.9/(1−0.55) | medium |
| eng_tax_mix | 1500: direct 0.32, indirect 0.68 (domain = 0.32 of all revenue); 1640: indirect 0.70; 1700: customs 0.42, excise 0.26, land 0.26; 1740: excise 0.41, land 0.32, customs 0.23 | | share of taxes | BoE A26, A27 [calc] | high |
| eng_interest_share_spending | 0.04 (1692), 0.36 (1697), 0.12 (1710 war), 0.56 (1720), 0.39 (1730), 0.27 (1740), 0.47 (1750) | | share of central spending | BoE A27 [calc] | high |
| eng_war_spend_vs_revenue | 1.7× (1695), 2.9× (1710), 1.7× (1748); peace 0.9× | | spending ÷ revenue | BoE A27 [calc] | high |
| eng_debt | 3.3 (1691), 21.2 (1697), 17.7 (1700), 54.0 (1714), 51.8 (1739), 82.6 (1748) | | £m, with annuities | BoE A29 | high |
| eng_debt_share_gdp | 22 (1700), 47 (1710), 72 (1714), 69 (1730), 58 (1739), 86 (1748) | | % of GB GDP | BoE A29 | high |
| eng_long_yield | 6.0 (1705), 8.3 (1710), 5.0 (1715), 4.0 (1720), 3.3 (1730), 3.0 (1740) | | % | BoE A31 (new issues, then 3% annuities) | high |
| dutch_rate | 8.33 (1600) → 6.25 → 5 → 4 (1655) → 3–4 (1700) → 2.5–3 (1740); a 1m-florin loan at 3% "in two days" | | % | Parker 1976 via Tilly (the 3%); the path [unverified] | medium |
| french_rate | 8.33 on rentes (1522); 5–8 nominal and 10–25 effective on advances in the 17th c.; ~6–7 against Britain's 3–4 in 1740–89 | | % | [unverified] (Hamilton, Velde & Weir, Bonney) | low |
| castile_rate | juros 5–7.1; asientos ~10–20 | | % | [unverified] (Drelichman & Voth) | low |
| castile_juro_burden | 0.65 (1543) | | share of regular revenue paid out as annuities | Elliott via Tilly p. 79 | high |
| castile_defaults | 4 under Philip II (1557, 1560, 1575, 1596); then 1607, 1627, 1647, 1652(?), 1662(?) | | | EH.net review of D&V (four); dates [unverified] | medium |
| france_defaults | 1558–59, 1598, 1634, 1648, 1661, 1715–26, 1759, 1770, 1788 | | partial defaults and reductions | 1788 [WP]; others [unverified] (Reinhart & Rogoff list) | medium-low |
| army_share_pop (Tilly) | Spain 0.3/2.5/0.7; France 0.1/0.4/2.1; England 1.0/0.7/5.4; Netherlands –/1.3/5.3; Sweden –/1.5/7.1; Russia –/0.3/1.2 | | % of population, 1500/1600/1700 | Tilly Table 3.2 (read) | medium (paper strengths) |
| army_share_pop, others | Prussia 3.6 (1740); Hesse-Cassel 7; Dutch Republic 6.3 (1712) [calc]; Poland ~0.2 (1717) [unverified]; Ottoman janissaries 0.3 (1699) [calc] | | % | [WP] Dwyer; Tilly; [WP] van Nimwegen | medium |
| paper_to_effective | 0.6 | 0.5–0.8 | effective ÷ authorised strength | Parrott, Lynn [unverified] | low |
| soldier_pay_ratio | Landsknecht 1.5× (1500) → 1.0× (1600); Spanish foot 0.85× (1550) → 0.45× (1600); English foot 0.35× London, 0.9× national (1700); French foot ~0.35× with bread; janissary entry pay 0.2× plus keep | | × unskilled day wage | [calc]; pay rates [unverified] except the janissary rate [WP] | low-medium |
| flanders_mutinies | 45 | | 1572–1609 | Parker 1996 [WP] | high |
| longest_mutiny | 625 | | days (Hoogstraten 1602–04) | van Nimwegen [WP] | high |
| dutch_pay_interval | 42 | | days | [WP] | high |
| annual_attrition | 0.25 | 0.15–0.5 | share of men lost a year to disease and desertion | [unverified] (Parker, Lindegren, Lynn) | low |
| firearm_share_infantry | 0.62 (Dutch company, 1590s), 0.75 (tercio, 1634), ~1.0 (c. 1700, bayonet) | | share | [WP] van Nimwegen; [WP] Parker; 1700 [unverified] | medium |
| field_army_per_side | 20–30k (1500–50); 15–40k (1618–48); 50–90k (1700–09) | | men | §4 [unverified] | medium |
| great_power_wars | 34 / 29 / 17 wars; war under way 95 / 94 / 78% of years | | 16th / 17th / 18th c. | Levy via Tilly Table 3.1 | high |
| french_army_authorised | peace: 10k (1610), 72k (1660s), 165k (1680s), 140k (1698), 160k (1750s); war: 200k (1635–48), 280k (1672–78), 420k (1688–97), 380k (1701–14), 390k (1740–48) | | men | Lynn 1994 [WP] | high (as authorised) |
| dutch_army | 20.5k (1588), 62k (1607), 70k (1629), 30k (1650), 90k (1672), 102k (1689), 45k (1700), 119k (1712), 127k (1748); about half foreign | | men | [WP] van Nimwegen | medium-high |
| janissaries | 7.2k (1523), 13.6k (1574), 23.2k (1592), 37.6k (1609), 51.0k (1654), 62.8k (1687), 67.7k (1699), 43.6k (1710s) | | men (paper) | Ágoston 2014 [WP] | high |
| sejms_without_laws | 53 of ~150 (1573–1763), 32 of them by liberum veto; under Augustus III, 1 of ~30 years' sessions | | | Jędruch; Davies [WP] | medium |
| ferme_generale | 40 farmers, ~700 central staff, ~25,000 local agents; more than half of revenue by 1789 | | | [WP] | medium |
| ottoman_civil_officials | ~2,000 | | late 18th c. | Quataert [WP] | medium |
| battle_fleet | up to ~100 ships (17th c.); 10–25 ships of the line (mid-18th c.) | | per fleet | [WP] | medium |

**War pressure** (Karaman & Pamuk 2013 appendix): the war's yearly casualties in thousands (combat, disease,
captured and missing) are halved. Each half is divided by its coalition's population in millions. So 1 unit means
your side's share of the casualties equals 0.1% of your side's population a year.

## 1. State revenue

**England, from the Bank of England workbook (read).** Nine-year averages, £000s: 117 (1500), 450 (1550,
inflated by monastic land sales of 186 and mint profit of 182), 558 (1600), 2,314 (1650), 2,257 (1689). Single
years, £m: 3.77 (1700/01), 5.18 (1710/11), 6.24 (1740/41). Population (Broadberry et al.): 2.20m (1500), 3.02m,
4.12m, 5.31m, 5.20m (1700), and 6.97m for Great Britain in 1740. Silver per £: 173 g (1464–1526), 115 g
(1560–1601), 111.4 g after 1601. Allen's London labourer earned in g of silver a day: 3.6 (1500), 2.1 (1550,
debased coin), 5.7 (1600), 8.8 (1650), 10.8 (1700), 11.0 (1740). Those inputs give table A **[calc]**. The BoE's
national average weekly earnings ÷ 6 give a lower wage: 2.7d a day in 1500 and 8.8–9.4d in 1700–40. On that
wage the days are 4.6 (1500), 5.3 (1600), 12.3 (1650), 19.8 (1700) and 22.8 (1740) **[calc]**. Revenue rose about
×11 in silver per head between 1500 and 1740, and the jumps come in 1640–60 and 1689–1714.

**Mix (read).** Domain income ("crown revenues") was about a third of English revenue in 1500, 17% in 1600, 11%
in 1640 and negligible after 1689 **[calc]**. Indirect taxes rose from about two-thirds of taxes (1500) to 70%
(1640) and 74% (1685). After 1700 the excise overtook customs: 26% of taxes against 42% in 1700, 41% against
23% in 1740. Land and assessed taxes held at about a quarter to a third.

**Other states.** These are **[calc]** from totals I recall **[unverified]** and Allen's wages (read). Allen's
silver wage in g a day, 1600 / 1700 / 1740: Amsterdam 6.4 / 8.6 / 9.0; Paris 6.1 / 7.1 / 4.4; Valencia 8.3 / 6.3 /
5.4; Vienna 3.1 / 3.2 / 3.2; Leipzig 2.4 / 3.4 / 3.3; Kraków 3.7 / 2.5 / 2.3. Istanbul (Pamuk): 3.3 g (1489), 4.2
(1600), 4.2 (1649), 3.2 (1701), 3.4 (1720). The akçe held 0.675 g of silver in 1489, 0.288 g in 1600 and 0.132 g in
1701.
- Castile: under 900,000 reales in 1474, 26 million in 1504 (Elliott via Tilly). That is about 18 g a head, or ~4
  days **[calc]**. In the 1590s, 10–13m ducats is about 55–70 g a head, or 6–8 days **[calc; totals
  unverified]**.
- France: "about 50 hours of an ordinary laborer's wages per capita" in 1600 (Tilly, p. 74, read), so about 5
  days. In 1740, about 200m livres × 4.5 g ÷ 24.5m people ≈ 37 g, or 8–9 Paris days **[calc; unverified]**.
- Prussia in 1740: about 7m thaler × 19.5 g ÷ 2.4m ≈ 57 g. On Leipzig wages that is ~17 days **[calc;
  unverified]**. Low wages make poor, militarised states look heavy in days.
- Ottoman central treasury, 1527–28: about 278m akçe of a 538m total. The rest was mostly dirlik (timar) revenue.
  That gives ~12 g a head, or 3–4 days; with timars ~7 days **[calc; Barkan totals unverified; dirlik share
  0.37–0.50 in `economy_lords_military.md`]**. Around 1700, about 1bn akçe at 0.13 g ÷ ~20m people gives ~2 days
  **[calc; unverified]**. Karaman & Pamuk 2010 (abstract, read) blame the Ottoman lag on "high shares of
  intermediaries".
- Poland-Lithuania: the kwarta and Sejm grants were too small to pay the army (KP appendix, read). The order of
  magnitude is under 1 day **[unverified]**.

**Share of output.** England: 1.4–3% before 1640, 4–5.4% in 1650–1700, 7% by 1710–40 on BoE GDP (read and
[calc]). O'Brien's national-income figures put it nearer 9–11% by 1700–40 **[unverified]**. The Dutch Republic was
probably 10–15% **[unverified]**, France 5–8% **[unverified]**, and the Ottoman centre under 5% **[unverified]**.

**Spending.** England after 1688 (read): interest took 4% of spending in 1692, 36% in 1697, 56% in 1720, 27% in
1740 and 47% in 1750. Peacetime budgets were half debt service. Military shares were 60–75% in war years
**[unverified, Brewer]**. Hoffman (EH.net review, read): spending went mainly to the military, and Versailles was "a
minuscule part of the state budget". Civil government was 5–15% everywhere **[unverified]**.

**Fitted dynamics (KP 2013 appendix, read).** Revenue per head is 0.55 × last decade's level + 2.9 × war pressure
+ ~15 × urbanisation. Representation alone is not significant. With the three-way interaction, the effect of war
pressure on revenue is 18.0 − 17.2·Repr − 222.9·Urb + 234.1·Repr·Urb (spec. 1). War raises revenue strongly in
rural autocracies (+6.9 at 5% urbanisation). In representative regimes the effect rises with urbanisation (+4.2 at
30%) **[calc]**. This is the paper's main finding.

## 2. Credit

- **Rates.** Britain read above: 6–8% in 1705–10, 3% by 1740. The Bank of England lent £1.2m at 8% in 1694
  **[unverified]**. Holland: "a loan of 1 million florins at only 3 percent in two days" (Parker, via Tilly, read).
  Stasavage (EH.net review, read): city-states borrowed "at substantially lower interest rates" than territorial
  states, and assembly meetings were less frequent the larger the territory. Rates for other states are in table
  B **[unverified]**.
- **Debt against revenue.** Britain: 4.7× in 1700, 10× in 1714, 9× in 1739, 11× in 1748 **[calc, read]**.
  Castile in the 1590s: about 6–8× **[unverified, D&V]**. France in 1715: about 2bn livres against about 160m, so
  12–15× **[unverified]**. The Ottomans, Russia and Poland had almost no funded debt. The Ottomans took no foreign
  loans before the 1850s (Quataert, [WP]). Their substitutes were tax-farm auctions: life-term malikâne from 1695
  **[unverified]**.
- **How defaults worked.**
  - Castile: by 1543, 65% of regular revenue was pledged to juros (Elliott via Tilly, read). A decree suspended
    payment on the short-term asientos owed to Genoese and German bankers. One to three years later a *medio
    general* turned the floating debt into long-term juros at a loss to the lenders **[unverified]**. D&V (review,
    read) say Philip II's four defaults were "effectively re-negotiations". Bankers made money overall. Silver
    taxes were 18–20% of revenue. Contingent clauses tied to the treasure fleet carried a 4% premium.
  - France: the crown defaulted mainly on its own intermediaries. It cut rente payments, forced tax farmers to
    disgorge through *chambres de justice* (1661, 1716), revalued the coinage, and in 1788 paid in IOUs ([WP])
    **[unverified except 1788]**.
- **Banks.** The Bank of Amsterdam (1609, read [WP]) was a deposit and transfer bank on a fixed silver guilder
  (10.16 g, 1618). It held 26m guilders of metal in 1722. It made Amsterdam the market for bills and bonds, but it
  did not lend to the state. The Bank of England (1694) lent to the state and ran its debt **[unverified details]**.
- **Why 3% versus 10%** (mechanisms, from Stasavage, North & Weingast, 't Hart, Dincecco; partly
  **[unverified]**):
  1. Creditors sat in the body that voted taxes: Holland's regents, and Whig bondholders after 1688.
  2. Specific new taxes were earmarked for interest ("funded" debt; Tracy on the Habsburg Netherlands 1515–65,
     via Tilly).
  3. Debt was transferable on a liquid market.
  4. Salaried collectors replaced tax farmers who charged 10–25% on advances.
  5. Serial default built a premium that compounded.

## 3. Armies

**Sizes.** Tilly's table (read), in thousands for 1500 / 1600 / 1700: Spain 20 / 200 / 50; France 18 / 80 / 400;
England 25 / 30 / 292 (army, navy and paid foreigners); Netherlands – / 20 / 100; Sweden – / 15 / 100; Russia – /
35 / 170. France had 18k in 1494, 32k in 1525 and 40k in 1552. Spain had 20k in 1492 and 100k in 1532, and Charles
V had 148k in 1552 (Parker via Tilly). The French, Dutch and janissary series are in table B. The [WP] table "Size
of European armies 1630–1710" shows, for c. 1630 / 1650s / 1690s–1710 (column dates inferred): Habsburg 100 /
20–24 / 110–130k; Brandenburg 12 / 8 / 40k; Poland-Lithuania 17 / 53 / 50k; Denmark-Norway 30–40 / 35 / 53k.
Prussia doubled its army from 38k to 76k (1713–40), reaching 3.6% of the population in 1740 (Dwyer [WP]). In
1681 Russia's new-formation regiments numbered 61k infantry and 29k dragoons and reiters, "more than half" the
army ([WP]). Sweden had 43k in allotted and 33k in enlisted regiments in 1700, and lost ~200k men in the Great
Northern War from under 2m people ([WP]).

**Who raised them.**
- **Contract.** Colonels and captains owned their units and recruited on credit. Parrott (review, read): contracting
  "was not a destructive failure", and many of its structures lasted into the 18th century. Redlich counted about
  1,500 enterprisers in the Thirty Years' War **[unverified]**. Wallenstein raised about 50k in 1625–26 and over
  100k by 1630 on *contributions*: regular levies on occupied districts **[unverified]**.
- **Militias.** The French *milice* (1688) was chosen by lot. England had county trained bands under lords
  lieutenant. Olivares' Union of Arms (1626) set quotas for each kingdom **[all unverified]**.
- **Sweden.** Conscription took one man per rote of ten, from 1544. The allotment system (*indelningsverket*,
  1682) had about four farms keep one soldier and his croft, in regiments of 1,200 ([WP]).
- **Ottoman.** Timariot cavalry (about 40k sipahis, Nicolle [WP]) gave way to paid janissaries and sekbans. The
  janissaries grew ×9 from 1523 to 1699 ([WP]). The devşirme was largely abandoned by about 1648.
- **Poland-Lithuania.** The noble levy (*pospolite ruszenie*) existed alongside a small paid "quarter army" (from
  1562–63, 3–5k men). After 1717 the army was fixed at 24k on paper **[unverified]**.
- **Russia.** Pomest'e cavalry gave way to new-formation regiments (1631–34, again from 1654) and then to
  Peter's recruit levies (from 1699–1705) ([WP]).
- **Prussia.** Under the canton system (1733), each regiment drew on a canton of about 5,000 hearths, and native
  soldiers were furloughed for most of the year ([WP]). About a third to a half of the army were foreigners
  **[unverified]**.

**Pay** **[calc]**, from pay rates I recall **[unverified]** and Allen's wages (read):
- A landsknecht's 4 gulden a month was fixed from about 1490 to 1600. That was about 1.5× an Augsburg labourer in
  1500 and about 1.0× by 1600.
- The Spanish foot soldier's 3 escudos a month (Parker): 0.85× a Valencia labourer in 1550 and 0.45× in 1600.
  [WP] says "per day", which must be a slip.
- The English foot soldier's 8d a day (1660–1790s): 0.35× a London labourer, or about the national average wage.
- Janissary entry pay of 3 akçe a day under Ahmed I ([WP]) against 14.5 for an Istanbul labourer: 0.2×, plus food,
  clothing and seniority raises.

Soldiers' real pay fell in the price revolution. Arrears were normal. Recruits took the pay as a share of loot,
food and bounty.

**Arrears and mutiny.** The Army of Flanders had 45 mutinies in 1572–1609. The first, in 1573, was settled at 60
florins a man. Hoogstraten lasted 625 days. The 1576 sack of Antwerp killed about 8,000 ([WP], Parker). In 1574
the army cost 1.2m florins a month while Castile sent 300k ([WP]). The Dutch paid every 42 days. Their captains,
and then "military solicitors", advanced the pay, and mutinies were rarer ([WP]).

**Losses.** About 123k men marched the Spanish Road in 1567–1620, 1,000 km in 32–60 days ([WP]). Disease and
desertion probably removed 20–35% a year in the field **[unverified]**. Lindegren's Swedish parish of Bygdeå lost
215 of 230 conscripts in 1621–39 **[unverified]**. The Swedish infantry lost over 10% marching from Düben to
Breitenfeld ([WP]).

**Officers.** Captaincies and colonelcies were bought in France until 1762–76. British commissions were bought
until 1871. In the Habsburg army the regiment's owner (*Inhaber*) named its officers **[unverified]**. The officer
to man ratio in the Army of Flanders reached about 1:4 by the 1650s ([WP]).

**When standing forces became the norm.** Ottoman janissaries from the 14th century; Venice's paid companies from
the 15th; France 1445 (cavalry), with a large peace army from the 1660s; Spain's tercios from the 1530s and the
Army of Flanders 1567–1706; the Dutch Republic 1588; Sweden the 1620s; the Habsburg monarchy 1649 (about 20–24k);
Brandenburg 1656–60; England 1661 (Guards), with Parliament's annual Mutiny Act from 1689; Russia the 1650s, then
1700; Poland-Lithuania never more than a small force. The trigger was always a long war that left trained men and
debts. Rulers kept the troops when peacetime revenue could pay for them and disbanding was the greater risk.

## 4. Warfare

- **Battle sizes** **[unverified, standard figures]**:
  - Pavia 1525: 23k against 26k.
  - Breitenfeld 1631: 42k against 35k.
  - Lützen 1632: 19k against 19k.
  - Rocroi 1643: 23k against 27k. Of 18k Spanish infantry, 7k were captured and 8k killed ([WP]).
  - Blenheim 1704: 52k against 56k. The allies lost ~23% and the Franco-Bavarians over 50% with prisoners.
  - Malplaquet 1709: 86k against 75k. The winners lost ~25%.

  Typical losses: winners 10–25% and losers 25–60% including prisoners **[calc]**. These are higher than the
  1300–1500 winners' 2% in `battle_siege_ransom.md`.
- **Sieges.** The bastioned trace spread out of Italy in the 1530s–40s. Siena bankrupted itself on defences in
  1544. Amsterdam's 22 bastions cost 11m florins ([WP]). Lengths **[unverified except Ostend]**: Haarlem 7 months
  (1572–73); Ostend 3 years (1601–04), with 80k Spanish and 60k Dutch casualties ([WP]); Breda about 10 months
  (1624–25); La Rochelle 14 months (1627–28); Candia 21 years (1648–69); Vienna 2 months (1683); Lille about 4
  months (1708). Vauban's regular attacks took 2–8 weeks. Sieges far outnumbered battles. Parker's thesis is that the trace caused bigger armies. Parrott found that
  French armies did not grow while it spread ([WP]).
- **Arms ratios.** Maurice's company (1590s) was 38% pike, 25% musket and 37% arquebus ([WP]). The tercio from
  1634 was 75% musket. Pikes were gone by about 1700–05 **[unverified]**. In the last battles of the Thirty Years'
  War cavalry outnumbered infantry ([WP]). It was about 20–30% c. 1700 **[unverified]**. Artillery ran at 1–3 guns
  per 1,000 men **[unverified]**.
- **Logistics.** Contributions (1620s–40s) gave way to magazines and depots (Le Tellier and Louvois, 1660s–90s;
  Lynn [WP]). Field armies were generally under 50k before the mid-17th century and over 100k in the 18th ([WP]).
- **Frequency.** Great-power wars (Levy, via Tilly, read): 34 in the 16th century, 29 in the 17th and 17 in the
  18th, under way 95%, 94% and 78% of years. Tilly prints average durations of 1.6, 1.7 and 1.0 years. Those cannot
  fit 95% coverage (34 × 1.6 = 54 war-years), so the duration column is probably misprinted.
- **Cost against revenue.** Britain in 1710: spending 2.9× revenue (read). Flanders in 1574: about 14m florins a
  year **[calc]**, about Castile's entire revenue **[unverified]**.

## 5. Navies

- **Ships.** The *Henry Grace à Dieu* (1514) carried 700–1,000 men. The *Mary Rose* carried over 200, including 185
  soldiers ([WP]).
- **Tonnage.** Glete's displacement series as I recall it **[unverified]**:
  - England/Britain: about 50k t in 1650 and about 200k t by 1700.
  - France: about 20k t in 1650, about 200k t in the 1690s, then a collapse to about 50k t by 1720 and about 90k t
    in 1740.
  - Dutch Republic: about 30k t in 1650, about 110k t in 1700 and about 65k t in 1740.
- **Building costs** **[unverified]**: *Sovereign of the Seas* (1637) £65,586, paid by Ship Money; HMS *Victory*
  (1765) £63,176; a 70–74-gun ship c. 1700–50 £20–40k fitted.
- **Running costs.** The Admiralty budgeted £4 per man a month for pay, victuals and wear **[unverified]**. That
  makes a 500-man ship about £24k a year and 40,000 seamen about £1.9m, or half of Britain's revenue in 1700
  **[calc]**.
- **Galleys.** Lepanto (1571) set about 210 Christian galleys and galleasses against about 230 Ottoman galleys
  plus galliots. The Ottomans rebuilt the fleet within a year **[unverified]**.
- **Manning.** The Royal Navy had 40–50k men in war, raised by the press. Colbert's *inscription maritime*
  (1668–73) registered 50–60k seamen **[unverified]**.
- **Convoy and privateering.** Dutch convoy and licence duties paid for the five admiralties. Dunkirk privateers
  in the 1620s–40s and the French *guerre de course* after 1693 took thousands of prizes **[unverified
  magnitudes]**.

## 6. Administration

- **Officials.**
  - France: 40 farmers-general, 700 central staff and ~25,000 local agents of the Ferme ([WP]).
  - France: about 46,000 venal offices in Colbert's 1664–65 count, worth about 420m livres. That is one office per
    ~400 people, against one British fiscal officer per ~1,000 **[unverified]**.
  - Britain: about 2,500 full-time fiscal staff in 1690 and about 8,000 by 1780 (Brewer) **[unverified]**.
  - Ottoman Empire: about 2,000 civil officials in the late 18th century ([WP]).
- **Venality.** The paulette (1604) charged 1/60 of an office's value a year and made offices hereditary ([WP]). In
  the 1620s–30s sales of offices brought in a quarter to a half of ordinary revenue **[unverified, Bonney]**.
- **Intendants.** Intendants (about 30 généralités) were abolished in 1648 and back by 1653 **[unverified]**. In
  England the lieutenancy and unpaid JPs governed the shires.
- **Collectors.** England ended the customs farm in 1671 and the excise farm in 1683, and a salaried excise
  followed **[unverified dates]**; gentry commissioners assessed the land tax on fixed county quotas. In France
  venal receivers collected the taille and the Ferme the indirect taxes, while the pays d'états voted *dons
  gratuits*. Castile's towns collected the alcabala and millones by *encabezamiento*. Holland's towns collected,
  with excises farmed until 1748. The Habsburg estates collected the yearly Kontribution until 1748. The Ottomans
  used tax farmers, then life-term holders (1695) and local ayan. How much stuck to collectors' hands: tax farmers'
  margins were 10–20%, and under venal and farmed systems perhaps a third to a half of what taxpayers paid never
  reached the treasury **[unverified]**. Karaman & Pamuk make "intermediaries" the cause of the Ottoman gap (read).
- **Speed of orders.** The 1505/1516 Taxis contracts set Brussels–Innsbruck at 5.5 days and Brussels–Toledo at 12
  **[unverified]**. The Taxis held the imperial postmastership, hereditary from 1615 ([WP]). For Venice's news
  times see `diplomacy_and_war.md` §9.
- **Cadastres and censuses** **[unverified dates]**: Ottoman *tahrir* surveys until about 1600, then abandoned;
  Swedish land surveys from the 1630s; Bohemia's *berní rula* (1654); Russia's poll-tax revisions (1718–24);
  Milan's cadastre (begun 1718); Savoy's (1728–38); Spain's Ensenada survey (1749–56); Sweden's Tabellverket
  (1749). England had none: the 1692 land-tax quotas were frozen.
- **Assemblies** **[unverified dates except Poland and France]**: England's Parliament met every year after 1689,
  and the Dutch States General sat permanently. The French Estates General did not meet from 1614 to 1789, though
  provincial estates survived. The Cortes of Castile were not summoned after the 1660s; those of Aragon, Valencia
  and Catalonia were abolished in 1707–16; Portugal's last met in 1698. Denmark became absolute in 1660. Sweden's
  Riksdag was subordinated under Charles XI (1680–1718), then ruled in 1719–72. Brandenburg's last general Landtag
  (1652–53) granted taxes for six years and confirmed the nobles' lordship over their peasants. Bohemia's 1627
  ordinance made the crown hereditary. The diets of Hungary and Württemberg survived. Russia's Zemsky Sobor faded
  after 1653. Poland-Lithuania's Sejm met but was paralysed (table B). What decided survival: whether the assembly
  controlled collection, whether its members held the debt, the territory's size (Stasavage, read), and whether
  the crown could pay the army without a new grant.

## 7. The nobility's changing place

- **Disarming.** The 1504 Statute of Liveries **[unverified date]** restricted English retaining. In 1626 Richelieu
  ordered inland fortifications razed and banned duelling. Bouteville was executed in 1627. After 1646–51 the English
  Parliament slighted castles. Swedish reductions (1680) took back crown land given away to nobles **[all
  unverified]**.
- **Service.** Nobles moved into commissions, court office and robe office: Russia's service ranks, the Prussian
  Junker officer corps, Spanish and French court nobilities. Status costs (court residence, purchased office,
  regiments run at a loss) made nobles crown debtors and clients **[unverified]**.
- **Revolts.** Dates are well established. Causes and outcomes are my summaries **[unverified]**.

| revolt | dates | cause | outcome |
|---|---|---|---|
| Comuneros (Castile) | 1520–21 | foreign ministers, taxation | towns crushed; nobles sided with the crown |
| Pilgrimage of Grace | 1536–37 | religious change, taxes | leaders executed |
| Northern Rising | 1569 | religion, northern magnates | last magnate rising in England |
| Dutch Revolt | 1566/68–1648 | taxes (the Tenth Penny), privileges, religion | independent republic |
| French Wars of Religion | 1562–98 | noble factions | crown survives |
| Bocskai (Hungary) | 1604–06 | religion, privileges | estates' rights guaranteed |
| Zebrzydowski rokosz | 1606–09 | the king's reform plans | king wins the battle (Guzów 1607) but concedes |
| Bohemian revolt | 1618–20 | religion, election of the king | White Mountain; confiscations; 1627 ordinance |
| Celali (Anatolia) | 1595–1610, 1620s, 1647–48 | debasement, demobilised sekbans, famine | ~80k rebels killed by 1608; Great Flight; strong leaders bought into office ([WP]) |
| Catalan revolt | 1640–52 | billeting, Union of Arms | Barcelona falls; liberties kept |
| Portuguese restoration | 1640–68 | Union of Arms, taxes | independence |
| Fronde | 1648–53 | war taxes, office-holders' rights | crown wins; personal rule from 1661 |
| Lubomirski rokosz | 1665–66 | election of a successor in the king's lifetime, reform | rebels win; the king abdicates in 1668 |
| Wesselényi conspiracy | 1664–71 | Habsburg policy after Vasvár | leaders executed |
| Thököly | 1678–85 | kuruc rising | – |
| Rákóczi | 1703–11 | kuruc rising | Peace of Szatmár: amnesty and estates kept |
| Russia | 1670–71 (Razin), 1682 and 1698 (streltsy), 1707–08 (Bulavin) | – | – |
| Janissary risings | 1622, 1648, 1687, 1703, 1730 | – | sultans killed or deposed |

- **When armed defiance ended.** Approximately: England after 1569 (1642 was Parliament's war, not the lords');
  France after 1653; Castile after 1521; Bohemia and Austria after 1620; Brandenburg-Prussia in the 1660s–70s;
  Hungary in 1711, and then only by negotiation. It never ended in Poland-Lithuania, where confederation and
  rokosz were legal rights, nor among Ottoman provincial power-holders.

## 8. Divergence: mechanisms a simulation could contain

1. **Timing of war pressure** (Ertman, Tilly). Sustained war before the 16th century, before trained clerks and
   credit markets existed, locked in venal and farmed (patrimonial) administration: France, Spain, the Italian
   states. Late pressure met available technique, which made bureaucratic states: German states, and Britain after
   1688.
2. **Commercial wealth and credit** (Tilly's capital-intensive path; Stasavage; 't Hart). Merchant-dominated,
   compact polities borrowed cheaply and could consent to heavy indirect taxes. Coercion-intensive states (Russia,
   Prussia, Sweden) took men and grain directly. KP's three-way interaction measures this.
3. **Existing assemblies** (Ertman, Downing). Assemblies built on local self-government (England, Sweden,
   Hungary, Poland) survived. Whether they made a strong state depended on (4) and (5). Downing adds that where war
   could be paid from abroad (Dutch trade, Swedish conquest and subsidy, insular Britain), estates survived.
4. **Who controlled collection** (Kiser, KP 2010). Intermediaries (farmers, venal officers, estates, ayan) captured
   increments of revenue. Salaried collection raised the yield and the credit, at a fixed cost.
5. **Military fixed costs** (Hoffman; Gennaioli & Voth). Fortresses, fleets, drilled infantry and artillery raised
   the minimum scale of a viable state. Low-capacity polities were absorbed. Hoffman's tournament also needs
   rivals of similar size, no hegemon and low costs to start a war (review, read).
6. **Geography.** Distance raised the cost of assemblies and of command. Sea frontiers allowed a small army and a
   navy that could not stage a coup.

## Modelling notes

**State variables, per polity:**
- revenue per head in days, with shares by channel (domain, direct, indirect, customs, office sales, borrowing);
- an intermediary leakage rate per channel;
- a collection technique for each channel (farmed, venal, estates, salaried), whose efficiency grows with years in
  use;
- debt stock and a credit premium (base rate + default reputation − creditor representation − funding − market
  liquidity);
- assembly strength, meeting frequency, merchant share and fiscal consent;
- a standing army, split into crown regiments, contracted units, lords' contingents and militia, with paper and
  effective strength;
- officer proprietorship;
- fortress and navy stocks;
- urbanisation;
- courier speed and survey coverage (cadastre or census);
- for each great lord: armed retinue, fortified seats and office held.

**Rates:**
- Revenue: R(t+10y) = 0.55·R(t) + 0.45·R* + b·war pressure, where b depends on regime and urbanisation (KP). Leakage
  falls only when a channel is converted, at a one-off cost and with resistance from the intermediaries.
- Interest falls 1–2 points a decade while credible (Holland 1600–55; Britain 1693–1740). Default adds 3–8
  points and halves lending for a decade **[unverified magnitudes]**.
- Army: wartime strength 2–3× peacetime. Paper strength 1.3–2× effective. Attrition 25% a year. Arrears
  over about 12 months trigger mutiny with probability 0.1–0.3 a year **[unverified, from 45 mutinies in 37
  years]**.
- A lord's capacity to resist decays with the crown's siege train, the fortress-demolition policy and the share of
  his income from office.

**Calibration targets** (days of urban wage; army as % of population):

| date | target |
|---|---|
| 1340 | England ~2 days; field army 0.2–0.7% (earlier files) |
| 1500 | everyone 1–4 days; armies 0.1–1% |
| 1600 | Castile 6–8, France ~5, England ~3, Ottoman 2–3; Spain's army 2.5% |
| 1650 | Dutch 15–25, England ~5.5 |
| 1700 | Dutch ~20, England 7.5 (5% of GDP), France 5–6, Prussia 10–13, Ottoman ~2, Poland <1; armies 2–7% in the warring north |
| 1740 | England 9 (7% of GDP; debt 58% of GDP at 3%), Prussia 15–18 with 3.6% under arms, France 8–9 at 6–10% interest, Habsburg 5–6, Russia 4–5, Ottoman 2–3, Poland <1 with about 0.2% under arms |

Each outcome should arise from the same rules:
- **Absolutism:** early war and venal collection.
- **Parliamentary fiscal-military state:** an assembly with creditor seats, then salaried excise.
- **Noble republic:** an assembly with veto, a rural economy and no war-driven centralisation.
- **Decentralising empire:** farming out collection to intermediaries and a large territory.

## Sources read

- Bank of England, *A Millennium of Macroeconomic Data* (sheets A2, A9, A26, A27, A29, A31, A47):
  https://www.bankofengland.co.uk/-/media/boe/files/statistics/research-datasets/a-millennium-of-macroeconomic-data-for-the-uk.xlsx
- Allen, labourers' wages: http://gpih.ucdavis.edu/files/Allen_European_labourers_1264-1913.xlsx
- Pamuk, Istanbul wages: http://gpih.ucdavis.edu/files/Istanbul_1469-1914.xls
- Karaman & Pamuk 2013, appendix:
  https://static.cambridge.org/content/id/urn:cambridge.org:id:article:S0003055413000312/resource/name/S0003055413000312sup001.pdf ;
  abstract https://doi.org/10.1017/S0003055413000312
- Karaman & Pamuk 2010, abstract only: https://doi.org/10.1017/S0022050710000550
- Tilly, chs 1, 3, 6 (Tables 3.1, 3.2; pp. 74–79, 89–90):
  https://pages.ucsd.edu/~bslantchev/courses/ps240/06%20Domestic%20Organizations%20and%20International%20Behavior/Tilly%20-%20Coercion,%20capital%20and%20European%20states%20%5BCh%201,3,6%5D.pdf
- EH.net reviews:
  - Drelichman & Voth: https://eh.net/book_reviews/lending-to-the-borrower-from-hell-debt-taxes-and-default-in-the-age-of-philip-ii/
  - Stasavage: https://eh.net/book_reviews/states-of-credit-size-power-and-the-development-of-european-polities/
  - Hoffman: https://eh.net/book_reviews/why-did-europe-conquer-the-world/
  - Parrott: https://eh.net/book_reviews/the-business-of-war-military-enterprise-and-military-revolution-in-early-modern-europe/
- Wikipedia:
  - https://en.wikipedia.org/wiki/Military_revolution
  - https://en.wikipedia.org/wiki/Army_of_Flanders
  - https://en.wikipedia.org/wiki/Spanish_Road
  - https://en.wikipedia.org/wiki/Dutch_States_Army
  - https://en.wikipedia.org/wiki/French_Royal_Army_(1652–1830)
  - https://en.wikipedia.org/wiki/Janissaries
  - https://en.wikipedia.org/wiki/Allotment_system
  - https://en.wikipedia.org/wiki/Canton_System_(Prussia)
  - https://en.wikipedia.org/wiki/Regiments_of_the_new_order (served the Imperial Russian Army article)
  - https://en.wikipedia.org/wiki/Liberum_veto
  - https://en.wikipedia.org/wiki/Celali_rebellions
  - https://en.wikipedia.org/wiki/Timar
  - https://en.wikipedia.org/wiki/Economic_history_of_the_Ottoman_Empire
  - https://en.wikipedia.org/wiki/Paulette_(tax)
  - https://en.wikipedia.org/wiki/Ferme_générale
  - https://en.wikipedia.org/wiki/Bank_of_Amsterdam
  - https://en.wikipedia.org/wiki/Star_fort
  - https://en.wikipedia.org/wiki/Ship_of_the_line
  - https://en.wikipedia.org/wiki/Thurn-und-Taxis_Post
  - https://en.wikipedia.org/wiki/List_of_sovereign_debt_crises

**Gaps to fill when search is available:**
- Karaman & Pamuk 2010, Table 2 (per-head revenue for all states). This would replace most **[unverified]** cells
  in table A.
- Glete's tonnage tables.
- Brewer's staff and army series.
- Doyle and Mousnier on numbers of offices.
- Drelichman & Voth's debt and revenue series.
- Lynn's paper versus effective strengths.
- Stasavage's and Epstein's interest-rate panel.
