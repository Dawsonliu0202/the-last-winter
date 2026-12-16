#!/usr/bin/env python3
"""gen_icons.py — 32x32 HUD / function icons + 48x48 moodle badge.

Style rules shared by every icon:
  * drawn 1:1, baked 1px INK0 (#10161d) outline around every silhouette
  * top-left warm lamplight highlight, bottom-right cool shadow, dither on larger faces
  * palette limited to the kit palette (core + documented derived tints)
"""

from __future__ import annotations

import math

from PIL import Image, ImageDraw

from pixel_kit import (
    AMBER, AMBER_DK, AMBER_HI, BRASS, BRASS_DK, CARD, CARD_DK, CARD_LT, COLD, COLD_DK, COLD_HI, COLD_LT,
    COPPER, COPPER_DK, COPPER_HI, COPPER_LT, CREAM, CREAM_DK, CREAM_LT, FIRE, GLASS_HI, GREEN, GREEN_DK,
    GREEN_HI, GREEN_LT, HAM, HAM_DK, HAM_LT, INK, INKB, INK0, INK_SOFT, LEATHER, LEATHER_DK, LEATHER_HI,
    LEATHER_LT, PAPER0, PAPER1, PAPER2, PAPER_HI, PAPER_LO, RED, RED_DK, RED_LT, RUST, RUST_DK, RUST_LT,
    SKIN, SKIN_DK, SKIN_HI, SKIN_LT, SNOW, STEEL0, STEEL1, STEEL2, STEEL3, STEEL_DEEP, STEEL_HI, WOOD,
    WOOD_DK, WOOD_HI, WOOD_LT, canvas, circle, dither, ellipse, hline, line, outline, poly, put, rand01,
    rect, register, rivet, solid, vline,
)

T = (0, 0, 0, 0)


# ---------------------------------------------------------------------------
# helpers
# ---------------------------------------------------------------------------


def _dither_where(img, fn, color, phase=0):
    for y in range(img.height):
        for x in range(img.width):
            if img.getpixel((x, y))[3] == 0:
                continue
            if fn(x, y) and (x + y + phase) % 2 == 0:
                img.putpixel((x, y), color)


def _dither_box(img, box, color, phase=0):
    x0, y0, x1, y1 = box
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if img.getpixel((x, y))[3] and (x + y + phase) % 2 == 0:
                img.putpixel((x, y), color)


def _pie(img, cx, cy, rx, ry, start, end, color):
    m = Image.new("L", img.size, 0)
    ImageDraw.Draw(m).pieslice((cx - rx, cy - ry, cx + rx, cy + ry), start=start, end=end, fill=255)
    img.paste(solid(img.size, color), mask=m)


def _spark(img, x, y, color, core=None):
    """4-point pixel sparkle (3x3 plus + 1px arms)."""
    for dx, dy in [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)]:
        put(img, x + dx, y + dy, color)
    if core is not None:
        put(img, x, y, core)


def _z_glyph(img, x0, y0, x1, y1, base, hi, lo):
    """A crisp 2px-stem pixel Z: top bar, 45-degree diagonal, bottom bar."""
    rect(img, x0, y0, x1, y0 + 1, base)
    hline(img, x0, x1, y0, hi)
    n = y1 - y0 - 3
    for i in range(n):
        y = y0 + 2 + i
        x = x1 - 2 - i
        put(img, x, y, base)
        put(img, x + 1, y, lo if i % 3 == 2 else base)
        if i % 4 == 1:
            put(img, x, y, hi)
    rect(img, x0, y1 - 1, x1, y1, base)
    hline(img, x0, x1, y1, lo)
    hline(img, x0, x1, y1 - 1, base)
    put(img, x0, y1, lo)
    put(img, x1, y0 + 1, lo)


def _small_z(img, x0, y0, x1, y1, base, hi, lo):
    """Compact 1px Z for the smallest 'z'."""
    hline(img, x0, x1, y0, hi)
    n = y1 - y0 - 1
    for i in range(n):
        x = x1 - 1 - i
        y = y0 + 1 + i
        put(img, x, y, base)
        if i % 2 == 0:
            put(img, x - 1, y, base)
    rect(img, x0, y1 - 1, x1, y1, base)
    hline(img, x0, x1, y1, lo)


# ---------------------------------------------------------------------------
# 1 health — stitched red heart with a snow-white medic cross
# ---------------------------------------------------------------------------


def icon_health():
    img = canvas(32, 32)
    ellipse(img, 11, 12, 6.5, 6.5, RED)
    ellipse(img, 21, 12, 6.5, 6.5, RED)
    poly(img, [(4.8, 15), (27.2, 15), (16, 29)], RED)
    # shading: right half + low tip
    _dither_where(img, lambda x, y: x >= 16, RED_DK, phase=0)
    _dither_where(img, lambda x, y: y >= 24, RED_DK, phase=1)
    for i, x in enumerate(range(16, 26)):
        pass
    # solid dark tip edge
    for x, y in [(16, 28), (19, 26), (22, 23), (13, 27), (12, 26)]:
        put(img, x, y, RED_DK)
    # lamp-lit left lobe
    for p in [(7, 10), (8, 9), (9, 8), (10, 8), (7, 12), (8, 12), (7, 11)]:
        put(img, p[0], p[1], RED_LT)
    put(img, 8, 9, HAM_LT)
    put(img, 9, 8, HAM_LT)
    # snow cross patch
    rect(img, 20, 7, 21, 13, SNOW)
    rect(img, 17, 9, 24, 10, SNOW)
    for p in [(20, 13), (21, 13), (24, 10)]:
        put(img, p[0], p[1], PAPER1)
    put(img, 17, 9, GLASS_HI)
    put(img, 20, 7, GLASS_HI)
    # tiny hanging stitch marks down the middle seam
    for p in [(15, 15), (16, 19), (14, 16)]:
        put(img, p[0], p[1], RED_DK)
    put(img, 16, 22, RED_LT)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 2 hunger — steaming tin bowl of hot soup
# ---------------------------------------------------------------------------


def icon_hunger():
    img = canvas(32, 32)
    # side lugs
    rect(img, 3, 18, 4, 21, STEEL2)
    put(img, 3, 18, STEEL3)
    put(img, 3, 19, STEEL3)
    rect(img, 27, 18, 28, 21, STEEL1)
    put(img, 28, 18, STEEL2)
    # bowl body (lower half)
    _pie(img, 16, 18, 11, 10, 0, 180, STEEL1)
    _dither_where(img, lambda x, y: x >= 17 and y >= 20, STEEL0, phase=0)
    _dither_where(img, lambda x, y: x <= 9 and y >= 20, STEEL2, phase=0)
    # bowl highlight arc
    for p in [(7, 19), (7, 20), (8, 21), (8, 22), (9, 23), (10, 24)]:
        put(img, p[0], p[1], STEEL3)
    # foot
    rect(img, 12, 28, 20, 29, STEEL1)
    hline(img, 13, 16, 28, STEEL2)
    put(img, 19, 29, STEEL0)
    put(img, 20, 29, STEEL0)
    # rim + soup
    ellipse(img, 16, 18, 11, 4, STEEL2)
    ellipse(img, 16, 18, 10, 3.4, STEEL0)
    ellipse(img, 16, 18, 9, 2.6, AMBER)
    # soup surface: warm highlights and a little noodle curl
    for p in [(10, 18), (11, 17), (12, 17), (13, 17), (14, 16)]:
        put(img, p[0], p[1], AMBER_HI)
    for p in [(9, 18), (10, 17)]:
        put(img, p[0], p[1], FIRE)
    for p in [(18, 20), (19, 19), (20, 19), (21, 18), (22, 18), (23, 18)]:
        put(img, p[0], p[1], PAPER0)
    for p in [(14, 20), (15, 19), (16, 20), (17, 20), (18, 22)]:
        put(img, p[0], p[1], AMBER_DK)
    put(img, 18, 20, GREEN_LT)
    put(img, 20, 21, GREEN)
    put(img, 11, 19, GREEN_DK)
    # rim glints
    for p in [(7, 17), (8, 16), (9, 16), (10, 15), (24, 20), (25, 19)]:
        put(img, p[0], p[1], STEEL2 if img.getpixel(p)[0] == STEEL0[0] else STEEL3)
    put(img, 7, 17, STEEL3)
    put(img, 8, 16, STEEL3)
    put(img, 9, 16, STEEL_HI)
    # rising steam (two wavy ribbons)
    steam_l = [(13, 12), (13, 11), (12, 10), (12, 9), (12, 8), (13, 7), (13, 6), (12, 5), (12, 4), (13, 3)]
    steam_r = [(19, 12), (19, 11), (20, 10), (20, 9), (19, 8), (19, 7), (20, 6), (20, 5), (19, 4), (20, 3)]
    for i, (x, y) in enumerate(steam_l):
        put(img, x, y, SNOW if i % 3 else PAPER0)
        if i in (3, 4, 7):
            put(img, x + 1, y, PAPER0 if i != 4 else SNOW)
    for i, (x, y) in enumerate(steam_r):
        put(img, x, y, SNOW if i % 3 else PAPER0)
        if i in (2, 5, 8):
            put(img, x - 1, y, PAPER0)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 3 cold — six-armed snow crystal with amber centre pin
