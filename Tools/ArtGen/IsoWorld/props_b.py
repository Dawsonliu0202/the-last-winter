"""Street / outdoor props, fire barrel, flame animation and FX sprites."""

from __future__ import annotations

import math

from PIL import Image

from palette import *
from pixelkit import Canvas, rnd, bayer, dither, draw_text, text_width, add_outline, iso_box
from iso import snoise, fbm, tile_uv
from propkit import (
    prop, shadow_diamond, shadow_ellipse, box, paint_face, put_face, face_coords,
    top_uv, snow_top, snow_cap_strip, icicles, _in_poly,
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


def disc(cv, cx, cy, r, base, hi, shade):
    for y in range(int(math.floor(cy - r - 1)), int(math.ceil(cy + r + 1)) + 1):
        for x in range(int(math.floor(cx - r - 1)), int(math.ceil(cx + r + 1)) + 1):
            if (x + 0.5 - cx) ** 2 + (y + 0.5 - cy) ** 2 <= r * r:
                off = x + 0.5 - cx
                c = base
                if off < -r * 0.28:
                    c = hi
                elif off > r * 0.36:
                    c = shade
                cv.put(x, y, c)


def limb(cv, pts, w0, w1, base, hi, shade):
    segs = list(zip(pts, pts[1:]))
    total = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in segs) or 1.0
    acc = 0.0
    for (a, b) in segs:
        L = math.hypot(b[0] - a[0], b[1] - a[1])
        steps = max(2, int(L * 2.2))
        for i in range(steps + 1):
            t = i / steps
            x = a[0] + (b[0] - a[0]) * t
            y = a[1] + (b[1] - a[1]) * t
            f = (acc + L * t) / total
            r = (w0 + (w1 - w0) * f) * 0.5
            disc(cv, x, y, r, base, hi, shade)
        acc += L


# =========================================================================== #
#  FIRE BARREL
# =========================================================================== #
@prop("prop_fire_barrel")
def prop_fire_barrel():
    cv = Canvas(64, 96)
    shadow_ellipse(cv, 34, 91, 24, 5.5, dens=0.6)
    cx = 32.0
    rx, ry = 17.0, 7.0
    cy_top, cy_bot = 48.0, 88.0
    for y in range(int(cy_top - ry), int(cy_bot + ry) + 1):
        for x in range(0, 63):
            dx = (x + 0.5 - cx) / rx
            if abs(dx) > 1.0:
                continue
            if y < cy_top:
                if dx * dx + ((y + 0.5 - cy_top) / ry) ** 2 > 1.0:
                    continue
            elif y > cy_bot:
                if dx * dx + ((y + 0.5 - cy_bot) / ry) ** 2 > 1.0:
                    continue
            # cylinder lighting (light from upper-left)
            c = METAL
            if dx < -0.62:
                c = METAL_D
            elif dx < -0.18:
                c = METAL_HI if dx < -0.30 else METAL
            elif dx > 0.30:
                c = METAL_D
            if dx < -0.24 and dx > -0.36 and bayer(x, y, 1, 2) < 0.5:
                c = METAL_LT
            # hoops
            for hy in (57, 67, 77):
                if y == hy:
                    c = METAL_D
                elif y == hy - 1 and dx > -0.7:
                    c = METAL_LT if dx < 0.1 else METAL_HI
            # rust eating the top and bottom rims
            if (y < 55 or y > 79) and rnd(x, y, 301) < 0.36:
                c = RUST if bayer(x, y, 2, 1) < 0.55 else RUST_D
            if y < 52 and rnd(x, y, 303) < 0.28:
                c = RUST
            # long rust streaks
            if dx > -0.5 and dx < 0.5 and snoise(x * 0.8, 0.0, 305, 5.0) > 0.6 and y > 56 and rnd(x, y, 307) < 0.22:
                c = RUST_D if bayer(x, y, 1, 3) < 0.5 else RUST
            # dent highlights
            if (x - 22) ** 2 / 9.0 + (y - 72) ** 2 / 16.0 < 1.0 and dx < 0:
                c = lighten(c) if bayer(x, y, 2, 2) < 0.4 else c
            # draft hole glowing at the bottom
            if 26 <= x <= 37 and 80 <= y <= 84:
                d = ((x - 31.5) / 6.0) ** 2 + ((y - 82) / 2.6) ** 2
                if d < 1.0:
                    c = FIRE if d < 0.25 else (AMBER_HI if d < 0.5 else (AMBER if d < 0.75 else OUTLINE))
            cv.put(x, y, c)
    # top rim + glowing interior
    cv.fill_ellipse(cx, cy_top, rx, ry, METAL_HI)
    cv.ellipse_outline(cx, cy_top, rx, ry, METAL_D)
    cv.fill_ellipse(cx, cy_top + 0.4, rx - 1.4, ry - 0.9, NIGHT)
    cv.fill_ellipse(cx, cy_top + 0.8, rx - 2.6, ry - 1.8, RUST_D)
    cv.fill_ellipse(cx, cy_top + 1.2, rx - 4.0, ry - 2.7, WARM_D)
    cv.fill_ellipse(cx, cy_top + 1.8, rx - 6.5, ry - 3.6, AMBER_D)
    # charred logs
    for (x0, y0, x1, y1, col) in [(21, 50, 34, 46, WOOD_D), (30, 49, 44, 52, WOOD_D), (24, 47, 40, 48, OUTLINE)]:
        cv.line(x0, y0, x1, y1, col, thick=1)
        cv.line(x0, y0 - 1, x1, y1 - 1, WOOD if col == WOOD_D else col, thick=1)
    # embers
    for (x, y, c) in [(25, 49, AMBER), (27, 47, AMBER_HI), (31, 50, FIRE), (33, 47, AMBER_HI), (36, 50, AMBER), (39, 48, AMBER_HI),
                      (29, 48, FIRE), (35, 48, AMBER), (24, 51, AMBER_D), (41, 51, AMBER_D), (22, 50, AMBER), (43, 49, AMBER_D)]:
        cv.put(x, y, c)
    # snow banked against the left foot
    for x in range(11, 23):
        for y in range(88, 94):
            if (x - 18) ** 2 / 26.0 + (y - 92) ** 2 / 8.0 <= 1.0 and cv.get(x, y)[3] == 0:
                cv.put(x, y, SNOW_DIM if bayer(x, y, 1, 1) < 0.55 else SNOW_MID)
    add_outline(cv, OUTLINE, alpha_min=215)
    # small static flame tongues above the rim (the animated overlay adds the big flames)
    tongues = [(27, 46, 3), (31, 45, 4), (36, 46, 3), (40, 47, 2)]
    for (tx, ty, hgt) in tongues:
        for k in range(hgt):
            c = AMBER_HI if k < hgt - 1 else AMBER
            cv.put(tx + (1 if k == 1 else 0), ty - k, c)
            if k == 0:
                cv.put(tx + 2, ty, AMBER)
            if k == hgt - 1 and k > 0:
                cv.put(tx, ty - k, FIRE)
    for (x, y) in [(29, 41), (34, 40), (38, 42), (25, 44), (44, 45)]:
        cv.put(x, y, AMBER_HI if (x + y) % 2 else AMBER)
    return cv


# =========================================================================== #
#  FLAME ANIMATION FRAMES (32x40, 4 frames)
# =========================================================================== #
def _flame_frame(idx: int) -> Canvas:
    cv = Canvas(32, 40)
    sway = [0.0, 1.2, -0.8, 0.9][idx]
    shapes = [
        # (cx, cy, rx, ry)
        [(16.0, 29.0, 9.0, 9.0), (15.0, 20.0, 6.4, 8.5), (17.0, 12.0, 3.6, 6.5), (20.0, 6.0, 1.2, 2.0)],
        [(16.0, 29.5, 9.0, 8.8), (17.0, 21.0, 6.0, 8.0), (15.5, 12.0, 3.6, 7.2), (10.5, 18.0, 2.6, 5.0), (22.0, 8.0, 1.2, 2.2)],
        [(16.2, 29.8, 9.2, 8.5), (15.0, 22.0, 6.4, 7.5), (12.5, 13.0, 3.2, 6.4), (20.5, 16.5, 2.6, 5.0), (24.5, 10.0, 1.1, 2.0)],
        [(16.0, 29.0, 9.0, 9.0), (16.0, 20.5, 6.2, 8.4), (18.0, 11.5, 3.5, 6.6), (11.0, 19.0, 2.5, 5.2), (27.0, 7.5, 1.1, 2.2)],
    ][idx]
    for y in range(40):
        for x in range(32):
            inside = False
            for (ex, ey, erx, ery) in shapes:
                dx = (x + 0.5 - (ex + sway * (1 - (y / 40.0)) * 0.5)) / erx
                dy = (y + 0.5 - ey) / ery
                if dx * dx + dy * dy <= 1.0:
                    inside = True
                    break
            if not inside:
                continue
            # heat: hotter low and central
            heat = 0.55 * (1.0 - abs(x + 0.5 - 16.0) / 9.5) + 0.42 * (1.0 - (y + 0.5) / 38.0) + 0.22 * (snoise(x * 0.5, y * 0.35 + idx, 401, 3.0) - 0.5)
            c = ramp_lite(heat, (0.30, 0.52, 0.74), (AMBER_D, AMBER, AMBER_HI, FIRE), x, y, 1, 2, band=0.05)
            # cool dark root edges at the very base
            if y > 34 and (x < 9 or x > 23):
                c = AMBER_D if bayer(x, y, 2, 1) < 0.6 else AMBER
            # white-hot core pixels
            if heat > 0.86 and bayer(x, y, 3, 1) < 0.45:
                c = SNOW_HI
            cv.put(x, y, c)
    # detached sparks
    sparks = [
        [(19, 4, AMBER_HI), (21, 2, AMBER), (8, 12, AMBER_HI)],
        [(22, 5, AMBER_HI), (9, 14, AMBER), (5, 24, AMBER)],
        [(25, 7, AMBER_HI), (6, 17, AMBER_HI), (8, 9, AMBER)],
        [(27, 4, AMBER_HI), (6, 20, AMBER_HI), (10, 13, AMBER)],
    ][idx]
    for (x, y, c) in sparks:
        cv.put(x, y, c)
    return cv


