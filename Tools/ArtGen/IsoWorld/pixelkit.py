"""Hard-edged pixel drawing toolkit used by the IsoWorld art generator.

Everything is rasterised at 1:1 pixel resolution with pixel-centre coverage
tests, so no anti-aliasing ever happens.  Shapes are intentionally crude:
the hand-made look comes from layering clusters, dithering, edge wear and
hand placed highlights on top of these primitives.
"""

from __future__ import annotations

import math
from typing import Iterable, Sequence

from PIL import Image

from palette import CLEAR, OUTLINE

Color = tuple[int, int, int, int]


# --------------------------------------------------------------------------- #
#  deterministic helpers
# --------------------------------------------------------------------------- #
def rnd(x: int, y: int, seed: int = 0) -> float:
    """Integer hash -> float in [0, 1).  Stable across Python runs."""
    n = (x * 374761393 + y * 668265263 + seed * 2147483647) & 0xFFFFFFFF
    n = (n ^ (n >> 13)) * 1274126177 & 0xFFFFFFFF
    n = n ^ (n >> 16)
    return (n & 0xFFFFFF) / float(0x1000000)


def irnd(x: int, y: int, seed: int, lo: int, hi: int) -> int:
    """Deterministic integer in [lo, hi]."""
    return lo + int(rnd(x, y, seed) * (hi - lo + 1))


BAYER4 = (
    (0, 8, 2, 10),
    (12, 4, 14, 6),
    (3, 11, 1, 9),
    (15, 7, 13, 5),
)


def bayer(x: int, y: int, ox: int = 0, oy: int = 0) -> float:
    return (BAYER4[(y + oy) & 3][(x + ox) & 3] + 0.5) / 16.0


def dither(x: int, y: int, level: float, c0: Color, c1: Color, ox: int = 0, oy: int = 0) -> Color:
    """Bayer dither between two colours.  level=0 -> c0, level=1 -> c1."""
    return c1 if bayer(x, y, ox, oy) < level else c0


