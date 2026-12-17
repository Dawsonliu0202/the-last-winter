#!/usr/bin/env python3
"""Stage 1 art overhaul:
1. Proper 512x640 (8x8, 64x80) animated isometric character sheets for Guard, Thug,
   Passerby A/B/C and Lao Lang using the existing 3D-skeleton Humanoid pipeline,
   proportioned naturally shorter/slimmer than the 192cm protagonist.
2. Clean low-noise seamless isometric ground tiles (snow, snow_dirt, road, under, ice)
   free of harsh repeating dark holes/stains.
3. Proper 2:1 isometric pixel props replacing flat 2D placeholders (rolling shutter,
   glass shards, dead tree, zone signpost, tree stump, zoo iron gate).
4. Clean 9-slice UI buttons (border=8, no center-crossing dashes) + ui_button_selected.
"""

from __future__ import annotations

import math
import os
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ISO_WORLD_GEN = os.path.join(ROOT, "Tools", "ArtGen", "IsoWorld")
ISO_UI_GEN = os.path.join(ROOT, "Tools", "ArtGen", "IsoUi")
WORLD_OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Iso", "World")
UI_OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Iso", "UI")

sys.path.insert(0, ISO_WORLD_GEN)

from PIL import Image
import palette as P
from pixelkit import Canvas, bayer, rnd, add_outline
from iso import TILE_W, TILE_H, TILE_ROWS, tile_uv, snoise, fbm
from propkit import shadow_ellipse
import characters as C


# ---------------------------------------------------------------------------
# 1. Character sheets (512x640, 8 cols x 8 rows, 64x80 per cell)
# ---------------------------------------------------------------------------

class NpcHumanoid(C.Humanoid):
    """Humanoid variant supporting pack=None and optional baton/no-tool."""

    def pose(self):
        p = self._lao_pose(self.col)
        if not self.cfg.get("has_tool", False):
            p["tool"] = None
            p["item"] = None
        return p

    def _draw_pack(self, cv, px, py, p):
        if self.cfg.get("pack") is None:
            return
        super()._draw_pack(cv, px, py, p)

    def _draw_figure(self, cv, p):
        if self.cfg.get("pack") is None:
            # Temporarily attach a dummy pack dict for position math, skipped in _draw_pack
            orig = self.cfg.get("pack")
            self.cfg["pack"] = dict(
                kind="sack", f=-5.5, z=30.0, hr=5.0, hf=3.0, hh=5.0,
                base=P.SLATE_1, hi=P.SLATE_2, dark=P.SLATE_0,
                strap=P.WOOD_D, strap_hi=P.WOOD,
                roll=P.WOOD, roll_hi=P.WOOD_HI, roll_dark=P.WOOD_D,
            )
            try:
                # Override _draw_pack via flag
                self._skip_pack = True
                super()._draw_figure(cv, p)
            finally:
                self._skip_pack = False
                self.cfg["pack"] = orig
        else:
            super()._draw_figure(cv, p)

    def _draw_torso(self, cv, p):
        super()._draw_torso(cv, p)


# Patch _draw_pack to respect _skip_pack cleanly
_orig_npc_draw_pack = NpcHumanoid._draw_pack
def _safe_draw_pack(self, cv, px, py, p):
    if getattr(self, "_skip_pack", False) or self.cfg.get("pack") is None:
        return
    C.Humanoid._draw_pack(self, cv, px, py, p)
NpcHumanoid._draw_pack = _safe_draw_pack


