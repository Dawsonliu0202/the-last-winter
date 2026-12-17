"""Clean, low-noise ground tiles (Stage 1 look) as part of the art pack.

Why this module exists
----------------------
The 2D slice shipped with hand-tuned, deliberately calm ground tiles (soft broad
shading, no per-pixel speckle) produced by ``Tools/ArtGen/stage1_art_fix.py``.
Those filenames also exist in ``tiles.py`` (TILE_ORDER), so re-running the pack
generator silently reverted the ground to the old noisy "TV snow" fields.

This module re-registers the calm versions inside the pack, so
``generate_iso_world.py`` is the single source of truth again and the ground no
longer changes colour family whenever the pack is regenerated.

Registered names (override TILE_FUNCS):
    tile_snow_a/b/c, tile_snow_dirt, tile_road_a/b/c, tile_under_a/b, tile_ice
"""

from __future__ import annotations

import math

from palette import *
from pixelkit import Canvas, bayer
from iso import TILE_W, TILE_H, TILE_ROWS, tile_uv
from tiles import tile


def _iter_diamond():
    for y in range(TILE_H):
        for x in TILE_ROWS[y]:
            yield x, y, tile_uv(x, y)


def _periodic_noise(u, v, seed, freq=2.0):
    """Smooth tileable-friendly low-frequency field on [0,1]x[0,1] (edges match)."""
    a = 2.0 * math.pi * u
    b = 2.0 * math.pi * v
    s1 = (seed * 0.73) % 6.283
    s2 = (seed * 1.37) % 6.283
    s3 = (seed * 2.11) % 6.283
    val = (
        0.45 * math.sin(a * freq + s1) * math.cos(b * freq + s2)
        + 0.30 * math.cos((a + b) * freq + s3)
        + 0.25 * math.sin((a - b) * freq * 1.0 + s1 + s2)
    )
    return 0.5 + 0.5 * val


SNOW_0 = (164, 174, 184, 255)
SNOW_1 = (182, 192, 200, 255)
SNOW_2 = (198, 206, 212, 255)
SNOW_3 = (212, 219, 224, 255)

DIRT_0 = (118, 114, 108, 255)
DIRT_1 = (138, 134, 128, 255)
DIRT_2 = (158, 158, 156, 255)

ASPH_0 = (48, 53, 59, 255)
ASPH_1 = (58, 64, 71, 255)
ASPH_2 = (70, 77, 85, 255)
FROST = (124, 134, 144, 255)

CONC_0 = (76, 81, 86, 255)
CONC_1 = (88, 94, 100, 255)
CONC_2 = (102, 108, 114, 255)
SEAM = (60, 64, 69, 255)

ICE_0 = (102, 126, 140, 255)
ICE_1 = (122, 148, 162, 255)
ICE_2 = (146, 170, 182, 255)
ICE_TOP = (176, 196, 206, 255)

# The calm ground ramp is its own close-tone ramp (it deliberately avoids the high
# contrast snow anchors used by props); it is registered with the pack palette gate
# instead of being silently off-palette.
GROUND_PALETTE = {
    SNOW_0[:3], SNOW_1[:3], SNOW_2[:3], SNOW_3[:3],
    DIRT_0[:3], DIRT_1[:3], DIRT_2[:3],
    ASPH_0[:3], ASPH_1[:3], ASPH_2[:3], FROST[:3],
    CONC_0[:3], CONC_1[:3], CONC_2[:3], SEAM[:3],
    ICE_0[:3], ICE_1[:3], ICE_2[:3], ICE_TOP[:3],
    (36, 40, 46),  # hairline road crack
}


def _snow_tile(idx):
    cv = Canvas(TILE_W, TILE_H)
    seed = 101 + idx * 17
    for x, y, (u, v) in _iter_diamond():
        n = _periodic_noise(u, v, seed, freq=1.0)
        n2 = _periodic_noise(u, v, seed + 5, freq=2.0)
        val = 0.68 * n + 0.32 * n2
        if val < 0.24:
            c = SNOW_0 if bayer(x, y, seed, 1) > (val / 0.24) * 0.5 else SNOW_1
        elif val < 0.62:
            c = SNOW_1 if bayer(x, y, seed, 2) > ((val - 0.24) / 0.38) else SNOW_2
        elif val < 0.88:
            c = SNOW_2
        else:
            c = SNOW_3 if bayer(x, y, seed, 3) < 0.55 else SNOW_2
        cv.put(x, y, c)
    return cv


