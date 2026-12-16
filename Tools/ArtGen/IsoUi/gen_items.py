#!/usr/bin/env python3
"""gen_items.py — 32x32 inventory item icons for every item id in ConfigSource/items.json.

Required vertical-slice ids are drawn first (REQUIRED_IDS); the remaining ConfigSource ids are
covered by the EXTRA block so the whole item table has a hand-drawn icon.

Every icon: RGBA, 32x32, transparent, 1px INK0 outline, palette-locked, hand-shaded with dither.
File naming: ico_<config id>.png
"""

from __future__ import annotations

import json
import math
from pathlib import Path

from PIL import Image, ImageDraw

from pixel_kit import (
    AMBER, AMBER_DK, AMBER_HI, BRASS, BRASS_DK, CARD, CARD_DK, CARD_LT, COLD, COLD_DK, COLD_HI, COLD_LT,
    COPPER, COPPER_DK, COPPER_HI, COPPER_LT, CREAM, CREAM_DK, CREAM_LT, FIRE, GLASS_HI, GREEN, GREEN_DK,
    GREEN_HI, GREEN_LT, HAM, HAM_DK, HAM_LT, INK, INKB, INK0, INK_SOFT, LEATHER, LEATHER_DK, LEATHER_HI,
    LEATHER_LT, PAPER0, PAPER1, PAPER2, PAPER_HI, PAPER_LO, RED, RED_DK, RED_LT, ROOT, RUST, RUST_DK, RUST_LT,
    SKIN, SKIN_DK, SKIN_HI, SKIN_LT, SNOW, STEEL0, STEEL1, STEEL2, STEEL3, STEEL_DEEP, STEEL_HI, WOOD, WOOD_DK,
    WOOD_HI, WOOD_LT, canvas, circle, dither, ellipse, ellipse_ring, hline, line, outline, poly, put, rand01,
    rect, register, rivet, solid, vline,
)
from gen_icons import icon_axe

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


def _steam(img, x, y_bottom, height, c1=SNOW, c2=PAPER0, flip=1):
    """One wavy 1px steam ribbon rising from (x, y_bottom)."""
    offs = [0, 0, -1, -1, 0, 0, 1, 1]
    for i in range(height):
        y = y_bottom - i
        off = offs[i % len(offs)] * flip
        put(img, x + off, y, c1 if i % 3 else c2)
        if i in (2, 3, 6, 7):
            put(img, x + off - flip, y, c2)


def _coil(img, cx, cy, rx, ry, base, hi, hi2, dark, thick=2, start=0.0):
    """An elliptical wire/rope loop shaded by lamplight (top-left lit, bottom-right dark)."""
    for deg in range(0, 360, 2):
        t = math.radians(deg)
        x = int(round(cx + rx * math.cos(t)))
        y = int(round(cy + ry * math.sin(t)))
        lit = (math.cos(t) + math.sin(t)) < -0.25
        sh = (math.cos(t) + math.sin(t)) > 0.5
        col = hi2 if lit else (hi if (math.cos(t) + math.sin(t)) < 0.25 else (dark if sh else base))
        for t_i in range(thick):
            put(img, x + (t_i if thick > 2 else 0), y + (t_i if thick > 2 else 0), col)
            if thick == 2:
                put(img, x, y + 1, col)


def _coil_stack(img, cx, cy, rx, ry, base, hi, hi2, dark, rings=4, thick=3, up=1.9, shrink=0.8):
    """A coiled hose/wire: stacked elliptical loops, back (bottom) to front (top), lamp-lit."""
    for i in range(rings):
        ox = cx + 0.5 * (i - (rings - 1) / 2)
        oy = cy + up * ((rings - 1) / 2 - i)
        rxi = rx - i * shrink
        ryi = ry - i * shrink * 0.8
        for deg in range(0, 360, 2):
            t = math.radians(deg)
            c, s = math.cos(t), math.sin(t)
            for k in range(thick + 1):
                put(img, int(round(ox + (rxi - k) * c)), int(round(oy + (ryi - k * 0.8) * s)),
                    dark if k == thick else base)
        for deg in range(0, 360, 2):
            t = math.radians(deg)
            c, s = math.cos(t), math.sin(t)
            v = c + s
            col = hi2 if v < -0.9 else (hi if v < -0.1 else (dark if v > 0.55 else base))
            for k in (0, 1):
                put(img, int(round(ox + (rxi - k) * c)), int(round(oy + (ryi - k * 0.8) * s)), col)
        for deg in range(20, 160, 3):
            t = math.radians(deg)
            put(img, int(round(ox + (rxi - thick) * math.cos(t))),
                int(round(oy + (ryi - thick * 0.8) * math.sin(t))), dark)


def _spark(img, x, y, color, core=None):
    for dx, dy in [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)]:
        put(img, x + dx, y + dy, color)
    if core is not None:
        put(img, x, y, core)


# ===========================================================================
# REQUIRED ITEMS (vertical slice)
# ===========================================================================


def ico_fuel_twig():
    img = canvas(32, 32)
    # back stick (darker)
    line(img, [(8, 8), (24, 27)], WOOD_DK, width=4)
    line(img, [(8, 8), (23, 25)], WOOD, width=2)
    line(img, [(8, 8), (22, 24)], WOOD_LT, width=1)
    # back twigs
    line(img, [(18, 18), (25, 18)], WOOD, width=2)
    put(img, 25, 17, WOOD_LT)
    put(img, 26, 18, WOOD_HI)
    line(img, [(11, 11), (5, 10)], WOOD, width=2)
    put(img, 5, 9, WOOD_LT)
    # front stick (lighter)
    line(img, [(5, 26), (26, 8)], WOOD_DK, width=4)
    line(img, [(5, 25), (25, 8)], WOOD, width=3)
    line(img, [(6, 24), (24, 8)], WOOD_LT, width=1)
    put(img, 5, 26, WOOD)
    put(img, 26, 8, WOOD_HI)
    # front twigs
    line(img, [(18, 14), (24, 14)], WOOD, width=2)
    put(img, 25, 13, WOOD_LT)
    put(img, 26, 14, WOOD_HI)
    line(img, [(19, 14), (23, 10)], WOOD_LT, width=2)
    put(img, 24, 9, WOOD_HI)
    # bark nicks
    for p in [(12, 21), (15, 18), (9, 25), (20, 12)]:
        put(img, p[0], p[1], WOOD_DK)
    put(img, 13, 21, WOOD_HI)
    # dry cut ends
    put(img, 27, 8, PAPER2)
    put(img, 8, 9, PAPER2)
    # frost dusting
    for p in [(10, 23), (11, 22), (21, 11), (25, 17)]:
        put(img, p[0], p[1], GLASS_HI)
    put(img, 20, 14, SNOW)
    outline(img, INK0)
    return img


def ico_fuel_cardboard():
    img = canvas(32, 32)
    # flattened box: top face + front face
    poly(img, [(4, 15), (9, 7), (28, 5), (24, 13)], CARD_LT)
    poly(img, [(4, 15), (24, 13), (25, 28), (6, 28)], CARD)
    # top face lighting
    line(img, [(4, 15), (9, 7), (28, 5)], PAPER_HI)
    put(img, 10, 7, CARD_LT)
    # front fold edge
    line(img, [(4, 15), (24, 13)], CARD_DK)
    line(img, [(5, 16), (24, 14)], CARD_LT)
    # pencil/crease
    vline(img, 20, 14, 27, CARD_DK)
    vline(img, 21, 14, 27, CARD_LT)
    # packing tape strip
    poly(img, [(13, 14), (17, 13), (18, 28), (14, 28)], PAPER1)
    line(img, [(13, 14), (14, 28)], PAPER_HI)
    line(img, [(17, 13), (18, 28)], PAPER2)
    poly(img, [(13, 14), (17, 13), (21, 9), (17, 10)], PAPER1)
    line(img, [(17, 10), (21, 9)], PAPER_HI)
    # printed marks: fragile arrow, text bars, barcode
    rect(img, 7, 19, 11, 20, INK_SOFT)
    hline(img, 7, 12, 23, CARD_DK)
    hline(img, 7, 11, 25, CARD_DK)
    for x, y in [(8, 22), (10, 21)]:
        put(img, x, y, INK_SOFT)
    # little "up" arrows
    for x in (22, 25, 28):
        pass
    for x, y in [(22, 18), (21, 19), (22, 19), (23, 19), (24, 18)]:
        put(img, x, y, AMBER_DK)
    for x in range(21, 25, 2):
        vline(img, x, 22, 26, CARD_DK)
    # torn corner (top right) exposing corrugation
    for p in [(28, 5), (27, 5), (28, 6), (27, 6)]:
        put(img, p[0], p[1], T)
    put(img, 26, 6, CARD_LT)
    put(img, 27, 7, CARD_DK)
    put(img, 26, 5, CARD_DK)
    # scuffs / shadow
    _dither_where(img, lambda x, y: y >= 24 and x >= 18, CARD_DK, phase=0)
    for p in [(7, 17), (8, 17), (23, 26), (24, 25)]:
        put(img, p[0], p[1], CARD_DK)
    outline(img, INK0)
    return img


def ico_fuel_stump_log():
    img = canvas(32, 32)
    # bark body
    poly(img, [(5, 11), (25, 11), (24, 27), (6, 27)], WOOD)
    # bark strips: uneven grooves, lit on the left
    for x, c in [(7, WOOD_LT), (10, WOOD_DK), (13, WOOD_LT), (16, WOOD_DK), (19, WOOD_LT), (22, WOOD_DK)]:
        for y in range(13, 27):
            if (y + x * 3) % 9 == 0:
                continue
            put(img, x, y, c)
    for p in [(8, 16), (9, 17), (11, 22), (12, 23), (14, 15), (15, 16), (17, 24), (18, 25), (20, 19), (21, 20),
              (23, 15), (7, 24), (9, 13), (14, 26), (19, 14)]:
        put(img, p[0], p[1], WOOD_DK)
    for p in [(6, 14), (6, 15), (9, 14), (12, 17), (15, 21), (18, 14), (21, 24), (22, 13), (8, 20), (11, 26)]:
        put(img, p[0], p[1], WOOD_LT)
    _dither_where(img, lambda x, y: y >= 23 and x >= 14, WOOD_DK, phase=0)
    hline(img, 6, 23, 27, WOOD_DK)
    hline(img, 7, 22, 28, WOOD_DK)
    # top face: fresh wood with growth rings
    ellipse(img, 15, 11, 10, 4.4, CARD_LT)
    ellipse_ring(img, 15, 11, 7.8, 3.2, 1, CARD)
    ellipse_ring(img, 15, 11, 5.4, 2.1, 1, PAPER2)
    ellipse(img, 15, 11, 2.4, 1.0, CARD_DK)
    for p in [(7, 10), (8, 9), (9, 8), (10, 8), (11, 7), (12, 7)]:
        put(img, p[0], p[1], PAPER_HI)
    put(img, 15, 11, CARD)
    put(img, 16, 12, CARD_DK)
    line(img, [(15, 11), (21, 12)], CARD_DK)
    line(img, [(14, 11), (9, 10)], CARD_DK)
    line(img, [(21, 13), (22, 15)], WOOD_DK)
    # snow cap on the left shoulder (solid snow, cool trim only on the underside)
    ellipse(img, 9, 7, 5.2, 2.9, SNOW)
    ellipse(img, 6, 9.2, 2.2, 1.4, SNOW)
    for x in range(4, 15):
        if img.getpixel((x, 9))[3] and img.getpixel((x, 9)) == SNOW:
            put(img, x, 9, COLD_HI)
    for x in range(4, 15):
        if img.getpixel((x, 10))[3] and img.getpixel((x, 10)) == SNOW:
            put(img, x, 10, PAPER1 if x > 9 else COLD_HI)
    for p in [(6, 5), (7, 4), (8, 4), (9, 4), (10, 5), (11, 6)]:
        put(img, p[0], p[1], GLASS_HI)
    put(img, 5, 8, SNOW)
    put(img, 4, 9, COLD_HI)
    # a snapped branch stub on the right
    rect(img, 23, 16, 28, 19, WOOD_LT)
    hline(img, 23, 28, 16, WOOD_HI)
    hline(img, 23, 28, 19, WOOD_DK)
    vline(img, 24, 17, 18, WOOD_DK)
    circle(img, 28, 17.5, 1.8, CARD_LT)
    put(img, 28, 17, PAPER_HI)
    put(img, 28, 18, CARD_DK)
    # frost & bark flecks
    for p in [(9, 15), (14, 20), (20, 25), (17, 15)]:
        put(img, p[0], p[1], PAPER_HI)
    outline(img, INK0)
    return img


def ico_mat_newspaper():
    img = canvas(32, 32)
    # back sheet
    poly(img, [(3, 8), (26, 6), (29, 25), (6, 29)], PAPER1)
    line(img, [(3, 8), (26, 6)], PAPER_HI)
    # front sheet
    poly(img, [(5, 10), (25, 8), (27, 26), (8, 28)], PAPER0)
    line(img, [(5, 10), (25, 8)], PAPER_HI)
    line(img, [(25, 8), (27, 26)], PAPER2)
    line(img, [(8, 28), (27, 26)], PAPER2)
    # center fold
    line(img, [(15, 10), (16, 27)], PAPER1)
    line(img, [(16, 10), (17, 27)], PAPER_HI)
    # headline block + rules
    rect(img, 8, 12, 15, 13, INK_SOFT)
    hline(img, 8, 13, 15, PAPER_LO)
    for i, y in enumerate(range(17, 26, 2)):
        hline(img, 8, 12 - (i % 2), y, PAPER_LO)
    # photo block (right column) with dithered tone
    rect(img, 19, 12, 24, 17, PAPER1)
    dither(img, (19, 12, 24, 17), PAPER_LO, phase=0)
    put(img, 20, 13, PAPER_HI)
    put(img, 21, 15, PAPER_HI)
    hline(img, 19, 24, 17, PAPER2)
    hline(img, 19, 23, 19, PAPER_LO)
    hline(img, 19, 22, 21, PAPER_LO)
    # red stamp
    for dx, dy, col in [(0, -2, RED), (-1, -1, RED), (0, -1, RED), (1, -1, RED), (-2, 0, RED), (-1, 0, RED),
                        (0, 0, RED_DK), (1, 0, RED), (2, 0, RED_DK), (-1, 1, RED), (0, 1, RED), (1, 1, RED_DK),
                        (0, 2, RED_DK)]:
        put(img, 22 + dx, 23 + dy, col)
    put(img, 22, 22, RED)
    # dog-eared top-right corner
    for p in [(23, 8), (24, 8), (25, 8), (24, 9)]:
        put(img, p[0], p[1], PAPER_HI)
    put(img, 25, 9, PAPER2)
    line(img, [(23, 8), (25, 9)], PAPER2)
    # shadows and scuffs
    _dither_where(img, lambda x, y: x >= 21 and y >= 24, PAPER1, phase=0)
    for p in [(7, 19), (9, 22), (10, 25)]:
        put(img, p[0], p[1], PAPER1)
    outline(img, INK0)
    return img


def ico_food_steamed_bun():
    img = canvas(32, 32)
    # steam
    _steam(img, 10, 8, 6, SNOW, PAPER0)
    _steam(img, 21, 7, 5, PAPER0, SNOW, flip=-1)
    # bun (slightly flattened dome)
    ellipse(img, 16, 20, 10.5, 7.5, CREAM)
    _dither_where(img, lambda x, y: y >= 23 and x >= 15, CREAM_DK, phase=0)
    _dither_where(img, lambda x, y: y >= 25, PAPER1, phase=1)
    rect(img, 8, 26, 24, 27, CREAM_DK)
    hline(img, 9, 23, 28, PAPER1)
    # pleats pinched at the top
    for pts in [[(16, 12), (16, 15), (15, 18)], [(13, 13), (12, 16), (11, 19)], [(19, 13), (20, 16), (21, 19)],
                [(15, 13), (13, 17), (12, 21)], [(17, 13), (19, 17), (20, 21)], [(11, 15), (9, 19)],
                [(21, 15), (23, 19)]]:
        line(img, pts, CREAM_DK)
    # top knot swirl
    for p in [(16, 12), (15, 11), (16, 11), (17, 12), (16, 13)]:
        put(img, p[0], p[1], PAPER_HI)
    put(img, 15, 12, CREAM_DK)
    # lamp highlight on the upper-left dome
    for p in [(8, 17), (9, 16), (10, 15), (11, 14), (9, 18), (10, 17), (11, 16), (12, 15)]:
        put(img, p[0], p[1], CREAM_LT)
    for p in [(8, 17), (9, 16), (10, 15)]:
        put(img, p[0], p[1], GLASS_HI)
    # snow of flour specks
    for p in [(14, 22), (18, 20), (22, 23)]:
        put(img, p[0], p[1], SNOW)
    outline(img, INK0)
    return img