for _i in range(4):
    def _make(i=_i):
        def fn():
            return _flame_frame(i)
        return fn
    prop(f"prop_fire_flame_{_i}")(_make())


# =========================================================================== #
#  DUMPSTER
# =========================================================================== #
@prop("prop_dumpster")
def prop_dumpster():
    cv = Canvas(84, 70)
    sx, sy, w, d, h = 44, 69, 42, 26, 27
    b = box(cv, sx, sy, w, d, h, GREEN_D, GREEN, GREEN_D, grow=4.5, dens=0.6)

    def front(lx, hh):
        # top lip / lid edge
        if hh >= h - 2:
            return GREEN_HI if hh == h - 1 else GREEN
        if hh <= 1:
            return NIGHT if hh == 0 else GREEN_D
        c = GREEN if bayer(lx, hh, 1, 2) < 0.55 else GREEN_HI
        # vertical pressed ribs
        for rx_ in (4, 11, 18, 25, 32, 39):
            if lx == rx_:
                c = GREEN_D
            elif lx == rx_ + 1:
                c = GREEN_HI if bayer(lx, hh, 2, 1) < 0.6 else GREEN
            elif lx == rx_ + 2 and bayer(lx, hh, 1, 3) < 0.35:
                c = darken(c)
        # top shadow from the lid lip
        if hh >= h - 5 and bayer(lx, hh, 2, 2) < 0.5:
            c = darken(c)
        # grime + rust at the base and corners
        if hh < 6 and rnd(lx, hh, 411) < 0.36:
            c = RUST_D if bayer(lx, hh, 1, 1) < 0.6 else RUST
        if lx < 4 and hh < 12 and rnd(lx, hh, 413) < 0.3:
            c = RUST
        if lx > w - 6 and hh < 9 and rnd(lx, hh, 415) < 0.35:
            c = RUST_D
        # dents / scratches
        if snoise(lx * 0.7 + 1.0, hh * 0.8, 417, 3.0) > 0.68 and bayer(lx, hh, 2, 1) < 0.5:
            c = GREEN_D
        if lx > 30 and 10 < hh < 16 and abs(hh - 13 - (lx - 30) * 0.3) < 0.7:
            c = GREEN_HI
        return c

    paint_face(cv, b, "L", front)
    face_text(cv, b, "L", 12, 13, "CITY", PLASTER_HI, shadow=GREEN_D)

    def side(lx, hh):
        if hh >= h - 2:
            return GREEN if hh == h - 1 else GREEN_D
        if hh <= 1:
            return NIGHT
        c = GREEN_D if bayer(lx, hh, 1, 2) < 0.6 else GREEN
        if lx in (5, 20):
            c = GREEN_D
        elif lx in (6, 21):
            c = GREEN if bayer(lx, hh, 2, 1) < 0.5 else GREEN_HI
        if hh < 6 and rnd(lx, hh, 419) < 0.4:
            c = RUST_D if bayer(lx, hh, 2, 2) < 0.55 else RUST
        # hydraulic arm / hinge
        if 8 <= hh <= h - 8 and lx in (10, 11):
            c = METAL_D if lx == 10 else METAL_HI
        return c

    paint_face(cv, b, "R", side, dark=True)

    def top_base(x, y, u, v):
        # two plastic lids with a seam along v = 0.5
        if abs(v - 0.5) < 0.035:
            return OUTLINE
        if abs(u - 0.5) < 0.025:
            return GREEN_D
        c = GREEN_D if bayer(x, y, 1, 2) < 0.55 else GREEN
        g = fbm(x, y, 421, 5.0, 2)
        if g > 0.62:
            c = GREEN_HI if bayer(x, y, 2, 1) < 0.45 else GREEN
        if u < 0.07 or v < 0.07:
            c = GREEN_HI
        # raised ribs on the lids
        if abs(u - 0.22) < 0.025 or abs(u - 0.78) < 0.025:
            c = GREEN_D
        return c

    snow_top(cv, b, 423, cover=0.66, snow_shift=0.0, base_show=top_base)
    # casters under the front corners
    for (px, py) in [(20, 66), (56, 66)]:
        cv.fill_ellipse(px, py, 4.0, 2.4, NIGHT)
        cv.fill_ellipse(px - 0.5, py - 0.4, 2.2, 1.2, METAL_D)
        cv.put(px - 1, py - 1, METAL_HI)
    # snow banked against the base
    for x in range(6, 30):
        if rnd(x, 1, 425) < 0.5:
            cv.put(x, 64 + (x % 3 == 0), SNOW_DIM)
            if rnd(x, 2, 425) < 0.3:
                cv.put(x, 63 + (x % 3 == 0), SNOW_MID)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


