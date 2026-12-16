"""Shared helpers for the isometric prop sprites.

Convention: every prop PNG has its base anchor at the bottom-centre pixel
(anchor = (width // 2, height - 1), i.e. Unity pivot = bottom-centre).  For
cuboid props the anchor is the lowest (south) corner of the footprint diamond.
Ground shadows are hard-pixel, opaque, dithered dark patches (no semi-alpha).
"""

from __future__ import annotations

import math

from palette import *
from pixelkit import Canvas, rnd, bayer, dither, add_outline, iso_box
from iso import snoise, fbm, tile_uv

PROP_FUNCS: dict[str, callable] = {}


def prop(name=None):
    def deco(fn):
        PROP_FUNCS[name or fn.__name__] = fn
        return fn
    return deco


# --------------------------------------------------------------------------- #
#  shadows
# --------------------------------------------------------------------------- #
def shadow_diamond(cv, sx, sy, w, d, grow=3.0, dens=0.62, dx=1.0, dy=0.0, color_a=NIGHT, color_b=SLATE_0):
    """Dithered dark ground shadow matching an iso footprint diamond."""
    w2, d2 = w + 2 * grow, d + 2 * grow
    # keep the south tip roughly where the prop meets the ground, extend to the sides / back
    S = (sx + dx + grow * 0.5, sy + dy)
    E = (S[0] + d2, S[1] - d2 * 0.5)
    W = (S[0] - w2, S[1] - w2 * 0.5)
    N = (S[0] - w2 + d2, S[1] - (w2 + d2) * 0.5)
    pts = [N, E, S, W]
    for y in range(int(min(p[1] for p in pts)), int(max(p[1] for p in pts)) + 1):
        for x in range(int(min(p[0] for p in pts)), int(max(p[0] for p in pts)) + 1):
            if not _in_poly(pts, x + 0.5, y + 0.5):
                continue
            if cv.get(x, y)[3] != 0:
                continue
            # fade near the rim
            bake = bayer(x, y, 1, 1)
            if bake < dens * 0.78:
                cv.put(x, y, color_a if bayer(x, y, 3, 2) < 0.6 else color_b)


def shadow_ellipse(cv, cx, cy, rx, ry, dens=0.6, color_a=NIGHT, color_b=SLATE_0):
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            dx = (x + 0.5 - cx) / rx
            dy = (y + 0.5 - cy) / ry
            r = dx * dx + dy * dy
            if r > 1.0:
                continue
            if cv.get(x, y)[3] != 0:
                continue
            p = dens * (1.0 - 0.55 * r)
            if bayer(x, y, 2, 1) < p:
                cv.put(x, y, color_a if bayer(x, y, 0, 3) < 0.45 else color_b)


def _in_poly(pts, px, py):
    inside = False
    n = len(pts)
    for i in range(n):
        x1, y1 = pts[i]
        x2, y2 = pts[(i + 1) % n]
        if (y1 > py) != (y2 > py):
            xin = x1 + (py - y1) * (x2 - x1) / (y2 - y1)
            if px < xin:
                inside = not inside
    return inside


# --------------------------------------------------------------------------- #
#  iso boxes with faces and top-texturing
# --------------------------------------------------------------------------- #
def box(cv, sx, sy, w, d, h, top, left, right, outline=OUTLINE, shadow=True,
        grow=3.0, dens=0.6, dx=1.0):
    if shadow:
        shadow_diamond(cv, sx, sy, w, d, grow=grow, dens=dens, dx=dx)
    pts = iso_box(cv, sx, sy, w, d, h, top, left, right, outline=None)
    box_ = {
        "sx": sx, "sy": sy, "w": w, "d": d, "h": h,
        "S": pts["base"]["S"], "E": pts["base"]["E"], "W": pts["base"]["W"], "N": pts["base"]["N"],
        "St": pts["top"]["S"], "Et": pts["top"]["E"], "Wt": pts["top"]["W"], "Nt": pts["top"]["N"],
    }
    if outline is not None:
        # dark silhouette: outer left/right edges + the V floor line; top edges get a hard rim
        cv.line(box_["W"][0], box_["W"][1], box_["S"][0], box_["S"][1], outline)
        cv.line(box_["S"][0], box_["S"][1], box_["E"][0], box_["E"][1], outline)
        cv.line(box_["Wt"][0], box_["Wt"][1], box_["S"][0], box_["S"][1] - h, outline)
        cv.line(box_["S"][0], box_["S"][1] - h, box_["Et"][0], box_["Et"][1], outline)
        cv.line(box_["Nt"][0], box_["Nt"][1], box_["Et"][0], box_["Et"][1], outline)
        cv.line(box_["Wt"][0], box_["Wt"][1], box_["Nt"][0], box_["Nt"][1], outline)
        cv.line(box_["W"][0], box_["W"][1], box_["Wt"][0], box_["Wt"][1], outline)
        cv.line(box_["E"][0], box_["E"][1], box_["Et"][0], box_["Et"][1], outline)
    return box_


