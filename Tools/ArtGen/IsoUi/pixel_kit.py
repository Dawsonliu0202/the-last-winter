#!/usr/bin/env python3
"""pixel_kit.py — shared pixel-art toolkit for the "Grayport Wanderer's Ledger" (灰港流浪手记) UI kit.

Everything here is strict 1:1 pixel art:
  * no anti-aliasing, no smooth gradients
  * RGBA output, transparent where appropriate
  * palette locked to the game world (15 core colours + a small documented set of derived tints)

The generator scripts in this folder all import this module.  Run ``python build_all.py``
to regenerate every asset, manifest.json and the QA contact sheets.
"""

from __future__ import annotations

import json
import math
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")

ROOT = Path(__file__).resolve().parents[3]
UI_DIR = ROOT / "Assets" / "_Project" / "Art" / "Iso" / "UI"
GEN_DIR = Path(__file__).resolve().parent
FONT_DIR = ROOT / "Tools" / "Fonts" / "ark-12-proportional"
FONT_ZH = FONT_DIR / "ark-pixel-12px-proportional-zh_hans.ttf"
FONT_LATIN = FONT_DIR / "ark-pixel-12px-proportional-latin.ttf"

# ---------------------------------------------------------------------------
# Palette
# ---------------------------------------------------------------------------


def hx(value: str, alpha: int = 255) -> tuple[int, int, int, int]:
    value = value.lstrip("#")
    return (int(value[0:2], 16), int(value[2:4], 16), int(value[4:6], 16), alpha)


# --- core palette (locked by art direction; 15 colours) --------------------
INK0 = hx("10161d")
STEEL0 = hx("1b2732")
STEEL1 = hx("2c3c49")
STEEL2 = hx("4a5c67")
STEEL3 = hx("7d8c95")
SNOW = hx("dbe5e8")
PAPER0 = hx("d7c8a8")
PAPER1 = hx("b9a684")
PAPER2 = hx("8f7d5e")
INKB = hx("241f18")
AMBER = hx("e08a2e")
AMBER_HI = hx("ffbb5c")
FIRE = hx("ffe7a0")
RED = hx("b23d2b")
GREEN = hx("536b50")

# Alias used a lot
INK = INKB
PANEL_BG = STEEL0

# --- derived tints (all are mixes / neighbours of the core palette) --------
STEEL_HI = hx("aebbc1")
STEEL_DEEP = hx("0b1016")
PAPER_HI = hx("e8dcc0")
PAPER_LO = hx("6e5f47")
INK_SOFT = hx("3a3227")
RED_DK = hx("7c2a20")
RED_LT = hx("d86a55")
AMBER_DK = hx("8a5122")
BRASS_DK = hx("7a4e1e")
BRASS = hx("b57c37")
GREEN_DK = hx("33452f")
GREEN_LT = hx("7d9872")
GREEN_HI = hx("a3b892")
WOOD_DK = hx("3b2c21")
WOOD = hx("6b4a2f")
WOOD_LT = hx("8f6a45")
WOOD_HI = hx("b39062")
LEATHER_DK = hx("30231a")
LEATHER = hx("5a4330")
LEATHER_LT = hx("7d5c3e")
LEATHER_HI = hx("a17a52")
CARD_DK = hx("7a5b37")
CARD = hx("a8814f")
CARD_LT = hx("c9a267")
SKIN_DK = hx("6e4b3a")
SKIN = hx("a67a5c")
SKIN_LT = hx("c99b75")
SKIN_HI = hx("e3bb93")
RUST_DK = hx("5a3226")
RUST = hx("8a4a30")
RUST_LT = hx("b46a3c")
COPPER_DK = hx("7a4630")
COPPER = hx("b06a3a")
COPPER_LT = hx("d98f52")
COPPER_HI = hx("f2b878")
COLD_DK = hx("22323f")
COLD = hx("3f5a6b")
COLD_LT = hx("6d8d9e")
COLD_HI = hx("a9c6d2")
HAM_DK = hx("8f4038")
HAM = hx("c9756a")
HAM_LT = hx("e3a093")
CREAM_DK = hx("c2ad88")
CREAM = hx("e6d8b6")
CREAM_LT = hx("f4ecd6")
GLASS_HI = hx("eef6f6")

