"""Facade composition kit: plain base walls, sparse detail overlays, shop
fascias, interior cut-section walls and roof edge/variant tiles.

Why this module exists
----------------------
`walls.py` bakes a *complete* facade into one 64x104 block: window, "24H"
fascia, cracks, drainpipe, snow drift. Placing that block along a building
therefore repeats the whole facade, which is why every street read as a
copy-pasted grid ("16 columns of 24H").

This module splits the facade into independent layers so the world generator
can compose them per cell:

  wall_base_<family>_<a|b>   plain material surface. No window, no sign, no
                             text, no big damage. Material texture + a thin
                             snow cap + a thin foot drift only.
  wall_det_<kind>            64x104 transparent overlay, same geometry/axis
                             as a wall block: a window, a shutter, a crack,
                             a stain, a pipe, a vent, a cornice, graffiti.
  wall_det_sign_<program>    one-off shop fascia (icon + short text) meant to
                             be placed on the 1-2 wall cells beside a door.
  wall_int_<family>          interior / cut-section wall. Dark cut top face
                             instead of a snow cap, no snow, no windows, no
                             water streaks: a wall seen from inside a room.
  tile_roof_<family>_b       phase/pattern variant of an existing roof tile.
  tile_roof_edge_<family>    parish rim / eave trim for the footprint border.

Everything is generated with the shared toolkit and palette; no hand-edited
PNGs are allowed into the project (see generate_iso_world.py colour gate).
"""

from __future__ import annotations

import math

from PIL import Image

from palette import *
from pixelkit import Canvas, rnd, bayer, dither, draw_text, text_width
from iso import (
    TILE_W, TILE_H, WALL_W, WALL_H, TILE_SPANS, TILE_ROWS, tile_uv,
    snoise, fbm, wall_face_top,
)
from walls import (
    WALL_FUNCS, block, paste_face, face_put, finish_block, draw_cap,
    cap_gravel, cap_concrete, cap_tar, cap_shingle,
    _brick_px, _plaster_px, ramp_lite, face_text,
)
from signs import text_mask, stamp_mask, icon_pharmacy, icon_bakery, icon_repair, icon_residential, icon_bus

# Generation bookkeeping consumed by generate_iso_world.py.
FACADE_ORDER: list[str] = []
FACADE_META: dict[str, tuple[str, str, str]] = {}
ROOF_ORDER: list[str] = []
ROOF_META: dict[str, tuple[str, str]] = {}


def _facade(name: str, category: str, note: str):
    """Register a generator in WALL_FUNCS and in the facade manifest lists."""
    def deco(fn):
        WALL_FUNCS[name] = fn
        FACADE_ORDER.append(name)
        FACADE_META[name] = ("wall_block", category, note)
        return fn
    return deco


def _roof(name: str, note: str):
    def deco(fn):
        _TILE_FUNCS[name] = fn
        ROOF_ORDER.append(name)
        ROOF_META[name] = ("roof_tile", "roof", note)
        return fn
    return deco


# tiles.py owns TILE_FUNCS; import lazily to avoid a circular import at module load.
from tiles import TILE_FUNCS as _TILE_FUNCS  # noqa: E402


# --------------------------------------------------------------------------- #
#  shared helpers
# --------------------------------------------------------------------------- #
def _seed(name: str, salt: int = 0) -> int:
    h = 2166136261
    for ch in name:
        h = ((h ^ ord(ch)) * 16777619) & 0xFFFFFFFF
    return (h % 9001) + salt + 101


def _snow_foot(c, lx, h, seed, amount=0.46, height=6):
    """Thin, calm snow drift along the base of a wall face."""
    if h >= height:
        return c
    sn = snoise(lx * 0.55 + 3.0, 2.0, seed + 51, 6.0)
    drift = 1 + int(max(0.0, sn - amount) * height)
    if h < drift:
        return SNOW_MID if h < drift - 1 else SNOW_DIM
    return c


def _under_cap_soot(c, lx, h, seed, chance=0.30):
    if h >= 70 and bayer(lx, h, 2, 2) < chance:
        return SLATE_2
    return c


def _foot_grime(c, lx, h, tone):
    if h < 4 and bayer(lx, h, 1, 1) < 0.30:
        return tone
    return c


# --------------------------------------------------------------------------- #
#  BASE WALLS - plain material, no identity features
# --------------------------------------------------------------------------- #
def _base_concrete(seed, tone=0):
    lo, mid, hi = (CONCRETE_D, CONCRETE, CONCRETE_HI) if tone == 0 else (SLATE_2, CONCRETE, CONCRETE_LT)

    def fn(lx, h):
        m = 0.68 * snoise(lx * 0.50 + 1.0, h * 0.34, seed, 5.0) + 0.32 * snoise(lx * 1.6, h * 1.2, seed + 5, 2.4)
        c = ramp_lite(m, (0.40, 0.58), (lo, mid, hi), lx, h, seed, seed + 1, band=0.04)
        n = rnd(lx, h, seed + 7)
        if n > 0.988:
            c = hi
        elif n < 0.014:
            c = SLATE_2
        # one very low-contrast lift joint every 24 px keeps the scale readable
        if h in (24, 48):
            c = dither(lx, h, 0.5, c, lo)
        # soft damp patch near the base
        st = snoise(lx * 0.7 + 2.0, 0.0, seed + 41, 6.0)
        if st > 0.62 and h < 26 and bayer(lx, h, 1, 3) < 0.30:
            c = dither(lx, h, 0.45, c, lo)
        c = _under_cap_soot(c, lx, h, seed)
        c = _foot_grime(c, lx, h, lo)
        return _snow_foot(c, lx, h, seed)

    return fn


