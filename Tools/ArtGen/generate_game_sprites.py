#!/usr/bin/env python3
"""Generates full-game detailed pixel sprites, animation frames, urban textures, FX particles, and 58+ UI/Item icons."""

from __future__ import annotations

import hashlib
import json
import math
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SPRITES_DIR = ROOT / "Assets" / "_Project" / "Art" / "Sprites"
TEXTURES_DIR = ROOT / "Assets" / "_Project" / "Art" / "Textures"
ICONS_DIR = ROOT / "Assets" / "Resources" / "Icons"
CONFIG_ITEMS = ROOT / "ConfigSource" / "items.json"

TRANSPARENT = (0, 0, 0, 0)


def hex_rgba(h: str, a: int = 255) -> tuple[int, int, int, int]:
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


OUTLINE = hex_rgba("#12161c")
COAT_DARK = hex_rgba("#2f3929")
COAT_MID = hex_rgba("#44513b")
COAT_LIGHT = hex_rgba("#5b6b50")
COAT_PATCH = hex_rgba("#6d6451")
BOOT = hex_rgba("#1c2026")
BOOT_SOLE = hex_rgba("#0e1014")
PANTS = hex_rgba("#262d36")
SKIN = hex_rgba("#9c786c")
SCAR = hex_rgba("#6e3838")
AXE_RED = hex_rgba("#a32e26")
AXE_RED_HI = hex_rgba("#cf493e")
AXE_STEEL = hex_rgba("#b8c4d1")
AXE_WOOD = hex_rgba("#5c3f2e")
AXE_TAPE = hex_rgba("#1b1f24")
PACK_DARK = hex_rgba("#293027")
PACK_MID = hex_rgba("#3c4636")
PACK_STRAP = hex_rgba("#635949")
MASK_WHITE = hex_rgba("#dce2ea")
MASK_SHADE = hex_rgba("#8e99a8")
MASK_NOSE = hex_rgba("#b83333")

RUST_DARK = hex_rgba("#42231b")
RUST_MID = hex_rgba("#6e3a2b")
RUST_LIGHT = hex_rgba("#8f4f3c")
STEEL_DARK = hex_rgba("#2b333d")
STEEL_MID = hex_rgba("#515e6e")
STEEL_LIGHT = hex_rgba("#8b99ab")
WOOD_DARK = hex_rgba("#38261a")
WOOD_MID = hex_rgba("#593f2c")
WOOD_LIGHT = hex_rgba("#7a5a41")
FROST = hex_rgba("#c7d5e0")
SNOW_SHADOW = hex_rgba("#8ea1b5")
FIRE_RED = hex_rgba("#d9471a")
FIRE_ORG = hex_rgba("#ff8c1a")
FIRE_YEL = hex_rgba("#ffe478")
NEON_AMBER = hex_rgba("#ffb347")
NEON_CYAN = hex_rgba("#58b9d6")
NEON_GREEN = hex_rgba("#4ac77d")


def new_canvas(w: int, h: int) -> Image.Image:
    return Image.new("RGBA", (w, h), TRANSPARENT)


def fill_rect(img: Image.Image, x0: int, y0: int, x1: int, y1: int, color: tuple[int, int, int, int]) -> None:
    px = img.load()
    w, h = img.size
    for y in range(max(0, y0), min(h, y1 + 1)):
        for x in range(max(0, x0), min(w, x1 + 1)):
            px[x, y] = color


def set_px(img: Image.Image, x: int, y: int, color: tuple[int, int, int, int]) -> None:
    w, h = img.size
    if 0 <= x < w and 0 <= y < h:
        img.load()[x, y] = color


def draw_circle(img: Image.Image, cx: int, cy: int, r: int, color: tuple[int, int, int, int]) -> None:
    px = img.load()
    w, h = img.size
    for y in range(max(0, cy - r), min(h, cy + r + 1)):
        for x in range(max(0, cx - r), min(w, cx + r + 1)):
            if (x - cx) ** 2 + (y - cy) ** 2 <= r * r:
                px[x, y] = color


def load_base(name: str) -> Image.Image:
    return Image.open(SPRITES_DIR / name).convert("RGBA")


# ---- Protagonist animation frames & poses ----

def make_protagonist_unmasked() -> Image.Image:
    img = load_base("spr_protagonist_front.png")
    fill_rect(img, 26, 7, 37, 15, SKIN)
    fill_rect(img, 26, 12, 37, 15, hex_rgba("#7a5c52"))  # stubble
    fill_rect(img, 28, 9, 29, 10, OUTLINE)
    fill_rect(img, 34, 9, 35, 10, OUTLINE)
    set_px(img, 27, 11, SCAR)
    set_px(img, 28, 12, SCAR)
    set_px(img, 29, 13, SCAR)
    fill_rect(img, 29, 14, 34, 14, OUTLINE)
    return img


