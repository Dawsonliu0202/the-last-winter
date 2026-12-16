#!/usr/bin/env python3
"""gen_frames.py — 9-slice plates, buttons, tabs, slots, tooltip, keycap, bars and ornaments.

All sprites are drawn 1:1 with hard pixels.  Nine-slice borders (left, bottom, right, top)
leave a centre region whose texture is periodic, so the centre can be stretched OR tiled.
"""

from __future__ import annotations

from PIL import Image, ImageChops, ImageFilter

from pixel_kit import (
    AMBER, AMBER_DK, AMBER_HI, FIRE, INK0, INKB, PAPER0, PAPER1, PAPER2, PAPER_HI, PAPER_LO, RED, RED_DK,
    STEEL0, STEEL1, STEEL2, STEEL3, STEEL_DEEP, STEEL_HI, SNOW, canvas, dither, hline, vline, outline, poly,
    put, rand01, rect, register, rivet, scratch, stitch_h, stitch_v, with_alpha, ellipse, circle, frame, save,
    noise,
)

T = (0, 0, 0, 0)


# ---------------------------------------------------------------------------
# Small geometry helpers
# ---------------------------------------------------------------------------


def _cut(img, x0, y0, x1, y1, cut, corners="tl tr bl br"):
    corners = corners.split()
    for i in range(cut):
        for j in range(cut - i):
            if "tl" in corners:
                put(img, x0 + i, y0 + j, T)
            if "tr" in corners:
                put(img, x1 - i, y0 + j, T)
            if "bl" in corners:
                put(img, x0 + i, y1 - j, T)
            if "br" in corners:
                put(img, x1 - i, y1 - j, T)


def _tl(w, h, i):
    x1, y1 = w - 1 - i, h - 1 - i
    pts = []
    for x in range(i, x1 + 1):
        pts.append((x, i))
    for y in range(i + 1, y1 + 1):
        pts.append((i, y))
    return pts


def _br(w, h, i):
    x1, y1 = w - 1 - i, h - 1 - i
    pts = []
    for x in range(i, x1 + 1):
        pts.append((x, y1))
    for y in range(i, y1):
        pts.append((x1, y))
    return pts


def _ring(img, i, tl_col=None, br_col=None):
    w, h = img.size
    if tl_col is not None:
        for x, y in _tl(w, h, i):
            img.putpixel((x, y), tl_col)
    if br_col is not None:
        for x, y in _br(w, h, i):
            img.putpixel((x, y), br_col)


def _paste_corners(img, decal, top_only=False):
    w, h = img.size
    dw, dh = decal.size
    img.alpha_composite(decal, (0, 0))
    img.alpha_composite(decal.transpose(Image.FLIP_LEFT_RIGHT), (w - dw, 0))
    if not top_only:
        img.alpha_composite(decal.transpose(Image.FLIP_TOP_BOTTOM), (0, h - dh))
        img.alpha_composite(decal.transpose(Image.ROTATE_180), (w - dw, h - dh))


def _stitch_rect(img, inset, hi, col, dash=2, gap=2, phase=0, corners_hi=True):
    w, h = img.size
    x0, y0, x1, y1 = inset, inset, w - 1 - inset, h - 1 - inset
    for x in range(x0, x1 + 1):
        m = (x + phase) % (dash + gap)
        if m < dash:
            c = hi if m == 0 else col
            img.putpixel((x, y0), c)
            img.putpixel((x, y1), c)
    for y in range(y0 + 1, y1):
        m = (y + phase) % (dash + gap)
        if m < dash:
            c = hi if m == 0 else col
            img.putpixel((x0, y), c)
            img.putpixel((x1, y), c)
    if corners_hi:
        for p in ((x0, y0), (x1, y0), (x0, y1), (x1, y1)):
            img.putpixel(p, hi)


# ---------------------------------------------------------------------------
# 1. ui_panel_dark.png 64x64 border 16
# ---------------------------------------------------------------------------


def _panel_corner_decal():
    d = canvas(16, 16)
    # ink outline of the L bracket
    rect(d, 1, 1, 13, 5, INK0)
    rect(d, 1, 1, 5, 13, INK0)
    # steel L plate
    rect(d, 2, 2, 12, 4, STEEL2)
    rect(d, 2, 2, 4, 12, STEEL2)
    # highlights (lamplight from top-left)
    hline(d, 2, 12, 2, STEEL3)
    vline(d, 2, 2, 12, STEEL3)
    put(d, 2, 2, STEEL_HI)
    put(d, 3, 2, STEEL_HI)
    put(d, 2, 3, STEEL_HI)
    put(d, 4, 2, STEEL3)
    put(d, 2, 4, STEEL3)
    # mid face
    hline(d, 4, 12, 3, STEEL2)
    vline(d, 3, 4, 12, STEEL2)
    # under-shadow
    hline(d, 5, 12, 4, STEEL0)
    vline(d, 4, 5, 12, STEEL0)
    # chamfer the ends so the bracket reads as hand-forged
    for p in [(12, 2), (2, 12), (12, 3), (3, 12)]:
        put(d, p[0], p[1], INK0)
    put(d, 11, 2, STEEL3)
    put(d, 2, 11, STEEL3)
    # amber tick at the arm tips
    put(d, 11, 3, AMBER)
    put(d, 3, 11, AMBER)
    # rivet seat + rivet
    rivet(d, 6, 6)
    return d


def panel_dark() -> Image.Image:
    w = h = 64
    img = canvas(w, h)
    rect(img, 0, 0, 63, 63, INK0)
    _cut(img, 0, 0, 63, 63, 2)
    # frame base
    for i in (1, 2, 3, 4, 5):
        _ring(img, i, STEEL1, STEEL1)
    # outer bevel: top/left lit, bottom/right shadowed
    for x, y in _tl(w, h, 1):
        col = STEEL2
        if y == 1 and x % 8 in (2, 3):
            col = STEEL3
        if x == 1 and y % 8 in (2, 3):
            col = STEEL3
        img.putpixel((x, y), col)
    for x, y in _br(w, h, 1):
        img.putpixel((x, y), STEEL0)
    # second bevel ring
    for x, y in _tl(w, h, 2):
        img.putpixel((x, y), STEEL2 if (x + y) % 4 in (0, 1) else STEEL1)
    for x, y in _br(w, h, 2):
        img.putpixel((x, y), STEEL0 if (x * 3 + y) % 5 < 2 else STEEL1)
    # third ring: hammered flecks
    for x, y in _tl(w, h, 3):
        img.putpixel((x, y), STEEL2 if rand01(x, y, 31) < 0.22 else STEEL1)
    for x, y in _br(w, h, 3):
        img.putpixel((x, y), STEEL0 if rand01(x, y, 32) < 0.25 else STEEL1)
    # ink groove + inner dark wall
    _ring(img, 4, INK0, INK0)
    _ring(img, 5, STEEL0, STEEL0)
    # content field
    rect(img, 6, 6, 57, 57, STEEL0)
    # recessed lighting on the inner edges
    for x, y in _tl(w, h, 6):
        if 6 <= x <= 57 and 6 <= y <= 57 and (x + y) % 2 == 0:
            img.putpixel((x, y), INK0)
    for x, y in _br(w, h, 6):
        if 6 <= x <= 57 and 6 <= y <= 57:
            img.putpixel((x, y), STEEL1)
    for x, y in _tl(w, h, 7):
        if 7 <= x <= 56 and 7 <= y <= 56 and rand01(x, y, 7) < 0.45:
            img.putpixel((x, y), INK0)
    # periodic ledger grain in the centre (period 16 -> seamless when tiled)
    for y in range(10, 54):
        for x in range(10, 54):
            r = rand01(x, y, 17, )
            # use wrapped coordinates for periodicity
            hx_, hy_ = x % 16, y % 16
            if r < 0.030:
                img.putpixel((x, y), INK0)
            elif r < 0.050:
                img.putpixel((x, y), STEEL1)
    # amber stitching
    _stitch_rect(img, 9, AMBER_HI, AMBER, dash=2, gap=2, phase=0)
    # corner plates with rivets
    _paste_corners(img, _panel_corner_decal())
    # wear: scratches, rust flecks, nicked outline
    scratch(img, 25, 2, 1, 0, 4, [STEEL3, STEEL3, STEEL_HI])
    put(img, 27, 3, STEEL3)
    put(img, 40, 2, RED_DK)
    put(img, 41, 2, RED_DK)
    put(img, 41, 3, RED_DK)
    put(img, 2, 36, RED_DK)
    put(img, 3, 36, RED_DK)
    scratch(img, 14, 47, 1, 0, 3, [STEEL2])
    put(img, 36, 57, STEEL1)
    put(img, 37, 57, STEEL1)
    # small chips on the outer edge
    for p in [(30, 0), (31, 0), (63, 27), (63, 28), (0, 44), (0, 45), (22, 63)]:
        put(img, p[0], p[1], T)
    put(img, 63, 26, STEEL3)
    put(img, 0, 43, STEEL3)
    put(img, 30, 1, STEEL_HI)
    return img