# ---------------------------------------------------------------------------


def icon_cold():
    img = canvas(32, 32)
    cx = cy = 15.5
    R = 11.5
    # six snow arms (two pixels wide overall thanks to the ink outline) with one chevron pair each
    for k in range(6):
        th = math.radians(60 * k)
        ex, ey = cx + R * math.cos(th), cy + R * math.sin(th)
        line(img, [(round(cx), round(cy)), (round(ex), round(ey))], SNOW)
        r0, ln = 6.2, 2.9
        for s in (-1, 1):
            bx, by = cx + r0 * math.cos(th), cy + r0 * math.sin(th)
            ba = th + s * math.radians(60)
            tx, ty = bx + ln * math.cos(ba), by + ln * math.sin(ba)
            line(img, [(round(bx), round(by)), (round(tx), round(ty))], COLD_HI)
        put(img, round(ex), round(ey), GLASS_HI)
    # cool shading on lower-right arms
    for y in range(32):
        for x in range(32):
            if img.getpixel((x, y))[3] and x + y > 37 and (x + y) % 3 == 0:
                img.putpixel((x, y), COLD_HI)
    # amber hub (ink seat + rivet)
    circle(img, 16, 16, 4.4, INK0)
    circle(img, 16, 16, 3.2, AMBER)
    put(img, 15, 15, FIRE)
    put(img, 16, 15, AMBER_HI)
    put(img, 15, 16, AMBER_HI)
    put(img, 17, 17, AMBER_DK)
    put(img, 17, 16, AMBER)
    put(img, 14, 15, AMBER_HI)
    put(img, 15, 14, AMBER_HI)
    # small sparks
    for p in [(4, 5), (27, 26), (26, 4)]:
        put(img, p[0], p[1], COLD_HI)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 4 temp — mercury thermometer with amber column
# ---------------------------------------------------------------------------


def icon_temp():
    img = canvas(32, 32)
    # outer tube + bulb shell
    rect(img, 12, 6, 18, 22, STEEL2)
    circle(img, 15, 25, 5, STEEL2)
    rect(img, 12, 4, 18, 5, STEEL2)
    # outer highlight / shadow
    vline(img, 12, 7, 21, STEEL3)
    for y in range(7, 21, 3):
        put(img, 12, y, STEEL_HI)
    vline(img, 18, 8, 22, STEEL0)
    _dither_where(img, lambda x, y: y >= 22 and x >= 16, STEEL0, phase=0)
    put(img, 12, 4, STEEL3)
    put(img, 13, 4, STEEL3)
    # inner bore
    rect(img, 13, 7, 17, 23, STEEL_DEEP)
    circle(img, 15, 25, 3, STEEL_DEEP)
    # mercury
    rect(img, 14, 12, 16, 24, AMBER)
    vline(img, 14, 13, 23, AMBER_HI)
    put(img, 14, 12, FIRE)
    put(img, 15, 11, AMBER_HI)
    put(img, 15, 10, AMBER)
    circle(img, 15, 25, 2.6, AMBER)
    put(img, 14, 24, FIRE)
    put(img, 13, 25, AMBER_HI)
    put(img, 14, 25, FIRE)
    put(img, 16, 27, AMBER_DK)
    put(img, 17, 26, AMBER_DK)
    # scale ticks
    for y, ln in [(8, 3), (11, 2), (14, 3), (17, 2), (20, 3)]:
        hline(img, 20, 20 + ln - 1, y, SNOW if ln == 3 else STEEL3)
    put(img, 21, 23, STEEL2)
    put(img, 22, 23, STEEL2)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 5 sanity — open eye with amber iris and a steel brow
# ---------------------------------------------------------------------------


def icon_sanity():
    img = canvas(32, 32)
    xs = list(range(4, 29))
    top = [(x, 16 - 6.5 * math.sin(math.pi * (x - 4) / 24)) for x in xs]
    bot = [(x, 16 + 5.6 * math.sin(math.pi * (x - 4) / 24)) for x in reversed(xs)]
    poly(img, top + bot, SNOW)
    # shaded upper lid interior
    _dither_where(img, lambda x, y: y <= 12, PAPER1, phase=0)
    _dither_where(img, lambda x, y: y >= 20, COLD_HI, phase=1)
    # iris
    circle(img, 16, 16, 6.2, STEEL1)
    circle(img, 16, 16, 5.2, AMBER)
    _dither_where(img, lambda x, y: x >= 16 and y >= 16 and math.hypot(x - 16, y - 16) <= 5.2, AMBER_DK, phase=0)
    circle(img, 16, 16, 2.4, INK0)
    put(img, 14, 14, FIRE)
    put(img, 15, 14, GLASS_HI)
    put(img, 14, 15, AMBER_HI)
    put(img, 18, 18, AMBER_HI)
    put(img, 17, 19, AMBER)
    # eyelid accents
    put(img, 5, 15, STEEL3)
    put(img, 27, 15, STEEL3)
    put(img, 6, 14, STEEL3)
    put(img, 26, 14, STEEL3)
    # brow
    poly(img, [(7, 7), (8, 5), (11, 3), (15, 2), (19, 2), (22, 4), (25, 7), (24, 8), (21, 6), (18, 4),
               (15, 4), (12, 5), (9, 6), (8, 8)], STEEL2)
    hline(img, 15, 19, 2, STEEL3)
    put(img, 11, 3, STEEL3)
    put(img, 12, 4, STEEL3)
    put(img, 20, 3, STEEL3)
    put(img, 22, 5, STEEL1)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 6 stamina — amber lightning bolt
# ---------------------------------------------------------------------------


def icon_stamina():
    img = canvas(32, 32)
    poly(img, [(20, 2), (7, 17), (14, 17), (11, 29), (25, 13), (18, 13), (22, 2)], AMBER)
    # lit left facets
    poly(img, [(19, 4), (9, 16), (13, 16), (19, 9)], AMBER_HI)
    poly(img, [(20, 4), (11, 15), (12, 15)], FIRE)
    put(img, 18, 5, FIRE)
    put(img, 17, 6, FIRE)
    put(img, 16, 7, FIRE)
    put(img, 15, 8, FIRE)
    # shaded right facets
    poly(img, [(20, 14), (24, 14), (13, 27), (14, 21), (12, 21)], AMBER_DK)
    _dither_where(img, lambda x, y: x + y > 31, AMBER_DK, phase=0)
    # glint core
    put(img, 15, 13, FIRE)
    put(img, 16, 14, FIRE)
    put(img, 13, 20, AMBER_HI)
    put(img, 22, 4, AMBER_DK)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 7 clock — pocket watch
# ---------------------------------------------------------------------------


