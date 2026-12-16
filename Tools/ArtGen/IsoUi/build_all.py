#!/usr/bin/env python3
"""build_all.py — regenerate the whole 灰港流浪手记 / Grayport Wanderer's Ledger Iso UI kit.

Usage:
    python Tools/ArtGen/IsoUi/build_all.py

Outputs:
    Assets/_Project/Art/Iso/UI/*.png + manifest.json     (all sprites and the manifest)
    Tools/ArtGen/IsoUi/preview.png + qa_*.png            (QA contact sheets)

Deterministic: the same Python + Pillow versions always produce identical pixels.
No Unity, no C# and nothing outside the two task-2 directories is touched.
"""

from __future__ import annotations

import json
import sys
from collections import Counter
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

import pixel_kit as pk  # noqa: E402

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")

import gen_frames  # noqa: E402
import gen_cursors  # noqa: E402
import gen_icons  # noqa: E402
import gen_items  # noqa: E402
import gen_portraits  # noqa: E402
import gen_logo_map  # noqa: E402

GENERATORS = [gen_frames, gen_cursors, gen_icons, gen_items, gen_portraits, gen_logo_map]

REQUIRED_KEYS = [
    # A. 9-slice + kit
    "ui_panel_dark", "ui_panel_paper", "ui_panel_inset", "ui_button_idle", "ui_button_hover", "ui_button_pressed",
    "ui_button_disabled", "ui_tab_idle", "ui_tab_active", "ui_slot_idle", "ui_slot_hover", "ui_slot_selected",
    "ui_tooltip", "ui_keycap", "ui_bar_track", "ui_bar_fill", "ui_divider", "ui_corner_ornament", "ui_hud_plate",
    # B. cursors
    "cursor_arrow", "cursor_hand",
    # C. HUD icons
    "icon_health", "icon_hunger", "icon_cold", "icon_temp", "icon_sanity", "icon_stamina", "icon_clock",
    "icon_weather_snow", "icon_weather_rain", "icon_location", "icon_bag", "icon_map", "icon_journal", "icon_gear",
    "icon_axe", "icon_mask", "icon_light", "icon_search", "icon_fire", "icon_sleep", "icon_door", "icon_close",
    "icon_coin", "icon_arrow_right", "icon_check", "icon_moodle_bg", "icon_moon",
    # D. required item icons
    "ico_fuel_twig", "ico_fuel_cardboard", "ico_fuel_stump_log", "ico_mat_newspaper", "ico_food_steamed_bun",
    "ico_food_water", "ico_food_bakery_bread", "ico_food_canned_spam", "ico_food_warm_bread",
    "ico_food_convenience_ramen", "ico_food_hot_spam", "ico_food_boiled_water", "ico_food_raw_noodles",
    "ico_food_cheap_liquor", "ico_tool_fire_axe", "ico_tool_lighter", "ico_tool_flashlight", "ico_tool_wire_hook",
    "ico_tool_radio", "ico_med_gauze", "ico_med_vaseline", "ico_mat_wire", "ico_mat_cloth", "ico_mat_wood_plank",
    "ico_scrap_plastic_bottle", "ico_scrap_tin_can", "ico_scrap_iron", "ico_scrap_copper_wire", "ico_mat_old_quilt",
    # E. portraits
    "portrait_hero", "portrait_laozhou",
    # F. logo
    "logo_concrete_winter", "logo_mark",
    # G. map
    "ui_map_paper",
]