# --------------------------------------------------------------------------- #
#  canvas
# --------------------------------------------------------------------------- #
class Canvas:
    def __init__(self, w: int, h: int, bg: Color = CLEAR):
        self.w = w
        self.h = h
        self.img = Image.new("RGBA", (w, h), bg)
        self.px = self.img.load()

    # -- low level -----------------------------------------------------------
    def put(self, x: int, y: int, c: Color) -> None:
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[x, y] = c

    def get(self, x: int, y: int) -> Color:
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.px[x, y]
        return CLEAR

    def erase(self, x: int, y: int) -> None:
        self.put(x, y, CLEAR)

    def hline(self, x0: int, x1: int, y: int, c: Color) -> None:
        if x1 < x0:
            x0, x1 = x1, x0
        for x in range(x0, x1 + 1):
            self.put(x, y, c)

    def vline(self, x: int, y0: int, y1: int, c: Color) -> None:
        if y1 < y0:
            y0, y1 = y1, y0
        for y in range(y0, y1 + 1):
            self.put(x, y, c)

    def rect(self, x0: int, y0: int, x1: int, y1: int, c: Color) -> None:
        self.hline(x0, x1, y0, c)
        self.hline(x0, x1, y1, c)
        self.vline(x0, y0, y1, c)
        self.vline(x1, y0, y1, c)

    def fill_rect(self, x0: int, y0: int, x1: int, y1: int, c: Color) -> None:
        for y in range(min(y0, y1), max(y0, y1) + 1):
            self.hline(min(x0, x1), max(x0, x1), y, c)

    # -- ellipses (pixel centre tests) --------------------------------------
    def fill_ellipse(self, cx: float, cy: float, rx: float, ry: float, c: Color) -> None:
        for y in range(math.floor(cy - ry - 0.5), math.ceil(cy + ry + 0.5) + 1):
            dy = (y + 0.5 - cy) / ry
            if abs(dy) > 1.0:
                continue
            half = rx * math.sqrt(max(0.0, 1.0 - dy * dy))
            x0 = math.ceil(cx - half - 0.5)
            x1 = math.floor(cx + half - 0.5)
            for x in range(x0, x1 + 1):
                self.put(x, y, c)

    def ellipse_outline(self, cx: float, cy: float, rx: float, ry: float, c: Color) -> None:
        inside = set()
        for y in range(math.floor(cy - ry - 1), math.ceil(cy + ry + 1) + 1):
            for x in range(math.floor(cx - rx - 1), math.ceil(cx + rx + 1) + 1):
                dx = (x + 0.5 - cx) / max(rx, 1e-6)
                dy = (y + 0.5 - cy) / max(ry, 1e-6)
                if dx * dx + dy * dy <= 1.0:
                    inside.add((x, y))
        for (x, y) in inside:
            for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if (nx, ny) not in inside:
                    self.put(nx, ny, c)

    # -- polygons -------------------------------------------------------------
    def fill_poly(self, pts: Sequence[tuple[float, float]], c: Color) -> None:
        if len(pts) < 3:
            return
        ys = [p[1] for p in pts]
        y0 = math.floor(min(ys))
        y1 = math.ceil(max(ys))
        n = len(pts)
        for y in range(y0, y1 + 1):
            yc = y + 0.5
            xs: list[float] = []
            for i in range(n):
                x1, y1_ = pts[i]
                x2, y2_ = pts[(i + 1) % n]
                if (y1_ <= yc < y2_) or (y2_ <= yc < y1_):
                    t = (yc - y1_) / (y2_ - y1_)
                    xs.append(x1 + t * (x2 - x1))
            xs.sort()
            for i in range(0, len(xs) - 1, 2):
                xa, xb = xs[i], xs[i + 1]
                x0 = math.ceil(xa - 0.5)
                x1 = math.floor(xb - 0.5)
                if x1 >= x0:
                    self.hline(x0, x1, y, c)

    def poly_outline(self, pts: Sequence[tuple[float, float]], c: Color) -> None:
        n = len(pts)
        for i in range(n):
            self.line(pts[i][0], pts[i][1], pts[(i + 1) % n][0], pts[(i + 1) % n][1], c)

    def line(self, x0: float, y0: float, x1: float, y1: float, c: Color, thick: int = 1) -> None:
        """Bresenham-ish hard line (pixel centres)."""
        x0i, y0i = round(x0), round(y0)
        x1i, y1i = round(x1), round(y1)
        dx = abs(x1i - x0i)
        dy = abs(y1i - y0i)
        sx = 1 if x0i < x1i else -1
        sy = 1 if y0i < y1i else -1
        err = dx - dy
        while True:
            for ox in range(thick):
                for oy in range(thick):
                    self.put(x0i + ox, y0i + oy, c)
            if x0i == x1i and y0i == y1i:
                break
            e2 = 2 * err
            if e2 > -dy:
                err -= dy
                x0i += sx
            if e2 < dx:
                err += dx
                y0i += sy

    # -- pixel clusters ---------------------------------------------------------
    def cluster(self, pts: Iterable[tuple[int, int]], c: Color) -> None:
        for x, y in pts:
            self.put(x, y, c)

    def splatter(self, x0: int, y0: int, x1: int, y1: int, c: Color, seed: int, density: float = 0.15) -> None:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if rnd(x, y, seed) < density:
                    self.put(x, y, c)

    # -- image composition --------------------------------------------------------
    def blit(self, other: "Canvas | Image.Image", ox: int = 0, oy: int = 0) -> None:
        if isinstance(other, Canvas):
            src = other.img
        else:
            src = other
        sw, sh = src.size
        spx = src.load()
        for y in range(sh):
            ty = oy + y
            if ty < 0 or ty >= self.h:
                continue
            for x in range(sw):
                tx = ox + x
                if 0 <= tx < self.w:
                    p = spx[x, y]
                    if p[3] > 0:
                        if p[3] == 255:
                            self.px[tx, ty] = p
                        else:
                            # manual source-over (only used by soft FX)
                            dr, dg, db, da = self.px[tx, ty]
                            a = p[3] / 255.0
                            na = a + da / 255.0 * (1 - a)
                            if na <= 0:
                                continue
                            nr = int((p[0] * a + dr * (da / 255.0) * (1 - a)) / na)
                            ng = int((p[1] * a + dg * (da / 255.0) * (1 - a)) / na)
                            nb = int((p[2] * a + db * (da / 255.0) * (1 - a)) / na)
                            self.px[tx, ty] = (nr, ng, nb, int(round(na * 255)))

    def flip_x(self) -> "Canvas":
        out = Canvas(self.w, self.h)
        out.img = self.img.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        out.px = out.img.load()
        return out

    def crop(self, x0: int, y0: int, x1: int, y1: int) -> "Canvas":
        out = Canvas(x1 - x0, y1 - y0)
        out.blit(self, -x0, -y0)
        return out

    def scaled(self, k: int) -> "Canvas":
        out = Canvas(self.w * k, self.h * k)
        for y in range(self.h):
            for x in range(self.w):
                p = self.px[x, y]
                if p[3] > 0:
                    for oy in range(k):
                        for ox in range(k):
                            out.px[x * k + ox, y * k + oy] = p
        return out

    def alpha_bbox(self) -> tuple[int, int, int, int] | None:
        xs, ys = [], []
        for y in range(self.h):
            for x in range(self.w):
                if self.px[x, y][3] > 0:
                    xs.append(x)
                    ys.append(y)
        if not xs:
            return None
        return (min(xs), min(ys), max(xs), max(ys))

    def opaque_count(self) -> int:
        n = 0
        for y in range(self.h):
            for x in range(self.w):
                if self.px[x, y][3] > 0:
                    n += 1
        return n