def icon_clock():
    img = canvas(32, 32)
    # bow (ring) and crown
    circle(img, 16, 4, 3, STEEL2)
    circle(img, 16, 4, 1.6, T)
    rect(img, 14, 6, 17, 9, STEEL2)
    put(img, 15, 7, STEEL3)
    put(img, 16, 7, STEEL3)
    # case
    circle(img, 16, 19, 10.5, STEEL2)
    # case highlight arc + shadow
    for k in range(0, 360, 6):
        a = math.radians(k)
        x = int(round(16 + 9.7 * math.cos(a)))
        y = int(round(19 + 9.7 * math.sin(a)))
        if 180 <= k <= 285:
            put(img, x, y, STEEL3)
        if 170 <= k <= 200 or k in (270, 276, 282):
            put(img, x, y, STEEL3)
    put(img, 8, 13, STEEL_HI)
    put(img, 9, 12, STEEL_HI)
    _dither_where(img, lambda x, y: x + y >= 35 and math.hypot(x - 16, y - 19) >= 8.2, STEEL0, phase=0)
    _dither_where(img, lambda x, y: x + y >= 34 and math.hypot(x - 16, y - 19) >= 8.2, STEEL1, phase=1)
    # dial
    circle(img, 16, 19, 8, PAPER0)
    # dial inner shadow / warm tint
    _dither_where(img, lambda x, y: x + y >= 37 and math.hypot(x - 16, y - 19) <= 8, PAPER1, phase=0)
    # ticks
    for x, y in [(16, 12), (16, 13), (23, 19), (22, 19), (16, 25), (16, 24), (9, 19), (10, 19)]:
        put(img, x, y, INK_SOFT)
    for x, y in [(21, 14), (22, 15), (21, 24), (22, 23), (11, 14), (10, 15), (11, 24), (10, 23)]:
        put(img, x, y, PAPER2)
    # hands (10:10-ish, chunky)
    line(img, [(16, 19), (16, 13)], AMBER_DK, width=2)
    line(img, [(15, 13), (15, 12)], AMBER_DK, width=1)
    line(img, [(16, 19), (21, 22)], AMBER_DK, width=2)
    put(img, 15, 13, AMBER_HI)
    put(img, 21, 22, AMBER)
    circle(img, 16, 19, 1.6, INK0)
    put(img, 16, 19, FIRE)
    # crystal glint
    for p in [(10, 14), (11, 13), (12, 12), (13, 12)]:
        put(img, p[0], p[1], PAPER_HI)
    put(img, 11, 14, PAPER_HI)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 8 / 9 weather clouds
# ---------------------------------------------------------------------------


def _cloud_base(img, body, rim, shadow, highlight, yshift=0):
    ellipse(img, 10, 13 + yshift, 5, 4.6, body)
    ellipse(img, 16, 10 + yshift, 6.3, 5.6, body)
    ellipse(img, 23, 13 + yshift, 4.6, 4.2, body)
    rect(img, 6, 13 + yshift, 27, 17 + yshift, body)
    ellipse(img, 16, 17 + yshift, 10.8, 3.2, body)
    # top highlights
    for p in [(8, 10), (9, 9), (12, 7), (13, 6), (14, 5), (15, 5), (16, 5), (17, 6), (18, 6)]:
        if 0 <= p[0] < 32 and 0 <= p[1] + yshift < 32:
            put(img, p[0], p[1] + yshift, highlight)
    for p in [(17, 6), (18, 7), (19, 7), (20, 8), (21, 9), (22, 9), (23, 10), (24, 10)]:
        put(img, p[0], p[1] + yshift, rim)
    # underside shading
    _dither_where(img, lambda x, y: y >= 15 + yshift, shadow, phase=0)
    _dither_where(img, lambda x, y: y >= 17 + yshift, shadow, phase=1)
    for x in range(7, 27):
        if x % 2 == 0:
            put(img, x, 19 + yshift, shadow)
    for p in [(25, 14 + yshift), (26, 14 + yshift), (25, 15 + yshift), (26, 15 + yshift)]:
        put(img, p[0], p[1], shadow)


def icon_weather_snow():
    img = canvas(32, 32)
    _cloud_base(img, SNOW, PAPER0, COLD_HI, GLASS_HI, yshift=-1)
    # deeper cold shading along the underside
    _dither_where(img, lambda x, y: y >= 16, STEEL3, phase=0)
    _dither_where(img, lambda x, y: y >= 18, COLD_HI, phase=1)
    for x in range(8, 26, 2):
        put(img, x, 19, STEEL3)
    # snowflakes below
    for cx, cy in [(9, 25), (16, 27), (23, 24)]:
        for dx, dy in [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)]:
            put(img, cx + dx, cy + dy, SNOW)
        for dx, dy in [(0, 0)]:
            put(img, cx + dx, cy + dy, GLASS_HI)
        put(img, cx - 1, cy, COLD_HI)
        put(img, cx + 1, cy, COLD_HI)
    for x, y in [(12, 29), (20, 29)]:
        put(img, x, y, COLD_HI)
        put(img, x + 1, y, COLD_HI)
    outline(img, INK0)
    return img


def icon_weather_rain():
    img = canvas(32, 32)
    _cloud_base(img, STEEL2, STEEL3, STEEL0, STEEL_HI, yshift=-2)
    # shaded cloud interior
    _dither_where(img, lambda x, y: y >= 13, STEEL1, phase=0)
    # rain streaks
    drops = [((9, 20), (6, 26)), ((15, 21), (12, 27)), ((21, 20), (18, 26)), ((26, 22), (24, 27))]
    for (x0, y0), (x1, y1) in drops:
        line(img, [(x0, y0), (x1, y1)], COLD_HI)
        put(img, x1, y1, SNOW)
        put(img, x0, y0, SNOW)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 10 location — red map pin
# ---------------------------------------------------------------------------


def icon_location():
    img = canvas(32, 32)
    circle(img, 16, 12, 8.2, RED)
    poly(img, [(9.5, 17), (22.5, 17), (16, 29)], RED)
    _dither_where(img, lambda x, y: x >= 17 and y >= 9, RED_DK, phase=0)
    _dither_where(img, lambda x, y: y >= 23, RED_DK, phase=1)
    # tip shadow
    for p in [(16, 28), (15, 27), (17, 27)]:
        put(img, p[0], p[1], RED_DK)
    # highlight arc
    for p in [(9, 9), (10, 8), (11, 7), (12, 6), (13, 6)]:
        put(img, p[0], p[1], RED_LT)
    put(img, 10, 8, HAM_LT)
    put(img, 11, 7, RED_LT)
    # target hole
    circle(img, 16, 12, 4, INK0)
    circle(img, 16, 12, 2.3, PAPER0)
    put(img, 15, 11, PAPER_HI)
    put(img, 17, 13, PAPER2)
    # ground cast shadow
    for p in [(12, 30), (14, 30), (17, 30), (19, 30), (20, 30)]:
        put(img, p[0], p[1], STEEL1)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 11 bag — leather field backpack
# ---------------------------------------------------------------------------


def icon_bag():
    img = canvas(32, 32)
    # top handle (steel ring / strap)
    circle(img, 16, 7, 4, STEEL2)
    circle(img, 16, 7, 2.4, T)
    rect(img, 15, 4, 16, 4, STEEL3)
    # erase lower half of the ring where the body covers it
    # body
    rect(img, 8, 10, 23, 28, LEATHER)
    _dither_where(img, lambda x, y: x >= 18 and y >= 15, LEATHER_DK, phase=0)
    _dither_where(img, lambda x, y: x >= 20 and y >= 24, LEATHER_DK, phase=1)
    # rounded bottom corners
    for p in [(8, 28), (8, 27), (23, 28), (23, 27)]:
        put(img, p[0], p[1], T)
    # flap
    rect(img, 8, 10, 23, 16, LEATHER_LT)
    _dither_where(img, lambda x, y: x >= 19 and y <= 16, LEATHER, phase=0)
    hline(img, 8, 23, 10, LEATHER_HI)
    hline(img, 9, 22, 11, LEATHER_LT)
    # flap shadow line and stitches
    hline(img, 8, 23, 16, LEATHER_DK)
    for x in range(10, 22):
        if x % 3 == 0:
            put(img, x, 15, LEATHER_HI)
    put(img, 9, 10, LEATHER_HI)
    put(img, 22, 10, LEATHER_HI)
    # center strap + amber buckle
    vline(img, 15, 16, 19, LEATHER_DK)
    vline(img, 16, 16, 19, LEATHER_DK)
    rect(img, 14, 16, 17, 19, AMBER)
    put(img, 14, 16, FIRE)
    put(img, 15, 16, AMBER_HI)
    put(img, 17, 19, AMBER_DK)
    put(img, 15, 17, INK0)
    put(img, 16, 18, INK0)
    # front pocket
    rect(img, 11, 21, 20, 26, LEATHER_LT)
    hline(img, 11, 20, 21, LEATHER_HI)
    hline(img, 12, 19, 22, LEATHER)
    hline(img, 11, 20, 26, LEATHER_DK)
    vline(img, 20, 22, 26, LEATHER)
    for p in [(12, 25), (14, 25), (16, 25), (18, 25)]:
        put(img, p[0], p[1], AMBER_DK)
    # side gusset highlights / rivets
    vline(img, 8, 12, 26, LEATHER_HI)
    put(img, 8, 13, LEATHER_HI)
    put(img, 9, 20, LEATHER_DK)
    put(img, 22, 20, LEATHER_DK)
    for p in [(10, 12), (21, 12)]:
        put(img, p[0], p[1], AMBER_HI)
    put(img, 10, 13, AMBER_DK)
    put(img, 21, 13, AMBER_DK)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 12 map — folded paper map with red X and amber route