def _make_head_stamps(hat_style="beanie"):
    """13x14 crisp head stamps matching characters.py stamp conventions."""
    if hat_style == "peaked":
        # Security guard peaked cap with badge
        front = [
            "....bbbbb....",
            "...bBBBBBb...",
            "..bBBmMBBBb..",
            "..bBBBBBBBb..",
            ".kkkkkkkkkkk.",
            "..sSSSSSSSs..",
            "..sSkSSSkSs..",
            "..sSSSSSSSs..",
            "..dSSnnSSSd..",
            "...dSSSSSd...",
            "...dSmmSSd...",
            "....ddddd....",
            "....CCCCC....",
        ]
        qfront = [
            "....bbbbb....",
            "...bBBBBBb...",
            "..bBBmMBBBb..",
            "..bBBBBBBBb..",
            "..kkkkkkkkkk.",
            "..bSSSSSSSs..",
            "..bSkSSSkSs..",
            "..bSSSSSSSs..",
            "..bdSSnnSSd..",
            "...dSSSSSd...",
            "...dSmmSSd...",
            "....ddddd....",
            "....CCCCC....",
        ]
        side = [
            "....bbbbb....",
            "...bBBBBBb...",
            "..bBBBBBBBb..",
            "..bBBBBBBBb..",
            "..kkkkkkkkkk.",
            "..bbSSSSSSs..",
            "..bbSSSkSSs..",
            "..bbSSSSSSs..",
            "..bbdSSSSSd..",
            "...bdSSSSd...",
            "...bdSSmSd...",
            "....ddddd....",
            "....CCCCC....",
        ]
        qback = [
            "....bbbbb....",
            "...bBBBBBb...",
            "..bBBBBBBBb..",
            "..bBBBBBBBb..",
            "..kkkkkkkkk..",
            "..bbbbbbSSs..",
            "..bbbbbbSSs..",
            "..bbbbbbSSs..",
            "...bbbbbdd...",
            "...bbbbbdd...",
            "....bbbbd....",
            "....ddddd....",
            "....CCCCC....",
        ]
        back = [
            "....bbbbb....",
            "...bBBBBBb...",
            "..bBBBBBBBb..",
            "..bBBBBBBBb..",
            "..kkkkkkkkk..",
            "..bbbbbbbbb..",
            "..bbbbbbbbb..",
            "..bbbbbbbbb..",
            "...bbbbbbb...",
            "...ddddddd...",
            "....ddddd....",
            "....CCCCC....",
            "....CCCCC....",
        ]
    else:
        # Winter knit beanie / hood / hair
        front = [
            "....bbbbb....",
            "...bBBBBBb...",
            "..bBBhBBBBb..",
            "..bBBBBBBBb..",
            "..kkkkkkkkk..",
            "..sSSSSSSSs..",
            "..sSkSSSkSs..",
            "..sSSSSSSSs..",
            "..dSSnnSSSd..",
            "...dSSSSSd...",
            "...dSmmSSd...",
            "....CCCCC....",
            "...CCCCCCC...",
        ]
        qfront = [
            "....bbbbb....",
            "...bBBBBBb...",
            "..bBBhBBBBb..",
            "..bBBBBBBBb..",
            "..kkkkkkkkk..",
            "..bSSSSSSSs..",
            "..bSkSSSkSs..",
            "..bSSSSSSSs..",
            "..bdSSnnSSd..",
            "...dSSSSSd...",
            "...dSmmSSd...",
            "....CCCCC....",
            "...CCCCCCC...",
        ]
        side = [
            "....bbbbb....",
            "...bBBBBBb...",
            "..bBBBBBBBb..",
            "..bBBBBBBBb..",
            "..kkkkkkkkk..",
            "..bbSSSSSSs..",
            "..bbSSSkSSs..",
            "..bbSSSSSSs..",
            "..bbdSSSSSd..",
            "...bdSSSSd...",
            "...bdSSmSd...",
            "....CCCCC....",
            "...CCCCCCC...",
        ]
        qback = [
            "....bbbbb....",
            "...bBBBBBb...",
            "..bBBBBBBBb..",
            "..bBBBBBBBb..",
            "..kkkkkkkkk..",
            "..bbbbbbSSs..",
            "..bbbbbbSSs..",
            "..bbbbbbSSs..",
            "...bbbbbdd...",
            "...bbbbbdd...",
            "....bbbbd....",
            "....CCCCC....",
            "...CCCCCCC...",
        ]
        back = [
            "....bbbbb....",
            "...bBBBBBb...",
            "..bBBBBBBBb..",
            "..bBBBBBBBb..",
            "..kkkkkkkkk..",
            "..bbbbbbbbb..",
            "..bbbbbbbbb..",
            "..bbbbbbbbb..",
            "...bbbbbbb...",
            "...ddddddd...",
            "....CCCCC....",
            "...CCCCCCC...",
            "...CCCCCCC...",
        ]
    stamps = {"front": front, "qfront": qfront, "side": side, "qback": qback, "back": back}
    C._check_stamps(stamps, hat_style)
    return stamps


