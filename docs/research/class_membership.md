# Who stays in a class: how status passed, where the others went, and the town as a sink

Status: research for family stage 2 (`docs/design/family.md`, "Stage 2: places and moves"). It extends
`marriage_and_households.md` (cited as R§n) and `demography_and_succession.md`. The question is not why nobles were
fertile. It is how membership of a class passed to children, and where children went when it did not.

Tags on every claim:
- **A**: read this session in the work's abstract, or in a summary that quotes the work's own figures (search results
  and catalogue pages). Not the full text.
- **S**: second hand: read this session in another work that cites it.
- **U**: from memory, not checked this session.
- **C**: calculated here.

Confidence: h, m, l. No full text was read this session, so nothing here is tagged "read".

## 1. How status passed

Three rules, by realm and class. The rule, not the birth rate, sets how many of a class's children stay in it.

| Rule | Where | What it does | Evidence |
|---|---|---|---|
| To every legitimate child of a noble father (sons carry it on) | Poland-Lithuania (szlachta), Castile (hidalguía), Hungary | Status does not depend on land or office. Poor nobles farm, serve or rent and stay noble. The class grows with its own natural increase | Shares of 5–10% of the people (below) [S m]; hidalgos "impoverished petty nobles" [S m] |
| To those who live nobly: derogation for trade or manual work | France | A noble who keeps shop or works the land for others loses it. Lines die out and are replaced from below | Forez (Perroy 1962): of 215 lineages known in the 13th century, 66 were gone before 1300; 80 of the 149 left died out 1300–1400; 38 of the 69 left, 1400–1500; 5 of 215 lived to 1789. The largest group of new nobles came "probably from peasant stock" [A m: a transcription of the article's figures, not the journal] |
| To the heir alone; younger sons are commoners | England (the peerage; land by primogeniture and entail) | Only the heir holds the title and the main estate. Younger sons go to the law, the church, trade, arms or a lesser estate; their children are gentry or below | McFarlane (1973): about a quarter of noble families failed in the male line each 25-year generation [S m: secondary summaries of "Extinction and Recruitment"] |

Shares of the people who were noble, families counted:
- Poland-Lithuania 8–10% in older estimates; a regional study (western Poland) says no more than about 3%, another
  3–5% for the whole [S m, disputed].
- Hungary nearly 5% [S m]. Castile and Spain 7–8%, or 5–10% for Poland, Hungary and Castile together [S m].
- France 1–2% (350,000–400,000 people, 1.5–2%, in one estimate) [S m]. England under 1% [S m]. The rest of western
  Europe 1–2%, southern Italy, Scandinavia and Bohemia about 0.5% in the 18th century [S m].
- England 1290: lords, gentry and beneficed clergy about 2% of households (Campbell 2008, the target of
  `econ.landowner_share`) [P].

**Consequence for the model.** Under the heir rule, the class's size is set by its places (manors, estates), and
its natural increase leaves it. Under the rule of living nobly, it is set by places and by income: those who cannot
live nobly leave. Under the rule of every child, the class keeps its increase and its income a head falls: the
share settles where poverty slows its marriages and raises its deaths.

Extinction is the other side: an elite of high fertility still loses lines, because it is small and a line needs a
son. Hollingsworth (1964) on the British peerage found low replacement in the late medieval cohorts [U l: not
found this session]. The model has no lines (that is persons and characters). In pop groups, extinction shows only
as the class's net reproduction, and the evidence for the lay elite (Clark and Hamilton) is that it was high.

## 2. Where the others went

**Down, in England.** Clark and Hamilton (2006), wills of 1585–1638: wealth robustly predicted reproductive
success, and the richest testators left twice as many children as the poorest [A h]. Since the population barely
grew, the children of the rich must have moved down the ladder: "survival of the richest" [A m]. Boberg-Fazlic, Sharp
and Weisdorf (2011) found the same in family reconstitutions 1541–1824 [S m]. De la Croix, Schneider and Weisdorf
(2018) argue that counting celibacy and childlessness narrows the gap [S m].

**The church.** It recruited from every class and left no legitimate heirs where its clergy were celibate (R§8).
- Venice, late 16th century: nearly 60% of patrician women entered convents, most not by choice. Patrician women
  could not marry below their rank, and men could, which left a surplus of women. Sperling treats dowry inflation as
  a consequence of that rule, not its cause [A m: publisher's summary and one review].
- Florence: the Monte delle doti (1425) let fathers save for a daughter's dowry. A convent's entry fee was a
  fraction of a marriage dowry (Molho 1994) [U m: the ratio not checked].
- The younger children's celibacy was the family's choice under impartible holdings and estates. It kept the estate
  whole and the line's status [U m].

**Arms and service.** Younger sons served in the retinues of the great, in royal service, and in companies [U m].
The model's armies take manpower; they do not move class.

**The town.** Younger sons of gentry were apprenticed to London trades. Merchants' sons bought land and rose [U m].

## 3. The other classes

**Peasants' younger children.** In the north-west, most rural youths served as servants to farmers.
- Kussmaul: servants were 13.4% of the population in 63 parish listings, 1574–1821. About 60% of those aged 15–24
  were servants. They made up as much as half the full-time hired labour in farming [A h].
- Service delayed marriage until a holding or a cottage could be had (R§1, the European marriage pattern). In the
  model this is already the place term: the unmarried young stay in the class, and their marriage waits.
- Those who never found a holding became cottagers and labourers (the landless band of wealth W1), or went to
  town [U m].

**Burghers' sons.** Apprenticeship, the guild's places, and the masters' sons first. Many towns did not replace
themselves, and their crafts were filled from the country [U m].

**Clergy.** In Catholic lands the clergy had no legitimate children. They were recruited from every class: younger
sons and daughters of nobles and burghers, and peasants' sons for the parish (R§8) [U m]. Orthodox parish clergy
married, and their sons often succeeded them (stage 1's `family_clergy_marry`) [P].

## 4. The town as a sink

- Wrigley (1967): London 1650–1750 needed about 8,000 more migrants a year than it lost to death and departure to
  grow as it did [S h: Borsay and Crymble et al. citing p. 46].
- The urban graveyard: cities had more deaths than births (density, water, disease), and lived on migrants [S h].
- Sharlin (1978), Frankfurt: the permanent residents (natives and settled migrants) replaced themselves. The natural
  decrease came from temporary migrants: young, unmarried, often servants, who rarely married in the town and some of
  whom died there [S m]. Critics accept the attention to migrants but think the model overstates it [S m].
- What drew people: places in service and the trades, and wages above the country's (wages §6 migration) [P].

**Consequence for the model.** The idle young of a province with no place for them should be leaving it: to the
church where it has places, to town service and trades, and down to labour on the land. A town's own migrants marry
late and die more (stage 1 left towns' factor to this stage). Unemployment of 6–8% that stays idle in its class for
a century is the model's missing exit, not a feature of the period.

## Not verified

- Perroy's Forez figures came from a transcription, not the journal.
- McFarlane's "a quarter each generation" came from secondary summaries.
- Hollingsworth (1964) on the peerage's replacement was not found this session.
- Molho's convent fee against a dowry; the ratio is from memory.
- The Polish share is disputed (3% to 10%).

## Sources consulted this session

- Clark and Hamilton, "Survival of the Richest", *JEH* 66 (2006): EconPapers abstract,
  https://econpapers.repec.org/RePEc:cup:jechis:v:66:y:2006:i:03:p:707-736_00.
- Boberg-Fazlic, Sharp and Weisdorf, KU WP 11-02, https://www.economics.ku.dk/research/publications/wp/dp_2011/1102.pdf
  (cited as found, not read).
- de la Croix, Schneider and Weisdorf, LSE WP 276 (2018), https://www.lse.ac.uk/asset-library/information/wp276.pdf
  (cited as found, not read).
- Sharlin, "Natural decrease in early modern cities", *Past and Present* 79 (1978): as cited in the IUSSP paper
  "Migration and urban graveyards" (2013) and the encyclopedia.com entry "Cities, demographic history of".
- Wrigley, "A simple model of London's importance", *Past and Present* 37 (1967): as cited by Borsay,
  https://www.thebritishacademy.ac.uk/documents/3790/107p167.pdf, and by Crymble, Dennett and Hitchcock
  (UH Research Archive, https://uhra.herts.ac.uk/id/eprint/6234/1/Accepted_Manuscript.pdf).
- Perroy, "Social mobility among the French noblesse in the later Middle Ages", *Past and Present* 21 (1962), pp.
  25–38: transcription at https://racehist.blogspot.com/2015/04/social-mobility-among-french-noblesse.html.
- McFarlane, *The Nobility of Later Medieval England* (1973): https://historicalbritainblog.com/?p=2171.
- Kussmaul, *Servants in Husbandry in Early Modern England* (1981), chapter 1 on Cambridge Core.
- Sperling, *Convents and the Body Politic in Late Renaissance Venice* (1999): publisher's page and the
  *Journal of Interdisciplinary History* review (Project MUSE, https://muse.jhu.edu/article/16095).
- Shares of nobles: Wikipedia "Szlachta" and "Hungarian nobility"; encyclopedia.com "Aristocracy and gentry" and
  "Class, status, and order"; SSOAR document 3490 (western Poland).