def make_walk_frame(base_name: str, step: int) -> Image.Image:
    # Shift upper body 1px down/up and alternate boot heights for readable walk cycle
    src = load_base(base_name)
    out = new_canvas(64, 64)
    bob = -1 if step == 1 else 0
    # Copy upper body (y=0..48)
    out.paste(src.crop((0, 0, 64, 48)), (0, max(0, bob)))
    # Draw alternating stride legs (y=48..63)
    if "side" in base_name:
        if step == 1:
            fill_rect(out, 24, 48, 30, 58, PANTS)
            fill_rect(out, 23, 57, 31, 63, BOOT)
            fill_rect(out, 33, 47, 39, 55, PANTS)
            fill_rect(out, 33, 54, 41, 60, BOOT)
        else:
            fill_rect(out, 25, 47, 31, 55, PANTS)
            fill_rect(out, 24, 54, 32, 60, BOOT)
            fill_rect(out, 33, 48, 39, 58, PANTS)
            fill_rect(out, 32, 57, 41, 63, BOOT)
    else:
        if step == 1:
            fill_rect(out, 23, 48, 29, 55, PANTS)
            fill_rect(out, 22, 54, 29, 60, BOOT)
            fill_rect(out, 34, 48, 40, 58, PANTS)
            fill_rect(out, 34, 58, 41, 63, BOOT)
        else:
            fill_rect(out, 23, 48, 29, 58, PANTS)
            fill_rect(out, 22, 58, 29, 63, BOOT)
            fill_rect(out, 34, 48, 40, 55, PANTS)
            fill_rect(out, 34, 54, 41, 60, BOOT)
    return out


def make_protagonist_chop() -> Image.Image:
    img = load_base("spr_protagonist_front.png")
    # Clear old vertical axe on right and draw raised/diagonal swinging fire axe
    fill_rect(img, 42, 13, 51, 51, TRANSPARENT)
    fill_rect(img, 41, 13, 43, 19, TRANSPARENT)
    # Extended arm & swinging diagonal axe
    fill_rect(img, 42, 23, 46, 27, COAT_MID)
    fill_rect(img, 45, 25, 48, 28, SKIN)
    for i in range(24):
        ax = 46 + int(i * 0.65)
        ay = 26 - int(i * 0.7)
        if 0 <= ax < 63 and 0 <= ay < 63:
            fill_rect(img, ax, ay, ax + 1, ay + 1, AXE_WOOD)
    fill_rect(img, 54, 6, 61, 13, OUTLINE)
    fill_rect(img, 55, 7, 60, 12, AXE_RED)
    fill_rect(img, 59, 6, 62, 13, AXE_STEEL)
    return img


def make_protagonist_crouch() -> Image.Image:
    src = load_base("spr_protagonist_front.png")
    out = new_canvas(64, 64)
    # Lower torso + mask by 14px into kneeling ex-zookeeper posture
    out.paste(src.crop((0, 0, 64, 46)), (0, 12))
    fill_rect(out, 21, 56, 31, 63, PANTS)
    fill_rect(out, 33, 56, 42, 63, BOOT)
    fill_rect(out, 21, 61, 31, 63, BOOT_SOLE)
    return out


def make_protagonist_sit() -> Image.Image:
    # Begging posture: seated on cardboard mat with hunched shoulders
    src = load_base("spr_protagonist_front.png")
    out = new_canvas(64, 64)
    fill_rect(out, 14, 57, 49, 63, hex_rgba("#6b553f"))
    fill_rect(out, 15, 58, 48, 60, hex_rgba("#8a7054"))
    out.paste(src.crop((0, 0, 64, 44)), (0, 15))
    fill_rect(out, 22, 54, 41, 61, PANTS)
    fill_rect(out, 20, 58, 27, 63, BOOT)
    fill_rect(out, 36, 58, 43, 63, BOOT)
    return out


def make_barrel_stove_alt() -> Image.Image:
    img = load_base("spr_barrel_stove.png")
    fill_rect(img, 14, 29, 21, 37, FIRE_ORG)
    fill_rect(img, 15, 31, 20, 36, FIRE_YEL)
    fill_rect(img, 12, 4, 14, 6, FIRE_ORG)
    fill_rect(img, 20, 3, 22, 5, FIRE_YEL)
    return img


# ---- Detailed NPCs ----

def make_humanoid_npc(j_dark, j_mid, j_light, hat, scarf, accessory: str = "") -> Image.Image:
    img = new_canvas(64, 64)
    fill_rect(img, 28, 10, 35, 19, OUTLINE)
    fill_rect(img, 29, 11, 34, 14, hat)
    fill_rect(img, 29, 15, 34, 19, SKIN)
    if accessory == "eyepatch":
        fill_rect(img, 29, 15, 31, 16, OUTLINE)
        set_px(img, 33, 16, OUTLINE)
        fill_rect(img, 34, 18, 38, 18, WOOD_LIGHT)
        set_px(img, 39, 17, FIRE_ORG)
    else:
        set_px(img, 30, 16, OUTLINE)
        set_px(img, 33, 16, OUTLINE)

    fill_rect(img, 27, 20, 36, 22, scarf)
    fill_rect(img, 23, 22, 40, 47, OUTLINE)
    fill_rect(img, 24, 22, 39, 46, j_mid)
    fill_rect(img, 25, 22, 38, 25, j_light)
    fill_rect(img, 24, 26, 26, 45, j_dark)
    fill_rect(img, 37, 26, 39, 45, j_dark)
    fill_rect(img, 31, 23, 32, 45, j_dark)

    if accessory == "bat":
        fill_rect(img, 40, 19, 43, 42, OUTLINE)
        fill_rect(img, 41, 20, 42, 41, WOOD_MID)
        fill_rect(img, 41, 20, 42, 25, STEEL_LIGHT)
    elif accessory == "flashlight":
        fill_rect(img, 21, 34, 23, 39, STEEL_DARK)
        set_px(img, 22, 40, NEON_AMBER)
        fill_rect(img, 28, 11, 35, 12, hex_rgba("#8a9bb0"))  # guard cap badge

    fill_rect(img, 26, 47, 30, 58, PANTS)
    fill_rect(img, 33, 47, 37, 58, PANTS)
    fill_rect(img, 26, 59, 30, 63, BOOT_SOLE)
    fill_rect(img, 33, 59, 37, 63, BOOT_SOLE)
    return img