# --------------------------------------------------------------------------- #
#  post processing
# --------------------------------------------------------------------------- #
def add_outline(cv: Canvas, color: Color = OUTLINE, diagonal: bool = False, alpha_min: int = 200) -> None:
    """Add a 1px outline in transparent pixels touching opaque pixels."""
    src = cv.px
    targets = []
    for y in range(cv.h):
        for x in range(cv.w):
            if src[x, y][3] >= alpha_min:
                continue
            neighbours = [(x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)]
            if diagonal:
                neighbours += [(x - 1, y - 1), (x + 1, y - 1), (x - 1, y + 1), (x + 1, y + 1)]
            for nx, ny in neighbours:
                if 0 <= nx < cv.w and 0 <= ny < cv.h and src[nx, ny][3] >= alpha_min:
                    targets.append((x, y))
                    break
    for x, y in targets:
        src[x, y] = color


def outline_mask(mask: set[tuple[int, int]], diagonal: bool = False) -> set[tuple[int, int]]:
    out = set()
    for (x, y) in mask:
        nb = [(x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)]
        if diagonal:
            nb += [(x - 1, y - 1), (x + 1, y - 1), (x - 1, y + 1), (x + 1, y + 1)]
        for p in nb:
            if p not in mask:
                out.add(p)
    return out


# --------------------------------------------------------------------------- #
#  iso geometry helpers
# --------------------------------------------------------------------------- #
def iso_box(
    cv: Canvas,
    sx: float,
    sy: float,
    w: float,
    d: float,
    h: float,
    top: Color,
    left: Color,
    right: Color,
    outline: Color | None = None,
) -> dict:
    """Draw an isometric cuboid.

    (sx, sy) is the *base* south (lowest, front) corner, i.e. the anchor.
    w = footprint length along the screen-right-down axis (SE face width),
    d = footprint length along the screen-left-down axis (SW face width),
    h = height.  Returns the key points (base and top) for extra detailing.
    """
    S = (sx, sy)
    E = (sx + d, sy - d * 0.5)
    W = (sx - w, sy - w * 0.5)
    N = (sx - w + d, sy - (w + d) * 0.5)
    base = {"S": S, "E": E, "W": W, "N": N}
    topc = {k: (v[0], v[1] - h) for k, v in base.items()}
    # left (SW-facing) face, right (SE-facing) face, then cap
    cv.fill_poly([W, S, (S[0], S[1] - h), (W[0], W[1] - h)], left)
    cv.fill_poly([S, E, (E[0], E[1] - h), (S[0], S[1] - h)], right)
    cv.fill_poly([topc["N"], topc["E"], topc["S"], topc["W"]], top)
    if outline is not None:
        cv.line(W[0], W[1], S[0], S[1], outline)
        cv.line(S[0], S[1], E[0], E[1], outline)
        cv.line(W[0], W[1] - h, S[0], S[1] - h, outline)
        cv.line(S[0], S[1] - h, E[0], E[1] - h, outline)
        cv.line(W[0], W[1] - h, topc["N"][0], topc["N"][1], outline)
        cv.line(topc["N"][0], topc["N"][1], E[0], E[1] - h, outline)
    return {"base": base, "top": topc}


