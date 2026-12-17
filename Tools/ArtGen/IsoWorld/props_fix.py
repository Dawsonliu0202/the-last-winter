"""Rebuilt flat-placeholder props (二批次): ATM kiosk, trash bin, circus arch, ferris wheel.

These four PNGs used to be 4-6 colour flat placeholders.  They are redrawn
here as proper 2:1 isometric pixel props with the shared toolkit:

    prop_atm_kiosk     80x112   recessed ATM booth
    prop_trash_bin     64x72    municipal ribbed metal bin
    prop_circus_arch  192x160   abandoned circus entrance arch
    prop_ferris_wheel 192x192   abandoned ferris wheel

Everything is hard-pixel: palette colours only, alpha 0 or 255, ordered
dithering for the shading ramps, 1px OUTLINE silhouette.  Bottom-centre of
each canvas is the base anchor, like every other prop in this pack.
Ground shadows are laid down *after* the outline pass so the dithered shadow
never gets chewed into a solid black slab.
"""

from __future__ import annotations

import math

from palette import *
from pixelkit import Canvas, rnd, bayer, dither, add_outline
from iso import snoise, fbm
from propkit import prop, shadow_diamond, shadow_ellipse, box, paint_face, put_face, top_uv, snow_top


# =========================================================================== #
#  3x5 glyphs (ATM screen / bin stencil / arch plaque)
# =========================================================================== #
_GLYPH = {
    "0": ("###", "#.#", "#.#", "#.#", "###"),
    "1": (".#.", "##.", ".#.", ".#.", "###"),
    "2": ("###", "..#", "###", "#..", "###"),
    "3": ("###", "..#", ".##", "..#", "###"),
    "5": ("###", "#..", "###", "..#", "###"),
    "6": ("###", "#..", "###", "#.#", "###"),
    "8": ("###", "#.#", "###", "#.#", "###"),
    "A": (".#.", "#.#", "###", "#.#", "#.#"),
    "B": ("##.", "#.#", "##.", "#.#", "##."),
    "C": (".##", "#..", "#..", "#..", ".##"),
    "D": ("##.", "#.#", "#.#", "#.#", "##."),
    "E": ("###", "#..", "##.", "#..", "###"),
    "I": ("###", ".#.", ".#.", ".#.", "###"),
    "K": ("#.#", "#.#", "##.", "#.#", "#.#"),
    "L": ("#..", "#..", "#..", "#..", "###"),
    "M": ("#.#", "###", "###", "#.#", "#.#"),
    "N": ("#.#", "###", "###", "#.#", "#.#"),
    "O": ("###", "#.#", "#.#", "#.#", "###"),
    "R": ("###", "#.#", "##.", "#.#", "#.#"),
    "S": (".##", "#..", ".#.", "..#", "##."),
    "T": ("###", ".#.", ".#.", ".#.", ".#."),
    "U": ("#.#", "#.#", "#.#", "#.#", "###"),
    "W": ("#.#", "#.#", "###", "###", "#.#"),
    "$": ("...", ".#.", "###", ".#.", "..."),
    "-": ("...", "...", "###", "...", "..."),
    " ": ("...", "...", "...", "...", "..."),
}


# =========================================================================== #
#  shared helpers
# =========================================================================== #
def _ramp(cols, lit, x, y, ox=1, oy=2, soft=0.30):
    """Pick a step from a fixed palette ladder; only the step edge is dithered."""
    n = len(cols) - 1
    v = max(0.0, min(1.0, lit)) * n
    i = int(math.floor(v))
    if i >= n:
        return cols[n]
    f = v - i
    if f > 1.0 - soft:
        return cols[i + 1] if bayer(x, y, ox, oy) < (f - (1.0 - soft)) / soft else cols[i]
    return cols[i]


def _face_text(cv, b, side, lx0, h_bottom, text, color, dark=False):
    """3x5 glyphs on an iso box face (h_bottom = bottom row of the glyphs)."""
    lx = lx0
    for ch in text.upper():
        g = _GLYPH.get(ch, _GLYPH[" "])
        for gy, row in enumerate(g):
            for gx, bit in enumerate(row):
                if bit == "#":
                    put_face(cv, b, side, lx + gx, h_bottom + (4 - gy), color, dark=dark)
        lx += 4
    return lx


def _plane_text(cv, x, y, text, color, shadow=None):
    """3x5 glyphs straight on the canvas (top-left at x, y)."""
    cx = x
    for ch in text.upper():
        g = _GLYPH.get(ch, _GLYPH[" "])
        for gy, row in enumerate(g):
            for gx, bit in enumerate(row):
                if bit == "#":
                    if shadow is not None:
                        cv.put(cx + gx + 1, y + gy + 1, shadow)
                    cv.put(cx + gx, y + gy, color)
        cx += 4
    return cx


def _snow_ledge(cv, x0, x1, y0, slope, seed, max_h=3):
    """A continuous hard-pixel snow lip hugging a 2:1 ground edge.

    (y0 + slope * (x - x0)) is the ground line; snow always lays at least one
    row there and heaps up to max_h rows where the noise is high.
    """
    step = 1 if x1 >= x0 else -1
    for x in range(x0, x1 + step, step):
        yg = y0 + slope * (x - x0)
        n = fbm(x * 1.4, yg * 0.8, seed, 4.0, 2)
        hgt = 1 + int(round((max_h - 1) * max(0.0, n - 0.34) * 1.6))
        for i in range(hgt):
            yy = int(round(yg)) + 1 - i
            if cv.get(x, yy)[3] != 0:
                continue
            c = SNOW_HI if i == hgt - 1 else (SNOW_MID if i else SNOW_DIM)
            cv.put(x, yy, c)


