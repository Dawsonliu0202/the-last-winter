#!/usr/bin/env python3
"""Generates high-detail M0 strict-pixel-grid (32 px/m) sprites, seamless textures, and Unity .meta files."""

from __future__ import annotations

import hashlib
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SPRITES_DIR = ROOT / "Assets" / "_Project" / "Art" / "Sprites"
TEXTURES_DIR = ROOT / "Assets" / "_Project" / "Art" / "Textures"
TRANSPARENT = (0, 0, 0, 0)


def hex_rgba(h: str, a: int = 255) -> tuple[int, int, int, int]:
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


OUTLINE = hex_rgba("#12161c")
COAT_SHADOW = hex_rgba("#232b1f")
COAT_DARK = hex_rgba("#2f3929")
COAT_MID = hex_rgba("#44513b")
COAT_LIGHT = hex_rgba("#5b6b50")
COAT_RIM = hex_rgba("#718364")
COAT_MUD = hex_rgba("#38322a")
COAT_PATCH = hex_rgba("#6d6451")
BOOT = hex_rgba("#1c2026")
BOOT_HI = hex_rgba("#2f3640")
BOOT_SOLE = hex_rgba("#0e1014")
PANTS_DARK = hex_rgba("#20262d")
PANTS_MID = hex_rgba("#2b333d")
MASK_WHITE = hex_rgba("#dce2ea")
MASK_MID = hex_rgba("#bcc5d1")
MASK_SHADE = hex_rgba("#8e99a8")
MASK_NOSE = hex_rgba("#b83333")
MASK_NOSE_HI = hex_rgba("#dc554e")
SKIN_SCAR = hex_rgba("#8f6c62")
AXE_RED = hex_rgba("#9c2b24")
AXE_RED_HI = hex_rgba("#cf493e")
AXE_STEEL = hex_rgba("#b8c4d1")
AXE_STEEL_HI = hex_rgba("#e2ebf5")
AXE_WOOD = hex_rgba("#5c3f2e")
AXE_WOOD_HI = hex_rgba("#7a553f")
AXE_TAPE = hex_rgba("#1b1f24")
PACK_DARK = hex_rgba("#293027")
PACK_MID = hex_rgba("#3c4636")
PACK_HI = hex_rgba("#515e49")
PACK_STRAP = hex_rgba("#635949")

PASS_DARK = hex_rgba("#212730")
PASS_MID = hex_rgba("#313a48")
PASS_LIGHT = hex_rgba("#455164")
PASS_SCARF = hex_rgba("#5e6775")
PASS_SKIN = hex_rgba("#8f7c71")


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


def draw_dither_band(img: Image.Image, x0: int, y0: int, x1: int, y1: int, c1, c2) -> None:
    px = img.load()
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            px[x, y] = c1 if ((x + y) & 1) == 0 else c2