def _npc_cfg(name, coat, coat_hi, coat_dark, pants, hat_cols, scarf_col, seed,
             hat_style="beanie", has_tool=False, slim=False, tall_offset=0.0):
    base = dict(C.LAO_CFG)
    base.update(
        name=name,
        hr_top=9.4 if slim else 10.0,
        hr_hem=10.6 if slim else 11.4,
        hf_top=5.6 if slim else 6.1,
        hf_hem=6.8 if slim else 7.4,
        hem=14.0 + tall_offset,
        shoulder=42.0 + tall_offset,
        hip=16.5 + tall_offset,
        knee=9.0 + tall_offset * 0.5,
        boot_top=6.5,
        leg_r=4.2 if slim else 4.5,
        step=5.6,
        lift=1.5,
        bob_amt=0.9,
        neck=44.5 + tall_offset,
        head_f=0.6,
        shadow_rx=10.5 if slim else 11.2,
        coat=coat,
        coat_hi=coat_hi,
        coat_dark=coat_dark,
        patch_a=coat_hi,
        patch_b=coat,
        patch_c=coat_dark,
        pants=pants,
        boots=(P.SLATE_0, P.SLATE_1, P.OUTLINE),
        sleeve=(coat, coat_hi, coat_dark),
        cuff=(coat_dark, coat, P.OUTLINE),
        glove=(P.SLATE_1, P.SLATE_2, P.SLATE_0),
        belt=P.SLATE_0,
        belt_hi=P.SLATE_1,
        buckle=(P.METAL_HI, P.METAL),
        button=P.METAL_LT,
        epaulette=coat_hi,
        collar=(scarf_col[0], scarf_col[1], scarf_col[2]),
        collar_snow=False,
        pack=None,
        stamps=_make_head_stamps(hat_style),
        head_map={
            "B": hat_cols[0], "b": hat_cols[1], "h": hat_cols[2], "k": P.OUTLINE,
            "S": P.SKIN, "s": P.SKIN_HI, "d": P.SKIN_D, "n": P.SKIN_D,
            "m": P.METAL_HI if hat_style == "peaked" else P.WOOD_D,
            "M": P.AMBER_HI if hat_style == "peaked" else P.WOOD_D,
            "C": scarf_col[1],
        },
        seed=seed,
        axe=False,
        has_tool=has_tool,
    )
    return base


def build_npc_sheets():
    NAVY = (44, 58, 78, 255)
    NAVY_HI = (64, 82, 108, 255)
    NAVY_D = (28, 38, 54, 255)

    BURG = (92, 46, 44, 255)
    BURG_HI = (122, 66, 62, 255)
    BURG_D = (60, 28, 28, 255)

    PARKA = (78, 74, 56, 255)
    PARKA_HI = (104, 98, 76, 255)
    PARKA_D = (52, 48, 36, 255)

    COAT_B = (62, 74, 84, 255)
    COAT_B_HI = (86, 100, 112, 255)
    COAT_B_D = (42, 50, 58, 255)

    PUFFER = (54, 72, 92, 255)
    PUFFER_HI = (78, 100, 124, 255)
    PUFFER_D = (36, 48, 64, 255)

    SCARF_GREY = (P.SLATE_1, P.SLATE_2, P.SLATE_3)
    SCARF_RED = (P.RED_D, P.RED, P.RED_HI)
    SCARF_TAN = (P.CARD_D, P.CARD, P.CARD_HI)
    SCARF_NAVY = (NAVY_D, NAVY, NAVY_HI)

    specs = [
        ("guard_sheet", _npc_cfg(
            "guard", NAVY, NAVY_HI, NAVY_D, (P.SLATE_0, P.SLATE_1, P.OUTLINE),
            (NAVY, NAVY_D, NAVY_HI), SCARF_NAVY, seed=901, hat_style="peaked", has_tool=True, slim=False, tall_offset=1.0
        )),
        ("thug_sheet", _npc_cfg(
            "thug", BURG, BURG_HI, BURG_D, (P.SLATE_0, P.SLATE_1, P.OUTLINE),
            (P.SLATE_1, P.SLATE_0, P.SLATE_2), SCARF_GREY, seed=913, hat_style="beanie", has_tool=False, slim=False, tall_offset=0.5
        )),
        ("passerby_a_sheet", _npc_cfg(
            "passerby_a", P.SLATE_1, P.SLATE_2, P.SLATE_0, (P.SLATE_0, P.SLATE_1, P.OUTLINE),
            (P.SLATE_2, P.SLATE_1, P.SLATE_3), SCARF_TAN, seed=927, hat_style="beanie", has_tool=False, slim=True, tall_offset=-0.5
        )),
        ("passerby_b_sheet", _npc_cfg(
            "passerby_b", PARKA, PARKA_HI, PARKA_D, (P.SLATE_0, P.SLATE_1, P.OUTLINE),
            (PARKA_D, P.OUTLINE, PARKA), SCARF_GREY, seed=941, hat_style="beanie", has_tool=False, slim=True, tall_offset=-1.0
        )),
        ("passerby_c_sheet", _npc_cfg(
            "passerby_c", COAT_B, COAT_B_HI, COAT_B_D, (P.SLATE_0, P.SLATE_1, P.OUTLINE),
            (P.CARD, P.CARD_D, P.CARD_HI), SCARF_RED, seed=955, hat_style="beanie", has_tool=False, slim=True, tall_offset=-0.5
        )),
        ("laolang_sheet", _npc_cfg(
            "laolang", PUFFER, PUFFER_HI, PUFFER_D, (P.SLATE_1, P.SLATE_2, P.SLATE_0),
            (P.WOOD_D, P.OUTLINE, P.WOOD), SCARF_TAN, seed=971, hat_style="beanie", has_tool=False, slim=True, tall_offset=-1.0
        )),
    ]

    for fname, cfg in specs:
        cw, ch = cfg["cell"]
        sheet = Canvas(cw * 8, ch * 8)
        for row in range(8):
            for col in range(8):
                fig = NpcHumanoid(cfg, row, col).render()
                sheet.blit(fig, col * cw, row * ch)
        out_path = os.path.join(WORLD_OUT, fname + ".png")
        sheet.img.save(out_path)
        print(f"Wrote {out_path} ({cw*8}x{ch*8})")


