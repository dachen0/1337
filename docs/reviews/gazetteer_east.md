# Review: east gazetteer for 1 January 1337

Files reviewed: `worlds/earth/src/east/` (polities, places, lordships, regions, wars, cultures, religions, NOTES.md),
checked against the centre, south and west gazetteers. December 2026.

## Verdict

The east gazetteer is sound: every one of its 49 rulers is the one reigning on the day, the contested places of
1336–37 (Muraköz, Kuyavia, Nicomedia, Severin, Tver) have the right owners, the coordinates are accurate, and the
regional populations (20.2M) agree with McEvedy and Jones and are not too low. Its errors were second-rank office
holders, a few dates and names, seven rural anchors named after towns founded long after 1337, and places counted
twice with the south. I fixed all of those that I could prove, and what remains open is either a choice between
regions or a point the sources do not settle.

## Method

- **Rulers and ties.** Every polity was read for ruler, birth year, house, spouse, children, heir, capital and
  overlord. They were checked from knowledge, and the doubtful ones against Wikipedia (en, pl, ru, hu, hr, sr).
- **Places.** All capitals and seats (130), and the 150 largest places, were read for owner, name and population.
- **Coordinates.** Every non-rural place was compared with the GeoNames cities15000 list:
  - 290 places matched a GeoNames entry within 15 km;
  - the five matches over 15 km away were all namesakes (Câmpulung, Cherson, Bolesławiec on the Prosna, Köneürgenç
    and Kashan), and the file's coordinates are the right ones for the medieval places;
  - the remaining places had no GeoNames entry to compare against.
- **Lordships.** All 82 lordships were read, and the 40 with the most places were checked for head, kind and the
  hereditary flag.
- **Wars and populations.** All 72 war records were read for the state on the day. Region totals were compared with
  the literature. Densities per region were estimated from the province areas in `worlds/earth/map/earth_provinces.json`:
  they range from 0.1/km² in the steppe to 25–35/km² in the Aegean and around Constantinople.
- **Neighbours.**
  - Tags were compared across all four gazetteers.
  - The loader's 5 km merge of places was simulated, to see which copy of each duplicated place survives.
  - War records were compared by their parties.
- **Validation.** A validator, kept in the session scratchpad, checks:
  - unique ids and names;
  - that every owner, region, culture, religion, minority, capital, seat, lordship and war party resolves;
  - that each capital is owned by its polity, and each lordship's realm equals its places' owner;
  - that every overlord has a tie record;
  - that every polity and region has a place;
  - that coordinates are in bounds and place kinds are valid.

  It reported 0 errors before the edits and 0 after.

## Findings: fixed