def face_coords(box_, side, lx, h):
    """(gx, gy) of face-local pixel: side 'L' (SW face, wide w) or 'R' (SE face, wide d)."""
    if side == "L":
        gx = int(round(box_["W"][0] + lx))
        base_y = box_["W"][1] + lx * 0.5
    else:
        gx = int(round(box_["S"][0] + lx))
        base_y = box_["S"][1] - lx * 0.5
    return gx, int(round(base_y)) - h


def paint_face(cv, box_, side, fn, dark=False, h_off=0, lx_off=0, lx1=None, h1=None):
    """Paint a box face.  fn(lx, h) -> colour or None (h = height above base)."""
    width = int(box_["w"] if side == "L" else box_["d"])
    if lx1 is None:
        lx1 = width - 1
    if h1 is None:
        h1 = int(box_["h"]) - 1
    for lx in range(0, lx1 + 1):
        for h in range(0, h1 + 1):
            c = fn(lx, h)
            if c is None:
                continue
            if dark:
                c = darken(c)
            gx, gy = face_coords(box_, side, lx, h)
            cv.put(gx, gy, c)


def put_face(cv, box_, side, lx, h, c, dark=False):
    width = int(box_["w"] if side == "L" else box_["d"])
    if not (0 <= lx < width and 0 <= h < int(box_["h"])):
        return
    if dark:
        c = darken(c)
    gx, gy = face_coords(box_, side, lx, h)
    cv.put(gx, gy, c)


def top_uv(box_, x, y):
    """Bilinear coords on the top parallelogram (u along N->W, v along N->E)."""
    N, W, E = box_["Nt"], box_["Wt"], box_["Et"]
    ax, ay = W[0] - N[0], W[1] - N[1]
    bx, by = E[0] - N[0], E[1] - N[1]
    det = ax * by - ay * bx
    if abs(det) < 1e-9:
        return None
    px, py = x + 0.5 - N[0], y + 0.5 - N[1]
    u = (px * by - py * bx) / det
    v = (ax * py - ay * px) / det
    return u, v


def snow_top(cv, box_, seed, cover=0.72, snow_shift=0.0, edge_highlight=True, base_show=None):
    """Lay dithered snow over the top face of a box; base_show(x, y, u, v) colours gaps."""
    N, W, S, E = box_["Nt"], box_["Wt"], box_["St"], box_["Et"]
    xs = [N[0], W[0], S[0], E[0]]
    ys = [N[1], W[1], S[1], E[1]]
    x0, x1 = int(math.floor(min(xs))) - 1, int(math.ceil(max(xs))) + 1
    y0, y1 = int(math.floor(min(ys))) - 1, int(math.ceil(max(ys))) + 1
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            uv = top_uv(box_, x, y)
            if uv is None:
                continue
            u, v = uv
            if not (0.0 <= u <= 1.0 and 0.0 <= v <= 1.0):
                continue
            if cv.get(x, y)[3] == 0:
                continue
            # snow accumulates toward the back (u,v small) and in noise patches
            h = fbm(x, y, seed, 5.0, 2) + 0.16 * (1.0 - (u + v) * 0.5)
            if h > (1.0 - cover):
                c = _snow_px(x, y, seed)
            elif h > (1.0 - cover) - 0.07 and bayer(x, y, seed, seed + 1) < (h - ((1.0 - cover) - 0.07)) / 0.07:
                c = _snow_px(x, y, seed)
            elif base_show is not None:
                c = base_show(x, y, u, v)
            else:
                continue
            # rim highlights / shadow
            if edge_highlight and (u < 0.08 or v < 0.08) and bayer(x, y, 1, 2) < 0.6:
                c = SNOW_HI if c in (SNOW_DIM, SNOW_MID, SNOW_HI) else c
            if (u > 0.9 or v > 0.9) and c in (SNOW_MID, SNOW_HI) and bayer(x, y, 2, 3) < 0.5:
                c = SNOW_DIM
            cv.put(x, y, c)


