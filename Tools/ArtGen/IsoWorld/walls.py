"""64x104 isometric wall blocks (72 px tall faces + 64x32 top cap).

Geometry (image space, y down):
  * top cap diamond: rows 0..31  (Unity y 72..103)
  * SW-facing face: columns 0..31, 72 px tall per column, top edge follows the
    lower-left edge of the cap
  * SE-facing face: columns 32..63, 72 px tall per column, top edge follows the
    lower-right edge of the cap
  * the two faces meet in a V whose tip is the pixel pair (31..32, 103), i.e.
    the anchor (32, 0) in Unity's y-up coordinates.

All face functions compute the *lit* (left face) colour; the right face is
derived with palette.darken(), which keeps the two sides consistently shaded.
"""

from __future__ import annotations

import math

from palette import *
from pixelkit import Canvas, rnd, bayer, dither, draw_text, text_width
from iso import (
    TILE_W, TILE_H, WALL_W, WALL_H, WALL_RISE, TILE_ROWS, TILE_SPANS,
    tile_uv, snoise, fbm, wall_face_top,
)

WALL_FUNCS: dict[str, callable] = {}


def block(name):
    def deco(fn):
        WALL_FUNCS[name] = fn
        return fn
    return deco


# --------------------------------------------------------------------------- #
#  local helpers
# --------------------------------------------------------------------------- #
def ramp_lite(val, thresholds, colors, x, y, ox=0, oy=0, band=0.05):
    for i, t in enumerate(thresholds):
        if val < t - band:
            return colors[i]
        if val <= t + band:
            p = (val - (t - band)) / (2 * band)
            return colors[i + 1] if bayer(x, y, ox, oy) < p else colors[i]
    return colors[-1]


def line_px(points):
    out = []
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        n = max(abs(x1 - x0), abs(y1 - y0)) * 2 or 1
        for i in range(n + 1):
            t = i / n
            p = (int(round(x0 + (x1 - x0) * t)), int(round(y0 + (y1 - y0) * t)))
            if not out or out[-1] != p:
                out.append(p)
    return out


def paste_face(cv, face, fn):
    """fn(lx, h) -> colour or None for the lit face; right face is darkened."""
    for lx in range(32):
        gx = lx if face == "L" else 32 + lx
        top = wall_face_top(gx, face)
        for h in range(72):
            c = fn(lx, h)
            if c is None:
                continue
            if face == "R":
                c = darken(c)
            cv.put(gx, top + (71 - h), c)


def face_put(cv, face, lx, h, c, apply_dark=True):
    if not (0 <= lx <= 31 and 0 <= h <= 71):
        return
    gx = lx if face == "L" else 32 + lx
    if face == "R" and apply_dark:
        c = darken(c)
    cv.put(gx, wall_face_top(gx, face) + (71 - h), c)


def face_text(cv, face, lx0, h_top, text, color, shadow=None, scale=1, spacing=1):
    cx = lx0
    for ch in text.upper():
        glyph = None
        from pixelkit import FONT
        glyph = FONT.get(ch, FONT[" "])
        for gy, row in enumerate(glyph):
            for gx, bit in enumerate(row):
                if bit != "#":
                    continue
                for sy in range(scale):
                    for sx in range(scale):
                        lx = cx + gx * scale + sx
                        h = h_top - (gy * scale + sy)
                        if shadow is not None:
                            face_put(cv, face, lx + 1, h - 1, shadow)
                        face_put(cv, face, lx, h, color)
        cx += 3 * scale + spacing
    return cx - spacing


def face_hline(cv, face, h, lx0, lx1, c):
    for lx in range(lx0, lx1 + 1):
        face_put(cv, face, lx, h, c)


def face_vline(cv, face, lx, h0, h1, c):
    for h in range(h0, h1 + 1):
        face_put(cv, face, lx, h, c)


# --------------------------------------------------------------------------- #
#  top caps
# --------------------------------------------------------------------------- #
def cap_gravel(seed):
    def fn(x, y, u, v):
        m = snoise(u * 20 + 0.4, v * 20, seed, 1.0)
        c = ramp_lite(m, (0.40, 0.62), (SLATE_0, SLATE_1, SLATE_2), x, y, seed, seed + 1, band=0.05)
        if rnd(x, y, seed + 3) > 0.86:
            c = CONCRETE_D
        if rnd(x, y, seed + 4) > 0.965:
            c = SNOW_SH
        return c
    return fn


def cap_concrete(seed):
    def fn(x, y, u, v):
        m = snoise(u * 18, v * 18, seed, 1.0)
        c = ramp_lite(m, (0.42, 0.64), (CONCRETE_D, CONCRETE, CONCRETE_HI), x, y, seed, seed + 1, band=0.05)
        if rnd(x, y, seed + 3) > 0.94:
            c = CONCRETE_LT
        # formwork seams
        if abs(u - v) < 0.02 or abs((u + v) % 0.5) < 0.02:
            c = SLATE_2 if bayer(x, y, 1, 2) < 0.5 else CONCRETE_D
        return c
    return fn


def cap_tar(seed):
    def fn(x, y, u, v):
        m = snoise(u * 22, v * 22, seed, 1.0)
        c = ramp_lite(m, (0.40, 0.62), (SLATE_0, SLATE_1, SLATE_2), x, y, seed, seed + 1, band=0.05)
        if rnd(x, y, seed + 3) > 0.80:
            c = CONCRETE_D if rnd(x, y, seed + 4) < 0.6 else METAL_HI
        su = abs(u - 0.5) * 64
        sv = abs(v - 0.5) * 64
        if su < 1.4 or sv < 1.4:
            c = OUTLINE if bayer(x, y, 2, 1) < 0.6 else SLATE_0
        return c
    return fn


def cap_shingle(seed):
    def fn(x, y, u, v):
        rows = 6
        cu = u * rows
        row = math.floor(cu)
        fu = cu - row
        n = rnd(int((v + row * 0.31) * 7), row, seed)
        c = RUST_D if n < 0.34 else (WOOD if n < 0.68 else (RUST if n < 0.86 else WOOD_HI))
        if fu < 0.14:
            c = OUTLINE if bayer(x, y, 1, 1) < 0.6 else RUST_D
        elif fu < 0.26:
            c = dither(x, y, 0.5, c, WOOD_HI)
        return c
    return fn


def draw_cap(cv, seed, base_fn, snow_th, snow_shift=0.0):
    for y in range(TILE_H):
        x0, x1 = TILE_SPANS[y]
        for x in range(x0, x1 + 1):
            u, v = tile_uv(x, y)
            s = fbm(x, y, seed + 9, 7.0, 2) + snow_shift
            if s > snow_th:
                c = _cap_snow_color(x, y, seed, snow_shift)
            elif s > snow_th - 0.06 and bayer(x, y, seed, seed + 2) < (s - (snow_th - 0.06)) / 0.06:
                c = _cap_snow_color(x, y, seed, snow_shift)
            else:
                c = base_fn(x, y, u, v)
            cv.put(x, y, c)
    # rounded snow lip: lit top-left edges, shaded bottom-right edges
    for y in range(TILE_H):
        x0, x1 = TILE_SPANS[y]
        if y < 16:
            for ex in (x0, x0 + 1):
                c = cv.get(ex, y)
                if c[3]:
                    if bayer(ex, y, 1, 1) < 0.72:
                        cv.put(ex, y, SNOW_HI)
                    elif c in (SNOW_DIM, SNOW_MID, SNOW_HI):
                        cv.put(ex, y, SNOW_MID)
            c = cv.get(x1, y)
            if c[3] and c in (SNOW_DIM, SNOW_MID, SNOW_HI):
                cv.put(x1, y, SNOW_MID if y < 13 else SNOW_HI)
            c = cv.get(x1 - 1, y)
            if c[3] and c in (SNOW_SH, SNOW_DIM):
                cv.put(x1 - 1, y, SNOW_DIM if bayer(x1 - 1, y, 2, 1) < 0.6 else SNOW_SH)
        else:
            for ex in (x0, x0 + 1):
                c = cv.get(ex, y)
                if c[3] and c in (SNOW_MID, SNOW_HI, SNOW_DIM):
                    cv.put(ex, y, SNOW_SH if bayer(ex, y, 1, 2) < 0.6 else SNOW_DIM)
            for ex in (x1, x1 - 1):
                c = cv.get(ex, y)
                if c[3] and c in (SNOW_MID, SNOW_HI, SNOW_DIM):
                    cv.put(ex, y, SNOW_SH if bayer(ex, y, 2, 1) < 0.65 else SNOW_DIM)
    # brightest snow crest on the top-left edges of the cap
    for (x, y) in [(30, 1), (29, 1), (28, 2), (26, 3), (24, 4), (22, 5)]:
        if cv.get(x, y)[3] in (SNOW_DIM, SNOW_MID, SNOW_HI):
            cv.put(x, y, SNOW_HI)
    # snowy drips hanging from the lower cap edges onto the faces
    for y in range(20, 32):
        x0, x1 = TILE_SPANS[y]
        for ex, sgn in ((x0, -1), (x1, 1)):
            if ex in (31, 32):
                continue
            c = cv.get(ex, y)
            if c[3] and c in (SNOW_SH, SNOW_DIM, SNOW_MID, SNOW_HI) and rnd(ex, y, seed + 71) > 0.55:
                cv.put(ex - sgn, y + (1 if y > 24 else 0), SNOW_DIM)