| What | Where | Was | Now | Confidence | Source |
|---|---|---|---|---|---|
| Duke Stephen's birth | polities `HUN`, child Stephen | born 26 Sept 1332 | born 20 August 1332 | likely | en.wikipedia *Charles I of Hungary* and *Stephen, Duke of Slavonia* (Illuminated Chronicle) |
| Coloman's see | polities `HUN`, child Coloman | bishop of Győr from 1337 | elected bishop of Győr in 1336 | likely | en.wikipedia *Charles I of Hungary* |
| Name of Ragusa | polities `RAG` | Republic of Ragusa | Commune of Ragusa (the tag is unchanged) | likely | en.wikipedia *Republic of Ragusa*: "Republic" is used from 1358, after Venetian rule ended |
| Bishop of Zagreb | lordships `hu_zagreb` | not established | Ladislaus of Kabol (Ladislav Kobol), bishop 1326–43 | certain | hr.wikipedia *Zagrebačka nadbiskupija* (list of bishops) |
| Count of the Székelys | lordships `hu_szekely` | Hermann Lack (Lackfi), 1328–43 | Lack of the Hermán kindred, count 1329–43 | likely | hu.wikipedia, list of the counts of the Székelys |
| Ban of Macsó | lordships `hu_macso`; place Macsó | Nicholas Ostffy | Nicholas of the Osl kindred, ban 1335–39 | likely | hu.wikipedia, list of the bans of Macsó |
| Head of the Dadiani | lordships `geo_dadiani` | not established | Mamia I Dadiani, eristavi 1323–45 | likely | en.wikipedia *Mamia I Dadiani* |
| Łęczyca | lordships `pl_leczyca` | hereditary: true | hereditary: false; Władysław the Hunchback held it for life (*dożywotnio*), and it escheated in 1352 | certain | pl.wikipedia *Władysław garbaty* |
| Baltic religion | religions `baltic_pagan` | "Baltic paganism (Romuva)" | "Baltic paganism" (the id is unchanged). Romuva is the name of a 20th-century revival | certain | knowledge: Romuva is the 20th-century neopagan movement |
| Lopasnya | places, note | "Ryazan's until 1353" | Moscow's: named in Ivan I's testament, and taken by Oleg of Ryazan only in 1353 | likely | knowledge: Lopasnya appears among Moscow's lands in Ivan I's testament |
| Karpathos counted twice | places | VEN Karpathos in `la_crete`, 11 km from the south's copy, so both survived the merge | removed; the south's copy in `kn_rhodes` stands | certain | south `places_1337.json` |
| Nicomedia counted twice | places | BYZ Nicomedia in `by_asia`, identical to the south's copy in `an_kocaeli` | removed; the south's copy stands | certain | south `places_1337.json` |
| Shu double-owned | places | GOL Shu in `gh_white_horde`, at the same point as the south's CHA Shu | removed; the Chu valley was in the Chagatai ulus | likely | south `places_1337.json`; the Chu and Talas valleys belonged to the Chagatai ulus (knowledge) |
| Chalcedon | places | at 41.02, 29.02, which is Scutari's site, in region `by_asia` | 40.99, 29.03 (Kadıköy), in region `by_constantinople` | certain | coordinates of Kadıköy |
| Byzantine Asia region | regions `by_asia` | "Byzantine remnants in Asia", 40k, which overlapped the south's `an_kocaeli` and `an_philadelphia` | "Philadelphia (Alasehir)", 60k (the south's figure). The loader merges regions with the same name, so one copy is kept and the south's region is no longer reported as having no province. The id is unchanged | likely | south `regions_1337.json`; `Gazetteer.cs` `DropDuplicateRegions` |
| Anachronistic anchors | places, rural | Bucharest, Kriva Palanka, Pazardzhik, Starokostiantyniv, Konotop, Uman, Proskuriv | Dâmbovița fords, Kriva Reka, Upper Maritsa, Upper Sluch, Seym steppe edge, Tikych steppe, Upper Southern Bug, each with a "near modern X" note | certain | first attestations in en.wikipedia: 1459, 1633, 1485, 1561, 1635, 1609, 1493 |
| Severin | places, note | the Hungarian claim was not mentioned | Hungary still named titular bans (Dénes Szécsi, 1335–41) | likely | knowledge; the hu.wikipedia list of the bans of Szörény could not be fetched |

The changes are also listed in the "Review of December 2026" section of `east/NOTES.md`.

## Findings: open

