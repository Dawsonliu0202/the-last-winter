"""Shared isometric geometry for the 64x32 ground tiles and 64x104 wall blocks."""

from __future__ import annotations

import math

from pixelkit import rnd

TILE_W, TILE_H = 64, 32
WALL_W, WALL_H = 64, 104
WALL_RISE = 72
WALL_TOP_Y = WALL_H - TILE_H  # 72: top cap starts here (in Unity y-up)
# note: in image coordinates the top cap occupies rows 0..31 and the base tip
# (Unity y=0) is the bottom row (row 103); the top diamond is Unity y=72..103.

# half-widths of the pixel-perfect 64x32 diamond:
# 1,3,5,...,31,31,29,...,1 -> rows of 2,6,10,...,62,62,58,...,2 pixels.
# This is the exact 2:1 pixel staircase (pixel-centre sampling of the 2:1
# diamond).  Rows 15/16 span x=1..62; columns 0 and 63 stay transparent.
_HALF = [2 * y + 1 for y in range(16)] + [2 * y + 1 for y in range(15, -1, -1)]


def tile_spans() -> dict[int, tuple[int, int]]:
    return {y: (TILE_W // 2 - _HALF[y], TILE_W // 2 + _HALF[y] - 1) for y in range(TILE_H)}


TILE_SPANS = tile_spans()
TILE_ROWS: dict[int, range] = {y: range(TILE_SPANS[y][0], TILE_SPANS[y][1] + 1) for y in TILE_SPANS}


def tile_uv(x: int, y: int) -> tuple[float, float]:
    """Local tile coordinates: u along the SE (right-down) edge, v along SW."""
    s = (y + 0.5) / 16.0
    d = (x + 0.5 - TILE_W / 2) / 32.0
    return ((s + d) * 0.5, (s - d) * 0.5)


def tile_edge_dist(x: int, y: int) -> tuple[float, float, float, float]:
    """Distances (in tile units, positive inside) to the four diamond edges."""
    u, v = tile_uv(x, y)
    return (u, 1 - u, v, 1 - v)


# --------------------------------------------------------------------------- #
#  value noise helpers
# --------------------------------------------------------------------------- #
def snoise(x: float, y: float, seed: int, cell: float = 8.0) -> float:
    fx, fy = x / cell, y / cell
    ix, iy = math.floor(fx), math.floor(fy)
    tx, ty = fx - ix, fy - iy
    tx = tx * tx * (3 - 2 * tx)
    ty = ty * ty * (3 - 2 * ty)
    a = rnd(int(ix), int(iy), seed)
    b = rnd(int(ix) + 1, int(iy), seed)
    c = rnd(int(ix), int(iy) + 1, seed)
    d = rnd(int(ix) + 1, int(iy) + 1, seed)
    return (a + (b - a) * tx) * (1 - ty) + (c + (d - c) * tx) * ty


def fbm(x: float, y: float, seed: int, cell: float = 10.0, octaves: int = 3) -> float:
    total, amp, norm = 0.0, 1.0, 0.0
    for i in range(octaves):
        total += snoise(x, y, seed + i * 17, cell / (2**i)) * amp
        norm += amp
        amp *= 0.5
    return total / norm


# --------------------------------------------------------------------------- #
#  wall faces
# --------------------------------------------------------------------------- #
def wall_face_top(x: int, face: str) -> int:
    """First image row of the vertical face that hangs below the top cap.

    face 'L' = SW-facing (image columns 0..31), 'R' = SE-facing (32..63).
    Each face column is 72 px tall; this produces the V-shaped bottom edge
    whose tip is at (32, 104) -> i.e. Unity base point (32, 0).
    """
    if face == "L":
        return math.ceil(16 + x / 2.0)
    return math.ceil(16 + (63 - x) / 2.0)


def wall_face_rows(x: int, face: str, h0: int = 0, h1: int = 71):
    """Iterate (image_y, local_h) for a face column. h=0 is the bottom."""
    top = wall_face_top(x, face)
    for h in range(h0, h1 + 1):
        yield top + (71 - h), h


def wall_pixel_in_face(x: int, y: int, face: str) -> bool:
    if face == "L":
        if not (0 <= x <= 31):
            return False
    else:
        if not (32 <= x <= 63):
            return False
    top = wall_face_top(x, face)
    return top <= y <= top + 71


WALL_L_COLS = list(range(0, 32))
WALL_R_COLS = list(range(32, 64))


class FacePainter:
    """Mixin-style helper: paints a 32 x 72 face given a pixel function.

    fn(lx, lh) -> colour tuple or None, where lx is 0..31 (from the left edge
    of the face in image space) and lh is height above the base (0..71).
    """

    def __init__(self, canvas):
        self.cv = canvas

    def paint(self, face: str, fn, x0: int = 0, x1: int = 31):
        cv = self.cv
        for lx in range(x0, x1 + 1):
            gx = lx if face == "L" else 32 + lx
            top = wall_face_top(gx, face)
            for h in range(72):
                c = fn(lx, h)
                if c is not None:
                    cv.put(gx, top + (71 - h), c)

    def put(self, face: str, lx: int, lh: int, c) -> None:
        if not (0 <= lx <= 31 and 0 <= lh <= 71):
            return
        gx = lx if face == "L" else 32 + lx
        self.cv.put(gx, wall_face_top(gx, face) + (71 - lh), c)