def ico_food_water():
    img = canvas(32, 32)
    # cap
    rect(img, 12, 3, 19, 6, COLD_LT)
    hline(img, 12, 19, 3, COLD_HI)
    for x in (14, 16, 18):
        vline(img, x, 4, 6, STEEL2)
    hline(img, 12, 19, 6, STEEL2)
    put(img, 12, 3, GLASS_HI)
    # neck
    rect(img, 12, 7, 19, 9, COLD_HI)
    vline(img, 12, 7, 9, SNOW)
    vline(img, 19, 7, 9, COLD_LT)
    hline(img, 12, 19, 8, COLD_LT)
    # shoulders + body (clear plastic)
    poly(img, [(12, 10), (19, 10), (21, 12), (22, 15), (22, 27), (20, 29), (11, 29), (9, 27), (9, 15), (10, 12)], COLD_LT)
    # water body
    poly(img, [(10, 17), (21, 17), (21, 27), (19, 28), (12, 28), (10, 27)], COLD)
    hline(img, 10, 21, 16, COLD_HI)
    put(img, 11, 15, COLD_HI)
    put(img, 14, 15, COLD_HI)
    put(img, 17, 16, COLD_HI)
    _dither_where(img, lambda x, y: y >= 22 and x >= 16, STEEL1, phase=0)
    # label band
    rect(img, 10, 19, 21, 24, PAPER0)
    hline(img, 10, 21, 19, PAPER_HI)
    hline(img, 10, 21, 24, PAPER1)
    vline(img, 21, 20, 24, PAPER1)
    hline(img, 13, 19, 21, INK_SOFT)
    hline(img, 13, 17, 23, PAPER_LO)
    # little mountain/drop mark on the label
    for p in [(11, 22), (12, 21), (11, 21), (12, 22)]:
        put(img, p[0], p[1], COLD_LT)
    put(img, 11, 21, STEEL2)
    # plastic highlight streaks
    for y in range(12, 19):
        put(img, 10, y, GLASS_HI if y < 16 else SNOW)
    put(img, 11, 11, GLASS_HI)
    put(img, 12, 10, GLASS_HI)
    put(img, 10, 26, SNOW)
    put(img, 11, 28, COLD_HI)
    # base ridges
    hline(img, 11, 20, 29, STEEL2)
    put(img, 13, 29, COLD_LT)
    put(img, 18, 29, COLD_LT)
    # right edge shadows
    _dither_where(img, lambda x, y: x >= 20 and 12 <= y <= 27, STEEL3, phase=0)
    outline(img, INK0)
    return img


def ico_food_bakery_bread():
    img = canvas(32, 32)
    # paper wrap under the loaf
    poly(img, [(4, 22), (8, 20), (24, 20), (28, 22), (27, 27), (5, 28)], PAPER0)
    line(img, [(4, 22), (8, 20), (24, 20), (28, 22)], PAPER_HI)
    line(img, [(5, 28), (27, 27)], PAPER2)
    line(img, [(27, 22), (27, 27)], PAPER1)
    # loaf
    poly(img, [(5, 18), (8, 12), (15, 9), (23, 10), (28, 15), (28, 20), (23, 23), (11, 23), (6, 21)], CARD_LT)
    # crust shading
    _dither_where(img, lambda x, y: y >= 19, CARD, phase=0)
    _dither_where(img, lambda x, y: y >= 21, CARD_DK, phase=1)
    _dither_where(img, lambda x, y: x >= 23 and y >= 13, CARD, phase=1)
    # lit crust
    for p in [(8, 13), (9, 12), (10, 11), (11, 10), (12, 10), (13, 9), (14, 9)]:
        put(img, p[0], p[1], WOOD_HI)
    for p in [(9, 12), (11, 10), (13, 9), (14, 9)]:
        put(img, p[0], p[1], PAPER_HI)
    # diagonal score cuts
    for pts in [[(12, 13), (15, 17)], [(17, 11), (21, 16)], [(22, 12), (25, 16)]]:
        xx0, yy0 = pts[0]
        xx1, yy1 = pts[1]
        line(img, pts, CARD_DK)
        line(img, [(xx0 - 1, yy0 + 1), (xx1 - 1, yy1 + 1)], AMBER_HI)
    # frost on the cold crust
    for p in [(16, 14), (23, 18), (10, 18), (19, 12)]:
        put(img, p[0], p[1], SNOW)
    # paper wrinkles
    for pts in [[(7, 23), (6, 26)], [(13, 24), (14, 27)], [(21, 24), (20, 26)], [(25, 23), (26, 25)]]:
        line(img, pts, PAPER1)
    hline(img, 8, 24, 28, PAPER2)
    outline(img, INK0)
    return img


def ico_food_canned_spam():
    img = canvas(32, 32)
    # can front (blue steel label)
    rect(img, 9, 5, 25, 27, STEEL2)  # include corners; corner columns added below
    rect(img, 9, 5, 25, 27, STEEL2)
    # top face
    rect(img, 6, 8, 22, 13, STEEL3)  # placeholder overwritten below
    # Actually build the can as a box shifted left; clear and redraw cleanly
    img = canvas(32, 32)
    # front face
    rect(img, 5, 10, 24, 27, STEEL2)
    # top face (lighter)
    rect(img, 7, 6, 26, 10, STEEL3)
    hline(img, 7, 26, 6, STEEL_HI)
    hline(img, 7, 26, 7, STEEL3)
    # side edge
    vline(img, 5, 10, 27, STEEL2)
    vline(img, 24, 10, 27, STEEL1)
    # place top face shifted one right to fake depth
    # front label area
    _dither_where(img, lambda x, y: x >= 18 and 12 <= y <= 26, STEEL1, phase=0)
    # label: top red band, meat picture, text bars
    rect(img, 6, 11, 23, 12, RED)
    hline(img, 6, 23, 11, RED_LT)
    # meat picture (pink slab) on the left
    rect(img, 8, 15, 16, 21, HAM)
    _dither_where(img, lambda x, y: 8 <= x <= 16 and 15 <= y <= 21 and (x + y) % 2 == 0 and x >= 12, HAM_DK, phase=0)
    hline(img, 8, 16, 15, HAM_LT)
    hline(img, 8, 15, 21, HAM_DK)
    vline(img, 16, 16, 21, HAM_DK)
    for p in [(9, 17), (10, 18), (12, 19), (14, 17)]:
        put(img, p[0], p[1], PAPER_HI)
    # text bars
    hline(img, 18, 22, 15, PAPER0)
    hline(img, 18, 21, 17, PAPER0)
    hline(img, 18, 22, 19, PAPER0)
    hline(img, 18, 20, 21, PAPER1)
    # bottom stripe
    rect(img, 6, 23, 23, 26, STEEL1)
    hline(img, 6, 23, 23, AMBER_DK)
    hline(img, 8, 21, 25, STEEL3)
    # left highlight & can seams
    vline(img, 5, 11, 27, STEEL3)
    vline(img, 6, 12, 26, STEEL2)
    put(img, 5, 10, STEEL_HI)
    hline(img, 6, 23, 27, STEEL0)
    # top face pull-tab ring
    ellipse_ring(img, 18, 8, 3.4, 1.5, 1, STEEL1)
    put(img, 16, 7, STEEL_DEEP)
    put(img, 20, 8, STEEL0)
    put(img, 22, 7, STEEL_HI)
    # can lid seam
    hline(img, 24, 26, 10, STEEL1)
    put(img, 26, 9, STEEL0)
    put(img, 26, 10, STEEL0)
    # tiny rust speck
    put(img, 22, 26, RUST_DK)
    put(img, 23, 25, RUST)
    outline(img, INK0)
    return img


def ico_food_warm_bread():
    img = canvas(32, 32)
    # steam
    _steam(img, 8, 10, 6, SNOW, PAPER0)
    _steam(img, 24, 9, 5, PAPER0, SNOW, flip=-1)
    # round hot loaf
    ellipse(img, 16, 21, 11, 7.2, CARD_LT)
    ellipse(img, 16, 17, 9.5, 5.2, CARD_LT)
    # golden crust shading
    _dither_where(img, lambda x, y: y >= 22 and x >= 14, CARD, phase=0)
    _dither_where(img, lambda x, y: y >= 25, CARD_DK, phase=1)
    _dither_where(img, lambda x, y: x >= 22 and 16 <= y <= 25, CARD, phase=1)
    for x, y in [(16, 27), (20, 26), (23, 24), (11, 26), (8, 23)]:
        put(img, x, y, CARD_DK)
    # warm lit top
    for p in [(8, 18), (9, 16), (10, 14), (12, 13), (14, 12), (16, 12), (18, 12), (20, 13), (22, 14)]:
        put(img, p[0], p[1], AMBER_HI)
    for p in [(10, 14), (12, 13), (14, 12), (16, 12)]:
        put(img, p[0], p[1], FIRE)
    for p in [(9, 16), (11, 14), (13, 13)]:
        put(img, p[0], p[1], AMBER)
    # cross scoring with warm flesh
    line(img, [(9, 20), (23, 20)], CARD_DK)
    line(img, [(16, 14), (16, 25)], CARD_DK)
    line(img, [(9, 19), (23, 19)], AMBER_HI)
    line(img, [(15, 14), (15, 25)], AMBER_HI)
    put(img, 16, 19, FIRE)
    put(img, 15, 20, FIRE)
    # melting butter pat
    rect(img, 13, 15, 17, 16, FIRE)
    hline(img, 13, 16, 15, GLASS_HI)
    put(img, 18, 17, AMBER_HI)
    put(img, 17, 17, AMBER_HI)
    # flour dusting
    for p in [(20, 22), (7, 21), (25, 20)]:
        put(img, p[0], p[1], PAPER_HI)
    outline(img, INK0)
    return img


def ico_food_convenience_ramen():
    img = canvas(32, 32)
    # steam
    _steam(img, 13, 9, 5, SNOW, PAPER0)
    _steam(img, 20, 9, 4, PAPER0, SNOW, flip=-1)
    # cup body (tapered)
    poly(img, [(8, 13), (23, 13), (21, 29), (10, 29)], PAPER0)
    # red band
    poly(img, [(9, 19), (22, 19), (21, 24), (10, 24)], RED)
    line(img, [(9, 19), (22, 19)], RED_LT)
    line(img, [(10, 24), (21, 24)], RED_DK)
    # cup print: paper text bars and a noodle swirl mark
    hline(img, 11, 18, 16, PAPER_LO)
    hline(img, 11, 16, 17, PAPER_LO)
    for p in [(12, 21), (13, 21), (14, 21), (15, 21), (13, 22), (14, 22)]:
        put(img, p[0], p[1], FIRE)
    # shading
    _dither_where(img, lambda x, y: x >= 18 and y >= 14, PAPER1, phase=0)
    _dither_where(img, lambda x, y: x >= 19 and y >= 25, PAPER2, phase=1)
    vline(img, 10, 15, 28, PAPER_HI)
    vline(img, 11, 14, 15, PAPER_HI)
    # cup rim
    ellipse(img, 15.5, 13, 8, 3, PAPER0)
    hline(img, 8, 23, 13, PAPER_HI)
    # noodle surface
    ellipse(img, 15.5, 13, 6.5, 2.2, AMBER)
    for p in [(11, 13), (12, 12), (13, 13), (14, 12), (15, 13), (16, 12), (17, 13), (18, 12), (19, 13)]:
        put(img, p[0], p[1], PAPER0)
    put(img, 12, 12, AMBER_HI)
    put(img, 16, 13, FIRE)
    put(img, 17, 12, GREEN_LT)
    # peeled foil lid (upper right)
    poly(img, [(17, 11), (27, 4), (29, 8), (23, 12), (20, 13)], STEEL3)
    line(img, [(17, 11), (27, 4)], SNOW)
    line(img, [(27, 4), (29, 8)], STEEL2)
    line(img, [(23, 12), (29, 8)], STEEL2)
    line(img, [(19, 11), (26, 6)], STEEL_HI)
    dither(img, (20, 8, 28, 12), STEEL2, phase=0)
    put(img, 28, 5, GLASS_HI)
    # chopsticks resting against the cup? small wooden sticks at lower left
    line(img, [(4, 29), (10, 22)], WOOD_LT)
    line(img, [(6, 30), (11, 24)], WOOD)
    put(img, 4, 28, WOOD_HI)
    # shading on base
    hline(img, 10, 21, 29, PAPER2)
    put(img, 13, 29, PAPER1)
    outline(img, INK0)
    return img


def ico_food_hot_spam():
    img = canvas(32, 32)
    # steam
    _steam(img, 12, 10, 6, SNOW, PAPER0)
    _steam(img, 21, 12, 5, PAPER0, SNOW, flip=-1)
    # can body
    rect(img, 6, 17, 25, 28, STEEL2)
    hline(img, 6, 25, 17, STEEL3)
    hline(img, 6, 25, 28, STEEL1)
    vline(img, 6, 18, 28, STEEL3)
    vline(img, 25, 18, 28, STEEL1)
    _dither_where(img, lambda x, y: x >= 18 and y >= 20 and y <= 28, STEEL1, phase=0)
    # label
    rect(img, 7, 22, 24, 26, PAPER0)
    hline(img, 7, 24, 22, PAPER_HI)
    hline(img, 7, 24, 26, PAPER1)
    rect(img, 8, 23, 12, 25, RED)
    hline(img, 14, 22, 24, INK_SOFT)
    hline(img, 14, 20, 25, PAPER_LO)
    # can rim / open top
    ellipse(img, 15.5, 17, 9.6, 3.0, STEEL3)
    ellipse(img, 15.5, 17, 8.2, 2.2, CARD_DK)
    # fried spam slices
    poly(img, [(8, 13), (18, 10), (21, 17), (20, 19), (10, 20)], HAM)
    line(img, [(8, 13), (18, 10)], HAM_LT)
    line(img, [(10, 20), (20, 19)], HAM_DK)
    line(img, [(9, 16), (19, 13)], HAM_DK)
    line(img, [(10, 18), (20, 15)], HAM_LT)
    # grill marks on slice 1
    for p in [(11, 16), (12, 15), (13, 17), (14, 14), (15, 16), (16, 13)]:
        put(img, p[0], p[1], HAM_DK)
    poly(img, [(16, 9), (25, 11), (25, 19), (20, 20), (18, 15)], HAM)
    line(img, [(16, 9), (25, 11)], HAM_LT)
    line(img, [(20, 20), (25, 19)], HAM_DK)
    line(img, [(18, 13), (25, 15)], HAM_DK)
    line(img, [(19, 15), (25, 17)], HAM_LT)
    for p in [(21, 13), (22, 14), (23, 15), (24, 16), (21, 16), (22, 17)]:
        put(img, p[0], p[1], HAM_DK)
    # sizzle highlights
    for p in [(13, 12), (20, 12), (24, 21), (8, 16)]:
        put(img, p[0], p[1], PAPER_HI)
    put(img, 16, 10, AMBER_HI)
    outline(img, INK0)
    return img


def ico_food_boiled_water():
    img = canvas(32, 32)
    # steam
    _steam(img, 12, 11, 7, SNOW, PAPER0)
    _steam(img, 20, 10, 6, PAPER0, SNOW, flip=-1)
    # iron pot (reuse bowl construction, darker)
    rect(img, 3, 18, 4, 21, STEEL2)
    put(img, 3, 18, STEEL3)
    put(img, 3, 19, STEEL3)
    rect(img, 27, 18, 28, 21, STEEL1)
    put(img, 28, 18, STEEL2)
    m = Image.new("L", img.size, 0)
    ImageDraw.Draw(m).pieslice((5, 8, 27, 28), start=0, end=180, fill=255)
    img.paste(solid(img.size, STEEL1), mask=m)
    _dither_where(img, lambda x, y: x >= 17 and y >= 20, STEEL0, phase=0)
    _dither_where(img, lambda x, y: x <= 9 and y >= 20, STEEL2, phase=0)
    for p in [(7, 19), (7, 20), (8, 21), (8, 22), (9, 23), (10, 24)]:
        put(img, p[0], p[1], STEEL3)
    # rivets on the pot
    for p in [(10, 22), (22, 22), (16, 26)]:
        put(img, p[0], p[1], STEEL3)
        put(img, p[0] + 1, p[1] + 1, STEEL0)
    # foot
    rect(img, 12, 28, 20, 29, STEEL1)
    hline(img, 13, 16, 28, STEEL2)
    # rim
    ellipse(img, 16, 18, 11, 4, STEEL2)
    ellipse(img, 16, 18, 10, 3.4, STEEL0)
    # water
    ellipse(img, 16, 18, 9, 2.6, COLD)
    for p in [(10, 18), (11, 17), (13, 17), (15, 16), (18, 17), (20, 17), (22, 18)]:
        put(img, p[0], p[1], COLD_HI)
    for p in [(12, 16), (16, 17)]:
        put(img, p[0], p[1], SNOW)
    # bubbles
    for cx, cy in [(12, 18), (16, 19), (20, 18), (14, 17)]:
        put(img, cx, cy, GLASS_HI)
        put(img, cx - 1, cy, SNOW)
        put(img, cx, cy - 1, SNOW)
    for p in [(9, 19), (17, 18), (22, 19), (13, 20)]:
        put(img, p[0], p[1], COLD_LT)
    # rim glints
    for p in [(7, 17), (8, 16), (9, 16), (10, 15)]:
        put(img, p[0], p[1], STEEL3)
    put(img, 9, 16, STEEL_HI)
    # a few drips on the outside
    for p in [(24, 21), (24, 23)]:
        put(img, p[0], p[1], COLD_LT)
    outline(img, INK0)
    return img


