#!/usr/bin/env python3
"""Objective before/after metrics for the facade composition pass (docs/13, B1).

The reviewer channel has no image model, so visual claims are backed by numbers:

1. `amber_ratio`  - share of pixels close to the amber shop-sign palette entries
                    (AMBER/AMBER_HI/AMBER_D/FIRE). A wall sprite that bakes a "24H"
                    light box into every copy floods the street with amber; after the
                    facade split only the entrance fascia is allowed to be amber.
2. `lag64_similarity` - mean per-channel similarity between the image and itself
                    shifted by one tile (64 px at the authored camera), restricted to
                    wall-ish (non-hud) rows. ~1.0 means "the same wall block repeats
                    every tile"; lower means the facade varies.
3. `distinct_wall_patches` - number of byte-distinct 64x104 patches sampled on a grid
                    over the upper (wall) band. More distinct patches = less copy-paste.
4. `snow_ratio`   - snow-family pixel share inside a given interior region; interiors
                    should not be covered in snow caps.

Usage:
    python Tools/Qa/facade_metrics.py <before.png> <after.png> [--label store]
"""
from __future__ import annotations

import argparse
from pathlib import Path

from PIL import Image

# palette anchors (Tools/ArtGen/IsoWorld/palette.py)
AMBER = {(224, 138, 46), (255, 187, 92), (168, 96, 30), (255, 231, 160)}
SNOW = {(174, 187, 198), (219, 229, 232), (244, 246, 242), (198, 206, 212)}


def _near(px, palette, tol=18):
    r, g, b = px[0], px[1], px[2]
    for (pr, pg, pb) in palette:
        if abs(r - pr) <= tol and abs(g - pg) <= tol and abs(b - pb) <= tol:
            return True
    return False


def load(path: Path) -> Image.Image:
    return Image.open(path).convert("RGB")


def band(img: Image.Image, top_frac=0.08, bottom_frac=0.72):
    w, h = img.size
    return img.crop((0, int(h * top_frac), w, int(h * bottom_frac)))


def amber_ratio(img: Image.Image) -> float:
    px = img.load()
    w, h = img.size
    hit = 0
    total = w * h
    for y in range(0, h, 2):
        for x in range(0, w, 2):
            if _near(px[x, y], AMBER):
                hit += 1
    return hit / max(1, (w // 2) * (h // 2))


def snow_ratio(img: Image.Image) -> float:
    px = img.load()
    w, h = img.size
    hit = 0
    total = 0
    for y in range(0, h, 2):
        for x in range(0, w, 2):
            total += 1
            if _near(px[x, y], SNOW, tol=10):
                hit += 1
    return hit / max(1, total)


def lag_similarity(img: Image.Image, lag: int = 64) -> float:
    """1.0 = image is exactly periodic with `lag`; 0 = unrelated."""
    px = img.load()
    w, h = img.size
    if w <= lag:
        return 0.0
    diff = 0
    count = 0
    for y in range(0, h, 3):
        for x in range(0, w - lag, 3):
            a = px[x, y]
            b = px[x + lag, y]
            diff += abs(a[0] - b[0]) + abs(a[1] - b[1]) + abs(a[2] - b[2])
            count += 1
    if count == 0:
        return 0.0
    mean_abs = diff / (count * 3.0)
    return max(0.0, 1.0 - mean_abs / 128.0)


def distinct_wall_patches(img: Image.Image, patch_w: int = 64, patch_h: int = 104, max_patches: int = 400) -> int:
    w, h = img.size
    seen = set()
    n = 0
    stride_x = max(patch_w, patch_w // 2)
    stride_y = patch_h
    for y in range(0, max(1, h - patch_h), stride_y):
        for x in range(0, max(1, w - patch_w), stride_x):
            crop = img.crop((x, y, x + patch_w, y + patch_h))
            seen.add(hash(crop.tobytes()))
            n += 1
            if n >= max_patches:
                return len(seen)
    return len(seen)


def report(path: Path, label: str) -> dict:
    img = load(path)
    wall_band = band(img)
    return {
        "file": str(path),
        "label": label,
        "size": img.size,
        "amber_ratio": round(amber_ratio(wall_band), 4),
        "snow_ratio": round(snow_ratio(wall_band), 4),
        "lag64_similarity": round(lag_similarity(wall_band), 4),
        "distinct_wall_patches": distinct_wall_patches(wall_band),
    }


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("before")
    ap.add_argument("after")
    ap.add_argument("--label", default="scene")
    args = ap.parse_args()

    b = report(Path(args.before), "before")
    a = report(Path(args.after), "after")
    for row in (b, a):
        print(row)

    def delta(key):
        return round(a[key] - b[key], 4)

    print(f"\n[{args.label}] amber_ratio {b['amber_ratio']} -> {a['amber_ratio']} (delta {delta('amber_ratio')})")
    print(f"[{args.label}] lag64_similarity {b['lag64_similarity']} -> {a['lag64_similarity']} (delta {delta('lag64_similarity')})")
    print(f"[{args.label}] distinct_wall_patches {b['distinct_wall_patches']} -> {a['distinct_wall_patches']} (delta {delta('distinct_wall_patches')})")
    print(f"[{args.label}] snow_ratio {b['snow_ratio']} -> {a['snow_ratio']} (delta {delta('snow_ratio')})")


if __name__ == "__main__":
    main()
