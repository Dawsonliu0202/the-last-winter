"""Rooftop / storefront variety props (second batch).

prop_roof_vent, prop_roof_chimney, prop_roof_ac, prop_roof_watertank,
prop_skylight, prop_awning_green.

All are original hand-pixelled sprites built with the shared palette toolkit.
Bottom-centre of each PNG is the base anchor.
"""

from __future__ import annotations

import math

from palette import *
from pixelkit import Canvas, rnd, bayer, add_outline
from iso import snoise, fbm
from propkit import (
    prop, shadow_diamond, shadow_ellipse, box, paint_face, put_face,
    top_uv, snow_top,
)
from walls import _brick_px


# =========================================================================== #
#  ROOF VENT (mushroom stack)
# =========================================================================== #
@prop("prop_roof_vent")
def prop_roof_vent():
    cv = Canvas(64, 40)
    sx, sy, w, d, h = 32, 37, 20, 18, 4
    shadow_diamond(cv, sx, sy + 1, w, d, grow=3.5, dens=0.55, dx=1.0)
    b = box(cv, sx, sy, w, d, h, top=SLATE_2, left=METAL, right=METAL_D, outline=OUTLINE, shadow=False)

    # base plate top: metal diamonds with bolts
    def top_base(x, y, u, v):
        c = SLATE_2 if bayer(x, y, 1, 2) < 0.55 else CONCRETE_D
        if min(u, 1 - u, v, 1 - v) < 0.10:
            c = METAL_D
        elif min(u, 1 - u, v, 1 - v) < 0.17 and bayer(x, y, 2, 1) < 0.5:
            c = METAL
        # bolt heads near the corners
        for (bu, bv) in ((0.16, 0.16), (0.84, 0.16), (0.16, 0.84), (0.84, 0.84)):
            if abs(u - bu) < 0.05 and abs(v - bv) < 0.05:
                c = METAL_HI
        return c

    for y in range(4, 38):
        for x in range(0, 62):
            uv = top_uv(b, x, y)
            if uv and 0 <= uv[0] <= 1 and 0 <= uv[1] <= 1:
                cv.put(x, y, top_base(x, y, uv[0], uv[1]))

    def side(lx, hh):
        c = METAL if bayer(lx, hh, 1, 2) < 0.6 else METAL_D
        if hh == h - 1:
            c = METAL_HI
        if hh == 0:
            c = OUTLINE
        if lx in (2, w - 3) and hh == 2:
            c = METAL_HI
        if (lx < 3 or lx > w - 4) and hh < 3 and rnd(lx, hh, 3301) < 0.5:
            c = RUST_D
        return c

    paint_face(cv, b, "L", side)
    paint_face(cv, b, "R", side, dark=True)

    # snow resting on the base plate (back-left corner and a smaller lump on the right)
    for y in range(4, 38):
        for x in range(0, 62):
            uv = top_uv(b, x, y)
            if not uv or not (0 <= uv[0] <= 1 and 0 <= uv[1] <= 1):
                continue
            n = fbm(x, y, 3311, 5.0, 2)
            if uv[0] + uv[1] * 0.5 < 0.55 and n > 0.42:
                c = SNOW_HI if n > 0.60 else SNOW_MID
                if uv[0] + uv[1] * 0.5 > 0.42 and bayer(x, y, 2, 1) < 0.5:
                    c = SNOW_DIM
                cv.put(x, y, c)

    # ---- stack ----
    cx = 31.0
    rx = 5.2
    cy_top, cy_bot = 19.0, 28.0
    for y in range(12, 33):
        for x in range(23, 40):
            dx = (x + 0.5 - cx) / rx
            if abs(dx) > 1.0:
                continue
            ok = False
            if cy_top <= y <= cy_bot:
                ok = True
            elif y < cy_top:
                ok = dx * dx + ((y + 0.5 - cy_top) / 4.2) ** 2 <= 1.0
            else:
                ok = dx * dx + ((y + 0.5 - cy_bot) / 3.0) ** 2 <= 1.0
            if not ok:
                continue
            c = METAL if dx > -0.3 else METAL_HI
            if dx < -0.62:
                c = METAL_LT
            if dx > 0.4:
                c = METAL_D
            if y % 5 == 0 and abs(dx) < 0.8:
                c = METAL_D
            if y > 22 and rnd(x, y, 3321) < 0.22:
                c = RUST if bayer(x, y, 1, 2) < 0.5 else RUST_D
            cv.put(x, y, c)

    # ---- mushroom cap ----
    for y in range(5, 19):
        for x in range(16, 47):
            dx = (x + 0.5 - cx) / 12.2
            dy = (y + 0.5 - 14.0) / 6.2
            if dx * dx + dy * dy <= 1.0 and y <= 15:
                c = METAL_HI if dx < -0.1 else (METAL if dx < 0.45 else METAL_D)
                if dx < -0.55:
                    c = METAL_LT
                if y >= 13:
                    c = METAL_D
                if y == 15:
                    c = OUTLINE if bayer(x, y, 1, 1) < 0.5 else METAL_D
                cv.put(x, y, c)
    # underside lip
    for x in range(21, 43):
        cv.put(x, 16, METAL_D if bayer(x, 16, 1, 2) < 0.7 else OUTLINE)

    # snow cap on the mushroom
    for y in range(3, 15):
        for x in range(18, 45):
            dx = (x + 0.5 - cx) / 11.0
            dy = (y + 0.5 - 12.2) / 5.0
            if dx * dx + dy * dy <= 1.0 and y <= 13:
                c = SNOW_MID if y < 11 else SNOW_DIM
                if y < 8 and bayer(x, y, 2, 1) < 0.5:
                    c = SNOW_HI
                if dx > 0.45 and y > 9:
                    c = SNOW_DIM if bayer(x, y, 1, 2) < 0.7 else SNOW_MID
                cv.put(x, y, c)
    # icicle drips on the cap rim
    for (x, y, c) in [(22, 17, ICE_HI), (22, 18, GLASS_HI), (39, 17, ICE_HI), (21, 16, SNOW_MID), (40, 16, SNOW_MID)]:
        cv.put(x, y, c)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# =========================================================================== #
