"""64x32 isometric ground and roof tiles.

Every tile is a full-bleed pixel-art diamond (transparent corners) drawn at
1:1 resolution with dithering and clustered detail.  All colours come from
palette.py.  "u" runs along the tile's right-down (SE) edge and "v" along the
left-down (SW) edge; see iso.tile_uv.
"""

from __future__ import annotations

import math

from palette import *
from pixelkit import Canvas, bayer, rnd, dither
from iso import TILE_W, TILE_H, TILE_ROWS, tile_uv, snoise, fbm

TILE_FUNCS: dict[str, callable] = {}


def tile(fn):
    TILE_FUNCS[fn.__name__] = fn
    return fn


def _iter():
    for y in range(TILE_H):
        for x in TILE_ROWS[y]:
            yield x, y, tile_uv(x, y)


# --------------------------------------------------------------------------- #
#  shared material helpers
# --------------------------------------------------------------------------- #
def ramp(val, thresholds, colors, x, y, ox=0, oy=0, band=0.03):
    """Dithered tonal ramp: crisp bands with a 1-2 bit Bayer seam."""
    for i, t in enumerate(thresholds):
        if val < t - band:
            return colors[i]
        if val <= t + band:
            p = (val - (t - band)) / (2 * band)
            return colors[i + 1] if bayer(x, y, ox, oy) < p else colors[i]
    return colors[-1]


SNOW_COLS = (SNOW_SH, SNOW_DIM, SNOW_MID, SNOW_HI)
SNOW_TH = (0.39, 0.48, 0.60)


def snow_val(x, y, seed, ripple=True):
    u, v = tile_uv(x, y)
    b = snoise(u * 4.5 + 1.7, v * 4.5 + 0.3, seed + 7, 1.0)
    if ripple:
        r = snoise(u * 24 + 0.4, v * 6.0, seed, 1.0)          # ripples along v
        r2 = snoise(u * 11, v * 13 + 4.2, seed + 41, 1.0)
        return 0.50 * r + 0.18 * r2 + 0.32 * b
    return b


def snow_color(x, y, seed, ripple=True, shift=0.0):
    val = snow_val(x, y, seed, ripple) + shift
    return ramp(val, SNOW_TH, SNOW_COLS, x, y, seed, seed + 3, band=0.028)


def snow_cover(x, y, seed, th, soft=0.06, cell=11.0):
    h = fbm(x, y, seed, cell=cell, octaves=3)
    if h > th:
        return True
    if h > th - soft:
        return bayer(x, y, seed, seed + 5) < (h - (th - soft)) / soft
    return False


def _tile_px(u, v):
    """tile (u,v) -> continuous image coordinates."""
    return 32 + 32 * (u - v), 16 * (u + v)


# --------------------------------------------------------------------------- #
#  LOW-NOISE GROUND HELPERS
#  (Playtest fix: ground tiles read as TV static when tiled.  Shapes now come
#   from rank-normalised low-frequency fields, so each tonal band covers a
#   predictable area in big smooth shapes; per-pixel detail is limited to a
#   narrow dithered seam plus sparse hand-placed accents: cracks, manhole,
#   footprints, snow crumbs.)
# --------------------------------------------------------------------------- #
def _qfield(seed, specs):
    """Rank-normalised low-frequency value field over the tile's 1024 pixels.

    Returns {(x, y): q} with q uniformly spread over (0, 1).  Thresholds on q
    therefore mean exact area coverage and the contours stay big and smooth.
    specs: iterable of (weight, dx, dy, seed_offset, cell_px).
    """
    pts = [(x, y) for y in range(TILE_H) for x in range(TILE_ROWS[y].start, TILE_ROWS[y].stop)]
    vals = {}
    for (x, y) in pts:
        v = 0.0
        for (w, dx, dy, so, cell) in specs:
            v += w * snoise(x + dx, y + dy, seed + so, cell)
        vals[(x, y)] = v
    order = sorted(pts, key=lambda p: vals[p])
    n = len(order)
    return {p: (i + 0.5) / n for i, p in enumerate(order)}


def _ramp_q(q, thresholds, colors, x, y, seed, band=0.018):
    """Colour ramp driven by the normalised field q, with narrow dithered seams."""
    for i, t in enumerate(thresholds):
        if q < t - band:
            return colors[i]
        if q < t + band:
            f = (q - (t - band)) / (2 * band)
            return colors[i + 1] if bayer(x, y, seed, seed + i + 1) < f else colors[i]
    return colors[-1]


def _q2(q, t, c0, c1, x, y, seed, band=0.018):
    return _ramp_q(q, (t,), (c0, c1), x, y, seed, band=band)


SNOW_FIELD = [(0.66, 4.3, 2.1, 3, 25.0), (0.34, 19.7, 8.4, 11, 12.0)]
SNOW_MASK_FIELD = [(0.70, 2.4, 7.9, 3, 26.0), (0.30, 12.6, 3.3, 17, 13.0)]


def _snow_q_full(q, x, y, seed):
    """Deep snow: ~6% soft shade, 31% blue-grey drift, 53% pale snow, 10% crest."""
    return _ramp_q(q, (0.06, 0.37, 0.90), (SNOW_SH, SNOW_DIM, SNOW_MID, SNOW_HI), x, y, seed)


def _snow_q_patch(q, x, y, seed):
    """Snow lying on ground: slightly dimmer so it reads as a patch, not a lamp."""
    return _ramp_q(q, (0.10, 0.56, 0.95), (SNOW_SH, SNOW_DIM, SNOW_MID, SNOW_HI), x, y, seed)


# --------------------------------------------------------------------------- #
#  ROAD
# --------------------------------------------------------------------------- #
ROAD_LANES = [(0.18, 0.31), (0.56, 0.69)]
ASPHALT_FIELD = [(0.64, 1.7, 5.2, 3, 23.0), (0.36, 9.1, 14.3, 13, 11.0)]
RUT_FIELD = [(0.75, 1.0, 3.0, 41, 17.0), (0.25, 7.0, 2.0, 43, 9.0)]


def _lane_factor(uw, lanes):
    rut = edge = 0.0
    for a, b in lanes:
        cu = (a + b) * 0.5
        hw = (b - a) * 0.5
        d = abs(uw - cu)
        if d <= hw:
            rut = 1.0
        elif d <= hw + 0.035:
            edge = max(edge, 1.0 - (d - hw) / 0.035)
    return rut, edge