# ---------------------------------------------------------------------------
# 2. Seamless low-noise isometric ground tiles (64x32)
# ---------------------------------------------------------------------------

def _iter_diamond():
    for y in range(TILE_H):
        for x in TILE_ROWS[y]:
            yield x, y, tile_uv(x, y)


def _periodic_noise(u, v, seed, freq=2.0):
    """Smooth tileable-friendly low-frequency field on [0,1]x[0,1]."""
    # Use cosine/sine harmonics so opposite edges (u=0/1, v=0/1) match seamlessly!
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


def build_clean_ground_tiles():
    # Soft winter snow palette (zero harsh black pits!)
    SNOW_0 = (164, 174, 184, 255)
    SNOW_1 = (182, 192, 200, 255)
    SNOW_2 = (198, 206, 212, 255)
    SNOW_3 = (212, 219, 224, 255)

    for idx, name in enumerate(("tile_snow_a", "tile_snow_b", "tile_snow_c")):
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
        cv.img.save(os.path.join(WORLD_OUT, name + ".png"))
        print("Wrote", name)

    # Snow-dirt (trampled footpath / yard: gentle mud/ash tint, no dark blotches)
    DIRT_0 = (118, 114, 108, 255)
    DIRT_1 = (138, 134, 128, 255)
    DIRT_2 = (158, 158, 156, 255)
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
    cv.img.save(os.path.join(WORLD_OUT, "tile_snow_dirt.png"))
    print("Wrote tile_snow_dirt")

    # Road asphalt (calm cold wet asphalt, subtle wheel-wear & frost edges, no repeating stripes!)
    ASPH_0 = (48, 53, 59, 255)
    ASPH_1 = (58, 64, 71, 255)
    ASPH_2 = (70, 77, 85, 255)
    FROST = (124, 134, 144, 255)
    for idx, name in enumerate(("tile_road_a", "tile_road_b", "tile_road_c")):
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
            # Very subtle frost dust near a tiny corner on variant c
            if idx == 2 and n > 0.86 and bayer(x, y, seed, 4) < 0.35:
                c = FROST
            # Subtle hairline crack on variant c
            if idx == 2 and abs((u - 0.5) - (v - 0.5) * 0.6) < 0.018 and 0.25 < u < 0.75:
                c = (36, 40, 46, 255)
            cv.put(x, y, c)
        cv.img.save(os.path.join(WORLD_OUT, name + ".png"))
        print("Wrote", name)

    # Underpass concrete (clean poured concrete slabs, subtle seam, zero polka-dots!)
    CONC_0 = (76, 81, 86, 255)
    CONC_1 = (88, 94, 100, 255)
    CONC_2 = (102, 108, 114, 255)
    SEAM = (60, 64, 69, 255)
    for idx, name in enumerate(("tile_under_a", "tile_under_b")):
        cv = Canvas(TILE_W, TILE_H)
        seed = 401 + idx * 19
        for x, y, (u, v) in _iter_diamond():
            n = _periodic_noise(u, v, seed, freq=1.0)
            c = CONC_0 if n < 0.3 else (CONC_1 if n < 0.75 else CONC_2)
            if bayer(x, y, seed, 2) < 0.14:
                c = CONC_0 if c == CONC_1 else CONC_1
            # Subtle expansion joint along tile border
            if u < 0.04 or v < 0.04:
                c = SEAM if bayer(x, y, seed, 3) < 0.6 else CONC_0
            cv.put(x, y, c)
        cv.img.save(os.path.join(WORLD_OUT, name + ".png"))
        print("Wrote", name)

    # Frozen river ice (smooth pale slate-cyan ice with soft wind-blown snow streaks, NO circles!)
    ICE_0 = (102, 126, 140, 255)
    ICE_1 = (122, 148, 162, 255)
    ICE_2 = (146, 170, 182, 255)
    ICE_HI = (176, 196, 206, 255)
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
            c = ICE_HI if bayer(x, y, 5, 3) < 0.55 else ICE_2
        # Delicate frozen fracture line
        if abs(u * 0.8 - v + 0.12) < 0.015 and 0.18 < u < 0.82:
            c = ICE_HI
        cv.put(x, y, c)
    cv.img.save(os.path.join(WORLD_OUT, "tile_ice.png"))
    print("Wrote tile_ice")


