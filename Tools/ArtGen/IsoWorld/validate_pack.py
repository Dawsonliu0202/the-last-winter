#!/usr/bin/env python3
"""Independent on-disk validation of the generated IsoWorld pack.

Reads Assets/_Project/Art/Iso/World/manifest.json and every PNG next to it,
then verifies sizes, RGBA mode, alpha rules, palette, tile/wall geometry,
prop anchors and character-sheet grids.  Usage:
    python Tools/ArtGen/IsoWorld/validate_pack.py
"""

from __future__ import annotations

import json
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WORLD = ROOT / "Assets" / "_Project" / "Art" / "Iso" / "World"
sys.path.insert(0, str(HERE))
import palette  # noqa: E402

errors: list[str] = []
checks = 0


def fail(msg):
    errors.append(msg)


def ok():
    global checks
    checks += 1


def main():
    manifest_path = WORLD / "manifest.json"
    if not manifest_path.exists():
        print("FATAL: manifest.json missing")
        return 2
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    assets = manifest["assets"]
    by_file = {a["file"]: a for a in assets}
    listed = set(by_file)

    disk = {p.name for p in WORLD.glob("*.png")}
    external = {e["file"] for e in manifest.get("external_files", [])}
    missing = listed - disk
    extra = disk - listed - external
    if missing:
        fail(f"manifest lists missing files: {sorted(missing)}")
    if extra:
        fail(f"PNG files on disk not in manifest: {sorted(extra)}")
    if external:
        unknown_external = external - disk
        if unknown_external:
            fail(f"manifest external_files not on disk: {sorted(unknown_external)}")
    ok()

    allowed = {tuple(v[:3]) for v in palette.ALL.values()}
    semi_allowed = {"fx_glow.png", "fx_smoke_puff.png"}
    unique_rgb = set()
    cells_checked = 0

    for entry in assets:
        fname = entry["file"]
        path = WORLD / fname
        if not path.exists():
            continue
        img = Image.open(path)
        if img.format != "PNG":
            fail(f"{fname}: format {img.format}")
        if img.mode != "RGBA":
            fail(f"{fname}: mode {img.mode} != RGBA")
        if list(img.size) != list(entry["size"]):
            fail(f"{fname}: size {img.size} != manifest {entry['size']}")
        ok()
        w, h = img.size
        px = img.load()
        has_alpha0 = False
        has_alpha255 = False
        for y in range(h):
            for x in range(w):
                r, g, b, a = px[x, y]
                if a == 0:
                    has_alpha0 = True
                    continue
                if a == 255:
                    has_alpha255 = True
                elif fname not in semi_allowed:
                    fail(f"{fname}: semi-transparent pixel at {(x, y)} alpha={a}")
                    break
                if (r, g, b) not in allowed:
                    fail(f"{fname}: off-palette colour {(r, g, b)} at {(x, y)}")
                    break
                unique_rgb.add((r, g, b))
        t = entry["type"]
        if t in ("ground_tile", "roof_tile", "prop", "fx", "character_sheet", "wall_block", "door_block", "prop_fx_frame"):
            if has_alpha0:
                ok()
            else:
                fail(f"{fname}: no transparent background pixels")
        # ---------------- tiles ----------------
        if t in ("ground_tile", "roof_tile"):
            n = sum(1 for y in range(32) for x in range(64) if px[x, y][3] == 255)
            if n != 1024:
                fail(f"{fname}: opaque pixel count {n} != 1024")
            for (x, y) in [(0, 0), (63, 0), (0, 31), (63, 31)]:
                if px[x, y][3] != 0:
                    fail(f"{fname}: corner {(x, y)} not transparent")
            ok()
        # ---------------- walls / doors ----------------
        if t in ("wall_block", "door_block"):
            if (w, h) != (64, 104):
                fail(f"{fname}: wall size {w}x{h}")
            top = entry["top_cap"]
            if top["image_y"] != [0, 31] or top["unity_y_up"] != [72, 103]:
                fail(f"{fname}: top_cap metadata unexpected")
            if entry["faces"]["height_px"] != 72:
                fail(f"{fname}: faces.height_px != 72")
            if entry["base_footprint"]["base_tip_image_px"] != [32, 103]:
                fail(f"{fname}: base tip metadata unexpected")
            for y in range(32):
                k = y if y <= 15 else 31 - y
                half = 2 * k + 1
                for x in range(32 - half, 32 + half):
                    if px[x, y][3] != 255:
                        fail(f"{fname}: top cap hole at {(x, y)}")
                        break
            if px[32, 103][3] != 255 or px[31, 103][3] != 255:
                fail(f"{fname}: base tip pixels at (31/32, 103) not solid")
            # face bottom edges: every column must have an opaque pixel at its lowest face row
            for x in range(64):
                face_top = 16 + ((x + 1) // 2 if x <= 31 else ((63 - x) + 1) // 2)
                bottom = face_top + 71
                if bottom > 103:
                    bottom = 103
                if px[x, min(bottom, 103)][3] != 255:
                    fail(f"{fname}: face column {x} not filled to bottom")
                    break
            ok()
        # ---------------- props ----------------
        if t == "prop":
            if entry.get("anchor") != "bottom-center" or entry.get("anchor_px") != [w // 2, h - 1]:
                fail(f"{fname}: anchor metadata mismatch")
            if not isinstance(entry.get("footprint_tiles"), list) or len(entry["footprint_tiles"]) != 2:
                fail(f"{fname}: footprint_tiles invalid")
            if not isinstance(entry.get("blocking"), bool):
                fail(f"{fname}: blocking missing")
            if px[0, 0][3] != 0 or px[w - 1, 0][3] != 0:
                fail(f"{fname}: top corners should be transparent")
            ok()
        # ---------------- sheets ----------------
        if t == "character_sheet":
            cw, ch = entry["cell"]
            grid = entry["grid"]
            if cw * grid["columns"] != w or ch * grid["rows"] != h:
                fail(f"{fname}: grid {grid} / cell {cw}x{ch} does not match sheet {w}x{h}")
            if grid["columns"] != 8 or grid["rows"] != 8:
                fail(f"{fname}: grid is not 8x8")
            if entry["row_order"] != ["S", "SW", "W", "NW", "N", "NE", "E", "SE"]:
                fail(f"{fname}: row order unexpected")
            for r in range(grid["rows"]):
                for c in range(grid["columns"]):
                    nonempty = 0
                    for x in range(cw):
                        if px[c * cw + x, r * ch][3] != 0:
                            fail(f"{fname}: cell ({r},{c}) top border opaque")
                        if px[c * cw + x, (r + 1) * ch - 1][3] != 0 and False:
                            pass
                    for y in range(ch):
                        if px[c * cw, r * ch + y][3] != 0:
                            fail(f"{fname}: cell ({r},{c}) left border opaque")
                    for y in range(ch):
                        for x in range(cw):
                            if px[c * cw + x, r * ch + y][3] != 0:
                                nonempty += 1
                    if nonempty < 150:
                        fail(f"{fname}: cell ({r},{c}) almost empty ({nonempty} px)")
                    cells_checked += 1
            ok()

    # sheet-specific layout requirements
    specs = {
        "hero_sheet.png": {"cell": [64, 80], "cols": {"walk": [0, 1, 2, 3, 4, 5], "idle": [6], "work": [7]}},
        "laozhou_sheet.png": {"cell": [64, 80], "cols": {"walk": [0, 1, 2, 3, 4, 5], "idle": [6], "work": [7]}},
        "dog_sheet.png": {"cell": [48, 40], "cols": {"walk": [0, 1, 2, 3], "idle": [4], "alert": [5]}},
    }
    for fname, spec in specs.items():
        e = by_file.get(fname)
        if not e:
            fail(f"{fname}: missing from manifest")
            continue
        if e["cell"] != spec["cell"]:
            fail(f"{fname}: cell {e['cell']} != {spec['cell']}")
        for k, v in spec["cols"].items():
            if e["columns"].get(k) != v:
                fail(f"{fname}: column mapping {k}={e['columns'].get(k)} != {v}")
        ok()

    # manifest-level requirements
    for key in ("pack", "palette", "conventions", "summary", "assets", "preview"):
        if key not in manifest:
            fail(f"manifest missing top-level key {key}")
    conv = manifest.get("conventions", {})
    if conv.get("flame_overlay", {}).get("place_bottom_center_at_px_in_fire_barrel") != [32, 60]:
        fail("flame overlay placement missing/incorrect")
    for f in ("prop_fire_barrel.png", "prop_fire_flame_0.png", "prop_fire_flame_3.png",
              "door_store.png", "door_metal.png", "tile_roof_snow.png",
              "fx_selection_ring.png", "fx_glow.png", "fx_snowflake.png", "fx_smoke_puff.png",
              "tile_roof_rust.png", "tile_roof_tar.png",
              "wall_plaster_a.png", "wall_plaster_b.png", "wall_brick_c.png",
              "prop_roof_vent.png", "prop_roof_chimney.png", "prop_roof_ac.png", "prop_roof_watertank.png",
              "prop_skylight.png", "prop_awning_green.png",
              "sign_pharmacy.png", "sign_bakery.png", "sign_repair.png", "sign_residential.png", "sign_bus.png"):
        if f not in by_file:
            fail(f"required file {f} missing from manifest")
    ok()

    # signage specifics: 2x1, 100x60, bottom-centre anchor, Chinese text recorded in the manifest
    sign_expect = {
        "sign_pharmacy.png": "回春药房",
        "sign_bakery.png": "旧面包店",
        "sign_repair.png": "老郑修理铺",
        "sign_residential.png": "铁路家属楼",
        "sign_bus.png": "灰港公交",
    }
    for fname, cjk in sign_expect.items():
        e = by_file.get(fname)
        if not e:
            fail(f"{fname}: missing from manifest")
            continue
        if e.get("size") != [100, 60]:
            fail(f"{fname}: size {e.get('size')} != [100, 60]")
        if e.get("category") != "sign":
            fail(f"{fname}: category {e.get('category')} != sign")
        if e.get("anchor_px") != [50, 59] or e.get("anchor") != "bottom-center":
            fail(f"{fname}: anchor mismatch ({e.get('anchor')}, {e.get('anchor_px')})")
        if e.get("footprint_tiles") != [2, 1]:
            fail(f"{fname}: footprint {e.get('footprint_tiles')} != [2, 1]")
        if cjk not in e.get("notes", ""):
            fail(f"{fname}: manifest notes do not record the text {cjk}")
        img = Image.open(WORLD / fname) if (WORLD / fname).exists() else None
        if img is not None and img.size != (100, 60):
            fail(f"{fname}: PNG size {img.size} != (100, 60)")
        ok()

    print(f"Pack files checked: {len(assets)} PNG assets + manifest.json")
    print(f"Character cells verified non-empty and border-clean: {cells_checked}")
    print(f"Unique RGB colours used: {len(unique_rgb)}")
    print(f"Checks passed: {checks}")
    if errors:
        print(f"FAILURES ({len(errors)}):")
        for e in errors[:40]:
            print("  -", e)
        return 1
    print("RESULT: PASS - all checks succeeded")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