CORE_PALETTE = {
    "ink_black": "#10161d",
    "steel_0": "#1b2732",
    "steel_1": "#2c3c49",
    "steel_2": "#4a5c67",
    "steel_3": "#7d8c95",
    "snow": "#dbe5e8",
    "paper_0": "#d7c8a8",
    "paper_1": "#b9a684",
    "paper_2": "#8f7d5e",
    "ink": "#241f18",
    "amber": "#e08a2e",
    "amber_hi": "#ffbb5c",
    "fire": "#ffe7a0",
    "red": "#b23d2b",
    "green": "#536b50",
}

# ---------------------------------------------------------------------------
# Basic drawing helpers (all hard-edged, overwrite semantics)
# ---------------------------------------------------------------------------


def canvas(w: int, h: int) -> Image.Image:
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def solid(size: tuple[int, int], color: tuple[int, int, int, int]) -> Image.Image:
    if len(color) == 3:
        color = (*color, 255)
    return Image.new("RGBA", size, color)


def put(img: Image.Image, x: int, y: int, color) -> None:
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((int(x), int(y)), color)


def rect(img: Image.Image, x0: int, y0: int, x1: int, y1: int, color) -> None:
    """Inclusive filled rectangle."""
    x0, x1 = sorted((int(x0), int(x1)))
    y0, y1 = sorted((int(y0), int(y1)))
    x0 = max(0, x0)
    y0 = max(0, y0)
    x1 = min(img.width - 1, x1)
    y1 = min(img.height - 1, y1)
    if x1 < x0 or y1 < y0:
        return
    img.paste(solid((x1 - x0 + 1, y1 - y0 + 1), color), (x0, y0))


def hline(img, x0, x1, y, color):
    rect(img, x0, y, x1, y, color)


def vline(img, x, y0, y1, color):
    rect(img, x, y0, x, y1, color)


def frame(img, x0, y0, x1, y1, color, width=1, inner=None):
    """Rectangular frame; optional inner fill."""
    if inner is not None:
        rect(img, x0 + width, y0 + width, x1 - width, y1 - width, inner)
    for i in range(width):
        hline(img, x0 + i, x1 - i, y0 + i, color)
        hline(img, x0 + i, x1 - i, y1 - i, color)
        vline(img, x0 + i, y0 + i, y1 - i, color)
        vline(img, x1 - i, y0 + i, y1 - i, color)


def _apply_mask(img, mask, color):
    if color is None:
        return
    img.paste(solid(img.size, color), mask=mask)


def poly(img, pts, color, mask=None):
    m = Image.new("L", img.size, 0)
    ImageDraw.Draw(m).polygon([(float(x), float(y)) for x, y in pts], fill=255)
    if mask is not None:
        m = ImageChops.multiply(m, mask)
    _apply_mask(img, m, color)


def ellipse(img, cx, cy, rx, ry, color, mask=None):
    m = Image.new("L", img.size, 0)
    ImageDraw.Draw(m).ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=255)
    if mask is not None:
        m = ImageChops.multiply(m, mask)
    _apply_mask(img, m, color)


def circle(img, cx, cy, r, color, mask=None):
    ellipse(img, cx, cy, r, r, color, mask)


def ellipse_ring(img, cx, cy, rx, ry, thickness, color, mask=None):
    outer = Image.new("L", img.size, 0)
    ImageDraw.Draw(outer).ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=255)
    inner = Image.new("L", img.size, 0)
    ImageDraw.Draw(inner).ellipse(
        (cx - rx + thickness, cy - ry + thickness, cx + rx - thickness, cy + ry - thickness), fill=255
    )
    ring = ImageChops.subtract(outer, inner)
    if mask is not None:
        ring = ImageChops.multiply(ring, mask)
    _apply_mask(img, ring, color)


def _bresenham(x0, y0, x1, y1):
    x0, y0, x1, y1 = int(round(x0)), int(round(y0)), int(round(x1)), int(round(y1))
    dx = abs(x1 - x0)
    dy = -abs(y1 - y0)
    sx = 1 if x0 < x1 else -1
    sy = 1 if y0 < y1 else -1
    err = dx + dy
    while True:
        yield x0, y0
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy
            x0 += sx
        if e2 <= dx:
            err += dx
            y0 += sy


def line(img, pts, color, width=1, joint="curve"):
    """Crisp polyline. width=1 uses a Bresenham walk; thicker uses Pillow's hard-edged line."""
    pts = [(int(round(x)), int(round(y))) for x, y in pts]
    if width <= 1:
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            for x, y in _bresenham(x0, y0, x1, y1):
                put(img, x, y, color)
        if len(pts) == 1:
            put(img, pts[0][0], pts[0][1], color)
    else:
        m = Image.new("L", img.size, 0)
        ImageDraw.Draw(m).line(pts, fill=255, width=width, joint=joint)
        _apply_mask(img, m, color)


