#!/usr/bin/env python3
"""Tiny black-box QA driver for the built ConcreteWinter player.

Uses only Win32 + Pillow. The game window is found by its title; screenshots are
captured from the client area. UI-space clicks are converted with the same
CanvasScaler formula the game uses (reference 960x540, match 0.5).
"""
from __future__ import annotations

import argparse
import ctypes
import math
import time
from ctypes import wintypes
from pathlib import Path

from PIL import ImageGrab

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Logs" / "qa"
user32 = ctypes.windll.user32
user32.SetProcessDPIAware()

MOUSE_LEFTDOWN = 0x0002
MOUSE_LEFTUP = 0x0004
MOUSE_RIGHTDOWN = 0x0008
MOUSE_RIGHTUP = 0x0010

VK = {
    "esc": 0x1B, "escape": 0x1B, "tab": 0x09, "space": 0x20,
    "w": 0x57, "a": 0x41, "s": 0x53, "d": 0x44,
    "e": 0x45, "f": 0x46, "m": 0x4D, "j": 0x4A, "g": 0x47,
    "shift": 0x10, "enter": 0x0D, "up": 0x26, "down": 0x28, "left": 0x25, "right": 0x27,
}


def find_window() -> int:
    hwnd = user32.FindWindowW(None, "ConcreteWinter")
    if not hwnd:
        raise RuntimeError("ConcreteWinter window not found")
    return hwnd


def focus(hwnd: int) -> None:
    user32.ShowWindow(hwnd, 9)  # SW_RESTORE
    user32.SetForegroundWindow(hwnd)
    time.sleep(0.2)


def client_geometry(hwnd: int):
    rect = wintypes.RECT()
    user32.GetClientRect(hwnd, ctypes.byref(rect))
    pt = wintypes.POINT(0, 0)
    user32.ClientToScreen(hwnd, ctypes.byref(pt))
    return pt.x, pt.y, rect.right - rect.left, rect.bottom - rect.top


def ui_factor(width: int, height: int) -> float:
    return math.sqrt((width / 960.0) * (height / 540.0))


def to_screen(hwnd: int, ux: float, uy: float):
    ox, oy, w, h = client_geometry(hwnd)
    f = ui_factor(w, h)
    return int(round(ox + ux * f)), int(round(oy + uy * f))


def click(hwnd: int, x: int, y: int, right: bool = False, hold: float = 0.05) -> None:
    focus(hwnd)
    user32.SetCursorPos(x, y)
    time.sleep(0.12)
    down = MOUSE_RIGHTDOWN if right else MOUSE_LEFTDOWN
    up = MOUSE_RIGHTUP if right else MOUSE_LEFTUP
    user32.mouse_event(down, 0, 0, 0, 0)
    time.sleep(hold)
    user32.mouse_event(up, 0, 0, 0, 0)
    time.sleep(0.2)


def keypress(hwnd: int, combo: str) -> None:
    focus(hwnd)
    keys = [k.strip().lower() for k in combo.split("+") if k.strip()]
    codes = [VK[k] for k in keys]
    for c in codes:
        user32.keybd_event(c, 0, 0, 0)
        time.sleep(0.03)
    for c in reversed(codes):
        user32.keybd_event(c, 0, 2, 0)
        time.sleep(0.02)
    time.sleep(0.2)


def screenshot(hwnd: int, name: str, crop: bool = True) -> Path:
    OUT.mkdir(parents=True, exist_ok=True)
    ox, oy, w, h = client_geometry(hwnd)
    img = ImageGrab.grab(bbox=(ox, oy, ox + w, oy + h)) if crop else ImageGrab.grab()
    path = OUT / name
    img.save(path)
    print(f"{path} {img.size}")
    return path


def main() -> None:
    p = argparse.ArgumentParser()
    p.add_argument("command", choices=["info", "shot", "click", "riclick", "uiclick", "move", "key", "holdkey", "wait"])
    p.add_argument("args", nargs="*")
    ns = p.parse_args()
    hwnd = find_window()
    if ns.command == "info":
        print("hwnd", hwnd, "client", client_geometry(hwnd), "ui_factor", ui_factor(*client_geometry(hwnd)[2:]))
    elif ns.command == "shot":
        screenshot(hwnd, ns.args[0])
    elif ns.command == "click":
        click(hwnd, int(ns.args[0]), int(ns.args[1]))
    elif ns.command == "riclick":
        click(hwnd, int(ns.args[0]), int(ns.args[1]), right=True)
    elif ns.command == "uiclick":
        x, y = to_screen(hwnd, float(ns.args[0]), float(ns.args[1]))
        click(hwnd, x, y)
    elif ns.command == "move":
        focus(hwnd)
        x, y = to_screen(hwnd, float(ns.args[0]), float(ns.args[1]))
        user32.SetCursorPos(x, y)
        time.sleep(0.25)
    elif ns.command == "key":
        keypress(hwnd, ns.args[0])
    elif ns.command == "holdkey":
        focus(hwnd)
        code = VK[ns.args[0].lower()]
        user32.keybd_event(code, 0, 0, 0)
        time.sleep(float(ns.args[1]) if len(ns.args) > 1 else 0.6)
        user32.keybd_event(code, 0, 2, 0)
        time.sleep(0.2)
    elif ns.command == "wait":
        time.sleep(float(ns.args[0]) if ns.args else 0.5)


if __name__ == "__main__":
    main()