# ---------------------------------------------------------------------------
# 3. Proper 2:1 isometric pixel props
# ---------------------------------------------------------------------------

def _iso_box(cv: Canvas, ox, oy, du, dv, h, top_c, left_c, right_c, outline_c=P.OUTLINE):
    """Draw a clean 2:1 isometric prism anchored at bottom-front corner (ox, oy)."""
    # Isometric basis: +u goes (+1, +0.5), +v goes (-1, +0.5), +z goes (0, -1)
    # Wait: bottom corner is at (u=du, v=dv), top-back is (0,0)
    def pt(u, v, z):
        x = ox + (u - v)
        y = oy - 0.5 * (u + v) - z
        return (x, y)

    # Top face
    top = [pt(0, 0, h), pt(du, 0, h), pt(du, dv, h), pt(0, dv, h)]
    # Left (SW-facing) face: u=0..du? Actually pt(0, dv) is left, pt(du, 0) is right, pt(0,0) is bottom-front!
    # Wait: with y = oy - 0.5*(u+v): u=0,v=0 is BOTTOM corner (closest to camera)!
    # u=du, v=0 is right-back; u=0, v=dv is left-back; u=du, v=dv is top-back.
    left_face = [pt(0, 0, 0), pt(0, dv, 0), pt(0, dv, h), pt(0, 0, h)]
    right_face = [pt(0, 0, 0), pt(du, 0, 0), pt(du, 0, h), pt(0, 0, h)]

    cv.fill_poly(left_face, left_c)
    cv.fill_poly(right_face, right_c)
    cv.fill_poly(top, top_c)
    if outline_c:
        cv.poly_outline(left_face, outline_c)
        cv.poly_outline(right_face, outline_c)
        cv.poly_outline(top, outline_c)


