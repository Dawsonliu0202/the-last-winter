#!/usr/bin/env python3
"""Concrete Winter - isometric world pixel-art pack generator.

Run from anywhere:
    python Tools/ArtGen/IsoWorld/generate_iso_world.py

Outputs (source of truth = this folder):
    Assets/_Project/Art/Iso/World/*.png      generated sprites + manifest.json
    Tools/ArtGen/IsoWorld/preview.png        contact sheet (dark + snow backgrounds)
    Tools/ArtGen/IsoWorld/manifest_check.txt self-check report

Everything is original procedural pixel art drawn at 1:1 with a hard-edged
toolkit (no external artwork, no anti-aliasing, no smooth gradients on world
sprites).  Palette anchors: #10161d night, #1c2732/#2b3a47/#42535f slate,
#aebbc6/#dbe5e8/#f4f6f2 snow, #6e3e2c rust, #b23d2b red, #e08a2e/#ffbb5c amber,
#ffe7a0 fire, #394a35 coat green.
"""

from __future__ import annotations

import json
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WORLD_DIR = ROOT / "Assets" / "_Project" / "Art" / "Iso" / "World"
PREVIEW_PATH = HERE / "preview.png"
CHECK_PATH = HERE / "manifest_check.txt"

sys.path.insert(0, str(HERE))

import palette  # noqa: E402
from tiles import TILE_FUNCS  # noqa: E402
from walls import WALL_FUNCS  # noqa: E402
import ground_clean  # noqa: E402,F401  (re-registers the calm Stage 1 ground tiles)
import props  # noqa: E402,F401  (registers interior props)
import props_b  # noqa: E402,F401  (registers street props, flames, FX)
import props_c  # noqa: E402,F401  (registers rooftop / storefront variety props)
import signs  # noqa: E402,F401  (registers the five Chinese shop/landmark signs)
import facades  # noqa: E402,F401  (base/detail/fascia/interior walls + roof variants)
try:
    import props_fix  # noqa: E402,F401  (rebuilt flat-placeholder props: ATM / bin / arch / wheel)
except ImportError:  # the pack must stay buildable while the rebuild lands
    props_fix = None
from propkit import PROP_FUNCS  # noqa: E402
import characters as CH  # noqa: E402


def as_image(obj):
    if isinstance(obj, Image.Image):
        return obj
    return obj.img


# --------------------------------------------------------------------------- #
#  asset ordering + metadata
# --------------------------------------------------------------------------- #
TILE_ORDER = [
    "tile_road_a", "tile_road_b", "tile_road_c",
    "tile_sidewalk_a", "tile_sidewalk_b",
    "tile_snow_a", "tile_snow_b", "tile_snow_c", "tile_snow_dirt", "tile_ice",
    "tile_under_a", "tile_under_b",
    "tile_floor_store_a", "tile_floor_store_b",
    "tile_floor_home_a", "tile_floor_home_b",
    "tile_roof_snow", "tile_roof_store", "tile_roof_home", "tile_roof_rust", "tile_roof_tar",
] + facades.ROOF_ORDER

TILE_META = {
    "tile_road_a": ("ground_tile", "road", "Dark wet asphalt with twin tyre ruts, gentle snow patches (~18% snow-family pixels), sparse aggregate and two hairline cracks. Default road tile; big soft shapes, low speckle."),
    "tile_road_b": ("ground_tile", "road", "Darker asphalt with heavier soft snow drifts (~22% snow), slushy ruts, a freshly patched dark asphalt square and a pothole with a packed-snow lip."),
    "tile_road_c": ("ground_tile", "road", "Dark asphalt with gentle snow patches (~22%), worn amber lane paint along one edge, a cast-iron manhole cover half covered in soft snow and a hairline crack."),
    "tile_sidewalk_a": ("ground_tile", "sidewalk", "2x2 concrete slabs in close flat tones, dark joints with snow caught in them, one soft snow patch and a hairline crack."),
    "tile_sidewalk_b": ("ground_tile", "sidewalk", "3x3 pavers with a wind-piled snow drift banked into one corner and a soft damp patch."),
    "tile_snow_a": ("ground_tile", "snow", "Soft wind-rippled deep snow: large pale blue-grey drifts, restrained crest highlights and a few sparkle pixels."),
    "tile_snow_b": ("ground_tile", "snow", "Soft drifted snow crossed by three low-contrast boot prints (darker sole, tiny pale lip)."),
    "tile_snow_c": ("ground_tile", "snow", "Wind-scoured snow with one low-contrast hollow of frozen blue-grey earth and two dry grass tufts."),
    "tile_snow_dirt": ("ground_tile", "snow", "Trampled slush path: broad brown mud patches along the v axis with snow lying between them and two slush boot prints."),
    "tile_ice": ("ground_tile", "snow", "Frozen puddle on dark asphalt: blue-white ice, stress cracks and glints."),
    "tile_under_a": ("ground_tile", "under_bridge", "Sheltered bridge-deck concrete: soft damp stains, expansion joints, a frozen puddle and wind-blown snow along one edge."),
    "tile_under_b": ("ground_tile", "under_bridge", "Under-bridge concrete strip with a drain grate, broad rust sediment, a frozen puddle and a smooth wind-blown snow wedge from the other side."),
    "tile_floor_store_a": ("ground_tile", "store_floor", "Calm worn shop vinyl: two close dark tones (grey-green GREEN + dark teal-grey CONCRETE_D), large 2x2 seams with a faint worn bevel, one soft damp stain, one light scuff. No cream, no black/white checker, no moss."),
    "tile_floor_store_b": ("ground_tile", "store_floor", "Slightly more worn shop vinyl (same close GREY-green / teal-grey tones): heavier soft damp stain, one cracked tile with a chipped lip and a dragged damp slush track with a few blue-grey flecks (~1% snow-family pixels)."),
    "tile_floor_home_a": ("ground_tile", "home_floor", "Warm worn wood planks (boards run along the v axis) with grain, nails, a knot and worn edges."),
    "tile_floor_home_b": ("ground_tile", "home_floor", "Aged dark wood planks (boards run along the u axis) with damp stain and replacement boards."),
    "tile_roof_snow": ("roof_tile", "roof", "Snow-buried roof plane with battens hinted through the drift and exposed shingle tips at the lower edge."),
    "tile_roof_store": ("roof_tile", "roof", "Dark tar / sheet-metal shop roof: rolled laps along u and v, two close slate tones, broad low-contrast snow drifts (~29% snow-family pixels, mostly SNOW_DIM) and a small vent stack. No per-pixel flecks or black/white speckle."),
    "tile_roof_home": ("roof_tile", "roof", "Weathered shingle courses with mossy joints and snow lying on the upper lip of each course; calmer per-shingle tones (no RUST_HI flecks), snow caps and drifts."),
    "tile_roof_rust": ("roof_tile", "roof", "Corrugated rusty iron roof: ribs along v, sheet laps with rivets, broad oxide patches and snow caught in the valleys (~33% snow-family pixels)."),
    "tile_roof_tar": ("roof_tile", "roof", "Smooth dark tar-paper roof: rolled laps along v, a newer rectangular repair patch, sparse grit, snow lines on the laps and soft snow patches (~30% snow)."),
}