# =========================================================================== #
#  STREET LAMP
# =========================================================================== #
@prop("prop_streetlamp")
def prop_streetlamp():
    cv = Canvas(44, 132)
    ax = 20
    shadow_ellipse(cv, 24, 128, 14, 4, dens=0.6)
    # stepped base
    cv.fill_rect(ax - 6, 120, ax + 6, 127, METAL_D)
    cv.fill_rect(ax - 5, 120, ax - 3, 127, METAL)
    cv.fill_rect(ax - 5, 120, ax - 4, 121, METAL_HI)
    cv.fill_rect(ax - 4, 115, ax + 4, 119, METAL_D)
    cv.fill_rect(ax - 3, 115, ax - 2, 119, METAL)
    cv.hline(ax - 6, ax + 6, 127, OUTLINE)
    cv.fill_rect(ax - 2, 112, ax + 2, 114, METAL)
    # snow around the base
    for x in range(ax - 9, ax + 10):
        if rnd(x, 1, 431) < 0.55:
            cv.put(x, 127, SNOW_DIM if bayer(x, 127, 1, 1) < 0.6 else SNOW_MID)
        if rnd(x, 2, 431) < 0.3:
            cv.put(x, 126, SNOW_MID)
    # pole
    for y in range(34, 113):
        cv.put(ax - 1, y, METAL_HI if (y // 9) % 2 else METAL)
        cv.put(ax, y, METAL)
        cv.put(ax + 1, y, METAL_D)
        if y % 23 == 0:
            cv.put(ax - 2, y, METAL_D); cv.put(ax + 2, y, METAL_D); cv.put(ax - 1, y, METAL_LT)
        if y % 17 == 5 and bayer(ax, y, 1, 2) < 0.5:
            cv.put(ax, y, RUST_D)
        if 60 < y < 76 and y % 3 == 0:
            cv.put(ax + 1, y, RUST_D if bayer(ax, y, 2, 1) < 0.6 else RUST)
    # small district plate
    cv.fill_rect(ax - 4, 76, ax + 5, 85, SLATE_2)
    cv.rect(ax - 4, 76, ax + 5, 85, SLATE_1)
    draw_text(cv, ax - 2, 78, "G7", SNOW_DIM, scale=1)
    cv.put(ax - 3, 77, METAL_HI); cv.put(ax + 4, 77, METAL_HI)
    # curved arm reaching to the right
    limb(cv, [(ax, 38), (ax, 31), (ax + 2, 26), (ax + 8, 22), (ax + 14, 20)], 4.0, 2.6, METAL, METAL_HI, METAL_D)
    # lamp housing
    hx, hy = 35, 24
    cv.fill_ellipse(hx, hy, 7.0, 3.0, METAL_D)
    cv.fill_rect(hx - 5, hy, hx + 5, hy + 8, METAL_D)
    cv.fill_rect(hx - 4, hy + 1, hx + 4, hy + 7, METAL)
    # warm glass panes
    for x in range(hx - 4, hx + 5):
        for y in range(hy + 2, hy + 8):
            d = ((x - hx) ** 2) / 22.0 + ((y - (hy + 5)) ** 2) / 10.0
            if d < 0.9:
                c = FIRE if d < 0.22 else (AMBER_HI if d < 0.5 else AMBER)
                if (x - hx) % 3 == 0:
                    c = METAL_D
                cv.put(x, y, c)
    cv.fill_rect(hx - 4, hy + 8, hx + 4, hy + 9, OUTLINE)
    cv.fill_rect(hx - 2, hy + 9, hx + 2, hy + 10, METAL_D)
    # brighter cap + snow on the housing
    cv.fill_rect(hx - 6, hy - 1, hx + 6, hy - 1, METAL)
    for x in range(hx - 6, hx + 7):
        for y in range(hy - 6, hy + 1):
            if (x - hx) ** 2 / 40.0 + (y - (hy - 2.4)) ** 2 / 9.0 <= 1.0 and y <= hy - 1:
                c = SNOW_MID if y < hy - 3 else SNOW_DIM
                if y < hy - 4 and bayer(x, y, 2, 1) < 0.5:
                    c = SNOW_HI
                cv.put(x, y, c)
    # snow line on the arm
    for x in range(ax, ax + 13):
        y_arm = 31 - int((x - ax) * 0.65)
        if cv.get(x, y_arm - 2)[3] and rnd(x, y_arm, 433) < 0.5:
            cv.put(x, y_arm - 2, SNOW_MID if bayer(x, y_arm, 1, 2) < 0.5 else SNOW_DIM)
    # icicles under the lamp head
    for (ix, ln) in [(hx - 3, 3), (hx, 2), (hx + 3, 4)]:
        for k in range(ln):
            cv.put(ix, hy + 10 + k, ICE_HI if k == 0 else GLASS_HI)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


# =========================================================================== #
#  ABANDONED CAR
# =========================================================================== #
@prop("prop_abandoned_car")
def prop_abandoned_car():
    cv = Canvas(136, 92)
    sx, sy, w, d, hb = 68, 91, 64, 30, 17
    shadow_diamond(cv, sx, sy, w, d, grow=5.0, dens=0.62, dx=1.0)
    b = box(cv, sx, sy, w, d, hb, TEAL_D, TEAL, TEAL_D, grow=0.0, dens=0.0, shadow=False, outline=None)

    def body_side(lx, hh):
        # bottom sill
        if hh <= 1:
            return METAL_D if hh == 0 else METAL
        if hh == 2:
            return OUTLINE if bayer(lx, hh, 1, 2) < 0.5 else METAL_D
        c = TEAL if bayer(lx, hh, 1, 2) < 0.55 else TEAL_D
        # paint fade / scratches
        g = snoise(lx * 0.5 + 2.0, hh * 0.9, 441, 3.2)
        if g > 0.63:
            c = TEAL_D if bayer(lx, hh, 2, 1) < 0.55 else TEAL
        elif g < 0.33 and hh > 10:
            c = GLASS_HI if bayer(lx, hh, 1, 3) < 0.35 else TEAL
        # waist crease
        if hh == 9:
            c = TEAL_D
        elif hh == 10 and bayer(lx, hh, 2, 2) < 0.45:
            c = TEAL
        # door seams
        if lx in (19, 42):
            c = OUTLINE if bayer(lx, hh, 1, 1) < 0.7 else SLATE_1
        elif lx in (20, 43) and hh < 12 and bayer(lx, hh, 2, 1) < 0.5:
            c = TEAL
        # door handles
        if hh in (12, 13) and (15 <= lx <= 18 or 38 <= lx <= 41):
            c = METAL_HI if hh == 13 else METAL_D
        # rust blooms along the lower body and wheel arches
        if hh < 9 and fbm(lx * 0.6, hh * 1.4, 443, 4.0, 2) > 0.58:
            c = RUST_D if bayer(lx, hh, 2, 1) < 0.6 else RUST
        if hh < 4 and rnd(lx, hh, 445) < 0.35:
            c = RUST_D
        # faded white door number stencil
        if 24 <= lx <= 30 and 10 <= hh <= 15 and (lx + hh) % 2 == 0 and bayer(lx, hh, 1, 2) < 0.55:
            c = SNOW_DIM
        return c

    paint_face(cv, b, "L", body_side)

    def body_end(lx, hh):
        # front end (grille, headlights, bumper)
        if hh <= 1:
            return NIGHT if hh == 0 else METAL_D
        if hh == 2:
            return METAL_HI if bayer(lx, hh, 1, 2) < 0.55 else METAL
        if 3 <= hh <= 4:
            return METAL_D if bayer(lx, hh, 2, 1) < 0.5 else METAL
        c = TEAL_D if bayer(lx, hh, 1, 1) < 0.6 else TEAL
        # grille
        if 10 <= lx <= 19 and 7 <= hh <= 11:
            c = NIGHT if (lx % 2 == 0 or hh % 2 == 0) else METAL_D
        # headlights (one broken, one dull)
        if hh in (8, 9) and (2 <= lx <= 6 or 23 <= lx <= 27):
            c = SNOW_DIM if lx in (3, 4, 5, 24, 25, 26) and hh == 9 else GLASS
            if lx == 6 and hh == 9 and bayer(lx, hh, 1, 2) < 0.6:
                c = SNOW_HI
        # licence plate
        if 12 <= lx <= 18 and hh in (5, 6):
            c = PLASTER if hh == 6 else PLASTER_D
            if lx in (13, 16) and hh == 5:
                c = SLATE_2
        # rust
        if hh < 8 and rnd(lx, hh, 447) < 0.26:
            c = RUST_D if bayer(lx, hh, 2, 2) < 0.6 else RUST
        return c

    paint_face(cv, b, "R", body_end, dark=True)

    def body_top(x, y, u, v):
        if abs(u - 0.5) < 0.03 and v < 0.28:
            return OUTLINE
        c = TEAL if bayer(x, y, 1, 2) < 0.55 else TEAL_D
        g = fbm(x, y, 449, 5.0, 2)
        if g > 0.6:
            c = TEAL_D
        if v < 0.06 or v > 0.94:
            c = TEAL
        if u < 0.06 or u > 0.94:
            c = TEAL_D if u > 0.94 else GLASS_HI
        # rust on the boot lid (back end)
        if v > 0.8 and g < 0.42:
            c = RUST_D if bayer(x, y, 2, 1) < 0.6 else RUST
        return c

    snow_top(cv, b, 451, cover=0.44, snow_shift=0.0, base_show=body_top)

    # wheels on the side face (poking below the sill)
    for (lx0, face, under) in [(12, "L", 3), (48, "L", 3), (6, "R", 4), (22, "R", 4)]:
        gx, gy = face_coords(b, face, lx0, 3)
        gx, gy = int(gx), int(gy)
        for yy in range(gy - 7, gy + under + 2):
            for xx in range(gx - 7, gx + 8):
                dx, dy = (xx + 0.5 - (gx + 0.5)) / 6.6, (yy + 0.5 - (gy + 0.6)) / 6.4
                d = dx * dx + dy * dy
                if d > 1.0:
                    continue
                if d > 0.62:
                    c = NIGHT
                    if dy < -0.3 and dx < 0.3:
                        c = SLATE_2 if bayer(xx, yy, 1, 2) < 0.55 else SLATE_1
                elif d > 0.3:
                    c = METAL_D
                else:
                    c = METAL if bayer(xx, yy, 2, 1) < 0.5 else METAL_HI
                    if d < 0.12:
                        c = METAL_HI
                if yy > gy + under - 1 and d < 0.6:
                    continue
                cv.put(xx, yy, c)
        # snow packed behind the arch
        for k in range(6):
            cv.put(gx - 8 + k, gy - 6, SNOW_DIM if k % 2 else SNOW_MID)

    # cabin: 28 x 24 footprint, 11 px tall, centred on the body top face
    Nt, Wt, Et = b["Nt"], b["Wt"], b["Et"]
    wc, dc = 28, 24
    cen = (Nt[0] + 0.5 * (Wt[0] - Nt[0]) + 0.5 * (Et[0] - Nt[0]),
           Nt[1] + 0.5 * (Wt[1] - Nt[1]) + 0.5 * (Et[1] - Nt[1]))
    Sc = (cen[0] + (wc - dc) / 2.0, cen[1] + (wc + dc) / 4.0)
    scx, scy = int(round(Sc[0])), int(round(Sc[1]))
    shadow_diamond(cv, scx, scy, 28, 24, grow=1.2, dens=0.5)
    cb = box(cv, scx, scy, 28, 24, 11, TEAL_D, TEAL, TEAL_D, grow=0.0, dens=0.0, shadow=False, outline=None)

    def cabin_side(lx, hh):
        if hh <= 1:
            return TEAL_D
        if hh >= 10:
            return TEAL
        # side windows
        if 4 <= lx <= 12 or 16 <= lx <= 24:
            if hh in (2, 9) or lx in (4, 12, 16, 24):
                c = SLATE_2 if (hh == 9 or lx in (4, 16)) else SLATE_1
            else:
                c = GLASS_D if bayer(lx, hh, 1, 2) < 0.6 else GLASS
                if (lx + hh) % 5 == 0 and bayer(lx, hh, 2, 1) < 0.5:
                    c = GLASS_HI
                # frost in the corners
                if (lx in (5, 11, 17, 23)) and (hh in (3, 8)) and bayer(lx, hh, 1, 1) < 0.5:
                    c = SNOW_DIM
                # one window smashed: dark jagged hole
                if lx >= 16 and lx <= 24 and hh <= 6 and ((lx + hh) % 7 < 3):
                    c = OUTLINE if bayer(lx, hh, 3, 1) < 0.5 else GLASS_D
            return c
        # pillars / roof rail
        if lx in (0, 1, 13, 14, 15, 26, 27):
            return TEAL_D if lx in (0, 14, 27) else TEAL
        return TEAL
    paint_face(cv, cb, "L", cabin_side)

    def cabin_end(lx, hh):
        if hh <= 1:
            return TEAL_D
        if hh >= 10:
            return TEAL
        if 3 <= lx <= 20 and 2 <= hh <= 9:
            if hh in (2, 9) or lx in (3, 20):
                return SLATE_2 if (hh == 9 or lx == 3) else SLATE_1
            c = GLASS_D if bayer(lx, hh, 1, 2) < 0.6 else GLASS
            if (lx * 2 + hh) % 7 == 0 and bayer(lx, hh, 2, 1) < 0.55:
                c = GLASS_HI
            if hh in (3, 4) and bayer(lx, hh, 2, 2) < 0.3:
                c = SNOW_DIM
            return c
        return TEAL_D if lx in (0, 23) else TEAL
    paint_face(cv, cb, "R", cabin_end, dark=True)

    def cabin_top(x, y, u, v):
        c = TEAL_D if bayer(x, y, 1, 2) < 0.55 else TEAL
        # roof rack rails
        if abs(v - 0.3) < 0.025 or abs(v - 0.7) < 0.025:
            c = METAL_D
        if u < 0.06 or v < 0.06:
            c = TEAL
        return c
    snow_top(cv, cb, 453, cover=0.56, snow_shift=0.0, base_show=cabin_top)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# =========================================================================== #
#  OVERPASS COLUMN
# =========================================================================== #
@prop("prop_overpass_column")
def prop_overpass_column():
    cv = Canvas(56, 132)
    sx, sy, w, d, h = 28, 131, 22, 22, 92
    shadow_diamond(cv, sx, sy, w, d, grow=4.0, dens=0.6, dx=1.0)
    b = box(cv, sx, sy, w, d, h, CONCRETE, CONCRETE, CONCRETE_D, shadow=False)

    def col_face(lx, hh):
        m = 0.6 * snoise(lx * 0.5 + 1.0, hh * 0.3, 461, 4.0) + 0.4 * snoise(lx * 1.6, hh * 1.2, 463, 2.0)
        c = ramp_lite(m, (0.41, 0.58), (CONCRETE_D, CONCRETE, CONCRETE_HI), lx, hh, 1, 2, band=0.035)
        # formwork seams
        if hh in (30, 60, 91):
            c = SLATE_2
        elif hh in (31, 61) and bayer(lx, hh, 1, 2) < 0.5:
            c = CONCRETE_HI
        if lx == 10:
            c = CONCRETE_D
        elif lx == 11 and bayer(lx, hh, 2, 1) < 0.4:
            c = CONCRETE_HI
        # hazard chevrons near the base
        if 8 <= hh <= 13 and 2 <= lx <= 19:
            stripe = ((lx + hh) // 3) % 2 == 0
            if rnd(lx, hh, 465) > 0.16:
                c = AMBER_D if stripe else NIGHT
                if stripe and lx % 3 == 0:
                    c = AMBER
        # rust rebar scar on the shaded half
        if lx >= 13 and 45 <= hh <= 58 and fbm(lx + 5, hh, 467, 3.0, 2) > 0.52:
            c = CONCRETE_D if bayer(lx, hh, 2, 2) < 0.55 else SLATE_2
            if hh in (49, 53) and 14 <= lx <= 19:
                c = RUST_HI if hh == 53 else RUST
        # vertical crack
        for (cx_, cy_) in [(6, 88), (6, 87), (7, 86), (7, 85), (8, 84), (8, 83), (9, 82), (9, 81), (10, 80), (11, 79), (11, 78), (12, 77)]:
            if (lx, hh) == (cx_, cy_):
                c = SLATE_1
        # dark shadow cast by the capital
        if hh >= h - 3 and bayer(lx, hh, 1, 3) < 0.55:
            c = SLATE_2 if hh < h - 1 else SLATE_1
        # damp base + moss
        if hh < 8 and (hh + lx) % 5 != 0 and bayer(lx, hh, 2, 1) < 0.5:
            c = CONCRETE_D
        if hh < 20 and lx > 12 and snoise(lx * 0.7, hh * 0.6, 469, 3.0) > 0.6 and bayer(lx, hh, 1, 2) < 0.5:
            c = GREEN_D if bayer(lx, hh, 2, 2) < 0.6 else GREEN
        # snow drift at the foot
        sn = snoise(lx * 0.55 + 3.0, 2.0, 471, 5.0)
        drift = 1 + int(max(0.0, sn - 0.3) * 10.0)
        if hh < drift:
            c = SNOW_MID if hh < drift - 1 else SNOW_DIM
        return c

    paint_face(cv, b, "L", col_face)
    paint_face(cv, b, "R", col_face, dark=True)
    # capital block (28 x 28 x 6) sitting on top
    scx, scy = 28, 42
    shadow_diamond(cv, scx, scy, 28, 28, grow=0.5, dens=0.5)
    cap = box(cv, scx, scy, 28, 28, 6, CONCRETE, CONCRETE, CONCRETE_D, shadow=False)

    def cap_face(lx, hh):
        c = CONCRETE if bayer(lx, hh, 1, 2) < 0.55 else CONCRETE_HI
        if hh == 0:
            c = SLATE_2
        if hh == 4:
            c = CONCRETE_HI
        if rnd(lx, hh, 473) > 0.93:
            c = CONCRETE_D
        if lx < 2 and hh < 2:
            c = SNOW_DIM
        return c

    paint_face(cv, cap, "L", cap_face)
    paint_face(cv, cap, "R", cap_face, dark=True)

    def cap_top(x, y, u, v):
        c = CONCRETE if bayer(x, y, 1, 2) < 0.5 else CONCRETE_HI
        if fbm(x, y, 475, 5.0, 2) > 0.62:
            c = CONCRETE_D
        return c

    snow_top(cv, cap, 477, cover=0.66, snow_shift=0.0, base_show=cap_top)
    # icicles under the capital
    for lx in (4, 9, 15, 19):
        face_put_local(cv, b, "L", lx, h - 1, ICE_HI)
        face_put_local(cv, b, "L", lx, h - 2, GLASS_HI)
    for lx in (5, 12, 18):
        face_put_local(cv, b, "R", lx, h - 1, ICE_HI)
        face_put_local(cv, b, "R", lx, h - 2, GLASS_HI)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


def face_put_local(cv, box_, side, lx, h, c, dark=False):
    put_face(cv, box_, side, lx, h, c, dark=dark)


# =========================================================================== #
#  ROAD BARRIER
# =========================================================================== #
@prop("prop_road_barrier")
def prop_road_barrier():
    cv = Canvas(72, 44)
    shadow_ellipse(cv, 38, 40, 28, 4.5, dens=0.6)
    # A-frame legs
    for (x_top, x_bot, col) in [(14, 8, WOOD), (20, 26, WOOD), (54, 48, WOOD), (60, 66, WOOD)]:
        for k in range(0, 17):
            t = k / 16.0
            x = int(round(x_top + (x_bot - x_top) * t + (0 if col == WOOD else 0)))
            y = 24 + k
            cv.put(x, y, col)
            cv.put(x + 1, y, WOOD_D)
            cv.put(x + 2, y, WOOD if (k + x) % 5 else WOOD_HI)
        # metal foot
        cv.fill_rect(x_bot - 1, 40, x_bot + 4, 41, METAL_D)
    # cross braces
    for (x0, y0, x1, y1) in [(12, 34, 26, 34), (52, 34, 66, 34)]:
        cv.line(x0, y0, x1, y1, METAL_D)
        cv.line(x0, y0 - 1, x1, y1 - 1, METAL)
    # board
    bx0, bx1 = 7, 64
    for y in range(15, 29):
        for x in range(bx0, bx1 + 1):
            # diagonal hazard stripes
            stripe = ((x + y) // 4) % 2 == 0
            c = AMBER if stripe else NIGHT
            if y == 15:
                c = AMBER_HI if stripe else SLATE_2
            elif y == 28:
                c = AMBER_D if stripe else OUTLINE
            elif y == 27 and stripe:
                c = AMBER_D
            # worn paint & scuffs
            if rnd(x, y, 481) > 0.90:
                c = WOOD_D if bayer(x, y, 1, 2) < 0.5 else SLATE_2
            if x < bx0 + 2 or x > bx1 - 2:
                c = METAL_D if stripe else METAL
            if y in (16, 27) and (x in (bx0, bx1) or (x - bx0) % 14 == 0):
                c = METAL_HI
            cv.put(x, y, c)
    cv.rect(bx0, 15, bx1, 28, OUTLINE)
    # amber reflectors
    for rx_ in (17, 53):
        cv.fill_ellipse(rx_, 22, 2.6, 2.6, OUTLINE)
        cv.fill_ellipse(rx_, 22, 1.8, 1.8, AMBER_HI)
        cv.put(rx_ - 1, 21, FIRE)
    # snow cap on top of the board + at the feet
    for x in range(bx0 + 1, bx1):
        for y in range(12, 16):
            if rnd(x, y, 483) < 0.55:
                c = SNOW_HI if y < 14 and bayer(x, y, 2, 1) < 0.5 else SNOW_MID
                if y == 12 and rnd(x, y, 485) < 0.4:
                    c = SNOW_DIM
                cv.put(x, y, c)
    for (x0, x1) in [(4, 28), (44, 68)]:
        for x in range(x0, x1):
            if rnd(x, 1, 487) < 0.5:
                cv.put(x, 41, SNOW_DIM)
                if rnd(x, 2, 489) < 0.3:
                    cv.put(x, 40, SNOW_MID)
    add_outline(cv, OUTLINE, alpha_min=210)
    return cv


# =========================================================================== #
#  BARE TREE
# =========================================================================== #
@prop("prop_bare_tree")
def prop_bare_tree():
    cv = Canvas(76, 124)
    ax, ay = 38, 121
    shadow_ellipse(cv, ax + 2, ay - 1, 24, 5, dens=0.55)
    # snow mound at the foot
    for x in range(ax - 20, ax + 21):
        t = (x + 0.5 - ax) / 20.0
        if abs(t) >= 1:
            continue
        top = ay - 7 * (1 - t * t) ** 0.7
        for y in range(int(top), ay + 3):
            if y < ay + 3:
                rel = (ay - y) / 8.0
                c = SNOW_MID if rel > 0.45 + 0.25 * t else (SNOW_DIM if rel > 0.15 else SNOW_SH)
                if rel > 0.8 and bayer(x, y, 1, 2) < 0.5:
                    c = SNOW_HI
                cv.put(x, y, c)
    # branches (thin first, trunk last)
    thin = [
        ([(12, 62), (5, 58), (2, 51)], 2.6, 1.2),
        ([(24, 78), (16, 82), (10, 80)], 2.4, 1.0),
        ([(18, 72), (22, 64), (21, 55)], 2.4, 1.0),
        ([(52, 74), (60, 75), (67, 72)], 2.4, 1.0),
        ([(58, 64), (56, 54), (59, 45)], 2.6, 1.0),
        ([(64, 56), (70, 57), (73, 52)], 2.0, 1.0),
        ([(30, 52), (36, 46), (40, 38), (45, 32)], 3.0, 1.2),
        ([(29, 64), (22, 58), (17, 48)], 2.6, 1.0),
        ([(26, 42), (19, 36), (15, 27)], 2.6, 1.0),
        ([(40, 38), (46, 28), (49, 20)], 2.6, 1.2),
        ([(52, 50), (60, 44), (62, 34)], 2.6, 1.0),
        ([(56, 38), (64, 32), (69, 22)], 2.2, 1.0),
        ([(60, 16), (64, 12), (65, 7)], 1.8, 1.0),
        ([(27, 30), (31, 22), (30, 14)], 2.2, 1.0),
        ([(49, 20), (46, 13), (48, 6)], 1.8, 1.0),
        ([(15, 27), (9, 24), (7, 18)], 2.0, 1.0),
        ([(69, 22), (72, 17), (71, 12)], 1.8, 1.0),
        ([(62, 34), (66, 29), (71, 28)], 1.8, 1.0),
        ([(33, 74), (41, 65), (44, 55)], 2.2, 1.0),
    ]
    for (pts, w0, w1) in thin:
        limb(cv, pts, w0, w1, WOOD, WOOD_HI, WOOD_D)
    # main limbs
    limb(cv, [(36, 97), (29, 88), (24, 78), (18, 72), (12, 62), (8, 52)], 5.0, 1.6, WOOD, WOOD_HI, WOOD_D)
    limb(cv, [(37, 91), (45, 82), (52, 74), (58, 64), (64, 56), (68, 44)], 5.0, 1.6, WOOD, WOOD_HI, WOOD_D)
    limb(cv, [(36, 86), (33, 74), (29, 64), (30, 52), (26, 42), (27, 30)], 4.4, 1.4, WOOD, WOOD_HI, WOOD_D)
    limb(cv, [(35, 78), (42, 68), (46, 58), (52, 50), (56, 38), (58, 26), (60, 16)], 4.4, 1.4, WOOD, WOOD_HI, WOOD_D)
    # trunk
    limb(cv, [(38, 122), (37, 112), (36, 103), (38, 94), (36, 86), (35, 78)], 11.0, 5.0, WOOD, WOOD_HI, WOOD_D)
    # trunk texture: bark grooves
    for y in range(80, 120):
        for x in range(31, 44):
            c = cv.get(x, y)
            if c[:3] == WOOD[:3] and (x + y * 2) % 7 == 0 and bayer(x, y, 1, 2) < 0.6:
                cv.put(x, y, WOOD_D)
            elif c[:3] == WOOD_D[:3] and (x * 2 + y) % 11 == 0 and bayer(x, y, 2, 1) < 0.4:
                cv.put(x, y, lighten(c))
    # roots flaring into the snow
    limb(cv, [(33, 119), (28, 121), (24, 122)], 4.0, 1.6, WOOD_D, WOOD, OUTLINE)
    limb(cv, [(42, 119), (47, 121), (51, 122)], 4.0, 1.6, WOOD_D, WOOD, OUTLINE)
    # snow resting on upward-facing edges
    for y in range(6, 118):
        for x in range(0, 76):
            c = cv.get(x, y)
            if c[:3] not in (WOOD[:3], WOOD_HI[:3], WOOD_D[:3]):
                continue
            if y >= 112:
                continue
            above = cv.get(x, y - 1)
            if above[3] == 0 or above[:3] in (WOOD[:3],):
                # only top surfaces of branches
                if above[3] == 0 and snoise(x * 0.4, y * 0.4, 491, 5.0) > 0.34:
                    cv.put(x, y, SNOW_HI if bayer(x, y, 2, 1) < 0.3 else SNOW_MID)
                elif above[:3] == WOOD[:3] and above[3] != 0 and snoise(x * 0.5, y * 0.5, 493, 4.0) > 0.55:
                    cv.put(x, y, SNOW_DIM)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# =========================================================================== #
#  TRASH BAGS
# =========================================================================== #
def _bag(cv, cx, cy, rx, ry, seed, base=SLATE_0, hi=SLATE_2, mid=SLATE_1, knot=True, snow=True):
    # body
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            dx = (x + 0.5 - cx) / rx
            dy = (y + 0.5 - cy) / ry
            if dx * dx + dy * dy > 1.0:
                continue
            c = base
            # big soft highlight upper-left
            if dx < -0.12 and dy < 0.1 and dx * dx + dy * dy < 0.72:
                c = mid
            if dx < -0.32 and dy < -0.18 and dx * dx + dy * dy < 0.40:
                c = hi if bayer(x, y, seed, 2) < 0.5 else mid
            if dx > 0.3 or dy > 0.45:
                c = darken(base)
            # plastic folds
            fold = snoise((dx + 1) * 2.4, (dy + 1) * 2.4, seed, 2.0)
            if fold > 0.62 and dx < 0.35:
                c = mid if c == base else (hi if bayer(x, y, 2, 1) < 0.4 else mid)
            elif fold < 0.34 and dy > -0.2:
                c = darken(c)
            # crease lines
            if abs(dy - (dx * 0.5 - 0.1)) < 0.07 and bayer(x, y, 1, 3) < 0.6:
                c = darken(c)
            # bottom shadow
            if dy > 0.68:
                c = darken(base)
            cv.put(x, y, c)
    # tied knot + ears on top
    if knot:
        kx, ky = int(cx + rx * 0.15), int(cy - ry - 1)
        cv.fill_ellipse(kx, ky, rx * 0.22, max(1.6, ry * 0.2), mid)
        cv.fill_ellipse(kx - 1, ky - 1, rx * 0.14, max(1.0, ry * 0.13), hi)
        cv.line(kx - 1, ky - 2, kx - int(rx * 0.5), ky - int(ry * 0.35), base)
        cv.line(kx + 1, ky - 2, kx + int(rx * 0.45), ky - int(ry * 0.3), base)
        cv.line(kx - 1, ky - 3, kx - int(rx * 0.55), ky - int(ry * 0.42), mid)
    if snow:
        for y in range(int(cy - ry) - 1, int(cy - ry) + 3):
            for x in range(int(cx - rx), int(cx + rx) + 1):
                if cv.get(x, y)[3] and rnd(x, y, seed + 5) < 0.3 and (x + y) % 3 != 0:
                    cv.put(x, y, SNOW_MID if bayer(x, y, 1, 2) < 0.5 else SNOW_DIM)


@prop("prop_trashbags")
def prop_trashbags():
    cv = Canvas(58, 50)
    shadow_ellipse(cv, 30, 44, 24, 5.5, dens=0.6)
    # back bag first, then the front two, one green, one split open
    _bag(cv, 28, 25, 9, 9, 501, base=SLATE_0, mid=SLATE_1, hi=SLATE_2, snow=True)
    _bag(cv, 36, 36, 11, 10, 503, base=GREEN_D, mid=GREEN, hi=GREEN_HI, snow=True)
    _bag(cv, 17, 36, 11.5, 11, 505, base=SLATE_0, mid=SLATE_1, hi=SLATE_2, snow=False)
    # split-open bag: dark hole with rubbish spilling out
    for (x, y) in [(11, 42), (12, 43), (13, 43), (14, 44), (15, 44), (16, 45), (10, 44), (12, 45), (18, 45)]:
        cv.put(x, y, CARD_HI if (x + y) % 3 else CARD)
    for (x, y, c) in [(8, 43, RED_D), (9, 43, RED), (19, 46, METAL_HI), (20, 46, METAL), (21, 45, METAL_HI), (17, 43, AMBER_D), (7, 45, CARD), (23, 44, CARD_HI)]:
        cv.put(x, y, c)
    # snow dusting across the tops
    for x in range(8, 48):
        for y in range(24, 29):
            if cv.get(x, y)[3] and rnd(x, y, 507) < 0.18:
                cv.put(x, y, SNOW_MID if bayer(x, y, 2, 1) < 0.5 else SNOW_DIM)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# =========================================================================== #
#  SCRAP PILE
# =========================================================================== #
@prop("prop_scrap_pile")
def prop_scrap_pile():
    cv = Canvas(74, 58)
    shadow_ellipse(cv, 38, 53, 29, 6, dens=0.6)
    # bent corrugated sheet leaning in the back
    sheet = [(16, 28), (30, 18), (60, 24), (46, 36)]
    cv.fill_poly(sheet, SLATE_2)
    for i, off in enumerate(range(0, 28, 4)):
        cv.line(16 + off * 0.55, 28 - off * 0.28 + i * 0.9, 46 + off * 0.55, 36 - off * 0.28 + i * 0.9, SLATE_3 if i % 2 == 0 else SLATE_1)
    # rust patches on the sheet
    for y in range(16, 38):
        for x in range(14, 62):
            c = cv.get(x, y)
            if c[:3] in (SLATE_2[:3], SLATE_3[:3], SLATE_1[:3]) and fbm(x * 0.8, y * 0.8, 511, 4.0, 2) > 0.62:
                cv.put(x, y, RUST_D if bayer(x, y, 2, 1) < 0.6 else RUST)
    # car door panel leaning in front
    door = [(26, 34), (50, 29), (55, 45), (31, 50)]
    cv.fill_poly(door, TEAL_D)
    for y in range(28, 51):
        for x in range(24, 57):
            c = cv.get(x, y)
            if c[:3] in (TEAL_D[:3],):
                if 30 <= x <= 42 and 35 <= y <= 43 and (x + y) % 5 == 0:
                    c = GLASS if bayer(x, y, 1, 2) < 0.5 else GLASS_D
                elif fbm(x * 0.7, y * 0.9, 513, 3.5, 2) > 0.62:
                    c = RUST_D if bayer(x, y, 2, 2) < 0.6 else RUST
                cv.put(x, y, c)
    cv.line(26, 34, 50, 29, GLASS_HI)
    cv.line(31, 50, 55, 45, OUTLINE)
    # old tyre on the left
    cv.fill_ellipse(19, 42, 12.0, 9.0, NIGHT)
    cv.fill_ellipse(20, 43, 10.0, 7.2, SLATE_1)
    for a in range(0, 360, 30):
        rx_ = 20 + math.cos(math.radians(a)) * 9.0
        ry_ = 43 + math.sin(math.radians(a)) * 6.4
        cv.put(int(rx_), int(ry_), SLATE_2 if bayer(int(rx_), int(ry_), 1, 1) < 0.6 else SLATE_0)
    cv.fill_ellipse(20, 42.4, 6.2, 4.0, SLATE_0)
    cv.fill_ellipse(20, 42.2, 5.0, 3.1, NIGHT)
    cv.fill_ellipse(19.2, 41.6, 4.2, 2.4, SLATE_1)
    # pipe running across
    for i in range(0, 30):
        x = 24 + i
        y = int(round(41 + i * 0.45 - 0.001 * i * i))
        for k in range(3):
            c = METAL_HI if k == 0 else (METAL if k == 1 else METAL_D)
            if 20 <= i <= 26:
                c = RUST_HI if k == 0 else RUST_D
            cv.put(x, y + k, c)
    # hubcap
    cv.fill_ellipse(46, 46, 6.0, 3.6, METAL_D)
    cv.fill_ellipse(46, 45.2, 5.2, 3.0, METAL_HI)
    cv.fill_ellipse(45.2, 44.6, 3.6, 2.0, METAL_LT)
    cv.fill_ellipse(46, 45.0, 1.6, 1.0, METAL_D)
    # bent rebar curls
    for (pts) in [[(10, 34), (13, 28), (19, 26), (24, 29)], [(56, 28), (62, 24), (68, 26), (70, 32)], [(34, 22), (36, 16), (41, 14)]]:
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            for t in range(0, 11):
                x = int(round(x0 + (x1 - x0) * t / 10.0))
                y = int(round(y0 + (y1 - y0) * t / 10.0))
                cv.put(x, y, RUST_HI if (t + x) % 3 else RUST)
    # wood offcuts in front
    for (x0, y0, x1, y1) in [(6, 49, 22, 45), (52, 51, 68, 47), (30, 52, 40, 49)]:
        cv.line(x0, y0, x1, y1, WOOD)
        cv.line(x0, y1 - 1, x0, y0, WOOD_D)
        cv.line(x0, y0 - 2, x1, y1 - 2, WOOD_HI)
    # snow dusting
    for y in range(12, 52):
        for x in range(2, 72):
            if cv.get(x, y)[3] and rnd(x, y, 515) < 0.10:
                cv.put(x, y, SNOW_MID if bayer(x, y, 1, 2) < 0.5 else SNOW_DIM)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# =========================================================================== #
#  CHAIN-LINK FENCE
# =========================================================================== #
@prop("prop_chain_fence")
def prop_chain_fence():
    cv = Canvas(68, 84)
    shadow_ellipse(cv, 35, 79, 31, 4.5, dens=0.5)
    # posts (left taller/farther, right slightly lower)
    post_L, post_R = 7, 60
    top_L, top_R = 15, 9
    bot_L, bot_R = 78, 72

    def top_y(x):
        return top_L + (top_R - top_L) * (x - post_L) / (post_R - post_L)

    # concrete footings
    for (px, by) in [(post_L, bot_L), (post_R, bot_R)]:
        cv.fill_rect(px - 4, by, px + 5, by + 4, CONCRETE_D)
        cv.fill_rect(px - 4, by, px - 2, by + 4, CONCRETE)
        cv.fill_rect(px - 4, by, px + 5, by, CONCRETE_HI)
        for k in range(-3, 6):
            if rnd(k, 1, px) < 0.5:
                cv.put(px + k, by + 5, SNOW_DIM)
    # chain-link mesh (transparent between wires)
    for x in range(post_L + 2, post_R):
        ty = top_y(x) + 3
        byy = bot_L - 4 + (bot_R - bot_L) * (x - post_L) / (post_R - post_L)
        for y in range(int(ty), int(byy) + 1):
            # torn hole near the lower right
            d = ((x - 46) / 8.0) ** 2 + ((y - 60) / 7.0) ** 2
            if d < 1.0:
                continue
            if (x + y * 2) % 6 == 0 or (x - y * 2) % 6 == 0:
                c = METAL_HI if bayer(x, y, 1, 2) < 0.5 else SLATE_3
                if y > 58 and bayer(x, y, 2, 1) < 0.3:
                    c = RUST
                cv.put(x, y, c)
    # bent wire ends around the tear
    for (x, y, c) in [(38, 58, METAL_HI), (39, 57, METAL_HI), (40, 56, SLATE_3), (53, 61, METAL_HI), (54, 62, SLATE_3), (47, 53, METAL_HI), (46, 68, SLATE_3), (37, 64, METAL_HI)]:
        cv.put(x, y, c)
    # posts
    for (px, ty, by) in [(post_L, top_L, bot_L), (post_R, top_R, bot_R)]:
        for y in range(ty, by + 1):
            cv.put(px - 1, y, METAL_HI if (y // 11) % 2 else METAL)
            cv.put(px, y, METAL)
            cv.put(px + 1, y, METAL_D)
            if y > by - 9 and rnd(px, y, 521) < 0.4:
                cv.put(px, y, RUST)
            if y > by - 5:
                cv.put(px - 1, y, RUST_D); cv.put(px + 1, y, RUST_D)
        # cap
        cv.put(px - 1, ty - 1, METAL_LT); cv.put(px, ty - 1, METAL_HI); cv.put(px + 1, ty - 1, METAL_D)
        cv.put(px, ty - 2, SNOW_MID); cv.put(px - 1, ty - 2, SNOW_HI)
    # top rail + bottom tension wire, following the slope
    for x in range(post_L, post_R + 1):
        ty = int(round(top_y(x)))
        cv.put(x, ty, METAL_HI); cv.put(x, ty + 1, METAL_D)
        if x % 5 != 0 and rnd(x, 1, 523) < 0.55:
            cv.put(x, ty - 1, SNOW_MID if bayer(x, ty, 2, 1) < 0.5 else SNOW_HI)
        byy = int(round(bot_L - 4 + (bot_R - bot_L) * (x - post_L) / (post_R - post_L)))
        cv.put(x, byy, METAL_D)
    # clip-on warning tag on the left post
    cv.fill_rect(post_L + 3, 30, post_L + 11, 38, AMBER_D)
    cv.rect(post_L + 3, 30, post_L + 11, 38, OUTLINE)
    cv.put(post_L + 7, 34, NIGHT); cv.put(post_L + 7, 33, NIGHT); cv.put(post_L + 7, 35, NIGHT); cv.put(post_L + 6, 34, NIGHT); cv.put(post_L + 8, 34, NIGHT)
    cv.put(post_L + 6, 32, AMBER_HI); cv.put(post_L + 7, 36, AMBER_HI)
    # snow at the footings
    for x in range(2, 66):
        if rnd(x, 3, 525) < 0.4:
            cv.put(x, 81 + (x % 3 == 0), SNOW_DIM)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# =========================================================================== #
#  STORE SIGN 24H
# =========================================================================== #
@prop("prop_store_sign")
def prop_store_sign():
    cv = Canvas(100, 60)
    shadow_ellipse(cv, 52, 56, 32, 4.5, dens=0.55)
    # two posts with concrete footings
    for px in (22, 74):
        for y in range(30, 56):
            cv.put(px - 1, y, METAL_HI if (px == 22 and (y // 8) % 2) else METAL)
            cv.put(px, y, METAL)
            cv.put(px + 1, y, METAL_D)
            if y > 48 and rnd(px, y, 531) < 0.4:
                cv.put(px, y, RUST)
        cv.fill_rect(px - 4, 53, px + 4, 57, CONCRETE_D)
        cv.fill_rect(px - 4, 53, px - 2, 57, CONCRETE)
        cv.fill_rect(px - 4, 53, px + 4, 53, CONCRETE_HI)
        for k in range(-4, 5):
            if rnd(k, 2, px) < 0.55:
                cv.put(px + k, 58, SNOW_DIM)
        # snow on the post bracket
        cv.put(px, 38, SNOW_MID); cv.put(px - 1, 38, SNOW_HI)
    # board
    bx0, by0, bx1, by1 = 8, 5, 91, 38
    for y in range(by0, by1 + 1):
        for x in range(bx0, bx1 + 1):
            edge = x in (bx0, bx1) or y in (by0, by1)
            inner = x in (bx0 + 1, bx1 - 1) or y in (by0 + 1, by1 - 1)
            if edge:
                c = OUTLINE
            elif inner:
                c = AMBER if (x + y) % 5 else AMBER_D
            else:
                # dark teal sign field with faint horizontal pinstripes
                c = TEAL_D if bayer(x, y, 1, 2) < 0.6 else SLATE_1
                if (y - by0) % 3 == 0 and bayer(x, y, 2, 1) < 0.4:
                    c = SLATE_1
                # worn scratches
                if rnd(x, y, 533) > 0.955:
                    c = SLATE_2
            cv.put(x, y, c)
    # big readable 24H, with a warm shadow and glint
    tx = 28
    ty = 11
    draw_text(cv, tx + 2, ty + 2, "24H", AMBER_D, scale=4, spacing=2)
    draw_text(cv, tx, ty, "24H", AMBER_HI, scale=4, spacing=2)
    # bright core pixels on the top edges of the letters
    for y in range(ty, ty + 20):
        for x in range(tx, tx + 52):
            c = cv.get(x, y)
            if c[:3] == AMBER_HI[:3] and cv.get(x, y - 1)[:3] != AMBER_HI[:3] and bayer(x, y, 2, 1) < 0.6:
                cv.put(x, y, FIRE)
    # small "OPEN" sub-sign plate
    cv.fill_rect(40, 41, 58, 47, SLATE_2)
    cv.rect(40, 41, 58, 47, OUTLINE)
    draw_text(cv, 42, 42, "OPEN", SNOW_HI, scale=1, spacing=1)
    # hanging icicles along the bottom edge
    for ix in range(12, 90, 7):
        ln = 1 + int(rnd(ix, 1, 535) * 3)
        for k in range(ln):
            if cv.get(ix, by1 + 1 + k)[3] == 0:
                cv.put(ix, by1 + 1 + k, ICE_HI if k == 0 else GLASS_HI)
    # snow along the top edge of the board
    for x in range(bx0, bx1 + 1):
        t = 1 + int(rnd(x, 2, 537) * 2.4)
        for k in range(t):
            c = SNOW_HI if k == t - 1 else (SNOW_MID if k > 0 else SNOW_DIM)
            cv.put(x, by0 - 1 - k, c)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# =========================================================================== #
#  STREET SIGN
# =========================================================================== #
@prop("prop_street_sign")
def prop_street_sign():
    cv = Canvas(40, 76)
    ax = 20
    shadow_ellipse(cv, ax + 2, 72, 9, 3.2, dens=0.55)
    # concrete foot
    cv.fill_rect(ax - 5, 69, ax + 5, 73, CONCRETE_D)
    cv.fill_rect(ax - 5, 69, ax - 3, 73, CONCRETE)
    cv.fill_rect(ax - 5, 69, ax + 5, 69, CONCRETE_HI)
    for k in range(-4, 5):
        if rnd(k, 1, 541) < 0.5:
            cv.put(ax + k, 74, SNOW_DIM)
    # pole
    for y in range(22, 70):
        cv.put(ax - 1, y, METAL_HI if (y // 10) % 2 else METAL)
        cv.put(ax, y, METAL)
        cv.put(ax + 1, y, METAL_D)
        if y > 60 and rnd(ax, y, 543) < 0.45:
            cv.put(ax, y, RUST)
    # main street-name plate
    px0, py0, px1, py1 = 3, 6, 37, 25
    for y in range(py0, py1 + 1):
        for x in range(px0, px1 + 1):
            if x in (px0, px1) or y in (py0, py1):
                c = OUTLINE
            elif x in (px0 + 1, px1 - 1) or y in (py0 + 1, py1 - 1):
                c = SNOW_DIM
            else:
                c = GLASS if bayer(x, y, 1, 2) < 0.6 else TEAL
                if rnd(x, y, 545) > 0.94:
                    c = TEAL_D
                if fbm(x * 0.9, y * 0.9, 547, 3.0, 2) > 0.62:
                    c = RUST_D if bayer(x, y, 2, 1) < 0.4 else TEAL_D
            cv.put(x, y, c)
    draw_text(cv, 8, 13, "5TH ST", SNOW_HI, scale=1, shadow=SLATE_0)
    # bolt heads
    for (bx_, by_) in [(px0 + 2, py0 + 2), (px1 - 2, py0 + 2), (px0 + 2, py1 - 2), (px1 - 2, py1 - 2)]:
        cv.put(bx_, by_, METAL_HI)
    # lower district plate
    qx0, qy0, qx1, qy1 = 9, 28, 31, 40
    for y in range(qy0, qy1 + 1):
        for x in range(qx0, qx1 + 1):
            if x in (qx0, qx1) or y in (qy0, qy1):
                c = OUTLINE
            elif x in (qx0 + 1, qx1 - 1) or y in (qy0 + 1, qy1 - 1):
                c = SLATE_2
            else:
                c = SLATE_1 if bayer(x, y, 2, 1) < 0.55 else SLATE_2
            cv.put(x, y, c)
    draw_text(cv, 12, 31, "GH-7", PLASTER_HI, scale=1, shadow=SLATE_0)
    # snow caps on both plates
    for (x0, x1, ytop) in [(px0, px1, py0), (qx0, qx1, qy0)]:
        for x in range(x0 + 1, x1):
            t = 1 + int(rnd(x, 3, 549) * 2.2)
            for k in range(t):
                cv.put(x, ytop - 1 - k, SNOW_HI if k == t - 1 else SNOW_MID)
    for (ix, ln) in [(6, 2), (14, 3), (25, 2), (33, 3), (12, 2), (28, 2)]:
        for k in range(ln):
            if cv.get(ix, 25 + 1 + k)[3] == 0:
                cv.put(ix, 25 + 1 + k, ICE_HI if k == 0 else GLASS_HI)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# =========================================================================== #
#  AWNING
# =========================================================================== #
@prop("prop_awning")
def prop_awning():
    cv = Canvas(80, 52)
    shadow_ellipse(cv, 41, 48, 34, 4.5, dens=0.5, color_a=SLATE_0, color_b=SLATE_1)
    # support posts and brackets
    for px in (8, 71):
        for y in range(28, 49):
            cv.put(px, y, METAL_HI if (x_ok(px, y)) else METAL)
            cv.put(px + 1, y, METAL_D)
            cv.put(px + 2, y, METAL)
        cv.fill_rect(px - 2, 48, px + 4, 49, METAL_D)
    # diagonal brackets
    cv.line(8, 34, 17, 22, METAL_D); cv.line(8, 35, 17, 23, METAL)
    cv.line(73, 34, 64, 22, METAL_D); cv.line(73, 35, 64, 23, METAL)
    # fabric canopy: top edge y=6 spans x 14..66, bottom edge y=26 spans x 4..76
    for y in range(6, 27):
        t = (y - 6) / 20.0
        xl = 14 - 10 * t
        xr = 66 + 10 * t
        for x in range(int(math.floor(xl)), int(math.ceil(xr)) + 1):
            if x < xl or x > xr:
                continue
            stripe = ((x - 4) // 9) % 2
            base = RED if stripe == 0 else PLASTER
            dark = RED_D if stripe == 0 else PLASTER_D
            hi = RED_HI if stripe == 0 else SNOW_MID
            c = base if bayer(x, y, 1, 2) < 0.62 else dark
            # top lit band / bottom shade
            if y < 9:
                c = hi if bayer(x, y, 2, 1) < 0.6 else base
            elif y > 22:
                c = dark if bayer(x, y, 1, 3) < 0.65 else base
            # fold lines at stripe boundaries
            if (x - 4) % 9 == 0:
                c = dark
            elif (x - 4) % 9 == 1 and y < 22:
                c = lighten(c) if bayer(x, y, 3, 1) < 0.45 else c
            # rain streaks
            if snoise(x * 0.35, y * 1.6, 551, 2.5) > 0.64:
                c = dark
            cv.put(x, y, c)
    # scalloped valance under the bottom edge
    for x in range(4, 77):
        seg = (x - 4) // 9
        local = (x - 4) % 9
        depth = 3 + (2 if 2 <= local <= 6 else 0) + (1 if local == 4 else 0)
        stripe = seg % 2
        base = RED_D if stripe == 0 else PLASTER_D
        for k in range(depth):
            c = base if k < depth - 1 else OUTLINE
            if k == 0 and stripe == 1:
                c = PLASTER
            cv.put(x, 27 + k, c)
        if local in (0, 8):
            cv.put(x, 27, OUTLINE)
    # edge shadow at the top + snow on the ridge
    for x in range(14, 67):
        cv.put(x, 6, OUTLINE)
        t = 1 + int(rnd(x, 3, 553) * 3)
        for k in range(t):
            cv.put(x, 5 - k, SNOW_HI if k == t - 1 else SNOW_MID)
    for (ix, ln) in [(10, 2), (24, 3), (38, 2), (52, 3), (66, 2)]:
        for k in range(ln):
            if cv.get(ix, 27 + 5 + k)[3] == 0:
                cv.put(ix, 27 + 5 + k, ICE_HI if k == 0 else GLASS_HI)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


def x_ok(px, y):
    return (y // 9) % 2 == 0


# =========================================================================== #
#  BENCH
# =========================================================================== #
@prop("prop_bench")
def prop_bench():
    cv = Canvas(68, 50)
    shadow_ellipse(cv, 36, 46, 27, 4.5, dens=0.55)
    # back posts / armrest uprights (iron)
    for (px, y0, y1) in [(12, 17, 38), (55, 19, 40)]:
        for y in range(y0, y1 + 1):
            cv.put(px, y, METAL_HI if (y // 7) % 2 else METAL)
            cv.put(px + 1, y, METAL_D)
            cv.put(px + 2, y, METAL)
    # backrest slats
    for (y0, y1) in [(9, 16), (20, 27)]:
        for y in range(y0, y1 + 1):
            for x in range(11, 59):
                if x < 12 + (y - y0) * 0.1:
                    continue
                c = WOOD_HI if y == y0 else (WOOD if y < y1 - 1 else WOOD_D)
                if (x - 11) % 8 == 0:
                    c = WOOD_D
                g = snoise(x * 0.5, y * 1.3, 561 + y0, 2.4)
                if g > 0.64:
                    c = WOOD
                elif g < 0.34 and y < y1 - 1:
                    c = lighten(c)
                cv.put(x, y, c)
        cv.line(11, y0, 11, y1, OUTLINE); cv.line(58, y0, 58, y1, WOOD_D)
    # snow on the top slat
    for x in range(12, 59):
        for y in range(6, 10):
            if rnd(x, y, 563) < 0.55:
                cv.put(x, y, SNOW_HI if y < 8 and bayer(x, y, 1, 2) < 0.5 else SNOW_MID)
                if y == 6 and rnd(x, y, 565) < 0.35:
                    cv.put(x, y, SNOW_DIM)
    # seat slats (slightly iso-skewed parallelogram)
    for y in range(29, 37):
        for x in range(6, 62):
            topx = 6 + (y - 29) * 1.2
            botx = 6 + (y - 29) * 1.2
            if x < topx or x > 62 - (y - 29) * 0.4:
                continue
            fr = (y - 29) % 4
            c = WOOD_HI if fr == 0 else (WOOD if fr < 3 else WOOD_D)
            if (x - 6) % 9 == 0:
                c = WOOD_D
            g = snoise(x * 0.45, y * 1.3, 567, 2.4)
            if g > 0.64:
                c = WOOD
            elif g < 0.34 and fr < 2:
                c = WOOD_LT
            # snow drift across the middle of the seat
            if snoise(x * 0.3, y * 0.6, 569, 6.0) > 0.48 and rnd(x, y, 571) < 0.72:
                c = SNOW_MID if bayer(x, y, 2, 1) < 0.55 else SNOW_HI
            cv.put(x, y, c)
    cv.line(6, 29, 11, 37, OUTLINE)
    cv.line(6, 36, 11, 37, OUTLINE)
    cv.line(62, 29, 60, 37, OUTLINE)
    # front legs and iron armrests
    for (px, y0, y1) in [(13, 36, 46), (56, 37, 46)]:
        for y in range(y0, y1 + 1):
            cv.put(px, y, METAL_HI if (y // 7) % 2 else METAL)
            cv.put(px + 1, y, METAL_D)
            cv.put(px + 2, y, METAL)
    # curved armrests
    for (pts) in [[(12, 26), (8, 27), (6, 30), (7, 33)], [(56, 28), (60, 29), (62, 32), (61, 35)]]:
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            cv.line(x0, y0, x1, y1, METAL_HI)
            cv.line(x0, y0 + 1, x1, y1 + 1, METAL_D)
    # snow at the feet
    for x in range(4, 66):
        if rnd(x, 1, 573) < 0.38:
            cv.put(x, 46, SNOW_DIM)
            if rnd(x, 2, 575) < 0.3:
                cv.put(x, 45, SNOW_MID)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# =========================================================================== #
#  FX SPRITES
# =========================================================================== #
def fx_selection_ring():
    w, h = 64, 36
    cv = Canvas(w, h)
    oy = 2
    # core diamond outline from the 64x32 tile silhouette
    edge = set()
    for y in range(32):
        k = y if y <= 15 else 31 - y
        half = 2 * k + 1
        x0, x1 = 32 - half, 32 + half - 1
        edge.add((x0, y)); edge.add((x1, y))
        if y < 16:
            edge.add((x0 + 1, y)); edge.add((x1 - 1, y))
        else:
            edge.add((x0, y)); edge.add((x1, y))
    # walk all boundary pixels: outer glow ring + bright core
    for (x, y) in edge:
        cv.put(x, y + oy, AMBER_HI)
        # bright corners
        if y in (0, 31) or y in (15, 16):
            cv.put(x, y + oy, FIRE)
    for (x, y) in edge:
        for dx, dy in ((0, -1), (0, 1), (-1, 0), (1, 0)):
            nx, ny = x + dx, y + dy
            if any((nx, ny) == e for e in edge):
                continue
            if bayer(nx, ny, 1, 2) < 0.55:
                cv.put(nx, ny + oy, AMBER if bayer(nx, ny, 2, 1) < 0.55 else AMBER_D)
    # tiny corner sparkles
    for (x, y) in [(31, 0), (32, 0), (31, 31), (32, 31), (0, 15), (1, 16), (62, 16), (63, 15)]:
        cv.put(x, y + oy, FIRE)
    return cv


def fx_glow():
    w = h = 128
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = img.load()
    for y in range(h):
        for x in range(w):
            dx = (x + 0.5 - w / 2) / (w / 2)
            dy = (y + 0.5 - h / 2) / (h / 2)
            r = math.sqrt(dx * dx + dy * dy)
            if r >= 1.0:
                continue
            a = (1.0 - r) ** 2.0
            a = min(1.0, a * 1.15)
            # quantise alpha to 16 levels for a pixel-art feel
            alpha = int(round(a * 16) / 16 * 235)
            if alpha <= 0:
                continue
            if r < 0.18:
                c = (255, 231, 160)       # FIRE
            elif r < 0.42:
                c = (255, 187, 92)        # AMBER_HI
            elif r < 0.68:
                c = (224, 138, 46)        # AMBER
            else:
                c = (143, 79, 28)         # AMBER_D
            px[x, y] = (c[0], c[1], c[2], alpha)
    return img


def fx_snowflake():
    cv = Canvas(4, 4)
    pts = [(1, 0), (0, 1), (1, 1), (2, 1), (3, 1), (1, 2), (2, 2), (3, 2), (2, 3), (0, 2)]
    for (x, y) in pts:
        cv.put(x, y, SNOW_HI if (x + y) % 3 else SNOW_MID)
    # brighter inner cross
    cv.put(1, 1, SNOW_HI); cv.put(2, 1, SNOW_HI); cv.put(1, 2, SNOW_HI); cv.put(2, 2, SNOW_HI)
    return cv


def fx_smoke_puff():
    cv = Canvas(32, 32)
    # overlapping puffs: (cx, cy, rx, ry) forming a rising billow
    blobs = [(16, 20, 9.6, 8.0), (9.5, 21, 6.0, 5.2), (22.5, 21, 6.4, 5.4), (11.5, 14, 5.8, 5.0),
             (20.5, 13, 5.8, 5.0), (16, 9, 4.6, 4.0), (6.5, 16, 3.0, 2.8), (26.0, 16, 3.0, 2.6)]
    for y in range(32):
        for x in range(32):
            best = 0.0
            for (bx, by, brx, bry) in blobs:
                d = ((x + 0.5 - bx) / brx) ** 2 + ((y + 0.5 - by) / bry) ** 2
                if d < 1.0:
                    best = max(best, 1.0 - d)
            if best <= 0.0:
                continue
            n = snoise(x * 0.30, y * 0.30, 581, 5.0)
            # light comes from the upper-left; billows get a bright crown and shaded belly
            light = 0.48 + 0.30 * best + 0.30 * (-(x + 0.5 - 16) / 16.0) * 0.6 + 0.30 * (-(y + 0.5 - 16) / 16.0) * 0.65 + 0.22 * (n - 0.5)
            c = ramp_lite(light, (0.32, 0.44, 0.55, 0.66), (SLATE_2, SLATE_3, SLATE_4, SNOW_SH, SNOW_DIM), x, y, 1, 2, band=0.045)
            # billow creases between overlapping puffs
            if best < 0.20:
                # outer rim: dither the edge into transparency
                if bayer(x, y, 2, 1) > 0.42 + best * 2.0:
                    continue
                cv.put(x, y, (c[0], c[1], c[2], 110))
            elif best < 0.42:
                cv.put(x, y, (c[0], c[1], c[2], 170))
            else:
                cv.put(x, y, (c[0], c[1], c[2], 210))
    # carved highlights on the lit crowns of each billow
    for (x, y) in [(9, 12), (10, 11), (13, 8), (14, 7), (20, 10), (21, 9), (16, 5), (7, 16), (24, 15)]:
        if cv.get(x, y)[3]:
            cv.put(x, y, (SNOW_HI[0], SNOW_HI[1], SNOW_HI[2], 225))
    # darker underside pixels
    for (x, y) in [(10, 25), (15, 27), (16, 28), (22, 26), (25, 23), (19, 26), (8, 23)]:
        if cv.get(x, y)[3]:
            cv.put(x, y, (SLATE_1[0], SLATE_1[1], SLATE_1[2], 200))
    return cv


# register FX through a small wrapper so the aggregator can pick them up too
try:
    from propkit import PROP_FUNCS as _PF
    _PF["fx_selection_ring"] = fx_selection_ring
    _PF["fx_glow"] = fx_glow
    _PF["fx_snowflake"] = fx_snowflake
    _PF["fx_smoke_puff"] = fx_smoke_puff
except Exception:
    pass