| What | Where | Is | Should be, or the question | Confidence | Source |
|---|---|---|---|---|---|
| War records duplicated with the neighbours | east and centre wars | east `teutonic_lithuanian_war`, `poland_order_truce`, `poland_bohemia_trencin` and `novgorod_sweden_peace` repeat centre's `teutonic_vs_lithuania`, `teutonic_vs_poland`, `bohemia_poland_visegrad` and `sweden_novgorod` | one region should own each record: the design gives Lithuania and Novgorod to east, and Bohemia and the Order to centre | certain (duplication) | the wars files |
| Ties duplicated with the south | east and south wars | east `horde_mamluk_alliance` and `horde_claim_azerbaijan` repeat the south's `mamluk_golden_horde` and `golden_horde_azerbaijan` | keep one copy of each | certain | the wars files |
| Byzantium and Orhan | east `byzantium_ottoman_tribute`; south `ottoman_byzantine_war` | east has a tributary tie (the 1333 payments); the south has an active war | either can be defended for 1 Jan 1337: Nicomedia was still under blockade, so the war was going on while the payments for the Asian towns continued. The two records should agree | likely | knowledge; en.wikipedia on the fall of Nicomedia (1337) |
| Syr Darya counted twice | south `tr_syr` (100k); east `gh_white_horde` (200k) | both include the Syr Darya. The loader keeps east's copies of the shared places (Sygnak, Lower Syr Darya, the delta), so `tr_syr` is left with Otrar, Yasi, Sauran and Shieli | one region should own Otrar and Yasi; the south now marks them GOL, but they were probably Chagatai | open | |
| Northern Khwarazm | east `gh_khwarazm` (300k); south `tr_khwarazm_north` (200k) | the names match, so they merge; east's figure is kept | agree on one figure | open | |
| Holics | east places | HUN Holics is within 5 km of the centre's BOH Hodonín, and is dropped in the merge | minor; the two are real places on opposite banks of the Morava | certain | |
| Modon and Coron | east `la_venetian_morea` (15k) | outvoted in their map province by the Achaean places, so the region's population is not applied | fold it into `la_achaea`, or accept the loss | certain (the effect) | `worlds/earth/history/report.txt` |
| Region name | east `la_crete` | still called "Venetian Crete, Cerigo and Karpathos" | Karpathos is now counted in the south's Rhodes region; harmless | — | |
| Kruja | places | THO | probably Byzantine or local Albanian in 1337 | open | |
| Sarai | places | Sarai at Selitrennoye (47.17, 47.38) | whether Uzbek's capital, Sarai al-Jadid, was at Selitrennoye or at Tsarev is disputed | open | |
| Shirvan capital | polities `SHI` | Shamakhi | Shamakhi or Baku | open | |
| Avars and Cumans | places, religion | the Avars are orthodox and the Cumans tengri | by 1337 the Avar elite was probably turning Muslim, and the Cumans of Hungary were partly Christian | open | |
| Remaining anachronistic anchors | places, rural | Kotel, Karlovo, Kazanlak, Gorna Dzhumaya, Prijedor, Bijeljina, Igoumenitsa, Gryazovets, Focșani, Mohyliv and others | the same renaming as above | likely | |
| Avar capital | report | Khunzakh is not inside the AVR provinces on the map | a map matter, not a data error | — | `report.txt` |

Several items in the brief were already settled by the south's own revision during this review, and I checked them
against the current files:
- the duplicate Shirvanshah tag (SHV) is gone;
- Sighnaq has been moved to 44.16, 66.96;
- Oinaion is TRE;
- the centre's "Polangen" (LIV), which competed with east's Palanga (LIT), is gone.

## Counts

| | Before | After |
|---|---|---|
| Polities | 49 | 49 |
| Places | 1,838 (18 cities, 432 towns, 165 castles, 1,223 rural) | 1,835 (18, 431, 165, 1,221) |
| Ports | 245 | 243 |
| Places tagged with a lordship | 496 | 495 |
| Lordships | 82 | 82 |
| Lordship heads not established | 29 | 27 |
| Hereditary lordships | 48 | 47 |
| Regions | 147, 20,216k | 147, 20,236k |
| War records | 72 | 72 |
| Cultures, religions | 60, 12 | 60, 12 |
| Validator errors | 0 | 0 |
| East copies kept in the cross-region merge | 19 | 17 (Karpathos and Nicomedia are now the south's alone) |
| East copies dropped in the cross-region merge | 1 (Holics) | 1 (Holics) |

## What could not be checked

- The count of Ragusa (the Venetian *comes*) on 1 January 1337: the list pages could not be fetched.
- The princes of Murom, Novosil and Tarusa in 1337: the sources give no secure names.
- The Byzantine governor of the Morea in 1337, and the Catalan vicar-general of Athens on the day.
- The Georgian eristavis other than the Dadiani (Svaneti, Racha, Ksani, Aragvi) and the Frankopan head in 1337.
- The father of Bayalun (Uzbek's Byzantine wife).
- Who held Lutsk in 1337, and when Liubartas took it.
- Several reference pages returned 404 or were unreachable: the hu.wikipedia list of the bans of Szörény, the
  hr.wikipedia list of the counts of Ragusa, en.wikipedia *Elizabeth of Kuyavia*, and en.wikipedia *Hacıemiroğulları*.
- Populations of the small places are mostly marked "population guessed" in the file, and I did not test them one
  by one. The ones I did check (Constantinople, Thessalonica, Novgorod, Kraków, Buda, Caffa, Ragusa) are within the
  literature.
- I did not rebuild the history (`worlds/earth/history/`); `report.txt` predates these edits.