# ---------------------------------------------------------------------------
# Masks, dither, noise, outline
# ---------------------------------------------------------------------------


def alpha_mask(img: Image.Image) -> Image.Image:
    return img.getchannel("A").point(lambda v: 255 if v > 0 else 0)


def dilate(mask: Image.Image, diag: bool = False) -> Image.Image:
    w, h = mask.size
    src = mask.load()
    out = Image.new("L", (w, h), 0)
    dst = out.load()
    offsets = [(1, 0), (-1, 0), (0, 1), (0, -1)]
    if diag:
        offsets += [(1, 1), (1, -1), (-1, 1), (-1, -1)]
    for y in range(h):
        for x in range(w):
            if src[x, y]:
                dst[x, y] = 255
                continue
            for dx, dy in offsets:
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src[nx, ny]:
                    dst[x, y] = 255
                    break
    return out


def outline(img: Image.Image, color=INK0, diag: bool = False) -> Image.Image:
    """Adds a 1px outer outline to every opaque silhouette (in place, returns img)."""
    m = alpha_mask(img)
    d = dilate(m, diag=diag)
    ring = ImageChops.multiply(d, ImageChops.invert(m))
    img.paste(solid(img.size, color), mask=ring)
    return img


def chomp_outline(img: Image.Image, color=INK0, diag: bool = True) -> Image.Image:
    """Replaces the outermost opaque ring of each silhouette with ``color`` (inner line)."""
    m = alpha_mask(img)
    inv = ImageChops.invert(m)
    inner = ImageChops.multiply(m, inv)  # placeholder, replaced below
    # erode = pixels whose neighbours are all opaque
    eroded = ImageChops.invert(dilate(ImageChops.invert(m), diag=diag))
    ring = ImageChops.subtract(m, eroded)
    img.paste(solid(img.size, color), mask=ring)
    return img


def rand01(x: int, y: int, seed: int = 0) -> float:
    n = (x * 374761393 + y * 668265263 + (seed + 1) * 1442695041) & 0xFFFFFFFF
    n ^= n >> 13
    n = (n * 1274126177) & 0xFFFFFFFF
    n ^= n >> 16
    return (n & 0xFFFF) / 65535.0


def noise(img, box, colors, density=0.1, seed=0, period=None, only_opaque=True, weights=None):
    """Sprinkle palette pixels.  ``period`` makes the pattern tile."""
    x0, y0, x1, y1 = box
    cw = 0
    if weights:
        total = sum(weights)
        cumulative = []
        acc = 0
        for w in weights:
            acc += w / total
            cumulative.append(acc)
    for y in range(max(0, y0), min(img.height, y1)):
        for x in range(max(0, x0), min(img.width, x1)):
            hx_, hy_ = (x % period, y % period) if period else (x, y)
            if only_opaque and img.getpixel((x, y))[3] == 0:
                continue
            if rand01(hx_, hy_, seed) < density:
                if weights:
                    r = rand01(hx_, hy_, seed + 991)
                    idx = next((i for i, c in enumerate(cumulative) if r <= c), len(colors) - 1)
                else:
                    idx = int(rand01(hx_, hy_, seed + 991) * len(colors)) % len(colors)
                img.putpixel((x, y), colors[idx])


def dither(img, box, color, phase=0, only_opaque=True):
    """Checker dither of ``color`` inside box (1px on / 1px off)."""
    x0, y0, x1, y1 = box
    for y in range(max(0, y0), min(img.height, y1)):
        for x in range(max(0, x0), min(img.width, x1)):
            if (x + y + phase) & 1:
                continue
            if only_opaque and img.getpixel((x, y))[3] == 0:
                continue
            img.putpixel((x, y), color)


def flat(img, color, box=None):
    if box is None:
        rect(img, 0, 0, img.width - 1, img.height - 1, color)
    else:
        rect(img, box[0], box[1], box[2], box[3], color)


def stitch_h(img, x0, x1, y, color, hi=None, dash=2, gap=2, phase=0):
    for x in range(x0, x1 + 1):
        if (x + phase) % (dash + gap) < dash:
            img.putpixel((x, y), color)
            if hi is not None and (x + phase) % (dash + gap) == 0:
                img.putpixel((x, y), hi)


