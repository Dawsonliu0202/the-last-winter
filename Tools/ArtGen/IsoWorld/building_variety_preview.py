#!/usr/bin/env python3
"""QA sheet for the building-variety batch (signs, rooftop kit, facades, roof tiles).

Writes Tools/ArtGen/IsoWorld/building_variety_preview.png:
  - the five Chinese signs at 3x on a snow background,
  - two roof patches (tile_roof_rust / tile_roof_tar) with roof props placed on them,
  - the three new facades and the rooftop/storefront props on snow.
Run:  python Tools/ArtGen/IsoWorld/building_variety_preview.py
"""

from __future__ import annotations

import sys
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

from tiles import TILE_FUNCS  # noqa: E402
from walls import WALL_FUNCS  # noqa: E402
from propkit import PROP_FUNCS  # noqa: E402
from pixelkit import Canvas, draw_text, text_width  # noqa: E402

import props_c  # noqa: E402,F401
import signs  # noqa: E402,F401

SNOW = (174, 187, 198)
DARK = (16, 22, 29)
BG = (10, 13, 17)
AMBER = (255, 187, 92)

SIGNS = ["sign_pharmacy", "sign_bakery", "sign_repair", "sign_residential", "sign_bus"]
ROOF_PROPS = ["prop_roof_vent", "prop_roof_chimney", "prop_roof_ac", "prop_roof_watertank",
              "prop_skylight", "prop_awning_green"]
FACADES = ["wall_plaster_a", "wall_plaster_b", "wall_brick_c"]


def label(text, color=AMBER):
    w = text_width(text, 2) + 4
    c = Canvas(w, 14)
    draw_text(c, 2, 2, text, color + (255,), scale=2)
    return c.img


def roof_patch(tile_name, placements, nx=4, ny=4, scale=2, bg=SNOW):
    """Tile patch with props anchored at the south tip of tile (i, j)."""
    tiles = TILE_FUNCS[tile_name]().img
    imgs = {n: PROP_FUNCS[n]().img for n in {p[0] for p in placements}}
    W = (nx + ny) * 32 + 64
    H = (nx + ny) * 16 + 32
    base = Image.new("RGB", (W, H), bg)
    for s in range(nx + ny - 1):
        for i in range(nx):
            j = s - i
            if 0 <= j < ny:
                base.paste(tiles, ((i - j) * 32 + ny * 32, (i + j) * 16), tiles)
    # props in painter order by ground y
    for name, i, j, dx, dy in sorted(placements, key=lambda p: (p[2] + p[3], p[2])):
        img = imgs[name]
        gx = (i - j) * 32 + ny * 32 + 32 + dx
        gy = (i + j) * 16 + 32 + dy
        base.paste(img, (gx - img.width // 2, gy - (img.height - 1)), img)
    return base.resize((W * scale, H * scale), Image.NEAREST)


def main():
    MW = 1580
    pad = 10
    # --- section A: signs (3x) ---
    sc = 3
    sign_imgs = [PROP_FUNCS[n]().img.resize((300, 180), Image.NEAREST) for n in SIGNS]
    rowA_h = 180 + 8
    rowA_w = sum(im.width + 8 for im in sign_imgs) + 8
    rowA = Image.new("RGB", (MW, 2 * rowA_h + 8), BG)
    for k, im in enumerate(sign_imgs):
        x = 8 + k * 308
        for r, bg in enumerate((DARK, SNOW)):
            panel = Image.new("RGB", (300, 180), bg)
            panel.paste(im, (0, 0), im)
            rowA.paste(panel, (x, 8 + r * (rowA_h)))
    # --- section B: roof patches (2x) ---
    rust_patch = roof_patch("tile_roof_rust", [
        ("prop_roof_chimney", 2, 2, 0, 0),
        ("prop_roof_vent", 0, 1, 0, 0),
        ("prop_roof_ac", 3, 1, 0, 0),
    ], scale=2, bg=SNOW)
    tar_patch = roof_patch("tile_roof_tar", [
        ("prop_roof_watertank", 2, 2, 0, 0),
        ("prop_skylight", 1, 2, 0, 0),
        ("prop_roof_vent", 3, 1, 0, 0),
    ], scale=2, bg=SNOW)
    rowB_h = max(rust_patch.height, tar_patch.height) + 8
    rowB = Image.new("RGB", (MW, rowB_h + 26), BG)
    d = ImageDraw.Draw(rowB)
    lab = label("ROOF KIT ON tile_roof_rust (2x)")
    rowB.paste(lab, (8, 4), lab)
    lab = label("ROOF KIT ON tile_roof_tar (2x)")
    rowB.paste(lab, (rust_patch.width + 16, 4), lab)
    rowB.paste(rust_patch, (8, 26))
    rowB.paste(tar_patch, (rust_patch.width + 16, 26))
    # --- section C: facades (2x) + roof/storefront props (2x) ---
    fac_imgs = [WALL_FUNCS[n]().img.resize((128, 208), Image.NEAREST) for n in FACADES]
    prop_imgs = [PROP_FUNCS[n]().img.resize((PROP_FUNCS[n]().img.width * 2, PROP_FUNCS[n]().img.height * 2), Image.NEAREST) for n in ROOF_PROPS]
    # pack props into rows of 1400 px
    rows, cur, curw = [], [], 0
    for im in prop_imgs:
        if cur and curw + im.width + 12 > 1400:
            rows.append(cur)
            cur, curw = [], 0
        cur.append(im)
        curw += im.width + 12
    if cur:
        rows.append(cur)
    rowC_h = 208 + 24
    for r in rows:
        rowC_h += max(im.height for im in r) + 24
    rowC = Image.new("RGB", (MW, rowC_h + 10), BG)
    d = ImageDraw.Draw(rowC)
    lab = label("FACADES 64x104 (2x): wall_plaster_a / wall_plaster_b / wall_brick_c")
    rowC.paste(lab, (8, 4), lab)
    for k, im in enumerate(fac_imgs):
        panel = Image.new("RGB", (128, 208), SNOW)
        panel.paste(im, (0, 0), im)
        rowC.paste(panel, (8 + k * 136, 24))
    y = 24 + 208 + 10
    lab = label("ROOFTOP / STOREFRONT PROPS (2x)")
    rowC.paste(lab, (8, y), lab)
    y += 24
    for r in rows:
        x = 8
        rh = max(im.height for im in r)
        for im in r:
            panel = Image.new("RGB", (im.width, rh), SNOW)
            panel.paste(im, (0, rh - im.height), im)
            rowC.paste(panel, (x, y))
            x += im.width + 12
        y += rh + 24

    H = rowA.height + rowB.height + rowC.height + 16
    sheet = Image.new("RGB", (MW, H), BG)
    y = 0
    sheet.paste(rowA, (0, y)); y += rowA.height
    sheet.paste(rowB, (0, y)); y += rowB.height
    sheet.paste(rowC, (0, y))
    out = HERE / "building_variety_preview.png"
    sheet.save(out, "PNG")
    print(f"wrote {out.name} ({sheet.width}x{sheet.height})")


if __name__ == "__main__":
    main()