# ---------------------------------------------------------------------------


def icon_map():
    img = canvas(32, 32)
    # panels
    rect(img, 4, 8, 11, 27, PAPER0)
    rect(img, 12, 6, 19, 25, PAPER1)
    rect(img, 20, 8, 27, 27, PAPER0)
    # crease shading
    vline(img, 4, 8, 27, PAPER_HI)
    vline(img, 11, 8, 27, PAPER2)
    vline(img, 12, 6, 25, PAPER1)
    vline(img, 19, 6, 25, PAPER2)
    vline(img, 20, 8, 27, PAPER_HI)
    hline(img, 4, 11, 8, PAPER_HI)
    hline(img, 12, 19, 6, PAPER_HI)
    hline(img, 20, 27, 8, PAPER_HI)
    # fold shadows
    for p in [(12, 7), (13, 7), (20, 9), (21, 9)]:
        put(img, p[0], p[1], PAPER1 if p[0] < 20 else PAPER2)
    # torn top-right corner
    for p in [(26, 8), (27, 8), (27, 9), (26, 9)]:
        put(img, p[0], p[1], T)
    put(img, 25, 8, PAPER_HI)
    put(img, 27, 10, PAPER_HI)
    # ink coast / contour lines
    line(img, [(6, 20), (8, 18), (10, 19), (13, 16), (16, 17), (18, 14), (21, 15)], INK_SOFT)
    line(img, [(15, 22), (18, 21), (21, 22)], PAPER_LO)
    line(img, [(21, 12), (24, 11), (25, 13)], INK_SOFT)
    # little lake
    hline(img, 13, 16, 20, STEEL3)
    put(img, 14, 19, STEEL3)
    put(img, 15, 21, PAPER_LO)
    # amber dashed route with red X destination
    route = [(6, 24), (8, 23), (10, 24), (12, 22), (14, 23), (16, 24), (18, 23), (20, 24), (22, 23), (22, 15)]
    for i, p in enumerate(route):
        if i % 2 == 0:
            put(img, p[0], p[1], AMBER)
            put(img, p[0], p[1] + 1, AMBER_DK)
    for d in range(-2, 3):
        put(img, 22 + d, 12 + d, RED)
        put(img, 22 + d, 12 - d, RED)
    put(img, 22, 12, FIRE)
    # start dot
    rect(img, 5, 24, 6, 25, AMBER_HI)
    put(img, 5, 25, AMBER_DK)
    # ink edge line (bottom)
    hline(img, 5, 26, 27, INK_SOFT)
    # tiny compass dots top-left
    put(img, 6, 11, RED)
    put(img, 8, 11, INK_SOFT)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 13 journal — leather field ledger with amber clasp and ribbon
# ---------------------------------------------------------------------------


def icon_journal():
    img = canvas(32, 32)
    # page block
    rect(img, 23, 7, 26, 27, PAPER0)
    for y in range(8, 27, 2):
        put(img, 26, y, PAPER2)
    vline(img, 26, 7, 27, PAPER1)
    hline(img, 23, 26, 27, PAPER2)
    # cover
    rect(img, 6, 6, 24, 28, LEATHER)
    # spine
    rect(img, 6, 6, 9, 28, LEATHER_DK)
    for y in (9, 16, 23):
        hline(img, 6, 9, y, LEATHER_LT)
        put(img, 8, y, LEATHER_HI)
    # cover shading + lamp highlight
    _dither_where(img, lambda x, y: y >= 20 and x >= 15, LEATHER_DK, phase=0)
    _dither_where(img, lambda x, y: x >= 19 and y >= 12, LEATHER_DK, phase=1)
    hline(img, 10, 24, 6, LEATHER_HI)
    vline(img, 10, 7, 27, LEATHER_LT)
    vline(img, 24, 7, 27, LEATHER_DK)
    hline(img, 11, 24, 28, LEATHER_DK)
    # embossed cover border
    for x in range(12, 23):
        if x % 2 == 0:
            put(img, x, 9, LEATHER_LT)
            put(img, x, 26, LEATHER_DK)
    for y in range(11, 25):
        if y % 2 == 0:
            put(img, 12, y, LEATHER_LT)
            put(img, 22, y, LEATHER_DK)
    # embossed title lines
    hline(img, 14, 20, 12, LEATHER_DK)
    hline(img, 14, 19, 14, LEATHER_DK)
    hline(img, 14, 20, 12, LEATHER_LT)
    # brass diamond emblem
    for dx, dy, col in [(0, -2, AMBER), (-1, -1, AMBER_HI), (0, -1, AMBER_HI), (1, -1, AMBER),
                        (-2, 0, AMBER_DK), (-1, 0, AMBER), (0, 0, FIRE), (1, 0, AMBER), (2, 0, AMBER_DK),
                        (-1, 1, AMBER), (0, 1, AMBER), (1, 1, AMBER_DK), (0, 2, AMBER_DK)]:
        put(img, 17 + dx, 19 + dy, col)
    # amber clasp strap on the fore edge
    rect(img, 21, 15, 26, 18, LEATHER_LT)
    hline(img, 21, 26, 15, LEATHER_HI)
    hline(img, 21, 26, 18, LEATHER_DK)
    rect(img, 24, 15, 26, 18, AMBER)
    put(img, 24, 15, FIRE)
    put(img, 25, 15, AMBER_HI)
    put(img, 26, 18, AMBER_DK)
    put(img, 25, 17, INK0)
    # ribbon bookmark
    rect(img, 21, 29, 22, 30, RED)
    put(img, 22, 30, RED_DK)
    put(img, 21, 29, RED_LT)
    # corner rivets
    put(img, 11, 8, AMBER)
    put(img, 11, 26, AMBER_DK)
    put(img, 22, 8, AMBER_DK)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 14 gear — steel cog with amber hub
# ---------------------------------------------------------------------------


def _cog_poly(cx, cy, r_out, r_root, n=8, tooth_frac=0.52, taper=0.78):
    pts = []
    step = 2 * math.pi / n
    for i in range(n):
        a0 = i * step
        half = step * tooth_frac * 0.5 * taper
        a1 = a0 - half
        a2 = a0 + half
        a3 = a0 + step * 0.5
        # root points around and tooth top
        pts += [
            (cx + r_root * math.cos(a0 - step * 0.22), cy + r_root * math.sin(a0 - step * 0.22)),
            (cx + r_out * math.cos(a1), cy + r_out * math.sin(a1)),
            (cx + r_out * math.cos(a2), cy + r_out * math.sin(a2)),
            (cx + r_root * math.cos(a0 + step * 0.22), cy + r_root * math.sin(a0 + step * 0.22)),
        ]
    return pts