def make_protagonist_front() -> Image.Image:
    # 64x64, exact character height = 61 px (y=3..63), shoulder width = 26 px (x=19..44)
    img = new_canvas(64, 64)

    # Ushanka/beanie with earflaps & rim lighting (y=3..8)
    fill_rect(img, 26, 3, 37, 7, OUTLINE)
    fill_rect(img, 27, 4, 36, 6, COAT_DARK)
    fill_rect(img, 28, 4, 35, 5, COAT_MID)
    set_px(img, 29, 4, COAT_LIGHT)
    set_px(img, 30, 4, COAT_LIGHT)

    # Cracked clown mask (y=7..16)
    fill_rect(img, 25, 7, 38, 16, OUTLINE)
    fill_rect(img, 26, 7, 37, 15, MASK_MID)
    fill_rect(img, 27, 7, 36, 12, MASK_WHITE)
    fill_rect(img, 26, 13, 37, 15, MASK_SHADE)
    # Eye sockets + deep shadow
    fill_rect(img, 28, 9, 30, 11, OUTLINE)
    fill_rect(img, 33, 9, 35, 11, OUTLINE)
    set_px(img, 29, 10, MASK_SHADE)
    set_px(img, 34, 10, MASK_SHADE)
    # Crack line across left brow
    set_px(img, 27, 7, OUTLINE)
    set_px(img, 28, 8, OUTLINE)
    # Red painted nose + highlight
    fill_rect(img, 31, 10, 32, 11, MASK_NOSE)
    set_px(img, 31, 10, MASK_NOSE_HI)
    # Stitched painted grin
    fill_rect(img, 28, 13, 35, 14, OUTLINE)
    fill_rect(img, 29, 13, 34, 13, MASK_NOSE)
    set_px(img, 27, 12, OUTLINE)
    set_px(img, 36, 12, OUTLINE)

    # Heavy furred collar & scarf (y=16..19)
    fill_rect(img, 24, 16, 39, 19, OUTLINE)
    fill_rect(img, 25, 17, 38, 18, COAT_SHADOW)
    fill_rect(img, 27, 17, 36, 18, PACK_STRAP)

    # Broad 192cm shoulders & tattered heavy military coat (x=19..44, y=18..47)
    fill_rect(img, 19, 18, 44, 43, OUTLINE)
    fill_rect(img, 20, 19, 43, 47, COAT_MID)
    # Top shoulder rim & worn shoulder pads
    fill_rect(img, 20, 18, 43, 20, COAT_LIGHT)
    fill_rect(img, 21, 18, 25, 19, COAT_RIM)
    fill_rect(img, 38, 18, 42, 19, COAT_RIM)
    # Left/right shadow gradient & folds
    fill_rect(img, 20, 21, 22, 46, COAT_DARK)
    fill_rect(img, 41, 21, 43, 46, COAT_DARK)
    fill_rect(img, 23, 21, 24, 44, COAT_SHADOW)
    fill_rect(img, 39, 21, 40, 44, COAT_SHADOW)
    # Chest lapels & backpack straps
    fill_rect(img, 25, 19, 26, 36, PACK_STRAP)
    fill_rect(img, 37, 19, 38, 36, PACK_STRAP)
    fill_rect(img, 26, 20, 26, 35, COAT_RIM)
    fill_rect(img, 37, 20, 37, 35, COAT_RIM)
    # Coat center placket & brass buttons
    fill_rect(img, 31, 19, 32, 46, COAT_DARK)
    for by in (22, 27, 32, 37, 42):
        set_px(img, 31, by, hex_rgba("#8e8368"))
    # Waist belt & tattered hem with mud splatters
    fill_rect(img, 23, 33, 40, 34, COAT_SHADOW)
    fill_rect(img, 30, 33, 33, 34, PACK_STRAP)
    fill_rect(img, 24, 37, 28, 41, COAT_PATCH)
    draw_dither_band(img, 21, 43, 42, 47, COAT_DARK, COAT_MUD)
    set_px(img, 24, 48, COAT_MUD)
    set_px(img, 38, 48, COAT_MUD)

    # Sleeves & scarred gloved hands
    fill_rect(img, 20, 21, 22, 38, COAT_MID)
    fill_rect(img, 20, 22, 21, 37, COAT_LIGHT)
    fill_rect(img, 41, 21, 43, 37, COAT_MID)
    fill_rect(img, 20, 38, 22, 40, SKIN_SCAR)
    fill_rect(img, 41, 36, 43, 39, SKIN_SCAR)

    # Long-handled Fire Axe in right hand
    fill_rect(img, 42, 15, 43, 51, OUTLINE)
    fill_rect(img, 42, 16, 43, 50, AXE_WOOD)
    fill_rect(img, 42, 20, 42, 33, AXE_WOOD_HI)
    fill_rect(img, 42, 35, 43, 41, AXE_TAPE)
    fill_rect(img, 40, 13, 48, 20, OUTLINE)
    fill_rect(img, 41, 14, 47, 19, AXE_RED)
    fill_rect(img, 42, 14, 46, 16, AXE_RED_HI)
    fill_rect(img, 48, 13, 49, 20, AXE_STEEL)
    fill_rect(img, 49, 14, 49, 19, AXE_STEEL_HI)
    set_px(img, 39, 16, AXE_STEEL)

    # Heavy winter trousers & military boots (y=48..63)
    fill_rect(img, 23, 48, 29, 57, PANTS_MID)
    fill_rect(img, 24, 48, 25, 56, PANTS_DARK)
    fill_rect(img, 34, 48, 40, 57, PANTS_MID)
    fill_rect(img, 35, 48, 36, 56, PANTS_DARK)
    fill_rect(img, 22, 57, 29, 63, BOOT)
    fill_rect(img, 34, 57, 41, 63, BOOT)
    fill_rect(img, 23, 58, 27, 60, BOOT_HI)
    fill_rect(img, 35, 58, 39, 60, BOOT_HI)
    fill_rect(img, 22, 62, 29, 63, BOOT_SOLE)
    fill_rect(img, 34, 62, 41, 63, BOOT_SOLE)
    return img