WALL_ORDER = [
    "wall_brick_a", "wall_brick_b",
    "wall_concrete_a", "wall_concrete_b",
    "wall_store_a", "wall_store_b",
    "wall_home_a", "wall_home_b",
    "wall_plaster_a", "wall_plaster_b", "wall_brick_c",
    "door_store", "door_wood", "door_metal",
]

WALL_META = {
    "wall_brick_a": ("wall_block", "brick", "Old red-brown brick with staggered courses, soot, chipped corners, snow-drift base and icicles; top cap snow over gravel."),
    "wall_brick_b": ("wall_block", "brick", "Same brickwork with a boarded-up window (nails, snow sill, icicles), a chipped plaster scar and a sooty top."),
    "wall_concrete_a": ("wall_block", "concrete", "Board-formed concrete panels: lift joints, form-tie holes, water stains, cracks and a snow drift at the base."),
    "wall_concrete_b": ("wall_block", "concrete", "Concrete with an exposed-aggregate/rebar scar, hazard chevrons near the base and a chipped stencil 'B2'."),
    "wall_store_a": ("wall_block", "store", "Shop front with two big warm-lit glass panes (stocked shelves, reflections), metal frames and a glowing '24H' fascia."),
    "wall_store_b": ("wall_block", "store", "Shop front variant: one smashed pane per face (shards, planks) while the other pane still glows; '24H' fascia."),
    "wall_home_a": ("wall_block", "home", "Dirty plaster with timber frame, corner braces, warm-lit window (curtains, snow sill, icicles) and warm light spill."),
    "wall_home_b": ("wall_block", "home", "Clapboard timber siding with a small boarded-up cold window, icicles and snow drift."),
    "wall_plaster_a": ("wall_block", "plaster", "Aged pale plaster facade: broad damp stains, warm 4-pane window with dirty glass and curtains, timber lintel, exposed-brick scar, snow sill/icicles and a bracketed metal drainpipe on the right."),
    "wall_plaster_b": ("wall_block", "plaster", "Aged pale plaster with a closed roller shutter (slats, dents, rust, padlock), painted fascia '27', small high cold window, exposed-brick scar and a drainpipe on the left."),
    "wall_brick_c": ("wall_block", "brick", "Darker, sootier brick with two narrow sash windows (paired spacing instead of one central window), cold glass, snow sills/icicles and a snow drift at the base."),
    "door_store": ("door_block", "door", "Double glass shop doors: warm panes, push bars, kick plates, '24H' fascia, snow at the threshold."),
    "door_wood": ("door_block", "door", "Plank door in a brick surround: iron strap hinges, ring handle, small dim window, stone threshold and snow."),
    "door_metal": ("door_block", "door", "Riveted steel service door: barred window, hazard chevrons, lever handle, label plate, diagonal brace and rust streaks."),
}

# Facade composition kit (plain base walls, detail overlays, shop fascias,
# interior cut-section walls) and roof variants/edge trim live in facades.py.
FACADE_ORDER = list(facades.FACADE_ORDER)
WALL_ORDER += FACADE_ORDER
WALL_META.update(facades.FACADE_META)
TILE_META.update(facades.ROOF_META)