def ico_food_raw_noodles():
    img = canvas(32, 32)
    # bundle of straight dry noodles standing upright with a slight fan
    strands = [(9, 5, 10, 28), (12, 4, 12, 29), (15, 4, 15, 29), (18, 4, 17, 29), (21, 5, 20, 28),
               (7, 7, 8, 27), (23, 7, 22, 27)]
    for i, (x0, y0, x1, y1) in enumerate(strands):
        col = [PAPER0, CREAM_DK, PAPER1, PAPER0, CREAM_DK, PAPER1, PAPER0][i]
        line(img, [(x0, y0), (x1, y1)], col, width=3)
        line(img, [(x0, y0), (x1 - 1, y1 - 1)], PAPER_HI if i % 2 == 0 else CREAM_LT)
    # shaded right edge
    for i in range(3):
        put(img, 22 - i, 28 - i, PAPER2)
    # cut ends on top
    for (x0, y0, x1, y1), c in zip(strands, [CREAM_LT, PAPER_HI, CREAM_LT, PAPER_HI, PAPER0, PAPER0, PAPER0]):
        put(img, x0, y0 - 1, c)
    # paper band with ink label
    rect(img, 6, 14, 25, 20, STEEL2)
    hline(img, 6, 25, 14, STEEL3)
    hline(img, 6, 25, 19, STEEL1)
    hline(img, 6, 25, 20, STEEL0)
    rect(img, 11, 15, 20, 19, PAPER0)
    hline(img, 11, 20, 15, PAPER_HI)
    hline(img, 12, 19, 17, INK_SOFT)
    hline(img, 12, 16, 18, PAPER_LO)
    # red band ends
    vline(img, 8, 15, 19, RED)
    vline(img, 9, 15, 19, RED)
    vline(img, 24, 15, 19, RED_DK)
    vline(img, 23, 15, 19, RED)
    put(img, 8, 15, RED_LT)
    # band shadow
    hline(img, 7, 24, 21, PAPER2)
    # frayed bottom ends
    for p in [(9, 29), (11, 29), (13, 30), (16, 30), (19, 29), (21, 29)]:
        put(img, p[0], p[1], PAPER0)
    # bottom shading
    _dither_where(img, lambda x, y: y >= 25, PAPER1, phase=0)
    # a single stray noodle curling off
    line(img, [(25, 13), (28, 12), (29, 14), (27, 15)], CREAM_DK)
    put(img, 28, 11, PAPER_HI)
    outline(img, INK0)
    return img


def ico_food_cheap_liquor():
    img = canvas(32, 32)
    # cap
    rect(img, 12, 3, 19, 6, RED)
    hline(img, 12, 18, 3, RED_LT)
    hline(img, 12, 19, 6, RED_DK)
    vline(img, 19, 3, 6, RED_DK)
    put(img, 13, 4, HAM_LT)
    # neck
    rect(img, 12, 7, 19, 10, COLD_LT)
    vline(img, 12, 7, 10, SNOW)
    vline(img, 19, 7, 10, STEEL3)
    hline(img, 12, 19, 9, STEEL3)
    # shoulder + body glass
    poly(img, [(12, 11), (19, 11), (21, 13), (22, 17), (22, 27), (20, 29), (11, 29), (9, 27), (9, 17), (10, 13)], COLD_HI)
    # amber liquor inside
    poly(img, [(10, 15), (21, 15), (21, 27), (19, 28), (12, 28), (10, 27)], AMBER)
    hline(img, 10, 21, 14, AMBER_HI)
    put(img, 11, 13, AMBER)
    put(img, 12, 13, AMBER)
    put(img, 17, 13, AMBER)
    # liquid shade
    _dither_where(img, lambda x, y: x >= 16 and 16 <= y <= 28, AMBER_DK, phase=0)
    _dither_where(img, lambda x, y: y >= 25 and x >= 13, AMBER_DK, phase=1)
    vline(img, 10, 16, 25, AMBER_HI)
    put(img, 11, 16, FIRE)
    # paper label with red diamond
    rect(img, 11, 18, 20, 24, PAPER0)
    hline(img, 11, 20, 18, PAPER_HI)
    hline(img, 11, 20, 24, PAPER1)
    for dx, dy, col in [(0, -1, RED), (-1, 0, RED), (0, 0, RED_DK), (1, 0, RED), (0, 1, RED_DK)]:
        put(img, 14 + dx, 21 + dy, col)
    put(img, 14, 20, RED_LT)
    hline(img, 17, 19, 20, INK_SOFT)
    hline(img, 17, 18, 22, PAPER_LO)
    # glass highlights
    for y in (14, 15, 16, 17, 18, 19, 25, 26):
        put(img, 10, y, GLASS_HI)
    put(img, 11, 12, GLASS_HI)
    put(img, 10, 28, SNOW)
    put(img, 11, 28, AMBER_HI)
    # bottle base
    hline(img, 11, 20, 29, STEEL2)
    put(img, 12, 29, AMBER_DK)
    put(img, 19, 29, AMBER_DK)
    # right glass edge
    _dither_where(img, lambda x, y: x >= 20 and 13 <= y <= 28, STEEL3, phase=0)
    put(img, 21, 28, STEEL2)
    outline(img, INK0)
    return img


def ico_tool_fire_axe():
    return icon_axe()


def ico_tool_lighter():
    img = canvas(32, 32)
    # lower case body
    rect(img, 11, 15, 21, 28, STEEL2)
    hline(img, 11, 21, 15, STEEL3)
    vline(img, 11, 16, 28, STEEL3)
    vline(img, 12, 16, 27, STEEL_HI)
    vline(img, 21, 16, 28, STEEL0)
    _dither_where(img, lambda x, y: x >= 16 and y >= 20, STEEL1, phase=0)
    # bottom cap + hinge shadow
    hline(img, 11, 21, 28, STEEL0)
    for p in [(11, 28), (21, 28), (11, 27), (21, 27)]:
        put(img, p[0], p[1], T)
    # engraved diamond (worn amber paint)
    for dx, dy, col in [(0, -2, AMBER_DK), (-1, -1, AMBER), (0, -1, AMBER_HI), (1, -1, AMBER),
                        (-2, 0, AMBER_DK), (-1, 0, AMBER_HI), (0, 0, FIRE), (1, 0, AMBER), (2, 0, AMBER_DK),
                        (-1, 1, AMBER), (0, 1, AMBER_DK), (1, 1, AMBER_DK), (0, 2, AMBER_DK)]:
        put(img, 16 + dx, 21 + dy, col)
    # metal band
    hline(img, 11, 21, 17, STEEL1)
    hline(img, 11, 21, 18, STEEL2)
    # chimney / wick collar
    rect(img, 17, 11, 21, 14, STEEL1)
    hline(img, 17, 21, 11, STEEL2)
    for x in (18, 20):
        put(img, x, 11, STEEL0)
    put(img, 19, 6, AMBER)
    put(img, 19, 7, AMBER_HI)
    # open lid flipped to the left
    poly(img, [(11, 15), (5, 8), (8, 4), (14, 9), (15, 15)], STEEL2)
    line(img, [(5, 8), (8, 4)], STEEL3)
    line(img, [(8, 4), (14, 9)], STEEL3)
    line(img, [(5, 8), (11, 15)], STEEL0)
    line(img, [(7, 7), (11, 6)], STEEL1)
    line(img, [(8, 9), (13, 13)], STEEL1)
    _dither_where(img, lambda x, y: 5 <= x <= 9 and 6 <= y <= 14, STEEL1, phase=0)
    put(img, 6, 7, STEEL_HI)
    put(img, 8, 5, STEEL_HI)
    # hinge
    rect(img, 10, 14, 12, 16, STEEL1)
    put(img, 10, 14, STEEL3)
    # flame
    poly(img, [(19, 2), (22, 6), (23, 9), (22, 12), (20, 14), (18, 12), (17, 9), (18, 6)], AMBER)
    poly(img, [(19, 5), (21, 8), (21, 11), (20, 12), (18, 11), (18, 8)], AMBER_HI)
    poly(img, [(19, 8), (20, 10), (20, 12), (19, 12), (18, 10)], FIRE)
    put(img, 19, 6, GLASS_HI)
    put(img, 17, 7, AMBER_DK)
    put(img, 23, 8, AMBER_DK)
    # glowing sparks
    put(img, 23, 4, AMBER_HI)
    put(img, 16, 5, AMBER)
    outline(img, INK0)
    return img


def ico_tool_flashlight():
    img = canvas(32, 32)
    # tail cap
    rect(img, 3, 12, 5, 21, STEEL1)
    hline(img, 3, 5, 12, STEEL3)
    hline(img, 3, 5, 21, STEEL0)
    put(img, 4, 13, STEEL2)
    # body
    rect(img, 6, 12, 21, 21, STEEL2)
    hline(img, 6, 21, 12, STEEL3)
    hline(img, 6, 21, 21, STEEL0)
    hline(img, 6, 21, 13, STEEL_HI)
    for x in range(8, 19, 3):
        vline(img, x, 14, 20, STEEL0)
        put(img, x + 1, 14, STEEL1)
        put(img, x + 1, 19, STEEL1)
    _dither_where(img, lambda x, y: x >= 16 and y >= 18, STEEL1, phase=0)
    # switch
    rect(img, 11, 9, 15, 11, AMBER)
    hline(img, 11, 15, 9, AMBER_HI)
    put(img, 11, 9, FIRE)
    hline(img, 11, 15, 11, AMBER_DK)
    put(img, 15, 11, AMBER_DK)
    # head (flared)
    poly(img, [(21, 12), (27, 9), (27, 24), (21, 21)], STEEL2)
    line(img, [(21, 12), (27, 9)], STEEL3)
    line(img, [(21, 21), (27, 24)], STEEL0)
    line(img, [(22, 14), (27, 11)], STEEL_HI)
    line(img, [(23, 18), (24, 18)], STEEL1)
    _dither_where(img, lambda x, y: 23 <= x <= 26 and y >= 18, STEEL1, phase=0)
    # lens rim + glowing lens
    rect(img, 27, 8, 29, 25, STEEL3)
    hline(img, 27, 29, 8, STEEL_HI)
    vline(img, 29, 9, 24, STEEL2)
    hline(img, 27, 29, 25, STEEL1)
    rect(img, 28, 10, 29, 23, FIRE)
    rect(img, 28, 12, 28, 21, GLASS_HI)
    rect(img, 29, 12, 29, 21, AMBER_HI)
    hline(img, 28, 29, 10, GLASS_HI)
    hline(img, 28, 29, 23, AMBER_HI)
    # glow rays
    for p in [(30, 12), (30, 16), (30, 20), (29, 6), (29, 27)]:
        put(img, p[0], p[1], AMBER_HI)
    # strap lug
    put(img, 6, 11, STEEL3)
    put(img, 6, 22, STEEL0)
    outline(img, INK0)
    return img


def ico_tool_wire_hook():
    img = canvas(32, 32)
    # handle loop at the bottom-left
    circle(img, 8, 25, 4, STEEL2)
    circle(img, 8, 25, 2.2, T)
    put(img, 5, 22, STEEL_HI)
    put(img, 6, 21, STEEL_HI)
    put(img, 10, 28, STEEL0)
    # shaft: from the handle up to the hook
    line(img, [(10, 22), (23, 7)], STEEL1, width=4)
    line(img, [(10, 21), (22, 6)], STEEL3, width=2)
    line(img, [(10, 20), (22, 5)], STEEL_HI, width=1)
    # hook at the top right: bends down and curls back
    line(img, [(23, 7), (26, 6), (28, 9), (27, 13), (24, 15), (22, 14)], STEEL1, width=4)
    line(img, [(23, 6), (26, 5), (28, 8), (27, 12), (24, 14), (22, 13)], STEEL3, width=2)
    line(img, [(24, 6), (27, 8), (27, 11)], SNOW, width=1)
    put(img, 28, 9, STEEL_HI)
    put(img, 25, 15, STEEL0)
    put(img, 22, 15, STEEL0)
    put(img, 23, 4, STEEL_HI)
    # tape/rag wrap around the middle of the shaft
    for i in range(2):
        x = 15 + i * 4
        y = 15 - i * 3
        line(img, [(x - 2, y - 2), (x + 2, y + 2)], AMBER_DK, width=2)
        line(img, [(x - 2, y - 3), (x + 2, y + 1)], AMBER, width=1)
        put(img, x - 2, y - 3, AMBER_HI)
    # rust flecks
    for p in [(12, 19), (20, 10), (26, 11), (9, 28)]:
        put(img, p[0], p[1], RUST)
    put(img, 13, 18, RUST_LT)
    # little hooks nicks / snow specks
    put(img, 7, 29, SNOW)
    put(img, 21, 8, GLASS_HI)
    outline(img, INK0)
    return img


def ico_tool_radio():
    img = canvas(32, 32)
    # antenna
    line(img, [(24, 9), (29, 3)], STEEL3)
    put(img, 29, 2, STEEL_HI)
    put(img, 30, 3, STEEL_HI)
    # carry handle arc
    line(img, [(11, 11), (12, 8), (15, 7), (18, 7), (21, 8), (22, 11)], STEEL2, width=2)
    line(img, [(12, 8), (15, 7), (18, 7)], STEEL3, width=1)
    # body (bakelite brown)
    rect(img, 5, 11, 26, 28, LEATHER)
    for p in [(5, 11), (26, 11), (5, 28), (26, 28)]:
        put(img, p[0], p[1], T)
    hline(img, 5, 26, 11, LEATHER_HI)
    hline(img, 6, 25, 12, LEATHER_LT)
    vline(img, 5, 12, 27, LEATHER_LT)
    vline(img, 26, 12, 27, LEATHER_DK)
    hline(img, 6, 25, 28, LEATHER_DK)
    _dither_where(img, lambda x, y: x >= 20 and y >= 22, LEATHER_DK, phase=0)
    # speaker grille (left)
    circle(img, 12, 20, 5.2, LEATHER_DK)
    circle(img, 12, 20, 4.4, STEEL0)
    for yy in (17, 20, 23):
        for xx in (9, 12, 15):
            put(img, xx, yy, STEEL3 if xx == 9 else STEEL2)
            put(img, xx + 1, yy, STEEL1)
    put(img, 10, 18, STEEL_HI)
    put(img, 11, 17, STEEL2)
    # dial window
    rect(img, 18, 15, 24, 19, PAPER0)
    hline(img, 18, 24, 15, PAPER_HI)
    hline(img, 18, 24, 19, PAPER1)
    for x in (19, 20, 22, 23):
        put(img, x, 16, PAPER_LO)
    vline(img, 21, 15, 19, AMBER)
    put(img, 21, 16, AMBER_HI)
    # knobs
    circle(img, 19, 23, 2, STEEL2)
    circle(img, 24, 23, 2, STEEL2)
    put(img, 18, 22, STEEL_HI)
    put(img, 23, 22, STEEL_HI)
    put(img, 20, 24, STEEL0)
    put(img, 25, 24, STEEL0)
    put(img, 19, 23, AMBER)
    put(img, 24, 23, AMBER_DK)
    # feet
    rect(img, 7, 28, 9, 29, LEATHER_DK)
    rect(img, 22, 28, 24, 29, LEATHER_DK)
    # small brand plate
    hline(img, 18, 23, 26, LEATHER_LT)
    put(img, 24, 26, AMBER_DK)
    outline(img, INK0)
    return img


def ico_med_gauze():
    img = canvas(32, 32)
    # roll body (upright)
    rect(img, 8, 10, 24, 24, PAPER0)
    # top face with spiral
    ellipse(img, 16, 10, 8, 3.6, PAPER_HI)
    ellipse_ring(img, 16, 10, 5.6, 2.3, 1, PAPER2)
    ellipse(img, 16, 10, 3.4, 1.3, PAPER0)
    put(img, 16, 10, PAPER2)
    put(img, 15, 10, PAPER2)
    # body shading and layers
    _dither_where(img, lambda x, y: x >= 20 and 12 <= y <= 24, PAPER1, phase=0)
    _dither_where(img, lambda x, y: x >= 22, PAPER2, phase=1)
    for y in (15, 19, 22):
        hline(img, 9, 23, y, PAPER1)
        put(img, 23, y, PAPER2)
    vline(img, 9, 13, 24, PAPER_HI)
    vline(img, 8, 12, 24, PAPER2)
    put(img, 10, 14, GLASS_HI)
    put(img, 10, 16, PAPER_HI)
    put(img, 10, 20, PAPER_HI)
    # rolled end cap at the left (curl)
    ellipse(img, 8, 17, 1.6, 7, PAPER1)
    # loose tail with red cross
    poly(img, [(23, 22), (27, 23), (28, 28), (23, 29), (21, 25)], PAPER0)
    line(img, [(23, 22), (27, 23)], PAPER_HI)
    line(img, [(23, 29), (28, 28)], PAPER1)
    line(img, [(21, 25), (23, 29)], PAPER2)
    rect(img, 24, 24, 24, 27, RED)
    rect(img, 22, 25, 26, 25, RED)
    put(img, 24, 25, RED_DK)
    put(img, 23, 25, RED_LT)
    # bottom shadow of the roll
    hline(img, 9, 23, 24, PAPER1)
    put(img, 12, 25, PAPER1)
    put(img, 18, 25, PAPER2)
    outline(img, INK0)
    return img


