"""Equidistant conic projection on a sphere, and the map image grid built on it.

Distances along meridians are true everywhere; along parallels the scale is exact on the two standard
parallels and within about 5% between 25 and 65 degrees north (see SOURCES.md for the table). The image is the
bounding box of the projected extent; pixel (0, 0) is the north-west corner, x grows east and y grows south.
"""
import json
import math

import numpy as np

R_KM = 6371.0


class Grid:
    """The map image: an equidistant conic projection cut to a frame. The frame is given in projected km
    across (half_width_km either side of the central meridian) and by the latitudes of its top and bottom edges
    on the central meridian. A conic projection of a 100-degree-wide lon/lat box is a fan, so the frame is cut
    tighter than the box's bounding rectangle: the far corners of the extent (open Atlantic and Cape Verde, the
    Deccan coast, the Kara Sea) fall outside, and land in the frame but outside the extent (Newfoundland,
    Siberia east of 75E) becomes wasteland."""

    def __init__(self, lon0=25.0, lat1=28.0, lat2=62.0, km_per_px=1.6, half_width_km=4880.0, lat_top=72.4,
                 lat_bottom=9.6, extent=(-25.0, 75.0, 10.0, 72.0), x_min=None, y_max=None, width=None, height=None):
        self.lon0, self.lat1, self.lat2, self.km_per_px = lon0, lat1, lat2, km_per_px
        self.half_width_km, self.lat_top, self.lat_bottom = half_width_km, lat_top, lat_bottom
        self.extent = tuple(extent)  # west, east, south, north
        f1, f2 = math.radians(lat1), math.radians(lat2)
        self.n = (math.cos(f1) - math.cos(f2)) / (f2 - f1)
        self.G = math.cos(f1) / self.n + f1
        if x_min is None:
            _, y_top = self.forward_xy(lon0, lat_top)
            _, y_bottom = self.forward_xy(lon0, lat_bottom)
            x_min, y_max = -half_width_km, float(y_top)
            width = int(round(2 * half_width_km / km_per_px))
            height = int(round((float(y_top) - float(y_bottom)) / km_per_px))
        self.x_min, self.y_max, self.width, self.height = x_min, y_max, width, height

    # projected kilometres, Y north-up, origin at the cone's apex
    def forward_xy(self, lon, lat):
        lon = np.asarray(lon, dtype=np.float64)
        lat = np.asarray(lat, dtype=np.float64)
        d = (lon - self.lon0 + 180.0) % 360.0 - 180.0
        rho = R_KM * (self.G - np.radians(lat))
        th = self.n * np.radians(d)
        return rho * np.sin(th), -rho * np.cos(th)

    def inverse_xy(self, X, Y):
        X = np.asarray(X, dtype=np.float64)
        Y = np.asarray(Y, dtype=np.float64)
        rho = np.hypot(X, Y)
        th = np.arctan2(X, -Y)
        lat = np.degrees(self.G - rho / R_KM)
        lon = self.lon0 + np.degrees(th / self.n)
        return lon, lat

    # image pixels (continuous; pixel centres at integer + 0.5)
    def to_px(self, lon, lat):
        X, Y = self.forward_xy(lon, lat)
        return (X - self.x_min) / self.km_per_px, (self.y_max - Y) / self.km_per_px

    def to_lonlat(self, px, py):
        X = self.x_min + np.asarray(px, dtype=np.float64) * self.km_per_px
        Y = self.y_max - np.asarray(py, dtype=np.float64) * self.km_per_px
        return self.inverse_xy(X, Y)

    def parallel_scale(self, lat):
        """Scale along the parallel (1 = true) at a latitude."""
        f = np.radians(lat)
        return self.n * (self.G - f) / np.cos(f)

    def to_json(self):
        return {
            "projection": "equidistant_conic", "radius_km": R_KM, "lon0": self.lon0, "lat1": self.lat1, "lat2": self.lat2,
            "km_per_pixel": self.km_per_px, "x_min_km": round(self.x_min, 6), "y_max_km": round(self.y_max, 6),
            "width": self.width, "height": self.height, "half_width_km": self.half_width_km,
            "lat_top": self.lat_top, "lat_bottom": self.lat_bottom,
            "extent": {"west": self.extent[0], "east": self.extent[1], "south": self.extent[2], "north": self.extent[3]},
        }

    @staticmethod
    def from_json(d):
        e = d["extent"]
        return Grid(d["lon0"], d["lat1"], d["lat2"], d["km_per_pixel"], d["half_width_km"], d["lat_top"], d["lat_bottom"],
                    (e["west"], e["east"], e["south"], e["north"]),
                    x_min=d["x_min_km"], y_max=d["y_max_km"], width=d["width"], height=d["height"])

    def inside_extent(self, lon, lat):
        w, e, s, n = self.extent
        return (lon >= w) & (lon <= e) & (lat >= s) & (lat <= n)

    def lonlat_bounds(self, step=16):
        """Lon/lat bounding box of the whole image (for fetching rasters)."""
        xs = np.concatenate([np.arange(0, self.width + 1, step), np.full(self.height // step + 1, self.width),
                             np.arange(0, self.width + 1, step), np.zeros(self.height // step + 1)])
        ys = np.concatenate([np.zeros(self.width // step + 1), np.arange(0, self.height + 1, step),
                             np.full(self.width // step + 1, self.height), np.arange(0, self.height + 1, step)])
        lon, lat = self.to_lonlat(xs, ys)
        return float(lon.min()), float(lon.max()), float(lat.min()), float(lat.max())


class MillerGrid:
    """The whole globe on Miller's cylindrical projection (O. M. Miller, "Notes on cylindrical world map
    projections", Geographical Review 32, 1942): x = R (lon - lon0), y = 1.25 R ln tan(pi/4 + 0.4 lat). Meridians
    are vertical and parallels horizontal, so the map wraps east to west: column 0 follows column width - 1, the
    seam being the meridian lon0 - 180. Scale is true along the equator; east-west it is 1 / cos(lat), north-south
    1 / cos(0.8 lat) (see worlds/globe/README.md for the table and the comparison with other projections).
    Longitudes come back in [-180, 180)."""

    wraps = True

    def __init__(self, lon0, width, lat_top, lat_bottom, extent=(-180.0, 180.0, -90.0, 90.0), height=None,
                 x_min=None, y_max=None, km_per_px=None):
        """width: pixels round the equator (the scale follows: 2 pi R / width km a pixel on the equator)."""
        self.lon0, self.lat_top, self.lat_bottom = lon0, lat_top, lat_bottom
        self.km_per_px = km_per_px if km_per_px is not None else 2 * math.pi * R_KM / width
        self.extent = tuple(extent)
        if x_min is None:
            x_min = -math.pi * R_KM
            y_max = float(self.forward_xy(lon0, lat_top)[1])
            height = int(round((y_max - float(self.forward_xy(lon0, lat_bottom)[1])) / self.km_per_px))
        self.width, self.height, self.x_min, self.y_max = width, height, x_min, y_max
        # shapes and lines outside this lon/lat window are skipped before projecting
        self.window = (-180.0, 180.0, lat_bottom - 0.5, 90.0)

    @property
    def seam(self):
        return self.lon0 % 360.0 - 180.0

    def forward_xy(self, lon, lat):
        lon = np.asarray(lon, dtype=np.float64)
        lat = np.asarray(lat, dtype=np.float64)
        d = (lon - self.lon0 + 180.0) % 360.0 - 180.0
        return R_KM * np.radians(d), 1.25 * R_KM * np.log(np.tan(np.pi / 4 + 0.4 * np.radians(lat)))

    def to_px(self, lon, lat):
        X, Y = self.forward_xy(lon, lat)
        return (X - self.x_min) / self.km_per_px, (self.y_max - Y) / self.km_per_px

    def to_px_unwrapped(self, lon, lat):
        """Pixel x without folding into the frame: a ring or line keeps its vertices continuous across the seam
        (x may run below 0 or past the width; the caller draws it again shifted by the width)."""
        lon = np.asarray(lon, dtype=np.float64)
        d = (lon - self.lon0 + 180.0) % 360.0 - 180.0
        if d.size > 1:
            step = np.diff(d)
            d = d[0] + np.concatenate([[0.0], np.cumsum((step + 180.0) % 360.0 - 180.0)])
        X = R_KM * np.radians(d)
        Y = 1.25 * R_KM * np.log(np.tan(np.pi / 4 + 0.4 * np.radians(np.asarray(lat, dtype=np.float64))))
        return (X - self.x_min) / self.km_per_px, (self.y_max - Y) / self.km_per_px

    def to_lonlat(self, px, py):
        X = self.x_min + np.asarray(px, dtype=np.float64) * self.km_per_px
        Y = self.y_max - np.asarray(py, dtype=np.float64) * self.km_per_px
        lon = (self.lon0 + np.degrees(X / R_KM) + 180.0) % 360.0 - 180.0
        lat = np.degrees(2.5 * np.arctan(np.exp(0.8 * Y / R_KM)) - 0.625 * np.pi)
        return lon, lat

    def scales(self, lat):
        """(east-west, north-south) scale factors at a latitude (1 = true)."""
        f = np.radians(lat)
        return 1 / np.cos(f), 1 / np.cos(0.8 * f)

    def to_json(self):
        return {
            "projection": "miller_cylindrical", "radius_km": R_KM, "lon0": self.lon0, "seam_lon": self.seam,
            "wraps": True, "km_per_pixel": self.km_per_px, "x_min_km": round(self.x_min, 6), "y_max_km": round(self.y_max, 6),
            "width": self.width, "height": self.height, "lat_top": self.lat_top, "lat_bottom": self.lat_bottom,
            "extent": {"west": self.extent[0], "east": self.extent[1], "south": self.extent[2], "north": self.extent[3]},
        }

    @staticmethod
    def from_json(d):
        e = d["extent"]
        return MillerGrid(d["lon0"], d["width"], d["lat_top"], d["lat_bottom"], (e["west"], e["east"], e["south"], e["north"]),
                          height=d["height"], x_min=d["x_min_km"], y_max=d["y_max_km"], km_per_px=d["km_per_pixel"])

    def inside_extent(self, lon, lat):
        w, e, s, n = self.extent
        return (lon >= w) & (lon <= e) & (lat >= s) & (lat <= n)


def grid_from_settings(gp):
    """The grid a world's earthgen.grid section describes (stage 1's conic when no projection is named)."""
    if gp.get("projection") == "miller_cylindrical":
        return MillerGrid(gp["lon0"], gp["width"], gp["lat_top"], gp["lat_bottom"], tuple(gp.get("extent", (-180, 180, -90, 90))))
    return Grid(gp["lon0"], gp["lat1"], gp["lat2"], gp["km_per_px"], gp["half_width_km"], gp["lat_top"], gp["lat_bottom"],
                tuple(gp["extent"]))

if __name__ == "__main__":
    g = Grid()
    print(g.width, g.height, g.width * g.height / 1e6, "Mpx", [round(v, 2) for v in g.lonlat_bounds()])
    for lat in (10, 20, 30, 40, 45, 50, 55, 60, 65, 72):
        print(lat, round(float(g.parallel_scale(lat)), 3))
    for px, py in ((0, 0), (g.width, 0), (0, g.height), (g.width, g.height), (g.width / 2, 0), (g.width / 2, g.height)):
        print("corner", px, py, [round(float(v), 2) for v in g.to_lonlat(px, py)])
    pts = {"Dakar": (-17.4, 14.7), "Gambia": (-16.6, 13.5), "Niani": (-8.4, 11.4), "Iceland W": (-24.5, 65.0),
           "Iceland N": (-16.0, 66.5), "Nordkapp": (25.8, 71.2), "Delhi": (77.2, 28.6), "Kathiawar": (70.0, 21.0),
           "Thatta": (68.0, 24.7), "Aden": (45.0, 12.8), "Gondar": (37.5, 12.6), "Lahore": (74.3, 31.5),
           "Samarkand": (67.0, 39.6), "Tobolsk": (68.2, 58.2), "Kola": (33.0, 69.0), "Socotra": (54.0, 12.5),
           "Azores": (-28.0, 38.5), "Canaries": (-15.5, 28.1), "Kashgar": (76.0, 39.5), "Ob mouth": (69.0, 66.8)}
    for k, (lo, la) in pts.items():
        x, y = g.to_px(lo, la)
        print(f"{k:10s} {float(x):7.0f} {float(y):7.0f} {'in' if 0 <= x < g.width and 0 <= y < g.height else 'OUT'}")
