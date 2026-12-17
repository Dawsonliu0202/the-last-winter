#!/usr/bin/env python3
"""Stage 2 natural terrain & rail-yard 2:1 isometric pixel art assets:
- prop_reed_clump.png (48x56): dry winter riverbank reed clump with snow/frost tips
- prop_bush_snow.png (48x40): snow-dusted winter woodland shrub
- prop_rail_car.png (96x96): weathered abandoned green freight boxcar (2:1 isometric)
- tile_wood_deck.png (64x32): weathered timber pier / bridge plank isometric diamond tile
- tile_rail_track.png (64x32): frozen ballast + wooden sleepers + steel rails isometric tile
"""

from __future__ import annotations

import math
import os
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ISO_WORLD_GEN = os.path.join(ROOT, "Tools", "ArtGen", "IsoWorld")
WORLD_OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Iso", "World")

sys.path.insert(0, ISO_WORLD_GEN)

import palette as P
from pixelkit import Canvas, bayer, rnd, add_outline
from iso import TILE_W, TILE_H, TILE_ROWS, tile_uv
from propkit import shadow_ellipse


def _iter_diamond():
    for y in range(TILE_H):
        for x in TILE_ROWS[y]:
            yield x, y, tile_uv(x, y)


def _iso_box(cv: Canvas, ox, oy, du, dv, h, top_c, left_c, right_c, outline_c=P.OUTLINE):
    def pt(u, v, z):
        return (ox + (u - v), oy - 0.5 * (u + v) - z)

    top = [pt(0, 0, h), pt(du, 0, h), pt(du, dv, h), pt(0, dv, h)]
    left_face = [pt(0, 0, 0), pt(0, dv, 0), pt(0, dv, h), pt(0, 0, h)]
    right_face = [pt(0, 0, 0), pt(du, 0, 0), pt(du, 0, h), pt(0, 0, h)]
    cv.fill_poly(left_face, left_c)
    cv.fill_poly(right_face, right_c)
    cv.fill_poly(top, top_c)
    if outline_c:
        cv.poly_outline(left_face, outline_c)
        cv.poly_outline(right_face, outline_c)
        cv.poly_outline(top, outline_c)