def ico_med_vaseline():
    img = canvas(32, 32)
    # tin lid
    rect(img, 10, 5, 21, 8, STEEL2)
    hline(img, 10, 21, 5, STEEL3)
    hline(img, 10, 21, 8, STEEL0)
    for x in (12, 15, 18, 20):
        vline(img, x, 6, 7, STEEL1)
    put(img, 11, 6, STEEL_HI)
    # glass jar body
    rect(img, 8, 9, 23, 28, COLD_HI)
    # petrolatum inside
    rect(img, 9, 10, 22, 27, CREAM_LT)
    _dither_where(img, lambda x, y: x >= 18 and y >= 18, CREAM_DK, phase=0)
    _dither_where(img, lambda x, y: y >= 25 and x >= 13, CREAM_DK, phase=1)
    # glass edges
    vline(img, 8, 10, 27, GLASS_HI)
    vline(img, 9, 11, 26, SNOW)
    vline(img, 23, 10, 27, STEEL3)
    _dither_where(img, lambda x, y: x >= 21 and 11 <= y <= 18, COLD_HI, phase=0)
    # paper label with red medic cross
    rect(img, 10, 16, 21, 24, PAPER0)
    hline(img, 10, 21, 16, PAPER_HI)
    hline(img, 10, 21, 24, PAPER1)
    vline(img, 21, 17, 24, PAPER1)
    # red cross
    rect(img, 15, 18, 16, 22, RED)
    rect(img, 13, 19, 18, 20, RED)
    put(img, 13, 19, RED_LT)
    put(img, 15, 18, RED_LT)
    put(img, 16, 22, RED_DK)
    put(img, 18, 20, RED_DK)
    # label text
    hline(img, 11, 13, 22, PAPER_LO)
    hline(img, 18, 19, 22, PAPER_LO)
    # cream top glints
    put(img, 11, 11, GLASS_HI)
    put(img, 12, 11, GLASS_HI)
    put(img, 13, 12, SNOW)
    put(img, 11, 12, SNOW)
    # base rim
    hline(img, 8, 23, 28, STEEL2)
    hline(img, 9, 22, 29, STEEL1)
    put(img, 10, 29, STEEL3)
    # lid lip overlap
    rect(img, 9, 8, 22, 9, STEEL2)
    hline(img, 9, 22, 8, STEEL0)
    put(img, 9, 9, STEEL1)
    outline(img, INK0)
    return img


def ico_mat_wire():
    img = canvas(32, 32)
    # coil of thick galvanized wire
    _coil_stack(img, 15.5, 17, 11.5, 7.6, STEEL3, STEEL_HI, SNOW, STEEL1, rings=4, thick=3, up=1.9)
    # loose end curling up from the front loop
    line(img, [(25, 21), (29, 18), (29, 13)], STEEL3, width=3)
    line(img, [(25, 20), (28, 17), (28, 14)], STEEL_HI, width=1)
    put(img, 29, 12, SNOW)
    put(img, 28, 13, STEEL_HI)
    put(img, 29, 22, STEEL2)
    # dark gaps and glints
    for p in [(12, 17), (19, 20), (16, 9)]:
        put(img, p[0], p[1], STEEL_DEEP)
    put(img, 10, 13, SNOW)
    put(img, 9, 15, STEEL_HI)
    put(img, 21, 12, STEEL_HI)
    outline(img, INK0)
    return img


def ico_mat_cloth():
    img = canvas(32, 32)
    # red strip behind
    line(img, [(4, 20), (9, 23), (14, 19), (20, 23), (27, 19)], RED_DK, width=6)
    line(img, [(4, 19), (9, 22), (14, 18), (20, 22), (27, 18)], RED, width=4)
    line(img, [(5, 18), (9, 20), (14, 17), (20, 20), (27, 17)], RED_LT, width=1)
    for i, x in enumerate(range(6, 27, 3)):
        put(img, x, 20 + (1 if i % 2 else 0), PAPER0)
        put(img, x + 1, 20 + (1 if i % 2 else 0), GREEN_DK)
    # green strip on top
    line(img, [(5, 10), (10, 8), (15, 12), (20, 8), (27, 12)], GREEN_DK, width=6)
    line(img, [(5, 9), (10, 7), (15, 11), (20, 7), (27, 11)], GREEN, width=4)
    line(img, [(6, 8), (10, 6), (15, 10), (20, 6), (27, 10)], GREEN_LT, width=1)
    for i, x in enumerate(range(8, 28, 4)):
        put(img, x, 7 + (i % 2), GREEN_HI)
        put(img, x + 1, 9 + (i % 2), GREEN_DK)
    # frayed ends
    for p in [(3, 8), (3, 10), (4, 11)]:
        put(img, p[0], p[1], GREEN_LT if p[1] < 10 else GREEN)
    for p in [(28, 11), (28, 13), (29, 12)]:
        put(img, p[0], p[1], GREEN if p[1] == 11 else GREEN_DK)
    for p in [(2, 19), (3, 23), (28, 20), (29, 18)]:
        put(img, p[0], p[1], RED if p[1] < 21 else RED_DK)
    # dropped threads
    line(img, [(14, 24), (16, 27), (18, 26)], PAPER1)
    line(img, [(10, 26), (12, 28)], RED_DK)
    put(img, 16, 28, PAPER0)
    # shadow dither on the bottom of the red strip
    _dither_where(img, lambda x, y: y >= 22, RED_DK, phase=0)
    outline(img, INK0)
    return img


def ico_mat_wood_plank():
    img = canvas(32, 32)
    # plank front face (slight perspective)
    poly(img, [(5, 12), (27, 9), (28, 21), (6, 24)], WOOD_LT)
    # top edge (thickness)
    poly(img, [(5, 12), (27, 9), (26, 8), (6, 10)], WOOD_HI)
    line(img, [(6, 10), (26, 8)], PAPER_HI)
    line(img, [(5, 12), (27, 9)], WOOD_HI)
    # end grain on the right
    poly(img, [(27, 9), (28, 21), (26, 22), (26, 8)], CARD_LT)
    line(img, [(27, 9), (28, 21)], WOOD_LT)
    # shadow side
    line(img, [(6, 24), (28, 21)], WOOD_DK)
    # wood grain
    for pts in [[(7, 15), (19, 13)], [(8, 19), (24, 16)], [(10, 22), (22, 20)], [(9, 13), (14, 12)]]:
        line(img, pts, WOOD)
    put(img, 16, 14, WOOD_DK)
    put(img, 17, 14, WOOD_DK)
    # knot
    ellipse(img, 20, 18, 2.2, 1.4, WOOD_DK)
    put(img, 20, 18, WOOD)
    put(img, 21, 17, WOOD)
    # nails
    for cx, cy in [(9, 14), (23, 11), (8, 21)]:
        put(img, cx, cy, STEEL_HI)
        put(img, cx + 1, cy, STEEL3)
        put(img, cx + 1, cy + 1, STEEL1)
        put(img, cx, cy + 1, STEEL0)
    # split at the left end
    line(img, [(6, 22), (12, 21)], CARD_DK)
    line(img, [(7, 23), (10, 22)], CARD)
    # splinters
    put(img, 27, 12, CARD_LT)
    put(img, 28, 14, CREAM_DK)
    # shade lower-right
    _dither_where(img, lambda x, y: x >= 12 and x + y >= 38, CARD, phase=0)
    outline(img, INK0)
    return img


def ico_scrap_plastic_bottle():
    img = canvas(32, 32)
    # crushed clear plastic bottle (upright, wavy dented sides)
    poly(img, [(12, 5), (19, 5), (19, 9), (20, 10), (23, 14), (21, 17), (23, 20), (21, 23), (22, 27), (21, 29),
               (10, 29), (9, 27), (11, 23), (9, 20), (11, 17), (9, 14), (12, 10), (12, 9)], COLD_HI)
    # shading: right/lower crumples
    _dither_where(img, lambda x, y: x >= 18 and y >= 13, STEEL3, phase=0)
    _dither_where(img, lambda x, y: x >= 21 and y >= 18, COLD_LT, phase=1)
    _dither_where(img, lambda x, y: y >= 25 and x >= 14, COLD_LT, phase=0)
    # crumple folds
    for pts in [[(13, 10), (11, 14), (13, 17), (11, 20), (13, 23), (12, 27)],
                [(18, 10), (21, 14), (19, 17), (21, 20), (19, 23), (20, 27)]]:
        line(img, pts, STEEL3)
    for pts in [[(13, 17), (15, 19)], [(11, 20), (12, 22)], [(19, 17), (17, 19)], [(21, 20), (20, 22)],
                [(17, 11), (15, 13)], [(14, 25), (16, 26)]]:
        line(img, pts, COLD_LT)
    # highlights
    for y in (11, 12, 13, 14, 15, 18, 19, 22, 23, 25, 26):
        x = 11 if 17 <= y <= 23 else 10
        if not (16 <= y <= 21 and x == 10):
            put(img, x, y, GLASS_HI)
    put(img, 12, 10, GLASS_HI)
    put(img, 13, 9, SNOW)
    put(img, 13, 9, SNOW)
    put(img, 11, 16, SNOW)
    put(img, 12, 24, SNOW)
    put(img, 20, 12, COLD_HI)
    # torn label remnant
    poly(img, [(11, 15), (18, 14), (19, 21), (12, 22)], PAPER1)
    line(img, [(11, 15), (18, 14)], PAPER0)
    line(img, [(12, 22), (19, 21)], PAPER2)
    hline(img, 13, 17, 17, PAPER_LO)
    hline(img, 13, 16, 19, PAPER_LO)
    put(img, 18, 18, STEEL3)
    put(img, 19, 16, PAPER1)
    put(img, 11, 17, PAPER_HI)
    # open jagged neck top
    hline(img, 12, 19, 5, STEEL2)
    for p in [(13, 5), (14, 5), (17, 5), (18, 5)]:
        put(img, p[0], p[1], T)
    put(img, 12, 5, COLD_HI)
    put(img, 15, 5, STEEL3)
    put(img, 19, 5, STEEL3)
    put(img, 12, 6, SNOW)
    put(img, 13, 6, COLD_LT)
    put(img, 18, 6, STEEL3)
    put(img, 16, 6, COLD_LT)
    # loose cap on the ground
    rect(img, 3, 25, 8, 28, COLD_LT)
    hline(img, 3, 8, 25, COLD_HI)
    hline(img, 3, 8, 28, STEEL2)
    vline(img, 5, 26, 28, STEEL2)
    vline(img, 7, 26, 28, STEEL2)
    put(img, 3, 26, GLASS_HI)
    put(img, 4, 27, SNOW)
    # shadow
    put(img, 22, 29, STEEL1)
    put(img, 23, 29, STEEL1)
    outline(img, INK0)
    return img


def ico_scrap_tin_can():
    img = canvas(32, 32)
    # top rim ellipse
    ellipse(img, 16, 8, 7.2, 2.6, STEEL3)
    hline(img, 9, 22, 7, STEEL_HI)
    # body
    rect(img, 9, 8, 22, 27, STEEL2)
    # crushed dent on the right
    poly(img, [(21, 13), (24, 15), (24, 21), (22, 23), (22, 18)], STEEL3)
    line(img, [(22, 13), (24, 15), (24, 21), (22, 23)], STEEL_HI)
    line(img, [(22, 15), (23, 17), (23, 20)], STEEL2)
    # opening
    ellipse(img, 16, 8, 5.4, 1.7, STEEL_DEEP)
    hline(img, 11, 16, 6, STEEL1)
    # pull tab
    ellipse_ring(img, 18, 8, 2.4, 1.1, 1, STEEL3)
    put(img, 18, 8, STEEL1)
    # label band, torn
    rect(img, 9, 13, 22, 21, PAPER1)
    hline(img, 9, 22, 13, PAPER0)
    hline(img, 9, 22, 21, PAPER2)
    rect(img, 9, 15, 22, 16, STEEL2)
    hline(img, 9, 21, 15, STEEL3)
    hline(img, 11, 18, 18, PAPER_LO)
    hline(img, 11, 16, 20, PAPER_LO)
    # torn label corner
    for p in [(19, 18), (20, 18), (21, 17), (20, 19), (21, 19)]:
        put(img, p[0], p[1], STEEL2)
    put(img, 19, 17, STEEL_HI)
    # highlight column
    vline(img, 11, 10, 26, STEEL3)
    vline(img, 12, 11, 25, STEEL_HI)
    for y in (13, 17, 20, 24):
        put(img, 11, y, SNOW)
    # label x2 shadow left
    vline(img, 9, 9, 26, STEEL2)
    # bottom
    hline(img, 9, 22, 26, STEEL1)
    hline(img, 10, 21, 27, STEEL0)
    put(img, 14, 28, STEEL1)
    put(img, 17, 28, STEEL1)
    # rust specks
    for p in [(20, 24), (21, 25), (13, 22), (9, 24)]:
        put(img, p[0], p[1], RUST)
    put(img, 20, 23, RUST_LT)
    outline(img, INK0)
    return img


def ico_scrap_iron():
    img = canvas(32, 32)
    # rusty I-beam chunk standing on end (clearly reads as structural scrap iron)
    # top flange
    rect(img, 4, 6, 27, 11, STEEL2)
    hline(img, 4, 27, 6, STEEL_HI)
    hline(img, 4, 27, 7, STEEL3)
    hline(img, 5, 26, 8, STEEL2)
    hline(img, 4, 27, 11, STEEL1)
    # web
    rect(img, 11, 12, 20, 21, STEEL1)
    vline(img, 11, 12, 21, STEEL2)
    vline(img, 12, 12, 21, STEEL2)
    vline(img, 19, 12, 21, STEEL0)
    vline(img, 20, 12, 21, STEEL_DEEP)
    _dither_where(img, lambda x, y: 13 <= x <= 18 and 12 <= y <= 21 and (x + y) % 2 == 0, STEEL0, phase=0)
    _dither_where(img, lambda x, y: 11 <= x <= 14 and 14 <= y <= 20 and (x + y) % 2 == 1, STEEL2, phase=0)
    hline(img, 11, 20, 12, STEEL0)
    # bottom flange
    rect(img, 4, 22, 27, 27, STEEL2)
    hline(img, 4, 27, 22, STEEL3)
    hline(img, 5, 26, 23, STEEL2)
    hline(img, 4, 27, 26, STEEL1)
    hline(img, 4, 27, 27, STEEL0)
    hline(img, 11, 20, 21, STEEL0)
    # bolt holes
    for cx, cy in [(8, 9), (23, 9), (8, 24), (23, 24)]:
        ellipse(img, cx, cy, 1.5, 1.2, STEEL_DEEP)
        put(img, cx - 1, cy - 1, STEEL_HI)
        put(img, cx + 1, cy + 1, STEEL0)
    # ragged/torn ends
    for p in [(27, 7), (27, 8), (26, 9), (4, 24), (4, 25), (5, 26)]:
        put(img, p[0], p[1], T)
    put(img, 26, 6, STEEL_HI)
    put(img, 5, 22, STEEL_HI)
    put(img, 24, 27, STEEL1)
    # rust patches (welding of orange/brown)
    for p in [(6, 10), (7, 10), (9, 11), (12, 11), (16, 11), (17, 11), (14, 13), (15, 14), (14, 15), (18, 16),
              (17, 17), (13, 19), (14, 20), (6, 22), (7, 23), (9, 25), (10, 25), (17, 25), (18, 26), (21, 22),
              (24, 8), (25, 10), (20, 23), (22, 26)]:
        put(img, p[0], p[1], RUST)
    for p in [(6, 10), (16, 11), (14, 13), (18, 16), (9, 25), (17, 25), (24, 8), (21, 22)]:
        put(img, p[0], p[1], RUST_LT)
    for p in [(7, 11), (17, 12), (15, 15), (19, 17), (10, 26), (18, 27), (25, 11), (22, 23)]:
        put(img, p[0], p[1], RUST_DK)
    _dither_where(img, lambda x, y: x >= 18 and y >= 24 and img.getpixel((x, y))[0] == STEEL2[0], RUST_DK, phase=0)
    # raw steel sparkles and scratches
    for p in [(20, 7), (5, 8), (18, 22), (12, 23), (22, 6)]:
        put(img, p[0], p[1], STEEL_HI)
    line(img, [(14, 17), (16, 19)], STEEL2)
    line(img, [(20, 14), (19, 16)], STEEL2)
    # bent rebar stub behind the top-right
    line(img, [(24, 5), (28, 3), (30, 5)], RUST_DK, width=2)
    line(img, [(25, 4), (28, 2), (29, 4)], RUST, width=1)
    put(img, 30, 6, RUST_LT)
    put(img, 29, 3, RUST_DK)
    # snow dust on the top flange
    for p in [(6, 5), (7, 5), (8, 5), (9, 5), (15, 5), (16, 6)]:
        put(img, p[0], p[1], SNOW)
    put(img, 7, 5, GLASS_HI)
    put(img, 17, 5, COLD_HI)
    outline(img, INK0)
    return img


def ico_scrap_copper_wire():
    img = canvas(32, 32)
    # bright copper coil (warm, valuable scrap)
    _coil_stack(img, 15.5, 17, 11.5, 7.6, COPPER_LT, COPPER_HI, FIRE, COPPER_DK, rings=4, thick=3, up=1.9)
    # loose end curling up from the front loop
    line(img, [(25, 21), (29, 18), (29, 13)], COPPER_LT, width=3)
    line(img, [(25, 20), (28, 17), (28, 14)], COPPER_HI, width=1)
    put(img, 29, 12, FIRE)
    put(img, 28, 13, COPPER_HI)
    put(img, 29, 22, COPPER)
    # glints
    for p in [(10, 13), (9, 15), (14, 11), (21, 12), (12, 21)]:
        put(img, p[0], p[1], FIRE)
    put(img, 16, 22, COPPER_DK)
    put(img, 20, 19, COPPER)
    # dark gaps
    for p in [(12, 17), (19, 20)]:
        put(img, p[0], p[1], COPPER_DK)
    outline(img, INK0)
    return img