def build_iso_props():
    # 1) prop_rolling_shutter.png (64x80): 2:1 angled corrugated metal rolling door in steel frame
    cv = Canvas(64, 80)
    # Isometric slab oriented along south-facing wall (length along +u/+v)
    ox, oy = 32, 74
    _iso_box(cv, ox, oy, 22, 6, 48, P.SNOW_DIM, P.METAL_D, P.METAL)
    # Corrugated horizontal ribs along the right (front) face
    for z in range(4, 46, 4):
        for u in range(2, 21):
            x = int(round(ox + u))
            y = int(round(oy - 0.5 * u - z))
            cv.put(x, y, P.METAL_D if z % 8 == 0 else P.METAL_LT)
            if (u + z) % 11 == 0:
                cv.put(x, y + 1, P.RUST_D)
    # Padlock & handle near bottom center
    px, py = int(round(ox + 11)), int(round(oy - 5.5 - 8))
    for dy in range(-2, 3):
        for dx in range(-2, 3):
            cv.put(px + dx, py + dy, P.AMBER_D if abs(dx) < 2 else P.OUTLINE)
    cv.put(px, py - 2, P.METAL_HI)
    # Top hood housing
    _iso_box(cv, ox, oy - 48, 22, 7, 7, P.SNOW_MID, P.SLATE_1, P.SLATE_2)
    cv.img.save(os.path.join(WORLD_OUT, "prop_rolling_shutter.png"))
    print("Wrote prop_rolling_shutter")

    # 2) prop_glass_shards.png (64x36): delicate translucent pale-ice jagged splinters on ground
    cv = Canvas(64, 36)
    GLASS_HI = (220, 240, 248, 235)
    GLASS_MID = (156, 194, 212, 200)
    GLASS_D = (88, 120, 138, 190)
    shards = [
        [(20, 22), (25, 19), (27, 23)],
        [(30, 17), (36, 15), (34, 20)],
        [(38, 23), (44, 20), (42, 25)],
        [(26, 26), (32, 24), (30, 28)],
        [(35, 27), (39, 25), (38, 29)],
        [(16, 18), (20, 16), (19, 19)],
        [(43, 17), (47, 15), (46, 18)],
    ]
    for i, poly in enumerate(shards):
        cv.fill_poly(poly, GLASS_MID if i % 2 == 0 else GLASS_HI)
        cv.put(poly[0][0], poly[0][1], GLASS_D)
        cv.put(poly[1][0], poly[1][1], GLASS_HI)
    # Tiny micro-sparkles
    for (sx, sy) in [(23, 21), (33, 18), (40, 22), (29, 26), (37, 26), (22, 16), (45, 20)]:
        cv.put(sx, sy, GLASS_HI)
    cv.img.save(os.path.join(WORLD_OUT, "prop_glass_shards.png"))
    print("Wrote prop_glass_shards")

    # 3) prop_dead_tree.png (64x96): gnarled dark winter trunk + crooked branches + snow dusting
    cv = Canvas(64, 96)
    shadow_ellipse(cv, 32, 89, 14, 4.5, dens=0.45)
    # Trunk from bottom to fork
    trunk_pts = [(32, 88, 4.8), (31, 76, 4.0), (32, 62, 3.3), (33, 48, 2.7), (31, 36, 2.1)]
    for i in range(len(trunk_pts) - 1):
        x0, y0, r0 = trunk_pts[i]
        x1, y1, r1 = trunk_pts[i + 1]
        C.cap_screen(cv, (x0, y0), (x1, y1), r0, r1, (P.WOOD_D, P.WOOD, P.OUTLINE), seed=70 + i * 7)
    # Exposed roots
    for (rx, ry) in [(24, 90), (40, 89), (28, 92), (37, 91)]:
        C.cap_screen(cv, (32, 86), (rx, ry), 2.3, 1.0, (P.WOOD_D, P.WOOD, P.OUTLINE), seed=99)
    # Crooked winter branches
    branches = [
        ((32, 54), (20, 42), (12, 34), 2.1),
        ((20, 42), (16, 28), (11, 22), 1.3),
        ((33, 46), (45, 36), (53, 27), 2.0),
        ((45, 36), (49, 24), (54, 17), 1.2),
        ((31, 38), (24, 24), (19, 14), 1.6),
        ((31, 36), (37, 22), (42, 12), 1.5),
        ((24, 24), (29, 14), (31, 8), 1.0),
    ]
    for bi, (p0, p1, p2, rad) in enumerate(branches):
        C.cap_screen(cv, p0, p1, rad, rad * 0.65, (P.WOOD_D, P.WOOD, P.OUTLINE), seed=120 + bi * 5)
        C.cap_screen(cv, p1, p2, rad * 0.65, 0.7, (P.WOOD_D, P.WOOD, P.OUTLINE), seed=140 + bi * 5)
    add_outline(cv, P.OUTLINE, alpha_min=190)
    # Frost/snow on top edges of crooked branches
    for y in range(10, 86):
        for x in range(8, 56):
            if cv.get(x, y)[3] > 200 and cv.get(x, y - 1)[3] == 0 and rnd(x, y, 333) < 0.55:
                cv.put(x, y, P.SNOW_MID if bayer(x, y, 1, 2) < 0.6 else P.SNOW_DIM)
    cv.img.save(os.path.join(WORLD_OUT, "prop_dead_tree.png"))
    print("Wrote prop_dead_tree")

    # 4) prop_zone_signpost.png (48x72): weathered steel post + isometric angled street/zone plaque
    cv = Canvas(48, 72)
    shadow_ellipse(cv, 24, 67, 8, 2.8, dens=0.45)
    # Steel pole
    for y in range(20, 67):
        cv.put(23, y, P.METAL_LT)
        cv.put(24, y, P.METAL)
        cv.put(25, y, P.METAL_D)
    # Base flange
    for dx in range(-3, 4):
        cv.put(24 + dx, 66, P.SLATE_1)
        cv.put(24 + dx, 67, P.OUTLINE)
    # Isometric sign plate angled along 2:1 axis
    SIGN_BG = (52, 74, 96, 255)
    SIGN_HI = (78, 106, 132, 255)
    SIGN_RIM = (34, 46, 60, 255)
    plate = [(12, 26), (36, 14), (36, 26), (12, 38)]
    cv.fill_poly(plate, SIGN_BG)
    cv.poly_outline(plate, P.OUTLINE)
    # Inner white lettering line + rust smudge + snow cap
    for t in range(4, 20):
        px = 12 + t
        py = int(round(32 - t * 0.5))
        if t % 3 != 0:
            cv.put(px, py, P.SNOW_HI)
            cv.put(px, py - 1, SIGN_HI)
    for t in range(1, 23):
        px = 12 + t
        py = int(round(25 - t * 0.5))
        cv.put(px, py, P.SNOW_MID if t % 2 == 0 else P.SNOW_HI)
    add_outline(cv, P.OUTLINE, alpha_min=190)
    cv.img.save(os.path.join(WORLD_OUT, "prop_zone_signpost.png"))
    print("Wrote prop_zone_signpost")

    # 5) prop_tree_stump.png (48x44): isometric weathered split hardwood stump with rings & snow
    cv = Canvas(48, 44)
    shadow_ellipse(cv, 24, 38, 13, 4.5, dens=0.45)
    # Bark cylinder
    for y in range(20, 38):
        half_w = 9 + int((y - 20) * 0.16)
        for dx in range(-half_w, half_w + 1):
            x = 24 + dx
            c = P.WOOD_D if dx > 2 else (P.WOOD_HI if dx < -4 else P.WOOD)
            if (dx + y) % 5 == 0:
                c = P.OUTLINE if dx > 4 else P.WOOD_D
            cv.put(x, y, c)
    # Elliptical top cut surface with rings
    cv.fill_ellipse(24, 20, 9.2, 4.6, P.CARD)
    cv.ellipse_outline(24, 20, 9.2, 4.6, P.WOOD_D)
    cv.ellipse_outline(24, 20, 6.0, 3.0, P.WOOD)
    cv.ellipse_outline(24, 20, 3.0, 1.5, P.WOOD_D)
    # Snow cap on left half of stump top
    for dx in range(-8, 1):
        for dy in range(-4, 2):
            if (dx / 8.5) ** 2 + (dy / 4.2) ** 2 <= 1.0 and bayer(24 + dx, 20 + dy, 3, 2) < 0.72:
                cv.put(24 + dx, 20 + dy, P.SNOW_HI if dy < -1 else P.SNOW_MID)
    add_outline(cv, P.OUTLINE, alpha_min=190)
    cv.img.save(os.path.join(WORLD_OUT, "prop_tree_stump.png"))
    print("Wrote prop_tree_stump")

    # 6) prop_zoo_gate.png (64x84): isometric rusted iron zoo cage gate with vertical bars
    cv = Canvas(64, 84)
    ox, oy = 32, 78
    # Two stone/rust pillars + iron crossbars & vertical bars along 2:1 axis
    _iso_box(cv, ox, oy, 4, 4, 52, P.SNOW_DIM, P.SLATE_1, P.SLATE_2)
    _iso_box(cv, ox + 20, oy - 10, 4, 4, 52, P.SNOW_DIM, P.SLATE_1, P.SLATE_2)
    for u in range(4, 21, 3):
        bx = int(round(ox + u))
        by = int(round(oy - 0.5 * u))
        for z in range(2, 48):
            cv.put(bx, by - z, P.RUST_D if (z + u) % 7 == 0 else P.METAL_D)
            cv.put(bx + 1, by - z, P.METAL if z % 4 != 0 else P.RUST_HI)
    for z in (12, 28, 44):
        for u in range(3, 22):
            bx = int(round(ox + u))
            by = int(round(oy - 0.5 * u - z))
            cv.put(bx, by, P.OUTLINE)
            cv.put(bx, by - 1, P.METAL_LT)
    # Rusted padlock chain
    for dx in range(-2, 3):
        for dy in range(-2, 3):
            cv.put(ox + 11 + dx, oy - 24 + dy, P.AMBER_D if abs(dx) < 2 else P.OUTLINE)
    cv.img.save(os.path.join(WORLD_OUT, "prop_zoo_gate.png"))
    print("Wrote prop_zoo_gate")


