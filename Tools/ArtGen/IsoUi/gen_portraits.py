#!/usr/bin/env python3
"""gen_portraits.py — 96x96 chest-up pixel portraits.

portrait_hero.png    : the masked protagonist — worn green coat, cracked white clown mask, red fire axe
                       over the shoulder, snow and a cold breath cloud.
portrait_laozhou.png : Lao Zhou, the old scrap dealer — flat cap, knit scarf, shearling collar, weathered face.

Both are painted in layers (backdrop medallion -> props -> coat -> scarf/collar -> hood/head -> face/cap ->
weather details).  Each layer gets its own 1px ink outline before compositing, which keeps the pixel
read crisp against the backdrop, then the chest is cropped flush at the bottom of the 96x96 frame.
"""

from __future__ import annotations

import math

from PIL import Image, ImageDraw

from pixel_kit import (
    AMBER, AMBER_DK, AMBER_HI, BRASS, BRASS_DK, CARD, CARD_DK, CARD_LT, COLD, COLD_DK, COLD_HI, COLD_LT,
    CREAM, CREAM_DK, CREAM_LT, FIRE, GLASS_HI, GREEN, GREEN_DK, GREEN_HI, GREEN_LT, HAM, HAM_DK, HAM_LT, INK,
    INK0, INK_SOFT, LEATHER, LEATHER_DK, LEATHER_HI, LEATHER_LT, PAPER0, PAPER1, PAPER2, PAPER_HI, PAPER_LO,
    RED, RED_DK, RED_LT, RUST, RUST_DK, SKIN, SKIN_DK, SKIN_HI, SKIN_LT, SNOW, STEEL0, STEEL1, STEEL2, STEEL3,
    STEEL_DEEP, STEEL_HI, WOOD, WOOD_DK, WOOD_HI, WOOD_LT, canvas, circle, dither, ellipse, ellipse_ring, hline,
    line, outline, poly, put, rand01, rect, register, solid, vline,
)
from pixel_kit import dilate  # noqa: F401

T = (0, 0, 0, 0)
W = H = 96


# ---------------------------------------------------------------------------
# helpers
# ---------------------------------------------------------------------------


def _dither_color(img, base, fn, color, phase=0):
    """Replace ``base`` pixels with ``color`` on a checker where fn(x,y) is true."""
    for y in range(img.height):
        for x in range(img.width):
            if img.getpixel((x, y)) == base and fn(x, y) and (x + y + phase) % 2 == 0:
                img.putpixel((x, y), color)


def _dither_region(img, fn, color, phase=0):
    """Replace any opaque pixel with ``color`` on a checker where fn(x,y) is true."""
    for y in range(img.height):
        for x in range(img.width):
            if img.getpixel((x, y))[3] and fn(x, y) and (x + y + phase) % 2 == 0:
                img.putpixel((x, y), color)