def make_protagonist_back() -> Image.Image:
    # 64x64, height = 61 px (y=3..63), shoulder width = 26 px (x=19..44)
    img = new_canvas(64, 64)
    fill_rect(img, 25, 3, 38, 16, OUTLINE)
    fill_rect(img, 26, 4, 37, 15, COAT_DARK)
    fill_rect(img, 27, 4, 36, 7, COAT_MID)
    fill_rect(img, 26, 10, 37, 11, AXE_TAPE)

    fill_rect(img, 19, 18, 44, 47, OUTLINE)
    fill_rect(img, 20, 19, 43, 47, COAT_MID)
    fill_rect(img, 20, 18, 43, 20, COAT_LIGHT)
    draw_dither_band(img, 21, 42, 42, 47, COAT_DARK, COAT_MUD)

    # Diagonal axe strapped behind pack
    for i in range(0, 30):
        ax = 21 + int(i * 0.7)
        ay = 14 + i
        fill_rect(img, ax, ay, ax + 1, ay + 1, AXE_WOOD)
    fill_rect(img, 16, 11, 22, 16, AXE_RED)
    fill_rect(img, 15, 10, 16, 17, AXE_STEEL)

    # Old military backpack (x=23..40, y=19..39)
    fill_rect(img, 22, 19, 41, 39, OUTLINE)
    fill_rect(img, 23, 20, 40, 38, PACK_DARK)
    fill_rect(img, 24, 21, 39, 36, PACK_MID)
    fill_rect(img, 25, 21, 38, 25, PACK_HI)
    fill_rect(img, 25, 25, 38, 26, PACK_STRAP)
    fill_rect(img, 27, 29, 36, 35, COAT_PATCH)
    fill_rect(img, 28, 30, 35, 31, PACK_STRAP)

    fill_rect(img, 23, 48, 29, 57, PANTS_MID)
    fill_rect(img, 34, 48, 40, 57, PANTS_MID)
    fill_rect(img, 22, 57, 29, 63, BOOT)
    fill_rect(img, 34, 57, 41, 63, BOOT)
    fill_rect(img, 22, 62, 29, 63, BOOT_SOLE)
    fill_rect(img, 34, 62, 41, 63, BOOT_SOLE)
    return img


def make_protagonist_side() -> Image.Image:
    # 64x64, height = 61 px (y=3..63)
    img = new_canvas(64, 64)
    fill_rect(img, 26, 3, 38, 16, OUTLINE)
    fill_rect(img, 27, 4, 35, 15, COAT_DARK)
    fill_rect(img, 33, 7, 38, 15, MASK_WHITE)
    fill_rect(img, 33, 13, 38, 15, MASK_SHADE)
    fill_rect(img, 35, 9, 36, 10, OUTLINE)
    fill_rect(img, 38, 10, 39, 11, MASK_NOSE)

    # Backpack on left
    fill_rect(img, 19, 19, 26, 38, OUTLINE)
    fill_rect(img, 20, 20, 25, 36, PACK_MID)
    fill_rect(img, 21, 21, 24, 24, PACK_HI)

    # Heavy coat torso
    fill_rect(img, 25, 18, 40, 47, OUTLINE)
    fill_rect(img, 26, 19, 39, 47, COAT_MID)
    fill_rect(img, 27, 18, 38, 20, COAT_LIGHT)
    fill_rect(img, 28, 36, 33, 40, COAT_PATCH)
    draw_dither_band(img, 27, 43, 38, 47, COAT_DARK, COAT_MUD)

    # Forearm holding axe
    fill_rect(img, 31, 22, 37, 36, COAT_LIGHT)
    fill_rect(img, 36, 34, 39, 37, SKIN_SCAR)

    fill_rect(img, 38, 16, 39, 51, AXE_WOOD)
    fill_rect(img, 37, 14, 43, 19, AXE_RED)
    fill_rect(img, 38, 14, 42, 16, AXE_RED_HI)
    fill_rect(img, 44, 13, 45, 20, AXE_STEEL)
    set_px(img, 45, 14, AXE_STEEL_HI)

    fill_rect(img, 27, 48, 36, 57, PANTS_MID)
    fill_rect(img, 27, 57, 38, 63, BOOT)
    fill_rect(img, 28, 58, 35, 60, BOOT_HI)
    fill_rect(img, 27, 62, 38, 63, BOOT_SOLE)
    return img