def icon_gear():
    img = canvas(32, 32)
    pts = _cog_poly(16, 16, 13.2, 9.8, n=8, tooth_frac=0.56, taper=0.82)
    poly(img, pts, STEEL2)
    # face shading
    _dither_where(img, lambda x, y: x + y >= 34, STEEL1, phase=0)
    _dither_where(img, lambda x, y: x + y >= 36, STEEL0, phase=1)
    _dither_where(img, lambda x, y: x + y <= 24, STEEL3, phase=0)
    _dither_where(img, lambda x, y: x + y <= 21, STEEL3, phase=1)
    # inner machined rings
    circle(img, 16, 16, 9.6, INK0)
    circle(img, 16, 16, 8.8, STEEL1)
    _dither_where(img, lambda x, y: 8.8 >= math.hypot(x - 16, y - 16) > 7.2 and x + y <= 30, STEEL2, phase=0)
    circle(img, 16, 16, 6.4, STEEL2)
    _dither_where(img, lambda x, y: math.hypot(x - 16, y - 16) <= 6.4 and x + y >= 33, STEEL1, phase=0)
    # amber hub
    circle(img, 16, 16, 4.2, INK0)
    circle(img, 16, 16, 3.2, AMBER)
    put(img, 14, 14, FIRE)
    put(img, 15, 14, AMBER_HI)
    put(img, 14, 15, AMBER_HI)
    put(img, 15, 15, FIRE)
    put(img, 17, 17, AMBER_DK)
    put(img, 18, 16, AMBER_DK)
    put(img, 16, 18, AMBER_DK)
    # tooth highlights top-left
    for k in range(8):
        a = math.radians(k * 45)
        for rr in (11.2, 12.4):
            x = int(round(16 + rr * math.cos(a)))
            y = int(round(16 + rr * math.sin(a)))
            if x + y <= 24 and 0 <= x < 32 and 0 <= y < 32 and img.getpixel((x, y))[3]:
                put(img, x, y, STEEL3 if rr < 12 else STEEL_HI)
    scratch_pts = [(9, 8), (10, 8), (8, 9), (22, 7), (23, 7)]
    for p in scratch_pts:
        if img.getpixel(p)[3]:
            put(img, p[0], p[1], STEEL_HI)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 15 axe — red fire axe, diagonal, steel blade
# ---------------------------------------------------------------------------


def icon_axe():
    img = canvas(32, 32)
    # handle
    poly(img, [(5, 27), (8, 29), (20, 11), (17, 8)], WOOD)
    poly(img, [(6, 27), (8, 28), (19, 10), (18, 9)], WOOD_LT)
    line(img, [(8, 29), (20, 11)], WOOD_DK)
    # leather grip wrap
    for i, (x, y) in enumerate([(6, 28), (7, 27), (8, 26), (9, 25)]):
        put(img, x, y, LEATHER_DK)
        put(img, x + 1, y - 1, LEATHER)
    rect(img, 5, 27, 6, 28, LEATHER_DK)
    put(img, 5, 27, AMBER_DK)
    put(img, 6, 28, AMBER)
    # head: red body
    poly(img, [(15, 4), (24, 3), (25, 12), (21, 15), (15, 14), (13, 10)], RED)
    # red shading + highlight
    _dither_where(img, lambda x, y: x >= 20 and y >= 7, RED_DK, phase=0)
    for p in [(15, 5), (16, 4), (17, 4), (18, 4), (19, 4), (20, 4)]:
        put(img, p[0], p[1], RED_LT)
    put(img, 16, 5, RED_LT)
    put(img, 15, 8, RED_DK)
    # steel cutting edge (curved slice on the right)
    poly(img, [(24, 2), (27, 4), (28, 9), (27, 14), (24, 16), (23, 12), (24, 9), (23, 6)], STEEL2)
    poly(img, [(25, 3), (27, 5), (28, 9), (27, 13), (25, 15), (25, 11), (26, 9), (25, 6)], STEEL3)
    line(img, [(27, 4), (28, 9), (27, 14)], SNOW)
    put(img, 27, 4, GLASS_HI)
    put(img, 28, 9, GLASS_HI)
    put(img, 26, 7, STEEL_HI)
    put(img, 26, 12, STEEL2)
    put(img, 24, 16, STEEL2)
    # pick / poll on the left of the head
    poly(img, [(13, 10), (10, 7), (10, 9), (12, 12)], STEEL1)
    put(img, 10, 7, STEEL3)
    put(img, 11, 8, STEEL2)
    _dither_where(img, lambda x, y: x >= 13 and y >= 12, RED_DK, phase=1)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 16 mask — cracked white clown mask
# ---------------------------------------------------------------------------


def icon_mask():
    img = canvas(32, 32)
    # face plate: wide brow, tapering jaw
    ellipse(img, 16, 13, 10.2, 9.5, SNOW)
    poly(img, [(6, 13), (26, 13), (23, 23), (20, 28), (12, 28), (9, 23)], SNOW)
    # shading
    _dither_where(img, lambda x, y: x >= 19, STEEL3, phase=0)
    _dither_where(img, lambda x, y: x >= 22, STEEL2, phase=1)
    _dither_where(img, lambda x, y: y >= 24, STEEL3, phase=1)
    # highlight brow
    for p in [(8, 8), (9, 7), (10, 6), (11, 6), (12, 5), (13, 5)]:
        put(img, p[0], p[1], GLASS_HI)
    for p in [(7, 10), (8, 9), (9, 8)]:
        put(img, p[0], p[1], GLASS_HI)
    # forehead crease paint (faded red diamond)
    for p in [(16, 6), (15, 7), (16, 7), (17, 7), (16, 8)]:
        put(img, p[0], p[1], RED_DK)
    put(img, 16, 7, RED)
    # eye holes
    ellipse(img, 11, 12, 2.6, 3.0, INK0)
    ellipse(img, 21, 12, 2.6, 3.0, INK0)
    put(img, 10, 11, STEEL1)
    put(img, 20, 11, STEEL1)
    put(img, 12, 13, STEEL0)
    put(img, 22, 13, STEEL0)
    # faded blue clown teardrop under the right eye
    for p in [(22, 17), (22, 18), (21, 18), (21, 19)]:
        put(img, p[0], p[1], COLD_LT)
    put(img, 22, 17, COLD_HI)
    put(img, 21, 19, STEEL3)
    # red nose
    ellipse(img, 16, 17, 2.6, 2.4, RED)
    put(img, 15, 16, RED_LT)
    put(img, 16, 16, AMBER_HI)
    put(img, 17, 18, RED_DK)
    put(img, 18, 17, RED_DK)
    # grin
    for p in [(11, 21), (12, 22), (13, 23), (14, 23), (15, 24), (16, 24), (17, 24), (18, 24),
              (19, 23), (20, 23), (21, 22), (22, 21)]:
        put(img, p[0], p[1], RED)
    for p in [(13, 24), (15, 25), (17, 25), (19, 24), (11, 20), (22, 20)]:
        put(img, p[0], p[1], RED_DK)
    for p in [(13, 23), (16, 24), (19, 23)]:
        put(img, p[0], p[1], PAPER0)
    # cracks
    for p in [(19, 5), (19, 6), (20, 7), (19, 8), (20, 9), (20, 10)]:
        put(img, p[0], p[1], STEEL2)
    put(img, 21, 8, STEEL3)
    for p in [(8, 14), (8, 15), (9, 16), (10, 16)]:
        put(img, p[0], p[1], STEEL2)
    # chipped edge top-right
    for p in [(23, 6), (24, 6), (24, 7), (23, 7)]:
        put(img, p[0], p[1], T)
    put(img, 22, 5, STEEL2)
    # hair tufts (rust red) behind the mask
    for p in [(5, 9), (4, 10), (4, 11), (27, 9), (28, 10), (27, 11)]:
        put(img, p[0], p[1], RED_DK)
    put(img, 4, 9, RUST)
    put(img, 27, 9, RUST_DK)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 17 light — oil lantern with a fire core
# ---------------------------------------------------------------------------


def icon_light():
    img = canvas(32, 32)
    # handle ring
    circle(img, 16, 6, 4.4, STEEL2)
    circle(img, 16, 6, 2.8, T)
    # glow glass
    rect(img, 11, 11, 20, 23, AMBER_DK)
    rect(img, 12, 12, 19, 22, AMBER)
    rect(img, 13, 13, 18, 21, AMBER_HI)
    _dither_where(img, lambda x, y: y >= 19 and 11 <= x <= 20, AMBER_DK, phase=0)
    # flame
    poly(img, [(16, 12), (18, 16), (19, 18), (18, 21), (14, 21), (13, 18), (14, 15)], FIRE)
    poly(img, [(16, 15), (17, 18), (16, 21), (15, 18)], GLASS_HI)
    put(img, 16, 19, FIRE)
    put(img, 15, 17, FIRE)
    # glass glints
    for p in [(12, 13), (12, 14), (13, 13)]:
        put(img, p[0], p[1], FIRE)
    # steel frame
    rect(img, 10, 10, 21, 11, STEEL2)
    hline(img, 10, 21, 10, STEEL3)
    vline(img, 10, 12, 23, STEEL2)
    vline(img, 21, 12, 23, STEEL2)
    vline(img, 11, 12, 23, STEEL1)
    vline(img, 20, 12, 23, STEEL1)
    put(img, 10, 12, STEEL3)
    put(img, 21, 12, STEEL0)
    # cap roof
    poly(img, [(12, 8), (19, 8), (21, 10), (10, 10)], STEEL2)
    hline(img, 13, 18, 8, STEEL3)
    put(img, 11, 9, STEEL3)
    put(img, 20, 10, STEEL0)
    # base
    rect(img, 9, 24, 22, 25, STEEL2)
    hline(img, 9, 22, 24, STEEL3)
    rect(img, 8, 26, 23, 28, STEEL1)
    hline(img, 8, 23, 26, STEEL2)
    vline(img, 8, 26, 28, STEEL3)
    _dither_where(img, lambda x, y: y >= 27 and x >= 15, STEEL0, phase=0)
    put(img, 9, 29, STEEL1)
    put(img, 22, 29, STEEL1)
    # side guard wire
    put(img, 9, 16, STEEL2)
    put(img, 22, 16, STEEL2)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 18 search — magnifier over a paper map scrap