def _shadow_ellipse_more(cv, cx, cy, rx, ry, dens=0.72):
    """Second dither pass over a ground ellipse so the shadow reads solid.

    propkit.shadow_ellipse leaves a fairly sparse stipple on big props; this
    pass uses the other half of the Bayer matrix, so the union is a dense
    dappled patch whose rim stays ragged (still hard pixels, still 2 tones).
    """
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            dx = (x + 0.5 - cx) / rx
            dy = (y + 0.5 - cy) / ry
            r2 = dx * dx + dy * dy
            if r2 > 1.0 or cv.get(x, y)[3] != 0:
                continue
            if bayer(x, y, 0, 0) < dens * (1.0 - 0.35 * r2):
                cv.put(x, y, NIGHT if bayer(x, y, 1, 3) < 0.5 else SLATE_0)


def _beam(cv, x0, y0, x1, y1, c, hi, lo, thick=1):
    """A slim hard-edged metal beam: body + lit upper edge + dark lower edge."""
    n = int(max(abs(x1 - x0), abs(y1 - y0)) * 1.4) + 1
    for i in range(n + 1):
        t = i / n
        x = int(round(x0 + (x1 - x0) * t))
        y = int(round(y0 + (y1 - y0) * t))
        for k in range(thick):
            cv.put(x, y + k, c)
        cv.put(x, y + thick, lo)
        cv.put(x - 1, y - 1, hi)