# --------------------------------------------------------------------------- #
#  3x5 pixel font
# --------------------------------------------------------------------------- #
FONT: dict[str, tuple[str, ...]] = {
    "0": ("###", "#.#", "#.#", "#.#", "###"),
    "1": (".#.", "##.", ".#.", ".#.", "###"),
    "2": ("###", "..#", "###", "#..", "###"),
    "3": ("###", "..#", "###", "..#", "###"),
    "4": ("#.#", "#.#", "###", "..#", "..#"),
    "5": ("###", "#..", "###", "..#", "###"),
    "6": ("###", "#..", "###", "#.#", "###"),
    "7": ("###", "..#", "..#", "..#", "..#"),
    "8": ("###", "#.#", "###", "#.#", "###"),
    "9": ("###", "#.#", "###", "..#", "###"),
    "A": (".#.", "#.#", "###", "#.#", "#.#"),
    "B": ("##.", "#.#", "##.", "#.#", "##."),
    "C": (".##", "#..", "#..", "#..", ".##"),
    "D": ("##.", "#.#", "#.#", "#.#", "##."),
    "E": ("###", "#..", "##.", "#..", "###"),
    "F": ("###", "#..", "##.", "#..", "#.."),
    "G": (".##", "#..", "#.#", "#.#", ".##"),
    "H": ("#.#", "#.#", "###", "#.#", "#.#"),
    "I": ("###", ".#.", ".#.", ".#.", "###"),
    "J": ("..#", "..#", "..#", "#.#", ".#."),
    "K": ("#.#", "#.#", "##.", "#.#", "#.#"),
    "L": ("#..", "#..", "#..", "#..", "###"),
    "M": ("#.#", "###", "###", "#.#", "#.#"),
    "N": ("#.#", "###", "###", "###", "#.#"),
    "O": ("###", "#.#", "#.#", "#.#", "###"),
    "P": ("###", "#.#", "###", "#..", "#.."),
    "Q": ("###", "#.#", "#.#", "###", "..#"),
    "R": ("###", "#.#", "##.", "#.#", "#.#"),
    "S": (".##", "#..", ".#.", "..#", "##."),
    "T": ("###", ".#.", ".#.", ".#.", ".#."),
    "U": ("#.#", "#.#", "#.#", "#.#", "###"),
    "V": ("#.#", "#.#", "#.#", "#.#", ".#."),
    "W": ("#.#", "#.#", "###", "###", "#.#"),
    "X": ("#.#", "#.#", ".#.", "#.#", "#.#"),
    "Y": ("#.#", "#.#", ".#.", ".#.", ".#."),
    "Z": ("###", "..#", ".#.", "#..", "###"),
    " ": ("...", "...", "...", "...", "..."),
    "!": (".#.", ".#.", ".#.", "...", ".#."),
    "-": ("...", "...", "###", "...", "..."),
    ".": ("...", "...", "...", "...", ".#."),
    "/": ("..#", "..#", ".#.", "#..", "#.."),
    "&": (".#.", "#.#", ".#.", "#.#", ".##"),
    "'": (".#.", ".#.", "...", "...", "..."),
    "+": ("...", ".#.", "###", ".#.", "..."),
    ":": ("...", ".#.", "...", ".#.", "..."),
    "*": ("...", ".#.", "###", ".#.", "..."),
}


def text_width(text: str, scale: int = 1, spacing: int = 1) -> int:
    return len(text) * (3 * scale + spacing) - spacing if text else 0


def draw_text(
    cv: Canvas,
    x: int,
    y: int,
    text: str,
    color: Color,
    scale: int = 1,
    spacing: int = 1,
    shadow: Color | None = None,
    skew: float = 0.0,
) -> int:
    """Draw 3x5 pixel text.  skew = dy per dx (0.5 matches 2:1 iso faces)."""
    cx = x
    for ch in text.upper():
        glyph = FONT.get(ch, FONT[" "])
        for gy, row in enumerate(glyph):
            for gx, bit in enumerate(row):
                if bit != "#":
                    continue
                for sy in range(scale):
                    for sx in range(scale):
                        px = cx + gx * scale + sx
                        py = y + gy * scale + sy
                        if skew:
                            py += int(round((px - x) * skew))
                        if shadow is not None:
                            cv.put(px + 1, py + 1, shadow)
                        cv.put(px, py, color)
        cx += 3 * scale + spacing
    return cx - spacing


# --------------------------------------------------------------------------- #
#  misc
# --------------------------------------------------------------------------- #
def span_poly_row(pts: Sequence[tuple[float, float]]) -> dict[int, tuple[int, int]]:
    """Return y -> (x0, x1) inclusive spans for a polygon (pixel centres)."""
    ys = [p[1] for p in pts]
    out: dict[int, tuple[int, int]] = {}
    n = len(pts)
    for y in range(math.floor(min(ys)), math.ceil(max(ys)) + 1):
        yc = y + 0.5
        xs: list[float] = []
        for i in range(n):
            x1, y1 = pts[i]
            x2, y2 = pts[(i + 1) % n]
            if (y1 <= yc < y2) or (y2 <= yc < y1):
                t = (yc - y1) / (y2 - y1)
                xs.append(x1 + t * (x2 - x1))
        xs.sort()
        if len(xs) >= 2:
            out[y] = (math.ceil(xs[0] - 0.5), math.floor(xs[-1] - 0.5))
    return out