@tile
def tile_snow_a():
    return _snow_tile(0)


@tile
def tile_snow_b():
    return _snow_tile(1)


@tile
def tile_snow_c():
    return _snow_tile(2)


@tile
def tile_snow_dirt():
    cv = Canvas(TILE_W, TILE_H)
    for x, y, (u, v) in _iter_diamond():
        n = _periodic_noise(u, v, 211, freq=1.0) * 0.65 + _periodic_noise(u, v, 217, freq=2.0) * 0.35
        if n < 0.30:
            c = DIRT_0 if bayer(x, y, 7, 1) < 0.55 else DIRT_1
        elif n < 0.65:
            c = DIRT_1 if bayer(x, y, 7, 2) < 0.65 else DIRT_2
        elif n < 0.85:
            c = DIRT_2
        else:
            c = SNOW_1 if bayer(x, y, 7, 3) < 0.6 else DIRT_2
        cv.put(x, y, c)
    return cv


def _road_tile(idx):
    cv = Canvas(TILE_W, TILE_H)
    seed = 301 + idx * 23
    for x, y, (u, v) in _iter_diamond():
        n = _periodic_noise(u, v, seed, freq=1.0) * 0.7 + _periodic_noise(u, v, seed + 9, freq=2.0) * 0.3
        if n < 0.35:
            c = ASPH_0 if bayer(x, y, seed, 1) < 0.65 else ASPH_1
        elif n < 0.78:
            c = ASPH_1 if bayer(x, y, seed, 2) < 0.72 else ASPH_2
        else:
            c = ASPH_2
        if idx == 2 and n > 0.86 and bayer(x, y, seed, 4) < 0.35:
            c = FROST
        if idx == 2 and abs((u - 0.5) - (v - 0.5) * 0.6) < 0.018 and 0.25 < u < 0.75:
            c = (36, 40, 46, 255)
        cv.put(x, y, c)
    return cv


@tile
def tile_road_a():
    return _road_tile(0)


@tile
def tile_road_b():
    return _road_tile(1)


@tile
def tile_road_c():
    return _road_tile(2)


def _under_tile(idx):
    cv = Canvas(TILE_W, TILE_H)
    seed = 401 + idx * 19
    for x, y, (u, v) in _iter_diamond():
        n = _periodic_noise(u, v, seed, freq=1.0)
        c = CONC_0 if n < 0.3 else (CONC_1 if n < 0.75 else CONC_2)
        if bayer(x, y, seed, 2) < 0.14:
            c = CONC_0 if c == CONC_1 else CONC_1
        if u < 0.04 or v < 0.04:
            c = SEAM if bayer(x, y, seed, 3) < 0.6 else CONC_0
        cv.put(x, y, c)
    return cv


@tile
def tile_under_a():
    return _under_tile(0)


@tile
def tile_under_b():
    return _under_tile(1)


@tile
def tile_ice():
    cv = Canvas(TILE_W, TILE_H)
    for x, y, (u, v) in _iter_diamond():
        n = _periodic_noise(u, v, 509, freq=1.0) * 0.72 + _periodic_noise(u, v, 521, freq=2.0) * 0.28
        if n < 0.28:
            c = ICE_0
        elif n < 0.65:
            c = ICE_1 if bayer(x, y, 5, 1) < 0.7 else ICE_0
        elif n < 0.88:
            c = ICE_2 if bayer(x, y, 5, 2) < 0.75 else ICE_1
        else:
            c = ICE_TOP if bayer(x, y, 5, 3) < 0.55 else ICE_2
        if abs(u * 0.8 - v + 0.12) < 0.015 and 0.18 < u < 0.82:
            c = ICE_TOP
        cv.put(x, y, c)
    return cv