# =========================================================================== #
#  ATM KIOSK  80 x 112
# =========================================================================== #
@prop("prop_atm_kiosk")
def prop_atm_kiosk():
    cv = Canvas(80, 112)

    # ---- concrete plinth (2:1 iso box, base anchor at 40,111) --------------
    b_pl = box(cv, 40, 109, 32, 28, 8,
               CONCRETE_LT, CONCRETE_HI, CONCRETE,
               outline=OUTLINE, shadow=False)

    # snow crust on the plinth top: only the outer rim survives the cabinet
    for y in range(68, 103):
        for x in range(4, 72):
            uv = top_uv(b_pl, x, y)
            if not uv or not (0.0 <= uv[0] <= 1.0 and 0.0 <= uv[1] <= 1.0):
                continue
            rim = min(uv[0], 1.0 - uv[0], uv[1], 1.0 - uv[1])
            if rim < 0.16 and fbm(x, y, 711, 3.6, 2) > 0.38:
                c = SNOW_MID if bayer(x, y, 1, 2) < 0.6 else SNOW_HI
                if rim < 0.06:
                    c = SNOW_DIM
                cv.put(x, y, c)

    # ---- metal cabinet ----------------------------------------------------
    w, d, h = 24, 20, 64
    b = box(cv, 40, 97, w, d, h, METAL_HI, METAL_HI, METAL_D,
            outline=OUTLINE, shadow=False)

    # ---- lit (SW) face: screen, keypad, dispenser, card reader -------------
    def left(lx, hh):
        if hh == 0:
            return OUTLINE
        # painted dark casing, subtly lit from the upper left
        c = METAL_HI
        if lx % 7 == 0 or hh % 21 == 0:
            c = METAL
        elif bayer(lx, hh, 1, 2) < 0.16:
            c = METAL
        if lx >= w - 2:
            c = METAL_LT if lx == w - 1 else METAL_HI
        if hh >= h - 2:                                   # hard rim under the cap
            c = METAL_LT if hh == h - 1 else METAL_HI
        # --- hood / sign strip above the screen ---
        if 2 <= lx <= 21 and 58 <= hh <= 62:
            c = SLATE_0 if hh < 62 else METAL_D
            if hh == 58:
                c = METAL
        # --- recessed screen frame ---
        if 2 <= lx <= 21 and 33 <= hh <= 57:
            c = METAL_D
            if lx in (2, 21) or hh in (33, 57):
                c = SLATE_0
            if lx == 2:
                c = METAL_HI
        # --- amber screen (dark glass, bright readout) ---
        if 4 <= lx <= 19 and 35 <= hh <= 55:
            c = AMBER_D if hh > 40 else dither(lx, hh, 0.5, WARM_D, AMBER_D)
            if lx in (4, 19) or hh in (35, 55):
                c = WARM_D
            if hh >= 54:
                c = AMBER if bayer(lx, hh, 2, 1) < 0.5 else AMBER_D
                if lx >= 17:
                    c = AMBER_HI
        # --- shelf under the screen ---
        if 3 <= lx <= 20 and 30 <= hh <= 32:
            c = METAL_LT if hh == 32 else METAL
        # --- keypad recess ---
        if 4 <= lx <= 17 and 15 <= hh <= 28:
            c = METAL_D
            if lx in (4, 17) or hh in (15, 28):
                c = SLATE_0
            if hh == 28:
                c = METAL_HI
        # --- card reader slot (vertical) ---
        if 19 <= lx <= 21 and 17 <= hh <= 26:
            c = OUTLINE if lx == 20 else METAL
            if lx == 19:
                c = METAL_LT
        return c

    paint_face(cv, b, "L", left)

    # rust weeps down the very bottom of the lit face
    for lx in range(0, w):
        for hh in range(0, 6):
            if fbm(lx * 1.1, hh * 1.4, 721, 3.4, 2) > 0.56 and rnd(lx, hh, 723) < 0.6:
                put_face(cv, b, "L", lx, hh, RUST if bayer(lx, hh, 2, 1) < 0.5 else RUST_D)

    # screen readout: amount, balance bar, prompt dots
    _face_text(cv, b, "L", 6, 48, "$50", AMBER_HI)
    for lx in range(5, 17):                       # balance bar
        put_face(cv, b, "L", lx, 44, AMBER_HI if lx < 13 else AMBER_D)
        put_face(cv, b, "L", lx, 43, AMBER if lx < 13 else AMBER_D)
    for lx in (6, 9, 12):                         # prompt dots
        put_face(cv, b, "L", lx, 39, AMBER)
    put_face(cv, b, "L", 17, 51, FIRE)            # cursor cell
    put_face(cv, b, "L", 17, 50, AMBER_HI)
    put_face(cv, b, "L", 18, 37, GREEN_HI)        # online LED

    # keypad: 3 x 3 chunky keys with a lit top-left edge
    for row in range(3):
        for col in range(3):
            kx = 5 + col * 4
            ky = 17 + row * 4
            for i in range(3):
                put_face(cv, b, "L", kx + i, ky, METAL_LT)
                put_face(cv, b, "L", kx + i, ky + 1, METAL_HI if i < 2 else METAL)
            put_face(cv, b, "L", kx + 2, ky, METAL_HI)
    put_face(cv, b, "L", 14, 25, GREEN_HI)        # enter key

    # card reader LED + cash dispenser (after the rust: stays crisp)
    put_face(cv, b, "L", 20, 27, TEAL)
    put_face(cv, b, "L", 20, 16, TEAL_D)
    for lx in range(5, 17):
        put_face(cv, b, "L", lx, 10, METAL_LT)    # dispenser lip
        put_face(cv, b, "L", lx, 9, METAL_HI)
        put_face(cv, b, "L", lx, 8, SLATE_0)
        put_face(cv, b, "L", lx, 7, OUTLINE)
    put_face(cv, b, "L", 18, 9, AMBER)            # dispenser lamp
    put_face(cv, b, "L", 18, 8, AMBER_D)

    # "ATM" on the hood sign
    _face_text(cv, b, "L", 6, 58, "ATM", AMBER_HI)

    # ---- shaded (SE) face: service door, louvres, stencil ------------------
    def right(lx, hh):
        if hh == 0:
            return OUTLINE
        if hh >= h - 2:
            return METAL if hh == h - 1 else METAL_HI
        c = METAL if bayer(lx, hh, 3, 2) < 0.3 else METAL_HI
        # louvre block up top
        if 4 <= lx <= 15 and 52 <= hh <= 57:
            c = SLATE_0 if hh % 2 == 0 else METAL_HI
        # service door
        if 3 <= lx <= 16 and 4 <= hh <= 44:
            c = METAL if bayer(lx, hh, 1, 3) < 0.4 else METAL_HI
            if lx in (3, 16) or hh in (4, 44):
                c = SLATE_0
            if lx == 4 or hh == 43:
                c = METAL_HI
            if hh in (12, 26, 40) and lx == 5:
                c = METAL_LT
            if hh in (12, 26, 40) and lx == 6:
                c = METAL
        # grime wash + rust creeping up from the ground
        if hh < 9 and rnd(lx, hh, 731) < 0.42:
            c = RUST_D if bayer(lx, hh, 2, 1) < 0.6 else RUST
        if hh < 4 and rnd(lx, hh, 733) < 0.5:
            c = RUST_D
        return c

    paint_face(cv, b, "R", right, dark=True)
    _face_text(cv, b, "R", 7, 22, "ATM", PLASTER_HI, dark=True)

    # ---- snow on the cabinet cap ------------------------------------------
    def top_metal(x, y, u, v):
        c = METAL_D if bayer(x, y, 1, 2) < 0.6 else SLATE_1
        if min(u, 1 - u, v, 1 - v) < 0.09:
            c = METAL_HI
        return c

    snow_top(cv, b, 741, cover=0.66, base_show=top_metal)

    # a snow lip spilling over the cap edges
    for lx in range(2, 22):
        if rnd(lx, 5, 743) < 0.55:
            put_face(cv, b, "L", lx, h - 1, SNOW_MID)
        if rnd(lx, 7, 745) < 0.28:
            put_face(cv, b, "L", lx, h - 2, SNOW_DIM)
    for lx in range(3, 18):
        if rnd(lx, 5, 747) < 0.4:
            put_face(cv, b, "R", lx, h - 1, SNOW_MID, dark=True)

    add_outline(cv, OUTLINE, alpha_min=200)

    # ---- ground snow + shadow (shadow last: keeps the dither clean) --------
    _snow_ledge(cv, 6, 40, 94.0, 0.5, 751, max_h=3)
    _snow_ledge(cv, 66, 40, 96.0, -0.5, 753, max_h=3)
    shadow_diamond(cv, 40, 109, 32, 28, grow=3.2, dens=0.6, dx=1.0)
    _shadow_ellipse_more(cv, 40, 104, 24.0, 9.0, dens=0.62)
    return cv


