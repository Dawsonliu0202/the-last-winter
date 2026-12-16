# Tools/ArtGen/IsoUi — 灰港流浪手记 UI kit generators

Python + Pillow generators for the Iso UI kit that replaces the old flat programmatic UGUI.
No Unity is launched and no C# is touched. Output goes to `Assets/_Project/Art/Iso/UI/`
(111 RGBA PNGs + `manifest.json`), QA sheets stay next to these scripts.

## Regenerate

```powershell
python Tools/ArtGen/IsoUi/build_all.py
# optional: assets + manifest only, skip QA sheets
python Tools/ArtGen/IsoUi/build_all.py --no-preview
```

- Tested with **Python 3.14.0 + Pillow 12.0.0** on Windows. Only Pillow and the standard library are used.
- Fully deterministic: hand-placed pixels, hash noise indexed by coordinates (no random module, no timestamps).
- `build_all.py` ends with a verification pass: every required key, RGBA, dimensions, border fit and all 58
  `ConfigSource/items.json` ids must be present, otherwise it exits non-zero.

## Files

| file | role |
|---|---|
| `pixel_kit.py` | Shared toolkit: 15-colour core palette + documented derived tints, hard-edged pixel primitives (`poly`, `ellipse`, `line`, `outline`, 8-neighbour dilate), dither/noise helpers, pixel-font text masks (ark-pixel 12px, thresholded → no AA), manifest registry, RGBA save. |
| `gen_frames.py` | 9-slice kit: `ui_panel_dark`, `ui_panel_paper`, `ui_panel_inset`, `ui_tooltip`, `ui_keycap`, `ui_hud_plate`, `ui_bar_track`, `ui_button_idle/hover/pressed/disabled`, `ui_tab_idle/active`, `ui_divider`, plus `ui_bar_fill`, `ui_slot_idle/hover/selected`, `ui_corner_ornament`. |
| `gen_cursors.py` | `cursor_arrow.png`, `cursor_hand.png` (16×16, full 1px ink outline, hotspot top-left). |
| `gen_icons.py` | 27 HUD / function icons (32×32) + `icon_moodle_bg` (48×48). `ICON_SPECS` drives docs + preview ordering. |
| `gen_items.py` | 58 item icons `ico_<id>.png` (29 required `REQUIRED_IDS` + 29 extra `EXTRA_IDS`), with config-id coverage checked against `ConfigSource/items.json`. |
| `gen_portraits.py` | Layered 96×96 portraits: `portrait_hero` (masked protagonist) and `portrait_laozhou` (old scrap dealer). |
| `gen_logo_map.py` | Title lockup `logo_concrete_winter.png` (480×180), emblem `logo_mark.png` (64×64), aged map sheet `ui_map_paper.png` (640×400). |
| `gen_preview.py` | Builds `preview.png` (1760×2410 dark + paper contact sheet with tiled 9-slice composites), `qa_icons.png`, `qa_items_dark.png`, `qa_items_paper.png`, `qa_portraits.png`. |
| `build_all.py` | Orchestrator: collect → save → verify → manifest → QA sheets. |

## QA sheets

- **`preview.png`** (1760×2410) — the main contact sheet:
  1. Header: logo, palette, counts.
  2. `01 界面骨架 · INTERACTION KIT` — mock ledger window composed from tiled 9-slices (`ui_panel_dark`,
     buttons, tabs, inset, divider), paper note panel, inset list, tooltip, keycaps, slots (idle/hover/selected),
     stat bars with tinted fills, and a 1× native sprite parade.
  3. `02 旧纸与地图 · PAPER & MAP` — full map sheet, logo on paper, paper panel, HUD + item icons on paper,
     cursors at 4× and the emblem on paper.
  4. `03 HUD 图标与头像 · ICONS & PORTRAITS` — all 27 HUD icons at 2×, both portraits at 2× and 1×, emblem,
     moodle badge, cursors 4×, selected slots 2×.
  5. `04 物品图标 · ITEM ICONS` — all 58 item icons at 2×: required set (amber pip) on dark, extra ids on paper.
- `qa_icons.png` — HUD icons at 2×, half on dark, half on paper.
- `qa_items_dark.png` / `qa_items_paper.png` — all 58 item icons at 2× on each background.
- `qa_portraits.png` — both portraits at 4×.