def _cap_snow_color(x, y, seed, shift):
    u, v = tile_uv(x, y)
    r = snoise(u * 22 + 0.9, v * 7.0, seed, 1.0)
    b = snoise(u * 5 + 0.2, v * 5.0, seed + 7, 1.0)
    val = 0.5 * r + 0.5 * b + shift + 0.015
    return ramp_lite(val, (0.43, 0.53, 0.63), (SNOW_SH, SNOW_DIM, SNOW_MID, SNOW_HI), x, y, seed, seed + 3, band=0.03)


def finish_block(cv, seed, base_fn, snow_th, snow_shift=0.0):
    # dark silhouette: left/right outer columns and the V-shaped floor line
    for face in ("L", "R"):
        for lx in range(32):
            gx = lx if face == "L" else 32 + lx
            top = wall_face_top(gx, face)
            cv.put(gx, top + 71, OUTLINE)
    for gx, face in ((0, "L"), (63, "R")):
        top = wall_face_top(gx, face)
        for yy in range(top, top + 72):
            cv.put(gx, yy, OUTLINE)
    draw_cap(cv, seed, base_fn, snow_th, snow_shift)
    return cv


# --------------------------------------------------------------------------- #
#  BRICK
# --------------------------------------------------------------------------- #
def _brick_px(lx, h, seed):
    row = h // 6
    off = 7 if row % 2 else 0
    bx = (lx + off) % 14
    fy = h % 6
    if fy == 0:
        return WOOD_D
    if bx == 0:
        return darken(WOOD_D)
    bidx = (lx + off) // 14
    t = rnd(bidx, row, seed)
    if t < 0.30:
        base = RUST
    elif t < 0.56:
        base = RUST_HI
    elif t < 0.76:
        base = RUST_D
    elif t < 0.90:
        base = RED_D
    else:
        base = SLATE_2  # soot-stained brick
    c = base
    if fy == 5:
        c = lighten(base)
    elif fy == 1:
        c = darken(base)
    # worn specks / chipped corners
    r = rnd(lx, h, seed + 11)
    if r > 0.94:
        c = darken(c)
    elif r < 0.04:
        c = lighten(c)
    if rnd(lx, h, seed + 21) > 0.975:
        c = RUST_D
    return c