# prop name -> (category, footprint [tx, ty], blocking, notes)
PROP_META = {
    "prop_fire_barrel": ("fire", [1, 1], True, "Metal burn barrel with embers, rust, a glowing draft hole and snow at the foot. Overlay the flame frames bottom-center at [32, 60] (image px of this file)."),
    "prop_bedroll": ("bedding", [1, 1], False, "Rolled olive blanket bedroll with leather straps, buckles, snow dusting; sleep/rest interaction spot."),
    "prop_crate_a": ("container", [1, 1], True, "Small nailed wooden crate with batten frame, diagonal brace, snow cap and 'A1' stencil."),
    "prop_crate_b": ("container", [1, 1], True, "Larger crate with vertical planks, steel corner brackets, red stencil bar, tarp corner and 'B7' mark."),
    "prop_cardboard_box": ("container", [1, 1], False, "Open cardboard box with four flaps, dark interior, tape and snow dusting. Kept non-blocking (light lootable)."),
    "prop_trash_can": ("container", [1, 1], True, "Ribbed metal garbage can, lid askew, snow on the lid, rust at the base."),
    "prop_dumpster": ("container", [2, 1], True, "Green steel dumpster with pressed ribs, two lids, snow, rust, casters and a 'CITY' stencil."),
    "prop_shelf_stocked": ("furniture_store", [1, 1], True, "Stocked shop shelving unit: warm shelf strips, four rows of goods, red price poster on the end panel."),
    "prop_shelf_empty": ("furniture_store", [1, 1], True, "Looted shelving unit: sparse goods, one tipped can, cobwebs, torn poster."),
    "prop_fridge": ("furniture_store", [1, 1], True, "Glass-door drinks cooler: warm-lit interior with bottles/cans, 'COLD' header, handle, side vents, snow top."),
    "prop_counter": ("furniture_store", [2, 1], True, "Checkout counter: wooden front with faded red stripe, laminate top, cash register, carton, steaming mug."),
    "prop_cot": ("furniture_home", [2, 1], True, "Folding cot: metal legs, olive canvas, red blanket, pale pillow, snow at the foot."),
    "prop_wardrobe": ("furniture_home", [1, 1], True, "Tall two-door wooden wardrobe with panelled doors, carved rosettes, brass knobs and cornice."),
    "prop_table": ("furniture_home", [1, 1], True, "Wooden table with planks, cup ring, mug, note and a small burning candle stub."),
    "prop_chair": ("furniture_home", [1, 1], True, "Wooden chair with slatted back, snow on the seat and slats."),
    "prop_streetlamp": ("street", [1, 1], True, "Tall curved street lamp: warm glass lantern, snow cap, icicles, district plate 'G7'."),
    "prop_abandoned_car": ("vehicle", [2, 1], True, "Abandoned teal estate car: rust blooms, snow-covered roof and bonnet, frosted/smashed windows, flat tyres, licence plate."),
    "prop_overpass_column": ("structure", [1, 1], True, "Tall concrete bridge pier: form seams, cracks, hazard chevrons, rebar scar, moss, snow at base and on the capital."),
    "prop_road_barrier": ("street", [2, 1], True, "Striped amber/black road barricade on wooden A-frames, reflectors, snow cap."),
    "prop_bare_tree": ("nature", [1, 1], True, "Gnarled leafless street tree with snow resting on the branches and a snow mound at the roots."),
    "prop_snowbank_a": ("nature", [1, 1], True, "Shoveled snow mound with a small second lump, a buried twig and sparkles."),
    "prop_snowbank_b": ("nature", [1, 1], True, "Wide two-hump drift with an exposed curb, tracks and snow dusting."),
    "prop_trashbags": ("container", [1, 1], True, "Pile of dark plastic trash bags (one green), tied knots, a split bag spilling cans/cardboard, snow dusting."),
    "prop_scrap_pile": ("clutter", [1, 1], True, "Scrap heap: corrugated sheet, car door, old tyre, pipe, hubcap, bent rebar and offcuts."),
    "prop_chain_fence": ("structure", [2, 1], True, "Chain-link fence panel with two metal posts, top rail, snow, a torn hole, a warning tag and concrete footings."),
    "prop_store_sign": ("sign", [2, 1], True, "Large standing shop sign with a glowing '24H' (scale-4 pixel font), 'OPEN' plate, icicles and snow. Posts block; board is overhead."),
    "prop_street_sign": ("sign", [1, 1], True, "Street-name sign on a metal pole: '5TH ST' and 'GH-7' district plates, snow caps and icicles."),
    "prop_awning": ("structure", [2, 1], False, "Red/cream striped market awning with scalloped valance, metal posts, snow on the ridge and icicles. Overhead canopy; intended non-blocking between posts."),
    "prop_bench": ("furniture_street", [2, 1], True, "Park bench: wooden slats, iron armrests and legs, snow on the backrest and seat."),
    "prop_ice_patch": ("ground_overlay", [1, 1], False, "Irregular frozen puddle overlay (transparent outside) with cracks, glints and a frosty rim. Place on a ground tile."),
    "prop_paper_note": ("ground_overlay", [1, 1], False, "Small crumpled paper note with handwritten scribbles and a red mark; ground pickup."),
    "prop_pallet": ("clutter", [1, 1], False, "Wooden pallet with gapped/one broken slat, nails and snow; low, non-blocking."),

    # ---- shop / landmark signs (2x1, 100x60, Chinese text from bundled Ark Pixel font) ----
    "sign_pharmacy": ("sign", [2, 1], True, "Standing shop sign: white roundel with green medical cross and Chinese lettering '回春药房' (huichun pharmacy, 'spring returns pharmacy'). Dark green board, worn pale frame, snow cap, icicles, two posts on concrete footings. 2x1 footprint; posts block movement, board is overhead. 100x60, bottom-centre anchor. Chinese text rasterised from the bundled Ark Pixel 12px zh_hans font; the '药' glyph is hand-pixelled because the font build lacks U+836F."),
    "sign_bakery": ("sign", [2, 1], True, "Standing shop sign: rye loaf with scoring slashes, wheat stalk and Chinese lettering '旧面包店' (old bakery). Warm brown board, worn wooden frame, snow cap, icicles, wooden posts on concrete footings. 2x1 footprint; posts block movement, board is overhead. 100x60, bottom-centre anchor; Chinese text from the bundled Ark Pixel 12px zh_hans font."),
    "sign_repair": ("sign", [2, 1], True, "Standing shop sign: steel gear with amber wrench and Chinese lettering '老郑修理铺' (Lao Zheng repair shop). Slate steel board, hazard-stripe strip, worn metal frame, snow cap, icicles, metal posts on concrete footings. 2x1 footprint; posts block movement, board is overhead. 100x60, bottom-centre anchor; Chinese text from the bundled Ark Pixel 12px zh_hans font."),
    "sign_residential": ("sign", [2, 1], True, "Standing blue-enamel plate: pale apartment block icon and Chinese lettering '铁路家属楼' (railway workers' housing block). Deep blue enamel panel, white border, chipped enamel corners, snow cap, icicles, metal posts on concrete footings. 2x1 footprint; posts block movement, board is overhead. 100x60, bottom-centre anchor; Chinese text from the bundled Ark Pixel 12px zh_hans font."),
    "sign_bus": ("sign", [2, 1], True, "Standing bus-stop sign: city-bus front icon, Chinese lettering '灰港公交' (Grey Harbour buses) and an amber route plate '7'. Dark teal panel, amber frame, snow cap, icicles, metal posts on concrete footings. 2x1 footprint; posts block movement, board is overhead. 100x60, bottom-centre anchor; Chinese text from the bundled Ark Pixel 12px zh_hans font."),

    # ---- rooftop / storefront variety props ----
    "prop_roof_vent": ("roof_prop", [1, 1], True, "Rooftop mushroom vent: steel base plate with bolts, riveted stack, snow-capped mushroom hood, rust streaks and icicle drips. 64x40, bottom-centre anchor; rooftop decoration (place on a roof tile)."),
    "prop_roof_chimney": ("roof_prop", [1, 1], True, "Brick chimney stack with a concrete cap, heavy snow cap, soot, snow drift at the foot and icicles. 48x80, bottom-centre anchor; rooftop prop."),
    "prop_roof_ac": ("roof_prop", [1, 1], True, "Rooftop air-conditioning condenser: off-white enamel casing, louvred vents, top fan grille, rivets, service label, rust and snow on the casing. 64x44, bottom-centre anchor; rooftop prop."),
    "prop_roof_watertank": ("roof_prop", [1, 1], True, "Rooftop wooden water tank: staved tank with steel hoops, snow-covered conical roof, plank platform on four braced legs, icicles and snow. 72x96, bottom-centre anchor; rooftop prop."),
    "prop_skylight": ("roof_prop", [1, 1], False, "Flush rooftop skylight: metal-framed glass panes with mullions, cold diagonal reflections, a faint warm interior glimmer, snow piled on the far edge. 64x32, bottom-centre anchor; non-blocking roof fixture / roof overlay."),
    "prop_awning_green": ("storefront", [2, 1], False, "Dark green / cream striped market awning with scalloped valance, metal posts and brackets, snow ridge and icicles. 80x52, bottom-centre anchor; overhead canopy, intended non-blocking between the posts."),
}