def ico_mat_old_quilt():
    img = canvas(32, 32)
    # lower fold
    rect(img, 5, 19, 27, 27, PAPER1)
    for p in [(5, 19), (27, 19), (5, 27), (27, 27)]:
        put(img, p[0], p[1], T)
    # patchwork on the lower fold
    patches = [
        (6, 21, RED), (10, 21, PAPER0), (14, 21, GREEN), (18, 21, AMBER_DK), (22, 21, RED_DK),
        (6, 25, GREEN_DK), (10, 25, RED), (14, 25, PAPER1), (18, 25, GREEN), (22, 25, PAPER0),
    ]
    for x, y, c in patches:
        rect(img, x, y, x + 3, y + 3, c)
    # stitching
    for x in range(8, 26, 2):
        put(img, x, 20, PAPER_HI)
        put(img, x, 24, PAPER_LO)
    for y in range(21, 28, 2):
        put(img, 24, y, PAPER_LO)
    hline(img, 6, 26, 28, PAPER1)
    # shade lower fold
    _dither_where(img, lambda x, y: y >= 25 and x >= 18, PAPER2, phase=0)
    # top fold (thick, rounded)
    rect(img, 7, 12, 25, 21, PAPER0)
    for p in [(7, 12), (25, 12), (7, 21), (25, 21)]:
        put(img, p[0], p[1], T)
    hline(img, 8, 24, 12, PAPER_HI)
    hline(img, 7, 25, 21, PAPER2)
    # top patchwork
    top_patches = [
        (8, 14, RED), (12, 14, GREEN), (16, 14, PAPER1), (20, 14, RED_DK),
        (8, 18, PAPER1), (12, 18, RED_DK), (16, 18, GREEN), (20, 18, AMBER_DK),
    ]
    for x, y, c in top_patches:
        rect(img, x, y, x + 3, y + 3, c)
    # lit top-left patches
    put(img, 8, 14, RED_LT)
    put(img, 12, 14, GREEN_LT)
    put(img, 16, 14, PAPER_HI)
    # seams between patches
    for x in (12, 16, 20):
        vline(img, x, 14, 20, PAPER_LO)
    hline(img, 8, 23, 18, PAPER_LO)
    # stitches on the seams
    for x in range(9, 24, 2):
        put(img, x, 13, PAPER_HI)
    for y in (16, 20):
        put(img, 11, y, PAPER_HI)
        put(img, 15, y, PAPER_HI)
        put(img, 19, y, PAPER_HI)
    # folded thickness edge
    hline(img, 8, 24, 22, CARD_DK)
    hline(img, 9, 23, 23, PAPER1)
    # sagging fold line highlight
    for p in [(8, 13), (9, 13), (10, 13), (11, 13)]:
        put(img, p[0], p[1], GLASS_HI)
    # snow dusting on top
    for p in [(11, 12), (16, 12), (18, 13), (22, 13), (14, 16)]:
        put(img, p[0], p[1], SNOW)
    put(img, 17, 12, GLASS_HI)
    put(img, 22, 12, COLD_HI)
    # a hanging corner triangle
    poly(img, [(25, 22), (29, 24), (26, 27)], PAPER0)
    line(img, [(25, 22), (29, 24)], PAPER_HI)
    put(img, 28, 24, PAPER1)
    put(img, 27, 26, PAPER2)
    outline(img, INK0)
    return img


# ===========================================================================
# EXTRA ITEMS (remaining ConfigSource ids)
# ===========================================================================


def ico_fuel_furniture_wood():
    img = canvas(32, 32)
    # broken chair legs / slats
    poly(img, [(4, 24), (8, 26), (26, 7), (23, 5)], WOOD_LT)
    line(img, [(4, 24), (23, 5)], WOOD_HI)
    line(img, [(8, 26), (26, 7)], WOOD_DK)
    line(img, [(6, 24), (24, 7)], WOOD)
    # second broken slat crossing
    poly(img, [(6, 7), (9, 5), (26, 23), (22, 25)], WOOD)
    line(img, [(6, 7), (22, 25)], WOOD_DK)
    line(img, [(9, 5), (26, 23)], WOOD_LT)
    # jagged broken ends with splinters
    for p in [(4, 24), (7, 22), (26, 7), (25, 9)]:
        put(img, p[0] + 1, p[1], WOOD_HI)
    line(img, [(4, 24), (2, 26)], WOOD_LT)
    line(img, [(26, 23), (29, 25)], WOOD_LT)
    line(img, [(6, 7), (4, 5)], WOOD_LT)
    # nails protruding
    for p in [(14, 13), (16, 17), (18, 11)]:
        put(img, p[0], p[1], STEEL_HI)
        put(img, p[0] + 1, p[1] + 1, STEEL0)
    # cracked paint (old furniture lacquer)
    for p in [(9, 22), (10, 22), (21, 10), (20, 11)]:
        put(img, p[0], p[1], CARD_LT)
    # splinter bits
    for p in [(4, 17), (5, 16), (27, 16), (28, 15), (12, 3), (13, 3)]:
        put(img, p[0], p[1], WOOD)
    # shadow
    _dither_where(img, lambda x, y: y >= 22 and x >= 14, WOOD_DK, phase=0)
    outline(img, INK0)
    return img


def ico_fuel_coal_cinder():
    img = canvas(32, 32)
    # honeycomb coal briquette (cylinder with 7 holes)
    ellipse(img, 16, 9, 10, 4, STEEL2)
    ellipse(img, 16, 9, 8.6, 3.1, STEEL1)
    # body
    rect(img, 6, 9, 26, 26, STEEL1)
    poly(img, [(6, 26), (16, 29), (26, 26), (26, 25), (6, 25)], STEEL0)
    # side shading
    _dither_where(img, lambda x, y: x >= 20 and y >= 12, STEEL0, phase=0)
    vline(img, 6, 10, 25, STEEL2)
    vline(img, 7, 11, 25, STEEL2)
    hline(img, 7, 25, 26, INK0)
    # holes on the top face (honeycomb: 7 holes)
    for cx, cy, rx, ry in [(16, 9, 1.7, 1.0), (12, 7.6, 1.6, 0.9), (20, 7.6, 1.6, 0.9),
                           (12, 10.6, 1.6, 0.9), (20, 10.6, 1.6, 0.9), (16, 6.4, 1.4, 0.8), (16, 11.6, 1.4, 0.8)]:
        ellipse(img, cx, cy, rx, ry, INK0)
        put(img, cx, cy + 1, STEEL1)
    # hole mouths on the side showing the honeycomb
    for x in (9, 13, 17, 21, 25):
        rect(img, x - 1, 21, x, 23, STEEL_DEEP)
        put(img, x - 1, 20, INK0)
    # lit dust on the rim (ash)
    for p in [(8, 8), (9, 7), (13, 5), (14, 5)]:
        put(img, p[0], p[1], STEEL3)
    put(img, 9, 7, STEEL_HI)
    # snow dust on top
    for p in [(22, 8), (23, 9), (7, 10)]:
        put(img, p[0], p[1], SNOW)
    # soot/ash flecks
    for p in [(10, 17), (18, 16), (23, 22), (12, 24), (15, 19)]:
        put(img, p[0], p[1], INK0)
    # smouldering ember crack
    for p in [(11, 18), (12, 19), (11, 20)]:
        put(img, p[0], p[1], RED_DK)
    put(img, 12, 18, AMBER_DK)
    outline(img, INK0)
    return img


def ico_food_noodles_vinegar():
    img = canvas(32, 32)
    _steam(img, 12, 10, 6, SNOW, PAPER0)
    _steam(img, 20, 9, 5, PAPER0, SNOW, flip=-1)
    # iron basin
    rect(img, 3, 18, 4, 21, STEEL2)
    rect(img, 27, 18, 28, 21, STEEL1)
    m = Image.new("L", img.size, 0)
    ImageDraw.Draw(m).pieslice((5, 8, 27, 28), start=0, end=180, fill=255)
    img.paste(solid(img.size, STEEL1), mask=m)
    _dither_where(img, lambda x, y: x >= 17 and y >= 20, STEEL0, phase=0)
    _dither_where(img, lambda x, y: x <= 9 and y >= 20, STEEL2, phase=0)
    for p in [(7, 19), (7, 20), (8, 21), (8, 22), (9, 23), (10, 24)]:
        put(img, p[0], p[1], STEEL3)
    rect(img, 12, 28, 20, 29, STEEL1)
    hline(img, 13, 16, 28, STEEL2)
    ellipse(img, 16, 18, 11, 4, STEEL2)
    ellipse(img, 16, 18, 10, 3.4, STEEL0)
    # dark broth
    ellipse(img, 16, 18, 9, 2.6, AMBER_DK)
    # noodles
    for pts in [[(9, 18), (11, 17), (13, 18), (15, 17), (17, 18)], [(12, 19), (14, 20), (16, 19), (18, 20), (20, 19)],
                [(17, 17), (19, 18), (21, 17), (22, 18)]]:
        line(img, pts, PAPER0)
        for x, y in pts:
            put(img, x, y + 1, PAPER1)
    # vinegar drops (dark)
    for p in [(19, 19), (20, 20), (10, 19), (14, 18)]:
        put(img, p[0], p[1], RED_DK)
    # scallion / green
    for p in [(11, 16), (21, 19)]:
        put(img, p[0], p[1], GREEN_LT)
    for p in [(7, 17), (8, 16), (9, 16)]:
        put(img, p[0], p[1], STEEL3)
    # small vinegar bottle tucked on the right?
    # rim glints
    put(img, 7, 20, STEEL3)
    put(img, 25, 19, STEEL2)
    outline(img, INK0)
    return img


def ico_food_trash_leftovers():
    img = canvas(32, 32)
    # dented tin plate
    ellipse(img, 16, 22, 12, 6, STEEL1)
    ellipse(img, 16, 21, 11, 5, STEEL2)
    ellipse(img, 16, 21, 9, 3.8, STEEL0)
    _dither_where(img, lambda x, y: y >= 22 and x >= 18, STEEL0, phase=0)
    # leftovers pile: rice, scraps, bone
    for p in [(10, 20), (11, 19), (12, 20), (13, 19), (14, 21), (15, 20), (16, 22), (9, 22), (12, 22), (17, 19), (18, 20)]:
        put(img, p[0], p[1], PAPER0)
    for p in [(11, 20), (13, 20), (15, 21), (17, 20)]:
        put(img, p[0], p[1], PAPER_HI)
    # fish bone
    line(img, [(17, 18), (25, 21)], PAPER_HI, width=2)
    for i in range(4):
        x = 19 + i * 2
        y = 18 + (i * 3) // 4
        put(img, x - 1, y - 1, PAPER0)
        put(img, x + 1, y - 1, PAPER0)
    circle(img, 26, 21, 1.6, PAPER0)
    put(img, 26, 21, INK0)
    # green mold / veg scraps
    for p in [(9, 19), (14, 18), (21, 21), (23, 20), (8, 21)]:
        put(img, p[0], p[1], GREEN_DK)
    for p in [(9, 19), (14, 18), (22, 21)]:
        put(img, p[0], p[1], GREEN_LT)
    # mystery brown scraps
    for p in [(19, 22), (20, 23), (14, 23), (15, 23)]:
        put(img, p[0], p[1], RUST_DK)
    put(img, 20, 22, RUST)
    put(img, 14, 23, RUST)
    # plate rim highlights
    for p in [(6, 20), (7, 19), (8, 18), (12, 16), (13, 16)]:
        put(img, p[0], p[1], STEEL3)
    put(img, 7, 19, STEEL_HI)
    for p in [(26, 24), (27, 23)]:
        put(img, p[0], p[1], STEEL0)
    # dropped scraps below
    put(img, 12, 28, PAPER1)
    put(img, 20, 28, GREEN_DK)
    put(img, 21, 27, PAPER0)
    outline(img, INK0)
    return img


def ico_food_vinegar():
    img = canvas(32, 32)
    # dark bottle
    rect(img, 12, 3, 19, 6, STEEL1)
    hline(img, 12, 19, 3, STEEL2)
    vline(img, 13, 4, 5, STEEL3)
    rect(img, 13, 7, 18, 10, STEEL0)
    poly(img, [(13, 11), (18, 11), (21, 14), (22, 18), (22, 28), (20, 29), (11, 29), (9, 28), (9, 18), (10, 14)],
         COLD_DK)
    # dark vinegar liquid visible
    poly(img, [(10, 17), (21, 17), (21, 28), (19, 28), (12, 28), (10, 28)], STEEL_DEEP)
    # glass highlights
    for y in (15, 16, 17, 18, 19, 20, 25):
        put(img, 10, y, COLD_LT)
    put(img, 11, 13, COLD_HI)
    put(img, 12, 12, COLD_LT)
    put(img, 10, 21, COLD_LT)
    # paper label
    rect(img, 11, 18, 20, 25, PAPER1)
    hline(img, 11, 20, 18, PAPER0)
    hline(img, 11, 20, 25, PAPER2)
    # "醋" suggests a dark brush character
    for p in [(15, 20), (16, 20), (14, 21), (15, 21), (16, 21), (17, 21), (15, 22), (16, 22), (14, 23), (15, 23),
              (16, 23), (17, 23)]:
        put(img, p[0], p[1], INK_SOFT)
    put(img, 15, 24, RED_DK)
    put(img, 16, 24, RED_DK)
    put(img, 12, 21, PAPER_LO)
    # base
    hline(img, 11, 20, 29, STEEL0)
    put(img, 21, 28, COLD_LT)
    # right highlights
    _dither_where(img, lambda x, y: x >= 19 and 14 <= y <= 28, COLD_LT, phase=0)
    put(img, 17, 14, COLD_LT)
    outline(img, INK0)
    return img


def ico_food_hot_soup():
    img = canvas(32, 32)
    _steam(img, 12, 10, 6, SNOW, PAPER0)
    _steam(img, 20, 9, 5, PAPER0, SNOW, flip=-1)
    # enamel bowl with blue rim
    rect(img, 3, 18, 4, 21, STEEL2)
    rect(img, 27, 18, 28, 21, STEEL1)
    m = Image.new("L", img.size, 0)
    ImageDraw.Draw(m).pieslice((5, 8, 27, 28), start=0, end=180, fill=255)
    img.paste(solid(img.size, STEEL1), mask=m)
    # white enamel band
    for x in range(7, 26):
        y = 21 + (2 if x > 15 else 0)
        pass
    _dither_where(img, lambda x, y: x >= 17 and y >= 20, STEEL0, phase=0)
    for p in [(7, 19), (7, 20), (8, 21), (8, 22), (9, 23), (10, 24)]:
        put(img, p[0], p[1], STEEL3)
    # enamel blue stripe near the rim
    for x in range(7, 26):
        if 8 <= x <= 24:
            put(img, x, 20 + (1 if x > 16 else 0), COLD_LT)
    rect(img, 12, 28, 20, 29, STEEL1)
    hline(img, 13, 16, 28, STEEL2)
    ellipse(img, 16, 18, 11, 4, STEEL2)
    ellipse(img, 16, 18, 10, 3.4, STEEL0)
    # amber broth with noodles
    ellipse(img, 16, 18, 9, 2.6, AMBER)
    for pts in [[(9, 18), (11, 17), (13, 18), (15, 17), (17, 18)], [(11, 19), (13, 20), (15, 19), (17, 20), (19, 19)],
                [(18, 17), (20, 18), (22, 17)]]:
        line(img, pts, PAPER0)
    for p in [(10, 17), (12, 16)]:
        put(img, p[0], p[1], FIRE)
    for p in [(15, 20), (17, 21), (20, 19)]:
        put(img, p[0], p[1], AMBER_DK)
    put(img, 13, 16, GREEN_LT)
    put(img, 19, 18, GREEN)
    # chopsticks
    line(img, [(23, 16), (30, 3)], WOOD_LT)
    line(img, [(22, 17), (28, 4)], WOOD)
    put(img, 28, 3, WOOD_HI)
    put(img, 29, 3, WOOD_HI)
    put(img, 22, 16, WOOD_DK)
    # rim glints
    for p in [(7, 17), (8, 16), (9, 16), (10, 15)]:
        put(img, p[0], p[1], STEEL3)
    put(img, 8, 16, STEEL_HI)
    outline(img, INK0)
    return img


def ico_food_roasted_sweet_potato():
    img = canvas(32, 32)
    _steam(img, 14, 10, 5, SNOW, PAPER0)
    _steam(img, 20, 11, 4, PAPER0, SNOW, flip=-1)
    # paper wrap under
    poly(img, [(4, 23), (9, 21), (24, 21), (28, 23), (27, 28), (5, 29)], PAPER0)
    line(img, [(4, 23), (9, 21), (24, 21), (28, 23)], PAPER_HI)
    line(img, [(5, 29), (27, 28)], PAPER2)
    for pts in [[(8, 24), (7, 27)], [(13, 25), (14, 28)], [(22, 25), (21, 27)], [(25, 24), (26, 26)]]:
        line(img, pts, PAPER1)
    # charred skin
    ellipse(img, 16, 19, 11, 6.5, RUST_DK)
    _dither_where(img, lambda x, y: y >= 20, RUST, phase=0)
    _dither_where(img, lambda x, y: y >= 22 and x >= 16, WOOD_DK, phase=1)
    # split open: glowing orange flesh
    poly(img, [(8, 17), (14, 13), (22, 13), (26, 18), (20, 20), (12, 20)], AMBER)
    poly(img, [(10, 17), (14, 14), (21, 14), (24, 18), (19, 18), (13, 18)], AMBER_HI)
    poly(img, [(12, 17), (15, 15), (20, 15), (22, 17), (18, 17), (15, 17)], FIRE)
    line(img, [(8, 17), (14, 13), (22, 13), (26, 18)], RUST_DK)
    for p in [(13, 16), (17, 15), (20, 17)]:
        put(img, p[0], p[1], AMBER_DK)
    # char marks
    for p in [(6, 19), (7, 21), (11, 23), (17, 23), (23, 22), (26, 20), (15, 25)]:
        put(img, p[0], p[1], WOOD_DK)
    for p in [(8, 18), (9, 22), (24, 21)]:
        put(img, p[0], p[1], RUST_LT)
    # sugar glints
    for p in [(16, 14), (19, 16)]:
        put(img, p[0], p[1], GLASS_HI)
    # paper shadow
    _dither_where(img, lambda x, y: y >= 26 and x >= 16, PAPER1, phase=0)
    outline(img, INK0)
    return img


