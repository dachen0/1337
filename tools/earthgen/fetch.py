"""Download the public-domain geodata earthgen needs into a cache folder (never into the repository).

Natural Earth (public domain): land, minor islands, lakes (with the historic lake outlines, for the Aral Sea and
Lake Chad before modern shrinking), rivers, geographic region and marine names, populated places, and the
Natural Earth I land-cover raster. ETOPO 2022 (NOAA NCEI, public domain): 60 arc-second surface elevation,
fetched for the frame's lon/lat box through NCEI's THREDDS OPeNDAP service in bands of rows and stored as one
float32 array (etopo2022_60s/z.npy, with its first row and column in z.json).
"""
import json
import os
import sys
import time
import urllib.request
import zipfile

NE = "https://naciscdn.org/naturalearth"
NE_FILES = [
    "10m/physical/ne_10m_land.zip",
    "10m/physical/ne_10m_minor_islands.zip",
    "10m/physical/ne_10m_lakes.zip",
    "10m/physical/ne_10m_lakes_historic.zip",
    "10m/physical/ne_10m_lakes_europe.zip",
    "10m/physical/ne_10m_rivers_lake_centerlines.zip",
    "10m/physical/ne_10m_rivers_europe.zip",
    "10m/physical/ne_10m_geography_regions_polys.zip",
    "10m/physical/ne_10m_geography_marine_polys.zip",
    "10m/cultural/ne_10m_populated_places.zip",
    # Only for the area statistics in stats.py (modern countries are never used to draw the map).
    "50m/cultural/ne_50m_admin_0_countries.zip",
    "10m/raster/NE1_HR_LC.zip",
]
ETOPO_DAP = ("https://www.ngdc.noaa.gov/thredds/dodsC/global/ETOPO2022/60s/60s_surface_elev_netcdf/"
             "ETOPO_2022_v1_60s_N90W180_surface.nc.dods?z.z%5B{r0}:1:{r1}%5D%5B{c0}:1:{c1}%5D")
# lon/lat box covering the map frame (see proj.Grid.lonlat_bounds); the grid is 1/60 degree, cell-centred,
# rows from 90S northwards and columns from 180W eastwards
ETOPO_BOX = (-60.0, 110.0, -2.0, 74.0)
BAND = 300


def default_cache():
    """The project's durable working area ($OUT/tmp/geodata, else out/tmp/geodata in the main checkout): never /tmp,
    which is memory-backed and cleared on reboot."""
    out = os.environ.get("OUT")
    if not out:
        here = os.path.dirname(os.path.abspath(__file__))
        root = os.path.dirname(os.path.dirname(here))
        # a worktree lives at <main>/out/wt/<name>: use the main checkout's out/
        parts = root.split(os.sep)
        if len(parts) > 3 and parts[-3] == "out" and parts[-2] == "wt":
            root = os.sep.join(parts[:-3])
        out = os.path.join(root, "out")
    return os.path.join(out, "tmp", "geodata")


def get(url, path, tries=4):
    if os.path.exists(path) and os.path.getsize(path) > 0:
        return path
    tmp = path + ".part"
    for k in range(tries):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": "earthgen/1.0 (map tool)"})
            with urllib.request.urlopen(req, timeout=600) as r, open(tmp, "wb") as f:
                while True:
                    b = r.read(1 << 20)
                    if not b:
                        break
                    f.write(b)
            os.replace(tmp, path)
            print(f"  got {os.path.basename(path)} ({os.path.getsize(path) >> 10} KiB)", flush=True)
            return path
        except Exception as e:  # noqa: BLE001 - retry any network error
            print(f"  retry {url}: {e}", flush=True)
            time.sleep(3 * (k + 1))
    raise RuntimeError(f"could not download {url}")