FX_META = {
    "fx_selection_ring": ("fx", "Diamond selection outline matching one 64x32 tile footprint: amber core, dithered outer glow, fully transparent centre."),
    "fx_glow": ("fx", "128x128 warm radial glow for additive/alpha blending (fire/street-lamp light pool). Uses quantised alpha; only FX may be semi-transparent."),
    "fx_snowflake": ("fx", "4x4 white pixel snowflake particle."),
    "fx_smoke_puff": ("fx", "32x32 soft pixel smoke/steam puff with dithered semi-transparent edges."),
}

FLAME_FILES = [f"prop_fire_flame_{i}.png" for i in range(4)]
FLAME_OVERLAY = {
    "frames": FLAME_FILES,
    "frame_size": [32, 40],
    "fps": 8,
    "loop": True,
    "frame_anchor": "bottom-center (16, 39)",
    "place_bottom_center_at_px_in_fire_barrel": [32, 60],
    "note": "Draw flames over prop_fire_barrel.png with the frame's bottom-centre placed at (32,60) in fire_barrel image pixels; add fx_glow beneath for light.",
}

# Props rebuilt by props_fix.py: they replace early flat-colour placeholders that
# were written outside this pack (4-6 unique colours each, no 1px outline, no
# isometric shading).  Registered here so the pack owns them and the colour gate
# in main() keeps them from regressing.
REBUILT_PROPS = {
    "prop_atm_kiosk": ("structure", [1, 1], True,
                       "Bank ATM alcove: concrete plinth, dark steel housing, glowing amber screen with pixel text rows, keypad, "
                       "card slot and cash tray, snow cap on the top, rust streaks and a snow drift at the foot. 80x112, bottom-centre anchor."),
    "prop_trash_bin": ("container", [1, 1], True,
                       "Municipal ribbed steel trash bin: horizontal hoops, side handle, lid knocked askew with a black liner bag "
                       "spilling over the rim, rust at the base and a thin snow crust on the lid. 64x72, bottom-centre anchor."),
    "prop_circus_arch": ("structure", [3, 2], True,
                        "Ruined fairground circus arch: stepped pixel arch in faded red/cream stripes, a row of dead and surviving "
                        "bulbs along the crown, flaking paint, torn banner stubs, snow piled on the arch and ground, rusted iron feet. "
                        "192x160, bottom-centre anchor; the 3x2 footprint posts block."),
    "prop_ferris_wheel": ("structure", [3, 3], True,
                          "Abandoned ferris wheel: twin rims with 12 spokes, gondolas (one missing, one hanging askew), central hub, "
                          "A-frame legs on a concrete base, snow on the cross beams and gondola roofs, oxide blooms. "
                          "192x192, bottom-centre anchor; the base blocks."),
}
for _rebuilt_name, _rebuilt_meta in REBUILT_PROPS.items():
    if _rebuilt_name in PROP_FUNCS:
        PROP_META[_rebuilt_name] = _rebuilt_meta

# Sprites that must keep real pixel-art shading (colour gate).  Ground/roof
# tiles are deliberately calm two-to-four tone fields, so they are exempt.
RICH_REQUIRED = set(REBUILT_PROPS)

ROW_ORDER = ["S", "SW", "W", "NW", "N", "NE", "E", "SE"]
ROW_DESCRIPTION = {
    "S": "facing down-screen (toward camera)",
    "SW": "facing down-left",
    "W": "facing screen-left",
    "NW": "facing up-left",
    "N": "facing up-screen (away from camera)",
    "NE": "facing up-right",
    "E": "facing screen-right",
    "SE": "facing down-right",
}

SHEET_META = [
    {
        "file": "hero_sheet.png", "character": "hero", "display_name": "The ex-guard (masked protagonist)",
        "size": [512, 640], "cell": [64, 80], "grid": {"columns": 8, "rows": 8},
        "row_order": ROW_ORDER, "columns": {"walk": [0, 1, 2, 3, 4, 5], "idle": [6], "work": [7]},
        "animations": {
            "walk_S": {"frames": [0, 1, 2, 3, 4, 5], "fps": 10, "loop": True},
            "idle_S": {"frames": [6], "fps": 1, "loop": True},
            "work_S": {"frames": [7], "fps": 6, "loop": False},
            "note": "Columns 0..5 are the 6-frame walk cycle; the same column indices apply to every row (direction). Column 7 is an overhead fire-axe wind-up / work pose.",
        },
        "anchor": "Feet baseline at y=75 (image px) and x=32 in each 64x80 cell; pivot = bottom-centre (0.5, 0.0)+feet offset. Ground shadow is baked just above the cell bottom.",
        "style": "192 cm broad ex-guard in a worn long olive-green army coat, cracked white clown mask (dark eye holes, red nose, red grin), heavy boots, army backpack with bedroll, red fire axe with steel edge. 1px dark outline, palette-only colours, no anti-aliasing.",
        "frames_show": {"walk": 6, "idle": 1, "work": 1, "directions": 8},
    },
    {
        "file": "laozhou_sheet.png", "character": "laozhou", "display_name": "Lao Zhou (scrapyard dealer)",
        "size": [512, 640], "cell": [64, 80], "grid": {"columns": 8, "rows": 8},
        "row_order": ROW_ORDER, "columns": {"walk": [0, 1, 2, 3, 4, 5], "idle": [6], "work": [7]},
        "animations": {
            "walk_S": {"frames": [0, 1, 2, 3, 4, 5], "fps": 10, "loop": True},
            "idle_S": {"frames": [6], "fps": 1, "loop": True},
            "work_S": {"frames": [7], "fps": 6, "loop": False},
            "note": "Same column layout as hero_sheet. Column 7 = crouched, sorting a scrap item in both hands.",
        },
        "anchor": "Feet baseline at y=75 (image px) and x=32 in each 64x80 cell; pivot = bottom-centre (0.5, 0.0)+feet offset.",
        "style": "Stout old scrapyard dealer: heavy blue-grey patched padded coat, flat cap, grey beard and eyepatch, red scarf (tail hangs in front), burlap sack on his back, short metal hook tool in the right hand.",
        "frames_show": {"walk": 6, "idle": 1, "work": 1, "directions": 8},
    },
    {
        "file": "dog_sheet.png", "character": "dog", "display_name": "Stray dog",
        "size": [384, 320], "cell": [48, 40], "grid": {"columns": 8, "rows": 8},
        "row_order": ROW_ORDER, "columns": {"walk": [0, 1, 2, 3], "idle": [4], "alert": [5], "extra_idle_wag": [6], "extra_alert_bark": [7]},
        "animations": {
            "walk_S": {"frames": [0, 1, 2, 3], "fps": 9, "loop": True},
            "idle_S": {"frames": [4], "fps": 1, "loop": True},
            "alert_S": {"frames": [5], "fps": 1, "loop": True},
            "idle_wag_S": {"frames": [6], "fps": 6, "loop": True},
            "alert_bark_S": {"frames": [7], "fps": 6, "loop": False},
            "note": "Brief asked for 8x8 cells; cols 0..3 walk, 4 idle, 5 alert. Cols 6 and 7 are extra optional frames (tail-wag idle, bark) and may be ignored.",
        },
        "anchor": "Paws baseline at y=37 (image px), centred at x=24 in each 48x40 cell; feet at the bottom centre of the cell.",
        "style": "Scruffy grey-brown stray dog with a tattered grey saddle, pale paws/muzzle, upright ears, red scarf/collar with a hanging end and small brass tag.",
        "frames_show": {"walk": 4, "idle": 1, "alert": 1, "extra": 2, "directions": 8},
    },
]