def ico_food_cigarette_butt():
    img = canvas(32, 32)
    # cigarette 1 (with ember)
    line(img, [(4, 22), (20, 10)], PAPER0, width=4)
    line(img, [(4, 21), (19, 10)], PAPER_HI, width=1)
    line(img, [(5, 23), (20, 12)], PAPER1, width=1)
    # filter end (amber/brown) at the right
    line(img, [(17, 12), (20, 10)], CARD, width=4)
    line(img, [(18, 11), (19, 10)], CARD_LT, width=1)
    line(img, [(17, 14), (21, 11)], CARD_DK, width=1)
    # ash + ember at the left tip
    rect(img, 3, 21, 5, 24, STEEL2)
    put(img, 3, 21, STEEL3)
    put(img, 3, 24, STEEL1)
    put(img, 4, 19, STEEL3)
    put(img, 3, 19, STEEL2)
    put(img, 6, 20, RED_DK)
    put(img, 5, 20, AMBER)
    put(img, 6, 19, AMBER_HI)
    put(img, 7, 19, STEEL3)
    # cigarette 2 (shorter, unlit) lying below
    line(img, [(8, 27), (23, 20)], PAPER1, width=4)
    line(img, [(8, 26), (22, 20)], PAPER0, width=1)
    line(img, [(9, 28), (23, 21)], PAPER2, width=1)
    line(img, [(20, 21), (23, 20)], CARD, width=4)
    line(img, [(21, 20), (22, 20)], CARD_LT, width=1)
    line(img, [(20, 23), (24, 21)], CARD_DK, width=1)
    # ash tip
    put(img, 7, 27, STEEL2)
    put(img, 7, 28, STEEL1)
    put(img, 8, 29, STEEL2)
    # a little ash flake
    put(img, 28, 25, STEEL2)
    put(img, 29, 26, STEEL1)
    put(img, 12, 9, STEEL2)
    put(img, 13, 8, STEEL1)
    # paper seams
    for p in [(10, 21), (13, 19), (15, 17)]:
        put(img, p[0], p[1], PAPER2)
    for p in [(12, 26), (16, 24), (18, 23)]:
        put(img, p[0], p[1], PAPER_LO)
    outline(img, INK0)
    return img


def ico_med_antipyretic():
    img = canvas(32, 32)
    # medicine box tilted
    poly(img, [(5, 11), (25, 8), (28, 24), (8, 28)], PAPER0)
    line(img, [(5, 11), (25, 8)], PAPER_HI)
    line(img, [(25, 8), (28, 24)], PAPER1)
    line(img, [(8, 28), (28, 24)], PAPER2)
    # blue stripe
    poly(img, [(6, 17), (26, 14), (26, 18), (7, 21)], STEEL2)
    line(img, [(6, 17), (26, 14)], STEEL3)
    line(img, [(7, 21), (26, 18)], STEEL1)
    # red cross roundel
    circle(img, 13, 14, 4.2, RED)
    hline(img, 11, 15, 13, PAPER_HI)
    vline(img, 13, 11, 15, PAPER_HI)
    put(img, 10, 12, RED_LT)
    put(img, 16, 16, RED_DK)
    # text bars
    hline(img, 18, 24, 11, PAPER_LO)
    hline(img, 19, 23, 13, PAPER_LO)
    # pills showing through a window
    rect(img, 16, 19, 23, 23, STEEL0)
    for cx in (18, 21):
        put(img, cx, 21, PAPER_HI)
        put(img, cx + 1, 21, PAPER0)
        put(img, cx, 22, PAPER1)
    # corner fold
    for p in [(25, 8), (24, 9), (25, 9)]:
        put(img, p[0], p[1], PAPER_HI)
    put(img, 23, 9, PAPER2)
    # shadow on the box's lower right
    _dither_where(img, lambda x, y: y >= 23 and x >= 16, PAPER1, phase=0)
    # a loose tablet
    circle(img, 26, 28, 1.5, PAPER_HI)
    put(img, 26, 28, PAPER0)
    put(img, 27, 29, STEEL1)
    outline(img, INK0)
    return img


def ico_med_antidiarrheal():
    img = canvas(32, 32)
    # foil blister sheet
    poly(img, [(4, 9), (26, 6), (29, 25), (7, 29)], STEEL2)
    line(img, [(4, 9), (26, 6)], STEEL_HI)
    line(img, [(26, 6), (29, 25)], STEEL1)
    line(img, [(7, 29), (29, 25)], STEEL0)
    _dither_where(img, lambda x, y: x + y >= 34, STEEL1, phase=0)
    # blister bubbles (2x2) with capsules
    for cx, cy in [(11, 13), (20, 11), (13, 21), (22, 19)]:
        ellipse(img, cx, cy, 3.6, 2.6, STEEL3)
        ellipse(img, cx, cy, 2.8, 1.9, PAPER0)
        # red/white capsule
        rect(img, cx - 2, cy - 1, cx, cy, RED)
        rect(img, cx + 1, cy - 1, cx + 2, cy, PAPER_HI)
        hline(img, cx - 2, cx + 2, cy, RED_DK)
        put(img, cx - 2, cy - 1, RED_LT)
        put(img, cx + 2, cy, STEEL1)
        put(img, cx, cy + 1, PAPER1)
        put(img, cx - 3, cy + 2, STEEL2)
    # foil glints
    for p in [(6, 10), (7, 10), (8, 9), (25, 8)]:
        put(img, p[0], p[1], STEEL_HI)
    # printed batch code
    for p in [(24, 22), (25, 22), (27, 22), (24, 24), (26, 24), (28, 24)]:
        put(img, p[0], p[1], STEEL1)
    outline(img, INK0)
    return img


def ico_med_alcohol():
    img = canvas(32, 32)
    # pump / spray top
    rect(img, 13, 3, 18, 5, STEEL3)
    hline(img, 13, 18, 3, STEEL_HI)
    rect(img, 19, 4, 22, 6, STEEL2)
    put(img, 22, 4, STEEL_HI)
    put(img, 22, 6, STEEL0)
    vline(img, 15, 4, 6, STEEL3)
    rect(img, 12, 6, 19, 9, STEEL2)
    hline(img, 12, 19, 6, STEEL3)
    hline(img, 12, 19, 9, STEEL1)
    put(img, 13, 7, STEEL_HI)
    # shoulders + bottle body
    poly(img, [(12, 10), (19, 10), (21, 12), (22, 15), (22, 27), (20, 29), (11, 29), (9, 27), (9, 15), (10, 12)], COLD_HI)
    # liquid: clear alcohol (very pale blue)
    poly(img, [(10, 16), (21, 16), (21, 27), (19, 28), (12, 28), (10, 27)], COLD_LT)
    _dither_where(img, lambda x, y: x >= 16 and 17 <= y <= 28, COLD, phase=0)
    # label with red cross
    rect(img, 11, 17, 20, 25, PAPER0)
    hline(img, 11, 20, 17, PAPER_HI)
    hline(img, 11, 20, 25, PAPER1)
    vline(img, 20, 18, 25, PAPER1)
    rect(img, 15, 19, 16, 23, RED)
    rect(img, 13, 20, 18, 21, RED)
    put(img, 13, 20, RED_LT)
    put(img, 15, 19, RED_LT)
    put(img, 16, 23, RED_DK)
    hline(img, 11, 13, 23, PAPER_LO)
    # glass highlights
    for y in range(11, 17):
        put(img, 11, y, GLASS_HI if y < 14 else SNOW)
    put(img, 10, 18, GLASS_HI)
    put(img, 10, 19, SNOW)
    put(img, 10, 26, SNOW)
    put(img, 11, 28, COLD_HI)
    # base
    hline(img, 11, 20, 29, STEEL2)
    put(img, 12, 29, COLD_HI)
    put(img, 19, 29, COLD)
    # right edge shimmer
    _dither_where(img, lambda x, y: x >= 20 and 14 <= y <= 28, STEEL3, phase=0)
    # mist droplets from the nozzle
    for p in [(24, 5), (25, 8), (23, 9)]:
        put(img, p[0], p[1], SNOW)
    put(img, 25, 4, GLASS_HI)
    outline(img, INK0)
    return img


def ico_scrap_appliance():
    img = canvas(32, 32)
    # dented old toaster / small appliance
    poly(img, [(5, 12), (22, 10), (25, 14), (25, 27), (7, 28), (4, 24)], STEEL2)
    line(img, [(5, 12), (22, 10), (25, 14)], STEEL3)
    line(img, [(4, 24), (5, 12)], STEEL3)
    line(img, [(7, 28), (25, 27)], STEEL0)
    # side highlight & dent
    poly(img, [(7, 13), (10, 13), (9, 26), (6, 24)], STEEL3)
    _dither_where(img, lambda x, y: x >= 16 and y >= 16, STEEL1, phase=0)
    # dent shadow (right side caved in)
    poly(img, [(21, 16), (24, 18), (24, 22), (21, 21)], STEEL1)
    line(img, [(21, 16), (24, 18), (24, 22), (21, 21)], STEEL3)
    _dither_where(img, lambda x, y: 21 <= x <= 24 and 17 <= y <= 22, STEEL0, phase=0)
    # slot / grille
    rect(img, 10, 16, 19, 22, STEEL0)
    for y in (17, 19, 21):
        hline(img, 10, 19, y, STEEL2)
        for x in (11, 15, 18):
            put(img, x, y, STEEL_DEEP)
    # lever knob (amber, drooping)
    rect(img, 17, 24, 19, 25, AMBER)
    put(img, 17, 24, FIRE)
    put(img, 19, 25, AMBER_DK)
    vline(img, 18, 22, 24, STEEL1)
    # dial
    circle(img, 11, 24, 2, PAPER1)
    put(img, 11, 24, RED)
    put(img, 10, 23, PAPER_HI)
    # top slot & crumbs
    hline(img, 9, 21, 12, STEEL0)
    hline(img, 10, 20, 11, STEEL1)
    # power cord curling out
    line(img, [(25, 24), (28, 23), (29, 25), (28, 28), (25, 29)], INK_SOFT)
    line(img, [(25, 25), (27, 24), (28, 26), (27, 28)], LEATHER_DK)
    put(img, 24, 29, STEEL1)
    put(img, 25, 30, STEEL1)
    # rust & dust
    for p in [(6, 26), (7, 27), (12, 28), (19, 27), (4, 22)]:
        put(img, p[0], p[1], RUST)
    put(img, 7, 27, RUST_LT)
    put(img, 20, 28, RUST_DK)
    # snow dusting
    put(img, 6, 11, SNOW)
    put(img, 16, 10, GLASS_HI)
    outline(img, INK0)
    return img


def ico_mat_plastic_sheet():
    img = canvas(32, 32)
    # folded blue rain tarp
    poly(img, [(4, 10), (26, 7), (28, 18), (7, 21)], COLD_HI)
    poly(img, [(7, 21), (28, 18), (27, 27), (6, 28)], COLD_LT)
    # creases / shaded facets
    poly(img, [(4, 10), (14, 9), (16, 20), (7, 21)], STEEL3)
    line(img, [(4, 10), (26, 7)], GLASS_HI)
    line(img, [(4, 10), (7, 21)], SNOW)
    line(img, [(7, 21), (28, 18)], STEEL2)
    line(img, [(6, 28), (27, 27)], STEEL2)
    line(img, [(26, 7), (28, 18)], COLD_LT)
    line(img, [(28, 18), (27, 27)], COLD)
    # diagonal fold ridges
    for pts in [[(10, 11), (13, 20)], [(17, 9), (20, 19)], [(22, 8), (23, 18)], [(12, 22), (16, 27)],
                [(20, 21), (22, 26)]]:
        line(img, pts, COLD)
    for pts in [[(11, 10), (14, 19)], [(18, 8), (21, 18)], [(23, 7), (24, 17)]]:
        line(img, pts, GLASS_HI)
    # dither shading lower right
    _dither_where(img, lambda x, y: y >= 23 and x >= 15, STEEL3, phase=0)
    _dither_where(img, lambda x, y: y >= 25 and x >= 20, COLD, phase=1)
    # grommets
    for cx, cy in [(9, 12), (24, 9), (10, 25), (25, 22)]:
        circle(img, cx, cy, 1.6, STEEL2)
        put(img, cx, cy, STEEL_DEEP)
        put(img, cx - 1, cy - 1, STEEL_HI)
    # snow dusting on the top fold
    for p in [(8, 9), (9, 9), (20, 7), (21, 8), (13, 10)]:
        put(img, p[0], p[1], SNOW)
    put(img, 15, 9, GLASS_HI)
    # taped tear
    for p in [(26, 14), (27, 15), (26, 16)]:
        put(img, p[0], p[1], PAPER1)
    put(img, 27, 14, PAPER0)
    outline(img, INK0)
    return img


def ico_mat_foam_pad():
    img = canvas(32, 32)
    # foam sheet, torn and dented (yellowed foam)
    poly(img, [(4, 12), (25, 8), (29, 12), (28, 24), (8, 28), (3, 24)], PAPER1)
    # top face
    poly(img, [(4, 12), (25, 8), (29, 12), (8, 17)], CREAM_DK)
    line(img, [(4, 12), (25, 8), (29, 12)], PAPER_HI)
    line(img, [(8, 17), (29, 12)], PAPER2)
    # front face shading
    line(img, [(8, 17), (8, 28)], PAPER2)
    line(img, [(3, 24), (8, 28)], PAPER2)
    line(img, [(8, 28), (28, 24)], PAPER2)
    _dither_where(img, lambda x, y: x >= 18 and y >= 14, PAPER2, phase=0)
    # foam pore texture dots
    for p in [(10, 13), (13, 12), (16, 11), (19, 10), (22, 11), (24, 13), (12, 15), (17, 14), (21, 15), (26, 14),
              (10, 20), (14, 19), (18, 19), (22, 21), (26, 19), (11, 24), (15, 24), (19, 25), (23, 24), (13, 26),
              (17, 26), (21, 26)]:
        put(img, p[0], p[1], PAPER_LO)
    for p in [(9, 14), (15, 13), (20, 12), (12, 22), (16, 21), (20, 22), (24, 23), (14, 25)]:
        put(img, p[0], p[1], PAPER_HI)
    # torn bite out of the right edge
    for p in [(28, 18), (29, 18), (27, 19), (28, 19), (26, 20), (27, 20), (29, 17)]:
        put(img, p[0], p[1], T)
    for p in [(26, 18), (27, 21), (28, 22)]:
        put(img, p[0], p[1], PAPER_HI)
    # torn crack on the top
    line(img, [(13, 12), (15, 15), (14, 17)], PAPER_LO)
    # snow dust
    for p in [(7, 11), (8, 11), (17, 8), (18, 9)]:
        put(img, p[0], p[1], SNOW)
    # a little oil stain
    for p in [(20, 24), (21, 25), (22, 24)]:
        put(img, p[0], p[1], RUST_DK)
    outline(img, INK0)
    return img


def ico_mat_nails():
    img = canvas(32, 32)
    nails = [
        ((4, 25), (21, 8), RUST, STEEL3),
        ((6, 8), (25, 24), RUST_DK, STEEL2),
        ((10, 27), (27, 14), STEEL2, STEEL_HI),
        ((3, 17), (18, 22), RUST, RUST_LT),
    ]
    # draw shafts, heads, then highlights
    for (x0, y0), (x1, y1), base, hi in nails:
        line(img, [(x0, y0), (x1, y1)], RUST_DK, width=4)
        line(img, [(x0, y0), (x1, y1)], base, width=2)
        line(img, [(x0 + 1, y0 - 1), (x1, y1 - 1)], hi, width=1)
        # flat head at (x0,y0), perpendicular
        dx, dy = x1 - x0, y1 - y0
        ln = math.hypot(dx, dy)
        px, py = -dy / ln * 2.6, dx / ln * 2.6
        line(img, [(x0 - px, y0 - py), (x0 + px, y0 + py)], base, width=3)
        put(img, int(round(x0 - px)), int(round(y0 - py)), STEEL_HI)
        put(img, int(round(x0 + px)), int(round(y0 + py)), STEEL0)
        # sharp point glint
        put(img, x1, y1, GLASS_HI)
    # rust flakes and chips
    for p in [(8, 22), (14, 17), (12, 10), (20, 20), (22, 18), (7, 11), (24, 22), (5, 14), (16, 24)]:
        put(img, p[0], p[1], RUST_LT if p[1] % 2 else RUST_DK)
    # nail heads seen from the side (little T shapes)
    for cx, cy in [(17, 6), (19, 27), (28, 11)]:
        rect(img, cx, cy, cx + 2, cy + 1, STEEL2)
        put(img, cx, cy, STEEL_HI)
        put(img, cx + 2, cy + 1, STEEL0)
    # snow dusting
    put(img, 9, 14, SNOW)
    put(img, 19, 12, GLASS_HI)
    outline(img, INK0)
    return img


