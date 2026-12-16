"""Character sprite sheets: hero, Lao Zhou and the stray dog.

Sheets (transparent background, crisp pixels):
  hero_sheet.png     512x640, 8 cols x 8 rows, cell 64x80
  laozhou_sheet.png  512x640, 8 cols x 8 rows, cell 64x80
  dog_sheet.png      384x320, 8 cols x 8 rows, cell 48x40

Humanoid rows: S, SW, W, NW, N, NE, E, SE.
Humanoid columns: 0..5 walk, 6 idle, 7 work/reach.
Dog columns: 0..3 walk, 4 idle, 5 alert, 6 idle variant, 7 alert/bark variant.

The figures are rendered from a small 3D skeleton projected isometrically, so
limb depth sorting, facing and walk swings stay consistent across all eight
directions.  Heads (mask, cap, beards) are hand-authored pixel stamps.
"""

from __future__ import annotations

import math

from palette import *
from pixelkit import Canvas, rnd, bayer, dither, add_outline, FONT
from iso import snoise, fbm
from propkit import shadow_ellipse

CELL_HERO = (64, 80)
CELL_DOG = (48, 40)
ROW_THETA = [0.0, 315.0, 270.0, 225.0, 180.0, 135.0, 90.0, 45.0]
ROW_VIEW = ["front", "qfront", "side", "qback", "back", "qback", "side", "qfront"]
ROW_MIRROR = [False, True, True, True, False, False, False, False]
ROWS = ["S", "SW", "W", "NW", "N", "NE", "E", "SE"]

K_DEPTH = 0.25


def axes_for(theta: float) -> dict:
    t = math.radians(theta)
    s, c = math.sin(t), math.cos(t)
    return {"Fx": s, "Fd": c, "Rx": -c, "Rd": s}


def lerp(a, b, t):
    return a + (b - a) * t


def scr(A, cx, gy, r, f, z, bob=0.0):
    x = cx + r * A["Rx"] + f * A["Fx"]
    d = r * A["Rd"] + f * A["Fd"]
    y = gy - z - bob + d * K_DEPTH
    return (x, y, d)


# --------------------------------------------------------------------------- #
#  stamp helpers
# --------------------------------------------------------------------------- #
def _check_stamps(stamps, name):
    for key, rows in stamps.items():
        w = len(rows[0])
        for i, r in enumerate(rows):
            if len(r) != w:
                raise ValueError(f"{name}:{key} row {i} has width {len(r)} (expected {w}): {r!r}")


def draw_stamp(cv: Canvas, left: int, top: int, rows, cmap, mirror: bool = False):
    w = len(rows[0])
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch in ". ":
                continue
            col = cmap.get(ch)
            if col is None:
                continue
            cx_ = (w - 1 - i) if mirror else i
            cv.put(left + cx_, top + j, col)


def shade_disc(cv, x, y, rad, cols, seed=0):
    """A shaded round blob: lit left, shaded right, dithered transition."""
    base, hi, dark = cols
    for iy in range(int(math.floor(y - rad - 1)), int(math.ceil(y + rad + 1)) + 1):
        for ix in range(int(math.floor(x - rad - 1)), int(math.ceil(x + rad + 1)) + 1):
            dx = ix + 0.5 - x
            dy = iy + 0.5 - y
            if dx * dx + dy * dy > rad * rad:
                continue
            off = dx / max(rad, 0.6)
            c = base
            if off < -0.22:
                if off < -0.45 or bayer(ix, iy, seed, seed + 1) < 0.55 + (-off - 0.22) * 1.2:
                    c = hi
            elif off > 0.22:
                if off > 0.5 or bayer(ix, iy, seed + 2, seed + 3) < 0.35 + (off - 0.22) * 1.2:
                    c = dark
            cv.put(ix, iy, c)


def cap_screen(cv, p0, p1, r0, r1, cols, seed=0, cuff=None):
    """Shaded capsule between two screen points; cuff=(t_start, cols) optional."""
    x0, y0 = p0[0], p0[1]
    x1, y1 = p1[0], p1[1]
    dist = math.hypot(x1 - x0, y1 - y0)
    steps = max(1, int(dist * 2.2))
    for i in range(steps + 1):
        t = i / steps
        x = x0 + (x1 - x0) * t
        y = y0 + (y1 - y0) * t
        r = r0 + (r1 - r0) * t
        c = cols
        if cuff is not None and t >= cuff[0]:
            c = cuff[1]
        shade_disc(cv, x, y, r, c, seed + i)


def needle(cv, x, y, c):
    cv.put(int(round(x)), int(round(y)), c)


# --------------------------------------------------------------------------- #
#  head stamps
# --------------------------------------------------------------------------- #
HERO_MAP = {
    "H": GREEN_D, "h": GREEN_HI, "g": GREEN,
    "W": MASK_HI, "w": MASK, "s": MASK_SH, "K": OUTLINE, "G": SNOW_SH, "c": SLATE_3,
    "R": RED, "r": RED_HI, "M": RED_D, "m": RED, "e": MASK_SH,
}

HERO_STAMPS = {
    "front": [
        "....gHHHg....",
        "...gHHHHHg...",
        "..gHHHHHHHg..",
        "..HHhHHHhHH..",
        "..HhWcWWWhH..",
        "..wWWWcWWWw..",
        "..wWKGWKKWw..",
        "..swKKcKKws..",
        "..swwwcwwws..",
        ".swwwwcwwwws.",
        ".swwwwRrRwws.",
        ".swmMMMMMmws.",
        "..swmmmmmws..",
        "...sswwwss...",
    ],
    "qfront": [
        "....gHHHg....",
        "...gHHHHHg...",
        "..gHHHHHHHg..",
        "..gHHHHHHHHh.",
        "..gHHhWcWWh..",
        "..gHhWWWcWw..",
        "..gHwWKGWKKw.",
        "..gHswKKcKws.",
        "..gHswwwcwws.",
        "..gHwwwRrRws.",
        "..gHwwRrRwws.",
        "..gHmMMMMMmws",
        "..gHwmmmmmws.",
        "...sswwwss...",
    ],
    "side": [
        "....gHHHg....",
        "...gHHHHHg...",
        "..gHHHHHHHg..",
        "..gHHHHHHHHh.",
        "..gHHHHHWWWh.",
        "..gHHHHWWWWw.",
        "..gHHHWWKGWw.",
        "..gHHswWKKww.",
        "..gHHswwwWRr.",
        "..gHHswwwwWs.",
        "..gHHswMmmws.",
        "..gHHswwmmws.",
        "..gHHswwss...",
        "....ssss.....",
    ],
    "back": [
        "....gHHHg....",
        "...gHHHHHg...",
        "..gHHHHHHHg..",
        "..gHHHHHHHg..",
        "..gHHHHHHHg..",
        "..hHHHHHHHh..",
        "..hHeeeeeHh..",
        "..wHeeeeeHw..",
        "..hHHHHHHHh..",
        "..hHHHHHHHg..",
        "..gHHHHHHHg..",
        "...sHHHHHs...",
        "....ssss.....",
    ],
    "qback": [
        "....gHHHg....",
        "...gHHHHHg...",
        "..gHHHHHHHg..",
        "..gHHHHHHHHh.",
        "..gHHHHHHHWh.",
        "..hHHHHHHWww.",
        "..hHeeeeeWww.",
        "..wHeeeeeWws.",
        "..hHHHHHHWwr.",
        "..hHHHHHHwws.",
        "..gHHHHHHgg..",
        "...sHHHHs....",
        "....ssss.....",
    ],
}
_check_stamps(HERO_STAMPS, "hero")

LAO_MAP = {
    "T": WOOD, "t": WOOD_HI, "b": WOOD_D,
    "f": SKIN, "F": SKIN_HI, "d": SKIN_D, "S": SKIN_D,
    "Q": CONCRETE_LT, "B": SNOW_DIM, "n": SNOW_SH,
    "k": OUTLINE, "e": OUTLINE, "K": OUTLINE, "G": SNOW_SH,
    "R": RED, "r": RED_HI, "m": RED_D, "o": GREEN_D,
}