def make_passerby_front() -> Image.Image:
    # 64x64, exact height = 54 px (y=10..63), shoulder width = 16 px (x=24..39)
    img = new_canvas(64, 64)
    fill_rect(img, 28, 10, 35, 19, OUTLINE)
    fill_rect(img, 29, 11, 34, 14, PASS_DARK)
    fill_rect(img, 29, 15, 34, 19, PASS_SKIN)
    fill_rect(img, 28, 20, 35, 22, PASS_SCARF)

    fill_rect(img, 24, 22, 39, 47, PASS_MID)
    fill_rect(img, 25, 22, 38, 24, PASS_LIGHT)
    fill_rect(img, 24, 23, 24, 41, OUTLINE)
    fill_rect(img, 39, 23, 39, 41, OUTLINE)
    fill_rect(img, 31, 24, 32, 46, PASS_DARK)
    draw_dither_band(img, 25, 42, 38, 46, PASS_MID, PASS_DARK)

    fill_rect(img, 26, 48, 30, 59, PASS_DARK)
    fill_rect(img, 33, 48, 37, 59, PASS_DARK)
    fill_rect(img, 26, 59, 30, 63, BOOT_SOLE)
    fill_rect(img, 33, 59, 37, 63, BOOT_SOLE)
    return img


def make_barrel_stove() -> Image.Image:
    # 36x42 oil barrel stove with realistic ribs, rust, ash grate & fire
    img = new_canvas(36, 42)
    b_dark = hex_rgba("#232024")
    b_mid = hex_rgba("#383439")
    b_hi = hex_rgba("#524d54")
    rust = hex_rgba("#6e3c2e")
    rust_hi = hex_rgba("#8f523d")
    fire_red = hex_rgba("#cf3e17")
    fire_org = hex_rgba("#f07c18")
    fire_yel = hex_rgba("#ffd666")

    fill_rect(img, 6, 4, 29, 41, OUTLINE)
    fill_rect(img, 7, 5, 28, 40, b_mid)
    fill_rect(img, 8, 5, 13, 40, b_hi)
    fill_rect(img, 23, 5, 28, 40, b_dark)
    # Top ash bowl & subtle coals
    fill_rect(img, 8, 5, 27, 7, b_dark)
    fill_rect(img, 11, 6, 24, 7, fire_red)
    fill_rect(img, 14, 6, 21, 6, fire_org)
    # Barrel horizontal ribs
    fill_rect(img, 6, 14, 29, 15, b_dark)
    fill_rect(img, 7, 13, 28, 13, b_hi)
    fill_rect(img, 6, 25, 29, 26, b_dark)
    fill_rect(img, 7, 24, 28, 24, b_hi)
    # Weathered rust patches
    fill_rect(img, 9, 17, 14, 22, rust)
    fill_rect(img, 10, 18, 12, 20, rust_hi)
    fill_rect(img, 21, 8, 26, 12, rust)
    fill_rect(img, 22, 18, 26, 23, rust_hi)
    # Firebox cutout + iron grate bars
    fill_rect(img, 11, 28, 24, 39, b_dark)
    fill_rect(img, 12, 29, 23, 38, fire_red)
    fill_rect(img, 14, 31, 21, 38, fire_org)
    fill_rect(img, 16, 33, 19, 37, fire_yel)
    fill_rect(img, 15, 29, 15, 38, b_dark)
    fill_rect(img, 20, 29, 20, 38, b_dark)
    return img


def make_tree_stump() -> Image.Image:
    img = new_canvas(32, 32)
    bark_dark = hex_rgba("#211813")
    bark_mid = hex_rgba("#3d2d22")
    bark_hi = hex_rgba("#574132")
    wood_top = hex_rgba("#7a5f48")
    wood_ring = hex_rgba("#5c4635")
    frost = hex_rgba("#c8d6e3")

    fill_rect(img, 7, 12, 24, 31, bark_dark)
    fill_rect(img, 8, 13, 23, 30, bark_mid)
    fill_rect(img, 9, 14, 13, 29, bark_hi)
    fill_rect(img, 4, 26, 9, 31, bark_dark)
    fill_rect(img, 22, 26, 27, 31, bark_dark)
    fill_rect(img, 9, 10, 22, 14, wood_top)
    fill_rect(img, 12, 11, 19, 13, wood_ring)
    fill_rect(img, 10, 10, 18, 11, frost)
    fill_rect(img, 15, 15, 16, 28, bark_dark)
    return img