# =========================================================================== #
#  TRASH BIN  64 x 72
# =========================================================================== #
@prop("prop_trash_bin")
def prop_trash_bin():
    cv = Canvas(64, 72)

    cx = 31.5
    cy_top, cy_bot = 24.0, 56.0
    rx, ry = 17.0, 8.5

    # ---- ribbed metal body (elliptical cylinder, 2:1 caps) ----------------
    for y in range(int(cy_top - ry) - 1, int(cy_bot + ry) + 2):
        for x in range(0, 64):
            dx = (x + 0.5 - cx) / rx
            if abs(dx) > 1.0:
                continue
            if y < cy_top:
                if dx * dx + ((y + 0.5 - cy_top) / ry) ** 2 > 1.0:
                    continue
            elif y > cy_bot:
                if dx * dx + ((y + 0.5 - cy_bot) / ry) ** 2 > 1.0:
                    continue
            # base metal, lit from the upper left
            if dx < -0.60:
                c = METAL_LT
            elif dx < -0.22:
                c = METAL_HI
            elif dx < 0.30:
                c = METAL
            else:
                c = METAL_D
            # vertical corrugation wrapping round the drum (asin -> even in 3D)
            s = math.asin(max(-1.0, min(1.0, dx))) / math.pi + 0.5
            f = s * 9.0 - int(s * 9.0)
            if f < 0.20:
                c = METAL_D
            elif f > 0.78:
                c = METAL_HI if dx < 0.35 else METAL
            # pressed hoops
            if y in (30, 40, 50):
                c = METAL_D
            elif y in (31, 41, 51):
                c = METAL_LT if bayer(x, y, 1, 2) < 0.55 else METAL_HI
            # rim
            if y <= cy_top + 1:
                c = METAL_HI if y <= cy_top - 1 else METAL
            # rust eating the base and the wet side
            if y > 46 and rnd(x, y, 861) < 0.34:
                c = RUST_D if bayer(x, y, 1, 3) < 0.55 else RUST
            if y > 53 and rnd(x, y, 863) < 0.5:
                c = RUST_D if bayer(x, y, 2, 1) < 0.5 else RUST
            if dx > 0.62 and y > 34 and rnd(x, y, 865) < 0.16:
                c = RUST_D
            cv.put(x, y, c)

    # ---- open mouth, lined with a black plastic bag -----------------------
    cv.fill_ellipse(cx, cy_top, rx, ry, METAL_HI)
    cv.ellipse_outline(cx, cy_top, rx, ry, METAL_D)
    cv.fill_ellipse(cx - 0.3, cy_top + 0.6, rx - 1.8, ry - 0.9, SLATE_1)
    # solid bag surface (no gaps: add_outline would speckle transparent holes)
    cv.fill_ellipse(cx - 0.8, cy_top + 0.8, rx - 2.6, ry - 1.2, SLATE_0)
    for y in range(int(cy_top - ry), int(cy_top + ry) + 2):
        for x in range(int(cx - rx), int(cx + rx) + 2):
            d = ((x + 0.5 - (cx - 0.8)) / (rx - 2.6)) ** 2 + \
                ((y + 0.5 - (cy_top + 0.8)) / (ry - 1.2)) ** 2
            if d > 1.0:
                continue
            n = fbm(x * 1.5, y * 1.9, 871, 3.2, 2)
            c = SLATE_0
            if n > 0.46:
                c = SLATE_1
            if n > 0.64:
                c = SLATE_2
            if n < 0.30:
                c = NIGHT
            if d > 0.84:
                c = SLATE_0 if bayer(x, y, 1, 2) < 0.5 else NIGHT
            cv.put(x, y, c)
    # folds in the plastic
    for (fx0, fy0, fx1, fy1) in ((20, 22, 27, 26), (26, 20, 33, 24), (22, 28, 30, 25)):
        cv.line(fx0, fy0, fx1, fy1, NIGHT)
    for (fx0, fy0, fx1, fy1) in ((22, 21, 28, 24), (28, 19, 34, 22)):
        cv.line(fx0, fy0, fx1, fy1, SLATE_2)
    # bulging bag spilling over the left rim + its knot
    for i in range(0, 14):
        for k in range(0, 13):
            bx = 16 + i
            by = 11 + k
            t = ((bx + 0.5 - 23.0) / 8.2) ** 2 + ((by + 0.5 - 18.6) / 6.8) ** 2
            if t > 1.0:
                continue
            n = fbm(bx * 1.4, by * 1.7, 873, 3.0, 2)
            c = NIGHT
            if n > 0.46:
                c = SLATE_0
            if n > 0.64:
                c = SLATE_1
            if t > 0.86:
                c = NIGHT
            cv.put(bx, by, c)
    for (i, k, c) in ((22, 10, SLATE_0), (23, 10, SLATE_1), (21, 11, SLATE_0), (24, 11, NIGHT),
                      (22, 12, NIGHT), (23, 12, SLATE_0), (25, 12, SLATE_1), (20, 13, NIGHT)):
        cv.put(i, k, c)

    # ---- lid, knocked askew (tilted ellipse resting on the right rim) -----
    lx, ly = 37.0, 13.0
    lrx, lry = 19.0, 7.2
    for y in range(3, 28):
        for x in range(13, 62):
            t = (x + 0.5 - lx) / lrx
            if abs(t) > 1.0:
                continue
            yc = ly + 2.0 * t                      # right side sags
            dy = (y + 0.5 - yc) / lry
            d2 = t * t + dy * dy
            if d2 > 1.0:
                continue
            c = METAL
            if d2 > 0.80:
                c = METAL_D
            elif d2 > 0.52:
                c = METAL
            elif d2 > 0.22:
                c = METAL_HI
            else:
                c = METAL_LT
            if 0.70 < d2 <= 0.80 and t < 0.3:
                c = METAL_LT if bayer(x, y, 2, 1) < 0.6 else METAL_HI
            if d2 > 0.93:
                c = OUTLINE if bayer(x, y, 1, 2) < 0.5 else METAL_D
            if rnd(x, y, 881) < 0.09:
                c = RUST_D if bayer(x, y, 1, 1) < 0.5 else RUST
            if d2 > 0.45 and snoise(x * 0.5, y * 0.6, 883, 3.0) > 0.74:
                c = METAL_D
            cv.put(x, y, c)
    # lid handle knob
    for (x, y, c) in [(36, 11, METAL_D), (37, 11, METAL_LT), (38, 11, METAL_HI),
                      (36, 12, METAL_D), (37, 12, METAL_HI), (38, 12, METAL),
                      (39, 12, METAL_D), (35, 12, METAL_D), (37, 13, METAL_D)]:
        cv.put(x, y, c)

    # ---- a small patch of snow on the lid ---------------------------------
    for y in range(3, 16):
        for x in range(15, 54):
            t = (x + 0.5 - lx) / lrx
            yc = ly + 2.0 * t
            d2 = t * t + ((y + 0.5 - yc) / lry) ** 2
            if d2 > 0.62 or x > 40:
                continue
            c = cv.get(x, y)
            if c[3] == 0 or c not in (METAL, METAL_HI, METAL_LT):
                continue
            n = fbm(x * 1.3, y * 1.5, 891, 3.6, 2)
            if n > 0.50:
                cv.put(x, y, SNOW_HI if n > 0.60 else SNOW_MID)
            elif n > 0.44 and bayer(x, y, 2, 2) < 0.5:
                cv.put(x, y, SNOW_DIM)

    # ---- side handle (left) ---------------------------------------------
    for y in range(32, 46):
        cv.put(12, y, METAL_D)
        cv.put(13, y, METAL_LT if 33 <= y <= 44 else METAL_D)
        cv.put(14, y, METAL_D)
    cv.put(13, 31, METAL_D)
    cv.put(12, 32, METAL_HI)
    cv.put(12, 45, METAL_D)
    cv.put(13, 46, OUTLINE)
    cv.put(11, 34, METAL_LT)
    cv.put(11, 43, METAL_LT)
    for y in (33, 44):
        cv.put(15, y, METAL_D)
        cv.put(16, y, METAL_HI)

    # ---- icicles hung from the lid's front rim --------------------------
    for ix in range(20, 52):
        if rnd(ix, 2, 905) < 0.45:
            continue
        y = 4
        while y < 30 and cv.get(ix, y)[3] == 0:
            y += 1
        while y < 34 and cv.get(ix, y)[3]:
            y += 1
        n = 1 + int(rnd(ix, 3, 907) * 3)
        for k in range(n):
            if cv.get(ix, y + k)[3]:
                break
            cv.put(ix, y + k, ICE_HI if k == 0 else (GLASS_HI if k < n - 1 else ICE))

    # ---- faded municipal stencil ----------------------------------------
    _plane_text(cv, 17, 36, "WASTE", PLASTER_HI, shadow=METAL_D)

    # ---- snow packed at the foot (the base ring is almost flat) ----------
    _snow_ledge(cv, 15, 48, 64.0, 0.0, 897, max_h=2)

    add_outline(cv, OUTLINE, alpha_min=205)
    shadow_ellipse(cv, 32, 64, 22.0, 4.8, dens=0.58)
    _shadow_ellipse_more(cv, 32, 64, 22.0, 4.8, dens=0.70)
    return cv