# ---------------------------------------------------------------------------
# 4. Clean 9-slice UI buttons (64x40, border=8, zero dashes across center text)
# ---------------------------------------------------------------------------

def _make_clean_button(bg, bg_hi, bg_lo, rim_tl, rim_br, accent, alpha=255):
    w, h = 64, 40
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = img.load()

    INK = (14, 18, 24, alpha)
    bg_a = (*bg[:3], alpha)
    hi_a = (*bg_hi[:3], alpha)
    lo_a = (*bg_lo[:3], alpha)
    tl_a = (*rim_tl[:3], alpha)
    br_a = (*rim_br[:3], alpha)
    ac_a = (*accent[:3], alpha)

    for y in range(h):
        for x in range(w):
            # 1px chamfered corners
            if (x == 0 or x == w - 1) and (y == 0 or y == h - 1):
                continue
            if x == 0 or x == w - 1 or y == 0 or y == h - 1:
                px[x, y] = INK
            elif x == 1 or y == 1:
                px[x, y] = tl_a
            elif x == w - 2 or y == h - 2:
                px[x, y] = br_a
            elif y == 2 or y == 3:
                px[x, y] = hi_a
            elif y == h - 3 or y == h - 4:
                px[x, y] = lo_a
            elif x == 2 or x == w - 3:
                px[x, y] = lo_a
            else:
                # Calm, clean interior so text of any height (24px..48px) is 100% legible!
                px[x, y] = bg_a

    # Subtle 2px corner rivets strictly inside the 8px corner border
    for (rx, ry) in [(4, 4), (w - 5, 4), (4, h - 5), (w - 5, h - 5)]:
        px[rx, ry] = ac_a
    # Subtle top-left highlight glint inside border
    for x in range(3, 7):
        px[x, 1] = ac_a
    return img