def make_cardboard_stack() -> Image.Image:
    img = new_canvas(32, 32)
    cb_dark = hex_rgba("#3b2e22")
    cb_mid = hex_rgba("#6b553f")
    cb_hi = hex_rgba("#8a7054")
    tape = hex_rgba("#a89878")

    fill_rect(img, 3, 18, 28, 30, cb_dark)
    fill_rect(img, 4, 19, 27, 24, cb_mid)
    fill_rect(img, 5, 19, 26, 21, cb_hi)
    fill_rect(img, 4, 25, 27, 29, cb_mid)
    fill_rect(img, 12, 19, 19, 23, tape)
    fill_rect(img, 6, 27, 24, 27, cb_dark)
    return img


def make_asphalt_texture() -> Image.Image:
    img = new_canvas(64, 64)
    px = img.load()
    base = [hex_rgba("#1e242c"), hex_rgba("#222932"), hex_rgba("#1b2028"), hex_rgba("#262d38")]
    puddle = hex_rgba("#141a21")
    crack = hex_rgba("#101419")
    grit = hex_rgba("#2d3540")
    for y in range(64):
        for x in range(64):
            h = (x * 73856093 ^ y * 19349663) & 0xFF
            c = grit if (h % 29 == 0) else base[h % len(base)]
            dx = min(abs(x - 20), 64 - abs(x - 20))
            dy = min(abs(y - 24), 64 - abs(y - 24))
            if dx * dx + dy * dy < 64 and (h % 5 != 0):
                c = puddle
            px[x, y] = c
    for i in range(64):
        cx = (i + (i // 8)) % 64
        cy = (i * 2 + (i % 5)) % 64
        if i % 3 != 0:
            px[cx, cy] = crack
    return img


def make_concrete_texture() -> Image.Image:
    img = new_canvas(64, 64)
    px = img.load()
    c1 = hex_rgba("#454e57")
    c2 = hex_rgba("#3c444d")
    c3 = hex_rgba("#505a64")
    seam = hex_rgba("#2b3038")
    stain = hex_rgba("#323840")
    for y in range(64):
        for x in range(64):
            if x == 0 or y == 0 or x == 32 or y == 32:
                px[x, y] = seam
            elif y < 10 and ((x + y) % 5 != 0):
                px[x, y] = stain
            else:
                h = (x * 374761393 + y * 668265263) & 0xFF
                px[x, y] = c1 if h < 140 else (c2 if h < 210 else c3)
    return img


def deterministic_guid(key: str) -> str:
    return hashlib.md5(key.encode("utf-8")).hexdigest()


def write_sprite_meta(png_path: Path, rel_key: str) -> None:
    guid = deterministic_guid(rel_key)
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
  alignment: 7
  spritePivot: {{x: 0.5, y: 0}}
  spritePixelsToUnits: 32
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


def write_texture_meta(png_path: Path, rel_key: str) -> None:
    guid = deterministic_guid(rel_key)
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
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 0
  spritePixelsToUnits: 32
  alphaUsage: 0
  alphaIsTransparency: 0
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


def verify_hard_alpha(img: Image.Image, name: str) -> None:
    px = img.load()
    w, h = img.size
    for y in range(h):
        for x in range(w):
            a = px[x, y][3]
            if a not in (0, 255):
                raise ValueError(f"{name} has semi-transparent pixel at ({x},{y}) alpha={a}")


def main() -> None:
    SPRITES_DIR.mkdir(parents=True, exist_ok=True)
    TEXTURES_DIR.mkdir(parents=True, exist_ok=True)

    sprites = {
        "spr_protagonist_front.png": make_protagonist_front(),
        "spr_protagonist_back.png": make_protagonist_back(),
        "spr_protagonist_side.png": make_protagonist_side(),
        "spr_passerby_front.png": make_passerby_front(),
        "spr_barrel_stove.png": make_barrel_stove(),
        "spr_tree_stump.png": make_tree_stump(),
        "spr_cardboard_stack.png": make_cardboard_stack(),
    }
    for name, img in sprites.items():
        verify_hard_alpha(img, name)
        out = SPRITES_DIR / name
        img.save(out, format="PNG")
        write_sprite_meta(out, f"Sprites/{name}")

    textures = {
        "tex_asphalt_32ppm.png": make_asphalt_texture(),
        "tex_concrete_32ppm.png": make_concrete_texture(),
    }
    for name, img in textures.items():
        out = TEXTURES_DIR / name
        img.save(out, format="PNG")
        write_texture_meta(out, f"Textures/{name}")

    print(f"Upgraded {len(sprites)} M0 sprites and {len(textures)} M0 textures.")


if __name__ == "__main__":
    main()
