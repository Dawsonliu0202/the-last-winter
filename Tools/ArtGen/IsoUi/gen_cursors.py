#!/usr/bin/env python3
"""gen_cursors.py — 16x16 mouse cursors (arrow + pointing hand), hotspot top-left (0,0)."""

from __future__ import annotations

from PIL import Image

from pixel_kit import (
    AMBER, AMBER_HI, FIRE, GLASS_HI, INK0, PAPER0, PAPER1, SNOW, STEEL2, STEEL3, STEEL_HI, canvas, outline,
    poly, put, rect, register, vline, hline,
)

T = (0, 0, 0, 0)


def _shade_cursor(img, w, h):
    """Bottom / right rim shading on the light fill (pixels that are still plain SNOW)."""
    for y in range(h):
        for x in range(w):
            if img.getpixel((x, y)) == SNOW:
                right = x + 1 >= w or img.getpixel((x + 1, y)) == T
                down = y + 1 >= h or img.getpixel((x, y + 1)) == T
                if right and down:
                    img.putpixel((x, y), STEEL3)
                elif right:
                    img.putpixel((x, y), PAPER0)
                elif down:
                    img.putpixel((x, y), PAPER1)


def cursor_arrow():
    img = canvas(16, 16)
    # pointer body: tall right triangle, tip at (1,1) so the full 1px ink outline fits inside 16x16
    poly(img, [(1, 1), (11, 11), (1, 11)], SNOW)
    rect(img, 5, 11, 8, 14, SNOW)
    # lit left edge and the tip
    for y in range(2, 11):
        put(img, 1, y, GLASS_HI if y < 6 else SNOW)
    put(img, 2, 1, GLASS_HI)
    put(img, 1, 1, GLASS_HI)
    put(img, 2, 2, GLASS_HI)
    put(img, 1, 2, GLASS_HI)
    # snow/steel shading on the lower-right rim
    _shade_cursor(img, 16, 16)
    # a couple of warm pixels keep it in the kit's palette
    put(img, 6, 13, PAPER1)
    put(img, 7, 14, STEEL3)
    # chipped nick on the diagonal
    put(img, 7, 6, PAPER1)
    put(img, 8, 7, PAPER0)
    outline(img, INK0)
    return img


def cursor_hand():
    art = canvas(16, 16)
    img = art
    # three raised fingers (index tallest), palm and thumb
    rect(img, 5, 1, 6, 10, SNOW)
    rect(img, 8, 2, 9, 11, SNOW)
    rect(img, 11, 4, 12, 11, SNOW)
    # palm
    rect(img, 4, 7, 13, 13, SNOW)
    for p in [(4, 7), (13, 7), (4, 13), (13, 13)]:
        put(img, p[0], p[1], T)
    # thumb sticking out to the left
    rect(img, 1, 8, 4, 11, SNOW)
    for p in [(1, 8), (1, 11), (2, 12)]:
        put(img, p[0], p[1], T)
    put(img, 1, 9, SNOW)
    put(img, 1, 10, SNOW)
    # finger tips (lit) and knuckle seams
    for p in [(5, 1), (6, 1), (8, 2), (9, 2), (11, 4), (12, 4), (2, 9), (3, 8)]:
        put(img, p[0], p[1], GLASS_HI)
    for p in [(5, 1), (8, 2), (11, 4)]:
        put(img, p[0], p[1], GLASS_HI)
    # seams between fingers
    vline(img, 7, 3, 8, PAPER1)
    vline(img, 10, 5, 8, PAPER1)
    hline(img, 5, 12, 7, PAPER1)
    put(img, 5, 7, PAPER0)
    put(img, 8, 8, PAPER0)
    put(img, 11, 8, PAPER0)
    # palm crease
    hline(img, 6, 11, 10, PAPER0)
    put(img, 7, 11, PAPER1)
    put(img, 8, 11, PAPER1)
    # shading rim
    _shade_cursor(img, 16, 16)
    # underside shadow of the thumb
    hline(img, 2, 3, 11, PAPER1)
    # tiny amber wrist thread (kit accent)
    put(img, 13, 12, AMBER)
    put(img, 13, 11, AMBER_HI)
    put(img, 12, 14, FIRE)
    # shift the whole art 1px right/down so the 1px ink outline fits inside the 16x16 cursor
    img = canvas(16, 16)
    img.alpha_composite(art, (1, 1))
    outline(img, INK0)
    return img


def build() -> dict[str, Image.Image]:
    assets = {}
    arrow = cursor_arrow()
    hand = cursor_hand()
    assets["cursor_arrow"] = arrow
    assets["cursor_hand"] = hand
    register("cursor_arrow", "cursor_arrow.png", "cursor", "cursor", arrow.size,
             notes="16x16 pointer cursor, transparent background, 1px INK0 outline. Hotspot: top-left (0,0) per "
                   "spec; the visible tip pixel is at (1,1), so (1,1) is the precise alternative. "
                   "Import as Cursor (Cursor Mode Force Software).", hotspot=[0, 0], hotspotNote="top-left")
    register("cursor_hand", "cursor_hand.png", "cursor", "cursor", hand.size,
             notes="16x16 pointing-hand cursor, transparent background, 1px INK0 outline. Hotspot: top-left (0,0); "
                   "the fingertip pixel is at (6,2) if a precise hotspot is preferred. Import as Cursor (Force Software).",
             hotspot=[0, 0], hotspotNote="top-left")
    return assets


if __name__ == "__main__":
    build()
    print("gen_cursors: use build_all.py")