def build_stage2_sprites():
    # 1) prop_reed_clump.png (48x56): dry golden-brown winter reeds on frozen riverbank
    cv = Canvas(48, 56)
    shadow_ellipse(cv, 24, 50, 12, 4.0, dens=0.4)
    REED_D = (96, 82, 54, 255)
    REED_M = (132, 112, 74, 255)
    REED_HI = (168, 146, 100, 255)
    PLUME = (196, 184, 152, 255)
    stalks = [
        (14, 49, 10, 20, 0.2),
        (17, 50, 14, 15, 0.15),
        (20, 51, 18, 11, 0.1),
        (23, 51, 23, 9, 0.0),
        (26, 51, 28, 12, -0.1),
        (29, 50, 33, 16, -0.18),
        (32, 49, 37, 22, -0.22),
        (22, 49, 19, 18, 0.08),
        (27, 49, 31, 19, -0.12),
    ]
    for idx, (x0, y0, x1, y1, bend) in enumerate(stalks):
        steps = max(12, abs(y0 - y1))
        for s in range(steps + 1):
            t = s / float(steps)
            cx = int(round(x0 + (x1 - x0) * t + math.sin(t * math.pi) * bend * 6.0))
            cy = int(round(y0 + (y1 - y0) * t))
            col = REED_D if t < 0.35 else (REED_M if t < 0.78 else REED_HI)
            cv.put(cx, cy, col)
            if t < 0.45:
                cv.put(cx + 1, cy, REED_D)
        # Feathered frost-tipped seed plume on tall reeds
        if idx % 2 == 0:
            for py in range(y1 - 2, y1 + 5):
                for px in range(x1 - 1, x1 + 2):
                    if rnd(px, py, 700 + idx) < 0.8:
                        cv.put(px, py, P.SNOW_MID if py < y1 else PLUME)
    add_outline(cv, P.OUTLINE, alpha_min=185)
    cv.img.save(os.path.join(WORLD_OUT, "prop_reed_clump.png"))
    print("Wrote prop_reed_clump")

    # 2) prop_bush_snow.png (48x40): low snow-covered winter bramble / conifer bush
    cv = Canvas(48, 40)
    shadow_ellipse(cv, 24, 34, 15, 4.8, dens=0.45)
    BUSH_0 = (34, 42, 36, 255)
    BUSH_1 = (48, 58, 48, 255)
    BUSH_2 = (66, 76, 62, 255)
    TWIG = (72, 56, 42, 255)
    lobes = [(24, 24, 11, 8), (15, 27, 8, 6), (33, 27, 8, 6), (20, 21, 7, 5), (29, 22, 7, 5)]
    for (lx, ly, rx, ry) in lobes:
        for dy in range(-ry, ry + 1):
            for dx in range(-rx, rx + 1):
                d = (dx / float(rx)) ** 2 + (dy / float(ry)) ** 2
                if d <= 1.0:
                    x, y = lx + dx, ly + dy
                    if dy < -ry * 0.25 and bayer(x, y, 17, 2) < 0.72:
                        c = P.SNOW_HI if dy < -ry * 0.55 else P.SNOW_MID
                    elif dy > ry * 0.3:
                        c = BUSH_0
                    else:
                        c = BUSH_2 if bayer(x, y, 13, 2) < 0.45 else BUSH_1
                    cv.put(x, y, c)
    # Little protruding winter twigs
    for (tx, ty) in [(13, 18), (14, 17), (35, 19), (36, 18), (24, 14), (25, 13)]:
        cv.put(tx, ty, TWIG)
    add_outline(cv, P.OUTLINE, alpha_min=190)
    cv.img.save(os.path.join(WORLD_OUT, "prop_bush_snow.png"))
    print("Wrote prop_bush_snow")

    # 3) tile_wood_deck.png (64x32): weathered timber pier/bridge planks (2:1 diamond)
    cv = Canvas(TILE_W, TILE_H)
    PLANK_0 = (84, 68, 54, 255)
    PLANK_1 = (104, 86, 68, 255)
    PLANK_2 = (122, 102, 82, 255)
    GAP = (44, 36, 28, 255)
    for x, y, (u, v) in _iter_diamond():
        plank_idx = int(u * 5.0)
        frac = (u * 5.0) - plank_idx
        if frac < 0.08:
            c = GAP
        else:
            base = PLANK_1 if plank_idx % 2 == 0 else PLANK_0
            if frac > 0.82:
                base = PLANK_2
            if bayer(x, y, 41 + plank_idx, 2) < 0.18:
                base = PLANK_0
            # Light snow dust along edges
            if (v < 0.14 or v > 0.86) and bayer(x, y, 53, 2) < 0.48:
                base = P.SNOW_MID
            c = base
        cv.put(x, y, c)
    cv.img.save(os.path.join(WORLD_OUT, "tile_wood_deck.png"))
    print("Wrote tile_wood_deck")

    # 4) tile_rail_track.png (64x32): frozen gravel ballast + wood sleepers + steel rails along +u
    cv = Canvas(TILE_W, TILE_H)
    BAL_0 = (86, 86, 88, 255)
    BAL_1 = (104, 106, 108, 255)
    BAL_2 = (124, 126, 130, 255)
    SLEEPER = (64, 50, 38, 255)
    SLEEPER_HI = (84, 66, 50, 255)
    RAIL = (156, 166, 176, 255)
    RAIL_D = (68, 74, 82, 255)
    for x, y, (u, v) in _iter_diamond():
        # Ballast gravel base
        r = rnd(x, y, 601)
        c = BAL_0 if r < 0.35 else (BAL_1 if r < 0.78 else BAL_2)
        if (v < 0.15 or v > 0.85) and bayer(x, y, 607, 2) < 0.52:
            c = P.SNOW_MID
        # Timber sleepers perpendicular to track (along v)
        if 0.16 < v < 0.84 and ((int(u * 4.0 * 10) % 10) < 3):
            c = SLEEPER_HI if bayer(x, y, 613, 1) < 0.35 else SLEEPER
        # Twin steel rails along u at v=0.30 and v=0.70
        if abs(v - 0.30) < 0.055 or abs(v - 0.70) < 0.055:
            c = RAIL if (v < 0.30 or (0.64 < v < 0.70)) else RAIL_D
        cv.put(x, y, c)
    cv.img.save(os.path.join(WORLD_OUT, "tile_rail_track.png"))
    print("Wrote tile_rail_track")

    # 5) prop_rail_car.png (96x96): weathered abandoned steel freight boxcar
    cv = Canvas(96, 96)
    shadow_ellipse(cv, 48, 84, 34, 12, dens=0.45)
    CAR_L = (54, 68, 56, 255)
    CAR_R = (72, 88, 72, 255)
    CAR_TOP = (176, 188, 198, 255)  # snow-covered roof
    CAR_DARK = (34, 42, 38, 255)
    ox, oy = 48, 86
    # Undercarriage bogies
    _iso_box(cv, ox, oy, 26, 14, 7, CAR_DARK, P.SLATE_0, P.SLATE_1)
    # Main boxcar hull
    _iso_box(cv, ox, oy - 7, 28, 16, 30, CAR_TOP, CAR_L, CAR_R)
    # Vertical corrugated ribs + sliding cargo door on right face
    for u in range(4, 27, 4):
        for z in range(2, 29):
            px = int(round(ox + u))
            py = int(round(oy - 7 - 0.5 * u - z))
            cv.put(px, py, CAR_L if (u % 8 == 0) else P.RUST_D if ((u + z) % 13 == 0) else CAR_R)
    # Center cargo door frame on right face
    for z in range(4, 26):
        for u in (10, 18):
            px = int(round(ox + u))
            py = int(round(oy - 7 - 0.5 * u - z))
            cv.put(px, py, P.OUTLINE)
    # Subtle snow ridge on top
    for u in range(2, 26):
        for v in range(2, 14):
            if bayer(u, v, 811, 2) < 0.45:
                px = int(round(ox + (u - v)))
                py = int(round(oy - 37 - 0.5 * (u + v)))
                cv.put(px, py, P.SNOW_HI)
    cv.img.save(os.path.join(WORLD_OUT, "prop_rail_car.png"))
    print("Wrote prop_rail_car")


if __name__ == "__main__":
    build_stage2_sprites()
    print("Stage 2 sprites complete.")