# =========================================================================== #
#  CIRCUS ARCH  192 x 160
# =========================================================================== #
@prop("prop_circus_arch")
def prop_circus_arch():
    cv = Canvas(192, 160)

    CX, SPRING = 92.0, 96.0
    R_OUT, R_IN = 66.0, 45.0
    X0, X1 = 12, 172
    GROUND = 148
    DEP = 14

    def outer_top(fx):
        t = (fx - CX) / R_OUT
        if abs(t) >= 1.0:
            return SPRING
        return SPRING - R_OUT * math.sqrt(1.0 - t * t)

    def inner_top(fx):
        t = (fx - CX) / R_IN
        if abs(t) >= 1.0:
            return SPRING
        return SPRING - R_IN * math.sqrt(1.0 - t * t)

    def solid(fx, fy):
        if fx < X0 or fx > X1 + 1:
            return False
        if fy > GROUND + 1 or fy < outer_top(fx):
            return False
        if abs(fx - CX) < R_IN and fy > inner_top(fx):
            return False
        return True

    front = set()
    for y in range(0, GROUND + 1):
        for x in range(X0, X1 + 1):
            if solid(x + 0.5, y + 0.5):
                front.add((x, y))

    top_of = {}
    for (x, y) in front:
        if x not in top_of or y < top_of[x]:
            top_of[x] = y

    REDS = (RUST_D, RED_D, RED, RED_HI)
    CREAMS = (PLASTER, MASK_SH, MASK, MASK_HI)

    def stripe_of(fx, fy):
        if fy <= SPRING:
            ang = math.atan2(SPRING - fy, fx - CX)          # 0..pi above the impost
            return max(0, min(13, int(ang / math.pi * 14.0)))
        return int((fx - X0) / 11.0)

    def lit_of(fx, fy):
        return (0.60 - 0.40 * (fx - CX) / R_OUT
                - 0.06 * max(0.0, (fy - SPRING) / 52.0)
                + 0.05 * (SPRING - fy) / 70.0)

    # ---- extruded depth block (2:1 offset toward the back-right) ---------
    for (x, y) in front:
        bx, by = x + DEP, y - DEP // 2
        if (bx, by) in front or not (0 <= bx < 192 and 0 <= by < 160):
            continue
        ft = top_of.get(bx)
        if ft is not None and by < ft:
            # top surface of the arch: worn masonry with snow along the crown
            s = stripe_of(x + 0.5, y + 0.5)
            cols = REDS if s % 2 == 0 else CREAMS
            c = _ramp(cols, 0.80 + 0.18 * (1.0 - abs(bx - CX) / R_OUT), bx, by)
            if by - ft <= 1:
                c = SNOW_MID if bayer(bx, by, 1, 2) < 0.55 else SNOW_HI
            elif by - ft <= 2 and bayer(bx, by, 2, 1) < 0.35:
                c = SNOW_DIM
            if rnd(bx, by, 921) < 0.07:
                c = RUST_D
            cv.put(bx, by, c)
        else:
            # right return face / arch soffit: the dark side of the mass
            c = dither(bx, by, 0.5, RUST_D, RED_D)
            if bayer(bx, by, 1, 3) < 0.22:
                c = RED_D
            if bayer(bx, by, 3, 1) < 0.14:
                c = RUST
            if rnd(bx, by, 923) < 0.10:
                c = RUST_D
            cv.put(bx, by, c)

    # ---- striped facade ---------------------------------------------------
    for (x, y) in front:
        fx, fy = x + 0.5, y + 0.5
        lit = lit_of(fx, fy)
        s = stripe_of(fx, fy)
        cols = REDS if s % 2 == 0 else CREAMS
        c = _ramp(cols, lit, x, y)
        # impost band above the springing hides the stripe seam
        if 93 <= y <= 95:
            c = MASK_HI if y == 93 else (MASK if y == 94 else MASK_SH)
            if y == 95 and bayer(x, y, 1, 1) < 0.5:
                c = PLASTER_D
        cv.put(x, y, c)

    # ---- wear: rust bloom, peeling paint, soot --------------------------
    for (x, y) in front:
        c = cv.get(x, y)
        if c == OUTLINE:
            continue
        if rnd(x, y, 811) < 0.030:
            n = fbm(x, y, 813, 5.0, 2)
            if n > 0.55:
                cv.put(x, y, RUST if bayer(x, y, 1, 2) < 0.5 else RUST_D)
            else:
                cv.put(x, y, RED_D if bayer(x, y, 2, 1) < 0.55 else RUST_D)
        elif fbm(x, y, 815, 7.0, 2) > 0.72 and rnd(x, y, 817) < 0.45:
            cv.put(x, y, PLASTER_D if bayer(x, y, 1, 1) < 0.55 else PLASTER)

    # ---- faded crown plaque (crisp: no wear applied on top of it) --------
    for y in range(41, 51):
        for x in range(78, 108):
            if (x, y) not in front:
                continue
            edge = y in (41, 50) or x in (78, 107)
            inner = y in (42, 49) or x in (79, 106)
            c = OUTLINE if edge else (SLATE_0 if inner else NIGHT)
            cv.put(x, y, c)
    _plane_text(cv, 81, 43, "CIRCUS", MASK_HI)

    # ---- bulb string along the extrados ---------------------------------
    NB = 15
    for i in range(NB):
        a = math.pi * (0.085 + 0.83 * i / (NB - 1.0))
        br = R_OUT - 7.0
        bx = CX + math.cos(a) * br
        by = SPRING - math.sin(a) * br
        ix, iy = int(round(bx)), int(round(by))
        px, py = ix, iy + 3                       # cable under each socket
        if cv.get(px, py)[3]:
            cv.put(px, py, SLATE_0)
        lit = i not in (2, 6, 11)
        if lit:
            cv.fill_rect(ix - 1, iy - 1, ix + 1, iy + 1, AMBER)
            cv.fill_rect(ix, iy, ix + 1, iy, FIRE)
            cv.put(ix - 1, iy - 1, AMBER_HI)
            cv.put(ix + 1, iy + 1, AMBER_D)
        else:
            cv.fill_rect(ix - 1, iy - 1, ix + 1, iy + 1, METAL_D)
            cv.put(ix, iy, SLATE_1)
            cv.put(ix - 1, iy - 1, METAL)

    # ---- torn banner stubs hanging from the soffit ----------------------
    for (bx0, bx1, ybot) in ((58, 68, 86), (116, 126, 83)):
        for x in range(bx0, bx1 + 1):
            top = int(round(inner_top(x + 0.5))) + 1
            bot = ybot + int(round(2.2 * snoise(x * 1.4, 2.0, 951, 3.2))) - (3 if (x - bx0) % 5 == 4 else 0)
            for y in range(top, bot + 1):
                c = CARD
                if bayer(x, y, 2, 3) < 0.16:
                    c = CARD_HI
                if x in (bx0, bx1):
                    c = CARD_D
                elif x in (bx0 + 1, bx1 - 1) and bayer(x, y, 1, 2) < 0.45:
                    c = CARD_D
                if (x - bx0) % 4 == 2:
                    c = RED_D
                if y >= bot - 1:
                    c = CARD_D
                cv.put(x, y, c)

    # ---- damage: missing chunk in the band, broken legs, cracks ---------
    holes = []
    for i in range(0, 17):                 # bite out of the upper-right haunch
        for k in range(0, 15):
            if (i - 8.0) ** 2 / 72.0 + (k - 7.0) ** 2 / 40.0 <= 1.0:
                holes.append((124 + i, 44 + k))
    for i in range(0, 13):                 # snapped corner on the right leg
        for k in range(0, 16 - i):
            holes.append((160 + i, 108 + k))
    for i in range(0, 10):                 # chipped outer corner, left shoulder
        for k in range(0, 5 - i // 3):
            holes.append((12 + i, 96 + k))
    for (x, y) in holes:
        cv.erase(x, y)
        for (nx, ny) in ((x, y - 1), (x - 1, y)):
            if cv.get(nx, ny)[3] and rnd(nx, ny, 931) < 0.65:
                cv.put(nx, ny, RUST_D if bayer(nx, ny, 1, 2) < 0.5 else OUTLINE)

    # cracks running down the legs
    for (sx, sy, dx, n) in ((30, 100, 0.45, 22), (150, 104, -0.35, 18), (18, 112, 0.2, 14)):
        for i in range(n):
            x = int(round(sx + dx * i))
            y = sy + i
            if cv.get(x, y)[3]:
                cv.put(x, y, OUTLINE)
                if rnd(x, y, 933) < 0.35 and cv.get(x + 1, y)[3]:
                    cv.put(x + 1, y, RUST_D)

    # ---- iron feet ------------------------------------------------------
    for (fx0, fx1) in ((12, 44), (140, 172)):
        for y in range(GROUND - 5, GROUND + 1):
            for x in range(fx0, fx1 + 1):
                if cv.get(x, y)[3] == 0:
                    continue
                c = METAL_D if y < GROUND else NIGHT
                if y == GROUND - 5:
                    c = METAL if bayer(x, y, 1, 2) < 0.5 else METAL_HI
                if y == GROUND - 4:
                    c = METAL_D
                if y == GROUND - 2 and (x - fx0) % 7 == 3:
                    c = METAL_HI
                if y >= GROUND - 1 and bayer(x, y, 2, 1) < 0.4:
                    c = RUST_D
                cv.put(x, y, c)
        for x in range(fx0 - 1, fx1 + 2):
            cv.put(x, GROUND, NIGHT)
            if bayer(x, GROUND, 1, 1) < 0.55:
                cv.put(x, GROUND - 1, METAL_D)

    # ---- snow on the shoulders, in the spandrels and on the ground ------
    for x in list(range(X0, X0 + 26)) + list(range(X1 - 22, X1 + 1)):
        ot = int(math.floor(outer_top(x + 0.5)))
        if ot < 0:
            continue
        thick = 2 + int(round(snoise(x * 0.6, 2.0, 941, 5.0) * 2.2))
        for k in range(thick):
            yy = ot - k
            if cv.get(x, yy)[3] or (x, yy + 1) not in front:
                continue
            cv.put(x, yy, SNOW_HI if k == thick - 1 else SNOW_MID)

    _snow_ledge(cv, 4, 46, GROUND + 1.0, 0.0, 943, max_h=3)
    _snow_ledge(cv, 138, 186, GROUND + 1.0, 0.0, 945, max_h=3)

    add_outline(cv, OUTLINE, alpha_min=205)
    shadow_ellipse(cv, CX, 152, 84.0, 9.5, dens=0.5)
    shadow_ellipse(cv, CX + 8, 146, 58.0, 6.0, dens=0.42)
    _shadow_ellipse_more(cv, CX, 152, 84.0, 9.5, dens=0.72)
    _shadow_ellipse_more(cv, CX + 8, 146, 58.0, 6.0, dens=0.60)
    return cv


# =========================================================================== #
#  FERRIS WHEEL  192 x 192
# =========================================================================== #
@prop("prop_ferris_wheel")
def prop_ferris_wheel():
    cv = Canvas(192, 192)

    CX, CY = 96.0, 82.0
    R_OUT, R_IN = 70.0, 60.0
    HUB = 9.0
    GY = 178

    # ---- wheel disc ------------------------------------------------------
    def disc(ox, oy, dark=False, spokes=True):
        for y in range(int(CY - R_OUT - 4), int(CY + R_OUT + 5)):
            for x in range(int(CX - R_OUT - 4), int(CX + R_OUT + 5)):
                ddx = x + 0.5 - CX - ox
                dy = y + 0.5 - CY - oy
                r = math.hypot(ddx, dy)
                if r > R_OUT + 3.5:
                    continue
                nx = ddx / max(r, 0.001)
                ny = dy / max(r, 0.001)
                lit = 0.5 - 0.5 * (nx * 0.62 + ny * 0.78)
                in_out = abs(r - R_OUT) <= 2.6
                in_in = abs(r - R_IN) <= 1.7
                if in_out or in_in:
                    if dark:
                        c = _ramp((SLATE_1, METAL_D, METAL), lit, x, y)
                    else:
                        c = _ramp((METAL_HI, METAL_LT, STEEL_HI, STEEL_HI), lit, x, y)
                    if (not dark) and ny < -0.45 and (r - (R_OUT - 2.6)) / 5.2 < 0.55 \
                            and fbm(x, y, 1301, 4.0, 2) > 0.34:
                        c = SNOW_HI if bayer(x, y, 2, 1) < 0.55 else SNOW_MID
                    cv.put(x, y, c)
                    continue
                if spokes and HUB + 1.0 <= r <= R_IN - 1.0:
                    ang = math.atan2(dy, ddx)
                    best = 1e9
                    for k in range(12):
                        sa = -math.pi / 2 + k * math.pi / 6.0
                        d = abs((ang - sa + math.pi * 1.5) % math.pi - math.pi / 2)
                        if d < best:
                            best = d
                    if best * r <= 0.8:
                        t = (r - HUB) / (R_IN - HUB)
                        if dark:
                            c = SLATE_1 if t > 0.4 else METAL_D
                        elif t < 0.45:
                            c = METAL_LT if best * r < 0.4 else METAL_HI
                        elif t < 0.8:
                            c = METAL_HI if bayer(x, y, 1, 2) < 0.7 else METAL_LT
                        else:
                            c = METAL_HI
                        cv.put(x, y, c)
                        continue
                if r <= HUB + 0.6:
                    if r > HUB - 1.2:
                        c = METAL_D if not dark else SLATE_0
                    elif r > 3.2:
                        c = _ramp((METAL_HI, METAL_LT, STEEL_HI), lit, x, y)
                        if dark:
                            c = METAL_D
                    else:
                        c = OUTLINE
                    cv.put(x, y, c)

    disc(9, -4, dark=True, spokes=False)        # rear rim, 2:1 offset
    disc(0, 0, dark=False, spokes=True)         # solid front disc

    # hub: bolts + bore
    for k in range(8):
        a = k * math.pi / 4.0 + 0.2
        cv.put(int(round(CX + math.cos(a) * 6.0)), int(round(CY + math.sin(a) * 6.0)), METAL_D)
    cv.put(int(CX), int(CY), NIGHT)
    cv.put(int(CX + 1), int(CY), NIGHT)
    cv.put(int(CX), int(CY + 1), OUTLINE)
    # rim bolts at the spoke joints
    for k in range(12):
        a = -math.pi / 2 + k * math.pi / 6.0
        for (rr, cc) in ((R_IN, METAL_D), (R_OUT, METAL_LT)):
            cv.put(int(round(CX + math.cos(a) * rr)), int(round(CY + math.sin(a) * rr)), cc)

    # ---- A-frame ---------------------------------------------------------
    def frame(ox, oy, cols, thick):
        body_c, hi_c, lo_c = cols
        for sgn in (-1, 1):
            _beam(cv, CX + sgn * 10.0 + ox, CY + 4.0 + oy,
                  CX + sgn * 58.0 + ox, GY + 2 + oy, body_c, hi_c, lo_c, thick=thick)

    frame(18, -9, (METAL_D, METAL, SLATE_0), 1)          # rear pair

    # ---- gondolas --------------------------------------------------------
    def cabin(x, y, seed, tare=0.0):
        w, hh = 18, 12
        half = w // 2
        for i in range(-half, half + 1):
            t = i / half
            y0 = int(round(y - hh + tare * i))
            for k in range(2):                            # roof band
                cv.put(x + i, y0 + k, RED if bayer(x + i, y0 + k, 1, 2) < 0.6 else RED_D)
            n = fbm(x + i, y0, seed + 3, 3.2, 2)
            if n > 0.40 and i < half - 1:                 # snow on the roof
                cv.put(x + i, y0 - 1, SNOW_HI if n > 0.56 else SNOW_MID)
            for k in range(hh - 4):                       # body
                yy = y0 + 2 + k
                c = CARD if i < half - 3 else CARD_D
                if i < -half + 3:
                    c = CARD_HI
                if t > 0.55 and c == CARD:
                    c = CARD_D
                if rnd(i, k, seed) < 0.12:
                    c = CARD_D
                if rnd(i, k, seed + 1) < 0.07:
                    c = RUST_D
                cv.put(x + i, yy, c)
            cv.put(x + i, y0 + 2 + hh - 4, CARD_D if i % 2 else RUST_D)
            cv.put(x + i, y0 + 3 + hh - 4, SLATE_0)
        # window (two panes with a frame)
        wy = int(round(y - hh)) + 3
        for i in range(-5, 6):
            for k in range(0, 4):
                yy = wy + k
                c = GLASS_D if bayer(x + i, yy, 1, 2) < 0.7 else GLASS
                if i in (-1, 0):
                    c = METAL_D
                elif k == 0 and i < 0:
                    c = GLASS_HI
                cv.put(x + i, yy, c)
        cv.put(x - 6, wy, METAL_HI)
        cv.put(x + 5, wy + 3, METAL_D)

    for k in range(8):
        a = math.radians(22.5 + 45.0 * k)
        if k == 1:                     # this gondola has fallen off
            continue
        hx = CX + math.cos(a) * (R_OUT + 1.0)
        hy = CY + math.sin(a) * (R_OUT + 1.0)
        hxi = int(round(hx))
        hyi = int(round(hy))
        for k2 in range(1, 8):         # hanger rod
            cv.put(hxi, hyi + k2, METAL_D if k2 % 2 else METAL)
        cv.put(hxi - 1, hyi + 7, METAL_D)
        cv.put(hxi + 1, hyi + 7, METAL_D)
        cabin(hxi, hyi + 19, 1000 + k * 7, tare=0.10 if k == 5 else 0.0)

    # ---- front A-frame + braces -----------------------------------------
    frame(0, 0, (METAL, METAL_LT, METAL_D), 2)
    _beam(cv, CX - 34, 162, CX + 34, 162, METAL, METAL_LT, METAL_D, thick=2)
    _beam(cv, CX - 24, 132, CX + 24, 132, METAL_D, METAL, SLATE_0, thick=1)
    for x in range(int(CX - 34), int(CX + 35)):
        if rnd(x, 161, 1101) < 0.45:
            cv.put(x, 161, SNOW_MID if bayer(x, 161, 1, 2) < 0.6 else SNOW_HI)
        if rnd(x, 131, 1103) < 0.25:
            cv.put(x, 131, SNOW_DIM)

    # footings (front pair on the ground, rear pair one step back)
    for (fx, fy) in ((CX - 58, GY + 2), (CX + 58, GY + 2),
                     (CX - 58 + 18, GY + 2 - 9), (CX + 58 + 18, GY + 2 - 9)):
        box(cv, int(fx), int(fy), 9, 8, 4, CONCRETE_HI, CONCRETE, CONCRETE_D,
            outline=OUTLINE, shadow=False)

    # ---- fallen gondola lying on the ground ------------------------------
    cabin(94, 172, 1211, tare=0.30)
    for i in range(-5, 6):
        cv.put(94 + i, 176, NIGHT if i % 2 else SLATE_0)

    # ---- rust + snow finish ---------------------------------------------
    for y in range(0, 192):
        for x in range(0, 192):
            c = cv.get(x, y)
            if c[3] == 0:
                continue
            if c in (METAL, METAL_HI, METAL_LT, METAL_D) and rnd(x, y, 1223) < 0.045:
                cv.put(x, y, RUST_D if bayer(x, y, 1, 2) < 0.55 else RUST)
    # snow lying on the upper rim
    for k in range(44):
        a = math.pi * (0.10 + 0.80 * k / 43.0)
        bx = CX - math.cos(a) * R_OUT
        by = CY - math.sin(a) * R_OUT
        ix, iy = int(round(bx)), int(round(by))
        if cv.get(ix, iy) in (METAL_HI, METAL_LT, STEEL_HI):
            cv.put(ix, iy - 1, SNOW_MID if bayer(ix, iy, 2, 1) < 0.6 else SNOW_HI)

    add_outline(cv, OUTLINE, alpha_min=205)
    _snow_ledge(cv, 4, 60, GY + 4.0, 0.0, 1231, max_h=3)
    _snow_ledge(cv, 132, 188, GY + 4.0, 0.0, 1233, max_h=3)
    shadow_ellipse(cv, CX + 4, GY + 3, 76.0, 8.0, dens=0.5)
    _shadow_ellipse_more(cv, CX + 4, GY + 3, 76.0, 8.0, dens=0.72)
    return cv