def fetch(cache, world_dir=None):
    """Downloads into the cache. A world whose earthgen section names an "etopo" block ({"dir", "box": [west, east,
    south, north]}) gets its own elevation folder for that box; otherwise the stage-1 box and folder."""
    ne_dir = os.path.join(cache, "naturalearth")
    os.makedirs(ne_dir, exist_ok=True)
    for f in NE_FILES:
        z = get(f"{NE}/{f}", os.path.join(ne_dir, os.path.basename(f)))
        out = os.path.join(ne_dir, os.path.basename(f)[:-4])
        if not os.path.isdir(out):
            with zipfile.ZipFile(z) as zf:
                for m in zf.namelist():
                    # flat extraction, no paths from the archive
                    name = os.path.basename(m)
                    if not name:
                        continue
                    os.makedirs(out, exist_ok=True)
                    with zf.open(m) as src, open(os.path.join(out, name), "wb") as dst:
                        dst.write(src.read())
    et = etopo_settings(world_dir)
    if et.get("source") == "gtif":
        fetch_etopo_gtif(cache, os.path.join(cache, et["dir"]), tuple(et["box"]))
    else:
        fetch_etopo(os.path.join(cache, et["dir"]), tuple(et["box"]))


def etopo_settings(world_dir):
    """The elevation folder and lon/lat box a world uses (world.json earthgen.etopo), default the stage-1 ones."""
    et = {"dir": "etopo2022_60s", "box": list(ETOPO_BOX)}
    if world_dir:
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        from prepare import load_jsonc
        et.update(load_jsonc(os.path.join(world_dir, "world.json")).get("earthgen", {}).get("etopo", {}))
    return et


def fetch_etopo(et_dir, box=ETOPO_BOX):
    import numpy as np
    from concurrent.futures import ThreadPoolExecutor
    os.makedirs(et_dir, exist_ok=True)
    out = os.path.join(et_dir, "z.npy")
    if os.path.exists(out):
        return
    w, e, s, n = box
    r0, r1 = int((s + 90) * 60), int((n + 90) * 60) - 1
    c0, c1 = int((w + 180) * 60), int((e + 180) * 60) - 1
    starts = list(range(r0, r1 + 1, BAND))

    def band_path(a):
        return os.path.join(et_dir, f"band_{a}_{min(a + BAND - 1, r1)}.dods")
    with ThreadPoolExecutor(3) as ex:  # a few bands at a time; each is retried on its own
        list(ex.map(lambda a: get(ETOPO_DAP.format(r0=a, r1=min(a + BAND - 1, r1), c0=c0, c1=c1), band_path(a)), starts))
    bands = []
    for a in starts:
        b = min(a + BAND - 1, r1)
        path = band_path(a)
        raw = open(path, "rb").read()
        k = raw.index(b"\nData:\n") + len(b"\nData:\n")
        count = int.from_bytes(raw[k:k + 4], "big")
        vals = np.frombuffer(raw, ">f4", count, k + 8).astype(np.float32)
        bands.append(vals.reshape(b - a + 1, c1 - c0 + 1))
    np.save(out, np.vstack(bands))
    with open(os.path.join(et_dir, "z.json"), "w") as f:
        json.dump({"row0": r0, "col0": c0, "cells_per_degree": 60, "note": "row r: lat = -90 + (r + 0.5) / 60; "
                   "col c: lon = -180 + (c + 0.5) / 60"}, f)
    for a in range(r0, r1 + 1, BAND):
        os.remove(os.path.join(et_dir, f"band_{a}_{min(a + BAND - 1, r1)}.dods"))


ETOPO_GTIF = ("https://www.ngdc.noaa.gov/mgg/global/relief/ETOPO2022/data/60s/60s_surface_elev_gtif/"
              "ETOPO_2022_v1_60s_N90W180_surface.tif")


