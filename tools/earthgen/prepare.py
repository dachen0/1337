"""Projects the cached geodata onto the map grid and writes the base layers the C# generator reads.

Output folder (in the geodata cache, not the repository):
  meta.json         grid, layer list, region and sea names
  land.u8           1 land, 0 water (Natural Earth land and minor islands, minus lakes, plus src/map overrides,
                    with narrow straits kept open)
  elev.i16          metres above sea level (ETOPO 2022 60", bilinear)
  river.u8          0 none, 1 minor, 2 navigable, 3 great river (Natural Earth centre lines, 4-connected)
  biome.u8          land-cover class from the Natural Earth I raster (see BIOMES)
  georeg.u16        index+1 into meta.regions (Natural Earth geographic regions: deserts, ranges, plains...)
  marine.u16        index+1 into meta.seas (Natural Earth marine names)
  lakes.u16         index+1 into meta.lakes (Natural Earth lake names)
  places.json       Natural Earth populated places inside the frame
  preview_*.png     quick looks
"""
import json
import os
import sys
import time

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import proj  # noqa: E402
import shapes  # noqa: E402

Image.MAX_IMAGE_PIXELS = None
BIOMES = ["water", "ice", "tundra", "boreal_forest", "forest", "open", "grassland", "shrub", "desert"]
REGION_CLASSES = {"Desert", "Wetlands", "Delta", "Tundra", "Plain", "Lowland", "Range/mtn", "Plateau", "Basin",
                  "Valley", "Depression", "Peninsula", "Pen/cape", "Coast", "Geoarea", "Island", "Island group",
                  "Foothills", "Isthmus", "Gorge"}
LON_WINDOW = (-75.0, 125.0)
LAT_WINDOW = (-12.0, 90.0)
T0 = time.time()


def log(msg):
    print(f"[{time.time() - T0:6.1f}s] {msg}", flush=True)


def load_jsonc(path):
    """JSON with // and /* */ comments (outside strings) and trailing commas."""
    s = open(path, encoding="utf-8").read()
    out, i, n, in_str = [], 0, len(s), False
    while i < n:
        c = s[i]
        if in_str:
            out.append(c)
            if c == "\\":
                out.append(s[i + 1]); i += 2; continue
            if c == '"':
                in_str = False
            i += 1
        elif c == '"':
            in_str = True; out.append(c); i += 1
        elif s.startswith("//", i):
            j = s.find("\n", i); i = n if j < 0 else j
        elif s.startswith("/*", i):
            j = s.find("*/", i); i = n if j < 0 else j + 2
        else:
            out.append(c); i += 1
    txt = "".join(out)
    import re
    txt = re.sub(r",(\s*[\]}])", r"\1", txt)
    return json.loads(txt)


WINDOW = None  # (west, east, south, north) of the grid in use when it names one (the globe), else the windows above


def in_window(parts):
    lo = min(p[:, 0].min() for p in parts); hi = max(p[:, 0].max() for p in parts)
    la = min(p[:, 1].min() for p in parts); lb = max(p[:, 1].max() for p in parts)
    if WINDOW is not None:
        return hi >= WINDOW[0] and lo <= WINDOW[1] and lb >= WINDOW[2] and la <= WINDOW[3]
    return hi >= LON_WINDOW[0] and lo <= LON_WINDOW[1] and lb >= LAT_WINDOW[0] and la <= LAT_WINDOW[1]


def wrapped(grid, p):
    """A lon/lat ring or line on a map that wraps east to west: its pixel coordinates kept continuous across the
    seam, plus a copy shifted by the map's width where it runs past either side (the rasteriser clips each)."""
    x, y = grid.to_px_unwrapped(p[:, 0], p[:, 1])
    out = [np.column_stack([x, y])]
    if x.min() < 0:
        out.append(np.column_stack([x + grid.width, y]))
    if x.max() >= grid.width:
        out.append(np.column_stack([x - grid.width, y]))
    return out


def rings_px(grid, parts):
    out = []
    if getattr(grid, "wraps", False):
        for p in parts:
            if p[:, 1].max() < grid.lat_bottom - 0.5:
                continue  # below the frame (Antarctica)
            out.extend(wrapped(grid, p))
        return out
    for p in parts:
        if p[:, 0].min() < -150 or p[:, 0].max() > 179.999:
            p = shapes.clip_lon(p, -150.0, 179.999)
            if p is None:
                continue
        x, y = grid.to_px(p[:, 0], p[:, 1])
        out.append(np.column_stack([x, y]))
    return out


def lines_px(grid, p):
    """A lon/lat polyline in pixels (with its copy across the seam on a wrapping map)."""
    if getattr(grid, "wraps", False):
        return wrapped(grid, p)
    x, y = grid.to_px(p[:, 0], p[:, 1])
    return [np.column_stack([x, y])]


def fill(grid, shape_list):
    rings = []
    for parts in shape_list:
        if parts and in_window(parts):
            rings.extend(rings_px(grid, parts))
    return shapes.fill_rings(rings, grid.width, grid.height)


def fill_box(grid, parts):
    """Mask of one shape over its bounding box: (y0, x0, mask) or None."""
    if not parts or not in_window(parts):
        return None
    return shapes.fill_rings_box(rings_px(grid, parts), grid.width, grid.height)


def paint(target, value, box, only=None):
    """Writes value into target where the boxed mask is set (and only[...] is true, if given). Returns pixels painted."""
    y0, x0, m = box
    sl = (slice(y0, y0 + m.shape[0]), slice(x0, x0 + m.shape[1]))
    if only is not None:
        m = m & only[sl]
    target[sl][m] = value
    return int(m.sum())


def lonlat_rows(grid, y0, y1):
    ys, xs = np.mgrid[y0:y1, 0:grid.width]
    return grid.to_lonlat(xs + 0.5, ys + 0.5)


