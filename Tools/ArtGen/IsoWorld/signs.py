"""Readable shop / landmark signs (2x1 props, 100x60, bottom-centre anchor).

Chinese lettering is rasterised from the bundled Ark Pixel 12px proportional
font (Tools/Fonts/ark-12-proportional/ark-pixel-12px-proportional-zh_hans.ttf,
SIL Open Font License - see OFL.txt next to the font).  The font is a native
1-bit pixel font, so glyphs are stamped pixel-exact with no anti-aliasing.
Icons, boards, posts, snow and icicles are hand-drawn with the normal palette
toolkit (original artwork).
"""

from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

from palette import *
from pixelkit import Canvas, rnd, bayer, dither, draw_text, text_width, add_outline
from iso import snoise, fbm
from propkit import prop, shadow_ellipse

_FONT_CANDIDATES = [
    Path(__file__).resolve().parents[2] / "Fonts" / "ark-12-proportional"
    / "ark-pixel-12px-proportional-zh_hans.ttf",
    Path(__file__).resolve().parents[3] / "Tools" / "Fonts" / "ark-12-proportional"
    / "ark-pixel-12px-proportional-zh_hans.ttf",
]

SIGN_W, SIGN_H = 100, 60
BOARD = (3, 4, 96, 40)          # x0, y0, x1, y1 of the painted board
PANEL = (7, 8, 92, 36)          # inner panel after 1px outline + 2px frame + 1px inset


def _font_path() -> Path:
    for p in _FONT_CANDIDATES:
        if p.exists():
            return p
    raise FileNotFoundError("Ark Pixel zh_hans font not found (Tools/Fonts/ark-12-proportional/)")


# The bundled Ark Pixel zh_hans build has no glyph for U+836F ("药"): the font's
# cmap only carries the traditional form U+85E5 ("藥").  To keep the requested
# simplified text "回春药房" intact, this one 11x11 glyph is hand-pixelled in the
# same 1px-stroke, 12px-advance style (top radical 艹 + 约).  Every other glyph
# comes straight from the font.
CUSTOM_GLYPHS = {
    "药": [
        "...#...#...",
        "###########",
        "...#...#...",
        ".#...#.....",
        "#....######",
        "#.#.......#",
        ".#....#...#",
        "#......##.#",
        "###.....#.#",
        "..#.......#",
        "##......##.",
    ],
}


def text_mask(text: str, size: int = 12) -> Image.Image:
    """Rasterise CJK text with the bundled 1-bit pixel font, cropped to its ink box.

    Glyphs are composed per character (advance from the font, ink rows aligned)
    so the hand-pixelled "药" override can sit seamlessly among font glyphs.
    """
    font = ImageFont.truetype(str(_font_path()), size)
    if size != 12:
        tmp = Image.new("L", (240, 44), 0)
        ImageDraw.Draw(tmp).text((4, 4), text, font=font, fill=255)
        bbox = tmp.getbbox()
        if bbox is None:
            raise ValueError(f"empty text mask for {text!r}")
        return tmp.crop(bbox)
    glyphs = []
    for ch in text:
        adv = int(round(font.getlength(ch))) or 12
        if ch in CUSTOM_GLYPHS:
            g = Image.new("L", (adv, 16), 0)
            gp = g.load()
            rows = CUSTOM_GLYPHS[ch]
            for j, row in enumerate(rows):
                for i, bit in enumerate(row):
                    if bit == "#" and i < adv:
                        gp[i, j + 3] = 255
        else:
            tmp = Image.new("L", (20, 20), 0)
            ImageDraw.Draw(tmp).text((2, 2), ch, font=font, fill=255)
            g = tmp.crop((2, 2, 2 + adv, 18))
        glyphs.append((adv, g))
    total_w = sum(a for a, _ in glyphs)
    out = Image.new("L", (total_w, 16), 0)
    x = 0
    for adv, g in glyphs:
        out.paste(g, (x, 0))
        x += adv
    bbox = out.getbbox()
    if bbox is None:
        raise ValueError(f"empty text mask for {text!r}")
    return out.crop(bbox)


