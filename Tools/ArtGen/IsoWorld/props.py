"""Interior / container props (crates, shop fittings, furniture, snow piles).

All functions return a Canvas.  Base anchor = bottom-centre pixel.
"""

from __future__ import annotations

import math

from palette import *
from pixelkit import Canvas, rnd, bayer, dither, draw_text, text_width, add_outline
from iso import snoise, fbm, tile_uv
from propkit import (
    prop, shadow_diamond, shadow_ellipse, box, paint_face, put_face, face_coords,
    top_uv, snow_top, text_on_rect, snow_cap_strip, icicles, wood_plank_face,
    _in_poly,
)


def ramp_lite(val, thresholds, colors, x, y, ox=0, oy=0, band=0.05):
    for i, t in enumerate(thresholds):
        if val < t - band:
            return colors[i]
        if val <= t + band:
            p = (val - (t - band)) / (2 * band)
            return colors[i + 1] if bayer(x, y, ox, oy) < p else colors[i]
    return colors[-1]


def face_text(cv, box_, side, lx0, h_top, text, color, shadow=None, scale=1, spacing=1, dark=False):
    cx = lx0
    from pixelkit import FONT
    for ch in text.upper():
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
                            put_face(cv, box_, side, lx + 1, h - 1, shadow, dark=dark)
                        put_face(cv, box_, side, lx, h, color, dark=dark)
        cx += 3 * scale + spacing
    return cx - spacing


# =========================================================================== #
#  CRATES / BOXES / PALLETS
# =========================================================================== #
@prop("prop_crate_a")
def prop_crate_a():
    cv = Canvas(48, 56)
    sx, sy, w, d, h = 24, 53, 22, 22, 22
    b = box(cv, sx, sy, w, d, h, WOOD, WOOD, WOOD_D, grow=3.5, dens=0.6)

    def side_fn(lx, hh, reverse=False):
        # outer batten frame
        if lx <= 1 or lx >= w - 2 or hh <= 1 or hh >= h - 2:
            if hh >= h - 2:
                return WOOD_HI
            if lx == w - 2 or hh == h - 3:
                return WOOD_HI if lx == w - 2 else WOOD
            if lx <= 1 or hh <= 1:
                return WOOD
            return WOOD_D
        # horizontal planks
        row = (hh - 2) // 5
        fy = (hh - 2) % 5
        if fy == 0:
            return WOOD_D
        t = rnd(row, 2, 77)
        c = WOOD_HI if t < 0.34 else (WOOD if t < 0.78 else WOOD_D)
        if fy == 4:
            c = lighten(c)
        elif fy == 1 and bayer(lx, hh, 1, 2) < 0.5:
            c = darken(c)
        g = snoise(lx * 0.5 + 1.0, hh * 1.2 + row * 2.0, 79 + row * 3, 2.4)
        if g > 0.66 and bayer(lx, hh, 2, 1) < 0.5:
            c = darken(c)
        elif g < 0.33 and bayer(lx, hh, 1, 3) < 0.45:
            c = lighten(c)
        # diagonal brace (bottom-left -> top-right, mirrored on the other face)
        span = h - 5
        xx = (lx - 2) if not reverse else (w - 3 - lx)
        target = xx * (span / (w - 5)) + 2
        if abs(hh - target) <= 0.9:
            c = WOOD_HI if abs(hh - target) < 0.35 else WOOD
        # nails in the batten corners
        if lx in (1, w - 2) and hh in (3, h - 4):
            c = METAL_HI if bayer(lx, hh, 1, 1) < 0.6 else METAL
        return c

    paint_face(cv, b, "L", lambda lx, hh: side_fn(lx, hh, reverse=False))
    paint_face(cv, b, "R", lambda lx, hh: side_fn(lx, hh, reverse=True), dark=True)

    # top: planks running along the tile axis + snow
    def top_base(x, y, u, v):
        band = int(v * 4.0)
        if 0.97 < (v * 4.0) % 1.0 or (v * 4.0) % 1.0 < 0.03:
            return WOOD_D
        c = WOOD_HI if band % 2 == 0 else WOOD
        g = snoise(x * 0.5, y * 1.3, 81 + band, 2.2)
        if g > 0.64:
            c = WOOD
        elif g < 0.34:
            c = lighten(c)
        if (u + v) < 0.07:
            c = WOOD_HI
        return c

    snow_top(cv, b, 83, cover=0.56, snow_shift=0.0, base_show=top_base)
    # faded stencil mark on the left face
    face_text(cv, b, "L", 8, 12, "A1", RUST_HI, shadow=WOOD_D)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


@prop("prop_crate_b")
def prop_crate_b():
    cv = Canvas(56, 60)
    sx, sy, w, d, h = 28, 57, 26, 26, 24
    b = box(cv, sx, sy, w, d, h, WOOD, WOOD, WOOD_D, grow=3.5, dens=0.6)

    def side_fn(lx, hh, reverse=False):
        # steel corner brackets
        if (lx <= 1 and hh >= h - 5) or (lx >= w - 2 and hh >= h - 5) or (hh <= 2 and (lx <= 2 or lx >= w - 3)):
            if (lx <= 1 or lx >= w - 2) and hh >= h - 4:
                return METAL if (lx + hh) % 2 else METAL_HI
            return METAL_D
        if lx <= 1 or lx >= w - 2 or hh <= 1 or hh >= h - 2:
            if hh >= h - 2:
                return WOOD_HI
            return WOOD if lx == 1 else WOOD_D
        # vertical planks
        px = lx - 2
        plank = px // 5
        fx = px % 5
        c = WOOD_HI if plank % 2 == 0 else WOOD
        if fx == 0:
            c = WOOD_D
        elif fx == 4 and plank % 2 == 0:
            c = WOOD
        g = snoise(lx * 1.3 + 2.0, hh * 0.45 + plank, 91 + plank * 3, 2.4)
        if g > 0.66 and bayer(lx, hh, 1, 2) < 0.55:
            c = WOOD_D
        elif g < 0.34 and bayer(lx, hh, 2, 1) < 0.45:
            c = lighten(c)
        # faded red stencil bar
        if 8 <= hh <= 10 and 4 <= lx <= w - 5 and rnd(lx, hh, 93) < 0.55:
            c = RED_D if bayer(lx, hh, 2, 2) < 0.6 else RUST_HI
        return c

    paint_face(cv, b, "L", lambda lx, hh: side_fn(lx, hh), dark=False)
    paint_face(cv, b, "R", lambda lx, hh: side_fn(lx, hh, reverse=True), dark=True)

    # tarp draped over the back-right corner, with snow
    def top_base(x, y, u, v):
        if u > 0.42 + 0.12 * snoise(x * 0.4, y * 0.4, 95, 4.0) and v > 0.30:
            c = TEAL if bayer(x, y, 1, 2) < 0.5 else TEAL_D
            if snoise(x * 0.6 + 1.0, y * 0.6, 97, 2.5) > 0.62:
                c = darken(c)
            return c
        band = int(u * 4.0)
        if (u * 4.0) % 1.0 < 0.06:
            return WOOD_D
        return WOOD_HI if band % 2 == 0 else WOOD

    snow_top(cv, b, 99, cover=0.62, snow_shift=0.0, base_show=top_base)
    # tarp hanging down the right face's back edge
    for lx in range(2, d - 2):
        for hh in range(h - 8, h - 2):
            if lx > d * 0.45 and snoise(lx * 0.8, hh * 0.8, 101, 3.0) > 0.42:
                put_face(cv, b, "R", lx, hh, TEAL if bayer(lx, hh, 2, 1) < 0.5 else TEAL_D, dark=True)
    face_text(cv, b, "L", 17, 18, "B7", SNOW_DIM, shadow=WOOD_D)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