#  ROOF CHIMNEY
# =========================================================================== #
@prop("prop_roof_chimney")
def prop_roof_chimney():
    cv = Canvas(48, 80)
    sx, sy, w, d, h = 24, 77, 18, 16, 40
    shadow_diamond(cv, sx, sy + 1, w, d, grow=3.0, dens=0.55, dx=1.0)
    b = box(cv, sx, sy, w, d, h, top=RUST_D, left=RUST, right=RUST_D, outline=None, shadow=False)

    def brick_fn(lx, hh):
        c = _brick_px(lx, hh, 3401)
        # soot under the stone cap
        if hh > h - 9 and bayer(lx, hh, 1, 2) < 0.45:
            c = darken(c)
        if hh < 4 and bayer(lx, hh, 2, 1) < 0.42:
            c = darken(c)
        # snow drift at the foot of the stack
        sn = snoise(lx * 0.55 + 1.0, 2.0, 3403, 5.0)
        drift = 1 + int(max(0.0, sn - 0.30) * 6.0)
        if hh < drift:
            c = SNOW_MID if hh < drift - 1 else SNOW_DIM
        return c

    paint_face(cv, b, "L", brick_fn)
    paint_face(cv, b, "R", brick_fn, dark=True)
    # silhouette lines for the shaft
    cv.line(b["W"][0], b["W"][1], b["S"][0], b["S"][1], OUTLINE)
    cv.line(b["S"][0], b["S"][1], b["E"][0], b["E"][1], OUTLINE)
    cv.line(b["Wt"][0], b["Wt"][1], b["St"][0], b["St"][1], OUTLINE)
    cv.line(b["St"][0], b["St"][1], b["Et"][0], b["Et"][1], OUTLINE)
    cv.line(b["Nt"][0], b["Nt"][1], b["Et"][0], b["Et"][1], OUTLINE)
    cv.line(b["Wt"][0], b["Wt"][1], b["Nt"][0], b["Nt"][1], OUTLINE)
    cv.line(b["W"][0], b["W"][1], b["Wt"][0], b["Wt"][1], OUTLINE)
    cv.line(b["E"][0], b["E"][1], b["Et"][0], b["Et"][1], OUTLINE)

    # icicles under the cap
    for lx in (4, 8, 13, 16):
        put_face(cv, b, "L", lx, h - 1, ICE_HI)
        put_face(cv, b, "L", lx, h - 2, GLASS_HI)
    for lx in (3, 7, 12):
        put_face(cv, b, "R", lx, h - 1, ICE_HI)
        put_face(cv, b, "R", lx, h - 2, GLASS_HI)

    # ---- stone cap ----
    Nt, Wt, Et = b["Nt"], b["Wt"], b["Et"]
    cen = (Nt[0] + 0.5 * (Wt[0] - Nt[0]) + 0.5 * (Et[0] - Nt[0]),
           Nt[1] + 0.5 * (Wt[1] - Nt[1]) + 0.5 * (Et[1] - Nt[1]))
    wc, dc, hc = 22, 20, 5
    Sc = (cen[0] + (wc - dc) / 2.0, cen[1] + (wc + dc) / 4.0)
    cap = box(cv, int(round(Sc[0])), int(round(Sc[1])), wc, dc, hc, top=CONCRETE, left=CONCRETE,
              right=CONCRETE_D, outline=OUTLINE, shadow=False)

    def cap_side(lx, hh):
        c = CONCRETE if bayer(lx, hh, 1, 2) < 0.55 else CONCRETE_HI
        if hh == hc - 1:
            c = CONCRETE_HI
        if hh == 0:
            c = SLATE_2
        if rnd(lx, hh, 3411) > 0.93:
            c = CONCRETE_D
        if hh < 2 and rnd(lx, hh, 3413) < 0.3:
            c = SNOW_DIM
        return c

    paint_face(cv, cap, "L", cap_side)
    paint_face(cv, cap, "R", cap_side, dark=True)

    def cap_top(x, y, u, v):
        c = CONCRETE if bayer(x, y, 1, 2) < 0.5 else CONCRETE_HI
        if fbm(x, y, 3417, 5.0, 2) > 0.62:
            c = CONCRETE_D
        return c

    snow_top(cv, cap, 3419, cover=0.78, snow_shift=0.0, base_show=cap_top)
    # snow lip spilling over the cap's lower edges
    for x in range(2, 46):
        if rnd(x, 3, 3421) < 0.5:
            for y in range(8, 40):
                c = cv.get(x, y)
                if c[:3] == SNOW_DIM[:3] or c[:3] == SNOW_MID[:3] or c[:3] == SNOW_HI[:3]:
                    if cv.get(x, y + 1)[3] == 0:
                        cv.put(x, y + 1, SNOW_DIM)
                    break
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# =========================================================================== #
#  ROOF AC CONDENSER
# =========================================================================== #
@prop("prop_roof_ac")
def prop_roof_ac():
    cv = Canvas(64, 44)
    sx, sy, w, d, h = 32, 43, 26, 24, 15
    shadow_diamond(cv, sx, sy, w, d, grow=3.2, dens=0.55, dx=1.0)
    b = box(cv, sx, sy, w, d, h, top=CONCRETE_HI, left=CONCRETE_HI, right=CONCRETE, outline=OUTLINE, shadow=False)

    # ---- faces: painted off-white casing, vent louvres, rust ----
    def face_side(lx, hh, width, seed):
        c = CONCRETE_HI if bayer(lx, hh, seed, 2) < 0.6 else CONCRETE
        if hh == h - 1:
            c = CONCRETE_LT
        if lx == 0 or hh == 0:
            c = OUTLINE if not (hh == 0 and 0 < lx < width - 1) else SLATE_2
        # louvre groups
        for (a, b_) in ((4, 10), (16, 22)) if width > 24 else ((3, 9), (14, 20)):
            if a <= lx <= b_ and 3 <= hh <= 11 and width - a > 2:
                if hh in (5, 7, 9, 11):
                    c = CONCRETE_D if bayer(lx, hh, 1, 2) < 0.75 else SLATE_2
                else:
                    c = CONCRETE_LT if bayer(lx, hh, 2, 1) < 0.6 else CONCRETE_HI
        # rivets in corners
        if (lx in (2, width - 3) and hh in (h - 3, 2)) or (lx == 2 and hh == 2):
            c = METAL_HI if bayer(lx, hh, 3, 1) < 0.5 else METAL_D
        # service label
        if width > 24 and 12 <= lx <= 18 and hh in (12, 13):
            c = METAL_D if hh == 12 else PLASTER
        # rust creeping from the bottom corners
        if hh < 4 and (lx < 4 or lx > width - 5) and rnd(lx, hh, seed + 5) < 0.4:
            c = RUST_D if bayer(lx, hh, 2, 1) < 0.6 else RUST
        if hh < 2 and bayer(lx, hh, 1, 2) < 0.35:
            c = SLATE_2
        return c

    paint_face(cv, b, "L", lambda lx, hh: face_side(lx, hh, 26, 3501))
    paint_face(cv, b, "R", lambda lx, hh: face_side(lx, hh, 24, 3503), dark=True)

    # ---- top: fan grille ----
    cx, cy = 31.0, 15.5
    for y in range(4, 28):
        for x in range(14, 49):
            uv = top_uv(b, x, y)
            if not uv or not (0 <= uv[0] <= 1 and 0 <= uv[1] <= 1):
                continue
            c = CONCRETE_HI if bayer(x, y, 1, 2) < 0.55 else CONCRETE
            if min(uv[0], 1 - uv[0], uv[1], 1 - uv[1]) < 0.07:
                c = CONCRETE_LT if (uv[0] < 0.07 or uv[1] < 0.07) else CONCRETE_D
            # fan shroud
            dd = ((x + 0.5 - cx) / 9.6) ** 2 + ((y + 0.5 - cy) / 4.9) ** 2
            if dd <= 1.0:
                c = OUTLINE if dd > 0.86 else (METAL_D if dd > 0.72 else SLATE_0)
            # fan blades
            for k in range(5):
                ang = k * 2 * math.pi / 5 + 0.35
                x0, y0 = cx + math.cos(ang) * 1.8, cy + math.sin(ang) * 0.9
                x1, y1 = cx + math.cos(ang) * 7.3, cy + math.sin(ang) * 3.6
                steps = 8
                for s in range(steps + 1):
                    bx = x0 + (x1 - x0) * s / steps
                    by = y0 + (y1 - y0) * s / steps
                    if abs(x + 0.5 - bx) < 0.9 and abs(y + 0.5 - by) < 0.7 and dd <= 0.60:
                        c = METAL_HI if k % 2 == 0 else METAL
            # hub
            if ((x + 0.5 - cx) / 2.6) ** 2 + ((y + 0.5 - cy) / 1.4) ** 2 <= 1.0:
                c = METAL_LT if (x + 0.5 - cx) < 0.4 else METAL
                if ((x + 0.5 - cx) / 0.9) ** 2 + ((y + 0.5 - cy) / 0.6) ** 2 <= 1.0:
                    c = OUTLINE
            # rim highlight upper-left
            if 0.84 <= dd <= 1.0 and x < cx and y < cy:
                c = METAL_HI
            cv.put(x, y, c)

    # snow on the back-left of the top and one front corner
    for y in range(3, 29):
        for x in range(2, 60):
            uv = top_uv(b, x, y)
            if not uv or not (0 <= uv[0] <= 1 and 0 <= uv[1] <= 1):
                continue
            n = fbm(x, y, 3511, 5.0, 2)
            if (uv[0] + uv[1] * 0.35 < 0.42 and n > 0.40) or (uv[1] > 0.78 and uv[0] > 0.4 and n > 0.5):
                c = SNOW_HI if n > 0.58 else SNOW_MID
                if bayer(x, y, 2, 1) < 0.35:
                    c = SNOW_DIM
                cv.put(x, y, c)
    # snow lump packed against the lower-left corner of the casing
    for (x, y, c) in [(5, 28, SNOW_DIM), (6, 29, SNOW_HI), (7, 29, SNOW_MID), (8, 30, SNOW_MID),
                      (9, 30, SNOW_DIM), (10, 31, SNOW_MID), (4, 27, SNOW_DIM), (6, 30, SNOW_DIM)]:
        cv.put(x, y, c)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# =========================================================================== #
