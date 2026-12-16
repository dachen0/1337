"""Minimal ESRI shapefile (.shp + .dbf) reader and scanline rasteriser, so earthgen needs only numpy and Pillow."""
import struct

import numpy as np


def read_dbf(path):
    with open(path, "rb") as f:
        data = f.read()
    n_rec, hdr_len, rec_len = struct.unpack("<IHH", data[4:12])
    fields = []
    pos = 32
    while data[pos] != 0x0D:
        name = data[pos:pos + 11].split(b"\0")[0].decode("ascii", "replace")
        ftype = chr(data[pos + 11])
        flen = data[pos + 16]
        fields.append((name, ftype, flen))
        pos += 32
    recs = []
    for i in range(n_rec):
        off = hdr_len + i * rec_len + 1  # skip deletion flag
        rec = {}
        for name, ftype, flen in fields:
            raw = data[off:off + flen]
            off += flen
            s = raw.decode("utf-8", "replace").replace("\0", " ").strip()
            if ftype in "NF":
                try:
                    rec[name] = float(s) if s else None
                except ValueError:
                    rec[name] = None
            else:
                rec[name] = s
        recs.append(rec)
    return recs


def read_shp(path):
    """Returns a list of shapes; each is a list of parts, each an (n, 2) array of lon, lat (points: one part, one row)."""
    with open(path, "rb") as f:
        data = f.read()
    pos = 100
    shapes = []
    while pos < len(data):
        _, clen = struct.unpack(">ii", data[pos:pos + 8])
        pos += 8
        rec = data[pos:pos + clen * 2]
        pos += clen * 2
        st = struct.unpack("<i", rec[:4])[0]
        if st == 0:
            shapes.append([])
        elif st in (1, 11, 21):
            x, y = struct.unpack("<dd", rec[4:20])
            shapes.append([np.array([[x, y]])])
        elif st in (3, 5, 13, 15, 23, 25):
            nparts, npts = struct.unpack("<ii", rec[36:44])
            parts = np.frombuffer(rec, "<i4", nparts, 44)
            pts = np.frombuffer(rec, "<f8", npts * 2, 44 + 4 * nparts).reshape(npts, 2)
            bounds = list(parts) + [npts]
            shapes.append([pts[bounds[k]:bounds[k + 1]].copy() for k in range(nparts)])
        else:
            raise ValueError(f"unsupported shape type {st} in {path}")
    return shapes


def read(path_noext):
    return read_shp(path_noext + ".shp"), read_dbf(path_noext + ".dbf")


def clip_lon(ring, lo, hi):
    """Sutherland-Hodgman clip of a closed lon/lat ring to lo <= lon <= hi (keeps rings closed and continuous)."""
    def clip(pts, inside, cross):
        out = []
        n = len(pts)
        for i in range(n):
            a, b = pts[i - 1], pts[i]
            ia, ib = inside(a), inside(b)
            if ib:
                if not ia:
                    out.append(cross(a, b))
                out.append(b)
            elif ia:
                out.append(cross(a, b))
        return out

    def cross_at(x):
        def c(a, b):
            t = (x - a[0]) / (b[0] - a[0])
            return (x, a[1] + t * (b[1] - a[1]))
        return c

    pts = [tuple(p) for p in ring]
    if pts and pts[0] == pts[-1]:
        pts = pts[:-1]
    pts = clip(pts, lambda p: p[0] >= lo, cross_at(lo))
    if pts:
        pts = clip(pts, lambda p: p[0] <= hi, cross_at(hi))
    return np.array(pts) if len(pts) >= 3 else None


def fill_rings_box(rings_px, width, height):
    """Like fill_rings, but only over the rings' bounding box: returns (y0, x0, mask) or None if nothing is inside."""
    rs = [r for r in rings_px if r is not None and len(r) >= 3]
    if not rs:
        return None
    xs = np.concatenate([r[:, 0] for r in rs]); ys = np.concatenate([r[:, 1] for r in rs])
    x0 = max(0, int(np.floor(xs.min())) - 1); x1 = min(width, int(np.ceil(xs.max())) + 1)
    y0 = max(0, int(np.floor(ys.min())) - 1); y1 = min(height, int(np.ceil(ys.max())) + 1)
    if x1 <= x0 or y1 <= y0:
        return None
    shifted = [r - np.array([x0, y0]) for r in rs]
    return y0, x0, fill_rings(shifted, x1 - x0, y1 - y0)