def ico_mat_sewing_kit():
    img = canvas(32, 32)
    # thread spool
    rect(img, 6, 12, 19, 24, RED)
    # spool ends (wood)
    rect(img, 5, 10, 20, 12, WOOD_LT)
    hline(img, 5, 20, 10, WOOD_HI)
    hline(img, 5, 20, 12, WOOD_DK)
    rect(img, 5, 24, 20, 26, WOOD_LT)
    hline(img, 5, 20, 24, WOOD_HI)
    hline(img, 5, 20, 26, WOOD_DK)
    # thread wraps
    for y in range(13, 24, 2):
        hline(img, 6, 19, y, RED_LT if y % 4 == 1 else RED_DK)
    vline(img, 6, 13, 23, RED_LT)
    _dither_where(img, lambda x, y: x >= 14 and 13 <= y <= 24, RED_DK, phase=0)
    # loose thread
    line(img, [(19, 20), (24, 19), (27, 22), (24, 25), (25, 28), (28, 28)], RED, width=2)
    line(img, [(19, 19), (24, 18), (27, 21)], RED_LT)
    put(img, 28, 28, RED_DK)
    # needle
    line(img, [(21, 9), (29, 3)], STEEL3, width=1)
    line(img, [(22, 9), (29, 4)], STEEL2, width=1)
    put(img, 29, 3, GLASS_HI)
    put(img, 21, 9, STEEL0)
    # needle eye
    put(img, 28, 4, STEEL_DEEP)
    put(img, 27, 5, STEEL_HI)
    # a little button
    circle(img, 11, 8, 3, PAPER1)
    circle(img, 11, 8, 2, PAPER0)
    put(img, 10, 7, INK0)
    put(img, 12, 7, INK0)
    put(img, 10, 9, INK0)
    put(img, 12, 9, INK0)
    put(img, 9, 6, PAPER_HI)
    # shadow under spool
    hline(img, 7, 19, 27, STEEL0)
    put(img, 6, 27, STEEL0)
    outline(img, INK0)
    return img


def ico_mat_cotton():
    img = canvas(32, 32)
    # three cotton bolls
    for cx, cy, rx, ry in [(10, 14, 5.5, 5), (20, 11, 5, 4.6), (18, 21, 6, 5.2), (9, 23, 4.5, 4)]:
        ellipse(img, cx, cy, rx, ry, PAPER_HI)
    # one in front for overlap
    ellipse(img, 14, 18, 4.5, 4, SNOW)
    # soft shading at the lower right of the cluster
    _dither_where(img, lambda x, y: x + y >= 32 and y >= 16, PAPER1, phase=0)
    _dither_where(img, lambda x, y: x + y >= 36 and y >= 20, PAPER2, phase=1)
    # fluffy highlight arcs
    for p in [(7, 11), (8, 10), (9, 9), (10, 8), (17, 8), (18, 7), (19, 7), (15, 15), (14, 15), (6, 21), (7, 20),
              (15, 23), (16, 22), (17, 22)]:
        put(img, p[0], p[1], GLASS_HI)
    # wisps / fibres
    for p in [(5, 12), (4, 13), (24, 7), (25, 8), (23, 23), (24, 24), (13, 27), (14, 28), (25, 17), (26, 17)]:
        put(img, p[0], p[1], PAPER_HI)
    for p in [(6, 27), (12, 29), (22, 27), (27, 20)]:
        put(img, p[0], p[1], PAPER1)
    # dry brown husks / sepals peeking out
    for p in [(14, 26), (15, 26), (20, 26), (21, 25), (5, 18), (6, 18), (6, 17)]:
        put(img, p[0], p[1], CARD)
    put(img, 14, 27, CARD_DK)
    put(img, 20, 27, CARD_DK)
    put(img, 5, 19, CARD_LT)
    # deep crevice shadows
    for p in [(13, 14), (14, 13), (12, 16), (23, 15), (24, 15), (11, 19), (12, 20)]:
        put(img, p[0], p[1], PAPER1)
    for p in [(14, 14), (22, 17), (10, 20)]:
        put(img, p[0], p[1], PAPER2)
    outline(img, INK0)
    return img


def ico_mat_oil_barrel():
    img = canvas(32, 32)
    # top rim ellipse
    ellipse(img, 16, 8, 8, 3, STEEL2)
    ellipse(img, 16, 8, 6.4, 2.1, STEEL1)
    # body
    rect(img, 8, 8, 24, 27, STEEL1)
    ellipse(img, 16, 27, 8, 2.8, STEEL1)
    # barrel shading
    vline(img, 9, 9, 26, STEEL2)
    vline(img, 10, 9, 26, STEEL3)
    vline(img, 11, 9, 25, STEEL2)
    _dither_where(img, lambda x, y: x >= 19 and y >= 10, STEEL0, phase=0)
    _dither_where(img, lambda x, y: x >= 22, STEEL_DEEP, phase=1)
    # ribs
    for y in (13, 20):
        hline(img, 8, 24, y, STEEL2)
        hline(img, 8, 24, y + 1, STEEL0)
        put(img, 9, y, STEEL3)
    # bottom rim
    hline(img, 9, 23, 28, STEEL0)
    # top lid details: bung + ring of grime
    ellipse(img, 19, 8, 1.8, 1.2, STEEL_DEEP)
    put(img, 18, 7, STEEL3)
    hline(img, 9, 14, 7, STEEL3)
    put(img, 10, 6, STEEL_HI)
    # rust patches bleeding down
    for p in [(13, 10), (14, 11), (14, 12), (15, 17), (16, 18), (22, 15), (21, 16), (21, 17), (12, 23), (13, 24),
              (18, 22), (19, 23), (17, 10), (20, 25)]:
        put(img, p[0], p[1], RUST)
    for p in [(13, 10), (15, 17), (22, 15), (12, 23), (18, 22)]:
        put(img, p[0], p[1], RUST_LT)
    for p in [(14, 12), (16, 18), (21, 17), (13, 24), (20, 25)]:
        put(img, p[0], p[1], RUST_DK)
    # label remnant
    rect(img, 12, 14, 19, 19, PAPER1)
    hline(img, 12, 19, 14, PAPER0)
    hline(img, 14, 18, 16, PAPER_LO)
    hline(img, 14, 17, 18, PAPER_LO)
    put(img, 19, 19, T)
    put(img, 18, 19, T)
    # drip of oil
    line(img, [(20, 28), (21, 29)], STEEL_DEEP)
    # snow cap on the lid edge
    for p in [(8, 6), (9, 5), (10, 5), (11, 6)]:
        put(img, p[0], p[1], SNOW)
    put(img, 9, 5, GLASS_HI)
    outline(img, INK0)
    return img


def ico_mat_chimney_pipe():
    img = canvas(32, 32)
    # L-shaped galvanized pipe: vertical section and elbow to the right
    # horizontal part
    poly(img, [(10, 18), (27, 16), (29, 19), (29, 25), (10, 27)], STEEL2)
    # vertical part
    poly(img, [(5, 6), (12, 5), (16, 19), (16, 27), (9, 29), (9, 17)], STEEL2)
    # Wait: build as an elbow: top-down vertical pipe that bends right at the bottom
    img = canvas(32, 32)
    # vertical arm
    rect(img, 6, 4, 17, 20, STEEL2)
    # horizontal arm (to the right)
    rect(img, 8, 16, 28, 26, STEEL2)
    # remove the outer lower-left corner to shape the elbow
    for y in range(20, 27):
        for x in range(4, 9):
            put(img, x, y, T)
    # Bevel lights along top-left
    hline(img, 6, 17, 4, STEEL3)
    vline(img, 6, 5, 19, STEEL3)
    hline(img, 8, 28, 16, STEEL3)
    vline(img, 17, 17, 26, STEEL1)
    # inner corner shadow
    line(img, [(17, 16), (8, 16), (8, 26)], STEEL1)
    # underside shading
    hline(img, 8, 28, 26, STEEL1)
    _dither_where(img, lambda x, y: x >= 20 and y >= 18, STEEL1, phase=0)
    _dither_where(img, lambda x, y: x >= 24 and y >= 21, STEEL0, phase=1)
    _dither_where(img, lambda x, y: x >= 12 and y >= 24, STEEL0, phase=0)
    # seams / collars
    for y in (7, 13):
        hline(img, 6, 17, y, STEEL1)
        hline(img, 6, 17, y + 1, STEEL3)
    for x in (12, 22):
        vline(img, x, 16, 26, STEEL1)
        vline(img, x + 1, 16, 26, STEEL3)
    # rivets
    for cx, cy in [(8, 10), (15, 10), (14, 19), (24, 19), (14, 24), (24, 24)]:
        put(img, cx, cy, STEEL_HI)
        put(img, cx + 1, cy + 1, STEEL0)
    # open ends (dark)
    rect(img, 7, 4, 16, 5, STEEL_DEEP)
    hline(img, 7, 16, 6, STEEL1)
    rect(img, 27, 17, 29, 25, STEEL_DEEP)
    vline(img, 26, 17, 25, STEEL1)
    # rust at the joints
    for p in [(10, 16), (11, 17), (20, 23), (21, 24), (15, 12), (16, 13), (25, 26)]:
        put(img, p[0], p[1], RUST)
    put(img, 11, 17, RUST_LT)
    put(img, 21, 24, RUST_LT)
    put(img, 16, 13, RUST_DK)
    # snow dust
    put(img, 7, 3, SNOW)
    put(img, 10, 3, SNOW)
    put(img, 13, 3, GLASS_HI)
    outline(img, INK0)
    return img


def ico_mat_iron_pot():
    img = canvas(32, 32)
    # dented old iron basin (empty)
    rect(img, 3, 18, 4, 21, STEEL2)
    put(img, 3, 18, STEEL3)
    put(img, 3, 19, STEEL3)
    rect(img, 27, 18, 28, 21, STEEL1)
    put(img, 28, 18, STEEL2)
    m = Image.new("L", img.size, 0)
    ImageDraw.Draw(m).pieslice((5, 8, 27, 28), start=0, end=180, fill=255)
    img.paste(solid(img.size, STEEL1), mask=m)
    _dither_where(img, lambda x, y: x >= 17 and y >= 20, STEEL0, phase=0)
    _dither_where(img, lambda x, y: x <= 9 and y >= 20, STEEL2, phase=0)
    for p in [(7, 19), (7, 20), (8, 21), (8, 22), (9, 23), (10, 24)]:
        put(img, p[0], p[1], STEEL3)
    rect(img, 12, 28, 20, 29, STEEL1)
    hline(img, 13, 16, 28, STEEL2)
    # rim
    ellipse(img, 16, 18, 11, 4, STEEL2)
    ellipse(img, 16, 18, 10, 3.4, STEEL0)
    ellipse(img, 16, 18, 8.8, 2.5, STEEL0)
    # rim highlight
    for p in [(7, 17), (8, 16), (9, 16), (10, 15), (11, 15)]:
        put(img, p[0], p[1], STEEL3)
    put(img, 8, 16, STEEL_HI)
    put(img, 9, 16, STEEL_HI)
    # dent
    line(img, [(20, 21), (23, 23), (22, 26)], STEEL0)
    line(img, [(21, 21), (24, 23), (23, 27)], STEEL2)
    put(img, 23, 24, STEEL3)
    put(img, 22, 25, STEEL_DEEP)
    # chip / hole in the rim
    for p in [(26, 18), (27, 19), (25, 17)]:
        put(img, p[0], p[1], T)
    put(img, 25, 18, STEEL3)
    put(img, 26, 19, INK0)
    # rust
    for p in [(12, 22), (13, 23), (18, 25), (10, 20), (15, 26), (21, 24)]:
        put(img, p[0], p[1], RUST)
    put(img, 12, 22, RUST_LT)
    put(img, 18, 25, RUST_LT)
    put(img, 13, 23, RUST_DK)
    # rivets
    for p in [(14, 19), (18, 20)]:
        put(img, p[0], p[1], STEEL3)
        put(img, p[0] + 1, p[1] + 1, STEEL0)
    # snow dusting on the rim
    put(img, 7, 16, SNOW)
    outline(img, INK0)
    return img


def ico_mat_whetstone():
    img = canvas(32, 32)
    # whetstone block lying at an angle
    poly(img, [(4, 13), (23, 7), (29, 12), (10, 21)], STEEL3)
    poly(img, [(10, 21), (29, 12), (28, 21), (11, 28)], STEEL2)
    poly(img, [(4, 13), (10, 21), (11, 28), (6, 20)], STEEL1)
    # top face lit
    line(img, [(4, 13), (23, 7), (29, 12)], STEEL_HI)
    line(img, [(4, 13), (10, 21)], STEEL_HI)
    _dither_where(img, lambda x, y: 6 <= x <= 28 and 8 <= y <= 20 and (x + y) % 2 == 0, STEEL2, phase=0)
    # grooves from sharpening
    for pts in [[(9, 14), (24, 9)], [(11, 16), (26, 11)], [(13, 18), (27, 13)], [(16, 19), (26, 15)]]:
        line(img, pts, STEEL1)
    for pts in [[(10, 14), (25, 9)], [(14, 18), (27, 13)]]:
        line(img, pts, STEEL_HI)
        put(img, pts[0][0], pts[0][1], GLASS_HI)
    # water/oil dark patch on the top
    for p in [(20, 11), (21, 11), (20, 12), (22, 10)]:
        put(img, p[0], p[1], STEEL1)
    # side shading
    _dither_where(img, lambda x, y: y >= 22 and x >= 16, STEEL1, phase=0)
    _dither_where(img, lambda x, y: y >= 24 and x >= 22, STEEL0, phase=1)
    # a spark / grit
    for p in [(25, 6), (24, 5), (26, 5)]:
        put(img, p[0], p[1], FIRE)
    put(img, 26, 4, AMBER_HI)
    put(img, 25, 5, AMBER)
    put(img, 24, 4, AMBER_HI)
    # chipped corner
    for p in [(23, 7), (24, 8)]:
        put(img, p[0], p[1], T)
    put(img, 22, 7, STEEL_HI)
    put(img, 23, 8, STEEL0)
    # grit specks
    for p in [(13, 12), (17, 10), (19, 14), (15, 15), (21, 16), (17, 22), (13, 24), (22, 20)]:
        put(img, p[0], p[1], STEEL0 if p[1] > 16 else STEEL2)
    for p in [(14, 9), (18, 13), (8, 15)]:
        put(img, p[0], p[1], STEEL_HI)
    outline(img, INK0)
    return img


def ico_mat_lock():
    img = canvas(32, 32)
    # shackle
    circle(img, 16, 11, 6.2, STEEL2)
    circle(img, 16, 11, 3.6, T)
    rect(img, 9, 11, 23, 15, T)
    for p in [(11, 8), (12, 6), (14, 5), (16, 5), (18, 5), (20, 6), (21, 8)]:
        put(img, p[0], p[1], STEEL3)
    put(img, 12, 6, STEEL_HI)
    put(img, 13, 5, STEEL_HI)
    # cut off the lower part of the shackle inside the body region
    # body (brass padlock)
    rect(img, 7, 14, 24, 28, BRASS)
    for p in [(7, 14), (24, 14), (7, 28), (24, 28)]:
        put(img, p[0], p[1], T)
    hline(img, 8, 23, 14, AMBER_HI)
    hline(img, 7, 24, 15, AMBER)
    _dither_where(img, lambda x, y: x >= 18 and y >= 20, BRASS_DK, phase=0)
    _dither_where(img, lambda x, y: y >= 26 and x >= 12, BRASS_DK, phase=1)
    vline(img, 8, 16, 27, AMBER_HI)
    vline(img, 23, 17, 27, BRASS_DK)
    hline(img, 8, 23, 27, BRASS_DK)
    # shackle holes
    rect(img, 11, 12, 13, 15, STEEL1)
    rect(img, 18, 12, 20, 15, STEEL1)
    put(img, 11, 12, STEEL3)
    put(img, 18, 12, STEEL3)
    # keyhole plate
    circle(img, 16, 20, 3, BRASS_DK)
    circle(img, 16, 19, 1.6, INK0)
    poly(img, [(15, 20), (14, 24), (18, 24), (17, 20)], INK0)
    put(img, 15, 19, STEEL1)
    # rivets
    for cx, cy in [(10, 17), (21, 17), (10, 25), (21, 25)]:
        put(img, cx, cy, AMBER_HI)
        put(img, cx + 1, cy, AMBER)
        put(img, cx + 1, cy + 1, BRASS_DK)
    # scratches & rust
    for p in [(11, 22), (12, 23), (21, 21), (22, 22), (9, 20), (20, 26)]:
        put(img, p[0], p[1], BRASS_DK)
    for p in [(22, 24), (23, 25), (12, 26), (7, 26)]:
        put(img, p[0], p[1], RUST_DK)
    put(img, 22, 23, RUST)
    put(img, 8, 22, AMBER_HI)
    # snow dust
    put(img, 16, 3, SNOW)
    put(img, 10, 13, GLASS_HI)
    outline(img, INK0)
    return img