USAGE_NOTES = {
    "canvas": "Designed for the 960x540 logical UI canvas (16:9). Render sprites at integer scale for crisp pixels.",
    "renderMode": "All PNGs are RGBA, hard-edged pixel art with no anti-aliasing. Import with Filter Mode = Point, "
                  "Compression = None, Generate Mip Maps = off. Use Point sampling for UI and world sprites alike.",
    "nineSlice": "'border' in this manifest is [left, bottom, right, top] in pixels and maps 1:1 to Unity's Sprite "
                 "Editor Borders (L, B, R, T). All ornaments/rivets/stitches live inside the border; centres use "
                 "periodic grain (period noted per asset) so they tile or stretch cleanly. On a UGUI Image use "
                 "Type = Sliced (stretch) or Type = Tiled (repeating centre). ui_divider is the only anisotropic "
                 "border: [16,0,16,0] (horizontal slicing only).",
    "text": "Use the bundled ark-pixel 12px font at integer multiples (12 px / 24 px). Snow #dbe5e8 on dark steel, "
            "Ink #241f18 on paper, Fire #ffe7a0 for hover labels. A 1px ink shadow keeps labels legible over art.",
    "buttons": "Swap idle/hover/pressed/disabled sprites. Optionally move the label 1px down when pressed. The "
               "disabled sprite already carries baked alpha (~0.63) - do not tint it again.",
    "tabs": "Tabs have an open bottom edge (last 4 rows blend into the plate); place the tab bottom flush with the "
            "panel top edge. Active tab = amber-lit bindings + glowing seam.",
    "slots": "Slots are fixed 48x48 cells (not 9-sliced). Draw the 32x32 item icon at (8,8); put the stack count "
             "bottom-right in Snow with a 1px ink outline. Selected is intentionally loud (amber rings + fire "
             "corner brackets) so it reads at 1x.",
    "bars": "Draw ui_bar_track as a 9-slice (border 4) and ui_bar_fill inside with 4px left/right and 2px top/bottom "
            "padding. Tint ui_bar_fill through Image.color - its pixels are neutral grey/white with subtle shading.",
    "hudIcons": "32x32 transparent icons with a 1px #10161d outline. Draw at native 32x32 or integer multiples. "
                "icon_moodle_bg is a 48x48 riveted badge with an empty dark centre for a 32x32 icon at (8,8).",
    "itemIcons": "ico_<id>.png exists for every id in ConfigSource/items.json (58 total). The required vertical-slice "
                 "set is listed in groups.requiredItemIds; the remaining ids are covered as extras.",
    "portraits": "96x96 chest-up busts painted on a cold-steel medallion backdrop with transparent corners; the "
                 "bottom edge is flush (bust crop). Frame them at 96x96 or larger integer scale.",
    "logo": "logo_concrete_winter.png is a 480x180 transparent lockup for the dark title screen (also legible on "
            "paper). logo_mark.png is the 64x64 emblem badge (window/taskbar icon, loading mark).",
    "map": "ui_map_paper.png is 640x400. Pre-drawn corner furniture: 灰港 cartouche (top-left), red 冬 seal "
           "(top-right), compass rose (bottom-right), scale bar and hand-ruled border with ticks. Keep runtime "
           "map drawing inside x=120..540, y=76..344; fold creases cross it at x=213/427 and y=200.",
    "cursors": "cursor_arrow.png and cursor_hand.png are 16x16 RGBA with a full 1px ink outline. Hotspot is top-left "
               "(0,0) as requested; precise inner tip pixels are noted per asset. Import as Cursor with Cursor Mode "
               "= Force Software.",
    "tinting": "ui_bar_fill and neutral steel icons may be tinted via Image.color for states. Do not tint the paper, "
               "red seal or amber stitch elements.",
}

UNITY_IMPORT = {
    "textureType": "Sprite (2D and UI)",
    "spriteMode": "Single",
    "pixelsPerUnit": 1,
    "pixelsPerUnitNote": "The project's Iso importer (IsoArtImportSettings.cs) imports every UI sprite at "
                         "1 px = 1 unit; CanvasScaler reference resolution stays 960x540. A classic Canvas setup "
                         "at 32/100 PPU also works - only the border and Point filter matter for 9-slicing.",
    "filterMode": "Point (no filter)",
    "compression": "None",
    "generateMipMaps": False,
    "sRGB": True,
    "maxSize": 2048,
    "borders": "Copy border [left,bottom,right,top] from manifest.json into Sprite Editor > Borders (L,B,R,T). "
               "Note ui_divider is anisotropic [16,0,16,0]; importers that only support a uniform border should "
               "either set X=16/Y=0/Z=16/W=0 or draw ui_divider as a Simple sprite (64px wide, compact).",
    "canvasScaler": "Reference resolution 960x540. Use Constant Pixel Size or Scale With Screen Size "
                    "(Match 0.5) with integer camera/UI scaling for pixel-perfect output.",
    "meshType": "Full Rect (required for 9-slice stretch/tile without clipping).",
}

