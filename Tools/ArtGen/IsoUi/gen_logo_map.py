#!/usr/bin/env python3
"""gen_logo_map.py — title logo, emblem mark and the aged map sheet.

logo_concrete_winter.png 480x180 : Chinese title 水泥寒冬 (snow-capped worn steel, ink outline, deep shadow),
                                   CONCRETE WINTER subtitle, red 灰港 seal, amber tagline 灰港四十五日.
logo_mark.png 64x64              : mask + fire axe + snow emblem badge.
ui_map_paper.png 640x400         : aged field-map sheet (paper, fold creases, stained deckled edges, ink border,
                                   corner cartouche, red seal, compass rose, scale bar; clean centre for runtime map).
"""

from __future__ import annotations

import math

from PIL import Image, ImageDraw, ImageFilter

from pixel_kit import (
    AMBER, AMBER_DK, AMBER_HI, BRASS_DK, CARD, CARD_DK, CARD_LT, COLD, COLD_DK, COLD_HI, COLD_LT, FIRE,
    GLASS_HI, HAM_LT, INK, INKB, INK0, INK_SOFT, LEATHER, LEATHER_DK, LEATHER_HI, LEATHER_LT, PAPER0, PAPER1, PAPER2,
    PAPER_HI, PAPER_LO, RED, RED_DK, RED_LT, RUST, RUST_DK, SNOW, STEEL0, STEEL1, STEEL2, STEEL3, STEEL_DEEP,
    STEEL_HI, WOOD, WOOD_DK, WOOD_HI, WOOD_LT, canvas, circle, dilate, dither, draw_text, ellipse,
    ellipse_ring, hline, line, outline, poly, put, rand01, rect, register, rivet, solid, stamp_ascii,
    text_layer, text_mask, text_size, vline,
)
from pixel_kit import alpha_mask

T = (0, 0, 0, 0)


# ---------------------------------------------------------------------------
# helpers
# ---------------------------------------------------------------------------


def _paste_shadow(dst, layer, x, y, dx, dy, color):
    m = layer.getchannel("A")
    sh = solid(layer.size, color)
    sh.putalpha(m)
    _alpha_paste(dst, sh, x + dx, y + dy)


def _alpha_paste(dst, src, x, y):
    """alpha_composite with clipping for negative / out-of-bounds destinations."""
    if x < 0:
        src = src.crop((-x, 0, src.width, src.height))
        x = 0
    if y < 0:
        src = src.crop((0, -y, src.width, src.height))
        y = 0
    if x >= dst.width or y >= dst.height or src.width == 0 or src.height == 0:
        return
    if x + src.width > dst.width or y + src.height > dst.height:
        src = src.crop((0, 0, min(src.width, dst.width - x), min(src.height, dst.height - y)))
    dst.alpha_composite(src, (x, y))