# --------------------------------------------------------------------------- #
#  generation
# --------------------------------------------------------------------------- #
def generate_images():
    images: dict[str, Image.Image] = {}
    for name in TILE_ORDER:
        images[name + ".png"] = as_image(TILE_FUNCS[name]())
    for name in WALL_ORDER:
        images[name + ".png"] = as_image(WALL_FUNCS[name]())
    for name in PROP_META:
        images[name + ".png"] = as_image(PROP_FUNCS[name]())
    for i in range(4):
        images[f"prop_fire_flame_{i}.png"] = as_image(PROP_FUNCS[f"prop_fire_flame_{i}"]())
    for name in FX_META:
        images[name + ".png"] = as_image(PROP_FUNCS[name]())
    images["hero_sheet.png"] = as_image(CH.build_hero_sheet())
    images["laozhou_sheet.png"] = as_image(CH.build_laozhou_sheet())
    images["dog_sheet.png"] = as_image(CH.build_dog_sheet())
    return images


EXPECTED_SIZES = {
    "tile": (64, 32),
    "wall": (64, 104),
    "prop_fire_barrel": (64, 96),
    "prop_fire_flame_": (32, 40),
    "fx_selection_ring": (64, 36),
    "fx_glow": (128, 128),
    "fx_snowflake": (4, 4),
    "fx_smoke_puff": (32, 32),
    "hero_sheet": (512, 640),
    "laozhou_sheet": (512, 640),
    "dog_sheet": (384, 320),
    # signs (2x1, bottom-centre anchor)
    "sign_pharmacy": (100, 60),
    "sign_bakery": (100, 60),
    "sign_repair": (100, 60),
    "sign_residential": (100, 60),
    "sign_bus": (100, 60),
    # rooftop / storefront variety props
    "prop_roof_vent": (64, 40),
    "prop_roof_chimney": (48, 80),
    "prop_roof_ac": (64, 44),
    "prop_roof_watertank": (72, 96),
    "prop_skylight": (64, 32),
    "prop_awning_green": (80, 52),
    # rebuilt flat-placeholder props (props_fix.py)
    "prop_atm_kiosk": (80, 112),
    "prop_trash_bin": (64, 72),
    "prop_circus_arch": (192, 160),
    "prop_ferris_wheel": (192, 192),
}


def check_dimensions(images):
    problems = []
    for fname, img in images.items():
        w, h = img.size
        stem = fname[:-4]
        if img.mode != "RGBA":
            problems.append(f"{fname}: mode {img.mode} (expected RGBA)")
        if stem.startswith("tile_"):
            if (w, h) != (64, 32):
                problems.append(f"{fname}: {w}x{h} != 64x32")
        elif stem.startswith("wall_") or stem.startswith("door_"):
            if (w, h) != (64, 104):
                problems.append(f"{fname}: {w}x{h} != 64x104")
        elif stem in EXPECTED_SIZES:
            if (w, h) != EXPECTED_SIZES[stem]:
                problems.append(f"{fname}: {w}x{h} != {EXPECTED_SIZES[stem]}")
        elif stem.startswith("prop_fire_flame_"):
            if (w, h) != (32, 40):
                problems.append(f"{fname}: {w}x{h} != 32x40")
        elif stem.startswith("hero_sheet") or stem.startswith("laozhou_sheet"):
            if (w, h) != (512, 640):
                problems.append(f"{fname}: {w}x{h} != 512x640")
        elif stem.startswith("dog_sheet"):
            if (w, h) != (384, 320):
                problems.append(f"{fname}: {w}x{h} != 384x320")
    return problems