def build_clean_ui_buttons():
    # Idle: calm cold steel
    _make_clean_button(
        bg=(34, 43, 53), bg_hi=(44, 55, 67), bg_lo=(26, 33, 41),
        rim_tl=(74, 88, 102), rim_br=(20, 26, 33), accent=(168, 122, 62),
    ).save(os.path.join(UI_OUT, "ui_button_idle.png"))

    # Hover: warm amber rim, subtly lifted slate interior
    _make_clean_button(
        bg=(44, 54, 64), bg_hi=(58, 66, 72), bg_lo=(32, 38, 46),
        rim_tl=(240, 172, 78), rim_br=(142, 92, 38), accent=(255, 206, 108),
    ).save(os.path.join(UI_OUT, "ui_button_hover.png"))

    # Pressed: recessed dark steel
    _make_clean_button(
        bg=(24, 31, 39), bg_hi=(20, 25, 32), bg_lo=(36, 44, 54),
        rim_tl=(18, 22, 28), rim_br=(90, 106, 122), accent=(180, 124, 52),
    ).save(os.path.join(UI_OUT, "ui_button_pressed.png"))

    # Disabled: muted low-contrast steel
    _make_clean_button(
        bg=(30, 36, 43), bg_hi=(34, 41, 48), bg_lo=(25, 30, 36),
        rim_tl=(52, 60, 68), rim_br=(22, 27, 32), accent=(72, 80, 88),
        alpha=185,
    ).save(os.path.join(UI_OUT, "ui_button_disabled.png"))

    # Selected: dedicated 9-slice selected row/button (replaces stretched ui_slot_selected!)
    _make_clean_button(
        bg=(56, 45, 30), bg_hi=(74, 58, 36), bg_lo=(42, 34, 22),
        rim_tl=(255, 197, 99), rim_br=(176, 114, 44), accent=(255, 220, 130),
    ).save(os.path.join(UI_OUT, "ui_button_selected.png"))

    print("Wrote 5 clean 9-slice UI button sprites (border=8)")


if __name__ == "__main__":
    build_npc_sheets()
    build_clean_ground_tiles()
    build_iso_props()
    build_clean_ui_buttons()
    print("Stage 1 art overhaul complete.")