def _road_tile(seed, cov, slush=0.25, paint=False, patch=None):
    """64x32 road tile.  cov = field coverage of snow (roughly the snow fraction)."""
    cv = Canvas(TILE_W, TILE_H)
    q_asph = _qfield(seed, ASPHALT_FIELD)
    q_mask = _qfield(seed, SNOW_MASK_FIELD)
    q_snow = _qfield(seed + 50, SNOW_FIELD)
    q_rut = _qfield(seed + 70, RUT_FIELD)
    for x, y, (u, v) in _iter():
        wob = (snoise(x, y, seed + 31, 15.0) - 0.5) * 0.028
        uw = u + wob
        rut, edge = _lane_factor(uw, ROAD_LANES)
        # dark wet asphalt: two tones in broad soft patches + very sparse aggregate
        c = _q2(q_asph[(x, y)], 0.52, SLATE_0, SLATE_1, x, y, seed + 21)
        if rnd(x, y, seed + 7) > 0.984:
            c = SLATE_2

        # freshly patched dark asphalt rectangle (stays dark; only a rare fleck)
        if patch is not None:
            u0, u1, v0, v1 = patch
            if u0 < u < u1 and v0 < v < v1:
                if abs(u - u0) < 0.015 or abs(u - u1) < 0.015 or abs(v - v0) < 0.015 or abs(v - v1) < 0.015:
                    c = OUTLINE
                    rut = 0.0
                    edge = 0.0
                else:
                    c = SLATE_0 if q_asph[(x, y)] < 0.52 else (SLATE_1 if q_asph[(x, y)] > 0.86 else SLATE_0)
                    if rnd(x, y, seed + 10) > 0.985:
                        c = SLATE_2

        # tyre ruts: darker lane with one or two soft packed-snow streaks along v
        if rut > 0.0:
            c = _q2(q_rut[(x, y)], 0.55, SLATE_0, SLATE_1, x, y, seed + 43)
            lane_id = 0 if uw < 0.45 else 1
            s = snoise(uw * 17.0 + lane_id * 3.7, v * 1.9, seed + 55, 1.0)
            th_s = 0.705 - 0.03 * slush
            if s > th_s:
                # slush: slate-grey packed snow, only occasional pale highlights
                c = SLATE_2 if bayer(x, y, seed + 56, 2) < 0.55 else SLATE_1
                if s > th_s + 0.085 and bayer(x, y, seed + 57, 3) < 0.20 + 0.25 * slush:
                    c = SNOW_SH
                if s > th_s + 0.13 and bayer(x, y, seed + 59, 1) < 0.05 + 0.20 * slush:
                    c = SNOW_DIM
            elif s > th_s - 0.025 and bayer(x, y, seed + 58, 1) < 0.35:
                c = SLATE_2
        else:
            # gentle snow drifts from one large smooth mask; a bit more at rut shoulders
            thr = 1.0 - cov - 0.16 * edge
            if q_mask[(x, y)] > thr:
                c = _snow_q_patch(q_snow[(x, y)], x, y, seed + 77)
            elif q_mask[(x, y)] > thr - 0.018:
                # narrow dithered seam at the snow edge
                f = (q_mask[(x, y)] - (thr - 0.018)) / 0.036
                if bayer(x, y, seed + 6, seed + 8) < f:
                    c = _snow_q_patch(q_snow[(x, y)], x, y, seed + 77)

        # worn lane paint along the v axis (faded, soft, partly snow-dusted)
        if paint and 0.862 < u < 0.925 and (0.06 < v < 0.42 or 0.55 < v < 0.92):
            wn = rnd(x, y, seed + 200)
            if wn < 0.74:
                c = AMBER_D if wn < 0.60 else RUST_HI
            if wn > 0.90:
                c = SNOW_DIM
        cv.put(x, y, c)
    return cv