def stamp_mask(cv: Canvas, mask: Image.Image, x: int, y: int, color, shadow=None, threshold: int = 128):
    px = mask.load()
    w, h = mask.size
    if shadow is not None:
        for j in range(h):
            for i in range(w):
                if px[i, j] >= threshold:
                    cv.put(x + i + 1, y + j + 1, shadow)
    for j in range(h):
        for i in range(w):
            if px[i, j] >= threshold:
                cv.put(x + i, y + j, color)


# --------------------------------------------------------------------------- #
#  18 x 18 icons (original pixel drawings)
# --------------------------------------------------------------------------- #
def icon_pharmacy() -> Canvas:
    """White roundel with a green medical cross."""
    cv = Canvas(18, 18)
    cv.fill_ellipse(9, 9, 8.6, 8.6, OUTLINE)
    cv.fill_ellipse(9, 9, 7.5, 7.5, SNOW_HI)
    # soft shade on the lower-right of the roundel
    for y in range(18):
        for x in range(18):
            if cv.get(x, y)[:3] == SNOW_HI[:3]:
                d = (x + 0.5 - 9) * 0.75 + (y + 0.5 - 9)
                if d > 4.2 and bayer(x, y, 1, 2) < 0.7:
                    cv.put(x, y, SNOW_DIM if d > 5.6 else SNOW_MID)
    # green cross: vertical bar x 7..10 y 2..15, horizontal bar x 2..15 y 7..10
    for y in range(2, 16):
        for x in range(7, 11):
            c = GREEN_HI
            if x >= 9:
                c = GREEN
            if x == 10:
                c = GREEN_D
            cv.put(x, y, c)
    for y in range(7, 11):
        for x in range(2, 16):
            c = OLIVE_HI if y == 7 else GREEN_HI
            if y >= 9:
                c = GREEN
            if y == 10:
                c = GREEN_D
            cv.put(x, y, c)
    # crisp highlight on the top-left faces of the cross
    for (x, y) in [(7, 2), (8, 2), (2, 7), (3, 7), (4, 7), (5, 7), (11, 8), (12, 7), (13, 7), (14, 7), (7, 11), (8, 11), (9, 11), (10, 11)]:
        cv.put(x, y, OLIVE_HI)
    return cv


def icon_bakery() -> Canvas:
    """Rye loaf with scoring slashes and a wheat stalk."""
    cv = Canvas(18, 18)
    # loaf outline + crust
    cv.fill_ellipse(7.0, 11.4, 6.9, 5.0, WOOD_D)
    cv.fill_ellipse(7.0, 10.8, 6.2, 4.3, CARD)
    cv.fill_ellipse(6.4, 10.0, 4.8, 3.0, CARD_HI)
    # scoring slashes in warm amber
    for (x0, y0, x1, y1) in [(3, 9, 5, 12), (6, 8, 8, 11), (9, 9, 11, 11)]:
        cv.line(x0, y0, x1, y1, AMBER_HI, thick=1)
    for (x0, y0, x1, y1) in [(3, 10, 5, 13), (6, 9, 8, 12)]:
        cv.line(x0, y0, x1, y1, AMBER, thick=1)
    # wheat stalk on the right
    for y in range(3, 16):
        cv.put(14, y, AMBER if y % 3 else AMBER_HI)
    grains = [(12, 5, AMBER_HI), (16, 5, AMBER), (12, 8, AMBER_HI), (16, 8, AMBER),
              (12, 11, AMBER), (16, 11, AMBER_HI), (13, 3, AMBER_HI), (15, 3, AMBER),
              (14, 2, AMBER_HI), (13, 13, AMBER), (15, 13, AMBER)]
    for (x, y, c) in grains:
        cv.put(x, y, c)
    return cv