The 9-slice mock-ups are built by **tiling the real centre and edge tiles** (`gen_preview.nine()`), so the QA
sheet doubles as a seamless-tiling check.

## Design conventions (enforced across generators)

- **Palette**: only the 15 core colours plus the derived tints defined in `pixel_kit.py` (materials such as leather,
  wood, skin, copper, rust, cold water). No random colours, no `ImageDraw` anti-aliasing.
- **Outlines**: icons, cursors and each portrait/emblem layer get a 1px `#10161d` outer ink line via
  `pixel_kit.outline()` (8-neighbour dilation on transparent pixels). Hover/active focus accents use `#ffbb5c`/`#ffe7a0`.
- **Light**: warm lamp from the top-left (highlight + amber dither), cool shadow bottom-right, steel shadows in
  blue-black. Dither is checker-based and local; no smooth gradients.
- **Texture**: 1–2 px scratches, chipped outlines, rivets with fire glint, amber stitches (2 on / 2 off or 2 on /
  3 off), snow caps with `#dbe5e8` + `#a9c6d2` underside.
- **9-slice centres**: grain uses coordinate-wrapped hash (`period` 16/8/6/4), so centre tiles are periodic. All
  ornament stays inside the border; nothing important is cut by the stretch region. Borders match
  `manifest.borderOrder = [left, bottom, right, top]`.
- **Portraits**: painted in layers on separate canvases (axe → coat → scarf/collar → hood/face → mask/cap →
  weather); each layer is outlined before compositing so the silhouette stays crisp. The bust is cut flush at
  y=95; the cold-steel medallion backdrop has transparent corners.
- **Logo**: Chinese title rendered with the ark-pixel 12px zh font at 6×, base outline dilated before upscaling,
  final fill built per-pixel (brushed steel gradient, snow caps on the top edge of every glyph column, polish
  scratches, deep shadow). English at 2× with 2px tracking; tagline at 2× in amber. The red seal is a separate
  worn stamp rotated with NEAREST resampling and carved characters in paper colour.
- **Text**: all preview text uses `pixel_kit.text_mask`/`draw_text` (thresholded font bitmap, no AA) with the
  bundled ark-pixel font.

## Manifest schema (`Assets/_Project/Art/Iso/UI/manifest.json`)

Top level: `kit`, `version`, `task`, `logicalCanvas`, `pixelPolicy`, `palette` (core), `derivedTints`,
`borderOrder`, `unityImport`, `usageNotes`, `migrationHints`, `summary`, `groups`, `qa`, `assets`.

Each entry in `assets`:

```json
{
  "key": "ui_button_hover",
  "path": "ui_button_hover.png",
  "category": "button",
  "type": "9slice",
  "width": 64, "height": 40,
  "dimensions": {"width": 64, "height": 40},
  "nineSlice": true,
  "border": [12, 12, 12, 12],
  "borderOrder": ["left", "bottom", "right", "top"],
  "tileableCenter": true,
  "centerPeriod": 8,
  "stateGroup": "button",
  "notes": "…"
}
```

- `type`: `9slice` | `sprite` | `icon` | `itemIcon` | `portrait` | `logo` | `map` | `cursor`.
- `border` is `null` for non-sliced sprites. `ui_divider` carries a horizontal border `[16,0,16,0]`.
- `groups` contains ready-made key lists: `nineSlice`, `frames`, `buttons`, `tabs`, `slots`, `bars`, `ornaments`,
  `hudIcons`, `itemIcons`, `requiredItemIds`, `extraItemIds`, `portraits`, `logo`, `map`, `cursors`.
- `migrationHints` maps old `ui_*` icon names used by the old UGUI code onto new keys; item icons keep the old
  `ico_<id>.png` names (new folder). No C# was changed by this task.

## Scope / constraints

- Writes only inside `Assets/_Project/Art/Iso/UI/` and `Tools/ArtGen/IsoUi/`.
- No Unity execution, no C# edits, old `Assets/Resources/Icons/` left untouched.
- All art is original and generated from code in this folder; the bundled ark-pixel font is only used for
  UI text/logo glyphs (OFL, see `Tools/Fonts/ark-12-proportional/OFL.txt`).