def make_stray_dog(hostile: bool) -> Image.Image:
    img = new_canvas(36, 28)
    fur_dark = hex_rgba("#382b24") if not hostile else hex_rgba("#291c18")
    fur_mid = hex_rgba("#5c483b") if not hostile else hex_rgba("#4a322a")
    fur_hi = hex_rgba("#826957")
    eye = FIRE_RED if hostile else hex_rgba("#d4a44a")
    fill_rect(img, 8, 12, 24, 20, OUTLINE)
    fill_rect(img, 9, 13, 23, 19, fur_mid)
    fill_rect(img, 10, 13, 21, 15, fur_hi)
    if hostile:
        fill_rect(img, 4, 9, 8, 13, fur_dark)
    else:
        fill_rect(img, 5, 15, 8, 18, fur_dark)
    fill_rect(img, 22, 8, 31, 16, OUTLINE)
    fill_rect(img, 23, 9, 30, 15, fur_mid)
    fill_rect(img, 23, 6, 25, 9, fur_dark)
    fill_rect(img, 28, 12, 33, 15, fur_dark)
    set_px(img, 26, 11, eye)
    if hostile:
        set_px(img, 30, 15, FROST)
        set_px(img, 32, 15, FROST)
    for lx in (10, 14, 19, 22):
        fill_rect(img, lx, 20, lx + 2, 27, fur_dark)
    return img


# ---- Urban & Ruin Props / Architectural Textures ----

def make_road_asphalt_marked() -> Image.Image:
    img = new_canvas(64, 64)
    px = img.load()
    base = [hex_rgba("#1b2028"), hex_rgba("#202630"), hex_rgba("#181d24"), hex_rgba("#252c37")]
    stripe = hex_rgba("#9aa3ab")
    for y in range(64):
        for x in range(64):
            h = (x * 73856093 ^ y * 19349663) & 0xFF
            c = base[h % len(base)]
            # Center dashed road lane marker
            if 30 <= x <= 33 and (y % 32) < 18:
                c = stripe
            px[x, y] = c
    return img


def make_crosswalk_texture() -> Image.Image:
    img = make_road_asphalt_marked()
    for y in range(8, 56, 14):
        fill_rect(img, 4, y, 59, y + 7, hex_rgba("#aeb8c2"))
    return img