def icon_repair() -> Canvas:
    """Steel gear with a small amber wrench tucked into its lower-right."""
    cv = Canvas(18, 18)
    cx, cy = 8.0, 9.0
    # 8 teeth (outline blocks) around the gear
    import math
    for k in range(8):
        ang = k * math.pi / 4.0
        tx = cx + math.cos(ang) * 7.0
        ty = cy + math.sin(ang) * 7.0
        x0, y0 = int(round(tx - 1.5)), int(round(ty - 1.5))
        cv.fill_rect(x0, y0, x0 + 2, y0 + 2, OUTLINE)
        cv.fill_rect(x0 + 1, y0 + 1, x0 + 2, y0 + 2, METAL_HI if k in (3, 4, 5) else METAL)
    # gear disc
    cv.fill_ellipse(cx, cy, 6.9, 6.9, OUTLINE)
    cv.fill_ellipse(cx, cy, 6.0, 6.0, METAL_HI)
    for y in range(18):
        for x in range(18):
            if cv.get(x, y)[:3] == METAL_HI[:3]:
                d = (x + 0.5 - cx) * 0.8 + (y + 0.5 - cy)
                if d > 2.2 and bayer(x, y, 2, 1) < 0.65:
                    cv.put(x, y, METAL if d > 3.4 else METAL_HI)
                elif d < -3.2 and bayer(x, y, 1, 2) < 0.7:
                    cv.put(x, y, METAL_LT)
    # hub hole
    cv.fill_ellipse(cx, cy, 2.5, 2.5, OUTLINE)
    cv.fill_ellipse(cx, cy, 1.4, 1.4, SLATE_1)
    # amber wrench crossing the lower-right rim
    for i in range(7):
        x = 11 + i
        y = 15 - i
        cv.put(x + 1, y, OUTLINE)
        cv.put(x, y, AMBER_HI if i % 2 == 0 else AMBER)
        cv.put(x, y + 1, AMBER_D)
    # wrench jaw (open-end)
    for (x, y, c) in [(16, 8, OUTLINE), (17, 9, OUTLINE), (15, 7, AMBER_HI), (16, 7, AMBER), (15, 6, AMBER), (14, 7, AMBER_HI),
                      (16, 11, OUTLINE), (17, 12, OUTLINE), (15, 12, AMBER_HI), (16, 10, AMBER)]:
        cv.put(x, y, c)
    return cv


def icon_residential() -> Canvas:
    """Railway workers' apartment block: pale 5-storey slab with lit windows and a snow roof."""
    cv = Canvas(18, 18)
    # outline silhouette (stepped block)
    cv.fill_rect(2, 6, 16, 17, OUTLINE)
    cv.fill_rect(5, 3, 13, 17, OUTLINE)
    # walls
    cv.fill_rect(3, 7, 15, 16, SNOW_MID)
    cv.fill_rect(6, 4, 12, 16, SNOW_MID)
    # lit / dark windows
    for row, y in enumerate(range(8, 15, 2)):
        for col, x in enumerate(range(4, 15, 2)):
            if 6 <= x <= 12:
                c = GLASS_D if (row + col) % 3 else AMBER_HI
                cv.put(x, y, c)
                cv.put(x + 1, y, GLASS if c == GLASS_D else AMBER)
    # door
    cv.fill_rect(8, 14, 10, 16, WOOD_D)
    cv.put(10, 15, AMBER_D)
    # slight shading on the right side
    for y in range(4, 17):
        for x in (15, 16):
            c = cv.get(x, y)
            if c[:3] == SNOW_MID[:3]:
                cv.put(x, y, SNOW_DIM)
    # snow roof caps
    for x in range(5, 14):
        cv.put(x, 2, SNOW_HI)
        cv.put(x, 3, SNOW_MID)
    for x in range(2, 6):
        cv.put(x, 5, SNOW_HI)
        cv.put(x, 6, SNOW_DIM)
    for x in range(13, 17):
        cv.put(x, 5, SNOW_HI)
        cv.put(x, 6, SNOW_DIM)
    # ground line / rail sleepers
    cv.hline(2, 16, 17, OUTLINE)
    return cv


def icon_bus() -> Canvas:
    """Front view of a city bus (cream body, dark windscreen, amber headlights)."""
    cv = Canvas(18, 18)
    # body outline
    cv.fill_rect(1, 2, 17, 14, OUTLINE)
    cv.fill_rect(2, 3, 16, 13, SNOW_MID)
    # destination strip
    cv.fill_rect(3, 4, 15, 5, SLATE_1)
    cv.fill_rect(4, 4, 13, 4, AMBER_D)
    # windscreen
    cv.fill_rect(3, 6, 15, 9, GLASS_D)
    cv.fill_rect(4, 6, 14, 8, GLASS)
    cv.put(6, 7, GLASS_HI)
    cv.put(7, 7, GLASS_HI)
    cv.put(4, 6, GLASS_HI)
    cv.fill_rect(9, 6, 9, 9, SNOW_MID)  # centre pillar
    # headlights and grille
    cv.fill_rect(2, 10, 4, 11, AMBER_HI)
    cv.put(3, 11, AMBER)
    cv.fill_rect(13, 10, 15, 11, AMBER_HI)
    cv.put(14, 11, AMBER)
    cv.fill_rect(6, 10, 11, 11, SLATE_1)
    # bumper
    cv.hline(2, 16, 12, METAL_HI)
    cv.hline(2, 16, 13, METAL_D)
    # wheels
    for wx in (3, 12):
        cv.fill_rect(wx, 14, wx + 2, 16, OUTLINE)
        cv.fill_rect(wx + 1, 14, wx + 1, 15, SLATE_2)
    # side mirror ticks
    cv.put(0, 7, METAL_D)
    cv.put(0, 8, METAL_D)
    cv.put(17, 7, METAL_D)
    return cv


