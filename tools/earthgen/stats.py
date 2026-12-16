"""Province counts and median areas by present-day area, for checking the earth map's density of provinces.

    python3 -I tools/earthgen/stats.py worlds/earth <geodata cache>

Uses Natural Earth's modern country outlines only to group province centres for the table; the map never uses them.
Areas cover passable land provinces (wastelands are counted apart).
"""
import json
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import shapes  # noqa: E402

AREAS = {
    "British Isles": ["GBR", "IRL", "IMN"],
    "France": ["FRA"],
    "Germany": ["DEU"],
    "Italy": ["ITA", "SMR", "VAT"],
    "Iberia": ["ESP", "PRT", "AND", "GIB"],
    "The Balkans": ["ALB", "BIH", "BGR", "HRV", "GRC", "MKD", "MNE", "SRB", "KOS", "SVN", "TUR-thrace"],
    "Anatolia": ["TUR"],
    "Egypt": ["EGY"],
    "Persia": ["IRN"],
    "The steppe": ["KAZ", "RUS-steppe", "UKR-steppe"],
}


def inside(lon, lat, parts):
    hit = False
    for ring in parts:
        x, y = ring[:, 0], ring[:, 1]
        x2, y2 = np.roll(x, -1), np.roll(y, -1)
        cross = ((y > lat) != (y2 > lat)) & (lon < (x2 - x) * (lat - y) / np.where(y2 == y, 1e-12, y2 - y) + x)
        hit ^= bool(np.count_nonzero(cross) & 1)
    return hit


def main(world, cache):
    infos = json.loads("\n".join(l for l in open(os.path.join(world, "map", "earth_provinces.json"), encoding="utf-8") if not l.startswith("//")))
    shp, dbf = shapes.read(os.path.join(cache, "naturalearth", "ne_50m_admin_0_countries", "ne_50m_admin_0_countries"))
    countries = []
    for s, rec in zip(shp, dbf):
        code = rec.get("ADM0_A3") or rec.get("ISO_A3")
        if not s:
            continue
        allpts = np.concatenate(s)
        countries.append((code, s, allpts[:, 0].min(), allpts[:, 0].max(), allpts[:, 1].min(), allpts[:, 1].max()))

    def country(lon, lat):
        for code, parts, x0, x1, y0, y1 in countries:
            if x0 <= lon <= x1 and y0 <= lat <= y1 and inside(lon, lat, parts):
                return code
        return None

    groups = {k: [] for k in AREAS}
    waste = {k: 0 for k in AREAS}
    for p in infos:
        if p["sea"]:
            continue
        c = country(p["lon"], p["lat"])
        if c is None:
            continue
        lon, lat = p["lon"], p["lat"]
        keys = {c}
        if c == "TUR" and (lon < 26.8 and lat > 40.0 or lon < 29.05 and lat > 40.6):
            keys = {"TUR-thrace"}
        if c in ("RUS", "UKR") and lat < 51.5 and lon > 33:
            keys.add(c + "-steppe")
        for area, codes in AREAS.items():
            if keys & set(codes):
                if p["waste"]:
                    waste[area] += 1
                else:
                    groups[area].append(p["area"])
    land = [p for p in infos if not p["sea"]]
    passable = [p["area"] for p in land if not p["waste"]]
    print(f"{len(land)} land provinces ({len(passable)} passable, {len(land) - len(passable)} wasteland), "
          f"{len(infos) - len(land)} water; median passable area {np.median(passable):.0f} km2")
    print(f"{'area':16} {'provinces':>9} {'median km2':>10} {'wastes':>6}")
    for area, a in groups.items():
        print(f"{area:16} {len(a):9d} {np.median(a) if a else 0:10.0f} {waste[area]:6d}")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
