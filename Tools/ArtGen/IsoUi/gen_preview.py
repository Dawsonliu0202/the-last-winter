#!/usr/bin/env python3
"""gen_preview.py — builds preview.png (comprehensive QA contact sheet) and focused qa_*.png sheets.

preview.png is 1760 x 2200: kit mock-ups on dark, the paper/map section, HUD icons + portraits at 2x,
and all 58 item icons at 2x split across dark and paper backgrounds.  All 9-slice panels in the mock-ups
are composed by TILING the real centre/edge tiles, so tileability is visually verified too.
"""

from __future__ import annotations

import math
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

import pixel_kit as pk
from pixel_kit import (
    AMBER, AMBER_DK, AMBER_HI, COLD_DK, COLD_HI, COLD_LT, FIRE, FONT_DIR, GEN_DIR, GLASS_HI, INK, INKB, INK0,
    INK_SOFT, PAPER0, PAPER1, PAPER2, PAPER_HI, PAPER_LO, RED, RED_DK, RED_LT, SNOW, STEEL0, STEEL1, STEEL2,
    STEEL3, STEEL_DEEP, STEEL_HI, alpha_mask, canvas, draw_text, font, hline, put, rect, solid, text_layer,
    text_size, vline,
)
from gen_icons import ICON_SPECS
from gen_items import EXTRA_IDS, REQUIRED_IDS

T = (0, 0, 0, 0)
W, H = 1760, 2410


# ---------------------------------------------------------------------------
# 9-slice composer (tiling) + small helpers
# ---------------------------------------------------------------------------


def _tile_region(dst, src, x0, y0, x1, y1):
    sw, sh = src.size
    if sw <= 0 or sh <= 0:
        return
    for yy in range(y0, y1, sh):
        for xx in range(x0, x1, sw):
            piece = src.crop((0, 0, min(sw, x1 - xx), min(sh, y1 - yy)))
            dst.alpha_composite(piece, (xx, yy))


def nine(img, border, w, h):
    """Compose a 9-slice at (w, h) by tiling centre and edge tiles (tests seamlessness visually)."""
    l, b, r, t = border
    iw, ih = img.size
    out = canvas(w, h)
    # corners
    out.alpha_composite(img.crop((0, 0, l, t)), (0, 0))
    out.alpha_composite(img.crop((iw - r, 0, iw, t)), (w - r, 0))
    out.alpha_composite(img.crop((0, ih - b, l, ih)), (0, h - b))
    out.alpha_composite(img.crop((iw - r, ih - b, iw, ih)), (w - r, h - b))
    # edges (tiled)
    _tile_region(out, img.crop((l, 0, iw - r, t)), l, 0, w - r, t)
    _tile_region(out, img.crop((l, ih - b, iw - r, ih)), l, h - b, w - r, h)
    _tile_region(out, img.crop((0, t, l, ih - b)), 0, t, l, h - b)
    _tile_region(out, img.crop((iw - r, t, iw, ih - b)), w - r, t, w, h - b)
    # centre
    _tile_region(out, img.crop((l, t, iw - r, ih - b)), l, t, w - r, h - b)
    return out