# --------------------------------------------------------------------------- #
#  sign specifications
# --------------------------------------------------------------------------- #
SIGN_SPECS = {
    "sign_pharmacy": dict(
        seed=2101, text="回春药房", latin="huichun pharmacy",
        text_color=SNOW_HI, text_shadow=GREEN_D,
        frame_hi=MASK_HI, frame=SNOW_DIM, frame_lo=CONCRETE, frame_inner=OUTLINE,
        panel_top=GREEN, panel_bottom=GREEN_D, stripe_col=GREEN_D, chip=GREEN_D, pinstripe=True,
        icon=icon_pharmacy, post_cols=(METAL_HI, METAL, METAL_D), bolts=True, weather=True,
        icon_note="white roundel with green medical cross",
    ),
    "sign_bakery": dict(
        seed=2111, text="旧面包店", latin="old bakery",
        text_color=FIRE, text_shadow=RUST_D,
        frame_hi=WOOD_LT, frame=WOOD_HI, frame_lo=WOOD, frame_inner=WOOD_D,
        panel_top=RUST, panel_bottom=RUST_D, stripe_col=RUST_D, chip=WOOD_D, pinstripe=False,
        icon=icon_bakery, post_cols=(WOOD_HI, WOOD, WOOD_D), bolts=True, weather=True,
        icon_note="rye loaf with scoring slashes and a wheat stalk",
    ),
    "sign_repair": dict(
        seed=2121, text="老郑修理铺", latin="Lao Zheng repair shop",
        text_color=SNOW_HI, text_shadow=OUTLINE,
        frame_hi=METAL_LT, frame=METAL_HI, frame_lo=METAL_D, frame_inner=OUTLINE,
        panel_top=SLATE_2, panel_bottom=SLATE_1, stripe_col=SLATE_1, chip=METAL, pinstripe=False,
        icon=icon_repair, post_cols=(METAL_HI, METAL, METAL_D), bolts=True, weather=True,
        hazard=True, icon_note="steel gear with an amber wrench",
    ),
    "sign_residential": dict(
        seed=2131, text="铁路家属楼", latin="railway workers' housing",
        text_color=SNOW_HI, text_shadow=GLASS_D,
        frame_hi=SNOW_HI, frame=SNOW_MID, frame_lo=SNOW_DIM, frame_inner=GLASS_D,
        panel_top=GLASS, panel_bottom=GLASS_D, stripe_col=GLASS_D, chip=RUST_D, pinstripe=False,
        icon=icon_residential, post_cols=(METAL_HI, METAL, METAL_D), bolts=True, weather=True,
        icon_note="pale apartment block with windows and a snowy roof",
    ),
    "sign_bus": dict(
        seed=2141, text="灰港公交", latin="Grey Harbour buses",
        text_color=SNOW_HI, text_shadow=SLATE_0,
        frame_hi=AMBER_HI, frame=AMBER, frame_lo=AMBER_D, frame_inner=OUTLINE,
        panel_top=TEAL_D, panel_bottom=SLATE_0, stripe_col=SLATE_1, chip=AMBER_D, pinstripe=True,
        icon=icon_bus, post_cols=(METAL_HI, METAL, METAL_D), bolts=True, weather=True,
        route="7", icon_note="front view of a city bus and a route plate '7'",
    ),
}