# --------------------------------------------------------------------------- #
#  main
# --------------------------------------------------------------------------- #
def main():
    WORLD_DIR.mkdir(parents=True, exist_ok=True)
    images = generate_images()

    # ---- write PNGs --------------------------------------------------------
    for fname, img in images.items():
        img.save(WORLD_DIR / fname, "PNG", optimize=False)

    # ---- self checks --------------------------------------------------------
    report = []
    problems = check_dimensions(images)
    report.append(f"PNG files generated: {len(images)}")
    report.append("Dimension / mode problems: " + ("none" if not problems else f"{len(problems)}"))
    report.extend("  ! " + p for p in problems)

    # alpha sanity for non-FX art: only 0 or 255 alpha
    semi = []
    for fname, img in images.items():
        if fname in ("fx_glow.png", "fx_smoke_puff.png"):
            continue
        a = img.getchannel("A")
        hist = a.histogram()
        if sum(hist[1:255]) > 0:
            semi.append(fname)
    report.append("Non-FX sprites with accidental semi-transparent pixels: " + ("none" if not semi else ", ".join(semi)))

    # corner transparency checks
    corner_problems = []
    for name in TILE_ORDER:
        img = images[name + ".png"]
        for (x, y) in [(0, 0), (63, 0), (0, 31), (63, 31)]:
            if img.getpixel((x, y))[3] != 0:
                corner_problems.append(f"{name} corner {(x, y)} opaque")
    for name in WALL_ORDER:
        img = images[name + ".png"]
        for (x, y) in [(0, 0), (63, 0)]:
            if img.getpixel((x, y))[3] != 0:
                corner_problems.append(f"{name} corner {(x, y)} opaque")
    for name in list(PROP_META):
        img = images[name + ".png"]
        w, h = img.size
        if img.getpixel((0, 0))[3] != 0 or img.getpixel((w - 1, 0))[3] != 0:
            corner_problems.append(f"{name} top corners opaque")
    report.append("Corner-transparency problems: " + ("none" if not corner_problems else "; ".join(corner_problems)))

    # tile fill check: interior fully opaque, transparent corners; diamond has 1024 px
    tile_problems = []
    for name in TILE_ORDER:
        img = images[name + ".png"]
        n = sum(1 for y in range(32) for x in range(64) if img.getpixel((x, y))[3] == 255)
        if n != 1024:
            tile_problems.append(f"{name}: {n} opaque px (expected 1024)")
    report.append("Tile diamond fill (1024 opaque px): " + ("all ok" if not tile_problems else "; ".join(tile_problems)))

    # wall fill checks: top cap rows 0..31 fully filled, faces extend 72 px
    # (detail overlays are intentionally sparse transparent layers, so they are
    #  excluded: they only have to align with the wall grid, not fill it)
    wall_problems = []
    for name in WALL_ORDER:
        if name.startswith("wall_det_"):
            continue
        img = images[name + ".png"]
        # top cap: every pixel of the 64x32 diamond rows must be opaque
        for y in range(32):
            k = y if y <= 15 else 31 - y
            half = 2 * k + 1
            for x in range(32 - half, 32 + half):
                if img.getpixel((x, y))[3] != 255:
                    wall_problems.append(f"{name}: cap hole at {(x, y)}")
                    break
        # face columns: 72 px vertical run starting at top boundary
        for x in range(64):
            face_top = 16 + ((x + 1) // 2 if x <= 31 else ((63 - x) + 1) // 2)
            # allow the top 2 rows to be overlapped by the cap; bottom row must be solid
            if img.getpixel((x, 103 if x in (31, 32) else face_top + 71 - 0))[3] != 255:
                # more robust: find lowest opaque pixel in the column
                ys = [y for y in range(104) if img.getpixel((x, y))[3] == 255]
                if not ys or max(ys) < face_top + 70:
                    wall_problems.append(f"{name}: short face column {x}")
    report.append("Wall block structure (cap + 72px faces): " + ("all ok" if not wall_problems else "; ".join(wall_problems[:6])))

    # character sheet cell isolation: no opaque pixels on cell borders and sheet fully opaque-free outside sprites
    sheet_problems = []
    for meta in SHEET_META:
        img = images[meta["file"]]
        cw, ch = meta["cell"]
        for r in range(8):
            for c in range(8):
                for x in range(cw):
                    if img.getpixel((c * cw + x, r * ch))[3] != 0:
                        sheet_problems.append(f"{meta['file']} row {r} col {c} top border opaque")
                        break
                for y in range(ch):
                    if img.getpixel((c * cw, r * ch + y))[3] != 0:
                        sheet_problems.append(f"{meta['file']} row {r} col {c} left border opaque")
                        break
                if len(sheet_problems) > 8:
                    break
    report.append("Character sheet cell borders transparent: " + ("all ok" if not sheet_problems else "; ".join(sheet_problems[:6])))

    # palette check: all opaque / semi-opaque colours must be palette colours (FX alpha variants allowed)
    allowed = {tuple(v[:3]) for v in palette.ALL.values()}
    # the calm Stage 1 ground ramp ships its own close-tone palette (registered here
    # so it is explicit rather than an off-palette leak)
    allowed |= set(ground_clean.GROUND_PALETTE)
    non_palette = {}
    for fname, img in images.items():
        px = img.load()
        for y in range(img.height):
            for x in range(img.width):
                r, g, b, a = px[x, y]
                if a == 0:
                    continue
                if (r, g, b) not in allowed:
                    non_palette.setdefault(fname, set()).add((r, g, b))
    report.append("Off-palette colours: " + ("none" if not non_palette else str({k: len(v) for k, v in non_palette.items()})))
    unique_rgb = set()
    for img in images.values():
        px = img.load()
        for y in range(img.height):
            for x in range(img.width):
                r, g, b, a = px[x, y]
                if a > 0:
                    unique_rgb.add((r, g, b))
    report.append(f"Unique RGB colours used across pack: {len(unique_rgb)} (palette defines {len(allowed)})")

    # ---- pixel-art richness gate -------------------------------------------------
    # A "prop" made of 3-6 flat colours reads as programmer art next to the rest of
    # the pack (22-35 colours).  Ground/roof tiles are intentionally calm two-to-four
    # tone fields, so they are exempt; FX and character sheets are handled elsewhere.
    flat_sprites = {}
    for fname, img in images.items():
        stem = fname[:-4]
        if stem.startswith(("tile_", "fx_")) or stem.endswith("_sheet"):
            continue
        px = img.load()
        cols = set()
        for y in range(img.height):
            for x in range(img.width):
                r, g, b, a = px[x, y]
                if a > 0:
                    cols.add((r, g, b))
        if len(cols) < 14:
            flat_sprites[stem] = len(cols)
    gate_fail = sorted(
        n for n in RICH_REQUIRED
        if n + ".png" not in images or flat_sprites.get(n, 99) < 14
    )
    missing_required = sorted(n for n in RICH_REQUIRED if n + ".png" not in images)
    report.append(
        "Pixel-art richness gate (>=14 unique colours): "
        + ("all rebuilt props pass" if not gate_fail else "FAILED: " + ", ".join(gate_fail))
        + ("" if not missing_required else " | missing from pack: " + ", ".join(missing_required))
    )
    report.append(
        "Sprites still below 14 colours (B2 debt, ground/roof tiles excluded): "
        + (", ".join(f"{k}={v}" for k, v in sorted(flat_sprites.items(), key=lambda kv: kv[1])) or "none")
    )


    # ---- ground-tile readability report (guard against static/noise regressions) ----
    ground_names = ["tile_snow_a", "tile_snow_b", "tile_snow_c", "tile_snow_dirt",
                    "tile_road_a", "tile_road_b", "tile_road_c",
                    "tile_sidewalk_a", "tile_sidewalk_b", "tile_under_a", "tile_under_b",
                    "tile_floor_store_a", "tile_floor_store_b", "tile_roof_store", "tile_roof_home"]
    snow_rgb = {palette.SNOW_SH[:3], palette.SNOW_DIM[:3], palette.SNOW_MID[:3], palette.SNOW_HI[:3]}
    report.append("Tile readability (ground + store floors + roofs; snow-family share | mean adjacent luminance delta | % adjacent pairs with delta > 6):")

    def _luma(p):
        return 0.299 * p[0] + 0.587 * p[1] + 0.114 * p[2]

    for n in ground_names:
        img = images[n + ".png"]
        pxi = img.load()
        tot = snow = cnt = 0
        sadj = 0.0
        diff = 0
        for yy in range(32):
            for xx in range(64):
                p = pxi[xx, yy]
                if p[3] == 0:
                    continue
                tot += 1
                if (p[0], p[1], p[2]) in snow_rgb:
                    snow += 1
                for (nx, ny) in ((xx + 1, yy), (xx, yy + 1), (xx + 1, yy + 1)):
                    if nx < 64 and ny < 32:
                        q = pxi[nx, ny]
                        if q[3] == 0:
                            continue
                        d = abs(_luma(p) - _luma(q))
                        sadj += d
                        cnt += 1
                        if d > 6:
                            diff += 1
        report.append(f"  {n}: snow {snow / tot * 100:4.1f}% | adj-luma {sadj / cnt:5.2f} | adj>6 {diff / cnt * 100:4.1f}%")

    # ---- manifest -------------------------------------------------------------
    assets = []
    for name in TILE_ORDER:
        t, cat, note = TILE_META[name]
        assets.append({
            "file": name + ".png", "type": t, "category": cat, "size": [64, 32],
            "diamond": "64x32 isometric 2:1 pixel staircase, opaque interior, transparent corners",
            "footprint_tiles": [1, 1], "blocking": False, "transparent_background": True, "notes": note,
        })
    for name in WALL_ORDER:
        t, cat, note = WALL_META[name]
        assets.append({
            "file": name + ".png", "type": t, "category": cat, "size": [64, 104],
            "top_cap": {"diamond_size": [64, 32], "image_y": [0, 31], "unity_y_up": [72, 103]},
            "faces": {"height_px": 72, "left_face": "SW-facing, image columns 0..31", "right_face": "SE-facing, image columns 32..63", "shading": "left face lit, right face palette-darkened"},
            "base_footprint": {"diamond_size": [64, 32], "image_rows": [72, 103], "base_tip_image_px": [32, 103], "base_tip_unity": [32, 0]},
            "grid_placement": "Place the block's top-left so its top cap occupies the 64x32 tile at 72 px height above the base footprint; image top-left = tile top-left - (0, 72).",
            "footprint_tiles": [1, 1], "blocking": True, "transparent_background": True, "notes": note,
        })
    for name, (cat, fp, blocking, note) in PROP_META.items():
        img = images[name + ".png"]
        w, h = img.size
        entry = {
            "file": name + ".png", "type": "prop", "category": cat, "size": [w, h],
            "footprint_tiles": fp, "blocking": blocking,
            "anchor": "bottom-center", "anchor_px": [w // 2, h - 1],
            "anchor_space": "image pixels, top-left origin; Unity pivot = (0.5, 0.0) of the sprite rect",
            "transparent_background": True, "notes": note,
        }
        if name == "prop_fire_barrel":
            entry["flame_overlay"] = FLAME_OVERLAY
        assets.append(entry)
    for i, fname in enumerate(FLAME_FILES):
        assets.append({
            "file": fname, "type": "prop_fx_frame", "category": "fire_animation", "size": [32, 40],
            "frame_index": i, "animation": {"name": "fire_flame", "frames": FLAME_FILES, "fps": 8, "loop": True},
            "footprint_tiles": [0, 0], "blocking": False, "anchor": "bottom-center", "anchor_px": [16, 39],
            "transparent_background": True,
            "notes": "Transparent animated flame overlay for prop_fire_barrel.png; place frame bottom-center at (32, 60) in fire_barrel pixels.",
        })
    fx_specs = {
        "fx_selection_ring.png": {"type": "fx", "category": "selection", "size": [64, 36], "footprint_tiles": [1, 1], "blocking": False, "anchor": "center", "alpha": "binary (transparent centre)"},
        "fx_glow.png": {"type": "fx", "category": "light_glow", "size": [128, 128], "footprint_tiles": [0, 0], "blocking": False, "anchor": "center", "alpha": "quantised semi-transparent radial glow (additive or alpha blend)"},
        "fx_snowflake.png": {"type": "fx", "category": "particle", "size": [4, 4], "footprint_tiles": [0, 0], "blocking": False, "anchor": "center", "alpha": "binary"},
        "fx_smoke_puff.png": {"type": "fx", "category": "particle", "size": [32, 32], "footprint_tiles": [0, 0], "blocking": False, "anchor": "center", "alpha": "dithered semi-transparent edges"},
    }
    for fname, spec in fx_specs.items():
        img = images[fname]
        assets.append({
            "file": fname, "type": spec["type"], "category": spec["category"], "size": list(img.size),
            "footprint_tiles": spec["footprint_tiles"], "blocking": spec["blocking"], "anchor": spec["anchor"],
            "alpha_mode": spec["alpha"], "transparent_background": True, "notes": FX_META[fname[:-4]][1],
        })
    for meta in SHEET_META:
        img = images[meta["file"]]
        entry = dict(meta)
        entry.update({
            "type": "character_sheet", "size": list(img.size),
            "transparent_background": True, "blocking": True,
            "row_directions": {str(i): ROW_ORDER[i] for i in range(8)},
            "row_direction_notes": {str(i): ROW_DESCRIPTION[ROW_ORDER[i]] for i in range(8)},
        })
        entry.pop("file", None)
        entry = {"file": meta["file"], **entry}
        assets.append(entry)

    flat_palette = {k: "#%02x%02x%02x" % v[:3] for k, v in palette.ALL.items()}
    manifest = {
        "pack": "Concrete Winter - Isometric World Pixel Art Pack",
        "version": "1.0.0",
        "generator": "Tools/ArtGen/IsoWorld/generate_iso_world.py",
        "source_of_truth": "Tools/ArtGen/IsoWorld/ (palette.py, pixelkit.py, iso.py, tiles.py, walls.py, propkit.py, props.py, props_b.py, characters.py, preview.py)",
        "art_direction": "1990s PC survival game; cold slate/blue-grey winter city, warm amber/fire light as the only saturated warm accent; worn concrete, old brick, snow, rust; chunky silhouettes, hand-pixelled shading, dithering, edge wear. 32 px per metre, nearest-neighbour, no anti-aliasing. All artwork original and procedurally generated.",
        "palette": {
            "anchors": {
                "night": "#10161d", "slate": ["#1c2732", "#2b3a47", "#42535f"],
                "snow": ["#aebbc6", "#dbe5e8", "#f4f6f2"], "rust": "#6e3e2c", "red": "#b23d2b",
                "amber": ["#e08a2e", "#ffbb5c"], "fire": "#ffe7a0", "coat_green": "#394a35",
            },
            "extended_palette": flat_palette,
            "unique_rgb_colours_in_pack": len(unique_rgb),
            "note": "All non-FX pixels use palette colours with binary alpha; FX glows/smoke use palette colours with quantised alpha.",
        },
        "conventions": {
            "pixel_density": "32 px per metre; 1 world tile = 64x32 px isometric diamond",
            "alpha": "RGBA PNG, hard edges, no anti-aliasing; non-FX sprites use alpha 0 or 255 only",
            "tiles": "64x32 diamond, 2:1 pixel staircase (rows have 2,6,10,...,62,62,...,6,2 opaque pixels); centre (32,16); opaque inside, transparent corners.",
            "wall_blocks": "64x104 canvas. Top diamond rows 0..31 (= y 72..103 in y-up space). Vertical faces are 72 px tall and hang from the cap's lower edges; left (SW) face columns 0..31 lit, right (SE) face columns 32..63 shaded. Faces meet in a V with the base diamond's bottom tip at image (32,103) = (32,0) y-up. Footprint = one ground tile under the top cap.",
            "wall_grid_placement": "Blit image top-left at (tile_x, tile_y - 72) for a wall standing on that tile.",
            "props": "Bottom-centre of the PNG is the base anchor: anchor_px = (width//2, height-1). For cuboid props this is the lowest (south) corner of the footprint diamond. Ground shadows are opaque dithered pixels, included in the sprite.",
            "character_sheets": "Uniform grids, no padding beyond the cell. Rows are facing directions, columns are animation frames. Feet sit at the bottom-centre of each cell (ground shadow included). Sheet background is fully transparent.",
            "directions": {str(i): ROW_ORDER[i] for i in range(8)},
            "direction_rotation": "Rows are ordered S, SW, W, NW, N, NE, E, SE (viewed from above, clockwise from down-screen through screen-right).",
            "flame_overlay": FLAME_OVERLAY,
            "fx": "fx_glow.png and fx_smoke_puff.png are the only semi-transparent files (alpha blended / dithered).",
        },
        "summary": {
            "png_file_count": len(images),
            "tile_count": len(TILE_ORDER),
            "ground_tile_count": sum(1 for n in TILE_ORDER if TILE_META[n][0] == "ground_tile"),
            "roof_tile_count": sum(1 for n in TILE_ORDER if TILE_META[n][0] == "roof_tile"),
            "wall_block_count": sum(1 for n in WALL_ORDER if WALL_META[n][0] == "wall_block"),
            "door_block_count": sum(1 for n in WALL_ORDER if WALL_META[n][0] == "door_block"),
            "prop_count": len(PROP_META),
            "flame_frame_count": 4,
            "fx_count": len(FX_META),
            "character_sheet_count": len(SHEET_META),
            "blocking_props": [n + ".png" for n, (_, _, b, _) in PROP_META.items() if b],
        },
        "preview": {
            "path_from_repo_root": "Tools/ArtGen/IsoWorld/preview.png",
            "path_relative_to_manifest": "../../../../Tools/ArtGen/IsoWorld/preview.png",
            "description": "Contact sheet: every tile, wall, prop, FX and character frame on a dark (#10161d) and a snow (#aebbc6) background, plus composed vignettes.",
        },
        "assets": assets,
    }
    # PNGs in the folder that are not part of this pack (added by other tools/agents) are
    # recorded so the manifest still accounts for every PNG present on disk.
    external_pngs = sorted(p.name for p in WORLD_DIR.glob("*.png") if p.name not in images)
    manifest["external_files"] = [
        {"file": n, "note": "Present in this folder but not generated or managed by the IsoWorld pack."}
        for n in external_pngs
    ]
    report.append("External PNGs in folder (not part of this pack): " + (", ".join(external_pngs) if external_pngs else "none"))
    (WORLD_DIR / "manifest.json").write_text(json.dumps(manifest, indent=2, ensure_ascii=False), encoding="utf-8")

    # ---- preview ---------------------------------------------------------------
    try:
        import preview as PV
        preview_meta = {"TILE_ORDER": TILE_ORDER, "WALL_ORDER": WALL_ORDER,
                        "PROP_META": PROP_META, "SHEET_META": SHEET_META}
        sheet = PV.make_preview(images, preview_meta)
        sheet.save(PREVIEW_PATH, "PNG", optimize=False)
        report.append(f"Preview written: {PREVIEW_PATH.name} ({sheet.width}x{sheet.height})")
    except Exception as exc:  # keep the pack generation usable even if preview layout fails
        import traceback
        report.append("PREVIEW FAILED: " + repr(exc))
        report.append(traceback.format_exc())

    report.append(f"Manifest written: {WORLD_DIR / 'manifest.json'}")
    report.append(f"Manifest asset entries: {len(assets)}")
    CHECK_PATH.write_text("\n".join(report) + "\n", encoding="utf-8")
    print("\n".join(report))
    if problems or corner_problems or tile_problems or wall_problems or sheet_problems or non_palette or gate_fail:
        print("WARNING: self-check reported problems (see manifest_check.txt)")
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
