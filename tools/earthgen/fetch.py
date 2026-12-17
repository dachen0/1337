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


if __name__ == "__main__":
    fetch(sys.argv[1] if len(sys.argv) > 1 else "/tmp/earthgen-geodata", sys.argv[2] if len(sys.argv) > 2 else None)