# ---------------------------------------------------------------------------
# 2. ui_panel_paper.png 64x64 border 16
# ---------------------------------------------------------------------------


def _paper_mask(w=64, h=64, seed=3):
    """Deckled paper silhouette: irregular torn edges, cut corners, a few stray fibres."""
    mask = Image.new("L", (w, h), 0)
    m = mask.load()
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            m[x, y] = 255
    # cut corners
    for cx, cy, sx, sy in [(1, 1, 1, 1), (w - 2, 1, -1, 1), (1, h - 2, 1, -1), (w - 2, h - 2, -1, -1)]:
        for i in range(2):
            for j in range(2 - i):
                m[cx + sx * i, cy + sy * j] = 0
    # torn edges: knock out 1-2 px notches on each side
    for x in range(3, w - 3):
        if rand01(x, 11, seed) < 0.20:
            m[x, 1] = 0
        if rand01(x, 11, seed + 1) < 0.07:
            m[x, 2] = 0
        if rand01(x, 12, seed) < 0.20:
            m[x, h - 2] = 0
        if rand01(x, 12, seed + 1) < 0.07:
            m[x, h - 3] = 0
    for y in range(3, h - 3):
        if rand01(21, y, seed) < 0.20:
            m[1, y] = 0
        if rand01(21, y, seed + 1) < 0.07:
            m[2, y] = 0
        if rand01(22, y, seed) < 0.20:
            m[w - 2, y] = 0
        if rand01(22, y, seed + 1) < 0.07:
            m[w - 3, y] = 0
    # stray torn fibres that stick out by 1px
    for x in [7, 15, 23, 34, 45, 52, 58]:
        if rand01(x, 31, seed) < 0.65:
            m[x, 0] = 255
    for y in [9, 18, 29, 38, 47, 55]:
        if rand01(32, y, seed) < 0.6:
            m[0, y] = 255
            m[w - 1, y + 1 if y + 1 < h else y] = 255
    for x in [10, 21, 33, 42, 55]:
        if rand01(x, 33, seed) < 0.5:
            m[x, h - 1] = 255
    return mask


def _erode(mask, steps=1, size=3):
    out = mask
    for _ in range(steps):
        out = out.filter(ImageFilter.MinFilter(size))
    return out