def ico_mat_string():
    img = canvas(32, 32)
    # coil of nylon rope
    _coil_stack(img, 15.5, 17, 11.5, 7.6, PAPER1, PAPER0, PAPER_HI, PAPER_LO, rings=4, thick=3, up=1.9)
    # twisted strands: short diagonal ticks on the visible rope arcs
    for x, y in [(10, 12), (14, 11), (19, 11), (23, 14), (11, 15), (17, 14), (22, 16), (9, 19), (13, 21), (18, 22),
                 (22, 21), (15, 25), (20, 25)]:
        if img.getpixel((x, y))[3]:
            put(img, x, y, PAPER_LO)
            put(img, x + 1, y - 1, PAPER_LO)
    # loose rope end curling up from the right
    line(img, [(25, 21), (29, 18), (29, 13)], PAPER1, width=3)
    line(img, [(25, 20), (28, 17), (28, 14)], PAPER0, width=1)
    put(img, 29, 12, PAPER_HI)
    put(img, 28, 13, PAPER0)
    put(img, 29, 22, PAPER2)
    put(img, 28, 19, PAPER_LO)
    put(img, 29, 16, PAPER_LO)
    # highlights
    for p in [(9, 14), (11, 11), (16, 10), (21, 12)]:
        put(img, p[0], p[1], GLASS_HI)
    put(img, 13, 18, PAPER_HI)
    # shadows
    for p in [(20, 23), (22, 20), (12, 22), (17, 26)]:
        put(img, p[0], p[1], PAPER2)
    outline(img, INK0)
    return img


def ico_tool_oil_lamp():
    img = canvas(32, 32)
    # homemade tin-can oil lamp with a rag wick and flame
    # handle (wire arc)
    line(img, [(9, 15), (9, 8), (13, 5), (19, 5), (23, 8), (23, 15)], STEEL2, width=2)
    line(img, [(10, 8), (13, 6), (19, 6)], STEEL3, width=1)
    # flame first (behind the wick slightly)
    poly(img, [(16, 2), (19, 6), (19, 10), (17, 12), (15, 12), (13, 10), (13, 6)], AMBER)
    poly(img, [(16, 5), (18, 8), (18, 11), (16, 12), (14, 11), (14, 8)], AMBER_HI)
    poly(img, [(16, 8), (17, 10), (17, 12), (16, 12), (15, 10)], FIRE)
    put(img, 16, 6, GLASS_HI)
    # can body (crushed tin)
    rect(img, 8, 14, 23, 28, STEEL2)
    hline(img, 8, 23, 14, STEEL3)
    hline(img, 8, 23, 15, STEEL1)
    _dither_where(img, lambda x, y: x >= 18 and y >= 18, STEEL1, phase=0)
    _dither_where(img, lambda x, y: x >= 21, STEEL0, phase=1)
    vline(img, 8, 15, 28, STEEL3)
    vline(img, 9, 16, 27, STEEL_HI)
    # label band (torn)
    rect(img, 10, 19, 21, 24, PAPER1)
    hline(img, 10, 21, 19, PAPER0)
    hline(img, 10, 21, 24, PAPER2)
    for p in [(20, 21), (21, 22), (20, 23), (21, 20)]:
        put(img, p[0], p[1], STEEL2)
    hline(img, 12, 17, 21, INK_SOFT)
    hline(img, 12, 16, 23, PAPER_LO)
    put(img, 12, 22, RED)
    put(img, 13, 22, RED_DK)
    # dent
    line(img, [(18, 16), (20, 19), (19, 22)], STEEL0)
    put(img, 18, 16, STEEL_DEEP)
    # top rim + wick
    ellipse(img, 15.5, 14, 8, 2.6, STEEL3)
    ellipse(img, 15.5, 14, 6.6, 1.8, STEEL0)
    rect(img, 15, 11, 17, 14, LEATHER_DK)
    put(img, 15, 11, LEATHER_LT)
    put(img, 17, 13, LEATHER)
    # oil glow at the wick base
    put(img, 14, 13, AMBER)
    put(img, 18, 13, AMBER_DK)
    # base
    hline(img, 9, 22, 28, STEEL0)
    hline(img, 9, 22, 29, STEEL1)
    put(img, 10, 29, STEEL2)
    # rust specks
    for p in [(11, 26), (18, 27), (21, 26), (9, 25)]:
        put(img, p[0], p[1], RUST_DK)
    put(img, 11, 27, RUST)
    # light spill specks
    put(img, 12, 8, AMBER_HI)
    put(img, 21, 9, AMBER)
    put(img, 11, 5, AMBER_HI)
    outline(img, INK0)
    return img


def ico_quest_memory_bear():
    img = canvas(32, 32)
    # small feeding-log notebook, worn brown cover
    rect(img, 6, 6, 25, 28, LEATHER)
    # pages edges
    rect(img, 23, 7, 27, 27, PAPER0)
    for y in range(9, 27, 2):
        put(img, 26, y, PAPER2)
    hline(img, 23, 27, 27, PAPER1)
    vline(img, 24, 7, 27, PAPER1)
    # spine
    rect(img, 6, 6, 9, 28, LEATHER_DK)
    for y in (9, 15, 21, 26):
        hline(img, 6, 9, y, LEATHER_LT)
    # cover shading
    hline(img, 10, 23, 6, LEATHER_HI)
    _dither_where(img, lambda x, y: x >= 18 and y >= 14, LEATHER_DK, phase=0)
    vline(img, 10, 7, 27, LEATHER_LT)
    # label patch with bear paw
    rect(img, 11, 10, 21, 20, PAPER0)
    hline(img, 11, 21, 10, PAPER_HI)
    hline(img, 11, 21, 20, PAPER1)
    vline(img, 21, 11, 20, PAPER1)
    # paw: pad + 4 toes
    ellipse(img, 16, 16.5, 2.6, 2.1, INK_SOFT)
    for cx, cy in [(13, 13), (15, 12), (17, 12), (19, 13)]:
        ellipse(img, cx, cy, 0.9, 0.9, INK_SOFT)
    put(img, 15, 16, PAPER2)
    # red thread / ribbon
    rect(img, 21, 28, 23, 30, RED)
    put(img, 23, 30, RED_DK)
    put(img, 21, 29, RED_LT)
    # scratches and frost
    for p in [(12, 23), (13, 23), (20, 24), (16, 25)]:
        put(img, p[0], p[1], LEATHER_DK)
    put(img, 10, 8, SNOW)
    put(img, 22, 8, GLASS_HI)
    # corner rivets
    put(img, 11, 27, AMBER_HI)
    put(img, 22, 27, AMBER_DK)
    outline(img, INK0)
    return img


def ico_quest_memory_mask():
    img = canvas(32, 32)
    # faded circus ticket stub, tilted
    poly(img, [(4, 9), (27, 6), (29, 20), (6, 24)], PAPER0)
    line(img, [(4, 9), (27, 6)], PAPER_HI)
    line(img, [(27, 6), (29, 20)], PAPER2)
    line(img, [(6, 24), (29, 20)], PAPER2)
    # perforated edge along the right
    for y in range(9, 21, 2):
        put(img, 26 - (y - 9) // 7, y + 1, PAPER2)
    # red circus band
    poly(img, [(5, 12), (25, 9), (25, 13), (6, 16)], RED)
    poly(img, [(5, 12), (25, 9), (25, 10), (5, 13)], RED_LT)
    line(img, [(6, 16), (25, 13)], RED_DK)
    # faded mask/star motif on the band
    for p in [(12, 11), (13, 11), (14, 11), (13, 12), (13, 13), (12, 12), (14, 12), (11, 13), (15, 13)]:
        put(img, p[0], p[1], FIRE)
    put(img, 13, 12, AMBER)
    # text lines
    hline(img, 8, 21, 18, PAPER_LO)
    hline(img, 8, 18, 20, PAPER_LO)
    hline(img, 8, 14, 22, PAPER_LO)
    # serial number marks
    for x in (18, 20, 22, 24):
        put(img, x, 19, INK_SOFT)
    put(img, 19, 17, INK_SOFT)
    put(img, 21, 17, INK_SOFT)
    # torn notch at top-left
    for p in [(4, 9), (5, 9), (4, 10)]:
        put(img, p[0], p[1], T)
    put(img, 6, 10, PAPER_HI)
    # crease + age spots
    line(img, [(15, 7), (16, 23)], PAPER1)
    for p in [(9, 14), (21, 18), (11, 21), (24, 15)]:
        put(img, p[0], p[1], PAPER1)
    # shadow
    _dither_where(img, lambda x, y: x >= 19 and y >= 17, PAPER1, phase=0)
    # snow specks
    put(img, 9, 8, SNOW)
    put(img, 22, 7, GLASS_HI)
    outline(img, INK0)
    return img


def ico_quest_memory_axe():
    img = canvas(32, 32)
    # numbered rescue-squad badge, slightly tilted
    poly(img, [(7, 5), (25, 7), (24, 27), (6, 25)], STEEL2)
    line(img, [(7, 5), (25, 7)], STEEL_HI)
    line(img, [(25, 7), (24, 27)], STEEL1)
    line(img, [(6, 25), (24, 27)], STEEL0)
    # inner border
    hline(img, 9, 22, 9, STEEL3)
    hline(img, 9, 22, 24, STEEL1)
    vline(img, 9, 9, 24, STEEL3)
    vline(img, 22, 9, 23, STEEL1)
    # red top band
    poly(img, [(8, 9), (23, 10), (23, 13), (8, 12)], RED)
    hline(img, 9, 22, 9, RED_LT)
    hline(img, 9, 22, 12, RED_DK)
    # big stencil number marks (0 7)
    for p in [(11, 15), (12, 15), (10, 16), (13, 16), (10, 17), (13, 17), (10, 18), (13, 18), (10, 19), (13, 19),
              (11, 20), (12, 20)]:
        put(img, p[0], p[1], PAPER_HI)
    for p in [(16, 15), (17, 15), (18, 15), (19, 15), (19, 16), (18, 17), (17, 18), (17, 19), (16, 20)]:
        put(img, p[0], p[1], PAPER_HI)
    put(img, 12, 17, STEEL2)
    put(img, 19, 18, STEEL1)
    # small amber rivets in the corners
    for cx, cy in [(10, 21), (21, 22), (20, 7)]:
        put(img, cx, cy, AMBER_HI)
        put(img, cx + 1, cy + 1, AMBER_DK)
    # chain hole at the top
    ellipse_ring(img, 16, 6, 2.2, 1.4, 1, STEEL1)
    put(img, 16, 6, STEEL_DEEP)
    # chain link
    circle(img, 16, 3, 2.2, STEEL3)
    put(img, 16, 3, T)
    put(img, 14, 2, STEEL_HI)
    put(img, 17, 5, STEEL0)
    # rust, scratches
    for p in [(14, 13), (18, 22), (11, 24), (21, 15), (8, 18), (22, 25)]:
        put(img, p[0], p[1], RUST)
    put(img, 8, 18, RUST_LT)
    put(img, 21, 15, RUST_DK)
    # snow
    put(img, 7, 6, SNOW)
    put(img, 23, 8, GLASS_HI)
    outline(img, INK0)
    return img


def ico_quest_memory_lawsuit():
    img = canvas(32, 32)
    # torn legal document
    poly(img, [(5, 6), (26, 5), (27, 25), (20, 28), (15, 25), (9, 28), (5, 25)], PAPER0)
    line(img, [(5, 6), (26, 5)], PAPER_HI)
    line(img, [(26, 5), (27, 25)], PAPER1)
    # torn bottom edge detail
    line(img, [(5, 25), (9, 28), (15, 25), (20, 28), (27, 25)], PAPER2)
    # header lines
    rect(img, 8, 8, 22, 9, INK_SOFT)
    hline(img, 9, 21, 11, PAPER_LO)
    # body lines
    for i, y in enumerate(range(13, 24, 2)):
        hline(img, 8, 22 - (i % 3), y, PAPER_LO)
    # red official seal (round, bottom right)
    circle(img, 20, 21, 4.6, RED)
    circle(img, 20, 21, 3.4, PAPER0)
    circle(img, 20, 21, 2.2, RED_DK)
    put(img, 20, 21, PAPER0)
    put(img, 18, 19, RED_LT)
    put(img, 23, 23, RED_DK)
    # signature scrawl
    line(img, [(9, 20), (11, 22), (12, 19), (14, 22)], INK_SOFT)
    # crease
    line(img, [(16, 6), (17, 25)], PAPER1)
    # ragged top-right corner torn
    for p in [(26, 5), (26, 6), (25, 5)]:
        put(img, p[0], p[1], T)
    put(img, 24, 6, PAPER_HI)
    put(img, 26, 7, PAPER2)
    # stains
    for p in [(7, 22), (8, 23), (22, 13), (23, 14), (12, 12)]:
        put(img, p[0], p[1], PAPER1)
    for p in [(10, 17), (21, 5), (6, 12)]:
        put(img, p[0], p[1], PAPER2)
    # snow dust
    put(img, 7, 6, SNOW)
    put(img, 19, 6, GLASS_HI)
    outline(img, INK0)
    return img


def ico_quest_memory_wolf_note():
    img = canvas(32, 32)
    # folded note paper
    poly(img, [(6, 7), (25, 6), (27, 26), (8, 28)], PAPER0)
    line(img, [(6, 7), (25, 6)], PAPER_HI)
    line(img, [(25, 6), (27, 26)], PAPER1)
    line(img, [(8, 28), (27, 26)], PAPER2)
    # fold crease
    line(img, [(16, 7), (17, 27)], PAPER1)
    line(img, [(17, 7), (18, 27)], PAPER_HI)
    # paw print (animal track) in ink
    ellipse(img, 16, 19, 3, 2.4, INK_SOFT)
    for cx, cy in [(11, 15), (14, 13), (18, 13), (21, 15)]:
        ellipse(img, cx, cy, 1.2, 1.2, INK_SOFT)
    put(img, 15, 18, PAPER2)
    put(img, 17, 20, PAPER2)
    # short handwritten lines
    hline(img, 9, 14, 12, PAPER_LO)
    hline(img, 9, 12, 14, PAPER_LO)
    hline(img, 20, 25, 23, PAPER_LO)
    hline(img, 21, 25, 25, PAPER_LO)
    # folded corner bottom-right
    for p in [(23, 26), (24, 26), (25, 25), (26, 25), (26, 26)]:
        put(img, p[0], p[1], PAPER_HI)
    line(img, [(23, 26), (26, 25)], PAPER2)
    # creases / age
    for p in [(8, 18), (9, 22), (10, 25), (22, 9), (23, 20), (12, 24)]:
        put(img, p[0], p[1], PAPER1)
    for p in [(21, 22), (20, 15), (11, 9)]:
        put(img, p[0], p[1], PAPER2)
    # tiny red thread at the top (keepsake)
    put(img, 13, 6, RED)
    put(img, 14, 6, RED)
    put(img, 14, 7, RED_DK)
    # snow dust
    put(img, 8, 8, SNOW)
    put(img, 24, 7, GLASS_HI)
    outline(img, INK0)
    return img


# ===========================================================================
# Registry
# ===========================================================================

REQUIRED_IDS = [
    "fuel_twig", "fuel_cardboard", "fuel_stump_log", "mat_newspaper", "food_steamed_bun", "food_water",
    "food_bakery_bread", "food_canned_spam", "food_warm_bread", "food_convenience_ramen", "food_hot_spam",
    "food_boiled_water", "food_raw_noodles", "food_cheap_liquor", "tool_fire_axe", "tool_lighter",
    "tool_flashlight", "tool_wire_hook", "tool_radio", "med_gauze", "med_vaseline", "mat_wire", "mat_cloth",
    "mat_wood_plank", "scrap_plastic_bottle", "scrap_tin_can", "scrap_iron", "scrap_copper_wire", "mat_old_quilt",
]

EXTRA_IDS = [
    "fuel_furniture_wood", "fuel_coal_cinder", "food_noodles_vinegar", "food_trash_leftovers", "food_vinegar",
    "food_hot_soup", "food_roasted_sweet_potato", "food_cigarette_butt", "med_antipyretic", "med_antidiarrheal",
    "med_alcohol", "scrap_appliance", "mat_plastic_sheet", "mat_foam_pad", "mat_nails", "mat_sewing_kit",
    "mat_cotton", "mat_oil_barrel", "mat_chimney_pipe", "mat_iron_pot", "mat_whetstone", "mat_lock",
    "mat_string", "tool_oil_lamp", "quest_memory_bear", "quest_memory_mask", "quest_memory_axe",
    "quest_memory_lawsuit", "quest_memory_wolf_note",
]


def load_config_ids():
    items_path = ROOT / "ConfigSource" / "items.json"
    if items_path.exists():
        data = json.loads(items_path.read_text(encoding="utf-8"))
        return [it["id"] for it in data]
    return REQUIRED_IDS + EXTRA_IDS


def build() -> dict[str, Image.Image]:
    assets: dict[str, Image.Image] = {}
    config_ids = load_config_ids()
    missing_fn = []
    for item_id in config_ids:
        fn = globals().get(f"ico_{item_id}")
        if fn is None:
            missing_fn.append(item_id)
            continue
        img = fn()
        name = f"ico_{item_id}"
        assets[name] = img
        required = item_id in REQUIRED_IDS
        register(name, f"{name}.png", "itemIcon", "itemIcon", img.size,
                 notes=f"32x32 item icon for ConfigSource id '{item_id}'"
                       + ("" if required else " (extra ConfigSource coverage)") +
                       ". Draw at 32x32 (or 48/64 integer scale for detail panes); transparent background.")
    if missing_fn:
        print("WARNING: missing item icon functions:", missing_fn)
    return assets


if __name__ == "__main__":
    a = build()
    print(f"gen_items: {len(a)} icons (missing: {len(load_config_ids()) - len(a)})")