#  ROOF WATER TANK
# =========================================================================== #
@prop("prop_roof_watertank")
def prop_roof_watertank():
    cv = Canvas(72, 96)
    shadow_ellipse(cv, 38, 91.0, 28.0, 4.4, dens=0.55)
    # platform footprint (square 30 x 30) at S=(36,79); legs drop 12 px to the ground
    sx, sy, w, d, ph = 36, 79, 30, 30, 4
    # ---- legs + cross braces ----
    for (px, y0, y1) in [(6, 64, 77), (36, 79, 92), (66, 64, 77)]:
        for y in range(y0, y1 + 1):
            c = WOOD if (y % 7) else WOOD_D
            cv.put(px, y, WOOD_HI if y < y1 - 2 else WOOD)
            cv.put(px + 1, y, c)
            cv.put(px + 2, y, WOOD_D)
            if y > y1 - 4 and rnd(px, y, 3601) < 0.3:
                cv.put(px + 1, y, RUST_D)
    for (x0, y0, x1, y1) in [(9, 66, 34, 83), (63, 66, 38, 83)]:
        cv.line(x0, y0, x1, y1, WOOD_D)
        cv.line(x0, y0 - 1, x1, y1 - 1, WOOD)
        cv.line(x0 + 2, y0, x1 + 2, y1, WOOD_D)
    # ---- platform ----
    b = box(cv, sx, sy, w, d, ph, top=WOOD_D, left=WOOD, right=WOOD_D, outline=OUTLINE, shadow=False)

    def platform_side(lx, hh):
        c = WOOD if hh > 0 else WOOD_D
        if hh == ph - 1:
            c = WOOD_HI
        if lx % 9 == 0:
            c = WOOD_D
        if hh < 2 and rnd(lx, hh, 3603) < 0.3:
            c = WOOD_D
        return c

    paint_face(cv, b, "L", platform_side)
    paint_face(cv, b, "R", platform_side, dark=True)
    # platform top planks
    for y in range(40, 80):
        for x in range(0, 72):
            uv = top_uv(b, x, y)
            if not uv or not (0 <= uv[0] <= 1 and 0 <= uv[1] <= 1):
                continue
            plank = int(uv[0] * 9.0)
            fr = (uv[0] * 9.0) % 1.0
            c = WOOD if plank % 2 == 0 else WOOD_HI
            if fr < 0.14:
                c = WOOD_D if bayer(x, y, 1, 2) < 0.7 else OUTLINE
            if rnd(x, y, 3605) > 0.93:
                c = WOOD_D
            cv.put(x, y, c)

    # ---- tank: wooden staves, steel hoops, conical roof ----
    cx = 36.0
    rx = 14.5
    cy_top, cy_bot = 26.0, 60.0
    ry = 5.5
    for y in range(20, 67):
        for x in range(20, 53):
            dx = (x + 0.5 - cx) / rx
            if abs(dx) > 1.0:
                continue
            if cy_top <= y <= cy_bot:
                ok = True
            elif y < cy_top:
                ok = dx * dx + ((y + 0.5 - cy_top) / ry) ** 2 <= 1.0
            else:
                ok = dx * dx + ((y + 0.5 - cy_bot) / ry) ** 2 <= 1.0
            if not ok:
                continue
            stave_f = (dx + 1.0) * 4.5
            stave = int(stave_f)
            fr = stave_f - stave
            c = WOOD_HI if stave % 2 == 0 else WOOD
            if fr < 0.10:
                c = WOOD_D
            # cylinder lighting: bright toward the left, dark on the right
            if dx < -0.30:
                c = lighten(c) if stave % 2 == 0 else WOOD_HI
            if dx < -0.62:
                c = lighten(c) if bayer(x, y, 1, 2) < 0.55 else c
            if dx > 0.30:
                c = darken(c)
            if dx > 0.68:
                c = WOOD_D
            # wood grain streaks
            if snoise(x * 0.8, y * 0.22 + stave, 3607, 2.5) > 0.66 and bayer(x, y, 2, 1) < 0.5:
                c = darken(c)
            # hoops
            if y in (32, 33, 34, 45, 46, 47, 57, 58):
                if y in (32, 45, 57):
                    c = METAL_HI if dx < 0.2 else METAL
                elif y in (34, 47, 58):
                    c = METAL_D if dx > -0.2 else METAL
                else:
                    c = METAL if dx < 0.35 else METAL_D
                if y == 33 and abs(stave_f % 1.0 - 0.5) < 0.12:
                    c = METAL_D  # rivets / bolts on the hoops
            # rust weeping under the hoops
            if y in (35, 36, 48, 49) and bayer(x, y, 3609, 2) < 0.28 and abs(dx) < 0.9:
                c = RUST_D if bayer(x, y, 1, 3) < 0.6 else RUST
            # darker underside
            if y > cy_bot:
                c = WOOD_D if dx < 0.3 else OUTLINE
            cv.put(x, y, c)

    # ---- conical roof with snow ----
    for y in range(6, 33):
        for x in range(16, 57):
            dx = (x + 0.5 - cx)
            if y <= 26:
                t = (y + 0.5 - 9.0) / (26.0 - 9.0)
                if t < 0:
                    continue
                half = 16.8 * (t ** 0.92)
            else:
                # underside / eave of the roof as an ellipse band
                dy = (y + 0.5 - 26.0) / 6.4
                if abs(dx) > 16.8 * math.sqrt(max(0.0, 1 - dy * dy)):
                    continue
                half = 0.0
            if y <= 26 and abs(dx) > half:
                continue
            if y > 26:
                # eave underside
                c = WOOD_D if dx < 2 else OUTLINE
                if y == 27 and bayer(x, y, 1, 2) < 0.6:
                    c = WOOD
                cv.put(x, y, c)
                continue
            nx = dx / 16.8
            c = WOOD if nx < 0.25 else WOOD_D
            if nx < -0.2:
                c = WOOD_HI if bayer(x, y, 1, 2) < 0.65 else WOOD
            if nx < -0.55:
                c = lighten(c) if bayer(x, y, 2, 1) < 0.6 else c
            if nx > 0.55:
                c = WOOD_D if bayer(x, y, 1, 3) < 0.6 else OUTLINE
            # shingle rings
            if y in (15, 16, 21, 22):
                c = WOOD_D if bayer(x, y, 2, 2) < 0.65 else c
            # snow: crown and upper-left
            n = fbm(x, y, 3611, 5.5, 2)
            snow_line = 22.0 - 0.5 * nx
            if y + (n - 0.5) * 5.0 < snow_line and (nx < 0.45 or n > 0.48):
                c = SNOW_HI if y < 12 else SNOW_MID
                if nx > 0.2 and y > 17 and bayer(x, y, 1, 2) < 0.6:
                    c = SNOW_DIM
                if y > 19 and bayer(x, y, 2, 1) < 0.45:
                    c = SNOW_DIM
            cv.put(x, y, c)
    # apex finial
    for (x, y, c) in [(35, 6, METAL_HI), (36, 6, METAL), (35, 7, METAL), (36, 7, METAL_D), (36, 5, METAL),
                     (35, 5, SNOW_HI), (36, 4, SNOW_MID)]:
        cv.put(x, y, c)

    # ---- icicles under the platform edges ----
    for (x, ln) in [(10, 2), (14, 3), (19, 1), (24, 3), (29, 2), (41, 2), (46, 3), (51, 1), (56, 3), (61, 2)]:
        # bottom edge of the platform at this column
        if x <= 36:
            y_edge = 79 - (36 - x) // 2
        else:
            y_edge = 79 - (x - 36) // 2
        for k in range(ln):
            c = ICE_HI if k == 0 else GLASS_HI
            if cv.get(x, y_edge + 1 + k)[3] == 0:
                cv.put(x, y_edge + 1 + k, c)
    # snow lumps on the platform corners / visible top edges
    for (x, y, c) in [(4, 63, SNOW_MID), (5, 62, SNOW_HI), (6, 62, SNOW_MID), (7, 66, SNOW_DIM), (8, 65, SNOW_MID),
                      (64, 62, SNOW_MID), (65, 61, SNOW_HI), (66, 63, SNOW_DIM), (62, 64, SNOW_MID),
                      (34, 76, SNOW_MID), (35, 75, SNOW_HI), (37, 76, SNOW_MID), (38, 77, SNOW_DIM)]:
        cv.put(x, y, c)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# =========================================================================== #