def main(world_dir, cache):
    global WINDOW
    world = load_jsonc(os.path.join(world_dir, "world.json"))
    eg = world["earthgen"]
    gp = eg["grid"]
    grid = proj.grid_from_settings(gp)
    WINDOW = getattr(grid, "window", None)
    W, H = grid.width, grid.height
    ne = os.path.join(cache, "naturalearth")
    out = os.path.join(cache, eg.get("base", "base"))
    # map inputs (overrides, straits): the world's source folders, in order
    map_dirs = [os.path.normpath(os.path.join(world_dir, d)) for d in eg.get("map_inputs", ["src/map"])]
    os.makedirs(out, exist_ok=True)
    log(f"grid {W}x{H} at {grid.km_per_px} km/px")

    def ne_read(name):
        return shapes.read(os.path.join(ne, name, name))

    # ------------------------------------------------------------------ land and water
    land_shapes, _ = ne_read("ne_10m_land")
    land = fill(grid, land_shapes)
    isl, _ = ne_read("ne_10m_minor_islands")
    land |= fill(grid, isl)
    log(f"land {land.mean():.3f}")
    lakes_s, lakes_r = ne_read("ne_10m_lakes")
    modern_skip = {"South Aral Sea", "North Aral Sea", "Lake Chad"}
    keep = [s for s, r in zip(lakes_s, lakes_r) if r["featurecla"] != "Reservoir" and r["name"] not in modern_skip]
    lake = fill(grid, keep)
    hist_s, hist_r = ne_read("ne_10m_lakes_historic")
    # Natural Earth's historic outlines drawn as lakes (world.json earthgen "historic_lakes"): the Aral Sea and Lake
    # Chad before their modern shrinking; the globe adds Lake Texcoco, the lake of the Mexico basin drained after 1600.
    historic = set(eg.get("historic_lakes", ["Aral Sea", "Lake Chad"]))
    lake |= fill(grid, [s for s, r in zip(hist_s, hist_r) if r["name"] in historic])
    eu_s, eu_r = ne_read("ne_10m_lakes_europe")
    lake |= fill(grid, [s for s, r in zip(eu_s, eu_r) if r.get("featurecla", "") != "Reservoir"])
    land &= ~lake
    # lake names (for the lake provinces), largest first so small lakes drawn over large ones keep their own name
    lake_names, lakes_id, items = [], np.zeros((H, W), np.uint16), []
    for s_list, recs in ((keep, [r for r in lakes_r if r["featurecla"] != "Reservoir" and r["name"] not in modern_skip]),
                         ([s for s, r in zip(hist_s, hist_r) if r["name"] in historic],
                          [r for r in hist_r if r["name"] in historic])):
        for parts, r in zip(s_list, recs):
            if not r.get("name"):
                continue
            box = fill_box(grid, parts)
            if box is not None and box[2].any():
                items.append((int(box[2].sum()), r["name"], box))
    for a, name, box in sorted(items, key=lambda t: -t[0]):
        lake_names.append({"name": pretty(name), "area_px": a})
        paint(lakes_id, len(lake_names), box)
    ov = {"water": [], "land": []}
    straits = []
    for d in map_dirs:
        if os.path.exists(os.path.join(d, "overrides.json")):
            o = load_jsonc(os.path.join(d, "overrides.json"))
            ov["water"] += o.get("water", []); ov["land"] += o.get("land", [])
        if os.path.exists(os.path.join(d, "straits.json")):
            straits += load_jsonc(os.path.join(d, "straits.json"))
    for w in ov.get("water", []):
        land &= ~fill(grid, [[np.array(w["ring"], float)]])
    for w in ov.get("land", []):
        land |= fill(grid, [[np.array(w["ring"], float)]])
    chan = np.zeros((H, W), np.uint8)
    for s in straits:
        if "channel" in s:
            c = np.array(s["channel"], float)
            shapes.draw_lines(lines_px(grid, c), W, H, out=chan)
    # widen the channels to three pixels
    ch = chan > 0
    wide = ch.copy()
    wide[1:, :] |= ch[:-1, :]; wide[:-1, :] |= ch[1:, :]; wide[:, 1:] |= ch[:, :-1]; wide[:, :-1] |= ch[:, 1:]
    land &= ~wide
    log(f"land after lakes and overrides {land.mean():.3f}")

    # ------------------------------------------------------------------ elevation, land cover
    et_dir = os.path.join(cache, eg.get("etopo", {}).get("dir", "etopo2022_60s"))
    et = np.load(os.path.join(et_dir, "z.npy"), mmap_mode="r")
    em = json.load(open(os.path.join(et_dir, "z.json")))
    nc = Image.open(os.path.join(ne, "NE1_HR_LC", "NE1_HR_LC.tif"))
    lc = np.asarray(nc)
    elev = np.zeros((H, W), np.int16)
    biome = np.zeros((H, W), np.uint8)
    lat_all = np.zeros((H, W), np.float32)
    band = 256
    for y0 in range(0, H, band):
        y1 = min(H, y0 + band)
        lon, lat = lonlat_rows(grid, y0, y1)
        lat_all[y0:y1] = lat
        fr = (lat + 90.0) * 60.0 - 0.5 - em["row0"]
        fc = (lon + 180.0) * 60.0 - 0.5 - em["col0"]
        r0 = np.clip(np.floor(fr).astype(np.int64), 0, et.shape[0] - 2)
        c0 = np.clip(np.floor(fc).astype(np.int64), 0, et.shape[1] - 2)
        tr = np.clip(fr - r0, 0, 1); tc = np.clip(fc - c0, 0, 1)
        z = (et[r0, c0] * (1 - tr) * (1 - tc) + et[r0 + 1, c0] * tr * (1 - tc)
             + et[r0, c0 + 1] * (1 - tr) * tc + et[r0 + 1, c0 + 1] * tr * tc)
        elev[y0:y1] = np.clip(np.round(z), -11000, 9000).astype(np.int16)
        rr = np.clip(np.round((90.0 - lat) * 60.0 - 0.5).astype(np.int64), 0, lc.shape[0] - 1)
        cc = np.clip(np.round((lon + 180.0) * 60.0 - 0.5).astype(np.int64), 0, lc.shape[1] - 1)
        rgb = lc[rr, cc].astype(np.int32)
        biome[y0:y1] = classify(rgb[..., 0], rgb[..., 1], rgb[..., 2], lat)
    biome[~land] = 0
    # coastal land pixels the land-cover raster calls water: borrow the nearest land class
    fix = land & (biome == 0)
    for _ in range(6):
        if not fix.any():
            break
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            src = np.roll(np.roll(biome, dy, 0), dx, 1)
            take = fix & (src > 0)
            biome[take] = src[take]
            fix &= biome == 0
    biome[fix] = BIOMES.index("open")
    # land at or below sea level in ETOPO stays land (Caspian depression, polders); water is never above it
    log("elevation and land cover sampled")

    # ------------------------------------------------------------------ rivers
    river = np.zeros((H, W), np.uint8)
    rl_s, rl_r = ne_read("ne_10m_rivers_lake_centerlines")
    eu_s, eu_r = ne_read("ne_10m_rivers_europe")
    lines, vals = [], []
    for s_list, recs, europe in ((rl_s, rl_r, False), (eu_s, eu_r, True)):
        for parts, r in zip(s_list, recs):
            cla = r.get("featurecla", "")
            if not parts or "Canal" in cla or not in_window(parts):
                continue
            sr = r.get("scalerank") or 10
            v = 3 if sr <= 3 else 2 if sr <= 6 else 1
            if europe:
                v = min(v, 2)
            for p in parts:
                for ln in lines_px(grid, p):
                    lines.append(ln); vals.append(v)
    shapes.draw_lines(lines, W, H, values=vals, out=river)
    river[~land] = 0
    log(f"rivers: {(river > 0).sum()} px")

    # ------------------------------------------------------------------ names: regions and seas
    rg_s, rg_r = ne_read("ne_10m_geography_regions_polys")
    regions, georeg = [], np.zeros((H, W), np.uint16)
    items = []
    for parts, r in zip(rg_s, rg_r):
        if r["FEATURECLA"] not in REGION_CLASSES:
            continue
        box = fill_box(grid, parts)
        if box is None or not box[2].any():
            continue
        items.append((int(box[2].sum()), r, box))
    for a, r, box in sorted(items, key=lambda t: -t[0]):  # small regions drawn last, over large ones
        regions.append({"name": pretty(r["NAME"]), "class": r["FEATURECLA"], "area_px": a})
        paint(georeg, len(regions), box)
    log(f"{len(regions)} geographic regions")
    mr_s, mr_r = ne_read("ne_10m_geography_marine_polys")
    seas, marine, items = [], np.zeros((H, W), np.uint16), []
    for parts, r in zip(mr_s, mr_r):
        if not r["name"]:
            continue
        box = fill_box(grid, parts)
        if box is None:
            continue
        y0, x0, m = box
        m = m & ~land[y0:y0 + m.shape[0], x0:x0 + m.shape[1]]
        if m.any():
            items.append((int(m.sum()), r, (y0, x0, m)))
    for a, r, box in sorted(items, key=lambda t: -t[0]):
        seas.append({"name": pretty(r["name"]), "class": r["featurecla"], "area_px": a})
        paint(marine, len(seas), box)
    log(f"{len(seas)} sea names")

    # ------------------------------------------------------------------ populated places
    pp_s, pp_r = ne_read("ne_10m_populated_places")
    places = []
    for parts, r in zip(pp_s, pp_r):
        lon, lat = float(parts[0][0, 0]), float(parts[0][0, 1])
        x, y = grid.to_px(lon, lat)
        x, y = float(x), float(y)
        if not (0 <= x < W and 0 <= y < H):
            continue
        places.append({"name": r["NAME"], "lat": round(lat, 4), "lon": round(lon, 4), "x": round(x, 1), "y": round(y, 1),
                       "pop": int(r["POP_MAX"] or 0), "rank": int(r["SCALERANK"] or 10), "country": r["ADM0NAME"],
                       "class": r["FEATURECLA"]})
    log(f"{len(places)} populated places")

    # ------------------------------------------------------------------ write
    land.astype(np.uint8).tofile(os.path.join(out, "land.u8"))
    elev.astype("<i2").tofile(os.path.join(out, "elev.i16"))
    river.tofile(os.path.join(out, "river.u8"))
    biome.tofile(os.path.join(out, "biome.u8"))
    georeg.astype("<u2").tofile(os.path.join(out, "georeg.u16"))
    marine.astype("<u2").tofile(os.path.join(out, "marine.u16"))
    lakes_id.astype("<u2").tofile(os.path.join(out, "lakes.u16"))
    json.dump(places, open(os.path.join(out, "places.json"), "w", encoding="utf-8"), ensure_ascii=False)
    meta = {"grid": grid.to_json(), "biomes": BIOMES, "regions": regions, "seas": seas, "lakes": lake_names,
            "layers": {"land": "u8", "elev": "i16", "river": "u8", "biome": "u8", "georeg": "u16", "marine": "u16", "lakes": "u16"}}
    json.dump(meta, open(os.path.join(out, "meta.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    previews(out, land, elev, biome, river)
    log("done")


def pretty(name):
    name = name.strip()
    if name.isupper():
        name = " ".join(w if w in ("OF", "AND", "THE", "DE") else w.capitalize() for w in name.split())
        name = name.replace(" OF ", " of ").replace(" AND ", " and ").replace(" THE ", " the ")
    return name


def classify(r, g, b, lat):
    """Natural Earth I land-cover colours to coarse classes (indices into BIOMES)."""
    out = np.full(r.shape, BIOMES.index("open"), np.uint8)
    light = (r + g + b) / 3.0
    gr = g - r
    rb = r - b
    rg = r - g
    grass = (rb > 25) & (light < 217) & (gr > -4)
    out[grass] = BIOMES.index("grassland")
    shrub = (rg >= 9) & (b >= 194) & (r < 243)
    out[shrub] = BIOMES.index("shrub")
    desert = (r >= 243) & (b >= 204) & (rb >= 12)
    out[desert] = BIOMES.index("desert")
    out[(rg >= 9) & (b >= 205)] = BIOMES.index("desert")
    forest = (gr >= 5) & (light < 222)
    out[forest] = BIOMES.index("forest")
    boreal = forest & ((light < 186) | (lat > 58))
    out[boreal] = BIOMES.index("boreal_forest")
    tundra = (rb < 20) & (b >= 200) & (b <= 235) & (r < 240) & ~forest
    out[tundra] = BIOMES.index("tundra")
    ice = (b >= r + 3) & (b >= 236)
    out[ice] = BIOMES.index("ice")
    out[(r > 240) & (g > 245) & (b > 248)] = BIOMES.index("ice")
    return out


def previews(out, land, elev, biome, river):
    s = 4
    pal = np.array([[70, 100, 140], [250, 250, 255], [180, 185, 175], [60, 110, 70], [100, 150, 80], [225, 225, 150],
                    [200, 200, 110], [210, 170, 120], [245, 230, 190]], np.uint8)
    img = pal[biome[::s, ::s]]
    rv = river[::s, ::s] > 0
    img[rv] = [30, 60, 200]
    Image.fromarray(img).save(os.path.join(out, "preview_biome.png"))
    e = elev[::s, ::s].astype(np.float32)
    h = np.where(land[::s, ::s], 80 + np.sqrt(np.clip(e, 0, None)) * 2.5, 40 + np.clip(e, -6000, 0) / 6000 * 30)
    Image.fromarray(np.clip(h, 0, 255).astype(np.uint8)).save(os.path.join(out, "preview_elev.png"))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