# ---------------------------------------------------------------------------


def icon_search():
    img = canvas(32, 32)
    # glass first
    circle(img, 13, 13, 8, PAPER0)
    # map scrap inside the lens
    _dither_where(img, lambda x, y: x + y >= 24 and math.hypot(x - 13, y - 13) <= 7.4, PAPER1, phase=0)
    line(img, [(9, 16), (11, 14), (13, 15), (15, 12), (17, 13)], INK_SOFT)
    line(img, [(10, 10), (12, 11), (13, 10)], PAPER_LO)
    for d in (-1, 0, 1):
        put(img, 15 + d, 16 + d, RED)
        put(img, 15 + d, 16 - d, RED)
    put(img, 15, 16, FIRE)
    put(img, 10, 17, AMBER)
    # glass glint
    for p in [(8, 10), (9, 9), (10, 8), (9, 11), (10, 10)]:
        put(img, p[0], p[1], GLASS_HI)
    # steel rim
    circle(img, 13, 13, 9.6, STEEL2)
    circle(img, 13, 13, 7.8, T)
    # re-fill the glass hole (we cut it by the ring)
    circle(img, 13, 13, 8, PAPER0)
    _dither_where(img, lambda x, y: x + y >= 24 and math.hypot(x - 13, y - 13) <= 7.6, PAPER1, phase=0)
    line(img, [(9, 16), (11, 14), (13, 15), (15, 12), (17, 13)], INK_SOFT)
    line(img, [(10, 10), (12, 11), (13, 10)], PAPER_LO)
    for d in (-1, 0, 1):
        put(img, 15 + d, 16 + d, RED)
        put(img, 15 + d, 16 - d, RED)
    put(img, 15, 16, FIRE)
    put(img, 10, 17, AMBER)
    for p in [(8, 10), (9, 9), (10, 8), (9, 11), (10, 10)]:
        put(img, p[0], p[1], GLASS_HI)
    # rim shading
    for k in range(0, 360, 4):
        a = math.radians(k)
        for rr in (8.7, 9.3):
            x = int(round(13 + rr * math.cos(a)))
            y = int(round(13 + rr * math.sin(a)))
            if 180 <= k <= 280:
                put(img, x, y, STEEL3)
            elif 10 <= k <= 120:
                put(img, x, y, STEEL1)
            else:
                put(img, x, y, STEEL2)
    for p in [(5, 9), (6, 8), (7, 7), (8, 6), (9, 5)]:
        put(img, p[0], p[1], STEEL_HI)
    put(img, 4, 12, STEEL3)
    # handle
    line(img, [(20, 20), (27, 27)], WOOD_DK, width=5)
    line(img, [(20, 20), (26, 26)], WOOD, width=3)
    line(img, [(20, 20), (25, 25)], WOOD_LT, width=1)
    # ferrule + leather wrap bands
    for x, y in [(21, 21), (22, 22)]:
        put(img, x + 1, y - 1, STEEL2)
        put(img, x + 2, y - 2, STEEL2)
    for x, y in [(24, 24), (25, 25)]:
        put(img, x, y, LEATHER)
        put(img, x + 1, y, LEATHER_DK)
        put(img, x, y + 1, LEATHER_DK)
    put(img, 27, 27, WOOD_DK)
    put(img, 28, 28, WOOD_DK)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 19 fire — campfire
# ---------------------------------------------------------------------------


def icon_fire():
    img = canvas(32, 32)
    # logs
    line(img, [(4, 26), (26, 22)], WOOD_DK, width=5)
    line(img, [(5, 25), (25, 21)], WOOD, width=3)
    line(img, [(6, 24), (24, 21)], WOOD_LT, width=1)
    line(img, [(6, 24), (24, 28)], WOOD_DK, width=5)
    line(img, [(7, 24), (23, 27)], WOOD, width=3)
    line(img, [(8, 23), (22, 26)], WOOD_LT, width=1)
    # log end rings
    circle(img, 26, 22, 2.3, PAPER2)
    put(img, 26, 22, PAPER1)
    put(img, 25, 22, PAPER2)
    circle(img, 24, 28, 2.3, PAPER2)
    put(img, 24, 28, PAPER1)
    # outer flame
    poly(img, [(16, 3), (19, 9), (21, 7), (23, 13), (23, 18), (21, 21), (19, 23), (12, 23),
               (9, 20), (7, 16), (9, 12), (11, 14), (12, 9)], RED)
    # side licks
    poly(img, [(12, 9), (13, 4), (15, 7), (15, 12)], RED)
    # glow shading
    _dither_where(img, lambda x, y: 19 <= x and 10 <= y <= 21, AMBER_DK, phase=0)
    # amber mid flame
    poly(img, [(16, 8), (18, 12), (20, 13), (21, 17), (20, 20), (18, 22), (13, 22), (11, 19),
               (10, 16), (12, 14), (14, 11)], AMBER)
    poly(img, [(16, 8), (17, 12), (15, 14), (14, 12)], AMBER_HI)
    # fire core
    poly(img, [(16, 13), (18, 17), (18, 20), (16, 22), (14, 20), (14, 16)], FIRE)
    poly(img, [(16, 16), (17, 19), (16, 21), (15, 19)], GLASS_HI)
    # embers
    for p in [(26, 6), (25, 7), (25, 6), (6, 9), (5, 10), (27, 12), (27, 13)]:
        put(img, p[0], p[1], AMBER_HI if p[1] < 10 else AMBER)
    put(img, 26, 6, FIRE)
    put(img, 5, 9, FIRE)
    # a few sparks
    put(img, 8, 5, AMBER)
    put(img, 22, 4, AMBER_HI)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 20 sleep — three rising Zzz
# ---------------------------------------------------------------------------


def icon_sleep():
    img = canvas(32, 32)
    _z_glyph(img, 16, 4, 29, 15, SNOW, GLASS_HI, STEEL3)
    _z_glyph(img, 6, 14, 15, 23, PAPER0, PAPER_HI, PAPER2)
    _small_z(img, 2, 25, 9, 30, AMBER, FIRE, AMBER_DK)
    # little sleep bubble accents
    put(img, 12, 10, STEEL3)
    put(img, 11, 11, STEEL2)
    put(img, 27, 20, STEEL2)
    put(img, 28, 21, STEEL1)
    put(img, 12, 20, PAPER2)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 21 door — ajar plank door with cold light and iron bands
# ---------------------------------------------------------------------------