def _snow_px(x, y, seed):
    h = fbm(x, y, seed + 13, 5.0, 2)
    b = bayer(x, y, seed + 2, seed + 3)
    if h > 0.60:
        return SNOW_HI if b < (h - 0.60) / 0.14 else SNOW_MID
    if h > 0.48:
        return SNOW_MID if b < (h - 0.48) / 0.12 else SNOW_DIM
    return SNOW_DIM if b < 0.6 else SNOW_SH


def text_on_rect(cv, x, y, text, color, scale=1, shadow=None, spacing=1, skew=0.0):
    from pixelkit import draw_text, text_width
    return draw_text(cv, x, y, text, color, scale=scale, spacing=spacing, shadow=shadow, skew=skew)


def snow_cap_strip(cv, x0, x1, y, seed, thick=2, color_top=SNOW_HI, color_mid=SNOW_MID, color_low=SNOW_DIM):
    """A hard pixel snow cap along a mostly horizontal edge y (top surface line)."""
    for x in range(x0, x1 + 1):
        t = thick + int(round(1.6 * snoise(x * 0.5, 1.0, seed, 5.0) - 0.8))
        t = max(1, t)
        for k in range(t):
            if cv.get(x, y + (thick - 1) - k)[3] or k > 0:
                c = color_top if k == t - 1 else (color_mid if k > 0 else color_low)
                if k == 0 and bayer(x, y + k, 2, 1) < 0.25:
                    continue
                cv.put(x, y + (thick - 1) - k, c)


def icicles(cv, xs, y, length=3, seed=0):
    for i, x in enumerate(xs):
        n = 1 + int(rnd(i, 0, seed) * length)
        for k in range(n):
            c = ICE_HI if k == 0 else (GLASS_HI if k < n - 1 or n <= 2 else ICE)
            if cv.get(x, y + k + 1)[3] == 0:
                cv.put(x, y + k + 1, c)


def wood_plank_face(lx, h, width, h_total, seed, plank_h=6, horizontal=True):
    """Generic plank pattern helper (returns colour) for wooden faces."""
    if horizontal:
        row = h // plank_h
        fy = h % plank_h
        if fy == 0:
            return WOOD_D
        t = rnd(row, 3, seed + row)
        base = WOOD_HI if t < 0.34 else (WOOD if t < 0.72 else WOOD_D)
        c = base
        if fy == plank_h - 1:
            c = lighten(c)
        elif fy == 1:
            c = darken(c)
        g = snoise(lx * 0.4 + 1.0, h * 1.3 + row * 2.0, seed + row * 7, 2.5)
        if g > 0.64:
            c = darken(c)
        elif g < 0.34:
            c = lighten(c)
        return c
    col = lx // plank_h
    fx = lx % plank_h
    if fx == 0:
        return WOOD_D
    t = rnd(col, 3, seed + col)
    base = WOOD_HI if t < 0.34 else (WOOD if t < 0.72 else WOOD_D)
    c = base
    if fx == plank_h - 1:
        c = lighten(c)
    elif fx == 1:
        c = darken(c)
    g = snoise(lx * 1.3 + col * 2.0, h * 0.4 + 1.0, seed + col * 9, 2.6)
    if g > 0.64:
        c = darken(c)
    elif g < 0.34:
        c = lighten(c)
    return c
