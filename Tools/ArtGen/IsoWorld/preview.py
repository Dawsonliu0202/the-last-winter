"""Contact-sheet preview builder for the IsoWorld pack.

Composes Tools/ArtGen/IsoWorld/preview.png: every tile / wall / prop / FX
sprite on a dark (#10161d) and a snow (#aebbc6) background, full character
sheets plus zoomed frames on both backgrounds, and two composed vignettes
built from the pack itself.
"""

from __future__ import annotations

from PIL import Image

from palette import CLEAR, OUTLINE, SNOW_MID, SNOW_DIM, SNOW_SH, SLATE_0, SLATE_1, SLATE_2, SNOW_HI, AMBER_HI, NIGHT
from pixelkit import Canvas, draw_text, text_width, rnd

DARK = (16, 22, 29)
SNOW = (174, 187, 198)
SHEET_BG = (10, 13, 17)
TITLE_C = (255, 187, 92)
LABEL_C = (219, 229, 232)
SUB_C = (157, 176, 188)
WIDTH = 1800
MARGIN = 24
CONTENT_W = WIDTH - 2 * MARGIN
GAP = 12


# --------------------------------------------------------------------------- #
#  basic helpers
# --------------------------------------------------------------------------- #
def text_img(text, color, scale=1):
    tw = max(1, text_width(text, scale))
    c = Canvas(tw + 2, 5 * scale + 2)
    draw_text(c, 1, 1, text, (color[0], color[1], color[2], 255), scale=scale)
    return c.img


def panel(img, scale, bg):
    up = img.resize((img.width * scale, img.height * scale), Image.NEAREST)
    p = Image.new("RGB", (up.width + 12, up.height + 12), bg)
    p.paste(up, (6, 6), up)
    return p


def asset_cell(img, label, scale=2):
    d = panel(img, scale, DARK)
    s = panel(img, scale, SNOW)
    lab = text_img(label, LABEL_C, 1)
    cw = max(d.width, lab.width)
    ch = lab.height + 2 + d.height + 6 + s.height
    cell = Image.new("RGB", (cw, ch), SHEET_BG)
    cell.paste(lab, (2, 0), lab)
    cell.paste(d, (0, lab.height + 2))
    cell.paste(s, (0, lab.height + 2 + d.height + 6))
    return cell


def flow(cells, max_w=CONTENT_W, gap=GAP):
    rows = []
    cur = []
    wsum = 0
    for c in cells:
        add = c.width + (gap if cur else 0)
        if cur and wsum + add > max_w:
            rows.append(cur)
            cur = [c]
            wsum = c.width
        else:
            cur.append(c)
            wsum += add
    if cur:
        rows.append(cur)
    height = sum(max(c.height for c in r) for r in rows) + gap * max(0, len(rows) - 1)
    out = Image.new("RGB", (max_w, height), SHEET_BG)
    y = 0
    for r in rows:
        x = 0
        for c in r:
            out.paste(c, (x, y))
            x += c.width + gap
        y += max(c.height for c in r) + gap
    return out


def section(title, body, subtitle=None):
    head_h = 36
    img = Image.new("RGB", (CONTENT_W, head_h + body.height + 16), SHEET_BG)
    strip = Image.new("RGB", (CONTENT_W, head_h - 6), (22, 29, 38))
    img.paste(strip, (0, 0))
    # amber accent line
    img.paste(Image.new("RGB", (CONTENT_W, 2), (224, 138, 46)), (0, head_h - 6))
    ti = text_img(title, TITLE_C, 2)
    img.paste(ti, (6, 4), ti)
    if subtitle:
        si = text_img(subtitle, SUB_C, 1)
        img.paste(si, (CONTENT_W - 8 - si.width, 9), si)
    img.paste(body, (0, head_h))
    return img


def stack(parts, gap=10):
    h = sum(p.height for p in parts) + gap * (len(parts) - 1)
    out = Image.new("RGB", (WIDTH, h), SHEET_BG)
    y = 0
    for p in parts:
        out.paste(p, (0 if p.width >= WIDTH else MARGIN, y))
        y += p.height + gap
    return out


