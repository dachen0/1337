# Sources of the globe world

The same geodata as the earth world (`worlds/earth/SOURCES.md`), all public domain, over the whole globe:

| Data | Use | Licence |
|---|---|---|
| Natural Earth 1:10m layers and Natural Earth I land cover (as in `worlds/earth/SOURCES.md`) | land, coasts, lakes, rivers, names, land cover, from 57°S to 84°N | public domain (naturalearthdata.com) |
| ETOPO 2022 60 arc-second surface elevation, global GeoTIFF `ETOPO_2022_v1_60s_N90W180_surface.tif` (NOAA NCEI, `www.ngdc.noaa.gov/mgg/global/relief/ETOPO2022/data/60s/60s_surface_elev_gtif/`) | heights, roughness, heightmap, rivers by flow | public domain (US government work) |

`tools/earthgen/fetch.py` downloads the GeoTIFF (466 MB) when NCEI's OPeNDAP server, which stage 1 used for its
box, does not answer, and cuts the world's box out of it with its own TIFF reader (deflate, floating-point
predictor); the values are the same product's. Antarctica (south of 57°S) is left out.

Hand-written inputs in `src/` (the stage-1 inputs in `worlds/earth/src/map/` are read first):

- `src/map/density.json`: density anchors for the lands beyond stage 1, orders of magnitude of people per km² from
  C. McEvedy and R. Jones, *Atlas of World Population History* (1978); J.-N. Biraben (1979); W. M. Denevan (ed.),
  *The Native Population of the Americas in 1492* (1992); W. W. Farris, *Japan's Medieval Population* (2006);
  A. Reid, *Southeast Asia in the Age of Commerce* vol. 1 (1988); N. G. Butlin, *Economics and the Dreamtime*
  (1993). They set province sizes and wastelands only.
- `src/placeholders_1337.json`: peoples without states where no gazetteer has landed, each with a population total,
  the range the literature allows and its source (the same works, and the Yuan register of 1290).
- `src/map/crops.json`: crops and animals by zone (A. W. Crosby, *The Columbian Exchange*, 1972; B. D. Smith,
  *The Emergence of Agriculture*, 1995; P. Bellwood, *First Farmers*, 2005; W. M. Denevan, *Cultivated Landscapes
  of Native Amazonia and the Andes*, 2001; F. Bray, *Agriculture*, Science and Civilisation in China 6.2, 1984;
  P. V. Kirch, *On the Road of the Winds*, 2000; C. Ehret, *The Civilizations of Africa*, 2002; R. Law, *The Horse
  in West African History*, 1980).
- `src/map/straits.json`: the globe's straits (positions from modern charts).
- `src/ore_fields_1337.json`: ore fields (sources and [unverified] marks per field).
- Winds and currents (`map/sea_climate.json`) come from the general circulation as given in any physical
  geography, and the monsoons from K. N. Chaudhuri, *Trade and Civilisation in the Indian Ocean* (1985), ch. 6.