MIGRATION_HINTS = {
    "oldAssetDir": "Assets/Resources/Icons (old flat programmatic-style icons; left untouched)",
    "newAssetDir": "Assets/_Project/Art/Iso/UI",
    "oldNameToNewKey": {
        "ui_health": "icon_health", "ui_hunger": "icon_hunger", "ui_temp": "icon_temp", "ui_sanity": "icon_sanity",
        "ui_cash": "icon_coin", "ui_journal": "icon_journal", "ui_bag": "icon_bag", "ui_axe": "icon_axe",
        "ui_light": "icon_light", "ui_mask_on": "icon_mask", "ui_mask_off": "icon_mask", "ui_build": "icon_gear",
        "ui_hero_portrait": "portrait_hero",
    },
    "note": "New item icons keep the old ico_<id>.png filenames, so item lookup can point at this folder directly. "
            "Old HUD ids above map onto new icon_* keys. No C# was modified by this art task.",
}


def collect_assets() -> dict[str, Image.Image]:
    """Run every generator and gather key -> RGBA image.  Also fills the manifest registry."""
    pk.MANIFEST["assets"].clear()
    assets: dict[str, Image.Image] = {}
    for mod in GENERATORS:
        produced = mod.build()
        assets.update(produced)
    return assets


def _check_required(assets):
    missing = [k for k in REQUIRED_KEYS if k not in assets]
    return missing


def save_all(assets):
    for key, img in assets.items():
        if img.mode != "RGBA":
            img = img.convert("RGBA")
        pk.save(img, f"{key}.png")


def verify(assets, errors):
    manifest = pk.MANIFEST
    entries = {e["key"]: e for e in manifest["assets"]}
    # every asset in the dictionary must be registered and saved
    for key, img in assets.items():
        if key not in entries:
            errors.append(f"asset '{key}' produced but not registered in manifest")
            continue
        e = entries[key]
        path = pk.UI_DIR / e["path"]
        if not path.exists():
            errors.append(f"missing file {e['path']}")
            continue
        saved = Image.open(path)
        if saved.mode != "RGBA":
            errors.append(f"{e['path']} is {saved.mode}, expected RGBA")
        if saved.size != (e["width"], e["height"]):
            errors.append(f"{e['path']} saved {saved.size}, manifest says {(e['width'], e['height'])}")
        if saved.size != img.size:
            errors.append(f"{e['path']} saved size differs from generated image")
        b = e.get("border")
        if b is not None:
            l, bo, r, t = b
            if l + r >= e["width"] or t + bo >= e["height"]:
                errors.append(f"{e['path']} border {b} does not fit inside {saved.size}")
    # required deliverables
    for k in REQUIRED_KEYS:
        if k not in assets:
            errors.append(f"REQUIRED asset missing: {k}")
    # counts
    expected_icons = 27
    icons = [k for k in assets if k.startswith("icon_")]
    if len(icons) != expected_icons:
        errors.append(f"expected {expected_icons} HUD icons, found {len(icons)}")
    # item coverage against ConfigSource
    cfg_ids = gen_items.load_config_ids()
    for item_id in cfg_ids:
        if f"ico_{item_id}" not in assets:
            errors.append(f"item icon missing for config id {item_id}")
    if len(assets) != len(entries):
        errors.append(f"manifest has {len(entries)} entries but {len(assets)} assets were produced")