def _brick_face(seed, variant):
    slope_noise = snoise(0.7, 0.3, seed + 31, 7.0)

    def fn(lx, h):
        c = _brick_px(lx, h, seed)
        # soot / weathering wash from the top and damp at the base
        if h > 64 and snoise(lx * 0.8 + 1.0, 0.0, seed + 41, 6.0) > 0.48:
            c = dither(lx, h, 0.5, c, darken(c))
        if h < 5 and bayer(lx, h, 1, 2) < 0.5:
            c = darken(c)
        # snow drift at the foot of the wall
        sn = snoise(lx * 0.55 + 1.0, 2.0, seed + 51, 6.0)
        drift = 1 + int(max(0.0, sn - 0.32) * 9.0)
        if h < drift:
            c = SNOW_MID if h < drift - 1 else SNOW_DIM
            if h == drift - 1 and bayer(lx, h, 2, 2) < 0.5:
                c = SNOW_HI
        # chipped plaster scar on the lower-left (brick showing through)
        if variant == "b":
            if 2 <= lx <= 9 and 6 <= h <= 22:
                d = ((lx - 5.5) / 4.2) ** 2 + ((h - 14) / 8.5) ** 2
                if d < 1.0 and bayer(lx, h, 1, 3) < 0.92:
                    c = CONCRETE_D if rnd(lx, h, seed + 61) < 0.6 else CONCRETE
                    if lx in (5, 6) and h in (13, 14):
                        c = SLATE_1
            # boarded-up window
            wx0, wx1, wh0, wh1 = 8, 23, 33, 51
            if wx0 - 2 <= lx <= wx1 + 2 and wh0 - 2 <= h <= wh1 + 4:
                # snow on the sill
                if wh1 + 1 <= h <= wh1 + 3 and wx0 - 1 <= lx <= wx1 + 1:
                    c = SNOW_HI if h == wh1 + 3 and bayer(lx, h, 1, 1) < 0.6 else (SNOW_MID if h > wh1 + 1 else SNOW_DIM)
                    return c
                if wx0 - 1 <= lx <= wx1 + 1 and wh0 - 1 <= h <= wh1:
                    on_frame = lx in (wx0 - 1, wx1 + 1) or h in (wh0 - 1, wh1)
                    if on_frame:
                        return WOOD_D if not (lx == wx0 - 1 or h == wh1) else WOOD_HI
                    # dark interior
                    c = NIGHT if bayer(lx, h, 2, 1) < 0.65 else GLASS_D
                    # two rough boards nailed across
                    b1 = 39 + ((lx - wx0) // 6)
                    b2 = 46 - ((lx - wx0) // 7)
                    if b1 - 1 <= h <= b1 + 1 or b2 - 1 <= h <= b2 + 1:
                        c = WOOD_HI if h in (b1 + 1, b2 + 1) else (WOOD if h in (b1, b2) else WOOD_D)
                        if lx in (wx0, wx0 + 1, wx1 - 1, wx1) and h in (b1, b2 - 1):
                            c = METAL_HI
                    # icicles hanging from the top of the frame
                    if h in (wh1 - 1, wh1 - 2) and lx in (10, 11, 15, 19, 20, 22) and bayer(lx, h, 3, 1) < 0.7:
                        c = ICE_HI if h == wh1 - 1 else GLASS_HI
                    return c
        return c

    return fn


@block("wall_brick_a")
def wall_brick_a():
    cv = Canvas(WALL_W, WALL_H)
    fn = _brick_face(301, "a")
    paste_face(cv, "L", fn)
    paste_face(cv, "R", fn)
    return finish_block(cv, 311, cap_gravel(311), 0.27, snow_shift=0.02)


@block("wall_brick_b")
def wall_brick_b():
    cv = Canvas(WALL_W, WALL_H)
    fn = _brick_face(317, "b")
    paste_face(cv, "L", fn)
    paste_face(cv, "R", fn)
    return finish_block(cv, 331, cap_gravel(331), 0.28, snow_shift=0.02)


# --------------------------------------------------------------------------- #
#  CONCRETE
# --------------------------------------------------------------------------- #
def _concrete_face(seed, variant):
    # cracks in (lx, h) coordinates
    cracks = [
        [(6, 70), (8, 61), (7, 55), (11, 47), (10, 40), (14, 33)],
        [(22, 24), (20, 18), (23, 12), (22, 6)],
        [(8, 61), (12, 58), (13, 54)],
    ]
    if variant == "b":
        cracks = [
            [(4, 68), (7, 60), (6, 52), (10, 45), (9, 38)],
            [(24, 30), (21, 24), (24, 18)],
        ]
    crack = {}
    for i, poly in enumerate(cracks):
        for j, (x, y) in enumerate(line_px(poly)):
            if 2 <= x <= 29:
                crack[(x, y)] = j
                crack[(x + 1, y)] = -1 - j
    # erosion patch for variant b (upper right)
    def fn(lx, h):
        m = 0.62 * snoise(lx * 0.55 + 1.0, h * 0.36, seed, 5.0) + 0.38 * snoise(lx * 1.7, h * 1.3, seed + 5, 2.2)
        c = ramp_lite(m, (0.41, 0.57), (CONCRETE_D, CONCRETE, CONCRETE_HI), lx, h, seed, seed + 1, band=0.035)
        n = rnd(lx, h, seed + 7)
        if n > 0.975:
            c = CONCRETE_LT
        elif n < 0.02:
            c = SLATE_2
        # panel seams: vertical centre joint + horizontal lift joint
        if lx == 15:
            c = CONCRETE_D
        elif lx == 16:
            c = CONCRETE_HI
        if h == 36:
            c = SLATE_2
        elif h == 37 and bayer(lx, h, 2, 1) < 0.55:
            c = CONCRETE_HI
        elif h == 35 and bayer(lx, h, 3, 1) < 0.55:
            c = CONCRETE_D
        # form-tie holes
        for (tx, th_) in ((7, 54), (23, 54), (7, 18), (23, 18)):
            if tx <= lx <= tx + 1 and th_ <= h <= th_ + 1:
                c = SLATE_1
            elif lx == tx and h == th_ + 2:
                c = CONCRETE_LT
            elif lx == tx + 2 and h == th_:
                c = CONCRETE_D
        # water stains running down from the cap
        st = snoise(lx * 0.9 + 2.0, 0.0, seed + 41, 5.0)
        if st > 0.50:
            depth = 5 + int((st - 0.50) * 58)
            if h > 68 - depth:
                c = dither(lx, h, 0.55, c, CONCRETE_D if bayer(lx, h, 1, 3) < 0.6 else SLATE_2)
        # soot right under the cap
        if h >= 70 and bayer(lx, h, 2, 2) < 0.5:
            c = SLATE_2
        # damp + dirt at the base
        if h < 6 and bayer(lx, h, 1, 1) < 0.5:
            c = CONCRETE_D
        # cracks
        k = crack.get((lx, h))
        if k is not None:
            c = CONCRETE_HI if k < 0 else SLATE_1
        if variant == "b":
            # exposed aggregate / rebar scar in the broken upper-right corner
            if lx >= 18 and h >= 55:
                if ((lx - 18) / 13.0) ** 2 + ((h - 55) / 17.0) ** 2 < 0.95 and fbm(lx + 9, h * 1.4, seed + 71, 3.0, 2) > 0.48:
                    c = CONCRETE_D if bayer(lx, h, 1, 2) < 0.55 else SLATE_2
                    # exposed rebar rods
                    if h in (61, 67) and 19 <= lx <= 28:
                        c = RUST_HI if h == 61 else RUST
                    if h in (62, 68) and 19 <= lx <= 28 and bayer(lx, h, 2, 1) < 0.3:
                        c = RUST_D
        # snow drift at the foot
        sn = snoise(lx * 0.55 + 3.0, 2.0, seed + 51, 6.0)
        drift = 1 + int(max(0.0, sn - 0.30) * 10.0)
        if h < drift:
            c = SNOW_MID if h < drift - 1 else SNOW_DIM
            if h == drift - 1 and bayer(lx, h, 2, 2) < 0.5:
                c = SNOW_HI
        return c

    return fn


@block("wall_concrete_a")
def wall_concrete_a():
    cv = Canvas(WALL_W, WALL_H)
    fn = _concrete_face(401, "a")
    paste_face(cv, "L", fn)
    paste_face(cv, "R", fn)
    return finish_block(cv, 411, cap_concrete(411), 0.20, snow_shift=0.025)


@block("wall_concrete_b")
def wall_concrete_b():
    cv = Canvas(WALL_W, WALL_H)
    fn = _concrete_face(421, "b")
    paste_face(cv, "L", fn)
    paste_face(cv, "R", fn)
    # hazard band near the base, heavily worn
    for face in ("L", "R"):
        for lx in range(3, 29):
            for h in (10, 11, 12):
                stripe = ((lx + h * 2) // 3) % 2 == 0
                if rnd(lx, h, 900 + h) < 0.20:
                    continue
                face_put(cv, face, lx, h, AMBER_D if stripe else NIGHT)
                if h == 12 and stripe and lx % 3 == 0:
                    face_put(cv, face, lx, h, AMBER)
        # stencilled flat number (scale 2, chipped like faded paint)
        face_text(cv, face, 7, 55, "B2", PLASTER_HI, shadow=SLATE_2, scale=2)
        for lx in range(6, 21):
            for h in range(44, 57):
                gx = lx if face == "L" else 32 + lx
                c = cv.get(gx, wall_face_top(gx, face) + (71 - h))
                if c in (PLASTER_HI, darken(PLASTER_HI)) and rnd(lx, h, 950 + lx) < 0.16:
                    face_put(cv, face, lx, h, CONCRETE if face == "L" else CONCRETE_D)
    return finish_block(cv, 431, cap_concrete(431), 0.23, snow_shift=0.02)


# --------------------------------------------------------------------------- #
#  STORE FRONT (big warm-lit glass panes)
# --------------------------------------------------------------------------- #
def _warm_glass(pu, h, seed, pane_idx):
    lvl = (h - 6) / 46.0
    val = 0.27 + 0.40 * lvl + 0.30 * snoise(pu * 0.55 + pane_idx * 3.1, h * 0.45, seed + 13, 5.0)
    return ramp_lite(val, (0.36, 0.50, 0.64), (WARM_D, WARM, WARM_HI, WARM_GLOW), pu, h, seed + 2, seed + 3, band=0.045)


def _store_face(face, seed, variant):
    # broken pane: right pane on the left face, left pane on the right face
    broken_left_pane = (variant == "b") and (face == "R")

    def fn(lx, h):
        # ---- kick plate + snow drift at the foot ----
        if h <= 3:
            c = METAL_D if h <= 2 else METAL
            if lx % 8 == 3:
                c = METAL_HI if h >= 2 else METAL
            sn = snoise(lx * 0.6, 3.0, seed + 5, 4.0)
            if sn > 0.48 and h <= int(0 + (sn - 0.48) * 8):
                c = SNOW_MID if h >= 1 else SNOW_DIM
                if h >= 2 and bayer(lx, h, 1, 1) < 0.5:
                    c = SNOW_HI
            return c
        # ---- fascia and sign board ----
        if h >= 61:
            if h == 61:
                return AMBER_D
            if h >= 70:
                return SLATE_1 if h == 70 else SLATE_0
            if 8 <= lx <= 23 and 62 <= h <= 69:
                if lx in (8, 23) or h in (62, 69):
                    return SLATE_2 if h in (62, 69) else AMBER_D
                return TEAL_D
            c = SLATE_1 if bayer(lx, h, seed, 2) < 0.6 else SLATE_2
            if h in (63, 68):
                c = SLATE_2
            return c
        # ---- frames ----
        if lx <= 1 or lx >= 30 or lx in (15, 16) or h in (52, 53):
            # centred mullion / transom with a lit inner edge
            if lx in (1, 30) or lx == 16 or h == 52:
                return METAL
            if h == 53 and bayer(lx, h, 1, 2) < 0.5:
                return METAL
            return METAL_D
        # ---- glass panes ----
        left_pane = lx <= 14
        pu = lx - (2 if left_pane else 17)
        pane_idx = 0 if left_pane else 1
        c = _warm_glass(pu, h, seed, pane_idx)
        # hot spots near the top of the pane
        if h > 43 and snoise(pu * 0.9 + pane_idx, h * 0.5, seed + 17, 4.0) > 0.58 and bayer(lx, h, 1, 2) < 0.55:
            c = WARM_CORE if h > 47 else lighten(c)
        # shelf boards seen through the glass
        if h in (20, 21, 34, 35):
            c = WARM_D if h in (20, 34) else RUST_D
            if bayer(lx, h, 2, 1) < 0.35:
                c = AMBER_D
        elif h in (22, 36):
            c = lighten(c)
        else:
            # stocked goods silhouettes
            for (b0, b1) in ((23, 32), (7, 18), (37, 50)):
                if b0 <= h <= b1:
                    bar = (pu + (b0 * 3) // 2) // 3
                    bar_u = bar * 3 + (0 if (b0 % 2 == 0) else 1)
                    hh = rnd(bar, b0, seed + 21)
                    if hh > 0.22:
                        top = b1 - int(1 + hh * (b1 - b0) * 0.55)
                        if h <= top:
                            pal = [RED_D, RED, GREEN, OLIVE, AMBER_D, WOOD_D, PLASTER, CARD, TEAL, RUST, SLATE_2]
                            idx = int(rnd(bar, b0 + 1, seed + 22) * len(pal)) % len(pal)
                            if pu % 3 == 2 and bayer(lx, h, 3, 2) < 0.5:
                                c = darken(c)
                            else:
                                c = pal[idx]
                                if h == top and hh > 0.5:
                                    c = lighten(c)
                                elif pu % 3 == 1 and bayer(lx, h, 2, 2) < 0.35:
                                    c = darken(c)
                    break
        # glass reflections: diagonal cold-warm streaks
        k = (pu * 2 - h) % 23
        if k < 2 and 12 < h < 50 and bayer(lx, h, 1, 1) < 0.62:
            c = WARM_CORE if k == 0 else SNOW_MID
        k2 = (pu * 2 - h - 4) % 37
        if k2 == 0 and 16 < h < 44 and bayer(lx, h, 2, 1) < 0.4:
            c = lighten(c)
        # variant b: one pane smashed in
        if variant == "b" and (left_pane == broken_left_pane):
            jag = 14 + int(13 * snoise(pu * 0.45 + 1.0, 2.0, seed + 31, 3.0))
            if pu < 12 and h < jag:
                edge = (h >= jag - 2) or (pu == 0) or (pu == 11)
                if edge:
                    c = ICE_HI if bayer(lx, h, 2, 2) < 0.45 else GLASS_HI
                else:
                    c = GLASS_D if bayer(lx, h, 1, 3) < 0.65 else NIGHT
                    if h < 4:
                        c = SLATE_2 if bayer(lx, h, 2, 3) < 0.4 else GLASS
                    # two planks nailed across the hole
                    p1 = 8 + pu
                    p2 = 22 - pu
                    if abs(h - p1) <= 1 or abs(h - p2) <= 1:
                        c = WOOD_HI if h == p1 or h == p2 else WOOD
                        if pu in (1, 2, 9, 10) and abs(h - p1) <= 1:
                            c = METAL_HI
                # shards around the break spilling outward
        return c

    return fn


def _store_block(seed, variant):
    cv = Canvas(WALL_W, WALL_H)
    for face in ("L", "R"):
        fn = _store_face(face, seed, variant)
        paste_face(cv, face, fn)
        # glowing "24H" sign on the fascia
        face_text(cv, face, 10, 67, "24H", AMBER_HI, shadow=AMBER_D)
    return cv


@block("wall_store_a")
def wall_store_a():
    cv = _store_block(501, "a")
    return finish_block(cv, 511, cap_tar(511), 0.30, snow_shift=0.02)


@block("wall_store_b")
def wall_store_b():
    cv = _store_block(521, "b")
    # extra snow packed along the lower sill
    for face in ("L", "R"):
        for lx in range(1, 31):
            if snoise(lx * 0.5 + 1.0, 2.0, 521 + 5, 5.0) > 0.52:
                face_put(cv, face, lx, 4, SNOW_DIM)
                if bayer(lx, 4, 1, 1) < 0.5:
                    face_put(cv, face, lx, 5, SNOW_MID)
    return finish_block(cv, 531, cap_tar(531), 0.32, snow_shift=0.015)


# --------------------------------------------------------------------------- #
#  HOME WALLS
# --------------------------------------------------------------------------- #
def _home_a_face(seeds):
    # warm window opening and spill light
    wx0, wx1, wh0, wh1 = 9, 23, 33, 52

    def fn(lx, h):
        # base plaster
        m = 0.55 * snoise(lx * 0.9 + 2.0, h * 0.6, seeds, 3.6) + 0.45 * snoise(lx * 2.3, h * 2.0, seeds + 5, 1.6)
        c = ramp_lite(m, (0.43, 0.61), (PLASTER_D, PLASTER, PLASTER_HI), lx, h, seeds, seeds + 1, band=0.05)
        n = rnd(lx, h, seeds + 7)
        if n > 0.975:
            c = lighten(c)
        elif n < 0.025:
            c = PLASTER_D
        # peeling plaster showing old brick (lower-left)
        if 2 <= lx <= 8 and 7 <= h <= 20:
            d = ((lx - 4.6) / 3.6) ** 2 + ((h - 13) / 7.0) ** 2
            if d < 1.0 and fbm(lx, h, seeds + 61, 2.6, 2) > 0.42:
                c = _brick_px(lx, h, seeds + 62)
                if d > 0.8:
                    c = PLASTER_D
        # warm light spilling out around the window
        dx = max(wx0 - lx, lx - wx1, 0)
        dy = max(wh0 - h, h - wh1, 0)
        if dx + dy <= 3 and dx + dy > 0:
            c = dither(lx, h, 0.35 - (dx + dy) * 0.07, c, AMBER_D if c != PLASTER_D else WARM)
        # timber frame: corner posts and a head beam
        if lx <= 1 or lx >= 30:
            c = WOOD_HI if lx in (1, 30) and bayer(lx, h, 1, 2) < 0.6 else WOOD
            if lx in (0, 31):
                c = WOOD_D
            if h % 9 == 0:
                c = WOOD_D
            return c
        if 59 <= h <= 62:
            c = WOOD_HI if h == 62 else (WOOD if h >= 60 else WOOD_D)
            if (lx + h) % 11 == 0:
                c = WOOD_D
            return c
        # diagonal timber brace on the upper left
        if 2 <= lx <= 8 and h >= 53 and (h - 53) == (lx - 2):
            return WOOD_HI
        if 2 <= lx <= 8 and h >= 54 and (h - 54) == (lx - 2):
            return WOOD_D
        # window frame
        if wx0 <= lx <= wx1 and wh0 <= h <= wh1:
            on_frame = lx in (wx0, wx1) or h in (wh0, wh1)
            mull_ = lx == 16 or h == 43
            if on_frame:
                if h == wh1 or lx == wx0:
                    return WOOD_HI
                return WOOD if (h == wh0 or lx == wx1) else WOOD_D
            if mull_:
                return WOOD_HI if (lx == 16 and h == 43) else WOOD
            # warm lit glass with curtains
            lvl = (h - wh0) / 19.0
            val = 0.42 + 0.38 * lvl + 0.20 * snoise(lx * 1.1, h * 0.7, seeds + 81, 3.0)
            c = ramp_lite(val, (0.40, 0.56, 0.70), (WARM, WARM_HI, WARM_GLOW, WARM_CORE), lx, h, seeds + 3, seeds + 4, band=0.045)
            # curtain folds at both sides
            if lx in (10, 11, 21, 22) and bayer(lx, h, 2, 1) < 0.65:
                c = WARM_D if lx in (10, 22) else WOOD_D
            if h in (34, 35):
                c = WOOD_D if bayer(lx, h, 1, 3) < 0.5 else WARM_D
            return c
        # snow on the window sill
        if 32 <= h <= 34 and wx0 - 1 <= lx <= wx1 + 1:
            return SNOW_HI if h == 34 else (SNOW_MID if h == 33 else SNOW_DIM)
        # icicles under the sill
        if h in (31, 30) and lx in (11, 12, 14, 18, 21) and bayer(lx, h, 3, 2) < 0.65:
            return ICE_HI if h == 31 else GLASS_HI
        # under-cap shadow and base grime
        if h >= 70 and bayer(lx, h, 1, 2) < 0.45:
            c = PLASTER_D
        if h < 5 and bayer(lx, h, 2, 1) < 0.45:
            c = PLASTER_D
        # cracks in the plaster
        for (cx, cy) in [(26, 56), (25, 54), (24, 53), (23, 50), (24, 48), (25, 46), (28, 44)]:
            if (lx, h) == (cx, cy):
                c = PLASTER_D
        # snow drift at the foot of the wall
        sn = snoise(lx * 0.55 + 5.0, 2.0, seeds + 51, 6.0)
        drift = 1 + int(max(0.0, sn - 0.30) * 9.0)
        if h < drift:
            c = SNOW_MID if h < drift - 1 else SNOW_DIM
            if h == drift - 1 and bayer(lx, h, 2, 2) < 0.5:
                c = SNOW_HI
        return c

    return fn


def _home_b_face(seeds):
    wx0, wx1, wh0, wh1 = 11, 21, 34, 50

    def fn(lx, h):
        # horizontal clapboard siding
        row = h // 5
        fy = h % 5
        t = rnd(row, 3, seeds + row)
        if t < 0.30:
            base = WOOD
        elif t < 0.66:
            base = WOOD_HI
        else:
            base = WOOD
        c = base
        g = snoise(lx * 0.35 + 1.0, h * 1.4 + row * 2.1, seeds + row * 7, 3.0)
        if g > 0.64:
            c = WOOD if base == WOOD_HI else WOOD_D
        # board joints
        if (lx + row * 5) % 17 == 0:
            c = WOOD_D
        # shadow under each clapboard + lit top lip
        if fy == 0:
            c = OUTLINE
        elif fy == 1:
            c = WOOD_D
        elif fy == 4:
            c = lighten(c)
        # rain streaks
        if snoise(lx * 0.8 + 3.0, 0.0, seeds + 41, 5.0) > 0.56 and h > 30:
            c = dither(lx, h, 0.4, c, WOOD_D)
        # corner boards
        if lx <= 1 or lx >= 30:
            c = WOOD_D if lx in (0, 31) else WOOD_HI
            if lx in (1, 30) and fy == 0:
                c = WOOD_D
            return c
        # small boarded-up window
        if wx0 - 1 <= lx <= wx1 + 1 and wh0 - 1 <= h <= wh1 + 3:
            if wx0 - 1 <= lx <= wx1 + 1 and wh0 - 1 <= h <= wh1:
                on_frame = lx in (wx0 - 1, wx1 + 1) or h in (wh0 - 1, wh1)
                if on_frame:
                    return WOOD_D if not (h == wh1 or lx == wx0 - 1) else (WOOD_HI if h == wh1 else WOOD)
                # cold dark glass with a faint amber memory of light
                c = GLASS_D if bayer(lx, h, 1, 2) < 0.6 else GLASS
                if lx <= 13 and h >= 46 and bayer(lx, h, 2, 1) < 0.45:
                    c = WARM_D if bayer(lx, h, 1, 3) < 0.6 else WARM
                # glass glint
                if (lx + h) % 7 == 0 and bayer(lx, h, 3, 1) < 0.5:
                    c = GLASS_HI
                # two boards nailed diagonally across
                b1 = 38 + (lx - wx0) // 2
                b2 = 47 - (lx - wx0) // 2
                if b1 <= h <= b1 + 1 or b2 <= h <= b2 + 1:
                    c = WOOD_HI if h in (b1, b2 + 1) else WOOD
                    if lx in (wx0 + 1, wx0 + 2, wx1 - 2, wx1 - 1) and h in (b1, b2 + 1):
                        c = METAL_HI if bayer(lx, h, 1, 1) < 0.5 else METAL_D
                return c
            # snow on the lintel
            return SNOW_HI if h == wh1 + 3 else (SNOW_MID if h == wh1 + 2 else SNOW_DIM)
        # icicles under the snow
        if h in (wh1, wh1 - 1) and lx in (12, 13, 15, 17, 19, 20) and bayer(lx, h, 2, 2) < 0.6:
            return ICE_HI if h == wh1 else GLASS_HI
        # head beam
        if 58 <= h <= 61:
            return WOOD_HI if h == 61 else (WOOD if h >= 59 else WOOD_D)
        # base snow drift
        sn = snoise(lx * 0.55 + 7.0, 2.0, seeds + 51, 6.0)
        drift = 1 + int(max(0.0, sn - 0.28) * 10.0)
        if h < drift:
            c = SNOW_MID if h < drift - 1 else SNOW_DIM
            if h == drift - 1 and bayer(lx, h, 2, 2) < 0.5:
                c = SNOW_HI
        return c

    return fn


@block("wall_home_a")
def wall_home_a():
    cv = Canvas(WALL_W, WALL_H)
    fn = _home_a_face(601)
    paste_face(cv, "L", fn)
    paste_face(cv, "R", fn)
    return finish_block(cv, 611, cap_shingle(611), 0.24, snow_shift=0.02)


@block("wall_home_b")
def wall_home_b():
    cv = Canvas(WALL_W, WALL_H)
    fn = _home_b_face(621)
    paste_face(cv, "L", fn)
    paste_face(cv, "R", fn)
    return finish_block(cv, 631, cap_shingle(631), 0.27, snow_shift=0.02)


# --------------------------------------------------------------------------- #
#  DOORS (same 64x104 block convention)
# --------------------------------------------------------------------------- #
@block("door_store")
def door_store():
    cv = Canvas(WALL_W, WALL_H)

    def make_fn(face):
        def fn(lx, h):
            # threshold snow + kick plate
            if h <= 2:
                sn = snoise(lx * 0.6, 1.0, 701, 5.0)
                if sn > 0.42:
                    return SNOW_MID if h == 2 else SNOW_DIM
                return METAL_D
            if h == 3:
                return METAL
            # fascia with sign box
            if h >= 60:
                if h == 60:
                    return AMBER_D
                if h >= 70:
                    return SLATE_1 if h == 70 else SLATE_0
                if 8 <= lx <= 23 and 61 <= h <= 68:
                    if lx in (8, 23) or h in (61, 68):
                        return SLATE_2 if h in (61, 68) else AMBER_D
                    return TEAL_D
                return SLATE_1 if bayer(lx, h, 703, 2) < 0.6 else SLATE_2
            # stone / tile jambs
            if lx <= 4 or lx >= 27:
                if lx in (4, 27):
                    return METAL_D
                return CONCRETE_D if bayer(lx, h, 704, 1) < 0.55 else SLATE_2
            # door leaf 5..26
            # outer metal frame of the leaf
            if lx in (5, 26) or h in (57, 4):
                return METAL if (lx == 5 or h == 57) else METAL_D
            # central meeting stile
            if lx in (15, 16):
                return METAL_D if lx == 15 else METAL
            # left/right glass panes 7..14 and 17..24, h 8..54
            pu = lx - (7 if lx <= 14 else 17)
            pane = 0 if lx <= 14 else 1
            # lower kick panel
            if h < 8:
                c = METAL_D if bayer(lx, h, 705, 2) < 0.5 else METAL
                return c
            # top rail
            if h > 54:
                return METAL if h == 55 else METAL_D
            c = _warm_glass(pu, h, 707 + pane, pane)
            # horizontal push bar across both leaves
            if h in (27, 28) and 6 <= lx <= 25:
                c = METAL_LT if h == 28 else METAL_HI
                if lx in (6, 25):
                    c = METAL_D
                return c
            if h in (26, 29) and lx in (7, 24):
                return METAL_D
            # small "OPEN" plate / hours sticker on the glass
            if 10 <= lx <= 12 and 42 <= h <= 48:
                if lx in (10, 12) or h in (42, 48):
                    c = AMBER_HI if lx == 10 and h == 48 else AMBER
                else:
                    c = WARM_D
            # glass reflections
            k = (pu * 2 - h) % 17
            if k < 2 and 12 < h < 50 and bayer(lx, h, 1, 1) < 0.55:
                c = WARM_CORE if k == 0 else SNOW_MID
            # wear on the bottom corners
            if h < 12 and lx in (6, 7, 24, 25) and bayer(lx, h, 2, 2) < 0.3:
                c = RUST_D
            return c

        return fn

    for face in ("L", "R"):
        paste_face(cv, face, make_fn(face))
        face_text(cv, face, 10, 66, "24H", AMBER_HI, shadow=AMBER_D)
    return finish_block(cv, 711, cap_tar(711), 0.32, snow_shift=0.02)


@block("door_wood")
def door_wood():
    cv = Canvas(WALL_W, WALL_H)

    def fn(lx, h):
        # stone threshold
        if h <= 3:
            c = CONCRETE if h == 3 else (CONCRETE_D if bayer(lx, h, 801, 1) < 0.5 else SLATE_2)
            sn = snoise(lx * 0.6, 1.0, 803, 5.0)
            if sn > 0.44 and h <= 3:
                c = SNOW_MID if h == 3 else (SNOW_DIM if h == 2 else SLATE_2)
            return c
        # brick surround
        if lx <= 3 or lx >= 28 or h >= 59:
            if 28 <= lx <= 27 and h >= 59:
                pass
            if lx in (3, 28):
                return WOOD_D if lx == 3 else WOOD
            if h >= 59:
                # timber lintel
                if h in (59, 63):
                    return WOOD_D
                if h == 62:
                    return WOOD_HI
                if h in (60, 61):
                    return WOOD
                if h == 64 and bayer(lx, h, 1, 2) < 0.5:
                    return WOOD_D
            return _brick_px(lx, h, 805)
        # door leaf 4..27, h 4..58 inside timber frame 3/28
        if lx in (4, 27) or h == 58:
            return WOOD_D
        if lx in (5, 26) or h == 5:
            return WOOD_HI if (lx == 5 or h == 58) else WOOD
        # planks: 4px wide, vertical grooves
        px = lx - 5
        plank = px // 4
        fx = px % 4
        c = WOOD if plank % 2 else WOOD_HI
        if fx == 0:
            c = WOOD_D
        elif fx == 3 and plank % 2:
            c = WOOD
        # grain
        g = snoise(lx * 1.4 + 1.0, h * 0.28 + plank * 1.7, 807 + plank, 2.2)
        if g > 0.66 and bayer(lx, h, 1, 2) < 0.55:
            c = WOOD_D if plank % 2 else WOOD
        if g < 0.33 and bayer(lx, h, 2, 1) < 0.45:
            c = WOOD_HI
        # small 4-pane window at the top (dim warm interior)
        wx0, wx1, wh0, wh1 = 10, 21, 38, 52
        if wx0 - 1 <= lx <= wx1 + 1 and wh0 - 1 <= h <= wh1 + 1:
            if lx in (wx0 - 1, wx1 + 1) or h in (wh0 - 1, wh1 + 1):
                return WOOD_D if not (lx == wx0 - 1 or h == wh1 + 1) else WOOD_HI
            if lx == 16 or h == 45:
                return WOOD_D
            val = 0.34 + 0.18 * (h - wh0) / 14.0 + 0.22 * snoise(lx * 1.3, h * 0.9, 811, 3.0)
            return ramp_lite(val, (0.36, 0.48, 0.60), (GLASS_D, GLASS, WARM_D, WARM), lx, h, 2, 3, band=0.05)
        # iron strap hinges
        for hh in (13, 14, 46, 47):
            if 6 <= lx <= 20 and h == hh:
                c = METAL_HI if hh in (14, 47) else METAL_D
                if lx in (8, 12, 16, 19) and hh in (14, 47):
                    c = METAL_LT
        # ring handle
        if lx in (21, 22) and 27 <= h <= 31:
            c = METAL_LT if (lx == 21 and h in (29, 30)) else (METAL if h in (28, 31) else METAL_HI)
        if lx == 22 and h == 30:
            c = METAL_D
        # painted number plate above the handle
        if lx in (21, 22, 23) and h == 36:
            c = AMBER_D
        # scuffs + snow drift at the bottom
        if h < 9 and lx in (5, 6, 25, 26) and bayer(lx, h, 2, 2) < 0.3:
            c = WOOD_D
        sn = snoise(lx * 0.55 + 1.0, 2.0, 813, 6.0)
        drift = 4 + int(max(0.0, sn - 0.30) * 9.0)
        if h < drift:
            c = SNOW_MID if h < drift - 1 else SNOW_DIM
            if h == drift - 1 and bayer(lx, h, 2, 2) < 0.5:
                c = SNOW_HI
        return c

    paste_face(cv, "L", fn)
    paste_face(cv, "R", fn)
    return finish_block(cv, 821, cap_shingle(821), 0.27, snow_shift=0.02)


@block("door_metal")
def door_metal():
    cv = Canvas(WALL_W, WALL_H)

    def fn(lx, h):
        # concrete surround + snow at the foot
        if lx <= 3 or lx >= 28 or h >= 60:
            if lx in (3, 28) or h == 60:
                return METAL_D
            m = 0.55 * snoise(lx * 0.9, h * 0.55, 901, 3.5) + 0.45 * snoise(lx * 2.4, h * 2.0, 905, 1.6)
            c = ramp_lite(m, (0.43, 0.61), (CONCRETE_D, CONCRETE, CONCRETE_HI), lx, h, 900, 901, band=0.05)
            if h == 59:
                c = CONCRETE_D
            sn = snoise(lx * 0.55 + 2.0, 2.0, 903, 6.0)
            drift = 1 + int(max(0.0, sn - 0.30) * 10.0)
            if h < drift:
                c = SNOW_MID if h < drift - 1 else SNOW_DIM
            return c
        # door leaf 4..27, h 3..59
        if lx in (4, 27) or h in (3, 59):
            return METAL_D if not (lx == 4 or h == 59) else METAL
        # riveted steel leaf
        riv_x = lx in (6, 8, 23, 25)
        riv_h = h in (5, 8, 25, 34, 43, 55, 57)
        if (riv_x and riv_h) and lx not in (4, 27):
            return METAL_LT if (lx + h) % 2 else METAL_HI
        m = 0.6 * snoise(lx * 1.0, h * 0.45, 907, 3.2) + 0.4 * snoise(lx * 2.4, h * 1.8, 909, 1.6)
        c = ramp_lite(m, (0.40, 0.58), (METAL, METAL_HI, METAL_LT), lx, h, 2, 3, band=0.035)
        # horizontal plate seams with a lit upper edge
        if h in (24, 44):
            c = METAL_D
        elif h in (25, 45) and bayer(lx, h, 1, 2) < 0.6:
            c = METAL_LT
        # diagonal reinforcing brace
        if (h - 5) == (lx - 5) or (h - 6) == (lx - 5):
            c = METAL_HI if (h - 5) == (lx - 5) else METAL_D
        # hazard chevrons along the bottom of the leaf
        if 5 <= h <= 9 and 6 <= lx <= 25:
            stripe = ((lx + (h - 5)) // 3) % 2 == 0
            c = AMBER_D if stripe else NIGHT
            if stripe and lx % 3 == 0:
                c = lighten(AMBER_D)
            if rnd(lx, h, 911) < 0.12:
                c = METAL_D
        # barred inspection window
        if 10 <= lx <= 21 and 46 <= h <= 55:
            if lx in (10, 21) or h in (46, 55):
                return METAL if (lx == 10 or h == 55) else METAL_D
            c = NIGHT if bayer(lx, h, 1, 3) < 0.6 else GLASS_D
            if lx in (12, 14, 16, 18, 20):
                c = METAL_D if lx != 14 else METAL
            if (lx + h) % 9 == 0 and h > 49:
                c = GLASS_HI
            return c
        # lever handle + back plate
        if 19 <= lx <= 23 and 28 <= h <= 34:
            if lx in (19, 23) or h in (28, 34):
                c = METAL_D if h in (28, 34) else METAL
            else:
                c = METAL_HI
            if h in (31, 32) and 20 <= lx <= 25:
                c = METAL_LT if h == 32 else METAL_HI
            if lx == 25 and h == 32:
                c = METAL
            return c
        if h in (30, 31) and lx == 24:
            return METAL_LT
        # rust streaks under rivets and near the base
        if h < 20 and (lx % 7 == 1) and bayer(lx, h, 913, 1) < 0.4:
            c = RUST_D if bayer(lx, h, 2, 2) < 0.6 else RUST
        if h in (3, 4) and bayer(lx, h, 1, 1) < 0.5:
            c = SLATE_1
        # small stencilled label plate
        if 7 <= lx <= 12 and 37 <= h <= 42:
            if lx in (7, 12) or h in (37, 42):
                c = METAL_D
            else:
                c = PLASTER if h == 39 else METAL
        sn = snoise(lx * 0.55 + 4.0, 2.0, 903, 6.0)
        drift = 3 + int(max(0.0, sn - 0.30) * 7.0)
        if h < drift:
            c = SNOW_MID if h < drift - 1 else SNOW_DIM
            if h == drift - 1 and bayer(lx, h, 2, 2) < 0.5:
                c = SNOW_HI
        return c

    paste_face(cv, "L", fn)
    paste_face(cv, "R", fn)
    return finish_block(cv, 921, cap_gravel(921), 0.26, snow_shift=0.025)


# --------------------------------------------------------------------------- #
#  EXTRA FACADES: aged plaster (window / closed shutter) + dark brick pair
# --------------------------------------------------------------------------- #
def _plaster_px(lx, h, seed):
    """Aged pale plaster: broad soft stains, not per-pixel noise."""
    m = 0.70 * snoise(lx * 0.62 + 2.0, h * 0.42, seed, 6.0) + 0.30 * snoise(lx * 1.7, h * 1.3, seed + 5, 3.0)
    return ramp_lite(m, (0.42, 0.60), (PLASTER_D, PLASTER, PLASTER_HI), lx, h, seed, seed + 1, band=0.035)


def _drain_pipe_colour(lx, h, at, seed, width=3):
    """Vertical metal drainpipe with brackets, drawn on a face; None outside the pipe."""
    if at - 1 <= lx <= at + width:
        for bh in (11, 34, 57):
            if h in (bh, bh + 1):
                if lx in (at - 1, at + width):
                    return METAL_D
                return METAL_HI if h == bh + 1 else METAL
        if at <= lx < at + width:
            k = lx - at
            c = (METAL_HI, METAL, METAL_D)[k % 3]
            if h % 9 == 0:
                c = lighten(c)
            # rag / rust around the joints and the foot
            if h < 14 and bayer(lx, h, seed + 1, 2) < 0.42:
                c = RUST_D if bayer(lx, h, 2, 1) < 0.6 else RUST
            return c
    return None


def _plaster_a_face(seed):
    wx0, wx1, wh0, wh1 = 5, 22, 30, 52

    def fn(lx, h):
        c = _plaster_px(lx, h, seed)
        # damp stains running down from the cap
        st = snoise(lx * 0.8 + 5.0, 0.0, seed + 41, 6.0)
        if st > 0.55:
            depth = 6 + int((st - 0.55) * 48)
            if h > 66 - depth and bayer(lx, h, 1, 3) < 0.45:
                c = PLASTER_D if bayer(lx, h, 2, 1) < 0.65 else CONCRETE_D
        # hairline crack
        if (lx, h) in [(26, 66), (25, 64), (25, 62), (24, 61), (23, 59), (24, 57), (23, 55)]:
            c = PLASTER_D
        # fallen plaster exposing old brick, lower-left
        d = ((lx - 6.0) / 4.6) ** 2 + ((h - 12.0) / 7.5) ** 2
        if d < 1.0 and fbm(lx + 3, h * 1.3, seed + 61, 3.0, 2) > 0.42:
            c = _brick_px(lx, h, seed + 62)
            if d > 0.82:
                c = PLASTER_D
        # painted timber lintel over the window
        if wx0 - 1 <= lx <= wx1 + 1 and h in (53, 54):
            c = WOOD_HI if h == 54 else WOOD_D
        # window: aged timber frame, dirty warm glass, curtains
        if wx0 <= lx <= wx1 and wh0 <= h <= wh1:
            on_frame = lx in (wx0, wx1) or h in (wh0, wh1)
            mull = lx in (13, 14) or h in (40, 41)
            if on_frame:
                if h == wh1 or lx == wx0:
                    return WOOD_HI
                return WOOD if h == wh0 or lx == wx1 else WOOD_D
            if mull:
                return WOOD_HI if (h == 41 or lx == 13) else WOOD
            val = 0.34 + 0.26 * (h - wh0) / 22.0 + 0.24 * snoise(lx * 1.1, h * 0.7, seed + 81, 3.5)
            g = ramp_lite(val, (0.36, 0.50, 0.64), (WARM_D, WARM, WARM_HI, WARM_GLOW),
                          lx, h, seed + 3, seed + 4, band=0.045)
            if lx in (6, 7, 20, 21) and bayer(lx, h, 2, 1) < 0.6:
                g = WOOD_D if lx in (6, 21) else PLASTER_D
            if rnd(lx, h, seed + 83) > 0.93:
                g = SLATE_2
            if (lx + h) % 11 == 0 and bayer(lx, h, 1, 2) < 0.45:
                g = SNOW_MID
            return g
        # snow on the sill
        if 28 <= h <= 30 and wx0 - 1 <= lx <= wx1 + 1:
            return SNOW_HI if h == 30 else (SNOW_MID if h == 29 else SNOW_DIM)
        # icicles under the sill
        if h in (29, 28, 27) and lx in (7, 8, 11, 16, 20) and bayer(lx, h, 3, 2) < 0.5:
            return ICE_HI if h == 29 else GLASS_HI
        # under-cap shadow, foot grime, snow drift
        if h >= 70 and bayer(lx, h, 1, 2) < 0.4:
            c = PLASTER_D
        if h < 5 and bayer(lx, h, 2, 1) < 0.45:
            c = PLASTER_D
        sn = snoise(lx * 0.55 + 5.0, 2.0, seed + 51, 6.0)
        drift = 1 + int(max(0.0, sn - 0.30) * 9.0)
        if h < drift:
            c = SNOW_MID if h < drift - 1 else SNOW_DIM
            if h == drift - 1 and bayer(lx, h, 2, 2) < 0.5:
                c = SNOW_HI
        # drainpipe on the right edge, in front of the wall but behind the snow
        pc = _drain_pipe_colour(lx, h, 28, seed + 71)
        if pc is not None and h >= drift:
            c = pc
        return c

    return fn


@block("wall_plaster_a")
def wall_plaster_a():
    cv = Canvas(WALL_W, WALL_H)
    fn = _plaster_a_face(1001)
    paste_face(cv, "L", fn)
    paste_face(cv, "R", fn)
    return finish_block(cv, 1011, cap_gravel(1011), 0.24, snow_shift=0.02)


def _plaster_b_face(seed):
    sx0, sx1, sh0, sh1 = 5, 26, 5, 45      # roller shutter (sh1 = underside of the top housing)
    wx0, wx1, wh0, wh1 = 9, 22, 59, 66     # small high window

    def fn(lx, h):
        c = _plaster_px(lx, h, seed)
        # damp stains / hairline cracks
        if h > 62 and snoise(lx * 0.8 + 2.0, 0.0, seed + 41, 6.0) > 0.52 and bayer(lx, h, 1, 3) < 0.4:
            c = PLASTER_D
        if (lx, h) in [(5, 68), (5, 67), (6, 66), (6, 65), (7, 64), (7, 63)]:
            c = PLASTER_D
        # exposed brick scar beside the shutter (lower right)
        d = ((lx - 27.0) / 3.6) ** 2 + ((h - 13.0) / 7.0) ** 2
        if d < 1.0 and fbm(lx + 5, h * 1.3, seed + 61, 3.0, 2) > 0.44:
            c = _brick_px(lx, h, seed + 62)
            if d > 0.82:
                c = PLASTER_D

        # ---- closed roller shutter ----
        if sx0 - 1 <= lx <= sx1 + 1 and 2 <= h <= sh1 + 4:
            # shutters top housing box (h 45..49)
            if h >= sh1:
                if lx in (sx0 - 1, sx1 + 1) or h == sh1 + 4:
                    return OUTLINE if h == sh1 + 4 else METAL_D
                if h == sh1 + 1:
                    return METAL_HI
                if h == sh1 + 3:
                    return METAL_D
                return METAL
            # side rails
            if lx in (sx0 - 1, sx1 + 1):
                return METAL_D if lx == sx0 - 1 else METAL
            # bottom rubber seal
            if h <= sh0 + 1:
                return OUTLINE if h == sh0 + 1 else METAL_D
            # horizontal slats: 3 px pitch (gap / lit top / body)
            fy = (h - 5) % 3
            if fy == 0:
                g = METAL_D if bayer(lx, h, 1, 2) < 0.7 else OUTLINE
            elif fy == 1:
                g = CONCRETE_HI if bayer(lx, h, 2, 1) < 0.55 else METAL_HI
            else:
                g = METAL if bayer(lx, h, 1, 1) < 0.6 else CONCRETE_D
            # dents and grime streaks
            gx = (lx - 5) / 21.0
            if 0.28 < gx < 0.55 and 16 < h < 30 and snoise(lx * 0.9, h * 0.7, seed + 91, 4.0) > 0.58:
                g = lighten(g) if fy == 2 else g
            if 0.62 < gx < 0.80 and 8 < h < 44 and bayer(lx, h, seed + 93, 2) < 0.5:
                g = darken(g)
            # rust creeping up from the bottom
            if h < 12 and rnd(lx, h, seed + 95) < 0.3:
                g = RUST_D if bayer(lx, h, 1, 3) < 0.65 else RUST
            # padlock + hasp at the bottom centre
            if lx in (14, 15, 16) and h in (7, 8, 9):
                g = METAL_LT if (lx in (14, 16) and h == 9) else (METAL_HI if h == 9 else METAL_D)
            if lx in (14, 16) and h == 8:
                g = OUTLINE
            return g

        # ---- painted fascia strip with the unit number, above the shutter ----
        if 4 <= lx <= 27 and 50 <= h <= 55:
            if h in (50, 55) or lx in (4, 27):
                return WOOD_D if h == 50 else (AMBER_D if h == 55 else WOOD_D)
            c = TEAL_D if bayer(lx, h, 1, 2) < 0.62 else SLATE_1
            if snoise(lx * 0.7 + 3.0, h * 0.9, seed + 97, 4.0) > 0.6 and bayer(lx, h, 2, 1) < 0.4:
                c = SLATE_2
            return c

        # ---- small high window (cold, two panes) ----
        if wx0 - 1 <= lx <= wx1 + 1 and wh0 - 1 <= h <= wh1 + 1:
            if lx in (wx0 - 1, wx1 + 1) or h in (wh0 - 1, wh1 + 1):
                return WOOD_D if not (h == wh1 + 1 or lx == wx0 - 1) else WOOD_HI
            if lx in (15, 16):
                return WOOD_D if lx == 16 else WOOD
            c = GLASS_D if bayer(lx, h, 1, 2) < 0.6 else GLASS
            if (lx + h) % 7 == 0 and bayer(lx, h, 2, 1) < 0.45:
                c = GLASS_HI
            if h in (wh0, wh1 - 1) and bayer(lx, h, 1, 3) < 0.4:
                c = SNOW_DIM
            return c
        # small snow lip on the window sill
        if h == wh0 - 2 and wx0 - 1 <= lx <= wx1 + 1 and bayer(lx, h, 2, 2) < 0.5:
            return SNOW_MID

        # under-cap shadow, foot grime and snow drift
        if h >= 70 and bayer(lx, h, 1, 2) < 0.4:
            c = PLASTER_D
        if h < 5 and bayer(lx, h, 2, 1) < 0.45:
            c = PLASTER_D
        sn = snoise(lx * 0.55 + 5.0, 2.0, seed + 51, 6.0)
        drift = 1 + int(max(0.0, sn - 0.32) * 7.0)
        if h < drift:
            c = SNOW_MID if h < drift - 1 else SNOW_DIM
            if h == drift - 1 and bayer(lx, h, 2, 2) < 0.5:
                c = SNOW_HI
        # drainpipe on the left edge
        pc = _drain_pipe_colour(lx, h, 1, seed + 71, width=3)
        if pc is not None and h >= drift:
            c = pc
        return c

    return fn


@block("wall_plaster_b")
def wall_plaster_b():
    cv = Canvas(WALL_W, WALL_H)
    fn = _plaster_b_face(1201)
    paste_face(cv, "L", fn)
    paste_face(cv, "R", fn)
    # unit number on the painted fascia strip
    for face in ("L", "R"):
        face_text(cv, face, 13, 54, "27", AMBER_HI, shadow=OUTLINE)
    return finish_block(cv, 1211, cap_concrete(1211), 0.23, snow_shift=0.02)


def _brick_px_c(lx, h, seed):
    """Darker, sootier brick for wall_brick_c."""
    row = h // 6
    off = 7 if row % 2 else 0
    bx = (lx + off) % 14
    fy = h % 6
    if fy == 0:
        return OUTLINE if bayer(lx, h, 1, 2) < 0.45 else WOOD_D
    if bx == 0:
        return WOOD_D
    bidx = (lx + off) // 14
    t = rnd(bidx, row, seed)
    if t < 0.30:
        base = RUST_D
    elif t < 0.55:
        base = RED_D
    elif t < 0.80:
        base = RUST
    elif t < 0.92:
        base = WOOD
    else:
        base = SLATE_2
    c = base
    if fy == 5:
        c = lighten(base)
    elif fy == 1:
        c = darken(base)
    r = rnd(lx, h, seed + 11)
    if r > 0.95:
        c = darken(c)
    elif r < 0.035:
        c = lighten(c)
    if rnd(lx, h, seed + 21) > 0.978:
        c = WOOD_D
    return c


def _brick_c_face(seed):
    wins = [(4, 11), (20, 27)]
    wh0, wh1 = 35, 51

    def fn(lx, h):
        c = _brick_px_c(lx, h, seed)
        # soot streaks from the cap and damp at the base
        if h > 64 and snoise(lx * 0.8 + 1.0, 0.0, seed + 41, 6.0) > 0.5:
            c = dither(lx, h, 0.45, c, darken(c))
        if h < 5 and bayer(lx, h, 1, 2) < 0.5:
            c = darken(c)
        # two narrow sash windows (paired, different spacing from wall_brick_b)
        for (w0, w1) in wins:
            if w0 - 1 <= lx <= w1 + 1 and wh0 - 1 <= h <= wh1 + 3:
                # snow on the sill
                if wh1 + 1 <= h <= wh1 + 2 and w0 - 1 <= lx <= w1 + 1:
                    if h == wh1 + 2:
                        return SNOW_HI if bayer(lx, h, 1, 1) < 0.5 else SNOW_MID
                    return SNOW_MID if bayer(lx, h, 2, 1) < 0.75 else SNOW_DIM
                if w0 - 1 <= lx <= w1 + 1 and wh0 - 1 <= h <= wh1:
                    on_frame = lx in (w0 - 1, w1 + 1) or h in (wh0 - 1, wh1)
                    if on_frame:
                        return WOOD_D if not (lx == w0 - 1 or h == wh1) else WOOD_HI
                    # sash bars
                    if lx == (w0 + w1) // 2:
                        return WOOD_D
                    if h == (wh0 + wh1) // 2:
                        return WOOD
                    # cold dark glass with frost in the corners
                    g = GLASS_D if bayer(lx, h, 1, 2) < 0.6 else GLASS
                    if (lx * 2 + h) % 9 == 0 and bayer(lx, h, 2, 1) < 0.5:
                        g = GLASS_HI
                    if lx in (w0, w1 - 1) and bayer(lx, h, 1, 3) < 0.35:
                        g = SNOW_DIM
                    if h == wh1 - 1 and bayer(lx, h, 2, 2) < 0.75:
                        g = ICE_HI
                    return g
        # snow drift at the foot
        sn = snoise(lx * 0.55 + 1.0, 2.0, seed + 51, 6.0)
        drift = 1 + int(max(0.0, sn - 0.30) * 9.0)
        if h < drift:
            c = SNOW_MID if h < drift - 1 else SNOW_DIM
            if h == drift - 1 and bayer(lx, h, 2, 2) < 0.5:
                c = SNOW_HI
        return c

    return fn


@block("wall_brick_c")
def wall_brick_c():
    cv = Canvas(WALL_W, WALL_H)
    fn = _brick_c_face(1401)
    paste_face(cv, "L", fn)
    paste_face(cv, "R", fn)
    return finish_block(cv, 1411, cap_gravel(1411), 0.26, snow_shift=0.02)