#  SKYLIGHT
# =========================================================================== #
@prop("prop_skylight")
def prop_skylight():
    cv = Canvas(64, 32)
    sx, sy, w, d, h = 32, 31, 28, 20, 5
    shadow_diamond(cv, sx, sy, w, d, grow=2.6, dens=0.5, dx=1.0)
    b = box(cv, sx, sy, w, d, h, top=SLATE_2, left=SLATE_2, right=SLATE_1, outline=None, shadow=False)

    # frame faces: metal curb + thin glass edge, snow at the base corners
    def curb(lx, hh, width, seed):
        c = METAL if hh < 2 else METAL_D
        if hh == 0:
            c = OUTLINE if bayer(lx, hh, 1, 2) < 0.6 else METAL_D
        elif hh == 1:
            c = METAL if bayer(lx, hh, 2, 1) < 0.55 else METAL_D
        elif hh == 2:
            c = GLASS_D if bayer(lx, hh, 1, 3) < 0.6 else GLASS
        elif hh == 3:
            c = METAL_HI if bayer(lx, hh, 2, 2) < 0.55 else METAL
        else:
            c = METAL_D
        # snow along the bottom edges
        sn = snoise(lx * 0.5 + seed, 2.0, seed + 3, 5.0)
        drift = 1 + int(max(0.0, sn - 0.2) * 4.0)
        if hh < drift:
            c = SNOW_MID if hh < drift - 1 else SNOW_DIM
            if hh == drift - 1 and bayer(lx, hh, 2, 2) < 0.45:
                c = SNOW_HI
        if lx in (0, width - 1):
            c = OUTLINE
        return c

    paint_face(cv, b, "L", lambda lx, hh: curb(lx, hh, 28, 3701))
    paint_face(cv, b, "R", lambda lx, hh: curb(lx, hh, 20, 3703), dark=True)

    # top: framed glass with mullions, cold reflections, a breath of warm interior, corner snow
    for y in range(1, 32):
        for x in range(0, 64):
            uv = top_uv(b, x, y)
            if not uv or not (0 <= uv[0] <= 1 and 0 <= uv[1] <= 1):
                continue
            u, v = uv
            edge = min(u, 1 - u, v, 1 - v)
            if edge < 0.085:
                # frame: lit on the far edges, shaded on the near ones
                if u < 0.085 or v < 0.085:
                    c = METAL_HI if bayer(x, y, 2, 1) < 0.7 else METAL
                else:
                    c = METAL_D if bayer(x, y, 1, 2) < 0.7 else OUTLINE
            elif abs(u - 0.5) < 0.036 or abs(v - 0.5) < 0.036:
                c = METAL_D if bayer(x, y, 1, 3) < 0.65 else METAL
            else:
                # glass
                c = GLASS_D if bayer(x, y, 1, 2) < 0.55 else GLASS
                d = u - v
                if abs(d - 0.16) < 0.055 or abs(d + 0.24) < 0.032:
                    c = GLASS_HI if bayer(x, y, 2, 1) < 0.65 else GLASS
                if abs(d - 0.16) < 0.018:
                    c = ICE_HI if bayer(x, y, 1, 3) < 0.5 else GLASS_HI
                # warm interior glimmer low in the glass
                if 0.22 < u < 0.42 and 0.60 < v < 0.82 and d < -0.14:
                    if rnd(x, y, 3707) > 0.55:
                        c = WARM_D if bayer(x, y, 2, 2) < 0.6 else AMBER_D
            # snow piled along the far (top) edges
            n = fbm(x, y, 3709, 5.0, 2)
            if u + v * 0.45 < 0.34 + (n - 0.5) * 0.22:
                c = SNOW_HI if (u + v * 0.45) < 0.18 else SNOW_MID
                if bayer(x, y, 2, 1) < 0.3:
                    c = SNOW_DIM
            cv.put(x, y, c)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# =========================================================================== #