def icon_door():
    img = canvas(32, 32)
    # outer frame / jambs
    rect(img, 6, 4, 25, 29, STEEL1)
    hline(img, 6, 25, 4, STEEL2)
    hline(img, 7, 24, 5, STEEL3)
    hline(img, 6, 25, 5, STEEL1)
    vline(img, 6, 5, 29, STEEL2)
    vline(img, 7, 6, 29, STEEL1)
    vline(img, 8, 6, 29, STEEL0)
    vline(img, 25, 6, 29, STEEL0)
    vline(img, 24, 6, 28, STEEL1)
    _dither_where(img, lambda x, y: x >= 24 and y >= 8, STEEL0, phase=0)
    # cold opening beyond the leaf
    rect(img, 9, 7, 23, 26, COLD_DK)
    for y in range(8, 26):
        if y % 4 == 0:
            put(img, 22, y, SNOW)
            put(img, 21, y, COLD_HI)
        if y % 4 == 2:
            put(img, 21, y, COLD_LT)
        if y % 4 == 3:
            put(img, 22, y, COLD_HI)
    # snow drifting in the gap
    for p in [(22, 12), (21, 17), (22, 21), (21, 24)]:
        put(img, p[0], p[1], SNOW)
    # door leaf (ajar, planks)
    rect(img, 9, 8, 19, 26, WOOD)
    for x0, x1, c in [(9, 11, WOOD_LT), (12, 14, WOOD), (15, 17, WOOD_LT), (18, 19, WOOD)]:
        rect(img, x0, 8, x1, 26, c)
    for x in (12, 15, 18):
        vline(img, x, 8, 26, WOOD_DK)
    hline(img, 9, 19, 8, WOOD_HI)
    _dither_where(img, lambda x, y: 9 <= x <= 19 and y >= 20, WOOD_DK, phase=0)
    _dither_where(img, lambda x, y: 9 <= x <= 19 and y >= 23, WOOD_DK, phase=1)
    for p in [(10, 13), (11, 19), (13, 11), (14, 22), (16, 15), (16, 24), (17, 11), (19, 20), (10, 24)]:
        put(img, p[0], p[1], WOOD_DK)
    # iron bands with rivets
    for y in (10, 22):
        hline(img, 9, 19, y, STEEL2)
        hline(img, 9, 19, y + 1, STEEL1)
        for x in (11, 15, 18):
            put(img, x, y, STEEL_HI if y == 10 else STEEL3)
            put(img, x, y + 1, STEEL0)
    # amber handle
    rect(img, 17, 15, 18, 17, AMBER)
    put(img, 17, 15, FIRE)
    put(img, 18, 15, AMBER_HI)
    put(img, 18, 17, AMBER_DK)
    put(img, 16, 16, AMBER_DK)
    # threshold
    rect(img, 7, 27, 24, 29, STEEL1)
    hline(img, 7, 24, 27, STEEL2)
    for x in range(8, 24, 2):
        put(img, x, 27, STEEL3 if x < 12 else STEEL2)
    hline(img, 8, 23, 29, STEEL0)
    dither(img, (8, 28, 24, 30), STEEL0, phase=0)
    # cold light spilling across the sill
    for x in range(18, 25):
        put(img, x, 28, COLD_HI if x % 2 else COLD_LT)
    for x in range(19, 24):
        put(img, x, 29, SNOW if x % 2 == 0 else COLD_HI)
    # snow drift at the base
    for p in [(7, 29), (8, 30), (12, 30), (13, 30), (6, 28)]:
        put(img, p[0], p[1], SNOW if p[1] < 30 else PAPER1)
    put(img, 7, 28, SNOW)
    put(img, 6, 28, PAPER0)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 22 close — chunky snow X
# ---------------------------------------------------------------------------


def icon_close():
    img = canvas(32, 32)
    line(img, [(7, 7), (24, 24)], STEEL3, width=6)
    line(img, [(24, 7), (7, 24)], STEEL3, width=6)
    line(img, [(7, 7), (24, 24)], SNOW, width=4)
    line(img, [(24, 7), (7, 24)], SNOW, width=4)
    # lit upper-left edges
    for p in [(9, 7), (10, 7), (8, 8), (7, 9), (7, 10), (24, 7), (23, 8), (25, 8), (26, 9)]:
        if img.getpixel(p)[3]:
            put(img, p[0], p[1], GLASS_HI)
    # center where the bars cross: warm spark
    rect(img, 15, 15, 16, 16, AMBER_HI)
    put(img, 15, 15, FIRE)
    put(img, 16, 16, AMBER)
    # subtle shading lower-right
    _dither_where(img, lambda x, y: x + y >= 33, STEEL3, phase=0)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 23 coin — brass cash coin with square hole
# ---------------------------------------------------------------------------


def icon_coin():
    img = canvas(32, 32)
    circle(img, 16, 16, 11, AMBER)
    # rim shading
    _dither_where(img, lambda x, y: x + y >= 35 and math.hypot(x - 16, y - 16) >= 6, AMBER_DK, phase=0)
    _dither_where(img, lambda x, y: x + y >= 37 and math.hypot(x - 16, y - 16) >= 8, AMBER_DK, phase=1)
    _dither_where(img, lambda x, y: x + y <= 24 and math.hypot(x - 16, y - 16) >= 6, AMBER_HI, phase=0)
    # outer highlight arc
    for p in [(8, 10), (9, 9), (10, 8), (11, 7), (12, 7), (7, 12), (7, 13)]:
        put(img, p[0], p[1], AMBER_HI)
    for p in [(8, 10), (9, 9), (10, 8)]:
        put(img, p[0], p[1], FIRE)
    # inner stamped ring
    circle(img, 16, 16, 8.2, BRASS_DK)
    circle(img, 16, 16, 7.4, AMBER)
    # little stamped glyph marks around the hole
    for x, y in [(15, 10), (16, 10), (15, 11), (16, 11)]:
        put(img, x, y, BRASS_DK)
    for x, y in [(15, 21), (16, 21), (15, 22), (16, 22)]:
        put(img, x, y, BRASS_DK)
    for x, y in [(10, 15), (10, 16), (11, 15), (11, 16)]:
        put(img, x, y, BRASS_DK)
    for x, y in [(21, 15), (21, 16), (22, 15), (22, 16)]:
        put(img, x, y, BRASS_DK)
    # square hole with raised rim
    rect(img, 12, 12, 19, 19, INK0)
    rect(img, 13, 13, 18, 18, T)
    hline(img, 12, 19, 12, AMBER_HI)
    vline(img, 12, 12, 19, AMBER_HI)
    hline(img, 12, 19, 19, BRASS_DK)
    vline(img, 19, 12, 19, BRASS_DK)
    # chips on the outer rim
    for p in [(25, 11), (26, 12)]:
        put(img, p[0], p[1], AMBER_HI)
    for p in [(7, 21), (8, 22)]:
        put(img, p[0], p[1], AMBER_DK)
    # shadow on the hole's inner top-left
    hline(img, 13, 18, 13, STEEL_DEEP)
    vline(img, 13, 13, 18, STEEL_DEEP)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 24 arrow right
# ---------------------------------------------------------------------------


def icon_arrow_right():
    img = canvas(32, 32)
    poly(img, [(4, 12), (17, 12), (17, 6), (28, 16), (17, 26), (17, 20), (4, 20)], AMBER)
    # lit upper edge
    hline(img, 4, 17, 12, AMBER_HI)
    line(img, [(18, 11), (19, 10), (20, 9), (21, 8), (22, 8), (23, 9), (24, 10), (25, 11), (26, 12), (27, 13), (27, 14)], AMBER_HI)
    for p in [(4, 13), (5, 13), (18, 10), (19, 9), (20, 8)]:
        put(img, p[0], p[1], FIRE)
    # lower shaded edge
    hline(img, 4, 17, 20, AMBER_DK)
    hline(img, 4, 16, 19, AMBER_DK)
    line(img, [(27, 17), (26, 18), (25, 19), (24, 20), (23, 21), (22, 22), (21, 23), (20, 24)], AMBER_DK)
    _dither_where(img, lambda x, y: y >= 16, AMBER_DK, phase=0)
    # inner glints
    put(img, 7, 15, AMBER_HI)
    put(img, 8, 15, AMBER_HI)
    put(img, 21, 14, FIRE)
    put(img, 22, 15, FIRE)
    put(img, 21, 17, AMBER_HI)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 25 check — green field check mark
# ---------------------------------------------------------------------------


def icon_check():
    img = canvas(32, 32)
    line(img, [(6, 17), (13, 24)], GREEN_DK, width=6)
    line(img, [(13, 24), (26, 8)], GREEN_DK, width=6)
    line(img, [(6, 16), (13, 23)], GREEN, width=4)
    line(img, [(13, 23), (25, 8)], GREEN, width=4)
    # lit upper-left edges
    line(img, [(6, 15), (12, 21)], GREEN_LT, width=1)
    line(img, [(13, 21), (25, 6)], GREEN_LT, width=1)
    put(img, 6, 16, GREEN_HI)
    put(img, 7, 16, GREEN_HI)
    put(img, 13, 22, GREEN_HI)
    put(img, 14, 21, GREEN_LT)
    put(img, 16, 19, GREEN_LT)
    # tip glint and underside shade
    put(img, 25, 7, GREEN_HI)
    _dither_where(img, lambda x, y: x + y >= 30, GREEN_DK, phase=0)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 26 moodle background — 48x48 irregular riveted badge (no glyph)