def blit_rgba(dst: Image.Image, src: Image.Image, x: int, y: int):
    x, y = int(round(x)), int(round(y))
    x0, y0 = max(0, x), max(0, y)
    x1, y1 = min(dst.width, x + src.width), min(dst.height, y + src.height)
    if x1 <= x0 or y1 <= y0:
        return
    crop = src.crop((x0 - x, y0 - y, x1 - x, y1 - y))
    box = dst.crop((x0, y0, x1, y1))
    dst.paste(Image.alpha_composite(box, crop), (x0, y0))


# --------------------------------------------------------------------------- #
#  sections
# --------------------------------------------------------------------------- #
def tiles_section(images, meta):
    cells = []
    for name in meta["TILE_ORDER"]:
        cells.append(asset_cell(images[name + ".png"], name, scale=3))
    body = flow(cells)
    return section("TILES  -  64x32 iso diamonds (dark / snow)", body,
                   "2:1 staircase, opaque interior, transparent corners")


def walls_section(images, meta):
    cells = []
    for name in meta["WALL_ORDER"]:
        cells.append(asset_cell(images[name + ".png"], name, scale=2))
    body = flow(cells)
    return section("WALLS & DOORS  -  64x104 blocks (top cap + 72 px faces)", body,
                   "SW face lit / SE face shaded, base tip (32,103) image px")


def props_section(images, meta):
    order = list(meta["PROP_META"])
    cells = []
    for name in order:
        scale = 2
        cells.append(asset_cell(images[name + ".png"], name, scale=scale))
    body = flow(cells)
    return section("PROPS  -  anchor = bottom-centre pixel", body,
                   "top panel: dark background, bottom panel: snow background")


def fx_section(images):
    cells = []
    for name, (_, _, _) in [("fx_glow", ("fx", "", ""))]:
        pass
    spec = [
        ("prop_fire_barrel", 2), ("prop_fire_flame_0", 4), ("prop_fire_flame_1", 4),
        ("prop_fire_flame_2", 4), ("prop_fire_flame_3", 4),
        ("fx_selection_ring", 4), ("fx_glow", 2), ("fx_snowflake", 10), ("fx_smoke_puff", 4),
    ]
    for name, sc in spec:
        cells.append(asset_cell(images[name + ".png"], name, scale=sc))
    body = flow(cells)
    return section("FIRE, FX & PICKUPS", body, "flame frames 32x40, overlay at (32,60) on the barrel")


def _zoom_frames(meta, img):
    if meta["character"] == "dog":
        cells = [(0, 0), (0, 1), (0, 2), (0, 3), (0, 4), (0, 5), (0, 6), (0, 7)]
        labels = ["S walk0", "S walk1", "S walk2", "S walk3", "S idle", "S alert", "S wag", "S bark"]
        scale = 3
    else:
        cells = [(0, 0), (0, 1), (0, 2), (0, 3), (0, 5), (0, 6), (0, 7), (2, 2)]
        labels = ["S walk0", "S walk1", "S walk2", "S walk3", "S walk5", "S idle", "S work", "W walk2"]
        scale = 2
    cw, ch = meta["cell"]
    fw, fh = cw * scale + 4, ch * scale + 4
    head = max(text_width(t, 1) for t in labels) + 8
    col_w = max(fw, head)
    out = Image.new("RGB", (col_w * len(cells) + 4, 16 + fh * 2 + 8), SHEET_BG)
    for i, (r, c) in enumerate(cells):
        lab = text_img(labels[i], LABEL_C, 1)
        out.paste(lab, (i * col_w + 2, 1), lab)
        crop = img.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch))
        up = crop.resize((cw * scale, ch * scale), Image.NEAREST)
        for row, bg in enumerate((DARK, SNOW)):
            p = Image.new("RGB", (fw, fh), bg)
            p.paste(up, (2, 2), up)
            out.paste(p, (i * col_w, 16 + row * (fh + 4)))
    return out