def _snow(img, pts, shade=COLD_HI, hi=GLASS_HI):
    """Patch of snow: SNOW pixels with a few bright and cool accents (skips transparent pixels)."""
    for i, (x, y) in enumerate(pts):
        if not (0 <= x < img.width and 0 <= y < img.height):
            continue
        if img.getpixel((x, y))[3] == 0:
            continue
        img.putpixel((x, y), SNOW if i % 5 else hi)
    if pts:
        x, y = pts[len(pts) // 2]
        if 0 <= x < img.width and 0 <= y + 1 < img.height and img.getpixel((x, y + 1))[3]:
            img.putpixel((x, y + 1), shade)


def _puff(img, cx, cy, rx, ry, seed, dense=0.0):
    """Cold breath cloud: solid pale core with a 1px checker-dithered rim, no ink outline."""
    for y in range(int(cy - ry), int(cy + ry) + 1):
        for x in range(int(cx - rx), int(cx + rx) + 1):
            if not (0 <= x < img.width and 0 <= y < img.height):
                continue
            dx = (x - cx) / max(rx, 0.01)
            dy = (y - cy) / max(ry, 0.01)
            d = dx * dx + dy * dy
            if d > 1.0:
                continue
            r = rand01(x, y, seed)
            if d > 0.78 and (x + y + seed) % 2 == 1:
                continue
            if d > 0.9 and r > 0.3:
                continue
            if dy < -0.25:
                col = GLASS_HI if (x + y) % 2 == 0 else SNOW
            elif dy < 0.35:
                col = SNOW if (x + y + seed) % 2 == 0 else GLASS_HI
            else:
                col = COLD_HI if r < 0.85 else PAPER0
            if r < 0.08 and d < 0.8:
                col = PAPER0
            img.putpixel((x, y), col)


def _halo(seed=0, spot_light=True):
    """Cold medallion backdrop: dark steel disc with a dithered edge, inner lamp-glow and snow motes."""
    img = canvas(W, H)
    circle(img, 48, 48, 44, STEEL0)
    for y in range(H):
        for x in range(W):
            if img.getpixel((x, y))[3] == 0:
                continue
            d = math.hypot(x - 48, y - 48)
            r = rand01(x, y, seed + 11)
            if d > 38 and (x + y) % 2 == 0:
                img.putpixel((x, y), STEEL1)
            elif d > 42 and r < 0.55:
                img.putpixel((x, y), COLD_DK)
            elif d < 24 and (x + y) % 2 == 0 and r < 0.30:
                img.putpixel((x, y), STEEL1)
            elif r < 0.018:
                img.putpixel((x, y), STEEL1)
            elif r < 0.024 and d > 20:
                img.putpixel((x, y), COLD_DK)
    # soft lamplight behind the head
    if spot_light:
        for y in range(10, 62):
            for x in range(22, 76):
                d = math.hypot(x - 47, y - 34)
                if d < 26 and (x + y) % 2 == 0 and img.getpixel((x, y))[3]:
                    if d < 14 and rand01(x, y, seed + 31) < 0.55:
                        img.putpixel((x, y), STEEL1)
                    elif rand01(x, y, seed + 32) < 0.25:
                        img.putpixel((x, y), STEEL1)
    # snow motes
    for i in range(46):
        x = 8 + int(rand01(i, 3, seed + 21) * 80)
        y = 6 + int(rand01(i, 7, seed + 22) * 78)
        if img.getpixel((x, y))[3] and math.hypot(x - 48, y - 48) < 42:
            c = [SNOW, COLD_HI, STEEL3, STEEL2][i % 4]
            put(img, x, y, c)
            if i % 6 == 0 and x + 1 < W:
                put(img, x + 1, y, c)
            if i % 9 == 0 and x + 1 < W and y + 1 < H and img.getpixel((x + 1, y + 1))[3]:
                put(img, x + 1, y + 1, STEEL2)
    outline(img, INK0)
    return img


def _find_top(layer, x, y0=0, y1=64):
    for y in range(y0, y1):
        if layer.getpixel((x, y))[3]:
            return y
    return None


# ===========================================================================
# HERO
# ===========================================================================


def portrait_hero():
    img = _halo(seed=5)

    # ---------------- red fire axe (behind the shoulder) ----------------
    axe = canvas(W, H)
    # diagonal handle rising from the shoulder to the top-right
    line(axe, [(62, 97), (73, 6)], WOOD_DK, width=8)
    line(axe, [(62, 96), (73, 7)], WOOD, width=6)
    line(axe, [(60, 94), (71, 7)], WOOD_LT, width=2)
    line(axe, [(59, 92), (69, 14)], WOOD_HI, width=1)
    # leather grip wrap (the part visible above the shoulder)
    for k, y in enumerate(range(56, 78, 5)):
        x = 62 + (96 - y) * 11 / 90
        line(axe, [(x - 4, y + 0.9), (x + 4, y + 0.2)], LEATHER_DK, width=2)
        line(axe, [(x - 4, y - 0.3), (x + 4, y - 1.0)], LEATHER_LT, width=1)
        put(axe, int(round(x - 4)), y, LEATHER_HI)
    # amber tape band above the grip
    for y in (50, 51, 52):
        x = 62 + (96 - y) * 11 / 90
        line(axe, [(x - 4, y + 0.6), (x + 4, y + 0.1)], AMBER_DK, width=1)
        put(axe, int(round(x - 4)), y, AMBER)
    # red axe head
    poly(axe, [(64, 21), (84, 14), (86, 19), (86, 42), (82, 46), (64, 44), (61, 37), (62, 28)], RED)
    _dither_color(axe, RED, lambda x, y: x >= 74 or y >= 38, RED_DK, phase=0)
    _dither_color(axe, RED, lambda x, y: y >= 42, RED_DK, phase=1)
    # lit top-left of the head
    line(axe, [(64, 21), (84, 14)], RED_LT, width=2)
    line(axe, [(62, 28), (64, 22)], RED_LT, width=1)
    for p in [(63, 22), (64, 21), (65, 20), (66, 20), (67, 19), (68, 19), (69, 18), (70, 18)]:
        put(axe, p[0], p[1], HAM_LT if p[0] < 67 else RED_LT)
    put(axe, 66, 19, FIRE)
    # paint nicks
    for p in [(70, 31), (71, 32), (78, 26), (79, 27), (67, 38), (75, 37)]:
        put(axe, p[0], p[1], STEEL2)
    put(axe, 70, 30, RED_LT)
    put(axe, 78, 25, RED_LT)
    # dark seam between red head and blade
    line(axe, [(85, 13), (86, 19), (86, 42), (84, 46)], INK0, width=2)
    # steel cutting edge
    poly(axe, [(86, 11), (91, 15), (94, 24), (94, 35), (91, 42), (86, 46), (87, 38), (89, 34), (89, 28),
               (88, 23), (86, 19)], STEEL3)
    poly(axe, [(88, 14), (92, 18), (94, 25), (94, 34), (91, 40), (89, 42), (90, 35), (91, 29), (90, 23)], STEEL2)
    _dither_color(axe, STEEL2, lambda x, y: y >= 38, STEEL1, phase=0)
    line(axe, [(86, 11), (91, 15), (94, 24), (94, 35), (91, 42), (86, 46)], SNOW)
    for p in [(92, 19), (93, 23), (93, 30), (92, 37), (90, 41)]:
        put(axe, p[0], p[1], GLASS_HI)
    put(axe, 89, 16, SNOW)
    # pick on the back of the head
    poly(axe, [(62, 28), (54, 19), (52, 22), (58, 31), (61, 35)], STEEL2)
    line(axe, [(54, 19), (52, 22)], STEEL_HI)
    put(axe, 55, 22, STEEL3)
    put(axe, 57, 24, STEEL3)
    put(axe, 53, 21, STEEL_HI)
    # snow on top of the axe head and the blade shoulder
    for p in [(67, 16), (68, 15), (69, 15), (70, 16), (72, 15), (73, 14), (74, 14), (75, 15), (66, 18),
              (71, 16), (76, 15), (86, 10), (87, 10), (88, 11)]:
        put(axe, p[0], p[1], SNOW)
    put(axe, 68, 15, GLASS_HI)
    put(axe, 73, 14, GLASS_HI)
    put(axe, 71, 16, COLD_HI)
    put(axe, 88, 11, COLD_HI)
    outline(axe, INK0)
    img.alpha_composite(axe)

    # ---------------- green coat ----------------
    coat = canvas(W, H)
    poly(coat, [(34, 62), (24, 66), (15, 74), (9, 84), (6, 97), (90, 97), (88, 84), (84, 74), (76, 66),
                (65, 61), (62, 60), (36, 60)], GREEN)
    # fold shadows: right side, bottom, left underside
    _dither_color(coat, GREEN, lambda x, y: x >= 58, GREEN_DK, phase=0)
    _dither_color(coat, GREEN, lambda x, y: x >= 70, GREEN_DK, phase=1)
    _dither_color(coat, GREEN, lambda x, y: y >= 88, GREEN_DK, phase=0)
    _dither_color(coat, GREEN, lambda x, y: x <= 20 and y >= 76, GREEN_DK, phase=1)
    _dither_color(coat, GREEN, lambda x, y: y >= 92, GREEN_DK, phase=1)
    # lit shoulder tops
    for p in [(24, 67), (25, 66), (20, 70), (16, 74), (13, 79), (11, 84), (30, 64), (34, 63), (38, 63),
              (42, 62), (45, 62), (74, 68), (78, 70), (82, 76), (85, 82)]:
        if 0 <= p[0] < W and 0 <= p[1] < H and coat.getpixel(p)[3]:
            put(coat, p[0], p[1], GREEN_LT)
    for p in [(24, 67), (25, 66), (20, 70), (16, 74), (30, 64), (33, 63)]:
        put(coat, p[0], p[1], GREEN_HI)
    # soft folds / drape
    for pts in [[(14, 82), (20, 88), (20, 96)], [(80, 78), (76, 86), (78, 96)], [(30, 80), (28, 90), (30, 96)],
                [(58, 78), (60, 88), (58, 96)]]:
        line(coat, pts, GREEN_DK)
    # central placket
    vline(coat, 46, 64, 96, GREEN_DK)
    vline(coat, 45, 66, 96, GREEN_LT)
    vline(coat, 47, 66, 96, GREEN)
    # brass buttons
    for by in (72, 81, 90):
        rect(coat, 46, by, 49, by + 3, AMBER_DK)
        rect(coat, 46, by, 48, by + 2, AMBER)
        put(coat, 46, by, FIRE)
        put(coat, 47, by, AMBER_HI)
        put(coat, 48, by + 2, AMBER_DK)
        put(coat, 49, by + 3, GREEN_DK)
        put(coat, 47, by + 1, INK)
    # chest pocket (viewer's left) with flap and stitching
    hline(coat, 21, 35, 80, GREEN_DK)
    vline(coat, 21, 81, 92, GREEN_DK)
    vline(coat, 35, 81, 92, GREEN_DK)
    hline(coat, 22, 34, 92, GREEN_DK)
    hline(coat, 22, 34, 86, GREEN_DK)
    hline(coat, 21, 35, 79, GREEN_LT)
    for x in range(23, 34, 3):
        put(coat, x, 88, GREEN_HI)
        put(coat, x + 1, 88, GREEN_DK)
    for y in range(82, 86, 2):
        put(coat, 22, y, GREEN_LT)
    put(coat, 28, 82, AMBER_HI)
    put(coat, 28, 83, AMBER_DK)
    # right-side flap pocket
    hline(coat, 58, 73, 77, GREEN_DK)
    vline(coat, 58, 78, 91, GREEN_DK)
    vline(coat, 73, 78, 91, GREEN_DK)
    hline(coat, 59, 72, 91, GREEN_DK)
    hline(coat, 59, 72, 84, GREEN_DK)
    for x in range(60, 73, 3):
        put(coat, x, 82, GREEN_LT)
    _dither_region(coat, lambda x, y: 59 <= x <= 72 and 78 <= y <= 83 and (x + y) % 2 == 0, GREEN, phase=0)
    # stitched leather repair patch on the right shoulder/chest
    poly(coat, [(66, 68), (79, 70), (78, 79), (65, 77)], LEATHER)
    _dither_color(coat, LEATHER, lambda x, y: x >= 73, LEATHER_DK, phase=0)
    _dither_color(coat, LEATHER, lambda x, y: y >= 75, LEATHER_DK, phase=1)
    for x in range(67, 77, 2):
        put(coat, x, 69, PAPER1)
        put(coat, x, 76, PAPER1)
    for y in range(70, 77, 2):
        put(coat, 66, y, PAPER1)
        put(coat, 77, y, PAPER1)
    put(coat, 70, 72, LEATHER_LT)
    put(coat, 73, 73, LEATHER_HI)
    line(coat, [(68, 73), (76, 74)], LEATHER_DK)
    # worn shoulder seam on the left
    line(coat, [(26, 71), (38, 68)], GREEN_DK)
    line(coat, [(26, 70), (38, 67)], GREEN_LT)
    # scuffs + tiny snow on the shoulders
    for p in [(16, 78), (18, 86), (84, 82), (80, 88), (40, 90), (66, 92)]:
        put(coat, p[0], p[1], GREEN_DK)
    for p in [(22, 68), (23, 67), (24, 66), (19, 71), (32, 64)]:
        put(coat, p[0], p[1], SNOW)
    put(coat, 22, 68, GLASS_HI)
    put(coat, 44, 63, COLD_HI)
    outline(coat, INK0)
    img.alpha_composite(coat)

    # ---------------- wool scarf ----------------
    scarf = canvas(W, H)
    poly(scarf, [(27, 60), (31, 55), (39, 52), (47, 54), (55, 52), (63, 54), (69, 58), (71, 64), (69, 69),
                 (63, 72), (56, 69), (48, 71), (40, 69), (32, 72), (26, 67)], LEATHER_LT)
    _dither_color(scarf, LEATHER_LT, lambda x, y: y >= 64 and x >= 50, LEATHER, phase=0)
    _dither_color(scarf, LEATHER_LT, lambda x, y: y >= 68, LEATHER_DK, phase=1)
    _dither_color(scarf, LEATHER_LT, lambda x, y: x >= 64 and y >= 60, LEATHER, phase=1)
    # folds
    for pts in [[(30, 59), (38, 57), (44, 60)], [(30, 66), (38, 63), (46, 66)], [(52, 58), (60, 58), (67, 62)],
                [(50, 68), (58, 65), (66, 68)], [(38, 60), (44, 63)]]:
        line(scarf, pts, LEATHER_DK)
    for pts in [[(32, 57), (39, 55), (43, 57)], [(52, 55), (58, 55), (63, 58)], [(28, 65), (34, 63)]]:
        line(scarf, pts, LEATHER_HI)
    # rust-red woven stripes
    for pts in [[(34, 54), (39, 52), (44, 54)], [(55, 53), (60, 54), (65, 57)], [(30, 64), (36, 62), (41, 65)],
                [(58, 64), (63, 62), (67, 64)]]:
        line(scarf, pts, RED_DK)
        line(scarf, [(p[0], p[1] + 1) for p in pts], RED)
    # hanging tail on the right with fringe
    poly(scarf, [(54, 68), (64, 67), (67, 86), (64, 91), (61, 87), (58, 90), (55, 83)], LEATHER)
    _dither_color(scarf, LEATHER, lambda x, y: x >= 62, LEATHER_DK, phase=0)
    poly(scarf, [(55, 69), (59, 69), (61, 83), (59, 86), (57, 82), (56, 76)], LEATHER_LT)
    line(scarf, [(55, 74), (63, 73)], RED)
    line(scarf, [(55, 75), (63, 74)], RED_DK)
    line(scarf, [(56, 80), (64, 79)], RED)
    line(scarf, [(56, 81), (64, 80)], RED_DK)
    line(scarf, [(57, 70), (58, 72)], LEATHER_HI)
    for x, c in [(56, PAPER1), (58, LEATHER_LT), (60, PAPER1), (62, LEATHER_LT), (64, PAPER0), (66, PAPER1)]:
        vline(scarf, x, 88 if x < 63 else 86, 92 if x < 64 else 90, c)
        put(scarf, x, 93 if x < 64 else 91, LEATHER_DK)
    # snow caught in the scarf
    for p in [(33, 56), (34, 56), (35, 57), (61, 54), (62, 55), (28, 61)]:
        put(scarf, p[0], p[1], SNOW)
    put(scarf, 34, 56, GLASS_HI)
    put(scarf, 36, 58, COLD_HI)
    outline(scarf, INK0)
    img.alpha_composite(scarf)

    # ---------------- green hood + dark hair ----------------
    hood = canvas(W, H)
    ellipse(hood, 47, 36, 25, 25, GREEN_DK)
    poly(hood, [(23, 42), (26, 52), (34, 61), (40, 63), (54, 63), (62, 59), (71, 48), (73, 38), (66, 52),
                (57, 58), (47, 59), (38, 58), (30, 53)], GREEN_DK)
    _dither_color(hood, GREEN_DK, lambda x, y: x <= 44 and y <= 36, GREEN, phase=0)
    _dither_color(hood, GREEN_DK, lambda x, y: x <= 34 and y <= 40, GREEN, phase=1)
    _dither_color(hood, GREEN_DK, lambda x, y: x <= 31 and y <= 46, GREEN, phase=0)
    _dither_color(hood, GREEN_DK, lambda x, y: x >= 62 and y >= 40, STEEL0, phase=0)
    # rim light on the top-left arc
    for deg in range(180, 271, 3):
        t = math.radians(deg)
        for rr, col in ((24, GREEN_HI), (23, GREEN_LT)):
            x = int(round(47 + rr * math.cos(t)))
            y = int(round(36 + rr * math.sin(t)))
            if 0 <= x < W and 0 <= y < H and hood.getpixel((x, y))[3]:
                hood.putpixel((x, y), col)
    # cloth folds on the hood
    for pts, c in [([(28, 48), (34, 54), (42, 58)], GREEN_DK), ([(66, 46), (61, 53), (54, 58)], GREEN_DK),
                   ([(30, 30), (36, 22), (46, 16)], GREEN), ([(40, 20), (50, 17), (58, 20)], GREEN)]:
        line(hood, pts, c)
    for pts, c in [([(27, 46), (33, 51)], GREEN_LT), ([(32, 26), (37, 21)], GREEN_LT),
                   ([(68, 44), (64, 50)], GREEN)]:
        line(hood, pts, c)
    # snow on top of the hood
    for p in [(36, 13), (37, 12), (38, 12), (39, 13), (43, 11), (44, 11), (45, 12), (49, 11), (50, 12),
              (55, 13), (56, 14), (32, 17)]:
        if 0 <= p[0] < W and 0 <= p[1] < H and hood.getpixel((p[0], p[1]))[3]:
            put(hood, p[0], p[1], SNOW)
    put(hood, 37, 12, GLASS_HI)
    put(hood, 44, 11, GLASS_HI)
    put(hood, 50, 12, COLD_HI)
    put(hood, 40, 13, COLD_HI)
    # dark interior behind the mask
    ellipse(hood, 47, 36, 17.6, 19.2, INK0)
    # messy dark hair over the brow and at the temples
    poly(hood, [(35, 19), (40, 14), (50, 13), (56, 16), (51, 21), (44, 23), (38, 24)], WOOD_DK)
    line(hood, [(38, 20), (41, 17), (45, 16)], WOOD)
    line(hood, [(41, 21), (46, 18), (50, 18)], WOOD_LT)
    line(hood, [(44, 22), (48, 20), (52, 20)], WOOD)
    line(hood, [(48, 15), (52, 17)], WOOD_HI)
    poly(hood, [(29, 38), (33, 35), (35, 42), (33, 48), (29, 46)], WOOD_DK)
    line(hood, [(30, 39), (32, 40), (32, 44)], WOOD)
    line(hood, [(31, 41), (33, 45)], WOOD_LT)
    poly(hood, [(64, 38), (68, 38), (68, 48), (64, 46)], WOOD_DK)
    line(hood, [(66, 40), (66, 45)], WOOD)
    outline(hood, INK0)
    img.alpha_composite(hood)

    # ---------------- cracked white clown mask ----------------
    mask = canvas(W, H)
    ellipse(mask, 47, 33, 16, 15.5, SNOW)
    poly(mask, [(31, 33), (63, 33), (62, 40), (58, 48), (53, 55), (47, 58), (41, 55), (36, 48), (32, 40)], SNOW)
    # cool shading and warm dirty edge
    _dither_color(mask, SNOW, lambda x, y: x >= 55, STEEL3, phase=0)
    _dither_color(mask, SNOW, lambda x, y: x >= 59 and y >= 38, STEEL2, phase=1)
    _dither_color(mask, SNOW, lambda x, y: y >= 50, STEEL3, phase=1)
    _dither_color(mask, SNOW, lambda x, y: y >= 54, STEEL2, phase=0)
    _dither_color(mask, SNOW, lambda x, y: x <= 34 and y <= 29, PAPER_HI, phase=0)
    _dither_color(mask, SNOW, lambda x, y: x <= 33 and y >= 39, PAPER1, phase=1)
    # lamp highlights on the brow
    for p in [(35, 26), (36, 24), (38, 21), (40, 19), (42, 18), (43, 18), (33, 29), (34, 27)]:
        if mask.getpixel(p)[3]:
            put(mask, p[0], p[1], GLASS_HI)
    for p in [(34, 30), (36, 25), (38, 22), (41, 19)]:
        put(mask, p[0], p[1], PAPER0)
    # painted red forehead diamond/cross
    for dx, dy, col in [(0, -3, RED), (-1, -2, RED), (0, -2, RED), (1, -2, RED), (-2, -1, RED_DK), (-1, -1, RED),
                        (0, -1, RED_LT), (1, -1, RED), (2, -1, RED_DK), (-1, 0, RED),
                        (0, 0, RED), (1, 0, RED_DK), (0, 1, RED_DK)]:
        put(mask, 47 + dx, 27 + dy, col)
    for p in [(47, 23), (46, 25), (48, 28)]:
        put(mask, p[0], p[1], RED_DK)
    # cracks (hairline fractures across the porcelain)
    for pts, c in [([(53, 18), (53, 21), (51, 24), (53, 27), (52, 30)], STEEL2),
                   ([(33, 42), (35, 44), (36, 47)], STEEL2),
                   ([(59, 44), (61, 46), (62, 49)], STEEL2),
                   ([(54, 19), (55, 22)], PAPER_LO),
                   ([(36, 44), (38, 45)], PAPER_LO),
                   ([(57, 37), (58, 39), (60, 40)], PAPER_LO)]:
        line(mask, pts, c)
    put(mask, 51, 24, STEEL_HI)
    put(mask, 35, 44, STEEL_HI)
    # chipped edge (top right) and a nick on the left cheek
    for p in [(62, 22), (63, 23), (62, 24), (63, 25), (31, 43)]:
        put(mask, p[0], p[1], T)
    put(mask, 61, 21, STEEL3)
    put(mask, 61, 24, PAPER1)
    # dark painted eye sockets with pale glints
    poly(mask, [(33, 34), (36, 31), (42, 30), (45, 34), (43, 40), (38, 41), (34, 39)], INK0)
    poly(mask, [(61, 34), (58, 31), (52, 30), (49, 34), (51, 40), (56, 41), (60, 39)], INK0)
    for pts, c in [([(34, 34), (36, 32), (39, 31), (41, 31)], STEEL1),
                   ([(61, 34), (59, 32), (56, 31), (54, 31)], STEEL1)]:
        line(mask, pts, c)
    # heavy dark rims around the sockets
    for p in [(36, 42), (37, 42), (38, 42), (56, 42), (57, 42), (58, 42), (35, 40), (59, 40)]:
        put(mask, p[0], p[1], STEEL2)
    put(mask, 38, 35, GLASS_HI)
    put(mask, 39, 35, SNOW)
    put(mask, 55, 35, GLASS_HI)
    put(mask, 56, 35, SNOW)
    put(mask, 40, 37, STEEL2)
    put(mask, 54, 37, STEEL2)
    # blue teardrop under the left eye
    for p, c in [((37, 43), COLD_LT), ((37, 44), COLD_HI), ((37, 45), COLD_LT), ((38, 46), COLD_LT),
                 ((36, 45), COLD_LT), ((38, 45), COLD_HI)]:
        put(mask, p[0], p[1], c)
    # red nose
    circle(mask, 47, 42, 6, INK0)
    circle(mask, 47, 42, 4.9, RED)
    _dither_color(mask, RED, lambda x, y: x >= 49 and y >= 42, RED_DK, phase=0)
    _dither_color(mask, RED, lambda x, y: y >= 45, RED_DK, phase=1)
    for p, c in [((44, 40), AMBER_HI), ((45, 39), AMBER_HI), ((46, 38), FIRE), ((43, 41), AMBER_HI),
                 ((45, 40), FIRE), ((49, 44), RED_DK), ((50, 43), RED_DK), ((48, 46), RED_DK)]:
        put(mask, p[0], p[1], c)
    # painted grin
    for x in range(34, 61):
        t = (x - 34) / 26.0
        y = 48 + int(round(4.6 * math.sin(math.pi * t)))
        for th in range(0, 3):
            xx, yy = x, y + th
            if not (0 <= xx < W and 0 <= yy < H):
                continue
            if th == 0:
                c = RED_LT if t < 0.3 else RED
            elif th == 1:
                c = RED if (x % 7) else PAPER_HI
            else:
                c = RED_DK
            put(mask, xx, yy, c)
    # corner dimples + upturned ends
    for p in [(33, 47), (33, 48), (61, 47), (61, 48), (32, 46), (62, 46)]:
        put(mask, p[0], p[1], RED_DK)
    put(mask, 34, 48, RED)
    put(mask, 60, 48, RED)
    # two pale teeth in the grin
    for p in [(42, 52), (43, 52), (42, 53), (51, 52), (52, 52), (51, 53)]:
        put(mask, p[0], p[1], PAPER_HI)
    put(mask, 42, 53, PAPER1)
    put(mask, 51, 53, PAPER1)
    # cheek creases in faded red
    for p in [(36, 44), (37, 45), (57, 44), (58, 45), (37, 49), (58, 49)]:
        put(mask, p[0], p[1], RED_DK)
    # chin grime and stubble shadow at the jaw edge
    _dither_color(mask, SNOW, lambda x, y: y >= 56 and 42 <= x <= 52, STEEL3, phase=0)
    # mask strap into the hood
    line(mask, [(63, 35), (68, 37)], LEATHER_DK, width=2)
    put(mask, 65, 35, LEATHER)
    put(mask, 67, 37, LEATHER_LT)
    outline(mask, INK0)
    img.alpha_composite(mask)

    # hood edge casting a shadow over the top rim of the mask
    for x in range(34, 61):
        top = _find_top(mask, x)
        if top is None:
            continue
        depth = 2 if 37 <= x <= 57 else 1
        for k in range(depth):
            if 0 <= top + k < H:
                put(img, x, top + k, GREEN_DK if (x + k) % 2 == 0 or k == 0 else GREEN)
        if x % 4 == 0:
            put(img, x, top, GREEN)
    # a few hair strands falling over the mask edge
    for p in [(37, None), (45, None)]:
        top = _find_top(mask, p[0])
        if top:
            put(img, p[0], top + 1, WOOD_DK)
            put(img, p[0] - 1, top + 2, WOOD_DK)
    # ---------------- weather: cold breath + snow dust ----------------
    _puff(img, 32, 56, 3.8, 2.5, 71)
    _puff(img, 26, 59, 5.2, 3.5, 72)
    _puff(img, 18, 63, 6.2, 4.2, 73)
    _puff(img, 10, 67, 4.8, 3.3, 74)
    _puff(img, 4, 71, 2.8, 2.2, 75)
    # extra snow sitting on the shoulders and axe
    _snow(img, [(17, 73), (18, 72), (19, 72), (20, 73), (21, 73), (15, 77), (16, 78)])
    _snow(img, [(78, 72), (79, 72), (80, 73), (81, 74), (77, 70), (83, 77)])
    _snow(img, [(67, 16), (68, 15), (69, 15)])
    _snow(img, [(24, 65), (25, 64), (26, 64), (32, 62), (33, 62)])
    # a couple of late snowflakes in front of the coat
    for x, y in [(20, 54), (13, 49), (30, 74), (86, 64), (8, 59)]:
        if 0 <= x < W and 0 <= y < H:
            put(img, x, y, SNOW if (x + y) % 2 else COLD_HI)
    return img


# ===========================================================================
# LAO ZHOU (old scrap dealer)
# ===========================================================================


def portrait_laozhou():
    img = _halo(seed=17)

    # ---------------- heavy dark coat ----------------
    coat = canvas(W, H)
    poly(coat, [(32, 67), (23, 71), (14, 79), (9, 88), (7, 97), (90, 97), (88, 88), (84, 79), (77, 72),
                (66, 67), (60, 64), (34, 64)], STEEL1)
    _dither_color(coat, STEEL1, lambda x, y: x >= 60, STEEL0, phase=0)
    _dither_color(coat, STEEL1, lambda x, y: x >= 72, STEEL0, phase=1)
    _dither_color(coat, STEEL1, lambda x, y: y >= 88, STEEL0, phase=0)
    _dither_color(coat, STEEL1, lambda x, y: x <= 20 and y >= 80, STEEL0, phase=1)
    _dither_color(coat, STEEL1, lambda x, y: y >= 93, STEEL_DEEP, phase=0)
    for p in [(24, 72), (25, 71), (19, 76), (15, 82), (12, 88), (30, 68), (35, 67), (40, 66), (44, 66),
              (72, 72), (78, 75), (82, 81), (85, 88)]:
        if 0 <= p[0] < W and 0 <= p[1] < H and coat.getpixel(p)[3]:
            put(coat, p[0], p[1], STEEL2)
    for p in [(24, 72), (25, 71), (19, 76), (30, 68), (35, 67)]:
        put(coat, p[0], p[1], STEEL3)
    # fabric folds
    for pts in [[(14, 87), (19, 92), (19, 96)], [(80, 83), (77, 90), (79, 96)], [(29, 87), (27, 93), (29, 96)],
                [(62, 83), (64, 91), (62, 96)]]:
        line(coat, pts, STEEL0)
    # placket
    vline(coat, 47, 69, 96, STEEL0)
    vline(coat, 46, 71, 96, STEEL2)
    vline(coat, 48, 71, 96, STEEL_DEEP)
    # brass buttons
    for by in (79, 88, 95):
        rect(coat, 47, by, 50, min(95, by + 3), BRASS_DK)
        rect(coat, 47, by, 49, min(95, by + 2), BRASS)
        put(coat, 47, by, FIRE)
        put(coat, 48, by, AMBER_HI)
        put(coat, 49, min(95, by + 2), BRASS_DK)
        put(coat, 48, min(95, by + 1), INK)
    # big coat pockets
    hline(coat, 20, 35, 85, STEEL0)
    vline(coat, 20, 86, 96, STEEL0)
    vline(coat, 35, 86, 96, STEEL0)
    hline(coat, 20, 35, 84, STEEL2)
    for x in range(22, 34, 3):
        put(coat, x, 88, STEEL3)
        put(coat, x + 1, 88, STEEL0)
    hline(coat, 58, 73, 83, STEEL0)
    vline(coat, 58, 84, 96, STEEL0)
    vline(coat, 73, 84, 96, STEEL0)
    hline(coat, 58, 73, 82, STEEL2)
    for x in range(60, 73, 3):
        put(coat, x, 87, STEEL3)
        put(coat, x + 1, 87, STEEL0)
    # worn leather satchel strap across the chest
    poly(coat, [(26, 73), (32, 71), (44, 96), (38, 96)], LEATHER_DK)
    line(coat, [(27, 73), (39, 96)], LEATHER_LT)
    line(coat, [(31, 72), (43, 96)], LEATHER)
    for y in range(77, 96, 6):
        x = 27 + (y - 73) * 0.52
        put(coat, int(x + 2), y, AMBER_DK)
        put(coat, int(x + 3), y, AMBER)
    put(coat, 36, 77, PAPER1)
    put(coat, 38, 84, LEATHER_HI)
    # snow dusting on the shoulders
    for p in [(22, 72), (23, 71), (24, 71), (25, 70), (17, 76), (18, 75), (75, 72), (76, 73), (80, 76)]:
        if 0 <= p[0] < W and 0 <= p[1] < H and coat.getpixel(p)[3]:
            put(coat, p[0], p[1], SNOW)
    put(coat, 23, 71, GLASS_HI)
    put(coat, 21, 74, COLD_HI)
    outline(coat, INK0)
    img.alpha_composite(coat)

    # ---------------- weathered face, grey hair, ears ----------------
    face = canvas(W, H)
    # neck shadow
    rect(face, 38, 58, 58, 68, SKIN_DK)
    # grey hair at the temples
    poly(face, [(26, 41), (31, 36), (33, 44), (32, 52), (27, 50)], STEEL3)
    line(face, [(28, 43), (30, 41), (31, 44)], SNOW)
    line(face, [(28, 47), (31, 46)], STEEL_HI)
    line(face, [(29, 50), (32, 49)], STEEL2)
    poly(face, [(64, 39), (69, 40), (70, 50), (65, 52), (63, 45)], STEEL2)
    line(face, [(66, 41), (68, 43), (68, 47)], STEEL3)
    line(face, [(66, 49), (69, 48)], STEEL1)
    # ears
    ellipse(face, 28, 45, 3.6, 6, SKIN)
    ellipse(face, 68, 45, 3.6, 6, SKIN)
    _dither_color(face, SKIN, lambda x, y: (x <= 28 or x >= 68), SKIN_DK, phase=0)
    put(face, 26, 43, SKIN_LT)
    put(face, 29, 44, SKIN_DK)
    put(face, 29, 47, SKIN_DK)
    put(face, 70, 45, SKIN_DK)
    put(face, 69, 42, SKIN)
    # head base
    ellipse(face, 48, 45, 19, 20, SKIN)
    ellipse(face, 48, 54, 14, 10, SKIN)
    # light and shadow
    _dither_color(face, SKIN, lambda x, y: x >= 55, SKIN_DK, phase=0)
    _dither_color(face, SKIN, lambda x, y: x >= 61 and y >= 40, SKIN_DK, phase=1)
    _dither_color(face, SKIN, lambda x, y: y >= 54 and x >= 48, SKIN_DK, phase=0)
    _dither_color(face, SKIN, lambda x, y: x <= 36 and 38 <= y <= 52, SKIN_LT, phase=0)
    # lit brow, cheekbone, upper lip, chin
    for p, c in [((35, 38), SKIN_LT), ((36, 37), SKIN_LT), ((34, 42), SKIN_LT), ((35, 44), SKIN_LT),
                 ((33, 45), SKIN_LT), ((36, 46), SKIN_HI), ((37, 36), SKIN_LT), ((36, 50), SKIN_LT),
                 ((40, 56), SKIN_LT), ((44, 57), SKIN_LT), ((46, 34), SKIN_LT), ((38, 49), SKIN_LT),
                 ((61, 42), SKIN)]:
        if face.getpixel(p)[3]:
            put(face, p[0], p[1], c)
    # forehead wrinkles
    for pts in [[(38, 32), (43, 31), (48, 32)], [(39, 34), (44, 33), (47, 34)]]:
        line(face, pts, SKIN_DK)
    put(face, 40, 31, SKIN_LT)
    put(face, 42, 33, SKIN_LT)
    # frown lines between the brows
    line(face, [(46, 34), (46, 37)], SKIN_DK)
    line(face, [(50, 34), (50, 37)], SKIN_DK)
    # bushy grey brows, slightly drooping
    for (x0, x1, y0) in [(34, 44, 34), (52, 62, 34)]:
        for x in range(x0, x1 + 1):
            t = (x - x0) / max(1, x1 - x0)
            y = y0 + (1 if 0.15 < t < 0.8 else 0) + (1 if (x % 5 == 0) else 0)
            put(face, x, y, STEEL3 if x % 3 else PAPER1)
            if x % 4 == 0:
                put(face, x, y - 1, SNOW)
            put(face, x, y + 1, STEEL2 if x % 2 == 0 else SKIN_DK)
    put(face, 33, 35, STEEL2)
    put(face, 63, 35, STEEL2)
    put(face, 38, 33, SNOW)
    put(face, 57, 33, SNOW)
    # eyes: narrow, tired, heavy lids, pale glint
    for ex, ey in [(39, 39), (56, 39)]:
        ellipse(face, ex, ey + 1, 4.6, 2.9, SKIN_DK)
        rect(face, ex - 2, ey, ex + 2, ey + 1, SNOW)
        hline(face, ex - 2, ex + 2, ey + 1, PAPER1)
        rect(face, ex - 1, ey, ex, ey + 1, INK_SOFT)
        put(face, ex - 1, ey, GLASS_HI)
        hline(face, ex - 3, ex + 3, ey - 1, INK_SOFT)
        hline(face, ex - 2, ex + 2, ey + 2, SKIN_DK)
        put(face, ex - 3, ey - 2, SKIN_DK)
        put(face, ex + 3, ey - 2, SKIN_DK)
        put(face, ex - 2, ey + 3, SKIN_LT)
        put(face, ex + 2, ey + 3, SKIN_DK)
    # crow's feet
    for p in [(33, 38), (34, 39), (33, 41), (32, 40), (62, 38), (63, 39), (62, 41), (64, 40)]:
        put(face, p[0], p[1], SKIN_DK)
    # nose: broad, bulbous, shaded on the right
    poly(face, [(48, 38), (52, 40), (54, 45), (55, 48), (52, 50), (48, 51), (44, 50), (42, 48), (43, 44),
                (45, 40)], SKIN_LT)
    _dither_color(face, SKIN_LT, lambda x, y: x >= 50 and y >= 43, SKIN, phase=0)
    _dither_color(face, SKIN_LT, lambda x, y: x >= 52 and y >= 46, SKIN_DK, phase=1)
    for p, c in [((48, 39), SKIN_HI), ((47, 41), SKIN_HI), ((45, 42), SKIN_LT), ((44, 45), SKIN),
                 ((48, 49), SKIN_LT), ((49, 45), SKIN), ((40, 47), SKIN_LT), ((46, 43), SKIN_HI)]:
        put(face, p[0], p[1], c)
    # nostrils
    put(face, 43, 49, SKIN_DK)
    put(face, 44, 50, SKIN_DK)
    put(face, 51, 50, SKIN_DK)
    put(face, 52, 49, SKIN_DK)
    put(face, 45, 48, SKIN_DK)
    # nasolabial folds
    for pts in [[(40, 47), (38, 50), (37, 53)], [(55, 47), (57, 50), (58, 53)]]:
        line(face, pts, SKIN_DK)
    put(face, 39, 48, SKIN_LT)
    put(face, 56, 48, SKIN_LT)
    # mouth: downturned, with lower lip and a clear dark line
    for x in range(41, 56):
        put(face, x, 53, INK_SOFT)
    for x in range(42, 55):
        put(face, x, 52, SKIN_DK)
    put(face, 40, 54, INK_SOFT)
    put(face, 56, 54, INK_SOFT)
    for x in (45, 46, 47, 48, 49, 50, 51):
        put(face, x, 54, SKIN_LT)
    put(face, 47, 54, SKIN_HI)
    put(face, 48, 54, SKIN_HI)
    put(face, 44, 51, SKIN_LT)
    put(face, 52, 51, SKIN_LT)
    put(face, 43, 52, SKIN_LT)
    put(face, 53, 52, SKIN_LT)
    # stubble / grey beard shadow on the jaw sides and below the mouth
    for y in range(46, 60):
        for x in range(31, 66):
            if not (0 <= x < W and 0 <= y < H):
                continue
            px = face.getpixel((x, y))
            if px not in (SKIN, SKIN_DK, SKIN_LT):
                continue
            if 38 <= x <= 58 and y <= 52:
                continue
            if 39 <= x <= 57 and 52 <= y <= 56:
                continue
            if (x + y) % 2 == 0 and rand01(x % 7, y % 5, 301) < 0.40:
                face.putpixel((x, y), SKIN_DK if (x * 3 + y) % 4 else STEEL2)
            elif y >= 57 and (x + y) % 3 == 0:
                face.putpixel((x, y), INK_SOFT if x % 2 else SKIN_DK)
    # chin crease
    line(face, [(43, 58), (48, 59), (53, 58)], SKIN_DK)
    # old scar on the left cheek
    line(face, [(35, 45), (37, 48), (37, 51)], RED_DK)
    put(face, 37, 46, SKIN_LT)
    put(face, 36, 47, RED_DK)
    # age spots
    for p in [(57, 32), (60, 43), (34, 38), (56, 53), (32, 46), (58, 40)]:
        put(face, p[0], p[1], PAPER_LO if p[1] < 46 else SKIN_DK)
    # shadow under the cap
    _dither_region(face, lambda x, y: 31 <= y <= 34 and x >= 30, SKIN_DK, phase=1)
    for x in range(31, 66):
        if face.getpixel((x, 31))[3]:
            put(face, x, 31, SKIN_DK)
    outline(face, INK0)
    img.alpha_composite(face)

    # ---------------- knit scarf (brick red with cream stripes) ----------------
    scarf = canvas(W, H)
    ellipse(scarf, 48, 66, 23, 10, RED)
    _dither_color(scarf, RED, lambda x, y: y >= 68 and x >= 50, RED_DK, phase=0)
    _dither_color(scarf, RED, lambda x, y: y >= 72, RED_DK, phase=1)
    _dither_color(scarf, RED, lambda x, y: x <= 34 and y <= 68, RED_LT, phase=0)
    _dither_color(scarf, RED, lambda x, y: x >= 66 and y >= 62, RED_DK, phase=1)
    # knit ribs
    for x in range(27, 70, 3):
        for y in range(56, 77):
            if 0 <= y < H and scarf.getpixel((x, y)) in (RED, RED_DK):
                if (y + x) % 5 == 0:
                    put(scarf, x, y, RED_DK if scarf.getpixel((x, y)) == RED else RED)
    # folds
    for pts in [[(28, 67), (36, 65), (44, 68)], [(48, 60), (56, 60), (64, 63)], [(50, 72), (58, 70), (66, 72)]]:
        line(scarf, pts, RED_DK)
    for pts in [[(29, 63), (37, 61), (44, 63)], [(50, 66), (58, 65), (64, 67)]]:
        line(scarf, pts, RED_LT)
    # cream stripes woven across
    for pts in [[(27, 64), (38, 63), (48, 65), (58, 64), (69, 64)],
                [(26, 71), (36, 70), (47, 72), (58, 71), (70, 71)]]:
        line(scarf, pts, PAPER1)
        line(scarf, [(px, py + 1) for px, py in pts], PAPER_LO)
    for p in [(31, 64), (40, 63), (52, 65), (63, 64), (34, 70), (45, 71), (56, 71), (66, 71)]:
        put(scarf, p[0], p[1], PAPER_HI)
    # hanging tail on the right with fringe
    poly(scarf, [(58, 73), (68, 72), (72, 88), (69, 92), (66, 88), (63, 91), (60, 87)], RED)
    _dither_color(scarf, RED, lambda x, y: x >= 67 and y >= 75, RED_DK, phase=0)
    _dither_color(scarf, RED, lambda x, y: x >= 69, RED_DK, phase=1)
    poly(scarf, [(59, 74), (63, 74), (66, 86), (64, 88), (62, 84), (61, 79)], RED_LT)
    for y, c in [(79, PAPER1), (80, PAPER_LO), (84, PAPER1), (85, PAPER_LO)]:
        line(scarf, [(60, y), (70, y - (y - 74) // 5)], c)
    for x, c in [(60, PAPER1), (62, PAPER1), (64, PAPER1), (66, PAPER0), (68, PAPER1), (70, PAPER1)]:
        vline(scarf, x, 88 if x < 68 else 86, 93 if x < 68 else 91, c)
        put(scarf, x, 94 if x < 68 else 92, RED_DK)
    # snow on the scarf
    for p in [(32, 59), (33, 58), (34, 59), (64, 65), (65, 66), (28, 63)]:
        if 0 <= p[0] < W and 0 <= p[1] < H and scarf.getpixel(p)[3]:
            put(scarf, p[0], p[1], SNOW)
    put(scarf, 33, 58, GLASS_HI)
    outline(scarf, INK0)
    img.alpha_composite(scarf)

    # ---------------- worn, dirty shearling collar ----------------
    collar = canvas(W, H)
    poly(collar, [(35, 65), (25, 70), (21, 79), (26, 86), (33, 86), (39, 77), (41, 68)], CARD)
    poly(collar, [(61, 65), (71, 70), (75, 79), (70, 86), (63, 86), (57, 77), (55, 68)], CARD)
    # matted fleece: dirty tan with deep warm shadows (never bright white)
    _dither_color(collar, CARD, lambda x, y: y >= 77, PAPER2, phase=0)
    _dither_color(collar, CARD, lambda x, y: x >= 66 and y >= 71, PAPER2, phase=1)
    _dither_color(collar, CARD, lambda x, y: y <= 74, LEATHER_LT, phase=0)
    _dither_color(collar, CARD, lambda x, y: x <= 29 and y <= 81, LEATHER_LT, phase=1)
    _dither_color(collar, CARD, lambda x, y: x <= 25 and y <= 77, PAPER1, phase=0)
    _dither_color(collar, CARD, lambda x, y: y >= 84, LEATHER_DK, phase=1)
    # shadowed inner edges next to the scarf
    for p in [(39, 68), (39, 72), (38, 76), (36, 80), (33, 84), (29, 85), (57, 68), (57, 72), (58, 76),
              (60, 80), (63, 84), (67, 85)]:
        put(collar, p[0], p[1], LEATHER_DK)
    # fleece clumps: warm darks and a few lit curls
    for p, c in [((27, 72), LEATHER_LT), ((28, 73), LEATHER), ((24, 75), PAPER0), ((30, 70), PAPER0),
                 ((22, 78), LEATHER_LT), ((25, 78), LEATHER), ((29, 77), LEATHER_LT), ((24, 82), LEATHER_LT),
                 ((28, 82), LEATHER), ((31, 79), PAPER1), ((34, 74), LEATHER_LT), ((26, 70), PAPER0),
                 ((33, 69), PAPER0), ((36, 71), LEATHER_LT), ((21, 80), LEATHER), ((26, 84), LEATHER_LT),
                 ((31, 84), PAPER2), ((22, 74), LEATHER_LT),
                 ((69, 72), LEATHER_LT), ((70, 71), PAPER0), ((66, 69), PAPER0), ((63, 67), PAPER0),
                 ((72, 75), LEATHER_LT), ((68, 74), LEATHER), ((75, 78), LEATHER_LT), ((71, 78), LEATHER),
                 ((67, 77), LEATHER_LT), ((72, 82), LEATHER_LT), ((68, 82), LEATHER), ((65, 79), PAPER1),
                 ((62, 74), LEATHER_LT), ((59, 71), LEATHER_LT), ((61, 68), PAPER0), ((77, 80), LEATHER),
                 ((72, 84), LEATHER_LT), ((67, 84), PAPER2)]:
        if 0 <= p[0] < W and 0 <= p[1] < H and collar.getpixel(p)[3]:
            put(collar, p[0], p[1], c)
    for p, c in [((25, 71), PAPER1), ((23, 73), PAPER1), ((28, 70), PAPER0), ((27, 75), PAPER0),
                 ((21, 76), PAPER1), ((30, 73), PAPER1),
                 ((70, 72), PAPER1), ((71, 70), PAPER0), ((67, 70), PAPER1), ((74, 76), PAPER1),
                 ((64, 69), PAPER1), ((61, 71), PAPER1), ((73, 79), PAPER1), ((66, 72), PAPER1)]:
        if 0 <= p[0] < W and 0 <= p[1] < H and collar.getpixel(p)[3]:
            put(collar, p[0], p[1], c)
    # a little snow caught in the fleece
    for p in [(26, 70), (27, 70), (28, 71), (71, 69), (72, 70)]:
        if collar.getpixel(p)[3]:
            put(collar, p[0], p[1], SNOW)
    put(collar, 27, 70, GLASS_HI)
    put(collar, 72, 70, GLASS_HI)
    outline(collar, INK0)
    img.alpha_composite(collar)

    # ---------------- tweed flat cap ----------------
    cap = canvas(W, H)
    ellipse(cap, 47, 24, 24.5, 12.8, LEATHER)
    # flatten the crown bottom
    for x in range(20, 76):
        for y in range(31, 42):
            if 0 <= x < W and 0 <= y < H and cap.getpixel((x, y))[3]:
                put(cap, x, y, T)
    rect(cap, 23, 28, 70, 31, LEATHER)
    hline(cap, 23, 70, 31, LEATHER_DK)
    hline(cap, 24, 69, 28, LEATHER_LT)
    # tweed: lamp-lit top-left, dark right/lower, check pattern
    _dither_color(cap, LEATHER, lambda x, y: x >= 50 and y >= 22, LEATHER_DK, phase=0)
    _dither_color(cap, LEATHER, lambda x, y: y >= 28, LEATHER_DK, phase=1)
    _dither_color(cap, LEATHER, lambda x, y: x <= 38 and y <= 28, LEATHER_LT, phase=0)
    _dither_color(cap, LEATHER, lambda x, y: x <= 30 and y <= 30, LEATHER_LT, phase=1)
    for deg in range(185, 300, 3):
        t = math.radians(deg)
        for rr, col in ((23, LEATHER_HI), (22.5, LEATHER_LT)):
            x = int(round(47 + rr * math.cos(t)))
            y = int(round(24 + rr * math.sin(t) * 0.92))
            if 0 <= x < W and 0 <= y < H and cap.getpixel((x, y))[3]:
                cap.putpixel((x, y), col)
    for x in range(26, 70, 4):
        for y in range(13, 31):
            if cap.getpixel((x, y))[3] and cap.getpixel((x, y)) in (LEATHER, LEATHER_LT, LEATHER_DK):
                if y % 4 == 0:
                    put(cap, x, y, LEATHER_DK if y < 24 else LEATHER)
                elif y % 4 == 2:
                    put(cap, x, y, LEATHER_LT if y < 26 else LEATHER)
    # panel seams
    line(cap, [(45, 12), (47, 20), (46, 31)], LEATHER_DK)
    line(cap, [(31, 17), (33, 25), (32, 30)], LEATHER_DK)
    line(cap, [(62, 16), (60, 24), (61, 30)], LEATHER_DK)
    for p in [(45, 13), (44, 15), (43, 17)]:
        put(cap, p[0], p[1], LEATHER_HI)
    # top button
    circle(cap, 40, 12, 2.3, LEATHER_DK)
    circle(cap, 40, 12, 1.4, LEATHER_LT)
    put(cap, 39, 11, LEATHER_HI)
    # short stiff brim to the viewer's right
    poly(cap, [(48, 29), (72, 27), (83, 30), (82, 33), (70, 34), (56, 34), (48, 33)], LEATHER_LT)
    _dither_color(cap, LEATHER_LT, lambda x, y: x >= 62 and y >= 30, LEATHER, phase=0)
    _dither_color(cap, LEATHER_LT, lambda x, y: x >= 74, LEATHER_DK, phase=1)
    line(cap, [(48, 29), (72, 27), (83, 30)], LEATHER_HI)
    line(cap, [(48, 33), (56, 34), (70, 34), (82, 33)], LEATHER_DK)
    line(cap, [(72, 27), (83, 30), (82, 33)], LEATHER_DK)
    for p in [(50, 30), (53, 29), (56, 29), (59, 28), (62, 28), (65, 27), (68, 27)]:
        put(cap, p[0], p[1], LEATHER_HI if p[0] < 62 else LEATHER_LT)
    for p in [(64, 32), (70, 31), (75, 32), (79, 32), (60, 33), (66, 33), (72, 33), (77, 33)]:
        put(cap, p[0], p[1], LEATHER_DK)
    for x in range(50, 80, 3):
        put(cap, x, 33, PAPER_LO)
    # snow on the crown
    for p in [(31, 17), (32, 16), (33, 16), (34, 17), (38, 13), (39, 12), (40, 13), (44, 11), (45, 11),
              (46, 12), (51, 12), (52, 13), (56, 14), (57, 15)]:
        if 0 <= p[0] < W and 0 <= p[1] < H and cap.getpixel(p)[3]:
            put(cap, p[0], p[1], SNOW)
    put(cap, 33, 16, GLASS_HI)
    put(cap, 45, 11, GLASS_HI)
    put(cap, 39, 12, GLASS_HI)
    put(cap, 35, 18, COLD_HI)
    outline(cap, INK0)
    img.alpha_composite(cap)

    # ---------------- hand-rolled cigarette + smoke ----------------
    line(img, [(56, 53), (65, 54)], PAPER0, width=3)
    line(img, [(56, 52), (65, 53)], SNOW, width=1)
    line(img, [(57, 54), (64, 55)], PAPER2, width=1)
    put(img, 56, 53, CARD)
    put(img, 57, 53, CARD)
    rect(img, 65, 52, 67, 55, STEEL1)
    put(img, 66, 52, FIRE)
    put(img, 66, 53, AMBER_HI)
    put(img, 66, 54, AMBER)
    put(img, 66, 55, RUST_DK)
    put(img, 67, 53, AMBER_DK)
    # thin, fading smoke trail (kept dim so it never reads as a bright ribbon)
    smoke = canvas(W, H)
    for pts, c in [([(69, 50), (70, 47), (69, 44), (71, 41), (70, 38), (73, 35), (72, 32)], STEEL3),
                   ([(70, 48), (72, 45), (71, 42), (74, 39), (73, 36)], COLD_LT),
                   ([(68, 43), (67, 40), (69, 37), (68, 34)], STEEL2)]:
        line(smoke, pts, c)
    for p, c in [((69, 49), COLD_HI), ((71, 41), COLD_HI), ((73, 35), COLD_LT), ((70, 44), STEEL2),
                 ((68, 34), COLD_LT), ((74, 38), STEEL2), ((67, 40), STEEL2)]:
        put(smoke, p[0], p[1], c)
    # diffusing curl at the top
    for p, c in [((72, 31), STEEL3), ((71, 30), STEEL2), ((73, 30), STEEL3), ((74, 31), STEEL2),
                 ((74, 29), COLD_LT), ((70, 29), STEEL2)]:
        put(smoke, p[0], p[1], c)
    img.alpha_composite(smoke)

    # ---------------- weather details ----------------
    _snow(img, [(18, 74), (19, 74), (20, 75), (21, 75), (14, 80), (15, 81), (22, 72), (23, 71)])
    _snow(img, [(76, 72), (77, 72), (78, 73), (82, 79), (83, 80), (71, 68), (72, 68)])
    # cold breath to the left of the face
    _puff(img, 29, 55, 3.4, 2.2, 91)
    _puff(img, 23, 58, 4.2, 2.6, 92, dense=0.06)
    # stray snowflakes in front
    for x, y in [(14, 56), (16, 62), (10, 49), (86, 62), (88, 79), (8, 71), (84, 31), (11, 39)]:
        if 0 <= x < W and 0 <= y < H:
            put(img, x, y, SNOW if (x + y) % 2 else COLD_HI)
    return img


def build() -> dict[str, Image.Image]:
    assets = {}
    hero = portrait_hero()
    assets["portrait_hero"] = hero
    register("portrait_hero", "portrait_hero.png", "portrait", "portrait", hero.size,
             notes="96x96 chest-up portrait of the masked protagonist: worn green coat, cracked white clown mask "
                   "(red nose/grin, blue tear), red fire axe over the shoulder, snow dust and a cold breath cloud "
                   "on a cold-steel medallion backdrop. Bottom edge is flush (bust crop) for frame display.")
    lz = portrait_laozhou()
    assets["portrait_laozhou"] = lz
    register("portrait_laozhou", "portrait_laozhou.png", "portrait", "portrait", lz.size,
             notes="96x96 chest-up portrait of Lao Zhou, the old scrap dealer: tweed flat cap with brim, brick-red "
                   "knit scarf with cream stripes, shearling collar, weathered face with grey brows and stubble, "
                   "hand-rolled cigarette with ember + smoke. Bottom edge is flush (bust crop).")
    return assets


if __name__ == "__main__":
    a = build()
    print("gen_portraits:", list(a))