def fetch_etopo_gtif(cache, et_dir, box):
    """The same ETOPO 2022 60" surface, from NCEI's global GeoTIFF (one 466 MB file over plain HTTPS, for when a
    world needs the whole globe or the OPeNDAP service is down), cut to the box and stored like fetch_etopo's
    (south-up rows, z.npy and z.json)."""
    import numpy as np
    out = os.path.join(et_dir, "z.npy")
    if os.path.exists(out):
        return
    os.makedirs(et_dir, exist_ok=True)
    tif_dir = os.path.join(cache, "etopo2022_60s_tif")
    os.makedirs(tif_dir, exist_ok=True)
    tif = get(ETOPO_GTIF, os.path.join(tif_dir, os.path.basename(ETOPO_GTIF)))
    w, e, s, n = box
    r0, r1 = int((s + 90) * 60), int((n + 90) * 60) - 1      # south-up rows, as fetch_etopo
    c0, c1 = int((w + 180) * 60), int((e + 180) * 60) - 1
    z = read_tiff_window(tif, 10800 - 1 - r1, 10800 - 1 - r0, c0, c1)[::-1]   # the file is north-up
    np.save(out, np.ascontiguousarray(z, dtype=np.float32))
    with open(os.path.join(et_dir, "z.json"), "w") as f:
        json.dump({"row0": r0, "col0": c0, "cells_per_degree": 60, "note": "row r: lat = -90 + (r + 0.5) / 60; "
                   "col c: lon = -180 + (c + 0.5) / 60"}, f)


def read_tiff_window(path, y0, y1, x0, x1):
    """Rows y0..y1 and columns x0..x1 (inclusive) of a tiled, deflate-compressed, float32 GeoTIFF with the
    floating-point predictor (TIFF tag 317 = 3), which is how NCEI writes ETOPO 2022. Plain zlib and numpy."""
    import struct
    import zlib
    import numpy as np
    with open(path, "rb") as f:
        data = f.read()
    bo = "<" if data[:2] == b"II" else ">"
    (ifd,) = struct.unpack(bo + "I", data[4:8])
    (count,) = struct.unpack(bo + "H", data[ifd:ifd + 2])
    tags = {}
    sizes = {1: 1, 2: 1, 3: 2, 4: 4, 5: 8, 11: 4, 12: 8, 16: 8}
    codes = {1: "B", 2: "c", 3: "H", 4: "I", 5: "II", 11: "f", 12: "d", 16: "Q"}
    for k in range(count):
        tag, typ, n, val = struct.unpack(bo + "HHI4s", data[ifd + 2 + 12 * k: ifd + 14 + 12 * k])
        size = sizes[typ] * n
        raw = val if size <= 4 else data[struct.unpack(bo + "I", val)[0]:][:size]
        if typ in (1, 3, 4, 16):
            tags[tag] = struct.unpack(bo + codes[typ] * n, raw[:size])
    width, height = tags[256][0], tags[257][0]
    tw, th = tags[322][0], tags[323][0]
    offsets, counts = tags[324], tags[325]
    if tags[259][0] not in (8, 32946) or tags[339][0] != 3 or tags[258][0] != 32:
        raise ValueError(f"{path}: expected deflate-compressed float32 tiles")
    pred = tags.get(317, (1,))[0]
    across = (width + tw - 1) // tw
    out = np.empty((y1 - y0 + 1, x1 - x0 + 1), np.float32)
    for ty in range(y0 // th, y1 // th + 1):
        for tx in range(x0 // tw, x1 // tw + 1):
            k = ty * across + tx
            buf = np.frombuffer(zlib.decompress(data[offsets[k]:offsets[k] + counts[k]]), np.uint8)
            if pred == 3:
                b = buf.reshape(th, 4 * tw).astype(np.uint32).cumsum(axis=1).astype(np.uint8)  # undo byte differencing
                t = b.reshape(th, 4, tw).transpose(0, 2, 1).copy().view(">f4").reshape(th, tw)  # byte planes, MSB first
            else:
                t = buf.view(bo + "f4").reshape(th, tw)
            ya, yb = max(y0, ty * th), min(y1, ty * th + th - 1)
            xa, xb = max(x0, tx * tw), min(x1, tx * tw + tw - 1)
            out[ya - y0:yb - y0 + 1, xa - x0:xb - x0 + 1] = t[ya - ty * th:yb - ty * th + 1, xa - tx * tw:xb - tx * tw + 1]
    return out

if __name__ == "__main__":
    fetch(sys.argv[1] if len(sys.argv) > 1 else default_cache(), sys.argv[2] if len(sys.argv) > 2 else None)