def stitch_v(img, x, y0, y1, color, hi=None, dash=2, gap=2, phase=0):
    for y in range(y0, y1 + 1):
        if (y + phase) % (dash + gap) < dash:
            img.putpixel((x, y), color)
            if hi is not None and (y + phase) % (dash + gap) == 0:
                img.putpixel((x, y), hi)


def scaled(img: Image.Image, k: int) -> Image.Image:
    return img.resize((img.width * k, img.height * k), Image.NEAREST)


def crop_trim(img: Image.Image) -> Image.Image:
    bbox = img.getbbox()
    return img.crop(bbox) if bbox else img


def with_alpha(img: Image.Image, alpha: int) -> Image.Image:
    """Multiplies the alpha channel (used for the faded disabled state)."""
    out = img.copy()
    a = out.getchannel("A").point(lambda v: int(v * alpha / 255))
    out.putalpha(a)
    return out


def stamp(dst, src, x, y, alpha_composite=False):
    if alpha_composite:
        dst.alpha_composite(src, (x, y))
    else:
        dst.paste(src, (x, y))


def stamp_ascii(img, rows, legend, ox=0, oy=0, scale=1, flipx=False, flipy=False):
    rows = list(rows)
    if flipy:
        rows = rows[::-1]
    for yy, row in enumerate(rows):
        if flipx:
            row = row[::-1]
        for xx, ch in enumerate(row):
            if ch in ". ":
                continue
            col = legend.get(ch)
            if col is None:
                continue
            if scale == 1:
                put(img, ox + xx, oy + yy, col)
            else:
                rect(img, ox + xx * scale, oy + yy * scale,
                     ox + xx * scale + scale - 1, oy + yy * scale + scale - 1, col)


# ---------------------------------------------------------------------------
# Pixel text (ark-pixel 12px, thresholded -> no anti-aliasing)
# ---------------------------------------------------------------------------

_FONT_CACHE: dict[tuple[str, int], ImageFont.FreeTypeFont] = {}


def font(size: int = 12, which: str = "zh"):
    path = FONT_LATIN if which == "latin" else FONT_ZH
    key = (str(path), size)
    if key not in _FONT_CACHE:
        _FONT_CACHE[key] = ImageFont.truetype(str(path), size)
    return _FONT_CACHE[key]


def text_mask(text: str, size: int = 12, which: str = "zh", scale: int = 1, char_spacing: int = 0) -> Image.Image:
    """Renders text to a thresholded L mask cropped to its ink bounding box."""
    f = font(size, which)
    pad = 3
    if char_spacing:
        widths = [int(round(f.getlength(ch))) for ch in text]
        width = sum(widths) + char_spacing * max(0, len(text) - 1)
    else:
        widths = None
        width = int(math.ceil(f.getlength(text)))
    m = Image.new("L", (width + pad * 2, size * 2 + pad * 2), 0)
    d = ImageDraw.Draw(m)
    try:
        d.fontmode = "1"
    except Exception:
        pass
    if widths is not None:
        x = pad
        for ch, w in zip(text, widths):
            d.text((x, pad), ch, font=f, fill=255)
            x += w + char_spacing
    else:
        d.text((pad, pad), text, font=f, fill=255)
    m = m.point(lambda v: 255 if v > 127 else 0)
    bbox = m.getbbox()
    if bbox:
        m = m.crop(bbox)
    if scale > 1:
        m = m.resize((m.width * scale, m.height * scale), Image.NEAREST)
    return m


def text_layer(text: str, color=SNOW, size: int = 12, which: str = "zh", scale: int = 1,
               char_spacing: int = 0) -> Image.Image:
    m = text_mask(text, size=size, which=which, scale=scale, char_spacing=char_spacing)
    layer = solid(m.size, color)
    layer.putalpha(m)
    return layer


def draw_text(img, text, x, y, color=SNOW, size=12, which="zh", scale=1, char_spacing=0,
              shadow=None, outline_color=None):
    """Stamps text with its ink-box top-left at (x, y). Returns (width, height)."""
    layer = text_layer(text, color, size, which, scale, char_spacing)
    if shadow is not None:
        sh = text_layer(text, shadow, size, which, scale, char_spacing)
        img.alpha_composite(sh, (x + max(1, scale), y + max(1, scale)))
    if outline_color is not None:
        m = text_mask(text, size, which, scale, char_spacing)
        m2 = dilate(m, diag=True)
        ol = solid(m2.size, outline_color)
        ol.putalpha(m2)
        # offset to keep the ink box aligned
        img.alpha_composite(ol, (x - max(1, scale), y - max(1, scale)))
        img.alpha_composite(ol, (x - max(1, scale), y + max(1, scale)))
        img.alpha_composite(ol, (x + max(1, scale), y - max(1, scale)))
        img.alpha_composite(ol, (x + max(1, scale), y + max(1, scale)))
    img.alpha_composite(layer, (x, y))
    return layer.size