@prop("prop_cardboard_box")
def prop_cardboard_box():
    cv = Canvas(46, 46)
    sx, sy, w, d, h = 23, 43, 17, 17, 14
    b = box(cv, sx, sy, w, d, h, CARD, CARD, CARD_D, grow=3.0, dens=0.55, outline=None)

    def side(lx, hh):
        if lx == 0 or hh == h - 1:
            return CARD_HI
        if lx == w - 1 or hh == 0:
            return CARD_D
        c = CARD if bayer(lx, hh, 1, 1) < 0.62 else CARD_HI
        # corrugation hint / damp stains
        g = snoise(lx * 0.7 + 1.0, hh * 0.7, 111, 3.0)
        if g > 0.62:
            c = CARD_D if bayer(lx, hh, 2, 1) < 0.55 else CARD
        if lx < 4 and hh < 5:
            c = CARD_D
        # packing tape down the middle
        if lx in (w // 2 - 1, w // 2) and hh > 4:
            c = CARD_HI
        # printed arrow / this-way-up mark
        if 5 <= lx <= 8 and 4 <= hh <= 7 and (abs(lx - 6.5) <= (hh - 3) * 0.5):
            c = darken(c)
        return c

    paint_face(cv, b, "L", side, dark=False)
    paint_face(cv, b, "R", side, dark=True)
    # dark interior opening on top
    N, W, S, E = b["Nt"], b["Wt"], b["St"], b["Et"]
    cv.fill_poly([N, W, S, E], NIGHT)
    for y in range(int(N[1]), int(S[1]) + 1):
        for x in range(int(N[0]), int(E[0]) + 1):
            uv = top_uv(b, x, y)
            if uv and 0 <= uv[0] <= 1 and 0 <= uv[1] <= 1:
                if bayer(x, y, 2, 3) < 0.4:
                    cv.put(x, y, SLATE_1 if bayer(x, y, 1, 2) < 0.4 else CARD_D)
                elif bayer(x, y, 3, 1) < 0.25:
                    cv.put(x, y, CARD_D)
    # open flaps: left and right folding outwards, back flap standing up
    ax, ay = 5, -4
    # back flap (from N->E edge going up)
    cv.fill_poly([(N[0], N[1] + 1), (E[0] - 1, E[1] + 1), (E[0] - 1, E[1] - 5), (N[0], N[1] - 5)], CARD_D)
    cv.line(N[0], N[1] - 5, E[0] - 1, E[1] - 5, CARD_HI)
    cv.line(N[0], N[1] - 4, E[0] - 1, E[1] - 4, CARD)
    # left flap folding out over the left face
    cv.fill_poly([(W[0], W[1]), (S[0], S[1]), (S[0] - ax, S[1] + ay), (W[0] - ax, W[1] + ay)], CARD_HI)
    cv.poly_outline([(W[0], W[1]), (S[0], S[1]), (S[0] - ax, S[1] + ay), (W[0] - ax, W[1] + ay)], CARD_D)
    cv.line(W[0] - ax + 1, W[1] + ay + 1, S[0] - ax - 1, S[1] + ay - 1, CARD)
    # right flap
    cv.fill_poly([(S[0], S[1]), (E[0], E[1]), (E[0] + ax, E[1] + ay), (S[0] + ax, S[1] + ay)], CARD)
    cv.poly_outline([(S[0], S[1]), (E[0], E[1]), (E[0] + ax, E[1] + ay), (S[0] + ax, S[1] + ay)], CARD_D)
    cv.line(S[0] + 1, S[1] + 1, S[0] + ax - 1, S[1] + ay + 1, CARD_D)
    # snow dusting on the flaps and the rim
    for (x0, y0, x1, y1) in [(int(W[0]) - 4, int(W[1]) - 5, int(S[0]) - 2, int(S[1]) - 7),
                             (int(S[0]) + 2, int(S[1]) - 7, int(E[0]) + 3, int(E[1]) - 5)]:
        for x in range(x0, x1 + 1):
            for y in range(y0, y1 + 1):
                if cv.get(x, y)[3] and rnd(x, y, 117) < 0.34:
                    cv.put(x, y, SNOW_MID if bayer(x, y, 1, 2) < 0.5 else SNOW_DIM)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


@prop("prop_pallet")
def prop_pallet():
    cv = Canvas(64, 40)
    sx, sy, w, d, h = 32, 39, 42, 24, 4
    b = box(cv, sx, sy, w, d, h, WOOD, WOOD, WOOD_D, grow=3.0, dens=0.5)

    def side(lx, hh):
        # stringer board with gaps
        if lx < 3 or lx > w - 4:
            return WOOD_HI if lx < 3 else WOOD
        if 9 < lx < 13 or 28 < lx < 32:
            return OUTLINE if hh <= 1 else SLATE_0
        return WOOD if hh > 1 else WOOD_D

    paint_face(cv, b, "L", side, dark=False)
    paint_face(cv, b, "R", lambda lx, hh: side(lx, hh), dark=True)

    def top_base(x, y, u, v):
        slat = u * 7.0
        idx = int(slat)
        fr = slat - idx
        if fr < 0.26:
            return SLATE_0 if bayer(x, y, 1, 2) < 0.5 else NIGHT
        # broken slat: a chunk missing from slat 4 in the middle
        if idx == 4 and 0.35 < v < 0.75:
            return OUTLINE
        c = WOOD_HI if idx % 2 == 0 else WOOD
        g = snoise(x * 1.4 + idx, y * 0.4, 121 + idx, 2.2)
        if g > 0.64:
            c = WOOD
        elif g < 0.34:
            c = lighten(c)
        if fr < 0.36:
            c = WOOD_D
        if fr > 0.86:
            c = darken(c)
        if v < 0.06 or v > 0.94:
            c = WOOD_D
        # nail heads at both ends of each slat
        if (v < 0.11 or v > 0.89) and fr > 0.5 and fr < 0.7:
            c = METAL_D if (x + y) % 2 else METAL_HI
        return c

    snow_top(cv, b, 123, cover=0.28, snow_shift=0.0, base_show=top_base)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


# =========================================================================== #
#  BEDROLL
# =========================================================================== #
@prop("prop_bedroll")
def prop_bedroll():
    cv = Canvas(56, 40)
    shadow_ellipse(cv, 29, 35, 25, 4.5, dens=0.55)
    # roll body: cylinder lying left-right, right end faces the viewer
    x0, x1 = 12, 42
    ytop, ybot = 19, 36
    for x in range(x0, x1 + 1):
        for y in range(ytop, ybot + 1):
            # cylinder profile: darken toward the top/bottom edges
            ny = (y + 0.5 - (ytop + ybot) / 2) / ((ybot - ytop) / 2)
            if abs(ny) > 1.0:
                continue
            c = OLIVE if ny < 0.15 else GREEN
            if ny < -0.45:
                c = OLIVE_HI if bayer(x, y, 1, 2) < 0.55 else OLIVE
            elif ny > 0.5:
                c = GREEN_D if bayer(x, y, 2, 1) < 0.6 else GREEN
            # blanket weave / ribs across the roll
            if (x + 2) % 7 == 0 and bayer(x, y, 1, 1) < 0.5:
                c = darken(c)
            if (x + 5) % 9 == 0 and ny < -0.2:
                c = lighten(c)
            cv.put(x, y, c)
    # faded red blanket stripe
    for x in range(x0 + 2, x1 - 1):
        for y in (24, 25):
            if cv.get(x, y)[3]:
                cv.put(x, y, RED_D if bayer(x, y, 2, 2) < 0.65 else RED)
        if x % 6 == 0:
            cv.put(x, 25, GREEN)
    # leather straps
    for sx0 in (20, 33):
        for y in range(ytop - 1, ybot + 2):
            for dx in range(2):
                x = sx0 + dx
                ny = (y + 0.5 - (ytop + ybot) / 2) / ((ybot - ytop) / 2)
                if abs(ny) > 1.03:
                    continue
                c = WOOD_HI if dx == 0 else WOOD
                if ny > 0.45:
                    c = WOOD_D if dx == 0 else WOOD
                if ny < -0.55:
                    c = WOOD_LT if dx == 0 else WOOD_HI
                cv.put(x, y, c)
        # buckle
        cv.put(sx0 + 1, 27, METAL_HI); cv.put(sx0 + 1, 28, METAL_HI); cv.put(sx0, 27, METAL); cv.put(sx0 + 1, 26, METAL_LT)
    # rolled spiral at the right end
    cx, cy = 41.5, 27.5
    for rx, ry, col in [(6.0, 8.6, OLIVE_HI), (4.8, 7.2, OLIVE), (3.6, 5.6, GREEN_HI), (2.4, 3.9, GREEN), (1.2, 2.0, GREEN_D)]:
        cv.ellipse_outline(cx, cy, rx, ry, col)
        # shade the lower-right part of each ring
        for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
                d = ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2
                if abs(d - 1.0) < 0.3 and (x > cx + 1 or y > cy + 1) and bayer(x, y, 2, 1) < 0.5:
                    cv.put(x, y, darken(col))
    cv.put(16, 27, GREEN_D); cv.put(15, 28, GREEN_D)
    # snow dusting along the top of the roll
    for x in range(x0 - 1, x1 + 1):
        for y in range(ytop - 2, ytop + 3):
            if cv.get(x, y)[3] and y <= ytop + 1 and rnd(x, y, 131) < 0.5:
                cv.put(x, y, SNOW_MID if y <= ytop else SNOW_DIM)
            elif y == ytop - 2 and rnd(x, y, 133) < 0.3:
                cv.put(x, y, SNOW_DIM)
    add_outline(cv, OUTLINE, alpha_min=200)
    return cv


# =========================================================================== #
#  TRASH CAN
# =========================================================================== #
@prop("prop_trash_can")
def prop_trash_can():
    cv = Canvas(32, 52)
    shadow_ellipse(cv, 17, 46, 12, 4, dens=0.6)
    cx_top, cx_bot, cy_top, cy_bot, rx, ry = 15.5, 15.5, 19, 45, 8.8, 3.8
    # body
    for y in range(int(cy_top - ry), int(cy_bot + ry) + 1):
        for x in range(0, 30):
            # elliptical cylinder silhouette
            if y <= cy_bot:
                dx = abs(x + 0.5 - cx_top) / rx
                if dx > 1.0:
                    continue
                # top/bottom ellipse caps
                if y < cy_top:
                    if ((x + 0.5 - cx_top) / rx) ** 2 + ((y + 0.5 - cy_top) / ry) ** 2 > 1.0:
                        continue
                c = METAL
                if dx < 0.35:
                    c = METAL_HI if dx < 0.22 else METAL
                elif dx > 0.78:
                    c = METAL_D
                if dx > 0.55 and bayer(x, y, 2, 1) < 0.35:
                    c = METAL_D
                # vertical rib shading
                if abs(dx - 0.62) < 0.06:
                    c = darken(c)
                if abs(dx - 0.52) < 0.05:
                    c = lighten(c)
                # horizontal ribs
                if y in (27, 35, 43):
                    c = METAL_D
                elif y in (28, 36, 44) and bayer(x, y, 1, 2) < 0.6:
                    c = METAL_LT
                # rust eating the base
                if y > 39 and rnd(x, y, 141) < 0.34:
                    c = RUST if bayer(x, y, 1, 3) < 0.5 else RUST_D
                if y > 43 and rnd(x, y, 143) < 0.5:
                    c = RUST_D
                cv.put(x, y, c)
    # open top (dark) and rim
    cv.fill_ellipse(cx_top, cy_top, rx, ry, METAL_HI)
    cv.ellipse_outline(cx_top, cy_top, rx, ry, METAL_D)
    cv.fill_ellipse(cx_top, cy_top + 0.7, rx - 1.6, ry - 1.0, OUTLINE)
    cv.fill_ellipse(cx_top - 1, cy_top + 1.2, rx - 3.2, ry - 1.8, SLATE_0)
    # lid, knocked askew and resting on the rim
    lx, ly = 15.5, 13.0
    cv.fill_ellipse(lx, ly, 10.4, 4.4, METAL_D)
    cv.fill_ellipse(lx, ly - 1.0, 9.8, 3.8, METAL)
    cv.fill_ellipse(lx - 0.8, ly - 1.8, 8.0, 2.8, METAL_HI)
    cv.fill_ellipse(lx - 1.6, ly - 2.2, 5.2, 1.7, METAL_LT)
    # lid handle
    lyi = int(ly)
    cv.fill_rect(14, lyi - 7, 17, lyi - 4, METAL_D)
    cv.fill_rect(15, lyi - 7, 16, lyi - 5, METAL_HI)
    cv.put(15, lyi - 6, METAL_D)
    # snow heaped on the lid
    for x in range(7, 26):
        for y in range(lyi - 7, lyi + 1):
            if cv.get(x, y)[3] and rnd(x, y, 147) < 0.45 and not (x in range(14, 19) and y < ly - 2):
                c = SNOW_MID if y < ly - 3 else SNOW_DIM
                if y < ly - 5 and bayer(x, y, 2, 1) < 0.5:
                    c = SNOW_HI
                cv.put(x, y, c)
    # snow at the foot
    for x in range(7, 26):
        if rnd(x, 1, 149) < 0.55:
            cv.put(x, 46, SNOW_DIM)
            if rnd(x, 2, 149) < 0.3:
                cv.put(x + 1, 45, SNOW_MID)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


# =========================================================================== #
#  SNOW PILES
# =========================================================================== #
def _dome(cv, cx, base_y, rx, hmax, seed, clips=None):
    """A shoveled snow mound: height-field shaded dome with dithered ramp."""
    for x in range(int(cx - rx), int(cx + rx) + 1):
        t = (x + 0.5 - cx) / rx
        if abs(t) >= 1.0:
            continue
        top = base_y - hmax * (1 - t * t) ** 0.62
        for y in range(int(top), base_y + 3):
            if y > base_y + 2:
                continue
            # only the upper hump + a thin base skirt
            yy = y + 0.5
            dy = (base_y - yy)
            # illumination ~ height + light from upper-left
            rel = (base_y - y) / hmax
            light = 0.55 * rel + 0.28 * (-t) + 0.16 * (1.0 - (y - top) / max(1.0, base_y - top)) + 0.20 * (fbm(x, y, seed, 5.0, 2) - 0.5)
            c = ramp_lite(light + 0.28, (0.34, 0.50, 0.66), (SNOW_SH, SNOW_DIM, SNOW_MID, SNOW_HI), x, y, seed, seed + 1, band=0.055)
            cv.put(x, y, c)
    # soft edge highlight along the upper-left contour
    for x in range(int(cx - rx * 0.86), int(cx - rx * 0.05)):
        t = (x + 0.5 - cx) / rx
        top = int(round(base_y - hmax * (1 - t * t) ** 0.62))
        if cv.get(x, top)[3] and bayer(x, top, 2, 1) < 0.6:
            cv.put(x, top, SNOW_HI)


@prop("prop_snowbank_a")
def prop_snowbank_a():
    cv = Canvas(64, 40)
    shadow_ellipse(cv, 35, 34, 28, 5, dens=0.4, color_a=SLATE_1, color_b=SLATE_2)
    _dome(cv, 31, 35, 28, 22, 151)
    # a second small lump and a buried twig
    _dome(cv, 47, 36, 12, 9, 153)
    for (x, y) in [(16, 24), (17, 23), (18, 22), (18, 21), (19, 20), (48, 28), (49, 27), (50, 26), (50, 25)]:
        if cv.get(x, y)[3]:
            cv.put(x, y, WOOD if (x + y) % 2 else WOOD_D)
    # sparkle
    for (x, y) in [(24, 18), (28, 16), (38, 24), (44, 27)]:
        if cv.get(x, y)[3]:
            cv.put(x, y, SNOW_HI)
    return cv


@prop("prop_snowbank_b")
def prop_snowbank_b():
    cv = Canvas(80, 44)
    shadow_ellipse(cv, 42, 38, 36, 5, dens=0.4, color_a=SLATE_1, color_b=SLATE_2)
    _dome(cv, 28, 39, 25, 24, 161)
    _dome(cv, 56, 39, 19, 16, 163)
    # an exposed piece of curb / pipe through the drift
    cv.fill_rect(46, 35, 60, 37, CONCRETE_D)
    cv.fill_rect(46, 34, 60, 34, CONCRETE_HI)
    cv.fill_rect(46, 38, 60, 38, SLATE_1)
    for x in (46, 60):
        cv.hline(x, x + 1, 33, SNOW_MID)
    # snow drifting over the curb
    for x in range(43, 64):
        for y in range(30, 38):
            if rnd(x, y, 167) < 0.28:
                cv.put(x, y, SNOW_MID if bayer(x, y, 1, 2) < 0.5 else SNOW_DIM)
    # footprints leading away (small dark dents at the lower left)
    for (x, y) in [(9, 36), (15, 39), (20, 35)]:
        if cv.get(x, y)[3]:
            cv.put(x, y, SNOW_SH)
            cv.put(x + 1, y, SNOW_SH)
    for (x, y) in [(26, 14), (33, 22), (52, 26), (63, 30)]:
        if cv.get(x, y)[3]:
            cv.put(x, y, SNOW_HI)
    return cv


# =========================================================================== #
#  ICE PATCH (ground overlay)
# =========================================================================== #
@prop("prop_ice_patch")
def prop_ice_patch():
    cv = Canvas(64, 34)
    cx, cy, rx, ry = 32, 17, 28, 12.5
    mask = set()
    for y in range(34):
        for x in range(64):
            dx = (x + 0.5 - cx) / rx
            dy = (y + 0.5 - cy) / ry
            wob = (fbm(x, y, 171, 8.0, 2) - 0.5) * 0.34
            if dx * dx + dy * dy <= 1.0 + wob:
                mask.add((x, y))
    for (x, y) in mask:
        h = snoise(x * 0.16 + y * 0.05, y * 0.2 - x * 0.03, 173, 1.0)
        c = ramp_lite(h, (0.42, 0.60), (ICE_D, ICE, ICE_HI), x, y, 1, 3, band=0.045)
        if h < 0.33 and bayer(x, y, 2, 1) < 0.5:
            c = SLATE_2
        if h > 0.72 and bayer(x, y, 1, 2) < 0.4:
            c = SNOW_MID
        # rim: frosty on top-left, wet dark on bottom-right
        if (x, y) not in mask or (x, y - 1) not in mask or (x - 1, y) not in mask:
            if y < cy:
                c = SNOW_MID if bayer(x, y, 2, 2) < 0.55 else SNOW_DIM
            else:
                c = SNOW_SH if bayer(x, y, 1, 1) < 0.5 else SLATE_2
        cv.put(x, y, c)
    # frost crumbs outside the puddle
    for i in range(26):
        ang = i * 0.8
        x = int(cx + math.cos(ang) * (rx + 2 + (i % 3)))
        y = int(cy + math.sin(ang) * (ry + 1 + (i % 2)))
        if 0 <= x < 64 and 0 <= y < 34 and (x, y) not in mask:
            cv.put(x, y, SNOW_DIM if i % 2 else SNOW_SH)
    # sharp cracks
    cracks = [
        [(14, 13), (21, 15), (25, 20), (31, 17), (37, 19), (44, 15), (51, 14)],
        [(31, 17), (34, 11), (38, 8)],
        [(25, 20), (22, 25)],
    ]
    for line_ in cracks:
        for (x0, y0), (x1, y1) in zip(line_, line_[1:]):
            steps = max(abs(x1 - x0), abs(y1 - y0))
            for i in range(steps + 1):
                xx = int(round(x0 + (x1 - x0) * i / steps))
                yy = int(round(y0 + (y1 - y0) * i / steps))
                if (xx, yy) in mask:
                    cv.put(xx, yy, SNOW_HI if (i + xx + yy) % 4 else SNOW_DIM)
    for (x, y) in [(22, 14), (36, 16), (45, 20), (28, 22), (18, 18)]:
        if (x, y) in mask:
            cv.put(x, y, SNOW_HI)
    return cv


# =========================================================================== #
#  PAPER NOTE
# =========================================================================== #
@prop("prop_paper_note")
def prop_paper_note():
    cv = Canvas(20, 16)
    shadow_ellipse(cv, 10, 12.5, 6.5, 2.0, dens=0.55)
    # crumpled sheet in fake perspective
    pts = [(4, 6), (13, 4), (16, 9), (12, 13), (6, 13), (3, 10)]
    cv.fill_poly(pts, SNOW_DIM)
    cv.fill_poly([(5, 6), (12, 5), (14, 8), (11, 11), (6, 11)], SNOW_MID)
    # fold highlight and crease shadow
    cv.line(5, 6, 12, 5, SNOW_HI)
    cv.line(11, 6, 13, 8, PLASTER)
    cv.line(5, 11, 11, 11, SNOW_SH)
    cv.line(12, 5, 16, 9, SNOW_HI)
    # handwritten scribbles
    for (x, y) in [(6, 8), (7, 8), (9, 8), (10, 8), (6, 9), (7, 9), (12, 8), (13, 7), (7, 10), (8, 10), (10, 10)]:
        cv.put(x, y, SLATE_2)
    cv.put(9, 9, RED_D)
    # snow crumb at the edge
    cv.put(15, 12, SNOW_MID); cv.put(16, 12, SNOW_DIM)
    return cv


# =========================================================================== #
#  STORE SHELVES
# =========================================================================== #
def _stock_zone(cv, b, seed, stocked=True):
    """Stock rows on the SE face of the shelf; lit back panel + products."""
    shelves = [(4, 6), (18, 20), (32, 34), (46, 48)]
    zones = [(7, 17), (21, 31), (35, 45), (49, 54)]
    # back interior: cold metal with a warm glow from the shelf strips
    for (z0, z1) in zones:
        for lx in range(2, 22):
            for h in range(z0, z1 + 1):
                lvl = (h - z0) / max(1, z1 - z0)
                val = 0.34 + 0.30 * lvl + 0.20 * snoise(lx * 0.5 + z0, h * 0.5, seed + 3, 4.0)
                c = ramp_lite(val, (0.36, 0.52), (SLATE_0, SLATE_1, SLATE_2), lx, h, seed, seed + 1, band=0.04)
                if h == z0 and RNDC(lx, h, seed) < 0.65:
                    c = AMBER_D if bayer(lx, h, 1, 2) < 0.6 else WARM_D
                put_face(cv, b, "R", lx, h, c, dark=False)
    # shelf boards
    for (s0, s1) in shelves:
        for lx in range(1, 23):
            for h in range(s0, s1 + 1):
                if h == s1:
                    c = METAL_HI if bayer(lx, h, 1, 1) < 0.7 else METAL
                elif h == s0:
                    c = METAL_D
                else:
                    c = METAL
                # warm light strip under each shelf
                if h == s0 - 1 and 2 <= lx <= 21:
                    c = AMBER_HI if bayer(lx, h, 2, 1) < 0.55 else AMBER
                if h == s1 and bayer(lx, h, 2, 2) < 0.2:
                    c = AMBER_D
                put_face(cv, b, "R", lx, h, c)
    # top board
    for lx in range(0, 24):
        put_face(cv, b, "R", lx, 55, METAL_HI if lx not in (0, 23) else METAL)
    # side frame posts
    for lx in (0, 1, 22, 23):
        for h in range(0, 56):
            c = METAL_D if lx in (0, 23) else METAL
            if lx in (1, 22) and h % 14 == 3:
                c = METAL_HI
            put_face(cv, b, "R", lx, h, c, dark=True)
    # products
    palette_items = [RED_D, RED, AMBER, AMBER_HI, GREEN, OLIVE, PLASTER, PLASTER, CARD, CARD_HI, TEAL, WOOD_HI, SNOW_DIM, RUST]
    for zi, (z0, z1) in enumerate(zones):
        for lx in range(2, 22):
            bar = (lx - 2) // 3
            bx = (lx - 2) % 3
            n = rnd(bar, z0, seed + 11)
            if not stocked:
                if n < 0.74:
                    continue
                max_h = 2 + int(rnd(bar, z0 + 1, seed + 13) * 4)
            else:
                if n < 0.10:
                    continue
                max_h = 4 + int(rnd(bar, z0 + 1, seed + 13) * (z1 - z0 - 4))
            pal = palette_items[int(rnd(bar, z0 + 2, seed + 15) * len(palette_items)) % len(palette_items)]
            for h in range(z0, z0 + max_h + 1):
                if h > z1:
                    break
                c = pal
                top = z0 + max_h
                # bottle necks on tall items in the stocked shelf
                if stocked and max_h >= 8 and h >= top - 1 and bx != 1:
                    continue
                if h == top:
                    c = lighten(c)
                elif bx == 0:
                    c = lighten(c) if bayer(lx, h, 1, 2) < 0.6 else c
                elif bx == 2:
                    c = darken(c)
                # label stripe
                if max_h >= 4 and h == z0 + max_h // 2 and bx == 1:
                    c = lighten(c) if bayer(lx, h, 2, 1) < 0.55 else darken(c)
                if not stocked and bayer(lx, h, 2, 2) < 0.3:
                    c = darken(c)
                put_face(cv, b, "R", lx, h, c)
    # a single knocked-over can / debris for the empty shelf
    if not stocked:
        for (lx, h) in [(9, 22), (10, 22), (11, 22), (8, 22), (9, 23), (10, 23)]:
            put_face(cv, b, "R", lx, h, CARD_HI if (lx + h) % 2 else RED_D)
        for (lx, h) in [(17, 36), (18, 36), (18, 37)]:
            put_face(cv, b, "R", lx, h, SNOW_DIM)
        # cobwebs in the top-left corner
        for (lx, h) in [(2, 54), (3, 54), (4, 54), (2, 53), (3, 53), (2, 52), (3, 52), (2, 51)]:
            put_face(cv, b, "R", lx, h, SNOW_SH, dark=False)


def RNDC(x, y, seed):
    return rnd(x, y, seed)


def _shelf_common(name, stocked):
    cv = Canvas(72, 92)
    sx, sy, w, d, h = 36, 91, 28, 24, 56
    seed = 181 if stocked else 191
    b = box(cv, sx, sy, w, d, h, SLATE_2, SLATE_2, SLATE_1, grow=4.0, dens=0.6)
    # SW end panel: painted metal with a faded sale poster
    def side_fn(lx, hh):
        if lx <= 1 or lx >= w - 2 or hh <= 1 or hh >= h - 2:
            if hh >= h - 2:
                return SLATE_3
            if lx == 1:
                return SLATE_3
            return SLATE_1
        c = SLATE_2 if bayer(lx, hh, 1, 1) < 0.55 else SLATE_3
        # vertical ribs
        if lx in (6, 13, 20):
            c = SLATE_1 if bayer(lx, hh, 1, 2) < 0.6 else SLATE_2
        elif lx in (7, 14, 21):
            c = lighten(c) if bayer(lx, hh, 2, 1) < 0.4 else c
        # rust creeping from the bottom
        if hh < 7 and rnd(lx, hh, seed + 31) < 0.35:
            c = RUST_D if bayer(lx, hh, 2, 2) < 0.55 else RUST
        return c

    paint_face(cv, b, "L", side_fn)
    # poster
    px0, px1, ph0, ph1 = 6, 21, 22, 43
    for lx in range(px0, px1 + 1):
        for hh in range(ph0, ph1 + 1):
            edge = lx in (px0, px1) or hh in (ph0, ph1)
            if stocked:
                if edge:
                    c = PLASTER_D
                elif hh >= ph1 - 4:
                    c = RED_D
                else:
                    c = PLASTER if bayer(lx, hh, 1, 2) < 0.62 else PLASTER_HI
                    # price blocks / product blobs on the poster
                    if hh in (40, 41) and bayer(lx, hh, 2, 1) < 0.55:
                        c = RED
                    if hh in (ph0 + 2, ph0 + 3, ph0 + 4) and (lx + hh) % 3 == 0:
                        c = SLATE_2
                # torn corner
                if lx > px1 - 4 and hh < ph0 + 4 and (lx - (px1 - 4)) + (hh - ph0) > 4:
                    c = side_fn(lx, hh)
            else:
                # mostly ripped away, only scraps remain
                if (lx < px0 + 5 and hh > ph0 + 4) or (lx > px1 - 4 and hh > ph1 - 6):
                    c = PLASTER_D if bayer(lx, hh, 1, 1) < 0.6 else CARD
                else:
                    continue
            put_face(cv, b, "L", lx, hh, c, dark=False)
    # top: dusty top panel with snow only when stocked (shop gets cold at night)
    def top_base(x, y, u, v):
        c = SLATE_2 if bayer(x, y, 1, 2) < 0.5 else SLATE_3
        g = fbm(x, y, 197, 6.0, 2)
        if g > 0.6:
            c = SLATE_1
        if u < 0.08 or v < 0.08:
            c = SLATE_3
        return c

    snow_top(cv, b, 199 if stocked else 201, cover=0.34 if stocked else 0.10, snow_shift=0.0, base_show=top_base)
    _stock_zone(cv, b, seed, stocked=stocked)
    # bottom frame & kick
    for lx in range(0, 24):
        put_face(cv, b, "R", lx, 0, NIGHT)
        put_face(cv, b, "R", lx, 1, METAL_D)
        put_face(cv, b, "R", lx, 2, METAL_D if bayer(lx, 2, 1, 2) < 0.6 else METAL)
        put_face(cv, b, "R", lx, 3, METAL)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


@prop("prop_shelf_stocked")
def prop_shelf_stocked():
    return _shelf_common("prop_shelf_stocked", True)


@prop("prop_shelf_empty")
def prop_shelf_empty():
    return _shelf_common("prop_shelf_empty", False)


# =========================================================================== #
#  FRIDGE
# =========================================================================== #
@prop("prop_fridge")
def prop_fridge():
    cv = Canvas(60, 92)
    sx, sy, w, d, h = 30, 91, 28, 20, 64
    b = box(cv, sx, sy, w, d, h, SLATE_2, SLATE_2, SLATE_1, grow=4.0, dens=0.6)

    def front(lx, hh):
        # kick plate / snow at the foot
        if hh <= 4:
            c = METAL_D if hh < 3 else METAL
            sn = snoise(lx * 0.6, 2.0, 211, 4.0)
            if sn > 0.5 and hh <= int((sn - 0.5) * 8):
                c = SNOW_MID if hh > 0 else SNOW_DIM
            return c
        # header fascia
        if hh >= 56:
            if hh == 56:
                return AMBER_D
            if hh in (57, 62, 63) and 2 <= lx <= 25:
                return TEAL_D
            return SLATE_1 if bayer(lx, hh, 1, 2) < 0.6 else SLATE_2
        # frame
        if lx <= 2 or lx >= 25 or hh in (4, 5, 55):
            if lx in (2, 25):
                return METAL
            return METAL_D
        # glass interior
        lvl = (hh - 6) / 48.0
        val = 0.30 + 0.42 * lvl + 0.20 * snoise(lx * 0.6 + 1.0, hh * 0.42, 213, 4.5)
        c = ramp_lite(val, (0.36, 0.50, 0.64), (WARM_D, WARM, WARM_HI, WARM_GLOW), lx, hh, 2, 3, band=0.045)
        # shelves
        if hh in (15, 16, 29, 30, 43, 44):
            c = WARM_D if hh in (15, 29, 43) else RUST_D
        # products: rows of bottles/cans
        zones = [(17, 28), (31, 42), (45, 54), (6, 14)]
        for (z0, z1) in zones:
            if z0 <= hh <= z1:
                bar = (lx - 3) // 3
                bx = (lx - 3) % 3
                n = rnd(bar, z0, 215)
                if n < 0.16:
                    break
                max_h = 3 + int(rnd(bar, z0 + 1, 217) * (z1 - z0 - 3))
                top = z0 + max_h
                if hh > top:
                    break
                if max_h >= 7 and hh >= top - 1 and bx != 1:
                    break
                pal = [RED_D, RED, GREEN, TEAL_D, WOOD_D, CARD_D, SLATE_1, WOOD, RUST, PLASTER_D, RED_HI, CARD]
                c = pal[int(rnd(bar, z0 + 2, 219) * len(pal)) % len(pal)]
                if hh == top:
                    c = lighten(c) if bayer(lx, hh, 2, 1) < 0.7 else c
                elif bx == 2:
                    c = darken(c)
                elif bx == 0 and bayer(lx, hh, 1, 2) < 0.45:
                    c = lighten(c)
                # bright label band
                if max_h >= 4 and hh == z0 + max_h // 2 and bx == 1:
                    c = AMBER_HI if bayer(lx, hh, 1, 1) < 0.5 else lighten(c)
                break
        # glass reflections
        k = (lx * 2 - hh) % 29
        if k < 2 and 12 < hh < 52 and bayer(lx, hh, 1, 1) < 0.6:
            c = FIRE if k == 0 else SNOW_MID
        k2 = (lx * 2 - hh - 5) % 41
        if k2 == 0 and 20 < hh < 46 and bayer(lx, hh, 2, 1) < 0.4:
            c = lighten(c)
        # frost creeping in from the bottom corners
        if hh < 10 and (lx < 7 or lx > 20) and rnd(lx, hh, 221) < 0.34:
            c = ICE_HI if bayer(lx, hh, 2, 2) < 0.4 else SNOW_DIM
        # handle (vertical bar on the right frame edge)
        if lx in (25, 26) and 20 <= hh <= 42:
            c = METAL_LT if lx == 25 else METAL_HI
            if hh in (20, 42):
                c = METAL_D
            if lx == 26 and hh in (21, 41):
                c = METAL
            return c
        return c

    paint_face(cv, b, "L", front)
    # header sign text COLD
    face_text(cv, b, "L", 6, 61, "COLD", AMBER_HI, shadow=AMBER_D)

    def side(lx, hh):
        # metal side with vents
        c = METAL if bayer(lx, hh, 1, 2) < 0.55 else METAL_HI
        g = snoise(lx * 0.7 + 2.0, hh * 0.5, 223, 3.0)
        if g > 0.62:
            c = METAL_D if bayer(lx, hh, 2, 1) < 0.5 else METAL
        # frame edges
        if lx <= 0 or lx >= d - 1 or hh <= 1 or hh >= h - 2:
            c = METAL_D if (lx == 0 or hh <= 1 or hh >= h - 2) else METAL_HI
        # vents top and bottom
        if 46 <= hh <= 54 and 3 <= lx <= d - 4 and (hh % 2 == 0):
            c = NIGHT if bayer(lx, hh, 1, 1) < 0.65 else METAL_D
        if 6 <= hh <= 12 and 3 <= lx <= d - 4 and (hh % 2 == 0):
            c = NIGHT if bayer(lx, hh, 2, 2) < 0.65 else METAL_D
        # rust drips
        if hh < 10 and rnd(lx, hh, 227) < 0.24:
            c = RUST_D if bayer(lx, hh, 1, 3) < 0.6 else RUST
        if hh < 4 and snoise(lx * 0.6, 2.0, 229, 4.0) > 0.5:
            c = SNOW_DIM if hh < 2 else SNOW_MID
        return c

    paint_face(cv, b, "R", side, dark=True)

    def top_base(x, y, u, v):
        c = SLATE_2 if bayer(x, y, 1, 2) < 0.5 else SLATE_3
        if fbm(x, y, 231, 5.0, 2) > 0.62:
            c = SLATE_1
        if u < 0.07 or v < 0.07:
            c = SLATE_3
        return c

    snow_top(cv, b, 233, cover=0.62, snow_shift=0.0, base_show=top_base)
    # icicles under the header
    for lx in (5, 9, 14, 18, 22):
        face_put_local(cv, b, "L", lx, 54, ICE_HI)
        face_put_local(cv, b, "L", lx, 53, GLASS_HI)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


def face_put_local(cv, box_, side, lx, h, c, dark=False):
    put_face(cv, box_, side, lx, h, c, dark=dark)


# =========================================================================== #
#  COUNTER (checkout)
# =========================================================================== #
@prop("prop_counter")
def prop_counter():
    cv = Canvas(84, 64)
    sx, sy, w, d, h = 44, 63, 44, 28, 15
    b = box(cv, sx, sy, w, d, h, SLATE_3, WOOD, WOOD_D, grow=4.0, dens=0.6)

    def front(lx, hh):
        # wooden front panels
        if hh == h - 1:
            return WOOD_LT  # worn counter lip
        if hh == h - 2:
            return WOOD_HI
        if hh <= 0:
            return METAL_D if bayer(lx, hh, 1, 1) < 0.6 else SLATE_1
        if lx <= 1 or lx >= w - 2 or hh == 1:
            return WOOD_D if (lx <= 1 or hh == 1) else WOOD_HI
        # recessed panel with planks
        row = (hh - 2) // 5
        fy = (hh - 2) % 5
        if fy == 0:
            return WOOD_D
        c = WOOD_HI if row % 2 == 0 else WOOD
        g = snoise(lx * 0.55 + 1.0, hh * 1.2 + row * 2.0, 241 + row * 3, 2.4)
        if g > 0.65:
            c = WOOD if bayer(lx, hh, 2, 1) < 0.55 else c
        elif g < 0.33:
            c = lighten(c) if bayer(lx, hh, 1, 2) < 0.45 else c
        # faded red stripe
        if 7 <= hh <= 8 and 3 <= lx <= w - 4 and rnd(lx, hh, 243) < 0.62:
            c = RED_D if bayer(lx, hh, 1, 1) < 0.6 else RUST_HI
        # scuffs near the base
        if hh <= 4 and rnd(lx, hh, 245) < 0.22:
            c = WOOD_D
        return c

    paint_face(cv, b, "L", front)

    def side(lx, hh):
        if hh == h - 1:
            return WOOD_HI
        if hh == h - 2:
            return WOOD
        if lx <= 0 or lx >= d - 1 or hh <= 1:
            return WOOD_D
        c = WOOD if bayer(lx, hh, 1, 1) < 0.6 else WOOD_HI
        g = snoise(lx * 0.8 + 1.0, hh * 0.9, 247, 2.6)
        if g > 0.63:
            c = WOOD_D if bayer(lx, hh, 2, 2) < 0.55 else WOOD
        if hh in (5, 10):
            c = WOOD_D
        return c

    paint_face(cv, b, "R", side, dark=True)

    # counter top: worn laminate
    def top_base(x, y, u, v):
        c = CONCRETE_HI if bayer(x, y, 1, 2) < 0.55 else SLATE_4
        g = fbm(x, y, 251, 5.0, 2)
        if g > 0.62:
            c = CONCRETE
        elif g < 0.36:
            c = SNOW_DIM
        # worn edge
        if u < 0.06 or v < 0.06:
            c = SNOW_DIM
        if u > 0.94 or v > 0.94:
            c = CONCRETE
        # laminate seam
        if abs(u - 0.5) < 0.02 or abs(v - 0.5) < 0.02:
            c = CONCRETE
        return c

    snow_top(cv, b, 253, cover=0.30, snow_shift=0.0, base_show=top_base)

    # --- cash register sitting on the top face ---
    reg_sx, reg_sy = 46, 37
    shadow_diamond(cv, reg_sx, reg_sy, 12, 9, grow=1.5, dens=0.55)
    rb = box(cv, reg_sx, reg_sy, 12, 9, 10, SLATE_2, SLATE_1, SLATE_1, outline=OUTLINE, shadow=False)
    # keys
    for lx in range(2, 7):
        for hh in (3, 5, 7):
            if (lx + hh) % 2 == 0:
                put_face(cv, rb, "L", lx, hh, AMBER_HI if (lx + hh) % 4 == 0 else SNOW_DIM)
    # display window
    for lx in range(7, 11):
        for hh in range(6, 9):
            put_face(cv, rb, "L", lx, hh, GLASS if (lx + hh) % 2 else GLASS_D)
    put_face(cv, rb, "L", 8, 8, AMBER_HI)
    # cash drawer seam & side vents
    for lx in range(1, 12):
        put_face(cv, rb, "L", lx, 1, METAL_D)
    for lx in range(1, 8):
        put_face(cv, rb, "R", lx, 5, METAL_D)
        put_face(cv, rb, "R", lx, 6, METAL_D)

    # --- a couple of goods on the counter (left side) ---
    # small carton
    gx, gy = 30, 33
    gb = box(cv, gx, gy, 7, 6, 7, AMBER, AMBER_HI, AMBER, outline=OUTLINE, shadow=True, grow=1.0, dens=0.45)
    for lx in range(1, 6):
        put_face(cv, gb, "L", lx, 3, RED_D)
        put_face(cv, gb, "L", lx, 4, RED)
    # mug with a wisp of steam
    cx, cy = 55, 40
    shadow_ellipse(cv, cx, cy + 2, 5, 2, dens=0.5)
    for y in range(cy - 5, cy + 3):
        for x in range(cx - 3, cx + 4):
            if (x + 0.5 - cx) ** 2 / 10.0 + (y + 0.5 - cy + 1.0) ** 2 / 14.0 <= 1.0:
                c = PLASTER if x < cx + 1 else PLASTER_D
                if x == cx - 2 and y < cy:
                    c = PLASTER_HI
                if (x + 1) % 3 == 0 and y > cy:
                    c = RUST_D
                cv.put(x, y, c)
    cv.ellipse_outline(cx + 4, cy - 1, 2.2, 2.4, PLASTER_D)
    cv.fill_ellipse(cx, cy - 3.2, 2.8, 1.2, WOOD_D)
    cv.fill_ellipse(cx + 0.3, cy - 3.5, 2.0, 0.8, WARM_D)
    # steam pixels
    for (x, y) in [(cx, cy - 8), (cx + 1, cy - 9), (cx + 2, cy - 11), (cx, cy - 12)]:
        cv.put(x, y, SNOW_SH)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


# =========================================================================== #
#  WARDROBE
# =========================================================================== #
@prop("prop_wardrobe")
def prop_wardrobe():
    cv = Canvas(64, 96)
    sx, sy, w, d, h = 32, 95, 30, 18, 66
    b = box(cv, sx, sy, w, d, h, WOOD_D, WOOD, WOOD_D, grow=4.0, dens=0.6)

    def front(lx, hh):
        # plinth
        if hh <= 2:
            return WOOD_D if hh < 2 else darken(WOOD_D)
        # cornice
        if hh >= h - 4:
            if hh == h - 1:
                return WOOD_HI
            if hh == h - 2:
                return WOOD_LT if bayer(lx, hh, 1, 2) < 0.6 else WOOD_HI
            if hh == h - 3:
                return WOOD_HI
            return WOOD_D
        # outer frame
        if lx <= 0 or lx >= w - 1:
            return WOOD_D
        if lx == 1 or lx == w - 2:
            return WOOD_HI
        if hh == 3:
            return WOOD_D
        # centre stile
        if lx in (14, 15):
            return WOOD_D if lx == 14 else WOOD_HI
        # doors
        c = WOOD if bayer(lx, hh, 1, 1) < 0.55 else WOOD_HI
        g = snoise(lx * 0.8 + 2.0, hh * 0.35, 261, 2.8)
        if g > 0.65 and bayer(lx, hh, 2, 1) < 0.55:
            c = WOOD_D
        elif g < 0.33 and bayer(lx, hh, 1, 2) < 0.45:
            c = lighten(c)
        # raised inset panels
        leftdoor = lx < 14
        inx = (lx - 4) if leftdoor else (lx - 18)
        # panel region x 4..10 / 18..24, height 9..53
        if 3 <= inx <= 10 and 9 <= hh <= 53:
            on_edge = inx in (3, 10) or hh in (9, 53)
            if on_edge:
                c = WOOD_D if (inx == 10 or hh == 9) else WOOD_HI
            else:
                c = WOOD_HI if bayer(lx, hh, 2, 2) < 0.55 else WOOD
                if inx in (4, 5) and hh > 50:
                    c = WOOD_LT
                # carved oval / diamond rosette
                dd = ((inx - 6.5) / 2.2) ** 2 + ((hh - 31) / 7.0) ** 2
                if abs(dd - 1.0) < 0.34:
                    c = WOOD_D
                elif dd < 0.45:
                    c = WOOD_HI if bayer(lx, hh, 1, 3) < 0.6 else WOOD
        # knobs
        if lx == 12 and hh in (30, 31):
            return METAL_LT if hh == 31 else METAL_HI
        if lx == 17 and hh in (30, 31):
            return METAL_LT if hh == 31 else METAL_HI
        if lx == 12 and hh == 29:
            return METAL_D
        if lx == 17 and hh == 29:
            return METAL_D
        # scratches / scuffs near the base
        if hh < 8 and rnd(lx, hh, 263) < 0.16:
            c = WOOD_D
        return c

    paint_face(cv, b, "L", front)

    def side(lx, hh):
        if hh >= h - 4:
            return WOOD_HI if hh == h - 2 else (WOOD if hh == h - 1 else WOOD_D)
        if lx <= 0 or lx >= d - 1 or hh <= 2:
            return WOOD_D
        c = WOOD if bayer(lx, hh, 1, 2) < 0.55 else WOOD_D
        g = snoise(lx * 0.9 + 1.0, hh * 0.4, 265, 2.8)
        if g > 0.62:
            c = WOOD_D
        elif g < 0.34 and bayer(lx, hh, 2, 1) < 0.5:
            c = WOOD_HI
        if lx in (4, 13):
            c = OUTLINE if bayer(lx, hh, 1, 3) < 0.6 else WOOD_D
        # side panel inset
        if 2 <= lx <= 15 and 9 <= hh <= 53:
            if lx in (2, 15) or hh in (9, 53):
                c = WOOD_D
            elif lx in (3, 16) or hh in (10, 52):
                c = WOOD_HI
        return c

    paint_face(cv, b, "R", side, dark=True)

    def top_base(x, y, u, v):
        c = WOOD if bayer(x, y, 1, 2) < 0.5 else WOOD_HI
        g = fbm(x, y, 267, 5.0, 2)
        if g > 0.62:
            c = WOOD_D
        if u < 0.06 or v < 0.06:
            c = WOOD_LT
        if abs(u - 0.5) < 0.02:
            c = WOOD_D
        return c

    snow_top(cv, b, 269, cover=0.22, snow_shift=0.0, base_show=top_base)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


# =========================================================================== #
#  COT
# =========================================================================== #
@prop("prop_cot")
def prop_cot():
    cv = Canvas(84, 56)
    sx, sy, w, d, h = 42, 47, 40, 24, 9
    # shadow on the ground plane (footprint lives 8 px below the bed base)
    shadow_diamond(cv, sx, sy + 8, w, d, grow=4.0, dens=0.58, dx=1.0)
    # legs: metal posts from the bed base corners down to the ground
    for (px, py) in [(sx - w + 1, sy - w * 0.5), (sx - 1, sy), (sx + d - 2, sy - d * 0.5)]:
        for k in range(0, 9):
            for dx in range(3):
                c = METAL if dx == 1 else METAL_D
                if dx == 1 and k < 7:
                    c = METAL_HI
                cv.put(int(px + dx), int(py + k), c)
    # diagonal brace on the near end
    for i in range(0, 8):
        cv.put(int(sx - 2 - i), int(sy - i), METAL_D)
    b = box(cv, sx, sy, w, d, h, OLIVE, GREEN, GREEN_D, outline=OUTLINE, shadow=False)

    def side(lx, hh):
        # canvas side with a metal rail along the top
        if hh >= h - 1:
            return METAL_D
        if hh == h - 2:
            return METAL_HI
        c = GREEN if bayer(lx, hh, 1, 1) < 0.55 else GREEN_HI
        # fold shadows / sagging cloth
        if (lx + 2) % 9 == 0:
            c = GREEN_D
        if hh <= 0:
            c = GREEN_D
        # faded blanket stripe
        if 2 <= hh <= 3 and 3 <= lx <= w - 4:
            return RUST_HI if bayer(lx, hh, 2, 1) < 0.55 else RED_D
        return c

    paint_face(cv, b, "L", side)
    paint_face(cv, b, "R", lambda lx, hh: side(lx + 7, hh), dark=True)

    # blanket / mattress top
    def top_base(x, y, u, v):
        # pillow: soft pale bundle at the head of the bed
        if u < 0.34:
            dp = ((u - 0.17) / 0.13) ** 2 + ((v - 0.5) / 0.36) ** 2
            if dp < 1.0:
                c = SNOW_MID if bayer(x, y, 1, 2) < 0.6 else SNOW_DIM
                if dp < 0.4:
                    c = SNOW_HI if bayer(x, y, 2, 1) < 0.55 else SNOW_MID
                if dp > 0.72:
                    c = SNOW_SH
                return c
        # canvas with sag folds
        c = OLIVE if bayer(x, y, 1, 1) < 0.55 else GREEN_HI
        g = snoise(x * 0.5 + 1.0, y * 0.9, 271, 3.0)
        if g > 0.62:
            c = GREEN
        elif g < 0.34:
            c = OLIVE_HI if bayer(x, y, 2, 1) < 0.5 else OLIVE
        # creases running across the bed
        if int(v * 9.0) % 2 == 0 and abs((v * 9.0) % 1.0 - 0.5) < 0.08:
            c = GREEN_D if bayer(x, y, 1, 3) < 0.6 else GREEN
        # faded red blanket folded at the foot (u > 0.70)
        if u > 0.70:
            c = RED_D if bayer(x, y, 2, 2) < 0.55 else RED
            if int(u * 9.0) % 2 == 0 and abs((u * 9.0) % 1.0 - 0.5) < 0.1:
                c = RUST_D
            if u > 0.88:
                c = RED_D if bayer(x, y, 1, 2) < 0.6 else RUST_D
        # edges worn to green canvas
        if v < 0.07 or v > 0.93 or u > 0.95:
            c = GREEN_D if u < 0.70 else RUST_D
        return c

    snow_top(cv, b, 273, cover=0.10, snow_shift=-0.02, base_show=top_base)
    # a drifted snow clump at the foot of the frame
    for x in range(3, 27):
        if rnd(x, 1, 275) < 0.34:
            cv.put(x, 46 - (x % 4 == 0), SNOW_DIM)
            if rnd(x, 2, 277) < 0.4:
                cv.put(x, 45 - (x % 4 == 0), SNOW_MID)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


# =========================================================================== #
#  TABLE + CHAIR
# =========================================================================== #
@prop("prop_table")
def prop_table():
    cv = Canvas(72, 54)
    sx, sy, w, d, leg_h, top_h = 36, 53, 36, 22, 14, 4
    shadow_diamond(cv, sx, sy, w, d, grow=4.0, dens=0.55, dx=1.0)
    # legs from the underside of the top to the ground
    legs = [
        (sx - 2, sy - 14, sy), (sx - w + 1, sy - w * 0.5 - 14, sy - w * 0.5),
        (sx + d - 3, sy - d * 0.5 - 14, sy - d * 0.5), (sx - w + d + 2, sy - (w + d) * 0.5 - 14, sy - (w + d) * 0.5),
    ]
    for (lx, y0, y1) in legs:
        for y in range(int(y0), int(y1) + 1):
            cv.put(int(lx), y, WOOD_D)
            cv.put(int(lx) + 1, y, WOOD if y < y1 - 2 else WOOD_D)
            cv.put(int(lx) + 2, y, WOOD_D if y > y0 + 2 else WOOD_HI)
    # table top slab (3 px thick)
    ty = sy - leg_h
    tb = box(cv, sx, ty, w, d, top_h, WOOD_HI, WOOD, WOOD_D, outline=OUTLINE, shadow=False)

    def side(lx, hh):
        if hh == top_h - 1:
            return WOOD_HI
        if hh == 0:
            return WOOD_D
        c = WOOD if bayer(lx, hh, 1, 2) < 0.6 else WOOD_HI
        g = snoise(lx * 0.5 + 1.0, hh * 2.0, 281, 2.2)
        if g > 0.62:
            c = WOOD_D
        # apron shadow stripes
        if lx % 12 == 0:
            c = WOOD_D
        return c

    paint_face(cv, tb, "L", side)
    paint_face(cv, tb, "R", side, dark=True)

    def top_base(x, y, u, v):
        # planks along v
        band = int(u * 5.0)
        fr = (u * 5.0) % 1.0
        if fr < 0.06:
            return WOOD_D
        c = WOOD_HI if band % 2 == 0 else WOOD
        g = snoise(x * 1.2 + band, y * 0.4, 283 + band, 2.4)
        if g > 0.63:
            c = WOOD
        elif g < 0.34:
            c = WOOD_LT if bayer(x, y, 2, 1) < 0.5 else WOOD_HI
        if u > 0.95 or v > 0.95:
            c = WOOD_D
        if u < 0.05 or v < 0.05:
            c = WOOD_LT
        # cup ring stain
        dd = ((u - 0.62) / 0.09) ** 2 + ((v - 0.36) / 0.12) ** 2
        if abs(dd - 1.0) < 0.3:
            c = WOOD_D
        return c

    snow_top(cv, tb, 285, cover=0.18, snow_shift=0.0, base_show=top_base)

    # mug + candle on the table top
    cx, cy = 30, 27
    shadow_ellipse(cv, cx, cy + 2, 5, 2, dens=0.5)
    for y in range(cy - 5, cy + 3):
        for x in range(cx - 3, cx + 4):
            if (x + 0.5 - cx) ** 2 / 9.0 + (y + 0.5 - cy + 0.8) ** 2 / 13.0 <= 1.0:
                c = PLASTER if x < cx + 1 else PLASTER_D
                if x == cx - 2 and y < cy:
                    c = PLASTER_HI
                if x == cx + 1 and y > cy - 1:
                    c = CONCRETE_D
                cv.put(x, y, c)
    cv.ellipse_outline(cx + 4, cy - 1, 2.0, 2.2, PLASTER_D)
    cv.fill_ellipse(cx, cy - 3.2, 2.6, 1.1, WOOD_D)
    cv.fill_ellipse(cx, cy - 3.4, 1.8, 0.7, WARM_D)
    # candle stub with a tiny flame
    kx, ky = 43, 29
    cv.fill_rect(kx - 2, ky - 3, kx + 1, ky, PLASTER_HI)
    cv.fill_rect(kx - 2, ky - 3, kx - 2, ky, SNOW_HI)
    cv.fill_rect(kx + 1, ky - 2, kx + 1, ky, SNOW_DIM)
    cv.put(kx, ky - 1, RED_D)
    for (x, y, c) in [(kx - 1, ky - 5, AMBER), (kx, ky - 5, AMBER), (kx - 1, ky - 6, AMBER_HI), (kx, ky - 6, FIRE), (kx, ky - 7, AMBER_HI), (kx, ky - 8, AMBER_D)]:
        cv.put(x, y, c)
    # a paper / note on the table
    for (x, y, c) in [(50, 33, SNOW_MID), (51, 33, SNOW_MID), (52, 33, SNOW_HI), (53, 32, SNOW_MID), (54, 32, SNOW_DIM), (51, 34, SNOW_DIM), (52, 34, SNOW_MID), (53, 34, SNOW_DIM), (55, 33, SNOW_DIM)]:
        cv.put(x, y, c)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


@prop("prop_chair")
def prop_chair():
    cv = Canvas(40, 56)
    sx, sy, w, d, seat_h, seat_th = 20, 53, 16, 16, 15, 3
    shadow_diamond(cv, sx, sy, w, d, grow=3.0, dens=0.55, dx=1.0)
    # legs
    legs = [(sx - w + 2, sy - w * 0.5 - seat_h, sy - w * 0.5), (sx - 2, sy - seat_h, sy),
            (sx + d - 3, sy - d * 0.5 - seat_h, sy - d * 0.5)]
    for (lx, y0, y1) in legs:
        for y in range(int(y0), int(y1) + 1):
            cv.put(int(lx), y, WOOD_D)
            cv.put(int(lx) + 1, y, WOOD)
            cv.put(int(lx) + 2, y, WOOD_D)
    # back posts rising from the rear corners (W corner and N corner)
    for (bx, by, topy) in [(sx - w, sy - w * 0.5 - seat_h + 1, 10), (sx - w + d, sy - (w + d) * 0.5 - seat_h + 1, 4)]:
        for y in range(topy, int(by) + 1):
            cv.put(int(bx), y, WOOD_HI if y < by - 2 else WOOD)
            cv.put(int(bx) + 1, y, WOOD)
            cv.put(int(bx) + 2, y, WOOD_D)
        cv.put(int(bx), topy, WOOD_LT)
    # two slats between the back posts (following the iso slope)
    for (off, c_main, c_hi) in [(4, WOOD, WOOD_HI), (10, WOOD_HI, WOOD_LT)]:
        x0, y0 = sx - w, 10 + off
        x1, y1 = sx - w + d, 4 + off
        for i in range(0, x1 - x0 + 2):
            t = i / (x1 - x0)
            x = int(x0 + i)
            y = int(round(y0 + (y1 - y0) * t))
            cv.put(x, y, c_hi)
            cv.put(x, y + 1, c_main)
            cv.put(x, y + 2, WOOD_D if off == 4 else WOOD)
    # seat slab
    ty = sy - seat_h
    cb = box(cv, sx, ty, w, d, seat_th, WOOD_HI, WOOD, WOOD_D, outline=OUTLINE, shadow=False)

    def side(lx, hh):
        if hh == seat_th - 1:
            return WOOD_HI
        if hh == 0:
            return WOOD_D
        return WOOD if bayer(lx, hh, 1, 2) < 0.6 else WOOD_D

    paint_face(cv, cb, "L", side)
    paint_face(cv, cb, "R", side, dark=True)

    def top_base(x, y, u, v):
        if (v * 3.0) % 1.0 < 0.08:
            return WOOD_D
        c = WOOD_HI if int(v * 3.0) % 2 == 0 else WOOD
        g = snoise(x * 0.5, y * 1.1, 291, 2.2)
        if g > 0.64:
            c = WOOD
        elif g < 0.34:
            c = WOOD_LT if bayer(x, y, 1, 2) < 0.5 else c
        if u < 0.07 or v < 0.07:
            c = WOOD_LT
        return c

    snow_top(cv, cb, 293, cover=0.42, snow_shift=0.0, base_show=top_base)
    # snow on the top slat
    for i in range(0, 10):
        x = sx - w + d - i
        y = 4 + int(round(i * 0.5)) - 1
        if cv.get(x, y)[3] == 0 or True:
            cv.put(x, y, SNOW_MID if i % 3 else SNOW_HI)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv
