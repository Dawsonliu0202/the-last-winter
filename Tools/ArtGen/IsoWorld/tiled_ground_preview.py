#!/usr/bin/env python3
"""Tiling QA preview for the revised ground tiles (playtest fix).

Renders 3x3 tile patches on the isometric lattice at 3x zoom into
Tools/ArtGen/IsoWorld/tiled_ground_preview.png so the ground can be judged
the way it is actually laid down in-game (repetition, seams, noise).
Run:  python Tools/ArtGen/IsoWorld/tiled_ground_preview.py
"""

from __future__ import annotations

import sys
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

from tiles import TILE_FUNCS  # noqa: E402
from pixelkit import Canvas, draw_text, text_width  # noqa: E402

NAMES = ["tile_snow_a", "tile_snow_b", "tile_snow_c", "tile_snow_dirt",
         "tile_road_a", "tile_road_b", "tile_road_c", "tile_sidewalk_a", "tile_sidewalk_b",
         "tile_under_a", "tile_under_b"]


def label_img(text, color=(255, 187, 92)):
    w = text_width(text, 2) + 4
    c = Canvas(w, 14)
    draw_text(c, 2, 2, text, color + (255,), scale=2)
    return c.img


def main():
    imgs = {n: TILE_FUNCS[n]().img for n in NAMES}
    scale = 3
    nx = ny = 3

    def tiled(fn, bg=(16, 22, 29)):
        W = (nx + ny) * 32 + 64
        H = (nx + ny) * 16 + 32
        base = Image.new("RGB", (W, H), bg)
        for s in range(nx + ny - 1):
            for i in range(nx):
                j = s - i
                if j < 0 or j >= ny:
                    continue
                x = (i - j) * 32 + ny * 32
                y = (i + j) * 16
                t = fn(i, j)
                base.paste(imgs[t], (x, y), imgs[t])
        return base.resize((W * scale, H * scale), Image.NEAREST)

    panels = [
        ("snow field (a/b/c mix)", lambda i, j: ["tile_snow_a", "tile_snow_b", "tile_snow_c", "tile_snow_b"][(i * 2 + j * 3) % 4], (16, 22, 29)),
        ("snow + boot trail (snow_b)", lambda i, j: ["tile_snow_b", "tile_snow_a", "tile_snow_b", "tile_snow_c"][(i * 2 + j) % 4], (16, 22, 29)),
        ("road mix (a/b/c)", lambda i, j: ["tile_road_a", "tile_road_b", "tile_road_a", "tile_road_c", "tile_road_a", "tile_road_b"][(i * 2 + j * 3) % 6], (16, 22, 29)),
        ("road worst case (all tile_road_a)", lambda i, j: "tile_road_a", (16, 22, 29)),
        ("sidewalk mix (a/b)", lambda i, j: ["tile_sidewalk_a", "tile_sidewalk_b"][(i + j) % 2], (16, 22, 29)),
        ("snow_dirt path + snow mix", lambda i, j: ["tile_snow_dirt", "tile_snow_b", "tile_snow_dirt", "tile_snow_a"][(i * 2 + j) % 4], (16, 22, 29)),
        ("snow field on snow background", lambda i, j: ["tile_snow_a", "tile_snow_b", "tile_snow_c", "tile_snow_b"][(i * 2 + j * 3) % 4], (174, 187, 198)),
        ("road mix on snow background", lambda i, j: ["tile_road_a", "tile_road_b", "tile_road_a", "tile_road_c", "tile_road_a", "tile_road_b"][(i * 2 + j * 3) % 6], (174, 187, 198)),
    ]
    cell_w = (nx + ny) * 32 * scale + 64 * scale + 16
    cell_h = (nx + ny) * 16 * scale + 32 * scale + 16 + 26
    cols = 2
    rows = (len(panels) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * cell_w, rows * cell_h), (10, 13, 17))
    d = ImageDraw.Draw(sheet)
    for k, (title, fn, bg) in enumerate(panels):
        x = (k % cols) * cell_w
        y = (k // cols) * cell_h
        lab = label_img(title)
        sheet.paste(lab, (x + 8, y + 4), lab)
        p = tiled(fn, bg)
        sheet.paste(p, (x + 8, y + 24))
    out = HERE / "tiled_ground_preview.png"
    sheet.save(out, "PNG")
    print(f"wrote {out.name} ({sheet.width}x{sheet.height})")


if __name__ == "__main__":
    main()