def fill_rings(rings_px, width, height):
    """Even-odd scanline fill of rings given in pixel coordinates (pixel centres at +0.5). Returns a bool mask."""
    xs0, ys0, xs1, ys1 = [], [], [], []
    for r in rings_px:
        if r is None or len(r) < 3:
            continue
        a = r
        b = np.roll(r, -1, axis=0)
        xs0.append(a[:, 0]); ys0.append(a[:, 1]); xs1.append(b[:, 0]); ys1.append(b[:, 1])
    if not xs0:
        return np.zeros((height, width), bool)
    x0 = np.concatenate(xs0); y0 = np.concatenate(ys0); x1 = np.concatenate(xs1); y1 = np.concatenate(ys1)
    # rows whose centre (j + 0.5) lies in [min y, max y)
    ylo = np.minimum(y0, y1); yhi = np.maximum(y0, y1)
    j0 = np.ceil(ylo - 0.5).astype(np.int64)
    j1 = np.ceil(yhi - 0.5).astype(np.int64)  # exclusive
    j0 = np.clip(j0, 0, height); j1 = np.clip(j1, 0, height)
    cnt = np.maximum(j1 - j0, 0)
    keep = cnt > 0
    x0, y0, x1, y1, j0, cnt = x0[keep], y0[keep], x1[keep], y1[keep], j0[keep], cnt[keep]
    total = int(cnt.sum())
    diff = np.zeros((height, width + 1), np.int32)
    if total == 0:
        return np.zeros((height, width), bool)
    edge = np.repeat(np.arange(len(cnt)), cnt)
    offs = np.arange(total) - np.repeat(np.cumsum(cnt) - cnt, cnt)
    rows = j0[edge] + offs
    yc = rows + 0.5
    t = (yc - y0[edge]) / (y1[edge] - y0[edge])
    xc = x0[edge] + t * (x1[edge] - x0[edge])
    col = np.clip(np.ceil(xc - 0.5).astype(np.int64), 0, width)
    np.add.at(diff, (rows, col), 1)
    return (np.cumsum(diff, axis=1)[:, :width] & 1).astype(bool)


def draw_lines(lines_px, width, height, values=None, out=None, step=0.3):
    """Draws polylines (pixel coordinates) as 4-connected pixel chains. values: one value per line (max wins)."""
    if out is None:
        out = np.zeros((height, width), np.uint8)
    for k, ln in enumerate(lines_px):
        if ln is None or len(ln) < 2:
            continue
        v = 1 if values is None else values[k]
        seg = np.diff(ln, axis=0)
        lens = np.hypot(seg[:, 0], seg[:, 1])
        n = np.maximum(1, np.ceil(lens / step).astype(int))
        idx = np.repeat(np.arange(len(seg)), n)
        t = (np.arange(n.sum()) - np.repeat(np.cumsum(n) - n, n)) / np.repeat(n, n)
        pts = ln[idx] + seg[idx] * t[:, None]
        pts = np.vstack([pts, ln[-1:]])
        px = np.floor(pts[:, 0]).astype(np.int64)
        py = np.floor(pts[:, 1]).astype(np.int64)
        # 4-connectivity: where both coordinates change, add the corner pixel
        dx = np.diff(px) != 0
        dy = np.diff(py) != 0
        both = np.nonzero(dx & dy)[0]
        px = np.concatenate([px, px[both + 1]])
        py = np.concatenate([py, py[both]])
        ok = (px >= 0) & (py >= 0) & (px < width) & (py < height)
        px, py = px[ok], py[ok]
        np.maximum.at(out, (py, px), v)
    return out