def make_sidewalk_tiles() -> Image.Image:
    img = new_canvas(64, 64)
    px = img.load()
    c1, c2, seam = hex_rgba("#3b434d"), hex_rgba("#444d59"), hex_rgba("#252a30")
    for y in range(64):
        for x in range(64):
            if x % 16 == 0 or y % 16 == 0:
                px[x, y] = seam
            else:
                h = ((x // 16) * 31 + (y // 16) * 17 + x * 7 + y * 13) & 0xFF
                px[x, y] = c1 if h % 3 != 0 else c2
    return img


def make_storefront_24h() -> Image.Image:
    img = new_canvas(64, 64)
    # Dark brick frame + glowing warm convenience store windows + 24H neon sign
    fill_rect(img, 0, 0, 63, 63, hex_rgba("#242a33"))
    fill_rect(img, 2, 4, 61, 14, hex_rgba("#19384d"))
    fill_rect(img, 4, 6, 59, 12, hex_rgba("#e88e33"))  # warm sign fascia
    fill_rect(img, 18, 7, 45, 11, hex_rgba("#fff0c4"))
    # Glowing interior windows
    fill_rect(img, 4, 18, 36, 48, hex_rgba("#f0c26e"))
    fill_rect(img, 6, 20, 34, 46, hex_rgba("#ffe7a8"))
    # Shelf silhouettes inside window
    fill_rect(img, 8, 28, 32, 30, hex_rgba("#a87b43"))
    fill_rect(img, 8, 37, 32, 39, hex_rgba("#a87b43"))
    # Glass doorway on right
    fill_rect(img, 40, 18, 58, 62, hex_rgba("#76a8bd"))
    fill_rect(img, 42, 20, 56, 60, hex_rgba("#a7d8eb"))
    fill_rect(img, 48, 18, 50, 62, STEEL_DARK)
    # Sidewalk base trim
    fill_rect(img, 0, 52, 39, 63, hex_rgba("#323942"))
    return img


def make_pharmacy_front() -> Image.Image:
    img = new_canvas(64, 64)
    fill_rect(img, 0, 0, 63, 63, hex_rgba("#29323a"))
    fill_rect(img, 4, 6, 59, 14, hex_rgba("#1e5442"))
    # Green medical cross lightbox
    fill_rect(img, 28, 7, 35, 13, NEON_GREEN)
    fill_rect(img, 30, 5, 33, 15, NEON_GREEN)
    fill_rect(img, 6, 20, 36, 48, hex_rgba("#8ac9b3"))
    fill_rect(img, 42, 20, 57, 62, hex_rgba("#4c7d6e"))
    return img


def make_overpass_concrete() -> Image.Image:
    img = new_canvas(64, 64)
    px = img.load()
    for y in range(64):
        for x in range(64):
            h = (x * 49999 + y * 99991) & 0xFF
            base = hex_rgba("#3c434d") if h < 150 else hex_rgba("#48505c")
            if y % 32 == 0:
                base = hex_rgba("#282d34")
            if y < 12 and (h % 4 != 0):
                base = hex_rgba("#2e333b")
            px[x, y] = base
    return img


def make_frozen_river() -> Image.Image:
    img = new_canvas(64, 64)
    px = img.load()
    for y in range(64):
        for x in range(64):
            h = (x * 131 + y * 257) & 0xFF
            px[x, y] = hex_rgba("#334a5e") if h < 140 else (hex_rgba("#496882") if h < 220 else hex_rgba("#6c8ca6"))
    return img


def make_mall_shelf_wall() -> Image.Image:
    img = new_canvas(64, 64)
    fill_rect(img, 0, 0, 63, 63, hex_rgba("#242930"))
    for y in (10, 26, 42):
        fill_rect(img, 2, y, 61, y + 3, STEEL_MID)
        for x in range(6, 58, 9):
            fill_rect(img, x, y - 6, x + 5, y - 1, hex_rgba("#6b4f3a"))
    return img


def make_streetlamp() -> Image.Image:
    img = new_canvas(32, 96)
    fill_rect(img, 14, 16, 17, 95, OUTLINE)
    fill_rect(img, 15, 17, 16, 94, STEEL_MID)
    fill_rect(img, 12, 82, 19, 95, STEEL_DARK)
    # Lamp arm + warm amber bulb housing
    fill_rect(img, 15, 12, 26, 15, STEEL_DARK)
    fill_rect(img, 21, 15, 28, 19, NEON_AMBER)
    fill_rect(img, 23, 16, 26, 18, FIRE_YEL)
    return img


def make_abandoned_car() -> Image.Image:
    img = new_canvas(64, 40)
    car_dark = hex_rgba("#262f3b")
    car_mid = hex_rgba("#3c4b5e")
    car_hi = hex_rgba("#526780")
    fill_rect(img, 4, 18, 59, 34, OUTLINE)
    fill_rect(img, 14, 8, 46, 19, OUTLINE)
    fill_rect(img, 5, 19, 58, 33, car_mid)
    fill_rect(img, 15, 9, 45, 19, car_hi)
    # Snow cap on roof & hood
    fill_rect(img, 15, 7, 45, 10, FROST)
    fill_rect(img, 6, 17, 15, 19, FROST)
    # Windows
    fill_rect(img, 18, 11, 28, 18, hex_rgba("#161b22"))
    fill_rect(img, 31, 11, 42, 18, hex_rgba("#161b22"))
    # Wheels
    draw_circle(img, 15, 34, 5, OUTLINE)
    draw_circle(img, 15, 34, 3, STEEL_LIGHT)
    draw_circle(img, 48, 34, 5, OUTLINE)
    draw_circle(img, 48, 34, 3, STEEL_LIGHT)
    return img


def make_dead_tree() -> Image.Image:
    img = new_canvas(64, 96)
    fill_rect(img, 29, 34, 34, 95, OUTLINE)
    fill_rect(img, 30, 35, 33, 94, WOOD_DARK)
    fill_rect(img, 31, 35, 32, 92, WOOD_MID)
    # Bare branches + snow tufts
    for i in range(18):
        set_px(img, 30 - i, 44 - i // 2, WOOD_DARK)
        set_px(img, 30 - i, 43 - i // 2, FROST)
        set_px(img, 33 + i, 38 - i // 2, WOOD_DARK)
        set_px(img, 33 + i, 37 - i // 2, FROST)
        set_px(img, 29 - i // 2, 28 - i, WOOD_DARK)
        set_px(img, 34 + i // 2, 24 - i, WOOD_DARK)
    return img


def make_bus_stop() -> Image.Image:
    img = new_canvas(40, 64)
    fill_rect(img, 18, 10, 21, 63, STEEL_DARK)
    fill_rect(img, 8, 8, 31, 26, OUTLINE)
    fill_rect(img, 9, 9, 30, 25, hex_rgba("#2b577a"))
    fill_rect(img, 11, 11, 28, 16, FROST)
    fill_rect(img, 11, 19, 28, 22, NEON_AMBER)
    return img


def make_subway_canopy() -> Image.Image:
    img = new_canvas(80, 64)
    fill_rect(img, 4, 8, 75, 22, OUTLINE)
    fill_rect(img, 5, 9, 74, 21, hex_rgba("#1e4361"))
    fill_rect(img, 12, 11, 67, 16, hex_rgba("#4fa3d1"))
    fill_rect(img, 8, 22, 12, 63, STEEL_DARK)
    fill_rect(img, 67, 22, 71, 63, STEEL_DARK)
    # Descending steps
    for s in range(5):
        fill_rect(img, 14 + s * 2, 38 + s * 5, 65 - s * 2, 42 + s * 5, hex_rgba("#2c343d"))
    return img


def make_chain_fence() -> Image.Image:
    img = new_canvas(64, 48)
    fill_rect(img, 2, 4, 5, 47, STEEL_DARK)
    fill_rect(img, 58, 4, 61, 47, STEEL_DARK)
    fill_rect(img, 2, 6, 61, 8, STEEL_MID)
    for x in range(6, 58, 4):
        for y in range(10, 46, 4):
            set_px(img, x, y, STEEL_LIGHT)
            set_px(img, x + 2, y + 2, STEEL_MID)
    return img


def make_circus_arch() -> Image.Image:
    img = new_canvas(96, 80)
    fill_rect(img, 6, 18, 16, 79, RUST_DARK)
    fill_rect(img, 79, 18, 89, 79, RUST_DARK)
    fill_rect(img, 4, 8, 91, 24, OUTLINE)
    for x in range(6, 90, 8):
        col = hex_rgba("#8a2b2b") if (x // 8) % 2 == 0 else hex_rgba("#c7b899")
        fill_rect(img, x, 10, x + 6, 22, col)
    fill_rect(img, 36, 12, 59, 20, hex_rgba("#242930"))
    return img


def make_bear_sign() -> Image.Image:
    img = new_canvas(40, 48)
    fill_rect(img, 18, 22, 21, 47, RUST_DARK)
    fill_rect(img, 4, 6, 35, 24, OUTLINE)
    fill_rect(img, 5, 7, 34, 23, hex_rgba("#a88b43"))
    fill_rect(img, 8, 10, 31, 13, RUST_DARK)
    fill_rect(img, 8, 16, 28, 19, OUTLINE)
    return img


def make_skyline_backdrop() -> Image.Image:
    # 256x64 distant grayport factory & tower silhouette against cold steel sky
    img = new_canvas(256, 64)
    buildings = [
        (0, 26, 24), (24, 14, 42), (42, 30, 68), (68, 10, 88),
        (88, 22, 118), (118, 16, 138), (138, 32, 170), (170, 12, 196),
        (196, 24, 224), (224, 18, 256)
    ]
    for x0, top_y, x1 in buildings:
        fill_rect(img, x0, top_y, x1 - 1, 63, hex_rgba("#151c24"))
        # Tiny lit windows in distant office blocks
        for wy in range(top_y + 4, 56, 6):
            for wx in range(x0 + 3, x1 - 3, 5):
                if ((wx * 13 + wy * 7) % 11) == 0:
                    set_px(img, wx, wy, hex_rgba("#5b748c"))
                elif ((wx * 17 + wy * 3) % 23) == 0:
                    set_px(img, wx, wy, hex_rgba("#b8823d"))
    return img


# ---- Soft Alpha-Blended FX & Weather Particles ----

def make_soft_snow_particle() -> Image.Image:
    img = new_canvas(16, 16)
    px = img.load()
    for y in range(16):
        for x in range(16):
            dx = (x - 7.5) / 7.5
            dy = (y - 7.5) / 7.5
            d = math.sqrt(dx * dx + dy * dy)
            if d < 1.0:
                a = int(255 * ((1.0 - d) ** 1.6))
                px[x, y] = (232, 240, 248, a)
    return img


def make_soft_rain_streak() -> Image.Image:
    img = new_canvas(8, 24)
    px = img.load()
    for y in range(24):
        for x in range(8):
            if 3 <= x <= 4:
                fade = math.sin((y / 23.0) * math.pi)
                px[x, y] = (175, 205, 232, int(190 * fade))
    return img


def make_soft_ember() -> Image.Image:
    img = new_canvas(16, 16)
    px = img.load()
    for y in range(16):
        for x in range(16):
            d = math.sqrt(((x - 7.5) / 7.0) ** 2 + ((y - 7.5) / 7.0) ** 2)
            if d < 1.0:
                a = int(255 * ((1.0 - d) ** 1.4))
                px[x, y] = (255, 165, 55, a)
    return img


def make_soft_steam() -> Image.Image:
    img = new_canvas(32, 32)
    px = img.load()
    for y in range(32):
        for x in range(32):
            d = math.sqrt(((x - 15.5) / 15.0) ** 2 + ((y - 15.5) / 15.0) ** 2)
            if d < 1.0:
                a = int(125 * ((1.0 - d) ** 2.0))
                px[x, y] = (205, 218, 230, a)
    return img


def make_soft_footprint() -> Image.Image:
    img = new_canvas(16, 16)
    fill_rect(img, 5, 2, 10, 9, (18, 22, 28, 170))
    fill_rect(img, 5, 11, 10, 14, (18, 22, 28, 170))
    return img


# ---- 58 Item Icons (32x32) + 12 HUD Icons + Hero Portrait ----

def draw_item_icon(item_id: str, category: str) -> Image.Image:
    img = new_canvas(32, 32)

    if item_id == "fuel_twig":
        for i in range(18):
            fill_rect(img, 6 + i, 22 - i // 2, 7 + i, 23 - i // 2, WOOD_MID)
            fill_rect(img, 8 + i, 14 + i // 3, 9 + i, 15 + i // 3, WOOD_LIGHT)
    elif item_id in ("fuel_stump_log", "fuel_furniture_wood", "mat_wood_plank"):
        fill_rect(img, 5, 10, 26, 22, OUTLINE)
        fill_rect(img, 6, 11, 25, 21, WOOD_MID)
        fill_rect(img, 7, 12, 24, 15, WOOD_LIGHT)
        fill_rect(img, 8, 17, 23, 18, WOOD_DARK)
    elif item_id == "fuel_cardboard":
        fill_rect(img, 5, 9, 26, 24, OUTLINE)
        fill_rect(img, 6, 10, 25, 23, hex_rgba("#8a7054"))
        fill_rect(img, 12, 10, 19, 15, hex_rgba("#b5a382"))
    elif item_id == "fuel_coal_cinder":
        draw_circle(img, 16, 17, 9, OUTLINE)
        draw_circle(img, 16, 17, 8, hex_rgba("#22262e"))
        for (hx, hy) in ((13, 14), (19, 14), (16, 18), (13, 21), (19, 21)):
            fill_rect(img, hx, hy, hx + 1, hy + 1, hex_rgba("#101216"))
    elif item_id == "mat_newspaper":
        fill_rect(img, 6, 7, 25, 25, OUTLINE)
        fill_rect(img, 7, 8, 24, 24, hex_rgba("#cfd4da"))
        fill_rect(img, 9, 10, 22, 12, STEEL_DARK)
        fill_rect(img, 9, 15, 22, 16, STEEL_MID)
        fill_rect(img, 9, 19, 18, 20, STEEL_MID)
    elif item_id in ("food_noodles_vinegar", "food_convenience_ramen", "food_hot_soup"):
        fill_rect(img, 6, 14, 25, 25, OUTLINE)
        fill_rect(img, 7, 15, 24, 24, STEEL_MID if "noodles" in item_id else hex_rgba("#b84b39"))
        fill_rect(img, 8, 14, 23, 17, hex_rgba("#f0d486"))  # noodles
        for sx in (11, 16, 21):
            fill_rect(img, sx, 7, sx, 11, FROST)
    elif item_id in ("food_bakery_bread", "food_warm_bread", "food_steamed_bun", "food_roasted_sweet_potato"):
        draw_circle(img, 16, 17, 8, OUTLINE)
        col = hex_rgba("#e8e4dc") if "bun" in item_id else (hex_rgba("#a85232") if "potato" in item_id else hex_rgba("#bd8b4f"))
        draw_circle(img, 16, 17, 7, col)
        fill_rect(img, 12, 13, 20, 14, hex_rgba("#e8c38e"))
    elif item_id in ("food_canned_spam", "food_hot_spam"):
        fill_rect(img, 7, 8, 24, 24, OUTLINE)
        fill_rect(img, 8, 9, 23, 23, hex_rgba("#305f8a"))
        fill_rect(img, 9, 12, 22, 20, hex_rgba("#d97e73"))
        fill_rect(img, 10, 9, 21, 10, STEEL_LIGHT)
    elif item_id in ("food_water", "food_boiled_water", "food_vinegar", "food_cheap_liquor"):
        fill_rect(img, 11, 5, 20, 26, OUTLINE)
        col = NEON_CYAN if "water" in item_id else (hex_rgba("#4a2d1d") if "vinegar" in item_id else hex_rgba("#9fd49f"))
        fill_rect(img, 12, 10, 19, 25, col)
        fill_rect(img, 13, 6, 18, 9, hex_rgba("#c93c3c") if "liquor" in item_id else FROST)
    elif item_id == "food_raw_noodles":
        fill_rect(img, 7, 9, 24, 23, OUTLINE)
        fill_rect(img, 8, 10, 23, 22, hex_rgba("#ebd494"))
    elif item_id == "food_trash_leftovers":
        fill_rect(img, 7, 13, 24, 25, OUTLINE)
        fill_rect(img, 8, 14, 23, 24, hex_rgba("#52613b"))
        fill_rect(img, 11, 11, 20, 14, hex_rgba("#7a6845"))
    elif item_id == "food_cigarette_butt":
        fill_rect(img, 7, 16, 24, 20, OUTLINE)
        fill_rect(img, 8, 17, 14, 19, hex_rgba("#c98f4d"))
        fill_rect(img, 15, 17, 22, 19, FROST)
        fill_rect(img, 23, 17, 24, 19, FIRE_ORG)
    elif category == "Med":
        fill_rect(img, 6, 8, 25, 24, OUTLINE)
        fill_rect(img, 7, 9, 24, 23, FROST)
        fill_rect(img, 14, 11, 17, 21, hex_rgba("#c93838") if "antipyretic" in item_id or "gauze" in item_id else NEON_GREEN)
        fill_rect(img, 11, 14, 20, 17, hex_rgba("#c93838") if "antipyretic" in item_id or "gauze" in item_id else NEON_GREEN)
    elif item_id == "tool_fire_axe":
        for i in range(18):
            fill_rect(img, 8 + i, 24 - i, 9 + i, 25 - i, AXE_WOOD)
        fill_rect(img, 19, 6, 26, 13, AXE_RED)
        fill_rect(img, 25, 7, 27, 14, AXE_STEEL)
    elif item_id in ("tool_lighter", "tool_oil_lamp", "tool_flashlight"):
        fill_rect(img, 10, 8, 21, 25, OUTLINE)
        fill_rect(img, 11, 11, 20, 24, STEEL_MID if "flashlight" in item_id else AXE_RED)
        fill_rect(img, 13, 6, 18, 10, FIRE_YEL)
    elif item_id == "tool_radio":
        fill_rect(img, 22, 4, 23, 12, STEEL_LIGHT)
        fill_rect(img, 6, 12, 25, 25, OUTLINE)
        fill_rect(img, 7, 13, 24, 24, hex_rgba("#524a3e"))
        fill_rect(img, 17, 15, 22, 18, NEON_AMBER)
    elif category == "Quest":
        fill_rect(img, 6, 6, 25, 25, OUTLINE)
        fill_rect(img, 7, 7, 24, 24, hex_rgba("#d9c8a3"))
        fill_rect(img, 10, 11, 21, 13, RUST_DARK)
        fill_rect(img, 10, 16, 19, 18, SCAR)
    elif item_id == "scrap_copper_wire":
        draw_circle(img, 16, 16, 9, hex_rgba("#c96d38"))
        draw_circle(img, 16, 16, 5, TRANSPARENT)
        fill_rect(img, 12, 12, 19, 19, hex_rgba("#20242a"))
    elif item_id in ("scrap_plastic_bottle", "scrap_tin_can"):
        fill_rect(img, 10, 7, 21, 25, OUTLINE)
        fill_rect(img, 11, 8, 20, 24, NEON_CYAN if "bottle" in item_id else STEEL_LIGHT)
    else:
        fill_rect(img, 6, 9, 25, 23, OUTLINE)
        fill_rect(img, 7, 10, 24, 22, STEEL_MID)
        fill_rect(img, 10, 13, 21, 19, RUST_LIGHT)
    return img


def make_ui_icon(kind: str) -> Image.Image:
    img = new_canvas(32, 32)
    if kind == "ui_temp":
        fill_rect(img, 13, 4, 18, 22, OUTLINE)
        fill_rect(img, 14, 5, 17, 21, FROST)
        draw_circle(img, 15, 23, 5, OUTLINE)
        draw_circle(img, 15, 23, 4, FIRE_RED)
        fill_rect(img, 15, 11, 16, 22, FIRE_RED)
    elif kind == "ui_hunger":
        draw_circle(img, 16, 17, 9, OUTLINE)
        draw_circle(img, 16, 17, 8, hex_rgba("#e09943"))
        fill_rect(img, 11, 14, 20, 16, hex_rgba("#ffe0a3"))
    elif kind == "ui_health":
        fill_rect(img, 13, 6, 18, 25, hex_rgba("#d94848"))
        fill_rect(img, 6, 13, 25, 18, hex_rgba("#d94848"))
    elif kind == "ui_sanity":
        draw_circle(img, 16, 16, 9, OUTLINE)
        draw_circle(img, 16, 16, 8, MASK_WHITE)
        fill_rect(img, 11, 13, 13, 15, OUTLINE)
        fill_rect(img, 18, 13, 20, 15, OUTLINE)
        fill_rect(img, 14, 16, 17, 18, MASK_NOSE)
    elif kind == "ui_mask_on":
        draw_circle(img, 16, 16, 10, OUTLINE)
        draw_circle(img, 16, 16, 9, MASK_WHITE)
        fill_rect(img, 11, 13, 13, 15, OUTLINE)
        fill_rect(img, 18, 13, 20, 15, OUTLINE)
        fill_rect(img, 14, 16, 17, 18, MASK_NOSE)
        fill_rect(img, 11, 20, 20, 21, MASK_NOSE)
    elif kind == "ui_mask_off":
        draw_circle(img, 16, 16, 10, OUTLINE)
        draw_circle(img, 16, 16, 9, SKIN)
        set_px(img, 11, 17, SCAR)
        set_px(img, 12, 18, SCAR)
        fill_rect(img, 11, 13, 13, 14, OUTLINE)
        fill_rect(img, 18, 13, 20, 14, OUTLINE)
    elif kind == "ui_axe":
        return draw_item_icon("tool_fire_axe", "Tool")
    elif kind == "ui_light":
        return draw_item_icon("tool_flashlight", "Tool")
    elif kind == "ui_bag":
        fill_rect(img, 7, 8, 24, 26, OUTLINE)
        fill_rect(img, 8, 9, 23, 25, PACK_MID)
        fill_rect(img, 10, 11, 21, 16, COAT_LIGHT)
    elif kind == "ui_build":
        fill_rect(img, 7, 15, 24, 26, WOOD_MID)
        for i in range(10):
            fill_rect(img, 6 + i, 15 - i, 25 - i, 16 - i, AXE_RED)
    elif kind == "ui_journal":
        fill_rect(img, 6, 5, 25, 26, OUTLINE)
        fill_rect(img, 7, 6, 24, 25, hex_rgba("#c9b389"))
        fill_rect(img, 15, 6, 16, 25, WOOD_DARK)
    elif kind == "ui_cash":
        draw_circle(img, 16, 16, 9, OUTLINE)
        draw_circle(img, 16, 16, 8, NEON_AMBER)
        fill_rect(img, 15, 11, 16, 21, WOOD_DARK)
    return img


def make_hero_portrait() -> Image.Image:
    base = load_base("spr_protagonist_front.png")
    return base.resize((128, 128), Image.Resampling.NEAREST)


def deterministic_guid(key: str) -> str:
    return hashlib.md5(key.encode("utf-8")).hexdigest()


def write_sprite_meta(png_path: Path, rel_key: str, bottom_pivot: bool = True, ppu: int = 32) -> None:
    guid = deterministic_guid(rel_key)
    pivot_y = 0 if bottom_pivot else 0.5
    align = 7 if bottom_pivot else 0
    meta = f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  isReadable: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: -100
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: {align}
  spritePivot: {{x: 0.5, y: {pivot_y}}}
  spritePixelsToUnits: {ppu}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 8
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""
    png_path.with_suffix(".png.meta").write_text(meta, encoding="utf-8", newline="\n")


def write_texture_meta(png_path: Path, rel_key: str, alpha_is_trans: bool = False) -> None:
    guid = deterministic_guid(rel_key)
    alpha_flag = 1 if alpha_is_trans else 0
    meta = f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  isReadable: 0
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: -100
    wrapU: {1 if alpha_is_trans else 0}
    wrapV: {1 if alpha_is_trans else 0}
    wrapW: 0
  nPOTScale: 0
  spritePixelsToUnits: 32
  alphaUsage: {alpha_flag}
  alphaIsTransparency: {alpha_flag}
  textureType: 0
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""
    png_path.with_suffix(".png.meta").write_text(meta, encoding="utf-8", newline="\n")


def main() -> None:
    SPRITES_DIR.mkdir(parents=True, exist_ok=True)
    TEXTURES_DIR.mkdir(parents=True, exist_ok=True)
    ICONS_DIR.mkdir(parents=True, exist_ok=True)

    sprites = {
        "spr_protagonist_unmasked.png": make_protagonist_unmasked(),
        "spr_protagonist_front_walk1.png": make_walk_frame("spr_protagonist_front.png", 1),
        "spr_protagonist_front_walk2.png": make_walk_frame("spr_protagonist_front.png", 2),
        "spr_protagonist_back_walk1.png": make_walk_frame("spr_protagonist_back.png", 1),
        "spr_protagonist_back_walk2.png": make_walk_frame("spr_protagonist_back.png", 2),
        "spr_protagonist_side_walk1.png": make_walk_frame("spr_protagonist_side.png", 1),
        "spr_protagonist_side_walk2.png": make_walk_frame("spr_protagonist_side.png", 2),
        "spr_protagonist_chop.png": make_protagonist_chop(),
        "spr_protagonist_crouch.png": make_protagonist_crouch(),
        "spr_protagonist_sit.png": make_protagonist_sit(),
        "spr_barrel_stove_alt.png": make_barrel_stove_alt(),
        "spr_passerby_alt1.png": make_humanoid_npc(hex_rgba("#2f2428"), hex_rgba("#4a363c"), hex_rgba("#634951"), hex_rgba("#1e1a1d"), hex_rgba("#8a7e72")),
        "spr_passerby_alt2.png": make_humanoid_npc(hex_rgba("#212b26"), hex_rgba("#31423a"), hex_rgba("#43594f"), hex_rgba("#1b211e"), hex_rgba("#7a6845")),
        "spr_laolang_front.png": make_humanoid_npc(hex_rgba("#24303c"), hex_rgba("#38495c"), hex_rgba("#4c6178"), hex_rgba("#1e2329"), hex_rgba("#63574b")),
        "spr_laozhou_front.png": make_humanoid_npc(hex_rgba("#383129"), hex_rgba("#52463a"), hex_rgba("#6e5f4f"), hex_rgba("#2e2923"), hex_rgba("#42382f"), "eyepatch"),
        "spr_guard_front.png": make_humanoid_npc(hex_rgba("#1b2636"), hex_rgba("#27374f"), hex_rgba("#364d6e"), hex_rgba("#18202e"), hex_rgba("#8a95a6"), "flashlight"),
        "spr_thug_front.png": make_humanoid_npc(hex_rgba("#361f22"), hex_rgba("#522f33"), hex_rgba("#6e3e44"), hex_rgba("#1f1a1d"), hex_rgba("#453d42"), "bat"),
        "spr_dog_idle.png": make_stray_dog(False),
        "spr_dog_hostile.png": make_stray_dog(True),
        "spr_streetlamp.png": make_streetlamp(),
        "spr_abandoned_car.png": make_abandoned_car(),
        "spr_dead_tree.png": make_dead_tree(),
        "spr_bus_stop.png": make_bus_stop(),
        "spr_subway_canopy.png": make_subway_canopy(),
        "spr_chain_fence.png": make_chain_fence(),
        "spr_circus_arch.png": make_circus_arch(),
        "spr_bear_sign.png": make_bear_sign(),
        "spr_skyline_backdrop.png": make_skyline_backdrop(),
    }

    for name, img in sprites.items():
        out = SPRITES_DIR / name
        img.save(out, format="PNG")
        write_sprite_meta(out, f"GameSprites2/{name}")

    opaque_textures = {
        "tex_road_asphalt_marked.png": make_road_asphalt_marked(),
        "tex_crosswalk.png": make_crosswalk_texture(),
        "tex_sidewalk_tiles.png": make_sidewalk_tiles(),
        "tex_storefront_24h.png": make_storefront_24h(),
        "tex_pharmacy_front.png": make_pharmacy_front(),
        "tex_overpass_concrete.png": make_overpass_concrete(),
        "tex_frozen_river.png": make_frozen_river(),
        "tex_mall_shelf_wall.png": make_mall_shelf_wall(),
    }
    for name, img in opaque_textures.items():
        out = TEXTURES_DIR / name
        img.save(out, format="PNG")
        write_texture_meta(out, f"GameTextures2/{name}", alpha_is_trans=False)

    alpha_textures = {
        "tex_snow_soft.png": make_soft_snow_particle(),
        "tex_rain_streak.png": make_soft_rain_streak(),
        "tex_ember_soft.png": make_soft_ember(),
        "tex_steam_soft.png": make_soft_steam(),
        "tex_footprint_boot.png": make_soft_footprint(),
    }
    for name, img in alpha_textures.items():
        out = TEXTURES_DIR / name
        img.save(out, format="PNG")
        write_texture_meta(out, f"GameTexturesAlpha/{name}", alpha_is_trans=True)

    # Generate 58 Item Icons + 12 HUD Icons + Hero Portrait into Assets/Resources/Icons/
    items_data = json.loads(CONFIG_ITEMS.read_text(encoding="utf-8"))
    for entry in items_data:
        iid = entry["id"]
        cat = entry["category"]
        icon_img = draw_item_icon(iid, cat)
        out = ICONS_DIR / f"ico_{iid}.png"
        icon_img.save(out, format="PNG")
        write_sprite_meta(out, f"ItemIcons/{iid}", bottom_pivot=False, ppu=32)

    for ui_name in ("ui_temp", "ui_hunger", "ui_health", "ui_sanity", "ui_mask_on", "ui_mask_off",
                    "ui_axe", "ui_light", "ui_bag", "ui_build", "ui_journal", "ui_cash"):
        out = ICONS_DIR / f"{ui_name}.png"
        make_ui_icon(ui_name).save(out, format="PNG")
        write_sprite_meta(out, f"UiIcons/{ui_name}", bottom_pivot=False, ppu=32)

    portrait_out = ICONS_DIR / "ui_hero_portrait.png"
    make_hero_portrait().save(portrait_out, format="PNG")
    write_sprite_meta(portrait_out, "UiIcons/hero_portrait", bottom_pivot=False, ppu=32)

    print(
        f"Generated {len(sprites)} sprites, {len(opaque_textures)} world textures, "
        f"{len(alpha_textures)} soft FX textures, and {len(items_data) + 13} UI/item icons."
    )


if __name__ == "__main__":
    main()