def characters_section(images, meta):
    parts = [section("CHARACTER SHEETS  -  rows: S, SW, W, NW, N, NE, E, SE", Image.new("RGB", (CONTENT_W, 8), SHEET_BG),
                     "full sheets on dark + snow, zoomed key frames below")]
    for meta in meta["SHEET_META"]:
        img = images[meta["file"]]
        # full sheets
        d = panel(img, 1, DARK)
        s = panel(img, 1, SNOW)
        lab = text_img(f"{meta['file']}  ({img.width}x{img.height}, cell {meta['cell'][0]}x{meta['cell'][1]}, 8x8)", LABEL_C, 1)
        full = Image.new("RGB", (max(d.width * 2 + GAP, lab.width), lab.height + 2 + d.height), SHEET_BG)
        full.paste(lab, (2, 0), lab)
        full.paste(d, (0, lab.height + 2))
        full.paste(s, (d.width + GAP, lab.height + 2))
        # zoom strip
        z = _zoom_frames(meta, img)
        note = text_img(meta["columns"].__str__(), SUB_C, 1)
        w = max(full.width, z.width, note.width)
        block = Image.new("RGB", (w, full.height + 8 + z.height + 16), SHEET_BG)
        block.paste(full, (0, 0))
        block.paste(z, (0, full.height + 8))
        block.paste(note, (2, full.height + 8 + z.height + 2), note)
        parts.append(block)
    return stack(parts, gap=8)


# --------------------------------------------------------------------------- #
#  vignettes (composed sample scenes)
# --------------------------------------------------------------------------- #
def _skyline(scene, mode, y_base, seed):
    """Simple far-off building silhouettes for composition flavour."""
    w, h = scene.size
    if mode == "night":
        cols = [(28, 39, 50), (23, 33, 43), (34, 46, 56)]
        win = [(255, 187, 92), (224, 138, 46), (255, 231, 160)]
        draw = Image.new("RGBA", scene.size, (0, 0, 0, 0))
        px = draw.load()
        x = 20
        while x < w - 40:
            bw = 34 + int(rnd(x, 1, seed) * 60)
            bh = 40 + int(rnd(x, 2, seed) * 110)
            col = cols[int(rnd(x, 3, seed) * len(cols))]
            for yy in range(y_base - bh, y_base):
                for xx in range(x, min(w, x + bw)):
                    px[xx, yy] = col + (255,)
            # roof snow line
            for xx in range(x, min(w, x + bw)):
                if rnd(xx, x, seed + 5) < 0.8:
                    px[xx, y_base - bh] = (110, 127, 141, 255)
            # windows
            for wy in range(y_base - bh + 6, y_base - 6, 8):
                for wx in range(x + 4, min(w, x + bw) - 3, 6):
                    if rnd(wx, wy, seed + 7) < 0.32:
                        c = win[int(rnd(wx, wy, seed + 9) * len(win))]
                        for dy in (0, 1):
                            for dx in (0, 1, 2):
                                px[wx + dx, wy + dy] = c + (255,)
            x += bw + 8 + int(rnd(x, 4, seed) * 18)
        scene.alpha_composite(draw)
    else:
        cols = [(140, 156, 168), (125, 143, 156), (158, 172, 180)]
        draw = Image.new("RGBA", scene.size, (0, 0, 0, 0))
        px = draw.load()
        x = 16
        while x < w - 40:
            bw = 40 + int(rnd(x, 1, seed) * 70)
            bh = 30 + int(rnd(x, 2, seed) * 90)
            col = cols[int(rnd(x, 3, seed) * len(cols))]
            for yy in range(y_base - bh, y_base):
                for xx in range(x, min(w, x + bw)):
                    px[xx, yy] = col + (255,)
            for xx in range(x, min(w, x + bw)):
                for dy in (0, 1, 2, 3):
                    if rnd(xx, dy, seed + 5) < 0.85:
                        px[xx, y_base - bh + dy] = ((219, 229, 232) if dy else (244, 246, 242)) + (255,)
            x += bw + 10 + int(rnd(x, 4, seed) * 20)
        scene.alpha_composite(draw)