LAO_STAMPS = {
    "front": [
        "....TTTTT....",
        "...TTtTTTT...",
        "..TTtTTTTTTT.",
        "..bbbbbbbbbb.",
        "..Fffffffffd.",
        "..fkFfeKKefd.",
        "..fFfffSSffd.",
        "..nBQQQQQQBn.",
        "..BBQnQQnQBB.",
        "...BQQQQQQn..",
        "....BQnQB....",
        "....nBQBn....",
        "...mRRrRRRm..",
    ],
    "qfront": [
        "....TTTTT....",
        "...TTtTTTT...",
        "..TTtTTTTTTT.",
        "..bbbbbbbbbb.",
        "..BFffffffff.",
        "..BfkFfeKKef.",
        "..BfFfffSSff.",
        "..nBQQQQQQQB.",
        "..BBQnQQnQQB.",
        "...BQQQQQQB..",
        "....BQnQB....",
        "....nBQBn....",
        "...mRRrRRRm..",
    ],
    "side": [
        "....TTTTT....",
        "...TTtTTTT...",
        "..TTtTTTTTTT.",
        "..bbbbbbbbbb.",
        "..TTFfffffff.",
        "..TTfkFfeKKf.",
        "..TBffffSSff.",
        "..nBQQQQQQQB.",
        "..BBQQQQQQQQ.",
        "...BQQQQQQn..",
        "....BQQnQ....",
        "....mRRRm....",
        ".....RRR.....",
    ],
    "back": [
        "....TTTTT....",
        "...TTtTTTT...",
        "..TTtTTTTTTT.",
        "..bbbbbbbbbb.",
        "..tTTTTTTTTt.",
        "..BTTTTTTTTB.",
        "..BnnnnnnnnB.",
        "..BQQnnnnQQB.",
        "..BnQQQQQQnB.",
        "...BQQQQQQB..",
        "....BQQQQB...",
        "....mRRRm....",
        "....RRRRR....",
    ],
    "qback": [
        "....TTTTT....",
        "...TTtTTTT...",
        "..TTtTTTTTTT.",
        "..bbbbbbbbbb.",
        "..tTTTTTTTTt.",
        "..BTTTTTTTTB.",
        "..BnnnnnnnnB.",
        "..BnQQQQQQQB.",
        "..BnQQQQQQQn.",
        "...BQQQQQQn..",
        "....BQQQQB...",
        "....mRRRm....",
        "....RRRRR....",
    ],
}
_check_stamps(LAO_STAMPS, "laozhou")


# --------------------------------------------------------------------------- #
#  humanoid configuration
# --------------------------------------------------------------------------- #
HERO_CFG = dict(
    name="hero", cell=CELL_HERO, cx=32, ground=75,
    hr_top=10.0, hr_hem=11.7, hf_top=5.8, hf_hem=7.3,
    hem=16.0, shoulder=48.0, hip=19.0, knee=10.5, boot_top=7.0, leg_r=4.6,
    step=6.6, lift=1.7, bob_amt=1.0,
    neck=51.0, head_f=0.7, shadow_rx=11.5,
    coat=GREEN, coat_hi=GREEN_HI, coat_dark=GREEN_D,
    patch_a=OLIVE_HI, patch_b=OLIVE, patch_c=WOOD_D,
    pants=(SLATE_1, SLATE_2, SLATE_0), boots=(WOOD_D, WOOD, OUTLINE),
    sleeve=(GREEN, GREEN_HI, GREEN_D), cuff=(WOOD_D, WOOD, OUTLINE), glove=(WOOD_D, WOOD, OUTLINE),
    belt=WOOD_D, belt_hi=WOOD, buckle=(METAL_HI, METAL),
    button=AMBER_HI,
    epaulette=OLIVE_HI,
    collar=(OLIVE, OLIVE_HI, GREEN), collar_snow=True,
    pack=dict(kind="army", f=-5.8, z=38.5, hr=5.9, hf=3.6, hh=7.0,
              base=OLIVE, hi=OLIVE_HI, dark=GREEN, strap=WOOD_D, strap_hi=WOOD,
              roll=CARD, roll_hi=CARD_HI, roll_dark=CARD_D),
    stamps=HERO_STAMPS, head_map=HERO_MAP, seed=701,
    axe=True,
)

LAO_CFG = dict(
    name="laozhou", cell=CELL_HERO, cx=32, ground=75,
    hr_top=11.0, hr_hem=12.7, hf_top=7.0, hf_hem=8.6,
    hem=12.5, shoulder=40.0, hip=15.0, knee=8.0, boot_top=6.0, leg_r=4.8,
    step=5.2, lift=1.4, bob_amt=1.0,
    neck=42.0, head_f=0.6, shadow_rx=13.0,
    coat=SLATE_2, coat_hi=SLATE_3, coat_dark=SLATE_1,
    patch_a=CARD_HI, patch_b=CARD, patch_c=RED_D,
    pants=(SLATE_1, SLATE_2, SLATE_0), boots=(WOOD_D, WOOD, OUTLINE),
    sleeve=(SLATE_2, SLATE_3, SLATE_1), cuff=(WOOD_D, WOOD, OUTLINE), glove=(CARD_D, CARD, WOOD_D),
    belt=WOOD_D, belt_hi=WOOD, buckle=(METAL_HI, METAL),
    button=AMBER_D,
    epaulette=CARD,
    collar=(RED_D, RED, RED_HI), collar_snow=False,
    pack=dict(kind="sack", f=-6.6, z=31.0, hr=7.4, hf=4.6, hh=6.4,
              base=CARD, hi=CARD_HI, dark=CARD_D, strap=WOOD_D, strap_hi=WOOD,
              roll=WOOD, roll_hi=WOOD_HI, roll_dark=WOOD_D),
    stamps=LAO_STAMPS, head_map=LAO_MAP, seed=811,
    axe=False,
)