# ---------------------------------------------------------------------------


def icon_moodle_bg():
    size = 48
    img = canvas(size, size)
    cx = cy = 24
    for y in range(size):
        for x in range(size):
            dx, dy = x - cx, y - cy
            d = math.hypot(dx, dy)
            ang = math.atan2(dy, dx)
            # slightly irregular hammered circle
            r_out = 21.4 + 0.55 * math.sin(3 * ang + 0.5) + 0.35 * math.sin(7 * ang + 1.2)
            if d > r_out:
                continue
            # outer rim band
            if d > r_out - 1.0:
                col = INK0
            elif d > r_out - 2.2:
                col = STEEL3 if (math.cos(ang) + math.sin(ang)) < -0.25 else (STEEL1 if (math.cos(ang) + math.sin(ang)) > 0.5 else STEEL2)
            elif d > 19.4:
                # raised inner ring with hammered dither
                col = STEEL2
                if (x + y) % 2 == 0 and (math.cos(ang) + math.sin(ang)) < 0:
                    col = STEEL3
                if (x + y) % 2 == 0 and (math.cos(ang) + math.sin(ang)) > 0.3:
                    col = STEEL1
            elif d > 18.2:
                col = INK0
            elif d > 16.6:
                col = STEEL1
                if (x * 3 + y) % 5 == 0:
                    col = STEEL2
            elif d > 15.4:
                col = INK0
            else:
                col = STEEL_DEEP if d < 13.7 else STEEL0
            img.putpixel((x, y), col)
    # inner field grain (period 8)
    for y in range(10, 38):
        for x in range(10, 38):
            if math.hypot(x - cx, y - cy) <= 15.2 and img.getpixel((x, y))[3]:
                r = rand01(x % 8, y % 8, 901)
                if r < 0.055:
                    img.putpixel((x, y), STEEL0)
                elif r < 0.085:
                    img.putpixel((x, y), INK0)
                elif r < 0.10:
                    img.putpixel((x, y), STEEL1)
    # worn chips in the rim
    for ang_deg, depth in [(18, 2), (102, 2), (188, 2), (262, 1), (318, 2)]:
        a = math.radians(ang_deg)
        for rr in range(20, 24):
            xx = int(round(cx + rr * math.cos(a)))
            yy = int(round(cy + rr * math.sin(a)))
            if 0 <= xx < size and 0 <= yy < size:
                img.putpixel((xx, yy), T)
    # amber rivets at the diagonals
    for ang_deg in (45, 135, 225, 315):
        a = math.radians(ang_deg)
        rx = int(round(cx + 17.4 * math.cos(a)))
        ry = int(round(cy + 17.4 * math.sin(a)))
        rivet(img, rx, ry, ring=INK0)
    # steel ticks at cardinal points
    for ang_deg in (0, 90, 180, 270):
        a = math.radians(ang_deg)
        for rr in (16.6, 17.6, 18.6, 19.4):
            xx = int(round(cx + rr * math.cos(a)))
            yy = int(round(cy + rr * math.sin(a)))
            put(img, xx, yy, STEEL_HI if ang_deg in (180, 270) else STEEL2)
    # red thread knot at the top
    put(img, 23, 3, RED)
    put(img, 24, 3, RED)
    put(img, 23, 4, RED_DK)
    put(img, 24, 4, AMBER_HI)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# 27 moon — pale crescent with two stars
# ---------------------------------------------------------------------------


def icon_moon():
    img = canvas(32, 32)
    for y in range(32):
        for x in range(32):
            if math.hypot(x - 15, y - 17) <= 10.6 and math.hypot(x - 20.5, y - 12) > 8.8:
                img.putpixel((x, y), PAPER0)
    # warm lamplit rim on the outer (left) edge + cool shade on the inner edge
    for y in range(32):
        for x in range(32):
            if not img.getpixel((x, y))[3]:
                continue
            if math.hypot(x - 15, y - 17) >= 9.6 and x < 16:
                img.putpixel((x, y), FIRE if y < 20 else AMBER_HI)
            elif math.hypot(x - 20.5, y - 12) <= 10.2:
                img.putpixel((x, y), PAPER2)
    _dither_where(img, lambda x, y: y >= 22, PAPER1, phase=0)
    # craters
    for p in [(9, 15), (10, 15), (9, 16), (11, 20), (12, 20), (12, 21), (7, 19), (8, 19)]:
        put(img, p[0], p[1], PAPER1)
    put(img, 10, 15, PAPER2)
    put(img, 12, 20, PAPER2)
    # stars
    _spark(img, 26, 7, SNOW, GLASS_HI)
    put(img, 25, 6, COLD_HI)
    put(img, 27, 8, COLD_HI)
    _spark(img, 26, 24, AMBER_HI, FIRE)
    put(img, 25, 23, AMBER)
    put(img, 28, 15, COLD_HI)
    outline(img, INK0)
    return img


# ---------------------------------------------------------------------------
# Registry + build
# ---------------------------------------------------------------------------

ICON_SPECS = [
    ("icon_health", icon_health, "health — stitched red heart + snow medic cross"),
    ("icon_hunger", icon_hunger, "hunger — steaming tin bowl of hot soup"),
    ("icon_cold", icon_cold, "cold — six-armed snow crystal with amber pin"),
    ("icon_temp", icon_temp, "temperature — mercury thermometer with amber column"),
    ("icon_sanity", icon_sanity, "sanity — open eye with amber iris and steel brow"),
    ("icon_stamina", icon_stamina, "stamina — amber lightning bolt"),
    ("icon_clock", icon_clock, "clock — pocket watch"),
    ("icon_weather_snow", icon_weather_snow, "weather — snow cloud"),
    ("icon_weather_rain", icon_weather_rain, "weather — rain cloud"),
    ("icon_location", icon_location, "location — red map pin"),
    ("icon_bag", icon_bag, "bag — leather field backpack"),
    ("icon_map", icon_map, "map — folded paper map with red X route"),
    ("icon_journal", icon_journal, "journal — leather field ledger with amber clasp"),
    ("icon_gear", icon_gear, "settings — steel cog with amber hub"),
    ("icon_axe", icon_axe, "axe — red fire axe"),
    ("icon_mask", icon_mask, "mask — cracked white clown mask"),
    ("icon_light", icon_light, "light — oil lantern"),
    ("icon_search", icon_search, "search — magnifier over a map scrap"),
    ("icon_fire", icon_fire, "fire — campfire"),
    ("icon_sleep", icon_sleep, "sleep — rising Zzz"),
    ("icon_door", icon_door, "door — ajar plank door with cold light"),
    ("icon_close", icon_close, "close — snow X"),
    ("icon_coin", icon_coin, "coin — brass cash coin"),
    ("icon_arrow_right", icon_arrow_right, "arrow right — amber chunky arrow"),
    ("icon_check", icon_check, "check — green field check"),
    ("icon_moon", icon_moon, "moon — pale crescent with stars"),
]


def icon_moodle():
    """50x48-safe alias: moodle badge is 48x48."""
    return icon_moodle_bg()


def build() -> dict[str, Image.Image]:
    assets = {}
    for name, fn, desc in ICON_SPECS:
        img = fn()
        assets[name] = img
        register(name, f"{name}.png", "icon", "hud_icon", img.size,
                 notes=f"32x32 transparent HUD/function icon: {desc}. Import as Sprite (Point), draw at 32x32 or "
                       f"integer multiple; may be tinted toward SNOW for disabled states.")
    badge = icon_moodle_bg()
    assets["icon_moodle_bg"] = badge
    register("icon_moodle_bg", "icon_moodle_bg.png", "icon", "hud_icon", badge.size,
             notes="48x48 round, irregular riveted badge (no glyph) used behind a moodle stat icon or portrait; "
                   "amber rivets at the diagonals, empty dark centre for overlaying a 32x32 icon at (8,8).")
    return assets


if __name__ == "__main__":
    build()
    print("gen_icons: use build_all.py")
