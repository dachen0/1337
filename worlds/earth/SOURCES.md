# Sources of the earth world

All geodata are in the public domain; nothing from another game's map (province shapes, lists, tags or colours) is
used. Downloads are cached outside the repository by `tools/earthgen/fetch.py`; only derived files are committed.

| Data | Use | Licence |
|---|---|---|
| Natural Earth 1:10m land, minor islands | land mask and coastline | public domain (naturalearthdata.com) |
| Natural Earth 1:10m lakes, historic lakes, European lakes | lakes (historic outlines for the Aral Sea and Lake Chad; reservoirs left out) | public domain |
| Natural Earth 1:10m rivers and lake centrelines, European rivers | river classes for the density model and borders | public domain |
| Natural Earth 1:10m geography regions and marine areas | names of empty land and of sea zones | public domain |
| Natural Earth 1:10m populated places | fallback province names and density hints (modern places) | public domain |
| Natural Earth I (NE1_HR_LC) land-cover raster | land cover classes: density, terrain, and the rain the geography layers allow | public domain |
| Natural Earth 1:50m admin 0 countries | only `tools/earthgen/stats.py`'s area table | public domain |
| ETOPO 2022 60 arc-second surface elevation (NOAA NCEI) | heights, roughness, heightmap, rivers by flow | public domain (US government work) |

Hand-written inputs in `src/map/`: strait positions; the Zuiderzee as water (modern polders removed); desert roads
(Sijilmasa–Taghaza–Walata, the Tuat road, Ghadames–Ghat–Agadez, the Fezzan road, the Forty Days Road, the
Libyan coast, Qus–Aydhab, Berber–Suakin, the Hajj roads from Damascus, Cairo and Kufa, Mecca–Sana'a, the Syrian
desert, Khwarazm–Merv and –Saray, Herat–Kandahar, Yazd–Kerman–Hormuz); density anchors: rough orders of magnitude
of 1330s people per km² by region from the general literature on medieval demography (J. C. Russell, *Late Ancient
and Medieval Population*, 1958; C. McEvedy and R. Jones, *Atlas of World Population History*, 1978; for England
Broadberry et al., *British Economic Growth 1270–1870*, 2015). They set province sizes and wastelands only;
populations come from the gazetteer (`src/*/regions_1337.json`, sources in each region's NOTES.md).