def _road_crack(cv, pts):
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        steps = max(abs(x1 - x0), abs(y1 - y0))
        for i in range(steps + 1):
            t = i / steps
            ix = int(round(x0 + (x1 - x0) * t + (0.6 if (i // 5) % 2 else 0)))
            iy = int(round(y0 + (y1 - y0) * t))
            if cv.get(ix, iy)[3]:
                cv.put(ix, iy, OUTLINE)
                if cv.get(ix - 1, iy - 1)[3] and bayer(ix, iy, 1, 2) < 0.45:
                    cv.put(ix - 1, iy - 1, SLATE_2)


def _road_manhole(cv):
    cx, cy = 32, 16
    cv.fill_ellipse(cx, cy, 11.0, 5.6, SLATE_0)     # dark contact ring
    cv.fill_ellipse(cx, cy, 10.0, 5.0, METAL_D)
    cv.ellipse_outline(cx, cy, 10.0, 5.0, SLATE_2)
    cv.ellipse_outline(cx, cy, 8.2, 4.1, METAL)
    cv.ellipse_outline(cx, cy, 7.0, 3.5, METAL_D)
    # rim highlight on the upper-left
    for i in range(4):
        cv.put(cx - 5 + i, cy - 3 + (1 if i > 1 else 0), METAL_HI)
        cv.put(cx - 6 + i, cy - 2 + (1 if i > 1 else 0), METAL)
    # lugs / slots on the cover
    for i in range(3):
        cv.put(cx - 3 + i * 2, cy - 1 + i, METAL_D)
        cv.put(cx - 2 + i * 2, cy - 1 + i, METAL_HI)
    cv.put(cx + 1, cy - 2, METAL_D)
    cv.put(cx - 4, cy - 1, METAL_D)
    # snow blown across the lower-right half as a soft cap (no speckle field)
    for yy in range(cy - 1, cy + 7):
        for xx in range(cx - 3, cx + 12):
            if not cv.get(xx, yy)[3]:
                continue
            k = (xx - cx) * 0.95 + (yy - cy) * 1.15
            if k > 2.2:
                if bayer(xx, yy, 1, 2) < 0.86:
                    cv.put(xx, yy, SNOW_DIM)
            elif k > 0.4 and bayer(xx, yy, 2, 1) < 0.4:
                cv.put(xx, yy, SNOW_SH)
    for (xx, yy) in [(cx + 4, cy + 2), (cx + 6, cy + 3), (cx + 5, cy + 4), (cx + 2, cy + 2)]:
        if cv.get(xx, yy)[:3] == SNOW_DIM[:3]:
            cv.put(xx, yy, SNOW_MID)


@tile
def tile_road_a():
    cv = _road_tile(11, cov=0.26, slush=0.25)
    _road_crack(cv, [(7, 9), (14, 15), (23, 24)])
    _road_crack(cv, [(41, 22), (46, 18), (52, 12)])
    return cv


@tile
def tile_road_b():
    cv = _road_tile(23, cov=0.35, slush=0.50, patch=(0.04, 0.34, 0.50, 0.90))
    _road_crack(cv, [(38, 4), (43, 9), (48, 14)])
    # pothole: dark basin with a soft packed-snow lip (no bright salt ring)
    for yy in range(19, 29):
        for xx in range(11, 27):
            if not cv.get(xx, yy)[3]:
                continue
            d = (xx - 19) ** 2 / 34.0 + (yy - 24) ** 2 / 10.0
            if d < 0.62:
                cv.put(xx, yy, OUTLINE)
            elif d < 0.95:
                cv.put(xx, yy, SLATE_0)
            elif d < 1.2 and bayer(xx, yy, 2, 1) < 0.45:
                cv.put(xx, yy, SNOW_SH)
    return cv


@tile
def tile_road_c():
    cv = _road_tile(37, cov=0.22, slush=0.30, paint=True)
    _road_crack(cv, [(24, 2), (19, 7), (13, 12)])
    _road_manhole(cv)
    return cv


# --------------------------------------------------------------------------- #
#  SIDEWALK
# --------------------------------------------------------------------------- #
SIDEWALK_FIELD = [(0.66, 4.0, 2.0, 21, 17.0), (0.34, 11.0, 7.0, 23, 9.0)]


def _sidewalk_tile(seed, slabs, cov, drift=False):
    cv = Canvas(TILE_W, TILE_H)
    q_conc = _qfield(seed, SIDEWALK_FIELD)
    q_mask = _qfield(seed + 50, SNOW_MASK_FIELD)
    q_snow = _qfield(seed + 90, SNOW_FIELD)
    for x, y, (u, v) in _iter():
        cu, cv_ = u * slabs, v * slabs
        iu, iv = math.floor(cu + 1e-9), math.floor(cv_ + 1e-9)
        fu, fv = cu - iu, cv_ - iv
        du, dv = min(fu, 1 - fu), min(fv, 1 - fv)
        tone = rnd(iu, iv, seed + 3)
        # each slab gets one flat base tone (close in value; no per-pixel weave)
        if tone < 0.30:
            base, hi_c, lo_c = SLATE_3, CONCRETE, SLATE_2
        elif tone < 0.64:
            base, hi_c, lo_c = CONCRETE, CONCRETE_HI, SLATE_3
        else:
            base, hi_c, lo_c = CONCRETE, CONCRETE_HI, CONCRETE_D
        # one flat slab tone with at most two broad, soft blotches (low-frequency field)
        qc = q_conc[(x, y)]
        c = _ramp_q(qc, (0.34, 0.66), (lo_c, base, hi_c), x, y, seed + 2, band=0.025)
        # sparse aggregate specks
        if rnd(x, y, seed + 5 + iu * 3 + iv * 7) > 0.986:
            c = CONCRETE_LT
        # slab bevels: 1 px lit on the upper-left edges, 1 px shade on the lower-right
        if du < 0.034:
            c = CONCRETE_LT
        elif du > 0.966:
            c = SLATE_2
        if dv < 0.034 and 0.08 < du < 0.92 and bayer(x, y, 1, 2) < 0.8:
            c = hi_c
        # joints
        seam = du < 0.038 or dv < 0.038
        near = du < 0.075 or dv < 0.075
        if seam:
            c = SLATE_0 if bayer(x, y, 1, 3) < 0.6 else OUTLINE
        elif near and (fu < 0.075 or fv < 0.075):
            c = hi_c if bayer(x, y, 2, 1) < 0.6 else c
        elif near and (fu > 0.925 or fv > 0.925):
            c = SLATE_2 if bayer(x, y, 1, 2) < 0.5 else c
        # snow: light dusting in joints, soft patches (or one big drift in a corner)
        thr = 1.0 - cov
        if drift:
            thr = 1.0 - cov - 0.32 * max(0.0, 1.0 - (u + v * 0.35) / 0.58)
        seam_thr = thr - 0.16
        if seam and q_mask[(x, y)] > seam_thr:
            c = SNOW_DIM if bayer(x, y, 1, 1) < 0.7 else SNOW_SH
        elif q_mask[(x, y)] > thr:
            c = _snow_q_patch(q_snow[(x, y)], x, y, seed + 77)
        elif q_mask[(x, y)] > thr - 0.018:
            f = (q_mask[(x, y)] - (thr - 0.018)) / 0.036
            if bayer(x, y, seed + 6, seed + 8) < f:
                c = _snow_q_patch(q_snow[(x, y)], x, y, seed + 77)
        cv.put(x, y, c)
    return cv


@tile
def tile_sidewalk_a():
    cv = _sidewalk_tile(41, 2, cov=0.10)
    # hairline crack across two slabs
    for i in range(20):
        xx = 12 + i
        yy = 7 + i // 2 + (1 if i % 5 == 2 else 0)
        if cv.get(xx, yy)[3]:
            cv.put(xx, yy, SLATE_1 if bayer(xx, yy, 1, 2) < 0.8 else SLATE_0)
            if cv.get(xx, yy + 1)[3] and i % 3 == 0:
                cv.put(xx, yy + 1, CONCRETE_LT)
    return cv


@tile
def tile_sidewalk_b():
    cv = _sidewalk_tile(53, 3, cov=0.15, drift=True)
    # one soft damp patch where snow has melted (no speckled mottling)
    for yy in range(15, 30):
        for xx in range(24, 44):
            if not cv.get(xx, yy)[3]:
                continue
            d = ((xx - 33) / 11.0) ** 2 + ((yy - 23) / 6.0) ** 2
            n = snoise(xx + 2.0, yy + 5.0, 77, 10.0)
            if d + (n - 0.5) * 0.8 < 0.9:
                cur = cv.get(xx, yy)
                if cur[:3] not in (SNOW_DIM[:3], SNOW_MID[:3], SNOW_HI[:3], SNOW_SH[:3]):
                    cv.put(xx, yy, SLATE_2 if bayer(xx, yy, 2, 1) < 0.55 else SLATE_1)
    return cv


# --------------------------------------------------------------------------- #
#  SNOW GROUND
# --------------------------------------------------------------------------- #
@tile
def tile_snow_a():
    cv = Canvas(TILE_W, TILE_H)
    q = _qfield(61, SNOW_FIELD)
    for x, y, (u, v) in _iter():
        cv.put(x, y, _snow_q_full(q[(x, y)], x, y, 61 + 5))
    # a handful of sparkles only
    for (xx, yy) in [(22, 9), (35, 12), (40, 22), (18, 20), (47, 17), (29, 24)]:
        if cv.get(xx, yy)[3]:
            cv.put(xx, yy, SNOW_HI)
    return cv


@tile
def tile_snow_b():
    cv = Canvas(TILE_W, TILE_H)
    seed = 73
    q = _qfield(seed, SNOW_FIELD)
    for x, y, (u, v) in _iter():
        cv.put(x, y, _snow_q_full(q[(x, y)], x, y, seed + 5))
    # old boot trail: three low-contrast, slightly elongated prints
    prints = [(0.470, 0.22), (0.410, 0.50), (0.470, 0.78)]
    print_set = set()
    core_set = set()
    for (u0, v0) in prints:
        for yy in range(32):
            for xx in range(TILE_ROWS[yy].start, TILE_ROWS[yy].stop):
                u, v = tile_uv(xx, yy)
                e = ((u - u0) / 0.090) ** 2 + ((v - v0) / 0.044) ** 2
                if e <= 1.0:
                    print_set.add((xx, yy))
                    ee = ((u - u0) / 0.050) ** 2 + ((v - v0) / 0.024) ** 2
                    if ee <= 1.0:
                        core_set.add((xx, yy))
    for (xx, yy) in sorted(print_set):
        if (xx, yy) in core_set:
            cv.put(xx, yy, SNOW_SH if bayer(xx, yy, 2, 3) < 0.55 else SNOW_DIM)
        else:
            cv.put(xx, yy, SNOW_DIM if bayer(xx, yy, 1, 2) < 0.85 else SNOW_SH)
    # tiny pale lip where the print pushes the snow up (kept sparse)
    for (xx, yy) in sorted(print_set):
        nx, ny = xx, yy + 1
        if (nx, ny) not in print_set and cv.get(nx, ny)[3] and bayer(nx, ny, 2, 1) < 0.34:
            cv.put(nx, ny, SNOW_HI)
    return cv


@tile
def tile_snow_c():
    cv = Canvas(TILE_W, TILE_H)
    seed = 87
    q_snow = _qfield(seed, SNOW_FIELD)
    q_mud = _qfield(seed + 30, [(0.70, 4.1, 8.7, 30, 8.0), (0.30, 9.0, 2.0, 32, 5.0)])
    q_dust = _qfield(seed + 40, [(1.0, 8.0, 1.0, 26, 10.0)])
    for x, y, (u, v) in _iter():
        c = _snow_q_full(q_snow[(x, y)], x, y, seed + 5)
        # one soft, elongated wind-scoured hollow exposing frozen earth (no scattered blobs)
        wob = (snoise(x + 3.0, y + 5.0, seed + 33, 9.0) - 0.5) * 0.55
        d = ((x - 42.0) / 13.0) ** 2 + ((y - 18.5) / 4.0) ** 2
        lvl = 1.0 - d + wob * 0.5
        if lvl > 0.12 or (lvl > 0.0 and bayer(x, y, seed + 2, 2) < lvl / 0.12 * 0.85):
            # frozen, wind-scoured earth: blue-grey, low contrast against the snow,
            # with only a hint of brown at the deepest corner
            c = _ramp_q(q_mud[(x, y)], (0.46, 0.76, 0.93), (CONCRETE, SLATE_2, SLATE_1, WOOD_D),
                        x, y, seed + 23)
            # thin snow dust lying in the hollow, only in one soft streak
            if q_dust[(x, y)] > 0.84 and bayer(x, y, seed + 27, 2) < 0.7:
                c = SNOW_SH
        cv.put(x, y, c)
    # two small dry grass tufts in the hollow
    for i, (xx, yy) in enumerate([(41, 17), (42, 16), (41, 15), (46, 20), (47, 19), (47, 18), (46, 19)]):
        if cv.get(xx, yy)[3]:
            cv.put(xx, yy, GREEN_HI if i % 3 == 0 else (WOOD_HI if i % 3 == 1 else WOOD_LT))
    return cv


@tile
def tile_snow_dirt():
    cv = Canvas(TILE_W, TILE_H)
    seed = 95
    q_snow = _qfield(seed, SNOW_FIELD)
    q_mud = _qfield(seed + 30, [(0.70, 4.1, 8.7, 30, 8.5), (0.30, 2.0, 5.0, 33, 5.0)])
    q_patch = _qfield(seed + 40, [(0.70, 13.0, 2.2, 41, 12.0), (0.30, 3.0, 9.0, 44, 6.0)])
    for x, y, (u, v) in _iter():
        c = _snow_q_full(q_snow[(x, y)], x, y, seed + 5)
        # trampled slush path along v: big mud patches, snow lying in between
        lane_c = 0.50 + 0.045 * math.sin(v * 6.0 + 1.2)
        d = abs(u - lane_c)
        if d < 0.19:
            qp = q_patch[(x, y)]
            if qp > 0.80:
                c = SNOW_DIM
            elif qp > 0.76 and bayer(x, y, seed + 42, 1) < 0.65:
                c = SNOW_DIM
            else:
                c = _ramp_q(q_mud[(x, y)], (0.52, 0.72, 0.93), (WOOD_D, CARD_D, RUST_D, SLATE_1),
                            x, y, seed + 31)
                # snow crumbs only right beside the snow patches
                if qp > 0.72 and bayer(x, y, seed + 43, 2) < 0.25:
                    c = SNOW_SH
            # soft edge between path and snow
            if d > 0.155 and bayer(x, y, seed + 44, 3) < (d - 0.155) / 0.035 * 0.7:
                c = SNOW_DIM if bayer(x, y, seed + 45, 1) < 0.5 else SNOW_MID
        cv.put(x, y, c)
    # two slush prints pressed into the path
    for (bx, by) in [(28, 13), (33, 19)]:
        for dx in range(4):
            if cv.get(bx + dx, by)[3]:
                cv.put(bx + dx, by, SNOW_DIM)
                if cv.get(bx + dx, by - 1)[3]:
                    cv.put(bx + dx, by - 1, SNOW_SH)
    return cv


@tile
def tile_ice():
    cv = Canvas(TILE_W, TILE_H)
    for x, y, (u, v) in _iter():
        n = rnd(x, y, 111)
        c = SLATE_0 if n < 0.5 else (SLATE_1 if n < 0.88 else (SLATE_2 if n < 0.96 else SLATE_3))
        d = math.sqrt((u - 0.5) ** 2 + (v - 0.5) ** 2)
        wob = (fbm(x, y, 113, 9.0, 2) - 0.5) * 0.24
        rr = 0.37 + wob
        if d < rr:
            h = snoise(u * 19 + v * 7, v * 16 - u * 4, 114, 1.0)
            ice = ramp(h, (0.42, 0.60), (ICE_D, ICE, ICE_HI), x, y, 1, 3, band=0.045)
            if h > 0.70 and bayer(x, y, 2, 2) < 0.45:
                ice = SNOW_MID
            if h < 0.34 and bayer(x, y, 3, 1) < 0.55:
                ice = SLATE_2
            c = ice
        elif d < rr + 0.04 and bayer(x, y, 3, 0) < 0.65:
            c = SNOW_DIM if d > rr + 0.018 else SNOW_SH
        elif d < rr + 0.10 and bayer(x, y, 1, 1) < 0.3:
            c = SNOW_SH
        cv.put(x, y, c)
    # bright stress cracks spidering across the ice
    cracks = [
        [(31, 8), (36, 12), (34, 16), (39, 19), (37, 24)],
        [(36, 12), (42, 12), (47, 15)],
        [(23, 15), (27, 17), (30, 21)],
        [(39, 19), (44, 21)],
    ]
    for line_ in cracks:
        for (x0, y0), (x1, y1) in zip(line_, line_[1:]):
            steps = max(abs(x1 - x0), abs(y1 - y0))
            for i in range(steps + 1):
                xx = int(round(x0 + (x1 - x0) * i / steps))
                yy = int(round(y0 + (y1 - y0) * i / steps))
                if cv.get(xx, yy)[3]:
                    cv.put(xx, yy, SNOW_HI if (i + xx + yy) % 4 else SNOW_DIM)
    for (gx, gy) in [(27, 11), (42, 20), (33, 14), (24, 19)]:
        if cv.get(gx, gy)[3]:
            cv.put(gx, gy, SNOW_HI)
    return cv


# --------------------------------------------------------------------------- #
#  UNDER-BRIDGE CONCRETE
# --------------------------------------------------------------------------- #
def _under(seed, joint_u=None, joint_v=0.5, drain=False, snow_side=1):
    cv = Canvas(TILE_W, TILE_H)
    q_conc = _qfield(seed, [(0.64, 2.2, 6.1, 7, 22.0), (0.36, 8.8, 3.4, 9, 11.0)])
    q_damp = _qfield(seed + 20, [(0.70, 7.0, 1.0, 8, 19.0), (0.30, 2.0, 6.0, 12, 9.0)])
    q_rust = _qfield(seed + 30, [(1.0, 5.5, 9.0, 10, 8.0)])
    q_snow = _qfield(seed + 40, SNOW_FIELD)
    for x, y, (u, v) in _iter():
        # calm damp concrete: broad soft tones, very sparse aggregate
        c = _ramp_q(q_conc[(x, y)], (0.36, 0.64), (SLATE_2, CONCRETE_D, CONCRETE), x, y, seed + 1)
        if rnd(x, y, seed + 3) > 0.985:
            c = METAL_HI
        elif rnd(x, y, seed + 4) < 0.012:
            c = SLATE_1
        # broad damp / oil staining (big soft shapes)
        qd = q_damp[(x, y)]
        if qd > 0.78 and bayer(x, y, 1, 3) < 0.62:
            c = SLATE_1
        elif qd < 0.22 and bayer(x, y, 2, 1) < 0.55:
            c = SLATE_0
        # expansion joints: dark gap with a chipped light lip
        if joint_v is not None:
            dv = abs(v - joint_v)
            if dv < 0.016:
                c = OUTLINE if bayer(x, y, 1, 2) < 0.85 else SLATE_0
            elif dv < 0.045 and bayer(x, y, 2, 1) < 0.35:
                c = CONCRETE_HI
        if joint_u is not None:
            du = abs(u - joint_u)
            if du < 0.016:
                c = OUTLINE if bayer(x, y, 3, 1) < 0.85 else SLATE_0
            elif du < 0.045 and bayer(x, y, 2, 2) < 0.3:
                c = CONCRETE_HI
        # rust sediment (a few broad patches)
        if q_rust[(x, y)] > 0.88 and bayer(x, y, seed + 11, 2) < 0.6:
            c = RUST_D
        # frozen puddle: smooth basin, soft rim, one bright streak
        dd = math.sqrt(((u - 0.64) * 1.15) ** 2 + (v - 0.34) ** 2) / 0.165
        wob = (snoise(x + 1.5, y + 6.5, seed + 12, 11.0) - 0.5) * 0.42
        pd = dd + wob
        if pd < 0.80:
            c = GLASS_D
            inner = snoise(x + 4.0, y + 1.0, seed + 14, 8.0)
            if inner > 0.52:
                c = GLASS
            if inner > 0.66 and bayer(x, y, 2, 2) < 0.5:
                c = GLASS_HI
        elif pd < 1.0:
            c = ICE_D if pd > 0.92 else GLASS
        elif pd < 1.14 and bayer(x, y, 1, 3) < 0.45:
            c = SNOW_SH
        # wind-blown snow along one edge: one smooth soft wedge
        s = (u if snow_side >= 0 else 1.0 - u) + (v - 0.5) * 0.2 \
            + (snoise(x + 3.0, y + 4.0, seed + 16, 11.0) - 0.5) * 0.10
        if s < 0.145:
            c = _snow_q_full(q_snow[(x, y)], x, y, seed + 17)
        elif s < 0.175 and bayer(x, y, seed + 18, 2) < (0.175 - s) / 0.03 * 0.65:
            c = SNOW_DIM if s > 0.16 else SNOW_SH
        cv.put(x, y, c)
    if drain:
        cx, cy = 22, 20
        cv.fill_ellipse(cx, cy, 9, 4.5, OUTLINE)
        cv.ellipse_outline(cx, cy, 9, 4.5, METAL_HI)
        for i in range(-7, 8, 3):
            for t in range(-3, 4):
                xx, yy = cx + i + t, cy + int(round(t * 0.5))
                if cv.get(xx, yy)[3]:
                    cv.put(xx, yy, METAL if (t % 2 == 0) else METAL_D)
        for i in range(7):
            tp(cv, cx - 8 + i * 3, cy + 4, SNOW_DIM if i % 2 else SNOW_SH)
        for i in range(5):
            tp(cv, cx - 6 + i * 3, cy - 4, METAL_D)
    return cv


def tp(cv, x, y, c):
    """Put a pixel only if it lies inside the 64x32 tile diamond."""
    if 0 <= y < TILE_H and TILE_ROWS[y].start <= x <= TILE_ROWS[y].stop - 1:
        cv.put(x, y, c)


@tile
def tile_under_a():
    cv = _under(131, joint_u=0.5, joint_v=0.5, drain=False, snow_side=1)
    for i in range(24):
        xx = 9 + i
        yy = 6 + i // 2 + (1 if i % 5 in (2, 3) else 0)
        if cv.get(xx, yy)[3]:
            cv.put(xx, yy, OUTLINE)
            if cv.get(xx, yy + 1)[3] and i % 2 == 0:
                cv.put(xx, yy + 1, CONCRETE_HI)
    return cv


@tile
def tile_under_b():
    cv = _under(139, joint_u=None, joint_v=0.36, drain=True, snow_side=-1)
    for (px, py) in [(44, 10), (45, 10), (45, 11), (46, 11), (12, 22), (13, 22), (50, 24), (51, 24), (51, 25)]:
        if cv.get(px, py)[3]:
            tp(cv, px, py, RUST if (px + py) % 2 else RUST_HI)
    # hard-clip the drain / rust details to the tile diamond
    for y in range(TILE_H):
        for x in range(TILE_W):
            if cv.get(x, y)[3] and not (TILE_ROWS[y].start <= x <= TILE_ROWS[y].stop - 1):
                cv.erase(x, y)
    return cv


# --------------------------------------------------------------------------- #
#  STORE FLOORS
# --------------------------------------------------------------------------- #
@tile
def tile_floor_store_a():
    """Worn shop vinyl: two close dark grey-green / teal-grey tiles (GREEN + CONCRETE_D), large
    seams with a faint worn bevel, one soft damp stain and one light scuff. No cream, no
    black/white checker, no moss."""
    cv = Canvas(TILE_W, TILE_H)
    seed = 151
    q_wear = _qfield(seed + 3, [(1.0, 2.2, 2.2, 5, 11.0)])
    for x, y, (u, v) in _iter():
        u2, v2 = u * 2.0, v * 2.0
        iu, iv = math.floor(u2), math.floor(v2)
        fu, fv = u2 - iu, v2 - iv
        checker = (iu + iv) & 1
        du, dv = min(fu, 1 - fu), min(fv, 1 - fv)
        # two close dark tones: grey-green vinyl (GREEN) and dark teal-grey vinyl (CONCRETE_D)
        c = CONCRETE_D if checker else GREEN
        seam_light = CONCRETE if checker else GREEN_HI
        # large readable seams: ~2 px dark groove plus a faint worn bevel on the lit side
        if du < 0.036 or dv < 0.036:
            c = GREEN_D
            if (fu < 0.036 or fv < 0.036) and bayer(x, y, 1, 2) < 0.36:
                c = seam_light
        elif du < 0.075 or dv < 0.075:
            if bayer(x, y, 2, 1) < 0.28:
                c = seam_light
        # one soft damp stain (lower-right): broad dithered edge, darker close tone
        d = ((x - 42.0) / 11.5) ** 2 + ((y - 19.5) / 4.8) ** 2
        if d < 1.0:
            p = (1.0 - d) * (0.5 + 0.5 * q_wear[(x, y)])
            if bayer(x, y, 2, 2) < p:
                c = SLATE_1 if checker else GREEN_D
        # one light scuff (upper-left), sparse worn bevel tone
        ds = ((x - 21.0) / 9.5) ** 2 + ((y - 12.0) / 3.2) ** 2
        if ds < 1.0:
            p = (1.0 - ds) * 0.44
            if bayer(x, y, 3, 1) < p * 0.5:
                c = seam_light
        cv.put(x, y, c)
    return cv


@tile
def tile_floor_store_b():
    """Slightly more worn variant of the shop vinyl: same two close tones, a soft damp stain,
    one cracked tile and a dragged damp/slush track (close tones + a few blue-grey flecks)."""
    cv = Canvas(TILE_W, TILE_H)
    seed = 163
    q_wear = _qfield(seed + 3, [(1.0, 2.2, 2.2, 5, 11.0)])
    for x, y, (u, v) in _iter():
        u2, v2 = u * 2.0, v * 2.0
        iu, iv = math.floor(u2), math.floor(v2)
        fu, fv = u2 - iu, v2 - iv
        checker = (iu + iv) & 1
        du, dv = min(fu, 1 - fu), min(fv, 1 - fv)
        c = CONCRETE_D if checker else GREEN
        seam_light = CONCRETE if checker else GREEN_HI
        if du < 0.036 or dv < 0.036:
            c = GREEN_D
            if (fu < 0.036 or fv < 0.036) and bayer(x, y, 1, 2) < 0.36:
                c = seam_light
        elif du < 0.075 or dv < 0.075:
            if bayer(x, y, 2, 1) < 0.28:
                c = seam_light
        # soft damp stain (lower-right), a little heavier than store_a
        d = ((x - 43.0) / 12.0) ** 2 + ((y - 20.0) / 5.0) ** 2
        if d < 1.0:
            p = (1.0 - d) * (0.52 + 0.48 * q_wear[(x, y)])
            if bayer(x, y, 2, 2) < p:
                c = SLATE_1 if checker else GREEN_D
        cv.put(x, y, c)

    # ---- one cracked tile in quadrant (iu=1, iv=0): dark zigzag with a thin chipped lip ----
    crack = [(40, 13), (41, 14), (41, 15), (42, 15), (42, 16), (43, 17), (43, 18),
             (44, 18), (44, 19), (45, 20), (45, 21), (46, 21)]
    for i, (px, py) in enumerate(crack):
        if not cv.get(px, py)[3]:
            continue
        cv.put(px, py, SLATE_0 if i % 3 else GREEN_D)
        if i % 4 == 1 and cv.get(px + 1, py)[3]:
            cv.put(px + 1, py, CONCRETE)
    for (px, py) in [(41, 13), (42, 16), (43, 19), (45, 21)]:
        if cv.get(px, py)[3] and cv.get(px + 1, py)[3]:
            cv.put(px + 1, py, SLATE_1)

    # ---- slush drag: damp diagonal track + a few blue-grey slush flecks ----
    def _dist_seg(px, py, x0, y0, x1, y1):
        vx, vy = x1 - x0, y1 - y0
        t = max(0.0, min(1.0, ((px - x0) * vx + (py - y0) * vy) / (vx * vx + vy * vy)))
        return math.hypot(px - (x0 + t * vx), py - (y0 + t * vy)), t

    for yy in range(TILE_H):
        for xx in range(TILE_ROWS[yy].start, TILE_ROWS[yy].stop):
            if not cv.get(xx, yy)[3]:
                continue
            d, t = _dist_seg(xx, yy, 20.0, 23.0, 31.0, 10.0)
            if d < 3.0:
                c = cv.get(xx, yy)
                p = (1.0 - d / 3.0) * (0.40 + 0.35 * t)
                if bayer(xx, yy, 1, 3) < p:
                    c = dither(xx, yy, 0.4, c, GREEN_D if bayer(xx, yy, 2, 2) < 0.5 else SLATE_1)
                if d < 1.0 and rnd(xx, yy, seed + 99) < 0.30:
                    c = SNOW_SH
                cv.put(xx, yy, c)
    return cv


# --------------------------------------------------------------------------- #
#  HOME WOOD FLOORS
# --------------------------------------------------------------------------- #
def _wood(seed, planks, along, dark=False, knot=False, stain=False, board_end=0.42):
    cv = Canvas(TILE_W, TILE_H)
    for x, y, (u, v) in _iter():
        coord, run = (u, v) if along == "v" else (v, u)
        c2 = coord * planks
        idx = math.floor(c2)
        frac = c2 - idx
        tone = rnd(idx, 3, seed + idx * 3)
        # base tones per plank (dark = aged smoke-stained timber)
        if dark:
            cols = (WOOD_D, WOOD, WOOD_HI)
        else:
            cols = (WOOD, WOOD_HI, WOOD_LT)
        if tone < 0.30:
            c = cols[0] if bayer(x, y, 1, 0) < 0.3 else cols[1]
        elif tone < 0.72:
            c = cols[1]
        else:
            c = cols[1] if bayer(x, y, 2, 1) < 0.45 else cols[2]
        # long grain streaks, elongated along the boards (sparse, crisp)
        g = snoise(c2 * 7.0 + 2.7, run * 6.0 + idx * 1.3, seed + idx * 17, 1.0)
        if g > 0.68:
            c = cols[0] if bayer(x, y, 3, 1) < 0.55 else c
            if g > 0.74 and bayer(x, y, 1, 3) < 0.6:
                c = cols[0]
        elif g < 0.32:
            c = cols[2] if bayer(x, y, 1, 2) < 0.55 else c
            if g < 0.25 and bayer(x, y, 2, 3) < 0.6:
                c = cols[2]
        # occasional long dark grain line
        if g > 0.70 and (abs(c2 * 2.0 - round(c2 * 2.0)) < 0.25):
            c = cols[0]
        # board ends (staggered along the run)
        e = (run + (idx * 0.37 + 0.13) % board_end) % board_end
        end = min(e, board_end - e) < 0.014
        # seams: dark groove, pale worn edge on the lit side
        if frac < 0.04 or frac > 0.96:
            c = OUTLINE if dark else cols[0]
        elif frac < 0.085 or frac > 0.915:
            c = cols[0] if dark else cols[2]
        elif frac < 0.12 and bayer(x, y, 3, 1) < 0.4:
            c = cols[2]
        if end:
            c = OUTLINE if dark else cols[0]
        elif abs(e - 0.03) < 0.013 and (frac < 0.12 or frac > 0.88):
            c = METAL_D
        elif abs(e - 0.042) < 0.009 and frac < 0.09:
            c = METAL_HI
        # damp stain (small, soft-edged)
        if stain and fbm(x, y, seed + 40, 6.0, 2) > 0.66 and bayer(x, y, 2, 2) < 0.55:
            c = cols[0]
        cv.put(x, y, c)
    if knot:
        kx, ky = 36, 17
        for rx, ry, col in [(9.0, 5.0, WOOD), (6.5, 3.6, WOOD_D), (4.2, 2.3, WOOD), (2.0, 1.2, WOOD_D)]:
            for yy in range(ky - 6, ky + 7):
                for xx in range(kx - 11, kx + 12):
                    d = ((xx - kx) / rx) ** 2 + ((yy - ky) / ry) ** 2
                    if abs(d - 1.0) < 0.28 and cv.get(xx, yy)[3] and bayer(xx, yy, 1, 2) < 0.8:
                        cv.put(xx, yy, col)
    return cv


@tile
def tile_floor_home_a():
    return _wood(181, 4, "v", dark=False, knot=True, stain=False)


@tile
def tile_floor_home_b():
    cv = _wood(191, 5, "u", dark=True, knot=False, stain=True, board_end=0.36)
    for x, y, (u, v) in _iter():
        # a couple of replacement boards in a lighter timber
        if 0.38 < v < 0.58 and 0.02 < u < 0.19:
            c = cv.get(x, y)
            if c[:3] in (WOOD[:3], WOOD_HI[:3], WOOD_D[:3]) and rnd(x, y, 303) > 0.35:
                cv.put(x, y, dither(x, y, 0.45, WOOD_HI, WOOD))
    return cv


# --------------------------------------------------------------------------- #
#  ROOF TILES
# --------------------------------------------------------------------------- #
@tile
def tile_roof_rust():
    """Corrugated rusty iron roof: ribs run along v, sheet laps every half tile, snow in valleys."""
    cv = Canvas(TILE_W, TILE_H)
    seed = 241
    q_tex = _qfield(seed, [(0.66, 2.0, 4.0, 5, 16.0), (0.34, 9.0, 2.0, 7, 8.0)])
    q_mask = _qfield(seed + 20, SNOW_MASK_FIELD)
    q_snow = _qfield(seed + 30, SNOW_FIELD)
    for x, y, (u, v) in _iter():
        band = (u * 14.0) % 1.0
        # corrugation: thin lit crest, mid sheet, dark valley
        if band < 0.07:
            c = RUST_HI
        elif band < 0.30:
            c = RUST
        elif band < 0.58:
            c = RUST_D
        elif band < 0.82:
            c = RUST
        else:
            c = RUST_D
        # broad oxide variation: dark red-brown patches and bleached rust
        qt = q_tex[(x, y)]
        if qt > 0.70 and bayer(x, y, seed + 5, 2) < 0.5:
            c = RED_D if bayer(x, y, 1, 3) < 0.45 else RUST_D
        elif qt < 0.30 and bayer(x, y, seed + 6, 1) < 0.4:
            c = RUST_HI if bayer(x, y, 2, 2) < 0.4 else RUST
        # sheet laps every half tile along v: dark seam, lit lip, rivets at the crest
        seg = (v * 2.0) % 1.0
        if seg < 0.035:
            c = OUTLINE if bayer(x, y, 1, 2) < 0.7 else RUST_D
        elif seg < 0.075 and band < 0.30 and bayer(x, y, 2, 1) < 0.5:
            c = RUST_HI
        if abs(seg - 0.06) < 0.012 and abs(band - 0.04) < 0.04:
            c = METAL_HI if bayer(x, y, 1, 1) < 0.6 else METAL_D
        # snow: soft patches (~31%) plus a little extra caught in the valleys
        thr = 0.69 - (0.07 if 0.30 <= band < 0.58 else 0.0)
        if q_mask[(x, y)] > thr:
            c = _snow_q_patch(q_snow[(x, y)], x, y, seed + 33)
        cv.put(x, y, c)
    return cv


@tile
def tile_roof_tar():
    """Smooth dark tar-paper roof: broad laps, a newer rectangular repair patch, snow lines on laps."""
    cv = Canvas(TILE_W, TILE_H)
    seed = 251
    q_tar = _qfield(seed, [(0.66, 3.0, 5.0, 3, 20.0), (0.34, 10.0, 1.0, 9, 9.0)])
    q_mask = _qfield(seed + 20, SNOW_MASK_FIELD)
    q_snow = _qfield(seed + 30, SNOW_FIELD)
    for x, y, (u, v) in _iter():
        c = _q2(q_tar[(x, y)], 0.52, SLATE_0, SLATE_1, x, y, seed + 1)
        # rolled laps every half tile along v: dark seam with a faint lit lip
        seg = (v * 2.0) % 1.0
        if seg < 0.030:
            c = SLATE_0 if bayer(x, y, 2, 1) < 0.65 else OUTLINE
        elif seg < 0.070 and bayer(x, y, 1, 2) < 0.4:
            c = SLATE_2
        # rectangular repair patch of newer, darker tar with a tarred seam
        pu0, pu1, pv0, pv1 = 0.20, 0.62, 0.56, 0.92
        if pu0 < u < pu1 and pv0 < v < pv1:
            if abs(u - pu0) < 0.018 or abs(u - pu1) < 0.018 or abs(v - pv0) < 0.018 or abs(v - pv1) < 0.018:
                c = OUTLINE if bayer(x, y, 1, 3) < 0.7 else SLATE_0
            else:
                c = SLATE_0 if q_tar[(x, y)] < 0.78 else SLATE_1
                if rnd(x, y, seed + 5) > 0.985:
                    c = SLATE_2
        # sparse gravel / grit specks (no fleck fields)
        if rnd(x, y, seed + 7) > 0.985:
            c = CONCRETE_D if bayer(x, y, 1, 1) < 0.5 else METAL_HI
        elif rnd(x, y, seed + 8) < 0.012:
            c = SLATE_2
        # snow: thin lines caught on the laps plus soft patches (~30%)
        if seg < 0.040 and q_mask[(x, y)] > 0.58:
            c = SNOW_DIM if bayer(x, y, 2, 2) < 0.75 else SNOW_SH
        if q_mask[(x, y)] > 0.70:
            c = _snow_q_patch(q_snow[(x, y)], x, y, seed + 33)
        cv.put(x, y, c)
    return cv


@tile
def tile_roof_snow():
    cv = Canvas(TILE_W, TILE_H)
    seed = 211
    for x, y, (u, v) in _iter():
        # roof battens under the snow: regular bands along v
        band = (v * 6.0) % 1.0
        c = snow_color(x, y, seed, shift=0.015)
        if band < 0.20 and bayer(x, y, 1, 0) < 0.3:
            c = dither(x, y, 0.5, c, SNOW_DIM)
        if band > 0.80 and snoise(u * 9, v * 20, seed + 5, 1.0) > 0.52 and bayer(x, y, 2, 1) < 0.5:
            c = SNOW_HI
        # sagging snow lip curling over the lower course
        if v > 0.88 and rnd(x, y, seed + 6) < 0.5:
            c = RUST_D if (x + y) % 3 else SLATE_1
        cv.put(x, y, c)
    return cv


@tile
def tile_roof_store():
    """Dark tar/metal roof with broad, low-contrast snow drifts (~29% snow). Shape-driven
    patches and lap snow only: no per-pixel flecks, no black/white speckle."""
    cv = Canvas(TILE_W, TILE_H)
    seed = 223
    q_base = _qfield(seed, [(0.62, 2.6, 4.0, 5, 19.0), (0.38, 9.5, 2.0, 9, 10.0)])
    q_mask = _qfield(seed + 20, SNOW_MASK_FIELD)
    q_snow = _qfield(seed + 30, SNOW_FIELD)
    for x, y, (u, v) in _iter():
        # dark tar / sheet metal in two close slate tones, large soft variation
        c = _q2(q_base[(x, y)], 0.5, SLATE_0, SLATE_1, x, y, seed + 1)
        # rolled laps along u and v at 0 / 0.5: thin dark seam + faint lit lip
        seam_u = min(abs(u - 0.5), abs(u - 1.0), abs(u)) * 64.0
        seam_v = min(abs(v - 0.5), abs(v - 1.0), abs(v)) * 64.0
        if seam_u < 1.1 or seam_v < 1.1:
            c = OUTLINE if bayer(x, y, 1, 2) < 0.55 else SLATE_0
        elif seam_u < 2.3 or seam_v < 2.3:
            if bayer(x, y, 2, 1) < 0.35:
                c = SLATE_2
        # snow banked along the laps in snowier areas
        if (seam_u < 3.1 or seam_v < 3.1) and q_mask[(x, y)] > 0.58:
            c = SNOW_DIM if bayer(x, y, 1, 3) < 0.72 else SNOW_SH
        # broad soft snow drifts
        if q_mask[(x, y)] > 0.75:
            c = _snow_q_patch(q_snow[(x, y)], x, y, seed + 33)
        cv.put(x, y, c)
    # small low vent stack (kept calm: metal tones + a snow cap)
    cv.fill_ellipse(22, 22, 5, 2.4, SLATE_0)
    cv.fill_rect(19, 16, 25, 21, METAL_D)
    cv.fill_rect(19, 16, 21, 21, METAL)
    cv.fill_rect(24, 17, 24, 21, METAL)
    cv.fill_ellipse(22, 16, 4.5, 2.2, METAL)
    cv.fill_ellipse(21, 15, 3.0, 1.2, SNOW_MID)
    cv.fill_ellipse(20, 14, 1.6, 0.7, SNOW_HI)
    return cv


@tile
def tile_roof_home():
    cv = Canvas(TILE_W, TILE_H)
    seed = 233
    rows = 6
    for x, y, (u, v) in _iter():
        cu = u * rows
        row = math.floor(cu)
        fu = cu - row
        jv = (v + (row % 2) * 0.5) * 7.0
        joint = jv % 1.0
        col = int(jv) % 7
        # calm per-shingle tone (mostly WOOD/RUST with a few darker/lighter), no RUST_HI flecks
        t = rnd(row, col, seed + row * 11)
        if t < 0.44:
            c = WOOD
        elif t < 0.72:
            c = RUST
        elif t < 0.88:
            c = RUST_D
        else:
            c = WOOD_HI
        # subtle one-step per-pixel variation with close tones only
        r = rnd(x, y, seed + 3 + row * 5)
        if r > 0.88:
            c = RUST_D if c in (WOOD, RUST) else (RUST if c == RUST_D else WOOD)
        elif r < 0.06:
            c = RUST if c in (WOOD, RUST_D) else (WOOD_HI if c == RUST else c)
        # weathered moss in the joints
        if fbm(x, y, seed + 30, 6.0, 2) > 0.64 and joint < 0.2:
            c = dither(x, y, 0.5, c, GREEN_D)
        # course shadow + butt highlight
        if fu < 0.14:
            c = OUTLINE if bayer(x, y, 1, 1) < 0.7 else RUST_D
        elif fu < 0.26:
            c = dither(x, y, 0.55, c, WOOD_HI)
        if joint < 0.07:
            c = SLATE_0
        # snow: a cap on the upper part of each course plus larger drifts
        h = fbm(x, y, seed + 20, 9.0, 3)
        if fu < 0.44 and snoise(u * 11 + 0.7, v * 8, seed + 21, 1.0) > 0.46:
            c = snow_color(x, y, seed + 22)
        th = 0.64
        if h > th:
            c = snow_color(x, y, seed + 23)
        elif h > th - 0.045 and bayer(x, y, seed + 3, 2) < (h - (th - 0.045)) / 0.045:
            c = snow_color(x, y, seed + 24)
        cv.put(x, y, c)
    return cv