def _base_brick(seed, tone=0):
    def fn(lx, h):
        c = _brick_px(lx, h, seed)
        if tone == 1:
            # slightly sootier course
            if (lx + h) % 3 == 0 and bayer(lx, h, 2, 1) < 0.35:
                c = dither(lx, h, 0.5, c, darken(c))
        # damp rising out of the snow
        st = snoise(lx * 0.6 + 1.0, 0.0, seed + 41, 6.0)
        if st > 0.60 and h < 22 and bayer(lx, h, 1, 2) < 0.28:
            c = dither(lx, h, 0.45, c, darken(c))
        c = _under_cap_soot(c, lx, h, seed, 0.34)
        return _snow_foot(c, lx, h, seed, amount=0.44)

    return fn


def _base_plaster(seed, tone=0):
    def fn(lx, h):
        c = _plaster_px(lx, h, seed)
        if tone == 1:
            if snoise(lx * 0.9 + 4.0, h * 0.5, seed + 61, 7.0) > 0.60 and bayer(lx, h, 2, 1) < 0.30:
                c = dither(lx, h, 0.45, c, PLASTER_D)
        # fine hairline settlement crack: one short low-contrast line
        if (lx, h) in [(24, 58), (23, 56), (23, 54), (22, 52), (22, 50)] and tone == 0:
            c = PLASTER_D
        st = snoise(lx * 0.8 + 5.0, 0.0, seed + 41, 6.0)
        if st > 0.60 and h > 54 and bayer(lx, h, 1, 3) < 0.25:
            c = dither(lx, h, 0.4, c, PLASTER_D)
        c = _under_cap_soot(c, lx, h, seed, 0.26)
        c = _foot_grime(c, lx, h, PLASTER_D)
        return _snow_foot(c, lx, h, seed, amount=0.46)

    return fn


def _base_siding(seed, tone=0):
    def fn(lx, h):
        row = h // 5
        fy = h % 5
        t = rnd(row, 3, seed + row)
        if t < 0.42:
            base = WOOD
        elif t < 0.78:
            base = WOOD_HI
        else:
            base = WOOD
        if tone == 1:
            base = WOOD if base == WOOD_HI else WOOD_HI
        c = base
        g = snoise(lx * 0.35 + 1.0, h * 1.4 + row * 2.1, seed + row * 7, 3.0)
        if g > 0.66:
            c = WOOD if base == WOOD_HI else WOOD_D
        if (lx + row * 5) % 17 == 0:
            c = WOOD_D
        if fy == 0:
            c = OUTLINE
        elif fy == 1:
            c = WOOD_D
        elif fy == 4:
            c = lighten(c)
        # rain streaks (low contrast) and calm foot grime
        if snoise(lx * 0.8 + 3.0, 0.0, seed + 41, 5.0) > 0.62 and h > 30 and bayer(lx, h, 2, 1) < 0.22:
            c = dither(lx, h, 0.4, c, WOOD_D)
        c = _under_cap_soot(c, lx, h, seed, 0.22)
        return _snow_foot(c, lx, h, seed, amount=0.47)

    return fn