def _text_ink(text, scale, char_spacing, which, fill, seed, snow_caps=0, outline_col=INK0, dilate_px=1):
    """Outlined pixel-text layer.  fill = 'metal' | 'pale' | 'amber' | 'red'.

    Returns (layer, base_mask_unscaled) where layer is scaled and includes the outline.
    snow_caps: thickness (final px) of snow caps on the top edge of every glyph column.
    """
    base = text_mask(text, size=12, which=which, char_spacing=char_spacing)
    bw, bh = base.size
    out_base = dilate(base, diag=True) if dilate_px else base
    w2, h2 = bw * scale, bh * scale
    om = out_base.resize((w2, h2), Image.NEAREST)
    gm = base.resize((w2, h2), Image.NEAREST)
    layer = canvas(w2, h2)
    om_px = om.load()
    gm_px = gm.load()
    for y in range(h2):
        t = y / max(1, h2 - 1)
        for x in range(w2):
            if not om_px[x, y]:
                continue
            if not gm_px[x, y]:
                layer.putpixel((x, y), outline_col)
                continue
            if fill == "metal":
                if t < 0.12:
                    col = STEEL_HI
                elif t < 0.30:
                    col = STEEL3 if (x + y) % 7 else STEEL_HI
                elif t < 0.50:
                    col = STEEL3
                elif t < 0.64:
                    col = STEEL2 if (x * 3 + y) % 5 else STEEL3
                elif t < 0.84:
                    col = STEEL2
                else:
                    col = STEEL1 if (x + y) % 5 else STEEL2
                # brushed streaks
                r = rand01(x // 9, y, seed + 3)
                if y % 6 == 2 and r < 0.30:
                    col = STEEL_HI if t < 0.55 else STEEL1
                if y % 8 == 5 and r < 0.22:
                    col = STEEL2 if t < 0.5 else STEEL_DEEP
                if rand01(x // 4, y // 4, seed + 9) < 0.006:
                    col = AMBER_DK
            elif fill == "pale":
                if t < 0.38:
                    col = SNOW if (x + y) % 8 else GLASS_HI
                elif t < 0.60:
                    col = PAPER0 if (x + y) % 3 else SNOW
                elif t < 0.85:
                    col = PAPER1 if (x + y) % 5 else PAPER0
                else:
                    col = STEEL3
                if rand01(x // 5, y // 3, seed + 5) < 0.05:
                    col = STEEL_HI if t < 0.5 else STEEL3
            elif fill == "amber":
                if t < 0.32:
                    col = FIRE if (x + y) % 6 else AMBER_HI
                elif t < 0.62:
                    col = AMBER_HI if (x + y) % 5 else FIRE
                elif t < 0.86:
                    col = AMBER
                else:
                    col = AMBER_DK if (x + y) % 3 else AMBER
            elif fill == "red":
                if t < 0.30:
                    col = RED_LT if (x + y) % 5 else RED
                elif t < 0.7:
                    col = RED
                else:
                    col = RED_DK if (x + y) % 4 else RED
            else:
                col = SNOW
            layer.putpixel((x, y), col)
    # snow caps sitting on the top edge of every glyph column
    if snow_caps > 0:
        for x in range(w2):
            top = None
            for y in range(h2):
                if gm_px[x, y]:
                    top = y
                    break
            if top is None:
                continue
            cap = snow_caps + int(rand01(x // 2, 7, seed + 11) * (snow_caps + 1))
            for k in range(cap):
                yy = top + k
                if yy >= h2 or not gm_px[x, yy]:
                    break
                if k == 0:
                    c = GLASS_HI if (x % 5 in (1, 2)) else SNOW
                elif k == cap - 1:
                    c = COLD_HI if (x + k) % 2 else PAPER0
                else:
                    c = SNOW
                layer.putpixel((x, yy), c)
            yy = top + cap
            if yy < h2 and gm_px[x, yy] and (x + yy) % 2 == 0:
                layer.putpixel((x, yy), STEEL_HI)
    # a few long polish scratches + chips at the final resolution
    for i in range(10):
        sx = int(rand01(i, 1, seed + 31) * w2)
        sy = int(0.2 * h2 + rand01(i, 2, seed + 32) * 0.6 * h2)
        ln = 4 + int(rand01(i, 3, seed + 33) * 14)
        for k in range(ln):
            xx, yy = sx + k, sy
            if 0 <= xx < w2 and 0 <= yy < h2 and gm_px[xx, yy]:
                layer.putpixel((xx, yy), STEEL_DEEP if i % 3 else PAPER_HI)
    return layer, base


# ===========================================================================
# logo_concrete_winter.png 480x180
# ===========================================================================


def _snowflake(img, cx, cy, r, seed=0):
    for k in range(6):
        a = math.radians(60 * k)
        ex, ey = cx + r * math.cos(a), cy + r * math.sin(a)
        line(img, [(cx, cy), (round(ex), round(ey))], SNOW)
        for s in (-1, 1):
            bx, by = cx + 0.55 * r * math.cos(a), cy + 0.55 * r * math.sin(a)
            ba = a + s * math.radians(60)
            line(img, [(round(bx), round(by)), (round(bx + 0.34 * r * math.cos(ba)), round(by + 0.34 * r * math.sin(ba)))], COLD_HI)
    circle(img, cx, cy, 2.2, INK0)
    circle(img, cx, cy, 1.3, AMBER)
    put(img, cx, cy, FIRE)


def _red_seal(chars, scale=2, size=None, seed=0, angle=-4.0):
    """Worn red ink seal (horizontal) containing carved paper-coloured characters."""
    tm = text_mask(chars, size=12, which="zh", scale=scale, char_spacing=1)
    w = size[0] if size else tm.width + 20
    h = size[1] if size else tm.height + 16
    img = canvas(w, h)
    rect(img, 2, 2, w - 3, h - 3, RED)
    # chipped corners / worn outline
    for cx, cy, sx, sy in [(2, 2, 1, 1), (w - 3, 2, -1, 1), (2, h - 3, 1, -1), (w - 3, h - 3, -1, -1)]:
        for i in range(4):
            for j in range(4 - i):
                put(img, cx + sx * i, cy + sy * j, T)
    # uneven raised edge
    for x in range(5, w - 5):
        if rand01(x, 1, seed) < 0.35:
            put(img, x, 2, T)
        if rand01(x, 2, seed) < 0.35:
            put(img, x, h - 3, T)
    for y in range(5, h - 5):
        if rand01(1, y, seed) < 0.35:
            put(img, 2, y, T)
        if rand01(2, y, seed) < 0.35:
            put(img, w - 3, y, T)
    # shading
    for y in range(h):
        for x in range(w):
            if img.getpixel((x, y))[3] == 0:
                continue
            if x + y > w * 0.95 + h * 0.25 and (x + y) % 2 == 0:
                img.putpixel((x, y), RED_DK)
            elif (x - y) < 4 and (x + y) % 3 == 0:
                img.putpixel((x, y), RED_LT)
    # carved inner rule
    for x in range(6, w - 6):
        if x % 5 != 0:
            put(img, x, 6, PAPER1)
            put(img, x, h - 7, PAPER1)
    for y in range(6, h - 6):
        if y % 5 != 0:
            put(img, 6, y, PAPER1)
            put(img, w - 7, y, PAPER1)
    # characters carved out of the red (paper shows through)
    tx = (w - tm.width) // 2
    ty = (h - tm.height) // 2 + 1
    tpx = tm.load()
    for y in range(tm.height):
        for x in range(tm.width):
            if tpx[x, y]:
                X, Y = tx + x, ty + y
                c = PAPER0 if rand01(x // 2, y // 2, seed + 7) > 0.16 else PAPER_HI
                if (X + Y) % 7 == 0 or rand01(x // 3, y // 3, seed + 8) < 0.06:
                    c = RED_DK  # worn away
                put(img, X, Y, c)
    # ink dropout / worn flecks
    for i in range(26):
        x = 3 + int(rand01(i, 5, seed + 21) * (w - 6))
        y = 3 + int(rand01(i, 6, seed + 22) * (h - 6))
        if img.getpixel((x, y))[3] and rand01(i, 7, seed + 23) < 0.6:
            img.putpixel((x, y), T if i % 3 == 0 else PAPER0)
    if angle:
        img = img.rotate(angle, resample=Image.NEAREST, expand=True)
    return img


def logo():
    w, h = 480, 180
    img = canvas(w, h)

    # ---- big Chinese title ----
    title, tbase = _text_ink("水泥寒冬", scale=6, char_spacing=1, which="zh", fill="metal", seed=101,
                             snow_caps=5, outline_col=INK0, dilate_px=1)
    # visual glyph box is 306x66, outline adds 6px on every side
    tx, ty = 48, 20
    _paste_shadow(img, title, tx - 6, ty - 6, 5, 6, STEEL_DEEP)
    _alpha_paste(img, title, tx - 6, ty - 6)

    # ---- red seal 灰港 at the right of the title ----
    seal = _red_seal("灰港", scale=2, size=(70, 46), seed=131, angle=-5.0)
    _alpha_paste(img, seal, 372, 24)

    # ---- English subtitle ----
    sub, sbase = _text_ink("CONCRETE WINTER", scale=2, char_spacing=2, which="latin", fill="pale", seed=111,
                           snow_caps=0, outline_col=INK0, dilate_px=1)
    sx = (w - sub.width) // 2
    sy = 100
    _paste_shadow(img, sub, sx, sy, 2, 2, STEEL_DEEP)
    _alpha_paste(img, sub, sx, sy)

    # ---- thin metal rule with amber diamond above the tagline ----
    ry = 134
    line(img, [(150, ry + 1), (330, ry + 1)], STEEL0)
    line(img, [(150, ry), (330, ry)], STEEL2)
    for x in range(150, 331, 6):
        if x % 12 == 0:
            put(img, x, ry, STEEL3)
    # fade the ends into small ink dots
    for x0, x1 in [(144, 149), (331, 336)]:
        hline(img, x0, x1, ry, STEEL1)
        hline(img, x0, x1, ry + 1, INK0)
    for dx, dy, col in [(0, -3, INK0), (-1, -2, AMBER), (0, -2, AMBER_HI), (1, -2, AMBER), (-2, -1, AMBER_DK),
                        (-1, -1, AMBER_HI), (0, -1, FIRE), (1, -1, AMBER), (2, -1, AMBER_DK), (-2, 0, AMBER),
                        (-1, 0, AMBER_HI), (0, 0, FIRE), (1, 0, AMBER), (2, 0, AMBER_DK), (-2, 1, AMBER),
                        (-1, 1, AMBER_HI), (0, 1, AMBER), (1, 1, AMBER_DK), (2, 1, AMBER_DK), (-1, 2, AMBER),
                        (0, 2, AMBER_DK), (1, 2, AMBER_DK), (0, 3, INK0)]:
        put(img, 240 + dx, ry + dy, col)
    # amber pips at the quarters
    for px in (186, 294):
        for dx, dy, col in [(0, -2, INK0), (-1, -1, AMBER_HI), (0, -1, FIRE), (1, -1, AMBER), (-1, 0, AMBER),
                            (0, 0, FIRE), (1, 0, AMBER_DK), (0, 1, AMBER_DK), (0, 2, INK0)]:
            put(img, px + dx, ry + dy, col)

    # ---- amber tagline ----
    tag, gbase = _text_ink("灰港四十五日", scale=2, char_spacing=1, which="zh", fill="amber", seed=121,
                           snow_caps=0, outline_col=INK0, dilate_px=1)
    gx = (w - tag.width) // 2
    gy = 144
    _paste_shadow(img, tag, gx, gy, 2, 2, STEEL_DEEP)
    _alpha_paste(img, tag, gx, gy)
    # flanking amber diamonds
    for px, py in [(gx - 14, gy + 11), (gx + tag.width + 14, gy + 11)]:
        for dx, dy, col in [(0, -3, INK0), (-1, -2, AMBER_HI), (0, -2, FIRE), (1, -2, AMBER),
                            (-2, -1, INK0), (-1, -1, AMBER_HI), (0, -1, FIRE), (1, -1, AMBER_HI), (2, -1, AMBER_DK),
                            (-2, 0, INK0), (-1, 0, AMBER_HI), (0, 0, FIRE), (1, 0, AMBER), (2, 0, AMBER_DK),
                            (-1, 1, AMBER_HI), (0, 1, AMBER), (1, 1, AMBER_DK), (0, 2, AMBER_DK),
                            (0, 3, INK0), (-1, 2, INK0), (1, 2, INK0), (-1, 0, AMBER_HI)]:
            put(img, px + dx, py + dy, col)

    # ---- snowflakes & drifting snow around the lockup ----
    flake = canvas(40, 40)
    _snowflake(flake, 20, 22, 11)
    flake_out = canvas(40, 40)
    flake_out.alpha_composite(flake)
    outline(flake_out, INK0)
    _alpha_paste(img, flake_out, 2, 14)
    small = canvas(40, 40)
    _snowflake(small, 20, 22, 7)
    small_out = canvas(40, 40)
    small_out.alpha_composite(small)
    outline(small_out, INK0)
    _alpha_paste(img, small_out.resize((28, 28), Image.NEAREST), 444, 88)
    _alpha_paste(img, small_out.resize((22, 22), Image.NEAREST), 10, 146)
    # drifting snow specks (no outline: distance = soft)
    for i in range(46):
        x = 6 + int(rand01(i, 1, 151) * 468)
        y = 4 + int(rand01(i, 2, 152) * 172)
        if img.getpixel((x, y))[3] == 0:
            c = SNOW if i % 3 else (COLD_HI if i % 2 else STEEL3)
            put(img, x, y, c)
            if i % 7 == 0:
                put(img, min(w - 1, x + 1), y, c)
                put(img, min(w - 1, x + 1), min(h - 1, y + 1), COLD_HI)
    return img


# ===========================================================================
# logo_mark.png 64x64
# ===========================================================================


def logo_mark():
    img = canvas(64, 64)
    cx = cy = 32
    # badge disc
    circle(img, cx, cy, 30.5, STEEL1)
    circle(img, cx, cy, 29.2, STEEL2)
    circle(img, cx, cy, 27.4, STEEL0)
    circle(img, cx, cy, 25.6, STEEL_DEEP)
    # rim lighting and dither
    for y in range(64):
        for x in range(64):
            if img.getpixel((x, y))[3] == 0:
                continue
            d = math.hypot(x - cx, y - cy)
            if d > 26.5 and (x + y) % 2 == 0:
                if x + y < 64:
                    img.putpixel((x, y), STEEL3 if d > 28.2 else STEEL2)
                else:
                    img.putpixel((x, y), STEEL1 if d > 27.5 else STEEL0)
    # rim rivets
    for ang in (45, 135, 225, 315):
        a = math.radians(ang)
        rivet(img, int(round(cx + 27.2 * math.cos(a))), int(round(cy + 27.2 * math.sin(a))), ring=INK0)
    # ---- axe (drawn behind the mask, inside the disc) ----
    axe = canvas(64, 64)
    line(axe, [(14, 57), (35, 16)], WOOD_DK, width=7)
    line(axe, [(14, 57), (35, 17)], WOOD, width=5)
    line(axe, [(12, 55), (33, 16)], WOOD_LT, width=2)
    line(axe, [(11, 53), (30, 20)], WOOD_HI, width=1)
    for y0 in (42, 47, 52):
        x = 14 + (57 - y0) * 21 / 41
        line(axe, [(x - 3.5, y0 + 0.7), (x + 3.5, y0 + 0.1)], LEATHER_DK, width=2)
        line(axe, [(x - 3.5, y0 - 0.3), (x + 3.5, y0 - 1.0)], LEATHER_LT, width=1)
    # red head
    poly(axe, [(33, 18), (43, 14), (45, 18), (45, 26), (41, 31), (33, 27), (31, 23)], RED)
    for y in range(64):
        for x in range(64):
            if axe.getpixel((x, y))[3] and axe.getpixel((x, y)) == RED and (x >= 38 or y >= 25) and (x + y) % 2 == 0:
                axe.putpixel((x, y), RED_DK)
    line(axe, [(33, 18), (43, 14)], RED_LT, width=2)
    for p in [(34, 19), (35, 18), (36, 17), (37, 17)]:
        put(axe, p[0], p[1], HAM_LT)
    put(axe, 34, 20, RED_LT)
    for p in [(37, 24), (38, 25), (41, 21), (36, 27)]:
        put(axe, p[0], p[1], STEEL2)
    # ink seam + steel cutting blade (now fully inside the badge)
    line(axe, [(44, 12), (46, 18), (46, 26), (42, 31)], INK0, width=2)
    poly(axe, [(46, 12), (50, 15), (52, 21), (50, 27), (46, 31), (47, 25), (48, 21), (48, 17), (46, 15)], STEEL3)
    poly(axe, [(48, 15), (50, 17), (51, 21), (50, 26), (48, 28), (48, 22), (49, 18)], STEEL2)
    line(axe, [(46, 12), (50, 15), (52, 21), (50, 27), (46, 31)], SNOW)
    put(axe, 50, 16, GLASS_HI)
    put(axe, 51, 21, GLASS_HI)
    put(axe, 49, 26, COLD_HI)
    put(axe, 47, 29, COLD_HI)
    # snow on the axe head
    for p in [(36, 15), (37, 14), (38, 14), (39, 15), (41, 12), (42, 12), (43, 13), (43, 11), (44, 11), (45, 12)]:
        put(axe, p[0], p[1], SNOW)
    put(axe, 37, 14, GLASS_HI)
    put(axe, 42, 12, GLASS_HI)
    put(axe, 44, 11, GLASS_HI)
    # clip to the inner disc
    for y in range(64):
        for x in range(64):
            if axe.getpixel((x, y))[3] and math.hypot(x - cx, y - cy) > 26.4:
                axe.putpixel((x, y), T)
    outline(axe, INK0)
    img.alpha_composite(axe)

    # ---- white clown mask ----
    mask = canvas(64, 64)
    ellipse(mask, 29, 31, 12, 11.5, SNOW)
    poly(mask, [(17, 31), (41, 31), (40, 37), (37, 44), (33, 49), (29, 51), (25, 49), (21, 44), (18, 37)], SNOW)
    for y in range(64):
        for x in range(64):
            p = mask.getpixel((x, y))
            if p[3] and p == SNOW:
                if x >= 35 and (x + y) % 2 == 0:
                    mask.putpixel((x, y), STEEL3)
                elif x >= 38 and (x + y) % 2 == 1:
                    mask.putpixel((x, y), STEEL2)
                elif y >= 45 and (x + y) % 2 == 0:
                    mask.putpixel((x, y), STEEL3)
                elif x <= 21 and y <= 28 and (x + y) % 2 == 0:
                    mask.putpixel((x, y), PAPER_HI)
    for p in [(20, 25), (21, 23), (22, 21), (24, 20), (25, 19), (19, 28)]:
        put(mask, p[0], p[1], GLASS_HI)
    # forehead mark
    for dx, dy, c in [(0, -2, RED), (-1, -1, RED), (0, -1, RED), (1, -1, RED), (-1, 0, RED), (0, 0, RED_LT),
                      (1, 0, RED), (0, 1, RED_DK)]:
        put(mask, 29 + dx, 26 + dy, c)
    # cracks
    for pts, c in [([(33, 20), (33, 23), (32, 25), (33, 28)], STEEL2), ([(19, 37), (21, 39), (22, 42)], STEEL2),
                   ([(36, 38), (38, 40), (38, 43)], STEEL2)]:
        line(mask, pts, c)
    put(mask, 32, 25, STEEL_HI)
    put(mask, 21, 39, STEEL_HI)
    # eyes
    ellipse(mask, 24, 32, 2.7, 2.9, INK0)
    ellipse(mask, 34, 32, 2.7, 2.9, INK0)
    put(mask, 23, 30, STEEL1)
    put(mask, 33, 30, STEEL1)
    put(mask, 23, 31, GLASS_HI)
    put(mask, 33, 31, GLASS_HI)
    # blue tear
    for p in [(23, 36), (23, 37), (22, 37), (22, 38)]:
        put(mask, p[0], p[1], COLD_LT)
    put(mask, 23, 36, COLD_HI)
    # nose
    circle(mask, 29, 37, 4.4, INK0)
    circle(mask, 29, 37, 3.4, RED)
    put(mask, 27, 35, AMBER_HI)
    put(mask, 28, 35, FIRE)
    put(mask, 27, 36, AMBER_HI)
    put(mask, 31, 39, RED_DK)
    put(mask, 30, 35, RED_LT)
    # grin
    for x in range(19, 40):
        t = (x - 19) / 20.0
        y = 42 + int(round(3.6 * math.sin(math.pi * t)))
        put(mask, x, y, RED)
        put(mask, x, y + 1, RED_DK)
    for p in [(22, 44), (26, 44), (31, 44), (35, 44)]:
        put(mask, p[0], p[1], PAPER_HI)
    # chip top-right
    for p in [(38, 24), (39, 25), (38, 25), (39, 24)]:
        put(mask, p[0], p[1], T)
    put(mask, 37, 23, STEEL3)
    outline(mask, INK0)
    img.alpha_composite(mask)

    # ---- snow cap on the badge top + small snowflake ----
    cap = canvas(64, 64)
    ellipse(cap, 26, 5, 9, 3.2, SNOW)
    ellipse(cap, 36, 6, 7, 2.6, SNOW)
    ellipse(cap, 17, 7, 3, 2, SNOW)
    _clip_disc(cap, cx, cy, 31.5)
    outline(cap, INK0)
    for y in range(64):
        for x in range(64):
            if cap.getpixel((x, y))[3] and cap.getpixel((x, y)) == SNOW and y >= 6 and (x + y) % 2 == 0:
                cap.putpixel((x, y), COLD_HI)
    for p in [(20, 4), (21, 3), (22, 3), (26, 2), (27, 2), (28, 3)]:
        put(cap, p[0], p[1], GLASS_HI)
    outline(cap, INK0)
    img.alpha_composite(cap)
    fl = canvas(64, 64)
    _snowflake(fl, 10, 50, 6.5)
    fl2 = canvas(64, 64)
    fl2.alpha_composite(fl)
    outline(fl2, INK0)
    img.alpha_composite(fl2)
    # snowflakes at the top-right
    fl3 = canvas(64, 64)
    _snowflake(fl3, 54, 10, 4.5)
    fl4 = canvas(64, 64)
    fl4.alpha_composite(fl3)
    outline(fl4, INK0)
    img.alpha_composite(fl4)
    # final ink outline of the disc + a few snow specks
    outline(img, INK0)
    for x, y in [(6, 22), (58, 32), (20, 58)]:
        if img.getpixel((x, y))[3] == 0:
            put(img, x, y, SNOW)
    return img


def _clip_disc(layer, cx, cy, r):
    for y in range(layer.height):
        for x in range(layer.width):
            if layer.getpixel((x, y))[3] and math.hypot(x - cx, y - cy) > r:
                layer.putpixel((x, y), T)


# ===========================================================================
# ui_map_paper.png 640x400
# ===========================================================================


def _hand_line(img, horizontal, fixed, start, end, color, seed=0, wobble=1, gap=0.06, thick=1):
    off = 0
    for t in range(start, end + 1):
        if t % 5 == 0:
            if rand01(t // 5, fixed, seed + 50) < 0.38:
                off = 1 if rand01(t // 5, fixed, seed + 51) < 0.5 else 0
        if rand01(t, fixed, seed) < gap:
            continue
        pos = fixed + min(off, wobble)
        for k in range(thick):
            if horizontal:
                put(img, t, pos + k, color)
            else:
                put(img, pos + k, t, color)


def _map_mask(w=640, h=400, seed=9):
    mask = Image.new("L", (w, h), 0)
    m = mask.load()
    for y in range(3, h - 3):
        for x in range(3, w - 3):
            m[x, y] = 255
    # slightly cut corners
    for cx, cy, sx, sy in [(3, 3, 1, 1), (w - 4, 3, -1, 1), (3, h - 4, 1, -1), (w - 4, h - 4, -1, -1)]:
        for i in range(4):
            for j in range(4 - i):
                m[cx + sx * i, cy + sy * j] = 0
    # torn notches on all four edges
    for x in range(8, w - 8):
        if rand01(x, 11, seed) < 0.16:
            m[x, 3] = 0
        if rand01(x, 11, seed + 1) < 0.06:
            m[x, 4] = 0
        if rand01(x, 12, seed) < 0.16:
            m[x, h - 4] = 0
        if rand01(x, 12, seed + 1) < 0.06:
            m[x, h - 5] = 0
    for y in range(8, h - 8):
        if rand01(21, y, seed) < 0.16:
            m[3, y] = 0
        if rand01(21, y, seed + 1) < 0.06:
            m[4, y] = 0
        if rand01(22, y, seed) < 0.16:
            m[w - 4, y] = 0
        if rand01(22, y, seed + 1) < 0.06:
            m[w - 5, y] = 0
    # protruding fibres
    for x in range(10, w - 10, 17):
        if rand01(x, 31, seed) < 0.55:
            m[x, 2] = 255
        if rand01(x, 32, seed) < 0.5:
            m[min(w - 1, x + 3), 1] = 255
    for y in range(10, h - 10, 19):
        if rand01(33, y, seed) < 0.5:
            m[2, y] = 255
        if rand01(34, y, seed) < 0.5:
            m[w - 1, y] = 255
    # a bigger tear on the bottom edge
    for x in range(263, 286):
        if m[x, h - 4]:
            m[x, h - 4] = 0
        if 268 <= x <= 279:
            m[x, h - 5] = 0
        if 272 <= x <= 275:
            m[x, h - 6] = 0
    return mask


def _big_stain(img, cx, cy, rx, ry, colors, dens, seed, phase=0):
    for y in range(max(0, int(cy - ry)), min(img.height, int(cy + ry) + 1)):
        for x in range(max(0, int(cx - rx)), min(img.width, int(cx + rx) + 1)):
            if img.getpixel((x, y))[3] == 0:
                continue
            d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
            if d > 1:
                continue
            p = dens * (1.0 - d * 0.85)
            if (x + y + phase) % 2 != 0 and rand01(x // 2, y // 2, seed + 3) > p * 0.8:
                continue
            if rand01(x // 2, y // 2, seed) < p:
                c = colors[int(rand01(x // 3, y // 3, seed + 5) * len(colors)) % len(colors)]
                img.putpixel((x, y), c)


def _compass_rose(img, cx, cy, r=27):
    # outer ink ring + steel ring
    circle(img, cx, cy, r, INKB)
    circle(img, cx, cy, r - 1, STEEL2)
    ellipse_ring(img, cx, cy, r - 1, r - 1, 2, INKB)
    # dial
    circle(img, cx, cy, r - 4, PAPER1)
    circle(img, cx, cy, r - 5, PAPER0)
    # rim highlights / shadows
    for deg in range(0, 360, 3):
        t = math.radians(deg)
        for rr in (r - 1.5, r - 2.5):
            x = int(round(cx + rr * math.cos(t)))
            y = int(round(cy + rr * math.sin(t)))
            if 180 <= deg <= 300:
                put(img, x, y, STEEL3)
            elif deg <= 45 or deg >= 315:
                put(img, x, y, STEEL3 if deg >= 315 else STEEL0)
            elif 45 < deg < 135:
                put(img, x, y, STEEL1)
            else:
                put(img, x, y, STEEL2)
    # 8 tick marks
    for k in range(8):
        t = math.radians(45 * k)
        for rr in (r - 4.5, r - 6.0):
            x = int(round(cx + rr * math.cos(t)))
            y = int(round(cy + rr * math.sin(t)))
            put(img, x, y, INKB)
    # inner ink ring
    ellipse_ring(img, cx, cy, 12, 12, 1, INK_SOFT)
    # E-W steel needle
    poly(img, [(cx - r + 6, cy), (cx, cy - 2.4), (cx + r - 6, cy), (cx, cy + 2.4)], STEEL2)
    line(img, [(cx - r + 6, cy), (cx, cy - 2)], STEEL3)
    line(img, [(cx, cy + 2), (cx + r - 6, cy)], STEEL1)
    poly(img, [(cx, cy - 2), (cx - 5, cy), (cx, cy)], STEEL_HI)
    # N-S red needle
    poly(img, [(cx, cy - r + 6), (cx + 3.2, cy), (cx, cy + r - 6), (cx - 3.2, cy)], RED)
    line(img, [(cx, cy - r + 6), (cx - 3, cy)], RED_LT)
    line(img, [(cx, cy + r - 6), (cx + 3, cy)], RED_DK)
    line(img, [(cx, cy - r + 6), (cx + 1, cy - r + 10)], INKB)
    put(img, cx, cy - r + 6, INK0)
    # north arrowhead extra ink edge
    line(img, [(cx - 1, cy - r + 7), (cx - 4, cy)], INKB)
    line(img, [(cx + 4, cy), (cx + 1, cy - r + 7)], INKB)
    line(img, [(cx - 4, cy), (cx, cy + r - 5)], INKB)
    line(img, [(cx, cy + r - 5), (cx + 4, cy)], INKB)
    # center boss
    circle(img, cx, cy, 2.6, INKB)
    circle(img, cx, cy, 1.6, AMBER)
    put(img, cx - 1, cy - 1, FIRE)
    put(img, cx + 1, cy + 1, AMBER_DK)
    # N marker
    draw_text(img, "N", cx - 3, cy - r - 9, INKB, size=12, which="latin", scale=1)


def _scale_bar(img, x, y):
    w = 96
    hline(img, x - 2, x + w + 2, y - 4, INKB)
    hline(img, x - 2, x + w + 2, y + 6, INKB)
    vline(img, x - 2, y - 4, y + 6, INKB)
    vline(img, x + w + 2, y - 4, y + 6, INKB)
    for i in range(8):
        x0 = x + i * 12
        if i % 2 == 0:
            rect(img, x0, y - 2, x0 + 11, y + 3, INKB)
        else:
            rect(img, x0, y - 2, x0 + 11, y + 3, PAPER0)
            for xx in range(x0, x0 + 12, 3):
                put(img, xx, y + 1, PAPER2)
    for i in range(0, 9):
        xx = x + i * 12
        vline(img, xx, y - 3, y + 4, INKB)
    # tiny "N" compass arrow next to the bar
    line(img, [(x + w + 12, y + 3), (x + w + 12, y - 6)], INKB)
    line(img, [(x + w + 9, y - 3), (x + w + 12, y - 6), (x + w + 15, y - 3)], INKB)
    put(img, x + w + 12, y - 7, RED)


def _corner_decal_map():
    """26x26 corner pin: ink bracket + amber diamond nail, aligns with border inset 14/19."""
    d = canvas(26, 26)
    # outer ink rule (local 6) and inner rule (local 11)
    hline(d, 6, 23, 6, INKB)
    vline(d, 6, 6, 23, INKB)
    hline(d, 11, 17, 11, INKB)
    vline(d, 11, 11, 17, INKB)
    # small stepped corner block
    rect(d, 7, 7, 10, 10, PAPER0)
    for p in [(7, 7), (10, 7), (7, 10), (10, 10), (8, 8), (9, 9), (8, 9), (9, 8)]:
        put(d, p[0], p[1], INKB)
    # amber diamond nail at (14,14) with ink seat
    for dx, dy, col in [(0, -4, INKB), (-1, -3, INKB), (0, -3, INKB), (1, -3, INKB), (-2, -2, INKB),
                        (-1, -2, AMBER_HI), (0, -2, FIRE), (1, -2, AMBER_HI), (2, -2, INKB), (-3, -1, INKB),
                        (-2, -1, AMBER_HI), (-1, -1, FIRE), (0, -1, FIRE), (1, -1, AMBER_HI), (2, -1, AMBER),
                        (3, -1, INKB), (-3, 0, INKB), (-2, 0, AMBER_HI), (-1, 0, FIRE), (0, 0, FIRE), (1, 0, AMBER),
                        (2, 0, AMBER), (3, 0, INKB), (-3, 1, INKB), (-2, 1, AMBER), (-1, 1, AMBER), (0, 1, AMBER),
                        (1, 1, AMBER_DK), (2, 1, AMBER_DK), (3, 1, INKB), (-2, 2, INKB), (-1, 2, AMBER), (0, 2, AMBER_DK),
                        (1, 2, AMBER_DK), (2, 2, INKB), (-1, 3, INKB), (0, 3, AMBER_DK), (1, 3, INKB), (0, 4, INKB)]:
        put(d, 14 + dx, 14 + dy, col)
    # little red dot star near the inner corner
    put(d, 20, 9, RED)
    put(d, 9, 20, RED)
    put(d, 19, 9, PAPER2)
    put(d, 9, 19, PAPER2)
    return d


def map_paper():
    w, h = 640, 400
    mask = _map_mask(w, h, 9)
    img = canvas(w, h)
    rect(img, 0, 0, w - 1, h - 1, PAPER0)

    # ---- aged bands from the torn edge inward ----
    er = [mask]
    for i in range(7):
        er.append(er[-1].filter(ImageFilter.MinFilter(3)))
    band_cfg = [(0, 1, PAPER2, 1.0), (1, 2, PAPER1, 0.70), (2, 3, PAPER1, 0.45), (3, 4, PAPER1, 0.28),
                (4, 5, PAPER1, 0.16), (5, 6, PAPER1, 0.09), (6, 7, PAPER1, 0.05)]
    for i, j, base, dens in band_cfg:
        band = ImageChops_subtract(er[i], er[j])
        bp = band.load()
        for y in range(h):
            for x in range(w):
                if not bp[x, y]:
                    continue
                r = rand01(x, y, 41)
                if dens >= 1.0:
                    col = PAPER2 if r < 0.66 else (PAPER1 if r < 0.92 else PAPER_HI)
                elif r < dens:
                    col = PAPER1 if r < dens * 0.84 else PAPER2
                else:
                    col = PAPER0
                img.putpixel((x, y), col)

    # ---- large scale water stains and ageing (kept near the edges) ----
    _big_stain(img, 40, 372, 150, 80, [PAPER1, PAPER2, PAPER_LO], 0.42, 51)
    _big_stain(img, 610, 40, 110, 70, [PAPER1, PAPER2], 0.35, 52)
    _big_stain(img, 620, 230, 55, 90, [PAPER1, PAPER2, PAPER_LO], 0.30, 53)
    _big_stain(img, 30, 110, 60, 80, [PAPER1, PAPER2], 0.25, 54)
    _big_stain(img, 320, 395, 150, 30, [PAPER1, PAPER2], 0.30, 55)
    _big_stain(img, 250, 20, 120, 26, [PAPER1, PAPER2], 0.26, 56)
    _big_stain(img, 500, 350, 70, 50, [PAPER1], 0.18, 57)
    _big_stain(img, 140, 210, 60, 90, [PAPER1], 0.12, 58)

    # ---- paper grain (light so ink and the runtime map stay readable) ----
    for y in range(4, h - 4):
        for x in range(4, w - 4):
            if mask.getpixel((x, y)) == 0:
                continue
            r = rand01(x % 64, y % 64, 61)
            if r < 0.032:
                img.putpixel((x, y), PAPER1)
            elif r < 0.048:
                img.putpixel((x, y), PAPER_HI)
    # foxing spots
    for i in range(44):
        cx = int(rand01(i, 1, 71) * w)
        cy = int(rand01(i, 2, 72) * h)
        if 120 < cx < 540 and 80 < cy < 345:
            continue
        c = [PAPER2, PAPER_LO, PAPER1][i % 3]
        for dx, dy in [(0, 0), (1, 0), (0, 1), (1, 1)]:
            x, y = cx + dx, cy + dy
            if 0 <= x < w and 0 <= y < h and mask.getpixel((x, y)) and (rand01(x, y, 73 + i) < 0.7):
                img.putpixel((x, y), c)

    # ---- fold creases: two vertical, one horizontal ----
    for cx in (213, 427):
        for y in range(6, h - 6):
            if not mask.getpixel((cx, y)):
                continue
            if rand01(y, cx, 81) < 0.06:
                continue
            put(img, cx, y, PAPER_HI if rand01(y, cx, 82) < 0.75 else PAPER1)
            if rand01(y, cx, 83) < 0.55:
                put(img, cx + 1, y, PAPER1)
            if rand01(y, cx, 84) < 0.30:
                put(img, cx - 1, y, PAPER2)
            # soft worn halo
            for k in range(-3, 4):
                if k not in (-1, 0, 1) and rand01(y + k, cx, 85) < 0.12:
                    put(img, cx + k, y, PAPER1)
        # little white wear breaks where the fold is stressed
        for i in range(5):
            yy = 40 + int(rand01(i, 12, cx) * (h - 80))
            for dx, dy in [(0, 0), (1, 0), (0, 1)]:
                if mask.getpixel((cx + dx, yy + dy)):
                    img.putpixel((cx + dx, yy + dy), PAPER_HI)
    cy = 200
    for x in range(5, w - 5):
        if not mask.getpixel((x, cy)):
            continue
        if rand01(x, cy, 91) < 0.06:
            continue
        put(img, x, cy, PAPER_HI if rand01(x, cy, 92) < 0.75 else PAPER1)
        if rand01(x, cy, 93) < 0.55:
            put(img, x, cy + 1, PAPER1)
        if rand01(x, cy, 94) < 0.30:
            put(img, x, cy - 1, PAPER2)
        for k in range(-3, 4):
            if k not in (-1, 0, 1) and rand01(x + k, cy, 95) < 0.10:
                put(img, x, cy + k, PAPER1)
    # worn fold crossings
    for cx in (213, 427):
        for dx, dy, c in [(0, 0, PAPER_HI), (1, 0, PAPER_HI), (0, 1, PAPER1), (-1, 0, PAPER1), (1, 1, PAPER2),
                          (2, 0, PAPER_HI), (0, 2, PAPER2), (-1, 1, PAPER2)]:
            put(img, cx + dx, cy + dy, c)

    # ---- ink border (double hand-ruled rule + map ticks) ----
    _hand_line(img, True, 14, 14, w - 15, INKB, seed=201, gap=0.02, thick=2)
    _hand_line(img, True, h - 16, 15, w - 15, INKB, seed=202, gap=0.02, thick=2)
    _hand_line(img, False, 14, 15, h - 15, INKB, seed=203, gap=0.02, thick=2)
    _hand_line(img, False, w - 16, 15, h - 15, INKB, seed=204, gap=0.02, thick=2)
    # inner rule (1px, broken)
    _hand_line(img, True, 20, 22, w - 23, INK_SOFT, seed=205, gap=0.06, thick=1)
    _hand_line(img, True, h - 22, 23, w - 23, INK_SOFT, seed=206, gap=0.06, thick=1)
    _hand_line(img, False, 20, 23, h - 23, INK_SOFT, seed=207, gap=0.06, thick=1)
    _hand_line(img, False, w - 22, 23, h - 23, INK_SOFT, seed=208, gap=0.06, thick=1)
    # graticule ticks between the two rules
    tick = 0
    for x in range(48, w - 40, 24):
        tick += 1
        if tick % 4 == 0:
            # amber diamond pip
            for dx, dy, c in [(0, -2, INKB), (-1, -1, INKB), (0, -1, AMBER_HI), (1, -1, INKB), (-1, 0, AMBER),
                              (0, 0, FIRE), (1, 0, AMBER), (-1, 1, INKB), (0, 1, AMBER_DK), (1, 1, INKB), (0, 2, INKB)]:
                put(img, x + dx, 17 + dy, c)
                put(img, x + dx, h - 19 + dy, c)
        else:
            vline(img, x, 16, 19, INKB)
            vline(img, x, h - 19, h - 17, INKB)
    for y in range(60, h - 50, 24):
        hline(img, 16, 19, y, INKB)
        hline(img, w - 19, w - 17, y, INKB)

    # ---- corner pins ----
    dec = _corner_decal_map()
    img.alpha_composite(dec, (8, 8))
    img.alpha_composite(dec.transpose(Image.FLIP_LEFT_RIGHT), (w - 8 - 26, 8))
    img.alpha_composite(dec.transpose(Image.FLIP_TOP_BOTTOM), (8, h - 8 - 26))
    img.alpha_composite(dec.transpose(Image.ROTATE_180), (w - 8 - 26, h - 8 - 26))

    # ---- title cartouche (top-left) ----
    from PIL import ImageChops
    # local writing plate
    plate = canvas(74, 40)
    rect(plate, 1, 1, 72, 38, PAPER0)
    # outline ink frame
    for i in range(2):
        hline(plate, i, 73 - i, i, INKB)
        hline(plate, i, 73 - i, 39 - i, INKB)
        vline(plate, i, i, 39 - i, INKB)
        vline(plate, 73 - i, i, 39 - i, INKB)
    # inner decorative line
    _hand_line(plate, True, 5, 8, 65, PAPER2, seed=211, gap=0.25)
    _hand_line(plate, True, 34, 8, 65, PAPER2, seed=212, gap=0.25)
    tx = text_layer("灰港", INKB, size=12, which="zh", scale=2, char_spacing=1)
    plate.alpha_composite(tx, ((74 - tx.width) // 2, (40 - tx.height) // 2 - 2))
    # tiny red seal square on the plate's right edge
    rect(plate, 62, 11, 67, 16, RED)
    hline(plate, 63, 66, 12, PAPER_HI)
    vline(plate, 64, 12, 15, PAPER0)
    put(plate, 62, 11, RED_DK)
    put(plate, 67, 16, RED_DK)
    put(plate, 66, 14, PAPER0)
    put(plate, 63, 15, PAPER0)
    # amber pins at plate corners
    for cx, cyy in [(3, 3), (70, 3), (3, 36), (70, 36)]:
        put(plate, cx, cyy, AMBER)
        put(plate, cx + 1, cyy, AMBER_HI)
        put(plate, cx, cyy + 1, AMBER_DK)
    # drop shadow painted directly on the map
    for y in range(40):
        for x in range(74):
            if plate.getpixel((x, y))[3] and (x + y) % 2 == 0:
                pass
    # shadow: a 2px dark offset silhouette
    sh = canvas(74, 40)
    rect(sh, 2, 2, 73, 39, PAPER2)
    _alpha_paste(img, sh, 33, 27)
    _alpha_paste(img, plate, 30, 24)

    # ---- red seal (top-right) ----
    seal = _red_seal("冬", scale=2, size=(38, 38), seed=143, angle=-6.0)
    _alpha_paste(img, seal, w - 38 - 38, 26)

    # ---- compass rose (bottom-right) + scale bar (bottom-left) ----
    _compass_rose(img, w - 58, h - 62, 27)
    _scale_bar(img, 42, h - 38)

    # a couple of ink annotations / scratches in the margin (hand-drawn flavour)
    for x0, y0, x1, y1 in [(132, 188, 160, 184), (478, 196, 506, 198), (128, 384, 160, 383)]:
        line(img, [(x0, y0), (x1, y1)], PAPER_LO)
    # tiny snow specks caught on the sheet edge
    for i in range(40):
        x = 6 + int(rand01(i, 1, 231) * (w - 12))
        y = 6 + int(rand01(i, 2, 232) * (h - 12))
        if (x < 40 or x > w - 40 or y < 30 or y > h - 30) and rank_edge(x, y, w, h):
            if img.getpixel((x, y))[3] and i % 2:
                img.putpixel((x, y), SNOW if i % 3 else COLD_HI)

    # ---- apply deckle mask ----
    mp = mask.load()
    ip = img.load()
    for y in range(h):
        for x in range(w):
            if not mp[x, y]:
                ip[x, y] = T
    return img


def ImageChops_subtract(a, b):
    from PIL import ImageChops
    return ImageChops.subtract(a, b)


def rank_edge(x, y, w, h):
    return x < 30 or x > w - 30 or y < 24 or y > h - 24


def build() -> dict[str, Image.Image]:
    assets = {}
    lg = logo()
    assets["logo_concrete_winter"] = lg
    register("logo_concrete_winter", "logo_concrete_winter.png", "logo", "logo", lg.size,
             notes="480x180 transparent title lockup: 水泥寒冬 in snow-capped worn steel (ink outline + deep shadow), "
                   "CONCRETE WINTER subtitle, worn red 灰港 seal, amber tagline 灰港四十五日 between amber diamonds, "
                   "snowflakes at the corners. Designed to sit on the dark title screen; also legible on paper.")
    mk = logo_mark()
    assets["logo_mark"] = mk
    register("logo_mark", "logo_mark.png", "logo", "logo", mk.size,
             notes="64x64 emblem: worn steel medallion with amber rivets, cracked white clown mask, red fire axe over "
                   "the shoulder and snowflakes. Use for the window/taskbar icon, loading badge or title-screen corner.")
    mp = map_paper()
    assets["ui_map_paper"] = mp
    register("ui_map_paper", "ui_map_paper.png", "map", "frame", mp.size,
             notes="640x400 aged field-map sheet, opaque paper with transparent deckled edge. Pre-drawn corner "
                   "furniture: 灰港 cartouche (top-left), red 冬 seal (top-right), compass rose (bottom-right), scale bar "
                   "(bottom-left) and a hand-ruled ink border (inset 14-22 px). Keep runtime map drawing inside "
                   "x=120..540, y=76..344; fold creases cross that area at x=213/427 and y=200. The centre itself "
                   "carries no drawn map content so game code can paint routes, icons and labels on top.")
    return assets


if __name__ == "__main__":
    a = build()
    print("gen_logo_map:", [(k, v.size) for k, v in a.items()])
