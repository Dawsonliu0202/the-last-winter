"""Limited palette for the Concrete Winter isometric world pack.

Every colour used by the pixel art is declared here (alpha variants of these
colours are only allowed in FX sprites).  Anchor colours from the art brief:
night #10161d, slate #1c2732 / #2b3a47 / #42535f, snow #aebbc6 / #dbe5e8 /
#f4f6f2, rust #6e3e2c, red #b23d2b, amber #e08a2e / #ffbb5c, fire #ffe7a0,
moss/coat green #394a35.
"""

from __future__ import annotations

import re


def hexc(h: str, a: int = 255) -> tuple[int, int, int, int]:
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


_RAW = {
    # ---- night / outline / slate ------------------------------------------
    "NIGHT": "#10161d",
    "OUTLINE": "#090d12",
    "SLATE_0": "#1c2732",
    "SLATE_1": "#2b3a47",
    "SLATE_2": "#42535f",
    "SLATE_3": "#5b6f7d",
    "SLATE_4": "#7d909c",
    # ---- concrete ---------------------------------------------------------
    "CONCRETE_D": "#37454f",
    "CONCRETE": "#55666f",
    "CONCRETE_HI": "#76868d",
    "CONCRETE_LT": "#97a3a4",
    # ---- snow -------------------------------------------------------------
    "SNOW_SH": "#7f91a0",
    "SNOW_DIM": "#aebbc6",
    "SNOW_MID": "#dbe5e8",
    "SNOW_HI": "#f4f6f2",
    # ---- rust / brick -----------------------------------------------------
    "RUST_D": "#4a2a1e",
    "RUST": "#6e3e2c",
    "RUST_HI": "#905638",
    # ---- red --------------------------------------------------------------
    "RED_D": "#6f241b",
    "RED": "#b23d2b",
    "RED_HI": "#d6553c",
    # ---- amber / firelight (only saturated warm accent) --------------------
    "AMBER_D": "#8f4f1c",
    "AMBER": "#e08a2e",
    "AMBER_HI": "#ffbb5c",
    "FIRE": "#ffe7a0",
    # ---- moss / coat green -------------------------------------------------
    "GREEN_D": "#263322",
    "GREEN": "#394a35",
    "GREEN_HI": "#4e6246",
    "OLIVE": "#63704a",
    "OLIVE_HI": "#82875a",
    # ---- wood / cardboard --------------------------------------------------
    "WOOD_D": "#3a2a20",
    "WOOD": "#5a4131",
    "WOOD_HI": "#7c5c40",
    "WOOD_LT": "#9c7c54",
    "CARD_D": "#5d4632",
    "CARD": "#8a6746",
    "CARD_HI": "#ad895e",
    # ---- metal -------------------------------------------------------------
    "METAL_D": "#1d262d",
    "METAL": "#3c4953",
    "METAL_HI": "#667985",
    "METAL_LT": "#93a3ad",
    "STEEL_HI": "#c3ced2",
    # ---- skin / mask / plaster --------------------------------------------
    "SKIN_D": "#7d5f50",
    "SKIN": "#a8836c",
    "SKIN_HI": "#c7a58c",
    "MASK_SH": "#9aa3aa",
    "MASK": "#cfd3d0",
    "MASK_HI": "#f0efe8",
    "PLASTER_D": "#6c7070",
    "PLASTER": "#94978e",
    "PLASTER_HI": "#b3b5a6",
    # ---- cold glass / ice ---------------------------------------------------
    "GLASS_D": "#15212a",
    "GLASS": "#243a47",
    "GLASS_HI": "#5f8797",
    "ICE_D": "#3f6274",
    "ICE": "#6f9aa8",
    "ICE_HI": "#b6d6da",
    # ---- warm interior glass -------------------------------------------------
    "WARM_D": "#5e3519",
    "WARM": "#9c5c26",
    "WARM_HI": "#d07f2e",
    "WARM_GLOW": "#ffbb5c",
    "WARM_CORE": "#ffe7a0",
    # ---- misc ----------------------------------------------------------------
    "TEAL_D": "#1f3134",
    "TEAL": "#35575a",
}

PALETTE_HEX = dict(_RAW)

# expose every colour as a module level RGBA tuple: palette.NIGHT etc.
globals().update({name: hexc(value) for name, value in _RAW.items()})
ALL = {name: hexc(value) for name, value in _RAW.items()}
CLEAR = (0, 0, 0, 0)


def with_alpha(color: tuple[int, int, int, int], a: int) -> tuple[int, int, int, int]:
    return (color[0], color[1], color[2], a)


def mix(a: tuple[int, int, int, int], b: tuple[int, int, int, int], t: float) -> tuple[int, int, int, int]:
    """Blend two palette colours (only for very small hand-picked accents)."""
    return (
        int(round(a[0] + (b[0] - a[0]) * t)),
        int(round(a[1] + (b[1] - a[1]) * t)),
        int(round(a[2] + (b[2] - a[2]) * t)),
        255,
    )