def _snowfall(scene, count, seed, mode="night"):
    px = scene.load()
    for i in range(count):
        x = int(rnd(i, 1, seed) * scene.width)
        y = int(rnd(i, 2, seed) * scene.height)
        c = (219, 229, 232, 255) if i % 3 else (174, 187, 198, 255)
        if mode == "day":
            c = (244, 246, 242, 255) if i % 3 else (219, 229, 232, 255)
        px[x, y] = c
        if i % 5 == 0 and x + 1 < scene.width:
            px[x + 1, y] = c


def build_vignette(images, mode="night"):
    W_, H_ = 864, 552
    ox, oy = 432, 172 if mode == "night" else 178
    if mode == "night":
        scene = Image.new("RGBA", (W_, H_), DARK + (255,))
    else:
        scene = Image.new("RGBA", (W_, H_), SNOW + (255,))
    _skyline(scene, mode, 140 if mode == "night" else 150, 1201 if mode == "night" else 1307)

    def tile_xy(i, j):
        return ox + (i - j) * 32, oy + (i + j) * 16

    def put_sprite(img, x, y):
        blit_rgba(scene, img, x, y)

    def put_tile(i, j, name):
        x, y = tile_xy(i, j)
        put_sprite(images[name + ".png"], x, y)

    def put_wall(i, j, name):
        x, y = tile_xy(i, j)
        put_sprite(images[name + ".png"], x, y - 72)

    def put_prop_anchor(name, i, j, dx=0.0, dy=0.0):
        """prop anchor (bottom-centre) at the south tip of tile (i,j)."""
        tx, ty = tile_xy(i, j)
        gx, gy = tx + 32 + dx, ty + 32 + dy
        img = images[name + ".png"]
        put_sprite(img, gx - img.width // 2, gy - (img.height - 1))

    def put_actor(sheet, row, col, cw, ch, i, j, dx=0.0, dy=0.0, feet_y=None):
        tx, ty = tile_xy(i, j)
        gx, gy = tx + 32 + dx, ty + (18 if feet_y is None else feet_y) + dy
        img = images[sheet]
        crop = img.crop((col * cw, row * ch, (col + 1) * cw, (row + 1) * ch))
        put_sprite(crop, gx - cw // 2, gy - (ch - 5 if sheet != "dog_sheet.png" else ch - 3))

    # ---- ground tiles ----
    tiles = {}
    for i in range(10):
        for j in range(4, 10):
            if mode == "night":
                if j == 4:
                    tiles[(i, j)] = ["tile_sidewalk_a", "tile_sidewalk_b"][i % 2]
                elif j == 5:
                    tiles[(i, j)] = ["tile_road_a", "tile_road_b", "tile_road_a", "tile_road_c"][i % 4]
                elif j == 6:
                    tiles[(i, j)] = ["tile_road_c", "tile_road_a", "tile_road_b", "tile_road_a"][i % 4]
                elif j == 7:
                    tiles[(i, j)] = ["tile_sidewalk_b", "tile_sidewalk_a"][i % 2]
                elif j == 8:
                    tiles[(i, j)] = ["tile_snow_a", "tile_snow_b", "tile_snow_a", "tile_snow_c", "tile_snow_b"][i % 5]
                else:
                    tiles[(i, j)] = ["tile_snow_b", "tile_snow_a", "tile_snow_b", "tile_snow_c", "tile_snow_a"][i % 5]
            else:
                if j == 4:
                    tiles[(i, j)] = ["tile_sidewalk_a", "tile_sidewalk_b"][i % 2]
                elif j == 5:
                    tiles[(i, j)] = ["tile_snow_b", "tile_snow_dirt", "tile_snow_a", "tile_snow_b", "tile_snow_c"][i % 5]
                elif j == 6:
                    tiles[(i, j)] = ["tile_road_b", "tile_road_a", "tile_road_c", "tile_road_a"][i % 4]
                elif j == 7:
                    tiles[(i, j)] = ["tile_snow_dirt", "tile_snow_b", "tile_snow_a"][i % 3]
                elif j == 8:
                    tiles[(i, j)] = ["tile_snow_a", "tile_snow_c", "tile_snow_b"][i % 3]
                else:
                    tiles[(i, j)] = ["tile_snow_c", "tile_snow_b", "tile_snow_a"][i % 3]
    for (i, j) in sorted(tiles, key=lambda t: (t[0] + t[1], t[0])):
        put_tile(i, j, tiles[(i, j)])

    # ---- wall row at j=3 ----
    if mode == "night":
        row = ["wall_store_a", "wall_store_b", "door_store", "wall_store_a", "wall_store_b",
               "door_store", "wall_plaster_b", "wall_brick_c", "wall_plaster_a", "wall_concrete_a"]
    else:
        row = ["wall_brick_a", "wall_plaster_b", "door_wood", "wall_home_b", "wall_plaster_a",
               "door_wood", "wall_brick_c", "wall_home_b", "wall_brick_a", "wall_concrete_a"]
    for i, name in enumerate(row):
        put_wall(i, 3, name)

    # ---- props + actors (painter's order: ground y) ----
    acts = []

    def prop(name, i, j, dx=0.0, dy=0.0):
        acts.append((tile_xy(i, j)[1] + 32 + dy, 0, lambda: put_prop_anchor(name, i, j, dx, dy)))

    def actor(sheet, row_, col_, cw, ch, i, j, dx=0.0, dy=0.0, feet_y=None):
        acts.append((tile_xy(i, j)[1] + (18 if feet_y is None else feet_y) + dy, 1,
                     lambda: put_actor(sheet, row_, col_, cw, ch, i, j, dx, dy, feet_y)))

    if mode == "night":
        prop("prop_overpass_column", 0, 4, dx=-6)
        prop("prop_snowbank_a", 2, 8)
        prop("prop_bare_tree", 8, 8, dx=-4, dy=-2)
        prop("prop_snowbank_b", 5, 8, dx=0)
        prop("prop_scrap_pile", 7, 8, dx=2)
        prop("prop_trash_can", 0, 4, dx=22, dy=2)
        prop("prop_dumpster", 9, 4, dx=4)
        prop("sign_pharmacy", 2, 7, dx=6, dy=2)
        prop("prop_crate_a", 5, 7, dx=-8)
        prop("prop_crate_b", 6, 7, dx=-10, dy=2)
        prop("prop_streetlamp", 7, 4, dx=2)
        prop("prop_trashbags", 8, 4, dx=-2)
        prop("prop_abandoned_car", 4, 5, dx=6, dy=10)
        prop("prop_fire_barrel", 4, 4, dx=2, dy=-2)
        actor("hero_sheet.png", 0, 6, 64, 80, 5, 4, dx=-10, dy=0, feet_y=20)
        actor("laozhou_sheet.png", 0, 6, 64, 80, 2, 4, dx=4, dy=0, feet_y=24)
        actor("dog_sheet.png", 0, 4, 48, 40, 6, 4, dx=10, dy=0, feet_y=20)
    else:
        prop("prop_overpass_column", 0, 4, dx=-4)
        prop("prop_snowbank_a", 1, 5, dx=4)
        prop("prop_snowbank_b", 7, 5, dx=-2)
        prop("prop_bare_tree", 8, 4, dx=0)
        prop("prop_pallet", 9, 4, dx=-6)
        prop("prop_road_barrier", 3, 5, dx=-6, dy=6)
        prop("prop_scrap_pile", 6, 4, dx=-2)
        prop("prop_abandoned_car", 5, 6, dx=4, dy=8)
        prop("prop_trash_can", 8, 4, dx=20, dy=6)
        prop("sign_bakery", 2, 4, dx=14, dy=2)
        actor("laozhou_sheet.png", 7, 7, 64, 80, 5, 4, dx=14, dy=2, feet_y=20)
        actor("hero_sheet.png", 7, 2, 64, 80, 4, 5, dx=8, dy=0, feet_y=22)
        actor("dog_sheet.png", 7, 5, 48, 40, 6, 5, dx=14, dy=0, feet_y=22)
    acts.sort(key=lambda a: (a[0], a[1]))
    for _, _, fn in acts:
        fn()

    # fire barrel flame overlay + glow for the night scene
    if mode == "night":
        tx, ty = tile_xy(4, 4)
        bx, by = tx + 32 + 2, ty + 32 - 2  # barrel anchor position
        # flame frame bottom-center at (32,60) in barrel image pixels
        fx = bx - 32 + 16
        fy = by - 95 + (60 - 39)
        frame = images["prop_fire_flame_0.png"]
        blit_rgba(scene, frame, fx, fy)
        glow = images["fx_glow.png"]
        # centre the glow on the barrel mouth
        blit_rgba(scene, glow, bx - glow.width // 2 + 2, by - 95 + 44 - glow.height // 2)
        # re-draw the sprites standing in front of the glow so they stay crisp
        # (looks fine without; glow is mostly transparent at the edges)

    _snowfall(scene, 140 if mode == "night" else 60, 1501 if mode == "night" else 1607, mode)
    return scene.convert("RGB")


def vignettes_section(images):
    night = build_vignette(images, "night")
    day = build_vignette(images, "day")
    lab_n = text_img("Night street - store front, fire barrel, hero, Lao Zhou, dog", LABEL_C, 1)
    lab_d = text_img("Snow-day yard - scrap piles, snowbanks, barrier, signs", LABEL_C, 1)
    w = max(night.width * 2 + GAP, lab_n.width, lab_d.width)
    h = 16 + max(night.height, day.height)
    body = Image.new("RGB", (CONTENT_W, h + 26), SHEET_BG)
    body.paste(lab_n, (2, 0), lab_n)
    body.paste(night, (0, 14))
    body.paste(day, (night.width + GAP, 14))
    body.paste(lab_d, (night.width + GAP + 2, 0), lab_d)
    return section("SAMPLE VIGNETTES  -  composed from the pack at 1x", body,
                   "coherence check: tiles + walls + props + characters + fire FX")


# --------------------------------------------------------------------------- #
#  top level
# --------------------------------------------------------------------------- #
def make_preview(images, meta) -> Image.Image:
    parts = []
    # title block
    title = text_img("CONCRETE WINTER  /  ISOMETRIC WORLD PIXEL ART PACK", TITLE_C, 3)
    sub = text_img("dark + snow contact sheet  -  original procedural pixel art  -  32 px/m  -  no anti-aliasing", SUB_C, 1)
    n_tiles = len(meta["TILE_ORDER"])
    n_walls = len(meta["WALL_ORDER"])
    n_props = len(meta["PROP_META"])
    sub2 = text_img(f"{n_tiles} tiles 64x32  /  {n_walls} wall+door blocks 64x104  /  {n_props} props + 4 flame frames  /  3 character sheets  /  4 FX sprites", SUB_C, 1)
    head = Image.new("RGB", (WIDTH, 72), SHEET_BG)
    head.paste(title, (MARGIN, 8), title)
    head.paste(sub, (MARGIN, 32), sub)
    head.paste(sub2, (MARGIN, 46), sub2)
    parts.append(head)
    parts.append(tiles_section(images, meta))
    parts.append(walls_section(images, meta))
    parts.append(props_section(images, meta))
    parts.append(fx_section(images))
    parts.append(characters_section(images, meta))
    try:
        parts.append(vignettes_section(images))
    except Exception as exc:  # pragma: no cover
        import traceback
        err = Image.new("RGB", (CONTENT_W, 40), SHEET_BG)
        ti = text_img("vignette failed: " + repr(exc)[:120], (255, 120, 100), 1)
        err.paste(ti, (4, 4), ti)
        parts.append(err)
        print("VIGNETTE ERROR:", traceback.format_exc())
    return stack(parts, gap=14)