def _tint(img, color):
    r, g, b, a = img.split()
    r = r.point(lambda v: v * color[0] // 255)
    g = g.point(lambda v: v * color[1] // 255)
    b = b.point(lambda v: v * color[2] // 255)
    return Image.merge("RGBA", (r, g, b, a))


def _label(sheet, text, cx, y, color=STEEL3, which="latin", scale=1, center=True):
    tw, th = text_size(text, size=12, which=which, scale=scale)
    x = cx - tw // 2 if center else cx
    draw_text(sheet, text, x, y, color, size=12, which=which, scale=scale)
    return tw, th


def _section_header(sheet, x, y, num, title, sub, ink=False):
    fg = INKB if ink else SNOW
    subc = PAPER2 if ink else STEEL3
    acc = RED if ink else AMBER
    rect(sheet, x, y + 3, x + 9, y + 11, acc)
    put(sheet, x, y + 3, FIRE if not ink else RED_LT)
    draw_text(sheet, f"{num}  {title}", x + 20, y, fg, size=12, scale=2)
    draw_text(sheet, sub, x + 20, y + 32, subc, size=12, which="latin")
    return 52


def _bg_noise(sheet, box, color, density=0.02, seed=1, period=8):
    x0, y0, x1, y1 = box
    for y in range(y0, y1):
        for x in range(x0, x1):
            if pk.rand01(x % period, y % period, seed) < density:
                sheet.putpixel((x, y), color)


def _palette_strip(sheet, x, y):
    draw_text(sheet, "CORE PALETTE", x, y, AMBER_HI, size=12, which="latin")
    items = list(pk.CORE_PALETTE.items())
    for i, (name, hx) in enumerate(items):
        col = i // 4
        row = i % 4
        sx = x + col * 150
        sy = y + 18 + row * 24
        rect(sheet, sx, sy, sx + 17, sy + 17, INKB)
        rect(sheet, sx + 1, sy + 1, sx + 16, sy + 16, pk.hx(hx))
        draw_text(sheet, hx, sx + 25, sy + 2, STEEL3, size=12, which="latin")
    draw_text(sheet, "+ derived tints (see manifest) →", x, y + 18 + 4 * 24 + 2, STEEL2, size=12, which="latin")


# ---------------------------------------------------------------------------
# Preview sections
# ---------------------------------------------------------------------------


def _mock_window(sheet, A, px, py, tabs_y, panel_w=520, panel_h=286):
    panel = nine(A["ui_panel_dark"], (16, 16, 16, 16), panel_w, panel_h)
    sheet.alpha_composite(panel, (px, py))
    # tabs attached to the top edge
    tabs = [("ui_tab_active", "手记"), ("ui_tab_idle", "行囊"), ("ui_tab_idle", "设置")]
    for i, (name, label) in enumerate(tabs):
        tx = px + 16 + i * 116
        tab = nine(A[name], (10, 10, 10, 10), 108, 34)
        sheet.alpha_composite(tab, (tx, tabs_y))
        tw, _ = text_size(label, size=12)
        draw_text(sheet, label, tx + (108 - tw) // 2, tabs_y + 9, SNOW if i == 0 else STEEL3, size=12)
    # title + weather chip
    ix = px + 28
    draw_text(sheet, "第 45 日 · 灰港", ix, py + 26, SNOW, size=12, scale=2)
    draw_text(sheet, "雪 · -9°C", px + panel_w - 170, py + 34, AMBER_HI, size=12)
    # clock icon at the title right
    sheet.alpha_composite(A["icon_clock"], (px + panel_w - 62, py + 22))
    # divider (native 64x8, tiled twice for width)
    for k in range(2):
        sheet.alpha_composite(A["ui_divider"], (ix + k * 64, py + 64))
    # body copy
    lines = [
        ("雪还在下。桥洞里的铁桶炉烧着最后半块蜂窝煤。", SNOW),
        ("老周说，今天收废铜的价又跌了。", STEEL3),
        ("背包里还剩：半罐午餐肉、一壶凉白开、两只打火机。", SNOW),
    ]
    for i, (txt, col) in enumerate(lines):
        draw_text(sheet, txt, ix, py + 86 + i * 20, col, size=12)
    # small paper inset note
    note = nine(A["ui_panel_inset"], (8, 8, 8, 8), panel_w - 56, 62)
    sheet.alpha_composite(note, (ix, py + 158))
    draw_text(sheet, "提示：先用打火机点着旧报纸，再压上干树枝——烟会小一些。", ix + 16, py + 166, PAPER0, size=12)
    draw_text(sheet, "tip", ix + panel_w - 84, py + 186, STEEL3, size=12, which="latin")
    # four button states
    btns = [("ui_button_idle", "继续"), ("ui_button_hover", "查看"), ("ui_button_pressed", "按住"),
            ("ui_button_disabled", "不可用")]
    bw = 112
    gap = (panel_w - 56 - 4 * bw) // 3
    for i, (name, label) in enumerate(btns):
        bx = ix + i * (bw + gap)
        by = py + 236
        btn = nine(A[name], (12, 12, 12, 12), bw, 40)
        sheet.alpha_composite(btn, (bx, by))
        tw, _ = text_size(label, size=12)
        col = {"ui_button_idle": SNOW, "ui_button_hover": FIRE, "ui_button_pressed": SNOW,
               "ui_button_disabled": STEEL3}[name]
        draw_text(sheet, label, bx + (bw - tw) // 2, by + 13 + (1 if name == "ui_button_pressed" else 0), col, size=12)


def _paper_panel(sheet, A, px, py):
    panel = nine(A["ui_panel_paper"], (16, 16, 16, 16), 360, 256)
    sheet.alpha_composite(panel, (px, py))
    draw_text(sheet, "拾荒手记", px + 28, py + 26, INKB, size=12, scale=2)
    hline(sheet, px + 28, px + 70, py + 56, INKB)
    lines = [
        ("今天在旧商场后巷翻到半卷纱布，", INKB),
        ("还好没受潮。", PAPER_LO),
        ("老周蹲在卷帘门前咳了很久。", INKB),
        ("他说，等雪停了，往北去烂尾楼看看。", INKB),
    ]
    for i, (txt, col) in enumerate(lines):
        draw_text(sheet, txt, px + 28, py + 76 + i * 20, col, size=12)
    draw_text(sheet, "灰港 · 第 45 日", px + 28, py + 184, RED_DK, size=12)
    draw_text(sheet, "老周", px + 288, py + 204, INK, size=12)
    # small red diamond seal next to the signature
    for dx, dy, c in [(0, -3, RED), (-1, -2, RED_LT), (0, -2, RED), (1, -2, RED), (-2, -1, RED), (-1, -1, RED),
                      (0, -1, RED), (1, -1, RED_DK), (2, -1, RED), (-2, 0, RED), (-1, 0, RED), (0, 0, RED),
                      (1, 0, RED_DK), (2, 0, RED_DK), (-1, 1, RED), (0, 1, RED_DK), (1, 1, RED_DK), (0, 2, RED_DK)]:
        put(sheet, px + 276 + dx, py + 212 + dy, c)


def _stat_row(sheet, A, x, y, icon_name, tint_color, ratio, name, value):
    sheet.alpha_composite(A[icon_name], (x, y - 10))
    track = nine(A["ui_bar_track"], (4, 4, 4, 4), 172, 12)
    sheet.alpha_composite(track, (x + 40, y))
    usable = 172 - 8
    fw = max(6, int(usable * ratio))
    fill = _tint(A["ui_bar_fill"], tint_color)
    fill = fill.resize((fw, 8), Image.NEAREST)
    sheet.alpha_composite(fill, (x + 44, y + 2))
    draw_text(sheet, name, x + 218, y - 4, STEEL3, size=12)
    draw_text(sheet, value, x + 252, y - 4, SNOW, size=12, which="latin")


def _slot_showcase(sheet, A, x, y, slot_name, item, label=None, scale=1):
    slot = A[slot_name]
    if scale != 1:
        slot = slot.resize((slot.width * scale, slot.height * scale), Image.NEAREST)
    sheet.alpha_composite(slot, (x, y))
    ic = A[item]
    if scale != 1:
        ic = ic.resize((ic.width * scale, ic.height * scale), Image.NEAREST)
    sheet.alpha_composite(ic, (x + (slot.width - ic.width) // 2, y + (slot.height - ic.height) // 2))
    if label:
        _label(sheet, label, x + slot.width // 2, y + slot.height + 4, STEEL3)


def _draw_icon_grid(sheet, A, names, x0, y0, cols, cell_w, cell_h, k, fg, pip_required=False, required=frozenset()):
    for i, name in enumerate(names):
        cx = x0 + (i % cols) * cell_w
        cy = y0 + (i // cols) * cell_h
        icon = A[name]
        big = icon.resize((icon.width * k, icon.height * k), Image.NEAREST)
        sheet.alpha_composite(big, (cx + (cell_w - big.width) // 2, cy + 2))
        label = name
        tw, _ = text_size(label, size=12, which="latin")
        _label(sheet, label, cx + cell_w // 2, cy + big.height + 5, fg)
        if pip_required and name in required:
            rect(sheet, cx + 8, cy + 8, cx + 11, cy + 11, AMBER)
            put(sheet, cx + 8, cy + 8, FIRE)


def build_preview(A):
    sheet = canvas(W, H)
    rect(sheet, 0, 0, W - 1, H - 1, INK0)

    # ================= header =================
    sheet.alpha_composite(A["logo_concrete_winter"], (36, 16))
    draw_text(sheet, "灰港流浪手记", 548, 30, SNOW, size=12, scale=2)
    draw_text(sheet, "ISO UI KIT · v1.0 · PREVIEW / QA CONTACT SHEET", 550, 66, AMBER_HI, size=12, which="latin")
    draw_text(sheet, "像素界面套件 · 960×540 逻辑画布 · RGBA · 无抗锯齿 · 1:1 手绘像素", 550, 88, STEEL3, size=12)
    draw_text(sheet, "111 assets · 14 nine-slice sprites · 27 HUD icons · 58 item icons · 2 portraits · logo + emblem + map + 2 cursors",
              550, 110, STEEL3, size=12, which="latin")
    draw_text(sheet, "Direction: worn field ledger / cold steel / amber lamplight — 灰港流浪手记", 550, 132, PAPER1,
              size=12, which="latin")
    # asset tints chips
    chips = [("SNOW", SNOW), ("PAPER", PAPER0), ("AMBER", AMBER), ("FIRE", FIRE), ("RED", RED), ("GREEN", pk.GREEN)]
    for i, (nm, col) in enumerate(chips):
        rect(sheet, 550 + i * 96, 158, 550 + i * 96 + 13, 171, INKB)
        rect(sheet, 551 + i * 96, 159, 550 + i * 96 + 12, 170, col)
        draw_text(sheet, nm, 550 + i * 96 + 18, 159, STEEL3, size=12, which="latin")
    _palette_strip(sheet, 1120, 30)
    hline(sheet, 0, W - 1, 210, STEEL1)
    _bg_noise(sheet, (0, 0, W, 210), STEEL1, density=0.02, seed=3)
    sheet.alpha_composite(A["logo_concrete_winter"], (36, 16))  # keep logo above noise

    # ================= 01 interaction kit =================
    _section_header(sheet, 40, 222, "01", "界面骨架 · INTERACTION KIT",
                    "9-slice plates, chunky pixel buttons, tabs, slots, bars, tooltip & keycap — composites below "
                    "are made by TILING the real sprite centres/edges at 1x")
    _mock_window(sheet, A, 40, 310, 276)
    _paper_panel(sheet, A, 590, 274)
    # inset list
    inset = nine(A["ui_panel_inset"], (8, 8, 8, 8), 300, 132)
    sheet.alpha_composite(inset, (980, 274))
    rows = [("ico_food_canned_spam", "午餐肉罐头", "×2"), ("ico_tool_lighter", "防风打火机", "×1"),
            ("ico_food_boiled_water", "铁盆烧开雪水", "×1")]
    for i, (ico, name, cnt) in enumerate(rows):
        ry = 286 + i * 36
        sheet.alpha_composite(A[ico].resize((32, 32), Image.NEAREST), (992, ry))
        draw_text(sheet, name, 1032, ry + 9, SNOW, size=12)
        draw_text(sheet, cnt, 1200, ry + 9, AMBER_HI, size=12, which="latin")
    _label(sheet, "ui_panel_inset.png · border 8 · tiled composite", 1130, 408, STEEL3)
    # tooltip
    tip = nine(A["ui_tooltip"], (8, 8, 8, 8), 300, 86)
    sheet.alpha_composite(tip, (1300, 274))
    draw_text(sheet, "旧报纸 ×3", 1320, 290, AMBER_HI, size=12, scale=2)
    draw_text(sheet, "燃料 · 12 分钟 · 烟很大", 1320, 320, STEEL3, size=12)
    _label(sheet, "ui_tooltip.png · border 8 · 300×86 composite", 1450, 362, STEEL3)
    # keycaps
    keys = ["E", "F", "M", "1", "Esc"]
    for i, key in enumerate(keys):
        kx = 1300 + i * 38
        cap = nine(A["ui_keycap"], (6, 6, 6, 6), 32, 28)
        sheet.alpha_composite(cap, (kx, 386))
        tw, _ = text_size(key, size=12, which="latin")
        draw_text(sheet, key, kx + (32 - tw) // 2, 393, SNOW, size=12, which="latin")
    _label(sheet, "ui_keycap.png · 24×24 · border 6 · 9-sliced to 32×28", 1395, 418, STEEL3)
    # slots
    _slot_showcase(sheet, A, 1300, 444, "ui_slot_idle", "ico_food_canned_spam", "idle")
    _slot_showcase(sheet, A, 1356, 444, "ui_slot_hover", "ico_tool_lighter", "hover")
    _slot_showcase(sheet, A, 1412, 444, "ui_slot_selected", "ico_tool_fire_axe", "selected")
    # stat bars inside an inset panel
    bars_panel = nine(A["ui_panel_inset"], (8, 8, 8, 8), 300, 150)
    sheet.alpha_composite(bars_panel, (980, 424))
    draw_text(sheet, "状态栏", 996, 432, STEEL3, size=12)
    _stat_row(sheet, A, 994, 472, "icon_health", RED, 0.78, "生命", "78")
    _stat_row(sheet, A, 994, 512, "icon_hunger", AMBER, 0.46, "饥饿", "46")
    _stat_row(sheet, A, 994, 552, "icon_cold", COLD_LT, 0.31, "寒冷", "31")
    _label(sheet, "ui_bar_track.png border 4 + ui_bar_fill.png 8px, tinted at runtime", 1130, 580, STEEL3)
    # native-size sprite parade (1x spec check)
    y_parade = 602
    py0 = y_parade + 22
    label_y = py0 + 52
    draw_text(sheet, "1x sprites as shipped (native sizes):", 40, y_parade, STEEL3, size=12)
    px_ = 40
    sheet.alpha_composite(A["ui_divider"], (px_, py0 + 20))
    _label(sheet, "divider", px_ + 32, label_y, STEEL2)
    px_ += 64 + 22
    sheet.alpha_composite(A["ui_corner_ornament"], (px_, py0 + 16))
    _label(sheet, "corner", px_ + 8, label_y, STEEL2)
    px_ += 16 + 22
    for name, lab in [("ui_slot_idle", "idle"), ("ui_slot_hover", "hover"),
                      ("ui_slot_selected", "selected")]:
        sheet.alpha_composite(A[name], (px_, py0))
        _label(sheet, lab, px_ + 24, label_y, STEEL2)
        px_ += 48 + 16
    px_ += 8
    for name in ["ui_button_idle", "ui_button_hover", "ui_button_pressed", "ui_button_disabled"]:
        sheet.alpha_composite(A[name], (px_, py0 + 8))
        px_ += 64 + 8
    px_ += 8
    for name in ["ui_tab_idle", "ui_tab_active"]:
        sheet.alpha_composite(A[name], (px_, py0 + 12))
        px_ += 56 + 8
    hline(sheet, 0, W - 1, 700, STEEL1)

    # ================= 02 paper & map =================
    sec2 = 700
    sec2_end = 1198
    rect(sheet, 0, sec2, W - 1, sec2_end, PAPER0)
    _bg_noise(sheet, (0, sec2, W, sec2_end), PAPER1, density=0.03, seed=5, period=32)
    _section_header(sheet, 40, sec2 + 10, "02", "旧纸与地图 · PAPER & MAP",
                    "aged ledger paper, 640x400 map sheet, title lockup on paper, HUD + item icons on paper, "
                    "cursors and emblem", ink=True)
    sheet.alpha_composite(A["ui_map_paper"], (40, 764))
    # title lockup on paper (below the ink header line, clear of the map)
    sheet.alpha_composite(A["logo_concrete_winter"], (700, 718))
    # 9-sliced paper panel
    nine_paper = nine(A["ui_panel_paper"], (16, 16, 16, 16), 330, 142)
    sheet.alpha_composite(nine_paper, (700, 922))
    draw_text(sheet, "旧纸面板 · border 16", 720, 936, INKB, size=12, scale=2)
    draw_text(sheet, "墨字落在纸上：今天收成不错。", 720, 970, INKB, size=12)
    draw_text(sheet, "第 45 日 · 雪 · 灰港", 720, 990, PAPER_LO, size=12)
    draw_text(sheet, "9-sliced to 330×142", 720, 1030, PAPER_LO, size=12, which="latin")
    # HUD icons on paper (5x2 at 2x) — right column, clear of the logo
    paper_icons = ["icon_health", "icon_hunger", "icon_cold", "icon_temp", "icon_sanity", "icon_fire",
                   "icon_light", "icon_axe", "icon_mask", "icon_moon"]
    for i, name in enumerate(paper_icons):
        cx = 1226 + (i % 5) * 92
        cy = 752 + (i // 5) * 96
        sheet.alpha_composite(A[name].resize((64, 64), Image.NEAREST), (cx, cy))
        _label(sheet, name.replace("icon_", ""), cx + 32, cy + 68, INKB)
    # cursors on paper at 4x
    for i, (name, lab) in enumerate([("cursor_arrow", "arrow · 4x"), ("cursor_hand", "hand · 4x")]):
        bx = 1052 + i * 82
        rect(sheet, bx - 2, 934, bx + 66, 1002, PAPER1)
        hline(sheet, bx - 2, bx + 66, 1002, PAPER2)
        sheet.alpha_composite(A[name].resize((64, 64), Image.NEAREST), (bx, 936))
        _label(sheet, lab, bx + 32, 1006, INKB)
    # emblem on paper
    sheet.alpha_composite(A["logo_mark"].resize((128, 128), Image.NEAREST), (1234, 946))
    _label(sheet, "logo_mark.png · 2x", 1298, 1080, INKB)
    # small native sprites on paper
    draw_text(sheet, "1x on paper:", 700, 1090, PAPER_LO, size=12, which="latin")
    xx = 790
    for name in ["ui_slot_idle", "ui_slot_hover", "ui_slot_selected"]:
        sheet.alpha_composite(A[name], (xx, 1108))
        xx += 56
    sheet.alpha_composite(A["ui_divider"], (xx + 8, 1128))
    for i, name in enumerate(["ico_food_canned_spam", "ico_mat_old_quilt", "ico_tool_fire_axe"]):
        sheet.alpha_composite(A[name], (xx + 92 + i * 38, 1116))
    hline(sheet, 0, W - 1, sec2_end, INK_SOFT)

    # ================= 03 HUD icons + portraits =================
    sec3 = 1198
    _section_header(sheet, 40, sec3 + 14, "03", "HUD 图标与头像 · ICONS & PORTRAITS",
                    "27 HUD icons at 2x, two 96x96 portraits at 2x, emblem, moodle badge (2x) and cursors (4x); "
                    "each icon is 32x32 transparent with a 1px ink outline")
    icon_names = [n for n, _, _ in ICON_SPECS] + ["icon_moodle_bg"]
    _draw_icon_grid(sheet, A, icon_names, 36, sec3 + 62, 8, 116, 94, 2, STEEL3)
    # portraits
    sheet.alpha_composite(A["portrait_hero"].resize((192, 192), Image.NEAREST), (1000, sec3 + 64))
    sheet.alpha_composite(A["portrait_laozhou"].resize((192, 192), Image.NEAREST), (1210, sec3 + 64))
    _label(sheet, "portrait_hero.png · 2x", 1096, sec3 + 262, STEEL3)
    _label(sheet, "portrait_laozhou.png · 2x", 1306, sec3 + 262, STEEL3)
    sheet.alpha_composite(A["logo_mark"].resize((192, 192), Image.NEAREST), (1420, sec3 + 64))
    _label(sheet, "logo_mark.png · 3x", 1516, sec3 + 262, STEEL3)
    # true-size reference row (1x) under the portraits
    draw_text(sheet, "1x reference:", 1004, sec3 + 292, STEEL3, size=12, which="latin")
    sheet.alpha_composite(A["portrait_hero"], (1004, sec3 + 314))
    sheet.alpha_composite(A["portrait_laozhou"], (1108, sec3 + 314))
    sheet.alpha_composite(A["logo_mark"], (1212, sec3 + 328))
    _label(sheet, "hero · 1x", 1052, sec3 + 414, STEEL2)
    _label(sheet, "laozhou · 1x", 1156, sec3 + 414, STEEL2)
    _label(sheet, "mark · 1x", 1244, sec3 + 414, STEEL2)
    # second row: moodle badge, cursors, selected slots at 2x
    sheet.alpha_composite(A["icon_moodle_bg"].resize((96, 96), Image.NEAREST), (1004, sec3 + 452))
    _label(sheet, "icon_moodle_bg.png · 2x", 1052, sec3 + 552, STEEL3)
    for i, name in enumerate(["cursor_arrow", "cursor_hand"]):
        sheet.alpha_composite(A[name].resize((64, 64), Image.NEAREST), (1130 + i * 78, sec3 + 466))
        _label(sheet, name.replace("cursor_", "") + " · 4x", 1162 + i * 78, sec3 + 538, STEEL3)
    _slot_showcase(sheet, A, 1310, sec3 + 452, "ui_slot_idle", "ico_food_bakery_bread", "slot idle · 2x", 2)
    _slot_showcase(sheet, A, 1412, sec3 + 452, "ui_slot_hover", "ico_tool_flashlight", "slot hover · 2x", 2)
    _slot_showcase(sheet, A, 1514, sec3 + 452, "ui_slot_selected", "ico_tool_fire_axe", "slot selected · 2x", 2)
    hline(sheet, 0, W - 1, sec3 + 582, STEEL1)

    # ================= 04 item icons =================
    sec4 = sec3 + 592
    row_h = 86
    cell_w = 168
    grid_top = sec4 + 52
    split_y = grid_top + row_h * 3
    rect(sheet, 0, sec4, W - 1, split_y - 1, INK0)
    rect(sheet, 0, split_y, W - 1, split_y + row_h * 3, PAPER0)
    _bg_noise(sheet, (0, split_y, W, split_y + row_h * 3), PAPER1, density=0.025, seed=7, period=32)
    _section_header(sheet, 40, sec4 + 8, "04", "物品图标 · ITEM ICONS",
                    "all 58 ConfigSource item ids at 2x — required vertical-slice set (amber pip) on dark, "
                    "remaining ids on paper")
    order = [f"ico_{i}" for i in REQUIRED_IDS] + [f"ico_{i}" for i in EXTRA_IDS]
    req_set = {f"ico_{i}" for i in REQUIRED_IDS}
    _draw_icon_grid(sheet, A, order, 40, grid_top + 2, 10, cell_w, row_h, 2, STEEL3, pip_required=True,
                    required=req_set)
    # relabel the paper rows' labels in ink
    for i, name in enumerate(order):
        if i >= 30:
            cx = 40 + (i % 10) * cell_w + cell_w // 2
            cy = grid_top + 2 + (i // 10) * row_h
            # cover the light label with a small paper rectangle, then redraw in ink
            rect(sheet, cx - 84, cy + 68, cx + 84, cy + 84, PAPER0)
            _label(sheet, name, cx, cy + 70, INKB)
    hline(sheet, 0, W - 1, split_y, PAPER2)

    # ================= footer =================
    fy = split_y + row_h * 3
    rect(sheet, 0, fy, W - 1, H - 1, INK0)
    hline(sheet, 0, W - 1, fy, STEEL1)
    draw_text(sheet, "灰港流浪手记 · Iso UI Kit — generated by Tools/ArtGen/IsoUi/build_all.py (Python + Pillow, no Unity)",
              40, fy + 16, STEEL3, size=12)
    draw_text(sheet, "manifest.json: key, path, type, width/height, 9-slice border (left,bottom,right,top) and usage "
                     "notes for every asset", 900, fy + 16, STEEL2, size=12)
    draw_text(sheet, "960x540", W - 100, fy + 16, STEEL2, size=12, which="latin")
    return sheet


# ---------------------------------------------------------------------------
# focused QA sheets
# ---------------------------------------------------------------------------


def _qa_icons(A):
    names = [n for n, _, _ in ICON_SPECS] + ["icon_moodle_bg"]
    cols, cw, ch = 7, 126, 116
    im = Image.new("RGBA", (cols * cw, 2 * ((len(names) + cols - 1) // cols) * ch), (16, 22, 29, 255))
    # top half dark, bottom half paper
    rows = (len(names) + cols - 1) // cols
    d = ImageDraw.Draw(im)
    half = len(names) // 2
    # layout: first half on dark, second half on paper, each in its own grid
    dark_names = names[:half]
    paper_names = names[half:]
    dark_rows = (len(dark_names) + cols - 1) // cols
    paper_rows = (len(paper_names) + cols - 1) // cols
    im = Image.new("RGBA", (cols * cw, (dark_rows + paper_rows) * ch), (16, 22, 29, 255))
    rect(im, 0, dark_rows * ch, cols * cw, (dark_rows + paper_rows) * ch, PAPER0)
    for gi, (group, fg) in enumerate([(dark_names, STEEL3), (paper_names, INKB)]):
        for i, name in enumerate(group):
            cx = (i % cols) * cw
            cy = gi * dark_rows * ch + (i // cols) * ch
            im.alpha_composite(A[name].resize((64, 64), Image.NEAREST), (cx + (cw - 64) // 2, cy + 10))
            _label(im, name, cx + cw // 2, cy + 80, fg)
    return im


def _qa_items(A, paper=False):
    ids = REQUIRED_IDS + EXTRA_IDS
    names = [f"ico_{i}" for i in ids]
    cols, cw, ch = 8, 176, 92
    rows = (len(names) + cols - 1) // cols
    bg = (215, 200, 168, 255) if paper else (16, 22, 29, 255)
    fg = INKB if paper else STEEL3
    im = Image.new("RGBA", (cols * cw, rows * ch), bg)
    for i, name in enumerate(names):
        cx = (i % cols) * cw
        cy = (i // cols) * ch
        im.alpha_composite(A[name].resize((64, 64), Image.NEAREST), (cx + (cw - 64) // 2, cy + 4))
        _label(im, name, cx + cw // 2, cy + 72, fg)
    return im


def _qa_portraits(A):
    im = Image.new("RGBA", (96 * 4 * 2 + 60, 96 * 4 + 40), (16, 22, 29, 255))
    for i, name in enumerate(["portrait_hero", "portrait_laozhou"]):
        im.alpha_composite(A[name].resize((96 * 4, 96 * 4), Image.NEAREST), (20 + i * (96 * 4 + 20), 10))
        _label(im, name, 20 + i * (96 * 4 + 20) + 192, 96 * 4 + 16, STEEL3)
    return im


def build(A):
    out = {}
    out["preview.png"] = build_preview(A)
    out["qa_icons.png"] = _qa_icons(A)
    out["qa_items_dark.png"] = _qa_items(A, paper=False)
    out["qa_items_paper.png"] = _qa_items(A, paper=True)
    out["qa_portraits.png"] = _qa_portraits(A)
    for name, im in out.items():
        im.save(GEN_DIR / name, "PNG", optimize=True)
    return out


def build_preview_only(A, path=None):
    prev = build_preview(A)
    prev.save(path or (GEN_DIR / "preview.png"), "PNG", optimize=True)
    return prev


if __name__ == "__main__":
    import build_all
    A = build_all.collect_assets()
    out = build(A)
    print({k: v.size for k, v in out.items()})