# ---------- hand-picked neighbouring palette steps for shading -------------
_DARKEN_HEX = {
    "OUTLINE": "OUTLINE", "NIGHT": "OUTLINE",
    "SLATE_0": "NIGHT", "SLATE_1": "SLATE_0", "SLATE_2": "SLATE_1",
    "SLATE_3": "SLATE_2", "SLATE_4": "SLATE_3",
    "CONCRETE_LT": "CONCRETE_HI", "CONCRETE_HI": "CONCRETE",
    "CONCRETE": "CONCRETE_D", "CONCRETE_D": "SLATE_2",
    "SNOW_HI": "SNOW_MID", "SNOW_MID": "SNOW_DIM", "SNOW_DIM": "SNOW_SH", "SNOW_SH": "SNOW_SH",
    "RUST_HI": "RUST", "RUST": "RUST_D", "RUST_D": "WOOD_D",
    "RED_HI": "RED", "RED": "RED_D", "RED_D": "RUST_D",
    "AMBER_HI": "AMBER", "AMBER": "AMBER_D", "AMBER_D": "WARM_D",
    "FIRE": "AMBER_HI",
    "GREEN_HI": "GREEN", "GREEN": "GREEN_D", "GREEN_D": "OUTLINE",
    "OLIVE_HI": "OLIVE", "OLIVE": "GREEN_HI",
    "WOOD_LT": "WOOD_HI", "WOOD_HI": "WOOD", "WOOD": "WOOD_D", "WOOD_D": "OUTLINE",
    "CARD_HI": "CARD", "CARD": "CARD_D", "CARD_D": "WOOD_D",
    "METAL_LT": "METAL_HI", "METAL_HI": "METAL", "METAL": "METAL_D", "METAL_D": "OUTLINE",
    "STEEL_HI": "METAL_LT",
    "MASK_HI": "MASK", "MASK": "MASK_SH", "MASK_SH": "SLATE_3",
    "SKIN_HI": "SKIN", "SKIN": "SKIN_D", "SKIN_D": "WOOD_D",
    "PLASTER_HI": "PLASTER", "PLASTER": "PLASTER_D", "PLASTER_D": "CONCRETE_D",
    "GLASS_HI": "GLASS", "GLASS": "GLASS_D", "GLASS_D": "NIGHT",
    "ICE_HI": "ICE", "ICE": "ICE_D", "ICE_D": "GLASS",
    "WARM_D": "RUST_D", "WARM": "WARM_D", "WARM_HI": "WARM",
    "WARM_GLOW": "WARM_HI", "WARM_CORE": "WARM_GLOW",
    "TEAL": "TEAL_D", "TEAL_D": "OUTLINE",
}
_LIGHTEN_HEX = {
    "OUTLINE": "NIGHT", "NIGHT": "SLATE_1",
    "SLATE_0": "SLATE_1", "SLATE_1": "SLATE_2", "SLATE_2": "SLATE_3",
    "SLATE_3": "SLATE_4", "SLATE_4": "CONCRETE_LT",
    "CONCRETE_D": "CONCRETE", "CONCRETE": "CONCRETE_HI",
    "CONCRETE_HI": "CONCRETE_LT", "CONCRETE_LT": "SNOW_DIM",
    "SNOW_SH": "SNOW_DIM", "SNOW_DIM": "SNOW_MID", "SNOW_MID": "SNOW_HI", "SNOW_HI": "SNOW_HI",
    "RUST_D": "RUST", "RUST": "RUST_HI", "RUST_HI": "RUST_HI",
    "RED_D": "RED", "RED": "RED_HI", "RED_HI": "RED_HI",
    "AMBER_D": "AMBER", "AMBER": "AMBER_HI", "AMBER_HI": "FIRE", "FIRE": "FIRE",
    "GREEN_D": "GREEN", "GREEN": "GREEN_HI", "GREEN_HI": "OLIVE",
    "OLIVE": "OLIVE_HI", "OLIVE_HI": "SNOW_DIM",
    "WOOD_D": "WOOD", "WOOD": "WOOD_HI", "WOOD_HI": "WOOD_LT", "WOOD_LT": "WOOD_LT",
    "CARD_D": "CARD", "CARD": "CARD_HI", "CARD_HI": "CARD_HI",
    "METAL_D": "METAL", "METAL": "METAL_HI", "METAL_HI": "METAL_LT", "METAL_LT": "STEEL_HI",
    "STEEL_HI": "STEEL_HI",
    "SKIN_D": "SKIN", "SKIN": "SKIN_HI", "SKIN_HI": "SKIN_HI",
    "MASK_SH": "MASK", "MASK": "MASK_HI", "MASK_HI": "SNOW_HI",
    "PLASTER_D": "PLASTER", "PLASTER": "PLASTER_HI", "PLASTER_HI": "SNOW_DIM",
    "GLASS_D": "GLASS", "GLASS": "GLASS_HI", "GLASS_HI": "ICE_HI",
    "ICE_D": "ICE", "ICE": "ICE_HI", "ICE_HI": "SNOW_MID",
    "WARM_D": "WARM", "WARM": "WARM_HI", "WARM_HI": "WARM_GLOW",
    "WARM_GLOW": "WARM_CORE", "WARM_CORE": "WARM_CORE",
    "TEAL_D": "TEAL", "TEAL": "GLASS_HI",
}
_DARKEN = {hexc(_RAW[k]): hexc(_RAW[v]) for k, v in _DARKEN_HEX.items()}
_LIGHTEN = {hexc(_RAW[k]): hexc(_RAW[v]) for k, v in _LIGHTEN_HEX.items()}


def darken(c: tuple[int, int, int, int]) -> tuple[int, int, int, int]:
    """One hand-picked step darker in the palette (shaded right-hand faces)."""
    return _DARKEN.get((c[0], c[1], c[2], 255), c)


def lighten(c: tuple[int, int, int, int]) -> tuple[int, int, int, int]:
    """One hand-picked step lighter in the palette (lit edges / highlights)."""
    return _LIGHTEN.get((c[0], c[1], c[2], 255), c)