def text_size(text, size=12, which="zh", scale=1, char_spacing=0):
    m = text_mask(text, size=size, which=which, scale=scale, char_spacing=char_spacing)
    return m.size


# ---------------------------------------------------------------------------
# Small shared ornamental vocabulary
# ---------------------------------------------------------------------------


def rivet(img, x, y, light=FIRE, mid=AMBER, hi=AMBER_HI, dark=AMBER_DK, ring=STEEL_DEEP):
    """3x3 amber rivet centred at (x,y) with a 1px dark seat (plus-shaped, 5x5 footprint)."""
    for dx, dy in [(-2, 0), (2, 0), (0, -2), (0, 2), (-2, -1), (-2, 1), (2, -1), (2, 1),
                   (-1, -2), (1, -2), (-1, 2), (1, 2)]:
        put(img, x + dx, y + dy, ring)
    for dx, dy, col in [(-1, -1, hi), (0, -1, hi), (1, -1, mid),
                        (-1, 0, hi), (0, 0, light), (1, 0, mid),
                        (-1, 1, mid), (0, 1, mid), (1, 1, dark)]:
        put(img, x + dx, y + dy, col)
    # round the seat corners (transparent or underlying colour is lost, keep dark ring corners)
    return img


def rivet_steel(img, x, y):
    rect(img, x - 2, y - 2, x + 2, y + 2, STEEL_DEEP)
    for dx, dy, col in [(-1, -1, STEEL_HI), (0, -1, STEEL3), (1, -1, STEEL3),
                        (-1, 0, STEEL3), (0, 0, STEEL_HI), (1, 0, STEEL2),
                        (-1, 1, STEEL3), (0, 1, STEEL2), (1, 1, STEEL0)]:
        put(img, x + dx, y + dy, col)
    return img


def scratch(img, x0, y0, dx, dy, length, colors, step=1):
    """Short diagonal scuff made of 1px highlight segments with gaps."""
    if isinstance(colors, tuple) and colors and isinstance(colors[0], int):
        colors = [colors]
    for i in range(length):
        if i % 3 == 2:
            continue
        x = x0 + dx * i
        y = y0 + dy * i
        if 0 <= x < img.width and 0 <= y < img.height:
            img.putpixel((x, y), colors[i % len(colors)])
    return img


# ---------------------------------------------------------------------------
# Manifest + saving
# ---------------------------------------------------------------------------

MANIFEST: dict = {
    "kit": "Grayport Wanderer's Ledger — Iso UI Kit (灰港流浪手记)",
    "version": "1.0.0",
    "generatedBy": "Tools/ArtGen/IsoUi/build_all.py",
    "logicalCanvas": {"width": 960, "height": 540},
    "palette": CORE_PALETTE,
    "borderOrder": ["left", "bottom", "right", "top"],
    "assets": [],
}


def register(key, filename, kind, category, size, border=None, notes="", **extra):
    path = filename
    entry = {
        "key": key,
        "path": path,
        "category": category,
        "type": kind,
        "width": size[0],
        "height": size[1],
        "dimensions": {"width": size[0], "height": size[1]},
    }
    if border is not None:
        entry["nineSlice"] = True
        entry["border"] = list(border)
        entry["borderOrder"] = ["left", "bottom", "right", "top"]
    else:
        entry["nineSlice"] = False
        entry["border"] = None
    entry["notes"] = notes
    entry.update(extra)
    MANIFEST["assets"].append(entry)
    return entry


def save(img: Image.Image, filename: str) -> Path:
    UI_DIR.mkdir(parents=True, exist_ok=True)
    assert img.mode == "RGBA", f"{filename} must be RGBA, got {img.mode}"
    path = UI_DIR / filename
    img.save(path, "PNG", optimize=True)
    return path


def hexstr(color):
    return "#{:02x}{:02x}{:02x}".format(color[0], color[1], color[2])