#  GREEN / CREAM AWNING
# =========================================================================== #
@prop("prop_awning_green")
def prop_awning_green():
    cv = Canvas(80, 52)
    shadow_ellipse(cv, 41, 48, 34, 4.5, dens=0.5, color_a=SLATE_0, color_b=SLATE_1)
    # support posts and brackets
    for px in (8, 71):
        for y in range(28, 49):
            cv.put(px, y, METAL_HI if (y // 9) % 2 == 0 else METAL)
            cv.put(px + 1, y, METAL_D)
            cv.put(px + 2, y, METAL)
        cv.fill_rect(px - 2, 48, px + 4, 49, METAL_D)
    cv.line(8, 34, 17, 22, METAL_D); cv.line(8, 35, 17, 23, METAL)
    cv.line(73, 34, 64, 22, METAL_D); cv.line(73, 35, 64, 23, METAL)

    # dark green / cream striped canopy: top edge y=6 spans x 14..66, bottom y=26 spans x 4..76
    for y in range(6, 27):
        t = (y - 6) / 20.0
        xl = 14 - 10 * t
        xr = 66 + 10 * t
        for x in range(int(math.floor(xl)), int(math.ceil(xr)) + 1):
            if x < xl or x > xr:
                continue
            stripe = ((x - 4) // 9) % 2
            if stripe == 0:
                base, dark, hi = GREEN, GREEN_D, GREEN_HI
            else:
                base, dark, hi = PLASTER, PLASTER_D, SNOW_MID
            c = base if bayer(x, y, 1, 2) < 0.62 else dark
            if y < 9:
                c = hi if bayer(x, y, 2, 1) < 0.6 else base
            elif y > 22:
                c = dark if bayer(x, y, 1, 3) < 0.65 else base
            if (x - 4) % 9 == 0:
                c = dark
            elif (x - 4) % 9 == 1 and y < 22:
                c = lighten(c) if bayer(x, y, 3, 1) < 0.45 else c
            if snoise(x * 0.35, y * 1.6, 3711, 2.5) > 0.64:
                c = dark
            cv.put(x, y, c)

    # scalloped valance
    for x in range(4, 77):
        seg = (x - 4) // 9
        local = (x - 4) % 9
        depth = 3 + (2 if 2 <= local <= 6 else 0) + (1 if local == 4 else 0)
        stripe = seg % 2
        base = GREEN_D if stripe == 0 else PLASTER_D
        for k in range(depth):
            c = base if k < depth - 1 else OUTLINE
            if k == 0 and stripe == 1:
                c = PLASTER
            if k == 0 and stripe == 0:
                c = GREEN
            cv.put(x, 27 + k, c)
        if local in (0, 8):
            cv.put(x, 27, OUTLINE)

    # top shadow edge + snow on the ridge
    for x in range(14, 67):
        cv.put(x, 6, OUTLINE)
        t = 1 + int(rnd(x, 3, 3713) * 3)
        for k in range(t):
            cv.put(x, 5 - k, SNOW_HI if k == t - 1 else SNOW_MID)
    for (ix, ln) in [(10, 2), (24, 3), (38, 2), (52, 3), (66, 2)]:
        for k in range(ln):
            if cv.get(ix, 27 + 5 + k)[3] == 0:
                cv.put(ix, 27 + 5 + k, ICE_HI if k == 0 else GLASS_HI)
    add_outline(cv, OUTLINE, alpha_min=215)
    return cv