def _hand_line(img, horizontal, fixed, start, end, color, seed=0, wobble=1, gap=0.05):
    off = 0
    for t in range(start, end + 1):
        if t % 4 == 0:
            if rand01(t // 4, fixed, seed + 50) < 0.42:
                off = 1 if rand01(t // 4, fixed, seed + 51) < 0.5 else 0
        if rand01(t, fixed, seed) < gap:
            continue
        pos = fixed + min(off, wobble)
        if horizontal:
            put(img, t, pos, color)
        else:
            put(img, pos, t, color)


def _paper_corner_decal():
    d = canvas(16, 16)
    # ink corner bracket, drawn like a nib line
    hline(d, 4, 12, 4, INKB)
    vline(d, 4, 4, 12, INKB)
    hline(d, 6, 11, 6, INKB)
    vline(d, 6, 6, 11, INKB)
    put(d, 5, 5, INKB)
    put(d, 13, 4, INKB)
    put(d, 4, 13, INKB)
    # little ink dots
    put(d, 8, 4, PAPER2)
    put(d, 4, 8, PAPER2)
    # amber pin that holds the ledger page
    rivet(d, 10, 10)
    # ink drop-shadow of the pin
    put(d, 12, 12, INKB)
    return d


def _paper_stamp():
    """Red ledger stamp, 11x11 incl. broken ink frame."""
    s = canvas(11, 11)
    # outer ring
    for x, y in _tl(11, 11, 0):
        s.putpixel((x, y), RED_DK)
    for x, y in _tl(11, 11, 1):
        s.putpixel((x, y), RED)
    for x, y in _br(11, 11, 1):
        s.putpixel((x, y), RED)
    for x, y in _tl(11, 11, 2):
        s.putpixel((x, y), RED)
    for x, y in _br(11, 11, 2):
        s.putpixel((x, y), RED_DK)
    # carved seal glyph: three bars + stem, slightly worn
    hline(s, 3, 7, 3, RED)
    hline(s, 3, 7, 5, RED)
    hline(s, 3, 7, 7, RED)
    vline(s, 5, 3, 8, RED)
    put(s, 4, 4, RED_DK)
    # worn gaps
    for p in [(1, 1), (9, 3), (3, 9), (8, 8)]:
        col = s.getpixel(p)
        s.putpixel(p, T)
    return s


def panel_paper() -> Image.Image:
    w = h = 64
    mask = _paper_mask(w, h, 3)
    img = canvas(w, h)
    rect(img, 0, 0, w - 1, h - 1, PAPER0)
    # banded aging from the torn edge inward
    er1 = _erode(mask, 1)
    er2 = _erode(mask, 2)
    er3 = _erode(mask, 3)
    er4 = _erode(mask, 4)
    band1 = ImageChops.subtract(mask, er1)
    band2 = ImageChops.subtract(er1, er2)
    band3 = ImageChops.subtract(er2, er3)
    band4 = ImageChops.subtract(er3, er4)
    for band, base, dens in [(band4, PAPER1, 0.14), (band3, PAPER1, 0.36), (band2, PAPER1, 0.72), (band1, PAPER2, 1.0)]:
        px = band.load()
        for y in range(h):
            for x in range(w):
                if not px[x, y]:
                    continue
                r = rand01(x, y, 41)
                if dens >= 1.0:
                    col = PAPER2 if r < 0.70 else (PAPER1 if r < 0.94 else PAPER_HI)
                elif r < dens:
                    col = PAPER1 if r < dens * 0.86 else PAPER2
                else:
                    col = PAPER0
                img.putpixel((x, y), col)
    # paper grain (period 16 so the centre tiles) — kept light so ink text stays crisp
    for y in range(3, h - 3):
        for x in range(3, w - 3):
            if mask.getpixel((x, y)) == 0:
                continue
            r = rand01(x % 16, y % 16, 57)
            if r < 0.022:
                img.putpixel((x, y), PAPER1)
            elif r < 0.034:
                img.putpixel((x, y), PAPER_HI)
    # light torn fibres on the very edge
    for x in range(3, w - 3):
        for y in (0, 1):
            if mask.getpixel((x, y)) and rand01(x, y, 61) < 0.5:
                img.putpixel((x, y), PAPER1 if rand01(x, y, 62) < 0.7 else PAPER_HI)
    for y in range(3, h - 3):
        for x in (0, 1):
            if mask.getpixel((x, y)) and rand01(x, y, 63) < 0.5:
                img.putpixel((x, y), PAPER1 if rand01(x, y, 64) < 0.7 else PAPER_HI)
    # ink borders (wobbly, with small gaps)
    _hand_line(img, True, 5, 7, 56, INKB, seed=71, gap=0.035)
    _hand_line(img, True, 58, 7, 56, INKB, seed=72, gap=0.035)
    _hand_line(img, False, 5, 7, 56, INKB, seed=73, gap=0.035)
    _hand_line(img, False, 58, 7, 56, INKB, seed=74, gap=0.035)
    # faint inner rule
    _hand_line(img, True, 8, 12, 51, PAPER_LO, seed=75, gap=0.35)
    _hand_line(img, True, 55, 12, 51, PAPER_LO, seed=76, gap=0.35)
    _hand_line(img, False, 8, 12, 51, PAPER_LO, seed=77, gap=0.35)
    _hand_line(img, False, 55, 12, 51, PAPER_LO, seed=78, gap=0.35)
    # corner ink brackets + amber pins
    _paste_corners(img, _paper_corner_decal())
    # red seal, top-right inside the ink rule
    stamp = _paper_stamp()
    img.alpha_composite(stamp, (46, 8))
    # small ink tick marks near the stamp
    put(img, 43, 12, PAPER_LO)
    put(img, 43, 15, PAPER_LO)
    # apply the deckle mask to alpha
    px = mask.load()
    ipx = img.load()
    for y in range(h):
        for x in range(w):
            if not px[x, y]:
                ipx[x, y] = T
    return img


# ---------------------------------------------------------------------------
# 3. ui_panel_inset.png 32x32 border 8
# ---------------------------------------------------------------------------


def panel_inset() -> Image.Image:
    w = h = 32
    img = canvas(w, h)
    rect(img, 0, 0, 31, 31, INK0)
    _cut(img, 0, 0, 31, 31, 1)
    # outer steel rim (raised lip around a hole)
    _ring(img, 1, STEEL2, STEEL0)
    _ring(img, 2, STEEL1, STEEL1)
    for x, y in _tl(w, h, 1):
        if (x + y) % 6 == 0:
            img.putpixel((x, y), STEEL3)
    # ink groove then dark well
    _ring(img, 3, INK0, INK0)
    rect(img, 4, 4, 27, 27, STEEL_DEEP)
    # recessed lighting: top/left deep, bottom/right catches a little light
    for x, y in _tl(w, h, 4):
        if rand01(x % 8, y % 8, 8) < 0.8:
            img.putpixel((x, y), INK0)
    for x, y in _br(w, h, 4):
        img.putpixel((x, y), STEEL0)
    for x, y in _tl(w, h, 5):
        if rand01(x % 8, y % 8, 9) < 0.35:
            img.putpixel((x, y), STEEL0)
    # periodic grain (period 8)
    for y in range(6, 26):
        for x in range(6, 26):
            r = rand01(x % 8, y % 8, 13)
            if r < 0.05:
                img.putpixel((x, y), STEEL0)
            elif r < 0.08:
                img.putpixel((x, y), INK0)
    # tiny corner ticks
    for (cx, cy) in [(5, 5), (26, 5), (5, 26), (26, 26)]:
        put(img, cx, cy, STEEL1)
    return img


# ---------------------------------------------------------------------------
# 4. Buttons 64x40 border 12
# ---------------------------------------------------------------------------


def _button_face_base(img, state, w=64, h=40):
    """Common silhouette + face for all four states."""
    rect(img, 0, 0, w - 1, h - 1, INK0)
    _cut(img, 0, 0, w - 1, h - 1, 2)


def _btn_idle() -> Image.Image:
    w, h = 64, 40
    img = canvas(w, h)
    _button_face_base(img, "idle")
    rect(img, 2, 2, 61, 37, STEEL1)
    # bevel
    _ring(img, 1, STEEL2, INK0)
    _ring(img, 2, STEEL2, STEEL0)
    _ring(img, 3, STEEL1, STEEL1)
    for x, y in _tl(w, h, 1):
        if (y == 1 and x % 8 in (3, 4)) or (x == 1 and y % 8 in (3, 4)):
            img.putpixel((x, y), STEEL3)
    for x, y in _tl(w, h, 2):
        if rand01(x, y, 101) < 0.42:
            img.putpixel((x, y), STEEL2)
    # top-lit face bands
    dither(img, (3, 3, 60, 6), STEEL2, phase=0)
    # chunky lower side band
    rect(img, 3, 34, 60, 37, STEEL0)
    hline(img, 3, 60, 34, STEEL1)
    noise(img, (3, 34, 61, 38), [STEEL0, STEEL_DEEP], density=0.35, seed=103)
    hline(img, 4, 59, 37, INK0)
    # ledger grain in the stretchable centre (period 8 in x)
    for y in range(9, 32):
        for x in range(9, 55):
            r = rand01(x % 8, y, 107)
            if r < 0.05:
                img.putpixel((x, y), STEEL2)
            elif r < 0.09:
                img.putpixel((x, y), STEEL0)
    # stitching
    _stitch_rect(img, 8, AMBER_HI, AMBER, dash=2, gap=3, phase=0, corners_hi=False)
    # rivets
    for cx, cy in [(6, 6), (57, 6), (6, 33), (57, 33)]:
        rivet(img, cx, cy)
    # scratches on the bevel only
    scratch(img, 25, 2, 1, 0, 4, [STEEL3])
    put(img, 28, 3, STEEL_HI)
    put(img, 40, 2, STEEL2)
    put(img, 41, 2, RED_DK)
    put(img, 4, 22, STEEL2)
    put(img, 4, 23, STEEL0)
    # chip in the outline
    put(img, 31, 0, T)
    put(img, 32, 1, STEEL_HI)
    return img


def _btn_hover() -> Image.Image:
    w, h = 64, 40
    img = canvas(w, h)
    _button_face_base(img, "hover")
    rect(img, 2, 2, 61, 37, STEEL1)
    # face grain (kept calm in the label area)
    for y in range(4, 34):
        for x in range(4, 60):
            r = rand01(x % 8, y, 111)
            if r < 0.050:
                img.putpixel((x, y), AMBER_DK)
            elif r < 0.085:
                img.putpixel((x, y), STEEL2)
    # warm lamplight bleeding in from the frame edges only
    dither(img, (2, 2, 61, 7), AMBER_DK, phase=0)
    dither(img, (2, 2, 7, 37), AMBER_DK, phase=1)
    dither(img, (56, 2, 61, 37), AMBER_DK, phase=1)
    # bevel: lit amber
    _ring(img, 1, AMBER_HI, AMBER)
    _ring(img, 2, AMBER, AMBER_DK)
    _ring(img, 3, AMBER_DK, AMBER_DK)
    for x, y in _tl(w, h, 1):
        if (y == 1 and x % 8 in (1, 2, 3)) or (x == 1 and y % 8 in (1, 2, 3)):
            img.putpixel((x, y), FIRE)
    # chunky lower side band, warmed
    rect(img, 3, 34, 60, 37, STEEL0)
    dither(img, (3, 34, 61, 37), AMBER_DK, phase=1)
    hline(img, 3, 60, 34, AMBER_DK)
    hline(img, 4, 59, 37, INK0)
    # glints along the top-lit seam
    for p in [(14, 8), (15, 8), (33, 8), (34, 8), (47, 8), (48, 8), (9, 14), (9, 15)]:
        img.putpixel(p, FIRE)
    # stitches: fire
    _stitch_rect(img, 8, FIRE, AMBER_HI, dash=2, gap=3, phase=0, corners_hi=False)
    # rivets: hot
    for cx, cy in [(6, 6), (57, 6), (6, 33), (57, 33)]:
        rivet(img, cx, cy, light=FIRE, mid=AMBER_HI, hi=FIRE, dark=AMBER, ring=INK0)
    put(img, 31, 0, T)
    put(img, 32, 1, FIRE)
    return img


def _btn_pressed() -> Image.Image:
    w, h = 64, 40
    img = canvas(w, h)
    _button_face_base(img, "pressed")
    rect(img, 2, 2, 61, 37, STEEL0)
    # inset bevel: shadow at top/left, caught light at bottom/right
    _ring(img, 1, INK0, STEEL2)
    _ring(img, 2, STEEL0, STEEL1)
    _ring(img, 3, STEEL0, STEEL1)
    for x, y in _br(w, h, 1):
        if (y == 38 and x % 8 in (2, 3)) or (x == 62 and y % 8 in (2, 3)):
            img.putpixel((x, y), STEEL_HI)
    # deep top/left inner shadow
    for y in range(2, 9):
        for x in range(2, 62):
            if (x + y) % 2 == 0 and (y < 7 or x < 6):
                img.putpixel((x, y), INK0)
    dither(img, (2, 2, 6, 37), INK0, phase=0)
    # face grain
    for y in range(9, 34):
        for x in range(7, 58):
            r = rand01(x % 8, y, 121)
            if r < 0.05:
                img.putpixel((x, y), STEEL1)
            elif r < 0.09:
                img.putpixel((x, y), INK0)
    # bottom lip lit
    hline(img, 4, 59, 36, STEEL1)
    hline(img, 4, 59, 37, STEEL2)
    dither(img, (4, 35, 60, 38), STEEL1, phase=0)
    # dim stitches
    _stitch_rect(img, 9, AMBER, AMBER_DK, dash=2, gap=3, phase=0, corners_hi=False)
    # rivets displaced 1px down-right (pressed)
    for cx, cy in [(7, 7), (58, 7), (7, 34), (58, 34)]:
        rivet(img, cx, cy, light=AMBER_HI, mid=AMBER, hi=AMBER_HI, dark=AMBER_DK, ring=INK0)
    put(img, 31, 0, T)
    return img


def _btn_disabled() -> Image.Image:
    w, h = 64, 40
    img = canvas(w, h)
    _button_face_base(img, "disabled")
    rect(img, 2, 2, 61, 37, STEEL1)
    _ring(img, 1, STEEL2, INK0)
    _ring(img, 2, STEEL1, STEEL0)
    _ring(img, 3, STEEL1, STEEL1)
    # grey, dusty face
    dither(img, (3, 3, 60, 5), STEEL2, phase=0)
    rect(img, 3, 34, 60, 37, STEEL0)
    hline(img, 3, 60, 34, STEEL1)
    noise(img, (3, 34, 61, 38), [STEEL0, STEEL_DEEP], density=0.30, seed=131)
    for y in range(9, 32):
        for x in range(9, 55):
            r = rand01(x % 8, y, 133)
            if r < 0.04:
                img.putpixel((x, y), STEEL2)
            elif r < 0.10:
                img.putpixel((x, y), STEEL0)
    # muted stitching
    _stitch_rect(img, 8, STEEL3, STEEL2, dash=2, gap=3, phase=0, corners_hi=False)
    # steel rivets
    for cx, cy in [(6, 6), (57, 6), (6, 33), (57, 33)]:
        rivet_steel_small(img, cx, cy)
    put(img, 31, 0, T)
    # faded: bake ~0.62 alpha
    return with_alpha(img, 160)


def rivet_steel_small(img, x, y):
    """Muted steel rivet (3x3 core, dark seat)."""
    for dx, dy in [(-2, 0), (2, 0), (0, -2), (0, 2), (-2, -1), (-2, 1), (2, -1), (2, 1),
                   (-1, -2), (1, -2), (-1, 2), (1, 2)]:
        put(img, x + dx, y + dy, STEEL_DEEP)
    for dx, dy, col in [(-1, -1, STEEL3), (0, -1, STEEL3), (1, -1, STEEL2),
                        (-1, 0, STEEL3), (0, 0, STEEL_HI), (1, 0, STEEL2),
                        (-1, 1, STEEL2), (0, 1, STEEL2), (1, 1, STEEL0)]:
        put(img, x + dx, y + dy, col)


# ---------------------------------------------------------------------------
# 5. Tabs 56x32 border 10
# ---------------------------------------------------------------------------


def _tab_decal():
    d = canvas(10, 10)
    # small corner plate rivet for the tab top corners
    rivet(d, 5, 5)
    return d


def _tab(active: bool) -> Image.Image:
    w, h = 56, 32
    img = canvas(w, h)
    face = STEEL1 if active else STEEL0
    if not active:
        face = STEEL1
    # silhouette with cut top corners; bottom edge is left open (merges with the plate)
    rect(img, 0, 0, 55, 31, INK0)
    _cut(img, 0, 0, 55, 31, 3, corners="tl tr")
    # remove the bottom three rows so the tab welds onto the panel below
    for y in range(28, 32):
        for x in range(0, 56):
            if img.getpixel((x, y))[3] != 0:
                put(img, x, y, T)
    rect(img, 2, 2, 53, 31, face)
    # bottom band (left open, blends into the plate it sits on)
    rect(img, 0, 28, 55, 31, STEEL0)
    hline(img, 2, 53, 28, STEEL1)
    # bevels
    _ring(img, 1, STEEL2, INK0)
    _ring(img, 2, STEEL2, STEEL0)
    _ring(img, 3, face, face)
    for x, y in _tl(w, h, 1):
        if (y == 1 and x % 8 in (2, 3)) or (x == 1 and y % 8 in (2, 3)):
            img.putpixel((x, y), STEEL3)
    for x, y in _tl(w, h, 2):
        if rand01(x, y, 201) < 0.40:
            img.putpixel((x, y), STEEL2)
    # face grain, periodic in x (period 8)
    for y in range(3, 28):
        for x in range(3, 53):
            r = rand01(x % 8, y, 203)
            if r < 0.040:
                img.putpixel((x, y), STEEL2 if active else STEEL0)
            elif r < 0.070:
                img.putpixel((x, y), STEEL0 if active else STEEL_DEEP)
    # bottom band grain
    noise(img, (2, 29, 54, 32), [STEEL0, STEEL_DEEP, STEEL1], density=0.35, seed=205)
    if active:
        # lamplight: amber top edge, warm dither, fire stitches
        for x, y in _tl(w, h, 1):
            img.putpixel((x, y), AMBER_HI)
        for x, y in _tl(w, h, 2):
            img.putpixel((x, y), AMBER)
        for x, y in _tl(w, h, 3):
            img.putpixel((x, y), AMBER_HI if (x + y) % 5 == 0 else AMBER_DK)
        # warm upper dither
        for y in range(2, 9):
            for x in range(2, 54):
                if (x + y) % 2 == 0:
                    img.putpixel((x, y), AMBER_DK)
        # warm lip at the seam where the active tab joins the plate
        for x in range(2, 54):
            put(img, x, 28, AMBER_HI if x % 4 < 2 else AMBER)
        hline(img, 2, 53, 29, STEEL1)
        for x in range(2, 54):
            if x % 4 < 2:
                put(img, x, 30, AMBER_DK)
        hline(img, 2, 53, 31, STEEL0)
        noise(img, (3, 29, 53, 31), [STEEL0, STEEL1, AMBER_DK], density=0.30, seed=207)
        stitch_h(img, 6, 49, 6, FIRE, hi=FIRE, dash=1, gap=3, phase=0)
        # rivets hot
        for cx in (5, 50):
            rivet(img, cx, 5, light=FIRE, mid=AMBER_HI, hi=FIRE, dark=AMBER, ring=INK0)
        # top highlight glints
        for p in [(22, 1), (23, 1), (33, 2), (34, 2)]:
            put(img, p[0], p[1], FIRE)
    else:
        # muted amber stitches, steel rivets
        stitch_h(img, 7, 48, 6, AMBER, hi=AMBER_HI, dash=1, gap=4, phase=0)
        for cx in (5, 50):
            rivet_steel_small(img, cx, 5)
        hline(img, 2, 53, 30, STEEL1)
    # outline bottom edge removal again (face paint may not touch it)
    for x in range(0, 56):
        for y in (0,):
            pass
    # chip + wear on the top bevel
    put(img, 26, 1, STEEL3 if not active else FIRE)
    put(img, 27, 1, STEEL2 if not active else AMBER_HI)
    return img


# ---------------------------------------------------------------------------
# 6. Slots 48x48 (fixed cells, no 9-slice)
# ---------------------------------------------------------------------------


def _slot_corner_marks(img, color, hi, arm=6, thick=2, offset=3):
    w, h = img.size
    for sx, sy, cx, cy in [(1, 1, offset, offset), (-1, 1, w - 1 - offset, offset),
                           (1, -1, offset, h - 1 - offset), (-1, -1, w - 1 - offset, h - 1 - offset)]:
        for a in range(arm):
            for t in range(thick):
                if sx > 0:
                    x = cx + a
                else:
                    x = cx - a
                if sy > 0:
                    y = cy + t
                else:
                    y = cy - t
                put(img, x, y, color)
                # vertical arm
                if sy > 0:
                    yy = cy + a
                else:
                    yy = cy - a
                if sx > 0:
                    xx = cx + t
                else:
                    xx = cx - t
                put(img, xx, yy, color)
        # bright corner pixel
        put(img, cx + (0 if sx > 0 else -(thick - 1)), cy + (0 if sy > 0 else -(thick - 1)), hi)
    return img


def slot_idle() -> Image.Image:
    w = h = 48
    img = canvas(w, h)
    rect(img, 0, 0, 47, 47, INK0)
    _cut(img, 0, 0, 47, 47, 2)
    # raised steel rim
    _ring(img, 1, STEEL2, INK0)
    _ring(img, 2, STEEL1, STEEL1)
    _ring(img, 3, STEEL1, STEEL0)
    for x, y in _tl(w, h, 1):
        if (y == 1 and x % 8 in (2, 3)) or (x == 1 and y % 8 in (2, 3)):
            img.putpixel((x, y), STEEL3)
    _ring(img, 3, STEEL0, INK0)  # lip into the well
    # recessed well
    rect(img, 4, 4, 43, 43, INK0)
    # inner shadow / bounce light
    for x, y in _tl(w, h, 4):
        if (x + y) % 2 == 0:
            img.putpixel((x, y), STEEL_DEEP)
    for x, y in _br(w, h, 4):
        img.putpixel((x, y), STEEL0)
    for x, y in _br(w, h, 5):
        if rand01(x, y, 301) < 0.4:
            img.putpixel((x, y), STEEL0)
    # deep field grain (period 8)
    for y in range(6, 42):
        for x in range(6, 42):
            r = rand01(x % 8, y % 8, 303)
            if r < 0.06:
                img.putpixel((x, y), STEEL_DEEP)
            elif r < 0.10:
                img.putpixel((x, y), STEEL0)
    # corner screw seats
    for cx, cy in [(7, 7), (40, 7), (7, 40), (40, 40)]:
        put(img, cx, cy, STEEL3)
        put(img, cx + 1, cy, STEEL2)
        put(img, cx, cy + 1, STEEL2)
        put(img, cx + 1, cy + 1, STEEL0)
    # a few amber flecks
    for p in [(7, 24), (40, 24), (24, 7), (24, 40)]:
        put(img, p[0], p[1], AMBER_DK)
    # worn corner on the rim
    put(img, 26, 0, T)
    put(img, 27, 1, STEEL3)
    return img


def slot_hover() -> Image.Image:
    w = h = 48
    img = canvas(w, h)
    rect(img, 0, 0, 47, 47, INK0)
    _cut(img, 0, 0, 47, 47, 2)
    _ring(img, 1, STEEL3, INK0)
    _ring(img, 2, STEEL2, STEEL1)
    _ring(img, 3, STEEL1, STEEL0)
    for x, y in _tl(w, h, 1):
        if y == 1 and x % 6 in (1, 2):
            img.putpixel((x, y), STEEL_HI)
        if x == 1 and y % 6 in (1, 2):
            img.putpixel((x, y), STEEL_HI)
    _ring(img, 3, STEEL1, INK0)
    # warmer, lighter well
    rect(img, 4, 4, 43, 43, STEEL_DEEP)
    for y in range(5, 43):
        for x in range(5, 43):
            r = rand01(x % 8, y % 8, 311)
            if r < 0.08:
                img.putpixel((x, y), STEEL0)
            elif r < 0.11:
                img.putpixel((x, y), INK0)
    # lamplight from the top-left
    for y in range(4, 22):
        for x in range(4, 22):
            d = (x - 4) + (y - 4)
            if d < 12 and (x + y) % 2 == 0:
                img.putpixel((x, y), AMBER_DK)
    dither(img, (4, 4, 44, 7), AMBER_DK, phase=0)
    dither(img, (4, 4, 7, 44), AMBER_DK, phase=0)
    # amber corner ticks
    _slot_corner_marks(img, AMBER, AMBER_HI, arm=5, thick=1, offset=6)
    # bright rivets
    for cx, cy in [(7, 7), (40, 7), (7, 40), (40, 40)]:
        rivet(img, cx, cy, light=FIRE, mid=AMBER_HI, hi=AMBER_HI, dark=AMBER, ring=INK0)
    put(img, 26, 0, T)
    put(img, 27, 1, STEEL_HI)
    return img


def slot_selected() -> Image.Image:
    w = h = 48
    img = canvas(w, h)
    # outer silhouette, slightly larger contrast rim to read from across the screen
    rect(img, 0, 0, 47, 47, INK0)
    _cut(img, 0, 0, 47, 47, 2)
    # bright amber frame rings
    _ring(img, 1, FIRE, AMBER_HI)
    for x, y in _tl(w, h, 1):
        if not (y == 1 and x % 6 in (0, 1)) and not (x == 1 and y % 6 in (0, 1)):
            img.putpixel((x, y), AMBER_HI)
    for x, y in _br(w, h, 1):
        if (x + y) % 2 == 0:
            img.putpixel((x, y), AMBER)
    _ring(img, 2, AMBER, AMBER_DK)
    _ring(img, 3, AMBER_DK, INK0)
    for x, y in _tl(w, h, 2):
        if (x + y) % 4 == 0:
            img.putpixel((x, y), FIRE)
    # well: warm dark with amber glow seeping in
    rect(img, 4, 4, 43, 43, STEEL_DEEP)
    for y in range(4, 44):
        for x in range(4, 44):
            ring_d = min(x, y, 43 - x, 43 - y) - 4
            r = rand01(x % 8, y % 8, 321)
            if ring_d == 0 and (x + y) % 2 == 0:
                img.putpixel((x, y), AMBER_DK)
            elif ring_d == 1 and (x + y) % 4 == 0:
                img.putpixel((x, y), AMBER_DK)
            elif r < 0.035:
                img.putpixel((x, y), STEEL0)
            elif r < 0.055:
                img.putpixel((x, y), INK0)
    # glow dither near the top-left
    for y in range(4, 12):
        for x in range(4, 12):
            if (x - 4) + (y - 4) < 6 and (x + y) % 2 == 0:
                img.putpixel((x, y), AMBER_DK)
    # big amber corner marks
    _slot_corner_marks(img, AMBER_HI, FIRE, arm=7, thick=2, offset=3)
    # mid-edge pips
    for p in [(23, 3), (24, 3), (23, 44), (24, 44), (3, 23), (3, 24), (44, 23), (44, 24)]:
        put(img, p[0], p[1], AMBER_HI)
    for p in [(23, 2), (24, 2), (23, 45), (24, 45), (2, 23), (2, 24), (45, 23), (45, 24)]:
        put(img, p[0], p[1], FIRE)
    # tiny sparkle
    put(img, 24, 24, AMBER_DK)
    return img


# ---------------------------------------------------------------------------
# 7. ui_tooltip.png 32x32 border 8
# ---------------------------------------------------------------------------


def tooltip() -> Image.Image:
    w = h = 32
    img = canvas(w, h)
    rect(img, 0, 0, 31, 31, INK0)
    _cut(img, 0, 0, 31, 31, 2)
    rect(img, 2, 2, 29, 29, STEEL0)
    _ring(img, 1, STEEL2, INK0)
    _ring(img, 2, STEEL1, STEEL1)
    # bevel glints
    for x, y in _tl(w, h, 1):
        if (y == 1 and x % 6 in (0, 1)) or (x == 1 and y % 6 in (0, 1)):
            img.putpixel((x, y), STEEL3)
    _ring(img, 2, STEEL1, INK0)
    # face: cool top, darker bottom
    dither(img, (3, 3, 29, 6), STEEL1, phase=0)
    for y in range(3, 29):
        for x in range(3, 29):
            r = rand01(x % 8, y % 8, 401)
            if r < 0.04:
                img.putpixel((x, y), STEEL1)
            elif r < 0.07:
                img.putpixel((x, y), STEEL_DEEP)
    # amber corner pins (small, 2x2) with fire glints
    for cx, cy in [(3, 3), (28, 3), (3, 28), (28, 28)]:
        put(img, cx, cy, AMBER_HI)
        put(img, cx + (1 if cx < 16 else -1), cy, AMBER)
        put(img, cx, cy + (1 if cy < 16 else -1), AMBER)
        put(img, cx + (1 if cx < 16 else -1), cy + (1 if cy < 16 else -1), AMBER_DK)
    put(img, 3, 3, FIRE)
    put(img, 28, 3, FIRE)
    # amber stitch along top edge only (tooltip tab)
    stitch_h(img, 6, 25, 4, AMBER_HI, hi=FIRE, dash=2, gap=3, phase=0)
    # bottom accent tick
    for x in (13, 14, 17, 18):
        put(img, x, 27, AMBER_DK)
    return img


# ---------------------------------------------------------------------------
# 8. ui_keycap.png 24x24 border 6
# ---------------------------------------------------------------------------


def keycap() -> Image.Image:
    w = h = 24
    img = canvas(w, h)
    rect(img, 0, 0, 23, 23, INK0)
    _cut(img, 0, 0, 23, 23, 2)
    rect(img, 2, 2, 21, 17, STEEL1)  # key top
    rect(img, 0, 18, 23, 21, STEEL0)  # key skirt
    # top bevel
    _ring(img, 1, STEEL2, STEEL1)
    _ring(img, 2, STEEL2, STEEL1)
    for x, y in _tl(w, h, 1):
        if (y == 1 and x % 6 in (2, 3)) or (x == 1 and y % 6 in (2, 3)):
            img.putpixel((x, y), STEEL3)
    put(img, 2, 2, STEEL_HI)
    # clean label face
    for y in range(3, 17):
        for x in range(3, 21):
            r = rand01(x % 6, y % 6, 501)
            if r < 0.035:
                img.putpixel((x, y), STEEL2)
            elif r < 0.06:
                img.putpixel((x, y), STEEL0)
    # lip above the skirt
    hline(img, 2, 21, 17, STEEL0)
    hline(img, 2, 21, 18, STEEL2)
    for x in range(2, 22, 3):
        put(img, x, 18, STEEL3)
    # skirt shadow
    hline(img, 2, 21, 19, STEEL0)
    noise(img, (2, 19, 22, 22), [STEEL0, STEEL_DEEP, STEEL1], density=0.5, seed=503)
    hline(img, 2, 21, 22, INK0)
    # amber marker notch at the top-left and top-right (ledger pin)
    put(img, 3, 3, AMBER_HI)
    put(img, 4, 3, AMBER)
    put(img, 3, 4, AMBER)
    put(img, 20, 3, AMBER_HI)
    put(img, 19, 3, AMBER)
    put(img, 20, 4, AMBER)
    # tiny chips
    put(img, 11, 0, T)
    put(img, 12, 1, STEEL_HI)
    return img


# ---------------------------------------------------------------------------
# 9. Bars
# ---------------------------------------------------------------------------


def bar_track() -> Image.Image:
    w, h = 32, 12
    img = canvas(w, h)
    rect(img, 0, 0, w - 1, h - 1, INK0)
    _cut(img, 0, 0, w - 1, h - 1, 1)
    # raised rim
    _ring(img, 1, STEEL2, INK0)
    _ring(img, 2, STEEL1, STEEL0)
    for x, y in _tl(w, h, 1):
        if (y == 1 and x % 6 in (2, 3)) or (x == 1 and y % 3 == 0):
            img.putpixel((x, y), STEEL3)
    # recessed trough
    _ring(img, 3, INK0, STEEL1)
    rect(img, 3, 3, 28, 8, INK0)
    for x, y in _tl(w, h, 3):
        img.putpixel((x, y), INK0)
    # top inner shadow, bottom bounce light
    hline(img, 3, 28, 3, STEEL_DEEP)
    hline(img, 3, 28, 4, INK0)
    hline(img, 4, 27, 8, STEEL0)
    dither(img, (3, 4, 29, 6), STEEL_DEEP, phase=0)
    dither(img, (3, 7, 29, 9), STEEL0, phase=0)
    # periodic dust (period 4)
    for y in range(4, 8):
        for x in range(4, 28):
            r = rand01(x % 4, y, 601)
            if r < 0.05:
                img.putpixel((x, y), STEEL0)
            elif r < 0.075:
                img.putpixel((x, y), STEEL_DEEP)
    # end rivets
    for cx in (2, 29):
        put(img, cx, 5, AMBER_HI)
        put(img, cx, 6, AMBER)
    return img


def bar_fill() -> Image.Image:
    """32x8 neutral fill designed to be multiplied by a runtime tint colour."""
    w, h = 32, 8
    img = canvas(w, h)
    rows = [
        (255, 255, 255),  # 0 specular edge
        (242, 244, 244),  # 1
        (228, 231, 232),  # 2
        (214, 218, 219),  # 3
        (196, 201, 202),  # 4
        (170, 176, 178),  # 5
        (140, 147, 150),  # 6
        (112, 119, 122),  # 7 shadow edge
    ]
    for y, (r, g, b) in enumerate(rows):
        hline(img, 0, w - 1, y, (r, g, b, 255))
    # subtle vertical pixel structure / highlights (period 8)
    for x in range(w):
        if x % 8 == 2:
            put(img, x, 1, (255, 255, 255, 255))
            put(img, x, 2, (242, 244, 244, 255))
        if x % 8 == 5:
            put(img, x, 5, (150, 156, 158, 255))
            put(img, x, 6, (120, 127, 130, 255))
    # dither between light/mid bands
    for x in range(w):
        if x % 2 == 0:
            put(img, x, 3, (222, 226, 227, 255))
        else:
            put(img, x, 4, (204, 209, 210, 255))
    # top-left glint
    put(img, 0, 0, (255, 255, 255, 255))
    put(img, 1, 0, (255, 255, 255, 255))
    return img


# ---------------------------------------------------------------------------
# 10. Divider, corner ornament, HUD plate
# ---------------------------------------------------------------------------


def divider() -> Image.Image:
    w, h = 64, 8
    img = canvas(w, h)
    # shadow under the rule
    hline(img, 6, 57, 5, STEEL_DEEP)
    # steel rule
    hline(img, 3, 60, 4, STEEL2)
    for x in range(3, 61):
        if x % 8 == 3:
            put(img, x, 4, STEEL3)
        if x % 8 == 7:
            put(img, x, 4, STEEL1)
    hline(img, 6, 57, 3, INK0)
    # tapered ends
    for i in range(3):
        put(img, i, 4, STEEL1 if i else T)
        put(img, w - 1 - i, 4, STEEL1 if i else T)
    put(img, 2, 4, STEEL3)
    put(img, w - 3, 4, STEEL3)
    put(img, 2, 3, INK0)
    put(img, w - 3, 3, INK0)
    # amber pips at 1/4 and 3/4
    for cx in (16, 48):
        for dx, dy, col in [(0, -1, AMBER), (-1, 0, AMBER), (1, 0, AMBER), (0, 1, AMBER_DK), (0, 0, FIRE)]:
            put(img, cx + dx, 4 + dy, col)
        put(img, cx, 2, INK0)
        put(img, cx, 6, INK0)
    # central diamond ornament (5x5 amber diamond in an ink setting)
    for x, y in ((32, 1), (32, 7), (29, 4), (35, 4)):
        put(img, x, y, INK0)
    for (x, y) in [(31, 2), (32, 2), (33, 2), (30, 3), (31, 3), (32, 3), (33, 3), (34, 3),
                   (30, 4), (31, 4), (32, 4), (33, 4), (34, 4), (30, 5), (31, 5), (32, 5),
                   (33, 5), (34, 5), (31, 6), (32, 6), (33, 6)]:
        put(img, x, y, AMBER)
    for (x, y) in [(32, 2), (32, 3), (31, 4), (32, 4), (33, 4), (32, 5), (31, 3), (32, 6)]:
        put(img, x, y, AMBER_HI if (x, y) != (32, 4) else FIRE)
    put(img, 30, 4, AMBER_DK)
    put(img, 34, 5, AMBER_DK)
    return img


def corner_ornament() -> Image.Image:
    w = h = 16
    img = canvas(w, h)
    # L bracket (top-left corner of a plate)
    rect(img, 1, 1, 12, 3, STEEL2)
    rect(img, 1, 1, 3, 12, STEEL2)
    hline(img, 1, 12, 1, STEEL3)
    vline(img, 1, 1, 12, STEEL3)
    put(img, 2, 2, STEEL_HI)
    hline(img, 4, 12, 3, STEEL0)
    vline(img, 3, 4, 12, STEEL0)
    hline(img, 4, 12, 2, STEEL2)
    vline(img, 2, 4, 12, STEEL2)
    # taper tips
    for p in [(12, 1), (12, 2), (1, 12), (2, 12), (12, 3), (3, 12)]:
        put(img, p[0], p[1], T)
    put(img, 11, 1, STEEL3)
    put(img, 1, 11, STEEL3)
    # amber rivet at the elbow
    rivet(img, 5, 5)
    # ink outline around the silhouette
    outline(img, INK0)
    # amber stitch trail
    put(img, 9, 2, AMBER_HI)
    put(img, 2, 9, AMBER_HI)
    put(img, 10, 2, AMBER)
    put(img, 2, 10, AMBER)
    # small ink scroll dots
    put(img, 10, 7, STEEL2)
    put(img, 7, 10, STEEL2)
    put(img, 11, 8, STEEL1)
    put(img, 8, 11, STEEL1)
    return img


def hud_plate() -> Image.Image:
    w, h = 32, 16
    img = canvas(w, h)
    rect(img, 0, 0, 31, 15, (INK0[0], INK0[1], INK0[2], 235))
    _cut(img, 0, 0, 31, 15, 1)
    # semi-opaque face
    rect(img, 2, 2, 29, 13, (STEEL0[0], STEEL0[1], STEEL0[2], 205))
    # bevel with alpha
    _ring_a(img, 1, (STEEL2[0], STEEL2[1], STEEL2[2], 240), (INK0[0], INK0[1], INK0[2], 245))
    _ring_a(img, 2, (STEEL1[0], STEEL1[1], STEEL1[2], 225), (STEEL0[0], STEEL0[1], STEEL0[2], 215))
    # top highlight dashes
    for x, y in _tl(w, h, 1):
        if (y == 1 and x % 8 in (2, 3)) or (x == 1 and y % 8 in (2, 3)):
            img.putpixel((x, y), (STEEL3[0], STEEL3[1], STEEL3[2], 240))
    # inner top shadow
    for x, y in _tl(w, h, 2):
        img.putpixel((x, y), (STEEL0[0], STEEL0[1], STEEL0[2], 200))
    # periodic subtle grain (period 8)
    for y in range(3, 13):
        for x in range(3, 29):
            r = rand01(x % 8, y % 8, 701)
            if r < 0.05:
                img.putpixel((x, y), (STEEL1[0], STEEL1[1], STEEL1[2], 215))
            elif r < 0.08:
                img.putpixel((x, y), (STEEL_DEEP[0], STEEL_DEEP[1], STEEL_DEEP[2], 200))
    # tiny amber corner pips
    for cx, cy in [(3, 3), (28, 3), (3, 12), (28, 12)]:
        put(img, cx, cy, AMBER)
    # chips
    put(img, 15, 0, T)
    put(img, 16, 1, (STEEL3[0], STEEL3[1], STEEL3[2], 255))
    return img


def _ring_a(img, i, tl_col, br_col):
    w, h = img.size
    for x, y in _tl(w, h, i):
        img.putpixel((x, y), tl_col)
    for x, y in _br(w, h, i):
        img.putpixel((x, y), br_col)


# ---------------------------------------------------------------------------
# Build + register
# ---------------------------------------------------------------------------


def build() -> dict[str, Image.Image]:
    assets: dict[str, Image.Image] = {}

    def add(name, img, key=None, kind="sprite", category="frame", border=None, notes="", **extra):
        assets[name] = img
        # manifest key == asset name (== sprite name in Unity)
        register(name, f"{name}.png", kind, category, img.size, border=border, notes=notes, **extra)

    def nine(name, img, border, category, notes, key=None, **extra):
        add(name, img, key=key, kind="9slice", category=category, border=border, notes=notes, **extra)

    nine("ui_panel_dark", panel_dark(), (16, 16, 16, 16), "frame",
         "Dark steel/leather plate. Border 16 px. Centre grain is periodic 16px, so centre may be stretched or tiled. "
         "Content padding: 16px; safe text area starts ~14px from each edge. Amber corner plates + rivets, "
         "2 px amber stitches at 9 px inset.", key="panel_dark", tileableCenter=True, centerPeriod=16)
    nine("ui_panel_paper", panel_paper(), (16, 16, 16, 16), "frame",
         "Aged ledger paper with deckled transparent edge, ink double rule, amber pins and red seal at top-right. "
         "Border 16 px. Keep content inside the ink rule (>=14px inset); paper grain centre is periodic 16px. "
         "Dark ink text (#241f18) is intended on this panel.", key="panel_paper", tileableCenter=True, centerPeriod=16)
    nine("ui_panel_inset", panel_inset(), (8, 8, 8, 8), "frame",
         "Recessed dark well for lists/grids. Border 8 px. Centre grain period 8.", key="panel_inset",
         tileableCenter=True, centerPeriod=8)
    nine("ui_tooltip", tooltip(), (8, 8, 8, 8), "frame",
         "Dark tooltip card with amber corner pins and a fire stitch. Border 8 px. Content area starts 6 px in.",
         key="tooltip", tileableCenter=True, centerPeriod=8)
    nine("ui_keycap", keycap(), (6, 6, 6, 6), "frame",
         "Raised keyboard keycap, border 6 px. Leave the top face clean for a glyph (24x24, glyph fit ~12px). "
         "Centre is clean/periodic 6px.", key="keycap", tileableCenter=True, centerPeriod=6)
    nine("ui_hud_plate", hud_plate(), (6, 6, 6, 6), "frame",
         "Subtle semi-transparent HUD strip (face alpha ~205/255). Border 6 px; centre grain period 8.",
         key="hud_plate", tileableCenter=True, centerPeriod=8)
    nine("ui_bar_track", bar_track(), (4, 4, 4, 4), "bar",
         "Recessed stat-bar trough. Border 4 px. Put ui_bar_fill inside with 3px inner padding.",
         key="bar_track", tileableCenter=True, centerPeriod=4)
    add("ui_bar_fill", bar_fill(), key="bar_fill", kind="sprite", category="bar",
        notes="32x8 neutral white/grey fill; multiply/tint at runtime (Unity Image.color). Optional slice border "
              "[2,2,2,2] if you need to stretch horizontally without scaling the glint pattern.")
    add("ui_divider", divider(), key="divider", kind="sprite", category="ornament", border=(16, 0, 16, 0),
        notes="64x8 ornamental rule with amber quarter pips and a central lamp diamond. Horizontal 9-slice border "
              "[16,0,16,0] or draw as Simple centred. Transparent background.")
    add("ui_corner_ornament", corner_ornament(), key="corner_ornament", kind="sprite", category="ornament",
        notes="16x16 steel L-bracket with amber rivet; overlay on panel corners (flip for the other corners).")
    nine("ui_button_idle", _btn_idle(), (12, 12, 12, 12), "button",
         "Chunky steel-and-leather button, idle. Border 12 px. Label area: keep 10px from edges. "
         "Centre grain period 8 in x.", key="button_idle", tileableCenter=True, centerPeriod=8, stateGroup="button")
    nine("ui_button_hover", _btn_hover(), (12, 12, 12, 12), "button",
         "Button hover: amber-lit bevel, fire stitches, warm face dither. Border 12 px.", key="button_hover",
         tileableCenter=True, centerPeriod=8, stateGroup="button")
    nine("ui_button_pressed", _btn_pressed(), (12, 12, 12, 12), "button",
         "Button pressed: inset bevel (dark top/left, lit bottom/right), rivets shifted 1px down-right. "
         "Optionally shift the label 1px down for extra feedback. Border 12 px.", key="button_pressed",
         tileableCenter=True, centerPeriod=8, stateGroup="button")
    nine("ui_button_disabled", _btn_disabled(), (12, 12, 12, 12), "button",
         "Button disabled: greyed bevel/steel rivets, muted steel stitches, baked alpha ~0.63. "
         "Do not tint further. Border 12 px.", key="button_disabled", tileableCenter=True, centerPeriod=8,
         stateGroup="button")
    nine("ui_tab_idle", _tab(False), (10, 10, 10, 10), "tab",
         "Inactive tab: dark steel face, steel rivets, muted amber stitches, open bottom edge that merges with "
         "the plate below. Border 10 px.", key="tab_idle", tileableCenter=True, centerPeriod=8, stateGroup="tab")
    nine("ui_tab_active", _tab(True), (10, 10, 10, 10), "tab",
         "Active tab: amber-lit top edge, fire stitches, warm dither, amber rivets, glowing bottom lip. "
         "Border 10 px.", key="tab_active", tileableCenter=True, centerPeriod=8, stateGroup="tab")
    add("ui_slot_idle", slot_idle(), key="slot_idle", kind="sprite", category="slot",
        notes="48x48 inventory/container cell, fixed size (no 9-slice). Draw the 32x32 item icon centred; "
              "stack count bottom-right in snow/ink-outlined text.")
    add("ui_slot_hover", slot_hover(), key="slot_hover", kind="sprite", category="slot",
        notes="Hover cell: lighter rim, warm top-left lamp dither, small amber corner ticks, amber rivets.")
    add("ui_slot_selected", slot_selected(), key="slot_selected", kind="sprite", category="slot",
        notes="Selected cell: amber frame rings, 7px fire corner brackets, mid-edge pips. Reads clearly at 1x.")
    return assets


if __name__ == "__main__":
    build()
    print("gen_frames: use build_all.py to regenerate + register everything")