def write_manifest(assets):
    manifest = pk.MANIFEST
    entries = manifest["assets"]
    manifest["version"] = "1.0.0"
    manifest["title"] = "灰港流浪手记 — Grayport Wanderer's Ledger — Iso UI Kit"
    manifest["task"] = "task-2: replace flat programmatic UGUI with an original pixel-art UI kit"
    manifest["logicalCanvas"] = {"width": 960, "height": 540}
    manifest["sourceOfTruth"] = "Assets/_Project/Art/Iso/UI"
    manifest["generator"] = "Tools/ArtGen/IsoUi/build_all.py (Python + Pillow; no Unity, no C# changes)"
    manifest["pixelPolicy"] = ("1:1 pixel art. RGBA PNG. Hard pixel edges only - no anti-aliasing, no smooth gradients. "
                               "Transparent background where appropriate. 1px #10161d ink outlines on icons/cursors. "
                               "Semi-transparent pixels exist only in ui_button_disabled (faded state) and "
                               "ui_hud_plate (subtle HUD strip).")
    manifest["palette"] = pk.CORE_PALETTE
    manifest["derivedTints"] = ("Derived material tints (leather, wood, skin, copper, cold water, patina) are mixes / "
                                "neighbours of the 15 core colours and are defined in Tools/ArtGen/IsoUi/pixel_kit.py.")
    manifest["borderOrder"] = ["left", "bottom", "right", "top"]
    manifest["unityImport"] = UNITY_IMPORT
    manifest["usageNotes"] = USAGE_NOTES
    manifest["migrationHints"] = MIGRATION_HINTS
    # summary + groups
    by_cat = Counter(e["category"] for e in entries)
    by_type = Counter(e["type"] for e in entries)
    manifest["summary"] = {
        "totalAssets": len(entries),
        "byCategory": dict(by_cat),
        "byType": dict(by_type),
        "nineSliceCount": sum(1 for e in entries if e.get("nineSlice")),
        "hudIconCount": len([e for e in entries if e["type"] == "icon"]),
        "itemIconCount": len([e for e in entries if e["type"] == "itemIcon"]),
        "portraitCount": len([e for e in entries if e["type"] == "portrait"]),
        "cursorCount": len([e for e in entries if e["type"] == "cursor"]),
        "requiredItemCount": len(gen_items.REQUIRED_IDS),
        "extraItemCount": len(gen_items.EXTRA_IDS),
    }
    keys = [e["key"] for e in entries]
    manifest["groups"] = {
        "nineSlice": [e["key"] for e in entries if e.get("nineSlice")],
        "frames": [e["key"] for e in entries if e["category"] == "frame"],
        "buttons": [e["key"] for e in entries if e["category"] == "button"],
        "tabs": [e["key"] for e in entries if e["category"] == "tab"],
        "slots": [e["key"] for e in entries if e["category"] == "slot"],
        "bars": [e["key"] for e in entries if e["category"] == "bar"],
        "ornaments": [e["key"] for e in entries if e["category"] == "ornament"],
        "hudIcons": [e["key"] for e in entries if e["type"] == "icon"],
        "itemIcons": [e["key"] for e in entries if e["type"] == "itemIcon"],
        "requiredItemIds": list(gen_items.REQUIRED_IDS),
        "extraItemIds": list(gen_items.EXTRA_IDS),
        "portraits": [e["key"] for e in entries if e["type"] == "portrait"],
        "logo": [e["key"] for e in entries if e["type"] == "logo"],
        "map": [e["key"] for e in entries if e["type"] == "map"],
        "cursors": [e["key"] for e in entries if e["type"] == "cursor"],
    }
    manifest["qa"] = {
        "contactSheet": "Tools/ArtGen/IsoUi/preview.png",
        "extraSheets": ["qa_icons.png", "qa_items_dark.png", "qa_items_paper.png", "qa_portraits.png"],
        "generatorScripts": ["pixel_kit.py", "gen_frames.py", "gen_cursors.py", "gen_icons.py", "gen_items.py",
                             "gen_portraits.py", "gen_logo_map.py", "gen_preview.py", "build_all.py"],
    }
    target = pk.UI_DIR / "manifest.json"
    target.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    return target


def main(argv=None):
    argv = sys.argv[1:] if argv is None else argv
    skip_preview = "--no-preview" in argv

    pk.UI_DIR.mkdir(parents=True, exist_ok=True)
    assets = collect_assets()
    errors: list[str] = []
    save_all(assets)
    verify(assets, errors)
    manifest_path = write_manifest(assets)

    # QA sheets
    if not skip_preview:
        try:
            import gen_preview
            outs = gen_preview.build(assets)
            print("QA sheets:", ", ".join(f"{k} {v.size[0]}x{v.size[1]}" for k, v in outs.items()))
        except Exception as exc:  # keep asset generation usable even if the preview fails
            errors.append(f"preview generation failed: {exc!r}")
            import traceback
            traceback.print_exc()

    manifest = pk.MANIFEST
    print(f"Saved {len(assets)} PNG assets to {pk.UI_DIR}")
    print("Manifest:", manifest_path)
    print("Summary:", json.dumps(manifest["summary"], ensure_ascii=False))
    if errors:
        print("\nVERIFY ERRORS:")
        for e in errors:
            print(" -", e)
        return 1
    print("VERIFY OK: all required keys present, sizes/RGBA/borders valid, item coverage complete.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