def _base_tile(seed, tone=0):
    grout = SLATE_2 if tone == 0 else SLATE_1
    tiles = (TEAL_D, GREEN_D, SLATE_1, TEAL_D) if tone == 0 else (CONCRETE, CONCRETE_HI, SLATE_2, CONCRETE)

    def fn(lx, h):
        tu = (lx // 4) % 4
        th = (h // 4) % 4
        c = tiles[(tu * 3 + th * 5 + (1 if tone else 0)) % len(tiles)]
        # ceramic shading: lit top-left, darker bottom-right inside each tile
        if lx % 4 == 0 or h % 4 == 0:
            c = grout
        elif lx % 4 == 3 or h % 4 == 3:
            c = darken(c)
        elif bayer(lx, h, seed + tu, th + 1) < 0.10:
            c = lighten(c)
        # a few chipped tiles showing the mortar bed
        if rnd(lx // 4, h // 4, seed + 17) > 0.955:
            c = CONCRETE_D if (lx % 4) + (h % 4) < 4 else grout
        st = snoise(lx * 0.7 + 1.0, 0.0, seed + 41, 6.0)
        if st > 0.62 and h < 24 and bayer(lx, h, 1, 2) < 0.28:
            c = dither(lx, h, 0.45, c, CONCRETE_D)
        c = _under_cap_soot(c, lx, h, seed, 0.24)
        return _snow_foot(c, lx, h, seed, amount=0.48, height=5)

    return fn


def _base_rust(seed, tone=0):
    def fn(lx, h):
        band = lx % 4
        if band == 0:
            c = METAL_HI
        elif band == 1:
            c = METAL
        elif band == 2:
            c = METAL_D
        else:
            c = SLATE_2
        # sheet lap seams
        if (lx + 8) % 16 == 0:
            c = METAL_D if bayer(lx, h, 1, 2) < 0.6 else OUTLINE
        # broad oxide patches
        o = fbm(lx, h, seed + 31, 6.0, 2)
        if o > 0.60 and bayer(lx, h, seed + 3, 1) < 0.55:
            c = RUST if bayer(lx, h, 2, 2) < 0.55 else RUST_D
            if o > 0.72:
                c = RUST_HI if bayer(lx, h, 1, 3) < 0.35 else RUST
        elif o < 0.32 and bayer(lx, h, seed + 4, 2) < 0.3:
            c = lighten(c)
        # rivets
        if h % 12 == 5 and band == 1:
            c = METAL_LT
        if tone == 1 and h < 30 and bayer(lx, h, 1, 1) < 0.18:
            c = dither(lx, h, 0.5, c, RUST_D)
        c = _under_cap_soot(c, lx, h, seed, 0.20)
        return _snow_foot(c, lx, h, seed, amount=0.47, height=5)

    return fn


_BASE_FAMILIES = {
    "concrete": (_base_concrete, cap_concrete, 0.30),
    "brick": (_base_brick, cap_gravel, 0.30),
    "plaster": (_base_plaster, cap_gravel, 0.30),
    "siding": (_base_siding, cap_shingle, 0.32),
    "tile": (_base_tile, cap_tar, 0.34),
    "rust": (_base_rust, cap_tar, 0.33),
}


def _base_block(name, family, tone):
    face_fn, cap_fn, snow_th = _BASE_FAMILIES[family]
    seed = _seed(name)
    cv = Canvas(WALL_W, WALL_H)
    fn = face_fn(seed, tone)
    paste_face(cv, "L", fn)
    paste_face(cv, "R", fn)
    return finish_block(cv, seed + 3, cap_fn(seed + 7), snow_th, snow_shift=0.015)


def _register_bases():
    for family in _BASE_FAMILIES:
        for tone, suffix in ((0, "a"), (1, "b")):
            name = f"wall_base_{family}_{suffix}"
            note = (
                f"Plain {family} wall surface: material texture, thin snow cap and a thin foot drift only. "
                "No windows, no signs, no text, no large damage - details are separate wall_det_* overlays."
            )
            _facade(name, family, note)(_make_base(name, family, tone))


def _make_base(name, family, tone):
    def fn():
        return _base_block(name, family, tone)
    return fn


_register_bases()


# --------------------------------------------------------------------------- #
#  INTERIOR WALLS - cut-section top, no snow, no windows
# --------------------------------------------------------------------------- #
def _int_face(family, seed):
    def fn(lx, h):
        if family == "plaster":
            m = 0.62 * snoise(lx * 0.75 + 2.0, h * 0.55, seed, 4.2) + 0.38 * snoise(lx * 2.0, h * 1.8, seed + 5, 2.0)
            c = ramp_lite(m, (0.44, 0.62), (PLASTER_D, PLASTER, PLASTER_HI), lx, h, seed, seed + 1, band=0.04)
            if rnd(lx, h, seed + 7) > 0.982:
                c = PLASTER_HI
            elif rnd(lx, h, seed + 8) < 0.018:
                c = PLASTER_D
        elif family == "panel":
            # vertical plywood / board cladding with a chair rail
            board = lx // 8
            seam = lx % 8 in (0,)
            c = WOOD_HI if board % 2 == 0 else WOOD
            if seam:
                c = WOOD_D
            if lx % 8 == 7:
                c = lighten(c)
            g = snoise(lx * 1.2 + 1.0, h * 0.30 + board * 1.7, seed + board, 2.4)
            if g > 0.66 and bayer(lx, h, 1, 2) < 0.5:
                c = WOOD if c == WOOD_HI else WOOD_D
            if 20 <= h <= 22:
                c = WOOD_D if h == 20 else WOOD_HI  # chair rail
        elif family == "tile":
            tu, th = (lx // 4) % 3, (h // 4) % 3
            pal = (CONCRETE_HI, CONCRETE, SNOW_DIM, CONCRETE_HI, TEAL_D, CONCRETE)
            c = pal[(tu + th * 2 + 1) % len(pal)]
            if lx % 4 == 0 or h % 4 == 0:
                c = SLATE_2
            elif lx % 4 == 3 or h % 4 == 3:
                c = darken(c)
        else:  # concrete (bare / warehouse)
            m = 0.66 * snoise(lx * 0.55 + 1.0, h * 0.40, seed + 11, 5.5) + 0.34 * snoise(lx * 1.8, h * 1.3, seed + 15, 2.2)
            c = ramp_lite(m, (0.42, 0.60), (CONCRETE_D, CONCRETE, CONCRETE_HI), lx, h, seed + 12, seed + 13, band=0.045)
            if rnd(lx, h, seed + 19) > 0.985:
                c = CONCRETE_LT
            # a couple of soot smears, still low contrast
            if fbm(lx, h, seed + 21, 5.0, 2) > 0.66 and bayer(lx, h, 2, 2) < 0.22:
                c = dither(lx, h, 0.4, c, CONCRETE_D)
        # interior wall-foot contact shadow (this is what gives rooms their edge)
        if h < 7:
            k = (7 - h) / 7.0
            if bayer(lx, h, 1, 2) < k * 0.80:
                c = darken(c) if k > 0.45 else SLATE_2
        # soft shadow under the cut ceiling
        if h > 65:
            k = (h - 65) / 7.0
            if bayer(lx, h, 2, 1) < k * 0.55:
                c = darken(c)
        return c

    return fn


def _finish_interior(cv, seed):
    """Dark cut-section top instead of a snow cap, plus the usual silhouette."""
    for face in ("L", "R"):
        for lx in range(32):
            gx = lx if face == "L" else 32 + lx
            top = wall_face_top(gx, face)
            cv.put(gx, top + 71, OUTLINE)
    for gx, face in ((0, "L"), (63, "R")):
        top = wall_face_top(gx, face)
        for yy in range(top, top + 72):
            cv.put(gx, yy, OUTLINE)

    # cut slab: dark slate, slightly mottled, with a lit rim on the two far edges
    for y in range(TILE_H):
        x0, x1 = TILE_SPANS[y]
        for x in range(x0, x1 + 1):
            u, v = tile_uv(x, y)
            n = snoise(u * 18, v * 18, seed, 1.0)
            c = SLATE_0 if n < 0.5 else SLATE_1
            if n > 0.66 and bayer(x, y, 1, 2) < 0.4:
                c = SLATE_2
            cv.put(x, y, c)
    # bright 1px rim along the outer top-left edges (reads as the cut face lip)
    for y in range(0, TILE_H):
        x0, x1 = TILE_SPANS[y]
        if y < 16:
            for x in (x0, x0 + 1):
                cv.put(x, y, SLATE_3 if y < 8 else SLATE_2)
            cv.put(x1, y, SLATE_2)
        else:
            cv.put(x0, y, SLATE_2)
            cv.put(x1, y, SLATE_2)
    return cv


def _int_block(name, family):
    seed = _seed(name)
    cv = Canvas(WALL_W, WALL_H)
    fn = _int_face(family, seed)
    paste_face(cv, "L", fn)
    paste_face(cv, "R", fn)
    return _finish_interior(cv, seed + 5)


def _register_interiors():
    notes = {
        "plaster": "Interior lime-plaster wall: no snow, no windows; dark cut-section top face and a wall-foot contact shadow.",
        "panel": "Interior plywood/board cladding with a chair rail; no snow, no windows; dark cut-section top face.",
        "tile": "Interior small ceramic tile (kitchen/utility); no snow, no windows; dark cut-section top face.",
        "concrete": "Interior bare concrete (warehouse/stairwell); no snow, no windows; dark cut-section top face.",
    }
    for family in ("plaster", "panel", "tile", "concrete"):
        name = f"wall_int_{family}"

        def _make(family=family, name=name):
            def fn():
                return _int_block(name, family)
            return fn

        _facade(name, "interior", notes[family])(_make())


_register_interiors()


# --------------------------------------------------------------------------- #
#  DETAIL OVERLAYS - transparent 64x104 layers, same geometry as a wall block
# --------------------------------------------------------------------------- #
def _paint_detail(fn):
    """fn(face, lx, h) -> colour or None, painted on both faces."""
    cv = Canvas(WALL_W, WALL_H)
    for face in ("L", "R"):
        for lx in range(32):
            for h in range(72):
                c = fn(face, lx, h)
                if c is not None:
                    face_put(cv, face, lx, h, c)
    return cv


REL_L, REL_R = 2, 30          # usable face columns (keep 1px clear of the outline)
WIN_L, WIN_R = 7, 24
WIN_B, WIN_T = 30, 51


def _window_frame(c, lx, h, wx0, wx1, wb, wt, frame=WOOD, frame_hi=WOOD_HI, frame_lo=WOOD_D):
    if lx in (wx0, wx1) or h in (wb, wt):
        if lx == wx0 or h == wt:
            return frame_hi
        if lx == wx1 or h == wb:
            return frame_lo
        return frame
    return c


def _window_common(seed, lit: bool, boarded: bool):
    def fn(face, lx, h):
        # snow ledge sitting on top of the frame
        if WIN_T + 1 <= h <= WIN_T + 3 and WIN_L - 1 <= lx <= WIN_R + 1:
            if h == WIN_T + 3:
                return SNOW_HI if bayer(lx, h, 1, 1) < 0.6 else SNOW_MID
            if h == WIN_T + 2:
                return SNOW_MID if bayer(lx, h, 2, 1) < 0.7 else SNOW_DIM
            return SNOW_DIM
        # icicles hanging under the ledge
        if WIN_T - 1 >= h >= WIN_T - 3 and lx in (9, 12, 15, 19, 22) and bayer(lx, h, 3, 2) < 0.55:
            return ICE_HI if h >= WIN_T - 1 else GLASS_HI
        if not (WIN_L - 1 <= lx <= WIN_R + 1 and WIN_B - 1 <= h <= WIN_T + 1):
            return None
        # frame
        if lx == WIN_L - 1 or lx == WIN_R + 1 or h == WIN_B - 1 or h == WIN_T + 1:
            if lx == WIN_L - 1 or h == WIN_T + 1:
                return WOOD_HI
            return WOOD_D
        c = _window_frame(None, lx, h, WIN_L, WIN_R, WIN_B, WIN_T)
        if c is not None:
            return c
        # mullions
        if lx in (15, 16) or h in (40, 41):
            return WOOD_HI if lx == 15 or h == 41 else WOOD
        # glass
        if boarded:
            c = NIGHT if bayer(lx, h, 2, 1) < 0.60 else GLASS_D
            b1 = 36 + (lx - WIN_L) // 5
            b2 = 45 - (lx - WIN_L) // 6
            if b1 - 1 <= h <= b1 + 1 or b2 - 1 <= h <= b2 + 1:
                c = WOOD_HI if h in (b1 + 1, b2 + 1) else (WOOD if h in (b1, b2) else WOOD_D)
                if lx in (WIN_L, WIN_L + 1, WIN_R - 1, WIN_R) and h in (b1, b2):
                    c = METAL_HI
            return c
        lvl = (h - WIN_B) / float(WIN_T - WIN_B)
        if lit:
            val = 0.34 + 0.42 * lvl + 0.22 * snoise(lx * 1.1, h * 0.7, seed + 81, 3.0)
            c = ramp_lite(val, (0.38, 0.54, 0.70), (WARM_D, WARM, WARM_HI, WARM_GLOW), lx, h, seed + 3, seed + 4, band=0.045)
            # curtain folds + a shelf silhouette
            if lx in (WIN_L, WIN_L + 1, WIN_R - 1, WIN_R) and bayer(lx, h, 2, 1) < 0.55:
                c = WARM_D if lx in (WIN_L, WIN_R) else WOOD_D
            if h in (WIN_B + 8, WIN_B + 9) and bayer(lx, h, 1, 2) < 0.4:
                c = WARM_D
        else:
            val = 0.26 + 0.18 * lvl + 0.20 * snoise(lx * 1.3, h * 0.9, seed + 83, 3.0)
            c = ramp_lite(val, (0.32, 0.44, 0.56), (GLASS_D, GLASS, GLASS_HI, SNOW_DIM), lx, h, seed + 5, seed + 6, band=0.05)
            if (lx + h) % 9 == 0 and bayer(lx, h, 3, 1) < 0.5:
                c = GLASS_HI
            if snoise(lx * 0.8, h * 0.9, seed + 85, 5.0) > 0.66 and bayer(lx, h, 1, 3) < 0.4:
                c = SNOW_DIM
        return c

    return fn


def _detail_window(seed, lit: bool, boarded: bool = False):
    inner = _window_common(seed, lit, boarded)

    def fn(face, lx, h):
        c = inner(face, lx, h)
        if c is not None:
            return c
        # warm light spill onto the wall around a lit window
        if lit:
            dx = max(WIN_L - lx, lx - WIN_R, 0)
            dy = max(WIN_B - h, h - WIN_T, 0)
            if 0 < dx + dy <= 3 and bayer(lx, h, 2, 2) < 0.30 - (dx + dy) * 0.07:
                return WARM_D
        return None

    return fn


def _detail_shutter(seed):
    """Closed roller shutter with rails, housing, padlock and rust."""
    sx0, sx1, sb, st = 5, 26, 4, 52

    def fn(face, lx, h):
        if not (sx0 - 1 <= lx <= sx1 + 1 and 2 <= h <= st + 4):
            return None
        if h >= st:
            if lx in (sx0 - 1, sx1 + 1) or h == st + 4:
                return OUTLINE if h == st + 4 else METAL_D
            if h == st + 1:
                return METAL_HI
            if h == st + 3:
                return METAL_D
            return METAL
        if lx in (sx0 - 1, sx1 + 1):
            return METAL_D if lx == sx0 - 1 else METAL
        if h <= sb + 1:
            return OUTLINE if h == sb + 1 else METAL_D
        fy = (h - 4) % 3
        if fy == 0:
            c = METAL_D if bayer(lx, h, 1, 2) < 0.7 else OUTLINE
        elif fy == 1:
            c = CONCRETE_HI if bayer(lx, h, 2, 1) < 0.55 else METAL_HI
        else:
            c = METAL if bayer(lx, h, 1, 1) < 0.6 else CONCRETE_D
        gx = (lx - sx0) / float(sx1 - sx0)
        if 0.30 < gx < 0.55 and 16 < h < 32 and snoise(lx * 0.9, h * 0.7, seed + 91, 4.0) > 0.58:
            c = lighten(c) if fy == 2 else c
        if h < 12 and rnd(lx, h, seed + 95) < 0.3:
            c = RUST_D if bayer(lx, h, 1, 3) < 0.65 else RUST
        if lx in (14, 15, 16) and h in (7, 8, 9):
            c = METAL_LT if (lx in (14, 16) and h == 9) else (METAL_HI if h == 9 else METAL_D)
        if lx in (14, 16) and h == 8:
            c = OUTLINE
        return c

    return fn


def _detail_crack(seed):
    cracks = [
        [(9, 66), (11, 58), (10, 51), (13, 44), (12, 37), (14, 30)],
        [(22, 24), (20, 18), (23, 13)],
    ]

    def fn(face, lx, h):
        for poly in cracks:
            for i in range(len(poly) - 1):
                x0, y0 = poly[i]
                x1, y1 = poly[i + 1]
                n = max(abs(x1 - x0), abs(y1 - y0)) * 2
                for k in range(n + 1):
                    t = k / n
                    px = int(round(x0 + (x1 - x0) * t))
                    py = int(round(y0 + (y1 - y0) * t))
                    if (lx, h) == (px, py):
                        return SLATE_1 if (i % 2 == 0) else SLATE_2
                    if (lx, h) == (px + 1, py):
                        return CONCRETE_HI if (face == "L") else PLASTER_D
        return None

    return fn


def _detail_stain(seed):
    """A vertical damp stain bleeding down from the cap."""
    def fn(face, lx, h):
        st = snoise(lx * 0.85 + 2.0, 0.0, seed + 41, 5.0)
        if st <= 0.56:
            return None
        depth = 8 + int((st - 0.56) * 52)
        if h > 70 - depth:
            if bayer(lx, h, 1, 3) < 0.45:
                return SLATE_2 if bayer(lx, h, 2, 1) < 0.55 else CONCRETE_D
        # dried tide line at the bottom of the stain
        if abs(h - (70 - depth)) <= 1 and bayer(lx, h, 2, 2) < 0.5:
            return CONCRETE_D
        return None

    return fn


def _detail_pipe(seed, at=27):
    def fn(face, lx, h):
        if not (at - 1 <= lx <= at + 2):
            return None
        for bh in (11, 34, 57):
            if h in (bh, bh + 1):
                if lx in (at - 1, at + 2):
                    return METAL_D
                return METAL_HI if h == bh + 1 else METAL
        if at <= lx <= at + 1:
            k = lx - at
            c = (METAL_HI, METAL, METAL_D)[k]
            if h % 9 == 0:
                c = lighten(c)
            if h < 14 and bayer(lx, h, seed + 1, 2) < 0.42:
                c = RUST_D if bayer(lx, h, 2, 1) < 0.6 else RUST
            return c
        return None

    return fn


def _detail_vent(seed):
    """Wall-mounted AC condenser / exhaust box under a window sill."""
    bx0, bx1, bb, bt = 6, 21, 40, 58

    def fn(face, lx, h):
        if not (bx0 <= lx <= bx1 and bb <= h <= bt):
            return None
        if lx in (bx0, bx1) or h in (bb, bt):
            if lx == bx0 or h == bt:
                return METAL_HI
            return METAL_D
        # louvred grille
        if (h - bb) % 3 == 0:
            return METAL_D if bayer(lx, h, 1, 2) < 0.65 else OUTLINE
        c = METAL if bayer(lx, h, 2, 1) < 0.6 else CONCRETE_HI
        if lx > bx1 - 4 and h > bb + 12:
            c = METAL_D
        if rnd(lx, h, seed + 33) > 0.94:
            c = RUST_D
        return c

    return fn


def _detail_cornice(seed):
    """Snow cornice clinging under the cap plus a few icicles."""
    def fn(face, lx, h):
        n = snoise(lx * 0.55 + 1.0, 1.0, seed + 61, 6.0)
        depth = 1 + int(max(0.0, n - 0.30) * 6.0)
        if 71 - depth <= h <= 71:
            if h == 71:
                return SNOW_HI if bayer(lx, h, 1, 1) < 0.6 else SNOW_MID
            if h >= 70 - depth + 1:
                return SNOW_MID if bayer(lx, h, 2, 1) < 0.7 else SNOW_DIM
            return SNOW_DIM
        if h < 71 - depth and 68 - depth <= h and lx % 7 == 3 and bayer(lx, h, 3, 2) < 0.5:
            return ICE_HI if h == 71 - depth - 1 else GLASS_HI
        return None

    return fn


def _detail_graffiti(seed):
    tags = ["NW", "GH", "45", "K9", "ZC"]

    def fn(face, lx, h):
        word = tags[seed % len(tags)]
        w = text_width(word, 2, spacing=0)
        x0 = 6 + (seed % 9)
        y0 = 22 + (seed % 12)
        if not (x0 - 1 <= lx <= x0 + w + 1 and y0 - 1 <= h <= y0 + 11):
            return None
        # tag body (faded spray)
        glyph_col = (TEAL if seed % 2 else RED_D, AMBER_D, SNOW_MID)[seed % 3]
        cx = x0
        for ch in word:
            glyph = _FONT.get(ch, _FONT[" "])
            for gy, row in enumerate(glyph):
                for gx_, bit in enumerate(row):
                    if bit != "#":
                        continue
                    px = cx + gx_ * 2
                    py = y0 + 9 - gy * 2
                    for sy in range(2):
                        for sx in range(2):
                            if (lx, h) == (px + sx, py + sy):
                                if bayer(lx, h, 2, 1) < 0.25:
                                    continue
                                return glyph_col
            cx += 4 * 2
        # paint drips
        if lx in (x0 + 2, x0 + w - 3) and y0 - 4 <= h <= y0 + 2 and bayer(lx, h, 1, 3) < 0.6:
            return glyph_col
        return None

    return fn


from pixelkit import FONT as _FONT  # noqa: E402  (needed by the graffiti tag)


def _register_details():
    specs = [
        ("window_lit", _detail_window(_seed("window_lit"), True, False), "lit window with snow ledge and warm light spill"),
        ("window_cold", _detail_window(_seed("window_cold"), False, False), "cold frosted window with snow ledge and icicles"),
        ("window_board", _detail_window(_seed("window_board"), False, True), "boarded-up window with snow ledge"),
        ("shutter", _detail_shutter(_seed("shutter")), "closed roller shutter with rails, housing and padlock"),
        ("crack", _detail_crack(_seed("crack")), "hairline structural crack"),
        ("stain", _detail_stain(_seed("stain")), "vertical damp stain bleeding down from the cap"),
        ("pipe", _detail_pipe(_seed("pipe")), "bracketed metal drainpipe with rust"),
        ("vent", _detail_vent(_seed("vent")), "wall-mounted louvred vent / AC box"),
        ("cornice", _detail_cornice(_seed("cornice")), "snow cornice under the cap with icicles"),
        ("graffiti", _detail_graffiti(_seed("graffiti")), "faded spray-paint tag with drips"),
    ]
    for kind, painter, note in specs:
        name = f"wall_det_{kind}"

        def _make(painter=painter):
            def fn():
                return _paint_detail(painter)
            return fn

        _facade(name, "detail", note + " (transparent overlay, place on any wall_base_*)")(_make())


_register_details()


# --------------------------------------------------------------------------- #
#  SHOP FASCIA OVERLAYS - one per building program, only ever placed by a door
# --------------------------------------------------------------------------- #
def _icon_bank() -> Canvas:
    cv = Canvas(18, 18)
    cv.fill_rect(1, 6, 16, 16, OUTLINE)
    cv.fill_rect(2, 7, 15, 15, SLATE_2)
    for (x0, x1) in ((3, 5), (7, 9), (11, 13)):
        cv.fill_rect(x0, 12, x1, 15, SNOW_MID)
        cv.fill_rect(x0, 12, x1, 12, SNOW_HI)
        cv.fill_rect(x0, 15, x1, 15, SLATE_1)
    # pediment + coin
    for i in range(7):
        cv.hline(2 + i, 15 - i, 5 - (i // 2), SLATE_2 if i % 2 else SLATE_1)
    cv.fill_ellipse(9, 3.2, 3.2, 3.2, OUTLINE)
    cv.fill_ellipse(9, 3.2, 2.4, 2.4, AMBER_HI)
    cv.put(8, 2, AMBER)
    cv.put(9, 4, AMBER_D)
    return cv


def _icon_mall() -> Canvas:
    cv = Canvas(18, 18)
    # shopping bag
    cv.fill_rect(3, 6, 14, 16, OUTLINE)
    cv.fill_rect(4, 7, 13, 15, CARD)
    cv.fill_rect(4, 7, 13, 8, CARD_HI)
    # handles
    for (x0, x1) in ((5, 6), (11, 12)):
        for y in range(3, 7):
            cv.put(x0, y, OUTLINE)
            cv.put(x1, y, OUTLINE)
    cv.hline(5, 12, 3, OUTLINE)
    # red sale stripe
    cv.fill_rect(4, 11, 13, 12, RED_D)
    cv.put(7, 11, RED)
    return cv


def _icon_park() -> Canvas:
    cv = Canvas(18, 18)
    # ferris wheel silhouette
    cx, cy, r = 9.0, 7.5, 6.2
    for y in range(18):
        for x in range(18):
            d = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
            if abs(d - r) < 0.75:
                cv.put(x, y, AMBER_HI if y < 7 else AMBER)
    for k in range(8):
        a = k * math.pi / 4.0
        for t in range(1, 7):
            x = int(round(cx + math.cos(a) * t * 0.95 + 0.5)) - 1
            y = int(round(cy + math.sin(a) * t * 0.95 + 0.5)) - 1
            cv.put(x, y, TEAL_D if k % 2 else SNOW_MID)
    cv.fill_rect(8, 13, 9, 17, METAL_D)
    cv.hline(4, 13, 17, METAL)
    cv.fill_ellipse(cx - 0.5, cy - 0.5, 1.6, 1.6, AMBER_D)
    return cv


def _icon_zoo() -> Canvas:
    cv = Canvas(18, 18)
    # bear paw print
    cv.fill_ellipse(9, 11.5, 5.0, 4.2, OUTLINE)
    cv.fill_ellipse(9, 11.5, 4.1, 3.4, RUST_D)
    cv.fill_ellipse(8.4, 10.6, 2.6, 2.0, RUST)
    for (px, py, rr) in ((4.2, 5.6, 1.7), (8.0, 3.6, 1.8), (12.0, 3.8, 1.8), (15.0, 6.4, 1.7)):
        cv.fill_ellipse(px, py, rr, rr * 0.9, OUTLINE)
        cv.fill_ellipse(px, py, rr - 0.8, rr - 0.9, RUST)
    cv.hline(2, 15, 17, SLATE_1)
    return cv


FASCIA_SPECS = {
    "store": dict(
        text="便利", latin=None, icon=None, header="24H",
        panel=TEAL_D, panel_lo=SLATE_0, frame=SLATE_2, accent=AMBER_HI,
    ),
    "pharmacy": dict(
        text="药房", latin=None, icon=icon_pharmacy, header=None,
        panel=GREEN, panel_lo=GREEN_D, frame=MASK_HI, accent=SNOW_HI,
    ),
    "bank": dict(
        text="银行", latin=None, icon=_icon_bank, header="ATM",
        panel=SLATE_1, panel_lo=SLATE_0, frame=METAL_HI, accent=AMBER_HI,
    ),
    "mall": dict(
        text="商场", latin=None, icon=_icon_mall, header="SALE",
        panel=RUST_D, panel_lo=SLATE_0, frame=CARD_HI, accent=CARD,
    ),
    "residence": dict(
        text="家属", latin=None, icon=icon_residential, header=None,
        panel=GLASS, panel_lo=GLASS_D, frame=SNOW_MID, accent=SNOW_HI,
    ),
    "repair": dict(
        text="修理", latin=None, icon=icon_repair, header=None,
        panel=SLATE_2, panel_lo=SLATE_1, frame=METAL_LT, accent=AMBER,
    ),
    "bakery": dict(
        text="面包", latin=None, icon=icon_bakery, header=None,
        panel=RUST, panel_lo=RUST_D, frame=WOOD_LT, accent=FIRE,
    ),
    "park": dict(
        text="游乐", latin=None, icon=_icon_park, header=None,
        panel=TEAL_D, panel_lo=SLATE_0, frame=AMBER, accent=AMBER_HI,
    ),
    "zoo": dict(
        text="兽舍", latin=None, icon=_icon_zoo, header=None,
        panel=RUST_D, panel_lo=SLATE_0, frame=SNOW_DIM, accent=SNOW_HI,
    ),
}


def _fascia_block(spec_name, spec):
    seed = _seed("fascia_" + spec_name)
    bx0, bx1, bb, bt = 2, 29, 55, 70

    def fn(face, lx, h):
        if not (bx0 <= lx <= bx1 and bb <= h <= bt):
            return None
        # board frame
        if lx in (bx0, bx1) or h in (bb, bt):
            c = spec["frame"] if (lx == bx0 or h == bt) else darken(spec["frame"])
            if (lx + h) % 7 == 0 and rnd(lx, h, seed + 9) > 0.6:
                c = darken(c)
            return c
        c = spec["panel"] if h > (bb + bt) // 2 else spec["panel_lo"]
        if snoise(lx * 0.5, h * 0.6, seed + 13, 6.0) > 0.64 and bayer(lx, h, 1, 2) < 0.35:
            c = spec["panel_lo"]
        # top lit lip of the light box
        if h == bt - 1:
            c = lighten(spec["panel"])
        return c

    def compose():
        cv = _paint_detail(fn)
        # content: icon + short Chinese text (or a latin header)
        inner_w = bx1 - bx0 - 1
        icon_cv = spec["icon"]() if spec["icon"] else None
        header = spec["header"]
        try:
            mask = text_mask(spec["text"]) if spec["text"] else None
        except Exception:
            mask = None
        tw = mask.size[0] if mask else 0
        th = mask.size[1] if mask else 0
        iw = icon_cv.img.width if icon_cv else 0
        total = iw + (3 if iw and (mask or header) else 0) + (tw if mask else 0)
        start = bx0 + 1 + max(0, (inner_w - total) // 2)
        cy = (bb + bt) // 2
        if icon_cv is not None:
            cv.blit(icon_cv, start, cy - icon_cv.img.height // 2)
            start += iw + 3
        if mask is not None:
            stamp_mask(cv, mask, start, cy - th // 2, spec["accent"], shadow=OUTLINE)
            start += tw
        if header:
            hw = text_width(header, 1, spacing=1)
            draw_text(cv, bx0 + 1 + max(0, (inner_w - hw) // 2), bb + 2, header, spec["accent"], scale=1, spacing=1)
        return cv

    return compose


def _register_fascias():
    for name, spec in FASCIA_SPECS.items():
        full = f"wall_det_sign_{name}"

        def _make(spec_name=name, spec=spec):
            def fn():
                return _fascia_block(spec_name, spec)()
            return fn

        _facade(full, "fascia", f"Shop fascia light box for a {name}: icon + short sign text. Place beside a door only; never in runs.")(_make())


_register_fascias()


# --------------------------------------------------------------------------- #
#  ROOF VARIANTS + EDGE TRIM
# --------------------------------------------------------------------------- #
_ROOF_BASE = {
    "home": "tile_roof_home",
    "store": "tile_roof_store",
    "rust": "tile_roof_rust",
    "tar": "tile_roof_tar",
    "snow": "tile_roof_snow",
}


def _copy_tile(name):
    img = _TILE_FUNCS[name]()
    img = img.img if hasattr(img, "img") else img
    return img.convert("RGBA")


def _canvas_from_image(img):
    cv = Canvas(img.width, img.height)
    cv.img.paste(img, (0, 0))
    return cv


def _roof_variant(base_name, variant_seed, mirror=True):
    img = _copy_tile(base_name)
    if mirror:
        img = img.transpose(Image.FLIP_LEFT_RIGHT)
    cv = _canvas_from_image(img)
    px = cv.img.load()
    # a calm patch of newer snow / a missing shingle, deterministic per variant
    for x, y, (u, v) in ((x, y, tile_uv(x, y)) for y in range(TILE_H) for x in range(*_row_span(y))):
        if px[x, y][3] == 0:
            continue
        n = fbm(x, y, variant_seed, 7.0, 2)
        if n > 0.80 and bayer(x, y, variant_seed + 1, 2) < 0.62:
            cv.put(x, y, SNOW_DIM if n < 0.88 else SNOW_MID)
        elif n > 0.76 and bayer(x, y, variant_seed + 2, 3) < 0.35:
            cv.put(x, y, SNOW_SH)
        elif n < 0.18 and bayer(x, y, variant_seed + 3, 1) < 0.5:
            cv.put(x, y, darken(px[x, y]))
    return cv


def _row_span(y):
    x0, x1 = TILE_SPANS[y]
    return (x0, x1 + 1)


def _roof_edge(base_name, edge_seed):
    img = _copy_tile(base_name)
    cv = _canvas_from_image(img)
    px = cv.img.load()

    def opaque(x, y):
        return 0 <= x < TILE_W and 0 <= y < TILE_H and px[x, y][3] > 0

    # rain-shadow just inside the rim
    for y in range(TILE_H):
        x0, x1 = TILE_SPANS[y]
        for dx in (2, 3):
            for x in (x0 + dx, x1 - dx):
                if opaque(x, y) and bayer(x, y, edge_seed, 2) < 0.45:
                    cv.put(x, y, SLATE_0 if bayer(x, y, 1, 3) < 0.6 else OUTLINE)
    # raised parapet rim: concrete cap on the outer 2 px with snow on the lit side
    for y in range(TILE_H):
        x0, x1 = TILE_SPANS[y]
        for dx in (0, 1):
            for x in (x0 + dx, x1 - dx):
                if not opaque(x, y):
                    continue
                lit = dx == 0 and x <= TILE_W // 2
                if y < 3 or y > TILE_H - 4:
                    c = CONCRETE_HI if lit else CONCRETE_D
                elif lit:
                    c = SNOW_MID if bayer(x, y, edge_seed + 5, 1) < 0.55 else SNOW_HI
                else:
                    c = CONCRETE_D
                cv.put(x, y, c)
    # snow caught in the corner seams (only on pixels that already exist)
    for (cx, cy) in ((1, 16), (62, 16), (16, 1), (48, 1)):
        if opaque(cx, cy):
            cv.put(cx, cy, SNOW_HI)
    return cv


def _register_roofs():
    for family, base in _ROOF_BASE.items():
        vname = f"tile_roof_{family}_b"

        def _make_v(base=base, seed=_seed("roof_" + family)):
            def fn():
                return _roof_variant(base, seed)
            return fn

        _roof(vname, f"Roof variant for {base}: mirrored pattern phase plus a calm snow patch / missing shingle.")(_make_v())

        ename = f"tile_roof_edge_{family}"

        def _make_e(base=base, seed=_seed("edge_" + family)):
            def fn():
                return _roof_edge(base, seed)
            return fn

        _roof(ename, f"Roof edge/parapet trim for {base}: raised concrete rim with snow, used on footprint border cells.")(_make_e())


_register_roofs()