# --------------------------------------------------------------------------- #
#  humanoid figure
# --------------------------------------------------------------------------- #
class Humanoid:
    def __init__(self, cfg, row, col):
        self.cfg = cfg
        self.row = row
        self.col = col
        self.theta = ROW_THETA[row]
        self.A = axes_for(self.theta)
        self.view = ROW_VIEW[row]
        self.mirror = ROW_MIRROR[row]
        self.cell = cfg["cell"]
        self.cx = cfg["cx"]
        self.gy = cfg["ground"]

    # ---------------- pose -------------------------------------------------
    def pose(self):
        cfg, col, A = self.cfg, self.col, self.A
        Fx, Fd = A["Fx"], A["Fd"]
        if cfg["name"] == "hero":
            return self._hero_pose(col)
        return self._lao_pose(col)

    def _base_walk(self, col, A_a, lift_a, lift_b, bob_pat, step, lift, bob_amt):
        a = A_a[col]
        return dict(
            legA_f=a * step, legB_f=-a * step,
            legA_lift=lift_b[col] * lift, legB_lift=lift_a[col] * lift,
            bob=bob_pat[col] * bob_amt,
        )

    def _hero_pose(self, col):
        cfg, A = self.cfg, self.A
        Fx, Fd = A["Fx"], A["Fd"]
        A_a = [1.0, 0.5, -0.5, -1.0, -0.5, 0.5]
        bob_pat = [0, 1, 1, 0, 1, 1]
        lift_a = [0, 0, 0, 0, 0.85, 0.6]   # leg A (left) lifts while swinging forward
        lift_b = [0, 0.6, 0.85, 0, 0, 0]
        if col < 6:
            p = self._base_walk(col, A_a, lift_a, lift_b, bob_pat, cfg["step"], cfg["lift"], cfg["bob_amt"])
            legA_f = p["legA_f"]
            lf = -legA_f * 0.95
            p.update(
                lean_f=0.25, lean_x=0.0,
                armL=dict(r_sh=-10.0, f_sh=0.0, z_sh=46.5, r_el=-11.2, f_el=lf * 0.45, z_el=39.6,
                          r_h=-11.6, f_h=lf, z_h=31.8 + 0.25 * abs(lf)),
                armR=dict(r_sh=10.0, f_sh=0.0, z_sh=46.5, r_el=11.2, f_el=1.2, z_el=39.2,
                          r_h=11.6, f_h=2.0, z_h=31.2),
                axe_bottom=(12.0, 2.4, 21.5), axe_top=(13.0, 2.0, 51.5),
                axe_when="last",
                pack_lean=0.4,
            )
            return p
        if col == 6:
            return dict(
                legA_f=1.6, legB_f=-1.6, legA_lift=0, legB_lift=0, bob=0.0,
                lean_f=0.25, lean_x=0.0,
                armL=dict(r_sh=-10.0, f_sh=0.0, z_sh=46.5, r_el=-11.3, f_el=0.7, z_el=39.5,
                          r_h=-11.8, f_h=1.4, z_h=31.8),
                armR=dict(r_sh=10.0, f_sh=0.0, z_sh=46.5, r_el=11.2, f_el=1.2, z_el=39.2,
                          r_h=11.6, f_h=2.0, z_h=31.2),
                axe_bottom=(12.0, 2.4, 21.0), axe_top=(13.0, 2.0, 52.0),
                axe_when="last", pack_lean=0.4,
            )
        # work / axe-use pose: braced feet, leaning in, axe raised overhead
        return dict(
            legA_f=4.6, legB_f=-4.2, legA_lift=0.0, legB_lift=0.0, bob=2.0,
            lean_f=1.4, lean_x=1.2 * Fx,
            armL=dict(r_sh=-9.9, f_sh=1.5, z_sh=46.0, r_el=-10.0, f_el=7.0, z_el=44.0,
                      r_h=-4.2, f_h=12.0, z_h=45.5),
            armR=dict(r_sh=9.9, f_sh=0.5, z_sh=46.0, r_el=12.2, f_el=-2.2, z_el=46.5,
                      r_h=10.0, f_h=-6.0, z_h=52.0),
            axe_bottom=(10.8, -5.6, 47.5), axe_top=(7.2, -10.6, 62.5),
            axe_when="before_head", pack_lean=1.0,
        )

    def _lao_pose(self, col):
        cfg, A = self.cfg, self.A
        Fx, Fd = A["Fx"], A["Fd"]
        A_a = [1.0, 0.5, -0.5, -1.0, -0.5, 0.5]
        bob_pat = [0, 1, 1, 0, 1, 1]
        lift_a = [0, 0, 0, 0, 0.85, 0.6]
        lift_b = [0, 0.6, 0.85, 0, 0, 0]
        if col < 6:
            p = self._base_walk(col, A_a, lift_a, lift_b, bob_pat, cfg["step"], cfg["lift"], cfg["bob_amt"])
            legA_f = p["legA_f"]
            lf = -legA_f * 0.9
            rf = legA_f * 0.55
            p.update(
                lean_f=0.2, lean_x=0.0,
                armL=dict(r_sh=-11.0, f_sh=0.0, z_sh=38.8, r_el=-12.4, f_el=lf * 0.45, z_el=32.4,
                          r_h=-13.0, f_h=lf, z_h=25.8 + 0.25 * abs(lf)),
                armR=dict(r_sh=11.0, f_sh=0.0, z_sh=38.8, r_el=12.4, f_el=rf * 0.45 + 0.4, z_el=32.4,
                          r_h=13.0, f_h=rf + 0.6, z_h=26.0),
                tool=dict(top=(13.8, rf + 0.4, 31.0), bottom=(14.3, rf + 2.0, 18.0)),
                item=None, pack_lean=0.4,
            )
            return p
        if col == 6:
            return dict(
                legA_f=1.3, legB_f=-1.3, legA_lift=0, legB_lift=0, bob=0.0,
                lean_f=0.2, lean_x=0.0,
                armL=dict(r_sh=-11.0, f_sh=0.0, z_sh=38.8, r_el=-12.4, f_el=0.4, z_el=32.4,
                          r_h=-13.0, f_h=0.8, z_h=25.8),
                armR=dict(r_sh=11.0, f_sh=0.0, z_sh=38.8, r_el=12.4, f_el=0.7, z_el=32.4,
                          r_h=13.0, f_h=1.2, z_h=26.0),
                tool=dict(top=(13.8, 0.6, 31.0), bottom=(14.3, 2.2, 18.0)),
                item=None, pack_lean=0.4,
            )
        # work: crouches a little and turns a scrap item over in both hands
        return dict(
            legA_f=3.4, legB_f=-3.2, legA_lift=0.0, legB_lift=0.0, bob=2.4,
            lean_f=1.1, lean_x=0.9 * Fx,
            armL=dict(r_sh=-10.9, f_sh=1.0, z_sh=38.4, r_el=-12.2, f_el=4.5, z_el=32.2,
                      r_h=-4.4, f_h=11.0, z_h=30.8),
            armR=dict(r_sh=10.9, f_sh=1.0, z_sh=38.4, r_el=12.2, f_el=4.5, z_el=32.2,
                      r_h=4.4, f_h=11.0, z_h=30.8),
            tool=None, item=dict(r=0.0, f=13.0, z=31.5), pack_lean=0.8,
        )

    # ---------------- main --------------------------------------------------
    def render(self) -> Canvas:
        cfg = self.cfg
        cw, ch = self.cell
        layer = Canvas(cw, ch)
        p = self.pose()
        self._draw_figure(layer, p)
        add_outline(layer, OUTLINE, alpha_min=200, diagonal=False)
        out = Canvas(cw, ch)
        shadow_ellipse(out, self.cx + 0.6 * self.A["Fx"], self.gy + 1.6, cfg["shadow_rx"], 3.1, dens=0.52)
        out.blit(layer)
        return out

    def _draw_figure(self, cv, p):
        cfg, A, cx, gy = self.cfg, self.A, self.cx, self.gy
        bob = p["bob"]
        Fx, Fd = A["Fx"], A["Fd"]
        self.p = p

        def draw_arm(arm):
            sh = scr(A, cx, gy, arm["r_sh"], arm.get("f_sh", 0.0), arm["z_sh"], bob)
            el = scr(A, cx, gy, arm["r_el"], arm["f_el"], arm["z_el"], bob)
            hd = scr(A, cx, gy, arm["r_h"], arm["f_h"], arm["z_h"], bob)
            cap_screen(cv, sh, el, 3.3, 3.0, cfg["sleeve"], cfg["seed"] + 11)
            cap_screen(cv, el, hd, 3.0, 2.5, cfg["sleeve"], cfg["seed"] + 17, cuff=(0.72, cfg["cuff"]))
            shade_disc(cv, hd[0], hd[1] + 0.2, 2.7, cfg["glove"], cfg["seed"] + 23)
            # cold light on the top of the sleeve
            cv.put(int(round(sh[0] - 1)), int(round(sh[1] - 2)), cfg["sleeve"][1])

        def draw_leg(side_sign, leg_f, lift, seed):
            r = cfg["leg_r"] * side_sign
            hip = scr(A, cx, gy, r, leg_f * 0.3, cfg["hip"], bob)
            knee = scr(A, cx, gy, r, leg_f * 0.65, cfg["knee"] + lift * 0.5, bob)
            ank = scr(A, cx, gy, r, leg_f, cfg["boot_top"] + lift, bob)
            toe = scr(A, cx, gy, r, leg_f + 2.6, 2.0 + lift * 0.3, bob)
            heel = scr(A, cx, gy, r, leg_f - 0.6, 2.0 + lift * 0.3, bob)
            # trouser leg (mostly hidden by the long coat)
            cap_screen(cv, hip, knee, 3.5, 3.2, cfg["pants"], seed)
            cap_screen(cv, knee, ank, 3.2, 3.0, cfg["pants"], seed + 5)
            # heavy boot: ankle -> heel -> toe
            cap_screen(cv, ank, heel, 3.3, 3.2, cfg["boots"], seed + 9)
            cap_screen(cv, heel, toe, 3.2, 3.1, cfg["boots"], seed + 13)
            # steel toe cap + cold highlight
            shade_disc(cv, toe[0], toe[1] - 0.3, 2.4, (WOOD_D, WOOD_HI, OUTLINE), seed + 19)
            cv.put(int(round(ank[0] - 1)), int(round(ank[1] - 1)), SLATE_2)
            # sole shadow
            for dx in (-2, -1, 0, 1, 2):
                cv.put(int(round(toe[0] + dx)), int(round(toe[1] + 3)), OUTLINE)
            return hip[2]

        # --- depth-sorted parts ---
        leg_info = [
            (-1, p["legA_f"], p["legA_lift"], scr(A, cx, gy, -cfg["leg_r"], p["legA_f"], cfg["knee"], bob)[2]),
            (1, p["legB_f"], p["legB_lift"], scr(A, cx, gy, cfg["leg_r"], p["legB_f"], cfg["knee"], bob)[2]),
        ]
        leg_info.sort(key=lambda t: t[3])
        arm_info = []
        for key in ("armL", "armR"):
            arm = p[key]
            d = arm["r_sh"] * A["Rd"] + arm.get("f_sh", 0.0) * Fd + 0.5 * arm["f_h"] * Fd
            arm_info.append((d, key, arm))
        arm_info.sort(key=lambda t: t[0])
        far_arms = [a for a in arm_info if a[0] < 0.0 and a[1] != "armR"]
        # the right arm has an explicit draw slot (it may hold the axe)
        q = Fd
        pack_after = q < -0.3
        pack = cfg["pack"]
        pack_f = pack["f"] + p.get("pack_lean", 0.4) * p["lean_f"]
        pack_pt = scr(A, cx, gy, 0.0, pack_f, pack["z"], bob)
        head_depth = scr(A, cx, gy, 0.0, cfg["head_f"], cfg["neck"], bob)[2]

        for d, key, arm in arm_info:
            if key == "armR":
                continue
            if d < 0:
                draw_arm(arm)
        if not pack_after:
            self._draw_pack(cv, pack_pt[0], pack_pt[1], p)
        for (side, leg_f, lift, d) in leg_info:
            draw_leg(side, leg_f, lift, cfg["seed"] + (31 if side < 0 else 47))
        self._draw_torso(cv, p)
        if pack_after:
            self._draw_pack(cv, pack_pt[0], pack_pt[1], p)
        # left arm on the near side
        for d, key, arm in arm_info:
            if key == "armL" and d >= 0:
                draw_arm(arm)
        # right arm is drawn after the torso in the idle/walk pose, before head
        armR = p["armR"]
        if p.get("axe_when", "last") == "before_head":
            self._draw_axe_raised(cv, p)
            draw_arm(armR)
        else:
            draw_arm(armR)
        self._draw_collar(cv, p)
        self._draw_head(cv, p)
        if cfg["axe"]:
            if p.get("axe_when", "last") == "last":
                self._draw_axe_side(cv, p)
        else:
            if p.get("tool"):
                self._draw_tool(cv, p)
        if p.get("item") is not None:
            self._draw_item(cv, p)
        self._draw_scarf_tail(cv, p)
        self._draw_front_straps(cv, p)

    # ---------------- torso ---------------------------------------------------
    def _draw_torso(self, cv, p):
        cfg, A, cx, gy = self.cfg, self.A, self.cx, self.gy
        bob = p["bob"]
        lean_f, lean_x = p["lean_f"], p["lean_x"]
        hem, sh = cfg["hem"], cfg["shoulder"]
        Fx, Fd, Rx = A["Fx"], A["Fd"], A["Rx"]
        seed = cfg["seed"]
        is_lao = cfg["name"] == "laozhou"
        coat_cols = (cfg["coat"], cfg["coat_hi"], cfg["coat_dark"])
        rows_bottom = {}
        for z in range(int(hem), int(sh) + 1):
            t = (z - hem) / (sh - hem)
            hr = lerp(cfg["hr_hem"], cfg["hr_top"], t)
            hf = lerp(cfg["hf_hem"], cfg["hf_top"], t)
            rad = max(2.0, math.sqrt((hr * Rx) ** 2 + (hf * Fx) ** 2))
            cxz = cx + lean_f * t * Fx + lean_x * t
            cyz = gy - z - bob + lean_f * t * Fd * K_DEPTH
            y = int(round(cyz))
            x0 = int(math.floor(cxz - rad))
            x1 = int(math.ceil(cxz + rad))
            xf = cxz + hf * Fx  # screen x of the coat's front centre line
            for x in range(x0, x1 + 1):
                if abs(x + 0.5 - cxz) > rad:
                    continue
                off = (x + 0.5 - cxz) / rad
                c = cfg["coat"]
                n = snoise(x * 0.42, z * 0.4, seed, 3.0)
                if off < -0.28:
                    c = cfg["coat_hi"] if bayer(x, y, 1, 2) < 0.58 else (cfg["coat"] if bayer(x, y, 2, 1) < 0.5 else cfg["coat_hi"])
                elif off > 0.34:
                    c = cfg["coat_dark"] if bayer(x, y, 2, 1) < 0.65 else cfg["coat"]
                if n > 0.63 and off < 0.3:
                    c = cfg["coat"] if bayer(x, y, 1, 3) < 0.55 else cfg["coat_dark"]
                elif n < 0.34 and off > -0.3:
                    c = cfg["coat_hi"] if bayer(x, y, 3, 1) < 0.45 else cfg["coat"]
                # padded-coat stitching
                if is_lao and int(z) % 5 == 0:
                    c = cfg["coat_dark"] if bayer(x, y, 1, 1) < 0.7 else cfg["coat"]
                if is_lao and int(z) % 5 == 1 and off < 0.1 and bayer(x, y, 2, 2) < 0.4:
                    c = cfg["coat_hi"]
                # front closure / buttons / belt
                in_front = Fd > 0.15
                if in_front:
                    if abs(x + 0.5 - xf) < 0.75:
                        c = cfg["coat_dark"]
                    if int(z) in (44, 41, 38) and abs(x + 0.5 - (xf - 1.2)) < 0.7:
                        c = cfg["button"]
                        if int(z) == 44:
                            c = cfg["coat_hi"]
                else:
                    if abs(x + 0.5 - cxz) < 0.65:
                        c = cfg["coat_dark"]
                # belt
                if int(z) in (33, 34):
                    if int(z) == 34:
                        c = cfg["belt_hi"] if bayer(x, y, 1, 2) < 0.55 else cfg["belt"]
                    else:
                        c = cfg["belt"]
                    if in_front and abs(x + 0.5 - xf) < 1.9:
                        c = cfg["buckle"][0] if int(z) == 34 else cfg["buckle"][1]
                # coat bottom darkening
                if z <= hem + 1:
                    c = cfg["coat_dark"] if bayer(x, y, 2, 3) < 0.7 else c
                cv.put(x, y, c)
            rows_bottom[y] = (x0, x1, rad, cxz)
        # ragged hem + mud
        y_hem = int(round(gy - hem - bob))
        for x in range(int(cx - 18), int(cx + 19)):
            c = cv.get(x, y_hem)
            if c[:3] in (cfg["coat"][:3], cfg["coat_dark"][:3], cfg["coat_hi"][:3]):
                if rnd(x, y_hem, seed + 51) < 0.34:
                    cv.put(x, y_hem + 1, cfg["coat_dark"])
                if rnd(x, y_hem, seed + 53) < 0.3 and (x > cx + 1 or is_lao):
                    cv.put(x, y_hem, cfg["patch_c"])
        # worn patches (only paint over coat pixels)
        coat_set = {cfg["coat"][:3], cfg["coat_hi"][:3], cfg["coat_dark"][:3]}
        patch_defs = [
            (cx - 9, gy - 27 - int(round(bob)), 4, 4, cfg["patch_a"], seed + 61),
            (cx + 4, gy - 21 - int(round(bob)), 5, 3, cfg["patch_b"], seed + 63),
        ]
        if is_lao:
            patch_defs.append((cx - 3, gy - 27 - int(round(bob)), 3, 3, cfg["patch_c"], seed + 65))
        for (px, py, pw, ph, pcol, ps) in patch_defs:
            for yy in range(py, py + ph):
                for xx in range(px, px + pw):
                    if cv.get(xx, yy)[:3] in coat_set:
                        edge = (xx in (px, px + pw - 1)) or (yy in (py, py + ph - 1))
                        if edge and (xx + yy) % 2 == 0:
                            cv.put(xx, yy, cfg["coat_dark"])
                        else:
                            cv.put(xx, yy, pcol if bayer(xx, yy, 1, 2) < 0.7 else cfg["coat_dark"])
        # epaulettes on the shoulders
        rad_top = max(2.0, math.sqrt((cfg["hr_top"] * Rx) ** 2 + (cfg["hf_top"] * Fx) ** 2))
        cx_top = cx + lean_f * Fx + lean_x
        y_top = int(round(gy - sh - bob + lean_f * Fd * K_DEPTH))
        for sgn in (-1, 1):
            ex = int(round(cx_top + sgn * (rad_top - 2.2)))
            for xx in range(ex - 1, ex + 2):
                for yy in (y_top - 1, y_top):
                    if cv.get(xx, yy)[:3] in coat_set:
                        cv.put(xx, yy, cfg["epaulette"] if bayer(xx, yy, 2, 1) < 0.75 else cfg["coat_hi"])
        # snow dusting on the lit shoulder
        for sgn in (-1, 1):
            ex = int(round(cx_top + sgn * (rad_top - 1)))
            if rnd(ex, y_top, seed + 71) < 0.5:
                cv.put(ex, y_top - 1, SNOW_DIM)

    # ---------------- collar / scarf -------------------------------------------
    def _draw_collar(self, cv, p):
        cfg, A, cx, gy = self.cfg, self.A, self.cx, self.gy
        bob = p["bob"]
        Fx, Fd, Rx = A["Fx"], A["Fd"], A["Rx"]
        lean_f, lean_x = p["lean_f"], p["lean_x"]
        base, hi, dark = cfg["collar"]
        cz = cfg["shoulder"] + 2.2
        colx = cx + lean_f * 0.9 * Fx + lean_x * 0.9
        coly = gy - cz - bob + lean_f * 0.9 * Fd * K_DEPTH
        radx = max(5.2, math.sqrt((cfg["hr_top"] * 0.62 * Rx) ** 2 + (cfg["hf_top"] * 1.05 * Fx) ** 2))
        seed = cfg["seed"] + 81
        for yy in range(int(coly - 4), int(coly + 5)):
            for xx in range(int(colx - radx - 1), int(colx + radx + 2)):
                dx = (xx + 0.5 - colx) / radx
                dy = (yy + 0.5 - coly) / 3.8
                if dx * dx + dy * dy > 1.0:
                    continue
                c = base
                if dx < -0.15:
                    c = hi if bayer(xx, yy, 1, 2) < 0.65 else base
                elif dx > 0.3 or dy > 0.45:
                    c = dark if bayer(xx, yy, 2, 1) < 0.6 else base
                if cfg["name"] == "laozhou":
                    # scarf stripes
                    if (yy // 2) % 2 == 0:
                        c = RED_D if dx > 0.25 else RED
                    else:
                        c = hi if dx < 0.1 and bayer(xx, yy, 1, 1) < 0.5 else RED_D
                elif cfg["collar_snow"] and dy < -0.2 and dx < 0.35 and rnd(xx, yy, seed) < 0.42:
                    c = SNOW_DIM if bayer(xx, yy, 2, 2) < 0.55 else SNOW_SH
                cv.put(xx, yy, c)

    def _draw_scarf_tail(self, cv, p):
        cfg, A = self.cfg, self.A
        if cfg["name"] != "laozhou":
            return
        Fx, Fd, Rx = A["Fx"], A["Fd"], A["Rx"]
        if Fd <= 0.1:
            return
        bob = p["bob"]
        lean_f, lean_x = p["lean_f"], p["lean_x"]
        # hanging end on his left-front side
        for i in range(15):
            z = 43.5 - i
            if z < cfg["hem"] + 6:
                break
            t = max(0.0, (z - cfg["hem"]) / (cfg["shoulder"] - cfg["hem"]))
            f = cfg["hf_top"] * 0.95 + 0.9 + 0.15 * i
            r = -3.4 - 0.06 * i
            x, y, d = scr(A, self.cx + lean_x * t, self.gy, r, f + lean_f * t, z, bob)
            col = [RED, RED_D, RED_D, RED_HI, RED, RED_D][i % 6]
            for dx in (0, 1, 2):
                c = col if dx < 2 else RED_D
                cv.put(int(round(x + dx - 1)), int(round(y)), c)
            if i == 14:
                for dx in (0, 1):
                    cv.put(int(round(x + dx - 1)), int(round(y + 1)), RED_D)

    def _draw_front_straps(self, cv, p):
        cfg, A, cx, gy = self.cfg, self.A, self.cx, self.gy
        if A["Fd"] <= 0.15 or cfg["name"] != "hero":
            return
        bob = p["bob"]
        Fx, Fd = A["Fx"], A["Fd"]
        lean_f, lean_x = p["lean_f"], p["lean_x"]
        for sgn in (-1, 1):
            for i in range(11):
                t = i / 10.0
                z = 48.0 - 10.0 * t
                tt = (z - cfg["hem"]) / (cfg["shoulder"] - cfg["hem"])
                hf = lerp(cfg["hf_hem"], cfg["hf_top"], tt)
                r = sgn * lerp(6.6, 4.6, t)
                x, y, d = scr(A, cx + lean_x * tt, gy, r, hf + 0.3 + lean_f * tt, z, bob)
                c = WOOD_D if bayer(int(x), int(y), 1, 2) < 0.65 else WOOD
                cv.put(int(round(x)), int(round(y)), c)
                cv.put(int(round(x + 1)), int(round(y)), WOOD_D)
        # pack top peeking behind the shoulders when facing the camera
        if A["Fd"] > 0.6:
            y_top = int(round(gy - (cfg["shoulder"] + 3.5) - bob))
            for xx in range(cx - 7, cx + 8):
                if rnd(xx, y_top, cfg["seed"] + 91) < 0.4:
                    cv.put(xx, y_top, cfg["pack"]["dark"])
                    cv.put(xx, y_top - 1, cfg["pack"]["roll_dark"] if rnd(xx, 1, 3) < 0.5 else cfg["pack"]["roll"])

    # ---------------- pack -----------------------------------------------------
    def _draw_pack(self, cv, px, py, p):
        cfg, A = self.cfg, self.A
        pk = cfg["pack"]
        Fx, Fd, Rx, Rd = A["Fx"], A["Fd"], A["Rx"], A["Rd"]
        seed = cfg["seed"] + 101
        bob = p["bob"]
        radx = max(3.4, math.sqrt((pk["hr"] * Rx) ** 2 + (pk["hf"] * Fx) ** 2))
        hh = pk["hh"]
        top = int(round(py - hh))
        bot = int(round(py + hh))
        if pk["kind"] == "army":
            # bedroll across the top of the pack
            ry = top - 2.2
            for yy in range(int(ry - 4), int(ry + 4)):
                for xx in range(int(px - radx - 2), int(px + radx + 3)):
                    dx = (xx + 0.5 - px) / (radx + 1.2)
                    dy = (yy + 0.5 - ry) / 3.3
                    if dx * dx + dy * dy > 1.0:
                        continue
                    c = pk["roll"] if dy > -0.2 else pk["roll_hi"]
                    if dy > 0.45:
                        c = pk["roll_dark"]
                    # rolled stripes
                    if abs(dx) in (0.38, 0.62) or abs(dx - 0.38) < 0.05 or abs(dx + 0.38) < 0.05:
                        c = pk["roll_dark"]
                    if abs(dx + 0.15) < 0.05 or abs(dx - 0.15) < 0.05:
                        c = pk["roll_hi"] if dy < 0.2 else pk["roll"]
                    cv.put(xx, yy, c)
        # pack body: rounded rectangle
        for yy in range(top, bot + 1):
            t = (yy - (top + bot) / 2.0) / (hh + 0.5)
            if abs(t) > 1.0:
                continue
            half = radx * (0.58 + 0.42 * math.sqrt(max(0.0, 1 - t * t)))
            for xx in range(int(px - half - 1), int(px + half + 1)):
                off = (xx + 0.5 - px) / max(half, 0.6)
                if abs(off) > 1.0:
                    continue
                c = pk["base"]
                if off < -0.2:
                    c = pk["hi"] if bayer(xx, yy, 1, 2) < 0.6 else pk["base"]
                elif off > 0.3:
                    c = pk["dark"] if bayer(xx, yy, 2, 1) < 0.65 else pk["base"]
                if pk["kind"] == "army":
                    # top flap
                    if yy < top + 4:
                        c = pk["hi"] if off < 0.15 else pk["base"]
                    elif yy == top + 4:
                        c = pk["dark"]
                    # side straps
                    if abs(off) in (0.42,) or abs(abs(off) - 0.42) < 0.08:
                        c = pk["strap"] if bayer(xx, yy, 2, 2) < 0.65 else pk["strap_hi"]
                    # small pocket seam
                    if yy == top + 9 and -0.45 < off < 0.45:
                        c = pk["dark"]
                    if abs(off + 0.05) < 0.04 and yy > top + 5 and yy < bot - 2:
                        c = pk["dark"]
                else:
                    # burlap sack: dither + gathered top, rope, patch
                    n = snoise(xx * 0.4, yy * 0.45, seed, 2.6)
                    if n > 0.62:
                        c = pk["dark"] if bayer(xx, yy, 1, 2) < 0.55 else pk["base"]
                    elif n < 0.34:
                        c = pk["hi"] if bayer(xx, yy, 2, 1) < 0.5 else pk["base"]
                    if yy < top + 4 and abs(off) < 0.62:
                        c = pk["hi"] if off < 0.0 else pk["base"]
                    # rope ties
                    if yy in (top + 5, top + 12):
                        c = pk["strap"] if off > -0.1 else pk["strap_hi"]
                    if yy == top + 3 and abs(off) < 0.25:
                        c = pk["dark"]
                    # red patch
                    if abs(off - 0.25) < 0.22 and bot - 6 < yy < bot - 2:
                        c = RED_D if bayer(xx, yy, 1, 1) < 0.6 else RUST_HI
                cv.put(xx, yy, c)
        if pk["kind"] == "sack":
            # gathered knot on top
            ky = top - 2
            for xx in range(int(px - 3), int(px + 4)):
                for yy in range(int(ky - 2), int(ky + 2)):
                    if (xx + 0.5 - px) ** 2 / 9.0 + (yy + 0.5 - ky) ** 2 / 5.0 <= 1.0:
                        cv.put(xx, yy, pk["hi"] if yy < ky else pk["base"])
            cv.put(int(px), int(ky + 3), pk["strap"])
        else:
            # snow on the bedroll
            for xx in range(int(px - radx), int(px + radx) + 1):
                if rnd(xx, 1, seed + 5) < 0.5:
                    cv.put(xx, int(top - 5.6), SNOW_MID if bayer(xx, 2, 1, 2) < 0.5 else SNOW_DIM)

    # ---------------- head -------------------------------------------------------
    def _draw_head(self, cv, p):
        cfg, A, cx, gy = self.cfg, self.A, self.cx, self.gy
        Fx, Fd = A["Fx"], A["Fd"]
        bob = p["bob"]
        lean_f, lean_x = p["lean_f"], p["lean_x"]
        rows = cfg["stamps"][self.view]
        h = len(rows)
        w = len(rows[0])
        depth = scr(A, cx, gy, 0.0, cfg["head_f"] + 0.9 * lean_f, cfg["neck"], bob)[2]
        top_y = int(round(gy - (cfg["neck"] + h) - bob + depth * K_DEPTH))
        hx = cx + (cfg["head_f"] + 0.9 * lean_f) * Fx + lean_x * 0.9
        left = int(round(hx - (w - 1) / 2.0))
        # neck stub
        nx = int(round(hx))
        nb = top_y + h - 1
        for xx in range(nx - 2, nx + 3):
            for yy in range(nb - 1, nb + 3):
                cv.put(xx, yy, cfg["coat_dark"] if cfg["name"] == "hero" else SKIN_D)
        draw_stamp(cv, left, top_y, rows, cfg["head_map"], mirror=self.mirror)

    # ---------------- axe / tool / item -------------------------------------------
    def _draw_axe_side(self, cv, p):
        cfg, A, cx, gy = self.cfg, self.A, self.cx, self.gy
        bob = p["bob"]
        b = scr(A, cx, gy, *p["axe_bottom"], bob)
        t = scr(A, cx, gy, *p["axe_top"], bob)
        self._axe(cv, t, b, side_sign=self._blade_sign())

    def _draw_axe_raised(self, cv, p):
        cfg, A, cx, gy = self.cfg, self.A, self.cx, self.gy
        bob = p["bob"]
        b = scr(A, cx, gy, *p["axe_bottom"], bob)
        t = scr(A, cx, gy, *p["axe_top"], bob)
        self._axe(cv, t, b, side_sign=self._blade_sign())

    def _blade_sign(self):
        A = self.A
        if abs(A["Rx"]) > 0.3:
            return 1 if A["Rx"] > 0 else -1
        if abs(A["Fx"]) > 0.3:
            return 1 if A["Fx"] > 0 else -1
        return 1

    def _axe(self, cv, top, bottom, side_sign=1):
        x0, y0 = bottom[0], bottom[1]
        x1, y1 = top[0], top[1]
        dx, dy = x1 - x0, y1 - y0
        L = math.hypot(dx, dy) or 1.0
        ux, uy = dx / L, dy / L
        px, py = -uy * side_sign, ux * side_sign  # blade side normal
        # wooden shaft
        for i in range(int(L) + 1):
            t = i / L
            xx = x0 + dx * t
            yy = y0 + dy * t
            cv.put(int(round(xx)), int(round(yy)), WOOD_HI if bayer(int(xx), int(yy), 1, 2) < 0.62 else WOOD)
            cv.put(int(round(xx)) + 1, int(round(yy)), WOOD_D if bayer(int(xx), int(yy), 2, 1) < 0.6 else WOOD)
        # grip bands
        for tt in (0.12, 0.2, 0.62, 0.7, 0.78):
            pxx = int(round(x0 + dx * tt))
            pyy = int(round(y0 + dy * tt))
            cv.put(pxx, pyy, AMBER_D if bayer(pxx, pyy, 2, 1) < 0.5 else WOOD_D)
            cv.put(pxx + 1, pyy, WOOD_D)
        # axe head: socket, red cheek, bright steel edge, pick
        tx, ty = x1, y1
        S = 0.86
        # socket
        for k in range(-3, 2):
            cv.put(int(round(tx - ux * k)), int(round(ty - uy * k)), WOOD_D)
            cv.put(int(round(tx - ux * k + 1)), int(round(ty - uy * k)), SLATE_1)
        blade = []
        for (a, c) in [(-4.0, 0.0), (-4.6, 5.0), (-2.0, 8.6), (0.8, 9.6), (2.6, 8.0), (2.6, 1.0), (1.0, -1.0)]:
            bx = tx + ux * a * S + px * c * S
            by = ty + uy * a * S + py * c * S
            blade.append((bx, by))
        cv.fill_poly(blade, RED)
        # inner cheek shading
        for (a, c) in [(-2.6, 2.0), (-2.8, 5.2), (-1.2, 7.4), (0.8, 7.8), (1.4, 1.6)]:
            bx = tx + ux * a * S + px * c * S
            by = ty + uy * a * S + py * c * S
            cv.put(int(round(bx)), int(round(by)), RED_HI if bayer(int(round(bx)), int(round(by)), 1, 2) < 0.6 else RED)
        # cutting edge
        for c in [5.4, 6.4, 7.4, 8.4, 9.4]:
            a0 = -4.6 + (c - 5.4) * 0.55
            bx = tx + ux * a0 * S + px * c * S
            by = ty + uy * a0 * S + py * c * S
            cv.put(int(round(bx)), int(round(by)), STEEL_HI if c > 7 else METAL_LT)
            cv.put(int(round(bx - ux * 1.0)), int(round(by - uy * 1.0)), METAL_LT)
        # pick spike on the back
        pick = []
        for (a, c) in [(2.0, 0.0), (2.6, -3.4), (1.0, -1.2), (-1.4, 0.0)]:
            bx = tx + ux * a * S + px * c * S
            by = ty + uy * a * S + py * c * S
            pick.append((bx, by))
        cv.fill_poly(pick, METAL_LT)
        cv.poly_outline(pick, METAL_D)
        # top ridge
        cv.line(tx, ty, tx - ux * 3.0 + px * 5.0, ty - uy * 3.0 + py * 5.0, RED_HI)
        # dark edge lines to keep the head crisp
        ov = outline_points(blade)
        for (xx, yy) in ov:
            if cv.get(xx, yy)[:3] in (RED[:3], RED_HI[:3]):
                continue
            cv.put(xx, yy, OUTLINE)

    def _draw_tool(self, cv, p):
        cfg, A, cx, gy = self.cfg, self.A, self.cx, self.gy
        bob = p["bob"]
        tl = p["tool"]
        t = scr(A, cx, gy, *tl["top"], bob)
        b = scr(A, cx, gy, *tl["bottom"], bob)
        cap_screen(cv, t, b, 1.6, 1.5, (METAL_D, METAL_HI, OUTLINE), cfg["seed"] + 131)
        # hooked tip
        cv.line(int(b[0]), int(b[1]), int(b[0] + 2), int(b[1] + 2), METAL_HI)
        cv.line(int(b[0] + 2), int(b[1] + 2), int(b[0] + 4), int(b[1] + 1), METAL_D)

    def _draw_item(self, cv, p):
        cfg, A, cx, gy = self.cfg, self.A, self.cx, self.gy
        bob = p["bob"]
        it = p["item"]
        x, y, d = scr(A, cx, gy, it["r"], it["f"], it["z"], bob)
        x = int(round(x))
        y = int(round(y))
        # small dented tin / scrap box held in both hands
        for yy in range(y - 4, y + 4):
            for xx in range(x - 5, x + 6):
                if (xx - x) ** 2 / 26.0 + (yy + 0.5 - y) ** 2 / 15.0 > 1.0:
                    continue
                c = CARD if yy < y else CARD_D
                if yy == y - 3:
                    c = AMBER_D
                if yy == y - 1:
                    c = RED_D if bayer(xx, yy, 1, 2) < 0.6 else RED
                if (xx - x) < -3:
                    c = CARD_HI if yy < y else CARD
                if (xx - x) > 3:
                    c = CARD_D
                if yy == y + 2:
                    c = METAL_D
                cv.put(xx, yy, c)
        # little glint
        cv.put(x - 3, y - 3, SNOW_DIM)


def outline_points(pts):
    """Pixel outline of a polygon (4-connected), returned as a set."""
    out = set()
    n = len(pts)
    for i in range(n):
        x0, y0 = pts[i]
        x1, y1 = pts[(i + 1) % n]
        steps = max(int(abs(x1 - x0)), int(abs(y1 - y0))) * 2 + 1
        for k in range(steps + 1):
            t = k / steps
            xx = int(round(x0 + (x1 - x0) * t))
            yy = int(round(y0 + (y1 - y0) * t))
            for ox, oy in ((0, 0), (1, 0), (0, 1), (1, 1)):
                out.add((xx + ox, yy + oy))
    return out


# --------------------------------------------------------------------------- #
#  dog
# --------------------------------------------------------------------------- #
DOG_COL = dict(
    fur=(WOOD, CONCRETE_HI, WOOD_D),
    fur_hi=(WOOD_HI, CONCRETE_LT, WOOD),
    belly=(WOOD_HI, CONCRETE_LT, WOOD),
    leg=(WOOD, WOOD_HI, WOOD_D),
    paw=(CONCRETE_LT, SNOW_DIM, CONCRETE),
    head=(WOOD, CONCRETE_HI, WOOD_D),
    snout=(CONCRETE_LT, SNOW_DIM, CONCRETE),
    ear=(WOOD_D, WOOD, OUTLINE),
    scarf=(RED, RED_HI, RED_D),
)


def dog_pose(col):
    if col < 4:
        s = [1.0, 0.0, -1.0, 0.0][col]
        return dict(
            FL_f=s * 4.2, BR_f=s * 4.2, FR_f=-s * 4.2, BL_f=-s * 4.2,
            FL_lift=(1.8 if col == 1 else 0.0), BR_lift=(1.8 if col == 1 else 0.0),
            FR_lift=(1.8 if col == 3 else 0.0), BL_lift=(1.8 if col == 3 else 0.0),
            bob=[0, 1, 0, 1][col], head_z=0.0, head_f=0.0, ears=3.6, tail_z=0.0,
            tail_lat=[-1.2, 1.4, -1.4, 1.2][col], mouth=0,
        )
    if col == 4:
        return dict(FL_f=0.0, BR_f=0.0, FR_f=0.0, BL_f=0.0, FL_lift=0, BR_lift=0, FR_lift=0, BL_lift=0,
                    bob=0.0, head_z=0.0, head_f=0.0, ears=3.6, tail_z=0.0, tail_lat=0.8, mouth=0)
    if col == 5:
        return dict(FL_f=1.4, BR_f=-1.0, FR_f=-1.0, BL_f=1.4, FL_lift=0, BR_lift=0, FR_lift=0, BL_lift=0,
                    bob=0.6, head_z=2.2, head_f=0.8, ears=5.0, tail_z=3.2, tail_lat=0.6, mouth=0)
    if col == 6:
        return dict(FL_f=0.0, BR_f=0.0, FR_f=0.0, BL_f=0.0, FL_lift=0, BR_lift=0, FR_lift=0, BL_lift=0,
                    bob=-0.6, head_z=-0.4, head_f=0.6, ears=3.4, tail_z=0.8, tail_lat=2.8, mouth=0)
    return dict(FL_f=1.2, BR_f=-0.8, FR_f=-0.8, BL_f=1.2, FL_lift=0, BR_lift=0, FR_lift=0, BL_lift=0,
                bob=0.8, head_z=2.6, head_f=1.4, ears=4.4, tail_z=3.4, tail_lat=-1.0, mouth=1)


def dog_frame(row: int, col: int) -> Canvas:
    cw, ch = CELL_DOG
    cx, gy = 24, 37
    theta = ROW_THETA[row]
    A = axes_for(theta)
    mirror = A["Fx"] < -0.01
    p = dog_pose(col)
    bob = p["bob"]
    layer = Canvas(cw, ch)
    Fx, Fd, Rx, Rd = A["Fx"], A["Fd"], A["Rx"], A["Rd"]

    def P(r, f, z, extra_bob=0.0):
        return scr(A, cx, gy, r, f, z, bob + extra_bob)

    def draw_leg(r, hip_f, foot_f, lift, seed):
        hip = P(r, hip_f, 10.6)
        ankle = P(r, foot_f, 2.6 + lift)
        foot = P(r, foot_f + 1.1, 1.0 + lift * 0.75)
        cap_screen(layer, hip, ankle, 2.1, 1.6, DOG_COL["leg"], seed)
        shade_disc(layer, foot[0], foot[1], 1.9, DOG_COL["paw"], seed + 7)
        layer.put(int(round(foot[0] - 1)), int(round(foot[1] - 1)), SNOW_DIM if bayer(seed, 1, 2, 2) < 0.5 else CONCRETE_LT)

    leg_defs = [
        ("FL", -3.0, 6.4, p["FL_f"], p["FL_lift"]),
        ("FR", 3.0, 6.4, p["FR_f"], p["FR_lift"]),
        ("BL", -3.0, -6.4, p["BL_f"], p["BL_lift"]),
        ("BR", 3.0, -6.4, p["BR_f"], p["BR_lift"]),
    ]
    legs = []
    for (name, r, hf, ff, lift) in leg_defs:
        d = r * Rd + hf * Fd
        legs.append((d, name, r, hf, ff, lift))
    legs.sort(key=lambda t: t[0])

    # --- head geometry ---
    hf = 11.4 + p["head_f"]
    hz = 17.4 + p["head_z"]
    head_pt = P(0.0, hf, hz)
    neck_pt = P(0.0, 8.0, 14.6)
    head_depth = head_pt[2]
    tail_pt = P(p["tail_lat"], -13.4, 20.2 + p["tail_z"])
    tail_base = P(0.0, -8.8, 14.8)
    tail_depth = tail_base[2]

    def draw_tail():
        mid = P(p["tail_lat"] * 0.4, -11.6, 18.2 + p["tail_z"] * 0.5)
        cap_screen(layer, tail_base, mid, 2.0, 1.5, DOG_COL["leg"], 901)
        cap_screen(layer, mid, tail_pt, 1.5, 0.9, DOG_COL["fur_hi"], 903)
        layer.put(int(round(tail_pt[0])), int(round(tail_pt[1])), CONCRETE_LT)

    def draw_head():
        ears = p["ears"]
        # ears (behind head)
        for sgn in (-1, 1):
            base = P(sgn * 2.5, hf + 0.3, hz + 3.3)
            tip = P(sgn * 3.2, hf - 0.6, hz + 3.3 + ears)
            mid = P(sgn * 2.9, hf - 0.2, hz + 3.4 + ears * 0.55)
            cap_screen(layer, base, mid, 1.6, 1.2, DOG_COL["ear"], 911 + sgn)
            cap_screen(layer, mid, tip, 1.2, 0.7, DOG_COL["ear"], 915 + sgn)
        # neck
        cap_screen(layer, neck_pt, head_pt, 3.0, 3.6, DOG_COL["head"], 921)
        # skull
        shade_disc(layer, head_pt[0], head_pt[1], 4.4, DOG_COL["head"], 925)
        # scruffy cheek tufts
        for sgn in (-1, 1):
            ch_pt = P(sgn * 4.3, hf + 1.2, hz - 1.4)
            layer.put(int(round(ch_pt[0])), int(round(ch_pt[1])), WOOD_HI if sgn < 0 else WOOD_D)
            layer.put(int(round(ch_pt[0])), int(round(ch_pt[1] - 1)), WOOD)
        # snout
        s0 = P(0.0, hf + 2.2, hz - 1.2)
        s1 = P(0.0, hf + 5.6, hz - 1.7)
        cap_screen(layer, s0, s1, 2.5, 1.9, DOG_COL["snout"], 931)
        # nose (dark blob at snout tip)
        npt = P(0.0, hf + 6.2, hz - 1.2)
        for (ox, oy) in [(-1, 0), (0, 0), (1, 0), (0, -1), (-1, 1), (1, 1)]:
            layer.put(int(round(npt[0] + ox)), int(round(npt[1] + oy)), OUTLINE)
        layer.put(int(round(npt[0])), int(round(npt[1] - 1)), SLATE_2 if A["Fd"] < 0.1 else SNOW_SH)
        # eyes
        for sgn in (-1, 1):
            ept = P(sgn * 1.9, hf + 3.4, hz + 1.4)
            layer.put(int(round(ept[0])), int(round(ept[1])), OUTLINE)
            if sgn < 0:
                layer.put(int(round(ept[0] - 1)), int(round(ept[1] - 1)), WOOD_D)
            else:
                layer.put(int(round(ept[0] + 1)), int(round(ept[1] - 1)), WOOD_D)
            if A["Fd"] > 0.3:
                layer.put(int(round(ept[0])), int(round(ept[1] - 1)), OUTLINE)
        # brow scruff
        bpt = P(0.0, hf + 2.0, hz + 2.7)
        layer.put(int(round(bpt[0])), int(round(bpt[1])), WOOD_D)
        # mouth / bark
        if p["mouth"]:
            m0 = P(0.0, hf + 4.0, hz - 3.4)
            m1 = P(0.0, hf + 6.0, hz - 4.2)
            cap_screen(layer, m0, m1, 1.7, 1.2, (OUTLINE, WOOD_D, OUTLINE), 941)
            tpt = P(0.0, hf + 5.2, hz - 4.6)
            layer.put(int(round(tpt[0])), int(round(tpt[1])), RED_D)
            layer.put(int(round(tpt[0] - 1)), int(round(tpt[1])), RED)
            # lower jaw
            j0 = P(0.0, hf + 2.6, hz - 3.6)
            j1 = P(0.0, hf + 5.0, hz - 5.0)
            cap_screen(layer, j0, j1, 1.6, 1.2, DOG_COL["snout"], 943)
        else:
            mpt = P(0.0, hf + 5.3, hz - 2.8)
            layer.put(int(round(mpt[0])), int(round(mpt[1])), WOOD_D)
            layer.put(int(round(mpt[0] + 1)), int(round(mpt[1])), WOOD_D)

    def draw_body():
        rear = P(0.0, -8.4, 14.0)
        front = P(0.0, 7.8, 14.6)
        cap_screen(layer, rear, front, 4.9, 5.3, DOG_COL["fur"], 951)
        # grey/brown mottled saddle + pale belly
        for yy in range(int(min(rear[1], front[1]) - 7), int(max(rear[1], front[1]) + 8)):
            for xx in range(int(min(rear[0], front[0]) - 7), int(max(rear[0], front[0]) + 8)):
                c = layer.get(xx, yy)
                if c[:3] not in (WOOD[:3], CONCRETE_HI[:3], WOOD_D[:3], WOOD_HI[:3]):
                    continue
                n = snoise(xx * 0.45, yy * 0.5, 955, 3.0)
                if c[:3] in (WOOD_D[:3],):
                    continue
                if n > 0.66 and bayer(xx, yy, 1, 2) < 0.55:
                    layer.put(xx, yy, CONCRETE if bayer(xx, yy, 2, 1) < 0.5 else CONCRETE_HI)
                elif n < 0.3 and bayer(xx, yy, 2, 2) < 0.45:
                    layer.put(xx, yy, WOOD_HI)
        # tufts along the back
        for i in range(10):
            tx = int(round(rear[0] + (front[0] - rear[0]) * (i / 9.0)))
            ty = int(round(rear[1] + (front[1] - rear[1]) * (i / 9.0)))
            # find top of body at this column
            yy = ty
            while yy > ty - 12 and layer.get(tx, yy)[3] != 0:
                yy -= 1
            if layer.get(tx, yy + 1)[3] != 0 and i % 2 == 0:
                layer.put(tx, yy, WOOD_D if i % 4 else CONCRETE)
            if i % 3 == 0:
                layer.put(tx, yy - 1, WOOD_D)

    def draw_scarf():
        a = P(-4.0, 8.0, 16.0)
        b = P(4.0, 8.0, 16.0)
        cap_screen(layer, a, b, 2.1, 2.1, DOG_COL["scarf"], 961)
        # hanging scarf end
        s0 = P(-2.6, 8.4, 14.6)
        s1 = P(-3.4, 8.2, 9.6)
        cap_screen(layer, s0, s1, 1.9, 1.4, (RED_D, RED, RUST_D), 967)
        # snow / ice crystals on the fur collar edge
        for dx in (-2, 0, 2):
            layer.put(int(round((a[0] + b[0]) / 2 + dx)), int(round(a[1] - 2)), SNOW_DIM if dx else SNOW_MID)
        # tag
        tpt = P(1.2, 9.2, 14.6)
        layer.put(int(round(tpt[0])), int(round(tpt[1])), AMBER_D if bayer(int(tpt[0]), int(tpt[1]), 2, 1) < 0.5 else AMBER)

    # --- draw order ---
    if tail_depth < 0:
        draw_tail()
    if head_depth < 0:
        draw_head()
    for (d, name, r, hf_, ff, lift) in legs:
        if d < 0:
            draw_leg(r, hf_, ff, lift, 971 + int(r * 3 + hf_))
    draw_body()
    draw_scarf()
    for (d, name, r, hf_, ff, lift) in legs:
        if d >= 0:
            draw_leg(r, hf_, ff, lift, 981 + int(r * 3 + hf_))
    if head_depth >= 0:
        draw_head()
    if tail_depth >= 0:
        draw_tail()
    # snow dusting
    for yy in range(6, 34):
        for xx in range(3, 45):
            if layer.get(xx, yy)[3] and yy < 24 and rnd(xx, yy, 991) < 0.035:
                layer.put(xx, yy, SNOW_MID if bayer(xx, yy, 1, 2) < 0.5 else SNOW_DIM)
    add_outline(layer, OUTLINE, alpha_min=200)
    out = Canvas(cw, ch)
    shadow_ellipse(out, cx + 0.5 * Fx, gy + 1.4, 13.0, 2.7, dens=0.5)
    out.blit(layer)
    return out


# --------------------------------------------------------------------------- #
#  sheets
# --------------------------------------------------------------------------- #
def build_human_sheet(cfg) -> Canvas:
    cw, ch = cfg["cell"]
    sheet = Canvas(cw * 8, ch * 8)
    for row in range(8):
        for col in range(8):
            fig = Humanoid(cfg, row, col).render()
            sheet.blit(fig, col * cw, row * ch)
    return sheet


def build_hero_sheet() -> Canvas:
    return build_human_sheet(HERO_CFG)


def build_laozhou_sheet() -> Canvas:
    return build_human_sheet(LAO_CFG)


def build_dog_sheet() -> Canvas:
    cw, ch = CELL_DOG
    sheet = Canvas(cw * 8, ch * 8)
    for row in range(8):
        for col in range(8):
            sheet.blit(dog_frame(row, col), col * cw, row * ch)
    return sheet