# --------------------------------------------------------------------------- #
#  sign builder
# --------------------------------------------------------------------------- #
def build_sign(spec: dict) -> Canvas:
    cv = Canvas(SIGN_W, SIGN_H)
    seed = spec["seed"]
    shadow_ellipse(cv, 51.0, 56.6, 33.0, 4.2, dens=0.55)

    # ---- concrete footings + snow ----
    for (fx0, fx1) in ((13, 25), (76, 88)):
        for y in range(54, 59):
            for x in range(fx0, fx1 + 1):
                if y == 58 and x in (fx0, fx1):
                    continue
                c = CONCRETE_D if bayer(x, y, 1, 2) < 0.6 else CONCRETE
                if y == 54:
                    c = CONCRETE_HI
                elif y == 58:
                    c = SLATE_1
                elif x < fx0 + 3:
                    c = CONCRETE_HI if y < 57 else CONCRETE
                cv.put(x, y, c)
        for x in range(fx0 - 1, fx1 + 2):
            if rnd(x, 1, seed + 3) < 0.7:
                cv.put(x, 53, SNOW_MID if bayer(x, 53, 2, 1) < 0.6 else SNOW_DIM)
                if rnd(x, 2, seed + 4) < 0.4:
                    cv.put(x, 52, SNOW_HI)

    # ---- posts ----
    ph, pm, pd = spec.get("post_cols", (METAL_HI, METAL, METAL_D))
    for px in (18, 80):
        for y in range(24, 55):
            cv.put(px, y, ph)
            cv.put(px + 1, y, pm)
            cv.put(px + 2, y, pd)
            if y > 46 and rnd(px, y, seed + 5) < 0.3:
                cv.put(px + 1, y, RUST_D if bayer(px, y, 1, 2) < 0.6 else RUST)

    # ---- board: outline, frame, inset, panel ----
    bx0, by0, bx1, by1 = BOARD
    px0, py0, px1, py1 = PANEL
    for y in range(by0, by1 + 1):
        for x in range(bx0, bx1 + 1):
            dx = min(x - bx0, bx1 - x)
            dy = min(y - by0, by1 - y)
            if dx == 0 or dy == 0:
                c = OUTLINE
            elif dx <= 2 or dy <= 2:
                if y == by0 + 1 or x == bx0 + 1:
                    c = spec["frame_hi"]
                elif y >= by1 - 2 or x >= bx1 - 2:
                    c = spec["frame_lo"]
                else:
                    c = spec["frame"]
                # wear / chips on the frame
                if spec.get("weather") and rnd(x, y, seed + 11) > 0.968:
                    c = spec.get("chip", spec["frame_lo"])
                # slight rain streaks on the lower frame
                if y >= by1 - 2 and x % 5 == 0 and bayer(x, y, 1, 2) < 0.4:
                    c = spec["frame_lo"]
            elif dx == 3 or dy == 3:
                c = spec["frame_inner"]
            else:
                mid = (py0 + py1) // 2
                c = spec["panel_top"] if y <= mid else spec["panel_bottom"]
                # faint painted pinstripe bands
                if spec.get("pinstripe") and (y - py0) % 6 == 3 and bayer(x, y, 1, 2) < 0.3:
                    c = spec["stripe_col"]
                # soft stains and wear
                if snoise(x * 0.35, y * 0.5, seed + 13, 7.0) > 0.66 and bayer(x, y, 2, 1) < 0.35:
                    c = spec["panel_bottom"]
                if snoise(x * 0.4 + 3.0, y * 0.5 + 2.0, seed + 17, 6.0) > 0.72 and bayer(x, y, 1, 3) < 0.25:
                    c = lighten(spec["panel_top"])
                # chipped enamel / paint at the panel corners
                if spec.get("weather") and (x - px0) + (y - py0) < 3 and rnd(x, y, seed + 19) < 0.6:
                    c = spec.get("chip", spec["panel_bottom"])
                if spec.get("weather") and (px1 - x) + (py1 - y) < 3 and rnd(x, y, seed + 21) < 0.5:
                    c = spec.get("chip", spec["panel_bottom"])
            cv.put(x, y, c)

    # ---- bolts on the frame corners ----
    if spec.get("bolts", True):
        for (bx, by) in [(bx0 + 2, by0 + 2), (bx1 - 3, by0 + 2), (bx0 + 2, by1 - 3), (bx1 - 3, by1 - 3)]:
            cv.put(bx, by, METAL_HI)
            cv.put(bx + 1, by, METAL)
            cv.put(bx, by + 1, METAL)
            cv.put(bx + 1, by + 1, METAL_D)

    # ---- optional hazard strip along the bottom of the panel (repair shop) ----
    if spec.get("hazard"):
        for x in range(px0 + 1, px1):
            for y in (py1 - 1, py1):
                stripe = ((x + y) // 3) % 2 == 0
                c = AMBER_D if stripe else NIGHT
                if stripe and x % 3 == 0:
                    c = AMBER
                if rnd(x, y, seed + 31) < 0.16:
                    c = spec["panel_bottom"]
                cv.put(x, y, c)

    # ---- content: icon + Chinese text (+ optional route plate) ----
    text = spec["text"]
    tm = text_mask(text)
    iw = 18
    tw, th = tm.size
    route = spec.get("route")
    total = iw + 4 + tw + ((4 + 11) if route else 0)
    start_x = px0 + (px1 - px0 + 1 - total) // 2
    cy_mid = (py0 + py1) // 2
    icon = spec["icon"]()
    cv_area = Canvas(18, 18)
    cv_area.blit(icon)
    cv.blit(cv_area, start_x, cy_mid - 9)
    tx = start_x + iw + 4
    ty = cy_mid - th // 2
    stamp_mask(cv, tm, tx, ty, spec["text_color"], shadow=spec["text_shadow"])
    if route:
        rx = tx + tw + 4
        # amber route plate with a dark numeral (2x 3x5 pixel font)
        rx0, ry0, rx1, ry1 = rx, cy_mid - 8, rx + 10, cy_mid + 7
        for y in range(ry0, ry1 + 1):
            for x in range(rx0, rx1 + 1):
                if x in (rx0, rx1) or y in (ry0, ry1):
                    c = OUTLINE
                elif y == ry0 + 1 or x == rx0 + 1:
                    c = AMBER_HI
                elif y == ry1 - 1 or x == rx1 - 1:
                    c = AMBER
                else:
                    c = AMBER if bayer(x, y, 1, 2) < 0.6 else AMBER_HI
                cv.put(x, y, c)
        # numeral, 3x5 font at 2x, centred
        dw = text_width(route, 2, spacing=1)
        draw_text(cv, rx0 + (11 - dw) // 2, ry0 + 4, route, NIGHT, scale=2, spacing=1)

    # ---- snow cap on top of the board ----
    for x in range(bx0, bx1 + 1):
        n = snoise(x * 0.45, 1.0, seed + 41, 5.0)
        hgt = 1 + (1 if n > 0.42 else 0) + (1 if n > 0.68 else 0)
        for k in range(hgt):
            y = by0 - 1 - k
            if y < 0:
                continue
            if k == hgt - 1:
                c = SNOW_HI
            elif k == 0:
                c = SNOW_MID if bayer(x, y, 2, 1) < 0.7 else SNOW_DIM
            else:
                c = SNOW_MID
            cv.put(x, y, c)
        # snow spilling one pixel onto the top frame
        if n > 0.55 and bayer(x, by0, 1, 3) < 0.45:
            cv.put(x, by0, SNOW_DIM)
            cv.put(x, by0 + 1, SNOW_MID if bayer(x, by0 + 1, 2, 2) < 0.5 else SNOW_DIM)

    # ---- icicles under the board (not over the posts) ----
    for ix in (7, 12, 24, 31, 38, 45, 53, 60, 67, 74, 87, 92):
        ln = 1 + int(rnd(ix, 5, seed + 43) * 3)
        for k in range(ln):
            if ix in (18, 19, 20, 80, 81, 82):
                continue
            c = ICE_HI if k == 0 else (GLASS_HI if k < ln - 1 or ln <= 2 else ICE)
            cv.put(ix, by1 + 1 + k, c)

    # ---- snow crumbs on the ground between the posts ----
    for i in range(14):
        x = 26 + int(rnd(i, 1, seed + 47) * 50)
        y = 57 + (1 if i % 3 == 0 else 0)
        cv.put(x, y, SNOW_DIM if i % 2 else SNOW_MID)

    add_outline(cv, OUTLINE, alpha_min=215)
    return cv


# register the five signs as props
for _name, _spec in SIGN_SPECS.items():
    def _make(spec=_spec):
        def fn():
            return build_sign(spec)
        return fn
    prop(_name)(_make())
